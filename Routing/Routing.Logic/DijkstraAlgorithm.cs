using Routing.Abstractions;
using Routing.Core;

namespace Routing.Logic;

public class DijkstraAlgorithm : IRoutingAlgorithm
{
    public Dictionary<string, RoutingEntry> CalculateRoutingTable(Dictionary<string, LSA> lsdb, string currentRouterId)
    {
        var distances = new Dictionary<string, int>();
        var previous = new Dictionary<string, string>();
        var priorityQueue = new PriorityQueue<string, int>();
        var visited = new HashSet<string>();
        
        foreach (var routerId in lsdb.Keys)
        {
            if (routerId == currentRouterId)
            {
                distances[routerId] = 0;
                priorityQueue.Enqueue(routerId, 0);
            }
            else
                distances[routerId] = int.MaxValue;
        }
        
        while (priorityQueue.Count > 0)
        {
            if (!priorityQueue.TryDequeue(out var u, out var currentDist))
                break;
            
            if (!visited.Add(u))
                continue;

            if (currentDist == int.MaxValue)
                break;
            
            if (lsdb.TryGetValue(u, out var lsa))
            {
                foreach (var link in lsa.Neighbors)
                {
                    var v = link.DestinationId;
                    var weight = link.Cost;
                    if (!lsdb.ContainsKey(v))
                        continue;
                    
                    long newDistLong = (long)currentDist + weight;
                        
                    if (newDistLong < int.MaxValue)
                    {
                        int newDist = (int)newDistLong;
                        if (!distances.ContainsKey(v) || newDist < distances[v])
                        {
                            distances[v] = newDist;
                            previous[v] = u;
                            priorityQueue.Enqueue(v, newDist);
                        }
                    }
                }
            }
        }
        
        var routingTable = new Dictionary<string, RoutingEntry>();
        foreach (var targetId in lsdb.Keys)
        {
            if (targetId == currentRouterId) 
                continue;
            
            if (!distances.ContainsKey(targetId) || distances[targetId] == int.MaxValue)
                continue;
            
            string curr = targetId;
            while (previous.ContainsKey(curr) && previous[curr] != currentRouterId)
                curr = previous[curr];
            
            string nextHop = curr;
            int totalCost = distances[targetId];
            routingTable[targetId] = new RoutingEntry(targetId, nextHop, totalCost);
        }

        return routingTable;
    }
}