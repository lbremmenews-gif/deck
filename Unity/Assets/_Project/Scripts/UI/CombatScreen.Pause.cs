using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Le menu de pause, Échap (24 décembre, polissage : « surtout les menus »). Avant : une pile de boutons crème de même poids sur un carton
    /// crème. Maintenant : le carton « Ne pas déranger » a une tête bleue, il pend à un clou, REPRENDRE se voit d'abord (la plaque de l'accueil,
    /// avec ma carte), et le reste tient sur les petites fiches illustrées de l'accueil, deux par ligne. Seul, on peut enfin revenir à l'accueil
    /// sans fermer le jeu : la partie est sauvée au passage. En ligne : le code de la table sur son billet, et les sièges à confier au robot.
    /// Maquette et images : Docs/maquette-vfx/pause.js.
    /// </summary>
    public sealed partial class CombatScreen
    {
        // hauteurs depuis le haut du carton ; trois cartons : seul (MpShort), en ligne (MpMid), chez l'hôte (MpH)
        private const float MpW = 760f, MpH = 960f, MpMid = 850f, MpShort = 760f, MpNail = 26f, MpHole = 112f, MpHead = 292f;
        private const float MpTitle = 186f, MpTitleFont = 58f, MpSub = 240f;
        private const float MpPlateW = 620f, MpPlateH = 92f, MpPlateY = 372f, MpCard = 70f;
        private const float MpFicheW = 300f, MpFicheH = 64f, MpDx = 160f, MpRowY = 474f, MpRow = 78f;
        private const float MpNoteY = 698f, MpCodeY = 734f, MpHostY = 810f;

        /// <summary>Retour à l'accueil depuis une partie seul : la partie est sauvée, puis l'accueil se recharge (LocalGameController).</summary>
        public event Action HomeRequested;

        /// <summary>Vrai si la partie en cours se sauvegarde toute seule : le menu de pause le dit.</summary>
        public Func<bool> SavesItself;

        /// <summary>Tests : le milieu de la fiche COLLECTION à l'écran.</summary>
        public Vector2 DebugMenuCollection { get; private set; }

        private float _mpTop;

        private void ShowMenuPopup()
        {
            Sfx.Play("onglet");
            PopupVeil();
            bool local = _seats.LocalSeats, robots = local && DebugBar;
            string code = local ? "" : _seats.TableCode ?? "";
            int hosts = local ? 0 : Mathf.Min(_seats.HostNames.Count, 3);
            int size = hosts > 0 ? 2 : code.Length > 0 || robots ? 1 : 0;
            float h = size == 2 ? MpH : size == 1 ? MpMid : MpShort;
            _mpTop = -h * 0.5f;

            Image paper = Img(_popup, "pause_carton_" + size, "Menu de pause");
            RectTransform panel = paper.rectTransform;
            Place(panel, 960f, 540f, MpW, h);
            paper.raycastTarget = true; // un clic à côté d'un bouton ne referme pas
            if (paper.sprite == null) paper.color = UiKit.Cream;
            // le carton tourne autour de son clou : le point d'attache y monte, sans que le carton bouge
            float pv = 1f - MpNail / h;
            panel.pivot = new Vector2(0.5f, pv);
            panel.anchoredPosition += new Vector2(0f, (pv - 0.5f) * h);
            ToyZoneIn(panel, "carton", 100f, 90f, "cadre", 0.5f, _mpTop + (MpNail + MpHole) * 0.5f);
            ToyAnim(panel, null, "carton", ToyMove.Swing, 0.1f, 0.45f, true);

            Color head = paper.sprite != null ? UiKit.Cream : UiKit.Ink;
            TextMeshProUGUI title = Txt(panel, "Ne pas déranger", MpTitleFont, head, true);
            Local(title.rectTransform, 0f, _mpTop + MpTitle, MpW - 100f, 76f);
            Gothic(title, "Ne pas déranger");
            title.enableAutoSizing = true; title.fontSizeMin = 30f; title.fontSizeMax = MpTitleFont;
            TextMeshProUGUI sub = Txt(panel, "le monde attend dehors", 22f, head, false);
            sub.fontStyle = FontStyles.Italic;
            Local(sub.rectTransform, 0f, _mpTop + MpSub, MpW - 120f, 34f);

            PausePlate(panel);

            PauseFiche(panel, 0, "RÈGLES", "pause_regles", () => { ClosePopup(); OpenCollection(0); }); // « Comment jouer » de la Collection
            PauseFiche(panel, 1, "COLLECTION", "accueil_collection", () => { ClosePopup(); OpenCollection(1); });
            DebugMenuCollection = new Vector2(960f + MpDx, 540f + _mpTop + MpRowY);
            PauseFiche(panel, 2, "RÉGLAGES", "accueil_reglages", () => { SettingsDesk.Page = 0; ShowSettingsPopup(); });
            if (local)
            {
                Action again = () => { ClosePopup(); NewGameRequested?.Invoke(); };
                ConfirmTwice(PauseFiche(panel, 3, "NOUVELLE PARTIE", "pause_nouvelle", again), "SÛR ? CLIQUE ENCORE", again); // la partie en cours serait perdue
                PauseFiche(panel, 4, "ACCUEIL", "pause_accueil", () => { ClosePopup(); HomeRequested?.Invoke(); });
            }
            else if (_seats.Leave != null)
            {
                Action go = _seats.Leave;
                Action leave = () => { ClosePopup(); go(); };
                ConfirmTwice(PauseFiche(panel, 3, "QUITTER LA PARTIE", "pause_sortie", leave), "SÛR ? CLIQUE ENCORE", leave);
            }
            if (!local) PauseDiscord(panel);
            ConfirmTwice(PauseFiche(panel, 5, "QUITTER LE JEU", "accueil_quitter", () => Application.Quit()), "SÛR ? CLIQUE ENCORE", () => Application.Quit());

            if (local && SavesItself != null && SavesItself())
            {
                TextMeshProUGUI kept = Txt(panel, "Ta partie est gardée : tu la reprendras à l'accueil.", 20f, UiKit.Ink, false);
                kept.fontStyle = FontStyles.Italic;
                Local(kept.rectTransform, 0f, _mpTop + MpNoteY, MpPlateW, 32f);
                PauseFit(kept, 13f, 20f);
            }
            if (robots)
            {
                Button b = KitButton(panel, "bouton_creme", _seats.BotsOn ? "ROBOTS : OUI" : "ROBOTS : NON", 0, 0, 300, 58, 17, UiKit.Ink, () => { ClosePopup(); BotsToggled?.Invoke(); });
                Center(b, 0f, _mpTop + MpNoteY + 64f);
            }
            if (code.Length > 0) PauseCode(panel, code);
            if (hosts > 0) PauseHosts(panel, hosts);
        }

        /// <summary>REPRENDRE : la plaque rouge de l'accueil, avec la carte de mon héros.</summary>
        private void PausePlate(RectTransform panel)
        {
            Image plate = Img(panel, "accueil_seul", "Bouton REPRENDRE");
            Local(plate.rectTransform, 0f, _mpTop + MpPlateY, MpPlateW, MpPlateH);
            if (plate.sprite == null) plate.color = UiKit.Red;
            Button b = MakeButton(plate, "REPRENDRE", 32f, UiKit.Cream, ClosePopup);
            PauseLabel(b, 180f, 40f, 32f, 3f);
            HoverLift.Add(plate, plate.rectTransform, new Vector2(0f, -4f));

            Texture2D tex = _art != null && _v != null ? _art.HeroCard(_v.className, out _) : null;
            if (tex == null) return;
            const float x = 92f - MpPlateW * 0.5f, ch = MpCard * 1.5625f;
            Image shade = Img(plate.transform, null, "Ombre de carte");
            shade.color = new Color(0.03f, 0.02f, 0.01f, 0.3f); shade.raycastTarget = false;
            Local(shade.rectTransform, x + 4f, 3f, MpCard, ch);
            RectTransform card = UiKit.Rect("Ma carte", plate.transform);
            Local(card, x, -2f, MpCard, ch);
            var ri = card.gameObject.AddComponent<RawImage>();
            ri.texture = tex; ri.raycastTarget = false;
            shade.rectTransform.localEulerAngles = card.localEulerAngles = new Vector3(0f, 0f, 7f);
        }

        /// <summary>En ligne, le Discord du jeu (Loïc, 25 décembre) : on retrouve le vocal sans quitter la partie.</summary>
        private void PauseDiscord(RectTransform panel)
        {
            TextMeshProUGUI word = null;
            Button b = PauseFiche(panel, 4, "DISCORD", "discord_symbole", () => DiscordLink.Open(word, "OUVERT"));
            word = b.GetComponentInChildren<TextMeshProUGUI>();
            b.navigation = new Navigation { mode = Navigation.Mode.None }; // au retour dans le jeu, Entrée ne rouvre pas la page
            var sign = b.transform.Find("Dessin").GetComponent<Image>();
            sign.preserveAspect = true;
            sign.color = Color.black; // la marque de Discord se pose en blanc, en noir ou dans son bleu, rien d'autre
        }

        /// <summary>Une fiche de l'accueil, son dessin et son mot : ocre et levée sous la souris. Le rang i va de gauche à droite, deux par ligne.</summary>
        private Button PauseFiche(RectTransform panel, int i, string word, string icon, Action go)
        {
            Image back = Img(panel, "accueil_fiche", "Bouton " + word);
            Local(back.rectTransform, i % 2 == 0 ? -MpDx : MpDx, _mpTop + MpRowY + i / 2 * MpRow, MpFicheW, MpFicheH);
            if (back.sprite == null) back.color = UiKit.Ochre;
            Button b = MakeButton(back, word, 20f, UiKit.Ink, go);
            PauseLabel(b, 74f, 18f, 20f, 1f);
            Image pic = Img(back.transform, icon, "Dessin");
            Local(pic.rectTransform, 38f - MpFicheW * 0.5f, -3f, 44f, 44f);
            pic.raycastTarget = false;
            if (pic.sprite == null) pic.enabled = false;
            HoverLift.Add(back, back.rectTransform, new Vector2(0f, -4f), _art != null ? _art.Ui("accueil_fiche_on") : null);
            return b;
        }

        /// <summary>Le mot d'un bouton, calé à gauche après le dessin ; il rapetisse plutôt que de toucher le bord (allemand, russe).</summary>
        private static void PauseLabel(Button b, float left, float right, float size, float spacing)
        {
            TextMeshProUGUI t = b.GetComponentInChildren<TextMeshProUGUI>();
            t.alignment = TextAlignmentOptions.MidlineLeft;
            t.margin = new Vector4(left, 0f, right, 8f);
            t.characterSpacing = spacing;
            PauseFit(t, 12f, size);
        }

        private static void PauseFit(TextMeshProUGUI t, float min, float max)
        {
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.enableAutoSizing = true; t.fontSizeMin = min; t.fontSizeMax = max;
        }

        /// <summary>Le code reste à portée de main : un ami coupé le retape, et une partie reprise en a un nouveau.</summary>
        private void PauseCode(RectTransform panel, string code)
        {
            Image slip = Img(panel, "pause_billet", "Billet du code");
            Local(slip.rectTransform, 0f, _mpTop + MpCodeY, MpPlateW, 88f);
            if (slip.sprite == null) slip.color = UiKit.Ochre;
            const float left = -MpPlateW * 0.5f;
            TextMeshProUGUI k = Txt(slip.transform, "CODE DE LA TABLE", 18f, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft, 2f);
            Local(k.rectTransform, left + 30f + 110f, -2f, 220f, 40f);
            PauseFit(k, 11f, 18f);
            TextMeshProUGUI c = Txt(slip.transform, code, 44f, UiKit.Ink, true, TextAlignmentOptions.Center, 4f);
            Local(c.rectTransform, left + 360f, -2f, 200f, 64f);
            PauseFit(c, 20f, 44f);
            Button cp = null;
            cp = KitButton(slip.transform, "onglet_creme", "COPIER", 0, 0, 126, 52, 16, UiKit.Ink, () =>
            {
                GUIUtility.systemCopyBuffer = code;
                TextMeshProUGUI ct = cp != null ? cp.GetComponentInChildren<TextMeshProUGUI>() : null;
                if (ct != null) ct.text = "COPIÉ";
            });
            Center(cp, -left - 92f, 0f);
        }

        /// <summary>Chez l'hôte : un ami ne répond plus ? Le robot joue pour lui, et il reprend la main dès qu'il rejoue.</summary>
        private void PauseHosts(RectTransform panel, int n)
        {
            TextMeshProUGUI lost = Txt(panel, "Un joueur ne répond plus ? Confie son siège au robot :", 20f, UiKit.Ink, false);
            lost.fontStyle = FontStyles.Italic;
            Local(lost.rectTransform, 0f, _mpTop + MpHostY, MpPlateW, 32f);
            PauseFit(lost, 13f, 20f);
            for (int k = 0; k < n; k++)
            {
                int kk = k;
                bool on = k < _seats.HostAuto.Count && _seats.HostAuto[k];
                string who = _seats.HostNames[k].ToUpperInvariant();
                Button hb = KitButton(panel, on ? "onglet_jaune" : "onglet_creme", on ? who + " (ROBOT)" : who, 0, 0, 196, 58, 16, UiKit.Ink, () => { ClosePopup(); _seats.HostAutoToggled?.Invoke(kk); });
                PauseFit(hb.GetComponentInChildren<TextMeshProUGUI>(), 10f, 16f);
                Center(hb, (k - (n - 1) * 0.5f) * 208f, _mpTop + MpHostY + 56f);
            }
        }
    }
}
