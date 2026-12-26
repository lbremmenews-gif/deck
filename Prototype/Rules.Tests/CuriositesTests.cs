using System.Collections.Generic;
using System.Linq;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Demande de Loïc du 19 décembre 2026 : « quand on achète la place de chef, c'est pour toute la partie », « que toutes les cases
    /// conclaves soient remplacées par d'autres événements aléatoires très cool », et « que celui qui achète le fait d'être chef auprès de
    /// Napoléon ait ce genre de chapeau-là de Napoléon sur sa tête, comme tu l'as fait pour le Fez ».
    /// Règles : ArcanaGame.Suite.cs (Chef à vie, bicorne), ArcanaGame.Curios.cs (les Curiosités), ArcanaContent.cs (les six événements).
    [Collection("Robots de la carte")]
    public class CuriositesTests
    {
        private static readonly ArcanaCatalog Cat = ArcanaContent.Build();
        private static readonly string[] Four = { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent };

        private static ArcanaRun Run(int possessed = 1, ulong seed = 5)
        {
            var run = new ArcanaRun(Cat, new Rng(seed));
            foreach (string c in Four) run.AddPlayer(c);
            if (possessed >= 0) run.SetPossessed(possessed);
            foreach (HeroLoadout l in run.Party) { l.Hp = 30; l.Gold = 0; }
            return run;
        }

        private static EventOutcome Play(ArcanaRun run, string id, int[] ballots, bool spoil = false, bool extra = false)
        {
            VoteEvent ev = Cat.Events[id];
            VoteSession v = run.OpenVote(ev);
            if (spoil) v.SetSpoil(run.Possessed, true);
            if (extra) Assert.True(v.CastExtra(run.Possessed, ev.ExtraCountsAs));
            for (int i = 0; i < ballots.Length; i++) Assert.True(v.Cast(i, ballots[i]));
            return run.ResolveEvent(ev, v);
        }

        // ---------------------------------------------------------------- le Chef à vie et son bicorne

        [Fact]
        public void La_place_achetee_a_Napoleon_vaut_pour_toute_la_partie_et_l_acheteur_porte_le_bicorne()
        {
            ArcanaGame g = ChefTests.SuiteHotel(gold: 300);
            Assert.True(g.Suite.ForLife);
            Assert.Equal(-1, g.ChiefForLife);
            for (int i = 0; i < 4; i++)
            {
                FlowView v = g.ViewFor(i);
                Assert.Equal(-1, v.bicorne);
                Assert.DoesNotContain(v.seats, s => s.bicorne);
                Assert.True(v.hotel.suite.forLife);
                Assert.Equal(-1, v.hotel.suite.lifeChief);
            }
            Assert.Contains("Chef à vie", g.ViewFor(0).hotel.suite.line);
            Assert.Contains("bicorne", g.ViewFor(0).hotel.suite.line);
            Assert.True(ChefTests.Buy(g, 0));
            Assert.Equal(0, g.ChiefForLife);
            Assert.Equal(0, g.Grid.Chief);
            // tout le monde voit le bicorne sur sa tête, tout de suite, le possédé comme les autres
            for (int i = 0; i < 4; i++)
            {
                FlowView v = g.ViewFor(i);
                Assert.Equal(0, v.bicorne);
                Assert.Equal(new[] { 0 }, v.seats.Where(s => s.bicorne).Select(s => s.player));
                Assert.Equal(0, v.hotel.suite.lifeChief);
            }
            Assert.Contains(g.Drain(), e => e.vis == 1 && e.forPlayer == 0 && e.key == "suite_achat" && e.text.Contains("bicorne") && e.text.Contains("Chef à vie"));
            Assert.Contains("bicorne", g.ViewFor(0).hotel.suite.line);
            Assert.Contains("Complet", g.ViewFor(1).hotel.suite.line);
            // l'avis : Chef à vie, plus d'élection
            for (int i = 0; i < 4; i++) Assert.True(g.Apply(FlowIntent.Of(i, IntentKind.HotelReady)));
            GridV gv = g.ViewFor(3).grid;
            Assert.Equal("Coup d'État", gv.title);
            Assert.Contains(gv.lines, l => l.Contains("J1") && l.Contains("bicorne") && l.Contains("Chef à vie"));
            Assert.Contains(gv.lines, l => l.Contains("plus d'élection") && l.Contains("J3") && l.Contains("parachute doré"));
            for (int i = 0; i < 4; i++) Assert.True(g.Apply(FlowIntent.Of(i, IntentKind.MapAck)));
            Assert.True(g.ViewFor(2).grid.chiefForLife);
            // au passage suivant à l'hôtel : Napoléon n'a plus rien à vendre, même à qui a de quoi
            g.ForceHotel();
            foreach (HeroLoadout l in g.Run.Party) l.Gold = 999;
            for (int i = 1; i < 4; i++)
            {
                SuiteV s = g.ViewFor(i).hotel.suite;
                Assert.True(s.open);
                Assert.True(s.sold);
                Assert.False(s.canBuy);
                Assert.Contains("Complet", s.line);
                Assert.False(ChefTests.Buy(g, i));
            }
            Assert.Contains("Sire", g.ViewFor(0).hotel.suite.line);
            Assert.Equal(1, g.SuiteSales);
            Assert.Equal(0, g.Grid.Chief);
        }

        [Fact]
        public void Le_Chef_a_vie_le_reste_aux_etages_suivants_sans_election()
        {
            int reached = 0;
            for (ulong seed = 41; seed <= 48 && reached < 2; seed++)
            {
                ArcanaGame g = ChefTests.SuiteHotel(seed, 300, 2, null, softBlows: true);
                Assert.True(ChefTests.Buy(g, 0));
                int elections = g.Grid.Elections;
                bool ok = GridFlowTests.Play(g, seed, x => x.Grid.Floor >= 1 && x.Phase == FlowPhase.GrandMap,
                    x => { Assert.Equal(0, x.Grid.Chief); Assert.NotEqual(FlowPhase.Election, x.Phase); });
                if (!ok || g.Phase == FlowPhase.Over) continue;
                reached++;
                Assert.Equal(0, g.Grid.Chief);
                Assert.Equal(elections, g.Grid.Elections);
                Assert.Equal(0, g.ViewFor(1).bicorne);
                Assert.True(g.ViewFor(1).grid.chiefForLife);
                Assert.DoesNotContain(g.Grid.Cases, c => c.Kind == CaseKind.Conclave);   // ni Conclave à l'étage suivant
            }
            Assert.True(reached >= 1, "Aucune partie arrivée au 2e étage.");
        }

        [Fact]
        public void Un_Chef_a_vie_trop_lent_ne_tombe_pas_la_boule_parle_a_sa_place_et_dit_vrai()
        {
            ArcanaGame g = ChefTests.SuiteHotel(gold: 300);
            Assert.True(ChefTests.Buy(g, 0));
            for (int i = 0; i < 4; i++) Assert.True(g.Apply(FlowIntent.Of(i, IntentKind.HotelReady)));
            for (int i = 0; i < 4; i++) Assert.True(g.Apply(FlowIntent.Of(i, IntentKind.MapAck)));
            // un pas plus loin (une case déjà faite) : le Chef à vie doit lire la boule
            Assert.Equal(FlowPhase.GrandMap, g.Phase);
            {
                GrandMap m = g.Grid;
                int d = Enumerable.Range(0, 4).First(x => m.Toward(x) != null && m.Toward(x) != m.Door);
                m.Toward(d).Done = true; m.Toward(d).Rigged = false;
                GridFlowTests.Walk(g, d);
            }
            Assert.Equal(FlowPhase.Lantern, g.Phase);
            g.Drain();
            int before = g.Grid.Announces.Count, truth = g.Grid.DoorDistance;
            Assert.NotNull(g.BallWaitKey);
            Assert.True(g.BallTimeout());
            Assert.Equal(0, g.Grid.Chief);                 // il reste Chef
            Assert.Equal(FlowPhase.GrandMap, g.Phase);     // pas d'élection : la table choisit sa direction
            Assert.Equal(before + 1, g.Grid.Announces.Count);
            MapAnnounce a = g.Grid.Announces[g.Grid.Announces.Count - 1];
            Assert.Equal((0, truth), (a.By, a.Val));
            Assert.Equal(1, g.LifeBallSpoke);
            Assert.Contains(g.Drain(), e => e.kind == "annonce" && e.key == "boule_parle" && e.text.Contains("Chef à vie") && e.text.Contains("la boule parle à sa place"));
            // un Chef élu, lui, tombe toujours
            ArcanaGame h = ChefTests.WithChief();
            Assert.True(h.BallTimeout());
            Assert.Equal(FlowPhase.Election, h.Phase);
        }

        [Fact]
        public void L_ancien_essai_reste_reglable_la_place_pour_l_etage_seulement()
        {
            ArcanaGame g = ChefTests.SuiteHotel(gold: 300);
            g.Suite.ForLife = false;
            Assert.True(ChefTests.Buy(g, 0));
            Assert.Equal(-1, g.ChiefForLife);
            Assert.Equal(-1, g.ViewFor(1).bicorne);
            Assert.Equal(0, g.Grid.Chief);
        }

        // ---------------------------------------------------------------- les Curiosités à la place des Conclaves

        [Fact]
        public void Un_Conclave_et_une_Curiosite_par_etage_la_Curiosite_cachee_comme_les_autres_mysteres()
        {
            GrandMapRules k = FlowOptions.GrandMap().Map;
            Assert.Equal((1, 1), (k.Conclaves, k.Curios));
            for (ulong seed = 1; seed <= 30; seed++)
                for (int f = 0; f < k.Floors; f++)
                {
                    var m = new GrandMap(new Rng(seed), k.ForFloor(f), 1);
                    Assert.Single(m.Cases, c => c.Kind == CaseKind.Conclave);
                    List<MapCase> cc = m.Cases.Where(c => c.Curio).ToList();
                    Assert.Single(cc);
                    Assert.All(cc, c =>
                    {
                        Assert.Equal(CaseKind.Event, c.Kind);
                        Assert.False(c.Seen);
                        Assert.True(GrandMap.Dist(c, m.Pos) >= 2);
                        Assert.True(GrandMap.Dist(c, m.Door) >= 2);
                    });
                }
            Assert.DoesNotContain(new GrandMap(new Rng(5)).Cases, c => c.Curio);   // la carte seule : rien
            // dans une partie, la vue ne distingue pas une Curiosité d'un autre mystère
            ArcanaGame g = ChefTests.WithChief();
            Assert.Single(g.ViewFor(g.Run.Possessed).grid.cases, c => c.kind == (int)CaseKind.Conclave);
        }

        /// Loïc, 19 décembre : « sauf quand quelqu'un achète le fait d'être chef auprès de Napoléon, là plus de conclave, plus de moyen
        /// de changer le chef ».
        [Fact]
        public void Napoleon_paye_plus_aucun_Conclave_a_cet_etage_ni_aux_suivants()
        {
            ArcanaGame g = ChefTests.SuiteHotel();
            Assert.Contains(g.Grid.Cases, c => c.Kind == CaseKind.Conclave);
            Assert.True(ChefTests.Buy(g, 0));
            Assert.DoesNotContain(g.Grid.Cases, c => c.Kind == CaseKind.Conclave);
            Assert.Equal(2, g.Grid.Cases.Count(c => c.Curio));
            Assert.All(g.Grid.Cases.Where(c => c.Curio), c => Assert.False(c.Seen));
            Assert.DoesNotContain(g.ViewFor(1).grid.cases, c => c.kind == (int)CaseKind.Conclave);
        }

        /// Fait d'une case voisine une Curiosité et y mène la table.
        private static void EnterCurio(ArcanaGame g)
        {
            if (g.Phase == FlowPhase.Lantern)
            {
                Assert.True(g.Apply(FlowIntent.Of(g.Grid.Chief, IntentKind.MapAck)));
                Assert.True(g.Apply(FlowIntent.Of(g.Grid.Chief, IntentKind.Announce, 3)));
            }
            Assert.Equal(FlowPhase.GrandMap, g.Phase);
            GrandMap m = g.Grid;
            int d = Enumerable.Range(0, 4).First(x => m.Toward(x) != null && m.Toward(x) != m.Door && !m.Toward(x).Done);
            MapCase c = m.Toward(d);
            c.Kind = CaseKind.Event; c.Curio = true; c.Seen = false; c.Rigged = false; c.Mask = CaseKind.Hidden; c.Encounter = null;
            GridFlowTests.Walk(g, d);
            Assert.Same(c, m.Pos);
        }

        [Fact]
        public void Une_Curiosite_joue_un_des_six_evenements_neufs_jamais_deux_fois_le_meme()
        {
            Assert.Equal(6, ArcanaGame.CurioIds.Length);
            Assert.All(ArcanaGame.CurioIds, id => Assert.True(Cat.Events.ContainsKey(id), id));
            var seen = new HashSet<string>();
            for (ulong seed = 41; seed <= 64; seed++)
            {
                ArcanaGame g = ChefTests.WithChief(seed);
                g.LiveK.Share = 100; g.LiveK.FirstStep = 0;   // même quand tous les autres mystères se jouent en mini-jeu, elle garde sa case
                EnterCurio(g);
                Assert.Equal(FlowPhase.Event, g.Phase);
                Assert.Contains(g.EventId, ArcanaGame.CurioIds);
                Assert.Equal(new[] { g.EventId }, g.CuriosSeen);
                seen.Add(g.EventId);
            }
            Assert.True(seen.Count >= 5, "Seulement " + seen.Count + " Curiosités différentes en 24 parties.");
        }

        [Fact]
        public void Les_Curiosites_ne_sortent_jamais_au_tirage_ordinaire_et_chacune_au_plus_une_fois_par_partie()
        {
            int total = 0, games = 0;
            for (ulong seed = 61; seed <= 84; seed++)   // une Curiosité par étage depuis le 19 décembre à 16 h 32 (deux avant)
            {
                ArcanaGame g = GridFlowTests.NewGame(seed, null, 4, true, softBlows: true);
                var ordinary = new List<string>();
                GridFlowTests.Play(g, seed, null, x =>
                {
                    string id = x.EventId;
                    if (id != null && ArcanaGame.IsCurio(id) && !x.Grid.Pos.Curio) ordinary.Add(id);
                });
                Assert.Empty(ordinary);
                Assert.Equal(g.CuriosSeen.Count, g.CuriosSeen.Distinct().Count());
                Assert.True(g.CuriosSeen.Count <= 6);
                total += g.CuriosSeen.Count; games++;
            }
            Assert.True(total >= games / 4, "Seulement " + total + " Curiosités en " + games + " parties.");
        }

        // ---------------------------------------------------------------- les six événements

        /// Tout ce que ce siège a pu lire du résultat : le compte rendu (ses lignes, et la carte du vote quand il y en a une).
        private static List<string> NoticeLines(ArcanaGame g, int seat)
        {
            NoticeV n = g.ViewFor(seat).notice;
            var all = new List<string>(n.lines);
            foreach (System.Reflection.FieldInfo f in typeof(NoticeV).GetFields())
            {
                object v = f.GetValue(n);
                if (v is string str) all.Add(str);
                else if (v is List<string> ls) all.AddRange(ls);
                else if (v != null && v.GetType().Namespace == typeof(NoticeV).Namespace && !(v is NoticeV))
                    foreach (System.Reflection.FieldInfo f2 in v.GetType().GetFields())
                    { object w = f2.GetValue(v); if (w is string s2) all.Add(s2); else if (w is List<string> l2) all.AddRange(l2); }
            }
            return all;
        }

        [Fact]
        public void Le_Karaoke_paie_toute_la_table_sauf_si_le_possede_chante_faux()
        {
            ArcanaRun run = Run(1, 9);
            Cat.Events["karaoke"].MishapPercent = 0;
            try
            {
                EventOutcome o = Play(run, "karaoke", new[] { 0, 0, 0, 1 });
                Assert.Equal(0, o.Designated);
                Assert.False(o.Spoiled);
                Assert.All(run.Party, l => Assert.Equal((38, 20), (l.Hp, l.Gold)));
                ArcanaRun bad = Run(1, 9);
                bad.Dime = 5;
                EventOutcome b = Play(bad, "karaoke", new[] { 1, 0, 1, 1 }, spoil: true);
                Assert.True(b.Spoiled);
                Assert.Equal(1, b.SpoiledBy);
                Assert.Equal(new[] { 22, 30, 22, 22 }, bad.Party.Select(l => l.Hp));
                // un loyal ne peut pas chanter faux exprès
                ArcanaRun loyal = Run(1, 9);
                loyal.Dime = 5;
                EventOutcome c = Play(loyal, "karaoke", new[] { 0, 0, 0, 1 }, spoil: true);
                Assert.False(c.Spoiled);
            }
            finally { Cat.Events["karaoke"].MishapPercent = 15; }
        }

        [Fact]
        public void Au_Loch_le_monstre_ouvre_un_coffre_et_la_buche_mord()
        {
            ArcanaRun run = Run();
            VoteEvent ev = Cat.Events["loch"];
            VoteSession v = run.OpenVote(ev);
            int good = run.VialGood;
            for (int i = 0; i < 4; i++) v.Cast(i, good);
            EventOutcome o = run.ResolveEvent(ev, v);
            Assert.False(o.Spoiled);
            Assert.NotNull(o.Chest);
            Assert.All(run.Party, l => Assert.Equal(30, l.Hp));
            ArcanaRun bad = Run();
            VoteSession w = bad.OpenVote(ev);
            int wrong = 1 - bad.VialGood;
            for (int i = 0; i < 4; i++) w.Cast(i, wrong);
            EventOutcome b = bad.ResolveEvent(ev, w);
            Assert.True(b.Spoiled);
            Assert.Null(b.Chest);
            Assert.All(bad.Party, l => Assert.Equal(22, l.Hp));
            Assert.Contains(b.Lines, l => l.Contains("La bonne était"));
        }

        [Fact]
        public void En_Finlande_personne_rembourse_la_table_lit_la_vraie_distance_de_la_Porte()
        {
            ArcanaRun run = Run();
            EventOutcome o = Play(run, "finlande", new[] { 0, 0, 0, 0 });
            Assert.True(o.DoorTruth);
            Assert.Contains("Tout le monde est monté à bord.", o.Lines);
            ArcanaRun one = Run();
            EventOutcome a = Play(one, "finlande", new[] { 0, 1, 0, 0 });
            Assert.False(a.DoorTruth);
            Assert.Equal(1, a.SpoiledBy);
            Assert.Equal(35, one.Party[1].Gold);
            Assert.Contains("Quelqu'un s'est fait rembourser.", a.Lines);
            ArcanaRun two = Run();
            EventOutcome b = Play(two, "finlande", new[] { 1, 1, 0, 0 });
            Assert.False(b.DoorTruth);
            Assert.Contains("2 billets ont été remboursés.", b.Lines);
            Assert.All(two.Party, l => Assert.Equal(26, l.Hp));
            Assert.DoesNotContain(a.Lines.Concat(b.Lines).Concat(o.Lines), l => l.Contains("enveloppe"));
        }

        [Fact]
        public void La_verite_de_la_Finlande_s_inscrit_sur_la_carte_pour_toute_la_table()
        {
            ArcanaGame g = ChefTests.WithChief();
            g.ForceEvent("finlande");
            int n = g.Grid.Announces.Count, truth = g.Grid.DoorDistance;
            for (int i = 0; i < 4; i++) Assert.True(g.Apply(FlowIntent.Of(i, IntentKind.VoteEvent, 0)));
            Assert.Equal(n + 1, g.Grid.Announces.Count);
            for (int i = 0; i < 4; i++)
            {
                GridAnnounceV a = g.ViewFor(i).grid.announces.Last();
                Assert.Equal((-1, truth, true), (a.by, a.val, a.sure));
            }
            Assert.Contains(NoticeLines(g, 0), l => l.Contains("La Porte de l'étage est à") && l.Contains("sûr"));
        }

        [Fact]
        public void La_pilule_rouge_montre_la_vraie_distance_a_celui_qui_la_prend_et_a_lui_seul()
        {
            ArcanaGame g = ChefTests.WithChief();
            g.ForceEvent("pilule");
            foreach (HeroLoadout l in g.Run.Party) l.Hp = 30;
            int n = g.Grid.Announces.Count, truth = g.Grid.DoorDistance;
            g.Drain();
            int[] picks = { 0, 1, 1, 0 };
            for (int i = 0; i < 4; i++) Assert.True(g.Apply(FlowIntent.Of(i, IntentKind.VoteEvent, picks[i])));
            Assert.Equal(new[] { 25, 38, 38, 25 }, g.Run.Party.Select(l => l.Hp));
            for (int i = 0; i < 4; i++)
            {
                List<GridAnnounceV> mine = g.ViewFor(i).grid.announces.Skip(n).ToList();
                if (picks[i] == 0) { Assert.Single(mine); Assert.Equal((-3, truth, true), (mine[0].by, mine[0].val, mine[0].sure)); }
                else Assert.Empty(mine);
            }
            List<FlowEvent> ev = g.Drain();
            Assert.Equal(new[] { 0, 3 }, ev.Where(e => e.key == "verite_porte").Select(e => e.forPlayer).OrderBy(x => x));
            Assert.All(ev.Where(e => e.key == "verite_porte"), e => Assert.Equal(1, e.vis));
            // la table ne lit que le compte
            Assert.Contains(NoticeLines(g, 1), l => l.Contains("« La pilule rouge » : 2."));
        }

        [Fact]
        public void Au_Bug_de_l_An_2000_le_bulletin_en_plus_du_possede_fait_sonner_minuit()
        {
            ArcanaRun run = Run(1);
            EventOutcome o = Play(run, "bug2000", new[] { 1, 1, 1, 1 });
            Assert.Equal(1, o.Winner);
            Assert.All(run.Party, l => Assert.Equal((30, 25), (l.Hp, l.Gold)));
            ArcanaRun bad = Run(1);
            EventOutcome b = Play(bad, "bug2000", new[] { 0, 1, 1, 0 }, extra: true);
            Assert.Equal(0, b.Winner);
            Assert.Equal(1, b.CardTier);
            Assert.All(bad.Party, l => Assert.Equal(20, l.Hp));   // 4 de minuit, 6 de l'horloge avancée
        }

        [Fact]
        public void A_la_Chasse_au_Dahu_le_sens_le_plus_nombreux_gagne_et_les_autres_devalent()
        {
            ArcanaRun run = Run(1);
            EventOutcome o = Play(run, "dahu", new[] { 1, 0, 1, 1 });
            Assert.Equal(1, o.Winner);
            Assert.Equal(1, o.SpoiledBy);
            Assert.Equal(new[] { 38, 24, 38, 38 }, run.Party.Select(l => l.Hp));
            Assert.Equal(new[] { 20, 0, 20, 20 }, run.Party.Select(l => l.Gold));
            Assert.Contains(o.Lines, l => l.StartsWith("Chasseurs : 1 pour « Par la gauche », 3 pour « Par la droite »."));
            Assert.Contains(o.Lines, l => l.Contains("Un chasseur parti à contresens dévale la pente : 6 PV de moins chacun."));
            ArcanaRun tie = Run(1);
            EventOutcome t = Play(tie, "dahu", new[] { 1, 0, 0, 1 });
            Assert.Contains(t.Lines, l => l.StartsWith("Égalité. Le dahu"));
            Assert.DoesNotContain(o.Lines.Concat(t.Lines), l => l.Contains("Société") || l.Contains("ignataire"));
        }
    }
}
