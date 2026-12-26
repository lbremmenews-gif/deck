using System.Collections;
using System.IO;
using Deck.Rules.Arcana;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Les codes de triche de la bêta (Loïc, 21 décembre : « un cheat code menu une fois qu'on a ouvert le livre et qu'on est dans le menu
    /// du jeu, où on peut cliquer pour débloquer automatiquement le chien, le poisson, tout ce qui est débloquable »). Une feuille comme
    /// les Réglages : TOUT DÉBLOQUER, puis une ligne par déblocage. La triche se range à part de ce qui est gagné (Profile, triches.txt) :
    /// TOUT REMETTRE rend la progression d'avant.
    /// POUR LA SORTIE : passer CheatMenu à faux ; le mot quitte le menu et triches.txt n'est plus lu.
    /// </summary>
    public sealed partial class TitleMenu
    {
        public static bool CheatMenu => true;

        /// <summary>Pour le test : la feuille des codes de triche est à l'écran.</summary>
        public bool DebugCheatsShown => _current == Page.Cheats;

        private void DrawCheats()
        {
            RectTransform panel = Sheet("Codes de triche", "feuille_reglages", 960f, 540f, SettingsDesk.SdW, SettingsDesk.SdH);
            SettingsDesk.Band(panel, _art, CheatWord, UiKit.Blue);
            bool all = true;
            foreach (string key in Cheats.Keys) all &= Profile.Earned(key) || Profile.Cheated(key);
            Image big = Img(panel, all ? "bouton_creme" : "bouton_jaune", "Tout débloquer");
            Local(big.rectTransform, 0, -228, 480, 80);
            TextMeshProUGUI bt = Txt(big.transform, all ? "TOUT EST DÉBLOQUÉ" : "TOUT DÉBLOQUER", 26, all ? UiKit.Muted : UiKit.Ink, true, TextAlignmentOptions.Center, 3);
            Stretch(bt.rectTransform); bt.margin = new Vector4(10, 0, 16, 10);
            if (!all) Clickable(big, () => { Sfx.Play("butin"); Profile.CheatAll(); CheatsChanged(); });

            CheatRow(panel, 0, ArcanaContent.Poisson, "LE POISSON", "se gagne en " + Unlocks.Pieces + " victoires contre Melchisedec");
            CheatRow(panel, 1, ArcanaContent.Chien, "LE CHIEN", "se gagne en " + Unlocks.Pieces + " victoires du côté de Melchisedec");
            CheatRow(panel, 2, Cheats.PagesKey, "LES PAGES DU LIVRE", Profile.Pages + " sur " + ArcanaPages.Count + " : cartes, reliques, événements");

            TextMeshProUGUI hint = Txt(panel, "En ligne, les Pages s'ouvrent pour toute la table.", 19, UiKit.Hex(0x4f463b), false, TextAlignmentOptions.Center);
            hint.fontStyle = FontStyles.Italic;
            Local(hint.rectTransform, 0, 238, 900, 30);

            bool undo = Profile.AnyCheat;
            Image ret = Img(panel, "bouton_creme", "Retour");
            Local(ret.rectTransform, undo ? -160 : 0, 316, 290, 76);
            TextMeshProUGUI rt = Txt(ret.transform, "RETOUR", 22, UiKit.Ink, true, TextAlignmentOptions.Center, 3); Stretch(rt.rectTransform); rt.margin = new Vector4(10, 0, 16, 10);
            Clickable(ret, Back);
            if (!undo) return;
            Image off = Img(panel, "bouton_creme", "Tout remettre");
            Local(off.rectTransform, 160, 316, 290, 76);
            TextMeshProUGUI ot = Txt(off.transform, "TOUT REMETTRE", 20, UiKit.Ink, true, TextAlignmentOptions.Center, 1); Stretch(ot.rectTransform); ot.margin = new Vector4(10, 0, 16, 10);
            Clickable(off, () => { Sfx.Play("clic"); Profile.ClearCheats(); CheatsChanged(); });
        }

        /// <summary>Une ligne : la vignette (le verrou tant que c'est fermé), le nom, comment ça se gagne, et son bouton.</summary>
        private void CheatRow(RectTransform panel, int row, string key, string name, string how)
        {
            float y = -120f + row * 122f;
            bool earned = Profile.Earned(key), cheated = Profile.Cheated(key), open = earned || cheated;
            if (row > 0)
            {
                Image sep = Img(panel, "notes_trait", "Trait");
                if (sep.sprite == null) sep.color = UiKit.Ink;
                sep.color = new Color(sep.color.r, sep.color.g, sep.color.b, 0.35f);
                Local(sep.rectTransform, 0, y - 61f, SettingsDesk.SdW - 130f, sep.sprite != null ? 6 : 1);
            }
            bool pages = key == Cheats.PagesKey;
            Image pic = Img(panel, pages ? "picto_oeil" : open ? "vignette_" + key : "vignette_verrou", "Image " + key);
            if (pages) Local(pic.rectTransform, -494, y, 84, 55); else { Local(pic.rectTransform, -494, y, 84, 102); PieceTag(pic.transform, key, 40, 0.86f); }
            TextMeshProUGUI n = Txt(panel, name, 28, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft, 2);
            Local(n.rectTransform, -92, y - 17, 660, 40);
            TextMeshProUGUI h = Txt(panel, how, 20, UiKit.Hex(0x4f463b), false, TextAlignmentOptions.MidlineLeft);
            h.fontStyle = FontStyles.Italic;
            h.enableAutoSizing = true; h.fontSizeMin = 15; h.fontSizeMax = 20;
            Local(h.rectTransform, -92, y + 21, 660, 30);

            if (earned)
            {
                TextMeshProUGUI won = Txt(panel, "DÉJÀ GAGNÉ", 19, UiKit.Muted, true, TextAlignmentOptions.Center, 1);
                Local(won.rectTransform, 424, y, 250, 50);
                return;
            }
            // un clic ouvre, un deuxième referme
            Image b = Img(panel, cheated ? "onglet_jaune" : "onglet_creme", "Triche " + key);
            Local(b.rectTransform, 424, y, 250, 64);
            TextMeshProUGUI t = Txt(b.transform, cheated ? "DÉBLOQUÉ" : "DÉBLOQUER", 19, UiKit.Ink, true, TextAlignmentOptions.Center, 1);
            Stretch(t.rectTransform); t.margin = Vector4.zero;
            Clickable(b, () => { Sfx.Play(cheated ? "clic" : "butin"); Profile.SetCheat(key, !cheated); CheatsChanged(); });
        }

        /// <summary>Redessine la feuille ; si le héros choisi vient d'être refermé, on revient au Rat.</summary>
        private void CheatsChanged()
        {
            if (!Profile.Open(_cls)) { _cls = "rat"; _picked = false; }
            _shownCls = _cls; _peek = null;
            Show(Page.Cheats);
        }

        // ------------------------------------------------------------------ essai (« -deck-title-shots »), sans toucher aux fichiers du joueur

        private bool PressCheat(string button)
        {
            Transform sheet = _page.Find("Codes de triche"), t = sheet != null ? sheet.Find(button) : null;
            Button b = t != null ? t.GetComponent<Button>() : null;
            if (b == null) return false;
            b.onClick.Invoke();
            return true;
        }

        private static string FileState(string path) => File.Exists(path) ? File.ReadAllText(path) : "(absent)";

        private IEnumerator CheatShots(string dir)
        {
            if (!CheatMenu) yield break;
            string before = FileState(Profile.FilePath) + "|" + FileState(Profile.PagesPath) + "|" + FileState(Profile.CheatsPath);
            Profile.DebugSet("poisson:2"); Profile.DebugSetPages(3); // rien de débloqué, deux morceaux du Poisson, trois pages gagnées
            Show(Page.Title);
            int word = System.Array.IndexOf(TitleWords, CheatWord);
            _simPointer = WordAt(word);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Shot(Path.Combine(dir, "unity_accueil_triche.png"));
            _simClick = true;
            yield return null; yield return null;
            _simPointer = new Vector2(-999, -999);
            yield return new WaitForSecondsRealtime(0.6f);
            bool shown = DebugCheatsShown;
            yield return Shot(Path.Combine(dir, "unity_triche.png"));
            Debug.Log("[TITRE] codes de triche : la feuille s'ouvre du menu " + shown + (shown ? "" : " (ÉCHEC)"));

            bool one = PressCheat("Triche chien") && Profile.Open("chien") && !Profile.Open("poisson") && Profile.Pages == 3;
            yield return null;
            one &= PressCheat("Triche chien") && !Profile.Open("chien");
            yield return null;
            Debug.Log("[TITRE] codes de triche : le Chien seul s'ouvre, puis se referme " + one + (one ? "" : " (ÉCHEC)"));

            bool all = PressCheat("Tout débloquer") && Profile.Open("poisson") && Profile.Open("chien") && Profile.Pages == ArcanaPages.Count && Profile.EarnedPages == 3;
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Shot(Path.Combine(dir, "unity_triche_tout.png"));
            Show(Page.Hero);
            yield return new WaitForSecondsRealtime(0.3f);
            all &= DebugLockedThumbs == 0;
            Debug.Log("[TITRE] codes de triche : TOUT DÉBLOQUER ouvre " + Profile.Pages + " pages, " + DebugLockedThumbs + " héros encore cachés" + (all ? "" : " (ÉCHEC)"));
            bool piece = Profile.AddPiece("poisson") == 3 && Profile.PiecesOf("poisson") == 3;
            Debug.Log("[TITRE] codes de triche : une victoire rend quand même son morceau de carte " + piece + (piece ? "" : " (ÉCHEC)"));

            Pick("chien");
            Show(Page.Cheats);
            yield return null;
            bool back = PressCheat("Tout remettre") && !Profile.Open("poisson") && !Profile.Open("chien") && Profile.Pages == 3 && _cls == "rat" && !Profile.AnyCheat;
            Debug.Log("[TITRE] codes de triche : TOUT REMETTRE rend " + Profile.Pages + " pages, héros choisi " + _cls + (back ? "" : " (ÉCHEC)"));
            string after = FileState(Profile.FilePath) + "|" + FileState(Profile.PagesPath) + "|" + FileState(Profile.CheatsPath);
            Debug.Log("[TITRE] codes de triche : fichiers du joueur intacts " + (before == after) + (before == after ? "" : " (ÉCHEC)"));
        }
    }
}
