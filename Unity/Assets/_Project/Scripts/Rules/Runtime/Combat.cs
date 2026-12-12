using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules
{
    public sealed class PlayerSetup
    {
        public int PlayerId;
        public string ClassId;
    }

    public sealed partial class Combat
    {
        public const int HandSize = 4;
        public const int EnergyPerTurn = 3;

        private readonly Catalog _catalog;
        private readonly Rng _rng;
        private readonly List<GameEvent> _pending = new List<GameEvent>();
        private int _nextId = 1;

        public readonly List<Hero> Heroes = new List<Hero>();
        public readonly List<Creature> Creatures = new List<Creature>();
        public readonly List<Monster> Monsters = new List<Monster>();
        public readonly List<GameEvent> Log = new List<GameEvent>();

        public Phase Phase { get; private set; } = Phase.NotStarted;
        public int StrengthPercent = 100;
        public int Round { get; private set; }
        public Rng Rng => _rng;
        public Catalog Catalog => _catalog;
        public bool Over => Phase == Phase.Victory || Phase == Phase.Defeat;

        public Combat(Catalog catalog, ulong seed)
        {
            _catalog = catalog;
            _rng = new Rng(seed);
        }

        public IEnumerable<Unit> AllUnits => Heroes.Cast<Unit>().Concat(Creatures).Concat(Monsters);

        public Unit FindUnit(int id) => AllUnits.FirstOrDefault(u => u.Id == id);

        public Hero HeroOf(int playerId) => Heroes.FirstOrDefault(h => h.PlayerId == playerId);

        public Hero AddHero(int playerId, string classId, int? hp = null)
        {
            ClassDef cls = _catalog.Classes[classId];
            var hero = new Hero
            {
                Id = _nextId++, Name = cls.Name, Side = Side.Heroes, PlayerId = playerId, Class = cls,
                MaxHp = cls.MaxHp, Hp = hp ?? cls.MaxHp
            };
            foreach (string cardId in cls.StarterDeck) hero.DrawPile.Add(NewCard(cardId));
            Heroes.Add(hero);
            return hero;
        }

        public Hero AddHero(HeroState state)
        {
            ClassDef cls = _catalog.Classes[state.ClassId];
            var hero = new Hero
            {
                Id = _nextId++, Name = cls.Name, Side = Side.Heroes, PlayerId = state.PlayerId, Class = cls,
                MaxHp = state.MaxHp, Hp = state.Hp
            };
            foreach (string cardId in state.Deck) hero.DrawPile.Add(NewCard(cardId));
            Heroes.Add(hero);
            return hero;
        }

        public CardInstance NewCard(string cardId) => new CardInstance { Id = _nextId++, Def = _catalog.Card(cardId) };

        public Result Start(string encounterId)
        {
            if (Phase != Phase.NotStarted) return Result.Fail("Le combat a déjà commencé.");
            if (Heroes.Count == 0) return Result.Fail("Aucun héros.");
            foreach (string monsterId in _catalog.Encounters[encounterId].Monsters)
            {
                MonsterDef def = _catalog.Monsters[monsterId];
                int hp = ScaleHp(def.Hp, Heroes.Count) * StrengthPercent / 100;
                Monsters.Add(new Monster { Id = _nextId++, Name = def.Name, Side = Side.Monsters, Def = def, Hp = hp, MaxHp = hp });
            }
            foreach (Hero hero in Heroes) _rng.Shuffle(hero.DrawPile);
            Emit(EventKind.CombatStarted, -1, -1, 0, "Le combat commence.");
            StartPlayerTurn();
            return Flush();
        }

        public static int ScaleHp(int baseHp, int heroes)
        {
            return baseHp + baseHp * HpPerExtraHeroPercent * (heroes - 1) / 100;
        }

        public const int HpPerExtraHeroPercent = 70;
        public const int DamagePerExtraHeroPercent = 30;

        public int ScaleDamage(int baseDamage)
        {
            int scaled = baseDamage + baseDamage * DamagePerExtraHeroPercent * (Heroes.Count - 1) / 100;
            return scaled * StrengthPercent / 100;
        }

        public Result Play(int playerId, int cardInstanceId, int targetId = -1)
        {
            Hero hero = HeroOf(playerId);
            if (Phase != Phase.PlayerTurn) return Result.Fail("Ce n'est pas le tour des joueurs.");
            if (hero == null) return Result.Fail("Joueur inconnu.");
            if (hero.Downed) return Result.Fail("Ton héros est à terre.");
            if (hero.EndedTurn) return Result.Fail("Tu as déjà fini ton tour.");
            CardInstance card = hero.Hand.FirstOrDefault(c => c.Id == cardInstanceId);
            if (card == null) return Result.Fail("Cette carte n'est pas dans ta main.");
            if (!card.Def.Playable) return Result.Fail("Cette carte ne peut pas être jouée.");
            int cost = CostOf(hero, card.Def);
            if (cost > hero.Energy) return Result.Fail("Pas assez d'énergie.");
            Unit target = ResolveChosenTarget(hero, card.Def, targetId, out string error);
            if (error != null) return Result.Fail(error);
            target = ApplyFumble(hero, card, target);

            hero.Energy -= cost;
            if (card.Def.Type == CardType.Spell && hero.SpellDiscount > 0) hero.SpellDiscount = 0;
            hero.Hand.Remove(card);
            bool stays = card.Def.Type == CardType.Creature || card.Def.Type == CardType.Equipment;
            (stays ? hero.Removed : hero.DiscardPile).Add(card);
            Emit(EventKind.CardPlayed, hero.Id, target?.Id ?? -1, cost,
                hero.Name + " joue " + card.Def.Name + (target != null && target != hero ? " sur " + target.Name : "") + ".");

            switch (card.Def.Type)
            {
                case CardType.Creature:
                    Summon(hero, card.Def.Creature);
                    break;
                case CardType.Equipment:
                    target.Attachments.Add(new Attachment { Name = card.Def.Name, Ability = card.Def.Ability });
                    Emit(EventKind.Equipped, hero.Id, target.Id, 0, card.Def.Name + " est attaché à " + target.Name + ".");
                    break;
                case CardType.Reaction:
                    if (card.Def.Ability != null) target.Attachments.Add(new Attachment { Name = card.Def.Name, Ability = card.Def.Ability, IsReaction = true });
                    Emit(EventKind.ReactionArmed, hero.Id, target.Id, 0, hero.Name + " prépare " + card.Def.Name + (target != hero ? " sur " + target.Name : "") + ".");
                    break;
            }
            RunEffects(card.Def.Effects, hero, hero, target, null);
            CheckEnd();
            return Flush();
        }

        public Result EndTurn(int playerId)
        {
            Hero hero = HeroOf(playerId);
            if (Phase != Phase.PlayerTurn) return Result.Fail("Ce n'est pas le tour des joueurs.");
            if (hero == null) return Result.Fail("Joueur inconnu.");
            if (hero.EndedTurn) return Result.Fail("Tu as déjà fini ton tour.");
            hero.EndedTurn = true;
            Emit(EventKind.PlayerEndedTurn, hero.Id, -1, 0, hero.Name + " a fini son tour.");
            if (Heroes.All(h => h.EndedTurn || h.Downed)) RunMonsterTurn();
            return Flush();
        }

        public Result ForceEndPlayerTurn()
        {
            if (Phase != Phase.PlayerTurn) return Result.Fail("Ce n'est pas le tour des joueurs.");
            foreach (Hero hero in Heroes) hero.EndedTurn = true;
            RunMonsterTurn();
            return Flush();
        }

        public int CostOf(Hero hero, CardDef def)
        {
            int cost = def.Cost;
            if (def.Type == CardType.Spell) cost -= hero.SpellDiscount;
            return cost < 0 ? 0 : cost;
        }

        public bool IsValidTarget(Hero hero, CardDef def, Unit target)
        {
            switch (def.Target)
            {
                case TargetKind.None:
                case TargetKind.Self:
                    return true;
                case TargetKind.Enemy:
                    return target != null && target.Side == Side.Monsters && target.Alive;
                case TargetKind.Ally:
                    return target != null && target.Side == Side.Heroes && target.Alive;
                default:
                    return false;
            }
        }

        private Unit ResolveChosenTarget(Hero hero, CardDef def, int targetId, out string error)
        {
            error = null;
            if (def.Target == TargetKind.None || def.Target == TargetKind.Self) return hero;
            Unit target = FindUnit(targetId);
            if (!IsValidTarget(hero, def, target))
            {
                error = def.Target == TargetKind.Enemy ? "Il faut cibler un ennemi vivant." : "Il faut cibler un allié debout.";
                return null;
            }
            return target;
        }

        private void StartPlayerTurn()
        {
            Round++;
            Phase = Phase.PlayerTurn;
            Emit(EventKind.RoundStarted, -1, -1, Round, "Tour " + Round + ".");
            foreach (Unit unit in Heroes.Cast<Unit>().Concat(Creatures))
            {
                unit.Block = 0;
                unit.Taunting = false;
            }
            foreach (Hero hero in Heroes)
            {
                hero.EndedTurn = hero.Downed;
                if (hero.Downed) continue;
                hero.Energy = System.Math.Max(0, EnergyPerTurn - hero.EnergyPenalty);
                hero.EnergyPenalty = 0;
                Draw(hero, _catalog.FixedHand ? hero.DrawPile.Count + hero.DiscardPile.Count : HandSize);
            }
            foreach (Unit unit in AllUnits)
                foreach (Attachment attachment in unit.Attachments) attachment.UsedThisTurn = false;
            foreach (Unit unit in Heroes.Cast<Unit>().Concat(Creatures).Where(u => u.Alive).ToList())
                Fire(unit, TriggerKind.TurnStart, null);
            foreach (Monster monster in Monsters.Where(m => m.Alive)) ChooseIntent(monster);
        }

        private void ChooseIntent(Monster monster)
        {
            List<MonsterMove> pattern = monster.Def.Pattern;
            monster.Intent = pattern[monster.MoveIndex % pattern.Count];
            monster.MoveIndex++;
            monster.IntentTarget = null;
            monster.RedirectTo = null;
            if (monster.Intent.Kind == MoveKind.Attack)
            {
                List<Hero> standing = Heroes.Where(h => h.Alive).ToList();
                if (standing.Count > 0) monster.IntentTarget = _rng.Pick(standing);
            }
            Emit(EventKind.IntentSet, monster.Id, monster.IntentTarget?.Id ?? -1, ScaleDamage(monster.Intent.Amount), DescribeIntent(monster));
        }

        public string DescribeIntent(Monster monster)
        {
            MonsterMove move = monster.Intent;
            if (monster.Def.HiddenIntent || move.Kind == MoveKind.Shadow) return monster.Name + " prépare quelque chose (?).";
            switch (move.Kind)
            {
                case MoveKind.Attack:
                    return monster.Name + " va attaquer " + (monster.IntentTarget?.Name ?? "?") + " (" + ScaleDamage(move.Amount) + (move.Hits > 1 ? " x" + move.Hits : "") + ").";
                case MoveKind.AttackAll:
                    return monster.Name + " va attaquer tout le monde (" + ScaleDamage(move.Amount) + ").";
                default:
                    return monster.Name + " va se protéger (" + ScaleDamage(move.Amount) + ").";
            }
        }

        private void RunMonsterTurn()
        {
            Phase = Phase.MonsterTurn;
            foreach (Unit unit in Heroes.Cast<Unit>().Concat(Creatures).Where(u => u.Alive).ToList())
            {
                Fire(unit, TriggerKind.TurnEnd, null);
                if (Over) return;
            }
            foreach (Creature creature in Creatures.Where(c => c.Alive && c.Attack > 0).ToList())
            {
                List<Monster> targets = Monsters.Where(m => m.Alive).ToList();
                if (targets.Count == 0) break;
                Monster target = _rng.Pick(targets);
                int damage = target.Marks > 0 ? creature.Attack * creature.MarkedMultiplier : creature.Attack;
                creature.AttackCount++;
                DealDamage(creature, target, damage, true);
                if (Over) return;
                if (creature.MarkEvery > 0 && creature.AttackCount % creature.MarkEvery == 0 && target.Alive)
                {
                    target.Marks++;
                    Emit(EventKind.Marked, creature.Id, target.Id, target.Marks, target.Name + " est marqué (" + target.Marks + ").");
                }
            }
            foreach (Hero hero in Heroes)
            {
                foreach (CardInstance card in hero.Hand.ToList())
                    if (card.Def.EndOfTurnInHand.Count > 0 && hero.Alive) RunEffects(card.Def.EndOfTurnInHand, hero, hero, hero, null);
                hero.DiscardPile.AddRange(hero.Hand);
                hero.Hand.Clear();
            }
            if (CheckEnd()) return;

            Emit(EventKind.MonsterTurnStarted, -1, -1, 0, "Les monstres agissent.");
            foreach (Monster monster in Monsters) monster.Block = 0;
            ResolveShadows();
            if (CheckEnd()) return;
            foreach (Monster monster in Monsters.ToList())
            {
                if (!monster.Alive) continue;
                ExecuteIntent(monster);
                if (CheckEnd()) return;
            }
            foreach (Unit unit in Heroes.Cast<Unit>().Concat(Creatures))
            {
                unit.Attachments.RemoveAll(a => a.IsReaction);
                unit.Ward = 0;
            }
            StartPlayerTurn();
        }

        private void ExecuteIntent(Monster monster)
        {
            MonsterMove move = monster.Intent;
            switch (move.Kind)
            {
                case MoveKind.Attack:
                    for (int i = 0; i < move.Hits && monster.Alive; i++)
                    {
                        Unit target = ResolveMonsterTarget(monster);
                        if (target == null) return;
                        DealDamage(monster, target, ScaleDamage(move.Amount), true);
                    }
                    break;
                case MoveKind.AttackAll:
                    foreach (Unit target in Heroes.Cast<Unit>().Concat(Creatures).Where(u => u.Alive).ToList())
                        if (monster.Alive) DealDamage(monster, target, ScaleDamage(move.Amount), true);
                    break;
                case MoveKind.Block:
                    GainBlock(monster, monster, ScaleDamage(move.Amount));
                    break;
            }
        }

        internal void ExecuteIntentForTest(Monster monster) => ExecuteIntent(monster);

        private Unit ResolveMonsterTarget(Monster monster)
        {
            if (monster.RedirectTo != null && monster.RedirectTo.Alive)
            {
                Unit redirected = monster.RedirectTo;
                monster.RedirectTo = null;
                Emit(EventKind.ShadowStruck, -1, redirected.Id, 0, "Une ombre détourne l'attaque de " + monster.Name + " vers " + redirected.Name + ".");
                return redirected;
            }
            List<Unit> taunting = Heroes.Cast<Unit>().Concat(Creatures).Where(u => u.Alive && (u.Taunting || IsPermanentTaunt(u))).ToList();
            if (taunting.Count > 0)
            {
                Unit hero = taunting.FirstOrDefault(u => u.Taunting);
                return hero ?? taunting[0];
            }
            if (monster.IntentTarget != null && monster.IntentTarget.Alive) return monster.IntentTarget;
            List<Hero> standing = Heroes.Where(h => h.Alive).ToList();
            return standing.Count == 0 ? null : _rng.Pick(standing);
        }

        private static bool IsPermanentTaunt(Unit unit) => unit is Creature c && c.PermanentTaunt;

        private void Summon(Hero owner, CreatureDef def)
        {
            var creature = new Creature
            {
                Id = _nextId++, Name = def.Name, Side = Side.Heroes, Owner = owner, Hp = def.Hp, MaxHp = def.Hp,
                Attack = def.Attack, PermanentTaunt = def.Taunt, MarkEvery = def.MarkEvery, MarkedMultiplier = def.MarkedMultiplier,
                SummonedRound = Round
            };
            if (def.Ability != null) creature.Attachments.Add(new Attachment { Name = def.Name, Ability = def.Ability });
            Creatures.Add(creature);
            Emit(EventKind.Summoned, owner.Id, creature.Id, def.Hp, owner.Name + " invoque " + def.Name + ".");
        }

        private void RunEffects(List<EffectDef> effects, Hero caster, Unit self, Unit chosen, Unit attacker)
        {
            foreach (EffectDef effect in effects)
            {
                foreach (Unit target in Select(effect.Target, caster, self, chosen, attacker))
                    Apply(effect, caster, self, target);
                if (Over) return;
            }
        }

        private List<Unit> Select(Selector selector, Hero caster, Unit self, Unit chosen, Unit attacker)
        {
            var list = new List<Unit>();
            switch (selector)
            {
                case Selector.ChosenTarget: if (chosen != null) list.Add(chosen); break;
                case Selector.Self: list.Add(caster ?? self); break;
                case Selector.Bearer: list.Add(self); break;
                case Selector.Attacker: if (attacker != null) list.Add(attacker); break;
                case Selector.AllEnemies: list.AddRange(Monsters.Where(m => m.Alive)); break;
                case Selector.AllHeroes: list.AddRange(Heroes.Where(h => h.Alive)); break;
                case Selector.MostWoundedAlly:
                    Unit wounded = Heroes.Cast<Unit>().Concat(Creatures).Where(u => u.Alive).OrderByDescending(u => u.MaxHp - u.Hp).ThenBy(u => u.Id).FirstOrDefault();
                    if (wounded != null) list.Add(wounded);
                    break;
                case Selector.RandomEnemy:
                    List<Monster> alive = Monsters.Where(m => m.Alive).ToList();
                    if (alive.Count > 0) list.Add(_rng.Pick(alive));
                    break;
            }
            return list;
        }

        private void Apply(EffectDef effect, Hero caster, Unit self, Unit target)
        {
            Unit source = (Unit)caster ?? self;
            switch (effect.Kind)
            {
                case EffectKind.Damage:
                    if (!target.Alive) return;
                    int amount = effect.Amount;
                    if (target.Marks > 0 && effect.MarkedMultiplier > 1)
                    {
                        amount *= effect.MarkedMultiplier;
                        if (effect.ConsumeMark) target.Marks--;
                    }
                    DealDamage(source, target, amount, false);
                    if (caster != null && !Over) Fire(caster, TriggerKind.DealtDamage, target);
                    break;
                case EffectKind.DamagePerMark:
                    if (!target.Alive || target.Marks == 0) return;
                    int marks = target.Marks;
                    target.Marks = 0;
                    DealDamage(source, target, effect.Amount * marks, false);
                    break;
                case EffectKind.Block:
                    if (target.Alive) GainBlock(source, target, effect.Amount);
                    break;
                case EffectKind.Heal:
                    if (!target.Alive) return;
                    int healed = System.Math.Min(effect.Amount, target.MaxHp - target.Hp);
                    target.Hp += healed;
                    if (target is Hero healedHero) healedHero.HealingReceived += healed;
                    Emit(EventKind.Healed, source.Id, target.Id, healed, target.Name + " récupère " + healed + " PV.");
                    break;
                case EffectKind.Mark:
                    if (!target.Alive) return;
                    target.Marks += effect.Amount;
                    Emit(EventKind.Marked, source.Id, target.Id, target.Marks, target.Name + " est marqué (" + target.Marks + ").");
                    break;
                case EffectKind.Taunt:
                    target.Taunting = true;
                    Emit(EventKind.Taunting, source.Id, target.Id, 0, target.Name + " provoque les monstres.");
                    break;
                case EffectKind.AddCurse:
                    if (target is Hero cursed)
                    {
                        CardInstance curse = NewCard(effect.RefId);
                        cursed.DrawPile.Insert(_rng.Next(cursed.DrawPile.Count + 1), curse);
                        cursed.AddedToDeck.Add(effect.RefId);
                        Emit(EventKind.CurseAdded, source.Id, target.Id, 0, "Une malédiction se glisse dans le deck de " + target.Name + ".");
                    }
                    break;
                case EffectKind.Draw:
                    if (target is Hero drawer) Draw(drawer, effect.Amount, !_catalog.FixedHand);
                    break;
                case EffectKind.SpellDiscount:
                    if (target is Hero discounted) discounted.SpellDiscount = effect.Amount;
                    break;
                case EffectKind.Ward:
                    target.Ward += effect.Amount;
                    Emit(EventKind.Warded, source.Id, target.Id, target.Ward, target.Name + " est protégé contre le prochain mauvais sort.");
                    break;
                case EffectKind.LoseEnergy:
                    if (target is Hero drained)
                    {
                        int lost = System.Math.Min(effect.Amount, drained.Energy);
                        drained.Energy -= lost;
                        Emit(EventKind.EnergyGained, source.Id, target.Id, -lost, target.Name + " perd " + lost + " énergie.");
                    }
                    break;
                case EffectKind.LoseHp:
                    LoseHp(source, target, effect.Amount);
                    break;
                case EffectKind.GainEnergy:
                    if (target is Hero charged)
                    {
                        charged.Energy += effect.Amount;
                        Emit(EventKind.EnergyGained, source.Id, target.Id, effect.Amount, target.Name + " gagne " + effect.Amount + " énergie.");
                    }
                    break;
            }
        }

        private void GainBlock(Unit source, Unit target, int amount)
        {
            target.Block += amount;
            Emit(EventKind.Blocked, source.Id, target.Id, amount, target.Name + " gagne " + amount + " bouclier.");
        }

        private void DealDamage(Unit source, Unit target, int amount, bool isAttack)
        {
            if (Over || !target.Alive) return;
            if (isAttack) Fire(target, TriggerKind.Attacked, source);
            int absorbed = System.Math.Min(target.Block, amount);
            target.Block -= absorbed;
            int lost = System.Math.Min(amount - absorbed, target.Hp);
            target.Hp -= lost;
            Emit(EventKind.Damaged, source.Id, target.Id, lost,
                source.Name + " inflige " + lost + " à " + target.Name + (absorbed > 0 ? " (" + absorbed + " bloqués)" : "") + ".");
            if (!target.Alive)
            {
                if (target is Hero)
                {
                    Emit(EventKind.Downed, source.Id, target.Id, 0, target.Name + " est à terre.");
                }
                else
                {
                    Emit(EventKind.Died, source.Id, target.Id, 0, target.Name + " meurt.");
                    if (target is Creature deadCreature) deadCreature.DiedRound = Round;
                    target.Attachments.Clear();
                }
                CheckEnd();
            }
            else if (isAttack)
            {
                Fire(target, TriggerKind.AfterAttacked, source);
            }
        }

        private void Fire(Unit bearer, TriggerKind trigger, Unit attacker)
        {
            foreach (Attachment attachment in bearer.Attachments.Where(a => a.Ability != null && a.Ability.Trigger == trigger).ToList())
            {
                if (!bearer.Alive || Over) return;
                if (attachment.Ability.OncePerTurn && attachment.UsedThisTurn) continue;
                if (attachment.Ability.OnlyIfHpBelow > 0 && bearer.Hp >= attachment.Ability.OnlyIfHpBelow) continue;
                attachment.UsedThisTurn = true;
                if (attachment.IsReaction)
                {
                    bearer.Attachments.Remove(attachment);
                    Emit(EventKind.ReactionTriggered, bearer.Id, attacker?.Id ?? -1, 0, attachment.Name + " se déclenche.");
                }
                RunEffects(attachment.Ability.Effects, null, bearer, null, attacker);
            }
        }

        private void Draw(Hero hero, int count, bool reshuffle = true)
        {
            for (int i = 0; i < count; i++)
            {
                if (hero.DrawPile.Count == 0)
                {
                    if (hero.DiscardPile.Count == 0 || !reshuffle) return;
                    hero.DrawPile.AddRange(hero.DiscardPile);
                    hero.DiscardPile.Clear();
                    _rng.Shuffle(hero.DrawPile);
                    Emit(EventKind.Shuffled, hero.Id, -1, hero.DrawPile.Count, hero.Name + " remélange sa défausse.", Visibility.Private, hero.PlayerId);
                }
                CardInstance card = hero.DrawPile[0];
                hero.DrawPile.RemoveAt(0);
                hero.Hand.Add(card);
                Emit(EventKind.CardDrawn, hero.Id, card.Id, 0, hero.Name + " pioche " + card.Def.Name + ".", Visibility.Private, hero.PlayerId);
                if (card.Def.OnDraw.Count > 0) RunEffects(card.Def.OnDraw, hero, hero, hero, null);
            }
        }

        private bool CheckEnd()
        {
            if (Over) return true;
            if (Monsters.All(m => !m.Alive))
            {
                Phase = Phase.Victory;
                foreach (Hero hero in Heroes.Where(h => h.Downed)) hero.Hp = 1;
                Emit(EventKind.Victory, -1, -1, 0, "Victoire !");
                return true;
            }
            if (Heroes.All(h => h.Downed))
            {
                Phase = Phase.Defeat;
                Emit(EventKind.Defeat, -1, -1, 0, "Défaite : toute l'équipe est à terre.");
                return true;
            }
            return false;
        }

        private void Emit(EventKind kind, int source, int target, int amount, string text, Visibility visibility = Visibility.Public, int forPlayer = -1)
        {
            var e = new GameEvent { Kind = kind, SourceId = source, TargetId = target, Amount = amount, Text = text, Visibility = visibility, ForPlayer = forPlayer };
            _pending.Add(e);
            Log.Add(e);
        }

        private Result Flush()
        {
            var result = new Result { Ok = true, Events = new List<GameEvent>(_pending) };
            _pending.Clear();
            return result;
        }

        public static List<GameEvent> VisibleTo(IEnumerable<GameEvent> events, int playerId)
        {
            return events.Where(e => e.Visibility == Visibility.Public || (e.Visibility == Visibility.Private && e.ForPlayer == playerId)).ToList();
        }
    }
}
