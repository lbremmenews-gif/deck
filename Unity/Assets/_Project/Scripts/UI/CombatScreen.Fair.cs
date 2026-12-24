using System;
using System.Collections.Generic;
using Deck.Authority;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;
using FK = Deck.Rules.Flow.IntentKind;

namespace Deck.UI
{
    /// <summary>
    /// La Fête foraine du Diable (demandes de Loïc du 19 décembre : cinq mini-jeux à la première personne, tenue par le Diable, « quand on est le chien,
    /// on voit les pattes du chien »). Règles : Rules/Flow/ArcanaGame.Fair.cs (une case de l'étage 2, on paie en dents).
    /// Ici : l'allée (les quatre portes des stands tirés au sort parmi vingt, la Bouche où la Taupe échange les dents, l'ardoise des scores de toute la table, la sortie).
    /// Les jeux : CombatScreen.FairGames.cs (les cinq premiers) et CombatScreen.FairGames2.cs (quinze de plus ; le 20 déc. Loïc en a voulu une vingtaine, 4 tirés au sort à chaque fête). L'écran joue, compte un score de 0 à 100 et l'envoie (FairScore) ; l'hôte donne la médaille.
    /// Images : Docs/maquette-vfx/foirekit.js (aperçus : foireshot.js). Bruits : Audio/outils/bruitages_foire.py. Test au clic : lot FO.
    /// </summary>
    public sealed partial class CombatScreen
    {
        // les quatre portes des stands tirés (foire.js, PORTES) : la pièce foire_porte_<id> fait 340 x 540, son haut en y 104 ;
        // son ouverture (ce qu'on clique) va de x - 118 à x + 118 et de y 214 à 634
        private static readonly float[] FairDoorX = { 210f, 590f, 1330f, 1710f };
        private static readonly float[][] FairStandRect =
        {
            new[] { 92f, 214f, 328f, 634f }, new[] { 472f, 214f, 708f, 634f }, new[] { 1212f, 214f, 1448f, 634f }, new[] { 1592f, 214f, 1828f, 634f }
        };
        private static readonly float[] FairBouche = { 50f, 640f, 410f, 1080f }, FairSlate = { 1340f, 846f, 1870f, 1054f }, FairExit = { 1138f, 906f, 1312f, 972f };
        // la carte du Diable (la même qu'à la chambre 145), debout au milieu de l'allée ; celle de la Taupe, posée sur le comptoir de la Bouche
        private const float FairDevilX = 960f, FairDevilY = 775f, FairDevilW = 300f, FairMoleX = 214f, FairMoleY = 781f, FairMoleW = 190f;
        private static readonly string[] FairMedalName = { "RATÉ", "BRONZE", "ARGENT", "OR" };

        private int _fairPick = -1;           // le panneau ouvert dans l'allée : 0 à 4 un stand, 5 la Bouche, -1 rien
        private int _fairResultSeen = -1, _fairPrizeSeen = -1;
        private float _fairResultAt = -100f;
        private bool _fairJackSeen, _fairHello, _fairChampSeen, _fairPactSent;
        private float _fairPactAt = -100f;    // le Champion a choisi l'anneau : la petite scène joue, puis le choix part
        private RectTransform _fairStrip;

        /// <summary>Tests : le panneau ouvert, le centre d'un stand, de la Bouche et de la sortie, le jeu en cours.</summary>
        public int DebugFairPick => _fairPick;
        public int DebugFairGame => _fairGame;
        public Vector2 DebugFairStand(int i) => new Vector2((FairStandRect[i][0] + FairStandRect[i][2]) * 0.5f, (FairStandRect[i][1] + FairStandRect[i][3]) * 0.5f);
        public Vector2 DebugFairBouche => new Vector2(230f, 1010f);
        public Vector2 DebugFairExit => new Vector2(1225f, 939f);
        /// <summary>Tests : les deux boutons du Champion (0 les pièces, 1 l'anneau), la scène de l'anneau en cours, les cartes du Diable et de la Taupe posées.</summary>
        public Vector2 DebugFairChampion(int i) => new Vector2(i == 0 ? 700f : 1220f, 800f);
        public bool DebugFairPact => Now - _fairPactAt < FairPactSecs;
        public bool DebugFairDevilCard, DebugFairMoleCard;
        public string DebugFairSay = "";
        private const float FairPactSecs = 2.6f;
        public Vector2 DebugFairPlay => new Vector2(960f, 700f);
        public Vector2 DebugFairLot(int i) => new Vector2(960f, 420f + i * 86f);

