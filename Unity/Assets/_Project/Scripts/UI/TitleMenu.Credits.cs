using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Les crédits (21 décembre, préparation de la sortie sur Steam : droits, licences et contenu fait avec l'IA).
    /// Une feuille comme les Réglages, ouverte par le bouton CRÉDITS des Réglages ; RETOUR ou Échap y ramènent.
    /// Les textes complets des licences partent avec le jeu : Melchisedec_Data/StreamingAssets/Licences (LICENCES-TIERCES.txt).
    /// À tenir à jour avec ce fichier-là si une police, un paquet ou une source change.
    /// </summary>
    public sealed partial class TitleMenu
    {
        /// <summary>Une ligne des crédits : le rôle (à gauche, en capitales) et qui l'a fait (à droite, une ou deux lignes).</summary>
        public static readonly string[,] CreditLines =
        {
            { "UN JEU DE", "Loïc Bremme" },
            { "CODE, DESSINS, TEXTES", "Loïc Bremme, avec Claude (Anthropic), assistant IA ; dessins et films tracés par programme" },
            { "MUSIQUE", "générée par IA : Eleven Music (ElevenLabs) via Higgsfield ; la Foire et les Backrooms calculées par programme" },
            { "BRUITAGES", "calculés par programme pour le jeu" },
            { "POLICES", "Grenze et Grenze Gotisch (The Grenze Project Authors), UnifrakturCook (j. 'mach' wust, Peter Wiegel) : SIL OFL 1.1" },
            { "", "DejaVu Serif (Bitstream Vera, DejaVu), Liberation Sans (OFL 1.1)" },
            { "MOTEUR", "Unity 6 : TextMesh Pro, Netcode for GameObjects, Unity Gaming Services (Relay, Lobby) ; Steamworks.NET (MIT), Steamworks SDK (Valve)" },
            { "ÉMOJIS", "EmojiOne (CC BY 4.0), exemples de TextMesh Pro" },
            { "MERCI", "aux bêta-testeurs, qui ont tout cassé avant vous" },
        };

        public const string CreditsLicenceHint = "Licences complètes : dossier Licences, à côté du jeu (StreamingAssets).";

        /// <summary>Pour le test : la page des crédits est à l'écran.</summary>
        public bool DebugCreditsShown => _current == Page.Credits;

        private void DrawCredits()
        {
            RectTransform panel = Sheet("Crédits", "feuille_avis", 960f, 540f, 900f, 700f);
            TextMeshProUGUI title = Txt(panel, "CRÉDITS", 36, UiKit.Ink, true, TextAlignmentOptions.Center, 5);
            Local(title.rectTransform, 0, -286, 600, 50);
            Image rule = Img(panel, "notes_filet", "Filet");
            if (rule.sprite != null) Local(rule.rectTransform, 0, -240, 760, 14); else { rule.color = UiKit.Ink; Local(rule.rectTransform, 0, -240, 760, 3); }

            // neuf lignes de 50 px entre le filet (y −240) et RETOUR (y 290) : de −196 à 204, la ligne des licences à 245
            float y = -196f;
            for (int i = 0; i < CreditLines.GetLength(0); i++, y += 50f)
            {
                string role = CreditLines[i, 0], who = CreditLines[i, 1];
                if (role.Length > 0)
                {
                    TextMeshProUGUI l = Txt(panel, role, 15, UiKit.Ink, true, TextAlignmentOptions.TopLeft, 2);
                    Local(l.rectTransform, -265, y, 230, 46);
                }
                TextMeshProUGUI w = Txt(panel, who, 16, UiKit.Ink, false, TextAlignmentOptions.TopLeft);
                w.textWrappingMode = TextWrappingModes.Normal;
                w.enableAutoSizing = true; w.fontSizeMin = 12f; w.fontSizeMax = 16f;
                Local(w.rectTransform, 125, y, 530, 46);
            }
            TextMeshProUGUI hint = Txt(panel, CreditsLicenceHint, 14, UiKit.Muted, false, TextAlignmentOptions.Center);
            hint.fontStyle = FontStyles.Italic;
            Local(hint.rectTransform, 0, 245, 760, 22);

            Image ret = Img(panel, "bouton_creme", "Retour");
            Local(ret.rectTransform, 0, 290, 280, 66);
            TextMeshProUGUI rt = Txt(ret.transform, "RETOUR", 22, UiKit.Ink, true, TextAlignmentOptions.Center, 3); Stretch(rt.rectTransform); rt.margin = new Vector4(10, 0, 16, 10);
            Clickable(ret, Back);
        }
    }
}
