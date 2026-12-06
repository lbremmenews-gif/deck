using System.Collections.Generic;

namespace Deck.Rules
{
    public static class PrototypeContent
    {
        public static Catalog Build()
        {
            var c = new Catalog();
            AddWarrior(c);
            AddJester(c);
            AddPriest(c);
            AddMage(c);
            AddCurses(c);
            AddMonsters(c);
            return c;
        }

        private static void AddWarrior(Catalog c)
        {
            c.Add(Spell("taille", "Taille", "6 dégâts.", 1, TargetKind.Enemy, EffectDef.Of(EffectKind.Damage, 6)));
            c.Add(Spell("bouclier", "Bouclier", "6 bouclier sur soi.", 1, TargetKind.Self, EffectDef.Of(EffectKind.Block, 6, Selector.Self)));
            c.Add(Spell("defi", "Défi", "Provocation : tous les monstres te ciblent ce tour. +4 bouclier.", 1, TargetKind.Self,
                EffectDef.Of(EffectKind.Taunt, 0, Selector.Self), EffectDef.Of(EffectKind.Block, 4, Selector.Self)));
            c.Add(Spell("fracas", "Fracas", "12 dégâts, doublés si la cible est marquée (consomme la Marque).", 2, TargetKind.Enemy,
                new EffectDef { Kind = EffectKind.Damage, Amount = 12, MarkedMultiplier = 2, ConsumeMark = true }));
            c.Add(Creature("chien_de_guerre", "Chien de guerre", "Créature : 8 PV, provocation, attaque 3.", 2,
                new CreatureDef { Hp = 8, Attack = 3, Taunt = true }));
            c.Add(Equipment("brassard", "Brassard", "Sur un allié : +3 bouclier chaque fois qu'il est attaqué.", 1,
                Triggered(TriggerKind.Attacked, EffectDef.Of(EffectKind.Block, 3, Selector.Bearer))));
            c.Add(Reaction("riposte", "Riposte", "Quand tu es attaqué ce tour : 5 dégâts à l'attaquant.", 1, TargetKind.Self,
                Triggered(TriggerKind.AfterAttacked, EffectDef.Of(EffectKind.Damage, 5, Selector.Attacker))));
            c.Add(Class("guerrier", "Guerrier", 60, "taille", "taille", "bouclier", "bouclier", "defi", "fracas", "chien_de_guerre", "brassard", "riposte"));
        }

        private static void AddJester(Catalog c)
        {
            c.Add(Spell("pichenette", "Pichenette", "5 dégâts.", 1, TargetKind.Enemy, EffectDef.Of(EffectKind.Damage, 5)));
            c.Add(Spell("esquive", "Esquive", "5 bouclier sur soi.", 1, TargetKind.Self, EffectDef.Of(EffectKind.Block, 5, Selector.Self)));
            c.Add(Spell("marque_du_fou", "Marque du fou", "3 dégâts et pose 1 Marque.", 1, TargetKind.Enemy,
                EffectDef.Of(EffectKind.Damage, 3), EffectDef.Of(EffectKind.Mark, 1)));
            c.Add(Creature("rat_de_poche", "Rat de poche", "Créature : 4 PV, attaque 2, pose 1 Marque une attaque sur deux.", 1,
                new CreatureDef { Hp = 4, Attack = 2, MarkEvery = 2 }));
            var grelots = Triggered(TriggerKind.DealtDamage, EffectDef.Of(EffectKind.Mark, 1, Selector.Attacker));
            grelots.OncePerTurn = true;
            c.Add(Equipment("grelots", "Grelots", "Sur soi : ta première carte de dégâts de chaque tour pose 1 Marque.", 1, grelots, TargetKind.Self));
            c.Add(Reaction("croc_en_jambe", "Croc-en-jambe", "Sur un allié : quand il est attaqué ce tour, +4 bouclier et Marque sur l'attaquant.", 1, TargetKind.Ally,
                Triggered(TriggerKind.Attacked, EffectDef.Of(EffectKind.Block, 4, Selector.Bearer), EffectDef.Of(EffectKind.Mark, 1, Selector.Attacker))));
            c.Add(Class("bouffon", "Bouffon", 40, "pichenette", "pichenette", "pichenette", "esquive", "esquive", "marque_du_fou", "rat_de_poche", "grelots", "croc_en_jambe"));
        }

