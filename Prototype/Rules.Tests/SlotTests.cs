using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.Rules.Tests
{
    /// « Le Manchot » (demande de Loïc du 10 décembre : « une machine à sous au Carole Hotel pour parier son argent »).
    /// Voir ArcanaGame.Slot.cs pour la règle.
    /// Même collection que les essais qui coupent un moment un réflexe des robots (réglages partagés) : ils ne tournent jamais en même temps.
    [Collection("Robots de la carte")]
    public class SlotTests
    {
        /// Une partie sur la grande carte, le Carole Hotel ouvert, chacun avec 200 pièces et 40 PV.
        private static ArcanaGame Hotel(ulong seed = 5, Action<SlotRules> tune = null)
        {
            ArcanaGame g = GridFlowTests.NewGame(seed);
            tune?.Invoke(g.Slot);
            g.ForceHotel();
            Assert.Equal(FlowPhase.Hotel, g.Phase);
            foreach (HeroLoadout l in g.Run.Party) { l.Gold = 200; l.Hp = 40; }
            g.Drain();
            return g;
        }

        /// Ne laisse sortir qu'un seul résultat (« pair » pour deux pareils, « rien » pour rien).
        private static Action<SlotRules> Only(string what) => s =>
        {
            s.WJackpot = s.WFez = s.WTerre = s.WFiole = s.WPain = s.WLezard = s.WPair = 0;
            switch (what)
            {
                case "cagnotte": s.WJackpot = 1000; break;
                case "fez": s.WFez = 1000; break;
                case "terre": s.WTerre = 1000; break;
                case "fiole": s.WFiole = 1000; break;
                case "pain": s.WPain = 1000; break;
                case "lezard": s.WLezard = 1000; break;
                case "paire": s.WPair = 1000; break;
            }
        };

        private static bool Pull(ArcanaGame g, int seat) => g.Apply(FlowIntent.Of(seat, IntentKind.SlotPull));
        private static int Loyal(ArcanaGame g, int skip = -1) => Enumerable.Range(0, 4).First(i => i != g.Run.Possessed && i != skip);

        [Fact]
        public void La_machine_est_dans_le_hall_avec_sa_cagnotte_et_cinq_tirages()
        {
            ArcanaGame g = Hotel();
            for (int i = 0; i < 4; i++)
            {
                SlotV s = g.ViewFor(i).hotel.slot;
                Assert.True(s.open);
                Assert.Equal(10, s.stake);
                Assert.Equal(250, s.pot);
                Assert.Equal(15, s.pullsLeft);
                Assert.Equal(15, s.pullsMax);
                Assert.Equal(0, s.serial);
                Assert.Empty(s.reels);
                Assert.False(s.tail);
                Assert.Equal(i == g.Run.Possessed, s.canRig);
                // le tableau des gains de l'écran : les réglages de la partie
                Assert.Equal((50, 30, 25, 5, 5), (s.fezGold, s.terreGold, s.fioleGold, s.painHp, s.lezardHp));
            }
        }

        [Fact]
        public void Un_tirage_coute_une_piece_de_dix_et_tourne_trois_roues()
        {
            for (ulong seed = 1; seed <= 30; seed++)
            {
                ArcanaGame g = Hotel(seed);
                int me = Loyal(g), gold0 = g.Run.Party[me].Gold, hp0 = g.Run.Party[me].Hp;
                Assert.True(Pull(g, me));
                SlotV s = g.ViewFor(me).hotel.slot;
                Assert.Equal(1, s.serial);
                Assert.Equal(14, s.pullsLeft);
                Assert.Equal(3, s.reels.Length);
                Assert.All(s.reels, r => Assert.InRange(r, 0, SlotRules.Symbols.Length - 1));
                Assert.False(string.IsNullOrEmpty(s.text));
                Assert.Equal(gold0 - 10 + s.gold, g.Run.Party[me].Gold);
                Assert.Equal(hp0 + s.hp, g.Run.Party[me].Hp);
                int distinct = s.reels.Distinct().Count();
                switch (s.outcome)
                {
                    case "rien": Assert.Equal(3, distinct); Assert.Equal(0, s.gold); break;
                    case "paire": Assert.Equal(2, distinct); Assert.Equal(10, s.gold); break;
                    default: Assert.Equal(1, distinct); break;
                }
                // les autres ne voient pas mes roues ; la cagnotte est la même pour tous
                foreach (int o in Enumerable.Range(0, 4).Where(o => o != me))
                {
                    SlotV other = g.ViewFor(o).hotel.slot;
                    Assert.Empty(other.reels);
                    Assert.Equal(0, other.serial);
                    Assert.Equal(s.pot, other.pot);
                    Assert.Equal(1, other.tablePulls);
                }
            }
        }

        [Fact]
        public void Cinq_tirages_par_passage_et_jamais_sans_pieces()
        {
            ArcanaGame g = Hotel();
            int me = Loyal(g);
            for (int i = 0; i < 15; i++) Assert.True(Pull(g, me));
            Assert.False(Pull(g, me));
            Assert.Equal(0, g.ViewFor(me).hotel.slot.pullsLeft);
            int other = Loyal(g, me);
            g.Run.Party[other].Gold = 9;
            Assert.False(Pull(g, other));
            Assert.Equal(9, g.Run.Party[other].Gold);
            // prêt : on ne joue plus
            int third = Enumerable.Range(0, 4).First(i => i != me && i != other);
            Assert.True(g.Apply(FlowIntent.Of(third, IntentKind.HotelReady)));
            Assert.False(Pull(g, third));
            // au passage suivant, les tirages reviennent ; la cagnotte reste
            int pot = g.SlotPot;
            g.ForceHotel();
            foreach (HeroLoadout l in g.Run.Party) l.Gold = 200;
            Assert.Equal(15, g.ViewFor(me).hotel.slot.pullsLeft);
            Assert.Equal(pot, g.ViewFor(me).hotel.slot.pot);
            Assert.True(Pull(g, me));
        }

        [Fact]
        public void Trois_yeux_font_tomber_la_cagnotte_et_tout_le_monde_l_entend()
        {
            ArcanaGame g = Hotel(7, s => { Only("rien")(s); });
            int me = Loyal(g), other = Loyal(g, me);
            for (int i = 0; i < 4; i++) Assert.True(Pull(g, other));   // quatre mises perdues : la cagnotte ne grossit plus (13 décembre)
            Assert.Equal(250, g.SlotPot);
            Only("cagnotte")(g.Slot);
            int gold0 = g.Run.Party[me].Gold;
            g.Drain();
            Assert.True(Pull(g, me));
            SlotV s = g.ViewFor(me).hotel.slot;
            Assert.Equal("cagnotte", s.outcome);
            Assert.Equal(new[] { 0, 0, 0 }, s.reels);
            Assert.Equal(250, s.gold);
            Assert.Equal(gold0 - 10 + 250, g.Run.Party[me].Gold);
            Assert.Equal(250, g.SlotPot);    // elle reste à 250
            List<FlowEvent> ev = g.Drain();
            FlowEvent news = Assert.Single(ev, e => e.kind == "manchot");
            Assert.Equal(0, news.vis);
            Assert.Contains("TROIS YEUX", news.text);
            // la bourse est secrète (demande de Loïc du 12 décembre) : la salle entend tomber la cagnotte, sans savoir dans quelle poche
            Assert.DoesNotContain(g.Run.Party[me].Name, news.text);
            for (int i = 0; i < 4; i++)
            {
                SlotV v = g.ViewFor(i).hotel.slot;
                Assert.Equal("cagnotte", v.newsKind);
                Assert.Equal(i == me ? me : -1, v.newsPlayer);
                Assert.Equal(1, v.newsSerial);
                Assert.Equal(250, v.pot);
            }
        }

        /// Loïc, 13 décembre : « je veux que la cagnotte du manchot soit de 250 exactement, ce qui permettrait d'acheter la place du possédé
        /// auprès du Diable ». Elle vaut le prix du Diable, ne bouge pas, et le gagnant loyal l'apprend s'il y a un Diable dans le couloir.
        [Fact]
        public void La_cagnotte_vaut_juste_la_place_du_possede_chez_le_Diable()
        {
            Assert.Equal(new DevilRules().Price, new SlotRules().PotStart);
            Assert.Equal(250, new SlotRules().PotStart);
            Assert.Equal(0, new SlotRules().PotFeed);
            ArcanaGame g = Hotel(11, Only("cagnotte"));
            Assert.True(g.DevilHere);
            int me = Loyal(g), poss = g.Run.Possessed;
            g.Run.Party[me].Gold = 10;   // tout juste de quoi tirer une fois
            Assert.True(Pull(g, me));
            SlotV s = g.ViewFor(me).hotel.slot;
            Assert.Equal(250, s.gold);
            Assert.Equal(250, g.Run.Party[me].Gold);
            Assert.Contains("chambre 145", s.text);
            DevilV d = g.ViewFor(me).hotel.devil;
            Assert.True(d.open && d.canSign && d.missing == 0);   // de quoi signer tout de suite
            // le possédé gagne aussi, mais la chambre 145 ne lui vend rien : pas de clin d'œil
            Assert.True(poss >= 0);
            Assert.True(Pull(g, poss));
            Assert.DoesNotContain("chambre 145", g.ViewFor(poss).hotel.slot.text);
            // sans Diable dans le couloir, la cagnotte paie pareil, sans clin d'œil
            ArcanaGame h = Hotel(12, Only("cagnotte"));
            h.Devil.Open = false;
            int m2 = Loyal(h);
            Assert.True(Pull(h, m2));
            Assert.Equal(250, h.ViewFor(m2).hotel.slot.gold);
            Assert.DoesNotContain("chambre 145", h.ViewFor(m2).hotel.slot.text);
            Assert.Equal(250, h.SlotPot);
        }

        [Fact]
        public void Chaque_triple_paie_ce_qui_est_ecrit_sur_la_vitre()
        {
            ArcanaGame g = Hotel(9, Only("fez"));
            int me = Loyal(g);
            Assert.True(Pull(g, me));
            Assert.Equal(200 - 10 + 50, g.Run.Party[me].Gold);
            Only("terre")(g.Slot);
            Assert.True(Pull(g, me));
            Assert.Equal(200 - 20 + 80, g.Run.Party[me].Gold);
            Only("paire")(g.Slot);
            Assert.True(Pull(g, me));
            Assert.Equal(200 - 20 + 80, g.Run.Party[me].Gold);
            Assert.Equal(2, g.ViewFor(me).hotel.slot.reels.Distinct().Count());
            // une fiole tombe dans le bac ; poches pleines, la Taupe la rachète
            Only("fiole")(g.Slot);
            g.Run.Party[me].Fioles.Clear();
            Assert.True(Pull(g, me));
            SlotV s = g.ViewFor(me).hotel.slot;
            Assert.False(string.IsNullOrEmpty(s.fiole));
            Assert.Single(g.Run.Party[me].Fioles);
            while (g.Run.Party[me].Fioles.Count < g.Run.Catalog.Balance.FioleSlots) g.Run.Party[me].Fioles.Add(s.fiole);
            int gold = g.Run.Party[me].Gold;
            Assert.True(Pull(g, me));
            s = g.ViewFor(me).hotel.slot;
            Assert.Equal("", s.fiole);
            Assert.Equal(25, s.gold);
            Assert.Equal(gold - 10 + 25, g.Run.Party[me].Gold);
        }

        [Fact]
        public void Le_pain_soigne_un_peu_et_le_lezard_mord_sans_jamais_tuer()
        {
            ArcanaGame g = Hotel(11, Only("pain"));
            int me = Loyal(g);
            int max = g.Run.MaxHpOf(me);
            g.Run.Party[me].Hp = max - 2;
            Assert.True(Pull(g, me));
            Assert.Equal(max, g.Run.Party[me].Hp);           // plafonné aux PV max
            Assert.Equal(2, g.ViewFor(me).hotel.slot.hp);
            Only("lezard")(g.Slot);
            g.Run.Party[me].Hp = 3;
            Assert.True(Pull(g, me));
            Assert.Equal(1, g.Run.Party[me].Hp);
            Assert.Equal(-2, g.ViewFor(me).hotel.slot.hp);
            Assert.True(Pull(g, me));
            Assert.Equal(1, g.Run.Party[me].Hp);             // à 1 PV, il ne mord plus rien
        }

        [Fact]
        public void Le_possede_glisse_un_lezard_une_fois_et_le_suivant_est_mordu()
        {
            ArcanaGame g = Hotel(13, Only("fez"));
            int poss = g.Run.Possessed, me = Loyal(g);
            Assert.False(g.Apply(FlowIntent.Of(me, IntentKind.SlotRig)));   // un loyal ne peut pas
            int crumbs = g.CrumbsOf(poss);
            Assert.True(g.Apply(FlowIntent.Of(poss, IntentKind.SlotRig)));
            Assert.True(g.SlotRigged);
            Assert.Equal(crumbs + SlotRules.CrumbRig, g.CrumbsOf(poss));
            Assert.False(g.Apply(FlowIntent.Of(poss, IntentKind.SlotRig)));   // une fois
            List<FlowEvent> ev = g.Drain();
            Assert.All(ev.Where(e => e.kind == "manchot"), e => { Assert.Equal(1, e.vis); Assert.Equal(poss, e.forPlayer); });
            // la queue dépasse du bac, chez tout le monde ; seul le possédé sait pourquoi
            for (int i = 0; i < 4; i++) { Assert.True(g.ViewFor(i).hotel.slot.tail); Assert.False(g.ViewFor(i).hotel.slot.canRig); }
            int hp0 = g.Run.Party[me].Hp, gold0 = g.Run.Party[me].Gold;
            Assert.True(Pull(g, me));   // même réglée sur « trois fez », la machine mord
            SlotV s = g.ViewFor(me).hotel.slot;
            Assert.Equal("piege", s.outcome);
            Assert.Equal(new[] { 5, 5, 5 }, s.reels);
            Assert.Equal(hp0 - 5, g.Run.Party[me].Hp);
            Assert.Equal(gold0 - 10, g.Run.Party[me].Gold);
            FlowEvent news = Assert.Single(g.Drain(), e => e.kind == "manchot");
            Assert.Equal(0, news.vis);
            Assert.Contains("Quelqu'un", news.text);
            Assert.DoesNotContain(g.Run.Party[poss].Name, news.text);
            Assert.False(g.ViewFor(me).hotel.slot.tail);
            // le suivant retrouve la machine normale
            Assert.True(Pull(g, me));
            Assert.Equal("fez", g.ViewFor(me).hotel.slot.outcome);
            // et plus jamais de lézard de la partie, même à l'hôtel suivant
            g.ForceHotel();
            Assert.False(g.ViewFor(poss).hotel.slot.canRig);
            Assert.False(g.Apply(FlowIntent.Of(poss, IntentKind.SlotRig)));
        }

        [Fact]
        public void En_moyenne_la_machine_rend_un_peu_moins_qu_elle_ne_prend()
        {
            // 4 joueurs, 3 passages, 5 tirages chacun : 60 tirages par partie, sur 300 parties
            long paid = 0, back = 0; int jackpots = 0, pvNet = 0;
            var seen = new HashSet<string>();
            for (ulong seed = 1; seed <= 300; seed++)
            {
                ArcanaGame g = Hotel(seed);
                for (int visit = 0; visit < 3; visit++)
                {
                    if (visit > 0) g.ForceHotel();
                    for (int p = 0; p < 4; p++)
                    {
                        g.Run.Party[p].Gold = 500; g.Run.Party[p].Hp = 40;
                        g.Run.Party[p].Fioles.Clear();
                        for (int k = 0; k < 5; k++)
                        {
                            int gold0 = g.Run.Party[p].Gold, hp0 = g.Run.Party[p].Hp;
                            Assert.True(Pull(g, p));
                            SlotV s = g.ViewFor(p).hotel.slot;
                            seen.Add(s.outcome);
                            paid += 10;
                            back += g.Run.Party[p].Gold - gold0 + 10;
                            if (s.fiole.Length > 0) back += 25;
                            back += (g.Run.Party[p].Hp - hp0) * 7 / 2;   // un PV vaut environ 3,5 pièces (« Une nuit de plus » : 50 pièces pour 14 PV)
                            pvNet += g.Run.Party[p].Hp - hp0;
                            if (s.outcome == "cagnotte") jackpots++;
                            if (g.Run.Party[p].Fioles.Count >= 3) g.Run.Party[p].Fioles.Clear();
                        }
                    }
                }
            }
            double rtp = back / (double)paid;
            Assert.InRange(rtp, 0.85, 0.99);         // environ 94 pièces sur 100 : un jeu, pas une rente (la cagnotte vaut 250 depuis le 13 décembre)
            Assert.InRange(jackpots, 120, 250);      // 1 % de 18 000 tirages, environ 180
            Assert.InRange(pvNet / 300.0, -6.0, 6.0); // la machine ne soigne pas la table, en moyenne
            foreach (string o in new[] { "rien", "paire", "cagnotte", "fez", "terre", "fiole", "pain", "lezard" }) Assert.Contains(o, seen);
        }

        [Fact]
        public void Les_robots_jouent_au_manchot_et_la_partie_va_au_bout()
        {
            int pulls = 0, games = 0;
            // Une partie sur deux environ passe par un hôtel avec de quoi miser : on joue jusqu'à 48 parties, et on s'arrête dès qu'un robot a tiré
            // (6 parties seulement ne suffisaient plus : leur tirage dépend de tout l'équilibre, et il a changé le 11 décembre ;
            // 16 ne suffisaient plus le 24, avec le Hibou en Ombre plus fort, alors que 320 parties en montrent autant qu'avant : 43 contre 49).
            for (ulong seed = 1; seed <= 48 && (pulls == 0 || games < 6); seed++)
            {
                ArcanaGame g = GridFlowTests.NewGame(seed, null, 4, true, softBlows: true);   // coups d'avant le 19 décembre : les robots arrivent à l'hôtel
                GridFlowTests.Play(g, seed);
                Assert.Equal(FlowPhase.Over, g.Phase);
                pulls += g.SlotPulls;
                games++;
                Assert.True(g.SlotGoldIn == g.SlotPulls * g.Slot.Stake);
            }
            Assert.True(pulls > 0, "Aucun robot n'a tiré le bras du Manchot en " + games + " parties");
        }

        [Fact]
        public void Sans_machine_rien_ne_change()
        {
            ArcanaGame g = Hotel(3, s => s.Open = false);
            int me = Loyal(g);
            Assert.False(g.ViewFor(me).hotel.slot.open);
            Assert.False(Pull(g, me));
            Assert.False(g.Apply(FlowIntent.Of(g.Run.Possessed, IntentKind.SlotRig)));
        }
    }
}
