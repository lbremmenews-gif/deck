using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules.Arcana;

namespace Deck.Rules.Flow
{
    // ===================================================================================================
    // La grande carte dans le déroulé (refonte du 8 décembre, FlowOptions.Grid).
    // Plus de chapitres : la table part du centre d'une carte de cases face cachée et cherche la Porte.
    // GrandMap.cs tient la carte, les pas, le Chef et les annonces ; ce fichier la branche sur les combats,
    // les souvenirs, les événements, le Carole Hotel, le Conseil et le tribunal qui existaient déjà.
    //
    // Crochets posés dans le reste du déroulé (tous commencent par « if (GridOn) ») :
    //   EnterChapter -> GridStart ; BackToMap -> GridResume ; TribunalNow -> faux ; EndCouncil -> BackToMap ;
    //   EndCombat -> GridAfterCombat ; Apply -> GridCoup / GridIntent ; BotStep -> faux ; SeatReady -> GridSeatReady ;
    //   ViewFor -> FillGrid ; FlowBot.Act -> GridBot.Act.
    // ===================================================================================================

    [Serializable]
    public sealed class GridCaseV
    {
        public int x, y;
        public int region;        // 1 à 6 : L'Échelle, Le Firmament, Le Jardin, La Mer de Verre, La Cité, Salem
        public int kind;          // CaseKind tel que CE siège le voit (0 : face cachée). Le possédé voit tout.
        public bool seen;         // la table voit cette case (le possédé, lui, les voit toutes : il sait ainsi ce que les autres ignorent)
        public bool done;         // la table y est passée
        public bool rigged;       // possédé seulement : case faussée (y entrer fait sauter la Porte)
        public bool trap;         // possédé seulement : un Autel du Prêtre encore déguisé
        public int mask;          // possédé seulement : ce que la table croit voir d'un Autel (CaseKind), sinon 0
    }

    [Serializable]
    public sealed class GridAnnounceV
    {
        public int x, y;          // la case d'où l'annonce a été faite
        public int val;           // « la Porte est à val pas »
        public int by;            // siège du Chef ; -1 : un Gardien vaincu (sûre) ; -2 : le Christ cosmique (juste une fois sur deux) ; -3 : la lucarne du Christ (sûre, toi seul)
        public bool sure;
        public bool old;          // faite avant que la Porte bouge : elle ne vaut plus rien
        public int step;
    }

    [Serializable]
    public sealed class GridCoupV
    {
        public int id;            // à renvoyer dans IntentKind.Coup
        public string name = "";
        public string text = "";
        public int cost;          // toujours 0 : un sabotage ne se paie pas, il ne sert qu'une fois
        public int left;          // combien de fois il peut encore servir (la boule : 2)
        public bool used;         // déjà utilisé dans cette partie (« Le Pain rompu » peut le rendre)
        public bool can;          // utilisable maintenant (phase GrandMap, une case voisine s'y prête)
        public bool direct;       // part d'un clic, sans case à viser (dirs vide) : « Déplacer la Porte », la boule troublée
        public List<int> dirs = new List<int>();   // les directions des cases voisines qu'il peut viser (b de l'intention)
        public int aim = -1;      // « Détourner la table » : la direction déjà choisie pour le prochain déplacement (il peut encore en changer) ; -1 sinon
    }

    [Serializable]
    public sealed class GridV
    {
        public bool on;
        public int questX = -1, questY = -1;   // la case du Trésor de l'étage (-1 : pas de Carte au trésor trouvée) ; elle est aussi dans cases, kind 17, vue de tous
        public bool questDone;                 // la table y est passée (trésor pris, ou gâté par le possédé)
        public int n;             // colonnes de la carte
        public int rows;          // lignes de la carte
        public int x, y;          // où est la table
        public int steps;         // pas faits
        public int night;         // au pas « night », la Nuit tombe et Melchisédech vient
        public int tribunalAt;
        public bool tribunalDone;
        public bool tribunalEveryFloor;   // un tribunal à la fin de chaque étage, après la Porte (GrandMapRules.TribunalEveryFloor)
        public int tribunals;             // tribunaux déjà tenus dans la partie
        public int mandate, since; // un Chef tous les « mandate » pas ; « since » pas depuis la dernière élection
        public int chief = -1;
        public int doorMoves;     // combien de fois la Porte a bougé (public)
        public int angelHp, angelDamage;   // l'Éveil : force des anges, en %, au pas où en est la table (suit chaque pas)
        public int awake;                  // l'Éveil en « + N % » depuis le premier pas (vie et coups ensemble)
        public List<GridCaseV> cases = new List<GridCaseV>();
        public List<int> trail = new List<int>();          // les cases traversées, dans l'ordre (x + y * n)
        public List<GridAnnounceV> announces = new List<GridAnnounceV>();
        public List<string> facts = new List<string>();    // les faits vrais de la Longue-Vue (publics)
        public List<int> dirs = new List<int>();           // phase GrandMap : directions permises (0 nord, 1 est, 2 sud, 3 ouest)
        public List<int> votes = new List<int>();          // les votes à patte levée de la phase en cours (-2 : pas encore)
        public List<int> lastVotes = new List<int>();      // le dernier vote de direction
        public int detourWant = -1, detourTook = -1;       // phase MapInfo, avis « La table a été détournée » : la direction du vote, et celle où elle est partie
        public int outgoing = -1; // phase Election : le Chef sortant, qu'on ne peut pas réélire tout de suite (-1 au Conclave : le Chef en place est rééligible)
        public bool outgoingMute; // phase Election : le Chef sortant ne vote pas non plus, il a été trop lent (BallTimeout) ; en arrivant à un étage, il vote comme les autres
        public bool chiefPerFloor; // un Chef par étage (essai du 13 décembre) : élu en arrivant à l'étage, il le reste jusqu'à la Porte, sauf Conclave, Suite présidentielle ou lenteur
        public bool chiefForLife; // le Chef en place est Chef à vie (la place achetée à Napoléon) : plus d'élection, il porte le bicorne
        public bool conclave;     // phase Election : c'est le Conclave (on revote pour le Chef en place, rééligible ; à égalité, il reste) ; règle : ArcanaGame.ConclaveRules
        public int floor, floors = 1;   // l'étage (0 = le premier) et le nombre d'étages
        public int theme;         // 1 à 6 : le ciel de cet étage (décor, anges) ; 5 = La Douane du Paradis, 6 = Salem
        public string floorName = "";
        public int totalSteps;    // pas de toute la partie (steps = pas à cet étage ; night se compte par étage)
        public int tribunalFloor; // le tribunal se tient en arrivant à cet étage
        public bool canReveal;    // possédé seulement : il peut se révéler maintenant (IntentKind.Reveal, en combat, une fois par possédé et par étage)
        public int revealPool;    // possédé seulement, quand canReveal : les PV qu'il aurait en se révélant maintenant (il combat avec son propre deck)
        public bool revealUsed;   // la Révélation a déjà eu lieu dans cette partie (public)
        public bool revelation;   // le combat en cours est celui de la Révélation : le possédé révélé tient la place des anges (public)
        public int revealer = -1; // qui s'est révélé (pendant ce combat)
        public bool seesAround;   // ce siège voit les quatre cases voisines (le Chef, et le possédé qui voit tout) ; les autres : cases traversées et Carole Hotel
        public bool ballReady;    // phase Lantern, Chef seulement : la boule de voyance attend son clic (MapAck) ; ensuite lantern donne la distance
        public int lantern = -1;  // phase Lantern, Chef seulement : la distance que montre la Lanterne
        public bool ballWaiting;  // phase Lantern, pour tous : le Chef n'a pas encore touché la boule (l'écran montre le décompte de BallSeconds)
        public bool announceWaiting; // phase Lantern, pour tous : le Chef a lu la boule, la table attend son nombre de pas (décompte de AnnounceSeconds)
        public bool routeWaiting; // phase GrandMap, pour tous, quand le Chef tranche : la table attend sa direction (décompte de RouteSeconds)
        public int waitSeconds;   // la durée du décompte en cours (BallSeconds avant le clic, AnnounceSeconds ensuite, RouteSeconds pour la direction) ; 0 sinon
        public string placeId = "";                        // phase Place : sacre, longue_vue, bras, peage, christ
        public string privateLine = "";                    // phase MapInfo : la ligne que ce siège est seul à lire (la lucarne du Christ cosmique), aussi au bout de lines
        public string title = "", text = "";               // phases Place et MapInfo
        public List<string> options = new List<string>();  // phase Place : les choix
        public List<string> lines = new List<string>();    // phase MapInfo : ce qui vient de se passer
        public bool acked;        // phase MapInfo : ce siège a dit « vu »
        public int lostArm = -1;  // le siège qui a donné son bras (-1 : personne)
        /// Les traits de feutre des joueurs sur la carte, visibles de tous, dans l'ordre où ils ont été faits.
        /// Points en centièmes de case : x et y de 0 à 100 × n (le coin haut gauche de la case (2, 3) est en 200, 300).
        public List<StrokeV> strokes = new List<StrokeV>();
        /// Toute la table : combien de sabotages hors combat il reste au possédé pour la partie (cases + boule), sans dire lesquels.
        public int sabLeft = -1;
        /// Toute la table, avec les trois yeux et les sabotages (FlowOptions.EyesSabotages) : les sabotages de la carte qu'il lui reste pour
        /// la partie (cases + boule), à côté de sabLeft qui compte alors les yeux de l'étage. -1 : pas de sabotages en plus des yeux.
        public int sabotagesLeft = -1;
        /// Le Chef tranche : il choisit seul la direction (pas de vote) ; les autres attendent, parlent et tracent.
        public bool chiefDecides;
        /// L'anneau de commandement du Diable (fête foraine) : qui le porte (-1 : personne), combien de déplacements il commande encore (0 : éteint),
        /// s'il a déjà servi, combien il en commande une fois allumé, et si je peux l'allumer maintenant.
        public int ringHolder = -1, ringLeft, ringMoves;
        public bool ringUsed, canRing;
        /// « Je conteste ! » : ouvert à cette partie ; je peux contester l'annonce maintenant ; déjà fait à cet étage ; ce que coûte une erreur ;
        /// la contestation de l'étage (la boule montrée à tous), null s'il n'y en a pas eu.
        public bool contestOn, canContest, contestUsed;
        public int contestHurt;
        public ContestV contest;
        // possédé seulement
        public int doorX = -1, doorY = -1;
        public int dime;          // la Dîme qu'il peut dépenser
        public bool fog;          // la Lanterne est brouillée pour le prochain Chef
        public List<GridCoupV> coups = new List<GridCoupV>();
    }

    public sealed partial class ArcanaGame
    {
        public GrandMap Grid { get; private set; }
        private bool GridOn => Opt.Grid;
        private bool GridPhase => Phase == FlowPhase.GrandMap || Phase == FlowPhase.Election || Phase == FlowPhase.Lantern || Phase == FlowPhase.Place || Phase == FlowPhase.MapInfo;

        private int[] _gVotes = new int[0];
        private bool[] _gAck = new bool[0];
        private int _gStage;                 // où en est la case en cours (Gardien : 1 combat fait, 2 Conseil fait, 3 distance dite)
        private int _gRead = -1;
        private string _gPlace = "", _gTitle = "", _gText = "";
        private List<string> _gOptions = new List<string>(), _gLines = new List<string>();
        private readonly List<string> _gFacts = new List<string>();
        private bool _gToFinal, _gNightSaid, _gAbductDone, _gBackroomsDone, _gInFinal;
        private int _gLostArm = -1;

        public const int CoupSpoil = 0, CoupElite = 1, CoupRig = 2;
        /// <summary>Pour les tests : faux, le robot du possédé ne sabote pas (le test fait les sabotages lui-même).</summary>
        public static bool BotsSabotage = true;
        /// Réglage des robots : le possédé déplace la Porte quand la table est à ce nombre de pas d'elle, ou moins (-1 : jamais).
        public static int BotsDoorMoveDist = 2;
        /// Réglage des robots : le possédé détourne la table quand elle est à ce nombre de pas de la Porte, ou moins (-1 : jamais).
        public static int BotsDetourDist = 2;
        /// Réglage des robots (pour la mesure) : le possédé ne déplace la Porte qu'à partir de cet étage (0 : dès le premier).
        public static int BotsDoorMoveFloor = 0;
        public const int SacreMaxHp = 12, SacreUpgrades = 2, BrasUpgrades = 2, BrokenBreadOdds = 9;
        /// Un mystère sur LongueVueOdds est la Longue-Vue.
        public static int LongueVueOdds = 8;
        /// La Carte au trésor : un événement sur Grid.K.TresorOdds (un seul trésor par étage). Au Trésor : chacun se soigne, améliore une carte, et la table ouvre un coffre à relique.
        /// Réglage des robots : ils vont au Trésor quand la table est sous ce pourcentage de PV.
        public static int BotsTresorHp = 75;
        /// Pour la mesure : cartes au trésor trouvées, trésors pris, trésors gâtés par le possédé.
        public int TreasureMaps, TreasuresTaken, TreasuresSpoiled;
        /// Pour le simulateur : sabotages de cases faits, boules troublées, Pains rompus tombés, sabotages rendus par le Pain.
        public int SabDone, FogDone, BreadsBroken, SabRestored;
        public const int TresorHeal = 8, TresorUpgrades = 1;
        /// Le Christ cosmique soigne de ChristHeal PV ceux qui croient en lui (il ne soignait plus depuis la « vie rare » du 8 décembre ; Loïc l'a redemandé
        /// le 9 au soir). Depuis le 10 décembre au soir (« et l'event du christ cosmique ? ») : une scène plein écran, et chacun choisit en secret
        /// de recevoir ses mains (ChristHeal PV) ou de regarder par la lucarne derrière lui (la vraie distance jusqu'à la Porte, pour soi seul).
        public const int ChristHeal = 10;
        public const string ChristBelieve = "Recevoir l'imposition des mains", ChristDoubt = "Regarder par la lucarne";
        /// Ce que chaque réponse fait, et la règle en clair (l'écran du Christ, CombatScreen.Christ.cs, et sa maquette, scenes/christ.js).
        public static readonly string ChristBelieveText = "Tu regagnes " + ChristHeal + " PV.";
        public const string ChristDoubtText = "Tu vois la vraie distance jusqu'à la Porte, toi seul.";
        public static readonly string ChristRules = "Chacun choisit pour soi, en secret. S'il a au moins un croyant, il jure à la table la distance de la Porte : elle est vraie une fois sur deux. "
            + "On saura combien ont cru, jamais qui.";
        /// Une ligne de plus pour un seul siège, sur l'écran MapInfo (la lucarne). Remise à zéro à chaque nouvel écran MapInfo.
        private string[] _gPrivate;

