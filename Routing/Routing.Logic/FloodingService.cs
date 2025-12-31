using Routing.Abstractions;
using Routing.Core;

namespace Routing.Logic;

public class FloodingService(ILogger logger) : IFloodingService
{
    public LSA GenerateInitialLsa(Router router)
    {
        var lsa = new LSA(
            OriginId: router.Id,
            SeqNumber: 1,
            Neighbors: [..router.Neighbors]
        );
        
        router.LSDB[router.Id] = lsa;
            
        logger.Log($"[{router.Id}] Created initial LSA with Seq: 1");
        return lsa;
    }

    public void ProcessLsa(Router router, LSA incomingLsa)
    {
        if (incomingLsa.OriginId == router.Id)
            return;

        // ۲. قانون دوم: بررسی وضعیت در LSDB
        bool isNewInfo = false;

        if (!router.LSDB.TryGetValue(incomingLsa.OriginId, out var existingLsa))
            isNewInfo = true;
        else
        {
            if (incomingLsa.SeqNumber > existingLsa.SeqNumber)
                isNewInfo = true;
        }

        if (isNewInfo)
        {
            router.LSDB[incomingLsa.OriginId] = incomingLsa;
            logger.Log($"[{router.Id}] Updated LSDB from {incomingLsa.OriginId} (Seq: {incomingLsa.SeqNumber})");
            FloodToNeighbors(router, incomingLsa);
        }
        else
        {
            logger.Log($"[{router.Id}] Discarded old/duplicate LSA from {incomingLsa.OriginId}");
        }
    }
    
    private void FloodToNeighbors(Router router, LSA lsaToFlood)
    {
        router.OutgoingQueue.Enqueue(lsaToFlood);
        logger.Log($"[{router.Id}] Flooding LSA from {lsaToFlood.OriginId} to neighbors queue.");
    }
}