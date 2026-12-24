using System;
using System.Collections.Generic;
using Deck.Rules.Arcana;

namespace Deck.Rules.Flow
{
    /// Les six chapitres (les six cieux du lore, Docs/LORE_CHAPITRES.md) et leurs zones secrètes.
    /// Les rencontres propres à chaque chapitre viennent du fil combat (ids chN_a, chN_b, chN_elite, chN_boss) ;
    /// tant qu'elles n'existent pas dans le catalogue, on prend celles de secours ci-dessous.
    public static class FlowContent
    {
        public static readonly ChapterDef[] Chapters =
        {
            new ChapterDef
            {
                Id = "echelle", Name = "L'Échelle", Subtitle = "Montée seulement.",
                Normal = new[] { "marge", "choeur" }, Elite = "pendu", Boss = "lune",
                SecretName = "La Fabrique de Nuages",
                SecretClue = "Dans le ciel, une bande blanche s'arrête net au-dessus du silo.",
                SecretSign = "ILS NOUS VAPORISENT.",
                SecretText = "Ce n'est pas de la vapeur : c'est ce qui reste quand on efface. Ça fait des tas. On en fait des nuages.",
                SecretLabels = new[] { "Fouiller les tas", "Arrêter la machine", "Ressortir" },
                SecretResults = new[]
                {
                    "Vous en avez plein le museau. Quelque chose vous revient, et vous toussez.",
                    "Le ciel reste rayé. D'en haut, ça se voit tout de suite.",
                    "Vous refermez la trappe. Il se remet à faire beau."
                }
            },
            new ChapterDef
            {
                Id = "firmament", Name = "Le Firmament", Subtitle = "Promesse tenue : pas une goutte.",
                Normal = new[] { "choeur", "soupcon" }, Elite = "pendu", Boss = "lune",
                SecretName = "Le Mur de Glace",
                SecretClue = "Une phrase s'affiche tête en bas : « AU BORD, ÇA SE GRATTE. »",
                SecretSign = "IL Y A UN MUR. ON NOUS MENT SUR LE BORD.",
                SecretText = "Un mur blanc, craquelé. Ce n'est pas de la glace. Quelqu'un a passé du blanc. Très large.",
                SecretLabels = new[] { "Gratter le blanc", "Finir l'étoile commencée", "Ressortir" },
                SecretResults = new[]
                {
                    "Dessous, des lignes. Vous en reconnaissez une. Vos pattes saignent un peu.",
                    "L'étoile est finie. Là-haut, quelqu'un compte, et le compte n'est plus bon.",
                    "Vous reposez le pinceau sec où il était."
                }
            },
            new ChapterDef
            {
                Id = "jardin", Name = "Le Jardin", Subtitle = "Ne touchez à rien. On n'a touché à rien.",
                Normal = new[] { "marge", "soupcon" }, Elite = "pendu", Boss = "lune",
                SecretName = "Agartha",
                SecretClue = "Sous une souche, un puits. Quelqu'un a écrit : « de la part de la Taupe ».",
                SecretSign = "C'EST CREUX. IL Y A UN SOLEIL DEDANS.",
                SecretText = "Le soleil : une lanterne pendue à un clou. Partout, des taupinières. Sur chacune, une chaussure.",
                SecretLabels = new[] { "Chercher la vôtre", "Décrocher la lanterne", "Remonter" },
                SecretResults = new[]
                {
                    "Vous la trouvez. Elle vous va encore. Vous auriez préféré que non.",
                    "Il fait noir en bas. En haut, on a remarqué qu'il manquait une lumière.",
                    "Vous remontez sans rien déranger. Elle vous en remerciera."
                }
            },
            new ChapterDef
            {
                Id = "mer", Name = "La Mer de Verre", Subtitle = "Silence. On vous voit.",
                Normal = new[] { "choeur", "rature" }, Elite = "pendu", Boss = "lune",
                SecretName = "Le Triangle",
                SecretClue = "Votre reflet s'arrête et montre quelque chose du doigt.",
                SecretSign = "ÇA DISPARAÎT TOUJOURS AU MÊME ENDROIT.",
                SecretText = "Trois fêlures. Dans le verre : des clés, des vêtements à plat, tous étiquetés.",
                SecretLabels = new[] { "Casser le verre", "Arracher les étiquettes", "Reculer" },
                SecretResults = new[]
                {
                    "Tout tombe d'un coup. Vous ramassez ce qui vous ressemble. Le verre coupe.",
                    "Sans étiquette, plus rien n'a de nom. Là-haut, quelqu'un va devoir recompter.",
                    "Vous reculez. Votre reflet met un moment à vous suivre."
                }
            },
            new ChapterDef
            {
                Id = "cite", Name = "La Cité aux Douze Portes", Subtitle = "Rien de souillé n'entrera. Essuyez vos pattes.",
                Normal = new[] { "rature", "soupcon" }, Elite = "pendu", Boss = "lune",
                SecretName = "La Treizième Porte",
                SecretClue = "Le plan de la Cité affiche treize portes au lieu de douze.",
                SecretSign = "ILS SONT TREIZE. ILS DÉCIDENT DE TOUT.",
                SecretText = "Une porte : « LOGE ». Un tableau de clés, un mot : « Je reviens. » Et le courrier, jamais ouvert.",
                SecretLabels = new[] { "Ouvrir le courrier", "Prendre les clés", "Refermer la porte" },
                SecretResults = new[]
                {
                    "Des demandes. Une lettre porte votre écriture. Le papier vous coupe.",
                    "Il manque des clés au tableau. Ça se saura au prochain tour de ronde.",
                    "Vous refermez. La poussière se repose."
                }
            },
            new ChapterDef
            {
                Id = "salem", Name = "Salem", Subtitle = "C'est prêt.",
                Normal = new[] { "soupcon", "rature" }, Elite = "pendu", Boss = "diable",
                SecretName = "Le Hangar",
                SecretClue = "Dans la salle du Trône, une bâche est posée contre un mur.",
                SecretSign = "ILS EN ONT RÉCUPÉRÉ UN. ILS L'ONT OUVERT.",
                SecretText = "Sous une bâche, une roue d'yeux. Des bocaux. Une veste épinglée, bras en croix.",
                SecretLabels = new[] { "Vider les bocaux", "Soulever la bâche", "Sortir" },
                SecretResults = new[]
                {
                    "Un ticket, deux clés, une photo. Ça vous revient d'un coup, et ça fait mal.",
                    "Un œil s'ouvre. Il vous suit. Il a prévenu quelqu'un.",
                    "Vous sortez à reculons. La bâche retombe toute seule."
                }
            }
        };

