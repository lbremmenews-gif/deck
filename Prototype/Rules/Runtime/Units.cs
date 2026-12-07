using System.Collections.Generic;

namespace Deck.Rules
{
    public sealed class CardInstance
    {
        public int Id;
        public CardDef Def;
        public override string ToString() => Def.Name + "#" + Id;
    }

    public sealed class Attachment
    {
        public string Name;
        public TriggeredDef Ability;
        public bool IsReaction;
        public bool UsedThisTurn;
    }

    public abstract class Unit
    {
        public int Id;
        public string Name;
        public Side Side;
        public int Hp;
        public int MaxHp;
        public int Block;
        public int Marks;
        public bool Taunting;
        public int Ward;
        public readonly List<Attachment> Attachments = new List<Attachment>();

        public bool Alive => Hp > 0;
        public virtual bool Targetable => Alive;
    }

    public sealed class Hero : Unit
    {
        public int PlayerId;
        public ClassDef Class;
        public int Energy;
        public bool EndedTurn;
        public int SpellDiscount;
        public int EnergyPenalty;
        public bool Fumble;
        public int HealingReceived;
        public int CursesReceived;
        public readonly List<CardInstance> DrawPile = new List<CardInstance>();
        public readonly List<CardInstance> Hand = new List<CardInstance>();
        public readonly List<CardInstance> DiscardPile = new List<CardInstance>();
        public readonly List<CardInstance> Removed = new List<CardInstance>();
        public readonly List<string> AddedToDeck = new List<string>();

        public bool Downed => Hp <= 0;
    }

    public sealed class Creature : Unit
    {
        public Hero Owner;
        public int Attack;
        public bool PermanentTaunt;
        public int MarkEvery;
        public int MarkedMultiplier = 1;
        public int AttackCount;
        public int SummonedRound;
        public int DiedRound = -1;
    }

    public sealed class Monster : Unit
    {
        public MonsterDef Def;
        public int MoveIndex;
        public MonsterMove Intent;
        public Unit IntentTarget;
        public Unit RedirectTo;
    }
}
