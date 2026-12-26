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
            { "", "DejaVu Serif (Bitstream Vera, DejaVu), Liberation Sans, Alegreya, Ruslan Display et LXGW WenKai (OFL 1.1)" },
            { "MOTEUR", "Unity 6 : TextMesh Pro, Netcode for GameObjects, Unity Gaming Services (Relay, Lobby)" },
            { "ÉMOJIS", "EmojiOne (CC BY 4.0), exemples de TextMesh Pro" },
            { "MERCI", "aux bêta-testeurs, qui ont tout cassé avant vous" },
        };

        public const string CreditsLicenceHint = "Licences complètes : dossier Licences, à côté du jeu (StreamingAssets).";

        /// <summary>Pour le test : la page des crédits est à l'écran.</summary>
        public bool DebugCreditsShown => _current == Page.Credits;

        // 24 décembre : une grande feuille à bandeau bleu ; les lignes étaient serrées, écrites en 16 (12 pour les plus longues)
        private const float CrW = 1360f, CrH = 900f, CrBand = 120f, CrTop = 156f, CrStep = 64f, CrRoleX = 70f, CrRoleW = 350f, CrWhoX = 450f, CrWho = 21f, CrHintY = 752f, CrBackY = 822f;

        private void DrawCredits()
        {
            RectTransform panel = Sheet("Crédits", null, 960f, 540f, CrW, CrH);
            float left = -CrW * 0.5f, top = -CrH * 0.5f;
            Image shade = Img(panel, null, "Ombre"); shade.color = new Color(0.05f, 0.04f, 0.06f, 0.45f); Local(shade.rectTransform, 12f, 14f, CrW, CrH);
            Image sheet = Img(panel, "paquet_feuille", "Fond"); Stretch(sheet.rectTransform);
            if (sheet.sprite == null) sheet.color = UiKit.Cream;
            Image band = Img(panel, "bandeau_reglages", "Bandeau"); band.color = UiKit.Hex(0x2b4f8f); // le même bandeau que les réglages
            Local(band.rectTransform, 0f, top + CrBand * 0.5f, CrW, CrBand);
            TextMeshProUGUI title = Txt(panel, "CRÉDITS", 46, UiKit.Cream, true, TextAlignmentOptions.Center, 8);
            Local(title.rectTransform, 0f, top + CrBand * 0.5f + 2f, 900f, 70f);
            InkHalo.Add(title, 4f, UiKit.Ink);

            for (int i = 0; i < CreditLines.GetLength(0); i++)
            {
                string role = CreditLines[i, 0], who = CreditLines[i, 1];
                float y = top + CrTop + (i + 0.5f) * CrStep, whoW = CrW - CrWhoX - CrRoleX;
                if (role.Length > 0)
                {
                    TextMeshProUGUI l = Txt(panel, role, 19, UiKit.Hex(0xa8321f), true, TextAlignmentOptions.MidlineRight, 2);
                    Local(l.rectTransform, left + CrRoleX + CrRoleW * 0.5f, y, CrRoleW, CrStep - 4f);
                    l.enableAutoSizing = true; l.fontSizeMin = 13f; l.fontSizeMax = 19f;
                }
                TextMeshProUGUI w = Txt(panel, who, CrWho, UiKit.Ink, false, TextAlignmentOptions.MidlineLeft);
                w.textWrappingMode = TextWrappingModes.Normal;
                w.enableAutoSizing = true; w.fontSizeMin = 14f; w.fontSizeMax = CrWho;
                Local(w.rectTransform, left + CrWhoX + whoW * 0.5f, y, whoW, CrStep - 6f);
            }
            TextMeshProUGUI hint = Txt(panel, CreditsLicenceHint, 17, UiKit.Hex(0x5c5347), false, TextAlignmentOptions.Center);
            hint.fontStyle = FontStyles.Italic;
            Local(hint.rectTransform, 0f, top + CrHintY, CrW - 160f, 26f);

            Image ret = Img(panel, "bouton_creme", "Retour");
            Local(ret.rectTransform, 0f, top + CrBackY, 300f, 74f);
            TextMeshProUGUI rt = Txt(ret.transform, "RETOUR", 24, UiKit.Ink, true, TextAlignmentOptions.Center, 3); Stretch(rt.rectTransform); rt.margin = new Vector4(10, 0, 16, 10);
            Clickable(ret, Back);
        }
    }
}
