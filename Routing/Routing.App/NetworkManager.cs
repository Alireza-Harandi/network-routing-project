using Routing.Core;
using Routing.Abstractions;
using Routing.Logic;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.VisualBasic.Logging;

namespace Routing.App;

public class NetworkManager(ILogger logger, IFloodingService floodingService, INetworkVisualizer? visualizer = null)
{
    private readonly List<Router> _routers = new();

    public void AddRouter(Router router) => _routers.Add(router);

    public void StartDiscovery()
    {
        logger.Log("[PROTO] Initializing Link-State Discovery...");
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

        if (hasActivity)
        {
            visualizer?.UpdateTopology([.. _routers]);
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

    public void ComputeAllRoutingTables(IRoutingAlgorithm algorithm)
    {
        logger.Log($"[SPF] Executing algorithm: {algorithm.GetType().Name}");
        foreach (var router in _routers)
        {
            router.RoutingTable.Clear();
            var table = algorithm.CalculateRoutingTable(router.Lsdb, router.Id);
            foreach (var entry in table)
            {
                router.RoutingTable[entry.Key] = entry.Value;
            }
        }
        logger.Log("[SPF] RIB (Routing Information Base) updated for all nodes.");
    }

    public void SendPacket(Packet packet)
    {
        logger.Log($"[TRAFFIC] New Packet: {packet.SourceId} -> {packet.DestinationId} (Payload: {packet.Payload})");
        
        var currentRouter = _routers.FirstOrDefault(r => r.Id == packet.SourceId);
        int hopCount = 0;

        if (currentRouter == null)
        {
            logger.Log($"[ERROR] Source node {packet.SourceId} not found!");
            return;
        }

        while (currentRouter != null)
        {
            visualizer?.AnimatePacket(currentRouter.Id); 
            logger.Log($"[TRACE] Packet arrived at node {currentRouter.Id}");
        
            Thread.Sleep(800); 

            if (currentRouter.Id == packet.DestinationId)
            {
                logger.Log($"[SUCCESS] Packet delivered to destination {packet.DestinationId}!");
                return;
            }

            if (currentRouter.RoutingTable.TryGetValue(packet.DestinationId, out var entry))
            {
                string nextHopId = entry.NextHopId.Split(',')[0].Trim();
                logger.Log($"[FORWARD] Routing to {packet.DestinationId} via {nextHopId} (Cost: {entry.TotalCost})");
                
                currentRouter = _routers.FirstOrDefault(r => r.Id == nextHopId);
                hopCount++;
            }
            else
            {
                logger.Log($"[DROP] No route found at {currentRouter.Id} for destination {packet.DestinationId}. Packet Dropped.");
                break;
            }

            if (hopCount > _routers.Count * 2)
            {
                logger.Log("[ERROR] TTL Expired: Infinite loop detected!");
                break;
            }
        }
    }

    public void DisconnectLink(string r1Id, string r2Id)
    {
        var router1 = _routers.FirstOrDefault(r => r.Id == r1Id);
        var router2 = _routers.FirstOrDefault(r => r.Id == r2Id);

        if (router1 != null && router2 != null)
        {
            router1.Neighbors.RemoveAll(l => l.DestinationId == r2Id);
            router2.Neighbors.RemoveAll(l => l.DestinationId == r1Id);

            var lsa1 = floodingService.GenerateInitialLsa(router1);
            var lsa2 = floodingService.GenerateInitialLsa(router2);

            DeliverToNeighbors(router1, lsa1);
            DeliverToNeighbors(router2, lsa2);

            logger.Log($"[ALARM] Link failure detected: {r1Id} <-> {r2Id}. Network re-flooding started.");
        }
    }
}