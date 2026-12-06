using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Xunit;

namespace Deck.Rules.Tests
{
    public class ClassTests
    {
        private static Catalog Content()
        {
            Catalog c = PrototypeContent.Build();
            c.Add(new MonsterDef { Id = "cible", Name = "Cible", Hp = 100, Pattern = new List<MonsterMove> { new MonsterMove { Kind = MoveKind.Attack, Amount = 5 } } });
            c.Add(new MonsterDef { Id = "brute", Name = "Brute", Hp = 100, Pattern = new List<MonsterMove> { new MonsterMove { Kind = MoveKind.Attack, Amount = 34 } } });
            c.Add(new MonsterDef { Id = "mur", Name = "Mur", Hp = 100, Pattern = new List<MonsterMove> { new MonsterMove { Kind = MoveKind.Block, Amount = 1 } } });
            c.Add(new EncounterDef { Id = "cible", Monsters = new List<string> { "cible" } });
            c.Add(new EncounterDef { Id = "brute", Monsters = new List<string> { "brute" } });
            c.Add(new EncounterDef { Id = "mur", Monsters = new List<string> { "mur" } });
            c.Add(new EncounterDef { Id = "deux_murs", Monsters = new List<string> { "mur", "mur" } });
            return c;
        }

        private static Combat Team(string encounter, params string[] classes)
        {
            var combat = new Combat(Content(), 11);
            for (int i = 0; i < classes.Length; i++) combat.AddHero(i, classes[i]).DrawPile.Clear();
            combat.Start(encounter);
            foreach (Hero hero in combat.Heroes) hero.Hand.Clear();
            return combat;
        }

        private static CardInstance Give(Combat combat, int player, string cardId)
        {
            CardInstance card = combat.NewCard(cardId);
            combat.HeroOf(player).Hand.Add(card);
            return card;
        }

        private static void EndAll(Combat combat)
        {
            foreach (Hero hero in combat.Heroes) if (!hero.EndedTurn && !hero.Downed) combat.EndTurn(hero.PlayerId);
        }

        [Theory]
        [InlineData("guerrier", 60)]
        [InlineData("bouffon", 40)]
        [InlineData("pretre", 40)]
        [InlineData("mage", 40)]
        public void EveryClassHasNineCardsCoveringFourTypes(string classId, int hp)
        {
            Catalog catalog = PrototypeContent.Build();
            ClassDef cls = catalog.Classes[classId];
            Assert.Equal(hp, cls.MaxHp);
            Assert.Equal(9, cls.StarterDeck.Count);
            var types = cls.StarterDeck.Select(id => catalog.Cards[id].Type).Distinct().ToList();
            Assert.Contains(CardType.Spell, types);
            Assert.Contains(CardType.Creature, types);
            Assert.Contains(CardType.Equipment, types);
            Assert.Contains(CardType.Reaction, types);
        }

        [Fact]
        public void MonsterHpScalesWithPlayers()
        {
            Assert.Equal(22, Combat.ScaleHp(22, 1));
            Assert.Equal(68, Combat.ScaleHp(22, 4));
        }

        [Fact]
        public void MarkSynergyBetweenJesterMageAndWarrior()
        {
            Combat combat = Team("deux_murs", "bouffon", "mage", "guerrier");
            Monster a = combat.Monsters[0];
            Monster b = combat.Monsters[1];
            int start = a.Hp;
            combat.Play(0, Give(combat, 0, "marque_du_fou").Id, a.Id);
            combat.Play(0, Give(combat, 0, "marque_du_fou").Id, b.Id);
            combat.Play(1, Give(combat, 1, "detonation").Id);
            Assert.Equal(start - 3 - 6, a.Hp);
            Assert.Equal(start - 3 - 6, b.Hp);
            combat.Play(0, Give(combat, 0, "marque_du_fou").Id, a.Id);
            combat.Play(2, Give(combat, 2, "fracas").Id, a.Id);
            Assert.Equal(start - 3 - 6 - 3 - 24, a.Hp);
        }

        [Fact]
        public void GrelotsMarkOnlyOncePerTurn()
        {
            Combat combat = Team("mur", "bouffon");
            Monster m = combat.Monsters[0];
            combat.Play(0, Give(combat, 0, "grelots").Id);
            combat.Play(0, Give(combat, 0, "pichenette").Id, m.Id);
            combat.Play(0, Give(combat, 0, "pichenette").Id, m.Id);
            Assert.Equal(1, m.Marks);
            combat.EndTurn(0);
            combat.Play(0, Give(combat, 0, "pichenette").Id, m.Id);
            Assert.Equal(2, m.Marks);
        }

