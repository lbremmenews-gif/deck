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

    /// Une page de « Comment jouer » : un titre et trois à cinq lignes courtes (une idée par ligne, séparées par un retour à la ligne), sans jargon.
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
            string turn = "Tu pioches " + b.HandSize + " cartes et reçois " + b.Energy + " énergie.\nTout le monde joue en même temps.\nParlez-vous : c'est là que naissent les combos.\nCe que tu ne joues pas part à la défausse.";
            string marks = "L'Entaille : les coups font plus mal.\nLa Brûlure : des PV perdus en fin de tour.\nL'Aveu : de l'Armure pour ta première carte sur l'ange.\nLe Gage : l'ange tombe dès qu'il lui reste peu de PV.\nPastille rouge : malus. Pastille verte : bonus.";
            if (grid)
            {
                // La partie en étages (demande de Loïc du 9 décembre) : une Porte par étage, le Chef seul voit autour et lit la boule de voyance,
                // la vie rare et les Carole Hotels vus de tous, les sabotages.
                FlowOptions go = FlowOptions.GrandMap();
                var m = go.Map;
                GrandMapRules small = m.ForFloor(0), last = m.ForFloor(m.Floors - 1);
                return new List<HowToV>
                {
                    P("Le but", "Montez les " + m.Floors + " étages du Paradis.\nÀ chaque étage, trouvez la Porte et battez son gardien.\nTout en haut, battez Melchisédech, ou tombez tous.\nMais l'un de vous est possédé par lui, en secret."),
                    P("Ton tour", turn),
                    P("Les anges", "Ils annoncent leur coup, puis frappent toute la table.\nChacun pare pour soi.\nL'Armure ne tient qu'un tour.\nPlus la table a marché, plus ils sont forts."),
                    P("Les Marques et les états", marks),
                    P("Les étages", "On part du milieu. Les cases sont cachées, sauf les Carole Hotels.\nÀ chaque pas, " + (m.ChiefDecides ? "le Chef choisit où aller" : "on vote une direction") + ".\nChaque pas renforce les anges : ne traînez pas.\nTu peux dessiner sur la carte, au feutre."),
                    // un Chef par étage, le Conclave, la Suite présidentielle (essai du 13 décembre au soir, ArcanaGame.Chief.cs et ArcanaGame.Suite.cs)
                    // « Le Chef tranche » et « Je conteste ! » (13 décembre au soir, ArcanaGame.Tranche.cs)
                    m.ChiefPerFloor && m.Contest
                    ? P("Le Chef et la boule", "Un Chef par étage : choisissez quelqu'un de confiance. Lui seul voit autour et lit la boule. Il donne le nombre de pas, le vrai ou un autre" + (m.ChiefDecides ? ", et choisit la direction" : "") + ". Une fois par étage, « Je conteste ! » montre la boule : s'il a menti, il tombe ; sinon, tu perds " + ContestHurt + " PV.")
                    : m.ChiefPerFloor
                    ? P("Le Chef et la boule", "À chaque étage, on élit un Chef de confiance.\nLui seul voit les cases autour et lit la boule.\nLa boule dit combien de pas il reste jusqu'à la Porte.\nIl annonce un chiffre : le vrai, ou un autre.\n" + (m.Conclaves <= 0 ? "Au Carole Hotel, Napoléon vend la place de Chef à vie." : m.Conclaves == 1 ? "Un Conclave par étage peut le changer, sauf après Napoléon." : (m.Conclaves == 2 ? "Deux" : m.Conclaves.ToString()) + " Conclaves par étage peuvent le changer."))
                    : P("Le Chef et la boule", "On élit un Chef à chaque étage, puis tous les " + small.Mandate + " pas. Lui seul voit les cases autour et lit la boule : le nombre de pas jusqu'à la Porte. Il annonce un chiffre, le vrai ou un autre."),
                    // la bourse secrète et le Diable de la chambre 145 (demande de Loïc du 12 décembre, ArcanaGame.Devil.cs) : les pages sont pleines (330 signes)
                    // paquets au début, puis une carte (demande de Loïc du 13 décembre, Balance.PackEarly)
                    P("Ton deck et ta vie", "Tu pars avec des attaques et des armures simples.\n" + (b.PackEarly < 0 ? "Après chaque combat, tu reçois un paquet de " + b.PackSize + " cartes." : b.PackEarly == 0 ? "Un bagage lance ton deck.\nAprès chaque combat, tu prends une carte parmi " + b.RewardOffers + "." : "Après " + (b.PackEarly > 1 ? "chacun des " + b.PackEarly + " premiers combats" : "le premier combat") + ", tu reçois un paquet de " + b.PackSize + " cartes ; ensuite, tu choisis une carte.") + "\nLes cartes d'un même style vont ensemble.\nLa vie est rare : seul le Carole Hotel soigne vraiment."),
                    // les trois yeux (refonte du possédé du 13 décembre, ArcanaGame.Eyes.cs) : la page garde la Révélation et le Diable
                    eyes && go.EyesSabotages ? P("Le possédé", "Il voit toute la carte. On voit ses effets, jamais qui les fait.\nTrois yeux, une fois par étage : coups doublés, ange soigné, mystère gâché.\nIl a quatre sabotages, et déplace la Porte une fois.\nDès l'étage 2, il peut se révéler.") :
                    eyes ? P("Le possédé", "Il voit toute la carte. Ses trois yeux servent une fois par étage : doubler les coups sur un héros, soigner un ange, piéger une case. Une seule fois, il déplace la Porte. On voit l'effet, jamais qui. Dès le 2e étage, il peut se révéler.") :
                    P("Le possédé", "Il voit toute la carte. S'il est Chef, il peut mentir sur la boule. Il a trois sabotages de cases et peut troubler la boule " + (BallSabotages == 2 ? "deux" : BallSabotages.ToString()) + " fois. Dès le 2e étage, il peut se révéler. Le Diable de la 145 vend sa place " + new DevilRules().Price + " pièces."),
                    // un tribunal à chaque fin d'étage (demande de Loïc du 14 décembre, GrandMapRules.TribunalEveryFloor)
                    eyes && m.TribunalEveryFloor ? P("L'enquête et le tribunal", "Après un combat, la Taupe donne une piste.\nUne fois par étage, le possédé la remplace par une fausse.\nLes vraies pistes laissent toujours 2 suspects.\nÀ chaque Porte, le tribunal vote.\nDémasqué, il coûte un œil à Melchisédech, qu'il joue à la fin.") :
                    eyes ? P("L'enquête et le tribunal", "Après un combat, la Taupe glisse une piste ; une fois par étage, le possédé la remplace par une fausse. À l'étage " + (m.TribunalFloor + 1) + ", le tribunal vote : s'il est démasqué, le possédé coûte un œil à Melchisédech. À la dernière Porte, il joue Melchisédech : battez-le, ou tombez tous.") :
                    P("L'enquête et le tribunal", "Après un combat, la Taupe glisse une piste ; une fois par étage, le possédé la remplace par une fausse. À l'étage " + (m.TribunalFloor + 1) + ", le tribunal vote pour délivrer celui que la table croit possédé. À la dernière Porte, il joue Melchisédech : battez-le, ou tombez tous."),
                };
            }
            return new List<HowToV>
            {
                P("Le but", "Vous montez au Paradis pour le défaire, un ciel après l'autre. Mais l'un de vous est possédé par Melchisédech : il joue comme les autres, et il travaille en secret à faire tomber la table."),
                P("Ton tour", turn),
                P("Les anges", "Ils annoncent leur coup au-dessus de leur tête, puis ils frappent toute la table. Chacun pare pour soi. L'Armure ne tient qu'un tour : elle retombe à zéro au début du tour suivant."),
                P("Les Marques et les états", marks),
                P("Entre deux combats", "Tu pars avec des attaques et des armures simples. Après chaque combat, tu choisis une carte parmi trois : elle s'ajoute à ton deck, sans limite. Les cartes d'un même style vont ensemble : c'est ainsi qu'un deck devient fort. Le chemin se vote. Au Carole Hotel, on se soigne et on achète. Tu portes jusqu'à " + b.FioleSlots + " fioles."),
                P("Les événements", "Les combats sont durs. Ce qui fait gagner la table, ce sont les événements votés : coffres de reliques, soins, souvenirs rares. Votez bien, ils paient fort. Le possédé peut les gâcher sans se montrer."),
                P("Le possédé", "Il a des Voix : des coups en douce pendant les combats, dont personne ne voit d'où ils viennent. Tant qu'il reste caché, il amasse de la Dîme et s'en sert pour renforcer le Paradis. Si c'est toi : aide juste assez pour qu'on te croie."),
                P("L'enquête", "Après chaque combat, un procès-verbal dit à tous ce que chacun a fait, et la Taupe glisse une piste à un seul joueur, vraie sauf si le possédé l'a échangée. Elle dit un fait, jamais un nom : à toi de trouver qui dans le procès-verbal. Note qui tu écartes, épingle ton soupçon. La nuit, une piste de plus : celle-là peut mentir, le possédé peut la falsifier."),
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
            // la Dîme n'existe plus avec les yeux, ni dans la Collection du menu (elle y restait) ; « Je conteste ! » n'est expliqué que dans une partie qui l'a (retiré par Loïc le 18 décembre)
            v.keywords = FlowGlossary.All.Where(k => (k.id != "dime" || (Opt.Grid && !Opt.Eyes)) && (k.id != "je_conteste" || (Opt.Map != null && Opt.Map.Contest))).ToList();
            v.howTo = HowTo(Cat.Balance, Opt.Grid || HowToGrandMap, !Opt.Grid || Opt.Eyes);
            return v;
        }
    }
}
