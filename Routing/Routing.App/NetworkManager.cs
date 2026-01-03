using Routing.Core;
using Routing.Abstractions;
using Routing.Logic;

namespace Routing.App;

public class NetworkManager(ILogger logger, IFloodingService floodingService)
{
    private readonly List<Router> _routers = new();

    public void AddRouter(Router router) => _routers.Add(router);

    public void StartDiscovery()
    {
        logger.Log("start flooding process...");
        foreach (var router in _routers)
        {
            var initialLsa = floodingService.GenerateInitialLsa(router);
            DeliverToNeighbors(router, initialLsa);
        }
    }

    public bool RunTick()
    {
        bool hasActivity = false;

        foreach (var router in _routers)
        {
            while (router.IncomingLsaQueue.Count > 0)
            {
                var lsa = router.IncomingLsaQueue.Dequeue();
                floodingService.ProcessLsa(router, lsa);
                hasActivity = true;
            }

            while (router.OutgoingQueue.Count > 0)
            {
                var lsaToFlood = router.OutgoingQueue.Dequeue();
                DeliverToNeighbors(router, lsaToFlood);
                hasActivity = true;
            }
        }

        return hasActivity;
    }

    private void DeliverToNeighbors(Router source, Lsa lsa)
    {
        foreach (var link in source.Neighbors)
        {
            var neighbor = _routers.FirstOrDefault(r => r.Id == link.DestinationId);
            neighbor?.IncomingLsaQueue.Enqueue(lsa);
        }
    }
    
    public void ComputeAllRoutingTables()
    {
        logger.Log("start dijkstra calculating for all routers...");
        foreach (var router in _routers)
        {
            IRoutingAlgorithm algorithm = new DijkstraAlgorithm();
            router.RoutingTable.Clear();
            var table = algorithm.CalculateRoutingTable(router.Lsdb, router.Id);

            foreach (var entry in table)
            {
                router.RoutingTable[entry.Key] = entry.Value;
            }
        }

        logger.Log("all Routing Tables have been filled and calculated...");
    }


    public void SendPacket(Packet packet)
    {
        logger.Log($"start sending packet from {packet.SourceId} to {packet.DestinationId} ");
        var currentRouter = _routers.FirstOrDefault(r => r.Id == packet.SourceId);
        int hopCount = 0;

        while (currentRouter != null)
        {
            logger.Log($"packet is in {currentRouter.Id} router");
            if (currentRouter.Id == packet.DestinationId)
            {
                logger.Log($"packet achieved the destination successfully! Message: {packet.Payload}");
                return;
            }

            if (currentRouter.RoutingTable.TryGetValue(packet.DestinationId, out var entry))
            {
                string nextHopId = entry.NextHopId;
                logger.Log($"Routing: Destination {packet.DestinationId} -> Next Hop: {nextHopId} (Total Cost: {entry.TotalCost})");

                currentRouter = _routers.FirstOrDefault(r => r.Id == nextHopId);
                hopCount++;
            }
            else
            {
                logger.Log($"Error: Route to destination {packet.DestinationId} not found in router {currentRouter.Id}! Packet dropped (Drop).");
                return;
            }

            if (hopCount > _routers.Count)
            {
                logger.Log("Error: packet is in loop!");
                return;
            }
        }
    }
    
    public void DisconnectLink(string router1Id, string router2Id)
    {
        var r1 = _routers.FirstOrDefault(r => r.Id == router1Id);
        var r2 = _routers.FirstOrDefault(r => r.Id == router2Id);

        if (r1 != null && r2 != null)
        {
            logger.Log($"[FAILURE] Simulating link failure between {r1.Id} and {r2.Id}...");
            r1.Disconnect(r2.Id);
            r2.Disconnect(r1.Id);
            floodingService.BroadcastLsaUpdate(r1);
            floodingService.BroadcastLsaUpdate(r2);
        }
        else
            logger.Log("[ERROR] Routers not found for disconnection.");
    }
}