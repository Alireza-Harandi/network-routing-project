using Routing.Core;
using Routing.Logic;
using Routing.Abstractions;
using System.Threading;
using Routing.Visualizer;

namespace Routing.App;

abstract class Program
{
    [STAThread]
    static void Main()
    {
        var vizForm = new Form1();
        Thread uiThread = new Thread(() => { Application.Run(vizForm); });
        uiThread.SetApartmentState(ApartmentState.STA);
        uiThread.IsBackground = true;
        uiThread.Start();

        Thread.Sleep(1000);
        
        var logger = new ConsoleLogger();
        var fs = new FloodingService(logger);
        var nm = new NetworkManager(logger, fs, vizForm);
        
        var r1 = new Router("R1"); var r2 = new Router("R2");
        var r3 = new Router("R3"); var r4 = new Router("R4");
        var r5 = new Router("R5"); var r6 = new Router("R6");
        var r7 = new Router("R7"); var r8 = new Router("R8");
        
        Connect(r1, r2, 5); Connect(r2, r3, 5); Connect(r3, r4, 5);
        Connect(r5, r6, 5); Connect(r6, r7, 5); Connect(r7, r8, 5);
        Connect(r1, r5, 10); Connect(r2, r6, 10);
        Connect(r3, r7, 10); Connect(r4, r8, 10);
        Connect(r2, r5, 2);
        Connect(r3, r8, 1); 
        
        Router[] allRouters = { r1, r2, r3, r4, r5, r6, r7, r8 };
        foreach (var r in allRouters) nm.AddRouter(r);
        vizForm.UpdateTopology(allRouters.ToList());
        Console.WriteLine("\n>>> RUNNING DIJKSTRA (WITH ECMP) <<<");
        nm.StartDiscovery();
        RunSimulationLoop(nm);
        nm.ComputeAllRoutingTables(new DijkstraAlgorithm());
        
        Console.WriteLine("\n--- Sending Packet R1 -> R8 ---");
        nm.SendPacket(new Packet("R1", "R8", "Testing Dijkstra Path"));

        Console.WriteLine("\n>>> LINK FAILURE SCENARIO: R3-R8 CUT <<<");
        Thread.Sleep(3000); 
        nm.DisconnectLink("R3", "R8");
        RunSimulationLoop(nm); 
        
        Console.WriteLine("\n>>> SWITCHING TO RIP ALGORITHM FOR RECOVERY <<<");
        nm.ComputeAllRoutingTables(new RipAlgorithm());
        
        Console.WriteLine("\n--- Sending Packet R1 -> R8 (Recovery Mode) ---");
        nm.SendPacket(new Packet("R1", "R8", "Re-routed via RIP"));

        Console.WriteLine("\n--- Simulation Finished ---");
        Console.ReadKey();
    }

    static void RunSimulationLoop(NetworkManager nm)
    {
        while (nm.RunTick()) { Thread.Sleep(50); }
    }
    
    static void Connect(Router a, Router b, int cost)
    {
        a.Connect(b.Id, cost);
        b.Connect(a.Id, cost);
    }
}