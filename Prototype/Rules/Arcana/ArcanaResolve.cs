using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Arcana
{
    public sealed partial class ArcanaCombat
    {
        private void Emit(AEvent kind, int actor, int target, int amount, string vfx, string text,
            Visibility visibility = Visibility.Public, int forPlayer = -1)
        {
            Log.Add(new ArcanaEvent { Kind = kind, Actor = actor, Target = target, Amount = amount, Vfx = vfx, Text = text, Visibility = visibility, ForPlayer = forPlayer });
        }

        public IEnumerable<ArcanaEvent> VisibleTo(IEnumerable<ArcanaEvent> events, int playerId)
        {
            return events.Where(e => e.Visibility == Visibility.Public || e.Visibility == Visibility.Private && e.ForPlayer == playerId);
        }

        private void Resolution()
        {
            foreach (FoeUnit f in AliveFoes.ToList())
            {
                if (Over) return;
                ResolveFoe(f, false);
            }
        }

        private void ResolveFoe(FoeUnit f, bool early)
        {
            if (!f.Alive) return;
            bool e = f[Suit.Epee] > 0, b = f[Suit.Baton] > 0, c = f[Suit.Coupe] > 0, d = f[Suit.Denier] > 0;
            int types = f.SuitTypes;
            if (types == 0) return;

            int needed = Math.Max(2, Math.Min(4, Heroes.Select(h => h.Class.Suit).Distinct().Count()));
            bool aligned = Heroes.Count >= 2 && Heroes.Select(h => h.Class.Suit).Distinct().All(su => f[su] >= B.ArcaneThreshold) && types >= needed;
            if (aligned)
            {
                int total = f.SuitTotal;
                int dmg = total * B.GrandArcanePerStack;
                GrandArcanes++;
                Emit(AEvent.GrandArcane, -1, f.Id, dmg, "grand_arcane",
                    "GRAND ARCANE ! Les Présages s'alignent sur " + f.Name + " : " + dmg + " dégâts, les autres monstres en prennent la moitié.");
                Array.Clear(f.Suits, 0, 4);
                if (f.Def.Unstoppable) f.WeakPercent = Math.Max(f.WeakPercent, 50); else f.Stunned = true;
                foreach (FoeUnit o in AliveFoes.Where(o => o != f).ToList()) DamageFoe(null, o, dmg / 2, "grand_arcane_splash");
                DamageFoe(null, f, dmg, "grand_arcane");
                foreach (HeroUnit h in AliveHeroes) Heal(null, h, 3);
                return;
            }

            if (types == 3)
            {
                Reactions++;
                int total = f.SuitTotal;
                Emit(AEvent.Reaction, -1, f.Id, total, "tierce", "Tierce sur " + f.Name + " : " + total + " dégâts.");
                DamageFoe(null, f, total, "tierce");
                if (!f.Alive) return;
            }

            if (b)
            {
                int tick = f[Suit.Baton] + Heroes.Where(h => h.Alive).Sum(h => h.PassiveSum(PassiveKind.BurnTickBonus));
                if (e)
                {
                    int forge = f[Suit.Epee] * B.ForgeMult;
                    tick += forge;
                    Reactions++;
                    Emit(AEvent.Reaction, -1, f.Id, forge, "forge", "Forge (Épée + Bâton) : les Entailles de " + f.Name + " attisent la Brûlure (+" + forge + ").");
                }
                DamageFoe(null, f, tick, "burn");
                if (!f.Alive) return;
                if (d)
                {
                    Reactions++;
                    foreach (FoeUnit o in AliveFoes.Where(o => o != f).ToList()) ApplySuit(null, o, Suit.Baton, B.ContagionMult);
                    Emit(AEvent.Reaction, -1, f.Id, B.ContagionMult, "contagion", "Contagion (Bâton + Denier) : la Brûlure se propage.");
                }
                if (c)
                {
                    Reactions++;
                    Emit(AEvent.Reaction, -1, f.Id, B.EncensHeal, "encens", "Encens (Bâton + Coupe) : tous les héros récupèrent " + B.EncensHeal + " PV.");
                    foreach (HeroUnit h in AliveHeroes) Heal(null, h, B.EncensHeal);
                }
            }
            if (e && c)
            {
                Reactions++;
                Emit(AEvent.Reaction, -1, f.Id, B.SacrementArmor, "sacrement", "Sacrement (Épée + Coupe) : +" + B.SacrementArmor + " armure pour tous.");
                foreach (HeroUnit h in AliveHeroes) GainArmor(null, h, B.SacrementArmor);
            }
            if (e && d)
            {
                Reactions++;
                f[Suit.Denier] += 1;
                Emit(AEvent.Reaction, -1, f.Id, 1, "rancon", "Rançon (Épée + Denier) : la Dette de " + f.Name + " grossit (+1).");
            }
            if (c && d && f[Suit.Coupe] + f[Suit.Denier] >= B.SimonieAt)
            {
                Reactions++;
                f.WeakPercent = Math.Max(f.WeakPercent, 25);
                Emit(AEvent.Reaction, -1, f.Id, 25, "simonie", "Simonie (Coupe + Denier) : " + f.Name + " frappe 25 % moins fort.");
            }
            if (!early)
            {
                if (f[Suit.Baton] > 0) f[Suit.Baton] -= 1;
            }
        }

        private void MonsterTurn()
        {
            Emit(AEvent.MonsterTurn, -1, -1, Round, null, "Les monstres agissent.");
            foreach (FoeUnit f in AliveFoes.ToList())
            {
                if (Over) return;
                if (f.Stunned) continue;
                Move m = f.Intent;
                switch (m.Op)
                {
                    case MoveOp.Attack:
                    {
                        HeroUnit t = Find(f.RedirectTo) as HeroUnit;
                        if (t == null || !t.Alive) t = AliveHeroes.FirstOrDefault(h => h.Taunt);
                        if (t == null) t = Find(f.IntentTarget) as HeroUnit;
                        if (t == null || !t.Alive) t = AliveHeroes.OrderBy(_ => _rng.Next(1000)).FirstOrDefault();
                        if (t == null) break;
                        for (int i = 0; i < m.Hits && t.Alive; i++) DamageHero(f, t, FoeDamage(f, m.Amount), "foe_hit");
                        break;
                    }
                    case MoveOp.AttackAll:
                        foreach (HeroUnit h in AliveHeroes.ToList()) DamageHero(f, h, FoeDamage(f, m.Amount), "foe_hit_all");
                        break;
                    case MoveOp.Armor:
                        f.Armor += m.Amount;
                        Emit(AEvent.ArmorGained, f.Id, f.Id, m.Amount, "foe_armor", f.Name + " se protège (+" + m.Amount + ").");
                        break;
                    case MoveOp.Strengthen:
                        f.Strength += m.Amount;
                        Emit(AEvent.ArmorGained, f.Id, f.Id, m.Amount, "foe_strength", f.Name + " se renforce (+" + m.Amount + " dégâts).");
                        break;
                    case MoveOp.HealAllies:
                        foreach (FoeUnit o in AliveFoes)
                        {
                            int heal = Math.Min(m.Amount, o.MaxHp - o.Hp);
                            o.Hp += heal;
                        }
                        Emit(AEvent.Healed, f.Id, -1, m.Amount, "foe_heal", f.Name + " recoud ses alliés (+" + m.Amount + ").");
                        break;
                    case MoveOp.Purge:
                        foreach (FoeUnit o in AliveFoes) Array.Clear(o.Suits, 0, 4);
                        Emit(AEvent.Purged, f.Id, -1, 0, "purge", f.Name + " efface tous les Présages.");
                        break;
                    case MoveOp.Jam:
                    {
                        HeroUnit t = AliveHeroes.OrderBy(_ => _rng.Next(1000)).FirstOrDefault();
                        if (t != null) Grippe(t, _rng.Next(t.Slots.Count));
                        break;
                    }
                    case MoveOp.JamAll:
                        foreach (HeroUnit h in AliveHeroes) Grippe(h, _rng.Next(h.Slots.Count));
                        break;
                    case MoveOp.Dissonance:
                    {
                        FoeUnit t = AliveFoes.OrderByDescending(o => o.SuitTypes).First();
                        DissonanceOn(t);
                        break;
                    }
                    case MoveOp.Shadow:
                        ShadowMove(f);
                        break;
                }
            }
        }

        private void Grippe(HeroUnit t, int slot)
        {
            CardSlot s = t.Slots[slot];
            s.Cooldown += B.GrippeAmount;
            Emit(AEvent.ShadowStruck, -1, t.Id, slot, "grippe", "Une ombre grippe " + s.Card.Name + " (" + t.Name + ") : recharge +" + B.GrippeAmount + ".");
        }

        private void DissonanceOn(FoeUnit t)
        {
            int best = -1;
            for (int i = 0; i < 4; i++)
                if (t.Suits[i] > 0 && (best < 0 || t.Suits[i] < t.Suits[best])) best = i;
            if (best < 0)
            {
                Emit(AEvent.ShadowStruck, -1, t.Id, 0, "dissonance", "Une ombre passe sur " + t.Name + ", sans effet.");
                return;
            }
            t.Suits[best] = 0;
            Emit(AEvent.ShadowStruck, -1, t.Id, best, "dissonance", "Une ombre efface " + SuitStatus[best] + " sur " + t.Name + ".");
        }

        private void Murmure(FoeUnit f, HeroUnit victim)
        {
            f.RedirectTo = victim.Id;
            Emit(AEvent.ShadowStruck, -1, victim.Id, f.Id, "murmure", "Une ombre murmure à l'oreille de " + f.Name + " : il se tourne vers " + victim.Name + ".");
        }

        private void Malefice(HeroUnit t, int slot)
        {
            CardSlot s = t.Slots[slot];
            s.Cursed = true;
            Emit(AEvent.Cursed, -1, t.Id, slot, "malefice", "Une ombre maudit " + s.Card.Name + " (" + t.Name + ") : passif éteint, recharge +1.");
        }

        private void ShadowMove(FoeUnit f)
        {
            var heroes = AliveHeroes.ToList();
            if (heroes.Count == 0) return;
            switch (_rng.Next(4))
            {
                case 0:
                {
                    FoeUnit attacker = AliveFoes.Where(o => o.Intent.Op == MoveOp.Attack && !o.Stunned).OrderBy(_ => _rng.Next(1000)).FirstOrDefault();
                    if (attacker != null) Murmure(attacker, heroes[_rng.Next(heroes.Count)]);
                    else Grippe(heroes[_rng.Next(heroes.Count)], _rng.Next(4));
                    break;
                }
                case 1: { HeroUnit t = heroes[_rng.Next(heroes.Count)]; Grippe(t, _rng.Next(t.Slots.Count)); break; }
                case 2: DissonanceOn(AliveFoes.OrderByDescending(o => o.SuitTypes).First()); break;
                default: { HeroUnit t = heroes[_rng.Next(heroes.Count)]; Malefice(t, _rng.Next(t.Slots.Count)); break; }
            }
        }

        public string UseShadow(int playerId, ShadowOp op, int targetId = -1, int slot = 0)
        {
            if (Phase != APhase.HeroTurn) return "Pas maintenant.";
            if (playerId != TraitorPlayer) return "Pouvoir inconnu.";
            if (TraitorCharges <= 0) return "Plus de charges.";
            if (ShadowUsedThisRound) return "Un seul pouvoir d'ombre par tour.";
            HeroUnit me = HeroOf(playerId);
            if (me == null || !me.Alive) return "Héros hors de combat.";
            int mark = Log.Count;
            switch (op)
            {
                case ShadowOp.Murmure:
                {
                    FoeUnit f = AliveFoes.Where(o => o.Intent.Op == MoveOp.Attack && !o.Stunned).OrderByDescending(o => o.Intent.TotalDamage).FirstOrDefault();
                    if (!(Find(targetId) is HeroUnit v) || !v.Alive || f == null) return "Cible invalide.";
                    Murmure(f, v);
                    break;
                }
                case ShadowOp.Grippe:
                {
                    if (!(Find(targetId) is HeroUnit v) || !v.Alive || slot < 0 || slot >= v.Slots.Count) return "Cible invalide.";
                    Grippe(v, slot);
                    break;
                }
                case ShadowOp.Malefice:
                {
                    if (!(Find(targetId) is HeroUnit v) || !v.Alive || slot < 0 || slot >= v.Slots.Count) return "Cible invalide.";
                    Malefice(v, slot);
                    break;
                }
                case ShadowOp.Dissonance:
                {
                    if (!(Find(targetId) is FoeUnit f) || !f.Alive) return "Cible invalide.";
                    DissonanceOn(f);
                    break;
                }
                case ShadowOp.FauxPas:
                    me.FauxPas = true;
                    break;
            }
            TraitorCharges--;
            ShadowUsedThisRound = true;
            Emit(AEvent.Sabotage, me.Id, targetId, (int)op, null, "[hôte] " + me.Name + " utilise " + op + ".", Visibility.HostOnly);
            return null;
        }

        private void OpenShop()
        {
            foreach (HeroUnit h in AliveHeroes)
            {
                var pool = h.Class.Grafts.Select(id => _cat.Grafts[id]).ToList();
                _rng.Shuffle(pool);
                h.ShopOffer = pool.Take(B.ShopOffers).ToList();
                Emit(AEvent.ShopOpened, h.Id, -1, 0, "shop", "Boutique : " + string.Join(", ", h.ShopOffer.Select(g => g.Name)), Visibility.Private, h.PlayerId);
            }
            Emit(AEvent.ShopOpened, -1, -1, Round, "shop", "Le Colporteur passe entre les combattants : chacun peut greffer un pouvoir.");
        }

        public bool CanGraft(CardSlot s, Graft g)
        {
            if (s.Grafts.Count >= B.MaxGraftsPerCard) return false;
            if (s.Grafts.Contains(g)) return false;
            PowerCard c = s.Card;
            bool damage = c.Effects.Any(e => e.Op == Op.Damage);
            switch (g.Needs)
            {
                case Needs.Damage: return damage;
                case Needs.Enemy: return c.Target == PowerTarget.Enemy;
                case Needs.Support: return c.Effects.Any(e => e.Op == Op.Heal);
                case Needs.LongCooldown: return c.Cooldown >= 2;
                default: return true;
            }
        }

        public string ChooseGraft(int playerId, int offerIndex, int slotIndex)
        {
            HeroUnit h = HeroOf(playerId);
            if (h == null || !ShopOpen || h.ShopOffer.Count == 0) return "Pas de boutique ouverte.";
            if (offerIndex < 0 || offerIndex >= h.ShopOffer.Count) return "Offre inconnue.";
            if (slotIndex < 0 || slotIndex >= h.Slots.Count) return "Carte inconnue.";
            Graft g = h.ShopOffer[offerIndex];
            CardSlot s = h.Slots[slotIndex];
            if (!CanGraft(s, g)) return "Cette greffe ne prend pas sur cette carte.";
            s.Grafts.Add(g);
            h.ShopOffer.Clear();
            if (g.CooldownDelta < 0 && s.Cooldown > 0) s.Cooldown = Math.Max(0, s.Cooldown + g.CooldownDelta);
            Emit(AEvent.GraftTaken, h.Id, h.Id, slotIndex, "graft", h.Name + " greffe « " + g.Name + " » sur " + s.Card.Name + ".");
            return null;
        }
    }
}
