using UnityEngine;

namespace Deck.Vfx
{
    /// <summary>
    /// Fait boucler la séquence de l'ange aux yeux : _T va de 0 à 6 secondes, puis recommence.
    /// </summary>
    [ExecuteAlways]
    public sealed class AngelLoop : MonoBehaviour
    {
        private static readonly int TId = Shader.PropertyToID("_T");

        public Renderer target;
        [Range(0.1f, 3f)] public float speed = 1f;
        public float duration = 6f;
        [Tooltip("Pause en fin de boucle (l'ange disparu) avant de recommencer.")]
        public float pause = 0.6f;

        private MaterialPropertyBlock _block;

        private void Update()
        {
            if (target == null) return;
            float time = Application.isPlaying ? Time.time : (float)(System.DateTime.Now.TimeOfDay.TotalSeconds % 3600.0);
            float cycle = duration + pause;
            SetTime(Mathf.Min((time * speed) % cycle, duration));
        }

        public void SetTime(float t)
        {
            if (target == null) return;
            _block ??= new MaterialPropertyBlock();
            target.GetPropertyBlock(_block);
            _block.SetFloat(TId, t);
            target.SetPropertyBlock(_block);
        }
    }
}