        /// Les rencontres d'un chapitre : celles du fil combat (ch3_a, ch3_b, ch3_c, ch3_elite, ch3_boss, à la
        /// difficulté du chapitre) dans la partie complète ; celles du prototype dans la partie courte.
        public static string Encounter(ArcanaCatalog cat, int chapterIndex, string slot, Rng rng, bool chapterEncounters)
        {
            ChapterDef ch = Chapters[chapterIndex];
            if (chapterEncounters)
            {
                string pre = "ch" + (chapterIndex + 1) + "_";
                if (slot == "x")
                {
                    var pool = new List<string>();
                    foreach (string s in new[] { "a", "b", "c" }) if (cat.Encounters.ContainsKey(pre + s)) pool.Add(pre + s);
                    if (pool.Count > 0) return pool[rng.Next(pool.Count)];
                }
                else if (cat.Encounters.ContainsKey(pre + slot)) return pre + slot;
            }
            switch (slot)
            {
                case "elite": return ch.Elite;
                case "boss": return ch.Boss;
                case "a": return ch.Normal[0];
                case "b": return ch.Normal[ch.Normal.Length > 1 ? 1 : 0];
                default: return ch.Normal[rng.Next(ch.Normal.Length)];
            }
        }

        /// La Main (le sous-boss) : la colonne du chemin qu'elle barre dans ce chapitre, 0 si elle n'y est pas.
        /// Partie complète : la première étape du ciel qui a une rencontre « chN_main ». Partie courte : l'étape de l'élite de l'avant-dernier chapitre.
        public static int HandColumn(ArcanaCatalog cat, int chapterIndex, int order, int count, bool chapterEncounters)
        {
            if (chapterEncounters) return cat.Encounters.ContainsKey("ch" + (chapterIndex + 1) + "_main") ? 1 : 0;
            return cat.Encounters.ContainsKey("main_de_dieu") && order == Math.Max(0, count - 2) ? 3 : 0;
        }