        [Fact]
        public void RatMarksEverySecondAttackAndFamiliarHitsHarderOnMarks()
        {
            Combat combat = Team("mur", "bouffon", "mage");
            Monster m = combat.Monsters[0];
            int start = m.Hp;
            combat.Play(0, Give(combat, 0, "rat_de_poche").Id);
            EndAll(combat);
            Assert.Equal(0, m.Marks);
            EndAll(combat);
            Assert.Equal(1, m.Marks);
            combat.Play(1, Give(combat, 1, "familier_de_verre").Id);
            EndAll(combat);
            Assert.True(start > m.Hp);
            Assert.Contains(combat.Log, e => e.Kind == EventKind.Damaged && e.Text.StartsWith("Familier de verre inflige"));
        }

        [Fact]
        public void PriestShieldsAnAlly()
        {
            Combat combat = Team("cible", "pretre", "mage");
            Hero mage = combat.HeroOf(1);
            combat.Play(0, Give(combat, 0, "priere").Id, mage.Id);
            Assert.Equal(5, mage.Block);
            combat.Play(0, Give(combat, 0, "egide").Id);
            Assert.Equal(9, mage.Block);
            Assert.Equal(4, combat.HeroOf(0).Block);
        }

        [Fact]
        public void ChapeletGivesBlockEachTurn()
        {
            Combat combat = Team("mur", "pretre", "guerrier");
            Hero warrior = combat.HeroOf(1);
            combat.Play(0, Give(combat, 0, "chapelet").Id, warrior.Id);
            EndAll(combat);
            Assert.Equal(2, warrior.Block);
        }

        [Fact]
        public void CherubinHealsMostWoundedAtEndOfTurn()
        {
            Combat combat = Team("mur", "pretre", "mage");
            Hero mage = combat.HeroOf(1);
            mage.Hp = 30;
            combat.Play(0, Give(combat, 0, "cherubin").Id);
            EndAll(combat);
            Assert.Equal(32, mage.Hp);
        }

        [Fact]
        public void IntercessionSavesAllyBelowTenHp()
        {
            Combat combat = Team("brute", "pretre");
            Hero priest = combat.HeroOf(0);
            combat.Play(0, Give(combat, 0, "intercession").Id, priest.Id);
            combat.EndTurn(0);
            Assert.Equal(40 - 34 + 5, priest.Hp);
        }

        [Fact]
        public void CrocEnJambeProtectsAllyAndMarksAttacker()
        {
            Combat combat = Team("cible", "bouffon", "mage");
            Hero mage = combat.HeroOf(1);
            Monster m = combat.Monsters[0];
            combat.Play(0, Give(combat, 0, "croc_en_jambe").Id, mage.Id);
            m.IntentTarget = mage;
            EndAll(combat);
            Assert.Equal(40 - (combat.ScaleDamage(5) - 4), mage.Hp);
            Assert.Equal(1, m.Marks);
        }

        [Fact]
        public void BatonFeleMakesFirstSpellCheaper()
        {
            Combat combat = Team("mur", "mage");
            Hero mage = combat.HeroOf(0);
            combat.Play(0, Give(combat, 0, "baton_fele").Id);
            combat.EndTurn(0);
            Assert.Equal(0, combat.CostOf(mage, combat.Catalog.Cards["etincelle"]));
            combat.Play(0, Give(combat, 0, "etincelle").Id, combat.Monsters[0].Id);
            Assert.Equal(3, mage.Energy);
            Assert.Equal(1, combat.CostOf(mage, combat.Catalog.Cards["etincelle"]));
        }

        [Fact]
        public void ContreSortWardsAnAllyUntilMonstersAct()
        {
            Combat combat = Team("mur", "mage", "pretre");
            Hero priest = combat.HeroOf(1);
            combat.Play(0, Give(combat, 0, "contre_sort").Id, priest.Id);
            Assert.Equal(1, priest.Ward);
            EndAll(combat);
            Assert.Equal(0, priest.Ward);
        }

        [Fact]
        public void FourClassesWithRandomBotsFinishCombats()
        {
            int wins = 0;
            for (ulong seed = 1; seed <= 200; seed++)
            {
                var combat = new Combat(PrototypeContent.Build(), seed);
                string[] classes = { "guerrier", "bouffon", "pretre", "mage" };
                for (int i = 0; i < 4; i++) combat.AddHero(i, classes[i]);
                combat.Start("combat_1");
                var bot = new Rng(seed);
                while (!combat.Over && combat.Round < 60)
                    foreach (Hero hero in combat.Heroes.ToList()) RandomBot.PlayTurn(combat, hero.PlayerId, bot);
                Assert.True(combat.Over);
                if (combat.Phase == Phase.Victory) wins++;
            }
            Assert.InRange(wins, 1, 200);
        }
    }
}
