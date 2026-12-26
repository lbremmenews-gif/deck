using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Passer une cinématique (demande de Loïc du 19 décembre) : il faut RESTER appuyé deux secondes, sur le clic de la souris
    /// ou sur une touche (Espace, Entrée, Échap), et un rond se remplit pendant ce temps. Relâcher le vide aussitôt.
    /// Un clic donné par mégarde ne coupe donc plus un film. Sert aux films (FilmPlayer), à la cinématique de la possession
    /// (GreyboxUI) et à l'entracte de l'ange aux yeux (EntracteCinematic). Les essais passent toujours d'un coup par le code.
    /// </summary>
    public sealed class SkipHold
    {
        /// <summary>Durée d'appui demandée par Loïc (secondes).</summary>
        public const float Seconds = 2f;
        /// <summary>La consigne écrite à côté du rond.</summary>
        public const string Hint = "maintiens clic ou Espace pour passer";
        /// <summary>Le rond se vide quatre fois plus vite qu'il ne se remplit.</summary>
        private const float Drain = 4f;

        /// <summary>Essais : fait comme si le clic était tenu.</summary>
        public static bool DebugPressed;
        /// <summary>Essais : nombre de cinématiques passées par un appui long depuis le lancement.</summary>
        public static int Completed;
        /// <summary>Essais : le remplissage du dernier rond mis à jour, de 0 à 1.</summary>
        public static float LastProgress;

        private static Sprite _ringSprite;
        private float _held;
        private GameObject _ring;
        private Image _fill;

        /// <summary>Temps d'appui accumulé (secondes).</summary>
        public float Held => _held;
        public float Progress => Mathf.Clamp01(_held / Seconds);

        /// <summary>Le clic gauche, Espace, Entrée, Échap ou le doigt est tenu en ce moment.</summary>
        public static bool Pressed()
        {
            if (DebugPressed) return true;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            var touch = UnityEngine.InputSystem.Touchscreen.current;
            if (mouse != null && mouse.leftButton.isPressed) return true;
            if (kb != null && (kb.spaceKey.isPressed || kb.enterKey.isPressed || kb.numpadEnterKey.isPressed || kb.escapeKey.isPressed)) return true;
            return touch != null && touch.primaryTouch.press.isPressed;
        }

        public void Reset()
        {
            _held = 0f;
            Sync();
        }

        /// <summary>
        /// À appeler à chaque image. <paramref name="armed"/> : la cinématique peut être passée (son délai de début est écoulé).
        /// Rend vrai une seule fois, quand l'appui a tenu deux secondes.
        /// </summary>
        public bool Tick(float dt, bool armed)
        {
            if (!armed) { if (_held > 0f) Reset(); return false; }
            if (Pressed()) _held += dt;
            else _held = Mathf.Max(0f, _held - dt * Drain);
            Sync();
            if (_held < Seconds) return false;
            _held = 0f;
            Completed++;
            Sync();
            return true;
        }

        /// <summary>
        /// Pose le rond dans <paramref name="parent"/>, centré en (<paramref name="x"/>, <paramref name="y"/>) depuis son coin
        /// bas gauche. Un anneau pâle, et par-dessus le même anneau qui se remplit dans le sens des aiguilles depuis le haut.
        /// </summary>
        public void AttachRing(RectTransform parent, float x, float y, float size, Color ink)
        {
            RectTransform back = UiKit.Rect("Rond pour passer", parent);
            back.anchorMin = back.anchorMax = Vector2.zero;
            back.pivot = new Vector2(0.5f, 0.5f);
            back.sizeDelta = new Vector2(size, size);
            back.anchoredPosition = new Vector2(x, y);
            var backImg = back.gameObject.AddComponent<Image>();
            backImg.sprite = RingSprite();
            backImg.color = new Color(ink.r, ink.g, ink.b, 0.28f);
            backImg.raycastTarget = false;

            RectTransform fill = UiKit.Rect("Rond qui se remplit", back);
            UiKit.Stretch(fill);
            _fill = fill.gameObject.AddComponent<Image>();
            _fill.sprite = RingSprite();
            _fill.color = ink;
            _fill.raycastTarget = false;
            _fill.type = Image.Type.Filled;
            _fill.fillMethod = Image.FillMethod.Radial360;
            _fill.fillOrigin = (int)Image.Origin360.Top;
            _fill.fillClockwise = true;
            _fill.fillAmount = 0f;
            _ring = back.gameObject;
            Sync();
        }

        private void Sync()
        {
            LastProgress = Progress;
            if (_fill != null) _fill.fillAmount = Progress;
            // le rond grossit à peine pendant qu'on appuie : on sent que ça prend
            if (_ring != null) { float s = 1f + 0.12f * Progress; _ring.transform.localScale = new Vector3(s, s, 1f); }
        }

        /// <summary>Un anneau blanc aux bords doux, dessiné par le code (teinté ensuite par l'image).</summary>
        private static Sprite RingSprite()
        {
            if (_ringSprite != null) return _ringSprite;
            const int n = 96;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "Rond pour passer", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[n * n];
            float c = (n - 1) * 0.5f, outer = 45f, inner = 31f;
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    float d = Mathf.Sqrt((i - c) * (i - c) + (j - c) * (j - c));
                    float a = Mathf.Clamp01(outer - d + 0.5f) * Mathf.Clamp01(d - inner + 0.5f);
                    px[j * n + i] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            _ringSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            _ringSprite.name = "Rond pour passer";
            return _ringSprite;
        }
    }
}
