namespace Routing.Core;

public record RoutingEntry(string DestinationId, string NextHopId, int TotalCost);