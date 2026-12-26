using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;
using FK = Deck.Rules.Flow.IntentKind;

namespace Deck.UI
{
    /// <summary>
    /// Les paquets de cartes (demande de Loïc du 8 décembre : « les récompenses pourraient être un pack de plusieurs cartes, sinon on n'a
    /// pas le sentiment de construire un deck »). Après un combat, trois paquets côte à côte : le nom du style, l'étiquette « TON STYLE »,
    /// la phrase du style, ses cartes et un bouton PRENDRE. La ligne du ruban dit combien de cartes entrent
    /// et combien de cartes de base sortent. (La ligne de la Maîtrise dessous est retirée : Loïc, 11 décembre, « personne n'aime ça ».)
    /// Refait le 24 décembre (polissage) : le bilan des dégâts, déjà lu sur la feuille d'avant, ne reste plus au-dessus des paquets ; chaque
    /// paquet est une grande feuille à bandeau de couleur (l'ocre pour « ton style »), et les textes ont enfin la place de respirer.
    /// Ses cartes ne sont plus trois cartes en miniature, au texte illisible sans survol : une ligne chacune, le dessin à gauche, le nom et
    /// ce qu'elle fait à droite, en grand. C'est le premier vrai choix d'une partie : il se lit d'un coup d'œil.
    /// Un souvenir seul (partie complète, événements) garde l'écran d'avant : la carte choisie s'ajoute au deck.
    /// Vue : RewardV.packs, packSize, packRemove, took, gone (Docs/COMBAT.md, « Construire son deck »).
    /// </summary>
    public sealed partial class CombatScreen
    {
        /// <summary>Pour le test : paquets dessinés, cartes dessinées dedans, la phrase du ruban.</summary>
        public int DebugPacks, DebugPackCards;
        public string DebugPackLine = "", DebugTookLine = "";

        private static string Plural(int n, string one, string many) => n + " " + (n > 1 ? many : one);

        private void SouvenirRibbon() => TitleRibbon("UN SOUVENIR REVIENT", 134, 820, 76, UiKit.Ochre, UiKit.Ink, 40);

        /// <summary>Le titre de l'écran et ce qui entre et sort du deck, en une ligne.</summary>
        private void RewardRibbon(F.RewardV r, bool packs)
        {
            if (packs) TitleRibbon("CHOISIS UN PAQUET", 134, 820, 76, UiKit.Ochre, UiKit.Ink, 40);
            else SouvenirRibbon();
            string sub = "Choisis une carte à ajouter à ton deck";
            if (packs)
            {
                sub = "Ses " + r.packSize + " cartes entrent dans ton deck";
                // « Le Tri » : quand il ne reste plus assez de cartes de base en double, le joueur choisit lui-même ce qui sort
                int sort = r.packs.Count > 0 ? r.packs.Max(x => x.sort) : 0;
                if (r.packRemove > 0 && sort >= r.packRemove) sub += ", " + (r.packRemove > 1 ? r.packRemove + " cartes en sortent : tu choisis lesquelles" : "une carte en sort : tu choisis laquelle");
                else if (r.packRemove > 0 && sort > 0) sub += ", " + r.packRemove + " cartes en sortent, dont " + sort + " à ton choix";
                else if (r.packRemove > 0) sub += ", " + (r.packRemove > 1 ? r.packRemove + " cartes de base en sortent" : "une carte de base en sort");
            }
            DebugPackLine = sub;
            TextMeshProUGUI rs = Txt(_phase, sub + ".", 25, UiKit.Cream, false);
            Place(rs.rectTransform, 960, 202, 1360, 36);
            rs.enableAutoSizing = true; rs.fontSizeMin = 17; rs.fontSizeMax = 25; rs.textWrappingMode = TextWrappingModes.NoWrap;
        }

        /// <summary>Tests : combien de paquets portent une ligne « Va avec ton deck », et la première.</summary>
        public int DebugPackLinks;
        public string DebugPackLinkLine = "";

        /// <summary>Les cartes de mon deck citées par les cartes du paquet, sans doublon.</summary>
        private static List<string> PackLinks(F.PackV p) => p.cards.SelectMany(c => GoesWithNames(c.goesWith)).Distinct().ToList();

        /// <summary>« Va avec ton deck : A, B, C. » : les cartes de mon deck citées par les cartes du paquet (cinq noms au plus).</summary>
        private static string PackGoesWith(F.PackV p)
        {
            List<string> names = PackLinks(p);
            if (names.Count == 0) return "";
            return "Va avec ton deck : " + string.Join(", ", names.Take(5)) + (names.Count > 5 ? "…" : ".");
        }

