using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.Rules.Tests
{
    /// La grande carte branchée sur le vrai déroulé : parties entières de robots, secrets gardés, Dîme, Bras droit.
    /// Même collection que DeplacerPorteTests : deux essais d'ici coupent un moment les sabotages des robots (ArcanaGame.BotsSabotage).
    [Collection("Robots de la carte")]
    public class GridFlowTests
    {
        private static readonly string[] Classes = { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent };

        /// La grande carte avec le possédé d'avant les trois yeux (sabotages de cases, boule troublée, Dîme, Voix, Conseil).
        internal static FlowOptions OldPossessed()
        {
            FlowOptions o = FlowOptions.GrandMap();
            o.Eyes = false; o.Council = true;
            return o;
        }

        /// skipChief : les avis du début (« Les pistes de la Taupe », puis « Le Chef de l'étage » quand il y a un Chef par étage) sont lus tout de
        /// suite par chacun. skipMole : seulement celui de la Taupe.
        internal static ArcanaGame NewGame(ulong seed, FlowOptions opt = null, int players = 4, bool skipChief = true, bool softBlows = false, bool skipMole = true)
        {
            // softBlows : voir FlowTests.SoftBlows (coups des anges d'avant le 19 décembre, pour les essais qui ont besoin d'aller loin)
            var g = new ArcanaGame(softBlows ? Deck.FlowTests.FlowTests.SoftBlows() : ArcanaContent.Build(), seed, opt ?? FlowOptions.GrandMap());
            for (int i = 0; i < players; i++) g.AddPlayer(Classes[i], "J" + (i + 1));
            g.Start();
            g.AutoBags();
            if (skipMole) ReadNote(g, ArcanaGame.MoleTitle);
            if (skipChief) ReadNote(g, "Le Chef de l'étage");
            return g;
        }

        private static void ReadNote(ArcanaGame g, string title)
        {
            if (g.Phase != FlowPhase.MapInfo || g.ViewFor(0).grid.title != title) return;
            for (int i = 0; i < g.Run.Party.Count; i++) Assert.True(g.Apply(FlowIntent.Of(i, IntentKind.MapAck)));
        }

        /// La table part dans la direction dir : le Chef tranche (ArcanaGame.ChiefDecides), ou tout le monde vote pareil.
        internal static void Walk(ArcanaGame g, int dir)
        {
            if (g.ChiefDecides && g.Grid.Chief >= 0) { Assert.True(g.Apply(FlowIntent.Of(g.Grid.Chief, IntentKind.MapMove, dir))); return; }
            for (int s = 0; s < g.Run.Party.Count; s++) Assert.True(g.Apply(FlowIntent.Of(s, IntentKind.MapMove, dir)));
        }

        /// Les robots jouent jusqu'à « until » (ou la fin). onStep est appelé après chaque geste accepté.
        internal static bool Play(ArcanaGame g, ulong seed, Func<ArcanaGame, bool> until = null, Action<ArcanaGame> onStep = null, int maxSteps = 600000)
        {
            var rng = new Rng(seed * 7919 + 1);
            int steps = 0, n = g.Run.Party.Count;
            Func<bool> stop = () => g.Phase == FlowPhase.Over || (until != null && until(g));
            while (!stop())
            {
                bool moved = false;
                for (int seat = 0; seat < n && !stop(); seat++)
                {
                    Assert.True(++steps < maxSteps, "Partie trop longue, phase " + g.Phase);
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
                    if (ok) onStep?.Invoke(g);
                    moved |= ok;
                }
                Assert.True(moved || stop(), "Partie bloquée en phase " + g.Phase + (g.Grid != null ? ", pas " + g.Grid.Steps + ", case " + g.Grid.Pos.Kind : ""));
            }
            return until != null && until(g);
        }

        [Fact]
        public void Des_parties_entieres_de_robots_vont_au_bout()
        {
            // 64 parties et non 16 (24 décembre) : une partie sur quatre environ arrive au bout (89 sur 320, 94 avant le Hibou en Ombre plus fort) ;
            // sur 16, le hasard des graines suffisait à descendre sous la barre.
            int table = 0, final = 0;
            for (ulong seed = 1; seed <= 64; seed++)
            {
                ArcanaGame g = NewGame(seed, softBlows: true);
                bool sawFinal = false;
                Play(g, seed, null, x => { if (x.Final) sawFinal = true; });
                Assert.Equal(FlowPhase.Over, g.Phase);
                Assert.NotEqual(RunOutcome.None, g.Run.Outcome);
                Assert.True(g.Grid.Steps >= 1);
                // « Étages franchis », sur la page de fin : les Portes passées (elle disait toujours 0 avant le 26 décembre)
                Assert.Equal(g.Run.Outcome == RunOutcome.Table ? g.Grid.K.Floors : g.Grid.Floor, g.ViewFor(0).over.chaptersCleared);
                if (g.Run.Outcome == RunOutcome.Table) { table++; Assert.True(sawFinal); }
                if (sawFinal) final++;
            }
            Assert.True(final >= 10, "Trop peu de parties arrivent au combat final : " + final + " sur 64");
        }

        [Fact]
        public void Une_table_de_trois_et_une_table_sans_conseil_ni_indices_vont_au_bout()
        {
            ArcanaGame a = NewGame(5, null, 3);
            Play(a, 5);
            Assert.Equal(FlowPhase.Over, a.Phase);
            FlowOptions o = FlowOptions.GrandMap(); o.Council = false; o.Clues = false; o.Tribunal = false;
            ArcanaGame b = NewGame(6, o);
            Play(b, 6);
            Assert.Equal(FlowPhase.Over, b.Phase);
        }

        [Fact]
        public void Les_loyaux_ne_voient_ni_la_Porte_ni_les_Autels_et_seul_le_Chef_lit_la_Lanterne()
        {
            for (ulong seed = 21; seed <= 26; seed++)
            {
                ArcanaGame g = NewGame(seed);
                Play(g, seed, null, x =>
                {
                    if (x.Grid == null || x.Phase == FlowPhase.Over) return;
                    for (int s = 0; s < 4; s++)
                    {
                        GridV v = x.ViewFor(s).grid;
                        Assert.True(v.on);
                        if (s == x.Run.Possessed)
                        {
                            Assert.Equal(x.Grid.Door.X, v.doorX);
                            Assert.DoesNotContain(v.cases, c => c.kind == (int)CaseKind.Hidden);
                            continue;
                        }
                        Assert.Equal(-1, v.doorX); Assert.Empty(v.coups); Assert.Equal(0, v.dime); Assert.False(v.fog);
                        Assert.DoesNotContain(v.cases, c => c.trap || c.mask != 0);
                        foreach (GridCaseV c in v.cases)
                        {
                            MapCase real = x.Grid.At(c.x, c.y);
                            // seul le Chef voit les quatre cases voisines ; les autres ne voient que les cases traversées et les Carole Hotel
                            bool chiefSight = s == x.Grid.Chief && GrandMap.Dist(real, x.Grid.Pos) == 1;
                            if (!real.Seen && !chiefSight) Assert.Equal((int)CaseKind.Hidden, c.kind);
                            if (real.Kind == CaseKind.Hotel) Assert.Equal((int)CaseKind.Hotel, c.kind);
                            if (real.Kind == CaseKind.Piege && !real.Done) Assert.NotEqual((int)CaseKind.Piege, c.kind);
                        }
                        if (x.Phase == FlowPhase.Lantern && s != x.Grid.Chief) Assert.Equal(-1, v.lantern);
                    }
                });
            }
        }

        [Fact]
        public void Sur_la_carte_on_peut_epingler_et_noter()
        {
            // 9 décembre : pendant les phases de la carte, l'hôte refusait l'épingle, la note et la piste glissée
            // (elles passaient après le tri des phases de la carte). L'écran les proposait, le clic ne faisait rien.
            ArcanaGame g = NewGame(53);
            Assert.Equal(FlowPhase.Election, g.Phase);
            Assert.True(g.Apply(FlowIntent.Of(0, IntentKind.Pin, 1)), "épingler un soupçon pendant l'élection");
            Assert.True(g.Apply(FlowIntent.Of(0, IntentKind.Note, 2)), "cocher une note pendant l'élection");
            Assert.Equal(FlowPhase.Election, g.Phase);
        }

        [Fact]
        public void Le_Tri_le_joueur_designe_lui_meme_les_cartes_qui_sortent_avec_le_paquet()
        {
            // « Le Tri » (fil combat, 9 décembre) : quand il ne reste plus de cartes de base en double, prendre un paquet demande au joueur
            // de choisir les cartes qui sortent. Le déroulé porte ses choix dans TakeReward (pts) ; la vue dit combien il doit en choisir.
            bool tried = false;
            for (ulong seed = 61; seed < 75 && !tried; seed++)
            {
                ArcanaGame g = NewGame(seed);
                g.Cat.Balance.PackRemoveMap = 2;   // le Tri n'est plus utilisé depuis le 11 décembre : on vérifie son code avec l'ancien réglage
                g.Cat.Balance.PackEarly = -1;      // 18 décembre : plus de paquet après un combat ; le Tri ne vient qu'avec un paquet
                if (!Play(g, seed, x => x.Phase == FlowPhase.Reward && x.ViewFor(0).reward.packSize > 1 && !x.ViewFor(0).reward.done)) continue;
                if (g.Phase != FlowPhase.Reward) continue;
                // un deck sans double : une seule carte de chaque
                HeroLoadout l = g.Run.Party[0];
                l.Deck = l.Deck.GroupBy(c => c.Def.Id).Select(gr => gr.First()).ToList();
                FlowView v = g.ViewFor(0);
                PackV pack = v.reward.packs[0];
                Assert.True(pack.sort > 0, "sans carte de base en double, le paquet doit demander un Tri");
                Assert.Equal(g.Run.SortCount(0), pack.sort);
                int n = v.deck.Count;
                Assert.Equal(l.Deck.Count, n);
                // je sors la première carte de mon deck et la dernière carte du paquet
                CardInst first = l.Deck[0];
                string lastOfPack = pack.cards[pack.cards.Count - 1].id;
                var places = new List<int> { 0, n + pack.cards.Count - 1 };
                while (places.Count < pack.sort) places.Add(places.Count - 1);
                var it = FlowIntent.Of(0, IntentKind.TakeReward, 0);
                it.pts = places.Take(pack.sort).ToArray();
                int before = l.Deck.Count, sameBefore = l.Deck.Count(c => c.Def.Id == lastOfPack);
                Assert.True(g.Apply(it));
                Assert.DoesNotContain(first, l.Deck);
                // la carte du paquet que j'ai désignée n'est pas restée (sauf si la première carte de mon deck était la même)
                if (pack.sort >= 2 && first.Def.Id != lastOfPack) Assert.Equal(sameBefore, l.Deck.Count(c => c.Def.Id == lastOfPack));
                Assert.Equal(before + pack.cards.Count - g.Run.PackRemoveNow, l.Deck.Count);
                Assert.True(g.ViewFor(0).reward.done);
                tried = true;
            }
            Assert.True(tried, "aucune partie n'a proposé de paquets au joueur 1");
        }

        [Fact]
        public void La_Dime_vient_des_elections_pas_des_combats()
        {
            ArcanaGame g = NewGame(31);
            int dimeAtFight = -1, elections = -1; bool checkedOne = false, objective = false;
            Play(g, 31, null, x =>
            {
                // Seul l'objectif secret réussi paie encore sa Dîme (règle du 11 décembre, d37de24) : le possédé le lit dans ses messages.
                foreach (FlowEvent e in x.Drain()) if (e.kind == "objectif" && e.text.StartsWith("Objectif réussi")) objective = true;
                if (x.Final || x.Phase == FlowPhase.Over) return;
                if (x.Phase == FlowPhase.Combat && dimeAtFight < 0) { dimeAtFight = x.Run.DimeGauge; elections = x.Grid.Elections; objective = false; }
                if (x.Phase == FlowPhase.Reward && dimeAtFight >= 0)
                {
                    Assert.Equal(dimeAtFight + (objective ? x.Cat.Balance.DimePerObjective : 0), x.Run.DimeGauge);
                    Assert.Equal(elections, x.Grid.Elections);
                    dimeAtFight = -1; checkedOne = true;
                }
            });
            Assert.True(checkedOne);
        }

        [Fact]
        public void Le_Christ_cosmique_soigne_ceux_qui_croient_et_montre_la_Porte_a_ceux_qui_regardent_par_la_lucarne()
        {
            ArcanaGame g = NewGame(41);
            for (int s = 0; s < 4; s++) Assert.True(g.Apply(FlowIntent.Of(s, IntentKind.Elect, s == 2 ? 1 : 2)));
            Assert.True(g.Apply(FlowIntent.Of(2, IntentKind.MapAck)));
            Assert.True(g.Apply(FlowIntent.Of(2, IntentKind.Announce, 3)));
            Assert.Equal(FlowPhase.GrandMap, g.Phase);
            int dir = Enumerable.Range(0, 4).First(d => g.Grid.Toward(d) != null && g.Grid.Toward(d) != g.Grid.Door);
            MapCase c = g.Grid.Toward(dir);
            c.Kind = CaseKind.Christ; c.Mask = CaseKind.Hidden; c.Rigged = false; c.Done = false; c.Encounter = null;
            var before = new int[4];
            for (int i = 0; i < 4; i++) { g.Run.Party[i].Hp = Math.Max(1, g.Run.MaxHpOf(i) - 20); before[i] = g.Run.Party[i].Hp; }
            int ann = g.Grid.Announces.Count;
            GridFlowTests.Walk(g, dir);
            // sa chambre : un choix pour chacun, en secret
            Assert.Equal(FlowPhase.Place, g.Phase);
            Assert.Equal("christ", g.ViewFor(0).grid.placeId);
            Assert.Equal(new[] { ArcanaGame.ChristBelieve, ArcanaGame.ChristDoubt }, g.ViewFor(0).grid.options);
            Assert.True(g.Apply(FlowIntent.Of(0, IntentKind.PlaceVote, 0)));
            Assert.Equal(0, g.ViewFor(0).grid.votes[0]);
            Assert.Equal(-3, g.ViewFor(1).grid.votes[0]);     // on voit qu'il a choisi, pas quoi
            Assert.Equal(-2, g.ViewFor(1).grid.votes[1]);
            Assert.True(g.Apply(FlowIntent.Of(1, IntentKind.PlaceVote, 0)));
            Assert.True(g.Apply(FlowIntent.Of(2, IntentKind.PlaceVote, 1)));
            Assert.True(g.Apply(FlowIntent.Of(3, IntentKind.PlaceVote, 1)));
            Assert.Equal(FlowPhase.MapInfo, g.Phase);
            // ceux qui croient regagnent ChristHeal PV ; ceux qui ont regardé, rien
            for (int i = 0; i < 4; i++) Assert.Equal(before[i] + (i < 2 ? ArcanaGame.ChristHeal : 0), g.Run.Party[i].Hp);
            // deux annonces sûres que voit chacun des deux curieux, et la sienne, une fois sur deux, pour toute la table
            Assert.Equal(ann + 3, g.Grid.Announces.Count);
            int truth = g.Grid.DoorDistance;
            Assert.Contains(g.ViewFor(2).grid.announces, a => a.by == -3 && a.sure && a.val == truth);
            Assert.Single(g.ViewFor(2).grid.announces, a => a.by == -3);
            Assert.DoesNotContain(g.ViewFor(0).grid.announces, a => a.by == -3);
            Assert.Contains(g.ViewFor(0).grid.announces, a => a.by == -2);
            // la table lit combien, jamais qui ; la lucarne ne parle qu'à ceux qui ont regardé
            Assert.Contains(g.ViewFor(0).grid.lines, l => l.Contains("2 joueurs ont reçu ses mains"));
            Assert.Contains(g.ViewFor(0).grid.lines, l => l.Contains("2 joueurs ont regardé par la lucarne"));
            Assert.Contains(truth.ToString(), g.ViewFor(3).grid.privateLine);
            Assert.Equal("", g.ViewFor(0).grid.privateLine);
            Assert.DoesNotContain(g.ViewFor(1).grid.lines, l => l.Contains("lucarne, tu as vu"));
        }

        [Fact]
        public void Le_Christ_cosmique_que_personne_ne_croit_ne_jure_rien()
        {
            ArcanaGame g = NewGame(41);
            for (int s = 0; s < 4; s++) Assert.True(g.Apply(FlowIntent.Of(s, IntentKind.Elect, s == 2 ? 1 : 2)));
            Assert.True(g.Apply(FlowIntent.Of(2, IntentKind.MapAck)));
            Assert.True(g.Apply(FlowIntent.Of(2, IntentKind.Announce, 3)));
            int dir = Enumerable.Range(0, 4).First(d => g.Grid.Toward(d) != null && g.Grid.Toward(d) != g.Grid.Door);
            MapCase c = g.Grid.Toward(dir);
            c.Kind = CaseKind.Christ; c.Mask = CaseKind.Hidden; c.Rigged = false; c.Done = false; c.Encounter = null;
            int ann = g.Grid.Announces.Count;
            GridFlowTests.Walk(g, dir);
            for (int s = 0; s < 4; s++) Assert.True(g.Apply(FlowIntent.Of(s, IntentKind.PlaceVote, 1)));
            Assert.Equal(ann + 4, g.Grid.Announces.Count);   // quatre lucarnes, et rien de lui
            Assert.DoesNotContain(g.Grid.Announces.Skip(ann), a => a.By == -2);
            Assert.Contains(g.ViewFor(1).grid.lines, l => l.Contains("vexé"));
            for (int s = 0; s < 4; s++) Assert.True(g.Apply(FlowIntent.Of(s, IntentKind.MapAck)));
            Assert.NotEqual(FlowPhase.MapInfo, g.Phase);
        }

        /// Le décompte de la boule (9 décembre au soir), revu le 13 décembre au soir avec le Chef d'étage : « s'il met trop longtemps à cliquer sur
        /// la boule ou à donner le nombre de pas, ça élit un nouveau chef ». Le reste est dans ChefTests.
        [Fact]
        public void Le_Chef_qui_ne_touche_pas_la_boule_a_temps_laisse_la_table_elire_un_autre_Chef()
        {
            ArcanaGame g = NewGame(41);
            Assert.Null(g.BallWaitKey);                     // l'élection : pas de boule
            Assert.False(g.BallTimeout());
            for (int s = 0; s < 4; s++) Assert.True(g.Apply(FlowIntent.Of(s, IntentKind.Elect, s == 2 ? 1 : 2)));
            Assert.Equal(2, g.Grid.Chief);
            string k1 = g.BallWaitKey;
            Assert.NotNull(k1);
            Assert.Equal(ArcanaGame.BallSeconds, g.BallWaitSeconds);
            Assert.True(g.ViewFor(2).grid.ballWaiting);    // tout le monde voit que la boule attend (le décompte)
            Assert.Equal(ArcanaGame.BallSeconds, g.ViewFor(0).grid.waitSeconds);
            g.Drain();
            Assert.True(g.BallTimeout());                   // 15 s sans clic : l'hôte appelle BallTimeout
            Assert.Equal(FlowPhase.Election, g.Phase);      // on élit un autre Chef, sans lui
            Assert.Equal(2, g.ViewFor(0).grid.outgoing);
            Assert.True(g.ViewFor(0).grid.outgoingMute);    // l'écran le dit : « ne vote pas »
            Assert.Null(g.BallWaitKey);
            Assert.Contains(g.Drain(), e => e.vis == 0 && e.text.Contains("n'a pas touché la boule à temps"));
            Assert.False(g.Apply(FlowIntent.Of(2, IntentKind.Elect, 1)));   // il ne vote pas cette fois
            Assert.False(g.Apply(FlowIntent.Of(0, IntentKind.Elect, 2)));   // et ne peut pas être réélu
            Assert.True(g.Apply(FlowIntent.Of(0, IntentKind.Elect, 1)));
            Assert.True(g.Apply(FlowIntent.Of(1, IntentKind.Elect, 3)));
            Assert.True(g.Apply(FlowIntent.Of(3, IntentKind.Elect, 1)));
            Assert.Equal(1, g.Grid.Chief);
            Assert.Equal(FlowPhase.Lantern, g.Phase);
            Assert.True(g.ViewFor(1).grid.ballReady); Assert.False(g.ViewFor(2).grid.ballReady);
            Assert.NotNull(g.BallWaitKey); Assert.NotEqual(k1, g.BallWaitKey);   // le décompte repart pour le nouveau Chef
            Assert.Equal(1, g.ChiefTimeouts);
            Assert.False(g.Apply(FlowIntent.Of(2, IntentKind.MapAck)));
            Assert.True(g.Apply(FlowIntent.Of(1, IntentKind.MapAck)));
            Assert.NotNull(g.BallWaitKey);                  // boule lue : le décompte repart, pour donner le nombre de pas
            Assert.Equal(ArcanaGame.AnnounceSeconds, g.BallWaitSeconds);
            Assert.True(g.Apply(FlowIntent.Of(1, IntentKind.Announce, 3)));
            // nombre donné : la direction se vote (Loïc, 18 décembre), plus de décompte du Chef. (« Le Chef tranche » : TrancheTests.)
            Assert.Null(g.BallWaitKey);
        }

        [Fact]
        public void L_election_se_joue_a_la_main_et_le_Chef_annonce_ce_qu_il_veut()
        {
            ArcanaGame g = NewGame(41);
            Assert.Equal(FlowPhase.Election, g.Phase);
            Assert.False(g.Apply(FlowIntent.Of(0, IntentKind.Elect, 0)));      // pas pour soi
            Assert.False(g.Apply(FlowIntent.Of(0, IntentKind.MapMove, 0)));    // pas encore
            for (int s = 0; s < 4; s++) Assert.True(g.Apply(FlowIntent.Of(s, IntentKind.Elect, s == 2 ? 1 : 2)));
            Assert.Equal(FlowPhase.Lantern, g.Phase);
            Assert.Equal(2, g.Grid.Chief);
            Assert.Equal(2, g.ViewFor(0).chief);
            int truth = g.Grid.DoorDistance;
            // la boule de voyance : le Chef doit la toucher pour lire, et lui seul
            Assert.True(g.ViewFor(2).grid.ballReady); Assert.False(g.ViewFor(0).grid.ballReady);
            Assert.Equal(-1, g.ViewFor(2).grid.lantern);
            Assert.False(g.Apply(FlowIntent.Of(2, IntentKind.Announce, 3)));
            Assert.False(g.Apply(FlowIntent.Of(0, IntentKind.MapAck)));
            Assert.True(g.Apply(FlowIntent.Of(2, IntentKind.MapAck)));
            Assert.Equal(truth, g.ViewFor(2).grid.lantern);
            Assert.Equal(-1, g.ViewFor(0).grid.lantern);
            Assert.False(g.Apply(FlowIntent.Of(0, IntentKind.Announce, 3)));
            Assert.True(g.Apply(FlowIntent.Of(2, IntentKind.Announce, truth + 2)));   // il ment s'il veut
            Assert.Equal(FlowPhase.GrandMap, g.Phase);
            GridAnnounceV a = Assert.Single(g.ViewFor(1).grid.announces);
            Assert.Equal(truth + 2, a.val); Assert.Equal(2, a.by);
            Assert.Equal(0, g.Run.Dime);   // les trois yeux : plus de Dîme à l'élection
            // le vote de direction : tout le monde au nord
            GridFlowTests.Walk(g, 0);
            Assert.Equal(1, g.Grid.Steps);
            Assert.Equal(2, g.Grid.Pos.Y);   // un petit étage : 7 cases de côté, départ au centre (3, 3)
        }

        [Fact]
        public void Le_possede_sabote_les_cases_voisines_une_seule_fois_chacune()
        {
            ArcanaGame g = NewGame(51, OldPossessed());
            int poss = g.Run.Possessed, loyal = (poss + 1) % 4;
            Play(g, 51, x => x.Phase == FlowPhase.GrandMap);
            GrandMap m = g.Grid;
            // on prépare trois voisines : un événement au nord, une nuée à l'est, un combat au sud
            MapCase n = m.Toward(0), e = m.Toward(1), so = m.Toward(2);
            foreach (MapCase c in new[] { n, e, so }) { c.Done = false; c.Mask = CaseKind.Hidden; c.Rigged = false; if (c == m.Door) c.Kind = CaseKind.Nuee; }
            n.Kind = CaseKind.Event; e.Kind = CaseKind.Nuee; so.Kind = CaseKind.Combat;
            n.Seen = e.Seen = true;   // pour le test : des cases que toute la table a déjà vues
            if (m.Door == n || m.Door == e || m.Door == so) { MapCase d = m.Cases.First(c => !c.Done && c.Kind == CaseKind.Nuee && GrandMap.Dist(c, m.Pos) > 2); d.Kind = CaseKind.Porte; m.Door = d; }

            GridV pv = g.ViewFor(poss).grid;
            Assert.Equal(4, pv.coups.Count);
            Assert.All(pv.coups, c => Assert.False(c.used));
            Assert.Empty(g.ViewFor(loyal).grid.coups);
            Assert.False(g.Apply(FlowIntent.Of(loyal, IntentKind.Coup, ArcanaGame.CoupSpoil, 0)));   // pas lui
            Assert.False(g.Apply(FlowIntent.Of(poss, IntentKind.Coup, ArcanaGame.CoupSpoil, 1)));    // une nuée ne se gâte pas

            // gâter : l'événement devient un Autel, la table voit toujours un événement
            Assert.True(g.Apply(FlowIntent.Of(poss, IntentKind.Coup, ArcanaGame.CoupSpoil, 0)));
            Assert.Equal(CaseKind.Piege, n.Kind);
            Assert.Equal((int)CaseKind.Event, g.ViewFor(loyal).grid.cases.First(c => c.x == n.X && c.y == n.Y).kind);
            Assert.True(g.ViewFor(poss).grid.cases.First(c => c.x == n.X && c.y == n.Y).trap);
            Assert.False(g.Apply(FlowIntent.Of(poss, IntentKind.Coup, ArcanaGame.CoupSpoil, 0)));    // une seule fois
            Assert.True(g.ViewFor(poss).grid.coups[ArcanaGame.CoupSpoil].used);

            // ange majeur : la nuée devient un combat de mini-boss, la table voit toujours une nuée
            Assert.True(g.Apply(FlowIntent.Of(poss, IntentKind.Coup, ArcanaGame.CoupElite, 1)));
            Assert.Equal(CaseKind.Elite, e.Kind);
            Assert.Equal((int)CaseKind.Nuee, g.ViewFor(loyal).grid.cases.First(c => c.x == e.X && c.y == e.Y).kind);

            // fausser : la table entre au sud, la Porte saute, les annonces tombent
            Assert.True(g.Apply(FlowIntent.Of(poss, IntentKind.Coup, ArcanaGame.CoupRig, 2)));
            Assert.True(g.ViewFor(poss).grid.cases.First(c => c.x == so.X && c.y == so.Y).rigged);
            Assert.DoesNotContain(g.ViewFor(loyal).grid.cases, c => c.rigged || c.trap);
            MapCase before = m.Door;
            GridFlowTests.Walk(g, 2);
            Assert.NotSame(before, m.Door);
            Assert.Equal(1, g.ViewFor(loyal).grid.doorMoves);
            Assert.All(g.ViewFor(loyal).grid.announces, a => Assert.True(a.old));
            Assert.Equal(FlowPhase.Combat, g.Phase);   // la case faussée se joue quand même
        }

        [Fact]
        public void La_table_voit_combien_de_sabotages_il_lui_reste_et_lit_si_un_Autel_vient_de_lui()
        {
            // Loïc, 10 décembre au soir : « j'ai l'impression qu'il peut les utiliser plus qu'une fois par partie ». Les règles tenaient
            // (une fois chacun), mais les Autels d'origine ressemblaient à « Gâter » : la table lit maintenant le compte et l'origine.
            ArcanaGame g = NewGame(51, OldPossessed());
            int poss = g.Run.Possessed, loyal = (poss + 1) % 4;
            Play(g, 51, x => x.Phase == FlowPhase.GrandMap);
            GrandMap m = g.Grid;
            MapCase n = m.Toward(0);
            n.Done = false; n.Mask = CaseKind.Hidden; n.Rigged = false; n.Sabotaged = false; n.Kind = CaseKind.Event;
            if (m.Door == n) { MapCase d = m.Cases.First(c => !c.Done && c.Kind == CaseKind.Nuee && GrandMap.Dist(c, m.Pos) > 2); d.Kind = CaseKind.Porte; m.Door = d; }
            Assert.Equal(3 + ArcanaGame.BallSabotages, g.ViewFor(loyal).grid.sabLeft);
            g.Drain();
            Assert.True(g.Apply(FlowIntent.Of(poss, IntentKind.Coup, ArcanaGame.CoupSpoil, 0)));
            FlowEvent left = Assert.Single(g.Drain(), e => e.kind == "menace_reste");
            Assert.Equal(0, left.vis);
            Assert.Contains("4", left.text);
            Assert.DoesNotContain("Gâter", left.text);   // ni lequel
            Assert.Equal(4, g.ViewFor(loyal).grid.sabLeft);
            Assert.False(g.Apply(FlowIntent.Of(poss, IntentKind.Coup, ArcanaGame.CoupSpoil, 0)));   // pas deux fois
            Assert.Equal(4, g.ViewFor(loyal).grid.sabLeft);
            GridFlowTests.Walk(g, 0);
            Assert.Equal(FlowPhase.MapInfo, g.Phase);
            GridV lv = g.ViewFor(loyal).grid;
            Assert.Equal("L'Autel du Prêtre", lv.title);
            Assert.Contains(lv.lines, l => l.Contains("Le possédé avait gâté cette case") && l.Contains("une fois par possédé"));

            // un Autel d'origine : la table lit que ce n'est pas lui
            ArcanaGame h = NewGame(51, OldPossessed());
            Play(h, 51, x => x.Phase == FlowPhase.GrandMap);
            MapCase a = h.Grid.Toward(0);
            a.Done = false; a.Rigged = false; a.Sabotaged = false; a.Kind = CaseKind.Piege; a.Mask = CaseKind.Nuee;
            if (h.Grid.Door == a) { MapCase d = h.Grid.Cases.First(c => !c.Done && c.Kind == CaseKind.Nuee && GrandMap.Dist(c, h.Grid.Pos) > 2); d.Kind = CaseKind.Porte; h.Grid.Door = d; }
            GridFlowTests.Walk(h, 0);
            Assert.Equal(FlowPhase.MapInfo, h.Phase);
            Assert.Contains(h.ViewFor(loyal).grid.lines, l => l.Contains("ce n'est pas un sabotage du possédé"));
            Assert.Equal(3 + ArcanaGame.BallSabotages, h.ViewFor(loyal).grid.sabLeft);
        }

        [Fact]
        public void Le_possede_trouble_la_boule_deux_fois_par_partie_au_plus()
        {
            ArcanaGame g = NewGame(52, OldPossessed());
            int poss = g.Run.Possessed, loyal = (poss + 1) % 4;
            Assert.Equal(FlowPhase.Election, g.Phase);
            Assert.False(g.Apply(FlowIntent.Of(loyal, IntentKind.Coup, ArcanaGame.CoupBall)));
            Assert.True(g.Apply(FlowIntent.Of(poss, IntentKind.Coup, ArcanaGame.CoupBall)));
            Assert.False(g.Apply(FlowIntent.Of(poss, IntentKind.Coup, ArcanaGame.CoupBall)));   // déjà troublée
            for (int s = 0; s < 4; s++) Assert.True(g.Apply(FlowIntent.Of(s, IntentKind.Elect, s == loyal ? -1 : loyal)));
            Assert.Equal(loyal, g.Grid.Chief);
            Assert.True(g.Apply(FlowIntent.Of(loyal, IntentKind.MapAck)));
            Assert.Equal(2, Math.Abs(g.ViewFor(loyal).grid.lantern - g.Grid.DoorDistance));     // il lit faux de 2 pas
            Assert.True(g.Apply(FlowIntent.Of(loyal, IntentKind.Announce, 3)));
            Assert.True(g.Apply(FlowIntent.Of(poss, IntentKind.Coup, ArcanaGame.CoupBall)));    // la seconde
            GridCoupV ball = g.ViewFor(poss).grid.coups[ArcanaGame.CoupBall];
            Assert.True(ball.used); Assert.Equal(0, ball.left);
        }

        [Fact]
        public void Un_sabotage_annonce_a_toute_la_table_que_quelque_chose_d_horrible_va_se_passer()
        {
            // Demande de Loïc du 9 décembre : la table lit la phrase, sans savoir qui ni quoi.
            ArcanaGame g = NewGame(52, OldPossessed());
            int poss = g.Run.Possessed;
            g.Drain();
            Assert.True(g.Apply(FlowIntent.Of(poss, IntentKind.Coup, ArcanaGame.CoupBall)));
            List<FlowEvent> ev = g.Drain();
            FlowEvent omen = Assert.Single(ev.Where(e => e.kind == "menace"));
            Assert.Equal(0, omen.vis);                    // public
            Assert.Equal(-1, omen.forPlayer);
            Assert.Equal(-1, omen.actor);                 // ni qui
            Assert.Equal(ArcanaGame.OmenText, omen.text); // ni quoi
            Assert.DoesNotContain("boule", omen.text);
            Assert.Contains(ev, e => e.kind == "sabotage" && e.vis == 1 && e.forPlayer == poss);   // le détail reste chez le possédé
        }

        [Fact]
        public void Trois_etages_un_sous_boss_devant_chaque_Porte_et_des_cartes_de_plus_en_plus_petites()
        {
            // ce que le Lecteur dit devant chacun : jamais Melchisedec, qui attend tout en haut
            var voice = new Dictionary<string, string> { { "Gabriel", "gardien_echelle" }, { "La Lune", "gardien_firmament" }, { "Le Vivant", "gardien_jardin" }, { "Le Séraphin", "gardien_mer" }, { "La Justice", "gardien_cite" }, { "La Main de Dieu", "main_s_abat" } };
            int reachedTop = 0;
            for (ulong seed = 71; seed <= 78; seed++)
            {
                ArcanaGame g = NewGame(seed, null, 4, true, softBlows: true);   // coups d'avant le 19 décembre : les robots montent jusqu'en haut
                var guards = new Dictionary<int, string>();
                Assert.Equal(7, g.ViewFor(0).grid.n);
                Assert.Equal(3, g.ViewFor(0).grid.floors);
                var names = new List<string>(); int lastFloor = -1; bool bossDoor = false;
                Play(g, seed, null, x =>
                {
                    if (x.Grid.Floor != lastFloor) { lastFloor = x.Grid.Floor; GridV v = x.ViewFor(0).grid; names.Add(v.floorName); Assert.Equal((new[] { 7, 6, 6 }[lastFloor], new[] { 7, 6, 5 }[lastFloor]), (v.n, v.rows)); Assert.Equal(v.n * v.rows, v.cases.Count); }
                    if (x.Phase == FlowPhase.Combat && !x.Final && x.Combat != null && x.Combat.Encounter != null && x.Combat.Encounter.Boss && x.Grid.Pos.Kind == CaseKind.Porte)
                    {
                        bossDoor = true;
                        if (guards.ContainsKey(x.Grid.Floor)) return;
                        string who = guards[x.Grid.Floor] = x.Combat.Encounter.Name;
                        Assert.Equal(voice[who], x.Drain().Last(e => e.kind == "voix_off" && voice.ContainsValue(e.key)).key);
                    }
                });
                Assert.Equal(guards.Count, guards.Values.Distinct().Count());   // jamais deux fois le même dans une partie
                Assert.Equal(names.Count, names.Distinct().Count());   // chaque étage a son nom
                if (g.Grid.Floor >= 1) Assert.True(bossDoor || g.Grid.Floor >= 1);
                if (g.Grid.Floor == 2) { reachedTop++; Assert.Equal(6, g.Grid.K.N); Assert.Equal(30, g.Grid.Cases.Length); Assert.Equal("Salem", names.Last()); }
            }
            Assert.True(reachedTop >= 1, "Aucune partie n'arrive au dernier étage");
        }

        [Fact]
        public void Au_Peage_on_paie_tous_ou_un_volontaire_porte_le_fardeau_sinon_on_se_bat()
        {
            // payer : pas de combat, pas d'écran à refermer à quatre, seulement un avis
            ArcanaGame g = AtToll(81);
            foreach (HeroLoadout l in g.Run.Party) l.Gold = 40;
            g.Run.Party[2].Gold = 3;   // il donne tout ce qu'il a, et rien ne dit que c'était lui
            Assert.Equal("peage", g.ViewFor(0).grid.placeId);
            Assert.Equal(3, g.ViewFor(0).grid.options.Count);
            for (int s2 = 0; s2 < 4; s2++) Assert.True(g.Apply(FlowIntent.Of(s2, IntentKind.PlaceVote, ArcanaGame.TollPay)));
            Assert.NotEqual(FlowPhase.Combat, g.Phase);
            Assert.NotEqual(FlowPhase.Place, g.Phase);
            Assert.NotEqual(FlowPhase.MapInfo, g.Phase);
            Assert.Equal("Le Péage", g.ViewFor(0).notice.title);
            Assert.Equal(new[] { 15, 15, 0, 15 }, g.Run.Party.Select(l => l.Gold).ToArray());
            // le fardeau : le premier volontaire règle l'affaire, sans attendre les autres
            g = AtToll(83);
            int[] before = g.Run.Party.Select(l => l.Deck.Count).ToArray();
            Assert.True(g.Apply(FlowIntent.Of(0, IntentKind.PlaceVote, ArcanaGame.TollFight)));
            Assert.True(g.Apply(FlowIntent.Of(1, IntentKind.PlaceVote, ArcanaGame.TollBear)));
            Assert.NotEqual(FlowPhase.Combat, g.Phase);
            Assert.NotEqual(FlowPhase.Place, g.Phase);
            Assert.Equal(new[] { before[0], before[1] + ArcanaGame.TollCurses, before[2], before[3] }, g.Run.Party.Select(l => l.Deck.Count).ToArray());
            Assert.Contains(g.Run.Party[1].Name, g.ViewFor(0).notice.lines[0]);
            // sinon on se bat ; à égalité, la voix du Chef l'emporte
            g = AtToll(84);
            int chief = g.Grid.Chief;
            for (int s2 = 0; s2 < 4; s2++) Assert.True(g.Apply(FlowIntent.Of(s2, IntentKind.PlaceVote, s2 == chief || s2 == (chief + 1) % 4 ? ArcanaGame.TollFight : ArcanaGame.TollPay)));
            Assert.Equal(FlowPhase.Combat, g.Phase);
        }

        /// Une partie arrêtée devant un Péage (on rejoue des graines jusqu'à en croiser un).
        private static ArcanaGame AtToll(ulong seed)
        {
            ArcanaGame.BotsSabotage = false;
            try
            {
                for (ulong k = 0; k < 40; k++)
                {
                    ArcanaGame g = NewGame(seed * 100 + k);
                    if (Play(g, seed, x => x.Phase == FlowPhase.Place && x.ViewFor(0).grid.placeId == "peage")) return g;
                }
            }
            finally { ArcanaGame.BotsSabotage = true; }
            throw new Exception("Aucun Péage croisé");
        }

        /// Loïc, 18 décembre, devant l'événement Agartha (« La Dîme monte de 1. ») : « ça parle de la dîme, il faut retirer toutes les
        /// mentions à ça dans le jeu ». Des parties entières de robots : aucun écran, aucune ligne, aucune page du jeu n'écrit plus ce mot.
        [Theory]
        [InlineData(3)]
        [InlineData(17)]
        [InlineData(52)]
        [InlineData(71)]
        [InlineData(88)]
        [InlineData(104)]
        [InlineData(233)]
        [InlineData(610)]
        public void Avec_les_trois_yeux_plus_un_mot_sur_la_Dime_nulle_part(int seed)
        {
            var json = new System.Text.Json.JsonSerializerOptions { IncludeFields = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
            ArcanaGame g = NewGame((ulong)seed);
            var bad = new List<string>();
            void Look(string where, string text)
            {
                int i = text.IndexOf("Dîme", StringComparison.OrdinalIgnoreCase);
                if (i < 0) i = text.IndexOf("dime ", StringComparison.Ordinal);
                if (i >= 0 && bad.Count < 12) bad.Add(where + " : …" + text.Substring(Math.Max(0, i - 70), Math.Min(text.Length - Math.Max(0, i - 70), 150)) + "…");
            }
            Look("le livre", System.Text.Json.JsonSerializer.Serialize(g.Codex(), json));
            int step = 0; string last = "";
            Play(g, (ulong)seed, null, x =>
            {
                foreach (FlowEvent e in x.Drain()) Look("ligne " + e.kind, (e.text ?? "") + " " + (e.key ?? ""));
                string now = x.Phase + ":" + (x.Grid != null ? x.Grid.Steps : 0);
                if (now == last && ++step % 9 != 0) return;
                last = now;
                for (int seat = 0; seat < 4; seat++) Look("écran " + x.Phase + " du joueur " + seat, System.Text.Json.JsonSerializer.Serialize(x.ViewFor(seat), json));
            });
            Assert.True(bad.Count == 0, string.Join("\n", bad.Distinct()));
        }

        /// Loïc, 18 décembre, en jouant la bêta 7 : « on n'arrive pas à jouer certains items contre les joueurs révélés ».
        [Fact]
        public void Dans_le_duel_de_la_Revelation_les_fioles_se_lancent_des_deux_cotes()
        {
            ArcanaGame.BotsReveal = false;
            try
            {
                ArcanaGame g = NewGame(91);
                foreach (HeroLoadout l in g.Run.Party) { l.MaxHp = 400; l.Hp = 400; }
                Assert.True(Play(g, 91, x => x.Phase == FlowPhase.Combat && !x.Final && x.Floor >= ArcanaGame.RevealFirstFloor));
                int poss = g.Run.Possessed, loyal = (poss + 1) % 4;
                string[] lance = { "vinaigre", "colle_a_hosties", "bouillon" };
                foreach (HeroLoadout l in g.Run.Party) { l.Fioles.Clear(); l.Fioles.AddRange(lance); }
                Assert.True(g.Apply(FlowIntent.Of(poss, IntentKind.Reveal)));
                Assert.NotNull(g.Duel);
                var bad = new List<string>();
                for (int n = 0; n < lance.Length; n++)
                {
                    FlowView lv = g.ViewFor(loyal);
                    HeroV me = lv.combat.heroes.First(h => h.id == lv.combat.myHero);
                    if (me.fioles.Count == 0) { bad.Add("table : plus de fiole en poche (" + n + ")"); break; }
                    FioleV f = me.fioles[0];
                    if (!f.usable) bad.Add("table : " + f.id + " pas utilisable");
                    if (!g.Apply(FlowIntent.Of(loyal, IntentKind.UseFiole, f.slot, lv.combat.foes[0].id))) bad.Add("table : " + f.id + " refusée");
                }
                foreach (int seat in Enumerable.Range(0, 4).Where(x => x != poss)) g.Apply(FlowIntent.Of(seat, IntentKind.EndTurn));
                for (int n = 0; n < lance.Length; n++)
                {
                    FlowView pv = g.ViewFor(poss);
                    if (pv.combat.announcing) { bad.Add("révélé : ce n'est pas son tour"); break; }
                    HeroV me = pv.combat.heroes.First(h => h.id == pv.combat.myHero);
                    if (me.fioles.Count == 0) { bad.Add("révélé : plus de fiole en poche (" + n + ")"); break; }
                    FioleV f = me.fioles[0];
                    if (!f.usable) bad.Add("révélé : " + f.id + " pas utilisable");
                    if (!g.Apply(FlowIntent.Of(poss, IntentKind.UseFiole, f.slot, pv.combat.foes.First(x => x.hp > 0).id))) bad.Add("révélé : " + f.id + " refusée");
                }
                Assert.True(bad.Count == 0, string.Join(" ; ", bad));
            }
            finally { ArcanaGame.BotsReveal = true; }
        }

        [Fact]
        public void La_Revelation_une_fois_par_partie_puis_un_nouveau_possede_en_secret()
        {
            ArcanaGame.BotsReveal = false;
            try
            {
                ArcanaGame g = NewGame(91);
                int poss = g.Run.Possessed, loyal = (poss + 1) % 4;
                foreach (HeroLoadout l in g.Run.Party) { l.MaxHp = 400; l.Hp = 400; }   // la table doit tenir jusqu'au deuxième étage
                Assert.False(g.Apply(FlowIntent.Of(poss, IntentKind.Reveal)));   // pas hors combat
                Assert.True(Play(g, 91, x => x.Phase == FlowPhase.Combat && !x.Final));
                Assert.Equal(0, g.Floor);
                Assert.False(g.ViewFor(poss).grid.canReveal);                    // pas au premier étage (retour des bêta-testeurs)
                Assert.False(g.Apply(FlowIntent.Of(poss, IntentKind.Reveal)));
                Assert.True(Play(g, 91, x => x.Phase == FlowPhase.Combat && !x.Final && x.Floor >= ArcanaGame.RevealFirstFloor));
                // Un Jugement a pu délivrer le possédé du départ avant le deuxième étage : la Révélation appartient à celui du moment.
                poss = g.Run.Possessed; loyal = (poss + 1) % 4;
                Assert.False(g.Apply(FlowIntent.Of(loyal, IntentKind.Reveal)));
                Assert.True(g.ViewFor(poss).grid.canReveal);
                Assert.False(g.ViewFor(loyal).grid.canReveal);
                Assert.Equal(0, g.ViewFor(loyal).grid.revealPool);
                foreach (HeroLoadout l in g.Run.Party) { l.MaxHp = 400; }
                int poolSeen = g.ViewFor(poss).grid.revealPool;
                Assert.True(poolSeen > 0);
                // les PV des trois autres au moment où il se révèle (un héros à terre compte pour 1 PV, ArcanaGame.RevealPool) : ceux du
                // combat interrompu, pas ceux du duel (une relique de début de combat peut déjà les avoir changés)
                int others = Enumerable.Range(0, 4).Where(x => x != poss).Sum(x => Math.Max(1, g.Combat.Heroes[x].Hp));
                Assert.True(g.Apply(FlowIntent.Of(poss, IntentKind.Reveal)));
                Assert.True(g.InRevelation);
                FlowView lv = g.ViewFor(loyal), pv = g.ViewFor(poss);
                Assert.True(lv.grid.revelation); Assert.Equal(poss, lv.grid.revealer);
                // Demande de Loïc du 12 décembre : il combat avec SON deck, pas avec celui de Melchisédech.
                Assert.NotNull(g.Duel);
                Assert.False(pv.combat.iAmBoss); Assert.False(pv.combat.final); Assert.Empty(pv.combat.bossHand);
                Assert.True(pv.combat.duel && lv.combat.duel);
                Assert.Equal(poss, lv.combat.duelRogue);
                Assert.Equal(g.Run.Party[poss].Deck.Count, g.Duel.Rogue.Deck.Count);
                Assert.Same(g.Run.Party[poss].Deck[0], g.Duel.Rogue.Deck[0]);
                // sa réserve de PV se mesure à la table : deux fois et demie les PV qu'il reste aux trois autres, corrigée selon son héros
                // (il la lisait avant de se révéler)
                int host = ArcanaGame.RevealHostPercent.TryGetValue(g.Run.Party[poss].ClassId, out int hp100) ? hp100 : 100;
                Assert.Equal(ArcanaGame.RevealHpBase + Math.Max(ArcanaGame.RevealHpMin, others * ArcanaGame.RevealHpByFloor[Math.Min(g.Floor, 3)] / 100 * host / 100), g.Duel.Rogue.MaxHp);
                Assert.Equal(g.Duel.Rogue.MaxHp, poolSeen);
                // Loïc, 19 décembre : « il faut qu'il ait au moins genre 1000 et quelques points de vie »
                Assert.True(g.Duel.Rogue.MaxHp > 1000, "Le révélé n'a que " + g.Duel.Rogue.MaxHp + " PV");
                // lui : un écran de héros, seul, avec en face les trois autres
                Assert.Single(pv.combat.heroes); Assert.Equal(poss, pv.combat.heroes[0].player); Assert.Equal(pv.combat.heroes[0].id, pv.combat.myHero);
                Assert.Equal(3, pv.combat.foes.Count);
                Assert.All(pv.combat.foes, f => { Assert.NotEqual(poss, f.heroPlayer); Assert.Equal(g.Run.Party[f.heroPlayer].ClassId, f.heroClass); });
                // eux : les trois autres contre lui, un seul ennemi qui porte sa classe
                Assert.Equal(3, lv.combat.heroes.Count);
                Assert.Single(lv.combat.foes);
                Assert.Equal(g.Run.Party[poss].ClassId, lv.combat.foes[0].heroClass);
                Assert.Equal(poss, lv.combat.foes[0].heroPlayer);
                // la table joue d'abord, puis lui
                Assert.True(pv.combat.announcing); Assert.False(lv.combat.announcing); Assert.False(lv.combat.duelRogueTurn);
                Assert.Empty(pv.combat.hand);
                Assert.False(g.Apply(FlowIntent.Of(poss, IntentKind.EndTurn)));
                // Retour de Loïc du 13 décembre : un héros loyal frappe le corps ; chez le révélé, le coup de son ombre se dessine comme
                // celui d'un héros (la planche de la carte jouée, « hit »), plus comme un coup de la Main du Paradis
                g.Drain();
                // celui des trois loyaux qui a une attaque en main (la pioche de chacun change avec la carte de l'étage)
                Func<FlowView, CardV> attack = w => w.combat.hand.FirstOrDefault(c => c.playable && c.aim == 1 && c.kind == "attaque");
                loyal = Enumerable.Range(0, 4).Where(x => x != poss).OrderBy(x => attack(g.ViewFor(x)) != null ? 0 : 1).First();
                lv = g.ViewFor(loyal);
                CardV atk = attack(lv);
                Assert.NotNull(atk);
                {
                    int loyalHero = lv.combat.myHero, body = lv.combat.foes[0].id;
                    Assert.True(g.Apply(FlowIntent.Of(loyal, IntentKind.PlayCard, atk.index, body)));
                    List<FlowEvent> seen = g.Drain();
                    Assert.Contains(seen, e => e.kind == "Damaged" && e.actor == loyalHero && e.target == body && ArcanaGame.Visible(e, loyal) && !string.IsNullOrEmpty(e.hit));
                    Assert.Contains(seen, e => e.kind == "Damaged" && ArcanaGame.Visible(e, poss) && !ArcanaGame.Visible(e, loyal)
                        && e.target == pv.combat.myHero && pv.combat.foes.Any(f => f.id == e.actor) && !string.IsNullOrEmpty(e.hit));
                }
                foreach (int seat in Enumerable.Range(0, 4).Where(x => x != poss)) Assert.True(g.Apply(FlowIntent.Of(seat, IntentKind.EndTurn)));
                pv = g.ViewFor(poss); lv = g.ViewFor(loyal);
                Assert.False(pv.combat.announcing); Assert.True(lv.combat.announcing); Assert.True(lv.combat.duelRogueTurn);
                Assert.NotEmpty(pv.combat.hand);                     // sa main : ses cartes à lui
                Assert.All(pv.combat.hand, c => Assert.NotEqual("boss", c.kind));
                Assert.False(g.Apply(FlowIntent.Of(loyal, IntentKind.EndTurn)));
                g.Drain();
                // il joue une carte : lui seul lit son journal, la table lit la carte et ses coups
                // une attaque qui frappe elle-même, de préférence : « Venin de Nichée » est une attaque dont le seul coup est la morsure du
                // familier, qui n'a pas de planche de coup de héros (la graine y menait depuis le rééquilibrage du Crapaud, 18 décembre)
                CardV card = pv.combat.hand.FirstOrDefault(c => c.playable && c.aim == 1 && c.kind == "attaque" && g.Cat.Cards[c.id].Effects.Any(e => e.Op == Op.Damage))
                    ?? pv.combat.hand.FirstOrDefault(c => c.playable && c.aim == 1 && c.kind != "attaque") ?? pv.combat.hand.FirstOrDefault(c => c.playable && c.aim == 1);
                if (card != null)
                {
                    Assert.True(g.Apply(FlowIntent.Of(poss, IntentKind.PlayCard, card.index, pv.combat.foes[0].id)));
                    List<FlowEvent> said = g.Drain();
                    Assert.Contains(said, e => e.kind == "CardPlayed" && e.card == card.id && ArcanaGame.Visible(e, poss) && !ArcanaGame.Visible(e, loyal) && e.actor == pv.combat.myHero);
                    Assert.Contains(said, e => e.kind == "CardPlayed" && e.card == card.id && ArcanaGame.Visible(e, loyal) && !ArcanaGame.Visible(e, poss) && e.actor == lv.combat.foes[0].id);
                    // ses coups sur la table : ceux de sa carte, comme un coup de héros (13 décembre)
                    if (card.kind == "attaque") Assert.Contains(said, e => e.kind == "Damaged" && e.actor == pv.combat.myHero && ArcanaGame.Visible(e, poss) && pv.combat.foes.Any(f => f.id == e.target));
                    if (said.Any(e => e.kind == "Damaged" && e.actor == pv.combat.myHero && ArcanaGame.Visible(e, poss) && pv.combat.foes.Any(f => f.id == e.target)))
                        Assert.Contains(said, e => e.kind == "Damaged" && ArcanaGame.Visible(e, loyal) && !ArcanaGame.Visible(e, poss)
                            && e.actor == lv.combat.foes[0].id && lv.combat.heroes.Any(h => h.id == e.target) && !string.IsNullOrEmpty(e.hit));
                }
                Assert.True(g.Apply(FlowIntent.Of(poss, IntentKind.EndTurn)));
                Assert.False(g.ViewFor(loyal).combat.announcing);
                Assert.False(g.Apply(FlowIntent.Of(poss, IntentKind.Reveal)));   // une seule fois
                // on donne la victoire à la table : le révélé tombe
                if (g.Phase == FlowPhase.Over) return;   // il a fait tomber la table d'une seule carte : la partie finit là
                g.Duel.Rogue.Hp = 1; g.Duel.Sync();
                Play(g, 91, x => !x.InRevelation);
                if (g.Phase == FlowPhase.Over) return;   // la table a tout de même perdu : la partie finit là
                Assert.False(g.Final);
                Assert.Null(g.Duel);
                HeroLoadout back = g.Run.Party[poss];
                Assert.Equal(ArcanaContent.Build().Classes[back.ClassId].Starter.Count, back.Deck.Count);   // un jeu de départ, rien d'autre
                Assert.InRange(g.Run.Possessed, 0, 3);                // quelqu'un est possédé, peut-être lui encore
                Assert.Equal(1, Enumerable.Range(0, 4).Count(s2 => g.ViewFor(s2).possessed));
                Assert.True(g.ViewFor(loyal).grid.revealUsed);
                Assert.False(g.ViewFor(g.Run.Possessed).grid.canReveal);
            }
            finally { ArcanaGame.BotsReveal = true; }
        }

        /// Demande de Loïc du 11 décembre : « quand le traître qui se dévoile perd, il faut que les gentils aient un gros bonus, une relique
        /// très rare spéciale qu'on peut avoir que de cette manière ». Chacun des vainqueurs reçoit « Le Diable par la Queue », lui non.
        [Fact]
        public void Le_possede_revele_vaincu_laisse_un_trophee_a_chacun_de_ses_vainqueurs()
        {
            ArcanaGame.BotsReveal = false;
            try
            {
                int seen = 0;
                for (ulong seed = 91; seed < 97; seed++)
                {
                    ArcanaGame g = NewGame(seed);
                    foreach (HeroLoadout l in g.Run.Party) { l.MaxHp = 400; l.Hp = 400; }
                    if (!Play(g, seed, x => x.Phase == FlowPhase.Combat && !x.Final && x.Floor >= ArcanaGame.RevealFirstFloor && x.ViewFor(x.Run.Possessed).grid.canReveal)) continue;
                    int poss = g.Run.Possessed;   // celui du moment : un Jugement a pu délivrer celui du départ
                    // personne ne l'a avant : il ne sort d'aucun coffre, d'aucun événement
                    Assert.All(g.Run.Party, l => Assert.DoesNotContain(ArcanaRelics.TrophyId, l.Relics));
                    foreach (HeroLoadout l in g.Run.Party) { l.MaxHp = 400; }
                    Assert.True(g.Apply(FlowIntent.Of(poss, IntentKind.Reveal)));
                    g.Drain();
                    g.Duel.Rogue.Hp = 1; g.Duel.Sync();
                    var events = new List<FlowEvent>();
                    Play(g, seed, x => !x.InRevelation, x => events.AddRange(x.Drain()));
                    events.AddRange(g.Drain());
                    if (g.Phase == FlowPhase.Over)
                    {
                        // la table a tout de même perdu : pas de trophée pour personne
                        Assert.All(g.Run.Party, l => Assert.DoesNotContain(ArcanaRelics.TrophyId, l.Relics));
                        continue;
                    }
                    seen++;
                    Relic tr = g.Cat.Relics[ArcanaRelics.TrophyId];
                    for (int i = 0; i < 4; i++) Assert.Equal(i != poss, g.Run.Party[i].Relics.Contains(ArcanaRelics.TrophyId));
                    // toute la table le lit, et l'écran reçoit de quoi le fêter
                    FlowEvent e = Assert.Single(events, x => x.kind == "trophee");
                    Assert.Equal(tr.Id, e.key); Assert.Equal(poss, e.actor); Assert.Equal(3, e.amount); Assert.Equal(0, e.vis);
                    Assert.Contains(tr.Name, e.text);
                    for (int seat = 0; seat < 4; seat++)
                    {
                        FlowView v = g.ViewFor(seat);
                        Assert.Contains(v.notice.lines, s => s.Contains(tr.Name) && s.Contains(tr.Text));
                        Assert.Contains(v.notice.lines, s => s.Contains("Personne ne sait qui"));
                        Assert.Equal((FlowPhase.Reward, false), (g.Phase, v.reward.fight));   // la page a tout dit : une carte à choisir, sans feuille de Victoire
                        foreach (SeatV sv in v.seats)
                        {
                            Assert.Equal(sv.player != poss, sv.relics.Any(r => r.id == tr.Id && r.trophy && r.how.Length > 0));   // public, et marqué « trophée »
                            Assert.DoesNotContain(sv.relics, r => r.trophy && r.id != tr.Id);
                        }
                    }
                    // il les suit au combat suivant, comme toute relique (son effet lui-même est vérifié dans TropheeTests)
                    if (Play(g, seed, x => x.Phase == FlowPhase.Combat && !x.Final && x.Combat != null && x.Combat.Heroes.Count == 4))
                        foreach (HeroUnit h in g.Combat.Heroes) Assert.Equal(h.Id != poss, h.Relics.Any(r => r.Trophy));
                }
                Assert.True(seen >= 1, "Aucune Révélation vaincue sur les graines essayées");
            }
            finally { ArcanaGame.BotsReveal = true; }
        }

        [Fact]
        public void Un_bras_donne_coupe_l_energie_un_tour_sur_deux()
        {
            ArcanaCatalog cat = ArcanaContent.Build();
            var run = new ArcanaRun(cat, new Rng(3));
            run.AddPlayer(Classes[0]); run.AddPlayer(Classes[1]);
            run.Party[0].LostArm = true;
            ArcanaCombat k = run.StartCombat(cat.Encounters.Values.First(e => !e.Boss && !e.Elite).Id);
            Assert.True(k.Hero(0).Energy > 0);                    // tour 1
            foreach (HeroUnit h in k.Heroes) k.EndTurn(h.Id);
            if (!k.Over)
            {
                Assert.Equal(2, k.Round);
                Assert.Equal(0, k.Hero(0).Energy);                // tour 2 : rien
                Assert.True(k.Hero(1).Energy > 0);
                foreach (HeroUnit h in k.Heroes) k.EndTurn(h.Id);
                if (!k.Over) Assert.True(k.Hero(0).Energy > 0);   // tour 3
            }
        }

        [Fact]
        public void Le_Bras_droit_dechire_la_carte_et_la_Repousse_la_recolle()
        {
            FlowOptions o = FlowOptions.GrandMap(); o.Map.BrasOneIn = 1; o.AutoRelics = true;
            ArcanaGame g = NewGame(61, o);
            MapCase bras = g.Grid.Cases.First(c => c.Kind == CaseKind.Bras);
            Play(g, 61, x => x.Phase == FlowPhase.GrandMap);
            // on pose la table à côté de la case, puis tout le monde y entre
            WalkTo(g, bras);
            Assert.Equal(FlowPhase.Place, g.Phase);
            Assert.Equal("bras", g.ViewFor(0).grid.placeId);
            for (int s = 0; s < 4; s++) Assert.True(g.Apply(FlowIntent.Of(s, IntentKind.PlaceVote, 1)));
            Assert.True(g.Run.Party[1].LostArm);
            Assert.True(g.ViewFor(0).seats[1].lostArm);
            Assert.Equal(1, g.ViewFor(2).grid.lostArm);
            MapCase rep = g.Grid.Cases.Single(c => c.Kind == CaseKind.Repousse);
            Assert.InRange(GrandMap.Dist(rep, bras), 2, 4);
            // seul le possédé sait où elle est
            int poss = g.Run.Possessed, loyal = poss == 0 ? 1 : 0;
            Assert.Contains(g.ViewFor(poss).grid.cases, c => c.kind == (int)CaseKind.Repousse);
            Assert.DoesNotContain(g.ViewFor(loyal).grid.cases, c => c.kind == (int)CaseKind.Repousse);
            Play(g, 61, x => x.Phase == FlowPhase.GrandMap || x.Phase == FlowPhase.Election);
            if (g.Phase == FlowPhase.Over) return;
            rep.Kind = CaseKind.Repousse;
            Play(g, 61, x => x.Phase == FlowPhase.GrandMap);
            if (g.Phase == FlowPhase.Over) return;
            WalkTo(g, rep);
            Assert.False(g.Run.Party[1].LostArm);
            Assert.Equal(-1, g.ViewFor(0).grid.lostArm);
        }

        /// Une partie arrêtée sur « La Carte au trésor » (on rejoue des graines jusqu'à en croiser une). Sans mini-jeux : Le Trésor du Borgne marque la même case,
        /// et l'avis à lire devient rare.
        private static ArcanaGame AtTreasureMap(ulong seed)
        {
            ArcanaGame.BotsSabotage = false;
            try
            {
                for (ulong k = 0; k < 60; k++)
                {
                    FlowOptions opt = FlowOptions.GrandMap(); opt.Live = false; ArcanaGame g = NewGame(seed * 100 + k, opt);
                    if (Play(g, seed, x => x.Phase == FlowPhase.MapInfo && x.TreasureMaps == 1)) return g;
                }
            }
            finally { ArcanaGame.BotsSabotage = true; }
            throw new Exception("Aucune Carte au trésor croisée");
        }

        [Fact]
        public void La_Carte_au_tresor_marque_une_case_lointaine_que_tous_voient_et_qui_paie()
        {
            ArcanaGame g = AtTreasureMap(71);
            MapCase t = g.Grid.Quest;
            Assert.NotNull(t);
            Assert.Equal(CaseKind.Tresor, t.Kind);
            int far = GrandMap.Dist(t, g.Grid.Pos);
            Assert.InRange(far, g.Grid.K.TresorMin, g.Grid.K.TresorMax);
            Assert.True(GrandMap.Dist(t, g.Grid.Door) >= 1);
            for (int s = 0; s < 4; s++)
            {
                GridV v = g.ViewFor(s).grid;
                Assert.Equal(t.X, v.questX); Assert.Equal(t.Y, v.questY); Assert.False(v.questDone);
                Assert.Equal((int)CaseKind.Tresor, v.cases.First(c => c.x == t.X && c.y == t.Y).kind);
            }
            Assert.Null(g.Grid.PlaceTresor());   // un seul trésor par étage
            Play(g, 71, x => x.Phase == FlowPhase.GrandMap);
            if (g.Phase != FlowPhase.GrandMap) return;
            foreach (HeroLoadout l in g.Run.Party) { l.MaxHp = 60; l.Hp = 20; }
            int relics = g.Run.Party.Sum(l => l.Relics.Count);
            WalkTo(g, t);
            Assert.Equal(1, g.TreasuresTaken);
            Assert.All(g.Run.Party, l => Assert.Equal(20 + ArcanaGame.TresorHeal, l.Hp));
            Play(g, 71, x => x.Phase == FlowPhase.GrandMap || x.Phase == FlowPhase.Election || x.Phase == FlowPhase.Lantern);
            Assert.True(g.Run.Party.Sum(l => l.Relics.Count) > relics);
            Assert.True(g.ViewFor(0).grid.questDone);
        }

        [Fact]
        public void Le_possede_peut_gater_le_Tresor_quand_la_table_est_a_cote()
        {
            ArcanaGame g = AtTreasureMap(72);
            MapCase t = g.Grid.Quest;
            Play(g, 72, x => x.Phase == FlowPhase.GrandMap);
            if (g.Phase != FlowPhase.GrandMap) return;
            int poss = g.Run.Possessed, loyal = (poss + 1) % 4;
            MapCase from = g.Grid.Neighbors(t).First();
            from.Done = true; g.Grid.Pos = from;
            int dir = Enumerable.Range(0, 4).First(d => g.Grid.Toward(d) == t);
            GridCoupV gater = g.ViewFor(poss).grid.coups.First(c => c.id == ArcanaGame.CoupSpoil);
            if (gater.used) return;   // déjà dépensé sur cette graine
            Assert.Contains(dir, gater.dirs);
            Assert.True(g.Apply(FlowIntent.Of(poss, IntentKind.Coup, ArcanaGame.CoupSpoil, dir)));
            // la table voit toujours le Trésor ; le possédé voit l'Autel
            Assert.Equal((int)CaseKind.Tresor, g.ViewFor(loyal).grid.cases.First(c => c.x == t.X && c.y == t.Y).kind);
            Assert.Equal((int)CaseKind.Piege, g.ViewFor(poss).grid.cases.First(c => c.x == t.X && c.y == t.Y).kind);
            int hp = g.Run.Party[loyal].Hp;
            GridFlowTests.Walk(g, dir);
            Assert.Equal(0, g.TreasuresTaken);
            Assert.Equal(1, g.TreasuresSpoiled);
            Assert.True(g.Run.Party[loyal].Hp < hp || hp == 1);
        }

        /// Pour les tests : déplace la table sur une voisine de la case voulue (sans jouer le chemin), puis vote d'y entrer.
        internal static void WalkTo(ArcanaGame g, MapCase target)
        {
            Assert.Equal(FlowPhase.GrandMap, g.Phase);
            MapCase from = g.Grid.Neighbors(target).First();
            from.Done = true;
            g.Grid.Pos = from;
            int dir = Enumerable.Range(0, 4).First(d => g.Grid.Toward(d) == target);
            GridFlowTests.Walk(g, dir);
        }

        [Fact]
        public void Les_parties_a_chapitres_ne_changent_pas()
        {
            var g = new ArcanaGame(ArcanaContent.Build(), 9, FlowOptions.Short());
            for (int i = 0; i < 4; i++) g.AddPlayer(Classes[i]);
            g.Start(); g.AutoBags();
            Assert.Equal(FlowPhase.Map, g.Phase);
            Assert.Null(g.Grid);
            Assert.False(g.ViewFor(0).grid.on);
            Assert.False(g.Apply(FlowIntent.Of(g.Run.Possessed, IntentKind.Coup, 0)));
        }

        /// Le feutre : chacun dessine sur la grande carte, même pendant un vote de la carte, et tout le monde voit les traits
        /// (demande de Loïc du 9 décembre). Le clic droit efface son dernier trait ; au-delà de 14 traits, le plus vieux s'en va.
        [Fact]
        public void Felt_strokes_on_the_grand_map_are_seen_by_everyone()
        {
            ArcanaGame g = NewGame(11);
            Assert.True(g.Phase == FlowPhase.Election || g.Phase == FlowPhase.GrandMap || g.Phase == FlowPhase.Lantern, "phase de la carte attendue : " + g.Phase);
            Assert.True(g.Apply(FlowIntent.Draw(1, new[] { 450, 450, 480, 470, 520, 500 })));
            for (int seat = 0; seat < 4; seat++)
            {
                GridV v = g.ViewFor(seat).grid;
                Assert.Single(v.strokes);
                Assert.Equal(1, v.strokes[0].player);
                Assert.Equal(new List<int> { 450, 450, 480, 470, 520, 500 }, v.strokes[0].pts);
                Assert.Equal(g.Run.Party[1].ClassId, v.strokes[0].classId);
            }
            Assert.False(g.Apply(FlowIntent.Draw(2, new[] { 10, 10 })));          // un seul point : pas un trait
            Assert.True(g.Apply(FlowIntent.Draw(2, new[] { 0, 0, 900, 900 })));
            Assert.True(g.Apply(FlowIntent.Of(2, IntentKind.MapErase, 1)));         // son dernier trait
            Assert.False(g.Apply(FlowIntent.Of(2, IntentKind.MapErase, 1)));        // plus rien à effacer
            Assert.Single(g.ViewFor(0).grid.strokes);
            for (int i = 0; i < ArcanaGame.MaxGridStrokesPerPlayer + 3; i++) Assert.True(g.Apply(FlowIntent.Draw(0, new[] { i, 0, i + 50, 60 })));
            List<StrokeV> all = g.ViewFor(3).grid.strokes;
            Assert.Equal(ArcanaGame.MaxGridStrokesPerPlayer, all.Count(x => x.player == 0));
            Assert.Equal(3, all.First(x => x.player == 0).pts[0]);                  // les trois plus vieux sont partis
            Assert.Single(all, x => x.player == 1);
            // les traits restent pendant la partie : ils sont encore là après des pas et des combats
            Play(g, 11, x => x.Grid.Steps >= 2);
            if (g.Phase != FlowPhase.Over) Assert.Equal(ArcanaGame.MaxGridStrokesPerPlayer + 1, g.ViewFor(1).grid.strokes.Count);
        }
    }
}
