using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;

namespace Deck.Sim
{
    /// Diagnostic du combat de cartes (demande de Loïc du 10 décembre : « on ne réfléchit pas, on balance les cartes dans n'importe quel ordre et ça marche,
    /// les explications des cartes semblent trop compliquées »). `dotnet run -c Release --project Prototype/Sim -- diagnostic 300`.
    /// Trois mesures : (1) les textes des cartes ; (2) la même partie jouée par trois robots : réfléchi, ordre au hasard, tout au hasard ;
    /// (3) ce qui se passe à chaque tour (main, énergie, menace des anges, Armure, PV perdus, durée des combats).
    public static class Diagnostic
    {
        private static readonly string[] Classes = { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent };

        public sealed class Turns
        {
            public long MoreThanEnergy, ZeroCostPlays, HeroTurns, HandStart, Playable, Played, EnergyStart, EnergyLeft, LeftPlayable, AllPlayed, Threat, ThreatZero, ThreatSmall, ThreatBig, Covered, ArmorEnd, HpLost, Blocked, Incoming;
            public long Combats, Won, Rounds; public readonly List<int> RoundsNormal = new List<int>(), RoundsElite = new List<int>(), RoundsBoss = new List<int>(), RoundsFinal = new List<int>();
            public readonly List<int> ThreatList = new List<int>();
            public long HeroCombats, HeroHpLostCombat;
            /// Par classe : tours, cartes en main au début, cartes jouées, énergie du départ, énergie dépensée, cartes jouées à 0 (jeton, copie, coût 0 écrit, coût baissé à 0),
            /// cartes piochées pendant le tour, tours où toute la main jouable tenait dans l'énergie (aucun choix à faire).
            public readonly Dictionary<string, long[]> PerClass = new Dictionary<string, long[]>();
            public long WholeHandFits;
        }
        private const int CTurns = 0, CHand = 1, CPlayed = 2, CEnergy = 3, CSpent = 4, CZeroToken = 5, CZeroCopy = 6, CZeroPrinted = 7, CZeroReduced = 8, CDrawn = 9, CFits = 10, CSize = 11;
        private static long[] Row(Turns t, string cls) { if (!t.PerClass.TryGetValue(cls, out long[] r)) t.PerClass[cls] = r = new long[CSize]; return r; }

        public sealed class Result
        {
            public int Games, Table, Final, FinalWon, Dead; public Turns T = new Turns();
        }

        public static void Go(string[] args)
        {
            int games = args.Length > 0 ? int.Parse(args[0]) : 200;
            string only = args.Length > 1 ? args[1] : "tout";
            ArcanaCatalog cat = ArcanaContent.Build();
            if (only == "liste") { List(cat); return; }
            if (only == "tout" || only == "textes") Texts(cat);
            if (only == "textes") return;
            var minds = only == "reflechi" ? new[] { ArcanaBot.BotMind.Reflechi } : new[] { ArcanaBot.BotMind.Reflechi, ArcanaBot.BotMind.OrdreHasard, ArcanaBot.BotMind.Hasard };
            var res = new Dictionary<ArcanaBot.BotMind, Result>();
            foreach (var m in minds)
            {
                ArcanaBot.Mind = m;
                res[m] = Play(games);
            }
            ArcanaBot.Mind = ArcanaBot.BotMind.Reflechi;
            Console.WriteLine();
            Console.WriteLine("== Même partie, trois façons de jouer (" + games + " parties chacune, 3 étages, 4 héros) ==");
            Console.WriteLine("robot                         | table gagne | final atteint | table morte en chemin | PV perdus par héros et par combat");
            foreach (var kv in res)
            {
                Result r = kv.Value;
                string name = kv.Key == ArcanaBot.BotMind.Reflechi ? "réfléchi (le robot du jeu)" : kv.Key == ArcanaBot.BotMind.OrdreHasard ? "mêmes cartes, ordre au hasard" : "tout au hasard";
                Console.WriteLine(name.PadRight(30) + "| " + P(r.Table, r.Games).PadLeft(11) + " | " + P(r.Final, r.Games).PadLeft(13) + " | " + P(r.Dead, r.Games).PadLeft(21) + " | "
                    + (r.T.HeroCombats == 0 ? "-" : (r.T.HeroHpLostCombat / (double)r.T.HeroCombats).ToString("0.0")));
            }
            foreach (var kv in res) { Console.WriteLine(); Console.WriteLine("== Tours de jeu, robot " + kv.Key + " =="); Detail(kv.Value.T); }
        }

