using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

/// <summary>
/// La place des textes, sans ouvrir Unity : lit dans le code la boîte de chaque texte (Txt puis Place, KitButton, FairTxt…), mesure le français et
/// sa traduction avec les vraies polices, et écrit ce qui déborde ou devient trop petit alors que le français tenait.
/// Usage, depuis la racine du dépôt : dotnet run --project Docs/outils/langue -- place es
/// Avec « -- place es tout » : aussi les textes dont la boîte n'a pas pu être lue.
/// Ne voit que les textes écrits en clair dans l'appel, dans une boîte aux mesures écrites en clair : à compléter par des images du jeu.
/// </summary>
internal static class Place
{
    private const float Small = 0.72f;   // en dessous de cette part de sa taille, un mot est signalé même s'il tient
    private const string Fonts = "Unity/Assets/_Project/Art/Fonts/", LocFonts = "Unity/Assets/_Project/Resources/Loc/Polices/";

    private sealed class Item
    {
        public string At, Font = "texte";
        public List<ExpressionSyntax> Texts = new List<ExpressionSyntax>();
        public float Size, W, H, Spacing, Min, Left, Right, Top, Bottom;
        public bool Wrap, Auto, Boxed, Upper;
    }

    private static readonly Dictionary<string, ExpressionSyntax> Consts = new Dictionary<string, ExpressionSyntax>();
    private static readonly Dictionary<string, List<InvocationExpressionSyntax>> Calls = new Dictionary<string, List<InvocationExpressionSyntax>>();
    private static readonly Dictionary<string, Ttf> Loaded = new Dictionary<string, Ttf>();

    public static void Run(string lang, string scripts, Func<ExpressionSyntax, IEnumerable<string>> phrases, bool blind)
    {
        var roots = new List<(string File, SyntaxNode Root)>();
        foreach (string f in Directory.EnumerateFiles(scripts, "*.cs", SearchOption.AllDirectories).OrderBy(x => x, StringComparer.Ordinal))
        {
            string n = Path.GetFileName(f);
            if (n.Contains("Test") || f.Contains("Editor") || n.StartsWith("Greybox")) continue;
            SyntaxNode root = CSharpSyntaxTree.ParseText(File.ReadAllText(f)).GetRoot();
            roots.Add((n, root));
            foreach (var v in root.DescendantNodes().OfType<FieldDeclarationSyntax>().SelectMany(x => x.Declaration.Variables))
                if (v.Initializer != null) { Consts[n + ":" + v.Identifier.Text] = v.Initializer.Value; Consts[v.Identifier.Text] = v.Initializer.Value; }
        }
        foreach (var call in roots.SelectMany(r => r.Root.DescendantNodes().OfType<InvocationExpressionSyntax>()))
        {
            if (!Calls.TryGetValue(Name(call), out var l)) Calls[Name(call)] = l = new List<InvocationExpressionSyntax>();
            l.Add(call);
        }
        var items = new List<Item>();
        foreach (var (file, root) in roots)
            foreach (var body in root.DescendantNodes().OfType<BaseMethodDeclarationSyntax>()) Read(file, body, items);

        Deck.Rules.Loc.Load(File.ReadAllText("Unity/Assets/_Project/Resources/Loc/" + lang + ".txt"), lang, lang == "en" ? null : File.ReadAllText("Unity/Assets/_Project/Resources/Loc/en.txt"));
        Deck.Rules.Loc.SetLanguage(lang);
        int boxed = 0, bad = 0;
        var said = new HashSet<string>();
        foreach (Item it in items)
        {
            if (!it.Boxed || !(it.Size > 0f) || !(it.W > 0f))
            {
                if (blind) foreach (string x in it.Texts.SelectMany(phrases).Where(x => x.Count(char.IsLetter) > 1).Take(1)) Console.WriteLine("boîte inconnue  " + it.At + "  " + Deck.Rules.Loc.Escape(x));
                continue;
            }
            foreach (string raw in it.Texts.SelectMany(phrases).Distinct())
            {
                string fr = it.Upper ? raw.ToUpperInvariant() : raw;
                if (fr.Count(char.IsLetter) < 2) continue;
                boxed++;
                string shown = Deck.Rules.Loc.T(fr);
                float a = Room(it, fr), b = Room(it, shown);
                float least = it.Auto ? it.Min / it.Size : 1f;
                bool over = b < Math.Min(least, a) * 0.985f, small = it.Auto && b < Small && b < a * 0.9f;
                if (!over && !small || !said.Add(it.At + fr)) continue;
                bad++;
                Console.WriteLine((over ? "DÉBORDE " : "petit   ") + (b * 100f).ToString("0") + " % (français " + (Math.Min(1f, a) * 100f).ToString("0") + " %)  " + it.At + "  [" + it.W.ToString("0") + " x " + it.H.ToString("0") + ", " + it.Size.ToString("0") + (it.Auto ? " à " + it.Min.ToString("0") : "") + (it.Wrap ? ", lignes" : "") + "]  " + Deck.Rules.Loc.Escape(fr) + "  =>  " + Deck.Rules.Loc.Escape(shown));
            }
        }
        Console.WriteLine(items.Count + " textes posés par le code, " + boxed + " mesurés, " + bad + " à regarder (" + lang + ").");
    }

