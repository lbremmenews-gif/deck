using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Survol d'une pièce cliquable : la pièce se décale (la barre avance de 8 px, la carte monte de 12 px)
    /// et peut changer d'image (option_barre → option_barre_survol). Rien d'autre.
    /// </summary>
    public sealed class HoverLift : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public RectTransform target;
        public Vector2 offset;
        public Image image;
        public Sprite normal, hover;
        private Vector2 _base;
        private bool _hasBase, _over;

        public static HoverLift Add(Image hit, RectTransform target, Vector2 offset, Sprite hoverSprite = null)
        {
            var h = hit.gameObject.AddComponent<HoverLift>();
            h.target = target;
            h.offset = offset;
            h.image = hit;
            h.normal = hit.sprite;
            h.hover = hoverSprite;
            return h;
        }

        public void OnPointerEnter(PointerEventData e)
        {
            if (_over || target == null) return;
            if (!_hasBase) { _base = target.anchoredPosition; _hasBase = true; }
            _over = true;
            target.anchoredPosition = _base + new Vector2(offset.x, -offset.y);
            if (hover != null && image != null) image.sprite = hover;
        }

        public void OnPointerExit(PointerEventData e)
        {
            if (!_over || target == null) return;
            _over = false;
            target.anchoredPosition = _base;
            if (image != null && normal != null) image.sprite = normal;
        }
    }
}
