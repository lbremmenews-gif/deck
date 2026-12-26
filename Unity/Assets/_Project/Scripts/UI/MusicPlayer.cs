using System.Collections.Generic;
using UnityEngine;

namespace Deck.UI
{
    /// <summary>
    /// La musique de fond : charge Resources/Audio/Musique/&lt;clé&gt; s'il existe (menu, carte_&lt;chapitre&gt;, combat_&lt;chapitre&gt;, elite,
    /// boss_&lt;chapitre&gt;, revelation, revelation_2, melchisedech, melchisedech_2, evenement, zone_secrete, mini_chambre, mini_champ, mini_etables, mini_machin, mini_seau, mini_passager, mini_cube, mini_bois, mini_chaine, mini_tricycle, mini_borgne, mini_sacre, mini_manon, hotel, boutique, tribunal, fin_restes, fin_melchisedech) et l'enchaîne
    /// en fondu ; sans fichier, elle se tait. Elle s'efface quand le Lecteur parle (Duck) et pendant un jingle (Jingle).
    /// </summary>
    public sealed class MusicPlayer : MonoBehaviour
    {
        private static MusicPlayer _instance;
        private AudioSource _a, _b, _jingle;
        private string _key = "";
        private float _fade = 1f, _fadeTime = FadeTime;
        private float _duck = 1f, _duckTarget = 1f, _duckUntil = -1f;
        public const float FadeTime = 1.5f;
        /// <summary>Volume de la musique, de 0 à 1 (réglage du joueur).</summary>
        public static float Volume = SoundSettings.MusicDefault;

        public static string CurrentKey => _instance != null ? _instance._key : "";
        public static string LastJingle { get; private set; } = "";
        /// <summary>Pour les tests : toutes les musiques demandées depuis le lancement, et celles sans fichier dans Resources/Audio/Musique (doit rester vide).</summary>
        public static readonly HashSet<string> Asked = new HashSet<string>(), Missing = new HashSet<string>();
        /// <summary>Pour les tests : vrai si une musique joue en ce moment avec un volume réglé au-dessus de zéro, et que le jeu a ses
        /// oreilles (Ears). Pour savoir si un son sort vraiment : Ears.OutputLevel().</summary>
        public static bool Audible => _instance != null && _instance._a.isPlaying && _instance._a.clip != null && Volume > 0f && Ears.Present;

