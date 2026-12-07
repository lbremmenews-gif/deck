using System;
using UnityEngine;

namespace Deck.Vfx
{
    /// <summary>
    /// Joue la cinématique « la possession » (shader Deck/Possession) : avance _T de 0 à 9,5 s
    /// par pas de 1/12 s, comme le reste des animations à l'encre.
    /// Play(classe) désigne la carte : 0 rat, 1 crapaud, 2 hibou, 3 serpent.
    /// Play(classe, false) joue la version des loyaux : l'œil cherche puis se referme sans choisir
    /// (la phrase des loyaux, loyalText, remplace alors celle du traître).
    /// Pilote soit un Renderer (bloc de propriétés), soit un matériau (interface).
    /// </summary>
    public sealed class PossessionCinematic : MonoBehaviour
    {
        public const float Duration = 9.5f;
        private static readonly int TimeId = Shader.PropertyToID("_T");
        private static readonly int ChosenId = Shader.PropertyToID("_Chosen");
        private static readonly int RevealId = Shader.PropertyToID("_Reveal");
        private static readonly int TextId = Shader.PropertyToID("_TextTex");

        public Renderer target;
        [Tooltip("Pour l'interface (RawImage) : le matériau à piloter directement.")]
        public Material materialTarget;
        [Range(0, 3)] public int chosen = 2;
        public bool traitor = true;
        public Texture traitorText;
        public Texture loyalText;
        public bool playOnEnable = true;
        public bool loop;
        /// <summary>Temps où la séquence s'arrête si on ne veut pas le fondu final (8,2 s : tout est en place).</summary>
        public float holdAt = Duration;

        public event Action Finished;
        public bool IsPlaying { get; private set; }
        public float Elapsed { get; private set; }

        private MaterialPropertyBlock _block;

        private void OnEnable() { if (playOnEnable) Play(chosen, traitor); }

        public void Play(int chosenClass, bool isTraitor = true)
        {
            chosen = Mathf.Clamp(chosenClass, 0, 3);
            traitor = isTraitor;
            Elapsed = 0f;
            IsPlaying = true;
            Apply();
        }

        /// <summary>Affiche directement un instant de la séquence (captures, tests).</summary>
        public void Show(float time, int chosenClass, bool isTraitor = true)
        {
            chosen = Mathf.Clamp(chosenClass, 0, 3);
            traitor = isTraitor;
            Elapsed = Mathf.Clamp(time, 0f, Duration);
            IsPlaying = false;
            Apply();
        }

        /// <summary>Arrête la séquence (le joueur l'a passée) ; Finished est appelé.</summary>
        public void Stop()
        {
            if (!IsPlaying) return;
            IsPlaying = false;
            Finished?.Invoke();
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
            float t = Mathf.Floor(Elapsed * 12f) / 12f;
            Texture text = traitor ? traitorText : loyalText;
            if (materialTarget != null)
            {
                materialTarget.SetFloat(TimeId, t);
                materialTarget.SetFloat(ChosenId, chosen);
                materialTarget.SetFloat(RevealId, traitor ? 1f : 0f);
                if (text != null) materialTarget.SetTexture(TextId, text);
            }
            if (target == null) return;
            _block ??= new MaterialPropertyBlock();
            target.GetPropertyBlock(_block);
            _block.SetFloat(TimeId, t);
            _block.SetFloat(ChosenId, chosen);
            _block.SetFloat(RevealId, traitor ? 1f : 0f);
            if (text != null) _block.SetTexture(TextId, text);
            target.SetPropertyBlock(_block);
        }
    }
}
