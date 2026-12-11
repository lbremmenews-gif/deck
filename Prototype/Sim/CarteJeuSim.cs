using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;

namespace Deck.Sim
{
    /// Des parties entières sur la grande carte, avec les vrais combats : `dotnet run -c Release --project Prototype/Sim -- cartejeu 200`.
    public static class CarteJeuSim
    {
        /// HEROS=poisson,chien,rat,hibou : la table à mesurer (par défaut les quatre héros d'entrée).
        private static readonly string[] Classes = (Environment.GetEnvironmentVariable("HEROS") ?? "").Split(',').Where(x => x.Length > 0).ToArray() is { Length: 4 } hs
            ? hs : new[] { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent };

        public static void Go(string[] args)
        {
            int games = args.Length > 0 ? int.Parse(args[0]) : 200;
            int table = 0, door = 0, night = 0, dead = 0, steps = 0, fights = 0, deck = 0, gained = 0, trib = 0, right = 0, wrong = 0, councils = 0, finalReached = 0, finalWon = 0, floorsSum = 0, reveals = 0, revealWon = 0, tMaps = 0, tTaken = 0, tSpoiled = 0, sDone = 0, sFog = 0, sBread = 0, sBack = 0;
            int mPulls = 0, mJack = 0, mJackGold = 0, mBites = 0, mRig = 0, mRigs = 0, mIn = 0, mOut = 0;
            var deadAt = new List<int>(); var perFloor = new int[8]; var perFloorN = new int[8]; var deadOn = new Dictionary<string, int>(); var rounds = new List<int>();
            for (int n = 0; n < games; n++)
            {
                ulong seed = (ulong)(1000 + n + (int.TryParse(Environment.GetEnvironmentVariable("SEEDOFF"), out int so) ? so : 0)); if (Environment.GetEnvironmentVariable("GRAINE") != null) seed = ulong.Parse(Environment.GetEnvironmentVariable("GRAINE"));
                FlowOptions opt = FlowOptions.GrandMap();
                // CARTE_LOIN=1 : la table voit de loin Gardiens, Hôtels et Christ (l'ancien réglage) ; CARTE_LOIN=hotel : les Hôtels seulement
                string loin = Environment.GetEnvironmentVariable("CARTE_LOIN");
                if (loin == "1") { opt.Map.SeeGardiens = true; opt.Map.SeeHotels = true; opt.Map.SeeChrist = true; }
                else if (loin == "hotel") opt.Map.SeeHotels = true;
                // ETAGES=3 : la partie en 3 étages au lieu du réglage du jeu (pour comparer)
                if (int.TryParse(Environment.GetEnvironmentVariable("ETAGES"), out int etages) && etages > 0) opt.Map.Floors = etages;
                // JUGEMENT=0 : pas de Jugement à chaque étage (pour mesurer ce qu'il change)
                if (Environment.GetEnvironmentVariable("JUGEMENT") == "0") opt.Judgement = false;
                if (int.TryParse(Environment.GetEnvironmentVariable("TRESOR"), out int tres)) opt.Map.TresorOdds = tres;
                if (int.TryParse(Environment.GetEnvironmentVariable("TRESOR_PV"), out int tpv)) ArcanaGame.BotsTresorHp = tpv;
                // EVEIL=1/2 : Run.Steps = pas × 1 / 2 (au lieu du réglage du jeu)
                string eveil = Environment.GetEnvironmentVariable("EVEIL");
                if (eveil != null && eveil.Contains('/')) { opt.Map.AwakeNum = int.Parse(eveil.Split('/')[0]); opt.Map.AwakeDen = int.Parse(eveil.Split('/')[1]); }
                ArcanaCatalog built = ArcanaContent.Build();
                ArcanaSim.Env(built); // variables d'essai de « arcanes » (HP, DMG, TWEAK…)
                var g = new ArcanaGame(built, seed, opt);
                for (int i = 0; i < 4; i++) g.AddPlayer(Classes[i]);
                g.Start(); g.AutoBags();
                // BACKROOMS=1 : les Backrooms sont dus à chaque partie ; BACKROOMS=0 : jamais (pour mesurer ce qu'ils changent)
                string br = Environment.GetEnvironmentVariable("BACKROOMS"); if (br != null) g.Run.BackroomsDue = br == "1";
                // MANCHOT=0 : pas de machine à sous dans le hall du Carole Hotel (pour mesurer ce qu'elle change)
                if (Environment.GetEnvironmentVariable("MANCHOT") == "0") g.Slot.Open = false;
                // MANCHOT=2 : les robots jouent toute leur monnaie au Manchot (cinq tirages par passage s'ils ont de quoi)
                FlowBot.SlotGambler = Environment.GetEnvironmentVariable("MANCHOT") == "2";
                int start = g.Run.Party[0].Deck.Count;
                var rng = new Rng(seed * 7919 + 1);
                var stepsOn = new int[8]; int lastSt = -1;
                int f = 0; bool inFight = false, final = false; int guard = 0, lastRound = 0;
                while (g.Phase != FlowPhase.Over && guard++ < 60000)
                {
                    for (int seat = 0; seat < 4 && g.Phase != FlowPhase.Over; seat++)
                    {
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
                        if (Environment.GetEnvironmentVariable("TRACE") != null && g.Grid != null && g.Grid.Steps != lastSt) { lastSt = g.Grid.Steps; Console.WriteLine("ét" + g.Grid.Floor + " pas " + g.Grid.Steps + " pos " + g.Grid.Pos.X + "," + g.Grid.Pos.Y + " " + g.Grid.Pos.Kind + " porte " + g.Grid.Door.X + "," + g.Grid.Door.Y + " chef " + g.Grid.Chief + " poss " + g.Run.Possessed + " votes " + string.Join("", g.Grid.LastVotes) + " ann " + string.Join(" ", g.Grid.Announces.Select(a => a.X + "," + a.Y + "=" + a.Val + (a.Old ? "x" : "") + "/" + a.By))); }
                        bool now = g.Phase == FlowPhase.Combat;
                        if (now && !inFight) f++;
                        if (now && g.Combat != null) lastRound = g.Combat.Round; else if (inFight) { rounds.Add(lastRound); lastRound = 0; }
                        inFight = now;
                        if (g.Final && !g.InRevelation) final = true;
                        if (g.Grid != null) { int fl = g.Grid.Floor; if (g.Grid.Steps > stepsOn[fl]) stepsOn[fl] = g.Grid.Steps; }
                    }
                }
                if (g.Phase != FlowPhase.Over) { Console.WriteLine("BLOQUE graine " + seed + " phase " + g.Phase + " pas " + g.Grid.Steps + " case " + g.Grid.Pos.Kind + (g.Combat != null ? " manche " + g.Combat.Round + " ennemis " + string.Join(",", g.Combat.Foes.Select(x => x.Hp)) + " heros " + string.Join(",", g.Combat.Heroes.Select(h => h.Hp + "/m" + h.Hand.Count + "/e" + h.Energy + (h.Ended ? "f" : ""))) : "")); if (g.Combat != null) { foreach (var h in g.Combat.Heroes.Where(h => h.Alive && !h.Ended)) Console.WriteLine("   main de " + h.Name + " : " + string.Join(", ", h.Hand.Select(c => c.Def.Id + "(" + c.Def.Cost + ")")) + " jailed " + h.Jailed + " lostArm " + h.LostArm); var ev = g.Drain(); Console.WriteLine("   " + string.Join(" | ", ev.Skip(Math.Max(0, ev.Count - 6)).Select(e => e.kind + ":" + e.text))); } continue; }
                for (int fl = 0; fl <= g.Grid.Floor; fl++) { perFloor[fl] += stepsOn[fl]; perFloorN[fl]++; }
                if (g.SabDone > 3 + g.SabRestored || g.FogDone > ArcanaGame.BallSabotages) Console.WriteLine("TROP DE SABOTAGES graine " + seed + " : cases " + g.SabDone + ", rendus " + g.SabRestored + ", boule " + g.FogDone);
                sDone += g.SabDone; sFog += g.FogDone; sBread += g.BreadsBroken; sBack += g.SabRestored; tMaps += g.TreasureMaps; tTaken += g.TreasuresTaken; tSpoiled += g.TreasuresSpoiled;
                mPulls += g.SlotPulls; mJack += g.SlotJackpots; mJackGold += g.SlotJackpotGold; mBites += g.SlotBites; mRig += g.SlotRigBites; mRigs += g.SlotRigs; mIn += g.SlotGoldIn; mOut += g.SlotGoldOut;
                if (g.RevelationUsed) { reveals++; if (!g.InRevelation) revealWon++; }
                bool won = g.Run.Outcome == RunOutcome.Table;
                if (won) table++;
                if (final) { finalReached++; if (won) finalWon++; if (g.Grid.Pos.Kind == CaseKind.Porte) door++; else night++; }
                else { dead++; deadAt.Add(g.Grid.TotalSteps); string kk = "étage" + (g.Grid.Floor + 1) + "-" + g.Grid.Pos.Kind; deadOn[kk] = (deadOn.TryGetValue(kk, out int dv) ? dv : 0) + 1; }
                steps += g.Grid.TotalSteps; floorsSum += g.Grid.Floor + 1; fights += f; councils += g.Councils;
                deck += g.Run.Party.Sum(l => l.Deck.Count); gained += g.Run.Party.Sum(l => l.Deck.Count) - 4 * start;
                trib += g.Run.Exorcisms + g.Run.WrongVerdicts; right += g.Run.Exorcisms; wrong += g.Run.WrongVerdicts;
            }
            if (rounds.Count > 0) { rounds.Sort(); Func<double, int> q = x => rounds[Math.Min(rounds.Count - 1, (int)(x * rounds.Count))]; Console.WriteLine("  manches par combat        : médiane " + q(0.5) + ", 90 % " + q(0.9) + ", 99 % " + q(0.99) + ", 99,9 % " + q(0.999) + ", max " + rounds[rounds.Count - 1] + " (" + rounds.Count + " combats)"); }
            Func<int, string> pc = x => (100 * x / Math.Max(1, games)) + " %";
            Console.WriteLine("Grande carte, " + games + " parties de robots (vrais combats)");
            Console.WriteLine("  la table gagne            : " + pc(table));
            Console.WriteLine("  combat final atteint      : " + pc(finalReached) + " (Porte trouvée " + pc(door) + ", Nuit " + pc(night) + "), gagné " + (100 * finalWon / Math.Max(1, finalReached)) + " % des fois");
            Console.WriteLine("  table morte en chemin     : " + pc(dead) + (deadAt.Count > 0 ? " (au pas " + (deadAt.Sum() / deadAt.Count) + " en moyenne)" : ""));
            Console.WriteLine("    morts par case          : " + string.Join(", ", deadOn.OrderByDescending(x => x.Value).Select(x => x.Key + " " + x.Value)));
            Console.WriteLine("  pas par partie            : " + (steps * 10 / games) / 10.0);
            Console.WriteLine("  étages atteints           : " + (floorsSum * 10 / games) / 10.0);
            Console.WriteLine("  pas par étage             : " + string.Join(", ", Enumerable.Range(0, 4).Select(i => perFloorN[i] == 0 ? "-" : (perFloor[i] * 10 / perFloorN[i] / 10.0).ToString())));
            Console.WriteLine("  Révélation                : " + pc(reveals) + " des parties, la table y survit " + (100 * revealWon / Math.Max(1, reveals)) + " % des fois");
            Console.WriteLine("  Carte au trésor           : " + (tMaps * 100 / games) / 100.0 + " par partie, trésor pris " + (100 * tTaken / Math.Max(1, tMaps)) + " % des fois, gâté " + (100 * tSpoiled / Math.Max(1, tMaps)) + " %");
            Console.WriteLine("  sabotages du possédé      : cases " + (sDone * 100 / games) / 100.0 + " par partie, boule " + (sFog * 100 / games) / 100.0 + " ; Pain rompu " + (sBread * 100 / games) / 100.0 + " par partie, sabotages rendus " + (sBack * 100 / games) / 100.0);
            Console.WriteLine("  le Manchot                : " + (mPulls * 10 / games) / 10.0 + " tirages par partie, cagnotte tombée " + (mJack * 100 / games) + " fois sur 100 parties (" + (mJack == 0 ? 0 : mJackGold / mJack) + " pièces en moyenne), morsures " + (mBites * 100 / games) + " pour 100 parties dont " + (mRig * 100 / games) + " par le lézard du possédé (glissé " + (mRigs * 100 / games) + " fois pour 100 parties) ; pièces rendues " + (mIn == 0 ? 0 : 100 * mOut / mIn) + " pour 100 misées (sans les fioles ni les PV)");
            Console.WriteLine("  combats par partie        : " + (fights * 10 / games) / 10.0);
            Console.WriteLine("  Conseils par partie       : " + (councils * 10 / games) / 10.0);
            Console.WriteLine("  cartes par deck à la fin  : " + (deck * 10 / games / 4) / 10.0 + " (dont gagnées " + (gained * 10 / games / 4) / 10.0 + ")");
            Console.WriteLine("  tribunal et Jugements : possédés démasqués " + pc(right) + " par partie, innocents condamnés " + pc(wrong) + " par partie");
        }
    }
}
