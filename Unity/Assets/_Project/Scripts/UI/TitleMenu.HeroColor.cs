using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Le fond du choix du héros à sa couleur (24 décembre). Le lavis gris et pâle derrière la fiche faisait austère (mot des bêta-testeurs) :
    /// un aplat à la couleur du héros montré et des rayons qui partent de sa grande carte, comme sur les affiches de la Collection. D'un héros
    /// à l'autre, la couleur glisse. Un héros caché garde le fond de papier : sa couleur dirait qui il est.
    /// </summary>
    public partial class TitleMenu
    {
        private Image _heroFlat, _heroRays;
        private Color _heroHue = Color.clear, _heroHueTo = Color.clear;
        private const float HeroFlatAlpha = 0.85f, HeroRaysAlpha = 0.2f;

        private void HeroBackdrop(string cls, bool locked)
        {
            Color c = Color.Lerp(CombatScreen.ClassInk(cls), UiKit.Cream, 0.16f);
            c.a = locked ? 0f : HeroFlatAlpha;
            _heroHueTo = locked ? new Color(_heroHue.r, _heroHue.g, _heroHue.b, 0f) : c;
            if (_heroHue.a <= 0f) _heroHue = new Color(c.r, c.g, c.b, 0f);
            _heroRays = Img(_page, "notes_rayons", "Rayons du héros");
            Place(_heroRays.rectTransform, 1450f, 502f, 3400f, 3400f);
            _heroRays.transform.SetAsFirstSibling();
            _heroFlat = Img(_page, null, "Couleur du héros"); Stretch(_heroFlat.rectTransform);
            _heroFlat.transform.SetAsFirstSibling();
            TickHeroBackdrop(0f);
        }

        private void TickHeroBackdrop(float dt)
        {
            if (_heroFlat == null || _heroRays == null) return;
            _heroHue = Color.Lerp(_heroHue, _heroHueTo, 1f - Mathf.Exp(-7f * dt));
            _heroFlat.color = _heroHue;
            _heroRays.enabled = _heroRays.sprite != null;
            Color glow = UiKit.Glow(_heroHue, HeroRaysAlpha);
            _heroRays.color = new Color(glow.r, glow.g, glow.b, glow.a * _heroHue.a / HeroFlatAlpha);
            _heroRays.rectTransform.localEulerAngles = new Vector3(0f, 0f, Mathf.Floor(Time.unscaledTime * 8f) * 0.15f % 360f); // par à-coups, comme les affiches
        }
    }
}
