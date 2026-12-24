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

        [Theory]
        [MemberData(nameof(All))]
        public void Trois_issues_trois_comptes_rendus_courts(string id)
        {
            foreach (int level in new[] { 0, 1, 2 })
            {
                ArcanaGame g = Open(id, true); Ready(g);
                int cards = g.Run.Party.Sum(l => l.Deck.Count), n = id == "garde" ? (level == 0 ? 3 : 2 - level) : level == 2 ? 6 : level == 1 ? 4 : 2;
                Assert.True(g.LiveEnd(level + "," + n + ",5"));
                NoticeV note = g.ViewFor(0).notice;
                Assert.InRange(note.tiles.Count, 1, 6);
                Assert.All(note.tiles, t => { Assert.True(t.big.Length <= ArcanaGame.TileBigMax, t.big); Assert.True(t.text.Length <= ArcanaGame.TileTextMax, t.text); });
                Assert.All(note.lines, t => Assert.True(t.Length <= 105, t));
                if (level == 0) { Assert.All(g.Run.Party, l => Assert.True(l.Hp < 40)); Assert.All(g.Run.Party, l => Assert.True(l.Gold == 100)); }
                if (level == 1) Assert.All(g.Run.Party, l => Assert.True(l.Gold > 100));
                if (level == 2 && id == "ouija") Assert.Equal(cards + 4, g.Run.Party.Sum(l => l.Deck.Count));
                if (level == 2 && id == "statue") Assert.Equal(FlowPhase.Event, g.Phase);   // le coffre de reliques
                if (level == 2 && id == "garde") Assert.All(g.Run.Party, l => Assert.Equal(150, l.Gold));
            }
        }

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

        [Fact]
        public void Le_tirage_un_par_etage_au_plus_jamais_deux_fois_le_meme()
        {
            int games = 0, live = 0;
            for (ulong seed = 1; seed <= 24; seed++)
            {
                ArcanaGame g = GridFlowTests.NewGame(seed, softBlows: true);
                var rng = new Rng(seed); var floors = new List<int>();
                int before = 0;
                for (int k = 0; k < 60000 && g.Phase != FlowPhase.Over; k++)
                {
                    int p = k % 4;
                    if (!g.BotStep(p, rng)) { FlowIntent it = FlowBot.Act(g.ViewFor(p), rng); if (it != null) g.Apply(it); }
                    if (g.LivePlayed.Count > before) { before = g.LivePlayed.Count; floors.Add(g.Grid.Floor); }
                }
                Assert.Equal(floors.Count, floors.Distinct().Count());
                Assert.Equal(g.LivePlayed.Count, g.LivePlayed.Select(x => x.Key).Distinct().Count());
                games++; live += g.LivePlayed.Count;
            }
            Assert.InRange(live / (double)games, 0.5, 2.5);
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
        [MemberData(nameof(All))]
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
    }
}
