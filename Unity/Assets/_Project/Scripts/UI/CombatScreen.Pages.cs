using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// L'écran « Une page du Livre » (Les Pages du Livre, demande de Loïc du 20 décembre : « de nouvelles cartes, reliques et événements qui
    /// se débloquent à chaque partie gagnée, comme dans Slay the Spire 2 »). Quand la fin de partie dit que ce joueur l'a gagnée
    /// (FlowView.over.pageWon : son camp a gagné), la page suivante de son profil s'ouvre (Profile.AddPage, fichier pages.txt) et cet écran
    /// passe après « Nouveau héros », avant la feuille de fin : la page sur le papier du Livre, son numéro en chiffres romains, son titre,
    /// la ligne écrite dessus, puis ce qu'elle remet dans le jeu (trois cartes en vraies faces, trois reliques ou deux événements).
    /// Rien si les douze pages étaient déjà ouvertes. Règles : Rules/Arcana/ArcanaPages.cs, Rules/Flow/ArcanaGame.Pages.cs.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private bool _pageChecked, _pageSung;
        private int _pageShow;
        private F.PageV _pageView;

        /// <summary>Pour le test : écrans de page montrés, la dernière page montrée, l'écran est-il là, ce qu'il a posé.</summary>
        public int DebugPageScreens, DebugPageShown, DebugPageItems;
        public bool DebugPageOpen => _pageShow > 0;
        public string DebugPageTitle = "";
        /// <summary>Pour le test, à l'écran de fin seulement (après DebugSkipEndIntro) : montre la page n sans toucher au profil. « page:continuer » la referme.</summary>
        public void DebugShowPage(int n) { _pageChecked = true; _pageSung = false; _pageShow = n; _pageView = null; Redraw(); }
        public void DebugClosePage() { if (_pageShow > 0) { _pageShow = 0; Redraw(); } }

        /// <summary>Hors de l'écran de fin : on oublie (la prochaine victoire ouvrira la page suivante).</summary>
        private void PageForget() { _pageChecked = false; _pageSung = false; _pageShow = 0; _pageView = null; }

        /// <summary>À l'arrivée de la fin de partie : si ce joueur l'a gagnée, sa page suivante s'ouvre tout de suite dans son profil.</summary>
        private void PageCheck(F.OverV o)
        {
            if (_pageChecked) return;
            _pageChecked = true;
            _pageShow = o != null && o.pageWon ? Profile.AddPage() : 0;
            _pageView = null;
        }

        /// <summary>Dessine la page s'il y en a une à montrer. Vrai : elle occupe l'écran (la feuille de fin attend CONTINUER).</summary>
        private bool DrawPageWon(F.OverV o)
        {
            if (_pageShow <= 0) return false;
            if (_pageView == null || _pageView.number != _pageShow) _pageView = F.ArcanaGame.PageOf(_pageShow);
            F.PageV p = _pageView;
            if (p == null) { _pageShow = 0; return false; }
            DebugPageShown = p.number; DebugPageTitle = p.title; DebugPageItems = 0;
            if (!_pageSung) { _pageSung = true; DebugPageScreens++; Sfx.Play("feuilles"); Sfx.Play("butin", 0.6f); }

            CloseShare();   // revue18 : le billet d'une fiche montrée (calque du dessus) cachait les cartes de la page
            PaperBack(_phase);
            TextMeshProUGUI head = Txt(_phase, "UNE PAGE DU LIVRE S'OUVRE", 26, UiKit.Red, true, TextAlignmentOptions.Center, 7);
            Place(head.rectTransform, 960, 112, 1200, 36);
            TextMeshProUGUI t = Txt(_phase, "PAGE " + p.roman + "  ·  " + Caps(p.title), 58, UiKit.Ink, true, TextAlignmentOptions.Center, 6);
            t.enableAutoSizing = true; t.fontSizeMin = 32; t.fontSizeMax = 58;
            Place(t.rectTransform, 960, 176, 1500, 76);
            TextMeshProUGUI lore = Txt(_phase, p.lore, 27, UiKit.Ink, false, TextAlignmentOptions.Center);
            lore.fontStyle = FontStyles.Italic;
            lore.textWrappingMode = TextWrappingModes.Normal;
            lore.enableAutoSizing = true; lore.fontSizeMin = 18; lore.fontSizeMax = 27;
            Place(lore.rectTransform, 960, 252, 1300, 70);
            InkStroke(_phase, 760, 304, 400, 3, 0.4f);

            if (p.kind == "cartes")
            {
                // trois vraies faces, côte à côte (de y 360 à 790)
                const float w = 276f;
                float s = w / FaceW;
                for (int i = 0; i < p.cards.Count; i++)
                {
                    F.CardV c = p.cards[i];
                    float cx = 960f + (i - (p.cards.Count - 1) * 0.5f) * 330f;
                    RectTransform face = BuildFace(_phase, "Carte " + c.name, c.classId, FlowType(c.kind), c.glyph, c.name, c.text, c.cost, out Image frame, out _, out _, c.id, c);
                    Place(face, cx, 575, FaceW, FaceH);
                    face.localScale = new Vector3(s, s, 1f);
                    HoverLift.Add(frame, face, new Vector2(0f, -8f));
                    DebugPageItems++;
                }
                TextMeshProUGUI who = Txt(_phase, "Souvenirs " + OfName(HeroName(p.classId)), 24, UiKit.Muted, false, TextAlignmentOptions.Center);
                who.fontStyle = FontStyles.Italic;
                Place(who.rectTransform, 960, 820, 900, 34);
            }
            else if (p.kind == "reliques")
            {
                for (int i = 0; i < p.relics.Count; i++)
                {
                    F.RelicV r = p.relics[i];
                    float cx = 960f + (i - (p.relics.Count - 1) * 0.5f) * 440f;
                    RectTransform icon = UiKit.Rect("Relique " + r.name, _phase);
                    Place(icon, cx, 440, 170, 170);
                    Texture2D tex = RelicTex(r.id);
                    if (tex != null) { var ri = icon.gameObject.AddComponent<RawImage>(); ri.texture = tex; ri.raycastTarget = false; }
                    else { Image ph = icon.gameObject.AddComponent<Image>(); ph.color = UiKit.Muted; }
                    TextMeshProUGUI n = Txt(_phase, r.name, 30, UiKit.Ink, true, TextAlignmentOptions.Center);
                    n.enableAutoSizing = true; n.fontSizeMin = 18; n.fontSizeMax = 30;
                    Place(n.rectTransform, cx, 560, 400, 44);
                    TextMeshProUGUI tx = Txt(_phase, r.text, 23, UiKit.Ink, false, TextAlignmentOptions.Top);
                    tx.textWrappingMode = TextWrappingModes.Normal;
                    tx.enableAutoSizing = true; tx.fontSizeMin = 15; tx.fontSizeMax = 23;
                    Place(tx.rectTransform, cx, 680, 380, 170);
                    DebugPageItems++;
                }
            }
            else
            {
                for (int i = 0; i < p.events.Count; i++)
                {
                    F.PageEventV e = p.events[i];
                    float cx = 960f + (i - (p.events.Count - 1) * 0.5f) * 560f;
                    Image box = Img(_phase, null, "Événement " + e.name);
                    box.color = new Color(1f, 1f, 1f, 0.35f); box.raycastTarget = false;
                    Place(box.rectTransform, cx, 575, 500, 400);
                    UiKit.InkOutline(box.gameObject, 3f);
                    TextMeshProUGUI k = Txt(_phase, "ÉVÉNEMENT", 20, UiKit.Red, true, TextAlignmentOptions.Center, 6);
                    Place(k.rectTransform, cx, 410, 460, 30);
                    TextMeshProUGUI n = Txt(_phase, e.name, 36, UiKit.Ink, true, TextAlignmentOptions.Center);
                    n.enableAutoSizing = true; n.fontSizeMin = 20; n.fontSizeMax = 36;
                    Place(n.rectTransform, cx, 458, 460, 52);
                    TextMeshProUGUI tx = Txt(_phase, e.text, 24, UiKit.Ink, false, TextAlignmentOptions.Top);
                    tx.textWrappingMode = TextWrappingModes.Normal;
                    tx.enableAutoSizing = true; tx.fontSizeMin = 15; tx.fontSizeMax = 24;
                    Place(tx.rectTransform, cx, 630, 440, 250);
                    DebugPageItems++;
                }
            }

            TextMeshProUGUI play = Txt(_phase, "Dans le jeu dès la prochaine partie.", 28, UiKit.Ochre, true, TextAlignmentOptions.Center);
            Place(play.rectTransform, 960, 880, 900, 40);
            Button go = KitButton(_phase, "bouton_creme", "CONTINUER", 960, 966, 300, 76, 30, UiKit.Ink, () => { _pageShow = 0; Redraw(); });
            DebugTarget("page:continuer", go.targetGraphic);
            return true;
        }

        // « Souvenirs du Crapaud », « Souvenirs de la Chouette », « Souvenirs de Salem » (revue19 : « de Le Crapaud »)
        private static string OfName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            if (name.StartsWith("Le ")) return "du " + name.Substring(3);
            if (name.StartsWith("Les ")) return "des " + name.Substring(4);
            if (name.StartsWith("La ")) return "de la " + name.Substring(3);
            if (name.StartsWith("L'")) return "de l'" + name.Substring(2);
            return "de " + name;
        }
    }
}