        public static string HandEncounter(ArcanaCatalog cat, int chapterIndex, bool chapterEncounters)
        {
            string id = "ch" + (chapterIndex + 1) + "_main";
            return chapterEncounters && cat.Encounters.ContainsKey(id) ? id : "main_de_dieu";
        }

        /// La zone secrète d'un chapitre : un seul choix voté à bulletin secret, gros gain et gros prix.
        public static VoteEvent SecretEvent(ChapterDef ch)
        {
            var ev = new VoteEvent
            {
                Id = "secret_" + ch.Id, Name = ch.SecretName, Mode = VoteMode.Secret, Vocal = true, DiscussSeconds = 45,
                Text = "Au bout d'une ficelle rouge : « " + ch.SecretSign + " » " + ch.SecretText
            };
            var dig = new VoteOption { Label = ch.SecretLabels[0], Text = "Chacun choisit un souvenir parmi trois cartes et perd 6 PV.", Result = ch.SecretResults[0] };
            dig.Effects.Add(new EvFx { Op = EvOp.LoseHpAll, Amount = 6 });
            var brk = new VoteOption { Label = ch.SecretLabels[1], Text = "Chacun améliore une carte au hasard. La Dîme monte de 1.", Result = ch.SecretResults[1] };
            brk.Effects.Add(new EvFx { Op = EvOp.UpgradeAll, Amount = 1 });
            brk.Effects.Add(new EvFx { Op = EvOp.Dime, Amount = 1 });
            var leave = new VoteOption { Label = ch.SecretLabels[2], Text = "Il ne se passe rien.", Result = ch.SecretResults[2] };
            leave.Effects.Add(new EvFx { Op = EvOp.Nothing });
            ev.Options.Add(dig); ev.Options.Add(brk); ev.Options.Add(leave);
            return ev;
        }

        public static readonly string[] VoiceNames = { "Murmure", "Grippe", "Parjure", "Faux pas", "Maléfice" };
        public static readonly string[] VoiceTexts =
        {
            "Un ange gagne de l'Armure.",
            "Un héros a 1 énergie de moins à son prochain tour.",
            "Une Marque d'un ange s'efface : il faudra le marquer à nouveau.",
            "Un ange gagne de la Force.",
            "Un Stigmate dans la pioche d'un héros."
        };
        /// Qui la Voix vise : 1 un ange, 2 un héros.
        public static readonly int[] VoiceAims = { 1, 2, 1, 1, 2 };

        public static readonly string[] SanctionNames = { "Saisie", "Confiscation", "Bâillon" };
        public static readonly string[] SanctionTexts =
        {
            "Il perd la moitié de son argent.",
            "Il perd un souvenir au hasard.",
            "Il commence le prochain combat avec 1 énergie de moins."
        };

        /// Les coups du Paradis : ce qu'on voit quand un ange frappe (dessins : Docs/maquette-vfx/strikes.js, planches Resources/Strikes/coup_<nom>.png).
        /// Un ange, un coup (Loïc, 24 décembre : « l'épouvantail met des coups de main, il devrait mettre un truc particulier par rapport au fait
        /// que c'est un épouvantail ») : chaque coup sort de la carte de l'ange, aucun ne sert à deux anges (essai Chaque_ange_a_son_coup).
        /// Les dessins : strikes.js (les dix-sept premiers) et strikesanges.js (les dix-neuf du 24 décembre).
        private static readonly Dictionary<string, string> Strikes = new Dictionary<string, string>
        {
            // I · L'Échelle
            { "rongeur", "machoire" }, { "hurleur", "trompette" }, { "larve", "note" }, { "epouvantail", "fourche" }, { "moissonneur", "faux" },
            { "pendu", "roue" }, { "lune", "mille_yeux" },
            // II · Le Firmament
            { "delta", "aplomb" }, { "ombre", "etoile" }, { "eclusier", "vague" }, { "luminaire", "projecteur" }, { "le_pendu", "corde" }, { "la_lune", "croissant" },
            // III · Le Jardin
            { "jardinier", "cisailles" }, { "raccrocheur", "fruit" }, { "piquet", "ecriteau" }, { "amoureux", "fleche" }, { "vivant", "epee_feu" },
            // IV · La Mer de Verre
            { "reflet", "miroir" }, { "harpe", "harpe" }, { "braise", "verre" }, { "guetteur", "compte" }, { "seraphin", "plumes" },
            // V · La Cité aux Douze Portes (le scribe du combat final est le même Greffier)
            { "gomme", "rature" }, { "scribe", "rature" }, { "guichetier", "rideau" }, { "tamponneur", "tampon" }, { "oeil", "rayon" }, { "papesse", "livre" }, { "justice", "glaive" },
            // VI · Salem, et la Main
            { "convive", "couverts" }, { "blanc", "gomme" }, { "tablee", "cloche" }, { "diable", "calice" }, { "main_dieu", "main" }
        };

