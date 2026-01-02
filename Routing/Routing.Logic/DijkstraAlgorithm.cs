using Routing.Abstractions;
using Routing.Core;

namespace Routing.Logic;

public class DijkstraAlgorithm : IRoutingAlgorithm
{
    public Dictionary<string, RoutingEntry> CalculateRoutingTable(Dictionary<string, LSA> lsdb, string sourceId)
    {
        var routingTable = new Dictionary<string, RoutingEntry>();
        
        var distances = new Dictionary<string, int>();
        var parents = new Dictionary<string, string?>();
        var nodes = lsdb.Keys.ToList();

        foreach (var node in nodes)
        {
            distances[node] = int.MaxValue;
            parents[node] = null;
        }
        distances[sourceId] = 0;

        foreach (var destId in nodes)
        {
            if (destId == sourceId) continue;

            string nextHop = FindNextHop(destId, sourceId, parents);
            int totalCost = distances[destId];
            
            routingTable[destId] = new RoutingEntry(destId, nextHop, totalCost);
        }

        return routingTable;
    }
    
    
    
    private string FindNextHop(string destId, string sourceId, Dictionary<string, string?> parents)
    {
        string current = destId;
        while (parents[current] != sourceId && parents[current] != null)
        {
            current = parents[current]!;
        }
        return current;
    }

}