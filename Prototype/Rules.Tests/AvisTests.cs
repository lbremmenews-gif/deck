using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Vu le 26 décembre en jouant au Trésor du Borgne : le possédé a déplacé la Porte à l'instant où le mini-jeu finissait, et la page « ce que vous avez
    /// gagné » n'est jamais apparue. Un avis ne se perd plus : celui d'avant reste dans la vue de qui n'a pas encore pu le lire.
    public class AvisTests
    {
        private static ArcanaGame Table(ulong seed)
        {
            var g = new ArcanaGame(ArcanaContent.Build(), seed, FlowOptions.GrandMap());
            foreach (string c in new[] { "rat", "crapaud", "hibou", "serpent" }) g.AddPlayer(c);
            g.Start(); g.AutoBags();
            return g;
        }

        private static void Step(ArcanaGame g, int seat, Rng rng)
        {
            if (g.BotStep(seat, rng)) return;
            FlowIntent it = FlowBot.Act(g.ViewFor(seat), rng);
            if (it == null || g.Apply(it)) return;
            if (g.Phase == FlowPhase.Combat) g.Apply(FlowIntent.Of(seat, it.Kind == IntentKind.BossPlay ? IntentKind.BossCommit : IntentKind.EndTurn));
            else if (g.Phase == FlowPhase.Hotel) g.Apply(FlowIntent.Of(seat, IntentKind.HotelReady));
        }

        [Fact]
        public void Aucun_compte_rendu_ne_se_perd()
        {
            int kept = 0; var titles = new HashSet<string>();
            for (int seed = 1; seed <= 8; seed++)
            {
                ArcanaGame g = Table((ulong)(4100 + seed)); var rng = new Rng((ulong)(77 + seed)); int guard = 0;
                var seen = Enumerable.Range(0, 4).Select(i => g.ViewFor(i).notice.id).ToArray();
                while (g.Phase != FlowPhase.Over && guard++ < 30000)
                    for (int p = 0; p < 4 && g.Phase != FlowPhase.Over; p++)
                    {
                        Step(g, p, rng);
                        for (int i = 0; i < 4; i++)
                        {
                            FlowView v = g.ViewFor(i);
                            if (v.notice.id == seen[i]) continue;
                            // tous les avis venus depuis son dernier regard sont là, dans l'ordre, chacun avec de quoi le lire
                            List<NoticeV> all = v.earlier.Where(n => n.id > seen[i]).Append(v.notice).ToList();
                            Assert.Equal(Enumerable.Range(seen[i] + 1, v.notice.id - seen[i]), all.Select(n => n.id));
                            Assert.All(all, n => Assert.True(n.title.Length > 0 && (n.lines.Count > 0 || n.tiles.Count > 0 || n.HasCard), "avis vide : " + n.title));
                            if (all.Count > 1) { kept++; foreach (NoticeV n in all.Take(all.Count - 1)) titles.Add(n.title); }
                            seen[i] = v.notice.id;
                        }
                    }
            }
            Assert.True(kept > 0, "aucun avis n'en a suivi un autre de près : l'essai ne prouve rien");
            Assert.Contains("Le trésor", titles);   // le coffre, chassé par l'Atout derrière la Porte ou par le Gardien qui parle
        }

        [Fact]
        public void La_Porte_deplacee_attend_que_le_compte_rendu_soit_lu()
        {
            ArcanaGame g = Table(31); var rng = new Rng(5); int guard = 0;
            while (g.Phase != FlowPhase.GrandMap && guard++ < 400) for (int p = 0; p < 4 && g.Phase != FlowPhase.GrandMap; p++) Step(g, p, rng);
            Assert.Equal(FlowPhase.GrandMap, g.Phase);
            typeof(ArcanaGame).GetMethod("Notice", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(g, new object[] { "Seau", new[] { "Chacun gagne 40 pièces." } });
            int poss = g.Run.Possessed, other = (poss + 1) % 4, id = g.ViewFor(other).notice.id;
            Assert.True(g.Apply(FlowIntent.Of(poss, IntentKind.Coup, ArcanaGame.CoupDoor, -1)));
            FlowView v = g.ViewFor(other);
            Assert.Equal("La Porte a changé de place", v.notice.title);
            NoticeV before = Assert.Single(v.earlier, n => n.id == id);
            Assert.Equal("Seau", before.title); Assert.Equal(new[] { "Chacun gagne 40 pièces." }, before.lines);
            Assert.DoesNotContain(g.ViewFor(poss).earlier, n => n.id == id);          // lui a fait un geste : sa page était refermée
            Assert.True(g.Apply(FlowIntent.Of(other, IntentKind.MapAck)));
            Assert.Empty(g.ViewFor(other).earlier);                                    // un geste, et les avis d'avant sont de l'histoire ancienne
            Assert.Contains(g.ViewFor((poss + 2) % 4).earlier, n => n.id == id);       // les autres lisent encore
        }
    }
}
