using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Les règles nouvelles des événements les plus plats (10 décembre au soir, « comme pour les Backrooms ») :
    /// la Balance juste, la Gamelle (poule mouillée), le Trou (ordalie), l'Onction (le possédé sait).
    public class EvenementsPlatsTests
    {
        private static readonly ArcanaCatalog Cat = ArcanaContent.Build();
        private static readonly string[] Four = { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent };

        private static ArcanaRun Run(int possessed = 1, ulong seed = 5)
        {
            var run = new ArcanaRun(Cat, new Rng(seed));
            foreach (string c in Four) run.AddPlayer(c);
            if (possessed >= 0) run.SetPossessed(possessed);
            foreach (HeroLoadout l in run.Party) l.Hp = 30;
            return run;
        }

        private static EventOutcome Play(ArcanaRun run, string id, int[] ballots, bool spoil = false)
        {
            VoteEvent ev = Cat.Events[id];
            VoteSession v = run.OpenVote(ev);
            for (int i = 0; i < ballots.Length; i++) Assert.True(v.Cast(i, ballots[i]));
            if (spoil) v.SetSpoil(run.Possessed, true);
            return run.ResolveEvent(ev, v);
        }

        private static int Ups(HeroLoadout l) => l.Deck.Count(c => c.Up);

        [Fact]
        public void La_Balance_droite_paie_tout_le_monde_et_penchee_seulement_le_cote_lourd()
        {
            ArcanaRun run = Run();
            EventOutcome o = Play(run, "balance", new[] { 0, 1, 0, 1 });
            Assert.False(o.Spoiled);
            Assert.Equal(new[] { 2, 2 }, o.Counts);
            foreach (HeroLoadout l in run.Party) { Assert.Equal(30 + Cat.Balance.ScalesEvenHeal, l.Hp); Assert.Equal(Cat.Balance.ScalesEvenUp, Ups(l)); }

            // trois à gauche : seuls les PV de gauche, et le possédé (siège 1) qui a fait pencher est noté en privé pour les indices
            ArcanaRun left = Run();
            EventOutcome o2 = Play(left, "balance", new[] { 0, 0, 0, 1 });
            Assert.True(o2.Spoiled);
            Assert.Equal(0, o2.Winner);
            Assert.Equal(1, o2.SpoiledBy);
            Assert.DoesNotContain(o2.Lines, s => s.Contains(left.Party[1].Name));
            foreach (HeroLoadout l in left.Party) { Assert.Equal(30 + Cat.Balance.ScalesLeftHeal, l.Hp); Assert.Equal(0, Ups(l)); }

            // trois à droite : seulement la carte améliorée
            ArcanaRun right = Run();
            EventOutcome o3 = Play(right, "balance", new[] { 1, 0, 1, 1 });
            Assert.Equal(1, o3.Winner);
            Assert.Equal(-1, o3.SpoiledBy);   // le possédé était du côté léger
            foreach (HeroLoadout l in right.Party) { Assert.Equal(30, l.Hp); Assert.Equal(Cat.Balance.ScalesRightUp, Ups(l)); }
        }

        [Fact]
        public void La_Gamelle_partage_si_personne_ne_se_sert_nomme_le_gourmand_et_se_renverse_a_deux()
        {
            ArcanaRun run = Run();
            EventOutcome o = Play(run, "gamelle", new[] { 0, 0, 0, 0 });
            Assert.False(o.Spoiled);
            Assert.Empty(o.Named);
            Assert.All(run.Party, l => Assert.Equal(30 + Cat.Balance.GamelleShare, l.Hp));

            ArcanaRun solo = Run();
            EventOutcome o2 = Play(solo, "gamelle", new[] { 0, 0, 1, 0 });
            Assert.True(o2.Spoiled);
            Assert.Equal(new[] { 2 }, o2.Named);
            Assert.Equal(2, o2.Designated);
            Assert.Contains(o2.Lines, s => s.Contains(solo.Party[2].Name));
            Assert.Equal(30 + Cat.Balance.GamelleSolo, solo.Party[2].Hp);
            Assert.Equal(30, solo.Party[0].Hp);

            ArcanaRun two = Run();
            EventOutcome o3 = Play(two, "gamelle", new[] { 0, 1, 1, 0 });
            Assert.Equal(new[] { 1, 2 }, o3.Named);
            Assert.Equal(1, o3.SpoiledBy);
            Assert.Equal(30 - Cat.Balance.GamelleSpill, two.Party[1].Hp);
            Assert.Equal(30 - Cat.Balance.GamelleSpill, two.Party[2].Hp);
            Assert.Equal(30, two.Party[0].Hp);
        }

        [Fact]
        public void Le_Trou_ne_mord_jamais_le_possede_sauf_s_il_le_veut_et_epargne_parfois_un_loyal()
        {
            // le possédé (siège 1) désigné : indemne, sauf s'il a demandé à être mordu
            ArcanaRun run = Run();
            EventOutcome o = Play(run, "trou", new[] { 1, 0, 1, 1 });
            Assert.Equal(1, o.Designated);
            Assert.True(o.Spoiled);
            Assert.Equal(30, run.Party[1].Hp);
            Assert.Equal(0, Ups(run.Party[1]));
            foreach (int i in new[] { 0, 2, 3 }) Assert.Equal(Cat.Balance.TrouUp, Ups(run.Party[i]));

            ArcanaRun bit = Run();
            EventOutcome o2 = Play(bit, "trou", new[] { 1, 0, 1, 1 }, spoil: true);
            Assert.False(o2.Spoiled);
            Assert.Equal(30 - Cat.Balance.TrouBite, bit.Party[1].Hp);

            // un loyal : mordu le plus souvent, épargné à peu près une fois sur trois
            int bitten = 0;
            for (ulong seed = 1; seed <= 60; seed++)
            {
                ArcanaRun r = Run(1, seed);
                Play(r, "trou", new[] { 2, 2, 2, 0 });
                if (r.Party[2].Hp < 30) bitten++;
            }
            Assert.InRange(bitten, 30, 52);
        }

        [Fact]
        public void L_Onction_bonne_fiole_trois_combats_d_energie_mauvaise_fiole_des_PV_en_moins()
        {
            ArcanaRun run = Run();
            VoteEvent ev = Cat.Events["onction"];
            VoteSession v = run.OpenVote(ev);
            int good = run.VialGood;
            for (int i = 0; i < 4; i++) v.Cast(i, good);
            EventOutcome o = run.ResolveEvent(ev, v);
            Assert.False(o.Spoiled);
            Assert.All(run.Party, l => Assert.Equal(Cat.Balance.VialFights, l.AnointFights));
            for (int n = 0; n < Cat.Balance.VialFights; n++)
            {
                ArcanaCombat k = run.StartCombat("marge");
                Assert.Equal(Cat.Balance.Energy + 1, k.Hero(0).Energy);
            }
            ArcanaCombat after = run.StartCombat("marge");
            Assert.Equal(Cat.Balance.Energy, after.Hero(0).Energy);

            ArcanaRun bad = Run();
            VoteSession v2 = bad.OpenVote(ev);
            int wrong = 1 - bad.VialGood;
            v2.Cast(0, wrong); v2.Cast(1, wrong); v2.Cast(2, wrong); v2.Cast(3, 1 - wrong);
            EventOutcome o2 = bad.ResolveEvent(ev, v2);
            Assert.True(o2.Spoiled);
            Assert.Equal(1, o2.SpoiledBy);
            Assert.All(bad.Party, l => Assert.Equal(30 - Cat.Balance.VialBad, l.Hp));
            Assert.Contains(o2.Lines, s => s.Contains(ev.Options[bad.VialGood].Label));   // la table apprend laquelle était la bonne
        }

        // ---------------------------------------------------------------- dans le déroulé

        private static ArcanaGame Open(string id, ulong seed = 5)
        {
            ArcanaGame g = GridFlowTests.NewGame(seed);
            foreach (HeroLoadout l in g.Run.Party) l.Hp = 30;
            g.ForceEvent(id);
            Assert.Equal(FlowPhase.Event, g.Phase);
            g.Drain();
            return g;
        }

        [Fact]
        public void A_l_Onction_seul_le_possede_lit_quelle_fiole_est_la_bonne()
        {
            ArcanaGame g = Open("onction");
            for (int i = 0; i < 4; i++)
            {
                FlowView v = g.ViewFor(i);
                Assert.Equal(2, v.evt.options.Count);
                Assert.NotEmpty(v.evt.rules);
                bool hint = v.evt.options.Any(o => o.text.StartsWith("Tu le sais"));
                Assert.Equal(i == g.Run.Possessed, hint);
                if (hint) Assert.Equal(g.Run.VialGood, v.evt.options.First(o => o.text.StartsWith("Tu le sais")).index);
            }
        }

        [Fact]
        public void Au_Trou_le_possede_a_un_bouton_gratuit_pour_se_laisser_mordre()
        {
            ArcanaGame g = Open("trou");
            int poss = g.Run.Possessed;
            int dime = g.Run.Dime;
            FlowView pv = g.ViewFor(poss);
            Assert.True(pv.evt.canSpoil);
            Assert.Equal("Se laisser mordre quand même", pv.evt.spoilLabel);
            for (int i = 0; i < 4; i++) if (i != poss) Assert.False(g.ViewFor(i).evt.canSpoil);
            Assert.True(g.Apply(FlowIntent.Of(poss, IntentKind.Spoil, 1)));
            for (int i = 0; i < 4; i++) Assert.True(g.Apply(FlowIntent.Of(i, IntentKind.VoteEvent, poss)));
            Assert.NotEqual(FlowPhase.Event, g.Phase);
            Assert.Equal(30 - Cat.Balance.TrouBite, g.Run.Party[poss].Hp);
            Assert.Equal(dime, g.Run.Dime);   // gratuit
        }
    }
}