        /// Quand l'ange frappe toute la table : le même coup sur chacun, sauf ceux qui ont un geste à part (personne pour l'instant : comme
        /// un ange frappe presque toujours toute la table, un geste à part ici remplace son coup à lui).
        private static readonly Dictionary<string, string> StrikesAll = new Dictionary<string, string>();

        /// Les noms de tous les coups dessinés (une planche chacun).
        public static readonly string[] StrikeNames = { "main", "machoire", "rayon", "glaive", "trompette", "plumes", "roue", "corde", "calice", "faux", "fleche", "tampon", "gomme", "etoile", "vague", "poing", "doigt",
            "fourche", "note", "cisailles", "mille_yeux", "aplomb", "compte", "projecteur", "croissant", "verre", "fruit", "harpe", "ecriteau", "miroir", "livre", "epee_feu", "rature", "rideau", "couverts", "cloche" };
        /// « poing » : le coup de la Main de Dieu quand elle a replié tous ses doigts (foes[i].strike le dit tout seul).
        /// « doigt » : un seul doigt qui s'abat. C'est le coup du Pouce et de l'Auriculaire (foes[i].strike le dit quand finger vaut 0 ou 4),
        /// et il se joue aussi sur le héros que l'Index enferme (effet « enferme »).

        public static string StrikeOf(string foeId)
        {
            string s;
            return foeId != null && Strikes.TryGetValue(foeId, out s) ? s : "main";
        }

        /// Cet ange a-t-il un coup choisi pour lui ? (Le corps du révélé et les ombres du duel ne frappent pas avec une planche d'ange.)
        public static bool HasOwnStrike(string foeId) => foeId != null && Strikes.ContainsKey(foeId);

        public static string StrikeAllOf(string foeId)
        {
            string s;
            return foeId != null && StrikesAll.TryGetValue(foeId, out s) ? s : StrikeOf(foeId);
        }

        /// Les cartes de Melchisédech qui ont leur propre coup dessiné, à la place de la grande main (Loïc, 18 décembre : « quand j'ai joué
        /// les Roues du Trône, je n'ai pas vu l'animation des roues » : la roue d'yeux roule sur chaque héros). Vide : le coup de l'ange.
        private static readonly Dictionary<string, string> BossStrikes = new Dictionary<string, string> { { "roues", "roue" } };

        public static string BossStrikeOf(string bossCardId)
        {
            string s;
            return bossCardId != null && BossStrikes.TryGetValue(bossCardId, out s) ? s : "";
        }

        // ----- La fin des anges : comment la carte d'un ange finit quand il tombe -----
        /// Les fins dessinées (Resources/Deaths/mort_<nom>.png, 16 images, la carte de l'ange disparaît à l'image 1).
        /// Demande de Loïc du 9 décembre : « les monstres finissent en tas de cendre ». Tous les anges finissent donc en cendre ;
        /// plumes, déchirure et encre restent dessinées (elles servaient avant) et peuvent être rendues à un ange ici.
        public static readonly string[] DeathNames = { "cendre", "plumes", "dechirure", "encre" };

        private static readonly Dictionary<string, string> Deaths = new Dictionary<string, string>
        {
            { "main_dieu", "dechirure" }   // elle est dessinée sur la page du chemin : la page se déchire
        };

        public static string DeathOf(string foeId)
        {
            string s;
            return foeId != null && Deaths.TryGetValue(foeId, out s) ? s : "cendre";
        }