        /// <summary>Tests : la largeur d'une colonne de paquet (600 à trois ; moins au-delà, pour tenir dans l'écran).</summary>
        public float DebugPackColumn;

        // la feuille d'un paquet : sa hauteur, puis ce qu'elle porte, depuis son bord haut
        private const float PkTop = 304f, PkH = 616f, PkBand = 74f, PkText = 113f, PkCards = 156f, PkCardsLow = 520f, PkCardGap = 14f, PkRowMax = 110f, PkLinks = 460f, PkButton = 564f, PkSun = 46f, PkInset = 16f;
        private static readonly Color[] PkHues = { UiKit.Hex(0x2b4f8f), UiKit.Hex(0xb63c28), UiKit.Hex(0x4f7d55), UiKit.Hex(0x5b4a86) };

        /// <summary>Les paquets côte à côte, une feuille chacun.</summary>
        private void DrawPacks(F.RewardV r)
        {
            DebugPackLinks = 0; DebugPackLinkLine = "";
            RewardRibbon(r, true);
            int n = r.packs.Count;
            DebugPacks = n; DebugPackCards = 0;
            // Trois paquets : colonnes de 600. Une relique « un paquet de plus » en donne quatre ou plus (retour de Loïc, 10 déc. :
            // « ça dépassait de l'écran, on ne voyait rien ») : les colonnes se resserrent pour tenir entre x 60 et 1860, et tout ce
            // qu'elles portent (nom, phrase, cartes, bouton) rétrécit avec elles.
            float colStep = Mathf.Min(600f, 1800f / Mathf.Max(1, n));
            float sheetW = colStep - 16f, inner = sheetW - 34f;
            // la ligne « Va avec ton deck » sous un seul paquet suffit à tasser les cartes de tous : les quatre feuilles restent alignées
            bool links = r.packs.Any(x => PackLinks(x).Count > 0);
            int most = Mathf.Max(3, r.packs.Count > 0 ? r.packs.Max(x => x.cards.Count) : 3);
            float low = links ? PkLinks - 18f : PkCardsLow;
            float rowH = Mathf.Min(PkRowMax, (low - PkCards - PkCardGap * (most - 1)) / most), rowStep = rowH + PkCardGap;
            DebugPackColumn = colStep;
            // toutes les feuilles d'abord, les cartes ensuite : l'éclat d'une carte rare passe sous les cartes mais reste devant sa feuille
            int hue = 0;
            for (int i = 0; i < n; i++)
            {
                Color c = r.packs[i].mine ? UiKit.Ochre : PkHues[hue++ % PkHues.Length];
                PackSheet(r.packs[i], 960f + (i - (n - 1) * 0.5f) * colStep, sheetW, inner, c);
            }
            var arrivals = new List<(RectTransform, float, string, string)>();
            for (int i = 0; i < n; i++)
            {
                F.PackV p = r.packs[i];
                float cx = 960f + (i - (n - 1) * 0.5f) * colStep;
                // ses cartes, l'une sous l'autre
                int m = p.cards.Count;
                float mid = PkTop + (PkCards + low) * 0.5f;
                for (int c = 0; c < m; c++)
                {
                    F.CardV o = p.cards[c];
                    float cy = mid + (c - (m - 1) * 0.5f) * rowStep;
                    if (c > 0)
                    {
                        Image rule = Img(_phase, "__aucun", "Filet"); rule.sprite = null; rule.color = UiKit.Hex(0xcdbf9f); rule.raycastTarget = false;
                        Place(rule.rectTransform, cx, cy - rowStep * 0.5f, inner - 8f, 2f);
                    }
                    RectTransform row = PackRow("Paquet " + i + " carte " + o.name, o, cx + PkInset * 0.5f, cy, inner - PkInset, rowH); // le soleil du coût dépasse à gauche : il ne touche pas le bord de la feuille
                    arrivals.Add((row, 1f, o.rarity, o.id + "#" + i + "#" + c));
                    DebugPackCards++;
                }
                int idx = i;
                // « Le Tri » : si ce paquet demande de choisir les cartes qui sortent, « PRENDRE » ouvre l'écran du Tri (CombatScreen.Tri.cs)
                Button take = KitButton(_phase, p.mine ? "bouton_jaune" : "bouton_creme", "PRENDRE", cx, PkTop + PkButton, Mathf.Min(280f, inner - 20f), 62, 25, UiKit.Ink, () => TakePackClicked(p));
                DebugTarget("reward:" + idx, take.targetGraphic);
            }
            ArriveCards("paquets|" + string.Join(",", r.packs.Select(p => p.id + ":" + string.Join("+", p.cards.Select(c => c.id)))), arrivals, rowH / FaceH * 1.5f);
        }

