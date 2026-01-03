namespace Routing.Core;

public class Router(string id)
{
    public string Id { get; } = id;
    public List<Link> Neighbors { get; } = new();
    public Dictionary<string, Lsa> Lsdb { get; } = new();
    public Dictionary<string, RoutingEntry> RoutingTable { get; } = new();
    public Queue<Lsa> IncomingLsaQueue { get; } = new();
    public Queue<Lsa> OutgoingQueue { get; } = new();
    
    public int CurrentLsaSeq { get; set; } = 1;

    public void Connect(string neighborId, int cost)
    {
        Neighbors.Add(new Link(neighborId, cost));
    }
}