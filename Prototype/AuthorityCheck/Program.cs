using System;
using System.Linq;
using Deck.Authority;

namespace Deck.AuthorityCheck
{
    /// Joue des parties entières par l'hôte Unity (ArcanaAuthority), tous sièges tenus par le robot,
    /// en passant par les mêmes vues et les mêmes intentions que les écrans. Sort en erreur au moindre blocage.
    public static class Program
    {
        public static int Main(string[] args)
        {
            int games = args.Length > 0 ? int.Parse(args[0]) : 20;
            // « indices » en deuxième argument : les épreuves, la Veillée et les dépositions sont jouées aussi (ce que fera le jeu quand leurs écrans seront là).
            if (args.Length > 1 && args[1] == "indices") ArcanaAuthority.CluesEnabled = true;
            // « conseil » : le Conseil d'après gardien est joué aussi (dans le jeu, il attend encore son écran).
            if (args.Contains("conseil")) ArcanaAuthority.CouncilScreens = true;
            // « taille » en dernier argument : mesure ce que pèse une vue envoyée à un invité (JSON compressé, comme NetCodec côté Unity).
            bool sizes = args.Length > 0 && args[args.Length - 1] == "taille";
            // « chahut » : entre deux gestes des robots, un joueur envoie n'importe quoi (mauvais moment, mauvaise cible, valeurs absurdes),
            // comme un vrai joueur qui clique partout ou un jeu d'une autre version. L'hôte doit refuser sans erreur et la partie doit finir.
            bool rowdy = args.Contains("chahut") || args.Contains("sieges");
            // « sieges » seul : les classes tournent de siège en siège, sans demandes au hasard
            int rowdyChance = args.Contains("chahut") ? 30 : 0;
            var rowdyRng = new Random(20261208);
            var faults = new System.Collections.Generic.Dictionary<string, int>();
            int rowdySent = 0, rowdyTaken = 0;
            var lastTaken = new System.Collections.Generic.List<string>();
            long sizeSum = 0; int sizeN = 0, sizeMax = 0, rawMax = 0; string sizeWhere = "";
            var jsonOpt = new System.Text.Json.JsonSerializerOptions { IncludeFields = true };
            int table = 0, finals = 0, spoken = 0, thrills = 0, councils = 0;
            for (int g = 0; g < games; g++)
            {
                bool full = g % 2 == 0;
                string[] classes = { "bouffon", "guerrier", "pretre", "mage" };
                // en chahut, les classes changent de siège d'une partie à l'autre (l'hôte n'est pas toujours le Rat)
                if (rowdy) classes = Enumerable.Range(0, 4).Select(i => classes[(i + g / 2) % 4]).ToArray();
                var auth = ArcanaAuthority.NewGame((ulong)(g + 1), classes, null, full);
                auth.Start();
                int steps = 0; bool sawFinal = false, wasCouncil = false;
                while (true)
                {
                    PlayerView v0 = auth.ViewFor(0);
                    if (v0.over) break;
                    bool inCouncil = auth.Game.Phase == Deck.Rules.Flow.FlowPhase.Council;
                    if (inCouncil && !wasCouncil) councils++;
                    wasCouncil = inCouncil;
                    bool moved = false;
                    foreach (int p in auth.Players)
                    {
                        PlayerView v = auth.ViewFor(p);
                        if (v.over) break;
                        if (!v.hasFlow || v.flow.player != p) return Fail("vue sans déroulé");
                        if (!v.isTraitor && (v.flow.secret.active || v.traitorCharges > 0 || v.powers.Count > 0)) return Fail("fuite chez un loyal");
                        if (v.flow.combat.final) sawFinal = true;
                        if (sizes && steps % 7 == 0)
                        {
                            byte[] raw = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(v, jsonOpt);
                            using var ms = new System.IO.MemoryStream();
                            using (var gz = new System.IO.Compression.GZipStream(ms, System.IO.Compression.CompressionLevel.Fastest, true)) gz.Write(raw, 0, raw.Length);
                            int z = (int)ms.Length;
                            sizeSum += z; sizeN++;
                            if (z > sizeMax) { sizeMax = z; rawMax = raw.Length; sizeWhere = "partie " + g + ", phase " + v.phase; }
                        }
                        if (rowdyChance > 0 && rowdyRng.Next(100) < rowdyChance)
                        {
                            PlayerIntent wild = Wild(rowdyRng, auth.Players.Count);
                            AuthorityUpdate w;
                            try { w = auth.Submit(wild); }
                            catch (Exception e) { return Fail("partie " + g + ", phase " + auth.ViewFor(0).phase + " : erreur non rattrapée sur " + Show(wild) + " : " + e); }
                            rowdySent++;
                            if (w.Ok) { moved = true; rowdyTaken++; lastTaken.Add(auth.ViewFor(0).phase + " : " + Show(wild)); if (lastTaken.Count > 8) lastTaken.RemoveAt(0); }
                            else if (w.Error != null && w.Error.StartsWith("Action refusée : "))
                            {
                                string key = auth.ViewFor(0).phase + " | " + Show(wild) + " | " + w.Error;
                                string kind = auth.ViewFor(0).phase + " | genre " + wild.kind + (wild.kind == 10 ? "/" + wild.a : "") + " | " + w.Error;
                                faults[kind] = faults.TryGetValue(kind, out int n) ? n + 1 : 1;
                                if (faults.Count <= 12 && faults[kind] == 1) Console.Error.WriteLine("  erreur rattrapée, partie " + g + " : " + key);
                            }
                            if (auth.ViewFor(0).over) break;
                        }
                        AuthorityUpdate u = auth.BotStep(p);
                        if (u == null) continue;
                        moved |= u.Ok;
                        if (!u.EventsFor.ContainsKey(p)) return Fail("événements manquants");
                        // le Lecteur dit la même chose à toute la table
                        string heard = string.Join("|", u.EventsFor[p].Where(l => l.kind == "lecteur").Select(l => l.key));
                        foreach (int q in auth.Players)
                            if (string.Join("|", u.EventsFor[q].Where(l => l.kind == "lecteur").Select(l => l.key)) != heard) return Fail("le Lecteur ne dit pas la même chose à tous");
                        if (u.EventsFor[p].Any(l => l.kind == "voix_off")) return Fail("occasion de voix off non filtrée");
                        spoken += u.EventsFor[p].Count(l => l.kind == "lecteur");
                        thrills += u.EventsFor[p].Count(l => l.kind == "ressenti");
                    }
                    if (!moved)
                    {
                        foreach (string l in lastTaken) Console.Error.WriteLine("  demande acceptée avant le blocage : " + l);
                        var cb = auth.ViewFor(0).flow.combat;
                        Console.Error.WriteLine("  combat " + cb.encounterId + ", tour " + cb.round + ", final " + cb.final + ", annonce " + cb.announcing + ", boss " + cb.bossPlayer);
                        foreach (var h in cb.heroes) Console.Error.WriteLine("    héros " + h.player + " " + h.classId + " pv " + h.hp + " debout " + h.alive + " fini " + h.ended + " énergie " + h.energy + " main " + h.handCount);
                        foreach (var f in cb.foes) Console.Error.WriteLine("    ange " + f.foeId + " pv " + f.hp);
                        foreach (int q in auth.Players) { var vq = auth.ViewFor(q).flow; Console.Error.WriteLine("    vue " + q + " : " + Deck.Authority.ArcanaAuthority.PhaseLabel(vq)); }
                        return Fail("partie " + g + " bloquée en phase " + auth.ViewFor(0).phase);
                    }
                    if (++steps > 200000) return Fail("partie " + g + " trop longue");
                }
                PlayerView end = auth.ViewFor(0);
                if (end.flow.over.winner == "restes") table++;
                if (sawFinal) finals++;
            }
            if (sizes && sizeN > 0) Console.WriteLine("Taille d'une vue compressée : moyenne " + (sizeSum / sizeN) + " octets, maximum " + sizeMax + " octets (" + rawMax + " avant compression ; " + sizeWhere + ").");
            if (rowdyChance > 0)
            {
                Console.WriteLine("Chahut : " + rowdySent + " demandes au hasard, " + rowdyTaken + " acceptées (elles étaient permises), " + faults.Values.Sum() + " erreurs rattrapées de " + faults.Count + " sortes.");
                foreach (var kv in faults.OrderByDescending(k => k.Value).Take(30)) Console.WriteLine("  " + kv.Value + " × " + kv.Key);
                if (faults.Count > 0) return Fail("des demandes absurdes font lever une erreur dans les règles (l'état de la partie peut en rester abîmé)");
            }
            if (ArcanaAuthority.CouncilScreens) Console.WriteLine("Conseils tenus : " + councils + ".");
            Console.WriteLine("OK : " + games + " parties jouées par l'hôte Unity. La table gagne " + table + ", combat final atteint " + finals + ". Répliques du Lecteur : " + spoken + ", moments de ressenti : " + thrills + ".");
            return 0;
        }

