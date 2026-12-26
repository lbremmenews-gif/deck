using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Les avis en vignettes (Loïc, 21 décembre : « tous les textes c'est tout collé, tout serré… et plus concis aussi »).
    /// Des robots jouent des parties entières ; chaque avis qui n'est pas un lieu ni un vote doit avoir ses vignettes, et peu de mots.
    public class TilesTests
    {
        private readonly Xunit.Abstractions.ITestOutputHelper _out;
        public TilesTests(Xunit.Abstractions.ITestOutputHelper o) { _out = o; }

        [Fact]
        public void Les_avis_des_parties_se_montrent_en_vignettes_courtes()
        {
            var bare = new HashSet<string>();
            var seen = new HashSet<string>();
            var shorts = new HashSet<string>();
            for (ulong seed = 500; seed < 540; seed++)
            {
                var g = new ArcanaGame(ArcanaContent.Build(), seed, FlowOptions.GrandMap());
                foreach (string c in new[] { "rat", "crapaud", "hibou", "serpent" }) g.AddPlayer(c);
                g.Start(); g.AutoBags();
                var rng = new Rng(seed * 7919 + 1);
                int guard = 0, last = 0;
                while (g.Phase != FlowPhase.Over && guard++ < 60000)
                    for (int seat = 0; seat < 4 && g.Phase != FlowPhase.Over; seat++)
                    {
                        if (!g.BotStep(seat, rng))
                        {
                            FlowIntent it = FlowBot.Act(g.ViewFor(seat), rng);
                            if (it == null) continue;
                            bool ok = g.Apply(it);
                            if (!ok && g.Phase == FlowPhase.Combat) g.Apply(FlowIntent.Of(seat, it.Kind == IntentKind.BossPlay ? IntentKind.BossCommit : IntentKind.EndTurn));
                            if (!ok && g.Phase == FlowPhase.Hotel) g.Apply(FlowIntent.Of(seat, IntentKind.HotelReady));
                        }
                        if (g.Phase == FlowPhase.Combat) continue;
                        // la page noire du possédé : ce que Melchisédech emporte au dernier combat, en lignes courtes
                        foreach (string line in g.ViewFor(seat).secret.finalShort) { shorts.Add(line); Assert.True(line.Length <= 62, "dernier combat, ligne trop longue : " + line); }
                        foreach (NoticeV u in g.ViewFor(0).upgrades) { seen.Add(u.title); Assert.InRange(u.sub.Length, 1, 130); }
                        NoticeV n = g.ViewFor(0).notice;
                        if (n == null || n.id == last) continue;
                        last = n.id;
                        if (n.HasCard) continue;
                        if (n.tiles.Count == 0) { bare.Add(n.title); continue; }
                        seen.Add(n.title);
                        Assert.InRange(n.tiles.Count, 1, 8);
                        foreach (TileV t in n.tiles)
                        {
                            Assert.False(string.IsNullOrEmpty(t.big), n.title + " : une vignette sans titre");
                            Assert.True(t.big.Length <= ArcanaGame.TileBigMax, n.title + " : titre trop long : " + t.big);
                            // les cartes, les reliques et les pistes disent leur propre texte ; les autres restent en une phrase courte
                            if (t.kind != "relique" && t.kind != "carte" && t.kind != "piste") Assert.True(t.text.Length <= ArcanaGame.TileTextMax, n.title + " : phrase trop longue : " + t.text);
                        }
                    }
            }
            _out.WriteLine(string.Join(", ", seen));
            Assert.NotEmpty(shorts);
            foreach (string t in new[] { "Le trésor", "Derrière la Porte", "La nuée", "Le Trésor" }) Assert.Contains(t, seen);
            foreach (string t in new[] { "Le trésor", "Derrière la Porte", "La nuée", "Le Trésor", "Le Sacre", "La Révélation", "Les Backrooms", "La Fête foraine", "L'anneau de commandement", "Le Conclave", "La Pilule" }) Assert.DoesNotContain(t, bare);
        }
    }
}
