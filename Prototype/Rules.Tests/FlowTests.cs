using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;
using ChapterDef = Deck.Rules.Flow.ChapterDef;
using NodeKind = Deck.Rules.Flow.NodeKind;

namespace Deck.FlowTests
{
    public class FlowTests
    {
        private static readonly string[] Classes = { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent };

        /// Catalogue aux coups d'avant le 19 décembre. Depuis, les anges frappent deux fois plus fort (Balance.FoeDamagePercent 200,
        /// demande de Loïc, sans mesure d'équilibre) et une table de robots tombe trop tôt pour les essais qui ont besoin d'une partie
        /// qui va loin (combat final, deuxième chapitre, deux mystères) : ceux-là vérifient le déroulé, pas la difficulté.
        internal static ArcanaCatalog SoftBlows()
        {
            ArcanaCatalog c = ArcanaContent.Build();
            c.Balance.FoeDamagePercent = 100;
            return c;
        }

        private static ArcanaGame NewGame(ulong seed, FlowOptions opt, int players = 4, bool softBlows = false)
        {
            var g = new ArcanaGame(softBlows ? SoftBlows() : ArcanaContent.Build(), seed, opt);
            for (int i = 0; i < players; i++) g.AddPlayer(Classes[i], "J" + (i + 1));
            g.Start();
            g.AutoBags();   // le Bagage a ses propres tests (DeckFlowTests) : ici la partie commence sur la carte
            return g;
        }

        /// Fait jouer tous les sièges par des robots jusqu'à la fin. onStep est appelé après chaque geste.
        private static void PlayOut(ArcanaGame g, ulong seed, Action<ArcanaGame> onStep = null, int maxSteps = 400000, Func<FlowView, FlowIntent, FlowIntent> swap = null)
        {
            var rng = new Rng(seed * 7919 + 1);
            int steps = 0;
            var last = new Queue<string>();
            while (g.Phase != FlowPhase.Over)
            {
                bool moved = false;
                for (int seat = 0; seat < g.Run.Party.Count && g.Phase != FlowPhase.Over; seat++)
                {
                    FlowView seen = g.ViewFor(seat);
                    FlowIntent it = FlowBot.Act(seen, rng);
                    if (swap != null) it = swap(seen, it);
                    if (it == null) { last.Enqueue(seat + ":rien"); if (last.Count > 24) last.Dequeue(); continue; }
                    bool ok = g.Apply(it);
                    if (!ok && g.Phase == FlowPhase.Combat)
                        ok = g.Apply(FlowIntent.Of(seat, it.Kind == IntentKind.BossPlay ? IntentKind.BossCommit : IntentKind.EndTurn));
                    if (!ok && g.Phase == FlowPhase.Hotel) ok = g.Apply(FlowIntent.Of(seat, IntentKind.HotelReady));
                    moved |= ok;
                    onStep?.Invoke(g);
                    last.Enqueue(seat + ":" + it.Kind + "(" + it.a + "," + it.b + ")" + (ok ? "" : "!"));
                    if (last.Count > 24) last.Dequeue();
                    Assert.True(++steps < maxSteps, "Partie trop longue (" + g.Phase + ", chapitre " + g.ChapterOrder + (g.Combat != null ? ", manche " + g.Combat.Round : "") + ") : " + string.Join(" ", last));
                }
                Assert.True(moved || g.Phase == FlowPhase.Over, "Partie bloquée en phase " + g.Phase + ", chapitre " + g.ChapterOrder + " : " + string.Join(" ", last) + (g.Combat == null ? "" : " | ennemis " + string.Join(",", g.Combat.Foes.Select(f => f.Hp + (f.Alive ? "" : "x"))) + " | héros " + string.Join(",", g.Combat.Heroes.Select(h => h.Hp + (h.Alive ? "" : "x") + (h.Ended ? "f" : "") + " e" + h.Energy + " m" + h.Hand.Count))));
            }
        }

        [Fact]
        public void Le_deck_montre_ce_que_devient_une_carte_amelioree()
        {
            ArcanaGame g = NewGame(11, FlowOptions.Short());
            FlowView v = g.ViewFor(0);
            Assert.NotEmpty(v.deck);
            Assert.Contains(v.deck, c => c.upgradable);
            foreach (CardV c in v.deck.Where(c => c.upgradable))
            {
                Assert.EndsWith("+", c.upName);
                Assert.False(string.IsNullOrEmpty(c.upText));
                Assert.True(c.upText != c.text || c.upCost < c.cost, c.name + " : l'amélioration ne change rien à l'écran");
            }
        }

        [Fact]
        public void La_fin_de_partie_distribue_les_memes_distinctions_a_tous()
        {
            ArcanaGame g = NewGame(23, FlowOptions.Short());
            PlayOut(g, 23);
            FlowView a = g.ViewFor(0), b = g.ViewFor(3);
            Assert.NotEmpty(a.over.awards);
            Assert.Contains(a.over.awards, x => x.key == "main_lourde");
            Assert.Equal(a.over.awards.Select(x => x.key + x.text), b.over.awards.Select(x => x.key + x.text));
            foreach (AwardV x in a.over.awards)
                foreach (string mot in new[] { "humain", "homme", "femme", "gens" })
                    Assert.DoesNotContain(mot, (x.title + " " + x.text).ToLowerInvariant());
        }

        [Fact]
        public void Au_combat_chacun_voit_l_energie_des_autres()
        {
            ArcanaGame g = NewGame(33, FlowOptions.Short());
            bool seen = false;
            PlayOut(g, 33, x =>
            {
                if (seen || x.Phase != FlowPhase.Combat) return;
                FlowView a = x.ViewFor(0), b = x.ViewFor(1);
                if (a.combat == null || a.combat.iAmBoss || b.combat.iAmBoss || a.combat.myHero < 0 || b.combat.myHero < 0) return;
                seen = true;
                // la vue du siège 1 donne au héros du siège 0 la même énergie que celle que le siège 0 lit chez lui
                Assert.Equal(a.combat.energy, b.combat.heroes.First(h => h.id == a.combat.myHero).energy);
                Assert.Equal(a.combat.heroes.Select(h => h.id + ":" + h.energy), b.combat.heroes.Select(h => h.id + ":" + h.energy));
            });
            Assert.True(seen);
        }

