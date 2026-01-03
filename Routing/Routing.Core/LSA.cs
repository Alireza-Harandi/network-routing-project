namespace Routing.Core;

public record Lsa(string OriginId, int SeqNumber, List<Link> Neighbors);