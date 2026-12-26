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
            /// <summary>L'image de sa vignette : une carte (Resources/CardArt) ou un décor (Resources/Decors). Vide : celle de son titre.</summary>
            public string Image { get; private set; } = "";
            public Section Pic(string image) { Image = image; return this; }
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
            new Release("beta-16", "16", "Bêta 16 · 27 décembre", "hibou",
                "Les héros cachés se gagnent en morceaux.", "Deux événements de plus : des chats, et M.",
                new Section("LES HÉROS", "picto_main",
                    "Chaque victoire rend un morceau de leur carte.",
                    "Cinq morceaux, et le héros est à toi.",
                    "Un héros déjà débloqué le reste.").Pic("signal"),
                new Section("LES CARTES", "picto_etoile",
                    "Un jour, toutes les cartes seront des chats.",
                    "Un chat retombe toujours sur ses pattes.",
                    "Caresse une carte, elle ronronne.").Pic("scene_lieu_chats"),
                new Section("LES MINI-JEUX", "picto_main",
                    "M a dit : bêlez ! Toute la table obéit.",
                    "Certains ordres sont faux : un seul le voit.",
                    "Un mouton prend ensuite un coup pour toi.").Pic("mini_manon"),
                new Section("CONFORT", "picto_etoile",
                    "À la fin d'un combat, une chose à la fois.",
                    "Les pages à lire ne se cachent plus.",
                    "Rien ne trahit plus le nouveau possédé.").Pic("scene_jugement")),
            new Release("beta-15", "15", "Bêta 15 · 26 décembre", "rat",
                "Un événement sur deux se joue.", "Huit mini-jeux de plus, à toute la table.",
                new Section("LES MINI-JEUX", "picto_main",
                    "On pédale, on danse, on cherche un trésor.",
                    "Chacun voit autre chose : il faut se parler.",
                    "Plusieurs cachent un secret à trouver.").Pic("mini_tricycle_hall"),
                new Section("EN LIGNE", "picto_boule",
                    "REJOUER ne fige plus les mini-jeux.",
                    "Les mini-jeux bougent sans à-coups.",
                    "Un bouton mène au Discord du jeu.").Pic("mini_radio"),
                new Section("LES LANGUES", "picto_oeil",
                    "Les pancartes et les films sont traduits.",
                    "Les six traductions sont relues.").Pic("scene_archives"),
                new Section("CONFORT", "picto_etoile",
                    "Le verdict se lit avant de changer d'étage.",
                    "On voit enfin les combats commencer.",
                    "Cinq anges à la fois ne se gênent plus.",
                    "« Comment jouer » montre les quatre sabotages.").Pic("scene_jugement")),
            new Release("beta-14", "14", "Bêta 14 · 24 décembre", "serpent",
                "Le Livre reprend des couleurs.", "Lieux, cartes et menus sont redessinés.",
                new Section("LES CARTES", "picto_main",
                    "Attaque, parade, pouvoir : une couleur chacun.",
                    "Un paquet se lit sans survoler ses cartes.",
                    "Ta main dit ce que chaque carte va faire.").Pic("serres"),
                new Section("LES LIEUX", "picto_boule",
                    "Les 33 décors de combat sont redessinés.",
                    "Chaque événement a son lieu, en couleur.",
                    "Salem tient enfin une vraie boutique.").Pic("scene_secret_firmament"),
                new Section("LES MINI-JEUX", "picto_main",
                    "Quatre mini-jeux de plus, à toute la table.",
                    "Les mini-jeux s'expliquent en trois étapes.").Pic("mini_chambre"),
                new Section("CONFORT", "picto_etoile",
                    "Échap : retour à l'accueil, partie gardée.",
                    "Les nombres du combat ne se recouvrent plus.",
                    "La Collection s'écrit en plus grand.").Pic("cierge_noir")),
            new Release("beta-13", "13", "Bêta 13 · 24 décembre", "hibou",
                "Des parties plus courtes.", "Moins de combats, plus d'événements.",
                new Section("LES HÉROS", "picto_main",
                    "En Ombre, le Hibou frappe bien plus fort.",
                    "Il frappe au hasard : l'ange visé est marqué.",
                    "Ses cartes changent d'image en Ombre.").Pic("eclipse"),
                new Section("LE POSSÉDÉ", "picto_oeil",
                    "Le traître peut détourner la table.",
                    "Il déplace la Porte une fois par étage.").Pic("oeil_piege"),
                new Section("LE VOYAGE", "picto_boule",
                    "L'étage 2 est encore plus petit.",
                    "Le Péage est refait : un volontaire suffit.",
                    "Des événements se jouent en mini-jeux.",
                    "À l'essai : la prison de Guantanamen.").Pic("scene_lieu_peage"),
                new Section("CONFORT", "picto_etoile",
                    "Le jeu démarre bien moins fort.",
                    "« Comment jouer » et le Lexique sont en images.",
                    "Le jeu se lit en sept langues.").Pic("cierge_noir")),
            new Release("beta-12", "12", "Bêta 12 · 24 décembre", "melchisedech",
                "Melchisedec est bien plus fort.", "Plus de vie, plus d'énergie, plus de cartes.",
                new Section("COMBAT", "picto_epee",
                    "Les coups touchent dès que tu joues ta carte.",
                    "L'Armure descend coup par coup.",
                    "Les chiffres des cartes changent en direct.",
                    "Chaque ange a son coup à lui.",
                    "Une flèche montre qui reçoit ta fiole.").Pic("flechette"),
                new Section("LES HÉROS", "picto_main",
                    "En Ombre, le Hibou vise l'ange qu'il veut.",
                    "La Brûlure s'éteint avec l'ange qui meurt.",
                    "Bûcher des Vanités écrit son compte de Mues.").Pic("eclipse"),
                new Section("LE VOYAGE", "picto_boule",
                    "Les événements laissent voir tout le décor.",
                    "On ne montre plus ses fiches : on en parle.").Pic("scene_ile"),
                new Section("CONFORT", "picto_etoile",
                    "De la lumière et du grain de papier sur l'image.",
                    "Ces effets se règlent ou se coupent.").Pic("cierge_noir")),
            new Release("beta-11", "11", "Bêta 11 · 22 décembre", "hibou",
                "Les choix des événements en grand, au centre.", "Chaque réponse a sa carte illustrée.",
                new Section("COMBAT", "picto_epee",
                    "Une carte améliorée se montre, avant et après.",
                    "Une carte gagnée s'ajoute toujours au deck.",
                    "Les anges ont moins de vie. Le Chien est calmé.",
                    "Charité Aveugle soigne enfin, et dit qui.",
                    "Carapace Tranchante dit combien d'Entailles.").Pic("charite_aveugle"),
                new Section("LE POSSÉDÉ", "picto_oeil",
                    "La Taupe peut remettre une fausse piste.",
                    "Plus de dépositions : le tribunal vote.").Pic("oeil_taupe"),
                new Section("LE VOYAGE", "picto_boule",
                    "Les étages 2 et 3 sont plus petits.",
                    "Backrooms : l'avis de couper son micro.").Pic("scene_lieu_peage"),
                new Section("CONFORT", "picto_etoile",
                    "Rejouer ensemble sans refaire la table.",
                    "On voit qui la table attend.").Pic("singerie")),
            new Release("beta-10", "10", "Bêta 10 · 21 décembre", "crapaud",
                "Chaque victoire ouvre une page du Livre.", "De nouvelles cartes, reliques et événements.",
                new Section("COMBAT", "picto_epee",
                    "Le Crapaud est plus fort : épée, Forge, Armure.",
                    "Ton tour fini se reprend tant qu'un autre joue.",
                    "Melchisedec montre toutes ses cartes posées.",
                    "Nouvelle musique quand un combat est gagné.").Pic("epee_forge4"),
                new Section("LE POSSÉDÉ", "picto_oeil",
                    "Nouveau possédé : tous ses pouvoirs reviennent.",
                    "Les pistes laissent toujours deux suspects.").Pic("prenom"),
                new Section("LE VOYAGE", "picto_boule",
                    "Fête foraine : vingt stands, quatre par soir.").Pic("foire_allee"),
                new Section("CONFORT", "picto_etoile",
                    "Une partie jouée seul se reprend au menu.",
                    "Vitesse des animations et secousses au choix.",
                    "Clavier corrigé, deck trié, cartes en grand.",
                    "Les bilans en images, avec bien moins de texte.",
                    "CODES DE TRICHE : tout débloquer d'un clic.").Pic("tour_de_cartes")),
            new Release("beta-9", "9", "Bêta 9 · 20 décembre", "seraphin",
                "Chaque pas réveille un peu plus les anges.", "La jauge de l'Éveil le montre.",
                new Section("COMBAT", "picto_epee",
                    "Les anges frappent 20 % moins fort.",
                    "Touches 1 à 0 : une carte. E : fin du tour.",
                    "Ta page se tache d'encre quand ta vie baisse.").Pic("premier_sang"),
                new Section("LE POSSÉDÉ", "picto_oeil",
                    "Un nouveau possédé retrouve tous les sabotages.",
                    "Démasqué : les autres reçoivent une relique.").Pic("oeil_piege"),
                new Section("CONFORT", "picto_etoile",
                    "Le jeu s'ouvre sur l'écran principal.",
                    "Un dé HASARD pour choisir son héros.",
                    "Réglages refaits : plein écran, clavier.",
                    "Des phrases complètes, sans mots qui manquent.").Pic("le_mat")),
            new Release("beta-8", "8", "Bêta 8 · 19 décembre", "gabriel",
                "Les anges frappent deux fois plus fort.", "Melchisedec, lui, ne change pas.",
                new Section("COMBAT", "picto_epee",
                    "Le héros qui se révèle a plus de 1000 PV.",
                    "La vie du haut suit celle des cartes.",
                    "Le révélé voit toujours ses fioles.").Pic("stigmate"),
                new Section("LE VOYAGE", "picto_boule",
                    "Étage 2 : la Fête foraine du Diable, cinq jeux.",
                    "Deux fois plus de mystères, complots d'abord.",
                    "Napoléon vend la place de Chef à vie (bicorne).",
                    "Un Conclave par étage, aucun après Napoléon.",
                    "Péage plus rare. Manchot : 15 tirages.").Pic("foire_bougies"),
                new Section("LE POSSÉDÉ", "picto_oeil",
                    "Jamais deux fois la même fiche au même joueur.").Pic("hote_doigts"),
                new Section("CONFORT", "picto_etoile",
                    "Passer une cinématique : appui de 2 secondes.",
                    "Moins de texte partout.",
                    "Une enveloppe glissée : les pièces aussitôt.").Pic("pot_de_vin")),
            new Release("beta-7-ter", "7 ter", "Bêta 7 ter · 19 décembre", "possede",
                "Le possédé peut montrer une fiche piégée.", "Une fiche montrée peut donc mentir.",
                new Section("LE VOYAGE", "picto_boule",
                    "« Où aller ? » : une boussole vivante et quatre écriteaux à cliquer.",
                    "Un film se joue quand la Porte change de place.").Pic("la_porte"),
                new Section("COMBAT", "picto_epee",
                    "Une carte qui grossit en main écrit son chiffre du moment, en vert.").Pic("trempe")),
            new Release("beta-7-bis", "7 bis", "Bêta 7 bis · 19 décembre", "roue",
                "Plus aucun flash blanc pendant les combats.", "Demandé quatre fois. C'est fait.",
                new Section("COMBAT", "picto_epee",
                    "Melchisedec ne pose plus de carte face cachée.",
                    "Les cartes du Hibou changent.",
                    "Le Crapaud forge moins vite, et sa Cuirasse protège moins.",
                    "Les Roues du Trône ont leur animation.",
                    "Le héros révélé a ses propres coups.").Pic("roues"),
                new Section("LE VOYAGE", "picto_boule",
                    "La direction se vote de nouveau. « Je conteste ! » est retiré.",
                    "Les Conclaves se voient de toute la table.",
                    "Le Diable de la 145 attend à chaque étage du Carole Hotel.",
                    "Les textes des événements sont plus courts.").Pic("diable_chambre"),
                new Section("CONFORT", "picto_etoile",
                    "Les héros débloqués rejoignent la rangée du menu.",
                    "Corrigé : coût des cartes illisible, vie du haut fausse, énergie à 0/3.").Pic("le_bocal")),
            new Release("beta-7", "7", "Bêta 7 · 18 décembre", "melchisedech",
                "Un tribunal à la fin de chaque étage.", "Et des anges plus durs : la table doit se battre.",
                new Section("LE POSSÉDÉ", "picto_oeil",
                    "Il suit les trois yeux de Melchisedec.",
                    "Il peut déplacer la Porte, une fois dans la partie.",
                    "Un nouvel événement : La Cène.").Pic("oeil_frappe"),
                new Section("LE CHEF", "picto_couronne",
                    "Le Chef est élu pour tout l'étage.",
                    "Deux Conclaves par étage pour en changer.",
                    "Napoléon vend la place de Chef, Suite présidentielle.").Pic("le_pape"),
                new Section("COMBAT", "picto_epee",
                    "Le Crapaud gagne « La Cuirasse » à la Forge maximale.",
                    "Des paquets de trois cartes aux trois premiers combats.",
                    "Les fioles pendent sous la barre du haut : « Bois-moi ».").Pic("cuirasse"),
                new Section("CONFORT", "picto_etoile",
                    "Les cartes animées tournent en boucle, sans saut.").Pic("fanfare")),
            new Release("beta-6", "6", "Bêta 6 · 13 décembre", "cherubin",
                "Le Diable loge chambre 145.", "Il vend la place du possédé. 250 pièces.",
                new Section("LE LIVRE", "picto_main",
                    "Le Livre s'ouvre comme un vrai livre, d'un clic sur l'œil.",
                    "Les combats se jouent sur sa double page.",
                    "Le curseur est une main d'ange.").Pic("scene_agartha"),
                new Section("CAROLE HOTEL", "picto_couronne",
                    "L'élection du Chef est refaite.",
                    "« Le Grand Oubli » au bazar de Salem : ne garde que vingt cartes.",
                    "La mention « Marquée » : la carte est toujours dans ta main de départ.").Pic("hall_carole"),
                new Section("CONFORT", "picto_etoile",
                    "Le jeu pèse moins lourd.",
                    "Deux musiques neuves : la Révélation et Melchisedec.").Pic("la_cloche")),
            new Release("beta-5", "5", "Bêta 5 · 12 décembre", "seraphin",
                "Le héros révélé se bat avec son propre deck.", "Et Melchisedec joue les cartes du héros qui le tient.",
                new Section("COMBAT", "picto_epee",
                    "Le combat final est plus dur.",
                    "Les intentions des anges s'expliquent au survol.",
                    "Un trophée pour celui qui bat le possédé révélé : « Le Diable par la Queue ».").Pic("l_etoile"),
                new Section("LE VOYAGE", "picto_boule",
                    "Le dernier étage est deux fois plus petit.",
                    "Un film à chaque passage d'étage.",
                    "Tous les lieux d'événements sont repeints.").Pic("scene_arc"),
                new Section("CONFORT", "picto_etoile",
                    "Un film quand Melchisedec gagne.",
                    "Le menu, la page noire du possédé et le bazar sont refaits.").Pic("grand_soir")),
            new Release("beta-4", "4", "Bêta 4 · 11 décembre", "hibou",
                "Le deck n'a plus de limite.", "Plus aucune carte de base remplacée d'office.",
                new Section("COMBAT", "picto_epee",
                    "La Maîtrise est retirée.",
                    "Tout l'équilibre est revu : anges, styles, possédé.",
                    "La vie baisse à chaque impact, et non d'un seul bloc.").Pic("seisme"),
                new Section("LE POSSÉDÉ", "picto_oeil",
                    "Un film de la Délivrance quand il est démasqué.",
                    "Une fiche montrée reste cachée aux autres joueurs.",
                    "Salem lui glisse ses conseils.").Pic("confession")),
            new Release("beta-3", "3", "Bêta 3 · 11 décembre", "serpent",
                "Toutes les cartes sont refaites.", "Trois styles par héros, des combos, des textes courts.",
                new Section("LE VOYAGE", "picto_boule",
                    "Chaque événement se joue dans son lieu, en plein écran.",
                    "Un événement rare : Les Backrooms.").Pic("scene_pyramides"),
                new Section("CONFORT", "picto_etoile",
                    "Salem guide le premier joueur, bulle après bulle.",
                    "Les familiers du Serpent sont animés.",
                    "La Révélation est animée, héros par héros.",
                    "Les écrans hors combat prennent vie : bougie, poussière, pages.").Pic("nichee")),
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

        internal static bool TestLaunch()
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
            Image bg = sprite == null ? null : Img(panel, sprite, "Fond"); // sans nom : la feuille est dessinée par qui l'a demandée
            if (bg == null) { }
            else if (bg.sprite != null) Local(bg.rectTransform, 0, 0, w + 80f, h + 80f);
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
        // Refaites en affiche le 24 décembre (Loïc : « J'aimerais que l'écran de note de mise à jour soit plus beau aussi »). À gauche,
        // l'affiche de la bêta : des rayons qui tournent par à-coups, sa carte de tarot, le soleil à l'œil dont la pupille suit la souris.
        // À droite, la grande nouvelle, puis une vignette illustrée par rubrique ; celle qu'on survole écrit ses nouveautés dessous, une
        // rubrique à la fois. En bas, toutes les bêtas d'avant, en main de cartes. Maquette, mêmes chiffres :
        // node Docs/maquette-vfx/affichenotes.js <Resources/Ui> maquette.png fond.jpg <n° de la bêta> <n° de la rubrique>.

        private const float NW = 1720f, NH = 860f, NCX = 960f, NCY = 460f;                 // le papier, et son milieu à l'écran
        private const float NTextX = 592f, NTextW = 1080f, NTileY = 246f, NTileH = 222f, NTileGap = 24f, NLinesY = 546f, NLinesH = 284f;
        private const float NHandX = 214f, NHandStep = 104f, NHandY = 1022f, NHandUp = 32f, NOkX = 1660f, NOkY = 984f;
        /// <summary>Ce qui s'écrit peu à peu ; sec : la rubrique à laquelle la pièce appartient (-1 : la page).</summary>
        private readonly List<(Graphic[] g, float at, int sec)> _noteRows = new List<(Graphic[], float, int)>();
        private readonly List<(RectTransform rt, RawImage card, float x, float turn, bool cur)> _noteTabs = new List<(RectTransform, RawImage, float, float, bool)>();
        private readonly List<NoteTile> _noteTiles = new List<NoteTile>();
        private RectTransform _notePupil, _noteCard, _noteOk, _noteRays;
        private float _noteBlinkAt, _noteBlinkUntil, _noteAt, _notePickAt;
        private int _noteIndex, _noteSec, _noteOver = -1;
        private bool _noteTurn, _noteAtLaunch;
        /// <summary>Pour le test : la bêta dont on lit les notes (0 : la plus récente), le nombre de bêtas en main, la rubrique ouverte et leur nombre.</summary>
        public int DebugNotesIndex => _noteIndex;
        public int DebugNotesTabs => _noteTabs.Count;
        public int DebugNotesSection => _noteSec;
        public int DebugNotesSections => _noteTiles.Count;
        /// <summary>Pour le test : les images de vignette ou de carte introuvables (vide : tout est là).</summary>
        public string DebugNotesMissing = "";

        /// <summary>Une vignette : son image, son étiquette, et les lignes de sa rubrique.</summary>
        private sealed class NoteTile
        {
            public RectTransform Box, Lines;
            public RawImage Pic;
            public Image Label, Mark;
            public TextMeshProUGUI Name;
            public float X, W;
        }

        /// <summary>Ouvre l'affiche de la bêta du moment (du menu : le mot « NOTES DE MISE À JOUR » au-dessus de la version).</summary>
        private void OpenNotes(bool atLaunch)
        {
            _noteIndex = 0; _noteSec = 0; _noteTurn = false; _noteAtLaunch = atLaunch;
            Show(Page.Notes);
        }

        /// <summary>Passe aux notes d'une autre bêta (une carte de la main, ou les flèches haut et bas).</summary>
        private void NoteGo(int i)
        {
            i = Mathf.Clamp(i, 0, ReleaseNotes.All.Length - 1);
            if (_current != Page.Notes || i == _noteIndex) return;
            _noteIndex = i; _noteSec = 0; _noteTurn = true;
            Show(Page.Notes);
        }

        /// <summary>Ouvre une rubrique (sa vignette survolée ou cliquée, ou les flèches gauche et droite) : ses lignes remplacent celles d'avant.</summary>
        private void NotePick(int k)
        {
            if (_noteTiles.Count == 0) return;
            k = Mathf.Clamp(k, 0, _noteTiles.Count - 1);
            if (k == _noteSec) return;
            _noteSec = k; _notePickAt = Time.unscaledTime;
            Sfx.Varied("onglet", 0.4f, 0.06f);
            ShowSection();
        }

        private void ShowSection()
        {
            for (int i = 0; i < _noteTiles.Count; i++)
            {
                NoteTile n = _noteTiles[i]; bool on = i == _noteSec;
                n.Lines.gameObject.SetActive(on);
                n.Mark.enabled = on;
                n.Name.color = on ? UiKit.Cream : UiKit.Ink;
                Sprite label = _art != null ? _art.Ui(on ? "notes_etiquette_rouge" : "notes_etiquette") : null;
                if (label != null) { n.Label.sprite = label; n.Label.color = Color.white; } else n.Label.color = on ? UiKit.Red : UiKit.Cream;
            }
        }

        /// <summary>Pose une pièce par son centre, en pixels du papier (0, 0 en haut à gauche, 1720 x 860).</summary>
        private static void N(RectTransform rt, float px, float py, float w, float h) => Local(rt, px - NW * 0.5f, py - NH * 0.5f, w, h);

        private void Row(int sec, float at, params Graphic[] g)
        {
            _noteRows.Add((g, at, sec));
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

        /// <summary>La couleur de l'affiche, d'après la carte de la bêta.</summary>
        private static Color NoteTint(string card)
        {
            switch (card)
            {
                case "melchisedech": case "gabriel": return UiKit.Hex(0xc23c26);
                case "crapaud": case "serpent": return UiKit.Hex(0xd79a2b);
                case "roue": case "rat": return UiKit.Hex(0x4d7f56);
                case "possede": case "cherubin": return UiKit.Hex(0x4b3a63);
                default: return UiKit.Hex(0x2c4f9e);
            }
        }

        /// <summary>L'image d'une vignette, recadrée pour la remplir : le dessin d'une carte sans son cadre, ou le côté gauche d'un décor (son sujet y est).</summary>
        private void NotePicture(RawImage im, string name, float w, float h)
        {
            Texture2D card = Resources.Load<Texture2D>("CardArt/" + name), tex = card != null ? card : GreyboxArt.Extra("Decors/" + name);
            if (tex == null) { im.color = UiKit.Ochre; DebugNotesMissing += " " + name; return; }
            im.texture = tex;
            bool scene = card == null && name.StartsWith("scene_", StringComparison.Ordinal);
            float part = card != null ? 0.86f : scene ? 0.8f : 1f;                          // la part de l'image gardée
            float uh = part, uw = uh * tex.height * (w / h) / tex.width;
            if (uw > part && !scene) { uw = part; uh = uw * tex.width * (h / w) / tex.height; }
            im.uvRect = new Rect(scene ? 0f : (1f - uw) * 0.5f, scene ? 0.05f : (1f - uh) * 0.5f, uw, uh);
            if (card != null) CardTint.Back(im, CardTint.OfArt(name));
        }

        private void DrawNotes()
        {
            _noteRows.Clear(); _noteTabs.Clear(); _noteTiles.Clear();
            _notePupil = null; _noteCard = null; _noteOk = null; _noteRays = null; _noteOver = -1;
            DebugNotesMissing = "";
            _noteIndex = Mathf.Clamp(_noteIndex, 0, ReleaseNotes.All.Length - 1);
            ReleaseNotes.Release rel = ReleaseNotes.All[_noteIndex];

            DrawNoteHand();   // avant la feuille : la main dépasse de derrière elle
            RectTransform panel = Sheet("Notes de mise à jour", "feuille_notes", NCX, NCY, NW, NH);
            if (_noteTurn) { _sheetAt = Time.unscaledTime - SheetIn; TickSheet(); }   // d'une bêta à l'autre, la feuille ne revient pas : son encre se récrit
            _noteAt = Time.unscaledTime - (_noteTurn ? 0.1f : 0f);
            DrawNotePoster(panel, rel);

            // la grande nouvelle, avec sa lettrine
            TextMeshProUGUI over = Txt(panel, ReleaseNotes.Title, 19, UiKit.Red, true, TextAlignmentOptions.MidlineLeft, 6);
            N(over.rectTransform, NTextX + NTextW * 0.5f, 54, NTextW, 28);
            string hl = rel.Headline ?? "";
            string rich = hl.Length > 1
                ? "<font=\"Lettrine SDF\"><size=165%><color=#" + ColorUtility.ToHtmlStringRGB(UiKit.Red) + ">" + hl[0] + "</color></size></font>" + hl.Substring(1)
                : hl;
            TextMeshProUGUI head = Txt(panel, rich, 50, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft);
            head.textWrappingMode = TextWrappingModes.NoWrap;
            head.enableAutoSizing = true; head.fontSizeMin = 32; head.fontSizeMax = 50;
            N(head.rectTransform, NTextX + NTextW * 0.5f, 118, NTextW, 84);
            TextMeshProUGUI hsub = Txt(panel, rel.HeadlineSub, 25, UiKit.Muted, false, TextAlignmentOptions.MidlineLeft);
            hsub.fontStyle = FontStyles.Italic; hsub.textWrappingMode = TextWrappingModes.NoWrap;
            hsub.enableAutoSizing = true; hsub.fontSizeMin = 18; hsub.fontSizeMax = 25;
            N(hsub.rectTransform, NTextX + NTextW * 0.5f, 178, NTextW, 34);
            head.ForceMeshUpdate(); hsub.ForceMeshUpdate();
            DebugNotesLines = 1; DebugNotesMinSize = 99f; DebugNotesOverflow = head.isTextOverflowing || hsub.isTextOverflowing;
            Row(-1, 0.1f, head, hsub);
            Image rule = Img(panel, "notes_filet", "Filet");
            if (rule.sprite == null) rule.color = UiKit.Ink;
            N(rule.rectTransform, NTextX + NTextW * 0.5f, 216, NTextW, rule.sprite != null ? 18f : 3f);

            // une vignette par rubrique, et ses lignes dessous
            int count = rel.Sections.Length;
            _noteSec = Mathf.Clamp(_noteSec, 0, Mathf.Max(0, count - 1));
            float vw = Mathf.Min(344f, (NTextW - NTileGap * (count - 1)) / Mathf.Max(1, count));
            for (int i = 0; i < count; i++) DrawNoteTile(panel, rel.Sections[i], i, NTextX + vw * 0.5f + i * (vw + NTileGap), vw);
            ShowSection();
            _notePickAt = _noteAt + 0.2f;

            // « C'EST LU », sous la feuille, à droite de la main
            Image ok = Img(_page, "bouton_jaune", "C'est lu");
            Place(ok.rectTransform, NOkX, NOkY, 290, 78);
            if (ok.sprite == null) { ok.color = UiKit.Ochre; UiKit.InkOutline(ok.gameObject, 4f); } else ok.color = Color.white;
            TextMeshProUGUI ot = Txt(ok.rectTransform, _noteAtLaunch ? "C'EST LU" : "FERMER", 25, UiKit.Ink, true, TextAlignmentOptions.Center, 3);
            Stretch(ot.rectTransform);
            Clickable(ok, CloseNotes);
            _noteOk = ok.rectTransform;
            TextMeshProUGUI hint = Txt(_page, "ou Entrée", 17, new Color(0.94f, 0.89f, 0.78f, 0.85f), false, TextAlignmentOptions.Center);
            hint.fontStyle = FontStyles.Italic;
            Place(hint.rectTransform, NOkX, 1042, 240, 26);
            if (_noteTurn) Sfx.Varied("onglet", 0.6f, 0.05f); else Sfx.Play("feuilles", 0.5f);
            _noteTurn = false;
            TickNotes(new Vector2(-999f, -999f), null);
        }

        /// <summary>L'affiche de gauche : la couleur de la bêta, ses rayons, sa carte, son nom en gothique et sa date.</summary>
        private void DrawNotePoster(RectTransform panel, ReleaseNotes.Release rel)
        {
            Image poster = Img(panel, "notes_affiche", "Affiche"); poster.color = NoteTint(rel.Card);
            N(poster.rectTransform, 286, 430, 520, 808);
            RectTransform win = UiKit.Rect("Fenêtre des rayons", panel); N(win, 286, 430, 502, 790);
            win.gameObject.AddComponent<RectMask2D>();
            Image rays = Img(win, "notes_rayons", "Rayons");
            if (rays.sprite == null) rays.enabled = false; else rays.color = UiKit.Glow(NoteTint(rel.Card), 0.17f);
            Local(rays.rectTransform, 0, -32, 1180, 1180);
            _noteRays = rays.rectTransform;

            Image sun = Img(panel, "notes_soleil", "Soleil"); N(sun.rectTransform, 286, 126, 176, 176);
            Image pupil = Img(panel, "notes_pupille", "Pupille"); N(pupil.rectTransform, 286, 126, 52, 52);
            if (sun.sprite == null || pupil.sprite == null) { sun.enabled = false; pupil.enabled = false; } else _notePupil = pupil.rectTransform;
            _noteBlinkAt = Time.unscaledTime + 2.5f;

            Texture2D tex = LocArt.Of(NoteCard(rel.Card));
            if (tex != null)
            {
                RectTransform holder = UiKit.Rect("Carte de la bêta", panel); N(holder, 286, 418, 296, 463);
                Image shade = Img(holder, null, "Ombre"); shade.color = new Color(0.03f, 0.02f, 0.01f, 0.3f); Local(shade.rectTransform, 7, 11, 296, 463);
                RawImage card = Raw(holder, "Carte", tex); Stretch(card.rectTransform);
                _noteCard = holder;
            }
            else DebugNotesMissing += " " + rel.Card;

            // le nom deux fois : son ombre d'encre, puis la crème
            string name = "<font=\"Lettrine SDF\">Bêta " + rel.Tab + "</font>";
            for (int k = 0; k < 2; k++)
            {
                TextMeshProUGUI big = Txt(panel, name, 92, k == 0 ? new Color(0f, 0f, 0f, 0.35f) : UiKit.Cream, false, TextAlignmentOptions.Center);
                big.textWrappingMode = TextWrappingModes.NoWrap;
                big.enableAutoSizing = true; big.fontSizeMin = 50; big.fontSizeMax = 92;
                N(big.rectTransform, 286, k == 0 ? 727 : 723, 460, 110);
            }
            int dot = rel.Subtitle.IndexOf('·');
            TextMeshProUGUI date = Txt(panel, dot >= 0 ? rel.Subtitle.Substring(dot + 1).Trim() : rel.Subtitle, 22, UiKit.Cream, false, TextAlignmentOptions.Center, 1);
            date.fontStyle = FontStyles.Italic;
            N(date.rectTransform, 286, 790, 440, 32);
        }

        /// <summary>Une vignette (image, cadre d'encre, étiquette) à x, large de w, et les lignes de sa rubrique, sous la rangée.</summary>
        private void DrawNoteTile(RectTransform panel, ReleaseNotes.Section s, int index, float x, float w)
        {
            var n = new NoteTile { X = x, W = w };
            n.Box = UiKit.Rect("Vignette " + s.Title, panel); N(n.Box, x, NTileY + NTileH * 0.5f, w, NTileH);
            Image hit = n.Box.gameObject.AddComponent<Image>(); hit.color = UiKit.Cream;     // le fond, qui reçoit le clic
            Clickable(hit, () => NotePick(index));
            n.Pic = Raw(n.Box, "Image", null); Local(n.Pic.rectTransform, 0, 0, w - 8f, NTileH - 8f);
            NotePicture(n.Pic, s.Image, w - 8f, NTileH - 8f);
            Image frame = Img(n.Box, "notes_vignette", "Cadre"); Local(frame.rectTransform, 0, 0, w, NTileH);
            if (frame.sprite == null) frame.enabled = false;
            n.Label = Img(n.Box, "notes_etiquette", "Étiquette"); Local(n.Label.rectTransform, 0, NTileH * 0.5f + 16f, w, 46);
            float size = w < 300f ? 17f : 19f;
            n.Name = Txt(n.Label.rectTransform, s.Title, size, UiKit.Ink, true, TextAlignmentOptions.Center, 2);
            n.Name.textWrappingMode = TextWrappingModes.NoWrap;
            float tw = n.Name.Measure(s.Title).x;
            Local(n.Name.rectTransform, 18, -1, tw + 8f, 36);
            Image picto = Img(n.Label.rectTransform, s.Picto, "Picto"); Local(picto.rectTransform, -tw * 0.5f - 4f, -1, 30, 30);
            if (picto.sprite == null) picto.enabled = false; else picto.color = Color.white;
            n.Mark = Img(n.Box, "notes_marque", "Marque"); Local(n.Mark.rectTransform, 0, NTileH * 0.5f + 48f, 30, 18);
            if (n.Mark.sprite == null) n.Mark.color = Color.clear;

            // ses lignes : aérées, chacune sur une seule ligne, en 30 (trois lignes ou moins) ou en 28, un peu moins si l'une est longue
            n.Lines = UiKit.Rect("Lignes " + s.Title, panel); N(n.Lines, NW * 0.5f, NH * 0.5f, NW, NH);
            int count = s.Lines.Length; bool few = count <= 3;
            float step = few ? 66f : Mathf.Min(58f, NLinesH / count), textW = NTextW - 46f, wide = 0f, fs = few ? 30f : 28f;
            var texts = new List<TextMeshProUGUI>();
            foreach (string l in s.Lines)
            {
                TextMeshProUGUI t = Txt(n.Lines, l, fs, UiKit.Ink, false, TextAlignmentOptions.MidlineLeft);
                t.textWrappingMode = TextWrappingModes.NoWrap;
                wide = Mathf.Max(wide, t.Measure(l).x);
                texts.Add(t);
            }
            if (wide > textW - 4f) fs = Mathf.Floor(fs * (textW - 4f) / wide * 2f) * 0.5f;
            if (fs < 20f) { fs = 20f; DebugNotesOverflow = true; }
            DebugNotesMinSize = Mathf.Min(DebugNotesMinSize, fs);
            float y = NLinesY + step * 0.5f + (NLinesH - step * count) * 0.25f;
            for (int i = 0; i < count; i++)
            {
                texts[i].fontSize = fs;
                N(texts[i].rectTransform, NTextX + 46f + textW * 0.5f, y, textW, step);
                Image dot = Img(n.Lines, "notes_puce", "Puce"); N(dot.rectTransform, NTextX + 16f, y, dot.sprite != null ? 22f : 10f, dot.sprite != null ? 22f : 10f);
                if (dot.sprite == null) dot.color = UiKit.Red;
                Row(index, i * 0.06f, dot, texts[i]);
                if (i < count - 1)
                {
                    Image line = Img(n.Lines, "notes_trait", "Trait"); N(line.rectTransform, NTextX + 46f + textW * 0.5f, y + step * 0.5f, textW, line.sprite != null ? 8f : 1.5f);
                    line.color = line.sprite != null ? new Color(1f, 1f, 1f, 0.28f) : new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.2f);
                }
                DebugNotesLines++;
                y += step;
            }
            _noteTiles.Add(n);
        }

        /// <summary>Toutes les bêtas, en main de cartes sous la feuille (la plus récente à gauche) ; celle qu'on lit est levée, en pleine lumière.</summary>
        private void DrawNoteHand()
        {
            int count = ReleaseNotes.All.Length;
            float step = Mathf.Min(NHandStep, NHandStep * 11f / Mathf.Max(1, count - 1));     // au-delà de douze, les cartes se serrent
            for (int i = 0; i < count; i++)
            {
                bool cur = i == _noteIndex; int idx = i;
                RectTransform box = UiKit.Rect("Bêta " + ReleaseNotes.All[i].Tab, _page);
                float x = NHandX + i * step, turn = -(i - (count - 1) * 0.5f) * 0.69f;
                Place(box, x, cur ? NHandY - NHandUp : NHandY, 92, 144);
                box.localEulerAngles = new Vector3(0f, 0f, turn);
                Image hit = box.gameObject.AddComponent<Image>(); hit.color = new Color(1f, 1f, 1f, 0f);
                Clickable(hit, () => NoteGo(idx));
                RawImage card = Raw(box, "Carte", LocArt.Of(NoteCard(ReleaseNotes.All[i].Card))); Stretch(card.rectTransform);
                Image tag = Img(box, cur ? "notes_etiquette_rouge" : "notes_etiquette", "Numéro"); Local(tag.rectTransform, 0, 34, 84, 32);
                if (tag.sprite == null) tag.color = cur ? UiKit.Red : UiKit.Cream;
                TextMeshProUGUI num = Txt(tag.rectTransform, ReleaseNotes.All[i].Tab, 17, cur ? UiKit.Cream : UiKit.Ink, true, TextAlignmentOptions.Center);
                num.textWrappingMode = TextWrappingModes.NoWrap;
                Local(num.rectTransform, 0, -1, 80, 28);
                _noteTabs.Add((box, card, x, turn, cur));
            }
        }

        /// <summary>À chaque image : la feuille se pose, l'encre s'écrit, les rayons tournent par à-coups, la pupille suit la souris et cligne,
        /// la carte se balance à peine, la vignette et la carte survolées se lèvent. m : la souris, en pixels de l'écran (1920 x 1080).</summary>
        private void TickNotes(Vector2 m, UnityEngine.InputSystem.Keyboard kb)
        {
            if (kb != null)
            {
                if (kb.downArrowKey.wasPressedThisFrame) { NoteGo(_noteIndex + 1); return; }
                if (kb.upArrowKey.wasPressedThisFrame) { NoteGo(_noteIndex - 1); return; }
                if (kb.rightArrowKey.wasPressedThisFrame) NotePick(_noteSec + 1);
                if (kb.leftArrowKey.wasPressedThisFrame) NotePick(_noteSec - 1);
            }
            TickSheet();
            float now = Time.unscaledTime, t = now - _noteAt, k = 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime);
            foreach (var r in _noteRows)
            {
                if (r.sec >= 0 && r.sec != _noteSec) continue;
                float a = Mathf.Clamp01((now - (r.sec < 0 ? _noteAt : _notePickAt) - r.at) / 0.2f);
                foreach (Graphic g in r.g) Fade(g, a);
            }
            Vector2 q = m - new Vector2(NCX - NW * 0.5f, NCY - NH * 0.5f);   // la souris, en pixels du papier
            if (_notePupil != null)
            {
                Vector2 c = new Vector2(286f, 126f), d = q - c;
                Vector2 off = m.x > -900f && d.sqrMagnitude > 1f ? d.normalized * Mathf.Min(6.5f, d.magnitude * 0.02f) : Vector2.zero;
                N(_notePupil, c.x + off.x, c.y + off.y * 0.6f, 52, 52);
                if (now > _noteBlinkAt) { _noteBlinkUntil = now + 0.12f; _noteBlinkAt = now + UnityEngine.Random.Range(4f, 7f); }
                _notePupil.localScale = new Vector3(1f, now < _noteBlinkUntil ? 0.12f : 1f, 1f);
            }
            if (_noteRays != null) _noteRays.localEulerAngles = new Vector3(0f, 0f, Mathf.Floor(now * 8f) * 0.5f % 360f);   // huit crans par seconde, comme un dessin animé
            if (_noteCard != null) _noteCard.localEulerAngles = new Vector3(0f, 0f, 2f + Mathf.Sin(now * 1.1f) * 0.9f);

            int hover = -1;
            for (int i = 0; i < _noteTiles.Count; i++)
            {
                NoteTile n = _noteTiles[i];
                if (Mathf.Abs(q.x - n.X) < n.W * 0.5f && q.y > NTileY - 8f && q.y < NTileY + NTileH + 40f) hover = i;
            }
            if (hover != _noteOver) { _noteOver = hover; if (hover >= 0) NotePick(hover); }   // seulement en entrant : le clavier garde la main sous une souris posée là
            for (int i = 0; i < _noteTiles.Count; i++)
            {
                NoteTile n = _noteTiles[i]; bool on = i == _noteSec;
                Vector2 p = n.Box.anchoredPosition; float home = NH * 0.5f - NTileY - NTileH * 0.5f;
                n.Box.anchoredPosition = new Vector2(p.x, Mathf.Lerp(p.y, home + (on ? 8f : 0f), k));
                if (n.Pic.texture != null) n.Pic.color = Color.Lerp(n.Pic.color, on ? Color.white : new Color(0.79f, 0.76f, 0.71f, 1f), k);
            }
            foreach (var tb in _noteTabs)
            {
                if (tb.rt == null) continue;
                bool over = !tb.cur && Mathf.Abs(m.x - tb.x) < 50f && m.y > NHandY - 72f - (tb.rt.anchoredPosition.y + NHandY);
                float want = tb.cur ? NHandUp : over ? NHandUp * 0.7f : 0f;
                Vector2 p = tb.rt.anchoredPosition;
                tb.rt.anchoredPosition = new Vector2(p.x, Mathf.Lerp(p.y, -NHandY + want, k));
                tb.card.color = Color.Lerp(tb.card.color, tb.cur || over ? Color.white : new Color(0.6f, 0.58f, 0.56f, 1f), k);
            }
            // sous la souris, c'est ButtonFeel qui fait gonfler le bouton ; au repos il respire à peine, pour dire « c'est ici »
            if (_noteOk != null && !(Mathf.Abs(m.x - NOkX) < 145f && Mathf.Abs(m.y - NOkY) < 39f))
            {
                float s = 1f + Mathf.Max(0f, Mathf.Sin(now * 2.2f)) * 0.012f * Mathf.Clamp01(t - 1.5f);
                _noteOk.localScale = new Vector3(s, s, 1f);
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
