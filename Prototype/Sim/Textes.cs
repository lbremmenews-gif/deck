using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;

namespace Deck.Sim
{
    /// « textes » : tout ce qu'un joueur lit dans un événement (récit, règle, choix, résultats), tel que le jeu l'affiche
    /// sur la grande carte (les trois yeux), avec la longueur de chaque phrase. Retour des bêta-testeurs du 18 décembre :
    /// « trop de texte, surtout dans les événements ». Les plafonds sont tenus par TextesCourtsTests.
    public static class Textes
    {
        public static int Go(string[] args)
        {
            // « textes cartes » : les cartes, reliques et fioles aux phrases les plus longues (pour repérer celles à resserrer)
            if (args.Length > 0 && args[0] == "cartes")
            {
                ArcanaCatalog c = ArcanaContent.Build();
                var rows = c.Cards.Values.Select(x => ("carte " + x.ClassId, x.Name, x.Text ?? ""))
                    .Concat(c.Relics.Values.Select(x => ("relique", x.Name, x.Text ?? "")))
                    .Concat(c.Fioles.Values.Select(x => ("fiole", x.Name, x.Text ?? "")))
                    .Concat(c.BossCards.Values.Select(x => ("melchisédech", x.Name, x.Text ?? ""))).ToList();
                Console.WriteLine(rows.Count + " textes, " + rows.Sum(r => r.Item3.Length) + " caractères, moyenne " + (rows.Sum(r => r.Item3.Length) / rows.Count) + ".");
                foreach (var r in rows.OrderByDescending(r => r.Item3.Length).Take(args.Length > 1 ? int.Parse(args[1]) : 40))
                    Console.WriteLine("[" + r.Item3.Length + "] " + r.Item1 + " « " + r.Item2 + " » : " + r.Item3);
                return 0;
            }
            var g = new ArcanaGame(ArcanaContent.Build(), 1, FlowOptions.GrandMap());
            foreach (string c in new[] { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent }) g.AddPlayer(c);
            g.Start();
            int total = 0;
            foreach (VoteEvent e in g.Cat.Events.Values)
            {
                Console.WriteLine("=== " + e.Id + " : " + e.Name);
                total += Line("récit", e.Text) + Line("règle", e.Rules);
                foreach (VoteOption o in All(e)) total += Line("  « " + o.Label + " »", o.Text) + Line("    →", o.Result);
                total += Line("au loyal", e.WhisperLoyal) + Line("au possédé", e.WhisperPossessed);
            }
            Console.WriteLine("\nTotal : " + total + " caractères pour " + g.Cat.Events.Count + " événements.");
            return 0;
        }

        public static IEnumerable<VoteOption> All(VoteEvent e) =>
            e.Options.Concat(e.Tiers).Concat(new[] { e.Extra, e.Spoiled, e.Success, e.Failure }).Where(o => o != null);

        private static int Line(string what, string s)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            Console.WriteLine(what + " [" + s.Length + "] " + s);
            return s.Length;
        }
    }
}
