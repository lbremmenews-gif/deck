using UnityEngine;
using UnityEngine.SceneManagement;

namespace Deck.UI
{
    /// <summary>
    /// Les oreilles du jeu : un seul AudioListener, créé au lancement et gardé d'une scène à l'autre.
    /// Loïc, 11 décembre au matin, sur le zip bêta n° 3 : « pas de son, de musique quand je lance le jeu, pas de son dans l'intro ni rien ».
    /// Cause : la caméra des scènes est faite par le code (GreyboxSceneBuilder.MakeCamera) sans AudioListener, et aucune scène n'en avait.
    /// Unity jouait donc la musique, les bruitages et le son des films, mais personne ne les entendait. Les tests regardaient seulement
    /// si la musique tournait (MusicPlayer.Audible) : ils mesurent maintenant le son qui sort (OutputLevel).
    /// </summary>
    public static class Ears
    {
        private static AudioListener _ears;
        private static readonly float[] _buf = new float[1024];

        /// <summary>Vrai si les oreilles du jeu sont là et allumées.</summary>
        public static bool Present => _ears != null && _ears.isActiveAndEnabled;

        /// <summary>Le nombre d'AudioListener allumés (doit valoir 1).</summary>
        public static int Count
        {
            get
            {
                int n = 0;
                foreach (AudioListener l in Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    if (l.isActiveAndEnabled) n++;
                return n;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            Ensure();
            SceneManager.sceneLoaded -= OnScene;
            SceneManager.sceneLoaded += OnScene;
        }

        private static void OnScene(Scene s, LoadSceneMode m) => Ensure();

        /// <summary>Crée les oreilles si elles manquent ; un AudioListener venu d'une scène (une caméra) se tait, pour qu'il n'y en ait qu'un.</summary>
        public static void Ensure()
        {
            if (!Application.isPlaying) return;
            if (_ears == null)
            {
                var go = new GameObject("Oreilles du jeu (AudioListener)");
                Object.DontDestroyOnLoad(go);
                _ears = go.AddComponent<AudioListener>();
                _meter = go.AddComponent<EarsMeter>();
                Debug.Log("[SON] le jeu a ses oreilles (AudioListener) ; volume général " + AudioListener.volume.ToString("0.00"));
            }
            _ears.enabled = true;
            foreach (AudioListener l in Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (l != _ears) l.enabled = false;
            AudioListener.pause = false;
            if (AudioListener.volume <= 0.001f) AudioListener.volume = 1f;
        }


        /// <summary>Pour les tests : le plus fort niveau de sortie des 1,5 dernières secondes (une mesure seule peut tomber sur un blanc de la musique).</summary>
        public static float RecentPeak => _meter != null ? _meter.Peak : 0f;
        private static EarsMeter _meter;

        private sealed class EarsMeter : MonoBehaviour
        {
            private readonly float[] _lv = new float[90];
            private readonly float[] _at = new float[90];
            private int _i;
            public float Peak
            {
                get
                {
                    float now = Time.realtimeSinceStartup, p = 0f;
                    for (int k = 0; k < _lv.Length; k++) if (now - _at[k] <= 1.5f && _lv[k] > p) p = _lv[k];
                    return p;
                }
            }
            private void Update()
            {
                _lv[_i] = OutputLevel(); _at[_i] = Time.realtimeSinceStartup;
                _i = (_i + 1) % _lv.Length;
            }
            private string _key = "";
            private float _keyAt = -1f;
            private void LateUpdate()
            {
                // au journal, 2 s après chaque changement de musique (donc à chaque écran) : ce qui sort vraiment, pour lire un Player.log
                string k = MusicPlayer.CurrentKey ?? "";
                if (k != _key) { _key = k; _keyAt = Time.realtimeSinceStartup; }
                if (_keyAt >= 0f && Time.realtimeSinceStartup - _keyAt >= 2f)
                {
                    _keyAt = -1f;
                    Debug.Log("[SON] musique « " + _key + " » : niveau de sortie " + OutputLevel().ToString("0.0000") + " (pointe sur 1,5 s " + Peak.ToString("0.0000") + "), fond « " + AmbiencePlayer.CurrentKey + " », volume général " + AudioListener.volume.ToString("0.00"));
                }
            }
        }
        /// <summary>
        /// Pour les tests : le niveau du son qui sort vraiment vers les haut-parleurs en ce moment (moyenne quadratique des deux voies,
        /// 0 = silence). Une musique au volume par défaut donne de l'ordre de 0,01 à 0,1 ; sans oreilles, 0.
        /// </summary>
        public static float OutputLevel()
        {
            if (!Present) return 0f;
            double sum = 0; int n = 0;
            for (int ch = 0; ch < 2; ch++)
            {
                AudioListener.GetOutputData(_buf, ch);
                for (int i = 0; i < _buf.Length; i++) { sum += _buf[i] * _buf[i]; n++; }
            }
            return n > 0 ? Mathf.Sqrt((float)(sum / n)) : 0f;
        }
    }
}
