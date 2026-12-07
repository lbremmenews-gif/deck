using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Xunit;

namespace Deck.Rules.Tests
{
    public class CombatTests
    {
        private static Catalog Content()
        {
            Catalog c = PrototypeContent.Build();
            c.Add(new MonsterDef { Id = "cible", Name = "Cible", Hp = 100, Pattern = new List<MonsterMove> { new MonsterMove { Kind = MoveKind.Attack, Amount = 5 } } });
            c.Add(new MonsterDef { Id = "mur", Name = "Mur", Hp = 100, Pattern = new List<MonsterMove> { new MonsterMove { Kind = MoveKind.Block, Amount = 1 } } });
            c.Add(new MonsterDef { Id = "fragile", Name = "Fragile", Hp = 5, Pattern = new List<MonsterMove> { new MonsterMove { Kind = MoveKind.Attack, Amount = 1 } } });
            c.Add(new EncounterDef { Id = "cible", Monsters = new List<string> { "cible" } });
            c.Add(new EncounterDef { Id = "mur", Monsters = new List<string> { "mur" } });
            c.Add(new EncounterDef { Id = "fragile", Monsters = new List<string> { "fragile" } });
            return c;
        }

        private static Combat Setup(string encounter, params string[] hand)
        {
            var combat = new Combat(Content(), 42);
            Hero hero = combat.AddHero(0, "guerrier");
            hero.DrawPile.Clear();
            combat.Start(encounter);
            GiveHand(combat, hero, hand);
            return combat;
        }

        private static void GiveHand(Combat combat, Hero hero, params string[] cards)
        {
            hero.Hand.Clear();
            foreach (string id in cards) hero.Hand.Add(combat.NewCard(id));
        }

        private static CardInstance Card(Hero hero, string id) => hero.Hand.First(c => c.Def.Id == id);

        [Fact]
        public void StartPutsTheWholeDeckInHandAndGivesThreeEnergy()
        {
            var combat = new Combat(Content(), 1);
            Hero hero = combat.AddHero(0, "guerrier");
            combat.Start("combat_1");
            Assert.Equal(Phase.PlayerTurn, combat.Phase);
            Assert.Equal(4, hero.Hand.Count);
            Assert.Empty(hero.DrawPile);
            Assert.Equal(3, hero.Energy);
            Assert.All(combat.Monsters, m => Assert.NotNull(m.Intent));
        }

        [Fact]
        public void PlayingAttackDealsDamageAndCostsEnergy()
        {
            Combat combat = Setup("cible", "taille");
            Hero hero = combat.Heroes[0];
            Monster monster = combat.Monsters[0];
            Result r = combat.Play(0, Card(hero, "taille").Id, monster.Id);
            Assert.True(r.Ok, r.Error);
            Assert.Equal(94, monster.Hp);
            Assert.Equal(2, hero.Energy);
            Assert.Empty(hero.Hand);
            Assert.Single(hero.DiscardPile);
        }

        [Fact]
        public void InvalidPlaysAreRejectedWithoutChangingState()
        {
            Combat combat = Setup("cible", "fracas", "fracas", "taille");
            Hero hero = combat.Heroes[0];
            Monster monster = combat.Monsters[0];
            Assert.False(combat.Play(0, Card(hero, "taille").Id, hero.Id).Ok);
            Assert.False(combat.Play(0, 9999, monster.Id).Ok);
            Assert.False(combat.Play(1, Card(hero, "taille").Id, monster.Id).Ok);
            Assert.True(combat.Play(0, hero.Hand[0].Id, monster.Id).Ok);
            Assert.False(combat.Play(0, Card(hero, "fracas").Id, monster.Id).Ok);
            Assert.Equal(1, hero.Energy);
        }

        [Fact]
        public void BlockAbsorbsMonsterDamage()
        {
            Combat combat = Setup("cible", "bouclier");
            Hero hero = combat.Heroes[0];
            combat.Play(0, Card(hero, "bouclier").Id);
            combat.EndTurn(0);
            Assert.Equal(60, hero.Hp);
            Assert.Equal(2, combat.Round);
            Assert.Equal(0, hero.Block);
        }

        [Fact]
        public void MonstersWaitForEveryPlayer()
        {
            var combat = new Combat(Content(), 3);
            combat.AddHero(0, "guerrier");
            combat.AddHero(1, "guerrier");
            combat.Start("cible");
            combat.EndTurn(0);
            Assert.Equal(Phase.PlayerTurn, combat.Phase);
            Assert.Equal(1, combat.Round);
            Assert.False(combat.EndTurn(0).Ok);
            combat.EndTurn(1);
            Assert.Equal(2, combat.Round);
        }

        [Fact]
        public void DefiPullsAttackAwayFromIntendedTarget()
        {
            for (ulong seed = 1; seed < 40; seed++)
            {
                var combat = new Combat(Content(), seed);
                Hero warrior = combat.AddHero(0, "guerrier");
                Hero other = combat.AddHero(1, "guerrier");
                combat.Start("cible");
                if (combat.Monsters[0].IntentTarget != other) continue;
                GiveHand(combat, warrior, "defi");
                combat.Play(0, Card(warrior, "defi").Id);
                combat.EndTurn(0);
                combat.EndTurn(1);
                Assert.Equal(60, other.Hp);
                Assert.Equal(60 - (combat.ScaleDamage(5) - 4), warrior.Hp);
                return;
            }
            Assert.Fail("Aucune graine ne cible l'autre héros.");
        }

