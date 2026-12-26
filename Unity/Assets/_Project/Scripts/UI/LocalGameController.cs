using System.Collections.Generic;
using System.Linq;
using Deck.Authority;
using Deck.Rules.Flow;
using UnityEngine;

namespace Deck.UI
{
    /// <summary>
    /// Mode test local : un seul PC tient les 4 sièges. L'hôte de la partie complète (ArcanaAuthority) tourne ici,
    /// et l'écran n'affiche que la vue et le journal du siège courant, exactement comme le verrait ce joueur en réseau.
    /// « Robots : oui » fait jouer les autres sièges automatiquement (avec leur seule vue).
    /// </summary>
    public sealed class LocalGameController : MonoBehaviour
    {
        public Camera uiCamera;
        public GreyboxArt art;
        public bool botsForOtherSeats;
        public int seed;
        [Tooltip("Vrai : partie complète (6 chapitres). Faux : partie courte (2 chapitres).")]
        public bool fullGame = true;

        private ArcanaAuthority _authority;
        private readonly Dictionary<int, List<EventLine>> _logs = new Dictionary<int, List<EventLine>>();
        private GreyboxUI _ui;
        private int _seat;

        /// <summary>
        /// Secondes entre deux gestes de robots pendant un combat. Avant, les robots jouaient tout leur tour d'un seul coup :
        /// l'écran recevait trop de cartes à la fois et ne montrait ni leurs cartes ni les coups des anges.
        /// 0 : tout d'un coup, comme avant (captures et essais automatiques).
        /// </summary>
        public static float BotPace = 0.45f;
        /// <summary>Tests : gestes de robots joués un par un depuis le début.</summary>
        public static int DebugPacedSteps;
        /// <summary>Tests : heure du dernier geste de robot joué un par un.</summary>
        public static float DebugLastPacedAt;
        /// <summary>Tests : la dernière intention reçue de l'écran et sa réponse.</summary>
        public static string DebugLastIntent = "";
        /// <summary>Vrai : en combat, les robots attendent que j'aie fini mon tour pour jouer le leur (puis viennent les anges).</summary>
        public static bool BotsAfterMe = true;
        /// <summary>Tests : les robots ont attendu au moins une fois que j'aie fini mon tour.</summary>
        public static bool DebugBotsWaited;
        /// <summary>Tests : le dernier refus d'un geste de robot joué un par un.</summary>
        public static string DebugBotRefusal = "";
        private float _botAt = -1f;   // heure du prochain geste d'un robot ; négatif : rien en attente
        private float _botWaitFrom;   // heure du dernier geste : les robots n'attendent jamais l'écran plus de 12 s
        /// <summary>Le plus long que les robots attendent la fin des animations avant leur geste (secondes).</summary>
        public const float BotScreenWait = 12f;
        private int _botNext;         // à qui le tour : les robots jouent chacun leur tour, pas l'un après l'autre en entier

        private bool Paced => Application.isPlaying && BotPace > 0f && _authority != null && _authority.Game.Phase == FlowPhase.Combat;

        private void ScheduleBots()
        {
            if (_botAt >= 0f) return;
            _botAt = Time.unscaledTime + BotPace;
            _botWaitFrom = Time.unscaledTime;
        }

        private readonly ArcanaAuthority.BallClock _ballClock = new ArcanaAuthority.BallClock();
        private System.Func<int, bool> _isRobot;