    // ------------------------------------------------------------------ lire le code

    /// Où sont, dans chaque fabrique de texte : la phrase, la taille, le gras, l'espacement, la boîte (x, y, w, h : place de w), la marge.
    private static Item Factory(string file, InvocationExpressionSyntax call, Dictionary<string, ExpressionSyntax> local)
    {
        string name = Name(call);
        var a = call.ArgumentList.Arguments;
        ExpressionSyntax Arg(int i, string named = null)
        {
            if (named != null) foreach (var x in a) if (x.NameColon != null && x.NameColon.Name.Identifier.Text == named) return x.Expression;
            return i >= 0 && i < a.Count && a[i].NameColon == null ? a[i].Expression : null;
        }
        float Num(ExpressionSyntax e, float other = 0f) => e == null ? other : Eval(file, e, local) ?? float.NaN;
        Item New(int text, int size, bool bold)
        {
            var it = new Item { At = file + ":" + (call.GetLocation().GetLineSpan().StartLinePosition.Line + 1), Size = Num(Arg(size)), Font = bold ? "gras" : "texte" };
            Add(it, Arg(text));
            return it;
        }
        void Box(Item it, int w) { it.W = Num(Arg(w)); it.H = Num(Arg(w + 1)); it.Boxed = !float.IsNaN(it.W) && !float.IsNaN(it.H); }
        bool True(ExpressionSyntax e, bool other) => e == null ? other : e.ToString() == "true" || e.ToString() != "false" && !(e is LiteralExpressionSyntax);
        Item r;
        switch (name)
        {
            case "Txt" when a.Count >= 4:
                r = New(1, 2, True(Arg(4, "bold"), false)); r.Spacing = Num(Arg(6, "spacing")); return r;
            case "KitButton" when a.Count >= 9:
                r = New(2, 7, true); Box(r, 5); r.Spacing = r.Size * 0.12f; r.Left = 10f; r.Right = 16f; r.Bottom = 10f; r.Auto = true; r.Min = r.Size * 0.55f; return r;
            case "FairTxt" when a.Count >= 8:
                r = New(1, 6, True(Arg(8, "bold"), true)); Box(r, 4); r.Spacing = r.Font == "gras" ? r.Size * 0.06f : 0f; r.Wrap = true; return r;
            case "FairLine" when a.Count >= 9:
                r = New(1, 6, True(Arg(8, "bold"), true)); Box(r, 4); r.Spacing = r.Font == "gras" ? r.Size * 0.06f : 0f; r.Wrap = true; return r;
            case "GridOverlayText" when a.Count == 8:
                r = New(1, 2, True(Arg(3), false)); Box(r, 6); r.Spacing = r.Font == "gras" ? 4f : 0f; r.Auto = true; r.Min = Math.Min(r.Size, 14f); return r;
            case "LobbyButton" when a.Count == 8:
                r = New(1, 99, true); r.Size = 18f; Box(r, 5); r.Spacing = 1f; r.Left = r.Right = 6f; r.Bottom = 5f; r.Auto = true; r.Min = 12f; return r;
            case "ShadowHead" when a.Count == 5:
                r = New(1, 99, true); r.Size = 18f; r.W = Num(Arg(4)); r.H = 24f; r.Boxed = !float.IsNaN(r.W); r.Spacing = 4f; return r;
            case "ShadowText" when a.Count >= 8:
                r = New(1, 2, false); Box(r, 6); r.Wrap = true; r.Auto = true; r.Min = Math.Max(11f, r.Size - 5f); return r;
            case "SceneText" when a.Count == 7:
                r = New(1, 2, false); r.Font = True(Arg(5), false) ? "titre" : "carte"; r.Auto = true; r.Min = Num(Arg(3)); r.Wrap = True(Arg(6), false); return r;
        }
        return null;
    }

