using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Une feuille de triangles (LiveMesh) avec une seule image, dans l'interface : un mur, le sol, une chose debout dans un couloir. Sans image, des aplats.
    /// Le repère est celui de sa pièce : depuis son coin haut gauche, y vers le bas.
    /// </summary>
    public sealed class LiveSheet : MaskableGraphic
    {
        public readonly LiveMesh Mesh = new LiveMesh();
        private Texture _pic;

        public override Texture mainTexture => _pic != null ? _pic : base.mainTexture;

        public LiveSheet Show(Texture pic) { if (_pic != pic) { _pic = pic; SetMaterialDirty(); } return this; }

        /// <summary>À appeler une fois les triangles posés. Vide, la feuille ne coûte plus rien.</summary>
        public void Done() { bool on = Mesh.Fans.Count > 0; if (enabled != on) enabled = on; if (on) SetVerticesDirty(); }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); Rect r = rectTransform.rect; float left = r.xMin, top = r.yMax;
            foreach (LiveMesh.Dot d in Mesh.Dots) vh.AddVert(new Vector3(left + d.x, top - d.y, 0f), d.ink, new Vector2(d.u, d.v));
            for (int f = 0; f < Mesh.Fans.Count; f++) { int mid = Mesh.Fans[f], end = Mesh.End(f); for (int i = mid + 1; i < end; i++) vh.AddTriangle(mid, i, i + 1 < end ? i + 1 : mid + 1); }
        }
    }
}
