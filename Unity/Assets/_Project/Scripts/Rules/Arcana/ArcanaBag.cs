using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Arcana
{
    /// Un style de jeu d'une classe (la Forge, la Bête, les Cierges...) : son nom et sa phrase, à écrire sur les cartes et les écrans.
    public sealed class StyleInfo
    {
        public string Id;
        public string ClassId;
        public string Name;
        public string Text;
        /// Les trois cartes du bagage de ce style. Vide : ce style n'a pas de bagage (on le trouve en route).
        public List<string> Pack = new List<string>();
    }

    public enum BagKind
    {
        /// Un style prêt à jouer : trois cartes du style à la place de trois cartes de base.
        Style,
        /// Un souvenir rare de sa classe, à la place d'une carte de base.
        Rare,
        /// Voyager léger : trois cartes de base en moins.
        Leger,
        /// Une relique.
        Relique,
        /// Trois cartes du jeu de départ améliorées.
        Rode
    }

    /// « Le Bagage » : le bonus de départ. Avant le premier combat, chaque joueur en choisit un parmi trois (demande de Loïc :
    /// « on peut au début choisir des bonus comme dans Slay the Spire pour construire un deck »).
    public sealed class StartBonus
    {
        public string Id;
        public BagKind Kind;
        public string Name;
        public string Text;
        /// Le style que ce bagage lance (les souvenirs proposés ensuite le suivent). Null : aucun.
        public string Style;
        /// Les cartes reçues.
        public List<string> Cards = new List<string>();
        /// Cartes de base retirées du jeu de départ.
        public int Remove;
        public string RelicId;
        public int Upgrades;
    }

    public static class ArcanaBag
    {
        public static void Build(ArcanaCatalog c)
        {
            void S(string cls, string id, string name, string text, params string[] pack)
            {
                var s = new StyleInfo { Id = id, ClassId = cls, Name = name, Text = text };
                s.Pack.AddRange(pack);
                c.Styles[id] = s;
            }
            S(ArcanaContent.Crapaud, "carapace", "Le Rocher", "Empile de l'Armure, puis frappe avec.", "forteresse", "cuir_epais", "vague_de_vase");
            S(ArcanaContent.Crapaud, "entaille", "La Scie", "Pose des Entailles : chaque coup de toute la table fait plus mal.", "morsure_baveuse", "bond", "rouleau");
            S(ArcanaContent.Crapaud, "riposte", "L'Oursin", "Prends les coups à la place des autres : qui te frappe se pique.", "provocation", "gonflement", "verrues");
            S(ArcanaContent.Crapaud, "forge", "La Forge", "Une seule épée, qui grossit pendant tout le combat.", "coup_d_enclume", "fourneau", "main_sur_la_garde");
            S(ArcanaContent.Rat, "babioles", "La Pluie", "Inonde ta main de Babioles à 0 énergie.", "poignee", "cape", "aiguisees");
            S(ArcanaContent.Rat, "enchainement", "Le Bonneteau", "Pioche, défausse, enchaîne : plus tu joues de cartes, plus la dernière frappe.", "flechette", "entourloupe", "final");
            S(ArcanaContent.Rat, "gage", "La Saisie", "Empile du Gage : l'ange tombe dès que ses PV passent dessous.", "chapardage", "chapardage", "surenchere");
            S(ArcanaContent.Rat, "double", "Le Double", "Copie tes cartes, et celles des autres.", "faux_jumeau", "bis", "singerie");
            S(ArcanaContent.Hibou, "formes", "Clair-Obscur", "Passe de Lumière en Ombre : ton Armure devient des dégâts.", "clair_obscur", "ombre_portee", "penombre");
            S(ArcanaContent.Hibou, "veille", "La Longue Nuit", "Garde tes cartes en main : elles grandissent à chaque tour.", "vigile", "serres", "aureole");
            S(ArcanaContent.Hibou, "aveu", "Le Confessionnal", "Fais avouer les anges : toute la table se protège en frappant.", "sermon", "sermon", "penitence");
            S(ArcanaContent.Hibou, "cierges", "Les Cierges", "Allume des cierges qui agissent seuls à la fin de chaque tour.", "cierge_rouge", "cierge_blanc", "souffle");
            S(ArcanaContent.Hibou, "benediction", "Le Berger", "Joue sur tes alliés : force, pioche, énergie.", "hululement", "plume", "charite");
            S(ArcanaContent.Serpent, "brulure", "Le Four", "Un poison qui ronge à chaque tour, et qu'on double.", "venin", "braise", "catalyseur");
            S(ArcanaContent.Serpent, "mue", "La Peau Morte", "Brûle tes propres cartes : chaque Mue te protège et allège ton jeu.", "vieille_peau", "anneaux", "peau_neuve");
            S(ArcanaContent.Serpent, "sang", "Le Sang", "Paie en PV pour piocher et frapper plus fort.", "saignee", "morsure_profonde", "ventouse");
            S(ArcanaContent.Serpent, "familier", "La Bête", "Une créature qui mord pour toi et prend les coups à ta place.", "becquee", "au_pied", "restes");
            S(ArcanaContent.Serpent, "alambic", "Le Grand Feu", "De l'énergie en plus, dépensée d'un seul coup.");
        }

        /// Le nom du style d'une carte, à écrire dessus (« La Forge »). Null : carte de base, louche, jeton.
        public static string StyleName(ArcanaCatalog c, ArcanaCard d) =>
            d != null && d.Archetype != null && c.Styles.TryGetValue(d.Archetype, out StyleInfo s) && s.ClassId == d.ClassId ? s.Name : null;
    }

    public sealed partial class ArcanaRun
    {
        private readonly Dictionary<int, List<StartBonus>> _bags = new Dictionary<int, List<StartBonus>>();

        /// Les trois bagages proposés à ce joueur avant le premier combat : deux styles de sa classe, et une surprise.
        /// Le tirage est fait une fois ; rappeler la fonction rend la même liste.
        public List<StartBonus> BagOffers(int player)
        {
            if (_bags.TryGetValue(player, out List<StartBonus> known)) return known;
            Balance b = Catalog.Balance;
            HeroClass cls = Catalog.Classes[Party[player].ClassId];
            var offers = new List<StartBonus>();
            List<StyleInfo> styles = Catalog.Styles.Values.Where(s => s.ClassId == cls.Id && s.Pack.Count > 0).OrderBy(_ => Rng.Next(1000)).ToList();
            foreach (StyleInfo s in styles.Take(Math.Max(1, b.BagChoices - 1)))
                offers.Add(new StartBonus
                {
                    Id = "style_" + s.Id, Kind = BagKind.Style, Name = s.Name, Style = s.Id, Remove = s.Pack.Count, Cards = s.Pack.ToList(),
                    Text = s.Text + " Tu reçois " + string.Join(", ", s.Pack.GroupBy(x => x).Select(g => (g.Count() > 1 ? g.Count() + " " : "") + Catalog.Cards[g.Key].Name))
                        + ", à la place de " + s.Pack.Count + " cartes de base."
                });
            var kinds = new List<BagKind> { BagKind.Rare, BagKind.Leger, BagKind.Relique, BagKind.Rode };
            while (offers.Count < b.BagChoices && kinds.Count > 0)
            {
                BagKind k = kinds[Rng.Next(kinds.Count)];
                kinds.Remove(k);
                switch (k)
                {
                    case BagKind.Rare:
                        {
                            List<ArcanaCard> pool = cls.Loot.Select(id => Catalog.Cards[id]).Where(d => d.Rarity == Rarity.Rare && !d.Louche && d.Archetype != null && Catalog.Styles.ContainsKey(d.Archetype)).ToList();
                            if (pool.Count == 0) continue;
                            ArcanaCard d = pool[Rng.Next(pool.Count)];
                            offers.Add(new StartBonus { Id = "chance", Kind = k, Name = "Le Coup de Chance", Style = d.Archetype, Remove = 1, Cards = { d.Id },
                                Text = "Un souvenir rare, tout de suite : " + d.Name + " (" + Catalog.Styles[d.Archetype].Name + "), à la place d'une carte de base." });
                            break;
                        }
                    case BagKind.Leger:
                        offers.Add(new StartBonus { Id = "leger", Kind = k, Name = "Voyager Léger", Remove = b.BagRemove,
                            Text = "Retire " + b.BagRemove + " cartes de base de ton jeu : tu repioches plus vite tes meilleures cartes." });
                        break;
                    case BagKind.Relique:
                        {
                            List<Relic> pool = Catalog.Relics.Values.Where(r => !r.Insigne && !r.Louche && CanUse(player, r) && !Owned(r.Id)
                                && !_bags.Values.Any(l => l.Any(o => o.RelicId == r.Id))).ToList();
                            if (pool.Count == 0) continue;
                            Relic r2 = pool[Rng.Next(pool.Count)];
                            offers.Add(new StartBonus { Id = "trouvaille", Kind = k, Name = "La Trouvaille", RelicId = r2.Id, Text = "Une relique, pour toute la partie : " + r2.Name + ". " + r2.Text });
                            break;
                        }
                    case BagKind.Rode:
                        offers.Add(new StartBonus { Id = "rode", Kind = k, Name = "Bien Rodé", Upgrades = b.BagUpgrades, Text = b.BagUpgrades + " cartes de ton jeu de départ sont améliorées." });
                        break;
                }
            }
            _bags[player] = offers;
            return offers;
        }

        /// Le joueur prend un des bagages proposés. Une seule fois par partie.
        public bool TakeBag(int player, string bagId)
        {
            HeroLoadout l = Party[player];
            if (l.Bag != null) return false;
            StartBonus bag = BagOffers(player).FirstOrDefault(o => o.Id == bagId);
            if (bag == null) return false;
            l.Bag = bag.Id;
            l.Style = bag.Style;
            DropBasics(player, bag.Remove);
            foreach (string id in bag.Cards) l.Deck.Add(new CardInst { Def = Catalog.Cards[id] });
            if (bag.RelicId != null) GiveRelic(player, bag.RelicId);
            for (int n = 0; n < bag.Upgrades; n++)
            {
                // D'abord les gestes qui font le caractère de la classe, ensuite les cartes de base.
                int i = l.Deck.FindIndex(q => !q.Up && q.Def.Kind != CardKind.Malediction && l.Deck.Count(o => o.Def.Id == q.Def.Id) == 1);
                if (i < 0) i = BasicIndex(player, true);
                if (i < 0) break;
                l.Deck[i].Up = true;
            }
            return true;
        }

        /// La carte de base à retirer en premier : celle qu'il a en le plus d'exemplaires (une Attaque à égalité). -1 : il n'en a plus.
        /// notUpgraded : ne compte que les cartes pas encore améliorées.
        public int BasicIndex(int player, bool notUpgraded = false)
        {
            List<CardInst> deck = Party[player].Deck;
            var best = deck.Where(q => q.Def.Rarity == Rarity.Depart && q.Mention == null && (!notUpgraded || !q.Up)).GroupBy(q => q.Def.Id)
                .Where(g => notUpgraded || deck.Count(o => o.Def.Id == g.Key) >= 2)
                .OrderByDescending(g => deck.Count(o => o.Def.Id == g.Key)).ThenBy(g => g.First().Def.Kind == CardKind.Attaque ? 0 : 1).FirstOrDefault();
            if (best == null) return -1;
            // De préférence un exemplaire pas amélioré.
            CardInst pick = best.OrderBy(q => q.Up ? 1 : 0).First();
            return deck.IndexOf(pick);
        }

        private void DropBasics(int player, int n)
        {
            for (int i = 0; i < n; i++)
            {
                int at = BasicIndex(player);
                if (at < 0) return;
                Party[player].Deck.RemoveAt(at);
            }
        }

        /// Le style que suit ce joueur : celui de son bagage, sinon celui dont il a le plus de souvenirs. Null : aucun encore.
        public string StyleOf(int player)
        {
            HeroLoadout l = Party[player];
            if (l.Style != null) return l.Style;
            return l.Deck.Where(q => q.Def.Rarity != Rarity.Depart && q.Def.Archetype != null && Catalog.Styles.TryGetValue(q.Def.Archetype, out StyleInfo s) && s.ClassId == l.ClassId)
                .GroupBy(q => q.Def.Archetype).OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault();
        }

        /// Une carte de départ peut laisser sa place au souvenir qu'on prend (le Troc).
        public bool CanSwap(int player, int deckIndex)
        {
            List<CardInst> deck = Party[player].Deck;
            return deckIndex >= 0 && deckIndex < deck.Count && deck[deckIndex].Def.Rarity == Rarity.Depart;
        }

        /// Le Troc : le souvenir prend la place d'une carte de départ au lieu de s'ajouter au jeu. Le jeu ne grossit pas, il s'affine.
        public bool Swap(int player, ArcanaCard card, int deckIndex)
        {
            if (!Catalog.Balance.RewardSwap || !CanSwap(player, deckIndex)) return false;
            Party[player].Deck[deckIndex] = new CardInst { Def = card };
            return true;
        }
    }
}
