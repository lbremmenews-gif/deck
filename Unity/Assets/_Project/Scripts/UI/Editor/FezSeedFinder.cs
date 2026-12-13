using Deck.Authority;
using UnityEngine;

namespace Deck.UI.Editor
{
    /// <summary>Cherche des graines de partie courte où l'événement « Le Fez » sort (outil de test, en ligne de commande).</summary>
    public static class FezSeedFinder
    {
        public static void Find()
        {
            int found = 0;
            for (int seed = 1; seed <= 400 && found < 6; seed++)
            {
                var a = ArcanaAuthority.NewGame((ulong)(uint)seed, ArcanaAuthority.ClassIds, null, false);
                a.Start();
                bool fezEvent = false;
                for (int i = 0; i < 40000 && !a.Over; i++)
                {
                    bool acted = false;
                    foreach (int p in a.Players)
                    {
                        AuthorityUpdate u = a.BotStep(p);
                        if (u != null && u.Ok) acted = true;
                    }
                    PlayerView v = a.ViewFor(0);
                    if (v.hasFlow && v.flow != null && v.phase == "Event" && v.flow.evt.id == "fez") fezEvent = true;
                    if (fezEvent && v.flow.fez >= 0) break;
                    if (!acted) break;
                }
                if (fezEvent) { found++; Debug.Log("[FEZ] graine " + seed + " porteur " + a.ViewFor(0).flow.fez); }
            }
            Debug.Log("[FEZ] fin, " + found + " graines");
        }
    }
}
