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

    /// Un paquet de souvenirs : la récompense d'un combat. On en propose plusieurs, le joueur en prend un, entier.
    public sealed class CardPack
    {
        /// « style_<archétype> » ou « pele_mele ».
        public string Id;
        /// Le nom à afficher (« La Forge », « Pêle-Mêle ») et une phrase sur ce que fait le style.
        public string Name;
        public string Text;
        /// L'archétype du paquet (clé de Catalog.Styles), null pour le pêle-mêle.
        public string Style;
        /// Vrai si c'est le style du joueur : à signaler à l'écran (« ton style »).
        public bool Mine;
        /// Combien de cartes sortent du deck si on prend ce paquet (à écrire à l'écran) : d'abord les cartes de base en double.
        public int Remove;
        /// « Le Tri » : parmi ces cartes qui sortent, combien le joueur doit choisir lui-même (il n'a plus assez de cartes de base en double).
        /// 0 : rien à choisir. Sinon l'écran lui fait désigner Sort cartes dans son deck ou dans le paquet (voir ArcanaRun.TakePack).
        public int Sort;
        public List<ArcanaCard> Cards = new List<ArcanaCard>();
        /// Pour chaque carte du paquet (même ordre que Cards) : la ligne « Va avec : … » qui cite les cartes du deck du joueur
        /// qui vont avec elle, ou null si rien ne va avec. À écrire sous la carte.
        public List<string> Links = new List<string>();
    }

    /// Où en est un joueur dans son style : combien de cartes gagnées, quel palier de Maîtrise, combien il en faut pour le suivant.
    public sealed class StyleProgress
    {
        /// L'archétype (clé de Catalog.Styles) et son nom à afficher. Null : aucun style encore.
        public string Style; public string Name;
        public int Count;
        /// 0 rien, 1 premier palier (une carte du style en plus au début du combat), 2 second palier (la première du tour coûte 1 de moins).
        public int Level;
        /// Le nombre de cartes du prochain palier, 0 s'il n'y en a plus.
        public int Next;
    }

    public static class ArcanaBag
    {
        /// Le style dont le joueur a le plus de cartes gagnées (à égalité, celui de son bagage) et son palier de Maîtrise.
        public static StyleProgress Progress(ArcanaCatalog cat, HeroLoadout l)
        {
            Balance b = cat.Balance;
            var n = new Dictionary<string, int>();
            // Une carte pont (Archetype2) compte pour ses deux styles.
            foreach (CardInst c in l.Deck)
                foreach (string a in new[] { c.Def.Archetype, c.Def.Archetype2 })
                    if (c.Def.Rarity != Rarity.Depart && a != null && cat.Styles.TryGetValue(a, out StyleInfo s) && s.ClassId == l.ClassId)
                        n[a] = (n.TryGetValue(a, out int q) ? q : 0) + 1;
            string best = l.Style != null && cat.Styles.ContainsKey(l.Style) ? l.Style : null;
            foreach (KeyValuePair<string, int> kv in n.OrderBy(kv => kv.Key, StringComparer.Ordinal))
                if (best == null || kv.Value > (n.TryGetValue(best, out int cur) ? cur : 0)) best = kv.Key;
            var p = new StyleProgress { Style = best, Name = best != null ? cat.Styles[best].Name : null, Count = best != null && n.TryGetValue(best, out int got) ? got : 0 };
            p.Level = p.Count >= b.MasterySecond ? 2 : p.Count >= b.MasteryFirst ? 1 : 0;
            p.Next = p.Level == 0 ? b.MasteryFirst : p.Level == 1 ? b.MasterySecond : 0;
            return p;
        }

        public static void Build(ArcanaCatalog c)
        {
            void S(string cls, string id, string name, string text, params string[] pack)
            {
                var s = new StyleInfo { Id = id, ClassId = cls, Name = name, Text = text };
                s.Pack.AddRange(pack);
                c.Styles[id] = s;
            }
            S(ArcanaContent.Crapaud, "carapace", "Le Rocher", "Empile de l'Armure, puis frappe avec.", "ecrasement", "forteresse", "vague_de_vase");
            S(ArcanaContent.Crapaud, "entaille", "La Scie", "Pose des Entailles : chaque coup de toute la table fait plus mal.", "morsure_baveuse", "bond", "rouleau");
            S(ArcanaContent.Crapaud, "riposte", "L'Oursin", "Prends les coups à la place des autres : qui te frappe se pique.", "provocation", "gonflement", "verrues");
            S(ArcanaContent.Crapaud, "forge", "La Forge", "Une seule épée, qui grossit pendant tout le combat.", "coup_d_enclume", "fourneau", "main_sur_la_garde");
            S(ArcanaContent.Rat, "babioles", "La Pluie", "Inonde ta main de Babioles à 0 énergie.", "poignee", "cape", "aiguisees");
            S(ArcanaContent.Rat, "enchainement", "Le Bonneteau", "Pioche, défausse, enchaîne : plus tu joues de cartes, plus la dernière frappe.", "flechette", "entourloupe", "final");
            S(ArcanaContent.Rat, "gage", "La Saisie", "Empile du Gage : l'ange tombe dès que ses PV passent dessous.", "chapardage", "chapardage", "surenchere");
            S(ArcanaContent.Rat, "double", "Le Double", "Copie tes cartes, et celles des autres.", "faux_jumeau", "bis", "singerie");
            S(ArcanaContent.Hibou, "formes", "Clair-Obscur", "Passe de Lumière en Ombre : ton Armure devient des dégâts.", "eclipse", "aube", "clair_obscur");
            S(ArcanaContent.Hibou, "veille", "La Longue Nuit", "Garde tes cartes en main : elles grandissent à chaque tour.", "vigile", "serres", "aureole");
            S(ArcanaContent.Hibou, "aveu", "Le Confessionnal", "Fais avouer les anges : toute la table se protège en frappant.", "sermon", "sermon", "penitence");
            S(ArcanaContent.Hibou, "cierges", "Les Cierges", "Allume des cierges qui agissent seuls à la fin de chaque tour.", "cierge_rouge", "cierge_blanc", "souffle");
            S(ArcanaContent.Hibou, "benediction", "Le Berger", "Joue sur tes alliés : force, pioche, énergie.", "hululement", "plume", "charite");
            S(ArcanaContent.Serpent, "brulure", "Le Four", "Un poison qui ronge à chaque tour, et qu'on double.", "venin", "braise", "catalyseur");
            S(ArcanaContent.Serpent, "mue", "La Peau Morte", "Brûle tes propres cartes : chaque Mue te protège, et ta peau repousse quand tu n'as plus rien à piocher.", "mue", "fouet_de_peau", "cendres");
            S(ArcanaContent.Serpent, "sang", "Le Sang", "Paie en PV pour piocher et frapper plus fort.", "saignee", "morsure_profonde", "ventouse");
            S(ArcanaContent.Serpent, "familier", "La Bête", "Une créature qui mord pour toi et prend les coups à ta place.", "oeuf", "au_pied", "becquee");
            S(ArcanaContent.Serpent, "gober", "La Gueule", "Avale tout rond les anges affaiblis : chaque Bouchée te rend de l'énergie et fait grossir ton Ventre pour toute la partie.", "salive", "crochet", "gueule_beante");
            S(ArcanaContent.Serpent, "alambic", "Le Grand Feu", "De l'énergie en plus, dépensée d'un seul coup.", "alambic", "geyser", "chaudron");
        }

        /// Le nom du style d'une carte, à écrire dessus (« La Forge »). Null : carte de base, louche, jeton.
        public static string StyleName(ArcanaCatalog c, ArcanaCard d) =>
            d != null && d.Archetype != null && c.Styles.TryGetValue(d.Archetype, out StyleInfo s) && s.ClassId == d.ClassId
                ? s.Name + (d.Archetype2 != null && c.Styles.TryGetValue(d.Archetype2, out StyleInfo s2) ? " · " + s2.Name : "") : null;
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
                    Id = "style_" + s.Id, Kind = BagKind.Style, Name = s.Name, Style = s.Id, Remove = PackRemoveNow, Cards = s.Pack.ToList(),
                    Text = s.Text + " Tu reçois " + string.Join(", ", s.Pack.GroupBy(x => x).Select(g => (g.Count() > 1 ? g.Count() + " " : "") + Catalog.Cards[g.Key].Name))
                        + (PackRemoveNow == 1 ? ", à la place d'une carte de base." : ", à la place de " + PackRemoveNow + " cartes de base.")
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
                int i = BasicIndex(player, true);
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
            return ArcanaBag.Progress(Catalog, l).Style;
        }

        // ---------- Les paquets : la récompense d'un combat (demande de Loïc du 8 décembre, 16 h 12) ----------

        /// Nombre de cartes par paquet. Partie courte : Balance.PackSize. Partie complète (Chapter > 0) : Balance.PackSizeLong selon le combat
        /// (ordinaire, élite, boss), parce qu'on y gagne beaucoup plus de combats.
        public int PackSize(int tier)
        {
            Balance b = Catalog.Balance;
            return Steps < 0 && Chapter > 0 ? b.PackSizeLong[Math.Max(0, Math.Min(b.PackSizeLong.Length - 1, tier))] : b.PackSize;
        }

        /// La Maîtrise d'un joueur, pour l'écran des paquets (« La Scie : 3 cartes sur 4 »).
        public StyleProgress MasteryOf(int player) => ArcanaBag.Progress(Catalog, Party[player]);

        public List<CardPack> PackOffers(int player) => PackOffers(player, OfferTier);

        /// Les paquets proposés à un joueur après un combat : le premier est de son style, le deuxième d'un autre style de sa classe,
        /// le dernier est un pêle-mêle (où peut se glisser une carte louche). Les raretés suivent le combat gagné, comme pour Offers.
        /// Chaque appel refait le tirage : le déroulé garde la liste qu'il a montrée.
        public List<CardPack> PackOffers(int player, int tier)
        {
            Balance b = Catalog.Balance;
            int size = PackSize(tier);
            string mine = StyleOf(player);
            if (size <= 1)
                return Offers(player, tier).Select(c => new CardPack { Id = c.Id, Name = c.Name, Text = ArcanaBag.StyleName(Catalog, c), Style = c.Archetype, Mine = mine != null && c.Archetype == mine, Cards = { c }, Links = { GoesWithLine(player, c) } }).ToList();
            HeroClass cls = Catalog.Classes[Party[player].ClassId];
            List<ArcanaCard> clean = cls.Loot.Select(id => Catalog.Cards[id]).Where(d => !d.Louche).ToList();
            List<ArcanaCard> louche = cls.Loot.Select(id => Catalog.Cards[id]).Where(d => d.Louche).ToList();
            int[] odds = RarityOdds(player, tier), oddsMix = RarityOdds(player, Math.Min(2, tier + 1));
            int want = b.RewardOffers + RelicsOf(player).Sum(r => r.Sum(RelicKind.ExtraOffer));
            List<string> styles = Catalog.Styles.Values.Where(s => s.ClassId == cls.Id && clean.Count(d => d.InStyle(s.Id)) >= size).Select(s => s.Id).OrderBy(_ => Rng.Next(1000)).ToList();
            if (mine != null && styles.Remove(mine)) styles.Insert(0, mine);
            var used = new HashSet<ArcanaCard>();
            var packs = new List<CardPack>();
            for (int k = 0; k < want; k++)
            {
                // Le dernier paquet est le pêle-mêle ; les autres ont chacun leur style.
                string theme = k < want - 1 && k < styles.Count ? styles[k] : null;
                var pack = new CardPack
                {
                    Remove = PackRemoveNow,
                    Id = theme != null ? "style_" + theme : "pele_mele", Style = theme, Mine = theme != null && theme == mine,
                    Name = theme != null ? Catalog.Styles[theme].Name : "Pêle-Mêle", Text = theme != null ? Catalog.Styles[theme].Text : "Un peu de tout, sans plan, mais des cartes plus rares."
                };
                List<ArcanaCard> pool = theme != null ? clean.Where(d => d.InStyle(theme)).ToList() : clean;
                for (int n = 0; n < size; n++)
                {
                    int[] o = theme != null ? odds : oddsMix;
                    int roll = Rng.Next(o.Sum()), i = 0;
                    while (i < o.Length - 1 && roll >= o[i]) { roll -= o[i]; i++; }
                    int rank = ArcanaCombat.RarityRank(Tiers[i]);
                    // La rareté tirée, sinon la plus proche qui reste dans ce style.
                    ArcanaCard pick = pool.Where(d => !used.Contains(d)).OrderBy(d => Math.Abs(ArcanaCombat.RarityRank(d.Rarity) - rank)).ThenBy(_ => Rng.Next(1000)).FirstOrDefault();
                    if (pick == null) break;
                    used.Add(pick); pack.Cards.Add(pick);
                }
                if (pack.Cards.Count > 0) packs.Add(pack);
            }
            bool good = packs.Any(p => p.Cards.Any(d => ArcanaCombat.RarityRank(d.Rarity) >= 3));
            Pity[player] = good ? 0 : (Pity.TryGetValue(player, out int pity) ? pity : 0) + 1;
            if (louche.Count > 0 && packs.Count > 0 && Rng.Next(100) < b.LoucheOfferPercent)
            {
                // La carte louche se glisse dans le pêle-mêle, à la place de sa carte la moins rare.
                CardPack last = packs[packs.Count - 1];
                int low = Enumerable.Range(0, last.Cards.Count).OrderBy(q => ArcanaCombat.RarityRank(last.Cards[q].Rarity)).First();
                last.Cards[low] = louche[Rng.Next(louche.Count)];
            }
            foreach (CardPack p in packs) { p.Links = p.Cards.Select(c => GoesWithLine(player, c)).ToList(); p.Sort = p.Cards.Count > 1 ? SortCount(player) : 0; }
            return packs;
        }

        /// « Va avec : … » : les cartes du deck de ce joueur qui vont avec la carte proposée (ArcanaLinks). Liste vide : aucune.
        public List<ArcanaCard> GoesWith(int player, ArcanaCard card, int max = 3) => ArcanaLinks.GoesWith(card, Party[player].Deck, max);
        /// La même chose en une ligne prête à écrire sous la carte, ou null.
        public string GoesWithLine(int player, ArcanaCard card) => ArcanaLinks.Line(card, Party[player].Deck);

        /// Combien de cartes de base un paquet fait sortir du deck : PackRemove, ou PackRemoveMap sur la grande carte (Steps >= 0),
        /// où les combats sont plus rares : chaque paquet doit changer le deck davantage.
        public int PackRemoveNow => Steps >= 0 ? Catalog.Balance.PackRemoveMap : Catalog.Balance.PackRemove;

        /// Le joueur prend un paquet entier : toutes ses cartes entrent dans son deck, et Balance.PackRemove carte(s) de base en sortent
        /// (celles qu'il a le plus en double). Rend les cartes de base retirées, pour le dire à l'écran. Un paquet d'une seule carte
        /// (partie complète, combat ordinaire) ne retire rien : le joueur peut la troquer (Swap).
        public List<ArcanaCard> TakePack(int player, CardPack pack) => TakePack(player, pack, null);

        /// « Le Tri » : vrai sur la grande carte (Steps >= 0) quand Balance.PackSort est allumé.
        public bool PackSortNow => Catalog.Balance.PackSort && Steps >= 0;

        /// Combien de cartes ce joueur devra choisir lui-même de sortir s'il prend un paquet maintenant (0 tant qu'il lui reste assez de cartes de base en double).
        public int SortCount(int player)
        {
            if (!PackSortNow) return 0;
            List<CardInst> deck = Party[player].Deck;
            int doubles = deck.Where(c => c.Def.Rarity == Rarity.Depart).GroupBy(c => c.Def.Id).Sum(g => g.Count() - 1);
            return Math.Max(0, PackRemoveNow - doubles);
        }

        /// Une carte peut-elle sortir au Tri ? Tout sauf une Malédiction (on ne se débarrasse pas d'un Stigmate en prenant un paquet).
        public static bool CanSort(CardInst c) => c != null && c.Def.Kind != CardKind.Malediction;

        /// Le joueur prend un paquet entier. « sort » : les cartes qu'il choisit de sortir quand le Tri le demande (pack.Sort), désignées par leur
        /// place : 0..n-1 = son deck tel qu'il est AVANT de prendre le paquet, n + k = la k-ième carte du paquet. S'il n'en désigne pas assez
        /// (ou null), le jeu choisit pour lui les cartes les moins utiles (ArcanaBot.PickSort). Rend toutes les cartes sorties, pour le dire à l'écran.
        public List<ArcanaCard> TakePack(int player, CardPack pack, IList<int> sort)
        {
            var gone = new List<ArcanaCard>();
            if (pack == null) return gone;
            HeroLoadout l = Party[player];
            int toSort = pack.Cards.Count > 1 ? SortCount(player) : 0;
            List<CardInst> before = l.Deck.ToList();
            var added = new List<CardInst>();
            if (pack.Cards.Count > 1)
                for (int n = 0; n < PackRemoveNow - toSort; n++)
                {
                    int at = BasicIndex(player);
                    if (at < 0) break;
                    gone.Add(l.Deck[at].Def);
                    l.Deck.RemoveAt(at);
                }
            foreach (ArcanaCard c in pack.Cards) { var ci = new CardInst { Def = c }; added.Add(ci); l.Deck.Add(ci); }
            if (toSort > 0)
            {
                var cut = new List<CardInst>();
                if (sort != null)
                    foreach (int i in sort)
                    {
                        CardInst c = i >= 0 && i < before.Count ? before[i] : i >= before.Count && i < before.Count + added.Count ? added[i - before.Count] : null;
                        if (cut.Count < toSort && CanSort(c) && l.Deck.Contains(c) && !cut.Contains(c)) cut.Add(c);
                    }
                if (cut.Count < toSort)
                    cut.AddRange(ArcanaBot.PickSort(Catalog, l, l.Deck.Where(c => !cut.Contains(c)).ToList(), toSort - cut.Count, l.Possessed ? BotStyle.Traitre : BotStyle.Coordonne));
                foreach (CardInst c in cut) { gone.Add(c.Def); l.Deck.Remove(c); }
            }
            // Sans bagage de style, le premier paquet de style lance le fil rouge.
            if (l.Style == null && pack.Style != null && Catalog.Styles.ContainsKey(pack.Style)) l.Style = pack.Style;
            return gone;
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
