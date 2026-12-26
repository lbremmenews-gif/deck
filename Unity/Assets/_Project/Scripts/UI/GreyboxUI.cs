using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Deck.Authority;
using TMPro;
using UnityEngine;

namespace Deck.UI
{
    /// <summary>
    /// Interface greybox, construite par code. Elle n'affiche qu'une PlayerView (ce qu'un joueur a le droit de voir)
    /// et son journal, et ne fait qu'émettre des intentions : elle ne connaît ni le moteur ni le réseau.
    /// Le même écran sert au mode test local et au jeu en réseau.
    /// </summary>
    public sealed partial class GreyboxUI : MonoBehaviour
    {
        public event Action<PlayerIntent> IntentChosen;
        public event Action<int> SeatChosen;
        public event Action NewGameRequested;
        /// <summary>Retour à l'accueil depuis le menu de pause d'une partie seul (CombatScreen.Pause.cs).</summary>
        public event Action HomeRequested;
        /// <summary>Vrai si la partie se sauvegarde toute seule (partie seul lancée de l'accueil).</summary>
        public Func<bool> SavesItself;
        public event Action BotsToggled;
        public event Action LengthToggled;
        public event Action<int> ReaderFrequencyChanged;

        public const string TraitorRevealText = "Le sort est tombé sur toi. Tu es prêtre pour toujours, selon l'ordre de Melchisedec.";

        private RectTransform _root, _seatBar, _state, _actions, _logBox, _overlay, _fxLayer, _cinemaLayer;
        private RectTransform _top;
        private CombatScreen _combat;
        /// <summary>L'écran de jeu dans la DA (null si les pièces d'interface manquent : on garde la greybox).</summary>
        public CombatScreen Combat => _combat;
        /// <summary>Secondes d'animation de combat encore à montrer à l'écran (0 hors combat).</summary>
        public float CombatBusy => _combat != null ? _combat.AnimBusy : 0f;
        private TextMeshProUGUI _title, _status, _stateText, _logText;
        private GreyboxArt _art;
        private readonly Dictionary<string, RectTransform> _heroTiles = new Dictionary<string, RectTransform>();
        private readonly HashSet<int> _revealSeen = new HashSet<int>();
        private int _lastLogCount = -1, _lastLogSeat = -1;

        private PlayerView _view;
        private IReadOnlyList<EventLine> _log = Array.Empty<EventLine>();
        private SeatBarInfo _seats;

        // Sélection en cours (carte puis cible, pouvoir puis cibles, butin puis carte remplacée, forge puis carte).
        private CardView _pendingCard;
        private int _pendingPower = -1;
        private string _pendingOffer;
        private bool _pendingForge;

        public sealed class SeatBarInfo
        {
            public bool LocalSeats;          // mode test local : on peut changer de siège
            public int CurrentSeat;
            public List<string> SeatLabels = new List<string>();
            public bool BotsOn;
            /// <summary>Mode local : « Partie complète » ou « Partie courte » (vide : pas de bouton).</summary>
            public string GameLength = "";
            public string Subtitle = "";
            /// <summary>En ligne : le code de la table, montré et copiable dans le menu Échap (un ami coupé, ou une partie reprise avec un nouveau code).</summary>
            public string TableCode = "";
            /// <summary>En ligne, chez l'hôte seulement : les autres joueurs présents, pour le bouton « le robot joue pour lui » du menu.</summary>
            public List<string> HostNames = new List<string>();
            public List<bool> HostAuto = new List<bool>();
            /// <summary>Bascule le robot pour le joueur de ce rang dans HostNames.</summary>
            public Action<int> HostAutoToggled;
            /// <summary>En ligne : quitter la partie (bouton « QUITTER LA PARTIE » du menu Échap). Null : pas de bouton.</summary>
            public Action Leave;
            /// <summary>En ligne, à l'écran de fin : revenir à la même table (bouton « REJOUER »). Null : pas de bouton.</summary>
            public Action Replay;
            /// <summary>Sous « REJOUER » : qui est déjà revenu à la table (« Hiro t'attend à la table. »).</summary>
            public string ReplayNote = "";
        }

        public void Build(Camera cam, GreyboxArt art = null)
        {
            _art = art;
            // Fond papier : un carré dans le monde, derrière le canevas (le shader papier est fait pour un maillage).
            if (art != null && art.paper != null && cam != null)
            {
                GameObject paper = GameObject.CreatePrimitive(PrimitiveType.Quad);
                paper.name = "Papier";
                _paper = paper;
                if (Application.isPlaying) Destroy(paper.GetComponent<Collider>()); else DestroyImmediate(paper.GetComponent<Collider>());
                paper.transform.SetParent(transform, false);
                paper.transform.position = cam.transform.position + cam.transform.forward * 9f;
                paper.transform.rotation = cam.transform.rotation;
                float h = cam.orthographic ? cam.orthographicSize * 2f : 2f * 9f * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
                paper.transform.localScale = new Vector3(h * 16f / 9f * 1.15f, h * 1.15f, 1f);
                var r = paper.GetComponent<MeshRenderer>();
                r.sharedMaterial = art.paper;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }

            var canvasGo = new GameObject("Interface greybox", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            if (cam != null)
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 5f;
            }
            else canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            scaler.gameObject.AddComponent<ScalerFit>();
            canvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            Transform root = canvasGo.transform;
            _root = (RectTransform)root;

            RectTransform bg = UiKit.Panel("Fond", root, art != null && art.paper != null ? new Color(0, 0, 0, 0) : UiKit.Cream);
            UiKit.Stretch(bg);

            // Barre du haut : titre, sièges, statut.
            RectTransform top = UiKit.Panel("Barre du haut", root, UiKit.PanelColor);
            _top = top;
            UiKit.Anchor(top, new Vector2(0, 1), new Vector2(1, 1), new Vector2(12, -96), new Vector2(-12, -12));
            UiKit.Row(top, 10, 10);
            _title = UiKit.Text(top, "MELCHISEDEC  ·  greybox", 28, UiKit.Paper, FontStyles.Bold);
            _title.alignment = TextAlignmentOptions.MidlineLeft;
            _title.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredWidth = 470;
            _seatBar = UiKit.Rect("Sièges", top);
            UiKit.Row(_seatBar, 8);
            _seatBar.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1;
            _title.characterSpacing = 6;
            _status = UiKit.Text(top, "", 20, UiKit.Blue);
            _status.alignment = TextAlignmentOptions.MidlineRight;
            _status.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredWidth = 520;

            // Colonne gauche : état public.
            _state = UiKit.Panel("État", root, UiKit.PanelColor);
            UiKit.Anchor(_state, new Vector2(0, 0), new Vector2(0, 1), new Vector2(12, 12), new Vector2(560, -108));
            UiKit.Column(_state, 6, 16);

            // Centre : actions du siège.
            _actions = UiKit.Panel("Actions", root, UiKit.PanelColor);
            UiKit.Anchor(_actions, new Vector2(0, 0), new Vector2(1, 1), new Vector2(572, 12), new Vector2(-572, -108));
            UiKit.Column(_actions, 10, 18);

            // Droite : journal.
            _logBox = UiKit.Panel("Journal", root, UiKit.PanelColor);
            UiKit.Anchor(_logBox, new Vector2(1, 0), new Vector2(1, 1), new Vector2(-560, 12), new Vector2(-12, -108));
            UiKit.Column(_logBox, 6, 16);
            UiKit.Text(_logBox, "<b>Journal</b>  <size=16><color=#6f6559>(ce que ce siège a le droit de voir)</color></size>", 22);
            _logText = UiKit.Text(_logBox, "", 18, UiKit.Paper);
            _logText.overflowMode = TextOverflowModes.Truncate;
            _logText.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleHeight = 1;

            // Écran de jeu dans la DA : remplace la greybox quand les pièces d'interface sont là.
            if (art != null && art.uiSprites != null && art.uiSprites.Length > 0)
            {
                RectTransform screen = UiKit.Rect("Écran de jeu", root);
                UiKit.Stretch(screen);
                _combat = screen.gameObject.AddComponent<CombatScreen>();
                _combat.Build(screen, cam, art);
                _combat.IntentChosen += i => IntentChosen?.Invoke(i);
                _combat.SeatChosen += s => SeatChosen?.Invoke(s);
                _combat.NewGameRequested += () => NewGameRequested?.Invoke();
                _combat.HomeRequested += () => HomeRequested?.Invoke();
                _combat.SavesItself = () => SavesItself != null && SavesItself();
                _combat.BotsToggled += () => BotsToggled?.Invoke();
                _combat.LengthToggled += () => LengthToggled?.Invoke();
                _combat.ReaderFrequencyChanged += f => ReaderFrequencyChanged?.Invoke(f);
                _top.gameObject.SetActive(false);
                _state.gameObject.SetActive(false);
                _actions.gameObject.SetActive(false);
                _logBox.gameObject.SetActive(false);
            }

            // Couches du dessus : effets de pouvoir, puis écran de révélation.
            _fxLayer = UiKit.Rect("Effets", root);
            UiKit.Stretch(_fxLayer);
            _combat?.BuildTop(root); // mots, compteur et sous-titre au-dessus des grandes cartes d'effet
            _overlay = UiKit.Rect("Révélation", root);
            UiKit.Stretch(_overlay);
            _cinemaLayer = UiKit.Rect("Cinématique", root);
            UiKit.Stretch(_cinemaLayer);
        }