        /// <summary>Pour les essais : un jingle joue ; la musique de fond joue (pas en pause).</summary>
        public static bool JinglePlaying => _instance != null && _instance._jingle.isPlaying;
        public static float JingleVolume => JinglePlaying ? _instance._jingle.volume : 0f;
        public static bool BedPlaying => _instance != null && (_instance._a.isPlaying || _instance._b.isPlaying);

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
                _instance._jingle = go.AddComponent<AudioSource>();
                foreach (AudioSource s in new[] { _instance._a, _instance._b }) { s.loop = true; s.playOnAwake = false; s.volume = 0f; }
                _instance._jingle.loop = false; _instance._jingle.playOnAwake = false;
                return _instance;
            }
        }

        /// <summary>Change de musique (rien si c'est déjà celle-là). Clé vide ou fichier absent : la musique s'éteint en fondu.</summary>
        public static void Set(string key)
        {
            if (!Application.isPlaying) return;
            key ??= "";
            AmbiencePlayer.FollowMusic(key); // le fond d'ambiance sous la musique (livre, carte, hôtel, grotte)
            if (_instance != null && _instance._key == key) return;
            if (_instance == null && key.Length == 0) return;
            MusicPlayer m = Instance;
            // vers la seconde moitié de la Révélation ou de Melchisédech (le combat s'emballe) : fondu de 2 secondes
            m._fadeTime = key == "revelation_2" || key == "melchisedech_2" ? 2f : FadeTime;
            m._key = key;
            AudioClip clip = key.Length > 0 ? Resources.Load<AudioClip>("Audio/Musique/" + key) : null;
            if (key.Length > 0) { Asked.Add(key); if (clip == null) Missing.Add(key); }
            // L'ancienne passe sur la source B et s'éteint ; la nouvelle monte sur A.
            (m._a, m._b) = (m._b, m._a);
            m._a.Stop();
            m._a.clip = clip;
            m._a.volume = 0f;
            if (clip != null) m._a.Play();
            m._fade = 0f;
        }

        /// <summary>Baisse la musique un moment (level : 0,4 pendant que le Lecteur parle, 0,5 pendant le vocal de groupe).</summary>
        public static void Duck(float seconds, float level = 0.4f)
        {
            if (!Application.isPlaying || _instance == null) return;
            _instance._duckTarget = Mathf.Clamp01(level);
            _instance._duckUntil = Mathf.Max(_instance._duckUntil, Time.realtimeSinceStartup + seconds);
        }

        /// <summary>
        /// Un jingle joué une fois par-dessus (jingle_possession, jingle_victoire, jingle_defaite, jingle_verdict) ; la musique se tait le temps qu'il passe.
        /// Renvoie faux si le fichier n'existe pas (l'appelant joue alors un bruitage à la place).
        /// </summary>
        public static bool Jingle(string key)
        {
            LastJingle = key ?? "";
            if (!Application.isPlaying || string.IsNullOrEmpty(key) || FilmPlayer.Hushing) return false;
            AudioClip clip = Resources.Load<AudioClip>("Audio/Musique/" + key);
            if (clip == null) return false;
            MusicPlayer m = Instance;
            m._jingle.Stop();
            m._jingleFadeAt = -1f;
            m._jingle.clip = clip;
            m._jingle.volume = Mathf.Clamp01(Volume * 1.3f);
            m._jingle.Play();
            Duck(clip.length, 0.08f);
            return true;
        }

        /// <summary>
        /// Un film plein écran commence (FilmPlayer) : le jingle en cours s'efface en 0,3 s, puis s'arrête. Vu sur le PC le 11 déc. :
        /// le jingle de défaite (ou de victoire) part pendant le dernier coup et la coupure nette au départ du film s'entendait.
        /// </summary>
        public static void StopJingle()
        {
            if (_instance == null || _instance._jingle == null || !_instance._jingle.isPlaying || _instance._jingleFadeAt >= 0f) return;
            _instance._jingleFadeAt = Time.realtimeSinceStartup;
            _instance._jingleFadeVol = _instance._jingle.volume;
        }

        public const float JingleFade = 0.3f;
        private float _jingleFadeAt = -1f, _jingleFadeVol;

        private void FadeJingle()
        {
            if (_jingleFadeAt < 0f || _jingle == null) return;
            float k = (Time.realtimeSinceStartup - _jingleFadeAt) / JingleFade;
            if (k >= 1f || !_jingle.isPlaying) { _jingle.Stop(); _jingleFadeAt = -1f; return; }
            _jingle.volume = _jingleFadeVol * (1f - k) * (1f - k);
        }

        private bool _filmPause;

        private void Update()
        {
            // Pendant un film plein écran, la musique est en pause et reprend où elle était ensuite
            // (une musique lancée pendant le film attend aussi la fin du film).
            FadeJingle();
            bool film = FilmPlayer.Hushing;
            if (film != _filmPause)
            {
                _filmPause = film;
                foreach (AudioSource s in new[] { _a, _b }) { if (film) s.Pause(); else s.UnPause(); }
            }
            if (film)
            {
                if (_a.isPlaying) _a.Pause();
                if (_b.isPlaying) _b.Pause();
                return;
            }
            float dt = Time.unscaledDeltaTime;
            if (_fade < 1f) _fade = Mathf.Min(1f, _fade + dt / _fadeTime);
            float target = Time.realtimeSinceStartup < _duckUntil ? _duckTarget : 1f;
            _duck = Mathf.MoveTowards(_duck, target, dt / 0.35f);
            _a.volume = _a.clip != null ? Volume * _fade * _duck : 0f;
            _b.volume = Volume * (1f - _fade) * _duck;
            if (_fade >= 1f && _b.isPlaying) _b.Stop();
        }
    }
}
