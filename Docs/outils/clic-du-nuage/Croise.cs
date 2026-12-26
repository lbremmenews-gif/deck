// Les textes qui se touchent, trouvés tout seuls. Six fois par seconde, chaque ligne écrite à l'écran est mesurée là où elle est peinte ; deux lignes de deux
// textes différents, visibles toutes les deux, ne doivent pas se croiser. S'ajoute à n'importe quel essai (clic.sh, seul.sh, menu.sh, joueur.sh) avec --croise 1.
//   [CROISE] n° 3 à 41.2 s, touchent : « Garde 12 » et « FORGE 4 » (38 x 9 points) ; <où sont ces textes dans l'interface>      + une photo, croise_3.jpg, les deux lignes encadrées
// Quatre sortes : « touchent » (deux textes l'un sur l'autre), « dépasse » (un texte coupé par le bord de l'écran), « sort du cadre » (un mot plus long que le petit
// papier, le bouton ou le tampon peint sous lui), « caché » (une image pose un bord sur un texte ; seulement avec --croise tout).
// Ce qui ne dure pas ne compte pas : un nombre qui saute, une page qui glisse. Avec --croise vite, un cinquième de ce temps suffit : l'essai des menus passe
// chaque écran en une demi-seconde.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using SkiaSharp;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class Croise
{
    private sealed class Mot { public TMP_Text t; public string dit; public SKRect boite; public int ordre; public bool[] vu; public int vus; }
    private sealed class Fond { public Graphic g; public SKMatrix retour; public Rect r; public SKRect boite, tout; public int ordre; public float alpha; }
    private sealed class Suivi { public float depuis, vu; public bool dit; }

    private const int Points = 7;
    private static readonly List<Mot> mots = new List<Mot>(); private static readonly List<Fond> fonds = new List<Fond>();
    private static readonly Dictionary<string, Suivi> suivis = new Dictionary<string, Suivi>();
    private static readonly Dictionary<int, SKBitmap> pochoirs = new Dictionary<int, SKBitmap>();
    private static int ordre, image; public static int Trouves; private static bool sortes, vite;

    /// <summary>À appeler par chaque essai, une fois ses gestes branchés.</summary>
    public static void Branche() { if (Film.O("croise") != null) { sortes = Film.O("croise") == "tout"; vite = Film.O("croise") == "vite"; Moteur.EachFrame.Add(Passe); } }
    public static void Bilan() { if (Film.O("croise") != null) Console.WriteLine("[CROISE] fin : " + Trouves + " endroit(s) à regarder"); }

    private static void Passe()
    {
        if (++image % 10 != 0) return;
        mots.Clear(); fonds.Clear(); ordre = 0;
        foreach (Canvas v in Moteur.All<Canvas>(false).Where(v => v.isRootCanvas).OrderBy(v => v.sortingOrder).ToArray())
            Visite(v.transform, new SKMatrix(1, 0, 0, 0, -1, 1080, 0, 0, 1), 1f, new SKRect(0, 0, 1920, 1080));
        foreach (Mot m in mots) Regarde(m);
        float t = Time.unscaledTime;
        for (int i = 0; i < mots.Count; i++)
        {
            Mot a = mots[i]; if (a.vus == 0) continue;
            if (a.vus >= Points - 1) { Bord(a, t); Cadre(a, t); }
            for (int j = i + 1; j < mots.Count; j++)
            {
                Mot b = mots[j]; if (b.vus == 0 || ReferenceEquals(a.t, b.t) || a.dit == b.dit) continue;
                SKRect q = SKRect.Intersect(a.boite, b.boite); if (q.Width < 5f || q.Height < 4f || !Ensemble(a, b, q)) continue;
                Note("touchent", a, b, q, t, 0.8f);
            }
        }
        foreach (string k in suivis.Where(s => t - s.Value.vu > 0.6f && !s.Value.dit).Select(s => s.Key).ToArray()) suivis.Remove(k);
    }

    /// <summary>Le même chemin que le peintre (Peintre.Walk) : même ordre, mêmes transparences, mêmes découpes.</summary>
    private static void Visite(Transform t, SKMatrix haut, float alpha, SKRect coupe)
    {
        if (!t.gameObject.activeSelf) return; Vector3 sc = t.localScale; if (sc.x == 0f || sc.y == 0f) return;
        Canvas cv = null; CanvasGroup g = null; Graphic me = null; bool masque = false; CanvasRenderer cr = null;
        foreach (Component p in t.gameObject.GetComponents<Component>())
            switch (p) { case Graphic x: me = x; break; case CanvasGroup x: g = x; break; case Mask x: masque |= x.enabled; break; case RectMask2D x: masque |= x.enabled; break; case CanvasRenderer x: cr = x; break; case Canvas x: cv = x; break; }
        if (cv is object && !cv.enabled) return; if (g is object && g.enabled) alpha = g.ignoreParentGroups ? g.alpha : alpha * g.alpha; if (alpha <= 0.05f) return;
        Plat l = t.Local; SKMatrix m = haut.PreConcat(new SKMatrix(l.a, l.c, l.x, l.b, l.d, l.y, 0, 0, 1));
        if (me is object && me.enabled) Prend(me, m, (cr is object ? alpha * cr.alpha : alpha) * me.Fade, coupe);
        if (t.childCount == 0) return;
        if (masque && t is RectTransform rt) { Rect r = rt.rect; SKRect q = SKRect.Intersect(coupe, m.MapRect(new SKRect(r.x, r.y, r.xMax, r.yMax))); if (q.IsEmpty) return; coupe = q; }
        for (int i = 0; i < t.childCount; i++) Visite(t.GetChild(i), m, alpha, coupe);
    }

    private static void Prend(Graphic g, SKMatrix m, float alpha, SKRect coupe)
    {
        ordre++; Rect r = g.rectTransform.rect;
        if (g is TMP_Text t)
        {
            if (t.color.a * alpha < 0.45f || string.IsNullOrWhiteSpace(t.Ecrit) || t.maxVisibleCharacters <= 0) return;
            if (Math.Abs(m.SkewY) > 0.2f * Math.Abs(m.ScaleX)) return;   // un texte penché : sa boîte droite serait trop grande
            bool entier = coupe.Left <= 0 && coupe.Top <= 0 && coupe.Right >= 1920 && coupe.Bottom >= 1080;   // sinon une liste qui défile : ce qui passe sous son bord ne se voit pas
            foreach ((SKRect q, string dit) in t.Boites())
            {
                SKRect e = m.MapRect(q), c = SKRect.Intersect(e, coupe); if (e.Width < 6f || e.Height < 5f) continue;
                if (entier ? !Touche(e) : c.IsEmpty || c.Width * c.Height < 0.5f * e.Width * e.Height) continue; mots.Add(new Mot { t = t, dit = dit, boite = entier ? e : c, ordre = ordre });
            }
            return;
        }
        float a = g.color.a * alpha; if (a < 0.8f || r.width < 4f || r.height < 4f) return;
        Material mat = g.material; string nuancier = mat != null && mat.shader != null ? mat.shader.name : ""; if (nuancier.Contains("Vfx") || nuancier.Contains("Possession")) return;
        if (!m.TryInvert(out SKMatrix retour)) return; SKRect tout = m.MapRect(new SKRect(r.x, r.y, r.xMax, r.yMax)), b = SKRect.Intersect(coupe, tout); if (b.IsEmpty) return;
        fonds.Add(new Fond { g = g, retour = retour, r = r, boite = b, tout = tout, ordre = ordre, alpha = a });
    }
    private static bool Touche(SKRect e) => e.Left < 1920 && e.Right > 0 && e.Top < 1080 && e.Bottom > 0;

    /// <summary>Où ce texte se voit : sept points le long de la ligne, chacun couvert ou non par une image peinte après.</summary>
    private static void Regarde(Mot m)
    {
        m.vu = new bool[Points]; Fond coupable = null; float y = m.boite.MidY;
        for (int i = 0; i < Points; i++)
        {
            float x = m.boite.Left + m.boite.Width * (i + 0.5f) / Points; if (x < 0 || x > 1920 || y < 0 || y > 1080) continue; m.vu[i] = true;
            for (int k = fonds.Count - 1; k >= 0 && fonds[k].ordre > m.ordre; k--) if (Couvre(fonds[k], x, y)) { m.vu[i] = false; coupable = fonds[k]; break; }
            if (m.vu[i]) m.vus++;
        }
        if (sortes && m.vus >= 2 && m.vus <= Points - 2 && coupable != null && coupable.boite.Width * coupable.boite.Height < 0.3f * 1920 * 1080)
            Note("caché", m, null, SKRect.Intersect(m.boite, coupable.boite), Time.unscaledTime, 1.5f, Chemin(coupable.g.transform));
    }
    private static bool Couvre(Fond f, float x, float y)
    {
        if (!f.boite.Contains(x, y)) return false; SKPoint p = f.retour.MapPoint(x, y); float u = (p.X - f.r.x) / f.r.width, v = (p.Y - f.r.y) / f.r.height; if (u < 0 || u > 1 || v < 0 || v > 1) return false;
        return f.alpha * Opaque(f.g, u, v) > 0.75f;
    }
    /// <summary>L'image est-elle pleine à cet endroit ? Une feuille aux bords déchirés, un cadre vide au milieu : on relit une vignette de 64 points de côté.</summary>
    private static float Opaque(Graphic g, float u, float v)
    {
        Texture tx; Rect uv = new Rect(0, 0, 1, 1);
        if (g is RawImage ri) { tx = ri.texture; uv = ri.uvRect; }
        else if (g is Image im)
        {
            if (im.sprite == null) return 1f; tx = im.sprite.texture; Rect s = im.sprite.rect; uv = new Rect(s.x / tx.width, s.y / tx.height, s.width / tx.width, s.height / tx.height);
            if (im.type == Image.Type.Filled) { float k = im.fillAmount; if (im.fillMethod == Image.FillMethod.Horizontal && (im.fillOrigin == 0 ? u > k : u < 1 - k)) return 0f; }
            if (im.type == Image.Type.Sliced || im.type == Image.Type.Tiled) { Rect r = g.rectTransform.rect; Vector4 b = im.sprite.border; float px = u * r.width, py = v * r.height; u = px < b.x ? px / s.width : r.width - px < b.z ? 1 - (r.width - px) / s.width : 0.5f; v = py < b.y ? py / s.height : r.height - py < b.w ? 1 - (r.height - py) / s.height : 0.5f; }
        }
        else return 0f;
        if (tx == null || ReferenceEquals(tx, Texture2D.whiteTexture)) return 1f;
        if (g.material != null && g.material.shader != null && g.material.shader.name.Contains("CardInk")) return u > 0.06f && u < 0.94f && v > 0.05f && v < 0.95f ? 1f : 0f;   // une carte animée : la planche tient toutes ses images
        if (!pochoirs.TryGetValue(tx.GetInstanceID(), out SKBitmap p))
        {
            if (pochoirs.Count > 600) { foreach (SKBitmap x in pochoirs.Values) x?.Dispose(); pochoirs.Clear(); }
            SKImage i = tx.Picture; if (i == null) return 0f; p = new SKBitmap(new SKImageInfo(64, 64, SKColorType.Rgba8888, SKAlphaType.Unpremul)); using (SKPixmap pm = p.PeekPixels()) i.ScalePixels(pm, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear)); pochoirs[tx.GetInstanceID()] = p;
        }
        float U = uv.x + uv.width * u, V = uv.y + uv.height * v; U -= MathF.Floor(U); V -= MathF.Floor(V);
        return p.GetPixel(Math.Clamp((int)(U * 64), 0, 63), Math.Clamp((int)((1f - V) * 64), 0, 63)).Alpha / 255f;
    }
    /// <summary>Les deux lignes se voient toutes les deux là où elles se croisent.</summary>
    private static bool Ensemble(Mot a, Mot b, SKRect q) => Voit(a, q) && Voit(b, q);
    private static bool Voit(Mot m, SKRect q)
    {
        int n = 0, vus = 0; for (int i = 0; i < Points; i++) { float x = m.boite.Left + m.boite.Width * (i + 0.5f) / Points; if (x < q.Left - m.boite.Width / Points || x > q.Right + m.boite.Width / Points) continue; n++; if (m.vu[i]) vus++; }
        return vus > 0 && vus * 2 >= n;
    }
    private static void Bord(Mot m, float t)
    {
        SKRect b = m.boite; float dehors = Math.Max(Math.Max(-b.Left, b.Right - 1920), Math.Max(-b.Top, b.Bottom - 1080)); if (dehors < 6f) return;
        Note("dépasse", m, null, b, t, 1.2f);
    }

    /// <summary>Le petit papier peint juste sous ce texte : le mot n'en sort pas (« ausgeschlossen » dépassait de son tampon des deux côtés).</summary>
    private static void Cadre(Mot m, float t)
    {
        Fond f = null; float aire = 0.12f * 1920 * 1080, x = m.boite.MidX, y = m.boite.MidY;
        foreach (Fond k in fonds)
        {
            if (k.ordre > m.ordre) break; float w = k.boite.Width, h = k.boite.Height;
            if (w * h >= aire || w < 0.6f * m.boite.Width || h < 0.75f * m.boite.Height || !(k.g is Image im) || (im.sprite != null && im.sprite.name.Contains("plein")) || im.name == "Traînée" || !Voisins(im.transform, m.t.transform) || !Couvre(k, x, y)) continue;   // « plein » : une barre de vie
            f = k; aire = w * h;
        }
        if (f == null) return;
        float cote = Math.Max(f.tout.Left - m.boite.Left, m.boite.Right - f.tout.Right), haut = Math.Max(f.tout.Top - m.boite.Top, m.boite.Bottom - f.tout.Bottom);
        if (cote >= 3f || haut >= 0.3f * m.boite.Height) Note("sort du cadre", m, null, f.boite, t, 1.2f, Chemin(f.g.transform));
    }
    /// <summary>L'image porte ce texte : elle est sa mère, sa sœur, ou sa grand-mère.</summary>
    private static bool Voisins(Transform image, Transform mot)
    {
        Transform p = mot.parent; for (int i = 0; i < 2 && p != null; i++, p = p.parent) if (ReferenceEquals(image, p) || ReferenceEquals(image.parent, p)) return true; return false;
    }

    private static readonly Regex Balises = new Regex("<[^>]*>"), Chiffres = new Regex("[0-9]+");
    private static string Net(string s) { s = Balises.Replace(s ?? "", "").Replace('\n', ' ').Trim(); return s.Length > 60 ? s.Substring(0, 57) + "…" : s; }
    private static string Chemin(Transform t) { var l = new List<string>(); for (int k = 0; k < 5 && t != null; k++, t = t.parent) l.Add(Net(t.name)); l.Reverse(); return string.Join(" / ", l); }

    private static void Note(string sorte, Mot a, Mot b, SKRect q, float t, float duree, string parQui = null)
    {
        string cle = sorte + "|" + Chiffres.Replace(Net(a.dit), "#") + "|" + (b != null ? Chiffres.Replace(Net(b.dit), "#") : parQui);
        if (!suivis.TryGetValue(cle, out Suivi s)) suivis[cle] = s = new Suivi { depuis = t, vu = t };
        if (t - s.vu > 0.6f) s.depuis = t; s.vu = t; if (s.dit || t - s.depuis < duree * (vite ? 0.2f : 1f)) return; s.dit = true; Trouves++;
        Console.WriteLine("[CROISE] n° " + Trouves + " à " + t.ToString("0.0") + " s, " + sorte + " : « " + Net(a.dit) + " »" + (b != null ? " et « " + Net(b.dit) + " »" : "") + " (" + q.Width.ToString("0") + " x " + q.Height.ToString("0") + " points, vers " + q.MidX.ToString("0") + "," + q.MidY.ToString("0") + ") ; "
                          + Chemin(a.t.transform) + (b != null ? "  ||  " + Chemin(b.t.transform) : parQui != null ? "  ||  " + parQui : ""));
        if (Trouves > 120) return;
        SKRect ra = a.boite, rb = b != null ? b.boite : q; Action<SKCanvas> avant = Peintre.Dessus;
        Peintre.Dessus = c => { using var p = new SKPaint { Style = SKPaintStyle.Stroke, StrokeWidth = 4, Color = SKColors.Red, IsAntialias = true }; ra.Inflate(6, 6); c.DrawRect(ra, p); p.Color = SKColors.Blue; rb.Inflate(6, 6); c.DrawRect(rb, p); };
        Film.Photo("croise_" + Trouves); Peintre.Dessus = avant;
    }
}
