using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.Rules.Tests
{
    /// « Le Chef tranche », « Je conteste ! » et « L'enveloppe » (idées validées par Loïc le 13 décembre au soir : « aller met ça »), et les
    /// sabotages de la carte remis à côté des trois yeux (sa question du même soir : « il y a toujours les 4 sabotages du traître hein ? »).
    /// Règles : ArcanaGame.Tranche.cs, ArcanaGame.Envelope.cs, ArcanaGame.Map.cs (SabCoup). Même collection que GridFlowTests (robots de la carte).
    [Collection("Robots de la carte")]
    public class TrancheTests
    {
        /// Loïc, 18 décembre, en jouant la bêta 7 : « enlève le truc pour contester », « pour se déplacer ça doit rester au vote ».
        /// Les deux règles ne sont plus dans le jeu (FlowOptions.GrandMap) ; elles restent à l'essai ici, derrière leurs deux options.
        internal static FlowOptions Tranche()
        {
            FlowOptions o = FlowOptions.GrandMap();
            o.Map.ChiefDecides = true; o.Map.Contest = true;
            return o;
        }

        [Fact]
        public void Dans_le_jeu_la_direction_se_vote_et_personne_ne_conteste()
        {
            ArcanaGame g = ChiefRead(out int read, 41, FlowOptions.GrandMap());
            Assert.False(g.ChiefDecides);
            Assert.True(g.Apply(FlowIntent.Of(2, IntentKind.Announce, read)));
            Assert.Equal(FlowPhase.GrandMap, g.Phase);
            GridV v = g.ViewFor(0).grid;
            Assert.False(v.chiefDecides); Assert.False(v.contestOn); Assert.False(v.canContest);
            Assert.False(Contest(g, 0));
            Assert.Null(g.BallWaitKey);                                        // plus de décompte du Chef pour la direction
            int d = Enumerable.Range(0, 4).First(x => g.Grid.Toward(x) != null);
            MapCase from = g.Grid.Pos;
            Assert.True(g.Apply(FlowIntent.Of(2, IntentKind.MapMove, d)));     // le Chef vote comme les autres : seul, il ne fait pas avancer la table
            Assert.Same(from, g.Grid.Pos);
            for (int s = 0; s < 4; s++) if (s != 2) Assert.True(g.Apply(FlowIntent.Of(s, IntentKind.MapMove, d)));
            Assert.NotSame(from, g.Grid.Pos);
        }

        /// Une partie à quatre, J3 (siège 2) élu Chef de l'étage, la boule lue : rend ce qu'elle lui a montré.
        private static ArcanaGame ChiefRead(out int read, ulong seed = 41, FlowOptions opt = null)
        {
            ArcanaGame g = GridFlowTests.NewGame(seed, opt ?? Tranche());
            Assert.Equal(FlowPhase.Election, g.Phase);
            for (int s = 0; s < 4; s++) Assert.True(g.Apply(FlowIntent.Of(s, IntentKind.Elect, s == 2 ? 3 : 2)));
            Assert.Equal(2, g.Grid.Chief);
            Assert.True(g.Apply(FlowIntent.Of(2, IntentKind.MapAck)));
            read = g.ViewFor(2).grid.lantern;
            Assert.True(read >= 0);
            return g;
        }

        private static bool Contest(ArcanaGame g, int seat) => g.Apply(FlowIntent.Of(seat, IntentKind.Contest));

        [Fact]
        public void Le_Chef_tranche_seul_la_direction()
        {
            ArcanaGame g = ChiefRead(out int read);
            Assert.True(g.ChiefDecides);
            Assert.True(g.Apply(FlowIntent.Of(2, IntentKind.Announce, read)));
            Assert.Equal(FlowPhase.GrandMap, g.Phase);
            Assert.True(g.ViewFor(0).grid.chiefDecides);
            int d = Enumerable.Range(0, 4).First(x => g.Grid.Toward(x) != null);
            for (int s = 0; s < 4; s++) if (s != 2) Assert.False(g.Apply(FlowIntent.Of(s, IntentKind.MapMove, d)));   // pas de vote
            Assert.Equal(0, g.Grid.Steps);
            g.Drain();
            Assert.True(g.Apply(FlowIntent.Of(2, IntentKind.MapMove, d)));
            Assert.Equal(1, g.Grid.Steps);
            Assert.Contains(g.Drain(), e => e.vis == 0 && e.text.Contains("J3 tranche"));
        }

        [Fact]
        public void Le_Chef_trop_lent_a_choisir_la_direction_est_remplace()
        {
            ArcanaGame g = ChiefRead(out int read);
            Assert.True(g.Apply(FlowIntent.Of(2, IntentKind.Announce, read)));
            Assert.Equal(ArcanaGame.RouteSeconds, g.BallWaitSeconds);
            Assert.Equal(ArcanaGame.RouteSeconds, g.ViewFor(0).grid.waitSeconds);
            g.Drain();
            Assert.True(g.BallTimeout());
            Assert.Equal(FlowPhase.Election, g.Phase);
            Assert.Equal(2, g.ViewFor(0).grid.outgoing);
            Assert.Equal(1, g.RouteTimeouts);
            Assert.Contains(g.Drain(), e => e.vis == 0 && e.text.Contains("n'a pas choisi la direction à temps"));
        }

        [Fact]
        public void Je_conteste_un_Chef_qui_a_menti_le_fait_tomber()
        {
            ArcanaGame g = ChiefRead(out int read);
            Assert.False(Contest(g, 0));                                        // rien à contester avant l'annonce
            Assert.True(g.Apply(FlowIntent.Of(2, IntentKind.Announce, read + 2)));
            Assert.True(g.ViewFor(0).grid.canContest);
            Assert.False(g.ViewFor(2).grid.canContest);                          // pas le Chef lui-même
            Assert.False(Contest(g, 2));
            g.Drain();
            Assert.True(Contest(g, 0));
            Assert.Equal(FlowPhase.Election, g.Phase);                           // il tombe : on élit un autre Chef
            Assert.Equal((1, 1), (g.Contests, g.ContestFalls));
            ContestV c = g.ViewFor(1).grid.contest;
            Assert.NotNull(c);
            Assert.Equal((0, 2, read + 2, read, true), (c.by, c.chief, c.said, c.ball, c.lied));
            List<FlowEvent> ev = g.Drain();
            Assert.Contains(ev, e => e.vis == 0 && e.text.Contains("Menteur : J3 perd la place de Chef"));
            Assert.False(g.Apply(FlowIntent.Of(0, IntentKind.Elect, 2)));        // le menteur ne peut pas être réélu tout de suite
            Assert.True(g.Apply(FlowIntent.Of(0, IntentKind.Elect, 1)));
            Assert.True(g.Apply(FlowIntent.Of(1, IntentKind.Elect, 3)));
            Assert.True(g.Apply(FlowIntent.Of(2, IntentKind.Elect, 1)));
            Assert.True(g.Apply(FlowIntent.Of(3, IntentKind.Elect, 1)));
            Assert.Equal(1, g.Grid.Chief);
            Assert.Equal(FlowPhase.Lantern, g.Phase);                            // le nouveau Chef lit la boule
            Assert.True(g.Apply(FlowIntent.Of(1, IntentKind.MapAck)));
            Assert.True(g.Apply(FlowIntent.Of(1, IntentKind.Announce, 9)));
            Assert.False(g.ViewFor(0).grid.canContest);                          // une fois par étage, pour toute la table
            Assert.True(g.ViewFor(0).grid.contestUsed);
            Assert.False(Contest(g, 3));
        }

        [Fact]
        public void Je_conteste_un_Chef_qui_a_dit_vrai_coute_des_PV()
        {
            ArcanaGame g = ChiefRead(out int read);
            Assert.True(g.Apply(FlowIntent.Of(2, IntentKind.Announce, read)));
            int hp = g.Run.Party[3].Hp;
            g.Drain();
            Assert.True(Contest(g, 3));
            Assert.Equal(FlowPhase.GrandMap, g.Phase);                           // il reste Chef, la table repart
            Assert.Equal(2, g.Grid.Chief);
            Assert.Equal(System.Math.Max(1, hp - ArcanaGame.ContestHurt), g.Run.Party[3].Hp);
            Assert.False(g.ViewFor(3).grid.contest.lied);
            Assert.Contains(g.Drain(), e => e.vis == 0 && e.text.Contains("avait dit vrai"));
            Assert.False(Contest(g, 0));                                         // plus de contestation à cet étage
            int d = Enumerable.Range(0, 4).First(x => g.Grid.Toward(x) != null);
            Assert.True(g.Apply(FlowIntent.Of(2, IntentKind.MapMove, d)));
        }

        [Fact]
        public void Sans_les_options_on_revote_la_direction_et_personne_ne_conteste()
        {
            FlowOptions o = FlowOptions.GrandMap(); o.Map.ChiefDecides = false; o.Map.Contest = false;
            ArcanaGame g = ChiefRead(out int read, 41, o);
            Assert.True(g.Apply(FlowIntent.Of(2, IntentKind.Announce, read + 3)));
            Assert.False(g.ViewFor(0).grid.chiefDecides);
            Assert.False(g.ViewFor(0).grid.canContest);
            Assert.False(Contest(g, 0));
            Assert.Null(g.BallWaitKey);
            GridFlowTests.Walk(g, Enumerable.Range(0, 4).First(x => g.Grid.Toward(x) != null));
            Assert.Equal(1, g.Grid.Steps);
        }

        // ---------------------------------------------------------------- l'enveloppe

        private static ArcanaGame Hotel(int gold = 120)
        {
            ArcanaGame g = ChiefRead(out _);
            g.ForceHotel();
            Assert.Equal(FlowPhase.Hotel, g.Phase);
            foreach (HeroLoadout l in g.Run.Party) l.Gold = gold;
            g.Drain();
            return g;
        }

        private static bool Send(ArcanaGame g, int from, int to, int k) => g.Apply(FlowIntent.Of(from, IntentKind.Envelope, to, k));

        [Fact]
        public void L_enveloppe_glisse_des_pieces_et_la_table_sait_qui_a_recu_jamais_qui_a_donne()
        {
            ArcanaGame g = Hotel(120);
            Assert.True(g.EnvelopeHere);
            EnvelopeV e = g.ViewFor(0).hotel.envelope;
            Assert.True(e.open && e.canSend);
            Assert.Equal(new[] { 25, 50, 100 }, e.amounts);
            Assert.False(Send(g, 0, 0, 1));                                      // pas à soi
            Assert.False(Send(g, 0, 1, 3));                                      // pas d'autre somme
            Assert.True(Send(g, 0, 1, 1));                                       // 50 pièces à J2
            Assert.Equal((70, 170), (g.Run.Party[0].Gold, g.Run.Party[1].Gold));
            Assert.False(Send(g, 0, 2, 0));                                      // une enveloppe par passage
            Assert.True(Send(g, 3, 1, 2));                                       // 100 de J4, à J2 aussi
            List<FlowEvent> ev = g.Drain();
            Assert.Contains(ev, x => x.vis == 1 && x.forPlayer == 1 && x.key == "enveloppe_recue" && !x.text.Contains("J1") && !x.text.Contains("J4"));
            Assert.Contains(ev, x => x.vis == 1 && x.forPlayer == 0 && x.key == "enveloppe_glissee");
            Assert.DoesNotContain(ev, x => x.vis == 0);                           // la table l'apprendra en partant
            Assert.True(g.ViewFor(0).hotel.envelope.sent);
            Assert.Equal((1, 50), (g.ViewFor(0).hotel.envelope.sentTo, g.ViewFor(0).hotel.envelope.sentAmount));
            Assert.Equal(-1, g.ViewFor(1).hotel.envelope.sentTo);
            Assert.Equal(150, g.ViewFor(1).hotel.envelope.received);
            Assert.Equal((2, 150), (g.Envelopes, g.EnvelopeGold));
            for (int i = 0; i < 4; i++) Assert.True(g.Apply(FlowIntent.Of(i, IntentKind.HotelReady)));
            Assert.Equal(FlowPhase.MapInfo, g.Phase);
            GridV v = g.ViewFor(2).grid;
            Assert.Equal("Les enveloppes", v.title);
            Assert.Contains(v.lines, l => l.Contains("J2 a reçu 150 pièces"));
            Assert.DoesNotContain(v.lines, l => l.Contains("J1") || l.Contains("J4"));
        }

        [Fact]
        public void Sans_assez_de_pieces_on_ne_glisse_rien()
        {
            ArcanaGame g = Hotel(20);
            Assert.False(g.ViewFor(0).hotel.envelope.canSend);
            Assert.False(Send(g, 0, 1, 0));
            for (int i = 0; i < 4; i++) Assert.True(g.Apply(FlowIntent.Of(i, IntentKind.HotelReady)));
            Assert.NotEqual("Les enveloppes", g.ViewFor(0).grid.title);
        }

        // ---------------------------------------------------------------- les sabotages à côté des yeux

        [Fact]
        public void Les_sabotages_restent_a_cote_des_trois_yeux_une_fois_chacun()
        {
            ArcanaGame g = GridFlowTests.NewGame(51);
            int poss = g.Run.Possessed, loyal = (poss + 1) % 4;
            GridFlowTests.Play(g, 51, x => x.Phase == FlowPhase.GrandMap);
            GrandMap m = g.Grid;
            MapCase n = m.Toward(0);
            n.Done = false; n.Mask = CaseKind.Hidden; n.Rigged = false; n.Sabotaged = false; n.Kind = CaseKind.Event;
            if (m.Door == n) { MapCase d = m.Cases.First(c => !c.Done && c.Kind == CaseKind.Nuee && GrandMap.Dist(c, m.Pos) > 2); d.Kind = CaseKind.Porte; m.Door = d; }
            int sb = ArcanaGame.SabEyesBase;
            GridV pv = g.ViewFor(poss).grid;
            Assert.Equal(new[] { "Gâter", "Lâcher un ange majeur", "Troubler la boule" }, pv.coups.Where(c => c.id >= sb).Select(c => c.name));
            Assert.Equal(4, g.ViewFor(loyal).grid.sabotagesLeft);                // 2 cases + la boule (2 fois) : 4 en tout, vu de tous
            Assert.False(g.Apply(FlowIntent.Of(poss, IntentKind.Coup, sb + ArcanaGame.CoupRig, 0)));   // plus de « Fausser la Porte » : la Porte bougeait deux fois
            g.Drain();
            Assert.True(g.Apply(FlowIntent.Of(poss, IntentKind.Coup, sb + ArcanaGame.CoupSpoil, 0)));   // Gâter
            Assert.Equal(CaseKind.Piege, n.Kind);
            Assert.True(n.Sabotaged); Assert.False(n.ByEye);
            List<FlowEvent> ev = g.Drain();
            Assert.Contains(ev, e => e.kind == "menace_reste" && e.vis == 0 && e.text.Contains("Il ne lui en reste que 3"));
            Assert.False(g.Apply(FlowIntent.Of(poss, IntentKind.Coup, sb + ArcanaGame.CoupSpoil, 0)));  // une fois par partie
            Assert.True(g.Run.EyeReady(ArcanaRun.EyePiege));                     // l'Œil qui piège n'a pas été touché
            Assert.True(g.Apply(FlowIntent.Of(poss, IntentKind.Coup, sb + ArcanaGame.CoupBall)));      // Troubler la boule
            Assert.True(m.Fog);
            Assert.Equal(2, g.SabotagesLeft);
            Assert.False(g.Apply(FlowIntent.Of(loyal, IntentKind.Coup, sb + ArcanaGame.CoupBall)));
            // un nouveau possédé retrouve tous les sabotages (Loïc, 20 décembre : « quand il y a un nouveau traître, il faut reset les sabotages »)
            g.Run.SetPossessed(loyal);
            Assert.Equal(4, g.SabotagesLeft);
            Assert.Equal(4, g.ViewFor(poss).grid.sabotagesLeft);
            m.Fog = false;
            Assert.True(g.Apply(FlowIntent.Of(loyal, IntentKind.Coup, sb + ArcanaGame.CoupBall)));     // le nouvel hôte peut troubler la boule
            Assert.Equal(3, g.SabotagesLeft);
            g.Run.SetPossessed(loyal);                                            // la même âme reprise : c'est aussi un nouvel hôte
            Assert.Equal(4, g.SabotagesLeft);
            // sans l'option : les yeux seuls
            FlowOptions o = FlowOptions.GrandMap(); o.EyesSabotages = false;
            ArcanaGame h = GridFlowTests.NewGame(51, o);
            GridFlowTests.Play(h, 51, x => x.Phase == FlowPhase.GrandMap);
            Assert.DoesNotContain(h.ViewFor(h.Run.Possessed).grid.coups, c => c.id >= sb);
            Assert.Equal(-1, h.ViewFor(0).grid.sabotagesLeft);
        }
    }
}
