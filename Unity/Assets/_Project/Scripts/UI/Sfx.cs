using System.Collections.Generic;
using UnityEngine;

namespace Deck.UI
{
    /// <summary>
    /// Les bruitages : joue Resources/Audio/Sons/&lt;clé&gt; s'il existe, sinon ne fait rien.
    /// Les fichiers sont fabriqués par Audio/outils/bruitages.py (papier, tampon, clochette, craie).
    /// Clés : survol, clic, onglet, carte_pioche, carte_prise, carte_jouee, carte_refusee, carte_defausse, melange, energie_vide,
    /// fin_tour, debut_tour, viser, coup_1..3, gros_coup, coup_ange, ange_elan, armure, pare, armure_brisee, soin, bonus, malus,
    /// presage, presages_effaces, etourdi, grand_arcane, mort_ange, heros_tombe, heros_releve, dime, murmure, enchainement, palier,
    /// coup_de_grace, carnage, record, rempart, chemin, etape, or, achat, butin, butin_choisi, amelioration, hotel_cloche, indice,
    /// vote, vote_ouvert, vote_resultat, marteau, tribunal, accuse, possession, victoire, defaite ;
    /// jouets (CombatScreen.Toys.cs) : sonnette, cles, neon, cadre, feuilles, miaou, paupiere, toc, souffle, verre, tictac, tasse, plume ;
    /// morceaux de carte (CombatScreen.Unlock.cs, Audio/outils/bruitages_morceaux.py) : morceau_chute, morceau_pose, morceau_note, scotch,
    /// carte_tremble, carte_refaite.
    /// </summary>
    public sealed class Sfx : MonoBehaviour
    {
        /// <summary>Volume des bruitages, de 0 à 1 (réglage du joueur).</summary>
        public static float Volume = SoundSettings.SfxDefault;
        /// <summary>Pour les tests : dernière clé demandée et nombre de sons réellement partis.</summary>
        public static string LastKey { get; private set; } = "";
        public static int Played { get; private set; }
        /// <summary>Pour les essais : les six derniers bruitages vraiment joués, avec l'heure.</summary>
        public static readonly System.Collections.Generic.List<string> Recent = new System.Collections.Generic.List<string>();
        /// <summary>Pour les tests : les clés demandées par le jeu qui n'ont pas de fichier dans Resources/Audio/Sons (doit rester vide).</summary>
        public static readonly HashSet<string> Missing = new HashSet<string>();

        private static Sfx _instance;
        private AudioSource[] _pool;
        private int _next;
        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        private readonly Dictionary<string, float> _lastAt = new Dictionary<string, float>();

        private static readonly int[] Scale = { 0, 2, 4, 7, 9, 12, 14, 16, 19, 21, 24 };

        private static Sfx Instance
        {
            get
            {
                if (_instance != null) return _instance;
                var go = new GameObject("Bruitages");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<Sfx>();
                _instance._pool = new AudioSource[12];
                for (int i = 0; i < _instance._pool.Length; i++)
                {
                    AudioSource s = go.AddComponent<AudioSource>();
                    s.playOnAwake = false; s.loop = false; s.spatialBlend = 0f;
                    _instance._pool[i] = s;
                }
                return _instance;
            }
        }

        /// <summary>Joue un bruitage. pitch : 1 = normal ; delay en secondes. Renvoie vrai si un son part.</summary>
        public static bool Play(string key, float volume = 1f, float pitch = 1f, float delay = 0f)
        {
            if (string.IsNullOrEmpty(key)) return false;
            LastKey = key;
            if (!Application.isPlaying || Volume <= 0f || FilmPlayer.Hushing) return false; // un film plein écran joue : le jeu se tait
            Sfx x = Instance;
            if (!x._clips.TryGetValue(key, out AudioClip clip))
            {
                clip = Resources.Load<AudioClip>("Audio/Sons/" + key);
                x._clips[key] = clip;
            }
            if (clip == null) { Missing.Add(key); return false; }
            // le même son deux fois dans la même image ne s'additionne pas
            float now = Time.realtimeSinceStartup + delay;
            if (x._lastAt.TryGetValue(key, out float last) && Mathf.Abs(now - last) < 0.035f) return false;
            x._lastAt[key] = now;
            AudioSource s = x._pool[x._next];
            x._next = (x._next + 1) % x._pool.Length;
            s.Stop();
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume * Volume);
            s.pitch = Mathf.Clamp(pitch, 0.4f, 3f);
            if (delay > 0.001f) s.PlayDelayed(delay); else s.Play();
            Played++;
            Recent.Add(key + " à " + Time.realtimeSinceStartup.ToString("0.0") + " s"); if (Recent.Count > 6) Recent.RemoveAt(0);
            return true;
        }

        /// <summary>Le même bruitage, jamais tout à fait pareil (hauteur légèrement tirée au sort).</summary>
        public static bool Varied(string key, float volume = 1f, float spread = 0.06f, float delay = 0f)
            => Play(key, volume, 1f + Random.Range(-spread, spread), delay);

        /// <summary>Un coup : plus il est gros, plus il est grave et fort. À partir de 25, le gros coup.</summary>
        public static void Hit(int amount, bool onHero = false, float delay = 0f)
        {
            if (amount <= 0) { Varied("pare", 0.8f, 0.06f, delay); return; }
            if (amount >= 25) { Varied("gros_coup", 1f, 0.04f, delay); return; }
            float k = Mathf.Clamp01(amount / 25f);
            string key = onHero ? "coup_ange" : "coup_" + Random.Range(1, 4);
            Play(key, 0.65f + 0.35f * k, Mathf.Lerp(1.14f, 0.86f, k) + Random.Range(-0.04f, 0.04f), delay);
        }

        /// <summary>La note de l'enchaînement : elle monte à chaque carte posée (n = 2, 3, 4…).</summary>
        public static void Chain(int n)
        {
            int i = Mathf.Clamp(n - 2, 0, Scale.Length - 1);
            Play("enchainement", 0.8f, Mathf.Pow(2f, Scale[i] / 12f));
        }

        /// <summary>Une note par Marque posée sur la cible (index 0 à 3).</summary>
        public static void Presage(int index, float delay = 0f)
            => Play("presage", 0.8f, Mathf.Pow(2f, Scale[Mathf.Clamp(index, 0, 3)] / 12f), delay);
    }
}