    private static void Add(Item it, ExpressionSyntax e)
    {
        if (e == null) return;
        if (e is InvocationExpressionSyntax c && Name(c) == "Caps" && c.ArgumentList.Arguments.Count == 1) { it.Upper = true; e = c.ArgumentList.Arguments[0].Expression; }
        it.Texts.AddRange(Said(e, 0));
    }

    /// Les phrases d'une expression : elle-même, ou ce que reçoit la variable ou le paramètre qu'elle nomme.
    private static IEnumerable<ExpressionSyntax> Said(ExpressionSyntax e, int depth)
    {
        if (!(e is IdentifierNameSyntax id) || depth > 3) return new[] { e };
        string n = id.Identifier.Text;
        SyntaxNode body = e.Ancestors().FirstOrDefault(x => x is BaseMethodDeclarationSyntax || x is LocalFunctionStatementSyntax);
        var all = new List<ExpressionSyntax>();
        for (; body != null; body = body.Ancestors().FirstOrDefault(x => x is BaseMethodDeclarationSyntax || x is LocalFunctionStatementSyntax))
        {
            var pars = body is BaseMethodDeclarationSyntax m ? m.ParameterList : ((LocalFunctionStatementSyntax)body).ParameterList;
            int k = pars.Parameters.ToList().FindIndex(p => p.Identifier.Text == n);
            if (k >= 0)
            {
                string name = body is MethodDeclarationSyntax md ? md.Identifier.Text : body is LocalFunctionStatementSyntax lf ? lf.Identifier.Text : "";
                if (Calls.TryGetValue(name, out var calls)) all.AddRange(calls.Where(c => c.ArgumentList.Arguments.Count > k && c.ArgumentList.Arguments[k].NameColon == null).SelectMany(c => Said(c.ArgumentList.Arguments[k].Expression, depth + 1)));
                break;
            }
            all.AddRange(body.DescendantNodes().OfType<VariableDeclaratorSyntax>().Where(v => v.Identifier.Text == n && v.Initializer != null).Select(v => v.Initializer.Value));
            all.AddRange(body.DescendantNodes().OfType<AssignmentExpressionSyntax>().Where(s => s.Left.ToString() == n).Select(s => s.Right));
            if (all.Count > 0) break;
        }
        return all.Count > 0 ? all : new List<ExpressionSyntax> { e };
    }

