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

        private static List<Entry> Build()
        {
            Balance b = new Balance();
            var l = new List<Entry>();
            int shadow = b.ShadowPercent - 100;
            // ----- Les mots écrits sur les cartes -----
            Add(l, "mue", "Mue", "Une fois jouée, la carte quitte le combat. Elle revient au combat suivant.", "Mue|Mues|Muée|Muées|Mué|Mués|Muer");
            Add(l, "veille", "Veille", "La carte reste dans ta main à la fin du tour, au lieu de partir à la défausse. « Par tour passé dans ta main » : compté depuis son arrivée dans ta main.", "Veille");
            Add(l, "ruse", "Ruse", "Si un effet défausse cette carte, elle se joue toute seule, sans rien coûter.", "Ruse");
            Add(l, "ephemere", "Éphémère", "Si tu ne joues pas cette carte ce tour, elle quitte le combat à la fin du tour.", "Éphémère|Éphémères");
            Add(l, "injouable", "Injouable", "Cette carte ne peut pas être jouée. Elle prend une place dans ta main.", "Injouable");
            Add(l, "copie", "Copie", "Une Copie coûte 0. Elle disparaît une fois jouée, ou à la fin du tour. On ne copie ni une Copie, ni une carte qui copie.", "Copie|Copies|copie|copies");
            Add(l, "defausse", "Défausser", "La carte part à la défausse sans être jouée. Une carte Ruse défaussée se joue toute seule.", "Défausse|défausse|défaussée|défaussées");
            Add(l, "malediction", "Malédiction", "Une mauvaise carte glissée dans ton deck. Elle encombre ta main et te coûte quelque chose.", "Malédiction|Malédictions");
            // ----- Les états -----
            Add(l, "armure", "Armure", "Elle absorbe les dégâts avant tes PV. Elle ne dure qu'un tour : elle retombe à zéro au début de ton tour suivant, sauf si une carte dit le contraire.", "Armure");
            Add(l, "force", "Force", "Chaque point ajoute 1 dégât à chaque coup porté.", "Force");
            Add(l, "affaibli", "Affaibli", "Ses coups font " + b.WeakPercent + " % de dégâts en moins. Le chiffre est le nombre de tours que cela dure.", "Affaibli|Affaiblie|Affaiblis");
            Add(l, "sonne", "Sonné", "Il perd son prochain tour.", "Sonné|sonné|Sonnée");
            // ----- Les Marques (l'identifiant « presage » n'a pas bougé) -----
            Add(l, "presage", "Marque", "Ce que chaque héros pose sur un ange avec ses cartes : Entaille (Crapaud), Brûlure (Serpent), Aveu (Hibou), Gage (Rat). Chacune a son effet, écrit sous l'ange.", "Marque|Marques|marqué|marquer");
            Add(l, "entaille", "Entaille", "Marque du Crapaud. Chaque coup reçu par l'ange lui fait 1 dégât de plus par Entaille. Baisse de 1 à chaque tour.", "Entaille|Entailles", 0, "crapaud");
            Add(l, "brulure", "Brûlure", "Marque du Serpent. À la fin du tour, l'ange perd autant de PV qu'il a de Brûlures, puis elles baissent de 1.", "Brûlure|Brûlures", 1, "serpent");
            Add(l, "aveu", "Aveu", "Marque du Hibou. À chaque tour, la première carte que tu joues sur cet ange te donne autant d'Armure qu'il a d'Aveux. Cela vaut pour chaque héros. Baisse de 1 à la fin de chaque tour.", "Aveu|Aveux", 2, "hibou");
            Add(l, "gage", "Gage", "Marque du Rat. Ne baisse pas. Dès que les PV de l'ange descendent à son Gage, il est saisi : il tombe aussitôt.", "Gage|Gages", 3, "rat");
            // (L'Assaut général, identifiant « grand_arcane », est retiré depuis le 8 décembre.)
            // ----- Le Serpent et ses familiers -----
            Add(l, "familier", "Familier", "Une créature aux pieds du Serpent. À la fin de son tour, elle mord l'ange le plus blessé. Tant qu'elle vit, elle prend les coups à sa place. Un seul à la fois : le nouveau garde la Morsure de l'ancien.", "familier|Familier|familiers", -1, "serpent");
            Add(l, "morsure_familier", "Morsure", "Les dégâts que fait le familier quand il mord. « +2 Morsure » : il mord 2 plus fort jusqu'à la fin du combat.", "Morsure", -1, "serpent");
            // La Gueule du Serpent et le Rodage (cartes du 9 décembre)
            Add(l, "gober", "Gober", "S'il reste à l'ange un tiers de sa vie ou moins, le Serpent l'avale : l'ange tombe, Armure comprise, et le Serpent reçoit une Bouchée. Un gardien ou Melchisédech est trop gros : une Bouchée arrachée, une seule par tour.", "Gobe|Gober|Gobé|gobe|gober", -1, "serpent");
            Add(l, "bouchee", "Bouchée", "Un jeton du Serpent, à 0 énergie. Avale-la : +1 énergie, ton Ventre grossit de 1 et ton familier gagne 2 Morsure. Elle ne soigne pas.", "Bouchée|Bouchées", -1, "serpent");
            Add(l, "ventre", "Ventre", "1 point par Bouchée avalée, gardé toute la partie (" + b.BellyMax + " au plus). Crochet et Le Boa frappent plus fort avec lui.", "Ventre", -1, "serpent");
            Add(l, "rodage", "Rodage", "La carte compte chaque fois que tu la joues, d'un combat à l'autre. Après " + ArcanaContent.BreakInUses + " utilisations, elle s'améliore toute seule pour le reste de la partie. Le compteur est écrit dans le coin de son image.", "Rodage");
            // ----- Les mentions du bazar de Salem : la carte n'écrit que leur nom, entre crochets -----
            foreach (Mention m in ArcanaContent.AllMentions())
                Add(l, "mention_" + m.Id, m.Name, m.Text + " Une mention du bazar de Salem, tamponnée sur la carte pour toute la partie.", m.Name);
            // ----- Le Rat -----
            Add(l, "babiole", "Babiole", "Une petite carte à 0 énergie : 4 dégâts, puis elle quitte le combat.", "Babiole|Babioles", -1, "rat");
            // ----- Le Crapaud -----
            Add(l, "forge", "Forge", "« Forge 3 » : L'Épée gagne 3 dégâts pour tout le combat. Si tu n'as pas L'Épée, elle arrive dans ta main. Le total s'écrit sous le Crapaud (« FORGE 12 »)."
                + (b.ForgeMax > 0 && b.ForgeMax == b.CuirasseForge ? " La Forge ne dépasse pas " + b.ForgeMax + " : à " + b.ForgeMax + ", il met sa cuirasse, et « La Cuirasse » arrive dans sa main."
                    : " À Forge " + b.CuirasseForge + ", il met sa cuirasse." + (b.ForgeMax > 0 ? " La Forge ne dépasse pas " + b.ForgeMax + "." : "")), "Forge|forgé", -1, "crapaud");
            Add(l, "epee", "L'Épée", "L'unique épée du Crapaud : 2 énergie, " + b.SwordDamage + " dégâts, et elle reste en main d'un tour à l'autre. Chaque Forge la fait grandir.", "L'Épée", -1, "crapaud");
            // ----- Le Hibou -----
            // (Les cierges, le Souffle et la Flamme sont retirés depuis la refonte du 10 décembre : La Longue Nuit les a remplacés.)
            Add(l, "deja_vu", "Déjà-vu", "Perdu dans les Backrooms. Pendant " + b.BackroomsDejaVuFights + " combats, sa première carte de chaque tour est jouée deux fois, et le premier coup d'ange reçu à chaque tour aussi. Une Armure jouée en premier pare les deux.", "Déjà-vu");
            Add(l, "ombre", "Ombre", "Une des deux formes du Hibou. Tant qu'il y est, l'Armure et les soins de ses cartes deviennent des dégâts, à +" + shadow + " %.", "Ombre", -1, "hibou");
            Add(l, "lumiere", "Lumière", "La forme de départ du Hibou : ses cartes protègent et soignent. Quand il y revient, chaque héros gagne " + b.DawnArmorPerCard + " Armure par carte qu'il a jouée en Ombre.", "Lumière", -1, "hibou");
            // ----- Le Poisson et le Chien (héros à débloquer) : leurs mots ont une bulle, leurs cartes restent courtes -----
            Add(l, "glissant", "Glissant", "Le prochain coup d'ange sur lui passe à côté, quelle que soit sa force. « Glissant 2 » : les deux prochains. Ne tombe pas à la fin du tour (" + b.SlipMax + " au plus).", "Glissant|Glissants", -1, "poisson");
            Add(l, "bulle", "Bulle", "Le Poisson souffle une bulle : elle éclate au début de son prochain tour. Sur un ange, son chiffre en dégâts ; sur un héros, en Armure.", "bulle|bulles|Bulle|Bulles", -1, "poisson");
            Add(l, "repeche", "Repêcher", "Reprendre en main la carte la plus chère de ta défausse.", "Repêche|repêche|Repêches|repêches|repêchée|repêchées", -1, "poisson");
            Add(l, "mordre", "Mordre", "Le Chien mord : " + b.DogBite + " dégâts, +1 par Croc. Une morsure est un coup : la Force et les Marques comptent. Il mord tout seul la cible de la première Attaque de chaque allié.", "Mords|mords|morsures", -1, "chien");
            Add(l, "croc", "Croc", "Chaque Croc ajoute 1 dégât à toutes les morsures du Chien, jusqu'à la fin du combat.", "Croc", -1, "chien");
            Add(l, "proie", "Proie", "L'ange que traque le Chien, un seul à la fois. Ses coups et ses morsures lui font +" + b.PreyBonus + ". Quand elle tombe : il pioche " + b.PreyKillDraw + " et gagne " + b.PreyKillEnergy + " énergie.", "Proie", -1, "chien");
            // ----- Le possédé -----
            Add(l, "voix", "Voix", "Un coup en douce du possédé pendant un combat. Personne ne voit d'où elle vient.", "Voix");
            Add(l, "dime", "Dîme", "Ce que le possédé amasse tant qu'il n'est pas démasqué. Plus il en garde, plus Melchisédech est fort au dernier combat.", "Dîme");
            // ----- Les trois yeux de Melchisédech (refonte du possédé du 13 décembre, ArcanaGame.Eyes.cs) -----
            Add(l, "yeux", "Les trois yeux", "Melchisédech prête au possédé trois yeux, chacun une fois par étage. La table voit l'œil s'ouvrir, jamais qui l'a voulu. "
                + "Un œil pas ouvert avant la Porte est perdu. Démasqué, le possédé coûte un œil à Melchisédech, pour toujours.", "trois yeux|yeux de Melchisédech");
            Add(l, "oeil_frappe", "L'Œil qui frappe", "En combat, sur un héros : ce tour-ci, les coups des anges lui font " + (b.EvilEyePercent == 100 ? "double dégâts" : "+" + b.EvilEyePercent + " % de dégâts") + ".", "Œil qui frappe");
            Add(l, "oeil_reveil", "L'Œil qui réveille", "En combat, sur un ange blessé : il regagne " + (b.WakePercent == 50 ? "la moitié" : b.WakePercent + " %") + " des PV qu'il a perdus.", "Œil qui réveille");
            Add(l, "oeil_piege", "L'Œil qui piège", "Sur la grande carte : une case voisine de la table devient un piège. Un combat y devient un ange majeur, un mystère ou un trésor y est gâché. Personne ne sait laquelle.", "Œil qui piège");
            Add(l, "deplacer_porte", "Déplacer la Porte", "Une fois dans la partie, le possédé déplace la Porte de l'étage : elle part loin, sur une case que la table n'a pas vue. Les annonces tombent, le Chef relit la boule. Personne ne sait qui l'a fait.", "Déplacer la Porte|déplacer la Porte|déplace la Porte");
            // ----- Le Chef de l'étage, le Conclave, la Suite présidentielle (essai du 13 décembre au soir, ArcanaGame.Chief.cs et ArcanaGame.Suite.cs) -----
            Add(l, "chef_etage", "Chef de l'étage", "Élu en arrivant à l'étage, il le reste jusqu'à la Porte. Lui seul voit les cases autour et touche la boule de voyance ; il donne le nombre de pas à la table. Possédé, il peut mentir.", "Chef de l'étage");
            Add(l, "conclave", "Conclave", "Un par étage, vu de tous, tant que personne n'a acheté la place à Napoléon. En y entrant, on revote pour le Chef de l'étage : il reste si la table vote pour lui, ou à égalité ; sinon, un autre prend sa place jusqu'à la Porte.", "Conclave");
            Add(l, "suite_presidentielle", "Suite présidentielle", "Au Carole Hotel, Napoléon vend la place de Chef pour toute la partie : " + new SuiteRules().Price + " pièces, une seule fois. Toute la table saura qui l'a achetée ; le Chef déchu touche " + new SuiteRules().Share + " pièces.", "Suite présidentielle");
            Add(l, "chef_a_vie", "Chef à vie", "Celui qui a payé Napoléon. Il porte son bicorne et reste Chef jusqu'à la fin de la partie : plus d'élection. S'il tarde, la boule parle à sa place, et dit vrai.", "Chef à vie");
            // ----- « Le Chef tranche », « Je conteste ! », « L'enveloppe » (13 décembre au soir, ArcanaGame.Tranche.cs et ArcanaGame.Envelope.cs) -----
            Add(l, "je_conteste", "Je conteste !", "Une fois par étage, pour toute la table : on conteste le nombre de pas que le Chef vient de donner. La boule s'affiche pour tous. S'il a menti, il perd sa place ; s'il a dit vrai, celui qui a contesté perd " + ContestHurtGloss + " PV.", "Je conteste !|« Je conteste ! »");
            Add(l, "enveloppe", "L'enveloppe", "Au Carole Hotel, chacun peut glisser une enveloppe de pièces sous la porte d'un autre. En partant, la table sait qui a reçu combien, jamais qui l'a glissée.", "enveloppe|enveloppes");
            // ----- La fiche piégée (19 décembre, ArcanaGame.Inquiry.cs) -----
            Add(l, "fiche_montree", "Montrer une fiche", "Chaque piste que la Taupe te glisse après un combat te donne le droit de montrer une fiche à un joueur : lui seul la lit. Méfiance : le possédé peut montrer la sienne piégée. Elle ment, et rien ne la distingue d'une vraie.", "montrer une fiche|fiche montrée|fiche piégée|fiches piégées");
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
