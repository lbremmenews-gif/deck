using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;
using FK = Deck.Rules.Flow.IntentKind;

namespace Deck.UI
{
    /// <summary>
    /// Fête foraine : la fiche d'un stand et le comptoir de la Taupe, sur une même affiche crème sous un auvent rayé (24 décembre ; avant, deux rectangles sombres).
    /// Les images (foire_fiche, foire_prix_*) et la maquette : Docs/maquette-vfx/foirefiche.js, qui lit les mesures Fp… ci-dessous.
    /// </summary>
    public sealed partial class CombatScreen
    {
        // l'affiche à l'écran ; le reste est compté depuis son coin haut gauche
        private const float FpX = 380f, FpY = 172f, FpW = 1160f, FpH = 736f, FpAwning = 110f;
        // la fiche d'un stand : sa porte à gauche, le reste en colonne à droite
        private const float FpDoorX = 232f, FpDoorY = 418f, FpDoorW = 284f, FpColX = 756f, FpColW = 660f;
        private const float FpName = 176f, FpSkill = 234f, FpRule = 312f, FpMedal = 430f, FpMedalStep = 210f, FpRecord = 516f, FpPlay = 598f, FpFoot = 668f;
        // le comptoir : les lots côte à côte
        private const float FpLotTitle = 164f, FpLotTeeth = 230f, FpLotStep = 264f, FpLotArt = 268f, FpLotName = 472f, FpLotText = 522f, FpLotButton = 604f, FpLotFoot = 676f;

        /// <summary>L'affiche posée sur l'allée assombrie ; un clic à côté la referme.</summary>
        private RectTransform FairPoster(string name)
        {
            Image shade = FairBox(_phase, 0, 0, StageW, StageH, new Color(0.04f, 0.02f, 0.05f, 0.6f), "Ombre");
            MakeClickable(shade, () => { _fairPick = -1; Redraw(); });
            Image sheet = Img(_phase, "foire_fiche", name);
            sheet.color = sheet.sprite == null ? UiKit.Cream : Color.white;
            sheet.raycastTarget = true;   // un clic sur la feuille ne la referme pas
            PlaceTL(sheet.rectTransform, FpX, FpY, FpW, FpH);
            return sheet.rectTransform;
        }

        /// <summary>Une ligne centrée en (cx, cy) de l'affiche.</summary>
        private TextMeshProUGUI FairLine(RectTransform sheet, string s, float cx, float cy, float w, float h, float size, Color c, bool bold)
        {
            TextMeshProUGUI t = FairTxt(sheet, s, cx - w * 0.5f, cy - h * 0.5f, w, h, size, c, bold);
            t.raycastTarget = false;
            return t;
        }

        /// <summary>La fiche d'un stand : sa porte, son nom, ce qu'il demande, les trois médailles, mon record, JOUER.</summary>
        private void FairStandPanel(F.FairV a, int i)
        {
            Color ink = UiKit.Ink, soft = new Color(ink.r, ink.g, ink.b, 0.78f);
            RectTransform sheet = FairPoster("Fiche du stand");
            string id = i < a.ids.Length ? a.ids[i] : "";
            const float doorH = FpDoorW * 540f / 340f;
            Image door = ToyPiece(sheet, "foire_porte_" + id, FpDoorX - FpDoorW * 0.5f, FpDoorY - doorH * 0.5f, FpDoorW, doorH);
            if (door != null) { door.raycastTarget = false; door.rectTransform.localEulerAngles = new Vector3(0f, 0f, 2f); }

            TextMeshProUGUI title = Gothic(FairLine(sheet, a.names[i], FpColX, FpName, FpColW, 70f, 58f, ink, false), a.names[i]);
            title.textWrappingMode = TextWrappingModes.NoWrap; title.enableAutoSizing = true; title.fontSizeMin = 36f; title.fontSizeMax = 58f;
            if (i < a.skills.Length) FairLine(sheet, Caps(a.skills[i]), FpColX, FpSkill, FpColW, 32f, 22f, UiKit.Red, true);
            if (i < a.rules.Length)
            {
                TextMeshProUGUI rule = FairLine(sheet, a.rules[i], FpColX, FpRule, FpColW - 40f, 112f, 27f, ink, false);
                rule.enableAutoSizing = true; rule.fontSizeMin = 20f; rule.fontSizeMax = 27f;
            }

            // les trois médailles : le score qu'il faut, les dents qu'elle vaut
            int[] th = { a.bronze, a.silver, a.gold };
            for (int m = 1; m <= 3; m++)
            {
                float x = FpColX + (m - 2) * FpMedalStep;
                ToyPiece(sheet, "foire_medaille_" + m, x - 88f, FpMedal - 47f, 80f, 94f);
                FairTxt(sheet, th[m - 1] + " pts", x + 4f, FpMedal - 34f, 110f, 34f, 26f, ink, true, TextAlignmentOptions.MidlineLeft);
                FairTxt(sheet, m + (m > 1 ? " dents" : " dent"), x + 4f, FpMedal + 1f, 110f, 30f, 22f, soft, false, TextAlignmentOptions.MidlineLeft);
            }

            int medal = i < a.medals.Length ? a.medals[i] : -1;
            bool free = medal < 0, can = free || (a.retriesLeft > 0 && Flow != null && Flow.gold >= a.retryPrice);
            FairLine(sheet, free ? "Le premier essai est offert." : "Ton record : " + a.scores[i] + " · " + FairMedalName[Mathf.Clamp(medal, 0, 3)].ToLowerInvariant(), FpColX, FpRecord, FpColW, 34f, 23f, ink, false);
            string label = free ? "JOUER" : a.retriesLeft <= 0 ? "PLUS DE REVANCHE" : "REJOUER · " + a.retryPrice + " PIÈCES";
            Button b = KitButton(sheet, can ? "bouton_rouge" : "bouton_sombre", label, 0f, 0f, 420f, 84f, label.Length > 14 ? 25f : 32f, UiKit.Cream, () => { if (can) { _fairPick = -1; PlayFlow(FK.FairStart, i); } });
            PlaceTL((RectTransform)b.transform, FpColX - 210f, FpPlay - 42f, 420f, 84f);
            b.interactable = can;
            if (!free && a.retriesLeft > 0)
                FairLine(sheet, (a.retriesLeft > 1 ? "Il te reste " + a.retriesLeft + " revanches." : "Il te reste une revanche.") + " Le meilleur score compte.", FpColX, FpFoot, FpColW, 30f, 20f, soft, false);
        }

