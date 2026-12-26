using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Le Chef de l'étage (essai demandé par Loïc le 13 décembre au soir) : un Chef élu pour tout l'étage, la règle dite avant la première
    /// élection, deux Conclaves par étage où l'on revote, le Chef trop lent remplacé par une élection, et Napoléon qui vend la place à la Suite
    /// présidentielle du Carole Hotel. Règles : ArcanaGame.Chief.cs et ArcanaGame.Suite.cs.
    /// Même collection que GridFlowTests (les robots de la carte partagent ArcanaGame.BotsSabotage).
    [Collection("Robots de la carte")]
    public class ChefTests
    {
        /// Une partie à quatre, la règle du Chef lue, et « chief » élu Chef de l'étage (la boule l'attend).
        internal static ArcanaGame WithChief(ulong seed = 41, int chief = 2, FlowOptions opt = null, bool softBlows = false)
        {
            ArcanaGame g = GridFlowTests.NewGame(seed, opt, 4, true, softBlows);
            Assert.Equal(FlowPhase.Election, g.Phase);
            for (int s = 0; s < 4; s++) Assert.True(g.Apply(FlowIntent.Of(s, IntentKind.Elect, s == chief ? (chief + 1) % 4 : chief)));
            Assert.Equal(chief, g.Grid.Chief);
            Assert.Equal(FlowPhase.Lantern, g.Phase);
            return g;
        }

        /// Le Chef lit la boule et donne un nombre : la table vote sa direction.
        private static void ReadBall(ArcanaGame g, int say = 3)
        {
            Assert.True(g.Apply(FlowIntent.Of(g.Grid.Chief, IntentKind.MapAck)));
            Assert.True(g.Apply(FlowIntent.Of(g.Grid.Chief, IntentKind.Announce, say)));
            Assert.Equal(FlowPhase.GrandMap, g.Phase);
        }

        /// Fait d'une case voisine un Conclave et y mène la table. Rend la direction prise.
        private static int EnterConclave(ArcanaGame g)
        {
            GrandMap m = g.Grid;
            int d = Enumerable.Range(0, 4).First(x => m.Toward(x) != null && m.Toward(x) != m.Door && !m.Toward(x).Done);
            MapCase c = m.Toward(d);
            c.Kind = CaseKind.Conclave; c.Seen = true; c.Rigged = false; c.Mask = CaseKind.Hidden; c.Encounter = null;
            g.Drain();
            GridFlowTests.Walk(g, d);
            Assert.Same(c, m.Pos);
            return d;
        }

        /// Loïc, 22 décembre : « préciser au début que le traître peut donner de fausses pistes ».
        [Fact]
        public void La_partie_s_ouvre_sur_l_avis_que_les_pistes_de_la_Taupe_peuvent_etre_fausses()
        {
            ArcanaGame g = GridFlowTests.NewGame(41, null, 4, skipChief: false, skipMole: false);
            Assert.Equal(FlowPhase.MapInfo, g.Phase);
            Assert.Contains(g.Drain(), e => e.kind == "voix_off" && e.key == "taupe_explique");
            for (int i = 0; i < 4; i++)
            {
                GridV v = g.ViewFor(i).grid;            // le même avis pour tous, possédé compris : il ne trahit personne
                Assert.Equal(ArcanaGame.MoleTitle, v.title);
                Assert.Equal(ArcanaGame.MoleRules, v.lines);
            }
            string all = string.Join(" ", ArcanaGame.MoleRules);
            Assert.Contains("fausse piste", all);
            Assert.Contains("une fois par étage", all);
            Assert.Contains("la Taupe", all);
            for (int i = 0; i < 4; i++) Assert.True(g.Apply(FlowIntent.Of(i, IntentKind.MapAck)));
            Assert.Equal("Le Chef de l'étage", g.ViewFor(0).grid.title);   // puis le Chef, puis l'élection
            for (int i = 0; i < 4; i++) Assert.True(g.Apply(FlowIntent.Of(i, IntentKind.MapAck)));
            Assert.Equal(FlowPhase.Election, g.Phase);

            // à deux, il n'y a pas de pistes : pas d'avis
            ArcanaGame two = GridFlowTests.NewGame(41, null, 2, skipChief: false, skipMole: false);
            Assert.NotEqual(ArcanaGame.MoleTitle, two.ViewFor(0).grid.title);
        }

        [Fact]
        public void Avant_la_premiere_election_toute_la_table_lit_que_le_Chef_est_elu_pour_tout_l_etage()
        {
            ArcanaGame g = GridFlowTests.NewGame(41, null, 4, skipChief: false);
            Assert.Equal(FlowPhase.MapInfo, g.Phase);
            List<FlowEvent> ev = g.Drain();
            Assert.Contains(ev, e => e.kind == "voix_off" && e.key == "chef_explique");
            for (int i = 0; i < 4; i++)
            {
                GridV v = g.ViewFor(i).grid;
                Assert.True(v.chiefPerFloor);
                Assert.Equal("Le Chef de l'étage", v.title);
                Assert.Equal(g.ChiefRulesNow, v.lines);
            }
            string all = string.Join(" ", g.ChiefRulesNow);
            // les mots de Loïc : pour tout l'étage, quelqu'un de confiance, lui seul voit les cases autour et donne le nombre de pas
            Assert.Contains("pour tout l'étage", all);
            Assert.Contains("confiance", all);
            Assert.Contains("Lui seul voit les cases autour", all);
            Assert.Contains("nombre de pas", all);
            // 19 décembre : plus de Conclave ; Napoléon vend la place pour toute la partie
            Assert.Contains("Un Conclave par étage", all);
            Assert.Contains("Napoléon", all);
            Assert.Contains("pour toute la partie", all);
            // 26 décembre : deux phrases courtes dans cette case ; un Chef trop lent, l'écran de la boule le dit sous le décompte
            Assert.True(ArcanaGame.ChiefRulesLife.Length <= 110, ArcanaGame.ChiefRulesLife);
            Assert.Contains("Conclaves", string.Join(" ", ArcanaGame.ChiefRules));   // l'ancien avis, pour une partie réglée avec des Conclaves
            for (int i = 0; i < 4; i++) Assert.True(g.Apply(FlowIntent.Of(i, IntentKind.MapAck)));
            Assert.Equal(FlowPhase.Election, g.Phase);
            Assert.Contains(g.Drain(), e => e.kind == "election" && e.text.Contains("Chef de l'étage") && e.text.Contains("jusqu'à la Porte"));
        }

        [Fact]
        public void Le_Chef_reste_pour_tout_l_etage_et_le_suivant_en_elit_un_autre()
        {
            FlowOptions o = FlowOptions.GrandMap();
            o.Map.Conclaves = 0; o.Map.Contest = false;   // rien pour le faire tomber : il doit tenir tout l'étage
            Assert.Equal(GrandMapRules.FloorMandate, o.Map.ForFloor(0).Mandate);
            int reached = 0;
            for (ulong seed = 41; seed <= 46; seed++)
            {
                ArcanaGame g = WithChief(seed, 2, o, softBlows: true);
                GrandMap first = g.Grid;
                bool ok = GridFlowTests.Play(g, seed, x => x.Grid.Floor >= 1 && x.Phase == FlowPhase.Election,
                    x => { if (x.Grid.Floor == 0) Assert.Equal(2, x.Grid.Chief); });
                if (!ok) continue;
                reached++;
                Assert.Equal(1, g.Grid.Elections);                 // une seule élection à tout le premier étage, Porte qui bouge comprise
                Assert.Equal(2, g.ViewFor(0).grid.outgoing);       // le Chef de l'étage d'avant n'est pas rééligible tout de suite
                Assert.False(g.ViewFor(0).grid.conclave);
                Assert.NotEqual(FlowPhase.MapInfo, g.Phase);       // la règle n'est dite qu'une fois
                Assert.Contains(g.Drain(), e => e.kind == "election" && e.text.StartsWith("Nouvel étage"));
                // il ne peut pas être réélu, mais il vote (l'écran disait « ne vote pas » pendant que toute la table l'attendait)
                Assert.False(g.ViewFor(0).grid.outgoingMute);
                Assert.True(g.Apply(FlowIntent.Of(2, IntentKind.Elect, 1)));
            }
            Assert.True(reached >= 2, "Seulement " + reached + " parties arrivées au 2e étage.");
        }

        [Fact]
        public void Une_Porte_qui_bouge_ne_fait_plus_elire_personne_le_Chef_relit_la_boule()
        {
            ArcanaGame g = WithChief();
            ReadBall(g);
            GrandMap m = g.Grid;
            Assert.True(m.JumpDoor());
            Assert.False(m.NeedsElection);
            m.MoveDoor();
            Assert.False(m.NeedsElection);
            Assert.Equal(2, m.Chief);
            // sans Chef par étage : on élit, comme avant
            var old = new GrandMap(new Rng(3));
            old.Appoint(1);
            Assert.True(old.JumpDoor());
            Assert.True(old.NeedsElection);
            Assert.Equal("Le Chef relira la boule.", ArcanaGame.ChiefAfterDoor(true));
            Assert.Equal("On élit un nouveau Chef.", ArcanaGame.ChiefAfterDoor(false));
            Assert.Contains("relire la boule", ArcanaGame.DoorMoveText(true));
            Assert.Contains("on élit un nouveau Chef", ArcanaGame.DoorMoveText(false));
        }

        [Fact]
        public void Deux_Conclaves_par_etage_vus_de_toute_la_table()
        {
            // 19 décembre : la partie du jeu n'a plus de Conclave (les Curiosités les remplacent, CuriositesTests) ; la règle reste, réglable
            Assert.Equal(1, FlowOptions.GrandMap().Map.Conclaves);
            FlowOptions withConclaves = FlowOptions.GrandMap();
            withConclaves.Map.Conclaves = 2; withConclaves.Map.Curios = 0;
            GrandMapRules k = withConclaves.Map;
            Assert.True(k.ChiefPerFloor);
            for (ulong seed = 1; seed <= 30; seed++)
                for (int f = 0; f < k.Floors; f++)
                {
                    var m = new GrandMap(new Rng(seed), k.ForFloor(f), 1);
                    List<MapCase> cc = m.Cases.Where(c => c.Kind == CaseKind.Conclave).ToList();
                    Assert.Equal(2, cc.Count);
                    MapCase start = m.Pos;
                    Assert.All(cc, c =>
                    {
                        Assert.True(c.Seen);   // Loïc, 19 décembre : « finalement je veux que les conclaves soient visibles par tous »
                        Assert.False(c.Done);
                        Assert.True(GrandMap.Dist(c, start) >= 2);
                        Assert.True(GrandMap.Dist(c, m.Door) >= 2);
                    });
                    Assert.True(GrandMap.Dist(cc[0], cc[1]) >= 2);
                }
            // la carte seule (les essais de GrandMapTests) : pas de Conclave, l'ancien mandat
            var plain = new GrandMap(new Rng(5));
            Assert.DoesNotContain(plain.Cases, c => c.Kind == CaseKind.Conclave);
            Assert.Equal(3, plain.K.Mandate);
            // dans une partie : chacun voit les Conclaves de loin, le possédé aussi
            ArcanaGame g = WithChief(41, 2, withConclaves);
            int poss = g.Run.Possessed, loyal = (poss + 1) % 4;
            Assert.Equal(2, g.ViewFor(loyal).grid.cases.Count(c => c.kind == (int)CaseKind.Conclave));
            Assert.Equal(2, g.ViewFor(poss).grid.cases.Count(c => c.kind == (int)CaseKind.Conclave));
        }

        [Fact]
        public void Au_Conclave_on_revote_et_le_Chef_reste_s_il_n_est_pas_battu()
        {
            ArcanaGame g = WithChief();
            ReadBall(g);
            EnterConclave(g);
            Assert.Equal(FlowPhase.Election, g.Phase);
            GridV v = g.ViewFor(0).grid;
            Assert.True(v.conclave);
            Assert.Equal(-1, v.outgoing);                         // le Chef en place est rééligible
            Assert.False(v.outgoingMute);
            Assert.Contains(g.Drain(), e => e.kind == "conclave" && e.text.Contains("J3"));
            Assert.False(g.Apply(FlowIntent.Of(2, IntentKind.Elect, 2)));   // pas pour soi
            Assert.True(g.Apply(FlowIntent.Of(0, IntentKind.Elect, 2)));    // le garder
            Assert.True(g.Apply(FlowIntent.Of(1, IntentKind.Elect, 3)));
            Assert.True(g.Apply(FlowIntent.Of(3, IntentKind.Elect, 1)));
            Assert.True(g.Apply(FlowIntent.Of(2, IntentKind.Elect, -1)));
            // une voix chacun : à égalité, il reste
            Assert.Equal(2, g.Grid.Chief);
            Assert.Equal((1, 0), (g.Conclaves, g.ConclaveFalls));
            List<FlowEvent> ev = g.Drain();
            Assert.Contains(ev, e => e.vis == 0 && e.text.Contains("J3 reste Chef de l'étage"));
            Assert.Contains(ev, e => e.vis == 0 && e.text.Contains("J1 : J3") && e.text.Contains("J3 : blanc"));   // qui a voté pour qui, en clair
            // la case est faite, et le Chef lit la boule à cette case
            Assert.True(g.Grid.Pos.Done);
            Assert.Equal(FlowPhase.Lantern, g.Phase);
            Assert.True(g.ViewFor(2).grid.ballReady);
        }

        [Fact]
        public void Au_Conclave_le_Chef_tombe_si_la_table_s_accorde_sur_un_autre()
        {
            ArcanaGame g = WithChief();
            ReadBall(g);
            EnterConclave(g);
            Assert.True(g.Apply(FlowIntent.Of(0, IntentKind.Elect, 3)));
            Assert.True(g.Apply(FlowIntent.Of(1, IntentKind.Elect, 3)));
            Assert.True(g.Apply(FlowIntent.Of(3, IntentKind.Elect, 1)));
            Assert.True(g.Apply(FlowIntent.Of(2, IntentKind.Elect, -1)));
            Assert.Equal(3, g.Grid.Chief);
            Assert.Equal(3, g.ViewFor(0).chief);
            Assert.Equal((1, 1), (g.Conclaves, g.ConclaveFalls));
            Assert.Contains(g.Drain(), e => e.vis == 0 && e.text.Contains("J3 tombe") && e.text.Contains("J4 est Chef de l'étage"));
            Assert.Equal(FlowPhase.Lantern, g.Phase);
            Assert.True(g.ViewFor(3).grid.ballReady); Assert.False(g.ViewFor(2).grid.ballReady);
        }

        [Fact]
        public void Le_recompte_du_Conclave_garde_le_Chef_a_egalite_et_sans_voix()
        {
            var m = new GrandMap(new Rng(1));
            m.Appoint(0);
            Assert.Equal(0, m.Recount(new[] { -1, 0, 2, 1 }));      // 0, 1, 2 : une voix chacun, il reste
            Assert.Equal(0, m.Recount(new[] { -1, -1, -1, -1 }));   // personne : il reste
            Assert.Equal(0, m.Elections);
            Assert.Equal(2, m.Recount(new[] { 2, 2, 0, 2 }));       // 2 a trois voix : il prend la place
            Assert.Equal(1, m.Elections);
            Assert.Equal(0, m.Recount(new[] { 1, 0, 2, 0 }));       // 0 a deux voix ; le vote de 2 pour lui-même ne compte pas : 2 tombe
            Assert.Equal(2, m.Elections);
        }

        [Fact]
        public void Le_Chef_trop_lent_a_donner_le_nombre_de_pas_est_remplace_par_une_election()
        {
            ArcanaGame g = WithChief();
            Assert.True(g.Apply(FlowIntent.Of(2, IntentKind.MapAck)));   // il lit la boule…
            string key = g.BallWaitKey;
            Assert.NotNull(key);
            Assert.EndsWith(":annonce", key);
            Assert.Equal(ArcanaGame.AnnounceSeconds, g.BallWaitSeconds);
            GridV v = g.ViewFor(0).grid;
            Assert.True(v.announceWaiting); Assert.False(v.ballWaiting);
            Assert.Equal(ArcanaGame.AnnounceSeconds, v.waitSeconds);
            g.Drain();
            Assert.True(g.BallTimeout());                                 // … et ne dit rien
            Assert.Equal(FlowPhase.Election, g.Phase);
            Assert.Equal((0, 1), (g.ChiefTimeouts, g.AnnounceTimeouts));
            Assert.Contains(g.Drain(), e => e.vis == 0 && e.text.Contains("n'a pas donné le nombre de pas à temps") && e.text.Contains("pour l'étage"));
            Assert.Equal(-1, g.ViewFor(2).grid.lantern);
            Assert.False(g.Apply(FlowIntent.Of(2, IntentKind.Elect, 0)));
            Assert.True(g.Apply(FlowIntent.Of(0, IntentKind.Elect, 3)));
            Assert.True(g.Apply(FlowIntent.Of(1, IntentKind.Elect, 3)));
            Assert.True(g.Apply(FlowIntent.Of(3, IntentKind.Elect, 0)));
            Assert.Equal(3, g.Grid.Chief);
            Assert.Equal(FlowPhase.Lantern, g.Phase);
            Assert.True(g.ViewFor(3).grid.ballReady);
        }

        [Fact]
        public void A_deux_le_Chef_trop_lent_passe_la_main_a_l_autre()
        {
            ArcanaGame g = GridFlowTests.NewGame(43, null, 2);
            Assert.Equal(FlowPhase.Election, g.Phase);
            Assert.True(g.Apply(FlowIntent.Of(0, IntentKind.Elect, 1)));
            Assert.True(g.Apply(FlowIntent.Of(1, IntentKind.Elect, 0)));
            int chief = g.Grid.Chief;
            Assert.True(g.BallTimeout());
            Assert.Equal(1 - chief, g.Grid.Chief);
            Assert.Equal(FlowPhase.Lantern, g.Phase);
            Assert.False(g.SuiteHere);
        }

        // ---------------------------------------------------------------- la Suite présidentielle

        /// Le Carole Hotel ouvert d'office, un Chef en place, chacun avec « gold » pièces.
        internal static ArcanaGame SuiteHotel(ulong seed = 41, int gold = 300, int chief = 2, FlowOptions opt = null, bool softBlows = false)
        {
            ArcanaGame g = WithChief(seed, chief, opt, softBlows);
            g.ForceHotel();
            Assert.Equal(FlowPhase.Hotel, g.Phase);
            foreach (HeroLoadout l in g.Run.Party) l.Gold = gold;
            g.Drain();
            return g;
        }

        internal static bool Buy(ArcanaGame g, int seat) => g.Apply(FlowIntent.Of(seat, IntentKind.SuiteBuy));

        [Fact]
        public void Napoleon_vend_la_place_de_Chef_et_toute_la_table_apprend_le_coup_d_Etat()
        {
            ArcanaGame g = SuiteHotel(gold: 300);
            Assert.True(g.SuiteHere);
            Assert.Equal(250, g.Suite.Price);
            int buyer = 0, other = 1;
            for (int i = 0; i < 4; i++)
            {
                SuiteV s = g.ViewFor(i).hotel.suite;
                Assert.True(s.open);
                Assert.Equal((250, 50, 2), (s.price, s.share, s.chief));
                Assert.Equal(i == 2, s.isChief);
                Assert.Equal(i != 2, s.canBuy);
                Assert.False(string.IsNullOrEmpty(s.line));
            }
            Assert.Contains("Tous les animaux sont égaux", g.ViewFor(buyer).hotel.suite.line);
            Assert.Contains("déjà Chef", g.ViewFor(2).hotel.suite.line);
            Assert.False(Buy(g, 2));                                     // le Chef n'achète pas sa propre place
            Assert.True(Buy(g, buyer));
            Assert.Equal(buyer, g.Grid.Chief);
            Assert.Equal(50, g.Run.Party[buyer].Gold);                  // 300 - 250
            Assert.Equal(350, g.Run.Party[2].Gold);                     // le parachute doré
            Assert.False(Buy(g, other));                                 // la place ne se vend qu'une fois
            Assert.True(g.ViewFor(buyer).hotel.suite.boughtHere);
            Assert.True(g.ViewFor(2).hotel.suite.deposedMe);
            Assert.True(g.ViewFor(other).hotel.suite.sold);
            Assert.Contains("Complet", g.ViewFor(other).hotel.suite.line);
            List<FlowEvent> ev = g.Drain();
            Assert.Contains(ev, e => e.vis == 1 && e.forPlayer == buyer && e.key == "suite_achat");
            Assert.Contains(ev, e => e.vis == 1 && e.forPlayer == 2 && e.key == "suite_dechu" && e.text.Contains("parachute doré"));
            Assert.DoesNotContain(ev, e => e.vis == 0);                  // personne d'autre ne le sait encore
            Assert.Equal(1, g.SuiteSales);
            Assert.Equal(new[] { 0 }, g.SuiteSaleFloors);
            // en revenant sur la carte : l'avis « Coup d'État », pour tous, avec le nom de l'acheteur
            for (int i = 0; i < 4; i++) Assert.True(g.Apply(FlowIntent.Of(i, IntentKind.HotelReady)));
            Assert.Equal(FlowPhase.MapInfo, g.Phase);
            GridV v = g.ViewFor(other).grid;
            Assert.Equal("Coup d'État", v.title);
            Assert.Contains(v.lines, l => l.Contains("J1") && l.Contains("250 pièces") && l.Contains("Napoléon"));
            Assert.Contains(v.lines, l => l.Contains("J3") && l.Contains("parachute doré"));
            for (int i = 0; i < 4; i++) Assert.True(g.Apply(FlowIntent.Of(i, IntentKind.MapAck)));
            Assert.NotEqual(FlowPhase.MapInfo, g.Phase);
            Assert.Equal(buyer, g.ViewFor(3).chief);
        }

        [Fact]
        public void Le_possede_aussi_peut_acheter_la_couronne_sans_que_personne_le_sache()
        {
            ArcanaGame g = SuiteHotel(gold: 300);
            int poss = g.Run.Possessed;
            if (poss == 2) { g = SuiteHotel(gold: 300, chief: (poss + 1) % 4); }
            int chief = g.Grid.Chief;
            Assert.NotEqual(poss, chief);
            Assert.True(Buy(g, poss));
            Assert.Equal(poss, g.Grid.Chief);
            Assert.Equal(1, g.SuitePossessedBuys);
            for (int i = 0; i < 4; i++) Assert.True(g.Apply(FlowIntent.Of(i, IntentKind.HotelReady)));
            Assert.Equal("Coup d'État", g.ViewFor(chief).grid.title);
            Assert.DoesNotContain(g.ViewFor(chief).grid.lines, l => l.Contains("possédé"));
        }

        [Fact]
        public void Sans_les_pieces_ou_sans_Chef_par_etage_pas_de_couronne()
        {
            ArcanaGame g = SuiteHotel(gold: 249);
            SuiteV s = g.ViewFor(0).hotel.suite;
            Assert.Equal(1, s.missing);
            Assert.False(s.canBuy);
            Assert.Contains("Manchot", s.line);
            Assert.False(Buy(g, 0));
            Assert.Equal(2, g.Grid.Chief);
            // l'ancien Chef (élu tous les Mandate pas) : pas de Suite présidentielle
            FlowOptions o = FlowOptions.GrandMap();
            o.Map.ChiefPerFloor = false;
            ArcanaGame h = SuiteHotel(gold: 300, opt: o);
            Assert.False(h.SuiteHere);
            Assert.False(h.ViewFor(0).hotel.suite.open);
            Assert.False(Buy(h, 0));
            // fermée par le réglage
            ArcanaGame k = SuiteHotel(gold: 300);
            k.Suite.Open = false;
            Assert.False(Buy(k, 0));
            // les robots n'achètent jamais en partie
            Assert.False(FlowBot.SuiteBuyers);
        }
    }
}
