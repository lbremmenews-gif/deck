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
    /// Le trophée de la Révélation (demande de Loïc du 11 décembre : « quand le traître qui se dévoile perd, il faut que les gentils
    /// aient un gros bonus, une relique très rare, spéciale, qu'on ne peut avoir que de cette manière »). Les règles envoient une ligne
    /// « trophee » (card = identifiant de la relique, source = siège du vaincu, amount = nombre de vainqueurs) à la fin d'une Révélation
    /// perdue par le possédé. L'écran en fait un moment de gloire de six secondes, par-dessus tout : la nuit, des rayons d'or, la relique
    /// en grand, son nom, ce qu'elle fait, sur qui elle a été gagnée, puis un petit exemplaire part vers chacun des vainqueurs.
    /// Un clic la passe. Ensuite, une chose à la fois : l'avis « La Révélation » s'ouvre quand le trophée s'efface (avant, on le voyait un instant
    /// sous lui, puis la cinématique le couvrait) ; une fois lu, la cinématique du nouvel hôte (GreyboxUI) ; puis la feuille de Victoire.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private RectTransform _trophyLayer;

        /// <summary>Pour le test : scènes jouées, ce qu'elles ont écrit (nom, effet, phrase), vainqueurs montrés, et si la scène est à l'écran.</summary>
        public int DebugTrophies, DebugTrophyWinners;
        public string DebugTrophyName = "", DebugTrophyText = "", DebugTrophyLine = "";
        public bool TrophyOpen => _trophyLayer != null || _afterFinale.Exists(a => a.Key == "trophée");
        /// <summary>L'heure du trophée où il commence à s'effacer.</summary>
        private const float TrophyEnds = 5.6f;
        /// <summary>L'avis « La Révélation » attend que le trophée s'efface.</summary>
        private bool _noticeAfterTrophy;
        /// <summary>Le trophée est à l'écran, et pas encore en train de s'effacer : la page d'après attend.</summary>
        private bool TrophyShines => TrophyOpen && (_trophyLayer == null || Now - _trophyStart < TrophyEnds);
        /// <summary>Une page à lire est ouverte, ou va l'être dès que le trophée s'efface : la cinématique du nouvel hôte l'attend (GreyboxUI).</summary>
        public bool PageOpen => NoticeOpen || (_noticeAfterTrophy && TrophyOpen);
        /// <summary>
        /// Melchisedec a changé d'hôte : sa cinématique n'est pas finie, ou son rôle pas encore lu (dit par GreyboxUI). La feuille de Victoire et la pancarte du
        /// nouvel étage attendent leur tour.
        /// </summary>
        [System.NonSerialized] public bool HostWaits;
        /// <summary>Pour le test : depuis combien de secondes la scène tourne (-1 quand elle n'est pas à l'écran).</summary>
        public float DebugTrophyAge => _trophyLayer != null ? Now - _trophyStart : -1f;
        private float _trophyStart;

        /// <summary>Le trophée tel que les règles le décrivent (nom, effet, façon de le gagner) ; nul si elles n'en ont pas.</summary>
        private F.RelicV TrophyDef()
        {
            _codex = _codex ?? F.ArcanaGame.CodexOf();
            return _codex.relics.FirstOrDefault(r => r.trophy);
        }

        /// <summary>L'enjeu dit au possédé avant qu'il se révèle : ce que chacun de ses vainqueurs gagne s'il perd. Vide sans trophée.</summary>
        private string TrophyStake()
        {
            F.RelicV t = TrophyDef();
            if (t == null) return "";
            string fx = (t.text ?? "").Trim().TrimEnd('.');
            return "chacun de tes vainqueurs gagne « " + t.name + " » (" + fx + ", jusqu'à la fin)";
        }

        /// <summary>Appelé à chaque vue : si le possédé révélé vient d'être vaincu, le trophée se montre.</summary>
        private void DrawTrophy(F.FlowView f, IReadOnlyList<EventLine> newLines, int me)
        {
            if (newLines == null || f == null) return;
            foreach (EventLine l in newLines)
                if (l.kind == "trophee")
                {
                    string id = string.IsNullOrEmpty(l.card) ? l.key : l.card;
                    int loser = l.sourceId;
                    if (!WaitsForFinale("trophée", () => TrophyShow(f, id, loser, me, null))) TrophyShow(f, id, loser, me, null); // la chute du révélé d'abord
                    return;
                }
        }

        /// <summary>Pour le test : rejoue la scène comme si ce siège venait d'être vaincu (les autres sièges sont les vainqueurs).</summary>
        public void DebugTrophy(int loser)
        {
            F.FlowView f = Flow;
            if (f == null) return;
            F.RelicV def = TrophyDef();
            if (def == null) return;
            TrophyShow(f, def.id, loser, _v != null ? _v.playerId : -1, f.seats.Where(s => s.player != loser).ToList());
        }

        private void TrophyShow(F.FlowView f, string relicId, int loser, int me, List<F.SeatV> forced)
        {
            if (_topStage == null || string.IsNullOrEmpty(relicId)) return;
            if (_trophyLayer != null) Destroy(_trophyLayer.gameObject);

            // les vainqueurs : ceux qui portent maintenant la relique (la vue arrive après le don)
            List<F.SeatV> winners = forced ?? f.seats.Where(s => s.player != loser && s.relics.Any(r => r.id == relicId)).ToList();
            if (winners.Count == 0) winners = f.seats.Where(s => s.player != loser).ToList();
            // son nom et son effet : sur la relique d'un vainqueur, sinon dans le catalogue des règles
            F.RelicV rv = f.seats.SelectMany(s => s.relics).FirstOrDefault(r => r.id == relicId);
            if (rv == null) { F.RelicV def = TrophyDef(); if (def != null && def.id == relicId) rv = def; }
            string name = rv != null ? rv.name : "", text = rv != null ? rv.text : "";
            string who = loser == me ? "toi" : ClueName(f, loser, me);
            string line = loser == me
                ? "Gagné sur toi, au combat de la Révélation. Chacun de tes vainqueurs en garde un bout. Toi, rien."
                : "Gagné sur " + MidName(who) + ", au combat de la Révélation. Chacun des vainqueurs en garde un bout.";
            DebugTrophies++; DebugTrophyName = name; DebugTrophyText = text; DebugTrophyLine = line; DebugTrophyWinners = winners.Count;

            RectTransform layer = UiKit.Rect("Trophée", _topStage);
            layer.anchorMin = layer.anchorMax = new Vector2(0f, 1f);
            layer.pivot = new Vector2(0f, 1f);
            layer.sizeDelta = new Vector2(StageW, StageH);
            layer.anchoredPosition = Vector2.zero;
            _trophyLayer = layer;
            var cg = layer.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0f;

            // la scène des avis, en violet : pleine, elle prend aussi les clics (un clic passe la scène)
            Stage(layer, 2, 350f, 0f);
            Image veil = layer.GetChild(0).GetComponent<Image>();

            // les rayons d'or, derrière la relique : seize traits fins qui tournent lentement, et un rond de lumière
            const float cx = 960f, cy = 350f, big = 320f;
            RectTransform rays = UiKit.Rect("Rayons", layer);
            Place(rays, cx, cy, 10f, 10f);
            var rayList = new List<RectTransform>();
            for (int i = 0; i < 16; i++)
            {
                Image ray = Img(rays, "__aucun", "Rayon");
                ray.sprite = null;
                ray.color = new Color(TopGold.r, TopGold.g, TopGold.b, i % 2 == 0 ? 0.16f : 0.09f);
                ray.raycastTarget = false;
                Local(ray.rectTransform, 0, 0, i % 2 == 0 ? 12f : 7f, 370f);
                ray.rectTransform.localEulerAngles = new Vector3(0, 0, i * 11.25f);
                rayList.Add(ray.rectTransform);
            }
            Image glow = Img(layer, "pastille_nombre", "Lueur");
            glow.color = new Color(TopGold.r, TopGold.g, TopGold.b, 0.2f);
            glow.raycastTarget = false;
            Place(glow.rectTransform, cx, cy, 330f, 330f);

            // la relique, en grand
            Texture2D tex = RelicTex(relicId);
            RectTransform relic = UiKit.Rect("Relique", layer);
            Place(relic, cx, cy, big, big);
            if (tex != null) { var ri = relic.gameObject.AddComponent<RawImage>(); ri.texture = tex; ri.raycastTarget = false; }
            else
            {
                Image p = Img(relic, "pastille_nombre", "Papier"); p.color = UiKit.Cream; UiKit.Stretch(p.rectTransform);
                TextMeshProUGUI ini = Txt(relic, RelicInitial(name), 150, UiKit.Ink, true); UiKit.Stretch(ini.rectTransform);
            }
            relic.localScale = Vector3.zero;

            // les mots : l'en-tête, le nom, ce qu'elle fait, sur qui elle a été gagnée
            TextMeshProUGUI head = Txt(layer, "TROPHÉE DE LA RÉVÉLATION", 28, TopGold, true, TextAlignmentOptions.Center, 8);
            Place(head.rectTransform, cx, 146f, 1200f, 40f);   // sous la frise du rideau (112 px)
            TextMeshProUGUI nameT = Txt(layer, Caps(name), 60, UiKit.Cream, true, TextAlignmentOptions.Center, 4);
            nameT.enableAutoSizing = true; nameT.fontSizeMin = 30; nameT.fontSizeMax = 60;
            Place(nameT.rectTransform, cx, 578f, 1500f, 76f);
            TextMeshProUGUI textT = Txt(layer, text, 34, TopGold, true, TextAlignmentOptions.Center);
            textT.enableAutoSizing = true; textT.fontSizeMin = 20; textT.fontSizeMax = 34;
            Place(textT.rectTransform, cx, 648f, 1500f, 48f);
            TextMeshProUGUI lineT = Txt(layer, line, 24, UiKit.Cream, false, TextAlignmentOptions.Center);
            lineT.fontStyle = FontStyles.Italic;
            lineT.enableAutoSizing = true; lineT.fontSizeMin = 16; lineT.fontSizeMax = 24;
            Place(lineT.rectTransform, cx, 706f, 1600f, 36f);
            foreach (TextMeshProUGUI t in new[] { head, nameT, textT, lineT }) { t.raycastTarget = false; t.alpha = 0f; }

            // les vainqueurs, en rang : l'écusson de chacun, son nom dessous, et la place où son exemplaire va se poser
            int n = winners.Count;
            float step = Mathf.Min(260f, 1500f / Mathf.Max(1, n));
            const float copyY = 806f, signY = 884f, labelY = 936f, copySize = 76f;
            var copies = new List<RectTransform>();
            var slots = new List<Vector2>();
            RectTransform row = UiKit.Rect("Vainqueurs", layer);
            row.anchorMin = row.anchorMax = new Vector2(0f, 1f); row.pivot = new Vector2(0f, 1f);
            row.sizeDelta = new Vector2(StageW, StageH); row.anchoredPosition = Vector2.zero;
            var rowCg = row.gameObject.AddComponent<CanvasGroup>();
            rowCg.alpha = 0f; rowCg.blocksRaycasts = false;
            for (int i = 0; i < n; i++)
            {
                F.SeatV s = winners[i];
                float x = cx + (i - (n - 1) * 0.5f) * step;
                Image sign = Img(row, "signe_" + (s.classId ?? "").ToLowerInvariant(), "Écusson");
                Place(sign.rectTransform, x, signY, 56f, 56f);
                if (sign.sprite == null) sign.enabled = false;
                TextMeshProUGUI lab = Txt(row, s.player == me ? "TOI" : Caps(s.name), 20, UiKit.Cream, true, TextAlignmentOptions.Center, 2);
                lab.enableAutoSizing = true; lab.fontSizeMin = 12; lab.fontSizeMax = 20;
                Place(lab.rectTransform, x, labelY, step - 24f, 28f);
                lab.raycastTarget = false;
                slots.Add(new Vector2(x, copyY));
                RectTransform c = UiKit.Rect("Exemplaire", layer);
                Place(c, cx, cy, copySize, copySize);
                if (tex != null) { var ri = c.gameObject.AddComponent<RawImage>(); ri.texture = tex; ri.raycastTarget = false; }
                else { Image p = Img(c, "pastille_nombre", "Papier"); p.color = UiKit.Cream; UiKit.Stretch(p.rectTransform); }
                c.gameObject.SetActive(false);
                copies.Add(c);
            }

            const float popAt = 0.25f, wordsAt = 0.7f, rowAt = 1.9f, flyAt = 2.5f, flyGap = 0.22f, flyLife = 0.55f, endAt = TrophyEnds;
            _trophyStart = Now;
            int ticks = 0;
            bool skipped = false, popped = false;
            var landed = new bool[n];
            MakeClickable(veil, () => { if (!skipped && _trophyLayer == layer) { skipped = true; _trophyStart = Mathf.Min(_trophyStart, Now - endAt); } });

            _fezAnim.Add(now =>
            {
                if (layer == null) return false;
                if (_trophyLayer != layer) return false; // une autre scène l'a remplacée
                // l'horloge part à la deuxième image : une image longue à l'ouverture (la fin du combat à dessiner) ne mange pas le début
                if (ticks < 2) { ticks++; _trophyStart = now; }
                float t = now - _trophyStart;
                if (t >= endAt && _noticeAfterTrophy) { _noticeAfterTrophy = false; if (Flow != null) DrawNotice(_v, Flow); }
                cg.alpha = t < endAt ? Mathf.Clamp01(t / 0.35f) : Mathf.Clamp01(1f - (t - endAt) / 0.45f);
                // les rayons tournent ; chacun s'allonge en passant à l'horizontale et se raccourcit en passant à la verticale :
                // une gloire large, qui ne passe jamais derrière l'en-tête ni derrière le nom (185 px au plus au-dessus et au-dessous)
                for (int i = 0; i < rayList.Count; i++)
                {
                    float deg = i * 11.25f + now * 6f;
                    float half = Mathf.Min(i % 2 == 0 ? 560f : 470f, 185f / Mathf.Max(0.2f, Mathf.Abs(Mathf.Cos(deg * Mathf.Deg2Rad))));
                    rayList[i].sizeDelta = new Vector2(rayList[i].sizeDelta.x, half * 2f);
                    rayList[i].localEulerAngles = new Vector3(0, 0, deg);
                }
                float breathe = 1f + Mathf.Sin(now * 1.7f) * 0.04f;
                glow.rectTransform.localScale = new Vector3(breathe, breathe, 1f);
                // 0,25 à 0,75 s : la relique jaillit (elle dépasse un peu sa taille puis s'y pose), puis elle flotte doucement
                float k = Mathf.Clamp01((t - popAt) / 0.5f);
                float s = k <= 0f ? 0f : 1f + Mathf.Sin(k * Mathf.PI) * 0.14f * (1f - k) - Mathf.Pow(1f - k, 3f);
                if (k > 0f && !popped) { popped = true; if (Application.isPlaying) Juice.Flash(TopGold, 0.1f, 0.25f); Sfx.Play("butin", 0.9f, 0.9f); }
                relic.localScale = new Vector3(s, s, 1f);
                Place(relic, cx, cy + Mathf.Sin(now * 1.3f) * 6f * k, big, big);
                relic.localEulerAngles = new Vector3(0, 0, Mathf.Sin(now * 0.9f) * 2f * k);
                // les mots arrivent l'un après l'autre
                head.alpha = Mathf.Clamp01((t - wordsAt) / 0.3f);
                nameT.alpha = Mathf.Clamp01((t - wordsAt - 0.15f) / 0.3f);
                textT.alpha = Mathf.Clamp01((t - wordsAt - 0.45f) / 0.3f);
                lineT.alpha = Mathf.Clamp01((t - wordsAt - 0.85f) / 0.3f);
                rowCg.alpha = Mathf.Clamp01((t - rowAt) / 0.3f);
                // un exemplaire part vers chaque vainqueur, l'un après l'autre
                for (int i = 0; i < copies.Count; i++)
                {
                    float f0 = flyAt + i * flyGap;
                    if (t < f0) continue;
                    RectTransform c = copies[i];
                    if (c == null) continue;
                    if (!c.gameObject.activeSelf) c.gameObject.SetActive(true);
                    float u = Mathf.Clamp01((t - f0) / flyLife);
                    float e = 1f - Mathf.Pow(1f - u, 3f);
                    Vector2 to = slots[i];
                    // une petite cloche : il monte un peu avant de retomber à sa place
                    float arc = Mathf.Sin(u * Mathf.PI) * 70f;
                    Place(c, Mathf.Lerp(cx, to.x, e), Mathf.Lerp(cy, to.y, e) - arc, copySize, copySize);
                    float cs = Mathf.Lerp(0.5f, 1f, e) * (u >= 1f ? 1f + Mathf.Sin(Mathf.Clamp01((t - f0 - flyLife) / 0.3f) * Mathf.PI) * 0.12f : 1f);
                    c.localScale = new Vector3(cs, cs, 1f);
                    if (u >= 1f && !landed[i]) { landed[i] = true; Sfx.Play("or", 0.7f, 1f + i * 0.06f); }
                }
                if (t > endAt + 0.5f)
                {
                    Destroy(layer.gameObject);
                    if (_trophyLayer == layer) _trophyLayer = null;
                    return false;
                }
                return true;
            });
        }
    }
}