        private static string FairSignature(F.FlowView f)
        {
            F.FairV a = f.fair;
            var sb = new System.Text.StringBuilder("foire");
            sb.Append(a.playing).Append('|').Append(a.serial).Append('|').Append(a.resultSerial).Append('|').Append(a.teeth).Append('|').Append(a.prizeSerial).Append('|')
              .Append(a.retriesLeft).Append(a.jackpot).Append(a.ready).Append(a.tableTeeth).Append('|').Append(a.stage).Append(a.champion).Append(a.iChoose).Append('|');
            foreach (F.FairRowV r in a.rows) sb.Append(r.player).Append(':').Append(string.Join("", r.medals)).Append(r.playing).Append(r.teeth).Append(r.ready).Append(r.total).Append(r.champion).Append(',');
            foreach (F.FairLotV l in a.lots) sb.Append(l.can ? '1' : '0');
            return sb.ToString();
        }

        /// <summary>Le héros de celui qui regarde (rat, crapaud, hibou, serpent, poisson, chien) : ses pattes, sa coiffe, son reflet.</summary>
        private string FairHero()
        {
            F.SeatV me = Flow?.seats.FirstOrDefault(s => _v != null && s.player == _v.playerId);
            string c = me != null ? me.classId : "";
            switch (c) { case "bouffon": return "rat"; case "guerrier": return "crapaud"; case "pretre": return "hibou"; case "mage": return "serpent"; case "poisson": return "poisson"; case "chien": return "chien"; default: return "rat"; }
        }

        private Image FairBox(Transform parent, float x, float y, float w, float h, Color c, string name = "Fond")
        {
            RectTransform rt = UiKit.Rect(name, parent);
            var im = rt.gameObject.AddComponent<Image>();
            im.color = c; im.raycastTarget = false;
            PlaceTL(rt, x, y, w, h);
            return im;
        }

        private TextMeshProUGUI FairTxt(Transform parent, string s, float x, float y, float w, float h, float size, Color c, bool bold = true, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            TextMeshProUGUI t = Txt(parent, s, size, c, bold, align, bold ? size * 0.06f : 0f);
            t.textWrappingMode = TextWrappingModes.Normal;
            PlaceTL(t.rectTransform, x, y, w, h);
            return t;
        }

        private void FairLeave()
        {
            _fairPick = -1; _fairGame = -1; _fairSerialSeen = -1; _fairResultSeen = -1; _fairPrizeSeen = -1; _fairJackSeen = false; _fairHello = false; _fairSent = false;
            _fairChampSeen = false; _fairPactSent = false; _fairPactAt = -100f;
        }

