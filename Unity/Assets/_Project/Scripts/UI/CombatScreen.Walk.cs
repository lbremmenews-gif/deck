using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// L'entrée dans un lieu (demande de Loïc du 9 décembre : « quand on arrive dans une zone comme le Carole Hotel, il faut qu'on voie
    /// les cartes se déplacer : elles gigotent de droite à gauche sur leurs coins inférieurs, de la gauche de l'écran, hors cadre, vers la
    /// droite pour se placer dans le décor »). Une carte marche comme on fait avancer une armoire : elle bascule sur un coin du bas,
    /// puis sur l'autre, et se pose à plat à sa place. Tout est calculé depuis l'heure d'arrivée : un écran redessiné en pleine marche
    /// reprend au même pas, et un écran redessiné plus tard trouve les cartes déjà posées.
    /// </summary>
    public sealed partial class CombatScreen
    {
        /// <summary>Vitesse de marche (px par seconde), longueur d'un pas (px), bascule au plus fort du pas (degrés).</summary>
        private const float WalkSpeed = 520f, WalkStep = 62f, WalkTilt = 7f;
        /// <summary>Au bout de ce temps, toutes les cartes de la table sont posées (la plus loin fait 900 px, les suivantes partent 0,16 s après).</summary>
        private const float WalkInTime = 1.9f;

        /// <summary>
        /// Fait entrer une carte (posée par Place : pivot au centre) depuis la gauche, hors cadre, jusqu'à son centre (cx, cy).
        /// start : l'heure du premier pas (repère Now). after : ce qui n'apparaît qu'une fois la carte posée (sa barre de vie).
        /// toy : le nom de jouet de la carte (CombatScreen.Toys.cs) ; une fois posée, un clic dessus la fait sauter sur place.
        /// </summary>
        /// rest : l'inclinaison de la carte une fois posée (degrés). speed : sa vitesse de marche.
        /// wake : une zone de clic posée sur la carte, qui ne répond qu'une fois la carte arrivée (sinon un survol en pleine marche la décalerait).
        /// Sans jouet, la carte n'est plus touchée une fois posée : le survol peut la soulever comme avant.
        private void WalkIn(RectTransform card, float cx, float cy, float w, float h, float start, RectTransform after = null, string toy = null,
                            float rest = 0f, float speed = WalkSpeed, Graphic wake = null)
        {
            if (card == null) return;
            float from = -w * 0.5f - 40f;
            float dist = cx - from, dur = Mathf.Max(0.05f, dist / speed);
            bool settled = false;
            CanvasGroup late = after != null ? after.gameObject.AddComponent<CanvasGroup>() : null;
            System.Action<float> pose = now =>
            {
                if (card == null) return;
                float k = Mathf.Clamp01((now - start) / dur);
                if (late != null) late.alpha = k >= 1f ? 1f : 0f;
                if (wake != null) wake.raycastTarget = k >= 1f;
                if (k >= 1f)
                {
                    if (toy == null)
                    {
                        if (settled) return;
                        settled = true;
                        card.anchoredPosition = new Vector2(cx, -cy);
                        card.localEulerAngles = new Vector3(0f, 0f, rest);
                        return;
                    }
                    float t = ToyAge(toy, now);
                    float up = t >= 0f && t < 0.34f ? 34f * Mathf.Sin(Mathf.PI * t / 0.34f) : 0f;
                    float wob = t >= 0f && t < 1f ? 6f * Mathf.Exp(-5f * t) * Mathf.Sin(30f * t) : 0f;
                    card.anchoredPosition = new Vector2(cx, -cy + up);
                    card.localEulerAngles = new Vector3(0f, 0f, rest + wob);
                    return;
                }
                float x = from + dist * k;
                // les pas qu'il reste à faire : à 0 la carte est à plat, à sa place ; le dernier pas s'amortit
                float left = dist * (1f - k) / WalkStep;
                float deg = WalkTilt * Mathf.Sin(left * Mathf.PI) * Mathf.Clamp01(left * 1.5f);
                float a = deg * Mathf.Deg2Rad;
                // elle tourne autour du coin qui touche le sol : le coin bas gauche quand l'angle est positif, le coin bas droit sinon
                float px = deg > 0f ? -w * 0.5f : w * 0.5f, py = -h * 0.5f;
                float dx = -px, dy = -py;
                float rx = dx * Mathf.Cos(a) - dy * Mathf.Sin(a), ry = dx * Mathf.Sin(a) + dy * Mathf.Cos(a);
                card.anchoredPosition = new Vector2(x + px + rx, -cy + py + ry);
                card.localEulerAngles = new Vector3(0f, 0f, deg);
            };
            pose(Now);
            _mapAnim.Add((now, st) => pose(now));
        }

        private string _arriveKey = "";
        private float _arriveAt = -100f;

        /// <summary>
        /// L'heure d'arrivée dans un lieu autre que l'hôtel : la première fois que l'écran de cette clé (le nom de sa phase) se dessine,
        /// l'heure est notée et les pas sonnent. La clé s'oublie quand la partie passe à une autre phase (DrawFlowPhase).
        /// </summary>
        private float ArrivedAt(string key)
        {
            if (key != _arriveKey) { _arriveKey = key; _arriveAt = Now; WalkInSteps(); }
            return _arriveAt;
        }

        /// <summary>Le bruit des pas de la carte de tête : un petit choc de carton à chaque bascule, une fois à l'arrivée dans le lieu.</summary>
        private void WalkInSteps()
        {
            float period = WalkStep / WalkSpeed;
            for (int k = 0; k < 8; k++) Sfx.Play("carte_pioche", 0.2f, k % 2 == 0 ? 0.92f : 1.08f, 0.12f + k * period * 1.6f);
        }
    }
}
