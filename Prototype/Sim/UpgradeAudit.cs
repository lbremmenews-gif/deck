using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;

namespace Deck.Sim
{
    /// « ameliorations » : chaque carte à côté de sa version améliorée. Retour de Loïc du 11 décembre : « certaines cartes n'ont pas
    /// d'amélioration » (La Cloche et La Cloche+ avaient le même texte et le même coût).
    /// Une ligne par carte : ce qui se VOIT sur la carte (texte ou coût), et ce qui change VRAIMENT dans les règles.
    /// `ameliorations` : seulement les cartes à corriger. `ameliorations tout` : toutes les cartes (tableau séparé par des tabulations).
    public static class UpgradeAudit
    {
        public static int Go(string[] args)
        {
            bool all = args.Length > 0 && args[0] == "tout";
            ArcanaCatalog cat = ArcanaContent.Build();
            var k = new ArcanaCombat(cat, new Rng(1));
            int bad = 0, n = 0;
            foreach (ArcanaCard d in cat.Cards.Values.OrderBy(x => x.ClassId ?? "", StringComparer.Ordinal).ThenBy(x => x.Rarity).ThenBy(x => x.Id, StringComparer.Ordinal))
            {
                if (d.Kind == CardKind.Malediction) continue;   // une Malédiction ne s'améliore pas
                if (d.Rarity == Rarity.Jeton) continue;         // un jeton naît en combat : il n'entre jamais dans un deck, donc jamais à l'hôtel
                n++;
                UpgradeCheck r = UpgradeCheck.Of(k, d);
                bool fine = r.Seen && r.Real && r.Unsaid.Length == 0;
                if (!all && fine) continue;
                if (!fine) bad++;
                Console.WriteLine(string.Join("\t", new[]
                {
                    fine ? "ok" : !r.Seen && !r.Real ? "RIEN" : !r.Seen ? "CACHÉ" : !r.Real ? "FAUX" : "NON DIT (" + r.Unsaid + ")",
                    d.ClassId ?? "-", d.Rarity.ToString(), d.Kind.ToString(), d.Id, d.Name,
                    r.Cost + (r.UpCost != r.Cost ? " -> " + r.UpCost : ""),
                    r.Why,
                    r.Text, r.UpText, r.Gain
                }));
            }
            Console.WriteLine(n + " cartes, " + bad + " à corriger (RIEN : l'amélioration ne fait rien ; CACHÉ : elle agit mais la carte ne le dit pas ; FAUX : la carte le dit mais rien ne change).");
            return bad;
        }
    }

    /// Une carte et sa version améliorée : ce qui se voit, ce qui change.
    public sealed class UpgradeCheck
    {
        public string Text, UpText, Why;
        /// La phrase que l'hôtel écrit sous la carte améliorée (ArcanaText.UpgradeGain).
        public string Gain = "";
        /// Ce que la carte améliorée fait de plus sans l'écrire (vide : tout est écrit).
        public string Unsaid = "";
        public int Cost, UpCost;
        /// La carte améliorée ne se lit pas comme l'autre (texte ou coût).
        public bool Seen;
        /// Les règles la jouent autrement (coût, montants, pouvoir, Mue retirée, X, piquants de main).
        public bool Real;

        public static UpgradeCheck Of(ArcanaCombat k, ArcanaCard d)
        {
            var a = new CardInst { Def = d };
            var b = new CardInst { Def = d, Up = true };
            var r = new UpgradeCheck
            {
                Text = ArcanaText.Describe(k, null, a), UpText = ArcanaText.Describe(k, null, b), Gain = ArcanaText.UpgradeGain(k, a),
                Cost = d.CostX ? -1 : ArcanaCombat.PrintedCost(a), UpCost = d.CostX ? -1 : ArcanaCombat.PrintedCost(b)
            };
            var why = new List<string>();
            if (r.UpCost != r.Cost) why.Add("coût");
            var unsaid = new List<string>();
            for (int i = 0; i < d.Effects.Count; i++)
            {
                Fx fx = d.Effects[i];
                if (k.Value(b, fx) == k.Value(a, fx)) continue;
                why.Add(fx.Op + " " + k.Value(a, fx) + ">" + k.Value(b, fx));
                // Le montant monte, mais le texte ne porte pas son repère {i} : la carte améliorée fait plus que ce qu'elle dit.
                bool shownByP = d.Kind == CardKind.Pouvoir && (d.Text ?? "").Contains("{p}") && d.PassiveValue == fx.Amount;
                // « En Ombre : frappe deux fois » : le second coup reprend le chiffre déjà écrit.
                int at = i;
                bool twice = (d.Text ?? "").Contains("deux fois") && Enumerable.Range(0, at).Any(j => d.Effects[j].Op == fx.Op && d.Effects[j].Amount == fx.Amount && d.Text.Contains("{" + j + "}"));
                if (!(d.Text ?? "").Contains("{" + i + "}") && !shownByP && !twice) unsaid.Add(fx.Op + " " + k.Value(a, fx) + ">" + k.Value(b, fx));
            }
            // Un Pouvoir sans passif écrit son montant avec {p} : le chiffre écrit doit être celui de l'effet.
            if (d.Kind == CardKind.Pouvoir && (d.Text ?? "").Contains("{p}") && d.Passive == PassiveKind.None && !d.UpCost)
                foreach (Fx fx in d.Effects.Where(f => f.Amount == d.PassiveValue))
                    if (k.Value(b, fx) != d.PassiveValue + Math.Max(1, d.PassiveValue / 2)) unsaid.Add("{p} écrit " + (d.PassiveValue + Math.Max(1, d.PassiveValue / 2)) + ", joué " + k.Value(b, fx));
            r.Unsaid = string.Join(", ", unsaid);
            if (d.Kind == CardKind.Pouvoir && d.Passive != PassiveKind.None && !d.UpCost) why.Add("pouvoir " + d.PassiveValue + ">" + (d.PassiveValue + Math.Max(1, d.PassiveValue / 2)));
            if (d.Exhaust && d.UpKeep) why.Add("plus de Mue");
            if (d.CostX) why.Add("X+1");
            if (d.HandThorns > 0) why.Add("piquants de main");
            r.Why = string.Join(", ", why);
            r.Real = why.Count > 0;
            r.Seen = r.UpText != r.Text || r.UpCost != r.Cost;
            return r;
        }
    }
}
