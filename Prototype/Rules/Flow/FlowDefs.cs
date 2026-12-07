using System;
using System.Collections.Generic;

namespace Deck.Rules.Flow
{
    /// Le déroulé d'une partie entière, au-dessus du combat à deck (Deck.Rules.Arcana) :
    /// carte du chapitre, combats, souvenirs, événements votés, Carole Hotel, tribunal, combat final.
    /// Tout ce qui sort d'ici vers un joueur passe par FlowView et FlowEvent, filtrés pour lui.
    public enum FlowPhase { Map = 0, Combat = 1, Reward = 2, Event = 3, Hotel = 4, Tribunal = 5, Over = 6 }

    public enum NodeKind { Start = 0, Combat = 1, Elite = 2, Mystery = 3, Hotel = 4, Boss = 5, Secret = 6 }

    public enum IntentKind
    {
        VotePath = 0,     // a = index de l'option
        PlayCard = 1,     // a = index dans la main, b = cible (id d'unité, -1 sinon), c = carte choisie (-1 sinon)
        EndTurn = 2,
        UseVoice = 3,     // a = ShadowOp, b = cible (id d'unité)
        TakeReward = 4,   // a = index de l'offre
        SkipReward = 5,
        VoteEvent = 6,    // a = option, ou joueur désigné, ou -1 pour « rien à déclarer »
        ExtraBallot = 7,  // possédé seulement, votes secrets qui le permettent
        HotelAction = 8,  // a = 1 : améliorer la carte b du deck (le soin est donné en arrivant)
        Buy = 9,          // a = index de l'article ; b = index de la carte du deck si l'article en demande une
        HotelReady = 10,
        Accuse = 11,      // a = joueur accusé, -1 pour s'abstenir
        BossPlay = 12,    // combat final, celui qui tient Melchisédech : a = index dans sa main, b = héros visé (id d'unité), c = 1 pour face cachée
        BossCommit = 13,  // Melchisédech a fini d'annoncer
        Hammer = 14,      // le porteur du Marteau : a = joueur puni, b = 0 saisie, 1 confiscation, 2 bâillon
        SecretBuy = 15,   // possédé : a = index dans sa boutique secrète
        MapDraw = 16,     // tracer sur la carte du chapitre, à sa couleur, pour proposer un chemin : pts = x0, y0, x1, y1… (repère de la maquette 1920 × 1080). À tout moment de la partie.
        MapErase = 17     // effacer ses propres tracés (a = 1 : seulement le dernier)
    }

    [Serializable]
    public sealed class FlowIntent
    {
        public int player;
        public int kind;
        public int a = -1;
        public int b = -1;
        public int c = -1;
        public int[] pts;          // MapDraw seulement : les points du tracé

        public IntentKind Kind => (IntentKind)kind;

        public static FlowIntent Draw(int player, int[] pts) => new FlowIntent { player = player, kind = (int)IntentKind.MapDraw, pts = pts };

        public static FlowIntent Of(int player, IntentKind kind, int a = -1, int b = -1, int c = -1)
            => new FlowIntent { player = player, kind = (int)kind, a = a, b = b, c = c };
    }

    /// Une ligne du journal. vis = 0 : tout le monde ; 1 : forPlayer seulement.
    /// kind « voix_off » : key dit quelle réplique du narrateur jouer.
    [Serializable]
    public sealed class FlowEvent
    {
        public string kind = "";
        public string text = "";
        public int vis;
        public int forPlayer = -1;
        public int actor = -1;
        public int target = -1;
        public int amount;
        public string card = "";
        public string vfx = "";
        public string key = "";
    }

    public sealed class FlowOptions
    {
        /// Les chapitres joués, dans l'ordre (index dans FlowContent.Chapters). Le dernier finit par le combat final.
        public List<int> Chapters = new List<int> { 0, 1, 2, 3, 4, 5 };
        public bool Tribunal = true;
        /// Faux : un seul tribunal, au Carole Hotel entre deux chapitres. Vrai : à chaque halte au Carole.
        public bool TribunalAtEveryHotel;
        /// Vrai : rencontres propres à chaque chapitre, à difficulté croissante (partie complète).
        public bool ChapterEncounters = true;
        public int StartGold = 30;
        /// Graduation de la jauge publique de Dîme (elle n'a pas de plafond dans les règles : la vue l'agrandit si elle déborde).
        public int DimeMax = 36;
        /// Un événement unique pas encore sorti (Le Fez) a une chance sur UniqueOdds de passer devant le tirage ordinaire. 0 : tirage ordinaire seulement.
        public int UniqueOdds = 3;

