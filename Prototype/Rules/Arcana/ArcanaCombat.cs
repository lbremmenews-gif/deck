using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Arcana
{
    public enum APhase { NotStarted, HeroTurn, Victory, Defeat }

    public sealed class LastPower
    {
        public HeroUnit Hero;
        public CardSlot Slot;
        public int TargetId;
    }

    public sealed partial class ArcanaCombat
    {
        public static readonly string[] SuitNames = { "Épée", "Bâton", "Coupe", "Denier" };
        public static readonly string[] SuitStatus = { "Entaille", "Brûlure", "Aveu", "Dette" };

        private readonly ArcanaCatalog _cat;
        private readonly Rng _rng;
        private int _nextId = 1;
        private LastPower _last;
        public LastPower Last => _last;
        private bool _copying;

        public readonly List<HeroUnit> Heroes = new List<HeroUnit>();
        public readonly List<FoeUnit> Foes = new List<FoeUnit>();
        public readonly List<ArcanaEvent> Log = new List<ArcanaEvent>();
        public APhase Phase { get; private set; } = APhase.NotStarted;
        public int Round { get; private set; }
        public int TraitorPlayer = -1;
        public int TraitorCharges;
        public bool ShadowUsedThisRound;
        public bool ShopOpen { get; private set; }
        public int GrandArcanes;
        public int Reactions;
        public Balance B => _cat.Balance;
        public ArcanaCatalog Catalog => _cat;
        public Rng Rng => _rng;
        public bool Over => Phase == APhase.Victory || Phase == APhase.Defeat;

        public ArcanaCombat(ArcanaCatalog cat, ulong seed)
        {
            _cat = cat;
            _rng = new Rng(seed);
        }

        public IEnumerable<HeroUnit> AliveHeroes => Heroes.Where(h => h.Alive);
        public IEnumerable<FoeUnit> AliveFoes => Foes.Where(f => f.Alive);
        public HeroUnit HeroOf(int playerId) => Heroes.FirstOrDefault(h => h.PlayerId == playerId);
        public Fighter Find(int id) => (Fighter)Heroes.FirstOrDefault(h => h.Id == id) ?? Foes.FirstOrDefault(f => f.Id == id);

        public HeroUnit AddHero(HeroLoadout l)
        {
            HeroClass cls = _cat.Classes[l.ClassId];
            var hero = new HeroUnit { Id = _nextId++, PlayerId = l.PlayerId, Class = cls, Name = cls.Name, Hp = l.Hp, MaxHp = l.MaxHp };
            for (int i = 0; i < l.Slots.Count; i++)
            {
                PowerCard card = _cat.Cards[l.Slots[i].CardId];
                var slot = new CardSlot { Index = i, Card = card, Cooldown = card.StartCooldown };
                foreach (string g in l.Slots[i].Grafts) slot.Grafts.Add(_cat.Grafts[g]);
                hero.Slots.Add(slot);
            }
            Heroes.Add(hero);
            return hero;
        }

        public HeroUnit AddHero(int playerId, string classId) => AddHero(HeroLoadout.Starter(_cat, playerId, classId));

        public List<HeroLoadout> Loadouts()
        {
            return Heroes.Select(h => new HeroLoadout
            {
                PlayerId = h.PlayerId, ClassId = h.Class.Id, Hp = Math.Max(1, h.Hp), MaxHp = h.MaxHp,
                Slots = h.Slots.Select(s => new SlotLoadout { CardId = s.Card.Id, Grafts = s.Grafts.Select(g => g.Id).ToList() }).ToList()
            }).ToList();
        }

        public List<ArcanaEvent> Start(string encounterId) => Start(_cat.Encounters[encounterId].Foes);

        public List<ArcanaEvent> Start(IEnumerable<string> foeIds)
        {
            int mark = Log.Count;
            int n = Math.Max(1, Heroes.Count);
            int hpScale = B.HpByPlayers[Math.Min(4, n)];
            foreach (string id in foeIds)
            {
                Foe def = _cat.Foes[id];
                int hp = def.Hp * B.StrengthPercent / 100 * B.FoeHpPercent / 100 * hpScale / 100;
                Foes.Add(new FoeUnit { Id = _nextId++, Def = def, Name = def.Name, Hp = hp, MaxHp = hp });
            }
            TraitorCharges = B.TraitorCharges;
            Phase = APhase.HeroTurn;
            Emit(AEvent.CombatStarted, -1, -1, 0, null, "Le combat commence.");
            foreach (HeroUnit h in Heroes)
            {
                int start = h.PassiveSum(PassiveKind.StartArmor);
                if (start > 0) GainArmor(h, h, start);
            }
            BeginRound(true);
            return Log.GetRange(mark, Log.Count - mark);
        }

        private void BeginRound(bool first)
        {
            Round++;
            ShadowUsedThisRound = false;
            _last = null;
            foreach (HeroUnit h in Heroes)
            {
                h.Ended = !h.Alive;
                h.ActivationsThisRound = 0;
                h.LowTriggeredThisRound = false;
                h.Taunt = false;
                if (!first) h.Armor = 0;
                if (!first) foreach (CardSlot s in h.Slots) s.Cooldown = Math.Max(0, s.Cooldown - 1);
                h.ShopOffer.Clear();
            }
            foreach (FoeUnit f in AliveFoes)
            {
                f.Stunned = false;
                f.WeakPercent = 0;
                f.RedirectTo = -1;
                f.AveuHealed.Clear();
                ChooseIntent(f);
            }
            Emit(AEvent.RoundStarted, -1, -1, Round, null, "Tour " + Round + ".");
            ShopOpen = Round % B.ShopEveryRounds == 0;
            if (ShopOpen) OpenShop();
        }

        private void ChooseIntent(FoeUnit f)
        {
            if (!f.Enraged && f.Def.EnragePercentReached(f))
            {
                f.Enraged = true;
                f.PatternIndex = 0;
            }
            List<Move> pattern = f.CurrentPattern;
            if (f.Def.RandomPattern) f.Intent = pattern[_rng.Next(pattern.Count)];
            else f.Intent = pattern[f.PatternIndex % pattern.Count];
            f.PatternIndex++;
            var alive = AliveHeroes.ToList();
            f.IntentTarget = f.Intent.Op == MoveOp.Attack && alive.Count > 0 ? alive[_rng.Next(alive.Count)].Id : -1;
            bool hidden = f.Def.HiddenIntent && !Heroes.Any(h => h.Alive && h.HasPassive(PassiveKind.RevealIntents));
            string what = hidden ? "???" : IntentText(f);
            Emit(AEvent.IntentSet, f.Id, f.IntentTarget, f.Intent.TotalDamage, null, f.Name + " : " + what);
        }

        public string IntentText(FoeUnit f)
        {
            Move m = f.Intent;
            switch (m.Op)
            {
                case MoveOp.Attack: return "attaque " + (Find(f.IntentTarget)?.Name ?? "?") + " (" + FoeDamage(f, m.Amount) + (m.Hits > 1 ? " x" + m.Hits : "") + ")";
                case MoveOp.AttackAll: return "attaque tout le monde (" + FoeDamage(f, m.Amount) + ")";
                case MoveOp.Armor: return "se protège (" + m.Amount + ")";
                case MoveOp.Purge: return "purge les Présages";
                case MoveOp.HealAllies: return "soigne ses alliés (" + m.Amount + ")";
                case MoveOp.Jam: case MoveOp.JamAll: return "grippe vos cartes";
                case MoveOp.Dissonance: return "brouille les Présages";
                case MoveOp.Strengthen: return "se renforce (+" + m.Amount + ")";
                default: return "prépare quelque chose";
            }
        }

        public int FoeDamage(FoeUnit f, int amount)
        {
            int dmg = (amount + f.Strength) * B.StrengthPercent / 100 * B.FoeDamagePercent / 100;
            int n = Math.Max(1, Heroes.Count);
            dmg = dmg * B.DamageByPlayers[Math.Min(4, n)] / 100;
            return dmg * (100 - f.WeakPercent) / 100;
        }

        public Result ResultOk(int mark) => new Result { Ok = true };

        public List<ArcanaEvent> Since(int mark) => Log.GetRange(mark, Log.Count - mark);

        public string CanActivate(int playerId, int slotIndex, int targetId)
        {
            if (Phase != APhase.HeroTurn) return "Ce n'est pas le tour des héros.";
            HeroUnit h = HeroOf(playerId);
            if (h == null || !h.Alive) return "Héros hors de combat.";
            if (h.Ended) return "Tour déjà terminé.";
            if (slotIndex < 0 || slotIndex >= h.Slots.Count) return "Carte inconnue.";
            CardSlot s = h.Slots[slotIndex];
            if (!s.Ready) return "Carte en recharge (" + s.Cooldown + ").";
            switch (s.Card.Target)
            {
                case PowerTarget.Enemy:
                    if (!(Find(targetId) is FoeUnit f) || !f.Alive) return "Cible ennemie invalide.";
                    break;
                case PowerTarget.Ally:
                    if (!(Find(targetId) is HeroUnit a) || !a.Alive) return "Cible alliée invalide.";
                    break;
            }
            return null;
        }

        public List<ArcanaEvent> Activate(int playerId, int slotIndex, int targetId = -1)
        {
            int mark = Log.Count;
            string err = CanActivate(playerId, slotIndex, targetId);
            if (err != null)
            {
                Emit(AEvent.Error, -1, -1, 0, null, err, Visibility.Private, playerId);
                return Since(mark);
            }
            HeroUnit h = HeroOf(playerId);
            CardSlot s = h.Slots[slotIndex];
            if (s.Card.Target == PowerTarget.Self) targetId = h.Id;
            if (s.Has(GraftFlag.RandomTarget) && s.Card.Target == PowerTarget.Enemy)
            {
                var foes = AliveFoes.ToList();
                targetId = foes[_rng.Next(foes.Count)].Id;
            }
            bool anonymous = h.ActivationsThisRound == 0 && h.HasPassive(PassiveKind.AnonymousFirst);
            h.ActivationsThisRound++;
            Emit(AEvent.PowerActivated, anonymous ? -1 : h.Id, targetId, slotIndex, s.Card.Id,
                (anonymous ? "Quelqu'un" : h.Name) + " active " + s.Card.Name + ".");
            if (anonymous) Emit(AEvent.PowerActivated, h.Id, targetId, slotIndex, s.Card.Id, h.Name + " (anonyme) active " + s.Card.Name, Visibility.HostOnly);
            s.Cooldown = s.EffectiveCooldown;
            Run(h, s, s.Card.Effects.Concat(s.Grafts.SelectMany(g => g.Extra)).ToList(), targetId);
            int armorOnUse = h.PassiveSum(PassiveKind.ArmorOnActivate);
            if (armorOnUse > 0) GainArmor(h, h, armorOnUse);
            if (!_copying) _last = new LastPower { Hero = h, Slot = s, TargetId = targetId };
            CheckEnd();
            return Since(mark);
        }

        private void Run(HeroUnit h, CardSlot s, List<Fx> effects, int targetId)
        {
            int rageUsed = 0;
            bool empowerUsed = false;
            foreach (Fx fx in effects)
            {
                if (Over) return;
                Fighter target = Find(targetId);
                if (target is FoeUnit tf && !tf.Alive && fx.Sel == Sel.Target) continue;
                switch (fx.Op)
                {
                    case Op.Damage:
                    {
                        int bonus = s.Grafts.Sum(g => g.DamageBonus);
                        if (target is FoeUnit tfoe && fx.Sel == Sel.Target)
                        {
                            if (tfoe.Intent != null && tfoe.Intent.IsAttack && !tfoe.Stunned) bonus += h.PassiveSum(PassiveKind.BonusVsAttackIntent);
                            bonus += h.PassiveSum(PassiveKind.BonusPerSuitTypeOnTarget) * tfoe.SuitTypes;
                        }
                        if (h.Rage > 0) { bonus += h.Rage * 3; rageUsed = h.Rage; }
                        if (h.Empower > 0) { bonus += h.Empower; empowerUsed = true; }
                        int pct = 100 + s.Grafts.Sum(g => g.DamagePercent);
                        int per = (fx.Amount + bonus) * pct / 100;
                        foreach (FoeUnit f in FoeTargets(fx.Sel, target))
                            for (int i = 0; i < fx.Hits && f.Alive; i++) Hit(h, f, per);
                        break;
                    }
                    case Op.RandomDamage:
                        foreach (FoeUnit f in FoeTargets(fx.Sel, target))
                            for (int i = 0; i < fx.Hits && f.Alive; i++) Hit(h, f, 1 + _rng.Next(fx.Amount));
                        break;
                    case Op.ApplySuit:
                    {
                        var targets = FoeTargets(fx.Sel, target).ToList();
                        if (s.Has(GraftFlag.SplitSuits) && targets.Count == 1)
                        {
                            var alive = AliveFoes.ToList();
                            for (int i = 0; i < fx.Amount; i++) ApplySuit(h, alive[_rng.Next(alive.Count)], fx.Suit, 1);
                            break;
                        }
                        foreach (FoeUnit f in targets)
                        {
                            Suit suit = s.Has(GraftFlag.RandomSuit) ? (Suit)_rng.Next(4) : fx.Suit;
                            int amount = fx.Amount + (suit == h.Class.Suit ? h.PassiveSum(PassiveKind.SuitBonus) : 0);
                            if (fx.Sel == Sel.AllEnemies && AliveFoes.Count() >= 3) amount += h.PassiveSum(PassiveKind.SmokeBonus);
                            ApplySuit(h, f, suit, amount);
                        }
                        break;
                    }
                    case Op.Armor:
                        foreach (HeroUnit a in HeroTargets(h, s, fx.Sel, target, true)) GainArmor(h, a, fx.Amount);
                        break;
                    case Op.Heal:
                        foreach (HeroUnit a in HeroTargets(h, s, fx.Sel, target, true))
                        {
                            int amount = fx.Amount + s.Grafts.Sum(g => g.HealBonus);
                            if (fx.Sel == Sel.Target && h.LastHealTarget != a.Id) amount += h.PassiveSum(PassiveKind.HealRotationBonus);
                            if (fx.Sel == Sel.Target) h.LastHealTarget = a.Id;
                            Heal(h, a, amount);
                            int emp = h.PassiveSum(PassiveKind.EmpowerAllyOnHeal);
                            if (emp > 0 && a != h) a.Empower += emp;
                        }
                        break;
                    case Op.Taunt:
                        h.Taunt = true;
                        Emit(AEvent.Taunting, h.Id, h.Id, 0, "taunt", h.Name + " provoque les monstres.");
                        break;
                    case Op.Stun:
                        foreach (FoeUnit f in FoeTargets(fx.Sel, target))
                        {
                            if (f.Def.Unstoppable)
                            {
                                f.WeakPercent = Math.Max(f.WeakPercent, 50);
                                Emit(AEvent.Weakened, h.Id, f.Id, 50, "stun", f.Name + " est inébranlable : son action est réduite de moitié.");
                                continue;
                            }
                            f.Stunned = true;
                            Emit(AEvent.Stunned, h.Id, f.Id, 0, "stun", f.Name + " est hypnotisé : son action est annulée.");
                        }
                        break;
                    case Op.Weaken:
                        foreach (FoeUnit f in FoeTargets(fx.Sel, target))
                        {
                            f.WeakPercent = Math.Max(f.WeakPercent, fx.Amount);
                            Emit(AEvent.Weakened, h.Id, f.Id, fx.Amount, "weak", f.Name + " est affaibli (-" + fx.Amount + " %).");
                        }
                        break;
                    case Op.Empower:
                        foreach (HeroUnit a in HeroTargets(h, s, fx.Sel, target, false))
                        {
                            a.Empower += fx.Amount;
                            Emit(AEvent.ArmorGained, h.Id, a.Id, fx.Amount, "empower", a.Name + " : prochain coup +" + fx.Amount + ".");
                        }
                        break;
                    case Op.SwapIntent:
                        if (target is FoeUnit sf) SwapIntent(h, sf);
                        break;
                    case Op.CopyLastAllyPower:
                        CopyLast(h, targetId);
                        break;
                    case Op.ResolveNow:
                        if (target is FoeUnit rf) ResolveFoe(rf, true);
                        break;
                    case Op.ReduceCooldowns:
                        foreach (HeroUnit a in HeroTargets(h, s, fx.Sel, target, false))
                        {
                            foreach (CardSlot cs in a.Slots) cs.Cooldown = Math.Max(0, cs.Cooldown - fx.Amount);
                            Emit(AEvent.CooldownChanged, h.Id, a.Id, -fx.Amount, "haste", a.Name + " : recharges -" + fx.Amount + ".");
                        }
                        break;
                    case Op.ReduceAllyLongestCooldown:
                        foreach (HeroUnit a in HeroTargets(h, s, fx.Sel, target, false))
                        {
                            CardSlot longest = a.Slots.OrderByDescending(c => c.Cooldown).First();
                            longest.Cooldown = Math.Max(0, longest.Cooldown - fx.Amount);
                            Emit(AEvent.CooldownChanged, h.Id, a.Id, -fx.Amount, "haste", a.Name + " : " + longest.Card.Name + " recharge -" + fx.Amount + ".");
                        }
                        break;
                    case Op.Cleanse:
                        foreach (HeroUnit a in HeroTargets(h, s, fx.Sel, target, false))
                            foreach (CardSlot cs in a.Slots.Where(c => c.Cursed))
                            {
                                cs.Cursed = false;
                                Emit(AEvent.Cleansed, h.Id, a.Id, 0, "cleanse", cs.Card.Name + " de " + a.Name + " est purifiée.");
                            }
                        break;
                    case Op.DeathWard:
                        foreach (HeroUnit a in HeroTargets(h, s, fx.Sel, target, false))
                        {
                            a.DeathWard = true;
                            Emit(AEvent.DeathWarded, h.Id, a.Id, 0, "ward", a.Name + " est protégé de la mort ce tour.");
                        }
                        break;
                    case Op.CollectDebt:
                        foreach (FoeUnit f in FoeTargets(fx.Sel, target).ToList())
                        {
                            int debt = f[Suit.Denier];
                            if (debt == 0) continue;
                            f[Suit.Denier] = 0;
                            Emit(AEvent.DebtCollected, h.Id, f.Id, debt, "debt", h.Name + " encaisse " + debt + " Dette sur " + f.Name + ".");
                            Pure(h, f, debt * fx.Per, "debt");
                            if (h.PassiveSum(PassiveKind.ArmorOnDebtCollected) > 0) GainArmor(h, h, debt);
                        }
                        break;
                    case Op.ConsumeSuitBonus:
                        if (target is FoeUnit cf)
                        {
                            int stacks = cf[fx.Suit];
                            if (stacks > 0)
                            {
                                if (cf.SuitTypes >= 2) h.SuitsConsumedEarly += stacks;
                                cf[fx.Suit] = 0;
                                Emit(AEvent.SuitsConsumed, h.Id, cf.Id, stacks, "consume", h.Name + " consomme " + stacks + " " + SuitStatus[(int)fx.Suit] + ".");
                                Pure(h, cf, stacks * fx.Per, "execute");
                            }
                        }
                        break;
                    case Op.BonusPerSuitType:
                        if (target is FoeUnit bf && bf.SuitTypes > 0) Pure(h, bf, bf.SuitTypes * fx.Per, "crush");
                        break;
                    case Op.StealArmor:
                        if (target is FoeUnit af && af.Armor > 0)
                        {
                            int stolen = af.Armor;
                            af.Armor = 0;
                            GainArmor(h, h, stolen);
                        }
                        break;
                }
            }
            if (rageUsed > 0) h.Rage = 0;
            if (empowerUsed) h.Empower = 0;
            if (Find(targetId) is FoeUnit post && post.Alive)
            {
                if (s.Has(GraftFlag.CollectDebtNow) && post[Suit.Denier] > 0)
                {
                    int d = post[Suit.Denier];
                    post[Suit.Denier] = 0;
                    if (post.SuitTypes >= 1) h.SuitsConsumedEarly += d;
                    Emit(AEvent.DebtCollected, h.Id, post.Id, d, "debt", h.Name + " encaisse " + d + " Dette tout de suite.");
                    Pure(h, post, d * 2, "debt");
                }
                if (s.Has(GraftFlag.BurnNow) && post[Suit.Baton] > 0)
                {
                    int b = post[Suit.Baton];
                    post[Suit.Baton] = 0;
                    if (post.SuitTypes >= 1) h.SuitsConsumedEarly += b;
                    Pure(h, post, b * 2, "burn");
                }
                if (s.Has(GraftFlag.PurifyOthers))
                {
                    int removed = post.Suits.Where((v, i) => i != (int)Suit.Coupe).Sum();
                    if (removed > 0)
                    {
                        h.SuitsConsumedEarly += removed;
                        for (int i = 0; i < 4; i++) if (i != (int)Suit.Coupe) post.Suits[i] = 0;
                        Emit(AEvent.SuitsConsumed, h.Id, post.Id, removed, "purify", post.Name + " est purifié de ses autres Présages.");
                    }
                }
                if (s.Has(GraftFlag.ConsumeSuitsAfter) && post.SuitTotal > 0)
                {
                    int total = post.SuitTotal;
                    if (post.SuitTypes >= 2 || post.SuitTypes == 1) h.SuitsConsumedEarly += total;
                    Array.Clear(post.Suits, 0, 4);
                    Emit(AEvent.SuitsConsumed, h.Id, post.Id, total, "devour", h.Name + " dévore les Présages de " + post.Name + ".");
                    Pure(h, post, total, "devour");
                }
            }
        }

        private IEnumerable<FoeUnit> FoeTargets(Sel sel, Fighter target)
        {
            switch (sel)
            {
                case Sel.AllEnemies: return AliveFoes.ToList();
                case Sel.OtherEnemies: return AliveFoes.Where(f => f != target).ToList();
                case Sel.Target: return target is FoeUnit f && f.Alive ? new List<FoeUnit> { f } : new List<FoeUnit>();
                default: return new List<FoeUnit>();
            }
        }

        private IEnumerable<HeroUnit> HeroTargets(HeroUnit h, CardSlot s, Sel sel, Fighter target, bool supportive)
        {
            List<HeroUnit> list;
            switch (sel)
            {
                case Sel.Self: list = new List<HeroUnit> { h }; break;
                case Sel.AllHeroes: list = AliveHeroes.ToList(); break;
                case Sel.MostWoundedHero: list = AliveHeroes.OrderBy(a => (float)a.Hp / a.MaxHp).Take(1).ToList(); break;
                case Sel.Target: list = target is HeroUnit a && a.Alive ? new List<HeroUnit> { a } : new List<HeroUnit> { h }; break;
                default: list = new List<HeroUnit>(); break;
            }
            if (supportive && sel == Sel.Target && list.Count == 1 && (h.FauxPas || s.Has(GraftFlag.RandomHealTarget)))
            {
                bool wasFauxPas = h.FauxPas;
                h.FauxPas = false;
                var others = AliveHeroes.Where(o => o != list[0]).ToList();
                if (others.Count > 0)
                {
                    HeroUnit stray = others[_rng.Next(others.Count)];
                    if (wasFauxPas) Emit(AEvent.ShadowStruck, -1, stray.Id, 0, "fauxpas", "Une ombre fait trébucher le pouvoir de " + h.Name + " : il atteint " + stray.Name + ".");
                    list = new List<HeroUnit> { stray };
                }
            }
            return list;
        }

        private void SwapIntent(HeroUnit h, FoeUnit f)
        {
            FoeUnit other = AliveFoes.Where(o => o != f).OrderBy(o => o.Intent?.TotalDamage ?? 0).FirstOrDefault();
            if (other == null)
            {
                f.WeakPercent = Math.Max(f.WeakPercent, 50);
                Emit(AEvent.IntentSwapped, h.Id, f.Id, 50, "swap", f.Name + " se trompe de geste : son action est réduite de moitié.");
                return;
            }
            Move m = f.Intent;
            int t = f.IntentTarget;
            f.Intent = other.Intent;
            f.IntentTarget = other.IntentTarget;
            other.Intent = m;
            other.IntentTarget = t;
            Emit(AEvent.IntentSwapped, h.Id, f.Id, other.Id, "swap", "Bonneteau ! " + f.Name + " et " + other.Name + " échangent leurs intentions.");
        }

        private void CopyLast(HeroUnit h, int targetId)
        {
            if (_last == null || _last.Hero == h || _last.Slot.Card.Effects.Any(e => e.Op == Op.CopyLastAllyPower))
            {
                Emit(AEvent.Error, h.Id, -1, 0, null, "Rien à copier : la Fausse Pièce tombe à plat.");
                return;
            }
            int t = _last.TargetId;
            Fighter ft = Find(t);
            if (ft == null || !ft.Alive)
            {
                if (_last.Slot.Card.Target == PowerTarget.Enemy) t = AliveFoes.FirstOrDefault()?.Id ?? -1;
                else t = h.Id;
            }
            if (_last.Slot.Card.Target == PowerTarget.Self) t = h.Id;
            Emit(AEvent.PowerActivated, h.Id, t, -1, _last.Slot.Card.Id, h.Name + " copie " + _last.Slot.Card.Name + " !");
            _copying = true;
            var probe = new CardSlot { Card = _last.Slot.Card };
            foreach (Graft g in _last.Slot.Grafts) probe.Grafts.Add(g);
            Run(h, probe, _last.Slot.Card.Effects.ToList(), t);
            _copying = false;
        }

        private void Hit(HeroUnit h, FoeUnit f, int amount)
        {
            int dmg = amount + f[Suit.Epee];
            DamageFoe(h, f, dmg, "hit");
            if (f[Suit.Coupe] > 0 && !f.AveuHealed.Contains(h.Id) && h.Hp < h.MaxHp)
            {
                f.AveuHealed.Add(h.Id);
                Heal(null, h, f[Suit.Coupe]);
            }
        }

        private void Pure(HeroUnit h, FoeUnit f, int amount, string vfx) => DamageFoe(h, f, amount, vfx);

        private void DamageFoe(HeroUnit h, FoeUnit f, int amount, string vfx)
        {
            if (!f.Alive || amount <= 0) return;
            int absorbed = Math.Min(f.Armor, amount);
            f.Armor -= absorbed;
            int dmg = Math.Min(f.Hp, amount - absorbed);
            f.Hp -= dmg;
            if (h != null) h.DamageDealt += dmg;
            Emit(AEvent.Damaged, h?.Id ?? -1, f.Id, amount - absorbed, vfx, f.Name + " subit " + (amount - absorbed) + (absorbed > 0 ? " (" + absorbed + " bloqués)" : "") + ".");
            if (!f.Alive) FoeDies(f);
        }

        private void FoeDies(FoeUnit f)
        {
            Emit(AEvent.FoeDied, -1, f.Id, 0, "death", f.Name + " s'effondre en taches d'encre.");
            int debt = f[Suit.Denier];
            if (debt > 0 && Heroes.Any(h => h.Alive && h.HasPassive(PassiveKind.DebtSpreadOnDeath)))
            {
                FoeUnit next = AliveFoes.OrderByDescending(o => o.Hp).FirstOrDefault();
                if (next != null)
                {
                    next[Suit.Denier] += debt;
                    Emit(AEvent.SuitApplied, -1, next.Id, debt, "suit_denier", "La Dette passe à " + next.Name + " (" + debt + ").");
                }
            }
            Array.Clear(f.Suits, 0, 4);
            if (!AliveFoes.Any()) CheckEnd();
        }

        public void ApplySuit(HeroUnit h, FoeUnit f, Suit suit, int amount)
        {
            if (!f.Alive || amount <= 0) return;
            if (f.Def.Immune == suit)
            {
                Emit(AEvent.SuitApplied, h?.Id ?? -1, f.Id, 0, "immune", f.Name + " est insensible à " + SuitStatus[(int)suit] + ".");
                return;
            }
            f[suit] += amount;
            if (h != null) h.SuitsApplied += amount;
            Emit(AEvent.SuitApplied, h?.Id ?? -1, f.Id, amount, "suit_" + Vfx(suit), f.Name + " : +" + amount + " " + SuitStatus[(int)suit] + " (" + SuitNames[(int)suit] + ").");
        }

        public static string Vfx(Suit s) => s == Suit.Epee ? "epee" : s == Suit.Baton ? "baton" : s == Suit.Coupe ? "coupe" : "denier";

        private void GainArmor(HeroUnit source, HeroUnit h, int amount)
        {
            if (!h.Alive || amount <= 0) return;
            h.Armor += amount;
            if (source != null && source != h) source.ArmorGiven += amount;
            Emit(AEvent.ArmorGained, source?.Id ?? -1, h.Id, amount, "armor", h.Name + " : +" + amount + " armure.");
        }

        private void Heal(HeroUnit source, HeroUnit h, int amount)
        {
            if (!h.Alive || amount <= 0) return;
            int healed = Math.Min(amount, h.MaxHp - h.Hp);
            if (healed <= 0) return;
            h.Hp += healed;
            if (source != null) source.HealingDone += healed;
            Emit(AEvent.Healed, source?.Id ?? -1, h.Id, healed, "heal", h.Name + " récupère " + healed + " PV.");
        }

        public void DamageHero(FoeUnit source, HeroUnit h, int amount, string vfx)
        {
            if (!h.Alive || amount <= 0) return;
            int absorbed = Math.Min(h.Armor, amount);
            h.Armor -= absorbed;
            int rest = amount - absorbed;
            if (absorbed > 0)
            {
                int cap = h.PassiveSum(PassiveKind.RageOnArmorLoss);
                if (cap > 0 && h.Rage < cap) h.Rage++;
            }
            if (rest >= h.Hp && h.DeathWard)
            {
                rest = h.Hp - 1;
                h.DeathWard = false;
                Emit(AEvent.DeathWarded, -1, h.Id, 0, "ward_save", "L'Indulgence sauve " + h.Name + " in extremis !");
            }
            h.Hp -= Math.Min(h.Hp, rest);
            Emit(AEvent.Damaged, source?.Id ?? -1, h.Id, rest, vfx, h.Name + " subit " + rest + (absorbed > 0 ? " (" + absorbed + " bloqués)" : "") + ".");
            if (h.Hp * 2 < h.MaxHp && !h.BelowHalfTriggered)
            {
                h.BelowHalfTriggered = true;
                foreach (CardSlot s in h.Slots.Where(s => s.PassiveActive && s.Card.Passive == PassiveKind.ReadyBelowHalf))
                {
                    s.Cooldown = 0;
                    Emit(AEvent.CooldownChanged, h.Id, h.Id, 0, "second_wind", h.Name + " : Second souffle ! " + s.Card.Name + " est prête.");
                }
            }
            if (h.Alive && h.Hp * 4 < h.MaxHp)
                foreach (HeroUnit pr in AliveHeroes.Where(p => !p.LowTriggeredThisRound))
                    foreach (CardSlot s in pr.Slots.Where(s => s.PassiveActive && s.Card.Passive == PassiveKind.ReduceOnAllyLow && s.Cooldown > 0))
                    {
                        pr.LowTriggeredThisRound = true;
                        s.Cooldown--;
                    }
            if (!h.Alive)
            {
                Emit(AEvent.Downed, -1, h.Id, 0, "downed", h.Name + " est à terre.");
                h.Ended = true;
            }
        }

        public List<ArcanaEvent> EndTurn(int playerId)
        {
            int mark = Log.Count;
            HeroUnit h = HeroOf(playerId);
            if (Phase != APhase.HeroTurn || h == null) return Since(mark);
            h.Ended = true;
            if (Heroes.All(x => x.Ended || !x.Alive)) EndHeroTurn();
            return Since(mark);
        }

        private void EndHeroTurn()
        {
            ShopOpen = false;
            foreach (HeroUnit h in Heroes) h.ShopOffer.Clear();
            Resolution();
            if (CheckEnd()) return;
            MonsterTurn();
            if (CheckEnd()) return;
            BeginRound(false);
        }

        private bool CheckEnd()
        {
            if (Over) return true;
            if (Phase == APhase.NotStarted) return false;
            if (!AliveFoes.Any())
            {
                Phase = APhase.Victory;
                Emit(AEvent.Victory, -1, -1, Round, "victory", "Victoire en " + Round + " tours.");
                return true;
            }
            if (!AliveHeroes.Any())
            {
                Phase = APhase.Defeat;
                Emit(AEvent.Defeat, -1, -1, Round, "defeat", "Les héros sont tombés.");
                return true;
            }
            return false;
        }
    }

    public static class FoeExt
    {
        public static bool EnragePercentReached(this Foe def, FoeUnit f) => def.EnrageBelowPercent > 0 && f.Hp * 100 < f.MaxHp * def.EnrageBelowPercent;
    }
}
