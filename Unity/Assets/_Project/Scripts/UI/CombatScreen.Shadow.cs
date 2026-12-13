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
    /// La page noire du possédé (demande de Loïc du 12 décembre : « rends le jeu plus beau, le menu du saboteur et ses objectifs »).
    /// L'onglet sombre n'était qu'une fenêtre crème avec deux colonnes de texte. C'est maintenant l'envers du livre : une double page
    /// d'encre (Resources/Ui/ombre_page), écrite en crème et en rouge. À gauche, l'objectif secret est une carte de tarot noire
    /// (ombre_objectif_&lt;id&gt;), puis la Dîme en pièces, les bonus du dernier combat et les pistes à glisser. À droite, les quatre
    /// sabotages sont des sceaux de cire (ombre_sceau_0..3) barrés d'un ruban « FAIT » quand ils ont servi, puis la Révélation.
    /// Les dessins viennent de Docs/maquette-vfx/ombre.js. Sans ces images, la fenêtre reste lisible : un panneau sombre uni.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private static readonly Color ShadowDim = UiKit.Hex(0xb9ac8f), ShadowNight = UiKit.Hex(0x1d1924);

        /// <summary>Pour le test : la page noire est ouverte, combien de sceaux elle montre, combien sont barrés, et la carte d'objectif posée.</summary>
        public bool DebugShadowOpen;
        public int DebugShadowSeals, DebugShadowSealsDone;
        public string DebugShadowObjective = "";

        /// <summary>L'image de la carte d'un objectif secret, d'après son nom (la vue n'envoie pas son identifiant).</summary>
        private static string ObjectiveSprite(string name)
        {
            switch ((name ?? "").Trim().ToLowerInvariant())
            {
                case "la chute": return "ombre_objectif_chute";
                case "la lenteur": return "ombre_objectif_lenteur";
                case "la sourdine": return "ombre_objectif_silence";
                case "la saignée": return "ombre_objectif_saignee";
                case "l'indemne": return "ombre_objectif_indemne";
                default: return "ombre_objectif_dos";
            }
        }

        /// <summary>Une fenêtre du possédé : voile de nuit, feuille d'encre, titre crème sous l'œil, « FERMER » en bas.</summary>
        private RectTransform OpenShadowPopup(string title, string sprite, float w, float h, string sub)
        {
            ClosePopup();
            _popupOpen = true;
            Image veil = Img(_popup, "__aucun", "Voile");
            veil.sprite = null;
            veil.color = new Color(0.055f, 0.047f, 0.075f, 0.82f);
            PlaceTL(veil.rectTransform, -200, -200, StageW + 400, StageH + 400);
            veil.raycastTarget = true;
            var vb = veil.gameObject.AddComponent<Button>();
            vb.transition = Selectable.Transition.None;
            vb.onClick.AddListener(ClosePopup);
            Image p = Img(_popup, sprite, "Panneau");
            if (p.sprite == null) { p.color = ShadowNight; UiKit.InkOutline(p.gameObject, 5f); }
            else p.color = Color.white;
            Place(p.rectTransform, 960, 540, w, h);
            p.raycastTarget = true;
            RectTransform panel = p.rectTransform;
            // Sur la double page, le titre et sa ligne s'écrivent de part et d'autre de la pliure, un mot par page, avec le petit décalage
            // d'une ligne qui passe d'une page à l'autre (retour de Loïc du 12 décembre : « il faut que ça donne l'impression d'être écrit
            // entre les deux pages, pas que ça survole »). L'œil de tête est tracé dans le papier de la même façon (ombrekit.js).
            bool spread = sprite == "ombre_page" && p.sprite != null;
            ShadowTitleLine(panel, Caps(title), 30, UiKit.Cream, true, 7, -h * 0.5f + 108f, 44f, w, spread, false);
            if (!string.IsNullOrEmpty(sub)) ShadowTitleLine(panel, sub, 16, ShadowDim, false, 0, -h * 0.5f + 142f, 26f, w, spread, true);
            Button close = KitButton(panel, "bouton_creme", "FERMER", 0, 0, 200, 64, 20, UiKit.Ink, ClosePopup);
            Local((RectTransform)close.transform, 0, h * 0.5f - 60f, 200, 64);
            return panel;
        }

        /// <summary>Tests : vrai si le titre de la page noire est écrit en deux moitiés, de part et d'autre de la pliure.</summary>
        public bool DebugShadowTitleSplit;

        /// <summary>Une ligne de tête : centrée sur une feuille simple ; sur la double page, coupée à l'espace le plus proche du milieu,
        /// la moitié gauche calée à droite contre la pliure, la moitié droite calée à gauche, 34 px de chaque côté du pli, à la même hauteur.</summary>
        private void ShadowTitleLine(RectTransform panel, string s, float size, Color c, bool bold, float spacing, float y, float lineH, float w, bool spread, bool italic)
        {
            int cut = -1;
            if (spread)
            {
                float best = float.MaxValue;
                for (int i = 0; i < s.Length; i++) if (s[i] == ' ') { float d = Mathf.Abs(i - (s.Length - 1) * 0.5f); if (d < best) { best = d; cut = i; } }
            }
            if (cut <= 0)
            {
                TextMeshProUGUI t = Txt(panel, s, size, c, bold, TextAlignmentOptions.Center, spacing);
                if (italic) t.fontStyle = FontStyles.Italic;
                Local(t.rectTransform, 0, y, w - 120f, lineH);
                if (!italic) DebugShadowTitleSplit = false;
                return;
            }
            const float gap = 34f;
            float half = w * 0.5f - 60f - gap;
            TextMeshProUGUI a = Txt(panel, s.Substring(0, cut), size, c, bold, TextAlignmentOptions.MidlineRight, spacing);
            Local(a.rectTransform, -gap - half * 0.5f, y, half, lineH);
            TextMeshProUGUI b = Txt(panel, s.Substring(cut + 1), size, c, bold, TextAlignmentOptions.MidlineLeft, spacing);
            Local(b.rectTransform, gap + half * 0.5f, y, half, lineH);
            if (italic) { a.fontStyle = FontStyles.Italic; b.fontStyle = FontStyles.Italic; }
            else DebugShadowTitleSplit = true;
        }

        /// <summary>Un titre de rubrique : petites capitales rouges espacées, calées à gauche.</summary>
        private TextMeshProUGUI ShadowHead(RectTransform panel, string s, float x, float y, float w)
        {
            TextMeshProUGUI t = Txt(panel, s, 15, UiKit.Red, true, TextAlignmentOptions.MidlineLeft, 4);
            Local(t.rectTransform, x + w * 0.5f, y, w, 24f);
            return t;
        }

        private TextMeshProUGUI ShadowText(RectTransform panel, string s, float size, Color c, float x, float y, float w, float h, TextAlignmentOptions align = TextAlignmentOptions.TopLeft)
        {
            TextMeshProUGUI t = Txt(panel, s, size, c, false, align);
            Local(t.rectTransform, x + w * 0.5f, y + h * 0.5f, w, h);
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Truncate;
            t.enableAutoSizing = true; t.fontSizeMax = size; t.fontSizeMin = Mathf.Max(11f, size - 5f);
            return t;
        }

        private void ShadowRule(RectTransform panel, float x, float y, float w)
        {
            Image f = Img(panel, "ombre_filet", "Filet");
            if (f.sprite == null) { f.color = new Color(0.937f, 0.894f, 0.784f, 0.35f); Local(f.rectTransform, x + w * 0.5f, y, w, 2f); }
            else { f.color = Color.white; Local(f.rectTransform, x + w * 0.5f, y, w, 20f); }
        }

        /// <summary>L'onglet sombre : la double page du possédé.</summary>
        private void ShowSecretPopup()
        {
            Sfx.Play("onglet");
            F.FlowView f = Flow;
            if (f == null || !f.secret.active) return;
            F.SecretV s = f.secret;
            const float W = 1500f, H = 920f;
            RectTransform panel = OpenShadowPopup("Onglet sombre", "ombre_page", W, H, "Toi seul vois cette page.");
            panel.name = "Onglet sombre (fenêtre)";
            DebugShadowOpen = true; DebugShadowSeals = 0; DebugShadowSealsDone = 0;
            // les trois yeux de Melchisédech : plus d'objectif ni de Dîme, une autre double page (CombatScreen.Eyes.cs)
            if (s.eyesOn) { DebugShadowObjective = ""; ShadowEyes(panel, f, s, W, H); return; }
            bool grid = f.grid != null && f.grid.on;

            // ---------------- page de gauche : l'objectif, la Dîme, le dernier combat, les pistes
            const float lx = -680f, lw = 620f;
            ShadowHead(panel, "TON OBJECTIF SECRET", lx, -270f, lw);
            bool has = !string.IsNullOrEmpty(s.objectiveName);
            string card = has ? ObjectiveSprite(s.objectiveName) : "ombre_objectif_dos";
            DebugShadowObjective = card;
            Image oc = Img(panel, card, "Carte de l'objectif");
            if (oc.sprite != null)
            {
                oc.color = Color.white;
                Local(oc.rectTransform, lx + 90f, -114f, 180f, 276f);
                oc.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 2.5f);
            }
            else oc.gameObject.SetActive(false);
            float tx = oc.sprite != null ? lx + 210f : lx, tw = lw - (tx - lx);
            if (has)
            {
                TextMeshProUGUI on = Txt(panel, s.objectiveName, 28, UiKit.Cream, true, TextAlignmentOptions.MidlineLeft);
                Local(on.rectTransform, tx + tw * 0.5f, -226f, tw, 40f);
                ShadowText(panel, s.objectiveText, 18, UiKit.Cream, tx, -200f, tw, 112f);
                TextMeshProUGUI rw = Txt(panel, "Réussi sans te trahir : ta Dîme monte de 1.", 15, UiKit.Ochre, false, TextAlignmentOptions.MidlineLeft);
                rw.fontStyle = FontStyles.Italic;
                Local(rw.rectTransform, tx + tw * 0.5f, -62f, tw, 24f);
            }
            else
            {
                TextMeshProUGUI none = ShadowText(panel, "Tu en reçois un au début de chaque combat. Réussis-le sans te trahir, et ta Dîme monte de 1.", 18, ShadowDim, tx, -200f, tw, 112f);
                none.fontStyle = FontStyles.Italic;
            }

            ShadowRule(panel, lx, 44f, lw);
            ShadowHead(panel, "TA DÎME", lx, 72f, lw);
            Image coin = Img(panel, "ombre_dime", "Pièces");
            if (coin.sprite != null) { coin.color = Color.white; Local(coin.rectTransform, lx + 48f, 132f, 96f, 96f); } else coin.gameObject.SetActive(false);
            TextMeshProUGUI dn = Txt(panel, s.dime.ToString(), 54, UiKit.Ochre, true, TextAlignmentOptions.MidlineLeft);
            Local(dn.rectTransform, lx + 108f + 40f, 134f, 80f, 64f);
            string dimeText = grid
                ? "Elle monte de 1 à chaque élection d'un Chef, quand un Conseil ne te met pas sous surveillance, et à chaque objectif secret réussi. Dépense-en 1 pour piéger un Atout au Conseil, ou gâcher un événement si on te désigne. Ce que tu gardes rend Melchisédech plus fort au dernier combat."
                : "Elle monte quand tu réussis ton objectif secret. Dépense-la à la boutique de l'ombre, hors combat. Ce que tu gardes rend Melchisédech plus fort au dernier combat.";
            ShadowText(panel, dimeText, 15, UiKit.Cream, lx + 190f, 88f, lw - 190f, 92f);

            ShadowRule(panel, lx, 196f, lw);
            var low = new List<string>();
            if (s.finalNotes.Count > 0) { low.Add("<color=#c2412b><b><cspace=0.04em>POUR LE DERNIER COMBAT</cspace></b></color>"); low.AddRange(s.finalNotes.Select(x => "<color=#e0ac35>•</color> " + x)); }
            if (s.seals.Count > 0) { if (low.Count > 0) low.Add("<size=40%> </size>"); low.Add("<color=#c2412b><b><cspace=0.04em>TES SCEAUX</cspace></b></color>"); low.AddRange(s.seals.Select(x => "<color=#e0ac35>•</color> " + x)); }
            if (s.pending.Count > 0) { if (low.Count > 0) low.Add("<size=40%> </size>"); low.Add("<color=#c2412b><b><cspace=0.04em>ACHATS EN ATTENTE</cspace></b></color>"); low.AddRange(s.pending.Select(x => "<color=#e0ac35>•</color> " + x)); }
            if (f.clues)
            {
                if (low.Count > 0) low.Add("<size=40%> </size>");
                low.Add("<color=#c2412b><b><cspace=0.04em>SOUS LES PORTES</cspace></b></color>");
                low.Add(f.plantsLeft > 0
                    ? "Tu peux glisser " + (f.plantsLeft > 1 ? f.plantsLeft + " pistes" : "une piste") + " de ton choix sous une porte."
                    : "Rien à glisser pour l'instant : tu gagnes une piste à écrire tous les deux combats.");
            }
            if (low.Count == 0) low.Add("<i><color=#b9ac8f>Reste caché. Chaque combat passé sans être démasqué rend Melchisédech plus fort à la fin.</color></i>");
            bool plant = f.clues && f.plantsLeft > 0 && f.plantOptions.Count > 0;
            ShadowText(panel, string.Join("\n", low), 15, UiKit.Cream, lx, 214f, lw, plant ? 128f : 176f);
            if (plant)
            {
                // 440 de large, sous la page de gauche : son bord droit s'arrête avant « FERMER »
                Button b = KitButton(panel, "bouton_sombre", "GLISSER UNE PISTE SOUS UNE PORTE", 0, 0, 440, 60, 16, UiKit.Cream, () => { ClosePopup(); _plantPick = -1; ShowPlantPopup(); });
                Local((RectTransform)b.transform, -400f, H * 0.5f - 62f, 440, 60);
                DebugTarget("secret:plant", b.targetGraphic);
            }

            // ---------------- page de droite
            const float rx = 60f, rw2 = 620f;
            if (grid) ShadowSabotages(panel, f, rx, rw2);
            else ShadowShop(panel, s, rx, rw2);
        }

        /// <summary>Page de droite, sur la grande carte : les quatre sabotages en sceaux de cire, puis la Révélation.</summary>
        private void ShadowSabotages(RectTransform panel, F.FlowView f, float rx, float rw)
        {
            ShadowHead(panel, "TES SABOTAGES", rx, -270f, rw);
            TextMeshProUGUI where = Txt(panel, "au bas de la carte, pendant le vote de direction", 14, ShadowDim, false, TextAlignmentOptions.MidlineRight);
            where.fontStyle = FontStyles.Italic;
            Local(where.rectTransform, rx + rw * 0.5f, -270f, rw, 24f);
            List<F.GridCoupV> coups = f.grid.coups.Take(4).ToList();
            float y = -190f;
            foreach (F.GridCoupV c in coups)
            {
                bool ball = c.id == F.ArcanaGame.CoupBall;
                bool done = c.used;
                Image seal = Img(panel, "ombre_sceau_" + c.id, "Sceau " + c.name);
                bool art = seal.sprite != null;
                if (art)
                {
                    seal.color = done ? new Color(1f, 1f, 1f, 0.4f) : Color.white;
                    Local(seal.rectTransform, rx + 50f, y, 104f, 104f);
                    // pas de bulle au survol : le nom et l'effet sont écrits juste à côté du sceau (la bulle les répétait et cachait les voisins)
                    if (done)
                    {
                        Image fait = Img(panel, "ombre_fait", "Fait");
                        if (fait.sprite != null) { fait.color = Color.white; Local(fait.rectTransform, rx + 50f, y, 104f, 104f); } else fait.gameObject.SetActive(false);
                    }
                }
                else seal.gameObject.SetActive(false);
                float tx = art ? rx + 120f : rx, tw = rw - (tx - rx);
                Color ink = done ? ShadowDim : UiKit.Cream;
                TextMeshProUGUI n = Txt(panel, c.name, 22, ink, true, TextAlignmentOptions.MidlineLeft);
                Local(n.rectTransform, tx + tw * 0.5f, y - 36f, tw, 30f);
                string state = done ? "FAIT" : ball ? (f.grid.fog ? "DÉJÀ TROUBLÉE" : c.left > 1 ? "ENCORE " + c.left + " FOIS" : "ENCORE 1 FOIS") : "UNE FOIS";
                TextMeshProUGUI st = Txt(panel, state, 13, done ? ShadowDim : UiKit.Ochre, true, TextAlignmentOptions.MidlineRight, 2);
                Local(st.rectTransform, tx + tw * 0.5f, y - 36f, tw, 24f);
                ShadowText(panel, c.text, 15, ink, tx, y - 18f, tw, 66f);
                DebugShadowSeals++; if (done) DebugShadowSealsDone++;
                y += 116f; // 122 avant : la dernière ligne de « La Révélation » frôlait le haut de FERMER
            }
            if (coups.Count == 0)
            {
                TextMeshProUGUI none = ShadowText(panel, "Tes sabotages apparaissent au bas de l'écran de la carte, pendant le vote de direction : gâter un événement, lâcher un ange majeur, fausser la Porte, troubler la boule.", 17, ShadowDim, rx, -240f, rw, 140f);
                none.fontStyle = FontStyles.Italic;
                y = -80f;
            }
            // la Révélation : seulement quand la règle existe pour cette table (trois joueurs au moins)
            if (f.seats.Count >= 3 && y < 300f)
            {
                float ry = Mathf.Max(y - 44f, 150f);
                ShadowRule(panel, rx, ry, rw);
                ShadowHead(panel, "LA RÉVÉLATION", rx, ry + 26f, rw);
                TextMeshProUGUI where2 = Txt(panel, f.grid.canReveal ? "le bouton rouge, en combat" : "en combat, à partir du 2e étage", 14, ShadowDim, false, TextAlignmentOptions.MidlineRight);
                where2.fontStyle = FontStyles.Italic;
                Local(where2.rectTransform, rx + rw * 0.5f, ry + 26f, rw, 24f);
                ShadowText(panel, RevealTipText(), 14, UiKit.Cream, rx, ry + 42f, rw, Mathf.Min(86f, 372f - (ry + 42f)));
            }
        }

        /// <summary>Page de droite, hors de la grande carte (anciens chapitres) : la boutique de l'ombre.</summary>
        private void ShadowShop(RectTransform panel, F.SecretV s, float rx, float rw)
        {
            ShadowHead(panel, s.canBuy ? "LA BOUTIQUE DE L'OMBRE" : "LA BOUTIQUE EST FERMÉE POUR L'INSTANT", rx, -270f, rw);
            float y = -206f;
            foreach (F.ShopItemV it in s.shop.Take(6))
            {
                F.ShopItemV item = it;
                TextMeshProUGUI t = Txt(panel, "<b>" + it.name + "</b>\n<size=15>" + it.text + "</size>", 17, UiKit.Cream, false, TextAlignmentOptions.MidlineLeft);
                Local(t.rectTransform, rx + 215f, y, 430, 84);
                t.textWrappingMode = TextWrappingModes.Normal;
                t.overflowMode = TextOverflowModes.Truncate;
                Button b = KitButton(panel, "bouton_sombre", it.sold ? "PRIS" : it.price + " DÎME", 0, 0, 170, 60, 16, UiKit.Cream, () => { ClosePopup(); PlayFlow(FK.SecretBuy, item.index); });
                b.interactable = s.canBuy && !it.sold;
                Local((RectTransform)b.transform, rx + rw - 85f, y, 170, 60);
                y += 92f;
            }
        }

        /// <summary>Un sceau de cire posé à gauche dans un bouton de sabotage (bande du bas de la carte). Rend faux si l'image manque.</summary>
        private bool ShadowSealOn(Button b, int id, bool done, float bw)
        {
            Sprite sp = _art != null ? _art.Ui("ombre_sceau_" + id) : null;
            if (sp == null || b == null) return false;
            Image seal = Img(b.transform, "ombre_sceau_" + id, "Sceau");
            seal.color = done ? new Color(1f, 1f, 1f, 0.45f) : Color.white;
            Local(seal.rectTransform, -bw * 0.5f + 30f, 3f, 46f, 46f);
            return true;
        }
    }
}
