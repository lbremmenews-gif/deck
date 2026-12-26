using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Authority;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;
using FK = Deck.Rules.Flow.IntentKind;

namespace Deck.UI
{
    /// <summary>
    /// Votes qui nomment un joueur (tribunal, événements « désigne ») : les cartes des héros en rang ;
    /// on vote en cliquant une carte, un petit bulletin plié s'y pose (et change de carte à un nouveau clic tant que le vote
    /// est ouvert) ; « fiche blanche » : une fente dessinée à droite où le bulletin se glisse. Ma propre carte n'est pas cliquable.
    /// Maquette : ArtDirection/ecrans-hotel-vote/maquette_tribunal.png.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private const float VoteCardY = 565f, VoteCardW = 200f, VoteCardH = 312f, BlankX = 1725f;
        private string _ballotKey = "";
        private int _ballotShownFor = -2;
        private Vector2 _ballotFrom, _ballotTo;
        private float _ballotAnimAt = -10f;

        /// <summary>Pour le test : où sont les cartes du vote (joueur → centre), et la fente.</summary>
        public readonly Dictionary<int, Vector2> DebugVoteCards = new Dictionary<int, Vector2>();
        public Vector2 DebugBlankSlot;
        public int DebugBallotOn = -2;
        /// <summary>Tests : en partie locale les robots votent dès que je vote, et le vote se ferme. Ici, un clic ne pose le bulletin qu'à l'écran.</summary>
        public bool DebugVotePreview { get => _votePreview; set { _votePreview = value; Redraw(); } }
        private bool _votePreview;
        private int _previewVote = -2;

        private float VoteCardX(int i, int n)
        {
            float step = n <= 1 ? 0f : Mathf.Min(270f, 1080f / (n - 1));
            return 1030f + (i - (n - 1) * 0.5f) * step;
        }

        private Vector2 BallotSpot(F.FlowView f, int target)
        {
            if (target == -1) return new Vector2(BlankX, VoteCardY - 70f);
            int i = f.seats.FindIndex(s => s.player == target);
            if (i < 0) return new Vector2(BlankX, VoteCardY - 70f);
            return new Vector2(VoteCardX(i, f.seats.Count) + 18f, VoteCardY + 40f);
        }

