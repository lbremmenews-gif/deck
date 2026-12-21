using System.Collections.Generic;
using UnityEngine;

namespace Deck.UI
{
    // Confort (21 décembre) : dans les grilles de cartes (deck, pioche, défausse, cartes parties), un gros deck rend les cartes petites
    // (jusqu'à 90 px de large) et leur texte illisible. La carte survolée se redresse, passe devant et grossit (jusqu'à 330 px de large,
    // en 0,12 s), en restant dans l'écran ; elle revient à sa place quand la souris la quitte. Le survol se lit sur les places d'origine,
    // pour que la carte grossie ne vole pas le survol de ses voisines.
    public sealed partial class CombatScreen
    {
        private sealed class GridZoom : MonoBehaviour
        {
            private const float ZoomW = 330f, Speed = 14f, TopY = 232f;

            private sealed class Item
            {
                public RectTransform rt;
                public Vector2 home;   // centre, coordonnées de la scène (y vers le bas)
                public float w, h, scale, rot, k;
                public int sibling;
            }

            public CombatScreen owner;
            private readonly List<Item> _items = new List<Item>();
            private Item _over;

            public void Add(RectTransform rt, Vector2 center, float w, float h, float scale)
            {
                if (rt == null) return;
                _items.Add(new Item { rt = rt, home = center, w = w, h = h, scale = scale, rot = rt.localEulerAngles.z, sibling = rt.GetSiblingIndex() });
            }

            private void Update()
            {
                if (owner == null || _items.Count == 0) return;
                Vector2 m = owner.MouseMock();
                Item over = null;
                foreach (Item it in _items)
                    if (it.rt != null && Mathf.Abs(m.x - it.home.x) <= it.w * 0.5f && Mathf.Abs(m.y - it.home.y) <= it.h * 0.5f) { over = it; break; }
                if (over != _over)
                {
                    if (_over != null && _over.rt != null) _over.rt.SetSiblingIndex(_over.sibling);
                    _over = over;
                    if (_over != null) _over.rt.SetAsLastSibling();
                }
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                foreach (Item it in _items)
                {
                    if (it.rt == null) continue;
                    float goal = it == _over ? 1f : 0f;
                    if (Mathf.Approximately(it.k, goal) && goal == 0f) continue;
                    it.k = Mathf.MoveTowards(it.k, goal, dt * Speed * 0.6f);
                    float e = it.k * it.k * (3f - 2f * it.k);
                    float big = Mathf.Max(it.scale, ZoomW / FaceW);
                    float sc = Mathf.Lerp(it.scale, big, e);
                    float bw = FaceW * sc, bh = FaceH * sc;
                    // la carte grossie reste dans l'écran (marge 16 px)
                    float cx = Mathf.Clamp(it.home.x, bw * 0.5f + 16f, StageW - bw * 0.5f - 16f);
                    // revue PC 38 : elle grossit vers le bas depuis son haut, remonte seulement si elle sortait en bas, et jamais au-dessus de
                    // y 232 (titre de la grille, intercalaires du tri)
                    float top = Mathf.Clamp(it.home.y - it.h * 0.5f, TopY, Mathf.Max(TopY, StageH - 16f - bh));
                    float cy = top + bh * 0.5f;
                    Vector2 c = Vector2.Lerp(it.home, new Vector2(cx, cy), e);
                    it.rt.anchoredPosition = new Vector2(c.x, -c.y); // comme Place : ancre en haut à gauche
                    it.rt.localScale = new Vector3(sc, sc, 1f);
                    it.rt.localEulerAngles = new Vector3(0f, 0f, Mathf.LerpAngle(it.rot, 0f, e));
                }
            }
        }
    }
}
