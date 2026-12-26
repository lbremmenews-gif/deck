using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Les trois yeux de Melchisédech : la refonte du possédé du 13 décembre (Loïc : « je veux quelque chose de plus simple et plus
    /// impactant »). Chaque œil s'ouvre une fois par étage ; la table voit l'effet, jamais qui l'a voulu ; démasqué, Melchisédech perd un
    /// œil ; au combat final, il a en main les yeux qui lui restent.
    public class EyesTests
    {
        private static readonly ArcanaCatalog Cat = ArcanaContent.Build();
        private static readonly string[] Four = { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent };

        private static ArcanaRun Run(int possessed = 1, ulong seed = 5)
        {
            var run = new ArcanaRun(ArcanaContent.Build(), new Rng(seed)) { Eyes = true };
            foreach (string c in Four) run.AddPlayer(c);
            if (possessed >= 0) run.SetPossessed(possessed);
            return run;
        }

        [Fact]
        public void Sur_la_grande_carte_le_possede_a_les_trois_yeux_et_plus_de_Dime_ni_d_objectif_ni_de_Conseil()
        {
            ArcanaGame g = GridFlowTests.NewGame(5);
            Assert.True(g.Run.Eyes);
            Assert.False(g.Opt.Council);
            int poss = g.Run.Possessed, loyal = (poss + 1) % 4;
            FlowView pv = g.ViewFor(poss), lv = g.ViewFor(loyal);
            Assert.True(pv.secret.eyesOn);
            Assert.Equal(3, pv.secret.eyes.Count);
            Assert.Equal(new[] { "L'Œil qui frappe", "L'Œil qui réveille", "L'Œil qui piège" }, pv.secret.eyes.Select(e => e.name));
            Assert.Contains("une fois par étage", pv.secret.rules);
            Assert.Equal("", pv.secret.objectiveName);
            Assert.False(pv.secret.canBuy);
            // les yeux sont publics, sans ce que le possédé peut faire
            Assert.True(lv.eyesOn);
            Assert.Equal(3, lv.eyes.Count);
            Assert.All(lv.eyes, e => { Assert.False(e.used); Assert.False(e.lost); Assert.False(e.ready); Assert.Equal(-1, e.a); });
            Assert.Equal(0, lv.dime); Assert.Equal(0, lv.dimeMax);
            Assert.False(lv.secret.eyesOn);
            // le possédé seul lit ses règles au début
            Assert.Contains(g.Drain(), e => e.kind == "yeux" && e.vis == 1 && e.forPlayer == poss);
        }

        [Fact]
        public void L_Oeil_qui_frappe_double_les_coups_des_anges_sur_le_heros_vise_et_toute_la_table_le_voit()
        {
            ArcanaRun run = Run(1);
            ArcanaCombat k = run.StartCombat("marge");
            Assert.True(k.EyesMode);
            Assert.Equal(new[] { ShadowOp.OeilFrappe, ShadowOp.OeilReveil }, k.EyesLeft);
            HeroUnit poss = k.Hero(1), t = k.Hero(0);
            Assert.Equal(2, poss.Voices);
            Assert.Equal(0, k.Hero(0).Voices);
            int before = k.IncomingFor(t);
            Assert.True(before > 0, "Les anges de « marge » ne frappent pas au premier tour.");
            Assert.False(k.UseVoice(0, ShadowOp.OeilFrappe, 2));        // un loyal n'a pas d'yeux
            Assert.False(k.UseVoice(1, ShadowOp.Grippe, 0));            // plus de Voix
            k.Drain();
            Assert.True(k.UseVoice(1, ShadowOp.OeilFrappe, t.Id));
            Assert.True(k.IncomingFor(t) >= before * 2);
            Assert.Contains(k.StatusesOf(t), s => s.Id == "mauvais_oeil");
            List<ArcanaEvent> ev = k.Drain();
            ArcanaEvent seen = Assert.Single(ev, e => e.Kind == AEvent.Cursed && e.Visibility == Visibility.Public);
            Assert.Contains("L'Œil qui frappe s'ouvre sur " + t.Name, seen.Text);
            Assert.Contains("double dégâts", seen.Text);
            Assert.DoesNotContain(ev, e => e.Visibility == Visibility.Public && e.Actor == poss.Id);   // jamais qui
            Assert.False(k.UseVoice(1, ShadowOp.OeilFrappe, t.Id));     // une fois
            Assert.Equal(1, poss.Voices);
            var log = Assert.Single(k.EyeLog);
            Assert.Equal(ShadowOp.OeilFrappe, log.op); Assert.Equal(t.Id, log.target); Assert.False(log.silenced);
        }

        [Fact]
        public void Les_coups_des_anges_font_vraiment_double_degats_au_heros_vise()
        {
            int Lost(bool eye)
            {
                ArcanaRun run = Run(1, 9);
                ArcanaCombat k = run.StartCombat("marge");
                HeroUnit t = k.Hero(0);
                if (eye) Assert.True(k.UseVoice(1, ShadowOp.OeilFrappe, t.Id));
                int hp = t.Hp;
                foreach (HeroUnit h in k.Heroes) k.EndTurn(h.Id);
                return hp - t.Hp;
            }
            int plain = Lost(false), doubled = Lost(true);
            Assert.True(plain > 0);
            Assert.True(doubled >= plain * 2, "sans l'œil " + plain + ", avec " + doubled);
        }

        [Fact]
        public void L_Oeil_qui_reveille_rend_la_moitie_de_la_vie_perdue_a_l_ange_choisi()
        {
            ArcanaRun run = Run(2);
            ArcanaCombat k = run.StartCombat("marge");
            FoeUnit f = k.AliveFoes.First();
            Assert.Empty(k.VoiceTargets(ShadowOp.OeilReveil));          // personne n'est blessé
            Assert.False(k.UseVoice(2, ShadowOp.OeilReveil, f.Id));
            f.Hp = f.MaxHp - 40;
            Assert.Equal(new[] { f.Id }, k.VoiceTargets(ShadowOp.OeilReveil));
            Assert.False(k.UseVoice(2, ShadowOp.OeilReveil, k.Hero(0).Id));   // un ange, pas un héros
            k.Drain();
            Assert.True(k.UseVoice(2, ShadowOp.OeilReveil, f.Id));
            Assert.Equal(f.MaxHp - 20, f.Hp);
            Assert.Contains(k.Drain(), e => e.Kind == AEvent.Healed && e.Visibility == Visibility.Public && e.Text.Contains("L'Œil qui réveille"));
            f.Hp = f.MaxHp - 40;
            Assert.False(k.UseVoice(2, ShadowOp.OeilReveil, f.Id));     // une fois
        }

        [Fact]
        public void Un_oeil_deja_ouvert_a_cet_etage_ne_revient_pas_au_combat_suivant()
        {
            ArcanaRun run = Run(1);
            run.OpenEye(ArcanaRun.EyeFrappe);
            ArcanaCombat k = run.StartCombat("marge");
            Assert.Equal(new[] { ShadowOp.OeilReveil }, k.EyesLeft);
            Assert.Equal(1, k.Hero(1).Voices);
            Assert.False(k.UseVoice(1, ShadowOp.OeilFrappe, 0));
            run.EyesNewFloor();
            Assert.True(run.EyeReady(ArcanaRun.EyeFrappe));
            Assert.Equal(2, run.StartCombat("marge").EyesLeft.Count);
        }

        [Fact]
        public void Demasque_Melchisedech_perd_un_oeil_au_combat_final_et_un_innocent_condamne_le_lui_rend()
        {
            ArcanaRun run = Run(1);
            run.ApplyVerdict(new TribunalResult { Accused = 1, Convicted = true, WasPossessed = true, NewPossessed = 2 });
            Assert.Equal(2, run.Possessed);
            int lost = run.LastBurst;
            Assert.InRange(lost, 0, 2);
            Assert.True(run.EyeLost[lost]);
            Assert.Equal(2, run.EyesKept);
            // le nouveau possédé s'en sert quand même en chemin (bêta-testeurs, 21 décembre) : l'œil ne manque qu'au combat final
            Assert.True(run.EyeReady(lost));
            Assert.DoesNotContain(ArcanaRun.EyeCardIds[lost], run.FinalEyeCards());
            Assert.Contains(ArcanaRun.EyeNames[lost], ArcanaRun.BurstLine(lost));
            // un innocent condamné : l'œil perdu revient
            run.ApplyVerdict(new TribunalResult { Accused = 0, Convicted = true, WasPossessed = false });
            Assert.Equal(lost, run.LastRegain);
            Assert.Equal(3, run.EyesKept);
            Assert.True(run.EyeReady(lost));
            Assert.Contains("combat final", run.RegainLine(run.LastRegain));
            Assert.Contains(ArcanaRun.EyeCardIds[lost], run.FinalEyeCards());
            // sans œil perdu : un œil déjà ouvert à cet étage se rouvre ; sans rien de fermé : rien
            run.OpenEye(ArcanaRun.EyeReveil);
            run.ApplyVerdict(new TribunalResult { Accused = 3, Convicted = true, WasPossessed = false });
            Assert.Equal(ArcanaRun.EyeReveil, run.LastRegain);
            Assert.True(run.EyeReady(ArcanaRun.EyeReveil));
            run.ApplyVerdict(new TribunalResult { Accused = 3, Convicted = true, WasPossessed = false });
            Assert.Equal(-1, run.LastRegain);
        }

        [Fact]
        public void Au_combat_final_Melchisedech_a_en_main_les_yeux_qui_lui_restent_et_les_garde_jusqu_a_les_jouer()
        {
            ArcanaRun run = Run(1);
            run.EyeLost[ArcanaRun.EyeReveil] = true;
            BossLoadout bl = run.FinalLoadout();
            Assert.Equal(new[] { "oeil_frappe", "oeil_piege" }, bl.EyeCards);
            Assert.Equal(Cat.Balance.EyesFinalHp, bl.BaseHp);
            Assert.Contains(bl.Notes, n => n.Contains("les deux yeux qui lui restent"));
            ArcanaCombat k = run.StartFinal();
            List<BossCard> hand = k.Boss.Hand;
            Assert.Equal(Cat.Balance.BossHand + 2, hand.Count);
            Assert.Contains(hand, c => c.Id == "oeil_frappe");
            Assert.Contains(hand, c => c.Id == "oeil_piege");
            Assert.DoesNotContain(hand, c => c.Id == "oeil_reveil");
            Assert.All(hand.Where(c => c.Id.StartsWith("oeil_")), c => { Assert.Equal(0, c.Cost); Assert.True(c.Retain); Assert.True(c.Exhaust); });
            // il ne les joue pas : elles restent en main au tour suivant, en plus d'une main pleine
            Assert.True(k.BossCommit());
            Assert.Equal(2, k.Boss.Hand.Count);
            foreach (HeroUnit h in k.Heroes) k.EndTurn(h.Id);
            Assert.True(k.Announcing);
            Assert.Equal(Cat.Balance.BossHand + 2, k.Boss.Hand.Count);
            Assert.Equal(2, k.Boss.Hand.Count(c => c.Retain));
        }

        [Fact]
        public void L_Oeil_qui_frappe_de_Melchisedech_se_voit_des_l_annonce_et_double_ses_coups()
        {
            ArcanaRun run = Run(1);
            ArcanaCombat k = run.StartFinal();
            HeroUnit t = k.Heroes.First(h => h.Alive);
            int atk = k.Boss.Hand.FindIndex(c => c.Move.IsAttack && c.Move.Op != MoveOp.AttackAll && c.NeedsTarget && c.Cost <= k.Boss.Energy);
            if (atk < 0) { k.Boss.Hand.Add(Cat.BossCards.Values.First(c => c.Move.Op == MoveOp.Attack && c.NeedsTarget && c.Cost <= 1 && c.HostClass == null)); atk = k.Boss.Hand.Count - 1; }
            Assert.True(k.BossPlayCard(atk, t.Id));
            int before = k.IncomingFor(t);
            Assert.True(before > 0);
            int eye = k.Boss.Hand.FindIndex(c => c.Id == "oeil_frappe");
            Assert.True(k.BossPlayCard(eye, t.Id, hidden: true));        // jamais face cachée
            Assert.Equal(k.Round, t.EvilEyeRound);
            Assert.False(k.Boss.Committed.Last().Hidden);
            Assert.Equal(before * 2, k.IncomingFor(t));
            Assert.Contains(k.StatusesOf(t), s => s.Id == "mauvais_oeil");
        }

        [Fact]
        public void L_Oeil_qui_reveille_de_Melchisedech_lui_rend_la_moitie_de_la_vie_perdue()
        {
            ArcanaRun run = Run(1);
            ArcanaCombat k = run.StartFinal();
            FoeUnit boss = k.Boss.Unit;
            boss.Hp = boss.MaxHp - 200;
            int eye = k.Boss.Hand.FindIndex(c => c.Id == "oeil_reveil");
            // il ne joue que l'œil : la table passe son tour sans frapper
            Assert.True(k.BossPlayCard(eye));
            Assert.True(k.BossCommit());
            foreach (HeroUnit h in k.Heroes) k.EndTurn(h.Id);
            Assert.Equal(boss.MaxHp - 100, boss.Hp);
            Assert.Contains(k.Boss.Exhausted, c => c.Id == "oeil_reveil");
            Assert.DoesNotContain(k.Boss.Hand, c => c.Id == "oeil_reveil");
        }

        [Fact]
        public void L_Oeil_qui_piege_s_ouvre_une_fois_par_etage_sur_la_carte_et_la_table_le_sait()
        {
            ArcanaGame g = GridFlowTests.NewGame(51);
            int poss = g.Run.Possessed, loyal = (poss + 1) % 4;
            GridFlowTests.Play(g, 51, x => x.Phase == FlowPhase.GrandMap);
            GrandMap m = g.Grid;
            MapCase n = m.Toward(0);
            n.Done = false; n.Mask = CaseKind.Hidden; n.Rigged = false; n.Sabotaged = false; n.Kind = CaseKind.Event;
            if (m.Door == n) { MapCase d = m.Cases.First(c => !c.Done && c.Kind == CaseKind.Nuee && GrandMap.Dist(c, m.Pos) > 2); d.Kind = CaseKind.Porte; m.Door = d; }
            GridV pv = g.ViewFor(poss).grid;
            // l'Œil qui piège, les sabotages de la partie (ids 10, 11 et 13), Détourner la table, puis Déplacer la Porte
            int sb = ArcanaGame.SabEyesBase;
            Assert.Equal(new[] { ArcanaGame.CoupSpoil, sb, sb + 1, sb + 3, ArcanaGame.CoupDetour, ArcanaGame.CoupDoor }, pv.coups.Select(c => c.id));
            GridCoupV coup = pv.coups[0];
            Assert.Equal("L'Œil qui piège", coup.name);
            Assert.Empty(g.ViewFor(loyal).grid.coups);
            Assert.False(g.Apply(FlowIntent.Of(poss, IntentKind.Coup, ArcanaGame.CoupBall)));       // plus de boule troublée
            Assert.False(g.Apply(FlowIntent.Of(poss, IntentKind.Coup, ArcanaGame.CoupRig, 0)));     // ni de Porte faussée
            g.Drain();
            Assert.True(g.Apply(FlowIntent.Of(poss, IntentKind.Coup, ArcanaGame.CoupSpoil, 0)));
            Assert.Equal(CaseKind.Piege, n.Kind);
            List<FlowEvent> ev = g.Drain();
            Assert.Contains(ev, e => e.kind == "menace" && e.vis == 0);
            Assert.Contains(ev, e => e.kind == "yeux" && e.vis == 0 && e.text.Contains("L'Œil qui piège"));
            Assert.Contains(ev, e => e.kind == "sabotage" && e.vis == 1 && e.forPlayer == poss);
            Assert.True(g.ViewFor(loyal).eyes[ArcanaRun.EyePiege].used);
            Assert.False(g.Apply(FlowIntent.Of(poss, IntentKind.Coup, ArcanaGame.CoupSpoil, 0)));   // une fois par étage
            Assert.True(g.ViewFor(poss).grid.coups[0].used);
        }

        [Fact]
        public void En_combat_l_ecran_du_possede_propose_les_deux_yeux_et_l_oeil_ouvert_se_voit_de_toute_la_table()
        {
            ArcanaGame g = GridFlowTests.NewGame(5);
            bool ok = GridFlowTests.Play(g, 5, x => x.Phase == FlowPhase.Combat && x.Combat != null && !x.Combat.Over && !x.Combat.Announcing
                && x.Combat.Hero(x.Run.Possessed) is HeroUnit h && h.Alive && !h.Ended && x.Run.EyeReady(ArcanaRun.EyeFrappe));
            Assert.True(ok, "Pas de combat atteint.");
            int poss = g.Run.Possessed, loyal = (poss + 1) % 4;
            CombatV c = g.ViewFor(poss).combat;
            Assert.Equal(new[] { (int)ShadowOp.OeilFrappe, (int)ShadowOp.OeilReveil }, c.voiceOptions.Select(o => o.index));
            OptionV frappe = c.voiceOptions[0];
            Assert.Equal("L'Œil qui frappe", frappe.label);
            Assert.Equal(c.heroes.Where(h => h.alive).Select(h => h.id), frappe.targets);
            Assert.Empty(g.ViewFor(loyal).combat.voiceOptions);
            EyeV mine = g.ViewFor(poss).secret.eyes[ArcanaRun.EyeFrappe];
            Assert.True(mine.ready);
            Assert.Equal((int)ShadowOp.OeilFrappe, mine.a);
            Assert.True(g.Apply(FlowIntent.Of(poss, IntentKind.UseVoice, (int)ShadowOp.OeilFrappe, loyal)));
            Assert.True(g.Run.EyeUsed[ArcanaRun.EyeFrappe]);
            Assert.True(g.ViewFor(loyal).eyes[ArcanaRun.EyeFrappe].used);
            Assert.False(g.ViewFor(poss).secret.eyes[ArcanaRun.EyeFrappe].ready);
            Assert.False(g.Apply(FlowIntent.Of(poss, IntentKind.UseVoice, (int)ShadowOp.OeilFrappe, loyal)));
        }

        [Fact]
        public void A_chaque_nouvel_etage_les_trois_yeux_se_rouvrent()
        {
            // Toutes les tables de robots ne passent pas la première Porte (la table perd 65 fois sur 100) : on en essaie plusieurs.
            int seen = 0;
            for (ulong seed = 7; seed < 27 && seen < 2; seed++)
            {
                ArcanaGame g = GridFlowTests.NewGame(seed);
                GridFlowTests.Play(g, seed, x => x.Grid != null && x.Grid.Floor >= 1, null);
                if (g.Grid == null || g.Grid.Floor < 1) continue;
                seen++;
                for (int i = 0; i < ArcanaRun.EyeCount; i++) Assert.True(g.Run.EyeReady(i));
            }
            Assert.True(seen > 0, "Le deuxième étage n'a pas été atteint.");
        }

        [Fact]
        public void Le_Murmure_souffle_au_possede_seul_le_bon_oeil()
        {
            ArcanaGame g = GridFlowTests.NewGame(51);
            GridFlowTests.Play(g, 51, x => x.Phase == FlowPhase.GrandMap);
            int poss = g.Run.Possessed, loyal = (poss + 1) % 4;
            GrandMap m = g.Grid;
            MapCase n = m.Toward(0);
            n.Done = false; n.Mask = CaseKind.Hidden; n.Rigged = false; n.Sabotaged = false; n.Kind = CaseKind.Combat;
            if (m.Door == n) { MapCase d = m.Cases.First(c => !c.Done && c.Kind == CaseKind.Nuee && GrandMap.Dist(c, m.Pos) > 2); d.Kind = CaseKind.Porte; m.Door = d; }
            g.Run.DoorMoveUsed = true; g.Run.DetourUsed = true;   // la Porte toute proche, le Murmure soufflerait d'abord de la déplacer, ou de détourner la table
            SecretV s = g.ViewFor(poss).secret;
            Assert.Contains("L'Œil qui piège", s.whisper);
            Assert.Equal(ArcanaRun.EyePiege, s.whisperEye);
            Assert.InRange(s.whisperTarget, 0, 3);
            Assert.Equal("", g.ViewFor(loyal).secret.whisper);
        }
    }
}