        /// <summary>
        /// Une carte d'un paquet, en une ligne : son dessin sur la couleur de sa sorte, son coût dans le soleil, son nom et ce qu'elle fait.
        /// Un losange à la couleur de sa rareté (celle de l'étiquette des cartes) dès qu'elle est peu commune. Survolée, la bulle de ses mots.
        /// </summary>
        private RectTransform PackRow(string name, F.CardV o, float cx, float cy, float w, float h)
        {
            LoadCardFonts();
            RectTransform row = UiKit.Rect(name, _phase);
            Place(row, cx, cy, w, h);
            Image hit = Img(row, "__aucun", "Survol"); hit.sprite = null; hit.color = Color.clear; hit.raycastTarget = true;
            UiKit.Stretch(hit.rectTransform);
            RectTransform ink = UiKit.Rect("Ligne", row);
            Local(ink, 0f, 0f, w, h);
            float aw = Mathf.Round(h * 324f / 224f), left = -w * 0.5f;
            Texture2D art = CardArt(ShadowArtId(ForgeArtId(o.id), o));
            if (art != null)
            {
                RectTransform ar = UiKit.Rect("Illustration", ink);
                Local(ar, left + aw * 0.5f, 0f, aw, h);
                RawImage pic = ar.gameObject.AddComponent<RawImage>();
                pic.texture = art; pic.raycastTarget = false;
                CardTint.Back(pic, CardTint.Of(o.kind));
                CatFace(pic, false);
            }
            else
            {
                Image pic = Img(ink, "picto_" + (string.IsNullOrEmpty(o.glyph) ? "etoile" : o.glyph), "Picto"); pic.raycastTarget = false;
                Local(pic.rectTransform, left + aw * 0.5f, 0f, h * 0.9f, h * 0.9f);
            }
            Image sun = Img(ink, "paquet_cout", "Coût"); sun.raycastTarget = false;
            Local(sun.rectTransform, left + 8f, -h * 0.5f + 8f, PkSun, PkSun);
            TextMeshProUGUI cost = Txt(sun.rectTransform, o.cost.ToString(), 25, UiKit.Ink, true);
            if (_cardTextBoldFont != null) cost.font = _cardTextBoldFont;
            UiKit.Stretch(cost.rectTransform); cost.raycastTarget = false;

            float tx = left + aw + 20f, tw = w * 0.5f - tx;
            Color? rar = RarityTint(o.rarity, out _);
            bool gem = rar.HasValue && RarityRank(o.rarity) >= 1;
            TextMeshProUGUI title = Txt(ink, o.name, 30, UiKit.Ink, _cardTitleFont == null, TextAlignmentOptions.Left);
            if (_cardTitleFont != null) title.font = _cardTitleFont;
            float titleW = tw - (gem ? 30f : 0f);
            Local(title.rectTransform, tx + titleW * 0.5f, -h * 0.5f + 16f, titleW, 36f);
            title.enableAutoSizing = true; title.fontSizeMin = 18; title.fontSizeMax = 30; title.textWrappingMode = TextWrappingModes.NoWrap;
            title.raycastTarget = false;
            if (gem)
            {
                Image d = Img(ink, "paquet_losange", "Rareté"); d.color = rar.Value; d.raycastTarget = false;
                Local(d.rectTransform, w * 0.5f - 13f, -h * 0.5f + 17f, 26f, 26f);
            }
            float bodyH = h - 38f;
            TextMeshProUGUI body = Txt(ink, GrownInk(BoldKeywords(o.text), o.textBase, o.text), 23, UiKit.Ink, false, TextAlignmentOptions.TopLeft);
            if (_cardTextFont != null) body.font = _cardTextFont;
            Local(body.rectTransform, tx + tw * 0.5f, h * 0.5f - bodyH * 0.5f, tw, bodyH);
            body.textWrappingMode = TextWrappingModes.Normal; body.raycastTarget = false;
            body.enableAutoSizing = true; body.fontSizeMin = 15; body.fontSizeMax = 23;
            body.lineSpacing = -22f; // lignes plus serrées : un texte de trois lignes (Cierge Rouge) reste presque aussi grand que ses voisins (revue 47)
            TipOnCard(row, o.text, o.kind == "pouvoir");
            HoverLift.Add(hit, ink, new Vector2(0f, 4f));
            return row;
        }