        private static void AddPriest(Catalog c)
        {
            c.Add(Spell("frappe_sainte", "Frappe sainte", "5 dégâts.", 1, TargetKind.Enemy, EffectDef.Of(EffectKind.Damage, 5)));
            c.Add(Spell("priere", "Prière", "5 bouclier sur un allié.", 1, TargetKind.Ally, EffectDef.Of(EffectKind.Block, 5)));
            c.Add(Spell("egide", "Égide partagée", "4 bouclier sur chaque héros.", 2, TargetKind.None, EffectDef.Of(EffectKind.Block, 4, Selector.AllHeroes)));
            c.Add(Spell("benediction", "Bénédiction", "Soigne 6 PV à un allié.", 1, TargetKind.Ally, EffectDef.Of(EffectKind.Heal, 6)));
            c.Add(Creature("cherubin", "Chérubin", "Créature : 3 PV ; en fin de tour, soigne 2 PV à l'allié le plus blessé.", 1,
                new CreatureDef { Hp = 3, Attack = 0, Ability = Triggered(TriggerKind.TurnEnd, EffectDef.Of(EffectKind.Heal, 2, Selector.MostWoundedAlly)) }));
            c.Add(Equipment("chapelet", "Chapelet", "Sur un allié : +2 bouclier au début de chaque tour.", 1,
                Triggered(TriggerKind.TurnStart, EffectDef.Of(EffectKind.Block, 2, Selector.Bearer))));
            var intercession = Triggered(TriggerKind.AfterAttacked, EffectDef.Of(EffectKind.Heal, 5, Selector.Bearer));
            intercession.OnlyIfHpBelow = 10;
            c.Add(Reaction("intercession", "Intercession", "Sur un allié : s'il passe sous 10 PV ce tour, il récupère 5 PV.", 0, TargetKind.Ally, intercession));
            c.Add(Class("pretre", "Prêtre", 40, "frappe_sainte", "frappe_sainte", "priere", "priere", "egide", "benediction", "cherubin", "chapelet", "intercession"));
        }

        private static void AddMage(Catalog c)
        {
            c.Add(Spell("etincelle", "Étincelle", "6 dégâts.", 1, TargetKind.Enemy, EffectDef.Of(EffectKind.Damage, 6)));
            c.Add(Spell("garde", "Garde", "5 bouclier sur soi.", 1, TargetKind.Self, EffectDef.Of(EffectKind.Block, 5, Selector.Self)));
            c.Add(Spell("detonation", "Détonation", "Consomme toutes les Marques des ennemis : 6 dégâts par Marque.", 1, TargetKind.None,
                EffectDef.Of(EffectKind.DamagePerMark, 6, Selector.AllEnemies)));
            c.Add(Creature("familier_de_verre", "Familier de verre", "Créature : 2 PV, attaque 2, ou 4 si la cible est marquée.", 1,
                new CreatureDef { Hp = 2, Attack = 2, MarkedMultiplier = 2 }));
            c.Add(Equipment("baton_fele", "Bâton fêlé", "Sur soi : ton premier Sort de chaque tour coûte 1 de moins.", 1,
                Triggered(TriggerKind.TurnStart, EffectDef.Of(EffectKind.SpellDiscount, 1, Selector.Bearer)), TargetKind.Self));
            c.Add(Reaction("contre_sort", "Contre-sort", "Sur un allié : annule le prochain mauvais sort qui le vise.", 1, TargetKind.Ally,
                null, EffectDef.Of(EffectKind.Ward, 1)));
            c.Add(Class("mage", "Mage", 40, "etincelle", "etincelle", "garde", "garde", "detonation", "familier_de_verre", "baton_fele", "contre_sort", "etincelle"));
        }

        private static void AddCurses(Catalog c)
        {
            c.Add(new CardDef { Id = "doute", Name = "Doute", Text = "Malédiction. Injouable.", Type = CardType.Curse });
        }

        private static void AddMonsters(Catalog c)
        {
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
        }

        private static ClassDef Class(string id, string name, int hp, params string[] deck)
        {
            return new ClassDef { Id = id, Name = name, MaxHp = hp, StarterDeck = new List<string>(deck) };
        }

        private static CardDef Spell(string id, string name, string text, int cost, TargetKind target, params EffectDef[] effects)
        {
            return new CardDef { Id = id, Name = name, Text = text, Cost = cost, Type = CardType.Spell, Target = target, Effects = new List<EffectDef>(effects) };
        }

        private static CardDef Creature(string id, string name, string text, int cost, CreatureDef creature)
        {
            creature.Id = id;
            creature.Name = name;
            return new CardDef { Id = id, Name = name, Text = text, Cost = cost, Type = CardType.Creature, Target = TargetKind.None, Creature = creature };
        }

        private static CardDef Equipment(string id, string name, string text, int cost, TriggeredDef ability, TargetKind target = TargetKind.Ally)
        {
            return new CardDef { Id = id, Name = name, Text = text, Cost = cost, Type = CardType.Equipment, Target = target, Ability = ability };
        }

        private static CardDef Reaction(string id, string name, string text, int cost, TargetKind target, TriggeredDef ability, params EffectDef[] effects)
        {
            return new CardDef { Id = id, Name = name, Text = text, Cost = cost, Type = CardType.Reaction, Target = target, Ability = ability, Effects = new List<EffectDef>(effects) };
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
