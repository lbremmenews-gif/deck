using System;
using Deck.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Les mots écrits dans les films, dans la langue du jeu (25 décembre). Les 462 films sont les mêmes pour tout le monde, avec leurs mots
    /// français : les refaire dans chaque langue pèserait trop lourd. Le cartouche du nouvel étage (films « passage ») et celui de la Porte qui
    /// change de place (films « porte ») tiennent toujours au même endroit de l'écran : dans une autre langue, le même se pose par-dessus, au
    /// même instant, avec ses mots traduits. Les noms qui bougent avec les cartes, eux, sont récrits image par image (FilmLabels).
    /// En français, rien ne se pose.
    /// Les pièces du cartouche viennent de Docs/maquette-vfx/cinematiques/cartouche.js, ses mesures et ses instants de passage.js et de porte.js.
    /// </summary>
    public sealed class FilmWords
    {
        /// Mis à vrai, les films gardent leurs mots français.
        public static bool Off;
        /// Pour les essais : les mots posés sur le film en ce moment (vide : aucun).
        public static string DebugShown { get; private set; } = "";

        private static readonly string[] Places = { "", "L'ÉCHELLE", "LE FIRMAMENT", "LE JARDIN", "LA MER DE VERRE", "LA DOUANE DU PARADIS", "SALEM" };
        private const float PageW = 1920f, PageH = 1080f, CenterY = 936f, Pop = 0.42f, High = 132f, Side = 34f, Margin = 8f, WordsX = 62f, Widest = 1700f;
        /// Le grain du papier et le bord assombri du film, posés par l'atelier sur toute l'image.
        private static readonly Color Paper = new Color(0.955f, 0.937f, 0.898f);

        private RectTransform _screen, _page, _box, _eye, _bell;
        private CanvasGroup _group;
        private TextMeshProUGUI _words;
        private float _title, _out, _end, _wink, _late, _step;
        private string _said;
        private FilmLabels _names;   // les noms qui bougent avec les cartes, quand le film n'a pas de cartouche

        private FilmWords() { }

        /// <summary>Prépare les mots de ce film par-dessus l'image (« screen » : sa place). Rien s'il n'en a pas à traduire : il se joue tel quel.</summary>
        public static FilmWords For(RectTransform screen, string film)
        {
            LocBoot.Ensure();
            if (Off || Loc.IsFrench || screen == null || string.IsNullOrEmpty(film)) return null;
            string[] part = film.Split('_');
            string french = null; int floor = 0, place = 0;
            if (part[0] == "porte") french = "LA PORTE A CHANGÉ DE PLACE";
            else if (part[0] == "passage" && part.Length == 4 && int.TryParse(part[2], out floor) && int.TryParse(part[3], out place) && place > 0 && place < Places.Length) french = Places[place];
            if (french == null)
            {
                FilmLabels names = FilmLabels.For(screen, film);
                return names == null ? null : new FilmWords { _names = names };
            }
            string said = Loc.T(french);
            if (said == french) return null;
            var w = new FilmWords { _screen = screen, _said = said };
            if (part[0] == "porte") { w._title = 4.75f; w._wink = 6.15f; w._out = 6.9f; w._end = 7.3f; w._late = 0.14f; w._step = 0.013f; }
            else { w._title = 7.2f; w._out = 10f; w._end = 10.4f; w._late = 0.16f; w._step = 0.022f; }
            bool night = place == 6, ok = part[0] == "porte" ? w.Build(french, 68f, 6f, false, part[1] == "cloche" ? 2 : 1, "") : w.Build(french, 76f, 7f, night, 0, Roman(floor));
            if (ok) { w.At(0d); return w; }
            w.Remove();
            return null;
        }

        private static string Roman(int n) => n == 1 ? "I" : n == 2 ? "II" : n == 3 ? "III" : n == 4 ? "IV" : n.ToString();

        /// badge : 0 le numéro de l'étage, 1 l'œil de Melchisedec, 2 la Cloche.
        private bool Build(string french, float size, float gap, bool night, int badge, string number)
        {
            _page = UiKit.Rect("Mots du film", _screen);
            _page.anchorMin = _page.anchorMax = new Vector2(0.5f, 0.5f); _page.sizeDelta = new Vector2(PageW, PageH);
            _box = UiKit.Rect("Cartouche", _page);
            _group = _box.gameObject.AddComponent<CanvasGroup>(); _group.blocksRaycasts = false; _group.interactable = false;

            // les mots d'abord : la plaque a leur largeur, et jamais moins que celle du film, qui doit disparaître dessous
            _words = UiKit.Text(_box, "", size, night ? UiKit.Hex(0xfbf6ea) * Paper : UiKit.Ink);
            _words.font = Resources.Load<TMP_FontAsset>("Fonts & Materials/Carte Titre SDF") ?? _words.font;
            _words.characterSpacing = gap / size * 100f; _words.alignment = TextAlignmentOptions.Midline; _words.textWrappingMode = TextWrappingModes.NoWrap; _words.overflowMode = TextOverflowModes.Overflow;
            float under = Mathf.Max(560f, _words.GetPreferredValues(french).x + 250f) + 10f, wide = _words.GetPreferredValues(_said).x;
            if (wide > Widest - 250f) { _words.fontSize = size * (Widest - 250f) / wide; wide = Widest - 250f; }
            float w = Mathf.Max(under, wide + 250f);
            LocText.PutShown(_words, _said);

            // l'ombre portée : celle du film dépasse déjà sous sa plaque, on n'ajoute que les deux bouts
            for (int i = 0; i < 2 && w > under + 4f; i++)
            {
                float x0 = i == 0 ? -w * 0.5f + 12f : under * 0.5f + 7f, x1 = i == 0 ? -under * 0.5f + 17f : w * 0.5f + 12f;
                Image shade = Piece(null, (x0 + x1) * 0.5f, -High * 0.5f - 8f, x1 - x0, 16f); shade.color = new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.22f);
            }
            Image plate = Piece(night ? "film_cartouche_nuit" : "film_cartouche", 0f, 0f, w + (Side + Margin) * 2f, High + Margin * 2f + 9f); plate.type = Image.Type.Sliced; // un peu plus haute : le trait du film, fait à la main, ne dépasse pas
            float bx = -w * 0.5f + 78f;
            Image disc = Piece(badge == 1 ? "film_pastille_nuit" : "film_pastille", bx, 0f, 132f, 132f);
            Image eye = badge == 1 ? Piece("film_oeil", bx, 0f, 84f, 56f) : null, bell = badge == 2 ? Piece("film_cloche", bx, 30f, 76f, 104f) : null;
            if (eye != null) _eye = eye.rectTransform;
            if (bell != null) { _bell = bell.rectTransform; _bell.pivot = new Vector2(0.5f, 82f / 104f); }
            if (number.Length > 0)
            {
                TextMeshProUGUI n = UiKit.Text(_box, "", 60f, UiKit.Hex(0xfbf6ea) * Paper);
                n.font = Resources.Load<TMP_FontAsset>("Fonts & Materials/Carte Texte Gras SDF") ?? n.font; n.alignment = TextAlignmentOptions.Midline; n.textWrappingMode = TextWrappingModes.NoWrap;
                Place(n.rectTransform, bx, 1f, 132f, 100f); LocText.PutShown(n, number);
            }
            Place(_words.rectTransform, WordsX, 0f, w, High); _words.rectTransform.SetAsLastSibling();
            return plate.sprite != null && disc.sprite != null;
        }

        private Image Piece(string sprite, float x, float y, float w, float h)
        {
            RectTransform rt = UiKit.Rect(sprite ?? "Ombre", _box);
            var img = rt.gameObject.AddComponent<Image>(); img.raycastTarget = false; img.color = Paper;
            if (sprite != null) img.sprite = Resources.Load<Sprite>("Ui/" + sprite);
            Place(rt, x, y, w, h);
            return img;
        }

        private static void Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.sizeDelta = new Vector2(w, h); rt.anchoredPosition = new Vector2(x, y);
        }

        /// <summary>L'image du film à cet instant (en secondes) : les mots font ce que font ceux du film dessous.</summary>
        public void At(double time)
        {
            if (_names != null) { _names.At(time); DebugShown = _names.Shown; return; }
            if (_page == null) return;
            float t = (float)time, k = Back((t - _title) / Pop);
            bool on = k > 0.01f;
            DebugShown = on ? _said : "";
            if (_box.gameObject.activeSelf != on) _box.gameObject.SetActive(on);
            if (!on) return;
            float fit = _screen.rect.width / PageW, z = 0.6f + 0.4f * k;
            _page.localScale = new Vector3(fit, fit, 1f);
            _box.anchoredPosition = new Vector2(0f, PageH * 0.5f - CenterY - (1f - k) * 60f);
            _box.localScale = new Vector3(z, z, 1f);
            _group.alpha = 1f - Smooth(_out, _end - 0.05f, t);
            _words.maxVisibleCharacters = Mathf.Max(0, Mathf.FloorToInt((t - _title - _late) / _step) + 1);
            if (_eye != null) _eye.localScale = new Vector3(1f, Mathf.Max(0.05f, Mathf.Clamp01((t - _title - 0.2f) / 0.2f) * (1f - Smooth(_wink, _wink + 0.09f, t) * (1f - Smooth(_wink + 0.2f, _wink + 0.32f, t)))), 1f);
            if (_bell != null) _bell.localRotation = Quaternion.Euler(0f, 0f, t > _wink ? -17f * Mathf.Sin((t - _wink) * 14f) * Mathf.Exp(-(t - _wink) * 4f) : 0f);
        }

        public void Remove()
        {
            DebugShown = "";
            _names?.Remove();
            _names = null;
            if (_page != null) UnityEngine.Object.Destroy(_page.gameObject);
            _page = null;
        }

        private static float Smooth(float a, float b, float x) { float k = Mathf.Clamp01((x - a) / (b - a)); return k * k * (3f - 2f * k); }

        /// Le rebond de l'atelier (« back2 ») : un peu trop grand, puis en place.
        private static float Back(float x) => x <= 0f ? 0f : x >= 1f ? 1f : 1f + 3.6f * Mathf.Pow(x - 1f, 3f) + 2.6f * (x - 1f) * (x - 1f);
    }
}
