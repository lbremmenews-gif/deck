using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.Rules.Tests
{
    /// « Le Diable de la chambre 145 » (demande de Loïc du 12 décembre : « un personnage qui, en échange d'une grosse somme d'argent, permet
    /// de devenir traître à la place du traître ; l'argent de chaque joueur caché des autres »). Voir ArcanaGame.Devil.cs pour la règle.
    public class DevilTests
    {
        /// Une partie sur la grande carte, le Carole Hotel ouvert au premier étage, chacun avec « gold » pièces.
        private static ArcanaGame Hotel(ulong seed = 5, int gold = 200)
        {
            ArcanaGame g = GridFlowTests.NewGame(seed);
            g.ForceHotel();
            Assert.Equal(FlowPhase.Hotel, g.Phase);
            foreach (HeroLoadout l in g.Run.Party) l.Gold = gold;
            g.Drain();
            return g;
        }

        private static bool Sign(ArcanaGame g, int seat) => g.Apply(FlowIntent.Of(seat, IntentKind.DevilSign));
        private static int Loyal(ArcanaGame g, params int[] skip) => Enumerable.Range(0, 4).First(i => i != g.Run.Possessed && !skip.Contains(i));

        [Fact]
        public void Il_attend_derriere_la_porte_145_et_toute_la_table_le_voit_pareil()
        {
            ArcanaGame g = Hotel();
            Assert.True(g.DevilHere);
            int poss = g.Run.Possessed;
            for (int i = 0; i < 4; i++)
            {
                DevilV d = g.ViewFor(i).hotel.devil;
                Assert.True(d.open);
                Assert.Equal(250, d.price);
                Assert.Equal(50, d.share);
                Assert.Equal(i == poss, d.possessed);
                Assert.Equal(50, d.missing);          // 200 pièces : il en manque 50
                Assert.False(d.canSign);
                Assert.Equal(0, d.signed);
                Assert.False(d.soldMe || d.boughtHere || d.turnedAway);
                Assert.False(string.IsNullOrEmpty(d.line));
            }
            Assert.Contains("à vendre", g.ViewFor(poss).hotel.devil.line);
            Assert.Contains("Manchot", g.ViewFor(Loyal(g)).hotel.devil.line);   // il dit où trouver l'argent
            // sans les pièces, on ne signe pas, et rien ne bouge
            int me = Loyal(g);
            g.Run.Party[me].Gold = 249;
            Assert.False(Sign(g, me));
            Assert.Equal(poss, g.Run.Possessed);
            Assert.Equal(249, g.Run.Party[me].Gold);
            Assert.Equal(1, g.ViewFor(me).hotel.devil.missing);
            // l'hôtel fermé, il n'est plus là
            for (int i = 0; i < 4; i++) g.Apply(FlowIntent.Of(i, IntentKind.HotelReady));
            Assert.NotEqual(FlowPhase.Hotel, g.Phase);
            Assert.False(g.DevilHere);
            g.Run.Party[me].Gold = 999;
            Assert.False(Sign(g, me));
        }

        [Fact]
        public void Un_loyal_qui_paie_devient_le_possede_et_l_ancien_est_delivre_en_secret()
        {
            for (ulong seed = 1; seed <= 12; seed++)
            {
                ArcanaGame g = Hotel(seed);
                int seller = g.Run.Possessed, buyer = Loyal(g), witness = Loyal(g, buyer);
                g.Run.Party[buyer].Gold = 300;
                g.Run.Dime = 7; g.Run.DimeGauge = 3; g.Run.Reign = 2;
                int sab = g.SabLeft, crumbs = g.CrumbsOf(buyer), sellerGold = g.Run.Party[seller].Gold;
                int sellerDeck = g.Run.Party[seller].Deck.Count, buyerDeck = g.Run.Party[buyer].Deck.Count;
                g.Run.Party[seller].VoiceDelta = 1;   // une voix achetée pour le prochain combat
                Assert.True(g.ViewFor(buyer).hotel.devil.canSign);
                Assert.True(Sign(g, buyer));

                // la place a changé de mains, avec tout ce que Melchisédech portait
                Assert.Equal(buyer, g.Run.Possessed);
                Assert.True(g.Run.Party[buyer].Possessed);
                Assert.False(g.Run.Party[seller].Possessed);
                Assert.True(g.ViewFor(buyer).possessed);
                Assert.False(g.ViewFor(seller).possessed);
                Assert.Equal(300 - 250, g.Run.Party[buyer].Gold);
                Assert.Equal(sellerGold + 50, g.Run.Party[seller].Gold);
                Assert.Equal((7, 3, 2), (g.Run.Dime, g.Run.DimeGauge, g.Run.Reign));
                Assert.Equal(sab, g.SabLeft);                       // la table ne voit rien bouger
                Assert.Equal((1, 0), (g.Run.Party[buyer].VoiceDelta, g.Run.Party[seller].VoiceDelta));
                Assert.Equal(sellerDeck, g.Run.Party[seller].Deck.Count);   // il garde son deck : pas un jeu de départ
                Assert.Equal(buyerDeck, g.Run.Party[buyer].Deck.Count);
                Assert.Equal(crumbs + 2, g.CrumbsOf(buyer));        // l'odeur de soufre
                Assert.Equal(0, g.Run.Exorcisms);
                Assert.Equal(1, g.Run.Sales);
                Assert.Equal(1, g.DevilSales);
                Assert.Equal(new[] { (buyer, seller) }, g.DevilDeals);
                Assert.True(g.DevilBoughtHost);

                // seuls l'acheteur et l'ancien possédé l'apprennent
                List<FlowEvent> ev = g.Drain();
                Assert.DoesNotContain(ev, e => e.vis == 0);
                Assert.All(ev, e => Assert.True(e.forPlayer == buyer || e.forPlayer == seller));
                FlowEvent mine = Assert.Single(ev, e => e.kind == "possession" && e.forPlayer == buyer);
                Assert.Equal("possession_traitre", mine.key);
                FlowEvent film = Assert.Single(ev, e => e.kind == ArcanaGame.PactSignFilm);
                Assert.Equal((1, buyer, buyer), (film.vis, film.forPlayer, film.target));
                FlowEvent his = Assert.Single(ev, e => e.forPlayer == seller);
                Assert.Equal(("diable", "diable_vendu"), (his.kind, his.key));      // un murmure, pas la cinématique : l'avis de la sortie dira le reste
                Assert.Contains("50 pièces", his.text);
                Assert.All(ev, e => Assert.Equal(1, e.vis));

                DevilV b = g.ViewFor(buyer).hotel.devil, s = g.ViewFor(seller).hotel.devil, w = g.ViewFor(witness).hotel.devil;
                Assert.True(b.boughtHere); Assert.Equal(1, b.signed); Assert.True(b.possessed); Assert.False(b.canSign);
                Assert.True(s.soldMe); Assert.False(s.possessed);
                Assert.False(w.soldMe || w.boughtHere || w.possessed || w.turnedAway);
                Assert.Equal(0, w.signed);
            }
        }

        [Fact]
        public void En_quittant_l_hotel_toute_la_table_apprend_qu_on_a_pactise_jamais_qui()
        {
            for (ulong seed = 21; seed <= 26; seed++)
            {
                ArcanaGame g = Hotel(seed, 300);
                int seller = g.Run.Possessed, buyer = Loyal(g), witness = Loyal(g, buyer);
                Assert.True(Sign(g, buyer));
                g.Drain();
                for (int i = 0; i < 4; i++) Assert.True(g.Apply(FlowIntent.Of(i, IntentKind.HotelReady)));
                Assert.Equal(FlowPhase.MapInfo, g.Phase);
                List<FlowEvent> ev = g.Drain();
                // le film pour tous, sans personne dedans
                FlowEvent film = Assert.Single(ev, e => e.kind == ArcanaGame.PactFilm);
                Assert.Equal((0, -1, -1), (film.vis, film.target, film.actor));
                // ce que tout le monde lit : aucun nom, aucune classe
                List<string> heard = ev.Where(e => e.vis == 0).Select(e => e.text).ToList();
                foreach (HeroLoadout l in g.Run.Party)
                    Assert.All(heard, t => { Assert.DoesNotContain(l.Name, t); Assert.DoesNotContain(g.Cat.Classes[l.ClassId].Name, t); });
                for (int i = 0; i < 4; i++)
                {
                    GridV gv = g.ViewFor(i).grid;
                    Assert.Equal("Le pacte", gv.title);
                    Assert.Equal(ArcanaGame.PactLines, gv.lines.Take(ArcanaGame.PactLines.Length));
                    if (i == buyer) Assert.Contains("C'est toi qui as signé", gv.privateLine);
                    else if (i == seller) Assert.Contains("C'est ta place qu'il a vendue", gv.privateLine);
                    else Assert.Equal("", gv.privateLine);
                }
                Assert.Equal(ArcanaGame.PactLines.Length, g.ViewFor(witness).grid.lines.Count);
                // chacun dit « vu », et la table repart
                for (int i = 0; i < 4; i++) Assert.True(g.Apply(FlowIntent.Of(i, IntentKind.MapAck)));
                Assert.NotEqual(FlowPhase.MapInfo, g.Phase);
                Assert.DoesNotContain(g.Drain(), e => e.kind == ArcanaGame.PactFilm);
            }
            // sans contrat, rien : on repart tout droit
            ArcanaGame h = Hotel(27, 300);
            for (int i = 0; i < 4; i++) Assert.True(h.Apply(FlowIntent.Of(i, IntentKind.HotelReady)));
            Assert.NotEqual(FlowPhase.MapInfo, h.Phase);
            Assert.DoesNotContain(h.Drain(), e => e.kind == ArcanaGame.PactFilm);
        }

        [Fact]
        public void Le_possede_ne_peut_rien_signer()
        {
            ArcanaGame g = Hotel(9, 999);
            int poss = g.Run.Possessed;
            DevilV d = g.ViewFor(poss).hotel.devil;
            Assert.True(d.possessed);
            Assert.False(d.canSign);
            Assert.False(Sign(g, poss));
            Assert.Equal(999, g.Run.Party[poss].Gold);
            Assert.Equal(poss, g.Run.Possessed);
            Assert.DoesNotContain(g.Drain(), e => e.kind == "possession");
        }

        [Fact]
        public void Un_seul_contrat_par_passage_et_le_suivant_est_econduit()
        {
            ArcanaGame g = Hotel(11, 300);
            int seller = g.Run.Possessed, first = Loyal(g), second = Loyal(g, first);
            Assert.True(Sign(g, first));
            g.Drain();
            // le second voulait signer : éconduit, lui seul l'apprend, il garde ses pièces
            Assert.True(Sign(g, second));
            Assert.Equal(first, g.Run.Possessed);
            Assert.Equal(300, g.Run.Party[second].Gold);
            List<FlowEvent> ev = g.Drain();
            FlowEvent no = Assert.Single(ev);
            Assert.Equal((1, second, "diable"), (no.vis, no.forPlayer, no.kind));
            DevilV d = g.ViewFor(second).hotel.devil;
            Assert.True(d.turnedAway);
            Assert.False(d.canSign);
            Assert.Contains("Pas ce soir", d.line);
            Assert.False(Sign(g, second));                  // une fois suffit
            Assert.Empty(g.Drain());
            // l'ancien possédé, délivré et assez riche, n'a pas plus de chance à ce passage
            Assert.True(Sign(g, seller));
            Assert.Equal(first, g.Run.Possessed);
            Assert.True(g.ViewFor(seller).hotel.devil.turnedAway);

            // au passage suivant, il revend la place : celui qui l'avait achetée est délivré à son tour
            g.ForceHotel();
            foreach (HeroLoadout l in g.Run.Party) l.Gold = 300;
            g.Drain();
            DevilV again = g.ViewFor(second).hotel.devil;
            Assert.True(again.canSign);
            Assert.False(again.turnedAway);
            Assert.False(g.ViewFor(first).hotel.devil.boughtHere);
            Assert.True(g.ViewFor(first).hotel.devil.possessed);
            Assert.True(Sign(g, second));
            Assert.Equal(second, g.Run.Possessed);
            Assert.Equal(300 + 50, g.Run.Party[first].Gold);
            Assert.Equal(2, g.Run.Sales);
            Assert.Equal(new[] { (first, seller), (second, first) }, g.DevilDeals);
        }

        [Fact]
        public void Pour_toujours_se_perd_des_que_la_place_est_vendue()
        {
            ArcanaGame g = Hotel(13, 300);
            int seller = g.Run.Possessed, buyer = Loyal(g);
            Assert.True(g.Run.Covenant);
            Assert.True(Sign(g, buyer));
            Assert.False(g.Run.Covenant);
            // même rachetée par le premier hôte, la place n'est plus « pour toujours »
            g.ForceHotel();
            foreach (HeroLoadout l in g.Run.Party) l.Gold = 300;
            Assert.True(Sign(g, seller));
            Assert.Equal(g.Run.FirstPossessed, g.Run.Possessed);
            Assert.Equal(0, g.Run.Exorcisms);
            Assert.False(g.Run.Covenant);
        }

        [Fact]
        public void Le_lezard_du_Manchot_suit_Melchisedech()
        {
            // pas encore glissé : le nouvel hôte peut le glisser
            ArcanaGame g = Hotel(15, 300);
            int seller = g.Run.Possessed, buyer = Loyal(g);
            Assert.True(g.ViewFor(seller).hotel.slot.canRig);
            Assert.True(Sign(g, buyer));
            Assert.True(g.ViewFor(buyer).hotel.slot.canRig);
            Assert.False(g.ViewFor(seller).hotel.slot.canRig);
            Assert.False(g.Apply(FlowIntent.Of(seller, IntentKind.SlotRig)));
            // déjà glissé par l'ancien : il n'y en a pas d'autre
            g = Hotel(16, 300);
            seller = g.Run.Possessed; buyer = Loyal(g);
            Assert.True(g.Apply(FlowIntent.Of(seller, IntentKind.SlotRig)));
            Assert.True(Sign(g, buyer));
            Assert.False(g.ViewFor(buyer).hotel.slot.canRig);
            Assert.False(g.Apply(FlowIntent.Of(buyer, IntentKind.SlotRig)));
        }

        [Fact]
        public void Prets_on_ne_signe_plus_et_sans_Diable_rien()
        {
            ArcanaGame g = Hotel(17, 300);
            int me = Loyal(g);
            Assert.True(g.Apply(FlowIntent.Of(me, IntentKind.HotelReady)));
            Assert.False(g.ViewFor(me).hotel.devil.canSign);
            Assert.False(Sign(g, me));
            // une partie réglée sans lui (DIABLE=0 dans le Sim)
            ArcanaGame h = GridFlowTests.NewGame(18);
            h.Devil.Open = false;
            h.ForceHotel();
            foreach (HeroLoadout l in h.Run.Party) l.Gold = 300;
            Assert.False(h.DevilHere);
            Assert.All(Enumerable.Range(0, 4), i => Assert.False(h.ViewFor(i).hotel.devil.open));
            Assert.False(Sign(h, Loyal(h)));
        }

        [Fact]
        public void La_bourse_de_chacun_reste_secrete()
        {
            ArcanaGame g = Hotel(19);
            for (int i = 0; i < 4; i++) g.Run.Party[i].Gold = 100 + 37 * i;
            for (int i = 0; i < 4; i++) Assert.Equal(100 + 37 * i, g.ViewFor(i).gold);
            // aucune place à table ne dit ce qu'un autre a en poche
            Assert.DoesNotContain(typeof(SeatV).GetFields(), f => f.Name.IndexOf("gold", StringComparison.OrdinalIgnoreCase) >= 0
                || f.Name.IndexOf("purse", StringComparison.OrdinalIgnoreCase) >= 0 || f.Name.IndexOf("coin", StringComparison.OrdinalIgnoreCase) >= 0);
            // le contrat ne dit le prix qu'au lecteur : rien sur la bourse des autres
            DevilV d = g.ViewFor(0).hotel.devil;
            Assert.Equal(Math.Max(0, 250 - g.Run.Party[0].Gold), d.missing);
        }

        [Fact]
        public void Pas_de_Diable_au_dernier_etage()
        {
            for (ulong seed = 71; seed <= 90; seed++)
            {
                ArcanaGame g = GridFlowTests.NewGame(seed);
                if (!GridFlowTests.Play(g, seed, x => x.Grid.Floor == x.Grid.K.Floors - 1 && x.Phase != FlowPhase.Bag)) continue;
                if (g.Phase == FlowPhase.Over) continue;
                g.ForceHotel();
                Assert.Equal(FlowPhase.Hotel, g.Phase);
                foreach (HeroLoadout l in g.Run.Party) l.Gold = 999;
                Assert.False(g.DevilHere);
                Assert.All(Enumerable.Range(0, 4), i => Assert.False(g.ViewFor(i).hotel.devil.open));
                int poss = g.Run.Possessed;
                Assert.False(Sign(g, Enumerable.Range(0, 4).First(i => i != poss)));
                Assert.Equal(poss, g.Run.Possessed);
                // réglé pour sortir aussi là-haut, il y est
                g.Devil.LastFloor = true;
                Assert.True(g.DevilHere);
                return;
            }
            Assert.Fail("Aucune partie de robots n'arrive au dernier étage");
        }
    }
}