        private static readonly string[] DirNames = { "nord", "est", "sud", "ouest" };
        /// « au nord », « à l'est » ; « le nord », « l'est ».
        private static string DirAt(int d) => d == 1 || d == 3 ? "à l'" + DirNames[d] : "au " + DirNames[d];
        private static string DirThe(int d) => d == 1 || d == 3 ? "l'" + DirNames[d] : "le " + DirNames[d];

        // ---------------------------------------------------------------- départ et retour sur la carte

        private void GridStart()
        {
            if (Grid != null) { GridResume(); return; }
            GrandMapRules k = Opt.Map;
            // Les étages : trois thèmes tirés parmi les cinq premiers ciels, puis Salem ; un sous-boss tiré au hasard devant chaque Porte.
            var themes = new List<int> { 1, 2, 3, 4, 5 };
            Rng.Shuffle(themes);
            _gThemes = new List<int>();
            for (int f = 0; f < k.Floors - 1; f++) _gThemes.Add(themes[f % themes.Count]);
            _gThemes.Add(6);
            // Les gardiens des cinq premiers ciels, puis la Main : jamais Melchisedec (il attend tout en haut), ni un gardien du prototype, qui ferait double emploi.
            List<string> bosses = Cat.Encounters.Values.Where(e => e.Boss && e.Foes.Count > 0 && e.Chapter >= 1 && e.Chapter <= 5 && e.Id != "_carte").Select(e => e.Id).ToList();
            string hand = FlowContent.HandEncounter(Cat, 3, true);
            if (!string.IsNullOrEmpty(hand) && Cat.Encounters.ContainsKey(hand) && !bosses.Contains(hand)) bosses.Add(hand);
            Rng.Shuffle(bosses);
            // la première Porte est gardée par un gardien des trois premiers ciels : les plus durs (ciels 4 et 5, la Main) attendent plus haut
            int soft = bosses.FindIndex(id => id != hand && Cat.Encounters[id].Chapter >= 1 && Cat.Encounters[id].Chapter <= 3);
            if (soft > 0) { string t = bosses[0]; bosses[0] = bosses[soft]; bosses[soft] = t; }
            _gBosses = bosses;
            _gBrasFloor = k.BrasOneIn <= 0 ? -1 : k.BrasOneIn == 1 ? 0 : Rng.Next(k.BrasOneIn) == 0 ? Rng.Next(Math.Max(1, k.Floors - 1)) : -1;
            ResetChapterTally();
            _fights = 0;
            Say("carte", "Le Paradis a " + k.Floors + " étages. Chacun a sa Porte gardée. Tout en haut, Melchisedec.", 0, -1, "grande_carte");
            Say("carte", "Tu sais où sont les Portes. Tu connais chaque case. Emmène-les ailleurs.", 1, Run.Possessed, "grande_carte_traitre");
            Narrate("grande_carte");
            OpenFloor(0, 0, 0, -1, 0);
            GridResume();
        }

        private List<int> _gThemes = new List<int>();
        private List<string> _gBosses = new List<string>();
        private int _gBrasFloor = -1, _gFogLeft = 2;
        private bool _gDoorWon, _gToDoor, _gTribDue, _gBallSeen;
        private int _gBallKey = -1;
        private int BallKey => Grid.Floor * 100000 + Grid.Moved * 1000 + Grid.Steps;
        public static readonly string[] FloorNames = { "L'Échelle", "Le Firmament", "Le Jardin", "La Mer de Verre", "La Douane du Paradis", "Salem" };
        public int Floor => Grid != null ? Grid.Floor : 0;
        private bool LastFloor => Grid != null && Grid.Floor >= Grid.K.Floors - 1;
        /// Les Portes passées, pour la page de fin : l'étage où l'on est, compté depuis zéro ; tous, si la table bat Melchisedec (il garde la dernière).
        private int FloorsCleared(bool won) => !GridOn || Grid == null ? ChapterOrder : won ? Grid.K.Floors : Grid.Floor;
        private string FloorName => FloorNames[Math.Max(0, Math.Min(5, (Grid != null ? Grid.Theme : 1) - 1))];

        private void OpenFloor(int floor, int stepsBefore, int bossBonus, int chief, int elections)
        {
            GrandMapRules k = Opt.Map.ForFloor(floor);
            k.BrasOneIn = floor == _gBrasFloor ? 1 : 0;
            Grid = new GrandMap(Rng, k, _gThemes[Math.Min(floor, _gThemes.Count - 1)]) { Floor = floor, StepsBefore = stepsBefore, BossBonusHp = bossBonus, Elections = elections, TribunalDone = true };
            // nouvel étage : on réélit tout de suite, sauf un Chef à vie (la place achetée à Napoléon, ArcanaGame.Suite.cs)
            if (chief >= 0) { Grid.Appoint(chief); if (chief != ChiefForLife) Grid.Since = k.Mandate; }
            OpenPrison();   // un nouvel étage : le prisonnier est libre (ArcanaGame.Prison.cs)
            CatsLeave();    // et les chats s'en vont (ArcanaGame.Cats.cs)
            CloseConclaves();   // un Chef à vie : pas de Conclave à cet étage non plus
            _gNightSaid = false; _gStage = 0;
            _strokes.Clear();
            _gFacts.Clear();   // les faits de la Longue-Vue parlaient de la Porte de l'étage d'avant
            EyesNewFloor();   // les trois yeux : ceux qu'il n'a pas perdus se rouvrent
            if (_gLostArm >= 0) Grid.PlaceRepousse();
            GridSteps();
            GridRegion(Grid.Pos);
            Say("etage", "Étage " + (floor + 1) + " sur " + k.Floors + " : " + FloorName + ".", 0, -1, "etage_" + Grid.Theme);
            Narrate("chapitre_" + Chapter.Id);
        }

        private void GridSteps() { Run.Steps = Grid.TotalSteps * Grid.K.AwakeNum / Math.Max(1, Grid.K.AwakeDen); Run.Walked = Grid.TotalSteps; }

        /// La Porte d'un étage est tombée : on monte.
        private void NextFloor()
        {
            GrandMap old = Grid;
            ResetChapterTally();
            OpenFloor(old.Floor + 1, old.TotalSteps, old.BossBonusHp, old.Chief, old.Elections);
            if (Grid.Floor == Grid.K.TribunalFloor && !TribunalEnds) _gTribDue = true;
            GridResume();
        }

        /// Ce que le Lecteur dit devant un gardien. Il nomme celui qui est là : un sous-boss tiré au hasard ne vient pas forcément du ciel de l'étage.
        private static string GuardianVoice(Encounter e) => e.Foes.Contains("main_dieu") ? "main_s_abat"
            : e.Chapter >= 1 && e.Chapter <= 5 ? "gardien_" + FlowContent.Chapters[e.Chapter - 1].Id : "gardien";

        /// Le sous-boss qui garde la Porte de cet étage. La Nuit : il vient à la table, plus fort.
        private void GridDoorFight(bool night)
        {
            string id = _gBosses.Count > 0 ? _gBosses[Grid.Floor % _gBosses.Count] : FlowContent.Encounter(Cat, Opt.Chapters[ChapterOrder], "boss", Rng, Opt.ChapterEncounters);
            Encounter src = Cat.Encounters[id];
            var enc = new Encounter { Id = "_carte", Name = src.Name, Elite = src.Elite, Boss = true, Chapter = src.Chapter, Backdrop = src.Backdrop, Chest = true, Insigne = src.Insigne, HpPercent = src.HpPercent, DamagePercent = src.DamagePercent };
            enc.Foes.AddRange(src.Foes);
            Cat.Encounters["_carte"] = enc;
            GridSteps();
            _fightKind = NodeKind.Boss;
            Phase = FlowPhase.Combat;
            Combat = Run.StartCombat("_carte");
            Final = false; Duel = null;
            if (night)
                foreach (FoeUnit u in Combat.Foes) { u.MaxHp = u.MaxHp * (100 + Grid.K.BossHpNight) / 100; u.Hp = u.MaxHp; }
            Say("porte", "Devant la Porte de l'étage : " + src.Name + "." + (night ? " La Nuit l'a nourri : +" + Grid.K.BossHpNight + " % de PV." : ""), 0, -1, "porte_gardee");
            Narrate(GuardianVoice(src));
            _gDoorWon = true;   // lu au retour sur la carte (si la table perd, la partie est finie)
            _fights++;
            ApplyWatch();
            Pump();
        }

        private void GridRegion(MapCase c)
        {
            ChapterOrder = Math.Max(0, Math.Min(Opt.Chapters.Count - 1, c.Region - 1));
            Run.Chapter = Opt.ChapterEncounters ? Opt.Chapters[ChapterOrder] + 1 : 0;
        }

        /// La table est sur sa case, ce qui s'y passait est fini : on enchaîne (suite du Gardien, Nuit, tribunal, élection, vote).
        private void GridResume()
        {
            if (Run.Outcome != RunOutcome.None) { GameOver(); return; }
            Combat = null; Final = false; Duel = null; _thenHotel = false;
            if (_detourCase != null) { MapCase to = _detourCase; _detourCase = null; EnterCase(to); return; }   // l'avis du détour est lu : la case s'ouvre (ArcanaGame.Eyes.cs)
            if (_gDoorWon && JudgementDue(false) && Cat.Events.ContainsKey(JudgementId)) { _gJudged.Add(Grid.Floor); StartEvent(false, JudgementId); return; }
            if (_gDoorWon && TribunalEndDue) { _gTribFloors.Add(Grid.Floor); _hotelBetween = false; Say("tribunal", "La Porte de l'étage est tombée. Avant de monter, le tribunal."); StartTribunal(); return; }
            if (_gDoorWon) { _gDoorWon = false; NextFloor(); return; }
            if (_gToFinal) { _gToFinal = false; GridFinal(); return; }
            if (_gToDoor) { _gToDoor = false; GridDoorFight(Grid.NightFallen); return; }
            if (SuiteNews()) return;   // la Suite présidentielle a vendu la place de Chef à ce passage : l'avis « Coup d'État » (ArcanaGame.Suite.cs)
            if (EnvelopeNews()) return;   // des enveloppes ont glissé sous les portes : qui a reçu combien (ArcanaGame.Envelope.cs)
            MapCase c = Grid.Pos;
            if (!c.Done)
            {
                if (c.Kind == CaseKind.Gardien && _gStage == 1)
                {
                    _gStage = 3;
                    MapAnnounce a = Grid.AnnounceSure();
                    Info("Le Gardien parle", new[] { "Le Gardien tombé dit vrai : la Porte est à " + Pas(a.Val) + " d'ici.", "C'est sûr, et noté sur la carte." }, "gardien_parle");
                    return;
                }
                c.Done = true;
            }
            if (Grid.NightFallen && !_gNightSaid)
            {
                _gNightSaid = true;
                if (LastFloor)
                {
                    _gToFinal = true;
                    Info("La Nuit tombe", new[] { "Vous avez fait trop de pas : Melchisedec vient à vous.", "Il a eu le temps de se préparer : +" + Grid.K.BossHpNight + " % de PV." }, "nuit_tombe");
                }
                else
                {
                    _gToDoor = true;
                    Info("La Nuit tombe", new[] { "Vous avez fait trop de pas : le gardien de la Porte vient à vous.", "Il a eu le temps de se préparer : +" + Grid.K.BossHpNight + " % de PV." }, "nuit_tombe");
                }
                return;
            }
            // Le Jugement, une fois par étage (pas à l'étage du tribunal, qui juge déjà) : dès que la table a fini la case de son 2e pas,
            // quelle qu'elle soit. Jusqu'au 11 décembre il prenait la place du premier mystère de l'étage : il en mangeait 1,6 sur les 3
            // d'une partie, et les 18 complots ne sortaient presque jamais (chacun dans 1 % des parties).
            if (JudgementDue() && Cat.Events.ContainsKey(JudgementId)) { _gJudged.Add(Grid.Floor); StartEvent(false, JudgementId); return; }
            if (_gTribDue)
            {
                _gTribDue = false;
                if (Opt.Tribunal && Run.Possessed >= 0 && N >= 3) { _hotelBetween = false; StartTribunal(); return; }
            }
            if (Grid.NeedsElection) { StartElection(); return; }
            // à chaque nouvelle case, le Chef consulte la boule de voyance avant que la table reparte
            if (_gBallKey != BallKey && Grid.Chief >= 0) { StartLantern(); return; }
            StartMoveVote();
        }

