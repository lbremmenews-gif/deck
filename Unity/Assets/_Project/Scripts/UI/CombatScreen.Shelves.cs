using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// Les reliques et les fioles de la Collection, rangées sur de vraies étagères (24 décembre, Loïc : « tu n'arrêtes jamais » de rendre le jeu
    /// plus beau). Avant : des dessins et des textes semés sur la page. Maintenant, un cabinet de curiosités : un mur peint, une planche, les
    /// objets posés dessus, et une étiquette pendue sous chacun. Une relique d'une page pas encore ouverte attend sous un drap.
    /// Maquette et images : node Docs/maquette-vfx/etageres.js (les mesures y sont lues dans ce fichier).
    /// </summary>
    public sealed partial class CombatScreen
    {
        // une rangée, depuis son haut : le mur (ShNicheH de haut), le dessus de la planche (ShFoot, où posent les objets), l'étiquette dessous
        private const float ShTop = 14f, ShStep = 376f, ShNicheH = 186f, ShPlankY = 170f, ShFoot = 182f, ShIcon = 170f, ShTagY = 198f, ShTagH = 154f;
        private static readonly Color ShelfRelics = UiKit.Hex(0xdba380), ShelfFioles = UiKit.Hex(0xa9c2a0), ShelfTrophies = UiKit.Hex(0x3a60ad);

        private float DrawItems(RectTransform c, List<(string id, string name, string text, bool relic)> items)
        {
            const float colW = 442f;
            int rows = Mathf.CeilToInt(items.Count / 4f);
            bool relics = items.Count > 0 && items[0].relic;
            for (int r = 0; r < rows; r++) Shelf(c, ShTop + r * ShStep, relics ? ShelfRelics : ShelfFioles);
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                float x = 76f + (i % 4) * colW, y = ShTop + (i / 4) * ShStep, cx = x + colW * 0.5f;
                bool shut = it.id.Length == 0; // pas encore gagnée
                // l'objet : 94 % de sa hauteur, puis un peu de vide ; son pied pose sur la planche
                RectTransform icon = UiKit.Rect("Icône " + it.name, c);
                PlaceTL(icon, cx - ShIcon * 0.5f, y + ShFoot - ShIcon * 0.94f, ShIcon, ShIcon);
                Texture2D tex = shut ? null : it.relic ? RelicTex(it.id) : FioleTex(it.id);
                if (tex != null) { var ri = icon.gameObject.AddComponent<RawImage>(); ri.texture = tex; ri.raycastTarget = false; }
                else
                {
                    Image p = icon.gameObject.AddComponent<Image>(); p.sprite = _art != null ? _art.Ui("etagere_drap") : null; p.raycastTarget = false;
                    if (p.sprite == null) p.color = UiKit.Muted;
                }

                // l'étiquette : elle se balance d'un rien quand on passe la souris, et l'objet se soulève
                RectTransform tag = UiKit.Rect("Étiquette " + it.name, c);
                PlaceTL(tag, cx - 212f, y + ShTagY, 424f, ShTagH);
                Image paper = Img(tag, "etagere_etiquette", "Papier"); paper.raycastTarget = false; UiKit.Stretch(paper.rectTransform);
                if (paper.sprite == null) paper.color = UiKit.Cream;
                TextMeshProUGUI n = Txt(tag, it.name, 25, UiKit.Ink, true, TextAlignmentOptions.Center);
                n.textWrappingMode = TextWrappingModes.NoWrap; n.enableAutoSizing = true; n.fontSizeMin = 14; n.fontSizeMax = 25;
                Local(n.rectTransform, 0f, 40f - ShTagH * 0.5f, 350f, 36f);
                TextMeshProUGUI t = Txt(tag, it.text, 21, shut ? UiKit.Muted : UiKit.Ink, false, TextAlignmentOptions.Center);
                if (shut) t.fontStyle = FontStyles.Italic;
                t.textWrappingMode = TextWrappingModes.Normal; t.enableAutoSizing = true; t.fontSizeMin = 13; t.fontSizeMax = 21;
                Local(t.rectTransform, 0f, 97f - ShTagH * 0.5f, 384f, 84f);

                Image zone = Img(c, "__aucun", "Survol " + it.name); zone.sprite = null; zone.color = new Color(1f, 1f, 1f, 0.004f); zone.canvasRenderer.cullTransparentMesh = false;
                PlaceTL(zone.rectTransform, cx - 110f, y + 4f, 220f, ShFoot - 4f); zone.raycastTarget = true;
                HoverLift.Add(zone, icon, new Vector2(0f, -10f));
                DebugCollectionCards++;
            }
            return ShTop + rows * ShStep;
        }

        /// <summary>
        /// Les trophées, sous les étagères des reliques : un titre, puis pour chacun une niche bleue, son dessin sur la planche, son nom,
        /// ce qu'il fait, et la seule façon de le gagner (« Le Diable par la Queue » : en battant le possédé quand il se révèle).
        /// </summary>
        private float DrawTrophies(RectTransform c, List<F.RelicV> list, float y)
        {
            DebugCollectionTrophies = list.Count; DebugCollectionTrophyBottom = 0f; DebugCollectionTrophyHow = "";
            if (list.Count == 0) return y;
            y += 6f;
            string head = list.Count > 1 ? "Trophées" : "Trophée";
            TextMeshProUGUI gt = Txt(c, "<b>" + head + "</b>   <i><color=#6f6559>ne sort d'aucun coffre</color></i>", 25, UiKit.Ink, false, TextAlignmentOptions.MidlineLeft);
            PlaceTL(gt.rectTransform, 76, y, 700, 36);
            float tw = gt.GetPreferredValues().x;
            InkStroke(c, 76 + tw + 24f, y + 19f, 1768 - tw - 24f, 2, 0f);
            y += 54f;
            foreach (F.RelicV r in list)
            {
                Shelf(c, y, ShelfTrophies);
                RectTransform icon = UiKit.Rect("Icône " + r.name, c);
                PlaceTL(icon, 120f, y + ShFoot - ShIcon * 0.94f, ShIcon, ShIcon);
                Texture2D tex = RelicTex(r.id);
                if (tex != null) { var ri = icon.gameObject.AddComponent<RawImage>(); ri.texture = tex; ri.raycastTarget = false; }
                else { Image p = icon.gameObject.AddComponent<Image>(); p.color = UiKit.Muted; }
                Image crown = Img(c, "picto_couronne", "Trophée"); crown.raycastTarget = false;
                PlaceTL(crown.rectTransform, 340f, y + 22f, 44f, 44f);
                TextMeshProUGUI n = Txt(c, r.name, 29, UiKit.Cream, true, TextAlignmentOptions.MidlineLeft);
                PlaceTL(n.rectTransform, 398f, y + 24f, 1380f, 40f);
                TextMeshProUGUI t = Txt(c, r.text, 22, UiKit.Cream, false, TextAlignmentOptions.MidlineLeft);
                PlaceTL(t.rectTransform, 340f, y + 76f, 1440f, 32f);
                TextMeshProUGUI hw = Txt(c, r.how, 20, UiKit.Hex(0xf0cf7a), false, TextAlignmentOptions.TopLeft);
                hw.fontStyle = FontStyles.Italic; hw.textWrappingMode = TextWrappingModes.Normal;
                hw.enableAutoSizing = true; hw.fontSizeMin = 14; hw.fontSizeMax = 20;
                PlaceTL(hw.rectTransform, 340f, y + 116f, 1440f, 46f);
                DebugCollectionCards++;
                DebugCollectionTrophyHow = r.how;
                y += 240f;
                DebugCollectionTrophyBottom = y;
            }
            return y;
        }

        /// <summary>Un mur peint et sa planche, sur toute la largeur de la page.</summary>
        private void Shelf(RectTransform c, float y, Color paint)
        {
            Image wall = Img(c, "etagere_niche", "Mur de l'étagère"); wall.color = paint; wall.raycastTarget = false;
            PlaceTL(wall.rectTransform, 76f, y, 1768f, ShNicheH);
            Image plank = Img(c, "etagere_planche", "Planche"); plank.raycastTarget = false;
            if (plank.sprite == null) plank.color = TableWood;
            PlaceTL(plank.rectTransform, 52f, y + ShPlankY, 1816f, 52f);
        }
    }
}
