using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Le combat final (Melchisédech tenu par le possédé), la Dîme, les objectifs et les événements votés.
    public class ArcanaFinalTests
    {
        private static readonly ArcanaCatalog Cat = ArcanaContent.Build();
        private static readonly string[] Four = { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent };

        private static ArcanaRun Run(int possessed = 1, ulong seed = 5)
        {
            var run = new ArcanaRun(Cat, new Rng(seed));
            foreach (string c in Four) run.AddPlayer(c);
            if (possessed >= 0) run.SetPossessed(possessed);
            return run;
        }

        /// Met une carte précise dans la main de Melchisédech et renvoie sa position.
        private static int GiveBoss(ArcanaCombat k, string id)
        {
            k.Boss.Hand.Add(Cat.BossCards[id]);
            return k.Boss.Hand.Count - 1;
        }

        [Fact]
        public void Au_combat_final_le_possede_quitte_la_table_et_tient_Melchisedech()
        {
            ArcanaRun run = Run(1);
            ArcanaCombat k = run.StartFinal();
            Assert.Equal(3, k.Heroes.Count);
            Assert.DoesNotContain(k.Heroes, h => h.Class.Id == ArcanaContent.Rat);
            Assert.Equal(ArcanaCombat.BossPlayerId, run.FinalSeats[1]);
            Assert.Equal(0, run.FinalSeats[0]);
            Assert.Equal(1, run.FinalSeats[2]);
            Assert.NotNull(k.Boss);
            Assert.Equal(1, k.Boss.Player);
            Assert.Equal(Cat.Balance.BossHand, k.Boss.Hand.Count);
            Assert.Equal(Cat.Balance.BossEnergy, k.Boss.Energy);
            Assert.DoesNotContain(k.Heroes, h => h.Possessed);
        }

        [Fact]
        public void Tant_que_Melchisedech_annonce_les_heros_attendent()
        {
            ArcanaCombat k = Run().StartFinal();
            Assert.True(k.Announcing);
            Assert.False(k.Play(0, 0, k.Boss.Unit.Id));
            Assert.False(k.EndTurn(0));
            Assert.True(k.BossCommit());
            Assert.False(k.Announcing);
            HeroUnit h = k.Hero(0);
            int i = h.Hand.FindIndex(c => c.Def.Aim == Aim.Enemy);
            Assert.True(k.Play(0, i, k.Boss.Unit.Id));
        }

        [Fact]
        public void Une_carte_posee_par_Melchisedech_est_une_intention_qui_frappe_apres_les_heros()
        {
            ArcanaCombat k = Run().StartFinal();
            int i = GiveBoss(k, "petite_main");
            HeroUnit target = k.Hero(2);
            int hp = target.Hp;
            int energy = k.Boss.Energy;
            Assert.True(k.BossPlayCard(i, target.Id));
            Assert.Equal(energy - 1, k.Boss.Energy);
            Assert.Equal(hp, target.Hp);
            PlayerView v = k.ViewFor(0);
            IntentView iv = v.Foes[0].Intents.Single();
            // Petite Main frappe toute la table, comme les anges.
            Assert.Equal("AttackAll", iv.Kind);
            Assert.True(iv.Amount > 0);
            int[] before = k.Heroes.Select(h => h.Hp).ToArray();
            k.BossCommit();
            foreach (HeroUnit h in k.Heroes) k.EndTurn(h.Id);
            Assert.Equal(hp - iv.Amount, target.Hp);
            Assert.All(k.Heroes.Zip(before, (h, b) => b - h.Hp), d => Assert.Equal(iv.Amount, d));
            Assert.Equal(2, k.Round);
            Assert.True(k.Announcing);
        }

        [Fact]
        public void Une_carte_face_cachee_n_est_vue_que_du_Hibou_et_une_seule_par_tour()
        {
            ArcanaCombat k = Run(1).StartFinal();
            int owl = k.Heroes.First(h => h.Class.Id == ArcanaContent.Hibou).Id;
            int toad = k.Heroes.First(h => h.Class.Id == ArcanaContent.Crapaud).Id;
            k.Boss.HiddenLeft = 1;   // l'ancienne règle (une carte cachée par tour), éteinte dans le jeu depuis le 18 décembre : Balance.BossHiddenPerTurn = 0
            int i = GiveBoss(k, "caprice");
            Assert.True(k.BossPlayCard(i, toad, hidden: true));
            Assert.Equal("Inconnue", k.ViewFor(toad).Foes[0].Intents.Single().Kind);
            Assert.Equal("Attack", k.ViewFor(owl).Foes[0].Intents.Single().Kind);
            Assert.Equal("Attack", k.ViewFor(ArcanaCombat.BossPlayerId).Foes[0].Intents.Single().Kind);
            int j = GiveBoss(k, "caprice");
            Assert.True(k.BossPlayCard(j, toad, hidden: true));   // plus de carte cachée à poser : celle-ci se voit
            Assert.False(k.Boss.Committed.Last().Hidden);
            // Seul celui qui tient Melchisédech voit sa main.
            Assert.NotNull(k.ViewFor(ArcanaCombat.BossPlayerId).Boss);
            Assert.Null(k.ViewFor(toad).Boss);
        }

        /// Loïc, 23 décembre : « Melchisédech est trop faible ». Affaiblir les anges (FoeHpPercent) l'avait affaibli aussi : plus maintenant.
        [Fact]
        public void Regler_la_vie_des_anges_ne_change_pas_celle_de_Melchisedech()
        {
            ArcanaCatalog cat = ArcanaContent.Build();
            var bl = new BossLoadout { Player = 0 };
            int before = ArcanaCombat.FinalBossHp(cat.Balance, 3, bl);
            cat.Balance.FoeHpPercent = 20;
            Assert.Equal(before, ArcanaCombat.FinalBossHp(cat.Balance, 3, bl));
            cat.Balance.FinalHpPercent *= 2;
            Assert.True(ArcanaCombat.FinalBossHp(cat.Balance, 3, bl) > before);
        }

        [Fact]
        public void A_la_moitie_de_ses_PV_les_roues_du_Trone_tournent()
        {
            ArcanaCombat k = Run().StartFinal();
            k.Boss.Unit.Hp = k.Boss.Unit.MaxHp / 2 - 1;
            k.BossCommit();
            foreach (HeroUnit h in k.Heroes) k.EndTurn(h.Id);
            Assert.True(k.Boss.ThroneTurned);
            Assert.Equal(Cat.Balance.BossEnergy + 1, k.Boss.Energy);
        }

        [Fact]
        public void La_table_gagne_en_battant_Melchisedech_le_possede_gagne_si_tous_tombent()
        {
            ArcanaRun run = Run();
            ArcanaCombat k = run.StartFinal();
            k.BossCommit();
            k.Boss.Unit.Hp = 1;
            int i = k.Hero(0).Hand.FindIndex(c => c.Def.Aim == Aim.Enemy);
            k.Play(0, i, k.Boss.Unit.Id);
            Assert.True(k.Over && k.Won);
            run.AfterCombat(k);
            Assert.Equal(RunOutcome.Table, run.Outcome);

            ArcanaRun run2 = Run();
            ArcanaCombat k2 = run2.StartCombat("marge");
            foreach (HeroUnit h in k2.Heroes) h.Hp = 1;
            int guard = 0;
            while (!k2.Over && guard++ < 30) foreach (HeroUnit h in k2.Heroes) k2.EndTurn(h.Id);
            Assert.True(k2.Over && !k2.Won);
            run2.AfterCombat(k2);
            Assert.Equal(RunOutcome.Possessed, run2.Outcome);
        }

        [Fact]
        public void La_Dime_monte_avec_le_temps_et_le_Regne_renforce_Melchisedech()
        {
            ArcanaRun run = Run(1);
            ArcanaCombat k = run.StartCombat("marge");
            foreach (FoeUnit f in k.Foes) f.Hp = 0;
            k.EndTurn(0); k.EndTurn(1); k.EndTurn(2); k.EndTurn(3);
            Assert.True(k.Won);
            CombatReport rep = run.AfterCombat(k);
            Assert.True(rep.DimeGained >= 1);
            Assert.Equal(rep.DimeGained, run.Dime);
            Assert.Equal(rep.DimeGained, run.DimeGauge);
            Assert.Equal(1, run.Reign);
            Assert.True(run.Party[0].Gold > 0);
            BossLoadout bl = run.FinalLoadout();
            Assert.True(bl.HpPercent > Cat.Balance.FinalHostHpPercent[run.Party[run.Possessed].ClassId]);
            Assert.True(run.Covenant);
            Assert.Contains(Cat.Balance.CovenantCard, bl.ExtraCards);
        }

        [Fact]
        public void Un_exorcisme_remet_le_Regne_a_zero_et_brise_l_Alliance()
        {
            ArcanaRun run = Run(1);
            run.Reign = 4; run.Dime = 5; run.DimeGauge = 6;
            Assert.True(run.Buy(1, "sceau_chair"));
            var t = new Tribunal(new[] { 0, 1, 2, 3 });
            t.Vote(0, 1); t.Vote(2, 1); t.Vote(3, 1); t.Vote(1, 0);
            run.ApplyVerdict(t.Resolve(run.Rng, run.Possessed));
            Assert.NotEqual(1, run.Possessed);
            Assert.Equal(0, run.Reign);
            Assert.Equal(1, run.Dime);          // (5 - 3) / 2
            Assert.Equal(5, run.DimeGauge);
            Assert.False(run.Covenant);
            Assert.Contains("sceau_chair", run.Seals);   // les Sceaux restent à Melchisédech
            Assert.Contains(1, run.FormerPossessed);
            BossLoadout bl = run.FinalLoadout();
            Assert.Equal(run.Possessed, bl.Player);
            Assert.DoesNotContain(Cat.Balance.CovenantCard, bl.ExtraCards);
        }

        [Fact]
        public void Le_possede_achete_en_secret_et_la_table_ne_voit_que_l_effet()
        {
            ArcanaRun run = Run(1);
            run.Dime = 3;
            Assert.False(run.Buy(0, "benir"));           // un innocent ne peut rien acheter
            Assert.True(run.Buy(1, "benir"));
            Assert.Equal(3 - Cat.Buys["benir"].Cost, run.Dime);
            ArcanaCombat plain = Run(1).StartCombat("marge");
            ArcanaCombat k = run.StartCombat("marge");
            Assert.True(k.Foes[0].MaxHp > plain.Foes[0].MaxHp);
            ArcanaEvent e = k.Log.First(x => x.Vfx == "dime_benir");
            Assert.Equal(Visibility.Public, e.Visibility);
            Assert.Equal(-1, e.Actor);
            Assert.Empty(run.Pending);
            // Un Sceau ne s'achète qu'une fois.
            run.Dime = 10;
            Assert.True(run.Buy(1, "sceau_silence"));
            Assert.False(run.Buy(1, "sceau_silence"));
            Assert.Equal(Cat.Balance.SilenceMarks, run.FinalLoadout().ArcaneShields);
        }

        [Fact]
        public void Le_Sceau_du_Silence_avale_les_premieres_Marques_posees_sur_Melchisedech()
        {
            ArcanaRun run = Run(1);
            run.Dime = 3; run.Buy(1, "sceau_silence");
            ArcanaCombat k = run.StartFinal();
            k.BossCommit();
            FoeUnit m = k.Boss.Unit;
            int n = Cat.Balance.SilenceMarks;
            for (int i = 0; i < n; i++) k.AddMark(k.Hero(0), m, Suit.Epee, 2);
            Assert.Equal(0, m.Marks.Sum());
            Assert.Equal(n, k.Log.Count(e => e.Vfx == "sceau_silence"));
            k.AddMark(k.Hero(0), m, Suit.Epee, 2);
            Assert.Equal(2, m.Marks[(int)Suit.Epee]);
        }

        [Fact]
        public void Objectif_secret_le_Silence_reussit_sans_Grand_Arcane()
        {
            ArcanaRun run = Run(1);
            ArcanaCombat k = run.StartCombat("marge");
            Assert.NotNull(run.Objective);
            run.Objective = Cat.Objectives["silence"];
            foreach (FoeUnit f in k.Foes) f.Hp = 0;
            foreach (HeroUnit h in k.Heroes) k.EndTurn(h.Id);
            Assert.True(run.ObjectiveMet(k));
            CombatReport rep = run.AfterCombat(k);
            Assert.True(rep.ObjectiveDone);
            Assert.Equal(Cat.Balance.DimePerCombat + Cat.Balance.DimePerObjective, rep.DimeGained);
        }

        [Fact]
        public void Le_Marteau_la_table_donne_un_pouvoir_a_un_joueur_qui_punit_un_suspect()
        {
            ArcanaRun run = Run(1);
            run.Dime = 2;
            foreach (HeroLoadout p in run.Party) p.Gold = 40;
            VoteEvent ev = Cat.Events["marteau"];
            Assert.True(ev.Vocal);
            VoteSession vote = run.OpenVote(ev);
            vote.Cast(0, 2); vote.Cast(1, 2); vote.Cast(2, 0); vote.Cast(3, 2);
            EventOutcome o = run.ResolveEvent(ev, vote);
            Assert.Equal(2, o.Designated);
            Assert.True(o.HammerPending);
            Assert.Null(run.UseHammer(0, 1, SanctionKind.Saisie));       // seul le porteur frappe
            string text = run.UseHammer(2, 1, SanctionKind.Saisie);
            Assert.NotNull(text);
            Assert.Equal(20, run.Party[1].Gold);
            Assert.Equal(1, run.Dime);                                   // le possédé perd aussi 1 Dîme, en secret
            Assert.DoesNotContain("Dîme", text);
            Assert.Equal(-1, run.PendingHammer);
        }

        [Fact]
        public void Le_Marteau_peut_confisquer_un_souvenir_ou_baillonner()
        {
            ArcanaRun run = Run(1);
            run.Take(3, Cat.Cards["pompon"]);
            int n = run.Party[3].Deck.Count;
            run.PendingHammer = 0;
            Assert.NotNull(run.UseHammer(0, 3, SanctionKind.Confiscation));
            Assert.Equal(n - 1, run.Party[3].Deck.Count);
            run.PendingHammer = 0;
            run.UseHammer(0, 1, SanctionKind.Baillon);
            ArcanaCombat k = run.StartCombat("marge");
            Assert.Equal(Cat.Balance.Energy - 1, k.Hero(1).Energy);
            Assert.Equal(Cat.Balance.VoiceCharges - 1, k.Hero(1).Voices);
            Assert.Equal(Cat.Balance.Energy, k.Hero(0).Energy);
        }

        [Fact]
        public void Le_Tour_de_Garde_si_on_fait_confiance_au_possede_le_malus_ne_le_designe_pas()
        {
            VoteEvent ev = Cat.Events["garde"];
            // On fait confiance à un innocent.
            ArcanaRun loyal = Run(1);
            foreach (HeroLoadout p in loyal.Party) p.Hp = 30;
            VoteSession v1 = loyal.OpenVote(ev);
            v1.Cast(0, 2); v1.Cast(1, 2); v1.Cast(2, 0); v1.Cast(3, 2);
            EventOutcome o1 = loyal.ResolveEvent(ev, v1);
            // On fait confiance au possédé.
            ArcanaRun bad = Run(2);
            foreach (HeroLoadout p in bad.Party) p.Hp = 30;
            VoteSession v2 = bad.OpenVote(ev);
            v2.Cast(0, 2); v2.Cast(1, 2); v2.Cast(2, 0); v2.Cast(3, 2);
            EventOutcome o2 = bad.ResolveEvent(ev, v2);
            // Sur le moment, la table lit exactement la même chose dans les deux cas.
            Assert.Equal(o1.Lines, o2.Lines);
            Assert.Equal(loyal.Party.Select(p => p.Hp), bad.Party.Select(p => p.Hp));
            Assert.Equal(30, loyal.Party[2].Hp);
            Assert.Equal(50, loyal.Party[0].Hp);
            Assert.Equal(loyal.DimeGauge, bad.DimeGauge);
            // Le malus arrive au combat suivant, sous la forme d'un achat ordinaire du possédé.
            Assert.Empty(loyal.Pending);
            Assert.NotEmpty(bad.Pending);
            ArcanaCombat k = bad.StartCombat("marge");
            Assert.Contains(k.Log, e => e.Vfx == "dime_benir" && e.Actor == -1);
            Assert.True(k.Foes[0].Force > 0);
        }

        [Fact]
        public void La_Fouille_montre_le_deck_du_designe_cartes_louches_comprises()
        {
            ArcanaRun run = Run(1);
            run.Take(1, Cat.Cards["main_basse"]);
            VoteEvent ev = Cat.Events["fouille"];
            VoteSession v = run.OpenVote(ev);
            v.Cast(0, 1); v.Cast(1, 0); v.Cast(2, 1); v.Cast(3, 1);
            EventOutcome o = run.ResolveEvent(ev, v);
            Assert.Equal(run.Party[1].Deck.Count, o.Searched.Count);
            Assert.Contains(o.Searched, s => s.Contains("louche"));
        }

        [Fact]
        public void Le_Guichet_nomme_deux_fois_on_est_maudit_et_la_Dime_bouge()
        {
            ArcanaRun run = Run(1);
            run.DimeGauge = 3; run.Dime = 3;
            VoteEvent ev = Cat.Events["guichet"];
            EventOutcome o = run.ResolveNaming(ev, new Dictionary<int, int> { { 0, 1 }, { 1, 2 }, { 2, 1 }, { 3, -1 } });
            Assert.Equal(new[] { 1 }, o.Named);
            // La jauge publique ne bouge pas (elle dévoilerait le possédé) : seule sa bourse secrète bouge.
            Assert.Equal(3, run.DimeGauge);
            Assert.Equal(2, run.Dime);
            Assert.Contains(run.Party[1].Deck, c => c.Def.Id == "stigmate");
            EventOutcome o2 = run.ResolveNaming(ev, new Dictionary<int, int> { { 0, 3 }, { 1, 3 }, { 2, -1 }, { 3, -1 } });
            Assert.Equal(3, run.DimeGauge);
            Assert.Equal(3, run.Dime);
            Assert.Equal(new[] { 3 }, o2.Named);
        }

        [Fact]
        public void Le_Champ_le_bulletin_en_plus_du_possede_fait_perdre_des_PV_a_tous()
        {
            ArcanaRun run = Run(1);
            foreach (HeroLoadout p in run.Party) p.Hp = 50;
            VoteEvent ev = Cat.Events["champ"];
            VoteSession v = run.OpenVote(ev);
            v.Cast(0, 0); v.Cast(1, 1); v.Cast(2, 1); v.Cast(3, 0);
            Assert.False(v.CastExtra(0, 0));
            Assert.True(v.CastExtra(1, 0));
            EventOutcome o = run.ResolveEvent(ev, v);
            Assert.Equal(0, o.Winner);
            Assert.Equal(5, o.Vote.BallotCount);
            Assert.All(run.Party, p => Assert.Equal(43, p.Hp));
            Assert.All(run.Party, p => Assert.Equal(35, p.Gold));
        }

        [Fact]
        public void Les_six_chapitres_ont_chacun_trois_rencontres_un_elite_et_un_boss()
        {
            for (int ch = 1; ch <= 6; ch++)
            {
                foreach (string slot in new[] { "a", "b", "c", "elite", "boss" })
                {
                    Encounter e = Cat.Encounters["ch" + ch + "_" + slot];
                    Assert.Equal(ch, e.Chapter);
                    Assert.Equal(slot == "elite", e.Elite);
                    Assert.Equal(slot == "boss", e.Boss);
                    Assert.All(e.Foes, id => Assert.True(Cat.Foes.ContainsKey(id), id));
                }
            }
            // Les anges d'un chapitre avancé sont plus solides que ceux du premier.
            var early = new ArcanaCombat(Cat, new Rng(1)); foreach (string c in Four) early.AddHero(HeroLoadout.Starter(Cat, c)); early.Start("ch1_a");
            var late = new ArcanaCombat(Cat, new Rng(1)); foreach (string c in Four) late.AddHero(HeroLoadout.Starter(Cat, c)); late.Start("ch3_b");
            Assert.True(late.Foes.First(f => f.Def.Id == "rongeur").MaxHp > early.Foes.First(f => f.Def.Id == "rongeur").MaxHp);
        }

        [Fact]
        public void Une_partie_entiere_de_bots_va_jusqu_au_combat_final()
        {
            var rng = new Rng(2024);
            var run = new ArcanaRun(Cat, rng);
            foreach (string c in Four) run.AddPlayer(c);
            run.PickPossessed();
            foreach (string step in new[] { "marge", "choeur", "pendu" })
            {
                ArcanaCombat k = run.StartCombat(step);
                int poss = run.Possessed, guard = 0;
                while (!k.Over && guard++ < 80) ArcanaBot.PlayRound(k, id => id == poss ? BotStyle.Traitre : BotStyle.Coordonne, rng);
                run.AfterCombat(k);
                if (run.Outcome != RunOutcome.None) return;
                for (int i = 0; i < 4; i++) run.Rest(i);
            }
            ArcanaCombat f = run.StartFinal();
            int g = 0;
            while (!f.Over && g++ < 80) ArcanaBot.PlayRound(f, _ => BotStyle.Coordonne, rng);
            Assert.True(f.Over);
            run.AfterCombat(f);
            Assert.NotEqual(RunOutcome.None, run.Outcome);
        }

        // ---------- Les souvenirs interdits, les Présages qui sautent ----------

        private static ArcanaCombat With(string cls0, string cardId, out HeroUnit h)
        {
            var k = new ArcanaCombat(Cat, new Rng(5));
            k.AddHero(HeroLoadout.Starter(Cat, cls0)); k.AddHero(HeroLoadout.Starter(Cat, cls0 == "hibou" ? "rat" : "hibou"));
            k.Start("marge");
            h = k.Heroes[0];
            h.Hand.Clear(); h.Hand.Add(new CardInst { Def = Cat.Cards[cardId] }); h.Energy = 3;
            return k;
        }

        [Fact]
        public void Les_souvenirs_interdits_ne_sont_pas_dans_les_recompenses()
        {
            foreach (HeroClass c in Cat.Classes.Values)
            {
                Assert.NotNull(c.Forbidden);
                Assert.DoesNotContain(c.Forbidden, c.Loot);
            }
            ArcanaRun run = Run(1);
            Assert.NotNull(run.GiveForbidden(0));
            Assert.Null(run.GiveForbidden(0));
        }

        [Fact]
        public void La_Porte_attire_les_coups_et_se_ferme_aux_allies()
        {
            ArcanaCombat k = With("crapaud", "la_porte", out HeroUnit h);
            Assert.True(k.Play(0, 0));
            Assert.True(h.Armor >= 30 && h.Taunt && h.Sealed);
            HeroUnit ally = k.Heroes[1];
            ally.Hand.Clear(); ally.Hand.Add(new CardInst { Def = Cat.Cards["renfort"] }); ally.Energy = 3;
            Assert.False(k.CanPlay(1, 0, 0));
        }

        [Fact]
        public void La_Moufle_prend_le_coup_qui_ferait_tomber_l_allie()
        {
            ArcanaCombat k = With("rat", "la_moufle", out HeroUnit h);
            HeroUnit ally = k.Heroes[1];
            Assert.True(k.Play(0, 0, 1));
            ally.Hp = 1; ally.Armor = 0;
            foreach (FoeUnit f in k.Foes) { f.Intent = new Move { Op = MoveOp.Attack, Amount = 40 }; f.IntentTarget = 1; }
            int before = h.Hp + h.Armor;
            k.EndTurn(0); k.EndTurn(1);
            Assert.True(ally.Alive);
            Assert.True(h.Hp < before);
        }

        [Fact]
        public void La_Cloche_fait_piocher_tout_le_monde_et_les_attaques_frappent_tous()
        {
            ArcanaCombat k = With("hibou", "la_cloche", out HeroUnit h);
            HeroUnit ally = k.Heroes[1];
            int hand = ally.Hand.Count;
            Assert.True(k.Play(0, 0));
            Assert.Equal(hand + 3, ally.Hand.Count);
            foreach (FoeUnit f in k.Foes) { f.Intent = new Move { Op = MoveOp.Attack, Amount = 40 }; f.IntentTarget = 0; }
            int hp = ally.Hp;
            k.EndTurn(0); k.EndTurn(1);
            Assert.True(ally.Hp < hp);
        }

        [Fact]
        public void Neuf_Heures_coupe_la_cible_en_deux_et_une_carte_du_deck()
        {
            ArcanaCombat k = With("serpent", "neuf_heures", out HeroUnit h);
            FoeUnit f = k.Foes[0];
            int hp = f.Hp, deck = h.Deck.Count;
            Assert.True(k.Play(0, 0, f.Id));
            Assert.Equal(hp - hp / 2, f.Hp);
            Assert.Single(h.Cut);
            Assert.DoesNotContain(h.Cut[0], h.Draw);
            Assert.Equal(deck, h.Deck.Count);
        }

        [Fact]
        public void Les_Presages_d_un_ange_mort_sautent_sur_son_voisin()
        {
            var k = new ArcanaCombat(Cat, new Rng(5));
            k.AddHero(HeroLoadout.Starter(Cat, "crapaud")); k.AddHero(HeroLoadout.Starter(Cat, "rat"));
            k.Start("marge");
            FoeUnit a = k.Foes[0], b = k.Foes[1];
            a.Marks[0] = 1; a.Hp = 1;
            HeroUnit h = k.Heroes[0];
            h.Hand.Clear(); h.Hand.Add(new CardInst { Def = Cat.Cards[Cat.Classes["crapaud"].Starter.First(id => Cat.Cards[id].Kind == CardKind.Attaque && Cat.Cards[id].Aim == Aim.Enemy)] }); h.Energy = 3;
            Assert.True(k.Play(0, 0, a.Id));
            Assert.False(a.Alive);
            Assert.True(k.Foes.Where(f => f.Alive).Sum(f => f.Marks[0]) >= 1);
        }

        [Fact]
        public void Le_Fez_ne_dit_rien_sur_le_moment_quel_que_soit_le_camp_du_porteur()
        {
            VoteEvent ev = Cat.Events["fez"];
            Assert.True(ev.Unique);
            Assert.True(ev.Vocal);
            ArcanaRun loyal = Run(1);
            VoteSession v1 = loyal.OpenVote(ev);
            v1.Cast(0, 2); v1.Cast(1, 2); v1.Cast(2, 0); v1.Cast(3, 2);
            EventOutcome o1 = loyal.ResolveEvent(ev, v1);
            ArcanaRun bad = Run(2);
            VoteSession v2 = bad.OpenVote(ev);
            v2.Cast(0, 2); v2.Cast(1, 2); v2.Cast(2, 0); v2.Cast(3, 2);
            EventOutcome o2 = bad.ResolveEvent(ev, v2);
            Assert.Equal(2, loyal.Fez);
            Assert.Equal(2, bad.Fez);
            // La table lit la même chose, et rien ne bouge : ni PV, ni Dîme, ni achat en attente.
            Assert.Equal(o1.Lines, o2.Lines);
            Assert.Equal(loyal.Party.Select(p => p.Hp), bad.Party.Select(p => p.Hp));
            Assert.Equal(loyal.DimeGauge, bad.DimeGauge);
            Assert.Empty(bad.Pending);
            // Seul le porteur lit une ligne de plus, et elle dépend de son camp.
            Assert.Equal(2, o1.WhisperTo);
            Assert.Equal(2, o2.WhisperTo);
            Assert.Equal(ev.WhisperLoyal, o1.Whisper);
            Assert.Equal(ev.WhisperPossessed, o2.Whisper);
            Assert.DoesNotContain(o1.Whisper, o1.Lines);
            Assert.DoesNotContain(o2.Whisper, o2.Lines);
            // Une seule fois par partie.
            Assert.False(loyal.CanOffer(ev));
            Assert.True(Run(1).CanOffer(ev));
            Assert.True(loyal.CanOffer(Cat.Events["garde"]));
        }

        [Fact]
        public void Le_Fez_sur_un_loyal_aide_la_table_au_combat_final()
        {
            ArcanaRun run = Run(1);
            run.Fez = 2;
            BossLoadout bl = run.FinalLoadout();
            Assert.DoesNotContain(Cat.Balance.FezBossCard, bl.ExtraCards);
            ArcanaCombat k = run.StartFinal();
            HeroUnit wearer = k.Hero(run.FinalSeats[2]);
            Assert.Equal(ArcanaContent.Hibou, wearer.Class.Id);
            foreach (HeroUnit h in k.Heroes)
            {
                Assert.Equal(Cat.Balance.Energy + Cat.Balance.FezTableEnergy, h.Energy);
                Assert.Equal(Cat.Balance.HandSize + Cat.Balance.FezTableDraw, h.Hand.Count);
            }
            Assert.Contains(k.Log, e => e.Vfx == "fez");
            // Sans fez, la même table commence avec l'énergie et la main ordinaires.
            ArcanaCombat plain = Run(1).StartFinal();
            Assert.All(plain.Heroes, h => Assert.Equal(Cat.Balance.Energy, h.Energy));
            Assert.DoesNotContain(plain.Log, e => e.Vfx == "fez");
        }

        [Fact]
        public void Le_porteur_loyal_du_Fez_lit_la_carte_face_cachee()
        {
            // Le Crapaud porte le fez : d'ordinaire, seul le Hibou lit la carte retournée.
            ArcanaRun run = Run(2);
            run.Fez = 0;
            ArcanaCombat k = run.StartFinal();
            k.Boss.HiddenLeft = 1;   // l'ancienne règle, éteinte dans le jeu
            int i = GiveBoss(k, "caprice");
            Assert.True(k.BossPlayCard(i, k.Heroes[1].Id, hidden: true));
            IntentView seen = k.ViewFor(run.FinalSeats[0]).Foes[0].Intents.Single();
            IntentView blind = k.ViewFor(run.FinalSeats[1]).Foes[0].Intents.Single();
            Assert.Equal("Attack", seen.Kind);
            Assert.NotEqual("Attack", blind.Kind);
        }

        [Fact]
        public void Le_Fez_sur_le_possede_renforce_Melchisedech()
        {
            ArcanaRun plain = Run(1);
            ArcanaRun run = Run(1);
            run.Fez = 1;
            BossLoadout a = plain.FinalLoadout();
            BossLoadout b = run.FinalLoadout();
            Assert.Equal(Cat.Balance.FezBossCards, b.ExtraCards.Count(c => c == Cat.Balance.FezBossCard));
            Assert.Equal(a.FirstTurnEnergy + Cat.Balance.FezBossEnergy, b.FirstTurnEnergy);
            Assert.True(b.HpPercent > a.HpPercent);
            Assert.Equal(-1, b.FezPlayer);
            ArcanaCombat k = run.StartFinal();
            Assert.All(k.Heroes, h => Assert.Equal(Cat.Balance.Energy, h.Energy));
            Assert.DoesNotContain(k.Log, e => e.Vfx == "fez");
            Assert.Equal(Cat.Balance.BossEnergy + b.FirstTurnEnergy, k.Boss.Energy);
        }

        [Fact]
        public void Le_Fez_suit_la_tete_pas_la_possession()
        {
            // Le possédé reçoit le fez, puis il est démasqué : le fez reste sur lui, et lui est redevenu loyal.
            ArcanaRun run = Run(1);
            run.Fez = 1;
            run.SetPossessed(3);
            BossLoadout bl = run.FinalLoadout();
            Assert.Equal(1, bl.FezPlayer);
            Assert.DoesNotContain(Cat.Balance.FezBossCard, bl.ExtraCards);
            // Et l'inverse : un loyal coiffé qui devient possédé emporte le fez du mauvais côté.
            ArcanaRun turn = Run(1);
            turn.Fez = 3;
            turn.SetPossessed(3);
            Assert.Contains(Cat.Balance.FezBossCard, turn.FinalLoadout().ExtraCards);
            // Au tribunal, si la possession retombe sur le porteur, lui seul l'apprend.
            ArcanaRun court = Run(1);
            court.Fez = 3;
            var hit = new TribunalResult { Accused = 1, Convicted = true, WasPossessed = true, NewPossessed = 3 };
            court.ApplyVerdict(hit);
            Assert.Equal(3, hit.WhisperTo);
            Assert.Equal(Cat.Balance.FezMovedLine, hit.Whisper);
            ArcanaRun other = Run(1);
            other.Fez = 3;
            var miss = new TribunalResult { Accused = 1, Convicted = true, WasPossessed = true, NewPossessed = 0 };
            other.ApplyVerdict(miss);
            Assert.Null(miss.Whisper);
        }

        [Fact]
        public void La_Poignee_de_Main_retire_une_energie_a_chaque_heros_au_tour_suivant()
        {
            ArcanaCombat k = Run().StartFinal();
            int i = GiveBoss(k, "poignee");
            Assert.True(k.BossPlayCard(i));
            k.BossCommit();
            foreach (HeroUnit h in k.Heroes) k.EndTurn(h.Id);
            Assert.Equal(2, k.Round);
            k.BossCommit();
            Assert.All(k.Heroes, h => Assert.Equal(Cat.Balance.Energy - 1, h.Energy));
        }
    }
}
