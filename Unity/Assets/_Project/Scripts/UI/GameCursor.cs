using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Le curseur du jeu. Loïc, le 12 décembre : « il faut un curseur au jeu, pas celui de base de Windows », puis « je veux un très beau
    /// curseur dans le lore du jeu, étonne-moi ». C'est la main d'un ange, l'index tendu, qui sort d'un petit nuage comme les As du tarot.
    /// Sur le dos de la main s'ouvre l'œil vivant de la couverture du Livre (iris rouge, pupille fendue, cils) : il regarde où l'on va,
    /// fixe ce qu'on survole, cligne de temps en temps et s'endort quand la souris ne bouge plus (il se réveille en sursaut).
    /// Survoler ce qu'on peut cliquer fait rayonner le bout du doigt (en rouge quand on vise un ange) ; cliquer l'enfonce et fait éclater
    /// une tache d'encre. Tout bouge par pas de 12 images par seconde, comme le reste du jeu ; seule la position suit la souris à chaque image.
    ///
    /// Dessin : Resources/Ui/curseur_main.png, cellules de 128 × 128 sur 8 colonnes (Docs/maquette-vfx/curseur/Curseur.cs) :
    /// 0-2 la main (3 tracés qui tremblent) ; 3-11 l'iris (au centre, puis vers E, NE, N, NO, O, SO, S, SE) ; 12-20 le même iris qui fixe ;
    /// 21-29 la paupière (ouverte, mi-close, fermée, chacune en 3 tracés) ; 30-35 les rayons du survol (encre et rouge × 3, rouges × 3) ;
    /// 36-39 la tache du clic.
    /// C'est un curseur logiciel (une toile tout en haut) : Windows ramène un curseur matériel à la taille du curseur système, petit et flou.
    /// Pendant les essais (« -deck-… ») il se cache et laisse la souris de Windows, sauf quand un essai le demande (ForceShow, lot CU).
    /// </summary>
    public sealed class GameCursor : MonoBehaviour
    {
        private const int Cols = 8, CellPx = 128, HandCell = 0, IrisCell = 3, IrisFixCell = 12, LidCell = 21, RayCell = 30, RedRayCell = 33, SplashCell = 36, CellCount = 40;
        private const float Fps = 12f;
        /// <summary>Côté d'une cellule à l'écran pour 1080 px de haut (la main visible fait environ 38 × 49 px).</summary>
        public const float SizeAt1080 = 56f;
        /// <summary>Le bout du doigt (le point qui clique) dans la cellule dessinée en 512 × 512, compté depuis le coin haut gauche.</summary>
        private static readonly Vector2 HotPivot = new Vector2(59f / 512f, 1f - 27f / 512f);
        /// <summary>Le centre de l'œil par rapport au bout du doigt, en fraction de la cellule (vers la droite, vers le haut).</summary>
        private static readonly Vector2 EyeFromTip = new Vector2(0.335f, -0.454f);
        private static readonly int[] BlinkSeq = { 1, 2, 1 };

        public static GameCursor Instance { get; private set; }
        /// <summary>Pour un essai : montre la main même pendant un test (« -deck-… ») et sans le focus de la fenêtre.</summary>
        public static bool ForceShow;

        private static bool _pencil;
        /// <summary>Le crayon de la carte remplace la main pendant qu'on dessine (CombatScreen.TickPencil).</summary>
        public static bool Pencil
        {
            get => _pencil;
            set { _pencil = value; if (Instance == null || !Instance.Active) Cursor.visible = !value; }
        }

        private static int _overFrame = -10, _holdFrame = -10, _aimFrame = -10, _awayFrame = -10;
        /// <summary>Un écran qui fait ses propres survols (les cartes de la main en combat) le signale à chaque image.</summary>
        public static void Over() => _overFrame = Time.frameCount;
        /// <summary>On tient quelque chose (une carte qu'on fait glisser).</summary>
        public static void Hold() => _holdFrame = Time.frameCount;
        /// <summary>Un jeu qui montre lui-même où va la main, ailleurs que la souris (la patte de la Chambre Rouge), le signale à chaque image : la main d'ange s'efface.</summary>
        public static void Away() => _awayFrame = Time.frameCount;
        /// <summary>On vise un ange ou un héros valable avec une carte : les rayons rougissent.</summary>
        public static void Aim() { _aimFrame = Time.frameCount; _overFrame = Time.frameCount; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Instance != null || Application.isBatchMode) return;
            var go = new GameObject("Curseur du jeu (main d'ange)", typeof(RectTransform));
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<GameCursor>();
        }

        private bool _testRun;
        private Sprite[] _sprites;
        private Canvas _canvas;
        private RectTransform _root, _body;
        private Image _hand, _iris, _lid, _rays, _splash;
        private readonly List<RaycastResult> _hits = new List<RaycastResult>();
        private PointerEventData _ped;
        private EventSystem _pedEs; // le système d'événements pour lequel _ped a été fait
        private readonly System.Random _rnd = new System.Random(1212);

        private int _step = int.MinValue, _gaze, _glanceDir, _lidNow, _blinkPhase = -1, _raysOn;
        private bool _hover, _fix, _hold, _aim, _asleep, _shown;
        private Vector2 _pos, _vel, _splashPos;
        private float _lastMove, _blinkAt = 3f, _glanceAt, _startleUntil, _squintUntil, _pressUntil, _splashAt = -10f, _size;
        private RectTransform _target;

        /// <summary>La main s'affiche (hors essais, ou quand un essai la demande).</summary>
        public bool Active => _sprites != null && (ForceShow || !_testRun);
        public bool Ready => _sprites != null;

        // pour les essais (lot CU)
        public int DebugCells => _sprites != null ? _sprites.Length : 0;
        public bool DebugShown => _shown && _hand != null && _hand.enabled;
        public int DebugGaze => _gaze;
        public bool DebugFix => _fix;
        public bool DebugHover => _hover;
        public bool DebugRays => _rays != null && _rays.enabled;
        public bool DebugRedRays => _rays != null && _rays.enabled && _aim;
        public int DebugLid => _lidNow;
        public bool DebugAsleep => _asleep;
        public int DebugSplashFrame => _splash != null && _splash.enabled ? Mathf.FloorToInt((Time.unscaledTime - _splashAt) * Fps) : -1;
        public float DebugBodyScale => _body != null ? _body.localScale.x : 1f;
        public float DebugSize => _size;
        public Vector2 DebugTip => _root != null ? _root.anchoredPosition : Vector2.zero;
        public string DebugTarget => _target != null ? _target.name : "";

        private void Awake()
        {
            foreach (string a in System.Environment.GetCommandLineArgs())
                if (a != null && a.StartsWith("-deck-", System.StringComparison.Ordinal)) _testRun = true;
            Texture2D tex = Resources.Load<Texture2D>("Ui/curseur_main");
            if (tex == null || tex.width < Cols * CellPx) { Debug.LogWarning("[CURSEUR] Ui/curseur_main introuvable : on garde la souris de Windows"); return; }
            _sprites = new Sprite[CellCount];
            for (int i = 0; i < CellCount; i++)
            {
                int col = i % Cols, row = i / Cols;
                var rect = new Rect(col * CellPx, tex.height - (row + 1) * CellPx, CellPx, CellPx);
                _sprites[i] = Sprite.Create(tex, rect, i >= RayCell ? new Vector2(0.5f, 0.5f) : HotPivot, 100f, 0, SpriteMeshType.FullRect);
                _sprites[i].name = "curseur_" + i;
            }
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 32767;       // au-dessus de tout, films compris ; pas de GraphicRaycaster : la main ne prend jamais un clic
            _root = Rect("Bout du doigt", transform, Vector2.zero);
            _body = Rect("Main", _root, Vector2.zero);
            _hand = Img("Main d'ange", _body, HotPivot);
            _iris = Img("Iris", _body, HotPivot);
            _lid = Img("Paupière", _body, HotPivot);
            _rays = Img("Rayons du survol", _root, new Vector2(0.5f, 0.5f));
            _splash = Img("Tache du clic", transform, new Vector2(0.5f, 0.5f));
            _rays.enabled = false; _splash.enabled = false;
            _canvas.enabled = false;
            Debug.Log("[CURSEUR] la main d'ange est prête (" + (Active ? "à l'écran" : "cachée pendant l'essai : souris de Windows") + ")");
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 pivot)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = Vector2.zero;   // coin bas gauche : la position est en pixels d'écran
            rt.pivot = pivot;
            rt.sizeDelta = Vector2.zero;
            rt.anchoredPosition = Vector2.zero;
            return rt;
        }

        private static Image Img(string name, Transform parent, Vector2 pivot)
        {
            var im = Rect(name, parent, pivot).gameObject.AddComponent<Image>();
            im.raycastTarget = false;
            return im;
        }

        private void OnApplicationFocus(bool focus) { if (Active && focus) Cursor.visible = false; }

        private void OnDestroy() { if (Instance == this) { Instance = null; Cursor.visible = true; } }

        private void LateUpdate()
        {
            if (_sprites == null) return;
            Mouse mouse = Mouse.current;
            if (!Active || mouse == null)
            {
                // essai : la souris de Windows reste telle quelle (rendue si la main venait d'être montrée)
                if (_shown) { Show(false); Cursor.visible = true; }
                return;
            }
            float now = Time.unscaledTime, dt = Mathf.Max(Time.unscaledDeltaTime, 0.0001f);
            Vector2 p = mouse.position.ReadValue();
            bool focused = Application.isFocused || ForceShow;
            bool inside = ForceShow || (p.x >= 0f && p.y >= 0f && p.x < UnityEngine.Screen.width && p.y < UnityEngine.Screen.height);
            if (Cursor.visible == focused) Cursor.visible = !focused;   // la souris de Windows : cachée tant que le jeu a le focus

            Vector2 d = p - _pos;
            _pos = p;
            if (d.sqrMagnitude > 0.25f) _lastMove = now;
            _vel = Vector2.Lerp(_vel, d / dt, 1f - Mathf.Exp(-dt * 12f));
            bool down = mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame;
            if (down)
            {
                _lastMove = now;
                _pressUntil = now + 2f / Fps;
                _squintUntil = now + 2f / Fps;
                _splashAt = now;
                _splashPos = new Vector2(Mathf.Round(p.x), Mathf.Round(p.y));
            }

            // un film qui passe : la main s'efface quand on ne bouge plus
            bool film = FilmPlayer.Playing && now - _lastMove > 2f;
            bool visible = focused && inside && !_pencil && !film && Time.frameCount - _awayFrame > 1;
            Show(true);
            _hand.enabled = _iris.enabled = _lid.enabled = visible;
            if (!visible) _rays.enabled = false;

            float size = Mathf.Round(Mathf.Max(36f, SizeAt1080 * UnityEngine.Screen.height / 1080f));
            if (size != _size)
            {
                _size = size;
                foreach (Image im in new[] { _hand, _iris, _lid }) im.rectTransform.sizeDelta = new Vector2(size, size);
                _rays.rectTransform.sizeDelta = new Vector2(size * 1.35f, size * 1.35f);
                _splash.rectTransform.sizeDelta = new Vector2(size * 1.3f, size * 1.3f);
            }
            _root.anchoredPosition = new Vector2(Mathf.Round(p.x), Mathf.Round(p.y));

            int step = Mathf.FloorToInt(now * Fps);
            if (step != _step) { _step = step; Tick(now, p, mouse.leftButton.isPressed, visible); }
        }

        private void Show(bool on)
        {
            if (_shown == on) return;
            _shown = on;
            _canvas.enabled = on;
            if (!on) _splash.enabled = false;
        }

        /// <summary>Un pas de 12 images par seconde : survol, regard, paupière, tremblé du trait, enfoncement, tache.</summary>
        private void Tick(float now, Vector2 p, bool held, bool visible)
        {
            int f = Time.frameCount;
            _target = null;
            bool told = f - _overFrame <= 2;
            _hover = told || HoverUi(p, out _target);
            _aim = f - _aimFrame <= 2;
            _hold = f - _holdFrame <= 2;
            float idle = now - _lastMove;

            // la paupière : s'assoupit, s'endort ; un mouvement le réveille en sursaut
            int lid = 0;
            bool awakeNow = idle < 0.15f;
            if (_asleep && awakeNow) { _asleep = false; _startleUntil = now + 0.6f; _blinkPhase = -1; _blinkAt = now + 2.5f; }
            if (!_hover && !_hold && idle > 14f) { lid = 2; _asleep = true; }
            else if (!_hover && !_hold && idle > 8f) lid = 1;
            else if (now < _startleUntil && now - (_startleUntil - 0.6f) < 1.5f / Fps) lid = 1;   // un pas mi-clos en se réveillant
            if (lid == 0)
            {
                if (_blinkPhase >= 0)
                {
                    lid = BlinkSeq[_blinkPhase++];
                    if (_blinkPhase >= BlinkSeq.Length) { _blinkPhase = -1; _blinkAt = now + 2.5f + (float)_rnd.NextDouble() * 3.5f; }
                }
                else if (now >= _blinkAt) { _blinkPhase = 0; lid = BlinkSeq[_blinkPhase++]; }
                if (now < _squintUntil) lid = Mathf.Max(lid, 1);     // le doigt appuie : l'œil se plisse
            }
            _lidNow = lid;

            // le regard : où l'on va ; sinon ce qu'on survole ; sinon des coups d'œil ici et là
            Vector2 eye = p + EyeFromTip * _size;
            float speed = _vel.magnitude;
            if (lid == 2) _gaze = 0;
            else if (speed > 140f) _gaze = Dir(_vel);
            else if (_target != null)
            {
                Vector2 c = ScreenCenter(_target);
                _gaze = (c - eye).magnitude < _size * 0.2f ? 0 : Dir(c - eye);
            }
            else if (_hover) _gaze = Dir(p - eye);                    // ce que montre le doigt
            else if (idle > 1.2f)
            {
                if (now >= _glanceAt)
                {
                    int r = _rnd.Next(12);
                    _glanceDir = r < 4 ? 0 : 1 + _rnd.Next(8);
                    _glanceAt = now + 1.1f + (float)_rnd.NextDouble() * 2.2f;
                }
                _gaze = _glanceDir;
            }
            _fix = _hover || _hold || now < _startleUntil;

            // le trait tremble (6 fois par seconde), l'iris, la paupière
            int boil = (_step / 2) % 3;
            _hand.sprite = _sprites[HandCell + boil];
            _iris.sprite = _sprites[(_fix ? IrisFixCell : IrisCell) + _gaze];
            _lid.sprite = _sprites[LidCell + lid * 3 + boil];

            // la main : se lève un peu au survol, s'enfonce au clic, reste serrée quand on tient une carte
            float scale = now < _pressUntil ? 0.86f : _hold || held ? 0.93f : _hover ? 1.06f : 1f;
            _body.localScale = new Vector3(scale, scale, 1f);

            // les rayons du survol : ils jaillissent (un pas plus petits), tremblent, rougissent quand on vise
            bool rays = visible && _hover && !_hold && !(held && !told);
            _raysOn = rays ? _raysOn + 1 : 0;
            _rays.enabled = rays;
            if (rays)
            {
                _rays.sprite = _sprites[(_aim ? RedRayCell : RayCell) + boil];
                float k = _raysOn == 1 ? 0.72f : 1f;
                _rays.rectTransform.localScale = new Vector3(k, k, 1f);
            }

            // la tache du clic : 4 images à l'endroit du clic
            int sf = Mathf.FloorToInt((now - _splashAt) * Fps);
            _splash.enabled = sf >= 0 && sf < 4;
            if (_splash.enabled)
            {
                _splash.sprite = _sprites[SplashCell + sf];
                _splash.rectTransform.anchoredPosition = _splashPos;
            }
        }

        /// <summary>La direction (0 au centre, puis E, NE, N, NO, O, SO, S, SE) d'un vecteur d'écran (y vers le haut).</summary>
        private static int Dir(Vector2 v)
        {
            if (v.sqrMagnitude < 0.0001f) return 0;
            float a = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
            return 1 + ((Mathf.RoundToInt(a / 45f) % 8) + 8) % 8;
        }

        private static Vector2 ScreenCenter(RectTransform rt)
        {
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            Canvas cv = rt.GetComponentInParent<Canvas>();
            Camera cam = cv != null && cv.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? cv.rootCanvas.worldCamera : null;
            Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, corners[0]), b = RectTransformUtility.WorldToScreenPoint(cam, corners[2]);
            return (a + b) * 0.5f;
        }

        /// <summary>Ce qui recevrait un clic sous la souris est-il une chose qu'on vise (un bouton, une carte, une case) ?
        /// Un voile qui couvre presque tout l'écran (cliquer à côté pour fermer) n'en est pas une.</summary>
        private bool HoverUi(Vector2 p, out RectTransform target)
        {
            target = null;
            EventSystem es = EventSystem.current;
            if (es == null) return false;
            if (_ped == null || _pedEs != es) { _ped = new PointerEventData(es); _pedEs = es; }
            _ped.position = p;
            _hits.Clear();
            es.RaycastAll(_ped, _hits);
            if (_hits.Count == 0 || _hits[0].gameObject == null) return false;
            GameObject top = _hits[0].gameObject;
            GameObject h = ExecuteEvents.GetEventHandler<IPointerClickHandler>(top) ?? ExecuteEvents.GetEventHandler<IPointerDownHandler>(top);
            if (h == null) return false;
            var sel = h.GetComponent<Selectable>();
            if (sel != null && !(sel.IsInteractable() && sel.isActiveAndEnabled)) return false;
            var trig = h.GetComponent<EventTrigger>();
            if (sel == null && trig != null)
            {
                bool clicks = false;
                foreach (EventTrigger.Entry e in trig.triggers)
                    if (e.eventID == EventTriggerType.PointerClick || e.eventID == EventTriggerType.PointerDown || e.eventID == EventTriggerType.PointerUp
                        || e.eventID == EventTriggerType.BeginDrag || e.eventID == EventTriggerType.Drop) { clicks = true; break; }
                if (!clicks) return false;
            }
            var rt = h.transform as RectTransform;
            if (rt != null)
            {
                var corners = new Vector3[4];
                rt.GetWorldCorners(corners);
                Canvas cv = rt.GetComponentInParent<Canvas>();
                Camera cam = cv != null && cv.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? cv.rootCanvas.worldCamera : null;
                Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, corners[0]), b = RectTransformUtility.WorldToScreenPoint(cam, corners[2]);
                float area = Mathf.Abs((b.x - a.x) * (b.y - a.y));
                if (area > 0.5f * UnityEngine.Screen.width * UnityEngine.Screen.height) return false;
            }
            target = rt;
            return true;
        }
    }
}
