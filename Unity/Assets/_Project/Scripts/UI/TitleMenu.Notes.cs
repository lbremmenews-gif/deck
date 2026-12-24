using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Les notes de mise à jour (Loïc, 18 décembre : « ajoute un écran de "note de mise à jour" à chaque nouvelle bêta quand on lance
    /// le jeu »). À chaque nouvelle bêta : ajouter ses notes en tête de <see cref="ReleaseNotes.All"/>. L'écran se montre une fois,
    /// au lancement, après le message du vocal ; la bêta déjà lue est gardée dans les préférences du joueur (clé « notes_vues »).
    /// </summary>
    public static class ReleaseNotes
    {
        /// <summary>Une rubrique du feuillet : son nom, son picto (Art/UI ou Resources/Ui), ses lignes.</summary>
        public sealed class Section
        {
            public readonly string Title, Picto; public readonly string[] Lines;
            public Section(string title, string picto, params string[] lines) { Title = title; Picto = picto; Lines = lines; }
        }

        /// <summary>Les notes d'une bêta : son nom gardé chez le joueur, son onglet, sa ligne de ruban, la carte posée à côté de la une
        /// (gabriel, roue, seraphin, cherubin, melchisedech, possede, rat, crapaud, hibou ou serpent), la une (45 caractères au plus),
        /// sa précision, puis les rubriques (quatre au plus, douze lignes en tout ; au-delà de 48 caractères une ligne passe sur deux).</summary>
        public sealed class Release
        {
            public readonly string Id, Tab, Subtitle, Card, Headline, HeadlineSub; public readonly Section[] Sections;
            public Release(string id, string tab, string subtitle, string card, string headline, string headlineSub, params Section[] sections)
            { Id = id; Tab = tab; Subtitle = subtitle; Card = card; Headline = headline; HeadlineSub = headlineSub; Sections = sections; }
            /// <summary>Le nombre de changements écrits sur le feuillet (la une comprise).</summary>
            public int Count { get { int n = 1; foreach (Section s in Sections) n += s.Lines.Length; return n; } }
        }

        public const string Title = "NOTES DE MISE À JOUR";

        /// <summary>Toutes les bêtas, la plus récente d'abord. À CHAQUE NOUVELLE BÊTA : ajouter un « new Release » EN TÊTE de cette liste,
        /// sans toucher aux anciennes (Loïc, 19 décembre : « il faut qu'on puisse consulter toutes les mises à jour précédentes »).
        /// Pictos qui vont bien : picto_epee, picto_oeil, picto_boule, picto_etoile, picto_main, picto_couronne, picto_coeur, picto_crane.</summary>
        public static readonly Release[] All =
        {
            new Release("beta-12", "12", "Bêta 12 · 24 décembre", "melchisedech",
                "Melchisédech est bien plus fort.", "Plus de vie, plus d'énergie, plus de cartes.",
                new Section("COMBAT", "picto_epee",
                    "Les coups touchent dès que tu joues ta carte.",
                    "L'Armure descend coup par coup.",
                    "Les chiffres des cartes changent en direct.",
                    "Une flèche montre qui reçoit ta fiole."),
                new Section("LES HÉROS", "picto_main",
                    "En Ombre, le Hibou vise l'ange qu'il veut.",
                    "La Brûlure s'éteint avec l'ange qui meurt.",
                    "Bûcher des Vanités écrit son compte de Mues."),
                new Section("LE VOYAGE", "picto_boule",
                    "Les événements laissent voir tout le décor.",
                    "On ne montre plus ses fiches : on en parle.")),
            new Release("beta-11", "11", "Bêta 11 · 22 décembre", "hibou",
                "Les choix des événements en grand, au centre.", "Chaque réponse a sa carte illustrée.",
                new Section("COMBAT", "picto_epee",
                    "Une carte améliorée se montre, avant et après.",
                    "Une carte gagnée s'ajoute toujours au deck.",
                    "Les anges ont moins de vie. Le Chien est calmé.",
                    "Charité Aveugle soigne enfin, et dit qui.",
                    "Carapace Tranchante dit combien d'Entailles."),
                new Section("LE POSSÉDÉ", "picto_oeil",
                    "La Taupe peut remettre une fausse piste.",
                    "Plus de dépositions : le tribunal vote."),
                new Section("LE VOYAGE", "picto_boule",
                    "Les étages 2 et 3 sont plus petits.",
                    "Backrooms : l'avis de couper son micro."),
                new Section("CONFORT", "picto_etoile",
                    "Rejouer ensemble sans refaire la table.",
                    "On voit qui la table attend.")),
            new Release("beta-10", "10", "Bêta 10 · 21 décembre", "crapaud",
                "Chaque victoire ouvre une page du Livre.", "De nouvelles cartes, reliques et événements.",
                new Section("COMBAT", "picto_epee",
                    "Le Crapaud est plus fort : épée, Forge, Armure.",
                    "Ton tour fini se reprend tant qu'un autre joue.",
                    "Melchisédech montre toutes ses cartes posées.",
                    "Nouvelle musique quand un combat est gagné."),
                new Section("LE POSSÉDÉ", "picto_oeil",
                    "Nouveau possédé : tous ses pouvoirs reviennent.",
                    "Les pistes laissent toujours deux suspects."),
                new Section("LE VOYAGE", "picto_boule",
                    "Fête foraine : vingt stands, quatre par soir."),
                new Section("CONFORT", "picto_etoile",
                    "Une partie jouée seul se reprend au menu.",
                    "Vitesse des animations et secousses au choix.",
                    "Clavier corrigé, deck trié, cartes en grand.",
                    "Les bilans en images, avec bien moins de texte.",
                    "CODES DE TRICHE : tout débloquer d'un clic.")),
            new Release("beta-9", "9", "Bêta 9 · 20 décembre", "seraphin",
                "Chaque pas réveille un peu plus les anges.", "La jauge de l'Éveil le montre.",
                new Section("COMBAT", "picto_epee",
                    "Les anges frappent 20 % moins fort.",
                    "Touches 1 à 0 : une carte. E : fin du tour.",
                    "Ta page se tache d'encre quand ta vie baisse."),
                new Section("LE POSSÉDÉ", "picto_oeil",
                    "Un nouveau possédé retrouve tous les sabotages.",
                    "Démasqué : les autres reçoivent une relique."),
                new Section("CONFORT", "picto_etoile",
                    "Le jeu s'ouvre sur l'écran principal.",
                    "Un dé HASARD pour choisir son héros.",
                    "Réglages refaits : plein écran, clavier.",
                    "Des phrases complètes, sans mots qui manquent.")),
            new Release("beta-8", "8", "Bêta 8 · 19 décembre", "gabriel",
                "Les anges frappent deux fois plus fort.", "Melchisédech, lui, ne change pas.",
                new Section("COMBAT", "picto_epee",
                    "Le héros qui se révèle a plus de 1000 PV.",
                    "La vie du haut suit celle des cartes.",
                    "Le révélé voit toujours ses fioles."),
                new Section("LE VOYAGE", "picto_boule",
                    "Étage 2 : la Fête foraine du Diable, cinq jeux.",
                    "Deux fois plus de mystères, complots d'abord.",
                    "Napoléon vend la place de Chef à vie (bicorne).",
                    "Un Conclave par étage, aucun après Napoléon.",
                    "Péage plus rare. Manchot : 15 tirages."),
                new Section("LE POSSÉDÉ", "picto_oeil",
                    "Jamais deux fois la même fiche au même joueur."),
                new Section("CONFORT", "picto_etoile",
                    "Passer une cinématique : appui de 2 secondes.",
                    "Moins de texte partout.",
                    "Une enveloppe glissée : les pièces aussitôt.")),
            new Release("beta-7-ter", "7 ter", "Bêta 7 ter · 19 décembre", "possede",
                "Le possédé peut montrer une fiche piégée.", "Une fiche montrée peut donc mentir.",
                new Section("LE VOYAGE", "picto_boule",
                    "« Où aller ? » : une boussole vivante et quatre écriteaux à cliquer.",
                    "Un film se joue quand la Porte change de place."),
                new Section("COMBAT", "picto_epee",
                    "Une carte qui grossit en main écrit son chiffre du moment, en vert.")),
            new Release("beta-7-bis", "7 bis", "Bêta 7 bis · 19 décembre", "roue",
                "Plus aucun flash blanc pendant les combats.", "Demandé quatre fois. C'est fait.",
                new Section("COMBAT", "picto_epee",
                    "Melchisédech ne pose plus de carte face cachée.",
                    "Les cartes du Hibou changent.",
                    "Le Crapaud forge moins vite, et sa Cuirasse protège moins.",
                    "Les Roues du Trône ont leur animation.",
                    "Le héros révélé a ses propres coups."),
                new Section("LE VOYAGE", "picto_boule",
                    "La direction se vote de nouveau. « Je conteste ! » est retiré.",
                    "Les Conclaves se voient de toute la table.",
                    "Le Diable de la 145 attend à chaque étage du Carole Hotel.",
                    "Les textes des événements sont plus courts."),
                new Section("CONFORT", "picto_etoile",
                    "Les héros débloqués rejoignent la rangée du menu.",
                    "Corrigé : coût des cartes illisible, vie du haut fausse, énergie à 0/3.")),
            new Release("beta-7", "7", "Bêta 7 · 18 décembre", "melchisedech",
                "Un tribunal à la fin de chaque étage.", "Et des anges plus durs : la table doit se battre.",
                new Section("LE POSSÉDÉ", "picto_oeil",
                    "Il suit les trois yeux de Melchisédech.",
                    "Il peut déplacer la Porte, une fois dans la partie.",
                    "Un nouvel événement : La Cène."),
                new Section("LE CHEF", "picto_couronne",
                    "Le Chef est élu pour tout l'étage.",
                    "Deux Conclaves par étage pour en changer.",
                    "Napoléon vend la place de Chef, Suite présidentielle."),
                new Section("COMBAT", "picto_epee",
                    "Le Crapaud gagne « La Cuirasse » à la Forge maximale.",
                    "Des paquets de trois cartes aux trois premiers combats.",
                    "Les fioles pendent sous la barre du haut : « Bois-moi »."),
                new Section("CONFORT", "picto_etoile",
                    "Les cartes animées tournent en boucle, sans saut.")),
            new Release("beta-6", "6", "Bêta 6 · 13 décembre", "cherubin",
                "Le Diable loge chambre 145.", "Il vend la place du possédé. 250 pièces.",
                new Section("LE LIVRE", "picto_main",
                    "Le Livre s'ouvre comme un vrai livre, d'un clic sur l'œil.",
                    "Les combats se jouent sur sa double page.",
                    "Le curseur est une main d'ange."),
                new Section("CAROLE HOTEL", "picto_couronne",
                    "L'élection du Chef est refaite.",
                    "« Le Grand Oubli » au bazar de Salem : ne garde que vingt cartes.",
                    "La mention « Marquée » : la carte est toujours dans ta main de départ."),
                new Section("CONFORT", "picto_etoile",
                    "Le jeu pèse moins lourd.",
                    "Deux musiques neuves : la Révélation et Melchisédech.")),
            new Release("beta-5", "5", "Bêta 5 · 12 décembre", "seraphin",
                "Le héros révélé se bat avec son propre deck.", "Et Melchisédech joue les cartes du héros qui le tient.",
                new Section("COMBAT", "picto_epee",
                    "Le combat final est plus dur.",
                    "Les intentions des anges s'expliquent au survol.",
                    "Un trophée pour celui qui bat le possédé révélé : « Le Diable par la Queue »."),
                new Section("LE VOYAGE", "picto_boule",
                    "Le dernier étage est deux fois plus petit.",
                    "Un film à chaque passage d'étage.",
                    "Tous les lieux d'événements sont repeints."),
                new Section("CONFORT", "picto_etoile",
                    "Un film quand Melchisédech gagne.",
                    "Le menu, la page noire du possédé et le bazar sont refaits.")),
            new Release("beta-4", "4", "Bêta 4 · 11 décembre", "hibou",
                "Le deck n'a plus de limite.", "Plus aucune carte de base remplacée d'office.",
                new Section("COMBAT", "picto_epee",
                    "La Maîtrise est retirée.",
                    "Tout l'équilibre est revu : anges, styles, possédé.",
                    "La vie baisse à chaque impact, et non d'un seul bloc."),
                new Section("LE POSSÉDÉ", "picto_oeil",
                    "Un film de la Délivrance quand il est démasqué.",
                    "Une fiche montrée reste cachée aux autres joueurs.",
                    "Salem lui glisse ses conseils.")),
            new Release("beta-3", "3", "Bêta 3 · 11 décembre", "serpent",
                "Toutes les cartes sont refaites.", "Trois styles par héros, des combos, des textes courts.",
                new Section("LE VOYAGE", "picto_boule",
                    "Chaque événement se joue dans son lieu, en plein écran.",
                    "Un événement rare : Les Backrooms."),
                new Section("CONFORT", "picto_etoile",
                    "Salem guide le premier joueur, bulle après bulle.",
                    "Les familiers du Serpent sont animés.",
                    "La Révélation est animée, héros par héros.",
                    "Les écrans hors combat prennent vie : bougie, poussière, pages.")),
        };

        /// <summary>Le nom de la bêta du moment : tant que le joueur n'a pas lu ces notes-là, elles s'ouvrent au lancement.</summary>
        public static string Id => All[0].Id;
        public static int Count => All[0].Count;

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

        // ------------------------------------------------------------------ une feuille posée devant le Livre
        // Les deux messages du lancement (vocal sur Discord, notes de mise à jour) sont la même feuille de papier : elle arrive en
        // glissant, à peine de travers, et se pose (0,35 s). Dessins : Docs/maquette-vfx/notes.js.

        private RectTransform _sheet;
        private CanvasGroup _sheetGroup;
        private Vector2 _sheetHome;
        private float _sheetAt;
        private const float SheetIn = 0.35f;
        private bool _redraw;

        /// <summary>La feuille (sprite « feuille_… » : 40 px de marge transparente pour son ombre), au milieu de l'écran, à (cx, cy).</summary>
        private RectTransform Sheet(string name, string sprite, float cx, float cy, float w, float h)
        {
            RectTransform panel = UiKit.Rect(name, _page);
            Place(panel, cx, cy, w, h);
            Image bg = Img(panel, sprite, "Fond");
            if (bg.sprite != null) Local(bg.rectTransform, 0, 0, w + 80f, h + 80f);
            else { Stretch(bg.rectTransform); bg.color = UiKit.Cream; UiKit.InkOutline(bg.gameObject, 5f); }   // sans le dessin : l'ancienne feuille
            _sheet = panel; _sheetHome = panel.anchoredPosition; _sheetAt = Time.unscaledTime - (_redraw ? SheetIn : 0f);
            _sheetGroup = panel.gameObject.AddComponent<CanvasGroup>();
            TickSheet();
            return panel;
        }

        private void TickSheet()
        {
            if (_sheet == null) return;
            float e = Mathf.Clamp01((Time.unscaledTime - _sheetAt) / SheetIn), q = 1f - Mathf.Pow(1f - e, 3f);
            _sheetGroup.alpha = Mathf.Clamp01(e * 2.5f);
            _sheet.anchoredPosition = _sheetHome + new Vector2(0f, -(1f - q) * 46f);
            _sheet.localEulerAngles = new Vector3(0f, 0f, (1f - q) * -1.6f);
        }

        // ------------------------------------------------------------------ les notes de mise à jour
        // Refaites le 19 décembre (Loïc : « fais un truc beau, agréable à lire, quelque chose de vraiment pro »). Un feuillet glissé
        // dans le Livre : le soleil à l'œil de la couverture (sa pupille suit la souris), la bêta sur un ruban rouge, « À LA UNE »
        // sur un lavis jaune à côté d'une carte du jeu, puis les changements par rubrique, sur deux colonnes qui s'écrivent
        // l'une après l'autre. Maquette, mêmes chiffres : node Docs/maquette-vfx/notes.js <Resources/Ui> maquette.png.

        private const float NW = 1400f, NH = 960f, NColW = 590f, NColTop = 366f, NColBottom = 850f;
        private static readonly float[] NColX = { 80f, 730f };
        private readonly List<(Graphic[] g, float at)> _noteRows = new List<(Graphic[], float)>();
        private readonly List<(RectTransform rt, float x, float y, bool cur)> _noteTabs = new List<(RectTransform, float, float, bool)>();
        private RectTransform _notePupil, _noteCard, _noteOk;
        private float _noteBlinkAt, _noteBlinkUntil, _noteAt;
        private int _noteIndex;
        private bool _noteTurn, _noteAtLaunch;
        private const float NTabTop = 250f, NTabStep = 56f;
        /// <summary>Pour le test : la bêta dont on lit les notes (0 : la plus récente) et le nombre d'onglets.</summary>
        public int DebugNotesIndex => _noteIndex;
        public int DebugNotesTabs => _noteTabs.Count;

        /// <summary>Ouvre le feuillet sur la bêta du moment (du menu : le mot « NOTES DE MISE À JOUR » au-dessus de la version).</summary>
        private void OpenNotes(bool atLaunch)
        {
            _noteIndex = 0; _noteTurn = false; _noteAtLaunch = atLaunch;
            Show(Page.Notes);
        }

        /// <summary>Passe aux notes d'une autre bêta (un onglet, ou les flèches du clavier).</summary>
        private void NoteGo(int i)
        {
            i = Mathf.Clamp(i, 0, ReleaseNotes.All.Length - 1);
            if (_current != Page.Notes || i == _noteIndex) return;
            _noteIndex = i; _noteTurn = true;
            Show(Page.Notes);
        }

        /// <summary>Pose une pièce du feuillet par son centre, en pixels du papier (0, 0 en haut à gauche, 1400 x 960).</summary>
        private static void N(RectTransform rt, float px, float py, float w, float h) => Local(rt, px - NW * 0.5f, py - NH * 0.5f, w, h);

        private void Row(float at, params Graphic[] g)
        {
            _noteRows.Add((g, at));
            foreach (Graphic x in g) Fade(x, 0f);
        }

        /// <summary>L'encre d'une pièce : un texte par ses lettres (sa lettrine, écrite dans une autre police, suit), une image par son rendu.</summary>
        private static void Fade(Graphic g, float a)
        {
            if (g == null) return;
            if (g is TMP_Text t) t.alpha = a; else g.canvasRenderer.SetAlpha(a);
        }

        /// <summary>La ponctuation française ne passe jamais seule à la ligne : « mot, mot !, mot », mot : restent d'un seul tenant.</summary>
        public static string Glue(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            var groups = new List<string>();
            foreach (string w in s.Split(' '))
            {
                string last = groups.Count > 0 ? groups[groups.Count - 1] : null;
                bool stick = last != null && w.Length > 0 && ("!?:;»".IndexOf(w[0]) >= 0 || last == "«" || last.EndsWith(" «", StringComparison.Ordinal));
                if (stick) groups[groups.Count - 1] = last + " " + w; else groups.Add(w);
            }
            for (int i = 0; i < groups.Count; i++) if (groups[i].IndexOf(' ') >= 0) groups[i] = "<nobr>" + groups[i] + "</nobr>";
            return string.Join(" ", groups);
        }

        private Texture2D NoteCard(string key)
        {
            if (_art == null) return null;
            switch (key)
            {
                case "gabriel": return _art.gabriel; case "roue": return _art.roue; case "seraphin": return _art.seraphin;
                case "cherubin": return _art.cherubin; case "melchisedech": return _art.melchisedech; case "possede": return _art.possede;
                case "rat": return _art.rat; case "crapaud": return _art.crapaud; case "hibou": return _art.hibou; case "serpent": return _art.serpent;
            }
            return null;
        }

        private void DrawNotes()
        {
            _noteRows.Clear(); _notePupil = null; _noteCard = null; _noteOk = null; _noteTabs.Clear();
            _noteIndex = Mathf.Clamp(_noteIndex, 0, ReleaseNotes.All.Length - 1);
            ReleaseNotes.Release rel = ReleaseNotes.All[_noteIndex];
            RectTransform panel = Sheet("Notes de mise à jour", "feuille_notes", 960f, 548f, NW, NH);
            if (_noteTurn) { _sheetAt = Time.unscaledTime - SheetIn; TickSheet(); }   // on change d'onglet : la feuille ne revient pas, seules ses lignes se récrivent
            _noteAt = Time.unscaledTime - (_noteTurn ? 0.1f : 0f);
            bool drawn = _art != null && _art.Ui("feuille_notes") != null;

            // les onglets des bêtas, qui dépassent du bord droit de la feuille (la plus récente en haut) ; celui qu'on lit est rouge et sort plus
            for (int i = 0; i < ReleaseNotes.All.Length; i++)
            {
                bool cur = i == _noteIndex; int idx = i;
                Image tab = Img(panel, cur ? "notes_onglet_rouge" : "notes_onglet", "Onglet " + ReleaseNotes.All[i].Tab);
                if (tab.sprite == null) { tab.color = cur ? UiKit.Red : UiKit.Cream; UiKit.InkOutline(tab.gameObject, 3f); } else tab.color = Color.white;
                float tx = NW + (cur ? 50f : 36f), ty = NTabTop + i * NTabStep;
                N(tab.rectTransform, tx, ty, 124, 48);
                TextMeshProUGUI tl = Txt(tab.rectTransform, ReleaseNotes.All[i].Tab, 19, cur ? UiKit.Cream : UiKit.Ink, true, TextAlignmentOptions.Center, 1);
                Local(tl.rectTransform, 10, -1, 96, 40);
                Clickable(tab, () => NoteGo(idx));
                tab.transform.SetSiblingIndex(i);   // sous le papier : la feuille passe devant le pied de l'onglet
                _noteTabs.Add((tab.rectTransform, tx, ty, cur));
            }
            if (ReleaseNotes.All.Length > 1)
            {
                TextMeshProUGUI th = Txt(panel, "les bêtas\nd'avant", 15, new Color(0.94f, 0.89f, 0.78f, 0.8f), false, TextAlignmentOptions.Center);
                th.fontStyle = FontStyles.Italic;
                N(th.rectTransform, NW + 62f, NTabTop + ReleaseNotes.All.Length * NTabStep + 8f, 130, 44);
            }

            // l'en-tête : le soleil à cheval sur le bord du haut, le titre, la bêta sur son ruban, le filet
            if (drawn)
            {
                Image sun = Img(panel, "notes_soleil", "Soleil"); N(sun.rectTransform, 700, 8, 150, 150);
                Image pupil = Img(panel, "notes_pupille", "Pupille"); N(pupil.rectTransform, 700, 8, 44, 44);
                _notePupil = pupil.rectTransform;
                _noteBlinkAt = Time.unscaledTime + 2.5f;
            }
            TextMeshProUGUI title = Txt(panel, ReleaseNotes.Title, 38, UiKit.Ink, true, TextAlignmentOptions.Center, 5);
            N(title.rectTransform, 700, 112, 1100, 56);
            Image ribbon = Img(panel, "notes_ruban", "Ruban");
            N(ribbon.rectTransform, 700, 164, 400, 54);
            if (ribbon.sprite == null) ribbon.color = UiKit.Red;
            TextMeshProUGUI sub = Txt(panel, rel.Subtitle, 20, UiKit.Cream, true, TextAlignmentOptions.Center, 2);
            N(sub.rectTransform, 700, 161, 330, 34);
            sub.enableAutoSizing = true; sub.fontSizeMin = 14; sub.fontSizeMax = 20;
            Image rule = Img(panel, "notes_filet", "Filet");
            if (rule.sprite != null) N(rule.rectTransform, 700, 206, 1240, 20); else { rule.color = UiKit.Ink; N(rule.rectTransform, 700, 206, 1240, 3); }

            // à la une : un lavis jaune, une carte du jeu posée de travers, le changement en gros avec sa lettrine
            Image wash = Img(panel, null, "Lavis de la une"); wash.color = new Color(UiKit.Ochre.r, UiKit.Ochre.g, UiKit.Ochre.b, 0.5f);
            N(wash.rectTransform, 700, 286, 1216, 108);
            Texture2D cardTex = NoteCard(rel.Card);
            float textX = 262f;
            if (cardTex != null)
            {
                RectTransform holder = UiKit.Rect("Carte de la une", panel); N(holder, 166, 276, 108, 169);
                Image shade = Img(holder, null, "Ombre"); shade.color = new Color(0.03f, 0.02f, 0.01f, 0.28f); Local(shade.rectTransform, 4, 7, 108, 169);
                RawImage card = Raw(holder, "Carte", cardTex); Stretch(card.rectTransform);
                holder.localEulerAngles = new Vector3(0, 0, 5f);
                _noteCard = holder;
            }
            else textX = 120f;
            TextMeshProUGUI une = Txt(panel, "À LA UNE", 17, UiKit.Red, true, TextAlignmentOptions.MidlineLeft, 5);
            N(une.rectTransform, textX + 200f, 247, 400, 26);
            string hl = rel.Headline ?? "";
            string rich = hl.Length > 1
                ? "<font=\"Lettrine SDF\"><size=170%><color=#" + ColorUtility.ToHtmlStringRGB(UiKit.Red) + ">" + hl[0] + "</color></size></font>" + hl.Substring(1)
                : hl;
            float headW = 1296f - textX;
            TextMeshProUGUI head = Txt(panel, rich, 34, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft);
            head.enableAutoSizing = true; head.fontSizeMin = 22; head.fontSizeMax = 34;
            N(head.rectTransform, textX + headW * 0.5f, 286, headW, 64);
            TextMeshProUGUI hsub = Txt(panel, rel.HeadlineSub, 21, UiKit.Muted, false, TextAlignmentOptions.MidlineLeft);
            hsub.fontStyle = FontStyles.Italic;
            hsub.enableAutoSizing = true; hsub.fontSizeMin = 16; hsub.fontSizeMax = 21;
            N(hsub.rectTransform, textX + 2f + headW * 0.5f, 324, headW, 30);
            head.ForceMeshUpdate(); hsub.ForceMeshUpdate();
            DebugNotesLines = 1; DebugNotesMinSize = 99f; DebugNotesOverflow = head.isTextOverflowing || hsub.isTextOverflowing;
            Row(0.12f, wash, une, head, hsub);

            // le trait entre les deux colonnes
            Image mid = Img(panel, "notes_trait", "Trait du milieu");
            if (mid.sprite == null) mid.color = UiKit.Ink;
            N(mid.rectTransform, 700, (NColTop + NColBottom) * 0.5f, NColBottom - NColTop, mid.sprite != null ? 8f : 2f);
            mid.rectTransform.localEulerAngles = new Vector3(0, 0, 90f);
            mid.color = new Color(mid.color.r, mid.color.g, mid.color.b, 0.55f);

            // les rubriques : toutes les pièces d'abord, puis on cherche la plus grande écriture qui tient (22 à 18)
            var blocks = new List<(Image picto, TextMeshProUGUI name, Image line, List<(Image dot, TextMeshProUGUI t)> items)>();
            foreach (ReleaseNotes.Section s in rel.Sections)
            {
                Image picto = Img(panel, s.Picto, "Picto " + s.Title); if (picto.sprite == null) picto.enabled = false; else picto.color = Color.white;
                TextMeshProUGUI name = Txt(panel, s.Title, 20, UiKit.Red, true, TextAlignmentOptions.MidlineLeft, 4);
                Image line = Img(panel, "notes_trait", "Trait " + s.Title);
                line.color = line.sprite != null ? new Color(1, 1, 1, 0.6f) : new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.6f);
                var items = new List<(Image, TextMeshProUGUI)>();
                foreach (string l in s.Lines)
                {
                    Image dot = Img(panel, "notes_puce", "Puce");
                    if (dot.sprite == null) { dot.color = UiKit.Red; dot.rectTransform.localEulerAngles = new Vector3(0, 0, 45f); }
                    TextMeshProUGUI t = Txt(panel, Glue(l), 22, UiKit.Ink, false, TextAlignmentOptions.TopLeft);
                    t.textWrappingMode = TextWrappingModes.Normal; t.lineSpacing = 16f;
                    items.Add((dot, t));
                    DebugNotesLines++;
                }
                blocks.Add((picto, name, line, items));
            }
            float textW = NColW - 40f, room = NColBottom - NColTop;
            int fs = 22; int[] colOf = new int[blocks.Count]; float[] yOf = new float[blocks.Count]; float[] hgt = new float[2];
            for (; ; fs--)
            {
                hgt[0] = hgt[1] = 0f;
                for (int i = 0; i < blocks.Count; i++)
                {
                    int k = hgt[0] <= hgt[1] ? 0 : 1;   // la colonne la plus courte reçoit la rubrique suivante
                    float h = 52f;
                    foreach (var it in blocks[i].items) { it.t.fontSize = fs; h += it.t.GetPreferredValues(it.t.text, textW, 0f).y + 10f; }
                    colOf[i] = k; yOf[i] = hgt[k]; hgt[k] += h + 16f;
                }
                if (Mathf.Max(hgt[0], hgt[1]) - 16f <= room || fs <= 18) break;
            }
            DebugNotesMinSize = Mathf.Min(DebugNotesMinSize, fs);
            if (Mathf.Max(hgt[0], hgt[1]) - 16f > room) DebugNotesOverflow = true;
            float at = 0.2f;
            for (int k = 0; k < 2; k++)
                for (int i = 0; i < blocks.Count; i++)
                {
                    if (colOf[i] != k) continue;
                    var bl = blocks[i]; float x0 = NColX[k], y = NColTop + yOf[i];
                    N(bl.picto.rectTransform, x0 + 22f, y + 20f, 40, 40);
                    N(bl.name.rectTransform, x0 + 54f + 250f, y + 21f, 500, 30);
                    N(bl.line.rectTransform, x0 + NColW * 0.5f, y + 44f, NColW, bl.line.sprite != null ? 8f : 2f);
                    Row(at, bl.picto, bl.name, bl.line); at += 0.03f;
                    y += 52f;
                    foreach (var it in bl.items)
                    {
                        float h = it.t.GetPreferredValues(it.t.text, textW, 0f).y;
                        N(it.dot.rectTransform, x0 + 18f, y + fs * 0.66f, it.dot.sprite != null ? 16f : 9f, it.dot.sprite != null ? 16f : 9f);
                        N(it.t.rectTransform, x0 + 40f + textW * 0.5f, y + h * 0.5f, textW, h);
                        Row(at, it.dot, it.t); at += 0.03f;
                        y += h + 10f;
                    }
                }

            // le cul-de-lampe ferme la colonne la plus courte, s'il lui reste de la place
            {
                int k = hgt[0] <= hgt[1] ? 0 : 1; float used = Mathf.Max(0f, hgt[k] - 16f), left = room - used;
                Sprite tail = _art != null ? _art.Ui("notes_cul_de_lampe") : null;
                if (tail != null && left >= 190f)
                {
                    Image orn = Img(panel, "notes_cul_de_lampe", "Cul-de-lampe"); orn.color = new Color(1, 1, 1, 0.9f);
                    N(orn.rectTransform, NColX[k] + NColW * 0.5f, NColTop + used + left * 0.5f + 6f, 320, 160);
                    Row(at + 0.05f, orn);
                }
            }

            // « C'EST LU »
            Image ok = Img(panel, "bouton_jaune", "C'est lu");
            N(ok.rectTransform, 700, 900, 300, 72);
            if (ok.sprite == null) { ok.color = UiKit.Ochre; UiKit.InkOutline(ok.gameObject, 4f); } else ok.color = Color.white;
            TextMeshProUGUI ot = Txt(ok.rectTransform, _noteAtLaunch ? "C'EST LU" : "FERMER", 23, UiKit.Ink, true, TextAlignmentOptions.Center, 3);
            Stretch(ot.rectTransform);
            Clickable(ok, CloseNotes);
            _noteOk = ok.rectTransform;
            TextMeshProUGUI hint = Txt(panel, "ou Entrée", 17, UiKit.Muted, false, TextAlignmentOptions.MidlineLeft);
            hint.fontStyle = FontStyles.Italic;
            N(hint.rectTransform, 866f + 100f, 902, 200, 26);
            if (_noteTurn) Sfx.Varied("onglet", 0.6f, 0.05f); else Sfx.Play("feuilles", 0.5f);
            _noteTurn = false;
            TickNotes(new Vector2(-999f, -999f), null);
        }

        /// <summary>À chaque image : la feuille se pose, les lignes s'écrivent l'une après l'autre, la pupille suit la souris et cligne,
        /// la carte de la une se balance à peine, le bouton grossit sous la souris. m : la souris, en pixels de l'écran (1920 x 1080).</summary>
        private void TickNotes(Vector2 m, UnityEngine.InputSystem.Keyboard kb)
        {
            if (kb != null)
            {
                if (kb.rightArrowKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame) { NoteGo(_noteIndex + 1); return; }
                if (kb.leftArrowKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame) { NoteGo(_noteIndex - 1); return; }
            }
            TickSheet();
            float t = Time.unscaledTime - _noteAt;
            foreach (var r in _noteRows)
            {
                float a = Mathf.Clamp01((t - r.at) / 0.22f);
                foreach (Graphic g in r.g) Fade(g, a);
            }
            Vector2 origin = new Vector2(960f - NW * 0.5f, 548f - NH * 0.5f);   // le coin du papier à l'écran
            if (_notePupil != null)
            {
                Vector2 c = new Vector2(700f, 8f), d = m - origin - c;
                Vector2 off = m.x > -900f && d.sqrMagnitude > 1f ? d.normalized * Mathf.Min(5.5f, d.magnitude * 0.02f) : Vector2.zero;
                N(_notePupil, c.x + off.x, c.y + off.y * 0.6f, 44, 44);
                if (Time.unscaledTime > _noteBlinkAt) { _noteBlinkUntil = Time.unscaledTime + 0.12f; _noteBlinkAt = Time.unscaledTime + UnityEngine.Random.Range(4f, 7f); }
                _notePupil.localScale = new Vector3(1f, Time.unscaledTime < _noteBlinkUntil ? 0.12f : 1f, 1f);
            }
            foreach (var tb in _noteTabs)
            {
                if (tb.rt == null) continue;
                Vector2 q = m - origin;
                bool over = !tb.cur && Mathf.Abs(q.x - tb.x) < 62f && Mathf.Abs(q.y - tb.y) < 24f;
                float wantX = tb.x + (over ? 10f : 0f), nowX = tb.rt.anchoredPosition.x + NW * 0.5f;
                N(tb.rt, Mathf.Lerp(nowX, wantX, 1f - Mathf.Exp(-20f * Time.unscaledDeltaTime)), tb.y, 124, 48);
            }
            if (_noteCard != null) _noteCard.localEulerAngles = new Vector3(0f, 0f, 5f + Mathf.Sin(Time.unscaledTime * 1.3f) * 1.2f);
            if (_noteOk != null)
            {
                Vector2 p = m - origin;
                bool over = Mathf.Abs(p.x - 700f) < 150f && Mathf.Abs(p.y - 900f) < 36f;
                // sous la souris, c'est ButtonFeel qui le fait gonfler ; au repos il respire à peine, pour dire « c'est ici »
                if (!over)
                {
                    float s = 1f + Mathf.Max(0f, Mathf.Sin(Time.unscaledTime * 2.2f)) * 0.012f * Mathf.Clamp01(t - 1.5f);
                    _noteOk.localScale = new Vector3(s, s, 1f);
                }
            }
        }

        private void CloseNotes()
        {
            if (_current != Page.Notes) return;
            if (!TestLaunch()) ReleaseNotes.MarkSeen();   // un essai ne marque rien : le joueur doit encore les voir
            _noteAtLaunch = false;
            Sfx.Play("clic");
            Show(Page.Title);
        }
    }
}