        public static FlowOptions Full() => new FlowOptions();
        public static FlowOptions Short() => new FlowOptions { Chapters = new List<int> { 0, 5 }, TribunalAtEveryHotel = true, ChapterEncounters = false, DimeMax = 12, UniqueOdds = 2 };
    }

    public sealed class ChapterDef
    {
        public string Id;
        public string Name;
        public string Subtitle;
        public string[] Normal;
        public string Elite;
        public string Boss;
        public string SecretName;
        public string SecretClue;
        public string SecretSign;      // la phrase du Complotiste, en capitales, toujours fausse
        public string SecretText;
        public string[] SecretLabels;  // trois choix : fouiller, casser, ressortir
        public string[] SecretResults;
    }

    public sealed class MapNode
    {
        public int Id;
        public int Column;
        public float Row;
        public NodeKind Kind;
        public List<int> Next = new List<int>();
        public bool Visited;
        public bool Hidden;
    }

    // ---------- Ce qu'un joueur voit (champs publics et listes : sérialisable tel quel) ----------

    [Serializable]
    public sealed class CardV
    {
        public int index;
        public string id = "";
        public string name = "";
        public string text = "";
        public string flavor = "";  // une ligne d'ambiance sous l'effet (cartes de Melchisédech seulement, souvent vide)
        public int cost;
        public bool playable;
        public int aim;            // 0 aucune, 1 ennemi, 2 allié, 3 un autre héros
        public string kind = "";   // attaque, parade, pouvoir, malediction
        public string classId = "";
        public string rarity = "";
        public string glyph = "";  // epee, croc, bouclier, oeil, goutte, flamme, crane, coeur, eclair, main, couronne, etoile, fleche
        public bool up;
        public bool louche;
        public bool ephemeral;      // copie : coûte 0 et disparaît à la fin du tour
        public int pick;            // 0 : rien à choisir ; 1 : la carte demande de choisir une autre carte de sa main (paramètre c de PlayCard ; -1 = au mieux)
        public string mention = "";
        public bool upgradable;
        public string upName = "";     // si la carte peut être améliorée : ce qu'elle devient (pour montrer avant / après)
        public string upText = "";
        public int upCost;
        public int price;
    }

    [Serializable]
    public sealed class SeatV
    {
        public int player;
        public string name = "";
        public string classId = "";
        public int hp;
        public int maxHp;
        public int deckCount;
        public bool ready;         // a fini ce que la phase lui demande (vote, souvenir, hôtel, bulletin)
        public bool fez;           // porte le Fez (visible de tous, jusqu'à la fin de la partie)
    }

    [Serializable]
    public sealed class NodeV
    {
        public int id;
        public int column;
        public float row;
        public float x;            // position sur la maquette 1920 × 1080 de la carte v2 (on monte : le départ en bas, le gardien en haut)
        public float y;
        public int kind;
        public int state;          // 0 à venir, 1 parcouru, 2 position actuelle, 3 choisissable
        public string label = "";
        public List<int> next = new List<int>();
    }

    [Serializable]
    public sealed class BallotV
    {
        public int player;
        public int option;
    }

    [Serializable]
    public sealed class StrokeV
    {
        public int player;         // qui l'a tracé : sa couleur est celle de sa classe
        public string classId = "";
        public List<int> pts = new List<int>();   // x0, y0, x1, y1… dans le repère de la maquette 1920 × 1080 (le même que NodeV.x / y)
    }

    [Serializable]
    public sealed class MapV
    {
        public List<NodeV> nodes = new List<NodeV>();
        public List<StrokeV> strokes = new List<StrokeV>();   // les tracés des joueurs, visibles de tous, dans l'ordre où ils ont été faits
        public List<int> options = new List<int>();   // ids des étapes choisissables, dans l'ordre des options du vote
        public int myVote = -1;
        public int votedCount;
        public List<BallotV> ballots = new List<BallotV>(); // vote à patte levée : visible de tous
        public bool secretRevealed;
        public string secretName = "";
    }

