using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules.Arcana;

namespace Deck.Sim
{
    // Sonde écrite par le fil de recherche sur les cartes : statistiques par carte, par style et « gros tours ».
    // PROBE=/chemin/fichier.tsv arcanes carte N : écrit les chiffres à la fin.
    public static class Probe
    {
        public sealed class C { public int Plays, Damage, Armor, InWin, InLoss, Taken; }
        public static readonly Dictionary<string, C> Cards = new Dictionary<string, C>();
        public static readonly Dictionary<string, int[]> Styles = new Dictionary<string, int[]>(); // style -> [joueurs, victoires]
        public static long HeroTurns, Plays, BigTurns, HugeTurns, TurnDamage, Combats, CombatRounds, TeamTurns, CrossDamage;
        public static readonly long[,] ByIdx = new long[12, 5]; // index de combat -> [tours héros, dégâts, cartes, gros tours, combats]
        static int idx;
        static C Get(string id) { if (!Cards.TryGetValue(id, out var c)) Cards[id] = c = new C(); return c; }

        public static void OnCombat(ArcanaCombat k)
        {
            Combats++; int ci = Math.Min(idx++, 11); ByIdx[ci, 4]++;
            var heroIds = new HashSet<int>(k.Heroes.Select(h => h.Id));
            var foeIds = new HashSet<int>(k.Foes.Select(f => f.Id));
            string last = null; int lastActor = -1;
            var turnDmg = new Dictionary<int, int>();
            var turnCards = new Dictionary<int, HashSet<string>>();
            int round = 0;
            // dégâts sur un ange déjà touché ce tour par un AUTRE héros (proxy des combos entre joueurs)
            var touched = new Dictionary<int, HashSet<int>>();
            foreach (var e in k.Log)
            {
                if (e.Kind == AEvent.RoundStarted)
                {
                    round++;
                    foreach (var kv in turnDmg) { HeroTurns++; TurnDamage += kv.Value; if (kv.Value >= 40) BigTurns++; if (kv.Value >= 80) HugeTurns++; ByIdx[ci, 0]++; ByIdx[ci, 1] += kv.Value; if (kv.Value >= 40) ByIdx[ci, 3]++; }
                    turnDmg.Clear(); touched.Clear(); last = null;
                }
                else if (e.Kind == AEvent.CardPlayed && heroIds.Contains(e.Actor) && e.Card != null)
                {
                    last = e.Card; lastActor = e.Actor; Plays++; Get(e.Card).Plays++; ByIdx[ci, 2]++;
                }
                else if (e.Kind == AEvent.Damaged && e.Actor >= 0 && heroIds.Contains(e.Actor) && foeIds.Contains(e.Target))
                {
                    if (e.Actor == lastActor && last != null) Get(last).Damage += e.Amount;
                    turnDmg[e.Actor] = (turnDmg.TryGetValue(e.Actor, out int d) ? d : 0) + e.Amount;
                    if (!touched.TryGetValue(e.Target, out var s)) touched[e.Target] = s = new HashSet<int>();
                    if (s.Any(x => x != e.Actor)) CrossDamage += e.Amount;
                    s.Add(e.Actor);
                }
                else if (e.Kind == AEvent.ArmorGained && heroIds.Contains(e.Target) && last != null && e.Actor == lastActor)
                    Get(last).Armor += e.Amount;
            }
            foreach (var kv in turnDmg) { HeroTurns++; TurnDamage += kv.Value; if (kv.Value >= 40) BigTurns++; if (kv.Value >= 80) HugeTurns++; ByIdx[ci, 0]++; ByIdx[ci, 1] += kv.Value; if (kv.Value >= 40) ByIdx[ci, 3]++; }
            CombatRounds += k.Round;
        }

        public static void OnRun(ArcanaRun run, bool won, int possessed)
        {
            idx = 0;
            for (int i = 0; i < run.Party.Count; i++)
            {
                if (i == possessed) continue;
                foreach (var id in run.Party[i].Deck.Select(c => c.Def.Id).Distinct())
                { var c = Get(id); if (won) c.InWin++; else c.InLoss++; }
                string st = run.StyleOf(i) ?? "-";
                if (!Styles.TryGetValue(st, out var a)) Styles[st] = a = new int[2];
                a[0]++; if (won) a[1]++;
            }
        }

        public static void Dump(ArcanaCatalog cat)
        {
            string path = Environment.GetEnvironmentVariable("PROBE");
            if (path == null) return;
            using var w = new System.IO.StreamWriter(path);
            w.WriteLine("combats\t" + Combats + "\ttours\t" + CombatRounds + "\theroTurns\t" + HeroTurns + "\tplays\t" + Plays + "\tbig40\t" + BigTurns + "\thuge80\t" + HugeTurns + "\tturnDmg\t" + TurnDamage + "\tcross\t" + CrossDamage);
            for (int i = 0; i < 12; i++) w.WriteLine("idx\t" + i + "\t" + ByIdx[i, 4] + "\t" + ByIdx[i, 0] + "\t" + ByIdx[i, 1] + "\t" + ByIdx[i, 2] + "\t" + ByIdx[i, 3]);
            foreach (var kv in Styles.OrderBy(x => x.Key)) w.WriteLine("style\t" + kv.Key + "\t" + kv.Value[0] + "\t" + kv.Value[1]);
            foreach (var kv in Cards)
            {
                cat.Cards.TryGetValue(kv.Key, out var d);
                w.WriteLine("card\t" + kv.Key + "\t" + (d?.Name ?? "?") + "\t" + (d?.ClassId ?? "?") + "\t" + (d?.Archetype ?? "-") + "\t" + (d?.Rarity.ToString() ?? "?") + "\t" + (d?.Cost ?? -1) + "\t" + kv.Value.Plays + "\t" + kv.Value.Damage + "\t" + kv.Value.Armor + "\t" + kv.Value.InWin + "\t" + kv.Value.InLoss);
            }
        }
    }
}
