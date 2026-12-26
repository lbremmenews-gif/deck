using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Une image d'une planche de coup (Resources/Strikes, Hits, Deaths), aux bords fondus. Un bras, une corde ou la tête du Chien entrent dans leur
    /// image par un bord : on les voyait coupés net, en ligne droite, au milieu du décor (26 décembre). S'emploie comme un RawImage.
    /// </summary>
    public sealed class StrikeCell : MaskableGraphic
    {
        /// <summary>La part de l'image qui se fond à gauche, en haut, à droite et en bas (0 : ce bord reste net).</summary>
        public static readonly Vector4 FromSky = new Vector4(0.07f, 0.07f, 0.07f, 0.04f), FromLeft = new Vector4(0.14f, 0.07f, 0.07f, 0.04f),
                                       Falling = new Vector4(0.07f, 0f, 0.07f, 0.1f);

        private Texture _sheet;
        private Rect _cell;
        private Vector4 _soft;

        public override Texture mainTexture => _sheet != null ? _sheet : Texture2D.whiteTexture;

        public Texture texture { get => _sheet; set { if (_sheet == value) return; _sheet = value; SetMaterialDirty(); SetVerticesDirty(); } }

        /// <summary>L'image à montrer, en part de la planche ; vide, rien ne se dessine.</summary>
        public Rect uvRect { get => _cell; set { if (_cell == value) return; _cell = value; SetVerticesDirty(); } }

        public Vector4 soft { get => _soft; set { if (_soft == value) return; _soft = value; SetVerticesDirty(); } }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_sheet == null || _cell.width <= 0f) return;
            Rect r = rectTransform.rect;
            Color ink = color, none = new Color(ink.r, ink.g, ink.b, 0f);
            for (int j = 0; j < 4; j++)
                for (int i = 0; i < 4; i++)
                {
                    float x = i == 0 ? 0f : i == 1 ? _soft.x : i == 2 ? 1f - _soft.z : 1f, y = j == 0 ? 0f : j == 1 ? _soft.w : j == 2 ? 1f - _soft.y : 1f;
                    bool faded = i == 0 && _soft.x > 0f || i == 3 && _soft.z > 0f || j == 0 && _soft.w > 0f || j == 3 && _soft.y > 0f;
                    vh.AddVert(new Vector3(r.x + r.width * x, r.y + r.height * y, 0f), faded ? none : ink, new Vector2(_cell.x + _cell.width * x, _cell.y + _cell.height * y));
                }
            for (int j = 0; j < 3; j++)
                for (int i = 0; i < 3; i++)
                {
                    // dans un coin, la diagonale va du coin de l'image vers l'intérieur : les deux bords s'y fondent pareil
                    int a = j * 4 + i;
                    if ((i == 2) == (j == 2)) { vh.AddTriangle(a, a + 4, a + 5); vh.AddTriangle(a, a + 5, a + 1); }
                    else { vh.AddTriangle(a, a + 4, a + 1); vh.AddTriangle(a + 1, a + 4, a + 5); }
                }
        }
    }
}