    [Serializable]
    public sealed class HeroV
    {
        public int id;
        public int player;
        public string name = "";
        public string classId = "";
        public int hp;
        public int maxHp;
        public int armor;
        public int force;
        public bool alive;
        public bool ended;
        public bool taunt;
        public int energy;         // énergie qu'il lui reste ce tour (visible de tous, comme le nombre de cartes en main)
        public int played;         // cartes qu'il a déjà jouées ce tour (visible de tous)
        public int forge;          // Crapaud : bonus de L'Épée (public)
        public int flame;          // Hibou : la Flamme (public)
        public int candleSlots;    // Hibou : nombre de bougeoirs
        public List<int> candles = new List<int>();        // cierges allumés : 0 rouge, 1 blanc, 2 noir
        public List<int> candleCharges = new List<int>();  // charge de chaque cierge (sert au noir)
        public int handCount;
        public int drawCount;
        public int discardCount;
        public int exhaustCount;
    }

    [Serializable]
    public sealed class FoeV
    {
        public int id;
        public string foeId = "";
        public string name = "";
        public int hp;
        public int maxHp;
        public int armor;
        public bool alive;
        public int force;
        public int weak;
        public List<int> marks = new List<int>();     // Épée, Bâton, Coupe, Denier
        public List<IntentV> intents = new List<IntentV>();
        public string intentText = "";
        public bool playedBySomeone;                  // Melchisédech tenu par un joueur
    }

    [Serializable]
    public sealed class IntentV
    {
        public string kind = "";   // attaque, attaque_tous, armure, purge, soin, encombre, encombre_tous, ombre, renfort, stigmate, engourdit, dissonance, inconnu
        public int value;
        public int hits = 1;
        public int target = -1;    // id d'unité du héros visé, -1 sinon
        public bool hidden;
        public string text = "";
    }

    [Serializable]
    public sealed class OptionV
    {
        public int index;
        public string label = "";
        public string text = "";
        public bool allowed = true;
    }

    [Serializable]
    public sealed class CombatV
    {
        public string encounterId = "";
        public string encounterName = "";
        public int round;
        public bool final;
        public int bossPlayer = -1;       // au combat final, tout le monde sait qui tient Melchisédech
        public bool announcing;           // Melchisédech pose ses cartes : les héros attendent
        public bool iAmBoss;
        public int bossEnergy;
        public int bossEnergyMax;
        public int bossHiddenLeft;
        public int bossDraw;
        public int bossDiscard;
        public List<CardV> bossHand = new List<CardV>();   // pour celui qui tient Melchisédech seulement
        public List<string> bossNotes = new List<string>(); // d'où viennent ses bonus (pour lui seulement)
        public List<HeroV> heroes = new List<HeroV>();
        public List<FoeV> foes = new List<FoeV>();
        public int myHero = -1;
        public int energy;
        public int maxEnergy;
        public List<CardV> hand = new List<CardV>();
        public int voices;                // possédé seulement
        public List<OptionV> voiceOptions = new List<OptionV>();
    }

    [Serializable]
    public sealed class RewardV
    {
        public List<CardV> offers = new List<CardV>();
        public bool done;
        public int goldGained;
        public List<AwardV> recap = new List<AwardV>();   // le combat qui vient de finir : clés recap (une par héros), recap_gros_coup, recap_enchainement
    }

    [Serializable]
    public sealed class EventV
    {
        public string id = "";
        public string title = "";
        public string text = "";
        public int mode;                  // 0 patte levée, 1 bulletin secret, 2 désigner un joueur, 3 unanimité (secret), 5 écrire un nom en secret (ou rien)
        public List<OptionV> options = new List<OptionV>();
        public int myVote = -2;           // -2 : pas encore voté
        public int votedCount;
        public List<BallotV> ballots = new List<BallotV>();
        public bool canExtra;             // possédé seulement
        public string extraLabel = "";
        public bool extraCast;
        public int stage;                 // 0 on vote, 1 le porteur du Marteau frappe
        public int judge = -1;            // stage 1 : le joueur qui tient le Marteau
        public List<OptionV> sanctions = new List<OptionV>();
        public bool vocal;
        public int discussSeconds;
        public bool secretZone;
    }