        private void Update()
        {
            SoloAutosave();
            if (LiveUpdate()) return;   // un événement en mini-jeu tourne : rien d'autre n'avance
            // la boule de voyance : 15 s sans clic du Chef, ou 30 s sans nombre de pas, et la table élit un autre Chef (Loïc, 9 et 13 décembre au soir)
            if (_authority != null && _ui != null && !Over && _ballClock.Due(_authority.BallWaitKey, Time.unscaledTime, _authority.BallWaitSeconds))
            {
                AuthorityUpdate bu = _authority.BallTimeout();
                if (bu != null) { Absorb(bu); RunBots(); Refresh(); }
            }
            // je traîne : le Lecteur finit par le dire (jamais pendant les captures et les essais automatiques)
            if (BotPace > 0f && _authority != null && _ui != null && !Over && !FilmPlayer.Playing)
            {
                AuthorityUpdate said = _authority.Impatience(Time.unscaledTime, _isRobot ??= p => botsForOtherSeats && p != _seat);
                if (said != null) { Absorb(said); Refresh(); }
            }
            if (_botAt < 0f || _authority == null || _ui == null) return;
            if (!botsForOtherSeats || Over) { _botAt = -1f; return; }
            float now = Time.unscaledTime;
            if (now < _botAt) return;
            // un film plein écran (intro, fusion, fin, révélation) : la partie attend le joueur, les robots aussi
            if (FilmPlayer.Playing) { _botAt = now + 0.2f; _botWaitFrom = now; return; }
            if (!Paced) { _botAt = -1f; RunBots(); Refresh(); return; }
            // Les robots jouent APRÈS moi : tant que j'ai un geste à faire dans ce tour, ils attendent. L'ordre se voit : moi, les robots
            // l'un après l'autre, puis les anges (retour des bêta-testeurs du 11 décembre : « les anges tapent avant que les robots
            // jouent leurs cartes » ; avant, les robots jouaient dès le début de la manche, avant même que je lise ma main).
            if (BotsAfterMe && _authority.Game.SeatCanAct(_seat)) { _botAt = now + 0.2f; _botWaitFrom = now; DebugBotsWaited = true; return; }
            // Les robots laissent l'écran montrer ce qui vient de se passer (coups des anges, carte d'un autre) : 12 s au plus (6 s avant que les anges
            // ne frappent l'un après l'autre, le 13 décembre : le tour de trois ou quatre anges en dure souvent plus).
            if (_ui.CombatBusy > 0.5f && now - _botWaitFrom < BotScreenWait) { _botAt = now + 0.1f; return; }
            List<int> bots = _authority.Players.Where(p => p != _seat).ToList();
            bool acted = false;
            for (int k = 0; k < bots.Count && !acted; k++)
            {
                int idx = (_botNext + k) % bots.Count;
                AuthorityUpdate u = _authority.BotStep(bots[idx]);
                if (u != null && !u.Ok) DebugBotRefusal = bots[idx] + " : " + u.Error;
                if (u == null) DebugBotRefusal = bots[idx] + " : rien à faire";
                if (u == null || !u.Ok) continue;
                Absorb(u);
                acted = true;
                _botNext = (idx + 1) % bots.Count;
                DebugPacedSteps++;
                DebugLastPacedAt = now;
            }
            if (!acted) { _botAt = -1f; return; }
            _botWaitFrom = now;
            // J'ai fini mon tour, ou je suis à terre : la table n'attend plus que les robots, ils se dépêchent.
            PlayerView me = _authority.ViewFor(_seat);
            bool myMove = me != null && me.phase == "Combat" && !me.endedTurn && !me.downed;
            _botAt = now + (myMove ? BotPace : BotPace * 0.5f);
            if (!Paced) { _botAt = -1f; RunBots(); } // le combat vient de finir : la suite (souvenirs, votes) d'un coup, comme avant
            Refresh();
        }

        /// <summary>Vrai (le jeu) : les événements en mini-jeux se jouent en temps réel. Faux (captures et essais automatiques) : des robots les
        /// jouent d'un coup, sauf si l'essai le remet à vrai (lot MJ du test au clic).</summary>
        public static bool LiveRealTime = true;

        /// <summary>L'hôte de la partie seule fait tourner le mini-jeu en cours. Rend vrai tant qu'il y en a un.</summary>
        private bool LiveUpdate()
        {
            if (_authority == null || _ui == null) return false;
            _authority.LiveRealTime = LiveRealTime && Application.isPlaying;
            if (_authority.Game.LiveNow == null) { if (LiveLink.View != null) LiveLink.Clear(); return false; }
            if (!_authority.LiveRealTime) return false;
            LiveLink.Send = i => _authority.LiveHand(_seat, i);
            if (FilmPlayer.Playing) return true;
            AuthorityUpdate done = _authority.LiveTick(Time.unscaledDeltaTime, botsForOtherSeats ? _authority.Players.Where(p => p != _seat).ToList() : null, out bool send);
            if (send) LiveLink.Show(_authority.LiveViewFor(_seat), Time.unscaledTime);
            if (done != null) { LiveLink.Clear(); Absorb(done); RunBots(); Refresh(); }
            return true;
        }

        public ArcanaAuthority Authority => _authority;
        public int Seat => _seat;
        public GreyboxUI Ui => _ui;
        public bool Over => _authority == null || _authority.Game.Phase == FlowPhase.Over;

