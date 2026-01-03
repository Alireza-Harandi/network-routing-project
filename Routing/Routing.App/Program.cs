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
        
        Console.WriteLine("Flooding ----");
        networkManager.StartDiscovery();

        int ticks = 0;
        bool isStable = false;
        while (!isStable)
        {
            ticks++;
            bool activity = networkManager.RunTick();
            if (!activity)
            {
                isStable = true;
                Console.WriteLine($"\nNetwork Converged (Stable) after {ticks} ticks.");
            }
            else
                Thread.Sleep(50);
        }
        
        Console.WriteLine("\nCalculating Routing Tables ----");
        networkManager.ComputeAllRoutingTables();
        Console.WriteLine("\nSending Packet ----");
        var packet = new Packet("R1", "R5", "test");
        networkManager.SendPacket(packet);
        Console.WriteLine("\nFinish ---");
    }
    
    static void Connect(Router a, Router b, int cost)
    {
        a.Connect(b.Id, cost);
        b.Connect(a.Id, cost);
    }
}