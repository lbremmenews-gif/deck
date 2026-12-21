using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.FlowTests
{
    /// Les indices : épreuves, miettes, Veillée, registre, dépositions.
    public class CluesTests
    {
        private static readonly string[] Classes = { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent };
        private const int P = 2; // le possédé des tests

        private static ArcanaGame NewGame(ulong seed = 7, int players = 4, bool clues = true)
        {
            FlowOptions opt = FlowOptions.Short();
            opt.Clues = clues;
            var g = new ArcanaGame(ArcanaContent.Build(), seed, opt) { ForcedPossessed = P };
            for (int i = 0; i < players; i++) g.AddPlayer(Classes[i], "J" + (i + 1));
            g.Start();
            g.AutoBags();
            g.Drain();
            return g;
        }

        private static bool Act(ArcanaGame g, int seat, IntentKind k, int a = -1, int b = -1, int c = -1) => g.Apply(FlowIntent.Of(seat, k, a, b, c));

        private static void Sleep(ArcanaGame g) { for (int i = 0; i < g.Run.Party.Count; i++) Act(g, i, IntentKind.VigilReady); }

        private static void DeposeNothing(ArcanaGame g) { for (int i = 0; i < g.Run.Party.Count; i++) Act(g, i, IntentKind.Depose, -1); }

        [Fact]
        public void Le_tronc_rempli_soigne_la_table_et_donne_un_bon_au_plus_genereux()
        {
            ArcanaGame g = NewGame();
            foreach (HeroLoadout l in g.Run.Party) l.Hp -= 20;
            int hp = g.Run.Party[0].Hp, gold = g.Run.Party[1].Gold;
            g.ForceTrial("tronc", false);
            Assert.Equal(FlowPhase.Trial, g.Phase);
            Assert.True(g.ViewFor(0).voiceChat);
            Assert.False(Act(g, 0, IntentKind.TrialAct, 4));
            Assert.True(Act(g, 0, IntentKind.TrialAct, 2));
            Assert.False(Act(g, 0, IntentKind.TrialAct, 1));
            Assert.True(Act(g, 1, IntentKind.TrialAct, 3));
            Assert.True(Act(g, 2, IntentKind.TrialAct, 0));
            Assert.True(Act(g, 3, IntentKind.TrialAct, 2));
            Assert.Equal(FlowPhase.Map, g.Phase);
            Assert.Equal(hp + ArcanaGame.TroncHeal, g.Run.Party[0].Hp);
            Assert.Equal(gold - 3 * ArcanaGame.TroncPainPrice, g.Run.Party[1].Gold);
            FlowView v = g.ViewFor(0);
            Assert.Equal(1, v.seats[1].bons);
            Assert.Equal(0, v.seats[0].bons);
            Assert.Equal(1, g.CrumbsOf(2));
            // chacun a vu son voisin de gauche, et lui seul
            FicheV f = Assert.Single(v.fiches);
            Assert.Equal(ArcanaGame.KindTemoin, f.kind);
            Assert.Equal(1, f.a);
            Assert.Equal(3, f.answer);
            Assert.Equal(0, Assert.Single(g.ViewFor(1).fiches).answer);
            // le compte rendu public donne le total, jamais qui a mis quoi
            Assert.Contains(v.notice.lines, s => s.Contains("7 pains"));
            Assert.DoesNotContain(v.notice.lines, s => s.Contains("J3"));
        }

        [Fact]
        public void Le_tronc_vide_fait_monter_la_dime()
        {
            ArcanaGame g = NewGame();
            int dime = g.Run.DimeGauge;
            g.ForceTrial("tronc", false);
            for (int i = 0; i < 4; i++) Assert.True(Act(g, i, IntentKind.TrialAct, i == 0 ? 1 : 0));
            Assert.Equal(dime + 1, g.Run.DimeGauge);
            Assert.All(g.ViewFor(0).seats, s => Assert.Equal(0, s.bons));
        }

        private static void Rope(ArcanaGame g, int a, int b, bool dropA, bool dropB)
        {
            g.ForceTrial("corde", false);
            for (int i = 0; i < 4; i++) Assert.True(Act(g, i, IntentKind.TrialAct, i < 2 ? a : b));
            FlowView v = g.ViewFor(a);
            Assert.Equal(1, v.trial.stage);
            Assert.Contains(a, v.trial.roped);
            Assert.Contains(b, v.trial.roped);
            int other = Enumerable.Range(0, 4).First(i => i != a && i != b);
            Assert.False(g.ViewFor(other).trial.iAct);
            Assert.False(Act(g, other, IntentKind.TrialAct, 0));
            Assert.True(Act(g, a, IntentKind.TrialAct, dropA ? 1 : 0));
            Assert.True(Act(g, b, IntentKind.TrialAct, dropB ? 1 : 0));
        }

        [Fact]
        public void La_corde_tenue_paie_toute_la_table()
        {
            ArcanaGame g = NewGame();
            int gold = g.Run.Party[3].Gold;
            Rope(g, 0, 1, false, false);
            Assert.Equal(gold + ArcanaGame.RopeGoldAll, g.Run.Party[3].Gold);
            FlowView v = g.ViewFor(3);
            Assert.Equal(1, v.seats[0].bons);
            Assert.Equal(1, v.seats[1].bons);
        }

        [Fact]
        public void La_corde_lachee_ne_dit_pas_qui_a_lache()
        {
            foreach (bool first in new[] { true, false })
            {
                ArcanaGame g = NewGame();
                int hp0 = g.Run.Party[0].Hp, hp1 = g.Run.Party[1].Hp, gold = g.Run.Party[first ? 0 : 1].Gold;
                Rope(g, 0, 1, first, !first);
                // les deux perdent autant : les PV, publics, ne désignent personne
                Assert.Equal(hp0 - ArcanaGame.RopeHurt, g.Run.Party[0].Hp);
                Assert.Equal(hp1 - ArcanaGame.RopeHurt, g.Run.Party[1].Hp);
                Assert.Equal(gold + ArcanaGame.RopeGoldThief, g.Run.Party[first ? 0 : 1].Gold);
                Assert.Equal(ArcanaGame.CrumbRopeDropped, g.CrumbsOf(first ? 0 : 1));
                List<FlowEvent> log = g.Drain();
                // ce qu'un tiers lit est le même texte dans les deux cas
                string seen = string.Join("|", log.Where(e => ArcanaGame.Visible(e, 3) && e.kind != "voix_off").Select(e => e.text));
                Assert.DoesNotContain("Tu as", seen);
                Assert.Contains(log, e => e.vis == 1 && e.forPlayer == (first ? 1 : 0) && e.text.Contains("L'autre a lâché"));
                Assert.All(g.ViewFor(3).seats, s => Assert.Equal(0, s.bons));
            }
        }

        [Fact]
        public void Un_tiers_lit_la_meme_chose_quel_que_soit_le_lacheur()
        {
            string Seen(bool first)
            {
                ArcanaGame g = NewGame();
                Rope(g, 0, 1, first, !first);
                FlowView v = g.ViewFor(3);
                return string.Join("|", v.notice.lines) + "|" + string.Join(",", v.seats.Select(s => s.hp + "/" + s.bons)) + "|" + v.gold;
            }
            Assert.Equal(Seen(true), Seen(false));
        }

        private static ArcanaGame AtVigil(int players = 4)
        {
            ArcanaGame g = NewGame(7, players);
            g.ForceTrial("tronc", true);
            for (int i = 0; i < players; i++) Assert.True(Act(g, i, IntentKind.TrialAct, 2));
            Assert.Equal(FlowPhase.Vigil, g.Phase);
            return g;
        }

        [Fact]
        public void La_veillee_donne_un_flair_par_bon_et_pas_de_piste_sans_combat()
        {
            ArcanaGame g = AtVigil(); // tout le monde a mis 2 : tout le monde a un bon
            FlowView v = g.ViewFor(0);
            Assert.Equal(0, v.vigil.peseesLeft); // aucun combat joué : aucune piste à demander
            Assert.Equal(1, v.vigil.flairsLeft);
            Assert.Empty(v.vigil.tricks);
            Assert.Equal(0, v.vigil.tricksLeft);
            Assert.False(Act(g, 0, IntentKind.VigilAsk, ArcanaGame.KindFlair, 0, 1)); // pas soi-même à quatre
            Assert.True(Act(g, 0, IntentKind.VigilAsk, ArcanaGame.KindFlair, 1, P));
            Assert.False(Act(g, 0, IntentKind.VigilAsk, ArcanaGame.KindFlair, 1, 3)); // plus de bon
            Assert.False(Act(g, 0, IntentKind.VigilAsk, ArcanaGame.KindPesee, 1)); // pas de combat n° 1
            Assert.True(Act(g, 1, IntentKind.VigilAsk, ArcanaGame.KindFlair, 0, 3));
            Assert.False(Act(g, 0, IntentKind.VigilTrick, ArcanaGame.TrickRetouch, 1)); // un loyal n'a pas de tour
            Sleep(g);
            Assert.Equal(FlowPhase.Tribunal, g.Phase);
            FlowView a = g.ViewFor(0), b = g.ViewFor(1);
            FicheV flair = a.fiches.Single(f => f.kind == ArcanaGame.KindFlair);
            Assert.Equal(1, flair.answer);
            Assert.Contains("sent le pain", flair.text);
            Assert.Equal(0, b.fiches.Single(f => f.kind == ArcanaGame.KindFlair).answer);
            Assert.Equal(0, a.seats[0].bons);
            Assert.True(a.register.known);
            Assert.False(a.register.retouched);
            Assert.Equal(4, a.register.rows.Count);
            Assert.Equal("Le registre de la Taupe", a.notice.title);
        }

        [Fact]
        public void Le_possede_n_a_qu_un_tour_retoucher()
        {
            ArcanaGame g = AtVigil();
            FlowView v = g.ViewFor(P);
            Assert.Single(v.vigil.tricks);
            Assert.Equal(2, v.vigil.tricksLeft); // un tour, plus un par bon
            Assert.True(Act(g, P, IntentKind.VigilTrick, ArcanaGame.TrickRetouch, 0));
            Assert.False(Act(g, P, IntentKind.VigilTrick, ArcanaGame.TrickSow, 3));   // semer et s'essuyer ont disparu avec les miettes
            Assert.False(Act(g, P, IntentKind.VigilTrick, ArcanaGame.TrickWipe));
            Assert.True(Act(g, P, IntentKind.VigilTrick, ArcanaGame.TrickRetouch, 3));
            Assert.False(Act(g, P, IntentKind.VigilTrick, ArcanaGame.TrickRetouch, 1)); // deux tours, pas trois
            Assert.True(Act(g, 0, IntentKind.VigilAsk, ArcanaGame.KindFlair, 1, P));   // retouché : dira non
            Assert.True(Act(g, 1, IntentKind.VigilAsk, ArcanaGame.KindFlair, 0, P));   // intact : dira oui
            Sleep(g);
            Assert.Equal(0, g.ViewFor(0).fiches.Single(f => f.kind == ArcanaGame.KindFlair).answer);
            Assert.Equal(1, g.ViewFor(1).fiches.Single(f => f.kind == ArcanaGame.KindFlair).answer);
            RegisterV r = g.ViewFor(3).register;
            Assert.True(r.retouched);
            Assert.Contains(r.lines, s => s.Contains("encre fraîche"));
            Assert.Equal(0, g.ViewFor(0).seats[P].bons); // le bon du possédé est parti dans son second tour
        }

        [Fact]
        public void Les_depositions_sont_retournees_ensemble_et_un_faux_ressemble_a_un_vrai()
        {
            ArcanaGame g = AtVigil();
            Assert.True(Act(g, 0, IntentKind.VigilAsk, ArcanaGame.KindFlair, 1, P));
            Sleep(g);
            FlowView v = g.ViewFor(0);
            Assert.Equal(0, v.tribunal.stage);
            Assert.False(Act(g, 0, IntentKind.Accuse, P)); // pas de vote avant les dépositions
            int flair = v.fiches.Single(f => f.kind == ArcanaGame.KindFlair).index;
            Assert.True(Act(g, 0, IntentKind.Depose, flair));
            Assert.Empty(g.ViewFor(1).tribunal.depositions); // rien ne se lit avant que tout le monde ait posé
            Assert.True(g.ViewFor(1).seats[0].ready);
            // le possédé écrit un Flair qui accuse J1 et J2
            Assert.True(g.Apply(new FlowIntent { player = P, kind = (int)IntentKind.Depose, a = -2, pts = new[] { ArcanaGame.KindFlair, 0, 1, 1 } }));
            Assert.False(g.Apply(new FlowIntent { player = 1, kind = (int)IntentKind.Depose, a = -2, pts = new[] { ArcanaGame.KindFlair, 1, 3, 1 } })); // pas soi-même
            Assert.True(Act(g, 1, IntentKind.Depose, -1));
            Assert.True(Act(g, 3, IntentKind.Depose, 0)); // son Témoin
            v = g.ViewFor(3);
            Assert.Equal(1, v.tribunal.stage);
            Assert.Equal(4, v.tribunal.depositions.Count);
            DepositionV real = v.tribunal.depositions[0], fake = v.tribunal.depositions[P];
            Assert.Equal(real.fiche.kind, fake.fiche.kind);
            Assert.Equal(real.fiche.title, fake.fiche.title);
            Assert.Equal("J1 ou J2 : l'un des deux sent le pain.", fake.fiche.text);
            Assert.True(v.tribunal.depositions[1].nothing);
            // puis on vote comme avant
            Assert.True(Act(g, 0, IntentKind.Accuse, P));
            Assert.True(Act(g, 1, IntentKind.Accuse, P));
            Assert.True(Act(g, 3, IntentKind.Accuse, P));
            Assert.True(Act(g, P, IntentKind.Accuse, 0));
            Assert.Equal(1, g.Run.Exorcisms);
            // le possédé a changé : les vieilles fiches sont brûlées, les miettes repartent de zéro
            for (int i = 0; i < 4; i++) { Assert.Empty(g.ViewFor(i).fiches); Assert.Equal(0, g.CrumbsOf(i)); }
        }

        [Fact]
        public void Le_possede_condamne_au_tribunal_lance_le_film_de_la_Delivrance_sur_tous_les_ecrans()
        {
            ArcanaGame g = AtVigil();
            Sleep(g);
            DeposeNothing(g);
            g.Drain();
            Assert.True(Act(g, 0, IntentKind.Accuse, P));
            Assert.True(Act(g, 1, IntentKind.Accuse, P));
            Assert.True(Act(g, 3, IntentKind.Accuse, P));
            Assert.True(Act(g, P, IntentKind.Accuse, 0));
            FlowEvent fx = Assert.Single(g.Drain(), x => x.kind == ArcanaGame.DeliveranceFilm);
            Assert.Equal(P, fx.target);                  // le délivré : le film ne dit rien du nouvel hôte
            // le compte rendu en images : le compte de chacun (sans dire qui), le condamné tamponné, une phrase courte
            NoticeV n = g.ViewFor(0).notice;
            Assert.Equal("Le tribunal", n.title);
            Assert.Equal(4, n.tally.Count); Assert.Equal(3, n.tally[P]); Assert.Empty(n.votes);
            Assert.Equal(P, n.focus); Assert.Equal("DÉLIVRÉ", n.stamp); Assert.Equal("C'était la bonne âme.", n.verdict);
            Assert.Equal("", fx.text);
            for (int i = 0; i < 4; i++) Assert.True(ArcanaGame.Visible(fx, i));

            // un innocent condamné : pas de film
            ArcanaGame h = AtVigil();
            Sleep(h);
            DeposeNothing(h);
            h.Drain();
            for (int i = 0; i < 4; i++) Assert.True(Act(h, i, IntentKind.Accuse, i == 0 ? 1 : 0));
            Assert.DoesNotContain(h.Drain(), x => x.kind == ArcanaGame.DeliveranceFilm);
        }

        [Fact]
        public void Les_gestes_du_possede_laissent_des_miettes()
        {
            ArcanaGame g = NewGame();
            g.Run.Dime = 10;
            Assert.True(Act(g, P, IntentKind.SecretBuy, 0));
            Assert.Equal(ArcanaGame.CrumbSecretBuy, g.CrumbsOf(P));
            Assert.Equal(0, g.CrumbsOf(0));
        }

        [Fact]
        public void Un_loyal_ne_voit_ni_miettes_ni_tours_ni_fiches_des_autres()
        {
            // Les trois moments doivent être vus sur l'ensemble des graines : une table de robots peut tomber avant l'hôtel sur l'une d'elles.
            bool sawVigil = false, sawTrial = false, sawDepo = false;
            for (ulong seed = 1; seed <= 6; seed++)
            {
                FlowOptions opt = FlowOptions.Short();
                var g = new ArcanaGame(FlowTests.SoftBlows(), seed, opt);   // coups d'avant le 19 décembre : la table doit vivre jusqu'au tribunal
                for (int i = 0; i < 4; i++) g.AddPlayer(Classes[i], "J" + (i + 1));
                g.Start();
                var rng = new Rng(seed * 31 + 5);
                int steps = 0;
                while (g.Phase != FlowPhase.Over && steps++ < 300000)
                {
                    for (int seat = 0; seat < 4 && g.Phase != FlowPhase.Over; seat++)
                    {
                        FlowView v = g.ViewFor(seat);
                        sawVigil |= g.Phase == FlowPhase.Vigil; sawTrial |= g.Phase == FlowPhase.Trial;
                        sawDepo |= g.Phase == FlowPhase.Tribunal && v.tribunal.stage == 1 && v.tribunal.depositions.Count == 4;
                        if (seat != g.Run.Possessed)
                        {
                            Assert.Empty(v.vigil.tricks);
                            Assert.Empty(v.vigil.myTricks);
                            Assert.Equal(0, v.vigil.tricksLeft);
                        }
                        if (g.BotStep(seat, rng)) continue;
                        FlowIntent it = FlowBot.Act(v, rng);
                        if (it == null) continue;
                        if (!g.Apply(it) && g.Phase == FlowPhase.Combat) g.Apply(FlowIntent.Of(seat, it.Kind == IntentKind.BossPlay ? IntentKind.BossCommit : IntentKind.EndTurn));
                    }
                    foreach (FlowEvent e in g.Drain())
                        if (e.kind == "fiche") Assert.Equal(1, e.vis);
                }
                Assert.Equal(FlowPhase.Over, g.Phase);
            }
            Assert.True(sawVigil && sawTrial && sawDepo, "veillée " + sawVigil + ", épreuve " + sawTrial + ", dépositions " + sawDepo);
        }

        [Fact]
        public void Sans_indices_la_partie_se_joue_comme_avant()
        {
            ArcanaGame g = NewGame(7, 4, false);
            g.ForceTrial("tronc", true);
            Assert.Equal(FlowPhase.Map, g.Phase);
            Assert.False(g.ViewFor(0).clues);
            var rng = new Rng(99);
            int steps = 0;
            while (g.Phase != FlowPhase.Over && steps++ < 300000)
                for (int seat = 0; seat < 4 && g.Phase != FlowPhase.Over; seat++)
                {
                    Assert.NotEqual(FlowPhase.Trial, g.Phase);
                    Assert.NotEqual(FlowPhase.Vigil, g.Phase);
                    FlowView v = g.ViewFor(seat);
                    if (g.Phase == FlowPhase.Tribunal) Assert.Equal(1, v.tribunal.stage);
                    if (g.BotStep(seat, rng)) continue;
                    FlowIntent it = FlowBot.Act(v, rng);
                    if (it == null) continue;
                    if (!g.Apply(it) && g.Phase == FlowPhase.Combat) g.Apply(FlowIntent.Of(seat, it.Kind == IntentKind.BossPlay ? IntentKind.BossCommit : IntentKind.EndTurn));
                }
            Assert.Equal(FlowPhase.Over, g.Phase);
        }

        [Fact]
        public void A_trois_le_flair_peut_compter_celui_qui_demande()
        {
            ArcanaGame g = AtVigil(3);
            Assert.True(g.ViewFor(0).vigil.flairSelf);
            Assert.True(Act(g, 0, IntentKind.VigilAsk, ArcanaGame.KindFlair, 0, 1));
            Sleep(g);
            Assert.Equal(0, g.ViewFor(0).fiches.Single(f => f.kind == ArcanaGame.KindFlair).answer);
        }

        /// Envoie J1 et J2, puis rend leurs jetons et de quoi les poser.
        private static (FlowView a, FlowView b) Envoys(ArcanaGame g, string id)
        {
            g.ForceTrial(id, false);
            for (int i = 0; i < 4; i++) Assert.True(Act(g, i, IntentKind.TrialAct, i < 2 ? 0 : 1));
            FlowView a = g.ViewFor(0), b = g.ViewFor(1);
            Assert.Equal(1, a.trial.stage);
            Assert.Equal(2, a.trial.tiles.Count);
            Assert.Equal(2, b.trial.tiles.Count);
            Assert.Empty(g.ViewFor(3).trial.tiles);     // les autres ne voient pas les jetons
            Assert.False(g.ViewFor(3).trial.iAct);
            return (a, b);
        }

        [Fact]
        public void Les_deux_envoyes_posent_un_jeton_et_la_table_ne_voit_que_les_jetons()
        {
            bool sawPain = false, sawAsh = false, sawForced = false;
            for (ulong seed = 1; seed <= 40; seed++)
            {
                ArcanaGame g = NewGame(seed);
                int gold = g.Run.Party[3].Gold, deck = g.Run.Party[3].Deck.Count;
                (FlowView a, FlowView b) = Envoys(g, "garde_manger");
                // J1 pose un Pain s'il en a un ; J2 pose une Cendre s'il en a une
                int ia = Math.Max(0, a.trial.tiles.IndexOf(1)), ib = Math.Max(0, b.trial.tiles.IndexOf(0));
                int pa = a.trial.tiles[ia], pb = b.trial.tiles[ib];
                Assert.True(Act(g, 0, IntentKind.TrialAct, ia));
                Assert.True(Act(g, 1, IntentKind.TrialAct, ib));
                int pains = pa + pb, ashes = 2 - pains;
                Assert.Equal(gold + pains * ArcanaGame.SacGold, g.Run.Party[3].Gold);
                Assert.Equal(deck + ashes, g.Run.Party[3].Deck.Count);
                Assert.Equal(ashes, g.Run.Party[3].Deck.Count(c => c.Def.Id == "parasite"));
                // une Cendre choisie laisse des miettes, une Cendre forcée n'en laisse pas
                bool forcedA = pa == 0, choseB = pb == 0 && b.trial.tiles.Contains(1);
                Assert.Equal(0, g.CrumbsOf(0));
                Assert.Equal(choseB ? ArcanaGame.CrumbAshChosen : 0, g.CrumbsOf(1));
                sawPain |= pains > 0; sawAsh |= ashes > 0; sawForced |= forcedA;
                FlowView third = g.ViewFor(3);
                Assert.Contains(third.notice.lines, s => s.StartsWith("Sur la table"));
            }
            Assert.True(sawPain && sawAsh && sawForced);
        }

        [Fact]
        public void Un_tiers_ne_sait_pas_lequel_des_envoyes_a_pose_la_cendre()
        {
            // même tirage, les rôles échangés : ce qu'un tiers lit est identique
            string Seen(bool firstBad)
            {
                for (ulong seed = 1; seed <= 200; seed++)
                {
                    ArcanaGame g = NewGame(seed);
                    (FlowView a, FlowView b) = Envoys(g, "etabli");
                    if (!(a.trial.tiles.Contains(0) && a.trial.tiles.Contains(1) && b.trial.tiles.Contains(0) && b.trial.tiles.Contains(1))) continue;
                    Assert.True(Act(g, 0, IntentKind.TrialAct, a.trial.tiles.IndexOf(firstBad ? 0 : 1)));
                    Assert.True(Act(g, 1, IntentKind.TrialAct, b.trial.tiles.IndexOf(firstBad ? 1 : 0)));
                    FlowView v = g.ViewFor(3);
                    return string.Join("|", v.notice.lines) + "|" + v.deck.Count(c => c.id == "stigmate");
                }
                return null;
            }
            string x = Seen(true);
            Assert.NotNull(x);
            Assert.Equal(x, Seen(false));
            Assert.Contains("un Pain et une Cendre", x);
        }

        [Fact]
        public void La_consigne_donne_une_carte_d_une_autre_classe()
        {
            for (ulong seed = 1; seed <= 60; seed++)
            {
                ArcanaGame g = NewGame(seed);
                (FlowView a, FlowView b) = Envoys(g, "consigne");
                if (!a.trial.tiles.Contains(1) || !b.trial.tiles.Contains(1)) continue;
                int deck = g.Run.Party[2].Deck.Count;
                Act(g, 0, IntentKind.TrialAct, a.trial.tiles.IndexOf(1));
                Act(g, 1, IntentKind.TrialAct, b.trial.tiles.IndexOf(1));
                HeroLoadout l = g.Run.Party[2];
                Assert.Equal(deck + 2, l.Deck.Count);
                Assert.All(l.Deck.Skip(deck), c => { Assert.NotEqual(l.ClassId, c.Def.ClassId); Assert.False(c.Def.Louche); });
                return;
            }
            Assert.Fail("aucun tirage à deux Pains");
        }

        [Fact]
        public void La_question_de_la_taupe_recompense_ceux_qui_ont_regarde()
        {
            // on joue jusqu'au premier souvenir, pour qu'il y ait des dégâts à compter
            ArcanaGame g = NewGame(11);
            var rng = new Rng(3);
            int steps = 0;
            while (g.Phase != FlowPhase.Reward && g.Phase != FlowPhase.Over && steps++ < 100000)
                for (int seat = 0; seat < 4; seat++)
                {
                    if (g.Phase == FlowPhase.Reward || g.Phase == FlowPhase.Over) break;
                    if (g.BotStep(seat, rng)) continue;
                    FlowIntent it = FlowBot.Act(g.ViewFor(seat), rng);
                    if (it != null && !g.Apply(it) && g.Phase == FlowPhase.Combat) g.Apply(FlowIntent.Of(seat, IntentKind.EndTurn));
                }
            if (g.Phase != FlowPhase.Reward) return;
            g.ForceTrial("question", false);
            FlowView v = g.ViewFor(0);
            if (v.trial.id != "question") return; // égalité parfaite : la Taupe se rabat sur le Tronc
            for (int i = 0; i < 4; i++) Assert.True(Act(g, i, IntentKind.TrialAct, i % 2));
            v = g.ViewFor(0);
            int winners = v.seats.Count(s => s.bons == 1);
            Assert.True(winners == 0 || winners == 2);
            Assert.Contains(v.notice.lines, s => s.Contains("La Taupe répond"));
        }
        [Fact]
        public void Un_seul_tribunal_par_partie_au_milieu_du_chemin_et_une_veillee_a_chaque_halte()
        {
            int games = 0;
            for (int seed = 1; seed <= 8; seed++)
            {
                var g = new ArcanaGame(ArcanaContent.Build(), (ulong)seed, FlowOptions.Full());
                foreach (string c in Classes) g.AddPlayer(c, c);
                g.Start();
                var rng = new Rng((ulong)(seed * 17));
                int tribunals = 0, vigils = 0, tribunalChapter = -1;
                FlowPhase last = g.Phase;
                for (int step = 0; step < 80000 && g.Phase != FlowPhase.Over; step++)
                {
                    bool any = false;
                    for (int p = 0; p < 4; p++) { var it = FlowBot.Act(g.ViewFor(p), rng); if (it != null && g.Apply(it)) any = true; }
                    if (!any) g.AutoBoss();
                    g.Drain();
                    if (g.Phase != last)
                    {
                        if (g.Phase == FlowPhase.Tribunal) { tribunals++; tribunalChapter = g.ChapterOrder; }
                        if (g.Phase == FlowPhase.Vigil) vigils++;
                        last = g.Phase;
                    }
                }
                Assert.True(tribunals <= 1, "plus d'un tribunal dans la partie " + seed);
                if (tribunals == 1)
                {
                    games++;
                    Assert.Equal(2, tribunalChapter);   // après le troisième chapitre sur six
                    Assert.True(vigils >= 3, "les Veillées continuent aux haltes sans tribunal");
                }
            }
            Assert.True(games > 0, "aucune partie n'a atteint la moitié du chemin");
        }
        [Fact]
        public void Une_epingle_se_pose_a_la_vue_de_tous()
        {
            ArcanaGame g = NewGame();
            Assert.False(Act(g, 0, IntentKind.Pin, 0));   // pas soi-même
            Assert.True(Act(g, 0, IntentKind.Pin, 1));
            Assert.False(Act(g, 0, IntentKind.Pin, 1));   // déjà posée
            Assert.True(Act(g, 3, IntentKind.Pin, 1));
            FlowView v = g.ViewFor(2);
            Assert.Equal(1, v.seats[0].pin);
            Assert.Equal(2, v.seats[1].pinnedBy);
            Assert.Equal(2, v.board[1].pinnedBy);
            Assert.Contains(g.Drain(), e => e.kind == "soupcon" && e.vis == 0);
            Assert.True(Act(g, 0, IntentKind.Pin, -1));
            Assert.Equal(1, g.ViewFor(2).seats[1].pinnedBy);
        }

        [Fact]
        public void Apres_chaque_combat_une_piste_vraie_va_a_un_seul_joueur_et_la_nuit_en_donne_une_de_plus()
        {
            int pistes = 0, nights = 0;
            for (int seed = 1; seed <= 6; seed++)
            {
                var g = new ArcanaGame(ArcanaContent.Build(), (ulong)seed, FlowOptions.Full());
                foreach (string c in Classes) g.AddPlayer(c, c);
                g.Start();
                var rng = new Rng((ulong)(seed * 13));
                bool nightDone = false;
                for (int step = 0; step < 80000 && g.Phase != FlowPhase.Over; step++)
                {
                    if (g.Phase == FlowPhase.Vigil && !nightDone && g.ViewFor(0).reports.Count > 0)
                    {
                        // une nuit jouée à la main : le possédé retouche un loyal, qui demande une piste ; un autre loyal aussi
                        nightDone = true; nights++;
                        int poss = g.Run.Possessed, x = (poss + 1) % 4, y = (poss + 2) % 4;
                        int fight = g.ViewFor(x).reports.Last().number, before = g.ViewFor(x).fiches.Count;
                        Assert.True(Act(g, poss, IntentKind.VigilTrick, ArcanaGame.TrickRetouch, x));
                        Assert.True(Act(g, x, IntentKind.VigilAsk, ArcanaGame.KindPesee, fight));
                        Assert.False(Act(g, x, IntentKind.VigilAsk, ArcanaGame.KindPesee, fight)); // une seule piste gratuite par nuit
                        Assert.True(Act(g, y, IntentKind.VigilAsk, ArcanaGame.KindPesee, fight));
                        Sleep(g);
                        FlowView vx = g.ViewFor(x), vy = g.ViewFor(y);
                        FicheV fx = vx.fiches.Skip(before).FirstOrDefault(f => f.kind == ArcanaGame.KindPiste);
                        // la piste ne nomme personne : on la lit contre le procès-verbal, comme un joueur (FlowBot.Reads)
                        if (fx != null) Assert.Equal(vx.register.retouched, FlowBot.Reads(vx, fx).Contains(poss)); // retouchée, elle écarte le possédé, et l'encre est fraîche
                        foreach (FicheV f in vy.fiches.Where(f => f.kind == ArcanaGame.KindPiste && !f.slipped && f.from < 0)) Assert.DoesNotContain(poss, FlowBot.Reads(vy, f));
                        g.Drain();
                        continue;
                    }
                    bool any = false;
                    for (int p = 0; p < 4; p++)
                    {
                        FlowView bv = g.ViewFor(p); bv.plantsLeft = 0;   // le possédé garde sa fausse piste : elle a son essai (FaussePisteTests)
                        var it = FlowBot.Act(bv, rng); if (it != null && g.Apply(it)) any = true; if (g.Phase == FlowPhase.Vigil && !nightDone) break;
                    }
                    if (!any) g.AutoBoss();
                    foreach (var e in g.Drain())
                    {
                        if (e.kind != "piste" || e.key != "piste") continue;
                        pistes++;
                        Assert.Equal(0, e.vis);
                        var last = g.LastPiste();
                        Assert.NotNull(last);
                        Assert.NotEmpty(last.Value.cleared);
                        Assert.DoesNotContain(g.Run.Possessed, last.Value.cleared);            // une piste dit toujours vrai
                        FlowView hv = g.ViewFor(last.Value.holder);
                        FicheV mine = hv.fiches.Last(f => f.kind == ArcanaGame.KindPiste && !f.slipped && f.from < 0);
                        Assert.Empty(mine.cleared);                                            // la piste ne donne pas la réponse…
                        for (int sn = 0; sn < 4; sn++) Assert.DoesNotContain(hv.seats[sn].name, mine.text);
                        Assert.Equal(last.Value.cleared, FlowBot.Reads(hv, mine));             // … mais le procès-verbal permet toujours de la retrouver
                        Assert.Equal(hv.reports.Last().holder, last.Value.holder);             // la table sait à qui elle a été glissée
                        for (int p = 0; p < 4; p++)
                            if (p != last.Value.holder) Assert.DoesNotContain(g.ViewFor(p).fiches, f => f.kind == ArcanaGame.KindPiste && !f.slipped && f.from < 0 && f.answer == hv.reports.Last().number);
                        // le tableau ne coche plus rien pour une piste : c'est le porteur qui note, pour lui seul
                        int holderSeat = last.Value.holder, notedSeat = last.Value.cleared.First(x => x != last.Value.holder); // une piste apprend toujours quelque chose sur un autre
                        // (seul un Flair coche le tableau : on compte ceux que le porteur a déjà, le déroulé de la partie peut lui en avoir donné un)
                        Assert.Equal(hv.fiches.Count(f => f.kind == ArcanaGame.KindFlair && f.cleared.Contains(notedSeat)), hv.board[notedSeat].cleared);
                        bool[] before = Enumerable.Range(0, 4).Select(sx => g.ViewFor(sx).board[notedSeat].noted).ToArray();
                        Assert.True(Act(g, holderSeat, IntentKind.Note, notedSeat));
                        for (int sy = 0; sy < 4; sy++) Assert.Equal(sy == holderSeat ? !before[sy] : before[sy], g.ViewFor(sy).board[notedSeat].noted); // privé
                        Assert.False(Act(g, holderSeat, IntentKind.Note, holderSeat));         // on ne s'écarte pas soi-même
                    }
                }
            }
            Assert.True(pistes >= 12, "trop peu de pistes : " + pistes);
            Assert.True(nights >= 1);
        }
        [Fact]
        public void Un_evenement_peut_donner_une_piste_a_un_joueur_ou_en_lire_une_a_toute_la_table()
        {
            ArcanaGame g0 = NewGame();
            Assert.False(g0.GivePisteTo(0));        // aucun combat joué : rien à dire
            Assert.False(g0.ShowPublicPiste());
            int given = 0, shown = 0;
            for (int seed = 1; seed <= 3; seed++)
            {
                var g = new ArcanaGame(ArcanaContent.Build(), (ulong)seed, FlowOptions.Full());
                foreach (string c in Classes) g.AddPlayer(c, c);
                g.Start();
                var rng = new Rng((ulong)(seed * 29));
                for (int step = 0; step < 80000 && g.Phase != FlowPhase.Over && g.ViewFor(0).reports.Count < 2; step++)
                {
                    bool any = false;
                    for (int p = 0; p < 4; p++) { var it = FlowBot.Act(g.ViewFor(p), rng); if (it != null && g.Apply(it)) any = true; }
                    if (!any) g.AutoBoss();
                    g.Drain();
                }
                if (g.Phase == FlowPhase.Over || g.ViewFor(0).reports.Count < 2) continue;
                int poss = g.Run.Possessed, x = (poss + 1) % 4, before = g.ViewFor(x).fiches.Count;
                if (g.GivePisteTo(x, false))
                {
                    given++;
                    FicheV f = g.ViewFor(x).fiches.Last();
                    Assert.Equal(before + 1, g.ViewFor(x).fiches.Count);
                    Assert.Equal(ArcanaGame.KindPiste, f.kind);
                    Assert.False(f.nightly);                                               // sûre : jamais retouchée
                    Assert.DoesNotContain(g.Drain(), e => e.vis == 0 && e.kind == "piste"); // casiers : la table ne sait pas qui l'a reçue
                }
                int pubBefore = g.ViewFor(0).publicPistes.Count;   // un événement de la partie a pu en lire une avant (selon le tirage)
                if (g.ShowPublicPiste())
                {
                    shown++;
                    Assert.Contains(g.Drain(), e => e.vis == 0 && e.key == "piste_publique");
                    for (int p = 0; p < 4; p++)
                    {
                        FlowView v = g.ViewFor(p);
                        Assert.Equal(pubBefore + 1, v.publicPistes.Count);
                        Assert.Contains(v.reports, r => r.number == v.publicPistes.Last().answer); // elle se vérifie contre un procès-verbal affiché
                    }
                }
            }
            Assert.True(given > 0 && shown > 0);
        }
        [Fact]
        public void La_Taupe_remet_la_fausse_piste_du_possede_et_chacun_peut_montrer_une_fiche()
        {
            int planted = 0, shared = 0;
            for (int seed = 1; seed <= 4; seed++)
            {
                var g = new ArcanaGame(ArcanaContent.Build(), (ulong)seed, FlowOptions.Full());
                foreach (string c in Classes) g.AddPlayer(c, c);
                g.Start();
                var rng = new Rng((ulong)(seed * 41));
                int target = -1, poss = -1, fightsAtPlant = 0; bool didShare = false;
                for (int step = 0; step < 80000 && g.Phase != FlowPhase.Over; step++)
                {
                    int reports = g.ViewFor(0).reports.Count;
                    if (target < 0 && reports >= 1 && g.Run.Possessed >= 0 && g.ViewFor(g.Run.Possessed).plantsLeft >= 1)
                    {
                        poss = g.Run.Possessed; target = (poss + 1) % 4;
                        FlowView pv = g.ViewFor(poss);
                        g.Drain();
                        Assert.Equal(1, pv.plantsLeft);
                        Assert.Equal(0, g.ViewFor(target).plantsLeft);                     // un loyal ne voit rien de tout ça
                        Assert.False(Act(g, target, IntentKind.Plant, poss));
                        Assert.False(Act(g, poss, IntentKind.Plant, poss));
                        int before = pv.plantTarget;
                        if (before == target) Assert.True(Act(g, poss, IntentKind.Plant, (poss + 2) % 4));
                        Assert.True(Act(g, poss, IntentKind.Plant, target));               // il change d'avis tant qu'elle n'est pas partie
                        Assert.Equal(target, g.ViewFor(poss).plantTarget);
                        Assert.Equal(-1, g.ViewFor(target).plantTarget);
                        Assert.DoesNotContain(g.Drain(), e => e.vis == 0);                 // la table n'en sait rien
                        fightsAtPlant = reports;
                    }
                    if (!didShare && g.Run.Possessed >= 0)
                    {
                        int ps = g.Run.Possessed, giver = Enumerable.Range(0, 4).FirstOrDefault(i => i != ps && g.ViewFor(i).fiches.Count > 0 && g.ViewFor(i).seats[i].shares > 0, -1);
                        if (giver >= 0)
                        {
                            didShare = true;
                            int to = Enumerable.Range(0, 4).First(i => i != giver && i != ps);
                            FlowView gv = g.ViewFor(giver);
                            int before = g.ViewFor(to).fiches.Count;
                            // autant de fiches à montrer que le dit son compteur (une au départ, une de plus par piste de la Taupe) : on vide le compteur ailleurs, puis on regarde la dernière
                            int other = Enumerable.Range(0, 4).First(i => i != giver && i != to);
                            if (gv.seats[giver].shares > 1 && gv.fiches[0].from != other)
                            {
                                Assert.True(Act(g, giver, IntentKind.Share, 0, other));
                                Assert.False(Act(g, giver, IntentKind.Share, 0, other));   // pas deux fois la même fiche au même joueur
                                Assert.Contains(other, g.ViewFor(giver).fiches[0].shownTo);
                            }
                            g.Drain();
                            Assert.True(Act(g, giver, IntentKind.Share, 0, to));
                            Assert.False(Act(g, giver, IntentKind.Share, 0, to));          // déjà montrée à ce joueur (ou compteur vide)
                            FicheV copy = g.ViewFor(to).fiches.Last();
                            Assert.Equal(before + 1, g.ViewFor(to).fiches.Count);
                            Assert.Equal(gv.fiches[0].text, copy.text);
                            Assert.Equal(gv.fiches[0].from >= 0 ? gv.fiches[0].from : giver, copy.from);
                            List<FlowEvent> said = g.Drain();
                            // l'écran prévient celui qui la reçoit (billet) ; les autres n'en savent rien (Loïc, 11 déc.)
                            Assert.DoesNotContain(said, e => e.kind == "partage" && e.vis == 0);
                            Assert.Contains(said, e => e.kind == "partage" && e.actor == giver && e.target == to && ArcanaGame.Visible(e, to) && !e.text.Contains(copy.text));
                            Assert.Contains(said, e => e.kind == "partage" && e.actor == giver && e.target == to && ArcanaGame.Visible(e, giver));
                            for (int o = 0; o < 4; o++)
                                if (o != giver && o != to) Assert.DoesNotContain(said, e => (e.kind == "partage" || e.kind == "fiche") && ArcanaGame.Visible(e, o));
                            FlowEvent got = Assert.Single(said, e => e.kind == "fiche");
                            Assert.True(got.vis == 1 && got.forPlayer == to && got.target == to);
                            Assert.Equal("montree", got.vfx);
                            Assert.Equal(copy.title, got.card);
                            Assert.Contains(copy.text, got.text);
                            Assert.True(ArcanaGame.Visible(got, to) && !ArcanaGame.Visible(got, giver));
                            Assert.Equal(0, g.ViewFor(0).seats[giver].shares);
                            shared++;
                        }
                    }
                    bool any = false;
                    for (int p = 0; p < 4; p++) { var it = FlowBot.Act(g.ViewFor(p), rng); if (it != null && g.Apply(it)) any = true; }
                    if (!any) g.AutoBoss();
                    g.Drain();
                    if (target >= 0 && g.Run.Possessed == poss && g.ViewFor(0).reports.Count > fightsAtPlant)
                    {
                        // après le combat, la Taupe la remet au joueur choisi, comme une vraie : rien ne la distingue, et elle écarte le possédé à tort
                        FlowView tv = g.ViewFor(target);
                        FightReportV rep = tv.reports.First(r => r.number == fightsAtPlant + 1);
                        Assert.Equal(target, rep.holder);
                        FicheV got = Assert.Single(tv.fiches, f => f.kind == ArcanaGame.KindPiste && f.answer == rep.number && !f.slipped && f.from < 0);
                        Assert.Contains(poss, FlowBot.Reads(tv, got));
                        Assert.False(got.nightly);
                        Assert.Equal("", got.trap);
                        planted++;
                        break;
                    }
                }
            }
            Assert.True(planted > 0, "aucune fausse piste remise");
            Assert.True(shared > 0, "aucun partage essayé");
        }
    }
}
