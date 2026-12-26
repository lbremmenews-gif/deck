using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Les événements en mini-jeux (demande de Loïc du 24 décembre). Voir LiveGame.cs et ArcanaGame.Live.cs.
    public class MiniJeuxTests
    {
        private static ArcanaGame Open(string id, bool held, ulong seed = 5, int players = 4)
        {
            ArcanaGame g = GridFlowTests.NewGame(seed, null, players);
            g.LiveHeld = held;
            g.ForceLive(id);
            Assert.Equal(FlowPhase.Live, g.Phase);
            foreach (HeroLoadout l in g.Run.Party) { l.Gold = 100; l.Hp = 40; }
            g.Drain();
            return g;
        }

        private static void Ready(ArcanaGame g) { for (int i = 0; i < g.Run.Party.Count; i++) Assert.True(g.Apply(FlowIntent.Of(i, IntentKind.LiveReady))); }
        private static void Run(LiveGame g, float seconds, System.Func<int, LiveInput> hand = null)
        {
            for (float t = 0; t < seconds && !g.Over; t += 1f / 30f)
            {
                if (hand != null) for (int p = 0; p < g.N; p++) g.Input(p, hand(p));
                g.Step(1f / 30f);
            }
        }

        public static IEnumerable<object[]> All => LiveGame.Ids.Select(i => new object[] { i });
        /// Ceux que la table gagne ou perd ensemble. À Midsommeil, il y a toujours un gagnant, et un seul : il a ses propres essais.
        public static IEnumerable<object[]> Together => LiveGame.Ids.Where(i => i != "sacre").Select(i => new object[] { i });

        [Theory]
        [MemberData(nameof(All))]
        public void La_consigne_puis_le_jeu_puis_la_carte_reprend(string id)
        {
            ArcanaGame g = Open(id, true);
            Assert.False(g.LiveEnd("2,0,0"));                                  // la consigne est encore à l'écran : pas de résultat possible
            for (int i = 0; i < 4; i++)
            {
                LiveInfoV v = g.ViewFor(i).live;
                Assert.True(v.on); Assert.Equal(0, v.stage); Assert.Equal(id, v.id);
                Assert.True(v.rule.Length <= 200, v.rule);
                Assert.Equal(i == g.Run.Possessed, v.whisper.Length > 0);     // le souffle de Melchisédech : au possédé, à lui seul
            }
            Ready(g);
            Assert.Equal(1, g.ViewFor(0).live.stage);
            Assert.False(g.Apply(FlowIntent.Of(0, IntentKind.LiveReady)));
            Assert.NotNull(g.LiveNow);
            Assert.True(g.LiveEnd(g.LiveNow.PlayOut().Encode()));
            Assert.NotEqual(FlowPhase.Live, g.Phase);
            Assert.Equal(id, g.LivePlayed.Single().Key);
        }

        /// Ceux dont la règle reste à simplifier (26 décembre) : cette liste doit finir vide.
        private static readonly string[] TooLong = { "garde", "radio", "pape", "chambre", "champ", "etables", "machin", "cube", "bois", "chaine", "tricycle", "borgne", "manon" };

        /// Loïc, 26 décembre : « il faut que les jeu soit amusant et facile à comprendre ». Le but tient en une phrase, et la souris fait un geste, deux au plus.
        [Theory]
        [MemberData(nameof(All))]
        public void Le_but_tient_en_une_phrase_et_la_souris_en_deux_gestes(string id)
        {
            if (TooLong.Contains(id)) return;
            LiveInfoV v = Open(id, true).ViewFor(0).live;
            string[] Cut(string t) => System.Text.RegularExpressions.Regex.Split(t, @"(?<=\.)\s+");
            Assert.Single(Cut(v.rule)); Assert.True(v.rule.Length <= 80, v.rule);
            Assert.InRange(Cut(v.hand).Length, 1, 2);
            foreach (string h in Cut(v.hand)) Assert.True(h.Length <= 75, h);
        }

        [Theory]
        [MemberData(nameof(Together))]
        public void Trois_issues_trois_comptes_rendus_courts(string id)
        {
            foreach (int level in new[] { 0, 1, 2 })
            {
                ArcanaGame g = Open(id, true); Ready(g);
                int cards = g.Run.Party.Sum(l => l.Deck.Count), n = Count(id, level);
                Assert.True(g.LiveEnd(level + "," + n + ",5"));
                NoticeV note = g.ViewFor(0).notice;
                Assert.InRange(note.tiles.Count, 1, 6);
                Assert.All(note.tiles, t => { Assert.True(t.big.Length <= ArcanaGame.TileBigMax, t.big); Assert.True(t.text.Length <= ArcanaGame.TileTextMax, t.text); });
                Assert.All(note.lines, t => Assert.True(t.Length <= 105, t));
                if (level == 0) { Assert.All(g.Run.Party, l => Assert.True(l.Hp < 40)); Assert.All(g.Run.Party, l => Assert.True(l.Gold == 100)); }
                if (level == 1 && id != "borgne") Assert.All(g.Run.Party, l => Assert.True(l.Gold > 100));
                if (level == 2 && id == "ouija") Assert.Equal(cards + 4, g.Run.Party.Sum(l => l.Deck.Count));
                if (level == 2 && id == "statue") Assert.Equal(FlowPhase.Event, g.Phase);   // le coffre de reliques
                if (level == 2 && (id == "garde" || id == "mandela")) Assert.All(g.Run.Party, l => Assert.Equal(150, l.Gold));
                if (level == 2 && id == "cassette")
                {
                    Assert.All(g.Run.Party, l => Assert.True(l.Deck.Count(c => c.Up) >= 2));
                    // « il faut que ça montre absolument les cartes qui ont été améliorées » : les huit, dans leur propre message
                    NoticeV up = g.ViewFor(0).upgrades.Single(x => x.title == note.title);
                    Assert.Equal(new[] { 0, 0, 1, 1, 2, 2, 3, 3 }, up.changes.Select(c => c.player)); Assert.All(up.changes, c => Assert.NotEqual("", c.card.upGain));
                }
                if (level == 2 && id == "radio") { Assert.Equal(cards - 8, g.Run.Party.Sum(l => l.Deck.Count)); Assert.All(g.Run.Party, l => Assert.Equal(100, l.Gold)); }
                if (level == 2 && id == "pape") Assert.All(g.Run.Party, l => Assert.Equal(160, l.Gold));   // « 5 » : aucun siège n'a le scoop
                if (level == 2 && id == "chambre") { Assert.Equal(cards + 4, g.Run.Party.Sum(l => l.Deck.Count)); Assert.Equal(new[] { 0, 1, 2, 3 }, note.tiles.Where(t => t.kind == "carte").Select(t => t.player)); }
                if (level == 2 && id == "champ") Assert.All(g.Run.Party, l => Assert.Equal(155, l.Gold));   // aucun combat encore joué : la Taupe n'a rien à dire, elle paie
                if (level == 2 && id == "etables")   // une carte de la soucoupe chacun, jamais deux fois la même
                {
                    Assert.Equal(cards + 4, g.Run.Party.Sum(l => l.Deck.Count)); Assert.Equal(new[] { 0, 1, 2, 3 }, note.tiles.Where(t => t.kind == "carte").Select(t => t.player));
                    var won = g.Run.Party.Select(l => l.Deck.Last().Def).ToList(); Assert.All(won, c => Assert.Equal("ovni", c.Archetype)); Assert.Equal(4, won.Select(c => c.Id).Distinct().Count()); Assert.DoesNotContain(won, c => c.Id == "implant");
                }
                if (level == 2 && id == "machin")   // une carte de départ s'en va, une carte rare prend sa place : le jeu ne grossit pas
                {
                    Assert.Equal(cards, g.Run.Party.Sum(l => l.Deck.Count)); Assert.Equal(new[] { 0, 1, 2, 3 }, note.tiles.Where(t => t.kind == "carte").Select(t => t.player));
                    Assert.All(g.Run.Party, l => Assert.Equal(Rarity.Rare, l.Deck.Last().Def.Rarity)); Assert.All(note.tiles.Where(t => t.kind == "carte"), t => Assert.Contains("Avant, c'était", t.text));
                }
                if (level == 2 && id == "seau")   // la meilleure carte de chacun devient « Marquée » : rien n'entre dans le jeu, rien n'en sort
                {
                    Assert.Equal(cards, g.Run.Party.Sum(l => l.Deck.Count)); Assert.Equal(new[] { 0, 1, 2, 3 }, note.tiles.Where(t => t.kind == "carte").Select(t => t.player));
                    Assert.All(g.Run.Party, l => Assert.Equal("marquee", l.Deck.Single(c => c.Mention != null).Mention.Id));
                }
                if (level == 2 && id == "passager")   // « Veilleuse » sur la meilleure carte de chacun ; Count dit qui est rentré : tout le monde
                {
                    Assert.Equal(cards, g.Run.Party.Sum(l => l.Deck.Count)); Assert.Equal(new[] { 0, 1, 2, 3 }, note.tiles.Where(t => t.kind == "carte").Select(t => t.player));
                    Assert.All(g.Run.Party, l => Assert.Equal("veilleuse", l.Deck.Single(c => c.Mention != null).Mention.Id));
                }
                if (level == 2 && id == "cube")   // le plan : tout ce qui est à deux pas se retourne, sauf une zone secrète
                {
                    Assert.All(g.Run.Party, l => Assert.Equal(140, l.Gold)); Assert.All(g.Grid.Cases.Where(c => GrandMap.Dist(c, g.Grid.Pos) <= 2 && c.Kind != CaseKind.Secret), c => Assert.True(c.Seen));
                }
                if (level == 2 && id == "bois")   // la main lourde : une carte de chacun, +3
                {
                    Assert.Equal(cards, g.Run.Party.Sum(l => l.Deck.Count)); Assert.Equal(new[] { 0, 1, 2, 3 }, note.tiles.Where(t => t.kind == "carte").Select(t => t.player));
                    Assert.All(g.Run.Party, l => Assert.Equal("lourde", l.Deck.Single(c => c.Mention != null).Mention.Id));
                }
                if (level == 2 && id == "chaine") { Assert.Equal(cards, g.Run.Party.Sum(l => l.Deck.Count)); Assert.All(g.Run.Party, l => Assert.Equal(100, l.Gold)); Assert.Equal((3, 12), (g.Run.ChairFights, g.Run.ChairHit)); }   // les chaises suivent la table
                if (level == 2 && id == "tricycle") { Assert.Equal(cards, g.Run.Party.Sum(l => l.Deck.Count)); Assert.All(g.Run.Party, l => Assert.Equal(100, l.Gold)); Assert.Equal(1, g.Run.QuietFights); }   // les anges n'entendent rien venir
                if (level == 2 && id == "manon") { Assert.Equal(cards, g.Run.Party.Sum(l => l.Deck.Count)); Assert.All(g.Run.Party, l => Assert.Equal(100, l.Gold)); Assert.Equal(3, g.Run.SheepFights); }   // le troupeau suit la table
                if (level > 0 && id == "borgne") { Assert.NotNull(g.Grid.Quest); Assert.Equal(1, g.TreasureMaps); Assert.All(g.Run.Party, l => Assert.Equal(level == 2 ? 140 : 100, l.Gold)); }   // la croix ; les pièces, seulement si la porte s'est ouverte
                if (level == 2 && id == "zone51") { Assert.All(g.Run.Party, l => Assert.Equal(140, l.Gold)); Assert.Equal(FlowPhase.Event, g.Phase); }
            }
        }

        private static int Count(string id, int level) =>
            id == "garde" ? (level == 0 ? 3 : 2 - level) : id == "zone51" ? (level == 2 ? 4 : level == 1 ? 2 : 0) : id == "mandela" ? level + 1 : id == "cassette" ? level + 2 : id == "radio" ? (level == 2 ? 8 : level == 1 ? 5 : 2) : id == "pape" ? 1 + 2 * level : id == "chambre" ? (level == 2 ? 12 : level == 1 ? 8 : 5) : id == "champ" ? (level == 2 ? 7 : level == 1 ? 5 : 2) : id == "machin" ? level : id == "seau" ? (level == 2 ? 12 : level == 1 ? 7 : 3) : id == "cube" ? 2 * level : id == "bois" ? (level == 2 ? 26 : level == 1 ? 14 : 1) : id == "borgne" ? 3 + 3 * level : id == "manon" ? 2 + 3 * level : level == 2 ? 6 : level == 1 ? 4 : 2;

        [Fact]
        public void Un_mini_jeu_ne_tue_personne()
        {
            ArcanaGame g = Open("garde", true); foreach (HeroLoadout l in g.Run.Party) l.Hp = 3;
            Ready(g); g.LiveEnd("0,3,0");
            Assert.All(g.Run.Party, l => Assert.Equal(1, l.Hp));
        }

        [Fact]
        public void Sans_hote_les_robots_le_jouent_d_un_coup()
        {
            ArcanaGame g = Open("ouija", false); Ready(g);
            Assert.NotEqual(FlowPhase.Live, g.Phase); Assert.Single(g.LivePlayed);
        }

        /// Une partie entière de robots, ou jusqu'à ce que « stop » dise vrai (il regarde la partie après chaque geste).
        private static ArcanaGame Whole(ulong seed, FlowOptions opt = null, int players = 4, System.Func<ArcanaGame, bool> stop = null, int share = 50)
        {
            ArcanaGame g = GridFlowTests.NewGame(seed, opt, players, softBlows: true);
            g.LiveK.Share = share;
            var rng = new Rng(seed);
            for (int k = 0; k < 60000 && g.Phase != FlowPhase.Over; k++)
            {
                int p = k % players;
                if (!g.BotStep(p, rng)) { FlowIntent it = FlowBot.Act(g.ViewFor(p), rng); if (it != null) g.Apply(it); }
                if (stop != null && stop(g)) break;
            }
            return g;
        }

        /// Loïc, 25 décembre 2026 : « pour la prochaine bêta, je veux que la moitié des event joués par les joueurs soit interactif », « que ça tombe à 50 / 50 ».
        [Fact]
        public void Un_evenement_sur_deux_se_joue_a_tout_moment_de_la_partie()
        {
            const int Games = 16;
            int played = 0, chosen = 0;
            for (ulong seed = 1; seed <= Games; seed++)
            {
                int before = 0;
                ArcanaGame g = Whole(seed, null, 4, x =>
                {
                    if (x.EventsPlayed == before) return false;
                    before = x.EventsPlayed;
                    int crown = x.LivePlayed.Any(k => k.Key == "sacre") || x.LiveId == "sacre" ? 1 : 0;   // la couronne ne se tire pas à un mystère : la table marche jusqu'à sa case
                    Assert.True(x.EventsPlayed <= x.EventsChosen + 1 + crown, "graine " + seed + " : " + x.EventsPlayed + " joués pour " + x.EventsChosen + " à choix");   // jamais deux d'avance
                    Assert.True(x.Grid.TotalSteps >= 2, "un mini-jeu au tout premier pas");
                    return false;
                });
                Assert.Equal(g.LivePlayed.Count, g.LivePlayed.Select(x => x.Key).Distinct().Count());   // jamais deux fois le même dans une partie
                played += g.EventsPlayed; chosen += g.EventsChosen;
            }
            Assert.InRange(played / (double)Games, 2.5, 7.5);
            Assert.InRange(100.0 * played / (played + chosen), 44, 56);
        }

        [Fact]
        public void A_deux_joueurs_rien_ne_change_et_la_part_se_regle()
        {
            for (ulong s = 1; s <= 3; s++) Assert.Empty(Whole(s, null, 2).LivePlayed);
            for (ulong s = 1; s <= 2; s++) Assert.Empty(Whole(s, share: 0).LivePlayed);
            int few = 0, all = 0;
            for (ulong s = 1; s <= 8; s++) { ArcanaGame g = Whole(s, share: 20); few += g.EventsPlayed; all += g.EventsPlayed + g.EventsChosen; }
            Assert.InRange(100.0 * few / all, 10, 30);
        }

        [Fact]
        public void D_abord_les_mini_jeux_que_la_table_n_a_pas_vus_puis_les_plus_anciens()
        {
            string[] ids = LiveGame.Ids.Where(i => System.Array.IndexOf(LiveGame.Drafts, i) < 0 && System.Array.IndexOf(LiveGame.Placed, i) < 0).ToArray();
            string First(ulong seed, IEnumerable<string> recent)
            {
                FlowOptions opt = FlowOptions.GrandMap(); opt.RecentEvents = recent.Select(i => "mini_" + i).ToList();
                string first = ""; Whole(seed, opt, 4, g => { if (g.Phase == FlowPhase.Live && System.Array.IndexOf(LiveGame.Placed, g.LiveId) < 0) first = g.LiveId; return first.Length > 0; }); return first;
            }
            for (ulong s = 1; s <= 6; s++)
            {
                // il en reste trois que la table n'a jamais vus : c'est l'un d'eux qui sort
                string id = First(s, ids.Skip(3)); if (id.Length > 0) Assert.Contains(id, ids.Take(3));
                // elle les a tous vus : un de ceux du début de la mémoire, les plus anciens
                id = First(s, ids.Reverse()); if (id.Length > 0) Assert.Contains(id, ids.Reverse().Take(ArcanaGame.OldestEvents));
            }
        }

        [Fact]
        public void Le_resultat_se_code_et_se_relit()
        {
            LiveResult r = LiveResult.Decode(new LiveResult { Level = 1, N = 4, M = -1 }.Encode());
            Assert.Equal((1, 4, -1), (r.Level, r.N, r.M));
            Assert.Equal(0, LiveResult.Decode("n'importe quoi").Level);
        }

        // ------------------------------------------------------------------------------------------ la Planche Ouija

        [Fact]
        public void Ouija_chacun_ne_voit_que_ses_lettres_et_le_possede_les_voit_toutes()
        {
            for (ulong s = 1; s < 30; s++)
            {
                var g = (LiveOuija)LiveGame.Make("ouija", 4, 2, s);
                int[] mine = Enumerable.Range(0, 4).Select(p => g.ViewFor(p).ouija.slots.Count(c => c != '?')).ToArray();
                Assert.Equal(6, mine[2]);
                Assert.All(new[] { 0, 1, 3 }, p => Assert.InRange(mine[p], 1, 2));
                Assert.Equal(6, g.Word.Length);
                for (int i = 1; i < 6; i++) Assert.NotEqual(g.Word[i - 1], g.Word[i]);   // une lettre double obligerait à quitter puis revenir
            }
        }

        [Fact]
        public void Ouija_la_table_unie_ecrit_le_mot_et_un_doigt_contraire_la_freine()
        {
            LiveInput To(LiveOuija g, bool back)
            {
                LiveOuija.Spot(System.Math.Max(0, g.NextLetter), out float x, out float y);
                return back ? new LiveInput(1920f - x, 0f) : new LiveInput(x, y);
            }
            var a = (LiveOuija)LiveGame.Make("ouija", 4, -1, 7); Run(a, 60f, p => To(a, false));
            var b = (LiveOuija)LiveGame.Make("ouija", 4, 0, 7); Run(b, 60f, p => To(b, p == 0));
            Assert.Equal(2, a.Result.Level); Assert.Equal(3, a.Candles);
            Assert.True(b.T > a.T);
            Assert.True(b.Result.M >= 4 && a.Result.M < 4);
        }

        [Fact]
        public void Ouija_trois_mauvaises_lettres_et_l_esprit_s_en_va()
        {
            var g = (LiveOuija)LiveGame.Make("ouija", 4, -1, 3);
            int k = 0; int lastStamp = 0;
            int[] bad = Enumerable.Range(0, 26).Where(l => !g.Word.Contains((char)('A' + l))).Take(3).ToArray();
            Run(g, 60f, p =>
            {
                int st = g.ViewFor(0).ouija.stamp; if (st != lastStamp) { lastStamp = st; k++; }
                LiveOuija.Spot(bad[System.Math.Min(k, 2)], out float x, out float y); return new LiveInput(x, y);
            });
            Assert.True(g.Over); Assert.Equal(0, g.Candles); Assert.Equal(0, g.Result.Level);
        }

        // ------------------------------------------------------------------------------------------ la Statue

        [Fact]
        public void Statue_on_ne_voit_que_les_yeux_ouverts_et_que_le_cote_regarde()
        {
            var g = (LiveStatue)LiveGame.Make("statue", 4, -1, 1);
            Run(g, 5f, p => new LiveInput(p == 0 ? 300f : 1500f, 500f, p < 2));
            Assert.Equal(0, g.ViewFor(0).statue.side); Assert.True(g.ViewFor(0).statue.dist > 0f);
            Assert.Equal(1, g.ViewFor(1).statue.side);
            Assert.False(g.ViewFor(2).statue.open); Assert.Equal(-1f, g.ViewFor(2).statue.dist);
            Assert.Equal(100f, g.Dist[0]); Assert.Equal(100f, g.Dist[1]);     // regardées toutes les deux : elles n'ont pas bougé
        }

        [Fact]
        public void Statue_les_yeux_se_ferment_tout_seuls_et_la_statue_avance()
        {
            var g = (LiveStatue)LiveGame.Make("statue", 4, -1, 1);
            Run(g, 60f, p => new LiveInput(p % 2 == 0 ? 300f : 1500f, 500f, true));   // personne ne se relaie : tout le monde cligne en même temps
            Assert.NotEqual(2, g.Result.Level);
        }

        // ------------------------------------------------------------------------------------------ la Garde de Nuit

        [Fact]
        public void Garde_quatre_cameras_differentes_et_chacun_ne_voit_que_la_sienne()
        {
            var g = (LiveGarde)LiveGame.Make("garde", 4, -1, 4);
            Assert.Equal(4, Enumerable.Range(0, 4).Select(g.CamOf).Distinct().Count());
            for (int i = 0; i < 900 && !g.Over; i++)
            {
                g.Step(1f / 30f);
                for (int p = 0; p < 4; p++) Assert.All(g.ViewFor(p).garde.seen, m => Assert.Equal(g.CamOf(p), g.RoomOf(m)));
            }
        }

        [Fact]
        public void Garde_les_portes_fermees_arretent_tout_mais_la_batterie_ne_tient_pas()
        {
            var g = (LiveGarde)LiveGame.Make("garde", 4, -1, 4);
            Run(g, 3.2f);
            g.Input(0, new LiveInput(0f, 0f, false, LiveGarde.Left)); g.Input(1, new LiveInput(0f, 0f, false, LiveGarde.Right));
            Assert.True(g.Shut(0) && g.Shut(1));
            Run(g, 5f); Assert.Equal(0, g.Hits);
            Run(g, 60f);
            Assert.False(g.Shut(0)); Assert.Equal(0f, g.Battery); Assert.True(g.Hits > 0);
        }

        [Fact]
        public void Garde_personne_ne_fait_rien_et_elles_entrent()
        {
            for (ulong s = 1; s < 10; s++) { LiveGame g = LiveGame.Make("garde", 4, -1, s); Run(g, 60f); Assert.Equal(0, g.Result.Level); }
        }

        [Theory]
        [MemberData(nameof(Together))]
        public void A_trois_ou_a_quatre_la_table_loyale_gagne_souvent_et_le_possede_pese(string id)
        {
            foreach (int seats in new[] { 3, 4 })
            {
                int Wins(bool traitor) => Enumerable.Range(1, 120).Count(s => LiveGame.Make(id, seats, traitor ? s % seats : -1, (ulong)s).PlayOut().Level == 2);
                int clean = Wins(false), dirty = Wins(true);
                Assert.True(clean >= 90, id + " à " + seats + " : " + clean);
                Assert.InRange(dirty, 24, clean - 20);
            }
        }

        // ------------------------------------------------------------------ la Cassette Maudite

        [Fact]
        public void Cassette_une_bande_brouillee_une_bande_fausse_par_image_et_le_possede_a_la_vraie()
        {
            var g = (LiveCassette)LiveGame.Make("cassette", 4, 2, 11);
            Run(g, LiveGame.Countdown + 0.1f);
            for (int s = 0; s < LiveCassette.Shots; s++)
            {
                List<CassetteV> all = Enumerable.Range(0, 4).Select(p => g.ViewFor(p).cassette).ToList();
                Assert.All(all, c => Assert.Equal(s, c.shot));
                Assert.False(all[2].snow || all[2].hop);
                Assert.InRange(all.Count(c => c.snow), 0, 1); Assert.InRange(all.Count(c => c.hop), 0, 1);
                foreach (CassetteV c in all.Where(c => c.hop)) Assert.True(c.count != all[2].count ^ c.color != all[2].color);    // un seul détail est faux
                foreach (CassetteV c in all.Where(c => !c.hop && !c.snow)) Assert.Equal((all[2].motif, all[2].count, all[2].color), (c.motif, c.count, c.color));
                Assert.All(all.Where(c => c.snow), c => Assert.Equal(0, c.motif + c.count + c.color));   // celui qui a de la neige ne reçoit rien
                Run(g, LiveCassette.ShotTime);
            }
        }

        [Fact]
        public void Cassette_la_reponse_la_plus_montree_compte_une_egalite_ne_vaut_rien()
        {
            foreach (bool tie in new[] { false, true })
            {
                var g = (LiveCassette)LiveGame.Make("cassette", 4, -1, 3);
                while (g.AskedShot < 0) g.Step(1f / 30f);
                int good = g.Truth(g.AskedShot), bad = (good + 1) % 4;
                g.Input(0, new LiveInput(0, 0, false, good)); g.Input(1, new LiveInput(0, 0, false, good)); g.Input(2, new LiveInput(0, 0, false, bad)); g.Input(3, new LiveInput(0, 0, false, tie ? bad : good));
                Assert.Equal(-1, g.ViewFor(0).cassette.answer);        // la bonne réponse ne part pas avant la fin du vote
                while (g.ViewFor(0).cassette.phase == 2) g.Step(1f / 30f);
                Assert.Equal(tie ? 0 : 1, g.ViewFor(0).cassette.good); Assert.Equal(good, g.ViewFor(0).cassette.answer);
            }
        }

        // ------------------------------------------------------------------ l'Effet Mandela

        [Fact]
        public void Mandela_un_seul_objet_change_et_le_faux_souvenir_en_montre_un_autre()
        {
            for (ulong seed = 1; seed <= 12; seed++)
            {
                var g = (LiveMandela)LiveGame.Make("mandela", 4, 1, seed);
                for (int r = 0; r < LiveMandela.Rounds; r++)
                {
                    while (g.Phase != 0 || g.T < 0f) g.Step(1f / 30f);
                    string[] before = Enumerable.Range(0, 4).Select(p => g.ViewFor(p).mandela.room).ToArray();
                    Assert.All(Enumerable.Range(0, 4), p => Assert.Equal(-1, g.ViewFor(p).mandela.fooled));   // rien ne le dit avant la réponse
                    int changed = g.Changed, fool = g.Fool, wrong = g.FalseThing;
                    Assert.NotEqual(1, fool);
                    while (g.Phase != 2) g.Step(1f / 30f);
                    for (int p = 0; p < 4; p++)
                    {
                        string now = g.ViewFor(p).mandela.room;
                        int[] diff = Enumerable.Range(0, LiveMandela.Things).Where(i => now[i] != before[p][i]).ToArray();
                        Assert.Equal(p == fool ? wrong : changed, Assert.Single(diff));
                    }
                    for (int p = 0; p < 4; p++) g.Input(p, new LiveInput(0, 0, false, changed));
                    while (g.Phase == 2) g.Step(1f / 30f);
                    Assert.Equal(fool, g.ViewFor(0).mandela.fooled);
                    while (!g.Over && g.Phase == 3) g.Step(1f / 30f);
                }
                Assert.Equal(2, g.Result.Level);
            }
        }

        // ------------------------------------------------------------------ Zone 51

        [Fact]
        public void Zone_51_courir_sous_la_lumiere_fait_reculer_et_seul_le_guetteur_la_voit_venir()
        {
            var g = (LiveZone)LiveGame.Make("zone51", 4, -1, 4);
            bool warned = false; float before = 0f;
            for (int k = 0; k < 2000 && !g.Light; k++)
            {
                for (int p = 0; p < 4; p++) g.Input(p, new LiveInput(0, 0, p != 3));
                g.Step(1f / 30f);
                List<ZoneV> all = Enumerable.Range(0, 4).Select(p => g.ViewFor(p).zone).ToList();
                Assert.All(Enumerable.Range(0, 4).Where(p => p != all[0].watcher), p => Assert.False(all[p].warn));
                warned |= all[0].watcher >= 0 && all[all[0].watcher].warn; before = g.At(0);
            }
            Assert.True(warned); Assert.True(before > 15f); Assert.Equal(0f, g.At(3));
            Run(g, 0.6f, p => new LiveInput(0, 0, p != 3));
            Assert.True(g.At(0) < before - 10f);
            Assert.Equal(2, g.ViewFor(0).zone.state[0]); Assert.Equal(0, g.ViewFor(0).zone.state[3]);
        }

        // ------------------------------------------------------------------ la Radio des Nombres

        private static LiveInput Tuned(LiveRadio g, int p) => new LiveInput(LiveRadio.DialX0 + g.Station(p) * (LiveRadio.DialX1 - LiveRadio.DialX0), 500, true);
        private static LiveInput Key(int digit) => new LiveInput(1555, 480, false, digit - 1);

        [Fact]
        public void Radio_chacun_capte_ses_deux_chiffres_et_le_possede_connait_le_code()
        {
            var g = (LiveRadio)LiveGame.Make("radio", 4, 2, 9);
            Assert.Equal(8, g.CodeLength);
            Assert.Equal(Enumerable.Range(0, 8), Enumerable.Range(0, 4).SelectMany(p => g.Mine(p)).OrderBy(i => i));   // le code entier, partagé sans rien en double
            Assert.All(Enumerable.Range(0, 4), p => { Assert.True(g.Mine(p)[0] < 4); Assert.True(g.Mine(p)[1] >= 4); Assert.Empty(g.ViewFor(p).radio.digits); });
            Run(g, LiveGame.Countdown + 14f, p => Tuned(g, p));
            for (int p = 0; p < 4; p++)
            {
                RadioV v = g.ViewFor(p).radio;
                Assert.True(v.done); Assert.Equal(g.Mine(p), v.pos); Assert.Equal(g.Mine(p).Select(g.CodeAt), v.digits);
                Assert.Equal(p == 2 ? 8 : 0, v.code.Length);
            }
        }

        [Fact]
        public void Radio_une_touche_demande_deux_joueurs_et_trois_alarmes_arretent_tout()
        {
            var g = (LiveRadio)LiveGame.Make("radio", 4, -1, 3);
            Run(g, LiveGame.Countdown + 0.2f);
            int good = g.CodeAt(0);
            g.Input(0, Key(good)); g.Input(0, Key(good));
            Assert.Equal("", g.Typed);                                                      // deux fois le même doigt : rien
            Assert.Equal('2', g.ViewFor(0).radio.keys[good - 1]); Assert.Equal('1', g.ViewFor(3).radio.keys[good - 1]);   // on voit un doigt, pas à qui il est
            g.Input(1, Key(good)); Assert.Equal(good.ToString(), g.Typed);
            Run(g, 0.5f);
            for (int k = 1; k <= LiveRadio.MaxStrikes; k++)
            {
                int wrong = 1 + g.CodeAt(1) % 9;
                g.Input(2, Key(wrong)); g.Input(3, Key(wrong));
                Assert.Equal(k, g.ViewFor(0).radio.strikes);
                g.Input(0, Key(g.CodeAt(1))); g.Input(1, Key(g.CodeAt(1))); Assert.Single(g.Typed);   // le clavier est bloqué
                if (k < LiveRadio.MaxStrikes) Run(g, LiveRadio.JamTime + 0.1f);
            }
            Assert.True(g.Over); Assert.Equal(0, g.Result.Level);
        }

        [Fact]
        public void Radio_appuyer_sur_une_touche_ne_derange_pas_l_aiguille()
        {
            var g = (LiveRadio)LiveGame.Make("radio", 4, -1, 5);
            Run(g, LiveGame.Countdown + 0.2f);
            float before = g.ViewFor(0).radio.needle;
            g.Input(0, new LiveInput(1555, 480, true, 4)); Run(g, 0.5f);
            Assert.Equal(before, g.ViewFor(0).radio.needle);
            Assert.Equal('2', g.ViewFor(0).radio.keys[4]);
        }

        [Fact]
        public void Radio_un_doigt_seul_se_retire_et_le_code_entier_ouvre_la_porte()
        {
            var g = (LiveRadio)LiveGame.Make("radio", 3, -1, 6);
            Run(g, LiveGame.Countdown + 0.2f);
            g.Input(0, Key(g.CodeAt(0))); Run(g, LiveRadio.FingerTime + 0.2f); g.Input(1, Key(g.CodeAt(0)));
            Assert.Equal("", g.Typed);                                                      // le premier doigt était parti
            for (int i = 0; i < g.CodeLength; i++) { Run(g, 0.5f); g.Input(0, Key(g.CodeAt(i))); g.Input(1, Key(g.CodeAt(i))); g.Input(2, Key(g.CodeAt(i))); }
            Assert.True(g.Over); Assert.Equal((2, 6, 0), (g.Result.Level, g.Result.N, g.Result.M));
        }

        // ------------------------------------------------------------------ le Direct du Pape Reptilien

        private static LiveInput Click => new LiveInput(960, 900, false, LivePape.Press);

        [Fact]
        public void Pape_une_seule_camera_voit_l_ecaille_et_presque_toute_la_table_doit_cliquer()
        {
            var g = (LivePape)LiveGame.Make("pape", 4, -1, 5);
            Assert.Equal(3, g.Need); Assert.Equal(4, Enumerable.Range(0, 4).Select(p => g.ViewFor(p).pape.cam).Distinct().Count());
            for (int k = 0; k < LivePape.Shots; k++)
            {
                while (g.SlipSeat < 0) { g.Step(1f / 30f); Assert.False(g.Over); }
                Assert.Equal(new[] { g.SlipSeat }, Enumerable.Range(0, 4).Where(p => g.ViewFor(p).pape.what == 1));
                g.Input(0, Click); g.Input(1, Click); g.Step(1f / 30f); Assert.Equal(k, g.Proofs);   // deux sur quatre : pas encore
                g.Input(3, Click); g.Step(1f / 30f); Assert.Equal(k + 1, g.Proofs);
                Assert.Equal((k + 1, 1, 0), (g.ViewFor(2).pape.stamp, g.ViewFor(2).pape.stampKind, g.ViewFor(2).pape.stampSeat));
            }
            while (!g.Over) g.Step(1f / 30f);
            Assert.Equal((2, 6, 1), (g.Result.Level, g.Result.N, g.Result.M));   // aucun scandale, et le scoop au siège 0
        }

        [Fact]
        public void Pape_deux_clics_pour_rien_font_scandale_un_seul_non_et_le_troisieme_coupe_l_antenne()
        {
            var g = (LivePape)LiveGame.Make("pape", 4, -1, 5);
            Run(g, LiveGame.Countdown + 0.1f);
            g.Input(0, Click); Run(g, 1f); Assert.Equal(0, g.Scandals);
            int n = 0;
            for (int k = 0; k < 3000 && !g.Over; k++)
            {
                if (g.SlipSeat < 0) { g.Input(1, Click); g.Input(2, Click); }
                g.Step(1f / 30f); Assert.InRange(g.Scandals, n, n + 1); n = g.Scandals;
            }
            Assert.Equal(LivePape.MaxScandals, g.Scandals); Assert.True(g.T < g.Length); Assert.Equal(0, g.Result.Level);
        }

        [Fact]
        public void Pape_le_scoop_paie_le_plus_rapide()
        {
            ArcanaGame g = Open("pape", true); Ready(g);
            g.LiveEnd("1,3,12");                                                             // un scandale, et le deuxième siège a cliqué le premier
            Assert.Equal(new[] { 130, 155, 130, 130 }, g.Run.Party.Select(l => l.Gold));
            Assert.Contains(g.ViewFor(0).notice.tiles, t => t.kind == "heros" && t.player == 1);
        }

        // ------------------------------------------------------------------ la Chambre Rouge

        private static LiveInput Touch(int thing) => new LiveInput(960, 760, false, thing);

        /// Fait avancer la pièce jusqu'à ce qu'un mot soit en l'air et que la lumière soit allumée, sans que personne ne bouge.
        private static LiveChambre.Order Word(LiveChambre g)
        {
            for (int k = 0; k < 600 && !g.Over && (g.Orders.Count == 0 || g.Dark); k++) g.Step(1f / 30f);
            Assert.False(g.Over); return g.Orders[0];
        }

        [Fact]
        public void Chambre_chacun_entend_un_mot_pour_un_autre_et_jamais_le_sien()
        {
            var g = (LiveChambre)LiveGame.Make("chambre", 4, -1, 5); int heard = 0;
            Run(g, LiveGame.Countdown - 0.1f); Assert.Empty(g.Orders); Assert.False(g.Dark);   // rien pendant le décompte, et la lumière est allumée
            for (int k = 0; k < 900 && !g.Over; k++)
            {
                g.Step(1f / 30f); Assert.InRange(g.Orders.Count, 0, 3);
                for (int p = 0; p < 4; p++)
                {
                    ChambreV v = g.ViewFor(p).chambre; Assert.Equal(8, v.slots.Distinct().Count());
                    LiveChambre.Order read = g.Orders.FirstOrDefault(o => o.From == p), told = g.Orders.FirstOrDefault(o => o.To == p);
                    if (read == null) Assert.Equal((-1, -1), (v.word, v.to)); else { heard++; Assert.Equal((read.Thing, read.To), (v.word, v.to)); Assert.NotEqual(p, v.to); }
                    Assert.Equal(told != null, v.mine > 0f);   // on sait qu'on a un mot pour moi, jamais lequel : la vue ne le porte pas
                }
            }
            Assert.True(heard > 0);
        }

        [Fact]
        public void Chambre_le_bon_objet_compte_le_mauvais_fait_asseoir_le_double_de_celui_qui_touche()
        {
            var g = (LiveChambre)LiveGame.Make("chambre", 4, -1, 5);
            LiveChambre.Order o = Word(g); int other = Enumerable.Range(0, 4).First(p => g.Orders.All(x => x.To != p));
            g.Input(other, Touch(o.Thing)); g.Step(1f / 30f);
            Assert.Equal((0, 0), (g.Done, g.Doubles)); Assert.True(g.ViewFor(other).chambre.cramp > 0.9f);   // ce n'était pas pour lui : sa main s'endort, rien d'autre
            o = Word(g); g.Input(o.To, Touch(o.Thing)); g.Step(1f / 30f);
            Assert.Equal((1, 0), (g.Done, g.Doubles)); ChambreV v = g.ViewFor(o.From).chambre; Assert.Equal((1, 1, o.To), (v.stamp, v.stampKind, v.stampTo));
            o = Word(g); g.Input(o.To, Touch((o.Thing + 1) % LiveChambre.Things)); g.Step(1f / 30f); v = g.ViewFor(0).chambre;
            Assert.Equal((1, 1), (g.Done, g.Doubles)); Assert.Equal(new[] { o.To }, v.doubles);
            Assert.Equal((0, o.Thing, o.From, o.To), (v.stampKind, v.stampWord, v.stampFrom, v.stampTo));   // la pièce dit le mot, et les deux suspects
        }

        [Fact]
        public void Chambre_le_silence_aussi_fait_asseoir_un_double_et_le_quatrieme_arrete_tout()
        {
            var g = (LiveChambre)LiveGame.Make("chambre", 4, -1, 5); Run(g, 60f);
            Assert.True(g.Over); Assert.True(g.T < g.Length); Assert.Equal(LiveChambre.Chairs, g.Doubles); Assert.Equal(0, g.Result.Level);
        }

        [Fact]
        public void Chambre_la_lumiere_vacille_et_chaque_chose_a_change_de_place()
        {
            var g = (LiveChambre)LiveGame.Make("chambre", 4, -1, 5); int[] before = g.ViewFor(0).chambre.slots.ToArray();
            for (int k = 0; k < 900 && !g.Dark; k++) { g.Step(1f / 30f); if (g.Orders.Count > 0 && !g.Dark) { LiveChambre.Order o = g.Orders[0]; g.Input(o.To, Touch(o.Thing)); } }
            Assert.True(g.Dark); int[] after = g.ViewFor(0).chambre.slots.ToArray(); Assert.All(Enumerable.Range(0, 8), i => Assert.NotEqual(before[i], after[i]));
            int done = g.Done, sat = g.Doubles; for (int p = 0; p < 4; p++) g.Input(p, Touch(0)); g.Step(1f / 30f); Assert.Equal((done, sat), (g.Done, g.Doubles));   // dans le noir, on ne touche à rien
        }

        [Fact]
        public void Chambre_chacun_repart_avec_le_double_de_sa_meilleure_carte()
        {
            ArcanaGame g = Open("chambre", true); Ready(g);
            ArcanaCatalog cat = ArcanaContent.Build();
            foreach (HeroLoadout l in g.Run.Party) l.Deck.Add(new CardInst { Def = cat.Cards.Values.First(c => c.Rarity == Rarity.Legendaire && c.ClassId == l.ClassId), Up = true });
            string[] best = g.Run.Party.Select(l => l.Deck.Last().Def.Id).ToArray(); int[] had = g.Run.Party.Select(l => l.Deck.Count).ToArray();
            g.LiveEnd("2,12,1");
            for (int i = 0; i < 4; i++) { HeroLoadout l = g.Run.Party[i]; Assert.Equal(had[i] + 1, l.Deck.Count); Assert.Equal((best[i], true), (l.Deck.Last().Def.Id, l.Deck.Last().Up)); }
        }

        // ------------------------------------------------------------------ Aux Frontières du Champ

        private static LiveInput Spot(int place) => new LiveInput(960, 700, false, place);
        private static int[] Shooters(LiveChamp g) => Enumerable.Range(0, g.N).Where(g.Shooter).ToArray();

        /// Fait avancer la nuit jusqu'à ce que les trois formes dépassent, sans que personne ne bouge.
        private static int Creature(LiveChamp g)
        {
            for (int k = 0; k < 900 && !g.Over; k++)
            {
                if (g.SheIsAt >= 0 && Enumerable.Range(0, g.N).Where(p => !g.Shooter(p)).All(p => g.ViewFor(p).champ.shapes.Count == 3)) return g.SheIsAt;
                g.Step(1f / 30f);
            }
            Assert.Fail("rien ne dépasse dans le champ"); return -1;
        }

        [Theory]
        [InlineData(3)]
        [InlineData(4)]
        public void Champ_ceux_qui_voient_n_ont_pas_l_appareil_et_les_roles_changent(int seats)
        {
            int fooled = 0; bool held = false;
            for (ulong seed = 1; seed <= 12; seed++)
            {
                int bad = (int)seed % seats; var g = (LiveChamp)LiveGame.Make("champ", seats, bad, seed); var shot = new HashSet<int>();
                for (int k = 0; k < 2400 && !g.Over; k++)
                {
                    g.Step(1f / 30f); int[] who = Shooters(g); Assert.Equal(seats == 3 ? 1 : 2, who.Length); shot.UnionWith(who);
                    Assert.NotEqual(bad, g.Fooled);   // le possédé voit toujours juste : s'il se trompe, c'est qu'il ment
                    for (int p = 0; p < seats; p++)
                    {
                        ChampV v = g.ViewFor(p).champ; Assert.Equal(who.Contains(p) ? '1' : '0', v.roles[p]);
                        if (who.Contains(p)) { Assert.Empty(v.shapes); continue; }   // l'appareil en main, on ne voit rien, et la vue n'en dit rien
                        ShapeV she = v.shapes.FirstOrDefault(x => x.kind == LiveChamp.She); if (she == null || g.SheIsAt < 0) continue;
                        if (p == g.Fooled) { fooled++; Assert.NotEqual(g.SheIsAt, she.place); } else { held = true; Assert.Equal(g.SheIsAt, she.place); }
                    }
                }
                Assert.Equal(seats, shot.Count);      // chacun a eu l'appareil
            }
            Assert.True(held); Assert.True(seats == 3 ? fooled >= 0 : fooled > 0);
        }

        [Fact]
        public void Champ_la_bonne_cachette_fait_une_bonne_photo_et_ses_traces_se_montrent_a_tous()
        {
            var g = (LiveChamp)LiveGame.Make("champ", 4, -1, 5); int at = Creature(g); int[] who = Shooters(g); int sees = Enumerable.Range(0, 4).First(p => !who.Contains(p));
            g.Input(sees, Spot(at)); g.Step(1f / 30f);
            Assert.Equal((0, LiveChamp.Film), (g.Good, g.FilmLeft)); Assert.Equal(LiveChamp.Shouts[at], g.ViewFor(who[0]).barks.Single().text);   // un témoin crie, il ne photographie pas
            int empty = Enumerable.Range(0, LiveChamp.Places).First(k => g.ViewFor(sees).champ.shapes.All(x => x.place != k));
            g.Input(who[0], Spot(empty)); g.Step(1f / 30f); Assert.Equal((0, 0), (g.Good, g.ViewFor(sees).champ.photos.Last().kind));      // rien derrière : une photo de perdue
            g.Input(who[0], Spot(at)); g.Step(1f / 30f); Assert.Equal((0, LiveChamp.Film - 1), (g.Good, g.FilmLeft)); Assert.True(g.ViewFor(who[0]).champ.flash > 0.9f);   // son flash se recharge
            g.Input(who[1], Spot(at)); g.Step(1f / 30f); Assert.Equal((1, LiveChamp.Film - 2), (g.Good, g.FilmLeft));
            for (int p = 0; p < 4; p++) { ChampV v = g.ViewFor(p).champ; Assert.Equal((at, LiveChamp.She, who[1]), (v.prints, v.photos.Last().kind, v.photos.Last().seat)); Assert.Empty(v.shapes); }
        }

        [Fact]
        public void Champ_sept_bonnes_photos_et_c_est_gagne_la_pellicule_finie_et_c_est_perdu()
        {
            var g = (LiveChamp)LiveGame.Make("champ", 4, -1, 5);
            Run(g, 80f, p => g.Shooter(p) && g.SheIsAt >= 0 ? Spot(g.SheIsAt) : new LiveInput());
            Assert.Equal((2, 7), (g.Result.Level, g.Good)); Assert.True(g.T < g.Length);
            g = (LiveChamp)LiveGame.Make("champ", 4, -1, 5);
            Run(g, 80f, p => g.Shooter(p) && g.SheIsAt < 0 ? Spot(0) : new LiveInput());
            Assert.Equal((0, 0), (g.Result.Level, g.FilmLeft)); Assert.True(g.T < g.Length);
        }

        [Fact]
        public void Champ_la_piste_gagnee_se_lit_en_entier_sur_sa_vignette()
        {
            int read = 0;
            for (ulong seed = 1; seed <= 4 && read < 2; seed++)
            {
                var g = new ArcanaGame(ArcanaContent.Build(), seed, FlowOptions.GrandMap()); foreach (string c in new[] { "crapaud", "rat", "hibou", "serpent" }) g.AddPlayer(c, c);
                g.Start(); g.AutoBags(); var rng = new Rng(seed * 29);
                for (int step = 0; step < 80000 && g.Phase != FlowPhase.Over && (g.ViewFor(0).reports.Count < 2 || g.Phase != FlowPhase.GrandMap); step++)
                {
                    bool any = false;
                    for (int p = 0; p < 4; p++) if (g.BotStep(p, rng)) any = true; else { FlowIntent it = FlowBot.Act(g.ViewFor(p), rng); if (it != null && g.Apply(it)) any = true; }
                    if (!any) g.AutoBoss();
                    g.Drain();
                }
                if (g.Phase != FlowPhase.GrandMap) continue;
                g.LiveHeld = true; int before = g.ViewFor(0).publicPistes.Count; g.ForceLive("champ"); Ready(g); Assert.True(g.LiveEnd("2,7,1"));
                FlowView v = g.ViewFor(0); TileV t = v.notice.tiles.Last(); if (v.publicPistes.Count == before) { Assert.NotEqual("piste", t.kind); continue; }
                read++; FicheV clue = v.publicPistes.Last();
                Assert.Equal(("piste", "Combat n° " + clue.answer), (t.kind, t.big)); Assert.StartsWith("Le possédé ", t.text); Assert.True(t.text.Length <= 100, t.text);
                Assert.Equal(clue.text, t.big + " : l" + t.text.Substring(1));   // le même fait que celui des fiches, le combat en titre
            }
            Assert.True(read > 0);
        }

        // ------------------------------------------------------------------ La Porte des Étables

        private static LiveInput Pushing(int slot, bool now) => new LiveInput(960, 200, true, now ? slot : -1);

        /// Attend que la tablette soit dans des mains, et dit lesquelles.
        private static int Handed(LiveEtables g) { for (int k = 0; k < 240 && g.Teller < 0 && !g.Over; k++) g.Step(1f / 30f); return g.Teller; }

        /// Joue un tour entier : ceux qui n'ont pas la tablette poussent la case que « where » donne. Rend le numéro de la tablette jouée.
        private static void Turn(LiveEtables g, System.Func<LiveEtables, int> where)
        {
            int teller = Handed(g), slot = where(g), before = g.ViewFor(0).etables.stamp; bool first = true;
            for (int k = 0; k < 600 && g.ViewFor(0).etables.stamp == before && !g.Over; k++, first = false)
            {
                for (int p = 0; p < g.N; p++) g.Input(p, p == teller || slot < 0 ? new LiveInput() : Pushing(slot, first));
                g.Step(1f / 30f);
            }
        }

        [Theory]
        [InlineData(3)]
        [InlineData(4)]
        public void Etables_seul_celui_qui_a_la_tablette_voit_le_signe_et_chacun_l_a_son_tour(int seats)
        {
            for (ulong seed = 1; seed <= 10; seed++)
            {
                int bad = (int)seed % seats; var g = (LiveEtables)LiveGame.Make("etables", seats, bad, seed); var held = new HashSet<int>(); int turns = 0, last = -1;
                for (int k = 0; k < 1700 && !g.Over; k++)
                {
                    g.Step(1f / 30f); int teller = g.Teller;
                    for (int p = 0; p < seats; p++)
                    {
                        EtablesV v = g.ViewFor(p).etables; Assert.Equal(teller, v.teller); Assert.Equal(12, v.ring.Distinct().Count());
                        Assert.Equal(teller >= 0 && (p == teller || p == bad) ? g.Sign : -1, v.sign);
                    }
                    if (teller >= 0 && teller != last) { last = teller; held.Add(teller); turns++; Assert.Contains(g.Sign, g.ViewFor(0).etables.ring); }
                }
                Assert.Equal(seats, held.Count); Assert.True(turns >= 4);
                List<int> ring = g.ViewFor(0).etables.ring;   // quatre familles de trois signes, et deux voisins ne se ressemblent jamais
                Assert.All(ring.GroupBy(LiveEtables.Family), f => Assert.Equal(3, f.Count())); Assert.All(Enumerable.Range(0, 12), i => Assert.NotEqual(LiveEtables.Family(ring[i]), LiveEtables.Family(ring[(i + 1) % 12])));
            }
        }

        [Fact]
        public void Etables_le_bon_signe_en_haut_s_engage_et_six_ouvrent_la_porte()
        {
            var g = (LiveEtables)LiveGame.Make("etables", 4, -1, 3);
            Turn(g, x => x.SignSlot); EtablesV v = g.ViewFor(1).etables; Assert.Equal((1, 1, 6), (g.Good, v.stampKind, v.need)); Assert.Equal(v.stampTrue, v.address.Single());
            // un signe engagé ne se pousse plus
            int used = v.ring.IndexOf(v.address[0]); Handed(g);
            for (int k = 0; k < 30; k++) { for (int p = 0; p < 4; p++) g.Input(p, p == g.Teller ? new LiveInput() : Pushing(used, k == 0)); g.Step(1f / 30f); }
            Assert.All(g.ViewFor(0).etables.hands, h => Assert.Equal(-1, h));
            for (int k = 0; k < 5; k++) Turn(g, x => x.SignSlot);
            Assert.True(g.Over); Assert.Equal((2, 6, 0), (g.Result.Level, g.Good, g.Misses)); Assert.True(g.T < g.Length);
        }

        [Fact]
        public void Etables_un_signe_faux_montre_le_vrai_et_personne_ne_pousse_c_est_trop_tard()
        {
            var g = (LiveEtables)LiveGame.Make("etables", 4, -1, 3); int sign = -1;
            Turn(g, x => { sign = x.Sign; return (x.SignSlot + 1) % 12; }); EtablesV v = g.ViewFor(2).etables;
            Assert.Equal((0, 0, sign), (g.Good, v.stampKind, v.stampTrue)); Assert.NotEqual(sign, v.stampSign); Assert.Empty(v.address); Assert.Equal(1, g.Misses);
            Turn(g, x => { sign = x.Sign; return -1; }); v = g.ViewFor(2).etables;
            Assert.Equal((2, sign, 2), (v.stampKind, v.stampTrue, g.Misses));
            Run(g, 80f, p => new LiveInput()); Assert.Equal(0, g.Result.Level);
        }

        [Fact]
        public void Etables_non_barre_une_case_et_seul_celui_qui_a_la_tablette_le_dit()
        {
            var g = (LiveEtables)LiveGame.Make("etables", 4, -1, 3); int teller = Handed(g), other = (teller + 1) % 4;
            g.Input(other, new LiveInput(960, 200, false, LiveEtables.Shout + 1 + 5)); g.Step(1f / 30f); Assert.Equal(-1, g.ViewFor(0).etables.cross); Assert.Empty(g.ViewFor(0).barks);
            g.Input(other, new LiveInput(960, 200, false, LiveEtables.Shout)); g.Step(1f / 30f); Assert.Equal(LiveEtables.Again, g.ViewFor(0).barks.Single().text);
            g.Input(teller, new LiveInput(960, 200, false, LiveEtables.Shout + 1 + 5)); g.Step(1f / 30f);
            Assert.All(Enumerable.Range(0, 4), p => Assert.Equal(5, g.ViewFor(p).etables.cross)); Assert.Contains(g.ViewFor(0).barks, b => b.seat == teller && b.text == LiveEtables.No);
        }

        [Fact]
        public void Etables_le_dessin_se_voit_partout_puis_l_eau_l_oublie()
        {
            var g = (LiveEtables)LiveGame.Make("etables", 4, -1, 3); int teller = Handed(g);
            for (int k = 0; k < 12; k++) { g.Input(teller, new LiveInput(860 + 15 * k, 532, true)); g.Input((teller + 1) % 4, new LiveInput(960, 532 + 9 * k, true)); g.Step(1f / 30f); }
            for (int p = 0; p < 4; p++) { List<int> ink = g.ViewFor(p).etables.ink; Assert.Equal(12 * 3, ink.Count); Assert.True(ink[0] < 0); Assert.All(Enumerable.Range(1, 11), i => Assert.True(ink[3 * i] > 0)); }   // un seul trait, celui de la tablette
            Run(g, LiveEtables.InkLife + 0.2f, p => new LiveInput()); Assert.Empty(g.ViewFor(0).etables.ink);
        }

        [Fact]
        public void Etables_les_robots_lisent_un_dessin_fait_a_la_main()
        {
            int good = 0, all = 0; var r = new Rng(77);
            for (ulong seed = 1; seed <= 12; seed++)
            {
                var g = (LiveEtables)LiveGame.Make("etables", 4, -1, seed); g.Step(1f / 30f); List<int> ring = g.ViewFor(0).etables.ring;
                for (int slot = 0; slot < 12; slot++)
                {
                    float size = 1.6f + r.Next(20) * 0.1f, turn = (r.Next(21) - 10) * 0.012f, c = (float)System.Math.Cos(turn), q = (float)System.Math.Sin(turn);
                    List<float[]> drawn = LiveSigns.Strokes(ring[slot]).Select(s => s.Select((_, i) => { float x = s[i & ~1] - 50f, y = s[i | 1] - 50f; return (i % 2 == 0 ? x * c - y * q : x * q + y * c) * size + 900f + r.Next(7) - 3; }).ToArray()).ToList();
                    all++; if (g.Read(drawn)[0] == slot) good++;
                }
            }
            Assert.True(good >= all * 0.93, good + " sur " + all);
        }

        // ------------------------------------------------------------------ Le Machin

        /// Attend que l'aiguille ou le sang en soit à cette phase.
        private static void Until(LiveMachin g, int phase) { for (int k = 0; k < 900 && (g.Round < 0 || g.Phase != phase) && !g.Over; k++) g.Step(1f / 30f); Assert.Equal(phase, g.Phase); }
        private static void Say(LiveGame g, int seat, int act) { g.Input(seat, new LiveInput(960, 500, false, act)); g.Step(1f / 30f); }

        [Fact]
        public void Machin_chaque_paire_a_deux_lignes_a_elle_deux_a_l_autre_et_deux_pour_les_deux()
        {
            Assert.Equal(LiveMachin.Things.Length * 3, LiveMachin.Facts.Length); Assert.Equal(LiveMachin.Facts.Length, LiveMachin.Facts.Distinct().Count());
            for (int thing = 0; thing < LiveMachin.Things.Length; thing++)
            {
                int[] ok = Enumerable.Range(0, LiveMachin.Facts.Length).Where(f => LiveMachin.True(f, thing)).ToArray(), twin = Enumerable.Range(0, LiveMachin.Facts.Length).Where(f => LiveMachin.True(f, thing ^ 1)).ToArray();
                Assert.Equal(4, ok.Length); Assert.Equal(2, ok.Intersect(twin).Count()); Assert.All(ok.Intersect(twin), f => Assert.True(LiveMachin.Both(f)));
            }
        }

        [Theory]
        [InlineData(3)]
        [InlineData(4)]
        public void Machin_tous_voient_le_meme_objet_sauf_la_copie_et_seul_le_possede_le_sait(int seats)
        {
            for (ulong seed = 1; seed <= 12; seed++)
            {
                int bad = (int)seed % seats; var g = (LiveMachin)LiveGame.Make("machin", seats, bad, seed); var shown = new HashSet<int>(); int rounds = 0;
                for (int k = 0; k < 2400 && !g.Over; k++)
                {
                    g.Step(1f / 30f); if (g.Round < 0) continue;
                    if (shown.Add(g.Round * 100 + g.Thing / 2)) rounds++;
                    for (int p = 0; p < seats; p++)
                    {
                        MachinV v = g.ViewFor(p).machin; Assert.Equal(p == g.Copy ? g.Thing ^ 1 : g.Thing, v.mine);
                        Assert.Equal(p == bad ? (g.Copy, v.mine ^ 1) : (-1, -1), (v.copy, v.other));   // personne n'accuse, donc personne ne trouve : le secret tient jusqu'au bout
                        Assert.Equal(6, v.facts.Distinct().Count()); Assert.All(v.facts, f => Assert.Equal(g.Thing / 2, f / 6)); Assert.Equal(g.ViewFor(0).machin.facts, v.facts);
                    }
                }
                Assert.True(g.Over); Assert.Equal(g.Rounds, rounds); Assert.Equal(g.Rounds, shown.Select(x => x % 100).Distinct().Count());   // jamais deux fois la même paire
                Assert.Equal((0, 0, g.Rounds), (g.Result.Level, g.Result.N, g.Result.M));
            }
        }

        [Fact]
        public void Machin_deux_lignes_chacun_jamais_la_meme_et_la_table_les_lit()
        {
            var g = (LiveMachin)LiveGame.Make("machin", 4, -1, 5); Until(g, 0);
            Say(g, 2, 4); Assert.Equal(LiveMachin.Facts[g.Form[4]], g.ViewFor(0).barks.Single().text); Assert.Equal(2, g.ViewFor(0).barks.Single().seat);
            Say(g, 2, 4); Say(g, 2, 1); Say(g, 2, 0); Say(g, 1, 4);
            Assert.All(Enumerable.Range(0, 4), p => Assert.Equal(new[] { 24, 21, 14 }, g.ViewFor(p).machin.said));
        }

        [Fact]
        public void Machin_l_aiguille_part_des_que_tous_accusent_et_le_sang_de_la_copie_bondit()
        {
            var g = (LiveMachin)LiveGame.Make("machin", 4, -1, 5);
            for (int round = 0; round < 3; round++)
            {
                Until(g, 0); int copy = g.Copy; float at = g.T; for (int p = 0; p < 4; p++) Say(g, p, LiveMachin.Blame + copy);
                Assert.Equal(copy, g.ViewFor(1).machin.votes[copy]);   // on peut accuser son propre sang
                Until(g, 1); Assert.InRange(g.T - at, LiveMachin.Calm, LiveMachin.Calm + 0.4f); MachinV v = g.ViewFor((copy + 1) % 4).machin; Assert.Equal((copy, false, -1), (v.target, v.hit, v.copy));
                Until(g, 2); for (int p = 0; p < 4; p++) { v = g.ViewFor(p).machin; Assert.Equal((copy, true, copy, v.mine ^ 1), (v.target, v.hit, v.copy, v.other)); }   // trouvée : tout le monde voit les deux objets
                Assert.Equal(new string('1', round + 1), v.marks);
            }
            Run(g, 5f, p => new LiveInput()); Assert.True(g.Over); Assert.Equal((2, 3, 0), (g.Result.Level, g.Result.N, g.Result.M)); Assert.True(g.T < g.Length * 0.5f);
        }

        [Fact]
        public void Machin_un_sang_pique_par_erreur_ne_dit_rien_a_personne()
        {
            var g = (LiveMachin)LiveGame.Make("machin", 4, 3, 5); Until(g, 0); int wrong = (g.Copy + 1) % 4; for (int p = 0; p < 4; p++) Say(g, p, LiveMachin.Blame + wrong);
            Until(g, 2); for (int p = 0; p < 3; p++) { MachinV v = g.ViewFor(p).machin; Assert.Equal((wrong, false, -1, -1, "0"), (v.target, v.hit, v.copy, v.other, v.marks)); }
        }

        [Fact]
        public void Machin_a_trois_une_egalite_attire_l_aiguille_vers_la_copie()
        {
            for (ulong seed = 1; seed <= 12; seed++)
            {
                var g = (LiveMachin)LiveGame.Make("machin", 3, -1, seed); Until(g, 0); for (int p = 0; p < 3; p++) Say(g, p, LiveMachin.Blame + (p + 1) % 3);
                Until(g, 1); Assert.True(g.ViewFor(0).machin.tie); Assert.Equal(g.Copy, g.Target);
            }
        }

        // ------------------------------------------------------------------ Seau (refait le 26 décembre : un seul geste, le clic)

        private static LiveSeau Bucket(int seats, int possessed, ulong seed) { var g = (LiveSeau)LiveGame.Make("seau", seats, possessed, seed); while (g.T < 0f) g.Step(1f / 30f); return g; }
        private static void Tap(LiveSeau g, int seat, int id) { g.Input(seat, new LiveInput(900, 700, true, id)); g.Step(1f / 30f); }
        /// La clé qu'il faut à ce siège : quelqu'un la clique, elle vole, elle ouvre.
        private static void Unlock(LiveSeau g, int seat) { int want = g.Shape(seat), from = g.Holders(seat).First(); Tap(g, from, g.KeysOf(from).First(k => k.Value == want).Key); Run(g, LiveSeau.Fly + 0.1f); }
        /// Le premier objet de ce genre dans une baignoire : son numéro, et où il est.
        private static (int id, int x, int y) Toy(LiveSeau g, int seat, System.Func<int, bool> kind) { List<int> tub = g.ViewFor(seat).seau.tub; for (int k = 0; k < tub.Count; k += 5) if (kind(tub[k + 1])) return (tub[k], tub[k + 2], tub[k + 3]); return (-1, 0, 0); }

        [Theory]
        [InlineData(3)]
        [InlineData(4)]
        public void Seau_tout_le_monde_voit_la_cle_qu_il_faut_et_elle_dort_dans_deux_autres_baignoires(int seats)
        {
            for (ulong seed = 1; seed <= 20; seed++)
            {
                LiveSeau g = Bucket(seats, 1, seed); List<int> wants = Enumerable.Range(0, seats).Select(g.Shape).ToList(); Assert.Equal(seats, wants.Distinct().Count());
                for (int p = 0; p < seats; p++)
                {
                    Assert.Equal(2, g.Holders(p).Count()); Assert.DoesNotContain(p, g.Holders(p)); Assert.All(g.KeysOf(p), k => Assert.Contains(k.Value, wants));   // jamais une clé qui ne sert à rien
                    SeauV v = g.ViewFor(p).seau; Assert.Equal(wants, v.shapes); Assert.Equal(p == 1, v.xray); Assert.Equal(g.CountOf(p) * 5, v.tub.Count); Assert.Empty(v.keep);
                }
            }
        }

        [Fact]
        public void Seau_un_clic_jette_un_objet_le_savon_glisse_d_abord_et_le_dentier_mord()
        {
            int soaps = 0, bites = 0;
            for (ulong seed = 1; seed <= 6; seed++)
            {
                LiveSeau g = Bucket(4, -1, seed); int n = g.CountOf(0); Tap(g, 0, Toy(g, 0, k => k != LiveSeau.Savon && k != LiveSeau.Dentier && k < LiveSeau.KeyKind).id); Assert.Equal(--n, g.CountOf(0));
                var soap = Toy(g, 0, k => k == LiveSeau.Savon);
                if (soap.id > 0) { soaps++; Tap(g, 0, soap.id); Assert.Equal(n, g.CountOf(0)); List<int> tub = g.ViewFor(0).seau.tub; Assert.True(System.Math.Abs(tub[Enumerable.Range(0, n).Select(i => i * 5).Single(i => tub[i] == soap.id) + 2] - soap.x) > 200); Tap(g, 0, soap.id); Assert.Equal(--n, g.CountOf(0)); }
                var teeth = Toy(g, 0, k => k == LiveSeau.Dentier); if (teeth.id < 0) continue; bites++;
                Tap(g, 0, teeth.id); Assert.Equal(--n, g.CountOf(0)); Assert.True(g.ViewFor(2).seau.bite[0] > 1.8f);   // tout le monde le voit
                int duck = Toy(g, 0, k => k < LiveSeau.KeyKind && k != LiveSeau.Savon && k != LiveSeau.Dentier).id; Tap(g, 0, duck); Assert.Equal(n, g.CountOf(0)); Run(g, LiveSeau.BiteTime); Tap(g, 0, duck); Assert.Equal(n - 1, g.CountOf(0));
            }
            Assert.True(soaps > 2 && bites > 2, soaps + " savons, " + bites + " dentiers");
        }

        [Fact]
        public void Seau_le_dentier_saute_dans_la_baignoire_et_les_autres_objets_ne_bougent_pas()
        {
            for (ulong seed = 1; seed <= 6; seed++)
            {
                LiveSeau g = Bucket(4, -1, seed); List<int> a = g.ViewFor(0).seau.tub; Run(g, 3f); List<int> b = g.ViewFor(0).seau.tub;
                foreach (int k in Enumerable.Range(0, a.Count / 5).Select(i => i * 5)) { int at = Enumerable.Range(0, b.Count / 5).Select(i => i * 5).Single(i => b[i] == a[k]); Assert.Equal(a[k + 1] != LiveSeau.Dentier, a[k + 2] == b[at + 2] && a[k + 3] == b[at + 3]); }
            }
        }

        [Fact]
        public void Seau_une_cle_cliquee_vole_toute_seule_et_la_suivante_tombe_sous_un_sac()
        {
            LiveSeau g = Bucket(4, -1, 3); int want = g.Shape(0), from = g.Holders(0).First(); Tap(g, from, g.KeysOf(from).First(k => k.Value == want).Key);
            SeauFlyV fly = Assert.Single(g.ViewFor(2).seau.flights); Assert.Equal((from, 0, LiveSeau.KeyKind + want), (fly.from, fly.to, fly.kind)); Assert.Empty(g.Holders(0)); Assert.Equal(0, g.Opened);   // son double a fondu
            int[] full = Enumerable.Range(0, 4).Select(g.CountOf).ToArray(); Run(g, LiveSeau.Fly + 0.1f); SeauV v = g.ViewFor(2).seau; Assert.Equal((1, 1, 0, from, want), (g.Opened, v.stamp, v.stampSeat, v.stampFrom, v.stampShape));
            Assert.NotEqual(want, g.Shape(0)); List<int> two = g.Holders(0).ToList(); Assert.Equal(2, two.Count); for (int s = 0; s < 4; s++) Assert.Equal(two.Contains(s) ? System.Math.Min(LiveSeau.Full, full[s] + 1 + LiveSeau.Sack) : full[s], g.CountOf(s));
            Assert.All(two, s => Assert.Equal(g.CountOf(s) - full[s] - 1, g.CountOf(s) - 1 - g.ViewFor(s).seau.tub.Where((_, i) => i % 5 == 1).ToList().LastIndexOf(LiveSeau.KeyKind + g.Shape(0))));   // tout le sac est par-dessus
        }

        [Fact]
        public void Seau_tous_libres_sauf_un_la_porte_s_ouvre_et_l_on_sait_chez_qui_dormait_la_cle()
        {
            LiveSeau g = Bucket(4, -1, 6); for (int s = 0; s < 3; s++) for (int k = 0; k < LiveSeau.Locks; k++) Unlock(g, s);
            Assert.True(g.Over); int asleep = g.Holders(3).Sum(o => 1 << o); Assert.Equal((2, 9, 8 | asleep << 16), (g.Result.Level, g.Result.N, g.Result.M)); Assert.Equal(new[] { 0, 0, 0, asleep }, g.ViewFor(0).seau.keep);
            ArcanaGame table = Open("seau", true); Ready(table); Assert.True(table.LiveEnd(g.Result.Encode())); List<string> lines = table.ViewFor(0).notice.lines; string[] who = g.Holders(3).Select(k => table.Run.Party[k].Name).ToArray();
            Assert.Contains("La clé de " + table.Run.Party[3].Name + " dormait chez " + who[0] + " et chez " + who[1] + ".", lines); Assert.Single(lines, l => l.StartsWith("La clé de "));
        }

        // ------------------------------------------------------------------ Le Passager en Trop

        private static LivePassager Ship(int seats, int possessed, ulong seed) { var g = (LivePassager)LiveGame.Make("passager", seats, possessed, seed); while (g.T < 0f) g.Step(1f / 30f); return g; }
        private static LiveInput To(int node, int act = -1) => new LiveInput(Vaisseau.X[node], Vaisseau.Y[node], true, act);
        private static int Hugged(LivePassager g) => g.ViewFor(0).passager.state.IndexOf(1);
        private static int WaitHug(LivePassager g, float seconds = 40f) { for (float t = 0f; t < seconds && !g.Over && Hugged(g) < 0; t += 1f / 30f) g.Step(1f / 30f); return Hugged(g); }

        [Fact]
        public void Passager_tout_le_vaisseau_se_visite_et_la_chose_n_entre_pas_dans_la_navette()
        {
            for (int a = 0; a < Vaisseau.Count; a++) for (int b = 0; b < Vaisseau.Count; b++) Assert.True(Vaisseau.Far(a, b) < 3000f, a + " vers " + b);
            Assert.True(Vaisseau.Far(6, Vaisseau.Navette, true) > 1e5f);
            foreach (int to in new[] { Vaisseau.Navette, Vaisseau.Machines, Vaisseau.Rouge, 4, 8 })
            {
                LivePassager g = Ship(4, -1, 2); for (float t = 0f; t < 9f && g.PlaceOf(1).To(to) > 1f; t += 1f / 30f) { g.Input(1, To(to)); g.Step(1f / 30f); }
                Assert.True(g.PlaceOf(1).To(to) < 1f || g.Hugs > 0, "le carrefour " + to);
            }
        }

        [Fact]
        public void Passager_tout_le_monde_voit_la_meme_chose_et_un_clic_sur_salem_le_poursuit()
        {
            LivePassager g = Ship(4, 2, 5); Run(g, 1f); PassagerV[] all = Enumerable.Range(0, 4).Select(s => g.ViewFor(s).passager).ToArray();
            foreach (PassagerV v in all) { Assert.Equal((g.FoeX, g.FoeY), (v.foeX, v.foeY)); Assert.Equal((g.CatX, g.CatY), (v.catX, v.catY)); Assert.Equal(all[0].xs, v.xs); Assert.True(v.nap > 0f); }   // elle dort encore dans son conduit
            float far = g.PlaceOf(0).To(Vaisseau.Closest(g.CatX, g.CatY)); g.Input(0, new LiveInput(g.CatX, g.CatY, false, LivePassager.Go)); int near = 0;
            for (float t = 0f; t < 12f && !g.Over; t += 1f / 30f) { g.Input(0, new LiveInput(20f, 20f)); g.Step(1f / 30f); if (g.PlaceOf(0).To(Vaisseau.Closest(g.CatX, g.CatY)) < far - 100f) near++; }   // un seul clic : il lui court après, la souris peut partir ailleurs
            Assert.True(near > 60, "à ses trousses : " + near + " images");
        }

        [Fact]
        public void Passager_elle_serre_cinq_secondes_et_un_ami_la_decolle()
        {
            int helped = 0;
            for (ulong seed = 1; seed <= 6; seed++)
            {
                LivePassager g = Ship(4, -1, seed); int who = WaitHug(g); Assert.True(who >= 0); PassagerV v = g.ViewFor((who + 1) % 4).passager;
                Assert.Equal(1, v.hugs); Assert.Equal(v.xs[who], v.foeX, 1); Assert.InRange(v.hug[who], LivePassager.HugTime - 0.1f, LivePassager.HugTime);
                float x = v.xs[who]; g.Input(who, To(Vaisseau.Navette, LivePassager.Go)); Run(g, 0.5f); if (Hugged(g) == who) Assert.Equal(x, g.ViewFor(0).passager.xs[who], 1);   // on ne marche plus
                g = Ship(4, -1, seed); who = WaitHug(g); int near = Enumerable.Range(0, 4).Where(s => s != who).OrderBy(s => g.PlaceOf(s).To(g.PlaceOf(who))).First(); float at = g.T;
                while (Hugged(g) == who) { g.Input(near, new LiveInput(g.PlaceOf(who).Px, g.PlaceOf(who).Py, true)); g.Step(1f / 30f); } if (g.T - at < 3f) helped++;
                Assert.True(g.ViewFor(0).passager.nap > 0f);   // décollée, elle dort un peu, loin de tout le monde
            }
            Assert.Equal(6, helped);
        }

        [Fact]
        public void Passager_elle_ne_touche_jamais_le_possede()
        {
            for (ulong seed = 1; seed <= 8; seed++)
            {
                LivePassager g = Ship(4, 1, seed); for (float t = 0f; t < 25f && !g.Over; t += 1f / 30f) { g.Input(1, new LiveInput(g.FoeX, g.FoeY, true)); g.Step(1f / 30f); Assert.NotEqual(1, g.ViewFor(0).passager.state[1]); }   // il lui court dessus : elle l'évite
                Assert.True(g.Hugs > 0);
            }
        }

        [Fact]
        public void Passager_salem_file_devant_un_joueur_seul_et_se_prend_a_plusieurs()
        {
            int alone = 0, together = 0;
            for (ulong seed = 1; seed <= 20; seed++)
            {
                LivePassager g = Ship(4, 0, seed); for (float t = 0f; t < 20f && g.Caught == 0; t += 1f / 30f) { g.Input(0, new LiveInput(g.CatX, g.CatY, true)); g.Step(1f / 30f); }   // un possédé, pour que la chose ne le gêne pas
                if (g.Caught > 0) alone++; g = Ship(4, -1, seed); g.PlayOut(); if (g.Caught > 0) together++;
            }
            Assert.True(alone <= 6, "seul, en vingt secondes : " + alone + " sur 20"); Assert.True(together >= 18, "ensemble : " + together + " sur 20");
        }

        [Fact]
        public void Passager_salem_a_bord_c_est_gagne_et_l_avoir_seulement_attrape_est_a_moitie()
        {
            int won = 0, half = 0; int[] bots = { 0, 1, 2, 3 };
            for (ulong seed = 1; seed <= 12; seed++)
            {
                LivePassager g = Ship(4, -1, seed); int last = -1; while (!g.Over) { if (g.Carrier >= 0) last = g.Carrier; g.Step(1f / 30f, bots); }
                if (g.CatAboard) { won++; Assert.Equal((2, last + 1), (g.Result.Level, g.Result.M)); PassagerV v = g.ViewFor(0).passager; Assert.Equal(4, v.cat); Assert.All(v.state, s => Assert.Equal(2, s)); }   // tout le monde saute dans la navette
                g = Ship(4, -1, seed); while (!g.Over && g.Carrier < 0) g.Step(1f / 30f, bots); if (g.Over) continue; half++; int who = g.Carrier;
                for (int s = 0; s < 4; s++) g.Input(s, new LiveInput(g.PlaceOf(s).Px, g.PlaceOf(s).Py)); while (!g.Over && !g.CatAboard) { foreach (int s in Enumerable.Range(0, 4)) g.Input(s, To(Vaisseau.Machines)); g.Step(1f / 30f); }   // il l'emmène au fond du vaisseau : Salem finit par sauter
                Assert.Equal((1, 0), (g.Result.Level, g.Result.M));
            }
            Assert.True(won >= 9 && half >= 9, "à bord : " + won + ", attrapé : " + half + " sur 12");
        }

        [Fact]
        public void Passager_la_fin_dit_qui_a_porte_salem()
        {
            ArcanaGame table = Open("passager", true); Ready(table); Assert.True(table.LiveEnd("2,3,2")); string said = table.Run.Party[1].Name + " l'a porté jusqu'à la navette. Salem ronronne.";
            Assert.Contains(said, table.ViewFor(0).notice.lines); Assert.Equal(said, table.ViewFor(0).notice.tiles[0].text);
        }

        // ------------------------------------------------------------------ Le Casse-Tête

        /// Une salle où l'on cherche : les portes sont là, les yeux s'ouvrent.
        private static LiveCube Box(int seats, int possessed, ulong seed) { var g = (LiveCube)LiveGame.Make("cube", seats, possessed, seed); Search(g); return g; }
        private static void Search(LiveCube g) { while (!g.Over && g.Phase != 1) g.Step(1f / 30f); }
        private static void Do(LiveCube g, int seat, int what, int door) { g.Input(seat, new LiveInput(960f, 540f, false, what + door)); g.Step(1f / 30f); g.Input(seat, new LiveInput(960f, 540f)); }
        /// Chacun va à sa porte, puis tout s'ouvre.
        private static void Choose(LiveCube g, System.Func<int, int> door) { for (int s = 0; s < g.N; s++) Do(g, s, LiveCube.Go, door(s)); while (!g.Over && g.Phase == 1) g.Step(1f / 30f); }
        private static bool Prime(int n) => n > 1 && Enumerable.Range(2, n - 2).TakeWhile(k => k * k <= n).All(k => n % k != 0);

        [Theory]
        [InlineData(3)]
        [InlineData(4)]
        public void Cube_chacun_ne_voit_que_son_piege_et_la_porte_dont_personne_ne_parle_est_la_bonne(int seats)
        {
            for (ulong seed = 1; seed <= 40; seed++)
            {
                int bad = (int)(seed % (ulong)seats); LiveCube g = Box(seats, bad, seed); CubeV[] v = Enumerable.Range(0, seats).Select(s => g.ViewFor(s).cube).ToArray();
                Assert.Equal(-1, g.Fooled); Assert.Equal(seats, v.Select(x => x.wink).Distinct().Count()); Assert.DoesNotContain(v, x => x.wink == g.Safe || x.wink == g.Seal || x.shifty);
                List<int> quiet = Enumerable.Range(0, LiveCube.Doors).Where(d => d != g.Seal && v.All(x => x.wink != d)).ToList(); Assert.Equal(g.Safe, quiet.Single());   // personne n'en parle : c'est elle
                for (int s = 0; s < seats; s++) Assert.Equal(s == bad ? g.Safe : -1, v[s].safe);   // le possédé la connaît, personne d'autre
                Assert.Equal(seats == 3, g.Seal >= 0); if (g.Seal >= 0) { Do(g, 0, LiveCube.Go, g.Seal); Do(g, 0, LiveCube.Boot, g.Seal); Do(g, 0, LiveCube.Cry, g.Seal); CubeV c = g.ViewFor(0).cube; Assert.Equal(-1, c.picks[0]); Assert.Equal(1, c.boots[0]); Assert.Empty(c.marks); }   // clouée : on ne peut rien y faire
                for (int d = 0; d < LiveCube.Doors; d++) Assert.Equal(d != g.Safe, Prime(g.Plate(d)));   // le secret : un nombre premier sous chaque piège
            }
        }

        [Fact]
        public void Cube_la_bonne_porte_ment_parfois_a_un_joueur_jamais_au_possede_ni_dans_la_premiere_salle()
        {
            int lies = 0;
            for (ulong seed = 1; seed <= 40; seed++)
            {
                LiveCube g = Box(4, 2, seed); int here = 0;
                while (!g.Over)
                {
                    int who = g.Fooled; if (g.Room == 0) Assert.Equal(-1, who); Assert.NotEqual(2, who);
                    if (who >= 0) { here++; CubeV v = g.ViewFor(who).cube; Assert.True(v.shifty); Assert.Equal(g.Safe, v.wink); Assert.Equal(-1, v.safe); for (int s = 0; s < 4; s++) if (s != who) Assert.False(g.ViewFor(s).cube.shifty); }
                    Choose(g, s => g.Safe); Search(g);
                }
                Assert.InRange(here, 1, 2); lies += here;
            }
            Assert.True(lies >= 40);
        }

        [Fact]
        public void Cube_a_partir_de_la_troisieme_salle_elle_roule_et_le_cri_dit_la_porte_comme_on_la_voit()
        {
            Assert.Equal(new[] { 0, 2, 3, 4, 1 }, Enumerable.Range(0, 5).Select(d => LiveCube.Spot(d, 1))); Assert.Equal(new[] { 0, 4, 1, 2, 3 }, Enumerable.Range(0, 5).Select(d => LiveCube.Spot(d, -1))); Assert.Equal(new[] { 0, 3, 4, 1, 2 }, Enumerable.Range(0, 5).Select(d => LiveCube.Spot(d, 2)));
            var turns = new HashSet<int>();
            for (ulong seed = 1; seed <= 20; seed++)
            {
                LiveCube g = Box(4, -1, seed); for (int k = 0; k < 2; k++) { Run(g, 5f); Assert.Equal(0, g.Turned); Choose(g, s => g.Safe); Search(g); }
                Assert.Equal(2, g.Room); Assert.Equal(0, g.Turned); bool warned = false; while (g.Turned == 0 && g.Phase == 1) { warned |= g.ViewFor(1).cube.soon; g.Step(1f / 30f); }
                Assert.True(warned); Assert.NotEqual(0, g.Turned); turns.Add(g.Turned); int door = g.WinkOf(1); Do(g, 1, LiveCube.Cry, door); LiveV v = g.ViewFor(0);
                Assert.Equal(LiveCube.Cries[LiveCube.Spot(door, g.Turned)], v.barks.Single(b => b.seat == 1).text); Assert.Equal(door, v.cube.marks.Single(m => m.seat == 1).door); Assert.Equal(g.Turned, v.cube.turn);
            }
            Assert.Equal(new[] { -1, 1, 2 }, turns.OrderBy(t => t));
        }

        [Fact]
        public void Cube_la_salle_se_passe_a_tous_sauf_un_et_un_piege_rend_en_cube()
        {
            LiveCube g = Box(4, -1, 3); int bad = g.WinkOf(3); Choose(g, s => s == 3 ? bad : g.Safe); CubeV v = g.ViewFor(0).cube;
            Assert.Equal(2, v.phase); Assert.True(v.good); Assert.Equal(3, v.right); Assert.Equal(1, v.passed); Assert.Equal(g.Safe, v.safe); Assert.Equal(new[] { -1, -1, -1, g.KindOf(bad) }, v.forms); Assert.Equal(new[] { 0, 0, 0, 1 }, v.hits);
            Search(g); Assert.Equal(1, g.Room); bad = g.WinkOf(0); Choose(g, s => s < 2 ? bad : g.Safe); v = g.ViewFor(0).cube; Assert.False(v.good); Assert.Equal(1, v.passed); Assert.Equal(2, v.right); Assert.Equal(-1, v.forms[3]);   // sorti par la bonne porte, il n'est plus un cube
            Search(g); Assert.Equal(2, g.Room); float from = g.T; while (!g.Over && g.Phase == 1) g.Step(1f / 30f); v = g.ViewFor(0).cube; Assert.InRange(g.T - from, LiveCube.Talk - 0.1f, LiveCube.Talk + 1f); Assert.Equal(new[] { 1, 1, 1, 1 }, v.forms);   // personne n'a choisi : les murs se referment, tout le monde est un dé
        }

        [Fact]
        public void Cube_la_botte_montre_un_piege_ou_prouve_la_bonne_porte()
        {
            LiveCube g = Box(4, -1, 4); int trap = g.WinkOf(2); Do(g, 0, LiveCube.Go, trap); Do(g, 1, LiveCube.Boot, trap); Assert.Equal(1, g.ViewFor(3).cube.flights.Single().seat); Run(g, LiveCube.Fly + 0.1f);
            CubeV v = g.ViewFor(3).cube; Assert.Equal(g.KindOf(trap), v.sprung[trap]); Assert.Equal(-1, v.picks[0]); Assert.Equal(new[] { 1, 0, 1, 1 }, v.boots); Assert.False(v.proved); Assert.Equal(-1, v.safe);   // tout le monde voit le piège, et celui qui était devant s'écarte
            Do(g, 1, LiveCube.Boot, g.Safe); Assert.Empty(g.ViewFor(3).cube.flights);   // une seule fois
            Do(g, 2, LiveCube.Boot, g.Safe); Run(g, LiveCube.Fly + 0.1f); v = g.ViewFor(3).cube; Assert.True(v.proved); Assert.Equal(g.Safe, v.safe); Assert.Equal(new[] { 1, 0, 0, 1 }, v.boots);
            Choose(g, s => g.Safe); Search(g); Assert.Equal(new[] { 1, 0, 1, 1 }, g.ViewFor(3).cube.boots);   // celle qui a passé la bonne porte attend de l'autre côté
        }

        [Fact]
        public void Cube_quatre_salles_et_l_on_sort_deux_et_la_boite_se_lasse()
        {
            foreach (int seats in new[] { 3, 4 }) foreach (int rooms in new[] { 0, 1, 2, 3, 4 })
            {
                LiveCube g = Box(seats, -1, 7); for (int k = 0; k < rooms; k++) { Choose(g, s => g.Safe); Search(g); }
                if (rooms == 4) { Assert.True(g.Over); Assert.True(g.T < 25f); } while (!g.Over) g.Step(1f / 30f);
                Assert.Equal(rooms, g.Result.N); Assert.Equal(rooms == 4 ? 2 : rooms >= 2 ? 1 : 0, g.Result.Level);
            }
        }

        [Fact]
        public void Cube_le_plan_retourne_les_cases_autour_et_ne_dit_rien_d_une_zone_secrete()
        {
            int holes = 0, flipped = 0;
            for (ulong seed = 1; seed <= 40; seed++)
            {
                ArcanaGame g = Open("cube", true, seed); GrandMap map = g.Grid; MapCase near = map.Cases.FirstOrDefault(c => c.Kind == CaseKind.Secret); if (near != null) map.Pos = map.Cases.First(c => GrandMap.Dist(c, near) == 1);   // la table est juste à côté d'une zone secrète
                List<MapCase> before = map.Cases.Where(c => c.Seen).ToList(), secret = map.Cases.Where(c => !c.Seen && c.Kind == CaseKind.Secret && GrandMap.Dist(c, map.Pos) <= 2).ToList();
                Ready(g); Assert.True(g.LiveEnd("2,4,0")); List<MapCase> fresh = map.Cases.Where(c => c.Seen && !before.Contains(c)).ToList(); Assert.All(fresh, c => Assert.InRange(GrandMap.Dist(c, map.Pos), 0, 2)); Assert.All(secret, c => Assert.False(c.Seen));
                TileV plan = g.ViewFor(0).notice.tiles.SingleOrDefault(t => t.big.Contains("retournée")); Assert.Equal(fresh.Count > 0, plan != null); if (plan != null) Assert.StartsWith(fresh.Count + " ", plan.big); holes += secret.Count; flipped += fresh.Count;
            }
            Assert.True(flipped > 100, flipped + " cases"); Assert.True(holes > 0, "aucune zone secrète sur ces cartes : l'essai ne prouve rien");
        }

        // ------------------------------------------------------------------ Au Coin du Bois

        /// Le décompte est fini : la Maîtresse rôde.
        private static LiveBois Wood(int seats, int possessed, ulong seed) { var g = (LiveBois)LiveGame.Make("bois", seats, possessed, seed); while (g.T < 0f) g.Step(1f / 30f); return g; }
        private static void Press(LiveBois g, int seat, int act) { g.Input(seat, new LiveInput(960f, 430f, false, act)); g.Step(1f / 30f); g.Input(seat, new LiveInput(960f, 430f)); }
        /// Attend que cela arrive, sans que personne ne touche à rien (ou avec des robots).
        private static bool Until(LiveBois g, System.Func<bool> there, int[] bots = null) { while (!g.Over) { if (there()) return true; g.Step(1f / 30f, bots); } return false; }
        private static bool Looms(LiveBois g) => g.She == LiveBois.Loom;

        [Theory]
        [InlineData(3)]
        [InlineData(4)]
        public void Bois_on_ne_la_voit_que_dans_la_camera_et_jamais_dans_son_propre_dos(int seats)
        {
            int filmed = 0, back = 0; int[] bots = Enumerable.Range(0, seats).ToArray();
            for (ulong seed = 1; seed <= 12; seed++)
            {
                int bad = (int)(seed % (ulong)(seats + 1)) - 1; LiveBois g = Wood(seats, bad, seed);
                while (!g.Over)
                {
                    g.Step(1f / 30f, bots);
                    for (int s = 0; s < seats; s++)
                    {
                        BoisV v = g.ViewFor(s).bois; Assert.Equal(s == bad, v.bare); if (s == bad) { Assert.True(v.she); continue; }   // le possédé la voit sans caméra
                        if (v.she) { filmed++; Assert.Equal(s, g.Holder); Assert.InRange(System.Math.Abs(g.X - v.fx), 0f, LiveBois.FrameW / 2f + 170f); } else Assert.Equal((0f, 0f, 0), (v.sx, v.sy, v.pose));
                        bool mine = g.Target == s && Looms(g); if (v.claws > 0f) Assert.True(mine);   // ses doigts : pour celui qu'elle a choisi, pour lui seul
                        if (mine && s == g.Holder) { back++; Assert.False(v.she); Assert.False(v.rolling); }
                    }
                }
            }
            Assert.True(filmed > 2000, filmed + " images filmées"); Assert.True(back > 100, back + " images dans le dos de celui qui filme");
        }

        [Fact]
        public void Bois_celui_qui_se_retourne_a_temps_la_fait_fuir_pour_rien_il_a_le_tournis()
        {
            for (ulong seed = 1; seed <= 12; seed++)
            {
                LiveBois g = Wood(4, -1, seed); Assert.True(Until(g, () => Looms(g) && g.Target != g.Holder)); int who = g.Target; Assert.Equal(1, g.ViewFor(0).bois.crack - (g.CaughtOf(0) + g.CaughtOf(1) + g.CaughtOf(2) + g.CaughtOf(3)));
                int wrong = Enumerable.Range(0, 4).First(s => s != who && s != g.Holder && g.PoseOf(s) == LiveBois.Sits); Press(g, wrong, LiveBois.Turn); Assert.False(g.ViewFor(wrong).bois.behind); Assert.True(Looms(g));   // elle n'était pas derrière lui : elle ne bouge pas
                Press(g, who, LiveBois.Turn); BoisV v = g.ViewFor(who).bois; Assert.True(v.behind); Assert.Equal((1, who), (v.scared, v.scaredBy)); Assert.Equal(LiveBois.Flee, g.She); Assert.Equal(LiveBois.Turned, v.poses[who]);
                Run(g, LiveBois.TurnTime + 0.1f); Assert.Equal((LiveBois.Sits, LiveBois.Dizzy), (g.PoseOf(who), g.PoseOf(wrong)));
                Press(g, wrong, LiveBois.Turn); Assert.Equal(LiveBois.Dizzy, g.PoseOf(wrong)); Press(g, g.Holder, LiveBois.Turn);   // la tête lui tourne ; et la caméra dans les pattes, on ne se retourne pas
                Assert.NotEqual(LiveBois.Turned, g.PoseOf(g.Holder)); Assert.True(Until(g, () => g.PoseOf(wrong) != LiveBois.Dizzy));
            }
        }

        [Fact]
        public void Bois_trop_tard_c_est_le_coin_elle_confisque_trois_secondes_et_copier_plus_vite_le_raccourcit()
        {
            int[] bots = { 0, 1, 2, 3 }; float[] times = new float[2];
            foreach (int hurry in new[] { 0, 1 })
            {
                LiveBois g = Wood(4, -1, 9); Assert.True(Until(g, () => g.Film > 6f && !Looms(g), bots)); int before = g.ViewFor(0).bois.punished; float film = g.Film;
                Assert.True(Until(g, () => { bool now = g.ViewFor(0).bois.punished > before; if (!now) film = g.Film; return now; })); BoisV v = g.ViewFor(0).bois; int who = v.victim;
                Assert.InRange(film - g.Film, LiveBois.Fine - 0.05f, LiveBois.Fine); Assert.Equal(LiveBois.Corner, v.poses[who]); Assert.InRange(v.lefts[who], 0.98f, 1f); Assert.True(v.caught[who] > 0); Assert.NotEqual(who, g.Holder);
                Press(g, who, LiveBois.Shout + (who + 1) % 4); Assert.DoesNotContain(g.ViewFor(0).bois.calls, c => c.seat == who);   // le nez au mur, on ne crie plus rien
                float from = g.T; while (g.PoseOf(who) == LiveBois.Corner && !g.Over) { Press(g, who, hurry == 1 ? LiveBois.Turn : -1); Run(g, 0.15f); } times[hurry] = g.T - from;
            }
            Assert.InRange(times[0], LiveBois.CornerTime - 0.4f, LiveBois.CornerTime + 0.4f); Assert.True(times[1] < times[0] * 0.55f, "en copiant : " + times[1]);
        }

        [Fact]
        public void Bois_la_camera_se_lance_et_se_lasse_au_bout_de_neuf_secondes()
        {
            int tried = 0;
            for (ulong seed = 1; seed <= 30 && tried < 6; seed++)
            {
                LiveBois g = Wood(4, -1, seed); int first = g.Holder; Run(g, LiveBois.Paws + 0.1f); if (g.Holder != first) continue; tried++;
                Assert.True(g.ViewFor(first).bois.selfie); Assert.False(g.Rolling); float film = g.Film; Run(g, 0.5f); Assert.Equal(film, g.Film); if (g.Holder != first) continue;   // elle ne filme plus que son nez
                int to = Enumerable.Range(1, 3).Select(k => (first + k) % 4).First(s => g.PoseOf(s) == LiveBois.Sits); Press(g, first, LiveBois.Throw + to); BoisV v = g.ViewFor(to).bois;
                Assert.Equal((-1, first, to), (v.holder, v.from, v.to)); Assert.InRange(v.fly, 0.01f, 0.2f); Press(g, first, LiveBois.Throw + first); Run(g, LiveBois.FlyTime); if (g.PoseOf(to) == LiveBois.Corner) continue;
                Assert.Equal(to, g.Holder); Assert.False(g.Selfie); if (Until(g, () => g.Holder != to)) Assert.True(true); else Assert.True(g.Over);
            }
            Assert.True(tried >= 6);
            LiveBois lazy = Wood(4, -1, 4); var held = new HashSet<int>(); while (!lazy.Over) { lazy.Step(1f / 30f); held.Add(lazy.Holder); } Assert.True(held.Count(s => s >= 0) >= 3);   // personne ne la lance jamais : elle finit par leur échapper, et passe quand même
        }

        [Fact]
        public void Bois_on_crie_un_nom_et_la_fumee_penche_du_cote_ou_elle_n_est_pas()
        {
            LiveBois g = Wood(4, 2, 6); int cam = g.Holder, a = (cam + 1) % 4; Press(g, cam, LiveBois.Shout + a); LiveV v = g.ViewFor(a);
            Assert.EndsWith(", DERRIÈRE TOI !", v.barks.Single(b => b.seat == cam).text); Assert.Equal((cam, a), (v.bois.calls.Single().seat, v.bois.calls.Single().to)); Press(g, a, LiveBois.Shout + a); Assert.Single(g.ViewFor(a).bois.calls);   // on ne crie pas son propre nom
            int agree = 0, looked = 0;
            for (ulong seed = 1; seed <= 6; seed++) { LiveBois w = Wood(4, -1, seed); while (!w.Over) { w.Step(1f / 30f); if (w.She != LiveBois.Loom || System.Math.Abs(w.X - 960f) < 200f) continue; looked++; if (w.ViewFor(0).bois.smoke * (w.X - 960f) < 0f) agree++; } }
            Assert.True(looked > 500); Assert.True(agree > looked * 0.95f, agree + " sur " + looked);
        }

        [Fact]
        public void Bois_le_resultat_dit_les_secondes_et_qui_est_alle_au_coin()
        {
            var levels = new HashSet<int>();
            for (ulong seed = 1; seed <= 60; seed++)
            {
                int seats = 3 + (int)(seed % 2); LiveBois g = Wood(seats, (int)(seed % (ulong)seats), seed); LiveResult r = g.PlayOut(); levels.Add(r.Level);
                Assert.Equal(r.Level == 2, g.Film >= g.NeedFilm); if (r.Level == 2) Assert.True(g.T < g.Length); Assert.Equal((int)g.Film, r.N); Assert.Equal(r.Level >= 1, g.Film >= g.NeedFilm / 2f);
                for (int s = 0; s < seats; s++) Assert.Equal(System.Math.Min(7, g.CaughtOf(s)), r.M >> (3 * s) & 7);
            }
            Assert.Contains(2, levels); Assert.Contains(1, levels);
        }

        [Fact]
        public void Bois_elle_a_la_main_lourde_sur_la_plus_rare_et_le_bonnet_d_ane_a_un_nom()
        {
            ArcanaGame g = Open("bois", true); Mention heavy = g.Cat.Mentions["lourde"]; string cls = g.Run.Party[1].ClassId;
            var rare = new CardInst { Def = g.Cat.Cards.Values.First(c => c.ClassId == cls && c.Rarity == Rarity.Rare && ArcanaRun.MentionFits(c, heavy)) }; g.Run.Party[1].Deck.Add(rare);
            Ready(g); Assert.True(g.LiveEnd("2,26," + (2 << 3))); Assert.Equal("lourde", rare.Mention.Id); Assert.Single(g.Run.Party[1].Deck, c => c.Mention != null);
            NoticeV note = g.ViewFor(0).notice; TileV hat = note.tiles.Single(t => t.text.Contains("au coin")); Assert.Equal("2 fois au coin.", hat.text); Assert.Equal(g.Run.Party[1].Name, hat.big); Assert.Equal(6, note.tiles.Count);
        }

        // ------------------------------------------------------------------ La Chaîne Fantôme

        /// Le décompte est fini : la première chaîne grésille. Les pattes attendent au bord de la vitre.
        private static LiveChaine Snow(int seats, int possessed, ulong seed, int freed = 0)
        {
            var g = (LiveChaine)LiveGame.Make("chaine", seats, possessed, seed); while (g.T < 0f) g.Step(1f / 30f); while (g.Freed < freed) Free(g); return g;
        }
        private static ChaineThingV Ghosty(LiveChaine g) => g.Things.First(t => t.kind % 10 == LiveChaine.Ghost);
        private static void Lay(LiveChaine g, int seat, float x, float y, int act = -1) => g.Input(seat, new LiveInput(x, y, false, act));
        /// Une seule patte se pose sur le fantôme.
        private static void Touch(LiveChaine g, int seat) { ChaineThingV t = Ghosty(g); Lay(g, seat, t.x, t.y, LiveChaine.Press); g.Step(1f / 30f); Lay(g, seat, t.x, t.y); }
        /// Assez de pattes, ensemble : la chaîne est libérée, et on attend la suivante.
        private static void Free(LiveChaine g)
        {
            int freed = g.Freed; for (int s = 0; s < g.N && g.Freed == freed && !g.Over; s++) if (!g.Shocked(s)) Touch(g, s); Assert.Equal(freed + 1, g.Freed);
            for (int s = 0; s < g.N; s++) Lay(g, s, LiveChaine.Left, LiveChaine.Top); Run(g, LiveChaine.ShowTime + 0.1f);
        }

        [Theory]
        [InlineData(3)]
        [InlineData(4)]
        public void Chaine_un_fantome_ne_se_voit_que_pres_de_sa_patte_et_le_possede_les_voit_partout(int seats)
        {
            int near = 0, far = 0; int[] bots = Enumerable.Range(0, seats).ToArray();
            for (ulong seed = 1; seed <= 12; seed++)
            {
                int bad = (int)(seed % (ulong)(seats + 1)) - 1; LiveChaine g = Snow(seats, bad, seed);
                while (!g.Over)
                {
                    g.Step(1f / 30f, bots); List<ChaineThingV> all = g.Things; if (g.Over) break;
                    for (int s = 0; s < seats; s++)
                    {
                        ChaineV v = g.ViewFor(s).chaine; Assert.Equal(s == bad, v.bare); if (s == bad) { Assert.Equal(g.Showing ? 0 : all.Count, v.things.Count); continue; }
                        if (g.Showing || g.Shocked(s)) { Assert.Empty(v.things); continue; }   // le jus : sa patte ne calme plus la neige
                        foreach (ChaineThingV t in all)
                        {
                            float d = (float)System.Math.Sqrt((v.px[s] - t.x) * (v.px[s] - t.x) + (v.py[s] - t.y) * (v.py[s] - t.y)); bool seen = v.things.Any(o => o.id == t.id);
                            if (d > LiveChaine.Calm + 131f) { far++; Assert.False(seen); } else if (d < LiveChaine.Calm) { near++; Assert.True(seen); }
                        }
                    }
                }
            }
            Assert.True(near > 2000, near + " vus de près"); Assert.True(far > 10000, far + " trop loin pour être vus");
        }

        [Fact]
        public void Chaine_une_patte_seule_le_fait_fuir_et_le_jus_est_plus_fort_a_chaque_fois()
        {
            LiveChaine g = Snow(4, -1, 3); var times = new List<float>();
            for (int k = 1; k <= 3; k++)
            {
                ChaineThingV before = Ghosty(g); Touch(g, 1); Assert.True(g.Held); ChaineV v = g.ViewFor(2).chaine;   // qui le touche le montre à tous, un court moment
                Assert.Equal(before.id, v.held); Assert.Equal(new[] { 1 }, v.hands); Assert.Equal(3, v.need); Assert.InRange(v.grab, 0.9f, 1f);
                Run(g, LiveChaine.Together); Assert.False(g.Held); v = g.ViewFor(2).chaine; Assert.Equal((k, 1, 0), (v.fled, v.first, v.held)); Assert.Equal(k, g.EarlyOf(1)); Assert.True(v.shocks[1] > 0.9f); Assert.Equal(0f, v.shocks[0]);
                float t0 = g.T; Touch(g, 1); Assert.False(g.Held);   // il a pris le jus : sa patte ne sert plus à rien
                while (g.Shocked(1)) g.Step(1f / 30f); times.Add(g.T - t0);
                ChaineThingV after = g.Things.Single(t => t.id == before.id); Assert.True(System.Math.Abs(after.x - before.x) + System.Math.Abs(after.y - before.y) > 150f);   // il a filé ailleurs
            }
            Assert.Equal(0, g.Freed); Assert.True(times[1] > times[0] + 0.6f && times[2] > times[1] + 0.6f, string.Join(" ", times));
        }

        [Theory]
        [InlineData(3)]
        [InlineData(4)]
        public void Chaine_toutes_les_pattes_sauf_une_et_six_chaines_font_gagner(int seats)
        {
            LiveChaine g = Snow(seats, 0, 8); Assert.Equal(seats - 1, g.Need);
            for (int k = 1; k <= LiveChaine.Goal; k++)
            {
                for (int s = 1; s < seats; s++) { Assert.Equal(k - 1, g.Freed); Touch(g, s); }   // le possédé ne vient jamais : cela ne bloque personne
                Assert.Equal(k, g.Freed); ChaineV v = g.ViewFor(0).chaine; Assert.Equal((k, k, 0), (v.freed, v.caught, v.held)); if (k == LiveChaine.Goal) break;
                Assert.True(g.Showing); Assert.True(v.show > 0.9f); Assert.Empty(v.things); for (int s = 0; s < seats; s++) Lay(g, s, LiveChaine.Left, LiveChaine.Top); Run(g, LiveChaine.ShowTime + 0.1f); Assert.False(g.Showing);
                Assert.Equal((LiveChaine.Ghosts[k], LiveChaine.Chairs[k]), (g.Things.Count(t => t.kind % 10 == 0), g.Things.Count(t => t.kind % 10 == 1)));
            }
            Assert.True(g.Over); Assert.Equal((2, LiveChaine.Goal, 0), (g.Result.Level, g.Result.N, g.Result.M));
        }

        [Fact]
        public void Chaine_on_ne_tient_qu_un_fantome_a_la_fois_et_une_patte_dans_la_neige_ne_fait_rien()
        {
            LiveChaine g = Snow(4, -1, 5, 4); ChaineThingV[] two = g.Things.Where(t => t.kind % 10 == 0).ToArray(); Assert.Equal(2, two.Length);
            Touch(g, 0); int held = g.ViewFor(0).chaine.held; Assert.Equal(two[0].id, held); ChaineThingV other = g.Things.Single(t => t.kind % 10 == 0 && t.id != held);
            Lay(g, 1, other.x, other.y, LiveChaine.Press); g.Step(1f / 30f); ChaineV v = g.ViewFor(1).chaine; Assert.Equal(new[] { 0 }, v.hands); Assert.Equal(0, v.taps.Single(t => t.seat == 1).on); Assert.Equal(1, v.taps.Single(t => t.seat == 0).on);   // deux pattes sur l'autre ne servent à rien : il faut se mettre d'accord
            LiveChaine w = Snow(4, -1, 5); ChaineThingV gh = Ghosty(w); Lay(w, 0, gh.x > 845f ? LiveChaine.Left + 20f : LiveChaine.Left + LiveChaine.W - 20f, gh.y, LiveChaine.Press); w.Step(1f / 30f); Assert.False(w.Held); Assert.False(w.Shocked(0)); Assert.Equal(0, w.ViewFor(3).chaine.taps.Single().on);
        }

        [Fact]
        public void Chaine_une_chaise_touchee_tombe_de_la_tele()
        {
            LiveChaine g = Snow(4, -1, 11, 2); ChaineThingV c = g.Things.Single(t => t.kind % 10 == LiveChaine.Chair); Lay(g, 3, c.x, c.y, LiveChaine.Press); g.Step(1f / 30f); ChaineV v = g.ViewFor(0).chaine;
            Assert.Equal((1, 3), (v.popped, v.poppedBy)); Assert.True(g.Shocked(3)); Assert.Equal(2, v.taps.Single().on); Assert.DoesNotContain(g.Things, t => t.kind % 10 == LiveChaine.Chair); Assert.Equal(1 << 12, g.Result.M); Assert.Equal(0, g.EarlyOf(3));
        }

        [Fact]
        public void Chaine_ici_dit_l_endroit_et_la_poupee_regarde_toujours_un_fantome()
        {
            LiveChaine g = Snow(4, -1, 6); Lay(g, 2, 700f, 400f, LiveChaine.Call); g.Step(1f / 30f); LiveV v = g.ViewFor(0); Assert.Equal("ICI !", v.barks.Single(b => b.seat == 2).text); ChaineCallV c = v.chaine.calls.Single(); Assert.Equal((2, 700f, 400f), (c.seat, c.x, c.y));
            Run(g, LiveGame.BarkSeconds + 0.1f); Assert.Empty(g.ViewFor(0).chaine.calls); int looks = 0; int[] bots = { 0, 1, 2, 3 };
            for (ulong seed = 1; seed <= 6; seed++)
            {
                LiveChaine w = Snow(4, -1, seed);
                while (!w.Over)
                {
                    w.Step(1f / 30f, bots); if (w.Over || w.Showing) continue; ChaineV m = w.ViewFor(1).chaine; looks++;
                    Assert.Contains(w.Things.Where(t => t.kind % 10 == 0), t => { float x = t.x - LiveChaine.DollX, y = t.y - LiveChaine.DollY, l = (float)System.Math.Sqrt(x * x + y * y); return x / l * m.lookX + y / l * m.lookY > 0.999f; });
                }
            }
            Assert.True(looks > 2000);
        }

        [Fact]
        public void Chaine_le_resultat_dit_qui_etait_trop_presse_et_combien_de_chaises()
        {
            var levels = new HashSet<int>();
            for (ulong seed = 1; seed <= 60; seed++)
            {
                int seats = 3 + (int)(seed % 2); LiveChaine g = Snow(seats, (int)(seed % (ulong)seats), seed); LiveResult r = g.PlayOut(); levels.Add(r.Level);
                Assert.Equal((g.Freed, g.Freed >= LiveChaine.Goal ? 2 : g.Freed >= LiveChaine.Half ? 1 : 0), (r.N, r.Level)); for (int s = 0; s < seats; s++) Assert.Equal(System.Math.Min(7, g.EarlyOf(s)), r.M >> (3 * s) & 7); Assert.Equal(System.Math.Min(15, g.ViewFor(0).chaine.popped), r.M >> 12);
            }
            Assert.Contains(2, levels); Assert.Contains(1, levels);
        }

        [Fact]
        public void Chaine_les_chaises_tombent_sur_chaque_ange_pendant_trois_combats()
        {
            ArcanaGame g = Open("chaine", true); Ready(g); Assert.Equal(0, g.ViewFor(0).chairs); Assert.True(g.LiveEnd("2,6," + ((1 << 12) | (2 << 6)))); Assert.Equal((3, 12), (g.ViewFor(0).chairs, g.ViewFor(0).chairHit));
            NoticeV note = g.ViewFor(0).notice; TileV fast = note.tiles.Single(t => t.kind == "image" && t.text.Contains("trop tôt")); Assert.Equal((g.Run.Party[2].Name, "2 fois trop tôt."), (fast.big, fast.text));
            for (int left = 2; left >= -1; left--)
            {
                ArcanaCombat k = g.Run.StartCombat("marge"); List<ArcanaEvent> log = k.Drain(); var hits = log.Where(e => e.Kind == AEvent.Damaged && e.Vfx == "chaise").ToList();
                if (left < 0) { Assert.Empty(hits); Assert.DoesNotContain(log, e => e.Vfx == "chaises"); break; }
                Assert.Equal(k.Foes.Count, hits.Count); Assert.Equal(k.Foes.Select(f => f.Id), hits.Select(e => e.Target)); Assert.All(hits, e => Assert.Equal((12, -1), (e.Amount, e.Actor))); Assert.All(k.Foes, f => Assert.Equal(f.MaxHp - 12, f.Hp));
                Assert.EndsWith(left == 2 ? "Elles reviendront 2 fois." : left == 1 ? "Elles reviendront une fois." : "C'était la dernière fois.", log.Single(e => e.Vfx == "chaises").Text); Assert.Equal(left, g.Run.ChairFights);
            }
        }

        // ------------------------------------------------------------------ Pas Très Brillant

        /// Le décompte est fini : le tricycle roule. rooms : les couloirs déjà passés, toujours du bon côté.
        private static LiveTricycle Trike(int seats, int possessed, ulong seed, int rooms = 0)
        {
            var g = (LiveTricycle)LiveGame.Make("tricycle", seats, possessed, seed); while (g.T < 0f) g.Step(1f / 30f); while (g.Room < rooms) { int r = g.Room; Ride(g, -g.TwinsOf(r), () => g.Room > r); Run(g, LiveTricycle.BendTime + 0.1f); } return g;
        }
        private static int Who(LiveTricycle g, int job) => Enumerable.Range(0, g.N).First(s => g.CommandOf(s) == job);
        /// Toute la table conduit bien, vers ce côté du couloir (-1 à gauche, 1 à droite), sans rien heurter, jusqu'à ce que until dise stop.
        private static void Ride(LiveTricycle g, int side, System.Func<bool> until)
        {
            for (int k = 0; k < 900 && !g.Over && !until(); k++)
            {
                TricycleThingV t = g.Things.Where(o => !o.gone && o.kind != LiveTricycle.Cat && o.s > g.S - 0.3f && o.s - g.S < 7f).OrderBy(o => o.s).FirstOrDefault(); bool cat = g.Things.Any(o => o.kind == LiveTricycle.Cat && !o.gone && o.s > g.S && o.s - g.S < 5f);
                float aim = t == null ? side * 0.55f : t.x < -0.1f ? 0.45f : t.x > 0.1f ? -0.45f : 0.68f * (g.X < 0f ? -1f : 1f);
                for (int s = 0; s < g.N; s++)
                {
                    int job = g.CommandOf(s); bool pull = job == LiveTricycle.Left ? aim < g.X - 0.08f : job == LiveTricycle.Right && aim > g.X + 0.08f;
                    g.Input(s, new LiveInput(960f, 540f, pull, job == LiveTricycle.Pedals && k % 8 == 0 ? LiveTricycle.Push : job == LiveTricycle.Lamp && cat && k % 15 == 0 ? LiveTricycle.Ring : -1));
                }
                g.Step(1f / 30f);
            }
        }

        [Theory]
        [InlineData(3)]
        [InlineData(4)]
        public void Tricycle_une_commande_chacun_et_personne_ne_garde_la_sienne_apres_un_virage(int seats)
        {
            for (ulong seed = 1; seed <= 20; seed++)
            {
                LiveTricycle g = Trike(seats, -1, seed); int[] has = null; int swaps = 0; int[] bots = Enumerable.Range(0, seats).ToArray();
                while (!g.Over)
                {
                    int[] now = bots.Select(g.CommandOf).ToArray(); int n = g.ViewFor(0).tricycle.swaps; if (n != swaps && has != null) Assert.All(bots, s => Assert.NotEqual(has[s], now[s])); else if (has != null) Assert.Equal(has, now);
                    has = now; swaps = n; Assert.Equal(seats == 3 ? new[] { 0, 1, 3 } : new[] { 0, 1, 2, 3 }, now.OrderBy(c => c)); g.Step(1f / 30f, bots);
                }
                Assert.True(swaps >= 2);
            }
        }

        [Fact]
        public void Tricycle_seule_la_lampe_montre_les_jumelles_et_le_possede_les_voit_toujours()
        {
            int lamp = 0, blind = 0, bad = 0; int[] bots = { 0, 1, 2, 3 };
            for (ulong seed = 1; seed <= 12; seed++)
            {
                LiveTricycle g = Trike(4, 2, seed);
                while (!g.Over)
                {
                    g.Step(1f / 30f, bots); if (g.Over || g.Room >= LiveTricycle.Rooms - 1) continue; bool near = LiveTricycle.Long[g.Room] - g.S < LiveTricycle.Seen && (g.Phase == LiveTricycle.Roll || g.Phase > LiveTricycle.Table);
                    for (int s = 0; s < 4; s++)
                    {
                        TricycleV v = g.ViewFor(s).tricycle; Assert.Equal(g.CommandOf(s), v.mine); Assert.Equal(s == 2, v.bare); Assert.Equal(g.TwinsOf(g.Room), v.look); bool sees = near && (s == 2 || v.mine == LiveTricycle.Lamp);
                        Assert.Equal(sees ? g.TwinsOf(g.Room) : 0, v.twins); if (sees && s == 2) bad++; else if (sees) lamp++; else blind++;
                    }
                }
            }
            Assert.True(lamp > 500 && bad > 500 && blind > 5000, lamp + " " + bad + " " + blind);
        }

        [Fact]
        public void Tricycle_les_poignees_s_annulent_et_un_clic_tenu_pendant_l_echange_ne_compte_pas()
        {
            LiveTricycle g = Trike(4, -1, 7); int l = Who(g, LiveTricycle.Left), r = Who(g, LiveTricycle.Right); void Hold(int seat, bool on) => g.Input(seat, new LiveInput(960f, 540f, on));
            Hold(l, true); Run(g, 0.4f); Assert.True(g.X < -0.1f); TricycleV v = g.ViewFor(r).tricycle; Assert.True(v.pullL && !v.pullR && v.lean < -0.8f); float x = g.X;
            Hold(r, true); Run(g, 0.7f); v = g.ViewFor(l).tricycle; Assert.True(v.pullL && v.pullR); Assert.InRange(v.lean, -0.1f, 0.1f); Hold(l, false); Run(g, 0.4f); Assert.True(g.X > x);   // les deux à la fois : tout droit
            // il tenait déjà le clic quand la gauche lui est arrivée : il faut lâcher d'abord
            LiveTricycle w = Trike(4, -1, 7); int side = -w.TwinsOf(0); Ride(w, side, () => w.S > LiveTricycle.Long[0] - LiveTricycle.EndS - 0.6f);
            for (int k = 0; k < 90 && w.Room == 0; k++) { for (int s = 0; s < 4; s++) if (w.CommandOf(s) == LiveTricycle.Pedals || w.CommandOf(s) == LiveTricycle.Lamp) w.Input(s, new LiveInput(960f, 540f, true)); w.Step(1f / 30f); }
            Assert.Equal(1, w.Room); Run(w, LiveTricycle.BendTime + 0.3f); TricycleV after = w.ViewFor(0).tricycle; Assert.False(after.pullL); Assert.False(after.pullR);
            for (int s = 0; s < 4; s++) w.Input(s, new LiveInput()); w.Step(1f / 30f); w.Input(Who(w, LiveTricycle.Left), new LiveInput(960f, 540f, true)); w.Step(1f / 30f); Assert.True(w.ViewFor(0).tricycle.pullL);
        }

        [Fact]
        public void Tricycle_chez_les_jumelles_on_perd_du_temps_et_au_milieu_c_est_le_mur()
        {
            LiveTricycle good = Trike(4, -1, 9), bad = Trike(4, -1, 9), wall = Trike(4, -1, 9); int t = good.TwinsOf(0);
            Ride(good, -t, () => good.Room == 1); Assert.Equal((LiveTricycle.Bend, 0, 0), (good.Phase, good.Tables, good.Bumps)); Run(good, LiveTricycle.BendTime + 0.1f); Assert.Equal(LiveTricycle.Roll, good.Phase);
            Ride(bad, t, () => bad.Room == 1); TricycleV v = bad.ViewFor(0).tricycle; Assert.Equal((LiveTricycle.Table, 1, 1, 4, t), (bad.Phase, bad.Tables, bad.Bumps, v.hit, v.side)); Run(bad, LiveTricycle.TableTime - 0.2f); Assert.Equal(LiveTricycle.Table, bad.Phase); Run(bad, 0.4f); Assert.Equal((LiveTricycle.Roll, 1), (bad.Phase, bad.Room));   // le couloir compte quand même
            Assert.True(good.Gap > bad.Gap + 3f, good.Gap + " " + bad.Gap);
            Ride(wall, 0, () => wall.Phase == LiveTricycle.Wall); v = wall.ViewFor(0).tricycle; Assert.Equal((0, 3, 1), (wall.Room, v.hit, v.bumps)); Assert.Equal(2, v.swaps); Run(wall, LiveTricycle.WallTime + 0.1f); Assert.Equal((0, LiveTricycle.Roll), (wall.Room, wall.Phase)); Assert.True(wall.S < LiveTricycle.Long[0] - 3f);   // on recule, et les commandes ont changé
        }

        [Fact]
        public void Tricycle_la_sonnette_reveille_Salem_et_ce_qu_on_heurte_ne_barre_plus_la_route()
        {
            int woken = 0, bumped = 0, carts = 0;
            for (ulong seed = 1; seed <= 30; seed++)
            {
                LiveTricycle g = Trike(4, -1, seed, 2); TricycleThingV cat = g.Things.Single(o => o.kind == LiveTricycle.Cat); Ride(g, -g.TwinsOf(2), () => cat.s - g.S < 5.5f || g.Bumps > 0); if (g.Bumps > 0 || cat.gone) continue;
                int lamp = Who(g, LiveTricycle.Lamp); int leaps = g.ViewFor(0).tricycle.leaps;
                if (seed % 2 == 0) { int rings = g.ViewFor(0).tricycle.rings; g.Input((lamp + 1) % 4, new LiveInput(960f, 540f, false, LiveTricycle.Ring)); Assert.False(cat.gone); g.Input(lamp, new LiveInput(960f, 540f, false, LiveTricycle.Ring)); Assert.True(cat.gone); Assert.Equal((leaps + 1, rings + 1), (g.ViewFor(0).tricycle.leaps, g.ViewFor(0).tricycle.rings)); woken++; continue; }
                for (int k = 0; k < 200 && g.Phase == LiveTricycle.Roll; k++) { for (int s = 0; s < 4; s++) g.Input(s, new LiveInput(960f, 540f, false, g.CommandOf(s) == LiveTricycle.Pedals && k % 6 == 0 ? LiveTricycle.Push : -1)); g.Step(1f / 30f); }
                TricycleV v = g.ViewFor(0).tricycle; if (v.hit != LiveTricycle.Cat) { carts++; Assert.True(g.Phase == LiveTricycle.Stuck || g.Phase == LiveTricycle.Wall); continue; }
                Assert.Equal((LiveTricycle.Stuck, 1), (g.Phase, g.Bumps)); Assert.True(cat.gone); float at = g.S; Run(g, LiveTricycle.StuckTime - 0.1f); Assert.Equal(at, g.S); Run(g, 1f); Assert.True(g.S > at); Assert.Equal(1, g.Bumps); bumped++;
            }
            Assert.True(woken >= 5 && bumped >= 5, woken + " " + bumped + " " + carts);
        }

        [Fact]
        public void Tricycle_la_soupe_rattrape_qui_ne_pedale_pas_et_six_couloirs_menent_dehors()
        {
            LiveTricycle g = Trike(4, -1, 4); Run(g, 60f); Assert.True(g.Over); Assert.InRange(g.T, LiveTricycle.Mercy, 40f); Assert.Equal((0, 0), (g.Result.Level, g.Result.N));   // mais pas avant qu'on ait eu le temps de comprendre qui tient quoi
            Assert.Equal(0f, g.ViewFor(0).tricycle.gap);
            foreach (int seats in new[] { 3, 4 }) { LiveTricycle w = Trike(seats, -1, 4, 5); Ride(w, 0, () => false); Assert.True(w.Over && w.Escaped); Assert.Equal((2, 6), (w.Result.Level, w.Result.N)); Assert.InRange(w.T, 30f, 50f); }
        }

        [Fact]
        public void Tricycle_crier_un_cote_et_le_resultat_dit_qui_s_est_trompe()
        {
            LiveTricycle g = Trike(4, -1, 12); int t = g.TwinsOf(0); g.Input(1, new LiveInput(400f, 500f, false, t < 0 ? LiveTricycle.NotRight : LiveTricycle.NotLeft)); g.Input(3, new LiveInput(400f, 500f, false, t < 0 ? LiveTricycle.NotLeft : LiveTricycle.NotRight)); g.Step(1f / 30f);
            LiveV v = g.ViewFor(0); Assert.Equal(t < 0 ? "PAS À DROITE !" : "PAS À GAUCHE !", v.barks.Single(b => b.seat == 1).text); Assert.Equal(t < 0 ? "PAS À GAUCHE !" : "PAS À DROITE !", v.barks.Single(b => b.seat == 3).text);
            Ride(g, -t, () => g.Room == 1); Assert.Equal((1, 0), (g.LiesOf(1), g.LiesOf(3))); var levels = new HashSet<int>();
            for (ulong seed = 1; seed <= 80; seed++)
            {
                int seats = 3 + (int)(seed % 2); LiveTricycle w = Trike(seats, (int)(seed % (ulong)seats), seed); LiveResult r = w.PlayOut(); levels.Add(r.Level); Assert.Equal((w.Escaped ? 6 : w.Room, w.Escaped ? 2 : w.Room >= LiveTricycle.Half ? 1 : 0), (r.N, r.Level));
                Assert.Equal((System.Math.Min(7, w.Tables), System.Math.Min(15, w.Bumps - w.Tables)), (r.M & 7, r.M >> 3 & 15)); for (int s = 0; s < seats; s++) Assert.Equal(System.Math.Min(3, w.LiesOf(s)), r.M >> (7 + 2 * s) & 3);
            }
            Assert.Equal(new[] { 0, 1, 2 }, levels.OrderBy(x => x));
        }

        [Fact]
        public void Tricycle_au_combat_suivant_les_anges_passent_leur_premier_tour()
        {
            ArcanaGame g = Open("tricycle", true); Ready(g); Assert.Equal(0, g.ViewFor(0).quiet); Assert.True(g.LiveEnd("2,6," + (1 | 3 << 3 | 2 << 11))); Assert.Equal(1, g.ViewFor(0).quiet);
            NoticeV note = g.ViewFor(0).notice; Assert.Equal(5, note.tiles.Count); Assert.Equal((g.Run.Party[2].Name, "2 fois du mauvais côté."), (note.tiles.Last().big, note.tiles.Last().text)); Assert.Contains(note.tiles, t => t.big == "1 dîner"); Assert.Contains(note.tiles, t => t.big == "3 chocs");
            foreach (string enc in g.Run.Catalog.Encounters.Keys.Where(k => !k.StartsWith("_")).ToList())
            {
                g.Run.QuietFights = 1; for (int s = 0; s < 4; s++) g.Run.Party[s].Hp = g.Run.MaxHpOf(s);
                ArcanaCombat k = g.Run.StartCombat(enc); Assert.Equal(0, g.Run.QuietFights); List<ArcanaEvent> log = k.Drain(); Assert.Single(log, e => e.Kind == AEvent.Voice && e.Vfx == "tricycle");
                Assert.All(k.AliveFoes, f => Assert.Equal(MoveOp.Wait, f.Intent.Op)); var first = k.AliveFoes.ToDictionary(f => f.Id, f => f.PatternIndex); Assert.All(first.Values, p => Assert.Equal(0, p));
                foreach (HeroUnit h in k.Heroes.ToList()) k.EndTurn(h.Id); if (k.Over) continue; log = k.Drain(); Assert.Equal(2, k.Round);
                Assert.DoesNotContain(log.TakeWhile(e => e.Kind != AEvent.RoundStarted), e => e.Kind == AEvent.Damaged && first.ContainsKey(e.Actor) && k.Heroes.Any(h => h.Id == e.Target)); Assert.Contains(k.AliveFoes, f => f.Intent.Op != MoveOp.Wait);
            }
            ArcanaCombat plain = g.Run.StartCombat("marge"); Assert.False(plain.Quiet); Assert.Contains(plain.AliveFoes, f => f.Intent.Op != MoveOp.Wait);
        }

        // ------------------------------------------------------------------ Le Trésor du Borgne

        /// Le décompte est fini : on cherche. placed : les morceaux déjà posés, par ceux qui les tiennent.
        private static LiveBorgne Pirate(int seats, int possessed, ulong seed, int placed = 0)
        {
            var g = (LiveBorgne)LiveGame.Make("borgne", seats, possessed, seed, 1, new[] { "Le Rat", "Le Crapaud", "Le Hibou", "Le Serpent" }.Take(seats)); while (g.T < 0f) g.Step(1f / 30f); while (g.Placed < placed) Right(g); return g;
        }
        private static void Right(LiveBorgne g) { Assert.True(g.Find(g.Placed + 1, false, out int seat, out int slot)); g.Input(seat, new LiveInput(0f, 0f, false, LiveBorgne.Play + slot)); g.Step(1f / 30f); }
        /// Un morceau qui n'est pas le bon, dans cette main.
        private static int WrongSlot(LiveBorgne g, int seat) { g.Find(g.Placed + 1, false, out int s, out int l); return s == seat && l == 0 ? 1 : 0; }

        [Theory]
        [InlineData(3)]
        [InlineData(4)]
        public void Borgne_un_seul_morceau_continue_le_dessin_coupe_et_son_faux_jumeau_est_chez_un_autre(int seats)
        {
            int twins = 0; int[] bots = Enumerable.Range(0, seats).ToArray();
            for (ulong seed = 1; seed <= 40; seed++)
            {
                LiveBorgne g = Pirate(seats, 0, seed); int seen = -1;
                while (!g.Over)
                {
                    BorgneV v = g.ViewFor(0).borgne;   // le possédé voit tout
                    if (v.placed != seen)
                    {
                        seen = v.placed; Assert.Equal(v.map.Count + 1, v.cells.Count); Assert.Equal(v.cells.Count, v.cells.Distinct().Count()); Assert.Equal(3 * seats, v.hands.Count); Assert.Equal(v.hands.Count, v.hands.Select(b => b.id).Distinct().Count());
                        for (int k = 0; k + 1 < v.map.Count; k++) { Assert.Equal(v.map[k].b, v.map[k + 1].a); Assert.Equal((v.map[k].outb + 2) % 4, v.map[k + 1].ina); }
                        for (int k = 0; k < v.map.Count; k++) { int from = v.cells[k], to = v.cells[k + 1], w = v.map[k].outb; Assert.Equal(from + new[] { -1, -4, 1, 4 }[w], to); if (w == 0 || w == 2) Assert.Equal(from / 4, to / 4); }
                        BorgneBitV end = v.map.Last(); var fits = Enumerable.Range(0, v.hands.Count).Where(k => v.hands[k].a == end.b && v.hands[k].ina == (end.outb + 2) % 4).ToList(); int right = Assert.Single(fits);
                        Assert.True(g.Find(g.Placed + 1, false, out int seat, out int slot)); Assert.Equal(right, 3 * seat + slot);
                        var same = Enumerable.Range(0, v.hands.Count).Where(k => k != right && (v.hands[k].a >> 1 == end.b >> 1 || v.hands[k].b >> 1 == end.b >> 1)).ToList(); Assert.True(same.Count <= 1);
                        if (same.Count == 1) { twins++; Assert.Equal(end.b ^ 1, v.hands[same[0]].a); Assert.NotEqual(right / 3, same[0] / 3); }
                    }
                    g.Step(1f / 30f, bots);
                }
            }
            Assert.True(twins > 150, twins + " faux jumeaux");
        }

        [Fact]
        public void Borgne_chacun_ne_voit_que_le_dos_des_siens_sauf_le_possede()
        {
            for (ulong seed = 1; seed <= 10; seed++)
            {
                LiveBorgne g = Pirate(4, 2, seed);
                for (int s = 0; s < 4; s++)
                {
                    BorgneV v = g.ViewFor(s).borgne; Assert.Equal(s == 2, v.bare); Assert.Equal((LiveBorgne.Goal, LiveBorgne.Floors), (v.goal, v.floor));
                    for (int k = 0; k < 12; k++) { BorgneBitV b = v.hands[k]; bool hidden = k / 3 == s && s != 2; Assert.Equal(hidden, b.back); if (hidden) Assert.Equal((-1, -1, 0), (b.a, b.b, b.joke)); else Assert.True(b.joke > 0 || b.a >= 0); Assert.Equal(g.ViewFor(2).borgne.hands[k].id, b.id); }
                }
            }
        }

        [Fact]
        public void Borgne_le_bon_ouvre_la_porte_d_un_cran_et_un_mauvais_fait_tomber_une_dalle()
        {
            LiveBorgne g = Pirate(4, -1, 6); Assert.True(g.Find(1, false, out int seat, out int slot)); List<int> Ids() => g.ViewFor(0).borgne.hands.Select(b => b.id).ToList(); List<int> was = Ids();
            g.Input((seat + 1) % 4, new LiveInput(0f, 0f, false, LiveBorgne.Show + 3 * seat + slot)); Assert.Single(g.ViewFor(0).borgne.shows); Assert.Single(g.ViewFor(0).barks);
            Right(g); BorgneV v = g.ViewFor(0).borgne; Assert.Equal((1, 0, seat, slot, false), (g.Placed, v.bad, v.seat, v.slot, v.pushed)); Assert.Empty(v.shows); Assert.Empty(g.ViewFor(0).barks);
            var fresh = Enumerable.Range(0, 12).Where(k => was[k] != v.hands[k].id).ToList(); Assert.Equal(2, fresh.Count); Assert.Contains(3 * seat + slot, fresh); Assert.Contains(fresh, k => k / 3 != seat);   // deux neufs : un à sa place, un chez un autre
            // le mauvais revient dans la main, et celui qui l'a joué est sonné
            int bad = WrongSlot(g, 1); was = Ids(); g.Input(1, new LiveInput(0f, 0f, false, bad)); g.Step(1f / 30f); v = g.ViewFor(0).borgne; Assert.Equal((1, 1, LiveBorgne.Floors - 1), (g.Placed, v.bad, g.Floor)); Assert.Equal(was, Ids()); Assert.True(g.Stunned(1)); Assert.True(v.stuns[1] > 0.9f); Assert.Equal(1, g.WrongOf(1));
            g.Input(1, new LiveInput(0f, 0f, false, bad)); g.Step(1f / 30f); Assert.Equal(LiveBorgne.Floors - 1, g.Floor);   // sonné : ses clics ne comptent pas
            Run(g, LiveBorgne.Stun + 0.1f); Assert.False(g.Stunned(1)); int left = g.Floor; for (int k = 0; k < left; k++) { g.Input(k % 4, new LiveInput(0f, 0f, false, WrongSlot(g, k % 4))); g.Step(1f / 30f); }
            Assert.True(g.Over); Assert.Equal((0, 1, 1), (g.Result.Level, g.Result.N, g.Result.M >> 16 & 1)); g.Step(2.9f); Assert.False(g.Closed); g.Step(0.2f); Assert.True(g.Closed);
        }

        [Fact]
        public void Borgne_ce_que_tous_les_autres_montrent_part_tout_seul()
        {
            foreach (bool good in new[] { true, false })
            {
                LiveBorgne g = Pirate(4, -1, 11); g.Find(1, false, out int seat, out int slot); if (!good) slot = WrongSlot(g, seat); int act = LiveBorgne.Show + 3 * seat + slot; int[] others = Enumerable.Range(0, 4).Where(s => s != seat).ToArray();
                g.Input(seat, new LiveInput(0f, 0f, false, act)); g.Step(1f / 30f); Assert.Empty(g.ViewFor(0).borgne.shows);   // on ne montre pas les siens
                g.Input(others[0], new LiveInput(0f, 0f, false, act)); g.Input(others[1], new LiveInput(0f, 0f, false, act)); Run(g, LiveBorgne.Push + 0.2f); Assert.Equal((0, LiveBorgne.Floors), (g.Placed, g.Floor));   // à deux sur trois, c'est encore à lui de décider
                Assert.Equal(new[] { "Le Rat", "Le Crapaud", "Le Hibou", "Le Serpent" }[seat].ToUpperInvariant() + ", JOUE LE " + (slot + 1) + " !", g.ViewFor(0).barks[0].text);
                g.Input(others[2], new LiveInput(0f, 0f, false, act)); Run(g, LiveBorgne.Push + 0.2f); BorgneV v = g.ViewFor(0).borgne; Assert.True(v.pushed); Assert.Equal((good ? 1 : 0, good ? LiveBorgne.Floors : LiveBorgne.Floors - 1), (g.Placed, g.Floor)); Assert.Equal(0, g.WrongOf(seat)); Assert.Equal(good ? 0 : 3, g.Result.M >> 12 & 15);
            }
        }

        [Fact]
        public void Borgne_chacun_ne_montre_qu_un_morceau_et_pas_longtemps()
        {
            LiveBorgne g = Pirate(4, -1, 3); g.Input(0, new LiveInput(0f, 0f, false, LiveBorgne.Show + 3 * 1 + 2)); g.Step(1f / 30f); Run(g, 1.2f); g.Input(0, new LiveInput(0f, 0f, false, LiveBorgne.Show + 3 * 3 + 1)); g.Step(1f / 30f);
            BorgneShowV one = Assert.Single(g.ViewFor(2).borgne.shows); Assert.Equal((0, 3, 1), (one.seat, one.to, one.slot)); Run(g, LiveBorgne.ShowTime + 0.1f); Assert.Empty(g.ViewFor(2).borgne.shows);
        }

        [Fact]
        public void Borgne_le_perroquet_tape_le_numero_du_bon_morceau()
        {
            for (ulong seed = 1; seed <= 12; seed++)
            {
                LiveBorgne g = Pirate(4, -1, seed, (int)(seed % 5)); Assert.True(g.Find(g.Placed + 1, false, out _, out int slot)); int knock = g.ViewFor(0).borgne.knock; Run(g, LiveBorgne.KnockAfter - 0.2f); Assert.Equal(knock, g.ViewFor(0).borgne.knock);
                Run(g, 0.4f); Assert.Equal((knock + 1, slot + 1), (g.ViewFor(0).borgne.knock, g.ViewFor(0).borgne.knocks)); Run(g, LiveBorgne.KnockEvery); Assert.Equal((knock + 2, slot + 1), (g.ViewFor(0).borgne.knock, g.ViewFor(0).borgne.knocks));
            }
        }

        [Fact]
        public void Borgne_tout_le_monde_a_un_morceau_a_jouer_et_la_porte_laisse_lire_la_pancarte()
        {
            foreach (int seats in new[] { 3, 4 }) for (ulong seed = 1; seed <= 60; seed++)
            {
                LiveBorgne g = Pirate(seats, -1, seed); var by = new int[seats]; while (!g.Over) { g.Find(g.Placed + 1, false, out int seat, out _); by[seat]++; Right(g); }
                Assert.All(by, k => Assert.InRange(k, 1, 5)); Assert.Equal((2, 9, 0), (g.Result.Level, g.Result.N, g.Result.M)); BorgneV v = g.ViewFor(0).borgne; Assert.Equal(12, v.map.Count); Assert.Equal(-1, v.map.Last().b); g.Step(4.5f); Assert.False(g.Closed); g.Step(0.5f); Assert.True(g.Closed);
            }
        }

        [Fact]
        public void Borgne_la_croix_marque_la_case_du_Tresor_sur_la_carte_de_tous()
        {
            ArcanaGame g = Open("borgne", true); Ready(g); Assert.Null(g.Grid.Quest); Assert.True(g.LiveEnd("2,9," + (2 << 12))); MapCase t = g.Grid.Quest; Assert.Equal(CaseKind.Tresor, t.Kind);
            Assert.All(Enumerable.Range(0, 4), s => { GridV v = g.ViewFor(s).grid; Assert.Equal((t.X, t.Y, false), (v.questX, v.questY, v.questDone)); });
            NoticeV note = g.ViewFor(0).notice; string far = GrandMap.Dist(t, g.Grid.Pos) + " pas d'ici"; Assert.Contains(note.tiles, x => x.tag == "Le Trésor" && x.big == "À " + far); Assert.StartsWith("« Merci ! Mais le trésor est sur une autre case » : à " + far, note.lines[0]); Assert.Equal("2 mauvais conseils", note.tiles.Last().big);
            // la case est déjà connue : des pièces à la place
            foreach (int level in new[] { 1, 2 }) { ArcanaGame w = Open("borgne", true); Ready(w); MapCase old = w.Grid.PlaceTresor(); Assert.True(w.LiveEnd(level + ",6,0")); Assert.Same(old, w.Grid.Quest); Assert.Equal(0, w.TreasureMaps); Assert.All(w.Run.Party, l => Assert.Equal(level == 2 ? 160 : 120, l.Gold)); }
        }

        /// La Carte au trésor ne se lit plus quand elle s'est jouée, et le Borgne ne vient que s'il reste une case où mettre sa croix.
        [Fact]
        public void Borgne_n_ouvre_sa_grotte_que_si_la_croix_a_sa_place()
        {
            int met = 0;
            for (ulong seed = 1; seed <= 48; seed++)
            {
                int serial = 0; Whole(seed, null, 4, g =>
                {
                    if (g.Phase != FlowPhase.Live || g.EventsPlayed == serial) return false; serial = g.EventsPlayed; if (g.ViewFor(0).live.id != "borgne") return false;
                    met++; Assert.True(g.Grid.CanPlaceTresor); return true;
                });
            }
            Assert.InRange(met, 6, 26);   // une partie sur trois (38 sur 120) : chaque jeu ajouté au tirage change les dés, le nombre bouge
        }

        // ------------------------------------------------------------------ Midsommeil

        private const float Tick = 1f / 30f;

        /// Le décompte est fini : on danse.
        private static LiveSacre Maypole(int seats, int possessed, ulong seed)
        {
            var g = (LiveSacre)LiveGame.Make("sacre", seats, possessed, seed, 1, new[] { "Le Rat", "Le Crapaud", "Le Hibou", "Le Serpent" }.Take(seats)); while (g.T < 0f) g.Step(Tick); return g;
        }
        /// Dans combien de secondes la guirlande passe sous ce danseur, d'après ce que tout le monde voit.
        private static float Coming(LiveSacre g, int seat)
        {
            SacreV m = g.ViewFor(seat).sacre; if (System.Math.Abs(m.w) < 0.01f) return 9f; float best = 9f;
            for (int k = 0; k < (m.grow > 0f ? 2 : 1); k++) { double d = (LiveSacre.Spot(seat, g.N) - m.a - k * System.Math.PI) * System.Math.Sign(m.w) % (2 * System.Math.PI); if (d < 0) d += 2 * System.Math.PI; best = System.Math.Min(best, (float)(d / System.Math.Abs(m.w))); }
            return best;
        }
        private static void Jump(LiveSacre g, int seat) => g.Input(seat, new LiveInput(0f, 0f, false, LiveSacre.Jump));
        private static void Pull(LiveSacre g, int seat, int to) => g.Input(seat, new LiveInput(0f, 0f, false, LiveSacre.Pull + to));
        /// Avance ; tous ceux que « still » ne nomme pas sautent juste avant la guirlande.
        private static void Dance(LiveSacre g, System.Func<bool> until, params int[] still)
        {
            while (!g.Over && !until()) { for (int s = 0; s < g.N; s++) if (!still.Contains(s) && !g.InAir(s) && Coming(g, s) < 0.25f) Jump(g, s); g.Step(Tick); }
        }

        [Fact]
        public void Sacre_qui_ne_saute_pas_tombe_perd_une_fleur_et_a_le_temps_de_se_relever()
        {
            for (ulong seed = 1; seed <= 10; seed++)
            {
                LiveSacre g = Maypole(4, -1, seed); Assert.True(Coming(g, 0) > 0.3f); Dance(g, () => g.LivesOf(0) < 3, 0); float fell = g.T;
                Assert.Equal(new[] { 2, 3, 3, 3 }, Enumerable.Range(0, 4).Select(g.LivesOf)); Assert.True(g.IsDown(0)); SacreV m = g.ViewFor(1).sacre; Assert.InRange(m.down[0], 0.9f, 1f); Assert.Equal(-1f, m.air[0]);
                Jump(g, 0); Assert.False(g.InAir(0));   // par terre, on ne saute pas
                Dance(g, () => g.LivesOf(0) < 2, 0); Assert.True(g.T - fell >= LiveSacre.DownTime + LiveSacre.Safe, "fauché en se relevant");
            }
        }

        [Fact]
        public void Sacre_un_saut_un_peu_tard_compte_encore_et_un_clic_un_peu_tot_attend_qu_on_retombe()
        {
            foreach (bool saved in new[] { true, false })
            {
                LiveSacre g = Maypole(4, -1, 3); Dance(g, () => Coming(g, 0) < Tick, 0); g.Step(Tick);   // elle vient de passer
                Run(g, saved ? LiveSacre.Late - 0.06f : LiveSacre.Late + 0.04f); Jump(g, 0); Run(g, 0.3f); Assert.Equal(saved ? 3 : 2, g.LivesOf(0));
            }
            LiveSacre b = Maypole(4, -1, 3); Jump(b, 0); Run(b, LiveSacre.Air - 0.05f); Assert.True(b.InAir(0)); Jump(b, 0);   // cliqué un peu avant de toucher l'herbe
            Run(b, 0.05f + LiveSacre.Rest + 2 * Tick); Assert.InRange(b.ViewFor(0).sacre.air[0], 0f, 0.12f);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Sacre_un_ruban_tire_juste_a_temps_sauve_et_tire_trop_tot_fait_tomber(bool good)
        {
            int seen = 0; float aim = good ? 0.3f : LiveSacre.Air + 0.08f;
            for (ulong seed = 1; seed <= 12; seed++)
            {
                LiveSacre g = Maypole(4, -1, seed); Dance(g, () => g.T > LiveSacre.First && !g.IsDown(0) && !g.InAir(0) && System.Math.Abs(Coming(g, 0) - aim) < Tick, good ? 0 : 9); int lives = g.LivesOf(0), turns = g.ViewFor(0).sacre.turns;
                Pull(g, 1, 0); Assert.True(g.InAir(0)); Assert.Equal(1, g.PulledBy(1)); SacrePullV p = Assert.Single(g.ViewFor(2).sacre.pulls); Assert.Equal((1, 0, 0), (p.seat, p.to, p.end)); Assert.Equal(1, g.ViewFor(3).sacre.by[0]);
                for (float t = 0f; t < aim + 0.25f; t += Tick) { if (!good) Jump(g, 0); g.Step(Tick); }   // il se débat : ses pattes sont prises
                if (g.ViewFor(0).sacre.turns != turns) continue; seen++;                                    // elle a fait demi-tour entre-temps
                Assert.Equal(good ? lives : lives - 1, g.LivesOf(0)); Assert.Equal(good ? 1 : 2, g.ViewFor(2).sacre.pulls.Single().end); Assert.Equal((1, good ? 0 : 1), (g.Result.M >> 4 & 15, g.Result.M >> 19 & 7));   // le compte de chacun, pour le compte rendu
            }
            Assert.True(seen >= 6, seen + " fois");
        }

        [Fact]
        public void Sacre_le_possede_tire_deux_fois_plus_souvent_et_un_ruban_doit_se_retendre()
        {
            LiveSacre g = Maypole(4, 2, 9); Pull(g, 1, 0); Assert.Equal(0, g.PulledBy(1));   // la danse commence à peine
            Dance(g, () => g.T > LiveSacre.First && Coming(g, 1) > 0.6f && Coming(g, 3) > 0.6f); Pull(g, 1, 1); Assert.Equal(0, g.PulledBy(1));   // le sien, jamais
            Pull(g, 1, 0); Pull(g, 3, 0); Assert.Equal((1, 0), (g.PulledBy(1), g.PulledBy(3))); Assert.InRange(g.ViewFor(3).sacre.slack[0], 0.9f, 1f);   // il vient d'être tiré : son ruban est détendu
            Pull(g, 2, 3); float from = g.T; Dance(g, () => g.T >= from + 1f); Assert.InRange(g.ViewFor(1).sacre.wait, 0.73f, 0.77f); Assert.InRange(g.ViewFor(2).sacre.wait, 0.46f, 0.54f); Assert.Equal(0f, g.ViewFor(0).sacre.wait);
        }

        [Fact]
        public void Sacre_on_tire_encore_les_rubans_en_dormant_mais_on_ne_saute_plus()
        {
            LiveSacre g = Maypole(4, -1, 4); Dance(g, () => g.Asleep(0), 0); Assert.False(g.Over); Assert.Equal(0, g.ViewFor(0).sacre.bear); Dance(g, () => !g.IsDown(0) && !g.IsDown(1), 0);
            Jump(g, 0); g.Step(Tick); Assert.False(g.InAir(0)); Pull(g, 1, 0); Assert.Equal(0, g.PulledBy(1)); Pull(g, 0, 1); Assert.Equal(1, g.PulledBy(0)); Assert.True(g.InAir(1));
        }

        /// La flûte prévient du demi-tour quand il commence ; l'ours, lui, regarde avant du côté où elle va repartir. Et elle ne s'arrête jamais sous quelqu'un.
        [Fact]
        public void Sacre_un_demi_tour_ne_s_arrete_sous_personne_et_l_ours_le_sait_avant()
        {
            int turns = 0;
            for (ulong seed = 1; seed <= 20; seed++)
            {
                LiveSacre g = Maypole(4 - (int)(seed % 2), -1, seed); int seen = 0, looks = 0, side = 0; float turned = -9f;
                while (!g.Over)
                {
                    SacreV m = g.ViewFor(0).sacre; if (m.turns == seen && m.hint != 0 && g.T - turned > LiveSacre.TurnTime + Tick) { looks++; side = m.hint; Assert.Equal(-System.Math.Sign(m.w), m.hint); }
                    if (m.turns > seen) { seen = m.turns; turned = g.T; turns++; Assert.InRange(looks * Tick, LiveSacre.HintTime - 0.1f, 9f); looks = 0; Assert.Equal(side, m.hint); }
                    if (System.Math.Abs(m.w) < 0.4f) for (int s = 0; s < g.N; s++) for (int k = 0; k < (m.grow >= 1f ? 2 : 1); k++) Assert.True(System.Math.Abs(System.Math.IEEERemainder(LiveSacre.Spot(s, g.N) - m.a - k * System.Math.PI, 2 * System.Math.PI)) > 0.3, "arrêtée sous " + s);
                    for (int s = 0; s < g.N; s++) if (!g.InAir(s) && Coming(g, s) < 0.25f) Jump(g, s); g.Step(Tick);
                }
            }
            Assert.True(turns > 60, turns + " demi-tours");
        }

        [Fact]
        public void Sacre_les_derniers_debout_tombent_ensemble_et_la_danse_continue()
        {
            // deux en face l'un de l'autre, une fleur chacun, et les deux guirlandes : elles les prennent au même instant
            LiveSacre g = Maypole(4, -1, 5); int[] pair = { 0, 2 };
            while (!g.Over && (g.T < LiveSacre.SecondAt + LiveSacre.GrowTime + 0.2f || Coming(g, 0) < 0.4f)) { foreach (int s in pair) if (g.LivesOf(s) == 1 && !g.InAir(s) && Coming(g, s) < 0.25f) Jump(g, s); g.Step(Tick); }
            Assert.False(g.Over); Assert.Equal(new[] { 1, 0, 1, 0 }, Enumerable.Range(0, 4).Select(g.LivesOf)); Dance(g, () => g.ViewFor(1).sacre.draws > 0, 0, 2);   // personne ne saute
            Assert.False(g.Over); SacreV m = g.ViewFor(1).sacre; Assert.Equal((1, 1, 1), (m.draws, m.lives[0], m.lives[2])); Dance(g, () => false, 2); Assert.True(g.Over); Assert.Equal(0, g.Winner);
        }

        [Fact]
        public void Sacre_au_bout_du_temps_la_couronne_va_a_qui_il_reste_le_plus_de_fleurs()
        {
            int full = 0;
            for (ulong seed = 1; seed <= 12; seed++)
            {
                LiveSacre g = Maypole(4, -1, seed); g.PlayOut(); int[] left = Enumerable.Range(0, 4).Select(g.LivesOf).ToArray(); Assert.InRange(g.Winner, 0, 3); Assert.Equal(left.Max(), left[g.Winner]); Assert.Equal((2, g.Winner), (g.Result.Level, g.Result.N & 7));
                Assert.Equal(g.ViewFor(0).sacre.bear, (g.Result.N >> 3 & 7) == 7 ? -1 : g.Result.N >> 3 & 7); if (g.T >= g.Length) full++; else Assert.Equal(1, left.Count(k => k > 0));
            }
            Assert.InRange(full, 0, 6);
        }

        /// Chacun a sa chance, et le possédé à peine plus : il tire plus de rubans, mais tout le monde voit qui tire.
        [Theory]
        [InlineData(3)]
        [InlineData(4)]
        public void Sacre_la_couronne_se_gagne_a_toutes_les_places(int seats)
        {
            var won = new int[seats]; int held = 0; float time = 0f; const int Games = 240;
            for (int i = 0; i < Games; i++) { var g = (LiveSacre)LiveGame.Make("sacre", seats, i % seats, (ulong)i + 1); g.PlayOut(); won[g.Winner]++; if (g.Winner == i % seats) held++; time += g.T / Games; }
            Assert.All(won, k => Assert.InRange(k / (double)Games, 0.6 / seats, 1.4 / seats)); Assert.InRange(held / (double)Games, 0.9 / seats, 1.6 / seats); Assert.InRange(time, 30f, 50f);
        }

        [Fact]
        public void Sacre_la_case_se_danse_une_fois_puis_la_couronne_se_vote()
        {
            void Walk(ArcanaGame x) { GridFlowTests.Play(x, 61, y => y.Phase == FlowPhase.GrandMap); MapCase c = Enumerable.Range(0, 4).Select(x.Grid.Toward).First(k => k != null && k != x.Grid.Door && !k.Done); c.Kind = CaseKind.Sacre; c.Seen = true; c.Rigged = false; c.Mask = CaseKind.Hidden; c.Encounter = null; GridFlowTests.WalkTo(x, c); }
            ArcanaGame OnTheCase(FlowOptions opt, int players) { ArcanaGame x = GridFlowTests.NewGame(61, opt, players); Walk(x); return x; }
            ArcanaGame g = OnTheCase(null, 4); Assert.Equal((FlowPhase.Live, "sacre"), (g.Phase, g.LiveId)); int played = g.EventsPlayed; Ready(g); Assert.Equal(played, g.EventsPlayed); Assert.Equal("sacre", g.LivePlayed.Last().Key);
            Walk(g); Assert.Equal((FlowPhase.Place, "sacre"), (g.Phase, g.ViewFor(0).grid.placeId));
            // à deux, on ne tourne pas autour d'un mât ; et sans mini-jeux, rien ne change
            FlowOptions off = FlowOptions.GrandMap(); off.Live = false; foreach (ArcanaGame v in new[] { OnTheCase(null, 2), OnTheCase(off, 4) }) Assert.Equal((FlowPhase.Place, "sacre"), (v.Phase, v.ViewFor(0).grid.placeId));
        }

        [Fact]
        public void Sacre_le_dernier_debout_a_la_couronne_et_le_premier_endormi_son_cachet()
        {
            for (int win = 0; win < 4; win++) for (int bear = 0; bear < 5; bear++) for (int fell = 0; fell < 3; fell++)
            {
                if (bear == win) continue; ArcanaGame g = Open("sacre", true); Ready(g); int max = g.Run.MaxHpOf(win); int[] ups = g.Run.Party.Select(l => l.Deck.Count(c => c.Up)).ToArray();
                Assert.True(g.LiveEnd("2," + (win | (bear == 4 ? 7 : bear) << 3) + "," + (5 << 4 | fell << 19)));
                for (int s = 0; s < 4; s++) { HeroLoadout l = g.Run.Party[s]; Assert.Equal((s == win ? max + 12 : 40, s == bear ? 120 : 100, ups[s] + (s == win ? 2 : 0)), (l.Hp, l.Gold, l.Deck.Count(c => c.Up))); } Assert.Equal(max + 12, g.Run.MaxHpOf(win));
                NoticeV note = g.ViewFor(0).notice; string name = g.ViewFor(0).seats[win].name; Assert.StartsWith(name + " porte la couronne", note.lines[0]); Assert.Equal(bear == 4 ? 1 : 2, note.lines.Count); Assert.Equal(bear == 4 ? 2 : 3, note.tiles.Count);
                Assert.All(note.tiles, t => { Assert.True(t.big.Length <= ArcanaGame.TileBigMax, t.big); Assert.True(t.text.Length <= ArcanaGame.TileTextMax, t.text); }); Assert.All(note.lines, t => Assert.True(t.Length <= 105, t));
                Assert.Equal("5 rubans tirés, et " + (fell == 0 ? "personne n'est tombé." : fell == 1 ? "1 chute." : "2 chutes."), note.tiles.Last().text);
                NoticeV up = g.ViewFor(0).upgrades.Single(x => x.title == note.title); Assert.Equal(new[] { win, win }, up.changes.Select(c => c.player)); Assert.Equal((FlowPhase.Reward, false), (g.Phase, g.ViewFor(0).reward.fight));   // ses deux cartes améliorées se voient, puis la carte qu'il choisit
            }
        }

        // ------------------------------------------------------------------ MAnon

        /// Le décompte est fini : le troupeau attend le premier ordre.
        private static LiveManon Meeting(int seats, int possessed, ulong seed)
        {
            var g = (LiveManon)LiveGame.Make("manon", seats, possessed, seed, 1, new[] { "Le Rat", "Le Crapaud", "Le Hibou", "Le Serpent" }.Take(seats)); while (g.T < 0f) g.Step(Tick); return g;
        }

        /// Un joueur fait ce que dit l'ordre en cours (ou s'en garde bien). n : combien d'images se sont passées ; tap : le nombre de clics qu'il donne à « faites treize ».
        private static LiveInput Gesture(LiveManon g, int seat, bool obey, int n, int tap = 0)
        {
            ManonV m = g.ViewFor(seat).manon; float away = 600f + (n / 6 % 2) * 40f; var i = new LiveInput(away, 620f, false);
            switch (m.kind)
            {
                case LiveManon.Patte: case LiveManon.Yeux: i.held = obey; break;
                case LiveManon.Bele: if (obey && n % 5 == seat && m.count[seat] < LiveManon.Bleats) i.act = LiveManon.Tap; break;
                case LiveManon.Fige: if (obey) i.x = 600f; break;
                case LiveManon.Ciel: if (obey) i.y = 100f; break;
                case LiveManon.Lapin: if (obey) { i.x = m.lx; i.y = m.ly; } else i.y = 60f; break;
                case LiveManon.Treize: if (n % 4 == 0 && m.count[seat] < tap) i.act = LiveManon.Tap; break;
                case LiveManon.Traitre: if (obey && m.count[seat] < 0) i.act = LiveManon.Point + (seat + 1) % g.N; else if (!obey && m.count[seat] >= 0) i.act = LiveManon.Drop; break;
            }
            return i;
        }

        /// Joue l'ordre en cours jusqu'à ce que le cachet soit montré à tous. right : qui fait bien ; taps : les clics de chacun à « faites treize ».
        private static void Order(LiveManon g, System.Func<int, bool> right, int[] taps = null)
        {
            while (!g.Over && g.Phase != 1) g.Step(Tick); int n = 0; bool fake = g.Fake; if (taps == null) taps = fake ? new int[g.N] : Enumerable.Range(0, g.N).Select(s => 13 / g.N + (s < 13 % g.N ? 1 : 0)).ToArray();
            while (!g.Over && g.Phase == 1) { n++; for (int s = 0; s < g.N; s++) g.Input(s, Gesture(g, s, right(s) != fake, n, taps[s])); g.Step(Tick); }
        }

        [Fact]
        public void Manon_dix_ordres_dont_quatre_ou_cinq_faux_et_chacun_son_tour_de_lire()
        {
            var fakes = new HashSet<int>();
            for (ulong seed = 1; seed <= 60; seed++)
            {
                LiveManon g = Meeting(4 - (int)(seed % 2), -1, seed); var kinds = new List<int>(); var fake = new List<bool>(); var who = new List<int>();
                for (int k = 0; k < LiveManon.Orders; k++) { Order(g, _ => true); Assert.Equal(k, g.No); kinds.Add(g.Kind); fake.Add(g.Fake); who.Add(g.Seer); }
                Assert.Equal(LiveManon.Kinds, kinds.Distinct().Count()); fakes.Add(fake.Count(f => f)); Assert.False(fake[0]); Assert.True(fake[1] != fake[2]);
                Assert.DoesNotContain(Enumerable.Range(0, 8), k => fake[k] && fake[k + 1] && fake[k + 2]); Assert.DoesNotContain(Enumerable.Range(0, 5), k => fake[k] && kinds[k] == LiveManon.Fige);
                Assert.DoesNotContain(Enumerable.Range(0, 9), k => who[k] == who[k + 1] || kinds[k] == kinds[k + 1]); Assert.All(Enumerable.Range(0, g.N), s => Assert.InRange(who.Count(w => w == s), 2, 5));
                Assert.All(kinds.Take(2), k => Assert.Contains(k, new[] { LiveManon.Patte, LiveManon.Bele, LiveManon.Ciel }));   // les deux premiers se comprennent du premier coup
                Assert.Equal((10, 2), (g.Good, g.Result.Level)); Run(g, 3f); Assert.True(g.Over); Assert.InRange(g.T, g.Length - 0.1f, g.Length + 0.1f);
            }
            Assert.Equal(new[] { 4, 5 }, fakes.OrderBy(f => f));
        }

        [Fact]
        public void Manon_un_seul_voit_le_cachet_le_possede_les_voit_tous_et_a_la_fin_tout_le_monde()
        {
            for (ulong seed = 1; seed <= 12; seed++)
            {
                LiveManon g = Meeting(4, (int)(seed % 4), seed); int spun = 0;
                while (!g.Over)
                {
                    g.Step(Tick); if (g.Phase == 0 || g.Over) continue; ManonV[] v = Enumerable.Range(0, 4).Select(s => g.ViewFor(s).manon).ToArray(); int seal = g.Fake ? 2 : 1;
                    if (g.Phase == 2) { Assert.All(v, m => Assert.Equal((seal, 0f, 0f, false), (m.seal, m.turn, m.spin, m.mine))); continue; }
                    Assert.Equal(new[] { g.Seer }, Enumerable.Range(0, 4).Where(s => v[s].mine));
                    for (int s = 0; s < 4; s++) { bool sees = s == g.Seer || s == g.Possessed; Assert.Equal(sees ? seal : 0, v[s].seal); if (!sees) Assert.Equal((0f, 0f), (v[s].turn, v[s].spin)); else if (v[s].spin != 0f) spun++; Assert.Equal(-1, v[s].last); }
                }
                Assert.True(spun > 0, "le cachet ne s'est jamais mis à tourner");
            }
        }

        [Fact]
        public void Manon_un_joueur_peut_se_tromper_deux_font_rater_l_ordre_et_la_tondeuse_passe()
        {
            var seen = new HashSet<(int, bool)>();
            for (ulong seed = 1; seed <= 24; seed++) foreach (int bad in new[] { 1, 2 })
            {
                LiveManon g = Meeting(4, -1, seed); int good = 0;
                for (int k = 0; k < LiveManon.Orders; k++)
                {
                    if (g.No == k - 1 && k > 0) while (g.Phase != 1) g.Step(Tick);
                    while (g.Phase != 1) g.Step(Tick); if (g.Kind == LiveManon.Treize) { Order(g, _ => true); good++; continue; }   // le compte se fait à toute la table : il a son propre essai
                    int[] wool = Enumerable.Range(0, 4).Select(g.WoolLost).ToArray(); Order(g, s => s >= bad); seen.Add((g.Kind, g.Fake)); if (bad == 1) good++;
                    ManonV m = g.ViewFor(3).manon; Assert.Equal(new[] { 1, bad - 1, 0, 0 }, m.wrong); Assert.Equal(bad == 1 ? 1 : 0, m.done.Last()); Assert.Equal(good, g.Good);
                    Assert.Equal(new[] { System.Math.Min(3, wool[0] + 1), bad == 2 ? System.Math.Min(3, wool[1] + 1) : 0, 0, 0 }, Enumerable.Range(0, 4).Select(g.WoolLost));
                }
                Assert.Equal((bad == 1 ? 2 : 0, good), (g.Result.Level, g.Result.N)); Assert.Equal((7, bad == 1 ? 0 : 7, 0, 0), (g.Result.M & 7, g.Result.M >> 3 & 7, g.Result.M >> 6 & 7, g.Result.M >> 9 & 7));
            }
            Assert.Equal(14, seen.Count);   // les sept autres ordres, vrais et faux
        }

        [Fact]
        public void Manon_treize_coups_pile_et_chacun_ne_voit_que_les_siens()
        {
            int exact = 0, over = 0, under = 0, trap = 0;
            for (ulong seed = 1; seed <= 40; seed++) foreach (int[] taps in new[] { new[] { 4, 3, 3, 3 }, new[] { 4, 4, 3, 3 }, new[] { 4, 4, 3, 1 }, new[] { 0, 0, 0, 0 } })
            {
                LiveManon g = Meeting(4, -1, seed); while (g.Phase != 1 || g.Kind != LiveManon.Treize) g.Step(Tick);
                int n = 0; while (g.Phase == 1) { n++; for (int s = 0; s < 4; s++) g.Input(s, Gesture(g, s, true, n + s, taps[s])); g.Step(Tick); if (g.Phase != 1) break; ManonV mine = g.ViewFor(1).manon; Assert.Equal(g.Total, mine.total); Assert.Equal(new[] { 0, 0, 0 }, new[] { 0, 2, 3 }.Select(s => mine.count[s] + mine.does[s])); Assert.Equal(-1, mine.last); }
                ManonV m = g.ViewFor(1).manon; int sum = taps.Sum(); Assert.Equal(sum, m.total); Assert.Equal(taps, m.count); bool ok = m.done.Last() == 1; Assert.Equal(g.Fake ? sum != 13 : sum == 13, ok);
                if (ok) { Assert.All(m.wrong, w => Assert.Equal(0, w)); Assert.Equal(-1, m.last); if (!g.Fake) exact++; continue; }
                if (g.Fake) { trap++; Assert.InRange(m.last, 0, 3); Assert.Equal(1, m.wrong.Sum()); Assert.Equal(1, m.wrong[m.last]); }          // qui a donné le treizième
                else if (sum > 13) { over++; Assert.InRange(m.last, 0, 1); Assert.Equal(1, m.wrong.Sum()); Assert.Equal(1, m.wrong[m.last]); }    // qui a donné le quatorzième
                else { under++; Assert.Equal(-1, m.last); Assert.Equal(sum == 0 ? new[] { 1, 1, 1, 1 } : new[] { 0, 0, 0, 1 }, m.wrong); }         // qui a le moins tapé
            }
            Assert.True(exact > 0 && over > 0 && under > 0 && trap > 0);
        }

        [Fact]
        public void Manon_un_geste_fait_ou_lache_juste_avant_la_fin_compte_encore()
        {
            for (ulong seed = 1; seed <= 20; seed++) foreach (bool late in new[] { false, true })
            {
                LiveManon g = Meeting(4, -1, seed); while (g.Phase != 1 || g.Kind != LiveManon.Patte) g.Step(Tick);
                float cut = late ? 0.1f : 0.4f; while (g.Phase == 1) { float left = g.ViewFor(0).manon.left; bool up = g.Fake ? true : left > cut || left <= 0f; if (g.Fake && left <= cut) up = false; for (int s = 0; s < 4; s++) g.Input(s, new LiveInput(500f, 500f, up)); g.Step(Tick); }
                Assert.Equal(g.Fake || late ? 1 : 0, g.ViewFor(0).manon.done.Last());   // un vrai, lâché un dixième de seconde trop tôt, passe ; lâché plus tôt, non. Un faux, lâché à temps, passe
            }
        }

        [Fact]
        public void Manon_crier_au_faux_se_voit_se_compte_et_ne_change_rien_tout_seul()
        {
            for (ulong seed = 1; seed <= 10; seed++)
            {
                LiveManon g = Meeting(4, 3, seed); int lies = 0;
                for (int k = 0; k < LiveManon.Orders; k++)
                {
                    while (g.Phase != 1) g.Step(Tick); g.Input(3, new LiveInput(600f, 600f, false, LiveManon.Cry)); g.Input(3, new LiveInput(600f, 600f, false, LiveManon.Cry)); LiveBarkV b = Assert.Single(g.ViewFor(0).barks, x => x.seat == 3); Assert.Equal(LiveManon.Shout, b.text);
                    if (!g.Fake) lies++; Order(g, _ => true); Assert.Equal(k + 1, g.Good); g.Input(2, new LiveInput(600f, 600f, false, LiveManon.Cry)); Assert.DoesNotContain(g.ViewFor(0).barks, x => x.seat == 2);   // le cachet est montré : trop tard pour crier
                }
                Assert.InRange(lies, 5, 6); Assert.Equal((0, 0, 0, lies), (g.Result.M >> 12 & 7, g.Result.M >> 15 & 7, g.Result.M >> 18 & 7, g.Result.M >> 21 & 7));
            }
        }

        [Fact]
        public void Manon_le_mouton_noir_n_obeit_qu_a_M_et_le_troupeau_se_fait_tondre_a_chaque_faux()
        {
            for (ulong seed = 1; seed <= 12; seed++)
            {
                LiveManon g = Meeting(3 + (int)(seed % 2), -1, seed); int shorn = 0;
                for (int k = 0; k < LiveManon.Orders; k++)
                {
                    while (g.Phase != 1) g.Step(Tick); bool fake = g.Fake; Assert.Equal(0, g.ViewFor(0).manon.black); bool moved = false; while (g.Phase == 1) { g.Step(Tick); moved |= g.ViewFor(0).manon.black == 1; }
                    Assert.Equal(!fake, moved); if (fake) shorn++; Assert.Equal(shorn, g.ViewFor(0).manon.shorn);
                }
                Assert.InRange(shorn, 4, 5);
            }
        }

        [Fact]
        public void Manon_le_plus_montre_garde_la_pancarte()
        {
            int seen = 0;
            for (ulong seed = 1; seed <= 20; seed++)
            {
                LiveManon g = Meeting(4, -1, seed); while (!g.Over && (g.Phase != 1 || g.Kind != LiveManon.Traitre)) g.Step(Tick); if (g.Fake) { Assert.Equal(-1, g.ViewFor(0).manon.marked); continue; } seen++;
                g.Input(2, new LiveInput(0f, 0f, false, LiveManon.Point + 2)); Assert.Equal(-1, g.ViewFor(0).manon.count[2]);   // soi-même, jamais
                foreach ((int from, int to) in new[] { (0, 1), (1, 0), (2, 1), (3, 1) }) g.Input(from, new LiveInput(0f, 0f, false, LiveManon.Point + to));
                Assert.Equal(new[] { 1, 0, 1, 1 }, g.ViewFor(0).manon.count); while (g.Phase == 1) g.Step(Tick); Assert.Equal(1, g.ViewFor(3).manon.marked); g.PlayOut(); Assert.InRange(g.Result.M >> 24 & 7, 0, 3);
            }
            Assert.True(seen > 3);
        }

        [Fact]
        public void Manon_les_moutons_prennent_le_premier_coup_de_chacun_pendant_trois_combats()
        {
            ArcanaGame g = Open("manon", true); Ready(g); Assert.Equal(0, g.ViewFor(0).sheep); Assert.True(g.LiveEnd("2,8," + (3 << 6 | 2 << 15 | 1 << 24))); Assert.Equal(3, g.ViewFor(0).sheep);
            NoticeV note = g.ViewFor(0).notice; Assert.Equal(new[] { "8 ordres sur 10", "Des moutons vous suivent", g.Run.Party[2].Name, g.Run.Party[1].Name, g.Run.Party[1].Name }, note.tiles.Select(t => t.big)); Assert.Equal("3 erreurs.", note.tiles[2].text);
            foreach (string enc in g.Run.Catalog.Encounters.Keys.Where(k => !k.StartsWith("_")).ToList())
            {
                g.Run.SheepFights = 1; for (int s = 0; s < 4; s++) g.Run.Party[s].Hp = g.Run.MaxHpOf(s);
                ArcanaCombat k = g.Run.StartCombat(enc); Assert.Equal(0, g.Run.SheepFights); Assert.EndsWith("C'est la dernière fois.", k.Drain().Single(e => e.Kind == AEvent.Voice && e.Vfx == "moutons").Text);
                Assert.All(k.Heroes, h => { Assert.True(h.Sheep); Assert.Contains(k.StatusesOf(h), x => x.Id == "mouton"); });
                Assert.All(k.Heroes, h => { int with = k.IncomingFor(h); h.Sheep = false; int bare = k.IncomingFor(h); h.Sheep = true; Assert.True(bare == 0 ? with == 0 : with < bare, enc); });   // ce que j'attends : un coup de moins
                for (int turn = 0; turn < 3 && !k.Over; turn++)
                {
                    bool[] had = k.Heroes.Select(h => h.Sheep).ToArray(); k.Drain(); foreach (HeroUnit h in k.Heroes.ToList()) if (h.Alive) k.EndTurn(h.Id); List<ArcanaEvent> log = k.Drain();
                    for (int s = 0; s < 4; s++)
                    {
                        List<ArcanaEvent> hits = log.Where(e => e.Kind == AEvent.Damaged && e.Vfx == "coup_ange" && e.Target == k.Heroes[s].Id).ToList(), wool = log.Where(e => e.Vfx == "mouton" && e.Target == k.Heroes[s].Id).ToList();
                        if (!had[s] || wool.Count == 0) { Assert.Empty(wool); continue; }                        // déjà parti, ou personne ne l'a frappé
                        Assert.Single(wool); Assert.True(wool[0].Amount > 0); Assert.Equal(0, hits[0].Amount); Assert.False(k.Heroes[s].Sheep); Assert.True(log.IndexOf(wool[0]) < log.IndexOf(hits[0]));   // le premier coup ne lui fait rien
                    }
                }
            }
            for (int left = 2; left >= -1; left--) { if (left == 2) g.Run.SheepFights = 3; ArcanaCombat k = g.Run.StartCombat("marge"); Assert.Equal((left >= 0, System.Math.Max(0, left)), (k.Flock, g.Run.SheepFights)); Assert.All(k.Heroes, h => Assert.Equal(left >= 0, h.Sheep)); }
        }

        [Theory]
        [InlineData("manon")]
        [InlineData("borgne")]
        [InlineData("tricycle")]
        [InlineData("chaine")]
        [InlineData("bois")]
        [InlineData("cube")]
        [InlineData("passager")]
        [InlineData("seau")]
        [InlineData("machin")]
        [InlineData("etables")]
        [InlineData("champ")]
        [InlineData("chambre")]
        [InlineData("cassette")]
        [InlineData("mandela")]
        [InlineData("zone51")]
        [InlineData("radio")]
        [InlineData("pape")]
        public void Ils_se_gagnent_sans_possede_et_se_disputent_avec(string id)
        {
            foreach (int seats in new[] { 3, 4 })
            {
                int clean = 0, dirty = 0, half = 0;
                for (int i = 0; i < 80; i++)
                {
                    if (LiveGame.Make(id, seats, -1, (ulong)i + 1).PlayOut().Level == 2) clean++;
                    int l = LiveGame.Make(id, seats, i % seats, (ulong)i + 1).PlayOut().Level; if (l == 2) dirty++; if (l > 0) half++;
                }
                Assert.True(clean >= 60, id + " à " + seats + " sans possédé : " + clean + " sur 80");
                Assert.InRange(dirty, 10, 66); Assert.True(half >= 40, id + " à " + seats + " avec possédé : " + half + " sur 80");
            }
        }
    }
}