        [Fact]
        public void Chacun_trace_sur_la_carte_a_sa_couleur_et_tous_le_voient()
        {
            ArcanaGame g = NewGame(31, FlowOptions.Short());
            Assert.False(g.Apply(FlowIntent.Draw(0, null)));
            Assert.False(g.Apply(FlowIntent.Draw(0, new[] { 10, 10 })));
            Assert.True(g.Apply(FlowIntent.Draw(0, new[] { 100, 100, 200, 220, 300, 250 })));
            for (int seat = 0; seat < 4; seat++)
            {
                StrokeV st = Assert.Single(g.ViewFor(seat).map.strokes);
                Assert.Equal(0, st.player);
                Assert.Equal(Classes[0], st.classId);
                Assert.Equal(new[] { 100, 100, 200, 220, 300, 250 }, st.pts);
            }
            // un tracé trop long est allégé, les deux bouts gardés ; un point hors de l'écran est ramené au bord
            var big = new int[400];
            for (int i = 0; i < 200; i++) { big[i * 2] = i * 20; big[i * 2 + 1] = 500; }
            Assert.True(g.Apply(FlowIntent.Draw(1, big)));
            StrokeV longOne = g.ViewFor(2).map.strokes.Single(x => x.player == 1);
            Assert.Equal(ArcanaGame.MaxStrokePoints * 2, longOne.pts.Count);
            Assert.Equal(0, longOne.pts[0]);
            Assert.Equal(1920, longOne.pts[longOne.pts.Count - 2]);
            // pas plus de MaxStrokesPerPlayer tracés par joueur : les plus vieux partent
            for (int i = 0; i < ArcanaGame.MaxStrokesPerPlayer + 3; i++) Assert.True(g.Apply(FlowIntent.Draw(2, new[] { i, i, i + 50, i + 50 })));
            List<StrokeV> third = g.ViewFor(0).map.strokes.Where(x => x.player == 2).ToList();
            Assert.Equal(ArcanaGame.MaxStrokesPerPlayer, third.Count);
            Assert.Equal(3, third[0].pts[0]);
            // on n'efface que les siens : le dernier, ou tous
            Assert.True(g.Apply(FlowIntent.Of(2, IntentKind.MapErase, 1)));
            Assert.Equal(ArcanaGame.MaxStrokesPerPlayer - 1, g.ViewFor(0).map.strokes.Count(x => x.player == 2));
            Assert.True(g.Apply(FlowIntent.Of(2, IntentKind.MapErase)));
            Assert.DoesNotContain(g.ViewFor(0).map.strokes, x => x.player == 2);
            Assert.False(g.Apply(FlowIntent.Of(3, IntentKind.MapErase)));
            Assert.Single(g.ViewFor(3).map.strokes, x => x.player == 0);
        }

        [Fact]
        public void Les_traces_partent_avec_la_carte_du_chapitre_et_les_robots_tracent_leur_plan()
        {
            bool reached = false;
            for (ulong seed = 1; seed <= 12 && !reached; seed++)
            {
                ArcanaGame g = NewGame(seed, FlowOptions.Short(), softBlows: true);
                Assert.True(g.Apply(FlowIntent.Draw(0, new[] { 7, 7, 90, 90 })));
                bool botDrew = false;
                PlayOut(g, seed, x =>
                {
                    List<StrokeV> all = x.ViewFor(1).map.strokes;
                    if (all.Any(st => st.player != 0)) botDrew = true;
                    if (x.ChapterOrder == 0) Assert.Contains(all, st => st.player == 0 && st.pts[0] == 7);
                    else { reached = true; Assert.DoesNotContain(all, st => st.player == 0); }
                },
                // le siège 0 vote sans tracer ni effacer : son trait à lui doit tenir tout le chapitre
                swap: (v, it) => v.player == 0 && it != null && (it.Kind == IntentKind.MapDraw || it.Kind == IntentKind.MapErase) ? FlowIntent.Of(0, IntentKind.VotePath, 0) : it);
                Assert.True(botDrew, "Aucun robot n'a tracé son plan (graine " + seed + ")");
            }
            Assert.True(reached, "Aucune partie n'a atteint le deuxième chapitre");
        }

        [Fact]
        public void Le_fez_sort_une_seule_fois_et_son_porteur_est_public()
        {
            // Les combats sont durs : toutes les parties de robots n'arrivent pas jusqu'à deux mystères. On ne compte que celles qui y arrivent.
            // 60 parties et pas 24 : avec 24, le tirage des graines faisait passer la moitié juste au-dessus ou juste en dessous (9 sur 22 après la Saisie tout de suite).
            int seen = 0, games = 60, eligible = 0;
            for (ulong seed = 1; seed <= (ulong)games; seed++)
            {
                ArcanaGame g = NewGame(seed, FlowOptions.Short(), softBlows: true);
                int offered = 0; bool wasFez = false; int wearer = -1; int mysteries = 0; string lastEvt = null;
                var whispers = new List<FlowEvent>();
                PlayOut(g, seed, x =>
                {
                    FlowView a = x.ViewFor(0);
                    foreach (FlowEvent e in x.Drain())
                        if (e.kind == "souffle") { Assert.Equal(1, e.vis); Assert.Equal(x.Run.Fez, e.forPlayer); whispers.Add(e); }
                    // L'Enlèvement prend la place d'un mystère sans passer par le tirage : il ne compte pas comme une occasion pour le Fez
                    string evt = x.Phase == FlowPhase.Event && !a.evt.beforeCombat && !a.evt.secretZone && a.evt.id != ArcanaGame.AbductionId ? a.evt.id : null;
                    if (evt != null && evt != lastEvt) mysteries++;
                    lastEvt = evt;
                    bool isFez = x.Phase == FlowPhase.Event && a.evt.id == "fez";
                    if (isFez && !wasFez) offered++;
                    wasFez = isFez;
                    if (a.fez >= 0)
                    {
                        // une fois posé, il ne bouge plus, et tout le monde voit la même tête
                        if (wearer < 0) wearer = a.fez;
                        Assert.Equal(wearer, a.fez);
                        for (int s = 1; s < x.Run.Party.Count; s++) Assert.Equal(a.fez, x.ViewFor(s).fez);
                        Assert.True(a.seats[a.fez].fez);
                        Assert.Equal(1, a.seats.Count(s => s.fez));
                    }
                });
                Assert.True(offered <= 1, "Le Fez est sorti " + offered + " fois dans la même partie (graine " + seed + ")");
                if (mysteries >= 2) { eligible++; if (offered == 1) seen++; }
                // le porteur, et lui seul, reçoit une phrase quand on le coiffe (et une autre si la possession lui retombe dessus)
                if (wearer >= 0) Assert.NotEmpty(whispers);
                else Assert.Empty(whispers);
            }
            Assert.True(eligible >= 6, "Trop peu de parties courtes atteignent deux mystères : " + eligible + " sur " + games);
            // Un tiers et plus la moitié : sur 300 parties courtes le Fez sort dans 51 à 62 % de celles qui voient deux mystères (99 sur 193
            // après le rééquilibrage du Crapaud du 18 décembre, 115 sur 185 avant), et sur 60 parties le tirage tombait d'un côté ou de
            // l'autre de la moitié à chaque retouche de l'équilibre (15 sur 37 ce jour-là) sans que rien n'ait changé pour le Fez.
            Assert.True(seen * 3 >= eligible, "Le Fez ne sort que dans " + seen + " parties courtes sur " + eligible + " qui ont vu au moins deux mystères");
        }

