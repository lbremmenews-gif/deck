using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules.Arcana;

namespace Deck.Rules.Flow
{
    /// Un mot du jeu et son explication, pour la bulle qui s'ouvre quand on passe le curseur dessus.
    [Serializable]
    public sealed class KeywordV
    {
        public string id = "";
        public string name = "";      // le mot tel qu'on l'écrit en tête de bulle
        public string text = "";      // une ou deux phrases, sans jargon
        public int suit = -1;         // Marque : 0 Épée (Entaille), 1 Bâton (Brûlure), 2 Coupe (Aveu), 3 Denier (Gage) ; -1 sinon
        public string classId = "";   // classe à qui le mot appartient, vide si commun
    }

    /// Le lexique : chaque mot-clé écrit sur une carte, un ange ou une icône a une explication claire.
    /// L'écran appelle In(texte) pour savoir quelles bulles montrer à côté d'une carte, et Get(id) pour une icône d'état.
    /// Les chiffres viennent du réglage du jeu (Balance) : ils restent justes quand l'équilibrage bouge.
    public static class FlowGlossary
    {
        private sealed class Entry
        {
            public KeywordV V;
            public string[] Words;   // formes écrites dans les textes, majuscule comprise
            public bool AnyCase;     // vrai : le mot compte aussi sans majuscule (« cierge », « Souffle »)
        }

        private static List<Entry> _entries;
        private static readonly object Gate = new object();

        private static void Add(List<Entry> l, string id, string name, string text, string words, int suit = -1, string cls = "", bool anyCase = false)
        {
            l.Add(new Entry { V = new KeywordV { id = id, name = name, text = text, suit = suit, classId = cls }, Words = words.Split('|'), AnyCase = anyCase });
        }

        /// 200 : « deux fois », 300 : « trois fois » ; un réglage qui ne tombe pas juste s'écrit en pourcentage.
        private static string Times(int percent) => percent == 200 ? "deux fois" : percent == 300 ? "trois fois" : "à " + percent + " %";

