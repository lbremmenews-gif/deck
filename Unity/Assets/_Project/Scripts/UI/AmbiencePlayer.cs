using System.Collections.Generic;
using UnityEngine;

namespace Deck.UI
{
    /// <summary>
    /// Le fond sonore qui joue SOUS la musique, hors combat (Loïc, 11 décembre : « il faut des sons et musiques d'ambiance »).
    /// Quatre boucles de 60 s, calculées par Audio/outils/ambiances.py, dans Resources/Audio/Ambiance :
    ///  - livre  : on lit le livre à la bougie (accueil, événements, Conseil, épreuves, tribunal) ;
    ///  - carte  : la carte de l'étage, le vent dehors contre la fenêtre ;
    ///  - hotel  : le Carole Hotel (néon derrière le mur, tuyaux, horloge du couloir) ;
    ///  - secret : les zones secrètes sous la terre (grondement, gouttes).
    /// Il suit la musique (MusicPlayer.Set appelle FollowMusic) : en combat, à la fin de partie et dans les Backrooms (leur fond
    /// est déjà le néon), il s'efface. Son volume suit le curseur BRUITAGES. Il se tait pendant un film plein écran.
    /// </summary>
    public sealed class AmbiencePlayer : MonoBehaviour
    {
        private static AmbiencePlayer _instance;
        private AudioSource _a, _b;
        private string _key = "";
        private float _fade = 1f;
        private bool _filmPause;
        public const float FadeTime = 2.5f;
        /// <summary>Part du volume des bruitages donnée au fond (les fichiers sont déjà réglés bas : vers -35 dB(A)).</summary>
        public static float Level = 1f;
        /// <summary>Faux : pas de fond sonore du tout (essais).</summary>
        public static bool On = true;

        public static string CurrentKey => _instance != null ? _instance._key : "";
        /// <summary>Pour les tests : les fonds demandés depuis le lancement, et ceux sans fichier (doit rester vide).</summary>
        public static readonly HashSet<string> Asked = new HashSet<string>(), Missing = new HashSet<string>();
        /// <summary>Pour les tests : vrai si un fond joue en ce moment, volume au-dessus de zéro, et que le jeu a ses oreilles.</summary>
        public static bool Audible => _instance != null && _instance._a.isPlaying && _instance._a.clip != null && On && Sfx.Volume > 0f && Ears.Present;

        /// <summary>Le fond qui va avec une musique (vide : pas de fond).</summary>
        public static string BedFor(string music)
        {
            if (string.IsNullOrEmpty(music)) return "";
            if (music == "menu" || music == "evenement" || music == "tribunal") return "livre";
            if (music.StartsWith("carte_")) return "carte";
            if (music == "hotel" || music == "boutique") return "hotel";
            if (music == "zone_secrete") return "secret";
            return ""; // combats, élites, gardiens, final, fins de partie, Backrooms
        }

        /// <summary>Appelé par MusicPlayer.Set : le fond change avec la musique.</summary>
        public static void FollowMusic(string music) => Set(BedFor(music));

        private static AmbiencePlayer Instance
        {
            get
            {
                if (_instance != null) return _instance;
                var go = new GameObject("Ambiance");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<AmbiencePlayer>();
                _instance._a = go.AddComponent<AudioSource>();
                _instance._b = go.AddComponent<AudioSource>();
                foreach (AudioSource s in new[] { _instance._a, _instance._b }) { s.loop = true; s.playOnAwake = false; s.volume = 0f; s.spatialBlend = 0f; s.priority = 200; }
                return _instance;
            }
        }

        /// <summary>Change de fond (rien si c'est déjà celui-là). Clé vide ou fichier absent : le fond s'éteint en fondu.</summary>
        public static void Set(string key)
        {
            if (!Application.isPlaying) return;
            key ??= "";
            if (!On) key = "";
            if (_instance != null && _instance._key == key) return;
            if (_instance == null && key.Length == 0) return;
            AmbiencePlayer m = Instance;
            m._key = key;
            AudioClip clip = key.Length > 0 ? Resources.Load<AudioClip>("Audio/Ambiance/" + key) : null;
            if (key.Length > 0) { Asked.Add(key); if (clip == null) Missing.Add(key); }
            (m._a, m._b) = (m._b, m._a);
            m._a.Stop();
            m._a.clip = clip;
            m._a.volume = 0f;
            if (clip != null)
            {
                m._a.Play();
                // la boucle reprend à un endroit au hasard : on n'entend pas toujours le même craquement en arrivant
                m._a.time = Random.Range(0f, clip.length * 0.95f);
            }
            m._fade = 0f;
        }

        private void Update()
        {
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
            if (_fade < 1f) _fade = Mathf.Min(1f, _fade + dt / FadeTime);
            float v = On ? Sfx.Volume * Level : 0f;
            _a.volume = _a.clip != null ? v * _fade : 0f;
            _b.volume = v * (1f - _fade);
            if (_fade >= 1f && _b.isPlaying) _b.Stop();
        }
    }
}