        /// <summary>
        /// Le rang des cartes. allowed(joueur) : peut-on le nommer ; myVote : -2 pas voté, -1 fiche blanche, sinon le joueur ;
        /// voters(joueur) : vote à main levée, les signes de ceux qui l'ont nommé (null : vote secret).
        /// </summary>
        private void VoteCards(F.FlowView f, int me, string key, Func<int, bool> allowed, int myVote, Action<int> vote,
                               string blankTitle, string blankSub, Func<int, List<string>> voters, bool blank = true, float walkAt = -1f)
        {
            if (key != _ballotKey) { _ballotKey = key; _ballotShownFor = -2; _ballotAnimAt = -10f; _previewVote = -2; }
            if (_votePreview) { myVote = _previewVote; vote = p => { _previewVote = p; Redraw(); }; }
            DebugVoteCards.Clear();
            DebugBlankSlot = new Vector2(-999f, -999f);   // reposé par DrawBlankSlot : la Cène n'a pas de carte « Personne »
            int n = f.seats.Count;
            for (int i = 0; i < n; i++)
            {
                F.SeatV s = f.seats[i];
                float cx = VoteCardX(i, n);
                bool can = s.player != me && allowed(s.player);
                RectTransform card = BigCard(_phase, FlipNamed(s.classId), Deck.Vfx.CardFlipbook.Columns, Deck.Vfx.CardFlipbook.Rows, 12, 12f,
                    cx, VoteCardY, VoteCardW, VoteCardH, (i % 2 == 0 ? -0.6f : 0.7f));
                card.name = "Carte de " + s.name;
                if (!can && s.player != me)
                {
                    var cg = card.gameObject.AddComponent<CanvasGroup>();
                    cg.alpha = 0.45f;
                }
                TextMeshProUGUI under = Txt(_phase, s.player == me ? "toi" : s.name, 21, s.player == me ? TrSoft : UiKit.Ink, s.player != me, TextAlignmentOptions.Center);
                if (s.player == me) under.fontStyle = FontStyles.Italic;
                Place(under.rectTransform, cx, VoteCardY + VoteCardH * 0.5f + 30f, 250, 30);
                under.enableAutoSizing = true; under.fontSizeMin = 13; under.fontSizeMax = 21;
                if (can)
                {
                    int pl = s.player;
                    Image hit = Img(_phase, "__aucun", "Clic vote " + s.name); hit.sprite = null; hit.color = new Color(1, 1, 1, 0.004f);
                    hit.canvasRenderer.cullTransparentMesh = false;
                    Place(hit.rectTransform, cx, VoteCardY, VoteCardW + 20f, VoteCardH + 20f);
                    PressClick(hit, () => vote(pl));
                    HoverLift.Add(hit, card, new Vector2(0f, -10f));
                    DebugVoteCards[pl] = new Vector2(cx, VoteCardY);
                    // l'entrée en marchant (tribunal) : la carte ne répond au clic qu'une fois posée
                    if (walkAt >= 0f) WalkIn(card, cx, VoteCardY, VoteCardW, VoteCardH, walkAt + (n - 1 - i) * 0.14f, null, null, i % 2 == 0 ? 0.6f : -0.7f, 860f, hit);
                }
                else if (walkAt >= 0f) WalkIn(card, cx, VoteCardY, VoteCardW, VoteCardH, walkAt + (n - 1 - i) * 0.14f, null, null, i % 2 == 0 ? 0.6f : -0.7f, 860f);
                PinnableCard(_phase, f, me, s.player, cx, VoteCardY, VoteCardW, VoteCardH, can ? _phase.GetComponentsInChildren<Image>().LastOrDefault(im => im.name == "Clic vote " + s.name) : null);
                if (voters != null)
                {
                    List<string> vs = voters(s.player);
                    for (int k = 0; k < vs.Count; k++)
                    {
                        Image sg = Img(_phase, "signe_" + vs[k], "Voix");
                        // (30 au-dessus : la carte se soulève de 10 au survol, elle ne doit pas toucher les signes)
                        Place(sg.rectTransform, cx + (k - (vs.Count - 1) * 0.5f) * 40f, VoteCardY - VoteCardH * 0.5f - 30f, 36, 36);
                    }
                }
            }
            // blank faux : un vote où il faut nommer quelqu'un (le Chef, un Atout du Conseil), pas de fente
            if (blank) DrawBlankSlot(blankTitle, blankSub, myVote == -1, () => vote(-1));
            DrawBallot(f, blank || myVote >= 0 ? myVote : -2);
        }

        /// <summary>
        /// « Personne », « Fiche blanche » : une carte de la taille des autres, avec une urne (scene_carte_personne, scenekit.js). Avant le 24 décembre,
        /// c'était un rectangle beige et une fente, posé à côté des cartes dessinées.
        /// </summary>
        private void DrawBlankSlot(string title, string sub, bool chosen, Action click)
        {
            RectTransform door = UiKit.Rect("Fiche blanche", _phase);
            Place(door, BlankX, VoteCardY, VoteCardW, VoteCardH);
            Image bg = Img(door, "scene_carte_personne", "Urne"); Local(bg.rectTransform, 0, 0, VoteCardW + PaperEdge * 2f, VoteCardH + PaperEdge * 2f);
            if (bg.sprite == null) bg.color = chosen ? UiKit.Hex(0xd9cfb8) : UiKit.Hex(0xefe4c8);
            bg.raycastTarget = true;
            TextMeshProUGUI t = Txt(door, Caps(title), 20, UiKit.Ink, true, TextAlignmentOptions.Center, 2);
            Local(t.rectTransform, 0, 92, 168, 30);
            t.textWrappingMode = TextWrappingModes.NoWrap; t.enableAutoSizing = true; t.fontSizeMin = 12; t.fontSizeMax = 20;
            TextMeshProUGUI s = Txt(door, sub, 17, UiKit.Ink, false, TextAlignmentOptions.Center);
            Local(s.rectTransform, 0, 121, 166, 26);
            s.textWrappingMode = TextWrappingModes.NoWrap; s.enableAutoSizing = true; s.fontSizeMin = 11; s.fontSizeMax = 17;
            MakeClickable(bg, click);
            HoverLift.Add(bg, door, new Vector2(0f, -6f));
            DebugBlankSlot = new Vector2(BlankX, VoteCardY);
        }

