using Routing.Abstractions;
using Routing.Core;

namespace Routing.Logic;

public class FloodingService(ILogger logger) : IFloodingService
{
    public Lsa GenerateInitialLsa(Router router)
    {
        var lsa = new Lsa(
            OriginId: router.Id,
            SeqNumber: router.CurrentLsaSeq++, 
            Neighbors: [..router.Neighbors]
        );
        router.Lsdb[router.Id] = lsa;
        logger.Log($"[{router.Id}] Created LSA with Seq: {lsa.SeqNumber}");
        return lsa;
    }

    public void ProcessLsa(Router router, Lsa incomingLsa)
    {
        if (incomingLsa.OriginId == router.Id)
            return;

        bool isNewInfo = false;
        
        if (!router.Lsdb.TryGetValue(incomingLsa.OriginId, out var existingLsa))
            isNewInfo = true;
        else
        {
            if (incomingLsa.SeqNumber > existingLsa.SeqNumber)
                isNewInfo = true;
        }

        if (isNewInfo)
        {
            router.Lsdb[incomingLsa.OriginId] = incomingLsa;
            logger.Log($"[{router.Id}] Updated LSDB from {incomingLsa.OriginId} (Seq: {incomingLsa.SeqNumber})");
            FloodToNeighbors(router, incomingLsa);
        }
        else
        {
            logger.Log($"[{router.Id}] Discarded old/duplicate LSA from {incomingLsa.OriginId}");
        }
    }

    private void FloodToNeighbors(Router router, Lsa lsaToFlood)
    {
        router.OutgoingQueue.Enqueue(lsaToFlood);
        logger.Log($"[{router.Id}] Flooding LSA from {lsaToFlood.OriginId} to neighbors queue.");
    }
    
    public void BroadcastLsaUpdate(Router router)
    {
        int currentSeq = 0;
        if (router.Lsdb.TryGetValue(router.Id, out var myOldLsa))
            currentSeq = myOldLsa.SeqNumber;
        
        var newLsa = new Lsa(
            OriginId: router.Id,
            SeqNumber: currentSeq + 1,
            Neighbors: [..router.Neighbors]
        );
        
        router.Lsdb[router.Id] = newLsa;
        logger.Log($"[{router.Id}] Generated UPDATED LSA (Link Change) with Seq: {newLsa.SeqNumber}");
        FloodToNeighbors(router, newLsa);
    }
}