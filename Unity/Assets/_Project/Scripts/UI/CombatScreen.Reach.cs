using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// Confort de la carte (24 décembre, polissage) : passer la souris sur un nombre de pas allume, sur le plateau, toutes les cases à cette
    /// distance. Le Chef voit ainsi ce que son annonce raconte avant de la dire ; la table relit une annonce sans avoir à la cocher.
    /// </summary>
    public sealed partial class CombatScreen
    {
        /// <summary>Pour le test : cases allumées par le nombre sous la souris (0 : aucun).</summary>
        public int DebugReach { get; private set; }

        private void ReachOnHover(Graphic hit, F.GridV g, int fromX, int fromY, int steps)
        {
            if (hit == null) return;
            RectTransform lit = null;
            HoverCall.Add(hit.gameObject, () =>
            {
                if (lit != null || _phase == null) return;
                lit = UiKit.Rect("Cases à " + steps + " pas", _phase);
                UiKit.Stretch(lit);
                float cell = _gridCellNow, s = Mathf.Round(cell * 0.9f);
                Vector2 o = GridOrigin(g, GridX0, GridY0, cell);
                DebugReach = 0;
                foreach (F.GridCaseV c in g.cases)
                {
                    if (Mathf.Abs(c.x - fromX) + Mathf.Abs(c.y - fromY) != steps) continue;
                    Image wash = Img(lit, "case_tuile", "À portée");
                    wash.color = new Color(0.95f, 0.75f, 0.2f, 0.42f);
                    wash.raycastTarget = false;
                    if (wash.sprite == null) wash.enabled = false;
                    Place(wash.rectTransform, o.x + (c.x + 0.5f) * cell, o.y + (c.y + 0.5f) * cell, s, s);
                    GridFrame(wash.transform, s, UiKit.Ochre, 5f);
                    DebugReach++;
                }
            }, () =>
            {
                if (lit != null) Destroy(lit.gameObject);
                lit = null; DebugReach = 0;
            });
        }
    }

    /// <summary>Appelle « enter » quand la souris arrive sur la pièce, « exit » quand elle la quitte ou quand la pièce disparaît.</summary>
    public sealed class HoverCall : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private Action _enter, _exit;
        private bool _over;

        public static void Add(GameObject on, Action enter, Action exit)
        {
            HoverCall h = on.AddComponent<HoverCall>();
            h._enter = enter; h._exit = exit;
        }

        public void OnPointerEnter(PointerEventData e) { if (_over) return; _over = true; _enter?.Invoke(); }
        public void OnPointerExit(PointerEventData e) => Leave();
        private void OnDisable() => Leave();
        private void Leave() { if (!_over) return; _over = false; _exit?.Invoke(); }
    }
}