        /// <summary>Le bulletin plié : il se pose sur la carte choisie (0,35 s, petit rebond), ou se glisse à moitié dans la fente.</summary>
        private void DrawBallot(F.FlowView f, int myVote)
        {
            DebugBallotOn = myVote;
            if (myVote == -2) { _ballotShownFor = -2; return; }
            Vector2 to = BallotSpot(f, myVote);
            if (myVote != _ballotShownFor)
            {
                Vector2 from = _ballotShownFor == -2 ? to + new Vector2(60f, -320f) : _ballotTo;
                _ballotFrom = from; _ballotTo = to; _ballotAnimAt = Now; _ballotShownFor = myVote;
                Sfx.Play("vote", 0.8f);
            }
            RectTransform b = UiKit.Rect("Bulletin plié", _phase);
            Place(b, to.x, to.y, 112, 76);
            Image paper = Img(b, "bulletin", "Papier"); Local(paper.rectTransform, 0, 0, 112, 76);
            if (paper.sprite == null) { paper.sprite = null; paper.color = TicketPaper; }
            InkStrokeLocal(b, 0, 0, 100, 3, 0f);
            Graphic cover = null;
            bool slot = myVote == -1;
            if (slot)
            {
                // le bas du bulletin est déjà dans la fente : le même morceau de l'urne, reposé par-dessus, le cache (de la fente au bas de la caisse)
                Sprite urn = _art != null ? _art.Ui("scene_carte_personne") : null;
                const float top = 88f, high = 62f, wide = 118f;
                if (urn != null)
                {
                    RectTransform front = UiKit.Rect("Urne devant", _phase);
                    var ri = front.gameObject.AddComponent<RawImage>();
                    Rect all = urn.textureRect; float tw = urn.texture.width, th = urn.texture.height;
                    float kx = all.width / (VoteCardW + PaperEdge * 2f), ky = all.height / (VoteCardH + PaperEdge * 2f);
                    ri.texture = urn.texture; ri.raycastTarget = false;
                    ri.uvRect = new Rect((all.x + (PaperEdge + (VoteCardW - wide) * 0.5f) * kx) / tw, (all.y + all.height - (PaperEdge + top + high) * ky) / th, wide * kx / tw, high * ky / th);
                    cover = ri;
                }
                else { Image plain = Img(_phase, "__aucun", "Urne devant"); plain.sprite = null; plain.color = UiKit.Hex(0xd9cfb8); cover = plain; }
                Place(cover.rectTransform, BlankX, VoteCardY - VoteCardH * 0.5f + top + high * 0.5f, wide, high);
            }
            Vector2 from0 = _ballotFrom, to0 = _ballotTo;
            float at = _ballotAnimAt;
            float tilt = slot ? 0f : 8f;
            Action<float, float> anim = (now, st) =>
            {
                if (b == null) return;
                float u = Mathf.Clamp01((now - at) / 0.35f);
                float e = 1f - (1f - u) * (1f - u);
                Vector2 p = Vector2.Lerp(from0, to0, e);
                float hop = Mathf.Sin(u * Mathf.PI) * -40f;
                b.anchoredPosition = new Vector2(p.x, -(p.y + hop));
                float sq = u >= 1f ? 1f : 1f + 0.08f * Mathf.Sin(u * Mathf.PI * 2f);
                b.localScale = new Vector3(sq, 1f / sq, 1f);
                b.localEulerAngles = new Vector3(0, 0, -(tilt + (1f - e) * 25f));
                if (cover != null) cover.enabled = u >= 0.9f;
            };
            anim(Now, 0f);
            _mapAnim.Add(anim);
        }

