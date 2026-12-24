using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules.Arcana;

namespace Deck.Sim
{
    // CLASSES=1 cartejeu N : ce que chaque héros fait par combat et par tour (dégâts aux anges, Armure reçue), par classe et par style,
    // pour répondre à « le Crapaud est trop fort » (Loïc, 18 décembre : « il a trop d'armure et de dommage tous les tours »).
    public static class ClassStats
    {
        private sealed class S { public long Fights, Rounds, Damage, Armor, Forge, ForgeFights, Cuirasse, Swords, SwordDmg, Hurt, Incoming, BiteDmg, Bites, Fang, FangMax; public List<int> First = new List<int>(); public List<int> PerFight = new List<int>(); public long[] BDmg = new long[5], BArm = new long[5], BN = new long[5], FDmg = new long[2], FN = new long[2]; }
        // tranches de tours : 1-3, 4-6, 7-9, 10-13, 14+
        private static int Bucket(int round) => round <= 3 ? 0 : round <= 6 ? 1 : round <= 9 ? 2 : round <= 13 ? 3 : 4;
        private static readonly string[] BNames = { "tours 1-3", "4-6", "7-9", "10-13", "14+" };
        private static readonly SortedDictionary<string, S> All = new SortedDictionary<string, S>(StringComparer.Ordinal);
        private static readonly List<int> FirstTable = new List<int>(), FirstRounds = new List<int>(), FirstFoeHp = new List<int>();
        private static S Get(string k) { if (!All.TryGetValue(k, out S s)) All[k] = s = new S(); return s; }

        public static string StyleOf(HeroUnit h)
        {
            var n = new Dictionary<string, int>();
            foreach (CardInst c in h.Deck)
                if (c.Def.Rarity != Rarity.Depart && c.Def.Rarity != Rarity.Jeton && c.Def.Archetype != null && c.Def.ClassId == h.Class.Id)
                    n[c.Def.Archetype] = (n.TryGetValue(c.Def.Archetype, out int q) ? q : 0) + 1;
            return n.Count == 0 ? "aucun" : n.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key, StringComparer.Ordinal).First().Key;
        }

