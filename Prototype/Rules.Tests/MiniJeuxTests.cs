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

        /// Loïc, 26 décembre : « il faut que les jeu soit amusant et facile à comprendre ». Le but tient en une phrase, et la souris fait un geste, deux au plus.
        [Theory]
        [MemberData(nameof(All))]
        public void Le_but_tient_en_une_phrase_et_la_souris_en_deux_gestes(string id)
        {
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
                if (level == 2 && id == "pape") Assert.All(g.Run.Party, l => Assert.Equal(160, l.Gold));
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
            id == "garde" ? 3 - level : id == "zone51" ? (level == 2 ? 4 : level == 1 ? 2 : 0) : id == "mandela" ? level + 1 : id == "cassette" ? level + 2 : id == "radio" ? (level == 2 ? 8 : level == 1 ? 5 : 2) : id == "pape" ? (level == 2 ? 6 : level == 1 ? 4 : 1) : id == "chambre" ? (level == 2 ? 7 : level == 1 ? 4 : 2) : id == "champ" ? (level == 2 ? 6 : level == 1 ? 4 : 2) : id == "machin" ? level : id == "seau" ? (level == 2 ? 12 : level == 1 ? 7 : 3) : id == "cube" ? 2 * level : id == "bois" ? (level == 2 ? 26 : level == 1 ? 14 : 1) : id == "borgne" ? 3 + 3 * level : id == "manon" ? 2 + 3 * level : level == 2 ? 6 : level == 1 ? 4 : 2;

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
            bool tresor = true;   // une carte au trésor est déjà en route : celui du Borgne attend, et le suivant de la mémoire prend sa place
            string First(ulong seed, IEnumerable<string> recent)
            {
                FlowOptions opt = FlowOptions.GrandMap(); opt.RecentEvents = recent.Select(i => "mini_" + i).ToList();
                string first = ""; Whole(seed, opt, 4, g => { if (g.Phase == FlowPhase.Live && System.Array.IndexOf(LiveGame.Placed, g.LiveId) < 0) { first = g.LiveId; tresor = g.Grid.CanPlaceTresor; } return first.Length > 0; }); return first;
            }
            for (ulong s = 1; s <= 6; s++)
            {
                // il en reste trois que la table n'a jamais vus : c'est l'un d'eux qui sort
                string id = First(s, ids.Skip(3)); if (id.Length > 0) Assert.Contains(id, ids.Take(3));
                // elle les a tous vus : un de ceux du début de la mémoire, les plus anciens
                id = First(s, ids.Reverse()); if (id.Length > 0) Assert.Contains(id, ids.Reverse().Where(i => tresor || i != "borgne").Take(ArcanaGame.OldestEvents));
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

        /// Une garde sans robots, au moment où une mascotte est à ce pas dans le couloir de ce siège (0 au fond, 1 au milieu, 2 contre la porte).
        private static LiveGarde Night(int seats, ulong seed, out int door, int step = 1)
        {
            var g = (LiveGarde)LiveGame.Make("garde", seats, -1, seed); door = -1;
            for (int k = 0; k < 600 && door < 0; k++) { g.Step(1f / 30f); door = Enumerable.Range(0, seats).Select(d => (int?)d).FirstOrDefault(d => g.WhoAt(d.Value) >= 0 && g.WhoAt(d.Value) < LiveGarde.Cat && g.StepAt(d.Value) == step) ?? -1; }
            Assert.True(door >= 0); return g;
        }
        private static void Press(LiveGame g, int seat, int act) => g.Input(seat, new LiveInput(0f, 0f, false, act));
        private static void Until(LiveGame g, System.Func<bool> done, float most = 20f) { for (int k = 0; k < most * 30 && !g.Over && !done(); k++) g.Step(1f / 30f); Assert.True(done()); }

        [Theory]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        public void Garde_ma_tele_montre_la_porte_d_un_autre_et_chaque_porte_a_quelqu_un_qui_la_voit(int seats)
        {
            for (ulong s = 1; s < 20; s++)
            {
                var g = (LiveGarde)LiveGame.Make("garde", seats, -1, s); int[] first = Enumerable.Range(0, seats).Select(g.WatchOf).ToArray();
                Assert.All(Enumerable.Range(0, seats), p => { Assert.NotEqual(p, g.WatchOf(p)); Assert.Equal(p, g.WatchOf(g.EyeOf(p))); });
                Until(g, () => g.Inside == 1, 30f); Until(g, () => !g.Resting);   // une mascotte est entrée : les télés changent de couloir
                Assert.All(Enumerable.Range(0, seats), p => Assert.NotEqual(p, g.WatchOf(p)));
                if (seats > 2) Assert.All(Enumerable.Range(0, seats), p => Assert.NotEqual(first[p], g.WatchOf(p)));
            }
        }

        /// Rien, chez moi, ne dit qu'une mascotte arrive, sauf ses yeux à la dernière seconde : il faut qu'on me prévienne.
        [Fact]
        public void Garde_je_vois_le_couloir_d_un_autre_jamais_le_mien()
        {
            var g = (LiveGarde)LiveGame.Make("garde", 4, -1, 4); int glows = 0;
            for (int i = 0; i < 700 && !g.Over; i++)
            {
                g.Step(1f / 30f); if (g.Resting) continue;
                for (int p = 0; p < 4; p++)
                {
                    GardeV v = g.ViewFor(p).garde; Assert.Equal(g.WhoAt(g.WatchOf(p)), v.who); if (!v.eyes) continue;
                    glows++; Assert.Equal(2, g.StepAt(p)); Assert.InRange(g.WhoAt(p), 0, 2);
                }
            }
            Assert.True(glows > 10);
        }

        /// Prévenu, il ferme : elle se cogne, elle s'en va, et la porte se rouvre tout de suite. Même si l'on a fermé un peu tôt : la porte attend qu'elle arrive.
        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        public void Garde_une_porte_fermee_a_temps_l_arrete_et_se_rouvre(int step)
        {
            LiveGarde g = Night(4, 7, out int d, step); int eye = g.EyeOf(d); Press(g, eye, LiveGarde.Warn);
            LiveV v = g.ViewFor(d); Assert.Equal(1, v.garde.ring); Assert.Equal(eye, v.garde.by); Assert.EndsWith(", FERME !", v.barks.Single().text);
            Press(g, d, LiveGarde.Shut); Assert.Equal(1, g.ViewFor(d).garde.mine); Assert.Equal(1, g.ViewFor(eye).garde.his);
            Until(g, () => g.ViewFor(d).garde.bong == 1, 8f); Assert.Equal(0, g.Inside); Assert.Equal(-1, g.WhoAt(d)); Until(g, () => g.DoorOf(d) == 0, 1.5f); Assert.Equal(0, g.ViewFor(d).garde.nil);
        }

        /// Fermée pour rien, une porte se coince et tout passe dessous. La table voit si quelqu'un avait crié pour rien, ou si l'on a fermé tout seul.
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Garde_une_porte_fermee_pour_rien_se_coince(bool lied)
        {
            for (ulong s = 1; s < 60; s++)
            {
                var g = (LiveGarde)LiveGame.Make("garde", 4, -1, s); while (g.Clock < 20f) g.Step(1f / 30f, new[] { 0, 1, 2, 3 }); if (g.Resting || g.Over) continue;   // au milieu de la nuit
                int d = Enumerable.Range(0, 4).FirstOrDefault(k => g.WhoAt(k) < 0 && g.DoorOf(k) == 0); if (g.WhoAt(d) >= 0 || g.DoorOf(d) != 0) continue; int entered = g.Inside, nil = g.ViewFor(d).garde.nil;
                if (lied) Press(g, g.EyeOf(d), LiveGarde.Warn); Press(g, d, LiveGarde.Shut); int eye = g.EyeOf(d);
                int[] others = Enumerable.Range(0, 4).Where(k => k != d).ToArray(); for (int k = 0; k < 60 && g.WhoAt(d) < 0; k++) g.Step(1f / 30f, others); if (g.DoorOf(d) != 2) continue;   // quelqu'un arrivait déjà : elle n'est pas coincée
                Assert.Equal(nil + 1, g.ViewFor(d).garde.nil); Press(g, d, LiveGarde.Shut); Assert.Equal(2, g.DoorOf(d));   // rien à faire tant qu'elle remonte
                for (int k = 0; k < 270 && g.Inside == entered && !g.Over; k++) g.Step(1f / 30f, others);
                GardeV v = g.ViewFor(0).garde; if (g.Inside == entered || v.door != d) continue;
                Assert.Equal(lied ? LiveGarde.Lied : LiveGarde.Hasty, v.why); Assert.Equal(eye, v.eye); return;
            }
            Assert.Fail("aucune mascotte n'est passée sous une porte coincée");
        }

        [Fact]
        public void Garde_apres_une_entree_la_table_voit_qui_surveillait_et_ce_qu_il_a_fait()
        {
            LiveGarde g = Night(4, 3, out int d); int eye = g.EyeOf(d); Until(g, () => g.Inside == 1, 8f);
            Assert.All(Enumerable.Range(0, 4), p => { GardeV v = g.ViewFor(p).garde; Assert.Equal((d, eye, LiveGarde.Mute), (v.door, v.eye, v.why)); Assert.True(v.rest > 0f); Assert.Single(v.inside); });
            Assert.Equal(1, LiveGarde.MuteOf(g.Result.M, eye)); Assert.Equal(0, LiveGarde.AjarOf(g.Result.M, d));
            float clock = g.Clock; Press(g, d, LiveGarde.Shut); Run(g, 1f); Assert.Equal(clock, g.Clock); Assert.Equal(0, g.DoorOf(d));   // pendant qu'on regarde, rien ne bouge
            g = Night(4, 3, out d); Press(g, g.EyeOf(d), LiveGarde.Warn); Until(g, () => g.Inside == 1, 8f); Assert.Equal(LiveGarde.Ajar, g.Why); Assert.Equal(1, LiveGarde.AjarOf(g.Result.M, d));
            g = Night(4, 3, out d, 2); eye = g.EyeOf(d); Until(g, () => g.ViewFor(d).garde.eyes, 8f); Run(g, 0.5f); Press(g, eye, LiveGarde.Warn); Until(g, () => g.Inside == 1, 8f); Assert.Equal(LiveGarde.Late, g.Why);
        }

        /// Celle qui est entrée ne rôde plus ; à trois, le canapé est plein, et la nuit s'arrête. Salem, lui, n'entre jamais.
        [Fact]
        public void Garde_personne_ne_fait_rien_et_le_canape_se_remplit()
        {
            for (ulong s = 1; s < 20; s++)
            {
                var g = (LiveGarde)LiveGame.Make("garde", 4, -1, s);
                for (int i = 0; i < 3000 && !g.Over; i++) { g.Step(1f / 30f); GardeV v = g.ViewFor(0).garde; for (int d = 0; d < 4; d++) Assert.DoesNotContain(g.WhoAt(d), v.inside.Where(m => !g.Resting)); }
                Assert.True(g.Over); Assert.Equal(new[] { 0, 1, 2 }, g.ViewFor(0).garde.inside.OrderBy(m => m)); Assert.Equal(0, g.Result.Level); Assert.Equal(3, g.Result.N);
            }
        }

        [Fact]
        public void Garde_les_robots_se_trompent_parfois_a_cause_du_chat()
        {
            int nothing = 0; for (ulong s = 1; s < 40; s++) { var g = (LiveGarde)LiveGame.Make("garde", 4, -1, s); g.PlayOut(); nothing += Enumerable.Range(0, 4).Sum(p => g.ViewFor(p).garde.nil); }
            Assert.InRange(nothing, 3, 60);   // l'étourderie existe : le possédé peut s'en servir d'excuse
        }

        [Fact]
        public void Garde_le_compte_rendu_dit_qui_a_laisse_passer()
        {
            ArcanaGame g = Open("garde", true); Ready(g); Assert.True(g.LiveEnd("1,2," + (1 << 2 * 1 | 1 << 8 + 2 * 3 | 2 << 16))); NoticeV note = g.ViewFor(0).notice;
            Assert.Equal(g.Run.Party[1].Name, note.tiles.Single(t => t.tag == "Devant sa télé").big); Assert.Equal(g.Run.Party[3].Name, note.tiles.Single(t => t.tag == "Ça sonnait").big);
            g = Open("garde", true); Ready(g); Assert.True(g.LiveEnd("2,0,0")); Assert.DoesNotContain(g.ViewFor(0).notice.tiles, t => t.tag == "Devant sa télé" || t.tag == "Ça sonnait");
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

        private static LiveInput Paw(bool on) => new LiveInput(1555, 480, on);
        /// La table pose tout de suite le bon nombre de pattes, en commençant par le siège « first », jusqu'au BIP.
        private static void Say(LiveRadio g, int first = 0, int more = 0)
        {
            int stamp = g.ViewFor(0).radio.stamp;
            while (!g.Over && g.ViewFor(0).radio.stamp == stamp) { int need = g.Need + more; for (int k = 0; k < g.N; k++) g.Input((first + k) % g.N, Paw(k < need)); g.Step(1f / 30f); }
        }

        [Fact]
        public void Radio_pile_ce_nombre_de_pattes_ecrit_un_chiffre_et_on_les_compte_sans_les_reconnaitre()
        {
            var g = (LiveRadio)LiveGame.Make("radio", 4, 2, 9);
            Run(g, LiveGame.Countdown + 0.2f);
            Assert.Equal("DEUX", LiveRadio.Words[g.ViewFor(0).radio.word]); Assert.Equal(2, g.ViewFor(0).radio.need);   // le premier mot est toujours le même
            g.Input(0, Paw(true)); g.Input(2, Paw(true)); g.Step(1f / 30f);
            Assert.All(Enumerable.Range(0, 4), p => { RadioV v = g.ViewFor(p).radio; Assert.Equal(2, v.down); Assert.Equal(p == 0 || p == 2, v.mine); });
            Run(g, LiveRadio.First);
            Assert.Equal("2", g.Typed); Assert.Equal(0, g.Strikes); Assert.True(g.ViewFor(1).radio.ok); Assert.True(g.ViewFor(1).radio.rest);
        }

        [Fact]
        public void Radio_une_patte_de_trop_au_dernier_moment_sonne_l_alarme_et_la_troisieme_arrete_tout()
        {
            var g = (LiveRadio)LiveGame.Make("radio", 4, -1, 3);
            Run(g, LiveGame.Countdown + 0.2f); Say(g); Assert.Equal("2", g.Typed);
            for (int k = 1; k <= LiveRadio.MaxStrikes; k++)
            {
                while (g.Resting) g.Step(1f / 30f);
                while (g.Needle < 0.95f) { for (int p = 0; p < 4; p++) g.Input(p, Paw(p < g.Need)); g.Step(1f / 30f); }
                int need = g.Need; bool more = need < 4; g.Input(more ? 3 : 0, Paw(more)); Run(g, 0.5f);
                RadioV v = g.ViewFor(0).radio; Assert.False(v.ok); Assert.Equal(need + (more ? 1 : -1), v.was); Assert.Equal(k, v.strikes);
            }
            Assert.True(g.Over); Assert.Equal((0, 1, 3), (g.Result.Level, g.Result.N, g.Result.M));
        }

        [Theory]
        [InlineData(3)]
        [InlineData(4)]
        public void Radio_huit_mots_justes_ouvrent_la_porte_et_il_faut_toujours_que_quelqu_un_bouge(int seats)
        {
            var words = new HashSet<int>(); int twists = 0;
            for (ulong seed = 1; seed <= 40; seed++)
            {
                var g = (LiveRadio)LiveGame.Make("radio", seats, -1, seed); var needs = new List<int>();
                while (!g.Over)
                {
                    if (g.Resting) { g.Step(1f / 30f); continue; }
                    int first = g.Need, round = g.Round; if (needs.Count > 0) Assert.NotEqual(needs.Last(), first); words.Add(g.Word); Say(g, (int)seed % seats); needs.Add(g.Typed.Last() - '0');
                    if (first != needs.Last()) { twists++; Assert.True(round >= 5); }   // elle ne change d'avis que vers la fin
                }
                Assert.Equal((2, 8, 0), (g.Result.Level, g.Result.N, g.Result.M)); Assert.True(g.T < g.Length);
                Assert.Equal(2, needs[0]); Assert.All(needs, n => Assert.InRange(n, 0, seats));
            }
            Assert.True(twists > 10); Assert.Equal(seats == 4 ? 7 : 6, words.Count);   // « quatre » n'existe pas à trois
        }

        [Fact]
        public void Radio_moi_se_crie_et_ne_pose_aucune_patte()
        {
            var g = (LiveRadio)LiveGame.Make("radio", 4, -1, 5);
            Run(g, LiveGame.Countdown + 0.2f); g.Input(1, new LiveInput(1555, 480, false, LiveRadio.Shout)); g.Step(1f / 30f);
            Assert.Equal((1, LiveRadio.Me), (g.ViewFor(0).barks.Single().seat, g.ViewFor(0).barks.Single().text)); Assert.Equal(0, g.ViewFor(0).radio.down);
        }

        // ------------------------------------------------------------------ le Direct du Pape Reptilien

        private static LiveInput Click => new LiveInput(960, 900, false, LivePape.Press);

        /// Fait avancer le direct jusqu'aux prochaines écailles, sans que personne ne clique. Rend le siège qui les voit.
        private static int Slip(LivePape g) { for (int k = 0; k < 900 && g.SlipSeat < 0; k++) g.Step(1f / 30f); Assert.False(g.Over); Assert.True(g.SlipSeat >= 0); return g.SlipSeat; }

        [Fact]
        public void Pape_la_premiere_fois_tous_les_ecrans_montrent_les_ecailles_ensuite_un_seul()
        {
            var g = (LivePape)LiveGame.Make("pape", 4, -1, 5);
            Assert.Equal(3, g.Need); Assert.Equal(4, Enumerable.Range(0, 4).Select(p => g.ViewFor(p).pape.cam).Distinct().Count());
            Slip(g); Assert.All(Enumerable.Range(0, 4), p => Assert.Equal(1, g.ViewFor(p).pape.what));
            g.Input(2, Click); PapeV v = g.ViewFor(0).pape; Assert.Equal((2, 1), (v.who, v.call)); Assert.Equal(new[] { 0, 0, 1, 0 }, v.hit);   // l'appel est à son nom, et toute la table le voit
            g.Input(0, Click); Assert.Equal(0, g.Proofs); g.Input(1, Click); Assert.Equal(1, g.Proofs);                                        // toute la table sauf un : la photo part
            v = g.ViewFor(3).pape; Assert.Equal((1, LivePape.Proof, 1, 2), (v.stamp, v.kind, v.shotWhat, v.shotSeat)); Assert.Equal(new[] { 1, 1, 1, 0 }, v.with); Assert.Equal(-1, v.who);
            for (int k = 1; k < LivePape.NeedWin; k++)
            {
                int s = Slip(g); Assert.Equal(new[] { s }, Enumerable.Range(0, 4).Where(p => g.ViewFor(p).pape.what == 1));
                g.Input(s, Click); g.Input((s + 1) % 4, Click); g.Input((s + 2) % 4, Click); Assert.Equal(k + 1, g.Proofs); Assert.Equal(s, g.ShotSeat);
            }
            Assert.True(g.Over); Assert.Equal((2, 6, 0), (g.Result.Level, g.Result.N, g.Result.M)); Assert.Equal(6, g.ViewFor(0).pape.reel.Length);
        }

        [Fact]
        public void Pape_croire_un_menteur_fait_scandale_et_le_troisieme_coupe_l_antenne()
        {
            var g = (LivePape)LiveGame.Make("pape", 4, -1, 5); Run(g, LiveGame.Countdown + 0.1f);
            for (int k = 1; k <= LivePape.MaxScandals; k++)
            {
                Assert.False(g.Over); g.Input(1, Click); g.Input(2, Click); Assert.Equal(k - 1, g.Scandals); g.Input(3, Click); Assert.Equal(k, g.Scandals);
                PapeV v = g.ViewFor(0).pape; Assert.Equal((LivePape.Scandal, 1), (v.kind, v.shotSeat)); Assert.NotEqual(1, v.shotWhat);   // tout le monde voit que c'était lui, et ce qu'il y avait vraiment
                g.Input(0, Click); Assert.Equal(-1, g.Who);                                                                               // un clic en retard n'ouvre pas un nouvel appel
                Run(g, LivePape.Calm + 0.1f); if (g.SlipSeat < 0) continue;
                while (g.SlipSeat >= 0) g.Step(1f / 30f); Run(g, LivePape.Calm + 0.1f);                                                    // des écailles : on les laisse passer
            }
            Assert.True(g.Over); Assert.True(g.T < g.Length); Assert.Equal((0, 0, 3), (g.Result.Level, g.Result.N, g.Result.M));
        }

        [Fact]
        public void Pape_un_appel_que_personne_ne_suit_ne_coute_rien_et_dit_quand_meme_la_verite()
        {
            var g = (LivePape)LiveGame.Make("pape", 4, -1, 5); Run(g, LiveGame.Countdown + 0.1f);
            g.Input(1, Click); Run(g, LivePape.Follow + 0.1f); Assert.Equal((LivePape.Nothing, 1, 0), (g.Kind, g.ShotSeat, g.Scandals));
            Slip(g); Run(g, LivePape.FirstLook + LivePape.Late + 0.1f); Assert.Equal((LivePape.Missed, -1), (g.Kind, g.ShotSeat));                // elles étaient partout, et personne n'a cliqué
            int s = Slip(g); g.Input(s, Click); Run(g, LivePape.Follow + 0.1f); Assert.Equal((LivePape.Unheard, s, 1), (g.Kind, g.ShotSeat, g.ShotWhat));   // il disait vrai
            s = Slip(g); Run(g, LivePape.Look + LivePape.Late + 0.1f); Assert.Equal((LivePape.Missed, s, 1), (g.Kind, g.ShotSeat, g.ShotWhat));             // il les avait à l'écran, et n'a rien dit
            Assert.Equal((0, 0), (g.Proofs, g.Scandals));
        }

        [Fact]
        public void Pape_qui_voit_vraiment_les_ecailles_reprend_l_appel_d_un_autre()
        {
            var g = (LivePape)LiveGame.Make("pape", 4, -1, 5); Slip(g); Run(g, LivePape.FirstLook + LivePape.Late + 0.1f);
            int s = Slip(g), other = (s + 1) % 4; g.Input(other, Click); Assert.Equal(other, g.Who);
            g.Input(s, Click); Assert.Equal(s, g.Who); g.Input((s + 2) % 4, Click); Assert.Equal((1, s), (g.Proofs, g.ShotSeat));
        }

        [Fact]
        public void Pape_paie_tout_le_monde_pareil()
        {
            ArcanaGame g = Open("pape", true); Ready(g); g.LiveEnd("1,4,1");
            Assert.Equal(new[] { 130, 130, 130, 130 }, g.Run.Party.Select(l => l.Gold)); Assert.DoesNotContain(g.ViewFor(0).notice.tiles, t => t.kind == "heros");
        }

        // ------------------------------------------------------------------ la Chambre Rouge

        private static LiveInput Touch(int thing) => new LiveInput(960, 760, false, thing);

        /// Fait avancer la pièce jusqu'à ce qu'on puisse toucher : un mot est là, et la lumière aussi.
        private static int Word(LiveChambre g) { for (int k = 0; k < 600 && !g.Over && !g.Asks; k++) g.Step(1f / 30f); Assert.False(g.Over); return g.Word; }

        /// Tout le monde touche le bon objet, sauf ces sièges-là ; puis le mot est jugé.
        private static ChambreV Say(LiveChambre g, params int[] wrong)
        {
            int word = Word(g), seen = g.ViewFor(0).chambre.stamp; for (int s = 0; s < g.N; s++) g.Input(s, Touch(wrong.Contains(s) ? (word + 1 + s) % LiveChambre.Things : word));
            for (int k = 0; k < 60 && g.ViewFor(0).chambre.stamp == seen; k++) g.Step(1f / 30f); Assert.Equal(seen + 1, g.ViewFor(0).chambre.stamp); return g.ViewFor(0).chambre;
        }

        [Fact]
        public void Chambre_toute_la_table_lit_le_meme_mot_et_le_touche()
        {
            var g = (LiveChambre)LiveGame.Make("chambre", 4, 2, 5);
            Run(g, LiveGame.Countdown - 0.1f); Assert.Equal((0, -1), (g.ViewFor(0).chambre.phase, g.ViewFor(0).chambre.word));   // rien pendant le décompte
            int word = Word(g); Assert.All(Enumerable.Range(0, 4), p => { ChambreV v = g.ViewFor(p).chambre; Assert.Equal((word, 0, 1, LiveChambre.Letters), (v.word, v.no, v.phase, v.way)); Assert.Equal(8, v.slots.Distinct().Count()); Assert.Contains(word, v.slots); });
            ChambreV r = Say(g); Assert.Equal((1, 0, true), (r.done, r.doubles.Count, r.good)); Assert.Empty(r.wrong); Assert.Equal(2, r.phase);
            Assert.NotEqual(word, Word(g)); Assert.All(g.ViewFor(0).chambre.pick, k => Assert.Equal(-1, k));   // au mot suivant, plus personne ne touche rien
        }

        [Fact]
        public void Chambre_un_seul_peut_se_tromper_a_deux_un_double_s_assoit()
        {
            var g = (LiveChambre)LiveGame.Make("chambre", 4, -1, 5);
            ChambreV v = Say(g, 3); Assert.Equal((1, 0, true), (v.done, v.doubles.Count, v.good)); Assert.Equal(new[] { 3 }, v.wrong);   // juste quand même, et tout le monde voit qui
            v = Say(g, 1, 2); Assert.Equal((1, 1, false), (v.done, v.doubles.Count, v.good)); Assert.Equal(new[] { 1, 2 }, v.wrong); Assert.Contains(v.doubles[0], v.wrong);
            int first = v.doubles[0]; v = Say(g, 1, 2); Assert.Equal(3 - first, v.doubles[1]);   // à égalité de fautes, l'autre s'assoit
            var two = (LiveChambre)LiveGame.Make("chambre", 2, -1, 5); Assert.False(Say(two, 1).good);   // à deux, personne ne peut se tromper
        }

        [Fact]
        public void Chambre_on_change_d_avis_tant_que_le_mot_n_est_pas_juge()
        {
            var g = (LiveChambre)LiveGame.Make("chambre", 4, -1, 5); int word = Word(g); for (int s = 0; s < 4; s++) g.Input(s, Touch((word + 1) % 8)); g.Step(0.2f);
            Assert.Equal((word + 1) % 8, g.Pick(0)); for (int s = 0; s < 4; s++) g.Input(s, Touch(word)); Run(g, LiveChambre.Settled + 0.1f); Assert.Equal((1, 0), (g.Done, g.Doubles));
        }

        [Fact]
        public void Chambre_ne_rien_toucher_c_est_se_tromper_et_le_quatrieme_double_arrete_tout()
        {
            var g = (LiveChambre)LiveGame.Make("chambre", 4, -1, 5); Run(g, 90f);
            Assert.True(g.Over); Assert.True(g.T < g.Length); Assert.Equal(LiveChambre.Chairs, g.Doubles); Assert.Equal(4, g.ViewFor(0).chambre.doubles.Distinct().Count()); Assert.Equal(0, g.Result.Level);
        }

        [Fact]
        public void Chambre_la_lumiere_vacille_et_chaque_chose_a_change_de_place()
        {
            var g = (LiveChambre)LiveGame.Make("chambre", 4, -1, 5); int[] before = g.Slots.ToArray(); float since = 0f; int no = -1;
            for (int k = 0; k < 2400 && !g.Dark; k++)
            {
                g.Step(1f / 30f); if (g.No != no) { no = g.No; since = g.T; } if (!g.Dark && g.Asks && g.T > since + 2f) for (int s = 0; s < 4; s++) g.Input(s, Touch(g.Word)); else if (g.Asks) g.Input(0, Touch(g.Word));
            }
            Assert.True(g.Dark); Assert.InRange(g.No, 3, 4); Assert.Equal(g.No, g.Done);   // jamais aux trois premiers mots
            Assert.All(Enumerable.Range(0, 8), i => Assert.NotEqual(before[i], g.Slots[i])); Assert.All(Enumerable.Range(0, 4), s => Assert.Equal(-1, g.Pick(s)));
            g.Input(0, Touch(g.Word)); Assert.Equal(-1, g.Pick(0));   // dans le noir, on ne touche à rien
            Word(g); ChambreV v = g.ViewFor(0).chambre; Assert.True(v.left > 3f, "il reste " + v.left); g.Input(0, Touch(g.Word)); Assert.Equal(g.Word, g.Pick(0));
        }

        [Fact]
        public void Chambre_les_pattes_vont_a_l_envers_sauf_celle_du_possede()
        {
            var g = (LiveChambre)LiveGame.Make("chambre", 4, 2, 5); for (int s = 0; s < 4; s++) g.Input(s, new LiveInput(300f, 500f));   // déjà pendant le décompte : on essaie sa patte
            Assert.All(Enumerable.Range(0, 4), p => { ChambreV v = g.ViewFor(p).chambre; Assert.Equal(new[] { 1620f, 1620f, 300f, 1620f }, v.px); Assert.Equal(500f, v.py[p]); Assert.Equal(p == 2, v.straight); });
        }

        [Fact]
        public void Chambre_a_la_fin_on_sait_qui_s_est_trompe_le_plus()
        {
            TileV Worst(string end) { ArcanaGame g = Open("chambre", true); Ready(g); g.LiveEnd(end); return g.ViewFor(0).notice.tiles.SingleOrDefault(t => t.kind == "heros"); }
            TileV one = Worst("0,2," + (1 | 3 << 3 | 4 << 12)); Assert.Equal(1, one.player); Assert.Contains("3 erreurs", one.text); Assert.Null(Worst("0,2," + (3 | 3 << 3 | 4 << 12)));   // à égalité, on ne désigne personne
            ArcanaGame w = Open("chambre", true); Ready(w); w.LiveEnd("2,7," + (1 | 3 << 6)); Assert.Contains(w.Run.Party[2].Name + " : 3 erreurs", w.ViewFor(0).notice.tiles[0].text);
        }

        [Fact]
        public void Chambre_chacun_repart_avec_le_double_de_sa_meilleure_carte()
        {
            ArcanaGame g = Open("chambre", true); Ready(g);
            ArcanaCatalog cat = ArcanaContent.Build();
            foreach (HeroLoadout l in g.Run.Party) l.Deck.Add(new CardInst { Def = cat.Cards.Values.First(c => c.Rarity == Rarity.Legendaire && c.ClassId == l.ClassId), Up = true });
            string[] best = g.Run.Party.Select(l => l.Deck.Last().Def.Id).ToArray(); int[] had = g.Run.Party.Select(l => l.Deck.Count).ToArray();
            g.LiveEnd("2,7,4096");
            for (int i = 0; i < 4; i++) { HeroLoadout l = g.Run.Party[i]; Assert.Equal(had[i] + 1, l.Deck.Count); Assert.Equal((best[i], true), (l.Deck.Last().Def.Id, l.Deck.Last().Up)); }
        }

        // ------------------------------------------------------------------ Aux Frontières du Champ

        private static LiveInput Show(int cow) => new LiveInput(960, 700, false, cow);

        /// Fait avancer la nuit jusqu'à ce qu'un troupeau soit en place, et qu'on puisse montrer une vache.
        private static void Herd(LiveChamp g) { for (int k = 0; k < 600 && !g.Asks && !g.Over; k++) g.Step(1f / 30f); Assert.True(g.Asks, "aucun troupeau en place"); }

        [Fact]
        public void Champ_seul_le_possede_sait_laquelle_est_fausse()
        {
            var g = (LiveChamp)LiveGame.Make("champ", 4, 2, 5);
            for (int herd = 0; herd < 3; herd++)
            {
                Herd(g); for (int p = 0; p < 4; p++) { ChampV v = g.ViewFor(p).champ; Assert.Equal((p == 2 ? g.Fake : -1, -1, -1), (v.known, v.fake, v.shot)); Assert.Equal((6, 3), (v.need, v.crew)); }
                for (int p = 0; p < 3; p++) g.Input(p, Show(g.Fake)); Run(g, 0.6f); Assert.Equal(herd + 1, g.Done);
            }
            Assert.All(Enumerable.Range(0, 4), p => { ChampV v = g.ViewFor(p).champ; Assert.Equal((2, true, v.shot), (v.phase, v.good, v.fake)); });   // la photo prise, tout le monde le sait
        }

        [Fact]
        public void Champ_tous_sauf_un_montrent_la_meme_vache_et_la_photo_part()
        {
            var g = (LiveChamp)LiveGame.Make("champ", 4, -1, 5); Herd(g); int real = (g.Fake + 1) % g.Count;
            g.Input(0, Show(g.Fake)); g.Input(1, Show(g.Fake)); g.Input(2, Show(real)); Run(g, 1f); Assert.True(g.Asks); Assert.Equal((0, 0), (g.Done, g.Bad)); Assert.Equal(new[] { 0, 1, 2 }, g.ViewFor(3).champ.order);   // deux ne suffisent pas, et tout le monde voit qui montre quoi
            g.Input(2, Show(g.Fake)); g.Step(1f / 30f); Assert.True(g.Asks); Run(g, 0.5f); Assert.False(g.Asks); Assert.Equal((1, 0), (g.Done, g.Bad));   // on change d'avis tant qu'on veut
            g.Input(3, Show(real)); Assert.Equal(-1, g.Pick(3)); int no = g.No; Herd(g); Assert.Equal(no + 1, g.No); Assert.All(g.ViewFor(0).champ.pick, k => Assert.Equal(-1, k));   // au troupeau suivant, plus personne ne montre rien
            var two = (LiveChamp)LiveGame.Make("champ", 2, -1, 5); Herd(two); two.Input(0, Show(two.Fake)); Run(two, 1f); Assert.True(two.Asks); two.Input(1, Show(two.Fake)); Run(two, 0.6f); Assert.Equal(1, two.Done);   // à deux, il faut les deux
        }

        [Fact]
        public void Champ_une_vraie_vache_en_photo_et_la_fausse_se_leve()
        {
            var g = (LiveChamp)LiveGame.Make("champ", 4, 1, 5); Herd(g); int real = (g.Fake + 1) % g.Count; foreach (int p in new[] { 1, 0, 3 }) g.Input(p, Show(real));
            Run(g, 0.6f); ChampV v = g.ViewFor(0).champ; Assert.Equal((2, false, real, g.Fake), (v.phase, v.good, v.shot, v.fake)); Assert.Equal((0, 1), (g.Done, g.Bad)); Assert.Equal(1, v.order[0]);   // tout le monde voit qui l'a montrée en premier
            Run(g, 1f); v = g.ViewFor(0).champ; Assert.Equal(Enumerable.Range(0, g.Count).Select(k => k == g.Fake ? LiveChamp.Stands : LiveChamp.Grazes), v.cows.Select(c => c.act));
            int m = g.Result.M; Assert.Equal((1, 1, 0, 1, 1), (m & 7, m >> 3 & 7, m >> 6 & 7, m >> 9 & 7, m >> 12));
        }

        [Fact]
        public void Champ_une_vraie_vache_ne_se_tient_jamais_debout()
        {
            var seen = new HashSet<int>(); var real = new HashSet<int>(); int most = 0;
            for (ulong seed = 1; seed <= 12; seed++)
            {
                var g = (LiveChamp)LiveGame.Make("champ", 4, -1, seed); float since = 0f; int no = -1;
                for (int k = 0; k < 1900 && !g.Over; k++)
                {
                    g.Step(1f / 30f); ChampV v = g.ViewFor(0).champ; most = System.Math.Max(most, v.cows.Count); if (!g.Asks) continue;
                    if (g.No != no) { no = g.No; since = 0f; Assert.Equal(System.Math.Min(LiveChamp.Herd, 4 + (g.Done + 1) / 2), v.cows.Count); Assert.Equal(v.cows.Count, Enumerable.Range(0, g.Count).Select(g.SlotOf).Distinct().Count()); }
                    Assert.All(v.cows, c => { Assert.InRange(c.x, 100f, 1820f); Assert.InRange(c.y, 700f, 960f); }); Assert.Equal(System.Math.Sign(v.cows[g.Fake].x - 1150f), System.Math.Sign(v.lean));   // les épouvantails se penchent vers elle
                    for (int c = 0; c < v.cows.Count; c++) if (c == g.Fake) { Assert.InRange(v.cows[c].act, LiveChamp.Grazes, LiveChamp.Tea); if (v.cows[c].act > 0) seen.Add(v.cows[c].act); } else { Assert.True(v.cows[c].act == LiveChamp.Grazes || v.cows[c].act >= LiveChamp.Lies); real.Add(v.cows[c].act); if (g.Done == 0) Assert.Equal(LiveChamp.Grazes, v.cows[c].act); }
                    if ((since += 1f / 30f) > 4f) for (int s = 0; s < 3; s++) g.Input(s, Show(g.Fake));
                }
            }
            Assert.Equal(new[] { 1, 2, 3, 4 }, seen.OrderBy(k => k)); Assert.Equal(new[] { 0, 5, 6 }, real.OrderBy(k => k)); Assert.Equal(LiveChamp.Herd, most);
        }

        [Theory]
        [InlineData(2, 6)]
        [InlineData(3, 5)]
        [InlineData(4, 6)]
        public void Champ_la_ficelle_pleine_et_c_est_gagne(int seats, int need)
        {
            var g = (LiveChamp)LiveGame.Make("champ", seats, -1, 5); Run(g, 80f, p => g.Asks && g.Slips ? Show(g.Fake) : new LiveInput()); Assert.Equal((2, need), (g.Result.Level, g.Done)); Assert.True(g.T < g.Length);
            g = (LiveChamp)LiveGame.Make("champ", seats, -1, 5); Run(g, 80f, p => g.Asks && g.Done < need - 2 ? Show(g.Fake) : new LiveInput()); Assert.Equal((1, need - 2), (g.Result.Level, g.Done));   // presque : des photos floues
            g = (LiveChamp)LiveGame.Make("champ", seats, -1, 5); Run(g, 80f); Assert.Equal((0, 0), (g.Result.Level, g.Done));
        }

        [Fact]
        public void Champ_a_la_fin_on_sait_qui_aime_trop_les_vaches()
        {
            TileV Fan(string end) { ArcanaGame g = Open("champ", true); Ready(g); g.LiveEnd(end); return g.ViewFor(0).notice.tiles.SingleOrDefault(t => t.kind == "heros"); }
            TileV one = Fan("0,2," + (1 | 3 << 3 | 4 << 12)); Assert.Equal((1, "3 vraies vaches montrées."), (one.player, one.text)); Assert.Equal("Une vraie vache montrée.", Fan("2,6," + (1 << 6 | 1 << 12)).text);
            Assert.Null(Fan("0,2," + (3 | 3 << 3 | 4 << 12))); Assert.Null(Fan("2,6,0"));   // à égalité, on ne désigne personne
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
                g.LiveHeld = true; int before = g.ViewFor(0).publicPistes.Count; g.ForceLive("champ"); Ready(g); Assert.True(g.LiveEnd("2,6,0"));
                FlowView v = g.ViewFor(0); TileV t = v.notice.tiles.Last(); if (v.publicPistes.Count == before) { Assert.NotEqual("piste", t.kind); continue; }
                read++; FicheV clue = v.publicPistes.Last();
                Assert.Equal(("piste", "Combat n° " + clue.answer), (t.kind, t.big)); Assert.StartsWith("Le possédé ", t.text); Assert.True(t.text.Length <= 100, t.text);
                Assert.Equal(clue.text, t.big + " : l" + t.text.Substring(1));   // le même fait que celui des fiches, le combat en titre
            }
            Assert.True(read > 0);
        }

        // ------------------------------------------------------------------ La Porte des Étables

        private static LiveInput Pick(int slot) => new LiveInput(960, 200, false, slot);

        /// Attend que la tablette soit dans des mains, et dit lesquelles.
        private static int Handed(LiveEtables g) { for (int k = 0; k < 240 && g.Teller < 0 && !g.Over; k++) g.Step(1f / 30f); return g.Teller; }

        /// Joue un tour entier : ceux qui n'ont pas la tablette cliquent une fois la case que « where » donne (-1 : personne ne clique).
        private static void Turn(LiveEtables g, System.Func<LiveEtables, int> where)
        {
            int teller = Handed(g), slot = where(g), before = g.ViewFor(0).etables.stamp;
            for (int p = 0; p < g.N; p++) if (p != teller && slot >= 0) g.Input(p, Pick(slot));
            for (int k = 0; k < 600 && g.ViewFor(0).etables.stamp == before && !g.Over; k++) { g.Step(1f / 30f); for (int p = 0; p < g.N; p++) g.Input(p, new LiveInput()); }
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
                    g.Step(1f / 30f); int teller = g.Teller; EtablesV a = g.ViewFor(0).etables; bool shown = teller < 0 && a.stamp > 0 && a.stampKind != 1;   // après une erreur, toute la table voit la tablette
                    for (int p = 0; p < seats; p++)
                    {
                        EtablesV v = g.ViewFor(p).etables; Assert.Equal(teller, v.teller); Assert.Equal(12, v.ring.Distinct().Count());
                        Assert.Equal(shown ? a.stampTrue : teller >= 0 && (p == teller || p == bad) ? g.Sign : -1, v.sign);
                    }
                    if (teller >= 0 && teller != last) { last = teller; held.Add(teller); turns++; Assert.Contains(g.Sign, g.ViewFor(0).etables.ring); Assert.All(a.hands, h => Assert.Equal(-1, h)); }
                }
                Assert.Equal(seats, held.Count); Assert.True(turns >= 4);
                List<int> ring = g.ViewFor(0).etables.ring;   // quatre familles de trois signes, et deux voisins ne se ressemblent jamais
                Assert.All(ring.GroupBy(LiveEtables.Family), f => Assert.Equal(3, f.Count())); Assert.All(Enumerable.Range(0, 12), i => Assert.NotEqual(LiveEtables.Family(ring[i]), LiveEtables.Family(ring[(i + 1) % 12])));
            }
        }

        [Fact]
        public void Etables_un_clic_suffit_l_anneau_tourne_tout_seul_et_cinq_bons_signes_ouvrent_la_porte()
        {
            var g = (LiveEtables)LiveGame.Make("etables", 4, -1, 3);
            Turn(g, x => x.SignSlot); EtablesV v = g.ViewFor(1).etables; Assert.Equal((1, 1, 5), (g.Good, v.stampKind, v.need)); Assert.Equal(v.stampTrue, v.address.Single()); Assert.Equal(v.ring.IndexOf(v.address[0]), g.Top);
            // un signe engagé ne se clique plus, et celui qui a la tablette ne clique pas
            int used = v.ring.IndexOf(v.address[0]), teller = Handed(g); g.Input(teller, Pick((used + 1) % 12)); g.Input((teller + 1) % 4, Pick(used)); g.Step(1f / 30f); Assert.All(g.ViewFor(0).etables.hands, h => Assert.Equal(-1, h));
            for (int k = 0; k < 4; k++) Turn(g, x => x.SignSlot);
            Assert.True(g.Over); Assert.Equal((2, 5, 0), (g.Result.Level, g.Good, g.Misses)); Assert.Equal(0, g.Result.M); Assert.True(g.T < g.Length);
        }

        [Fact]
        public void Etables_l_anneau_va_au_plus_clique_et_a_egalite_il_attend()
        {
            var g = (LiveEtables)LiveGame.Make("etables", 4, -1, 3); int teller = Handed(g); int[] others = Enumerable.Range(0, 4).Where(p => p != teller).ToArray(); int good = g.SignSlot, bad = (good + 5) % 12, stamp = g.ViewFor(0).etables.stamp;
            g.Input(others[0], Pick(bad)); g.Input(others[1], Pick(good)); Run(g, 5f); Assert.Equal((-1, stamp), (g.Want, g.ViewFor(0).etables.stamp)); Assert.Equal(new[] { -1, bad, good }.OrderBy(x => x), g.ViewFor(0).etables.hands.Distinct().OrderBy(x => x));   // un partout : rien ne bouge
            g.Input(others[2], Pick(good)); g.Step(1f / 30f); Assert.Equal(good, g.ViewFor(0).etables.want); Run(g, 3.5f); Assert.Equal((1, stamp + 1), (g.Good, g.ViewFor(0).etables.stamp)); Assert.Equal((1, 0), (g.OffOf(others[0]), g.OffOf(others[1])));
            // on change d'avis d'un clic ; et plus on est d'accord, plus la mâchoire est rapide
            float Time(int votes) { var q = (LiveEtables)LiveGame.Make("etables", 4, -1, 3); int t = Handed(q); foreach (int p in Enumerable.Range(0, 4).Where(p => p != t).Take(votes)) { q.Input(p, Pick((q.SignSlot + 3) % 12)); q.Step(1f / 1000f); q.Input(p, Pick(q.SignSlot)); } float at = q.T; while (q.Good == 0) { q.Step(1f / 30f); for (int p = 0; p < 4; p++) q.Input(p, new LiveInput()); } return q.T - at; }
            float one = Time(1), two = Time(2), three = Time(3); Assert.True(one > two + 1f && two > three + 0.3f && three > LiveEtables.JawAll && one < 6f, one + " " + two + " " + three);
        }

        [Fact]
        public void Etables_un_signe_faux_montre_la_tablette_a_cote_du_dessin_et_personne_ne_clique_c_est_trop_tard()
        {
            var g = (LiveEtables)LiveGame.Make("etables", 4, -1, 3); int sign = -1, first = Handed(g);
            for (int k = 0; k < 12; k++) { g.Input(first, new LiveInput(860 + 15 * k, 532, true)); g.Step(1f / 30f); }
            Turn(g, x => { sign = x.Sign; return (x.SignSlot + 1) % 12; }); EtablesV v = g.ViewFor(2).etables;
            Assert.Equal((0, 0, sign), (g.Good, v.stampKind, v.stampTrue)); Assert.NotEqual(sign, v.stampSign); Assert.Empty(v.address); Assert.Equal((1, 1), (g.Misses, g.BadOf(first)));
            for (int p = 0; p < 4; p++) { v = g.ViewFor(p).etables; Assert.Equal(sign, v.sign); Assert.NotEmpty(v.ink); Assert.Equal(p == first ? 0 : 1, g.OffOf(p)); }
            int second = Handed(g); Assert.Empty(g.ViewFor(0).etables.ink); Turn(g, x => { sign = x.Sign; return -1; }); v = g.ViewFor(2).etables;
            Assert.Equal((2, sign, 2, 1), (v.stampKind, v.stampTrue, g.Misses, g.BadOf(second)));
            Run(g, 80f, p => new LiveInput()); Assert.Equal(0, g.Result.Level); Assert.All(Enumerable.Range(0, 4), p => Assert.Equal(System.Math.Min(3, g.BadOf(p)), g.Result.M >> (2 * p) & 3)); Assert.All(Enumerable.Range(0, 4), p => Assert.Equal(g.OffOf(p), g.Result.M >> (8 + 3 * p) & 7));
        }

        [Fact]
        public void Etables_le_dessin_se_voit_partout_puis_l_eau_l_oublie()
        {
            var g = (LiveEtables)LiveGame.Make("etables", 4, -1, 3); int teller = Handed(g);
            for (int k = 0; k < 12; k++) { g.Input(teller, new LiveInput(860 + 15 * k, 532, true)); g.Input((teller + 1) % 4, new LiveInput(960, 532 + 9 * k, true)); g.Step(1f / 30f); }
            for (int p = 0; p < 4; p++) { List<int> ink = g.ViewFor(p).etables.ink; Assert.Equal(12 * 3, ink.Count); Assert.True(ink[0] < 0); Assert.All(Enumerable.Range(1, 11), i => Assert.True(ink[3 * i] > 0)); }   // un seul trait, celui de la tablette
            Run(g, LiveEtables.InkLife + 0.2f, p => new LiveInput()); Assert.Empty(g.ViewFor(0).etables.ink);
            // jamais plus de cent cinquante points : le plus vieux s'en va, et le trait commence toujours par un début
            for (int k = 0; k < 190; k++) { g.Input(teller, new LiveInput(960 + (k % 2 == 0 ? 90 : -90), 532 + (k % 3) * 40, true)); g.Step(1f / 60f); } List<int> much = g.ViewFor(0).etables.ink; Assert.Equal(150 * 3, much.Count); Assert.True(much[0] < 0);
        }

        [Fact]
        public void Etables_la_porte_reste_fermee_et_l_on_sait_qui_dessinait()
        {
            ArcanaGame g = Open("etables", true); Ready(g); Assert.True(g.LiveEnd("0,2," + (1 | 3 << 2 | 1 << 4 | 2 << 8 | 5 << (8 + 9)))); NoticeV note = g.ViewFor(0).notice; Assert.Equal(4, note.tiles.Count);
            Assert.Equal((g.Run.Party[1].Name, "3 signes ratés avec sa tablette."), (note.tiles[2].big, note.tiles[2].text)); Assert.Equal((g.Run.Party[3].Name, "5 fois sur le mauvais signe."), (note.tiles[3].big, note.tiles[3].text));
            g = Open("etables", true); Ready(g); Assert.True(g.LiveEnd("1,3," + (1 << 2 | 1 << 11))); note = g.ViewFor(0).notice; Assert.Equal(3, note.tiles.Count); Assert.Equal("Un signe raté avec sa tablette.", note.tiles[2].text);   // un seul clic à côté : on n'en parle pas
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
                    all++; if (g.Read(drawn, out _, out _)[0] == slot) good++;
                }
            }
            Assert.True(good >= all * 0.93, good + " sur " + all);
        }

        // ------------------------------------------------------------------ Le Machin (refait le 26 décembre : une phrase chacun, retournées ensemble, puis un sang)

        /// Attend que le bloc en soit à cette étape.
        private static void Until(LiveMachin g, int phase) { for (int k = 0; k < 1500 && (g.Round < 0 || g.Phase != phase) && !g.Over; k++) g.Step(1f / 30f); Assert.Equal(phase, g.Phase); }
        private static void Say(LiveGame g, int seat, int act) { g.Input(seat, new LiveInput(960, 500, false, act)); g.Step(1f / 30f); }
        /// La première ligne de la fiche qui est vraie (ou fausse) pour ce que voit ce siège.
        private static int Line(LiveMachin g, int seat, bool right = true) => Enumerable.Range(0, LiveMachin.Lines).First(i => LiveMachin.True(g.Form[i], g.Sees(seat)) == right);

        [Fact]
        public void Machin_chaque_paire_a_deux_phrases_a_elle_deux_a_l_autre_et_deux_pour_les_deux()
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
        public void Machin_tous_voient_le_meme_objet_sauf_un_et_seul_le_possede_le_sait_avant_la_fin(int seats)
        {
            for (ulong seed = 1; seed <= 12; seed++)
            {
                int bad = (int)seed % seats; var g = (LiveMachin)LiveGame.Make("machin", seats, bad, seed); var shown = new HashSet<int>(); int rounds = 0;
                for (int k = 0; k < 4500 && !g.Over; k++)
                {
                    g.Step(1f / 30f); if (g.Round < 0) continue;
                    if (shown.Add(g.Round * 100 + g.Thing / 2)) rounds++;
                    int[] form = g.Form; int Fit(int thing) => form.Count(q => LiveMachin.True(q, thing)); Assert.Equal((3, 3, 2), (Fit(g.Thing), Fit(g.Thing ^ 1), form.Count(LiveMachin.Both)));   // une phrase pour l'un, une pour l'autre, deux pour les deux
                    for (int p = 0; p < seats; p++)
                    {
                        MachinV v = g.ViewFor(p).machin; Assert.Equal(p == g.Copy ? g.Thing ^ 1 : g.Thing, v.mine);
                        Assert.Equal(p == bad || g.Phase == 3 ? (g.Copy, v.mine ^ 1) : (-1, -1), (v.copy, v.other)); Assert.Equal(form, v.facts);
                    }
                }
                Assert.True(g.Over); Assert.Equal(g.Rounds, rounds); Assert.Equal(g.Rounds, shown.Select(x => x % 100).Distinct().Count());   // jamais deux fois la même paire
                Assert.Equal((0, 0, 0), (g.Result.Level, g.Result.N, g.Result.M));   // personne n'a rien fait : rien à reprocher à personne
            }
        }

        [Fact]
        public void Machin_chacun_choisit_une_phrase_cachee_et_toutes_se_retournent_ensemble()
        {
            var g = (LiveMachin)LiveGame.Make("machin", 4, -1, 5); Until(g, 0); float at = g.T; Say(g, 2, 3); Say(g, 2, 1); Say(g, 1, 0);   // on peut changer d'avis
            Assert.Equal(new[] { -1, -2, 1, -1 }, g.ViewFor(2).machin.said); Assert.Equal(new[] { -1, 0, -2, -1 }, g.ViewFor(1).machin.said); Assert.Equal(new[] { -1, -2, -2, -1 }, g.ViewFor(0).machin.said);
            Say(g, 0, 2); Say(g, 3, LiveMachin.Blame + 1); Assert.Equal(-1, g.ViewFor(3).machin.votes[3]);   // pas encore le moment de montrer un sang
            Say(g, 3, 2); Assert.Equal(0, g.Phase); Until(g, 1); Assert.True(g.T - at < 1.5f); for (int p = 0; p < 4; p++) Assert.Equal(new[] { 2, 0, 1, 2 }, g.ViewFor(p).machin.said);
            Say(g, 0, 3); Assert.Equal(2, g.ViewFor(1).machin.said[0]);   // retournée, une phrase ne change plus
        }

        [Fact]
        public void Machin_sans_reponse_le_temps_passe_et_les_phrases_se_retournent_quand_meme()
        {
            var g = (LiveMachin)LiveGame.Make("machin", 4, -1, 6); Until(g, 0); float at = g.T; Say(g, 1, 0); Until(g, 1); Assert.InRange(g.T - at, LiveMachin.Say1 - 0.1f, LiveMachin.Say1 + 0.1f); Assert.Equal(new[] { -1, 0, -1, -1 }, g.ViewFor(0).machin.said);
            Until(g, 2); Assert.Equal(-1, g.Target); Until(g, 3); Assert.Equal((false, g.Copy, "0"), (g.ViewFor(0).machin.hit, g.ViewFor(0).machin.copy, g.ViewFor(0).machin.marks));   // personne n'a montré personne : raté, mais on voit qui c'était
        }

        [Fact]
        public void Machin_l_aiguille_part_des_que_tous_montrent_un_sang_et_deux_bons_suffisent()
        {
            var g = (LiveMachin)LiveGame.Make("machin", 4, -1, 5);
            for (int round = 0; round < 2; round++)
            {
                Until(g, 0); for (int p = 0; p < 4; p++) Say(g, p, Line(g, p)); Until(g, 1); int copy = g.Copy; float at = g.T; for (int p = 0; p < 4; p++) Say(g, p, LiveMachin.Blame + copy);
                Assert.Equal(copy, g.ViewFor(1).machin.votes[copy]);   // on peut montrer son propre sang
                Until(g, 2); Assert.InRange(g.T - at, LiveMachin.Calm, LiveMachin.Calm + 0.4f); MachinV v = g.ViewFor((copy + 1) % 4).machin; Assert.Equal((copy, false, -1), (v.target, v.hit, v.copy));
                Until(g, 3); for (int p = 0; p < 4; p++) { v = g.ViewFor(p).machin; Assert.Equal((copy, true, copy, v.mine ^ 1), (v.target, v.hit, v.copy, v.other)); }
                Assert.Equal(new string('1', round + 1), v.marks);
            }
            Run(g, 5f, p => new LiveInput()); Assert.True(g.Over); Assert.Equal((2, 2, 0), (g.Result.Level, g.Result.N, g.Result.M)); Assert.True(g.T < g.Length * 0.5f);
        }

        [Fact]
        public void Machin_rate_on_voit_quand_meme_qui_c_etait_et_le_jeu_retient_les_fautes()
        {
            var g = (LiveMachin)LiveGame.Make("machin", 4, 3, 5); Until(g, 0); int copy = g.Copy, wrong = (copy + 1) % 4; for (int p = 0; p < 4; p++) Say(g, p, Line(g, p, p != wrong)); Until(g, 1); for (int p = 0; p < 4; p++) Say(g, p, LiveMachin.Blame + (p == copy ? copy : wrong));
            Until(g, 3); for (int p = 0; p < 4; p++) { MachinV v = g.ViewFor(p).machin; Assert.Equal((wrong, false, copy, v.mine ^ 1, "0"), (v.target, v.hit, v.copy, v.other, v.marks)); }
            for (int p = 0; p < 4; p++) { Assert.Equal(p == copy ? 0 : 1, g.WrongOf(p)); Assert.Equal(p == wrong ? 1 : 0, g.FalseOf(p)); Assert.Equal((g.WrongOf(p), g.FalseOf(p)), (g.Result.M >> (2 * p) & 3, g.Result.M >> (8 + 2 * p) & 3)); }
        }

        [Fact]
        public void Machin_a_trois_un_bloc_de_plus_et_une_egalite_attire_l_aiguille_vers_le_bon_sang()
        {
            for (ulong seed = 1; seed <= 12; seed++)
            {
                var g = (LiveMachin)LiveGame.Make("machin", 3, -1, seed); Assert.Equal(4, g.Rounds); Until(g, 1); for (int p = 0; p < 3; p++) Say(g, p, LiveMachin.Blame + (p + 1) % 3);
                Until(g, 2); Assert.True(g.ViewFor(0).machin.tie); Assert.Equal(g.Copy, g.Target);
            }
        }

        [Fact]
        public void Machin_perdu_le_compte_rendu_dit_qui_visait_a_cote_et_qui_disait_faux()
        {
            ArcanaGame g = Open("machin", true); Ready(g); Assert.True(g.LiveEnd("1,1," + (1 | 2 << 2 | 1 << (8 + 4)))); NoticeV note = g.ViewFor(0).notice; Assert.Equal(4, note.tiles.Count);
            Assert.Equal((g.Run.Party[1].Name, "2 fois sur un sang normal."), (note.tiles[2].big, note.tiles[2].text)); Assert.Equal((g.Run.Party[2].Name, "Une phrase fausse, vue par tous."), (note.tiles[3].big, note.tiles[3].text));
            g = Open("machin", true); Ready(g); Assert.True(g.LiveEnd("0,0," + (1 << 4 | 3 << (8 + 6)))); note = g.ViewFor(0).notice; Assert.Equal(3, note.tiles.Count); Assert.Equal((g.Run.Party[3].Name, "3 phrases fausses, vues par tous."), (note.tiles[2].big, note.tiles[2].text));   // un seul sang normal, ça arrive à tout le monde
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
        private static LiveCube Box(int seats, int possessed, ulong seed) { var g = (LiveCube)LiveGame.Make("cube", seats, possessed, seed); Until(g, 1); return g; }
        private static void Until(LiveCube g, int phase) { while (!g.Over && g.Phase != phase) g.Step(1f / 30f); }
        private static void Door(LiveCube g, int seat, int door) { g.Input(seat, new LiveInput(960f, 540f, false, LiveCube.Click + door)); g.Input(seat, new LiveInput(960f, 540f)); }
        /// Chacun met sa croix, puis choisit sa sortie ; on s'arrête quand les portes s'ouvrent.
        private static void Room(LiveCube g, System.Func<int, int> cross, System.Func<int, int> exit) { Until(g, 1); for (int s = 0; s < g.N; s++) Door(g, s, cross(s)); Until(g, 2); for (int s = 0; s < g.N; s++) if (exit(s) >= 0) Door(g, s, exit(s)); Until(g, 3); }
        private static bool Prime(int n) { for (int k = 2; k * k <= n; k++) if (n % k == 0) return false; return n > 1; }

        [Theory]
        [InlineData(3)]
        [InlineData(4)]
        public void Cube_un_piege_ne_regarde_que_son_joueur_et_la_porte_qui_ne_regarde_personne_est_la_bonne(int seats)
        {
            for (ulong seed = 1; seed <= 12; seed++)
            {
                int bad = (int)(seed % (ulong)seats); LiveCube g = Box(seats, bad, seed); var saw = new HashSet<int>[seats]; for (int s = 0; s < seats; s++) saw[s] = new HashSet<int>();
                for (int k = 0; k < 3; k++)
                {
                    int others = 0; foreach (HashSet<int> h in saw) h.Clear(); while (g.Phase == 1) { for (int s = 0; s < seats; s++) { CubeV v = g.ViewFor(s).cube; for (int d = 0; d < LiveCube.Doors; d++) if (v.looks[d] == 1) saw[s].Add(d); else if (v.looks[d] > 1) others++; } g.Step(1f / 30f); }
                    for (int s = 0; s < seats; s++) Assert.Equal(g.TrapOf(s), saw[s].Single()); Assert.Equal(seats, saw.Select(h => h.Single()).Distinct().Count()); Assert.Equal(k == 0, others == 0);   // dans la première salle, aucun autre œil ne s'ouvre
                    Assert.DoesNotContain(g.Safe, saw.Select(h => h.Single())); Assert.Equal(seats == 3, g.Seal >= 0); Assert.Equal(g.Safe, g.ViewFor(bad).cube.safe); Assert.Equal(-1, g.ViewFor((bad + 1) % seats).cube.safe);   // le possédé la connaît
                    for (int d = 0; d < LiveCube.Doors; d++) Assert.Equal(d != g.Safe, Prime(g.Plate(d)));   // le secret : un nombre premier sous chaque piège
                    Until(g, 3); Until(g, 1);
                }
            }
        }

        [Fact]
        public void Cube_la_porte_la_plus_choisie_s_ouvre_et_un_piege_rend_toute_la_table_en_cube()
        {
            LiveCube g = Box(4, -1, 3); Room(g, g.TrapOf, s => s == 0 ? g.TrapOf(0) : g.Safe); CubeV v = g.ViewFor(0).cube;   // trois contre un : la bonne
            Assert.True(v.good); Assert.Equal((g.Safe, 1, -1), (v.exit, v.passed, v.form)); for (int s = 0; s < 4; s++) Assert.Equal(g.TrapOf(s), v.crosses[s]); Assert.Equal(-1, v.traps[g.Safe]); Assert.Equal(g.KindOf(g.TrapOf(1)), v.traps[g.TrapOf(1)]);
            Until(g, 1); Assert.Equal(1, g.Room); int trap = g.TrapOf(2); Room(g, s => s == 3 ? g.Safe : g.TrapOf(s), s => s == 0 ? g.Safe : trap); v = g.ViewFor(1).cube; Assert.False(v.good); Assert.Equal((trap, 1, g.KindOf(trap)), (v.exit, v.passed, v.form));
            Assert.Equal(g.Safe, v.crosses[3]); Assert.Equal(g.Safe, v.safe);   // les portes sont ouvertes : la croix du menteur est sur la bonne
            Until(g, 1); Door(g, 0, g.TrapOf(0)); Until(g, 2); Door(g, 0, g.TrapOf(0)); g.Step(0.2f); for (int s = 1; s < 3; s++) Door(g, s, g.Safe); g.Step(0.2f); Door(g, 3, g.TrapOf(0)); Until(g, 3); Assert.Equal(g.TrapOf(0), g.ViewFor(0).cube.exit);   // deux contre deux : celle qu'on a choisie d'abord
            Until(g, 1); Room(g, g.TrapOf, _ => -1); v = g.ViewFor(0).cube; Assert.Equal((-1, false, 1), (v.exit, v.good, v.form));   // personne ne choisit : les murs se referment
        }

        [Fact]
        public void Cube_tout_le_monde_a_clique_la_suite_n_attend_pas()
        {
            LiveCube g = Box(4, -1, 5); float at = g.T; for (int s = 0; s < 4; s++) Door(g, s, g.TrapOf(s)); Until(g, 2); Assert.InRange(g.T - at, 0f, LiveCube.Grace + 0.1f); at = g.T; for (int s = 0; s < 3; s++) Door(g, s, g.Safe); Until(g, 3); Assert.InRange(g.T - at, LiveCube.Late - 0.1f, LiveCube.Late + 0.1f);   // il n'en manque qu'un : deux secondes
            Until(g, 1); at = g.T; Until(g, 2); Assert.InRange(g.T - at, LiveCube.Look - 0.1f, LiveCube.Look + 0.1f);
            g = Box(3, -1, 5); int seal = g.Seal; Door(g, 0, seal); Assert.Equal(-1, g.ViewFor(0).cube.crosses[0]);   // clouée : on n'y touche pas
        }

        [Theory]
        [InlineData(3, 2)]
        [InlineData(2, 1)]
        [InlineData(1, 0)]
        public void Cube_trois_salles_et_l_on_sort_deux_et_la_boite_se_lasse(int rooms, int level)
        {
            foreach (int seats in new[] { 3, 4 })
            {
                LiveCube g = Box(seats, -1, 7); for (int k = 0; k < rooms; k++) { Room(g, g.TrapOf, s => g.Safe); if (k + 1 < rooms) Until(g, 1); }
                while (!g.Over) g.Step(1f / 30f); Assert.Equal((level, rooms), (g.Result.Level, g.Result.N));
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
                        if (v.she) { filmed++; Assert.Equal(s, g.Holder); } else { Assert.Equal((0f, 0f, 0), (v.sx, v.sy, v.pose)); if (s == g.Holder) Assert.InRange(System.Math.Abs(g.X - LiveBois.PlaceX(seats, s)), 0f, LiveBois.Blind); }   // celui qui filme ne la perd que dans son dos
                        if (v.behind >= 0) { Assert.Equal((g.Holder, g.Target), (s, v.behind)); Assert.True(Looms(g) && v.behind != s); }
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
            int holders = 0;
            for (ulong seed = 1; seed <= 12; seed++)
            {
                LiveBois g = Wood(4, -1, seed); Assert.True(Until(g, () => Looms(g) && g.Target != g.Holder && g.Holder >= 0)); int who = g.Target;
                int wrong = Enumerable.Range(0, 4).First(s => s != who && s != g.Holder && g.PoseOf(s) == LiveBois.Sits); Press(g, wrong, LiveBois.Turn); Assert.False(g.ViewFor(wrong).bois.there); Assert.True(Looms(g));   // elle n'était pas derrière lui : elle ne bouge pas
                Press(g, who, LiveBois.Turn); BoisV v = g.ViewFor(who).bois; Assert.True(v.there); Assert.Equal((1, who), (v.scared, v.scaredBy)); Assert.Equal(LiveBois.Flee, g.She); Assert.Equal(LiveBois.Turned, v.poses[who]);
                Run(g, LiveBois.TurnTime + 0.1f); Assert.Equal((LiveBois.Sits, LiveBois.Dizzy), (g.PoseOf(who), g.PoseOf(wrong))); Press(g, wrong, LiveBois.Turn); Assert.Equal(LiveBois.Dizzy, g.PoseOf(wrong));   // la tête lui tourne
                Assert.True(Until(g, () => g.PoseOf(wrong) != LiveBois.Dizzy));
                // celui qui filme se retourne aussi, sauf si elle est dans son cadre
                if (!Until(g, () => g.Rolling)) continue; int cam = g.Holder; Press(g, cam, LiveBois.Turn); Assert.NotEqual(LiveBois.Turned, g.PoseOf(cam));
                if (Until(g, () => Looms(g) && g.Target == g.Holder && g.PoseOf(g.Holder) == LiveBois.Sits)) { holders++; cam = g.Holder; Press(g, cam, LiveBois.Turn); Assert.Equal(LiveBois.Flee, g.She); }
            }
            Assert.True(holders > 3, holders + " fois derrière celui qui filme");
        }

        [Fact]
        public void Bois_trop_tard_c_est_le_coin_quelques_secondes_et_elle_confisque_un_bout_du_film()
        {
            int[] bots = { 0, 1, 2, 3 }; LiveBois g = Wood(4, -1, 9); Assert.True(Until(g, () => g.Film > 8f && !Looms(g), bots)); int before = g.ViewFor(0).bois.punished; float film = g.Film;
            Assert.True(Until(g, () => { bool now = g.ViewFor(0).bois.punished > before; if (!now) film = g.Film; return now; })); BoisV v = g.ViewFor(0).bois; int who = v.victim;
            Assert.InRange(film - g.Film, LiveBois.Fine - 0.05f, LiveBois.Fine); Assert.Equal(LiveBois.Corner, v.poses[who]); Assert.InRange(v.lefts[who], 0.98f, 1f); Assert.True(v.caught[who] > 0); Assert.NotEqual(who, g.Holder);
            Press(g, who, LiveBois.Shout + (who + 1) % 4); Assert.DoesNotContain(g.ViewFor(0).bois.calls, c => c.seat == who);   // le nez au mur, on ne crie plus rien
            float from = g.T; Press(g, who, LiveBois.Turn); while (g.PoseOf(who) == LiveBois.Corner && !g.Over) { Assert.NotEqual(who, g.Holder); g.Step(1f / 30f); } Assert.InRange(g.T - from, LiveBois.CornerTime - 0.2f, LiveBois.CornerTime + 0.2f);
        }

        [Theory]
        [InlineData(3)]
        [InlineData(4)]
        public void Bois_la_camera_passe_toute_seule_au_suivant_et_chacun_filme(int seats)
        {
            for (ulong seed = 1; seed <= 8; seed++)
            {
                LiveBois g = Wood(seats, -1, seed); int first = g.Holder; Assert.True(Until(g, () => g.Holder < 0)); BoisV v = g.ViewFor(0).bois; Assert.Equal(-1, v.holder); Assert.Equal(first, v.from); Assert.False(g.Rolling);
                int to = v.to; Assert.True(Until(g, () => g.Holder >= 0)); if (g.PoseOf(to) == LiveBois.Corner) continue; Assert.Equal(to, g.Holder); Assert.Equal(1f, g.ViewFor(0).bois.fly);   // prise au vol, puis au coin : au suivant
                for (int k = 1; (first + k) % seats != to; k++) Assert.Equal(LiveBois.Corner, g.PoseOf((first + k) % seats));   // celui qui est au coin passe son tour
                g = Wood(seats, -1, seed); var held = new HashSet<int>(); while (!g.Over) { g.Step(1f / 30f, Enumerable.Range(0, seats).ToArray()); if (g.Holder >= 0) held.Add(g.Holder); } Assert.Equal(seats, held.Count);
            }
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
            var g = (LiveChaine)LiveGame.Make("chaine", seats, possessed, seed); Rest(g); while (g.T < 0f) g.Step(1f / 30f); g.Step(1f / 30f); while (g.Freed < freed) Free(g); return g;
        }
        private static void Lay(LiveChaine g, int seat, float x, float y) => g.Input(seat, new LiveInput(x, y));
        /// Les pattes se retirent dans un coin, sous la vitre, sans la frotter.
        private static void Rest(LiveChaine g) { for (int s = 0; s < g.N; s++) Lay(g, s, LiveChaine.Left - 200f, 1000f); }
        /// Ces pattes glissent, sans se presser, jusqu'au fantôme, et le suivent. rub : à quelle vitesse. Rend faux s'il se sauve, ou si on l'a tiré de la télé.
        private static bool Glide(LiveChaine g, int id, float seconds, float rub, params int[] seats)
        {
            for (float t = 0f; t < seconds && !g.Over; t += 1f / 30f)
            {
                ChaineGhostV at = g.Things.FirstOrDefault(q => q.id == id); if (at == null) return false; ChaineV v = g.ViewFor(0).chaine; int fled = v.fled;
                foreach (int s in seats) { float dx = at.x - v.px[s], dy = at.y - v.py[s], d = (float)System.Math.Sqrt(dx * dx + dy * dy), k = d < 1f ? 1f : System.Math.Min(1f, rub / 30f / d); Lay(g, s, v.px[s] + dx * k, v.py[s] + dy * k); }
                g.Step(1f / 30f); if (g.ViewFor(0).chaine.fled > fled) return false;
            }
            return true;
        }
        private static void Free(LiveChaine g)
        {
            int freed = g.Freed; Glide(g, g.Things[0].id, 12f, 700f, Enumerable.Range(0, g.N).Skip(g.N - g.Need).ToArray()); Assert.Equal(freed + 1, g.Freed); if (g.Over) return; Rest(g); Run(g, LiveChaine.ShowTime + 0.1f);
        }

        [Theory]
        [InlineData(3)]
        [InlineData(4)]
        public void Chaine_un_fantome_ne_se_voit_que_sous_sa_patte_ou_sous_celle_d_un_ami_et_le_possede_les_voit_partout(int seats)
        {
            int near = 0, far = 0, shared = 0; int[] bots = Enumerable.Range(0, seats).ToArray();
            for (ulong seed = 1; seed <= 12; seed++)
            {
                int bad = (int)(seed % (ulong)(seats + 1)) - 1; LiveChaine g = Snow(seats, bad, seed);
                while (!g.Over)
                {
                    g.Step(1f / 30f, bots); List<ChaineGhostV> all = g.Things; if (g.Over) break;
                    for (int s = 0; s < seats; s++)
                    {
                        ChaineV v = g.ViewFor(s).chaine; Assert.Equal(s == bad, v.bare); if (g.Showing) { Assert.Empty(v.ghosts); continue; } if (s == bad) { Assert.Equal(all.Count, v.ghosts.Count); continue; }
                        foreach (ChaineGhostV t in all)
                        {
                            float d = (float)System.Math.Sqrt((v.px[s] - t.x) * (v.px[s] - t.x) + (v.py[s] - t.y) * (v.py[s] - t.y)); bool seen = v.ghosts.Any(o => o.id == t.id);
                            if (t.hands.Count > 0) { if (!t.hands.Contains(s)) shared++; Assert.True(seen); } else if (d > LiveChaine.Calm + 191f || g.Shocked(s)) { far++; Assert.False(seen); } else if (seen) near++;
                        }
                    }
                }
            }
            Assert.True(near > 800, near + " vus de près"); Assert.True(far > 6000, far + " trop loin pour être vus"); Assert.True(shared > 2000, shared + " montrés par un ami");
        }

        [Fact]
        public void Chaine_une_patte_qui_frotte_trop_vite_lui_fait_peur_et_prend_le_jus()
        {
            LiveChaine g = Snow(4, -1, 3); var times = new List<float>(); int id = g.Things[0].id; Assert.True(Glide(g, id, 6f, 700f, 1)); ChaineGhostV held = g.ViewFor(2).chaine.ghosts.Single(); Assert.Equal(new[] { 1 }, held.hands); Assert.False(g.Hot(1));   // doucement : il reste, et toute la table le voit
            for (int k = 1; k <= 3; k++)
            {
                ChaineGhostV before = g.Things[0]; bool still = true; for (int i = 0; i < 200 && still; i++) { ChaineV p = g.ViewFor(0).chaine; bool there = System.Math.Abs(p.px[1] - g.Things[0].x) < 90f; still = Glide(g, id, 1f / 30f, there ? 700f : 3000f, 1); if (there && still) { Lay(g, 1, g.Things[0].x + (i % 2 == 0 ? 90f : -90f), g.Things[0].y); g.Step(1f / 30f); still = g.ViewFor(0).chaine.fled < k; } }
                ChaineV v = g.ViewFor(2).chaine; Assert.Equal((k, 1), (v.fled, v.scarer)); Assert.Equal(k, g.ScaresOf(1)); Assert.True(v.shocks[1] > 0.9f); Assert.Equal(0f, v.shocks[0]); Assert.Empty(v.ghosts); Assert.InRange(v.dx * v.dx + v.dy * v.dy, 0.99f, 1.01f);
                float t0 = g.T; while (g.Shocked(1)) { ChaineGhostV at = g.Things[0]; Lay(g, 1, at.x, at.y); g.Step(1f / 30f); Assert.True(!g.Shocked(1) || g.Things[0].hands.Count == 0); } times.Add(g.T - t0);   // elle a pris le jus : même posée sur lui, elle ne le touche plus
                ChaineGhostV after = g.Things[0]; Assert.True(System.Math.Abs(after.x - before.x) + System.Math.Abs(after.y - before.y) > 100f); Lay(g, 1, LiveChaine.Left - 200f, 1000f); Run(g, 0.5f);
            }
            Assert.Equal(0, g.Freed); Assert.True(times[1] > times[0] + 0.5f && times[2] > times[1] + 0.5f, string.Join(" ", times));
        }

        [Theory]
        [InlineData(3)]
        [InlineData(4)]
        public void Chaine_toutes_les_pattes_sauf_une_et_six_chaines_font_gagner(int seats)
        {
            LiveChaine g = Snow(seats, 0, 8); Assert.Equal(seats - 1, g.Need);
            for (int k = 1; k <= LiveChaine.Goal; k++)
            {
                Free(g);   // le siège 0, le possédé, ne vient jamais : cela ne bloque personne
                ChaineV v = g.ViewFor(0).chaine; Assert.Equal((k, k), (v.freed, v.caught)); if (k == LiveChaine.Goal) break;
                Assert.False(g.Showing); Assert.Equal(LiveChaine.Crowd[k], g.Things.Count);
            }
            Assert.True(g.Over); Assert.Equal((2, LiveChaine.Goal, 0), (g.Result.Level, g.Result.N, g.Result.M));
        }

        [Fact]
        public void Chaine_il_faut_rester_dessus_ensemble_et_deux_pattes_ne_suffisent_pas()
        {
            LiveChaine g = Snow(4, -1, 5); int id = g.Things[0].id; Assert.True(Glide(g, id, 6f, 700f, 1, 2)); Assert.Equal((0, 2, 0f), (g.Freed, g.Things[0].hands.Count, g.Things[0].hold));   // deux pattes sur trois : rien ne se referme
            while (g.Things[0].hands.Count < 3) Assert.True(Glide(g, id, 1f / 30f, 700f, 1, 2, 3)); Assert.True(Glide(g, id, LiveChaine.Hold * 0.6f, 700f, 1, 2, 3)); float hold = g.Things[0].hold; Assert.InRange(hold, 0.5f, 0.8f); Assert.Equal(hold, g.ViewFor(0).chaine.ghosts.Single().hold);
            Lay(g, 3, LiveChaine.Left - 200f, 1000f); g.Step(1f / 30f); Assert.True(Glide(g, id, 0.7f, 700f, 1, 2)); Assert.Equal((0, 0f), (g.Freed, g.Things[0].hold));   // une patte s'en va : la prise se perd
        }

        [Fact]
        public void Chaine_quand_ils_sont_deux_chacun_garde_sa_moitie_de_la_vitre()
        {
            const float middle = LiveChaine.Left + LiveChaine.W / 2f; int right = 0; int[] bots = { 0, 1, 2, 3 };
            for (ulong seed = 1; seed <= 12; seed++)
            {
                LiveChaine g = Snow(4, -1, seed, 4); if (g.Things[0].x > middle) right++;   // celui que la poupée regarde n'est pas toujours du même côté
                for (int i = 0; i < 300 && !g.Over; i++) { g.Step(1f / 30f, bots); if (g.Showing || g.Over) continue; List<ChaineGhostV> two = g.Things.OrderBy(t => t.x).ToList(); Assert.Equal(2, two.Count); Assert.True(two[0].x < middle - LiveChaine.HalfW && two[1].x > middle + LiveChaine.HalfW); }
            }
            Assert.InRange(right, 1, 11);
        }

        [Fact]
        public void Chaine_la_poupee_regarde_toujours_un_fantome()
        {
            int looks = 0; int[] bots = { 0, 1, 2, 3 };
            for (ulong seed = 1; seed <= 6; seed++)
            {
                LiveChaine w = Snow(4, -1, seed);
                while (!w.Over)
                {
                    w.Step(1f / 30f, bots); if (w.Over || w.Showing) continue; ChaineV m = w.ViewFor(1).chaine; looks++;
                    Assert.Contains(w.Things, t => { float x = t.x - LiveChaine.DollX, y = t.y - LiveChaine.DollY, l = (float)System.Math.Sqrt(x * x + y * y); return x / l * m.lookX + y / l * m.lookY > 0.999f; });
                }
            }
            Assert.True(looks > 2000);
        }

        [Fact]
        public void Chaine_le_resultat_dit_combien_de_fois_chaque_patte_a_fait_peur()
        {
            var levels = new HashSet<int>();
            for (ulong seed = 1; seed <= 60; seed++)
            {
                int seats = 3 + (int)(seed % 2); LiveChaine g = Snow(seats, (int)(seed % (ulong)seats), seed); LiveResult r = g.PlayOut(); levels.Add(r.Level);
                Assert.Equal((g.Freed, g.Freed >= LiveChaine.Goal ? 2 : g.Freed >= LiveChaine.Half ? 1 : 0), (r.N, r.Level)); for (int s = 0; s < seats; s++) Assert.Equal(System.Math.Min(7, g.ScaresOf(s)), r.M >> (3 * s) & 7); Assert.Equal(0, r.M >> (3 * seats));
            }
            Assert.Contains(2, levels); Assert.Contains(1, levels);
        }

        [Fact]
        public void Chaine_les_chaises_tombent_sur_chaque_ange_pendant_trois_combats()
        {
            ArcanaGame g = Open("chaine", true); Ready(g); Assert.Equal(0, g.ViewFor(0).chairs); Assert.True(g.LiveEnd("2,6," + (2 << 6))); Assert.Equal((3, 12), (g.ViewFor(0).chairs, g.ViewFor(0).chairHit));
            NoticeV note = g.ViewFor(0).notice; TileV fast = note.tiles.Single(t => t.kind == "image" && t.text.Contains("tremble")); Assert.Equal((g.Run.Party[2].Name, "2 fantômes en tremblent encore."), (fast.big, fast.text));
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
            var g = (LiveTricycle)LiveGame.Make("tricycle", seats, possessed, seed); while (g.T < 0f) g.Step(1f / 30f); while (g.Room < rooms) { int r = g.Room; Ride(g, g.WayOf(r), () => g.Room > r); Run(g, LiveTricycle.BendTime + 0.1f); } return g;
        }
        private static int Who(LiveTricycle g, int job) => Enumerable.Range(0, g.N).First(s => g.CommandOf(s) == job);
        private static void Use(LiveTricycle g, int seat) => g.Input(seat, new LiveInput(960f, 540f, false, LiveTricycle.Use));
        /// La prochaine rangée barre-t-elle cette voie ?
        private static bool Barred(LiveTricycle g, float row, int lane) => g.Things.Any(o => !o.gone && System.Math.Abs(o.s - row) < 0.6f && System.Math.Abs(lane * LiveTricycle.Lane - o.x) < LiveTricycle.HalfOf(o.kind) + LiveTricycle.Wide);
        /// On pédale, on passe toujours par une voie libre, et on finit le couloir de ce côté (0 : au milieu).
        private static void Ride(LiveTricycle g, int side, System.Func<bool> until)
        {
            for (int k = 0; k < 6000 && !g.Over && !until(); k++)
            {
                if (g.Phase == LiveTricycle.Roll)
                {
                    TricycleThingV t = g.Things.Where(o => !o.gone && o.s > g.S - 0.3f).OrderBy(o => o.s).FirstOrDefault(); int aim = t != null ? g.LaneNow : side;
                    if (t != null && t.s - g.S < 6.5f && Barred(g, t.s, aim)) aim = new[] { -1, 0, 1 }.Where(l => !Barred(g, t.s, l)).OrderBy(l => System.Math.Abs(l - g.LaneNow)).First();
                    if (k % 6 == 0 && aim != g.LaneNow) Use(g, Who(g, aim < g.LaneNow ? LiveTricycle.Left : LiveTricycle.Right));
                    if (k % 5 == 0) for (int s = 0; s < g.N; s++) if (g.CommandOf(s) >= LiveTricycle.LeftFoot) Use(g, s);
                }
                g.Step(1f / 30f);
            }
        }

        [Theory]
        [InlineData(3)]
        [InlineData(4)]
        public void Tricycle_une_commande_chacun_et_qui_pedalait_tient_le_guidon_apres_le_virage(int seats)
        {
            for (ulong seed = 1; seed <= 12; seed++)
            {
                LiveTricycle g = Trike(seats, -1, seed); int[] has = null; int swaps = 0; int[] all = Enumerable.Range(0, seats).ToArray();
                while (!g.Over)
                {
                    int[] now = all.Select(g.CommandOf).ToArray(); int n = g.ViewFor(0).tricycle.swaps; Assert.Equal(seats == 3 ? new[] { 0, 1, 4 } : new[] { 0, 1, 2, 3 }, now.OrderBy(x => x));
                    if (n == swaps && has != null) Assert.Equal(has, now); else if (has != null) Assert.All(all, s => { Assert.NotEqual(has[s], now[s]); if (seats == 4) Assert.NotEqual(has[s] < LiveTricycle.LeftFoot, now[s] < LiveTricycle.LeftFoot); });
                    has = now; swaps = n; Assert.All(all, s => Assert.Equal(now[s], g.ViewFor(s).tricycle.mine)); g.Step(1f / 30f, all);
                }
                Assert.True(swaps >= 5);
            }
        }

        [Fact]
        public void Tricycle_un_clic_change_de_voie_et_deux_clics_contraires_s_annulent()
        {
            LiveTricycle g = Trike(4, -1, 7); int l = Who(g, LiveTricycle.Left), r = Who(g, LiveTricycle.Right); Assert.Equal((0, 0f), (g.LaneNow, g.X));
            Use(g, l); Use(g, l); Run(g, 0.6f); TricycleV v = g.ViewFor(r).tricycle; Assert.Equal((-1, 1, 0, 0), (g.LaneNow, v.lefts, v.rights, v.rubs)); Assert.InRange(g.X, -LiveTricycle.Lane - 0.01f, -LiveTricycle.Lane + 0.05f);   // un double clic nerveux ne compte qu'une fois
            Use(g, l); g.Step(1f / 30f); v = g.ViewFor(0).tricycle; Assert.Equal((-1, 1, -1, 2), (g.LaneNow, v.rubs, v.rub, v.lefts));   // déjà contre le mur : des étincelles, c'est tout
            Use(g, r); Run(g, 0.5f); Assert.Equal(0, g.LaneNow); Use(g, l); Use(g, r); Run(g, 0.3f); Assert.Equal(0, g.LaneNow); Assert.InRange(g.X, -0.05f, 0.05f);   // les deux à la fois : on reste au milieu
            foreach (int job in new[] { LiveTricycle.LeftFoot, LiveTricycle.RightFoot }) { Use(g, Who(g, job)); Run(g, 0.3f); Assert.Equal(0, g.LaneNow); }
            LiveTricycle early = (LiveTricycle)LiveGame.Make("tricycle", 4, -1, 7); Use(early, Who(early, LiveTricycle.Left)); early.Step(1f / 30f); Assert.Equal(0, early.LaneNow);   // pendant le décompte, rien
        }

        [Fact]
        public void Tricycle_les_pedales_vont_chacune_a_son_tour_et_un_clic_en_avance_compte()
        {
            LiveTricycle g = Trike(4, -1, 5); int l = Who(g, LiveTricycle.LeftFoot), r = Who(g, LiveTricycle.RightFoot); (int, int) Now() { TricycleV v = g.ViewFor(0).tricycle; return (v.pushes, v.foot); }
            Assert.Equal((0, 0), Now()); Use(g, l); Assert.Equal((1, 1), Now()); float fast = g.Speed;   // la gauche vient de descendre : à la droite
            Run(g, LiveTricycle.Beat); Use(g, r); Assert.Equal((2, 0), Now()); Assert.True(g.Speed > fast);
            Use(g, r); g.Step(1f / 30f); Assert.Equal((2, 0), Now()); Run(g, LiveTricycle.Beat); Use(g, l); Assert.Equal((3, 1), Now()); Run(g, LiveTricycle.Beat + 0.05f); Assert.Equal((4, 0), Now());   // la droite avait cliqué trop tôt : elle descend à son tour
            Run(g, 1f); Assert.Equal((4, 0), Now()); Use(g, r); g.Step(1f / 30f); Assert.Equal((5, 0), Now());   // la gauche ne vient pas : la droite finit par remonter toute seule
            LiveTricycle three = Trike(3, -1, 5); int both = Who(three, LiveTricycle.BothFeet); for (int k = 1; k <= 6; k++) { Use(three, both); TricycleV v = three.ViewFor(0).tricycle; Assert.Equal((k, k % 2), (v.pushes, v.foot)); Run(three, LiveTricycle.Beat + 0.05f); }
        }

        [Fact]
        public void Tricycle_du_cote_de_la_fleche_on_file_chez_les_jumelles_on_dine_et_au_milieu_c_est_le_mur()
        {
            LiveTricycle good = Trike(4, -1, 9), bad = Trike(4, -1, 9), wall = Trike(4, -1, 9); int way = good.WayOf(0); Assert.Equal(way, good.ViewFor(2).tricycle.way);
            Ride(good, way, () => good.Room == 1); Assert.Equal((LiveTricycle.Bend, 0, 0), (good.Phase, good.Tables, good.Bumps)); Run(good, LiveTricycle.BendTime + 0.1f); Assert.Equal(LiveTricycle.Roll, good.Phase);
            Ride(bad, -way, () => bad.Room == 1); TricycleV v = bad.ViewFor(0).tricycle; Assert.Equal((LiveTricycle.Table, 1, 1, 4, -way), (bad.Phase, bad.Tables, bad.Bumps, v.hit, v.side)); Run(bad, LiveTricycle.TableTime - 0.2f); Assert.Equal(LiveTricycle.Table, bad.Phase); Run(bad, 0.4f); Assert.Equal(LiveTricycle.Roll, bad.Phase);
            Ride(wall, 0, () => wall.Phase == LiveTricycle.Wall); v = wall.ViewFor(0).tricycle; Assert.Equal((0, 3, 1, 2), (wall.Room, v.hit, v.bumps, v.swaps)); Run(wall, LiveTricycle.WallTime + 0.1f); Assert.Equal((0, LiveTricycle.Roll), (wall.Room, wall.Phase)); Assert.True(wall.S < LiveTricycle.Long[0] - 3f);
            Ride(wall, way, () => wall.Room == 1); Assert.Equal((0, 1), (wall.Tables, wall.Bumps)); Assert.True(good.Gap > 0f && good.T < bad.T && good.T < wall.T);
            for (ulong seed = 1; seed <= 40; seed++) { LiveTricycle g = Trike(4, -1, seed); Assert.Equal(0, g.WayOf(LiveTricycle.Rooms - 1)); for (int k = 2; k < LiveTricycle.Rooms - 1; k++) Assert.False(g.WayOf(k) == g.WayOf(k - 1) && g.WayOf(k) == g.WayOf(k - 2)); }
        }

        [Fact]
        public void Tricycle_ce_qu_on_heurte_arrete_net_et_on_sait_qui_vient_de_tourner()
        {
            for (ulong seed = 1; seed <= 12; seed++)
            {
                LiveTricycle g = Trike(4, -1, seed); TricycleThingV cart = g.Things.Single(); Assert.True(Barred(g, cart.s, 0) && !Barred(g, cart.s, -1) && !Barred(g, cart.s, 1)); int l = Who(g, LiveTricycle.Left), r = Who(g, LiveTricycle.Right); bool swerve = seed % 2 == 0;
                if (swerve) { Use(g, l); for (int k = 0; k < 900 && cart.s - g.S > 1.5f; k++) { if (k % 5 == 0) for (int s = 0; s < 4; s++) if (g.CommandOf(s) >= LiveTricycle.LeftFoot) Use(g, s); g.Step(1f / 30f); } Use(g, r); }
                for (int k = 0; k < 900 && g.Phase == LiveTricycle.Roll; k++) { if (k % 5 == 0) for (int s = 0; s < 4; s++) if (g.CommandOf(s) >= LiveTricycle.LeftFoot) Use(g, s); g.Step(1f / 30f); }
                TricycleV v = g.ViewFor(0).tricycle; Assert.Equal((LiveTricycle.Stuck, 1, cart.kind, 0f), (g.Phase, g.Bumps, v.hit, v.speed)); Assert.True(cart.gone); Assert.Equal(swerve ? 1 : 0, g.FaultsOf(r)); Assert.Equal(0, g.FaultsOf(l));   // droit dedans sans bouger : la faute à personne
                float at = g.S; Run(g, LiveTricycle.StuckTime - 0.1f); Assert.Equal(at, g.S); Run(g, 1f); Assert.True(g.S > at); Assert.Equal(1, g.Bumps);
            }
        }

        [Fact]
        public void Tricycle_chaque_rangee_laisse_une_voie_et_le_temps_de_la_prendre()
        {
            int cats = 0, twos = 0;
            for (ulong seed = 1; seed <= 30; seed++)
            {
                LiveTricycle g = Trike(3 + (int)(seed % 2), -1, seed);
                for (int room = 0; room < LiveTricycle.Rooms; room++)
                {
                    float before = LiveTricycle.StartS; Assert.Equal(room, g.Room);
                    foreach (var row in g.Things.OrderBy(o => o.s).GroupBy(o => (int)System.Math.Round(o.s * 2f)))
                    {
                        float s = row.First().s; int free = new[] { -1, 0, 1 }.Count(l => !Barred(g, s, l)); Assert.InRange(free, 1, 2); if (row.Any(o => o.kind == LiveTricycle.Cat)) { cats++; Assert.Equal(1, free); } else if (free == 1) twos++; Assert.True(s - before > 3.5f); before = s;
                    }
                    Assert.True(LiveTricycle.Long[room] - before > (room == LiveTricycle.Rooms - 1 ? 3.5f : 6f)); int at = room; Ride(g, g.WayOf(room), () => g.Room > at); if (room < LiveTricycle.Rooms - 1) Run(g, LiveTricycle.BendTime + 0.1f);
                }
                Assert.True(g.Escaped); Assert.Equal(0, g.Bumps);
            }
            Assert.True(cats > 60 && twos > 60);
        }

        [Fact]
        public void Tricycle_la_soupe_rattrape_qui_ne_pedale_pas_et_cinq_couloirs_menent_dehors()
        {
            LiveTricycle g = Trike(4, -1, 4); Run(g, 60f); Assert.True(g.Over); Assert.InRange(g.T, LiveTricycle.Mercy, 40f); Assert.Equal((0, 0), (g.Result.Level, g.Result.N));   // mais pas avant qu'on ait eu le temps de comprendre qui tient quoi
            Assert.Equal(0f, g.ViewFor(0).tricycle.gap);
            foreach (int seats in new[] { 3, 4 }) { LiveTricycle w = Trike(seats, -1, 4, 4); Ride(w, 0, () => false); Assert.True(w.Over && w.Escaped); Assert.Equal((2, 5), (w.Result.Level, w.Result.N)); Assert.InRange(w.T, 28f, 50f); }
        }

        [Fact]
        public void Tricycle_le_resultat_dit_ou_on_s_est_cogne_et_apres_quel_coup_de_guidon()
        {
            var levels = new HashSet<int>(); int faults = 0;
            for (ulong seed = 1; seed <= 80; seed++)
            {
                int seats = 3 + (int)(seed % 2); LiveTricycle w = Trike(seats, (int)(seed % (ulong)seats), seed); LiveResult r = w.PlayOut(); levels.Add(r.Level); Assert.Equal((w.Escaped ? 5 : w.Room, w.Escaped ? 2 : w.Room >= LiveTricycle.Half ? 1 : 0), (r.N, r.Level));
                Assert.Equal((System.Math.Min(7, w.Tables), System.Math.Min(15, w.Bumps - w.Tables)), (r.M & 7, r.M >> 3 & 15)); for (int s = 0; s < seats; s++) { faults += w.FaultsOf(s); Assert.Equal(System.Math.Min(3, w.FaultsOf(s)), r.M >> (7 + 2 * s) & 3); }
            }
            Assert.Equal(new[] { 0, 1, 2 }, levels.OrderBy(x => x)); Assert.True(faults > 20);
        }

        [Fact]
        public void Tricycle_au_combat_suivant_les_anges_passent_leur_premier_tour()
        {
            ArcanaGame g = Open("tricycle", true); Ready(g); Assert.Equal(0, g.ViewFor(0).quiet); Assert.True(g.LiveEnd("2,5," + (1 | 3 << 3 | 2 << 11))); Assert.Equal(1, g.ViewFor(0).quiet);
            NoticeV note = g.ViewFor(0).notice; Assert.Equal(5, note.tiles.Count); Assert.Equal((g.Run.Party[2].Name, "2 chocs, juste après ses coups de guidon."), (note.tiles.Last().big, note.tiles.Last().text)); Assert.Contains(note.tiles, t => t.big == "1 dîner"); Assert.Contains(note.tiles, t => t.big == "3 chocs");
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

        /// Le décompte est fini : on cherche. placed : les dessins déjà recollés, chaque fois par celui qui tenait la bonne moitié.
        private static LiveBorgne Pirate(int seats, int possessed, ulong seed, int placed = 0)
        {
            var g = (LiveBorgne)LiveGame.Make("borgne", seats, possessed, seed, 1, new[] { "Le Rat", "Le Crapaud", "Le Hibou", "Le Serpent" }.Take(seats)); while (g.T < 0f) g.Step(1f / 30f); while (g.Placed < placed) Right(g); return g;
        }
        private static void ShowCard(LiveBorgne g, int by, int seat, int slot) { g.Input(by, new LiveInput(0f, 0f, false, LiveBorgne.Show + 3 * seat + slot)); }
        private static void PlayCard(LiveBorgne g, int seat, int slot) { g.Input(seat, new LiveInput(0f, 0f, false, LiveBorgne.Play + slot)); g.Step(1f / 30f); }
        /// Le voisin montre la bonne, et celui qui la tient la joue.
        private static void Right(LiveBorgne g) { while (!g.Ready) g.Step(1f / 30f); Assert.True(g.Find(g.Placed + 1, false, out int seat, out int slot)); ShowCard(g, (seat + 1) % g.N, seat, slot); PlayCard(g, seat, slot); }
        /// Une carte de cette main qui n'est pas la bonne, et qu'on n'a pas encore essayée.
        private static int WrongSlot(LiveBorgne g, int seat) => Enumerable.Range(0, 3).First(l => !g.Crossed(seat, l) && !(g.Find(g.Placed + 1, false, out int s, out int k) && s == seat && k == l));

        [Theory]
        [InlineData(3)]
        [InlineData(4)]
        public void Borgne_une_seule_moitie_va_au_dessin_et_celle_qui_lui_ressemble_est_chez_un_autre(int seats)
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
                        seen = v.placed; Assert.Equal(v.placed, v.map.Count); Assert.Equal(v.map.Count + 1, v.map.Append(v.want).Select(p => p >> 1).Distinct().Count()); Assert.Equal(3 * seats, v.hands.Count); Assert.Equal(v.hands.Count, v.hands.Select(b => b.id).Distinct().Count());
                        int right = Assert.Single(Enumerable.Range(0, v.hands.Count).Where(k => v.hands[k].pic == v.want)); Assert.True(g.Find(g.Placed + 1, false, out int seat, out int slot)); Assert.Equal(right, 3 * seat + slot);
                        var same = Enumerable.Range(0, v.hands.Count).Where(k => v.hands[k].pic == (v.want ^ 1)).ToList(); Assert.True(same.Count <= 1); if (same.Count == 1) { twins++; Assert.NotEqual(right / 3, same[0] / 3); }
                        Assert.All(v.hands, b => Assert.True(b.pic >= 0 != b.joke > 0));   // une moitié de dessin, ou un papier qui n'a rien à faire là
                    }
                    g.Step(1f / 30f, bots);
                }
            }
            Assert.True(twins > 150, twins + " jumelles");
        }

        [Fact]
        public void Borgne_chacun_ne_voit_que_le_dos_des_siennes_sauf_le_possede()
        {
            for (ulong seed = 1; seed <= 10; seed++)
            {
                LiveBorgne g = Pirate(4, 2, seed);
                for (int s = 0; s < 4; s++)
                {
                    BorgneV v = g.ViewFor(s).borgne; Assert.Equal(s == 2, v.bare); Assert.Equal((LiveBorgne.Goal, LiveBorgne.Floors), (v.goal, v.floor));
                    for (int k = 0; k < 12; k++) { BorgneBitV b = v.hands[k]; bool hidden = k / 3 == s && s != 2; Assert.Equal(hidden, b.back); if (hidden) Assert.Equal((-1, 0), (b.pic, b.joke)); Assert.Equal(g.ViewFor(2).borgne.hands[k].id, b.id); }
                }
            }
        }

        [Fact]
        public void Borgne_on_la_montre_il_la_joue_et_le_dessin_se_recolle()
        {
            LiveBorgne g = Pirate(4, -1, 6); Assert.True(g.Find(1, false, out int seat, out int slot)); List<int> was = g.ViewFor(0).borgne.hands.Select(b => b.id).ToList(); int drawn = g.ViewFor(0).borgne.want;
            PlayCard(g, seat, slot); Assert.Equal((0, LiveBorgne.Floors), (g.Placed, g.Floor));   // personne ne la lui a montrée : elle ne bouge pas
            ShowCard(g, seat, seat, slot); g.Step(1f / 30f); Assert.Empty(g.ViewFor(0).borgne.shows);   // on ne montre pas les siennes
            ShowCard(g, (seat + 1) % 4, seat, slot); g.Step(1f / 30f); Assert.Single(g.ViewFor(0).borgne.shows); PlayCard(g, seat, slot);
            BorgneV v = g.ViewFor(0).borgne; Assert.Equal((1, 0, seat, slot, false, false), (v.placed, v.bad, v.seat, v.slot, v.pushed, v.ready)); Assert.Empty(v.shows); Assert.Equal(new[] { drawn }, v.map); Assert.Equal(drawn, v.last.pic);
            var fresh = Enumerable.Range(0, 12).Where(k => was[k] != v.hands[k].id).ToList(); Assert.Equal(2, fresh.Count); Assert.Contains(3 * seat + slot, fresh); Assert.Contains(fresh, k => k / 3 != seat);   // deux neuves : une à sa place, une chez un autre
            ShowCard(g, 0, 1, 0); g.Step(1f / 30f); Assert.Empty(g.ViewFor(0).borgne.shows); Run(g, LiveBorgne.Land); Assert.True(g.ViewFor(0).borgne.ready); ShowCard(g, 0, 1, 0); g.Step(1f / 30f); Assert.Single(g.ViewFor(0).borgne.shows);   // le dessin suivant met une seconde à venir
        }

        [Fact]
        public void Borgne_une_mauvaise_fait_tomber_une_dalle_et_le_perroquet_dit_qui_l_avait_montree()
        {
            LiveBorgne g = Pirate(4, -1, 6, 1); Run(g, LiveBorgne.Land); int bad = WrongSlot(g, 1); List<int> was = g.ViewFor(0).borgne.hands.Select(b => b.id).ToList(); ShowCard(g, 3, 1, bad); PlayCard(g, 1, bad);
            BorgneV v = g.ViewFor(1).borgne; Assert.Equal((1, 1, LiveBorgne.Floors - 1), (v.placed, v.bad, v.floor)); Assert.Equal(new[] { 3 }, v.told); Assert.Equal(1, g.WrongOf(3)); Assert.Equal(0, g.WrongOf(1)); Assert.Empty(v.shows); Assert.Equal(was, v.hands.Select(b => b.id)); Assert.True(v.hands[3 + bad].crossed); Assert.True(v.hands[3 + bad].back); Assert.False(v.last.pic < 0 && v.last.joke == 0);
            ShowCard(g, 3, 1, bad); g.Step(1f / 30f); Assert.Empty(g.ViewFor(1).borgne.shows);   // barrée : on ne se trompe pas deux fois avec la même
            Right(g); Assert.All(g.ViewFor(0).borgne.hands, b => Assert.False(b.crossed)); Run(g, LiveBorgne.Land);   // un autre dessin : on recommence
            for (int left = g.Floor; left > 0; left--) { int s = left % 4, no = WrongSlot(g, s); ShowCard(g, (s + 1) % 4, s, no); PlayCard(g, s, no); }
            Assert.True(g.Over); Assert.Equal((0, 2, 1), (g.Result.Level, g.Result.N, g.Result.M >> 12 & 1)); Assert.Equal(LiveBorgne.Floors, Enumerable.Range(0, 4).Sum(s => g.Result.M >> (3 * s) & 7)); g.Step(2.9f); Assert.False(g.Closed); g.Step(0.2f); Assert.True(g.Closed);
        }

        [Fact]
        public void Borgne_celle_que_tous_les_autres_montrent_part_toute_seule()
        {
            foreach (bool good in new[] { true, false })
            {
                LiveBorgne g = Pirate(4, -1, 11); g.Find(1, false, out int seat, out int slot); if (!good) slot = WrongSlot(g, seat); int[] others = Enumerable.Range(0, 4).Where(s => s != seat).ToArray();
                ShowCard(g, others[0], seat, slot); ShowCard(g, others[1], seat, slot); Run(g, LiveBorgne.Push + 0.2f); Assert.Equal((0, LiveBorgne.Floors), (g.Placed, g.Floor));   // à deux sur trois, c'est encore à lui de décider
                ShowCard(g, others[2], seat, slot); Run(g, LiveBorgne.Push + 0.2f); BorgneV v = g.ViewFor(0).borgne; Assert.True(v.pushed); Assert.Equal((good ? 1 : 0, good ? LiveBorgne.Floors : LiveBorgne.Floors - 1), (g.Placed, g.Floor)); Assert.Equal(good ? 0 : 3, v.told.Count);
            }
            LiveBorgne two = Pirate(2, -1, 11); two.Find(1, false, out int owner, out int card); ShowCard(two, 1 - owner, owner, card); Run(two, 3f); Assert.Equal(0, two.Placed); PlayCard(two, owner, card); Assert.Equal(1, two.Placed);   // à deux, on attend toujours l'autre
        }

        [Fact]
        public void Borgne_chacun_ne_montre_qu_une_carte_et_la_bonne_finit_par_trembler()
        {
            LiveBorgne g = Pirate(4, -1, 3); ShowCard(g, 0, 1, 2); Run(g, 1.2f); ShowCard(g, 0, 3, 1); g.Step(1f / 30f); BorgneShowV one = Assert.Single(g.ViewFor(2).borgne.shows); Assert.Equal((0, 3, 1), (one.seat, one.to, one.slot));
            foreach (int bad in new[] { -1, 0 }) for (ulong seed = 1; seed <= 12; seed++)
            {
                LiveBorgne h = Pirate(4, bad, seed, (int)(seed % 5)); while (!h.Ready) h.Step(1f / 30f); Assert.True(h.Find(h.Placed + 1, false, out int seat, out int slot)); Assert.Equal(-1, h.ViewFor(0).borgne.eye);
                Run(h, LiveBorgne.Glance + 0.2f); for (int s = 0; s < 4; s++) Assert.Equal(seat, h.ViewFor(s).borgne.eye); Run(h, LiveBorgne.StuckAfter - LiveBorgne.Glance - 0.1f);   // le secret : l'œil du pirate glisse vers celui qui l'a
                for (int s = 0; s < 4; s++) { BorgneV v = h.ViewFor(s).borgne; Assert.Equal(s == seat && s != bad, v.stuck); Assert.Equal(-1, v.hint); } Run(h, LiveBorgne.HintAfter - LiveBorgne.StuckAfter);
                for (int s = 0; s < 4; s++) Assert.Equal(s == seat && s != bad ? -1 : 3 * seat + slot, h.ViewFor(s).borgne.hint);   // jamais dit à celui qui la tient
            }
        }

        [Fact]
        public void Borgne_tout_le_monde_a_une_moitie_a_jouer_et_la_porte_laisse_lire_la_pancarte()
        {
            foreach (int seats in new[] { 2, 3, 4 }) for (ulong seed = 1; seed <= 60; seed++)
            {
                LiveBorgne g = Pirate(seats, -1, seed); var by = new int[seats]; while (!g.Over) { while (!g.Ready) g.Step(1f / 30f); g.Find(g.Placed + 1, false, out int seat, out _); by[seat]++; Right(g); }
                Assert.All(by, k => Assert.InRange(k, 1, seats == 2 ? 7 : 5)); Assert.Equal((2, LiveBorgne.Goal, 0), (g.Result.Level, g.Result.N, g.Result.M)); BorgneV v = g.ViewFor(0).borgne; Assert.Equal((LiveBorgne.Goal, -1), (v.map.Count, v.want)); g.Step(4.5f); Assert.False(g.Closed); g.Step(0.5f); Assert.True(g.Closed);
            }
        }

        [Fact]
        public void Borgne_la_croix_marque_la_case_du_Tresor_sur_la_carte_de_tous()
        {
            ArcanaGame g = Open("borgne", true); Ready(g); Assert.Null(g.Grid.Quest); Assert.True(g.LiveEnd("2,9," + (1 | 3 << 6))); MapCase t = g.Grid.Quest; Assert.Equal(CaseKind.Tresor, t.Kind);
            Assert.All(Enumerable.Range(0, 4), s => { GridV v = g.ViewFor(s).grid; Assert.Equal((t.X, t.Y, false), (v.questX, v.questY, v.questDone)); });
            NoticeV note = g.ViewFor(0).notice; string far = GrandMap.Dist(t, g.Grid.Pos) + " pas d'ici"; Assert.Contains(note.tiles, x => x.tag == "Le Trésor" && x.big == "À " + far); Assert.StartsWith("« Merci ! Mais le trésor est sur une autre case » : à " + far, note.lines[0]); Assert.Equal((g.Run.Party[2].Name, "3 mauvaises moitiés montrées."), (note.tiles.Last().big, note.tiles.Last().text));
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

        /// Le décompte est fini : le premier ordre arrive.
        private static LiveManon Meeting(int seats, int possessed, ulong seed)
        {
            var g = (LiveManon)LiveGame.Make("manon", seats, possessed, seed, 1, new[] { "Le Rat", "Le Crapaud", "Le Hibou", "Le Serpent" }.Take(seats)); while (g.T < 0f) g.Step(Tick); return g;
        }

        private static LiveInput Tap(int letter) => new LiveInput(600f, 600f, true, letter);

        /// L'enseigne vient de s'arrêter sur la lettre du prochain ordre.
        private static void Stops(LiveManon g) { while (!g.Over && g.Phase == 1) g.Step(Tick); while (!g.Over && g.Phase != 1) g.Step(Tick); }

        /// Joue un ordre jusqu'à la tondeuse. right : qui fait bien, 0,4 seconde après avoir vu la lettre ; les autres cliquent sur les W et dorment sur les M.
        private static void Order(LiveManon g, System.Func<int, bool> right)
        {
            while (!g.Over && g.Phase != 1) g.Step(Tick); int letter = g.Letter; float since = g.T;
            while (!g.Over && g.Phase == 1)
            {
                if (g.Letter != letter) { letter = g.Letter; since = g.T; }
                if (g.T - since > 0.4f) for (int s = 0; s < g.N; s++) if (g.Did(s) == 0 && right(s) == (letter == LiveManon.LetterM)) g.Input(s, Tap(letter));
                g.Step(Tick);
            }
        }

        [Fact]
        public void Manon_dix_ordres_un_M_puis_un_W_et_plus_tard_l_enseigne_se_retourne()
        {
            var fakes = new HashSet<int>(); var firsts = new HashSet<int>();
            for (ulong seed = 1; seed <= 60; seed++)
            {
                LiveManon g = Meeting(4 - (int)(seed % 2), -1, seed); var kinds = new List<int>(); var ends = new List<int>(); int turned = 0;
                for (int k = 0; k < LiveManon.Orders; k++)
                {
                    while (g.Phase != 1) { if (g.Phase == 0) Assert.Equal(0, g.ViewFor(0).manon.letter); g.Step(Tick); }   // tant qu'elle tourne, personne ne sait
                    Assert.Equal(k, g.No); kinds.Add(g.Kind); int lands = g.Letter; bool creaked = false;
                    while (g.Phase == 1) { ManonV m = g.ViewFor(0).manon; if (m.turns > 0 && !creaked) Assert.Fail("elle s'est retournée sans grincer"); creaked |= m.creaks; g.Step(Tick); }   // personne ne touche à rien : elle va au bout
                    ends.Add(g.Letter); Assert.Equal(g.Turns(k).Count % 2 == 0, lands == g.Letter); if (k == 9) Assert.Equal(2, g.Turns(k).Count); if (g.Turns(k).Count == 1) turned |= g.Letter;
                }
                Assert.Equal(Enumerable.Range(0, 10), kinds.OrderBy(k => k)); Assert.Equal(LiveManon.Bele, kinds[0]); Assert.Equal(kinds.IndexOf(LiveManon.Yeux) + 1, kinds.IndexOf(LiveManon.Reveil)); firsts.Add(kinds[1]);
                Assert.Equal((LiveManon.LetterM, LiveManon.LetterW), (ends[0], ends[1])); Assert.All(Enumerable.Range(0, 3), k => Assert.Empty(g.Turns(k))); Assert.Equal(3, turned);   // elle s'est retournée dans les deux sens
                string row = string.Concat(ends.Select(e => e == LiveManon.LetterW ? 'W' : 'M')); Assert.DoesNotContain("WWW", row); Assert.DoesNotContain("MMMM", row); fakes.Add(row.Count(c => c == 'W'));
                Run(g, 3f); Assert.True(g.Over); Assert.InRange(g.T, 38f, g.Length);
            }
            Assert.Equal(new[] { 3, 4 }, fakes.OrderBy(f => f)); Assert.True(firsts.Count > 4);
        }

        [Fact]
        public void Manon_cliquer_sur_M_ne_toucher_a_rien_sur_W_et_c_est_tout()
        {
            for (ulong seed = 1; seed <= 30; seed++)
            {
                LiveManon g = Meeting(4, -1, seed); for (int k = 0; k < LiveManon.Orders; k++) { Order(g, _ => true); Assert.Equal(k + 1, g.Good); }
                Run(g, 3f); Assert.True(g.Over); Assert.Equal((2, 10, 0), (g.Result.Level, g.Result.N, g.Result.M)); Assert.InRange(g.T, 25f, 45f);   // le prochain ordre part dès que tout le monde a cliqué
            }
        }

        [Fact]
        public void Manon_un_joueur_peut_se_tromper_deux_font_rater_l_ordre_et_la_tondeuse_passe()
        {
            for (ulong seed = 1; seed <= 24; seed++) foreach (int bad in new[] { 1, 2 })
            {
                LiveManon g = Meeting(4, -1, seed);
                for (int k = 0; k < LiveManon.Orders; k++)
                {
                    int[] wool = Enumerable.Range(0, 4).Select(g.WoolLost).ToArray(); Order(g, s => s >= bad); ManonV m = g.ViewFor(3).manon;
                    for (int s = 0; s < 4; s++) { bool shorn = m.did[s] > 1; Assert.Equal(s < bad, shorn); Assert.Equal(System.Math.Min(3, wool[s] + (shorn ? 1 : 0)), m.wool[s]); }
                    Assert.Equal(bad == 1 ? 1 : 0, m.done.Last()); if (g.Turns(k).Count == 0) Assert.Equal(g.Letter == LiveManon.LetterW ? 2 : 3, m.did[0]);   // il a cliqué sur un W, ou il a dormi sur un M
                }
                Assert.Equal((bad == 1 ? 2 : 0, bad == 1 ? 10 : 0), (g.Result.Level, g.Result.N)); Assert.Equal((7, bad == 1 ? 0 : 7, 0, 0), (g.Result.M & 7, g.Result.M >> 3 & 7, g.Result.M >> 6 & 7, g.Result.M >> 9 & 7));
            }
            LiveManon two = Meeting(2, -1, 3); Order(two, s => s > 0); Assert.Equal(0, two.Good);   // à deux, il n'y a personne pour rattraper l'autre
        }

        [Fact]
        public void Manon_la_lettre_que_je_voyais_compte_meme_si_elle_vient_de_se_retourner()
        {
            // (secondes après le retournement, la lettre que j'avais sous les yeux, ce qui m'arrive)
            foreach ((float after, bool old, bool fine) in new[] { (0.3f, true, true), (0.8f, true, false), (0.3f, false, false), (0.8f, false, false) })
            {
                LiveManon g = Meeting(4, 3, 2); Stops(g); Assert.Equal(LiveManon.LetterM, g.Letter); g.Input(3, Tap(LiveManon.Pull)); Assert.Equal(LiveManon.LetterW, g.Letter);   // M, puis W
                Run(g, after); g.Input(0, Tap(old ? LiveManon.SawM : LiveManon.SawW)); Assert.Equal(fine ? 1 : 2, g.Did(0));
            }
            foreach ((float after, bool old, bool fine) in new[] { (0.3f, true, false), (0.8f, true, true), (0.3f, false, true), (0.8f, false, true) })
            {
                LiveManon g = Meeting(4, 3, 2); Stops(g); Stops(g); Assert.Equal(LiveManon.LetterW, g.Letter); g.Input(3, Tap(LiveManon.Pull)); Assert.Equal(LiveManon.LetterM, g.Letter);   // W, puis M
                Run(g, after); g.Input(0, Tap(old ? LiveManon.SawW : LiveManon.SawM)); Assert.Equal(fine ? 1 : 2, g.Did(0));
            }
            // l'enseigne vient de s'arrêter : avant, elle tournait, il n'y avait pas d'autre lettre à voir
            LiveManon h = Meeting(4, -1, 2); Stops(h); Stops(h); h.Input(1, Tap(LiveManon.SawM)); Assert.Equal(2, h.Did(1));
            // avoir obéi ne protège pas : qui reclique sur le W passe à la tondeuse
            h = Meeting(4, 3, 2); Stops(h); h.Input(0, Tap(LiveManon.SawM)); Assert.Equal(1, h.Did(0)); h.Input(3, Tap(LiveManon.Pull)); Run(h, 0.7f); h.Input(0, Tap(LiveManon.SawW)); Assert.Equal((2, 1), (h.Did(0), h.WoolLost(0)));
        }

        [Fact]
        public void Manon_un_clic_parti_a_temps_compte_encore_et_pendant_qu_elle_tourne_il_ne_compte_pas()
        {
            LiveManon g = Meeting(4, -1, 4); for (int s = 0; s < 4; s++) g.Input(s, Tap(LiveManon.SawM)); Stops(g); Assert.All(Enumerable.Range(0, 4), s => Assert.Equal(0, g.Did(s)));
            while (g.ViewFor(0).manon.left > 0f) g.Step(Tick); Run(g, 0.15f); Assert.Equal(1, g.Phase); g.Input(0, Tap(LiveManon.SawM)); Assert.Equal(1, g.Did(0));
            Run(g, 0.2f); Assert.Equal(2, g.Phase); Assert.Equal(new[] { 1, 3, 3, 3 }, g.ViewFor(0).manon.did); g.Input(1, Tap(LiveManon.SawM)); Assert.Equal(3, g.Did(1));
        }

        [Fact]
        public void Manon_la_corde_est_au_possede_trois_fois_et_une_fois_par_ordre()
        {
            for (ulong seed = 1; seed <= 20; seed++)
            {
                int devil = (int)(seed % 4); LiveManon g = Meeting(4, devil, seed); int pulls = 0;
                for (int k = 0; k < LiveManon.Orders; k++)
                {
                    g.Input(devil, Tap(LiveManon.Pull)); Assert.Equal(pulls, g.ViewFor(0).manon.pulls); while (g.Phase != 1) g.Step(Tick);   // l'enseigne tourne : la corde ne tire sur rien
                    int letter = g.Letter; foreach (int s in Enumerable.Range(0, 4).Where(s => s != devil)) { g.Input(s, Tap(LiveManon.Pull)); ManonV m = g.ViewFor(s).manon; Assert.Equal((-1, false), (m.rope, m.ready)); }
                    Assert.Equal(letter, g.Letter); Assert.Equal((3 - pulls, pulls < 3), (g.ViewFor(devil).manon.rope, g.ViewFor(devil).manon.ready));
                    g.Input(devil, Tap(LiveManon.Pull)); if (pulls < 3) { pulls++; Assert.NotEqual(letter, g.Letter); letter = g.Letter; Assert.True(g.ViewFor(0).manon.left >= LiveManon.Again - 0.01f); }
                    g.Input(devil, Tap(LiveManon.Pull)); Assert.Equal(letter, g.Letter); Assert.False(g.ViewFor(devil).manon.ready); Assert.Equal(pulls, g.ViewFor((devil + 1) % 4).manon.pulls); while (g.Phase == 1) g.Step(Tick);
                }
                Assert.Equal((3, 3), (pulls, g.Result.M >> 12));
            }
        }

        [Fact]
        public void Manon_crier_se_voit_et_ne_change_rien()
        {
            LiveManon g = Meeting(4, 3, 6);
            for (int k = 0; k < LiveManon.Orders; k++)
            {
                Run(g, 0.2f); int letter = g.Letter, phase = g.Phase; g.Input(k % 4, new LiveInput(600f, 600f, false, LiveManon.Cry)); LiveBarkV b = g.ViewFor(0).barks.Single(x => x.seat == k % 4); Assert.Equal(LiveManon.Shout, b.text);
                Assert.Equal((letter, phase, 0), (g.Letter, g.Phase, g.Did(k % 4))); Order(g, _ => true); Assert.Equal(k + 1, g.Good); while (g.Phase == 2 && !g.Over) g.Step(Tick);
            }
            Assert.Equal((10, 0), (g.Result.N, g.Result.M));
        }

        [Fact]
        public void Manon_le_mouton_noir_n_obeit_qu_a_M_et_le_troupeau_se_fait_tondre_a_chaque_W()
        {
            for (ulong seed = 1; seed <= 12; seed++)
            {
                LiveManon g = Meeting(3 + (int)(seed % 2), -1, seed); int shorn = 0;
                for (int k = 0; k < LiveManon.Orders; k++)
                {
                    while (g.Phase != 1) { Assert.Equal(g.Phase == 2 && g.Letter == LiveManon.LetterM ? 1 : 0, g.ViewFor(0).manon.black); g.Step(Tick); }
                    while (g.Phase == 1) { if (g.Letter == LiveManon.LetterW) Assert.Equal(0, g.ViewFor(0).manon.black); g.Step(Tick); }
                    if (g.Letter == LiveManon.LetterW) shorn++; Assert.Equal(shorn, g.ViewFor(0).manon.shorn);
                }
                Assert.InRange(shorn, 3, 4);
            }
        }

        [Fact]
        public void Manon_les_moutons_prennent_le_premier_coup_de_chacun_pendant_trois_combats()
        {
            ArcanaGame g = Open("manon", true); Ready(g); Assert.Equal(0, g.ViewFor(0).sheep); Assert.True(g.LiveEnd("2,8," + (3 << 6 | 1 << 9 | 2 << 12))); Assert.Equal(3, g.ViewFor(0).sheep);
            NoticeV note = g.ViewFor(0).notice; Assert.Equal(new[] { "8 ordres sur 10", "Des moutons vous suivent", g.Run.Party[2].Name, "2 fois" }, note.tiles.Select(t => t.big)); Assert.Equal("3 erreurs.", note.tiles[2].text);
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
