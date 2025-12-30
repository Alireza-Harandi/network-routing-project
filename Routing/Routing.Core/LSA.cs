namespace Routing.Core;

public record LSA(string OriginId, int SeqNumber, List<Link> Neighbors);