        public void SetStatus(string text, bool error)
        {
            _combat?.SetStatus(text, error);
            if (_status == null) return;
            _status.text = text ?? "";
            _status.color = error ? UiKit.Red : UiKit.Blue;
        }

        public void Render(PlayerView view, IReadOnlyList<EventLine> log, SeatBarInfo seats)
        {
            bool seatChanged = _view == null || view == null || _view.playerId != view.playerId || _view.phase != view.phase;
            _view = view;
            _log = log ?? Array.Empty<EventLine>();
            _seats = seats ?? new SeatBarInfo();
            if (seatChanged) ClearSelection();
            if (_combat != null)
            {
                int s0 = view != null ? view.playerId : -1;
                IReadOnlyList<EventLine> fresh = s0 == _lastLogSeat && _lastLogCount >= 0 && _log.Count > _lastLogCount
                    ? _log.Skip(_lastLogCount).ToList() : (IReadOnlyList<EventLine>)Array.Empty<EventLine>();
                // Le journal du début de partie est déjà écrit quand l'écran s'ouvre, et rien n'en est rejoué : la première phrase du Lecteur n'avait
                // jamais été vue de personne (26 décembre). Elle attend la fin de l'intro et de la cinématique (Narrator), puis se lit sur le Bagage.
                if (_lastLogSeat < 0 && view != null && view.hasFlow && view.flow != null && view.flow.phase == (int)Deck.Rules.Flow.FlowPhase.Bag)
                    fresh = _log.Where(l => l.kind == "lecteur").ToList();
                DeliveranceFilm(view, fresh); // avant l'écran de combat : ses bruitages se taisent, le compte rendu se pose sous le film (GreyboxUI.Films.cs)
                PactFilm(view, fresh);        // le pacte du Diable : celui qui signe, puis toute la table (même fichier)
                CoupFilm(view, fresh);        // le Coup d'État : Napoléon a vendu la place de Chef, toute la table (même fichier)
                _combat.Render(view, _log, _seats, fresh, Application.isPlaying);
                if (Application.isPlaying) FlowAudioAndCinematics(view, fresh);
                DrawOverlay();
                MaybeStartCinematic();
                string prevPhase = _lastPhase;
                int prevSeat = _lastPhaseSeat;
                _lastPhase = view != null ? view.phase : null;
                _lastPhaseSeat = s0;
                if (Application.isPlaying && view != null && !view.over && view.phase == "Combat" && prevPhase != null && prevPhase != "Combat" && prevSeat == s0)
                {
                    if (!CinematicPlaying && _entracte == null && !FilmPlayer.Playing && !PlayFusionFilm(view)) PlayEntracte(view); // combat final : le film de la fusion remplace l'entracte (GreyboxUI.Films.cs)
                    if (FightCovered) Juice.Hold(); // dès cette image : l'écran vient de lancer l'ouverture du combat
                    _combat.DropStep();             // même sans entracte (un film passait déjà) : la carte du pas restait par-dessus le combat
                }
                _lastLogSeat = s0;
                _lastLogCount = _log.Count;
                return;
            }
            Redraw();
            MaybeStartCinematic();

            // Cartes jouées depuis le dernier affichage de ce siège : l'effet de la classe sur la carte du héros.
            int seat = view != null ? view.playerId : -1;
            if (seat == _lastLogSeat && _lastLogCount >= 0 && _log.Count > _lastLogCount && Application.isPlaying)
                foreach (EventLine l in _log.Skip(_lastLogCount))
                    TriggerFrom(l);
            _lastLogSeat = seat;
            _lastLogCount = _log.Count;
        }

        /// <summary>
        /// Partie complète : la musique suit flow.music ; une ligne « voix_off » lance la réplique du narrateur (rien sans fichier) ;
        /// une ligne « possession » rejoue la cinématique (après un tribunal, Melchisédech peut changer d'hôte).
        /// </summary>
        private void FlowAudioAndCinematics(PlayerView view, IReadOnlyList<EventLine> fresh)
        {
            if (view == null || !view.hasFlow || view.flow == null) return;
            MusicPlayer.Set(view.flow.music);
            bool possession = false;
            foreach (EventLine l in fresh)
            {
                if (l.kind == "possession") possession = true; // sons, jingles et voix off : CombatScreen, Feel.OnLine
            }
            if (possession && _art != null && _art.possession != null && _cinemaLayer != null && !view.over)
            {
                // le film de la Délivrance d'abord, ou le trophée de la Révélation (CombatScreen.Trophy.cs), puis leur page à lire : NewHostTurn
                if (DeliveranceFilmOn || (_combat != null && (_combat.TrophyOpen || _combat.PageOpen))) { _newHostWaits = true; if (_combat != null) _combat.HostWaits = true; }
                else PossessionCinematic(view);
            }
        }

