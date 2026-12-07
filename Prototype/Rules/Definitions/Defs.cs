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
        public List<EffectDef> OnDraw = new List<EffectDef>();
        public List<EffectDef> EndOfTurnInHand = new List<EffectDef>();

        public bool Playable => Type != CardType.Curse;
    }

    public sealed class MonsterMove
    {
        public MoveKind Kind;
        public int Amount;
        public int Hits = 1;
        public ShadowKind Shadow;
    }

    public sealed class MonsterDef
    {
        public string Id;
        public string Name;
        public int Hp;
        public bool HiddenIntent;
        public List<MonsterMove> Pattern = new List<MonsterMove>();
    }

    public sealed class ClassDef
    {
        public string Id;
        public string Name;
        public int MaxHp;
        public List<string> StarterDeck = new List<string>();
    }

    public enum NodeKind { Combat, Camp, Boss }

    public enum ObjectiveKind { AllyDowned, TeamUnderHalf, BossLongFight, AllyTwoCurses, InnocentTwoVotes, CreatureDiesSameTurn, NobodyWatches, TraitorMostHealed }

    public sealed class ObjectiveDef
    {
        public string Id;
        public string Text;
        public int Points;
        public ObjectiveKind Kind;
    }

    public sealed class NodeDef
    {
        public NodeKind Kind;
        public string EncounterId;
    }

    public sealed class ChapterDef
    {
        public string Name;
        public int StrengthPercent = 100;
        public List<NodeDef> Nodes = new List<NodeDef>();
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

        public CardDef Card(string id)
        {
            if (Cards.TryGetValue(id, out CardDef card)) return card;
            if (!Upgrades.IsUpgraded(id)) throw new KeyNotFoundException("Carte inconnue : " + id);
            CardDef upgraded = Upgrades.Build(Card(id.Substring(0, id.Length - Upgrades.Suffix.Length)));
            Cards[id] = upgraded;
            return upgraded;
        }

        public readonly Dictionary<string, List<string>> RewardPools = new Dictionary<string, List<string>>();
        public readonly List<ChapterDef> Chapters = new List<ChapterDef>();
        public readonly List<string> CurseIds = new List<string>();
        public readonly List<ObjectiveDef> Objectives = new List<ObjectiveDef>();
        public Catalog Add(MonsterDef monster) { Monsters[monster.Id] = monster; return this; }
        public Catalog Add(ClassDef cls) { Classes[cls.Id] = cls; return this; }
        public Catalog Add(EncounterDef encounter) { Encounters[encounter.Id] = encounter; return this; }
    }
}
