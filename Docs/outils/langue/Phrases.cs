using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

/// <summary>
/// Relève toutes les phrases du jeu telles qu'elles seront affichées : « "Tu as " + n + " PV" » devient « Tu as {0} PV ».
/// Les choix « n > 1 ? "s" : "" » donnent une phrase par cas.
/// Usage, depuis la racine du dépôt : dotnet run --project Docs/outils/langue
/// Avec « -- place es » : les textes qui n'ont pas la place (Place.cs). Avec « -- relire textes.txt dossier » : ce que le jeu affiche (Relire.cs).
/// Écrit les phrases françaises qui n'ont pas encore d'anglais dans Resources/Loc/en.txt (rien : tout est traduit).
/// Les noms d'objets, journaux et descriptions de dessins, jamais lus par un joueur, sont dans Docs/anglais/pas-affiches.txt ;
/// « -- tout » les ajoute d'office à ce fichier (à ne faire qu'après avoir relu la liste).
/// </summary>
internal static class Phrases
{
    private sealed class Part { public string Lit; }   // Lit nul : morceau variable
    private const int MaxCases = 48;

    private static void Main(string[] a)
    {
        string lang = a.FirstOrDefault(x => x.Length == 2) ?? "en";   // « es », « it », « de », « ru », « zh » : une autre table que l'anglaise
        const string Scripts = "Unity/Assets/_Project/Scripts", Hidden = "Docs/anglais/pas-affiches.txt";
        if (!Directory.Exists(Scripts)) { Console.WriteLine("À lancer depuis la racine du dépôt."); return; }
        if (a.Length == 3 && a[0] == "relire") { Relire.Run(a[1], a[2]); return; }
        if (a.Contains("place")) { Place.Run(lang, Scripts, Samples, a.Contains("tout")); return; }
        var seen = new Dictionary<string, (List<string> parts, string at)>();
        foreach (string f in Directory.EnumerateFiles(Scripts, "*.cs", SearchOption.AllDirectories).OrderBy(x => x, StringComparer.Ordinal))
        {
            string n = Path.GetFileName(f);
            if (n.Contains("Test") || f.Contains("Editor") || n == "ViewBot.cs" || n == "Loc.cs") continue;
            var root = CSharpSyntaxTree.ParseText(File.ReadAllText(f)).GetRoot();
            foreach (var e in root.DescendantNodes().OfType<ExpressionSyntax>())
            {
                if (!IsText(e) || InsideText(e)) continue;
                foreach (var v in Cases(e))
                {
                    var m = Merge(v);
                    int hole = 0;
                    var b = new StringBuilder();
                    var parts = new List<string>();
                    foreach (var p in m) { string s = p.Lit ?? "{" + hole++ + "}"; b.Append(s); parts.Add(p.Lit ?? "\u0001"); }
                    string key = b.ToString();
                    if (!Letters(m)) continue;
                    var raw = v.Where(p => p.Lit != "").Select(p => p.Lit ?? "\u0001").ToList();
                    if (!seen.ContainsKey(key)) seen[key] = (raw, Path.GetFileName(f) + ":" + (e.GetLocation().GetLineSpan().StartLinePosition.Line + 1));
                }
            }
        }
        Deck.Rules.Loc.Load(File.ReadAllText("Unity/Assets/_Project/Resources/Loc/" + lang + ".txt"), lang);
        var hidden = new HashSet<string>(File.Exists(Hidden) ? File.ReadAllLines(Hidden) : new string[0]);
        var missing = new List<(string At, string Fr)>();
        foreach (var k in seen)
        {
            string fr = Deck.Rules.Loc.Escape(k.Key);
            if (hidden.Contains(fr) || !Readable(k.Key)) continue;
            if (Try(k.Key, "7") || Try(k.Key, "Le Rat") || Try(k.Key, "")) continue;
            missing.Add((k.Value.at, fr));
        }
        if (a.Contains("tout")) File.WriteAllLines(Hidden, hidden.Concat(missing.Select(m => m.Fr)).OrderBy(x => x, StringComparer.Ordinal));
        foreach (var m in missing) Console.WriteLine(m.At + "\t" + m.Fr);
        Console.WriteLine(seen.Count + " phrases dans le code, " + missing.Count + " sans traduction (" + lang + ").");
    }

    /// Toutes les formes d'un texte écrit en clair dans le code, un nombre dans chaque trou.
    private static IEnumerable<string> Samples(ExpressionSyntax e) => !HasText(e) ? Enumerable.Empty<string>() : Cases(e).Select(v => string.Concat(Merge(v).Select(p => p.Lit ?? "12")));

    private static bool Try(string fr, string hole) => Deck.Rules.Loc.TryT(Hole.Replace(fr, hole)) != null;

    private static readonly Regex Hole = new Regex(@"\{\w+\}"), Tag = new Regex("<[^>]+>"),
        French = new Regex(@"[àâçéèêîôùûœÀÉÈÊ«»]|\b(le|la|les|un|une|des|du|de|tu|il|elle|sur|pour|par|ton|ta|tes|vous|est|et|carte|joueur|dans)\b", RegexOptions.IgnoreCase);

