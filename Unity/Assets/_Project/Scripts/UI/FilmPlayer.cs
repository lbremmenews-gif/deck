using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Deck.Authority;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Deck.UI
{
    /// <summary>
    /// Les films dessinés du jeu (demandes de Loïc des 9 et 10 décembre ; atelier : Docs/maquette-vfx/cinematiques) :
    /// l'intro muette après la désignation du possédé, la fusion au début du combat final, la fin quand les Restes battent
    /// Melchisédech, la Révélation en plein combat. Le passage d'un étage à l'autre (12 décembre) : la page du Livre se tourne. Un MP4 par version (H.264 1080p, son dedans) dans StreamingAssets/Cinematiques,
    /// lu plein écran par-dessus tout le jeu. On le passe en restant appuyé 2 s (clic, Échap, Espace, Entrée, toucher), après les 2 premières secondes.
    /// Pendant un film, la musique du jeu est en pause (elle reprend où elle était), les bruitages et le Lecteur se taisent,
    /// les robots et le décompte de la boule attendent.
    /// Tout ce qui cloche (fichier absent, illisible, vidéo bloquée) rend la main au jeu : un film ne bloque jamais une partie.
    /// </summary>
    public sealed class FilmPlayer : MonoBehaviour
    {
        /// <summary>On ne peut passer un film qu'après ce délai (secondes), comme la cinématique de la possession.</summary>
        public const float SkipDelay = 2f;
        private const float FadeIn = 0.3f, FadeOut = 0.4f, PrepareLimit = 6f, StallLimit = 4f;

        private enum State { Idle, Preparing, Playing, Fading }

        private static FilmPlayer _instance;
        private static bool? _enabled;

        /// <summary>
        /// Faux : aucun film. Coupés par -deck-sans-films et pendant les essais automatiques (switchs des tests ci-dessous, mode batch) ;
        /// -deck-films les force (pour les voir pendant un essai).
        /// </summary>
        public static bool Enabled
        {
            get { if (_enabled == null) _enabled = ReadSwitches(); return _enabled.Value; }
            set => _enabled = value;
        }

        /// <summary>Un film est à l'écran, fondu de sortie compris : le jeu ne prend aucune entrée.</summary>
        public static bool Playing => _instance != null && _instance._state != State.Idle;
        /// <summary>Un film se prépare ou joue (pas pendant le fondu de sortie) : la musique est en pause, bruitages et Lecteur se taisent.</summary>
        public static bool Hushing => _instance != null && (_instance._state == State.Preparing || _instance._state == State.Playing);
        /// <summary>Le film à l'écran (vide sinon).</summary>
        public static string Current => Playing ? _instance._name : "";
        /// <summary>Pour les essais et le journal : le dernier film lancé, et combien depuis le démarrage.</summary>
        public static string LastStarted { get; private set; } = "";
        public static int Started { get; private set; }
        /// <summary>Pour les essais : où en est le film à l'écran, en secondes.</summary>
        public static float DebugTime => Playing ? (float)_instance._vp.time : 0f;

        public static string Folder => Path.Combine(Application.streamingAssetsPath, "Cinematiques");
        public static string PathOf(string name) => Path.Combine(Folder, name + ".mp4");

        /// <summary>Le fichier de ce film est là.</summary>
        public static bool Has(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            try { return File.Exists(PathOf(name)); }
            catch (Exception) { return false; }
        }

        /// <summary>
        /// Lance un film plein écran. Faux, et rien ne se passe, si les films sont coupés, si le fichier manque ou si un film joue déjà.
        /// onDone part une seule fois, quand le film finit, est passé ou échoue (au début du fondu de sortie, pour que l'écran suivant
        /// se dessine dessous).
        /// </summary>
        public static bool Play(string name, Action onDone)
        {
            if (!Application.isPlaying || !Enabled || Playing || !Has(name)) return false;
            try { Instance.Begin(name, onDone); }
            catch (Exception e)
            {
                Debug.LogWarning("[FILM] impossible de lancer " + name + " : " + e.Message);
                if (_instance != null) _instance.Teardown();
                return false;
            }
            return true;
        }

        /// <summary>Passe le film (comme un clic du joueur ; les tests s'en servent).</summary>
        public static void Skip() { if (_instance != null) _instance.Finish("passé"); }

        /// <summary>Coupe tout de suite, sans fondu ni rappel (nouvelle partie, retour au titre).</summary>
        public static void Stop() { if (_instance != null) _instance.Teardown(); }

        /// <summary>Le son des films suit les curseurs. 0,55 et 0,8 sont une échelle fixe (pas les volumes de départ) : avec ceux-ci, le film sort à 0,27.</summary>
        private static float Volume => Mathf.Clamp01(0.5f * Mathf.Max(MusicPlayer.Volume / 0.55f, Sfx.Volume / 0.8f));

        private static bool ReadSwitches()
        {
            string[] args;
            try { args = Environment.GetCommandLineArgs(); }
            catch (Exception) { args = Array.Empty<string>(); }
            if (args.Contains("-deck-sans-films")) return false;
            if (args.Contains("-deck-films")) return true;
            if (args.Contains("-foire")) return false;   // essai de la fête foraine : l'intro passerait par-dessus la fête
            if (Application.isBatchMode) return false;
            string[] tests = { "-deck-click-test", "-deck-click-lots", "-deck-clickguest", "-deck-autotest", "-deck-shots", "-deck-netshot",
                               "-deck-tableshot", "-deck-winshot", "-deck-title-shots", "-deck-nom-test", "-deck-solo-test", "-deck-hostauto", "-deck-watch" };
            return !args.Any(a => tests.Contains(a));
        }

        // ------------------------------------------------------------ lecteur

        private State _state = State.Idle;
        private string _name = "";
        private Action _onDone;
        private float _clock, _stall, _length;
        private double _lastTime;
        private Canvas _canvas;
        private CanvasGroup _group;
        private RawImage _image;
        private GameObject _hint;
        private readonly SkipHold _skip = new SkipHold();
        private VideoPlayer _vp;
        private AudioSource _audio;
        private RenderTexture _rt;
        private FilmWords _words;   // les mots du film dans la langue du jeu (rien en français)

        private static FilmPlayer Instance
        {
            get
            {
                if (_instance != null) return _instance;
                var go = new GameObject("Films", typeof(RectTransform));
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<FilmPlayer>();
                _instance.Build();
                return _instance;
            }
        }

        private void Build()
        {
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 32000; // par-dessus tout : jeu, bulles de Salem, sous-titres, menu
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            _group = gameObject.AddComponent<CanvasGroup>();

            // fond d'encre qui prend tous les clics : rien ne se clique sous le film ; bandes noires si l'écran n'est pas en 16/9
            RectTransform back = UiKit.Rect("Fond du film", transform);
            UiKit.Stretch(back);
            var backImg = back.gameObject.AddComponent<Image>();
            backImg.color = UiKit.Ink;
            backImg.raycastTarget = true;

            RectTransform screen = UiKit.Rect("Film", transform);
            UiKit.Stretch(screen);
            _image = screen.gameObject.AddComponent<RawImage>();
            _image.raycastTarget = false;
            _image.enabled = false;
            var fit = screen.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 16f / 9f;

            RectTransform tag = UiKit.Rect("Passer", transform);
            UiKit.Anchor(tag, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-470, 18), new Vector2(-24, 58));
            var tagImg = tag.gameObject.AddComponent<Image>();
            tagImg.color = new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.6f);
            tagImg.raycastTarget = false;
            // le rond à gauche se remplit tant qu'on reste appuyé ; la consigne à sa droite
            _skip.AttachRing(tag, 26f, 20f, 28f, UiKit.Cream);
            TextMeshProUGUI t = UiKit.Text(tag, SkipHold.Hint, 20, UiKit.Cream, FontStyles.Italic);
            t.alignment = TextAlignmentOptions.MidlineLeft;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            UiKit.Anchor(t.rectTransform, Vector2.zero, Vector2.one, new Vector2(48, 0), new Vector2(-8, 0));
            // l'étiquette se serre autour du rond et de la consigne
            float tagW = 48f + Mathf.Ceil(t.Measure(SkipHold.Hint).x) + 18f;
            UiKit.Anchor(tag, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-24f - tagW, 18), new Vector2(-24, 58));
            _hint = tag.gameObject;
            _hint.SetActive(false);

            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.loop = false;
            _audio.spatialBlend = 0f;
            _audio.ignoreListenerPause = true;

            _vp = gameObject.AddComponent<VideoPlayer>();
            _vp.playOnAwake = false;
            _vp.isLooping = false;
            _vp.source = VideoSource.Url;
            _vp.renderMode = VideoRenderMode.RenderTexture;
            _vp.audioOutputMode = VideoAudioOutputMode.AudioSource;
            _vp.skipOnDrop = true;
            _vp.waitForFirstFrame = true;
            _vp.prepareCompleted += OnPrepared;
            _vp.loopPointReached += OnEnded;
            _vp.errorReceived += OnError;
            _canvas.enabled = false;
        }

        private void Begin(string name, Action onDone)
        {
            _name = name;
            _onDone = onDone;
            _clock = 0f; _stall = 0f; _length = 0f; _lastTime = -1.0;
            LastStarted = name;
            Started++;
            if (_rt == null)
            {
                _rt = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32) { name = "Film" };
                _rt.Create();
            }
            // la dernière image du film précédent ne doit pas réapparaître
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = _rt;
            GL.Clear(false, true, UiKit.Ink);
            RenderTexture.active = prev;
            _image.texture = _rt;
            _image.enabled = false;
            _hint.SetActive(false);
            _skip.Reset();
            _words?.Remove();
            _words = FilmWords.For(_image.rectTransform, name);
            _group.alpha = 0f;
            _group.blocksRaycasts = true;
            _canvas.enabled = true;
            _audio.volume = Volume;
            _state = State.Preparing;
            _vp.url = PathOf(name);
            _vp.targetTexture = _rt;
            _vp.controlledAudioTrackCount = 1;
            _vp.EnableAudioTrack(0, true);
            _vp.SetTargetAudioSource(0, _audio);
            Narrator.Silence(); // la réplique en cours du Lecteur ne parle pas par-dessus le film
            MusicPlayer.StopJingle();
            _vp.Prepare();
            Debug.Log("[FILM] début : " + name);
        }

        private void OnPrepared(VideoPlayer source)
        {
            if (source != _vp || _state != State.Preparing) return;
            _length = (float)_vp.length;
            _state = State.Playing;
            _vp.Play();
        }

        private void OnEnded(VideoPlayer source) { if (source == _vp) Finish(null); }

        private void OnError(VideoPlayer source, string message)
        {
            if (source != _vp) return;
            Debug.LogWarning("[FILM] erreur de lecture (" + _name + ") : " + message);
            Finish("erreur");
        }

        private void Update()
        {
            if (_state == State.Idle) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f); // une pause de l'appli ne compte pas comme une vidéo bloquée
            _clock += dt;
            // pendant un film, le décompte de la boule ne court pas (l'hôte et l'écran)
            ArcanaAuthority.BallClock.HoldUntil = Mathf.Max(ArcanaAuthority.BallClock.HoldUntil, Time.unscaledTime + 1f);
            switch (_state)
            {
                case State.Preparing:
                    _group.alpha = Mathf.Min(1f, _group.alpha + dt / FadeIn);
                    if (_clock > PrepareLimit) Finish("pas prêt à temps");
                    break;
                case State.Playing:
                {
                    _group.alpha = Mathf.Min(1f, _group.alpha + dt / FadeIn);
                    _audio.volume = Volume;
                    if (!_image.enabled && _vp.isPlaying && _vp.frame > 0) _image.enabled = true; // pas d'image blanche avant la première
                    double t = _vp.time;
                    _words?.At(_vp.frame > 0 && _vp.frameRate > 0f ? _vp.frame / (double)_vp.frameRate : t); // l'image qu'on voit, pas l'horloge
                    if (t > _lastTime + 0.001) { _lastTime = t; _stall = 0f; }
                    else _stall += dt;
                    if (_stall > StallLimit) { Finish("vidéo bloquée"); break; }
                    if (_length > 0f && _clock > _length + 6f) { Finish("trop long"); break; }
                    bool canSkip = _clock >= SkipDelay;
                    if (_hint.activeSelf != canSkip) _hint.SetActive(canSkip);
                    // rester appuyé deux secondes (clic, Espace, Entrée, Échap) : le rond se remplit, puis le film passe
                    if (_skip.Tick(dt, canSkip)) Finish("passé");
                    break;
                }
                case State.Fading:
                    _group.alpha = Mathf.Max(0f, _group.alpha - dt / FadeOut);
                    _audio.volume = Volume * _group.alpha;
                    if (_group.alpha <= 0f) Teardown();
                    break;
            }
        }

        /// <summary>Le film s'arrête (fin, passé, erreur) : fondu de sortie, et l'écran suivant se dessine dessous.</summary>
        private void Finish(string why)
        {
            if (_state == State.Idle || _state == State.Fading) return;
            _state = State.Fading;
            Debug.Log("[FILM] fin" + (why != null ? " (" + why + ")" : "") + " : " + _name);
            _hint.SetActive(false);
            _skip.Reset();
            Action done = _onDone;
            _onDone = null;
            try { done?.Invoke(); }
            catch (Exception e) { Debug.LogException(e); }
        }

        private void Teardown()
        {
            _state = State.Idle;
            _onDone = null;
            try
            {
                if (_vp != null) _vp.Stop();
                if (_audio != null) _audio.Stop();
            }
            catch (Exception e) { Debug.LogWarning("[FILM] arrêt : " + e.Message); }
            _words?.Remove();
            _words = null;
            if (_image != null) _image.enabled = false;
            if (_group != null) { _group.alpha = 0f; _group.blocksRaycasts = false; }
            if (_canvas != null) _canvas.enabled = false;
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
            if (_rt != null) { _rt.Release(); Destroy(_rt); _rt = null; }
        }
    }

    /// <summary>
    /// Le nom du fichier de chaque film, d'après les héros de la table (voir lot.py dans l'atelier) :
    /// intro_&lt;clé&gt;, fusion_&lt;clé&gt;_&lt;possédé&gt;, fin_&lt;clé&gt;_&lt;possédé&gt;, revelation_&lt;clé&gt;_&lt;possédé&gt;,
    /// delivrance_&lt;clé&gt;_&lt;démasqué&gt; (le possédé démasqué au tribunal ou au Jugement),
    /// defaite_&lt;clé&gt;_&lt;possédé&gt; (Melchisédech l'emporte), pacte_&lt;clé&gt; et pacte_signe_&lt;classe&gt; (le Diable de la chambre 145).
    /// porte_&lt;clé&gt; et porte_cloche_&lt;clé&gt; (la Porte de l'étage change de place).
    /// La clé : les quatre classes de la table dans l'ordre serpent, crapaud, rat, hibou, poisson, chien, jointes par « - ».
    /// Une version manque : celle des quatre héros d'entrée sert (si le possédé en fait partie), sinon pas de film.
    /// </summary>
    public static class FilmNames
    {
        public static readonly string[] Order = { "serpent", "crapaud", "rat", "hibou", "poisson", "chien" };
        public const string BaseKey = "serpent-crapaud-rat-hibou";

        /// <summary>La clé d'une table de quatre héros différents (null sinon).</summary>
        public static string Key(IEnumerable<string> classIds)
        {
            var set = new HashSet<string>();
            if (classIds != null) foreach (string c in classIds) if (!string.IsNullOrEmpty(c)) set.Add(ArcanaAuthority.ToArcana(c));
            return set.Count == 4 ? string.Join("-", Order.Where(set.Contains)) : null;
        }

        public static string Intro(IEnumerable<string> classIds)
        {
            string k = Key(classIds);
            return k != null && FilmPlayer.Has("intro_" + k) ? "intro_" + k : "intro_" + BaseKey;
        }

        public static string Fusion(IEnumerable<string> classIds, string possessed) => Pick("fusion_", classIds, possessed);
        public static string Fin(IEnumerable<string> classIds, string possessed) => Pick("fin_", classIds, possessed);
        public static string Revelation(IEnumerable<string> classIds, string hero) => Pick("revelation_", classIds, hero);
        public static string Delivrance(IEnumerable<string> classIds, string freed) => Pick("delivrance_", classIds, freed);
        public static string Defaite(IEnumerable<string> classIds, string possessed) => Pick("defaite_", classIds, possessed);

        /// <summary>
        /// Le passage d'un étage à l'autre : passage_&lt;clé&gt;_&lt;étage d'arrivée, compté à partir de 1&gt;_&lt;lieu, 1 à 6&gt;.
        /// Le film porte le numéro et le nom de l'étage où la table arrive. Sans version pour cette table : celle des quatre héros de départ.
        /// </summary>
        public static string Passage(IEnumerable<string> classIds, int floor, int theme)
        {
            string tail = "_" + floor + "_" + theme;
            string k = Key(classIds);
            return k != null && FilmPlayer.Has("passage_" + k + tail) ? "passage_" + k + tail : "passage_" + BaseKey + tail;
        }

        /// <summary>
        /// Le pacte du Diable de la chambre 145 : pacte_&lt;clé&gt; pour toute la table en quittant l'hôtel (l'acheteur n'y est qu'une ombre,
        /// la table de l'aube a ses quatre héros) ; sans version pour cette table, celle des quatre héros de départ.
        /// </summary>
        public static string Pacte(IEnumerable<string> classIds)
        {
            string k = Key(classIds);
            return k != null && FilmPlayer.Has("pacte_" + k) ? "pacte_" + k : "pacte_" + BaseKey;
        }

        /// <summary>
        /// La Porte de l'étage change de place (demande de Loïc, 19 décembre) : porte_&lt;clé&gt; quand quelqu'un l'a voulu (le possédé, un pacte,
        /// une case faussée : l'œil de Melchisédech l'emporte au bout de trois fils), porte_cloche_&lt;clé&gt; quand la table a sonné la Cloche
        /// (la Porte s'enfuit sur deux jambes). Aucun des deux ne montre la carte ni la nouvelle place.
        /// Sans version pour cette table : celle des quatre héros de départ.
        /// </summary>
        public static string Porte(IEnumerable<string> classIds, bool bell)
        {
            string head = bell ? "porte_cloche_" : "porte_";
            string k = Key(classIds);
            return k != null && FilmPlayer.Has(head + k) ? head + k : head + BaseKey;
        }

        /// <summary>Celui qui signe voit son pacte : pacte_signe_&lt;sa classe&gt; (une version par héros, la table autour ne compte pas).</summary>
        public static string PacteSigne(string hero) => string.IsNullOrEmpty(hero) ? null : "pacte_signe_" + ArcanaAuthority.ToArcana(hero);

        private static string Pick(string film, IEnumerable<string> classIds, string possessed)
        {
            if (string.IsNullOrEmpty(possessed)) return null;
            string p = ArcanaAuthority.ToArcana(possessed);
            string k = Key(classIds);
            if (k != null && FilmPlayer.Has(film + k + "_" + p)) return film + k + "_" + p;
            return BaseKey.Split('-').Contains(p) ? film + BaseKey + "_" + p : null;
        }
    }
}
