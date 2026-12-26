using System;
using System.Collections.Generic;

namespace Deck.Rules.Flow
{
    /// Le déroulé d'une partie entière, au-dessus du combat à deck (Deck.Rules.Arcana) :
    /// carte du chapitre, combats, souvenirs, événements votés, Carole Hotel, tribunal, combat final.
    /// Tout ce qui sort d'ici vers un joueur passe par FlowView et FlowEvent, filtrés pour lui.
    public enum FlowPhase
    {
        // La grande carte (refonte du 8 décembre, FlowOptions.Grid) : 20 la table vote sa direction ; 21 élection du Chef ;
        // 22 le Chef lit la Lanterne et annonce ; 23 un lieu qui demande un vote (Sacre, Longue-Vue, Bras droit) ; 24 un lieu à lire (chacun dit « vu »).
        GrandMap = 20, Election = 21, Lantern = 22, Place = 23, MapInfo = 24,
        Map = 0, Combat = 1, Reward = 2, Event = 3, Hotel = 4, Tribunal = 5, Over = 6,
        /// Une épreuve (Le Tronc, La Corde, La Question de la Taupe) : on y gagne des bons pour interroger la Taupe.
        Trial = 7,
        /// La Veillée : la nuit au Carole Hotel, juste avant le tribunal. Chacun interroge la Taupe ; le possédé fait un tour.
        Vigil = 8,
        /// Le Conseil : après chaque gardien vaincu, avant le Carole Hotel. Le Bilan du chapitre, l'élection du Chef,
        /// les Atouts donnés par vote, la Réquisition du Chef, le Soupçon (voir ArcanaGame.Council.cs).
        Council = 9,
        /// Le Bagage : tout au début de la partie, après le tirage du possédé et avant le premier chemin. Chacun choisit un bonus
        /// de départ parmi ceux qu'on lui propose (view.bag), en même temps ; le choix devient public une fois fait.
        Bag = 10,
        /// La Fête foraine du Diable (ArcanaGame.Fair.cs) : quatre stands tirés au sort parmi vingt, chacun joue sur son écran ; on repart quand tout le monde est à la sortie.
        Fair = 11,
        /// Un événement en mini-jeu (ArcanaGame.Live.cs) : toute la table joue en même temps, en temps réel, une minute environ.
        Live = 12
    }

    public enum NodeKind { Start = 0, Combat = 1, Elite = 2, Mystery = 3, Hotel = 4, Boss = 5, Secret = 6 }

    public enum IntentKind
    {
        // La grande carte : 40 a = direction (0 nord, 1 est, 2 sud, 3 ouest) ; 41 a = siège élu (-1 : blanc) ; 42 a = distance annoncée (Chef seul) ;
        // 43 sabotage du possédé (une fois chacun), a = 0 gâter un événement, 1 ange majeur, 2 fausser la Porte, b = direction de la case voisine ; 44 a = option du lieu ; 45 « vu ».
        MapMove = 40, Elect = 41, Announce = 42, Coup = 43, PlaceVote = 44, MapAck = 45,
        // 46 la Révélation : le possédé, une fois par partie, en plein combat, passe du côté des anges sous sa forme démoniaque.
        Reveal = 46,
        // Le Manchot, la machine à sous du hall du Carole Hotel (ArcanaGame.Slot.cs) : 60 tirer le bras (une mise) ; 61 possédé seulement, glisser un lézard dans la machine (une fois par partie).
        SlotPull = 60, SlotRig = 61,
        // Le Diable de la chambre 145 (ArcanaGame.Devil.cs) : 62 signer son contrat, prendre la place du possédé (Price pièces ; pas le possédé lui-même).
        DevilSign = 62,
        // La Suite présidentielle (ArcanaGame.Suite.cs) : 63 acheter la place de Chef de l'étage à Napoléon (Price pièces ; pas le Chef lui-même).
        SuiteBuy = 63,
        // « Je conteste ! » (ArcanaGame.Tranche.cs) : 64 contester le nombre de pas que le Chef vient d'annoncer (une fois par étage pour toute la table).
        Contest = 64,
        // « L'enveloppe » du Carole Hotel (ArcanaGame.Envelope.cs) : 65 glisser des pièces à un autre joueur, a = siège, b = la somme (EnvelopeAmounts).
        Envelope = 65,
        // La Fête foraine du Diable (ArcanaGame.Fair.cs) : 66 je m'installe au stand a (0 à 4) ; 67 j'ai fini le stand a, b = mon score de 0 à 100 ;
        // 68 je prends le lot a au comptoir (contre des dents) ; 69 je vais à la sortie.
        FairStart = 66, FairScore = 67, FairBuy = 68, FairReady = 69, FairChampion = 70,
        /// Allumer l'anneau de commandement du Diable, sur la grande carte (ArcanaGame.Fair.cs).
        Ring = 71,
        /// Reprendre son tour après « Fin du tour », tant qu'un autre joue encore (CombatV.canResume). HotelReady, FairReady et VigilReady : a = 0, je ne suis plus prêt.
        ResumeTurn = 72,
        /// Les événements en mini-jeux (ArcanaGame.Live.cs) : j'ai lu la consigne, je suis prêt. Les gestes du jeu n'en sont pas : ils passent à part.
        LiveReady = 73,
        VotePath = 0,     // a = index de l'option
        PlayCard = 1,     // a = index dans la main, b = cible (id d'unité, -1 sinon), c = carte choisie (-1 sinon)
        EndTurn = 2,
        UseVoice = 3,     // a = ShadowOp, b = cible (id d'unité)
        TakeReward = 4,   // a = index de l'offre ; la carte s'ajoute au jeu (b reste à -1)
                          // « Le Tri » (paquet dont sort > 0) : pts = les places des cartes que je sors ; 0..n-1 = une carte de mon deck (view.deck), n + k = la k-ième carte du paquet. Sans pts : le jeu choisit.
        SkipReward = 5,
        VoteEvent = 6,    // a = option, ou joueur désigné, ou -1 pour « rien à déclarer »
        ExtraBallot = 7,  // possédé seulement, votes secrets qui le permettent
        HotelAction = 8,  // a = 1 : améliorer la carte b du deck (le soin est donné en arrivant)
        Buy = 9,          // a = index de l'article ; b = index de la carte du deck si l'article en demande une ; « Le Grand Oubli » : pts = les places des cartes gardées
        HotelReady = 10,
        Accuse = 11,      // a = joueur accusé, -1 pour s'abstenir
        BossPlay = 12,    // combat final, celui qui tient Melchisédech : a = index dans sa main, b = héros visé (id d'unité), c = ancien « face cachée », ignoré depuis le 18 décembre
        BossCommit = 13,  // Melchisédech a fini d'annoncer
        Hammer = 14,      // le porteur du Marteau : a = joueur puni, b = 0 saisie, 1 confiscation, 2 bâillon
        SecretBuy = 15,   // possédé : a = index dans sa boutique secrète
        MapDraw = 16,     // tracer sur la carte du chapitre, à sa couleur, pour proposer un chemin : pts = x0, y0, x1, y1… (repère de la maquette 1920 × 1080). À tout moment de la partie.
        MapErase = 17,    // effacer ses propres tracés (a = 1 : seulement le dernier)
        // ----- les indices (voir ArcanaGame.Clues.cs) -----
        TrialAct = 18,    // épreuve. Deux envoyés (garde_manger, consigne, etabli) : comme la Corde, puis a = le jeton posé (0 ou 1, voir trial.tiles). Tronc : a = pains glissés (0 à trial.maxPick). Corde, étape 0 : a = joueur envoyé ; étape 1 (les deux encordés) : a = 0 tenir, 1 lâcher. Question : a = joueur.
        VigilAsk = 19,    // veillée : a = 0 une piste de plus (gratuite, b = n° du combat choisi dans reports), 1 le Flair (coûte un bon, b et c = les deux joueurs)
        VigilTrick = 20,  // veillée, possédé seulement : a = 2 retoucher, b = joueur visé (ses fiches de la nuit mentiront ; 0 et 1 n'existent plus)
        VigilReady = 21,  // veillée : j'ai fini, je dors
        PickRelic = 23,   // événement, étape 2 (coffre) : a = index de la relique voulue, -1 peu importe ; étape 3 (insigne) : a = index de l'insigne, pour le seul joueur désigné
        Spoil = 24,       // événement de confiance, possédé seulement : a = 1 « si on me désigne, je gâche » (coûte 1 Dîme), 0 pour revenir dessus
        UseFiole = 25,    // combat, à son tour : a = emplacement de la fiole, b = cible (id d'unité : un ange pour une fiole à lancer, un héros pour une fiole à boire, -1 sinon). Gratuit, public.
        PassFiole = 26,   // hors combat : je tends ma fiole a au joueur b (public ; refusé s'il n'a plus de place)
        DropFiole = 27,   // hors combat : je jette ma fiole a pour faire de la place
        Note = 29,        // à tout moment : je note pour moi seul que j'écarte le joueur a (bascule ; privé, voir board[i].noted). Le jeu ne coche plus rien à ma place.
        Plant = 33,       // possédé seulement, à tout moment, une fois par étage : à la fin du combat, la Taupe remettra une fausse piste au joueur a, à la place de la vraie (voir plantsLeft, plantTarget)
        // 34 : libre (« montrer une fiche à un joueur », retiré à la demande de Loïc le 22 décembre)
        Pin = 28,         // à tout moment : j'épingle un soupçon sur le joueur a, à la vue de tous (-1 : je retire mon épingle). Le plus soupçonné ne reçoit pas de piste.
        // ----- le Conseil (voir ArcanaGame.Council.cs) -----
        Council = 30,     // selon council.stage. 0 (le Bilan) : a = 0, j'ai lu. 1 (le Chef) : a = le joueur que j'élis (pas moi). 2 (les Atouts) : a = le joueur à qui je donne l'Atout en jeu (pas moi). 3 (la Réquisition), le Chef seul : a = le joueur à qui il prend (-1 : il ne prend rien), b = index de la carte dans le deck de ce joueur (council.decks), c = le joueur qui la reçoit. 4 (le Soupçon) : a = le joueur que j'épingle, -1 personne. Aux étapes 1, 2 et 4 on peut changer d'avis tant que tout le monde n'a pas voté.
        Bag = 32,         // le Bagage (phase Bag) : a = index du bonus de départ choisi dans bag.offers
        CouncilTrap = 31  // Conseil, étape 2, possédé seulement : a = index de l'Atout à piéger (coûte council.trapCost Dîme, une seule fois par Conseil), -1 pour retirer le piège tant que l'Atout n'est pas donné
    }