        /// fight : le numéro du combat dans la partie (1 = le premier).
        public static void OnCombat(ArcanaCombat k, int fight)
        {
            if (k == null || k.Round <= 0) return;
            var foeIds = new HashSet<int>(k.Foes.Select(f => f.Id));
            if (fight == 1) { FirstTable.Add(k.Log.Where(e => e.Kind == AEvent.Damaged && foeIds.Contains(e.Target)).Sum(e => e.Amount)); FirstRounds.Add(k.Round); FirstFoeHp.Add(k.Foes.Sum(f => f.MaxHp)); }
            foreach (HeroUnit h in k.Heroes)
            {
                if (h.Class == null) continue;
                int dmg = k.Log.Where(e => e.Kind == AEvent.Damaged && e.Actor == h.Id && foeIds.Contains(e.Target)).Sum(e => e.Amount);
                int arm = k.Log.Where(e => e.Kind == AEvent.ArmorGained && e.Target == h.Id).Sum(e => e.Amount);
                int swords = 0, swordDmg = 0; string lastCard = null;
                foreach (ArcanaEvent e in k.Log)
                {
                    if (e.Kind == AEvent.CardPlayed && e.Actor == h.Id) { lastCard = e.Card; if (e.Card == "epee") swords++; }
                    else if (e.Kind == AEvent.CardPlayed) lastCard = null;
                    else if (e.Kind == AEvent.Damaged && e.Actor == h.Id && lastCard == "epee" && foeIds.Contains(e.Target)) swordDmg += e.Amount;
                }
                var bd = new long[5]; var ba = new long[5]; var bn = new long[5]; int rd = 0;
                foreach (ArcanaEvent e in k.Log)
                {
                    if (e.Kind == AEvent.RoundStarted) { rd++; bn[Bucket(rd)]++; }
                    else if (rd > 0 && e.Kind == AEvent.Damaged && e.Actor == h.Id && foeIds.Contains(e.Target)) bd[Bucket(rd)] += e.Amount;
                    else if (rd > 0 && e.Kind == AEvent.ArmorGained && e.Target == h.Id) ba[Bucket(rd)] += e.Amount;
                }
                // le Hibou : ses dégâts selon la forme où il finit chaque tour (0 Lumière, 1 Ombre)
                var fd = new long[2]; var fn = new long[2]; long turnDmg = 0; int form0 = 0, turns = 0;
                foreach (ArcanaEvent e in k.Log)
                {
                    if (e.Kind == AEvent.RoundStarted) { if (turns++ > 0) { fd[form0] += turnDmg; fn[form0]++; } turnDmg = 0; }
                    else if (e.Actor == h.Id && e.Vfx == "forme_ombre") form0 = 1;
                    else if (e.Actor == h.Id && e.Vfx == "forme_lumiere") form0 = 0;
                    else if (e.Kind == AEvent.Damaged && e.Actor == h.Id && foeIds.Contains(e.Target)) turnDmg += e.Amount;
                }
                if (turns > 0) { fd[form0] += turnDmg; fn[form0]++; }
                // le Chien : ses morsures (données en dehors de ses cartes comprises) et le Croc gagné
                int biteDmg = 0, bites = 0;
                foreach (ArcanaEvent e in k.Log)
                    if (e.Kind == AEvent.Damaged && e.Actor == h.Id && e.Vfx == "morsure_chien" && foeIds.Contains(e.Target)) { bites++; biteDmg += e.Amount; }
                int hurt = k.Log.Where(e => e.Kind == AEvent.Damaged && e.Target == h.Id).Sum(e => e.Amount);
                // ce que les anges lui envoient avant son Armure : PV perdus + coups parés (« (12 parés) » dans le texte de la ligne)
                int incoming = 0;
                foreach (ArcanaEvent e in k.Log)
                    if (e.Kind == AEvent.Damaged && e.Target == h.Id && e.Vfx == "coup_ange")
                    {
                        incoming += e.Amount;
                        var m = System.Text.RegularExpressions.Regex.Match(e.Text ?? "", @"\((\d+) parés\)");
                        if (m.Success) incoming += int.Parse(m.Groups[1].Value);
                    }
                foreach (string key in new[] { h.Class.Id, h.Class.Id + " / " + StyleOf(h), h.Class.Id + (fight <= 3 ? " @ combats 1-3" : fight <= 8 ? " @ combats 4-8" : " @ combats 9+"), fight == 1 && k.Round >= 8 ? h.Class.Id + " / " + StyleOf(h) + " @ 1er combat long (8 tours ou plus)" : null }.Where(x => x != null))
                {
                    S s = Get(key);
                    foreach (int form in new[] { 0, 1 }) { s.FDmg[form] += fd[form]; s.FN[form] += fn[form]; }
                    s.Fights++; s.Rounds += k.Round; s.Damage += dmg; s.Armor += arm; s.PerFight.Add(dmg);
                    if (h.Forge > 0) { s.Forge += h.Forge; s.ForgeFights++; }
                    if (h.CuirasseGiven) s.Cuirasse++;
                    s.Swords += swords; s.SwordDmg += swordDmg; s.Hurt += hurt; s.Incoming += incoming; s.BiteDmg += biteDmg; s.Bites += bites; s.Fang += h.Fang; if (h.Fang > s.FangMax) s.FangMax = h.Fang;
                    if (fight == 1) s.First.Add(dmg);
                    for (int b = 0; b < 5; b++) { s.BDmg[b] += bd[b]; s.BArm[b] += ba[b]; s.BN[b] += bn[b]; }
                }
            }
        }

        private static int Pct(List<int> l, int p) { if (l.Count == 0) return 0; var o = l.OrderBy(x => x).ToList(); return o[Math.Min(o.Count - 1, o.Count * p / 100)]; }