        private static List<Entry> Build()
        {
            Balance b = new Balance();
            var l = new List<Entry>();
            // ----- Les mots écrits sur les cartes -----
            Add(l, "mue", "Mue", "Jouée, la carte quitte le combat. Elle revient au suivant.", "Mue|Mues|Muée|Muées|Mué|Mués|Muer");
            Add(l, "veille", "Veille", "La carte reste en main à la fin du tour.", "Veille");
            Add(l, "ruse", "Ruse", "Si un effet défausse cette carte, elle se joue toute seule, sans rien coûter.", "Ruse");
            Add(l, "ephemere", "Éphémère", "Si elle n'est pas jouée ce tour, elle quitte le combat.", "Éphémère|Éphémères");
            Add(l, "injouable", "Injouable", "Elle ne peut pas être jouée et encombre ta main.", "Injouable");
            Add(l, "copie", "Copie", "Elle coûte 0 et disparaît une fois jouée, ou à la fin du tour. On ne copie ni une Copie, ni une carte qui copie.", "Copie|Copies|copie|copies");
            Add(l, "defausse", "Défausser", "La carte part à la défausse sans être jouée. Une Ruse défaussée se joue toute seule.", "Défausse|défausse|défaussée|défaussées");
            Add(l, "malediction", "Malédiction", "Une mauvaise carte dans ton deck : elle encombre ta main.", "Malédiction|Malédictions");
            // ----- Les états -----
            Add(l, "armure", "Armure", "Elle absorbe les dégâts avant tes PV et retombe à zéro au début de ton tour suivant.", "Armure");
            Add(l, "force", "Force", "Chaque point ajoute 1 dégât à chaque coup porté.", "Force");
            Add(l, "affaibli", "Affaibli", "Ses coups font " + b.WeakPercent + " % de dégâts en moins. Le chiffre donne le nombre de tours.", "Affaibli|Affaiblie|Affaiblis");
            Add(l, "sonne", "Sonné", "Il perd son prochain tour.", "Sonné|sonné|Sonnée");
            // ----- Les Marques (l'identifiant « presage » n'a pas bougé) -----
            Add(l, "presage", "Marque", "Ce que chaque héros pose sur un ange : Entaille (Crapaud), Brûlure (Serpent), Aveu (Hibou), Gage (Rat).", "Marque|Marques|marqué|marquer");
            Add(l, "entaille", "Entaille", "Marque du Crapaud. Chaque coup sur l'ange fait +1 dégât par Entaille. Elle baisse de 1 par tour.", "Entaille|Entailles", 0, "crapaud");
            Add(l, "brulure", "Brûlure", "Marque du Serpent. En fin de tour, l'ange perd 1 PV par Brûlure, puis elles baissent de 1.", "Brûlure|Brûlures", 1, "serpent");
            Add(l, "aveu", "Aveu", "Marque du Hibou. Chaque tour, ta première carte sur cet ange te donne 1 Armure par Aveu. Cela vaut pour chaque héros. Il baisse de 1 par tour.", "Aveu|Aveux", 2, "hibou");
            Add(l, "gage", "Gage", "Marque du Rat. Il ne baisse pas. Dès que les PV de l'ange descendent à son Gage, il tombe.", "Gage|Gages", 3, "rat");
            // (L'Assaut général, identifiant « grand_arcane », est retiré depuis le 8 décembre.)
            // ----- Le Serpent et ses familiers -----
            Add(l, "familier", "Familier", "Il se tient aux pieds du Serpent. En fin de tour, il mord l'ange le plus blessé. Il prend les coups à la place du Serpent. Un seul à la fois : le nouveau garde la Morsure de l'ancien.", "familier|Familier|familiers", -1, "serpent");
            Add(l, "morsure_familier", "Morsure", "Les dégâts du familier quand il mord, pour tout le combat.", "Morsure", -1, "serpent");
            // La Gueule du Serpent et le Rodage (cartes du 9 décembre)
            Add(l, "gober", "Gober", "Un ange au tiers de sa vie ou moins est avalé : il tombe, et le Serpent reçoit une Bouchée. Un gardien ou Melchisédech est trop gros : il donne seulement une Bouchée, une par tour.", "Gobe|Gober|Gobé|gobe|gober", -1, "serpent");
            Add(l, "bouchee", "Bouchée", "Une carte à 0 énergie : elle donne +1 énergie et +1 Ventre, et ton familier gagne 2 Morsure.", "Bouchée|Bouchées", -1, "serpent");
            Add(l, "ventre", "Ventre", "1 point par Bouchée avalée, gardé toute la partie (" + b.BellyMax + " au plus). Crochet et Le Boa frappent plus fort avec lui.", "Ventre", -1, "serpent");
            Add(l, "rodage", "Rodage", "Après " + ArcanaContent.BreakInUses + " utilisations, la carte s'améliore toute seule pour la partie. Le compteur est dans le coin de son image.", "Rodage");
            // ----- Les mentions du bazar de Salem : la carte n'écrit que leur nom, entre crochets -----
            foreach (Mention m in ArcanaContent.AllMentions())
                Add(l, "mention_" + m.Id, m.Name, m.Text + " Mention du bazar de Salem, pour toute la partie.", m.Name);
            // ----- Le Rat -----
            Add(l, "babiole", "Babiole", "Une carte à 0 énergie : elle fait 4 dégâts, puis quitte le combat.", "Babiole|Babioles", -1, "rat");
            // ----- Le Crapaud -----
            Add(l, "forge", "Forge", "« Forge 3 » : L'Épée gagne 3 dégâts pour le combat. Si tu ne l'as pas, elle arrive dans ta main."
                + (b.ForgeMax > 0 && b.ForgeMax == b.CuirasseForge ? " La Forge ne dépasse pas " + b.ForgeMax + " : « La Cuirasse » arrive alors dans sa main."
                    : " À Forge " + b.CuirasseForge + ", il met sa cuirasse." + (b.ForgeMax > 0 ? " La Forge ne dépasse pas " + b.ForgeMax + "." : "")), "Forge|forgé", -1, "crapaud");
            Add(l, "epee", "L'Épée", "L'épée du Crapaud coûte 2 énergie et fait " + b.SwordDamage + " dégâts. Elle reste en main, et chaque Forge la renforce.", "L'Épée", -1, "crapaud");
            // ----- Le Hibou -----
            // (Les cierges, le Souffle et la Flamme sont retirés depuis la refonte du 10 décembre : La Longue Nuit les a remplacés.)
            Add(l, "deja_vu", "Déjà-vu", "Perdu dans les Backrooms. Pendant " + b.BackroomsDejaVuFights + " combats, à chaque tour, sa première carte est jouée deux fois, et le premier coup d'ange reçu aussi.", "Déjà-vu");
            Add(l, "ombre", "Ombre", "Forme du Hibou : ses Attaques font " + Times(b.ShadowAttackPercent) + " les dégâts. L'Armure et les soins de ses cartes deviennent " + Times(b.ShadowPercent) + " leur chiffre en dégâts. Mais c'est l'Ombre qui désigne l'ange, au hasard.", "Ombre", -1, "hibou");
            Add(l, "designe", "Ange désigné", "L'Ombre du Hibou l'a choisi au hasard : la prochaine carte du Hibou tombera sur lui, puis un autre ange sera désigné.", "ange désigné", -1, "hibou");
            Add(l, "lumiere", "Lumière", "C'est la forme de départ du Hibou. Quand il y revient, chaque héros gagne " + b.DawnArmorPerCard + " Armure par carte jouée en Ombre.", "Lumière", -1, "hibou");
            // ----- Le Poisson et le Chien (héros à débloquer) : leurs mots ont une bulle, leurs cartes restent courtes -----
            Add(l, "glissant", "Glissant", "Le prochain coup d'ange sur lui passe à côté. Avec « Glissant 2 », ce sont les deux prochains. Il reste d'un tour à l'autre (" + b.SlipMax + " au plus).", "Glissant|Glissants", -1, "poisson");
            Add(l, "bulle", "Bulle", "Elle éclate au début du prochain tour du Poisson : son chiffre devient des dégâts sur un ange, ou de l'Armure sur un héros.", "bulle|bulles|Bulle|Bulles", -1, "poisson");
            Add(l, "repeche", "Repêcher", "Reprendre en main la carte la plus chère de ta défausse.", "Repêche|repêche|Repêches|repêches|repêchée|repêchées", -1, "poisson");
            Add(l, "mordre", "Mordre", "Le Chien mord pour " + b.DogBite + " dégâts, +1 par Croc (Force et Marques comptent). Il mord tout seul la cible de la première Attaque de chaque allié.", "Mords|mords|morsures", -1, "chien");
            Add(l, "croc", "Croc", "+1 dégât par Croc à chaque morsure du Chien, pour le combat" + (b.FangMax > 0 ? ", jusqu'à +" + b.FangMax : "") + ".", "Croc", -1, "chien");
            Add(l, "proie", "Proie", "L'ange que traque le Chien. Les coups et morsures du Chien lui font +" + b.PreyBonus + ". Quand elle tombe, il pioche " + b.PreyKillDraw + (b.PreyKillDraw > 1 ? " cartes" : " carte") + " et gagne " + b.PreyKillEnergy + " énergie.", "Proie", -1, "chien");
            // ----- Le possédé -----
            Add(l, "voix", "Voix", "Un coup en douce du possédé en combat. Personne ne voit d'où il vient.", "Voix");
            Add(l, "dime", "Dîme", "Ce que le possédé amasse tant qu'il n'est pas démasqué. Plus il en garde, plus Melchisédech est fort au dernier combat.", "Dîme");
            // ----- Les trois yeux de Melchisédech (refonte du possédé du 13 décembre, ArcanaGame.Eyes.cs) -----
            Add(l, "yeux", "Les trois yeux", "Ce sont trois pouvoirs du possédé, chacun utilisable une fois par étage. La table voit l'effet, jamais qui. "
                + "S'il est démasqué, Melchisédech en aura un de moins au combat final.", "trois yeux|yeux de Melchisédech");
            Add(l, "oeil_frappe", "L'Œil qui frappe", "En combat : ce tour-ci, les anges font à un héros " + (b.EvilEyePercent == 100 ? "double dégâts" : "+" + b.EvilEyePercent + " % de dégâts") + ".", "Œil qui frappe");
            Add(l, "oeil_reveil", "L'Œil qui réveille", "En combat, un ange blessé regagne " + (b.WakePercent == 50 ? "la moitié" : b.WakePercent + " %") + " des PV qu'il a perdus.", "Œil qui réveille");
            Add(l, "oeil_piege", "L'Œil qui piège", "Sur la carte, un mystère voisin (ou le Trésor) est gâché. Personne ne sait lequel.", "Œil qui piège");
            Add(l, "deplacer_porte", "Déplacer la Porte", "Une fois par étage, le possédé envoie la Porte loin, sur une case jamais vue. Les annonces ne valent plus rien et le Chef relit la boule.", "Déplacer la Porte|déplacer la Porte|déplace la Porte");
            Add(l, "detourner_table", "Détourner la table", "Une fois par étage, le possédé choisit en secret où ira la table au prochain déplacement, quel que soit le vote. Elle le voit en partant, sans savoir qui.", "Détourner la table|détourner la table|table détournée");
            // ----- Le Chef de l'étage, le Conclave, la Suite présidentielle (essai du 13 décembre au soir, ArcanaGame.Chief.cs et ArcanaGame.Suite.cs) -----
            Add(l, "chef_etage", "Chef de l'étage", "Il est élu jusqu'à la Porte. Lui seul voit les cases autour et lit la boule ; il donne le nombre de pas. S'il est possédé, il peut mentir.", "Chef de l'étage");
            Add(l, "conclave", "Conclave", "Une case de la carte, visible de tous tant que personne n'a acheté la place à Napoléon. On y revote pour le Chef ; en cas d'égalité, le Chef actuel garde sa place.", "Conclave");
            Add(l, "suite_presidentielle", "Suite présidentielle", "Au Carole Hotel, Napoléon vend la place de Chef de l'étage : " + new SuiteRules().Price + " pièces. La table saura qui l'a achetée, et le Chef déchu touche " + new SuiteRules().Share + " pièces.", "Suite présidentielle");
            Add(l, "chef_a_vie", "Chef à vie", "Celui qui a payé Napoléon. Il porte son bicorne et reste Chef jusqu'à la fin de la partie : il n'y a plus d'élection. S'il tarde, la boule parle à sa place, et dit vrai.", "Chef à vie");
            // ----- « Le Chef tranche », « Je conteste ! », « L'enveloppe » (13 décembre au soir, ArcanaGame.Tranche.cs et ArcanaGame.Envelope.cs) -----
            Add(l, "je_conteste", "Je conteste !", "Une fois par étage : la boule s'affiche pour tous. Si le Chef a menti, il perd sa place ; sinon, celui qui conteste perd " + ContestHurtGloss + " PV.", "Je conteste !|« Je conteste ! »");
            Add(l, "enveloppe", "L'enveloppe", "Au Carole Hotel, glisse des pièces sous la porte d'un autre. La table saura qui a reçu combien, jamais de qui.", "enveloppe|enveloppes");
            return l;
        }

