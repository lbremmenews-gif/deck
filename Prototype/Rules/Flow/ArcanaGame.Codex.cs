using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules.Arcana;

namespace Deck.Rules.Flow
{
    /// Une classe dans la collection : qui elle est, et toutes ses cartes rangées de la plus courante à la plus rare.
    [Serializable]
    public sealed class CodexClassV
    {
        public string id = "";
        public string name = "";
        public string animal = "";
        public int maxHp;
        public string mechanic = "";       // le nom de sa mécanique propre
        public string mechanicText = "";   // ce qu'elle fait, en une phrase
        public string innateName = "";
        public string innateText = "";
        public List<CardV> cards = new List<CardV>();
    }

    /// Un ange dans la collection : sa règle propre, et les planches à jouer pour son coup et sa fin.
    [Serializable]
    public sealed class CodexFoeV
    {
        public string id = "";
        public string name = "";
        public string text = "";
        public string ruleName = "";
        public string rule = "";
        public int hp;
        public int chapter;      // le premier chapitre où on le croise (0 : partie courte ou renfort)
        public bool elite;
        public bool boss;
        public string strike = "";
        public string death = "";
    }

    /// Une page de « Comment jouer » : un titre et trois ou quatre phrases, sans jargon.
    [Serializable]
    public sealed class HowToV
    {
        public string title = "";
        public string text = "";
    }

    /// La collection : tout ce que le jeu contient, à feuilleter depuis le menu. La même pour tous, elle ne dit rien de la partie en cours.
    [Serializable]
    public sealed class CodexV
    {
        public List<CodexClassV> classes = new List<CodexClassV>();
        public List<CardV> neutral = new List<CardV>();
        public List<CardV> boss = new List<CardV>();        // les cartes de Melchisédech
        public List<RelicV> relics = new List<RelicV>();
        public List<FioleV> fioles = new List<FioleV>();
        public List<CodexFoeV> foes = new List<CodexFoeV>();
        public List<KeywordV> keywords = new List<KeywordV>();
        public List<HowToV> howTo = new List<HowToV>();     // « Comment jouer », en neuf petites pages
    }

    public sealed partial class ArcanaGame
    {
        private static int RarityRank(Rarity r)
        {
            switch (r)
            {
                case Rarity.Depart: return 0;
                case Rarity.Commune: return 1;
                case Rarity.PeuCommune: return 2;
                case Rarity.Rare: return 3;
                case Rarity.Legendaire: return 4;
                case Rarity.Mythique: return 5;
                case Rarity.Interdit: return 6;
                default: return 7;   // jetons : créés par d'autres cartes
            }
        }

        /// <summary>« Comment jouer » : le jeu expliqué à quelqu'un qui s'assoit à la table pour la première fois. Les chiffres viennent des règles.</summary>
        public static List<HowToV> HowTo(Balance b)
        {
            HowToV P(string title, string text) => new HowToV { title = title, text = text };
            return new List<HowToV>
            {
                P("Le but", "Vous montez au Paradis pour le défaire, un ciel après l'autre. Mais l'un de vous est possédé par Melchisédech : il joue comme les autres, et il travaille en secret à faire tomber la table."),
                P("Ton tour", "Tu pioches " + b.HandSize + " cartes et tu reçois " + b.Energy + " énergies. Chaque carte coûte de l'énergie. Tout le monde joue en même temps, dans l'ordre qu'il veut : parlez-vous, c'est là que naissent les combos. Ce que tu ne joues pas part à la défausse."),
                P("Les anges", "Ils annoncent leur coup au-dessus de leur tête, puis ils frappent toute la table. Chacun pare pour soi. L'Armure ne tient qu'un tour : elle retombe à zéro au début du tour suivant."),
                P("Les Marques et l'Assaut général", "Chaque héros pose sa Marque sur les anges : Entaille, Brûlure, Aveu, Gage. Dès qu'un ange a été marqué par tous les héros debout, l'Assaut général part : il perd " + b.AssaultPercent + " % de ses PV, il est sonné un tour, chacun pioche " + b.AssaultDraw + " carte et gagne " + b.AssaultEnergy + " énergie. Sous l'ange, quatre cases disent qui manque."),
                P("Entre deux combats", "Après chaque combat, tu choisis un souvenir : une nouvelle carte parmi trois. Le chemin se vote. Au Carole Hotel, on se soigne, on améliore une carte et on achète au Colporteur. Tu portes jusqu'à " + b.FioleSlots + " fioles : à boire, à lancer sur un ange, ou à tendre à un allié."),
                P("Les événements", "Les combats sont durs. Ce qui fait gagner la table, ce sont les événements votés : coffres de reliques, soins, souvenirs rares. Votez bien, ils paient fort. Le possédé peut les gâcher sans se montrer."),
                P("Le possédé", "Il a des Voix : des coups en douce pendant les combats, dont personne ne voit d'où ils viennent. Tant qu'il reste caché, il amasse de la Dîme et s'en sert pour renforcer le Paradis. Si c'est toi : aide juste assez pour qu'on te croie."),
                P("L'enquête", "Après chaque combat, un procès-verbal dit à tous ce que chacun a fait, et la Taupe glisse une piste vraie à un seul joueur. Elle dit un fait, jamais un nom : à toi de trouver qui dans le procès-verbal. Note qui tu écartes, épingle ton soupçon. La nuit, une piste de plus : celle-là peut mentir, le possédé peut la falsifier."),
                P("Le Conseil, le tribunal et la fin", "Après chaque gardien, le Conseil : on élit un Chef, on vote à qui vont les Atouts, on épingle un suspect. Un seul tribunal, à la moitié de la partie : la table vote pour délivrer celui qu'elle croit possédé. Au dernier combat, le possédé joue Melchisédech : la table gagne si elle le bat, lui si tous les héros tombent."),
            };
        }