    private static void Read(string file, SyntaxNode body, List<Item> items)
    {
        var local = new Dictionary<string, ExpressionSyntax>();
        var texts = new Dictionary<string, Item>();
        var boxes = new Dictionary<string, (float W, float H)>();   // les images posées, pour un texte étiré dans l'une d'elles
        var parent = new Dictionary<Item, string>();
        foreach (SyntaxNode n in body.DescendantNodes())
        {
            if (n is VariableDeclaratorSyntax v && v.Initializer != null) local[v.Identifier.Text] = v.Initializer.Value;
            if (n is InvocationExpressionSyntax call)
            {
                string name = Name(call);
                var a = call.ArgumentList.Arguments;
                Item it = Factory(file, call, local);
                if (it != null)
                {
                    items.Add(it);
                    if (a.Count > 0) parent[it] = Regex.Match(a[0].ToString(), @"^\w+").Value;
                    string var0 = Holder(call);
                    if (var0 != null) texts[var0] = it;
                    continue;
                }
                if (a.Count == 5 && (name == "Place" || name == "PlaceTL" || name == "Local" || name == "N" || name == "HtAt"))
                {
                    string who = Regex.Match(a[0].ToString(), @"^\w+").Value;
                    float? w = Eval(file, a[3].Expression, local), h = Eval(file, a[4].Expression, local);
                    if (w == null || h == null) { if (texts.TryGetValue(who, out Item lost)) lost.Boxed = false; continue; }
                    if (texts.TryGetValue(who, out Item t)) { t.W = w.Value; t.H = h.Value; t.Boxed = true; } else boxes[who] = (w.Value, h.Value);
                }
                else if ((name == "FairBox" || name == "ToyPiece") && a.Count >= 6)
                {
                    int k = name == "FairBox" ? 3 : 4;
                    float? w = Eval(file, a[k].Expression, local), h = Eval(file, a[k + 1].Expression, local);
                    string who = Holder(call);
                    if (who != null && w != null && h != null) boxes[who] = (w.Value, h.Value);
                }
                else if (name == "Stretch" && a.Count >= 1 && texts.TryGetValue(Regex.Match(a[0].ToString(), @"^\w+").Value, out Item s) && parent.TryGetValue(s, out string p) && boxes.TryGetValue(p, out var b))
                { s.W = b.W; s.H = b.H; s.Boxed = true; }
                else if (name == "Gothic" && a.Count == 2)
                {
                    Item g = a[0].Expression is InvocationExpressionSyntax inner ? items.LastOrDefault(i => i.At == file + ":" + (inner.GetLocation().GetLineSpan().StartLinePosition.Line + 1)) : texts.TryGetValue(a[0].ToString(), out Item x) ? x : null;
                    if (g != null) { g.Font = "titre"; g.Spacing = 0f; }
                }
                else if (name == "LiveFit" && a.Count >= 2)
                {
                    Item g = a[0].Expression is InvocationExpressionSyntax ? null : texts.TryGetValue(a[0].ToString(), out Item x) ? x : null;
                    if (g != null) Fit(g, Eval(file, a[1].Expression, local) ?? 10f, a.Count > 2 && a[2].ToString().EndsWith("true"));
                }
            }
            if (n is AssignmentExpressionSyntax set && set.Left is MemberAccessExpressionSyntax m && texts.TryGetValue(m.Expression.ToString().Replace(".rectTransform", ""), out Item q))
            {
                string field = m.Name.Identifier.Text, val = set.Right.ToString();
                float? num = Eval(file, set.Right, local);
                if (field == "enableAutoSizing") q.Auto = val == "true";
                else if (field == "fontSizeMin" && num != null) q.Min = num.Value;
                else if ((field == "fontSizeMax" || field == "fontSize") && num != null) q.Size = num.Value;
                else if (field == "characterSpacing" && num != null) q.Spacing = num.Value;
                else if (field == "textWrappingMode") q.Wrap = val.EndsWith(".Normal");
                else if (field == "font" && val.Contains("itle")) q.Font = "titre";
                else if (field == "font" && val.Contains("cardText")) q.Font = val.Contains("Bold") ? "carte_gras" : "carte";
                else if (field == "text") Add(q, set.Right);
                else if (field == "sizeDelta") q.Boxed = false;
                else if (field == "margin" && set.Right is ObjectCreationExpressionSyntax o && o.ArgumentList != null && o.ArgumentList.Arguments.Count == 4)
                {
                    var k = o.ArgumentList.Arguments.Select(x => Eval(file, x.Expression, local) ?? 0f).ToArray();
                    q.Left = k[0]; q.Top = k[1]; q.Right = k[2]; q.Bottom = k[3];
                }
            }
        }
        // « LiveFit(FairTxt(…), 13f, true) » : l'enveloppe est lue avant le texte qu'elle contient
        foreach (var call in body.DescendantNodes().OfType<InvocationExpressionSyntax>().Where(c => Name(c) == "LiveFit" && c.ArgumentList.Arguments.Count >= 2 && c.ArgumentList.Arguments[0].Expression is InvocationExpressionSyntax))
        {
            var a = call.ArgumentList.Arguments;
            var inner = (InvocationExpressionSyntax)a[0].Expression;
            Item twin = Factory(file, inner, local);
            if (twin == null || twin.Texts.Count == 0) continue;
            foreach (Item it in items.Where(i => i.At == twin.At && i.Texts.Count > 0 && i.Texts[0].Span == twin.Texts[0].Span)) Fit(it, Eval(file, a[1].Expression, local) ?? 10f, a.Count > 2 && a[2].ToString().EndsWith("true"));
        }
    }