        private static string Pas(int n) => n + (n > 1 ? " pas" : " pas");

        private void ResetVotes() { _gVotes = Enumerable.Repeat(-2, N).ToArray(); _gTurns = new int[N]; }
        private int[] _gTurns = new int[0];   // combien de fois chacun a changé d'avis dans ce vote (toute la table voit les flèches bouger)

        // ---------------------------------------------------------------- le Chef et la Lanterne

        private void StartElection()
        {
            if (N < 2) { Grid.Appoint(0); Chief = 0; StartLantern(); return; }
            if (ExplainMole()) return;    // les pistes de la Taupe peuvent être fausses : dit à tous, une fois, au tout début (ArcanaGame.Chief.cs)
            if (ExplainChief()) return;   // un Chef par étage : la règle, dite à toute la table avant la toute première élection (ArcanaGame.Chief.cs)
            Phase = FlowPhase.Election;
            _gConclave = false;
            _gMute = false;
            ResetVotes();
            Say("election", ElectionLine(), 0, -1, "election");
            Narrate("election");
        }

        private bool ElectIntent(FlowIntent it)
        {
            int p = it.player;
            if (it.Kind != IntentKind.Elect || _gVotes[p] != -2) return false;
            // au Conclave, le Chef en place est rééligible : voter pour lui, c'est le garder
            if (it.a != -1 && (it.a < 0 || it.a >= N || it.a == p || (!_gConclave && it.a == Grid.Chief))) return false;
            _gVotes[p] = it.a;
            if (_gVotes.Any(v => v == -2)) return true;
            if (_gConclave) { EndConclave(); return true; }
            int chief = Grid.Elect(_gVotes);
            Chief = chief;
            var parts = new List<string>();
            for (int i = 0; i < N; i++) parts.Add(NameOf(i) + " : " + (_gVotes[i] < 0 ? "blanc" : NameOf(_gVotes[i])));
            Say("election", string.Join(", ", parts) + ". " + NameOf(chief) + " est Chef.", 0, -1, "chef_elu");
            // la Dîme ne vient plus des combats : une par élection
            if (Run.Possessed >= 0 && !EyesOn) { Run.Dime++; Run.DimeGauge++; Say("dime", "Une élection : la Dîme monte de 1.", 1, Run.Possessed); }
            StartLantern();
            return true;
        }

        private void StartLantern()
        {
            Phase = FlowPhase.Lantern;
            _gRead = Grid.LanternRead(Grid.Chief, Run.Possessed);
            _gBallSeen = false; _gBallKey = BallKey;
            DropAnnounce();
            Say("lanterne", NameOf(Grid.Chief) + " se penche sur la boule de voyance.", 0, -1, "lanterne");
        }

        /// Demande de Loïc (9 décembre au soir, après la bêta) : « mets un décompte : si le chef ne clique pas sur la boule de la voyante au
        /// bout de 15 s, ça donne le rôle de chef à un autre joueur aléatoire ». Puis (13 décembre au soir, avec le Chef d'étage) : « gardons
        /// l'idée du timer : s'il met trop longtemps à cliquer sur la boule ou à donner le nombre de pas, ça élit un nouveau chef pour ne pas
        /// bloquer la game ». Les règles ne comptent pas le temps : c'est l'hôte (la table en ligne, la partie solo) qui appelle BallTimeout
        /// quand BallWaitKey n'a pas changé depuis BallWaitSeconds secondes.
        public const int BallSeconds = 15;
        /// Le temps de donner le nombre de pas, une fois la boule lue (on peut en discuter au vocal avant de le dire).
        public const int AnnounceSeconds = 30;
        /// La durée de l'attente en cours : BallSeconds avant le clic sur la boule, AnnounceSeconds ensuite.
        public int BallWaitSeconds => Phase == FlowPhase.GrandMap ? RouteSeconds : _gBallSeen ? AnnounceSeconds : BallSeconds;

        /// Non nul tant que la boule attend le Chef (son clic, puis son nombre de pas) ; change à chaque nouvelle attente (autre case, autre Chef,
        /// boule lue).
        /// Le Chef tranche : aussi tant qu'il n'a pas choisi la direction (RouteSeconds).
        public string BallWaitKey => GridOn && Grid != null && Grid.Chief >= 0 && !_gInFinal && (Phase == FlowPhase.Lantern || Phase == FlowPhase.GrandMap && ChiefDecides)
            ? Grid.Floor + ":" + Grid.TotalSteps + ":" + Grid.Moved + ":" + Grid.Chief + ":" + _gBallPasses + (Phase == FlowPhase.GrandMap ? ":route" : _gBallSeen ? ":annonce" : "") : null;
        private int _gBallPasses;
        /// Pour le Sim et les tests : fois où la boule a parlé à la place d'un Chef à vie trop lent.
        public int LifeBallSpoke;

        /// Le Chef n'a pas touché la boule, ou pas donné le nombre de pas, à temps : on élit un autre Chef, sans lui (il ne vote pas et ne peut pas
        /// être élu : il est le Chef sortant). À deux, l'autre devient Chef tout de suite. Le nouveau Chef lit la boule à son tour.
        public bool BallTimeout()
        {
            if (BallWaitKey == null || N < 2) return false;
            int old = Grid.Chief;
            bool route = Phase == FlowPhase.GrandMap;   // le Chef tranche : il n'a pas choisi la direction
            bool late = !route && _gBallSeen;   // il avait lu la boule, mais n'a rien dit
            if (route) RouteTimeouts++; else if (late) AnnounceTimeouts++; else ChiefTimeouts++;
            _gBallPasses++;
            int read = _gRead;
            _gRead = -1;
            DropAnnounce();
            string why = NameOf(old) + (route ? " n'a pas choisi la direction à temps." : late ? " n'a pas donné le nombre de pas à temps." : " n'a pas touché la boule à temps.");
            // Un Chef à vie ne tombe pas : la boule parle à sa place, à toute la table, et dit ce qu'elle lui montrait (il n'a pas pu mentir).
            if (old == ChiefForLife && !route && read >= 0)
            {
                LifeBallSpoke++;
                Grid.Announce(old, read);
                KeepAnnounce(old, read, read);
                Say("annonce", why + " Il est Chef à vie : la boule parle à sa place. La Porte est à " + Pas(read) + ".", 0, -1, "boule_parle");
                Narrate("boule_parle");
                StartMoveVote();
                return true;
            }
            if (N == 2)
            {
                int next = 1 - old;
                Grid.Appoint(next); Chief = next;
                Say("election", why + " " + NameOf(next) + " devient Chef" + (ChiefPerFloor ? " de l'étage." : "."), 0, -1, "chef_trop_lent");
                Narrate("chef_trop_lent");
                StartLantern();
                return true;
            }
            Phase = FlowPhase.Election;
            _gConclave = false;
            _gMute = true;
            ResetVotes();
            _gVotes[old] = -1;
            Say("election", why + " On élit un autre Chef" + (ChiefPerFloor ? " pour l'étage." : ".") + " " + NameOf(old) + " ne vote pas cette fois.", 0, -1, "chef_trop_lent");
            Narrate("chef_trop_lent");
            return true;
        }

        /// Le Chef touche la boule (MapAck) : elle lui montre la distance, à lui seul. Puis il annonce ce qu'il veut (Announce).
        private bool LanternIntent(FlowIntent it)
        {
            if (it.player != Grid.Chief) return false;
            if (it.Kind == IntentKind.MapAck)
            {
                if (_gBallSeen) return false;
                _gBallSeen = true;
                Say("lanterne", "Pour toi seul : la Porte est à " + Pas(_gRead) + ". Dis ce que tu veux à la table.", 1, Grid.Chief, "boule_lue");
                return true;
            }
            if (it.Kind != IntentKind.Announce || !_gBallSeen || it.a < 0 || it.a > Grid.K.N + Grid.K.H) return false;
            Grid.Announce(Grid.Chief, it.a);
            KeepAnnounce(Grid.Chief, it.a, _gRead);   // de quoi le contester (« Je conteste ! »)
            Say("annonce", NameOf(Grid.Chief) + " annonce : la Porte est à " + Pas(it.a) + ".", 0, -1, "annonce");
            _gRead = -1;
            StartMoveVote();
            return true;
        }

        // ---------------------------------------------------------------- marcher

        private void StartMoveVote()
        {
            Phase = FlowPhase.GrandMap;
            ResetVotes();
            if (Run.Possessed < 0 || (EyesOn && !EyesSab)) return;
            SabSync();
            if (_gSabBack) Say("carte", "Nouveau possédé : il retrouve tous ses sabotages, chacun une fois.", 0, -1, "sabotages_rendus");
            _gSabBack = false;
        }

        private bool MoveIntent(FlowIntent it)
        {
            int p = it.player;
            if (it.Kind == IntentKind.Ring) return RingIntent(it);
            if (RingOn) return RingRoute(it);   // l'anneau de commandement du Diable : son porteur choisit seul (ArcanaGame.Fair.cs)
            if (ChiefDecides && Grid.Chief >= 0) return RouteIntent(it);   // le Chef tranche (ArcanaGame.Tranche.cs)
            if (it.Kind != IntentKind.MapMove || it.a < 0 || it.a > 3 || Grid.Toward(it.a) == null) return false;
            if (_gVotes[p] >= 0 && _gVotes[p] != it.a && ++_gTurns[p] == 2) Narrate("vote_girouette");
            _gVotes[p] = it.a;   // on peut changer d'avis tant que tout le monde n'a pas voté
            if (_gVotes.Any(v => v == -2)) return true;
            int[] votes = (int[])_gVotes.Clone();
            MapCase c = March(votes);
            // un combat ouvre aussitôt : la phrase attendrait la fin de l'entracte et parlerait du vote en plein premier tour
            bool fight = !c.Done && (c.Kind == CaseKind.Combat || c.Kind == CaseKind.Elite || c.Kind == CaseKind.Nuee || c.Kind == CaseKind.Gardien || c.Kind == CaseKind.Porte);
            if (!Detoured && !fight && votes.Distinct().Count() > 1) NarrateVote(votes.GroupBy(v => v).Select(g => g.Count()), true);
            Arrive(c);
            return true;
        }

