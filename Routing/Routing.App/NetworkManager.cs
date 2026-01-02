using Routing.Core;
using Routing.Abstractions;
using System.Collections.Generic;
using System.Linq;
using Routing.Logic;

namespace Routing.App;

public class NetworkManager
{
    private readonly List<Router> _routers = new();
    private readonly ConsoleLogger _logger;
    private readonly FloodingService _floodingService;

    public NetworkManager(ConsoleLogger logger, FloodingService floodingService)
    {
        _logger = logger;
        _floodingService = floodingService;
    }

    public void AddRouter(Router router) => _routers.Add(router);

    public void StartDiscovery()
    {
        _logger.Log("start flooding process...");
        foreach (var router in _routers)
        {
            var initialLsa = _floodingService.GenerateInitialLsa(router);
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
                _floodingService.ProcessLsa(router, lsa);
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
    
    private void DeliverToNeighbors(Router source, LSA lsa)
    {
        foreach (var link in source.Neighbors)
        {
            var neighbor = _routers.FirstOrDefault(r => r.Id == link.DestinationId);
            if (neighbor != null)
            {
                neighbor.IncomingLsaQueue.Enqueue(lsa);
            }
        }
    }

    
public void ComputeAllRoutingTables()
{
    _logger.Log("start dijkstra calculating for all routers...");
    foreach (var router in _routers)
    {
        IRoutingAlgorithm algorithm = new DijkstraAlgorithm(); 
        router.RoutingTable.Clear();
        
        var table = algorithm.CalculateRoutingTable(router.LSDB, router.Id);
        
        foreach (var entry in table)
        {
            router.RoutingTable[entry.Key] = entry.Value;
        }
    }
    _logger.Log("all Routing Tables have been filled and calculated...");
}


    
   
}