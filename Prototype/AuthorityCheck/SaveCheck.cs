using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Deck.Authority;

namespace Deck.AuthorityCheck
{
    /// « sauvegarde » : la sauvegarde d'une partie en cours (GameJournal, ArcanaAuthority.Resume).
    /// Pour chaque partie : des robots jouent, un joueur « chahute » (demandes au hasard, acceptées ou non), la boule s'écoule parfois,
    /// et les vues sont lues n'importe quand (comme les écrans). À des moments tirés au hasard, la partie est écrite puis relue :
    /// la partie relue doit montrer exactement les mêmes vues à chacun, puis, menée de la même façon, finir exactement pareil.
    public static class SaveCheck
    {
        public static int Run(int games, bool grand)
        {
            ArcanaAuthority.GrandMapMode = grand;
            var opt = new JsonSerializerOptions { IncludeFields = true };
            string Views(ArcanaAuthority a) => string.Join("\n", a.Players.Select(p => JsonSerializer.Serialize(a.ViewFor(p), opt)));
            int resumes = 0, maxSteps = 0, maxBytes = 0, finished = 0;
            for (int g = 0; g < games; g++)
            {
                bool full = g % 2 == 0;
                string[] classes = { "rat", "crapaud", "hibou", "serpent" };
                classes = Enumerable.Range(0, 4).Select(i => classes[(i + g) % 4]).ToArray();
                var rng = new Random(9000 + g);
                var auth = ArcanaAuthority.NewGame((ulong)(g * 7919 + 13), classes, new[] { "Loïc", null, "Ami ×", null }, full);
                auth.Lecteur.Frequency = 1;
                auth.Start();
                ArcanaAuthority twin = null;   // la partie relue, menée en parallèle depuis le dernier point de sauvegarde
                int cutAt = 200 + rng.Next(600);
                for (int step = 0; step < 60000 && !auth.Over; step++)
                {
                    if (step == cutAt)
                    {
                        string text = auth.SaveText("essai");
                        if (text == null) return Fail("partie ordinaire non sauvegardable");
                        maxBytes = Math.Max(maxBytes, text.Length);
                        var j = GameJournal.Read(text, out string err);
                        if (j == null) return Fail("sauvegarde illisible : " + err);
                        twin = ArcanaAuthority.Resume(j, "essai", out err);
                        if (twin == null) return Fail("partie " + g + ", geste " + step + " : " + err);
                        if (Views(twin) != Views(auth)) return Fail("partie " + g + ", geste " + step + " : vues différentes après relecture");
                        if (ArcanaAuthority.Resume(j, "autre", out err) != null) return Fail("une autre version a relu la sauvegarde");
                        resumes++;
                        cutAt = step + 300 + rng.Next(1500);
                    }
                    int r = rng.Next(100);
                    // les deux parties reçoivent exactement les mêmes gestes
                    Action<ArcanaAuthority> act;
                    if (r < 12) { PlayerIntent w = Wild(rng, 4); act = a => a.Submit(Copy(w)); }
                    else if (r < 13) act = a => a.BallTimeout();
                    else { int seat = rng.Next(4); act = a => a.BotStep(seat); }
                    act(auth);
                    if (twin != null) act(twin);
                    if (rng.Next(10) == 0) auth.ViewFor(rng.Next(4));   // un écran qui relit sa vue : ne doit rien changer
                    maxSteps = Math.Max(maxSteps, auth.Journal.Count);
                }
                if (twin != null)
                {
                    if (Views(twin) != Views(auth)) return Fail("partie " + g + " : la partie relue a fini autrement");
                    if (twin.Fingerprint() != auth.Fingerprint()) return Fail("partie " + g + " : empreintes différentes à la fin");
                }
                if (auth.Over) finished++;
                Console.WriteLine("partie " + g + (full ? " (longue)" : " (courte)") + " : " + auth.Journal.Count + " gestes, " + (auth.Over ? "finie" : "pas finie") + ", phase " + auth.Game.Phase);
            }
            if (grand && !Live(Views)) return 1;
            Console.WriteLine("OK : " + games + " parties, " + finished + " finies, " + resumes + " sauvegardes relues à l'identique. Plus longue : " + maxSteps + " gestes, sauvegarde la plus lourde " + (maxBytes / 1024) + " Ko.");
            return 0;
        }