        // ------------------------------------------------------------------ tribunal

        private void DrawTribunalCards(PlayerView v, F.FlowView f)
        {
            int me = v.playerId;
            F.TribunalV tr = f.tribunal;
            if (_othersSig != "grille") DrawOthers(v);   // la colonne des vies laisse la place à la balance
            PaperBack(_phase);
            // La salle d'audience (24 décembre, « trop austère ») : le mur rouge, la balance et l'horloge, la barre des accusés sous les cartes, le
            // pupitre de la Taupe, la table du greffier. Maquette : Docs/maquette-vfx/tribunal.js. Sans l'image, le papier nu reste.
            bool room = SceneBack(_phase, "salle_tribunal");
            if (room) TribunalToys();
            BigCard(_phase, FlipNamed("taupe"), Deck.Vfx.CardFlipbook.Columns, Deck.Vfx.CardFlipbook.Rows, 12, 12f, 262, 560, 310, 484, 1.2f);
            const string ask = "Qui Melchisedec habite-t-il ? Pose ta fiche sur un nom, ou glisse-la blanche. Vote secret.";
            if (room)
            {
                TextMeshProUGUI t = Gothic(Txt(_phase, "Le tribunal", 66, UiKit.Cream, false, TextAlignmentOptions.Center), "Le tribunal");
                t.textWrappingMode = TextWrappingModes.NoWrap; t.enableAutoSizing = true; t.fontSizeMin = 34; t.fontSizeMax = 66;
                Place(t.rectTransform, 960, 124, 1000, 80);
                // (entre la balance et l'horloge : x 460 à 1460)
                TextMeshProUGUI sub = Txt(_phase, ask, 25, UiKit.Cream, false, TextAlignmentOptions.Center);
                sub.textWrappingMode = TextWrappingModes.Normal; sub.enableAutoSizing = true; sub.fontSizeMin = 16; sub.fontSizeMax = 25; sub.lineSpacing = 6;
                Place(sub.rectTransform, 960, 210, 800, 78);
                Typo.PutVerses(sub, ask, 784f, 21f, 2);
            }
            else ClueTitle(_phase, "Le tribunal", ask, "", "");
            BallotLine(tr.votedCount, f.playerCount, room ? 296f : 286f, room ? UiKit.Hex(0xf0c04a) : (Color?)null);
            var cand = tr.candidates.ToDictionary(o => o.index, o => o.allowed);
            VoteCards(f, me, "tribunal", p => cand.TryGetValue(p, out bool a) && a, tr.myVote, p => PlayFlow(FK.Accuse, p),
                "Fiche blanche", "tu n'accuses personne", null, true, room ? ArrivedAt(F.FlowPhase.Tribunal.ToString()) : -1f);
            // sous les cartes : ce que valent les pistes (écrit avant sur l'écran des dépositions, retiré le 22 décembre)
            if (F.FlowOptions.GrandMap().Doubt && f.clues) Ticket(_phase, "Toujours deux suspects", F.ArcanaGame.DoubtLine, "", 1030f, room ? 957f : 890f, 540f, 116f, -0.6f, null, verses: true);
            DebugClueScreen = "tribunal_vote";
        }

