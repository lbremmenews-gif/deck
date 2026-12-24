using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    // Ombre et lumière du combat (20 décembre, polir ; Loïc : « des effets de jeu d'ombre et de lumière, des shaders… » et les
    // bêta-testeurs : « parfois un peu trop austère »). Deux Images plein écran, chacune avec son shader (Resources/Shaders) :
    //  - « Rayons du Paradis » (Deck/UI/LivreRayons), juste au-dessus du décor, derrière les cartes : quelques rais dorés très pâles
    //    tombent du ciel et glissent lentement ;
    //  - « Ombre de la table » (Deck/UI/LivreOmbre), aussi dans les lieux des événements, sous les fenêtres : en multiplication (il ne peut qu'assombrir, jamais blanchir),
    //    une ombre chaude sur les bords et une flaque de lumière de bougie qui suit doucement la souris.
    // Seulement en combat, fondu d'une seconde. Coupé pendant les essais « -deck- » (captures inchangées) sauf « -deck-lumiere ».
    // Sans les shaders (ou s'ils ne compilent pas), rien n'est posé.
    public partial class CombatScreen
    {
        private RectTransform _raysLayer, _shadeLayer;
        private Image _rays, _shade;
        private Material _raysMat, _shadeMat;
        private bool _lightTried;
        private float _lightA, _raysA, _lightX = 0.5f;
        public static bool LightForce;
        /// <summary>Pour l'essai : force à l'écran des rayons et de l'ombre (0 à 1), et si les deux shaders ont été trouvés.</summary>
        public static float DebugLightAlpha;
        public static bool DebugLightReady;

        private static Shader FindUiShader(string res, string name)
        {
            Shader s = Resources.Load<Shader>("Shaders/" + res);
            if (s == null) s = Shader.Find(name);
            return s != null && s.isSupported ? s : null;
        }

        private void BuildLight()
        {
            if (_lightTried || _stage == null) return;
            _lightTried = true;
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-deck-lumiere") >= 0) LightForce = true;
            Shader rays = FindUiShader("LivreRayons", "Deck/UI/LivreRayons");
            Shader shade = FindUiShader("LivreOmbre", "Deck/UI/LivreOmbre");
            if (rays == null || shade == null) { Debug.Log("[LUMIÈRE] shaders introuvables : rayons " + (rays != null) + ", ombre " + (shade != null)); return; }
            _raysMat = new Material(rays); _shadeMat = new Material(shade);

            _raysLayer = Layer("Rayons du Paradis");
            if (_back != null) _raysLayer.SetSiblingIndex(_back.GetSiblingIndex() + 1);
            _rays = _raysLayer.gameObject.AddComponent<Image>();
            _rays.material = _raysMat; _rays.raycastTarget = false; _rays.color = new Color(1f, 1f, 1f, 0f);

            _shadeLayer = Layer("Ombre de la table");
            _shade = _shadeLayer.gameObject.AddComponent<Image>();
            _shade.material = _shadeMat; _shade.raycastTarget = false; _shade.color = new Color(1f, 1f, 1f, 0f);
            _raysLayer.gameObject.SetActive(false); _shadeLayer.gameObject.SetActive(false);
            DebugLightReady = true;
        }

        /// <summary>Dit à ImageFx où l'on est (combat, lieu d'événement, Backrooms, combat final) et si mon héros est à terre (couleurs éteintes).</summary>
        private void TellImageFx()
        {
            if (_v == null || !Application.isPlaying) return;
            bool fight = _v.phase == "Combat" && !OverScreen && _stepLayer == null;
            if (fight)
            {
                bool down = false;
                foreach (UnitW uw in _unitsById.Values) if (uw.mine) { down = uw.dead; break; }
                ImageFx.Here(_fusedClass.Length > 0 ? ImageFx.Place.Paradise : ImageFx.Place.Combat, down ? 0.55f : 0f);
            }
            else if (Flow != null && (Deck.Rules.Flow.FlowPhase)Flow.phase == Deck.Rules.Flow.FlowPhase.Event)
                ImageFx.Here(DebugBackroomsRoom ? ImageFx.Place.Backrooms : ImageFx.Place.Scene);
        }

        private void TickLight(float now, float dt)
        {
            TellImageFx();
            if (!_lightTried) BuildLight();
            if (_shade == null) return;
            bool allowed = !OverScreen && _stepLayer == null && !_colOpen && (LightForce || !TestArgs);
            bool fight = allowed && _v != null && _v.phase == "Combat";
            // les lieux des événements (laverie, Backrooms…) : seulement l'ombre et la bougie, pas les rayons du Paradis
            bool scene = allowed && !fight && Flow != null && (Deck.Rules.Flow.FlowPhase)Flow.phase == Deck.Rules.Flow.FlowPhase.Event;
            float k = Application.isPlaying ? 1f - Mathf.Exp(-dt * 3f) : 1f;
            _lightA = Mathf.Lerp(_lightA, fight || scene ? 1f : 0f, k);
            if (_lightA < 0.003f && !fight && !scene) _lightA = 0f;
            _raysA = Mathf.Lerp(_raysA, fight ? 1f : 0f, k);
            DebugLightAlpha = _lightA;
            bool show = _lightA > 0f;
            if (_raysLayer.gameObject.activeSelf != show) { _raysLayer.gameObject.SetActive(show); _shadeLayer.gameObject.SetActive(show); }
            if (!show) return;

            // l'ombre reste sous les fenêtres (bulles, menus) : elle n'assombrit que la table et ce qui est posé dessus
            if (_popup != null && _popup.parent == _shadeLayer.parent)
            {
                int si = _shadeLayer.GetSiblingIndex(), pi = _popup.GetSiblingIndex();
                if (si > pi) _shadeLayer.SetSiblingIndex(pi);                 // passe juste sous les fenêtres
                else if (si < pi - 1) _shadeLayer.SetSiblingIndex(pi - 1);    // remonte juste sous elles (tout ce qui est posé dessus est ombré)
            }
            var mouse = UnityEngine.InputSystem.Mouse.current;
            float mx = mouse != null && Application.isPlaying && UnityEngine.Screen.width > 0 ? Mathf.Clamp01(mouse.position.ReadValue().x / UnityEngine.Screen.width) : 0.5f;
            _lightX = Mathf.Lerp(_lightX, Mathf.Lerp(0.5f, mx, 0.35f), 1f - Mathf.Exp(-dt * 1.2f)); // la bougie suit de loin, sans courir
            _shadeMat.SetVector("_Light", new Vector4(_lightX, 0.5f, 0.66f, 0.8f));
            _shade.color = new Color(1f, 1f, 1f, 0.8f * _lightA);
            _rays.color = new Color(1f, 1f, 1f, Mathf.Min(_lightA, _raysA));
        }
    }
}