        public static void Print()
        {
            if (FirstTable.Count > 0) Console.WriteLine("  Premier combat de la partie : la table y fait " + (int)FirstTable.Average() + " dégâts (90 % " + Pct(FirstTable, 90) + ", max " + FirstTable.Max() + "), en " + FirstRounds.Average().ToString("0.0") + " tours (90 % " + Pct(FirstRounds, 90) + ", max " + FirstRounds.Max() + ") ; PV des anges " + (int)FirstFoeHp.Average() + " (max " + FirstFoeHp.Max() + ")");
            Console.WriteLine("  Par héros (dégâts aux anges et Armure reçue, par tour de jeu) :");
            foreach (KeyValuePair<string, S> kv in All)
            {
                S s = kv.Value; if (s.Fights < 20) continue;
                Console.WriteLine("    " + kv.Key.PadRight(34) + " : " + (s.Damage / (double)Math.Max(1, s.Rounds)).ToString("0.0").PadLeft(5) + " dégâts/tour, " + (s.Armor / (double)Math.Max(1, s.Rounds)).ToString("0.0").PadLeft(5) + " Armure/tour, " + (s.Hurt / (double)Math.Max(1, s.Rounds)).ToString("0.00").PadLeft(4) + " PV perdus/tour, " + (s.Incoming / (double)Math.Max(1, s.Rounds)).ToString("0.0") + " coups reçus/tour ; par combat " + (s.Damage / Math.Max(1, s.Fights)) + " dégâts (médiane " + Pct(s.PerFight, 50) + ", 90 % " + Pct(s.PerFight, 90) + ", 99 % " + Pct(s.PerFight, 99) + "), " + (s.Rounds / (double)Math.Max(1, s.Fights)).ToString("0.0") + " tours" +
                    (s.ForgeFights > 0 ? " ; Forge finale " + (s.Forge / Math.Max(1, s.ForgeFights)) + " (" + (100 * s.ForgeFights / s.Fights) + " % des combats), Cuirasse " + (100 * s.Cuirasse / s.Fights) + " %" : "") +
                    (s.Swords > 0 ? " ; L'Épée : " + (s.Swords / (double)Math.Max(1, s.Rounds)).ToString("0.00") + " par tour, " + (s.SwordDmg / Math.Max(1, s.Swords)) + " dégâts par coup, " + (100 * s.SwordDmg / Math.Max(1, s.Damage)) + " % de ses dégâts" : "") +
                    (s.Bites > 0 ? " ; morsures : " + (s.Bites / (double)Math.Max(1, s.Rounds)).ToString("0.0") + " par tour, " + (s.BiteDmg / (double)s.Bites).ToString("0.0") + " dégâts chacune, " + (100 * s.BiteDmg / Math.Max(1, s.Damage)) + " % de ses dégâts ; Croc final " + (s.Fang / (double)s.Fights).ToString("0.0") + " (max " + s.FangMax + ")" : "") +
                    (s.First.Count > 0 ? " ; 1er combat : " + (int)s.First.Average() + " dégâts (90 % " + Pct(s.First, 90) + ")" : "") + " (" + s.Fights + " combats)");
                if (kv.Value.FN[1] > 0) Console.WriteLine("        selon la forme en fin de tour : Lumière " + (kv.Value.FDmg[0] / (double)Math.Max(1, kv.Value.FN[0])).ToString("0.0") + " dégâts/tour (" + kv.Value.FN[0] + " tours), Ombre " + (kv.Value.FDmg[1] / (double)kv.Value.FN[1]).ToString("0.0") + " (" + kv.Value.FN[1] + " tours)");
                if (!kv.Key.Contains("@")) Console.WriteLine("        selon le tour (dégâts / Armure par tour) : " + string.Join(" ; ", Enumerable.Range(0, 5).Where(b => s.BN[b] >= 30).Select(b => BNames[b] + " : " + (s.BDmg[b] / (double)s.BN[b]).ToString("0") + " / " + (s.BArm[b] / (double)s.BN[b]).ToString("0"))));
            }
        }
    }
}