        private void DrawFair(PlayerView v, F.FlowView f)
        {
            F.FairV a = f.fair;
            if (a.playing >= 0) { _fairPick = -1; DrawFairGame(v, f); return; }
            _fairGame = -1;
            if (!SceneBack(_phase, "foire_allee")) PaperVeil(_phase, 0.93f, 66f);
            if (!_fairHello) { _fairHello = true; Sfx.Play("foire_entree", 0.8f); }
            Color cream = UiKit.Cream, ink = UiKit.Ink;

            // ---- le Diable (sa carte de la chambre 145) au milieu de l'allée, la Taupe derrière son comptoir
            DebugFairDevilCard = false; DebugFairMoleCard = false;
            Texture2D flipMole = FlipNamed("taupe"), flipDevil = FlipNamed("diable");
            if (flipMole != null) { BigCard(_phase, flipMole, Deck.Vfx.CardFlipbook.Columns, Deck.Vfx.CardFlipbook.Rows, 12, 12f, FairMoleX, FairMoleY, FairMoleW, FairMoleW * 1.5625f, -1.5f).name = "La Taupe"; DebugFairMoleCard = true; }
            if (flipDevil != null) { BigCard(_phase, flipDevil, Deck.Vfx.CardFlipbook.Columns, Deck.Vfx.CardFlipbook.Rows, 12, 12f, FairDevilX, FairDevilY, FairDevilW, FairDevilW * 1.5625f, 0f).name = "Le Diable"; DebugFairDevilCard = true; }

            // ---- ce que dit le Diable, sur la marge de papier du haut : une phrase, pas plus
            bool allTried = a.medals.All(m => m >= 0);
            string say = a.stage == 1 ? "Le festival a son Champion." : a.ready ? "Tu attends les autres à la sortie." : a.jackpot ? "Le Gros Lot est tombé. Tu me dois une faveur."
                : a.medals.All(m => m < 0) ? "Quatre stands ce soir. Chacun a un essai offert. Ici, on paie en dents."
                : allTried ? "Le plus haut total sera mon Champion : " + a.championGold + " pièces, ou mon anneau." : a.teeth > 0 ? "Tes dents s'échangent à la Bouche." : "Rejoue, ou sors. La nuit est courte.";
            DebugFairSay = say;
            FairTxt(_phase, "« " + say + " »", 330, 8, 1260, 44, 25, ink, false).fontStyle = FontStyles.Italic;

            // le Champion du festival : l'allée s'efface derrière lui (ni stands, ni ardoise, ni sortie sous ses boutons)
            if (a.stage == 1) { _fairPick = -1; FairChampionStage(a); return; }

            // ---- mes dents, dans la marge
            ToyPiece(_phase, "foire_dent", 24, 5, 40, 50);
            FairTxt(_phase, "× " + a.teeth, 70, 6, 200, 48, 34, ink, true, TextAlignmentOptions.MidlineLeft);

            // ---- les quatre stands tirés pour cette fête : leur porte (on voit le stand derrière) ; un clic ouvre leur fiche ; ma médaille pend à l'enseigne
            for (int i = 0; i < FairStandRect.Length && i < a.names.Length; i++)
            {
                float[] r = FairStandRect[i]; int stand = i;
                string sid = i < a.ids.Length ? a.ids[i] : "";
                Image door = ToyPiece(_phase, "foire_porte_" + sid, FairDoorX[i] - 170f, 104f, 340, 540);
                if (door != null) door.raycastTarget = false;
                Image hit = FairBox(_phase, r[0], r[1], r[2] - r[0], r[3] - r[1], new Color(1f, 1f, 1f, 0f), "Stand " + a.names[i]);
                if (!a.ready) MakeClickable(hit, () => { _fairPick = _fairPick == stand ? -1 : stand; Redraw(); });
                int m = i < a.medals.Length ? a.medals[i] : -1;
                if (m >= 0)
                {
                    Image med = ToyPiece(_phase, "foire_medaille_" + m, r[2] - 80, r[1] - 6, 80, 95, 0.5f, 0f);
                    if (med != null) { RectTransform mrt = med.rectTransform; float ph = i * 1.3f; _mapAnim.Add((now, st) => { if (mrt != null) mrt.localEulerAngles = new Vector3(0, 0, 7f * Mathf.Sin(st * 1.6f + ph)); }); }
                }
                else
                {
                    FairBox(_phase, r[0] + 30, r[1] + 10, r[2] - r[0] - 60, 28, new Color(0.05f, 0.03f, 0.06f, 0.78f), "Bandeau");
                    TextMeshProUGUI tag = FairTxt(_phase, "ESSAI OFFERT", r[0] + 30, r[1] + 10, r[2] - r[0] - 60, 28, 16, UiKit.Ochre);
                    tag.raycastTarget = false;
                }
            }

            // ---- la Bouche : les lots
            Image bouche = FairBox(_phase, FairBouche[0], FairBouche[1], FairBouche[2] - FairBouche[0], FairBouche[3] - FairBouche[1], new Color(1f, 1f, 1f, 0f), "La Bouche");
            if (!a.ready) MakeClickable(bouche, () => { _fairPick = _fairPick == 5 ? -1 : 5; Redraw(); });

            // ---- l'ardoise : toute la table, à la craie. Qui rate tout se voit.
            float sx = FairSlate[0], sy = FairSlate[1], sw = FairSlate[2] - FairSlate[0];
            string head = a.jackpot ? "GROS LOT TOMBÉ" : "GROS LOT : " + a.tableTeeth + " / " + a.jackpotAt + " DENTS";
            FairTxt(_phase, head, sx, sy + 4, sw, 30, 21, a.jackpot ? UiKit.Ochre : cream);
            for (int k = 0; k < a.rows.Count && k < 4; k++)
            {
                // quatre lignes de 33 : la dernière finit à y 1015, au-dessus du bandeau du Lecteur (y 1020)
                F.FairRowV row = a.rows[k]; float y = sy + 36 + k * 33;
                Color rc = row.champion ? UiKit.Ochre : cream;
                TextMeshProUGUI nm = FairTxt(_phase, SeatName(row.player) + (row.playing >= 0 ? "…" : ""), sx + 14, y, 152, 32, 20, rc, row.champion, TextAlignmentOptions.MidlineLeft);
                nm.textWrappingMode = TextWrappingModes.NoWrap; nm.enableAutoSizing = true; nm.fontSizeMin = 13; nm.fontSizeMax = 20;
                for (int s = 0; s < row.medals.Length && s < 4; s++)
                {
                    if (row.medals[s] < 0) { FairBox(_phase, sx + 184 + s * 46, y + 14, 7, 7, new Color(1f, 1f, 1f, 0.25f), "Pas joué"); continue; }
                    ToyPiece(_phase, "foire_medaille_" + row.medals[s], sx + 173 + s * 46, y + 1, 27, 32);
                }
                // le total des quatre stands : c'est lui qui fait le Champion du festival
                FairTxt(_phase, row.total + " pts", sx + 364, y, 86, 32, 19, rc, row.champion, TextAlignmentOptions.MidlineRight);
                FairTxt(_phase, row.ready ? "sorti" : row.teeth.ToString(), sx + 452, y, row.ready ? 70 : 38, 32, row.ready ? 15 : 19, cream, false, TextAlignmentOptions.MidlineRight);
                if (!row.ready) ToyPiece(_phase, "foire_dent", sx + 494, y + 4, 21, 26);
            }

            // ---- la sortie
            if (!a.ready)
            {
                Image exit = FairBox(_phase, FairExit[0], FairExit[1], FairExit[2] - FairExit[0], FairExit[3] - FairExit[1], new Color(1f, 1f, 1f, 0f), "Sortie");
                MakeClickable(exit, () => { _fairPick = -1; PlayFlow(FK.FairReady); });
                if (a.teeth > 0) FairTxt(_phase, "tes dents restantes\nsont rachetées", 1105, 978, 240, 40, 14, cream, false);
            }
            else
            {
                // déjà sorti, les autres jouent encore : on peut revenir
                Image back = FairBox(_phase, FairExit[0], FairExit[1], FairExit[2] - FairExit[0], FairExit[3] - FairExit[1], new Color(1f, 1f, 1f, 0f), "Revenir");
                MakeClickable(back, () => PlayFlow(FK.FairReady, 0));
                FairTxt(_phase, "sorti : clique\npour revenir", 1105, 978, 240, 40, 14, cream, false);
            }

            if (_fairPick >= 0 && _fairPick < a.names.Length) FairStandPanel(a, _fairPick);
            else if (_fairPick == 5) FairLotsPanel(a);

            // ---- les nouvelles : mon essai fini, un lot pris, le Gros Lot
            if (a.resultSerial != _fairResultSeen)
            {
                bool first = _fairResultSeen < 0;
                _fairResultSeen = a.resultSerial;
                if (!first || a.resultSerial > 0) { _fairResultAt = Now; Sfx.Play(a.lastMedal >= 3 ? "foire_or" : a.lastMedal >= 1 ? "foire_medaille" : "foire_rate", 0.9f); }
            }
            if (a.lastStand >= 0 && Now - _fairResultAt < 4.5f && _fairPick < 0) FairResultBanner(a);
            if (a.prizeSerial != _fairPrizeSeen)
            {
                bool first = _fairPrizeSeen < 0; _fairPrizeSeen = a.prizeSerial;
                if (!first && !string.IsNullOrEmpty(a.prizeText)) { Sfx.Play("foire_dent", 0.9f); BottomStrip(a.prizeText, 5f, null, ref _fairStrip); }
            }
            if (a.jackpot && !_fairJackSeen)
            {
                _fairJackSeen = true; Sfx.Play("foire_gros_lot", 1f);
                BottomStrip("GROS LOT ! Une carte Légendaire pour chacun" + (string.IsNullOrEmpty(a.jackpotCard) ? "." : " : " + a.jackpotCard + "."), 7f, null, ref _fairStrip);
            }
        }

