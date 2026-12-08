using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Arcana
{
    /// Les robots et les fioles : on les garde pour les combats qui comptent, on les sort quand quelqu'un va tomber,
    /// et on ne les laisse pas dormir quand les poches sont pleines.
    public static class FioleBot
    {
        /// Utilise au plus une fiole. Vrai si une fiole est partie.
        public static bool UseOne(ArcanaCombat k, HeroUnit h, BotStyle st, Rng rng)
        {
            if (k.Over || k.Announcing || !h.Alive || h.Ended || h.Fioles.Count == 0) return false;
            bool big = k.Boss != null || (k.Encounter != null && (k.Encounter.Elite || k.Encounter.Boss));
            bool full = h.Fioles.Count >= k.Catalog.Balance.FioleSlots;
            double best = 0; int slot = -1, target = -1;
            for (int i = 0; i < h.Fioles.Count; i++)
            {
                Fiole f = h.Fioles[i];
                foreach (int t in Targets(k, h, f))
                {
                    if (!k.CanUseFiole(h.Id, i, t)) continue;
                    double s = st == BotStyle.Traitre ? TraitorScore(k, h, f, t, big) : Score(k, h, f, t, big, full);
                    if (s > best) { best = s; slot = i; target = t; }
                }
            }
            if (slot < 0 || best < 1) return false;
            return k.UseFiole(h.Id, slot, target);
        }

        private static IEnumerable<int> Targets(ArcanaCombat k, HeroUnit h, Fiole f)
        {
            switch (f.Aim)
            {
                case Aim.Enemy: return k.AliveFoes.Select(x => x.Id).ToList();
                case Aim.Ally: return k.Heroes.Select(x => x.Id).ToList();
                default: return new[] { -1 };
            }
        }

        /// Ce qu'un héros va prendre ce tour, armure déduite.
        private static int Leak(ArcanaCombat k, HeroUnit x) => x.Alive ? Math.Max(0, k.IncomingFor(x) - x.Armor) : 0;
        private static bool InDanger(ArcanaCombat k, HeroUnit x) => x.Alive && (Leak(k, x) >= x.Hp || (Leak(k, x) >= 8 && (x.Hp - Leak(k, x)) * 100 < x.MaxHp * 30));

        private static double Score(ArcanaCombat k, HeroUnit h, Fiole f, int t, bool big, bool full)
        {
            HeroUnit th = f.Aim == Aim.Ally ? k.Hero(t) : null;
            FoeUnit tf = f.Aim == Aim.Enemy ? k.Foe(t) : null;
            double s = 0;
            // Poches pleines au premier tour : la moins bonne part, pour faire de la place à la prochaine.
            if (full && k.Round == 1 && !f.Rare) s += 0.6 + (10 - f.Note) / 20.0;
            foreach (Fx fx in f.Effects)
            {
                switch (fx.Op)
                {
                    case Op.Revive:
                        if (th != null && !th.Alive) s += 6;
                        else if (th != null && th.Hp * 100 < th.MaxHp * 25) s += 1.2;
                        break;
                    case Op.Heal:
                        if (th != null && th.Alive && th.MaxHp - th.Hp >= fx.Amount && th.Hp * 100 < th.MaxHp * 45) s += 1.5 + (100 - th.Hp * 100 / th.MaxHp) / 50.0;
                        break;
                    case Op.Armor:
                        if (fx.Sel == Sel.AllHeroes)
                        {
                            int saved = k.AliveHeroes.Sum(x => Math.Min(fx.Amount, Leak(k, x)));
                            if (k.AliveHeroes.Any(x => InDanger(k, x)) && saved >= fx.Amount * 2) s += 1.5 + saved / 12.0;
                        }
                        else if (th != null && InDanger(k, th)) s += 1.5 + Math.Min(fx.Amount, Leak(k, th)) / 6.0;
                        break;
                    case Op.Sap:
                        {
                            bool danger = k.AliveHeroes.Any(x => InDanger(k, x));
                            int hitters = k.AliveFoes.Count(x => k.IntentDamage(x) > 0);
                            if (danger && hitters > 0) s += 1.4 + hitters * 0.5;
                        }
                        break;
                    case Op.Weak:
                        if (tf != null && big && k.IntentDamage(tf) >= 8) s += 1.2 + k.IntentDamage(tf) / 20.0;
                        break;
                    case Op.Damage:
                        if (fx.Sel == Sel.AllEnemies)
                        {
                            int kills = k.AliveFoes.Count(x => x.Hp + x.Armor <= fx.Amount);
                            if (kills > 0) s += 1.2 + kills;
                            else if (big && k.AliveFoes.Count() >= 2) s += 1.1;
                        }
                        else if (tf != null)
                        {
                            if (tf.Hp + tf.Armor <= fx.Amount && tf.Hp >= fx.Amount / 3) s += 2 + k.IntentDamage(tf) / 10.0;
                            else if (big && k.Round >= 2) s += 1.05 + tf.Hp / 400.0;
                        }
                        break;
                    case Op.Mark:
                        if (tf != null && big && k.Round <= 2) s += 0.4 + tf.MaxHp / 300.0;
                        break;
                    case Op.Energy:
                    case Op.Draw:
                    case Op.EchoNext:
                        if (th == h && big && k.Round <= 2 && h.Hand.Count >= 3) s += 0.6;
                        else if (fx.Sel == Sel.AllHeroes && big && k.Round <= 2) s += 0.3;
                        break;
                    case Op.Force:
                        if (th == h && big && k.Round == 1) s += 1.3;
                        break;
                    case Op.LoseHp:
                        if (th != null && th.Hp * 100 < th.MaxHp * 60) s -= 5;
                        break;
                    case Op.AddCard:
                    case Op.FoeForce:
                        s -= 0.9;
                        break;
                }
            }
            return s;
        }

        /// Le possédé : il sert les fioles louches à ses alliés (« tiens, ça va t'aider ») et garde les bonnes pour son alibi.
        private static double TraitorScore(ArcanaCombat k, HeroUnit h, Fiole f, int t, bool big)
        {
            HeroUnit th = f.Aim == Aim.Ally ? k.Hero(t) : null;
            if (f.Louche)
            {
                if (f.Aim == Aim.Ally) return th != null && th != h && th.Alive ? 2 + (100 - th.Hp * 100 / th.MaxHp) / 50.0 : 0;
                return 2;
            }
            // Alibi : il relève un allié tombé ou soigne un mourant, comme tout le monde.
            double s = Score(k, h, f, t, big, false);
            return s >= 2.5 ? s : 0;
        }
    }
}
