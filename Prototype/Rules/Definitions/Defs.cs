using System.Collections.Generic;

namespace Deck.Rules
{
    public sealed class EffectDef
    {
        public EffectKind Kind;
        public int Amount;
        public Selector Target = Selector.ChosenTarget;
        public int MarkedMultiplier = 1;
        public bool ConsumeMark;
        public string RefId;

        public static EffectDef Of(EffectKind kind, int amount, Selector target = Selector.ChosenTarget)
        {
            return new EffectDef { Kind = kind, Amount = amount, Target = target };
        }
    }

    public sealed class TriggeredDef
    {
        public TriggerKind Trigger;
        public bool OncePerTurn;
        public int OnlyIfHpBelow;
        public List<EffectDef> Effects = new List<EffectDef>();
    }

    public sealed class CreatureDef
    {
        public string Id;
        public string Name;
        public int Hp;
        public int Attack;
        public bool Taunt;
        public int MarkEvery;
        public int MarkedMultiplier = 1;
        public TriggeredDef Ability;
    }

    public sealed class CardDef
    {
        public string Id;
        public string Name;
        public string Text;
        public int Cost;
        public CardType Type;
        public TargetKind Target;
        public List<EffectDef> Effects = new List<EffectDef>();
        public CreatureDef Creature;
        public TriggeredDef Ability;

        public bool Playable => Type != CardType.Curse;
    }

    public sealed class MonsterMove
    {
        public MoveKind Kind;
        public int Amount;
        public int Hits = 1;
    }

    public sealed class MonsterDef
    {
        public string Id;
        public string Name;
        public int Hp;
        public List<MonsterMove> Pattern = new List<MonsterMove>();
    }

    public sealed class ClassDef
    {
        public string Id;
        public string Name;
        public int MaxHp;
        public List<string> StarterDeck = new List<string>();
    }

    public sealed class EncounterDef
    {
        public string Id;
        public List<string> Monsters = new List<string>();
    }

    public sealed class Catalog
    {
        public readonly Dictionary<string, CardDef> Cards = new Dictionary<string, CardDef>();
        public readonly Dictionary<string, MonsterDef> Monsters = new Dictionary<string, MonsterDef>();
        public readonly Dictionary<string, ClassDef> Classes = new Dictionary<string, ClassDef>();
        public readonly Dictionary<string, EncounterDef> Encounters = new Dictionary<string, EncounterDef>();

        public Catalog Add(CardDef card) { Cards[card.Id] = card; return this; }
        public Catalog Add(MonsterDef monster) { Monsters[monster.Id] = monster; return this; }
        public Catalog Add(ClassDef cls) { Classes[cls.Id] = cls; return this; }
        public Catalog Add(EncounterDef encounter) { Encounters[encounter.Id] = encounter; return this; }
    }
}