        /// Un événement en mini-jeu joué en temps réel par l'hôte : la sauvegarde écrite après lui se relit à l'identique, et celle qu'on écrit
        /// en plein jeu reprend le mini-jeu depuis le début.
        private static bool Live(Func<ArcanaAuthority, string> views)
        {
            // les trois premiers mini-jeux qui viennent, puis Midsommeil, qui a sa case à lui, et MAnon, dont les moutons suivent la table au combat : en les attendant, les autres se jouent d'un coup
            int seen = 0; var missing = new List<string> { "sacre", "manon" };
            for (int g = 0; g < 160 && (seen < 3 || missing.Count > 0); g++)
            {
                bool wait = seen >= 3;
                var auth = ArcanaAuthority.NewGame((ulong)(g * 31 + 5), new[] { "rat", "crapaud", "hibou", "serpent" }, null, true);
                auth.LiveRealTime = !wait; auth.Start();
                for (int step = 0; step < 60000 && !auth.Over && auth.Game.LiveNow == null; step++) { if (wait) auth.LiveRealTime = missing.Contains(auth.Game.LiveId); auth.BotStep(step % 4); }
                if (auth.Game.LiveNow == null) continue;
                string id = auth.Game.LiveId; seen++; missing.Remove(id);
                int before = auth.Journal.Count, sent = 0; float t = 0f;
                var bots = new[] { 0, 1, 2, 3 };
                while (auth.Game.LiveNow != null && t < 90f)
                {
                    auth.LiveTick(1f / 60f, bots, out bool send); t += 1f / 60f; if (send) sent++;
                    if (t > 6f && t < 6.02f)
                    {
                        var mid = ArcanaAuthority.Resume(GameJournal.Read(auth.SaveText("essai"), out _), "essai", out string e1);
                        if (mid == null || mid.Game.LiveNow == null || mid.Game.LiveNow.T > 0f) { Fail("mini-jeu en cours mal repris : " + e1); return false; }
                    }
                }
                if (auth.Journal.Count != before + 1) { Fail("le mini-jeu a écrit " + (auth.Journal.Count - before) + " gestes au lieu d'un"); return false; }
                for (int step = 0; step < (id == "manon" ? 200 : 40); step++) auth.BotStep(step % 4);
                auth.LiveRealTime = false;
                var back = ArcanaAuthority.Resume(GameJournal.Read(auth.SaveText("essai"), out _), "essai", out string err);
                if (back == null || views(back) != views(auth)) { Fail("après un mini-jeu : " + (err ?? "vues différentes")); return false; }
                Console.WriteLine("mini-jeu " + id + " en temps réel : " + t.ToString("0") + " s, " + sent + " images envoyées, sauvegarde relue");
            }
            if (seen < 3 || missing.Count > 0) { Fail("mini-jeux rencontrés en 160 parties : " + seen + ", jamais vus : " + string.Join(", ", missing)); return false; }
            return true;
        }

        /// « sauvegarde-ecrire dossier » puis « sauvegarde-lire dossier » : écrire dans un programme, relire dans un autre
        /// (comme le jeu fermé puis relancé : l'ordre interne des tables de hachage peut changer d'un lancement à l'autre).
        public static int CrossWrite(string dir, bool grand)
        {
            ArcanaAuthority.GrandMapMode = grand;
            System.IO.Directory.CreateDirectory(dir);
            var opt = new JsonSerializerOptions { IncludeFields = true };
            for (int g = 0; g < 8; g++)
            {
                var rng = new Random(500 + g);
                var auth = ArcanaAuthority.NewGame((ulong)(g * 104729 + 3), new[] { "hibou", "rat", "serpent", "crapaud" }, null, g % 2 == 0);
                auth.Start();
                int stop = 400 + rng.Next(1500);
                for (int step = 0; step < stop && !auth.Over; step++)
                {
                    if (rng.Next(100) < 10) auth.Submit(Wild(rng, 4)); else auth.BotStep(rng.Next(4));
                }
                System.IO.File.WriteAllText(System.IO.Path.Combine(dir, g + ".sav"), auth.SaveText("essai"));
                System.IO.File.WriteAllText(System.IO.Path.Combine(dir, g + ".vues"), string.Join("\n", auth.Players.Select(p => JsonSerializer.Serialize(auth.ViewFor(p), opt))));
            }
            Console.WriteLine("8 sauvegardes écrites dans " + dir);
            return 0;
        }

        public static int CrossRead(string dir)
        {
            var opt = new JsonSerializerOptions { IncludeFields = true };
            for (int g = 0; g < 8; g++)
            {
                var j = GameJournal.Read(System.IO.File.ReadAllText(System.IO.Path.Combine(dir, g + ".sav")), out string err);
                if (j == null) return Fail(err);
                var a = ArcanaAuthority.Resume(j, "essai", out err);
                if (a == null) return Fail("sauvegarde " + g + " : " + err);
                string views = string.Join("\n", a.Players.Select(p => JsonSerializer.Serialize(a.ViewFor(p), opt)));
                if (views != System.IO.File.ReadAllText(System.IO.Path.Combine(dir, g + ".vues"))) return Fail("sauvegarde " + g + " : vues différentes dans un autre lancement");
            }
            Console.WriteLine("OK : 8 sauvegardes relues à l'identique dans un autre lancement.");
            return 0;
        }

        private static PlayerIntent Copy(PlayerIntent i) => new PlayerIntent { playerId = i.playerId, kind = i.kind, a = i.a, b = i.b, c = i.c, d = i.d, s1 = i.s1, s2 = i.s2 };

        private static readonly int[] Odd = { -2, -1, 0, 1, 2, 3, 4, 5, 6, 7, 9, 12, 40, 99 };
        private static readonly string[] OddText = { "", "", "", "abc", "1,2,3,4", "5,5", "3,0,0,1", "1,2,3", "900,500,1000,520,1100,560", "é ç ü", null };

        private static PlayerIntent Wild(Random r, int players)
        {
            var i = new PlayerIntent { playerId = r.Next(players), kind = r.Next(4) == 0 ? r.Next(-1, 12) : 10 };
            bool tame = r.Next(3) > 0;
            i.a = i.kind == 10 ? r.Next(-1, 34) : tame ? r.Next(-1, 6) : Odd[r.Next(Odd.Length)];
            i.b = tame ? r.Next(-1, 8) : Odd[r.Next(Odd.Length)];
            i.c = tame ? r.Next(-1, 8) : Odd[r.Next(Odd.Length)];
            i.d = tame ? r.Next(-1, 8) : Odd[r.Next(Odd.Length)];
            i.s1 = OddText[r.Next(OddText.Length)];
            return i;
        }

        private static int Fail(string why) { Console.Error.WriteLine("ÉCHEC : " + why); return 1; }
    }
}