        /// <summary>Melchisédech a changé d'hôte : la cinématique de la possession repasse pour ce joueur (le nouvel hôte lit ensuite son rôle).</summary>
        private void PossessionCinematic(PlayerView view)
        {
            if (view == null || view.over || _art == null || _art.possession == null || _cinemaLayer == null) return;
            _revealSeen.Remove(view.playerId);
            PlayCinematic(PossessionPlan.For(view), 0f, true);
        }

        /// <summary>Le joueur a vu (et accepté) l'écran de révélation de son rôle.</summary>
        public void MarkRevealSeen(int playerId) { _revealSeen.Add(playerId); Redraw(); }

        /// <summary>Retire les effets en cours.</summary>
        public void ClearVfx()
        {
            if (_fxLayer != null) UiKit.Clear(_fxLayer);
            foreach (GameObject g in _fxBacks) if (g != null) { if (Application.isPlaying) Destroy(g); else DestroyImmediate(g); }
            _fxBacks.Clear();
        }

        /// <summary>Montre ou cache le canevas de jeu (le fond papier reste).</summary>
        public void SetVisible(bool visible) { if (_root != null) _root.gameObject.SetActive(visible); }

        // ------------------------------------------------------------ effets de pouvoir

        /// <summary>Un héros joue une carte : sa carte s'anime et l'effet de sa classe part, calé sur le coup. Un ennemi frappe : sa carte s'anime.</summary>
        private void TriggerFrom(EventLine l)
        {
            if (l.kind == "CardPlayed")
            {
                int cut = l.text.IndexOf(" joue ", StringComparison.Ordinal);
                if (cut <= 0) return;
                string hero = l.text.Substring(0, cut);
                StartAttack(hero, 0f);
                ShowVfx(hero, -1f);
            }
            else if (l.kind == "Damaged" && _view != null)
            {
                int cut = l.text.IndexOf(" inflige ", StringComparison.Ordinal);
                if (cut <= 0) return;
                string who = l.text.Substring(0, cut);
                if (_view.monsters.Any(m => m.name == who)) StartAttack("m:" + who, 0f);
            }
        }

        // ------------------------------------------------------------ cartes animées (planches)

        private sealed class CardAnim { public Material Mat; public float AttackStart = -1f; public int Offset; }
        private readonly Dictionary<string, CardAnim> _anims = new Dictionary<string, CardAnim>();
        private static float AnimClock => Time.realtimeSinceStartup;

        /// <summary>Lance l'action d'une carte (héros : son nom ; ennemi : « m: » + nom). « depuis » recule le départ (captures).</summary>
        public void StartAttack(string key, float elapsed)
        {
            if (!_anims.TryGetValue(key, out CardAnim a)) return;
            if (elapsed <= 0f && a.AttackStart >= 0f && AnimClock - a.AttackStart < 0.8f) return; // déjà en plein coup
            a.AttackStart = AnimClock - Mathf.Max(elapsed, 0f);
            TickAnimations();
        }

        /// <summary>Avance toutes les cartes animées d'après l'horloge (pas de 1/12 s).</summary>
        public void TickAnimations()
        {
            float now = AnimClock;
            foreach (CardAnim a in _anims.Values)
                if (a.Mat != null) a.Mat.SetFloat("_Frame", Deck.Vfx.CardFlipbook.FrameAt(now, a.AttackStart, a.Offset));
        }

        private void Update()
        {
            TickAnimations();
            TickCinematic();
            TickFilms();
            if (_cinema == CinemaState.NotPlayed && _view != null && !IntroHoldsTheStart) MaybeStartCinematic(); // l'intro est passée : la possession
            if (FightCovered) Juice.Hold(); // l'entracte, ou le film du combat final : l'ouverture du combat attend qu'on le voie
            if (_combat != null) _combat.InputBlocked = CinematicPlaying || _entracte != null || FilmPlayer.Playing || _combat.TrophyOpen; // le trophée : ni raccourci ni bulle dessous
            // Salem se tait tant qu'un écran passe devant la partie : la révélation du rôle (avant « j'accepte »), une cinématique, un film
            bool behind = (_overlay != null && _overlay.childCount > 0) || CinematicPlaying || _entracte != null || FilmPlayer.Playing;
            if (_combat != null) _combat.GuideWait = behind || _combat.TrophyOpen;
            if (_combat != null && CinematicPlaying) _combat.RoleUntil = Time.unscaledTime + CombatScreen.RoleRead;   // puis le possédé, lui seul, lit son rôle
            Narrator.Behind = behind || (_combat != null && _combat.AtStand);   // la phrase du Lecteur attend de même ; à un stand de la fête aussi, elle couvrait son nom
        }

        private void LateUpdate() => NewHostTurn();

        private Material AnimMaterial(string key, Texture2D flip)
        {
            if (!_anims.TryGetValue(key, out CardAnim a))
            {
                a = new CardAnim { Offset = Mathf.Abs(key.GetHashCode()) % Deck.Vfx.CardFlipbook.IdleFrames };
                _anims[key] = a;
            }
            if (a.Mat == null || a.Mat.mainTexture != flip)
            {
                a.Mat = new Material(_art.cardInk) { mainTexture = flip };
                a.Mat.SetFloat("_Cols", Deck.Vfx.CardFlipbook.Columns);
                a.Mat.SetFloat("_Rows", Deck.Vfx.CardFlipbook.Rows);
            }
            return a.Mat;
        }

        /// <summary>Décalage entre le début de l'action d'une carte et le temps de l'effet : le coup de l'effet (vers 0,9 s) tombe sur l'image 20 de la planche.</summary>
        public static float VfxLead => 0.9f - Deck.Vfx.CardFlipbook.HitTime;

        private readonly List<GameObject> _fxBacks = new List<GameObject>();

        /// <summary>
        /// Lance l'effet de la classe sur la carte du héros nommé ; un temps fixe (≥ 0) fige l'effet (captures).
        /// Deux couches : l'encre (tache, éclaboussures) derrière la rangée de cartes, le trait (anneau, griffes…) par-dessus.
        /// </summary>
        public void ShowVfx(string heroName, float fixedTime)
        {
            if (_art == null || _art.vfx == null || !_heroTiles.TryGetValue(heroName, out RectTransform tile) || tile == null) return;
            _art.HeroCard(heroName, out int kind);
            if (kind < 0) return;
            if (kind > 3) kind = 0; // le Poisson et le Chien : l'encre du Rat en attendant la leur
            Canvas.ForceUpdateCanvases();
            const float extent = 1.5f;
            float seed = UnityEngine.Random.value * 10f;
            // Le repère de l'effet est [-1, 1] ; la carte y occupe 0,8 de large. Le carré déborde de 1,5 pour les bords.
            float side = tile.rect.width / 0.4f * 0.5f * extent;
            Vector3 center = tile.TransformPoint(tile.rect.center);

            Material Layer(Transform parent, float layer, out GameObject go)
            {
                RectTransform fx = UiKit.Rect((layer < 0.5f ? "Encre " : "Effet ") + heroName, parent);
                fx.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().ignoreLayout = true;
                var img = fx.gameObject.AddComponent<UnityEngine.UI.RawImage>();
                img.raycastTarget = false;
                var mat = new Material(_art.vfx);
                mat.SetFloat("_Effect", kind);
                mat.SetFloat("_Layer", layer);
                mat.SetFloat("_Extent", extent);
                mat.SetFloat("_Seed", seed);
                mat.SetFloat("_T", Mathf.Max(fixedTime, 0f));
                img.material = mat;
                fx.anchorMin = fx.anchorMax = new Vector2(0.5f, 0.5f);
                fx.sizeDelta = new Vector2(side, side);
                fx.position = center;
                go = fx.gameObject;
                return mat;
            }

            Material front = Layer(_fxLayer, 1f, out GameObject frontGo);
            Material back = null;
            GameObject backGo = null;
            Transform row = tile.parent != null ? tile.parent.parent : null; // image → carte → rangée des héros
            if (row != null)
            {
                back = Layer(row, 0f, out backGo);
                backGo.transform.SetAsFirstSibling();
                _fxBacks.Add(backGo);
            }
            if (fixedTime < 0f && Application.isPlaying) StartCoroutine(AnimateVfx(frontGo, front, backGo, back));
        }

