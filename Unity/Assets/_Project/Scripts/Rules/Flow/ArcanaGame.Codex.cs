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

        /// <summary>Vrai (par défaut) : « Comment jouer » explique la partie sur la grande carte ; faux : l'ancienne partie en chapitres.</summary>
        public static bool HowToGrandMap = true;

        /// <summary>« Comment jouer » : le jeu expliqué à quelqu'un qui s'assoit à la table pour la première fois. Les chiffres viennent des règles.</summary>
        /// eyes (par défaut) : le possédé des trois yeux (refonte du 13 décembre) ; faux : l'ancien (sabotages, boule troublée).
        public static List<HowToV> HowTo(Balance b, bool grid = true, bool eyes = true)
        {
            HowToV P(string title, string text) => new HowToV { title = title, text = text };
            string turn = "Tu pioches " + b.HandSize + " cartes et tu reçois " + b.Energy + " énergies. Chaque carte coûte de l'énergie. Tout le monde joue en même temps, dans l'ordre qu'il veut : parlez-vous, c'est là que naissent les combos. Ce que tu ne joues pas part à la défausse.";
            string marks = "Chaque héros pose sa Marque sur les anges. Entaille : chaque coup lui fait plus mal. Brûlure : il perd des PV à la fin du tour. Aveu : ta première carte sur lui te donne de l'Armure. Gage : il tombe s'il lui reste peu de PV. Les états sont écrits sous chaque carte : rouge pour un malus, vert pour un bonus.";
            if (grid)
            {
                // La partie en étages (demande de Loïc du 9 décembre) : une Porte par étage, le Chef seul voit autour et lit la boule de voyance,
                // la vie rare et les Carole Hotels vus de tous, les sabotages.
                FlowOptions go = FlowOptions.GrandMap();
                var m = go.Map;
                GrandMapRules small = m.ForFloor(0), last = m.ForFloor(m.Floors - 1);
                return new List<HowToV>
                {
                    P("Le but", "Vous êtes perdus au Paradis. Montez ses " + m.Floors + " étages : à chacun, trouvez la Porte et battez le sous-boss qui la garde. Tout en haut, Melchisédech garde la dernière. Mais l'un de vous est possédé par lui : il joue comme les autres, il sait où sont les Portes, et il travaille en secret à vous perdre en route."),
                    P("Ton tour", turn),
                    P("Les anges", "Ils annoncent leur coup au-dessus de leur tête, puis ils frappent toute la table. Chacun pare pour soi. L'Armure ne tient qu'un tour : elle retombe à zéro au début du tour suivant. Plus la table a marché, plus les anges sont forts."),
                    P("Les Marques et les états", marks),
                    P("Les étages", "Un étage est une carte de cases cachées, départ au milieu. La table ne voit que les cases traversées et les Carole Hotels. Dessine dessus au feutre. À chaque pas, " + (m.ChiefDecides ? "le Chef choisit où aller" : "on vote une direction") + ", et les anges deviennent plus forts : ne traînez pas. Parfois, un Péage barre la route : payer, porter un fardeau ou se battre."),
                    // un Chef par étage, le Conclave, la Suite présidentielle (essai du 13 décembre au soir, ArcanaGame.Chief.cs et ArcanaGame.Suite.cs)
                    // « Le Chef tranche » et « Je conteste ! » (13 décembre au soir, ArcanaGame.Tranche.cs)
                    m.ChiefPerFloor && m.Contest
                    ? P("Le Chef et la boule", "Un Chef pour tout l'étage : choisissez quelqu'un de confiance. Lui seul voit autour et lit la boule de voyance. Il donne le nombre de pas, le vrai ou un autre" + (m.ChiefDecides ? ", et choisit la direction" : "") + ". Une fois par étage, « Je conteste ! » montre la boule à tous : menteur, il tombe ; sinon, tu perds " + ContestHurt + " PV. Les Conclaves le changent aussi.")
                    : m.ChiefPerFloor
                    ? P("Le Chef et la boule", "On élit un Chef pour tout l'étage : choisissez quelqu'un de confiance. Lui seul voit les cases autour. À chaque case, il touche la boule de voyance, qui lui dit à combien de pas est la Porte, et donne un chiffre, le vrai ou un autre. " + (m.Conclaves <= 0 ? "Au Carole Hotel, Napoléon vend la place de Chef pour toute la partie." : m.Conclaves == 1 ? "Un Conclave par étage peut le changer, sauf si Napoléon a vendu la place pour la partie." : (m.Conclaves == 2 ? "Deux" : m.Conclaves.ToString()) + " Conclaves par étage, vus de tous, permettent de le changer. Trop lent, il est remplacé."))
                    : P("Le Chef et la boule", "On élit un Chef à chaque étage, puis tous les " + small.Mandate + " pas. Lui seul voit les cases autour de la table. À chaque case, il clique la boule de voyance : elle lui dit à combien de pas est la Porte. Il annonce un chiffre, le vrai ou un autre. Les annonces restent écrites : coche-en une pour voir les cases qu'elle désigne."),
                    // la bourse secrète et le Diable de la chambre 145 (demande de Loïc du 12 décembre, ArcanaGame.Devil.cs) : les pages sont pleines (330 signes)
                    // paquets au début, puis une carte (demande de Loïc du 13 décembre, Balance.PackEarly)
                    P("Ton deck et ta vie", "Tu pars avec des attaques et des armures simples. " + (b.PackEarly < 0 ? "Après chaque combat, un paquet de " + b.PackSize + " cartes rejoint ton deck." : b.PackEarly == 0 ? "Au départ, un bagage lance ton deck. Après chaque combat, tu choisis une carte parmi " + b.RewardOffers + "." : "Après " + (b.PackEarly > 1 ? "chacun des " + b.PackEarly + " premiers combats" : "le premier combat") + ", tu prends un paquet de " + b.PackSize + " cartes ; ensuite, une seule carte au choix.") + " Les cartes d'un même style vont ensemble. La vie est rare : presque rien ne soigne. Le Carole Hotel soigne, et toute la table le voit. Tes pièces, toi seul les vois."),
                    // les trois yeux (refonte du possédé du 13 décembre, ArcanaGame.Eyes.cs) : la page garde la Révélation et le Diable
                    eyes && go.EyesSabotages ? P("Le possédé", "Il voit toute la carte et peut mentir sur la boule. Melchisédech lui prête trois yeux, chacun une fois par étage : doubler les coups sur un héros, soigner un ange, piéger une case. Plus quatre sabotages et, une fois, déplacer la Porte. On voit tout, pas qui. Dès le 2e étage, il peut se révéler. Le Diable vend sa place.") :
                    eyes ? P("Le possédé", "Il voit toute la carte et peut mentir sur la boule. Melchisédech lui prête trois yeux, chacun une fois par étage : l'un double les coups sur un héros, l'un soigne un ange, l'un piège une case. Une fois par partie, il déplace la Porte. On voit tout, pas qui. Dès le 2e étage, il peut se révéler. Le Diable de la 145 vend sa place.") :
                    P("Le possédé", "Il voit toute la carte. Chef, il peut mentir sur la boule. Trois sabotages de cases ; " + (BallSabotages == 2 ? "deux" : BallSabotages.ToString()) + " fois, il trouble la boule. La table voit ce qu'il en reste. Dès le 2e étage, il peut se révéler en combat. Au Carole Hotel, le Diable de la 145 vend sa place " + new DevilRules().Price + " pièces : on saura, pas qui. Si c'est toi : aide assez pour qu'on te croie."),
                    // un tribunal à chaque fin d'étage (demande de Loïc du 14 décembre, GrandMapRules.TribunalEveryFloor)
                    eyes && m.TribunalEveryFloor ? P("L'enquête, le tribunal et la fin", "Après chaque combat, un procès-verbal dit ce que chacun a fait, et la Taupe glisse une piste vraie à un joueur ; le possédé, de fausses. À la fin de chaque étage, après la Porte, le tribunal : démasqué, le possédé coûte un œil à Melchisédech. À la dernière Porte, il joue Melchisédech : battez-le, ou tombez tous.") :
                    eyes ? P("L'enquête, le tribunal et la fin", "Après chaque combat, un procès-verbal dit ce que chacun a fait, et la Taupe glisse une piste vraie à un joueur ; le possédé, de fausses. À l'étage " + (m.TribunalFloor + 1) + ", le tribunal vote pour délivrer celui que la table croit possédé : démasqué, il coûte un œil à Melchisédech. À la dernière Porte, il joue Melchisédech : battez-le, ou tombez tous.") :
                    P("L'enquête, le tribunal et la fin", "Après chaque combat, un procès-verbal dit ce que chacun a fait, et la Taupe glisse une piste vraie à un joueur ; le possédé en glisse de fausses. En arrivant à l'étage " + (m.TribunalFloor + 1) + ", le tribunal : la table vote pour délivrer celui qu'elle croit possédé. À la dernière Porte, il joue Melchisédech : battez-le, ou tombez tous."),
                };
            }
            return new List<HowToV>
            {
                P("Le but", "Vous montez au Paradis pour le défaire, un ciel après l'autre. Mais l'un de vous est possédé par Melchisédech : il joue comme les autres, et il travaille en secret à faire tomber la table."),
                P("Ton tour", turn),
                P("Les anges", "Ils annoncent leur coup au-dessus de leur tête, puis ils frappent toute la table. Chacun pare pour soi. L'Armure ne tient qu'un tour : elle retombe à zéro au début du tour suivant."),
                P("Les Marques et les états", marks),
                P("Entre deux combats", "Tu pars avec des attaques et des armures simples. Après chaque combat, tu choisis parmi trois paquets de cartes : le paquet entre dans ton deck" + (b.PackRemove > 0 ? ", une carte de base en sort" : ", sans limite") + ". Les cartes d'un même style vont ensemble : c'est ainsi qu'un deck devient fort. Le chemin se vote. Au Carole Hotel, on se soigne et on achète. Tu portes jusqu'à " + b.FioleSlots + " fioles."),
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
            foreach (string id in ArcanaContent.AllClasses)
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
                    index = n++, id = b.Id, name = b.Name, text = (b.Text ?? "").Replace("{0}", (b.Move != null ? b.Move.Amount : 0).ToString()).Replace("{1}", (b.Move != null ? b.Move.Extra : 0).ToString()), cost = b.Cost, aim = b.NeedsTarget ? 2 : 0,
                    kind = "boss", classId = "malediction", rarity = "boss", glyph = BossGlyph(b.Move != null ? b.Move.Op.ToString() : ""), flavor = b.Flavor ?? ""
                });
            foreach (Relic r in Cat.Relics.Values.OrderBy(r => r.Trophy).ThenBy(r => r.Insigne).ThenBy(r => r.ClassId ?? "", StringComparer.Ordinal).ThenBy(r => r.Name, StringComparer.Ordinal))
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
            v.keywords = Opt.Eyes ? FlowGlossary.All.Where(k => k.id != "dime").ToList() : FlowGlossary.All;   // avec les yeux, la Dîme n'existe plus
            v.howTo = HowTo(Cat.Balance, Opt.Grid || HowToGrandMap, !Opt.Grid || Opt.Eyes);
            return v;
        }
    }
}
