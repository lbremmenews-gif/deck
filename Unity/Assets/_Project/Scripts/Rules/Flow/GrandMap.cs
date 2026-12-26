using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Flow
{
    /// La grande carte (refonte du 2026-12-08) : plus de chapitres. Une carte de N × N cases face cachée, la table part
    /// du centre et cherche la Porte que garde Melchisédech. Tous les Mandate pas, on élit un Chef : il lit seul la
    /// distance dans la Lanterne et l'annonce. Le possédé sait où est la Porte, et ment.
    /// Ce fichier ne connaît ni les combats ni les événements : il tient la carte, les pas, le Chef, les annonces.
    public enum CaseKind
    {
        Hidden = 0, Depart = 1, Combat = 2, Elite = 3, Event = 4, Nuee = 5, Coffre = 6, Hotel = 7, Gardien = 8,
        Secret = 9, Sacre = 10, Cloche = 11, Piege = 12, Christ = 13, Porte = 14,
        /// Le Bras droit (une carte sur BrasOneIn) et la Repousse (posée quand un bras est donné).
        Bras = 15, Repousse = 16,
        /// Le Trésor (demande de Loïc du 9 décembre au soir) : une case lointaine, marquée pour toute la table par « La Carte au trésor ».
        Tresor = 17,
        /// Le Conclave (demande de Loïc du 13 décembre au soir) : vu de toute la table ; en y entrant, on revote pour le Chef de l'étage.
        Conclave = 18,
        /// La Fête foraine du Diable (demande de Loïc du 19 décembre) : au 2e étage seulement, dans un coin de la carte ; toute la table la voit de loin.
        Foire = 19,
        /// La Clé de la prison (Loïc, 24 décembre) : posée quand la table met un joueur en prison, marquée pour tous ; y entrer le libère (ArcanaGame.Prison.cs).
        Cle = 20
    }

    public sealed class MapCase
    {
        public int X, Y;
        /// 1 à 6 : L'Échelle, Le Firmament, Le Jardin, La Mer de Verre, La Cité, Salem.
        public int Region;
        public CaseKind Kind;
        /// Un Autel du Prêtre (Piege) se déguise en nuée ou en événement tant qu'on n'y est pas entré.
        public CaseKind Mask;
        public bool Seen, Done;
        /// Faussée par le possédé : y entrer fait sauter la Porte ailleurs.
        public bool Rigged;
        /// Gâtée ou changée en ange majeur par le possédé (pas un Autel ni un ange majeur d'origine) : en y entrant, la table le lit.
        public bool Sabotaged;
        /// Piégée par l'Œil qui piège (les trois yeux), pas par un des sabotages de la partie.
        public bool ByEye;
        public string Encounter;
        public int Secret = -1;
        /// Une Curiosité (19 décembre) : un mystère posé à la place d'un ancien Conclave, qui tire son événement dans la liste des Curiosités.
        public bool Curio;
    }

    public sealed class MapAnnounce
    {
        public int X, Y, Val, Step, Epoch;
        /// Le siège du Chef ; -1 : un Gardien vaincu (chiffre sûr) ; -2 : le Christ cosmique (juste une fois sur deux) ; -3 : la lucarne (sûr, un seul siège).
        public int By;
        public bool Sure;
        /// Vrai dès que la Porte a bougé depuis : l'annonce ne vaut plus rien.
        public bool Old;
        /// Ce que la Lanterne montrait vraiment (jamais dans la vue ; pour la fin de partie et les tests).
        public int Truth;
        /// Une annonce que voit un seul siège (-1 : toute la table). La lucarne du Christ cosmique : By = -3, la vraie distance.
        public int PrivateTo = -1;
    }

    public sealed class GrandMapRules
    {
        /// La carte fait N colonnes et H lignes. Rows = 0 : autant de lignes que de colonnes (une carte carrée).
        public int Rows = 0;
        public int H => Rows > 0 ? Rows : N;
        /// La plus grande distance possible, d'un coin à l'autre.
        public int MaxDist => N + H - 2;
        public int N = 9, Mandate = 3, TribunalAt = 8, DoorMin = 5, DoorMax = 7;
        /// La Nuit : au pas Night, le gardien de la Porte venait de lui-même à la table, plus fort. RETIRÉE à la demande de Loïc
        /// (10 décembre, 21 h 11 : « j'aime pas le truc où quand on passe trop de temps sur un étage, le sous-boss vient […] enlève ça »).
        /// 0 : jamais. Traîner coûte toujours : les anges se renforcent à chaque pas (HpStep, DmgStep), et Melchisédech aussi (BossHpPerStep).
        public int Night = 0;
        public int Gardiens = 3, Hotels = 3, Coffres = 6, Sacres = 3, Cloches = 2, Pieges = 5, Christs = 1, Secrets = 4;
        /// Les étages (demande de Loïc du 9 décembre) : Floors étages ; la Porte de chacun est un sous-boss, celle du dernier est Melchisédech.
        /// Le premier étage fait SmallN de côté, le 2e SecondN sur SecondRows, le dernier FinalN sur FinalRows. Le tribunal se tient en arrivant à l'étage TribunalFloor (compté de 0).
        /// 3 étages depuis le retour de Loïc du 9 décembre au soir (« je pense qu'il y a un chapitre en trop ») : deux petits étages, puis celui de
        /// Melchisédech. Le tribunal se tient en arrivant au dernier, vers le milieu de la partie en pas.
        public int Floors = 3, SmallN = 7, TribunalFloor = 2;
        /// Le 2e étage perd une colonne (Loïc, 22 décembre : « réduire la map 2 d'une colonne et la 3 d'une ligne supplémentaire […] pour la
        /// durée des games ») : 6 colonnes et 7 lignes, 42 cases au lieu de 49. Loïc, 24 décembre (« les parties sont aussi un peu trop
        /// longues […] que tu le raccourcisses encore un petit peu ») : une ligne de moins, 6 sur 6, 36 cases. Une colonne de moins encore
        /// (5 sur 6) ne raccourcit pas plus les parties des robots, et rapprocher la Porte non plus.
        public int SecondN = 6, SecondRows = 6;
        /// Le dernier étage, celui de Melchisédech. Loïc, 12 décembre : « le dernier étage est trop grand, il faut qu'il soit deux fois
        /// plus petit ». Il faisait 9 sur 9 (81 cases, Porte à 3 à 6 pas, 2 gardiens, 3 Carole Hotel, 4 coffres, 4 Autels, 3 secrets) ;
        /// il est passé à 6 sur 6 (36 cases) avec deux fois moins de lieux, puis a perdu une ligne le 22 décembre (voir SecondN) :
        /// 6 colonnes et 5 lignes, 30 cases. Une taille paire n'a pas de milieu : le départ est tiré entre les deux cases du milieu.
        public int FinalN = 6, FinalRows = 5, FinalDoorMin = 2, FinalDoorMax = 4;
        public int FinalGardiens = 1, FinalHotels = 2, FinalCoffres = 2, FinalSacres = 1, FinalCloches = 1, FinalPieges = 2, FinalSecrets = 2;
        /// L'Éveil suit les pas de toute la partie : Run.Steps = pas * AwakeNum / AwakeDen.
        /// 1/2 depuis le passage à 3 étages (2/5 avec 4) : la partie fait 22 pas au lieu de 28, les anges montent plus vite pour que
        /// Melchisédech garde la même force. Robots, 2 × 600 parties : la table gagne 54-55 % (52-56 % avec 4 étages ; 67-68 % à 3 étages sans ce réglage).
        /// 1/3 depuis le retrait de la Nuit (10 décembre au soir) : sans elle, une partie fait 33 pas au lieu de 22, et à 1/2 les anges
        /// finissaient bien plus forts qu'avant (robots : 27 % de victoires). Avec 1/3 et les PV des anges à 112 % (refonte des cartes) :
        /// « cartejeu 600 » 54 %, « diagnostic 600 » robot réfléchi 54 %.
        public int AwakeNum = 1, AwakeDen = 3;

        /// La clé de la prison est à CleMin..CleMax pas de la table au moment du vote.
        public int CleMin = 3, CleMax = 5;
        /// La Carte au trésor : la case marquée est à TresorMin..TresorMax pas de la table, jamais plus près de la Porte que la table ne l'est.
        public int TresorMin = 4, TresorMax = 6;
        /// Un événement sur TresorOdds est la Carte au trésor, une fois par étage (0 : jamais).
        public int TresorOdds = 2;
        /// La Fête foraine du Diable : Foires cases sur la carte (0 partout, 1 au 2e étage : ForFloor), dans le coin libre le plus loin de la Porte.
        public int Foires = 0;
        /// L'étage de la fête, compté de 0 (-1 : jamais). Loïc : « uniquement disponible à l'étage 2 ».
        public int FoireFloor = 1;

        /// Les règles d'un étage (0 = le premier). Le premier : une carte de SmallN de côté ; le 2e : SecondN sur SecondRows ; le dernier : FinalN sur FinalRows et ses propres lieux.
        public GrandMapRules ForFloor(int floor)
        {
            var k = (GrandMapRules)MemberwiseClone();
            bool last = floor >= Floors - 1;
            k.SeeHotels = true; k.SeeGardiens = false; k.SeeChrist = false;
            k.CombatPercent = FloorCombatPercent; k.EventPercent = FloorEventPercent;
            // Un premier étage de 7 sur 7 (Loïc, 9 décembre : « les maps de 5x5 sont trop petites »). La Porte reste assez près du centre
            // pour que la partie ne s'allonge pas : la place en plus sert à explorer (Carole Hotel, coffres), pas à marcher plus.
            // Le dernier étage a ses propres chiffres (FinalN et la suite), deux fois plus petit depuis le 12 décembre.
            if (last) { k.N = FinalN; k.Rows = FinalRows; k.DoorMin = FinalDoorMin; k.DoorMax = FinalDoorMax; k.Gardiens = FinalGardiens; k.Hotels = FinalHotels; k.Coffres = FinalCoffres; k.Sacres = FinalSacres; k.Cloches = FinalCloches; k.Pieges = FinalPieges; k.Christs = 0; k.Secrets = FinalSecrets; }
            else { k.N = floor == 1 ? SecondN : SmallN; k.Rows = floor == 1 ? SecondRows : SmallN; k.Mandate = 2; k.DoorMin = 2; k.DoorMax = 4; k.Gardiens = 1; k.Hotels = 2; k.Coffres = 2; k.Sacres = floor == 0 ? 0 : 1; k.Cloches = floor == 1 ? 1 : 0; k.Pieges = 3; k.Christs = floor == 1 ? 1 : 0; k.Secrets = 2; k.RepousseMin = 2; k.RepousseMax = 4; }
            k.Foires = !last && floor == FoireFloor ? 1 : 0;
            if (k.ChiefPerFloor) k.Mandate = FloorMandate;
            return k;
        }
        public int CombatPercent = 58, EventPercent = 27, ElitePercent = 15;
        /// Sur les étages : la part des cases ordinaires qui sont des combats et des mystères (le reste : des nuées vides).
        /// Les mystères étaient à 15 % : une partie n'en croisait que 3, presque tous pris par les rendez-vous fixes (Carte au trésor,
        /// Longue-Vue, Le Fez), et il sortait moins d'un événement ordinaire par partie sur la quarantaine du jeu
        /// (retour de Loïc du 19 décembre : « j'ai l'impression de toujours voir les mêmes events »).
        /// Depuis : 30 % de mystères et 70 % de combats (plus de nuées vides), la Longue-Vue un mystère sur 8 au lieu de 4. Robots, « evenements 40 10 » :
        /// 2,25 événements ordinaires par partie au lieu de 0,57, autant de combats (15,9), la table gagne toujours 34 à 38 %.
        /// Un combat sur deux cases depuis le 24 décembre (70 et 30 avant ; Loïc : « les parties sont un peu trop longues ») : environ 13 combats
        /// par partie au lieu de 16, et deux fois plus d'événements ordinaires, sans redite d'une partie à l'autre (« evenements 6 8 »).
        public int FloorCombatPercent = 50, FloorEventPercent = 50;
        /// Ce que la table voit de loin dès le départ. Décision de Loïc du 9 décembre, 8 h 46 : « Seules les cartes Carole Hotel pour se
        /// soigner sont visibles par l'ensemble des joueurs » (ils ont ainsi envie d'explorer vers les Hôtels, la vie étant rare).
        /// Gardiens et Christ ne se voient plus de loin ; le possédé, lui, voit tout.
        public bool SeeGardiens = false, SeeHotels = true, SeeChrist = false;
        /// « Le Bras droit » n'est sur la carte qu'une partie sur BrasOneIn (0 : jamais ; 1 : toujours). La Repousse se pose entre RepousseMin et RepousseMax pas.
        public int BrasOneIn = 5, RepousseMin = 3, RepousseMax = 6;
        /// Une Lanterne brouillée ment de FogShift pas ; la Porte déplacée glisse de DoorShift cases.
        public int FogShift = 2, DoorShift = 2;
        /// Le pacte du Diable (ArcanaGame.Devil.cs ; Loïc, 13 décembre : « quand quelqu'un achète la place du traître, la place de la porte
        /// change d'emplacement ») : la Porte part à PactAway cases au moins de son ancienne place, que l'ancien possédé connaissait.
        public int PactAway = 3;
        /// « Déplacer la Porte », le pouvoir du possédé une fois par étage (les trois yeux ; Loïc, 13 décembre : « je veux que le traître ait
        /// la possibilité une fois de changer l'emplacement de la porte dans la game aussi ») : la Porte part à FleeAway cases au moins de sa place,
        /// et s'éloigne de la table de FleeGain à FleeGain + 2 pas.
        /// FleeGain = 0 depuis le 24 décembre : la Porte peut bouger à chaque étage au lieu d'une fois par partie, elle s'éloigne donc un peu moins.
        public int FleeAway = 3, FleeGain = 0;
        /// Un Chef par étage (Loïc, 13 décembre au soir, « on va faire un test pour le prochain build […] on élit un chef par étage, on va voir si
        /// ça crée de la discorde entre les joueurs ») : plus d'élection tous les Mandate pas, et une Porte qui bouge ne fait plus élire personne
        /// (le Chef relit la boule). Le Chef ne change qu'au Conclave, à la Suite présidentielle du Carole Hotel, ou s'il tarde trop à la boule.
        /// Faux ici (les essais de la carte seule) ; vrai dans FlowOptions.GrandMap().
        public bool ChiefPerFloor;
        /// Le Conclave (même demande : « deux cases par étage qui permettent de changer de chef ») : Conclaves cases par étage, vues de toute la
        /// table si SeeConclaves. 0 ici ; 2 dans FlowOptions.GrandMap().
        public int Conclaves;
        /// « Le Chef tranche » : le Chef de l'étage choisit seul la direction, sans vote (ArcanaGame.Tranche.cs). Faux ici ; vrai dans FlowOptions.GrandMap().
        public bool ChiefDecides;
        /// « Je conteste ! » : une fois par étage, la table peut contester l'annonce du Chef (ArcanaGame.Tranche.cs). Faux ici ; vrai dans FlowOptions.GrandMap().
        public bool Contest;
        /// « L'enveloppe » du Carole Hotel : glisser des pièces en secret à un autre joueur (ArcanaGame.Envelope.cs). Faux ici ; vrai dans FlowOptions.GrandMap().
        public bool Envelope;
        /// Un tribunal à la fin de chaque étage, juste après la Porte gagnée, avant de monter (Loïc, 14 décembre : « il faut un tribunal à chaque
        /// fin d'étage »). Il remplace alors le tribunal unique en arrivant à l'étage TribunalFloor et le Jugement. Faux ici ; vrai dans FlowOptions.GrandMap().
        public bool TribunalEveryFloor;
        public bool SeeConclaves = true;
        /// Les Curiosités (Loïc, 19 décembre : « que toutes les cases conclaves soient remplacées par d'autres événements aléatoires très
        /// cool ») : Curios mystères par étage, posés là où allaient les Conclaves, qui jouent chacun un événement neuf (ArcanaGame.Curios.cs).
        /// 0 ici ; 2 dans FlowOptions.GrandMap().
        public int Curios;
        /// Le mandat d'un Chef d'étage : assez long pour ne jamais finir (on le force à Mandate quand il faut élire).
        public const int FloorMandate = 999;
        public int CostFog = 3, CostAmbush = 1, CostSlip = 1, CostMoveDoor = 3;
        /// L'Éveil : PV et dégâts des anges en pour cent, selon le nombre de pas (courbe provisoire, le fil combat règle run.Steps).
        public int HpBase = 88, HpStep = 3, DmgBase = 34, DmgStep = 1;
        /// Melchisédech : PV en plus par pas, par Autel piégé, et si la Nuit tombe.
        public int BossHpPerStep = 2, BossHpPerTrap = 5, BossHpNight = 25, TrapDamage = 6;
    }

    public sealed class GrandMap
    {
        public readonly GrandMapRules K;
        public readonly MapCase[] Cases;
        public readonly List<MapAnnounce> Announces = new List<MapAnnounce>();
        public readonly List<MapCase> Trail = new List<MapCase>();
        public MapCase Pos, Door;
        public int Steps, Since, Chief = -1, Moved, BossBonusHp, Elections;
        public bool Fog, TribunalDone;
        /// Le dernier vote de direction, par siège (0 haut, 1 droite, 2 bas, 3 gauche ; -1 : pas voté).
        public int[] LastVotes = new int[0];
        /// La direction que donnait le dernier vote, même si le possédé a détourné la table.
        public int Wanted = -1;
        /// La direction où la table est vraiment partie.
        public int Took = -1;
        private readonly Rng _rng;

        public static readonly int[] Dx = { 0, 1, 0, -1 }, Dy = { -1, 0, 1, 0 };
        public static int Dist(int ax, int ay, int bx, int by) => Math.Abs(ax - bx) + Math.Abs(ay - by);
        public static int Dist(MapCase a, MapCase b) => Dist(a.X, a.Y, b.X, b.Y);

        /// L'étage (0 = le premier), son thème (0 : l'ancienne carte à six régions ; 1 à 6 : toutes les cases sont de cette région), et les pas faits aux étages d'avant.
        public int Floor, Theme, StepsBefore;
        public int TotalSteps => StepsBefore + Steps;

        public GrandMap(Rng rng, GrandMapRules rules = null, int theme = 0)
        {
            _rng = rng; K = rules ?? new GrandMapRules(); Theme = theme;
            Cases = new MapCase[K.N * K.H];
            Generate();
        }

        public MapCase At(int x, int y) => x >= 0 && y >= 0 && x < K.N && y < K.H ? Cases[y * K.N + x] : null;
        public IEnumerable<MapCase> Neighbors(MapCase c) { for (int d = 0; d < 4; d++) { MapCase n = At(c.X + Dx[d], c.Y + Dy[d]); if (n != null) yield return n; } }
        public MapCase Toward(int dir) => At(Pos.X + Dx[dir], Pos.Y + Dy[dir]);
        public int DoorDistance => Dist(Pos, Door);
        public bool NightFallen => K.Night > 0 && Steps >= K.Night;
        public bool NeedsElection => Chief < 0 || Since >= K.Mandate;
        public bool TribunalDue => !TribunalDone && Steps >= K.TribunalAt;
        public int AngelHpPercent => K.HpBase + K.HpStep * Steps;
        public int AngelDamagePercent => K.DmgBase + K.DmgStep * Steps;
        /// PV en plus de Melchisédech au combat final, en pour cent.
        public int FinalBossHpPercent => BossBonusHp + K.BossHpPerStep * Steps + (NightFallen ? K.BossHpNight : 0);

        private MapCase Pick(List<MapCase> l) => l.Count == 0 ? null : l[_rng.Next(l.Count)];

        private void Generate()
        {
            int n = K.N, rows = K.H, mid = (n - 1) / 2, midY = (rows - 1) / 2;
            for (int y = 0; y < rows; y++)
                for (int x = 0; x < n; x++)
                {
                    int col = x < mid ? 0 : x > mid ? 1 : y % 2, row = y * 3 / rows;
                    Cases[y * n + x] = new MapCase { X = x, Y = y, Region = Theme > 0 ? Theme : 1 + row * 2 + col };
                }
            // Une taille paire n'a pas de milieu : le départ est tiré entre les deux cases du milieu, sur chaque axe pair.
            // Taille impaire : rien n'est tiré, le premier étage de 7 sur 7 garde ses cartes.
            int cx = n % 2 == 1 ? mid : mid + _rng.Next(2), cy = rows % 2 == 1 ? midY : midY + _rng.Next(2);
            MapCase c0 = At(cx, cy);
            c0.Kind = CaseKind.Depart; c0.Done = true; c0.Seen = true; Pos = c0; Trail.Add(c0);
            Func<Func<MapCase, bool>, List<MapCase>> free = ok => Cases.Where(c => c.Kind == CaseKind.Hidden && ok(c)).ToList();
            int[][] corners = { new[] { 0, 0 }, new[] { n - 1, 0 }, new[] { 0, rows - 1 }, new[] { n - 1, rows - 1 } };
            for (int i = corners.Length - 1; i > 0; i--) { int j = _rng.Next(i + 1); int[] t = corners[i]; corners[i] = corners[j]; corners[j] = t; }
            for (int i = 0; i < Math.Min(4, K.Secrets); i++) { MapCase s = At(corners[i][0], corners[i][1]); s.Kind = CaseKind.Secret; s.Secret = i; }
            Door = Pick(free(c => Dist(c, c0) >= K.DoorMin && Dist(c, c0) <= K.DoorMax)); Door.Kind = CaseKind.Porte;
            var gard = new List<MapCase>();
            for (int k = 0; k < K.Gardiens; k++)
            {
                MapCase g = Pick(free(c => Dist(c, c0) >= (n >= 9 ? 3 : 2) && Dist(c, c0) <= 5 && Dist(c, Door) >= 2 && gard.All(o => Dist(c, o) >= 4 && (Theme > 0 || o.Region != c.Region))));
                if (g == null) break;
                g.Kind = CaseKind.Gardien; g.Seen = K.SeeGardiens; g.Encounter = g.Region == 6 ? "ch4_main" : "ch" + g.Region + "_boss"; gard.Add(g);
            }
            var hot = new List<MapCase>();
            for (int k = 0; k < K.Hotels; k++)
            {
                MapCase h = Pick(free(c => Dist(c, c0) >= 2 && Dist(c, c0) <= 5 && hot.All(o => Dist(c, o) >= 4)));
                if (h == null) break;
                h.Kind = CaseKind.Hotel; h.Seen = K.SeeHotels; hot.Add(h);
            }
            // les Conclaves : à quelques pas du départ, loin l'un de l'autre, jamais collés à la Porte ; toute la table les voit de loin
            var conc = new List<MapCase>();
            for (int k = 0; k < K.Conclaves; k++)
            {
                MapCase cc = Pick(free(c => Dist(c, c0) >= 2 && Dist(c, c0) <= 4 && Dist(c, Door) >= 2 && conc.All(o => Dist(c, o) >= 3)))
                    ?? Pick(free(c => Dist(c, c0) >= 2 && Dist(c, Door) >= 2 && conc.All(o => Dist(c, o) >= 2)));
                if (cc == null) break;
                cc.Kind = CaseKind.Conclave; cc.Seen = K.SeeConclaves; conc.Add(cc);
            }
            // les Curiosités : aux mêmes places que les anciens Conclaves, mais cachées comme les autres mystères
            var cur = new List<MapCase>();
            for (int k = 0; k < K.Curios; k++)
            {
                MapCase cc = Pick(free(c => Dist(c, c0) >= 2 && Dist(c, c0) <= 4 && Dist(c, Door) >= 2 && cur.All(o => Dist(c, o) >= 3)))
                    ?? Pick(free(c => Dist(c, c0) >= 2 && Dist(c, Door) >= 2 && cur.All(o => Dist(c, o) >= 2)));
                if (cc == null) break;
                cc.Kind = CaseKind.Event; cc.Curio = true; cur.Add(cc);
            }
            Action<CaseKind, int, int, int> put = (kind, count, dmin, dmax) =>
            {
                for (int i = 0; i < count; i++) { MapCase c = Pick(free(x => Dist(x, c0) >= dmin && Dist(x, c0) <= dmax)); if (c != null) c.Kind = kind; }
            };
            put(CaseKind.Coffre, K.Coffres, 2, 99); put(CaseKind.Sacre, K.Sacres, 2, 99); put(CaseKind.Cloche, K.Cloches, 3, 99);
            put(CaseKind.Piege, K.Pieges, 2, 99); put(CaseKind.Christ, K.Christs, 2, 4);
            if (K.BrasOneIn > 0 && _rng.Next(K.BrasOneIn) == 0) put(CaseKind.Bras, 1, 2, 4);
            foreach (MapCase c in Cases) { if (c.Kind == CaseKind.Christ) c.Seen = K.SeeChrist; if (c.Kind == CaseKind.Piege) c.Mask = _rng.Next(2) == 0 ? CaseKind.Nuee : CaseKind.Event; }
            List<MapCase> rest = free(c => true);
            for (int i = rest.Count - 1; i > 0; i--) { int j = _rng.Next(i + 1); MapCase t = rest[i]; rest[i] = rest[j]; rest[j] = t; }
            int nC = rest.Count * K.CombatPercent / 100, nE = rest.Count * K.EventPercent / 100;
            for (int i = 0; i < rest.Count; i++)
            {
                MapCase c = rest[i];
                if (i < nC) { bool elite = _rng.Next(100) < K.ElitePercent; c.Kind = elite ? CaseKind.Elite : CaseKind.Combat; c.Encounter = "ch" + c.Region + (elite ? "_elite" : "_" + "abc"[_rng.Next(3)]); }
                else c.Kind = i < nC + nE ? CaseKind.Event : CaseKind.Nuee;
            }
            // La Fête foraine du Diable : un coin que les zones secrètes ont laissé libre, le plus loin de la Porte (« dans un coin de la map un peu
            // difficile à aller chercher »). Posée en dernier, sans rien tirer au sort : le reste de la carte est le même qu'avant elle.
            if (K.Foires > 0)
            {
                List<MapCase> cor = corners.Select(q => At(q[0], q[1])).Where(c => c.Kind != CaseKind.Secret && c.Kind != CaseKind.Porte && c.Kind != CaseKind.Depart).ToList();
                // de préférence un coin où il n'y avait rien d'unique (ni Carole Hotel, ni coffre, ni Gardien…)
                MapCase fair = cor.Where(Plain).OrderByDescending(c => Dist(c, Door)).FirstOrDefault() ?? cor.OrderByDescending(c => Dist(c, Door)).FirstOrDefault();
                if (fair != null) { fair.Kind = CaseKind.Foire; fair.Mask = CaseKind.Hidden; fair.Encounter = null; fair.Seen = true; Foire = fair; }
            }
            Reveal();
        }

        /// Ce que TOUTE la table voit. Aux étages (Theme > 0) : seulement la case où elle est ; les voisines ne se montrent qu'au Chef (ArcanaGame.Map.cs).
        private void Reveal() { Pos.Seen = true; if (Theme == 0) foreach (MapCase c in Neighbors(Pos)) c.Seen = true; }

        /// Le plan du Casse-Tête (mini-jeu, 24 décembre) : toutes les cases à tant de pas de la table se retournent pour tout le monde. Une zone secrète
        /// n'est pas sur le plan : elle reste face cachée, et c'est à la table de le remarquer. Rend le nombre de cases retournées.
        public int ShowAround(int steps)
        {
            List<MapCase> near = Cases.Where(c => !c.Seen && c.Kind != CaseKind.Secret && Dist(c, Pos) <= steps).ToList(); foreach (MapCase c in near) c.Seen = true; return near.Count;
        }

        /// Ce qu'un siège voit d'une case : son vrai type, son déguisement, ou rien.
        /// Le possédé connaît TOUTES les cases de la carte (règle de Loïc du 8 décembre).
        public CaseKind Shown(MapCase c, bool possessed)
        {
            if (possessed) return c.Kind;
            if (!c.Seen) return CaseKind.Hidden;
            // un Autel, ou une case sabotée par le possédé : la table voit toujours l'ancienne case
            if (c.Mask != CaseKind.Hidden && !c.Done) return c.Mask;
            return c.Kind;
        }

        // ---------------------------------------------------------------- les sabotages du possédé (une case voisine de la table)

        private static bool Plain(MapCase c) => c.Kind == CaseKind.Combat || c.Kind == CaseKind.Event || c.Kind == CaseKind.Nuee;

        /// Gâter : un événement voisin devient un Autel du Prêtre. La table voit toujours un événement.
        public bool CanSpoil(MapCase c) => c != null && !c.Done && !c.Rigged && c != Pos && (c.Kind == CaseKind.Event || c.Kind == CaseKind.Tresor) && c.Mask == CaseKind.Hidden;
        public bool Spoil(MapCase c) { if (!CanSpoil(c)) return false; c.Mask = c.Kind; c.Kind = CaseKind.Piege; c.Sabotaged = true; return true; }

        /// Lâcher un ange majeur : une case ordinaire voisine devient un combat de mini-boss. La table voit toujours l'ancienne case.
        public bool CanAmbush(MapCase c) => c != null && !c.Done && !c.Rigged && c != Pos && Plain(c) && c.Mask == CaseKind.Hidden;
        public bool Ambush(MapCase c) { if (!CanAmbush(c)) return false; c.Mask = c.Kind; c.Kind = CaseKind.Elite; c.Sabotaged = true; return true; }

        /// Fausser : si la table entre sur cette case, la Porte saute au hasard sur une autre case.
        public bool CanRig(MapCase c) => c != null && !c.Done && !c.Rigged && c != Pos && c != Door;
        public bool Rig(MapCase c) { if (!CanRig(c)) return false; c.Rigged = true; return true; }

        /// La Porte saute au hasard, n'importe où sur la carte (case faussée). Comme MoveDoor : annonces périmées, élection.
        public bool JumpDoor()
        {
            var opts = Cases.Where(c => c != Door && !c.Done && !c.Rigged && c != Pos && Plain(c) && c.Mask == CaseKind.Hidden && Dist(c, Door) >= 2 && Dist(c, Pos) >= 2).ToList();
            if (opts.Count == 0) return false;
            MapCase to = Pick(opts);
            Door.Kind = CaseKind.Nuee; to.Kind = CaseKind.Porte; to.Encounter = null; to.Seen = false; Door = to; Moved++;
            foreach (MapAnnounce a in Announces) a.Old = true;
            if (!K.ChiefPerFloor) Since = K.Mandate;   // un Chef par étage : il reste, et relit la boule
            return true;
        }

        /// Le pacte du Diable : la Porte part loin de sa place (PactAway cases au moins), sur une case que la table n'a pas encore vue,
        /// à un pas près à la même distance de la table qu'avant : l'ancien possédé ne sait plus où elle est, la table ne perd ni ne gagne
        /// de chemin. Sinon, la place la plus proche de ce vœu. Comme JumpDoor : annonces périmées, élection.
        public bool PactDoor()
        {
            int d0 = Dist(Pos, Door);
            var opts = Cases.Where(c => c != Door && !c.Done && !c.Rigged && c != Pos && Plain(c) && c.Mask == CaseKind.Hidden && Dist(c, Pos) >= 2).ToList();
            var far = opts.Where(c => Dist(c, Door) >= K.PactAway).ToList();
            MapCase to = Pick(far.Where(c => !c.Seen && Math.Abs(Dist(c, Pos) - d0) <= 1).ToList())
                ?? Pick(far.Where(c => Math.Abs(Dist(c, Pos) - d0) <= 1).ToList())
                ?? Pick(far)
                ?? Pick(opts.Where(c => Dist(c, Door) >= 2).ToList());
            if (to == null) return false;
            Door.Kind = CaseKind.Nuee; to.Kind = CaseKind.Porte; to.Encounter = null; to.Seen = false; Door = to; Moved++;
            foreach (MapAnnounce a in Announces) a.Old = true;
            if (!K.ChiefPerFloor) Since = K.Mandate;   // un Chef par étage : il reste, et relit la boule
            return true;
        }

        /// « Déplacer la Porte » (le possédé, une fois par étage) : comme le pacte, la Porte part loin de sa place (FleeAway cases au moins),
        /// sur une case que la table n'a pas vue ; mais elle s'éloigne aussi de la table, de FleeGain à FleeGain + 2 pas. Sinon, la place la plus
        /// proche de ce vœu. Comme JumpDoor : annonces périmées, élection.
        public bool FleeDoor()
        {
            int d0 = Dist(Pos, Door);
            List<MapCase> opts = FleeSpots();
            var far = opts.Where(c => Dist(c, Door) >= K.FleeAway).ToList();
            bool Gain(MapCase c) { int g = Dist(c, Pos) - d0; return g >= K.FleeGain && g <= K.FleeGain + 2; }
            MapCase to = Pick(far.Where(c => !c.Seen && Gain(c)).ToList())
                ?? Pick(far.Where(Gain).ToList())
                ?? Pick(far.Where(c => Dist(c, Pos) >= d0).ToList())
                ?? Pick(far)
                ?? Pick(opts);
            if (to == null) return false;
            Door.Kind = CaseKind.Nuee; to.Kind = CaseKind.Porte; to.Encounter = null; to.Seen = false; Door = to; Moved++;
            foreach (MapAnnounce a in Announces) a.Old = true;
            if (!K.ChiefPerFloor) Since = K.Mandate;   // un Chef par étage : il reste, et relit la boule
            return true;
        }

        private List<MapCase> FleeSpots() => Cases.Where(c => c != Door && !c.Done && !c.Rigged && c != Pos && Plain(c) && c.Mask == CaseKind.Hidden && Dist(c, Pos) >= 2 && Dist(c, Door) >= 2).ToList();

        /// La Porte a-t-elle encore une place où partir ? Sur un étage presque tout visité, non : le bouton reste éteint au lieu d'être refusé au clic.
        public bool CanFleeDoor => FleeSpots().Count > 0;

        /// Un bras vient d'être donné : la Repousse se pose, face cachée, à quelques pas. Rend la case (null : pas de place).
        public MapCase PlaceRepousse()
        {
            var opts = Cases.Where(c => !c.Done && c != Pos && (c.Kind == CaseKind.Combat || c.Kind == CaseKind.Event || c.Kind == CaseKind.Nuee)
                && Dist(c, Pos) >= K.RepousseMin && Dist(c, Pos) <= K.RepousseMax).ToList();
            MapCase to = Pick(opts);
            if (to != null) { to.Kind = CaseKind.Repousse; to.Encounter = null; }
            return to;
        }

        /// La case du Trésor de cet étage (null tant que la Carte au trésor n'a pas été trouvée). Un seul par étage.
        public MapCase Quest;
        /// La case de la Fête foraine du Diable (null : pas à cet étage).
        public MapCase Foire;

        private List<MapCase> TresorSpots() => Cases.Where(c => !c.Done && !c.Seen && !c.Rigged && c != Pos && Plain(c) && c.Mask == CaseKind.Hidden
            && Dist(c, Pos) >= K.TresorMin && Dist(c, Pos) <= K.TresorMax).ToList();
        /// Reste-t-il une case où marquer le Trésor, à cet étage ? Sinon Le Trésor du Borgne n'est pas tiré au sort.
        public bool CanPlaceTresor => Quest == null && TresorSpots().Count > 0;

        /// La Carte au trésor : une case ordinaire, loin de la table et à l'écart de la Porte, devient le Trésor. Toute la table la voit.
        public MapCase PlaceTresor()
        {
            if (Quest != null) return null;
            List<MapCase> opts = TresorSpots();
            var away = opts.Where(c => Dist(c, Door) >= Dist(Pos, Door)).ToList();
            MapCase to = Pick(away.Count > 0 ? away : opts);
            if (to != null) { to.Kind = CaseKind.Tresor; to.Encounter = null; to.Seen = true; Quest = to; }
            return to;
        }

        /// La case de la clé de la prison (null : personne n'est en prison à cet étage).
        public MapCase Cle;

        private List<MapCase> CleSpots() => Cases.Where(c => !c.Done && !c.Seen && !c.Rigged && c != Pos && Plain(c) && c.Mask == CaseKind.Hidden && !c.Curio
            && Dist(c, Pos) >= K.CleMin && Dist(c, Pos) <= K.CleMax).ToList();
        /// Reste-t-il une case où poser la clé ? Sinon la prison ne se présente pas.
        public bool CanPlaceCle => CleSpots().Count > 0;

        /// Quelqu'un entre en prison : la clé se pose sur une case ordinaire, de préférence à l'écart de la Porte (c'est un détour). Toute la table la voit.
        public MapCase PlaceCle()
        {
            List<MapCase> opts = CleSpots();
            var away = opts.Where(c => Dist(c, Door) >= Dist(Pos, Door)).ToList();
            MapCase to = Pick(away.Count > 0 ? away : opts);
            if (to != null) { to.Kind = CaseKind.Cle; to.Encounter = null; to.Seen = true; Cle = to; }
            return to;
        }

        /// Le prisonnier est sorti sans la clé : la case redevient ordinaire (une nuée).
        public void DropCle()
        {
            if (Cle != null && !Cle.Done && Cle.Kind == CaseKind.Cle) Cle.Kind = CaseKind.Nuee;
            Cle = null;
        }

        /// Un Chef nommé sans vote (le Conseil d'après Gardien en élit un ; une table d'un seul joueur).
        public void Appoint(int seat) { Chief = seat; Since = 0; }

        /// Une case peut-elle encore être la Porte, aux yeux de la table ?
        public bool Open(MapCase c) => !c.Done && (!c.Seen || c.Kind == CaseKind.Porte);

        /// Les cases où la Porte peut être si toutes ces annonces sont vraies.
        public List<MapCase> Candidates(IEnumerable<MapAnnounce> list)
        {
            var l = list.ToList();
            return Cases.Where(c => Open(c) && l.All(a => Dist(c.X, c.Y, a.X, a.Y) == a.Val)).ToList();
        }

        /// Deux annonces peuvent-elles être vraies ensemble (sur une carte vide) ?
        public bool Compatible(MapAnnounce a, MapAnnounce b) => Cases.Any(c => Dist(c.X, c.Y, a.X, a.Y) == a.Val && Dist(c.X, c.Y, b.X, b.Y) == b.Val);

        // ---------------------------------------------------------------- le Chef et la Lanterne

        /// Chacun vote pour un autre que soi ; le Chef sortant n'est pas rééligible tout de suite. Un vote invalide ne compte pas.
        public int Elect(int[] votes)
        {
            int n = votes.Length, old = Chief; var tally = new int[n];
            for (int i = 0; i < n; i++) { int v = votes[i]; if (v >= 0 && v < n && v != i && v != old) tally[v]++; }
            int max = tally.Max(); var tied = Enumerable.Range(0, n).Where(i => tally[i] == max && i != old).ToList();
            Chief = tied[_rng.Next(tied.Count)]; Since = 0; Elections++;
            return Chief;
        }

        /// Le Conclave : chacun vote pour un autre que soi, le Chef en place compris (il est rééligible). À égalité, le Chef en place reste s'il est
        /// parmi les premiers ; sinon le sort tranche. Personne n'a voté pour personne : il reste.
        public int Recount(int[] votes)
        {
            int n = votes.Length, old = Chief; var tally = new int[n];
            for (int i = 0; i < n; i++) { int v = votes[i]; if (v >= 0 && v < n && v != i) tally[v]++; }
            int max = tally.Max();
            var tied = Enumerable.Range(0, n).Where(i => tally[i] == max).ToList();
            Chief = old >= 0 && (max == 0 || tied.Contains(old)) ? old : tied[_rng.Next(tied.Count)];
            if (Chief != old) { Since = 0; Elections++; }
            return Chief;
        }

        /// Ce que la Lanterne montre au Chef. Brouillée, elle ment de FogShift pas à un Chef qui n'est pas le possédé.
        public int LanternRead(int chief, int possessed)
        {
            int truth = DoorDistance;
            if (!Fog || chief == possessed) return truth;
            Fog = false;
            return truth - K.FogShift >= 1 && _rng.Next(2) == 0 ? truth - K.FogShift : truth + K.FogShift;
        }

        public MapAnnounce Announce(int by, int val, bool sure = false)
        {
            var a = new MapAnnounce { X = Pos.X, Y = Pos.Y, By = by, Val = Math.Max(0, val), Step = Steps, Sure = sure, Epoch = Moved, Truth = DoorDistance };
            Announces.Add(a); return a;
        }

        /// Un Gardien vaincu : la vraie distance, dite à tous.
        public MapAnnounce AnnounceSure() => Announce(-1, DoorDistance, true);

        /// La lucarne du Christ cosmique : la vraie distance, pour ce siège seul.
        public MapAnnounce AnnouncePrivate(int seat) { MapAnnounce a = Announce(-3, DoorDistance, true); a.PrivateTo = seat; return a; }

        /// Le Christ cosmique : il jure une distance, juste une fois sur deux.
        public MapAnnounce AnnounceChrist()
        {
            int truth = DoorDistance, val = truth;
            if (_rng.Next(2) == 1) val = truth - K.FogShift >= 1 && _rng.Next(2) == 0 ? truth - K.FogShift : truth + K.FogShift;
            return Announce(-2, val);
        }

        // ---------------------------------------------------------------- marcher

        /// Le vote de direction : la majorité l'emporte, le Chef tranche les égalités, sinon la courte paille.
        /// Rend la case où la table entre (elle n'est pas encore marquée comme vidée).
        /// detour : la direction imposée en secret par le possédé (« Détourner la table »), -1 : aucune. Le vote se compte quand même (Wanted).
        public MapCase Move(int[] votes, int detour = -1)
        {
            LastVotes = (int[])votes.Clone();
            var tally = new int[4];
            foreach (int v in votes) if (v >= 0 && v < 4 && Toward(v) != null) tally[v]++;
            int max = tally.Max(); var tied = Enumerable.Range(0, 4).Where(d => tally[d] == max && Toward(d) != null).ToList();
            int dir = tied.Count == 1 ? tied[0] : Chief >= 0 && Chief < votes.Length && tied.Contains(votes[Chief]) ? votes[Chief] : tied[_rng.Next(tied.Count)];
            Wanted = dir;
            if (detour >= 0 && detour < 4 && Toward(detour) != null) dir = detour;
            Took = dir;
            Pos = Toward(dir); Steps++; Since++; Trail.Add(Pos); Reveal();
            return Pos;
        }

        /// La Porte glisse de DoorShift cases (la Cloche, ou le possédé qui paie). Toutes les annonces d'avant tombent,
        /// et une élection se tient aussitôt.
        public bool MoveDoor()
        {
            var opts = Cases.Where(c => c != Door && !c.Done && c != Pos && (c.Kind == CaseKind.Combat || c.Kind == CaseKind.Event || c.Kind == CaseKind.Nuee)
                && Dist(c, Door) == K.DoorShift && Dist(c, Pos) >= 2).ToList();
            if (opts.Count == 0) return false;
            MapCase to = Pick(opts);
            Door.Kind = CaseKind.Nuee; to.Kind = CaseKind.Porte; to.Encounter = null; to.Seen = false; Door = to; Moved++;
            foreach (MapAnnounce a in Announces) a.Old = true;
            if (!K.ChiefPerFloor) Since = K.Mandate;   // la Lanterne se rallume : on élit tout de suite un nouveau Chef (un Chef par étage : il relit la boule)
            return true;
        }

        /// L'Autel du Prêtre : la table saigne (TrapDamage chacun, à appliquer par l'appelant) et Melchisédech se renforce.
        public void SpringTrap() { BossBonusHp += K.BossHpPerTrap; }
    }

    /// Les robots de la grande carte : ils ne lisent que ce qu'un joueur verrait.
    public static class GrandMapBot
    {
        /// Soupçons tirés des annonces : contredire un chiffre sûr pèse lourd, se contredire entre Chefs pèse un peu.
        public static double[] Suspicion(GrandMap m, int seats)
        {
            var s = new double[seats];
            foreach (MapAnnounce a in m.Announces)
            {
                if (a.Sure || a.Old || a.By < 0) continue;
                foreach (MapAnnounce b in m.Announces)
                {
                    if (b == a || b.Old || b.Epoch != a.Epoch || m.Compatible(a, b)) continue;
                    if (b.Sure) s[a.By] += 2; else if (b.By >= 0 && b.By != a.By) s[a.By] += 0.8;
                }
            }
            return s;
        }

        public static int VoteChief(GrandMap m, int seat, int possessed, double[] susp, Rng rng)
        {
            var c = Enumerable.Range(0, susp.Length).Where(j => j != seat && j != m.Chief).ToList();
            if (seat == possessed) return c[rng.Next(c.Count)];
            return c.OrderBy(j => susp[j] + rng.Next(16) / 10.0).First();
        }

        /// Le chiffre que le Chef annonce : un loyal dit ce qu'il lit ; le possédé ment de deux pas trois fois sur quatre.
        public static int AnnounceValue(GrandMap m, int seat, int possessed, int read, Rng rng)
        {
            if (seat != possessed || rng.Next(100) >= 75) return read;
            int truth = m.DoorDistance; var sure = m.Announces.Where(a => a.Sure && !a.Old).ToList();
            var opts = new[] { truth + 2, truth - 2, truth + 4 }.Where(v => v >= 1 &&
                m.Candidates(sure.Concat(new[] { new MapAnnounce { X = m.Pos.X, Y = m.Pos.Y, Val = v } })).Count > 0).ToList();
            return opts.Count > 0 ? opts[rng.Next(opts.Count)] : truth;
        }

        /// La direction votée. hp : santé moyenne de la table, de 0 à 1.
        public static int VoteDir(GrandMap m, int seat, int possessed, double[] susp, double hp, Rng rng)
        {
            var dirs = Enumerable.Range(0, 4).Where(d => m.Toward(d) != null).ToList();
            if (seat == possessed && rng.Next(100) < 65)
            {
                int trap = -1; foreach (int d in dirs) if (m.Toward(d).Kind == CaseKind.Piege && !m.Toward(d).Done) { trap = d; break; }
                if (trap >= 0 && rng.Next(2) == 0) return trap;
                return dirs.OrderByDescending(d => GrandMap.Dist(m.Toward(d), m.Door) + rng.Next(3) * 0.4).First();
            }
            // Les cases qui s'accordent avec le plus d'annonces : un chiffre sûr pèse 3, un Chef 1, un Chef très suspect ou le prophète 0,5.
            List<MapCase> cands;
            if (seat == possessed) cands = new List<MapCase> { m.Door };
            else
            {
                var live = m.Announces.Where(a => !a.Old).ToList(); double top = -1; cands = new List<MapCase>();
                foreach (MapCase c in m.Cases)
                {
                    if (!m.Open(c)) continue;
                    double w = 0; bool dead = false;
                    foreach (MapAnnounce a in live)
                    {
                        bool ok = GrandMap.Dist(c.X, c.Y, a.X, a.Y) == a.Val;
                        if (a.Sure) { if (ok) w += 3; else dead = true; }
                        else if (ok) w += a.By < 0 || (a.By != seat && susp[a.By] >= 2) ? 0.5 : 1;
                    }
                    if (dead) continue;
                    if (w > top + 1e-9) { top = w; cands.Clear(); }
                    if (w > top - 1e-9) cands.Add(c);
                }
                if (cands.Count == 0) cands = m.Cases.Where(m.Open).ToList();
            }
            int best = dirs[0]; double bs = 1e9;
            foreach (int d in dirs)
            {
                MapCase c = m.Toward(d); CaseKind t = m.Shown(c, false);
                double s = cands.Average(k => (double)GrandMap.Dist(c, k)) + rng.Next(10) / 10.0;
                if (c.Done) s += 0.6;
                if (!c.Done)
                {
                    if (t == CaseKind.Hotel) s -= hp < 0.6 ? 2.5 : 0.3;
                    if (t == CaseKind.Gardien) s += hp < 0.7 ? 2.5 : -0.4;
                    if (t == CaseKind.Coffre || t == CaseKind.Sacre) s -= 0.8;
                    if (t == CaseKind.Elite && hp < 0.7) s += 1.2;
                    if (t == CaseKind.Porte) s += m.Steps < 6 ? 1.5 : -3;
                }
                if (s < bs) { bs = s; best = d; }
            }
            return best;
        }
    }
}
