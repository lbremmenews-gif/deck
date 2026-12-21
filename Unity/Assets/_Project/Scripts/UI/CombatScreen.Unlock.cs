using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// L'écran « Nouveau héros » (demande de Loïc du 9 décembre) : quand la fin de partie ouvre un héros que ce joueur n'avait pas
    /// encore (FlowView.over.unlock : le Poisson si les héros battent Melchisédech, le Chien si le possédé gagne avec Melchisédech),
    /// il passe entre le bandeau de fin et la feuille de fin : fond de nuit à rayons, la carte du héros à gauche, à droite
    /// « NOUVEAU HÉROS », son nom, deux phrases, « Jouable par toute la table dès la prochaine partie. », le bouton CONTINUER.
    /// Le héros est écrit dans le fichier du joueur (Profile) dès que la fin de partie arrive, que l'écran soit regardé ou non.
    /// Maquettes : /mnt/project-files/heros/ecran-deblocage-poisson.png et ecran-deblocage-chien.png.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private bool _unlockChecked, _unlockSung;
        private string _unlockShow = "";

        /// <summary>Pour le test : écrans « Nouveau héros » montrés, le dernier héros montré, l'écran est-il à l'écran.</summary>
        public int DebugUnlockScreens;
        public string DebugUnlockShown = "";
        public bool DebugUnlockOpen => _unlockShow.Length > 0;
        public void DebugCloseUnlock() { if (_unlockShow.Length > 0) { _unlockShow = ""; Redraw(); } }
        /// <summary>
        /// Pour le test, à l'écran de fin de partie seulement (après DebugSkipEndIntro) : montre l'écran « Nouveau héros » de ce héros
        /// (« poisson » ou « chien »), sans toucher au fichier du joueur. « unlock:continuer » le referme.
        /// </summary>
        public void DebugShowUnlock(string id) { _unlockChecked = true; _unlockSung = false; _unlockShow = id ?? ""; Redraw(); }

        /// <summary>Hors de l'écran de fin : on oublie (une nouvelle partie pourra ouvrir un autre héros).</summary>
        private void UnlockForget() { _unlockChecked = false; _unlockSung = false; _unlockShow = ""; _steamOverDone = false; }

        private bool _steamOverDone;

        /// <summary>Les succès Steam de cette fin de partie (SteamAchievements.GameOver), une fois par partie.</summary>
        private void SteamOverCheck(F.FlowView f)
        {
            if (_steamOverDone) return;
            _steamOverDone = true;
            try { SteamAchievements.GameOver(f, _seats != null && !_seats.LocalSeats); }
            catch (System.Exception e) { Debug.LogWarning("[SUCCÈS] " + e.Message); }
        }

        /// <summary>À l'arrivée de la fin de partie : le héros ouvert est écrit dans le fichier du joueur ; s'il est nouveau, son écran est à montrer.</summary>
        private void UnlockCheck(F.OverV o)
        {
            if (_unlockChecked) return;
            _unlockChecked = true;
            _unlockShow = o != null && !string.IsNullOrEmpty(o.unlock) && Profile.Add(o.unlock) ? o.unlock : "";
        }

        private static string UnlockStory(string id) => id == "poisson"
            ? "Les Restes ont fait tomber Melchisédech.\nDans les décombres du Paradis,\nun bocal est resté debout."
            : "Melchisédech a gagné. Le pain est servi.\nSous la table, quelqu'un attendait les restes.";

        private static string UnlockPitch(string id) => id == "poisson"
            ? "Il souffle des bulles qui éclatent au tour suivant,\nglisse entre les coups\net repêche ses meilleures cartes."
            : "Il mord l'ange que ses alliés attaquent,\ntraque une Proie\net encaisse les coups à la place des autres.";

        /// <summary>Dessine l'écran s'il y en a un à montrer. Vrai : il occupe l'écran (la feuille de fin attend CONTINUER).</summary>
        private bool DrawUnlock(F.OverV o)
        {
            if (_unlockShow.Length == 0) return false;
            string id = _unlockShow;
            DebugUnlockShown = id;
            if (!_unlockSung) { _unlockSung = true; DebugUnlockScreens++; Sfx.Play("butin"); } // une fois, même si l'écran est redessiné
            // la barre du haut et la colonne des héros passent devant « Hors combat » : on les cache, rien ne doit toucher la carte
            _banner.gameObject.SetActive(false);
            CloseShare();   // le billet d'une fiche montrée passe sur un calque au-dessus : il cacherait la carte du héros

            Image night = Img(_phase, null, "Nuit");
            night.color = UiKit.Hex(0x15131a);
            Place(night.rectTransform, 960, 540, 1920, 1080);
            night.raycastTarget = true; // rien ne se clique dessous

            // les rayons : douze bandes qui se croisent derrière la carte et tournent très lentement
            RectTransform rays = UiKit.Rect("Rayons", _phase);
            Place(rays, 640, 540, 10, 10);
            for (int i = 0; i < 12; i++)
            {
                Image band = Img(rays, null, "Rayon");
                band.color = UiKit.Hex(0x211f29);
                band.raycastTarget = false;
                Local(band.rectTransform, 0, 0, 3200, 86);
                band.rectTransform.localEulerAngles = new Vector3(0, 0, i * 15f);
            }
            float t0 = Now;
            _fezAnim.Add(now => { if (rays == null) return false; rays.localEulerAngles = new Vector3(0, 0, (now - t0) * 1.5f); return true; });

            // la carte du héros
            Texture2D tex = _art != null ? _art.HeroCard(id, out _) : null;
            RectTransform card = UiKit.Rect("Carte " + id, _phase);
            Place(card, 640, 540, 574, 896);
            var ri = card.gameObject.AddComponent<RawImage>();
            ri.texture = tex; ri.raycastTarget = false;
            if (tex == null) ri.color = UiKit.Cream;

            // la colonne de droite, centrée sur x 1330
            TextMeshProUGUI k = Txt(_phase, "NOUVEAU HÉROS", 44, UiKit.Ochre, true, TextAlignmentOptions.Center, 10);
            Place(k.rectTransform, 1330, 235, 800, 60);
            string name = o != null && o.unlock == id && !string.IsNullOrEmpty(o.unlockName) ? o.unlockName : HeroName(id);
            TextMeshProUGUI n = Txt(_phase, Caps(name), 110, UiKit.Cream, true, TextAlignmentOptions.Center, 6);
            n.enableAutoSizing = true; n.fontSizeMin = 60; n.fontSizeMax = 110;
            Place(n.rectTransform, 1340, 333, 740, 130); // de x 970 à 1710 : le nom ne passe plus sous la carte (bord droit à 927)
            Image line = Img(_phase, null, "Trait"); line.color = UiKit.Red; line.raycastTarget = false;
            Place(line.rectTransform, 1330, 413, 400, 6);
            // les deux phrases dans une seule boîte : l'histoire en gris, ce qu'il sait faire en crème ; elles ne peuvent pas se toucher
            TextMeshProUGUI body = Txt(_phase, "<color=#bdb39c>" + UnlockStory(id) + "</color>\n\n" + UnlockPitch(id), 30, UiKit.Cream, false, TextAlignmentOptions.Center);
            body.richText = true;
            body.textWrappingMode = TextWrappingModes.Normal;
            body.lineSpacing = 12f;
            body.enableAutoSizing = true; body.fontSizeMin = 20; body.fontSizeMax = 30;
            Place(body.rectTransform, 1330, 620, 780, 350);
            TextMeshProUGUI play = Txt(_phase, "Jouable par toute la table dès la prochaine partie.", 28, UiKit.Ochre, false, TextAlignmentOptions.Center);
            Place(play.rectTransform, 1330, 840, 800, 40);
            Button go = KitButton(_phase, "bouton_creme", "CONTINUER", 1330, 938, 300, 76, 30, UiKit.Ink, () => { _unlockShow = ""; Redraw(); });
            DebugTarget("unlock:continuer", go.targetGraphic);
            return true;
        }
    }
}
