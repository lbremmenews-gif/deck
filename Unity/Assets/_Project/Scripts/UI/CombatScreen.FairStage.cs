using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;
using FK = Deck.Rules.Flow.IntentKind;

namespace Deck.UI
{
    /// <summary>
    /// Fête foraine : les portes des stands, l'ardoise, le ticket du résultat et la scène du Champion (24 décembre : tickets de fête à la place des rectangles sombres).
    /// Les images (foire_ticket, foire_ticket_petit, foire_choix) : Docs/maquette-vfx/foirefiche.js, qui lit les mesures Fc… ci-dessous.
    /// </summary>
    public sealed partial class CombatScreen
    {
        // le ticket du titre, puis les deux choix du Champion de part et d'autre de la carte du Diable (x 810 à 1110)
        private const float FcTitleY = 116f, FcTitleW = 920f, FcTitleH = 150f, FcLeft = 560f, FcRight = 1360f, FcTop = 566f, FcW = 480f, FcH = 254f, FcButton = 200f;
        // le ticket du résultat d'un stand
        private const float FcResultW = 640f, FcResultH = 172f;

        /// <summary>Les portes des quatre stands tirés pour cette fête (on voit le stand derrière). En jeu : un clic ouvre la fiche, ma médaille pend à l'enseigne.</summary>
        private void FairDoors(F.FairV a, bool live)
        {
            for (int i = 0; i < FairStandRect.Length && i < a.names.Length; i++)
            {
                float[] r = FairStandRect[i]; int stand = i;
                Image door = ToyPiece(_phase, "foire_porte_" + (i < a.ids.Length ? a.ids[i] : ""), FairDoorX[i] - 170f, 104f, 340, 540);
                if (door != null) door.raycastTarget = false;
                int m = i < a.medals.Length ? a.medals[i] : -1;
                if (live)
                {
                    Image hit = FairBox(_phase, r[0], r[1], r[2] - r[0], r[3] - r[1], new Color(1f, 1f, 1f, 0f), "Stand " + a.names[i]);
                    if (!a.ready) MakeClickable(hit, () => { _fairPick = _fairPick == stand ? -1 : stand; Redraw(); });
                    // un petit carton pendu au bas de la porte ; le bandeau noir du haut coupait en deux l'enseigne peinte derrière
                    if (m < 0) FairNote("Essai offert", (r[0] + r[2]) * 0.5f, r[3] - 48f, 190f, i % 2 == 0 ? 3f : -3f, UiKit.Red);
                }
                if (m < 0) continue;
                Image med = ToyPiece(_phase, "foire_medaille_" + m, r[2] - 80, r[1] - 6, 80, 95, 0.5f, 0f);
                if (med == null) continue;
                RectTransform mrt = med.rectTransform; float ph = i * 1.3f;
                _mapAnim.Add((now, st) => { if (mrt != null) mrt.localEulerAngles = new Vector3(0, 0, 7f * Mathf.Sin(st * 1.6f + ph)); });
            }
        }

        /// <summary>L'ardoise : les points et les dents de toute la table, à la craie.</summary>
        private void FairSlateRows(F.FairV a)
        {
            Color cream = UiKit.Cream;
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
        }

        /// <summary>
        /// Le Champion du festival (demandes de Loïc du 19 décembre) : le plus haut total des quatre stands. Toute la table voit son nom ; lui choisit :
        /// les pièces, ou l'anneau de commandement du Diable (sur la carte, une fois allumé, il choisit seul la route, sans vote).
        /// S'il prend l'anneau, une petite scène joue (l'anneau descend sur sa patte) avant que le choix parte. Aucun éclair blanc.
        /// </summary>
        private void FairChampionStage(F.FairV a)
        {
            Color ink = UiKit.Ink, soft = UiKit.Hex(0x4a4450);
            if (!_fairChampSeen) { _fairChampSeen = true; Sfx.Play("foire_gros_lot", 0.9f); }
            // l'allée reste ouverte et l'ardoise lisible : les portes n'étaient plus que quatre trous noirs, et l'ardoise était vide
            FairDoors(a, false);
            FairSlateRows(a);
            FairBox(_phase, 0, 0, StageW, StageH, new Color(0.04f, 0.02f, 0.05f, 0.5f), "Ombre").raycastTarget = true;
            F.FairRowV row = a.rows.FirstOrDefault(r => r.player == a.champion);
            RectTransform head = FairTicket("foire_ticket", 960f - FcTitleW * 0.5f, FcTitleY, FcTitleW, FcTitleH, UiKit.Ochre, "Ticket du Champion");
            Gothic(FairLine(head, "Champion du festival", FcTitleW * 0.5f, 54f, 780f, 66f, 54f, ink, false), "Champion du festival");
            FairLine(head, SeatName(a.champion) + (row != null ? " · " + row.total + " points" : ""), FcTitleW * 0.5f, 107f, 780f, 40f, 29f, ink, true);

            bool pact = Now - _fairPactAt < FairPactSecs + 1f;
            // l'anneau au-dessus de la carte du Diable (son haut à y 545)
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
                RectTransform wait = FairTicket("foire_choix", FcLeft - FcW * 0.5f, FcTop, FcW, FcH, Color.white, "Le Diable parle au Champion");
                FairLine(wait, "Le Diable lui parle à l'oreille…", FcW * 0.5f, 84f, 420f, 72f, 27f, ink, false).fontStyle = FontStyles.Italic;
                FairLine(wait, a.championGold + " pièces, ou son anneau de commandement.", FcW * 0.5f, 172f, 420f, 72f, 23f, soft, false);
                return;
            }
            if (pact)
            {
                RectTransform done = FairTicket("foire_choix", FcLeft - FcW * 0.5f, FcTop, FcW, FcH, Color.white, "L'anneau est à toi");   // à gauche de la carte du Diable, pas sur elle
                Gothic(FairLine(done, "L'anneau est à toi", FcW * 0.5f, FcH * 0.5f, 430f, 80f, 46f, UiKit.Red, false), "L'anneau est à toi");
                float t0 = _fairPactAt;
                _mapAnim.Add((now, st) => { if (!_fairPactSent && now - t0 >= FairPactSecs) { _fairPactSent = true; PlayFlow(FK.FairChampion, 1); } });
                return;
            }
            FairChoice(FcLeft, "foire_prix_pieces", 160f, 136f, "Tout de suite, dans ta bourse.", "PRENDRE " + a.championGold + " PIÈCES", "bouton_jaune", ink, true, () => PlayFlow(FK.FairChampion, 0));
            FairChoice(FcRight, "foire_anneau_diable", 116f, 128f, "Allume-le sur la carte. Tu choisis seul les " + a.ringMoves + " routes suivantes.", "PRENDRE L'ANNEAU", a.canPact ? "bouton_rouge" : "bouton_sombre", UiKit.Cream, a.canPact, () =>
            {
                if (!a.canPact || Now - _fairPactAt < FairPactSecs + 1f) return;
                _fairPactAt = Now; _fairPactSent = false; Sfx.Play("foire_anneau", 1f); Sfx.Play("foire_cloche", 0.7f, 0.7f, 0.5f); Redraw();
            });
        }

