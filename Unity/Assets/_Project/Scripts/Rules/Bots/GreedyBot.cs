using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules
{
    public static class GreedyBot
    {
        public static void PlayTurn(Run run, int playerId, Rng rng)
        {
            PlayTurn(run.Combat, playerId, rng, (p, c, t) => run.Play(p, c, t), p => run.EndTurn(p));
        }

        public static void PlayTurn(Combat combat, int playerId, Rng rng, System.Func<int, int, int, Result> play, System.Func<int, Result> endTurn)
        {
            Hero hero = combat.HeroOf(playerId);
            int guard = 0;
            while (combat.Phase == Phase.PlayerTurn && hero != null && !hero.Downed && !hero.EndedTurn && guard++ < 20)
            {
                Dictionary<Unit, int> incoming = Incoming(combat);
                float best = 0.5f;
                CardInstance bestCard = null;
                Unit bestTarget = null;
                foreach (CardInstance card in hero.Hand.Where(c => c.Def.Playable && combat.CostOf(hero, c.Def) <= hero.Energy))
                {
                    foreach (Unit target in Targets(combat, hero, card.Def))
                    {
                        float value = Score(combat, hero, card.Def, target, incoming) / System.Math.Max(1, combat.CostOf(hero, card.Def));
                        value += (float)rng.Next(100) / 1000f;
                        if (value > best)
                        {
                            best = value;
                            bestCard = card;
                            bestTarget = target;
                        }
                    }
                }
                if (bestCard == null)
                {
                    endTurn(playerId);
                    return;
                }
                if (!play(playerId, bestCard.Id, bestTarget?.Id ?? -1).Ok)
                {
                    endTurn(playerId);
                    return;
                }
            }
        }

        private static IEnumerable<Unit> Targets(Combat combat, Hero hero, CardDef def)
        {
            if (def.Target == TargetKind.None || def.Target == TargetKind.Self) return new Unit[] { hero };
            return combat.AllUnits.Where(u => combat.IsValidTarget(hero, def, u)).ToList();
        }

        public static Dictionary<Unit, int> Incoming(Combat combat)
        {
            var result = new Dictionary<Unit, int>();
            foreach (Unit u in combat.Heroes.Cast<Unit>().Concat(combat.Creatures)) result[u] = 0;
            Unit taunter = combat.Heroes.Cast<Unit>().Concat(combat.Creatures).FirstOrDefault(u => u.Alive && u.Taunting)
                           ?? combat.Creatures.FirstOrDefault(c => c.Alive && c.PermanentTaunt);
            foreach (Monster m in combat.Monsters.Where(m => m.Alive && m.Intent != null))
            {
                int dmg = combat.ScaleDamage(m.Intent.Amount);
                if (m.Intent.Kind == MoveKind.Attack)
                {
                    Unit target = taunter ?? m.IntentTarget;
                    if (target != null) result[target] += dmg * m.Intent.Hits;
                }
                else if (m.Intent.Kind == MoveKind.AttackAll)
                {
                    foreach (Unit u in result.Keys.ToList()) if (u.Alive) result[u] += dmg;
                }
            }
            return result;
        }

        private static float Score(Combat combat, Hero hero, CardDef def, Unit target, Dictionary<Unit, int> incoming)
        {
            float score = 0;
            switch (def.Type)
            {
                case CardType.Creature:
                    score += 4 + def.Creature.Hp * 0.6f + def.Creature.Attack * 2 + (def.Creature.Taunt ? 4 : 0) + (def.Creature.Ability != null ? 4 : 0);
                    break;
                case CardType.Equipment:
                    score += 9;
                    break;
                case CardType.Reaction:
                    if (def.Ability != null)
                    {
                        int threat = incoming.TryGetValue(target, out int t) ? t : 0;
                        score += threat > 0 ? 6 + System.Math.Min(threat, 8) : 0;
                        if (def.Ability.OnlyIfHpBelow > 0 && target.Hp - threat + target.Block >= def.Ability.OnlyIfHpBelow) score = 0;
                    }
                    break;
            }
            foreach (EffectDef e in def.Effects)
            {
                foreach (Unit u in Affected(combat, hero, e.Target, target))
                    score += EffectValue(combat, hero, e, u, incoming);
            }
            return score;
        }

        private static IEnumerable<Unit> Affected(Combat combat, Hero hero, Selector selector, Unit chosen)
        {
            switch (selector)
            {
                case Selector.ChosenTarget: return new[] { chosen };
                case Selector.Self: return new Unit[] { hero };
                case Selector.AllEnemies: return combat.Monsters.Where(m => m.Alive).Cast<Unit>();
                case Selector.AllHeroes: return combat.Heroes.Where(h => h.Alive).Cast<Unit>();
                case Selector.RandomEnemy:
                    Monster any = combat.Monsters.FirstOrDefault(m => m.Alive);
                    return any == null ? new Unit[0] : new Unit[] { any };
                default: return new Unit[0];
            }
        }

        private static float EffectValue(Combat combat, Hero hero, EffectDef e, Unit u, Dictionary<Unit, int> incoming)
        {
            int threat = incoming.TryGetValue(u, out int t) ? t : 0;
            switch (e.Kind)
            {
                case EffectKind.Damage:
                {
                    int dmg = u.Marks > 0 ? e.Amount * e.MarkedMultiplier : e.Amount;
                    int effective = System.Math.Max(0, System.Math.Min(dmg - u.Block, u.Hp));
                    return effective + (effective >= u.Hp ? 8 : 0);
                }
                case EffectKind.DamagePerMark:
                    return combat.Monsters.Where(m => m.Alive).Sum(m => m.Marks * e.Amount);
                case EffectKind.Block:
                {
                    int need = System.Math.Max(0, threat - u.Block);
                    return System.Math.Min(e.Amount, need) * 1.3f + 0.5f;
                }
                case EffectKind.Heal:
                    return System.Math.Min(e.Amount, u.MaxHp - u.Hp) * (u.Hp * 2 < u.MaxHp ? 1.5f : 0.8f);
                case EffectKind.Mark:
                    return u.Alive ? 4 : 0;
                case EffectKind.Taunt:
                {
                    int others = incoming.Where(kv => kv.Key != u && kv.Key is Hero).Sum(kv => kv.Value);
                    return others > 0 && u.Hp > u.MaxHp / 2 ? System.Math.Min(others, 14) : 0;
                }
                case EffectKind.GainEnergy:
                    return u is Hero h && !h.EndedTurn && h.Hand.Count > 0 ? 5 * e.Amount : 0;
                case EffectKind.Draw:
                    return 3 * e.Amount;
                case EffectKind.Ward:
                    return 1;
                default:
                    return 1;
            }
        }
    }
}
