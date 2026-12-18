using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Le guide du premier joueur (demande de Loïc du 10 décembre) : Salem, le chat marchand du Carole Hotel, dit dans une bulle
    /// ce qu'il faut faire, une fois par situation. On le coupe à tout moment : « NE PLUS M'AIDER » sur la bulle, ou le réglage
    /// « CONSEILS DE SALEM » (menu Échap en partie, Réglages à l'accueil), qui sait aussi tout faire redire.
    /// Gardé dans PlayerPrefs sur la machine du joueur : « salem_guide » (1 oui, 0 non) et « salem_vus » (les bulles déjà lues).
    /// Jamais pendant un test ou une série de captures (lancés avec un argument « -deck-… »), sauf avec « -deck-guide ».
    /// Les textes : Tips, plus bas. L'écran qui choisit la bulle : CombatScreen.Guide.cs (partie) et TitleMenu (accueil).
    /// </summary>
    public static class SalemGuide
    {
        public const string OnKey = "salem_guide", SeenKey = "salem_vus";
        public const float W = 720f, MinH = 196f;

        private static bool _argsRead, _testOff;
        private static HashSet<string> _seen;

        /// <summary>Vrai pendant un test au clic ou des captures : aucune bulle (elle prendrait des clics et changerait les images).</summary>
        public static bool TestOff
        {
            get
            {
                if (!_argsRead)
                {
                    _argsRead = true;
                    bool deck = false, force = false;
                    foreach (string a in Environment.GetCommandLineArgs())
                    {
                        if (a == "-deck-guide") force = true;
                        else if (a != null && a.StartsWith("-deck-", StringComparison.Ordinal)) deck = true;
                    }
                    _testOff = deck && !force;
                }
                return _testOff;
            }
        }

        /// <summary>Le réglage du joueur (oui par défaut).</summary>
        public static bool Wanted
        {
            get => PlayerPrefs.GetInt(OnKey, 1) == 1;
            set { PlayerPrefs.SetInt(OnKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>Salem parle : le joueur le veut, et ce n'est pas un test.</summary>
        public static bool Enabled => Wanted && !TestOff;

        private static HashSet<string> SeenSet
        {
            get
            {
                if (_seen == null)
                {
                    _seen = new HashSet<string>();
                    foreach (string k in PlayerPrefs.GetString(SeenKey, "").Split(',')) if (!string.IsNullOrEmpty(k)) _seen.Add(k);
                }
                return _seen;
            }
        }

        public static bool Seen(string key) => string.IsNullOrEmpty(key) || SeenSet.Contains(key);

        public static void MarkSeen(string key)
        {
            if (string.IsNullOrEmpty(key) || !SeenSet.Add(key)) return;
            PlayerPrefs.SetString(SeenKey, string.Join(",", SeenSet));
            PlayerPrefs.Save();
        }

        /// <summary>Tout faire redire : Salem reprend depuis le début (et le réglage repasse à oui).</summary>
        public static void Restart()
        {
            SeenSet.Clear();
            PlayerPrefs.SetString(SeenKey, "");
            Wanted = true;
        }

        public static int SeenCount => SeenSet.Count;

        /// <summary>Tests (« -deck-guide ») : garder le réglage et les bulles lues du joueur, pour les lui rendre après la série de captures.</summary>
        public static string DebugSaveState() => PlayerPrefs.GetInt(OnKey, 1) + "|" + PlayerPrefs.GetString(SeenKey, "");

        public static void DebugRestoreState(string s)
        {
            if (string.IsNullOrEmpty(s)) return;
            int bar = s.IndexOf('|');
            PlayerPrefs.SetInt(OnKey, bar > 0 && s.Substring(0, bar) == "0" ? 0 : 1);
            PlayerPrefs.SetString(SeenKey, bar >= 0 ? s.Substring(bar + 1) : "");
            PlayerPrefs.Save();
            _seen = null;
        }

        /// <summary>Tests : appuie sur un bouton de la bulle (« Compris » ou « Ne plus m'aider »), comme un clic.</summary>
        public static bool DebugPress(RectTransform bubble, string button)
        {
            Transform t = bubble != null ? bubble.Find(button) : null;
            Button b = t != null ? t.GetComponent<Button>() : null;
            if (b == null) return false;
            b.onClick.Invoke();
            return true;
        }

        // ------------------------------------------------------------------ ce que dit Salem

        /// <summary>Une bulle : son texte, et où elle se pose sur la toile 1920 x 1080 (x du bord gauche ; y du haut, ou du bas si bottom).</summary>
        public sealed class Tip
        {
            public string key, text;
            public float x, y;
            public bool bottom;
            public float w;          // largeur (0 : W) ; Salem compris
            public bool reader;      // posée dans la bande du Lecteur (combat) : sa phrase attend sous la bulle
            public bool strip;       // une bande basse sur une ligne ou deux (66 de haut), pour les écrans pleins : Salem dépasse au-dessus, à gauche
            public string okLabel;   // le bouton de droite (vide : « COMPRIS ») ; « OUVRIR LE TABLEAU » au tribunal
            public bool catIn;       // bande : Salem assis dedans, en petit (sous la barre du haut, il n'a pas la place de dépasser)

            public Tip At(float nx, float ny, bool nbottom) => new Tip { key = key, text = text, x = nx, y = ny, bottom = nbottom, w = w, reader = false };
        }

        // Places : en combat, la bande libre sous la barre du haut, entre les autres joueurs et les bulles des anges ;
        // sur la carte, le bas de la page de droite ; ailleurs, le bas de l'écran, au-dessus de la ligne du Lecteur.
        private static Tip Fight(string key, string text) => new Tip { key = key, text = text, x = 430f, y = 82f, reader = true };
        private static Tip Map(string key, string text) => new Tip { key = key, text = text, x = 1180f, y = 992f, bottom = true };
        private static Tip Low(string key, string text) => new Tip { key = key, text = text, x = 620f, y = 1000f, bottom = true };

        public static readonly Tip[] Tips =
        {
            new Tip { key = "accueil", x = 1080f, y = 640f, text = "Je suis Salem. Je tiens le bazar du Carole Hotel, et je te guide pour ta première partie. Pour essayer, clique JOUER SEUL : des robots tiennent les autres sièges." },

            // le Bagage : en haut à droite, entre le titre (x 1052) et la liste des joueurs (x 1741), au-dessus des malles (y 295) ;
            // la phrase du bas dit déjà que les autres choisissent en même temps
            new Tip { key = "bagage", x = 1050f, y = 70f, w = 670f, text = "Avant de partir, choisis un bagage : c'est un bonus que tu gardes toute la partie. Lis-les, clique celui qui te plaît." },
            Low("possede", "Psst. Cette partie, c'est toi le possédé. Tu gagnes si la table tombe, ou au combat final, où tu joueras Melchisédech. D'ici là, joue comme les autres et fais-les perdre sans te faire voir. Tout est dans l'ONGLET SOMBRE, en haut à droite."),
            // au possédé seul (demande de Loïc du 11 déc.) : il voit la carte dévoilée, les autres non
            // le possédé, chaque chose à son heure (retour de Loïc du 11 déc. : « Salem n'aide pas assez le traître », la Dîme et les objectifs)
            // les trois yeux de Melchisédech (refonte du possédé, 13 décembre) : plus de sabotages ni de Dîme
            Map("possede_oeil_piege", "Ton Œil qui piège est au bas de la carte : choisis-le, puis une case voisine. Elle devient un piège, et la table voit toujours l'ancienne case. Une fois par étage, et personne ne saura que c'est toi."),
            Map("possede_final_yeux", "Dernier étage. À la Porte, tu joueras Melchisédech contre eux, et les yeux qui lui restent seront dans ta main dès le premier tour."),
            Fight("possede_yeux", "Un œil de Melchisédech peut s'ouvrir. Clique-le dans l'ONGLET SOMBRE, en haut à droite, puis vise. Toute la table verra ce qu'il fait, personne ne saura que c'est toi."),
            Map("possede_sabotage", "Tes sabotages sont au bas de la carte : gâter un événement, lâcher un ange majeur, fausser la Porte. Gratuits, une fois chacun. Choisis-en un, puis une case voisine. Personne ne saura que c'est toi."),
            Map("possede_dime", "Ta Dîme a monté. Elle vient de chaque élection, de chaque Conseil qui ne te surveille pas, et de tes objectifs réussis. Garde-la : au combat final, chaque point rend Melchisédech plus solide."),
            Map("possede_final", "Dernier étage. À la Porte, tu joueras Melchisédech contre eux. Il sera plus fort pour chaque combat où tu es resté caché, pour ta Dîme gardée, et encore plus si on ne t'a jamais démasqué."),
            // {objectif} : remplacé par le nom de l'objectif du combat (CombatScreen.GuidePlace)
            Fight("possede_objectif", "Ton objectif secret de ce combat : {objectif}. Réussis-le sans te trahir, et ta Dîme monte de 1. Il est rappelé dans l'ONGLET SOMBRE, en haut à droite."),
            // dès le deuxième étage (règle de la Révélation). À droite des reliques des autres (cinq, x 533), avant les bulles des anges (x 1208)
            // quatre lignes au plus : à cinq, le bas de la bulle mordait sur la carte du héros (12 déc.) ; le détail du trophée est dans la bulle du bouton
            new Tip { key = "possede_reveler", x = 540f, y = 68f, w = 655f, reader = true, text = "Tu peux te révéler, une seule fois : deux clics sur le bouton rouge. Tu combats la table avec ton deck. Gagne, et tu gagnes tout. Perds, et la table gagne un trophée rare." },
            // le Conseil : une bande sur le titre (l'onglet souligné dit déjà où l'on est), entre la colonne des PV (x 340) et « Conseil n° 1 » (x 1705) ;
            // LA RÈGLE, la ligne « À qui donner… », les cartes et les onglets restent libres (retour du PC, 11 déc.)
            new Tip { key = "possede_piege", x = 345f, y = 84f, w = 1350f, strip = true, catIn = true, text = "Pour 1 Dîme, tu peux piéger un Atout en secret : celui qui le jouera fera mal à toute la table. Une fois par Conseil, et personne ne voit qui l'a piégé." },
            Low("possede_gacher", "Si la table te désigne, tu peux gâcher la récompense en douce pour 1 Dîme : clique ton bouton sombre avant la fin du vote. Ne le fais pas à chaque fois, ça se remarque."),
            Low("possede_gacher_yeux", "Si la table te désigne, tu peux gâcher la récompense en douce : clique ton bouton sombre avant la fin du vote. Ne le fais pas à chaque fois, ça se remarque."),
            Map("possede_carte", "Toi seul vois la carte dévoilée : les cases cachées, la Porte, tout. Les autres ne voient que leur route. Ne le dis jamais : celui qui en sait trop se fait démasquer."),

            Map("election", "On élit un Chef. Lui seul verra les cases autour de la table, et lui seul lira la boule de voyance. Clique le joueur que tu veux. Prends quelqu'un que tu crois honnête."),
            Map("boule_chef", "Te voilà Chef. Clique la boule de voyance : elle te dit à combien de pas est la Porte. Puis annonce un chiffre à la table. Le vrai, de préférence. Mais qui vérifiera ?"),
            Map("boule_autres", "Le Chef regarde dans la boule de voyance. Il va annoncer à combien de pas est la Porte de l'étage. Rien ne l'oblige à dire vrai. Écoute bien, et retiens."),
            Map("carte", "Voici l'étage. Il faut trouver la Porte. À chaque pas, la table vote une direction : clique une case à côté de l'épingle rouge. Parlez-vous d'abord."),
            Map("carte_hotel", "Les cœurs sur la carte, ce sont les Carole Hotel. On y dort, on s'y soigne, et j'y vends. La vie est rare ici : ne passez pas devant sans entrer. Et tu peux dessiner sur la carte, clic maintenu."),
            Map("lieu", "Un lieu sur la route. Lisez ce qui est écrit, discutez à voix haute, puis clique ton choix."),

            Fight("combat_cartes", "Tes cartes sont en bas. Le chiffre dans leur coin est leur prix en énergie ; ton énergie est dans le soleil. Clique une carte, puis l'ange à frapper."),
            Fight("combat_anges", "Au-dessus des anges : le coup qu'ils préparent. Ils frappent toute la table. Joue de l'Armure pour encaisser ; elle ne tient qu'un tour."),
            Fight("combat_fin", "Plus d'énergie, ou plus rien à jouer ? Clique FIN DU TOUR, à droite. Quand tout le monde a fini, les anges frappent, puis tu pioches une main neuve."),
            Fight("combat_mots", "Un mot en gras, une pastille, un ange t'échappe ? Laisse ta souris dessus : c'est expliqué. Tout le jeu se feuillette avec Échap, puis COLLECTION."),
            new Tip { key = "melchisedech", x = 600f, y = 82f, reader = true, text = "Te voilà Melchisédech. Tes cartes sont en bas : pose-les sur les héros, face cachée si tu veux les surprendre. Fais-les tous tomber." }, // à droite de TES BONUS (x 583)

            // les paquets et le souvenir : l'écran est plein (ruban VICTOIRE, bilan des héros, cartes, PRENDRE). Une bande basse, sous les
            // boutons PRENDRE (y 935), à gauche de PASSER (x 1500) et au-dessus de la ligne du Lecteur (y 1012) : plus rien n'est couvert.
            new Tip { key = "paquets", x = 60f, y = 1010f, bottom = true, w = 1410f, strip = true, text = "Bien joué. Choisis un paquet : ses cartes entrent dans ton deck. Reprends le style marqué « ton style » : c'est ainsi qu'un deck devient fort." },
            new Tip { key = "souvenir", x = 60f, y = 1010f, bottom = true, w = 1410f, strip = true, text = "Une carte à gagner. Prends celle qui va avec tes cartes, ou ne prends rien : un deck trop gros pioche moins souvent ses bonnes cartes." },
            // un événement du livre : sur l'image de la page de gauche (décor) ; les choix de la page de droite restent libres. Les Backrooms : CombatScreen.GuidePlace
            new Tip { key = "evenement", x = 60f, y = 300f, text = "Un événement. Lisez-le à voix haute, discutez, puis chacun clique son choix. Ils paient fort quand la table vote bien. Le possédé vote aussi, pense-y." },
            // le hall : sur le couloir et le mur (décor), entre la colonne des PV, la carte de la Taupe (x 1005) et ta carte (y 455)
            new Tip { key = "hotel", x = 280f, y = 220f, text = "Bienvenue au Carole Hotel. On t'a soigné en entrant. La Taupe améliore une de tes cartes, c'est offert. Moi, je vends : clique LE BAZAR DE SALEM. Pour repartir, la flèche rouge en bas à droite." },
            // le Manchot vu du hall : même place que la bulle d'accueil (le couloir), la machine est contre le mur à droite de Salem (x 1715 à 1914)
            new Tip { key = "manchot_hall", x = 280f, y = 220f, text = "Contre le mur, à droite de Salem : le Manchot, la machine à sous de la Taupe. Clique-le pour parier tes pièces. Il rend un peu moins qu'il ne prend." },
            // la porte 145 vue du hall : à droite du couloir, sur le mur (le portrait, l'applique, le haut du tableau des clés) ; la porte, la tête du Diable
            // et sa bulle (x 126 à 624) restent libres, ta carte (y 455) et celle de la Taupe (y 359, sous la bulle) aussi
            new Tip { key = "diable_hall", x = 690f, y = 196f, text = "Cette porte-là, la 145, n'existe pas d'habitude. Le Diable y vend la place du possédé, contre une grosse somme. Tes pièces ne regardent que toi : personne ne voit ta bourse." },
            // devant la machine : en haut, sur le ruban LE MANCHOT et l'auréole (décor) ; le tableau des gains, le bras, la feuille et les boutons restent libres
            new Tip { key = "manchot", x = 600f, y = 64f, text = "Dix pièces le tirage, cinq tirages par passage. Serre-lui la main, c'est le levier, ou clique TIRER LE BRAS. Trois yeux : la cagnotte. Trois lézards : il mord." },
            Low("bazar", "Mon bazar. Des cartes, des mentions à coller sur tes cartes, des fioles, une nuit de plus. Tes pièces sont comptées en haut à gauche. Tout a un prix. Échap pour revenir au hall."),
            // l'épreuve : la page de droite, vide, à droite des cartes (x 1165)
            new Tip { key = "epreuve", x = 1170f, y = 300f, text = "Une épreuve. On y gagne des bons pour interroger la Taupe sur le possédé. La règle change à chaque fois : lis-la avant de cliquer." },
            // la Veillée : en haut à droite, sur la lune (décor) et la fin de la phrase d'aide ; « Nuit 1 » (x 1090), le carnet (y 268) et les fiches du bas libres
            new Tip { key = "veillee", x = 1180f, y = 70f, w = 720f, text = "La Veillée : la Taupe répond en secret, dans ton carnet. Une piste peut mentir." },
            // les dépositions : la page de droite est vide au-dessus du banc (cartes jusqu'à x 1165, banc à y 555)
            // le tribunal, avant tout le reste (demande de Loïc du 13 déc.) : Salem montre le tableau d'enquête (un trait d'encre vers son icône,
            // dans la barre du haut) et le bouton de la bulle l'ouvre. Même place que les dépositions, la page de droite vide au-dessus du banc.
            new Tip { key = "tribunal_tableau", x = 1170f, y = 300f, okLabel = "OUVRIR LE TABLEAU", text = "C'est le tribunal. Ouvre ton tableau d'enquête, là-haut : tes fiches de la Taupe, les procès-verbaux, tes soupçons. À toi de voir si tu montres une fiche à quelqu'un, ou si tu la gardes." },
            new Tip { key = "depositions", x = 1170f, y = 300f, text = "Le tribunal commence. Chacun peut poser devant la table une fiche de la Taupe, vraie ou fausse, ou ne rien poser. Elles seront toutes retournées en même temps." },
            // le vote : en haut, sur le titre et la phrase d'aide (elle dit la même chose), au-dessus du compte des bulletins (y 280) ;
            // les cartes des héros (y 400 à 720), la fiche blanche et les fiches du bas (y 805) restent libres. Deux lignes : la bulle est large (x 540 à 1400, la pendule à x 1497).
            new Tip { key = "tribunal", x = 540f, y = 70f, w = 860f, text = "Le vote du tribunal. Clique la carte de celui que tu crois possédé, ou glisse la fiche blanche. Un tribunal à la fin de chaque étage, après la Porte." },
            new Tip { key = "conseil", x = 345f, y = 84f, w = 1350f, strip = true, catIn = true, text = "Le Conseil. On regarde ce que chacun a fait, on élit un Chef, on donne les Atouts par vote. Suis les étapes une à une, et vote en cliquant." },
        };

        public static Tip Get(string key)
        {
            foreach (Tip t in Tips) if (t.key == key) return t;
            return null;
        }

        // ------------------------------------------------------------------ la bulle

        /// <summary>
        /// Pose la bulle de Salem dans « parent » (une couche qui couvre la toile, enfants ancrés en haut à gauche) et rend sa racine.
        /// Le chat est assis à gauche, la feuille de papier à droite : « SALEM », le texte, « NE PLUS M'AIDER » et « COMPRIS ».
        /// </summary>
        public static RectTransform Build(Transform parent, GreyboxArt art, Tip tip, Action onOk, Action onOff, out float height)
        {
            if (tip.strip) return BuildStrip(parent, art, tip, onOk, onOff, out height);
            RectTransform root = UiKit.Rect("Bulle de Salem", parent);
            root.anchorMin = root.anchorMax = new Vector2(0f, 1f);
            root.pivot = new Vector2(0f, 1f);

            float bw = tip.w > 0f ? tip.w : W;
            const float paperX = 74f, pad = 22f, textX = paperX + 64f;
            float textW = bw - textX - pad;
            TextMeshProUGUI body = Label(root, art, tip.text ?? "", 21f, UiKit.Ink, false, TextAlignmentOptions.TopLeft);
            body.textWrappingMode = TextWrappingModes.Normal;
            body.lineSpacing = 4f;
            float th = body.GetPreferredValues(tip.text ?? "", textW, 0f).y;
            float h = Mathf.Max(MinH, 16f + 28f + 8f + th + 14f + 50f + 16f);
            height = h;
            root.sizeDelta = new Vector2(bw, h);

            Image shadow = Box(root, "Ombre", new Color(0f, 0f, 0f, 0.22f)); TL(shadow.rectTransform, paperX + 6f, 6f, bw - paperX, h);
            Image ink = Box(root, "Bord", UiKit.Ink); TL(ink.rectTransform, paperX, 0f, bw - paperX, h);
            ink.raycastTarget = true; // un clic sur la bulle ne traverse pas vers l'écran dessous
            Image paper = Box(root, "Papier", UiKit.Cream); TL(paper.rectTransform, paperX + 3f, 3f, bw - paperX - 6f, h - 6f);
            Image stripe = Box(root, "Liseré", UiKit.Red); TL(stripe.rectTransform, paperX + 3f, 3f, 8f, h - 6f);

            TextMeshProUGUI name = Label(root, art, "SALEM", 20f, UiKit.Red, true, TextAlignmentOptions.MidlineLeft);
            name.characterSpacing = 6f;
            TL(name.rectTransform, textX, 14f, 200f, 28f);
            TextMeshProUGUI role = Label(root, art, "le chat du Carole Hotel", 16f, UiKit.Muted, false, TextAlignmentOptions.MidlineRight);
            TL(role.rectTransform, bw - pad - 260f, 14f, 260f, 28f);
            Image rule = Box(root, "Filet", UiKit.Ink); TL(rule.rectTransform, textX, 44f, textW, 2f);
            body.transform.SetAsLastSibling();
            TL(body.rectTransform, textX, 52f, textW, th + 4f);

            // en bas : couper le guide (à gauche, discret), et « compris » (à droite)
            float by = h - 16f - 50f;
            string okText = string.IsNullOrEmpty(tip.okLabel) ? "COMPRIS" : tip.okLabel;
            float okW = Mathf.Max(170f, 40f + okText.Length * 13f);
            if (onOff != null)
            {
                Image off = Box(root, "Ne plus m'aider", new Color(0f, 0f, 0f, 0f));
                // bulle étroite : le bouton s'arrête avant « COMPRIS »
                TL(off.rectTransform, textX - 6f, by, Mathf.Min(230f, bw - pad - okW - (textX - 6f) - 6f), 50f);
                TextMeshProUGUI offT = Label(off.transform, art, "<u>NE PLUS M'AIDER</u>", 15f, UiKit.Muted, true, TextAlignmentOptions.MidlineLeft);
                offT.characterSpacing = 3f; UiKit.Stretch(offT.rectTransform); offT.margin = new Vector4(6f, 0f, 0f, 0f);
                Click(off, onOff);
            }

            Sprite kit = art != null ? art.Ui("bouton_jaune") : null;
            Image ok = Box(root, "Compris", kit != null ? Color.white : UiKit.Ochre);
            ok.sprite = kit;
            if (kit == null) UiKit.InkOutline(ok.gameObject, 3f);
            TL(ok.rectTransform, bw - pad - okW, by, okW, 50f);
            TextMeshProUGUI okT = Label(ok.transform, art, okText, 18f, UiKit.Ink, true, TextAlignmentOptions.Center);
            okT.characterSpacing = 3f; UiKit.Stretch(okT.rectTransform);
            if (kit != null) okT.margin = new Vector4(8f, 0f, 14f, 8f); // les boutons du kit portent leur ombre en bas à droite
            Click(ok, onOk);

            // Salem, assis sur le bord gauche de la feuille (le jouet du bazar : 140 x 224, la queue pend à droite)
            Sprite cat = art != null ? art.Ui("jouet_salem") : null;
            Image salem = Box(root, "Salem", cat != null ? Color.white : UiKit.Ink);
            salem.sprite = cat;
            TL(salem.rectTransform, 0f, h - 182f - 6f, cat != null ? 114f : 70f, cat != null ? 182f : 90f);
            CatParts(salem, art);
            return root;
        }

        public const float StripH = 66f;

        /// <summary>
        /// La bande basse : même papier, sur 66 de haut. « SALEM », le texte sur une ou deux lignes, « NE PLUS M'AIDER » et « COMPRIS »
        /// à droite ; le chat, plus petit, dépasse au-dessus du bord gauche. Pour les écrans où une bulle entière couvrirait quelque chose.
        /// </summary>
        private static RectTransform BuildStrip(Transform parent, GreyboxArt art, Tip tip, Action onOk, Action onOff, out float height)
        {
            RectTransform root = UiKit.Rect("Bulle de Salem", parent);
            root.anchorMin = root.anchorMax = new Vector2(0f, 1f);
            root.pivot = new Vector2(0f, 1f);
            float bw = tip.w > 0f ? tip.w : 1400f;
            const float h = StripH;
            float paperX = tip.catIn ? 0f : 58f;
            height = h;
            root.sizeDelta = new Vector2(bw, h);

            Image shadow = Box(root, "Ombre", new Color(0f, 0f, 0f, 0.22f)); TL(shadow.rectTransform, paperX + 6f, 6f, bw - paperX, h);
            Image ink = Box(root, "Bord", UiKit.Ink); TL(ink.rectTransform, paperX, 0f, bw - paperX, h);
            ink.raycastTarget = true; // un clic sur la bande ne traverse pas vers l'écran dessous
            Image paper = Box(root, "Papier", UiKit.Cream); TL(paper.rectTransform, paperX + 3f, 3f, bw - paperX - 6f, h - 6f);
            Image stripe = Box(root, "Liseré", UiKit.Red); TL(stripe.rectTransform, paperX + 3f, 3f, 8f, h - 6f);

            float nameX = paperX + (tip.catIn ? 70f : 30f), textX = nameX + 96f;
            TextMeshProUGUI name = Label(root, art, "SALEM", 18f, UiKit.Red, true, TextAlignmentOptions.MidlineLeft);
            name.characterSpacing = 5f;
            TL(name.rectTransform, nameX, 0f, 92f, h);

            float okX = bw - 14f - 150f, right = okX;
            if (onOff != null)
            {
                right = okX - 8f - 176f;
                Image off = Box(root, "Ne plus m'aider", new Color(0f, 0f, 0f, 0f));
                TL(off.rectTransform, right, 10f, 176f, 46f);
                TextMeshProUGUI offT = Label(off.transform, art, "<u>NE PLUS M'AIDER</u>", 14f, UiKit.Muted, true, TextAlignmentOptions.Center);
                offT.characterSpacing = 2f; UiKit.Stretch(offT.rectTransform);
                Click(off, onOff);
            }
            Sprite kit = art != null ? art.Ui("bouton_jaune") : null;
            Image ok = Box(root, "Compris", kit != null ? Color.white : UiKit.Ochre);
            ok.sprite = kit;
            if (kit == null) UiKit.InkOutline(ok.gameObject, 3f);
            TL(ok.rectTransform, okX, 10f, 150f, 46f);
            TextMeshProUGUI okT = Label(ok.transform, art, "COMPRIS", 17f, UiKit.Ink, true, TextAlignmentOptions.Center);
            okT.characterSpacing = 3f; UiKit.Stretch(okT.rectTransform);
            if (kit != null) okT.margin = new Vector4(8f, 0f, 14f, 8f);
            Click(ok, onOk);

            // le texte : deux lignes au plus, il rapetisse un peu plutôt que de déborder
            TextMeshProUGUI body = Label(root, art, tip.text ?? "", 18f, UiKit.Ink, false, TextAlignmentOptions.MidlineLeft);
            body.textWrappingMode = TextWrappingModes.Normal;
            body.overflowMode = TextOverflowModes.Truncate;
            body.enableAutoSizing = true; body.fontSizeMin = 13f; body.fontSizeMax = 18f;
            TL(body.rectTransform, textX, 6f, right - 14f - textX, h - 12f);

            // Salem, assis sur le coin gauche de la bande : il dépasse au-dessus (70 x 112) ; ou dedans, en petit (36 x 58), après le liseré
            Sprite cat = art != null ? art.Ui("jouet_salem") : null;
            Image salem = Box(root, "Salem", cat != null ? Color.white : UiKit.Ink);
            salem.sprite = cat;
            if (tip.catIn) TL(salem.rectTransform, paperX + 20f, 4f, cat != null ? 36f : 30f, cat != null ? 58f : 40f);
            else TL(salem.rectTransform, 0f, h - 112f - 4f, cat != null ? 70f : 44f, cat != null ? 112f : 56f);
            CatParts(salem, art);
            return root;
        }

        /// <summary>Le chat de la bulle, pour le faire respirer.</summary>
        public static RectTransform CatOf(RectTransform bubble) => bubble != null ? bubble.Find("Salem") as RectTransform : null;

        // ---------- Salem animé (Loïc, 10 décembre, 21 h 02 : « anime le chat dans l'info bulle ») ----------
        // Le même dessin que le jouet du bazar, en pièces posées sur la même toile de 140 x 224 (Docs/maquette-vfx/salemkit.js,
        // Resources/Ui/salem_*.png) : la queue, le corps et sa cravate, puis la tête (oreilles, crâne, yeux ouverts / mi-clos / fermés,
        // bouche ouverte). Chaque pièce tourne autour de son point d'attache. Sans ces images, le jouet d'une seule pièce reste.
        private const float CatW = 140f, CatH = 224f;

        /// <summary>Pour les tests : vrai si le chat de la bulle est fait de pièces animées.</summary>
        public static bool CatAnimated(RectTransform bubble) { RectTransform c = CatOf(bubble); return c != null && c.Find("Queue") != null; }

        private static void CatParts(Image salem, GreyboxArt art)
        {
            if (art == null || art.Ui("salem_corps") == null || art.Ui("salem_tete") == null || art.Ui("salem_yeux_0") == null) return;
            salem.sprite = null; salem.color = new Color(0f, 0f, 0f, 0f);
            CatPart(salem.transform, art, "salem_queue", "Queue", 84f, 112f);
            CatPart(salem.transform, art, "salem_corps", "Corps", 50f, 64f);
            RectTransform head = UiKit.Rect("Tête", salem.transform);
            CatFill(head, 50f, 64f);
            CatPart(head, art, "salem_oreille_g", "Oreille g", 30f, 38f);
            CatPart(head, art, "salem_oreille_d", "Oreille d", 70f, 38f);
            CatPart(head, art, "salem_tete", "Crâne", 50f, 64f);
            for (int i = 0; i < 3; i++) CatPart(head, art, "salem_yeux_" + i, "Yeux " + i, 50f, 64f).enabled = i == 0;
            CatPart(head, art, "salem_bouche", "Bouche", 50f, 64f).enabled = false;
        }

        private static Image CatPart(Transform parent, GreyboxArt art, string sprite, string name, float px, float py)
        {
            Image im = Box(parent, name, Color.white);
            im.sprite = art.Ui(sprite);
            if (im.sprite == null) im.enabled = false;
            CatFill(im.rectTransform, px, py);
            return im;
        }

        /// <summary>La pièce couvre toute la toile du chat ; son pivot est son point d'attache (en pixels de la toile, y vers le bas).</summary>
        private static void CatFill(RectTransform rt, float px, float py)
        {
            rt.pivot = new Vector2(px / CatW, 1f - py / CatH);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.anchoredPosition = Vector2.zero; rt.sizeDelta = Vector2.zero;
        }

        /// <summary>
        /// Une image du chat : la queue ondule et, de temps en temps, fouette ; il penche la tête pour dire bonjour quand la bulle arrive,
        /// parle (la bouche s'ouvre et se ferme) pendant qu'on commence à lire, cligne des yeux, et une oreille frémit. since : l'arrivée de la bulle.
        /// </summary>
        public static void AnimateCat(RectTransform cat, float now, float since)
        {
            if (cat == null) return;
            Transform tail = cat.Find("Queue"), head = cat.Find("Tête");
            if (tail == null || head == null) return;
            float t = Mathf.Max(0f, now - since);
            // Assez grand pour se voir à la taille de la bulle (PC, 10 déc. au soir : « l'animation se voit à peine »).
            // la queue : un balancement ample, et un coup de fouet toutes les 4,2 s
            float fp = Mathf.Repeat(now + 2.1f, 4.2f);
            float flick = fp < 0.8f ? Mathf.Sin(fp / 0.8f * Mathf.PI * 2f) * 30f * (1f - fp / 0.8f) : 0f;
            float swing = 16f * Mathf.Sin(now * 1.8f) + flick;
            // vers la droite (angle positif), la queue s'approcherait du texte : moitié moins loin que vers le bas
            tail.localEulerAngles = new Vector3(0f, 0f, swing > 0f ? swing * 0.5f : swing);
            // la tête : penchée pour dire bonjour en arrivant, un balancement, et toutes les 5,5 s il penche la tête, curieux, une seconde
            float hello = t < 1.1f ? Mathf.Sin(t / 1.1f * Mathf.PI) * 16f : 0f;
            float cp = Mathf.Repeat(now + 0.4f, 5.5f);
            float curious = t > 2f && cp < 1.2f ? Mathf.Sin(cp / 1.2f * Mathf.PI) * 14f : 0f;
            head.localEulerAngles = new Vector3(0f, 0f, hello + curious + 4.5f * Mathf.Sin(now * 1.1f + 0.6f));
            // les oreilles frémissent, chacune à son rythme
            Transform earR = head.Find("Oreille d"), earL = head.Find("Oreille g");
            float ep = Mathf.Repeat(now + 1.3f, 3.1f), eq = Mathf.Repeat(now + 0.2f, 5.3f);
            if (earR != null) earR.localEulerAngles = new Vector3(0f, 0f, ep < 0.24f ? -32f * Mathf.Sin(ep / 0.24f * Mathf.PI) : 0f);
            if (earL != null) earL.localEulerAngles = new Vector3(0f, 0f, eq < 0.24f ? 28f * Mathf.Sin(eq / 0.24f * Mathf.PI) : 0f);
            // il parle les deux premières secondes, puis lâche un petit miaou toutes les 6,5 s
            float mp = Mathf.Repeat(now + 3f, 6.5f);
            bool talk = (t > 0.15f && t < 2f && Mathf.Sin((t - 0.15f) * 21f) > -0.2f) || (t > 2.5f && mp < 0.4f);
            Transform mouth = head.Find("Bouche");
            if (mouth != null) { Image m = mouth.GetComponent<Image>(); if (m != null && m.sprite != null) m.enabled = talk; }
            // les yeux : un clignement toutes les 2,9 s (un double clignement une fois sur trois)
            float bp = Mathf.Repeat(now, 2.9f);
            bool twice = Mathf.FloorToInt(now / 2.9f) % 3 == 1;
            int frame = bp < 0.06f ? 1 : bp < 0.18f ? 2 : bp < 0.24f ? 1 : twice && bp > 0.36f && bp < 0.48f ? 2 : 0;
            for (int i = 0; i < 3; i++)
            {
                Transform e = head.Find("Yeux " + i);
                if (e == null) continue;
                Image im = e.GetComponent<Image>();
                if (im != null && im.sprite != null) im.enabled = i == frame;
            }
        }

        private static Image Box(Transform parent, string name, Color c)
        {
            RectTransform rt = UiKit.Rect(name, parent);
            var im = rt.gameObject.AddComponent<Image>();
            im.color = c;
            im.raycastTarget = false;
            return im;
        }

        private static TextMeshProUGUI Label(Transform parent, GreyboxArt art, string s, float size, Color c, bool bold, TextAlignmentOptions align)
        {
            TextMeshProUGUI t = UiKit.Text(parent, s, size, c);
            if (art != null)
            {
                TMP_FontAsset f = bold ? (art.fontBold != null ? art.fontBold : art.font) : art.font;
                if (f != null) t.font = f;
            }
            if (bold && (art == null || art.fontBold == null)) t.fontStyle = FontStyles.Bold;
            t.alignment = align;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            return t;
        }

        private static void Click(Image im, Action a)
        {
            im.raycastTarget = true;
            var b = im.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { Sfx.Varied("clic", 0.6f, 0.05f); a?.Invoke(); });
        }

        private static void TL(RectTransform r, float x, float y, float w, float h)
        {
            r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
            r.pivot = new Vector2(0f, 1f);
            r.sizeDelta = new Vector2(w, h);
            r.anchoredPosition = new Vector2(x, -y);
        }

        /// <summary>Place la bulle d'après sa fiche (haut ou bas donné), sans sortir de la toile.</summary>
        public static void Place(RectTransform bubble, Tip tip, float height, float stageW = 1920f, float stageH = 1080f)
        {
            float x = Mathf.Clamp(tip.x, 8f, stageW - (tip.w > 0f ? tip.w : W) - 14f);
            float y = tip.bottom ? tip.y - height : tip.y;
            y = Mathf.Clamp(y, 70f, stageH - height - 64f);
            bubble.anchoredPosition = new Vector2(x, -y);
        }
    }
}