        private void EnterCase(MapCase c)
        {
            DropAnnounce();
            GridRegion(c);
            _gStage = 1; _thenHotel = false;
            if (c.Done) { GridResume(); return; }
            if (c.Rigged)
            {
                // la case était faussée : la Porte saute ailleurs, puis la case se joue comme d'habitude
                c.Rigged = false;
                if (Grid.JumpDoor())
                {
                    _gFacts.Clear();   // les faits de la Longue-Vue parlaient de l'ancienne place de la Porte
                    Say("carte", "Cette case était faussée : la Porte a sauté ailleurs. Les annonces d'avant ne valent plus rien. " + DoorChiefLine, 0, -1, "porte_deplacee");
                    Narrate("porte_deplacee");
                    Notice("Case faussée", new[] { "Le possédé avait faussé cette case : la Porte a sauté ailleurs.", "Les annonces d'avant ne valent plus rien.", SabSpent(CoupRig, false) });
                }
            }
            // un ange majeur lâché par le possédé : la table voit que c'est un sabotage, et lequel, avant de se battre
            if (c.Sabotaged && c.Kind == CaseKind.Elite)
            {
                Say("carte", "Un ange majeur attendait sur cette case : le possédé l'y avait lâché.", 0, -1, "ange_lache");
                Notice("Un ange majeur", new[] { "Le possédé avait lâché ici un ange majeur.", SabSpent(CoupElite, c.ByEye) });
            }
            switch (c.Kind)
            {
                case CaseKind.Combat:
                    // Le Péage : une fois sur TollOdds, et TollPerFloor fois par étage au plus, les anges proposent de laisser passer, contre de l'or ou un fardeau
                    if (_fights >= 1 && N >= 2 && (TollPerFloor <= 0 || TollsOn(Grid.Floor) < TollPerFloor) && Rng.Next(TollOdds) == 0) { _gTolls.Add(Grid.Floor); StartToll(); }
                    else GridFight(c, NodeKind.Combat, _fights == 0 ? "a" : "x");
                    break;
                case CaseKind.Elite: GridFight(c, NodeKind.Elite, "elite"); break;
                case CaseKind.Gardien: GridFight(c, NodeKind.Elite, "elite"); break;
                case CaseKind.Event:
                    // une Curiosité (l'ancienne case d'un Conclave) : un des six événements neufs, pas encore vu dans cette partie. Elle garde sa case : le compte se rattrape au mystère suivant
                    if (c.Curio && StartCurio()) { }
                    // un événement sur deux se joue (LiveRules.Share, ArcanaGame.Live.cs) : les Backrooms quand c'est leur partie, sinon un mini-jeu
                    else if (MysteryPlays()) { if (BackroomsNow) StartBackrooms(); else StartLiveDraw(); }
                    // (le Jugement ne prend plus la place d'un mystère : il siège après la case du 2e pas, voir GridResume)
                    else if (Opt.Abduction && !_gAbductDone && Run.AbductionDue && Grid.Steps >= 3 && Cat.Events.TryGetValue(AbductionId, out VoteEvent ab) && Run.CanOffer(ab))
                    { _gAbductDone = true; StartEvent(false, AbductionId); }
                    else if (!LiveOn && BackroomsNow) StartBackrooms();   // sans mini-jeux (à deux joueurs), ils viennent comme avant
                    else if (CatsDue) StartCats();   // La Boîte de Schrödinger, une fois par partie (ArcanaGame.Cats.cs)
                    else if (PrisonDue && Rng.Next(PrisonOdds) == 0) StartPrison();   // la prison de Guantanamen, une fois par partie (ArcanaGame.Prison.cs)
                    else if (Grid.Quest == null && TresorOdds > 0 && Rng.Next(TresorOdds) == 0 && TreasureMap()) EventsChosen++;
                    else if (Rng.Next(BrokenBreadOdds) == 0) { BrokenBread(); EventsChosen++; }
                    else if (Rng.Next(LongueVueOdds) == 0) StartPlace("longue_vue", "La Longue-Vue", "Une longue-vue au bord du nuage, une malle à ses pieds. Un seul choix.",
                        new[] { "Regarder : un fait vrai sur la Porte, dit à tous.", "Fouiller : une carte pour chacun, au choix." });
                    else StartEvent(false);
                    break;
                case CaseKind.Secret: StartEvent(true); break;
                case CaseKind.Coffre:
                    _treasureChest = true;
                    if (!StartTreasure()) GridResume();
                    break;
                case CaseKind.Hotel: StartHotel(false); break;
                case CaseKind.Foire: StartFair(); break;          // la Fête foraine du Diable (ArcanaGame.Fair.cs)
                case CaseKind.Conclave: StartConclave(); break;   // on revote pour le Chef de l'étage (ArcanaGame.Chief.cs)
                case CaseKind.Cle: TakeCle(); break;   // la clé de la prison (ArcanaGame.Prison.cs)
                case CaseKind.Sacre:
                    {
                        // la première fois, la couronne se danse (Midsommeil, ArcanaGame.Live.cs) ; à deux joueurs, ou la fois d'après, elle se vote
                        if (LiveOn && Array.IndexOf(LiveGame.Drafts, "sacre") < 0 && LivePlayed.All(k => k.Key != "sacre")) { StartLive("sacre"); break; }
                        var opts = new List<string>();
                        for (int i = 0; i < N; i++) opts.Add(NameOf(i));
                        StartPlace("sacre", "Le Sacre", "Une seule couronne. Celui qui la porte gagne " + SacreMaxHp + " PV max, un soin complet, " + SacreUpgrades + " cartes améliorées et une nouvelle carte.", opts);
                        break;
                    }
                case CaseKind.Bras:
                    {
                        var opts = new List<string>();
                        for (int i = 0; i < N; i++) opts.Add("Le bras de " + NameOf(i));
                        opts.Add("Refuser");
                        StartPlace("bras", "Le Bras droit", "Un billot. Celui qui donne son bras n'a plus d'énergie un tour sur deux. En échange, chacun reçoit une relique et " + BrasUpgrades + " cartes améliorées.", opts);
                        break;
                    }
                case CaseKind.Cloche:
                    {
                        bool moved = Grid.MoveDoor();
                        if (moved) _gFacts.Clear();   // les faits de la Longue-Vue parlaient de l'ancienne place de la Porte
                        Info("La Cloche", moved
                            ? new[] { "La cloche sonne : la Porte a bougé de " + Grid.K.DoorShift + " cases.", "Les annonces d'avant ne valent plus rien. " + DoorChiefLine }
                            : new[] { "La cloche sonne dans le vide. Rien ne bouge." }, "cloche");
                        break;
                    }
                case CaseKind.Piege:
                    {
                        Grid.SpringTrap();
                        if (c == Grid.Quest) TreasuresSpoiled++;
                        for (int i = 0; i < N; i++) Hurt(i, Grid.K.TrapDamage);
                        // Loïc, 10 décembre au soir : « j'ai l'impression qu'il peut les utiliser plus qu'une fois par partie ». Les Autels d'origine
                        // (plusieurs par étage) ressemblaient à « Gâter » : la table lit maintenant lequel des deux elle a trouvé.
                        Info("L'Autel du Prêtre", new[] { "Un autel, du pain encore tiède.", "Chacun perd " + Grid.K.TrapDamage + " PV. Melchisedec aura " + Grid.K.BossHpPerTrap + " % de PV en plus au combat final.",
                            c.Sabotaged ? "Le possédé avait gâté cette case. " + SabSpent(CoupSpoil, c.ByEye) : "Cet autel était là avant vous : ce n'est pas un sabotage du possédé." }, "autel_pretre");
                        break;
                    }
                case CaseKind.Christ:
                    // Le Christ cosmique (10 décembre au soir) : sa chambre en plein écran, et un choix pour chacun, en secret (ResolveChrist).
                    StartPlace("christ", "Le Christ cosmique",
                        "Debout sur son lit, en robe blanche, il joue de la flûte de Pan. Il propose de vous imposer les mains. Derrière vous, une lucarne.",
                        new[] { ChristBelieve, ChristDoubt });
                    break;
                case CaseKind.Tresor:
                    {
                        TreasuresTaken++;
                        var changes = new List<DeckChangeV>();
                        for (int i = 0; i < N; i++) { HealSeat(i, TresorHeal); UpgradeSome(i, TresorUpgrades, changes); }
                        _events.Add(new FlowEvent { kind = "tresor", text = "Le Trésor est trouvé.", target = -1, key = "tresor_trouve" });
                        Say("lieu", "Le Trésor. La croix disait vrai.", 0, -1, "tresor_trouve"); Narrate("tresor_trouve");
                        ChangesNotice("Le Trésor", "Un coffre ! Chacun gagne " + TresorHeal + " PV, et la table reçoit une relique.", changes);
                        _treasureChest = true;
                        if (!StartTreasure()) GridResume();
                        break;
                    }
                case CaseKind.Repousse:
                    {
                        int who = _gLostArm;
                        if (who >= 0) { Run.Party[who].LostArm = false; _gLostArm = -1; }
                        Info("La Repousse", who >= 0
                            ? new[] { "Une source tiède. " + NameOf(who) + " y plonge l'épaule.", "Son bras repousse. Il retrouve toute son énergie." }
                            : new[] { "Une source tiède. Personne n'a rien à y faire repousser." }, "repousse");
                        break;
                    }
                case CaseKind.Porte:
                    if (LastFloor) { _gToFinal = true; Info("La Porte", new[] { "Elle est là. Derrière, la Terre.", "Devant, Melchisedec." }, "porte_trouvee"); }
                    else { _gToDoor = true; Info("La Porte de l'étage", new[] { "Elle est là.", "Devant, quelqu'un vous attend." }, "porte_etage"); }
                    break;
                case CaseKind.Nuee:
                    {
                        // La nuée : rien à combattre, le temps de trier son jeu. Chacun améliore une carte gagnée ; s'il n'en a pas, une carte de départ s'en va.
                        var changes = new List<DeckChangeV>();
                        for (int i = 0; i < N; i++)
                        {
                            HeroLoadout l = Run.Party[i];
                            int up = l.Deck.FindIndex(k => !k.Up && k.Def.Rarity != Rarity.Depart && k.Def.Kind != CardKind.Malediction);
                            if (up >= 0 && UpgradeCard(i, up, changes)) continue;
                            int at = Run.BasicIndex(i);
                            changes.Add(new DeckChangeV { player = i, gone = at >= 0, card = at >= 0 ? CardOf(l.Deck[at], at) : new CardV() });
                            if (at >= 0) l.Deck.RemoveAt(at);
                        }
                        ChangesNotice("La nuée", "Personne à combattre : chacun trie son jeu.", changes);
                        Say("carte", "Une nuée vide. Chacun trie son jeu.", 0, -1, "nuee_vide");
                        GridResume();
                    }
                    break;
                default:
                    GridResume();
                    break;
            }
        }

        /// Les Backrooms : rares (une partie sur quatre), jamais au tout premier pas de l'étage. Ils se jouent : ils comptent avec les mini-jeux.
        private bool BackroomsNow => Opt.Backrooms && !_gBackroomsDone && Grid.Steps >= 2 && Cat.Events.TryGetValue(BackroomsId, out VoteEvent br) && Run.CanOffer(br) && Run.BackroomsDue;
        private void StartBackrooms() { _gBackroomsDone = true; StartEvent(false, BackroomsId); }

        private int HpOf(int seat) { HeroLoadout l = Run.Party[seat]; return l.Hp > 0 ? l.Hp : Run.MaxHpOf(seat); }
        private void Hurt(int seat, int n) { Run.Party[seat].Hp = Math.Max(1, HpOf(seat) - n); }
        private void HealSeat(int seat, int n) { Run.Party[seat].Hp = Math.Min(Run.MaxHpOf(seat), HpOf(seat) + n); }

        // ---------------------------------------------------------------- combats

        /// Un combat sur une case. L'Éveil : la force des anges suit le nombre de pas (Run.Steps, courbe Balance.Awake du fil combat), pas la région.
        /// La rencontre est copiée seulement pour qu'un Gardien laisse toujours un coffre.
        private void GridFight(MapCase c, NodeKind kind, string slot)
        {
            int ci = Opt.Chapters[ChapterOrder];
            string id = FlowContent.Encounter(Cat, ci, slot, Rng, Opt.ChapterEncounters);
            Encounter src = Cat.Encounters[id];
            var enc = new Encounter
            {
                Id = "_carte", Name = src.Name, Elite = src.Elite, Boss = src.Boss, Chapter = src.Chapter, Backdrop = src.Backdrop,
                Chest = src.Chest || c.Kind == CaseKind.Gardien, Insigne = src.Insigne,
                HpPercent = src.HpPercent, DamagePercent = src.DamagePercent
            };
            enc.Foes.AddRange(src.Foes);
            Cat.Encounters["_carte"] = enc;
            GridSteps();
            _fightKind = kind;
            Phase = FlowPhase.Combat;
            Combat = Run.StartCombat("_carte");
            Final = false; Duel = null;
            if (Run.Objective != null && Run.Possessed >= 0)
                Say("objectif", "Ton objectif secret : " + Run.Objective.Name + ". " + Run.Objective.Text, 1, Run.Possessed);
            Narrate(src.Boss ? GuardianVoice(src) : kind == NodeKind.Elite ? "combat_elite" : Run.Fights == 1 ? "premier_combat" : "combat_debut");
            _fights++;
            ApplyWatch();
            Pump();
        }

        /// Sur la grande carte, la Dîme vient des élections, pas des combats : seul l'objectif secret réussi paie encore la sienne
        /// (retour de Loïc du 11 déc. : le possédé doit comprendre à quoi servent ses objectifs).
        private void GridAfterCombat(CombatReport rep)
        {
            if (!GridOn || rep == null || rep.DimeGained <= 0 || _gInFinal) return;
            int keep = rep.ObjectiveDone ? Math.Min(rep.DimeGained, Cat.Balance.DimePerObjective) : 0;
            int drop = rep.DimeGained - keep;
            Run.Dime -= drop; Run.DimeGauge -= drop;
            rep.DimeGained = keep;
        }

        /// Le combat final : devant la Porte, ou là où la Nuit a surpris la table.
        private void GridFinal()
        {
            _gInFinal = true;
            OpenPrison();   // devant Melchisédech, tout le monde se bat (ArcanaGame.Prison.cs)
            ChapterOrder = Opt.Chapters.Count - 1;
            Run.Chapter = Opt.ChapterEncounters ? Opt.Chapters[ChapterOrder] + 1 : 0;
            // les pas sont déjà comptés par Run.Steps (courbe du fil combat) : ici, seulement les Autels et la Nuit
            int bonus = Grid.BossBonusHp + (Grid.NightFallen ? Grid.K.BossHpNight : 0);
            GridSteps();
            StartCombat(NodeKind.Boss);
            ArcanaCombat k = Combat;
            if (k != null && bonus > 0)
            {
                // les pas, les Autels et la Nuit ont nourri Melchisédech
                FoeUnit u = k.Boss != null ? k.Boss.Unit : k.Foes.FirstOrDefault();
                if (u != null) { u.MaxHp = u.MaxHp * (100 + bonus) / 100; u.Hp = u.MaxHp; }
                Say("final", (Grid.BossBonusHp > 0 ? "Les Autels" : "") + (Grid.BossBonusHp > 0 && Grid.NightFallen ? " et la Nuit" : Grid.NightFallen ? "La Nuit" : "") + " : Melchisedec a " + bonus + " % de PV en plus.", 0, -1, "final_bonus");
            }
        }

        // ---------------------------------------------------------------- lieux à vote, lieux à lire

        private void StartPlace(string id, string title, string text, IEnumerable<string> options)
        {
            Phase = FlowPhase.Place;
            EventsChosen++;
            _gPlace = id; _gTitle = title; _gText = text; _gOptions = options.ToList();
            ResetVotes();
            Say("lieu", title + ". " + text, 0, -1, "lieu_" + id);
            Narrate("lieu_" + id);
        }

        /// La couronne du Sacre : des PV max, un soin complet, des cartes améliorées. La carte qu'il choisit vient ensuite (StartReward).
        private void Crown(int seat, List<DeckChangeV> changes)
        {
            HeroLoadout l = Run.Party[seat]; l.MaxHp = Run.MaxHpOf(seat) + SacreMaxHp; l.Hp = l.MaxHp; UpgradeSome(seat, SacreUpgrades, changes);
        }

