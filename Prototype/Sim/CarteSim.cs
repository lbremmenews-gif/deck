using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Flow;

namespace Deck.Sim
{
    /// La grande carte jouée par quatre robots, sans les combats : combien de pas pour trouver la Porte, combien de fois
    /// la Nuit tombe, ce que le possédé arrive à cacher. `dotnet run --project Prototype/Sim -- carte 2000 [n] [mandat] [nuit]`
    public static class CarteSim
    {
        public static void Go(string[] args)
        {
            int games = args.Length > 0 ? int.Parse(args[0]) : 2000;
            var K = new GrandMapRules();
            if (args.Length > 1) K.N = int.Parse(args[1]);
            if (args.Length > 2) K.Mandate = int.Parse(args[2]);
            if (args.Length > 3) K.Night = int.Parse(args[3]);
            if (K.Night <= 0) K.Night = 40;   // la Nuit est retirée du jeu (10 décembre) : ici, seulement un garde-fou pour finir chaque partie
            if (args.Length > 4) { K.DoorMin = int.Parse(args[4]); K.DoorMax = int.Parse(args[5]); }
            int fogPct = int.Parse(Environment.GetEnvironmentVariable("CARTE_FOG") ?? "40"), movePct = int.Parse(Environment.GetEnvironmentVariable("CARTE_MOVE") ?? "50"); bool honest = Environment.GetEnvironmentVariable("CARTE_HONEST") == "1";
            int found = 0, night = 0, steps = 0, fights = 0, gard = 0, traps = 0, lies = 0, fogs = 0, moved = 0, topIsPoss = 0, topWrong = 0, possChief = 0, elections = 0, boss = 0;
            var hist = new int[K.Night + 1];
            for (int g = 0; g < games; g++)
            {
                var rng = new Rng((ulong)(1000 + g)); var m = new GrandMap(rng, K); int poss = rng.Next(4), dime = 0; bool tribunal = false;
                while (true)
                {
                    if (m.NightFallen) { night++; break; }
                    double[] susp = GrandMapBot.Suspicion(m, 4);
                    if (m.TribunalDue && !tribunal)
                    {
                        tribunal = true; m.TribunalDone = true; double mx = susp.Max();
                        if (mx >= 2 && susp.Count(x => x == mx) == 1) { if (Array.IndexOf(susp, mx) == poss) topIsPoss++; else topWrong++; }
                    }
                    if (m.NeedsElection)
                    {
                        int chief = m.Elect(Enumerable.Range(0, 4).Select(i => GrandMapBot.VoteChief(m, i, poss, susp, rng)).ToArray());
                        elections++; dime++; if (chief == poss) possChief++;
                        if (chief != poss && dime >= K.CostFog && rng.Next(100) < fogPct) { m.Fog = true; dime -= K.CostFog; fogs++; }
                        int read = m.LanternRead(chief, poss), val = honest ? read : GrandMapBot.AnnounceValue(m, chief, poss, read, rng);
                        if (val != m.DoorDistance) lies++;
                        m.Announce(chief, val); susp = GrandMapBot.Suspicion(m, 4);
                    }
                    MapCase c = m.Move(Enumerable.Range(0, 4).Select(i => GrandMapBot.VoteDir(m, i, honest ? -1 : poss, susp, 0.8, rng)).ToArray());
                    if (dime >= K.CostMoveDoor && m.DoorDistance <= 2 && c.Kind != CaseKind.Porte && rng.Next(100) < movePct && m.MoveDoor()) { dime -= K.CostMoveDoor; moved++; }
                    if (c.Done) continue;
                    if (c.Kind == CaseKind.Porte) { found++; hist[m.Steps]++; break; }
                    if (c.Kind == CaseKind.Combat || c.Kind == CaseKind.Elite) fights++;
                    else if (c.Kind == CaseKind.Gardien) { gard++; fights++; m.AnnounceSure(); m.Since = m.K.Mandate; }
                    else if (c.Kind == CaseKind.Cloche) { if (m.MoveDoor()) moved++; }
                    else if (c.Kind == CaseKind.Christ) m.AnnounceChrist();
                    else if (c.Kind == CaseKind.Piege) { m.SpringTrap(); traps++; }
                    c.Done = true;
                }
                steps += m.Steps; boss += m.FinalBossHpPercent;
            }
            double G = games;
            Console.WriteLine("Grande carte " + K.N + "×" + K.N + ", mandat " + K.Mandate + ", nuit " + K.Night + ", Porte à " + K.DoorMin + "-" + K.DoorMax + " : " + games + " parties");
            Console.WriteLine("  Porte trouvée " + (100 * found / G).ToString("0") + " %, Nuit tombée " + (100 * night / G).ToString("0") + " %, pas en moyenne " + (steps / G).ToString("0.0"));
            Console.WriteLine("  par partie : combats " + (fights / G).ToString("0.0") + " (dont Gardiens " + (gard / G).ToString("0.00") + "), Autels " + (traps / G).ToString("0.00") + ", élections " + (elections / G).ToString("0.0") + ", annonces fausses " + (lies / G).ToString("0.0") + ", brouillages " + (fogs / G).ToString("0.0") + ", Porte déplacée " + (moved / G).ToString("0.00"));
            Console.WriteLine("  le possédé est Chef " + (100.0 * possChief / Math.Max(1, elections)).ToString("0") + " % des fois ; au tribunal le plus suspect est le possédé " + (100 * topIsPoss / G).ToString("0") + " %, un innocent " + (100 * topWrong / G).ToString("0") + " %, personne " + (100 * (games - topIsPoss - topWrong) / G).ToString("0") + " %");
            Console.WriteLine("  Melchisédech : +" + (boss / G).ToString("0") + " % de PV en moyenne");
            Console.WriteLine("  Porte trouvée au pas : " + string.Join(" ", hist.Select((h, i) => h > 0 ? i + ":" + (100 * h / G).ToString("0") + "%" : null).Where(x => x != null)));
        }
    }
}
