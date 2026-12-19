using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Deck.UI
{
    /// <summary>
    /// Essais seulement : posé sur l'objet de l'AudioListener, il garde le son qui sort du jeu (le mélange final) pendant qu'on enregistre,
    /// puis l'écrit en WAV 16 bits. Sert aux courtes vidéos d'aperçu faites par le test au clic (lot ENL, l'Enlèvement, 11 déc.).
    /// </summary>
    public sealed class AudioTap : MonoBehaviour
    {
        private readonly List<float> _samples = new List<float>();
        private readonly object _lock = new object();
        private volatile bool _on;
        private int _channels = 2;

        public void Begin() { lock (_lock) _samples.Clear(); _on = true; }

        public void End() { _on = false; }

        private void OnAudioFilterRead(float[] data, int channels)
        {
            if (!_on) return;
            lock (_lock) { _channels = channels; _samples.AddRange(data); }
        }

        /// <summary>Écrit le son gardé ; rend sa durée en secondes.</summary>
        public float Save(string path)
        {
            float[] s;
            int ch;
            lock (_lock) { s = _samples.ToArray(); ch = Mathf.Max(1, _channels); }
            int rate = AudioSettings.outputSampleRate;
            using (var w = new BinaryWriter(File.Create(path)))
            {
                int bytes = s.Length * 2;
                w.Write(new[] { (byte)'R', (byte)'I', (byte)'F', (byte)'F' }); w.Write(36 + bytes);
                w.Write(new[] { (byte)'W', (byte)'A', (byte)'V', (byte)'E' });
                w.Write(new[] { (byte)'f', (byte)'m', (byte)'t', (byte)' ' }); w.Write(16); w.Write((short)1); w.Write((short)ch);
                w.Write(rate); w.Write(rate * ch * 2); w.Write((short)(ch * 2)); w.Write((short)16);
                w.Write(new[] { (byte)'d', (byte)'a', (byte)'t', (byte)'a' }); w.Write(bytes);
                foreach (float f in s) w.Write((short)Mathf.Clamp(Mathf.RoundToInt(f * 32767f), -32768, 32767));
            }
            return s.Length / (float)(rate * ch);
        }
    }
}