        private bool PlaceIntent(FlowIntent it)
        {
            int p = it.player;
            if (it.Kind != IntentKind.PlaceVote || it.a < 0 || it.a >= _gOptions.Count) return false;
            _gVotes[p] = it.a;
            if (_gPlace == "peage" && it.a == TollBear) { _gPlace = ""; TollCarried(p); return true; }   // un seul volontaire suffit : on n'attend plus personne
            if (_gVotes.Any(v => v == -2)) return true;
            if (_gPlace == "christ") { _gPlace = ""; ResolveChrist(); return true; }
            var tally = new int[_gOptions.Count];
            foreach (int v in _gVotes) tally[v]++;
            int max = tally.Max();
            List<int> tied = Enumerable.Range(0, tally.Length).Where(i => tally[i] == max).ToList();
            int chief = Grid.Chief;
            bool byChief = tied.Count > 1 && chief >= 0 && tied.Contains(_gVotes[chief]);
            int win = tied.Count == 1 ? tied[0] : byChief ? _gVotes[chief] : tied[Rng.Next(tied.Count)];
            if (tied.Count > 1) { Say("vote", byChief ? "Égalité. Le Chef tranche : " + NameOf(chief) + "." : "Égalité. Le sort décide."); Narrate("vote_egalite"); }
            string place = _gPlace;
            _gPlace = "";
            switch (place)
            {
                case "sacre":
                    {
                        var changes = new List<DeckChangeV>(); Crown(win, changes);
                        Say("lieu", "Le Sacre", 0, -1, "sacre"); Narrate("sacre");
                        ChangesNotice("Le Sacre", NameOf(win) + " porte la couronne : +" + SacreMaxHp + " PV max, un soin complet et une nouvelle carte.", changes);
                        StartReward(false, 1, new List<int> { win }, false, true);
                        break;
                    }
                case "longue_vue":
                    if (win == 0)
                    {
                        string fact = DoorFact();
                        _gFacts.Add(fact);
                        Info("La Longue-Vue", new[] { fact, "C'est vrai. C'est noté sur la carte." }, "longue_vue");
                    }
                    else
                    {
                        Notice("La Longue-Vue", new[] { "La table fouille la malle : " + (Run.PacksNow ? "un paquet de cartes pour chacun." : "une carte pour chacun, au choix.") });
                        StartReward(false, 1, null, false, true);
                    }
                    break;
                case "bras":
                    if (win >= N)
                        Info("Le Bras droit", new[] { "La table refuse. Le billot reste propre." }, "bras_refuse");
                    else
                    {
                        Run.Party[win].LostArm = true; _gLostArm = win;
                        var changes = new List<DeckChangeV>();
                        for (int i = 0; i < N; i++) UpgradeSome(i, BrasUpgrades, changes);
                        MapCase r = Grid.PlaceRepousse();
                        _events.Add(new FlowEvent { kind = "bras_droit", text = NameOf(win) + " donne son bras.", target = win, key = "bras_droit" });
                        ChangesNotice("Le Bras droit", NameOf(win) + " donne son bras : il n'aura plus d'énergie un tour sur deux."
                            + (r != null ? " Une case cachée fait repousser les bras." : ""), changes);
                        _treasureChest = true;
                        if (!StartTreasure()) GridResume();
                    }
                    break;
                case PrisonPlace: CloseCell(win); break;
                case CatsPlace: CatsOut(win == 0); break;
                case "peage":
                    if (win == TollPay)
                    {
                        foreach (HeroLoadout l in Run.Party) l.Gold -= Math.Min(l.Gold, TollGold);   // on ne dit pas qui avait moins : les bourses sont secrètes
                        TollOpen("Chacun a payé. L'ange lève le bras.", "peage_paye");
                    }
                    else GridFight(Grid.Pos, NodeKind.Combat, "x");
                    break;
                default:
                    GridResume();
                    break;
            }
            return true;
        }

        // ---------------------------------------------------------------- le Péage (combat évitable)
        // Demande de Loïc du 9 décembre : « certaines fois le combat peut être évité si les joueurs acceptent de payer tous de l'or
        // ou qu'un joueur accepte qu'on lui ajoute des cartes inutiles ou pénalisantes ».

        public const int TollGold = 25, TollCurses = 2;
        /// Loïc, 19 décembre (« oui rend le péage plus rare ») : il sortait 3,2 fois par partie (un combat sur 3, sans plafond).
        /// Un combat sur TollOdds, et TollPerFloor Péage par étage au plus (0 : sans plafond). Robots (« evenements 60 10 ») : 0,9 par partie, table 36 %.
        public static int TollOdds = 8, TollPerFloor = 1;
        private readonly List<int> _gTolls = new List<int>();
        private int TollsOn(int floor) => _gTolls.Count(f => f == floor);
        public const string TollCurse = "stigmate";

        // Loïc, 24 décembre : « refaire l'événement du péage, il est vraiment trop long ». Trois réponses au lieu de six, plus de paiement refusé
        // (qui a moins de TollGold donne tout ce qu'il a), le premier volontaire règle l'affaire sans attendre les autres, et plus d'écran où
        // chacun doit cliquer CONTINUER : un avis, et la table est déjà repartie.
        public const int TollFight = 0, TollPay = 1, TollBear = 2;

        private void StartToll() => StartPlace("peage", "Le Péage", "Un ange barre la route. Il veut " + TollGold + " pièces de chacun, ou un volontaire pour son fardeau. Sinon, on se bat.",
            new[] { "Se battre", "Payer " + TollGold + " pièces chacun", "Porter le fardeau" });

        private void TollCarried(int bearer)
        {
            CardInst Curse() => new CardInst { Def = Cat.Cards[TollCurse] };
            for (int i = 0; i < TollCurses; i++) Run.Party[bearer].Deck.Add(Curse());
            TollOpen(NameOf(bearer) + " porte le fardeau : " + TollCurses + " cartes « " + Cat.Cards[TollCurse].Name + " » dans son jeu.", "peage_fardeau");
        }

        private void TollOpen(string line, string key)
        {
            Notice("Le Péage", new[] { line });
            Say("lieu", "Le Péage", 0, -1, key);
            Narrate(key);
            GridResume();
        }

        // ---------------------------------------------------------------- la Révélation
        // Demande de Loïc du 9 décembre : une fois par partie, en plein combat, le possédé se révèle. Il passe du côté des anges et combat la
        // table sous sa forme démoniaque. Vaincu, il revient parmi les siens avec un jeu de départ, et l'un des joueurs (lui compris)
        // devient possédé en secret. S'il gagne, la partie est finie.
        // Demande de Loïc du 12 décembre : « il faut que le héros qui se révèle et qui va affronter les autres joueurs, le fasse avec son
        // deck, pas celui de Melchisédech ». Le combat est donc un duel (ArcanaDuel) : il joue SES cartes, ses reliques et ses fioles,
        // avec une réserve de PV à la mesure d'une table entière ; la table joue d'abord, puis lui, chacun son tour.

        public const int RevealHpPercent = 60;
        // Retour des premiers bêta-testeurs (Loïc, 9 décembre au soir : « quand le traître se révèle en début de partie, il est trop fort ») :
        // pas de Révélation au premier étage, puis le révélé grandit avec les étages, comme les decks de la table.
        // Depuis le 12 décembre il joue son propre deck : ses coups sont ceux de ses cartes (RevealDamageByFloor ne sert plus), et sa
        // réserve de PV se mesure à la table qu'il a en face : RevealHpByFloor % des PV qu'il reste aux autres au moment où il se révèle
        // (index d'étage : 0 = premier), RevealHpMin au moins. Une table déjà à genoux ne lui donne donc presque rien, et elle frappe la
        // première : se révéler n'achève pas une table blessée, ça se joue deck contre decks.
        public const int RevealFirstFloor = 1;
        public static int[] RevealHpByFloor = { 0, 250, 250, 250 };
        public static int RevealHpMin = 60;
        /// Loïc, 19 décembre, après une partie sur le zip 7 ter : « celui qui se révèle doit avoir beaucoup de vie […] là il avait ses points
        /// de vie normaux, c'est pas normal. Il faut qu'il ait au moins genre 1000 et quelques points de vie ». Le révélé part donc de
        /// RevealHpBase, et la réserve mesurée à la table (RevealHpByFloor, RevealHostPercent) s'ajoute par-dessus : « mille et quelques ».
        /// Pas mesuré au simulateur (comme les coups doublés du même jour) : ne pas rééquilibrer sans que Loïc le demande.
        public static int RevealHpBase = 1000;
        /// Tous les héros ne valent pas la même chose seuls contre trois (le Serpent brûle à travers l'Armure, le Hibou soigne surtout
        /// les autres) : la réserve du révélé est corrigée selon sa classe, en % (mesuré aux robots, voir Docs/COMBAT.md section 16).
        public static Dictionary<string, int> RevealHostPercent = new Dictionary<string, int> { { "crapaud", 140 }, { "rat", 80 }, { "hibou", 200 }, { "serpent", 62 }, { "poisson", 135 }, { "chien", 120 } };
        public static readonly int[] RevealDamageByFloor = { 0, 65, 80, 95 };
        /// La réserve de PV qu'aurait le possédé s'il se révélait maintenant, dans ce combat.
        public int RevealPool()
        {
            if (Combat == null || Grid == null) return 0;
            int hp = 0;
            for (int i = 0; i < N && i < Combat.Heroes.Count; i++) if (i != Run.Possessed) hp += Math.Max(1, Combat.Heroes[i].Hp);
            int host = Run.Possessed >= 0 && Run.Possessed < Run.Party.Count && RevealHostPercent.TryGetValue(Run.Party[Run.Possessed].ClassId, out int hp100) ? hp100 : 100;
            return RevealHpBase + Math.Max(RevealHpMin, hp * RevealHpByFloor[Math.Min(Grid.Floor, RevealHpByFloor.Length - 1)] / 100 * host / 100);
        }
        public static bool BotsReveal = true;
        /// Le robot du possédé se révèle quand la table est sous ce pourcentage de ses PV.
        public static int BotsRevealHpPercent = 25;
        /// Le trophée de la Révélation (demande de Loïc du 11 décembre : « quand le traître qui se dévoile perd, il faut que les gentils aient
        /// un gros bonus, une relique très rare spéciale qu'on peut avoir que de cette manière ») : chacun des vainqueurs du possédé révélé
        /// reçoit « Le Diable par la Queue » (ArcanaRelics.TrophyId). Faux : pour mesurer ce qu'il change (simulateur).
        public static bool RevealTrophy = true;
        private bool _gRevealFight;
        // Une Révélation par possédé (ArcanaRun.Possessions au moment où il s'est révélé), et une par étage au plus : le possédé qui suit une
        // Révélation vaincue doit attendre l'étage d'après. Avant le 21 décembre, une seule pour toute la partie : le deuxième traître n'en avait plus.
        private int _gRevealHost = -1, _gRevealFloor = -1;
        /// Le combat en cours (ou celui qui a fini la partie) est celui de la Révélation.
        public bool InRevelation => _gRevealFight;
        public bool RevelationUsed => _gRevealHost >= 0;
        private bool RevealSpent => _gRevealHost == Run.Possessions || (_gRevealHost >= 0 && Grid != null && Grid.Floor <= _gRevealFloor);
        private int _gRevealer = -1;

        private bool RevealCan(int p) => GridOn && Grid != null && Grid.Floor >= RevealFirstFloor && p == Run.Possessed && !RevealSpent && N >= 3 && Phase == FlowPhase.Combat && Combat != null && !Combat.Over && !Final && !_gInFinal && Combat.Boss == null && !Run.Party[p].InPrison;

        private bool GridReveal(int p)
        {
            if (!RevealCan(p)) return false;
            ArcanaCombat old = Combat;
            int pool = RevealPool();
            _gRevealHost = Run.Possessions; _gRevealFloor = Grid.Floor; _gRevealFight = true; _gRevealer = p;
            // les blessures du combat interrompu restent
            for (int i = 0; i < N && i < old.Heroes.Count; i++) Run.Party[i].Hp = Math.Max(1, old.Heroes[i].Hp);
            OpenPrison();   // il se révèle : la porte de la cellule saute avec le reste (ArcanaGame.Prison.cs)
            GridSteps();
            // le duel : il garde son deck, ses reliques, ses fioles ; la table joue d'abord
            Final = false;
            Duel = Run.StartDuel(pool);
            Combat = Duel.Table;
            _lastSoloCard = "";
            _events.Add(new FlowEvent { kind = "revelation", text = NameOf(p) + " se révèle. C'était lui. Il prend la place des anges, avec ses cartes.", actor = p, key = "revelation" });
            Say("revelation_regle", "Tu combats la table avec ton deck. Elle joue d'abord, puis toi. Tu as " + Duel.Rogue.MaxHp + " PV. Fais tomber les " + Duel.Shades.Count + " autres.", 1, p, "revelation_regle");
            Narrate("revelation");
            Pump();
            return true;
        }

        /// Le robot du possédé se révèle quand la table est mal en point, à partir du deuxième tour.
        private bool GridBotReveal(int seat)
        {
            if (!BotsReveal || !RevealCan(seat) || Combat.Round < 2 || Grid.Floor < 1) return false;
            int hp = 0, max = 0;
            foreach (HeroUnit h in Combat.Heroes) if (h.Id != seat) { hp += Math.Max(0, h.Hp); max += h.MaxHp; }
            return max > 0 && hp * 100 / max < BotsRevealHpPercent && GridReveal(seat);
        }

