using System.Collections;
using UnityEngine;

namespace Deck.Vfx
{
    public enum PowerVfxKind { Griffes = 0, Encre = 1, Rayons = 2, Venin = 3 }

    /// <summary>
    /// Joue l'effet d'un pouvoir autour d'une carte : une couche derrière la carte, une devant,
    /// et les réactions de la carte elle-même (sursaut, élévation, carte rongée).
    /// </summary>
    public sealed class PowerVfxPlayer : MonoBehaviour
    {
        public const float Duration = 4f;

        private static readonly int EffectId = Shader.PropertyToID("_Effect");
        private static readonly int LayerId = Shader.PropertyToID("_Layer");
        private static readonly int TimeId = Shader.PropertyToID("_T");
        private static readonly int SeedId = Shader.PropertyToID("_Seed");
        private static readonly int EatId = Shader.PropertyToID("_Eat");

        [Tooltip("Carré derrière la carte (matériau Deck/PowerVfx).")]
        public Renderer back;
        [Tooltip("Carré devant la carte (matériau Deck/PowerVfx).")]
        public Renderer front;
        [Tooltip("La carte (matériau Deck/CardInk).")]
        public Renderer card;
        public PowerVfxKind kind;
        public bool loop;

        private MaterialPropertyBlock _block;
        private MaterialPropertyBlock _cardBlock;
        private Vector3 _restPosition;
        private Vector3 _restScale;
        private Quaternion _restRotation;
        private Coroutine _running;

        public bool IsPlaying => _running != null;

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            _cardBlock = new MaterialPropertyBlock();
            if (card != null)
            {
                _restPosition = card.transform.localPosition;
                _restScale = card.transform.localScale;
                _restRotation = card.transform.localRotation;
            }
            Apply(0f, 0f);
        }

        private void OnEnable()
        {
            if (loop) Play(kind);
        }

        private void OnDisable()
        {
            _running = null;
        }

        public void Play(PowerVfxKind effect)
        {
            kind = effect;
            if (_running != null) StopCoroutine(_running);
            _running = StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            do
            {
                float seed = Random.value * 10f;
                for (float t = 0f; t < Duration; t += Time.deltaTime)
                {
                    Apply(t, seed);
                    yield return null;
                }
            } while (loop);
            Apply(0f, 0f);
            _running = null;
        }

        private void Apply(float t, float seed)
        {
            SetLayer(back, 0f, t, seed);
            SetLayer(front, 1f, t, seed);
            if (card == null) return;

            float on = Ease((t - 0.8f) / 0.5f);
            float off = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.9f, 3.7f, t));
            float step = Mathf.Floor(Time.time * 12f) / 12f;
            Vector3 offset = Vector3.zero;
            float scale = 1f, roll = 0f, eat = 0f;
            switch (kind)
            {
                case PowerVfxKind.Griffes:
                    float hit = t >= 0.95f ? Mathf.Exp(-(t - 0.95f) * 6f) : 0f;
                    offset = new Vector3(Hash(step * 3.1f) - 0.5f, Hash(step * 7.7f) - 0.5f, 0f) * (0.09f * hit);
                    roll = (Hash(step * 5.3f) - 0.5f) * 8f * hit;
                    break;
                case PowerVfxKind.Encre:
                    scale = 1f + 0.05f * Ease((t - 1.5f) / 0.5f) * (1f - off);
                    break;
                case PowerVfxKind.Rayons:
                    scale = 1f + 0.08f * on * (1f - off);
                    offset = new Vector3(0f, 0.04f * on * (1f - off), 0f);
                    break;
                case PowerVfxKind.Venin:
                    eat = Ease((t - 1.3f) / 1.3f) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.9f, 3.6f, t)));
                    roll = 1.2f * Mathf.Sin(Time.time * 2f) * on * (1f - off);
                    break;
            }
            Transform tr = card.transform;
            // Les décalages sont exprimés dans le repère de l'effet (demi-largeur du carré = 1).
            float unit = 1f;
            if (back != null)
            {
                Material m = back.sharedMaterial;
                float extent = m != null && m.HasProperty("_Extent") ? Mathf.Max(1f, m.GetFloat("_Extent")) : 1f;
                unit = back.transform.localScale.x * 0.5f / extent;
            }
            tr.localPosition = _restPosition + offset * unit;
            tr.localScale = _restScale * scale;
            tr.localRotation = _restRotation * Quaternion.Euler(0f, 0f, roll);
            card.GetPropertyBlock(_cardBlock);
            _cardBlock.SetFloat(EatId, eat);
            card.SetPropertyBlock(_cardBlock);
        }

        private void SetLayer(Renderer target, float layer, float t, float seed)
        {
            if (target == null) return;
            target.GetPropertyBlock(_block);
            _block.SetFloat(EffectId, (float)kind);
            _block.SetFloat(LayerId, layer);
            _block.SetFloat(TimeId, t);
            _block.SetFloat(SeedId, seed);
            target.SetPropertyBlock(_block);
        }

        private static float Ease(float x)
        {
            x = Mathf.Clamp01(x);
            return 1f - Mathf.Pow(1f - x, 3f);
        }

        private static float Hash(float n)
        {
            float s = Mathf.Sin(n * 127.1f) * 43758.5453f;
            return s - Mathf.Floor(s);
        }
    }
}
