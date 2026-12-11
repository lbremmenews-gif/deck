using System.Collections.Generic;
using System.Linq;
using Deck.Authority;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// « Montrer une fiche » se voit (retour des bêta-testeurs relayé par Loïc le 11 décembre : « il faut une indication quand un joueur
    /// montre une fiche à un autre, on ne le sait pas sinon »). Les règles disent qui montre et à qui (ligne publique « partage »,
    /// sourceId → targetId) ; la fiche elle-même n'arrive qu'à celui qui la reçoit (ligne privée « fiche », vfx « montree »).
    ///   - Celui qui la reçoit : un billet tombe au milieu de l'écran, sous un bandeau rouge « RAT TE MONTRE UNE FICHE » : la fiche
    ///     telle qu'elle est rangée dans son carnet, un bruit de papier. Rien n'est bloqué : un clic n'importe où le referme, sinon il
    ///     s'en va seul. La pastille du carnet (barre du haut) passe au rouge et bat jusqu'à ce qu'il ouvre le tableau d'enquête.
    ///   - Celui qui la montre : le tableau d'enquête dit à qui (« Tu as montré une fiche à Rat. »).
    ///   - Les autres : une ligne « Rat montre une fiche à Hibou. », hors combat et quand aucune fenêtre n'est ouverte.
    ///     La table voit le geste, jamais la fiche (règle du 8 décembre).
    ///   - Une fiche glissée sous la porte reste sans annonce (règle du 8 décembre) : seule la pastille du carnet passe au rouge.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private RectTransform _shareLayer;
        private float _shareAt = -10f;
        private int _shareSeat = -1;
        private int _unreadSeat = -1;                // le siège dont le carnet a une fiche qu'il n'a pas encore vue
        private Image _carnetBadge;
        private TextMeshProUGUI _carnetBadgeN;
        private readonly Dictionary<int, string> _sharedTo = new Dictionary<int, string>();   // siège → à qui il a montré sa dernière fiche
        private readonly Queue<(int seat, string text, float at)> _shareNews = new Queue<(int, string, float)>();
        private const float ShareLife = 14f, ShareFade = 0.45f, ShareNewsWait = 120f;
        private const float ShareY = 520f, ShareW = 780f, ShareH = 250f, ShareBandY = 352f;

        /// <summary>Tests : billets montrés à celui qui reçoit, lignes dites à la table, ce qu'ils disaient, la pastille rouge.</summary>
        public int DebugShareTickets, DebugShareNews;
        public string DebugShareTicketHead = "", DebugShareTicketText = "", DebugShareNewsText = "", DebugShareGiverLine = "";
        public bool DebugShareTicketOpen => _shareLayer != null;
        public bool DebugCarnetUnread => _v != null && _unreadSeat == _v.playerId;
        public void DebugCloseShare() => CloseShare();
        /// <summary>Tests (partie à plusieurs sièges sur un PC) : rejoue pour le siège affiché des lignes qu'il a reçues pendant qu'on regardait un autre siège.</summary>
        public void DebugReplayShares(IReadOnlyList<EventLine> lines) => DrawShares(_v, lines);

        /// <summary>Appelé à chaque vue (RenderFlow) avec les lignes neuves.</summary>
        private void DrawShares(PlayerView v, IReadOnlyList<EventLine> newLines)
        {
            if (v == null) return;
            int me = v.playerId;
            if (_shareLayer != null && _shareSeat != me) CloseShare();   // un autre siège (essais à plusieurs sièges sur un PC)
            if (newLines == null || newLines.Count == 0) return;
            F.FlowView f = v.hasFlow ? v.flow : null;
            // les fiches montrées à moi, dans l'ordre : chacune va avec sa ligne « partage »
            var mine = new Queue<EventLine>(newLines.Where(l => l.kind == "fiche" && l.vfx == "montree" && l.targetId == me));
            foreach (EventLine l in newLines)
            {
                if (l.kind == "fiche" && l.targetId == me && (l.vfx == "montree" || l.vfx == "billet")) MarkUnread(me);
                if (l.kind != "partage") continue;
                if (l.targetId == me) ShowShareTicket(f, l.sourceId, me, mine.Count > 0 ? mine.Dequeue() : null);
                else if (l.sourceId == me) { _sharedTo[me] = l.targetId >= 0 ? SeatName(l.targetId) : "?"; Sfx.Play("feuilles", 0.6f); }
                else if (!string.IsNullOrEmpty(l.text)) _shareNews.Enqueue((me, l.text, Time.realtimeSinceStartup));
            }
        }

        /// <summary>La ligne « Tu as montré une fiche à … » du tableau d'enquête (au lieu de « Tu as déjà montré une fiche. »).</summary>
        private string ShareGiverLine(int me)
        {
            string line = _sharedTo.TryGetValue(me, out string to) ? Deck.Rules.Arcana.ArcanaCombat.Tidy("Tu as montré une fiche à " + to + ".") : "Tu as déjà montré une fiche.";
            DebugShareGiverLine = line;
            return line;
        }

        // ------------------------------------------------------------------ celui qui la reçoit

        private void ShowShareTicket(F.FlowView f, int from, int me, EventLine got)
        {
            if (_topStage == null) return;
            CloseShare();
            string who = from >= 0 ? SeatName(from) : "?";
            string head = Caps(who) + " TE MONTRE UNE FICHE";
            F.FicheV fi = SharedFiche(f, got);
            const string sub = "Rangée dans ton carnet. Un clic la referme.";

            RectTransform layer = UiKit.Rect("Fiche montrée", _topStage);
            layer.anchorMin = layer.anchorMax = new Vector2(0f, 1f);
            layer.pivot = new Vector2(0f, 1f);
            layer.sizeDelta = new Vector2(StageW, StageH);
            layer.anchoredPosition = Vector2.zero;
            _shareLayer = layer; _shareSeat = me; _shareAt = Time.realtimeSinceStartup;
            var cg = layer.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0f;

            // un voile léger : le billet se détache, le reste de l'écran reste lisible et cliquable
            Image veil = GridBox(layer, new Color(0.114f, 0.102f, 0.137f, 0.34f), "Voile");
            PlaceTL(veil.rectTransform, -400f, -400f, StageW + 800f, StageH + 800f);

            // ce qui tombe : le bandeau rouge et le billet, ensemble
            RectTransform drop = UiKit.Rect("Billet qui tombe", layer);
            drop.anchorMin = drop.anchorMax = new Vector2(0f, 1f);
            drop.pivot = new Vector2(0f, 1f);
            drop.sizeDelta = new Vector2(StageW, StageH);
            drop.anchoredPosition = Vector2.zero;

            Image band = GridBox(drop, UiKit.Red, "Bandeau");
            Place(band.rectTransform, 960f, ShareBandY, ShareW + 40f, 62f);
            TextMeshProUGUI ht = Txt(band.rectTransform, head, 30, UiKit.Cream, true, TextAlignmentOptions.Center, 4);
            ht.textWrappingMode = TextWrappingModes.NoWrap;
            ht.enableAutoSizing = true; ht.fontSizeMin = 18; ht.fontSizeMax = 30;
            ht.margin = Vector4.zero;
            Local(ht.rectTransform, 0f, 0f, ShareW, 50f);

            RectTransform ticket = fi != null
                ? FicheTicket(drop, fi, sub, 960f, ShareY, ShareW, ShareH, -0.8f, CloseShare)
                : Ticket(drop, "Une fiche", got != null ? got.text : "", sub, 960f, ShareY, ShareW, ShareH, -0.8f, CloseShare);
            ticket.name = "Fiche montrée (billet)";

            DebugShareTickets++;
            DebugShareTicketHead = head;
            DebugShareTicketText = fi != null ? fi.text : got != null ? got.text : "";
            MarkUnread(me);
            Sfx.Play("feuilles", 0.9f);
            Sfx.Play("indice", 0.7f, 1f, 0.25f);

            float start = _shareAt;
            _fezAnim.Add(_ =>
            {
                if (layer == null || _shareLayer != layer) { if (layer != null) Destroy(layer.gameObject); return false; }
                float t = Time.realtimeSinceStartup - start;
                if (t >= ShareLife + ShareFade) { CloseShare(); return false; }
                cg.alpha = t < ShareLife ? Mathf.Clamp01(t / 0.2f) : Mathf.Clamp01(1f - (t - ShareLife) / ShareFade);
                // il tombe d'en haut, rebondit à peine, puis ne bouge plus
                float k = Mathf.Clamp01(t / 0.42f);
                float fall = 1f - Mathf.Pow(1f - k, 3f);
                float bounce = k >= 1f ? Mathf.Sin(Mathf.Clamp01((t - 0.42f) / 0.3f) * Mathf.PI) * 10f : 0f;
                drop.anchoredPosition = new Vector2(0f, (1f - fall) * 320f + bounce);
                return true;
            });
        }

        /// <summary>La fiche reçue telle que mon carnet la range : celle dont le texte est dans la ligne, la plus récente.</summary>
        private static F.FicheV SharedFiche(F.FlowView f, EventLine got)
        {
            if (f == null || f.fiches == null || f.fiches.Count == 0) return null;
            IEnumerable<F.FicheV> shown = f.fiches.Where(x => x.from >= 0);
            if (got != null && !string.IsNullOrEmpty(got.text))
            {
                F.FicheV same = shown.Where(x => !string.IsNullOrEmpty(x.text) && got.text.Contains(x.text)).OrderBy(x => x.index).LastOrDefault();
                if (same != null) return same;
            }
            return shown.OrderBy(x => x.index).LastOrDefault();
        }

        private void CloseShare()
        {
            if (_shareLayer != null) Destroy(_shareLayer.gameObject);
            _shareLayer = null;
        }

        // ------------------------------------------------------------------ la pastille du carnet

        private void MarkUnread(int seat)
        {
            _unreadSeat = seat;
            PaintCarnetBadge();
        }

        /// <summary>Ouvrir le tableau d'enquête : la fiche est vue, la pastille redevient dorée et le billet se range.</summary>
        private void MarkCarnetRead()
        {
            if (_v != null && _unreadSeat == _v.playerId) _unreadSeat = -1;
            CloseShare();
            PaintCarnetBadge();
        }

        /// <summary>Retenue par CarnetIcon à chaque dessin de la barre du haut.</summary>
        private void KeepCarnetBadge(Image badge, TextMeshProUGUI n)
        {
            _carnetBadge = badge; _carnetBadgeN = n;
            PaintCarnetBadge();
        }

        private void PaintCarnetBadge()
        {
            if (_carnetBadge == null) return;
            bool red = DebugCarnetUnread;
            _carnetBadge.color = red ? UiKit.Red : TopGold;
            if (_carnetBadgeN != null) _carnetBadgeN.color = red ? UiKit.Cream : UiKit.Ink;
            if (!red) _carnetBadge.rectTransform.localScale = Vector3.one;
        }

        // ------------------------------------------------------------------ à chaque image

        private void TickShares()
        {
            float now = Time.realtimeSinceStartup;
            // la pastille rouge bat doucement tant que la fiche n'est pas vue
            if (_carnetBadge != null && DebugCarnetUnread)
            {
                float s = 1f + 0.14f * Mathf.Max(0f, Mathf.Sin(now * 5f));
                _carnetBadge.rectTransform.localScale = new Vector3(s, s, 1f);
            }
            // un clic n'importe où referme le billet (le clic sert aussi à ce qu'il visait dessous)
            if (_shareLayer != null && now - _shareAt > 0.5f)
            {
                var mouse = UnityEngine.InputSystem.Mouse.current;
                if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)) CloseShare();
            }
            // ce que la table voit : une ligne à la fois, hors combat, quand rien d'autre n'est ouvert
            while (_shareNews.Count > 0 && (now - _shareNews.Peek().at > ShareNewsWait || _v == null || _shareNews.Peek().seat != _v.playerId)) _shareNews.Dequeue();
            if (_shareNews.Count == 0 || _v == null || _v.phase == "Combat") return;
            if (_popupOpen || _shareLayer != null || NoticeOpen || _whisperRt != null || Narrator.Showing) return;
            string text = _shareNews.Dequeue().text;
            DebugShareNews++;
            DebugShareNewsText = text;
            ShowWhisper(text);
        }
    }
}
