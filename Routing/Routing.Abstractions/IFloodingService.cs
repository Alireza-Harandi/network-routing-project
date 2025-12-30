using Routing.Core;

namespace Routing.Abstractions;

public interface IFloodingService
{
    void ProcessLsa(Router router, LSA lsa);
}