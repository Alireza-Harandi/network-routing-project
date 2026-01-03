using Routing.Core;

namespace Routing.Abstractions;

public interface IRoutingAlgorithm
{
    Dictionary<string, RoutingEntry> CalculateRoutingTable(Dictionary<string, Lsa> lsdb, string currentRouterId);
}