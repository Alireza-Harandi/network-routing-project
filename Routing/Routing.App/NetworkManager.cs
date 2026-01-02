using Routing.Core;
using Routing.Abstractions;
using System.Collections.Generic;
using System.Linq;
using Routing.Logic;

namespace Routing.App;

public class NetworkManager
{
    private readonly List<Router> _routers = new();
    private readonly ILogger _logger;
    private readonly FloodingService _floodingService;

    public NetworkManager(ILogger logger, FloodingService floodingService)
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

    

   
}