    [Serializable]
    public sealed class NoticeV
    {
        public int id;                    // augmente à chaque nouveau compte rendu : l'écran l'affiche une fois
        public string title = "";
        public List<string> lines = new List<string>();
    }

    /// Ce que seul le possédé voit, à tout moment : sa bourse, son objectif, sa boutique.
    [Serializable]
    public sealed class SecretV
    {
        public bool active;
        public int dime;
        public string objectiveName = "";
        public string objectiveText = "";
        public bool canBuy;
        public List<ShopItemV> shop = new List<ShopItemV>();
        public List<string> seals = new List<string>();
        public List<string> pending = new List<string>();
        public List<string> finalNotes = new List<string>();
    }

    [Serializable]
    public sealed class ShopItemV
    {
        public int index;
        public string kind = "";          // carte, mention, retrait, secret
        public string id = "";
        public string name = "";
        public string text = "";
        public int price;
        public bool sold;
        public bool needsCard;
        public bool secret;               // article que seul le possédé voit
        public CardV card = new CardV();
    }

    [Serializable]
    public sealed class HotelV
    {
        public int action = -1;           // -1 : l'amélioration offerte n'est pas encore prise ; 1 : prise
        public bool ready;
        public int healAmount;            // PV rendus à l'arrivée (déjà appliqués)
        public List<ShopItemV> shop = new List<ShopItemV>();
    }

    [Serializable]
    public sealed class TribunalV
    {
        public List<OptionV> candidates = new List<OptionV>();
        public int myVote = -2;           // -2 pas voté, -1 abstention
        public int votedCount;
    }

    /// <summary>Une distinction de fin de partie : « La main lourde : J2, 412 dégâts ».</summary>
    [Serializable]
    public sealed class AwardV
    {
        public string key = "";           // main_lourde, coup_du_siecle, moulin, dernier_mot, paillasson, pretre, meilleur_tour
        public string title = "";
        public int player = -1;           // -1 : toute la table
        public string text = "";
        public int amount;
    }

    [Serializable]
    public sealed class OverV
    {
        public string winner = "";        // restes, melchisedech
        public string title = "";
        public string text = "";
        public int possessedPlayer = -1;
        public int chaptersCleared;
        public int exorcisms;
        public int wrongVerdicts;
        public List<AwardV> awards = new List<AwardV>();   // distinctions de fin de partie, les mêmes pour tous
    }

    [Serializable]
    public sealed class FlowView
    {
        public int player = -1;
        public int phase;
        public int playerCount;
        public int chapterOrder;          // 0 = premier chapitre de cette partie
        public int chapterCount;
        public string chapterId = "";
        public string chapterName = "";
        public string chapterSubtitle = "";
        public bool lastChapter;
        public int dime;
        public int dimeMax;
        public bool possessed;            // toi, maintenant
        public int gold;
        public int hp;
        public int maxHp;
        public string classId = "";
        public int fez = -1;              // le siège qui porte le Fez (-1 : personne). Public. Au combat final, s'il vaut combat.bossPlayer, le fez est sur Melchisédech.
        public bool voiceChat;            // le vocal de groupe est ouvert pendant cette phase
        public string music = "";         // quelle musique jouer : carte_<chapitre>, combat_<chapitre>, elite, boss_<chapitre>, final, evenement, hotel, tribunal, fin_restes, fin_melchisedech
        public NoticeV notice = new NoticeV();
        public SecretV secret = new SecretV();
        public List<SeatV> seats = new List<SeatV>();
        public List<CardV> deck = new List<CardV>();
        public MapV map = new MapV();
        public CombatV combat = new CombatV();
        public RewardV reward = new RewardV();
        public EventV evt = new EventV();
        public HotelV hotel = new HotelV();
        public TribunalV tribunal = new TribunalV();
        public OverV over = new OverV();
    }
}
