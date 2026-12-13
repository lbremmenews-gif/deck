using System.Collections.Generic;
using System.Linq;
using Deck.Authority;
using Deck.UI;
using NUnit.Framework;

namespace Deck.Tests
{
    /// <summary>
    /// Le ressenti : les moments forts (« ressenti »), la voix off (« lecteur ») et les jingles sont les mêmes pour les quatre sièges ;
    /// Feel.OnLine avale toutes les lignes d'une partie sans erreur ; le souvenir interdit ne va qu'à son destinataire.
    /// </summary>
    public class FeelTests
    {
        private static Dictionary<int, List<EventLine>> PlayAndLog(ulong seed, bool full)
        {
            var auth = ArcanaAuthority.NewGame(seed, ArcanaAuthority.ClassIds, null, full);
            var logs = auth.Players.ToDictionary(p => p, p => new List<EventLine>());
            void Take(AuthorityUpdate u)
            {
                if (u == null) return;
                foreach (var kv in u.EventsFor) logs[kv.Key].AddRange(kv.Value);
            }
            Take(auth.Start());
            for (int step = 0; step < 60000 && !auth.Over; step++)
            {
                bool acted = false;
                foreach (int p in auth.Players)
                {
                    AuthorityUpdate u = auth.BotStep(p);
                    Take(u);
                    if (u != null && u.Ok) acted = true;
                }
                if (!acted && !auth.Over) Take(auth.AutoBoss());
            }
            Assert.IsTrue(auth.Over, "partie " + seed + " pas finie");
            return logs;
        }

        private static string Sig(EventLine l) => l.kind + "|" + l.key + "|" + l.text + "|" + l.amount + "|" + l.sourceId + "|" + l.targetId;

        [Test]
        public void SharedMomentsAreTheSameForEverySeat()
        {
            Dictionary<int, List<EventLine>> logs = PlayAndLog(5, false);
            string[] shared = { "ressenti", "lecteur", "jingle" };
            List<string> first = null;
            foreach (var kv in logs)
            {
                List<string> mine = kv.Value.Where(l => shared.Contains(l.kind)).Select(Sig).ToList();
                if (first == null) { first = mine; continue; }
                CollectionAssert.AreEqual(first, mine, "le siège " + kv.Key + " ne vit pas les mêmes moments que les autres");
            }
            Assert.IsTrue(first.Any(s => s.StartsWith("ressenti|")), "aucune ligne « ressenti » dans une partie entière");
            Assert.IsTrue(first.Any(s => s.StartsWith("lecteur|")), "aucune ligne « lecteur » dans une partie entière");
            Assert.IsFalse(logs.Values.Any(ls => ls.Any(l => l.kind == "voix_off")), "une ligne brute « voix_off » est arrivée à un écran");
        }

        [Test]
        public void FeelSwallowsEveryLineOfAGame()
        {
            Dictionary<int, List<EventLine>> logs = PlayAndLog(6, false);
            Feel.UnitRect rect = (int id, out UnityEngine.Vector2 c, out UnityEngine.Vector2 s) => { c = new UnityEngine.Vector2(960, 500); s = new UnityEngine.Vector2(200, 300); return id >= 0; };
            int n = 0;
            foreach (EventLine l in logs[0]) { Feel.OnLine(l, rect, n % 3 * 0.1f); n++; }
            Assert.Greater(n, 100);
            Juice.Tick();
            Assert.IsFalse(string.IsNullOrEmpty(Sfx.LastKey), "aucun bruitage demandé sur toute une partie");
        }

        [Test]
        public void ForbiddenMemoryReachesOnlyItsOwner()
        {
            Dictionary<int, List<EventLine>> logs = PlayAndLog(7, false);
            var all = logs.SelectMany(kv => kv.Value.Where(l => l.kind == "souvenir_interdit").Select(l => (seat: kv.Key, line: l))).ToList();
            // Chaque siège a reçu au plus le sien : aucun texte de souvenir n'apparaît en double chez deux sièges.
            foreach (var g in all.GroupBy(x => x.line.text)) Assert.AreEqual(1, g.Select(x => x.seat).Distinct().Count(), "souvenir vu par deux sièges : " + g.Key);
            foreach (var kv in logs) Assert.LessOrEqual(kv.Value.Count(l => l.kind == "souvenir_interdit"), 1, "le siège " + kv.Key + " reçoit plusieurs souvenirs");
        }
    }
}
