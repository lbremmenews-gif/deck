using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    // « L'encre de la blessure » : quand mon héros perd sa vie, la page du Livre boit de l'encre par ses bords.
    // Trois taches (Resources/Ui/encre_blessure_1..3, dessinées par Docs/maquette-vfx/blessure.js) posées entre le décor
    // et l'encre des cartes : elles ne tachent que le papier, jamais une carte ni la table. Rien au-dessus de 60 % de vie.
    // Plus la vie baisse, plus la tache respire lentement, comme un cœur. Jamais de blanc : seulement de l'encre sombre.
    public partial class CombatScreen
    {
        private RectTransform _woundLayer;
        private readonly Image[] _wound = new Image[3];
        private readonly float[] _woundA = new float[3];
        private bool _woundTried;
        public static float DebugWoundRatio = -1f;    // vie montrée de mon héros (0..1), -1 hors combat
        public static float DebugWoundAlpha;          // somme des trois taches à l'écran
        public static float DebugWoundForce = -1f;    // essai : force la vie lue (0..1), -1 = vraie vie

        private void BuildWound()
        {
            if (_woundTried || _stage == null || _art == null) return;
            _woundTried = true;
            _woundLayer = Layer("Encre de la blessure");
            if (_back != null) _woundLayer.SetSiblingIndex(_back.GetSiblingIndex());
            for (int i = 0; i < 3; i++)
            {
                Sprite s = _art.Ui("encre_blessure_" + (i + 1));
                if (s == null) continue;
                RectTransform rt = UiKit.Rect("Tache " + (i + 1), _woundLayer);
                UiKit.Stretch(rt);
                Image img = rt.gameObject.AddComponent<Image>();
                img.sprite = s;
                img.raycastTarget = false;
                img.color = new Color(1f, 1f, 1f, 0f);
                _wound[i] = img;
            }
            _woundLayer.gameObject.SetActive(false);
        }

        // Force de chaque tache selon la vie : la 1re monte de 60 % à 35 %, la 2e de 40 % à 15 %, la 3e de 20 % à 0.
        private static float WoundStage(float r, float from, float to) => Mathf.Clamp01((from - r) / (from - to));

        private void TickWound(float now, float dt)
        {
            if (!_woundTried) BuildWound();
            if (_woundLayer == null) return;
            float r = -1f;
            bool fight = _v != null && _v.phase == "Combat" && !OverScreen && _stepLayer == null;
            if (fight)
                foreach (UnitW uw in _unitsById.Values)
                    if (uw.mine) { r = uw.dead ? 0f : Mathf.Clamp01(uw.shown); break; }
            if (DebugWoundForce >= 0f && fight) r = DebugWoundForce;
            DebugWoundRatio = r;

            float[] want = new float[3];
            if (r >= 0f)
            {
                want[0] = WoundStage(r, 0.60f, 0.35f);
                want[1] = WoundStage(r, 0.40f, 0.15f);
                want[2] = WoundStage(r, 0.20f, 0.00f);
                // battement : lent et léger à mi-vie, plus net quand il ne reste presque rien (≈ 50 à 80 battements par minute)
                float low = WoundStage(r, 0.45f, 0.05f);
                float bpm = Mathf.Lerp(50f, 80f, low);
                float beat = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(now * bpm / 60f * Mathf.PI * 2f)), 6f);
                float amp = Mathf.Lerp(0.04f, 0.12f, low);
                for (int i = 0; i < 3; i++) want[i] = Mathf.Clamp01(want[i] * (1f - amp + amp * 2f * beat));
            }

            float sum = 0f;
            float k = 1f - Mathf.Exp(-dt * 2.5f); // l'encre gagne la page en une seconde environ, jamais d'un coup
            for (int i = 0; i < 3; i++)
            {
                _woundA[i] = Mathf.Lerp(_woundA[i], want[i], Application.isPlaying ? k : 1f);
                if (_woundA[i] < 0.004f && want[i] <= 0f) _woundA[i] = 0f;
                if (_wound[i] != null) _wound[i].color = new Color(1f, 1f, 1f, _woundA[i]);
                sum += _woundA[i];
            }
            DebugWoundAlpha = sum;
            bool show = sum > 0f;
            if (_woundLayer.gameObject.activeSelf != show) _woundLayer.gameObject.SetActive(show);
        }
    }
}