        [Fact]
        public void L_ecran_des_souvenirs_porte_le_recapitulatif_du_combat()
        {
            ArcanaGame g = NewGame(31, FlowOptions.Short());
            bool seen = false;
            PlayOut(g, 31, x =>
            {
                if (seen || x.Phase != FlowPhase.Reward) return;
                seen = true;
                FlowView a = x.ViewFor(0), b = x.ViewFor(2);
                Assert.Equal(x.Run.Party.Count, a.reward.recap.Count(r => r.key == "recap"));
                Assert.Equal(a.reward.recap.Select(r => r.key + r.player + r.amount), b.reward.recap.Select(r => r.key + r.player + r.amount));
            });
            Assert.True(seen);
        }

        [Fact]
        public void Partie_courte_va_au_bout()
        {
            for (ulong seed = 1; seed <= 25; seed++)
            {
                ArcanaGame g = NewGame(seed, FlowOptions.Short());
                PlayOut(g, seed);
                Assert.Equal(FlowPhase.Over, g.Phase);
                Assert.NotEqual(RunOutcome.None, g.Run.Outcome);
                FlowView v = g.ViewFor(0);
                Assert.Contains(v.over.winner, new[] { "restes", "melchisedech" });
                Assert.Equal(g.Run.Possessed, v.over.possessedPlayer);
            }
        }

        [Fact]
        public void Partie_complete_va_au_bout()
        {
            for (ulong seed = 1; seed <= 12; seed++)
            {
                ArcanaGame g = NewGame(seed, FlowOptions.Full());
                PlayOut(g, seed);
                Assert.Equal(FlowPhase.Over, g.Phase);
            }
        }

        [Fact]
        public void Partie_a_trois_et_a_deux_va_au_bout()
        {
            foreach (int n in new[] { 2, 3 })
            {
                ArcanaGame g = NewGame(5, FlowOptions.Short(), n);
                PlayOut(g, 5);
                Assert.Equal(FlowPhase.Over, g.Phase);
            }
        }

        [Fact]
        public void Un_loyal_ne_voit_rien_du_possede()
        {
            for (ulong seed = 1; seed <= 6; seed++)
            {
                ArcanaGame g = NewGame(seed, FlowOptions.Short());
                PlayOut(g, seed, game =>
                {
                    if (game.Phase == FlowPhase.Over) return;
                    for (int seat = 0; seat < 4; seat++)
                    {
                        FlowView v = game.ViewFor(seat);
                        bool poss = seat == game.Run.Possessed;
                        Assert.Equal(poss, v.possessed);
                        Assert.Equal(poss, v.secret.active);
                        if (poss) continue;
                        Assert.Empty(v.secret.shop);
                        Assert.Equal(0, v.secret.dime);
                        Assert.Equal("", v.secret.objectiveText);
                        Assert.Equal(0, v.combat.voices);
                        Assert.Empty(v.combat.voiceOptions);
                        Assert.False(v.evt.canExtra);
                        Assert.Equal("", v.evt.extraLabel);
                        if (!v.combat.iAmBoss) Assert.Empty(v.combat.bossHand);
                    }
                    foreach (FlowEvent e in game.Drain())
                        if (e.vis == 1) Assert.InRange(e.forPlayer, 0, 3);
                });
            }
        }

        [Fact]
        public void Au_combat_final_le_possede_tient_Melchisedech()
        {
            bool seen = false;
            for (ulong seed = 1; seed <= 40 && !seen; seed++)
            {
                ArcanaGame g = NewGame(seed, FlowOptions.Short(), softBlows: true);
                PlayOut(g, seed, game =>
                {
                    if (!game.Final || game.Phase != FlowPhase.Combat) return;
                    seen = true;
                    int boss = game.Run.Possessed;
                    for (int seat = 0; seat < 4; seat++)
                    {
                        FlowView v = game.ViewFor(seat);
                        Assert.Equal(boss, v.combat.bossPlayer);
                        Assert.Equal(seat == boss, v.combat.iAmBoss);
                        Assert.Equal(3, v.combat.heroes.Count);
                        if (seat != boss) { Assert.Empty(v.combat.bossHand); Assert.Empty(v.combat.bossNotes); }
                        else Assert.Equal(-1, v.combat.myHero);
                    }
                });
            }
            Assert.True(seen, "Aucune partie n'a atteint le combat final.");
        }

        [Fact]
        public void La_zone_secrete_reste_cachee_sans_indice()
        {
            ArcanaGame g = NewGame(3, FlowOptions.Short());
            FlowView v = g.ViewFor(0);
            Assert.False(v.map.secretRevealed);
            Assert.DoesNotContain(v.map.nodes, n => n.kind == (int)NodeKind.Secret);
            Assert.Equal(12, v.map.nodes.Count);
        }

        [Fact]
        public void Les_textes_du_jeu_evitent_les_mots_interdits()
        {
            string[] banned = { "humain", "homme", "femme", "gens" };
            var texts = new List<string>();
            foreach (ChapterDef c in FlowContent.Chapters)
            {
                texts.Add(c.Name); texts.Add(c.Subtitle); texts.Add(c.SecretName); texts.Add(c.SecretClue); texts.Add(c.SecretSign); texts.Add(c.SecretText);
                texts.AddRange(c.SecretLabels); texts.AddRange(c.SecretResults);
            }
            foreach (string t in texts)
                foreach (string b in banned)
                    Assert.DoesNotContain(b, t.ToLowerInvariant().Split(' ', '.', ',', '\'', '’', ':', ';', '«', '»'));
        }

        [Fact]
        public void Statistiques_des_robots()
        {
            foreach (bool full in new[] { false, true })
            {
                int table = 0, final = 0, n = full ? 40 : 60, chapters = 0;
                var falls = new Dictionary<string, int>();   // où la table tombe : le dernier combat commencé d'une partie perdue
                for (ulong seed = 100; seed < 100 + (ulong)n; seed++)
                {
                    ArcanaGame g = NewGame(seed, full ? FlowOptions.Full() : FlowOptions.Short());
                    bool sawFinal = false;
                    string lastFight = "";
                    PlayOut(g, seed, game => { if (game.Final) sawFinal = true; if (game.Combat != null && game.Combat.Encounter != null) lastFight = game.Combat.Encounter.Id; });
                    if (g.Run.Outcome == RunOutcome.Table) table++;
                    else { int c; falls.TryGetValue(lastFight, out c); falls[lastFight] = c + 1; }
                    if (sawFinal) final++;
                    chapters += g.ChapterOrder;
                }
                Console.WriteLine("  tombées : " + string.Join(", ", falls.OrderByDescending(f => f.Value).Take(8).Select(f => f.Key + " " + f.Value)));
                Console.WriteLine((full ? "Complète" : "Courte") + " : la table gagne " + table + "/" + n + ", combat final atteint " + final + "/" + n + ", chapitre moyen atteint " + (chapters / (double)n).ToString("0.0"));
            }
        }
    
