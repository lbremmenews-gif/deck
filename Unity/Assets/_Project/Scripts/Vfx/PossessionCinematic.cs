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
        private static readonly int Eye0Id = Shader.PropertyToID("_Eye0");
        private static readonly int Eye1Id = Shader.PropertyToID("_Eye1");

        /// <summary>La planche d'origine (Art/Cinematics/atlas_heros.png), place par place.</summary>
        public static readonly string[] DefaultSlots = { "rat", "crapaud", "hibou", "serpent" };

        public Renderer target;
        [Tooltip("Pour l'interface (RawImage) : le matériau à piloter directement.")]
        public Material materialTarget;
        [Range(0, 3)] public int chosen = 2;
        public bool traitor = true;
        public Texture traitorText;
        public Texture loyalText;
        public bool playOnEnable = true;
        [Tooltip("Les héros de la planche, place par place (vide : la planche d'origine, rat, crapaud, hibou, serpent).")]
        public string[] slots;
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

        /// <summary>Le héros de la carte désignée : celui de la planche à cette place.</summary>
        public string ChosenHero => slots != null && chosen >= 0 && chosen < slots.Length && !string.IsNullOrEmpty(slots[chosen]) ? slots[chosen] : DefaultSlots[Mathf.Clamp(chosen, 0, 3)];

        /// <summary>
        /// Les deux yeux de chaque héros sur sa carte (512 x 800, Art/Placeholders/carte_*.png, Resources/Heroes/carte_*.png) :
        /// x, y dans le repère de la carte du shader (demi-carte 0,235 x 0,366, y vers le haut) et la taille de l'œil.
        /// Relevés sur les cercles jaunes des yeux (13 décembre). Le Rat, le Serpent et le Poisson sont de profil : le premier œil
        /// se pose sur l'œil dessiné, le second, un peu plus petit, juste devant, vers le museau (Loïc : « il faut que ce soit les deux »).
        /// Le Chien : les deux yeux, celui du cache bleu compris.
        /// </summary>
        public static void EyesFor(string hero, out Vector4 e0, out Vector4 e1)
        {
            switch (hero ?? "")
            {
                case "rat": e0 = Spot(296, 253, 0.022f); e1 = Spot(343, 255, 0.018f); break;
                case "crapaud": e0 = Spot(169, 262, 0.044f); e1 = Spot(340, 262, 0.044f); break;
                case "serpent": e0 = Spot(350, 246, 0.020f); e1 = Spot(393, 238, 0.016f); break;
                case "poisson": e0 = Spot(310, 405, 0.020f); e1 = Spot(350, 398, 0.016f); break;
                case "chien": e0 = Spot(198, 252, 0.028f); e1 = Spot(313, 252, 0.028f); break;
                default: e0 = Spot(209, 256, 0.046f); e1 = Spot(302, 255, 0.046f); break; // le Hibou
            }
        }

        /// <summary>Un œil posé au pixel (px, py) d'une carte de 512 x 800, en repère du shader.</summary>
        private static Vector4 Spot(float px, float py, float size) => new Vector4((px / 512f - 0.5f) * 0.47f, (0.5f - py / 800f) * 0.732f, size, 0f);

        private void Apply()
        {
            float t = Mathf.Floor(Elapsed * 12f) / 12f;
            Texture text = traitor ? traitorText : loyalText;
            EyesFor(ChosenHero, out Vector4 e0, out Vector4 e1);
            if (materialTarget != null)
            {
                materialTarget.SetVector(Eye0Id, e0);
                materialTarget.SetVector(Eye1Id, e1);
                materialTarget.SetFloat(TimeId, t);
                materialTarget.SetFloat(ChosenId, chosen);
                materialTarget.SetFloat(RevealId, traitor ? 1f : 0f);
                if (text != null) materialTarget.SetTexture(TextId, text);
            }
            if (target == null) return;
            _block ??= new MaterialPropertyBlock();
            target.GetPropertyBlock(_block);
            _block.SetVector(Eye0Id, e0);
            _block.SetVector(Eye1Id, e1);
            _block.SetFloat(TimeId, t);
            _block.SetFloat(ChosenId, chosen);
            _block.SetFloat(RevealId, traitor ? 1f : 0f);
            if (text != null) _block.SetTexture(TextId, text);
            target.SetPropertyBlock(_block);
        }
    }
}
