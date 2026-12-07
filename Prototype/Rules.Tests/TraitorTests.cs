using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Xunit;

namespace Deck.Rules.Tests
{
    public class TraitorTests
    {
        private static readonly string[] Classes = { "guerrier", "bouffon", "pretre", "mage" };

        private static Game NewGame(int traitor = 1, ulong seed = 1)
        {
            var setups = Enumerable.Range(0, 4).Select(p => new PlayerSetup { PlayerId = p, ClassId = Classes[p] });
            var game = new Game(PrototypeContent.Build(), seed, setups) { ForcedTraitor = traitor };
            game.Start();
            return game;
        }

        private static Combat C(Game g) => g.Run.Combat;

        private static void WinCombat(Game g)
        {
            Hero hero = C(g).Heroes.First(h => !h.Downed);
            hero.Energy = 20;
            foreach (Monster m in C(g).Monsters.ToList())
            {
                if (!m.Alive) continue;
                m.Hp = 1;
                m.Block = 0;
                CardInstance c = C(g).NewCard("etincelle");
                hero.Hand.Add(c);
                g.Play(hero.PlayerId, c.Id, m.Id);
            }
        }

        private static void SkipRewards(Game g)
        {
            foreach (int p in g.Run.RewardOffers.Keys.ToList()) g.ChooseReward(p, null);
            if (g.Run.Phase == RunPhase.PathChoice)
            {
                int combat = g.Run.PathOptions.ToList().FindIndex(n => n.Def.Kind == NodeKind.Combat);
                foreach (HeroState h in g.Run.Heroes) g.ChoosePath(h.PlayerId, combat);
            }
        }

        private static void ReachVote(Game g, CampChoice traitorCamp = CampChoice.Repos)
        {
            WinCombat(g); SkipRewards(g);
            WinCombat(g); SkipRewards(g);
            foreach (HeroState h in g.Run.Heroes) g.ChooseCamp(h.PlayerId, h.PlayerId == g.TraitorPlayerId ? traitorCamp : CampChoice.Veille);
            WinCombat(g); SkipRewards(g);
        }

        private static List<GameEvent> SeenBy(Game g, int player) => Combat.VisibleTo(g.Run.Log, player);

        [Fact]
        public void OneSecretTraitorIsDrawnAtStart()
        {
            Game g = NewGame(2);
            Assert.Equal(2, g.TraitorPlayerId);
            Assert.Contains(SeenBy(g, 2), e => e.Kind == EventKind.RoleRevealed && e.Text.StartsWith("Tu es le traître"));
            Assert.Contains(SeenBy(g, 0), e => e.Kind == EventKind.RoleRevealed && e.Text.StartsWith("Tu es loyal"));
            Assert.DoesNotContain(SeenBy(g, 0), e => e.Text.Contains("Prêtre") && e.Kind == EventKind.RoleRevealed);
            Assert.Equal(2, SeenBy(g, 2).Count(e => e.Kind == EventKind.ObjectiveAssigned));
            Assert.DoesNotContain(SeenBy(g, 0), e => e.Kind == EventKind.ObjectiveAssigned);
        }

        [Fact]
        public void RandomDrawCoversEveryPlayer()
        {
            var seen = new HashSet<int>();
            for (ulong seed = 1; seed < 60; seed++) seen.Add(NewGame(-1, seed).TraitorPlayerId);
            Assert.Equal(4, seen.Count);
        }

        [Fact]
        public void OnlyTheTraitorHasPowersWithLimitedCharges()
        {
            Game g = NewGame(1);
            Hero mage = C(g).HeroOf(3);
            Assert.False(g.UsePower(0, ShadowKind.Siphon, mage.Id).Ok);
            Assert.True(g.UsePower(1, ShadowKind.Siphon, mage.Id).Ok);
            Assert.False(g.UsePower(1, ShadowKind.Siphon, mage.Id).Ok);
            foreach (Hero h in C(g).Heroes) h.Hp = 999;
            g.ForceEndPlayerTurn();
            Assert.True(g.UsePower(1, ShadowKind.Malefice, mage.Id).Ok);
            g.ForceEndPlayerTurn();
            Assert.True(g.UsePower(1, ShadowKind.Malefice, mage.Id).Ok);
            g.ForceEndPlayerTurn();
            Assert.False(g.UsePower(1, ShadowKind.Malefice, mage.Id).Ok);
        }

