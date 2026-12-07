using UnityEngine;

namespace Deck.Vfx
{
    /// <summary>
    /// Donne aux shaders un temps « saccadé » (12 images par seconde par défaut) :
    /// c'est lui qui fait trembler le trait comme un dessin animé à la main.
    /// Un seul dans la scène suffit.
    /// </summary>
    [ExecuteAlways]
    public sealed class InkClock : MonoBehaviour
    {
        private static readonly int InkStepId = Shader.PropertyToID("_InkStep");

        [Range(4f, 24f)] public float framesPerSecond = 12f;

        private void Update()
        {
            float time = Application.isPlaying ? Time.time : (float)(System.DateTime.Now.TimeOfDay.TotalSeconds % 3600.0);
            Shader.SetGlobalFloat(InkStepId, Mathf.Floor(time * framesPerSecond) / framesPerSecond);
        }
    }
}
