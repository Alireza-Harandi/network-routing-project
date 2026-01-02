using System.Threading.Channels;
using Routing.Core;
using Routing.App;
using Routing.Logic;
using Routing.Abstractions;

namespace Routing.App;

class Program
{
    static void Main(string[] args)
    {
        var logger = new ConsoleLogger();
        FloodingService floodingService = new FloodingService(logger); 
        NetworkManager network = new NetworkManager(logger, floodingService);

        var r1 = new Router("R1");
        var r2 = new Router("R2");
        var r3 = new Router("R3");
        var r4 = new Router("R4");
        var r5 = new Router("R5");

        r1.Connect("R2", 5); r2.Connect("R1", 5);
        r2.Connect("R3", 2); r3.Connect("R2", 2);
        r3.Connect("R4", 1); r4.Connect("R3", 1);
        r4.Connect("R5", 10); r5.Connect("R4", 10);
        r5.Connect("R1", 2); r1.Connect("R5", 2);

        network.AddRouter(r1); network.AddRouter(r2);
        network.AddRouter(r3); network.AddRouter(r4);
        network.AddRouter(r5);

        network.StartDiscovery();

        int tick = 0;
        while (network.RunTick())
        {
            tick++;
            logger.Log($"--- Tick {tick} ---");
        }

        logger.Log("Network is stable now.");
        logger.Log($"Router R1 include {r1.LSDB.Count} nodes.");
        Console.WriteLine("----------------------------------------");
        
        
        network.ComputeAllRoutingTables();

        logger.Log("Routing Table router R1:");
        foreach (var entry in r1.RoutingTable.Values)
        {
            logger.Log($"Destination: {entry.DestinationId} | next step: {entry.NextHopId} | cost: {entry.TotalCost}");
        }

        var testPacket = new Packet(
            SourceId: "R1", 
            DestinationId: "R4", 
            Payload: "This message is delivered!"
        );

        network.SendPacket(testPacket);
    }
}