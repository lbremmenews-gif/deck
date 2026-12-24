using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Les réglages, refaits le 24 décembre : neuf lignes tassées sur une feuille sont devenues trois pages de trois réglages (Son, Jeu, Image),
    /// chacun avec sa vignette, son nom et ses choix en grand. La même feuille s'ouvre à l'accueil (TitleMenu) et pendant la partie (menu Échap,
    /// CombatScreen), qui n'avait jusqu'ici ni l'affichage, ni la vitesse, ni les secousses, ni les effets.
    /// Quatrième page, LANGUE : les sept langues du jeu, chacune écrite dans sa langue (Loc.Codes, Loc.Names).
    /// Images : Resources/Ui/feuille_reglages, bandeau_reglages et reglage_*. Maquette, mêmes mesures et mêmes textes (lus ici) : node Docs/maquette-vfx/reglages.js.
    /// </summary>
    public static class SettingsDesk
    {
        public const float SdW = 1240f, SdH = 800f;
        // depuis le milieu de la feuille, y vers le bas
        private const float SdBandH = 116f, SdTabY = -236f, SdTabW = 226f, SdTabH = 62f, SdLineY = -206f;
        private const float SdRowY = -112f, SdRowStep = 136f, SdIconX = -498f, SdIcon = 100f, SdNameX = -422f, SdNameW = 440f;
        private const float SdChoiceX = 46f, SdChoiceW = 514f, SdChoiceH = 60f, SdGap = 14f, SdFootY = 316f;

        private static readonly string[] Pages = { "SON", "JEU", "IMAGE", "LANGUE" };
        private const int LanguagePage = 3;
        // identifiant | nom | une ligne d'explication | choix (rien : un volume)
        private static readonly string[] Rows =
        {
            "musique|MUSIQUE|celle des lieux et des combats|",
            "bruitages|BRUITAGES|les coups, les cartes, l'ambiance|",
            "lecteur|LE LECTEUR|le narrateur, écrit en haut de l'écran|JAMAIS,PARFOIS,SOUVENT",
            "salem|CONSEILS DE SALEM|les bulles du chat|OUI,NON,TOUT REDIRE",
            "clavier|CLAVIER EN COMBAT|1 à 0 : une carte  ·  E : fin du tour|OUI,NON",
            "vitesse|ANIMATIONS|la vitesse des gestes en combat|NORMALE,RAPIDE,TRÈS RAPIDE",
            "affichage|AFFICHAGE|aussi Alt + Entrée|PLEIN ÉCRAN,FENÊTRE",
            "secousses|SECOUSSES|l'écran tremble aux gros coups|OUI,NON",
            "effets|EFFETS D'IMAGE|lueurs, couleurs, grain du papier|PLEINS,LÉGERS,SANS",
        };

        // le bandeau du titre prend la couleur de la page ; l'ocre est foncé pour que la crème s'y lise
        private static readonly Color[] PageHue = { UiKit.Red, UiKit.Green, UiKit.Blue, UiKit.Hex(0xb87a1e) };
        private static int _page;
        private static readonly float[] _before = { SoundSettings.MusicDefault, 0.5f, SoundSettings.SfxDefault }; // le volume d'avant le haut-parleur coupé
        public static int PageCount => Pages.Length;
        public static int Page { get => _page; set => _page = (value % Pages.Length + Pages.Length) % Pages.Length; }
        /// <summary>Pour l'essai : les images qui manquent, et si un texte dépasse sa place.</summary>
        public static string DebugMissing = "";
        public static bool DebugOverflow;

        /// <summary>Le bandeau du haut et son titre en crème (réglages, codes de triche).</summary>
        public static void Band(RectTransform panel, GreyboxArt art, string title, Color hue)
        {
            float y = -SdH * 0.5f + SdBandH * 0.5f;
            Image band = Img(panel, art, "bandeau_reglages"); band.color = hue;
            Local(band.rectTransform, 0f, y, SdW + 8f, SdBandH + 8f);
            TextMeshProUGUI t = UiKit.Text(panel, title, 46f, UiKit.Cream);
            if (art != null && art.fontBold != null) t.font = art.fontBold;
            t.alignment = TextAlignmentOptions.Center; t.characterSpacing = 8f; t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.NoWrap;
            Local(t.rectTransform, 0f, y + 2f, SdW - 160f, 70f);
            InkHalo.Add(t, 4f, UiKit.Ink);
        }

        /// <summary>Dessine la feuille sur un panneau de SdW sur SdH. redraw : redessiner après un choix ; credits : null pendant la partie.</summary>
        public static void Draw(RectTransform panel, GreyboxArt art, Action redraw, Action back, Action credits, Action<int> readerChanged = null, Action salemOff = null)
        {
            DebugMissing = ""; DebugOverflow = false;
            Image Pic(Transform parent, string sprite, float x, float y, float w, float h)
            {
                Image im = Img(parent, art, sprite); Local(im.rectTransform, x, y, w, h);
                return im;
            }
            TextMeshProUGUI Word(Transform parent, string s, float size, Color c, bool bold, TextAlignmentOptions align, float x, float y, float w, float h, float spacing = 0f)
            {
                TextMeshProUGUI t = UiKit.Text(parent, s, size, c);
                TMP_FontAsset f = art == null ? null : bold && art.fontBold != null ? art.fontBold : art.font;
                if (f != null) t.font = f;
                t.alignment = align; t.characterSpacing = spacing; t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.NoWrap;
                Local(t.rectTransform, x, y, w, h);
                if (t.Measure(s).x > w + 1f)
                {
                    if (Deck.Rules.Loc.IsFrench) DebugOverflow = true;
                    else { t.enableAutoSizing = true; t.fontSizeMin = size * 0.55f; t.fontSizeMax = size; } // un mot plus long que le français rapetisse un peu
                }
                return t;
            }
            void Press(Image im, Action a) { im.raycastTarget = true; var b = im.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.onClick.AddListener(() => a()); }
            void Again(string sound) { if (sound != null) Sfx.Play(sound); redraw(); }

            Image sheet = Pic(panel, "feuille_reglages", 0f, 0f, SdW + 80f, SdH + 80f); sheet.raycastTarget = true;
            if (sheet.sprite == null) { Local(sheet.rectTransform, 0f, 0f, SdW, SdH); sheet.color = UiKit.Cream; UiKit.InkOutline(sheet.gameObject, 5f); }
            Band(panel, art, "RÉGLAGES", PageHue[_page]);

            // les pages : des intercalaires posés sur le trait, comme dans la Collection
            Color[] hue = { UiKit.Red, UiKit.Green, UiKit.Blue, UiKit.Ochre };
            for (int pass = 0; pass < 2; pass++) // les fermés d'abord, le trait, puis l'ouvert
            {
                for (int i = 0; i < Pages.Length; i++)
                {
                    bool on = i == _page;
                    if (on != (pass == 1)) continue;
                    float x = (i - (Pages.Length - 1) * 0.5f) * (SdTabW - 8f), h = on ? SdTabH + 10f : SdTabH - 4f, bottom = on ? SdLineY + 5f : SdLineY + 1f;
                    Image tab = Pic(panel, "onglet_papier", x, bottom - h * 0.5f, SdTabW, h);
                    tab.type = Image.Type.Sliced; tab.pixelsPerUnitMultiplier = 2f;
                    tab.color = on ? Color.white : new Color(0.88f, 0.83f, 0.73f, 1f);
                    int k = i;
                    if (on) { Image band = Img(panel, art, null); band.color = hue[i]; Local(band.rectTransform, x, bottom - h + 12f, SdTabW - 34f, 6f); }
                    else Press(tab, () => { Page = k; Again("onglet"); });
                    TextMeshProUGUI t = Word(tab.transform, Pages[i], 26f, on ? UiKit.Ink : UiKit.Hex(0x453d33), on, TextAlignmentOptions.Center, 0f, on ? 4f : 0f, SdTabW - 24f, 44f, 4f);
                    if (!on) HoverLift.Add(tab, t.rectTransform, new Vector2(0f, -3f));
                }
                if (pass == 0) { Image line = Img(panel, art, null); line.color = UiKit.Ink; Local(line.rectTransform, 0f, SdLineY, SdW - 120f, 3f); }
            }

            if (_page == LanguagePage) Languages();
            else for (int r = 0; r < 3; r++)
            {
                string[] q = Rows[_page * 3 + r].Split('|');
                string id = q[0];
                float y = SdRowY + r * SdRowStep;
                if (r > 0)
                {
                    Image sep = Pic(panel, "notes_trait", 0f, y - SdRowStep * 0.5f, SdW - 130f, 6f);
                    sep.color = new Color(sep.sprite != null ? 1f : 0.08f, sep.sprite != null ? 1f : 0.07f, sep.sprite != null ? 1f : 0.1f, 0.35f);
                }
                Image icon = Pic(panel, "reglage_" + id, SdIconX, y, SdIcon, SdIcon); icon.preserveAspect = true;
                if (icon.sprite == null) { icon.enabled = false; DebugMissing += id + " "; }
                Word(panel, q[1], 28f, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft, SdNameX + SdNameW * 0.5f, y - 17f, SdNameW, 40f, 2f);
                TextMeshProUGUI hint = Word(panel, q[2], 20f, UiKit.Hex(0x4f463b), false, TextAlignmentOptions.MidlineLeft, SdNameX + SdNameW * 0.5f, y + 21f, SdNameW, 30f);
                hint.fontStyle = FontStyles.Italic;

                if (q[3].Length == 0) { Volume(id == "musique" ? 0 : 2, y); continue; }
                string[] names = q[3].Split(',');
                int lit = Current(id);
                // chaque choix a la largeur de son mot ; la rangée remplit toujours la même place quand il y en a trois
                var widths = new float[names.Length];
                float sum = 0f;
                for (int k = 0; k < names.Length; k++) { widths[k] = Mathf.Max(120f, Deck.Rules.Loc.T(names[k]).Length * LetterW() + 60f); sum += widths[k]; }
                float room = SdChoiceW - SdGap * (names.Length - 1), grow = sum > room || names.Length > 2 ? room / sum : 1f, bx = SdChoiceX;
                for (int k = 0; k < names.Length; k++)
                {
                    int n = k; float w = widths[k] * grow;
                    Image b = Pic(panel, k == lit ? "onglet_jaune" : "onglet_creme", bx + w * 0.5f, y, w, SdChoiceH);
                    TextMeshProUGUI t = Word(b.transform, names[k], 17f, UiKit.Ink, true, TextAlignmentOptions.Center, 0f, 0f, w - 14f, SdChoiceH - 12f, 1f);
                    if (k != lit) HoverLift.Add(b, t.rectTransform, new Vector2(0f, -2f));
                    Press(b, () => { Pick(id, n); Again("clic"); });
                    bx += w + SdGap;
                }
            }

            // deux colonnes de grands boutons ; la langue du jeu est en jaune ; le reste de la feuille suit aussitôt
            void Languages()
            {
                const float w = 400f, h = 84f, gapX = 40f, stepY = 100f;
                string[] codes = Deck.Rules.Loc.Codes;
                for (int k = 0; k < codes.Length; k++)
                {
                    string code = codes[k];
                    bool lit = code == LocBoot.Language, alone = k == codes.Length - 1 && k % 2 == 0;
                    float x = alone ? 0f : (k % 2 == 0 ? -0.5f : 0.5f) * (w + gapX), y = SdLineY + 76f + k / 2 * stepY;
                    Image b = Pic(panel, lit ? "bouton_jaune" : "bouton_creme", x, y, w, h); // l'onglet, étiré à cette largeur, avait des bords flous
                    TextMeshProUGUI t = Word(b.transform, Deck.Rules.Loc.Names[k], 28f, UiKit.Ink, true, TextAlignmentOptions.Center, -3f, -5f, w - 40f, h - 20f, 1f);
                    if (lit) continue;
                    HoverLift.Add(b, t.rectTransform, new Vector2(0f, -2f));
                    Press(b, () => { LocBoot.Set(code); Again("clic"); });
                }
            }

            // la place d'une lettre dans un choix : un caractère chinois prend toute sa case
            float LetterW() => LocBoot.Language == Deck.Rules.Loc.Chinese ? 20f : 14f;

            void Volume(int which, float y)
            {
                float v = SoundSettings.Get(which);
                int on = Mathf.RoundToInt(v * 10f);
                // le haut-parleur coupe le son et le remet comme avant ; dix crans qui montent
                Image hp = Pic(panel, on > 0 ? "reglage_hp" : "reglage_hp_coupe", SdChoiceX + 26f, y, 56f, 56f);
                if (hp.sprite == null) DebugMissing += "haut-parleur ";
                Press(hp, () => { if (on > 0) { _before[which] = v; SoundSettings.Set(which, 0f); } else SoundSettings.Set(which, Mathf.Max(0.1f, _before[which])); Again("clic"); });
                for (int st = 1; st <= 10; st++)
                {
                    int n = st; float h = 20f + st * 3.4f, x = SdChoiceX + 50f + st * 36f;
                    // la zone de clic prend toute la hauteur de la ligne : on vise sans peine un petit cran
                    Image hit = Img(panel, art, null); hit.color = new Color(1f, 1f, 1f, 0.004f); hit.canvasRenderer.cullTransparentMesh = false; Local(hit.rectTransform, x, y, 36f, 70f);
                    Image cell = Img(hit.transform, art, null); cell.color = st <= on ? UiKit.Red : new Color(0.86f, 0.82f, 0.72f);
                    UiKit.InkOutline(cell.gameObject, 2f); Local(cell.rectTransform, 0f, (54f - h) * 0.5f, 26f, h);
                    Press(hit, () => { SoundSettings.Set(which, n / 10f); Again(which == 2 ? "clic" : null); });
                }
                Word(panel, on * 10 + " %", 20f, UiKit.Hex(0x4f463b), false, TextAlignmentOptions.MidlineRight, SdChoiceX + SdChoiceW - 40f, y, 80f, 34f);
            }

            void Pick(string id, int k)
            {
                switch (id)
                {
                    case "lecteur": SoundSettings.ReaderFrequency = k; readerChanged?.Invoke(k); break;
                    case "salem": if (k == 0) SalemGuide.Wanted = true; else if (k == 1) { SalemGuide.Wanted = false; salemOff?.Invoke(); } else SalemGuide.Restart(); break;
                    case "clavier": CombatScreen.KeysOn = k == 0; break;
                    case "vitesse": Juice.AnimSpeedLevel = k; break; // l'horloge du combat avance plus vite ; les règles et les tours ne changent pas
                    case "secousses": Juice.ShakeOn = k == 0; break;
                    case "effets": ImageFx.Level = 2 - k; break;
                    case "affichage":
                        if (k == 0) Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
                        else Screen.SetResolution(Mathf.RoundToInt(Display.main.systemWidth * 0.75f), Mathf.RoundToInt(Display.main.systemHeight * 0.75f), FullScreenMode.Windowed);
                        break;
                }
            }

            // RETOUR, et à l'accueil CRÉDITS à côté (crédits et licences avant Steam, TitleMenu.Credits.cs)
            void Foot(string word, float x, Action a)
            {
                Image b = Pic(panel, "bouton_creme", x, SdFootY, 280f, 76f);
                Word(b.transform, word, 24f, UiKit.Ink, true, TextAlignmentOptions.Center, -3f, -5f, 240f, 50f, 3f); // le bouton porte son ombre en bas à droite
                Press(b, a);
            }
            Foot("RETOUR", credits != null ? -160f : 0f, back);
            if (credits != null) Foot("CRÉDITS", 160f, credits);

            panel.gameObject.AddComponent<PageKeys>().Turn = d => { Page += d; Again("onglet"); };
        }

        private static int Current(string id)
        {
            switch (id)
            {
                case "lecteur": return SoundSettings.ReaderFrequency;
                case "salem": return SalemGuide.Wanted ? 0 : 1;
                case "clavier": return CombatScreen.KeysOn ? 0 : 1;
                case "vitesse": return Juice.AnimSpeedLevel;
                case "secousses": return Juice.ShakeOn ? 0 : 1;
                case "effets": return 2 - ImageFx.Level;
                case "affichage": return Screen.fullScreenMode != FullScreenMode.Windowed ? 0 : 1;
                default: return 0;
            }
        }

        private static Image Img(Transform parent, GreyboxArt art, string sprite)
        {
            RectTransform rt = UiKit.Rect(sprite ?? "Aplat", parent);
            var im = rt.gameObject.AddComponent<Image>();
            im.sprite = art != null && sprite != null ? art.Ui(sprite) : null;
            im.raycastTarget = false;
            if (im.sprite == null && sprite != null) im.color = new Color(0.93f, 0.89f, 0.78f, 1f);
            return im;
        }

        private static void Local(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x, -y);
        }

        /// <summary>Flèches gauche et droite : la page d'à côté.</summary>
        private sealed class PageKeys : MonoBehaviour
        {
            public Action<int> Turn;
            private void Update()
            {
                Keyboard kb = Keyboard.current;
                if (kb == null || Turn == null) return;
                int d = kb.rightArrowKey.wasPressedThisFrame ? 1 : kb.leftArrowKey.wasPressedThisFrame ? -1 : 0;
                if (d == 0) return;
                Action<int> turn = Turn; Turn = null; // la feuille va être redessinée : une seule fois
                turn(d);
            }
        }
    }
}