        private List<CardV> CodexCards(IEnumerable<ArcanaCard> cards)
        {
            var list = new List<CardV>();
            foreach (ArcanaCard d in cards.OrderBy(c => RarityRank(c.Rarity)).ThenBy(c => c.Cost).ThenBy(c => c.Name, StringComparer.Ordinal))
                list.Add(CardOf(d, list.Count));
            return list;
        }

        /// <summary>La collection sans partie en cours (menu d'accueil) : on la bâtit sur le catalogue seul.</summary>
        public static CodexV CodexOf(ArcanaCatalog cat = null) => new ArcanaGame(cat ?? ArcanaContent.Build(), 1).Codex();

        /// <summary>La collection entière (cartes par classe, cartes de Melchisédech, reliques, fioles, anges, mots-clés).
        /// Elle ne dépend pas de la partie : on peut l'afficher depuis le menu, avant même de jouer.</summary>
        public CodexV Codex()
        {
            var v = new CodexV();
            foreach (string id in new[] { ArcanaContent.Rat, ArcanaContent.Crapaud, ArcanaContent.Hibou, ArcanaContent.Serpent })
            {
                if (!Cat.Classes.TryGetValue(id, out HeroClass h)) continue;
                var c = new CodexClassV
                {
                    id = h.Id, name = h.Name ?? "", animal = h.Animal ?? "", maxHp = h.MaxHp, mechanic = h.Mechanic ?? "", mechanicText = h.MechanicText ?? "",
                    innateName = h.InnateName ?? "", innateText = h.InnateText ?? ""
                };
                c.cards = CodexCards(Cat.Cards.Values.Where(x => x.ClassId == id && x.Kind != CardKind.Malediction));
                v.classes.Add(c);
            }
            var classIds = new HashSet<string>(v.classes.Select(c => c.id));
            v.neutral = CodexCards(Cat.Cards.Values.Where(x => !classIds.Contains(x.ClassId ?? "")));
            int n = 0;
            foreach (BossCard b in Cat.BossCards.Values.OrderBy(b => b.Cost).ThenBy(b => b.Name, StringComparer.Ordinal))
                v.boss.Add(new CardV
                {
                    index = n++, id = b.Id, name = b.Name, text = (b.Text ?? "").Replace("{0}", (b.Move != null ? b.Move.Amount : 0).ToString()), cost = b.Cost, aim = b.NeedsTarget ? 2 : 0,
                    kind = "boss", classId = "malediction", rarity = "boss", glyph = BossGlyph(b.Move != null ? b.Move.Op.ToString() : ""), flavor = b.Flavor ?? ""
                });
            foreach (Relic r in Cat.Relics.Values.OrderBy(r => r.Insigne).ThenBy(r => r.ClassId ?? "", StringComparer.Ordinal).ThenBy(r => r.Name, StringComparer.Ordinal))
                v.relics.Add(RelicOf(r, true));
            foreach (Fiole f in Cat.Fioles.Values.OrderBy(f => f.Rare).ThenBy(f => f.Name, StringComparer.Ordinal))
                v.fioles.Add(FioleOf(f, v.fioles.Count));
            // Les anges, dans l'ordre où on les croise : le premier chapitre où ils apparaissent, les élites puis les gardiens en dernier.
            var first = new Dictionary<string, Encounter>();
            foreach (Encounter e in Cat.Encounters.Values.OrderBy(e => e.Chapter == 0 ? 99 : e.Chapter).ThenBy(e => e.Boss).ThenBy(e => e.Elite))
                foreach (string fid in e.Foes)
                    if (!first.ContainsKey(fid)) first[fid] = e;
            foreach (Foe f in Cat.Foes.Values)
            {
                first.TryGetValue(f.Id, out Encounter e);
                v.foes.Add(new CodexFoeV
                {
                    id = f.Id, name = f.Name ?? "", text = f.Text ?? "", ruleName = f.RuleName ?? "", rule = f.Rule ?? "", hp = f.Hp,
                    chapter = e != null ? e.Chapter : 0, elite = e != null && e.Elite, boss = e != null && e.Boss,
                    strike = FlowContent.StrikeOf(f.Id), death = FlowContent.DeathOf(f.Id)
                });
            }
            v.foes = v.foes.OrderBy(f => f.chapter == 0 ? 99 : f.chapter).ThenBy(f => f.boss).ThenBy(f => f.elite).ThenBy(f => f.name, StringComparer.Ordinal).ToList();
            v.keywords = FlowGlossary.All;
            v.howTo = HowTo(Cat.Balance);
            return v;
        }
    }
}
