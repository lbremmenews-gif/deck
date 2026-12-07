using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Arcana
{
    public enum AEvent
    {
        CombatStarted, RoundStarted, IntentSet, PowerActivated, Damaged, ArmorGained, Healed, SuitApplied, SuitsConsumed,
        Reaction, GrandArcane, Stunned, Weakened, Taunting, IntentSwapped, CooldownChanged, Cursed, Cleansed, DeathWarded,
        DebtCollected, Downed, FoeDied, ShopOpened, GraftTaken, ShadowStruck, Sabotage, MonsterTurn, Purged, Dissonance,
        Victory, Defeat, Error
    }

    public sealed class ArcanaEvent
    {
        public AEvent Kind;
        public Visibility Visibility = Visibility.Public;
        public int ForPlayer = -1;
        public int Actor = -1;
        public int Target = -1;
        public int Amount;
        public string Vfx;
        public string Text;

        public override string ToString() => Text ?? Kind.ToString();
    }

    public sealed class CardSlot
    {
        public int Index;
        public PowerCard Card;
        public int Cooldown;
        public bool Cursed;
        public readonly List<Graft> Grafts = new List<Graft>();

        public bool Ready => Cooldown <= 0;
        public bool PassiveActive => !Cursed && Card.Passive != PassiveKind.None;
        public int EffectiveCooldown => System.Math.Max(1, Card.Cooldown + Grafts.Sum(g => g.CooldownDelta) + (Cursed ? 1 : 0));
        public bool Has(GraftFlag flag) => Grafts.Any(g => (g.Flags & flag) != 0);
    }

    public abstract class Fighter
    {
        public int Id;
        public string Name;
        public int Hp;
        public int MaxHp;
        public int Armor;
        public bool Alive => Hp > 0;
    }

    public sealed class HeroUnit : Fighter
    {
        public int PlayerId;
        public HeroClass Class;
        public readonly List<CardSlot> Slots = new List<CardSlot>();
        public bool Taunt;
        public int Rage;
        public int Empower;
        public bool DeathWard;
        public bool Ended;
        public int LastHealTarget = -1;
        public int ActivationsThisRound;
        public bool FauxPas;
        public bool BelowHalfTriggered;
        public bool LowTriggeredThisRound;
        public List<Graft> ShopOffer = new List<Graft>();
        public int DamageDealt;
        public int HealingDone;
        public int ArmorGiven;
        public int SuitsApplied;
        public int SuitsConsumedEarly;

        public IEnumerable<CardSlot> ActivePassives(PassiveKind kind) => Slots.Where(s => s.PassiveActive && s.Card.Passive == kind)
            .Concat(Slots.SelectMany(s => s.Grafts.Where(g => g.Passive == kind).Select(_ => s)));

        public int PassiveSum(PassiveKind kind)
        {
            int sum = Slots.Where(s => s.PassiveActive && s.Card.Passive == kind).Sum(s => s.Card.PassiveValue);
            sum += Slots.SelectMany(s => s.Grafts).Where(g => g.Passive == kind).Sum(g => g.PassiveValue);
            return sum;
        }

        public bool HasPassive(PassiveKind kind) => PassiveSum(kind) > 0 || ActivePassives(kind).Any();
    }

    public sealed class FoeUnit : Fighter
    {
        public Foe Def;
        public readonly int[] Suits = new int[4];
        public int PatternIndex;
        public Move Intent;
        public int IntentTarget = -1;
        public int RedirectTo = -1;
        public bool Stunned;
        public int WeakPercent;
        public int Strength;
        public bool Enraged;
        public readonly HashSet<int> AveuHealed = new HashSet<int>();

        public int SuitTypes => Suits.Count(s => s > 0);
        public int SuitTotal => Suits.Sum();
        public int this[Suit s] { get => Suits[(int)s]; set => Suits[(int)s] = System.Math.Max(0, value); }
        public List<Move> CurrentPattern => Enraged && Def.EnragePattern.Count > 0 ? Def.EnragePattern : Def.Pattern;
    }

    public sealed class SlotLoadout
    {
        public string CardId;
        public List<string> Grafts = new List<string>();
    }

    public sealed class HeroLoadout
    {
        public int PlayerId;
        public string ClassId;
        public int Hp;
        public int MaxHp;
        public List<SlotLoadout> Slots = new List<SlotLoadout>();

        public static HeroLoadout Starter(ArcanaCatalog cat, int playerId, string classId)
        {
            HeroClass cls = cat.Classes[classId];
            var l = new HeroLoadout { PlayerId = playerId, ClassId = classId, Hp = cls.MaxHp, MaxHp = cls.MaxHp };
            foreach (string id in cls.Cards) l.Slots.Add(new SlotLoadout { CardId = id });
            return l;
        }
    }
}