        private static string P(long a, long b) => b == 0 ? "-" : (100.0 * a / b).ToString("0") + " %";
        private static string Avg(long a, long b) => b == 0 ? "-" : (a / (double)b).ToString("0.0");
        private static int Q(List<int> l, double q) { if (l.Count == 0) return 0; var s = l.OrderBy(x => x).ToList(); return s[Math.Min(s.Count - 1, (int)(q * s.Count))]; }

        private static void Detail(Turns t)
        {
            Console.WriteLine("  tours de héros mesurés               : " + t.HeroTurns);
            Console.WriteLine("  cartes en main au début du tour      : " + Avg(t.HandStart, t.HeroTurns) + " (dont jouables avec l'énergie du tour : " + Avg(t.Playable, t.HeroTurns) + ")");
            Console.WriteLine("  cartes jouées par tour               : " + Avg(t.Played, t.HeroTurns) + "   énergie au départ " + Avg(t.EnergyStart, t.HeroTurns) + ", laissée à la fin " + Avg(t.EnergyLeft, t.HeroTurns));
            Console.WriteLine("  tours où il joue plus de cartes que son énergie du départ : " + P(t.MoreThanEnergy, t.HeroTurns));
            Console.WriteLine("  tours finis sans plus rien de jouable : " + P(t.AllPlayed, t.HeroTurns) + "   (cartes encore jouables à la fin : " + Avg(t.LeftPlayable, t.HeroTurns) + ")");
            Console.WriteLine("  menace des anges sur un héros (tour) : moyenne " + Avg(t.Threat, t.HeroTurns) + ", médiane " + Q(t.ThreatList, 0.5) + ", 90 % " + Q(t.ThreatList, 0.9)
                + " ; tours sans menace " + P(t.ThreatZero, t.HeroTurns) + ", menace de 1 à 6 (une Parade de départ suffit) " + P(t.ThreatSmall, t.HeroTurns) + ", plus de 12 " + P(t.ThreatBig, t.HeroTurns));
            Console.WriteLine("  Armure à la fin du tour              : " + Avg(t.ArmorEnd, t.HeroTurns) + " ; menace entièrement parée " + P(t.Covered, t.HeroTurns - t.ThreatZero) + " des tours menacés");
            Console.WriteLine("  coups des anges : " + t.Incoming + " points visés sur les héros, " + P(t.Blocked, t.Incoming) + " parés, " + Avg(t.HpLost, t.HeroTurns) + " PV perdus par héros et par tour");
            Console.WriteLine("  tours où toute la main jouable tient dans l'énergie (rien à choisir) : " + P(t.WholeHandFits, t.HeroTurns));
            Console.WriteLine("  par héros : main / jouées / énergie au départ / dépensée / cartes à 0 jouées (jeton, copie, coût 0 écrit, coût baissé) / piochées pendant le tour / main entière jouable");
            foreach (var kv in t.PerClass.OrderBy(x => x.Key))
            {
                long[] r = kv.Value; long n = Math.Max(1, r[CTurns]);
                Console.WriteLine("    " + kv.Key.PadRight(8) + " : " + (r[CHand] / (double)n).ToString("0.0") + " / " + (r[CPlayed] / (double)n).ToString("0.0") + " / " + (r[CEnergy] / (double)n).ToString("0.0")
                    + " / " + (r[CSpent] / (double)n).ToString("0.0") + " / " + (r[CZeroToken] / (double)n).ToString("0.00") + ", " + (r[CZeroCopy] / (double)n).ToString("0.00") + ", " + (r[CZeroPrinted] / (double)n).ToString("0.00")
                    + ", " + (r[CZeroReduced] / (double)n).ToString("0.00") + " / " + (r[CDrawn] / (double)n).ToString("0.0") + " / " + P(r[CFits], n));
            }
            Console.WriteLine("  combats : " + t.Combats + ", gagnés " + P(t.Won, t.Combats) + " ; tours par combat : ordinaires médiane " + Q(t.RoundsNormal, 0.5) + " (90 % : " + Q(t.RoundsNormal, 0.9) + "), élites "
                + Q(t.RoundsElite, 0.5) + ", gardiens " + Q(t.RoundsBoss, 0.5) + ", final " + Q(t.RoundsFinal, 0.5));
        }

        private static readonly Regex Pare = new Regex(@"\((\d+) parés\)");

        /// Ce qu'on a vu d'un héros au début de son tour, en attendant la fin de ce tour.
        private sealed class Start { public int Round, Hand, Playable, Energy, Threat; public bool Fits; }