        [Fact]
        public void Les_moments_de_ressenti_sont_publics_et_presents()
        {
            var cat = ArcanaContent.Build();
            var seen = new System.Collections.Generic.Dictionary<string, int>();
            for (int seed = 1; seed <= 6; seed++)
            {
                var g = new ArcanaGame(cat, (ulong)seed, FlowOptions.Full());
                foreach (string c in new[] { "rat", "crapaud", "hibou", "serpent" }) g.AddPlayer(c, c);
                g.Start();
                var rng = new Rng((ulong)(seed * 31));
                for (int step = 0; step < 60000 && g.Phase != FlowPhase.Over; step++)
                {
                    bool any = false;
                    for (int p = 0; p < 4; p++) { var it = FlowBot.Act(g.ViewFor(p), rng); if (it != null && g.Apply(it)) any = true; }
                    if (!any) g.AutoBoss();
                    foreach (var e in g.Drain())
                        if (e.kind == "ressenti")
                        {
                            Assert.Equal(0, e.vis);
                            Assert.False(string.IsNullOrEmpty(e.key));
                            seen[e.key] = seen.TryGetValue(e.key, out int n) ? n + 1 : 1;
                        }
                }
            }
            Assert.True(seen.ContainsKey("enchainement"));
            Assert.True(seen.ContainsKey("coup_de_grace"));
            Assert.True(seen.ContainsKey("bilan_tour"));
            Assert.True(seen.ContainsKey("degats_tour"));
            Assert.True(seen.ContainsKey("recap"));
            System.Console.WriteLine("ressenti : " + string.Join(", ", seen.Select(kv => kv.Key + " " + kv.Value)));
        }

        [Fact]
        public void Chaque_mot_cle_des_cartes_a_son_explication()
        {
            // Demande de Loïc : passer le curseur sur un terme comme « Mue » doit dire clairement ce que ça fait.
            Assert.Equal(new[] { "mue" }, FlowGlossary.In("6 dégâts. Mue."));
            Assert.Equal(new[] { "armure", "veille" }, FlowGlossary.In("8 Armure. Veille."));
            Assert.Equal(new[] { "brulure" }, FlowGlossary.In("4 dégâts. 3 Brûlures."));
            Assert.Equal(new[] { "entaille" }, FlowGlossary.In("+2 par Entaille sur la cible"));
            Assert.Contains("forge", FlowGlossary.In("L'Épée revient dans ta main. Forge 2."));
            Assert.Contains("epee", FlowGlossary.In("L'Épée revient dans ta main. Forge 2."));
            // Refonte du 10 décembre : plus de cierges ; les Copies ont leur bulle.
            Assert.Contains("copie", FlowGlossary.In("Fais une Copie d'une carte de ta main. Pioche 1."));
            Assert.Empty(FlowGlossary.In("6 dégâts, 2 fois."));
            foreach (KeywordV k in FlowGlossary.All)
            {
                Assert.False(string.IsNullOrWhiteSpace(k.text), k.id);
                Assert.True(k.text.Length <= 260, k.id + " : explication trop longue pour une bulle");
                foreach (string banni in new[] { "humain", "homme", "femme", "gens" }) Assert.DoesNotContain(banni, k.text.ToLowerInvariant());
            }
            // Tous les mots à majuscule qui terminent une phrase de carte (« Mue. », « Veille. », « Ruse. », « Éphémère. ») sont connus.
            ArcanaCatalog cat = ArcanaContent.Build();
            foreach (ArcanaCard c in cat.Cards.Values)
            {
                string t = c.Text ?? "";
                foreach (string mot in new[] { "Mue", "Veille", "Ruse", "Éphémère", "Injouable" })
                    if (t.Contains(mot + ".")) Assert.Contains(FlowGlossary.In(t), id => FlowGlossary.Get(id).name == mot);
                Assert.True(FlowGlossary.For(t).Count <= 4);
            }
        }

        [Fact]
        public void Un_seul_tribunal_par_partie_a_la_moitie_du_jeu()
        {
            // Consigne de Loïc du 7 décembre : un seul tribunal par partie, à la moitié du jeu.
            int most = 0, held = 0;
            for (ulong seed = 1; seed <= 12; seed++)
            {
                foreach (FlowOptions opt in new[] { FlowOptions.Short(), FlowOptions.Full() })
                {
                    opt.Clues = false;
                    ArcanaGame g = NewGame(seed, opt);
                    int tribunals = 0; bool was = false; int chapterAt = -1;
                    PlayOut(g, seed, x =>
                    {
                        bool now = x.Phase == FlowPhase.Tribunal;
                        if (now && !was) { tribunals++; chapterAt = x.ChapterOrder; }
                        was = now;
                    });
                    Assert.True(tribunals <= 1, "Deux tribunaux dans la même partie (graine " + seed + ")");
                    if (tribunals == 1) { held++; Assert.Equal((opt.Chapters.Count - 2) / 2, chapterAt); }
                    most = Math.Max(most, tribunals);
                }
            }
            Assert.True(held > 0, "Aucune partie de robots n'est arrivée jusqu'au tribunal");
        }

        [Fact]
        public void Les_reliques_viennent_des_evenements_et_se_voient_sur_chaque_joueur()
        {
            // Le coffre, l'insigne, Le Pari : les nouveaux événements vont au bout, et ce que chacun porte est public.
            bool chest = false, insigne = false, wager = false, worn = false, rules = false;
            for (ulong seed = 1; seed <= 40 && !(chest && insigne && wager && worn && rules); seed++)
            {
                ArcanaGame g = NewGame(seed, FlowOptions.Full());
                PlayOut(g, seed, x =>
                {
                    FlowView a = x.ViewFor(0);
                    if (x.Phase == FlowPhase.Event)
                    {
                        if (a.evt.stage == 2) { chest = true; Assert.Equal(x.Run.Party.Count, a.evt.relics.Count); }
                        if (a.evt.stage == 3) { insigne = true; Assert.True(a.evt.relicFor >= 0); Assert.NotEmpty(a.evt.relics); }
                        if (a.evt.beforeCombat) wager = true;
                        if (a.evt.rules.Length > 0) rules = true;
                        // le possédé seul voit qu'il peut gâcher
                        for (int s = 0; s < x.Run.Party.Count; s++) if (s != x.Run.Possessed) Assert.False(x.ViewFor(s).evt.canSpoil);
                    }
                    if (a.seats.Any(s => s.relics.Count > 0))
                    {
                        worn = true;
                        for (int s = 1; s < x.Run.Party.Count; s++)
                            Assert.Equal(a.seats.Select(q => q.relics.Count), x.ViewFor(s).seats.Select(q => q.relics.Count));
                    }
                });
            }
            Assert.True(chest, "Aucun coffre ouvert en 40 parties");
            Assert.True(insigne, "Aucune insigne proposée en 40 parties");
            Assert.True(wager, "Le Pari n'a jamais été proposé");
            Assert.True(worn, "Personne ne porte de relique");
            Assert.True(rules, "Aucun événement n'affiche sa règle en clair");
        }

