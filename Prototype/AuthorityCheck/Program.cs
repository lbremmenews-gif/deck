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
            Console.WriteLine("OK : " + games + " parties jouées par l'hôte Unity. La table gagne " + table + ", combat final atteint " + finals + ". Répliques du Lecteur : " + spoken + ", moments de ressenti : " + thrills + ".");
            return 0;
        }

        private static int Fail(string why) { Console.Error.WriteLine("ÉCHEC : " + why); return 1; }
    }
}