        private bool GridEndRevelation()
        {
            if (!_gRevealFight) return false;
            ArcanaCombat k = Combat;
            int was = _gRevealer;
            if (!k.Won) { Run.Outcome = RunOutcome.Possessed; GameOver(); return true; }   // la partie finit sur la Révélation (InRevelation reste vrai)
            _gRevealFight = false;
            // ce que le duel a changé chez chacun reste : PV, fioles bues, cartes coupées
            if (Duel != null) Run.AfterDuel(Duel);
            Run.FinalSeats = null; Final = false; Duel = null;
            // délivré : il revient avec un jeu de départ, rien d'autre
            HeroLoadout l = Run.Party[was];
            l.Deck = Cat.Classes[l.ClassId].Starter.Select(id => new CardInst { Def = Cat.Cards[id] }).ToList();
            Run.Exorcisms++; Run.FormerPossessed.Add(was); Run.Reign = 0; Run.Dime /= 2;
            int burst = Run.BurstEye();   // les trois yeux : vaincu et délivré, il fait perdre un œil à Melchisédech
            // Le trophée : chacun de ses vainqueurs garde un bout de sa queue (les tombés aussi). Lui, rien. Donné avant le nouveau tirage :
            // le prochain hôte peut donc en porter un, comme n'importe quelle relique.
            List<int> trophy = RevealTrophy ? Run.GiveTrophy(was) : new List<int>();
            Relic tr = Cat.Relics[ArcanaRelics.TrophyId];
            if (trophy.Count > 0)
                _events.Add(new FlowEvent { kind = "trophee", key = tr.Id, card = tr.Id, vfx = "trophee", actor = was, amount = trophy.Count,
                    text = "Chacun des vainqueurs de " + NameOf(was) + " reçoit « " + tr.Name + " ». " + tr.Text });
            // Melchisédech entre dans l'un des joueurs, au hasard, lui compris. Personne d'autre ne le sait.
            int next = Rng.Next(N);
            Run.SetPossessed(next);
            // le nouveau possédé retrouve tous ses sabotages (Loïc, 20 décembre) : SabSync, au premier coup d'œil sur eux ; et le reste (NewHost)
            bool burnt = InquiryNewHost(-1);
            TellPossession(was);
            TellNewHost(next);
            Jingle("jingle_verdict");
            var told = new List<string> { NameOf(was) + " est vaincu. Il est délivré : il revient parmi vous, avec son jeu du premier jour." };
            if (EyesOn) told.Add(ArcanaRun.BurstLine(burst));
            if (trophy.Count > 0) told.Add("Sa queue vous est restée dans les mains. Chaque vainqueur en garde un bout : « " + tr.Name + " ». " + tr.Text);
            told.Add("Mais Melchisedec reste : il est entré dans l'un de vous. Personne ne sait qui.");
            if (burnt) told.Add(FichesBurnt);
            Notice("La Révélation", told.ToArray());
            RevelationTiles(was, burst, trophy.Count > 0 ? tr : null, burnt);
            Narrate("revelation_vaincue");
            StartReward(false, -1, null, false, true);
            return true;
        }

        /// Un fait vrai sur la Porte, sans la désigner : de quel côté elle est.
        private string DoorFact()
        {
            MapCase p = Grid.Pos, d = Grid.Door;
            bool ns = _gFacts.Count % 2 == 0;
            if (ns) return d.Y < p.Y ? "La Porte est plus au nord que cette case." : d.Y > p.Y ? "La Porte est plus au sud que cette case." : "La Porte est sur la même ligne que cette case.";
            return d.X < p.X ? "La Porte est plus à l'ouest que cette case." : d.X > p.X ? "La Porte est plus à l'est que cette case." : "La Porte est sur la même colonne que cette case.";
        }

        /// <summary>
        /// Le Christ cosmique : chacun a choisi pour lui seul, en secret. Ceux qui croient regagnent ChristHeal PV ; ceux qui doutent regardent
        /// par la lucarne et voient la vraie distance jusqu'à la Porte, pour eux seuls (une annonce sûre que voit leur seul siège).
        /// Puis il jure une distance à toute la table, juste une fois sur deux, comme avant. La table lit combien ont cru, jamais qui.
        /// Si personne ne croit en lui, il range sa flûte, vexé, et ne jure rien.
        /// </summary>
        private void ResolveChrist()
        {
            var lucarne = new List<int>();
            int believers = 0;
            for (int i = 0; i < N; i++)
            {
                if (_gVotes[i] == 1) { lucarne.Add(i); continue; }
                HealSeat(i, ChristHeal); believers++;
            }
            int truth = Grid.DoorDistance;
            foreach (int i in lucarne) Grid.AnnouncePrivate(i);
            var lines = new List<string>();
            lines.Add(believers == N ? "Tout le monde croit en lui. Il vous impose les mains : chacun regagne " + ChristHeal + " PV."
                : believers == 0 ? "Personne ne croit en lui. Il range sa flûte, vexé."
                : believers == 1 ? "1 joueur a reçu ses mains et regagne " + ChristHeal + " PV." : believers + " joueurs ont reçu ses mains et regagnent " + ChristHeal + " PV.");
            if (believers > 0 && believers < N)
                lines.Add(lucarne.Count == 1 ? "1 joueur a regardé par la lucarne. Il ne dit pas qui." : lucarne.Count + " joueurs ont regardé par la lucarne. Il ne dit pas qui.");
            if (believers > 0)
            {
                MapAnnounce a = Grid.AnnounceChrist();
                lines.Add("Il jure que la Porte est à " + Pas(a.Val) + " d'ici. Il a raison une fois sur deux.");
            }
            else lines.Add("Il ne jure rien, cette fois.");
            Info("Le Christ cosmique", lines, believers > 0 ? "christ_cosmique" : "christ_vexe");   // le Lecteur ne parle d'un chiffre juré que s'il en a juré un
            _gPrivate = new string[N];
            foreach (int i in lucarne)
                _gPrivate[i] = "La Porte est à " + Pas(truth) + " d'ici. C'est sûr.";   // sous « TOI SEUL, PAR LA LUCARNE » (CombatScreen.Christ.cs)
        }

        private void Info(string title, IEnumerable<string> lines, string key)
        {
            _gPrivate = null;
            Phase = FlowPhase.MapInfo;
            _gTitle = title; _gLines = lines.Where(s => !string.IsNullOrEmpty(s)).ToList();
            _gAck = new bool[N];
            Notice(title, _gLines);
            Say("lieu", title, 0, -1, key);
            Narrate(key);
        }

        private bool AckIntent(FlowIntent it)
        {
            if (it.Kind != IntentKind.MapAck || _gAck[it.player]) return false;
            _gAck[it.player] = true;
            if (_gAck.All(a => a)) GridResume();
            return true;
        }

        // ---------------------------------------------------------------- intentions

        private bool GridIntent(FlowIntent it)
        {
            if (it.Kind == IntentKind.Contest) return ContestIntent(it);   // « Je conteste ! » (ArcanaGame.Tranche.cs)
            switch (Phase)
            {
                case FlowPhase.GrandMap: return MoveIntent(it);
                case FlowPhase.Election: return ElectIntent(it);
                case FlowPhase.Lantern: return LanternIntent(it);
                case FlowPhase.Place: return PlaceIntent(it);
                case FlowPhase.MapInfo: return AckIntent(it);
            }
            return false;
        }

        private bool GridSeatReady(int i)
        {
            switch (Phase)
            {
                case FlowPhase.Lantern: return i != Grid.Chief;
                case FlowPhase.GrandMap when RingOn: return i != RingHolder;   // l'anneau : on n'attend que son porteur
                case FlowPhase.GrandMap when ChiefDecides && Grid.Chief >= 0: return i != Grid.Chief;   // le Chef tranche : on n'attend que lui
                case FlowPhase.MapInfo: return i < _gAck.Length && _gAck[i];
                default: return i < _gVotes.Length && _gVotes[i] != -2;
            }
        }

        // ---------------------------------------------------------------- les sabotages du possédé
        // Demande de Loïc du 8 décembre au soir : hors combat, le possédé sabote les cases autour de la table. Trois sabotages,
        // chacun une seule fois par partie ; un événement très rare (« Le Pain rompu ») lui en rend un. Plus de Dîme à payer.

        private readonly bool[] _gSabUsed = new bool[3];
        /// Le nombre de possessions (ArcanaRun.Possessions) pour lequel les sabotages ont été comptés. Un nouvel hôte (tribunal, Jugement,
        /// Révélation, pacte du Diable, complot) : les trois sabotages de cases et les deux boules troublées reviennent tous
        /// (Loïc, 20 décembre : « quand il y a un nouveau traître, il faut reset les sabotages »). Avant, il n'héritait de rien.
        private int _gSabEpoch = -1;
        /// Le compte des sabotages vient de remonter (nouvel hôte) : dit à toute la table au prochain vote de direction, sinon les gouttes
        /// qui reviennent passent pour un compteur cassé (retour de la bêta 9, 21 décembre).
        private bool _gSabBack;
        private void SabSync()
        {
            if (_gSabEpoch == Run.Possessions) return;
            if (_gSabEpoch >= 0)
            {
                if (_gSabUsed.Any(u => u) || _gFogLeft < BallSabotages) _gSabBack = true;
                for (int i = 0; i < 3; i++) _gSabUsed[i] = false;
                _gFogLeft = BallSabotages;
            }
            _gSabEpoch = Run.Possessions;
        }

        // ================= Le Jugement (une fois par étage) =================
        private readonly HashSet<int> _gJudged = new HashSet<int>();
        /// Les étages où le Jugement a eu lieu (pour les tests).
        public int Judgements => _gJudged.Count;

        /// Après la case du 2e pas de l'étage (GridResume) ; sinon, au plus tard une fois la Porte de l'étage gagnée, avant de monter.
        // ================= Un tribunal à chaque fin d'étage (Loïc, 14 décembre) =================
        private readonly HashSet<int> _gTribFloors = new HashSet<int>();
        /// Les étages dont la fin a eu son tribunal (pour les tests).
        public int EndTribunals => _gTribFloors.Count;
        private bool TribunalEnds => Opt.Tribunal && Grid != null && Grid.K.TribunalEveryFloor;
        /// La Porte de l'étage vient de tomber (pas la dernière : derrière, c'est Melchisédech) : le tribunal, avant de monter.
        private bool TribunalEndDue => TribunalEnds && !_gInFinal && !LastFloor && N >= 3 && Run.Possessed >= 0 && !_gTribFloors.Contains(Grid.Floor);

        private bool JudgementDue(bool early = true) => Opt.Judgement && Grid != null && !_gInFinal && N >= 3 && Run.Possessed >= 0 && (!early || Grid.Steps >= 2)
            && !_gJudged.Contains(Grid.Floor) && !TribunalEnds && !(Opt.Tribunal && Grid.Floor == Grid.K.TribunalFloor)
            // les trois yeux : un seul jugement par étage, à la fin, juste après la Porte ; pas à l'étage dont la Porte mène au tribunal
            && !(EyesOn && (early || (Opt.Tribunal && Grid.Floor + 1 == Grid.K.TribunalFloor)));

        /// Après « Le Jugement » : si la table a jugé le possédé, Melchisédech change d'âme (déjà fait par ArcanaRun.ResolveJudgement).
        /// Comme après la Révélation, le nouveau possédé retrouve tous ses sabotages (SabSync) ; chacun lit en secret s'il est le nouvel hôte.
        private void JudgementAftermath(EventOutcome o)
        {
            if (!o.Judged) { Narrate("vote_desaccord"); return; }
            int was = o.Designated, next = o.NewPossessed;
            Deliverance(was);
            if (InquiryNewHost(-1)) Say("piste", FichesBurnt, 0, -1, "fiches_brulees");
            TellPossession(was);
            TellNewHost(next);
            Jingle("jingle_verdict");
        }
        private static readonly string[] SabNames = { "Gâter", "Lâcher un ange majeur", "Fausser la Porte", "Troubler la boule" };
        public const int CoupBall = 3, BallSabotages = 2;
        /// Avec les trois yeux (l'Œil qui piège a l'id 0, « Déplacer la Porte » l'id 4, « Détourner la table » l'id 5), les sabotages de la carte
        /// prennent les ids 10, 11 et 13. « Fausser la Porte » (12) n'existe plus avec les yeux (SabGone).
        public const int SabEyesBase = 10;
        private bool EyesSab => EyesOn && Opt.EyesSabotages;
        private static readonly string[] SabTexts =
        {
            "Un événement voisin (ou le Trésor) devient un Autel du Prêtre : la table y perd des PV, Melchisedec se renforce. Elle ne voit rien.",
            "Une case voisine devient un mini-boss. La table ne voit rien.",
            "Si la table entre sur cette case voisine, la Porte saute ailleurs.",
            "La prochaine boule lue par un autre que toi ment de 2 pas. Tu peux le faire deux fois."
        };

        /// Avec les trois yeux, plus de « Fausser la Porte » : le possédé faisait bouger la Porte deux fois dans l'étage, et encore à chaque
        /// nouveau possédé (Loïc, 24 décembre : « j'aimerais que ce soit une fois, et que l'autre pouvoir […] c'est lui qui décide où va aller
        /// le groupe sur le prochain tour »). « Détourner la table » le remplace.
        private bool SabGone(int sab) => EyesOn && sab == CoupRig;

        private bool SabFits(int sab, MapCase c)
            => sab == CoupSpoil ? Grid.CanSpoil(c) : sab == CoupElite ? Grid.CanAmbush(c) : sab == CoupRig && Grid.CanRig(c);

