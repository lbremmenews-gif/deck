using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;
using FK = Deck.Rules.Flow.IntentKind;

namespace Deck.UI
{
    /// <summary>
    /// Les nouvelles de l'étage sur la scène de théâtre (24 décembre, polissage) : « La Porte a changé de place », « La table a été détournée »,
    /// « Les enveloppes », « La Nuit tombe ». Avant, trois phrases en petit sur la page de droite de la carte, à côté d'une carte qui n'avait rien
    /// à dire. Maintenant : un grand dessin à gauche, la feuille à droite (celle du « Coup d'État », CoupStage.cs, mesures Ce…).
    /// Dessins et maquettes : Docs/maquette-vfx/nouvelles.js, qui lit les mesures Nw….
    /// </summary>
    public sealed partial class CombatScreen
    {
        private const float NwArt = 620f, NwX = 560f, NwY = 632f, NwRibW = 900f, NwSignK = 1.55f, NwSign1 = -160f, NwSign2 = 76f;

        private bool NewsStage(F.FlowView f, F.GridV g)
        {
            string art, band; int hue; uint ink;
            bool detour = g.detourTook >= 0;
            if (detour) { art = "nouvelle_poteau"; band = "SABOTAGE"; hue = NsRed; ink = 0x5d4585; }
            else if (g.title == "La Porte a changé de place") { art = "nouvelle_porte"; band = "SABOTAGE"; hue = 2; ink = 0x5d4585; }
            else if (g.title == "Les enveloppes") { art = "nouvelle_enveloppes"; band = "CAROLE HOTEL"; hue = 1; ink = 0xa8321f; }
            else if (g.title == "La Nuit tombe") { art = "nouvelle_nuit"; band = "TROP DE PAS"; hue = 0; ink = 0xa8321f; }
            else return false;
            if (_art == null || _art.Ui(art) == null) return false; // sans le dessin : la page de la carte, comme avant
            DebugGridTitle = Caps(g.title);
            Stage(_phase, hue, CeCardY, 52f);
            NewsRibbon(g.title, NwRibW);

            RectTransform left = UiKit.Rect("Dessin", _phase);
            Place(left, NwX, NwY, NwArt, NwArt);
            Image pic = Img(left, art, "Nouvelle"); pic.raycastTarget = false;
            UiKit.Stretch(pic.rectTransform);
            if (detour)
            {
                NewsSign(left, g.detourWant, false, "LA TABLE VOULAIT", NwSign1);
                NewsSign(left, g.detourTook, true, "ELLE EST PARTIE", NwSign2);
                DebugDetourSigns = g.detourWant + ">" + g.detourTook;
            }
            else if (art == "nouvelle_porte") NewsHop(pic.rectTransform);
            if (StageFirst(g)) TileDrop.Add(left, 0.12f);
            NewsSheet(f, g, band, UiKit.Hex((int)ink));
            return true;
        }

        /// <summary>La Porte détale : un petit saut saccadé, deux poses par demi-seconde (le reste de l'image ne bouge pas).</summary>
        private void NewsHop(RectTransform rt)
        {
            float t0 = Now;
            _mapAnim.Add((now, st) =>
            {
                if (rt == null) return;
                float y = Mathf.FloorToInt((now - t0) * 4f) % 2 == 0 ? 0f : 9f;
                rt.offsetMin = new Vector2(0f, y); rt.offsetMax = new Vector2(0f, y);
            });
        }

