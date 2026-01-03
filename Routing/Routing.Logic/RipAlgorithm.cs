using Routing.Abstractions;
using Routing.Core;
using System.Collections.Generic;

namespace Routing.Logic;

public class RipAlgorithm : IRoutingAlgorithm
{
    private const int Infinity = 100;

    public Dictionary<string, RoutingEntry> CalculateRoutingTable(Dictionary<string, Lsa> lsdb, string currentRouterId)
    {
        var distances = new Dictionary<string, int>();
        var nextHops = new Dictionary<string, string>();

        foreach (var routerId in lsdb.Keys)
        {
            distances[routerId] = (routerId == currentRouterId) ? 0 : Infinity;
            nextHops[routerId] = null;
        }

        int n = lsdb.Count;
        for (int i = 0; i < n - 1; i++)
        {
            foreach (var u in lsdb.Keys)
            {
                if (distances[u] == Infinity) continue;

                if (lsdb.TryGetValue(u, out var lsa))
                {
                    foreach (var link in lsa.Neighbors)
                    {
                        int weight = link.Cost;
                        var v = link.DestinationId;

                        if (distances[u] + weight < distances[v])
                        {
                            distances[v] = distances[u] + weight;
                            nextHops[v] = (u == currentRouterId) ? v : nextHops[u];
                        }
                    }
                }
            }
        }

        var table = new Dictionary<string, RoutingEntry>();
        foreach (var dest in distances.Keys)
        {
            if (dest == currentRouterId || distances[dest] >= Infinity) continue;
            table[dest] = new RoutingEntry(dest, nextHops[dest], distances[dest]);
        }

        return table;
    }
}