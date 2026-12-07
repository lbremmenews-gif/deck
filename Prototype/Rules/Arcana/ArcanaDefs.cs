using System.Collections.Generic;

namespace Deck.Rules.Arcana
{
    public enum Suit { Epee = 0, Baton = 1, Coupe = 2, Denier = 3 }

    public enum PowerTarget { None, Enemy, Ally, Self, AllEnemies, AllHeroes }

    public enum Sel { Target, Self, AllEnemies, AllHeroes, OtherEnemies, MostWoundedHero }

    public enum Op
    {
        Damage, ApplySuit, Armor, Heal, Taunt, Stun, Weaken, Empower, SwapIntent, CopyLastAllyPower,
        ResolveNow, ReduceCooldowns, Cleanse, DeathWard, CollectDebt, ConsumeSuitBonus, BonusPerSuitType,
        StealArmor, RandomDamage, ReduceAllyLongestCooldown
    }

    public enum PassiveKind
    {
        None, BonusVsAttackIntent, RageOnArmorLoss, StartArmor, ReadyBelowHalf, RevealIntents, HealRotationBonus,
        SuitBonus, ReduceOnAllyLow, ArmorOnDebtCollected, AnonymousFirst, DebtSpreadOnDeath, BurnTickBonus,
        SmokeBonus, StunReactionBonus, ReduceOnReaction, BonusPerSuitTypeOnTarget, ArmorOnActivate,
        HealOnReaction, EmpowerAllyOnHeal, DebtArmorToWounded
    }

    public enum GraftFlag
    {
        None = 0, ConsumeSuitsAfter = 1, RandomTarget = 2, CollectDebtNow = 4, BurnNow = 8, RandomSuit = 16,
        RandomHealTarget = 32, PurifyOthers = 64, SplitSuits = 128
    }

    public enum Needs { Any, Damage, Enemy, Support, LongCooldown }

    public enum Rarity { Commune, Rare, Legendaire }

    public sealed class Fx
    {
        public Op Op;
        public int Amount;
        public int Hits = 1;
        public Sel Sel = Sel.Target;
        public Suit Suit;
        public int Per;

        public Fx Clone() => (Fx)MemberwiseClone();
    }

    public sealed class PowerCard
    {
        public string Id;
        public string ClassId;
        public string Name;
        public string Text;
        public int Cooldown = 1;
        public int StartCooldown;
        public PowerTarget Target;
        public List<Fx> Effects = new List<Fx>();
        public PassiveKind Passive;
        public int PassiveValue;
        public string PassiveName;
        public string PassiveText;
        public bool AppliesSuit;
        public bool IsUltimate;
        public string UpgradeOf;
    }

    public sealed class Graft
    {
        public string Id;
        public string ClassId;
        public string Name;
        public string Text;
        public Rarity Rarity;
        public int CooldownDelta;
        public int DamageBonus;
        public int DamagePercent;
        public int HealBonus;
        public List<Fx> Extra = new List<Fx>();
        public PassiveKind Passive;
        public int PassiveValue;
        public GraftFlag Flags;
        public bool Trap;
        public Needs Needs;
    }

    public enum MoveOp { Attack, AttackAll, Armor, Purge, HealAllies, Jam, JamAll, Dissonance, Shadow, Strengthen }

    public enum ShadowOp { Murmure, Grippe, Dissonance, FauxPas, Malefice }

    public sealed class Move
    {
        public MoveOp Op;
        public int Amount;
        public int Hits = 1;
        public ShadowOp Shadow;

        public bool IsAttack => Op == MoveOp.Attack || Op == MoveOp.AttackAll;
        public int TotalDamage => IsAttack ? Amount * Hits : 0;
    }

    public sealed class Foe
    {
        public string Id;
        public string Name;
        public string Text;
        public int Hp;
        public bool HiddenIntent;
        public bool Unstoppable;
        public bool RandomPattern;
        public List<Move> Pattern = new List<Move>();
        public int EnrageBelowPercent;
        public List<Move> EnragePattern = new List<Move>();
        public Suit? Immune;
    }

    public sealed class HeroClass
    {
        public string Id;
        public string Name;
        public string Animal;
        public string Arcana;
        public int MaxHp;
        public Suit Suit;
        public List<string> Cards = new List<string>();
        public List<string> Loot = new List<string>();
        public List<string> Grafts = new List<string>();
    }

    public sealed class Encounter
    {
        public string Id;
        public string Name;
        public bool Elite;
        public bool Boss;
        public List<string> Foes = new List<string>();
    }

    public sealed class Balance
    {
        public int ShopEveryRounds = 3;
        public int ShopOffers = 3;
        public int MaxGraftsPerCard = 2;
        public int TraitorCharges = 3;
        public int GrandArcanePerStack = 3;
        public int ArcaneThreshold = 2;
        public int ForgeMult = 2;
        public int ContagionMult = 1;
        public int EncensHeal = 1;
        public int SacrementArmor = 2;
        public int RanconStunAt = 5;
        public int SimonieAt = 4;
        public int SoloStrikePerStack = 1;
        public int StrengthPercent = 100;
        public int FoeHpPercent = 100;
        public int[] HpByPlayers = { 0, 14, 42, 68, 100 };
        public int[] DamageByPlayers = { 0, 18, 50, 74, 100 };
        public int FoeDamagePercent = 100;
        public int GrippeAmount = 2;
        public int JamAmount = 1;
    }

    public sealed class ArcanaCatalog
    {
        public readonly Dictionary<string, PowerCard> Cards = new Dictionary<string, PowerCard>();
        public readonly Dictionary<string, Graft> Grafts = new Dictionary<string, Graft>();
        public readonly Dictionary<string, Foe> Foes = new Dictionary<string, Foe>();
        public readonly Dictionary<string, HeroClass> Classes = new Dictionary<string, HeroClass>();
        public readonly Dictionary<string, Encounter> Encounters = new Dictionary<string, Encounter>();
        public Balance Balance = new Balance();

        public void Add(PowerCard c) => Cards[c.Id] = c;
        public void Add(Graft g) => Grafts[g.Id] = g;
        public void Add(Foe f) => Foes[f.Id] = f;
        public void Add(HeroClass h) => Classes[h.Id] = h;
        public void Add(Encounter e) => Encounters[e.Id] = e;
    }
}