    /// Un texte à lire : du français, ni journal (« [TITRE] … »), ni chemin de fichier, ni expression de recherche.
    private static bool Readable(string s)
    {
        s = Hole.Replace(Tag.Replace(s, ""), "");
        return !s.TrimStart().StartsWith("[") && !s.Contains("(?") && !s.Contains("\\") && (French.IsMatch(s) || s.Contains(' ')) && !s.Contains(".png") && !s.Contains('_');
    }

    private static bool Letters(List<Part> m) => m.Any(p => p.Lit != null && p.Lit.Count(char.IsLetter) >= 2);

    private static bool IsLit(ExpressionSyntax e) => e is LiteralExpressionSyntax l && l.IsKind(SyntaxKind.StringLiteralExpression) || e is InterpolatedStringExpressionSyntax;

    /// Une chaîne, une chaîne à trous ou une addition qui en contient une.
    private static bool IsText(ExpressionSyntax e)
    {
        if (IsLit(e)) return true;
        if (e is BinaryExpressionSyntax b && b.IsKind(SyntaxKind.AddExpression)) return Sums(b).Any(HasText);
        return false;
    }

    private static bool HasText(ExpressionSyntax e)
    {
        e = Bare(e);
        if (IsText(e)) return true;
        if (e is ConditionalExpressionSyntax c) return HasText(c.WhenTrue) || HasText(c.WhenFalse);
        return false;
    }

    private static ExpressionSyntax Bare(ExpressionSyntax e) { while (e is ParenthesizedExpressionSyntax p) e = p.Expression; return e; }

    private static List<ExpressionSyntax> Sums(ExpressionSyntax e)
    {
        var l = new List<ExpressionSyntax>();
        void Go(ExpressionSyntax x)
        {
            if (x is BinaryExpressionSyntax b && b.IsKind(SyntaxKind.AddExpression)) { Go(b.Left); l.Add(b.Right); }
            else l.Add(x);
        }
        Go(e);
        return l;
    }

    /// Ce morceau fait-il partie d'une phrase plus grande (déjà relevée) ?
    private static bool InsideText(ExpressionSyntax e)
    {
        SyntaxNode x = e, p = e.Parent;
        while (p != null)
        {
            if (p is ParenthesizedExpressionSyntax) { }
            else if (p is ConditionalExpressionSyntax c) { if (c.Condition == x) return false; }
            else if (p is InterpolationSyntax i) { return i.Expression == x; }
            else if (p is BinaryExpressionSyntax b && b.IsKind(SyntaxKind.AddExpression)) return true;
            else return false;
            x = p; p = p.Parent;
        }
        return false;
    }

    private static List<List<Part>> Cases(ExpressionSyntax e)
    {
        e = Bare(e);
        var one = new List<List<Part>>();
        if (e is LiteralExpressionSyntax l && l.IsKind(SyntaxKind.StringLiteralExpression)) { one.Add(new List<Part> { new Part { Lit = l.Token.ValueText } }); return one; }
        if (e is ConditionalExpressionSyntax c && (HasText(c.WhenTrue) || HasText(c.WhenFalse)))
        {
            one.AddRange(Cases(c.WhenTrue)); one.AddRange(Cases(c.WhenFalse));
            return one.Take(MaxCases).ToList();
        }
        if (e is InterpolatedStringExpressionSyntax s)
        {
            var acc = new List<List<Part>> { new List<Part>() };
            foreach (var part in s.Contents)
                acc = Cross(acc, part is InterpolatedStringTextSyntax t ? new List<List<Part>> { new List<Part> { new Part { Lit = t.TextToken.ValueText.Replace("{{", "{").Replace("}}", "}") } } } : Cases(((InterpolationSyntax)part).Expression));
            return acc;
        }
        if (e is BinaryExpressionSyntax b && b.IsKind(SyntaxKind.AddExpression) && IsText(b))
        {
            var acc = new List<List<Part>> { new List<Part>() };
            foreach (var x in Sums(b)) acc = Cross(acc, Cases(x));
            return acc;
        }
        one.Add(new List<Part> { new Part() });
        return one;
    }

    private static List<List<Part>> Cross(List<List<Part>> a, List<List<Part>> b)
    {
        if (a.Count * b.Count > MaxCases) b = new List<List<Part>> { new List<Part> { new Part() } };
        return (from x in a from y in b select x.Concat(y).ToList()).ToList();
    }

    /// Colle les morceaux fixes voisins ; deux trous voisins n'en font qu'un.
    private static List<Part> Merge(List<Part> v)
    {
        var r = new List<Part>();
        foreach (var p in v)
        {
            if (p.Lit == "") continue;
            if (r.Count > 0 && r[^1].Lit != null && p.Lit != null) r[^1] = new Part { Lit = r[^1].Lit + p.Lit };
            else if (r.Count > 0 && r[^1].Lit == null && p.Lit == null) continue;
            else r.Add(new Part { Lit = p.Lit });
        }
        return r;
    }
}