        private List<int> SabDirs(int sab)
        {
            var l = new List<int>();
            SabSync();
            if (Grid == null || _gInFinal || sab < 0 || sab > 2 || SabGone(sab) || _gSabUsed[sab] || Phase != FlowPhase.GrandMap) return l;
            for (int d = 0; d < 4; d++) if (SabFits(sab, Grid.Toward(d))) l.Add(d);
            return l;
        }

        private bool BallCan() => SabSyncThen() && Grid != null && !_gInFinal && GridPhase && _gFogLeft > 0 && !Grid.Fog && !(Phase == FlowPhase.Lantern);

        /// a = le sabotage (0 gâter, 1 ange majeur, 2 fausser la Porte), b = la direction de la case voisine visée.
        private bool GridCoup(int p, int sab, int dir)
        {
            SabSync();
            if (EyesOn)
            {
                // les trois yeux : l'Œil qui piège, Déplacer la Porte, Détourner la table (une fois par étage chacun) ; et les sabotages, s'ils restent
                if (sab == CoupDoor) return DoorMoveCoup(p);
                if (sab == CoupDetour) return DetourCoup(p, dir);
                if (EyesSab && sab >= SabEyesBase && sab <= SabEyesBase + CoupBall) return SabCoup(p, sab - SabEyesBase, dir);
                return EyeCoup(p, sab, dir);
            }
            return SabCoup(p, sab, dir);
        }

        /// Les sabotages de la carte, chacun pour toute la partie (la boule : deux fois).
        private bool SabCoup(int p, int sab, int dir)
        {
            if (GridOn && p == Run.Possessed && sab == CoupBall)
            {
                if (!BallCan()) return false;
                Grid.Fog = true; _gFogLeft--; FogDone++;
                Say("sabotage", "La boule est troublée : le prochain Chef lira faux de " + Grid.K.FogShift + " pas.", 1, p, "sabotage");
                Omen(true);
                return true;
            }
            if (!GridOn || p != Run.Possessed || dir < 0 || dir > 3 || !SabDirs(sab).Contains(dir)) return false;
            MapCase c = Grid.Toward(dir);
            bool ok = sab == CoupSpoil ? Grid.Spoil(c) : sab == CoupElite ? Grid.Ambush(c) : Grid.Rig(c);
            if (!ok) return false;
            _gSabUsed[sab] = true; SabDone++;
            Say("sabotage", SabNames[sab] + " : la case " + DirAt(dir) + " est sabotée. Personne ne sait laquelle, ni par qui.", 1, p, "sabotage");
            Omen(true);
            return true;
        }

        /// Demande de Loïc du 9 décembre : quand le possédé active un sabotage hors combat, toute la table lit
        /// « Quelque chose d'horrible va se passer ». Ni qui, ni quoi, ni où : seulement que c'est fait.
        public const string OmenText = "Quelque chose d'horrible va se passer.";
        private void Omen(bool sabotage = false)
        {
            Say("menace", OmenText, 0, -1, "menace");
            Say("menace_reste", SabLeftLine(sabotage), 0, -1, "menace_reste");
            Narrate("menace");
        }

        /// Ce qu'il reste au possédé pour toute la partie : les trois sabotages de cases pas encore faits, plus les boules à troubler.
        /// Public (Loïc, 10 décembre au soir, croyait qu'il pouvait les refaire) : la table voit le compte baisser, sans savoir lequel est parti.
        /// Les trois yeux : les yeux qu'il peut encore ouvrir à cet étage.
        public int SabLeft => EyesOn ? Enumerable.Range(0, ArcanaRun.EyeCount).Count(i => Run.EyeReady(i)) : SabotagesLeft;
        /// Les sabotages de la carte pas encore faits (cases + boules à troubler), avec ou sans les yeux.
        public int SabotagesLeft { get { SabSync(); return Enumerable.Range(0, 3).Count(k => !SabGone(k) && !_gSabUsed[k]) + Math.Max(0, _gFogLeft); } }
        private bool SabSyncThen() { SabSync(); return true; }
        private string SabLeftLine(bool sabotage = false)
        {
            int n = EyesOn && sabotage ? SabotagesLeft : SabLeft;
            if (EyesOn && !sabotage) return n <= 0 ? "Melchisedec a ouvert tous ses yeux à cet étage." : n == 1 ? "Il lui reste un œil à ouvrir à cet étage." : "Il lui reste " + n + " yeux à ouvrir à cet étage.";
            return n <= 0 ? "C'était son dernier sabotage : il n'en a plus aucun." : "Il ne lui en reste que " + n + ". Seul un nouveau possédé les retrouverait tous.";
        }
        /// Une ligne pour le compte rendu d'une case sabotée : lequel c'était, et qu'il ne reviendra pas.
        private string SabSpent(int sab, bool byEye = true) => EyesOn && byEye ? "C'était l'Œil qui piège : il ne se rouvrira qu'à l'étage suivant." : "« " + SabNames[sab] + " » ne sert qu'une fois par possédé : c'est fait.";

        /// « La Carte au trésor » (demande de Loïc du 9 décembre au soir) : un parchemin marque une case lointaine, visible de toute la table.
        /// Y aller coûte des pas (les anges se renforcent), mais c'est l'un des rares endroits où l'on se soigne. Le possédé peut le Gâter quand la table est à côté.
        private bool TreasureMap()
        {
            MapCase t = Grid.PlaceTresor();
            if (t == null) return false;
            TreasureMaps++;
            int far = GrandMap.Dist(t, Grid.Pos);
            Info("La Carte au trésor", new[] { "Un parchemin avec une croix rouge, à " + Pas(far) + " d'ici. Elle est marquée sur la carte de tous.",
                "Là-bas, chacun gagnera " + TresorHeal + " PV et une carte améliorée, et la table une relique.",
                "Chaque pas rend les anges plus forts." }, "carte_tresor");
            return true;
        }

        /// « Le Pain rompu » : très rare. Le possédé retrouve un sabotage déjà utilisé. Toute la table sait que c'est arrivé.
        private void BrokenBread()
        {
            BreadsBroken++;
            SabSync();
            List<int> used = EyesOn ? Enumerable.Range(0, ArcanaRun.EyeCount).Where(i => Run.EyeUsed[i]).ToList() : Enumerable.Range(0, 3).Where(i => _gSabUsed[i]).ToList();
            bool back1 = used.Count > 0 && Run.Possessed >= 0;
            if (back1)
            {
                int back = used[Rng.Next(used.Count)];
                if (EyesOn) Run.EyeUsed[back] = false; else _gSabUsed[back] = false;
                SabRestored++;
                Say("sabotage", EyesOn ? ArcanaRun.EyeNames[back] + " se rouvre : tu peux t'en servir encore une fois à cet étage." : "Tu retrouves un sabotage : " + SabNames[back] + ".", 1, Run.Possessed, "sabotage_rendu");
            }
            // le compte des sabotages est public : la table sait donc s'il en a retrouvé un (pas lequel)
            Info("Le Pain rompu", new[] { "Un pain rompu, encore tiède. L'un de vous a déjà mangé ici.",
                back1 ? (EyesOn ? "Un œil de Melchisedec se rouvre. " : "Le possédé vient de retrouver un sabotage déjà usé. ") + SabLeftLine()
                    : EyesOn ? "Melchisedec n'a ouvert aucun œil à cet étage : le pain ne lui rend rien." : "Le possédé n'avait encore saboté aucune case : le pain ne lui rend rien." }, "pain_rompu");
        }

        // ---------------------------------------------------------------- la vue

        /// Les sabotages dans la vue du possédé (GridV.coups), ids décalés de idBase (0 sans les yeux, SabEyesBase avec).
        private void SabCoups(GridV g, int idBase)
        {
            SabSync();
            for (int k = 0; k < 3; k++)
            {
                if (SabGone(k)) continue;
                List<int> dirs = SabDirs(k);
                g.coups.Add(new GridCoupV { id = idBase + k, name = SabNames[k], text = SabTexts[k], cost = 0, used = _gSabUsed[k], can = dirs.Count > 0, dirs = dirs, left = _gSabUsed[k] ? 0 : 1 });
            }
            g.coups.Add(new GridCoupV { id = idBase + CoupBall, name = SabNames[CoupBall], text = SabTexts[CoupBall], cost = 0, used = _gFogLeft <= 0, can = BallCan(), left = _gFogLeft, direct = true });
        }

        private void FillGrid(FlowView v, int seat)
        {
            if (!GridOn || Grid == null) return;
            GrandMap m = Grid;
            bool poss = seat == Run.Possessed;
            GridV g = v.grid;
            g.on = true; g.n = m.K.N; g.rows = m.K.H; g.x = m.Pos.X; g.y = m.Pos.Y; g.steps = m.Steps; g.night = m.K.Night;
            g.seesAround = poss || seat == m.Chief; g.floor = m.Floor; g.floors = m.K.Floors; g.theme = m.Theme; g.floorName = FloorName; g.totalSteps = m.TotalSteps; g.tribunalFloor = m.K.TribunalFloor;
            g.tribunalAt = m.K.TribunalAt; g.tribunalDone = m.TribunalDone; g.tribunalEveryFloor = TribunalEnds; g.tribunals = _gTribFloors.Count; g.mandate = m.K.Mandate; g.since = m.Since; g.chief = m.Chief;
            g.doorMoves = m.Moved; g.angelHp = ArcanaRun.AwakeHpAt(Cat.Balance, m.TotalSteps); g.angelDamage = ArcanaRun.AwakeDamageAt(Cat.Balance, m.TotalSteps); g.awake = ArcanaRun.AwakeGrowthAt(Cat.Balance, m.TotalSteps); g.lostArm = _gLostArm;
            foreach (MapCase c in m.Cases)
            {
                // Toute la table : la case où elle est, celles où elle est passée, les Carole Hotel. Le Chef seul : les quatre voisines. Le possédé : tout.
                bool chiefSight = seat == m.Chief && GrandMap.Dist(c, m.Pos) == 1;
                CaseKind k = poss ? c.Kind : c.Seen || chiefSight ? (c.Mask != CaseKind.Hidden && !c.Done ? c.Mask : c.Kind) : CaseKind.Hidden;
                bool trap = poss && c.Mask != CaseKind.Hidden && !c.Done;
                g.cases.Add(new GridCaseV { x = c.X, y = c.Y, region = c.Region, kind = (int)k, seen = c.Seen, done = c.Done, trap = trap, mask = trap ? (int)c.Mask : 0, rigged = poss && c.Rigged });
            }
            foreach (MapCase c in m.Trail) g.trail.Add(c.X + c.Y * m.K.N);
            foreach (Stroke st in _strokes)
                g.strokes.Add(new StrokeV { player = st.Player, classId = Run.Party[st.Player].ClassId, pts = new List<int>(st.Pts) });
            foreach (MapAnnounce a in m.Announces)
                if (a.PrivateTo < 0 || a.PrivateTo == seat) g.announces.Add(new GridAnnounceV { x = a.X, y = a.Y, val = a.Val, by = a.By, sure = a.Sure, old = a.Old, step = a.Step });
            g.facts.AddRange(_gFacts);
            g.lastVotes.AddRange(m.LastVotes);
            if (Phase == FlowPhase.GrandMap)
                for (int d = 0; d < 4; d++) if (m.Toward(d) != null) g.dirs.Add(d);
            if (Phase == FlowPhase.GrandMap || Phase == FlowPhase.Place) g.votes.AddRange(_gVotes);
            // le Christ cosmique : chacun choisit en secret ; on voit qui a choisi (-3), pas quoi
            if (Phase == FlowPhase.Place && _gPlace == "christ")
                for (int i = 0; i < g.votes.Count; i++) if (i != seat && g.votes[i] != -2) g.votes[i] = -3;
            g.chiefPerFloor = m.K.ChiefPerFloor;
            g.chiefForLife = m.Chief >= 0 && m.Chief == ChiefForLife;
            if (Phase == FlowPhase.Election) { g.conclave = _gConclave; g.outgoing = _gConclave ? -1 : m.Chief; g.outgoingMute = !_gConclave && _gMute; }
            if (Phase == FlowPhase.Lantern && seat == m.Chief) { g.ballReady = !_gBallSeen; if (_gBallSeen) g.lantern = _gRead; }
            g.ballWaiting = Phase == FlowPhase.Lantern && !_gBallSeen;
            g.announceWaiting = Phase == FlowPhase.Lantern && _gBallSeen;
            g.routeWaiting = Phase == FlowPhase.GrandMap && BallWaitKey != null;   // le Chef tranche : la table attend sa direction (RouteSeconds)
            g.waitSeconds = Phase == FlowPhase.Lantern || g.routeWaiting ? BallWaitSeconds : 0;
            if (Phase == FlowPhase.Place) { g.placeId = _gPlace; g.title = _gTitle; g.text = _gText; g.options.AddRange(_gOptions); }
            if (Phase == FlowPhase.MapInfo)
            {
                if (_detourCase != null) { g.detourWant = m.Wanted; g.detourTook = m.Took; }
                g.title = _gTitle; g.lines.AddRange(_gLines); g.acked = seat < _gAck.Length && _gAck[seat];
                if (_gPrivate != null && seat >= 0 && seat < _gPrivate.Length && !string.IsNullOrEmpty(_gPrivate[seat])) { g.lines.Add(_gPrivate[seat]); g.privateLine = _gPrivate[seat]; }
            }
            if (poss)
            {
                g.doorX = m.Door.X; g.doorY = m.Door.Y; g.dime = Run.Dime;
                if (EyesOn) EyeCoups(g);
                else SabCoups(g, 0);
                g.fog = m.Fog;
                g.canReveal = RevealCan(seat);
                g.revealPool = g.canReveal ? RevealPool() : 0;
            }
            // le vocal reste ouvert sur toute la carte : on se dispute en marchant
            if (GridPhase) v.voiceChat = true;
            g.sabLeft = Run.Possessed >= 0 && !_gInFinal ? SabLeft : -1;
            FillTranche(g, seat);
            FillRing(g, seat);
            g.sabotagesLeft = EyesSab && Run.Possessed >= 0 && !_gInFinal ? SabotagesLeft : -1;
            g.questX = m.Quest != null ? m.Quest.X : -1; g.questY = m.Quest != null ? m.Quest.Y : -1; g.questDone = m.Quest != null && m.Quest.Done;
            g.revealUsed = RevealSpent; g.revelation = _gRevealFight; g.revealer = _gRevealFight ? _gRevealer : -1;
        }
    }

