using Deck.Authority;
using UnityEngine;

namespace Deck.UI.Editor
{
    /// <summary>
    /// Cherche des graines de partie complète où le coffre de reliques (événement, étape 2), l'insigne (étape 3),
    /// une règle en clair ou Le Pari sortent tôt (outil de test, en ligne de commande).
    /// </summary>
    public static class RelicSeedFinder
    {
        public static void Find()
        {
            bool saved = ArcanaAuthority.RelicScreens;
            ArcanaAuthority.RelicScreens = true;
            for (int seed = 1; seed <= 120; seed++)
            {
                var a = ArcanaAuthority.NewGame((ulong)(uint)seed, ArcanaAuthority.ClassIds, null, true);
                a.Start();
                int chest = -1, ins = -1, rules = -1, wager = -1, hotel = -1;
                for (int i = 0; i < 60000 && !a.Over; i++)
                {
                    bool acted = false;
                    foreach (int p in a.Players)
                    {
                        AuthorityUpdate u = a.BotStep(p);
                        if (u != null && u.Ok) acted = true;
                    }
                    PlayerView v = a.ViewFor(0);
                    if (v.hasFlow && v.flow != null)
                    {
                        var e = v.flow.evt;
                        bool ev = v.flow.phase == (int)Deck.Rules.Flow.FlowPhase.Event && e != null;
                        if (hotel < 0 && v.phase == "Camp") hotel = i;
                        if (chest < 0 && ev && e.stage == 2) chest = i;
                        if (ins < 0 && ev && e.stage == 3) ins = i;
                        if (rules < 0 && ev && e.stage == 0 && !string.IsNullOrEmpty(e.rules)) rules = i;
                        if (wager < 0 && v.flow.combat != null && v.flow.combat.wager) wager = i;
                    }
                    if (chest >= 0 && ins >= 0 && rules >= 0 && wager >= 0) break;
                    if (!acted) break;
                }
                if (chest >= 0 || ins >= 0)
                    Debug.Log("[RELIQUES] graine " + seed + " hôtel " + hotel + " coffre " + chest + " insigne " + ins + " règle " + rules + " pari " + wager);
            }
            ArcanaAuthority.RelicScreens = saved;
            Debug.Log("[RELIQUES] fin");
        }
    }
}