        /// <summary>La Bouche : la Taupe échange les dents contre un lot. Chaque lot a son dessin, ce qu'il donne et son prix sur le bouton.</summary>
        private void FairLotsPanel(F.FairV a)
        {
            Color ink = UiKit.Ink, soft = new Color(ink.r, ink.g, ink.b, 0.78f);
            const float mid = FpW * 0.5f;
            RectTransform sheet = FairPoster("Les lots");
            Gothic(FairLine(sheet, "La Bouche", mid, FpLotTitle, 700f, 70f, 58f, ink, false), "La Bouche");
            ToyPiece(sheet, "foire_dent", mid - 52f, FpLotTeeth - 24f, 38f, 48f);
            FairTxt(sheet, "× " + a.teeth, mid - 4f, FpLotTeeth - 24f, 160f, 48f, 32f, ink, true, TextAlignmentOptions.MidlineLeft);
            for (int k = 0; k < a.lots.Count; k++)
            {
                F.FairLotV lot = a.lots[k]; int idx = lot.index; bool can = lot.can;
                float cx = FairLotX(k, a.lots.Count);
                Image art = ToyPiece(sheet, "foire_prix_" + lot.id, cx - 100f, FpLotArt, 200f, 170f);
                if (art != null) { art.raycastTarget = false; if (!can) art.color = new Color(1f, 1f, 1f, 0.45f); }
                FairLine(sheet, lot.name, cx, FpLotName, 256f, 36f, 25f, ink, true);
                FairLine(sheet, lot.text, cx, FpLotText, 236f, 58f, 20f, soft, false);
                Button b = KitButton(sheet, can ? "bouton_jaune" : "bouton_sombre", lot.price + (lot.price > 1 ? " DENTS" : " DENT"), 0f, 0f, 220f, 70f, 25f, can ? ink : UiKit.Cream, () => { if (can) PlayFlow(FK.FairBuy, idx); });
                PlaceTL((RectTransform)b.transform, cx - 110f, FpLotButton - 35f, 220f, 70f);
                b.interactable = can;
                if (can && art != null) HoverLift.Add(b.GetComponent<Image>(), art.rectTransform, new Vector2(0f, 8f));
            }
            FairLine(sheet, "En partant, chaque dent restante est rachetée.", mid, FpLotFoot, 900f, 30f, 20f, soft, false);
        }

        private static float FairLotX(int k, int n) => FpW * 0.5f + (k - (n - 1) * 0.5f) * FpLotStep;

        /// <summary>Tests : le bouton JOUER de la fiche, le bouton d'un des quatre lots.</summary>
        public Vector2 DebugFairPlay => new Vector2(FpX + FpColX, FpY + FpPlay);
        public Vector2 DebugFairLot(int i) => new Vector2(FpX + FairLotX(i, 4), FpY + FpLotButton);
    }
}