        [Fact]
        public void SiphonCostsEnergyNextTurnAndIsAnonymous()
        {
            Game g = NewGame(1);
            Hero mage = C(g).HeroOf(3);
            foreach (Hero h in C(g).Heroes) h.Hp = 999;
            g.UsePower(1, ShadowKind.Siphon, mage.Id);
            Result r = g.ForceEndPlayerTurn();
            Assert.Equal(2, mage.Energy);
            GameEvent seen = Combat.VisibleTo(r.Events, 3).Single(e => e.Kind == EventKind.ShadowStruck);
            Assert.Equal("Une ombre engourdit Mage : 1 énergie de moins au prochain tour.", seen.Text);
            Assert.DoesNotContain(Combat.VisibleTo(r.Events, 3), e => e.Text.Contains("Bouffon") && e.Kind == EventKind.ShadowStruck);
            Assert.Contains(r.Events, e => e.Visibility == Visibility.HostOnly && e.Kind == EventKind.Sabotage && e.Text.Contains("le traître (Bouffon)"));
        }

        [Fact]
        public void MaleficeCurseLastsOnlyForTheCombat()
        {
            Game g = NewGame(1);
            Hero mage = C(g).HeroOf(3);
            foreach (Hero h in C(g).Heroes) h.Hp = 999;
            g.UsePower(1, ShadowKind.Malefice, mage.Id);
            g.ForceEndPlayerTurn();
            Assert.Equal(1, mage.CursesReceived);
            Assert.Contains(mage.Hand, c => c.Def.Type == CardType.Curse);
            WinCombat(g);
            Assert.Equal(4, g.Run.HeroOf(3).Deck.Count);
        }

        [Fact]
        public void ContreSortDissipatesASabotage()
        {
            Game g = NewGame(1);
            Hero mage = C(g).HeroOf(3);
            foreach (Hero h in C(g).Heroes) h.Hp = 999;
            CardInstance ward = C(g).NewCard("contre_sort");
            mage.Hand.Add(ward);
            g.Play(3, ward.Id, mage.Id);
            g.UsePower(1, ShadowKind.Malefice, mage.Id);
            g.ForceEndPlayerTurn();
            Assert.Empty(mage.AddedToDeck);
            Assert.Contains(g.Run.Log, e => e.Text == "Contre-sort dissipe une ombre autour de Mage.");
        }

        [Fact]
        public void MurmureRedirectsAttackEvenThroughTaunt()
        {
            Game g = NewGame(1);
            Combat c = C(g);
            Hero warrior = c.HeroOf(0);
            Hero priest = c.HeroOf(2);
            Monster attacker = c.Monsters.First(m => m.Intent.Kind == MoveKind.Attack || m.Intent.Kind == MoveKind.AttackAll);
            attacker.Intent = new MonsterMove { Kind = MoveKind.Attack, Amount = 5 };
            attacker.IntentTarget = warrior;
            foreach (Monster m in c.Monsters.Where(m => m != attacker)) m.Intent = new MonsterMove { Kind = MoveKind.Block, Amount = 1 };
            CardInstance defi = c.NewCard("defi");
            warrior.Hand.Add(defi);
            g.Play(0, defi.Id);
            Assert.True(g.UsePower(1, ShadowKind.Murmure, priest.Id, attacker.Id).Ok);
            g.ForceEndPlayerTurn();
            Assert.Equal(40 - c.ScaleDamage(5), priest.Hp);
            Assert.Contains(g.Run.Log, e => e.Kind == EventKind.ShadowStruck && e.Text == "Une ombre détourne l'attaque de " + attacker.Name + " vers Prêtre.");
        }

        [Fact]
        public void FauxPasMakesPriereLandOnSomeoneElse()
        {
            Game g = NewGame(1);
            Combat c = C(g);
            Hero priest = c.HeroOf(2);
            Hero mage = c.HeroOf(3);
            foreach (Hero h in c.Heroes) h.Hp = 999;
            g.UsePower(1, ShadowKind.FauxPas, priest.Id);
            g.ForceEndPlayerTurn();
            foreach (Hero h in c.Heroes) h.Block = 0;
            CardInstance priere = c.NewCard("priere");
            priest.Hand.Add(priere);
            Result r = g.Play(2, priere.Id, mage.Id);
            Assert.Equal(0, mage.Block);
            Assert.Contains(r.Events, e => e.Kind == EventKind.ShadowStruck && e.Text.StartsWith("Prêtre trébuche : Prière tombe sur"));
            Assert.False(priest.Fumble);
        }