        [Fact]
        public void Les_fioles_se_trouvent_se_voient_se_boivent_et_se_vendent()
        {
            // Les fioles : trouvées après un combat, visibles de toute la table, utilisées en combat, vendues au comptoir.
            bool found = false, used = false, sold = false, bought = false, inFight = false;
            for (ulong seed = 1; seed <= 30 && !(found && used && sold && bought && inFight); seed++)
            {
                ArcanaGame g = NewGame(seed, FlowOptions.Full());
                PlayOut(g, seed, x =>
                {
                    FlowView a = x.ViewFor(0);
                    if (a.seats.Any(s => s.fioles.Count > 0))
                    {
                        found = true;
                        string mine = string.Join("|", a.seats.Select(q => string.Join(",", q.fioles.Select(f => f.id))));
                        for (int s = 1; s < x.Run.Party.Count; s++)
                            Assert.Equal(mine, string.Join("|", x.ViewFor(s).seats.Select(q => string.Join(",", q.fioles.Select(f => f.id)))));
                        foreach (SeatV s in a.seats)
                        {
                            Assert.True(s.fioles.Count <= s.fioleSlots, "Trop de fioles en poche");
                            foreach (FioleV f in s.fioles) { Assert.False(string.IsNullOrEmpty(f.name)); Assert.False(string.IsNullOrEmpty(f.text)); }
                        }
                    }
                    if (x.Phase == FlowPhase.Combat && x.Combat != null)
                    {
                        if (x.Combat.FiolesUsed.Count > 0) used = true;
                        if (a.combat.heroes.Any(h => h.fioles.Count > 0)) inFight = true;
                        // pendant le combat, la poche affichée suit le héros (une fiole bue disparaît tout de suite)
                        foreach (HeroV h in a.combat.heroes)
                            if (h.player >= 0) Assert.Equal(h.fioles.Count, a.seats[h.player].fioles.Count);
                    }
                    if (x.Phase == FlowPhase.Hotel)
                        for (int s = 0; s < x.Run.Party.Count; s++)
                        {
                            HotelV h = x.ViewFor(s).hotel;
                            if (h.shop.Any(i => i.kind == "fiole")) sold = true;
                            if (h.shop.Any(i => i.kind == "fiole" && i.sold)) bought = true;
                        }
                });
            }
            Assert.True(found, "Personne n'a trouvé de fiole en 30 parties");
            Assert.True(inFight, "Les fioles ne se voient pas pendant le combat");
            Assert.True(used, "Aucune fiole utilisée en combat");
            Assert.True(sold, "Le Colporteur ne vend pas de fiole");
            Assert.True(bought, "Aucune fiole achetée");
        }

        [Fact]
        public void Mes_piles_se_consultent_pendant_le_combat_sans_donner_l_ordre_de_la_pioche()
        {
            bool seenDiscard = false, seenDraw = false;
            ArcanaGame g = NewGame(3, FlowOptions.Short());
            PlayOut(g, 3, x =>
            {
                if (x.Phase != FlowPhase.Combat || x.Combat == null || x.Combat.Over) return;
                for (int s = 0; s < x.Run.Party.Count; s++)
                {
                    FlowView v = x.ViewFor(s);
                    HeroV me = v.combat.heroes.FirstOrDefault(h => h.id == v.combat.myHero);
                    if (me == null) continue;
                    Assert.Equal(me.drawCount, v.combat.drawPile.Count);
                    Assert.Equal(me.discardCount, v.combat.discardPile.Count);
                    Assert.Equal(me.exhaustCount, v.combat.exhaustPile.Count);
                    List<string> names = v.combat.drawPile.Select(c => c.name).ToList();
                    Assert.Equal(names.OrderBy(n => n, StringComparer.Ordinal), names);
                    if (v.combat.discardPile.Count > 0) seenDiscard = true;
                    if (v.combat.drawPile.Count > 0) seenDraw = true;
                }
            });
            Assert.True(seenDiscard && seenDraw);
        }

        [Fact]
        public void Chaque_ange_a_son_coup()
        {
            // Loïc, 24 décembre : « l'épouvantail met des coups de main, il devrait mettre un truc particulier par rapport au fait que c'est
            // un épouvantail » : un ange ajouté plus tard sans coup à lui (il retomberait sur la grande main) fait échouer cet essai.
            var owners = new Dictionary<string, string>();
            foreach (Foe f in ArcanaContent.Build().Foes.Values)
            {
                if (f.Id == ArcanaDuel.BodyFoe || f.Id == ArcanaDuel.ShadeFoe) continue;   // la Révélation en duel : ils frappent avec leurs cartes
                Assert.True(FlowContent.HasOwnStrike(f.Id), f.Id + " n'a pas de coup à lui");
                string s = FlowContent.StrikeOf(f.Id);
                Assert.Contains(s, FlowContent.StrikeNames);
                Assert.Equal(s, FlowContent.StrikeAllOf(f.Id));   // presque toute attaque d'ange frappe toute la table : c'est là qu'on doit voir son coup
                if (f.Id == "scribe") { Assert.Equal(FlowContent.StrikeOf("gomme"), s); continue; }   // le Greffier du combat final, le même ange
                Assert.False(owners.TryGetValue(s, out string other), s + " sert à la fois à " + f.Id + " et à " + other);
                owners[s] = f.Id;
            }
            Assert.Equal("fourche", FlowContent.StrikeOf("epouvantail"));
            Assert.Equal(FlowContent.StrikeNames.Length, FlowContent.StrikeNames.Distinct().Count());
        }

        [Fact]
        public void Le_Chien_et_le_Poisson_frappent_avec_leurs_propres_coups()
        {
            // retour de Loïc du 13 décembre : le Chien mordait avec la gueule bleue du Serpent ; le Poisson frappait avec la patte verte du Crapaud
            string[] others = { "lame", "lancer", "langue", "epee", "choc", "bec", "lumiere", "ombre", "crocs", "venin" };
            ArcanaCatalog all = ArcanaContent.Build();
            foreach (ArcanaCard c in all.Cards.Values.Where(c => c.ClassId == ArcanaContent.Chien || c.ClassId == ArcanaContent.Poisson))
            {
                string h = FlowContent.HitOf(c.Id, c.ClassId);
                Assert.Contains(h, FlowContent.HitNames);
                Assert.DoesNotContain(h, others);
            }
            Assert.Equal("patte", FlowContent.HitOf("coup_de_patte", ArcanaContent.Chien));
            Assert.Equal("morsure", FlowContent.HitOf("a_la_gorge", ArcanaContent.Chien));
            Assert.Equal("nageoire", FlowContent.HitOf("nageoire", ArcanaContent.Poisson));
            Assert.Equal("vague", FlowContent.HitOf("grand_bleu", ArcanaContent.Poisson));
            Assert.Equal("morsure", FlowContent.HitOfKey("morsure_chien"));
            Assert.Equal("bulle", FlowContent.HitOfKey("bulle"));
            Assert.Equal("vague", FlowContent.HitOfKey("peche"));
            // en partie : leurs coups se voient vraiment, et aucun coup du Serpent ni du Crapaud ne part de leur siège
            var seen = new HashSet<string>();
            for (ulong seed = 1; seed <= 4; seed++)
            {
                var g = new ArcanaGame(ArcanaContent.Build(), seed, FlowOptions.Short());
                string[] table = { ArcanaContent.Chien, ArcanaContent.Poisson, ArcanaContent.Hibou, ArcanaContent.Rat };
                for (int i = 0; i < 4; i++) g.AddPlayer(table[i], "J" + (i + 1));
                g.Start(); g.AutoBags();
                PlayOut(g, seed, x => { foreach (FlowEvent e in x.Drain()) if (e.hit.Length > 0) { Assert.Contains(e.hit, FlowContent.HitNames); seen.Add(e.hit); } });
            }
            foreach (string h in new[] { "patte", "morsure", "nageoire", "bulle" }) Assert.Contains(h, seen);
            Assert.DoesNotContain("crocs", seen);
            Assert.DoesNotContain("langue", seen);
        }

