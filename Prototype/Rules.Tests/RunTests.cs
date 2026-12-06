using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Xunit;

namespace Deck.Rules.Tests
{
    public class RunTests
    {
        private static readonly string[] Classes = { "guerrier", "bouffon", "pretre", "mage" };

        private static Run NewRun(ulong seed = 1, int players = 4)
        {
            var setups = Enumerable.Range(0, players).Select(p => new PlayerSetup { PlayerId = p, ClassId = Classes[p] });
            return new Run(PrototypeContent.Build(), seed, setups);
        }

        private static void WinCurrentCombat(Run run)
        {
            foreach (Monster m in run.Combat.Monsters) m.Hp = 1;
            Hero hero = run.Combat.Heroes.First(h => !h.Downed);
            CardInstance card = run.Combat.NewCard("etincelle");
            hero.Hand.Add(card);
            hero.Energy = 10;
            foreach (Monster m in run.Combat.Monsters.ToList())
            {
                if (!m.Alive) continue;
                CardInstance c = run.Combat.NewCard("etincelle");
                hero.Hand.Add(c);
                run.Play(hero.PlayerId, c.Id, m.Id);
            }
        }

        private static void SkipRewards(Run run)
        {
            foreach (int p in run.RewardOffers.Keys.ToList()) run.ChooseReward(p, null);
        }

        [Fact]
        public void RefusesDuplicateClasses()
        {
            var run = new Run(PrototypeContent.Build(), 1, new[] { new PlayerSetup { PlayerId = 0, ClassId = "mage" }, new PlayerSetup { PlayerId = 1, ClassId = "mage" } });
            Assert.False(run.Start().Ok);
        }

        [Fact]
        public void StartsWithFirstCombatOfChapterOne()
        {
            Run run = NewRun();
            Assert.True(run.Start().Ok);
            Assert.Equal(RunPhase.Combat, run.Phase);
            Assert.Equal(0, run.ChapterIndex);
            Assert.Equal(4, run.Combat.Heroes.Count);
        }

        [Fact]
        public void WinningACombatOffersThreeCardsToEachPlayer()
        {
            Run run = NewRun();
            run.Start();
            WinCurrentCombat(run);
            Assert.Equal(RunPhase.Reward, run.Phase);
            Assert.Equal(4, run.RewardOffers.Count);
            Assert.All(run.RewardOffers.Values, o => Assert.Equal(3, o.Count));
            string pick = run.RewardOffers[0][0];
            Assert.False(run.ChooseReward(0, "taille").Ok);
            Assert.True(run.ChooseReward(0, pick).Ok);
            Assert.Contains(pick, run.HeroOf(0).Deck);
            Assert.Equal(10, run.HeroOf(0).Deck.Count);
            Assert.False(run.ChooseReward(0, pick).Ok);
            SkipRewards(run);
            Assert.Equal(RunPhase.Combat, run.Phase);
            Assert.Equal(1, run.NodeIndex);
        }

        [Fact]
        public void HpCarriesOverBetweenCombats()
        {
            Run run = NewRun();
            run.Start();
            run.Combat.HeroOf(2).Hp = 17;
            WinCurrentCombat(run);
            Assert.Equal(17, run.HeroOf(2).Hp);
            SkipRewards(run);
            Assert.Equal(17, run.Combat.HeroOf(2).Hp);
        }

        [Fact]
        public void CampIsSecretUntilEveryoneChoosesThenResolves()
        {
            Run run = NewRun();
            run.Start();
            WinCurrentCombat(run); SkipRewards(run);
            WinCurrentCombat(run); SkipRewards(run);
            Assert.Equal(RunPhase.Camp, run.Phase);
            run.HeroOf(0).Hp = 30;
            Assert.True(run.ChooseCamp(0, CampChoice.Repos).Ok);
            Assert.False(run.ChooseCamp(1, CampChoice.Forge, "fracas").Ok);
            Assert.True(run.ChooseCamp(1, CampChoice.Forge, "pichenette").Ok);
            Assert.False(run.ChooseCamp(2, CampChoice.Souiller).Ok);
            Assert.True(run.ChooseCamp(2, CampChoice.Veille).Ok);
            Assert.Equal(RunPhase.Camp, run.Phase);
            Result r = run.ChooseCamp(3, CampChoice.Repos);
            Assert.Contains(r.Events, e => e.Kind == EventKind.CampRevealed && e.Text == "Au camp : 2 Repos, 1 Forge, 1 Veille.");
            Assert.Equal(48, run.HeroOf(0).Hp);
            Assert.Contains("pichenette+", run.HeroOf(1).Deck);
            Assert.Equal(2, run.HeroOf(1).Deck.Count(id => id == "pichenette"));
            Assert.Equal(RunPhase.Combat, run.Phase);
            Assert.Equal(NodeKind.Boss, run.Node.Kind);
        }

