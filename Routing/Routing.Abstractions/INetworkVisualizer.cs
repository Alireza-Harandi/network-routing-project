using Routing.Core;
using System.Collections.Generic;

namespace Routing.Abstractions;

public interface INetworkVisualizer
{
    void UpdateTopology(List<Router> routers);
    void AnimatePacket(string currentRouterId);
}