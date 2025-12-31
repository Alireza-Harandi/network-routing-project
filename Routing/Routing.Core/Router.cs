namespace Routing.Core;

public class Router(string id)
{
    public string Id { get; } = id;
    public List<Link> Neighbors { get; } = new();
    public Dictionary<string, LSA> LSDB { get; } = new();
    public Dictionary<string, RoutingEntry> RoutingTable { get; } = new();
    public Queue<LSA> IncomingLsaQueue { get; } = new();
    public Queue<LSA> OutgoingQueue { get; } = new();
    public void Connect(string neighborId, int cost)
    {
        Neighbors.Add(new Link(neighborId, cost));
    }
}