        /// <summary>La fiche d'un stand : son nom, ce qu'il demande, les trois seuils, mon record, JOUER.</summary>
        private void FairStandPanel(F.FairV a, int i)
        {
            Color cream = UiKit.Cream;
            Image shade = FairBox(_phase, 0, 0, StageW, StageH, new Color(0f, 0f, 0f, 0.55f), "Ombre");
            MakeClickable(shade, () => { _fairPick = -1; Redraw(); });
            Image panel = FairBox(_phase, 560, 250, 800, 540, new Color(0.07f, 0.04f, 0.08f, 0.96f), "Fiche du stand");
            panel.raycastTarget = true;
            FairBox(_phase, 560, 250, 800, 8, UiKit.Red); FairBox(_phase, 560, 782, 800, 8, UiKit.Red);
            FairTxt(_phase, Caps(a.names[i]), 580, 276, 760, 60, 44, cream);
            FairTxt(_phase, i < a.skills.Length ? Caps(a.skills[i]) : "", 580, 340, 760, 32, 20, UiKit.Ochre);
            FairTxt(_phase, i < a.rules.Length ? a.rules[i] : "", 620, 384, 680, 96, 25, cream, false);
            // les trois seuils, en médailles
            int[] th = { a.bronze, a.silver, a.gold };
            for (int m = 1; m <= 3; m++)
            {
                float x = 740 + (m - 1) * 170;
                ToyPiece(_phase, "foire_medaille_" + m, x, 492, 66, 78);
                FairTxt(_phase, th[m - 1] + " pts\n" + m + (m > 1 ? " dents" : " dent"), x + 62, 496, 110, 70, 18, cream, false, TextAlignmentOptions.MidlineLeft);
            }
            int medal = i < a.medals.Length ? a.medals[i] : -1;
            if (medal >= 0) FairTxt(_phase, "Ton record : " + a.scores[i] + " · " + FairMedalName[Mathf.Clamp(medal, 0, 3)], 580, 590, 760, 34, 22, cream, false);
            bool free = medal < 0, can = free || (a.retriesLeft > 0 && Flow != null && Flow.gold >= a.retryPrice);
            string label = free ? "JOUER" : a.retriesLeft <= 0 ? "PLUS DE REVANCHE" : "REJOUER · " + a.retryPrice + " PIÈCES";
            Button b = KitButton(_phase, can ? "bouton_rouge" : "bouton_sombre", label, 960, 700, 420, 84, label.Length > 14 ? 22 : 30, cream, () => { if (can) { _fairPick = -1; PlayFlow(FK.FairStart, i); } });
            b.interactable = can;
            if (!free && a.retriesLeft > 0) FairTxt(_phase, "revanches : " + a.retriesLeft + " · le meilleur score compte", 580, 748, 760, 28, 16, cream, false);
        }