        private static readonly int[] Odd = { -2, -1, 0, 1, 2, 3, 4, 5, 6, 7, 9, 12, 40, 99, 1000, int.MinValue, int.MaxValue };
        private static readonly string[] OddText = { "", "", "", "abc", "1,2,3,4", "5,5", "3,0,0,1", "3,9,9,99", "-1,-1,-1,-1", "1,2,3", "900,500,1000,520,1100,560", "x,y", null };

        /// Une demande tirée au hasard : souvent une intention du déroulé (genre 10), avec des paramètres plausibles ou absurdes.
        private static PlayerIntent Wild(Random r, int players)
        {
            var i = new PlayerIntent { playerId = r.Next(20) == 0 ? r.Next(-1, players + 2) : r.Next(players), kind = r.Next(4) == 0 ? r.Next(-1, 12) : 10 };
            bool tame = r.Next(3) > 0;   // deux fois sur trois, des petites valeurs : celles qui passent les premiers contrôles
            i.a = i.kind == 10 ? r.Next(-1, 34) : tame ? r.Next(-1, 6) : Odd[r.Next(Odd.Length)];
            i.b = tame ? r.Next(-1, 8) : Odd[r.Next(Odd.Length)];
            i.c = tame ? r.Next(-1, 8) : Odd[r.Next(Odd.Length)];
            i.d = tame ? r.Next(-1, 8) : Odd[r.Next(Odd.Length)];
            i.s1 = OddText[r.Next(OddText.Length)];
            return i;
        }

        private static string Show(PlayerIntent i) => "joueur " + i.playerId + ", genre " + i.kind + ", a " + i.a + ", b " + i.b + ", c " + i.c + ", d " + i.d + ", s1 « " + i.s1 + " »";

        private static int Fail(string why) { Console.Error.WriteLine("ÉCHEC : " + why); return 1; }
    }
}
