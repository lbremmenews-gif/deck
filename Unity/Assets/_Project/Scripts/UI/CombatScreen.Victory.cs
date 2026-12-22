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
    /// L'écran de Victoire avec son procès-verbal, refait le 9 décembre (retour de Loïc sur une capture : « je trouve cet écran trop laid,
    /// rends ça plus beau, vraiment, et plus clair aussi »). Plus de combat fantôme derrière : un vrai fond de papier. Une feuille dessinée
    /// (Art/UI/pv_feuille) avec le tampon du combat, une ligne par joueur avec le signe de sa bête, un nombre et une barre de couleur par
    /// mesure (la barre se lit contre la plus grande valeur de la colonne : le jeu compare, il ne désigne personne), ma ligne surlignée,
    /// une colonne à part pour le billet de la Taupe (il ne se pose plus sur un nom), et la Taupe qui dit quoi faire.
    /// Maquette et images : Docs/maquette-vfx/victoire.js (mêmes positions, repère de la scène 1920 x 1080).
    /// </summary>
    public sealed partial class CombatScreen
    {
        /// <summary>Pour le test : le nouvel écran est dessiné ; lignes du procès-verbal ; la phrase de la Taupe ; où le billet se pose.</summary>
        public bool DebugVictorySheet;
        public int DebugVictoryRows;
        public string DebugVictoryLine = "";
        public Vector2 DebugVictoryNoteAt;
        /// <summary>Pour le test : la boîte (x, y, largeur, hauteur) de chaque morceau de l'écran, pour vérifier que rien ne se chevauche.</summary>
        public readonly Dictionary<string, Rect> DebugVictoryBoxes = new Dictionary<string, Rect>();

        private static readonly Color PvGrey = UiKit.Hex(0x6e675b), PvDarkRed = UiKit.Hex(0x8a2c22), PvPale = UiKit.Hex(0xf1dc9c), PvSheet = UiKit.Hex(0xf8f2e0);

        private sealed class PvCol
        {
            public int stat; public string icon, label, sub, title, tip; public Color bar;
        }

        /// <summary>« à Le Rat » devient « au Rat », « à Les … » « aux … » ; un pseudo reste « à Maëlle » ; « Toi » devient « à toi ».</summary>
        private static string ToWhom(string name)
        {
            if (string.IsNullOrEmpty(name)) return "à quelqu'un";
            if (name == "Toi") return "à toi";
            if (name.StartsWith("Le ", StringComparison.Ordinal)) return "au " + name.Substring(3);
            if (name.StartsWith("Les ", StringComparison.Ordinal)) return "aux " + name.Substring(4);
            if (name.StartsWith("La ", StringComparison.Ordinal)) return "à la " + name.Substring(3);
            if (name.StartsWith("L'", StringComparison.Ordinal)) return "à l'" + name.Substring(2);
            return "à " + name;
        }

        private static List<PvCol> PvColumns(F.FightReportV r)
        {
            var cols = new List<PvCol>
            {
                new PvCol { stat = 0, icon = "picto_epee", label = "DÉGÂTS", title = "Dégâts", sub = "aux anges", bar = UiKit.Red, tip = "Tous les dégâts que ses cartes ont faits aux anges pendant ce combat." },
                new PvCol { stat = 1, icon = "picto_bouclier", label = "AIDE", title = "Aide", sub = "donnée aux autres", bar = UiKit.Green, tip = "L'Armure et les soins que ses cartes ont donnés à un autre héros." },
                new PvCol { stat = 2, icon = "picto_coeur", label = "PV PERDUS", title = "PV perdus", sub = "", bar = PvDarkRed, tip = "Les points de vie qu'il a perdus pendant ce combat." },
                new PvCol { stat = 3, icon = "picto_main", label = "CARTES", title = "Cartes", sub = "jouées", bar = UiKit.Blue, tip = "Le nombre de cartes qu'il a jouées pendant ce combat." },
                new PvCol { stat = 4, icon = "picto_eclair", label = "ÉNERGIE", title = "Énergie non dépensée", sub = "non dépensée", bar = UiKit.Ochre, tip = "L'énergie qu'il lui restait à la fin de ses tours, sans l'avoir jouée." },
            };
            // « a fait attendre » et « a couvert » (le héros montré du doigt par la Main de Dieu) : seulement quand une valeur n'est pas nulle
            if (r.rows.Any(x => x.heldUp != 0)) cols.Add(new PvCol { stat = 5, icon = "picto_inconnu", label = "ATTENTE", title = "A fait attendre", sub = "a fait attendre", bar = PvGrey, tip = "Les tours où la table l'a attendu." });
            if (r.rows.Any(x => x.cover != 0)) cols.Add(new PvCol { stat = 6, icon = "picto_casque", label = "A COUVERT", title = "A couvert", sub = "le héros visé", bar = UiKit.Green, tip = "L'Armure, les soins et les Gardes donnés au héros que la Main de Dieu visait seul." });
            return cols;
        }

        private static int PvValue(F.FightRowV row, int stat)
        {
            switch (stat)
            {
                case 0: return row.damage;
                case 1: return row.help;
                case 2: return row.hpLost;
                case 3: return row.cards;
                case 4: return row.energyLeft;
                case 5: return row.heldUp;
                default: return row.cover;
            }
        }

        private void PvBox(string key, float x, float y, float w, float h) => DebugVictoryBoxes[key] = new Rect(x, y, w, h);

        /// <summary>Une image du kit, ou à défaut un aplat de la couleur donnée (tant que la bibliothèque d'images n'a pas été reconstruite).</summary>
        private Image PvImg(Transform parent, string sprite, string name, Color fallback)
        {
            Image im = Img(parent, sprite, name);
            if (im.sprite == null) im.color = fallback;
            return im;
        }

        /// <summary>Pour le test : la ligne « Sang versé » de la feuille de Victoire (vide : personne ne s'est blessé avec ses propres cartes).</summary>
        public string DebugVictoryBled = "";

        /// <summary>Choix de Loïc du 9 décembre : après un combat gagné, la moitié des PV que ses propres cartes ont coûtés à un héros lui revient.
        /// La ligne le dit pour chaque héros concerné : « Sang versé par tes cartes : 6, rendu : 3 ».</summary>
        private string BledLine(F.FlowView f, F.RewardV r, int me)
        {
            if (r == null || r.selfBled == null || r.selfBled.Count == 0) return "";
            var parts = new List<string>();
            for (int i = 0; i < r.selfBled.Count; i++)
            {
                if (r.selfBled[i] <= 0) continue;
                int back = i < r.bledBack.Count ? r.bledBack[i] : 0;
                parts.Add((i == me ? "toi" : ClueName(f, i, me)) + " " + r.selfBled[i] + ", rendu " + back);
            }
            if (parts.Count == 0) return "";
            // à trois ou quatre noms, la phrase sur les coups des anges faisait tomber la ligne à la plus petite taille : elle ne sort
            // qu'à un ou deux noms (elle reste dans la bulle de la vie de la table)
            return "Sang versé par ses propres cartes : " + string.Join("  ·  ", parts) + (parts.Count <= 2 ? ". Les coups des anges, eux, ne sont jamais rendus." : ".");
        }

        /// <summary>
        /// Premier écran de Victoire, en mode enquête : le procès-verbal du combat, puis le billet de la Taupe qui vole de sa carte vers la
        /// colonne « piste » de celui qui le reçoit. Si c'est moi, la Taupe me lit ma piste.
        /// </summary>
        private bool DrawVictoryReport(F.FlowView f, F.RewardV r, Action next)
        {
            if (f == null || !f.clues || f.reports.Count == 0 || _v == null) return false;
            F.FightReportV rep = f.reports[f.reports.Count - 1];
            int me = _v.playerId;
            if (_pvNumber != rep.number) { _pvNumber = rep.number; _pvShownAt = Now; }
            float t0 = _pvShownAt;
            DebugPvShown = true; DebugVictorySheet = true; DebugVictoryBoxes.Clear();

            PaperBack(_phase);
            TitleRibbon("VICTOIRE", 120, 640, 76, UiKit.Ochre, UiKit.Ink, 46);
            PvBox("ruban", 640, 82, 640, 76);

            // à gauche du ruban : la vie de la table ; à droite : les pièces gagnées
            int hp = f.seats.Sum(s => Mathf.Max(0, s.hp)), hpMax = f.seats.Sum(s => s.maxHp);
            Image heart = Img(_phase, "picto_coeur", "Vie de la table");
            Place(heart.rectTransform, 408, 122, 36, 36);
            heart.raycastTarget = true;
            const string lifeTip = "Les PV de tous les héros réunis. La vie perdue ne revient qu'au Carole Hotel, par une fiole ou un événement. Exception : la moitié des PV coûtés par tes propres cartes revient si le combat est gagné.";
            TipOnText(heart.rectTransform, "La vie de la table", lifeTip);
            TextMeshProUGUI life = Txt(_phase, hp + " / " + hpMax, 26, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft);
            PlaceTL(life.rectTransform, 434, 94, 190, 34);
            life.enableAutoSizing = true; life.fontSizeMin = 16; life.fontSizeMax = 26;
            TextMeshProUGUI lifeSub = Txt(_phase, "vie de la table", 16, PvGrey, false, TextAlignmentOptions.MidlineLeft);
            lifeSub.fontStyle = FontStyles.Italic;
            PlaceTL(lifeSub.rectTransform, 434, 126, 190, 24);
            PvBox("vie", 390, 94, 234, 56);
            if (r.goldGained > 0)
            {
                Image coin = Img(_phase, "pastille_compte", "Pièce");
                Place(coin.rectTransform, 1349, 122, 30, 30);
                coin.color = UiKit.Ochre;
                TextMeshProUGUI g = Txt(_phase, "+" + r.goldGained + " PIÈCES", 25, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft, 4);
                PlaceTL(g.rectTransform, 1376, 105, 260, 34);
                PvBox("pieces", 1334, 105, 302, 34);
            }
            string bled = BledLine(f, r, me);
            DebugVictoryBled = bled;
            TextMeshProUGUI flavour = Txt(_phase, bled.Length > 0 ? bled : "Les anges retombent en papier. La vie perdue ne revient qu'au Carole Hotel.", 21, UiKit.Ink, false, TextAlignmentOptions.Center);
            flavour.textWrappingMode = TextWrappingModes.NoWrap;
            flavour.fontStyle = FontStyles.Italic;
            flavour.enableAutoSizing = true; flavour.fontSizeMin = 15; flavour.fontSizeMax = 21;
            Place(flavour.rectTransform, 960, 188, 1400, 30);
            PvBox("phrase", 260, 173, 1400, 30);

            // ------------------------------------------------------------------ la feuille
            List<PvCol> cols = PvColumns(rep);
            int nc = cols.Count, nr = rep.rows.Count;
            DebugReportCols = nc; DebugVictoryRows = nr;
            const float SX = 280f, SY = 220f, FW = 1360f, RowH = 58f;
            float FH = 520f + (nr - 4) * RowH;
            Image shade = Img(_phase, "__aucun", "Ombre de la feuille"); shade.sprite = null; shade.color = new Color(0.114f, 0.102f, 0.137f, 0.18f);
            PlaceTL(shade.rectTransform, SX + 16f, SY + 18f, FW - 14f, FH - 14f);
            Image sheet = PvImg(_phase, "pv_feuille", "Procès-verbal", PvSheet);
            PlaceTL(sheet.rectTransform, SX, SY, FW, FH);
            if (sheet.sprite == null) UiKit.InkOutline(sheet.gameObject, 3f);
            sheet.raycastTarget = true;   // la feuille arrête les clics : rien ne se joue dessous
            PvBox("feuille", SX, SY, FW, FH);

            TextMeshProUGUI head = Txt(_phase, "Procès-verbal", 40, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft);
            PlaceTL(head.rectTransform, SX + 56f, SY + 36f, 520f, 52f);
            TextMeshProUGUI sub = Txt(_phase, "ce que chacun a fait pendant ce combat", 20, PvGrey, false, TextAlignmentOptions.MidlineLeft);
            sub.fontStyle = FontStyles.Italic;
            PlaceTL(sub.rectTransform, SX + 60f, SY + 86f, 700f, 28f);
            // le tampon rouge du combat, un peu de travers, entièrement dans la feuille
            Image stamp = PvImg(_phase, "pv_tampon", "Tampon du combat", new Color(0, 0, 0, 0));
            Place(stamp.rectTransform, SX + FW - 190f, SY + 70f, 250f, 80f);
            stamp.rectTransform.localEulerAngles = new Vector3(0, 0, 4f);
            TextMeshProUGUI st = Txt(stamp.rectTransform, "COMBAT N° " + rep.number, 24, UiKit.Red, true, TextAlignmentOptions.Center, 3);
            Local(st.rectTransform, 0, 0, 220f, 50f);
            st.enableAutoSizing = true; st.fontSizeMin = 14; st.fontSizeMax = 24;
            PvBox("tampon", SX + FW - 320f, SY + 26f, 260f, 88f);

            // les colonnes : picto, mot, précision ; puis la colonne du billet
            const float nameW = 300f, pisteW = 120f;
            float x0 = SX + 30f, colW = (FW - 60f - nameW - pisteW) / nc;
            float barW = Mathf.Min(110f, colW - 66f);
            float headY = SY + 152f, row0 = SY + 262f;
            float px = x0 + nameW + colW * nc + pisteW * 0.5f;
            for (int c = 0; c < nc; c++)
            {
                PvCol col = cols[c];
                float cx = x0 + nameW + colW * (c + 0.5f);
                Image ic = Img(_phase, col.icon, "Colonne " + col.label);
                Place(ic.rectTransform, cx, headY, 40f, 40f);
                ic.raycastTarget = true;
                TipOnText(ic.rectTransform, col.title, col.tip);
                TextMeshProUGUI hl = Txt(_phase, col.label, 17, UiKit.Ink, true, TextAlignmentOptions.Center, 2);
                Place(hl.rectTransform, cx, headY + 32f, colW - 6f, 24f);
                hl.enableAutoSizing = true; hl.fontSizeMin = 11; hl.fontSizeMax = 17;
                if (!string.IsNullOrEmpty(col.sub))
                {
                    TextMeshProUGUI hs = Txt(_phase, col.sub, 15, PvGrey, false, TextAlignmentOptions.Center);
                    hs.fontStyle = FontStyles.Italic;
                    Place(hs.rectTransform, cx, headY + 53f, colW - 4f, 22f);
                    hs.enableAutoSizing = true; hs.fontSizeMin = 10; hs.fontSizeMax = 15;
                }
            }
            Image pi = PvImg(_phase, "pv_billet", "Colonne piste", TicketPaper);
            Place(pi.rectTransform, px, headY, 50f, 35f);
            TextMeshProUGUI ph = Txt(_phase, "PISTE", 17, UiKit.Ink, true, TextAlignmentOptions.Center, 2);
            Place(ph.rectTransform, px, headY + 32f, pisteW - 6f, 24f);
            TextMeshProUGUI ps = Txt(_phase, "de la Taupe", 15, PvGrey, false, TextAlignmentOptions.Center);
            ps.fontStyle = FontStyles.Italic;
            Place(ps.rectTransform, px, headY + 53f, pisteW - 4f, 22f);
            InkStroke(_phase, x0 + 6f, headY + 74f, FW - 72f, 3f, 0f);

            // les lignes : signe de la bête, nom, puis pour chaque mesure le nombre et sa barre
            int[] maxs = new int[nc];
            for (int c = 0; c < nc; c++) maxs[c] = Mathf.Max(1, rep.rows.Max(x => PvValue(x, cols[c].stat)));
            var rowGroups = new List<CanvasGroup>();
            var rowRects = new List<RectTransform>();
            var numbers = new List<(TextMeshProUGUI t, int v, int row)>();
            var bars = new List<(RectTransform rt, float w, int row)>();
            // polir (21 décembre, jeu « trop austère ») : une petite couronne dorée se pose au bout de la meilleure barre des colonnes
            // où être premier est un mérite (dégâts, aide, a couvert), seulement s'il n'y a qu'un premier
            var crowns = new List<RectTransform>();
            float noteY = -1f;
            for (int i = 0; i < nr; i++)
            {
                F.FightRowV row = rep.rows[i];
                float ry = row0 + i * RowH;
                RectTransform line = UiKit.Rect("Ligne " + i, _phase);
                UiKit.Stretch(line);
                rowGroups.Add(line.gameObject.AddComponent<CanvasGroup>());
                rowRects.Add(line);
                if (row.player == me)
                {
                    Image mine = PvImg(line, "pv_toi", "Ma ligne", new Color(PvPale.r, PvPale.g, PvPale.b, 0.75f));
                    Place(mine.rectTransform, SX + FW * 0.5f, ry, FW - 60f, RowH + 4f);
                }
                string cls = ClassOf(f, row.player);
                if (!string.IsNullOrEmpty(cls))
                {
                    Image sign = Img(line, "signe_" + cls, "Signe");
                    Place(sign.rectTransform, x0 + 46f, ry, 48f, 48f);
                }
                TextMeshProUGUI nm = Txt(line, ClueName(f, row.player, me), 27, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft);
                nm.enableAutoSizing = true; nm.fontSizeMin = 15; nm.fontSizeMax = 27;
                PlaceTL(nm.rectTransform, x0 + 84f, ry - 20f, nameW - 92f, 40f);
                for (int c = 0; c < nc; c++)
                {
                    float cx = x0 + nameW + colW * (c + 0.5f);
                    int v = PvValue(row, cols[c].stat);
                    float left = cx - (barW + 62f) * 0.5f;   // le nombre (56 de large) puis 6 d'écart puis la barre : le tout centré dans la colonne
                    TextMeshProUGUI vt = Txt(line, v.ToString(), 28, UiKit.Ink, true, TextAlignmentOptions.MidlineRight);
                    PlaceTL(vt.rectTransform, left, ry - 20f, 56f, 40f);
                    vt.enableAutoSizing = true; vt.fontSizeMin = 16; vt.fontSizeMax = 28;
                    numbers.Add((vt, v, i));
                    Image rail = Img(line, "__aucun", "Rail"); rail.sprite = null; rail.color = new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.25f);
                    PlaceTL(rail.rectTransform, left + 62f, ry - 1f, barW, 2f);
                    if (v > 0)
                    {
                        float w = Mathf.Max(8f, barW * v / maxs[c]);
                        Image bar = PvImg(line, "pv_barre", "Barre", Color.white);
                        bar.color = cols[c].bar;
                        RectTransform brt = bar.rectTransform;
                        brt.anchorMin = brt.anchorMax = new Vector2(0f, 1f);
                        brt.pivot = new Vector2(0f, 0.5f);          // elle pousse depuis la gauche
                        brt.sizeDelta = new Vector2(w, 14f);
                        brt.anchoredPosition = new Vector2(left + 62f, -ry);
                        bars.Add((brt, w, i));
                        int st0 = cols[c].stat;
                        if ((st0 == 0 || st0 == 1 || st0 == 6) && v == maxs[c] && rep.rows.Count(x => PvValue(x, st0) == v) == 1)
                        {
                            Image cr = Img(line, "picto_couronne", "Couronne du meilleur");
                            if (cr.sprite != null)
                            {
                                Place(cr.rectTransform, left + 62f + w - 10f, ry - 17f, 18f, 18f);
                                cr.rectTransform.localScale = Vector3.zero;
                                crowns.Add(cr.rectTransform);
                            }
                            else cr.enabled = false;
                        }
                    }
                }
                if (i < nr - 1)
                {
                    Image sep = Img(_phase, "__aucun", "Filet"); sep.sprite = null; sep.color = new Color(PvGrey.r, PvGrey.g, PvGrey.b, 0.35f);
                    PlaceTL(sep.rectTransform, x0 + 6f, ry + RowH * 0.5f - 1f, FW - 72f, 1.5f);
                }
                if (row.player == rep.holder) noteY = ry;
            }

            // ------------------------------------------------------------------ la Taupe, sa bulle et son billet
            const float MoleX = 420f, MoleY = 884f, BX = 530f, BY = 786f, BW = 980f, BH = 200f;
            BigCard(_phase, FlipNamed("taupe"), Deck.Vfx.CardFlipbook.Columns, Deck.Vfx.CardFlipbook.Rows, 12, 12f, MoleX, MoleY, 150f, 234f, 3f);
            PvBox("taupe", MoleX - 82f, MoleY - 124f, 164f, 248f);
            RectTransform bubble = UiKit.Rect("Bulle de la Taupe", _phase);
            UiKit.Stretch(bubble);
            CanvasGroup bubbleCg = bubble.gameObject.AddComponent<CanvasGroup>();
            Image bsh = Img(bubble, "__aucun", "Ombre de la bulle"); bsh.sprite = null; bsh.color = new Color(0.114f, 0.102f, 0.137f, 0.16f);
            PlaceTL(bsh.rectTransform, BX + 48f, BY + 16f, BW - 48f, BH - 16f);
            Image bub = PvImg(bubble, "pv_bulle", "Bulle", PvSheet);
            PlaceTL(bub.rectTransform, BX, BY, BW, BH);
            if (bub.sprite == null) UiKit.InkOutline(bub.gameObject, 3f);
            PvBox("bulle", BX, BY, BW, BH);

            bool mineNote = rep.holder == me;
            F.FicheV piste = mineNote ? f.fiches.LastOrDefault(x => x.kind == 3 && !x.nightly && x.answer == rep.number) : null;
            string title, body, extra = "";
            if (rep.holder < 0)
            {
                title = "La Taupe a fouillé ce combat… et n'a rien trouvé.";
                body = "Pas de piste cette fois. La feuille reste dans le carnet de chacun.";
            }
            else if (mineNote)
            {
                title = "La Taupe t'a glissé une piste.";
                body = piste != null ? "« " + FicheBody(piste) + " »" : "Elle est dans ton carnet.";
                extra = "Dis-la à voix haute… ou raconte autre chose. Attention : elle peut être fausse.";
                // le possédé : sa piste a une version piégée, qu'il pourra montrer au tableau d'enquête (journal « piege_pret »)
                if (piste != null && !string.IsNullOrEmpty(piste.trap)) extra = "Montrée piégée, elle dira : « " + FicheBody(new F.FicheV { kind = 3, text = piste.trap }) + " »";
            }
            else
            {
                title = "La Taupe a glissé une piste " + ToWhom(ClueName(f, rep.holder, me)) + ".";
                body = "À lui de la dire à voix haute… ou de mentir.";
                extra = "Attention : la piste elle-même peut être fausse. Vérifiez sur le procès-verbal.";
            }
            DebugVictoryLine = title;
            TextMeshProUGUI tt = Txt(bubble, title, 31, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft);
            PlaceTL(tt.rectTransform, BX + 70f, BY + 30f, BW - 110f, 46f);
            tt.enableAutoSizing = true; tt.fontSizeMin = 18; tt.fontSizeMax = 31;
            if (mineNote && piste != null)
            {
                // ma piste : en gras, à l'encre rouge, sur deux lignes au plus
                TextMeshProUGUI bt = Txt(bubble, body, 25, PvDarkRed, true, TextAlignmentOptions.TopLeft);
                bt.textWrappingMode = TextWrappingModes.Normal;
                bt.enableAutoSizing = true; bt.fontSizeMin = 15; bt.fontSizeMax = 25;
                PlaceTL(bt.rectTransform, BX + 70f, BY + 80f, BW - 110f, 66f);
                TextMeshProUGUI et = Txt(bubble, extra, 19, UiKit.Ink, false, TextAlignmentOptions.MidlineLeft);
                et.fontStyle = FontStyles.Italic;
                et.enableAutoSizing = true; et.fontSizeMin = 13; et.fontSizeMax = 19;
                PlaceTL(et.rectTransform, BX + 70f, BY + 150f, BW - 110f, 28f);
            }
            else
            {
                TextMeshProUGUI bt = Txt(bubble, body, 23, UiKit.Ink, false, TextAlignmentOptions.MidlineLeft);
                bt.fontStyle = FontStyles.Italic;
                bt.enableAutoSizing = true; bt.fontSizeMin = 14; bt.fontSizeMax = 23;
                PlaceTL(bt.rectTransform, BX + 70f, BY + 94f, BW - 110f, 34f);
                if (extra.Length > 0)
                {
                    TextMeshProUGUI et = Txt(bubble, extra, 23, UiKit.Ink, false, TextAlignmentOptions.MidlineLeft);
                    et.fontStyle = FontStyles.Italic;
                    et.enableAutoSizing = true; et.fontSizeMin = 14; et.fontSizeMax = 23;
                    PlaceTL(et.rectTransform, BX + 70f, BY + 128f, BW - 110f, 34f);
                }
            }

            // le billet : il part de la carte de la Taupe et se pose dans la colonne « piste », sur la ligne de celui qui le reçoit
            RectTransform note = null;
            Vector2 from = new Vector2(MoleX + 30f, MoleY - 60f), to = new Vector2(px, noteY);
            if (rep.holder >= 0 && noteY > 0f)
            {
                Image ni = PvImg(_phase, "pv_billet", "Billet de la Taupe", TicketPaper);
                note = ni.rectTransform;
                Place(note, from.x, from.y, 72f, 51f);
                if (ni.sprite == null) UiKit.InkOutline(ni.gameObject, 2f);
                DebugVictoryNoteAt = to;
                PvBox("billet", to.x - 36f, to.y - 26f, 72f, 52f);
            }

            // ------------------------------------------------------------------ la mise en scène : les lignes arrivent une à une, les nombres montent, le billet vole
            float rowsDone = 0.25f + nr * 0.12f + 0.55f, flyAt = rowsDone + 0.15f, flyLife = 0.9f;
            _mapAnim.Add((now, stp) =>
            {
                float t = now - t0;
                for (int i = 0; i < rowGroups.Count; i++)
                {
                    if (rowGroups[i] == null) continue;
                    float u = Mathf.Clamp01((t - 0.25f - i * 0.12f) / 0.22f);
                    rowGroups[i].alpha = u;
                    rowRects[i].anchoredPosition = new Vector2(-24f * (1f - u) * (1f - u), 0f);
                }
                foreach (var n in numbers)
                {
                    if (n.t == null) continue;
                    float u = Mathf.Clamp01((t - 0.3f - n.row * 0.12f) / 0.5f);
                    float e = 1f - (1f - u) * (1f - u);
                    n.t.text = Mathf.RoundToInt(n.v * e).ToString();
                }
                foreach (var b in bars)
                {
                    if (b.rt == null) continue;
                    float u = Mathf.Clamp01((t - 0.3f - b.row * 0.12f) / 0.5f);
                    float e = 1f - (1f - u) * (1f - u);
                    b.rt.sizeDelta = new Vector2(Mathf.Max(0.01f, b.w * e), 14f);
                }
                foreach (RectTransform cr in crowns)
                {
                    if (cr == null) continue;
                    float u = Mathf.Clamp01((t - rowsDone + 0.1f) / 0.2f);
                    float k = u <= 0f ? 0f : u < 1f ? Mathf.Lerp(1.8f, 1f, u * u) : 1f;
                    cr.localScale = new Vector3(k, k, 1f);
                    cr.localEulerAngles = new Vector3(0, 0, -8f * (1f - u) + 6f);
                }
                if (bubbleCg != null) bubbleCg.alpha = Mathf.Clamp01((t - rowsDone + 0.2f) / 0.3f);
                if (note != null)
                {
                    float u = Mathf.Clamp01((t - flyAt) / flyLife);
                    float e = u * u * (3f - 2f * u);
                    Vector2 p = Vector2.Lerp(from, to, e) + new Vector2(0f, -Mathf.Sin(e * Mathf.PI) * 90f);
                    note.anchoredPosition = new Vector2(p.x, -p.y);
                    note.localEulerAngles = new Vector3(0, 0, Mathf.Sin(now * 9f) * (1f - e) * 14f - 7f * e);
                    note.localScale = Vector3.one * (t < flyAt ? 0f : 1f);
                }
            });
            if (note != null) At(t0 + flyAt, () => Sfx.Play("onglet", 0.7f, 1.2f));

            SuiteTab(_phase, "suite", next, false, false);
            PvBox("suite", 1740f, 890f, 190f, 152f);
            return true;
        }
    }
}