        /// <summary>La Bouche : la Taupe échange les dents.</summary>
        private void FairLotsPanel(F.FairV a)
        {
            Color cream = UiKit.Cream;
            Image shade = FairBox(_phase, 0, 0, StageW, StageH, new Color(0f, 0f, 0f, 0.55f), "Ombre");
            MakeClickable(shade, () => { _fairPick = -1; Redraw(); });
            float h = 190 + a.lots.Count * 86;
            Image panel = FairBox(_phase, 560, 240, 800, h, new Color(0.07f, 0.04f, 0.08f, 0.96f), "Les lots");
            panel.raycastTarget = true;
            FairBox(_phase, 560, 240, 800, 8, UiKit.Red);
            FairTxt(_phase, "LA BOUCHE", 580, 262, 760, 56, 42, cream);
            FairTxt(_phase, "Tu as " + a.teeth + (a.teeth > 1 ? " dents." : " dent."), 580, 322, 760, 34, 22, UiKit.Ochre, false);
            for (int k = 0; k < a.lots.Count; k++)
            {
                F.FairLotV lot = a.lots[k]; int idx = lot.index; bool can = lot.can;
                string label = lot.price + (lot.price > 1 ? " DENTS" : " DENT") + " · " + Caps(lot.name);
                Button b = KitButton(_phase, can ? "bouton_jaune" : "bouton_sombre", label, 960, 420 + k * 86, 640, 70, 22, can ? UiKit.Ink : cream, () => { if (can) PlayFlow(FK.FairBuy, idx); });
                b.interactable = can;
            }
            FairTxt(_phase, "En partant, chaque dent restante est rachetée.", 580, 240 + h - 52, 760, 30, 17, cream, false);
        }

