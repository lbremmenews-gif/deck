using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Lit une planche d'images (colonnes x lignes, de gauche à droite puis de haut en bas) à 12 images par seconde, en boucle,
    /// sur une RawImage. Sert aux décors animés des chapitres (carte et combat).
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(RawImage))]
    public sealed class SheetPlayer : MonoBehaviour
    {
        public int columns = 4, rows = 6, frames = 24;
        public float fps = 12f;
        /// <summary>Vrai : la planche ne suit plus l'horloge, l'appelant montre lui-même ses images (Show) ; ex. l'action de la carte de Napoléon.</summary>
        public bool hold;
        private RawImage _img;
        private int _shown = -1;

        public static SheetPlayer Make(Transform parent, string name, Texture2D sheet, int columns = 4, int rows = 6)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<RawImage>();
            img.texture = sheet;
            img.raycastTarget = false;
            var p = go.AddComponent<SheetPlayer>();
            p.columns = columns; p.rows = rows; p.frames = columns * rows;
            p.Show(0);
            return p;
        }

        private void Update() { if (!hold) Show(Mathf.FloorToInt(Time.realtimeSinceStartup * fps)); }

        public void Show(int frame)
        {
            if (_img == null) _img = GetComponent<RawImage>();
            int n = Mathf.Max(1, frames);
            frame = ((frame % n) + n) % n;
            if (frame == _shown) return;
            _shown = frame;
            int c = frame % columns, r = frame / columns;
            float w = 1f / columns, h = 1f / rows;
            _img.uvRect = new Rect(c * w, 1f - (r + 1) * h, w, h); // la première ligne est en haut de l'image
        }
    }
}