        /// <summary>Un écriteau du vote cloué au poteau, sa légende sur une bande de papier : raturé s'il était voulu, en rouge s'il a été pris.</summary>
        private void NewsSign(RectTransform on, int d, bool taken, string title, float cy)
        {
            if (d < 0 || d > 3) return;
            float w = (d % 2 == 0 ? 230f : 280f) * NwSignK, h = 76f * NwSignK;   // les proportions des dessins (400 × 132, 472 × 128)
            Image strip = Img(on, "ruban_titre", "Légende"); strip.raycastTarget = false; strip.color = UiKit.Cream;
            Local(strip.rectTransform, 0f, cy - h * 0.5f - 24f, 340f, 44f);
            TextMeshProUGUI cap = Txt(strip.rectTransform, title, 19, UiKit.Ink, true, TextAlignmentOptions.Center, 1);
            Local(cap.rectTransform, 0f, -1f, 250f, 30f);
            cap.textWrappingMode = TextWrappingModes.NoWrap; cap.enableAutoSizing = true; cap.fontSizeMin = 11; cap.fontSizeMax = 19;

            RectTransform box = UiKit.Rect("Écriteau " + GridDirNames[d], on);
            Local(box, 0f, cy, w, h);
            foreach (string part in taken ? new[] { "panneau_dir_", "panneau_dir_rouge_" } : new[] { "panneau_dir_", "panneau_dir_barre_" })
            {
                Image plate = Img(box, part + d, "Papier"); plate.raycastTarget = false;
                if (plate.sprite == null) { plate.gameObject.SetActive(false); continue; }
                Local(plate.rectTransform, 0f, 0f, w, h);
                if (part == "panneau_dir_barre_") plate.color = new Color(1f, 1f, 1f, 0.45f);   // pâle, sous le nom : on lit encore où elle voulait aller
            }
            TextMeshProUGUI lab = Txt(box, GridDirNames[d], 26f * NwSignK, taken ? UiKit.Red : UiKit.Ink, true, TextAlignmentOptions.Center, 4);
            Local(lab.rectTransform, (d == 1 ? -17f : d == 3 ? 17f : 0f) * NwSignK, (d == 0 ? 11f : d == 2 ? -11f : 0f) * NwSignK, 160f * NwSignK, 36f * NwSignK);
            lab.textWrappingMode = TextWrappingModes.NoWrap; lab.enableAutoSizing = true; lab.fontSizeMin = 16; lab.fontSizeMax = 26f * NwSignK;
        }

        /// <summary>Le titre en gothique sur le ruban ocre, sous la barre du haut.</summary>
        private void NewsRibbon(string title, float w, float y = CeRibY)
        {
            Image rib = Img(_phase, "ruban_titre", "Ruban"); rib.raycastTarget = false; rib.color = UiKit.Hex(0xe0ac35);
            Place(rib.rectTransform, 960f, y, w, 104f);
            TextMeshProUGUI head = Txt(rib.rectTransform, title, 48, UiKit.Ink, true, TextAlignmentOptions.Center);
            Gothic(head, title);
            Local(head.rectTransform, 0f, 3f, w - 180f, 66f);
            head.textWrappingMode = TextWrappingModes.NoWrap; head.enableAutoSizing = true; head.fontSizeMin = 24; head.fontSizeMax = 48;
        }

        /// <summary>La feuille de droite : un bandeau de couleur, les phrases de l'avis, puis CONTINUER (ou qui on attend).</summary>
        private void NewsSheet(F.FlowView f, F.GridV g, string head, Color hue)
        {
            RectTransform sheet = UiKit.Rect("Feuille", _phase);
            Place(sheet, CeSheetX, CeSheetY, CeSheetW, CeSheetH);
            Image paper = Img(sheet, "paquet_feuille", "Papier"); paper.raycastTarget = false;
            if (paper.sprite == null) paper.color = UiKit.Cream;
            UiKit.Stretch(paper.rectTransform);
            Image band = Img(sheet, "paquet_bandeau", "Bandeau"); band.raycastTarget = false; band.color = hue;
            Local(band.rectTransform, 0f, -(CeSheetH - CeBand) * 0.5f, CeSheetW, CeBand);
            TextMeshProUGUI nm = Txt(band.rectTransform, head, 30, UiKit.Cream, true, TextAlignmentOptions.Center, 3);
            Local(nm.rectTransform, 0f, 0f, CeSheetW - 60f, 48f); nm.enableAutoSizing = true; nm.fontSizeMin = 18; nm.fontSizeMax = 30;

            SaidLines said = new SaidLines(SceneLines(g.lines), line =>
            {
                TextMeshProUGUI t = Txt(sheet, KeepTogether(line), 27, UiKit.Ink, false, TextAlignmentOptions.Center);
                t.textWrappingMode = TextWrappingModes.Normal;
                t.lineSpacing = 4f;
                return t;
            }).Fit(CeSheetW - 96f, CeTextH, 27f, 16f, 0.7f);
            said.Lay(Local, 0f, -CeSheetH * 0.5f + CeBand + 14f + (CeTextH - said.Height) * 0.5f);

            float by = CeSheetY + CeSheetH * 0.5f - 58f;
            if (g.acked) { WaitLine(_phase, WaitFor(f), by, CeSheetX, CeSheetW - 80f); return; }
            Button b = KitButton(_phase, "bouton_jaune", "CONTINUER", CeSheetX, by, 320f, 76f, 26f, UiKit.Ink, () => PlayFlow(FK.MapAck));
            DebugTarget("grid:ack", b.targetGraphic);
        }
    }
}
