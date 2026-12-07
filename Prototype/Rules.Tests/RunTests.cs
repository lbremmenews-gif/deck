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
            if (run.Phase == RunPhase.PathChoice)
            {
                int combat = run.PathOptions.ToList().FindIndex(n => n.Def.Kind == NodeKind.Combat);
                foreach (HeroState h in run.Heroes) run.ChoosePath(h.PlayerId, combat);
            }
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
            Assert.DoesNotContain("taille", run.RewardOffers[0]);
            Assert.False(run.ChooseReward(0, "taille", "bouclier").Ok);
            Assert.False(run.ChooseReward(0, pick).Ok);
            Assert.True(run.ChooseReward(0, pick, "taille").Ok);
            Assert.Contains(pick, run.HeroOf(0).Deck);
            Assert.DoesNotContain("taille", run.HeroOf(0).Deck);
            Assert.Equal(4, run.HeroOf(0).Deck.Count);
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
            Assert.DoesNotContain("pichenette", run.HeroOf(1).Deck);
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
            Assert.DoesNotContain(r.Events, e => e.Visibility == Visibility.Public && e.Text.Contains("Mage") && e.Kind != EventKind.CampChosen && e.Kind != EventKind.IntentSet && e.Kind != EventKind.CombatStarted);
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
        public void RewardCanUpgradeOneOfTheFourCards()
        {
            Run run = NewRun();
            run.Start();
            WinCurrentCombat(run);
            Assert.False(run.ChooseRewardUpgrade(0, "fracas").Ok);
            Assert.True(run.ChooseRewardUpgrade(0, "defi").Ok);
            Assert.Contains("defi+", run.HeroOf(0).Deck);
            Assert.Equal(4, run.HeroOf(0).Deck.Count);
            Assert.False(run.ChooseRewardUpgrade(0, "taille").Ok);
        }

        [Fact]
        public void TheChapterMapOffersAForkBetweenCombatAndEvent()
        {
            Run run = NewRun();
            run.Start();
            Assert.Contains(run.Log, e => e.Kind == EventKind.MapRevealed);
            WinCurrentCombat(run);
            foreach (int p in run.RewardOffers.Keys.ToList()) run.ChooseReward(p, null);
            Assert.Equal(RunPhase.PathChoice, run.Phase);
            Assert.Equal(2, run.PathOptions.Count);
            int ev = run.PathOptions.ToList().FindIndex(n => n.Def.Kind == NodeKind.Event);
            Assert.True(ev >= 0);
            Assert.False(run.ChoosePath(0, 5).Ok);
            run.ChoosePath(0, ev);
            run.ChoosePath(1, ev);
            run.ChoosePath(2, 1 - ev);
            Assert.False(run.ChoosePath(2, ev).Ok);
            Result r = run.ChoosePath(3, ev);
            Assert.Contains(r.Events, e => e.Kind == EventKind.PathChosen);
            Assert.Equal(RunPhase.Event, run.Phase);
            Assert.NotNull(run.CurrentEvent);
        }

        [Fact]
        public void EventOptionsResolveOncePerPlayerThenTheRunMovesOn()
        {
            Catalog catalog = PrototypeContent.Build();
            catalog.Events.Clear();
            catalog.Add(new EventDef
            {
                Id = "test", Title = "Test", Text = "Un test.",
                Options = new List<EventOption>
                {
                    new EventOption { Label = "Soin", Text = "+5 PV", Success = { RunEffect.Of(RunEffectKind.Heal, 5) }, SuccessText = "Ça va mieux" },
                    new EventOption { Label = "Force", Text = "+3 PV max", Success = { RunEffect.Of(RunEffectKind.GainMaxHp, 3) }, SuccessText = "Plus fort" },
                    new EventOption { Label = "Poison", Text = "secret", TraitorOnly = true, Success = { RunEffect.Of(RunEffectKind.EveryoneLosesHp, 2) }, PublicText = "Quelqu'un a triché." }
                }
            });
            var setups = Enumerable.Range(0, 4).Select(p => new PlayerSetup { PlayerId = p, ClassId = Classes[p] });
            var run = new Run(catalog, 1, setups);
            run.Start();
            WinCurrentCombat(run);
            foreach (int p in run.RewardOffers.Keys.ToList()) run.ChooseReward(p, null);
            int ev = run.PathOptions.ToList().FindIndex(n => n.Def.Kind == NodeKind.Event);
            foreach (HeroState h in run.Heroes) run.ChoosePath(h.PlayerId, ev);
            Assert.Equal(RunPhase.Event, run.Phase);
            run.HeroOf(0).Hp = 10;
            Assert.False(run.ChooseEventOption(0, 2).Ok);
            Assert.True(run.ChooseEventOption(0, 0).Ok);
            Assert.False(run.ChooseEventOption(0, 1).Ok);
            int maxHp = run.HeroOf(1).MaxHp;
            run.ChooseEventOption(1, 1);
            run.ChooseEventOption(2, 0);
            Result r = run.ChooseEventOption(3, 0);
            Assert.Contains(r.Events, e => e.Kind == EventKind.EventResolved);
            Assert.Equal(15, run.HeroOf(0).Hp);
            Assert.Equal(maxHp + 3, run.HeroOf(1).MaxHp);
            Assert.Equal(RunPhase.Camp, run.Phase);
        }

        [Fact]
        public void ForgeCanBurnACurse()
        {
            Run run = NewRun();
            run.Start();
            run.HeroOf(3).Deck.Add("doute");
            WinCurrentCombat(run); SkipRewards(run);
            WinCurrentCombat(run); SkipRewards(run);
            Assert.Equal(RunPhase.Camp, run.Phase);
            Assert.True(run.ChooseCamp(3, CampChoice.Forge, "doute").Ok);
            foreach (HeroState h in run.Heroes.Where(h => h.PlayerId != 3)) run.ChooseCamp(h.PlayerId, CampChoice.Repos);
            Assert.DoesNotContain("doute", run.HeroOf(3).Deck);
            Assert.Equal(4, run.HeroOf(3).Deck.Count);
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