        /// <summary>Un des deux choix du Champion : le dessin, ce que ça donne, le bouton.</summary>
        private void FairChoice(float cx, string art, float w, float h, string text, string label, string button, Color labelInk, bool can, System.Action pick)
        {
            RectTransform card = FairTicket("foire_choix", cx - FcW * 0.5f, FcTop, FcW, FcH, Color.white, "Choix " + label);
            ToyPiece(card, art, 104f - w * 0.5f, 86f - h * 0.5f, w, h);
            TextMeshProUGUI t = FairTxt(card, text, 194f, 26f, 262f, 124f, 23f, UiKit.Ink, false, TextAlignmentOptions.MidlineLeft);
            t.enableAutoSizing = true; t.fontSizeMin = 17f; t.fontSizeMax = 23f;
            Button b = KitButton(card, button, label, 0f, 0f, 400f, 74f, 26f, labelInk, pick);
            PlaceTL((RectTransform)b.transform, (FcW - 400f) * 0.5f, FcButton - 37f, 400f, 74f);
            b.interactable = can;
        }

        /// <summary>Un carton de la fête (ticket aux bouts dentelés, ou carton de choix) posé sur l'allée ; la couleur teinte le papier.</summary>
        private RectTransform FairTicket(string sprite, float x, float y, float w, float h, Color paper, string name)
        {
            Image im = Img(_phase, sprite, name);
            im.color = im.sprite == null && paper == Color.white ? UiKit.Cream : paper;
            im.raycastTarget = false;
            PlaceTL(im.rectTransform, x, y, w, h);
            return im.rectTransform;
        }

        /// <summary>Le résultat d'un essai, sur un ticket : la médaille, le score, les dents gagnées.</summary>
        private void FairResultBanner(F.FairV a)
        {
            int m = Mathf.Clamp(a.lastMedal, 0, 3);
            Color ink = UiKit.Ink;
            // posé sur le cadre vide, entre les deux portes du milieu (x 740 à 1175) : au-dessus, il cachait le nom des stands voisins
            RectTransform box = FairTicket("foire_ticket_petit", 960f - FcResultW * 0.5f, 400f - FcResultH * 0.5f, FcResultW, FcResultH, UiKit.Cream, "Résultat du stand");
            Place(box, 960f, 400f, FcResultW, FcResultH); // centré : il rétrécit sur place
            ToyPiece(box, "foire_medaille_" + m, 52, 25, 104, 123);
            string name = a.lastStand >= 0 && a.lastStand < a.names.Length ? a.names[a.lastStand] : "";
            FairTxt(box, name, 180, 16, 420, 42, 31, ink, false, TextAlignmentOptions.MidlineLeft);
            FairTxt(box, FairMedalName[m] + " · " + a.lastScore, 180, 56, 420, 54, 42, m >= 1 ? ink : UiKit.Red, true, TextAlignmentOptions.MidlineLeft);
            FairTxt(box, a.lastGain > 0 ? "+" + a.lastGain + (a.lastGain > 1 ? " dents" : " dent") : m >= 1 ? "Pas mieux que ton record." : "Le Diable rit.", 180, 110, 440, 42, 27, a.lastGain > 0 ? UiKit.Red : ink, a.lastGain > 0, TextAlignmentOptions.MidlineLeft);
            float t0 = _fairResultAt; var cg = box.gameObject.AddComponent<CanvasGroup>(); cg.blocksRaycasts = false;
            _mapAnim.Add((now, st) =>
            {
                if (box == null) return;
                float u = now - t0;
                box.localScale = Vector3.one * 0.68f * (u < 0.25f ? 0.7f + 1.4f * u : 1.05f - 0.05f * Mathf.Clamp01((u - 0.25f) * 6f));
                cg.alpha = u > 4.5f ? 0f : u > 4f ? 1f - (u - 4f) * 2f : 1f;
            });
        }
    }
}
