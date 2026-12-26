using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Authority;

namespace Deck.AuthorityCheck
{
    /// « impatience » : le Lecteur s'impatiente (ArcanaAuthority.Impatience). Trois joueurs jouent tout ce qu'ils peuvent, le quatrième traîne deux minutes
    /// à chaque fois qu'on l'attend. Il doit finir par l'entendre, une fois par attente (deux avec « personne ne joue »), jamais tout de suite, jamais
    /// quand on n'attend que des robots ; et la phrase arrive à toute la table.
    public static class ImpatienceCheck
    {
        public static int Go(int games)
        {
            ArcanaAuthority.GrandMapMode = true;
            var heard = new SortedDictionary<string, int>();
            int waits = 0, said = 0;
            for (int g = 0; g < games; g++)
            {
                var auth = ArcanaAuthority.NewGame((ulong)(g * 977 + 5), ArcanaAuthority.ClassIds);
                float now = 1000f, later = 0f;
                auth.Lecteur.Clock = () => now + later;
                auth.Start();
                for (int turn = 0; turn < 60 && !auth.ViewFor(0).over; turn++)
                {
                    for (int guard = 0; guard < 400; guard++)
                    {
                        bool moved = false;
                        for (int p = 1; p < auth.Players.Count; p++) { AuthorityUpdate u = auth.BotStep(p); if (u != null && u.Ok) moved = true; }
                        if (!moved) break;
                    }
                    if (auth.ViewFor(0).over) break;
                    waits++;
                    int here = 0; float first = -1f;
                    auth.Impatience(now, p => false);
                    for (float t = 0.5f; t < 120f; t += 0.5f)
                    {
                        later = t;
                        AuthorityUpdate u = auth.Impatience(now + t, p => false);
                        if (u == null) continue;
                        if (auth.Players.Any(p => u.EventsFor[p].Count != 1 || u.EventsFor[p][0].kind != "lecteur" || u.EventsFor[p][0].key != u.EventsFor[0][0].key)) return Fail("la phrase n'arrive pas à toute la table");
                        here++; if (first < 0f) first = t;
                        string key = u.EventsFor[0][0].key; key = key.Substring(0, key.LastIndexOf('_'));
                        heard[key] = heard.TryGetValue(key, out int n) ? n + 1 : 1;
                    }
                    if (first >= 0f && first < 15f) return Fail("il s'impatiente au bout de " + first + " s");
                    if (here > 2) return Fail(here + " phrases pour une seule attente");
                    said += here;
                    now += 121f; later = 0f;
                    if (auth.Players.Any(p => auth.Impatience(now, q => true) != null)) return Fail("il s'impatiente d'un robot");
                    // le quatrième joue enfin, d'un seul geste : les autres reprennent
                    AuthorityUpdate mine = auth.BotStep(0);
                    if (mine == null || !mine.Ok) now += 1f;
                }
            }
            Console.WriteLine("Attentes : " + waits + ", phrases : " + said + " (" + string.Join(", ", heard.Select(k => k.Key + " " + k.Value)) + ")");
            foreach (string k in new[] { "tour_dernier", "vote_lent" }) if (!heard.Keys.Any(h => h.StartsWith(k, StringComparison.Ordinal))) return Fail("jamais entendu : " + k);
            Console.WriteLine("OK");
            return 0;
        }

        private static int Fail(string why) { Console.Error.WriteLine("ÉCHEC : " + why); return 1; }
    }
}
