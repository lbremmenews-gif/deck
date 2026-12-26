using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using KW = Deck.Rules.Flow.KeywordV;

namespace Deck.UI
{
    /// <summary>
    /// Le soleil de l'énergie et le bouton « Fin du tour » (24 décembre, confort). Le soleil tourne par à-coups tant qu'il reste de l'énergie, bat
    /// quand elle change, et pâlit à zéro : on voit du coin de l'œil si on peut encore jouer. Au survol du bouton, une bulle dit ce qu'on
    /// s'apprête à laisser (énergie, cartes jouables), avant de finir son tour trop vite.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private const float SunBeat = 0.32f;
        private Image _sun;
        private int _sunEnergy = -1;
        private float _sunAt = -10f;
        /// <summary>Pour les essais : le soleil est éteint (plus d'énergie).</summary>
        public bool DebugSunOut { get; private set; }

        /// <summary>Les rayons, dans une image à part : le chiffre, posé dessus, reste droit.</summary>
        private void BuildSun(Image orb)
        {
            _sun = Img(orb.transform, "orbe_energie", "Soleil");
            _sun.raycastTarget = false;
            Local(_sun.rectTransform, 0f, 0f, orb.rectTransform.sizeDelta.x, orb.rectTransform.sizeDelta.y);
            if (_sun.sprite == null) { _sun.enabled = false; return; }
            orb.color = new Color(1f, 1f, 1f, 0f);   // l'image du dessous ne garde que le survol
            orb.canvasRenderer.cullTransparentMesh = false;
        }

        private void TickSun(float now)
        {
            if (_sun == null || !_sun.enabled || _v == null) return;
            if (_v.energy != _sunEnergy) { if (_sunEnergy >= 0) _sunAt = now; _sunEnergy = _v.energy; }
            DebugSunOut = _v.energy <= 0 || _v.endedTurn || _v.downed;
            _sun.color = Color.Lerp(_sun.color, DebugSunOut ? new Color(0.68f, 0.65f, 0.62f, 1f) : Color.white, 0.18f);
            if (!DebugSunOut) _sun.rectTransform.localEulerAngles = new Vector3(0f, 0f, -Mathf.Floor(now * 8f) * 0.5f % 360f);
            float u = Mathf.Clamp01((now - _sunAt) / SunBeat), k = 1f + 0.16f * Mathf.Sin(u * Mathf.PI);
            _sun.rectTransform.localScale = new Vector3(k, k, 1f);
            _energyT.rectTransform.localScale = new Vector3(k, k, 1f);
        }

        /// <summary>Au survol de « Fin du tour » : ce qu'il me reste à jouer, puis ce que fait le bouton.</summary>
        private List<KW> EndTurnTip()
        {
            var l = new List<KW>();
            if (_v == null || _v.phase != "Combat" || (_v.hasFlow && _v.flow != null && _v.flow.combat != null && _v.flow.combat.iAmBoss)) return l;
            int cards = _v.hand.Count(c => c.playable);
            if (!_v.endedTurn && !_v.downed && cards > 0)
                l.Add(new KW { id = "", name = "Tu peux encore jouer", text = "Énergie : " + _v.energy + ". Cartes jouables : " + cards + ".", classId = "" });
            l.Add(new KW { id = "", name = "Fin du tour", text = "Quand toute la table a fini, les anges jouent.", classId = "" });
            return l;
        }
    }
}
