using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.Rules.Tests
{
    /// « La Fête foraine du Diable » (demandes de Loïc du 19 décembre). Voir ArcanaGame.Fair.cs pour la règle.
    public class FairTests
    {
        private static ArcanaGame Fair(ulong seed = 5, Action<FairRules> tune = null)
        {
            ArcanaGame g = GridFlowTests.NewGame(seed);
            // les essais d'avant le 20 décembre : les cinq premiers stands, dans l'ordre, et le Gros Lot à 8 dents par joueur
            g.Fair.Fixed = new[] { 0, 1, 2, 3, 4 }; g.Fair.JackpotPerSeat = 8;
            tune?.Invoke(g.Fair);
            g.ForceFair();
            Assert.Equal(FlowPhase.Fair, g.Phase);
            foreach (HeroLoadout l in g.Run.Party) l.Gold = 100;
            g.Drain();
            return g;
        }

        private static int[] DrawOf(ulong seed) { ArcanaGame x = GridFlowTests.NewGame(seed); x.ForceFair(); return x.FairOpenStands; }
        private static bool Do(ArcanaGame g, int seat, IntentKind k, int a = -1, int b = -1) => g.Apply(FlowIntent.Of(seat, k, a, b));
        private static void Play(ArcanaGame g, int seat, int stand, int score)
        {
            Assert.True(Do(g, seat, IntentKind.FairStart, stand));
            Assert.True(Do(g, seat, IntentKind.FairScore, stand, score));
        }

        [Fact]
        public void La_fete_n_est_qu_au_deuxieme_etage_dans_un_coin_et_toute_la_table_la_voit()
        {
            var k = FlowOptions.GrandMap().Map;
            for (ulong seed = 1; seed <= 40; seed++)
            {
                for (int floor = 0; floor < k.Floors; floor++)
                {
                    GrandMapRules kf = k.ForFloor(floor);
                    var m = new GrandMap(new Rng(seed * 31 + (ulong)floor), kf, 1 + floor);
                    int n = m.Cases.Count(c => c.Kind == CaseKind.Foire);
                    if (floor != 1) { Assert.Equal(0, n); Assert.Null(m.Foire); continue; }
                    Assert.Equal(1, n);
                    MapCase f = m.Foire;
                    Assert.True((f.X == 0 || f.X == kf.N - 1) && (f.Y == 0 || f.Y == kf.H - 1));
                    Assert.True(f.Seen);
                    Assert.NotEqual(CaseKind.Porte, f.Kind);
                    // loin : quatre à six pas du départ sur une carte de 6 sur 6 (le départ est l'une des quatre cases du milieu)
                    Assert.InRange(GrandMap.Dist(f, m.Pos), 4, 6);
                    // et on peut y aller sans passer par la Porte, qui fait quitter l'étage
                    var seen = new HashSet<MapCase> { m.Pos }; var todo = new Queue<MapCase>(seen);
                    while (todo.Count > 0) foreach (MapCase c in m.Neighbors(todo.Dequeue())) if (c.Kind != CaseKind.Porte && seen.Add(c)) todo.Enqueue(c);
                    Assert.Contains(f, seen);
                    Assert.Equal(CaseKind.Foire, m.Shown(f, false));
                }
            }
        }

        [Fact]
        public void Sans_la_fete_la_carte_est_la_meme_ailleurs()
        {
            var k = FlowOptions.GrandMap().Map;
            GrandMapRules with = k.ForFloor(1), without = k.ForFloor(1);
            without.Foires = 0;
            var a = new GrandMap(new Rng(77), with, 2);
            var b = new GrandMap(new Rng(77), without, 2);
            for (int i = 0; i < a.Cases.Length; i++)
                if (a.Cases[i] != a.Foire) Assert.Equal(b.Cases[i].Kind, a.Cases[i].Kind);
            Assert.Equal(b.Door.X, a.Door.X); Assert.Equal(b.Door.Y, a.Door.Y);
        }

        [Fact]
        public void Un_score_donne_des_dents_bronze_argent_or()
        {
            ArcanaGame g = Fair();
            FairV v = g.ViewFor(0).fair;
            Assert.True(v.on);
            Assert.Equal(5, v.medals.Length);
            Assert.All(v.medals, m => Assert.Equal(-1, m));
            Assert.Equal(4, v.rows.Count);
            Assert.Equal(32, v.jackpotAt);
            Play(g, 0, FairRules.Tir, 10);
            Play(g, 0, FairRules.Queue, 30);
            Play(g, 0, FairRules.Tape, 60);
            Play(g, 0, FairRules.Train, 85);
            v = g.ViewFor(0).fair;
            Assert.Equal(new[] { 0, 1, 2, 3, -1 }, v.medals);
            Assert.Equal(6, v.teeth);
            Assert.Equal(FairRules.Train, v.lastStand); Assert.Equal(3, v.lastMedal); Assert.Equal(3, v.lastGain);
            // les autres lisent mon tableau
            FairRowV row = g.ViewFor(2).fair.rows[0];
            Assert.Equal(new[] { 0, 1, 2, 3, -1 }, row.medals);
            Assert.Equal(6, row.teeth);
            Assert.Equal(6, g.ViewFor(2).fair.tableTeeth);
        }

        [Fact]
        public void Pendant_que_je_joue_la_table_le_voit_et_je_ne_peux_ni_sortir_ni_changer_de_stand()
        {
            ArcanaGame g = Fair();
            Assert.True(Do(g, 1, IntentKind.FairStart, FairRules.Glaces));
            Assert.Equal(FairRules.Glaces, g.ViewFor(1).fair.playing);
            Assert.Equal(FairRules.Glaces, g.ViewFor(3).fair.rows[1].playing);
            Assert.False(Do(g, 1, IntentKind.FairStart, FairRules.Tir));
            Assert.False(Do(g, 1, IntentKind.FairReady));
            Assert.False(Do(g, 1, IntentKind.FairScore, FairRules.Tir, 90));   // pas le bon stand
            Assert.True(Do(g, 1, IntentKind.FairStart, FairRules.Glaces));      // redemandé : accepté, rien ne change
            Assert.Equal(1, g.ViewFor(1).fair.serial);
            Assert.True(Do(g, 1, IntentKind.FairScore, FairRules.Glaces, 250)); // borné à 100
            Assert.Equal(100, g.ViewFor(1).fair.scores[FairRules.Glaces]);
            Assert.Equal(-1, g.ViewFor(1).fair.playing);
        }

        [Fact]
        public void Rejouer_coute_des_pieces_deux_fois_au_plus_et_le_meilleur_essai_compte()
        {
            ArcanaGame g = Fair();
            Play(g, 0, FairRules.Tir, 70);
            int gold = g.Run.Party[0].Gold;
            Play(g, 0, FairRules.Tir, 20);                        // moins bien : la médaille reste
            Assert.Equal(gold - g.Fair.RetryPrice, g.Run.Party[0].Gold);
            Assert.Equal(2, g.ViewFor(0).fair.medals[FairRules.Tir]);
            Assert.Equal(0, g.ViewFor(0).fair.lastGain);
            Play(g, 0, FairRules.Tir, 90);                        // mieux : une dent de plus
            Assert.Equal(3, g.ViewFor(0).fair.medals[FairRules.Tir]);
            Assert.Equal(1, g.ViewFor(0).fair.lastGain);
            Assert.Equal(0, g.ViewFor(0).fair.retriesLeft);
            Play(g, 0, FairRules.Tape, 10);
            Assert.False(Do(g, 0, IntentKind.FairStart, FairRules.Tape));   // plus de rejeu
            Assert.False(Do(g, 0, IntentKind.FairStart, FairRules.Tir));    // l'or est déjà pris
            // sans pièces, pas de rejeu
            Play(g, 1, FairRules.Tir, 10);
            g.Run.Party[1].Gold = 5;
            Assert.False(Do(g, 1, IntentKind.FairStart, FairRules.Tir));
        }

        [Fact]
        public void Le_comptoir_echange_les_dents_contre_des_lots()
        {
            ArcanaGame g = Fair();
            for (int s = 0; s < 5; s++) Play(g, 0, s, 100);       // 15 dents
            HeroLoadout l = g.Run.Party[0];
            FairV v = g.ViewFor(0).fair;
            Assert.Equal(15, v.teeth);
            Assert.Equal(new[] { "pieces", "fiole", "carte", "relique" }, v.lots.Select(x => x.id).ToArray());
            Assert.All(v.lots, x => Assert.True(x.can));
            int gold = l.Gold, deck = l.Deck.Count, relics = l.Relics.Count, fioles = l.Fioles.Count;
            Assert.True(Do(g, 0, IntentKind.FairBuy, 3));          // relique : 8
            Assert.Equal(relics + 1, l.Relics.Count);
            Assert.True(Do(g, 0, IntentKind.FairBuy, 2));          // carte rare améliorée : 5
            Assert.Equal(deck + 1, l.Deck.Count);
            Assert.True(l.Deck.Last().Up);
            Assert.Equal(l.ClassId, g.Run.Catalog.Classes.Values.First(c => c.Loot.Contains(l.Deck.Last().Def.Id)).Id);
            Assert.False(Do(g, 0, IntentKind.FairBuy, 1));         // fiole : 3, il n'en reste que 2
            Assert.True(Do(g, 0, IntentKind.FairBuy, 0));          // pièces : 1
            Assert.Equal(gold + g.Fair.GoldPerTooth, l.Gold);
            v = g.ViewFor(0).fair;
            Assert.Equal(1, v.teeth);
            Assert.Equal(3, v.prizeSerial);
            Assert.Equal("pieces", v.prizeId);
            Assert.Equal(fioles, l.Fioles.Count);
            Assert.Equal(15, v.rows[0].teeth);                     // le tableau garde tout ce que j'ai gagné
        }

        [Fact]
        public void Le_gros_lot_tombe_quand_la_table_a_assez_de_dents_ensemble()
        {
            ArcanaGame g = Fair();
            int[] decks = g.Run.Party.Select(l => l.Deck.Count).ToArray();
            for (int p = 0; p < 2; p++) for (int s = 0; s < 5; s++) Play(g, p, s, 100);   // 30 dents
            Assert.False(g.ViewFor(3).fair.jackpot);
            Play(g, 2, 0, 65);                                                             // 32
            Assert.True(g.ViewFor(3).fair.jackpot);
            Assert.Equal(1, g.FairJackpots);
            for (int p = 0; p < 4; p++)
            {
                HeroLoadout l = g.Run.Party[p];
                Assert.Equal(decks[p] + 1, l.Deck.Count);
                Assert.Equal(l.Deck.Last().Def.Name, g.ViewFor(p).fair.jackpotCard);
                Assert.False(l.Deck.Last().Def.Louche);
            }
            Play(g, 2, 1, 100);
            Assert.Equal(1, g.FairJackpots);   // une seule fois
        }

        [Fact]
        public void On_repart_quand_tout_le_monde_est_a_la_sortie_et_les_dents_qui_restent_sont_rachetees()
        {
            ArcanaGame g = Fair(5, r => r.ChampionGold = 0);   // sans Champion : la fête se ferme dès que tous sont à la sortie
            Play(g, 0, 0, 100);
            int gold = g.Run.Party[0].Gold;
            for (int p = 0; p < 4; p++)
            {
                Assert.Equal(FlowPhase.Fair, g.Phase);
                Assert.True(Do(g, p, IntentKind.FairReady));
            }
            Assert.NotEqual(FlowPhase.Fair, g.Phase);
            Assert.Equal(gold + 3 * g.Fair.GoldPerTooth, g.Run.Party[0].Gold);
            Assert.False(g.ViewFor(0).fair.on);
        }

        [Fact]
        public void Les_robots_font_le_tour_des_stands_et_la_partie_continue()
        {
            ArcanaGame g = Fair(9);
            var rng = new Rng(4);
            int guard = 0;
            while (g.Phase == FlowPhase.Fair && guard++ < 400)
                for (int p = 0; p < 4 && g.Phase == FlowPhase.Fair; p++)
                {
                    FlowIntent it = FlowBot.Act(g.ViewFor(p), rng);
                    if (it != null) Assert.True(g.Apply(it));
                }
            Assert.NotEqual(FlowPhase.Fair, g.Phase);
            Assert.Equal(20, g.FairPlays);
            Assert.True(g.FairTeeth > 0);
        }

        private static ArcanaGame Champion(out int champ, out int[] gold0)
        {
            ArcanaGame g = Fair(9, r => r.CashOut = false);
            // le siège 1 marque 90 + 80, le siège 2 marque 100 : le siège 1 mène au cumul
            Play(g, 1, 0, 90); Play(g, 1, 1, 80); Play(g, 2, 0, 100); Play(g, 0, 0, 10);
            var v = g.ViewFor(0).fair;
            Assert.Equal(170, v.rows[1].total); Assert.True(v.rows[1].champion); Assert.False(v.rows[2].champion); Assert.Equal(250, v.championGold);
            gold0 = g.Run.Party.Select(l => l.Gold).ToArray();
            for (int p = 0; p < 4; p++) Assert.True(Do(g, p, IntentKind.FairReady));
            Assert.Equal(FlowPhase.Fair, g.Phase);
            champ = 1;
            Assert.Equal(1, g.ViewFor(0).fair.stage); Assert.Equal(1, g.ViewFor(0).fair.champion);
            Assert.True(g.ViewFor(1).fair.iChoose); Assert.False(g.ViewFor(0).fair.iChoose);
            Assert.False(Do(g, 0, IntentKind.FairChampion, 0));   // seul le Champion choisit
            Assert.False(Do(g, 1, IntentKind.FairStart, 2));      // la fête est finie : le Champion ne rejoue pas
            return g;
        }

        [Fact]
        public void Le_plus_haut_score_cumule_est_Champion_du_festival_et_peut_prendre_250_pieces()
        {
            ArcanaGame g = Champion(out int champ, out int[] gold0);
            int host = g.Run.Possessed;
            Assert.True(Do(g, champ, IntentKind.FairChampion, 0));
            Assert.NotEqual(FlowPhase.Fair, g.Phase);
            Assert.Equal(gold0[champ] + 250, g.Run.Party[champ].Gold);
            Assert.Equal(gold0[2], g.Run.Party[2].Gold);
            Assert.Equal(host, g.Run.Possessed);
            Assert.Equal(0, g.FairPacts);
        }

        [Fact]
        public void Le_Champion_peut_pactiser_et_recoit_l_anneau_de_commandement()
        {
            ArcanaGame g = Champion(out int champ, out int[] gold0);
            int host = g.Run.Possessed, deck0 = g.Run.Party[champ].Deck.Count;
            Assert.True(g.ViewFor(champ).fair.canPact);
            Assert.Equal(5, g.ViewFor(champ).fair.ringMoves);
            Assert.True(Do(g, champ, IntentKind.FairChampion, 1));
            Assert.NotEqual(FlowPhase.Fair, g.Phase);
            Assert.Equal(1, g.FairPacts);
            Assert.Equal(gold0[champ], g.Run.Party[champ].Gold);                    // pas de pièces : il a pris l'anneau
            Assert.Equal(deck0, g.Run.Party[champ].Deck.Count);
            Assert.Equal(champ, g.RingHolder);
            Assert.Equal(champ, g.ViewFor(0).grid.ringHolder);                      // toute la table sait qui le porte
            Assert.Equal(0, g.RingLeft); Assert.False(g.RingUsed);
            Assert.Equal(host, g.Run.Possessed);                                    // le pacte ne change pas le possédé
        }

        [Fact]
        public void L_anneau_allume_choisit_la_route_sans_vote_cinq_fois_puis_s_eteint()
        {
            ArcanaGame g = Champion(out int champ, out _);
            Assert.True(Do(g, champ, IntentKind.FairChampion, 1));
            // jusqu'au prochain choix de direction : l'anneau n'est pas encore allumé, on vote comme d'habitude
            Assert.False(Do(g, champ, IntentKind.Ring) && g.Phase != FlowPhase.GrandMap);
            int moves = 0, steps0 = 0;
            bool lit = false;
            var rng = new Rng(3);
            for (int guard = 0; guard < 200000 && g.Phase != FlowPhase.Over && !(lit && g.RingLeft == 0); guard++)
            {
                if (g.Phase == FlowPhase.GrandMap && !lit)
                {
                    Assert.False(Do(g, (champ + 1) % 4, IntentKind.Ring));          // seul le porteur l'allume
                    Assert.True(g.ViewFor(champ).grid.canRing);
                    Assert.True(Do(g, champ, IntentKind.Ring));
                    lit = true; steps0 = g.Grid.TotalSteps;
                    Assert.Equal(5, g.RingLeft);
                    Assert.Equal(5, g.ViewFor(0).grid.ringLeft);
                    Assert.False(Do(g, champ, IntentKind.Ring));                    // une seule fois
                    g.Drain();
                    continue;
                }
                if (g.Phase == FlowPhase.GrandMap && lit)
                {
                    int dir = g.ViewFor(champ).grid.dirs[0], left = g.RingLeft, other = (champ + 1) % 4;
                    Assert.False(Do(g, other, IntentKind.MapMove, dir));            // les autres ne votent plus
                    Assert.True(Do(g, champ, IntentKind.MapMove, dir));             // un seul geste : la table part
                    Assert.Equal(left - 1, g.RingLeft);
                    moves++;
                    continue;
                }
                GridFlowTests.Play(g, (ulong)(40 + guard), x => x.Phase == FlowPhase.GrandMap);
            }
            if (g.Phase != FlowPhase.Over)
            {
                Assert.Equal(5, moves); Assert.Equal(5, g.RingRoutes);
                Assert.Equal(0, g.RingLeft); Assert.True(g.RingUsed);
                Assert.False(g.ViewFor(champ).grid.canRing);
                // l'anneau éteint : on revote, un seul vote ne suffit plus
                GridFlowTests.Play(g, 77, x => x.Phase == FlowPhase.GrandMap);
                if (g.Phase == FlowPhase.GrandMap)
                {
                    int steps = g.Grid.TotalSteps;
                    Assert.True(Do(g, champ, IntentKind.MapMove, g.ViewFor(champ).grid.dirs[0]));
                    Assert.Equal(steps, g.Grid.TotalSteps);
                }
            }
            else Assert.True(moves >= 1);
        }

        [Fact]
        public void Chaque_fete_tire_quatre_stands_differents_parmi_vingt()
        {
            Assert.Equal(20, FairRules.Stands);
            Assert.Equal(20, FairRules.Ids.Distinct().Count());
            Assert.Equal(20, FairRules.Names.Length); Assert.Equal(20, FairRules.Skills.Length); Assert.Equal(20, FairRules.Rules.Length);
            var seen = new System.Collections.Generic.HashSet<int>();
            var draws = new System.Collections.Generic.HashSet<string>();
            for (ulong seed = 1; seed <= 60; seed++)
            {
                ArcanaGame g = GridFlowTests.NewGame(seed);
                g.ForceFair();
                int[] open = g.FairOpenStands;
                Assert.Equal(4, open.Length);
                Assert.Equal(4, open.Distinct().Count());
                Assert.All(open, i => Assert.InRange(i, 0, 19));
                FairV v = g.ViewFor(0).fair;
                Assert.Equal(4, v.ids.Length); Assert.Equal(4, v.medals.Length); Assert.Equal(4, v.names.Length);
                Assert.Equal(open.Select(i => FairRules.Ids[i]).ToArray(), v.ids);
                Assert.Equal(28, v.jackpotAt);                     // 7 dents par joueur, à quatre
                Assert.False(g.Apply(FlowIntent.Of(0, IntentKind.FairStart, 4)));   // pas de cinquième porte
                foreach (int i in open) seen.Add(i);
                draws.Add(string.Join(",", open.OrderBy(i => i)));
            }
            Assert.Equal(20, seen.Count);                          // en soixante parties, chaque stand finit par sortir
            Assert.True(draws.Count > 40);                         // et les tirages changent d'une partie à l'autre
        }

        [Fact]
        public void Le_tirage_des_stands_ne_change_pas_le_reste_de_la_partie()
        {
            ArcanaGame a = GridFlowTests.NewGame(12), b = GridFlowTests.NewGame(12);
            a.ForceFair();
            Assert.Equal(a.FairOpenStands, DrawOf(12));   // même graine : mêmes stands
            Assert.Equal(b.Grid.Door.X, a.Grid.Door.X); Assert.Equal(b.Grid.Door.Y, a.Grid.Door.Y);
        }

        [Fact]
        public void Les_robots_jouent_les_quatre_stands_tires()
        {
            ArcanaGame g = GridFlowTests.NewGame(21);
            g.ForceFair(); g.Drain();
            var rng = new Rng(8);
            for (int guard = 0; g.Phase == FlowPhase.Fair && guard < 400; guard++)
                for (int p = 0; p < 4 && g.Phase == FlowPhase.Fair; p++)
                {
                    FlowIntent it = FlowBot.Act(g.ViewFor(p), rng);
                    if (it != null) Assert.True(g.Apply(it));
                }
            Assert.NotEqual(FlowPhase.Fair, g.Phase);
            Assert.Equal(16, g.FairPlays);
        }
    }
}
