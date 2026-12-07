using UnityEngine;

namespace Deck.UI
{
    /// <summary>
    /// La voix off cynique : joue Resources/Audio/VoixOff/&lt;clé&gt; s'il existe, sinon ne fait rien (et n'affiche rien).
    /// Une réplique à la fois : la nouvelle coupe l'ancienne.
    /// </summary>
    public sealed class Narrator : MonoBehaviour
    {
        private static Narrator _instance;
        private AudioSource _source;

        public static string LastKey { get; private set; } = "";

        private static Narrator Instance
        {
            get
            {
                if (_instance != null) return _instance;
                var go = new GameObject("Voix off");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<Narrator>();
                _instance._source = go.AddComponent<AudioSource>();
                _instance._source.playOnAwake = false;
                return _instance;
            }
        }

        /// <summary>Joue la réplique si son fichier existe. Renvoie vrai si un son part.</summary>
        public static bool Play(string key)
        {
            if (string.IsNullOrEmpty(key) || !Application.isPlaying) return false;
            LastKey = key;
            AudioClip clip = Resources.Load<AudioClip>("Audio/VoixOff/" + key);
            if (clip == null) return false;
            Narrator n = Instance;
            n._source.Stop();
            n._source.clip = clip;
            n._source.Play();
            return true;
        }
    }
}
