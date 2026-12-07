using System;
using UnityEngine;

namespace Deck.Vfx
{
    /// <summary>
    /// Joue la cinématique « la possession » (shader Deck/Possession) : avance _T de 0 à 9,5 s
    /// par pas de 1/12 s, comme le reste des animations à l'encre.
    /// Play(classe) désigne la carte : 0 rat, 1 crapaud, 2 hibou, 3 serpent.
    /// </summary>
    public sealed class PossessionCinematic : MonoBehaviour
    {
        public const float Duration = 9.5f;
        private static readonly int TimeId = Shader.PropertyToID("_T");
        private static readonly int ChosenId = Shader.PropertyToID("_Chosen");

        public Renderer target;
        [Range(0, 3)] public int chosen = 2;
        public bool playOnEnable = true;
        public bool loop;
        /// <summary>Temps où la séquence s'arrête si on ne veut pas le fondu final (8,2 s : tout est en place).</summary>
        public float holdAt = Duration;

        public event Action Finished;
        public bool IsPlaying { get; private set; }
        public float Elapsed { get; private set; }

        private MaterialPropertyBlock _block;

        private void OnEnable() { if (playOnEnable) Play(chosen); }

        public void Play(int chosenClass)
        {
            chosen = Mathf.Clamp(chosenClass, 0, 3);
            Elapsed = 0f;
            IsPlaying = true;
            Apply();
        }

        /// <summary>Affiche directement un instant de la séquence (captures, tests).</summary>
        public void Show(float time, int chosenClass)
        {
            chosen = Mathf.Clamp(chosenClass, 0, 3);
            Elapsed = Mathf.Clamp(time, 0f, Duration);
            IsPlaying = false;
            Apply();
        }

        private void Update()
        {
            if (!IsPlaying) return;
            Elapsed += Time.unscaledDeltaTime;
            float end = Mathf.Min(holdAt, Duration);
            if (Elapsed >= end)
            {
                if (loop) Elapsed = 0f;
                else { Elapsed = end; IsPlaying = false; Apply(); Finished?.Invoke(); return; }
            }
            Apply();
        }

        private void Apply()
        {
            if (target == null) return;
            _block ??= new MaterialPropertyBlock();
            target.GetPropertyBlock(_block);
            _block.SetFloat(TimeId, Mathf.Floor(Elapsed * 12f) / 12f);
            _block.SetFloat(ChosenId, chosen);
            target.SetPropertyBlock(_block);
        }
    }
}