        private void Start()
        {
            SoundSettings.Load();
            string shots = PlayShots.DirFromArgs();
            // Sans les boutons de travail (jeu exporté), les autres sièges sont joués par les robots.
            if (shots == null && !CombatScreen.DebugBar) botsForOtherSeats = true;
            if (shots == null && GameLaunch.Requested) { fullGame = GameLaunch.FullGame; botsForOtherSeats = true; } // venu de l'ecran de demarrage
            if (shots != null) { seed = 7; fullGame = PlayShots.FullFromArgs(); }
            // Captures et essais automatiques : robots d'un seul coup, comme ils ont été écrits (le lot « alliés » du test au clic remet le rythme).
            if (shots != null || SoloTest.DirFromArgs() != null || ClickTest.DirFromArgs() != null || ResumeTest.DirFromArgs() != null) { BotPace = 0f; LiveRealTime = false; }
            if (_ui == null) Init();
            if (shots != null) gameObject.AddComponent<PlayShots>().Run(this, shots);
            else if (SoloTest.DirFromArgs() != null) gameObject.AddComponent<SoloTest>().Run(this, SoloTest.DirFromArgs());
            else if (ClickTest.DirFromArgs() != null) gameObject.AddComponent<ClickTest>().Run(this, ClickTest.DirFromArgs());
            else if (WatchTest.DirFromArgs() != null) gameObject.AddComponent<WatchTest>().Run(this, WatchTest.DirFromArgs()); // regarder un vrai combat, rythme normal
            else if (ResumeTest.DirFromArgs() != null) gameObject.AddComponent<ResumeTest>().Run(this, ResumeTest.DirFromArgs()); // la sauvegarde : quitter, relancer, reprendre
            else if (FairLaunch.Requested) StartCoroutine(OpenFair()); // « -foire » : essayer la fête foraine tout de suite (Loïc, 21 décembre)
            else if (FairLaunch.LiveGame != null) StartCoroutine(OpenLive()); // « -minijeu ouija » : essayer un mini-jeu tout de suite
        }

        /// <summary>
        /// « -foire » (UI/FairLaunch.cs) : les robots mènent la partie jusqu'après le Bagage, puis la fête s'ouvre, avec les stands demandés
        /// ou quatre au hasard ; 200 pièces au moins pour chacun. Ensuite la partie continue comme une vraie.
        /// </summary>
        private System.Collections.IEnumerator OpenFair()
        {
            yield return null;
            if (_authority == null || _ui == null) yield break;
            foreach (int p in _authority.Players) _ui.MarkRevealSeen(p);
            AdvanceUntil(_seat, v => v.hasFlow && v.flow.phase != (int)FlowPhase.Bag && v.phase != "Combat", 2000);
            var game = _authority.Game;
            int[] keep = game.Fair.Fixed;
            game.Fair.Fixed = FairLaunch.Stands();   // null : quatre au hasard
            game.ForceFair();
            game.Fair.Fixed = keep;                  // les fêtes suivantes de la partie tirent au sort, comme d'habitude
            foreach (var l in game.Run.Party) l.Gold = Mathf.Max(l.Gold, 200);
            SelectSeat(_seat);
            Debug.Log("[FOIRE] fête ouverte pour l'essai : " + string.Join(", ", game.FairOpenStands.Select(i => FairRules.Names[i])));
        }

        /// <summary>« -minijeu ouija » (UI/FairLaunch.cs) : le mini-jeu demandé s'ouvre après le Bagage ; ensuite la partie continue.</summary>
        private System.Collections.IEnumerator OpenLive()
        {
            yield return null;
            if (_authority == null || _ui == null) yield break;
            foreach (int p in _authority.Players) _ui.MarkRevealSeen(p);
            AdvanceUntil(_seat, v => v.hasFlow && v.flow.phase != (int)FlowPhase.Bag && v.phase != "Combat", 2000);
            _authority.Game.ForceLive(FairLaunch.LiveGame);
            SelectSeat(_seat);
            RunBots();
            Refresh();
        }

