using Routing.Core;
using Routing.Abstractions;
using Routing.Logic;

namespace Routing.App;

public class NetworkManager(ILogger logger, IFloodingService floodingService, INetworkVisualizer? visualizer = null)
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

        if (hasActivity || _routers.Count > 0)
            visualizer?.UpdateTopology([.._routers]);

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
        string msg = $"Sending Packet: {packet.SourceId} -> {packet.DestinationId}";
        logger.Log(msg);

        var currentRouter = _routers.FirstOrDefault(r => r.Id == packet.SourceId);
        int hopCount = 0;

        while (currentRouter != null)
        {
            visualizer?.AnimatePacket(currentRouter.Id);
            logger.Log($"packet is in {currentRouter.Id} router");

            Thread.Sleep(1000);

            if (currentRouter.Id == packet.DestinationId)
            {
                string successMsg = $"DESTINATION REACHED! Payload: {packet.Payload}";
                logger.Log(successMsg);

                Thread.Sleep(1500);
                visualizer?.AnimatePacket(null!);
                return;
            }

            if (currentRouter.RoutingTable.TryGetValue(packet.DestinationId, out var entry))
            {
                currentRouter = _routers.FirstOrDefault(r => r.Id == entry.NextHopId);
                hopCount++;
            }
            else
            {
                logger.Log($"Packet DROPPED at {currentRouter.Id}");
                return;
            }

            if (hopCount > _routers.Count) return;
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

            visualizer?.UpdateTopology([.._routers]);
        }
        else
            logger.Log("[ERROR] Routers not found for disconnection.");
    }
}