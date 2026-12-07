using System.Collections.Generic;
using System.Linq;
using Deck.Authority;
using UnityEngine;

namespace Deck.UI
{
    /// <summary>
    /// Mode test local : un seul PC tient les 4 sièges. L'autorité tourne ici, et l'écran n'affiche
    /// que la vue et le journal du siège courant, exactement comme le verrait ce joueur en réseau.
    /// « Robots : oui » fait jouer les autres sièges automatiquement (avec leur seule vue).
    /// </summary>
    public sealed class LocalGameController : MonoBehaviour
    {
        public Camera uiCamera;
        public GreyboxArt art;
        public bool botsForOtherSeats;
        public int seed;

        private GameAuthority _authority;
        private readonly Dictionary<int, List<EventLine>> _logs = new Dictionary<int, List<EventLine>>();
        private readonly Dictionary<int, ViewBot> _bots = new Dictionary<int, ViewBot>();
        private GreyboxUI _ui;
        private int _seat;

        public GameAuthority Authority => _authority;
        public int Seat => _seat;
        public GreyboxUI Ui => _ui;

        private void Start()
        {
            string shots = PlayShots.DirFromArgs();
            if (shots != null) seed = 7;
            if (_ui == null) Init();
            if (shots != null) gameObject.AddComponent<PlayShots>().Run(this, shots);
        }

        /// <summary>Construit l'interface et lance une partie (appelable hors Play pour les captures).</summary>
        public void Init()
        {
            _ui = gameObject.GetComponent<GreyboxUI>() ?? gameObject.AddComponent<GreyboxUI>();
            _ui.Build(uiCamera, art != null ? art : GetComponent<GreyboxArt>());
            _ui.IntentChosen += OnIntent;
            _ui.SeatChosen += SelectSeat;
            _ui.NewGameRequested += () => NewGame(seed + 1);
            _ui.BotsToggled += () => { botsForOtherSeats = !botsForOtherSeats; RunBots(); Refresh(); };
            NewGame(seed != 0 ? seed : System.Environment.TickCount);
        }

        public void NewGame(int newSeed)
        {
            _ui?.ResetForNewGame();
            seed = newSeed;
            _authority = GameAuthority.NewPrototype((ulong)(uint)newSeed, GameAuthority.ClassIds);
            _logs.Clear();
            _bots.Clear();
            foreach (int p in _authority.Players)
            {
                _logs[p] = new List<EventLine>();
                _bots[p] = new ViewBot(newSeed * 31 + p);
            }
            _seat = 0;
            Absorb(_authority.Start());
            RunBots();
            _ui.SetStatus("Nouvelle partie (graine " + newSeed + ").", false);
            Refresh();
        }

        public void Submit(PlayerIntent intent) => OnIntent(intent);

        public void SelectSeat(int seat)
        {
            _seat = seat;
            _ui.SetStatus("", false);
            Refresh();
        }

        /// <summary>Fait jouer tous les sièges par des robots jusqu'à ce que la vue du siège donné remplisse la condition (captures, tests).</summary>
        public bool AdvanceUntil(int seat, System.Func<PlayerView, bool> stop, int maxSteps = 5000)
        {
            for (int i = 0; i < maxSteps && !_authority.Game.Run.Over; i++)
            {
                if (stop(_authority.ViewFor(seat))) { _seat = seat; Refresh(); return true; }
                bool acted = false;
                foreach (int p in _authority.Players)
                {
                    PlayerIntent intent = _bots[p].Next(_authority.ViewFor(p));
                    if (intent == null) continue;
                    AuthorityUpdate u = _authority.Submit(intent);
                    if (!u.Ok && intent.Kind == IntentKind.PlayCard) u = _authority.Submit(PlayerIntent.Of(p, IntentKind.EndTurn));
                    if (!u.Ok) continue;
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

        private void OnIntent(PlayerIntent intent)
        {
            intent.playerId = _seat; // le siège courant parle, jamais un autre
            AuthorityUpdate u = _authority.Submit(intent);
            if (!u.Ok) _ui.SetStatus(u.Error, true);
            else _ui.SetStatus("", false);
            Absorb(u);
            RunBots();
            Refresh();
        }

        private void RunBots()
        {
            if (!botsForOtherSeats) return;
            for (int guard = 0; guard < 500 && !_authority.Game.Run.Over; guard++)
            {
                bool acted = false;
                foreach (int p in _authority.Players.Where(p => p != _seat))
                {
                    PlayerIntent intent = _bots[p].Next(_authority.ViewFor(p));
                    if (intent == null) continue;
                    AuthorityUpdate u = _authority.Submit(intent);
                    if (!u.Ok && intent.Kind == IntentKind.PlayCard) u = _authority.Submit(PlayerIntent.Of(p, IntentKind.EndTurn));
                    if (!u.Ok) continue;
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
            var info = new GreyboxUI.SeatBarInfo { LocalSeats = true, CurrentSeat = _seat, BotsOn = botsForOtherSeats };
            foreach (int p in _authority.Players)
            {
                PlayerView pv = _authority.ViewFor(p);
                string waiting = NeedsAction(pv) ? " •" : "";
                info.SeatLabels.Add((p + 1) + ". " + pv.className + waiting);
            }
            _ui.Render(_authority.ViewFor(_seat), _logs[_seat], info);
        }

        /// <summary>Ce siège a-t-il quelque chose à faire ? (point affiché sur son bouton)</summary>
        public static bool NeedsAction(PlayerView v)
        {
            if (v.over) return false;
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