        // ----- Les coups des héros : quelle animation se dessine sur la carte de l'ange quand une carte le touche -----
        /// Les noms de tous les coups de héros dessinés (une planche chacun, Resources/Hits/touche_<nom>.png).
        public static readonly string[] HitNames = { "lame", "lancer", "langue", "epee", "choc", "bec", "lumiere", "ombre", "crocs", "venin", "feu", "coup", "presage", "assaut",
            // Chien et Poisson (retour de Loïc du 13 décembre : le Chien mordait avec la gueule du Serpent, le Poisson frappait avec la patte du Crapaud)
            "patte", "morsure", "nageoire", "bulle", "vague",
            // les cartes de l'ovni (retour de la bêta 9 : « les cartes aliens n'ont pas d'animations »)
            "rayon", "tracteur", "signal", "sonde", "implant",
            // les chaises sorties de la télé (mini-jeu « La Chaîne Fantôme »)
            "chaise" };

        private static readonly Dictionary<string, string> Hits = new Dictionary<string, string>
        {
            // Rat : la lame par défaut ; ce qui se lance ; le pétard
            { "babiole", "lancer" }, { "flechette", "lancer" }, { "bric_a_brac", "lancer" }, { "pompon", "lancer" }, { "grelot", "lancer" },
            { "petard", "feu" }, { "croche_patte", "coup" },
            // Crapaud : la langue par défaut ; l'épée ; ce qui écrase ; la vase
            { "epee", "epee" }, { "demembrement", "epee" }, { "chariot", "epee" }, { "coup_d_enclume", "epee" }, { "trophee", "epee" }, { "premier_sang", "epee" },
            { "fil_du_rasoir", "epee" }, { "grand_moulinet", "epee" }, { "lame_jumelle", "epee" }, { "epee_nenuphar", "epee" }, { "main_sur_la_garde", "epee" }, { "trempe", "epee" },
            { "ecrasement", "choc" }, { "bond", "choc" }, { "seisme", "choc" }, { "rouleau", "choc" }, { "coup_de_tete", "choc" }, { "pas_pesant", "choc" },
            { "vague_de_vase", "venin" }, { "eclaboussure", "venin" }, { "gifle", "coup" },
            // Hibou : le bec par défaut (l'ombre quand il est en Ombre) ; la lumière ; les serres
            { "confession", "lumiere" }, { "sermon", "lumiere" }, { "penitence", "lumiere" }, { "dies_irae", "lumiere" }, { "dernier_mot", "lumiere" },
            { "longue_veille", "lumiere" }, { "regard_percant", "lumiere" }, { "souffle", "feu" },
            { "eclipse", "ombre" }, { "ombre_portee", "ombre" }, { "serres", "ombre" }, { "office_des_tenebres", "ombre" },
            // Serpent : les crocs par défaut ; le crachat ; le feu
            { "crachat", "venin" }, { "deluge", "venin" }, { "dernier_souffle", "venin" }, { "fond_du_sac", "lancer" }, { "coup_de_queue", "coup" },
            { "etincelle", "feu" }, { "braise", "feu" }, { "cendres", "feu" }, { "brasier", "feu" }, { "combustion", "feu" }, { "feu_follet", "feu" }, { "bucher", "feu" },
            // Chien : la patte par défaut ; ce qui mord (ses morsures elles-mêmes se lisent à leur clé « morsure_chien »)
            { "a_la_gorge", "morsure" }, { "la_rage", "morsure" },
            // Poisson : la nageoire par défaut ; l'eau qui déferle (ses bulles qui éclatent se lisent à leur clé « bulle »)
            { "ecume", "vague" }, { "gerbe_d_eau", "vague" }, { "fond_de_l_eau", "vague" }, { "grand_bleu", "vague" }
        };