        [Fact]
        public void Le_revele_a_deux_coups_a_lui_par_heros()
        {
            // demande de Loïc du 18 décembre : en mode révélé, chaque héros frappe avec des coups plus gros, qui ne sont qu'à lui
            var classes = new[] { ArcanaContent.Rat, ArcanaContent.Crapaud, ArcanaContent.Hibou, ArcanaContent.Serpent, ArcanaContent.Poisson, ArcanaContent.Chien };
            var seen = new HashSet<string>();
            foreach (string c in classes)
            {
                var mine = new HashSet<string>();
                foreach (string h in FlowContent.HitNames)
                    foreach (int amount in new[] { 0, 5, FlowContent.RevealedBigHit, 30 })
                    {
                        string r = FlowContent.RevealedHitOf(c, h, amount);
                        if (h == "presage" || h == "assaut") { Assert.Equal("", r); continue; }
                        Assert.Contains(r, FlowContent.RevealedHitNames);
                        Assert.StartsWith(c + "_", r);
                        mine.Add(r);
                    }
                Assert.Equal(2, mine.Count);
                // un gros coup sort toujours le même grand coup, quelle que soit la carte
                Assert.Single(FlowContent.HitNames.Where(h => h != "presage" && h != "assaut").Select(h => FlowContent.RevealedHitOf(c, h, FlowContent.RevealedBigHit)).Distinct());
                // le coup de tous les jours de la classe n'est pas son grand coup
                Assert.NotEqual(FlowContent.RevealedHitOf(c, FlowContent.HitOf(null, c), 5), FlowContent.RevealedHitOf(c, FlowContent.HitOf(null, c), FlowContent.RevealedBigHit));
                seen.UnionWith(mine);
            }
            Assert.Equal(FlowContent.RevealedHitNames.OrderBy(x => x), seen.OrderBy(x => x));
            // ce qui ne vient pas de la carte posée garde son petit coup : un cierge qui brûle, une morsure qui saigne, une marque
            Assert.Equal("", FlowContent.RevealedHitOf(ArcanaContent.Serpent, "feu", 4, "cierge_rouge"));
            Assert.Equal("", FlowContent.RevealedHitOf(ArcanaContent.Chien, "morsure", 3, "morsure_chien"));
            Assert.Equal("", FlowContent.RevealedHitOf(ArcanaContent.Rat, "", 9));
            Assert.Equal("", FlowContent.RevealedHitOf("accord", "coup", 9));
            Assert.Equal("rat_queue", FlowContent.RevealedHitOf("Rat", "lame", 6, "coup"));
        }

        [Fact]
        public void Chaque_blessure_d_un_ange_dit_quel_coup_dessiner()
        {
            var seen = new HashSet<string>();
            for (ulong seed = 1; seed <= 6; seed++)
            {
                ArcanaGame g = NewGame(seed, FlowOptions.Short());
                PlayOut(g, seed, x =>
                {
                    foreach (FlowEvent e in x.Drain())
                    {
                        if (e.hit.Length == 0) continue;
                        Assert.Contains(e.hit, FlowContent.HitNames);
                        // l'Assaut général est retiré (8 décembre) : plus de ligne GrandArcane, plus de dessin « assaut »
                        Assert.True(e.kind == "Damaged" || e.kind == "MarkApplied" || new[] { "tracteur", "sonde", "implant" }.Contains(e.hit), e.kind);   // les cartes de l'ovni ont un dessin sans blesser
                        Assert.NotEqual("assaut", e.hit);
                        seen.Add(e.hit);
                    }
                });
            }
            // les quatre classes ont chacune leur coup, et les présages leur œil
            foreach (string h in new[] { "lame", "langue", "bec", "crocs", "presage" }) Assert.Contains(h, seen);
            Assert.True(seen.Count >= 8, "Trop peu de coups différents vus : " + string.Join(", ", seen));
            Assert.Equal("ombre", FlowContent.HitOf("coup_de_bec", ArcanaContent.Hibou, true));
            Assert.Equal("coup", FlowContent.HitOf(null, ""));
            // une blessure qui ne vient pas de la carte posée (cierge, pouvoir permanent) se lit à sa clé d'effet
            Assert.Equal("feu", FlowContent.HitOfKey("cierge_rouge"));
            Assert.Equal("ombre", FlowContent.HitOfKey("souffle_noir"));
            Assert.Null(FlowContent.HitOfKey("frappe"));
            foreach (string key in new[] { "cierge_rouge", "souffle_rouge", "combustion", "souffle_noir", "ombre", "ouroboros", "mat", "doigts", "maree", "morsure_chien", "bulle", "peche" })
                Assert.Contains(FlowContent.HitOfKey(key), FlowContent.HitNames);
            // chaque ange a sa fin
            ArcanaCatalog all = ArcanaContent.Build();
            foreach (string foe in all.Foes.Keys) Assert.Contains(FlowContent.DeathOf(foe), FlowContent.DeathNames);
            Assert.Equal("cendre", FlowContent.DeathOf("guichetier"));
            Assert.Equal("dechirure", FlowContent.DeathOf("main_dieu"));
            // chaque carte nommée dans la table existe vraiment
            ArcanaCatalog cat = ArcanaContent.Build();
            foreach (string id in new[] { "babiole", "flechette", "epee", "seisme", "confession", "eclipse", "crachat", "brasier" }) Assert.True(cat.Cards.ContainsKey(id), id);
        }

