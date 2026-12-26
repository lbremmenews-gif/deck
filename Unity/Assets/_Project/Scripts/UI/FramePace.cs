using UnityEngine;

namespace Deck.UI
{
    /// <summary>
    /// Le rythme du jeu (24 décembre) : sans lui, le jeu dessinait plus de 400 images par seconde et la carte graphique chauffait pour rien.
    /// Fenêtre active : calé sur l'écran, entre 60 et 119 images par seconde (un écran de 144 Hz en montre 72, un de 240 Hz en montre 60).
    /// Fenêtre derrière une autre : l'écran ne donne plus le rythme, une limite fixe à 60 prend le relais (la table en ligne continue).
    /// </summary>
    public sealed class FramePace : MonoBehaviour
    {
        private const int Target = 60;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            var go = new GameObject("Rythme des images");
            DontDestroyOnLoad(go);
            go.AddComponent<FramePace>();
        }

        /// <summary>Un rafraîchissement sur combien : 1 jusqu'à 119 Hz, 2 jusqu'à 179, 3 jusqu'à 239, puis 4. 59,94 Hz compte pour 60.</summary>
        public static int EveryFor(double hertz) => Mathf.Clamp(Mathf.RoundToInt((float)hertz) / Target, 1, 4);

        private void Awake() => Apply();

        // Relu à chaque image : le joueur peut changer d'écran ou de fenêtre. On n'écrit que ce qui change.
        private void Update() => Apply();

        private static void Apply()
        {
            int every = Application.isFocused ? EveryFor(Screen.currentResolution.refreshRateRatio.value) : 0;
            if (QualitySettings.vSyncCount != every) QualitySettings.vSyncCount = every;
            if (Application.targetFrameRate != Target) Application.targetFrameRate = Target;
        }
    }
}