    [Serializable]
    public sealed class FlowIntent
    {
        public int player;
        public int kind;
        public int a = -1;
        public int b = -1;
        public int c = -1;
        public int[] pts;          // MapDraw : les points du tracé ; Buy du « Grand Oubli » : les places des cartes gardées (voir aussi TakeReward)

        public IntentKind Kind => (IntentKind)kind;

        public static FlowIntent Draw(int player, int[] pts) => new FlowIntent { player = player, kind = (int)IntentKind.MapDraw, pts = pts };
        /// « Le Grand Oubli » au bazar de Salem : shopIndex = l'article (ShopItemV.index), keep = les places des cartes gardées dans view.deck.
        public static FlowIntent Keep(int player, int shopIndex, IEnumerable<int> keep)
            => new FlowIntent { player = player, kind = (int)IntentKind.Buy, a = shopIndex, pts = keep == null ? null : new List<int>(keep).ToArray() };

        public static FlowIntent Of(int player, IntentKind kind, int a = -1, int b = -1, int c = -1)
            => new FlowIntent { player = player, kind = (int)kind, a = a, b = b, c = c };
    }

    /// Une ligne du journal. vis = 0 : tout le monde ; 1 : forPlayer seulement ; 2 : tout le monde sauf forPlayer (la Révélation en duel :
    /// le révélé ne lit pas le journal de la table, il a le sien).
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
        public int blocked;        // Damaged : ce que l'Armure a paré
        public string card = "";
        public string vfx = "";
        public string key = "";
        public string hit = "";    // Damaged ou MarkApplied d'un héros sur un ange, ou GrandArcane (« assaut ») : le coup à dessiner sur la carte de l'ange (voir FlowContent.HitNames), vide sinon
    }

    public sealed class FlowOptions
    {
        /// Les chapitres joués, dans l'ordre (index dans FlowContent.Chapters). Le dernier finit par le combat final.
        public List<int> Chapters = new List<int> { 0, 1, 2, 3, 4, 5 };
        public bool Tribunal = true;
        /// Vrai : le coffre et l'insigne se règlent tout seuls (chacun prend ce qui lui va), sans écran de choix. Pour un écran de jeu qui n'a pas encore ces deux écrans.
        public bool AutoRelics;
        /// Le Pari : une chance sur WagerOdds qu'il soit proposé avant un combat ordinaire ou une élite (0 : jamais).
        public int WagerOdds = 5;
        /// Faux : un seul tribunal, au Carole Hotel entre deux chapitres. Vrai : à chaque halte au Carole.
        public bool TribunalAtEveryHotel;
        /// Vrai : rencontres propres à chaque chapitre, à difficulté croissante (partie complète).
        public bool ChapterEncounters = true;
        public int StartGold = 30;
        /// Graduation de la jauge publique de Dîme (elle n'a pas de plafond dans les règles : la vue l'agrandit si elle déborde).
        public int DimeMax = 36;
        /// Les événements vus aux parties d'avant (les plus récents à la fin), tenus par l'hôte d'une partie à l'autre (retour de Loïc du
        /// 19 décembre : « j'ai l'impression de toujours voir les mêmes events »). Tant qu'il en reste d'autres, le tirage ne les ressort pas.
        public List<string> RecentEvents = new List<string>();
        /// « Les Pages du Livre » (ArcanaPages.cs) : combien de pages la table a ouvertes. C'est l'hôte qui le donne : le plus grand nombre de
        /// pages parmi les joueurs de la table (chacun garde le sien dans son profil). 0 : le jeu de base, sans rien de ce qu'il y a sur les pages.
        public int Pages;
        /// Un événement unique pas encore sorti (Le Fez) a une chance sur UniqueOdds de passer devant le tirage ordinaire. 0 : tirage ordinaire seulement.
        public int UniqueOdds = 3;
        /// Les indices : épreuves, miettes, Veillée et fiches de la Taupe. Faux : la partie se joue comme avant.
        public bool Clues = true;
        /// Un « mystère » du chemin est une épreuve une fois sur TrialOdds (0 : jamais ; il en reste une avant chaque tribunal).
        public int TrialOdds = 3;
        /// Le Conseil de fin de chapitre (Bilan, Chef, Atouts, Réquisition, Soupçon). Faux : on passe du gardien au Carole Hotel comme avant.
        public bool Council = true;
        /// Le Bagage : avant le premier chemin, chacun choisit un bonus de départ (ArcanaRun.BagOffers). Faux : la partie commence comme avant.
        public bool Bags = true;
        /// Vrai : chaque siège reçoit d'office le bagage que prendrait un robot, sans écran de choix. Pour un écran de jeu qui n'a pas encore cet écran.
        public bool AutoBags;
        /// « L'Enlèvement » : à peu près une partie sur cinq (ArcanaRun.AbductionDue), il prend la place d'un mystère du chemin. Faux : jamais.
        public bool Abduction = true;
        /// « Les Backrooms » : à peu près une partie sur quatre (ArcanaRun.BackroomsDue), ils prennent la place d'un événement de la grande carte. Faux : jamais.
        public bool Backrooms = true;
        /// Les événements en mini-jeux (demande de Loïc du 24 décembre) : un événement sur deux depuis le 25 (LiveRules.Share, ArcanaGame.Live.cs). Faux : jamais.
        public bool Live;
        /// « Le Jugement » : une fois par étage de la grande carte (sauf l'étage du tribunal), la table désigne qui elle juge. Faux : jamais.
        public bool Judgement = true;
        /// « La prison de Guantanamen » (Loïc, 24 décembre : « c'est un test, je ne sais pas si je vais le garder ») : une fois par partie au plus,
        /// à la place d'un mystère de la grande carte (ArcanaGame.Prison.cs). Pour la retirer du jeu : enlever « Prison = true » de GrandMap().
        public bool Prison;
        /// « La Boîte de Schrödinger » (Loïc, 26 décembre : « un événement qui fait que toutes les cartes du jeu […] soient remplacées par des chats ») :
        /// une fois par partie au plus, à la place d'un mystère de la grande carte (ArcanaGame.Cats.cs). Faux : jamais.
        public bool Cats;
        /// Les trois yeux de Melchisédech (refonte du possédé du 13 décembre, sur la grande carte) : à la place des objectifs, de la Dîme,
        /// des Voix et du Conseil (ArcanaGame.Eyes.cs, Arcana/ArcanaEyes.cs). Faux : le possédé d'avant.
        public bool Eyes;
        /// Avec les trois yeux, les sabotages de la carte d'avant restent aussi (Loïc, 13 décembre au soir : « il y a toujours les 4 sabotages
        /// du traître hein ? ») : Gâter, Lâcher un ange majeur et Troubler la boule, chacun pour toute la partie, en plus de l'Œil qui piège, de
        /// « Déplacer la Porte » et de « Détourner la table ». Leurs ids dans GridV.coups : ArcanaGame.SabEyesBase + 0, 1 et 3. Le 2 (« Fausser la
        /// Porte ») est parti le 24 décembre : il faisait bouger la Porte une deuxième fois dans l'étage. Faux : les yeux seuls.
        public bool EyesSabotages;
        /// Le doute : aucune vraie piste n'écarte jamais un certain loyal, tiré au sort pour chaque possédé. L'enquête finit donc à deux suspects,
        /// jamais sur un seul nom (bêta-testeurs, 21 décembre : « trop facile de trouver qui est le traître avec les indices »). ArcanaGame.Inquiry.cs.
        public bool Doubt;

        /// La grande carte : plus de chapitres, une carte de cases face cachée, un Chef et sa Lanterne (ArcanaGame.Map.cs).
        public bool Grid;
        public GrandMapRules Map = new GrandMapRules();
        public static FlowOptions Full() => new FlowOptions();
        /// La partie du jeu : la grande carte, les trois yeux, et (essai du 13 décembre au soir) un Chef par étage avec deux Conclaves par étage.
        /// Retours de Loïc du 18 décembre, en jouant la bêta 7 : « enlève le truc pour contester » (Contest faux), « le chef est le seul qui peut
        /// voir la boule mais pour se déplacer ça doit rester au vote » (ChiefDecides faux : on revote la direction à chaque pas), « les
        /// conclaves doivent être cachés aux joueurs gentils », puis le 19 décembre à 1 h 06 : « finalement je veux que les conclaves
        /// soient visibles par tous » (SeeConclaves vrai de nouveau : toute la table les voit de loin).
        /// 19 décembre, 11 h 08 : « quand on achète la place de chef, c'est pour toute la partie, et que toutes les cases conclaves soient
        /// remplacées par d'autres événements aléatoires très cool » : plus de Conclave (0), deux Curiosités par étage (ArcanaGame.Curios.cs).
        /// 19 décembre, 16 h 32 : « laisse une case conclave par étage, sauf quand quelqu'un achète le fait d'être chef auprès de Napoléon, là plus
        /// de conclave, plus de moyen de changer le chef » : un Conclave et une Curiosité par étage ; l'achat ferme les Conclaves (CloseConclaves).
        public static FlowOptions GrandMap() => new FlowOptions { Grid = true, Eyes = true, EyesSabotages = true, Doubt = true, Live = true, Prison = true, Cats = true, Council = false, Map = new GrandMapRules { ChiefPerFloor = true, Conclaves = 1, Curios = 1, ChiefDecides = false, Contest = false, SeeConclaves = true, Envelope = true, TribunalEveryFloor = true } };
        public static FlowOptions Short() => new FlowOptions { Chapters = new List<int> { 0, 5 }, ChapterEncounters = false, DimeMax = 12, UniqueOdds = 2, WagerOdds = 4 };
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
        public bool Hand;          // la Main attend sur cette étape : y entrer, c'est la combattre
    }

    // ---------- Ce qu'un joueur voit (champs publics et listes : sérialisable tel quel) ----------

    /// Le texte d'une carte de la main quand elle vise cet ange (« target » : l'identifiant de l'ange), et le même avec ses chiffres normaux.
    [Serializable]
    public sealed class AimedV { public int target; public string text = ""; public string basis = ""; }

    [Serializable]
    public sealed class CardV
    {
        public int index;
        public string id = "";
        public string name = "";
        public string text = "";
        public int baseCost = -1;   // en main : le coût écrit sur la carte ; -1 hors de la main
        public string costWhy = ""; // en main : pourquoi « cost » s'écarte du coût écrit (tampon REFUSÉ, Étiquette…), vide sinon
        public string flavor = "";  // une ligne d'ambiance sous l'effet (cartes de Melchisédech seulement, souvent vide)
        public string shadowText = "";  // main du Hibou en Ombre : ce que la carte fait vraiment (« En Ombre : 15 dégâts à l'ange désigné. »), à écrire en violet sous le texte ; vide sinon
        public string textBase = "";    // en main : le texte sans ce que la carte a gagné depuis qu'elle y est (tours en main, Forge, Armure…) ; vide si rien n'a changé. L'écran compare avec « text » : vert si le chiffre a monté, rouge s'il a baissé
        public List<AimedV> aimed = new List<AimedV>(); // en main : le texte pour chaque ange qui en change les chiffres (Entailles, Proie, règle de l'ange), à montrer pendant la visée
        public string shadowBase = "";  // pareil pour shadowFull (Hibou en Ombre)
        public string shadowFull = "";  // main du Hibou en Ombre : le texte entier de la carte tel qu'elle agit (« 21 dégâts à l'ange désigné. » à la place de « Un héros gagne 7 Armure. »), à écrire à la place du texte ; vide sinon
        public int fallsOn = -1;        // main du Hibou en Ombre : l'ange (id d'unité) sur qui cette carte tombera, tiré d'avance ; -1 : elle ne tombe pas sur l'ange désigné
        public int cost;
        public bool playable;
        public string whyNot = ""; // en main : pourquoi elle ne se joue pas maintenant, en une phrase courte (à montrer au-dessus d'elle quand on la clique) ; vide sinon
        public int aim;            // 0 aucune, 1 ennemi, 2 allié, 3 un autre héros
        public List<int> targets = new List<int>(); // en main : les unités qu'elle peut viser maintenant ; l'écran n'en propose pas d'autre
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
        public string upGain = "";     // ce que l'amélioration apporte, en une phrase (« 4 au lieu de 3. », « Elle ne se Mue plus. ») : à écrire sous la carte améliorée
        public int upCost;
        public int price;
        public bool atout;          // un Atout : carte sans classe, donnée par vote au Conseil (cadre « atout »)
        public bool trapped;        // Conseil, pour le possédé seulement : il a piégé cet Atout
        public bool takeable;       // Conseil, étape de la Réquisition : le Chef peut prendre cette carte
        public string style = "";   // le nom du style de la carte, à écrire dessus (« La Forge ») ; vide : carte de base, louche, jeton, OVNI
        public bool myStyle;        // écran des souvenirs : cette carte est du style que je suis (étiquette « ton style »)
        public int breakIn;         // « Rodage » : la carte s'améliore seule après breakIn utilisations dans la partie (0 : pas de Rodage)
        public int uses;            // Rodage : utilisations déjà faites (à écrire « 3 sur 8 » tant que la carte n'est pas améliorée)
        public string goesWith = "";// écran des paquets et des souvenirs : « Va avec : Écrasement, Forteresse. » (cartes de MON deck) ; vide : rien
        public bool ovni;           // une carte OVNI rapportée de l'Enlèvement (sans classe : cadre « ovni »)
        public int page;            // Les Pages du Livre : 0 carte de base ; sinon le numéro de la page qui l'ouvre (Collection : « ? » tant que le profil ne l'a pas)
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
        public int dejaVu;         // Les Backrooms : combats pendant lesquels il a encore « Déjà-vu » (0 : rien). Visible de tous.
        public bool fez;           // porte le Fez (visible de tous, jusqu'à la fin de la partie)
        public bool bicorne;       // Chef à vie : il a acheté la place à Napoléon et porte son bicorne (visible de tous, jusqu'à la fin de la partie)
        public bool chief;         // le Chef élu au dernier Conseil : il tranche les égalités des votes à patte levée (public)
        public bool watched;       // sous surveillance jusqu'au prochain Conseil : en combat, toute la table voit sa main (public)
        public int pin = -1;       // le joueur qu'il soupçonne à voix haute (-1 : personne) ; public
        public int pinnedBy;       // combien de joueurs le soupçonnent ; public
        public int bons;           // bons gagnés aux épreuves (publics) : une question de plus à la Taupe pendant la Veillée
        public List<RelicV> relics = new List<RelicV>();   // reliques portées (publiques : tout le monde voit qui porte quoi)
        public List<FioleV> fioles = new List<FioleV>();   // fioles en poche (publiques), trois au plus ; hors combat c'est cette liste qui fait foi
        public int fioleSlots;                             // nombre de poches à fioles
        public string bag = "";    // le bagage qu'il a pris au départ (public une fois pris), vide sinon
        public bool prison;        // La prison de Guantanamen : enfermé jusqu'à la clé ou à l'étage suivant (public)
        public bool lostArm;       // Le Bras droit : bras donné, aucune énergie un tour sur deux ; sa carte est déchirée à l'épaule (public)
        public int robotLimb = -1; // enlevé par l'ovni : le membre remplacé par un membre robot (0 bras gauche, 1 bras droit, 2 jambe gauche, 3 jambe droite), -1 sinon. Public, jusqu'à la fin de la partie.
    }

    /// Une relique : un objet gagné à un événement, qui change les règles pour celui qui le porte.
    [Serializable]
    public sealed class RelicV
    {
        public string id = "";
        public string name = "";
        public string text = "";
        public string classId = "";   // vide : pour tout le monde
        public bool insigne;          // relique insigne (donnée au Couronnement)
        public bool allowed = true;   // dans un coffre : ce joueur peut la porter
        public bool trophy;           // trophée : ne sort d'aucun coffre ; à montrer à part (« Le Diable par la Queue », gagné sur le possédé révélé)
        public string how = "";       // pour un trophée : la seule façon de le gagner, en une phrase
        public bool louche;           // louche : bonne pour celui qui la porte, mauvaise pour la table
        public int page;              // Les Pages du Livre : 0 relique de base ; sinon le numéro de la page qui l'ouvre
    }

    /// Une fiole : un objet à usage unique, gardé d'un combat à l'autre. Gratuite à utiliser, elle ne compte pas comme une carte.
    [Serializable]
    public sealed class FioleV
    {
        public int slot;              // emplacement dans la poche de celui qui la porte (à renvoyer dans UseFiole, PassFiole, DropFiole)
        public string id = "";
        public string name = "";
        public string text = "";
        public int aim;               // 0 : pas de cible ; 1 : on la lance sur un ange ; 2 : un héros la boit (soi ou un allié)
        public bool rare;
        public bool louche;           // à double tranchant : elle aide et elle abîme
        public bool usable;           // en combat, pour mon héros seulement : je peux m'en servir maintenant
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
        public bool hand;          // la Main s'abat sur cette étape : la dessiner au-dessus, et la faire tomber quand le combat commence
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
        public bool sealedOff;     // porte fermée ou écluse : ce tour, ses alliés ne peuvent rien jouer sur lui (public)
        public int energy;         // énergie qu'il lui reste ce tour (visible de tous, comme le nombre de cartes en main)
        public int played;         // cartes qu'il a déjà jouées ce tour (visible de tous)
        public int forge;          // Crapaud : bonus de L'Épée (public)
        public int startHp;        // sa vie en entrant dans ce combat (public) : une carte de soin ne le remonte pas plus haut
        public int flame;          // Hibou : la Flamme (public)
        public int candleSlots;    // Hibou : nombre de bougeoirs
        public List<int> candles = new List<int>();        // cierges allumés : 0 rouge, 1 blanc, 2 noir
        public List<int> candleCharges = new List<int>();  // charge de chaque cierge (sert au noir)
        public bool shadow;        // Hibou : vrai en forme d'Ombre, faux en forme de Lumière (public)
        public int shadowPlays;    // Hibou : cartes jouées en Ombre depuis qu'il y est (public)
        public int guardedBy = -1; // id d'unité du héros qui encaisse à sa place ce tour (Provocation), -1 sinon
        public List<FioleV> fioles = new List<FioleV>();   // ses fioles pendant ce combat (publiques)
        public bool shown;         // la Main va le frapper seul ce tour (le Pouce ou l'Auriculaire) : ses alliés peuvent le couvrir (public)
        public int jailed;         // enfermé par l'Index de la Main : tours restants (0 = libre). Il ne joue aucune carte et ne reçoit aucun coup (public)
        public int jailBreak;      // dégâts qu'il a infligés à la Main pendant qu'un allié était enfermé (public, pour l'enquête)
        public int assaultHeldUp;  // toujours 0 depuis que l'Assaut général est retiré (8 décembre) ; gardé pour ne rien casser
        public List<StatusV> statuses = new List<StatusV>();   // tout ce qu'il porte en ce moment, malus d'abord (public)
        public int shownCover;     // Armure, soins et Gardes donnés à un allié montré du doigt (public, pour l'enquête)
        public bool open;          // sa main se joue à découvert (sous surveillance, ou L'Œil de la Taupe) : openHand est remplie pour toute la table
        public List<CardV> openHand = new List<CardV>();
        public bool cell;          // La prison de Guantanamen : il joue depuis sa cellule ; ni les anges ni les alliés ne l'atteignent (public)
        public bool lostArm;       // Le Bras droit : aucune énergie aux tours pairs (public)
        public int robotLimb = -1; // enlevé par l'ovni : 0 bras gauche, 1 bras droit, 2 jambe gauche, 3 jambe droite ; -1 sinon (public)
        public bool hasFamiliar;   // Serpent : un familier se tient à ses pieds (public)
        public FamiliarV familiar = new FamiliarV();       // à lire seulement si hasFamiliar
        public int handCount;
        public int drawCount;
        public int discardCount;
        public int exhaustCount;
    }

    /// Le familier du Serpent : il mord à la fin de son tour et prend les coups à sa place. Image : Resources/Familiers/familier_<id>.
    [Serializable]
    public sealed class FamiliarV
    {
        public string id = "";     // couleuvre, hydre, basilic
        public string name = "";
        public int hp;
        public int maxHp;
        public int bite;           // dégâts de sa Morsure
        public int burn;           // Brûlures qu'elle pose
        public bool all;           // vrai : il mord tous les anges (l'Hydre)
        public string text = "";   // sa phrase, pour la bulle
    }

    [Serializable]
    public sealed class FoeV
    {
        public int id;
        public string foeId = "";
        public string name = "";
        public int hp;
        public int maxHp;
        public int gobbleAt;        // la Gueule du Serpent : à ce nombre de PV ou moins, MON héros peut gober cet ange (0 : non, ou pas de carte qui gobe) : un trait sur sa barre de vie
        public int armor;
        public bool alive;
        public int force;
        public int weak;
        public List<int> marks = new List<int>();     // les Marques posées, en quantité : Épée (Entaille), Bâton (Brûlure), Coupe (Aveu), Denier (Gage)
        public List<StatusV> statuses = new List<StatusV>();   // tout ce qu'il porte en ce moment, malus d'abord : à afficher tel quel sous l'ange
        public List<bool> tagged = new List<bool>();  // Assaut général (retiré le 8 décembre : toujours faux) ; gardé pour ne rien casser
        public List<int> assaultMissing = new List<int>(); // ids d'unité des héros debout qui n'ont pas encore marqué cet ange ; vide = l'Assaut part
        public int counter;                           // le compteur propre à l'ange (la Main : doigts encore levés, de 5 à 1 ; 1 = poing fermé)
        public int finger = -1;                       // la Main : le doigt qui joue ce tour (0 Pouce, 1 Index, 2 Majeur, 3 Annulaire, 4 Auriculaire, 5 le poing ; -1 : coup annulé, ou ce n'est pas la Main)
        public int cage;                              // la Main : dégâts qu'il reste à lui infliger pour libérer le héros enfermé (0 : personne)
        public List<IntentV> intents = new List<IntentV>();
        public string intentText = "";
        public bool playedBySomeone;                  // Melchisédech tenu par un joueur
        public string ruleName = "";                 // la règle propre à cet ange : son nom, sa phrase, son état du moment (à montrer sous l'ange)
        public string rule = "";
        public string ruleState = "";
        public int bound = -1;                        // héros auquel l'ange est lié (-1 : aucun)
        public int shadowBy = -1;                     // héros dont l'Ombre désigne cet ange (id d'unité) : sa prochaine carte tombera sur lui ; -1 : aucun
        public string heroClass = "";                 // la Révélation en duel : cet ennemi est un héros (foeId « revele » ou « ombre_heros »), sa classe ; vide sinon
        public int heroPlayer = -1;                   // et le siège de ce joueur (-1 sinon)
        public string link = "";                      // le dessin du héros que sa règle désigne : coeur (son préféré), miroir (son modèle), regard, echo ; vide : personne
        public int linkHero = -1;                     // … et ce héros (id d'unité), -1 sinon
        public string linkTitle = "";                 // pour la bulle au survol de ce dessin : un titre…
        public string linkText = "";                  // … et une phrase complète, avec les deux noms
        public string strike = "";                   // le coup qu'on voit quand il frappe un héros : Resources/Strikes/coup_<strike> (16 images, impact à l'image 5)
        public string strikeAll = "";                // le coup qu'on voit quand il frappe toute la table (rejoué sur chaque héros, en cascade)
        public string death = "";                    // comment sa carte finit quand il tombe : Resources/Deaths/mort_<death> (16 images, 12 par seconde ; la carte disparaît à l'image 1)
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
        public string title = "";  // pour la bulle au survol : le nom du coup…
        public string help = "";   // … et une phrase complète (qui est visé, combien, ce que ça fait)
        public string picto = "";  // la clé du dessin d'un coup qui a le sien (attend, ecluse, projecteur, tampon, rature, braise, appel, index), vide sinon
    }

    [Serializable]
    public sealed class OptionV
    {
        public int index;
        public string label = "";
        public string text = "";
        public bool allowed = true;
        /// Une Voix du possédé (CombatV.voiceOptions) : les unités qu'elle peut viser, ids de FoeV.id ou HeroV.id. Vide ailleurs.
        /// Pour la lancer : UseVoice, a = index, b = l'une de ces cibles.
        public List<int> targets = new List<int>();
    }

    [Serializable]
    public sealed class CombatV
    {
        public string encounterId = "";
        public string encounterName = "";
        public int round;
        public bool final;
        public int bossPlayer = -1;       // au combat final, tout le monde sait qui tient Melchisédech
        public bool wager;                // Le Pari est tenu : anges plus forts, souvenirs meilleurs si la table gagne
        public bool canResume;            // j'ai fini mon tour mais un autre joue encore : je peux le reprendre (IntentKind.ResumeTurn)
        public bool announcing;           // Melchisédech pose ses cartes : les héros attendent. En duel (Révélation) : c'est à l'autre camp de jouer, j'attends
        /// La Révélation en duel (12 déc.) : le possédé révélé combat la table avec son propre deck. final et iAmBoss restent faux :
        /// chacun a un écran de héros ordinaire. Pour la table, un seul ennemi : lui (FoeV.heroClass = sa classe). Pour lui, un ennemi
        /// par héros loyal (leurs « ombres » : mêmes PV, même Armure). duelRogue : le siège du révélé ; duelRogueTurn : c'est son tour.
        public bool duel;
        public int duelRogue = -1;
        public bool duelRogueTurn;
        public bool iAmBoss;
        public int bossEnergy;
        public int bossEnergyMax;
        public int bossHiddenLeft;
        /// Les Yeux du Hibou (carte d'hôte) : ce tour, toutes les cartes que Melchisédech pose sont cachées d'office.
        public bool bossVeil;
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
        public List<CardV> drawPile = new List<CardV>();     // ma pioche, rangée par nom : on voit ce qu'il reste, jamais l'ordre
        public List<CardV> discardPile = new List<CardV>();  // ma défausse, dans l'ordre d'arrivée
        public List<CardV> exhaustPile = new List<CardV>();  // mes cartes parties pour ce combat (Mue, Éphémère)
        public int voices;                // possédé seulement
        public List<OptionV> voiceOptions = new List<OptionV>();
    }

    [Serializable]
    public sealed class RewardV
    {
        public List<CardV> offers = new List<CardV>();   // paquets d'une seule carte (partie complète, événements) : la carte de chaque paquet, comme avant ; vide quand les paquets ont plusieurs cartes
        public List<PackV> packs = new List<PackV>();    // ce qu'on me propose : toujours rempli (un paquet d'une carte = un souvenir seul)
        public int packSize;              // cartes par paquet ; 1 : souvenirs seuls, plus : paquets entiers
        public int packRemove;            // prendre un paquet de plusieurs cartes retire ce nombre de cartes de base en double
        public string took = "";          // après mon choix : le nom du paquet pris (vide si j'ai passé)
        public List<string> gone = new List<string>();   // après mon choix : les cartes de base qui ont quitté mon jeu
        public bool done;
        public int goldGained;
        /// Par siège : les PV que ses propres cartes lui ont coûtés pendant le combat, et ce qui lui en est rendu (« Sang versé : 6, rendu : 3 »).
        public List<int> selfBled = new List<int>(), bledBack = new List<int>();
        public List<AwardV> recap = new List<AwardV>();   // le combat qui vient de finir : clés recap (une par héros), recap_gros_coup, recap_enchainement
        public bool hidden;               // souvenirs gagnés dans un choix personnel (Les Deux Casiers) : personne ne voit qui choisit, seats[i].ready reste faux
        public bool fight;                // elle suit un combat : la feuille de Victoire d'abord. Faux (la Longue-Vue, le Sacre, la Révélation) : le choix des cartes tout de suite
    }

    /// Un paquet de cartes proposé après un combat. Les cartes d'un paquet se prennent ensemble.
    [Serializable]
    public sealed class PackV
    {
        public int index;                 // à renvoyer dans TakeReward (a)
        public string id = "";            // « style_<archétype> », « pele_mele », ou l'identifiant de la carte pour un paquet d'une carte
        public string name = "";          // « La Forge », « Pêle-Mêle »
        public string text = "";          // ce que fait le style, en une phrase
        public string style = "";         // l'archétype, vide pour le pêle-mêle
        public bool mine;                 // c'est mon style : à signaler (« ton style »)
        public int remove;                // cartes de base qui sortent du deck si on le prend (0 pour un souvenir seul)
        public int sort;                  // « Le Tri » : parmi les cartes qui sortent, combien je dois choisir moi-même (0 : rien à choisir). Voir TakeReward, pts.
        public List<CardV> cards = new List<CardV>();
    }

    /// Un état porté par un ange ou un héros, à écrire tel quel : picto par id, chiffre en gros, nom, phrase en bulle. bad : malus (rouge), sinon bonus.
    [Serializable]
    public sealed class StatusV
    {
        public string id = "";
        public string name = "";
        public int amount;                // 0 : pas de chiffre
        public bool bad;
        public string text = "";
    }

    /// Un bonus de départ proposé à un joueur (le Bagage). cards : ce qu'il met dans le deck ; relic : la relique donnée, s'il y en a une.
    [Serializable]
    public sealed class BagOfferV
    {
        public int index;
        public string id = "";            // style_<archétype>, chance, leger, trouvaille, rode
        public string kind = "";          // style, rare, leger, relique, rode
        public string name = "";
        public string text = "";          // la phrase complète à afficher
        public string style = "";         // le nom du style qu'il lance (« La Forge »), vide sinon
        public int remove;                // cartes de base retirées du jeu
        public int upgrades;              // cartes améliorées
        public List<CardV> cards = new List<CardV>();
        public bool hasRelic;
        public RelicV relic = new RelicV();
    }

    /// Le Bagage : ce que je peux prendre, et où en est la table.
    [Serializable]
    public sealed class BagV
    {
        public List<BagOfferV> offers = new List<BagOfferV>();
        public int mine = -1;             // l'index de celui que j'ai pris, -1 : pas encore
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
        public int stage;                 // 0 on vote, 1 le porteur du Marteau frappe, 2 le coffre est ouvert : chacun dit quelle relique il veut, 3 l'insigne : relicFor choisit
        public string rules = "";          // la règle en clair, à afficher sous le texte d'ambiance (vide si le texte suffit)
        public bool beforeCombat;         // Le Pari : le combat commence dès que le vote est fini
        public bool canSpoil;             // possédé seulement : il peut décider, pendant le vote, de gâcher la récompense s'il est désigné (coûte 1 Dîme)
        public bool spoil;                // possédé seulement : son choix du moment
        public List<RelicV> relics = new List<RelicV>();   // stage 2 : le coffre ; stage 3 : les insignes proposées
        public int myRelic = -2;          // stage 2 : mon souhait (-2 pas encore dit, -1 peu importe)
        public int relicFor = -1;         // stage 3 : le joueur qui choisit
        public int judge = -1;            // stage 1 : le joueur qui tient le Marteau
        public List<OptionV> sanctions = new List<OptionV>();
        public bool vocal;
        public int discussSeconds;
        public bool secretZone;
        public bool doors;                // Les Backrooms : chacun choisit une porte en secret ; l'ordre des options n'est pas le même d'un joueur à l'autre (se fier à OptionV.index)
        public bool silence;              // les joueurs sont priés de couper leur micro pendant discussSeconds (le contraire de vocal)
        public string spoilLabel = "";    // possédé seulement : le texte de son bouton pour gâcher (vide : « Si on me désigne, je gâche (1 Dîme) »)
        public bool personal;             // chacun choisit pour lui seul, en secret, et reçoit l'effet de SON option (Les Deux Casiers) ; la table ne lira que le compte
    }

    [Serializable]
    public sealed class NoticeV
    {
        public int id;                    // augmente à chaque nouveau compte rendu : l'écran l'affiche une fois
        public string title = "";
        public List<string> lines = new List<string>();
        // Le compte rendu d'un vote, à montrer en images plutôt qu'en phrases (Loïc, 12 déc. : « ce genre d'écran avec que du texte est
        // illisible, rends ça plus simple avec moins de mots ») : vide pour un compte rendu ordinaire, qui garde ses lignes.
        public List<int> votes = new List<int>();      // la voix de chaque joueur, à patte levée : option, ou joueur nommé (choices vide) ; -1 : rien
        public List<string> choices = new List<string>(); // les options du vote (vide quand on désigne un joueur)
        public List<int> tally = new List<int>();      // vote secret : le compte par option, sans dire qui
        public int focus = -1;                         // le joueur désigné, mis en avant
        public int winner = -1;                        // l'option qui l'emporte (vote sur des options)
        public string stamp = "";                      // le tampon posé sur le désigné (« DÉLIVRÉ », « INNOCENT »)
        public string verdict = "";                    // une phrase courte, en grand
        public List<GiftV> gifts = new List<GiftV>();  // ce que chacun reçoit, en petites cartes
        public List<string> rest = new List<string>(); // ce qui reste à dire, en peu de mots
        // Les vignettes d'un avis ordinaire (ArcanaGame.Tiles.cs) : un dessin, un titre, une phrase courte, à la place du pavé de lignes.
        public List<TileV> tiles = new List<TileV>();
        // Les cartes qui viennent de changer dans les jeux (ArcanaGame.Changes.cs), avec une phrase sous le titre : l'écran montre les vraies cartes.
        public List<DeckChangeV> changes = new List<DeckChangeV>();
        public string sub = "";
        public string place = "";                      // l'événement d'où viennent ces cartes : son décor se peint derrière
        public bool HasCard => votes.Count > 0 || tally.Count > 0 || focus >= 0 || gifts.Count > 0 || verdict.Length > 0;
    }

    /// Une carte améliorée d'office, ou une carte de départ qui s'en va, dans le jeu d'un joueur (la nuée, le Trésor, le Sacre, le Bras droit).
    [Serializable]
    public sealed class DeckChangeV
    {
        public int player = -1;
        public bool gone;                  // la carte a quitté le jeu ; sinon elle est améliorée
        public bool gained;                // la carte vient d'arriver dans le jeu (les cartes de L'Enlèvement)
        public CardV card = new CardV();   // la carte AVANT (upName, upText, upCost, upGain : après) ; id vide : rien n'a changé pour lui
        public DeckChangeV Copy() => new DeckChangeV { player = player, gone = gone, gained = gained, card = card };
    }

    /// Une vignette d'un avis : un dessin, une étiquette, un titre de quelques mots, une phrase courte.
    [Serializable]
    public sealed class TileV
    {
        public string kind = "";   // "heros" (la carte du joueur), "relique", "carte", "image" (un dessin de Resources/Ui), "piste" (une image, et une phrase plus longue)
        public string id = "";
        public int player = -1;
        public string tag = "";
        public string big = "";
        public string text = "";
        public string badge = "";  // un petit dessin accroché au coin (la médaille du champion)
        public int have, goal;     // une jauge « 24 / 28 » sous le titre (goal 0 : pas de jauge)
        public TileV Copy() => new TileV { kind = kind, id = id, player = player, tag = tag, big = big, text = text, badge = badge, have = have, goal = goal };
    }

    /// Un cadeau d'un compte rendu : une relique, une carte (l'Opprobre), des pièces.
    [Serializable]
    public sealed class GiftV
    {
        public int player = -1;
        public string kind = "";   // "relique", "carte", "or"
        public string id = "";
        public string name = "";
        public string text = "";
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
        public List<string> finalShort = new List<string>();   // les mêmes en une ligne chacun (avec eyesOn) : ce que la page noire écrit
        // Les trois yeux (eyesOn) : ce que le possédé peut ouvrir, et le Murmure (ArcanaGame.Eyes.cs).
        // Les anciens champs (dime, objectif, boutique) restent vides.
        public bool eyesOn;
        public string rules = "";         // la règle du possédé, en une page
        public List<EyeV> eyes = new List<EyeV>();   // les trois yeux, avec ready (ouvrable maintenant) et a (l'intention à envoyer)
        public bool eyeReady;             // un œil peut s'ouvrir maintenant : le bouton de l'onglet sombre rougeoie
        public string whisper = "";       // le Murmure : la bulle rouge (vide : rien à souffler)
        public int whisperEye = -1;       // l'œil soufflé (ArcanaRun.Eye*), -1 : un simple rappel
        public int whisperTarget = -1;    // en combat : l'id du héros ou de l'ange soufflé ; sur la carte : la direction (l'Œil qui piège) ; -1 sinon
        // « Déplacer la Porte », une fois par étage, sur la carte (whisperEye = ArcanaGame.DoorMoveId quand le Murmure le souffle).
        // id = ArcanaGame.DoorMoveId (3), combat faux, used (déjà fait à cet étage, par lui ou par le possédé d'avant), ready (possible maintenant), a = ArcanaGame.CoupDoor
        // (IntentKind.Coup, sans case à viser). Rempli seulement avec eyesOn.
        public EyeV doorMove = new EyeV { id = -1 };
        // « Détourner la table », une fois par étage, sur la carte (whisperEye = ArcanaGame.DetourId quand le Murmure le souffle, whisperTarget
        // = la direction). id = ArcanaGame.DetourId (4), a = ArcanaGame.CoupDetour (IntentKind.Coup, b = la direction). detourDir : la direction déjà
        // choisie pour le prochain déplacement (-1 : aucune).
        public EyeV detour = new EyeV { id = -1 };
        public int detourDir = -1;
    }

    [Serializable]
    public sealed class ShopItemV
    {
        public int index;
        public string kind = "";          // carte, mention, retrait, grand_oubli (« Le Grand Oubli »), fiole, soin (« Une nuit de plus »), secret
        public string id = "";
        public string name = "";
        public string text = "";
        public int price;
        public bool sold;
        public bool needsCard;
        public bool secret;               // article que seul le possédé voit
        public bool rare;                 // fiole rare (deux fois plus chère)
        public bool louche;               // fiole à double tranchant
        public int heal;                  // « Une nuit de plus » (kind soin) : PV rendus
        public bool full;                 // « Une nuit de plus » : déjà tous ses PV, rien à soigner ; « Le Grand Oubli » : le deck n'a pas plus de keep cartes
        public int keep;                  // « Le Grand Oubli » : le nombre de cartes à garder (20). Achat : Buy, a = index, pts = les places des cartes gardées (view.deck), exactement keep
        public List<int> keepHint = new List<int>();   // « Le Grand Oubli » : les places que l'écran coche d'avance (le choix des robots) ; le joueur les change à son goût
        public CardV card = new CardV();
    }

    [Serializable]
    public sealed class HotelV
    {
        public int action = -1;           // -1 : l'amélioration offerte n'est pas encore prise ; 1 : prise
        public bool ready;
        public int healAmount;            // PV vraiment rendus à l'arrivée (déjà appliqués) : 0 pour qui avait toute sa vie
        public List<int> healed = new List<int>();  // pareil, pour chaque siège
        public List<ShopItemV> shop = new List<ShopItemV>();
        public SlotV slot = new SlotV();  // le Manchot, la machine à sous du hall (ArcanaGame.Slot.cs)
        public DevilV devil = new DevilV(); // le Diable de la chambre 145, dans le couloir (ArcanaGame.Devil.cs)
        public SuiteV suite = new SuiteV(); // Napoléon, la Suite présidentielle au bout du couloir : il vend la place de Chef (ArcanaGame.Suite.cs)
        public EnvelopeV envelope = new EnvelopeV(); // une enveloppe de pièces à glisser sous la porte d'un autre (ArcanaGame.Envelope.cs)
    }

    [Serializable]
    public sealed class TribunalV
    {
        public List<OptionV> candidates = new List<OptionV>();
        public int myVote = -2;           // -2 pas voté, -1 abstention
        public int votedCount;
    }

    // ---------- Les indices ----------

    /// Une fiche de la Taupe. genre 0 = la Pesée (qui de a ou b a laissé le plus de miettes : answer 0 = a, 1 = b, 2 = pareil),
    /// 1 = le Flair (le possédé est-il a ou b : answer 1 = oui, 0 = non), 2 = le Témoin (au Tronc, a a glissé « answer » pains).
    [Serializable]
    public sealed class FicheV
    {
        public int index;                 // sa place dans mon carnet
        public int night;
        public int kind;
        public int a = -1;
        public int b = -1;
        public int answer;
        public string title = "";
        public string text = "";
        public List<int> cleared = new List<int>();   // Flair seulement : les joueurs que sa réponse écarte. Vide pour une piste : au joueur de le lire dans le procès-verbal.
        public bool slipped;              // trouvée sous ma porte, sans annonce : elle vient de la Taupe, et dit vrai.
        public bool nightly;              // demandée la nuit : le possédé a pu la retoucher. Une piste d'après combat dit vrai, sauf si le possédé l'a échangée (une fois par étage).
    }

    /// Une ligne du tableau d'enquête : ce que la table dit d'un joueur (épingles) et ce que mon carnet en dit.
    [Serializable]
    public sealed class BoardRowV
    {
        public int player;
        public int cleared;               // combien de mes réponses de Flair l'écartent (privé ; les pistes ne comptent pas : voir noted)
        public bool noted;                // j'ai noté moi-même que je l'écarte (privé, IntentKind.Note)
        public int pin = -1;              // qui il soupçonne (public)
        public int pinnedBy;              // combien le soupçonnent (public)
    }

    [Serializable]
    public sealed class FightRowV
    {
        public int player;
        public int damage, help, hpLost, cards, energyLeft;
        public int heldUp;                // tours où il était le seul à ne pas avoir marqué un ange pour l'Assaut général
        public int cover;                 // armure, soins et Gardes donnés au héros que la Main de Dieu visait seul
        public int jailBreak;             // dégâts portés à la Main pendant qu'un allié était enfermé
    }

    /// Le procès-verbal d'un combat gagné : public. C'est contre lui qu'on vérifie une piste répétée à voix haute.
    [Serializable]
    public sealed class FightReportV
    {
        public int number;
        public int holder = -1;           // à qui la Taupe a glissé la piste de ce combat (-1 : elle n'a rien trouvé)
        public List<FightRowV> rows = new List<FightRowV>();
    }

    [Serializable]
    public sealed class RegisterRowV
    {
        public int player;
        public int damage;                // dégâts portés aux anges depuis le dernier tribunal
        public int help;                  // armure et soins donnés aux autres
        public int energyLeft;            // énergie laissée sur la table en fin de tour
        public int louche;                // cartes louches jouées
        public int hpLost;
    }

    /// Le registre de la Taupe : ce que toute la table lit au matin, avant le tribunal.
    [Serializable]
    public sealed class RegisterV
    {
        public bool known;
        public int night;
        public int crumbs;                // miettes balayées dans tout l'hôtel
        public int cleanest = -1;         // le palier le plus propre (-1 : égalité)
        public bool retouched;            // une fiche de cette nuit a été retouchée par le possédé
        public List<RegisterRowV> rows = new List<RegisterRowV>();
        public List<string> lines = new List<string>();
    }

    [Serializable]
    public sealed class TrialV
    {
        public string id = "";            // tronc, corde, question, et les deux envoyés : garde_manger, consigne, etabli
        public string title = "";
        public string text = "";
        public int stage;                 // corde : 0 on désigne les deux, 1 ils choisissent
        public List<OptionV> options = new List<OptionV>();
        public int myPick = -2;           // -2 : pas encore joué
        public bool iAct;                 // c'est à moi de jouer à cette étape
        public int votedCount;
        public int maxPick;               // tronc : le plus de pains que ma bourse permet
        public int witnessOf = -1;        // tronc : le voisin dont je verrai la patte
        public List<int> roped = new List<int>();   // corde et deux envoyés, étape 1 : les deux désignés
        public List<int> tiles = new List<int>();   // deux envoyés, étape 1, pour un envoyé seulement : ses deux jetons (1 Pain, 0 Cendre) ; il pose le jeton n° a
    }

    [Serializable]
    public sealed class AskV
    {
        public int kind;
        public int a = -1;
        public int b = -1;
    }

    [Serializable]
    public sealed class VigilV
    {
        public bool ready;
        public int peseesLeft;            // pistes gratuites qu'il me reste à demander cette nuit (0 s'il n'y a encore eu aucun combat)
        public int flairsLeft;            // bons qu'il me reste
        public bool flairSelf;            // à trois joueurs, le Flair peut me compter dans la paire
        public List<AskV> asks = new List<AskV>();
        // pour le possédé seulement
        public int tricksLeft;
        public List<OptionV> tricks = new List<OptionV>();
        public List<AskV> myTricks = new List<AskV>();   // kind = le tour, a = le joueur visé
    }

    // ---------- Le Conseil ----------

    /// Une ligne du Bilan : ce qu'un joueur a fait pendant le chapitre (la somme des procès-verbaux de ses combats).
    [Serializable]
    public sealed class CouncilRowV
    {
        public int player;
        public int damage;                // dégâts portés aux anges
        public int help;                  // Armure et soins donnés aux autres
        public int hpLost;                // PV perdus
        public int energyLeft;            // énergie laissée sur la table en fin de tour
        public int cards;                 // cartes jouées
    }

    /// Le deck d'un joueur, ouvert sur la table pendant la Réquisition.
    [Serializable]
    public sealed class DeckV
    {
        public int player;
        public List<CardV> cards = new List<CardV>();   // index = sa place dans le deck (à renvoyer dans b) ; takeable = le Chef peut la prendre
    }

    [Serializable]
    public sealed class CouncilV
    {
        public int number;                // 1 = le premier Conseil de la partie
        public int stage;                 // 0 le Bilan, 1 le Chef, 2 les Atouts, 3 la Réquisition, 4 le Soupçon
        public string title = "";         // le nom de l'étape
        public string text = "";          // une phrase d'ambiance
        public string rules = "";         // la règle de l'étape, en clair
        public List<CouncilRowV> rows = new List<CouncilRowV>();
        public List<AwardV> titles = new List<AwardV>();     // main_lourde, bonne_ame, tire_au_flanc (player = -1 : personne ne l'a mérité)
        public List<NoticeV> minutes = new List<NoticeV>();  // les comptes rendus du chapitre (événements, épreuves), pour en débattre
        public List<OptionV> candidates = new List<OptionV>();   // étapes 1, 2 et 4 : les joueurs ; allowed = je peux le choisir
        public int myVote = -2;           // -2 : pas encore voté ; étape 4 : -1 = personne
        public int votedCount;
        public List<BallotV> ballots = new List<BallotV>();  // votes à patte levée : visibles dès qu'ils sont posés
        public List<CardV> atouts = new List<CardV>();       // les Atouts de ce Conseil
        public List<int> atoutTo = new List<int>();          // à qui chaque Atout est allé (-1 : pas encore donné)
        public int atoutIndex = -1;       // étape 2 : l'Atout en jeu
        public bool canTrap;              // possédé seulement : il peut encore piéger un Atout
        public int trapCost;
        public int trapped = -1;          // possédé seulement : l'Atout qu'il a piégé (-1 : aucun)
        public int chief = -1;            // le Chef (élu à l'étape 1 ; avant, celui du Conseil précédent)
        public List<DeckV> decks = new List<DeckV>();        // étape 3 : tous les decks, ouverts pour toute la table
        public bool iAct;                 // étape 3 : c'est à moi (le Chef) de jouer
        public List<string> lines = new List<string>();      // ce que ce Conseil a déjà décidé
    }

    /// <summary>Une distinction de fin de partie : « La main lourde : J2, 412 dégâts ».</summary>
    [Serializable]
    public sealed class AwardV
    {
        public string key = "";           // main_lourde, coup_du_siecle, moulin, dernier_mot, paillasson, pretre, meilleur_tour, diable (la chambre 145 : en tête)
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
        public string piece = "";         // TOI : ton camp a gagné, voici un morceau de la carte de ce héros caché (Unlocks.Earned) : poisson, chien
        public bool pageWon;              // TOI : ton camp a gagné, une Page du Livre est pour toi (ArcanaPages) ; ton profil passe à la page suivante
        public int pagesOpen;             // les pages ouvertes pour cette partie (FlowOptions.Pages, le plus avancé de la table)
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
        public bool eyesOn;               // les trois yeux de Melchisédech sont en jeu (pas de Dîme : dime et dimeMax restent à 0)
        public List<EyeV> eyes = new List<EyeV>();      // les trois yeux, publics : déjà ouverts à cet étage, absents du combat final
        public bool doorMoveLeft;         // les trois yeux : le possédé peut encore déplacer la Porte à cet étage (public, comme les yeux)
        public bool detourLeft;           // les trois yeux : il peut encore détourner la table à cet étage (public ; reste vrai tant que le détour choisi n'a pas eu lieu)
        public bool possessed;            // toi, maintenant
        public int gold;                  // MA bourse : secrète, personne d'autre ne la voit (SeatV n'a pas de pièces)
        public int hp;
        public int maxHp;
        public string classId = "";
        public int chief = -1;            // le Chef élu au dernier Conseil (-1 : personne). Public. Il tranche les égalités des votes à patte levée.
        public int watched = -1;          // le joueur sous surveillance (-1 : personne). Public. En combat, toute la table voit sa main.
        public CouncilV council = new CouncilV();
        public int bicorne = -1;          // le siège du Chef à vie, qui porte le bicorne de Napoléon (-1 : personne). Public. Sur sa carte, le bicorne passe avant le Fez.
        public int fez = -1;              // le siège qui porte le Fez (-1 : personne). Public. Au combat final, s'il vaut combat.bossPlayer, le fez est sur Melchisédech.
        public bool voiceChat;            // le vocal de groupe est ouvert pendant cette phase
        public string music = "";         // quelle musique jouer : carte_<chapitre>, combat_<chapitre>, elite, boss_<chapitre>, revelation(_2) (duel du révélé), melchisedech(_2) (combat final), evenement, hotel, tribunal, fin_restes, fin_melchisedech
        public NoticeV notice = new NoticeV();
        public List<NoticeV> earlier = new List<NoticeV>();    // les avis d'avant celui-là, venus trop vite pour que ce joueur ait pu les lire : l'écran les ouvre d'abord, dans l'ordre
        public List<NoticeV> upgrades = new List<NoticeV>();   // les derniers messages « cartes améliorées » (title, sub, changes) : chacun s'ouvre une fois, après le compte rendu
        public SecretV secret = new SecretV();
        public List<SeatV> seats = new List<SeatV>();
        public List<CardV> deck = new List<CardV>();
        public MapV map = new MapV();
        public GridV grid = new GridV();   // la grande carte (grid.on) : voir ArcanaGame.Map.cs
        public CombatV combat = new CombatV();
        public RewardV reward = new RewardV();
        public BagV bag = new BagV();
        public EventV evt = new EventV();
        public HotelV hotel = new HotelV();
        public FairV fair = new FairV();     // la Fête foraine du Diable (ArcanaGame.Fair.cs)
        public LiveInfoV live = new LiveInfoV();   // un événement en mini-jeu (ArcanaGame.Live.cs)
        public TribunalV tribunal = new TribunalV();
        public OverV over = new OverV();
        // les indices
        public bool clues;                // la partie se joue avec les indices
        public int quiet;                 // « Pas Très Brillant » : combats à venir où les anges passent leur premier tour (0 : aucun)
        public int sheep;                 // « MAnon » : combats à venir où un mouton prendra le premier coup à la place de chaque héros (0 : aucun)
        public int chairs, chairHit;      // « La Chaîne Fantôme » : combats à venir où une chaise tombera sur chaque ange, et ses dégâts (0 : aucune)
        public bool cats;                 // « La Boîte de Schrödinger » : toutes les cartes sont des chats, jusqu'à la fin de l'étage (l'écran change leurs images)
        public bool catLife;              // un chat retombe sur ses pattes : le premier héros qui tombe se relève (pas encore servi)
        public string catCard = "";       // les chats sont partis, un seul est resté : la carte de MON jeu qui garde son chat jusqu'à la fin de la partie (son identifiant)
        public int night;                 // numéro de la dernière Veillée
        public List<FicheV> fiches = new List<FicheV>();   // mon carnet : les fiches que la Taupe m'a glissées (à moi seul)
        public RegisterV register = new RegisterV();
        public List<BoardRowV> board = new List<BoardRowV>();          // le tableau d'enquête, une ligne par joueur
        public int plantsLeft;                                         // possédé seulement : 1 s'il a encore sa fausse piste à cet étage, sinon 0
        public int plantTarget = -1;                                   // possédé seulement : à qui la Taupe la remettra à la fin du combat (-1 : personne pour l'instant)
        public List<FicheV> publicPistes = new List<FicheV>();         // les pistes lues à voix haute pour toute la table (événements) : vraies, personne n'a pu les déformer
        public List<FightReportV> reports = new List<FightReportV>();  // les procès-verbaux des derniers combats (publics)
        public TrialV trial = new TrialV();
        public VigilV vigil = new VigilV();
    }
}