        private const int ContestHurtGloss = ArcanaGame.ContestHurt;

        private static List<Entry> Entries
        {
            get
            {
                if (_entries == null) lock (Gate) { if (_entries == null) _entries = Build(); }
                return _entries;
            }
        }

        /// Tout le lexique, dans l'ordre où on le lirait.
        public static List<KeywordV> All => Entries.Select(e => e.V).ToList();

        public static KeywordV Get(string id)
        {
            Entry e = Entries.FirstOrDefault(x => x.V.id == id);
            return e != null ? e.V : null;
        }

        /// Position du mot dans le texte, comme mot entier ; -1 s'il n'y est pas.
        private static int Find(string text, string word)
        {
            int from = 0;
            while (from <= text.Length - word.Length)
            {
                int i = text.IndexOf(word, from, StringComparison.Ordinal);
                if (i < 0) return -1;
                bool left = i == 0 || !char.IsLetter(text[i - 1]);
                int end = i + word.Length;
                bool right = end >= text.Length || !char.IsLetter(text[end]);
                if (left && right) return i;
                from = i + 1;
            }
            return -1;
        }

        /// Les mots du lexique présents dans un texte (carte, intention d'ange, règle), dans l'ordre où ils apparaissent.
        /// À appeler sur le texte d'une carte ou d'une règle, pas sur un nom propre (« Voix sans Bouche » n'est pas une Voix).
        public static List<string> In(string text)
        {
            var found = new List<KeyValuePair<int, string>>();
            if (string.IsNullOrEmpty(text)) return new List<string>();
            foreach (Entry e in Entries)
            {
                int best = -1;
                foreach (string w in e.Words)
                {
                    int i = Find(text, w);
                    if (i >= 0 && (best < 0 || i < best)) best = i;
                }
                if (best >= 0) found.Add(new KeyValuePair<int, string>(best, e.V.id));
            }
            return found.OrderBy(p => p.Key).Select(p => p.Value).ToList();
        }

        /// Les bulles à montrer pour une carte : ses mots, quatre au plus pour ne pas noyer la carte.
        public static List<KeywordV> For(string text, int max = 4)
        {
            return In(text).Take(max).Select(Get).Where(k => k != null).ToList();
        }
    }
}