        /// <summary>Le compte des bulletins, en petit sous le titre : « Bulletins : 2 / 4 » et de petits billets.</summary>
        private void BallotLine(int voted, int total, float y, Color? ink = null)
        {
            TextMeshProUGUI t = Txt(_phase, "Bulletins : " + voted + " / " + total, 20, ink ?? CountGrey, true, TextAlignmentOptions.Center, 2);
            Place(t.rectTransform, 960 - 50, y, 300, 30);
            for (int i = 0; i < total; i++)
            {
                Image b = Img(_phase, i < voted ? "bulletin_petit_pose" : "bulletin_petit_attente", "Bulletin");
                Place(b.rectTransform, 1075 + i * 30f, y, 26, 19);
            }
        }

        private static readonly Color StoryGrey = UiKit.Hex(0x4a4138); // le récit, en italique : assez foncé pour se lire sur le papier

        /// <summary>
        /// Sous le titre d'un vote qui désigne quelqu'un : le récit en gris et en italique, un petit filet rouge, puis la règle bien droite. Les deux
        /// se suivaient dans le même pavé en italique (Loïc, 21 décembre : « tous les textes c'est tout collé, tout serré »).
        /// </summary>
        private void DesignateText(string story, string rule, float room)
        {
            const float x = 524f, w = 872f, top = 158f, gap = 13f;
            bool both = !string.IsNullOrEmpty(story) && !string.IsNullOrEmpty(rule);
            TextMeshProUGUI Line(string s, bool italic)
            {
                TextMeshProUGUI t = Txt(_phase, KeepTogether(s), 22, italic ? StoryGrey : UiKit.Ink, false, TextAlignmentOptions.Top);
                if (italic) t.fontStyle = FontStyles.Italic;
                t.textWrappingMode = TextWrappingModes.Normal;
                return t;
            }
            // un récit sans règle à part dit lui-même ce qui va se passer : en noir, droit et plus grand (en gris italique, il se lisait mal ; revue 46)
            bool alone = string.IsNullOrEmpty(rule);
            TextMeshProUGUI a = string.IsNullOrEmpty(story) ? null : Line(story, !alone), b = string.IsNullOrEmpty(rule) ? null : Line(rule, false);
            float ha = 0f, hb = 0f;
            for (int size = alone ? 28 : 22; size >= 14; size--)
            {
                if (a != null) { a.fontSize = size - 2; ha = a.Measure(a.text, w, 0f).y; }
                if (b != null) { b.fontSize = size; hb = b.Measure(b.text, w, 0f).y; }
                if (ha + hb + (both ? gap : 0f) <= room) break;
            }
            if (a != null) PlaceTL(a.rectTransform, x, top, w, ha + 4f);
            if (both)
            {
                Image line = Img(_phase, "__aucun", "Filet"); line.sprite = null; line.color = new Color(UiKit.Red.r, UiKit.Red.g, UiKit.Red.b, 0.7f);
                Place(line.rectTransform, 960f, top + ha + gap * 0.5f, 64f, 3f);
            }
            if (b != null) PlaceTL(b.rectTransform, x, top + ha + (both ? gap : 0f), w, hb + 4f);
        }

        // Les mêmes mesures que la maquette (Docs/maquette-vfx/scenekit.js, RANG) : changer les deux ensemble. RangX : le milieu des cartes des héros.
        private const float RangX = 1030f, RangW = 900f, RangRibbon = 660f, RangTop = 136f, RangText = 840f, RangLine = 31f;
        private static readonly float[] RangH = { 108f, 108f, 138f, 168f, 200f };

