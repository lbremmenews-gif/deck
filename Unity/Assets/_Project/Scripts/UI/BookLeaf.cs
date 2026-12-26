using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Une pièce posée sur la couverture du Livre du menu principal (TitleMenu.Book.cs) : le plat, la pupille, ou, au revers, la page de gauche.
    /// La couverture tourne autour du dos (x 960 du livre ouvert) d'un angle Theta (0 : fermée, à plat sur la page de droite ; π : posée à gauche)
    /// et se voit en perspective : un ruban de colonnes, chacune droite, de plus en plus haute à mesure que le bord libre monte vers nous.
    /// Repère : celui du livre ouvert (1920 x 1080, y vers le bas) ; d se mesure depuis le dos, vers le bord libre. Le livre lui-même est posé à
    /// l'écran par une échelle et un point (le milieu du livre ouvert s'y trouve). Mêmes calculs que Docs/maquette-vfx/livreouvre.js.
    /// </summary>
    public sealed class BookLeaf : MaskableGraphic
    {
        /// <summary>Le dos (x) et le milieu (y) du livre ouvert.</summary>
        public const float Hinge = 960f, Middle = 540f;
        /// <summary>La distance de la caméra au livre, en pixels du livre ouvert : plus elle est courte, plus la couverture grandit en se levant.</summary>
        public const float Perspective = 3200f;
        private const int Columns = 24;

        private Texture _tex;
        private float _uSpine, _uEdge = 1f, _vBottom, _vTop = 1f;
        private float _d0, _d1, _y0, _y1;
        private bool _back;
        private float _theta, _scale = 1f, _shade = 1f;
        private Vector2 _origin = new Vector2(Hinge, Middle);

        public override Texture mainTexture => _tex != null ? _tex : Texture2D.whiteTexture;

        /// <summary>Son dessin, à changer seul (la langue vient de changer).</summary>
        public Texture Tex { get => _tex; set { _tex = value; SetMaterialDirty(); } }

        /// <summary>La texture, et ce qu'on en prend : u au dos, u au bord libre, v en bas, v en haut (repère des textures d'Unity). back : au revers.</summary>
        public void Setup(Texture tex, float uSpine, float uEdge, float vBottom, float vTop, bool back)
        {
            _tex = tex; _uSpine = uSpine; _uEdge = uEdge; _vBottom = vBottom; _vTop = vTop; _back = back;
            SetMaterialDirty();
            SetVerticesDirty();
        }

        /// <summary>Sa place sur la couverture : de d0 à d1 depuis le dos, de y0 à y1 en hauteur (repère du livre ouvert).</summary>
        public void PlaceOnCover(float d0, float d1, float y0, float y1)
        {
            if (d0 == _d0 && d1 == _d1 && y0 == _y0 && y1 == _y1) return;
            _d0 = d0; _d1 = d1; _y0 = y0; _y1 = y1;
            SetVerticesDirty();
        }

        /// <summary>L'angle de la couverture, le livre à l'écran (échelle, place de son milieu) et l'éclairage de la pièce (1 : en pleine lumière).</summary>
        public void Pose(float theta, float scale, Vector2 origin, float shade)
        {
            if (theta == _theta && scale == _scale && origin == _origin && shade == _shade) return;
            _theta = theta; _scale = scale; _origin = origin; _shade = shade;
            SetVerticesDirty();
        }

        /// <summary>Se voit-elle avec cet angle ? (le plat tant que la couverture n'a pas passé la verticale, le revers ensuite)</summary>
        public static bool Shows(bool back, float theta) => back ? Mathf.Cos(theta) < 0f : Mathf.Cos(theta) >= 0f;

        /// <summary>Où tombe à l'écran (toile de 1920 x 1080, y vers le bas) le point de la couverture à d du dos et à la hauteur y.</summary>
        public static Vector2 Project(float d, float y, float theta, float scale, Vector2 origin)
        {
            float x = Hinge + d * Mathf.Cos(theta), z = d * Mathf.Sin(theta), f = Perspective / Mathf.Max(1f, Perspective - z);
            float bx = Hinge + (x - Hinge) * f, by = Middle + (y - Middle) * f;
            return new Vector2(origin.x + scale * (bx - Hinge), origin.y + scale * (by - Middle));
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (!Shows(_back, _theta) || _d1 <= _d0 || _y1 <= _y0) return;
            Rect r = rectTransform.rect;
            Color c = color;
            Color32 col = new Color(c.r * _shade, c.g * _shade, c.b * _shade, c.a);
            for (int i = 0; i <= Columns; i++)
            {
                float k = i / (float)Columns, d = Mathf.Lerp(_d0, _d1, k), u = Mathf.Lerp(_uSpine, _uEdge, k);
                Vector2 top = Project(d, _y0, _theta, _scale, _origin), bottom = Project(d, _y1, _theta, _scale, _origin);
                vh.AddVert(new Vector3(r.xMin + top.x, r.yMax - top.y, 0f), col, new Vector2(u, _vTop));
                vh.AddVert(new Vector3(r.xMin + bottom.x, r.yMax - bottom.y, 0f), col, new Vector2(u, _vBottom));
            }
            for (int i = 0; i < Columns; i++)
            {
                int a = i * 2;
                vh.AddTriangle(a, a + 1, a + 3);
                vh.AddTriangle(a, a + 3, a + 2);
            }
        }
    }
}
