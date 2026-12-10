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

        // ------------------------------------------------------------------ ce que dit Salem

        /// <summary>Une bulle : son texte, et où elle se pose sur la toile 1920 x 1080 (x du bord gauche ; y du haut, ou du bas si bottom).</summary>
        public sealed class Tip
        {
            public string key, text;
            public float x, y;
            public bool bottom;
        }

        // Places : en combat, la bande libre sous la barre du haut, entre les autres joueurs et les bulles des anges ;
        // sur la carte, le bas de la page de droite ; ailleurs, le bas de l'écran, au-dessus de la ligne du Lecteur.
        private static Tip Fight(string key, string text) => new Tip { key = key, text = text, x = 430f, y = 82f };
        private static Tip Map(string key, string text) => new Tip { key = key, text = text, x = 1180f, y = 992f, bottom = true };
        private static Tip Low(string key, string text) => new Tip { key = key, text = text, x = 620f, y = 1000f, bottom = true };

        public static readonly Tip[] Tips =
        {
            new Tip { key = "accueil", x = 1080f, y = 640f, text = "Je suis Salem. Je tiens le bazar du Carole Hotel, et je te guide pour ta première partie. Pour essayer, clique JOUER SEUL : des robots tiennent les autres sièges." },

            Low("bagage", "Avant de partir, choisis un bagage : c'est un bonus que tu gardes toute la partie. Lis-les, clique celui qui te plaît. Les autres choisissent en même temps."),
            Low("possede", "Psst. Cette partie, c'est toi le possédé. Joue comme les autres, aide juste assez pour qu'on te croie, et fais perdre la table sans te faire voir. Je ne dirai rien."),

            Map("election", "On élit un Chef. Lui seul verra les cases autour de la table, et lui seul lira la boule de voyance. Clique le joueur que tu veux. Prends quelqu'un que tu crois honnête."),
            Map("boule_chef", "Te voilà Chef. Clique la boule de voyance : elle te dit à combien de pas est la Porte. Puis annonce un chiffre à la table. Le vrai, de préférence. Mais qui vérifiera ?"),
            Map("boule_autres", "Le Chef regarde dans la boule de voyance. Il va annoncer à combien de pas est la Porte de l'étage. Rien ne l'oblige à dire vrai. Écoute bien, et retiens."),
            Map("carte", "Voici l'étage. Il faut trouver la Porte avant que la Nuit tombe. À chaque pas, la table vote une direction : clique une case à côté de l'épingle rouge. Parlez-vous d'abord."),
            Map("carte_hotel", "Les cœurs sur la carte, ce sont les Carole Hotel. On y dort, on s'y soigne, et j'y vends. La vie est rare ici : ne passez pas devant sans entrer. Et tu peux dessiner sur la carte, clic maintenu."),
            Map("lieu", "Un lieu sur la route. Lisez ce qui est écrit, discutez à voix haute, puis clique ton choix."),

            Fight("combat_cartes", "Tes cartes sont en bas. Le chiffre dans leur coin est leur prix en énergie ; ton énergie est dans le soleil. Clique une carte, puis l'ange à frapper."),
            Fight("combat_anges", "Au-dessus des anges : le coup qu'ils préparent. Ils frappent toute la table. Joue de l'Armure pour encaisser ; elle ne tient qu'un tour."),
            Fight("combat_fin", "Plus d'énergie, ou plus rien à jouer ? Clique FIN DU TOUR, à droite. Quand tout le monde a fini, les anges frappent, puis tu pioches une main neuve."),
            Fight("combat_mots", "Un mot en gras, une pastille, un ange t'échappe ? Laisse ta souris dessus : c'est expliqué. Tout le jeu se feuillette avec Échap, puis COLLECTION."),
            Fight("melchisedech", "Te voilà Melchisédech. Tes cartes sont en bas : pose-les sur les héros, face cachée si tu veux les surprendre. Fais-les tous tomber."),

            Low("paquets", "Bien joué. Choisis un paquet : ses cartes entrent dans ton deck, et tes cartes de base en sortent. Reprends toujours le même style, celui marqué « ton style » : c'est comme ça qu'un deck devient fort."),
            Low("souvenir", "Une carte à gagner. Prends celle qui va avec les cartes que tu as déjà, ou ne prends rien : un deck trop gros pioche moins souvent ses bonnes cartes."),
            Low("evenement", "Un événement. Lisez-le à voix haute, discutez, puis chacun clique son choix. Ils paient fort quand la table vote bien. Le possédé vote aussi, pense-y."),
            Low("hotel", "Bienvenue au Carole Hotel. On t'a soigné en entrant. La Taupe améliore une de tes cartes, c'est offert. Moi, je vends : clique LE BAZAR DE SALEM. Pour repartir, la flèche rouge en bas à droite."),
            Low("bazar", "Mon bazar. Des cartes, des mentions à coller sur tes cartes, des fioles, une nuit de plus. Tes pièces sont comptées en haut à gauche. Tout a un prix. Échap pour revenir au hall."),
            Low("epreuve", "Une épreuve. On y gagne des bons pour interroger la Taupe sur le possédé. La règle change à chaque fois : lis-la avant de cliquer."),
            Low("veillee", "La Veillée. Chacun interroge la Taupe en secret, et ses réponses sont des pistes sur le possédé. Elles vont dans ton carnet. Attention : la nuit, une piste peut mentir."),
            Low("depositions", "Le tribunal commence. Chacun peut poser devant la table une fiche de la Taupe, vraie ou fausse, ou ne rien poser. Elles seront toutes retournées en même temps."),
            Low("tribunal", "Le vote du tribunal. Désignez celui que vous croyez possédé : clique son nom. Parlez-vous avant, regardez les procès-verbaux. Un seul tribunal par partie."),
            Low("conseil", "Le Conseil. On regarde ce que chacun a fait, on élit un Chef, on donne les Atouts par vote. Suis les étapes une à une, et vote en cliquant."),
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
            RectTransform root = UiKit.Rect("Bulle de Salem", parent);
            root.anchorMin = root.anchorMax = new Vector2(0f, 1f);
            root.pivot = new Vector2(0f, 1f);

            const float paperX = 74f, pad = 22f, textX = paperX + 64f;
            float textW = W - textX - pad;
            TextMeshProUGUI body = Label(root, art, tip.text ?? "", 21f, UiKit.Ink, false, TextAlignmentOptions.TopLeft);
            body.textWrappingMode = TextWrappingModes.Normal;
            body.lineSpacing = 4f;
            float th = body.GetPreferredValues(tip.text ?? "", textW, 0f).y;
            float h = Mathf.Max(MinH, 16f + 28f + 8f + th + 14f + 50f + 16f);
            height = h;
            root.sizeDelta = new Vector2(W, h);

            Image shadow = Box(root, "Ombre", new Color(0f, 0f, 0f, 0.22f)); TL(shadow.rectTransform, paperX + 6f, 6f, W - paperX, h);
            Image ink = Box(root, "Bord", UiKit.Ink); TL(ink.rectTransform, paperX, 0f, W - paperX, h);
            ink.raycastTarget = true; // un clic sur la bulle ne traverse pas vers l'écran dessous
            Image paper = Box(root, "Papier", UiKit.Cream); TL(paper.rectTransform, paperX + 3f, 3f, W - paperX - 6f, h - 6f);
            Image stripe = Box(root, "Liseré", UiKit.Red); TL(stripe.rectTransform, paperX + 3f, 3f, 8f, h - 6f);

            TextMeshProUGUI name = Label(root, art, "SALEM", 20f, UiKit.Red, true, TextAlignmentOptions.MidlineLeft);
            name.characterSpacing = 6f;
            TL(name.rectTransform, textX, 14f, 200f, 28f);
            TextMeshProUGUI role = Label(root, art, "le chat du Carole Hotel", 16f, UiKit.Muted, false, TextAlignmentOptions.MidlineRight);
            TL(role.rectTransform, W - pad - 260f, 14f, 260f, 28f);
            Image rule = Box(root, "Filet", UiKit.Ink); TL(rule.rectTransform, textX, 44f, textW, 2f);
            body.transform.SetAsLastSibling();
            TL(body.rectTransform, textX, 52f, textW, th + 4f);

            // en bas : couper le guide (à gauche, discret), et « compris » (à droite)
            float by = h - 16f - 50f;
            if (onOff != null)
            {
                Image off = Box(root, "Ne plus m'aider", new Color(0f, 0f, 0f, 0f));
                TL(off.rectTransform, textX - 6f, by, 230f, 50f);
                TextMeshProUGUI offT = Label(off.transform, art, "<u>NE PLUS M'AIDER</u>", 15f, UiKit.Muted, true, TextAlignmentOptions.MidlineLeft);
                offT.characterSpacing = 3f; UiKit.Stretch(offT.rectTransform); offT.margin = new Vector4(6f, 0f, 0f, 0f);
                Click(off, onOff);
            }

            Sprite kit = art != null ? art.Ui("bouton_jaune") : null;
            Image ok = Box(root, "Compris", kit != null ? Color.white : UiKit.Ochre);
            ok.sprite = kit;
            if (kit == null) UiKit.InkOutline(ok.gameObject, 3f);
            TL(ok.rectTransform, W - pad - 170f, by, 170f, 50f);
            TextMeshProUGUI okT = Label(ok.transform, art, "COMPRIS", 18f, UiKit.Ink, true, TextAlignmentOptions.Center);
            okT.characterSpacing = 3f; UiKit.Stretch(okT.rectTransform);
            if (kit != null) okT.margin = new Vector4(8f, 0f, 14f, 8f); // les boutons du kit portent leur ombre en bas à droite
            Click(ok, onOk);

            // Salem, assis sur le bord gauche de la feuille (le jouet du bazar : 140 x 224, la queue pend à droite)
            Sprite cat = art != null ? art.Ui("jouet_salem") : null;
            Image salem = Box(root, "Salem", cat != null ? Color.white : UiKit.Ink);
            salem.sprite = cat;
            TL(salem.rectTransform, 0f, h - 182f - 6f, cat != null ? 114f : 70f, cat != null ? 182f : 90f);
            return root;
        }

        /// <summary>Le chat de la bulle, pour le faire respirer.</summary>
        public static RectTransform CatOf(RectTransform bubble) => bubble != null ? bubble.Find("Salem") as RectTransform : null;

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
            float x = Mathf.Clamp(tip.x, 8f, stageW - W - 14f);
            float y = tip.bottom ? tip.y - height : tip.y;
            y = Mathf.Clamp(y, 70f, stageH - height - 64f);
            bubble.anchoredPosition = new Vector2(x, -y);
        }
    }
}
