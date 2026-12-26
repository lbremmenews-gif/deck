using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Le Lecteur, la voix off : joue Resources/Audio/VoixOff/&lt;clé&gt; s'il existe et affiche son sous-titre dans la marge.
    /// La réplique est choisie par l'hôte (ligne de journal kind « lecteur » : key = fichier, text = sous-titre, amount = durée en dixièmes).
    /// Une réplique à la fois : la nouvelle coupe l'ancienne. La musique s'efface pendant qu'il parle.
    /// </summary>
    public sealed class Narrator : MonoBehaviour
    {
        /// <summary>Volume de la voix, de 0 à 1, et affichage des sous-titres (réglages du joueur).</summary>
        public static float Volume = 1f;
        /// <summary>Loïc : « zap les voix ». Le Lecteur ne parle pas, il s'écrit : sous-titres seulement (les fichiers restent dans le dépôt).
        /// Tant que le jeu n'avait pas d'oreilles (Ears), on ne les entendait de toute façon pas ; maintenant qu'il en a, elles restent coupées.</summary>
        public static bool Voices = false;
        public static bool Subtitles = true;

        private static Narrator _instance;
        private AudioSource _source;
        private static RectTransform _layer, _box;
        private static TMP_FontAsset _font;
        private static TextMeshProUGUI _text;
        private static CanvasGroup _group;
        private static float _shownAt = -100f, _hideAt = -100f;

        public static string LastKey { get; private set; } = "";
        public static string LastSubtitle { get; private set; } = "";
        /// <summary>Répliques vraiment dites (celles qu'un film a tues ne comptent pas), pour les essais.</summary>
        public static int Spoken { get; private set; }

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

        /// <summary>La couche (étirée sur la scène 1920 x 1080) où s'écrit le sous-titre, et la police du jeu.</summary>
        public static void Bind(RectTransform layer, TMP_FontAsset font)
        {
            _layer = layer; _font = font; _box = null; _text = null; _group = null;
        }

        /// <summary>Ancienne entrée : joue la réplique sans sous-titre.</summary>
        public static bool Play(string key) => Say(key, "", 0f);

        /// <summary>Dit une réplique : le son s'il existe, le sous-titre dans tous les cas. Renvoie vrai si un son part.</summary>
        public static bool Say(string key, string subtitle, float seconds)
        {
            if (string.IsNullOrEmpty(key)) return false;
            LastKey = key; LastSubtitle = subtitle ?? "";
            if (!Application.isPlaying || FilmPlayer.Hushing || Quiet) return false; // un film plein écran joue, ou un mini-jeu de la table : le Lecteur se tait
            Spoken++;
            AudioClip clip = Voices ? Resources.Load<AudioClip>("Audio/VoixOff/" + key) : null;
            float life = Mathf.Max(seconds, 2.5f);
            bool sound = false;
            if (clip != null && Volume > 0f)
            {
                Narrator n = Instance;
                n._source.Stop();
                n._source.clip = clip;
                n._source.volume = Mathf.Clamp01(Volume);
                n._source.Play();
                life = clip.length + 0.6f;
                MusicPlayer.Duck(clip.length + 0.3f, 0.4f);
                sound = true;
            }
            else if (_instance == null) { Narrator unused = Instance; } // pour que le sous-titre s'efface tout seul
            if (Subtitles && !string.IsNullOrEmpty(subtitle)) Show(subtitle, life);
            return sound;
        }

        private static void Show(string subtitle, float life)
        {
            if (_layer == null) return;
            if (_box == null)
            {
                var go = new GameObject("Sous-titre du Lecteur", typeof(RectTransform));
                go.transform.SetParent(_layer, false);
                _box = (RectTransform)go.transform;
                _box.anchorMin = _box.anchorMax = new Vector2(0f, 1f);
                _box.pivot = new Vector2(0.5f, 0.5f);
                _box.sizeDelta = new Vector2(1180f, 84f);
                _box.anchoredPosition = new Vector2(960f, -107f); // Interface v2 : une ligne en haut au milieu, sous la barre
                // la bande : une vraie bande de papier cernée d'encre, en neuf tranches (Docs/maquette-vfx/finitions.js, 19 décembre) ;
                // elle déborde de la boîte de 8 px sur les côtés, 6 en haut et 12 en bas (son ombre). Sans la pièce : l'ancien aplat.
                Sprite band = Resources.Load<Sprite>("Ui/lecteur_bande");
                if (band != null)
                {
                    var pg = new GameObject("Papier", typeof(RectTransform));
                    pg.transform.SetParent(_box, false);
                    var prt = (RectTransform)pg.transform;
                    prt.anchorMin = Vector2.zero; prt.anchorMax = Vector2.one; prt.offsetMin = new Vector2(-8f, -12f); prt.offsetMax = new Vector2(8f, 6f);
                    var paper = pg.AddComponent<Image>();
                    paper.sprite = band; paper.type = Image.Type.Sliced; paper.raycastTarget = false;
                }
                else
                {
                    var back = go.AddComponent<Image>();
                    back.color = new Color(0.937f, 0.894f, 0.784f, 0.82f);
                    back.raycastTarget = false;
                }
                _group = go.AddComponent<CanvasGroup>();
                _group.blocksRaycasts = false; _group.interactable = false;
                var tg = new GameObject("Texte", typeof(RectTransform));
                tg.transform.SetParent(_box, false);
                var rt = (RectTransform)tg.transform;
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = new Vector2(18f, 6f); rt.offsetMax = new Vector2(-18f, -6f);
                _text = tg.AddComponent<LocText>();
                if (_font != null) _text.font = _font;
                _text.fontStyle = FontStyles.Italic;
                _text.fontSize = 24f;
                _text.color = UiKit.Ink;
                _text.alignment = TextAlignmentOptions.Center;
                _text.textWrappingMode = TextWrappingModes.Normal;
                _text.raycastTarget = false;
            }
            _box.SetAsLastSibling();
            _text.text = subtitle;
            _long = subtitle.Length > 95;
            SizeBox();
            PlaceBox();
            _shownAt = Time.realtimeSinceStartup;
            _hideAt = _shownAt + life;
        }

        /// <summary>Hors combat, la bande descend en bas de l'écran (les titres du haut restent visibles) ; en combat, sous la barre du haut.</summary>
        public static bool Bottom;
        /// <summary>Dans l'allée de la fête foraine, la bande tient entre le comptoir de la Bouche et la sortie (x 430 à 1120).</summary>
        public static bool AtFair;
        private static bool _long;

        /// <summary>Hors combat : une seule bande tout en bas (1500 × 56), le texte se resserre pour tenir sur une ou deux lignes ; en combat, sous la barre du haut.</summary>
        private static void SizeBox()
        {
            if (_box == null || _text == null) return;
            if (Bottom) { _box.sizeDelta = new Vector2(AtFair ? 690f : 1500f, 56f); _text.enableAutoSizing = true; _text.fontSizeMin = 14f; _text.fontSizeMax = 22f; }
            else
            {
                // en combat : de x 550 à 1430, à droite de la feuille des autres joueurs (x 0 à 524) ; avant, de 370 à 1550, la bande
                // passait sur le coin de la feuille et sur les reliques de la première ligne (captures du 12 décembre). Depuis le 13 décembre,
                // elle s'arrête à x 1430 : mes fioles pendent sous la barre de x 1436 à 1704 (CombatScreen.FiolesVisibles.cs).
                int lines = Mathf.Clamp(Mathf.CeilToInt((_text.text ?? "").Length / 60f), 1, 4);
                _box.sizeDelta = new Vector2(790f, 20f + 32f * lines);   // jusqu'à x 1340 : l'intention de la Main de Dieu commence à 1364
                _text.enableAutoSizing = true; _text.fontSizeMin = 18f; _text.fontSizeMax = 24f;
            }
        }

        /// <summary>Efface la phrase tout de suite (une autre réplique prend la place).</summary>
        public static void Hide() { _hideAt = Mathf.Min(_hideAt, Time.realtimeSinceStartup); }

        /// <summary>Un film plein écran commence (FilmPlayer) : la réplique en cours s'arrête et son sous-titre s'efface.</summary>
        public static void Silence()
        {
            if (_instance != null && _instance._source != null) _instance._source.Stop();
            Hide();
        }

        /// <summary>Quand la dernière phrase est apparue (temps réel).</summary>
        public static float ShownAt => _shownAt;

        /// <summary>Une phrase est à l'écran (les petites phrases du bas se cachent pendant ce temps).</summary>
        public static bool Showing => _box != null && Time.realtimeSinceStartup < _hideAt;
        /// <summary>En combat, le bas de la bande du Lecteur sur la scène (y, vers le bas) ; 0 en bas de l'écran ou sans bande.</summary>
        public static float BandBottom => _box != null && !Bottom ? 81f + _box.sizeDelta.y : 0f;

        private static void PlaceBox()
        {
            if (_box == null) return;
            SizeBox();
            float y = Bottom ? -1048f : -(81f + _box.sizeDelta.y * 0.5f); // en combat : le haut de la bande reste sous la barre
            _box.anchoredPosition = new Vector2(!Bottom ? 945f : AtFair ? 775f : 960f, y);
        }

        /// <summary>Une bulle de Salem occupe la bande du haut en combat (guide du premier joueur) : la phrase du Lecteur attend, cachée,
        /// et reprend son temps quand la bulle s'en va (retour du PC, 10 déc. : la phrase passait par-dessus la bulle).</summary>
        /// Tenu à vrai à chaque image par la bulle ; il retombe seul 0,3 s après (aucun risque de sous-titres cachés pour de bon).
        public static bool Yield
        {
            get => Time.realtimeSinceStartup < _yieldUntil;
            set => _yieldUntil = value ? Time.realtimeSinceStartup + 0.3f : 0f;
        }
        private static float _yieldUntil, _yieldLast = -1f;

        /// <summary>La même chose hors combat : la bulle de Salem est posée tout en bas, sur la ligne du Lecteur (la carte).</summary>
        public static bool YieldLow
        {
            get => Time.realtimeSinceStartup < _yieldLowUntil;
            set => _yieldLowUntil = value ? Time.realtimeSinceStartup + 0.3f : 0f;
        }
        private static float _yieldLowUntil;

        /// <summary>Un mini-jeu de la table est ouvert (CombatScreen.Live.cs) : le Lecteur se tait et sa bande s'efface, elle couvrait les noms et
        /// les bulles du bas (retour du PC, 24 décembre). Tenu à vrai à chaque image par le mini-jeu ; il retombe seul 0,3 s après.</summary>
        public static bool Quiet
        {
            get => Time.realtimeSinceStartup < _quietUntil;
            set => _quietUntil = value ? Time.realtimeSinceStartup + 0.3f : 0f;
        }
        private static float _quietUntil;

        /// <summary>Une page est ouverte par-dessus la partie (menu Échap, réglages, pioche, carte, Collection) : la bande du haut passait sur son
        /// titre (retour du PC, 24 décembre). La phrase attend, cachée, et reprend son temps à la fermeture. Tenu à vrai à chaque image par
        /// CombatScreen.Tick ; il retombe seul 0,3 s après.</summary>
        public static bool Covered
        {
            get => Time.realtimeSinceStartup < _coveredUntil;
            set => _coveredUntil = value ? Time.realtimeSinceStartup + 0.3f : 0f;
        }
        private static float _coveredUntil;

        /// <summary>Le nouvel étage attend qu'on referme la page du verdict (CombatScreen.GridStep.cs) : sa réplique attend avec lui, cachée,
        /// et reprend son temps quand il s'annonce. Tenu à vrai à chaque image ; il retombe seul 0,3 s après.</summary>
        public static bool FloorWaits
        {
            get => Time.realtimeSinceStartup < _floorUntil;
            set => _floorUntil = value ? Time.realtimeSinceStartup + 0.3f : 0f;
        }
        private static float _floorUntil;

        /// <summary>Pour les essais : la bande se voit vraiment (elle n'est ni finie, ni cachée le temps d'une page).</summary>
        public static bool DebugVisible => Showing && _group != null && _group.alpha > 0.01f;

        private void Update()
        {
            if (_group == null) return;
            PlaceBox();
            float now = Time.realtimeSinceStartup;
            if (Quiet) { _hideAt = Mathf.Min(_hideAt, now); _group.alpha = 0f; return; }
            if (((Yield || Covered) && !Bottom) || (YieldLow && Bottom) || (FloorWaits && LastKey.StartsWith("chapitre_", System.StringComparison.Ordinal)))
            {
                if (_yieldLast >= 0f && now < _hideAt) _hideAt += now - _yieldLast;
                _yieldLast = now;
                _group.alpha = 0f;
                return;
            }
            _yieldLast = -1f;
            float fin = Mathf.Clamp01((now - _shownAt) / 0.2f);
            float a = fin * Mathf.Clamp01((_hideAt - now) / 0.4f);
            _group.alpha = a;
            // la bande se pose : elle arrive de 8 px (du haut en combat, du bas hors combat) pendant qu'elle apparaît
            float q = 1f - (1f - fin) * (1f - fin);
            _box.anchoredPosition += new Vector2(0f, (Bottom ? -8f : 8f) * (1f - q));
        }
    }
}