        /// <summary>
        /// Le Champion du festival (demandes de Loïc du 19 décembre) : le plus haut total des quatre stands. Toute la table voit son nom ; lui choisit :
        /// les pièces, ou l'anneau de commandement du Diable (sur la carte, une fois allumé, il choisit seul la route, sans vote).
        /// S'il prend l'anneau, une petite scène joue (l'anneau descend sur sa patte) avant que le choix parte. Aucun éclair blanc.
        /// </summary>
        private void FairChampionStage(F.FairV a)
        {
            Color cream = UiKit.Cream;
            if (!_fairChampSeen) { _fairChampSeen = true; Sfx.Play("foire_gros_lot", 0.9f); }
            FairBox(_phase, 0, 0, StageW, StageH, new Color(0.04f, 0.02f, 0.05f, 0.72f), "Ombre").raycastTarget = true;
            F.FairRowV row = a.rows.FirstOrDefault(r => r.player == a.champion);
            // un panneau plein sous le titre : l'enseigne de la fête (x 805 à 1055, y 165 à 260) se lisait à travers (24 décembre)
            FairBox(_phase, 500, 134, 920, 146, new Color(0.07f, 0.04f, 0.08f, 1f), "Panneau du Champion").raycastTarget = false;
            FairBox(_phase, 500, 134, 920, 6, UiKit.Ochre, "Filet du Champion").raycastTarget = false;
            FairTxt(_phase, "CHAMPION DU FESTIVAL", 360, 150, 1200, 70, 54, UiKit.Ochre);
            FairTxt(_phase, SeatName(a.champion) + (row != null ? " · " + row.total + " points" : ""), 360, 226, 1200, 50, 34, cream, false);
            bool pact = Now - _fairPactAt < FairPactSecs + 1f;
            // l'anneau au-dessus de la carte du Diable (son haut à y 545) ; les boutons de part et d'autre de la carte (x 810 à 1110)
            Image ring = ToyPiece(_phase, "foire_anneau_diable", 846, 282, 228, 251, 0.5f, 0f);
            if (ring != null)
            {
                RectTransform rrt = ring.rectTransform; float t0 = _fairPactAt;
                _mapAnim.Add((now, st) =>
                {
                    if (rrt == null) return;
                    float u = now - t0;
                    // au repos : il se balance ; pacte signé : il grossit, tourne et descend vers le bas de l'écran (la patte du Champion)
                    if (u < 0f || u > FairPactSecs + 1f) { rrt.localEulerAngles = new Vector3(0, 0, 5f * Mathf.Sin(st * 1.7f)); rrt.localScale = Vector3.one; return; }
                    float k = Mathf.Clamp01(u / FairPactSecs), e = k * k * (3f - 2f * k);
                    // il tourne autour de son milieu : autour du haut, il remontait sur le nom et les points du Champion (24 décembre)
                    float size = 1f + 0.9f * Mathf.Sin(e * Mathf.PI), turn = 2f * Mathf.PI * e, arm = 125.5f * size;
                    rrt.localScale = Vector3.one * size;
                    rrt.localEulerAngles = new Vector3(0, 0, 360f * e);
                    rrt.anchoredPosition = new Vector2(960f - arm * Mathf.Sin(turn), -(407.5f + 330f * e + 30f * Mathf.Sin(e * Mathf.PI)) + arm * Mathf.Cos(turn));
                });
            }
            if (!a.iChoose)
            {
                // les autres : à gauche de la carte du Diable (x 810 à 1110, y 545 à 1010), pas dessus
                FairTxt(_phase, "Le Diable lui parle à l'oreille…", 300, 760, 490, 44, 26, cream, false).fontStyle = FontStyles.Italic;
                FairTxt(_phase, a.championGold + " pièces, ou son anneau de commandement.", 300, 810, 490, 60, 22, cream, false);
                return;
            }
            if (pact)
            {
                FairTxt(_phase, "L'anneau est à toi.", 330, 776, 440, 50, 34, UiKit.Ochre);   // à gauche de la carte du Diable, pas sur elle
                float t0 = _fairPactAt;
                _mapAnim.Add((now, st) => { if (!_fairPactSent && now - t0 >= FairPactSecs) { _fairPactSent = true; PlayFlow(FK.FairChampion, 1); } });
                return;
            }
            KitButton(_phase, "bouton_jaune", a.championGold + " PIÈCES", 550, 800, 440, 88, 32, UiKit.Ink, () => PlayFlow(FK.FairChampion, 0));
            FairTxt(_phase, "Tout de suite, dans ta bourse.", 330, 716, 440, 30, 18, cream, false);
            Button b = KitButton(_phase, a.canPact ? "bouton_rouge" : "bouton_sombre", "L'ANNEAU DE COMMANDEMENT", 1395, 800, 540, 88, 22, cream, () =>
            {
                if (!a.canPact || Now - _fairPactAt < FairPactSecs + 1f) return;
                _fairPactAt = Now; _fairPactSent = false; Sfx.Play("foire_anneau", 1f); Sfx.Play("foire_cloche", 0.7f, 0.7f, 0.5f); Redraw();
            });
            b.interactable = a.canPact;
            FairTxt(_phase, "Sur la carte, quand tu l'allumes : pendant " + a.ringMoves + " déplacements, tu choisis seul la route. Il n'y a plus de vote.", 1125, 694, 540, 56, 18, cream, false);
        }

