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
    public sealed class GreyboxUI : MonoBehaviour
    {
        public event Action<PlayerIntent> IntentChosen;
        public event Action<int> SeatChosen;
        public event Action NewGameRequested;
        public event Action BotsToggled;

        private RectTransform _seatBar, _state, _actions, _logBox;
        private TextMeshProUGUI _title, _status, _stateText, _logText;

        private PlayerView _view;
        private IReadOnlyList<EventLine> _log = Array.Empty<EventLine>();
        private SeatBarInfo _seats;

        // Sélection en cours (carte puis cible, pouvoir puis cibles, butin puis carte remplacée, forge puis carte).
        private CardView _pendingCard;
        private int _pendingPower = -1, _pendingPowerTarget = -1;
        private string _pendingOffer;
        private bool _pendingForge;

        public sealed class SeatBarInfo
        {
            public bool LocalSeats;          // mode test local : on peut changer de siège
            public int CurrentSeat;
            public List<string> SeatLabels = new List<string>();
            public bool BotsOn;
            public string Subtitle = "";
        }

        public void Build(Camera cam)
        {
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
            canvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            Transform root = canvasGo.transform;

            RectTransform bg = UiKit.Panel("Fond", root, new Color(0.11f, 0.10f, 0.12f));
            UiKit.Stretch(bg);

            // Barre du haut : titre, sièges, statut.
            RectTransform top = UiKit.Panel("Barre du haut", root, UiKit.PanelColor);
            UiKit.Anchor(top, new Vector2(0, 1), new Vector2(1, 1), new Vector2(12, -96), new Vector2(-12, -12));
            UiKit.Row(top, 10, 10);
            _title = UiKit.Text(top, "MELCHISEDEC  ·  greybox", 28, UiKit.Paper, FontStyles.Bold);
            _title.alignment = TextAlignmentOptions.MidlineLeft;
            _title.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredWidth = 470;
            _seatBar = UiKit.Rect("Sièges", top);
            UiKit.Row(_seatBar, 8);
            _seatBar.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1;
            _status = UiKit.Text(top, "", 20, UiKit.ButtonSelected);
            _status.alignment = TextAlignmentOptions.MidlineRight;
            _status.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredWidth = 520;

            // Colonne gauche : état public.
            _state = UiKit.Panel("État", root, UiKit.PanelColor);
            UiKit.Anchor(_state, new Vector2(0, 0), new Vector2(0, 1), new Vector2(12, 12), new Vector2(560, -108));
            UiKit.Column(_state, 6, 16);
            _stateText = UiKit.Text(_state, "", 21);

            // Centre : actions du siège.
            _actions = UiKit.Panel("Actions", root, UiKit.PanelColor);
            UiKit.Anchor(_actions, new Vector2(0, 0), new Vector2(1, 1), new Vector2(572, 12), new Vector2(-572, -108));
            UiKit.Column(_actions, 10, 18);

            // Droite : journal.
            _logBox = UiKit.Panel("Journal", root, UiKit.PanelColor);
            UiKit.Anchor(_logBox, new Vector2(1, 0), new Vector2(1, 1), new Vector2(-560, 12), new Vector2(-12, -108));
            UiKit.Column(_logBox, 6, 16);
            UiKit.Text(_logBox, "<b>Journal</b>  <size=16><color=#b3a999>(ce que ce siège a le droit de voir)</color></size>", 22);
            _logText = UiKit.Text(_logBox, "", 18, UiKit.Paper);
            _logText.overflowMode = TextOverflowModes.Truncate;
            _logText.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleHeight = 1;
        }

        public void SetStatus(string text, bool error)
        {
            if (_status == null) return;
            _status.text = text ?? "";
            _status.color = error ? new Color(1f, 0.55f, 0.45f) : UiKit.ButtonSelected;
        }

        public void Render(PlayerView view, IReadOnlyList<EventLine> log, SeatBarInfo seats)
        {
            bool seatChanged = _view == null || view == null || _view.playerId != view.playerId || _view.phase != view.phase;
            _view = view;
            _log = log ?? Array.Empty<EventLine>();
            _seats = seats ?? new SeatBarInfo();
            if (seatChanged) ClearSelection();
            Redraw();
        }

        private void ClearSelection()
        {
            _pendingCard = null;
            _pendingPower = -1;
            _pendingPowerTarget = -1;
            _pendingOffer = null;
            _pendingForge = false;
        }

        private void Redraw()
        {
            DrawSeats();
            DrawState();
            DrawActions();
            DrawLog();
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
            PlayerView v = _view;
            if (v == null) { _stateText.text = "En attente de l'hôte…"; return; }
            var sb = new StringBuilder();
            sb.Append("<size=26><b>").Append(v.className).Append("</b></size>");
            if (v.isTraitor) sb.Append("  <color=#e0574a><b>TRAÎTRE</b></color>");
            if (v.repenti) sb.Append("  <color=#9fd3a0>repenti</color>");
            sb.Append("\n<color=#b3a999>Chapitre ").Append(v.chapter).Append(v.chapterName.Length > 0 ? " · " + v.chapterName : "")
              .Append("\nPhase : ").Append(v.phaseLabel).Append(v.round > 0 && v.phase == "Combat" ? " · tour " + v.round : "")
              .Append("\nCorruption : ").Append(v.corruption).Append(" / ").Append(v.corruptionThreshold).Append("</color>\n");
            if (v.phase != "Combat") sb.Append("PV : ").Append(v.hp).Append(" / ").Append(v.maxHp).Append('\n');
            if (v.over) sb.Append("\n<size=28><b>").Append(v.winner).Append("</b></size>\n");

            if (v.phase == "Combat")
            {
                sb.Append("\n<b>Héros</b>\n");
                foreach (UnitView h in v.heroes) sb.Append(UnitLine(h, h.playerId == v.playerId)).Append('\n');
                if (v.creatures.Count > 0)
                {
                    sb.Append("\n<b>Créatures</b>\n");
                    foreach (UnitView c in v.creatures) sb.Append(UnitLine(c, false)).Append(" <color=#b3a999>(").Append(c.owner).Append(")</color>\n");
                }
                sb.Append("\n<b>Monstres</b>\n");
                foreach (UnitView m in v.monsters)
                {
                    sb.Append(UnitLine(m, false)).Append('\n');
                    if (m.intent.Length > 0) sb.Append("   <color=#e8b04a><size=18>→ ").Append(m.intent).Append("</size></color>\n");
                }
            }
            _stateText.text = sb.ToString();
        }

        private static string UnitLine(UnitView u, bool me)
        {
            var sb = new StringBuilder();
            sb.Append(me ? "<color=#f0c060>► " : "• ").Append(u.name).Append(me ? "</color>" : "");
            sb.Append("  ").Append(u.alive ? u.hp + "/" + u.maxHp + " PV" : "<color=#e0574a>à terre</color>");
            if (u.block > 0) sb.Append("  🛡").Append(u.block);
            if (u.marks > 0) sb.Append("  marques ").Append(u.marks);
            if (u.taunting) sb.Append("  <i>provoque</i>");
            if (u.playerId >= 0 && u.endedTurn && u.alive) sb.Append("  <color=#b3a999>(a fini)</color>");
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
                case "RoundStarted": case "ChapterStarted": return "<b><color=#f0c060>" + t + "</color></b>";
                case "RoleRevealed": case "ObjectiveAssigned": case "ObjectiveCompleted": case "Sabotage": return "<color=#e0574a>" + t + "</color>";
                case "Clue": return "<color=#9fd3a0>" + t + "</color>";
                case "IntentSet": return "<color=#b3a999>" + t + "</color>";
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
            Header("Ta main  <size=20><color=#b3a999>· énergie " + v.energy + "</color></size>");
            if (v.endedTurn) Note("Tour fini. En attente des autres joueurs…");

            if (_pendingCard != null) { DrawTargets(v, "Cible pour " + _pendingCard.name, _pendingCard.validTargets, id => Send(PlayerIntent.Of(p, IntentKind.PlayCard, _pendingCard.instanceId, id))); return; }
            if (_pendingPower >= 0) { DrawPowerTargets(v, p); return; }

            foreach (CardView c in v.hand)
            {
                CardView card = c;
                string label = "<b>" + c.name + "</b> (" + c.cost + ")  <size=17>" + c.text + "</size>";
                UiKit.Button(_actions, label, () =>
                {
                    if (card.validTargets.Count > 0 && (card.targetKind == 1 || card.targetKind == 2)) { _pendingCard = card; Redraw(); }
                    else Send(PlayerIntent.Of(p, IntentKind.PlayCard, card.instanceId, -1));
                }, c.playable, false, 62);
            }
            UiKit.Button(_actions, "Fin du tour", () => Send(PlayerIntent.Of(p, IntentKind.EndTurn)), !v.endedTurn, false, 56);

            if (v.isTraitor)
            {
                UiKit.Text(_actions, "<color=#e0574a><b>Pouvoirs maudits</b></color>  <size=18>charges : " + v.traitorCharges + (v.canUsePower ? "" : " · indisponible ce tour") + "</size>", 22);
                foreach (OptionView o in v.powers)
                {
                    OptionView power = o;
                    UiKit.Button(_actions, o.label + "  <size=17>— " + o.text + "</size>", () => { _pendingPower = power.index; _pendingPowerTarget = -1; Redraw(); }, o.allowed, false, 50);
                }
            }
        }

        private void DrawPowerTargets(PlayerView v, int p)
        {
            var heroes = v.heroes.Where(h => h.alive).Select(h => h.id).ToList();
            if (_pendingPowerTarget < 0)
            {
                DrawTargets(v, "Héros visé par " + v.powers.First(o => o.index == _pendingPower).label, heroes, id =>
                {
                    if (_pendingPower == 0) { _pendingPowerTarget = id; Redraw(); } // Murmure : il faut aussi un monstre
                    else Send(PlayerIntent.Of(p, IntentKind.UsePower, _pendingPower, id));
                });
                return;
            }
            DrawTargets(v, "Monstre dont l'attaque est détournée", v.monsters.Select(m => m.id).ToList(),
                id => Send(PlayerIntent.Of(p, IntentKind.UsePower, _pendingPower, _pendingPowerTarget, id)));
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
