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
            // « taille » en dernier argument : mesure ce que pèse une vue envoyée à un invité (JSON compressé, comme NetCodec côté Unity).
            bool sizes = args.Length > 0 && args[args.Length - 1] == "taille";
            long sizeSum = 0; int sizeN = 0, sizeMax = 0, rawMax = 0; string sizeWhere = "";
            var jsonOpt = new System.Text.Json.JsonSerializerOptions { IncludeFields = true };
            int table = 0, finals = 0, spoken = 0, thrills = 0;
            for (int g = 0; g < games; g++)
            {
                bool full = g % 2 == 0;
                var auth = ArcanaAuthority.NewGame((ulong)(g + 1), new[] { "bouffon", "guerrier", "pretre", "mage" }, null, full);
                auth.Start();
                int steps = 0; bool sawFinal = false;
                while (true)
                {
                    PlayerView v0 = auth.ViewFor(0);
                    if (v0.over) break;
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
                    if (!moved) return Fail("partie " + g + " bloquée en phase " + auth.ViewFor(0).phase);
                    if (++steps > 200000) return Fail("partie " + g + " trop longue");
                }
                PlayerView end = auth.ViewFor(0);
                if (end.flow.over.winner == "restes") table++;
                if (sawFinal) finals++;
            }
            if (sizes && sizeN > 0) Console.WriteLine("Taille d'une vue compressée : moyenne " + (sizeSum / sizeN) + " octets, maximum " + sizeMax + " octets (" + rawMax + " avant compression ; " + sizeWhere + ").");
            Console.WriteLine("OK : " + games + " parties jouées par l'hôte Unity. La table gagne " + table + ", combat final atteint " + finals + ". Répliques du Lecteur : " + spoken + ", moments de ressenti : " + thrills + ".");
            return 0;
        }

        private static int Fail(string why) { Console.Error.WriteLine("ÉCHEC : " + why); return 1; }
    }
}
