using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Entracte entre deux combats, dans la DA de l'ange aux yeux (shader Deck/AngelEyes) :
    /// sur le papier, les ailes au fusain s'ouvrent, les roues bordées d'yeux tournent, l'œil central s'ouvre et fixe le joueur,
    /// puis le nom du combat s'écrit à l'encre. Environ 5 s, par pas de 1/12 s ; on le passe en restant appuyé 2 s (clic, Espace, Entrée, Échap).
    /// </summary>
    public sealed class EntracteCinematic : MonoBehaviour
    {
        public const float Duration = 5.2f;
        public const float SkipDelay = 0.8f;
        private static readonly int TId = Shader.PropertyToID("_T");

        public event Action Finished;
        public float Elapsed { get; private set; }
        public bool Frozen;

        private Material _mat;
        private CanvasGroup _group;
        private TextMeshProUGUI _over, _title, _hint;
        private readonly SkipHold _skip = new SkipHold();
        private string _titleText = "";
        private bool _done;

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
            if (art != null && art.angel != null)
            {
                _mat = new Material(art.angel);
                _mat.SetFloat("_Aspect", 16f / 9f);
                _mat.SetFloat("_Paper", 1f);
                _mat.SetFloat(TId, 0f);
                img.material = _mat;
            }
            else img.color = UiKit.Cream;

            _over = Label(root, art, over, 26, false, 0.13f, 9f);
            _title = Label(root, art, "", 54, true, 0.07f, 14f);
            _titleText = title ?? "";
            _hint = Label(root, art, SkipHold.Hint, 18, false, 0.035f, 0f);
            _hint.fontStyle = FontStyles.Italic;
            _hint.color = new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.85f); // il faut la lire : on ne passe plus d'un clic
            // le rond qui se remplit tant qu'on reste appuyé : à gauche de la consigne, sur sa ligne (il vit avec elle ;
            // au-dessus il toucherait le titre)
            float hintW = _hint.GetPreferredValues(SkipHold.Hint).x;
            RectTransform ringBox = UiKit.Rect("Rond", _hint.rectTransform);
            ringBox.anchorMin = ringBox.anchorMax = new Vector2(0.5f, 0.5f);
            ringBox.pivot = new Vector2(0.5f, 0.5f);
            ringBox.sizeDelta = new Vector2(32f, 32f);
            ringBox.anchoredPosition = new Vector2(-(hintW * 0.5f + 26f), 0f);
            _skip.AttachRing(ringBox, 16f, 16f, 26f, UiKit.Ink);
            _over.alpha = 0f;
            _hint.gameObject.SetActive(false);
            Apply();
        }

        private static TextMeshProUGUI Label(RectTransform root, GreyboxArt art, string text, float size, bool bold, float yFromBottom, float spacing)
        {
            TextMeshProUGUI t = UiKit.Text(root, text, size, UiKit.Ink, bold ? FontStyles.Bold : FontStyles.Normal);
            if (art != null) { TMP_FontAsset f = bold && art.fontBold != null ? art.fontBold : art.font; if (f != null) { t.font = f; if (bold && art.fontBold != null) t.fontStyle = FontStyles.Normal; } }
            t.alignment = TextAlignmentOptions.Center;
            t.characterSpacing = spacing;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.rectTransform.anchorMin = new Vector2(0f, yFromBottom);
            t.rectTransform.anchorMax = new Vector2(1f, yFromBottom);
            t.rectTransform.sizeDelta = new Vector2(0f, size * 1.6f);
            t.rectTransform.anchoredPosition = Vector2.zero;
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
            // Le chapitre s'écrit d'abord, puis le titre lettre à lettre, comme à la plume.
            _over.alpha = Mathf.Clamp01((t - 1.4f) / 0.35f);
            int n = Mathf.Clamp(Mathf.FloorToInt((t - 2.0f) * 18f), 0, _titleText.Length);
            _title.text = _titleText.Substring(0, n);
            float tremble = Mathf.Sin(t * 37f) * 1.2f;
            _title.rectTransform.anchoredPosition = new Vector2(tremble, 0f);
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
