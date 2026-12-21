using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.Rules.Tests
{
    /// La fiche piégée (demande de Loïc du 19 décembre 2026 : « il faut que le traître puisse montrer des indices piégés aux autres
    /// quand il reçoit un indice »). Règles : ArcanaGame.Inquiry.cs (TrapOf, Share, SharePerPiste), ArcanaGame.Clues.cs (Depose).
    [Collection("Robots de la carte")]
    public class FichePiegeeTests
    {
        private static readonly string[] Classes = { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent };

        private static ArcanaGame Weak(ulong seed)
        {
            ArcanaCatalog cat = ArcanaContent.Build();
            cat.Balance.FoeHpPercent = 25;   // des anges en papier : on regarde l'enquête, pas le combat
            var g = new ArcanaGame(cat, seed, FlowOptions.GrandMap());
            for (int i = 0; i < 4; i++) g.AddPlayer(Classes[i], "J" + (i + 1));
            g.Start();
            g.AutoBags();
            g.Run.BackroomsDue = false;
            return g;
        }

        private static int Shares(ArcanaGame g, int p) => g.ViewFor(p).seats.First(s => s.player == p).shares;
        private static FicheV Trap(ArcanaGame g) => g.Run.Possessed < 0 ? null : g.ViewFor(g.Run.Possessed).fiches.LastOrDefault(f => f.trap != "");

        /// Les robots ne montrent rien pendant ces essais : c'est l'essai qui montre.
        private static void Quiet(Action body)
        {
            bool was = FlowBot.BotsShowFiches;
            FlowBot.BotsShowFiches = false;
            try { body(); } finally { FlowBot.BotsShowFiches = was; }
        }

        [Fact]
        public void Le_possede_montre_une_fiche_piegee_que_rien_ne_distingue_d_une_vraie()
        {
            Quiet(() =>
            {
                int done = 0;
                for (ulong seed = 1; seed <= 8 && done < 2; seed++)
                {
                    ArcanaGame g = Weak(seed);
                    GridFlowTests.Play(g, seed, x => x.Phase != FlowPhase.Combat && Trap(x) != null && Shares(x, x.Run.Possessed) > 0);
                    if (g.Phase == FlowPhase.Over) continue;
                    int poss = g.Run.Possessed, to = (poss + 1) % 4, loyal = (poss + 2) % 4;
                    FicheV mine = Trap(g);
                    Assert.NotEqual(mine.text, mine.trap);
                    Assert.True(mine.trapFight > 0);
                    // un loyal ne lit aucune version piégée, et ne peut pas en montrer
                    for (int p = 0; p < 4; p++) if (p != poss) Assert.All(g.ViewFor(p).fiches, f => Assert.Equal("", f.trap));
                    if (g.ViewFor(loyal).fiches.Count > 0 && Shares(g, loyal) > 0)
                        Assert.False(g.Apply(FlowIntent.Of(loyal, IntentKind.Share, 0, to, ArcanaGame.ShareTrapped)));
                    g.Drain();
                    int shares = Shares(g, poss), had = g.ViewFor(to).fiches.Count, own = g.ViewFor(poss).fiches.Count;
                    Assert.True(g.Apply(FlowIntent.Of(poss, IntentKind.Share, mine.index, to, ArcanaGame.ShareTrapped)));
                    Assert.Equal(shares - 1, Shares(g, poss));
                    Assert.Equal(own, g.ViewFor(poss).fiches.Count);          // il garde la vraie
                    Assert.Equal(1, g.TrapsShown);
                    FlowView tv = g.ViewFor(to);
                    Assert.Equal(had + 1, tv.fiches.Count);
                    FicheV got = tv.fiches[tv.fiches.Count - 1];
                    Assert.Equal(mine.trap, got.text);                          // ce que le possédé a lu d'avance
                    Assert.Equal(poss, got.from);
                    Assert.Equal(3, got.kind);
                    Assert.Equal("", got.trap);
                    Assert.Equal(mine.nightly, got.nightly);
                    Assert.Equal(mine.slipped, got.slipped);
                    // elle ment : lue contre le procès-verbal, elle écarte le possédé
                    Assert.Contains(tv.reports, r => r.number == got.answer);
                    Assert.Contains(poss, FlowBot.Reads(tv, got));
                    // la table n'en sait rien ; celui qui la reçoit lit la même phrase que pour une vraie fiche ; le possédé relit son piège
                    List<FlowEvent> ev = g.Drain();
                    Assert.DoesNotContain(ev, e => e.vis == 0);
                    Assert.Contains(ev, e => e.forPlayer == to && e.kind == "partage" && e.key == "partage" && e.text == "J" + (poss + 1) + " te montre une fiche.");
                    Assert.Contains(ev, e => e.forPlayer == poss && e.key == "partage_piege" && e.text.Contains(mine.trap));
                    Assert.DoesNotContain(ev, e => e.forPlayer != poss && (e.key == "partage_piege" || e.text.Contains("piég")));
                    // pas deux fois le même piège au même joueur ; la vraie, elle, peut encore lui être montrée (une fois)
                    Assert.Contains(to, g.ViewFor(poss).fiches[mine.index].trapShownTo);
                    if (Shares(g, poss) > 0)
                    {
                        Assert.False(g.Apply(FlowIntent.Of(poss, IntentKind.Share, mine.index, to, ArcanaGame.ShareTrapped)));
                        Assert.True(g.Apply(FlowIntent.Of(poss, IntentKind.Share, mine.index, to)));
                        Assert.Contains(to, g.ViewFor(poss).fiches[mine.index].shownTo);
                    }
                    Assert.False(g.Apply(FlowIntent.Of(poss, IntentKind.Share, mine.index, to)));
                    done++;
                }
                Assert.True(done > 0, "Aucune partie où le possédé tient une piste à piéger");
            });
        }

        [Fact]
        public void Personne_ne_recoit_deux_fois_la_meme_fiche_du_meme_joueur()
        {
            // Vu sur le PC le 19 décembre (graine 31) : le robot du Serpent montrait deux fois la même fiche au même joueur.
            int shown = 0;
            foreach (ulong seed in new ulong[] { 31, 2, 5 })
            {
                ArcanaGame g = Weak(seed);
                GridFlowTests.Play(g, seed, null, x =>
                {
                    for (int p = 0; p < 4; p++)
                    {
                        var got = x.ViewFor(p).fiches.Where(f => f.from >= 0).Select(f => f.from + "|" + f.text).ToList();
                        Assert.Equal(got.Count, got.Distinct().Count());
                    }
                }, 600000);
                shown += g.FichesShown;
            }
            Assert.True(shown > 10, "Les robots n'ont presque rien montré (" + shown + ")");
        }

        [Fact]
        public void Une_piste_de_la_Taupe_donne_le_droit_de_montrer_une_fiche()
        {
            Quiet(() =>
            {
                int seen = 0, whispered = 0;
                for (ulong seed = 1; seed <= 3; seed++)
                {
                    ArcanaGame g = Weak(seed);
                    int[] before = Enumerable.Range(0, 4).Select(p => Shares(g, p)).ToArray();
                    Assert.All(before, b => Assert.Equal(1, b));
                    int reports = 0;
                    GridFlowTests.Play(g, seed, null, x =>
                    {
                        int now = x.ViewFor(0).reports.Count == 0 ? 0 : x.ViewFor(0).reports.Max(r => r.number);
                        if (now == reports) return;
                        reports = now;
                        var last = x.LastPiste();
                        for (int p = 0; p < 4; p++)
                        {
                            int s = Shares(x, p);
                            Assert.Equal(before[p] + (last.HasValue && last.Value.holder == p ? ArcanaGame.SharePerPiste : 0), s);
                            before[p] = s;
                        }
                        if (last.HasValue) seen++;
                    });
                    whispered += g.Drain().Count(e => e.key == "piege_pret" && e.vis == 1);
                }
                Assert.True(seen > 5, "Trop peu de pistes glissées pour juger (" + seen + ")");
                Assert.True(whispered > 0, "Le possédé n'a jamais été prévenu qu'il pouvait piéger sa piste");
            });
        }

        [Fact]
        public void Au_tribunal_le_possede_depose_la_version_piegee()
        {
            Quiet(() =>
            {
                int done = 0;
                for (ulong seed = 1; seed <= 10 && done < 1; seed++)
                {
                    ArcanaGame g = Weak(seed);
                    GridFlowTests.Play(g, seed, x => x.Phase == FlowPhase.Tribunal && x.ViewFor(0).tribunal.stage == 0);
                    if (g.Phase != FlowPhase.Tribunal || Trap(g) == null) continue;
                    int poss = g.Run.Possessed;
                    FicheV mine = Trap(g);
                    for (int p = 0; p < 4; p++)
                    {
                        if (p == poss) continue;
                        if (g.ViewFor(p).fiches.Count > 0) Assert.False(g.Apply(FlowIntent.Of(p, IntentKind.Depose, 0, -1, ArcanaGame.ShareTrapped)));
                        Assert.True(g.Apply(FlowIntent.Of(p, IntentKind.Depose, -1)));
                    }
                    Assert.True(g.Apply(FlowIntent.Of(poss, IntentKind.Depose, mine.index, -1, ArcanaGame.ShareTrapped)));
                    FlowView v = g.ViewFor((poss + 1) % 4);
                    Assert.Equal(1, v.tribunal.stage);
                    DepositionV d = v.tribunal.depositions.First(x => x.player == poss);
                    Assert.False(d.nothing);
                    Assert.Equal(mine.trap, d.fiche.text);
                    Assert.Contains(poss, FlowBot.Reads(v, d.fiche));
                    done++;
                }
                Assert.True(done > 0, "Aucun tribunal où le possédé tient une piste à piéger");
            });
        }
    }
}