        /// <summary>
        /// Dans un lieu où l'on désigne un joueur : le ruban du titre et, dessous, une seule feuille avec le récit, la règle, la ligne du vote et les
        /// bulletins, comme la colonne des autres événements (SceneColumn). Avant le 24 décembre, une enseigne était peinte dans chaque décor, avec une
        /// feuille vide derrière la vie des autres et un bandeau en bas : trois papiers de styles différents.
        /// </summary>
        private void RangHead(string title, string story, string rule, string foot, int voted, int total)
        {
            story = KeepTogether(story ?? ""); rule = KeepTogether(rule ?? "");
            RectTransform papers = UiKit.Rect("En-tête", _phase); UiKit.Stretch(papers);
            TextMeshProUGUI a = SceneText(papers, story, 25f, 15f, rule.Length > 0 ? SceneSoft : UiKit.Ink, false, true), b = SceneText(papers, rule, 25f, 15f, UiKit.Ink, false, true);
            int la = 0, lb = 0; float size = 25f;
            for (; size >= 17f; size--)
            {
                la = LinesOf(a, story, size, RangText); lb = LinesOf(b, rule, size, RangText);
                if (la + lb <= 4) break;
            }
            int n = Mathf.Clamp(la + lb, 1, 4); la = Mathf.Min(la, n);
            float h = RangH[n], top = RangTop + 22f;
            Paper(papers, "scene_billet_rang_" + n, "Feuille", RangX, RangTop, RangW, h, UiKit.Hex(0xf1ead7)).transform.SetAsFirstSibling();
            void Put(TextMeshProUGUI t, string s, float y, int lines)
            {
                t.gameObject.SetActive(lines > 0);
                // l'écriture des cartes prend 37 points par ligne à cette taille, la feuille en donne 31 : les lignes se serrent, sinon TextMeshPro rapetissait le texte
                t.enableAutoSizing = false; t.fontSize = size;
                float one = t.Measure("Ag", 4000f, 0f).y, tall = lines * RangLine + Mathf.Max(0f, one - RangLine) + 3f;
                t.lineSpacing = Mathf.Min(0f, (RangLine - one) / size * 100f);
                float wide = EvenText(t, s, size, RangText, tall) + 8f;
                t.fontSizeMax = size + 0.5f;
                Place(t.rectTransform, RangX, y + lines * RangLine * 0.5f, wide, tall);
            }
            Put(a, story, top, la); Put(b, rule, top + la * RangLine, n - la);

            Image rib = Img(papers, "ruban_titre", "Ruban");
            rib.raycastTarget = false; rib.color = UiKit.Hex(0xe8573f);
            Place(rib.rectTransform, RangX, 112f, RangRibbon + 20f, TitleH + 6f);
            TextMeshProUGUI head = SceneText(rib.rectTransform, Proper(title), 46f, 24f, UiKit.Cream, true, false);
            Local(head.rectTransform, 0f, -1f, RangRibbon - 90f, 60f);

            float footY = RangTop + h - 27f, left = RangX - RangW * 0.5f, ballots = total * 30f;
            TextMeshProUGUI ft = SceneText(papers, foot, 19f, 12f, SceneRust, false, false);
            ft.alignment = TextAlignmentOptions.MidlineLeft;
            PlaceTL(ft.rectTransform, left + 30f, footY - 14f, RangW - 30f - 26f - ballots - 12f, 28f);
            for (int i = 0; i < total; i++)
            {
                Image pip = Img(papers, "bulletin_petit_pose", "Bulletin");
                pip.raycastTarget = false; pip.color = new Color(1f, 1f, 1f, i < voted ? 1f : 0.3f);
                Place(pip.rectTransform, left + RangW - 26f - ballots + (i + 0.5f) * 30f, footY, 26f, 19f);
            }
        }

        /// <summary>
        /// À égalité : le Chef élu au Conseil tranche les votes à patte levée ; sinon, et tant que personne n'est Chef, c'est le sort
        /// (26 décembre : la page disait toujours « le sort décide », et le résultat « Le Chef tranche »).
        /// </summary>
        private static string TieRule(F.FlowView f, bool open = true) => open && f.chief >= 0 ? "À égalité, le Chef tranche." : "En cas d'égalité, le sort décide.";

