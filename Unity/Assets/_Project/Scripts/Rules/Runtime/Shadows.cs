using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules
{
    public sealed class ShadowAction
    {
        public ShadowKind Kind;
        public Unit Target;
        public Monster Monster;
        public int TraitorPlayerId = -1;
        public int Round;
        public bool Blocked;
        public string Outcome;

        public bool FromTraitor => TraitorPlayerId >= 0;
    }

    public sealed partial class Combat
    {
        public const int TraitorChargesPerCombat = 3;

        private readonly List<ShadowAction> _shadowQueue = new List<ShadowAction>();
        public readonly List<ShadowAction> ShadowHistory = new List<ShadowAction>();
        public int TraitorPlayerId = -1;
        public int TraitorCharges;
        private int _lastTraitorRound = -1;

        public bool CanUsePowerThisRound => _lastTraitorRound != Round;

        public static string PowerName(ShadowKind kind)
        {
            switch (kind)
            {
                case ShadowKind.Murmure: return "Murmure";
                case ShadowKind.Malefice: return "Maléfice";
                case ShadowKind.Siphon: return "Siphon";
                default: return "Faux pas";
            }
        }

        public Result UsePower(int playerId, ShadowKind kind, int targetId, int monsterId = -1)
        {
            if (playerId != TraitorPlayerId) return Result.Fail("Tu n'as pas de pouvoir maudit.");
            if (Phase != Phase.PlayerTurn) return Result.Fail("Les pouvoirs s'utilisent pendant le tour des joueurs.");
            Hero traitor = HeroOf(playerId);
            if (traitor == null || traitor.Downed) return Result.Fail("Tu es à terre.");
            if (TraitorCharges <= 0) return Result.Fail("Plus de charge pour ce combat.");
            if (!CanUsePowerThisRound) return Result.Fail("Un seul pouvoir par tour.");
            Hero target = Heroes.FirstOrDefault(h => h.Id == targetId);
            if (target == null || !target.Alive) return Result.Fail("Il faut cibler un héros debout.");
            Monster monster = null;
            if (kind == ShadowKind.Murmure)
            {
                monster = Monsters.FirstOrDefault(m => m.Id == monsterId);
                if (monster == null || !monster.Alive || monster.Intent == null || monster.Intent.Kind != MoveKind.Attack)
                    return Result.Fail("Choisis un monstre qui va attaquer un seul héros.");
            }
            TraitorCharges--;
            _lastTraitorRound = Round;
            _shadowQueue.Add(new ShadowAction { Kind = kind, Target = target, Monster = monster, TraitorPlayerId = playerId, Round = Round });
            Emit(EventKind.Sabotage, traitor.Id, target.Id, TraitorCharges,
                "Tu prépares " + PowerName(kind) + " sur " + target.Name + (monster != null ? " (" + monster.Name + ")" : "") + ". Charges restantes : " + TraitorCharges + ".",
                Visibility.Private, playerId);
            return Flush();
        }

        private void ResolveShadows()
        {
            foreach (Monster ombre in Monsters.Where(m => m.Alive && m.Intent != null && m.Intent.Kind == MoveKind.Shadow).ToList())
            {
                ShadowAction action = PlanMonsterShadow(ombre, ombre.Intent.Shadow);
                if (action != null) _shadowQueue.Add(action);
            }
            _rng.Shuffle(_shadowQueue);
            foreach (ShadowAction action in _shadowQueue.ToList())
            {
                ApplyShadow(action);
                ShadowHistory.Add(action);
                if (Over) break;
            }
            _shadowQueue.Clear();
        }

        private ShadowAction PlanMonsterShadow(Monster ombre, ShadowKind kind)
        {
            List<Hero> standing = Heroes.Where(h => h.Alive).ToList();
            if (standing.Count == 0) return null;
            if (kind == ShadowKind.Murmure)
            {
                List<Monster> attackers = Monsters.Where(m => m.Alive && m != ombre && m.Intent != null && m.Intent.Kind == MoveKind.Attack).ToList();
                if (attackers.Count == 0) kind = ShadowKind.Malefice;
                else
                {
                    Monster attacker = _rng.Pick(attackers);
                    List<Hero> others = standing.Where(h => h != attacker.IntentTarget).ToList();
                    if (others.Count == 0) others = standing;
                    return new ShadowAction { Kind = kind, Monster = attacker, Target = _rng.Pick(others), Round = Round };
                }
            }
            return new ShadowAction { Kind = kind, Target = _rng.Pick(standing), Round = Round };
        }

        private void ApplyShadow(ShadowAction action)
        {
            Unit target = action.Target;
            if (!target.Alive)
            {
                action.Outcome = "sans effet";
                return;
            }
            if (action.Kind != ShadowKind.Murmure && target.Ward > 0)
            {
                target.Ward--;
                action.Blocked = true;
                action.Outcome = "dissipé par Contre-sort";
                Emit(EventKind.ShadowStruck, -1, target.Id, 0, "Contre-sort dissipe une ombre autour de " + target.Name + ".");
                RecordSabotage(action);
                return;
            }
            switch (action.Kind)
            {
                case ShadowKind.Murmure:
                    if (action.Monster != null && action.Monster.Alive && action.Monster.Intent.Kind == MoveKind.Attack)
                    {
                        action.Monster.RedirectTo = target;
                        action.Outcome = "attaque de " + action.Monster.Name + " détournée vers " + target.Name;
                    }
                    else action.Outcome = "sans effet";
                    break;
                case ShadowKind.Malefice:
                    if (target is Hero cursed && _catalog.CurseIds.Count > 0)
                    {
                        string curseId = _catalog.CurseIds[_rng.Next(_catalog.CurseIds.Count)];
                        cursed.DrawPile.Insert(_rng.Next(cursed.DrawPile.Count + 1), NewCard(curseId));
                        cursed.CursesReceived++;
                        action.Outcome = _catalog.Card(curseId).Name + " dans le deck de " + target.Name;
                        Emit(EventKind.ShadowStruck, -1, target.Id, 0, "Une ombre glisse une malédiction dans le deck de " + target.Name + " pour ce combat.");
                    }
                    break;
                case ShadowKind.Siphon:
                    if (target is Hero drained)
                    {
                        drained.EnergyPenalty++;
                        action.Outcome = target.Name + " perd 1 énergie au tour suivant";
                        Emit(EventKind.ShadowStruck, -1, target.Id, 0, "Une ombre engourdit " + target.Name + " : 1 énergie de moins au prochain tour.");
                    }
                    break;
                case ShadowKind.FauxPas:
                    if (target is Hero clumsy)
                    {
                        clumsy.Fumble = true;
                        action.Outcome = "le prochain soin ou bouclier de " + target.Name + " ratera sa cible";
                    }
                    break;
            }
            RecordSabotage(action);
        }

        private void RecordSabotage(ShadowAction action)
        {
            string author = action.FromTraitor ? "le traître (" + HeroOf(action.TraitorPlayerId).Name + ")" : "l'Ombre";
            Emit(EventKind.Sabotage, -1, action.Target.Id, action.FromTraitor ? 1 : 0,
                "Tour " + action.Round + " : " + PowerName(action.Kind) + " par " + author + ", " + action.Outcome + ".", Visibility.HostOnly);
        }

        private Unit ApplyFumble(Hero hero, CardInstance card, Unit target)
        {
            if (!hero.Fumble || card.Def.Type != CardType.Spell || card.Def.Target != TargetKind.Ally) return target;
            if (!card.Def.Effects.Any(e => (e.Kind == EffectKind.Block || e.Kind == EffectKind.Heal) && e.Target == Selector.ChosenTarget)) return target;
            List<Hero> others = Heroes.Where(h => h.Alive && h != target).ToList();
            hero.Fumble = false;
            if (others.Count == 0) return target;
            Hero landed = _rng.Pick(others);
            Emit(EventKind.ShadowStruck, -1, hero.Id, 0, hero.Name + " trébuche : " + card.Def.Name + " tombe sur " + landed.Name + " au lieu de " + target.Name + ".");
            return landed;
        }

        private void LoseHp(Unit source, Unit target, int amount)
        {
            if (Over || !target.Alive) return;
            int lost = System.Math.Min(amount, target.Hp);
            target.Hp -= lost;
            Emit(EventKind.Damaged, source.Id, target.Id, lost, target.Name + " perd " + lost + " PV.");
            if (!target.Alive)
            {
                Emit(target is Hero ? EventKind.Downed : EventKind.Died, source.Id, target.Id, 0, target.Name + (target is Hero ? " est à terre." : " meurt."));
                CheckEnd();
            }
        }
    }
}