        /// <summary>Construit l'interface et lance une partie (appelable hors Play pour les captures).</summary>
        public void Init()
        {
            _ui = gameObject.GetComponent<GreyboxUI>();
            if (_ui == null) _ui = gameObject.AddComponent<GreyboxUI>();   // pas de « ?? » sur un composant Unity (faux « null » dans l'éditeur)
            _ui.Build(uiCamera, art != null ? art : GetComponent<GreyboxArt>());
            _ui.IntentChosen += OnIntent;
            _ui.SeatChosen += SelectSeat;
            _ui.NewGameRequested += () =>
            {
                // Une vraie partie solo : la scène repart de zéro (nouvelle graine). L'écran gardait des souvenirs de la partie d'avant et
                // cachait, par exemple, les premiers comptes rendus de la suivante (22 décembre, comme en ligne : GreyboxUI.Discard).
                if (SoloSaves) { FilmPlayer.Stop(); UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name); return; }
                NewGame(seed + 1);
            };
            _ui.SavesItself = () => SoloSaves && !Over;
            _ui.HomeRequested += () =>
            {
                // comme QUITTER à la fin d'une partie, mais la partie en cours est d'abord sauvée : le billet « Une partie t'attend » la rend
                if (SoloSaves && !Over) GameSave.Write(GameSave.Solo, _authority, _seat);
                FilmPlayer.Stop();
                LiveLink.Clear();
                GameLaunch.Requested = false;
                UnityEngine.SceneManagement.SceneManager.LoadScene(0);
            };
            _ui.BotsToggled += () => { botsForOtherSeats = !botsForOtherSeats; RunBots(); Refresh(); };
            _ui.LengthToggled += () => { fullGame = !fullGame; NewGame(seed + 1); };
            _ui.ReaderFrequencyChanged += f => { if (_authority?.Lecteur != null) _authority.Lecteur.Frequency = f; };
            Deck.Authority.GameJournal resume = GameLaunch.Resume;
            GameLaunch.Resume = null;
            if (resume == null || !ResumeGame(resume)) NewGame(SeedFromArgs() ?? (seed != 0 ? seed : System.Environment.TickCount)); // « -deck-seed » passe avant la graine de la scène
        }

        // ------------------------------------------------------------------ sauvegarde de la partie (GameSave, GameJournal)

        private int _savedSteps = -1;
        private float _saveAt;
        private bool _saveDeleted;
        /// <summary>Une vraie partie solo, lancée depuis l'accueil (pas un essai, pas une capture) : elle se sauvegarde.</summary>
        private bool SoloSaves => Application.isPlaying && GameLaunch.Requested && PlayShots.DirFromArgs() == null && GameSave.Enabled && !DebugNoSave;
        /// <summary>Fin de l'essai de la sauvegarde (ResumeTest) : plus rien ne s'écrit.</summary>
        public bool DebugNoSave { get; set; }

        /// <summary>Toutes les 3 secondes, si la partie a bougé : la sauvegarde est réécrite. À la fin de la partie, elle est effacée.</summary>
        private void SoloAutosave()
        {
            if (_authority == null || !SoloSaves) return;
            if (Over) { if (!_saveDeleted) { _saveDeleted = true; GameSave.Delete(GameSave.Solo); } return; }
            if (Time.unscaledTime < _saveAt || _authority.Journal == null || _authority.Journal.Count == _savedSteps) return;
            _saveAt = Time.unscaledTime + 3f;
            _savedSteps = _authority.Journal.Count;
            GameSave.Write(GameSave.Solo, _authority, _seat);
        }

        private void OnApplicationQuit()
        {
            if (_authority != null && SoloSaves && !Over) GameSave.Write(GameSave.Solo, _authority, _seat);
        }

        /// <summary>Reprend une partie sauvegardée (bouton « Reprendre ») : faux si elle ne se relit pas (une nouvelle partie part alors).</summary>
        public bool ResumeGame(Deck.Authority.GameJournal j)
        {
            ArcanaAuthority a = ArcanaAuthority.Resume(j, GameSave.Build, out string error);
            if (a == null)
            {
                Debug.LogWarning("[SAUVEGARDE] reprise impossible : " + error);
                GameSave.Delete(GameSave.Solo);
                return false;
            }
            _ui?.ResetForNewGame();
            ArcanaAuthority.GrandMapMode = j.grandMap;
            fullGame = j.full;
            botsForOtherSeats = true;
            _authority = a;
            if (Application.isPlaying) _authority.Lecteur.Frequency = SoundSettings.ReaderFrequency;
            _logs.Clear();
            foreach (int p in _authority.Players) _logs[p] = new List<EventLine>();
            _seat = j.localSeat >= 0 && j.localSeat < _authority.Players.Count ? j.localSeat : 0;
            _savedSteps = _authority.Journal.Count; _saveDeleted = false;
            ResumeTest.ResumedSteps = _authority.Journal.Count; ResumeTest.ResumedPrint = _authority.Fingerprint();
            Debug.Log("[SAUVEGARDE] partie reprise : " + j.steps.Count + " gestes rejoués, siège " + _seat);
            if (j.PlayedBy(_seat)) _ui.StartAlreadySeen(_seat); // quittée pendant l'intro : elle repasse, il n'a pas encore vu son rôle
            RunBots();
            _ui.SetStatus("Partie reprise.", false);
            Refresh();
            return true;
        }

