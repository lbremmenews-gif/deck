using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Toute la scène 1920 × 1080 reste visible quelle que soit la fenêtre : plus étroite que 16:9 (1920 × 1200, 1280 × 1024), on cale
    /// la largeur ; plus large (2560 × 1080), on cale la hauteur. Le reste fait des bandes sur les côtés ou en haut et en bas.
    /// </summary>
    [RequireComponent(typeof(CanvasScaler))]
    public sealed class ScalerFit : MonoBehaviour
    {
        private CanvasScaler _scaler;
        private int _w, _h;

        private void Awake() { _scaler = GetComponent<CanvasScaler>(); Apply(); }
        private void Update() { if (Screen.width != _w || Screen.height != _h) Apply(); }

        private void Apply()
        {
            _w = Screen.width; _h = Screen.height;
            if (_scaler == null || _h == 0) return;
            _scaler.matchWidthOrHeight = (float)_w / _h < 16f / 9f ? 0f : 1f;
        }
    }
}
