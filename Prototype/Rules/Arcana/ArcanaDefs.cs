using System.Collections.Generic;

namespace Deck.Rules.Arcana
{
    /// Les quatre Présages : un par classe. Épée = Entaille (Crapaud), Bâton = Brûlure (Serpent),
    /// Coupe = Aveu (Hibou), Denier = Gage (Rat).
    public enum Suit { Epee = 0, Baton = 1, Coupe = 2, Denier = 3 }

    public enum Aim { None, Enemy, Ally, Other }

    public enum Sel { Target, Self, AllEnemies, RandomEnemy, AllHeroes, OtherHeroes, MostWounded }

    public enum CardKind { Attaque, Parade, Pouvoir, Malediction }

    public enum Rarity { Depart, Commune, Rare, Legendaire, Jeton }

    public enum Op
    {
        Damage, Armor, Mark, Heal, Draw, Energy, Force, TempForce, Sap, FoeForce, Weak, Thorns, TempThorns, Taunt,
        AddCard, DiscardPick, DiscardHand, ExhaustPick, ExhaustRandom, ExhaustHand, ExhaustNonAttacks,
        DoubleArmor, GiveArmorEqual, Expose, Relay, Decoction, DoubleMark, TriggerBurn, ConsumeMarks, RetainHand,
        DrawNext, EnergyNext, DrawLessNext, CashGage, ClearMarksAll, HealWoundedAny, LoseArmor, Revive, Pass,
        BurnExplode, LoseHp
    }

    /// Ce qui s'ajoute au montant d'un effet : Amount + Per × (ce que compte Scale).
    public enum Scale
    {
        None, Armor, MarkOnTarget, AttacksPlayed, ExhaustPile, OthersHitTarget, GageOnTarget, Kept, Counted,
        DoubleIfMarked
    }

    public enum CostRule { None, PerAllyAttacker, PerExhaustAnyone, PerKept }

    public enum PassiveKind
    {
        None, KeepArmorHalf, KeepArmor, TurnBabiole, DrawOnFirstExhaust, RevealIntents, OnArmorGainDamage,
        ShareArmorHalf, BabioleBonus, ArmorPerCardPlayed, BabioleAoe, DamagePerCardPlayed, ArmorOnAllyCard,
        EndTurnArmorPerHandCard, NoDiscard, WoundedArmorTurn, ArmorOnExhaust, DrawOnExhaust, TurnBurnAll,
        FirstCardTwice
    }

    public sealed class Fx
    {
        public Op Op;
        public int Amount;
        public int Hits = 1;
        public bool X;
        public Sel Sel = Sel.Target;
        public Suit Suit;
        public Scale Scale;
        public int Per;
        public string CardId;
        public bool NoUp;
        public int Div = 1;
        public bool IfExhausted;
    }

    public sealed class ArcanaCard
    {
        public string Id;
        public string ClassId;
        public string Name;
        public string Text;
        public int Cost = 1;
        public bool CostX;
        public CostRule CostRule;
        public CardKind Kind;
        public Rarity Rarity;
        public Aim Aim;
        public bool Exhaust;
        public bool Retain;
        public bool Sly;
        public bool Unplayable;
        public bool Louche;
        public bool Accord;
        public bool UpCost;
        public int EndTurnHpLoss;
        public string Archetype;
        public string Vfx;
        public List<Fx> Effects = new List<Fx>();
        public PassiveKind Passive;
        public int PassiveValue;
    }

    public enum MentionKind { Vive, Lourde, Veilleuse, Marquee, Vorace, Brouillonne }

    public sealed class Mention
    {
        public string Id;
        public MentionKind Kind;
        public string Name;
        public string Text;
        public bool Louche;
    }

    public enum MoveOp { Attack, AttackAll, Armor, Purge, HealAllies, Jam, JamAll, Shadow, Strengthen }

    public enum ShadowOp { Murmure, Grippe, Dissonance, FauxPas, Malefice }

    public sealed class Move
    {
        public MoveOp Op;
        public int Amount;
        public int Hits = 1;

        public bool IsAttack => Op == MoveOp.Attack || Op == MoveOp.AttackAll;
    }

    public sealed class Foe
    {
        public string Id;
        public string Name;
        public string Text;
        public int Hp;
        public bool HiddenIntent;
        public bool Unstoppable;
        public List<Move> Pattern = new List<Move>();
        public int EnrageBelowPercent;
        public List<Move> EnragePattern = new List<Move>();
    }

    public sealed class HeroClass
    {
        public string Id;
        public string Name;
        public string Animal;
        public string Arcana;
        public int MaxHp;
        public Suit Suit;
        public string Mechanic;
        public string MechanicText;
        public PassiveKind Innate;
        public int InnateValue;
        public string InnateName;
        public string InnateText;
        public List<string> Starter = new List<string>();
        public List<string> Loot = new List<string>();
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
        public int HandSize = 5;
        public int MaxHand = 10;
        public int Energy = 3;
        public int RewardOffers = 3;
        public int LoucheOfferPercent = 22;
        public int AccordOfferPercent = 18;
        public int VoiceCharges = 3;
        public int[] ArcaneThreshold = { 2, 4, 2, 8 };
        public int ArcaneDamagePerMark = 2;
        public int ArcaneHeal = 4;
        public int ArcaneWeakTurns = 2;
        public int UpgradePercent = 40;
        public int WeakPercent = 25;
        public int[] HpByPlayers = { 0, 28, 46, 72, 100 };
        public int[] DamageByPlayers = { 0, 60, 72, 88, 100 };
        public int FoeHpPercent = 100;
        public int FoeDamagePercent = 100;
        public int MurmureArmor = 10;
        public int FauxPasForce = 2;
        public int HealAfterFightPercent = 15;
        public int HotelHealPercent = 30;
    }

    public sealed class ArcanaCatalog
    {
        public readonly Dictionary<string, ArcanaCard> Cards = new Dictionary<string, ArcanaCard>();
        public readonly Dictionary<string, Mention> Mentions = new Dictionary<string, Mention>();
        public readonly Dictionary<string, Foe> Foes = new Dictionary<string, Foe>();
        public readonly Dictionary<string, HeroClass> Classes = new Dictionary<string, HeroClass>();
        public readonly Dictionary<string, Encounter> Encounters = new Dictionary<string, Encounter>();
        public readonly List<string> Neutral = new List<string>();
        public Balance Balance = new Balance();

        public void Add(ArcanaCard c) => Cards[c.Id] = c;
        public void Add(Mention m) => Mentions[m.Id] = m;
        public void Add(Foe f) => Foes[f.Id] = f;
        public void Add(HeroClass h) => Classes[h.Id] = h;
        public void Add(Encounter e) => Encounters[e.Id] = e;
    }
}