    private static void Fit(Item it, float min, bool oneLine) { it.Auto = true; it.Min = min; if (oneLine) it.Wrap = false; }

    /// La variable qui reçoit le résultat d'un appel, même à travers LiveFit ou Gothic.
    private static string Holder(SyntaxNode call)
    {
        SyntaxNode p = call.Parent;
        while (p is ArgumentSyntax || p is ArgumentListSyntax || p is InvocationExpressionSyntax || p is ParenthesizedExpressionSyntax) p = p.Parent;
        if (p is EqualsValueClauseSyntax && p.Parent is VariableDeclaratorSyntax d) return d.Identifier.Text;
        if (p is AssignmentExpressionSyntax s) return s.Left.ToString();
        return null;
    }

    private static string Name(InvocationExpressionSyntax c) => c.Expression is IdentifierNameSyntax i ? i.Identifier.Text : c.Expression is MemberAccessExpressionSyntax m ? m.Name.Identifier.Text : "";

    private static float? Eval(string file, ExpressionSyntax e, Dictionary<string, ExpressionSyntax> local, int depth = 0)
    {
        if (e == null || depth > 12) return null;
        float? Sub(ExpressionSyntax x) => Eval(file, x, local, depth + 1);
        switch (e)
        {
            case ParenthesizedExpressionSyntax p: return Sub(p.Expression);
            case CastExpressionSyntax c: return Sub(c.Expression);
            case PrefixUnaryExpressionSyntax u when u.IsKind(SyntaxKind.UnaryMinusExpression): return -Sub(u.Operand);
            case LiteralExpressionSyntax l when l.IsKind(SyntaxKind.NumericLiteralExpression): return Convert.ToSingle(l.Token.Value, CultureInfo.InvariantCulture);
            case IdentifierNameSyntax i:
                if (local.TryGetValue(i.Identifier.Text, out var x)) return Sub(x);
                return Consts.TryGetValue(file + ":" + i.Identifier.Text, out x) || Consts.TryGetValue(i.Identifier.Text, out x) ? Sub(x) : null;
            case ConditionalExpressionSyntax q:
                float? yes = Sub(q.WhenTrue), no = Sub(q.WhenFalse);
                return yes == null || no == null ? yes ?? no : Math.Min(yes.Value, no.Value);
            case BinaryExpressionSyntax b:
                float? l1 = Sub(b.Left), r1 = Sub(b.Right);
                if (l1 == null || r1 == null) return null;
                if (b.IsKind(SyntaxKind.AddExpression)) return l1 + r1;
                if (b.IsKind(SyntaxKind.SubtractExpression)) return l1 - r1;
                if (b.IsKind(SyntaxKind.MultiplyExpression)) return l1 * r1;
                return b.IsKind(SyntaxKind.DivideExpression) && r1 != 0f ? l1 / r1 : null;
            case InvocationExpressionSyntax c when c.ArgumentList.Arguments.Count == 2 && (Name(c) == "Min" || Name(c) == "Max"):
                float? m1 = Sub(c.ArgumentList.Arguments[0].Expression), m2 = Sub(c.ArgumentList.Arguments[1].Expression);
                return m1 == null || m2 == null ? null : Name(c) == "Min" ? Math.Min(m1.Value, m2.Value) : Math.Max(m1.Value, m2.Value);
        }
        return null;
    }

    // ------------------------------------------------------------------ mesurer

    /// La plus grande part de sa taille à laquelle le texte tient dans sa boîte (1 : tel quel ; 0,8 : il faut le réduire d'un cinquième).
    private static float Room(Item it, string s)
    {
        s = Regex.Replace(s.Replace("\\n", "\n"), "<[^>]+>", "");
        float w = it.W - it.Left - it.Right, h = it.H - it.Top - it.Bottom;
        if (!it.Wrap)
        {
            float widest = s.Split('\n').Max(x => Width(it, x, it.Size));
            return widest <= 0f ? 1f : Math.Min(1f, w / widest);
        }
        for (float k = 1f; k > 0.3f; k -= 0.02f) if (Fits(it, s, w, h, it.Size * k)) return k;
        return 0.3f;
    }

