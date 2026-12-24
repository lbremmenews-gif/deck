using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.Rules.Tests
{
    /// « La prison de Guantanamen » (Loïc, 24 décembre) : la table met un joueur en prison, ou personne ; les autres reçoivent chacun
    /// 2 reliques et 2 cartes améliorées ; il sort avec la clé, à l'étage suivant, ou devant Melchisédech.
    [Collection("Robots de la carte")]
    public class PrisonTests
    {
        private static readonly ArcanaCatalog Cat = ArcanaContent.Build();

        private static ArcanaGame NewGame(ulong seed, bool prison = true)
        {
            FlowOptions o = FlowOptions.GrandMap(); o.Prison = prison; o.AutoRelics = true;
            return GridFlowTests.NewGame(seed, o);
        }

        /// Une partie arrêtée sur le vote de la prison.
        private static ArcanaGame AtPrison(ulong seed)
        {
            int odds = ArcanaGame.PrisonOdds;
            ArcanaGame.PrisonOdds = 1; ArcanaGame.BotsSabotage = false;
            try
            {
                for (ulong k = 0; k < 60; k++)
                {
                    ArcanaGame g = NewGame(seed * 100 + k);
                    if (GridFlowTests.Play(g, seed, x => x.Phase == FlowPhase.Place && x.ViewFor(0).grid.placeId == ArcanaGame.PrisonPlace)) return g;
                }
            }
            finally { ArcanaGame.PrisonOdds = odds; ArcanaGame.BotsSabotage = true; }
            throw new InvalidOperationException("aucune prison");
        }

        private static void VoteAll(ArcanaGame g, int a)
        {
            for (int s = 0; s < 4; s++) Assert.True(g.Apply(FlowIntent.Of(s, IntentKind.PlaceVote, a)));
        }

        private static void WalkTo(ArcanaGame g, MapCase target)
        {
            Assert.Equal(FlowPhase.GrandMap, g.Phase);
            MapCase from = g.Grid.Neighbors(target).First();
            from.Done = true;
            g.Grid.Pos = from;
            GridFlowTests.Walk(g, Enumerable.Range(0, 4).First(d => g.Grid.Toward(d) == target));
        }

        private static int Ups(ArcanaGame g, int i) => g.Run.Party[i].Deck.Count(c => c.Up);

        [Fact]
        public void Le_vote_enferme_un_joueur_et_les_autres_recoivent_deux_reliques_et_deux_ameliorations()
        {
            ArcanaGame g = AtPrison(1);
            GridV v = g.ViewFor(0).grid;
            Assert.Equal(ArcanaGame.PrisonName, v.title);
            Assert.Equal(5, v.options.Count);
            Assert.StartsWith("Refuser", v.options[4]);
            Assert.True(v.text.Length <= 200);
            int[] relics = g.Run.Party.Select(l => l.Relics.Count).ToArray(), ups = Enumerable.Range(0, 4).Select(i => Ups(g, i)).ToArray();
            VoteAll(g, 2);
            Assert.Equal(2, g.Prisoner);
            for (int i = 0; i < 4; i++)
            {
                Assert.Equal(relics[i] + (i == 2 ? 0 : 2), g.Run.Party[i].Relics.Count);
                Assert.Equal(ups[i] + (i == 2 ? 0 : 2), Ups(g, i));
                FlowView w = g.ViewFor(i);
                Assert.True(w.seats[2].prison);
                Assert.Equal(1, w.seats.Count(s => s.prison));
                // toute la table voit la clé
                Assert.Single(w.grid.cases, c => c.kind == (int)CaseKind.Cle);
                Assert.Equal(8, w.notice.tiles.Count);
            }
            Assert.Equal(6, g.Run.Party.Where((l, i) => i != 2).SelectMany(l => l.Relics.Skip(l.Relics.Count - 2)).Distinct().Count());
            Assert.InRange(GrandMap.Dist(g.Grid.Cle, g.Grid.Pos), g.Grid.K.CleMin, g.Grid.K.CleMax);
        }

        [Fact]
        public void On_peut_ne_mettre_personne_en_prison_et_personne_ne_gagne_rien()
        {
            ArcanaGame g = AtPrison(2);
            int relics = g.Run.Party.Sum(l => l.Relics.Count), ups = Enumerable.Range(0, 4).Sum(i => Ups(g, i));
            VoteAll(g, 4);
            Assert.Equal(-1, g.Prisoner);
            Assert.Null(g.Grid.Cle);
            Assert.Equal(relics, g.Run.Party.Sum(l => l.Relics.Count));
            Assert.Equal(ups, Enumerable.Range(0, 4).Sum(i => Ups(g, i)));
            Assert.Equal(FlowPhase.MapInfo, g.Phase);
        }

        [Fact]
        public void La_cle_libere_le_prisonnier()
        {
            ArcanaGame g = AtPrison(3);
            VoteAll(g, 1);
            GridFlowTests.Play(g, 3, x => x.Phase == FlowPhase.GrandMap || x.Prisoner < 0);
            Assert.Equal(1, g.Prisoner);
            WalkTo(g, g.Grid.Cle);
            Assert.Equal(-1, g.Prisoner);
            Assert.Equal(FlowPhase.MapInfo, g.Phase);
            Assert.Equal(ArcanaGame.CleName, g.ViewFor(0).grid.title);
            Assert.DoesNotContain(g.ViewFor(0).seats, s => s.prison);
            Assert.True(GridFlowTests.Play(g, 3, x => x.Phase != FlowPhase.MapInfo));
        }

        [Fact]
        public void Le_nouvel_etage_et_Melchisedech_liberent_le_prisonnier()
        {
            int dist = ArcanaGame.BotsCleDist;
            ArcanaGame.BotsCleDist = -1;   // les robots laissent la clé où elle est
            try
            {
                int climbed = 0;
                for (ulong k = 0; k < 30 && climbed < 2; k++)
                {
                    ArcanaGame g = AtPrison(10 + k);
                    foreach (HeroLoadout l in g.Run.Party) { l.MaxHp = 900; l.Hp = 900; }
                    VoteAll(g, 0);
                    int floor = g.Grid.Floor, keys = g.KeysTaken;
                    if (floor == 2) continue;
                    GridFlowTests.Play(g, k, x => x.Prisoner < 0);
                    if (g.Phase == FlowPhase.Over || g.KeysTaken > keys || g.InRevelation) continue;
                    Assert.Equal(floor + 1, g.Grid.Floor);
                    Assert.Null(g.Grid.Cle);
                    climbed++;
                }
                Assert.Equal(2, climbed);
            }
            finally { ArcanaGame.BotsCleDist = dist; }
        }

        [Fact]
        public void L_option_coupe_l_evenement()
        {
            Assert.True(FlowOptions.GrandMap().Prison);
            Assert.False(FlowOptions.Full().Prison);
            for (ulong seed = 40; seed < 46; seed++)
            {
                ArcanaGame g = NewGame(seed, false);
                GridFlowTests.Play(g, seed);
                Assert.Equal(0, g.PrisonsSeen);
            }
        }

        [Fact]
        public void Elle_sort_une_fois_au_plus_et_le_combat_final_se_joue_au_complet()
        {
            int seen = 0;
            for (ulong seed = 60; seed < 76; seed++)
            {
                ArcanaGame g = NewGame(seed);
                foreach (HeroLoadout l in g.Run.Party) { l.MaxHp = 400; l.Hp = 400; }
                GridFlowTests.Play(g, seed, null, x => { if (x.Final) Assert.Equal(-1, x.Prisoner); });
                Assert.InRange(g.PrisonsSeen, 0, 1);
                seen += g.PrisonsSeen;
            }
            Assert.InRange(seen, 8, 16);
        }

        // ---------------------------------------------------------------- en combat

        private static ArcanaRun Run(int prisoner, int possessed = -1, ulong seed = 5)
        {
            var run = new ArcanaRun(Cat, new Rng(seed)) { Eyes = true };
            foreach (string c in new[] { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent }) run.AddPlayer(c);
            if (possessed >= 0) run.SetPossessed(possessed);
            run.Party[prisoner].InPrison = true;
            return run;
        }

        private static string Fight => Cat.Encounters.Values.First(e => !e.Boss && !e.Elite).Id;

        [Fact]
        public void En_combat_le_prisonnier_joue_les_cartes_de_la_prison_et_rien_ne_le_touche()
        {
            ArcanaRun run = Run(1);
            HeroLoadout l = run.Party[1];
            l.Fioles.Add(Cat.Fioles.Keys.First()); l.Hp = 40;
            int deck = l.Deck.Count;
            ArcanaCombat k = run.StartCombat(Fight);
            HeroUnit h = k.Hero(1);
            Assert.True(h.Cell);
            Assert.Equal(5, h.Hand.Count);   // pas les 2 Babioles du don du Rat
            Assert.All(h.Hand, c => Assert.Contains(c.Def.Id, ArcanaContent.PrisonDeck));
            Assert.Empty(h.Fioles);
            Assert.True(k.ViewFor(1).Heroes[1].Hand.Any(c => c.Playable));
            Assert.DoesNotContain(h, k.AliveHeroes);
            // un allié ne peut pas le viser
            HeroUnit owl = k.Hero(2);
            owl.Hand.Add(new CardInst { Def = Cat.Cards["parloir"] });
            Assert.False(k.CanPlay(2, owl.Hand.Count - 1, 1));
            Assert.True(k.CanPlay(2, owl.Hand.Count - 1, 0));
            var rng = new Rng(3);
            while (!k.Over && k.Round < 40)
            {
                foreach (FoeUnit f in k.AliveFoes) Assert.NotEqual(1, f.IntentTarget);
                ArcanaBot.PlayRound(k, _ => BotStyle.Coordonne, rng);
                Assert.Equal(40, h.Hp);
            }
            Assert.True(k.Over);
            run.AfterCombat(k);
            Assert.Equal(deck, l.Deck.Count);
            Assert.True(l.Fioles.Count >= 1);
            Assert.Equal(40, l.Hp);
        }

        [Fact]
        public void Ses_cartes_aident_les_autres_depuis_la_cellule()
        {
            ArcanaRun run = Run(3);
            ArcanaCombat k = run.StartCombat(Fight);
            HeroUnit h = k.Hero(3);
            h.Hand.Clear(); h.Energy = 3;
            foreach (string id in new[] { "concert_de_barreaux", "parloir", "assiette_volante" }) h.Hand.Add(new CardInst { Def = Cat.Cards[id] });
            Assert.True(k.Play(3, 0));
            for (int i = 0; i < 3; i++) Assert.Equal(3, k.Hero(i).Armor);
            Assert.Equal(0, h.Armor);
            int e = k.Hero(0).Energy;
            Assert.True(k.Play(3, 0, 0));
            Assert.Equal(e + 1, k.Hero(0).Energy);
            FoeUnit f = k.AliveFoes.First();
            int before = f.Hp + f.Armor;
            Assert.True(k.Play(3, 0, f.Id));
            Assert.Equal(before - 6, f.Hp + f.Armor);
        }

        [Fact]
        public void Le_robot_de_secours_joue_avec_un_prisonnier_et_ne_le_vise_jamais()
        {
            ArcanaGame g = AtPrison(4);
            VoteAll(g, 2);
            Assert.True(GridFlowTests.Play(g, 4, x => x.Phase == FlowPhase.Combat || x.Prisoner < 0));
            Assert.Equal(2, g.Prisoner);
            int cell = g.ViewFor(2).combat.myHero, played = 0;
            var rng = new Rng(9);
            for (int t = 0; t < 600 && g.Phase == FlowPhase.Combat; t++)
                for (int s = 0; s < 4 && g.Phase == FlowPhase.Combat; s++)
                {
                    FlowIntent it = FlowBot.Act(g.ViewFor(s), rng);
                    if (it == null) continue;
                    bool card = it.Kind == IntentKind.PlayCard;
                    if (card || it.Kind == IntentKind.UseFiole) Assert.NotEqual(cell, it.b);
                    bool ok = g.Apply(it);
                    if (s == 2) { Assert.True(ok); if (card) played++; }
                    else if (!ok) g.Apply(FlowIntent.Of(s, IntentKind.EndTurn));
                }
            Assert.NotEqual(FlowPhase.Combat, g.Phase);
            Assert.True(played > 0);
        }

        [Fact]
        public void Si_les_autres_tombent_le_combat_est_perdu()
        {
            ArcanaRun run = Run(0);
            ArcanaCombat k = run.StartCombat(Fight);
            for (int i = 1; i < 4; i++) k.Hero(i).Hp = 1;
            for (int t = 0; t < 30 && !k.Over; t++) for (int i = 0; i < 4 && !k.Over; i++) k.EndTurn(i);
            Assert.True(k.Over);
            Assert.False(k.Won);
        }

        [Fact]
        public void Un_possede_en_prison_garde_ses_yeux_fermes()
        {
            Assert.Empty(Run(2, 2).StartCombat(Fight).EyesLeft);
            Assert.NotEmpty(Run(1, 2).StartCombat(Fight).EyesLeft);
        }
    }
}