        [Fact]
        public void FracasDoublesOnMarkedTargetAndConsumesMark()
        {
            Combat combat = Setup("cible", "marque_du_fou", "fracas");
            Hero hero = combat.Heroes[0];
            Monster monster = combat.Monsters[0];
            combat.Play(0, Card(hero, "marque_du_fou").Id, monster.Id);
            Assert.Equal(1, monster.Marks);
            combat.Play(0, Card(hero, "fracas").Id, monster.Id);
            Assert.Equal(100 - 3 - 24, monster.Hp);
            Assert.Equal(0, monster.Marks);
        }

        [Fact]
        public void DetonationDealsDamagePerMark()
        {
            Combat combat = Setup("cible", "marque_du_fou", "marque_du_fou", "detonation");
            Hero hero = combat.Heroes[0];
            Monster monster = combat.Monsters[0];
            combat.Play(0, hero.Hand[0].Id, monster.Id);
            combat.Play(0, hero.Hand[0].Id, monster.Id);
            combat.Play(0, Card(hero, "detonation").Id);
            Assert.Equal(100 - 6 - 12, monster.Hp);
            Assert.Equal(0, monster.Marks);
        }

        [Fact]
        public void BrassardGivesBlockWhenBearerIsAttacked()
        {
            Combat combat = Setup("cible", "brassard");
            Hero hero = combat.Heroes[0];
            combat.Play(0, Card(hero, "brassard").Id, hero.Id);
            Assert.Single(hero.Removed);
            combat.EndTurn(0);
            Assert.Equal(58, hero.Hp);
            combat.EndTurn(0);
            Assert.Equal(56, hero.Hp);
        }

        [Fact]
        public void RiposteHitsAttackerOnceThenDisarms()
        {
            Combat combat = Setup("cible", "riposte");
            Hero hero = combat.Heroes[0];
            Monster monster = combat.Monsters[0];
            combat.Play(0, Card(hero, "riposte").Id);
            combat.EndTurn(0);
            Assert.Equal(95, monster.Hp);
            Assert.DoesNotContain(hero.Attachments, a => a.IsReaction);
            combat.EndTurn(0);
            Assert.Equal(95, monster.Hp);
        }

        [Fact]
        public void ChienDeGuerreTauntsAndAttacks()
        {
            Combat combat = Setup("cible", "chien_de_guerre");
            Hero hero = combat.Heroes[0];
            Monster monster = combat.Monsters[0];
            combat.Play(0, Card(hero, "chien_de_guerre").Id);
            Creature dog = Assert.Single(combat.Creatures);
            combat.EndTurn(0);
            Assert.Equal(97, monster.Hp);
            Assert.Equal(3, dog.Hp);
            Assert.Equal(60, hero.Hp);
            combat.EndTurn(0);
            Assert.False(dog.Alive);
            Assert.Equal(60, hero.Hp);
        }

        [Fact]
        public void VictoryRaisesDownedHeroesAtOneHp()
        {
            var combat = new Combat(Content(), 5);
            Hero a = combat.AddHero(0, "guerrier");
            Hero b = combat.AddHero(1, "guerrier", 1);
            b.Hp = 0;
            combat.Start("fragile");
            combat.Monsters[0].Hp = 5;
            Assert.True(b.EndedTurn);
            GiveHand(combat, a, "taille");
            combat.Play(0, Card(a, "taille").Id, combat.Monsters[0].Id);
            Assert.Equal(Phase.Victory, combat.Phase);
            Assert.Equal(1, b.Hp);
            Assert.False(combat.EndTurn(0).Ok);
        }

        [Fact]
        public void DefeatWhenAllHeroesAreDown()
        {
            var combat = new Combat(Content(), 5);
            Hero hero = combat.AddHero(0, "guerrier", 5);
            combat.Start("cible");
            combat.EndTurn(0);
            Assert.Equal(Phase.Defeat, combat.Phase);
            Assert.True(hero.Downed);
        }

        [Fact]
        public void CurseIsUnplayable()
        {
            Combat combat = Setup("cible", "doute");
            Hero hero = combat.Heroes[0];
            Assert.False(combat.Play(0, Card(hero, "doute").Id).Ok);
        }

        [Fact]
        public void TheWholeDeckComesBackInHandEveryTurn()
        {
            var combat = new Combat(Content(), 9);
            Hero hero = combat.AddHero(0, "guerrier");
            combat.Start("mur");
            combat.Play(0, hero.Hand.First(c => c.Def.Id == "taille").Id, combat.Monsters[0].Id);
            for (int i = 0; i < 4; i++) combat.EndTurn(0);
            Assert.Equal(4, hero.Hand.Count);
            Assert.Empty(hero.DrawPile);
            Assert.Empty(hero.DiscardPile);
        }

        [Fact]
        public void SameSeedGivesSameGame()
        {
            Assert.Equal(Simulate(77), Simulate(77));
            Assert.NotEqual(Simulate(77), Simulate(78));
        }

        [Fact]
        public void PrivateEventsOnlyReachTheirPlayer()
        {
            var combat = new Combat(Content(), 1);
            combat.AddHero(0, "guerrier");
            combat.AddHero(1, "guerrier");
            Result r = combat.Start("cible");
            List<GameEvent> forOne = Combat.VisibleTo(r.Events, 1);
            Assert.DoesNotContain(forOne, e => e.Kind == EventKind.CardDrawn && e.ForPlayer == 0);
            Assert.Contains(forOne, e => e.Kind == EventKind.CardDrawn && e.ForPlayer == 1);
        }

        private static string Simulate(ulong seed)
        {
            var combat = new Combat(Content(), seed);
            combat.AddHero(0, "guerrier");
            combat.AddHero(1, "guerrier");
            combat.Start("combat_1");
            var bot = new Rng(seed);
            while (!combat.Over && combat.Round < 50)
                foreach (Hero hero in combat.Heroes.ToList()) RandomBot.PlayTurn(combat, hero.PlayerId, bot);
            return string.Join("\n", combat.Log.Select(e => e.Text));
        }
    }
}
