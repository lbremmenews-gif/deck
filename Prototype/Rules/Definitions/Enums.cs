namespace Deck.Rules
{
    public enum CardType { Creature, Equipment, Spell, Reaction, Curse }

    public enum TargetKind { None, Enemy, Ally, Self }

    public enum Selector { ChosenTarget, Self, AllEnemies, AllHeroes, Attacker, Bearer, MostWoundedAlly, RandomEnemy }

    public enum EffectKind { Damage, Block, Heal, Mark, DamagePerMark, Taunt, AddCurse, Draw, GainEnergy, SpellDiscount, Ward, LoseEnergy, LoseHp }

    public enum TriggerKind { TurnStart, TurnEnd, Attacked, AfterAttacked, DealtDamage }

    public enum MoveKind { Attack, AttackAll, Block, Shadow }

    public enum ShadowKind { Murmure, Malefice, Siphon, FauxPas }

    public enum Side { Heroes, Monsters }

    public enum Phase { NotStarted, PlayerTurn, MonsterTurn, Victory, Defeat }
}
