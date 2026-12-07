using UnityEngine;

namespace Deck.UI
{
    /// <summary>
    /// La musique de fond : charge Resources/Audio/Musique/&lt;clé&gt; s'il existe (carte_&lt;chapitre&gt;, combat_&lt;chapitre&gt;, elite, boss_&lt;chapitre&gt;,
    /// final, evenement, hotel, tribunal, fin_restes, fin_melchisedech) et l'enchaîne en fondu ; sans fichier, elle se tait.
    /// </summary>
    public sealed class MusicPlayer : MonoBehaviour
    {
        private static MusicPlayer _instance;
        private AudioSource _a, _b;
        private string _key = "";
        private float _fade = 1f;
        public const float Volume = 0.55f, FadeTime = 1.5f;

        public static string CurrentKey => _instance != null ? _instance._key : "";

        private static MusicPlayer Instance
        {
            get
            {
                if (_instance != null) return _instance;
                var go = new GameObject("Musique");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<MusicPlayer>();
                _instance._a = go.AddComponent<AudioSource>();
                _instance._b = go.AddComponent<AudioSource>();
                foreach (AudioSource s in new[] { _instance._a, _instance._b }) { s.loop = true; s.playOnAwake = false; s.volume = 0f; }
                return _instance;
            }
        }

        /// <summary>Change de musique (rien si c'est déjà celle-là). Clé vide ou fichier absent : la musique s'éteint en fondu.</summary>
        public static void Set(string key)
        {
            if (!Application.isPlaying) return;
            key ??= "";
            if (_instance != null && _instance._key == key) return;
            if (_instance == null && key.Length == 0) return;
            MusicPlayer m = Instance;
            m._key = key;
            AudioClip clip = key.Length > 0 ? Resources.Load<AudioClip>("Audio/Musique/" + key) : null;
            // L'ancienne passe sur la source B et s'éteint ; la nouvelle monte sur A.
            (m._a, m._b) = (m._b, m._a);
            m._a.Stop();
            m._a.clip = clip;
            m._a.volume = 0f;
            if (clip != null) m._a.Play();
            m._fade = 0f;
        }

        private void Update()
        {
            if (_fade >= 1f) return;
            _fade = Mathf.Min(1f, _fade + Time.unscaledDeltaTime / FadeTime);
            _a.volume = _a.clip != null ? Volume * _fade : 0f;
            _b.volume = Volume * (1f - _fade);
            if (_fade >= 1f) _b.Stop();
        }
    }
}