        [Fact]
        public void CampResultsArePrivateToEachPlayer()
        {
            Run run = NewRun();
            run.Start();
            WinCurrentCombat(run); SkipRewards(run);
            WinCurrentCombat(run); SkipRewards(run);
            run.ChooseCamp(0, CampChoice.Repos);
            run.ChooseCamp(1, CampChoice.Repos);
            run.ChooseCamp(2, CampChoice.Repos);
            Result r = run.ChooseCamp(3, CampChoice.Forge, "garde");
            Assert.All(r.Events.Where(e => e.Kind == EventKind.Rested || e.Kind == EventKind.Forged), e => Assert.Equal(Visibility.Private, e.Visibility));
            Assert.DoesNotContain(r.Events, e => e.Visibility == Visibility.Public && e.Text.Contains("Mage") && e.Kind != EventKind.CampChosen);
            Assert.Contains(r.Events, e => e.Visibility == Visibility.Public && e.Text == "Au camp : 3 Repos, 1 Forge.");
        }

        [Fact]
        public void BeatingLastBossWinsTheRun()
        {
            Run run = NewRun();
            run.Start();
            for (int chapter = 0; chapter < 2; chapter++)
            {
                WinCurrentCombat(run); SkipRewards(run);
                WinCurrentCombat(run); SkipRewards(run);
                foreach (HeroState h in run.Heroes) run.ChooseCamp(h.PlayerId, CampChoice.Repos);
                Assert.Equal(NodeKind.Boss, run.Node.Kind);
                WinCurrentCombat(run); SkipRewards(run);
            }
            Assert.Equal(RunPhase.Victory, run.Phase);
            Assert.Contains(run.Log, e => e.Kind == EventKind.RunWon);
        }

        [Fact]
        public void LosingACombatLosesTheRun()
        {
            Run run = NewRun();
            run.Start();
            foreach (Hero h in run.Combat.Heroes) h.Hp = 1;
            foreach (Monster m in run.Combat.Monsters) m.Intent = new MonsterMove { Kind = MoveKind.AttackAll, Amount = 50 };
            run.ForceEndPlayerTurn();
            Assert.Equal(RunPhase.Defeat, run.Phase);
        }

        [Fact]
        public void UpgradedCardsAreStronger()
        {
            Catalog c = PrototypeContent.Build();
            Assert.Equal(9, c.Card("taille+").Effects[0].Amount);
            Assert.Equal(6, c.Card("defi+").Effects[1].Amount);
            Assert.Equal(0, c.Card("contre_sort+").Cost);
            Assert.Equal(12, c.Card("chien_de_guerre+").Creature.Hp);
            Assert.Equal(5, c.Card("brassard+").Ability.Effects[0].Amount);
        }

        [Fact]
        public void BotsCanFinishWholeRunsDeterministically()
        {
            string a = Play(5), b = Play(5);
            Assert.Equal(a, b);
        }

        private static string Play(ulong seed)
        {
            Run run = NewRun(seed);
            run.Start();
            var rng = new Rng(seed);
            int guard = 0;
            while (run.Phase != RunPhase.Victory && run.Phase != RunPhase.Defeat && guard++ < 2000) RunBot.Step(run, rng);
            Assert.True(run.Phase == RunPhase.Victory || run.Phase == RunPhase.Defeat);
            return string.Join("\n", run.Log.Select(e => e.Text));
        }
    }
}
