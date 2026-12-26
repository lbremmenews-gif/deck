using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// Le compte rendu d'un vote en images (Loïc, 12 décembre : « ce genre d'écran avec que du texte est illisible, rends ça plus simple
    /// avec moins de mots, et surtout agréable à voir »). Le ruban du titre en haut ; puis, si l'on a désigné un joueur, les cartes des
    /// héros en rang, le signe de chacun posé au-dessus de la carte qu'il a nommée, le désigné soulevé (les autres pâlis) et un tampon
    /// sur lui ; pour un vote sur des options, un billet par option et les signes de ceux qui l'ont prise (le compte, si le vote était
    /// secret). Ensuite une phrase courte sur une bande de papier, ce que chacun reçoit en petites cartes (relique, carte, pièces), et au
    /// plus trois lignes courtes. Les lignes complètes (NoticeV.lines) restent pour le Lecteur, le journal et le Conseil.
    /// Maquette : ArtDirection/compte-rendu/ (Docs/maquette-vfx/compterendu.js).
    /// </summary>
    public sealed partial class CombatScreen
    {
        private F.FlowView _noticeFlow;
        /// <summary>Tests : le dernier compte rendu en images (le désigné, son tampon, le nombre de cadeaux, l'option qui l'emporte).</summary>
        public int DebugReportFocus = -2, DebugReportGifts, DebugReportWinner = -2;
        public string DebugReportStamp = "";

        private static readonly Color ReportRed = UiKit.Hex(0xc2412b), ReportGreen = UiKit.Hex(0x3f6b4a);
        private const float ReportCardW = 180f, ReportCardH = 281f, ReportCardY = 384f, ReportFocusK = 1.14f;

        /// <summary>Le compte rendu en images ; faux s'il n'y a rien à montrer ainsi (l'écran garde alors la feuille de texte).</summary>
        private bool DrawReportCard(int seat, F.NoticeV n)
        {
            F.FlowView f = _noticeFlow;
            if (f == null || f.seats == null || f.seats.Count == 0 || n == null || !n.HasCard) return false;
            DebugNoticeSceneId = "";
            int id = n.id;
            NoticeStage(n.title);
            int first = _noticeLayer.childCount;
            Image rib = Img(_noticeLayer, "ruban_titre", "Ruban");
            Place(rib.rectTransform, 960, 92, 780, 84);
            rib.color = UiKit.Hex(0xe8573f);
            TextMeshProUGUI t = Txt(rib.rectTransform, Caps(n.title), 32, UiKit.Cream, true, TextAlignmentOptions.Center, 7);
            Local(t.rectTransform, 0, -2, 640, 60);
            t.enableAutoSizing = true; t.fontSizeMin = 18; t.fontSizeMax = 32;

            float y = 190f;
            bool designate = n.choices.Count == 0 && (n.votes.Count > 0 || n.tally.Count > 0 || n.focus >= 0);
            // ce que comptent les chiffres au-dessus des cartes (« Pains reçus », « Dénonciations reçues »)
            bool counts = designate && !string.IsNullOrEmpty(n.sub);
            if (counts)
            {
                TextMeshProUGUI ct = Txt(_noticeLayer, n.sub, 26, UiKit.Cream, false, TextAlignmentOptions.Center);
                ct.raycastTarget = false;
                Place(ct.rectTransform, 960, 162f, 900, 36);
            }
            if (designate) y = ReportHeroes(f, n, seat, counts ? 44f : 0f);
            else if (n.choices.Count > 0) y = ReportChoices(f, n);
            string verdict = n.verdict ?? "";
            List<string> rest = (n.rest ?? new List<string>()).Where(s => !string.IsNullOrEmpty(s)).ToList();
            if (verdict.Length == 0 && rest.Count > 0) { verdict = rest[0]; rest.RemoveAt(0); }
            if (verdict.Length > 0) { ReportVerdict(verdict, y + 64f); y += 126f; }
            if (n.gifts.Count > 0) { ReportGifts(f, n, y + 84f, seat); y += 186f; }
            int shown = 0;
            foreach (string l in rest)
            {
                if (shown >= 3 || y + 34f > 985f) break;
                TextMeshProUGUI lt = Txt(_noticeLayer, l, 25, UiKit.Cream, false, TextAlignmentOptions.Center);
                lt.textWrappingMode = TextWrappingModes.Normal;
                // une longue ligne (tout ce que le portique a trouvé dans les poches d'un héros) prend la hauteur qu'il lui faut : dans
                // une boîte de deux lignes, elle rapetissait jusqu'à 17 au-dessus d'une demi-page vide (26 décembre)
                float wide = EvenWidth(lt, l, 1240f), tall = Mathf.Clamp(lt.Measure(l, wide, 0f).y + 8f, 58f, Mathf.Max(58f, 985f - y));
                lt.enableAutoSizing = true; lt.fontSizeMin = 15; lt.fontSizeMax = 25;
                lt.raycastTarget = false;
                Place(lt.rectTransform, 960, y + 5f + tall * 0.5f, wide, tall);
                y += tall + 12f; shown++;
            }
            // un compte rendu court ne reste pas ramassé en haut de l'écran : tout descend vers le milieu (Loïc, 21 décembre)
            float down = Mathf.Clamp((1080f - y) * 0.5f - 60f, 0f, 160f);
            for (int i = first; i < _noticeLayer.childCount; i++) ((RectTransform)_noticeLayer.GetChild(i)).anchoredPosition += new Vector2(0f, -down);
            DebugNoticeSheet = new Rect(300f, 140f + down, 1320f, Mathf.Max(100f, y - 140f));
            DebugReportFocus = designate ? n.focus : -2; DebugReportStamp = n.stamp ?? ""; DebugReportGifts = n.gifts.Count; DebugReportWinner = designate ? -2 : n.winner;
            SuiteTab(_noticeLayer, "suite", () => { _noticeSeen[seat] = id; ClearNotice(); });
            return true;
        }

        /// <summary>
        /// La largeur qui donne des lignes égales à un texte centré trop long pour une seule : dans toute la largeur, un ou deux mots restaient tout seuls
        /// en dessous (« … se trompe une fois / sur 4.) »). Jamais une ligne de plus.
        /// </summary>
        private static float EvenWidth(TextMeshProUGUI t, string text, float max) { LocBoot.Ensure(); return EvenShown(t, Typo.Keep(Deck.Rules.Loc.T(text)), max); }

        /// <summary>Pareil pour une phrase déjà traduite.</summary>
        private static float EvenShown(TextMeshProUGUI t, string shown, float max)
        {
            Vector2 one = t.GetPreferredValues(shown, 9999f, 0f);
            if (one.x <= max) return max;
            // la plus étroite qui ne demande pas une ligne de plus, et qui ne coupe pas le mot le plus long
            float tall = t.GetPreferredValues(shown, max, 0f).y + 1f, lines = Mathf.Max(2f, Mathf.Round(tall / Mathf.Max(1f, one.y)));
            // (en chinois, une ligne se coupe après n'importe quel signe : la phrase entière comptait comme un seul mot, et le dernier signe restait seul en dessous)
            string longest = System.Text.RegularExpressions.Regex.Split(shown, @"[\s\u3000-\u30FF\u3400-\u9FFF\uFF00-\uFFEF]+").OrderByDescending(w => w.Length).First();
            for (float even = Mathf.Max(one.x / lines, t.GetPreferredValues(longest, 9999f, 0f).x) + 6f; even < max; even += max * 0.04f)
                if (t.GetPreferredValues(shown, even, 0f).y <= tall) return even;
            return max;
        }

        /// <summary>Les cartes des héros en rang, les voix posées au-dessus, le désigné soulevé et tamponné. Rend le bas de la rangée.</summary>
        private float ReportHeroes(F.FlowView f, F.NoticeV n, int me, float lower = 0f)
        {
            int count = f.seats.Count;
            float step = Mathf.Min(300f, 1300f / Mathf.Max(1, count));
            float bottom = ReportCardY + lower + ReportCardH * 0.5f * ReportFocusK;
            for (int i = 0; i < count; i++)
            {
                F.SeatV s = f.seats[i];
                bool focus = s.player == n.focus;
                float cx = 960f + (i - (count - 1) * 0.5f) * step;
                float k = focus ? ReportFocusK : 1f, cy = ReportCardY + lower - (focus ? 12f : 0f);
                if (focus)
                {
                    // une lueur derrière le désigné
                    Image glow = Img(_noticeLayer, "pastille_nombre", "Lueur");
                    glow.color = new Color(1f, 0.85f, 0.55f, 0.16f);
                    Place(glow.rectTransform, cx, cy, ReportCardW * 1.9f, ReportCardH * 1.5f);
                }
                RectTransform card = BigCard(_noticeLayer, FlipNamed(s.classId), Deck.Vfx.CardFlipbook.Columns, Deck.Vfx.CardFlipbook.Rows, 12, 12f,
                    cx, cy, ReportCardW * k, ReportCardH * k, focus ? -2.5f : (i % 2 == 0 ? -0.6f : 0.7f));
                card.name = "Compte rendu : " + s.name;
                if (n.focus >= 0 && !focus) card.gameObject.AddComponent<CanvasGroup>().alpha = 0.55f;
                TextMeshProUGUI nm = Txt(_noticeLayer, s.player == me ? "toi" : s.name, 22, focus || n.focus < 0 ? UiKit.Cream : new Color(UiKit.Cream.r, UiKit.Cream.g, UiKit.Cream.b, 0.72f), focus, TextAlignmentOptions.Center);
                nm.enableAutoSizing = true; nm.fontSizeMin = 13; nm.fontSizeMax = 22;
                if (s.player == me) nm.fontStyle = FontStyles.Italic;
                Place(nm.rectTransform, cx, bottom + 20f, step - 10f, 30);
                var voters = new List<int>();
                for (int p = 0; p < n.votes.Count; p++) if (n.votes[p] == s.player) voters.Add(p);
                if (n.votes.Count > 0) ReportSigns(f, voters, cx, cy - ReportCardH * k * 0.5f - 30f);
                else if (s.player >= 0 && s.player < n.tally.Count && n.tally[s.player] > 0)
                {
                    // un vote secret (le tribunal) : le compte, sans dire qui
                    Image pa = Img(_noticeLayer, "pastille_nombre", "Compte");
                    pa.color = focus ? TopGold : UiKit.Cream;
                    Place(pa.rectTransform, cx, cy - ReportCardH * k * 0.5f - 36f, 60, 60);
                    TextMeshProUGUI nt = Txt(pa.rectTransform, n.tally[s.player].ToString(), 30, UiKit.Ink, true);
                    nt.margin = Vector4.zero;
                    Local(nt.rectTransform, 0, 0, 60, 60);
                }
                if (focus && !string.IsNullOrEmpty(n.stamp)) ReportStamp(n.stamp, cx, cy + 34f, n.stamp == "DÉLIVRÉ" ? ReportGreen : ReportRed);
            }
            return bottom + 40f;
        }

        /// <summary>Un billet par option, les signes de ceux qui l'ont prise (ou le compte, vote secret), le gagnant soulevé. Rend le bas.</summary>
        private float ReportChoices(F.FlowView f, F.NoticeV n)
        {
            int count = n.choices.Count;
            const float cy0 = 330f, h = 120f;
            float w = Mathf.Clamp(1400f / Mathf.Max(1, count) - 30f, 200f, 380f), step = w + 30f;
            for (int o = 0; o < count; o++)
            {
                float cx = 960f + (o - (count - 1) * 0.5f) * step;
                bool win = o == n.winner;
                float cy = cy0 - (win ? 10f : 0f);
                RectTransform tk = Ticket(_noticeLayer, n.choices[o], "", "", cx, cy, w, h, o % 2 == 0 ? -1f : 1.2f, null, false, false, win);
                if (n.winner >= 0 && !win) tk.gameObject.AddComponent<CanvasGroup>().alpha = 0.5f;
                if (o < n.tally.Count)
                {
                    Image pa = Img(_noticeLayer, "pastille_nombre", "Compte");
                    pa.color = win ? TopGold : UiKit.Cream;
                    Place(pa.rectTransform, cx, cy - h * 0.5f - 42f, 64, 64);
                    TextMeshProUGUI nt = Txt(pa.rectTransform, n.tally[o].ToString(), 32, UiKit.Ink, true);
                    nt.margin = Vector4.zero;
                    Local(nt.rectTransform, 0, 0, 64, 64);
                }
                else
                {
                    var voters = new List<int>();
                    for (int p = 0; p < n.votes.Count; p++) if (n.votes[p] == o) voters.Add(p);
                    ReportSigns(f, voters, cx, cy - h * 0.5f - 34f);
                }
            }
            return cy0 + h * 0.5f + 40f;
        }

        /// <summary>Les signes des héros qui ont voté là, en rang.</summary>
        private void ReportSigns(F.FlowView f, List<int> voters, float cx, float cy)
        {
            for (int k = 0; k < voters.Count; k++)
            {
                string cls = ClassOf(f, voters[k]);
                if (cls.Length == 0) continue;
                Image sg = Img(_noticeLayer, "signe_" + cls, "Voix " + voters[k]);
                Place(sg.rectTransform, cx + (k - (voters.Count - 1) * 0.5f) * 46f, cy, 42, 42);
            }
        }

        /// <summary>Un tampon de travers : un cadre à l'encre de couleur, le mot en capitales.</summary>
        private void ReportStamp(string word, float cx, float cy, Color c)
        {
            float w = Mathf.Max(170f, word.Length * 26f + 40f), h = 64f;
            RectTransform st = UiKit.Rect("Tampon " + word, _noticeLayer);
            Place(st, cx, cy, w, h);
            st.localEulerAngles = new Vector3(0, 0, 12f);
            Image back = Img(st, "__aucun", "Fond"); back.sprite = null;
            back.color = new Color(0.96f, 0.93f, 0.86f, 0.86f);
            Local(back.rectTransform, 0, 0, w, h);
            void Edge(float x, float y, float ew, float eh) { Image e = Img(st, "__aucun", "Bord"); e.sprite = null; e.color = c; Local(e.rectTransform, x, y, ew, eh); }
            Edge(0, -h * 0.5f, w, 5f); Edge(0, h * 0.5f, w, 5f); Edge(-w * 0.5f, 0, 5f, h); Edge(w * 0.5f, 0, 5f, h);
            TextMeshProUGUI tx = Txt(st, word, 34, c, true, TextAlignmentOptions.Center, 5);
            tx.margin = Vector4.zero;
            tx.enableAutoSizing = true; tx.fontSizeMin = 16; tx.fontSizeMax = 34;
            Local(tx.rectTransform, 0, 0, w - 20f, h - 10f);
        }

        /// <summary>La phrase courte, sur une bande de papier.</summary>
        private void ReportVerdict(string text, float cy)
        {
            TextMeshProUGUI tx = Txt(_noticeLayer, KeepTogether(text), 34, UiKit.Ink, true, TextAlignmentOptions.Center);
            // un billet à la taille de sa phrase ; trop longue pour une ligne, elle en fait deux égales
            float one = tx.Measure(tx.text, 4000f, 0f).x, w = Mathf.Clamp(one <= 1110f ? one + 140f : EvenWidth(tx, tx.text, 1110f) + 70f, 620f, 1180f);
            RectTransform band = Ticket(_noticeLayer, "", "", "", 960f, cy, w, 92f, 0.4f, null);
            band.name = "Bande";
            tx.transform.SetAsLastSibling();
            tx.textWrappingMode = TextWrappingModes.Normal;
            tx.enableAutoSizing = true; tx.fontSizeMin = 18; tx.fontSizeMax = 34;
            tx.raycastTarget = false;
            Place(tx.rectTransform, 960, cy, w - 70f, 72);
        }

        /// <summary>Ce que chacun reçoit : une petite carte de papier par cadeau, le signe du héros au coin, le dessin, le nom, une ligne.</summary>
        private void ReportGifts(F.FlowView f, F.NoticeV n, float cy, int me)
        {
            int count = n.gifts.Count;
            const float h = 140f;
            float w = Mathf.Clamp(1500f / Mathf.Max(1, count) - 24f, 280f, 420f), step = w + 24f;
            for (int i = 0; i < count; i++)
            {
                F.GiftV g = n.gifts[i];
                float cx = 960f + (i - (count - 1) * 0.5f) * step;
                float tilt = i % 2 == 0 ? -0.8f : 0.9f;
                RectTransform holder = UiKit.Rect("Cadeau " + g.name, _noticeLayer);
                Place(holder, cx, cy, w, h);
                holder.localEulerAngles = new Vector3(0, 0, -tilt);
                Image shade = Img(holder, "__aucun", "Ombre"); shade.sprite = null;
                shade.color = new Color(0f, 0f, 0f, 0.3f);
                Local(shade.rectTransform, 7, 8, w, h);
                Image paper = Img(holder, "__aucun", "Papier"); paper.sprite = null;
                paper.color = g.kind == "carte" ? UiKit.Hex(0xe9dcc8) : TicketPaper;
                Local(paper.rectTransform, 0, 0, w, h);
                UiKit.InkOutline(paper.gameObject, 3f);
                float ix = -w * 0.5f + 64f;
                if (g.kind == "relique")
                {
                    Texture2D tex = RelicTex(g.id);
                    if (tex != null)
                    {
                        RectTransform rt = UiKit.Rect("Dessin", holder);
                        var ri = rt.gameObject.AddComponent<RawImage>();
                        ri.texture = tex; ri.raycastTarget = false;
                        Local(rt, ix, 0, 96, 96);
                    }
                    else ReportDisc(holder, RelicInitial(g.name), ix, UiKit.Cream);
                }
                else if (g.kind == "carte")
                {
                    Texture2D art = CardArt(g.id);
                    if (art != null)
                    {
                        Image edge = Img(holder, "__aucun", "Bord"); edge.sprite = null; edge.color = UiKit.Ink;
                        Local(edge.rectTransform, ix, 0, 110, 78);
                        RectTransform rt = UiKit.Rect("Dessin", holder);
                        var ri = rt.gameObject.AddComponent<RawImage>();
                        ri.texture = art; ri.raycastTarget = false;
                        Local(rt, ix, 0, 104, 72);
                        CardTint.Back(ri, CardTint.OfArt(g.id)); CatFace(ri, false);
                    }
                    else
                    {
                        Image fr = Img(holder, "carte_cadre_malediction", "Carte");
                        Local(fr.rectTransform, ix, 0, 72, 104);
                    }
                }
                else ReportDisc(holder, "+", ix, TopGold);
                TextMeshProUGUI nm = Txt(holder, g.name, 23, UiKit.Ink, true, TextAlignmentOptions.TopLeft);
                nm.enableAutoSizing = true; nm.fontSizeMin = 14; nm.fontSizeMax = 23;
                Local(nm.rectTransform, 50f, -h * 0.5f + 34f, w - 150f, 34);
                TextMeshProUGUI tx = Txt(holder, g.text, 18, UiKit.Ink, false, TextAlignmentOptions.TopLeft);
                tx.textWrappingMode = TextWrappingModes.Normal;
                tx.enableAutoSizing = true; tx.fontSizeMin = 12; tx.fontSizeMax = 18;
                Local(tx.rectTransform, 50f, 18f, w - 150f, h - 64f);
                string cls = ClassOf(f, g.player);
                if (cls.Length > 0)
                {
                    Image sg = Img(holder, "signe_" + cls, "Pour " + g.player);
                    Local(sg.rectTransform, -w * 0.5f + 4f, -h * 0.5f + 4f, 46, 46);
                }
            }
        }

        /// <summary>Une pastille de papier avec une lettre (une relique sans dessin, des pièces).</summary>
        private void ReportDisc(RectTransform holder, string letter, float x, Color fill)
        {
            Image ink = Img(holder, "pastille_nombre", "Bord"); ink.color = UiKit.Ink;
            Local(ink.rectTransform, x, 0, 84, 84);
            Image paper = Img(holder, "pastille_nombre", "Papier"); paper.color = fill;
            Local(paper.rectTransform, x, 0, 72, 72);
            TextMeshProUGUI t = Txt(holder, letter, 40, UiKit.Ink, true);
            t.margin = Vector4.zero;
            Local(t.rectTransform, x, 0, 84, 84);
        }
    }
}
