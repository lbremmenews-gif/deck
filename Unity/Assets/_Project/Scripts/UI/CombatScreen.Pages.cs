using System.Collections.Generic;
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

            if (_v != null && _othersSig != "grille") DrawOthers(_v);   // dessinée avant la page : la colonne des vies s'efface du rideau
            // la scène des avis, sous la barre du jeu : bleue pour des cartes, sauge pour des reliques, violette pour des événements
            Stage(_phase, p.kind == "cartes" ? 0 : p.kind == "reliques" ? 1 : 2, 590f, 52f);
            Image rib = Img(_phase, "ruban_titre", "Ruban"); rib.raycastTarget = false; rib.color = UiKit.Hex(0xe8573f);
            Place(rib.rectTransform, 960, 198, 640, 78);
            TextMeshProUGUI head = Txt(rib.rectTransform, "NOUVELLE PAGE  ·  " + p.roman, 30, UiKit.Cream, true, TextAlignmentOptions.Center, 4);
            Local(head.rectTransform, 0, -2, 500, 56); head.enableAutoSizing = true; head.fontSizeMin = 18; head.fontSizeMax = 30;
            TextMeshProUGUI t = Gothic(Txt(_phase, p.title, 68, UiKit.Cream, false, TextAlignmentOptions.Center), p.title);
            t.textWrappingMode = TextWrappingModes.NoWrap; t.enableAutoSizing = true; t.fontSizeMin = 36; t.fontSizeMax = 68;
            Place(t.rectTransform, 960, 284, 1300, 84);
            TextMeshProUGUI lore = Txt(_phase, KeepTogether(p.lore), 25, UiKit.Cream, false, TextAlignmentOptions.Center);
            lore.fontStyle = FontStyles.Italic;
            lore.textWrappingMode = TextWrappingModes.Normal;
            lore.enableAutoSizing = true; lore.fontSizeMin = 17; lore.fontSizeMax = 25;
            Place(lore.rectTransform, 960, 348, 1360, 40);

            if (p.kind == "cartes")
            {
                // trois vraies faces, côte à côte (de y 385 à 795)
                const float w = 262f;
                float s = w / FaceW;
                for (int i = 0; i < p.cards.Count; i++)
                {
                    F.CardV c = p.cards[i];
                    RectTransform holder = UiKit.Rect("Place de " + c.name, _phase);
                    Place(holder, 960f + (i - (p.cards.Count - 1) * 0.5f) * 330f, PgY, FaceW, FaceH);
                    RectTransform face = BuildFace(holder, "Carte " + c.name, c.classId, FlowType(c.kind), c.glyph, c.name, c.text, c.cost, out Image frame, out _, out _, c.id, c);
                    Local(face, 0f, 0f, FaceW, FaceH);
                    face.localScale = new Vector3(s, s, 1f);
                    HoverLift.Add(frame, face, new Vector2(0f, 8f));
                    TileDrop.Add(holder, 0.15f + i * 0.16f, true);
                    DebugPageItems++;
                }
            }
            else if (p.kind == "reliques")
            {
                for (int i = 0; i < p.relics.Count; i++)
                {
                    F.RelicV r = p.relics[i];
                    RectTransform sheet = PageSheet("Relique " + r.name, i, p.relics.Count, 430f, 380f);
                    Texture2D tex = RelicTex(r.id);
                    RectTransform icon = UiKit.Rect("Dessin", sheet);
                    Local(icon, 0f, -94f, 168f, 168f);
                    if (tex != null) { var ri = icon.gameObject.AddComponent<RawImage>(); ri.texture = tex; ri.raycastTarget = false; }
                    else { Image ph = icon.gameObject.AddComponent<Image>(); ph.color = UiKit.Muted; ph.raycastTarget = false; }
                    PageWords(sheet, r.name, r.text, 32f, 116f, 336f, 120f);
                    DebugPageItems++;
                }
            }
            else
            {
                for (int i = 0; i < p.events.Count; i++)
                {
                    F.PageEventV e = p.events[i];
                    RectTransform sheet = PageSheet("Événement " + e.name, i, p.events.Count, 640f, 580f);
                    PageWindow(sheet, e.id);
                    PageWords(sheet, e.name, e.text, 78f, 147f, 510f, 84f);
                    DebugPageItems++;
                }
            }

            string note = p.kind == "cartes" ? "Souvenirs " + OfName(HeroName(p.classId)) + ". Dans le jeu dès la prochaine partie." : "Dans le jeu dès la prochaine partie.";
            TextMeshProUGUI play = Txt(_phase, note, 25, UiKit.Cream, true, TextAlignmentOptions.Center);
            Place(play.rectTransform, 960, 846, 1300, 38);
            Button go = KitButton(_phase, "bouton_jaune", "CONTINUER", 960, 936, 320, 80, 31, UiKit.Ink, () => { _pageShow = 0; Redraw(); });
            DebugTarget("page:continuer", go.targetGraphic);
            return true;
        }

        private const float PgY = 592f, PgH = 410f;   // le milieu et la hauteur des feuilles

        /// <summary>Une feuille crème de la page (une relique, un événement) ; elle se pose à son tour.</summary>
        private RectTransform PageSheet(string name, int i, int count, float step, float w)
        {
            RectTransform sheet = Ticket(_phase, "", "", "", 960f + (i - (count - 1) * 0.5f) * step, PgY, w, PgH, i % 2 == 0 ? -0.6f : 0.7f, null);
            sheet.name = name;
            TileDrop.Add(sheet, 0.15f + i * 0.16f);
            return sheet;
        }

        /// <summary>Le nom en gothique et la phrase, sous le dessin ; y compté depuis le milieu de la feuille.</summary>
        private void PageWords(RectTransform sheet, string name, string text, float nameY, float textY, float w, float h)
        {
            TextMeshProUGUI n = Gothic(Txt(sheet, name, 38, UiKit.Ink, false, TextAlignmentOptions.Center), name);
            n.textWrappingMode = TextWrappingModes.NoWrap; n.enableAutoSizing = true; n.fontSizeMin = 22; n.fontSizeMax = 38;
            Local(n.rectTransform, 0f, nameY, w, 50f);
            TextMeshProUGUI t = Txt(sheet, KeepTogether(text), 23, UiKit.Hex(0x4a4038), false, TextAlignmentOptions.Center);
            t.textWrappingMode = TextWrappingModes.Normal; t.enableAutoSizing = true; t.fontSizeMin = 16; t.fontSizeMax = 23;
            Local(t.rectTransform, 0f, textY, w, h);
        }

        /// <summary>Une fenêtre sur le lieu de l'événement, avec ses pièces ; le coin montré, dans l'image de 1920 x 1080 (x, y).</summary>
        private static readonly Dictionary<string, Vector2> PageViews = new Dictionary<string, Vector2>
        {
            { "laverie", new Vector2(0f, 400f) }, { "photomaton", new Vector2(60f, 268f) }, { "atlantide", new Vector2(30f, 290f) },
            { "phalene", new Vector2(20f, 420f) }, { "cercle", new Vector2(40f, 440f) }, { "page_blanche", new Vector2(40f, 420f) }
        };

        private void PageWindow(RectTransform sheet, string id)
        {
            const float w = 532f, h = 224f, seen = 900f, k = w / seen;
            Image edge = Img(sheet, "__aucun", "Cadre"); edge.sprite = null; edge.color = UiKit.Ink; edge.raycastTarget = false;
            Local(edge.rectTransform, 0f, -70f, w + 10f, h + 10f);
            RectTransform clip = UiKit.Rect("Fenêtre", sheet); Local(clip, 0f, -70f, w, h);
            clip.gameObject.AddComponent<RectMask2D>();
            RectTransform world = UiKit.Rect("Lieu", clip);
            Vector2 at = PageViews.TryGetValue(id ?? "", out Vector2 v) ? v : new Vector2(0f, 330f);
            PlaceTL(world, -at.x * k, -at.y * k, StageW, StageH);
            world.pivot = new Vector2(0f, 1f); world.anchoredPosition = new Vector2(-at.x * k, at.y * k);
            world.localScale = new Vector3(k, k, 1f);
            SceneSpec s = SceneOf(id);
            if (s == null || !SceneBack(world, s.Info)) return;
            SceneStillLayers(world, s, false);
            SceneStillPieces(world, s, false);
            SceneStillLayers(world, s, true);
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