        private System.Collections.IEnumerator AnimateVfx(GameObject go, Material mat, GameObject backGo, Material back)
        {
            for (float t = VfxLead; t < 3.6f && (go != null || backGo != null); t += Time.deltaTime)
            {
                mat.SetFloat("_T", t);
                if (back != null) back.SetFloat("_T", t);
                yield return null;
            }
            if (go != null) Destroy(go);
            if (backGo != null) Destroy(backGo);
            Destroy(mat);
            if (back != null) Destroy(back);
        }

        // ------------------------------------------------------------ cartes (héros et ennemis)

        private RectTransform CardTile(Transform parent, Texture2D tex, string caption, bool highlight, bool dead, float width, string animKey = null)
        {
            RectTransform tile = UiKit.Rect("Carte", parent);
            UiKit.Column(tile, 2, 0).childAlignment = TextAnchor.UpperCenter;
            var le = tile.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            le.preferredWidth = width;
            le.flexibleWidth = 0;
            RectTransform pic = UiKit.Rect("Image", tile);
            var ple = pic.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            ple.preferredWidth = width;
            ple.preferredHeight = width * 1.5625f;
            ple.flexibleWidth = 0;
            ple.flexibleHeight = 0;
            if (tex != null)
            {
                var img = pic.gameObject.AddComponent<UnityEngine.UI.RawImage>();
                img.raycastTarget = false;
                Texture2D flip = _art != null && animKey != null && !dead ? _art.FlipFor(tex) : null;
                if (flip != null && _art.cardInk != null)
                {
                    img.texture = flip;
                    img.material = AnimMaterial(animKey, flip);
                }
                else
                {
                    img.texture = tex;
                    if (_art != null && _art.cardInk != null && !dead) img.material = _art.cardInk;
                }
                if (dead) img.color = new Color(0.55f, 0.52f, 0.48f, 0.6f);
            }
            else
            {
                var img = pic.gameObject.AddComponent<UnityEngine.UI.Image>();
                img.color = UiKit.ButtonColor;
                UiKit.InkOutline(pic.gameObject);
            }
            if (highlight)
            {
                // Bandeau ocre sous la carte du siège courant.
                RectTransform band = UiKit.Panel("Repère", tile, UiKit.Ochre);
                band.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 8;
            }
            TextMeshProUGUI t = UiKit.Text(tile, caption, 15, UiKit.Ink);
            t.alignment = TextAlignmentOptions.Top;
            return pic;
        }

        // ------------------------------------------------------------ cinématique de la possession

        /// <summary>On ne peut passer la cinématique qu'après ce délai (secondes).</summary>
        public const float CinematicSkipDelay = 2f;
        /// <summary>Fin de la cinématique (jouée, ou passée) : l'écran de révélation peut suivre.</summary>
        public event Action CinematicFinished;

        private enum CinemaState { NotPlayed, Playing, Done }
        private CinemaState _cinema = CinemaState.NotPlayed;
        private Deck.Vfx.PossessionCinematic _cinemaPlayer;
        private Material _cinemaMat;
        private TextMeshProUGUI _cinemaHint;
        private SkipHold _cinemaSkip;

        public bool CinematicPlaying => _cinema == CinemaState.Playing;
        /// <summary>Pour les essais : l'écran du rôle (« le sort est tombé sur toi ») est à l'écran.</summary>
        public bool DebugRoleShown => _overlay != null && _overlay.childCount > 0;
        /// <summary>Les paramètres envoyés au shader pour ce joueur (pour les tests et le journal).</summary>
        public PossessionPlan CinematicPlan { get; private set; }

        private GameObject _paper;

        /// <summary>
        /// La partie en ligne est finie ou quittée : cet écran s'en va, OnlineGame en construit un neuf pour la suivante. L'écran de combat
        /// garde des dizaines de souvenirs de sa partie (avis déjà lus, étages vus, films passés) : réutilisé tel quel, il cachait par
        /// exemple les premiers comptes rendus de la partie d'après.
        /// </summary>
        public void Discard()
        {
            ResetForNewGame();
            _view = null;
            IntentChosen = null; SeatChosen = null; NewGameRequested = null; HomeRequested = null; SavesItself = null; BotsToggled = null; LengthToggled = null; ReaderFrequencyChanged = null; CinematicFinished = null;
            Juice.ClearStamps(); Juice.ClearChains();
            if (_root != null) { _root.gameObject.SetActive(false); Destroy(_root.gameObject); }
            if (_paper != null) { _paper.SetActive(false); Destroy(_paper); }
            enabled = false;
            Destroy(this);
        }

        /// <summary>Nouvelle partie : la cinématique et l'écran de révélation seront rejoués.</summary>
        public void ResetForNewGame()
        {
            StopCinematic(false);
            _cinema = CinemaState.NotPlayed;
            if (_entracte != null) _entracte.Skip();
            _entracte = null;
            _lastPhase = null;
            _revealSeen.Clear();
            _lastLogCount = -1;
            if (_combat != null) _combat.ForgetAbduction();
            FilmsForNewGame();
        }

        /// <summary>
        /// Lance la cinématique plein écran pour le joueur de cette vue (une fois par partie et par écran) ;
        /// le traître voit le sort tomber sur lui, les loyaux voient l'œil se refermer sans choisir. Même durée pour tous.
        /// </summary>
        private void MaybeStartCinematic()
        {
            if (_cinema != CinemaState.NotPlayed || _view == null || _view.over || !Application.isPlaying) return;
            // l'intro d'abord (GreyboxUI.Films.cs) : elle part ici, et la cinématique attend qu'elle ait fini ou qu'on l'ait passée
            if (!_introFilmDone) TickFilms();
            if (IntroHoldsTheStart || _cinema != CinemaState.NotPlayed) return;   // partie déjà entamée : TickFilms a rangé la cinématique
            if (_art == null || _art.possession == null || _cinemaLayer == null) { _cinema = CinemaState.Done; return; }
            PlayCinematic(PossessionPlan.For(_view), 0f, true);
        }

