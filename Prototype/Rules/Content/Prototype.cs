using System.Collections.Generic;

namespace Deck.Rules
{
    public static class PrototypeContent
    {
        public static Catalog Build()
        {
            var c = new Catalog();

            c.Add(Spell("taille", "Taille", "6 dégâts.", 1, TargetKind.Enemy, EffectDef.Of(EffectKind.Damage, 6)));
            c.Add(Spell("bouclier", "Bouclier", "6 bouclier sur soi.", 1, TargetKind.Self, EffectDef.Of(EffectKind.Block, 6, Selector.Self)));
            c.Add(Spell("defi", "Défi", "Provocation : tous les monstres te ciblent ce tour. +4 bouclier.", 1, TargetKind.Self,
                EffectDef.Of(EffectKind.Taunt, 0, Selector.Self), EffectDef.Of(EffectKind.Block, 4, Selector.Self)));
            c.Add(Spell("fracas", "Fracas", "12 dégâts, doublés si la cible est marquée (consomme la Marque).", 2, TargetKind.Enemy,
                new EffectDef { Kind = EffectKind.Damage, Amount = 12, MarkedMultiplier = 2, ConsumeMark = true }));
            c.Add(new CardDef
            {
                Id = "chien_de_guerre", Name = "Chien de guerre", Text = "Créature : 8 PV, provocation, attaque 3.", Cost = 2,
                Type = CardType.Creature, Target = TargetKind.None,
                Creature = new CreatureDef { Id = "chien_de_guerre", Name = "Chien de guerre", Hp = 8, Attack = 3, Taunt = true }
            });
            c.Add(new CardDef
            {
                Id = "brassard", Name = "Brassard", Text = "Sur un allié : +3 bouclier chaque fois qu'il est attaqué.", Cost = 1,
                Type = CardType.Equipment, Target = TargetKind.Ally,
                Ability = Triggered(TriggerKind.Attacked, EffectDef.Of(EffectKind.Block, 3, Selector.Bearer))
            });
            c.Add(new CardDef
            {
                Id = "riposte", Name = "Riposte", Text = "Réaction : quand tu es attaqué, 5 dégâts à l'attaquant.", Cost = 1,
                Type = CardType.Reaction, Target = TargetKind.Self,
                Ability = Triggered(TriggerKind.AfterAttacked, EffectDef.Of(EffectKind.Damage, 5, Selector.Attacker))
            });

            c.Add(Spell("marque_du_fou", "Marque du fou", "3 dégâts et pose 1 Marque.", 1, TargetKind.Enemy,
                EffectDef.Of(EffectKind.Damage, 3), EffectDef.Of(EffectKind.Mark, 1)));
            c.Add(Spell("detonation", "Détonation", "Consomme les Marques de la cible : 6 dégâts par Marque.", 1, TargetKind.Enemy,
                EffectDef.Of(EffectKind.DamagePerMark, 6)));
            c.Add(Spell("priere", "Prière", "5 bouclier sur un allié.", 1, TargetKind.Ally, EffectDef.Of(EffectKind.Block, 5)));
            c.Add(Spell("benediction", "Bénédiction", "Soigne 6 PV à un allié.", 1, TargetKind.Ally, EffectDef.Of(EffectKind.Heal, 6)));
            c.Add(new CardDef { Id = "doute", Name = "Doute", Text = "Malédiction. Injouable.", Type = CardType.Curse });

            c.Add(new ClassDef
            {
                Id = "guerrier", Name = "Guerrier", MaxHp = 60,
                StarterDeck = new List<string> { "taille", "taille", "bouclier", "bouclier", "defi", "fracas", "chien_de_guerre", "brassard", "riposte" }
            });

            c.Add(new MonsterDef
            {
                Id = "rongeur", Name = "Rongeur", Hp = 22,
                Pattern = new List<MonsterMove> { Attack(7), new MonsterMove { Kind = MoveKind.Block, Amount = 6 }, Attack(4, 2) }
            });
            c.Add(new MonsterDef
            {
                Id = "hurleur", Name = "Hurleur", Hp = 26,
                Pattern = new List<MonsterMove> { new MonsterMove { Kind = MoveKind.AttackAll, Amount = 4 }, Attack(10) }
            });
            c.Add(new EncounterDef { Id = "combat_1", Monsters = new List<string> { "rongeur", "hurleur" } });

            return c;
        }

        private static CardDef Spell(string id, string name, string text, int cost, TargetKind target, params EffectDef[] effects)
        {
            return new CardDef { Id = id, Name = name, Text = text, Cost = cost, Type = CardType.Spell, Target = target, Effects = new List<EffectDef>(effects) };
        }

        private static TriggeredDef Triggered(TriggerKind trigger, params EffectDef[] effects)
        {
            return new TriggeredDef { Trigger = trigger, Effects = new List<EffectDef>(effects) };
        }

        private static MonsterMove Attack(int amount, int hits = 1)
        {
            return new MonsterMove { Kind = MoveKind.Attack, Amount = amount, Hits = hits };
        }
    }
}
