using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Entracte entre deux combats, dans la DA de l'ange aux yeux (shader Deck/AngelEyes) :
    /// sur le papier, les ailes au fusain s'ouvrent, les roues bordées d'yeux tournent, l'œil central s'ouvre et fixe le joueur,
    /// puis le nom du combat s'écrit à l'encre dans un cartouche, celui des films. Environ 5 s, par pas de 1/12 s ; on le passe en restant
    /// appuyé 2 s (clic, Espace, Entrée, Échap). Le combat dessous attend qu'il s'en aille (Juice.Hold, tenu par GreyboxUI).
    /// </summary>
    public sealed class EntracteCinematic : MonoBehaviour
    {
        public const float Duration = 5.2f;
        public const float SkipDelay = 0.8f;
        private static readonly int TId = Shader.PropertyToID("_T");

        public event Action Finished;
        public float Elapsed { get; private set; }
        public bool Frozen;

        // Le bas de la page (revue PC du 26 décembre : les noms passaient sur les plumes, l'étage sur une roue, et quatre longs noms sortaient de
        // l'écran). L'ange monte de Lift ; le cartouche tient dessous, le milieu à PlateY du bas ; les mots rapetissent s'ils sont trop longs.
        private const float Lift = 49f, PlateY = 121f, PlateHigh = 148f, PlateLeast = 560f, WordsMost = 1500f, PlateEnds = 92f, TitleSize = 46f, TitleGap = 12f;
        private const float PlateAt = 1.35f, WriteAt = 1.9f, WriteBy = 3.5f;

        private Material _mat;
        private CanvasGroup _group, _plateCg;
        private RectTransform _plate;
        private TextMeshProUGUI _over, _title, _hint;
        private float _titleY;
        private int _letters;
        private readonly SkipHold _skip = new SkipHold();
        private bool _done;

        /// <summary>Les adversaires, dans la langue du jeu : chaque nom une seule fois, « CHÉRUBIN AFFAMÉ ×2  ·  CHORISTE ».</summary>
        public static string Names(IEnumerable<string> foes)
        {
            LocBoot.Ensure();
            return string.Join("  ·  ", foes.Select(n => (n ?? "").ToUpperInvariant()).Where(n => n.Length > 0).GroupBy(n => n).Select(g => Loc.T(g.Key) + (g.Count() > 1 ? " ×" + g.Count() : "")));
        }

        /// <summary>L'entracte par-dessus tout l'écran. « over » : l'étage et son lieu ; « title » : les noms, déjà traduits (Names).</summary>
        public static EntracteCinematic Create(RectTransform layer, GreyboxArt art, string over, string title)
        {
            RectTransform root = UiKit.Rect("Entracte", layer);
            UiKit.Stretch(root);
            var e = root.gameObject.AddComponent<EntracteCinematic>();
            e.Build(root, art, over, title);
            return e;
        }

        private void Build(RectTransform root, GreyboxArt art, string over, string title)
        {
            _group = root.gameObject.AddComponent<CanvasGroup>();
            RectTransform veil = UiKit.Panel("Papier", root, UiKit.Cream);
            UiKit.Stretch(veil);
            veil.GetComponent<Image>().raycastTarget = true; // rien ne se clique dessous

            RectTransform box = UiKit.Rect("Ange", root);
            UiKit.Stretch(box);
            box.gameObject.AddComponent<RectMask2D>();
            RectTransform angel = UiKit.Rect("Ange aux yeux", box);
            var fit = angel.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = 16f / 9f;
            var img = angel.gameObject.AddComponent<RawImage>();
            img.raycastTarget = false;
            img.uvRect = new Rect(0f, -Lift / 1080f, 1f, 1f); // le dessin se calcule partout, même hors de la page : pas de bord nu en bas
            if (art != null && art.angel != null)
            {
                _mat = new Material(art.angel);
                _mat.SetFloat("_Aspect", 16f / 9f);
                _mat.SetFloat("_Paper", 1f);
                _mat.SetFloat(TId, 0f);
                img.material = _mat;
            }
            else img.color = UiKit.Cream;

            // les noms d'abord : le cartouche a leur largeur (la pièce des films « passage » et « porte », FilmWords)
            _plate = UiKit.Rect("Cartouche", root);
            _plate.anchorMin = _plate.anchorMax = new Vector2(0.5f, 0f);
            _plate.anchoredPosition = new Vector2(0f, PlateY);
            _plateCg = _plate.gameObject.AddComponent<CanvasGroup>();
            var paper = UiKit.Rect("Papier du cartouche", _plate).gameObject.AddComponent<Image>();
            paper.sprite = Resources.Load<Sprite>("Ui/film_cartouche");
            paper.raycastTarget = false;
            if (paper.sprite != null) paper.type = Image.Type.Sliced; else paper.color = UiKit.Cream;
            bool two = !string.IsNullOrEmpty(over);
            _titleY = two ? -13f : 0f;
            _over = Label(_plate, art, over, 21, false, 28f, 9f);
            _title = Label(_plate, art, "", TitleSize, true, _titleY, TitleGap); // posé entier, découvert lettre à lettre (Apply) : un début de nom n'est dans aucune table de langue
            title = title ?? "";
            LocText.PutShown(_title, title);
            _letters = title.Length;
            float wide = _title.GetPreferredValues(title).x, sub = two ? _over.Measure(over).x : 0f;
            if (wide > WordsMost) { _title.fontSize = TitleSize * WordsMost / wide; wide = WordsMost; }
            _plate.sizeDelta = new Vector2(Mathf.Max(PlateLeast, Mathf.Max(wide, sub) + PlateEnds * 2f), PlateHigh);
            UiKit.Stretch(paper.rectTransform);
            _hint = Label(root, art, SkipHold.Hint, 18, false, 0f, 0f);
            _hint.rectTransform.anchorMin = Vector2.zero; _hint.rectTransform.anchorMax = new Vector2(1f, 0f);
            _hint.rectTransform.anchoredPosition = new Vector2(0f, 28f); // sous le cartouche
            _hint.fontStyle = FontStyles.Italic;
            _hint.color = new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.85f); // il faut la lire : on ne passe plus d'un clic
            // le rond qui se remplit tant qu'on reste appuyé : à gauche de la consigne, sur sa ligne (il vit avec elle ;
            // au-dessus il toucherait le titre)
            float hintW = _hint.Measure(SkipHold.Hint).x;
            RectTransform ringBox = UiKit.Rect("Rond", _hint.rectTransform);
            ringBox.anchorMin = ringBox.anchorMax = new Vector2(0.5f, 0.5f);
            ringBox.pivot = new Vector2(0.5f, 0.5f);
            ringBox.sizeDelta = new Vector2(32f, 32f);
            ringBox.anchoredPosition = new Vector2(-(hintW * 0.5f + 26f), 0f);
            _skip.AttachRing(ringBox, 16f, 16f, 26f, UiKit.Ink);
            _hint.gameObject.SetActive(false);
            Apply();
        }

        /// <summary>Un texte sur une ligne, large comme « root », son milieu à y du milieu de « root » (vers le haut).</summary>
        private static TextMeshProUGUI Label(RectTransform root, GreyboxArt art, string text, float size, bool bold, float y, float spacing)
        {
            TextMeshProUGUI t = UiKit.Text(root, text, size, UiKit.Ink, bold ? FontStyles.Bold : FontStyles.Normal);
            if (art != null) { TMP_FontAsset f = bold && art.fontBold != null ? art.fontBold : art.font; if (f != null) { t.font = f; if (bold && art.fontBold != null) t.fontStyle = FontStyles.Normal; } }
            t.alignment = TextAlignmentOptions.Center;
            t.characterSpacing = spacing;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.raycastTarget = false;
            t.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            t.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            t.rectTransform.sizeDelta = new Vector2(0f, size * 1.6f);
            t.rectTransform.anchoredPosition = new Vector2(0f, y);
            return t;
        }

        /// <summary>Montre un instant précis (captures, tests).</summary>
        public void Show(float time) { Frozen = true; Elapsed = time; Apply(); }

        public void Skip() { if (!_done) Finish(); }

        private void Update()
        {
            if (_done || Frozen) return;
            Elapsed += Time.unscaledDeltaTime;
            // rester appuyé deux secondes (clic, Espace, Entrée, Échap) : le rond se remplit, puis l'entracte passe
            if (_skip.Tick(Mathf.Min(Time.unscaledDeltaTime, 0.1f), Elapsed >= SkipDelay)) { Finish(); return; }
            if (Elapsed >= Duration) { Finish(); return; }
            Apply();
        }

        private void Apply()
        {
            float t = Mathf.Floor(Elapsed * 12f) / 12f;
            // La séquence de l'ange (0 → 6 s) jouée un peu plus vite : apparition, yeux, œil central, regard.
            if (_mat != null) _mat.SetFloat(TId, Mathf.Min(t * 1.25f, 5.0f));
            // Le cartouche se pose avec l'étage, puis les noms s'écrivent lettre à lettre, comme à la plume ; tous finis à WriteBy, longs ou courts.
            float k = Mathf.Clamp01((t - PlateAt) / 0.42f), z = 0.6f + 0.4f * (k <= 0f || k >= 1f ? k : 1f + 3.6f * Mathf.Pow(k - 1f, 3f) + 2.6f * (k - 1f) * (k - 1f));
            _plateCg.alpha = Mathf.Clamp01(k * 2f);
            _plate.localScale = new Vector3(z, z, 1f);
            _title.maxVisibleCharacters = Mathf.Max(0, Mathf.FloorToInt((t - WriteAt) * Mathf.Max(18f, _letters / (WriteBy - WriteAt))));
            float tremble = Mathf.Sin(t * 37f) * 1.2f;
            _title.rectTransform.anchoredPosition = new Vector2(tremble, _titleY);
            _hint.gameObject.SetActive(t >= SkipDelay);
            // Fondu final par paliers.
            _group.alpha = t > Duration - 0.5f ? Mathf.Clamp01((Duration - t) / 0.5f) : 1f;
        }

        private void Finish()
        {
            _done = true;
            Finished?.Invoke();
            if (_mat != null) { if (Application.isPlaying) Destroy(_mat); else DestroyImmediate(_mat); }
            GameObject go = gameObject;
            go.SetActive(false);
            if (Application.isPlaying) Destroy(go); else DestroyImmediate(go);
        }
    }
}
