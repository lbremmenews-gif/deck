using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Deck.Authority;
using Deck.UI;
using TMPro;
using Unity.Netcode;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Deck.Net
{
    /// <summary>
    /// Écran d'accueil, salon et partie en ligne. Créer une partie donne un code ; les amis le tapent pour rejoindre.
    /// L'hôte (celui qui a créé) fait tourner le moteur ; la connexion passe par un relais, donc pas de réglage de box.
    /// Ligne de commande pour l'auto-test à deux instances :
    ///   -deck-autotest host|join  -deck-codefile chemin  [-deck-class pretre]  [-deck-players 2]
    /// </summary>
    public sealed partial class OnlineGame : MonoBehaviour
    {
        public Camera uiCamera;
        public GreyboxArt art;
        public GameObject tablePrefab;
        public string localTestScene = "Greybox";

        private enum Screen { Home, Busy, Lobby, Game }

        private GreyboxUI _ui;
        private RectTransform _panel;
        private Canvas _canvas;
        private TMP_InputField _codeField;
        private TextMeshProUGUI _status;
        private Screen _screen = Screen.Home;
        private ISession _session;
        private string _code = "";
        private string _message = "";
        private bool _messageIsError;
        private bool _dirty = true;
        private bool _leaving;
        private NetTable _table;
        private TitleMenu _title;

        // Auto-test
        private string _autoRole, _codeFile, _autoClass;
        private int _autoPlayers = 2, _autoSent, _lastViewSeen;
        private float _autoNext, _autoDeadline, _autoQuitAt = -1f, _lastSendAt = -10f;
        private int _viewVersion;
        private bool _autoLeakSeen;
        private string _clickGuestDir, _autoName;
        private bool _autoFull, _winLobbyDone;
        private string _winShot;
        private string _hostAutoDir, _hostShotsDir;
        private Deck.UI.NetClickGuest _guest;

        private void Start()
        {
            if (PlayShots.DirFromArgs() != null) { enabled = false; SceneManager.LoadScene(localTestScene); return; }
            ParseArgs();
            FreshUi();
            BuildCanvas();
            BuildTitle();
            if (_autoRole != null) _title.SetVisible(false);
            if (_autoRole == null) SaveHookup(); // « Une partie t'attend » : reprendre une partie sauvegardée (OnlineGame.Save.cs)
            SteamHookup(); // Steam : salons, invitations, parties publiques (OnlineGame.Steam.cs) ; sans Steam, rien

            NetworkManager nm = NetworkManager.Singleton;
            nm.OnServerStarted += SpawnTable;
            nm.OnClientStopped += OnStopped;

            if (_autoRole != null)
            {
                _autoDeadline = Time.time + (_autoFull ? 3600f : 600f);
                Debug.Log("[AUTOTEST] rôle " + _autoRole);
                if (_autoRole == "host" && _winShot != null) StartCoroutine(WinShots(_winShot));
                else if (_autoRole == "host" && _autoResume) ResumeOnline();
                else if (_autoRole == "host") _ = CreateGame();
                if (_autoRole == "host" && _hostAutoDir != null) StartCoroutine(HostAutoTest(_hostAutoDir));
                // seul l'invité rejoint par le code : avant, l'hôte des captures (-deck-win-shots) se rejoignait lui-même
                // (« SessionException: player is already a member of the session » au journal de l'hôte)
                if (_autoRole == "join") _ = WaitCodeThenJoin();
                if (_clickGuestDir != null && _autoRole == "join") StartClickGuest();
                if (_autoRole == "host" && _hostShotsDir != null) StartCoroutine(HostShots(_hostShotsDir));
            }
        }

        /// <summary>Essai en ligne : l'invité fait tout à la souris (NetClickGuest) ; le robot ne joue plus à sa place.</summary>
        private void StartClickGuest()
        {
            _autoDeadline = Time.time + (_autoFull ? 3600f : 1500f);
            _guest = gameObject.AddComponent<Deck.UI.NetClickGuest>();
            _guest.Ui = _ui;
            _guest.Title = _title;
            _guest.Cam = uiCamera;
            _guest.ShotDir = _clickGuestDir;
            if (!string.IsNullOrEmpty(_autoName)) _guest.Name = _autoName;
            _guest.View = () => _table != null ? _table.MyView : null;
            _guest.ViewVersion = () => _viewVersion;
            _guest.Connected = () => _table != null && NetworkManager.Singleton != null && NetworkManager.Singleton.IsConnectedClient;
            _guest.InLobby = () => _table != null && !_table.GameStarted && _title != null && _title.TableMode && _title.Visible
                                   && _table.Lobby.SeatOf(NetworkManager.Singleton.LocalClientId) != null;
            _guest.Fallback = fi =>
            {
                PlayerView v = _table?.MyView;
                if (v == null) return;
                _autoSent++;
                _lastIntentText = fi.Kind + " a=" + fi.a + " b=" + fi.b + " c=" + fi.c + " (robot)";
                _table.Submit(ToWire(v.playerId, fi));
            };
            _guest.Replays = _autoReplays;
            _guest.Replayed = AutoReset;
            _guest.Run();
        }

        /// <summary>Le premier ecran du jeu : demarrage, choix de la partie, choix du personnage (TitleMenu).</summary>
        private void BuildTitle()
        {
            _title = gameObject.AddComponent<TitleMenu>();
            _title.Build(uiCamera, art);
            _title.SoloChosen += (full, cls) => { Deck.Authority.ArcanaAuthority.GrandMapMode = TitleMenu.GrandMapGame; GameLaunch.Solo(full, cls); SceneManager.LoadScene(localTestScene); };
            _title.TablePick += cls => _table?.RequestClass(cls);
            _title.TableReady += r => _table?.RequestReady(r);
            _title.TableName += n => _table?.RequestName(n);
            _title.TableLeave += () => { _title.EndTable(); _ = Leave("", false); };
            if (_autoRole == null && Deck.UI.SoloTest.DirFromArgs() != null && Deck.UI.SoloTest.GrandFromArgs()) { Deck.Authority.ArcanaAuthority.GrandMapMode = true; GameLaunch.Solo(true, Deck.UI.SoloTest.ClassFromArgs()); SceneManager.LoadScene(localTestScene); } // comme JOUER SEUL avec la grande carte (-deck-solo-grand)
            else if (_autoRole == null && (Deck.UI.SoloTest.DirFromArgs() != null || Deck.UI.ClickTest.DirFromArgs() != null)) { GameLaunch.Solo(false, Deck.UI.SoloTest.DirFromArgs() != null ? Deck.UI.SoloTest.ClassFromArgs() : Deck.UI.SoloTest.SoloClass); SceneManager.LoadScene(localTestScene); }
            if (_autoRole == null && (Deck.UI.FairLaunch.Requested || Deck.UI.FairLaunch.LiveGame != null)) { Deck.Authority.ArcanaAuthority.GrandMapMode = true; GameLaunch.Solo(true, Deck.UI.FairLaunch.Hero); SceneManager.LoadScene(localTestScene); } // « -foire » : droit à la fête foraine (UI/FairLaunch.cs)
            if (_autoRole == null && Deck.UI.WatchTest.DirFromArgs() != null) { GameLaunch.Solo(Deck.UI.PlayShots.FullFromArgs(), "rat"); SceneManager.LoadScene(localTestScene); } // comme le bouton « Seul » de l'accueil (-deck-short : partie courte)
            _title.CreateTable += () => { _title.SetVisible(false); _ = CreateGame(); };
            _title.JoinTable += () => { _title.SetVisible(false); SetScreen(Screen.Home, "", false); };
            string shots = TitleMenu.ShotsDirFromArgs();
            if (shots != null) StartCoroutine(_title.Shots(shots));
            // l'essai de la sauvegarde (UI/ResumeTest.cs) : une partie à quitter au premier lancement, le billet à cliquer au second
            string resumeTest = Deck.UI.ResumeTest.DirFromArgs();
            if (_autoRole == null && resumeTest != null)
            {
                if (GameSave.Exists(GameSave.Solo)) StartCoroutine(_title.ResumeSlipTest(resumeTest));
                else { Deck.Authority.ArcanaAuthority.GrandMapMode = true; GameLaunch.Solo(true, "rat"); SceneManager.LoadScene(localTestScene); }
            }
            string nameTest = TitleMenu.NameTestDirFromArgs();
            if (nameTest != null) StartCoroutine(_title.NameFieldTest(nameTest)); // la case du nom à la table (-deck-nom-test dossier)
        }

        private void OnDestroy()
        {
            SteamUnhook();
            if (NetworkManager.Singleton == null) return;
            NetworkManager.Singleton.OnServerStarted -= SpawnTable;
            NetworkManager.Singleton.OnClientStopped -= OnStopped;
        }

        /// <summary>
        /// L'écran de la partie, neuf : au lancement, puis après chaque partie finie ou quittée (GreyboxUI.Discard dit pourquoi on ne
        /// réutilise pas l'ancien).
        /// </summary>
        private void FreshUi()
        {
            bool again = _ui != null;
            if (again) _ui.Discard();
            _ui = gameObject.AddComponent<GreyboxUI>();
            _ui.Build(uiCamera, art);
            _ui.IntentChosen += i => _table?.Submit(i);
            _ui.CinematicFinished += () => _dirty = true;
            // QUITTER, sur la feuille de fin. Jusqu'à la bêta 10 personne n'écoutait ce bouton : l'accueil se rechargeait sans quitter la
            // table, et l'hôte ne pouvait plus en créer une autre avant d'avoir fermé le jeu (Loïc, 22 décembre).
            if (_ui.Combat != null) _ui.Combat.QuitToTitleRequested += () => _ = Leave("", false);
            _ui.SetVisible(false);
            if (_guest != null) _guest.Ui = _ui;
            if (again) { MusicPlayer.Set("menu"); StartCoroutine(FreeOldUi()); }
        }

        /// <summary>Les grandes images de la partie finie quittent la mémoire, une fois l'ancien écran vraiment détruit.</summary>
        private static System.Collections.IEnumerator FreeOldUi()
        {
            yield return null; yield return null;
            yield return Resources.UnloadUnusedAssets();
        }

        // ================================================================ rejouer

        private bool _returning;

        /// <summary>REJOUER, sur la feuille de fin : retour à la même table, avec le même code ; chacun y rechoisit son héros.</summary>
        private void Replay()
        {
            if (_table == null || _leaving || _screen != Screen.Game) return;
            FreshUi();
            _logChecked = 0;
            _returning = true;
            SetScreen(Screen.Busy, "Retour à la table…", false);
            _table.RequestReplay();
        }

        // ================================================================ services et session

        private static async Task EnsureSignedIn()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                // Un profil par lancement : deux fenêtres sur le même PC sont deux joueurs différents.
                string profile = "p" + Guid.NewGuid().ToString("N").Substring(0, 12);
                await UnityServices.InitializeAsync(new InitializationOptions().SetProfile(profile));
            }
            if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        /// <summary>
        /// Avant d'ouvrir ou de rejoindre une table : l'ancienne est bien quittée et le réseau est arrêté (Netcode ne s'arrête qu'à la fin
        /// de l'image, et refuse de démarrer deux fois).
        /// </summary>
        private async Task CloseOldTable()
        {
            _leaving = true;
            try
            {
                if (_session != null)
                {
                    try { await _session.LeaveAsync(); }
                    catch (Exception e) { Debug.LogWarning("Départ de l'ancienne session : " + e.Message); }
                    _session = null;
                }
                NetworkManager nm = NetworkManager.Singleton;
                if (nm != null && nm.IsListening && !nm.ShutdownInProgress) nm.Shutdown();
                for (int i = 0; i < 60 && nm != null && (nm.IsListening || nm.ShutdownInProgress); i++) await Task.Delay(50);
                _table = null;
            }
            finally { _leaving = false; }
        }

        private async Task CreateGame()
        {
            SetScreen(Screen.Busy, "Création de la partie…", false);
            try
            {
                await CloseOldTable();
                await EnsureSignedIn();
                // deux places de plus que la table : un joueur qui relance son jeu revient sous un nouveau profil, avant que l'ancien ne soit parti.
                // La table elle-même refuse un cinquième joueur (NetTable.AddClient).
                var options = new SessionOptions { MaxPlayers = LobbyState.MaxSeats + 2, IsPrivate = true }.WithRelayNetwork();
                _session = await MultiplayerService.Instance.CreateSessionAsync(options);
                _code = _session.Code;
                Debug.Log("[AUTOTEST] code " + _code);
                if (_codeFile != null) File.WriteAllText(_codeFile, _code);
                SteamAfterCreate(); // le salon Steam qui porte ce code (amis, ou public)
                SetScreen(Screen.Lobby, "", false);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                NetTable.PendingResume = null;
                SetScreen(Screen.Home, "Impossible de créer la partie : " + e.Message, true);
            }
        }

        private async Task JoinGame(string code)
        {
            code = (code ?? "").Trim().ToUpperInvariant();
            if (code.Length == 0) { SetScreen(Screen.Home, "Tape le code donné par l'hôte.", true); return; }
            SetScreen(Screen.Busy, "Connexion à la partie " + code + "…", false);
            try
            {
                await CloseOldTable();
                await EnsureSignedIn();
                _session = await MultiplayerService.Instance.JoinSessionByCodeAsync(code);
                _code = code;
                SetScreen(Screen.Lobby, "", false);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                SteamLobby.Leave(); // venu par un salon Steam : on n'y reste pas
                SetScreen(Screen.Home, "Impossible de rejoindre : " + e.Message, true);
            }
        }

        private async Task WaitCodeThenJoin()
        {
            while (_codeFile == null || !File.Exists(_codeFile) || new FileInfo(_codeFile).Length == 0)
            {
                if (Time.time > _autoDeadline) { Debug.Log("[AUTOTEST] ÉCHEC : pas de code"); Application.Quit(2); return; }
                await Task.Delay(500);
            }
            string code = File.ReadAllText(_codeFile).Trim();
            // -deck-coller : l'invité passe par le presse-papiers, comme un ami qui colle le code reçu dans un message
            if (Environment.GetCommandLineArgs().Contains("-deck-coller"))
            {
                GUIUtility.systemCopyBuffer = "Salut ! le code c'est : " + code.ToLowerInvariant() + " \n";
                string pasted = CleanCode(GUIUtility.systemCopyBuffer);
                Debug.Log("[AUTOTEST] code collé : « " + pasted + " » (" + (pasted == code.ToUpperInvariant() ? "le bon" : "ÉCHEC, attendu " + code) + ")");
                code = pasted;
            }
            await JoinGame(code);
        }

        private async Task Leave(string why, bool error)
        {
            if (_leaving) return;   // un second clic pendant le départ
            _leaving = true;
            try
            {
                if (_session != null) await _session.LeaveAsync();
            }
            catch (Exception e) { Debug.LogWarning("Départ de la session : " + e.Message); }
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening) NetworkManager.Singleton.Shutdown();
            SteamLobby.Leave();
            _session = null;
            _table = null;
            _code = "";
            _leaving = false;
            _returning = false;
            _title?.EndTable();
            FreshUi();
            SetScreen(Screen.Home, why, error);
            if (!error) _title?.SetVisible(true);
        }

        private void SpawnTable()
        {
            NetworkManager nm = NetworkManager.Singleton;
            if (!nm.IsServer || tablePrefab == null) return;
            GameObject go = Instantiate(tablePrefab);
            go.GetComponent<NetworkObject>().Spawn();
        }

        private void OnStopped(bool wasHost)
        {
            if (_leaving || _screen == Screen.Home) return;
            string reason = NetworkManager.Singleton != null ? NetworkManager.Singleton.DisconnectReason : "";
            // une raison donnée par l'hôte (table complète, autre version) se lit telle quelle ; les messages techniques du transport, non
            // en pleine partie, une ancienne raison (un premier essai refusé avant de reprendre sa place) ne vaut plus : c'est l'hôte qui est parti
            bool plain = _screen != Screen.Game && !string.IsNullOrEmpty(reason) && !reason.StartsWith("[") && !reason.Contains("Transport") && !reason.Contains("shutdown");
            // à la table avant le début, ou sur la feuille de fin : il n'y a pas de partie à retrouver
            bool noGame = _screen == Screen.Lobby || _returning || (_screen == Screen.Game && _overSeen);
            string text = wasHost ? "La partie est terminée." : noGame && !plain ? "L'hôte a fermé la table (ou Internet a coupé)." : "Connexion perdue : " + (plain ? reason : "l'hôte a fermé la partie (ou Internet a coupé). Si la partie continue, relance et retape le code.");
            Debug.Log("[AUTOTEST] arrêt réseau : " + text);
            _ = Leave(text, !wasHost);
        }

        // ================================================================ boucle

        private void Update()
        {
            // à l'accueil, on ne s'accroche pas à une table qu'on vient de quitter et que le réseau n'a pas encore détruite
            if (_table == null && NetTable.Instance != null && !_leaving && _screen != Screen.Home)
            {
                _table = NetTable.Instance;
                if (_autoRole != null) _table.FullGame = _autoFull; // auto-test : partie courte, sauf -deck-full
                // la grande carte pour les vraies tables ; les tests automatiques gardent les chapitres, sauf « -deck-carte »
                _table.GrandMap = _autoRole != null ? System.Environment.GetCommandLineArgs().Contains("-deck-carte") : TitleMenu.GrandMapGame;
                // Les robots de l'hôte jouent un geste à la fois et laissent son écran finir de montrer les coups ; en auto-test, vite et sans attendre l'écran.
                if (_autoRole != null) { NetTable.BotPace = 0.12f; NetTable.LiveRealTime = false; }
                else _table.ScreenBusy = () => _screen == Screen.Game && _ui != null ? _ui.CombatBusy : 0f;
                _table.Changed += () => { _viewVersion++; _dirty = true; };
                _table.Notice += t => { _message = t; _messageIsError = true; _dirty = true; if (_screen == Screen.Game) _ui.SetStatus(t, true); if (t.StartsWith("Action refusée")) { if (_lastIntentText == _refText) _refCount++; else { _refText = _lastIntentText; _refCount = 1; } } Debug.Log("[AUTOTEST] message : " + t + (t.StartsWith("Action refusée") ? " (dernière intention : " + _lastIntentText + " ; état : " + _hbState + ")" : "")); };
                _dirty = true;
            }
            if (_returning && _table != null && !_table.GameStarted) { _returning = false; SetScreen(Screen.Lobby, "", false); }
            if (_table != null && _table.GameStarted && _table.MyView != null && _screen != Screen.Game) SetScreen(Screen.Game, "", false);

            ResumeGreeting();

            if (_canvas != null) _canvas.enabled = _title == null || !_title.Visible;
            SteamTick();
            if (_autoRole != null) AutoStep();
            if (!_dirty) return;
            _dirty = false;
            Redraw();
        }

        private void SetScreen(Screen s, string message, bool error)
        {
            _screen = s;
            _message = message ?? "";
            _messageIsError = error;
            _dirty = true;
        }

        // ================================================================ affichage

        private void BuildCanvas()
        {
            var go = new GameObject("Accueil et salon", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10;
            var scaler = go.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            scaler.gameObject.AddComponent<Deck.UI.ScalerFit>();
            go.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            _panel = UiKit.Rect("Écran", go.transform);
            UiKit.Stretch(_panel);
        }

        private void Redraw()
        {
            UiKit.Clear(_panel);
            _codeField = null;
            if (_screen == Screen.Game) { DrawGame(); return; }
            _ui.SetVisible(false);
            if (_screen == Screen.Lobby && _title != null && _table != null) { _title.ShowTable(_code, TableSeats(), _messageIsError ? _message : ""); return; }

            // 20 décembre (polir, « une version publiable ») : l'écran du code et de la connexion se pose sur la table du menu, sur une feuille
            // du Livre (Resources/Ui/feuille_haute, Docs/maquette-vfx/fiche.js), avec le logo imprimé et les boutons du Livre. Sans ces
            // pièces, l'ancien cadre crème.
            Sprite sheet = art != null ? art.Ui("feuille_haute") : null;
            Texture2D table = Deck.UI.LocArt.Load("Decors/menu_table");
            if (table != null)
            {
                RectTransform back = UiKit.Rect("Table", _panel); UiKit.Stretch(back);
                var ri = back.gameObject.AddComponent<UnityEngine.UI.RawImage>(); ri.texture = table; ri.raycastTarget = false;
            }
            RectTransform box = UiKit.Panel("Cadre", _panel, UiKit.PanelColor);
            if (sheet != null)
            {
                UiKit.Anchor(box, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-460, -430), new Vector2(460, 430));
                var bi = box.GetComponent<UnityEngine.UI.Image>(); bi.sprite = sheet; bi.color = Color.white;
                foreach (UnityEngine.UI.Outline o in box.GetComponents<UnityEngine.UI.Outline>()) o.enabled = false;
                UiKit.Column(box, 12, 84);
            }
            else
            {
                UiKit.Anchor(box, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-440, -400), new Vector2(440, 400));
                UiKit.Column(box, 14, 36);
            }
            Sprite logo = art != null ? art.Ui("logo_titre") : null;
            if (logo != null)
            {
                RectTransform lr = UiKit.Rect("Logo", box);
                var li = lr.gameObject.AddComponent<UnityEngine.UI.Image>(); li.sprite = logo; li.preserveAspect = true; li.raycastTarget = false;
                var le = lr.gameObject.AddComponent<UnityEngine.UI.LayoutElement>(); le.minHeight = le.preferredHeight = 120;
            }
            else
            {
                TextMeshProUGUI title = UiKit.Text(box, "MELCHISEDEC", 64, UiKit.Ink, FontStyles.Bold);
                title.alignment = TextAlignmentOptions.Center;
                title.characterSpacing = 14;
            }

            switch (_screen)
            {
                case Screen.Home: DrawHome(box); break;
                case Screen.Busy: Centered(box, "<color=#2b4f8f>" + _message + "</color>", 26); BookButtons(box); return;
                case Screen.Lobby: DrawLobby(box); break;
            }
            _status = UiKit.Text(box, _message, 21, _messageIsError ? UiKit.Red : UiKit.Blue);
            _status.alignment = TextAlignmentOptions.Center;
            BookButtons(box);
        }

        /// <summary>Les boutons du cadre prennent les boutons dessinés du Livre (bouton_jaune pour le bouton mis en avant, bouton_creme sinon).</summary>
        private void BookButtons(RectTransform box)
        {
            if (art == null) return;
            Sprite yellow = art.Ui("bouton_jaune"), cream = art.Ui("bouton_creme");
            if (yellow == null || cream == null) return;
            foreach (UnityEngine.UI.Button b in box.GetComponentsInChildren<UnityEngine.UI.Button>(true))
            {
                var img = b.GetComponent<UnityEngine.UI.Image>();
                if (img == null || b.GetComponent<TMP_InputField>() != null) continue;
                bool lit = img.color == UiKit.ButtonSelected;
                // revue22 : étiré sur toute la colonne, le dessin épaississait ses traits d'encre en barres noires ;
                // une copie en neuf tranches garde les bords et n'étire que le milieu
                img.sprite = SlicedCopy(lit ? yellow : cream); img.type = UnityEngine.UI.Image.Type.Sliced; img.color = Color.white;
                foreach (UnityEngine.UI.Outline o in b.GetComponents<UnityEngine.UI.Outline>()) o.enabled = false;
                TextMeshProUGUI t = b.GetComponentInChildren<TextMeshProUGUI>();
                if (t != null) t.margin = new Vector4(12, 2, 18, 10);   // les boutons du Livre portent leur ombre en bas à droite
                // revue22 : les boutons gardaient la police système ; ils prennent celle des textes du Livre (comme le menu)
                TMP_FontAsset bookFont = art.fontBold != null ? art.fontBold : art.font;
                if (t != null && bookFont != null) t.font = bookFont;
            }
        }

        private static readonly Dictionary<Sprite, Sprite> _slicedCopies = new Dictionary<Sprite, Sprite>();

        /// <summary>Le même dessin de bouton (320 × 110), avec des bords de neuf tranches (40 de côté, 30 en haut et en bas).</summary>
        private static Sprite SlicedCopy(Sprite s)
        {
            if (s == null) return null;
            if (s.border != Vector4.zero) return s;
            if (_slicedCopies.TryGetValue(s, out Sprite c) && c != null) return c;
            c = Sprite.Create(s.texture, s.rect, new Vector2(0.5f, 0.5f), s.pixelsPerUnit, 0, SpriteMeshType.FullRect, new Vector4(40f, 30f, 40f, 30f));
            c.name = s.name + " (tranches)";
            _slicedCopies[s] = c;
            return c;
        }

        private void Centered(Transform parent, string text, float size)
        {
            TextMeshProUGUI t = UiKit.Text(parent, text, size, UiKit.Ink);
            t.alignment = TextAlignmentOptions.Center;
            // revue24 : les phrases de l'accueil en ligne restaient dans la police sans empattement ; celle des textes du Livre
            if (art != null && art.font != null) t.font = art.font;
        }

        private void DrawHome(RectTransform box)
        {
            Centered(box, "<i>Jusqu'à 4 joueurs. L'un d'eux est possédé.</i>", 24);
            UiKit.Button(box, "CRÉER UNE PARTIE EN LIGNE", () => _ = CreateGame(), true, true, 70, 26);
            Centered(box, "<color=#6f6559>ou rejoindre avec le code d'un ami :</color>", 20);
            GameObject field = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources());
            // revue22 : sur toute la largeur de la colonne, la case touchait la marge rouge de la feuille : elle tient
            // maintenant au milieu d'une rangée, 560 de large
            RectTransform codeRow = UiKit.Rect("Rangée du code", box);
            codeRow.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().minHeight = 70;
            field.transform.SetParent(codeRow, false);
            var frt = (RectTransform)field.transform;
            frt.anchorMin = new Vector2(0.5f, 0f); frt.anchorMax = new Vector2(0.5f, 1f);
            frt.sizeDelta = new Vector2(560f, 0f); frt.anchoredPosition = Vector2.zero;
            _codeField = field.GetComponent<TMP_InputField>();
            _codeField.characterLimit = 12;
            _codeField.characterValidation = TMP_InputField.CharacterValidation.Alphanumeric;
            _codeField.textComponent.fontSize = 34;
            _codeField.textComponent.alignment = TextAlignmentOptions.Center;
            _codeField.textComponent.color = UiKit.Ink;
            if (_codeField.placeholder is TextMeshProUGUI ph) { ph.text = "CODE"; ph.fontSize = 34; ph.alignment = TextAlignmentOptions.Center; ph.characterSpacing = 14; }
            // une ligne d'écriture du Livre, comme « Ton nom » à la table : fond crème à peine posé (il reçoit les clics),
            // pas de cadre, un trait d'encre dessous ; le code en capitales espacées, dans la police du Livre
            var fieldBg = field.GetComponent<UnityEngine.UI.Image>();
            fieldBg.sprite = null; fieldBg.color = new Color(1f, 0.98f, 0.92f, 0.35f);
            var rule = new GameObject("Ligne d'écriture", typeof(RectTransform), typeof(UnityEngine.UI.Image)).GetComponent<UnityEngine.UI.Image>();
            rule.transform.SetParent(field.transform, false); rule.raycastTarget = false; rule.color = UiKit.Ink;
            RectTransform rr = rule.rectTransform; rr.anchorMin = new Vector2(0f, 0f); rr.anchorMax = new Vector2(1f, 0f); rr.pivot = new Vector2(0.5f, 0f);
            rr.offsetMin = Vector2.zero; rr.offsetMax = new Vector2(0f, 2.5f);
            _codeField.textComponent.characterSpacing = 14;
            _codeField.onValueChanged.AddListener(v => { if (_codeField != null && v != v.ToUpperInvariant()) _codeField.SetTextWithoutNotify(v.ToUpperInvariant()); });
            TMP_FontAsset codeFont = art != null ? (art.fontBold != null ? art.fontBold : art.font) : null;
            if (codeFont != null) { _codeField.textComponent.font = codeFont; if (_codeField.placeholder is TextMeshProUGUI ph2) ph2.font = codeFont; }
            // Coller le code reçu par message, sans le retaper (retour des bêta-testeurs du 9 déc.) ; Ctrl+V marche aussi dans le champ.
            UiKit.Button(box, "COLLER LE CODE", PasteCode, true, false, 60, 22);
            UiKit.Button(box, "REJOINDRE", () => _ = JoinGame(_codeField != null ? _codeField.text : ""), true, false, 60, 22);
            // Steam : les tables ouvertes à tous (les amis, eux, rejoignent depuis leur liste d'amis Steam ou une invitation)
            if (SteamLobby.Available) UiKit.Button(box, "PARTIES PUBLIQUES (STEAM)", ShowPublicGames, true, false, 60, 22);
            if (CombatScreen.DebugBar) UiKit.Button(box, "Test local (un seul PC, 4 sièges)", () => SceneManager.LoadScene(localTestScene), true, false, 54, 20);
            if (_title != null) UiKit.Button(box, "RETOUR", () => _title.SetVisible(true), true, false, 60, 22);
        }

        /// <summary>
        /// Le code dans un texte collé : les mots de lettres et chiffres, en majuscules. Un message dit souvent « Code : 6DLD9J » ou « le code
        /// c'est 6dld9j ! » : on prend le dernier mot de 6 signes (la longueur des codes), sinon le dernier mot qui contient un chiffre,
        /// sinon le plus long. Avant, tout était collé bout à bout (« CODE6DLD9J »).
        /// </summary>
        public static string CleanCode(string raw)
        {
            var words = new List<string>();
            var sb = new System.Text.StringBuilder();
            foreach (char ch in (raw ?? "") + " ")
            {
                if (char.IsLetterOrDigit(ch) && ch < 128) { sb.Append(char.ToUpperInvariant(ch)); continue; }
                if (sb.Length > 0) { words.Add(sb.ToString()); sb.Clear(); }
            }
            if (words.Count == 0) return "";
            string six = words.LastOrDefault(w => w.Length == 6 && w.Any(char.IsDigit)) ?? words.LastOrDefault(w => w.Length == 6);
            if (six != null) return six;
            string digit = words.LastOrDefault(w => w.Any(char.IsDigit));
            if (digit != null) return digit.Length > 12 ? digit.Substring(0, 12) : digit;
            string longest = words.OrderByDescending(w => w.Length).First();
            return longest.Length > 12 ? longest.Substring(0, 12) : longest;
        }

        /// <summary>Met dans le champ le code copié ailleurs (voir CleanCode).</summary>
        private void PasteCode()
        {
            if (_codeField == null) return;
            string clean = CleanCode(GUIUtility.systemCopyBuffer);
            if (clean.Length == 0) { _message = "Rien à coller : copie d'abord le code reçu."; _messageIsError = true; if (_status != null) { _status.text = _message; _status.color = UiKit.Red; } return; }
            _codeField.text = clean;
            Sfx.Play("clic");
        }

        private void DrawLobby(RectTransform box)
        {
            Centered(box, "Code de la partie", 22);
            TextMeshProUGUI code = UiKit.Text(box, _code, 64, UiKit.Red, FontStyles.Bold);
            code.alignment = TextAlignmentOptions.Center;
            code.characterSpacing = 18;
            string toCopy = _code;
            UiKit.Button(box, "Copier le code", () => { GUIUtility.systemCopyBuffer = toCopy; Sfx.Play("clic"); }, true, false, 46, 18);
            Centered(box, "<color=#6f6559>Donne ce code à tes amis (2 à 4 joueurs).</color>", 20);

            if (_table == null) { Centered(box, "Ouverture de la table…", 22); return; }
            LobbyState lobby = _table.Lobby;
            ulong me = NetworkManager.Singleton.LocalClientId;
            var sb = new System.Text.StringBuilder();
            foreach (LobbySeat s in lobby.seats)
                sb.Append(s.clientId == (long)me ? "<b>► " : "• ").Append(s.label).Append(" — ").Append(LobbyState.ClassLabel(s.classId)).Append(s.clientId == (long)me ? "</b>" : "").Append('\n');
            Centered(box, sb.ToString(), 24);

            Centered(box, "Choisis ta classe (chacun la sienne) :", 21);
            RectTransform row = UiKit.Rect("Classes", box);
            UiKit.Row(row, 10).childForceExpandWidth = true;
            row.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().minHeight = 64;
            LobbySeat mine = lobby.SeatOf(me);
            foreach (string id in GameAuthority.ClassIds)
            {
                string cls = id;
                bool taken = lobby.ClassTaken(cls, me);
                UiKit.Button(row, LobbyState.ClassLabel(cls), () => _table.RequestClass(cls), !taken, mine != null && mine.classId == cls, 64, 19)
                    .GetComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1;
            }

            if (NetworkManager.Singleton.IsServer)
                UiKit.Button(box, lobby.CanStart ? "Lancer la partie" : "Lancer la partie (il faut 2 joueurs, chacun avec sa classe)", StartGame, lobby.CanStart, lobby.CanStart, 66, 24);
            else Centered(box, "<color=#6f6559>L'hôte lancera la partie quand tout le monde sera prêt.</color>", 20);
            UiKit.Button(box, "Quitter", () => _ = Leave("", false), true, false, 48, 20);
        }

        private List<TitleMenu.TableSeatInfo> TableSeats()
        {
            var list = new List<TitleMenu.TableSeatInfo>();
            ulong me = NetworkManager.Singleton.LocalClientId;
            foreach (LobbySeat s in _table.Lobby.seats.OrderBy(x => x.seat))
                list.Add(new TitleMenu.TableSeatInfo { label = (string.IsNullOrEmpty(s.name) ? "Joueur " + (s.seat + 1) : s.name) + (s.clientId == (long)NetworkManager.ServerClientId ? " · hôte" : ""), cls = s.classId, ready = s.ready, me = s.clientId == (long)me, away = s.away });
            return list;
        }

        private void StartGame()
        {
            if (_table == null) return;
            if (!_table.StartGame(out string error)) { _message = error; _messageIsError = true; _dirty = true; }
            else Debug.Log("[AUTOTEST] partie lancée avec " + _table.Lobby.seats.Count + " joueurs");
        }

        private bool _overSeen;   // la dernière vue dessinée était celle d'une partie finie

        private void DrawGame()
        {
            if (_table == null) return;   // la table vient de se fermer (départ en cours)
            if (_title != null && _title.TableMode) { _title.EndTable(); _title.SetVisible(false); }
            _ui.SetVisible(true);
            LobbySeat mine = _table.Lobby.SeatOf(NetworkManager.Singleton.LocalClientId);
            var seats = new GreyboxUI.SeatBarInfo
            {
                LocalSeats = false,
                TableCode = _code,
                Subtitle = "En ligne · code " + _code + " · " + (mine != null ? mine.label : "") + " · " + _table.Lobby.seats.Count + " joueurs",
            };
            // L'hôte peut confier au robot le siège d'un ami qui ne répond plus (menu Échap).
            var others = _table.HostOthers();
            foreach ((int player, string name, bool auto) o in others) { seats.HostNames.Add(o.name); seats.HostAuto.Add(o.auto); }
            if (others.Count > 0) seats.HostAutoToggled = k => { if (k >= 0 && k < others.Count) _table.HostSetAuto(others[k].player, !others[k].auto); };
            // Quitter la partie : dans le menu Échap (le petit bouton du coin passait sur la barre du haut et l'onglet sombre, retour de Loïc du 9 décembre).
            seats.Leave = () => _ = Leave("Tu as quitté la partie.", false);
            // La partie est finie : REJOUER ramène chacun à la même table, et dit qui y est déjà.
            _overSeen = _table.MyView != null && _table.MyView.over;
            if (_overSeen)
            {
                seats.Replay = Replay;
                seats.ReplayNote = _table.Lobby.BackNote(NetworkManager.Singleton.LocalClientId);
            }
            if (_table.ResumedSeat >= 0) { _ui.StartAlreadySeen(_table.ResumedSeat); _table.ResumedSeat = -1; }
            _ui.Render(_table.MyView, _table.MyLog, seats);
        }

        // ================================================================ auto-test (deux instances)

        private void ParseArgs()
        {
            string[] a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++)
            {
                if (a[i] == "-deck-autotest") _autoRole = a[i + 1];
                else if (a[i] == "-deck-codefile") _codeFile = a[i + 1];
                else if (a[i] == "-deck-class") _autoClass = a[i + 1];
                else if (a[i] == "-deck-players") int.TryParse(a[i + 1], out _autoPlayers);
                else if (a[i] == "-deck-tableshot") _tableShot = a[i + 1];
                else if (a[i] == "-deck-netshot") _netShot = a[i + 1];
                else if (a[i] == "-deck-clickguest") _clickGuestDir = a[i + 1];
                else if (a[i] == "-deck-name") _autoName = a[i + 1];
                else if (a[i] == "-deck-full") _autoFull = a[i + 1] == "1";
                else if (a[i] == "-deck-winshot") _winShot = a[i + 1];
                else if (a[i] == "-deck-hostauto") _hostAutoDir = a[i + 1];
                else if (a[i] == "-deck-hostshots") _hostShotsDir = a[i + 1];
                else if (a[i] == "-deck-rejouer") int.TryParse(a[i + 1], out _autoReplays);
                else if (a[i] == "-deck-recreer") _autoRecreate = a[i + 1] == "1";
                else if (a[i] == "-deck-reprendre") _autoResume = a[i + 1] == "1";
            }
        }

        private void AutoStep()
        {
            if (_autoQuitAt > 0f)
            {
                if (Time.time > _autoQuitAt && !FilmPlayer.Playing) Application.Quit(0); // -deck-films : le film de fin va au bout
                return;
            }
            if (Time.time > _autoDeadline) { Debug.Log("[AUTOTEST] ÉCHEC : délai dépassé à l'écran " + _screen); Application.Quit(3); _autoQuitAt = Time.time + 1; return; }
            if (_table == null || Time.time < _autoNext) return;
            _autoNext = Time.time + 0.15f;
            ulong me = NetworkManager.Singleton.LocalClientId;

            if (!_table.GameStarted)
            {
                if (_guest != null) return; // l'invité au clic s'inscrit lui-même
                if (_winShot != null && !_winLobbyDone) return; // capture du salon d'abord
                LobbySeat mine = _table.Lobby.SeatOf(me);
                if (mine == null) return;
                if (string.IsNullOrEmpty(mine.classId))
                {
                    string want = _autoClass != null && !_table.Lobby.ClassTaken(_autoClass, me) ? _autoClass : ArcanaAuthority.ClassIds.FirstOrDefault(c => !_table.Lobby.ClassTaken(c, me));
                    if (want != null) _table.RequestClass(want);
                    _autoNext = Time.time + 1f;
                    return;
                }
                if (_table.Lobby.seats.Count < _autoPlayers || mine.ready) return;
                if (NetworkManager.Singleton.IsServer)
                {
                    if (!_table.Lobby.CanStart) return;
                    if (_tableShot != null && !_tableShotDone) { _tableShotDone = true; StartCoroutine(TableShot(_tableShot)); _autoNext = Time.time + 2.5f; return; }
                }
                _table.RequestReady(true);
                _autoNext = Time.time + 1f;
                return;
            }

            PlayerView v = _table.MyView;
            if (v == null) return;
            _ui.Combat?.DebugDismissNotice(); // comme un joueur qui lit le compte rendu et clique « suite »
            CheckSecrets(v);
            NetShotStep(v);
            GridWatch(v);
            Heartbeat(v);
            if (v.over)
            {
                Debug.Log("[AUTOTEST] FIN : " + v.winner + " · siège " + v.playerId + " (" + v.className + ")" + (_autoWasPossessed ? " · j'ai été possédé" : " · loyal toute la partie") + " · lignes privées reçues " + _autoPrivate + " · " + (v.hasFlow && v.flow != null ? v.flow.over.title : "") +
                          " · intentions envoyées " + _autoSent + " · lignes de journal reçues " + _table.MyLog.Count +
                          " · fuite de secret détectée : " + (_autoLeakSeen ? "OUI" : "non"));
                if (_guest != null) Debug.Log("[AUTOTEST] invité au clic · " + _guest.Summary());
                if (_autoReplays > 0)
                {
                    _autoNext = float.MaxValue;   // AutoReset rend la main
                    if (_guest == null) StartCoroutine(AutoReplay());   // l'invité au clic clique lui-même REJOUER (NetClickGuest.ReplayClick)
                    return;
                }
                if (_autoRecreate && NetworkManager.Singleton.IsServer) { _autoNext = float.MaxValue; StartCoroutine(RecreateTest()); return; }
                _autoQuitAt = Time.time + (NetworkManager.Singleton.IsServer ? 6f : _guest != null ? 9f : FilmPlayer.Enabled ? 8f : 2f); // -deck-films : le film de fin part après le dernier coup (jusqu'à 5 s)
                return;
            }
            if (_guest != null) return; // l'invité joue à la souris
            if (_viewVersion == _lastViewSeen && Time.time - _lastSendAt < 2f) return; // attendre la réponse de l'hôte
            if (v.isTraitor) _ui.MarkRevealSeen(v.playerId);
            Deck.Rules.Flow.FlowIntent fi = v.hasFlow ? Deck.Rules.Flow.FlowBot.Act(v.flow, new Deck.Rules.Rng((ulong)(_autoSent * 7919 + v.playerId + 1))) : null;
            // la même carte refusée trois fois de suite (FlowBot ne sait pas qu'un ange refuse certains coups) : le robot finit son tour
            // au lieu de boucler (essai en ligne à 2 du 9 décembre : 3 221 refus de la même carte au gardien de l'étage 1)
            string wantTxt = fi == null ? "" : fi.Kind + " a=" + fi.a + " b=" + fi.b + " c=" + fi.c + " (phase " + v.flow.phase + ", " + v.phase + ")";
            if (fi != null && fi.Kind == Deck.Rules.Flow.IntentKind.PlayCard && wantTxt == _refText && _refCount >= 3)
            {
                var card = v.flow.combat != null ? v.flow.combat.hand.FirstOrDefault(x => x.index == fi.a) : null;
                var foe = v.flow.combat != null ? v.flow.combat.foes.FirstOrDefault(x => x.id == fi.b) : null;
                Debug.Log("[AUTOTEST] carte refusée " + _refCount + " fois : « " + (card != null ? card.name : "?") + " » sur " + (foe != null ? "« " + foe.name + " » (" + foe.ruleName + " : " + foe.ruleState + ", lié à " + foe.bound + ")" : "la cible " + fi.b) + " ; le robot finit son tour");
                fi = Deck.Rules.Flow.FlowIntent.Of(v.playerId, Deck.Rules.Flow.IntentKind.EndTurn);
                _refCount = 0;
            }
            PlayerIntent intent = fi == null ? null : ToWire(v.playerId, fi);
            if (intent == null) return;
            _lastViewSeen = _viewVersion;
            _lastSendAt = Time.time;
            _lastIntentText = fi.Kind + " a=" + fi.a + " b=" + fi.b + " c=" + fi.c + " (phase " + v.flow.phase + ", " + v.phase + ")";
            _autoSent++;
            _table.Submit(intent);
        }



        // ------------------------------------------------------------------ essais : rejouer dans le même salon, rouvrir une table
        //   -deck-rejouer N   (chez tous) : la partie finie, REJOUER, N fois ; l'invité au clic clique le vrai bouton
        //   -deck-recreer 1   (chez l'hôte) : après la dernière partie, QUITTER puis une nouvelle table, sans relancer le jeu
        private int _autoReplays;
        private bool _autoRecreate;

        /// <summary>L'essai repart pour une partie de plus.</summary>
        private void AutoReset()
        {
            _autoReplays--;
            _autoDeadline = Time.time + (_autoFull ? 3600f : _guest != null ? 1500f : 600f);
            _autoNext = Time.time + 1f;
            _lastViewSeen = -1; _refCount = 0; _logChecked = 0; _combatSince = -1f;
            _autoWasPossessed = false;
            _gwFloor = _gwStepBall = _gwDrawnFloor = _gwCoups = -1; _gwStrokes = "";
        }

        private System.Collections.IEnumerator AutoReplay()
        {
            yield return new WaitForSecondsRealtime(3f);
            string code = _code;
            Replay();
            float until = Time.realtimeSinceStartup + 20f;
            while (Time.realtimeSinceStartup < until && _screen != Screen.Lobby) yield return null;
            bool ok = _screen == Screen.Lobby && _code == code && _table != null && !_table.GameStarted;
            Debug.Log("[AUTOTEST] REJOUER : " + (ok ? "OK, retour à la table " + code + ", " + _table.Lobby.seats.Count + " joueur(s)" : "ÉCHEC, écran " + _screen + " (" + _message + ")"));
            AutoReset();
        }

        private System.Collections.IEnumerator RecreateTest()
        {
            yield return new WaitForSecondsRealtime(12f);   // les invités ont le temps de finir leur essai
            string before = _code;
            if (_ui.Combat != null) _ui.Combat.DebugQuitAtEnd();
            float until = Time.realtimeSinceStartup + 20f;
            while (Time.realtimeSinceStartup < until && _screen != Screen.Home) yield return null;
            bool home = _screen == Screen.Home && _title != null && _title.Visible;
            Debug.Log("[AUTOTEST] QUITTER à la fin : " + (home ? "OK, retour à l'accueil" : "ÉCHEC, écran " + _screen));
            _title?.SetVisible(false);
            _ = CreateGame();
            until = Time.realtimeSinceStartup + 45f;
            yield return null;
            while (Time.realtimeSinceStartup < until && (_screen == Screen.Busy || (_screen == Screen.Lobby && _table == null))) yield return null;
            bool ok = home && _screen == Screen.Lobby && _table != null && _code.Length > 0 && _code != before;
            Debug.Log("[AUTOTEST] nouvelle table sans relancer le jeu : " + (ok ? "OK, code " + _code + " (avant : " + before + ")" : "ÉCHEC, écran " + _screen + " (" + _message + ")"));
            yield return new WaitForSecondsRealtime(1f);
            Application.Quit(ok ? 0 : 4);
        }

        // ------------------------------------------------------------------ essais en ligne : toutes les 30 s, où en est la partie et qui elle attend
        private float _hbNext;
        private string _hbState = "", _refText = "";
        private int _refCount;
        /// <summary>Une intention du robot vers le réseau. Ses points (tracé, cartes du Tri) voyagent dans s1,
        /// comme ceux d'un joueur : sans eux l'hôte refusait le geste du robot (9 décembre).</summary>
        private static PlayerIntent ToWire(int playerId, Deck.Rules.Flow.FlowIntent fi)
        {
            PlayerIntent i = PlayerIntent.Flow(playerId, fi.Kind, fi.a, fi.b, fi.c);
            if (fi.pts != null) i.s1 = string.Join(",", fi.pts);
            return i;
        }

        private void Heartbeat(PlayerView v)
        {
            if (v == null || !v.hasFlow || v.flow == null) return;
            bool due = Time.time >= _hbNext;
            if (!due && Time.frameCount % 10 != 0) return;
            if (due) _hbNext = Time.time + 30f;
            var f = v.flow;
            string grid = f.grid != null && f.grid.on ? " · étage " + (f.grid.floor + 1) + " pas " + f.grid.steps + (f.grid.placeId.Length > 0 ? " lieu " + f.grid.placeId : "") : "";
            string wait = string.Join(", ", f.seats.Where(s => !s.ready).Select(s => "siège " + s.player));
            string fight = f.combat != null && v.phase == "Combat" ? " · tour pas fini : " + string.Join(", ", f.combat.heroes.Where(h => !h.ended).Select(h => "siège " + h.player)) : "";
            _hbState = v.phase + " / " + (Deck.Rules.Flow.FlowPhase)f.phase + grid + " · pas prêts : " + (wait.Length == 0 ? "personne" : wait) + fight;
            if (due) Debug.Log("[AUTOTEST] pouls (" + (NetworkManager.Singleton.IsServer ? "hôte" : "invité") + ", siège " + v.playerId + ") : " + v.phase + " / " + (Deck.Rules.Flow.FlowPhase)f.phase + grid + " · pas prêts : " + (wait.Length == 0 ? "personne" : wait) + fight + " · intentions envoyées " + _autoSent + " · dernière : " + _lastIntentText);
        }
        // ------------------------------------------------------------------ la grande carte en ligne : ce que voit chaque fenêtre
        private int _gwFloor = -1, _gwStepBall = -1, _gwDrawnFloor = -1;
        private string _gwStrokes = "";
        private int _gwCoups = -1;

        /// <summary>Journal des étages, de la boule et du feutre, côté hôte comme côté invité ; l'hôte robot trace un trait par étage.</summary>
        private void GridWatch(PlayerView v)
        {
            if (v == null || !v.hasFlow || v.flow == null || v.flow.grid == null || !v.flow.grid.on) return;
            var g = v.flow.grid;
            string who = NetworkManager.Singleton.IsServer ? "hôte" : "invité";
            if (g.floor != _gwFloor)
            {
                _gwFloor = g.floor; _gwStrokes = "";
                Debug.Log("[AUTOTEST] carte (" + who + ") : étage " + (g.floor + 1) + " sur " + g.floors + " « " + g.floorName + " », carte de " + g.n + " x " + CombatScreen.GridRows(g) + ", traits au départ : " + g.strokes.Count);
            }
            string sig = string.Join(",", g.strokes.GroupBy(s => s.player).OrderBy(x => x.Key).Select(x => "siège " + x.Key + " : " + x.Count()));
            if (sig != _gwStrokes)
            {
                _gwStrokes = sig;
                Debug.Log("[AUTOTEST] feutre (" + who + ", siège " + v.playerId + ", étage " + (g.floor + 1) + ") : " + (sig.Length == 0 ? "aucun trait" : sig));
            }
            int key = g.floor * 1000 + g.steps;
            if (v.flow.phase == (int)Deck.Rules.Flow.FlowPhase.Lantern && _gwStepBall != key && (g.lantern >= 0 || g.chief != v.playerId))
            {
                _gwStepBall = key;
                Debug.Log("[AUTOTEST] boule (" + who + ", siège " + v.playerId + (g.chief == v.playerId ? ", Chef" : ", pas Chef") + ") : " + (g.lantern >= 0 ? "le chiffre " + g.lantern + " pas" : "pas de chiffre") + (g.ballReady ? ", la boule attend son clic" : ""));
            }
            if (v.flow.possessed)
            {
                int used = g.coups.Count(c => c.used);
                if (used != _gwCoups) { _gwCoups = used; Debug.Log("[AUTOTEST] possédé (" + who + ") : sabotages faits " + used + " sur " + g.coups.Count + (g.fog ? ", boule troublée" : "")); }
            }
            // l'hôte robot trace un trait par étage, pour que l'invité le voie
            if (NetworkManager.Singleton.IsServer && _guest == null && _gwDrawnFloor != g.floor && v.flow.phase == (int)Deck.Rules.Flow.FlowPhase.GrandMap && !g.strokes.Any(s => s.player == v.playerId))
            {
                _gwDrawnFloor = g.floor;
                int u = g.n * 100, w = CombatScreen.GridRows(g) * 100;
                _table.Submit(PlayerIntent.MapDraw(v.playerId, new List<int> { u - 60, 60, u / 2 + 40, w / 2 - 40, u - 60, w - 60 }));
                Debug.Log("[AUTOTEST] feutre (hôte) : trait envoyé à l'étage " + (g.floor + 1));
            }
        }
        /// <summary>Contrôle côté joueur : un loyal ne doit jamais voir de pouvoirs, d'objectifs ni l'annonce du traître.</summary>
        private void CheckSecrets(PlayerView v)
        {
            if (v.over || !v.hasFlow || v.flow == null) return;
            var f = v.flow;
            // Les lignes arrivées depuis le dernier contrôle : les lignes privées de quelqu'un d'autre n'ont rien à faire ici.
            var fresh = _table.MyLog.Skip(_logChecked).ToList();
            _logChecked = _table.MyLog.Count;
            foreach (EventLine l in fresh) if (l.kind == "souffle" || l.kind == "souvenir_interdit") _autoPrivate++;
            if (f.possessed) { _autoWasPossessed = true; return; }
            string why = null;
            if (f.secret != null && (f.secret.active || f.secret.objectiveName.Length > 0 || f.secret.shop.Count > 0 || f.secret.seals.Count > 0)) why = "l'onglet du possédé";
            else if (v.powers.Count > 0 || v.traitorCharges > 0 || v.canUsePower) why = "les voix du possédé";
            else if (fresh.Any(l => (l.kind == "possession" && l.key == "possession_traitre") || l.kind == "objectif" || (l.kind == "dime" && l.text.StartsWith("Tu paies")))) why = "une ligne privée du possédé";
            else if (f.combat != null && f.combat.bossHand.Count > 0) why = "la main de Melchisedec";
            if (why != null && !_autoLeakSeen) Debug.Log("[AUTOTEST] FUITE : un loyal reçoit " + why);
            _autoLeakSeen |= why != null;
        }

        private string _lastIntentText = "";
        private string _netShot;
        private bool _netShotDone;
        private float _combatSince = -1f;

        /// <summary>Capture « au même instant » sur toutes les instances : au premier combat, à la première seconde ronde (horloge du PC, multiple de 10) après 4 s de combat.</summary>
        private void NetShotStep(PlayerView v)
        {
            if (_netShot == null || _netShotDone) return;
            bool combat = v.phase == "Combat" && !v.over;
            if (!combat) { _combatSince = -1f; return; }
            if (_combatSince < 0f) _combatSince = Time.time;
            if (Time.time - _combatSince < 4f) return;
            if (DateTime.Now.Second % 10 != 0) return;
            _netShotDone = true;
            Debug.Log("[AUTOTEST] capture du combat à " + DateTime.Now.ToString("HH:mm:ss.fff"));
            StartCoroutine(TableShot(_netShot, 0f));
        }

        private int _logChecked, _autoPrivate;
        private bool _autoWasPossessed, _tableShotDone;
        private string _tableShot;

        /// <summary>Capture de la table (rendu de la caméra du jeu, rien d'autre).</summary>

        /// <summary>
        /// Essais : les touches simulées passent même si la fenêtre n'a pas le focus. Le réglage seul ne suffit pas quand le focus est déjà
        /// perdu : le clavier et la souris ont été éteints à ce moment-là, et y restent (revue 46 : « Échap vus 0 » en plein combat).
        /// </summary>
        private static void KeysWithoutFocus()
        {
            UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
            foreach (UnityEngine.InputSystem.InputDevice d in new UnityEngine.InputSystem.InputDevice[] { UnityEngine.InputSystem.Keyboard.current, UnityEngine.InputSystem.Mouse.current })
                if (d != null && !d.enabled) { Debug.Log("[AUTOTEST] " + d.name + " était éteint : rallumé"); UnityEngine.InputSystem.InputSystem.EnableDevice(d); }
        }

        /// <summary>
        /// Essai (-deck-hostauto dossier, chez l'hôte) : au deuxième combat, Échap, puis un vrai clic sur le bouton du premier ami
        /// (« NOM ») : le robot joue pour lui. On note quand il reprend la main de lui-même en rejouant.
        /// </summary>
        private System.Collections.IEnumerator HostAutoTest(string dir)
        {
            Directory.CreateDirectory(dir);
            float until = Time.time + 900f;
            int combats = 0; bool inCombat = false;
            while (Time.time < until)
            {
                bool c = _table?.MyView != null && _table.MyView.phase == "Combat" && !_ui.CinematicPlaying && !_ui.EntractePlaying;
                if (c && !inCombat) combats++;
                inCombat = c;
                if (c && combats >= 2 && _table.HostOthers().Count > 0) break;
                yield return null;
            }
            if (Time.time >= until) { Debug.Log("[HOTE] essai du robot : pas de deuxième combat"); yield break; }
            yield return new WaitForSecondsRealtime(2f);
            // revue 46 : la fenêtre de l'hôte n'a pas le focus (l'invité est passé devant) et la touche simulée était jetée ; jusqu'à trois
            // appuis, parce que le premier peut fermer une fenêtre ou annuler une visée
            KeysWithoutFocus();
            var kb = UnityEngine.InputSystem.Keyboard.current;
            var other = _table.HostOthers()[0];
            string who = other.name.ToUpperInvariant();
            UnityEngine.UI.Button btn = null;
            for (int tries = 0; tries < 3 && btn == null; tries++)
            {
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.Escape));
                yield return null; yield return null; yield return null;
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState());
                yield return new WaitForSecondsRealtime(1f);
                btn = FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None)
                    .FirstOrDefault(b => b.gameObject.activeInHierarchy && b.GetComponentsInChildren<TMPro.TMP_Text>().Any(t => t.text == who));
                Debug.Log("[HOTE] Échap n° " + (tries + 1) + " : " + (_ui.Combat != null ? _ui.Combat.DebugEscapeState : "pas d'écran de combat"));
            }
            yield return WinShot(Path.Combine(dir, "hote_menu_robot.png"));
            Debug.Log("[HOTE] menu Échap : bouton « " + who + " » " + (btn != null ? "présent" : "ABSENT"));
            if (btn == null) yield break;
            var rt = (RectTransform)btn.transform;
            Canvas cv = rt.GetComponentInParent<Canvas>();
            Camera cam = cv != null && cv.renderMode != RenderMode.ScreenSpaceOverlay ? cv.worldCamera : null;
            Vector2 p = RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(rt.rect.center));
            var mouse = UnityEngine.InputSystem.Mouse.current;
            for (int k = 0; k < 3; k++)
            {
                var st = new UnityEngine.InputSystem.LowLevel.MouseState { position = p };
                if (k == 1) st = st.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left, true);
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, st);
                yield return null; yield return null; yield return null;
            }
            yield return new WaitForSecondsRealtime(0.5f);
            bool auto = _table.HostOthers().Any(o => o.player == other.player && o.auto);
            Debug.Log("[HOTE] clic sur « " + who + " » : " + (auto ? "le robot joue pour lui" : "RIEN"));
            if (!auto) yield break;
            float t0 = Time.time;
            while (Time.time - t0 < 120f && _table.HostOthers().Any(o => o.player == other.player && o.auto)) yield return null;
            bool back = !_table.HostOthers().Any(o => o.player == other.player && o.auto);
            Debug.Log("[HOTE] " + (back ? "l'invité a repris la main en rejouant, après " + (Time.time - t0).ToString("0") + " s" : "l'invité n'a PAS repris la main en 120 s"));
        }

        /// <summary>
        /// Essai des tailles de fenêtre (-deck-winshot dossier) : capture de la VRAIE fenêtre du jeu (pas une image 1920 × 1080 refaite),
        /// à l'accueil, au salon, sur le chemin, au combat et au tableau d'enquête ; puis Échap ouvre le menu et « Quitter le jeu » ferme le jeu.
        /// </summary>
        private System.Collections.IEnumerator WinShots(string dir)
        {
            Directory.CreateDirectory(dir);
            string tag = UnityEngine.Screen.width + "x" + UnityEngine.Screen.height + "_";
            _title.SetVisible(true);
            yield return new WaitForSecondsRealtime(3f);
            yield return WinShot(Path.Combine(dir, tag + "1_accueil.png"));
            _title.SetVisible(false);
            // l'écran « Rejoindre une table » (case du code, COLLER LE CODE, REJOINDRE, RETOUR), dessiné ici sur la feuille du Livre
            SetScreen(Screen.Home, "", false);
            yield return new WaitForSecondsRealtime(1.5f);
            yield return WinShot(Path.Combine(dir, tag + "1b_rejoindre.png"));
            _ = CreateGame();
            float until = Time.time + 60f;
            while (!(_title.TableMode && _title.Visible) && Time.time < until) yield return null;
            yield return new WaitForSecondsRealtime(2.5f);
            yield return WinShot(Path.Combine(dir, tag + "2_salon.png"));
            // le nom en cours d'écriture sur la ligne « Ton nom » (case active, curseur au bout), puis on rend le nom
            string nameBefore = _title.DebugTypingName("Mari");
            yield return new WaitForSecondsRealtime(0.6f);
            yield return WinShot(Path.Combine(dir, tag + "2b_nom_en_cours.png"));
            _title.DebugStopTyping(nameBefore);
            _winLobbyDone = true;
            until = Time.time + 120f;
            while (Time.time < until && !(_table?.MyView != null && _table.MyView.hasFlow && _table.MyView.flow != null && _table.MyView.flow.phase == (int)Deck.Rules.Flow.FlowPhase.Map && !_ui.CinematicPlaying && !_ui.EntractePlaying)) { SkipShows(); yield return null; }
            yield return new WaitForSecondsRealtime(1.5f);
            for (float t = 0f; t < 1.5f; t += Time.unscaledDeltaTime) { SkipShows(); yield return null; }
            yield return WinShot(Path.Combine(dir, tag + "3_chemin.png"));
            until = Time.time + 180f;
            while (Time.time < until && !(_table?.MyView != null && _table.MyView.phase == "Combat" && _table.MyView.hand.Count >= 5 && !_ui.EntractePlaying)) { SkipShows(); yield return null; }
            yield return new WaitForSecondsRealtime(3f);
            for (float t = 0f; t < 1.5f; t += Time.unscaledDeltaTime) { SkipShows(); yield return null; }
            yield return WinShot(Path.Combine(dir, tag + "4_combat.png"));
            _ui.Combat?.DebugOpenCarnet();
            yield return new WaitForSecondsRealtime(1.2f);
            yield return WinShot(Path.Combine(dir, tag + "5_tableau.png"));
            _ui.Combat?.DebugClosePopup();
            yield return new WaitForSecondsRealtime(0.5f);
            // Échap : le menu, puis un vrai clic sur « Quitter le jeu »
            _autoQuitAt = Time.time + 30f; // le robot s'arrête ; si le menu ne ferme pas le jeu, l'essai sort quand même (code 0, mais sans la ligne « quitte »)
            // revue22 : « Échap vus 0 » : la fenêtre de l'hôte n'a plus le focus une fois les invités lancés, et le système d'entrée
            // jetait les touches simulées ; comme le test au clic (ClickTest, NetClickGuest), on garde les entrées sans focus
            KeysWithoutFocus();
            var kb = UnityEngine.InputSystem.Keyboard.current;
            UnityEngine.UI.Button quit = null;
            // revue20 : un seul Échap n'a pas ouvert le menu (il peut d'abord fermer une fenêtre ou annuler une visée du robot) :
            // jusqu'à trois appuis, et le journal dit ce que chaque Échap a fait
            for (int tries = 0; tries < 3 && quit == null; tries++)
            {
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.Escape));
                yield return null; yield return null; yield return null;
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState());
                yield return new WaitForSecondsRealtime(1f);
                quit = FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None)
                    .FirstOrDefault(b => b.gameObject.activeInHierarchy && b.GetComponentsInChildren<TMPro.TMP_Text>().Any(t => t.text.Contains("QUITTER LE JEU")));
                Debug.Log("[AUTOTEST] Échap n° " + (tries + 1) + " : " + (_ui.Combat != null ? _ui.Combat.DebugEscapeState : "pas d'écran de combat"));
            }
            yield return WinShot(Path.Combine(dir, tag + "6_menu.png"));
            Debug.Log("[AUTOTEST] menu Échap : bouton « Quitter le jeu » " + (quit != null ? "présent" : "ABSENT"));
            if (quit == null) yield break;
            var rt = (RectTransform)quit.transform;
            Canvas cv = rt.GetComponentInParent<Canvas>();
            Camera cam = cv != null && cv.renderMode != RenderMode.ScreenSpaceOverlay ? cv.worldCamera : null;
            Vector2 p = RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(rt.rect.center));
            Application.quitting += () => Debug.Log("[AUTOTEST] le jeu quitte par le menu Échap");
            var mouse = UnityEngine.InputSystem.Mouse.current;
            // QUITTER LE JEU demande un second clic (CombatScreen.Confirm.cs) : le premier arme « SÛR ? CLIQUE ENCORE », le second quitte
            for (int click = 0; click < 2; click++)
            {
                for (int k = 0; k < 3; k++)
                {
                    var st = new UnityEngine.InputSystem.LowLevel.MouseState { position = p };
                    if (k == 1) st = st.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left, true);
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, st);
                    yield return null; yield return null; yield return null;
                }
                if (click == 0)
                {
                    yield return new WaitForSecondsRealtime(0.4f);
                    yield return WinShot(Path.Combine(dir, tag + "6b_menu_sur.png"));
                }
            }
        }

        /// <summary>Comme un joueur pressé : passer les cinématiques et les entractes, lire l'annonce du possédé.</summary>
        private void SkipShows()
        {
            _ui.SkipCinematic();
            if (_ui.Entracte != null) _ui.Entracte.Skip();
            PlayerView v = _table?.MyView;
            if (v != null && v.isTraitor) _ui.MarkRevealSeen(v.playerId);
        }

        /// <summary>
        /// -deck-hostshots dossier : l'hôte (robot) capture sa fenêtre à l'élection du Chef et pendant le combat final (Melchisédech fusionné),
        /// pour comparer avec ce que voit l'invité. Rien d'autre ne change.
        /// </summary>
        private System.Collections.IEnumerator HostShots(string dir)
        {
            Directory.CreateDirectory(dir);
            var seen = new HashSet<string>();
            int finalShots = 0;
            while (true)
            {
                PlayerView v = _table?.MyView;
                var f = v != null && v.hasFlow ? v.flow : null;
                if (f != null && f.grid != null && f.grid.on && !_ui.CinematicPlaying && !_ui.EntractePlaying)
                {
                    string key = f.phase == (int)Deck.Rules.Flow.FlowPhase.Election ? "election_" + f.grid.floor : "";
                    if (key.Length > 0 && seen.Add(key))
                    {
                        yield return new WaitForSecondsRealtime(1.5f);
                        yield return WinShot(Path.Combine(dir, "hote_" + key + ".png"));
                    }
                    CombatScreen scr = _ui.Combat;
                    if (v.phase == "Combat" && !v.over && f.combat != null && f.combat.final && scr != null && scr.DebugFusedSheet.Length > 0 && finalShots < 6 && !FilmPlayer.Playing)
                    {
                        yield return new WaitForSecondsRealtime(2.5f);
                        yield return WinShot(Path.Combine(dir, "hote_final_" + finalShots + ".png"));
                        Debug.Log("[HOTE] combat final : planche « " + scr.DebugFusedSheet + " »");
                        finalShots++;
                    }
                }
                yield return new WaitForSecondsRealtime(0.2f);
            }
        }

        private System.Collections.IEnumerator WinShot(string path)
        {
            yield return new WaitForEndOfFrame();
            Texture2D tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
            Debug.Log("[AUTOTEST] fenêtre : " + path);
        }

        private System.Collections.IEnumerator TableShot(string path, float wait = 1.2f)
        {
            if (wait > 0f) yield return new WaitForSecondsRealtime(wait);
            yield return new WaitForEndOfFrame();
            Camera cam = uiCamera;
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            float aspect = cam.aspect;
            cam.targetTexture = rt;
            cam.aspect = 16f / 9f;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            cam.aspect = aspect;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(rt);
            Destroy(tex);
            Debug.Log("[AUTOTEST] capture de la table : " + path);
        }
    }
}
