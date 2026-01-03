using Routing.Abstractions;
using Routing.Core;
using System.Collections.Generic;
using System.Linq;

namespace Routing.Logic;

public class DijkstraAlgorithm : IRoutingAlgorithm
{
    public Dictionary<string, RoutingEntry> CalculateRoutingTable(Dictionary<string, Lsa> lsdb, string currentRouterId)
    {
        var distances = new Dictionary<string, int>();
        var previous = new Dictionary<string, List<string>>(); 
        var priorityQueue = new PriorityQueue<string, int>();
        var visited = new HashSet<string>();

        foreach (var routerId in lsdb.Keys)
        {
            distances[routerId] = (routerId == currentRouterId) ? 0 : int.MaxValue;
            previous[routerId] = new List<string>();
            if (routerId == currentRouterId) priorityQueue.Enqueue(routerId, 0);
        }

        while (priorityQueue.Count > 0)
        {
            if (!priorityQueue.TryDequeue(out var u, out var currentDist)) break;
            if (!visited.Add(u)) continue;
            if (currentDist == int.MaxValue) break;

            if (lsdb.TryGetValue(u, out var lsa))
            {
                foreach (var link in lsa.Neighbors)
                {
                    if (!lsdb.ContainsKey(link.DestinationId)) continue;

                    int newDist = currentDist + link.Cost;
                    var v = link.DestinationId;

                    if (newDist < distances[v])
                    {
                        distances[v] = newDist;
                        previous[v] = new List<string> { u }; 
                        priorityQueue.Enqueue(v, newDist);
                    }
                    else if (newDist == distances[v])
                    {
                        previous[v].Add(u); 
                    }
                }
            }
        }

        return BuildEcmpTable(distances, previous, currentRouterId);
    }

    private Dictionary<string, RoutingEntry> BuildEcmpTable(Dictionary<string, int> distances, Dictionary<string, List<string>> previous, string startNode)
    {
        var table = new Dictionary<string, RoutingEntry>();

        foreach (var targetId in distances.Keys)
        {
            if (targetId == startNode || distances[targetId] == int.MaxValue) continue;

            var allNextHops = new HashSet<string>();
            FindNextHopsRecursive(targetId, startNode, previous, allNextHops);

            string nextHopPath = string.Join(", ", allNextHops);
            table[targetId] = new RoutingEntry(targetId, nextHopPath, distances[targetId]);
        }
        return table;
    }

    private void FindNextHopsRecursive(string current, string startNode, Dictionary<string, List<string>> previous, HashSet<string> nextHops)
    {
        foreach (var parent in previous[current])
        {
            if (parent == startNode)
                nextHops.Add(current);
            else
                FindNextHopsRecursive(parent, startNode, previous, nextHops);
        }
    }
}