        /// <summary>La feuille d'un paquet : le bandeau et son nom, la phrase du style, « Va avec ton deck », et le tampon « TON STYLE ».</summary>
        private void PackSheet(F.PackV p, float cx, float w, float inner, Color hue)
        {
            Image sheet = Img(_phase, "paquet_feuille", "Paquet " + p.name);
            if (sheet.sprite == null) sheet.color = UiKit.Cream;
            sheet.raycastTarget = false;
            Place(sheet.rectTransform, cx, PkTop + PkH * 0.5f, w, PkH);
            Image band = Img(sheet.rectTransform, "paquet_bandeau", "Bandeau"); band.color = hue; band.raycastTarget = false;
            Local(band.rectTransform, 0f, (PkBand - PkH) * 0.5f, w, PkBand);
            TextMeshProUGUI name = Txt(band.rectTransform, Caps(p.name), 30, p.mine ? UiKit.Ink : UiKit.Cream, true, TextAlignmentOptions.Center, 5);
            Local(name.rectTransform, 0f, 1f, inner - 30f, 44f);
            name.enableAutoSizing = true; name.fontSizeMin = 18; name.fontSizeMax = 30; name.textWrappingMode = TextWrappingModes.NoWrap;
            name.raycastTarget = false;
            TextMeshProUGUI text = Txt(sheet.rectTransform, p.text ?? "", 20, UiKit.Ink, false, TextAlignmentOptions.Center);
            Local(text.rectTransform, 0f, PkText - PkH * 0.5f, inner - 10f, 60f);
            text.textWrappingMode = TextWrappingModes.Normal; text.lineSpacing = 4f;
            text.enableAutoSizing = true; text.fontSizeMin = 14; text.fontSizeMax = 20;
            text.raycastTarget = false;
            if (p.mine)
            {
                // un petit écriteau posé à cheval sur le haut du bandeau
                Image tag = Img(sheet.rectTransform, "__aucun", "Ton style"); tag.sprite = null; tag.color = UiKit.Cream; tag.raycastTarget = false;
                Local(tag.rectTransform, 0f, -PkH * 0.5f - 7f, 158f, 32f);
                UiKit.InkOutline(tag.gameObject, 2.5f);
                TextMeshProUGUI tt = Txt(tag.rectTransform, "TON STYLE", 18, UiKit.Red, true, TextAlignmentOptions.Center, 3);
                UiKit.Stretch(tt.rectTransform);
                tt.raycastTarget = false;
            }
            // « Va avec ton deck : … » : les cartes que j'ai déjà et qui vont avec celles de ce paquet (calculé par les règles)
            string gw = PackGoesWith(p);
            if (gw.Length == 0) return;
            DebugPackLinks++; if (DebugPackLinkLine.Length == 0) DebugPackLinkLine = gw;
            // leurs dessins, en vignettes (CombatScreen.Links.cs) ; sans dessin, la ligne de noms d'avant
            float tw = inner < 480f ? 70f : 82f;
            if (LinkThumbs(sheet.rectTransform, true, PackLinks(p).Take(5).ToList(), "VA AVEC TON DECK", UiKit.Hex(0x2f6b45), 0f, PkLinks + 42f - PkH * 0.5f, PkLinks - 6f - PkH * 0.5f, tw, 10f)) return;
            TextMeshProUGUI gl = Txt(sheet.rectTransform, gw, 19, UiKit.Hex(0x2f6b45), true, TextAlignmentOptions.Center);
            Local(gl.rectTransform, 0f, PkLinks - PkH * 0.5f + 8f, inner - 20f, 54f);
            gl.textWrappingMode = TextWrappingModes.Normal;
            gl.enableAutoSizing = true; gl.fontSizeMin = 13; gl.fontSizeMax = 19;
            gl.raycastTarget = false;
        }

        /// <summary>Après le choix : ce qui est entré et ce qui est sorti du deck.</summary>
        private void DrawRewardTaken(F.RewardV r, float cy)
        {
            string line = "";
            if (!string.IsNullOrEmpty(r.took))
            {
                line = "Tu as pris « " + r.took + " ».";
                if (r.gone != null && r.gone.Count > 0) line += "  " + string.Join(", ", r.gone) + (r.gone.Count > 1 ? " quittent ton deck." : " quitte ton deck.");
            }
            DebugTookLine = line;
            if (line.Length > 0)
            {
                TextMeshProUGUI t = Txt(_phase, line, 26, UiKit.Cream, false, TextAlignmentOptions.Center);
                Place(t.rectTransform, 960, cy, 1400, 44);
                t.enableAutoSizing = true; t.fontSizeMin = 15; t.fontSizeMax = 26;
            }
        }
    }
}