        /// <summary>Affiche la cinématique ; « figée » ≥ 0 montre un instant précis sans la jouer (captures).</summary>
        public void PlayCinematic(PossessionPlan plan, float frozenAt, bool play)
        {
            StopCinematic(false);
            CinematicPlan = plan;
            _cinema = CinemaState.Playing;

            RectTransform veil = UiKit.Panel("Voile de la cinématique", _cinemaLayer, UiKit.Ink);
            UiKit.Stretch(veil);
            veil.GetComponent<UnityEngine.UI.Image>().raycastTarget = true; // rien ne se clique dessous
            RectTransform screen = UiKit.Rect("La possession", _cinemaLayer);
            UiKit.Stretch(screen);
            var img = screen.gameObject.AddComponent<UnityEngine.UI.RawImage>();
            img.raycastTarget = false;
            _cinemaMat = new Material(_art.possession);
            // Un héros à débloquer joue à cette table : la planche montre les héros de CETTE table, pas les quatre d'entrée.
            Texture tableAtlas = CinemaAtlas(_view, out int mySlot);
            if (tableAtlas != null)
            {
                _cinemaMat.mainTexture = tableAtlas;
                if (plan.Reveal > 0.5f && mySlot >= 0) { plan = plan.WithChosen(mySlot); CinematicPlan = plan; }
            }
            else _cinemaMat.mainTexture = LocArt.Of(_cinemaMat.mainTexture as Texture2D);
            img.material = _cinemaMat;
            UpdateCinemaAspect();

            _cinemaPlayer = screen.gameObject.AddComponent<Deck.Vfx.PossessionCinematic>();
            _cinemaPlayer.playOnEnable = false;
            _cinemaPlayer.materialTarget = _cinemaMat;
            _cinemaPlayer.slots = tableAtlas != null ? _cinemaSlots : null; // les yeux suivent le héros de la carte, pas sa place sur la planche
            _cinemaPlayer.traitorText = LocArt.Of(_art.possessionTextTraitor);
            _cinemaPlayer.loyalText = LocArt.Of(_art.possessionTextLoyal);
            bool traitor = plan.Reveal > 0.5f;
            if (play)
            {
                _cinemaPlayer.Finished += () => StopCinematic(true);
                Debug.Log("[CINEMATIQUE] début, siège " + (_view != null ? _view.playerId : -1) + ", durée " + Deck.Vfx.PossessionCinematic.Duration + " s");
                _cinemaPlayer.Play(plan.Chosen, traitor);
            }
            else _cinemaPlayer.Show(Mathf.Max(frozenAt, 0f), plan.Chosen, traitor);

            _cinemaHint = UiKit.Text(_cinemaLayer, SkipHold.Hint, 20, UiKit.Ink, FontStyles.Italic);
            _cinemaHint.alignment = TextAlignmentOptions.MidlineRight;
            _cinemaHint.textWrappingMode = TextWrappingModes.NoWrap;
            UiKit.Anchor(_cinemaHint.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-420, 18), new Vector2(-24, 52));
            // le rond qui se remplit tant qu'on reste appuyé, à gauche de la consigne (il vit et meurt avec elle)
            _cinemaSkip = new SkipHold();
            // revue22 : chez les invités en ligne, l'interface est encore cachée au début de la cinématique ; un texte TMP
            // jamais activé n'a pas de matériau et GetPreferredValues lève une NullReferenceException : largeur estimée alors
            float hintW = 300f;
            if (_cinemaHint.gameObject.activeInHierarchy && _cinemaHint.font != null)
            {
                try { hintW = _cinemaHint.Measure(SkipHold.Hint).x; } catch (System.NullReferenceException) { hintW = 300f; }
            }
            _cinemaSkip.AttachRing(_cinemaHint.rectTransform, 396f - hintW - 24f, 17f, 28f, UiKit.Ink);
            _cinemaHint.gameObject.SetActive(!play && frozenAt >= CinematicSkipDelay);
            Redraw();
        }

        private RenderTexture _cinemaAtlas;
        /// <summary>Pour le test : les héros de la dernière planche composée pour la table (vide : la planche d'origine).</summary>
        public string DebugCinemaAtlas = "";
        /// <summary>Les héros de la planche composée, place par place (null : la planche d'origine).</summary>
        private string[] _cinemaSlots;
        /// <summary>Pour le test : le héros dont la cinématique peint les yeux (vide : pas de cinématique).</summary>
        public string DebugCinemaEyesHero => _cinemaPlayer != null ? _cinemaPlayer.ChosenHero : "";