        /// Le coup dessiné pour cette carte : celui de la carte s'il y en a un, sinon celui de la classe.
        /// Le Hibou en Ombre griffe (sauf carte de feu ou de lumière nommée ci-dessus). Une carte inconnue (fiole, relique) : « coup ».
        /// <summary>Certaines blessures ne viennent pas de la carte qu'on vient de poser (cierge qui brûle en fin de tour, pouvoir permanent) :
        /// la clé d'effet de la ligne dit alors quel coup dessiner. Renvoie null si la clé ne dit rien.</summary>
        public static string HitOfKey(string vfx)
        {
            switch (vfx)
            {
                case "cierge_rouge": case "souffle_rouge": case "combustion": return "feu";
                case "souffle_noir": case "ombre": return "ombre";
                case "ouroboros": return "venin";
                case "morsure_familier": return "crocs";
                case "morsure_chien": return "morsure";
                case "bulle": return "bulle";
                case "peche": return "vague";
                case "mat": case "doigts": return "lancer";
                case "maree": return "choc";
                case "rayon_laser": return "rayon";
                case "rayon_tracteur": return "tracteur";
                case "sonde": return "sonde";
                case "chaise": return "chaise";
                default: return null;
            }
        }

        public static string HitOf(string cardId, string classId, bool shadow = false)
        {
            string s;
            if (cardId != null && Hits.TryGetValue(cardId, out s)) return shadow && s == "bec" ? "ombre" : s;
            switch (classId)
            {
                case ArcanaContent.Rat: return "lame";
                case ArcanaContent.Crapaud: return "langue";
                case ArcanaContent.Hibou: return shadow ? "ombre" : "bec";
                case ArcanaContent.Serpent: return "crocs";
                case ArcanaContent.Chien: return "patte";
                case ArcanaContent.Poisson: return "nageoire";
                default: return "coup";
            }
        }

        // ----- Les coups du révélé : le possédé révélé (forme démoniaque) frappe avec des coups à lui, plus gros que ceux du héros loyal -----
        /// Demande de Loïc du 18 décembre : « chaque héros en mode révélé [doit avoir] des animations de combat plus spectaculaires
        /// et propres à chaque héros ». Deux coups par héros (planches Resources/Hits/touche_revele_<nom>.png, 20 images, impact à l'image 6) :
        /// le premier est son coup de tous les jours, le second (« le grand ») part sur ses cartes les plus typées ou sur un gros coup.
        public static readonly string[] RevealedHitNames = { "rat_queue", "rat_eclipse", "crapaud_fleau", "crapaud_epee", "hibou_serres", "hibou_regard",
            "serpent_gueule", "serpent_etreinte", "poisson_abysse", "poisson_maree", "chien_os", "chien_cerbere" };

        /// À partir de ce nombre de dégâts en une touche, le révélé sort son grand coup, quelle que soit la carte.
        public const int RevealedBigHit = 12;

        /// Le coup démoniaque du révélé à la place du coup de héros « hit », ou "" pour garder le coup ordinaire : une marque (l'œil),
        /// une blessure qui ne vient pas de la carte posée (cierge, souffle, morsures qui saignent : clé « vfx » connue de HitOfKey), une classe inconnue.
        public static string RevealedHitOf(string classId, string hit, int amount, string vfx = "")
        {
            if (string.IsNullOrEmpty(hit) || hit == "presage" || hit == "assaut" || HitOfKey(vfx) != null) return "";
            bool big = amount >= RevealedBigHit;
            switch ((classId ?? "").ToLowerInvariant())
            {
                case ArcanaContent.Rat: return big || hit == "lancer" || hit == "feu" ? "rat_eclipse" : "rat_queue";
                case ArcanaContent.Crapaud: return big || hit == "epee" || hit == "choc" ? "crapaud_epee" : "crapaud_fleau";
                case ArcanaContent.Hibou: return big || hit == "lumiere" || hit == "feu" ? "hibou_regard" : "hibou_serres";
                case ArcanaContent.Serpent: return big || hit == "venin" || hit == "feu" ? "serpent_etreinte" : "serpent_gueule";
                case ArcanaContent.Poisson: return big || hit == "vague" ? "poisson_maree" : "poisson_abysse";
                case ArcanaContent.Chien: return big || hit == "morsure" ? "chien_cerbere" : "chien_os";
                default: return "";
            }
        }

        public static int PriceOf(ArcanaCard d)
        {
            switch (d.Rarity)
            {
                case Rarity.Mythique: return 150;
                case Rarity.Legendaire: return 95;
                case Rarity.Rare: return 60;
                case Rarity.PeuCommune: return 45;
                default: return 30;
            }
        }

        public const int RemovePrice = 40;
        public const int MinDeck = 6;
    }
}
