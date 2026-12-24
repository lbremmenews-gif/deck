using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Les bugs relevés par les bêta-testeurs sur la bêta 9 (capture Discord envoyée par Loïc le 21 décembre 2026).
    public class RetoursBeta9Tests
    {
        private static readonly ArcanaCatalog Cat = ArcanaContent.Build();

        private static ArcanaCombat Final(string host = ArcanaContent.Poisson)
        {
            string[] party = { ArcanaContent.Poisson, ArcanaContent.Chien, ArcanaContent.Rat, ArcanaContent.Hibou };
            var run = new ArcanaRun(Cat, new Rng(5));
            foreach (string c in party) run.AddPlayer(c);
            run.SetPossessed(Array.IndexOf(party, host));
            return run.StartFinal();
        }

        private static BossPlay Pose(ArcanaCombat k, string id, int target = -1)
        {
            k.Boss.Hand.Add(Cat.BossCards[id]);
            k.Boss.Energy = Math.Max(k.Boss.Energy, Cat.BossCards[id].Cost);
            Assert.True(k.BossPlayCard(k.Boss.Hand.Count - 1, target), id);
            return k.Boss.Committed[k.Boss.Committed.Count - 1];
        }

        private static void Resolve(ArcanaCombat k)
        {
            if (k.Announcing) Assert.True(k.BossCommit());
            foreach (HeroUnit h in k.Heroes.Where(x => x.Alive && !x.Ended).ToList()) k.EndTurn(h.Id);
        }

        private static ArcanaCombat Fight(params string[] foes)
        {
            ArcanaCatalog cat = ArcanaContent.Build();
            var e = new Encounter { Id = "essai" };
            e.Foes.AddRange(foes.Length > 0 ? foes : new[] { "rongeur", "rongeur" });
            cat.Add(e);
            var k = new ArcanaCombat(cat, new Rng(42));
            foreach (string c in new[] { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent }) k.AddHero(HeroLoadout.Starter(cat, c));
            k.Start("essai");
            return k;
        }

        private static int Give(ArcanaCombat k, int hero, string card)
        {
            HeroUnit h = k.Hero(hero);
            h.Hand.Add(new CardInst { Def = Cat.Cards[card] });
            h.Energy = 9;
            return h.Hand.Count - 1;
        }

        // ---------------------------------------------------------------- Bêta 10 : « la carte du hibou qui soigne le plus blessé ne fonctionne pas »

        [Fact]
        public void Charite_Aveugle_ne_se_perd_plus_sur_un_heros_entre_blesse()
        {
            ArcanaCombat k = Fight();
            HeroUnit entered = k.Hero(0), hurt = k.Hero(1);
            entered.Hp = entered.StartHp = 10;   // entré presque mort : aucune carte ne peut le remonter
            hurt.Hp -= 20;                       // blessé dans ce combat
            int before = hurt.Hp, at = Give(k, 2, "charite_aveugle");
            string text = ArcanaText.Describe(k, k.Hero(2), k.Hero(2).Hand[at]);
            Assert.Contains("Ce sera " + hurt.Name + " (+14).", text);
            Assert.True(k.Play(2, at));
            Assert.Equal(before + 14, hurt.Hp);
            Assert.Equal(10, entered.Hp);
        }

        [Fact]
        public void Charite_Aveugle_soigne_toujours_un_ange_s_il_est_le_plus_blesse()
        {
            ArcanaCombat k = Fight();
            k.Hero(1).Hp -= 10;
            FoeUnit f = k.AliveFoes.First();
            f.Hp = 1;
            int at = Give(k, 2, "charite_aveugle");
            Assert.Contains("Ce sera " + f.Name, ArcanaText.Describe(k, k.Hero(2), k.Hero(2).Hand[at]));
            Assert.True(k.Play(2, at));
            Assert.Equal(Math.Min(f.MaxHp, 15), f.Hp);
        }

        [Fact]
        public void Charite_Aveugle_dit_quand_personne_n_est_a_soigner()
        {
            ArcanaCombat k = Fight();
            k.Hero(0).Hp = k.Hero(0).StartHp = 10;
            int at = Give(k, 2, "charite_aveugle");
            Assert.Contains("Personne n'est à soigner.", ArcanaText.Describe(k, k.Hero(2), k.Hero(2).Hand[at]));
            Assert.True(k.Play(2, at));
            Assert.Equal(10, k.Hero(0).Hp);
        }

        // ---------------------------------------------------------------- Melchisédech

        /// « le nombre d'annonces est limité à 3 […] la 4e carte ne marche pas » ; « les cartes qui font des dégâts à toute la table ne
        /// s'activent pas après avoir joué d'autres cartes ». Dent de Lait, la bulle, Dent de Lait, puis Petite Main.
        [Fact]
        public void Melchisedech_pose_quatre_cartes_la_table_les_voit_toutes_et_toutes_tombent()
        {
            ArcanaCombat k = Final();
            foreach (HeroUnit h in k.Heroes) h.Armor = 0;
            Pose(k, "dent_de_lait", 0); Pose(k, "hote_bulle", 1); Pose(k, "dent_de_lait", 2);
            BossPlay hand = Pose(k, "petite_main");
            int blow = k.BossPlayHit(hand);
            Assert.True(blow > 0);
            for (int viewer = 0; viewer < 3; viewer++)
            {
                List<IntentView> seen = k.ViewFor(viewer).Foes[0].Intents;
                Assert.Equal(new[] { "dent_de_lait", "hote_bulle", "dent_de_lait", "petite_main" }, seen.Select(i => i.CardId));
                Assert.Equal(blow, seen[3].Amount);
            }
            int[] hp = k.Heroes.Select(h => h.Hp).ToArray();
            
            Resolve(k);
            for (int i = 0; i < 3; i++) Assert.Equal(hp[i] - blow, k.Hero(i).Hp);
            Assert.True(k.Hero(1).DarkBubble > 0);
            Assert.Equal(4, k.Log.Count(e => e.Kind == AEvent.CardPlayed && e.Actor == k.Boss.Unit.Id));
        }

        /// « La carte qui est censée enlever la marque ne marche pas sur l'Affaibli, que sur la Brûlure » (pastille AFFAIBLI 25).
        [Fact]
        public void Trou_de_Memoire_coupe_sa_plus_grosse_Marque_en_deux_et_efface_l_Affaibli()
        {
            ArcanaCombat k = Final();
            FoeUnit boss = k.Boss.Unit;
            boss.Weak = 25; boss.Marks[(int)Suit.Baton] = 9; boss.Marks[(int)Suit.Epee] = 4;
            Pose(k, "trou_de_memoire");
            Assert.Contains("Affaibli", k.ViewFor(0).Foes[0].Intents[0].Text);
            Assert.True(k.BossCommit());
            int burnBefore = boss.Marks[(int)Suit.Baton];
            Resolve(k);
            Assert.True(burnBefore > 0);
            Assert.Equal(0, boss.Weak);
            Assert.InRange(boss.Marks[(int)Suit.Baton], 1, 5);
            Assert.InRange(boss.Marks[(int)Suit.Epee], 1, 4);   // l'autre Marque reste
        }

        [Fact]
        public void Trou_de_Memoire_sans_Marque_enleve_quand_meme_l_Affaibli()
        {
            ArcanaCombat k = Final();
            k.Boss.Unit.Weak = 3;
            Pose(k, "trou_de_memoire");
            Resolve(k);
            Assert.Equal(0, k.Boss.Unit.Weak);
            Assert.Contains(k.Log, e => e.Kind == AEvent.MarksConsumed && e.Text.Contains("n'est plus Affaibli"));
        }

        [Fact]
        public void Sans_Pere_ni_Mere_efface_toutes_les_Marques_et_l_Affaibli()
        {
            ArcanaCombat k = Final();
            FoeUnit boss = k.Boss.Unit;
            boss.Weak = 5; for (int i = 0; i < 4; i++) boss.Marks[i] = 8;
            Pose(k, "sans_pere");
            Resolve(k);
            Assert.Equal(0, boss.Weak);
            Assert.All(boss.Marks, m => Assert.Equal(0, m));
        }

        /// Le chiffre annoncé compte ce que les cartes posées avant auront déjà fait : plus d'Affaibli, plus de Force. Et c'est ce qui tombe.
        [Fact]
        public void Le_chiffre_d_une_annonce_compte_les_cartes_posees_avant_elle()
        {
            ArcanaCombat k = Final();
            FoeUnit boss = k.Boss.Unit;
            foreach (HeroUnit h in k.Heroes) h.Armor = 0;
            int full = k.HitValue(boss, 8), force = boss.Force;
            boss.Weak = 4;
            int weak = k.HitValue(boss, 8);
            Assert.True(weak < full);
            BossPlay first = Pose(k, "petite_main");
            Pose(k, "trou_de_memoire");
            Pose(k, "berceuse");
            BossPlay last = Pose(k, "petite_main");
            Assert.Equal(weak, k.BossPlayHit(first));
            Assert.Equal(full + 2, k.BossPlayHit(last));
            Assert.Equal(4, boss.Weak); Assert.Equal(force, boss.Force);   // rien n'a changé pour de vrai
            int hp = k.Hero(0).Hp;
            Assert.Equal(weak + full + 2, k.IncomingFor(k.Hero(0)));
            Resolve(k);
            Assert.Equal(hp - weak - full - 2, k.Hero(0).Hp);
        }

        [Fact]
        public void Les_cartes_de_Melchisedech_parlent_d_Affaibli_et_restent_courtes()
        {
            foreach (string id in new[] { "trou_de_memoire", "sans_pere" })
            {
                Assert.Contains("Affaibli", Cat.BossCards[id].Text);
                Assert.True(Cat.BossCards[id].Text.Length <= 60, Cat.BossCards[id].Text);
            }
        }

        // ---------------------------------------------------------------- reprendre son tour

        [Fact]
        public void On_reprend_son_tour_tant_qu_un_autre_joue_encore()
        {
            ArcanaCombat k = Fight();
            HeroUnit h = k.Hero(0);
            int energy = h.Energy; int hand = h.Hand.Count;
            Assert.False(k.ResumeTurn(0));               // il n'a pas fini
            Assert.True(k.EndTurn(0));
            Assert.True(k.CanResumeTurn(0));
            Assert.True(k.ResumeTurn(0));
            Assert.False(h.Ended);
            Assert.Equal(energy, h.Energy); Assert.Equal(hand, h.Hand.Count);
            Assert.Contains(k.Log, e => e.Kind == AEvent.TurnResumed && e.Actor == 0);
            Assert.True(k.EndTurn(1)); Assert.True(k.EndTurn(2)); Assert.True(k.EndTurn(3));
            Assert.Equal(1, k.Round);                    // le tour l'attend de nouveau
            Assert.True(k.EndTurn(0));
            Assert.Equal(2, k.Round);
            Assert.False(k.ResumeTurn(0));
        }

        [Fact]
        public void On_ne_reprend_pas_un_tour_compte_par_Dernier_Mot()
        {
            ArcanaCombat k = Fight();
            foreach (FoeUnit f in k.Foes) f.Hp = f.MaxHp = 500;
            Assert.True(k.EndTurn(0));
            Assert.True(k.Play(2, Give(k, 2, "dernier_mot"), k.Foes[0].Id));
            Assert.False(k.ResumeTurn(0));
        }

        [Fact]
        public void Dans_la_partie_reprendre_son_tour_passe_par_l_ecran()
        {
            ArcanaGame g = GridFlowTests.NewGame(5);
            Assert.True(GridFlowTests.Play(g, 5, x => x.Phase == FlowPhase.Combat && x.Combat != null && !x.Combat.Over && !x.Combat.Announcing && x.Combat.Round == 1 && x.Combat.Heroes.All(h => h.Alive && !h.Ended && h.Jailed == 0)));
            Assert.False(g.ViewFor(0).combat.canResume);
            Assert.False(g.Apply(FlowIntent.Of(0, IntentKind.ResumeTurn)));
            int crumbs = g.CrumbsOf(0);
            Assert.True(g.Apply(FlowIntent.Of(0, IntentKind.EndTurn)));
            Assert.True(g.ViewFor(0).combat.canResume);
            Assert.True(g.Apply(FlowIntent.Of(0, IntentKind.ResumeTurn)));
            Assert.Equal(crumbs, g.CrumbsOf(0));         // l'énergie n'est pas restée sur la table
            FlowView v = g.ViewFor(0);
            Assert.False(v.combat.canResume);
            Assert.False(v.combat.heroes.First(h => h.player == 0).ended);
        }

        [Fact]
        public void Au_Carole_Hotel_pret_se_reprend_tant_que_les_autres_ne_le_sont_pas()
        {
            ArcanaGame g = ChefTests.SuiteHotel(gold: 300);
            Assert.False(g.Apply(FlowIntent.Of(0, IntentKind.HotelReady, 0)));   // pas encore prêt : rien à reprendre
            Assert.True(g.Apply(FlowIntent.Of(0, IntentKind.HotelReady)));
            Assert.True(g.ViewFor(0).hotel.ready);
            Assert.False(ChefTests.Buy(g, 0));
            Assert.True(g.Apply(FlowIntent.Of(0, IntentKind.HotelReady, 0)));
            Assert.False(g.ViewFor(0).hotel.ready);
            Assert.True(ChefTests.Buy(g, 0));                                    // il peut de nouveau acheter
            for (int s = 0; s < 4; s++) { Assert.Equal(FlowPhase.Hotel, g.Phase); Assert.True(g.Apply(FlowIntent.Of(s, IntentKind.HotelReady))); }
            Assert.NotEqual(FlowPhase.Hotel, g.Phase);
        }

        // ---------------------------------------------------------------- les sabotages

        private static MapCase Next(ArcanaGame g, int dir, CaseKind kind)
        {
            GrandMap m = g.Grid;
            MapCase n = m.Toward(dir);
            n.Done = false; n.Mask = CaseKind.Hidden; n.Rigged = false; n.Sabotaged = false; n.Kind = kind;
            if (m.Door == n) { MapCase d = m.Cases.First(c => !c.Done && c.Kind == CaseKind.Nuee && GrandMap.Dist(c, m.Pos) > 2); d.Kind = CaseKind.Porte; m.Door = d; }
            return n;
        }

        /// « Le compteur de sabotages est cassé : il a pu mettre 2 fois des anges majeurs. » Le second venait de l'Œil qui piège.
        [Fact]
        public void Un_possede_ne_lache_qu_un_ange_majeur()
        {
            ArcanaGame g = GridFlowTests.NewGame(51);
            int poss = g.Run.Possessed, sb = ArcanaGame.SabEyesBase;
            GridFlowTests.Play(g, 51, x => x.Phase == FlowPhase.GrandMap);
            int[] dirs = Enumerable.Range(0, 4).Where(d => g.Grid.Toward(d) != null).Take(2).ToArray();
            MapCase a = Next(g, dirs[0], CaseKind.Combat), b = Next(g, dirs[1], CaseKind.Combat);
            Assert.True(g.Apply(FlowIntent.Of(poss, IntentKind.Coup, sb + ArcanaGame.CoupElite, dirs[0])));
            Assert.Equal(CaseKind.Elite, a.Kind);
            Assert.False(g.Apply(FlowIntent.Of(poss, IntentKind.Coup, sb + ArcanaGame.CoupElite, dirs[1])));
            Assert.False(g.Apply(FlowIntent.Of(poss, IntentKind.Coup, ArcanaGame.CoupSpoil, dirs[1])));   // l'Œil qui piège ne lâche plus d'ange
            Assert.Equal(CaseKind.Combat, b.Kind);
            Assert.Equal(3, g.SabotagesLeft);
            GridCoupV eye = g.ViewFor(poss).grid.coups[0];
            Assert.DoesNotContain("ange majeur", eye.text);
            Assert.DoesNotContain(dirs[1], eye.dirs);
            b.Kind = CaseKind.Event;                                                                        // un mystère : oui
            Assert.True(g.Apply(FlowIntent.Of(poss, IntentKind.Coup, ArcanaGame.CoupSpoil, dirs[1])));
            Assert.Equal(CaseKind.Piege, b.Kind);
        }

        /// Un nouveau possédé retrouve ses sabotages : la table le lit, le compte qui remonte n'a plus l'air d'un bug.
        [Fact]
        public void Quand_le_compte_des_sabotages_remonte_la_table_lit_pourquoi()
        {
            ArcanaGame g = GridFlowTests.NewGame(51);
            int poss = g.Run.Possessed, loyal = (poss + 1) % 4;
            GridFlowTests.Play(g, 51, x => x.Phase == FlowPhase.GrandMap);
            Assert.True(g.Apply(FlowIntent.Of(poss, IntentKind.Coup, ArcanaGame.SabEyesBase + ArcanaGame.CoupBall)));
            Assert.Equal(3, g.SabotagesLeft);
            g.Drain();
            g.Run.SetPossessed(loyal);
            int steps = g.Grid.Steps;
            var seen = new List<FlowEvent>();
            GridFlowTests.Play(g, 51, x => { seen.AddRange(x.Drain()); return x.Grid.Steps > steps && x.Phase == FlowPhase.GrandMap; });
            if (g.Phase == FlowPhase.GrandMap) Assert.Contains(seen, e => e.vfx == "sabotages_rendus" || e.key == "sabotages_rendus" || e.text.Contains("retrouve tous ses sabotages"));
        }

        // ---------------------------------------------------------------- les cartes de l'ovni, et le combat bloqué

        [Fact]
        public void Les_cartes_de_l_ovni_ont_chacune_leur_coup_dessine()
        {
            foreach (var (card, hit) in new[] { ("rayon_laser", "rayon"), ("rayon_tracteur", "tracteur"), ("signal_ovni", "signal"), ("sonde", "sonde"), ("implant", "implant") })
            {
                ArcanaGame g = GridFlowTests.NewGame(5);
                Assert.True(GridFlowTests.Play(g, 5, x => x.Phase == FlowPhase.Combat && x.Combat != null && !x.Combat.Over && !x.Combat.Announcing && x.Combat.Round == 1 && x.Combat.Heroes.All(h => h.Alive && !h.Ended && h.Jailed == 0)));
                foreach (FoeUnit f in g.Combat.Foes) f.Hp = f.MaxHp = 400;
                HeroUnit me = g.Combat.Hero(0);
                me.Hand.Clear();
                int at = Give(g.Combat, 0, card);
                Aim aim = Cat.Cards[card].Aim;
                int target = aim == Aim.Enemy ? g.Combat.AliveFoes.First().Id : aim == Aim.Other ? 1 : -1;
                g.Drain();
                Assert.True(g.Apply(FlowIntent.Of(0, IntentKind.PlayCard, at, target)), card);
                Assert.Contains(g.Drain(), e => e.hit == hit);
                Assert.Contains(hit, FlowContent.HitNames);
            }
        }

        /// Un héros tombé en posant « Les Vases communicants » (la Vigie lui prend son dernier PV) échangeait quand même : lui à 67 PV mais à
        /// terre, son allié debout à 0 PV, et le combat ne finissait plus.
        [Fact]
        public void Un_heros_tombe_en_posant_les_Vases_communicants_n_echange_rien()
        {
            string watch = Cat.Foes.Values.First(f => f.Trait == Trait.Compte).Id;
            ArcanaCombat k = Fight(watch, "rongeur");
            HeroUnit h = k.Hero(0), ally = k.Hero(1);
            h.CardsPlayed = 20; h.Hp = 1; h.Armor = 0;
            int hp = ally.Hp;
            Assert.True(k.Play(0, Give(k, 0, "vases"), 1));
            Assert.False(h.Alive);
            Assert.Equal(0, h.Hp);
            Assert.Equal(hp, ally.Hp);
            for (int i = 1; i < 4; i++) k.EndTurn(i);
            Assert.Equal(2, k.Round);
        }

        // ---------------------------------------------------------------- Bêta 11, Loïc, 22 décembre : « il y a un problème avec les cartes quand tu passes en ombre »

        /// Il ne se vise plus lui-même, et depuis le 24 décembre il n'y a plus rien à viser : le coup tombe sur l'ange désigné d'avance.
        [Fact]
        public void En_Ombre_les_cartes_du_Hibou_frappent_l_ange_designe()
        {
            var seen = new List<string>();
            foreach (bool shadow in new[] { false, true })
                foreach (ArcanaCard d in Cat.Cards.Values.Where(c => c.ClassId == ArcanaContent.Hibou && c.Aim != Aim.Enemy))
                {
                    ArcanaCombat k = Fight();
                    HeroUnit h = k.Hero(2);
                    FoeUnit weak = k.Foes[0], strong = k.Foes[1];
                    weak.Hp = weak.MaxHp = 300; strong.Hp = strong.MaxHp = 400;
                    h.Shadow = shadow; h.ShadowFoe = strong.Id;
                    int i = Give(k, 2, d.Id);
                    CardView v = k.ViewFor(2).Heroes[2].Hand[i];
                    Assert.NotEqual(Aim.Enemy, v.Aim);
                    if (v.ShadowText == null || !v.ShadowText.Contains("à l'ange désigné")) { Assert.Equal(-1, v.FallsOn); continue; }
                    Assert.Equal(strong.Id, v.FallsOn);
                    if (d.Id == "prendre_sur_soi") continue;   // vise encore l'allié : essai plus bas
                    seen.Add(d.Id);
                    Assert.True(v.Aim == Aim.None, d.Id + " n'a plus rien à viser");
                    Assert.True(k.Play(2, i), d.Id);
                    Assert.True(strong.Hp < 400, d.Id + " frappe l'ange désigné");
                    Assert.Equal(300, weak.Hp);
                }
            foreach (string id in new[] { "aile_repliee", "benediction", "onction", "nuit_gardee", "psaume_par_coeur", "imposition", "patience", "vigile", "clair_obscur", "meche_noire", "entre_chien_et_loup" })
                Assert.Contains(id, seen);
        }

        [Fact]
        public void En_Ombre_Imposition_pioche_pour_le_Hibou_et_Aube_vise_toujours_un_heros()
        {
            ArcanaCombat k = Fight();
            HeroUnit h = k.Hero(2), ally = k.Hero(0);
            h.Shadow = true;
            int hand = h.Hand.Count, other = ally.Hand.Count;
            Assert.True(k.Play(2, Give(k, 2, "imposition")));
            Assert.Equal(hand + 1, h.Hand.Count);
            Assert.Equal(other, ally.Hand.Count);
            int aube = Give(k, 2, "aube");
            Assert.False(k.CanPlay(2, aube, k.Foes[1].Id));
            Assert.True(k.Play(2, aube, ally.Id));
            Assert.False(h.Shadow);
            Assert.True(ally.Armor > 0);
        }

        /// Nuit Blanche : tout part sur tous les anges, il n'y a plus rien à viser.
        [Fact]
        public void En_Ombre_avec_Nuit_Blanche_il_n_y_a_rien_a_viser()
        {
            ArcanaCombat k = Fight();
            HeroUnit h = k.Hero(2);
            h.Shadow = true; h.Powers[PassiveKind.ShadowAoe] = 1;
            int[] before = k.Foes.Select(f => f.Hp).ToArray();
            int i = Give(k, 2, "aile_repliee");
            Assert.Equal(Aim.None, k.ViewFor(2).Heroes[2].Hand[i].Aim);
            Assert.True(k.Play(2, i));
            for (int f = 0; f < before.Length; f++) Assert.True(k.Foes[f].Hp < before[f]);
        }

        /// Prendre sur soi a besoin de l'allié : il se vise encore, et le texte dit où vont les dégâts.
        [Fact]
        public void En_Ombre_Prendre_sur_soi_garde_l_allie_et_dit_qui_il_frappe()
        {
            ArcanaCombat k = Fight();
            HeroUnit h = k.Hero(2);
            h.Shadow = true;
            k.Foes[0].Hp = 300; k.Foes[1].Hp = 200; h.ShadowFoe = k.Foes[1].Id;
            int i = Give(k, 2, "prendre_sur_soi");
            CardView v = k.ViewFor(2).Heroes[2].Hand[i];
            Assert.Equal(Aim.Other, v.Aim);
            Assert.Contains("à l'ange désigné", v.ShadowFull);
            Assert.True(k.Play(2, i, 0));
            Assert.Equal(300, k.Foes[0].Hp);
            Assert.True(k.Foes[1].Hp < 200);
        }

        // ---------------------------------------------------------------- Loïc, 22 décembre : « quand on tue un monstre avec la brûlure, elle se propage, c'est pas normal »

        /// L'ange meurt d'un coup, ou de sa Brûlure à la fin du tour : son voisin n'en reçoit rien. Les autres Marques passent toujours.
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void La_Brulure_s_eteint_avec_l_ange_qui_la_porte(bool burned)
        {
            ArcanaCombat k = Fight();
            FoeUnit a = k.Foes[0], b = k.Foes[1];
            foreach (FoeUnit f in k.Foes) f.Intent = new Move { Op = MoveOp.Armor, Amount = 0 };
            a.Hp = 3; a.Marks[(int)Suit.Baton] = 9; a.Marks[(int)Suit.Denier] = burned ? 0 : 2;
            b.Hp = b.MaxHp = 300;
            int log = k.Log.Count;
            if (burned) for (int i = 0; i < 4; i++) k.EndTurn(i);
            else Assert.True(k.Play(3, Give(k, 3, "fouet_de_peau"), a.Id));
            Assert.False(a.Alive);
            Assert.Equal(0, b.Marks[(int)Suit.Baton]);
            Assert.Equal(300, b.Hp);
            Assert.Equal(burned ? 0 : 2, b.Marks[(int)Suit.Denier]);
            Assert.Equal(burned ? 0 : 1, k.Log.Skip(log).Count(e => e.Vfx == "saut"));
        }

        // ---------------------------------------------------------------- Loïc, 23 décembre : « bûcher des vanités semble bugué »

        /// Le coût suit toutes les cartes Muées, celles des alliés comprises ; la carte écrit le compte, et frappe tous les anges de 40.
        [Fact]
        public void Bucher_des_Vanites_ecrit_son_compte_et_coute_ce_qu_il_dit()
        {
            ArcanaCombat k = Fight();
            HeroUnit h = k.Hero(3), rat = k.Hero(1);
            foreach (FoeUnit f in k.Foes) f.Hp = f.MaxHp = 300;
            int i = Give(k, 3, "bucher");
            Assert.Contains("Coûte 9, moins 1 par carte Muée par la table ce combat (0 pour l'instant).", k.ViewFor(3).Heroes[3].Hand[i].Text);
            for (int n = 0; n < 6; n++) k.ExhaustCard(n < 3 ? rat : h, new CardInst { Def = Cat.Cards["babiole"], Token = true });
            CardView v = k.ViewFor(3).Heroes[3].Hand[i];
            Assert.Equal(3, v.Cost);
            Assert.Contains("(6 pour l'instant)", v.Text);
            h.Energy = 3;
            Assert.True(v.Playable);
            Assert.True(k.Play(3, i));
            Assert.Equal(0, h.Energy);
            Assert.All(k.Foes, f => Assert.Equal(260, f.Hp));
        }

        /// Deux Mues n'étaient pas comptées : une Malédiction qui disparaît en fin de tour, et celles que « Prendre sur soi » retire à un allié.
        [Fact]
        public void Les_Maledictions_Muees_comptent_pour_le_Bucher()
        {
            ArcanaCombat k = Fight();
            HeroUnit rat = k.Hero(1);
            rat.Hand.Add(new CardInst { Def = Cat.Cards["stigmate"] });
            int before = k.ExhaustedByAnyone;
            Assert.True(k.Play(2, Give(k, 2, "prendre_sur_soi"), 1));
            Assert.Equal(before + 1, k.ExhaustedByAnyone);
            rat.Hand.Clear(); rat.Hand.Add(new CardInst { Def = Cat.Cards["parasite"] });
            before = k.ExhaustedByAnyone;
            for (int p = 0; p < 4; p++) k.EndTurn(p);
            Assert.Contains(rat.Exhausted, c => c.Def.Id == "parasite");
            Assert.Equal(before + 1, k.ExhaustedByAnyone);
        }
    }
}
