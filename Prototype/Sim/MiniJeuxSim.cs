using System;
using System.Linq;
using System.Text;
using Deck.Rules.Flow;

namespace Deck.Sim
{
    /// Les événements en mini-jeux, joués par des robots (dotnet run --project Sim -- minijeux 1000) : à quelle fréquence chaque niveau tombe,
    /// avec et sans possédé. « trace ouija 7 » écrit une partie image par image, en JSON, pour les films d'aperçu (Docs/maquette-vfx/minijeux.js).
    internal static class MiniJeuxSim
    {
        public static int Go(string[] args)
        {
            if (args.Length > 1 && args[0] == "trace") { Trace(args[1], args.Length > 2 ? ulong.Parse(args[2]) : 1UL, args.Length > 3 ? int.Parse(args[3]) : -2); return 0; }
            int n = args.Length > 0 ? int.Parse(args[0]) : 1000;
            foreach (string id in LiveGame.Ids.Where(i => args.Length < 2 || args[1].Split(',').Contains(i)))
                foreach (int seats in new[] { 4, 3 })
                    foreach (bool traitor in new[] { true, false })
                    {
                        var lv = new int[3]; double time = 0, nn = 0, m = 0;
                        for (int i = 0; i < n; i++)
                        {
                            LiveGame g = LiveGame.Make(id, seats, traitor ? i % seats : -1, (ulong)(i + 1));
                            LiveResult r = g.PlayOut();
                            lv[r.Level]++; time += g.T; nn += r.N; m += r.M;
                        }
                        Console.WriteLine($"{id,-7} à {seats} {(traitor ? "avec" : "sans")} possédé : réussi {100.0 * lv[2] / n,5:0.0} %   à moitié {100.0 * lv[1] / n,5:0.0} %   raté {100.0 * lv[0] / n,5:0.0} %   durée {time / n,4:0.0} s   n {nn / n:0.00}   m {m / n:0.0}");
                    }
            return 0;
        }

        /// 30 images par seconde ; chaque image donne la vue de chaque siège.
        private static void Trace(string id, ulong seed, int possessed)
        {
            LiveGame g = LiveGame.Make(id, 4, possessed == -2 ? (int)(seed % 4) : possessed, seed, 1, new[] { "Crapaud", "Rat", "Hibou", "Serpent" });
            var opt = new System.Text.Json.JsonSerializerOptions { IncludeFields = true };
            var sb = new StringBuilder("{\"id\":\"" + id + "\",\"possessed\":" + g.Possessed + ",\"frames\":[");
            var all = Enumerable.Range(0, 4).ToList(); bool first = true;
            while (!g.Closed)
            {
                if (!first) sb.Append(','); first = false;
                sb.Append('[').Append(string.Join(",", all.Select(p => System.Text.Json.JsonSerializer.Serialize(g.ViewFor(p), opt)))).Append(']');
                g.Step(LiveGame.StepMax, all);
            }
            Console.Write(sb.Append("]}"));
        }
    }
}
