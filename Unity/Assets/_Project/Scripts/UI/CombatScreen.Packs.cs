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
    /// la phrase du style, ses cartes (elles grossissent au survol) et un bouton PRENDRE. La ligne du ruban dit combien de cartes entrent
    /// et combien de cartes de base sortent ; dessous, où en est la Maîtrise (« La Scie : 3 / 4 »).
    /// Un souvenir seul (partie complète, événements) garde l'écran d'avant, avec en plus le Troc : le prendre à la place d'une carte de base.
    /// Vue : RewardV.packs, packSize, packRemove, took, gone, mastery, swapIndex, swapName (Docs/COMBAT.md, « Construire son deck »).
    /// </summary>
    public sealed partial class CombatScreen
    {
        /// <summary>Pour le test : paquets dessinés, cartes dessinées dedans, la phrase du ruban, la ligne de Maîtrise, le bouton du Troc.</summary>
        public int DebugPacks, DebugPackCards;
        public string DebugPackLine = "", DebugMasteryLine = "", DebugTookLine = "";
        public bool DebugSwapShown;

        private static string Plural(int n, string one, string many) => n + " " + (n > 1 ? many : one);

        /// <summary>« La Scie : 3 / 4 », ou vide si le joueur n'a pas encore de style.</summary>
        private static string MasteryLine(F.MasteryV m)
        {
            if (m == null || string.IsNullOrEmpty(m.name)) return "";
            string s = "Maîtrise · " + m.name + " : " + m.count + (m.next > 0 ? " / " + m.next : "") + (m.count > 1 ? " cartes" : " carte");
            if (m.level >= 2) s += "  (palier 2 : une carte du style en plus au début, la première coûte 1 de moins)";
            else if (m.level == 1) s += "  (palier 1 : une carte du style en plus au début du combat)";
            else if (m.next > 0) s += "  (à " + m.next + " : une carte du style en plus au début du combat)";
            return s;
        }

        /// <summary>Le ruban au-dessus des paquets ou des souvenirs, et la ligne de Maîtrise dessous.</summary>
        private void RewardRibbon(F.RewardV r, float dy, bool packs)
        {
            Image rib = Img(_phase, "ruban_titre", "Ruban souvenir");
            Place(rib.rectTransform, 960, 426 + dy, packs ? 760 : 600, 84);   // 84 : la phrase tient dans le ruban sans toucher son bord
            if (rib.sprite == null) rib.color = UiKit.Cream;
            TextMeshProUGUI rt = Txt(rib.rectTransform, packs ? "CHOISIS UN PAQUET" : "UN SOUVENIR REVIENT", 25, UiKit.Ink, true, TextAlignmentOptions.Center, 7);
            Local(rt.rectTransform, 0, -15, packs ? 620 : 460, 32);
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
            TextMeshProUGUI rs = Txt(rib.rectTransform, sub, 17, UiKit.Ink, false);
            Local(rs.rectTransform, 0, 9, packs ? 620 : 460, 20); // 9 : la phrase ne touche plus le bas du ruban (capture du 8 décembre, 20 h)
            rs.enableAutoSizing = true; rs.fontSizeMin = 12; rs.fontSizeMax = 16;
            DebugMasteryLine = MasteryLine(r.mastery);
            if (DebugMasteryLine.Length > 0)
            {
                TextMeshProUGUI ml = Txt(_phase, DebugMasteryLine, 17, UiKit.Ink, false, TextAlignmentOptions.Center);
                Place(ml.rectTransform, 960, 478 + dy, 1500, 22);
                ml.enableAutoSizing = true; ml.fontSizeMin = 12; ml.fontSizeMax = 17;
                ml.fontStyle = FontStyles.Italic;
                ml.raycastTarget = false;
            }
        }

        /// <summary>Tests : combien de paquets portent une ligne « Va avec ton deck », et la première.</summary>
        public int DebugPackLinks;
        public string DebugPackLinkLine = "";

        /// <summary>« Va avec ton deck : A, B, C. » : les cartes de mon deck citées par les cartes du paquet (cinq noms au plus).</summary>
        private static string PackGoesWith(F.PackV p)
        {
            var names = new List<string>();
            foreach (F.CardV c in p.cards)
            {
                string g = c.goesWith ?? "";
                int k = g.IndexOf(':');
                if (k < 0) continue;
                foreach (string part in g.Substring(k + 1).TrimEnd('.', ' ').Split(','))
                {
                    string n = part.Trim();
                    if (n.Length > 0 && !names.Contains(n)) names.Add(n);
                }
            }
            if (names.Count == 0) return "";
            return "Va avec ton deck : " + string.Join(", ", names.Take(5)) + (names.Count > 5 ? "…" : ".");
        }

        /// <summary>Tests : la largeur d'une colonne de paquet (600 à trois ; moins au-delà, pour tenir dans l'écran).</summary>
        public float DebugPackColumn;

        /// <summary>Trois paquets côte à côte. dy : la rangée des fioles trouvées pousse le tout vers le bas.</summary>
        private void DrawPacks(F.RewardV r, float dy)
        {
            // Avec la rangée des fioles trouvées, le bloc des paquets ne descend que de 32 (il reste de la place sous les fioles) :
            // cela laisse une ligne sous les cartes pour « Va avec ton deck : … » sans toucher le bouton PASSER.
            dy = Mathf.Max(0f, dy - 20f);
            DebugPackLinks = 0; DebugPackLinkLine = "";
            RewardRibbon(r, dy, true);
            int n = r.packs.Count;
            DebugPacks = n; DebugPackCards = 0;
            // Trois paquets : colonnes de 600. Une relique « un paquet de plus » en donne quatre ou plus (retour de Loïc, 10 déc. :
            // « ça dépassait de l'écran, on ne voyait rien ») : les colonnes se resserrent pour tenir entre x 60 et 1860, et tout ce
            // qu'elles portent (nom, phrase, cartes, bouton) rétrécit avec elles. À trois ou moins, rien ne change.
            float colStep = Mathf.Min(600f, 1800f / Mathf.Max(1, n));
            float inner = colStep - 30f, k = inner / 570f;
            float cardW = Mathf.Min(164f, (inner - 24f) / 3f);
            float cardScale = cardW / FaceW, cardH = FaceH * cardScale;
            DebugPackColumn = colStep;
            var arrivals = new List<(RectTransform, float, string, string)>();
            for (int i = 0; i < n; i++)
            {
                F.PackV p = r.packs[i];
                float cx = 960f + (i - (n - 1) * 0.5f) * colStep;
                // le nom du paquet, et « TON STYLE » à côté s'il continue ce que le joueur a commencé
                TextMeshProUGUI name = Txt(_phase, Caps(p.name), 26, UiKit.Ink, true, TextAlignmentOptions.Center, 5);
                Place(name.rectTransform, cx, 508 + dy, (p.mine ? 330f : 520f) * k, 34);
                name.enableAutoSizing = true; name.fontSizeMin = 16; name.fontSizeMax = 26;
                name.raycastTarget = false;
                if (p.mine)
                {
                    name.alignment = TextAlignmentOptions.MidlineRight;
                    Place(name.rectTransform, cx - 95f * k, 508 + dy, 330f * k, 34);
                    Image tag = Img(_phase, "__aucun", "Ton style"); tag.sprite = null; tag.color = UiKit.Ochre;
                    Place(tag.rectTransform, cx + 165f * k, 508 + dy, 150f * Mathf.Max(k, 0.8f), 28);
                    tag.rectTransform.localEulerAngles = new Vector3(0, 0, -2f);
                    UiKit.InkOutline(tag.gameObject, 2f);
                    TextMeshProUGUI tt = Txt(tag.rectTransform, "TON STYLE", 16, UiKit.Ink, true, TextAlignmentOptions.Center, 3);
                    UiKit.Stretch(tt.rectTransform);
                    tt.raycastTarget = false;
                }
                TextMeshProUGUI text = Txt(_phase, p.text ?? "", 16, UiKit.Ink, false, TextAlignmentOptions.Top);
                Place(text.rectTransform, cx, 550 + dy, 540f * k, 40);
                text.textWrappingMode = TextWrappingModes.Normal;
                text.enableAutoSizing = true; text.fontSizeMin = 11; text.fontSizeMax = 16;
                text.raycastTarget = false;
                // ses cartes, côte à côte ; au survol, une carte grossit et passe devant
                int m = p.cards.Count;
                float step = m <= 3 ? cardW + 12f : (inner - 30f - cardW) / Mathf.Max(1, m - 1);
                for (int c = 0; c < m; c++)
                {
                    F.CardV o = p.cards[c];
                    RectTransform face = BuildFace(_phase, "Paquet " + i + " carte " + o.name, o.classId, FlowType(o.kind), o.glyph, o.name, o.text, o.cost, out Image frame, out Image glow, out _, o.id, o);
                    Place(face, cx + (c - (m - 1) * 0.5f) * step, 574f + cardH * 0.5f + dy, FaceW, FaceH);
                    face.localScale = new Vector3(cardScale, cardScale, 1f);
                    arrivals.Add((face, cardScale, o.rarity, o.id + "#" + i + "#" + c));
                    _hoverables.Add((face, cardScale, glow));
                    DebugPackCards++;
                }
                // « Va avec ton deck : … » : les cartes que j'ai déjà et qui vont avec celles de ce paquet (calculé par les règles)
                string gw = PackGoesWith(p);
                if (gw.Length > 0)
                {
                    DebugPackLinks++; if (DebugPackLinkLine.Length == 0) DebugPackLinkLine = gw;
                    TextMeshProUGUI gl = Txt(_phase, gw, 15, UiKit.Green, true, TextAlignmentOptions.Center);
                    gl.fontStyle = FontStyles.Italic | FontStyles.Bold;
                    gl.enableAutoSizing = true; gl.fontSizeMin = 10; gl.fontSizeMax = 15;
                    gl.raycastTarget = false;
                    Place(gl.rectTransform, cx, 574f + cardH + 15f + dy, inner - 22f, 20);
                }
                int idx = i;
                // « Le Tri » : si ce paquet demande de choisir les cartes qui sortent, « PRENDRE » ouvre l'écran du Tri (CombatScreen.Tri.cs)
                Button take = KitButton(_phase, p.mine ? "bouton_jaune" : "bouton_creme", "PRENDRE", cx, 574f + cardH + 54f + dy, Mathf.Min(250f, inner - 20f), 50, 21, UiKit.Ink, () => TakePackClicked(p));
                DebugTarget("reward:" + idx, take.targetGraphic);
            }
            ArriveCards("paquets|" + string.Join(",", r.packs.Select(p => p.id + ":" + string.Join("+", p.cards.Select(c => c.id)))), arrivals);
        }

        /// <summary>Sous un souvenir seul : le Troc, s'il reste une carte de base à remplacer.</summary>
        private void SwapButton(F.RewardV r, int idx, float cx, float cy)
        {
            if (r.swapIndex < 0 || string.IsNullOrEmpty(r.swapName)) return;
            DebugSwapShown = true;
            Button b = KitButton(_phase, "bouton_creme", "À LA PLACE DE « " + Caps(r.swapName) + " »", cx, cy, 330, 44, 15, UiKit.Ink, () => PlayFlow(FK.TakeReward, idx, -2));
            TextMeshProUGUI t = b.GetComponentInChildren<TextMeshProUGUI>();
            if (t != null) { t.enableAutoSizing = true; t.fontSizeMin = 10; t.fontSizeMax = 15; }
            DebugTarget("swap:" + idx, b.targetGraphic);
        }

        /// <summary>Après le choix : ce qui est entré et ce qui est sorti du deck.</summary>
        private void DrawRewardTaken(F.RewardV r, float dy)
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
                TextMeshProUGUI t = Txt(_phase, line, 24, UiKit.Ink, false, TextAlignmentOptions.Center);
                Place(t.rectTransform, 960, 590 + dy, 1500, 40);
                t.enableAutoSizing = true; t.fontSizeMin = 15; t.fontSizeMax = 24;
            }
            string ml = MasteryLine(r.mastery);
            if (ml.Length > 0)
            {
                TextMeshProUGUI m = Txt(_phase, ml, 20, UiKit.Ink, false, TextAlignmentOptions.Center);
                Place(m.rectTransform, 960, 700 + dy, 1500, 32);
                m.enableAutoSizing = true; m.fontSizeMin = 13; m.fontSizeMax = 20;
                m.fontStyle = FontStyles.Italic;
            }
        }
    }
}
