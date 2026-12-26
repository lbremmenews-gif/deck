using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.Rules.Tests
{
    /// « Les Backrooms » (demande de Loïc du 10 décembre) : événement rare. Micros coupés, chacun choisit une porte en secret.
    /// Ceux qui se retrouvent boivent l'eau d'amande ; celui qui se perd ressort avec « Déjà-vu ».
    public class BackroomsTests
    {
        private static readonly ArcanaCatalog Cat = ArcanaContent.Build();

        private static bool Act(ArcanaGame g, int seat, IntentKind k, int a = -1) => g.Apply(FlowIntent.Of(seat, k, a));

        /// Une partie sur la grande carte, l'événement ouvert, tout le monde à 30 PV, sans bouteilles vides par accident.
        private static ArcanaGame Open(ulong seed = 5, int mishap = 0, FlowOptions opt = null)
        {
            ArcanaGame g = GridFlowTests.NewGame(seed, opt);
            g.Run.Catalog.Balance.BackroomsMishapPercent = mishap;
            foreach (HeroLoadout l in g.Run.Party) l.Hp = 30;
            g.ForceEvent(ArcanaGame.BackroomsId);
            Assert.Equal(FlowPhase.Event, g.Phase);
            g.Drain();
            return g;
        }

        private static int Loyal(ArcanaGame g, int skip = -1) => Enumerable.Range(0, 4).First(i => i != g.Run.Possessed && i != skip);

        [Fact]
        public void On_se_tait_et_les_portes_ne_sont_pas_rangees_pareil_chez_tout_le_monde()
        {
            bool differs = false;
            for (ulong seed = 1; seed <= 12; seed++)
            {
                ArcanaGame g = Open(seed);
                var orders = new List<string>();
                for (int i = 0; i < 4; i++)
                {
                    FlowView v = g.ViewFor(i);
                    Assert.Equal("backrooms", v.evt.id);
                    Assert.Equal(1, v.evt.mode);          // bulletin secret
                    Assert.True(v.evt.doors);
                    Assert.True(v.evt.silence);
                    Assert.False(v.evt.vocal);
                    Assert.False(v.voiceChat);            // le vocal du jeu ne s'ouvre pas : on se tait
                    Assert.Equal(30, v.evt.discussSeconds);
                    Assert.Empty(v.evt.ballots);
                    Assert.Equal(new[] { 0, 1, 2 }, v.evt.options.Select(o => o.index).OrderBy(x => x).ToArray());
                    Assert.Equal(i == g.Run.Possessed, v.evt.canSpoil);
                    if (i == g.Run.Possessed) Assert.Contains("bu", v.evt.spoilLabel);
                    orders.Add(string.Join("", v.evt.options.Select(o => o.index)));
                    // l'ordre d'un joueur ne bouge pas d'une lecture à l'autre
                    Assert.Equal(orders[i], string.Join("", g.ViewFor(i).evt.options.Select(o => o.index)));
                }
                if (orders.Distinct().Count() > 1) differs = true;
            }
            Assert.True(differs, "Les portes sont rangées dans le même ordre chez tout le monde.");
        }

        [Fact]
        public void A_quatre_derriere_la_meme_porte_chacun_recupere_20_PV()
        {
            ArcanaGame g = Open();
            for (int i = 0; i < 4; i++) Assert.True(Act(g, i, IntentKind.VoteEvent, 2));
            Assert.NotEqual(FlowPhase.Event, g.Phase);   // l'événement est fini, la carte reprend
            for (int i = 0; i < 4; i++)
            {
                Assert.Equal(50, g.Run.Party[i].Hp);
                Assert.Equal(0, g.Run.Party[i].DejaVu);
                Assert.Equal(0, g.ViewFor(0).seats[i].dejaVu);
            }
            List<FlowEvent> fx = g.Drain().Where(e => e.kind == "backrooms").ToList();
            Assert.Equal(4, fx.Count);
            Assert.All(fx, e => { Assert.Equal(20, e.amount); Assert.Equal("2", e.card); });
        }

        [Fact]
        public void L_eau_ne_depasse_pas_les_PV_max()
        {
            ArcanaGame g = Open();
            int max = g.Run.MaxHpOf(0);
            g.Run.Party[0].Hp = max - 3;
            for (int i = 0; i < 4; i++) Assert.True(Act(g, i, IntentKind.VoteEvent, 0));
            Assert.Equal(max, g.Run.Party[0].Hp);
            Assert.Equal(3, g.Drain().First(e => e.kind == "backrooms" && e.target == 0).amount);
        }

        [Fact]
        public void Deux_se_retrouvent_deux_se_perdent_et_tout_le_monde_le_voit()
        {
            ArcanaGame g = Open();
            Assert.True(Act(g, 0, IntentKind.VoteEvent, 0));
            Assert.True(Act(g, 1, IntentKind.VoteEvent, 0));
            Assert.True(Act(g, 2, IntentKind.VoteEvent, 1));
            // tant que tout le monde n'a pas choisi, rien ne se sait
            Assert.Equal(3, g.ViewFor(3).evt.votedCount);
            Assert.Empty(g.ViewFor(3).evt.ballots);
            Assert.True(Act(g, 3, IntentKind.VoteEvent, 2));
            Assert.Equal(40, g.Run.Party[0].Hp);
            Assert.Equal(40, g.Run.Party[1].Hp);
            Assert.Equal(30, g.Run.Party[2].Hp);
            Assert.Equal(30, g.Run.Party[3].Hp);
            for (int s = 0; s < 4; s++)
            {
                FlowView v = g.ViewFor(s);
                Assert.Equal(new[] { 0, 0, 3, 3 }, v.seats.Select(x => x.dejaVu).ToArray());
            }
            List<FlowEvent> fx = g.Drain().Where(e => e.kind == "backrooms").OrderBy(e => e.target).ToList();
            Assert.Equal(new[] { 10, 10, -1, -1 }, fx.Select(e => e.amount).ToArray());

        }

        [Fact]
        public void Le_possede_qui_retrouve_quelqu_un_peut_avoir_tout_bu_et_rien_ne_le_nomme()
        {
            ArcanaGame g = Open(opt: GridFlowTests.OldPossessed());   // le possédé d'avant : boire coûte 1 Dîme
            int p = g.Run.Possessed, ally = Loyal(g), other = Loyal(g, ally);
            int last = Enumerable.Range(0, 4).First(i => i != p && i != ally && i != other);
            g.Run.Dime = 2;
            Assert.False(Act(g, ally, IntentKind.Spoil, 1));   // seul le possédé a ce bouton
            Assert.True(Act(g, p, IntentKind.Spoil, 1));
            Assert.True(g.ViewFor(p).evt.spoil);
            Assert.True(Act(g, p, IntentKind.VoteEvent, 1));
            Assert.True(Act(g, ally, IntentKind.VoteEvent, 1));
            Assert.True(Act(g, other, IntentKind.VoteEvent, 0));
            Assert.True(Act(g, last, IntentKind.VoteEvent, 0));
            Assert.Equal(1, g.Run.Dime);
            Assert.Equal(30, g.Run.Party[p].Hp);
            Assert.Equal(30, g.Run.Party[ally].Hp);      // les bouteilles étaient vides
            Assert.Equal(40, g.Run.Party[other].Hp);     // l'autre porte a bu
            Assert.Equal(40, g.Run.Party[last].Hp);
            // le compte rendu est le même pour tout le monde, et ne dit pas qui a bu
            string seen = string.Join(" ", g.ViewFor(ally).notice.lines);
            Assert.Contains("vides", seen);
            Assert.Equal(seen, string.Join(" ", g.ViewFor(p).notice.lines));
            Assert.DoesNotContain("possédé", seen);
            Assert.DoesNotContain("Dîme", seen);
        }

        [Fact]
        public void Avec_les_trois_yeux_tout_boire_ne_coute_rien_au_possede()
        {
            ArcanaGame g = Open();
            Assert.True(g.Run.Eyes);
            int p = g.Run.Possessed, ally = Loyal(g), other = Loyal(g, ally);
            int last = Enumerable.Range(0, 4).First(i => i != p && i != ally && i != other);
            Assert.True(Act(g, p, IntentKind.Spoil, 1));
            Assert.True(Act(g, p, IntentKind.VoteEvent, 1));
            Assert.True(Act(g, ally, IntentKind.VoteEvent, 1));
            Assert.True(Act(g, other, IntentKind.VoteEvent, 0));
            Assert.True(Act(g, last, IntentKind.VoteEvent, 0));
            Assert.Equal(0, g.Run.Dime);
            Assert.Equal(30, g.Run.Party[ally].Hp);      // les bouteilles étaient vides
            Assert.Equal(40, g.Run.Party[other].Hp);
            Assert.DoesNotContain("Dîme", string.Join(" ", g.ViewFor(ally).notice.lines));
        }

        [Fact]
        public void Seul_derriere_sa_porte_le_possede_ne_boit_rien_et_ne_paie_rien()
        {
            ArcanaGame g = Open();
            int p = g.Run.Possessed;
            g.Run.Dime = 2;
            Assert.True(Act(g, p, IntentKind.Spoil, 1));
            for (int i = 0; i < 4; i++) Assert.True(Act(g, i, IntentKind.VoteEvent, i == p ? 2 : 0));
            Assert.Equal(2, g.Run.Dime);
            Assert.Equal(3, g.Run.Party[p].DejaVu);
            Assert.All(Enumerable.Range(0, 4).Where(i => i != p), i => Assert.Equal(45, g.Run.Party[i].Hp));
        }

        [Fact]
        public void Les_bouteilles_sont_parfois_vides_toutes_seules()
        {
            ArcanaGame g = Open(5, 100);
            int before = g.Run.Dime;
            for (int i = 0; i < 4; i++) Assert.True(Act(g, i, IntentKind.VoteEvent, 1));
            Assert.All(g.Run.Party, l => Assert.Equal(30, l.Hp));
            Assert.Equal(before, g.Run.Dime);
        }

        // ---------------------------------------------------------------- Déjà-vu au combat

        private static ArcanaCombat Fight(int dejaVu)
        {
            var k = new ArcanaCombat(Cat, new Rng(42));
            HeroLoadout l = HeroLoadout.Starter(Cat, ArcanaContent.Crapaud);
            l.DejaVu = dejaVu;
            k.AddHero(l);
            k.AddHero(HeroLoadout.Starter(Cat, ArcanaContent.Hibou));
            k.Start("marge");
            return k;
        }

        private static int Give(ArcanaCombat k, int hero, string cardId)
        {
            HeroUnit h = k.Hero(hero);
            h.Hand.Add(new CardInst { Def = Cat.Cards[cardId] });
            return h.Hand.Count - 1;
        }

        [Fact]
        public void Deja_vu_la_premiere_carte_du_tour_est_jouee_deux_fois_pas_la_suivante()
        {
            ArcanaCombat k = Fight(3);
            FoeUnit f = k.AliveFoes.First();
            f.Hp = f.MaxHp = 200; f.Armor = 0;
            int hp = f.Hp, d = Cat.Cards["langue"].Effects[0].Amount;
            Assert.True(k.Play(0, Give(k, 0, "langue"), f.Id));
            Assert.Equal(hp - 2 * d, f.Hp);
            Assert.True(k.Play(0, Give(k, 0, "langue"), f.Id));
            Assert.Equal(hp - 3 * d, f.Hp);
            // son voisin n'a rien
            ArcanaCombat k2 = Fight(0);
            FoeUnit f2 = k2.AliveFoes.First();
            f2.Hp = f2.MaxHp = 200; f2.Armor = 0;
            Assert.True(k2.Play(0, Give(k2, 0, "langue"), f2.Id));
            Assert.Equal(200 - d, f2.Hp);
        }

        [Fact]
        public void Deja_vu_le_premier_coup_du_tour_est_recu_deux_fois_pas_le_suivant()
        {
            ArcanaCombat k = Fight(3);
            FoeUnit f = k.AliveFoes.First();
            HeroUnit h = k.Hero(0), mate = k.Hero(1);
            h.Armor = 0; mate.Armor = 0;
            int hp = h.Hp, hp2 = mate.Hp;
            k.FoeStrikes(f, h, 4);
            Assert.Equal(hp - 8, h.Hp);
            k.FoeStrikes(f, h, 4);
            Assert.Equal(hp - 12, h.Hp);
            k.FoeStrikes(f, mate, 4);
            Assert.Equal(hp2 - 4, mate.Hp);
            Assert.Contains(k.StatusesOf(h), s => s.Id == "deja_vu" && s.Amount == 3);
            Assert.DoesNotContain(k.StatusesOf(mate), s => s.Id == "deja_vu");
        }

        [Fact]
        public void Deja_vu_l_armure_pare_aussi_le_coup_qui_revient()
        {
            ArcanaCombat k = Fight(1);
            FoeUnit f = k.AliveFoes.First();
            HeroUnit h = k.Hero(0);
            h.Armor = 6;
            int hp = h.Hp;
            k.FoeStrikes(f, h, 4);
            Assert.Equal(hp - 2, h.Hp);
            Assert.Equal(0, h.Armor);
        }

        // ---------------------------------------------------------------- Rareté, durée

        [Fact]
        public void Les_Backrooms_sont_rares_et_ne_sortent_qu_une_fois()
        {
            int due = 0, games = 200;
            for (ulong seed = 1; seed <= (ulong)games; seed++)
                if (GridFlowTests.NewGame(seed).Run.BackroomsDue) due++;
            Assert.InRange(due, games * 15 / 100, games * 35 / 100);

            // 20 parties (8 jusqu'au 13 décembre, puis 12 : les Conclaves changent les cartes, et les robots passaient sur moins de mystères ;
            // 18 décembre, une carte par récompense : sur 40 graines les Backrooms sortent autant, 25 fois contre 23, mais 3 fois seulement
            // dans les 12 premières)
            int seen = 0;
            for (ulong seed = 1; seed <= 20; seed++)
            {
                foreach (bool wanted in new[] { true, false })
                {
                    // coups des anges adoucis (19 décembre : un Conclave sur deux devient une Curiosité, les robots meurent plus tôt avec les vrais coups)
                    ArcanaGame g = GridFlowTests.NewGame(seed, softBlows: true);
                    g.Run.BackroomsDue = wanted;
                    int offered = 0; bool was = false;
                    GridFlowTests.Play(g, seed, null, x =>
                    {
                        bool now = x.Phase == FlowPhase.Event && x.ViewFor(0).evt.id == ArcanaGame.BackroomsId;
                        if (now && !was) offered++;
                        was = now;
                        Assert.All(x.Run.Party, l => Assert.InRange(l.DejaVu, 0, 3));
                    });
                    Assert.True(offered <= 1, "Les Backrooms sont sortis " + offered + " fois (graine " + seed + ")");
                    if (!wanted) Assert.Equal(0, offered);
                    else seen += offered;
                }
            }
            Assert.True(seen >= 8, "Dus dans 20 parties de robots, les Backrooms ne sont sortis que " + seen + " fois.");
        }

        [Fact]
        public void Deja_vu_dure_trois_combats_gagnes()
        {
            for (ulong seed = 1; seed <= 30; seed++)
            {
                ArcanaGame g = GridFlowTests.NewGame(seed);
                g.Run.BackroomsDue = false;
                g.Run.Party[1].DejaVu = 3;
                int fights = 0; bool inFight = false; var left = new List<int>();
                GridFlowTests.Play(g, seed, x => left.Count >= 3, x =>
                {
                    bool now = x.Phase == FlowPhase.Combat;
                    if (now && !inFight)
                    {
                        HeroV h = x.ViewFor(0).combat.heroes.FirstOrDefault(q => q.player == 1);
                        if (h != null && x.Run.Party[1].DejaVu > 0) Assert.Contains(h.statuses, s => s.id == "deja_vu");
                    }
                    if (!now && inFight && x.Phase != FlowPhase.Over) { fights++; left.Add(x.Run.Party[1].DejaVu); }
                    inFight = now;
                });
                if (left.Count < 3) continue;   // la table est tombée avant
                Assert.Equal(new[] { 2, 1, 0 }, left.ToArray());
                return;
            }
            Assert.Fail("Aucune partie de robots n'a gagné trois combats.");
        }
    }
}