    private static bool Fits(Item it, string s, float w, float h, float size)
    {
        int lines = 0;
        bool cjk = s.Any(c => c >= 0x4e00 && c <= 0x9fff);
        foreach (string para in s.Split('\n'))
        {
            lines++;
            float x = 0f;
            foreach (string word in cjk ? para.Select(c => c.ToString()) : Regex.Split(para, "(?<= )"))
            {
                float ww = Width(it, word.TrimEnd(), size);
                if (ww > w + 0.5f) return false;
                if (x > 0f && x + ww > w + 0.5f) { lines++; x = 0f; }
                x += Width(it, word, size);
            }
        }
        // une ligne seule peut dépasser un peu en haut et en bas ; plusieurs doivent tenir
        return lines == 1 || lines * size * 1.17f <= h + size * 0.4f;
    }

    private static float Width(Item it, string s, float size)
    {
        float sum = 0f;
        string help = it.Font == "texte" || it.Font == "gras" ? null : it.Font == "carte" ? "cyrillique" : "cyrillique_gras";
        foreach (char c in s)
        {
            float w = Font(it.Font).Advance(c);
            if (w < 0f && help != null) w = Font(help).Advance(c);
            if (w < 0f) w = Font("chinois").Advance(c);
            sum += (w < 0f ? 0.6f : w) * size + it.Spacing * size * 0.01f;
        }
        return sum;
    }

    private static Ttf Font(string name)
    {
        if (Loaded.TryGetValue(name, out Ttf f)) return f;
        string path = name == "texte" ? Fonts + "DejaVuSerif.ttf" : name == "gras" ? Fonts + "DejaVuSerif-Bold.ttf" : name == "titre" ? Fonts + "MelchisedecTitre-SemiBold.ttf"
            : name == "carte" ? Fonts + "MelchisedecTexte-Medium.ttf" : name == "carte_gras" ? Fonts + "MelchisedecTexte-Bold.ttf" : LocFonts + name + ".ttf";
        return Loaded[name] = new Ttf(File.ReadAllBytes(path));
    }

    /// La largeur de chaque lettre d'une police TrueType, en parts de la taille d'écriture.
    private sealed class Ttf
    {
        private readonly byte[] _d;
        private readonly int _hmtx, _wide;
        private readonly float _em;
        private readonly Dictionary<int, int> _glyphs = new Dictionary<int, int>();

        public Ttf(byte[] d)
        {
            _d = d;
            var at = new Dictionary<string, int>();
            for (int i = 0; i < U16(4); i++) at[Encoding.ASCII.GetString(d, 12 + i * 16, 4)] = (int)U32(12 + i * 16 + 8);
            _em = U16(at["head"] + 18); _wide = U16(at["hhea"] + 34); _hmtx = at["hmtx"];
            int cmap = at["cmap"];
            for (int i = 0; i < U16(cmap + 2); i++)
            {
                int t = cmap + (int)U32(cmap + 4 + i * 8 + 4), kind = U16(t);
                if (kind == 4) Read4(t);
                else if (kind == 12)
                    for (int g = 0; g < U32(t + 12); g++)
                    {
                        long from = U32(t + 16 + g * 12), to = U32(t + 20 + g * 12), id = U32(t + 24 + g * 12);
                        for (long c = from; c <= to && c < 0x10000; c++) _glyphs[(int)c] = (int)(id + c - from);
                    }
            }
        }

        private void Read4(int t)
        {
            int n = U16(t + 6) / 2, end = t + 14, start = end + n * 2 + 2, delta = start + n * 2, range = delta + n * 2;
            for (int i = 0; i < n; i++)
                for (int c = U16(start + i * 2); c <= U16(end + i * 2) && c < 0xffff; c++)
                {
                    int ro = U16(range + i * 2), g = ro == 0 ? c : U16(range + i * 2 + ro + (c - U16(start + i * 2)) * 2);
                    if (g != 0) g = (g + U16(delta + i * 2)) & 0xffff;
                    if (g != 0) _glyphs[c] = g;
                }
        }

        public float Advance(char c) => _glyphs.TryGetValue(c, out int g) ? U16(_hmtx + Math.Min(g, _wide - 1) * 4) / _em : -1f;
        private int U16(int i) => _d[i] << 8 | _d[i + 1];
        private long U32(int i) => (long)U16(i) << 16 | (uint)U16(i + 2);
    }
}
