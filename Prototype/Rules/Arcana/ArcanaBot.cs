using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Arcana
{
    public enum BotStyle { Coordonne, Solo, Traitre }

    /// Joueur automatique : sert à équilibrer par simulation et à remplir une table.
    public static class ArcanaBot
    {
        /// Fait jouer tous les héros pour ce tour, puis termine leur tour.
        public static void PlayRound(ArcanaCombat k, Func<int, BotStyle> style, Rng rng, List<int> loucheSeen = null)
        {
            if (k.Announcing) PlayBoss(k, rng);
            int round = k.Round;
            // Un héros enfermé passe en dernier : ses alliés ont peut-être de quoi le libérer avant.
            List<HeroUnit> order = k.Heroes.Where(h => h.Alive && !h.Ended).OrderBy(h => h.Jailed > 0 ? 1 : 0).ThenBy(h => Priority(h.Class.Id)).ToList();
            foreach (HeroUnit h in order)
            {
                if (k.Over || k.Round != round) return;
                BotStyle st = style(h.Id);
                if (st == BotStyle.Traitre) Voices(k, h, rng);
                int guard = 0;
                while (!k.Over && k.Round == round && h.Alive && !h.Ended && guard++ < 60)
                {
                    if (FioleBot.UseOne(k, h, st, rng)) continue;
                    if (!PlayBest(k, h, st, rng, loucheSeen)) break;
                }
                if (!k.Over && k.Round == round) k.EndTurn(h.Id);
            }
        }

        /// Un seul pas pour un seul héros (table remplie par des robots, un siège à la fois) : joue sa meilleure carte.
        /// Faux s'il n'a plus rien d'utile à jouer : à l'appelant de terminer son tour.
        public const int MaxBotPlays = 40;

        public static bool PlayOne(ArcanaCombat k, int heroId, BotStyle st, Rng rng)
        {
            HeroUnit h = k.Heroes.FirstOrDefault(x => x.Id == heroId);
            if (h == null || k.Over || !h.Alive || h.Ended) return false;
            // Garde-fou : un robot ne joue pas plus de MaxBotPlays cartes par tour (des cartes à 0 qui piochent peuvent tourner en rond).
            if (h.CardsPlayed >= MaxBotPlays) return false;
            if (FioleBot.UseOne(k, h, st, rng)) return true;
            return PlayBest(k, h, st, rng, null);
        }

        private static int Priority(string cls)
        {
            switch (cls)
            {
                case ArcanaContent.Hibou: return 0;
                case ArcanaContent.Crapaud: return 1;
                case ArcanaContent.Serpent: return 2;
                default: return 3;
            }
        }

        /// Pour mesurer la part de réflexion du combat (Sim « diagnostic ») : Reflechi = le robot habituel ;
        /// OrdreHasard = les cartes que le robot juge utiles, jouées dans un ordre tiré au hasard (chacune sur sa meilleure cible) ;
        /// Hasard = n'importe quelle carte jouable, sur n'importe quelle cible, tant qu'il peut en jouer une (« on balance tout »).
        /// Le possédé joue toujours comme d'habitude. Ne sert qu'aux mesures : le jeu reste sur Reflechi.
        public enum BotMind { Reflechi, OrdreHasard, Hasard }
        public static BotMind Mind = BotMind.Reflechi;

        private static bool PlayCareless(ArcanaCombat k, HeroUnit h, BotStyle st, Rng rng, List<int> loucheSeen)
        {
            var picks = new List<KeyValuePair<int, int>>();
            for (int i = 0; i < h.Hand.Count; i++)
            {
                CardInst c = h.Hand[i];
                if (c.Def.Unplayable || k.CostOf(h, c) > h.Energy) continue;
                if (Mind == BotMind.Hasard)
                {
                    foreach (int t in Targets(k, h, c)) if (k.CanPlay(h.Id, i, t)) picks.Add(new KeyValuePair<int, int>(i, t));
                    continue;
                }
                double best = 0.5; int bt = int.MinValue;
                foreach (int t in Targets(k, h, c))
                {
                    if (!k.CanPlay(h.Id, i, t)) continue;
                    double s = Score(k, h, c, t, st) + k.TraitAdvice(h, c, t) - 1.2 * k.CostOf(h, c);
                    if (s > best) { best = s; bt = t; }
                }
                if (bt != int.MinValue) picks.Add(new KeyValuePair<int, int>(i, bt));
            }
            if (picks.Count == 0) return false;
            KeyValuePair<int, int> p = picks[rng.Next(picks.Count)];
            if (loucheSeen != null && h.Hand[p.Key].Def.Louche) loucheSeen.Add(h.Id);
            return k.Play(h.Id, p.Key, p.Value);
        }

        private static bool PlayBest(ArcanaCombat k, HeroUnit h, BotStyle st, Rng rng, List<int> loucheSeen)
        {
            if (Mind != BotMind.Reflechi && st != BotStyle.Traitre) return PlayCareless(k, h, st, rng, loucheSeen);
            double best = 0.5; int bi = -1, bt = -1;
            for (int i = 0; i < h.Hand.Count; i++)
            {
                CardInst c = h.Hand[i];
                if (c.Def.Unplayable || k.CostOf(h, c) > h.Energy) continue;
                foreach (int t in Targets(k, h, c))
                {
                    if (!k.CanPlay(h.Id, i, t)) continue;
                    double s = Score(k, h, c, t, st) + (st == BotStyle.Traitre ? 0 : k.TraitAdvice(h, c, t)) - 1.2 * k.CostOf(h, c) + rng.Next(100) / 400.0;
                    if (s > best) { best = s; bi = i; bt = t; }
                }
            }
            if (bi < 0) return false;
            if (loucheSeen != null && h.Hand[bi].Def.Louche) loucheSeen.Add(h.Id);
            return k.Play(h.Id, bi, bt);
        }

        private static IEnumerable<int> Targets(ArcanaCombat k, HeroUnit h, CardInst c)
        {
            switch (k.AimOf(h, c))
            {
                case Aim.Enemy: return k.AliveFoes.Select(f => f.Id).ToList();
                case Aim.Ally: return k.Heroes.Select(x => x.Id).ToList();
                case Aim.Other: return k.Heroes.Where(x => x != h).Select(x => x.Id).ToList();
                default: return new[] { -1 };
            }
        }

        public static int Incoming(ArcanaCombat k, HeroUnit h) => k.Duel != null ? k.Duel.Expected(k, h) : k.IncomingFor(h);

        /// Joue le tour d'annonce de Melchisédech quand personne ne tient le siège (simulations,
        /// joueur absent, temps écoulé). Glouton : frappe le plus fragile, se soigne et se renforce à propos.
        public static void PlayBoss(ArcanaCombat k, Rng rng)
        {
            BossSeat s = k.Boss;
            if (s == null || !k.Announcing) return;
            int guard = 0;
            while (k.Announcing && guard++ < 20)
            {
                List<HeroUnit> alive = k.AliveHeroes.ToList();
                if (alive.Count == 0) break;
                HeroUnit weak = alive.OrderBy(h => h.Hp + h.Armor).First();
                // Sa Proie, tant qu'elle est debout : c'est elle qu'il vise.
                HeroUnit prey = k.Hero(k.BossPrey);
                HeroUnit focus = prey != null && prey.Alive ? prey : weak;
                bool hasSwoop = s.Hand.Any(c => c.Move.Op == MoveOp.Swoop && c.Cost <= s.Energy);
                bool attackLeft = s.Hand.Any(c => c.Move.IsAttack && c.Cost <= s.Energy);
                bool struck = s.Committed.Any(p => p.Card.Move.IsAttack);
                BossPlay last = k.FetchedBy(null);
                int best = -1; double bestScore = 0.5; int bestTarget = -1;
                for (int i = 0; i < s.Hand.Count; i++)
                {
                    BossCard c = s.Hand[i];
                    if (c.Cost > s.Energy) continue;
                    Move m = c.Move;
                    double sc = 0; int target = c.NeedsTarget ? focus.Id : -1;
                    switch (m.Op)
                    {
                        case MoveOp.Attack:
                        case MoveOp.Anvil:
                        case MoveOp.Swoop:
                            {
                                // les Serres du Hibou : le double sur un héros sans Armure ; il ne sait pas encore ce que la table posera, il compte une fois et demie
                                int d = (k.HitValue(s.Unit, m.Amount) * (m.Op == MoveOp.Swoop ? 3 : 2) / 2 + (focus.Id == k.BossPrey ? k.BossPreyBonus : 0)) * m.Hits;
                                int already = s.Committed.Where(p => p.Target == focus.Id && p.Card.Move.IsAttack && p.Card.Move.Op != MoveOp.AttackAll).Sum(p => k.BossPlayHit(p) * p.Card.Move.Hits);
                                sc = d + (d + already >= focus.Hp + focus.Armor ? 25 : 0);
                                if (m.Op == MoveOp.Anvil) sc += k.Round <= 6 ? 14 : 6;
                                break;
                            }
                        case MoveOp.AttackAll: sc = k.HitValue(s.Unit, m.Amount) * m.Hits * alive.Count * 0.85; break;
                        case MoveOp.Armor: sc = m.Amount * 0.45; break;
                        case MoveOp.Strengthen: sc = k.Round <= 4 ? 34 : 10; break;
                        case MoveOp.HealAllies: sc = s.Unit.MaxHp - s.Unit.Hp >= m.Amount ? 38 : 0; break;
                        case MoveOp.Dissonance:
                            {
                                int lit = s.Unit.Tagged.Count(x => x);
                                sc = lit >= 2 ? 22 : lit > 0 || s.Unit.Marks.Sum() > 0 ? 6 : 0;
                                sc += ShakeOffScore(s, struck, attackLeft);
                                break;
                            }
                        case MoveOp.Purge: sc = s.Unit.Marks.Sum() * 2.2 + ShakeOffScore(s, struck, attackLeft); break;
                        case MoveOp.Stigma: sc = 11; target = alive[rng.Next(alive.Count)].Id; break;
                        case MoveOp.NumbAll: sc = 13 * alive.Count; break;
                        case MoveOp.Numb: sc = 13; target = alive.OrderByDescending(h => h.Hand.Count).First().Id; break;
                        // ----- les cartes d'hôte -----
                        case MoveOp.Shell: sc = s.Unit.Thorns > 0 ? m.Amount * 0.45 : m.Amount * 0.45 + m.Extra * 4; break;
                        // le vol ne vaut que posé avant ses coups : il passe en tête tant qu'aucun coup n'est posé
                        case MoveOp.Steal: sc = !struck && attackLeft ? 60 : struck ? 0 : 9; break;
                        case MoveOp.Pawn: sc = focus.Hp - focus.Gage <= m.Amount + 14 ? 40 : 16; break;
                        // les Yeux du Hibou enlèvent de l'Armure avant ses coups : ils ne valent que posés en tête, surtout devant les Serres
                        case MoveOp.Veil: sc = struck ? 0 : hasSwoop ? 80 : attackLeft ? 40 : 0; break;
                        case MoveOp.Scorch: sc = m.Amount * (m.Amount + 1) / 2.0 * alive.Count * 0.85; break;
                        case MoveOp.Bellows: sc = alive.Sum(h => h.Burn * (3 * h.Burn + 1) / 2.0) * 0.85; break;
                        case MoveOp.DarkBubble: sc = k.HitValue(s.Unit, m.Amount) * 0.9; break;
                        case MoveOp.Eel: sc = s.Unit.Slip > 0 ? 6 : 22; break;
                        case MoveOp.Hunt: sc = prey != null && prey.Alive ? 0 : !struck ? 65 : 12; target = weak.Id; break;
                        // ----- les yeux (gardés en main : il attend le bon moment) -----
                        case MoveOp.Glare:
                            {
                                // le héros sur qui ce qui est déjà posé ce tour ferait le plus de dégâts en plus ; il l'ouvre pour un gros coup, ou pour tuer
                                HeroUnit on = alive.Where(h => h.Jailed == 0).OrderByDescending(h => k.IncomingFor(h)).ThenBy(h => h.Hp + h.Armor).FirstOrDefault();
                                int inc = on != null ? k.IncomingFor(on) : 0, extra = inc * k.B.EvilEyePercent / 100;
                                bool kills = on != null && inc + extra >= on.Hp + on.Armor && inc < on.Hp + on.Armor;
                                sc = kills ? 70 + extra : extra >= 18 ? extra : 0;
                                if (on != null) target = on.Id;
                                break;
                            }
                        case MoveOp.Mend:
                            {
                                FoeUnit hurt = k.AliveFoes.OrderByDescending(f => f.MaxHp - f.Hp).FirstOrDefault();
                                sc = hurt != null && (hurt.MaxHp - hurt.Hp) * 100 >= hurt.MaxHp * 45 ? 60 : 0;
                                break;
                            }
                        case MoveOp.Fetch:
                            {
                                // elle rejoue la carte posée juste avant : il la pose derrière son meilleur coup
                                if (last == null) { sc = 0; break; }
                                Move lm = last.Card.Move;
                                if (lm.Op == MoveOp.AttackAll) sc = k.BossPlayHit(last) * lm.Hits * alive.Count * 0.85 + 2;
                                else if (lm.IsAttack) sc = k.BossPlayHit(last) * lm.Hits + 2;
                                else if (lm.Op == MoveOp.Armor || lm.Op == MoveOp.Shell) sc = lm.Amount * 0.45;
                                else sc = 6;
                                break;
                            }
                        default: sc = 5; break;
                    }
                    if (m.Op != MoveOp.Veil && m.Op != MoveOp.Steal && m.Op != MoveOp.Hunt) sc /= Math.Max(1, c.Cost) * 0.6 + 0.4;
                    sc += rng.Next(100) / 100.0;
                    if (sc > bestScore) { bestScore = sc; best = i; bestTarget = target; }
                }
                if (best < 0) break;
                Move bm = s.Hand[best].Move;
                // S'il a encore le droit de cacher une carte (Balance.BossHiddenPerTurn, 0 dans le jeu), il en cache une sur deux.
                bool hide = s.HiddenLeft > 0 && bm.IsAttack && rng.Next(100) < 50;
                if (!k.BossPlayCard(best, bestTarget, hide)) break;
            }
            k.BossCommit();
        }

        /// Affaibli : se nettoyer avant de frapper rend leur force aux coups posés ensuite.
        private static double ShakeOffScore(BossSeat s, bool struck, bool attackLeft)
            => s.Unit.Weak <= 0 ? 0 : !struck && attackLeft ? 26 : s.Unit.Weak > 1 ? 12 : 0;

        /// Le Hibou en Ombre : l'Armure ou le soin de la carte devient des dégâts.
        private static double ShadowScore(ArcanaCombat k, HeroUnit h, CardInst c, Fx fx, int n)
        {
            double s = 0;
            foreach (FoeUnit f in k.ShadowTargets(h, fx))
            {
                int per = k.PreviewHit(h, f, c, k.ShadowAmount(n, ArcanaCombat.ShadowHitsAll(h, fx)));
                s += Math.Min(per, f.Hp + f.Armor) + (per >= f.Hp + f.Armor ? 6 : 0);
            }
            return s;
        }

        private static double ArmorValue(ArcanaCombat k, HeroUnit t, int n)
        {
            if (t == null || !t.Alive) return -5;
            int need = Math.Max(0, Incoming(k, t) - t.Armor);
            int used = Math.Min(n, need);
            double keep = t.Has(PassiveKind.KeepArmor) ? 0.8 : t.Has(PassiveKind.KeepArmorHalf) ? 0.45 : 0.08;
            return used * 1.15 + (n - used) * keep;
        }

        private static double MarkValue(ArcanaCombat k, HeroUnit h, FoeUnit f, Suit s, int n, BotStyle st)
        {
            if (f == null || !f.Alive) return 0;
            double v;
            switch (s)
            {
                case Suit.Epee: v = n * 2.2 * Math.Min(4, k.AliveHeroes.Count()) / 2.0; break;
                case Suit.Baton: v = n * (f.Hp > 25 ? 1.7 : 0.8); break;
                case Suit.Coupe: v = n * 1.4 * k.AliveHeroes.Count() / 2.0; break;
                default: v = n * (f.Marks[(int)Suit.Denier] + n >= f.Hp ? 2.5 : 0.75); break;
            }
            if (!k.Catalog.Balance.Assault) return v;
            bool lit = f.Tagged[(int)s];
            bool completes = !lit && k.ArcaneReady(f, s) && k.StandingSuits.Count() > 1;
            if (completes) v += st == BotStyle.Traitre ? -30 : 30;
            else if (st == BotStyle.Coordonne && !lit)
                v = v * 1.25 + 3 * k.StandingSuits.Count(o => o != s && f.Tagged[(int)o]);
            return v;
        }

        /// Ce que rapportent n cartes Muées de plus : les pouvoirs de la Peau Morte, et la carte en main qui attend « si tu as Mué une carte ce tour ».
        private static double MueBonus(ArcanaCombat k, HeroUnit h, CardInst c, int n)
        {
            if (n <= 0) return 0;
            double v = n * (h.Power(PassiveKind.ArmorOnExhaust) * 0.9 + h.Power(PassiveKind.DrawOnExhaust) * 2.4 + h.Power(PassiveKind.ExhaustDamageAll) * k.AliveFoes.Count() * 0.9
                + h.Power(PassiveKind.ExhaustBurnAll) * k.AliveFoes.Count() * 1.4
                + (h.Familiar != null ? h.Power(PassiveKind.ExhaustFeeds) * 1.5 : 0));
            if (!h.ExhaustedThisTurn)
            {
                v += h.Power(PassiveKind.DrawOnFirstExhaust) * 2.4;
                if (h.Hand.Any(q => q != c && q.Def.Effects.Any(e => e.IfExhausted) && k.CostOf(h, q) <= h.Energy - k.CostOf(h, c))) v += 5;
            }
            return v;
        }

        private static double Score(ArcanaCombat k, HeroUnit h, CardInst c, int target, BotStyle st)
        {
            ArcanaCard d = c.Def;
            Aim aim = k.AimOf(h, c);
            FoeUnit tf = aim == Aim.Enemy ? k.Foe(target) : aim == Aim.None && ArcanaCombat.FallsOnDesignated(h, c) ? k.Designated(h) : null;
            HeroUnit th = aim == Aim.Ally || aim == Aim.Other ? k.Hero(target) : null;
            double s = 0;
            int x = d.CostX ? h.Energy : 0;
            if (d.CostX && x == 0) return -10;
            int counted = 0;
            foreach (Fx fx in d.Effects)
            {
                if (fx.IfExhausted && !h.ExhaustedThisTurn) continue;
                int n = k.Value(c, fx);
                int hits = fx.X ? x : fx.Hits;
                switch (fx.Op)
                {
                    case Op.Damage:
                    case Op.Drain:
                        {
                            IEnumerable<FoeUnit> foes = fx.Sel == Sel.AllEnemies || (d.Id == "babiole" && h.Has(PassiveKind.BabioleAoe)) || (d.Id == "epee" && h.Has(PassiveKind.SwordAoe)) ? k.AliveFoes
                                : fx.Sel == Sel.RandomEnemy ? k.AliveFoes.Take(1) : (tf != null ? new[] { tf } : new FoeUnit[0]);
                            foreach (FoeUnit f in foes)
                            {
                                int amt = n;
                                switch (fx.Scale)
                                {
                                    case Scale.Armor: amt += h.Armor; break;
                                    case Scale.MarkOnTarget: amt += f.Marks[(int)fx.Suit] * fx.Per / Math.Max(1, fx.Div); break;
                                    case Scale.AttacksPlayed: amt += h.AttacksPlayed * fx.Per; break;
                                    case Scale.CardsPlayed: amt += h.CardsPlayed * fx.Per; break;
                                    case Scale.Belly: amt += h.Belly * fx.Per / Math.Max(1, fx.Div); break;
                                    case Scale.ExhaustPile: amt += h.Exhausted.Count * fx.Per; break;
                                    case Scale.OthersHitTarget: amt += f.HitBy.Count(i => i != h.Id) * fx.Per; break;
                                    case Scale.GageOnTarget: amt += f.Marks[(int)Suit.Denier]; break;
                                    case Scale.Kept: amt += c.Kept * fx.Per; break;
                                    case Scale.Counted: amt += counted * fx.Per; break;
                                    case Scale.DoubleIfMarked: if (f.Marks[(int)fx.Suit] > 0) amt *= 2; break;
                                    case Scale.Forge: amt += h.Forge; break;
                                    case Scale.CreatedThisTurn: amt += h.CreatedThisTurn * fx.Per; break;
                                    case Scale.MissingHp: amt += (h.MaxHp - h.Hp) * Math.Max(1, fx.Per) / Math.Max(1, fx.Div); break;
                                    case Scale.AlliesEnded: amt += k.Heroes.Count(o => o != h && o.Alive && o.Ended) * fx.Per; break;
                                    case Scale.SuitsOnTarget: amt += f.Marks.Count(q => q > 0) * fx.Per; break;
                                    case Scale.Bubbles: amt += h.Bubbles.Count * fx.Per; break;
                                    case Scale.DiscardPile: amt += h.Discard.Count * fx.Per; break;
                                    case Scale.DoubleIfPrey: if (f.PreyOf == h.Id) amt *= 2; break;
                                }
                                if (h.Shadow) amt = k.ShadowAttack(amt);
                                int per = k.PreviewHit(h, f, c, amt);
                                int total = Math.Min(per * hits, f.Hp + f.Armor);
                                s += total;
                                if (per * hits >= f.Hp + f.Armor) s += 6 + (f.Intent != null && f.Intent.IsAttack ? k.IntentDamage(f) * f.Intent.Hits * 0.6 : 2);
                                if (h.BurnOnHit > 0) s += hits * h.BurnOnHit;
                                if (fx.Op == Op.Drain) s += Math.Min(total, k.HealRoom(h)) * 1.2;
                                if (d.Id == "epee" && h.Has(PassiveKind.SwordGash)) s += MarkValue(k, h, f, Suit.Epee, h.Power(PassiveKind.SwordGash), st);
                            }
                            // Le Bonneteau : la carte qui compte les cartes jouées avant elle attend la fin du tour.
                            if (fx.Scale == Scale.CardsPlayed || fx.Scale == Scale.AttacksPlayed) s -= OthersPlayableAfter(k, h, c) * fx.Per * 0.7;
                            if (fx.Scale == Scale.Kept && d.Retain && fx.Per >= 5 && c.Kept < 2) s -= 6;
                            else if (fx.Scale == Scale.Kept && d.Retain && c.Kept < 1 && k.Round < 3) s -= 2;
                            break;
                        }
                    case Op.Mark:
                        {
                            IEnumerable<FoeUnit> foes = fx.Sel == Sel.AllEnemies ? k.AliveFoes : fx.Sel == Sel.RandomEnemy ? k.AliveFoes.Take(1) : (tf != null ? new[] { tf } : new FoeUnit[0]);
                            foreach (FoeUnit f in foes)
                            {
                                int amt = n + (fx.Scale == Scale.MarkOnTarget ? f.Marks[(int)fx.Suit] * fx.Per / Math.Max(1, fx.Div)
                                    : fx.Scale == Scale.AttacksPlayed ? h.AttacksPlayed * fx.Per
                                    : fx.Scale == Scale.CardsPlayed ? h.CardsPlayed * fx.Per
                                    : fx.Scale == Scale.Armor ? (h.Armor + d.Effects.Where(e => e.Op == Op.Armor && e.Sel == Sel.Self).Sum(e => k.Value(c, e))) * Math.Max(1, fx.Per) / Math.Max(1, fx.Div) : 0);
                                s += MarkValue(k, h, f, fx.Suit, amt * hits, st);
                            }
                            break;
                        }
                    case Op.Armor:
                        {
                            if (h.Shadow) { s += ShadowScore(k, h, c, fx, n); break; }
                            int amt = n + (fx.Scale == Scale.Slip ? h.Slip * fx.Per : fx.Scale == Scale.Kept ? c.Kept * fx.Per : fx.Scale == Scale.Counted ? counted * fx.Per : fx.Scale == Scale.Dime ? Math.Min(k.B.DimeScaleCap, k.Dime) * fx.Per : 0);
                            if (fx.Sel == Sel.Self) s += ArmorValue(k, h, amt);
                            else if (fx.Sel == Sel.AllHeroes) s += k.AliveHeroes.Sum(t => ArmorValue(k, t, amt));
                            else s += st == BotStyle.Traitre ? (th != null && Incoming(k, th) == 0 ? 6 : 1) : ArmorValue(k, th ?? h, amt);
                            if (fx.Scale == Scale.Kept && c.Kept < 1 && Incoming(k, h) <= h.Armor) s -= 3;
                            break;
                        }
                    case Op.Heal: { if (h.Shadow) { s += ShadowScore(k, h, c, fx, n); break; } HeroUnit t = th ?? h; s += t.Alive ? Math.Min(n, k.HealRoom(t)) * 1.4 : -5; break; }
                    case Op.Draw: s += (fx.Scale == Scale.Counted ? counted : n) * 2.4 * (fx.Sel == Sel.AllHeroes ? k.AliveHeroes.Count() : 1) - ((fx.Sel == Sel.Target && th != null && (th.Ended || !th.Alive)) ? 6 : 0); break;
                    case Op.Energy:
                        if (fx.Sel == Sel.Self) s += n * 3.2 + (h.Hand.Count <= 1 ? -6 : 0);
                        else if (fx.Sel == Sel.AllHeroes) s += k.AliveHeroes.Count(t => !t.Ended && t.Hand.Count > 0) * n * 2.6;
                        else s += th != null && th.Alive && !th.Ended && th.Hand.Count > 1 ? n * 3.6 : (st == BotStyle.Traitre ? 5 : -5);
                        break;
                    case Op.Force: { HeroUnit t = fx.Sel == Sel.Self ? h : th; s += t != null && t.Alive ? n * (k.Round <= 3 ? 5.5 : 3) * (t.Class.Id == ArcanaContent.Rat ? 1.5 : 1) : -5; break; }
                    case Op.TempForce when fx.Sel == Sel.OtherHeroes:
                        s += k.AliveHeroes.Where(o => o != h && !o.Ended).Sum(o => n * (0.6 + o.Hand.Count(q => q.Def.Kind == CardKind.Attaque && k.CostOf(o, q) <= o.Energy) * 0.9)) * (st == BotStyle.Traitre ? 0.3 : 1);
                        break;
                    // Les héros à débloquer : le Poisson (bulles, Glissant, pêche) et le Chien (Croc, morsures, Proie).
                    case Op.Bubble:
                        {
                            int size = n + h.Power(PassiveKind.BubbleGrow);
                            double twice = h.Has(PassiveKind.BubbleTwice) ? 2 : 1;
                            if (fx.Candle == 1) s += size * 0.75 * twice * (st == BotStyle.Traitre ? 0.5 : 1);
                            else if (fx.Candle == 2) s += k.AliveFoes.Sum(f => Math.Min(size, f.Hp + 6)) * 0.85 * twice;
                            else s += Math.Max(1, fx.Hits) * size * 0.85 * twice;
                            break;
                        }
                    case Op.Pop:
                        {
                            int dmg = h.Bubbles.Where(b => b.Kind != 1).Sum(b => b.Amount);
                            bool kills = k.AliveFoes.Any(f => f.Hp + f.Armor <= dmg);
                            s += h.Bubbles.Count == 0 ? -4 : kills ? dmg * 0.6 + 8 : -1;
                            counted = h.Bubbles.Count;
                            break;
                        }
                    case Op.Slip:
                        foreach (HeroUnit t in fx.Sel == Sel.AllHeroes ? k.AliveHeroes.ToArray() : fx.Sel == Sel.Self ? new[] { h } : (th != null ? new[] { th } : new HeroUnit[0]))
                        {
                            if (!t.Alive || t.Slip >= k.B.SlipMax) { s -= 2; continue; }
                            int inc = Incoming(k, t);
                            int biggest = k.AliveFoes.Where(f => !f.Stunned && f.Intent != null && f.Intent.IsAttack).Select(f => k.IntentDamage(f)).DefaultIfEmpty(0).Max();
                            s += (inc > t.Armor ? Math.Min(biggest, inc - t.Armor) * 1.15 : 0) + 3.5 * n - (t.Slip > 0 ? 3 : 0);
                        }
                        if (st == BotStyle.Traitre && fx.Sel != Sel.Self) s *= 0.3;
                        break;
                    case Op.Fish:
                        {
                            List<CardInst> pool = h.Discard.Where(q => q.Def.Kind != CardKind.Malediction && !q.Def.Unplayable && (fx.Candle != 1 || q.Def.Kind == CardKind.Attaque) && !q.Def.Effects.Any(e => e.Op == Op.Fish))
                                .OrderByDescending(q => q.Def.Cost).Take(Math.Min(n, k.B.MaxHand - h.Hand.Count + 1)).ToList();
                            counted = pool.Count;
                            if (pool.Count == 0) { s -= 3; break; }
                            foreach (CardInst q in pool) s += fx.Per == 1 ? 4 + q.Def.Cost * 5.5 : 2.6 + (q.Def.Rarity == Rarity.Depart ? 0 : 1.6);
                            s += pool.Count * h.Power(PassiveKind.FishDamage);
                            break;
                        }
                    case Op.Fang: { int room = k.Catalog.Balance.FangMax > 0 ? Math.Min(n, Math.Max(0, k.Catalog.Balance.FangMax - h.Fang)) : n; s += room * (k.Round <= 3 ? 4.2 : 2.2); break; }
                    case Op.DogBite:
                        {
                            FoeUnit f = fx.Candle == 1 ? k.AliveFoes.FirstOrDefault(o => o.PreyOf == h.Id) ?? k.AliveFoes.FirstOrDefault() : fx.Candle == 2 ? k.AliveFoes.FirstOrDefault() : tf;
                            if (f == null) break;
                            int times = n + (fx.Scale == Scale.OthersHitTarget ? f.HitBy.Count(i => i != h.Id) * fx.Per : fx.Scale == Scale.SuitsOnTarget ? f.Marks.Count(q => q > 0) * fx.Per : fx.Scale == Scale.TablePlayed ? k.PlayedThisRound.Count * fx.Per : 0);
                            if (h.Has(PassiveKind.BiteTwice)) times *= 2;
                            int per = k.PreviewHit(h, f, null, k.FangOf(h));
                            double tot = h.Has(PassiveKind.BiteAll) ? k.AliveFoes.Sum(o => Math.Min(o.Hp + o.Armor, k.PreviewHit(h, o, null, k.FangOf(h)) * times)) : Math.Min(per * times, f.Hp + f.Armor);
                            s += tot + (per * times >= f.Hp + f.Armor ? 6 : 0) + times * h.Power(PassiveKind.BiteArmor) * 0.6;
                            if (times == 0) s -= 4;
                            break;
                        }
                    case Op.Prey:
                        if (tf == null || tf.PreyOf == h.Id) s -= 3;
                        else s += (k.AliveFoes.Any(o => o.PreyOf == h.Id) ? 0.5 : 4 + Math.Min(tf.Hp, 40) * 0.12) + h.Power(PassiveKind.PreyShare) * 2;
                        break;
                    case Op.TempForce: s += th != null && th.Alive && !th.Ended ? n * (1.2 + th.Hand.Count(q => q.Def.Kind == CardKind.Attaque) * 0.9) : (st == BotStyle.Traitre ? 4 : -5); break;
                    case Op.Sap:
                        foreach (FoeUnit f in fx.Sel == Sel.AllEnemies ? k.AliveFoes : (tf != null ? new[] { tf } : new FoeUnit[0]))
                            if (f.Intent != null && f.Intent.IsAttack && !f.Stunned) s += Math.Min(n, k.IntentDamage(f)) * f.Intent.Hits * (f.Intent.Op == MoveOp.AttackAll ? k.AliveHeroes.Count() : 1) * 0.9;
                        break;
                    case Op.Weak: if (tf != null && tf.Intent != null && tf.Intent.IsAttack && tf.Weak == 0) s += k.IntentDamage(tf) * tf.Intent.Hits * 0.3 + 1; break;
                    case Op.Thorns: s += n * (k.Round <= 3 ? 4 : 2); break;
                    case Op.TempThorns: s += Incoming(k, h) > 0 ? fx.Amount * 1.5 : 0; break;
                    case Op.Taunt:
                        {
                            // Se mettre devant un allié : utile si lui ne pare pas tout, et si moi je peux l'encaisser.
                            double saved = 0;
                            foreach (HeroUnit o in fx.Sel == Sel.Target ? (th != null && th != h ? new[] { th } : new HeroUnit[0]) : k.AliveHeroes.Where(o => o != h).ToArray())
                                if (o.Alive && k.Guardian(o) == o) saved += Math.Max(0, Incoming(k, o) - o.Armor);
                            int spare = h.Armor + 8 - Incoming(k, h);
                            s += saved <= 0 ? -3 : Math.Min(saved, Math.Max(0, spare) + Math.Max(0, h.Hp - 25) * 0.4) * (st == BotStyle.Traitre ? 0.2 : 1.0);
                            break;
                        }
                    case Op.AddCard: s += (n + (fx.Scale == Scale.Counted ? counted : 0)) * 3.6 * (fx.Sel == Sel.AllHeroes ? k.AliveHeroes.Count(t => !t.Ended) * 0.8 : 1); break;
                    case Op.DiscardPick: s += h.Hand.Any(q => q.Def.Kind == CardKind.Malediction) ? 1 : -1; counted += 1; break;
                    case Op.DiscardHand: counted += h.Hand.Count - 1; s -= (h.Hand.Count - 1) * (h.Energy > 0 ? 1.5 : 0.2); break;
                    case Op.ExhaustPick: s += h.Hand.Count > 1 ? (h.Hand.Any(q => q.Def.Kind == CardKind.Malediction) ? 4 : 0.5) + MueBonus(k, h, c, 1) : -3; counted += 1; break;
                    case Op.ExhaustRandom: s += h.Hand.Count > 1 ? -1 + MueBonus(k, h, c, 1) : 0; break;
                    case Op.ExhaustHand: counted += h.Hand.Count - 1; s -= (h.Hand.Count - 1) * 1.0; s += MueBonus(k, h, c, h.Hand.Count - 1); break;
                    case Op.DoubleArmor: s += ArmorValue(k, h, h.Armor) + (h.Hand.Any(q => q.Def.Effects.Any(e => e.Scale == Scale.Armor)) ? h.Armor * 0.8 : 0); break;
                    case Op.GiveArmorEqual: s += st == BotStyle.Traitre ? 2 : ArmorValue(k, th, h.Armor); break;
                    case Op.Expose: s += tf != null ? Math.Min(tf.Hp, 10 * k.AliveHeroes.Count(o => o != h && !o.Ended)) * 0.9 : 0; break;
                    case Op.Relay: s += k.AliveHeroes.Any(o => o != h && !o.Ended) ? 7 : 0; break;
                    case Op.Decoction: s += th != null && th.Alive && !th.Ended ? th.Hand.Count(q => q.Def.Kind == CardKind.Attaque) * 3.2 : -5; break;
                    case Op.DoubleMark: s += tf != null ? MarkValue(k, h, tf, fx.Suit, tf.Marks[(int)fx.Suit], st) : 0; break;
                    case Op.TriggerBurn: s += k.AliveFoes.Sum(f => Math.Min(f.Hp, f.Marks[(int)Suit.Baton])); break;
                    case Op.RetainHand: s += 1; break;
                    case Op.DrawNext: s += n * 2.2 * k.AliveHeroes.Count(); break;
                    // La Longue Nuit : ce que valent les cartes Veille gardées en main.
                    case Op.FreeKept:
                        s += h.Hand.Where(q => q != c && q.Retains && q.Def.Kind != CardKind.Malediction && !q.Def.Unplayable).Sum(q => k.CostOf(h, q)) * 3.2 - 5;
                        break;
                    case Op.AgeKept:
                        s += h.Hand.Where(q => q != c && q.Retains && q.Def.Kind != CardKind.Malediction)
                            .Sum(q => q.Def.Effects.Where(e => e.Scale == Scale.Kept).Sum(e => e.Per) * 0.9 + (q.Def.CostRule == CostRule.PerKept ? 3 : 0)) * Math.Max(1, n) - 2;
                        break;
                    case Op.EnergyNext: s += fx.Amount * 3; break;
                    case Op.Revive: s += th != null && !th.Alive ? 40 : (th != null ? Math.Min(th.MaxHp * fx.Amount / 200, k.HealRoom(th)) * 1.2 : 0); break;
                    // La refonte : Forge, Double, Cierges, Sang, cartes d'équipe.
                    // à la Forge maximale, forger ne rapporte plus rien : seul ce qui reste à forger compte
                    case Op.Forge: { int room = k.Catalog.Balance.ForgeMax > 0 ? Math.Min(n, Math.Max(0, k.Catalog.Balance.ForgeMax - h.Forge)) : n; s += room * (k.Round <= 3 ? 2.4 : 1.4) + (h.Forge == 0 ? 4 : 0); break; }
                    // Les familiers du Serpent.
                    case Op.Summon: s += SummonValue(k, h, fx.CardId); break;
                    case Op.Gobble:
                        // Gober : un ange assez bas tombe d'un coup (les dégâts de la carte passent avant) et rend une Bouchée.
                        bool bit = false;
                        foreach (FoeUnit gf in fx.Sel == Sel.AllEnemies ? k.AliveFoes : tf != null ? new[] { tf } : new FoeUnit[0])
                        {
                            int pre = 0;
                            foreach (Fx e in d.Effects) { if (e == fx) break; if (e.Op == Op.Damage) pre += (k.Value(c, e) + h.Force + h.TempForce) * Math.Max(1, e.Hits); }
                            int lim = k.GobbleLimit(h, gf), after = gf.Hp - Math.Max(0, pre - gf.Armor);
                            if (gf.Def.Unstoppable) { if (k.B.GobbleBite && h.BitRound != k.Round && !bit) { s += 8; bit = true; } }
                            else if (after > 0 && after <= lim) s += 9 + after * 0.6;
                        }
                        break;
                    case Op.Swallow:
                        s += 2 + h.Power(PassiveKind.SwallowAoe) * k.AliveFoes.Count() * 0.9 + h.Power(PassiveKind.SwallowDraw) * 2.4;
                        break;
                    case Op.Knife:
                        // Le couteau rapporte à chaque carte jouée ensuite : mieux vaut le planter tôt, dans un ange qui dure.
                        if (tf != null) s += tf.KnifeBy == h.Id ? -6 : fx.Amount * (2 + Math.Min(4, h.Hand.Count)) * (tf.Hp >= 30 ? 1.0 : 0.5) + (k.Round <= 2 ? 3 : 0);
                        break;
                    case Op.Bite:
                        if (h.Familiar == null) s += fx.CardId != null ? SummonValue(k, h, fx.CardId) : -6;
                        else s += (fx.X ? x : Math.Max(1, n)) * (h.Familiar.Bite + h.Familiar.Def.Burn * 1.5) * (h.Familiar.Def.All ? k.AliveFoes.Count() : 1);
                        break;
                    case Op.Feed:
                        if (h.Familiar == null) s += fx.CardId != null ? SummonValue(k, h, fx.CardId) : d.Id == "bouchee" ? 0 : -6;
                        else s += n * 0.55 + fx.Per * (k.Round <= 3 ? 4.5 : 2.5) * (h.Familiar.Def.All ? 2 : 1);
                        break;
                    case Op.Devour: s += h.Familiar == null ? -8 : Math.Min(h.Familiar.Hp, k.HealRoom(h)) * 1.1 - 7 - h.Familiar.Bite; break;
                    case Op.Recall: s += h.Hand.Any(q => q.Def.Id == "epee") ? -6 : h.Forge > 0 ? 5 + h.Forge * 0.4 : 1; break;
                    case Op.EchoNext:
                        {
                            int left = h.Energy - k.CostOf(h, c);
                            CardInst nxt = h.Hand.Where(q => q != c && !q.Def.Unplayable && q.Def.Kind != CardKind.Pouvoir && k.CostOf(h, q) <= left).OrderByDescending(q => q.Def.Cost).FirstOrDefault();
                            s += nxt == null || h.EchoNext > 0 ? -8 : 5 + nxt.Def.Cost * 5;
                            break;
                        }
                    case Op.Form:
                        {
                            bool toShadow = fx.Amount == 2 ? !h.Shadow : fx.Amount == 1;
                            if (toShadow == h.Shadow) break;
                            int lack = Math.Max(0, Incoming(k, h) - h.Armor);
                            int soft = h.Hand.Count(q => q != c && q.Def.Effects.Any(e => e.Op == Op.Armor || e.Op == Op.Heal) && k.CostOf(h, q) <= h.Energy);
                            if (toShadow) s += st == BotStyle.Traitre ? 3 : (h.Hp - lack > h.MaxHp * 0.45 ? 3 + soft * 5 : -6);
                            else s += h.ShadowPlays * k.B.DawnArmorPerCard * 1.6 + (h.Hp - lack < h.MaxHp * 0.4 ? 6 : 0) - (soft > 0 && h.ShadowPlays < 2 && h.Hp > h.MaxHp * 0.6 ? 4 : 0);
                            if (h.Has(PassiveKind.FormEnergy) && !h.FormSwitched) s += 5;
                            break;
                        }
                    case Op.CopyPick: { CardInst p = k.AutoPickBest(h); s += p == null || p == c ? -8 : 3 + p.Def.Cost * 5.5; break; }
                    case Op.CopyHand: s += h.Hand.Count(q => q != c && ArcanaCombat.CanCopy(q)) * 6 - 4; break;
                    case Op.CopyAllyLast: { CardInst p = k.LastAllyCard(h); s += p == null ? 2.4 : 4 + p.Def.Cost * 5.5; break; }
                    case Op.GiveCard:
                        {
                            CardInst p = k.AutoPickGive(h);
                            bool useful = p != null && th != null && th.Alive && !th.Ended && k.CostOf(h, p) > h.Energy - 0;
                            s += st == BotStyle.Traitre ? (p != null && p.Def.Kind == CardKind.Malediction ? 9 : 1) : useful ? 2.5 : -4;
                            break;
                        }
                    case Op.Light: s += (h.Candles.Count < k.CandleSlots(h) ? 1 : 0.5) * (fx.Candle == 1 ? 7 : fx.Candle == 0 ? 8 : 7) * (k.Round <= 3 ? 1.3 : 0.9); break;
                    case Op.Blow:
                        if (h.Candles.Count == 0) s -= 2;
                        else if (h.Has(PassiveKind.EternalCandles)) s += 10;
                        else { Candle q = h.Candles[0]; s += q.Kind == 2 ? (q.Charge >= 14 ? q.Charge * k.AliveFoes.Count() * 0.7 - 6 : -6) : tf != null && tf.Hp <= (k.B.RedCandle + h.Flame) * k.B.BlowFactor + 3 && q.Kind == 0 ? 8 : -5; }
                        break;
                    case Op.CandlesAct: s += h.Candles.Count * fx.Amount * 5.0 - 3; break;
                    case Op.Flame: s += n * (1.5 + h.Candles.Count * 1.6) * (k.Round <= 3 ? 1.3 : 0.8); break;
                    case Op.ExhaustCurses: counted = h.Hand.Count(q => q.Def.Kind == CardKind.Malediction); s += counted > 0 ? counted * 3 : -4; break;
                    case Op.TakeCurses: counted = th != null ? th.Hand.Count(q => q.Def.Kind == CardKind.Malediction) : 0; s += st == BotStyle.Traitre ? 0 : counted * 4 - (counted == 0 && Incoming(k, h) <= h.Armor ? 3 : 0); break;
                    case Op.VoiceShield: s += st == BotStyle.Traitre ? -6 : k.Round <= 2 ? 1 : 3; break;
                    case Op.LoseHp: if (fx.Sel == Sel.Self) s -= fx.Amount * (h.Hp <= fx.Amount + 6 ? 30 : h.Hp * 3 <= h.MaxHp ? 2.2 : 0.9) - h.Power(PassiveKind.BleedForce) * 5; else s += AtoutBot.Score(k, h, c, fx, tf, th, n, st); break;
                    // Les souvenirs interdits.
                    case Op.HoldHand: s += th != null && th.Alive && Incoming(k, th) - th.Armor >= th.Hp ? (st == BotStyle.Traitre ? -5 : 34) : 0; break;
                    case Op.Bell: s -= (st == BotStyle.Traitre ? -1 : 1) * k.AliveHeroes.Sum(o => Math.Max(0, k.AliveFoes.Where(f => !f.Stunned && f.Intent != null && f.Intent.Op == MoveOp.Attack).Sum(f => k.HitValue(f, f.Intent.Amount) * f.Intent.Hits) - o.Armor)) * 0.5; break;
                    case Op.HalveHp: if (tf != null) s += tf.Hp * (tf.Def.Unstoppable ? fx.Amount / 2 : fx.Amount) / 100 * (tf.Hp > 60 ? 1.0 : 0.3); break;
                    case Op.CutCard: s -= 5; break;
                    case Op.Pierce: s += k.AliveFoes.Sum(f => Math.Min(f.Hp, n)) * 1.0 + k.AliveFoes.Count(f => f.Hp <= n) * 6; break;
                    case Op.Lift:
                        if (tf != null && !tf.Stunned && tf.Intent != null && tf.Intent.IsAttack)
                            s += k.IntentDamage(tf) * tf.Intent.Hits * (tf.Def.Unstoppable ? 0.4 : 1.2) * (st == BotStyle.Traitre ? 0.2 : 1);
                        else s -= 4;
                        break;
                    case Op.Probe: s += 1; break;
                    case Op.Signal:
                        if (!k.Catalog.Balance.Assault) s += tf != null ? 12 * (st == BotStyle.Traitre ? 0.2 : 1) : -6;
                        else if (tf != null && k.StandingSuits.Count() >= 2 && k.AssaultMissing(tf).Count >= 2)
                            s += (tf.MaxHp * (tf.Def.Unstoppable ? 10 : 20) / 100 + 14) * (st == BotStyle.Traitre ? 0.2 : 1);
                        else s -= 6;
                        break;
                    // Les cartes louches : mauvaises pour l'équipe, tentantes pour le possédé.
                    case Op.ConsumeMarks: s += (tf != null ? tf.Marks.Sum() : 0) * (st == BotStyle.Traitre ? 1.5 : -2.5) + (st == BotStyle.Traitre ? 6 : 0); break;
                    case Op.ClearMarksAll: s += k.AliveFoes.Sum(f => f.Marks.Sum()) * (st == BotStyle.Traitre ? 1.5 : -2.5) + (st == BotStyle.Traitre ? 6 : 0); break;
                    case Op.CashGage: s += tf != null ? (st == BotStyle.Traitre ? tf.Marks[(int)Suit.Denier] + 4 : ArmorValue(k, h, tf.Marks[(int)Suit.Denier]) - tf.Marks[(int)Suit.Denier] * 0.8) : 0; break;
                    case Op.BurnExplode: s += tf != null ? Math.Min(tf.Hp, tf.Marks[(int)Suit.Baton] * 2) - (st == BotStyle.Traitre ? -6 : tf.Marks[(int)Suit.Baton] * 1.7) : 0; break;
                    case Op.FoeForce: s += st == BotStyle.Traitre ? 8 : -k.AliveFoes.Count() * 6; break;
                    case Op.LoseArmor: s += st == BotStyle.Traitre ? 5 : -k.AliveHeroes.Where(o => o != h).Sum(o => Math.Min(o.Armor, fx.Amount)) * 1.2; break;
                    case Op.DrawLessNext: s += st == BotStyle.Traitre ? 6 : -fx.Amount * 2.4 * k.AliveHeroes.Count(o => o != h); break;
                    case Op.HealWoundedAny:
                        {
                            Fighter w = k.MostHealable(true);
                            if (w is HeroUnit wh) s += Math.Min(n, k.HealRoom(wh)) * 1.4;
                            else if (w is FoeUnit) s += st == BotStyle.Traitre ? 10 : -Math.Min(n, w.MaxHp - w.Hp);
                            break;
                        }
                    default: s += AtoutBot.Score(k, h, c, fx, tf, th, n, st); break;
                }
            }
            if (d.Kind == CardKind.Pouvoir && d.Passive != PassiveKind.None) s += (k.Round <= 2 ? 11 : k.Round <= 5 ? 7 : 3) + d.Cost * 1.5;
            // La Cuirasse : de l'Armure à chaque tour, autant que la Forge ; une seconde ne sert à rien
            if (d.Passive == PassiveKind.ForgeArmor) s += h.Has(PassiveKind.ForgeArmor) ? -30 : 10 + h.Forge * 0.6;
            if (tf != null && tf.Marks[(int)Suit.Coupe] > 0 && !h.AveuUsed.Contains(tf.Id)) s += ArmorValue(k, h, tf.Marks[(int)Suit.Coupe]);
            if (st == BotStyle.Solo && d.Accord) s -= 4;
            return s;
        }

        /// Combien d'autres cartes de la main restent jouables après celle-ci (Final, Ardoise : mieux vaut les jouer en dernier).
        private static int OthersPlayableAfter(ArcanaCombat k, HeroUnit h, CardInst c)
        {
            int left = h.Energy - k.CostOf(h, c);
            return h.Hand.Count(q => q != c && !q.Def.Unplayable && q.Def.Kind != CardKind.Malediction && q.Def.Kind != CardKind.Pouvoir && k.CostOf(h, q) <= left);
        }

        /// Ce que vaut une invocation : un bouclier qui dure et des morsures à chaque tour ; moins si un familier est déjà là.
        private static double SummonValue(ArcanaCombat k, HeroUnit h, string id)
        {
            if (!k.Catalog.Familiars.TryGetValue(id ?? "couleuvre", out Familiar d)) return 0;
            double bites = (d.Bite + d.Burn * 1.5 + d.Weak * 4) * (d.All ? k.AliveFoes.Count() : 1) * (k.Round <= 3 ? 2.5 : 1.5);
            if (h.Familiar == null) return d.Hp * 0.8 + bites;
            return Math.Max(1.5, (d.Hp - h.Familiar.Hp) * 0.8 + bites - (h.Familiar.Bite + h.Familiar.Def.Burn * 1.5) * (h.Familiar.Def.All ? k.AliveFoes.Count() : 1) * 2 + 3);
        }

        /// Réglage des robots (les trois yeux) : chance par tour d'ouvrir l'Œil qui frappe (le double si un héros peut en mourir),
        /// l'Œil qui réveille (sur un ange qui a perdu au moins la moitié de sa vie), et de se viser soi-même pour brouiller les pistes.
        public static int EyeFrappeOdds = 30, EyeReveilOdds = 35, EyeSelfOdds = 12;

        /// Les trois yeux : le possédé robot ouvre ses yeux de combat (au plus un par tour). L'Œil qui frappe sur le plus fragile quand un
        /// gros coup arrive, parfois sur lui-même pour qu'on le croie victime ; l'Œil qui réveille sur l'ange le plus entamé.
        public static void EyeBot(ArcanaCombat k, HeroUnit h, Rng rng)
        {
            if (!k.EyesMode || h == null || !h.Possessed || !h.Alive || h.Voices <= 0 || k.Over || k.Announcing) return;
            List<HeroUnit> others = k.AliveHeroes.Where(o => o != h).ToList();
            if (k.EyesLeft.Contains(ShadowOp.OeilFrappe) && others.Count > 0)
            {
                // celui sur qui les coups de ce tour, doublés, feraient le plus mal
                HeroUnit weak = others.Where(o => o.Jailed == 0 && k.IncomingFor(o) > 0)
                    .OrderBy(o => o.Hp + o.Armor - k.IncomingFor(o) * (100 + k.B.EvilEyePercent) / 100).ThenBy(o => o.Id).FirstOrDefault();
                if (weak != null)
                {
                    int hit = k.IncomingFor(weak) * (100 + k.B.EvilEyePercent) / 100;
                    if (rng.Next(100) < (weak.Hp + weak.Armor <= hit ? EyeFrappeOdds * 2 : EyeFrappeOdds))
                    {
                        HeroUnit t = h.Hp > hit * 2 && rng.Next(100) < EyeSelfOdds ? h : weak;
                        if (k.UseVoice(h.Id, ShadowOp.OeilFrappe, t.Id)) return;
                    }
                }
            }
            if (k.EyesLeft.Contains(ShadowOp.OeilReveil))
            {
                FoeUnit f = k.AliveFoes.Where(o => (o.MaxHp - o.Hp) * 2 >= o.MaxHp).OrderByDescending(o => o.MaxHp - o.Hp).ThenBy(o => o.Id).FirstOrDefault();
                if (f != null && rng.Next(100) < EyeReveilOdds) k.UseVoice(h.Id, ShadowOp.OeilReveil, f.Id);
            }
        }

        /// Le possédé parle : au plus une Voix par tour, là où ça gêne le plus sans le désigner.
        private static void Voices(ArcanaCombat k, HeroUnit h, Rng rng)
        {
            if (k.EyesMode) { EyeBot(k, h, rng); return; }
            if (h.Voices <= 0 || rng.Next(100) >= 55) return;
            FoeUnit near = k.AliveFoes.OrderByDescending(f => k.StandingSuits.Count(s => f.Tagged[(int)s])).FirstOrDefault();
            if (!k.Catalog.Balance.Assault) near = k.AliveFoes.OrderByDescending(f => f.Marks.Sum()).FirstOrDefault(f => f.Marks.Sum() >= 4);
            if (near != null && (!k.Catalog.Balance.Assault || k.StandingSuits.Count(s => near.Tagged[(int)s]) >= Math.Max(1, k.StandingSuits.Count() - 2)))
            {
                if (k.UseVoice(h.Id, ShadowOp.Dissonance, near.Id)) return;
            }
            List<HeroUnit> allies = k.AliveHeroes.Where(o => o != h).ToList();
            int roll = rng.Next(4);
            if (roll == 0 && allies.Count > 0) k.UseVoice(h.Id, ShadowOp.Grippe, allies[rng.Next(allies.Count)].Id);
            else if (roll == 1 && allies.Count > 0) k.UseVoice(h.Id, ShadowOp.Malefice, allies[rng.Next(allies.Count)].Id);
            else
            {
                FoeUnit strong = k.AliveFoes.OrderByDescending(f => f.Hp).FirstOrDefault();
                if (strong != null) k.UseVoice(h.Id, roll == 2 ? ShadowOp.FauxPas : ShadowOp.Murmure, strong.Id);
            }
        }

        /// Choix d'un souvenir parmi les cartes proposées. Renvoie null pour passer.
        /// Quelle relique du coffre ce robot demande. Un loyal évite les louches ; le possédé les aime bien.
        public static string PickRelic(ArcanaRun run, int player, IEnumerable<Relic> offers, BotStyle st, Rng rng)
        {
            Relic best = null; double bestScore = -1;
            foreach (Relic r in offers)
            {
                if (!run.CanUse(player, r)) continue;
                double s = r.Note + rng.Next(300) / 100.0 + (r.ClassId != "" ? 1.5 : 0);
                if (r.Louche) s = st == BotStyle.Traitre ? s + 3 : 0.5;
                if (s > bestScore) { bestScore = s; best = r; }
            }
            return best?.Id;
        }

        /// Le bagage que prend un robot : un style le plus souvent, pour que les parties ne se ressemblent pas.
        public static StartBonus PickBag(List<StartBonus> offers, BotStyle st, Rng rng)
        {
            if (offers.Count == 0) return null;
            if (st == BotStyle.Traitre) return offers[rng.Next(offers.Count)];
            double Score(StartBonus o) => (o.Kind == BagKind.Style ? 5 : o.Kind == BagKind.Rare ? 4.5 : o.Kind == BagKind.Relique ? 4 : o.Kind == BagKind.Rode ? 3.5 : 3) + rng.Next(100) / 40.0;
            return offers.Select(o => new { o, s = Score(o) }).OrderByDescending(x => x.s).First().o;
        }

        /// Le paquet que prend un robot : celui dont les cartes lui plaisent le plus (son style d'abord). Le possédé aime le paquet où traîne une carte louche.
        public static CardPack PickPack(List<CardPack> packs, HeroLoadout l, BotStyle st, Rng rng)
        {
            CardPack best = null; double bs = double.MinValue;
            foreach (CardPack p in packs)
            {
                double s = rng.Next(100) / 40.0;
                foreach (ArcanaCard d in p.Cards)
                {
                    double v = 3.5 + ArcanaCombat.RarityRank(d.Rarity) * 1.6;
                    if (d.Louche) v = st == BotStyle.Traitre ? 30 : -30;
                    if (d.Accord) v += st == BotStyle.Solo ? -3 : 1;
                    v += Math.Min(3, l.Deck.Count(c => (c.Def.InStyle(d.Archetype) || c.Def.InStyle(d.Archetype2)) && c.Def.Rarity != Rarity.Depart)) * 1.2;
                    if (d.Kind == CardKind.Pouvoir && l.Deck.Any(c => c.Def.Id == d.Id)) v -= 5;
                    s += v;
                }
                if (p.Mine) s += 3;
                if (s > bs) { bs = s; best = p; }
            }
            return best;
        }

        /// « Le Tri » : les n cartes les moins utiles de ce deck (celles qu'un robot sort quand un paquet l'exige, et celles que le jeu sort
        /// pour un joueur qui n'a pas choisi). On garde son style, les cartes rares et les cartes améliorées ; les cartes de base partent d'abord.
        public static List<CardInst> PickSort(ArcanaCatalog cat, HeroLoadout l, List<CardInst> pool, int n, BotStyle st)
        {
            string mine = ArcanaBag.Progress(cat, l).Style ?? l.Style;
            double Worth(CardInst c)
            {
                double v = CardWorth(c.Def, c.Up, c.Perm, mine, st);
                if (c.Def.Kind == CardKind.Pouvoir && pool.Count(o => o.Def.Id == c.Def.Id) > 1) v -= 4;
                return v;
            }
            return pool.Where(ArcanaRun.CanSort).Select((c, i) => new { c, i }).OrderBy(x => Worth(x.c)).ThenBy(x => x.i).Take(Math.Max(0, n)).Select(x => x.c).ToList();
        }

        /// Ce que vaut une carte dans un deck, pour un robot : 0 pour une carte de base (1 améliorée), plus pour une carte rare,
        /// améliorée ou de son style ; une Malédiction pèse en négatif. Sert au Tri, au choix de passer un paquet et à l'oubli à l'hôtel.
        public static double CardWorth(ArcanaCard d, bool up, int perm, string mine, BotStyle st)
        {
            if (d.Kind == CardKind.Malediction) return -6;
            if (d.Rarity == Rarity.Depart) return up ? 1 : 0;
            if (d.Louche) return st == BotStyle.Traitre ? 40 : -5;
            double v = 4 + ArcanaCombat.RarityRank(d.Rarity) * 1.8 + (up ? 2.5 : 0) + perm * 0.5;
            if (mine != null && d.InStyle(mine)) v += 3.5;
            if (d.Accord && st == BotStyle.Solo) v -= 2;
            return v;
        }

        /// À partir de cette taille de deck, un robot passe les paquets qui ne valent pas son deck (voir BetterSkipped).
        public static int SkipFrom = 16;
        /// Faux : les robots prennent toujours un paquet (pour mesurer ce que change le choix de passer).
        public static bool SkipPacks = true;
        /// Pour les essais du simulateur (PASSEMAX) : au-delà de cette taille de deck, le robot passe tous les paquets. 0 : jamais.
        public static int SkipAbove = 0;

        /// <summary>
        /// Deck sans limite (décision de Loïc du 11 décembre) : un paquet ajoute ses cartes et rien ne sort. Un joueur réfléchi passe donc
        /// les paquets qui délaieraient son deck, comme on passe une carte dans Slay the Spire : vrai si ce paquet vaut moins, carte pour carte,
        /// que la moyenne de son deck. Tant que le deck a moins de SkipFrom cartes, on prend toujours ; le possédé prend toujours un paquet louche.
        /// </summary>
        public static bool BetterSkipped(ArcanaCatalog cat, CardPack p, HeroLoadout l, BotStyle st)
        {
            if (p == null || l == null || l.Deck.Count < SkipFrom || p.Cards.Count == 0) return false;
            if (st == BotStyle.Traitre && p.Cards.Any(c => c.Louche)) return false;
            if (SkipAbove > 0 && l.Deck.Count >= SkipAbove) return true;
            string mine = ArcanaBag.Progress(cat, l).Style ?? l.Style;
            double deck = l.Deck.Average(c => CardWorth(c.Def, c.Up, c.Perm, mine, st));
            double pack = p.Cards.Average(d => CardWorth(d, false, 0, mine, st));
            return pack < deck;
        }

        public static ArcanaCard PickReward(List<ArcanaCard> offers, HeroLoadout l, BotStyle st, Rng rng)
        {
            ArcanaCard best = null; double bs = 0;
            foreach (ArcanaCard d in offers)
            {
                double s = 3.5 + ArcanaCombat.RarityRank(d.Rarity) * 1.6;
                if (d.Louche) s = st == BotStyle.Traitre ? 12 : -10;
                if (d.Accord) s += st == BotStyle.Solo ? -3 : 1;
                int same = l.Deck.Count(c => (c.Def.InStyle(d.Archetype) || c.Def.InStyle(d.Archetype2)) && c.Def.Rarity != Rarity.Depart);
                s += Math.Min(3, same) * 1.2;
                if (d.Kind == CardKind.Pouvoir && l.Deck.Any(c => c.Def.Id == d.Id)) s -= 5;
                s += rng.Next(100) / 40.0;
                // Un deck trop gros dilue ses combos : passé 20 cartes on ne prend plus que du rare, passé 26 que du légendaire.
                if (st != BotStyle.Traitre && l.Deck.Count >= 26 && ArcanaCombat.RarityRank(d.Rarity) < 4) continue;
                if (st != BotStyle.Traitre && l.Deck.Count >= 20 && ArcanaCombat.RarityRank(d.Rarity) < 2) continue;
                if (st != BotStyle.Traitre && l.Deck.Count >= 23 && ArcanaCombat.RarityRank(d.Rarity) < 3) continue;
                if (s > bs) { bs = s; best = d; }
            }
            return best;
        }
    }
}