        /// <summary>Événement qui désigne un joueur : la carte de l'événement en petit à gauche, puis le même rang de cartes que le tribunal.</summary>
        private void DrawDesignateCards(PlayerView v, F.FlowView f, F.EventV e, string text, string rule, bool open)
        {
            int me = v.playerId;
            Texture2D sheet = _art != null ? _art.EventSheet(e.id) : null;
            // La page du vote (10 déc., identité des écrans hors combat) : le même livre du Lecteur, vu sur une seule grande page ; les cartes des
            // joueurs y entrent en marchant. Sans l'image (Resources/Decors/page_vote), le papier nu reste et les cartes sont posées tout de suite.
            // chaque événement dans son lieu (10 déc.) : le décor remplace la page, la chose de l'événement est dessinée à gauche
            bool scene = DesignateScene(e);
            bool page = scene || SceneBack(_phase, "page_vote");
            if (page && !scene) VotePageToys();
            if (!scene) BigCard(_phase, sheet, 6, 6, 36, 5.73f, 262, 560, 310, 484, 1.2f);
            // La Cène : son pain va forcément à quelqu'un, pas de carte « Personne »
            bool cene = e.id == "cene";
            string foot = cene ? "Personne ne saura à qui tu as tendu ton pain." : e.mode == 5 ? "Personne ne voit le nom que tu écris." : TieRule(f);
            // le ruban « vocal ouvert » : sous le milieu des cartes, entre leurs noms (y 766) et le bas de l'écran ;
            // à gauche il tombait sur le bas de la grande carte (y 318 à 802), et le décor de la page le recouvrait
            if (e.vocal) VocalRibbon(_phase, e.id + "|" + e.title, e.discussSeconds, scene ? RangX : 960f, scene ? 868f : 842f);
            string said = string.Join(" ", new[] { rule, scene ? ShortRule(e.rules) : e.rules }.Where(x => !string.IsNullOrEmpty(x)));
            if (scene) RangHead(e.title, text, said, e.myVote != -2 && !cene ? VotedWait(f) : open ? "À patte levée. " + TieRule(f) : foot, e.votedCount, f.playerCount);
            else
            {
                ClueTitle(_phase, e.title, "", "", "");
                DesignateText(text, said, 92f);
                BallotLine(e.votedCount, f.playerCount, 286f);
            }
            if (scene) SpoilButton(_phase, e, RangX, e.vocal ? 946f : 868f); else SpoilButton(_phase, e);
            var opts = e.options.Where(o => o.index >= 0).ToDictionary(o => o.index, o => o.allowed);
            F.OptionV none = e.options.FirstOrDefault(o => o.index < 0);
            Func<int, List<string>> voters = null;
            if (open) voters = p => e.ballots.Where(b => b.option == p).Select(b => ClassOf(f, b.player)).Where(c => c.Length > 0).ToList();
            VoteCards(f, me, "evt|" + e.id + "|" + e.title, p => opts.TryGetValue(p, out bool a) && a, e.myVote < 0 && e.myVote != -2 ? -1 : e.myVote,
                p => PlayFlow(FK.VoteEvent, p == -1 && none != null ? none.index : p),
                none != null ? none.label : "Personne", "tu ne nommes personne", voters, !cene,
                page ? ArrivedAt(F.FlowPhase.Event + "/" + e.id + "|" + e.title) : -1f);
            if (e.canExtra && !e.extraCast)
            {
                string lab = e.extraLabel ?? "";
                int cut = lab.IndexOf(" : ", StringComparison.Ordinal);
                Ticket(_phase, cut > 0 ? lab.Substring(0, cut) : "Bulletin en plus", cut > 0 ? lab.Substring(cut + 3) : lab, "", 1660, 900, 360, 120, 1.2f,
                    () => PlayFlow(FK.ExtraBallot), false, true);
            }
            // sur la page du vote, la ligne remonte au-dessus du bord du livre (y 996) et passe à droite du bouton du possédé (x 355 à 825)
            if (scene) return;
            if (page) WaitLine(_phase, foot, 962f, 1160f, 620f); else WaitLine(_phase, foot, 1000f);
        }
    }
}