        /// <summary>
        /// La planche des quatre héros de la cinématique, composée pour cette table quand le Poisson ou le Chien y joue
        /// (la planche d'origine ne connaît que les quatre héros d'entrée). mySlot : la place de mon héros dessus.
        /// Rend null s'il n'y a rien à changer, ou si la composition échoue (la planche d'origine sert alors).
        /// </summary>
        private Texture CinemaAtlas(PlayerView view, out int mySlot)
        {
            mySlot = -1;
            DebugCinemaAtlas = "";
            _cinemaSlots = null;
            if (view == null || _art == null) return null;
            var order = new List<string>();
            foreach (SeatView s in view.seats) { string id = ArcanaAuthority.ToArcana(s.className); if (!order.Contains(id)) order.Add(id); }
            if (!order.Contains("poisson") && !order.Contains("chien")) return null;
            foreach (string id in ArcanaAuthority.ClassIds) if (order.Count < 4 && !order.Contains(id)) order.Add(id);
            if (order.Count > 4) order.RemoveRange(4, order.Count - 4);
            try
            {
                if (_cinemaAtlas == null)
                    _cinemaAtlas = new RenderTexture(2048, 800, 0, RenderTextureFormat.ARGB32) { name = "Planche des héros de la table", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                RenderTexture prev = RenderTexture.active;
                RenderTexture.active = _cinemaAtlas;
                GL.Clear(false, true, UiKit.Cream);
                GL.PushMatrix();
                GL.LoadPixelMatrix(0, 2048, 800, 0);
                for (int i = 0; i < order.Count; i++)
                {
                    Texture2D card = _art.HeroCard(order[i], out _);
                    if (card != null) Graphics.DrawTexture(new Rect(i * 512, 0, 512, 800), card);
                }
                GL.PopMatrix();
                RenderTexture.active = prev;
                mySlot = order.IndexOf(ArcanaAuthority.ToArcana(view.className));
                DebugCinemaAtlas = string.Join(",", order);
                _cinemaSlots = order.ToArray();
                return _cinemaAtlas;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[CINEMATIQUE] planche de la table non composée : " + e.Message);
                mySlot = -1;
                return null;
            }
        }

        private void UpdateCinemaAspect()
        {
            if (_cinemaMat == null || _cinemaLayer == null) return;
            Rect r = _cinemaLayer.rect;
            if (r.height > 1f) _cinemaMat.SetFloat("_Aspect", r.width / r.height);
        }

        private void TickCinematic()
        {
            if (_cinema != CinemaState.Playing || _cinemaPlayer == null) return;
            UpdateCinemaAspect();
            bool canSkip = _cinemaPlayer.Elapsed >= CinematicSkipDelay;
            if (_cinemaHint != null && _cinemaHint.gameObject.activeSelf != canSkip) _cinemaHint.gameObject.SetActive(canSkip);
            if (!canSkip || !_cinemaPlayer.IsPlaying) return;
            // rester appuyé deux secondes (clic, Espace, Entrée, Échap) : le rond se remplit, puis la cinématique passe
            if (_cinemaSkip != null && _cinemaSkip.Tick(Mathf.Min(Time.unscaledDeltaTime, 0.1f), true)) _cinemaPlayer.Stop();
        }

        // ------------------------------------------------------------ entracte entre les combats (l'ange aux yeux)

        private EntracteCinematic _entracte;
        private string _lastPhase;
        private int _lastPhaseSeat = -1;

        /// <summary>L'entracte de l'ange aux yeux est à l'écran.</summary>
        public bool EntractePlaying => _entracte != null;
        /// <summary>Un combat commence sous une page opaque : l'entracte, le film de la fusion au combat final (fondus compris), une page à lire, ou la gueule d'un sabotage.</summary>
        private bool FightCovered => _entracte != null || (FilmPlayer.Playing && FilmPlayer.Current.StartsWith("fusion_", StringComparison.Ordinal)) || (_combat != null && (_combat.PageHoldsFight || _combat.OmenHoldsFight));
        public EntracteCinematic Entracte => _entracte;

        /// <summary>Avant chaque nouveau combat : l'ange aux yeux s'ouvre sur le papier, puis le nom des adversaires s'écrit à l'encre.</summary>
        public void PlayEntracte(PlayerView v)
        {
            if (_cinemaLayer == null || _art == null || _art.angel == null) return;
            string over = v.chapter > 0 ? "CHAPITRE " + v.chapter + (string.IsNullOrEmpty(v.chapterName) ? "" : "  ·  " + v.chapterName.ToUpperInvariant()) : "";
            // sur la grande carte, on compte les étages : « CHAPITRE 5 » au deuxième étage ne disait rien à personne
            var g = v.hasFlow && v.flow != null ? v.flow.grid : null;
            if (g != null && g.on && g.floors > 1) over = "ÉTAGE " + (g.floor + 1) + "  ·  " + (g.floorName ?? "").ToUpperInvariant();
            string title = EntracteCinematic.Names(v.monsters.Select(m => m.name));
            _entracte = EntracteCinematic.Create(_cinemaLayer, _art, over, title);
            EntracteCinematic mine = _entracte;
            _entracte.Finished += () => { if (_entracte == mine) _entracte = null; Debug.Log("[ENTRACTE] fin"); };
            Debug.Log("[ENTRACTE] début : " + title);
        }

        /// <summary>Passe la cinématique (comme un clic du joueur).</summary>
        public void SkipCinematic() { if (CinematicPlaying) StopCinematic(true); FilmPlayer.Skip(); }

        private void StopCinematic(bool finished)
        {
            if (_cinemaLayer != null) UiKit.Clear(_cinemaLayer);
            if (_cinemaMat != null) { if (Application.isPlaying) Destroy(_cinemaMat); else DestroyImmediate(_cinemaMat); }
            _cinemaMat = null;
            _cinemaPlayer = null;
            _cinemaHint = null;
            _cinemaSkip = null;
            if (!finished) return;
            _cinema = CinemaState.Done;
            Debug.Log("[CINEMATIQUE] fin");
            Redraw();
            CinematicFinished?.Invoke();
        }

        // ------------------------------------------------------------ révélation du rôle

        private void DrawOverlay()
        {
            UiKit.Clear(_overlay);
            PlayerView v = _view;
            if (v == null || !v.isTraitor || v.over || _revealSeen.Contains(v.playerId) || _cinema == CinemaState.Playing) return;
            // en jeu, le rôle ne se lit qu'après la cinématique ; elle-même attend l'intro du début de partie
            if (Application.isPlaying && _cinema == CinemaState.NotPlayed && _art != null && _art.possession != null && _cinemaLayer != null) return;
            // un nouvel hôte lit d'abord comme les autres ce qui vient d'arriver, puis voit la cinématique (NewHostTurn). Il lisait « LE SORT EST TOMBÉ SUR TOI »
            // avant le verdict du tribunal, et une deuxième fois après (partie jouée comme un joueur, 26 décembre)
            if (_newHostWaits) return;
            // de retour en plein mini-jeu après une coupure, le possédé relit son rôle quand le jeu est fini : rien ne couvre ce qui se joue
            if (v.hasFlow && CombatScreen.LivePlaying(v.flow)) return;
            DrawRevealV2(v.playerId);
        }

        private void ClearSelection()
        {
            _pendingCard = null;
            _pendingPower = -1;
            _pendingOffer = null;
            _pendingForge = false;
        }

        private void Redraw()
        {
            if (_combat != null) { DrawOverlay(); return; }
            DrawSeats();
            DrawState();
            DrawActions();
            DrawLog();
            DrawOverlay();
        }

        // ------------------------------------------------------------ sièges

        private void DrawSeats()
        {
            UiKit.Clear(_seatBar);
            if (_seats.LocalSeats)
            {
                for (int i = 0; i < _seats.SeatLabels.Count; i++)
                {
                    int seat = i;
                    UiKit.Button(_seatBar, _seats.SeatLabels[i], () => SeatChosen?.Invoke(seat), true, seat == _seats.CurrentSeat, 60, 18)
                        .GetComponent<UnityEngine.UI.LayoutElement>().preferredWidth = 170;
                }
                UiKit.Button(_seatBar, _seats.BotsOn ? "Robots : oui" : "Robots : non", () => BotsToggled?.Invoke(), true, _seats.BotsOn, 60, 18)
                    .GetComponent<UnityEngine.UI.LayoutElement>().preferredWidth = 150;
                UiKit.Button(_seatBar, "Nouvelle partie", () => NewGameRequested?.Invoke(), true, false, 60, 18)
                    .GetComponent<UnityEngine.UI.LayoutElement>().preferredWidth = 170;
            }
            else
            {
                TextMeshProUGUI t = UiKit.Text(_seatBar, _seats.Subtitle, 20, UiKit.Muted);
                t.alignment = TextAlignmentOptions.MidlineLeft;
            }
        }

        // ------------------------------------------------------------ état public

        private void DrawState()
        {
            UiKit.Clear(_state);
            _heroTiles.Clear();
            _stateText = UiKit.Text(_state, "", 21);
            PlayerView v = _view;
            if (v == null) { _stateText.text = "En attente de l'hôte…"; return; }
            var sb = new StringBuilder();
            sb.Append("<size=26><b>").Append(v.className).Append("</b></size>");
            if (v.isTraitor) sb.Append("  <color=#c2412b><b>TRAÎTRE</b></color>");
            if (v.repenti) sb.Append("  <color=#4f7d55>repenti</color>");
            sb.Append("\n<color=#6f6559>Chapitre ").Append(v.chapter).Append(v.chapterName.Length > 0 ? " · " + v.chapterName : "")
              .Append("\nPhase : ").Append(v.phaseLabel).Append(v.round > 0 && v.phase == "Combat" ? " · tour " + v.round : "")
              .Append("\nCorruption : ").Append(v.corruption).Append(" / ").Append(v.corruptionThreshold).Append("</color>\n");
            if (v.phase != "Combat") sb.Append("PV : ").Append(v.hp).Append(" / ").Append(v.maxHp).Append('\n');
            if (v.over) sb.Append("\n<size=28><b>").Append(v.winner).Append("</b></size>\n");

            _stateText.text = sb.ToString();

            // Les héros : une carte par siège.
            RectTransform heroRow = TileRow("Héros");
            if (v.phase == "Combat" && v.heroes.Count > 0)
            {
                foreach (UnitView h in v.heroes)
                {
                    Texture2D tex = _art != null ? _art.HeroCard(h.name, out _) : null;
                    _heroTiles[h.name] = CardTile(heroRow, tex, UnitCaption(h), h.playerId == v.playerId, !h.alive, 118, h.name);
                }
            }
            else
            {
                foreach (SeatView s in v.seats)
                {
                    Texture2D tex = _art != null ? _art.HeroCard(s.className, out _) : null;
                    _heroTiles[s.className] = CardTile(heroRow, tex, "<b>" + s.className + "</b>" + (s.repenti ? "\n<color=#4f7d55>repenti</color>" : ""), s.playerId == v.playerId, false, 118, s.className);
                }
            }

            if (v.phase != "Combat") return;
            if (v.creatures.Count > 0)
            {
                var csb = new StringBuilder("<b>Créatures</b>\n");
                foreach (UnitView c in v.creatures) csb.Append(UnitLine(c, false)).Append(" <color=#6f6559>(").Append(c.owner).Append(")</color>\n");
                UiKit.Text(_state, csb.ToString(), 17);
            }
            // Les ennemis : des cartes du Paradis.
            RectTransform enemyRow = TileRow("Le Paradis");
            foreach (UnitView m in v.monsters)
            {
                bool boss = m.name.Contains("Melchis") || m.name.Contains("Gardien");
                Texture2D tex = _art != null ? _art.EnemyCard(m.id, m.name, boss) : null;
                string cap = UnitCaption(m) + (m.intent.Length > 0 ? "\n<color=#c2412b>→ " + m.intent + "</color>" : "");
                CardTile(enemyRow, tex, cap, false, !m.alive, v.monsters.Count > 3 ? 104 : 140, "m:" + m.name);
            }
        }

        private RectTransform TileRow(string title)
        {
            UiKit.Text(_state, "<b>" + title + "</b>", 20);
            RectTransform row = UiKit.Rect("Rangée " + title, _state);
            var h = UiKit.Row(row, 10);
            h.childForceExpandHeight = false;
            h.childAlignment = TextAnchor.UpperLeft;
            return row;
        }

        private static string UnitCaption(UnitView u)
        {
            var sb = new StringBuilder();
            sb.Append("<b>").Append(u.name).Append("</b>\n");
            sb.Append(u.alive ? u.hp + "/" + u.maxHp + " PV" : "<color=#c2412b>à terre</color>");
            if (u.block > 0) sb.Append(" · bouclier ").Append(u.block);
            if (u.marks > 0) sb.Append("\nmarques ").Append(u.marks);
            if (u.taunting) sb.Append("\n<i>provoque</i>");
            if (u.playerId >= 0 && u.endedTurn && u.alive) sb.Append("\n<color=#6f6559>(a fini)</color>");
            return sb.ToString();
        }

        private static string UnitLine(UnitView u, bool me)
        {
            var sb = new StringBuilder();
            sb.Append(me ? "<color=#9a6d10>► " : "• ").Append(u.name).Append(me ? "</color>" : "");
            sb.Append("  ").Append(u.alive ? u.hp + "/" + u.maxHp + " PV" : "<color=#c2412b>à terre</color>");
            if (u.block > 0) sb.Append("  🛡").Append(u.block);
            if (u.marks > 0) sb.Append("  marques ").Append(u.marks);
            if (u.taunting) sb.Append("  <i>provoque</i>");
            if (u.playerId >= 0 && u.endedTurn && u.alive) sb.Append("  <color=#6f6559>(a fini)</color>");
            return sb.ToString().Replace("🛡", "bouclier ");
        }

        // ------------------------------------------------------------ journal

        private void DrawLog()
        {
            var lines = _log.Skip(Math.Max(0, _log.Count - 34)).Select(l => Colorize(l));
            _logText.text = string.Join("\n", lines);
        }

        private static string Colorize(EventLine l)
        {
            string t = l.text;
            switch (l.kind)
            {
                case "RoundStarted": case "ChapterStarted": return "<b><color=#9a6d10>" + t + "</color></b>";
                case "RoleRevealed": case "ObjectiveAssigned": case "ObjectiveCompleted": case "Sabotage": return "<color=#c2412b>" + t + "</color>";
                case "Clue": return "<color=#4f7d55>" + t + "</color>";
                case "IntentSet": return "<color=#6f6559>" + t + "</color>";
                default: return t;
            }
        }

        // ------------------------------------------------------------ actions

        private void Send(PlayerIntent intent)
        {
            ClearSelection();
            IntentChosen?.Invoke(intent);
        }

        private void Header(string text) => UiKit.Text(_actions, text, 26, UiKit.Paper, FontStyles.Bold);
        private void Note(string text) => UiKit.Text(_actions, text, 19, UiKit.Muted);

        private void DrawActions()
        {
            UiKit.Clear(_actions);
            PlayerView v = _view;
            if (v == null) { Note("En attente de l'hôte…"); return; }
            int p = v.playerId;
            if (v.over) { Header(v.winner); Note("Le journal révèle qui était le traître."); return; }
            switch (v.phase)
            {
                case "Combat": DrawCombat(v, p); break;
                case "Reward": DrawReward(v, p); break;
                case "PathChoice": DrawChoice(v.pathPending, "Choisissez le chemin", "Vote", v.pathOptions, o => PlayerIntent.Of(p, IntentKind.ChoosePath, o.index)); break;
                case "Event":
                    Header(v.eventTitle);
                    Note(v.eventText);
                    DrawChoice(v.eventPending, null, "Choix secret", v.eventOptions, o => PlayerIntent.Of(p, IntentKind.ChooseEvent, o.index));
                    break;
                case "Camp": DrawCamp(v, p); break;
                case "Vote": DrawChoice(v.votePending, "Votez pour désigner le traître", "Vote secret", v.voteCandidates, o => PlayerIntent.Of(p, IntentKind.Vote, o.index)); break;
                default: Note("En attente…"); break;
            }
        }

        private void DrawChoice(bool pending, string title, string kind, List<OptionView> options, Func<OptionView, PlayerIntent> make)
        {
            if (title != null) Header(title);
            if (!pending) { Note(kind + " envoyé. En attente des autres joueurs…"); return; }
            foreach (OptionView o in options)
            {
                OptionView opt = o;
                string label = o.text.Length > 0 ? o.label + "  <size=17>— " + o.text + "</size>" : o.label;
                UiKit.Button(_actions, label, () => Send(make(opt)), o.allowed, false, 56);
            }
        }

        private void DrawCombat(PlayerView v, int p)
        {
            if (v.downed) { Header("Ton héros est à terre"); Note("Attends la fin du combat."); return; }
            Header("Ta main  <size=20><color=#6f6559>· " + v.hand.Count + (v.hand.Count > 1 ? " cartes" : " carte") + " · </color><color=#2b4f8f>énergie " + v.energy + "</color></size>");
            if (v.endedTurn) Note("Tour fini. En attente des autres joueurs…");

            if (_pendingCard != null) { DrawTargets(v, "Cible pour " + _pendingCard.name, _pendingCard.validTargets, id => Send(PlayerIntent.Of(p, IntentKind.PlayCard, _pendingCard.instanceId, id))); return; }
            if (_pendingPower >= 0) { DrawPowerTargets(v, p); return; }

            Transform handArea = HandArea(v.hand.Count);
            foreach (CardView c in v.hand)
            {
                CardView card = c;
                string label = "<b>" + c.name + "</b> (" + c.cost + ")  <size=17>" + c.text + "</size>";
                UiKit.Button(handArea, label, () =>
                {
                    if (card.validTargets.Count > 0 && (card.targetKind == 1 || card.targetKind == 2)) { _pendingCard = card; Redraw(); }
                    else Send(PlayerIntent.Of(p, IntentKind.PlayCard, card.instanceId, -1));
                }, c.playable, false, 62);
            }
            UiKit.Button(_actions, "Fin du tour", () => Send(PlayerIntent.Of(p, IntentKind.EndTurn)), !v.endedTurn, false, 56);

            if (v.isTraitor)
            {
                UiKit.Text(_actions, "<color=#c2412b><b>Pouvoirs maudits</b></color>  <size=18>charges : " + v.traitorCharges + (v.canUsePower ? "" : " · indisponible ce tour") + "</size>", 22);
                foreach (OptionView o in v.powers)
                {
                    OptionView power = o;
                    UiKit.Button(_actions, o.label + "  <size=17>— " + o.text + "</size>", () => { _pendingPower = power.index; Redraw(); }, o.allowed, false, 50);
                }
            }
        }

        /// <summary>Main de taille variable : au-delà de 6 cartes, elle défile (molette ou glisser).</summary>
        private Transform HandArea(int count)
        {
            if (count <= 6) return _actions;
            RectTransform scroll = UiKit.Rect("Main (défilement)", _actions);
            scroll.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 6 * 72;
            var bg = scroll.gameObject.AddComponent<UnityEngine.UI.Image>();
            bg.color = new Color(0, 0, 0, 0.04f);
            scroll.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
            var sr = scroll.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();
            sr.horizontal = false;
            sr.scrollSensitivity = 30f;
            sr.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
            sr.viewport = scroll;
            RectTransform content = UiKit.Rect("Contenu", scroll);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = new Vector2(0, 0);
            content.offsetMax = new Vector2(-6, 0);
            UiKit.Column(content, 10, 4);
            content.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>().verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
            sr.content = content;
            return content;
        }

        private void DrawPowerTargets(PlayerView v, int p)
        {
            // chaque Voix vise ce que les règles acceptent (OptionView.targets) : un ange ou un héros, une seule cible
            OptionView power = v.powers.First(o => o.index == _pendingPower);
            List<int> ids = power.targets ?? new List<int>();
            DrawTargets(v, "Cible de " + power.label, ids, id => Send(PlayerIntent.Of(p, IntentKind.UsePower, _pendingPower, id)));
        }

        private void DrawTargets(PlayerView v, string title, List<int> ids, Action<int> pick)
        {
            Header(title);
            foreach (int id in ids)
            {
                int target = id;
                UnitView u = v.heroes.Concat(v.creatures).Concat(v.monsters).FirstOrDefault(x => x.id == id);
                if (u == null) continue;
                UiKit.Button(_actions, u.name + "  <size=17>(" + u.hp + "/" + u.maxHp + " PV)</size>", () => pick(target), true, false, 54);
            }
            UiKit.Button(_actions, "Annuler", () => { ClearSelection(); Redraw(); }, true, false, 46);
        }

        private void DrawReward(PlayerView v, int p)
        {
            Header("Butin");
            if (!v.rewardPending) { Note("Choix fait. En attente des autres joueurs…"); return; }
            if (_pendingOffer != null)
            {
                Note("Quelle carte de ton deck remplacer par " + v.rewardOffers.First(o => o.cardId == _pendingOffer).name + " ?");
                foreach (DeckCardView d in v.deck.Where(d => d.replaceable))
                {
                    DeckCardView card = d;
                    UiKit.Button(_actions, d.name + "  <size=17>" + d.text + "</size>", () => Send(PlayerIntent.Of(p, IntentKind.TakeReward, s1: _pendingOffer, s2: card.cardId)), true, false, 54);
                }
                UiKit.Button(_actions, "Annuler", () => { ClearSelection(); Redraw(); }, true, false, 46);
                return;
            }
            Note("Prends une carte à la place d'une des tiennes…");
            foreach (OfferView o in v.rewardOffers)
            {
                OfferView offer = o;
                UiKit.Button(_actions, "<b>" + o.name + "</b> (" + o.cost + ")  <size=17>" + o.text + "</size>", () => { _pendingOffer = offer.cardId; Redraw(); }, true, false, 58);
            }
            Note("…ou améliore une de tes cartes :");
            foreach (DeckCardView d in v.deck.Where(d => d.upgradable))
            {
                DeckCardView card = d;
                UiKit.Button(_actions, "Améliorer " + d.name, () => Send(PlayerIntent.Of(p, IntentKind.UpgradeReward, s1: card.cardId)), true, false, 48);
            }
            UiKit.Button(_actions, "Ne rien prendre", () => Send(PlayerIntent.Of(p, IntentKind.SkipReward)), true, false, 46);
        }

        private void DrawCamp(PlayerView v, int p)
        {
            Header("Camp");
            if (!v.campPending) { Note("Choix secret envoyé. En attente des autres joueurs…"); return; }
            if (_pendingForge)
            {
                Note("Quelle carte forger ?");
                foreach (DeckCardView d in v.deck.Where(d => d.forgeable))
                {
                    DeckCardView card = d;
                    UiKit.Button(_actions, d.name, () => Send(PlayerIntent.Of(p, IntentKind.ChooseCamp, 1, s1: card.cardId)), true, false, 50);
                }
                UiKit.Button(_actions, "Annuler", () => { ClearSelection(); Redraw(); }, true, false, 46);
                return;
            }
            Note("Chacun choisit en secret.");
            foreach (OptionView o in v.campOptions)
            {
                OptionView opt = o;
                UiKit.Button(_actions, o.label + "  <size=17>— " + o.text + "</size>", () =>
                {
                    if (opt.index == 1) { _pendingForge = true; Redraw(); }
                    else Send(PlayerIntent.Of(p, IntentKind.ChooseCamp, opt.index));
                }, true, false, 54);
            }
        }
    }
}
