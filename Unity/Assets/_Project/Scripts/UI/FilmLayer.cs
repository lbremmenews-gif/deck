using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Des morceaux d'image posés n'importe où sur un film, chacun avec ses quatre coins : une seule pièce pour la carte graphique.
    /// Les coins sont en points du film (1920 × 1080, 0, 0 en haut à gauche), dans l'ordre : haut gauche, haut droit, bas droit, bas gauche.
    /// </summary>
    public sealed class FilmLayer : MaskableGraphic
    {
        public const float PageW = 1920f, PageH = 1080f;

        private readonly List<UIVertex> _corners = new List<UIVertex>();
        private readonly UIVertex[] _quad = new UIVertex[4];
        private Texture _picture;

        /// L'image où les morceaux sont pris : le film lui-même, ou l'image des mots.
        public Texture Picture { set { if (ReferenceEquals(_picture, value)) return; _picture = value; SetMaterialDirty(); SetVerticesDirty(); } }
        public override Texture mainTexture => _picture != null ? _picture : s_WhiteTexture;

        public void Clear() => _corners.Clear();

        public void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, Color32 ca, Color32 cb, Color32 cc, Color32 cd)
        {
            Corner(a, ua, ca); Corner(b, ub, cb); Corner(c, uc, cc); Corner(d, ud, cd);
        }

        private void Corner(Vector2 p, Vector2 uv, Color32 ink)
        {
            UIVertex v = UIVertex.simpleVert;
            v.position = new Vector3(p.x - PageW * 0.5f, PageH * 0.5f - p.y, 0f); v.uv0 = uv; v.color = ink;
            _corners.Add(v);
        }

        /// À appeler une fois tous les morceaux donnés.
        public void Done() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_picture == null) return;
            for (int i = 0; i + 3 < _corners.Count; i += 4)
            {
                for (int k = 0; k < 4; k++) _quad[k] = _corners[i + k];
                vh.AddUIVertexQuad(_quad);
            }
        }
    }
}
