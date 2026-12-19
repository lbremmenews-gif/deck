using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Les notes de mise à jour (Loïc, 18 décembre : « ajoute un écran de "note de mise à jour" à chaque nouvelle bêta quand on lance
    /// le jeu »). À chaque nouvelle bêta : changer <see cref="ReleaseNotes.Id"/>, le titre et les lignes. L'écran se montre une fois,
    /// au lancement, après le message du vocal ; la bêta déjà lue est gardée dans les préférences du joueur (clé « notes_vues »).
    /// </summary>
    public static class ReleaseNotes
    {
        /// <summary>Le nom de cette bêta : tant que le joueur n'a pas lu ces notes-là, elles s'ouvrent au lancement.</summary>
        public const string Id = "beta-7-ter";
        public const string Title = "NOTES DE MISE À JOUR";
        public const string Subtitle = "Bêta 7 ter · 19 décembre";
        /// <summary>Une ligne par changement, courte (une seule ligne à l'écran : 80 caractères au plus), onze au plus.</summary>
        public static readonly string[] Lines =
        {
            "Plus aucun flash blanc pendant les combats.",
            "La direction se vote de nouveau. « Je conteste ! » est retiré.",
            "« Où aller ? » : une boussole vivante et quatre écriteaux à cliquer.",
            "Melchisédech ne pose plus de carte face cachée. Les cartes du Hibou changent.",
            "Le Diable de la chambre 145 attend à chaque étage du Carole Hotel.",
            "Les Roues du Trône ont leur animation. Le héros révélé a ses propres coups.",
            "Le Crapaud forge moins vite, et sa Cuirasse protège moins.",
            "Une carte qui grossit en main écrit son chiffre du moment, en vert.",
            "Le possédé peut montrer une fiche piégée : une fiche montrée peut mentir.",
            "Événements plus courts. Les héros débloqués rejoignent la rangée du menu.",
            "Corrigé : coût des cartes illisible, vie du haut fausse, énergie à 0/3.",
        };

        public static bool Unseen => PlayerPrefs.GetString("notes_vues", "") != Id;
        public static void MarkSeen() { PlayerPrefs.SetString("notes_vues", Id); PlayerPrefs.Save(); }
    }

    public sealed partial class TitleMenu
    {
        /// <summary>Pour le test : l'écran des notes est-il montré, combien de lignes, et la plus petite taille d'écriture d'une ligne.</summary>
        public bool DebugNotesShown => _current == Page.Notes;
        public int DebugNotesLines;
        public float DebugNotesMinSize;
        public bool DebugNotesOverflow;

        /// <summary>Au lancement seulement, une fois par bêta, et jamais pendant un test (lancé avec un argument « -deck-… »).</summary>
        private static bool NotesAtLaunch() => ReleaseNotes.Unseen && !TestLaunch();

        private static bool TestLaunch()
        {
            foreach (string a in Environment.GetCommandLineArgs()) if (a != null && a.StartsWith("-deck-", StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>Une feuille du Livre, posée devant lui : le titre, la bêta, une ligne par changement, et « C'EST LU ».</summary>
        private void DrawNotes()
        {
            const float W = 1000f, H = 800f, LineH = 42f;
            RectTransform panel = UiKit.Rect("Notes de mise à jour", _page);
            Place(panel, 960, 540, W, H);
            Image bg = Img(panel, null, "Fond"); Stretch(bg.rectTransform); bg.color = UiKit.Cream;
            UiKit.InkOutline(bg.gameObject, 5f);
            TextMeshProUGUI title = Txt(panel, ReleaseNotes.Title, 36, UiKit.Ink, true, TextAlignmentOptions.Center, 3);
            Local(title.rectTransform, 0, -338, 900, 56);
            TextMeshProUGUI sub = Txt(panel, ReleaseNotes.Subtitle, 22, UiKit.Red, true, TextAlignmentOptions.Center, 2);
            Local(sub.rectTransform, 0, -288, 900, 34);
            Image rule = Img(panel, null, "Filet"); rule.color = UiKit.Ink;
            Local(rule.rectTransform, 0, -260, 860, 3);
            int n = Mathf.Min(ReleaseNotes.Lines.Length, 11);
            float top = -236f + (11 - n) * LineH * 0.5f;   // moins de onze lignes : le bloc reste au milieu de sa place
            DebugNotesLines = 0; DebugNotesMinSize = 99f; DebugNotesOverflow = false;
            for (int i = 0; i < n; i++)
            {
                float y = top + LineH * (i + 0.5f);
                Image dot = Img(panel, null, "Puce " + i); dot.color = UiKit.Red;
                Local(dot.rectTransform, -424, y, 10, 10);
                dot.rectTransform.localEulerAngles = new Vector3(0, 0, 45f);
                TextMeshProUGUI t = Txt(panel, ReleaseNotes.Lines[i], 22, UiKit.Ink, false, TextAlignmentOptions.MidlineLeft);
                t.textWrappingMode = TextWrappingModes.NoWrap;
                t.enableAutoSizing = true; t.fontSizeMin = 16; t.fontSizeMax = 22;
                Local(t.rectTransform, 12, y, 824, LineH - 4f);
                t.ForceMeshUpdate();
                DebugNotesLines++;
                DebugNotesMinSize = Mathf.Min(DebugNotesMinSize, t.fontSize);
                if (t.isTextOverflowing) DebugNotesOverflow = true;
            }
            Image ok = Img(panel, "bouton_jaune", "C'est lu");
            Local(ok.rectTransform, 0, 316, 300, 76);
            if (ok.sprite == null) { ok.color = UiKit.Ochre; UiKit.InkOutline(ok.gameObject, 4f); }
            TextMeshProUGUI ot = Txt(ok.rectTransform, "C'EST LU", 24, UiKit.Ink, true, TextAlignmentOptions.Center, 3);
            Stretch(ot.rectTransform);
            Clickable(ok, CloseNotes);
        }

        private void CloseNotes()
        {
            if (_current != Page.Notes) return;
            if (!TestLaunch()) ReleaseNotes.MarkSeen();   // un essai ne marque rien : le joueur doit encore les voir
            Sfx.Play("clic");
            Show(Page.Title);
        }
    }
}
