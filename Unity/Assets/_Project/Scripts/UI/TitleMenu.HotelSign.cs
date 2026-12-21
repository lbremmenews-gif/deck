using TMPro;
using UnityEngine;

namespace Deck.UI
{
    // Le « E » de l'enseigne HOT_L (21 décembre, polir : jeu « parfois un peu trop austère »). Sur l'horizon du Livre, le petit panneau
    // du Carole Hotel a perdu son E (lettre pâle, peinte dans fond_titre). De temps en temps, et quand on clique sur le panneau, le E se
    // rallume en grésillant comme un néon mourant (deux ratés, puis une seconde allumé), et s'éteint. Clin d'œil au vieil hôtel d'horreur,
    // sans bruit et sans lumière plein écran. Place : le E pâle est vers x 170, y 781 dans l'image du titre (x 202, y 764 à l'écran, Livre ouvert).
    public partial class TitleMenu
    {
        private TextMeshProUGUI _signLetter;
        private float _signNext = 6f, _signStart = -10f;
        private const float SignX = 170f, SignY = 781f;
        /// <summary>Pour l'essai : la lettre est posée, et son encre du moment (0 éteinte, 1 allumée).</summary>
        public bool DebugSignLetter => _signLetter != null;
        public float DebugSignAlpha => _signLetter != null ? _signLetter.alpha : 0f;
        public void DebugSignFlicker() => _signStart = Time.time;

        private void BuildHotelSign(Transform host)
        {
            _signLetter = Txt(host, "E", 17, UiKit.Ink, true);
            _signLetter.name = "Le E de l'enseigne";
            _signLetter.raycastTarget = false;
            Place(_signLetter.rectTransform, SignX, SignY, 24, 24);
            _signLetter.alpha = 0f;
            _signNext = Time.time + Random.Range(5f, 9f);
        }

        private void TickHotelSign(Vector2 pm, bool click)
        {
            if (_signLetter == null) return;
            if (click && Mathf.Abs(pm.x - 152f) < 50f && Mathf.Abs(pm.y - 782f) < 24f) _signStart = Time.time;
            if (Time.time >= _signNext) { _signStart = Time.time; _signNext = Time.time + Random.Range(11f, 19f); }
            float t = Time.time - _signStart, a = 0f;
            // deux ratés, puis allumé, puis il s'éteint doucement
            if (t >= 0f)
            {
                if (t < 0.06f) a = 1f;
                else if (t < 0.14f) a = 0f;
                else if (t < 0.19f) a = 0.8f;
                else if (t < 0.40f) a = 0f;
                else if (t < 1.4f) a = 1f;
                else if (t < 1.7f) a = 1f - (t - 1.4f) / 0.3f;
            }
            a *= 0.9f;
            if (!Mathf.Approximately(_signLetter.alpha, a)) _signLetter.alpha = a;
        }
    }
}