        /// <summary>« -deck-seed N » : rejouer une partie précise (tests).</summary>
        public static int? SeedFromArgs()
        {
            string[] a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-deck-seed" && int.TryParse(a[i + 1], out int s)) return s;
            return null;
        }

        private static string[] ArgList(string flag)
        {
            string[] a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == flag) return a[i + 1].Split(new[] { ',' }, System.StringSplitOptions.RemoveEmptyEntries);
            return null;
        }

        public void NewGame(int newSeed)
        {
            _ui?.ResetForNewGame();
            seed = newSeed;
            bool chosen = GameLaunch.Requested && PlayShots.DirFromArgs() == null;
            string[] table = chosen ? ArcanaAuthority.SoloTable(GameLaunch.ClassId) : ArcanaAuthority.ClassIds; // le Poisson ou le Chien prend la place du Serpent
            // Essais seulement : -deck-cartes id,id (ajoutées au jeu de départ de mon héros), -deck-cartes-seules id,id (à sa place)
            string[] testCards = ArgList("-deck-cartes-seules") ?? ArgList("-deck-cartes");
            if (testCards != null)
            {
                ArcanaAuthority.TestCards = testCards; ArcanaAuthority.TestCardsOnly = ArgList("-deck-cartes-seules") != null;
                ArcanaAuthority.TestCardsSeat = chosen ? Mathf.Max(0, System.Array.IndexOf(table, GameLaunch.ClassId)) : 0;
                Debug.Log("[ESSAI] cartes de départ du siège " + ArcanaAuthority.TestCardsSeat + (ArcanaAuthority.TestCardsOnly ? " (seules)" : " (en plus)") + " : " + string.Join(", ", testCards));
            }
            // Essais seulement : -deck-fez, mon héros porte le Fez dès le départ
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-deck-fez") >= 0)
                ArcanaAuthority.TestFezSeat = chosen ? Mathf.Max(0, System.Array.IndexOf(table, GameLaunch.ClassId)) : 0;
            // Essais seulement : -deck-possede, mon héros est le possédé (pour voir les bulles de Salem qui ne parlent qu'à lui)
            int forced = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-deck-possede") >= 0 ? (chosen ? Mathf.Max(0, System.Array.IndexOf(table, GameLaunch.ClassId)) : 0) : -1;
            // la mémoire des événements d'une partie à l'autre : pour les vraies parties seulement (une graine imposée ou des captures
            // doivent rejouer exactement la même partie)
            if (Application.isPlaying && chosen && SeedFromArgs() == null) EventMemory.Arm(); else EventMemory.Disarm();
            ArcanaAuthority.Pages = Profile.Pages;   // les Pages du Livre de ce joueur (l'essai au clic les fixe par PagesOverride)
            _authority = ArcanaAuthority.NewGame((ulong)(uint)newSeed, table, null, fullGame, forced);
            _savedSteps = -1; _saveDeleted = false;
            if (ArcanaAuthority.TestCardsUnknown.Count > 0) { Debug.LogWarning("[ESSAI] cartes inconnues : " + string.Join(", ", ArcanaAuthority.TestCardsUnknown)); ArcanaAuthority.TestCardsUnknown.Clear(); }
            ArcanaAuthority.TestCards = null; ArcanaAuthority.TestCardsSeat = -1; ArcanaAuthority.TestCardsOnly = false; ArcanaAuthority.TestFezSeat = -1;
            if (Application.isPlaying && PlayShots.DirFromArgs() == null) _authority.Lecteur.Frequency = SoundSettings.ReaderFrequency;
            _logs.Clear();
            foreach (int p in _authority.Players) _logs[p] = new List<EventLine>();
            _seat = chosen ? Mathf.Max(0, System.Array.IndexOf(table, GameLaunch.ClassId)) : 0;
            Absorb(_authority.Start());
            RunBots();
            _ui.SetStatus((ArcanaAuthority.GrandMapMode ? "Grande carte" : fullGame ? "Partie complète" : "Partie courte") + " (graine " + newSeed + ").", false);
            Refresh();
        }

        public void Submit(PlayerIntent intent) => OnIntent(intent);

        /// <summary>
        /// Tests : le geste d'un autre siège que celui qu'on regarde, sans changer d'écran. Submit fait toujours parler le siège affiché
        /// (« jamais un autre ») : un essai qui jouait la carte d'un héros loyal en regardant l'écran du révélé la jouait en fait pour le
        /// révélé, refusée (13 décembre, lot TR). Rend vrai si l'hôte l'accepte.
        /// </summary>
        public bool SubmitAs(PlayerIntent intent)
        {
            AuthorityUpdate u = _authority.Submit(intent);
            DebugLastIntent = intent.kind + " (siège " + intent.playerId + ")" + (u.Ok ? " accepté" : " refusé : " + u.Error);
            if (!u.Ok && !u.Duplicate) Debug.Log("[PARTIE] " + DebugLastIntent);
            Absorb(u);
            RunBots();
            Refresh();
            return u.Ok;
        }

        /// <summary>Tests : tout ce qu'un siège a reçu depuis le début de la partie (lignes privées comprises).</summary>
        public IReadOnlyList<EventLine> LogOf(int seat) => _logs.TryGetValue(seat, out List<EventLine> l) ? l : new List<EventLine>();

        public void SelectSeat(int seat)
        {
            _seat = seat;
            _ui.SetStatus("", false);
            Refresh();
        }

        /// <summary>Fait jouer tous les sièges par des robots jusqu'à ce que la vue du siège donné remplisse la condition (captures, tests).</summary>
        public bool AdvanceUntil(int seat, System.Func<PlayerView, bool> stop, int maxSteps = 20000)
        {
            _authority.LiveRealTime = false;   // en accéléré, les robots jouent les mini-jeux d'un coup (Update le remet)
            for (int i = 0; i < maxSteps && !Over; i++)
            {
                if (stop(_authority.ViewFor(seat))) { _seat = seat; Refresh(); return true; }
                bool acted = false;
                foreach (int p in _authority.Players)
                {
                    AuthorityUpdate u = _authority.BotStep(p);
                    if (u == null || !u.Ok) continue;
                    Absorb(u);
                    acted = true;
                    if (stop(_authority.ViewFor(seat))) { _seat = seat; Refresh(); return true; }
                }
                if (!acted) break;
            }
            _seat = seat;
            Refresh();
            return stop(_authority.ViewFor(seat));
        }

        /// <summary>Essai au rythme du jeu (SoloTest « -deck-rythme ») : un geste du robot pour mon siège seul ; les autres robots suivent le rythme (Update).</summary>
        public bool StepMine()
        {
            AuthorityUpdate u = _authority.BotStep(_seat);
            bool acted = u != null && u.Ok;
            if (acted) Absorb(u);
            RunBots();
            Refresh();
            return acted;
        }

        /// <summary>Une action de robot pour chaque siège, le mien compris (essai d'une partie seul) ; la vue reste celle de mon siège.</summary>
        public bool StepAll()
        {
            bool acted = false;
            foreach (int p in _authority.Players)
            {
                AuthorityUpdate u = _authority.BotStep(p);
                if (u == null || !u.Ok) continue;
                Absorb(u);
                acted = true;
            }
            Refresh();
            return acted;
        }

        /// <summary>Fait jouer une action au robot de ce siège, comme s'il cliquait (captures) ; rend les lignes qu'il reçoit.</summary>
        public List<EventLine> StepSeat(int seat)
        {
            _seat = seat;
            AuthorityUpdate u = _authority.BotStep(seat);
            if (u == null || !u.Ok) return null;
            Absorb(u);
            Refresh();
            return u.EventsFor.TryGetValue(seat, out List<EventLine> l) ? l : new List<EventLine>();
        }

        /// <summary>Fait jouer une fois les robots de tous les sièges sauf celui-ci (captures : les autres ont voté, pas lui).</summary>
        public List<EventLine> StepOthers(int seat)
        {
            var mine = new List<EventLine>();
            foreach (int p in _authority.Players.Where(p => p != seat))
            {
                AuthorityUpdate u = _authority.BotStep(p);
                if (u == null || !u.Ok) continue;
                Absorb(u);
                if (u.EventsFor.TryGetValue(seat, out List<EventLine> l)) mine.AddRange(l);
            }
            Refresh();
            return mine;
        }

        private void OnIntent(PlayerIntent intent)
        {
            intent.playerId = _seat; // le siège courant parle, jamais un autre
            AuthorityUpdate u = _authority.Submit(intent);
            DebugLastIntent = intent.kind + (u.Ok ? " accepté" : " refusé : " + u.Error);
            if (!u.Ok) { if (u.Duplicate) Debug.Log("[PARTIE] doublon ignoré : " + u.Error); else _ui.SetStatus(u.Error, true); }
            else _ui.SetStatus("", false);
            Absorb(u);
            RunBots();
            Refresh();
        }

        private void RunBots()
        {
            if (!botsForOtherSeats) return;
            for (int guard = 0; guard < 2000 && !Over; guard++)
            {
                bool acted = false;
                foreach (int p in _authority.Players.Where(p => p != _seat))
                {
                    // En combat, un geste à la fois (voir Update) : on voit les cartes des autres et les coups des anges.
                    if (Paced) { ScheduleBots(); return; }
                    AuthorityUpdate u = _authority.BotStep(p);
                    if (u == null || !u.Ok) continue;
                    Absorb(u);
                    acted = true;
                }
                if (!acted) break;
            }
        }

        private void Absorb(AuthorityUpdate u)
        {
            foreach (var kv in u.EventsFor) _logs[kv.Key].AddRange(kv.Value);
        }

        private void Refresh()
        {
            var info = new GreyboxUI.SeatBarInfo
            {
                LocalSeats = true, CurrentSeat = _seat, BotsOn = botsForOtherSeats,
                GameLength = ArcanaAuthority.GrandMapMode ? "Grande carte" : fullGame ? "Partie complète" : "Partie courte"
            };
            foreach (int p in _authority.Players)
            {
                PlayerView pv = _authority.ViewFor(p);
                string waiting = NeedsAction(pv) ? " •" : "";
                info.SeatLabels.Add((p + 1) + ". " + (string.IsNullOrEmpty(pv.heroName) ? pv.className : pv.heroName) + waiting);
            }
            _ui.Render(_authority.ViewFor(_seat), _logs[_seat], info);
        }

        /// <summary>Ce siège a-t-il quelque chose à faire ? (point affiché sur son bouton)</summary>
        public static bool NeedsAction(PlayerView v)
        {
            if (v.over) return false;
            if (v.hasFlow && v.flow != null)
            {
                FlowView f = v.flow;
                switch ((FlowPhase)f.phase)
                {
                    case FlowPhase.Combat:
                        if (f.combat.iAmBoss) return f.combat.announcing;
                        return !f.combat.announcing && !v.endedTurn && !v.downed;
                    case FlowPhase.Map: return f.map.myVote < 0;
                    case FlowPhase.Reward: return !f.reward.done;
                    case FlowPhase.Bag: return f.bag.mine < 0;
                    case FlowPhase.GrandMap when f.grid.ringHolder >= 0 && f.grid.ringLeft > 0: return v.playerId == f.grid.ringHolder;   // l'anneau du Diable : son porteur seul choisit
                    case FlowPhase.GrandMap:
                    case FlowPhase.Place: return v.playerId < 0 || v.playerId >= f.grid.votes.Count || f.grid.votes[v.playerId] == -2;
                    case FlowPhase.Election: { SeatV me = f.seats.Find(s => s.player == v.playerId); return me != null && !me.ready; }
                    case FlowPhase.Lantern: return f.grid.lantern >= 0;
                    case FlowPhase.MapInfo: return !f.grid.acked;
                    case FlowPhase.Event: return f.evt.stage == 1 ? f.evt.judge == v.playerId : f.evt.myVote == -2;
                    case FlowPhase.Hotel: return !f.hotel.ready;
                    case FlowPhase.Fair: return !f.fair.ready;
                    case FlowPhase.Live: return f.live.stage == 0 && !f.live.ready;
                    case FlowPhase.Tribunal: return f.tribunal.myVote == -2;
                    default: return false;
                }
            }
            switch (v.phase)
            {
                case "Combat": return !v.endedTurn && !v.downed;
                case "Reward": return v.rewardPending;
                case "PathChoice": return v.pathPending;
                case "Event": return v.eventPending;
                case "Camp": return v.campPending;
                case "Vote": return v.votePending;
                default: return false;
            }
        }
    }
}
