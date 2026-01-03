using Routing.Core;
using Routing.Logic;

namespace Routing.App;

abstract class Program
{
    static void Main()
    {
        var logger = new ConsoleLogger();
        var floodingService = new FloodingService(logger);
        var networkManager = new NetworkManager(logger, floodingService);

        var r1 = new Router("R1");
        var r2 = new Router("R2");
        var r3 = new Router("R3");
        var r4 = new Router("R4");
        var r5 = new Router("R5");
        
        Connect(r1, r2, 10);
        Connect(r1, r3, 5);
        Connect(r3, r2, 2);
        Connect(r2, r4, 1);
        Connect(r3, r5, 6);
        Connect(r4, r5, 1);
        
        networkManager.AddRouter(r1);
        networkManager.AddRouter(r2);
        networkManager.AddRouter(r3);
        networkManager.AddRouter(r4);
        networkManager.AddRouter(r5);
        
        Console.WriteLine("Flooding (Initial) ----");
        networkManager.StartDiscovery();
        RunSimulationLoop(networkManager);
        Console.WriteLine("\nCalculating Routing Tables (Initial) ----");
        networkManager.ComputeAllRoutingTables();
        Console.WriteLine("\nSending Packet (Normal State) ----");
        // R1 -> R3 -> R2 -> R4 -> R5 : cost=9
        var packet = new Packet("R1", "R5", "Normal Packet");
        networkManager.SendPacket(packet);

        Console.WriteLine("\n\n!!! LINK FAILURE SIMULATION !!!");
        Console.WriteLine("Disconnecting R3 <---> R2 ----");
        networkManager.DisconnectLink("R3", "R2");
        Console.WriteLine("\nFlooding (Update Topology) ----");
        RunSimulationLoop(networkManager);
        Console.WriteLine("\nCalculating Routing Tables (New Topology) ----");
        networkManager.ComputeAllRoutingTables();
        Console.WriteLine("\nSending Packet (Recovered State) ----");
        // R1 -> R3 -> R5 : cost = 6+5 = 11
        // R1 -> R2 -> R4 -> R5 : cost = 12
        var rescuePacket = new Packet("R1", "R5", "Rescue Packet");
        networkManager.SendPacket(rescuePacket);
        Console.WriteLine("\nFinish ---");
        Console.ReadKey();
    }
    
    static void RunSimulationLoop(NetworkManager networkManager)
    {
        int ticks = 0;
        bool isStable = false;
        while (!isStable)
        {
            ticks++;
            bool activity = networkManager.RunTick();
            if (!activity)
            {
                isStable = true;
                Console.WriteLine($"Network Converged (Stable) after {ticks} ticks.");
            }
            else
                Thread.Sleep(50);
        }
    }
    
    static void Connect(Router a, Router b, int cost)
    {
        a.Connect(b.Id, cost);
        b.Connect(a.Id, cost);
    }
}