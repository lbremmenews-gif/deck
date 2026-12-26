using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Le bouton « Rejoindre le Discord » des menus : la plaque bleue de « Jouer à plusieurs », en petit, avec le symbole de Discord.
    /// Il est à l'accueil et sur la couverture du Livre (en bas à gauche, en face des notes de mise à jour), sur le message du vocal,
    /// à côté du rappel de « Jouer à plusieurs », et sous la feuille de la table, là où il manque des joueurs. Le lien : DiscordLink.cs.
    /// Images : Docs/maquette-vfx/discord.js, qui lit les mesures ci-dessous (…W et …H : la plaque ; …Pic : le milieu du symbole, depuis la gauche).
    /// </summary>
    public sealed partial class TitleMenu
    {
        private const float DcW = 400f, DcH = 62f, DcPic = 50f, DcBigW = 470f, DcBigH = 84f, DcBigPic = 64f, DcSmallW = 210f, DcSmallH = 54f, DcSmallPic = 42f;

        private enum DiscordPlate { Page, Sheet, Lobby }

        /// <summary>La plaque, son symbole et son mot ; reste à la poser, à la taille de sa plaque (Dc…).</summary>
        private RectTransform DiscordButton(Transform parent, DiscordPlate plate)
        {
            bool big = plate == DiscordPlate.Sheet, small = plate == DiscordPlate.Lobby;
            float w = big ? DcBigW : small ? DcSmallW : DcW, h = big ? DcBigH : small ? DcSmallH : DcH, pic = big ? DcBigPic : small ? DcSmallPic : DcPic;
            Image b = Img(parent, big ? "bouton_discord_grand" : small ? "bouton_discord_court" : "bouton_discord", "Bouton Discord");
            if (b.sprite == null) { b.color = UiKit.Blue; UiKit.InkOutline(b.gameObject, 4f); }

            // le symbole tel quel, en blanc : c'est la marque de Discord, elle ne se teinte pas et ne se déforme pas
            float logo = big ? 50f : small ? 32f : 40f;
            Image sign = Img(b.rectTransform, "discord_symbole", "Symbole de Discord");
            sign.preserveAspect = true;
            if (sign.sprite == null) sign.enabled = false;
            Local(sign.rectTransform, pic - w * 0.5f, -2f, logo, logo);

            float left = pic + logo * 0.5f + (big ? 14f : 10f), right = w - (small ? 18f : big ? 40f : 30f), size = big ? 24f : 20f;
            TextMeshProUGUI t = Txt(b.rectTransform, small ? "DISCORD" : "REJOINDRE LE DISCORD", size, UiKit.Cream, true, TextAlignmentOptions.Center, 1);
            Local(t.rectTransform, (left + right - w) * 0.5f, -3f, right - left, h - 18f);
            t.enableAutoSizing = true; t.fontSizeMin = 12f; t.fontSizeMax = size;

            Clickable(b, () => { Sfx.Play("clic"); DiscordLink.Open(t, small ? "OUVERT" : "REGARDE TON NAVIGATEUR"); });
            b.GetComponent<Button>().navigation = new Navigation { mode = Navigation.Mode.None }; // au retour dans le jeu, Entrée ne rouvre pas la page
            return b.rectTransform;
        }

        /// <summary>
        /// Essais : clique le bouton Discord de la page, et vrai s'il a tout fait. Rien ne s'ouvre pendant un essai (DiscordLink), la demande est comptée ;
        /// attendre une seconde entre deux appels, comme entre deux vrais clics.
        /// </summary>
        private bool DebugPressDiscord(string where)
        {
            Button b = null;
            foreach (Button x in _page.GetComponentsInChildren<Button>()) if (x.name == "Bouton Discord") b = x;
            if (b == null) { Debug.Log("[TITRE] bouton Discord, " + where + " : ABSENT (ÉCHEC)"); return false; }
            bool drawn = true;
            foreach (Image im in b.GetComponentsInChildren<Image>()) drawn &= im.sprite != null;
            TextMeshProUGUI t = b.GetComponentInChildren<TextMeshProUGUI>();
            string was = t.text;
            int asked = DiscordLink.Asked;
            b.onClick.Invoke();
            bool ok = drawn && DiscordLink.Asked == asked + 1 && t.text != was;
            Debug.Log("[TITRE] bouton Discord, " + where + " : « " + was + " » puis « " + t.text + " », dessiné " + drawn + ", demandes " + asked + " puis " + DiscordLink.Asked + (ok ? "" : " (ÉCHEC)"));
            return ok;
        }
    }
}
