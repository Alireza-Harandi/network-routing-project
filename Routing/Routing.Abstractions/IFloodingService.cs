using Routing.Core;

namespace Routing.Abstractions;

public interface IFloodingService
{
    void ProcessLsa(Router router, Lsa lsa);
    Lsa GenerateInitialLsa(Router router);
    void BroadcastLsaUpdate(Router router);
}