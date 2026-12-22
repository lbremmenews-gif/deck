using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// Les cartes améliorées d'office (Loïc, 22 décembre, devant la nuée : « ça serait bien qu'on voie quelles cartes sont améliorées »).
    /// Une colonne par joueur : son signe, son nom, la vraie carte. Elle arrive telle qu'elle était, l'éclat d'amélioration de l'hôtel passe,
    /// et elle devient sa version améliorée, avec les chiffres grossis en vert et ce qu'elle gagne écrit dessous.
    /// Une carte de départ laissée dans la nuée reste pâle. Même écran pour le Trésor, le Sacre et le Bras droit.
    /// </summary>
    public sealed partial class CombatScreen
    {
        /// <summary>Tests : le nombre de cartes montrées par le dernier avis de ce genre.</summary>
        public int DebugChanges;

        // ------------------------------------------------------------------ les messages « cartes améliorées »

        /// <summary>Les règles gardent les derniers messages (FlowView.upgrades) ; chacun s'ouvre une fois, l'un après l'autre, après le compte rendu.</summary>
        private const int UpgradeIds = 1000000;
        private readonly Dictionary<int, int> _upgradeSeen = new Dictionary<int, int>();
        private float _upgradeClear = -1f;
        /// <summary>Un essai « -deck-… » n'ouvre pas ces messages tout seul (ils couvriraient l'écran qu'il clique) ; UpgradesForce les ouvre.</summary>
        public static bool UpgradesForce;
        /// <summary>Tests : le titre du message « cartes améliorées » ouvert, vide sinon.</summary>
        public string DebugUpgradeTitle => _noticeShownId >= UpgradeIds ? _upgradeTitle : "";
        private string _upgradeTitle = "";
        /// <summary>Tests : un avis ou un message est ouvert ; DebugReadNotice le lit, lui seul, comme un clic sur « suite ».</summary>
        public bool DebugNoticeOpen => _noticeShownId >= 0 && NoticeOpen;
        public void DebugReadNotice()
        {
            if (_v == null || _noticeShownId < 0) return;
            if (_noticeShownId >= UpgradeIds) _upgradeSeen[_v.playerId] = _noticeShownId - UpgradeIds; else _noticeSeen[_v.playerId] = _noticeShownId;
            ClearNotice();
        }

        private static int LastUpgrade(F.FlowView f) => f != null && f.upgrades != null && f.upgrades.Count > 0 ? f.upgrades[f.upgrades.Count - 1].id : 0;

        /// <summary>À chaque image : dès que plus rien ne couvre l'écran depuis un petit moment, le message suivant s'ouvre.</summary>
        private void TickUpgrades(float now)
        {
            if (_v == null || !_v.hasFlow || _v.flow == null || (TestArgs && !UpgradesForce)) return;
            F.FlowView f = _v.flow;
            int seat = _v.playerId;
            // première vue de ce joueur (une partie reprise, un retour après coupure) : les anciens messages ne se rejouent pas
            if (!_upgradeSeen.TryGetValue(seat, out int seen)) { _upgradeSeen[seat] = LastUpgrade(f); return; }
            if (LastUpgrade(f) < seen) { _upgradeSeen[seat] = LastUpgrade(f); return; }   // nouvelle partie : les numéros repartent de zéro
            if (LastUpgrade(f) == seen) return;
            if (_v.over || _v.phase == "Combat" || ArrivalWaits(now) || DebugAbductionOpen || DebugSilencePopup) { _upgradeClear = -1f; return; }
            if (_upgradeClear < 0f || _upgradeClear > now) { _upgradeClear = now; return; }
            if (now - _upgradeClear < 0.35f) return;
            F.NoticeV next = f.upgrades.FirstOrDefault(n => n.id > seen);
            if (next == null) return;
            _upgradeClear = -1f;
            var shown = new F.NoticeV { id = UpgradeIds + next.id, title = next.title, place = next.place, sub = next.sub, changes = next.changes };
            ClearNotice();
            _noticeFlow = f;
            if (!DrawDeckChanges(seat, shown)) { _upgradeSeen[seat] = next.id; return; }
            _noticeShownId = shown.id;
            _noticeShownSeat = seat;
            _upgradeTitle = next.title;
            if (!TestArgs) Sfx.Play("feuilles", 0.6f);
        }

        /// <summary>L'avis avec les cartes qui viennent de changer ; faux s'il n'en a pas.</summary>
        private bool DrawDeckChanges(int seat, F.NoticeV n)
        {
            DebugChanges = 0;
            if (n == null || n.changes == null || n.changes.Count == 0) return false;
            List<F.DeckChangeV> all = n.changes.Take(8).ToList();
            // un seul joueur (le Sacre) : ses cartes côte à côte ; sinon une colonne par joueur, ses cartes l'une sous l'autre
            List<List<F.DeckChangeV>> cols = all.Select(c => c.player).Distinct().Count() == 1
                ? all.Select(c => new List<F.DeckChangeV> { c }).ToList()
                : all.GroupBy(c => c.player).Select(g => g.Take(2).ToList()).ToList();
            bool two = cols.Any(c => c.Count > 1);

            string place = MapScenes.TryGetValue(n.title ?? "", out string id) ? id : n.place ?? "";
            ChangesBack(place);
            DebugNoticeSceneId = place;
            NoticeRibbon(n.title, two ? 78f : 150f);
            TextMeshProUGUI sub = Txt(_noticeLayer, KeepTogether(n.sub ?? ""), two ? 23 : 27, UiKit.Cream, false, TextAlignmentOptions.Center);
            sub.textWrappingMode = TextWrappingModes.Normal;
            sub.enableAutoSizing = true; sub.fontSizeMin = 18; sub.fontSizeMax = two ? 23 : 27;
            Place(sub.rectTransform, 960, two ? 146f : 232f, 1500, two ? 36f : 40f);

            const float pitch = 400f;
            float cw = two ? 200f : 290f, ch = cw * FaceH / FaceW;
            float first = two ? 225f + ch * 0.5f : 345f + ch * 0.5f, gainH = two ? 50f : 70f, step = ch + gainH + 32f;
            int turn = 0;
            for (int k = 0; k < cols.Count; k++)
            {
                float cx = 960f + (k - (cols.Count - 1) * 0.5f) * pitch;
                ChangeOwner(cols[k][0].player, seat, cx, two ? 194f : 308f);
                for (int r = 0; r < cols[k].Count; r++)
                    DrawChange(cols[k][r], cx, first + r * step, cw, gainH, two ? 20f : 26f, 0.9f + 0.35f * turn++);
            }
            DebugChanges = all.Count(c => !string.IsNullOrEmpty(c.card.id));
            float rows = two ? 2f : 1f, wide = cols.Count * pitch;
            DebugNoticeSheet = new Rect(960f - wide * 0.5f, first - ch * 0.5f, wide, rows * step);
            NoticeSuite(seat, n.id);
            return true;
        }

        /// <summary>Le lieu derrière les cartes : sa moitié gauche seulement (à droite, le décor porte la feuille à écrire), agrandie et assombrie.</summary>
        private void ChangesBack(string place)
        {
            Image veil = Img(_noticeLayer, "__aucun", "Voile"); veil.sprite = null;
            veil.color = ReportNight; // opaque : rien de l'écran du dessous ne se lit ni ne se clique
            PlaceTL(veil.rectTransform, -400, -400, StageW + 800, StageH + 800);
            veil.raycastTarget = true;
            SceneSpec s = place.Length > 0 ? SceneOf(place) : null;
            if (s != null && SceneBack(_noticeLayer, s.Info))
            {
                var back = _noticeLayer.GetChild(_noticeLayer.childCount - 1).GetComponent<RawImage>();
                // un lieu qui n'a que son décor de vote porte l'enseigne en haut (jusqu'à y 336) : le cadre descend dessous
                if (back != null) back.uvRect = string.IsNullOrEmpty(s.decorInfo) && s.objets.Length > 0 ? new Rect(0f, 0.22f, 0.43f, 0.43f) : new Rect(0f, 0.34f, 0.43f, 0.43f);
                Image dark = Img(_noticeLayer, "__aucun", "Pénombre"); dark.sprite = null;
                dark.color = new Color(0.07f, 0.05f, 0.09f, 0.92f);
                PlaceTL(dark.rectTransform, 0, 0, StageW, StageH);
            }
            Image glow = Img(_noticeLayer, "scene_halo_or", "Lueur");
            if (glow.sprite == null) glow.enabled = false;
            glow.color = new Color(1f, 0.86f, 0.6f, 0.26f);
            Place(glow.rectTransform, 960, 540, 1900, 1100);
        }

        /// <summary>Au-dessus de la carte : le signe et le nom du héros ; « toi » pour le joueur qui regarde.</summary>
        private void ChangeOwner(int player, int seat, float cx, float cy)
        {
            F.SeatV who = _noticeFlow != null && _noticeFlow.seats != null ? _noticeFlow.seats.FirstOrDefault(s => s.player == player) : null;
            if (who == null) return;
            bool me = player == seat;
            TextMeshProUGUI t = Txt(_noticeLayer, me ? who.name + " (toi)" : who.name, 24, me ? TopGold : UiKit.Cream, true, TextAlignmentOptions.Center, 2);
            t.enableAutoSizing = true; t.fontSizeMin = 16; t.fontSizeMax = 24;
            float w = Mathf.Min(280f, t.GetPreferredValues(t.text, 600f, 40f).x + 6f);
            Place(t.rectTransform, cx + 24f, cy, w, 40);
            Image sg = Img(_noticeLayer, "signe_" + who.classId, "Signe " + who.classId);
            if (sg.sprite == null) sg.enabled = false;
            Place(sg.rectTransform, cx + 24f - w * 0.5f - 30f, cy, 46, 46);
        }

        private void DrawChange(F.DeckChangeV c, float cx, float cy, float cw, float gainH, float ink, float at)
        {
            float ch = cw * FaceH / FaceW, gy = cy + ch * 0.5f + 12f + gainH * 0.5f, gw = Mathf.Min(360f, cw + 110f);
            if (string.IsNullOrEmpty(c.card.id))
            {
                // rien à améliorer, rien à laisser : le héros, et c'est tout
                BigCard(_noticeLayer, FlipNamed(ClassOf(_noticeFlow, c.player)), Deck.Vfx.CardFlipbook.Columns, Deck.Vfx.CardFlipbook.Rows, 12, 12f, cx, cy, cw, cw * ReportCardH / ReportCardW, 0f);
                ChangeWord("Son jeu ne change pas.", cx, gy, gw, gainH, ink, UiKit.Ink);
                return;
            }
            if (c.gone)
            {
                RectTransform left = ChangeFace(c.card, false, cx, cy, cw);
                left.gameObject.AddComponent<CanvasGroup>().alpha = 0.6f;
                ChangeWord("Laissée dans la nuée.", cx, gy, gw, gainH, ink, UiKit.Ink);
                return;
            }
            if (c.gained)
            {
                // une carte arrivée d'office dans le jeu (l'Enlèvement) : telle quelle
                ChangeFace(c.card, false, cx, cy, cw);
                ChangeWord(c.card.kind == "malediction" ? "Une carte morte." : "Nouvelle carte.", cx, gy, gw, gainH, ink, UiKit.Ink);
                return;
            }
            RectTransform after = ChangeFace(c.card, true, cx, cy, cw);
            RectTransform gain = ChangeWord(GainWords(c.card.upGain), cx, gy, gw, gainH, ink, UiKit.Hex(0x7d5408));
            if (ChangeTurn.Still) return; // essais : la carte améliorée tout de suite
            RectTransform before = ChangeFace(c.card, false, cx, cy, cw);
            Texture2D sheet = EclatSheet("amelioration");
            if (sheet != null) SheetOnCard(after, cw / FaceW, sheet, Color.white, 1f, Now + at, "Éclat amélioration");
            ChangeTurn.Add(after, before, gain, at + EclatImpact / EclatFps);
        }

        /// <summary>« 8 au lieu de 6, 10 au lieu de 7. » : deux gains, deux lignes.</summary>
        private static string GainWords(string gain)
        {
            if (string.IsNullOrEmpty(gain)) return "Améliorée.";
            return gain.Count(k => k == ',') == 1 ? gain.Replace(", ", ",\n") : gain;
        }

        /// <summary>La vraie carte, avant ou après ; après, ce qui a grossi est écrit en vert (l'encre des cartes qui ont gagné quelque chose).</summary>
        private RectTransform ChangeFace(F.CardV c, bool upgraded, float cx, float cy, float w)
        {
            var meta = new F.CardV { id = c.id, name = c.name, rarity = c.rarity, breakIn = c.breakIn, uses = c.uses, up = upgraded, textBase = upgraded ? c.text : "" };
            RectTransform face = BuildFace(_noticeLayer, (upgraded ? "Après " : "Avant ") + c.name, c.classId, FlowType(c.kind), c.glyph,
                upgraded ? c.upName : c.name, upgraded ? c.upText : c.text, upgraded ? c.upCost : c.cost, out _, out _, out TextMeshProUGUI cost, c.id, meta);
            Place(face, cx, cy, FaceW, FaceH);
            face.localScale = new Vector3(w / FaceW, w / FaceW, 1f);
            if (upgraded && c.upCost < c.cost) cost.color = CostDown;
            return face;
        }

        private RectTransform ChangeWord(string text, float cx, float cy, float w, float h, float size, Color ink)
        {
            RectTransform paper = Ticket(_noticeLayer, "", "", "", cx, cy, w, h, 0f, null);
            paper.name = "Gain";
            TextMeshProUGUI t = Txt(paper, KeepTogether(text), size, ink, true, TextAlignmentOptions.Center);
            t.textWrappingMode = TextWrappingModes.Normal;
            t.enableAutoSizing = true; t.fontSizeMin = 15; t.fontSizeMax = size;
            Local(t.rectTransform, 0, 0, w - 36f, h - 12f);
            return paper;
        }
    }

    /// <summary>La carte devient sa version améliorée : l'ancienne s'en va à l'impact de l'éclat, et ce qu'elle gagne s'écrit dessous.</summary>
    public sealed class ChangeTurn : MonoBehaviour
    {
        public static readonly bool Still = Environment.GetCommandLineArgs().Any(a => a.StartsWith("-deck-", StringComparison.Ordinal));
        private RectTransform _before, _gain;
        private float _at;

        public static void Add(RectTransform after, RectTransform before, RectTransform gain, float delay)
        {
            var d = after.gameObject.AddComponent<ChangeTurn>();
            d._before = before; d._gain = gain; d._at = Time.unscaledTime + delay;
            gain.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (Time.unscaledTime < _at) return;
            if (_before != null) Destroy(_before.gameObject);
            if (_gain != null) _gain.gameObject.SetActive(true);
            Sfx.Play("marteau", 0.45f);
            enabled = false;
        }
    }
}