        [Fact]
        public void La_collection_montre_tout_le_jeu_sans_rien_dire_de_la_partie()
        {
            ArcanaGame g = NewGame(3, FlowOptions.Short());
            CodexV c = g.Codex();
            Assert.Equal(6, c.classes.Count);   // les 4 héros d'entrée, puis le Poisson et le Chien à débloquer
            var seen = new HashSet<string>();
            foreach (CodexClassV k in c.classes)
            {
                Assert.True(k.cards.Count >= 26, k.id + " : " + k.cards.Count + " cartes");
                Assert.False(string.IsNullOrEmpty(k.name));
                foreach (CardV card in k.cards)
                {
                    Assert.True(seen.Add(card.id), "Carte en double dans la collection : " + card.id);
                    Assert.Equal(k.id, card.classId);
                    Assert.False(string.IsNullOrWhiteSpace(card.text), card.id);
                    Assert.DoesNotContain("{", card.text);
                }
                // rangées de la plus courante à la plus rare : les cartes de départ d'abord
                Assert.Equal("depart", k.cards[0].rarity);
            }
            foreach (CardV card in c.neutral) Assert.True(seen.Add(card.id), card.id);
            // toutes les cartes du jeu y sont, une seule fois (les malédictions sont rangées avec les cartes communes à tous)
            Assert.Equal(g.Cat.Cards.Count, seen.Count);
            Assert.Equal(g.Cat.BossCards.Count, c.boss.Count);
            foreach (CardV card in c.boss) Assert.DoesNotContain("{", card.text);
            Assert.Equal(g.Cat.Relics.Count, c.relics.Count);
            Assert.Equal(g.Cat.Fioles.Count, c.fioles.Count);
            Assert.Equal(g.Cat.Foes.Count, c.foes.Count);
            foreach (CodexFoeV f in c.foes)
            {
                Assert.False(string.IsNullOrEmpty(f.name), f.id);
                Assert.Contains(f.death, FlowContent.DeathNames);
            }
            Assert.True(c.keywords.Count >= 20);
            // « Comment jouer » : neuf petites pages, sans les mots que le jeu ne dit jamais
            Assert.Equal(9, c.howTo.Count);
            foreach (HowToV page in c.howTo)
            {
                Assert.False(string.IsNullOrWhiteSpace(page.title));
                Assert.InRange(page.text.Length, 80, 330);
                foreach (string banned in new[] { "humain", "homme", "femme", "gens", "traître", "Dieu" }) Assert.DoesNotContain(banned, page.text, StringComparison.OrdinalIgnoreCase);
            }
            Assert.Contains(g.Cat.Balance.HandSize + " cartes", c.howTo[1].text);
            // elle s'ouvre aussi depuis le menu, sans partie
            CodexV menu = ArcanaGame.CodexOf();
            Assert.Equal(c.classes.Sum(k => k.cards.Count), menu.classes.Sum(k => k.cards.Count));
            Assert.Equal(c.foes.Count, menu.foes.Count);
            // la collection est la même pour tous : rien n'y bouge quand la partie avance
            string before = string.Join("|", c.classes.SelectMany(k => k.cards).Select(x => x.id + x.text));
            PlayOut(g, 3, x => x.Drain());
            Assert.Equal(before, string.Join("|", g.Codex().classes.SelectMany(k => k.cards).Select(x => x.id + x.text)));
        }

        [Fact]
        public void Une_fiole_se_tend_a_un_allie_ou_se_jette_hors_combat()
        {
            ArcanaGame g = NewGame(5, FlowOptions.Short());
            Assert.NotEqual(FlowPhase.Combat, g.Phase);
            string id = g.Cat.Fioles.Keys.First();
            Assert.True(g.Run.AddFiole(0, id));
            Assert.True(g.Run.AddFiole(0, id));
            Assert.Equal(2, g.ViewFor(1).seats[0].fioles.Count);
            g.Drain();
            Assert.True(g.Apply(FlowIntent.Of(0, IntentKind.PassFiole, 0, 2)));
            Assert.Single(g.ViewFor(3).seats[2].fioles);
            Assert.Contains(g.Drain(), e => e.kind == "fiole" && e.vis == 0 && e.actor == 0);
            Assert.False(g.Apply(FlowIntent.Of(0, IntentKind.PassFiole, 0, 0)), "On ne se tend pas une fiole à soi-même");
            Assert.False(g.Apply(FlowIntent.Of(0, IntentKind.PassFiole, 4, 1)));
            Assert.True(g.Apply(FlowIntent.Of(0, IntentKind.DropFiole, 0)));
            Assert.Empty(g.ViewFor(0).seats[0].fioles);
            // poches pleines : on ne peut plus rien lui tendre
            for (int i = 0; i < g.Cat.Balance.FioleSlots; i++) g.Run.AddFiole(1, id);
            Assert.False(g.Apply(FlowIntent.Of(2, IntentKind.PassFiole, 0, 1)));
        }

        [Fact]
        public void Sans_ecran_de_coffre_les_reliques_se_donnent_toutes_seules()
        {
            // Tant que l'écran du coffre n'existe pas dans le jeu, personne ne doit rester bloqué devant un coffre ouvert.
            bool worn = false;
            for (ulong seed = 1; seed <= 30 && !worn; seed++)
            {
                FlowOptions opt = FlowOptions.Full(); opt.AutoRelics = true;
                ArcanaGame g = NewGame(seed, opt);
                PlayOut(g, seed, x =>
                {
                    FlowView a = x.ViewFor(0);
                    if (x.Phase == FlowPhase.Event) Assert.True(a.evt.stage < 2, "Un coffre attend un choix alors que les reliques doivent se donner seules");
                    if (a.seats.Any(s => s.relics.Count > 0)) worn = true;
                });
            }
            Assert.True(worn, "Aucune relique donnée");
        }

        [Fact]
        public void Le_tresor_d_un_combat_gagne_passe_par_le_coffre_puis_un_insigne_par_joueur()
        {
            // Demande du fil combat (8 décembre) : un trésor par chapitre. Sans lui, les anges durcis sont trop forts.
            bool chest = false, insignes = false;
            foreach (bool full in new[] { false, true })
                for (ulong seed = 1; seed <= 12; seed++)
                {
                    ArcanaGame g = NewGame(seed, full ? FlowOptions.Full() : FlowOptions.Short());
                    Encounter last = null;
                    var chosen = new HashSet<int>();
                    int relicsBefore = 0;
                    PlayOut(g, seed, x =>
                    {
                        if (x.Phase == FlowPhase.Combat && x.Combat != null && x.Combat.Encounter != last)
                        {
                            last = x.Combat.Encounter; chosen.Clear();
                            relicsBefore = x.Run.Party.Sum(pl => pl.Relics.Count);
                        }
                        if (x.Phase != FlowPhase.Event) return;
                        FlowView a = x.ViewFor(0);
                        if (a.evt.id != "tresor") return;
                        Assert.NotNull(last);
                        Assert.True(last.Chest || last.Insigne, "Un trésor après « " + last.Id + " », qui n'en garde pas");
                        if (a.evt.stage == 2) { chest = true; Assert.True(last.Chest); Assert.Equal(x.Run.Party.Count, a.evt.relics.Count); }
                        if (a.evt.stage == 3)
                        {
                            Assert.True(last.Insigne);
                            Assert.NotEmpty(a.evt.relics);
                            chosen.Add(a.evt.relicFor);
                            if (chosen.Count == x.Run.Party.Count) insignes = true;
                        }
                    });
                }
            Assert.True(chest, "Aucun coffre après un combat gagné");
            Assert.True(insignes, "Jamais un insigne pour chaque joueur après un gardien");
        }

