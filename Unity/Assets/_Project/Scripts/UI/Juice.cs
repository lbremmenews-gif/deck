using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Le ressenti du jeu : secousses d'écran, arrêts sur image, éclairs, mots tamponnés, compteurs d'enchaînement.
    /// Tout est en pas de 12 images par seconde, comme le reste de la DA.
    ///
    /// Branchement (écran de combat) :
    ///   1. une couche étirée sur la scène, au-dessus des unités : Juice.Bind(couche, police, policeGrasse) ;
    ///   2. l'horloge de l'écran lit Juice.Now au lieu de Time.realtimeSinceStartup (les arrêts sur image la figent) ;
    ///   3. à chaque image, la scène est décalée de Juice.ShakeOffset (en pixels de scène, y vers le bas) ;
    ///   4. Juice.Tick() est appelé à chaque image (fait tout seul en Play ; à appeler à la main pour les captures hors Play).
    ///   5. tant qu'une page opaque couvre le combat : Juice.Hold() à chaque image, et l'horloge attend.
    /// Les coordonnées sont celles de la maquette : 1920 x 1080, origine en haut à gauche, y vers le bas.
    /// </summary>
    public static class Juice
    {
        public const float StageW = 1920f, StageH = 1080f;

        private static RectTransform _layer;
        private static TMP_FontAsset _font, _bold;
        private static Image _flash;
        private static Runner _runner;

        private sealed class Item
        {
            public RectTransform rt;
            public CanvasGroup cg;
            public float t0, life;
            public Action<Item, float> tick;   // (objet, secondes écoulées)
            public int slot = -1;
        }

        private sealed class ChainW
        {
            public RectTransform rt;
            public Image paper;
            public TextMeshProUGUI text;
            public CanvasGroup cg;
            public int n, damage, hero;
            public float bumpAt, touchedAt, x, top, size, wide = 182f;
            public Rect area;    // la place qu'il occupe (scène, y vers le bas)
            public float away;   // 0 = là, 1 = effacé parce qu'on lit dessous
        }

        private static readonly List<Item> Items = new List<Item>();
        private static readonly Dictionary<int, ChainW> Chains = new Dictionary<int, ChainW>();
        private static readonly List<KeyValuePair<float, Action>> Later = new List<KeyValuePair<float, Action>>();

        private sealed class Runner : MonoBehaviour { private void Update() => Tick(); }

        // Confort (21 décembre, Loïc : « plus de quality of life ») : la vitesse des animations du combat se règle (Réglages, VITESSE DES
        // ANIMATIONS). L'horloge du combat avance de Speed secondes par seconde vraie ; elle reste continue quand on change de vitesse.
        // Un essai « -deck- » garde la vitesse normale (captures et durées des essais inchangées).
        private static float _realLast = -1f, _realAcc;
        private static float Real
        {
            get
            {
                float rt = Time.realtimeSinceStartup;
                if (_realLast < 0f) { _realLast = rt; _realAcc = rt; }
                if (!Held) _realAcc += Mathf.Max(0f, rt - _realLast) * AnimSpeed * (Time.frameCount - _hurryFrame <= 1 ? _hurry : 1f);
                _realLast = rt;
                return _realAcc;
            }
        }

        private static int _heldFrame = -10;
        /// <summary>
        /// Une page opaque couvre tout le combat (l'entracte de l'ange aux yeux, le film du combat final) : l'horloge s'arrête, et ce qui
        /// ouvre le combat se joue quand la page s'en va. Avant (revue PC du 26 décembre), la tache d'encre, les anges qui se retournent, les
        /// chaises qui tombent et la phrase du Lecteur passaient dessous : personne ne les voyait. À redire à chaque image ; l'arrêt retombe
        /// seul à l'image d'après (aucun risque d'écran figé pour de bon).
        /// </summary>
        public static void Hold() { if (Application.isPlaying) _heldFrame = Time.frameCount; }
        private static int _hurryFrame = -10; private static float _hurry = 1f;
        /// <summary>L'horloge du combat va plus vite, coups, nombres et bruits ensemble (la fin d'un combat : CombatScreen.Finale.cs). À redire à chaque image, comme Hold.</summary>
        public static void Hurry(float times) { if (!Application.isPlaying) return; _hurryFrame = Time.frameCount; _hurry = Mathf.Max(1f, times); }
        /// <summary>Vrai tant qu'une page opaque couvre le combat.</summary>
        public static bool Held => Application.isPlaying && Time.frameCount - _heldFrame <= 1;
        private static int _speedTest = -1;
        /// <summary>0 normale, 1 rapide (× 1,5), 2 très rapide (× 2) ; PlayerPrefs « vitesse_anim ».</summary>
        public static int AnimSpeedLevel
        {
            get => PlayerPrefs.GetInt("vitesse_anim", 0);
            set { PlayerPrefs.SetInt("vitesse_anim", Mathf.Clamp(value, 0, 2)); PlayerPrefs.Save(); _speedCache = -1f; }
        }
        private static float _speedCache = -1f;
        public static float AnimSpeed
        {
            get
            {
                if (_speedTest < 0) { _speedTest = 0; foreach (string a in System.Environment.GetCommandLineArgs()) if (a != null && a.StartsWith("-deck-", System.StringComparison.Ordinal)) _speedTest = 1; }
                if (_speedTest == 1) return 1f;
                if (_speedCache < 0f) { int l = AnimSpeedLevel; _speedCache = l == 2 ? 2f : l == 1 ? 1.5f : 1f; }
                return _speedCache;
            }
        }
        private static float Step(float t) => Mathf.Floor(t * 12f) / 12f;

        // ------------------------------------------------------------------ branchement

        public static void Bind(RectTransform layer, TMP_FontAsset font, TMP_FontAsset bold)
        {
            _layer = layer; _font = font; _bold = bold != null ? bold : font;
            Items.Clear(); Chains.Clear(); _flash = null;
            if (Application.isPlaying && _runner == null)
            {
                var go = new GameObject("Ressenti (horloge)");
                UnityEngine.Object.DontDestroyOnLoad(go);
                _runner = go.AddComponent<Runner>();
            }
        }

        private static bool Ready => _layer != null;

        // ------------------------------------------------------------------ horloge et arrêt sur image

        private static float _offset, _freezeFrom = -1f, _freezeTo = -1f;

        /// <summary>Le temps de l'écran de combat. Il s'arrête pendant un arrêt sur image, puis repart d'où il était.</summary>
        public static float Now
        {
            get
            {
                float r = Real;
                if (_freezeTo > 0f)
                {
                    if (r < _freezeTo) return _freezeFrom - _offset;
                    _offset += _freezeTo - _freezeFrom;
                    _freezeTo = -1f;
                }
                return r - _offset;
            }
        }

        /// <summary>
        /// Vrai pendant que l'écran donne à Feel des lignes qu'il ne montre pas (la carte, la Victoire, un vote…) : pas de secousse, d'éclair,
        /// d'arrêt sur image ni de mot. Sinon, un combat dont les lignes arrivent avec l'écran suivant (robots rapides, réseau en retard)
        /// secouait la carte et la blanchissait d'un éclair crème : c'étaient les captures « délavées ».
        /// </summary>
        public static bool Calm;

        /// <summary>Vrai quand l'écran ne montre pas le combat (la carte, un vote, la scène du pas) : un coup programmé pour plus tard n'y secoue rien.</summary>
        public static bool OffScreen;
        private static bool Quiet => Calm || OffScreen;

        /// <summary>Fige l'écran un court instant (0,03 à 0,18 s) : c'est ce qui donne du poids à un coup.</summary>
        public static void HitStop(float seconds)
        {
            if (!Application.isPlaying || seconds <= 0f || Quiet) return;
            float r = Real;
            float unused = Now; // solde un arrêt déjà terminé
            if (_freezeTo > 0f) _freezeTo = Mathf.Min(Mathf.Max(_freezeTo, r + seconds), _freezeFrom + 0.3f);
            else { _freezeFrom = r; _freezeTo = r + seconds; }
        }

        // ------------------------------------------------------------------ secousse

        private static float _shakeAt = -10f, _shakeLife = 0.3f, _shakeAmp;

        /// <summary>Secoue l'écran. strength en pixels de scène (4 = léger, 12 = gros coup, 24 = Assaut général).</summary>
        /// <summary>Confort (21 décembre) : le joueur peut couper les secousses de l'écran (Réglages, SECOUSSES ; PlayerPrefs « secousses »).</summary>
        public static bool ShakeOn
        {
            get { if (_shakeOn < 0) _shakeOn = PlayerPrefs.GetInt("secousses", 1); return _shakeOn == 1; }
            set { _shakeOn = value ? 1 : 0; PlayerPrefs.SetInt("secousses", _shakeOn); PlayerPrefs.Save(); }
        }
        private static int _shakeOn = -1;

        public static void Shake(float strength, float seconds = 0.3f)
        {
            if (Quiet || !ShakeOn) return;
            float left = _shakeAmp * Mathf.Clamp01(1f - (Real - _shakeAt) / _shakeLife);
            if (strength < left) return;
            _shakeAmp = strength; _shakeLife = Mathf.Max(0.05f, seconds); _shakeAt = Real;
        }

        /// <summary>Décalage à ajouter à la scène cette image-ci (pixels de scène, y vers le bas).</summary>
        public static Vector2 ShakeOffset
        {
            get
            {
                float t = Real - _shakeAt;
                if (OffScreen || !ShakeOn || t < 0f || t >= _shakeLife || _shakeAmp <= 0f) return Vector2.zero;
                float k = 1f - t / _shakeLife;
                float a = _shakeAmp * k * k;
                int step = Mathf.FloorToInt(t * 24f);
                float ang = Hash(step * 12.9898f + _shakeAt * 78.233f) * Mathf.PI * 2f;
                return new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * a;
            }
        }

        private static float Hash(float x) { float s = Mathf.Sin(x) * 43758.5453f; return s - Mathf.Floor(s); }

        // ------------------------------------------------------------------ plus tard

        /// <summary>Lance une action dans quelques secondes (pour tomber en même temps que le coup à l'écran).</summary>
        public static void After(float seconds, Action a)
        {
            if (a == null) return;
            if (seconds <= 0.001f || !Application.isPlaying) { a(); return; }
            Later.Add(new KeyValuePair<float, Action>(Real + seconds, a));
        }

        // ------------------------------------------------------------------ fabriques

        private static RectTransform Rect(string name, Transform parent, float cx, float cy, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(cx, -cy);
            return rt;
        }

        private static TextMeshProUGUI Label(RectTransform parent, string s, float size, Color color, bool bold, bool italic = false)
        {
            var go = new GameObject("Texte", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var t = go.AddComponent<LocText>();
            TMP_FontAsset f = bold ? _bold : _font;
            if (f != null) t.font = f;
            FontStyles style = FontStyles.Normal;
            if (bold && (_bold == null || _bold == _font)) style |= FontStyles.Bold;
            if (italic) style |= FontStyles.Italic;
            t.fontStyle = style;
            t.text = s; t.fontSize = size; t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            t.richText = true;
            return t;
        }

        private static Item Add(RectTransform rt, float life, Action<Item, float> tick)
        {
            var cg = rt.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false; cg.interactable = false;
            var it = new Item { rt = rt, cg = cg, t0 = Real, life = life, tick = tick };
            Items.Add(it);
            tick(it, 0f);
            return it;
        }

        // ------------------------------------------------------------------ éclair

        private static float _flashAt = -10f, _flashLife = 0.2f, _flashAlpha;

        /// <summary>
        /// Faux : plus aucun éclair plein écran. Retour de Loïc du 18 décembre, en jouant la bêta 7 : « le flash blanc dans l'écran dans
        /// certains combats de monstre, il faut l'enlever », « les flashs c'est vraiment chiants ». Les secousses, les arrêts sur image
        /// et les tampons restent ; seul l'écran ne clignote plus.
        /// </summary>
        public static bool Flashes = false;

        /// <summary>Un éclair de couleur sur tout l'écran (crème pour un gros coup, rouge pour un héros qui tombe). Éteint : voir Flashes.</summary>
        public static void Flash(Color color, float alpha = 0.35f, float seconds = 0.22f)
        {
            if (!Flashes) return;
            if (!Ready || Quiet) return;
            if (_flash == null)
            {
                RectTransform rt = Rect("Éclair", _layer, StageW * 0.5f, StageH * 0.5f, StageW + 800f, StageH + 800f);
                rt.SetAsFirstSibling();
                _flash = rt.gameObject.AddComponent<Image>();
                _flash.raycastTarget = false;
            }
            color.a = 0f;
            _flash.color = color;
            _flashAlpha = Mathf.Clamp01(alpha); _flashLife = Mathf.Max(0.05f, seconds); _flashAt = Real;
        }

        // ------------------------------------------------------------------ mots

        private static readonly float[] Slam = { 2.3f, 0.92f, 1.08f, 1f };
        private static readonly bool[] Slots = new bool[4];

        /// <summary>
        /// Un grand mot tamponné au milieu de l'écran (ENCHAÎNEMENT ×5, CARNAGE, ASSAUT GÉNÉRAL, REMPART…).
        /// Il claque en trois images, tient, puis s'efface. Plusieurs mots à la fois s'empilent.
        /// </summary>
        public static void Stamp(string word, Color color, float size = 120f)
        {
            if (!Ready || string.IsNullOrEmpty(word)) return;
            // Lisibilité (retour de Loïc du 8 décembre) : le tampon ne couvre plus les cartes ni les intentions des anges. Il claque dans
            // la bande libre au-dessus d'elles (autour de y 204), en plus petit, et deux tampons ne s'empilent plus : le second attend
            // que le premier s'efface.
            float wait = _stampFreeAt - Real;
            if (wait > 0.02f && Application.isPlaying) { _stampFreeAt += 1.0f; int gen = _stampGen; After(wait, () => { if (gen == _stampGen) StampNow(word, color, size); }); return; }
            _stampFreeAt = Real + 1.0f;
            StampNow(word, color, size);
        }

        private static float _stampFreeAt;

        private static int _stampGen;
        /// <summary>On quitte la scène du combat (carte, lieu) : les tampons en attente ne claquent plus, ceux affichés s'en vont.</summary>
        public static void ClearStamps()
        {
            if (!Ready) return;
            _stampGen++;
            _stampFreeAt = 0f;
            for (int i = _layer.childCount - 1; i >= 0; i--)
            {
                Transform c = _layer.GetChild(i);
                if (c.name.StartsWith("Tampon ") || c.name.StartsWith("Mot ") || c.name == "Ruban") Kill(c.gameObject);   // les mots posés sur un ange (GROS COUP, COUP DE GRÂCE) aussi, et « La table inflige 47. »
            }
        }

        private static int _bandFrame = -10;
        /// <summary>
        /// Le bandeau d'un œil (ou une bande de papier, une page à lire) tient la bande du haut : ni tampon (« ENCHAÎNEMENT ×5 ») ni billet (« La table inflige 47. ») tant qu'il y est,
        /// ils s'écrivaient par-dessus sa phrase (parties entières du 26 décembre sur le PC). À redire à chaque image ; ceux déjà là s'en vont.
        /// </summary>
        public static void TakeBand()
        {
            bool taken = BandTaken;
            _bandFrame = Time.frameCount;
            if (!taken && Ready) EmptyBand();
        }
        /// <summary>Une seule chose à la fois dans la bande du haut : le mot ou le billet d'avant s'en va quand le suivant arrive (une image qui traîne en faisait partir deux ensemble).</summary>
        private static void EmptyBand()
        {
            for (int i = _layer.childCount - 1; i >= 0; i--)
            {
                Transform c = _layer.GetChild(i);
                if (c.name.StartsWith("Tampon ") || c.name == "Ruban") Kill(c.gameObject);
            }
        }
        /// <summary>Vrai tant que quelque chose tient la bande du haut.</summary>
        public static bool BandTaken => Application.isPlaying && Time.frameCount - _bandFrame <= 1;

        /// <summary>
        /// Le combat vient de finir : les tampons encore en file d'attente ne claqueront plus (un tour à gros enchaînements en laissait
        /// plusieurs, qui sortaient un par seconde par-dessus la feuille de Victoire). Celui qui est déjà à l'écran finit de s'effacer.
        /// </summary>
        public static void DropQueuedStamps()
        {
            _stampGen++;
            _stampFreeAt = 0f;
        }
        private static readonly float[] StampSlam = { 1.6f, 0.94f, 1.05f, 1f };
        /// <summary>Pour le test : un tampon est à l'écran en ce moment.</summary>
        public static bool DebugStampShown { get { if (Ready) foreach (Transform c in _layer) if (c.gameObject.activeSelf && c.name.StartsWith("Tampon ")) return true; return false; } }
        /// <summary>Pour le test : combien de tampons et de billets sont à l'écran en ce moment (un au plus).</summary>
        public static int DebugBandItems { get { int n = 0; if (Ready) foreach (Transform c in _layer) if (c.gameObject.activeSelf && (c.name.StartsWith("Tampon ") || c.name == "Ruban")) n++; return n; } }
        /// <summary>Pour le test : le dernier tampon posé, son centre (y de scène) et la taille de ses lettres.</summary>
        public static string DebugStamp = "";
        public static float DebugStampY, DebugStampSize;

        /// <summary>Faux hors combat : un tampon encore en file d'attente ne claque pas sur la carte, les paquets ou un vote.</summary>
        public static bool StampsOn = true;

        /// <summary>Vrai tant qu'une fenêtre (pioche, défausse, menu Échap, carnet) couvre le combat : le compteur « ×N / dégâts »,
        /// posé sur la toile du dessus, ne passe pas devant (capture de la pioche du 13 déc. : « 8 dégâts » sur une carte).</summary>
        public static bool ChainsHidden;

        // Ce que le joueur est en train de lire : la carte levée et les bulles ouvertes.
        private static Rect _readCard, _readTips;

        /// <summary>L'écran de combat dit à chaque image ce que le joueur lit (la carte levée, ses bulles ; vides si rien). Un compteur
        /// « ×N / dégâts » qui tombe dessus s'efface le temps de la lecture : posé sur la toile du dessus, il passait devant le texte de la
        /// carte et devant sa bulle (captures du Hibou en Ombre, 24 décembre).</summary>
        public static void ChainsUnder(Rect card, Rect tips) { _readCard = card; _readTips = tips; }

        /// <summary>Pour le test : les compteurs encore visibles devant la carte levée ou ses bulles, et ceux qui se sont effacés.</summary>
        public static int DebugChainsOverReading
        {
            get { int n = 0; foreach (ChainW c in Chains.Values) if (c.rt != null && c.cg.alpha > 0.02f && Reading(c)) n++; return n; }
        }
        public static int DebugChainsAway
        {
            get { int n = 0; foreach (ChainW c in Chains.Values) if (c.rt != null && c.away > 0.98f) n++; return n; }
        }

        private static bool Reading(ChainW c) => c.area.Overlaps(_readCard) || c.area.Overlaps(_readTips);

        /// <summary>Une fenêtre s'ouvre ou se ferme : toute la toile du dessus s'efface dessous (« ENCHAÎNEMENT ×5 » passait sur le titre du menu Échap, 24 décembre).</summary>
        public static void HideUnderWindow(bool hidden)
        {
            ChainsHidden = hidden;
            if (!Ready) return;
            var g = _layer.GetComponent<CanvasGroup>();
            if (g == null) { if (!hidden) return; g = _layer.gameObject.AddComponent<CanvasGroup>(); g.interactable = false; g.blocksRaycasts = false; }
            float a = hidden ? 0f : 1f;
            if (g.alpha != a) g.alpha = a;
        }

        private static void StampNow(string word, Color color, float size)
        {
            if (!Ready || !StampsOn || BandTaken) return;
            // Le même mot déjà affiché (trois héros à ×5 dans le même tour) : un seul tampon.
            Transform same = _layer.Find("Tampon " + word);
            if (same != null && same.gameObject.activeSelf) return;
            EmptyBand();
            float shown = Mathf.Clamp(size * 0.5f, 42f, 64f);
            const float y = 204f;
            DebugStamp = word; DebugStampY = y; DebugStampSize = shown;
            RectTransform rt = Rect("Tampon " + word, _layer, StageW * 0.5f, y, 1600f, shown * 1.4f);
            TextMeshProUGUI t = Label(rt, word, shown, color, true);
            t.characterSpacing = 6f;
            Outline(t);
            // un mot posé sur un ange pendant ce temps (GROS COUP) se range à côté
            _recentWords.Add((new Vector2(StageW * 0.5f, y), Deck.Rules.Loc.IsFrench || t.font == null ? word.Length * shown * 0.36f : t.Measure(word).x * 0.5f, shown * 0.75f, Real));
            float rot = (Hash(Real * 91.7f) - 0.5f) * 4f;
            Add(rt, 1.25f, (i, s) =>
            {
                int frame = Mathf.Max(0, Mathf.FloorToInt(s * 12f));
                float sc = frame < StampSlam.Length ? StampSlam[frame] : 1f;
                i.rt.localScale = new Vector3(sc, sc, 1f);
                i.rt.localEulerAngles = new Vector3(0f, 0f, rot);
                i.cg.alpha = 1f - Mathf.Clamp01((Step(s) - 0.95f) / 0.3f);
            });
        }

        /// <summary>Un mot tamponné en travers d'une unité (ASSAUT GÉNÉRAL sur l'ange), de biais, qui claque puis s'efface.</summary>
        public static void StampAt(string word, Vector2 at, Color color, float size = 64f, float rot = -18f)
        {
            if (!Ready || string.IsNullOrEmpty(word)) return;
            RectTransform rt = Rect("Tampon " + word, _layer, at.x, at.y, 900f, size * 1.4f);
            TextMeshProUGUI t = Label(rt, word, size, color, true);
            t.characterSpacing = 4f;
            Outline(t);
            Add(rt, 1.4f, (i, s) =>
            {
                int frame = Mathf.Max(0, Mathf.FloorToInt(s * 12f));
                float sc = frame < Slam.Length ? Slam[frame] : 1f;
                i.rt.localScale = new Vector3(sc, sc, 1f);
                i.rt.localEulerAngles = new Vector3(0f, 0f, rot);
                i.cg.alpha = 1f - Mathf.Clamp01((Step(s) - 1.05f) / 0.3f);
            });
        }
        /// <summary>Essais : le dernier mot écrit à l'écran, et combien depuis le début.</summary>
        public static string DebugLastWord = ""; public static int DebugWordCount;

        /// <summary>Un mot plus petit, posé sur une unité (GROS COUP, COUP DE GRÂCE), qui monte un peu et s'efface.</summary>
        // Les mots posés depuis moins d'une seconde (centre, demi-largeur, demi-hauteur, heure) : un nouveau mot qui tomberait dessus
        // monte d'une ligne (retour du PC le 9 décembre : GOBÉ passait sur GROS COUP et COUP DE GRÂCE).
        private static readonly List<(Vector2 c, float hw, float hh, float at)> _recentWords = new List<(Vector2, float, float, float)>();
        public static int DebugWordShifts;

        /// hw, hh : la demi-largeur et la demi-hauteur VRAIES du mot (mesurées sur le texte, coup de tampon compris).
        /// Le mot reste dans l'écran ; s'il tombe sur un mot récent il monte d'une ligne, et s'il n'a plus de place en haut il descend.
        private static Vector2 FreeWordSpot(Vector2 at, float hw, float hh)
        {
            float now = Real, top = 110f + hh, bottom = StageH - 200f - hh;
            _recentWords.RemoveAll(w => now - w.at > 1.0f);
            at.x = Mathf.Clamp(at.x, hw + 16f, StageW - hw - 16f);
            Vector2 start = at;
            bool down = false;
            for (int tries = 0; tries < 6; tries++)
            {
                bool hit = false;
                foreach (var w in _recentWords)
                    if (Mathf.Abs(w.c.x - at.x) < w.hw + hw && Mathf.Abs(w.c.y - at.y) < w.hh + hh)
                    {
                        hit = true; DebugWordShifts++;
                        at.y = down ? w.c.y + w.hh + hh + 34f : w.c.y - w.hh - hh - 34f; // 34 : un mot monte de 30 pendant sa vie
                        if (!down && at.y < top) { down = true; at.y = start.y; }
                        break;
                    }
                if (!hit) break;
            }
            at.y = Mathf.Clamp(at.y, top, Mathf.Max(top, bottom)); // jamais sous la barre du haut, jamais sur la main
            _recentWords.Add((at, hw, hh, now));
            return at;
        }

        /// <summary>
        /// Le trait d'encre d'un mot (InkHalo), à la mesure de ses lettres. Un mot à l'encre prend un trait crème.
        /// </summary>
        private static void Outline(TextMeshProUGUI t)
        {
            Color c = t.color;
            bool dark = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f < 0.3f && c.r < 0.5f && c.b < 0.5f;
            if (!dark) t.color = InkHalo.Bright(c);
            InkHalo.Add(t, Mathf.Clamp(t.fontSize * 0.08f, 2.5f, 6f), dark ? UiKit.Cream : UiKit.Ink);
        }

        public static void Word(string word, Vector2 at, Color color, float size = 46f)
        {
            if (!Ready || Quiet || string.IsNullOrEmpty(word)) return;
            DebugLastWord = word; DebugWordCount++;
            RectTransform rt = Rect("Mot " + word, _layer, at.x, at.y, 1400f, size * 1.5f);
            TextMeshProUGUI t = Label(rt, word, size, color, true);
            t.characterSpacing = 4f;
            // la vraie largeur du mot (les longs, COUP DE GRÂCE, LA PEAU REPOUSSE, dépassaient la boîte et sortaient de l'écran)
            float wPx = word.Length * size * 0.62f + 24f;
            try
            {
                if (t.font != null && t.fontSharedMaterial != null)
                {
                    // dans une autre langue, un mot bien plus long que le français (GOBÉ, « ENGULLIDO ») couvrait les chiffres et les noms
                    // autour : au-delà d'un tiers de plus il rapetisse, jamais sous 70 %
                    float room = t.GetPreferredValues(word).x * 1.33f, need = t.Measure(word).x;
                    if (need > room) { size *= Mathf.Max(0.7f, room / need); t.fontSize = size; need = t.Measure(word).x; }
                    wPx = need + 24f;
                }
            }
            catch (System.NullReferenceException) { }
            rt.sizeDelta = new Vector2(wPx, size * 1.5f);
            at = FreeWordSpot(at, wPx * 0.5f * 1.15f, size * 0.62f * 1.15f + wPx * 0.5f * 0.09f); // + la pente du mot (jusqu'à 5 degrés)
            Outline(t);
            float rot = (Hash(Real * 37.3f) - 0.5f) * 10f;
            Add(rt, 1.0f, (i, s) =>
            {
                int frame = Mathf.Max(0, Mathf.FloorToInt(s * 12f));
                float sc = frame < Slam.Length ? Mathf.Lerp(1f, Slam[frame], 0.6f) : 1f;
                i.rt.localScale = new Vector3(sc, sc, 1f);
                i.rt.localEulerAngles = new Vector3(0f, 0f, rot);
                // il arrive en grand, puis se pose : sur l'ange du bord, « COUP DE GRÂCE » sortait de l'écran le temps d'arriver (26 décembre)
                float reach = wPx * 0.5f * sc + 12f, x = reach * 2f < StageW ? Mathf.Clamp(at.x, reach, StageW - reach) : StageW * 0.5f;
                i.rt.anchoredPosition = new Vector2(x, -(at.y - 30f * Step(s)));
                i.cg.alpha = 1f - Mathf.Clamp01((Step(s) - 0.7f) / 0.3f);
            });
        }

        /// <summary>Une ligne discrète en haut de la page (« La table inflige 47. »).</summary>
        /// <summary>Pour le test : les bilans de tour écrits à l'écran depuis le début, et s'il y en a un en ce moment.</summary>
        public static int DebugRibbons;
        public static bool DebugRibbonShown { get { if (!Ready) return false; Transform r = _layer.Find("Ruban"); return r != null && r.gameObject.activeSelf; } }
        private const float RibbonX = 1020f, RibbonY = 215f; // revue PC 36 : à 200, le haut du billet mordait de 17 px sur les doigts peints (jusqu'à y 181)

        public static void Ribbon(string text)
        {
            if (!Ready || Quiet || !StampsOn || string.IsNullOrEmpty(text)) return;   // le combat est fini : le bilan du dernier tour ne se pose pas sur la carte ni sur les récompenses
            // Un grand mot (ENCHAÎNEMENT ×5) occupe la même bande : la ligne attend qu'il s'efface, et le mot suivant attend la ligne.
            float wait = _stampFreeAt - Real;
            if (wait > 0.02f && wait < 3f && Application.isPlaying) { int gen = _stampGen; _stampFreeAt += 1.7f; After(wait + 0.2f, () => { if (gen == _stampGen && StampsOn && !Quiet) RibbonNow(text); }); return; }
            _stampFreeAt = Real + 1.7f;
            RibbonNow(text);
        }

        private static void RibbonNow(string text)
        {
            if (!Ready || BandTaken) return;
            DebugRibbons++;
            EmptyBand(); // une seule ligne à la fois : la nouvelle remplace l'ancienne (deux totaux superposés étaient illisibles)
            // revue PC 35 : écrit nu à (960, 150), le bilan passait sur la main peinte du décor, l'échelle et « qui tient l'échelle ? ».
            // Il est maintenant posé sur un billet de papier, dans le couloir entre les héros et les anges (x 1020), sous le décor
            // annoté et au-dessus des intentions des anges (y 170 à 230) : il ne touche plus rien.
            RectTransform rt = Rect("Ruban", _layer, RibbonX, RibbonY, 1200f, 52f);
            Sprite billet = Resources.Load<Sprite>("Ui/billet_papier");
            Image paper = null;
            if (billet != null)
            {
                var pgo = new GameObject("Billet", typeof(RectTransform));
                pgo.transform.SetParent(rt, false);
                paper = pgo.AddComponent<Image>();
                paper.sprite = billet; paper.type = Image.Type.Sliced; paper.raycastTarget = false;
            }
            TextMeshProUGUI t = Label(rt, text, 28f, UiKit.Ink, false, true);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            if (paper == null) Outline(t);
            float pw = text.Length * 15f; // repli si la police n'est pas prête (NRE déjà vue chez les invités)
            try { if (t.font != null) pw = t.Measure(text).x; } catch (System.Exception) { }
            float w = Mathf.Min(1200f, pw + 64f);
            rt.sizeDelta = new Vector2(w, 52f); // billet visible de y 183 à 247, au-dessus des bulles d'intention (y 250)
            if (paper != null)
            {
                RectTransform pr = paper.rectTransform;
                pr.anchorMin = Vector2.zero; pr.anchorMax = Vector2.one; pr.offsetMin = new Vector2(-6f, -6f); pr.offsetMax = new Vector2(6f, 6f);
            }
            Add(rt, 1.8f, (i, s) =>
            {
                float a = Mathf.Clamp01(Step(s) / 0.17f) * (1f - Mathf.Clamp01((Step(s) - 1.4f) / 0.4f));
                i.cg.alpha = a;
            });
        }

        // ------------------------------------------------------------------ compteur d'enchaînement

        /// <summary>
        /// Le « ×N » sous le héros qui joue, avec le total de ses dégâts du tour. under = point sous sa carte.
        /// Passer damage &lt; 0 pour ne pas toucher au total. Le chiffre grossit et rougit à 5 puis à 8 cartes.
        /// </summary>
        public static void Chain(int heroId, Vector2 under, int n, int damage)
        {
            if (!Ready) return;
            if (!Chains.TryGetValue(heroId, out ChainW c) || c.rt == null)
            {
                RectTransform rt = Rect("Enchaînement " + heroId, _layer, under.x, under.y - 48f, 170f, 96f);
                rt.pivot = new Vector2(0.5f, 1f); // le texte part du haut et grossit vers le bas : il ne remonte jamais sur les états du héros
                var cg = rt.gameObject.AddComponent<CanvasGroup>();
                cg.blocksRaycasts = false; cg.interactable = false;
                // un petit billet dessous (24 décembre) : écrits à même le décor, l'ocre et le rouge des grands enchaînements ne se lisaient pas
                Image paper = null;
                Sprite billet = Resources.Load<Sprite>("Ui/billet_papier");
                if (billet != null)
                {
                    var pgo = new GameObject("Billet", typeof(RectTransform));
                    pgo.transform.SetParent(rt, false);
                    paper = pgo.AddComponent<Image>();
                    paper.sprite = billet; paper.type = Image.Type.Sliced; paper.pixelsPerUnitMultiplier = 2.4f; paper.raycastTarget = false;
                    paper.rectTransform.anchorMin = paper.rectTransform.anchorMax = paper.rectTransform.pivot = new Vector2(0.5f, 1f);
                }
                TextMeshProUGUI t = Label(rt, "", 40f, UiKit.Ink, true);
                t.alignment = paper != null ? TextAlignmentOptions.Center : TextAlignmentOptions.Top;
                t.lineSpacing = -18f; // « ×N » au-dessus, les dégâts dessous : un compteur par héros, sans chevaucher le voisin
                if (paper == null) InkHalo.Add(t, 2.5f, UiKit.Cream);
                c = new ChainW { rt = rt, paper = paper, text = t, cg = cg };
                Chains[heroId] = c;
            }
            c.hero = heroId; c.x = under.x; c.top = under.y - 48f;
            if (n >= 0 && n != c.n) { c.n = n; c.bumpAt = Real; }
            if (damage >= 0 && damage != c.damage) { c.damage = damage; if (c.n < 2) c.bumpAt = Real; }
            c.touchedAt = Real;
            Color col = c.n >= 8 ? UiKit.Red : c.n >= 5 ? UiKit.Ochre : UiKit.Ink;
            c.size = c.n >= 8 ? 58f : c.n >= 5 ? 50f : 40f;
            string s = c.n >= 2 ? "×" + c.n : "";
            if (c.damage > 0) s += (s.Length > 0 ? "\n" : "") + "<size=62%>" + c.damage + " dégâts</size>";
            c.text.text = s; c.text.color = c.paper == null ? col : c.n >= 8 ? UiKit.Cream : UiKit.Ink;
            if (c.paper != null) c.paper.color = c.n >= 8 ? UiKit.Hex(0xe8573f) : c.n >= 5 ? UiKit.Hex(0xf0c04a) : Color.white;
            else InkHalo.Add(c.text, 2.5f, c.n >= 5 ? UiKit.Ink : UiKit.Cream);
            FitChain(c);
        }

        // La place du compteur de chaque héros, dite par l'écran de combat : x, haut et bas (y de scène), largeur.
        private static readonly Dictionary<int, Vector4> ChainSlots = new Dictionary<int, Vector4>();
        /// <summary>Pour le test : le bas estimé (y de scène) du compteur le plus bas, et la plus petite taille de lettres donnée.</summary>
        public static float DebugChainBottom, DebugChainMinSize = 100f;

        /// <summary>
        /// La place du compteur d'un héros : juste sous ses états, sans descendre sous « bottom » (l'orbe d'énergie, la main).
        /// L'écran de combat la redit à chaque affichage ; un compteur déjà posé se range aussitôt. Moins de 76 de large : il ne s'écrit pas.
        /// </summary>
        public static void ChainSlot(int heroId, float x, float top, float bottom, float width = 182f)
        {
            ChainSlots[heroId] = new Vector4(x, top, bottom, width);
            if (Chains.TryGetValue(heroId, out ChainW c) && c.rt != null) FitChain(c);
        }

        public static void ClearChainSlots() => ChainSlots.Clear();

        private static void FitChain(ChainW c)
        {
            float x = c.x, top = c.top, bottom = c.top + 400f, wide = 182f;
            if (ChainSlots.TryGetValue(c.hero, out Vector4 slot)) { x = slot.x; top = slot.y; bottom = slot.z; wide = slot.w; }
            c.wide = wide;
            bool shown = wide >= 76f; if (c.text.enabled != shown) c.text.enabled = shown;
            c.rt.anchoredPosition = new Vector2(x, -top);
            // hauteur d'encre : « ×N » seul 1,05 fois la taille ; avec la ligne des dégâts 1,6 fois ; les dégâts seuls 0,73 fois
            float size = c.size > 0f ? c.size : 40f;
            float k = c.n >= 2 ? (c.damage > 0 ? 1.6f : 1.05f) : (c.damage > 0 ? 0.73f : 0f);
            float room = bottom - top - (c.paper != null ? 14f : 0f);
            if (k > 0f && size * k > room) size = Mathf.Max(18f, room / k);
            c.text.fontSize = size;
            c.area = new Rect(x - 78f, top, 156f, size * k);
            if (c.paper != null)
            {
                float w = 0f;
                try { if (k > 0f && c.text.font != null) w = c.text.Measure(c.text.text).x; } catch (System.Exception) { }   // (police pas prête chez un invité)
                float edge = wide < 182f ? 24f : 40f;   // une place étroite, à côté des pastilles : des marges plus petites
                if (shown && w > wide - edge) { c.text.fontSize = size = Mathf.Max(wide < 182f ? 13f : 16f, size * (wide - edge) / w); w = wide - edge; }   // le billet ne touche pas celui du voisin
                c.paper.enabled = shown && w > 0f;
                // le billet serre ce qu'il porte et le texte est au milieu : « 24 dégâts » seul était collé en haut, un vide dessous (images de la bêta 15)
                float ink = c.n >= 2 ? (c.damage > 0 ? 1.52f : 0.8f) : 0.48f;
                c.paper.rectTransform.anchoredPosition = new Vector2(0f, -0.08f * size + 4f);
                c.paper.rectTransform.sizeDelta = new Vector2(Mathf.Max(w + edge, 72f), size * ink + (wide < 182f ? 14f : 20f));
                Vector2 billet = c.paper.rectTransform.sizeDelta;
                RectTransform words = c.text.rectTransform;
                words.anchorMin = words.anchorMax = words.pivot = new Vector2(0.5f, 1f);
                words.anchoredPosition = c.paper.rectTransform.anchoredPosition; words.sizeDelta = new Vector2(Mathf.Max(170f, billet.x), billet.y);
                c.area = new Rect(x - billet.x * 0.5f, top, billet.x, billet.y);
            }
            if (k > 0f) { DebugChainBottom = Mathf.Max(DebugChainBottom, top + size * k); DebugChainMinSize = Mathf.Min(DebugChainMinSize, size); }
        }

        /// <summary>Efface les compteurs (début de tour, tour des anges, fin de combat).</summary>
        public static void ClearChains()
        {
            foreach (ChainW c in Chains.Values) if (c.rt != null) Kill(c.rt.gameObject);
            Chains.Clear();
        }

        // ------------------------------------------------------------------ boucle

        private static void Kill(GameObject go)
        {
            if (go == null) return;
            go.SetActive(false);
            if (Application.isPlaying) UnityEngine.Object.Destroy(go); else UnityEngine.Object.DestroyImmediate(go);
        }

        /// <summary>Un nouveau combat commence : les mots, les bruits et les secousses du dernier coup d'avant, encore programmés, ne partent plus.</summary>
        public static void DropLater() => Later.Clear();

        /// <summary>Avance tout d'un pas. Appelé seul en Play ; à appeler à la main pour les captures hors Play.</summary>
        public static void Tick()
        {
            float r = Real;
            for (int i = 0; i < Later.Count; i++)
                if (Later[i].Key <= r) { Action a = Later[i].Value; Later.RemoveAt(i--); a(); }

            if (!Ready) { Items.Clear(); Chains.Clear(); return; }

            for (int i = 0; i < Items.Count; i++)
            {
                Item it = Items[i];
                float s = r - it.t0;
                if (it.rt == null || s >= it.life)
                {
                    if (it.slot >= 0) Slots[it.slot] = false;
                    if (it.rt != null) Kill(it.rt.gameObject);
                    Items.RemoveAt(i--);
                    continue;
                }
                it.tick(it, s);
            }

            foreach (ChainW c in Chains.Values)
            {
                if (c.rt == null) continue;
                int frame = Mathf.FloorToInt((r - c.bumpAt) * 12f);
                float sc = frame == 0 ? 1.5f : frame == 1 ? 1.2f : frame == 2 ? 1.06f : 1f;
                // les alliés sont à 200 px l'un de l'autre : un grand billet (« 37 dégâts ») sautait par-dessus celui du voisin
                if (c.paper != null && c.area.width > 0f) sc = Mathf.Min(sc, Mathf.Max(1.06f, 196f / c.area.width));
                if (c.wide < 182f) sc = Mathf.Min(sc, 1.05f);   // serré entre ses pastilles et celles du voisin : il ne saute presque pas
                c.rt.localScale = new Vector3(sc, sc, 1f);
                c.away = Mathf.MoveTowards(c.away, Reading(c) ? 1f : 0f, Application.isPlaying ? Time.unscaledDeltaTime * 8f : 1f);
                c.cg.alpha = ChainsHidden ? 0f : (1f - Mathf.Clamp01((r - c.touchedAt - 5f) / 0.5f)) * (1f - c.away);
            }

            if (_flash != null)
            {
                float t = r - _flashAt;
                Color c = _flash.color;
                c.a = !OffScreen && t >= 0f && t < _flashLife ? _flashAlpha * (1f - Step(t) / _flashLife) : 0f;
                _flash.color = c;
            }
        }
    }
}