        private static Result Play(int games)
        {
            var r = new Result { Games = games };
            var open = new Dictionary<int, Start>();
            ArcanaCombat.TurnEndedHook = (k, h) =>
            {
                if (!open.TryGetValue(h.Id, out Start s) || s.Round != k.Round) return;
                open.Remove(h.Id);
                Turns t = r.T;
                t.HeroTurns++;
                t.HandStart += s.Hand; t.Playable += s.Playable; t.EnergyStart += s.Energy;
                t.Threat += s.Threat; t.ThreatList.Add(s.Threat);
                if (s.Threat == 0) t.ThreatZero++; else if (s.Threat <= 6) t.ThreatSmall++; else if (s.Threat > 12) t.ThreatBig++;
                t.Played += h.CardsPlayed;
                if (h.CardsPlayed > s.Energy) t.MoreThanEnergy++;
                t.EnergyLeft += h.Energy;
                int left = h.Hand.Count(c => Playable(k, h, c));
                t.LeftPlayable += left; if (left == 0) t.AllPlayed++;
                t.ArmorEnd += Math.Max(0, Math.Min(h.Armor, 100));
                long[] row = Row(t, h.Class.Id);
                row[CTurns]++; row[CHand] += s.Hand; row[CPlayed] += h.CardsPlayed; row[CEnergy] += s.Energy;
                if (s.Fits) { row[CFits]++; t.WholeHandFits++; }
                if (s.Threat > 0 && h.Armor >= s.Threat) t.Covered++;
            };
            ArcanaCombat.PlayedHook = (k, h, c, cost) =>
            {
                if (!open.TryGetValue(h.Id, out Start s) || s.Round != k.Round) return;
                long[] row = Row(r.T, h.Class.Id);
                row[CSpent] += cost;
                if (cost == 0 && !c.Def.CostX)
                {
                    if (c.Token) row[CZeroToken]++;
                    else if (c.Free || c.FreeTurn) row[CZeroCopy]++;
                    else if (ArcanaCombat.PrintedCost(c) == 0) row[CZeroPrinted]++;
                    else row[CZeroReduced]++;
                }
            };
            ArcanaCombat.DrawnHook = (k, h, n) =>
            {
                if (!open.TryGetValue(h.Id, out Start s) || s.Round != k.Round) return;
                Row(r.T, h.Class.Id)[CDrawn] += n;
            };
            for (int n = 0; n < games; n++)
            {
                ulong seed = (ulong)(5000 + n);
                FlowOptions opt = FlowOptions.GrandMap();
                // EVEIL=1/3 : Run.Steps = pas × 1 / 3 (comme dans « cartejeu »)
                string eveil = Environment.GetEnvironmentVariable("EVEIL");
                if (eveil != null && eveil.Contains('/')) { opt.Map.AwakeNum = int.Parse(eveil.Split('/')[0]); opt.Map.AwakeDen = int.Parse(eveil.Split('/')[1]); }
                ArcanaCatalog built = ArcanaContent.Build();
                ArcanaSim.Env(built); // mêmes variables d'essai que « arcanes » (HP, DMG, AWAKE, TWEAK…)
                var g = new ArcanaGame(built, seed, opt);
                for (int i = 0; i < 4; i++) g.AddPlayer(Classes[i]);
                g.Start(); g.AutoBags();
                var rng = new Rng(seed * 7919 + 1);
                ArcanaCombat cur = null; bool final = false;
                int guard = 0;
                while (g.Phase != FlowPhase.Over && guard++ < 80000)
                {
                    for (int seat = 0; seat < 4 && g.Phase != FlowPhase.Over; seat++)
                    {
                        ArcanaCombat k = g.Phase == FlowPhase.Combat ? g.Combat : null;
                        if (k != cur)
                        {
                            if (cur != null) Close(cur, r.T);
                            cur = k; open.Clear();
                        }
                        if (k != null && !k.Over && !k.Announcing)
                        {
                            int hero = g.Final && g.Run.FinalSeats != null ? g.Run.FinalSeats[seat] : seat;
                            HeroUnit h = hero >= 0 && hero < ArcanaCombat.FoeIdBase ? k.Heroes.FirstOrDefault(x => x.Id == hero) : null;
                            if (h != null && h.Alive && !h.Ended && h.Jailed == 0 && h.CardsPlayed == 0 && (!open.TryGetValue(h.Id, out Start s0) || s0.Round != k.Round))
                                open[h.Id] = new Start { Round = k.Round, Hand = h.Hand.Count, Playable = h.Hand.Count(c => Playable(k, h, c)), Energy = h.Energy, Threat = k.IncomingFor(h),
                                    Fits = WholeHandCost(k, h) <= h.Energy };
                        }
                        if (!g.BotStep(seat, rng))
                        {
                            FlowIntent it = FlowBot.Act(g.ViewFor(seat), rng);
                            if (it != null)
                            {
                                bool ok = g.Apply(it);
                                if (!ok && g.Phase == FlowPhase.Combat) g.Apply(FlowIntent.Of(seat, it.Kind == IntentKind.BossPlay ? IntentKind.BossCommit : IntentKind.EndTurn));
                                if (!ok && g.Phase == FlowPhase.Hotel) g.Apply(FlowIntent.Of(seat, IntentKind.HotelReady));
                            }
                        }
                        if (g.Final && !g.InRevelation) final = true;
                    }
                }
                if (cur != null) Close(cur, r.T);
                bool won = g.Run.Outcome == RunOutcome.Table;
                if (won) r.Table++;
                if (final) { r.Final++; if (won) r.FinalWon++; } else r.Dead++;
            }
            ArcanaCombat.TurnEndedHook = null; ArcanaCombat.PlayedHook = null; ArcanaCombat.DrawnHook = null;
            return r;
        }