        [Fact]
        public void La_Main_barre_le_chemin_et_on_ne_la_contourne_pas()
        {
            // Demande de Loïc (8 décembre) : la main de l'écran du chemin devient un sous-boss.
            foreach (bool full in new[] { false, true })
            {
                int met = 0, reached = 0;
                bool sawJail = false;
                for (ulong seed = 1; seed <= 10; seed++)
                {
                    ArcanaGame g = NewGame(seed, full ? FlowOptions.Full() : FlowOptions.Short());
                    int handChapter = full ? 3 : 0, handColumn = full ? 1 : 3;
                    bool seen = false, past = false;
                    PlayOut(g, seed, x =>
                    {
                        FlowView a = x.ViewFor(1);
                        if (x.Phase == FlowPhase.Map)
                        {
                            foreach (NodeV n in a.map.nodes)
                            {
                                bool here = a.chapterOrder == handChapter && n.column == handColumn;
                                if (here) Assert.True(n.label == "LA MAIN" && n.kind == (int)NodeKind.Elite, "La Main manque sur l'étape " + n.id);
                                else Assert.False(n.hand || n.label == "LA MAIN", "La Main est posée au mauvais endroit");
                                if (here && n.state == 0 && !seen) Assert.True(n.hand);
                            }
                            if (a.chapterOrder == handChapter && a.map.nodes.Any(n => n.column > handColumn && n.state == 2)) past = true;
                        }
                        if (x.Phase == FlowPhase.Combat && x.Combat != null && x.Combat.Encounter != null && x.Combat.Foes.Any(f => f.Def.Id == "main_dieu"))
                        {
                            seen = true;
                            Assert.Equal(full ? "ch4_main" : "main_de_dieu", x.Combat.Encounter.Id);
                            Assert.Equal(handChapter, x.ChapterOrder);
                            FoeV hand = a.combat.foes.First(f => f.foeId == "main_dieu");
                            Assert.InRange(hand.counter, 1, 5);
                            // un coup différent par doigt : la vue dit lequel joue, qui est enfermé et ce qu'il reste à infliger pour le libérer
                            Assert.InRange(hand.finger, -1, 5);
                            if (hand.alive && hand.counter <= 1) Assert.True(hand.finger == 5 || hand.finger == -1);
                            if (hand.alive && hand.finger >= 0 && hand.finger < 5) Assert.True(hand.finger < hand.counter, "un doigt replié ne joue pas");
                            int jailed = a.combat.heroes.Count(h => h.alive && h.jailed > 0);
                            Assert.InRange(jailed, 0, 1);
                            Assert.Equal(jailed > 0, hand.alive && hand.cage > 0);
                            foreach (HeroV h in a.combat.heroes.Where(h => h.jailed > 0))
                            {
                                Assert.False(h.shown, "un héros enfermé ne reçoit aucun coup");
                                // sa main n'est pas jouable (vue de son propre siège)
                                CombatV own = x.ViewFor(h.player).combat;
                                Assert.All(own.hand, cv => Assert.False(cv.playable));
                                sawJail = true;
                            }
                            Assert.True(a.combat.heroes.Count(h => h.shown) <= 1);
                            Assert.Equal(hand.counter <= 1 ? "poing" : hand.finger == 0 || hand.finger == 4 ? "doigt" : "main", hand.strike);
                            Assert.Contains(hand.strike, FlowContent.StrikeNames);
                        }
                    });
                    if (seen) met++;
                    if (past) { reached++; Assert.True(seen, "La table a dépassé la Main sans la combattre"); }
                }
                Assert.True(met > 0, "La Main n'a jamais été rencontrée (" + (full ? "partie complète" : "partie courte") + ")");
                Assert.True(sawJail, "L'Index n'a jamais enfermé personne (" + (full ? "partie complète" : "partie courte") + ")");
            }
        }

        [Fact]
        public void L_Assaut_general_et_le_familier_se_voient_de_toute_la_table()
        {
            bool tagged = false, missing = false, familiar = false;
            for (ulong seed = 1; seed <= 8; seed++)
            {
                ArcanaGame g = NewGame(seed, FlowOptions.Short());
                PlayOut(g, seed, x =>
                {
                    if (x.Phase != FlowPhase.Combat || x.Combat == null) return;
                    FlowView a = x.ViewFor(0), b = x.ViewFor(2);
                    for (int i = 0; i < a.combat.foes.Count; i++)
                    {
                        FoeV f = a.combat.foes[i];
                        // L'Assaut général est retiré : ses cases restent vides. À la place, chaque ange donne la liste de ses états, la même pour tous.
                        Assert.DoesNotContain(f.tagged, t => t);
                        Assert.Empty(f.assaultMissing);
                        Assert.Equal(f.statuses.Select(s => s.id + s.amount), b.combat.foes[i].statuses.Select(s => s.id + s.amount));
                        Assert.All(f.statuses, s => { Assert.NotEqual("", s.id); Assert.NotEqual("", s.name); Assert.NotEqual("", s.text); });
                        if (f.statuses.Any(s => s.bad)) tagged = true;
                        if (f.statuses.Any(s => s.amount > 0)) missing = true;
                    }
                    for (int i = 0; i < a.combat.heroes.Count; i++)
                    {
                        HeroV h = a.combat.heroes[i];
                        Assert.Equal(h.hasFamiliar, b.combat.heroes[i].hasFamiliar);
                        if (!h.hasFamiliar) { Assert.Equal("", h.familiar.id); continue; }
                        familiar = true;
                        // le familier est une carte du Serpent ; une autre bête peut en avoir un si la Consigne lui a donné cette carte
                        Assert.Contains(h.familiar.id, new[] { "couleuvre", "hydre", "basilic" });
                        Assert.True(h.familiar.hp > 0 && h.familiar.maxHp >= h.familiar.hp && h.familiar.bite > 0);
                        Assert.NotEqual("", h.familiar.name);
                    }
                });
            }
            Assert.True(tagged, "Aucun ange n'a jamais porté de malus dans sa liste d'états");
            Assert.True(missing, "Aucun état d'ange n'a jamais eu de chiffre");
            Assert.True(familiar, "Le Serpent n'a jamais eu de familier");
            // Les mots : « Marque » et « Assaut général » partout, plus de « Présage » ni de « Grand Arcane ».
            CodexV codex = ArcanaGame.CodexOf();
            Assert.DoesNotContain(codex.keywords, k => k.name == "Assaut général");
            Assert.Contains(codex.keywords, k => k.name == "Marque");
            Assert.Contains(codex.keywords, k => k.name == "Familier");
            var texts = codex.keywords.Select(k => k.name + " " + k.text)
                .Concat(codex.howTo.Select(p => p.title + " " + p.text))
                .Concat(codex.classes.SelectMany(c => c.cards).Select(c => c.text))
                .Concat(FlowContent.VoiceTexts);
            foreach (string t in texts)
            {
                Assert.DoesNotContain("Présage", t);
                Assert.DoesNotContain("Grand Arcane", t);
            }
            Assert.Equal("crocs", FlowContent.HitOfKey("morsure_familier"));
        }
    }
}
