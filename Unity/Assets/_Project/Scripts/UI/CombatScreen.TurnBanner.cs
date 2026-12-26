using Deck.Authority;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    // « Tour 3 » (21 décembre, confort et polish) : quand un nouveau tour commence, son numéro s'écrit à l'encre au milieu de la scène,
    // dans le couloir vide entre les héros et les anges (x 1020, milieu du vide x 863 à 1175), avec un trait de plume dessous, puis s'efface en 1,2 s. On sait d'un coup
    // d'œil que c'est reparti et à quel tour on en est. Ne bloque aucun clic. Coupé pendant les essais « -deck- » (sauf -deck-tour).
    public sealed partial class CombatScreen
    {
        public static bool TurnBannerForce;
        private RectTransform _turnBanner;
        private CanvasGroup _turnBannerCg;
        private TextMeshProUGUI _turnBannerT;
        private int _turnBannerRound;
        private float _turnBannerAt = -10f;
        private const float TurnBannerLife = 1.2f, TurnBannerX = 1020f, TurnBannerY = 470f;
        /// <summary>Pour l'essai : le dernier tour annoncé, et si le bandeau est à l'écran.</summary>
        public int DebugTurnBannerRound => _turnBannerRound;
        public bool DebugTurnBannerShown => _turnBanner != null && _turnBanner.gameObject.activeSelf;

        private void UpdateTurnBanner(PlayerView v, bool animate)
        {
            bool combat = v != null && v.phase == "Combat" && !v.over;
            if (!combat) { _turnBannerRound = 0; if (_turnBanner != null) _turnBanner.gameObject.SetActive(false); return; }
            if (v.round <= _turnBannerRound) return;
            bool first = _turnBannerRound == 0;
            _turnBannerRound = v.round;
            if (!animate || !Application.isPlaying || (TestArgs && !TurnBannerForce)) return;
            if (first && v.round <= 1) return; // le premier tour : la tache d'encre et les anges qui se retournent suffisent
            if (_turnBanner == null)
            {
                _turnBanner = UiKit.Rect("Bandeau du tour", _units);
                _turnBannerCg = _turnBanner.gameObject.AddComponent<CanvasGroup>();
                _turnBannerCg.blocksRaycasts = false; _turnBannerCg.interactable = false;
                _turnBannerT = Txt(_turnBanner, "", 60, UiKit.Ink, true);
                _turnBannerT.raycastTarget = false;
                _turnBannerT.rectTransform.anchorMin = _turnBannerT.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                _turnBannerT.rectTransform.sizeDelta = new Vector2(280f, 80f);
                _turnBannerT.rectTransform.anchoredPosition = new Vector2(0f, 8f);
                Image line = Img(_turnBanner, "notes_trait", "Trait sous le tour");
                line.raycastTarget = false;
                if (line.sprite == null) line.color = UiKit.Ink;
                line.rectTransform.anchorMin = line.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                line.rectTransform.sizeDelta = new Vector2(190f, line.sprite != null ? 10f : 3f);
                line.rectTransform.anchoredPosition = new Vector2(0f, -34f);
            }
            Gothic(_turnBannerT, "Tour " + v.round);
            _turnBannerAt = Time.unscaledTime; // revue 35 : temps réel, 1,2 s pile (le Juice suit la vitesse et l'arrêt sur image)
            _turnBanner.gameObject.SetActive(true);
            TickTurnBanner();
        }

        private void TickTurnBanner()
        {
            if (_turnBanner == null || !_turnBanner.gameObject.activeSelf) return;
            float t = Time.unscaledTime - _turnBannerAt;
            if (t < 0f || t >= TurnBannerLife) { _turnBanner.gameObject.SetActive(false); return; }
            _turnBanner.SetAsLastSibling();
            // il se pose (0,15 s, de 1,15 à 1), tient, puis s'efface en montant un peu
            float inK = Mathf.Clamp01(t / 0.15f), outK = Mathf.Clamp01((t - 0.8f) / 0.4f);
            _turnBannerCg.alpha = inK * (1f - outK);
            float s = Mathf.Lerp(1.15f, 1f, inK);
            _turnBanner.localScale = new Vector3(s, s, 1f);
            Place(_turnBanner, TurnBannerX, TurnBannerY - 14f * outK, 300f, 120f);
        }
    }
}
