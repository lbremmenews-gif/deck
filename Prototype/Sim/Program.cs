using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules;

namespace Deck.Sim
{
    public static class Program
    {
        private static readonly string[] Classes = { "guerrier", "bouffon", "pretre", "mage" };

        public static int Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "arcanes") { ArcanaSim.Go(args.Skip(1).ToArray()); return 0; }
            if (args.Length > 0 && args[0] == "diagnostic") { Diagnostic.Go(args.Skip(1).ToArray()); return 0; }
            if (args.Length > 0 && args[0] == "indices") { CluesSim.Go(args.Skip(1).ToArray()); return 0; }
            if (args.Length > 0 && args[0] == "carte") { CarteSim.Go(args.Skip(1).ToArray()); return 0; }
            if (args.Length > 0 && args[0] == "cartejeu") { CarteJeuSim.Go(args.Skip(1).ToArray()); return 0; }
            if (args.Length > 0 && args[0] == "conseil") { ConseilSim.Go(args.Skip(1).ToArray()); return 0; }
            if (args.Length > 0 && args[0] == "ameliorations") return UpgradeAudit.Go(args.Skip(1).ToArray());
            if (args.Length > 0 && args[0] == "evenements") return EvenementsSim.Go(args.Skip(1).ToArray());
            if (args.Length > 0 && args[0] == "textes") return Textes.Go(args.Skip(1).ToArray());
            if (args.Length > 0 && args[0] == "minijeux") return MiniJeuxSim.Go(args.Skip(1).ToArray());
            if (args.Length > 0 && args[0] == "pages") return PagesSim.Go(args.Skip(1).ToArray());
            if (args.Length > 0 && args[0] == "notices") return Notices.Go(args.Skip(1).ToArray());
            // « comment-jouer » : les neuf petites pages de « Comment jouer » en texte simple (pour la maquette Docs/maquette-vfx/commentjouer.js)
            if (args.Length > 0 && args[0] == "comment-jouer")
            {
                var pages = Deck.Rules.Flow.ArcanaGame.CodexOf().howTo;
                Console.WriteLine("MELCHISEDEC : COMMENT JOUER\n");
                for (int i = 0; i < pages.Count; i++) Console.WriteLine((i + 1) + ". " + pages[i].title.ToUpperInvariant() + "\n" + pages[i].text + "\n");
                return 0;
            }
            // « objets » : les reliques et les fioles de la Collection, une par ligne (pour la maquette Docs/maquette-vfx/etageres.js)
            if (args.Length > 0 && args[0] == "objets")
            {
                var col = Deck.Rules.Flow.ArcanaGame.CodexOf();
                foreach (var r in col.relics.Where(r => !r.trophy)) Console.WriteLine("relique|" + r.id + "|" + r.name + "|" + r.text);
                foreach (var f in col.fioles) Console.WriteLine("fiole|" + f.id + "|" + f.name + "|" + f.text);
                return 0;
            }
            // « heros » : l'en-tête de chaque héros de la Collection (pour la maquette Docs/maquette-vfx/pageheros.js)
            if (args.Length > 0 && args[0] == "heros")
            {
                foreach (var k in Deck.Rules.Flow.ArcanaGame.CodexOf().classes)
                    Console.WriteLine(string.Join("|", k.id, k.name, k.maxHp, k.innateName, k.innateText, k.mechanic, k.mechanicText, string.Join(",", k.cards.Where(c => c.rarity == "depart").Select(c => c.id))));
                return 0;
            }
            // « anges » : les anges de la Collection, rangés comme à l'écran (pour la maquette Docs/maquette-vfx/bestiaire.js)
            if (args.Length > 0 && args[0] == "anges")
            {
                foreach (var f in Deck.Rules.Flow.ArcanaGame.CodexOf().foes)
                    Console.WriteLine(string.Join("|", f.chapter, f.id, f.name, f.hp, f.boss ? "gardien" : f.elite ? "élite" : "", f.ruleName, f.rule));
                return 0;
            }
            // « pour-tous » : les cartes sans héros (pour la maquette Docs/maquette-vfx/onglets.js)
            // les chiffres posés sur les cartes de la main (ArcanaGlance.cs) : « dégâts | Armure | carte : phrase »
            if (args.Length > 0 && args[0] == "coup-d-oeil")
            {
                var cx = Deck.Rules.Flow.ArcanaGame.CodexOf();
                foreach (var c in cx.classes.SelectMany(k => k.cards).Concat(cx.neutral).Concat(cx.boss))
                    foreach (string t in new[] { c.text, c.upText }.Where(x => !string.IsNullOrEmpty(x)))
                        Console.WriteLine(Deck.Rules.Arcana.ArcanaGlance.Damage(t).PadLeft(5) + " |" + Deck.Rules.Arcana.ArcanaGlance.Armor(t).PadLeft(4) + " | " + c.name + " : " + t.Replace("\n", " / "));
                return 0;
            }
            if (args.Length > 0 && args[0] == "pour-tous")
            {
                foreach (var k in Deck.Rules.Flow.ArcanaGame.CodexOf().neutral) Console.WriteLine(string.Join("|", k.rarity, k.id, k.name, k.cost, k.page, k.text));
                return 0;
            }
            // « lexique » : les mots du Lexique, un par ligne (pour la maquette Docs/maquette-vfx/lexique.js)
            if (args.Length > 0 && args[0] == "lexique")
            {
                foreach (var k in Deck.Rules.Flow.ArcanaGame.CodexOf().keywords) Console.WriteLine(k.id + "|" + k.name + "|" + k.text);
                return 0;
            }
            string mode = args.Length > 0 ? args[0] : "partie";
            int players = args.Length > 1 ? int.Parse(args[1]) : 4;
            int games = args.Length > 2 ? int.Parse(args[2]) : 500;
            Catalog catalog = PrototypeContent.Build();
            RunBot.UseRandomPlay = args.Length > 3 && args[3] == "hasard";
            if (mode == "combat") Combats(catalog, players, games);
            else if (mode == "traitre") Traitor(catalog, players, games);
            else Runs(catalog, players, games);
            return 0;
        }

        private static void Combats(Catalog catalog, int players, int games)
        {
            Combat sample = RunCombat(catalog, players, 1);
            Console.WriteLine("=== Combat d'exemple (graine 1, " + players + " joueur(s)) ===");
            foreach (GameEvent e in Combat.VisibleTo(sample.Log, 0)) Console.WriteLine(e);

            int wins = 0;
            int rounds = 0;
            double hpLost = 0;
            for (ulong seed = 1; seed <= (ulong)games; seed++)
            {
                Combat combat = RunCombat(catalog, players, seed);
                if (combat.Phase == Phase.Victory) wins++;
                rounds += combat.Round;
                hpLost += 1.0 - (double)combat.Heroes.Sum(h => h.Hp) / combat.Heroes.Sum(h => h.MaxHp);
            }
            Console.WriteLine();
            Console.WriteLine("=== " + games + " combats, bots au hasard, " + players + " joueur(s) ===");
            Console.WriteLine("Victoires : " + (100.0 * wins / games).ToString("0.0") + " %");
            Console.WriteLine("Tours moyens : " + ((double)rounds / games).ToString("0.0"));
            Console.WriteLine("PV perdus en moyenne : " + (100.0 * hpLost / games).ToString("0") + " %");
        }

        private static Combat RunCombat(Catalog catalog, int players, ulong seed)
        {
            var combat = new Combat(catalog, seed);
            for (int p = 0; p < players; p++) combat.AddHero(p, Classes[p]);
            combat.Start("combat_1");
            var botRng = new Rng(seed * 7919);
            while (!combat.Over && combat.Round < 50)
                foreach (Hero hero in combat.Heroes.ToList())
                    RandomBot.PlayTurn(combat, hero.PlayerId, botRng);
            return combat;
        }

        private static void Runs(Catalog catalog, int players, int games)
        {
            Run sample = PlayRun(catalog, players, 1);
            Console.WriteLine("=== Partie d'exemple (graine 1, " + players + " joueur(s)), événements publics clés ===");
            var keys = new HashSet<EventKind>
            {
                EventKind.ChapterStarted, EventKind.CombatStarted, EventKind.Victory, EventKind.Defeat, EventKind.CampRevealed,
                EventKind.Defiled, EventKind.ForgeFailed, EventKind.RunWon, EventKind.RunLost, EventKind.Downed
            };
            foreach (GameEvent e in sample.Log.Where(e => e.Visibility == Visibility.Public && keys.Contains(e.Kind))) Console.WriteLine(e);

            int wins = 0;
            var reached = new int[catalog.Chapters.Count + 1];
            long rounds = 0;
            for (ulong seed = 1; seed <= (ulong)games; seed++)
            {
                Run run = PlayRun(catalog, players, seed);
                if (run.Phase == RunPhase.Victory) wins++;
                reached[run.Phase == RunPhase.Victory ? catalog.Chapters.Count : run.ChapterIndex]++;
                rounds += run.Log.Count(e => e.Kind == EventKind.RoundStarted);
            }
            Console.WriteLine();
            Console.WriteLine("=== " + games + " parties, bots " + (RunBot.UseRandomPlay ? "au hasard" : "gloutons") + ", " + players + " joueur(s) ===");
            Console.WriteLine("Victoires : " + (100.0 * wins / games).ToString("0.0") + " %");
            for (int i = 0; i < catalog.Chapters.Count; i++)
                Console.WriteLine("Défaites au chapitre " + (i + 1) + " : " + (100.0 * reached[i] / games).ToString("0.0") + " %");
            Console.WriteLine("Tours de combat par partie : " + ((double)rounds / games).ToString("0.0"));
        }

        private static void Traitor(Catalog catalog, int players, int games)
        {
            Game sample = PlayGame(catalog, players, 3, new GameBot());
            Console.WriteLine("=== Partie d'exemple avec traître (graine 3), vue publique ===");
            var hidden = new HashSet<EventKind> { EventKind.CardDrawn, EventKind.Shuffled, EventKind.IntentSet, EventKind.PlayerEndedTurn, EventKind.RoundStarted };
            foreach (GameEvent e in sample.Run.Log.Where(e => e.Visibility == Visibility.Public && !hidden.Contains(e.Kind)
                     && (e.Kind != EventKind.Damaged && e.Kind != EventKind.Blocked && e.Kind != EventKind.CardPlayed && e.Kind != EventKind.Healed && e.Kind != EventKind.Marked)))
                Console.WriteLine(e);

            Console.WriteLine();
            Console.WriteLine("=== " + games + " parties par ligne, " + players + " joueurs, bots gloutons ===");
            Console.WriteLine("Flair des alliés | Traître gagne | Par corruption | Démasqué au 1er vote | Corruption moyenne");
            foreach (int skill in new[] { 20, 40, 60, 80 })
            {
                int traitorWins = 0, byCorruption = 0, unmaskedFirst = 0;
                long corruption = 0;
                for (ulong seed = 1; seed <= (ulong)games; seed++)
                {
                    Game g = PlayGame(catalog, players, seed, new GameBot { AllySkillPercent = skill });
                    if (g.Winner == Winner.Traitor) traitorWins++;
                    if (g.Corruption >= Game.CorruptionThreshold) byCorruption++;
                    if (g.Terms.Count > 0 && g.Terms[0].Unmasked && g.Terms[0].ToChapter == 1) unmaskedFirst++;
                    corruption += g.Corruption;
                }
                Console.WriteLine(skill.ToString().PadLeft(14) + " % | " + Pct(traitorWins, games).PadLeft(13) + " | " + Pct(byCorruption, games).PadLeft(14)
                    + " | " + Pct(unmaskedFirst, games).PadLeft(19) + " | " + ((double)corruption / games).ToString("0.0"));
            }
        }

        private static string Pct(int n, int total) => (100.0 * n / total).ToString("0") + " %";

        private static Game PlayGame(Catalog catalog, int players, ulong seed, GameBot bot)
        {
            var setups = Enumerable.Range(0, players).Select(p => new PlayerSetup { PlayerId = p, ClassId = Classes[p] });
            var game = new Game(catalog, seed, setups);
            game.Start();
            var botRng = new Rng(seed * 15485863);
            int guard = 0;
            while (!game.Run.Over && guard++ < 3000) bot.Step(game, botRng);
            return game;
        }

        private static Run PlayRun(Catalog catalog, int players, ulong seed)
        {
            var setups = Enumerable.Range(0, players).Select(p => new PlayerSetup { PlayerId = p, ClassId = Classes[p] });
            var run = new Run(catalog, seed, setups);
            run.Start();
            var botRng = new Rng(seed * 104729);
            int guard = 0;
            while (run.Phase != RunPhase.Victory && run.Phase != RunPhase.Defeat && guard++ < 2000) RunBot.Step(run, botRng);
            return run;
        }
    }
}
