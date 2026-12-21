using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    // La tache d'encre qui ouvre un combat (21 décembre, polir : « des effets d'ombre et de lumière », sortir de l'aspect amateur).
    // Quand un combat commence, l'écran se couvre d'encre (Ink, jamais de blanc) et une tache claire s'ouvre au milieu, s'agrandit en
    // accélérant et découvre la scène, pendant que les anges se retournent. Dessin Resources/Ui/tache_ouverture (1024 px : encre partout,
    // trou irrégulier de 0,13 de rayon avec des coulures, outil Docs/maquette-vfx/tache_ouverture.py). L'image grandit de 700 à 24 000 px ;
    // tant qu'elle est plus petite que l'écran, quatre aplats d'encre couvrent le reste. 0,9 s en tout ; coupée pendant les essais « -deck- ».
    public sealed partial class CombatScreen
    {
        /// <summary>Essai : la tache s'ouvre même avec des arguments « -deck- » (-deck-ouverture).</summary>
        public static bool InkOpenForce;
        private RectTransform _inkOpenLayer, _inkOpenBlot;
        private RectTransform[] _inkOpenFill;
        private CanvasGroup _inkOpenCg;
        private float _inkOpenAt = -10f;
        private const float InkOpenLife = 0.9f, InkOpenX = 960f, InkOpenY = 520f, InkOpenS0 = 700f, InkOpenS1 = 24000f;
        /// <summary>Pour l'essai : combien de fois la tache s'est ouverte, et si elle est à l'écran.</summary>
        public int DebugInkOpens;
        public bool DebugInkOpenShown => _inkOpenLayer != null && _inkOpenLayer.gameObject.activeSelf;

        private void InkOpen()
        {
            if (!Application.isPlaying || (TestArgs && !InkOpenForce)) return;
            Sprite sp = _art != null ? _art.Ui("tache_ouverture") : null;
            if (sp == null || _stage == null) return;
            if (_inkOpenLayer == null)
            {
                _inkOpenLayer = Layer("Tache d'encre de l'ouverture");
                _inkOpenCg = _inkOpenLayer.gameObject.AddComponent<CanvasGroup>();
                _inkOpenCg.blocksRaycasts = false; _inkOpenCg.interactable = false;
                Image blot = Img(_inkOpenLayer, "tache_ouverture", "Tache");
                blot.raycastTarget = false;
                _inkOpenBlot = blot.rectTransform;
                _inkOpenFill = new RectTransform[4];
                for (int i = 0; i < 4; i++)
                {
                    Image f = Img(_inkOpenLayer, "__aucun", "Encre autour"); f.sprite = null; f.color = UiKit.Ink; f.raycastTarget = false;
                    RectTransform rt = f.rectTransform;
                    rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0f, 1f);
                    _inkOpenFill[i] = rt;
                }
            }
            _inkOpenAt = Now;
            DebugInkOpens++;
            _inkOpenLayer.gameObject.SetActive(true);
            TickInkOpen(Now);
        }

        private void TickInkOpen(float now)
        {
            if (_inkOpenLayer == null || !_inkOpenLayer.gameObject.activeSelf) return;
            float t = now - _inkOpenAt;
            if (t >= InkOpenLife || t < 0f) { _inkOpenLayer.gameObject.SetActive(false); return; }
            _inkOpenLayer.SetAsLastSibling();
            // l'encre tombe (0,05 s), la tache attend un souffle, puis s'ouvre en accélérant ; les derniers instants s'effacent
            _inkOpenCg.alpha = Mathf.Clamp01(t / 0.05f) * Mathf.Clamp01((InkOpenLife - t) / 0.15f);
            float u = Mathf.Clamp01((t - 0.14f) / (InkOpenLife - 0.14f));
            float s = InkOpenS0 * Mathf.Pow(InkOpenS1 / InkOpenS0, Mathf.Pow(u, 1.6f));
            Place(_inkOpenBlot, InkOpenX, InkOpenY, s, s);
            _inkOpenBlot.localEulerAngles = new Vector3(0, 0, 12f * u);
            float l = InkOpenX - s * 0.5f + 1f, r = InkOpenX + s * 0.5f - 1f, top = InkOpenY - s * 0.5f + 1f, bot = InkOpenY + s * 0.5f - 1f;
            const float M = 200f; // un peu de marge hors de la scène
            SetFill(0, -M, -M, StageW + 2f * M, Mathf.Max(0f, top + M));            // au-dessus
            SetFill(1, -M, bot, StageW + 2f * M, Mathf.Max(0f, StageH + M - bot)); // en dessous
            SetFill(2, -M, top, Mathf.Max(0f, l + M), Mathf.Max(0f, bot - top));    // à gauche
            SetFill(3, r, top, Mathf.Max(0f, StageW + M - r), Mathf.Max(0f, bot - top)); // à droite
        }

        private void SetFill(int i, float x, float y, float w, float h)
        {
            RectTransform rt = _inkOpenFill[i];
            rt.gameObject.SetActive(w > 0.5f && h > 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x, -y);
        }
    }
}