        /// Ce que coûterait toute la main jouable. La remise de la Maîtrise ne vaut que pour UNE carte par tour, même si toutes l'affichent.
        private static int WholeHandCost(ArcanaCombat k, HeroUnit h)
        {
            int sum = 0, disc = 0;
            foreach (CardInst c in h.Hand.Where(c => !c.Def.Unplayable && c.Def.Kind != CardKind.Malediction && !c.Def.CostX))
            {
                sum += k.CostOf(h, c);
                if (k.MasteryApplies(h, c)) disc++;
            }
            return sum + Math.Max(0, disc - 1);
        }

        private static readonly HashSet<ArcanaCombat> _closed = new HashSet<ArcanaCombat>();

        private static bool Playable(ArcanaCombat k, HeroUnit h, CardInst c) =>
            !c.Def.Unplayable && c.Def.Kind != CardKind.Malediction && k.CostOf(h, c) <= h.Energy && !(c.Def.NeedsEmptyDraw && h.Draw.Count > 0) && !(c.Def.CostX && h.Energy == 0);

        private static void Close(ArcanaCombat k, Turns t)
        {
            if (!_closed.Add(k)) return;
            t.Combats++; if (k.Won) t.Won++;
            t.Rounds += k.Round;
            if (k.Boss != null || k.Encounter?.Id == "diable") t.RoundsFinal.Add(k.Round);
            else if (k.Encounter != null && k.Encounter.Boss) t.RoundsBoss.Add(k.Round);
            else if (k.Encounter != null && k.Encounter.Elite) t.RoundsElite.Add(k.Round);
            else t.RoundsNormal.Add(k.Round);
            var heroIds = new HashSet<int>(k.Heroes.Select(h => h.Id));
            var lost = new Dictionary<int, int>();
            foreach (ArcanaEvent e in k.Log)
            {
                if (e.Kind != AEvent.Damaged || !heroIds.Contains(e.Target) || e.Actor < ArcanaCombat.FoeIdBase) continue;
                int blocked = 0;
                Match m = e.Text != null ? Pare.Match(e.Text) : null;
                if (m != null && m.Success) blocked = int.Parse(m.Groups[1].Value);
                int a2 = Math.Min(e.Amount, 200), b2 = Math.Min(blocked, 200);
                t.Incoming += a2 + b2; t.Blocked += b2; t.HpLost += a2;
                lost[e.Target] = (lost.TryGetValue(e.Target, out int v) ? v : 0) + a2;
            }
            foreach (HeroUnit h in k.Heroes) { t.HeroCombats++; t.HeroHpLostCombat += lost.TryGetValue(h.Id, out int v) ? v : 0; }
        }

        // ---------- Les textes ----------

        private static readonly string[] Keywords =
        {
            "Armure", "Force", "Affaibli", "Entaille", "Brûlure", "Aveu", "Gage", "Mue", "Veille", "Éphémère", "Ruse", "Babiole", "Forge", "Épée", "cierge", "Ombre", "Lumière",
            "familier", "Couleuvre", "Hydre", "Basilic", "Morsure", "Bouchée", "Ventre", "Gober", "Rodage", "Copie", "copie", "Flamme", "Glissant", "bulle", "Croc", "Proie", "Saisi",
            "Marque", "Stigmate", "Malédiction", "Membre fantôme", "Fond du Sac", "pioche est vide", "Sonné", "Provocation", "encaisses", "Épines", "énergie", "Pioche"
        };

