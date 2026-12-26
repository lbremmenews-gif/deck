using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Les événements d'une partie à l'autre (retour de Loïc du 19 décembre 2026 : « j'ai l'impression de toujours voir les mêmes events »).
    public class EvenementsVariesTests
    {
        private static readonly string[] Four = { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent };

        private static ArcanaGame Play(ulong seed, List<string> recent)
        {
            FlowOptions opt = FlowOptions.GrandMap();
            opt.Live = false;   // sans les mini-jeux (MiniJeuxTests) : ce sont les événements du catalogue qu'on regarde ici
            opt.RecentEvents = recent;
            var g = new ArcanaGame(Deck.FlowTests.FlowTests.SoftBlows(), seed, opt);   // coups d'avant le 19 décembre : les robots doivent aller assez loin pour croiser des événements
            foreach (string c in Four) g.AddPlayer(c);
            g.Start(); g.AutoBags();
            var rng = new Rng(seed * 7919 + 1);
            int guard = 0;
            while (g.Phase != FlowPhase.Over && guard++ < 60000)
                for (int seat = 0; seat < 4 && g.Phase != FlowPhase.Over; seat++)
                {
                    if (g.BotStep(seat, rng)) continue;
                    FlowIntent it = FlowBot.Act(g.ViewFor(seat), rng);
                    if (it == null) continue;
                    bool ok = g.Apply(it);
                    if (!ok && g.Phase == FlowPhase.Combat) g.Apply(FlowIntent.Of(seat, it.Kind == IntentKind.BossPlay ? IntentKind.BossCommit : IntentKind.EndTurn));
                    if (!ok && g.Phase == FlowPhase.Hotel) g.Apply(FlowIntent.Of(seat, IntentKind.HotelReady));
                }
            return g;
        }

        [Fact]
        public void Une_table_ne_revoit_pas_les_evenements_des_parties_d_avant()
        {
            // 18 parties (12 avant le 24 décembre) : 1,1 événement par partie en moyenne sur 60 graines, douze ne suffisaient plus à le voir
            var recent = new List<string>(); var seen = new List<string>(); int games = 0;
            for (ulong seed = 300; seed < 318; seed++)
            {
                ArcanaGame g = Play(seed, new List<string>(recent));
                // jamais un événement des deux ou trois parties d'avant ; plus loin, seulement quand la table a tout vu
                Assert.Empty(g.EventsShown.Intersect(recent.Skip(System.Math.Max(0, recent.Count - 12))));
                Assert.Equal(g.EventsShown.Count, g.EventsShown.Distinct().Count());
                seen.AddRange(g.EventsShown);
                recent = ArcanaGame.Remember(recent, g.EventsShown);
                games++;
            }
            // et il en sort assez pour que la partie ait ses événements : plus d'un par partie en moyenne
            Assert.True(seen.Count > games, seen.Count + " événements en " + games + " parties");
            // la moitié des cases libres sont des mystères : un événement revient quand la table a vu tous les autres, jamais avant deux ou trois parties (vérifié plus haut)
            int distinct = seen.Distinct().Count();
            Assert.True(distinct >= System.Math.Min(seen.Count, 30), distinct + " événements différents sur " + seen.Count);
        }

        /// Loïc, 19 décembre : « j'ai l'impression qu'il n'y a pas les événements conspirationnistes […] Je veux vraiment les voir dans le jeu. »
        [Fact]
        public void Les_complots_sortent_plus_souvent_que_les_autres_evenements()
        {
            var cat = ArcanaContent.Build();
            Assert.All(ArcanaGame.ComplotIds, id => Assert.True(cat.Events.ContainsKey(id), id));
            // 17 dans le jeu de base, 3 de plus sur les Pages du Livre (L'Atlantide, La Phalène, Le Cercle dans les Blés)
            Assert.Equal(17, ArcanaGame.ComplotIds.Count(id => cat.Events[id].Page == 0));
            Assert.Equal(20, ArcanaGame.ComplotIds.Length);
            int complots = 0, others = 0;
            for (ulong seed = 500; seed < 540; seed++)
                foreach (string id in Play(seed, new List<string>()).EventsShown)
                    if (ArcanaGame.IsComplot(id)) complots++; else if (cat.Events.TryGetValue(id, out VoteEvent ev) && !ev.Unique) others++;   // un lieu (« lieu_boite ») n'est pas un récit
            Assert.True(complots >= 20, complots + " complots en 40 parties");
            Assert.True(complots > others * 2, complots + " complots pour " + others + " autres événements");
        }

        [Fact]
        public void Quand_tout_a_ete_vu_le_tirage_reprend_dans_tout_le_catalogue()
        {
            var all = ArcanaContent.Build().Events.Keys.ToList();
            int shown = 0;
            for (ulong seed = 400; seed < 404; seed++) shown += Play(seed, all).EventsShown.Count;
            Assert.True(shown > 0);
        }

        [Fact]
        public void La_memoire_garde_les_plus_recents()
        {
            List<string> m = ArcanaGame.Remember(new[] { "a", "b", "c" }, new[] { "b", "d" }, 3);
            Assert.Equal(new[] { "c", "b", "d" }, m);
            Assert.Empty(ArcanaGame.Remember(null, null));
        }
    }
}
