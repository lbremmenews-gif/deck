using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.FlowTests
{
    /// Le deck qui se construit vite, dans le déroulé d'une partie : le Bagage au départ, l'écran des souvenirs,
    /// les événements « l'enquête ou la puissance » (Les Archives, Les Deux Casiers, Le Trou de Serrure) et L'Enlèvement.
    public class DeckFlowTests
    {
        private static readonly string[] Classes = { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent };
        private const int P = 2; // le possédé des tests

        private static ArcanaGame NewGame(ulong seed, bool autoBags = true, bool abduct = false, FlowOptions opt = null)
        {
            var g = new ArcanaGame(ArcanaContent.Build(), seed, opt ?? FlowOptions.Short()) { ForcedPossessed = P };
            for (int i = 0; i < 4; i++) g.AddPlayer(Classes[i], "J" + (i + 1));
            g.Run.AbductionDue = abduct;
            g.Start();
            if (autoBags) g.AutoBags();
            return g;
        }

        private static bool Act(ArcanaGame g, int seat, IntentKind k, int a = -1, int b = -1) => g.Apply(FlowIntent.Of(seat, k, a, b));

        /// Les robots jouent jusqu'à ce que « until » soit vrai (ou que la partie finisse). Rend vrai si la condition est atteinte.
        private static bool PlayUntil(ArcanaGame g, ulong seed, Func<ArcanaGame, bool> until, int maxSteps = 400000)
        {
            var rng = new Rng(seed * 7919 + 1);
            int steps = 0;
            while (g.Phase != FlowPhase.Over && !until(g) && steps < maxSteps)
            {
                bool moved = false;
                for (int seat = 0; seat < 4 && g.Phase != FlowPhase.Over && !until(g); seat++)
                {
                    steps++;
                    bool ok = g.BotStep(seat, rng);
                    if (!ok)
                    {
                        FlowIntent it = FlowBot.Act(g.ViewFor(seat), rng);
                        if (it != null)
                        {
                            ok = g.Apply(it);
                            if (!ok && g.Phase == FlowPhase.Combat) ok = g.Apply(FlowIntent.Of(seat, it.Kind == IntentKind.BossPlay ? IntentKind.BossCommit : IntentKind.EndTurn));
                            if (!ok && g.Phase == FlowPhase.Hotel) ok = g.Apply(FlowIntent.Of(seat, IntentKind.HotelReady));
                        }
                    }
                    moved |= ok;
                }
                Assert.True(moved || g.Phase == FlowPhase.Over || until(g), "Partie bloquée en phase " + g.Phase);
            }
            return until(g);
        }

        /// Une partie où un combat au moins a été gagné et où la table est revenue sur la carte : la Taupe a de quoi parler.
        private static ArcanaGame AfterFirstFight()
        {
            for (ulong seed = 1; seed <= 20; seed++)
            {
                ArcanaGame g = NewGame(seed);
                if (PlayUntil(g, seed, x => x.Phase == FlowPhase.Map && x.ViewFor(0).reports.Count > 0)) { g.Drain(); return g; }
            }
            throw new Exception("Aucune partie n'a gagné son premier combat.");
        }

        // ---------------------------------------------------------------- Le Bagage

        [Fact]
        public void Le_bagage_ouvre_la_partie_et_chacun_choisit_le_sien()
        {
            ArcanaGame g = NewGame(3, autoBags: false);
            Assert.Equal(FlowPhase.Bag, g.Phase);
            for (int i = 0; i < 4; i++)
            {
                FlowView v = g.ViewFor(i);
                Assert.Equal(3, v.bag.offers.Count);
                Assert.Equal(-1, v.bag.mine);
                Assert.All(v.bag.offers, o => { Assert.NotEqual("", o.name); Assert.NotEqual("", o.text); });
                Assert.All(v.seats, s => { Assert.Equal("", s.bag); Assert.False(s.ready); });
                // deux des trois bagages lancent un style de la classe du joueur, avec ses cartes à montrer
                Assert.Equal(2, v.bag.offers.Count(o => o.kind == "style"));
                Assert.All(v.bag.offers.Where(o => o.kind == "style"), o => { Assert.NotEmpty(o.cards); Assert.NotEqual("", o.style); Assert.All(o.cards, c => Assert.Equal(Classes[i], c.classId)); });
            }
            // tant que le Bagage n'est pas choisi, on ne part pas sur le chemin
            Assert.False(Act(g, 0, IntentKind.VotePath, 0));
            Assert.False(Act(g, 0, IntentKind.Bag, 7));
            Assert.False(Act(g, 0, IntentKind.Bag, -1));

            BagOfferV pick = g.ViewFor(0).bag.offers.First(o => o.kind == "style");
            int before = g.ViewFor(0).deck.Count;
            Assert.True(Act(g, 0, IntentKind.Bag, pick.index));
            Assert.False(Act(g, 0, IntentKind.Bag, pick.index), "On ne prend qu'un bagage.");
            FlowView mine = g.ViewFor(0);
            Assert.Equal(pick.index, mine.bag.mine);
            Assert.Equal(before + pick.cards.Count, mine.deck.Count);   // un bagage de style : ses cartes s'ajoutent, rien ne sort (décision du 11 décembre)
            Assert.True(pick.cards.Count >= 2 && pick.remove == 0);
            foreach (CardV c in pick.cards) Assert.Contains(mine.deck, d => d.id == c.id);
            Assert.All(mine.deck.Where(d => pick.cards.Any(c => c.id == d.id)), d => Assert.Equal(pick.style, d.style));
            // les autres n'en voient rien tant que tous n'ont pas pris le leur : le dernier est souvent le possédé, qui lisait son rôle (26 décembre)
            Assert.True(mine.seats[0].ready);
            FlowView other = g.ViewFor(1);
            Assert.Equal("", other.seats[0].bag);
            Assert.False(other.seats[0].ready);
            Assert.DoesNotContain(g.Drain(), e => e.key == "bagage_pris");
            Assert.Equal(FlowPhase.Bag, g.Phase);

            for (int i = 1; i < 4; i++) Assert.True(Act(g, i, IntentKind.Bag, 0));
            // puis tout devient public
            Assert.Equal(pick.name, g.ViewFor(1).seats[0].bag);
            Assert.Equal(new[] { 0, 1, 2, 3 }, g.Drain().Where(e => e.vis == 0 && e.key == "bagage_pris").Select((e, i) => e.text.Contains(g.ViewFor(0).seats[i].bag) ? i : -1));
            Assert.Equal(FlowPhase.Map, g.Phase);
            Assert.NotEmpty(g.ViewFor(0).map.options);
            Assert.All(g.ViewFor(2).seats, s => Assert.NotEqual("", s.bag));
        }

        [Fact]
        public void Les_robots_choisissent_leur_bagage_seuls_et_l_option_d_office_saute_l_ecran()
        {
            ArcanaGame g = NewGame(5, autoBags: false);
            var rng = new Rng(11);
            for (int round = 0; round < 3 && g.Phase == FlowPhase.Bag; round++)
                for (int seat = 0; seat < 4; seat++)
                {
                    FlowIntent it = FlowBot.Act(g.ViewFor(seat), rng);
                    if (it != null) Assert.True(g.Apply(it));
                }
            Assert.Equal(FlowPhase.Map, g.Phase);

            FlowOptions opt = FlowOptions.Short();
            opt.AutoBags = true;
            ArcanaGame auto = NewGame(5, autoBags: false, opt: opt);
            Assert.Equal(FlowPhase.Map, auto.Phase);
            Assert.All(auto.ViewFor(0).seats, s => Assert.NotEqual("", s.bag));

            FlowOptions none = FlowOptions.Short();
            none.Bags = false;
            ArcanaGame plain = NewGame(5, autoBags: false, opt: none);
            Assert.Equal(FlowPhase.Map, plain.Phase);
            Assert.All(plain.ViewFor(0).seats, s => Assert.Equal("", s.bag));
        }

        // ---------------------------------------------------------------- Une carte gagnée s'ajoute

        [Fact]
        public void Une_carte_gagnee_s_ajoute_toujours_au_deck()
        {
            ArcanaGame g = null;
            for (ulong seed = 1; seed <= 20 && g == null; seed++)
            {
                // partie complète : après un combat ordinaire, trois souvenirs seuls (des paquets d'une carte)
                ArcanaGame x = NewGame(seed, opt: FlowOptions.Full());
                if (PlayUntil(x, seed, y => y.Phase == FlowPhase.Reward) && Enumerable.Range(0, 4).All(i => x.ViewFor(i).reward.offers.Count > 0)) g = x;
            }
            Assert.NotNull(g);
            Assert.Equal(1, g.ViewFor(0).reward.packSize);
            Assert.Equal(g.ViewFor(0).reward.offers.Count, g.ViewFor(0).reward.packs.Count);

            // DÉCISION de Loïc, 22 décembre : une carte gagnée ne prend plus la place d'une carte de base, même si l'écran d'un vieux jeu le demande
            FlowView v0 = g.ViewFor(0), v1 = g.ViewFor(1), v3 = g.ViewFor(3);
            Assert.False(Act(g, 0, IntentKind.TakeReward, 0, -2));
            Assert.False(Act(g, 0, IntentKind.TakeReward, 0, v0.deck.FindIndex(c => c.rarity == "depart")));
            foreach (int seat in new[] { 0, 1, 3 })
            {
                FlowView before = g.ViewFor(seat);
                Assert.True(Act(g, seat, IntentKind.TakeReward, 0));
                FlowView after = g.ViewFor(seat);
                Assert.Equal(before.deck.Count + 1, after.deck.Count);
                Assert.Contains(after.deck, c => c.id == before.reward.offers[0].id);
                Assert.Equal(before.deck.Count(c => c.rarity == "depart"), after.deck.Count(c => c.rarity == "depart"));
                Assert.Empty(after.reward.gone);
            }

            // le premier souvenir proposé suit le style du joueur quand il en a un
            Assert.Contains(Enumerable.Range(0, 4), i => v0.reward.offers.Concat(v1.reward.offers).Concat(v3.reward.offers).Any(c => c.myStyle));
        }

        // ---------------------------------------------------------------- L'enquête ou la puissance

        [Fact]
        public void Les_archives_lues_donnent_une_piste_a_toute_la_table()
        {
            ArcanaGame g = AfterFirstFight();
            g.ForceEvent("archives");
            Assert.Equal(FlowPhase.Event, g.Phase);
            Assert.Equal("archives", g.ViewFor(0).evt.id);
            Assert.False(g.ViewFor(0).evt.personal);
            for (int i = 0; i < 4; i++) Assert.True(Act(g, i, IntentKind.VoteEvent, 0));
            Assert.NotEqual(FlowPhase.Event, g.Phase);
            for (int i = 0; i < 4; i++)
            {
                FlowView v = g.ViewFor(i);
                Assert.Single(v.publicPistes);
                Assert.Contains(v.reports, r => r.number == v.publicPistes[0].answer);
                Assert.Contains(v.notice.lines, l => l.StartsWith("La Taupe lit à voix haute"));
            }
            Assert.Contains(g.Drain(), e => e.vis == 0 && e.key == "piste_publique");
        }

        [Fact]
        public void Les_archives_videes_donnent_un_souvenir_a_chacun_et_aucune_piste()
        {
            ArcanaGame g = AfterFirstFight();
            g.ForceEvent("archives");
            for (int i = 0; i < 4; i++) Assert.True(Act(g, i, IntentKind.VoteEvent, 1));
            Assert.Equal(FlowPhase.Reward, g.Phase);
            for (int i = 0; i < 4; i++)
            {
                FlowView v = g.ViewFor(i);
                Assert.NotEmpty(v.reward.offers);
                Assert.False(v.reward.hidden);
                Assert.False(v.reward.fight);   // un cadeau, pas une victoire : l'écran ne remontre pas la feuille du combat d'avant
                Assert.Empty(v.publicPistes);
            }
        }

        [Fact]
        public void Les_deux_casiers_chacun_pour_soi_et_la_table_ne_lit_que_le_compte()
        {
            ArcanaGame g = AfterFirstFight();
            int[] fiches = Enumerable.Range(0, 4).Select(i => g.ViewFor(i).fiches.Count).ToArray();
            g.ForceEvent("casiers");
            EventV e = g.ViewFor(0).evt;
            Assert.True(e.personal);
            Assert.Equal(2, e.options.Count);
            // 0 et 1 prennent l'enveloppe (une piste), 2 et 3 la malle (un souvenir de boss)
            Assert.True(Act(g, 0, IntentKind.VoteEvent, 0));
            Assert.Empty(g.ViewFor(1).evt.ballots);   // personne ne voit le choix d'un autre
            Assert.True(Act(g, 1, IntentKind.VoteEvent, 0));
            Assert.True(Act(g, 2, IntentKind.VoteEvent, 1));
            Assert.True(Act(g, 3, IntentKind.VoteEvent, 1));

            Assert.Equal(FlowPhase.Reward, g.Phase);
            List<FlowEvent> log = g.Drain();
            for (int i = 0; i < 4; i++)
            {
                FlowView v = g.ViewFor(i);
                Assert.True(v.reward.hidden);
                Assert.All(v.seats, s => Assert.False(s.ready));   // on ne voit pas qui est en train de choisir
                Assert.Contains(v.notice.lines, l => l.Contains("« L'enveloppe » : 2.") && l.Contains("« La malle » : 2."));
                Assert.DoesNotContain(v.notice.lines, l => l.Contains("J1") || l.Contains("J2") || l.Contains("J3") || l.Contains("J4"));
                Assert.Equal(fiches[i] + (i < 2 ? 1 : 0), v.fiches.Count);
                Assert.Equal(i >= 2, v.reward.offers.Count > 0);
                Assert.Equal(i < 2, v.reward.done);
            }
            // rien de public ne dit qui a reçu une piste ; la ligne privée va au seul intéressé
            Assert.DoesNotContain(log, x => x.vis == 0 && x.kind == "piste");
            Assert.Equal(2, log.Count(x => x.vis == 1 && x.key == "piste_evenement"));
            Assert.All(log.Where(x => x.key == "piste_evenement"), x => Assert.True(x.forPlayer < 2));
            Assert.DoesNotContain(log, x => x.kind == "voix_off" && x.key == "vote_egalite");

            Assert.False(Act(g, 0, IntentKind.TakeReward, 0));
            Assert.True(Act(g, 2, IntentKind.TakeReward, 0));
            Assert.Equal(FlowPhase.Reward, g.Phase);
            Assert.True(Act(g, 3, IntentKind.SkipReward));
            Assert.Equal(FlowPhase.Map, g.Phase);
        }

        [Fact]
        public void Le_trou_de_serrure_une_piste_pour_le_designe_et_un_deck_affine_pour_les_autres()
        {
            ArcanaGame g = AfterFirstFight();
            int[] fiches = Enumerable.Range(0, 4).Select(i => g.ViewFor(i).fiches.Count).ToArray();
            int[] decks = Enumerable.Range(0, 4).Select(i => g.ViewFor(i).deck.Count).ToArray();
            int[] ups = Enumerable.Range(0, 4).Select(i => g.ViewFor(i).deck.Count(c => c.up)).ToArray();
            g.ForceEvent("serrure");
            for (int i = 0; i < 4; i++) Assert.True(Act(g, i, IntentKind.VoteEvent, 1));
            Assert.Equal(FlowPhase.Map, g.Phase);
            for (int i = 0; i < 4; i++)
            {
                FlowView v = g.ViewFor(i);
                Assert.Equal(fiches[i] + (i == 1 ? 1 : 0), v.fiches.Count);
                if (i == 1) { Assert.Equal(decks[i], v.deck.Count); continue; }
                Assert.True(v.deck.Count == decks[i] - 1 || v.deck.All(c => c.rarity != "depart" || v.deck.Count(o => o.id == c.id) < 2));
                Assert.True(v.deck.Count(c => c.up) >= ups[i]);
            }
            // ici la table sait qui a écouté : c'est elle qui l'a désigné
            Assert.Contains(g.Drain(), x => x.vis == 0 && x.kind == "piste" && x.text.Contains("J2"));
        }

        [Fact]
        public void Les_evenements_a_pistes_attendent_le_premier_combat()
        {
            // au tout premier mystère d'une partie, avant tout combat, la Taupe n'a rien à dire : ces trois événements ne sortent pas
            var payers = new HashSet<string> { "archives", "casiers", "serrure" };
            for (ulong seed = 1; seed <= 30; seed++)
            {
                ArcanaGame g = NewGame(seed);
                bool sawEarly = false;
                PlayUntil(g, seed, x =>
                {
                    if (x.Phase == FlowPhase.Event && x.ViewFor(0).reports.Count == 0 && payers.Contains(x.ViewFor(0).evt.id)) sawEarly = true;
                    return x.ViewFor(0).reports.Count > 0 || sawEarly;
                });
                Assert.False(sawEarly, "Un événement à pistes est sorti avant le premier combat (graine " + seed + ").");
            }
        }

        // ---------------------------------------------------------------- Le Jugement : le film de la Délivrance

        [Fact]
        public void Le_Jugement_du_possede_lance_le_film_de_la_Delivrance_et_pas_celui_d_un_innocent()
        {
            ArcanaGame g = AfterFirstFight();
            int p = g.Run.Possessed;
            g.Drain();
            g.ForceEvent(ArcanaGame.JudgementId);
            for (int i = 0; i < 4; i++) Assert.True(Act(g, i, IntentKind.VoteEvent, i == p ? (p + 1) % 4 : p));
            FlowEvent fx = Assert.Single(g.Drain(), x => x.kind == ArcanaGame.DeliveranceFilm);
            Assert.Equal(p, fx.target);
            Assert.Equal(0, fx.vis);

            ArcanaGame h = AfterFirstFight();
            int q = h.Run.Possessed, innocent = (q + 1) % 4;
            h.Drain();
            h.ForceEvent(ArcanaGame.JudgementId);
            for (int i = 0; i < 4; i++) Assert.True(Act(h, i, IntentKind.VoteEvent, i == innocent ? q : innocent));
            Assert.DoesNotContain(h.Drain(), x => x.kind == ArcanaGame.DeliveranceFilm);
        }

        [Fact]
        public void Le_compte_rendu_du_Jugement_se_montre_en_images_avec_peu_de_mots()
        {
            // Loïc, 12 déc. : « ce genre d'écran avec que du texte est illisible ». Le compte rendu porte les voix, le jugé, son tampon,
            // une phrase courte et les reliques en petites cartes ; les lignes complètes restent pour le Lecteur et le Conseil.
            ArcanaGame g = AfterFirstFight();
            int p = g.Run.Possessed;
            g.Drain();
            g.ForceEvent(ArcanaGame.JudgementId);
            for (int i = 0; i < 4; i++) Assert.True(Act(g, i, IntentKind.VoteEvent, i == p ? (p + 1) % 4 : p));
            for (int seat = 0; seat < 4; seat++)
            {
                NoticeV n = g.ViewFor(seat).notice;
                Assert.True(n.HasCard);
                Assert.Equal(4, n.votes.Count);
                Assert.Empty(n.choices);
                for (int i = 0; i < 4; i++) Assert.Equal(i == p ? (p + 1) % 4 : p, n.votes[i]);
                Assert.Equal(p, n.focus);
                Assert.Equal("DÉLIVRÉ", n.stamp);
                Assert.Equal("C'était la bonne âme.", n.verdict);
                Assert.Equal(3, n.gifts.Count);
                Assert.DoesNotContain(n.gifts, x => x.player == p);
                Assert.All(n.gifts, x => Assert.True((x.kind == "relique" || x.kind == "or") && x.name.Length > 0));
                Assert.Contains(n.rest, x => x.Contains("Personne ne sait qui"));
                Assert.All(n.rest, x => Assert.True(x.Length <= 90, "trop long pour l'écran : " + x));
                Assert.Contains(n.lines, x => x.Contains("Personne ne sait qui"));
            }

            ArcanaGame h = AfterFirstFight();
            int q = h.Run.Possessed, innocent = (q + 1) % 4;
            h.Drain();
            h.ForceEvent(ArcanaGame.JudgementId);
            for (int i = 0; i < 4; i++) Assert.True(Act(h, i, IntentKind.VoteEvent, i == innocent ? q : innocent));
            NoticeV m = h.ViewFor(0).notice;
            Assert.Equal(innocent, m.focus);
            Assert.Equal("INNOCENT", m.stamp);
            GiftV gift = Assert.Single(m.gifts);
            Assert.Equal(innocent, gift.player); Assert.Equal("carte", gift.kind); Assert.Equal("opprobre", gift.id);
            Assert.Contains(m.rest, x => x.Contains("Dîme"));
        }

        [Fact]
        public void Un_evenement_vote_a_patte_levee_montre_les_voix_et_l_option_qui_l_emporte()
        {
            ArcanaGame g = AfterFirstFight();
            g.Drain();
            g.ForceEvent(ArcanaGame.AbductionId);
            for (int i = 0; i < 4; i++) Assert.True(Act(g, i, IntentKind.VoteEvent, 3));
            NoticeV n = g.ViewFor(1).notice;
            Assert.Equal(new List<int> { 3, 3, 3, 3 }, n.votes);
            Assert.Equal(3, n.focus);
            Assert.NotEmpty(n.rest);
        }

        // ---------------------------------------------------------------- L'Enlèvement

        [Fact]
        public void L_enleve_revient_avec_un_membre_robot_que_tout_le_monde_voit()
        {
            ArcanaGame g = AfterFirstFight();
            int before = g.ViewFor(3).deck.Count;
            g.ForceEvent(ArcanaGame.AbductionId);
            Assert.Equal(2, g.ViewFor(0).evt.mode);   // on désigne un joueur
            for (int i = 0; i < 4; i++) Assert.True(Act(g, i, IntentKind.VoteEvent, 3));
            Assert.Equal(FlowPhase.Map, g.Phase);
            List<FlowEvent> log = g.Drain();
            FlowEvent fx = Assert.Single(log, x => x.kind == "enlevement");
            Assert.Equal(3, fx.target);
            Assert.InRange(fx.amount, 0, 3);
            Assert.Equal(3, fx.card.Split(',').Length);
            Assert.StartsWith("rayon_laser", fx.card);
            for (int i = 0; i < 4; i++)
            {
                FlowView v = g.ViewFor(i);
                Assert.Equal(fx.amount, v.seats[3].robotLimb);
                Assert.All(v.seats.Where(s => s.player != 3), s => Assert.Equal(-1, s.robotLimb));
            }
            FlowView mine = g.ViewFor(3);
            Assert.Equal(before + 4, mine.deck.Count);
            Assert.Equal(3, mine.deck.Count(c => c.ovni));
            Assert.All(mine.deck.Where(c => c.ovni), c => { Assert.Equal("ovni", c.classId); Assert.Equal("", c.style); });
            Assert.Contains(mine.deck, c => c.id == "rayon_laser");
            Assert.Contains(mine.deck, c => c.id == "parasite");

            // au combat suivant, le membre robot est sur sa carte de héros, pour toute la table
            Assert.True(PlayUntil(g, 77, x => x.Phase == FlowPhase.Combat));
            HeroV h = g.ViewFor(0).combat.heroes.First(x => x.player == 3);
            Assert.Equal(fx.amount, h.robotLimb);
            Assert.All(g.ViewFor(0).combat.heroes.Where(x => x.player != 3), x => Assert.Equal(-1, x.robotLimb));
        }

        [Fact]
        public void L_ovni_passe_une_seule_fois_quand_il_est_du_et_jamais_sinon()
        {
            int due = 0, hit = 0;
            for (ulong seed = 1; seed <= 12; seed++)
            {
                // dû : il prend la place d'un mystère du premier chapitre, ou passe juste avant son gardien
                ArcanaGame g = NewGame(seed, abduct: true);
                int seen = 0; bool inEvent = false; bool boss = false;
                PlayUntil(g, seed, x =>
                {
                    bool now = x.Phase == FlowPhase.Event && x.ViewFor(0).evt.id == ArcanaGame.AbductionId;
                    if (now && !inEvent) seen++;
                    inEvent = now;
                    if (x.Phase == FlowPhase.Combat && x.Combat != null && x.Combat.Encounter != null && x.ViewFor(0).map.nodes.Any(n => n.state == 2 && n.kind == (int)Deck.Rules.Flow.NodeKind.Boss)) boss = true;
                    return false;
                });
                Assert.True(seen <= 1, "L'Enlèvement est sorti " + seen + " fois (graine " + seed + ").");
                if (boss || seen > 0) { due++; hit += seen; }
                if (boss) Assert.Equal(1, seen);

                // pas dû : jamais, même au tirage ordinaire
                ArcanaGame calm = NewGame(seed, abduct: false);
                PlayUntil(calm, seed, x => { Assert.False(x.Phase == FlowPhase.Event && x.ViewFor(0).evt.id == ArcanaGame.AbductionId); return false; });
                Assert.All(calm.ViewFor(0).seats, s => Assert.Equal(-1, s.robotLimb));
            }
            Assert.True(due > 0 && hit == due, "L'ovni devait passer dans " + due + " parties, il est passé dans " + hit + ".");
        }

        [Fact]
        public void Sans_enlevement_les_epreuves_sortent_toujours()
        {
            // L'Enlèvement est un événement unique qui ne sort presque jamais : il ne doit pas bloquer les épreuves, qui attendent
            // que les événements uniques (Le Fez) soient passés.
            int trials = 0;
            for (ulong seed = 1; seed <= 20 && trials == 0; seed++)
            {
                ArcanaGame g = NewGame(seed, abduct: false, opt: FlowOptions.Full());
                PlayUntil(g, seed, x => { if (x.Phase == FlowPhase.Trial) trials++; return trials > 0; });
            }
            Assert.True(trials > 0, "Aucune épreuve en 20 parties.");
        }
    }
}