        [Fact]
        public void OmbreHidesItsIntentAndUsesTheSameWords()
        {
            Catalog cat = PrototypeContent.Build();
            var combat = new Combat(cat, 4);
            foreach (string cls in Classes) combat.AddHero(System.Array.IndexOf(Classes, cls), cls);
            combat.Start("combat_2_ombre");
            Monster ombre = combat.Monsters.Single(m => m.Def.Id == "ombre");
            Assert.EndsWith("prépare quelque chose (?).", combat.DescribeIntent(ombre));
            ombre.Intent = new MonsterMove { Kind = MoveKind.Shadow, Shadow = ShadowKind.Siphon };
            foreach (Hero h in combat.Heroes) h.Hp = 999;
            Result r = combat.ForceEndPlayerTurn();
            GameEvent e = r.Events.Single(x => x.Kind == EventKind.ShadowStruck);
            Assert.StartsWith("Une ombre engourdit ", e.Text);
            Assert.Contains(r.Events, x => x.Visibility == Visibility.HostOnly && x.Text.Contains("par l'Ombre"));
        }

        [Fact]
        public void OnlyTraitorCanDefileAndItIsAnnouncedAnonymously()
        {
            Game g = NewGame(1);
            WinCombat(g); SkipRewards(g);
            WinCombat(g); SkipRewards(g);
            Assert.False(g.ChooseCamp(0, CampChoice.Souiller).Ok);
            g.ChooseCamp(0, CampChoice.Repos);
            g.ChooseCamp(1, CampChoice.Souiller);
            g.ChooseCamp(2, CampChoice.Repos);
            Result r = g.ChooseCamp(3, CampChoice.Repos);
            Assert.Equal(55, g.Run.HeroOf(0).MaxHp);
            Assert.Contains(r.Events, e => e.Kind == EventKind.CampRevealed && e.Text == "Au camp : 3 Repos.");
            Assert.Contains(r.Events, e => e.Kind == EventKind.Defiled && e.Visibility == Visibility.Public && !e.Text.Contains("Bouffon"));
        }

        [Fact]
        public void WatchingGivesAPrivateClue()
        {
            Game g = NewGame(1);
            WinCombat(g); SkipRewards(g);
            WinCombat(g); SkipRewards(g);
            g.ChooseCamp(0, CampChoice.Veille);
            g.ChooseCamp(1, CampChoice.Repos);
            g.ChooseCamp(2, CampChoice.Repos);
            Result r = g.ChooseCamp(3, CampChoice.Repos);
            GameEvent clue = r.Events.Single(e => e.Kind == EventKind.Clue && e.Visibility == Visibility.Private);
            Assert.Equal(0, clue.ForPlayer);
            Assert.StartsWith("Indice : ", clue.Text);
            Assert.DoesNotContain("Bouffon", clue.Text.Contains("n'est pas") ? clue.Text : "");
        }

        [Fact]
        public void UnanimousVoteUnmasksAndDrawsANewTraitor()
        {
            Game g = NewGame(1);
            ReachVote(g);
            Assert.Equal(RunPhase.Vote, g.Run.Phase);
            int before = g.Corruption;
            g.Vote(0, 1);
            g.Vote(2, 1);
            Assert.False(g.Vote(3, 3).Ok);
            g.Vote(3, 1);
            Result r = g.Vote(1, 0);
            Assert.Contains(1, g.Repentis);
            Assert.NotEqual(1, g.TraitorPlayerId);
            Assert.True(g.TraitorPlayerId >= 0);
            Assert.Equal(before + 1, g.Corruption);
            Assert.Contains(r.Events, e => e.Kind == EventKind.Unmasked && e.Visibility == Visibility.Public);
            Assert.Contains(Combat.VisibleTo(r.Events, g.TraitorPlayerId), e => e.Text.StartsWith("Tu es le nouveau traître"));
            Assert.Equal(1, g.Run.ChapterIndex);
            Assert.Equal(RunPhase.Combat, g.Run.Phase);
            Assert.Equal(g.TraitorPlayerId, g.Run.Combat.TraitorPlayerId);
        }

        [Fact]
        public void MissedVoteGivesCorruption()
        {
            Game g = NewGame(1);
            ReachVote(g);
            int before = g.Corruption;
            g.Vote(0, 2);
            g.Vote(2, 1);
            g.Vote(3, 1);
            g.Vote(1, 2);
            Assert.Equal(1, g.TraitorPlayerId);
            Assert.True(g.Corruption >= before + 2 + 2);
        }

