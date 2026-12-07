using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Arcana
{
    public enum BotStyle { Coordonne, Solo, Traitre }

    public static class ArcanaBot
    {
        private static readonly string[] Order = { ArcanaContent.Crapaud, ArcanaContent.Hibou, ArcanaContent.Serpent, ArcanaContent.Rat };

        public static void PlayCombat(ArcanaCombat c, Func<int, BotStyle> style, int maxRounds = 60)
        {
            while (!c.Over && c.Round <= maxRounds)
            {
                foreach (HeroUnit h in c.Heroes.OrderBy(h => Array.IndexOf(Order, h.Class.Id)).ToList())
                {
                    if (c.Over) break;
                    if (!h.Alive || h.Ended) continue;
                    BotStyle s = style(h.PlayerId);
                    if (c.ShopOpen && h.ShopOffer.Count > 0) Shop(c, h, s);
                    PlayTurn(c, h, s);
                    if (!c.Over) c.EndTurn(h.PlayerId);
                }
            }
        }

        public static FoeUnit Focus(ArcanaCombat c)
        {
            return c.AliveFoes.OrderByDescending(f => f.SuitTypes).ThenByDescending(f => f.Hp).FirstOrDefault();
        }

        private static int Incoming(ArcanaCombat c, HeroUnit h)
        {
            int sum = 0;
            foreach (FoeUnit f in c.AliveFoes.Where(f => !f.Stunned))
            {
                if (f.Intent.Op == MoveOp.AttackAll) sum += c.FoeDamage(f, f.Intent.Amount);
                else if (f.Intent.Op == MoveOp.Attack && (f.IntentTarget == h.Id || h.Taunt)) sum += c.FoeDamage(f, f.Intent.Amount) * f.Intent.Hits;
            }
            return sum;
        }

        private static int Estimate(HeroUnit h, CardSlot s, FoeUnit f)
        {
            int dmg = 0;
            foreach (Fx fx in s.Card.Effects)
            {
                if (fx.Op == Op.Damage && fx.Sel != Sel.OtherEnemies) dmg += (fx.Amount + s.Grafts.Sum(g => g.DamageBonus) + f[Suit.Epee]) * fx.Hits;
                if (fx.Op == Op.CollectDebt) dmg += f[Suit.Denier] * fx.Per;
                if (fx.Op == Op.BonusPerSuitType) dmg += f.SuitTypes * fx.Per;
            }
            return dmg;
        }

        public static void PlayTurn(ArcanaCombat c, HeroUnit h, BotStyle style)
        {
            Rng rng = c.Rng;
            if (style == BotStyle.Traitre) Sabotage(c, h);
            foreach (CardSlot s in h.Slots.OrderBy(s => s.Card.Effects.Any(e => e.Op == Op.CopyLastAllyPower) ? 1 : 0).ToList())
            {
                if (c.Over || !h.Alive) return;
                if (!s.Ready) continue;
                var foes = c.AliveFoes.ToList();
                if (foes.Count == 0) return;
                PowerCard card = s.Card;
                FoeUnit focus = Focus(c);
                bool has(Op op) => card.Effects.Any(e => e.Op == op);

                if (has(Op.CopyLastAllyPower))
                {
                    if (c.Last != null && c.Last.Hero != h && !c.Last.Slot.Card.Effects.Any(e => e.Op == Op.CopyLastAllyPower)) c.Activate(h.PlayerId, s.Index);
                    continue;
                }
                if (card.Target == PowerTarget.Enemy)
                {
                    FoeUnit t = focus;
                    if (style == BotStyle.Solo) t = foes[rng.Next(foes.Count)];
                    else if (style == BotStyle.Traitre)
                    {
                        var others = foes.Where(f => f != focus).ToList();
                        if (card.Effects.Any(e => e.Op == Op.ApplySuit) && others.Count > 0 && rng.Next(100) < 55) t = others[rng.Next(others.Count)];
                    }
                    if (has(Op.Stun))
                    {
                        FoeUnit worst = foes.Where(f => !f.Stunned).OrderByDescending(f => c.FoeDamage(f, f.Intent.TotalDamage) * (f.Intent.Op == MoveOp.AttackAll ? c.AliveHeroes.Count() : 1) + (f.Intent.Op == MoveOp.Purge && foes.Any(o => o.SuitTotal > 6) ? 30 : 0)).FirstOrDefault();
                        if (worst == null) continue;
                        int threat = worst.Intent.TotalDamage * (worst.Intent.Op == MoveOp.AttackAll ? c.AliveHeroes.Count() : 1);
                        bool purge = worst.Intent.Op == MoveOp.Purge;
                        if (style == BotStyle.Traitre) { if (threat >= 18) continue; }
                        else if (threat < 10 && !purge) continue;
                        t = style == BotStyle.Traitre ? foes.OrderBy(f => f.Intent.TotalDamage).First() : worst;
                    }
                    else if (has(Op.SwapIntent))
                    {
                        FoeUnit worst = foes.OrderByDescending(f => f.Intent.TotalDamage).First();
                        if (worst.Intent.TotalDamage < 9 && style != BotStyle.Solo) { continue; }
                        t = worst;
                    }
                    else if (has(Op.CollectDebt))
                    {
                        FoeUnit rich = foes.OrderByDescending(f => f[Suit.Denier]).First();
                        int debt = rich[Suit.Denier];
                        if (debt == 0) continue;
                        bool lethal = debt * 4 >= rich.Hp + rich.Armor;
                        bool arcaneSoon = rich.SuitTypes >= 3 && style == BotStyle.Coordonne;
                        if (style == BotStyle.Traitre) { if (debt < 3) continue; }
                        else if (!lethal && (arcaneSoon || debt < 6)) continue;
                        t = rich;
                    }
                    else if (has(Op.ResolveNow))
                    {
                        if (style != BotStyle.Solo && focus.SuitTypes < 3 && focus[Suit.Baton] < 5) continue;
                    }
                    else if (style == BotStyle.Coordonne)
                    {
                        FoeUnit kill = foes.Where(f => Estimate(h, s, f) >= f.Hp + f.Armor).OrderByDescending(f => f.Intent.TotalDamage).FirstOrDefault();
                        if (kill != null) t = kill;
                    }
                    c.Activate(h.PlayerId, s.Index, t.Id);
                    continue;
                }
                if (card.Target == PowerTarget.Ally)
                {
                    var allies = c.AliveHeroes.ToList();
                    HeroUnit t;
                    if (has(Op.Cleanse))
                    {
                        t = allies.FirstOrDefault(a => a.Slots.Any(x => x.Cursed)) ?? allies.Where(a => a != h).OrderByDescending(a => a.Slots.Max(x => x.Cooldown)).FirstOrDefault() ?? h;
                        if (style == BotStyle.Traitre) t = h;
                        else if (!t.Slots.Any(x => x.Cursed) && t.Slots.Max(x => x.Cooldown) < 2) continue;
                    }
                    else if (has(Op.ReduceCooldowns))
                    {
                        t = allies.Where(a => a != h).OrderByDescending(a => a.Slots.Sum(x => x.Cooldown)).FirstOrDefault() ?? h;
                    }
                    else
                    {
                        var ranked = allies.OrderByDescending(a => a.MaxHp - a.Hp + Math.Max(0, Incoming(c, a) - a.Armor)).ToList();
                        t = ranked[0];
                        if (style != BotStyle.Solo && ranked.Count > 1 && t.Id == h.LastHealTarget && ranked[1].MaxHp - ranked[1].Hp + Incoming(c, ranked[1]) >= (t.MaxHp - t.Hp + Incoming(c, t)) - 3) t = ranked[1];
                        if (style == BotStyle.Solo) t = allies[rng.Next(allies.Count)];
                        if (style == BotStyle.Traitre && rng.Next(100) < 25) t = allies.OrderBy(a => a.MaxHp - a.Hp).First();
                    }
                    c.Activate(h.PlayerId, s.Index, t.Id);
                    continue;
                }
                if (has(Op.DeathWard))
                {
                    int missing = c.AliveHeroes.Sum(a => a.MaxHp - a.Hp);
                    bool danger = c.AliveHeroes.Any(a => Incoming(c, a) - a.Armor >= a.Hp);
                    if (style == BotStyle.Traitre) { if (missing < 30) continue; }
                    else if (missing < 18 && !danger) continue;
                }
                if (has(Op.Taunt) && style != BotStyle.Solo)
                {
                    bool attacks = c.AliveFoes.Any(f => f.Intent.IsAttack && !f.Stunned);
                    if (!attacks) continue;
                    if (style == BotStyle.Traitre && rng.Next(100) < 40) continue;
                }
                c.Activate(h.PlayerId, s.Index, h.Id);
            }
        }

        private static void Sabotage(ArcanaCombat c, HeroUnit h)
        {
            if (c.TraitorPlayer != h.PlayerId || c.TraitorCharges <= 0 || c.ShadowUsedThisRound) return;
            FoeUnit focus = Focus(c);
            var allies = c.AliveHeroes.Where(a => a != h).ToList();
            if (allies.Count == 0) return;
            if (focus != null && focus.SuitTypes >= 3)
            {
                c.UseShadow(h.PlayerId, ShadowOp.Dissonance, focus.Id);
                return;
            }
            if (c.Rng.Next(100) >= 45) return;
            HeroUnit weak = allies.OrderBy(a => a.Hp + a.Armor).First();
            if (c.AliveFoes.Any(f => f.Intent.Op == MoveOp.Attack && f.Intent.TotalDamage >= 9 && !f.Stunned))
            {
                c.UseShadow(h.PlayerId, ShadowOp.Murmure, weak.Id);
                return;
            }
            HeroUnit victim = allies[c.Rng.Next(allies.Count)];
            CardSlot ult = victim.Slots.OrderByDescending(s => s.Card.Cooldown).First();
            if (c.Rng.Next(2) == 0) c.UseShadow(h.PlayerId, ShadowOp.Grippe, victim.Id, ult.Index);
            else c.UseShadow(h.PlayerId, ShadowOp.Malefice, victim.Id, c.Rng.Next(victim.Slots.Count));
        }

        public static void Shop(ArcanaCombat c, HeroUnit h, BotStyle style)
        {
            var offers = h.ShopOffer.Select((g, i) => (g, i)).ToList();
            IEnumerable<(Graft g, int i)> ranked;
            if (style == BotStyle.Traitre) ranked = offers.OrderByDescending(o => o.g.Trap ? 10 : -(int)o.g.Rarity);
            else if (style == BotStyle.Solo) ranked = offers.OrderBy(_ => c.Rng.Next(100));
            else ranked = offers.Where(o => !o.g.Trap).OrderByDescending(o => (int)o.g.Rarity);
            foreach ((Graft g, int i) in ranked.ToList())
            {
                foreach (CardSlot s in h.Slots.OrderBy(s => g.CooldownDelta < 0 ? -s.Card.Cooldown : s.Card.Cooldown).ThenBy(s => s.Grafts.Count))
                {
                    if (!c.CanGraft(s, g)) continue;
                    if (g.CooldownDelta < 0 && s.Card.Cooldown < 3) continue;
                    if (c.ChooseGraft(h.PlayerId, i, s.Index) == null) return;
                }
            }
        }
    }
}