        /// <summary>
        /// L'anneau de commandement sur la grande carte, au moment de choisir la direction (à gauche du panneau SUD, y 604 à 656 ; le bouton ALLUMER sous « coche une annonce », y 702 à 750) :
        /// qui le porte, s'il est allumé et pour combien de routes ; chez son porteur, le bouton ALLUMER.
        /// </summary>
        public string DebugRingLine = "";
        public Vector2 DebugRingButton => new Vector2(1740f, 726f);
        private void GridRing(F.FlowView f, F.GridV g, int me)
        {
            DebugRingLine = "";
            if (g.ringHolder < 0 || (g.ringUsed && g.ringLeft <= 0)) return;
            bool mine = g.ringHolder == me, lit = g.ringLeft > 0;
            // à gauche du panneau SUD (x 1320 à 1510, y 590 à 650), qui occupe le milieu de la bande sous la boussole (PC, 19 décembre)
            Image ic = ToyPiece(_phase, "foire_anneau_diable", GridRx, 606f, 44f, 48f, 0.5f, 0f);
            if (ic != null && lit) { RectTransform irt = ic.rectTransform; _mapAnim.Add((now, st) => { if (irt != null) irt.localEulerAngles = new Vector3(0, 0, 9f * Mathf.Sin(st * 3f)); }); }
            string line = lit ? (mine ? "Ton anneau commande : clique une direction, la table part. Encore " + g.ringLeft + "." : SeatName(g.ringHolder) + " porte l'anneau du Diable : il choisit seul. Encore " + g.ringLeft + ".")
                : mine ? "L'anneau du Diable : " + g.ringMoves + " routes sans vote." : SeatName(g.ringHolder) + " porte l'anneau du Diable, éteint.";
            DebugRingLine = line;
            TextMeshProUGUI t = Txt(_phase, line, 18, lit ? UiKit.Red : UiKit.Ink, lit, TextAlignmentOptions.MidlineLeft);
            t.textWrappingMode = TextWrappingModes.Normal; t.enableAutoSizing = true; t.fontSizeMin = 11; t.fontSizeMax = 17;
            PlaceTL(t.rectTransform, GridRx + 52f, 604f, 300f, 52f);
            if (g.canRing)
            {
                Button b = KitButton(_phase, "bouton_rouge", "ALLUMER L'ANNEAU", 1740f, 726f, 270f, 48f, 19f, UiKit.Cream, () => { Sfx.Play("foire_anneau", 1f); PlayFlow(FK.Ring); });
                DebugTarget("grid:anneau", b.targetGraphic);
            }
        }