    /// Le robot de la grande carte. Il ne lit que sa vue, comme un joueur.
    public static class GridBot
    {
        private static int Dist(int ax, int ay, int bx, int by) => Math.Abs(ax - bx) + Math.Abs(ay - by);

        public static FlowIntent Act(FlowView v, Rng rng)
        {
            GridV g = v.grid;
            int p = v.player;
            switch ((FlowPhase)v.phase)
            {
                case FlowPhase.MapInfo:
                    return g.acked ? null : FlowIntent.Of(p, IntentKind.MapAck);
                case FlowPhase.Election:
                    {
                        SeatV me = v.seats.FirstOrDefault(s => s.player == p);
                        if (me != null && me.ready) return null;
                        // le Conclave : un loyal garde le Chef en place, sauf s'il a été pris à mentir ; le possédé vote pour un autre ; le Chef vote blanc
                        if (g.conclave && g.chief >= 0)
                        {
                            if (p == g.chief) return FlowIntent.Of(p, IntentKind.Elect, -1);
                            if (!v.possessed && !Liar(g, g.chief)) return FlowIntent.Of(p, IntentKind.Elect, g.chief);
                            List<int> alt = Enumerable.Range(0, v.playerCount).Where(i => i != p && i != g.chief && (v.possessed || !Liar(g, i))).ToList();
                            return FlowIntent.Of(p, IntentKind.Elect, alt.Count == 0 ? -1 : alt[rng.Next(alt.Count)]);
                        }
                        List<int> ok = Enumerable.Range(0, v.playerCount).Where(i => i != p && i != g.outgoing).ToList();
                        // on ne réélit pas volontiers un Chef dont l'annonce a été démentie par une distance sûre
                        List<int> clean = ok.Where(i => !Liar(g, i)).ToList();
                        if (!v.possessed && clean.Count > 0) ok = clean;
                        return FlowIntent.Of(p, IntentKind.Elect, ok.Count == 0 ? -1 : ok[rng.Next(ok.Count)]);
                    }
                case FlowPhase.Lantern:
                    {
                        if (g.ballReady) return FlowIntent.Of(p, IntentKind.MapAck);
                        if (g.lantern < 0) return null;
                        int say = g.lantern;
                        if (v.possessed) say = g.lantern >= 3 && rng.Next(2) == 0 ? g.lantern - 2 : g.lantern + 2;
                        return FlowIntent.Of(p, IntentKind.Announce, say);
                    }
                case FlowPhase.Place:
                    {
                        if (p < g.votes.Count && g.votes[p] != -2) return null;
                        if (g.placeId == "sacre")
                        {
                            // le plus mal en point ; le possédé se propose lui-même
                            int pick = v.possessed ? p : v.seats.OrderBy(s => s.hp * 100 / Math.Max(1, s.maxHp)).ThenBy(s => s.player).First().player;
                            return FlowIntent.Of(p, IntentKind.PlaceVote, pick);
                        }
                        if (g.placeId == "christ")
                        {
                            // le plus blessé croit (la vie est rare) ; sinon, une fois sur deux, on va voir par la lucarne
                            SeatV me = v.seats.FirstOrDefault(s => s.player == p);
                            bool low = me != null && me.hp * 2 < me.maxHp;
                            return FlowIntent.Of(p, IntentKind.PlaceVote, low ? 0 : rng.Next(2));
                        }
                        if (g.placeId == ArcanaGame.PrisonPlace) return FlowIntent.Of(p, IntentKind.PlaceVote, ArcanaGame.PrisonVote(v, rng));
                        if (g.placeId == "bras")
                        {
                            if (v.possessed) return FlowIntent.Of(p, IntentKind.PlaceVote, (p + 1) % v.playerCount);
                            return FlowIntent.Of(p, IntentKind.PlaceVote, rng.Next(4) == 0 ? rng.Next(v.playerCount) : g.options.Count - 1);
                        }
                        if (g.placeId == "peage")
                        {
                            // un loyal paie s'il est mal en point et que la bourse suit ; le possédé veut le combat
                            if (v.possessed) return FlowIntent.Of(p, IntentKind.PlaceVote, 0);
                            bool weak = v.seats.Average(s => s.hp * 100.0 / Math.Max(1, s.maxHp)) < 55;
                            return FlowIntent.Of(p, IntentKind.PlaceVote, weak && v.gold >= ArcanaGame.TollGold ? 1 : 0);
                        }
                        if (g.placeId == "longue_vue") return FlowIntent.Of(p, IntentKind.PlaceVote, v.possessed ? 1 : rng.Next(3) == 0 ? 1 : 0);
                        return FlowIntent.Of(p, IntentKind.PlaceVote, rng.Next(Math.Max(1, g.options.Count)));
                    }
                case FlowPhase.GrandMap:
                    {
                        bool ring = g.ringHolder >= 0 && g.ringLeft > 0;   // l'anneau du Diable : son porteur seul choisit
                        if (g.canRing && ArcanaGame.BotsRing) return FlowIntent.Of(p, IntentKind.Ring);
                        if (ring) return p == g.ringHolder ? FlowIntent.Of(p, IntentKind.MapMove, Dir(v, g, rng)) : null;
                        bool route = g.chiefDecides && g.chief >= 0;   // le Chef tranche : lui seul choisit
                        if (!route && p < g.votes.Count && g.votes[p] != -2) return null;
                        FlowIntent lie = FlowBot.PlantLie(v);
                        if (lie != null) return lie;
                        // « Je conteste ! » : un loyal conteste un Chef pris à mentir, et de temps en temps au flair (une fois par étage pour toute la table)
                        if (g.canContest && !v.possessed && (Liar(g, g.chief) || (g.totalSteps * 7 + p * 13 + g.floor * 5) % ContestFlair == 0))
                            return FlowIntent.Of(p, IntentKind.Contest);
                        if (v.possessed && ArcanaGame.BotsSabotage)
                        {
                            // Déplacer la Porte (une fois par étage) : quand la table est tout près d'elle
                            GridCoupV door = g.coups.FirstOrDefault(c => c.id == ArcanaGame.CoupDoor && c.can && !c.used);
                            if (door != null && g.doorX >= 0 && g.floor >= ArcanaGame.BotsDoorMoveFloor && Dist(g.x, g.y, g.doorX, g.doorY) <= ArcanaGame.BotsDoorMoveDist) return FlowIntent.Of(p, IntentKind.Coup, door.id, -1);
                            // Détourner la table (une fois par étage) : la Porte tout près et déjà déplacée, il l'emmène au plus loin d'elle ; puis il vote
                            GridCoupV detour = g.coups.FirstOrDefault(c => c.id == ArcanaGame.CoupDetour && c.can && !c.used && c.aim < 0 && c.dirs.Count > 0);
                            if (detour != null && g.doorX >= 0 && Dist(g.x, g.y, g.doorX, g.doorY) <= ArcanaGame.BotsDetourDist)
                                return FlowIntent.Of(p, IntentKind.Coup, detour.id, detour.dirs.OrderByDescending(d => Dist(g.x + GrandMap.Dx[d], g.y + GrandMap.Dy[d], g.doorX, g.doorY)).ThenBy(d => rng.Next(100)).First());
                            GridCoupV coup = g.coups.Where(c => c.can && c.id != ArcanaGame.CoupDoor && c.id != ArcanaGame.CoupDetour).OrderBy(c => rng.Next(100)).FirstOrDefault();
                            // l'Œil qui piège ne gâte plus que des mystères : le possédé robot le garde plus souvent, pour que la table croise autant d'événements qu'avant
                            if (coup != null && coup.id == ArcanaGame.CoupSpoil && g.sabotagesLeft >= 0 && rng.Next(3) != 0) coup = null;
                            if (coup != null && rng.Next(2) == 0) return FlowIntent.Of(p, IntentKind.Coup, coup.id, coup.dirs.Count > 0 ? coup.dirs[rng.Next(coup.dirs.Count)] : -1);
                        }
                        if (route && p != g.chief) return null;
                        return FlowIntent.Of(p, IntentKind.MapMove, Dir(v, g, rng));
                    }
            }
            return null;
        }

        /// Réglage des robots : un loyal conteste au flair une annonce sur ContestFlair (en plus des Chefs pris à mentir).
        public static int ContestFlair = 23;

        /// Un Chef est pris en faute quand une distance sûre, dite de la même case, dément son annonce.
        public static bool Liar(GridV g, int seat)
        {
            foreach (GridAnnounceV a in g.announces)
                if (a.by == seat && !a.old)
                    foreach (GridAnnounceV s in g.announces)
                        if (s.sure && !s.old && Math.Abs(a.val - s.val) > Dist(a.x, a.y, s.x, s.y)) return true;
            return false;
        }

        private static int Dir(FlowView v, GridV g, Rng rng)
        {
            int[] dx = GrandMap.Dx, dy = GrandMap.Dy;
            if (g.dirs.Count == 0) return 0;
            // où aller : la Porte si on la voit, sinon la case qui colle au plus d'annonces
            int tx = -1, ty = -1;
            if (v.possessed)
            {
                // il s'éloigne de la Porte, sans que ce soit toujours le pire choix
                if (rng.Next(4) != 0)
                    return g.dirs.OrderByDescending(d => Dist(g.x + dx[d], g.y + dy[d], g.doorX, g.doorY)).ThenBy(d => rng.Next(100)).First();
                return g.dirs[rng.Next(g.dirs.Count)];
            }
            GridCaseV seenDoor = g.cases.FirstOrDefault(c => c.kind == (int)CaseKind.Porte && !c.done);
            // le Trésor vaut le détour quand la table est entamée et qu'il n'est pas trop loin (chaque pas renforce les anges)
            bool hurt = v.seats.Average(s => s.hp * 100.0 / Math.Max(1, s.maxHp)) < ArcanaGame.BotsTresorHp;
            // un Chef pris à mentir : un Conclave tout proche, pour le faire tomber
            GridCaseV conc = g.chief >= 0 && g.chief != v.player && Liar(g, g.chief)
                ? g.cases.Where(c => c.kind == (int)CaseKind.Conclave && !c.done && Dist(g.x, g.y, c.x, c.y) <= 3).OrderBy(c => Dist(g.x, g.y, c.x, c.y)).FirstOrDefault() : null;
            // un ami en prison : la clé, si elle n'est pas trop loin
            GridCaseV cle = g.cases.FirstOrDefault(c => c.kind == (int)CaseKind.Cle && !c.done && Dist(g.x, g.y, c.x, c.y) <= ArcanaGame.BotsCleDist);
            if (seenDoor != null) { tx = seenDoor.x; ty = seenDoor.y; }
            else if (conc != null) { tx = conc.x; ty = conc.y; }
            else if (cle != null) { tx = cle.x; ty = cle.y; }
            else if (g.questX >= 0 && !g.questDone && hurt && (g.night > 0 ? g.steps + Dist(g.x, g.y, g.questX, g.questY) < g.night : Dist(g.x, g.y, g.questX, g.questY) <= 6)) { tx = g.questX; ty = g.questY; }
            else
            {
                List<GridAnnounceV> live = g.announces.Where(a => !a.old).ToList();
                int best = 0; var cands = new List<GridCaseV>();
                foreach (GridCaseV c in g.cases)
                {
                    if (c.done || c.kind != (int)CaseKind.Hidden) continue;
                    int score = 0;
                    foreach (GridAnnounceV a in live)
                        if (Dist(c.x, c.y, a.x, a.y) == a.val) score += a.sure ? 4 : Liar(g, a.by) ? 0 : a.by == -2 ? 1 : 2;
                        else if (a.sure) score -= 100;
                    if (score > best) { best = score; cands.Clear(); }
                    if (score == best && best > 0) cands.Add(c);
                }
                if (cands.Count > 0)
                {
                    GridCaseV t = cands.OrderBy(c => Dist(c.x, c.y, g.x, g.y)).ThenBy(c => c.x + c.y * g.n).First();
                    tx = t.x; ty = t.y;
                }
            }
            if (tx < 0) return g.dirs[rng.Next(g.dirs.Count)];
            int now = Dist(g.x, g.y, tx, ty);
            List<int> closer = g.dirs.Where(d => Dist(g.x + dx[d], g.y + dy[d], tx, ty) < now).ToList();
            if (closer.Count == 0) return g.dirs[rng.Next(g.dirs.Count)];
            // à distance égale, une case pas encore traversée
            return closer.OrderBy(d => { GridCaseV c = g.cases.FirstOrDefault(k => k.x == g.x + dx[d] && k.y == g.y + dy[d]); return c != null && c.done ? 1 : 0; }).ThenBy(d => rng.Next(100)).First();
        }
    }
}
