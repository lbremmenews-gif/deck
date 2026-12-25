// La caméra du nuage : joue un plan (Plans.cs) image par image et enregistre ce que l'écran montre.
//   nuage <plan> [--graine 7] [--langue en] [--sortie /tmp/film/x] [--part 0/4] [--taille 1920x1080] [--ips 60 ; --ips 90 : ralenti fluide, une fois et demie plus lent] [--sans-effets] [--parle]
using System; using System.Collections; using System.Collections.Generic; using System.Diagnostics; using System.Globalization; using System.IO; using System.Linq; using System.Reflection; using SkiaSharp; using UnityEngine; using UnityEngine.InputSystem;
public static class Film
{
    public static float Ips = 60f; public static int Images, Index; public static bool Tourne; public static string Sortie = "/tmp/film/essai"; public static Dictionary<string, string> Opt = new Dictionary<string, string>(); static readonly Stopwatch peint = new Stopwatch(); public static int Peintes;
    public static string O(string k, string d = null) => Opt.TryGetValue(k, out string v) ? v : d; public static float N(string k, float d) => Opt.TryGetValue(k, out string v) ? float.Parse(v, CultureInfo.InvariantCulture) : d;
    /// <summary>Une image du jeu ; enregistrée si la caméra tourne.</summary>
    public static int De, A = int.MaxValue, Pas = 1, Tranche, Tranches = 4; public static bool Compte; public static readonly List<(int, string)> Reperes = new List<(int, string)>();
    public static void Image() { if (Tourne && Index == Bascule) Ips = lent; Moteur.Frame(1f / Ips); Images++; heure += 1.0 / Ips; Cadre.Avance(1f / Ips); if (!Tourne) return; int k = Index++; if (k == A || Fenetres != null && k >= Fenetres[^1].Item2) throw new Fini(); foreach (var c in Cadres) if (c.Item1 == k) Cadre.Coupe(c.Item2, c.Item3, c.Item4); if (Compte || k < De || Fenetres != null && !Fenetres.Any(f => k >= f.Item1 && k < f.Item2) || Entrelace > 0 && k % Entrelace != Tranche || Pas > 1 && (k % Pas != 0 || k / Pas % Tranches != Tranche)) return; Garde(Path.Combine(Sortie, k.ToString("00000") + ".jpg"), 97); }
    /// <summary>L'image du film comptée à 60 par seconde de jeu : avec --ips 90 (ralenti fluide), « @n » des partitions garde le même instant.</summary>
    public static int Ici => Bascule > 0 ? (Index <= Bascule ? Index : Bascule + (int)((Index - Bascule) * 60f / Ips + 0.001f)) : (int)(Index * 60f / Ips + 0.001f);
    public static void Ralentit(int n) { if (n < 0) return; Bascule = n; lent = Ips; Ips = 60; }
    /// <summary>--bascule n : 60 images par seconde jusqu'à l'image n (la partie suit le même cours qu'à vitesse normale), puis le ralenti de --ips.</summary>
    public static int Bascule = -1; static float lent; static double heure;
    /// <summary>Note un instant du film (pour monter à l'image près).</summary>
    public static void Repere(string nom) { Reperes.Add((Index, nom)); } public sealed class Fini : Exception { }
    public static void Garde(string f, int q = 95) { peint.Start(); SKBitmap i = Peintre.Paint(); using SKData d = Peintre.Encode(i, q); peint.Stop(); Peintes++; Directory.CreateDirectory(Path.GetDirectoryName(f)); using FileStream s = File.Create(f); d.SaveTo(s); }
    /// <summary>--cadres « 0:960/540/1,96:760/560/1.35 » : une coupe franche à l'image dite. --fenetres « 0-110,430-790 » : seulement ces morceaux. --entrelace n --tranche i : une image sur n (quatre programmes à la fois).</summary>
    public static List<(int, float, float, float)> Cadres = new List<(int, float, float, float)>(); public static (int, int)[] Fenetres; public static int Entrelace;
    public static void Montage()
    {
        foreach (string q in (O("cadres") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries)) { var z = q.Split(':', '/').Select(float.Parse).ToArray(); Cadres.Add(((int)z[0], z[1], z[2], z[3])); }
        if (O("fenetres") != null) Fenetres = O("fenetres").Split(',').Select(q => (int.Parse(q.Split('-')[0]), int.Parse(q.Split('-')[1]))).ToArray(); Entrelace = (int)N("entrelace", 0);
    }
    /// <summary>Une photo de l'instant, hors film.</summary>
    public static void Photo(string nom) { if (Compte || De > 0) return; Garde(Path.Combine(Sortie, nom + ".jpg")); Console.WriteLine("photo " + nom + " à " + Time.unscaledTime.ToString("0.00")); }
    public static void Joue(IEnumerator plan)
    {
        var pile = new Stack<IEnumerator>(); pile.Push(plan); int garde = 0;
        while (pile.Count > 0)
        {
            if (!pile.Peek().MoveNext()) { pile.Pop(); continue; } object y = pile.Peek().Current;
            switch (y) { case null: Image(); break; case float s: { int n = Mathf.RoundToInt(s * Ips); for (int i = 0; i < n; i++) Image(); break; } case int s: for (int i = 0; i < Mathf.RoundToInt(s * Ips); i++) Image(); break; case Func<bool> f: { int n = 0; while (!f() && n++ < 60 * Ips) Image(); if (n > 60 * Ips) Console.WriteLine("! attente sans fin (60 s)"); break; } case IEnumerator e: pile.Push(e); break; default: throw new Exception("plan : " + y); }
            if (++garde > 2000000) throw new Exception("plan sans fin");
        }
    }
    // ------------------------------------------------------------------ la main du joueur
    public static Vector2 Souris { get => Mouse.current.position.v; set => Mouse.current.position.v = value; }
    /// <summary>Déplace la souris en pixels d'écran (origine en haut à gauche, comme sur les captures), en courbe douce.</summary>
    public static IEnumerator Va(float x, float y, float sec, float creux = 0.06f) { Vector2 a = Souris, b = new Vector2(x, 1080 - y), n = new Vector2(-(b - a).y, (b - a).x) * creux; int k = Math.Max(1, Mathf.RoundToInt(sec * Ips)); for (int i = 1; i <= k; i++) { float t = i / (float)k; t = t * t * t * (t * (6 * t - 15) + 10); Souris = Vector2.LerpUnclamped(a, b, t) + n * Mathf.Sin(t * Mathf.PI); yield return null; } }
    static bool bas; /// <summary>Le bouton de la souris change au début de l'image suivante (sinon le jeu ne voit pas l'appui).</summary>
    static void Bouton(bool on) => bas = on; public static void Branche() => Moteur.EachFrame.Add(() => Mouse.current.leftButton.Set(bas));
    public static IEnumerator Clic() { Bouton(true); yield return null; yield return null; yield return null; Bouton(false); yield return null; }
    public static IEnumerator Prend() { Bouton(true); yield return null; } public static IEnumerator Lache() { Bouton(false); yield return null; }
    /// <summary>Pose la souris (repère des captures) et tient ou lâche le bouton, d'un coup.</summary>
    public static void Pose(Vector2 p, bool tenu) { Souris = new Vector2(p.x, 1080 - p.y); Bouton(tenu); } public static float T => (float)heure;
    public static string Bilan() => Images + " images jouées, " + Peintes + " peintes (" + (Peintes > 0 ? peint.ElapsedMilliseconds / Peintes : 0) + " ms chacune), " + Moteur.Errors + " erreurs du jeu";
}
/// <summary>Le cadrage : quel morceau de l'écran du jeu on montre, en plein cadre. Des coupes franches, et des secousses de caméra au choc.</summary>
public static class Cadre
{
    public static float X = 960, Y = 540, Zoom = 1, Angle; static float x0, y0, z0, a0, x1, y1, z1, a1, t0, t1, now, secousse, finSecousse = 1; static Func<float, float> pente; static int graine;
    /// <summary>Coupe : l'image suivante montre ce cadre (centre en pixels de l'écran du jeu, zoom).</summary>
    public static void Coupe(float x, float y, float zoom, float angle = 0) { X = x; Y = y; Zoom = zoom; Angle = angle; t1 = -1; } public static void Plein() => Coupe(960, 540, 1);
    /// <summary>Mouvement vers un cadre, en « sec » secondes.</summary>
    public static void Vers(float x, float y, float zoom, float sec, Func<float, float> courbe = null, float angle = 0) { x0 = X; y0 = Y; z0 = Zoom; a0 = Angle; x1 = x; y1 = y; z1 = zoom; a1 = angle; t0 = now; t1 = now + sec; pente = courbe ?? Sortie; } public static float Sortie(float t) => 1 - MathF.Pow(1 - t, 3); public static float Douce(float t) => t * t * (3 - 2 * t);
    public static void Secoue(float force, float sec = 0.35f) { secousse = force; finSecousse = now + sec; duree = sec; graine++; } static float duree = 1;
    public static void Avance(float dt) { now += dt; if (t1 >= t0 && t1 > 0 && now <= t1 + dt) { float t = pente(Mathf.Clamp01((now - t0) / MathF.Max(1e-4f, t1 - t0))); X = Mathf.LerpUnclamped(x0, x1, t); Y = Mathf.LerpUnclamped(y0, y1, t); Zoom = z0 * MathF.Pow(z1 / z0, t); Angle = Mathf.LerpUnclamped(a0, a1, t); } }
    /// <summary>La matrice du cadre, en pixels de l'image finie (jamais hors de l'écran du jeu).</summary>
    public static SKMatrix Matrice(int W, int H)
    {
        float k = W / 1920f, z = Zoom, sx = 0, sy = 0; if (now < finSecousse) { float q = (finSecousse - now) / duree, a = secousse * q * q; sx = (Mathf.PerlinNoise(now * 28f, graine * 7.3f) - 0.5f) * 2 * a; sy = (Mathf.PerlinNoise(graine * 3.1f, now * 28f) - 0.5f) * 2 * a; z = MathF.Max(z, 1 + 2 * a / 1080f); } if (z == 1 && Angle == 0 && sx == 0 && sy == 0) return SKMatrix.CreateScale(k, k);
        float hw = 960 / z, hh = 540 / z, cx = Math.Clamp(X + sx, hw, 1920 - hw), cy = Math.Clamp(Y + sy, hh, 1080 - hh); SKMatrix m = SKMatrix.CreateTranslation(-cx, -cy); if (Angle != 0) m = m.PostConcat(SKMatrix.CreateRotationDegrees(Angle)); return m.PostConcat(SKMatrix.CreateScale(z * k, z * k)).PostConcat(SKMatrix.CreateTranslation(W / 2f, H / 2f));
    }
}
public static class Programme
{
    public static int Main(string[] a)
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = CultureInfo.InvariantCulture; if (a.Length == 0) { foreach (MethodInfo m in typeof(Plans).GetMethods(BindingFlags.Static | BindingFlags.Public)) if (m.ReturnType == typeof(IEnumerator)) Console.WriteLine(m.Name); return 0; }
        for (int i = 1; i < a.Length; i++) if (a[i].StartsWith("--")) { bool v = i + 1 < a.Length && !a[i + 1].StartsWith("--"); Film.Opt[a[i].Substring(2)] = v ? a[++i] : "1"; }
        UnityEngine.Debug.Muet = Film.O("parle") == null; Film.Ips = Film.N("ips", 60); Film.Ralentit((int)Film.N("bascule", -1)); Film.Sortie = Film.O("sortie", "/tmp/film/" + a[0]); Film.De = (int)Film.N("de", 0); Film.Pas = (int)Film.N("pas", 1); Film.Tranche = (int)Film.N("tranche", 0); Film.Tranches = (int)Film.N("tranches", 4); Film.A = (int)Film.N("a", 1e9f); Film.Compte = Film.O("compte") != null; Film.Montage();
        string t = Film.O("taille"); if (t != null) { Peintre.W = int.Parse(t.Split('x')[0]); Peintre.H = int.Parse(t.Split('x')[1]); } if (Film.O("sans-effets") != null) Peintre.Effets = false; PlayerPrefs.SetString("langue", Film.O("langue", "fr"));
        Directory.CreateDirectory(Film.Sortie); if (Film.De == 0 && Film.Tranche == 0) SonsNotes.To = new StreamWriter(Path.Combine(Film.Sortie, "sons.tsv")) { AutoFlush = true };
        MethodInfo plan = typeof(Plans).GetMethod(a[0], BindingFlags.Static | BindingFlags.Public | BindingFlags.IgnoreCase); if (plan == null) { Console.WriteLine("plan inconnu : " + a[0]); return 2; }
        Mouse.current = new Mouse(); Mouse.current.position.v = new Vector2(1400, -160); if (Keyboard.current == null) Keyboard.current = new Keyboard(); Film.Branche();
        var w = Stopwatch.StartNew(); try { Film.Joue((IEnumerator)plan.Invoke(null, null)); } catch (Film.Fini) { } catch (Exception x) { Console.WriteLine("!! " + (x is TargetInvocationException ? x.InnerException : x)); Console.WriteLine(Film.Bilan()); return 1; }
 if (Film.De == 0 && Film.Tranche == 0) File.WriteAllLines(Path.Combine(Film.Sortie, "reperes.tsv"), Film.Reperes.Select(r => r.Item1 + "\t" + r.Item2).Append(Film.Index + "\tfin"));
        Console.WriteLine("TOTAL " + Film.Index); Console.WriteLine(Film.Bilan() + ", " + (w.ElapsedMilliseconds / 1000f).ToString("0.0") + " s"); return 0;
    }
}
