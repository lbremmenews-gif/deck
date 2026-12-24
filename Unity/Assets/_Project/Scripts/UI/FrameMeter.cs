using UnityEngine;

namespace Deck.UI
{
    /// <summary>
    /// La fluidité, pendant les essais seulement (« -deck-fluidite ») : toutes les 10 secondes, une ligne au journal avec les images par
    /// seconde en moyenne, la pire image et le nombre d'images lentes (plus de 33 ms). Sans l'argument, rien n'est créé.
    /// </summary>
    public sealed class FrameMeter : MonoBehaviour
    {
        private const float Span = 10f, Slow = 0.0334f;
        private float _sum, _worst;
        private int _n, _slow;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-deck-fluidite") < 0) return;
            var go = new GameObject("Mesure de fluidité");
            DontDestroyOnLoad(go);
            go.AddComponent<FrameMeter>();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _sum += dt; _n++;
            if (dt > _worst) _worst = dt;
            if (dt > Slow) _slow++;
            if (_sum < Span) return;
            Debug.Log("[FLUIDITÉ] " + (_n / _sum).ToString("0") + " images par seconde, pire image " + (_worst * 1000f).ToString("0") + " ms, " + _slow + " lentes sur " + _n
                + " (synchro " + QualitySettings.vSyncCount + ", limite " + Application.targetFrameRate + ")");
            _sum = _worst = 0f; _n = _slow = 0;
        }
    }
}