        private static void Texts(ArcanaCatalog cat)
        {
            Console.WriteLine("== Les textes des cartes (cartes de départ et cartes qu'on peut gagner) ==");
            foreach (string cls in Classes.Concat(new[] { "poisson", "chien" }))
            {
                if (!cat.Classes.ContainsKey(cls)) continue;
                List<ArcanaCard> cards = cat.Cards.Values.Where(d => d.ClassId == cls && d.Rarity != Rarity.Jeton && d.Rarity != Rarity.Interdit && d.Rarity != Rarity.Atout && d.Archetype != "ovni").ToList();
                List<int> words = cards.Select(d => Words(d.Text)).ToList();
                var kw = new HashSet<string>(Keywords.Where(k => cards.Any(d => d.Text != null && d.Text.Contains(k))).Select(k => k.ToLowerInvariant()));
                var styles = new HashSet<string>(cards.Select(d => d.Archetype).Where(a => a != null && a != "base" && a != "louche"));
                Console.WriteLine("  " + cls.PadRight(8) + " : " + cards.Count + " cartes, " + styles.Count + " styles, " + kw.Count + " mots-clés différents ; mots par carte : moyenne "
                    + words.Average().ToString("0.0") + ", 90 % " + Q(words, 0.9) + ", max " + words.Max() + " ; cartes de plus de 20 mots : " + P(words.Count(w => w > 20), words.Count)
                    + " ; cartes à 0 énergie : " + P(cards.Count(d => d.Cost == 0 && !d.CostX && d.Kind != CardKind.Pouvoir), cards.Count));
            }
            var all = cat.Cards.Values.Where(d => d.Rarity != Rarity.Jeton && d.Rarity != Rarity.Interdit && d.Rarity != Rarity.Atout && d.Archetype != "ovni" && d.ClassId != "").ToList();
            var allKw = new HashSet<string>(Keywords.Where(k => all.Any(d => d.Text != null && d.Text.Contains(k))).Select(k => k.ToLowerInvariant()));
            Console.WriteLine("  en tout : " + all.Count + " cartes, " + allKw.Count + " mots-clés à connaître pour lire toutes les cartes de la table");
            foreach (ArcanaCard d in all.OrderByDescending(d => Words(d.Text)).Take(6)) Console.WriteLine("    long : " + d.Name + " (" + Words(d.Text) + " mots) : " + d.Text);
        }

        /// Toutes les cartes de classe, rangées par classe puis par style : id, nom, rareté, coût, type, style(s), drapeaux, texte.
        private static void List(ArcanaCatalog cat)
        {
            foreach (string cls in Classes.Concat(new[] { "poisson", "chien" }))
            {
                if (!cat.Classes.ContainsKey(cls)) continue;
                Console.WriteLine("## " + cls);
                foreach (ArcanaCard d in cat.Cards.Values.Where(d => d.ClassId == cls).OrderBy(d => d.Archetype).ThenBy(d => ArcanaCombat.RarityRank(d.Rarity)).ThenBy(d => d.Id))
                {
                    string flags = (d.Exhaust ? "M" : "") + (d.Retain ? "V" : "") + (d.Ethereal ? "E" : "") + (d.Accord ? "A" : "") + (d.Louche ? "L" : "") + (d.UpCost ? "u" : "") + (d.Unplayable ? "I" : "");
                    Console.WriteLine(d.Id.PadRight(22) + " | " + d.Name.PadRight(24) + " | " + d.Rarity.ToString().PadRight(10) + " | " + (d.CostX ? "X" : d.Cost.ToString()) + " | " + d.Kind.ToString().Substring(0, 3)
                        + " | " + (d.Archetype + (d.Archetype2 != null ? "+" + d.Archetype2 : "")).PadRight(20) + " | " + flags.PadRight(4) + " | " + d.Text);
                }
            }
        }

        private static int Words(string t) => string.IsNullOrWhiteSpace(t) ? 0 : t.Split(new[] { ' ', '\'', '’' }, StringSplitOptions.RemoveEmptyEntries).Count(w => w.Any(char.IsLetterOrDigit) || w.Contains("{"));
    }
}