        [Fact]
        public void CorruptionThresholdMakesTheTraitorWin()
        {
            Game g = NewGame(1);
            ReachVote(g);
            g.Vote(0, 2); g.Vote(2, 3); g.Vote(3, 2); g.Vote(1, 2);
            if (!g.Run.Over)
            {
                ReachVote(g);
                if (!g.Run.Over) { g.Vote(0, 2); g.Vote(2, 3); g.Vote(3, 2); g.Vote(1, 2); }
            }
            Assert.True(g.Corruption >= Game.CorruptionThreshold);
            Assert.Equal(Winner.Traitor, g.Winner);
            Assert.Contains(g.Run.Log, e => e.Visibility == Visibility.Public && e.Text.StartsWith("Révélation : le Bouffon était le traître"));
        }

        [Fact]
        public void AlliesWinByBeatingTheLastBoss()
        {
            Game g = NewGame(1);
            ReachVote(g);
            g.Vote(0, 1); g.Vote(2, 1); g.Vote(3, 1); g.Vote(1, 0);
            ReachVote(g);
            if (g.Run.Phase == RunPhase.Vote)
            {
                int t = g.TraitorPlayerId;
                foreach (int p in g.PlayerIds) g.Vote(p, p == t ? g.PlayerIds.First(x => x != t) : t);
            }
            Assert.Equal(Winner.Allies, g.Winner);
            Assert.True(g.Corruption < Game.CorruptionThreshold);
        }

        [Fact]
        public void AllyDownedObjectiveScoresImmediately()
        {
            Game g = null;
            for (ulong s = 1; s < 200 && g == null; s++)
            {
                Game candidate = NewGame(1, s);
                if (candidate.ActiveObjectives.Any(o => o.Kind == ObjectiveKind.AllyDowned)) g = candidate;
            }
            Assert.NotNull(g);
            Hero mage = C(g).HeroOf(3);
            mage.Hp = 1;
            foreach (Monster m in C(g).Monsters) { m.Intent = new MonsterMove { Kind = MoveKind.AttackAll, Amount = 3 }; }
            g.ForceEndPlayerTurn();
            Assert.True(g.Corruption >= 2);
            Assert.Contains(SeenBy(g, 1), e => e.Kind == EventKind.ObjectiveCompleted);
            Assert.DoesNotContain(SeenBy(g, 0), e => e.Kind == EventKind.ObjectiveCompleted);
        }

        [Fact]
        public void LoyalPlayersNeverSeeWhoSabotaged()
        {
            for (ulong seed = 1; seed <= 20; seed++)
            {
                var setups = Enumerable.Range(0, 4).Select(p => new PlayerSetup { PlayerId = p, ClassId = Classes[p] });
                var game = new Game(PrototypeContent.Build(), seed, setups);
                game.Start();
                var bot = new GameBot();
                var rng = new Rng(seed);
                int guard = 0;
                while (!game.Run.Over && game.Run.Phase != RunPhase.Vote && guard++ < 500) bot.Step(game, rng);
                string traitorName = game.NameOf(game.TraitorPlayerId);
                foreach (int p in game.PlayerIds.Where(p => p != game.TraitorPlayerId))
                {
                    List<GameEvent> seen = SeenBy(game, p);
                    Assert.DoesNotContain(seen, e => e.Kind == EventKind.Sabotage);
                    Assert.DoesNotContain(seen, e => e.Kind == EventKind.ObjectiveAssigned || e.Kind == EventKind.ObjectiveCompleted);
                    Assert.DoesNotContain(seen, e => e.Kind == EventKind.RoleRevealed && e.Text.Contains(traitorName));
                }
            }
        }

        [Fact]
        public void WholeGamesAreDeterministic()
        {
            Assert.Equal(Play(9), Play(9));
        }

        private static string Play(ulong seed)
        {
            var setups = Enumerable.Range(0, 4).Select(p => new PlayerSetup { PlayerId = p, ClassId = Classes[p] });
            var game = new Game(PrototypeContent.Build(), seed, setups);
            game.Start();
            var bot = new GameBot();
            var rng = new Rng(seed);
            int guard = 0;
            while (!game.Run.Over && guard++ < 3000) bot.Step(game, rng);
            Assert.True(game.Run.Over);
            Assert.NotEqual(Winner.None, game.Winner);
            return string.Join("\n", game.Run.Log.Select(e => e.Text));
        }
    }
}