        private void FairResultBanner(F.FairV a)
        {
            int m = Mathf.Clamp(a.lastMedal, 0, 3);
            RectTransform box = UiKit.Rect("Résultat du stand", _phase);
            PlaceTL(box, 660, 96, 600, 172); // plein et jusqu'à y 268 : l'enseigne de la fête finit à y 260 et se lisait à travers (24 décembre)
            FairBox(box, 0, 0, 600, 172, new Color(0.07f, 0.04f, 0.08f, 1f));
            FairBox(box, 0, 0, 600, 6, m >= 1 ? UiKit.Ochre : UiKit.Red);
            ToyPiece(box, "foire_medaille_" + m, 24, 12, 104, 123);
            string name = a.lastStand < a.names.Length ? a.names[a.lastStand] : "";
            FairTxt(box, Caps(name), 140, 14, 440, 34, 20, UiKit.Cream, true, TextAlignmentOptions.MidlineLeft);
            FairTxt(box, FairMedalName[m] + " · " + a.lastScore, 140, 46, 440, 52, 38, m >= 1 ? UiKit.Ochre : UiKit.Cream, true, TextAlignmentOptions.MidlineLeft);
            FairTxt(box, a.lastGain > 0 ? "+" + a.lastGain + (a.lastGain > 1 ? " dents" : " dent") : m >= 1 ? "Pas mieux que ton record." : "Le Diable rit.", 140, 100, 440, 34, 21, UiKit.Cream, false, TextAlignmentOptions.MidlineLeft);
            float t0 = _fairResultAt; var cg = box.gameObject.AddComponent<CanvasGroup>(); cg.blocksRaycasts = false;
            _mapAnim.Add((now, st) =>
            {
                if (box == null) return;
                float u = now - t0;
                box.localScale = Vector3.one * (u < 0.25f ? 0.7f + 1.4f * u : 1.05f - 0.05f * Mathf.Clamp01((u - 0.25f) * 6f));
                cg.alpha = u > 4.5f ? 0f : u > 4f ? 1f - (u - 4f) * 2f : 1f;
            });
        }
    }
}
