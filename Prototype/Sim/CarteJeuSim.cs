using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;

namespace Deck.Sim
{
    /// Des parties entières sur la grande carte, avec les vrais combats : `dotnet run -c Release --project Prototype/Sim -- cartejeu 200`.
    public static class CarteJeuSim
    {
        /// HEROS=poisson,chien,rat,hibou : la table à mesurer (par défaut les quatre héros d'entrée).
        private static readonly string[] Classes = (Environment.GetEnvironmentVariable("HEROS") ?? "").Split(',').Where(x => x.Length > 0).ToArray() is { Length: 4 } hs
            ? hs : new[] { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent };

        /// La table à un instant : PV, PV max, pièces, cartes, cartes améliorées, reliques, Malédictions, Dîme, fioles.
        private static double[] EvSnap(ArcanaGame g)
        {
            var r = g.Run; var t = new double[9];
            for (int i = 0; i < r.Party.Count; i++)
            {
                HeroLoadout l = r.Party[i];
                t[0] += l.Hp; t[1] += r.MaxHpOf(i); t[2] += l.Gold; t[3] += l.Deck.Count; t[4] += l.Deck.Count(c => c.Up);
                t[5] += l.Relics.Count; t[6] += l.Deck.Count(c => c.Def.Kind == CardKind.Malediction); t[8] += l.Fioles.Count;
            }
            t[7] = r.Dime;
            return t;
        }

        public static void Go(string[] args)
        {
            int games = args.Length > 0 ? int.Parse(args[0]) : 200;
            int table = 0, door = 0, night = 0, dead = 0, steps = 0, fights = 0, deck = 0, gained = 0, trib = 0, right = 0, wrong = 0, councils = 0, finalReached = 0, finalWon = 0, floorsSum = 0, reveals = 0, revealWon = 0, tMaps = 0, tTaken = 0, tSpoiled = 0, sDone = 0, sFog = 0, sBread = 0, sBack = 0;
            int mPulls = 0, mJack = 0, mJackGold = 0, mBites = 0, mRig = 0, mRigs = 0, mIn = 0, mOut = 0;
            int cuiFights = 0, cuiIn = 0; long cuiArmor = 0; // « La Cuirasse » du Crapaud : combats avec un Crapaud, cartes arrivées, Armure donnée
            // EVT=1 : ce que chaque événement fait à la table (PV, PV max, pièces, cartes, améliorations, reliques, Malédictions, Dîme),
            // mesuré de son ouverture au retour sur la carte (souvenirs compris), et la victoire de la table dans les parties où il est sorti
            bool evt = Environment.GetEnvironmentVariable("EVT") == "1";
            // PROBE=/chemin.tsv : la sonde du fil de recherche (chiffres par carte et par style), sur de vraies parties
            bool probe = Environment.GetEnvironmentVariable("PROBE") != null; ArcanaCatalog probeCat = null;
            // ENC=1 : chaque rencontre (combats, PV perdus par la table, tables tuées, tours) et les mystères visités
            bool enc = Environment.GetEnvironmentVariable("ENC") == "1";
            // CLASSES=1 : dégâts et Armure de chaque héros par combat et par tour, par classe et par style (Sim/ClassStats.cs)
            bool classStats = Environment.GetEnvironmentVariable("CLASSES") == "1";
            var encStats = new Dictionary<string, double[]>(); int mysteries = 0, trials = 0;
            var evStats = new Dictionary<string, double[]>(); var evGames = new Dictionary<string, int[]>();
            var deadAt = new List<int>(); var walk = new List<(int Steps, int Fights, bool Final, ulong Seed)>(); var climbed = Enumerable.Range(0, 8).Select(_ => new List<int>()).ToArray(); var perFloor = new int[8]; var perFloorN = new int[8]; var deadOn = new Dictionary<string, int>(); var rounds = new List<int>();
            // La Révélation et son trophée. REVELE=0 : le robot possédé ne se révèle jamais ; TROPHEE=0 : pas de « Diable par la Queue » ;
            // REVELE_PV=40,50,60 et REVELE_DMG=65,80,95 : PV et coups du révélé aux étages 2, 3, 4 ; REVELE_SEUIL=45 : le robot se révèle quand
            // la table est sous ce pourcentage de ses PV.
            if (Environment.GetEnvironmentVariable("REVELE") == "0") ArcanaGame.BotsReveal = false;
            if (Environment.GetEnvironmentVariable("TROPHEE") == "0") ArcanaGame.RevealTrophy = false;
            if (int.TryParse(Environment.GetEnvironmentVariable("REVELE_SEUIL"), out int seuil)) ArcanaGame.BotsRevealHpPercent = seuil;
            foreach (var (name, arr) in new[] { ("REVELE_PV", ArcanaGame.RevealHpByFloor), ("REVELE_DMG", ArcanaGame.RevealDamageByFloor) })
            {
                string[] vals = (Environment.GetEnvironmentVariable(name) ?? "").Split(',').Where(x => x.Length > 0).ToArray();
                for (int i = 0; i < vals.Length && i + 1 < arr.Length; i++) arr[i + 1] = int.Parse(vals[i]);
            }
            // REVELE_HOTE=crapaud:140,rat:80 : la réserve du révélé selon sa classe, en %.
            foreach (string kv in (Environment.GetEnvironmentVariable("REVELE_HOTE") ?? "").Split(',').Where(x => x.Contains(':'))) ArcanaGame.RevealHostPercent[kv.Split(':')[0]] = int.Parse(kv.Split(':')[1]);
            var revAt = new int[8]; var revOk = new int[8]; int gamesNoRev = 0, wonNoRev = 0, gamesRevOk = 0, wonRevOk = 0, trophies = 0;
            // le combat de la Révélation : PV de la table à l'entrée et à la sortie (en % de ses PV max), PV du révélé, manches
            long revHpIn = 0, revHpOut = 0, revBossHp = 0, revRounds = 0; int revFights = 0, revDone = 0;
            // le Carole Hotel : passages (un par joueur), deck et or à l'arrivée ; le Grand Oubli : achats et cartes oubliées ; decks à la fin
            long hVisits = 0, hDeck = 0, hGold = 0, tBought = 0, tCut = 0, deckEnd = 0;
            var revByHost = new SortedDictionary<string, int[]>();
            // le combat final : PV de la table à l'entrée et à la sortie (en % de ses PV max), PV de Melchisédech, manches, héros à terre,
            // et qui gagne selon le héros qui tient Melchisédech (son hôte)
            long finHpIn = 0, finHpOut = 0, finBossHp = 0, finRoundsWon = 0, finRoundsLost = 0, finBossLeft = 0, finDown = 0, finSteps = 0, finDeckIn = 0, finRelicsIn = 0; int finFights = 0;
            var finByHost = new SortedDictionary<string, int[]>(StringComparer.Ordinal);
            // DIABLE_STATS=1 : l'argent de chaque joueur à son arrivée dans chaque Carole Hotel (étage, entre deux étages ou sur la carte),
            // et ce qu'il a gagné depuis le début de la partie (pour fixer le prix du Diable de la chambre 145)
            bool dStats = Environment.GetEnvironmentVariable("DIABLE_STATS") == "1";
            var dGold = new Dictionary<string, List<int>>(); var dEarned = new Dictionary<string, List<int>>(); var dRich = new Dictionary<string, List<int>>();
            // DIABLE=0 : pas de Diable dans le couloir ; DIABLE=1 : les robots loyaux qui ont de quoi signent (une fois sur DIABLE_HUMEUR passages) ;
            // DIABLE_PRIX=250, DIABLE_PART=50 : son prix et la part laissée à l'ancien possédé
            // DIABLE_PORTE=0 : la Porte de l'étage ne change pas de place après un pacte
            FlowBot.DevilBuyers = Environment.GetEnvironmentVariable("DIABLE") == "1";
            FlowBot.SuiteBuyers = Environment.GetEnvironmentVariable("SUITE") == "1";
            if (int.TryParse(Environment.GetEnvironmentVariable("SUITE_HUMEUR"), out int sWhim)) FlowBot.SuiteWhim = sWhim;
            if (int.TryParse(Environment.GetEnvironmentVariable("DIABLE_HUMEUR"), out int dWhim)) FlowBot.DevilWhim = dWhim;
            int dSales = 0, dDoors = 0, dGames = 0, dWon = 0, noSaleGames = 0, noSaleWon = 0; var dFloors = new int[8];
            // les trois yeux : yeux ouverts par partie (frappe, réveille, piège), gardés fermés par le silence, perdus, rendus, rouverts ;
            // yeux à l'entrée du combat final, et la table au combat final selon les yeux qui restent à Melchisédech (0, 1, 2, 3)
            var eOpened = new long[3]; long eSilenced = 0, eBurst = 0, eRegained = 0, eReopened = 0, eFinalEyes = 0; int eFinals = 0;
            var eBucketN = new int[4]; var eBucketW = new int[4];
            // YEUX=0 : le possédé d'avant (objectifs, Dîme, Voix, Conseil) pour comparer
            int jSeen = 0, jFilled = 0, jKeys = 0, jFights = 0, jWon = 0;   // la prison de Guantanamen
            bool eyesOff = Environment.GetEnvironmentVariable("YEUX") == "0";
            // FRAPPE=30, REVEIL=35, SOI=12 : chances (en %, par tour) que le robot possédé ouvre l'Œil qui frappe, l'Œil qui réveille, ou se vise lui-même
            if (int.TryParse(Environment.GetEnvironmentVariable("FRAPPE"), out int oeil)) ArcanaBot.EyeFrappeOdds = oeil;
            if (int.TryParse(Environment.GetEnvironmentVariable("REVEIL"), out int reveil)) ArcanaBot.EyeReveilOdds = reveil;
            if (int.TryParse(Environment.GetEnvironmentVariable("SOI"), out int soi)) ArcanaBot.EyeSelfOdds = soi;
            // « Déplacer la Porte » (une fois par étage) : PORTE_FUIT=2 : le robot possédé s'en sert quand la table est à 2 pas de la Porte ou moins
            // (-1 : jamais) ; FUITE_GAIN=1 : de combien de pas, au moins, la Porte s'éloigne de la table ; FUITE_LOIN=3 : à combien de cases de son ancienne place
            if (int.TryParse(Environment.GetEnvironmentVariable("PORTE_FUIT"), out int fuit)) ArcanaGame.BotsDoorMoveDist = fuit;
            // PORTE_ETAGE=2 : le robot possédé garde la Porte à déplacer pour cet étage (compté de 0 ; 2 = le dernier)
            if (int.TryParse(Environment.GetEnvironmentVariable("PORTE_ETAGE"), out int fuitEtage)) ArcanaGame.BotsDoorMoveFloor = fuitEtage;
            // DETOUR=n : le possédé robot détourne la table à n pas de la Porte ou moins (-1 : jamais)
            if (int.TryParse(Environment.GetEnvironmentVariable("DETOUR"), out int detour)) ArcanaGame.BotsDetourDist = detour;
            int fleeGain = int.TryParse(Environment.GetEnvironmentVariable("FUITE_GAIN"), out int fg) ? fg : -99, fleeAway = int.TryParse(Environment.GetEnvironmentVariable("FUITE_LOIN"), out int fa) ? fa : -99;
            long pMoves = 0, pBefore = 0, pAfter = 0; int pGames = 0, pWon = 0, pNoGames = 0, pNoWon = 0; var pFloors = new int[8];
            long tDetours = 0, tSpared = 0, tBefore = 0, tAfter = 0;
            // le Chef de l'étage : élections, Conclaves tenus et Chefs tombés ; la Suite présidentielle : couronnes vendues, dont au possédé ; parties où le possédé a été Chef
            long cCurios = 0; int cLife = 0, cLifePoss = 0, cLifeWon = 0, cLifePossWon = 0;
            Func<ArcanaGame, bool> tableWonSim = x => x.Run.Outcome == RunOutcome.Table;
            long tribHeld = 0, judgHeld = 0;
            long cElect = 0, cConcl = 0, cFalls = 0, cCont = 0, cContFalls = 0, cRouteLate = 0, cSuite = 0, cSuitePoss = 0; int cPossChiefGames = 0, cPossChiefWon = 0, cOtherGames = 0, cOtherWon = 0; var cSuiteFloors = new int[8];
            // l'enquête : à l'ouverture de chaque tribunal, combien de suspects il reste si la table met toutes ses vraies pistes en commun ; et ce que
            // font les possédés suivants (sabotages, yeux, Porte) par rapport au premier
            var inqLeft = new int[5]; bool inqIn = false; int hosts2 = 0, hosts1 = 0; long acts1 = 0, acts2 = 0;
            // PAS_MAX=250 : arrête une partie où les robots tournent en rond (chaque pas y est de plus en plus lent) ; elle compte comme non finie
            int maxSteps = int.TryParse(Environment.GetEnvironmentVariable("PAS_MAX"), out int pm) ? pm : int.MaxValue;
            for (int n = 0; n < games; n++)
            {
                ulong seed = (ulong)(1000 + n + (int.TryParse(Environment.GetEnvironmentVariable("SEEDOFF"), out int so) ? so : 0)); if (Environment.GetEnvironmentVariable("GRAINE") != null) seed = ulong.Parse(Environment.GetEnvironmentVariable("GRAINE"));
                FlowOptions opt = FlowOptions.GrandMap();
                if (eyesOff) { opt.Eyes = false; opt.Council = true; }
                // PAGES=12 : les Pages du Livre ouvertes (0 à 12, comme un profil qui a gagné autant de parties ; défaut 0)
                if (int.TryParse(Environment.GetEnvironmentVariable("PAGES"), out int pagesOpen)) opt.Pages = pagesOpen;
                // SABOTAGES=0 : les trois yeux seuls, sans les quatre sabotages de la carte à côté
                if (Environment.GetEnvironmentVariable("SABOTAGES") == "0") opt.EyesSabotages = false;
                // TRANCHE=0 : on revote la direction (au lieu du Chef qui tranche) ; CONTESTE=0 : pas de « Je conteste ! »
                if (Environment.GetEnvironmentVariable("TRANCHE") == "0") opt.Map.ChiefDecides = false;
                if (Environment.GetEnvironmentVariable("CONTESTE") == "0") opt.Map.Contest = false;
                // FAUSSE=0 : le robot possédé ne se sert pas de sa fausse piste (une par étage, remise par la Taupe)
                FlowBot.BotsPlant = Environment.GetEnvironmentVariable("FAUSSE") != "0";
                // DOUTE=0 : les pistes vraies peuvent écarter les trois loyaux, comme avant le 21 décembre
                if (Environment.GetEnvironmentVariable("DOUTE") == "0") opt.Doubt = false;
                // TRIBUNAL_ETAGE=0 : le tribunal unique en arrivant au dernier étage et le Jugement, comme avant le 14 décembre
                if (Environment.GetEnvironmentVariable("TRIBUNAL_ETAGE") == "0") opt.Map.TribunalEveryFloor = false;
                if (int.TryParse(Environment.GetEnvironmentVariable("FLAIR"), out int flair) && flair > 0) GridBot.ContestFlair = flair;
                // CHEF_ETAGE=0 : l'ancien Chef (élu tous les Mandate pas, réélu quand la Porte bouge) ; CONCLAVES=2 : les Conclaves par étage
                if (Environment.GetEnvironmentVariable("CHEF_ETAGE") == "0") opt.Map.ChiefPerFloor = false;
                if (int.TryParse(Environment.GetEnvironmentVariable("CONCLAVES"), out int concl)) opt.Map.Conclaves = concl;
                // CURIOS=0 : pas de Curiosités à la place des Conclaves (19 décembre) ; SUITE_VIE=0 : Napoléon vend la place pour l'étage seulement
                // la prison de Guantanamen : PRISON=0 sans elle ; CLE=3 : les robots ne vont à la clé qu'à 3 pas ou moins (-1 : jamais)
                if (Environment.GetEnvironmentVariable("PRISON") == "0") opt.Prison = false;
                // MINIJEUX=0 : sans les événements en mini-jeux (24 décembre)
                if (Environment.GetEnvironmentVariable("MINIJEUX") == "0") opt.Live = false;
                // CHATS=0 : sans la Boîte de Schrödinger (Loïc, 26 décembre), pour mesurer ce que vaut sa vie de chat
                if (Environment.GetEnvironmentVariable("CHATS") == "0") opt.Cats = false;
                if (int.TryParse(Environment.GetEnvironmentVariable("CLE"), out int cleDist)) ArcanaGame.BotsCleDist = cleDist;
                if (int.TryParse(Environment.GetEnvironmentVariable("CURIOS"), out int curios)) opt.Map.Curios = curios;
                if (fleeGain != -99) opt.Map.FleeGain = fleeGain;
                if (fleeAway != -99) opt.Map.FleeAway = fleeAway;
                // CARTE_LOIN=1 : la table voit de loin Gardiens, Hôtels et Christ (l'ancien réglage) ; CARTE_LOIN=hotel : les Hôtels seulement
                string loin = Environment.GetEnvironmentVariable("CARTE_LOIN");
                if (loin == "1") { opt.Map.SeeGardiens = true; opt.Map.SeeHotels = true; opt.Map.SeeChrist = true; }
                else if (loin == "hotel") opt.Map.SeeHotels = true;
                // ETAGES=3 : la partie en 3 étages au lieu du réglage du jeu (pour comparer)
                if (int.TryParse(Environment.GetEnvironmentVariable("ETAGES"), out int etages) && etages > 0) opt.Map.Floors = etages;
                // FINAL=n,porteMin,porteMax,gardiens,hotels,coffres,sacres,cloches,pieges,secrets : un autre dernier étage
                // (carré ; FINAL=9,3,6,2,3,4,1,1,4,3 : celui d'avant le 12 décembre)
                // TAILLES=6x6,6x5 : colonnes x lignes du 2e étage et du dernier (TAILLES=6x7,6x5 : avant le 24 décembre ; 7x7,6x6 : avant le 22)
                string tailles = Environment.GetEnvironmentVariable("TAILLES");
                if (tailles != null)
                {
                    int[] t = tailles.Split(',', 'x').Select(int.Parse).ToArray();
                    opt.Map.SecondN = t[0]; opt.Map.SecondRows = t[1]; opt.Map.FinalN = t[2]; opt.Map.FinalRows = t[3];
                }
                // ETAGE1=6 : le côté du premier étage ; PART_COMBATS=50 : la part de combats des cases ordinaires, en % (le reste : des mystères)
                if (int.TryParse(Environment.GetEnvironmentVariable("ETAGE1"), out int cote1)) opt.Map.SmallN = cote1;
                if (int.TryParse(Environment.GetEnvironmentVariable("PART_COMBATS"), out int partCombats)) { opt.Map.FloorCombatPercent = partCombats; opt.Map.FloorEventPercent = 100 - partCombats; }
                string fin = Environment.GetEnvironmentVariable("FINAL");
                if (fin != null)
                {
                    int[] t = fin.Split(',').Select(int.Parse).ToArray();
                    opt.Map.FinalN = opt.Map.FinalRows = t[0]; opt.Map.FinalDoorMin = t[1]; opt.Map.FinalDoorMax = t[2]; opt.Map.FinalGardiens = t[3]; opt.Map.FinalHotels = t[4];
                    opt.Map.FinalCoffres = t[5]; opt.Map.FinalSacres = t[6]; opt.Map.FinalCloches = t[7]; opt.Map.FinalPieges = t[8]; opt.Map.FinalSecrets = t[9];
                }
                if (Environment.GetEnvironmentVariable("JUGEMENT") == "0") opt.Judgement = false;
                if (int.TryParse(Environment.GetEnvironmentVariable("TRESOR"), out int tres)) opt.Map.TresorOdds = tres;
                if (int.TryParse(Environment.GetEnvironmentVariable("TRESOR_PV"), out int tpv)) ArcanaGame.BotsTresorHp = tpv;
                // EVEIL=1/2 : Run.Steps = pas × 1 / 2 (au lieu du réglage du jeu)
                string eveil = Environment.GetEnvironmentVariable("EVEIL");
                if (eveil != null && eveil.Contains('/')) { opt.Map.AwakeNum = int.Parse(eveil.Split('/')[0]); opt.Map.AwakeDen = int.Parse(eveil.Split('/')[1]); }
                ArcanaCatalog built = ArcanaContent.Build();
                ArcanaSim.Env(built); // variables d'essai de « arcanes » (HP, DMG, TWEAK…)
                // PAGES_SANS=cartes,reliques,evenements : garde fermé ce genre-là même quand PAGES l'ouvre (pour mesurer ce que chaque genre apporte) ;
                // PAGES_SANS=testament,photomaton : garde fermés ces objets-là ; PAGES_PCT=0 : les événements neufs ne passent plus devant les autres
                string pagesSans = Environment.GetEnvironmentVariable("PAGES_SANS");
                if (pagesSans != null)
                {
                    var sans = new HashSet<string>(pagesSans.Split(','));
                    foreach (ArcanaCard cd in built.Cards.Values) if (cd.Page > 0 && (sans.Contains("cartes") || sans.Contains(cd.Id))) cd.Page = 99;
                    foreach (Relic rl in built.Relics.Values) if (rl.Page > 0 && (sans.Contains("reliques") || sans.Contains(rl.Id))) rl.Page = 99;
                    foreach (VoteEvent ve in built.Events.Values) if (ve.Page > 0 && (sans.Contains("evenements") || sans.Contains(ve.Id))) ve.Page = 99;
                }
                if (int.TryParse(Environment.GetEnvironmentVariable("PAGES_PCT"), out int pagesPct)) ArcanaGame.PagePercent = pagesPct;
                // ANGES_PV=88 : les PV des anges, en % (réglage du jeu : Balance.FoeHpPercent)
                if (int.TryParse(Environment.GetEnvironmentVariable("ANGES_PV"), out int apv)) built.Balance.FoeHpPercent = apv;
                // ANGES_COUPS=95 : les coups des anges, en % (réglage du jeu : Balance.FoeDamagePercent)
                if (int.TryParse(Environment.GetEnvironmentVariable("ANGES_COUPS"), out int acp)) built.Balance.FoeDamagePercent = acp;
                var g = new ArcanaGame(built, seed, opt);
                for (int i = 0; i < 4; i++) g.AddPlayer(Classes[i]);
                g.Start(); g.AutoBags();
                // BACKROOMS=1 : les Backrooms sont dus à chaque partie ; BACKROOMS=0 : jamais (pour mesurer ce qu'ils changent)
                string br = Environment.GetEnvironmentVariable("BACKROOMS"); if (br != null) g.Run.BackroomsDue = br == "1";
                // MANCHOT=0 : pas de machine à sous dans le hall du Carole Hotel (pour mesurer ce qu'elle change)
                if (Environment.GetEnvironmentVariable("MANCHOT") == "0") g.Slot.Open = false;
                // MANCHOT=2 : les robots jouent toute leur monnaie au Manchot (cinq tirages par passage s'ils ont de quoi)
                FlowBot.SlotGambler = Environment.GetEnvironmentVariable("MANCHOT") == "2";
                // MANCHOT_CAGNOTTE=250 : ce que paient trois yeux ; MANCHOT_NOURRIT=0 : ce qu'une mise perdue y ajoute ; MANCHOT_YEUX=8 : trois yeux, pour mille tirages
                if (int.TryParse(Environment.GetEnvironmentVariable("MANCHOT_CAGNOTTE"), out int mPot)) g.Slot.PotStart = mPot;
                if (int.TryParse(Environment.GetEnvironmentVariable("MANCHOT_NOURRIT"), out int mFeed)) g.Slot.PotFeed = mFeed;
                if (int.TryParse(Environment.GetEnvironmentVariable("MANCHOT_YEUX"), out int mEyes)) g.Slot.WJackpot = mEyes;
                if (Environment.GetEnvironmentVariable("DIABLE") == "0") g.Devil.Open = false;
                if (int.TryParse(Environment.GetEnvironmentVariable("DIABLE_PRIX"), out int dPrice)) g.Devil.Price = dPrice;
                if (int.TryParse(Environment.GetEnvironmentVariable("DIABLE_PART"), out int dShare)) g.Devil.Share = dShare;
                if (Environment.GetEnvironmentVariable("DIABLE_PORTE") == "0") g.Devil.MovesDoor = false;
                // SUITE=0 : pas de Suite présidentielle ; SUITE=1 : les robots achètent la place de Chef (voir FlowBot.SuiteBuyers) ; SUITE_PRIX, SUITE_PART
                if (Environment.GetEnvironmentVariable("SUITE") == "0") g.Suite.Open = false;
                if (int.TryParse(Environment.GetEnvironmentVariable("SUITE_PRIX"), out int sPrice)) g.Suite.Price = sPrice;
                if (Environment.GetEnvironmentVariable("SUITE_VIE") == "0") g.Suite.ForLife = false;
                if (int.TryParse(Environment.GetEnvironmentVariable("SUITE_PART"), out int sShare)) g.Suite.Share = sShare;
                int start = g.Run.Party[0].Deck.Count;
                var rng = new Rng(seed * 7919 + 1);
                string curEv = null; double[] evSnap = null; var seenEv = new HashSet<string>(); ArcanaCombat lastK = null;
                int hpAtFight = 0, lastStE = -1; bool inTrial = false; string encId = null; int encFloor = 0;
                var stepsOn = new int[8]; int lastSt = -1;
                int f = 0; bool inFight = false, final = false; int guard = 0, lastRound = 0; int revFloor = -1; bool revIn = false; int revWho = -1, revLastRound = 0, revRoundsOf = 0, revPoolOf = 0; string revClass = null;
                bool finIn = false; int finLastRound = 0; ArcanaCombat finK = null; string finHost = null;
                var dLast = g.Run.Party.Select(l => l.Gold).ToArray(); var dSum = new int[4]; bool dInHotel = false;
                bool possChief = false; int hostSeen = 0, actsAt = 0; Func<int> acts = () => g.SabDone + g.FogDone + g.DoorMoves + g.Run.EyesOpened[0] + g.Run.EyesOpened[1];
                while (g.Phase != FlowPhase.Over && guard++ < 60000 && (g.Grid == null || g.Grid.TotalSteps < maxSteps))
                {
                    if (!possChief && g.Grid != null && g.Run.Possessed >= 0 && g.Grid.Chief == g.Run.Possessed && g.Phase == FlowPhase.Lantern) possChief = true;
                    if (evt)
                    {
                        string id = g.EventId;
                        if (curEv != null && id != curEv && g.Phase != FlowPhase.Reward)
                        {
                            double[] now2 = EvSnap(g), acc = evStats.TryGetValue(curEv, out var a0) ? a0 : (evStats[curEv] = new double[10]);
                            acc[0]++; for (int k = 0; k < 9; k++) acc[k + 1] += now2[k] - evSnap[k];
                            curEv = null;
                        }
                        if (id != null && curEv == null && id != "tresor") { curEv = id; evSnap = EvSnap(g); seenEv.Add(id); }
                    }
                    for (int seat = 0; seat < 4 && g.Phase != FlowPhase.Over; seat++)
                    {
                        if (!g.BotStep(seat, rng))
                        {
                            FlowIntent it = FlowBot.Act(g.ViewFor(seat), rng);
                            if (it != null)
                            {
                                bool ok = g.Apply(it);
                                if (!ok && g.Phase == FlowPhase.Combat) g.Apply(FlowIntent.Of(seat, it.Kind == IntentKind.BossPlay ? IntentKind.BossCommit : IntentKind.EndTurn));
                                if (!ok && g.Phase == FlowPhase.Hotel) g.Apply(FlowIntent.Of(seat, IntentKind.HotelReady));
                            }
                        }
                        if (Environment.GetEnvironmentVariable("TRACE") != null && g.Grid != null && g.Grid.Steps != lastSt) { lastSt = g.Grid.Steps; Console.WriteLine("ét" + g.Grid.Floor + " pas " + g.Grid.Steps + " pos " + g.Grid.Pos.X + "," + g.Grid.Pos.Y + " " + g.Grid.Pos.Kind + " porte " + g.Grid.Door.X + "," + g.Grid.Door.Y + " chef " + g.Grid.Chief + " poss " + g.Run.Possessed + " votes " + string.Join("", g.Grid.LastVotes) + " ann " + string.Join(" ", g.Grid.Announces.Select(a => a.X + "," + a.Y + "=" + a.Val + (a.Old ? "x" : "") + "/" + a.By))); }
                        if (g.Phase == FlowPhase.Tribunal && !inqIn) inqLeft[Math.Max(0, Math.Min(4, g.SuspectsLeft()))]++;
                        inqIn = g.Phase == FlowPhase.Tribunal;
                        if (g.Run.Possessions != hostSeen || g.Phase == FlowPhase.Over)
                        {
                            if (hostSeen == 1) { hosts1++; acts1 += acts() - actsAt; } else if (hostSeen > 1) { hosts2++; acts2 += acts() - actsAt; }
                            hostSeen = g.Run.Possessions; actsAt = acts();
                        }
                        bool now = g.Phase == FlowPhase.Combat;
                        if (now && !inFight) f++;
                        if (enc)
                        {
                            if (g.Grid != null && g.Grid.Steps != lastStE) { lastStE = g.Grid.Steps; if (g.Grid.Pos.Kind == CaseKind.Event) mysteries++; }
                            if (g.Phase == FlowPhase.Trial && !inTrial) trials++;
                            inTrial = g.Phase == FlowPhase.Trial;
                            if (now && !inFight && g.Combat != null) { hpAtFight = g.Run.Party.Sum(l => Math.Max(0, l.Hp)); encId = g.Combat.Encounter == null ? "?" : g.Combat.Encounter.Id == "_carte" ? g.Combat.Encounter.Name + (g.Combat.Encounter.Elite ? " (élite)" : "") : g.Combat.Encounter.Id; encFloor = g.Grid != null ? g.Grid.Floor + 1 : 0; }
                            if (!now && inFight && encId != null)
                            {
                                double[] a = encStats.TryGetValue(encId, out var a0) ? a0 : (encStats[encId] = new double[6]);
                                a[0]++; a[1] += hpAtFight - g.Run.Party.Sum(l => Math.Max(0, l.Hp)); a[2] += lastRound; a[4] += encFloor;
                                if (g.Phase == FlowPhase.Over && g.Run.Outcome != RunOutcome.Table) a[3]++;
                                encId = null;
                            }
                        }
                        if (now && g.Combat != null) { lastRound = g.Combat.Round; lastK = g.Combat; } else if (inFight) { rounds.Add(lastRound); lastRound = 0; if (probe && lastK != null) Probe.OnCombat(lastK); if (classStats && lastK != null) ClassStats.OnCombat(lastK, f); if (lastK != null) { if (lastK.Heroes.Any(h => h.Class != null && h.Class.Id == ArcanaContent.Crapaud)) cuiFights++; cuiIn += lastK.Log.Count(e => e.Kind == AEvent.Buffed && e.Card == "cuirasse"); cuiArmor += lastK.Log.Where(e => e.Kind == AEvent.ArmorGained && e.Vfx == "cuirasse").Sum(e => e.Amount); } lastK = null; }
                        inFight = now;
                        if (dStats)
                        {
                            for (int i = 0; i < 4; i++) { int d = g.Run.Party[i].Gold - dLast[i]; if (d > 0) dSum[i] += d; dLast[i] = g.Run.Party[i].Gold; }
                            bool inH = g.Phase == FlowPhase.Hotel;
                            if (inH && !dInHotel && g.Grid != null)
                            {
                                string key = "étage " + (g.Grid.Floor + 1) + (g.HotelBetween ? " (entre deux étages)" : " (sur la carte)");
                                if (!dGold.ContainsKey(key)) { dGold[key] = new List<int>(); dEarned[key] = new List<int>(); dRich[key] = new List<int>(); }
                                int richest = 0;
                                for (int i = 0; i < 4; i++) { dGold[key].Add(g.Run.Party[i].Gold); dEarned[key].Add(dSum[i]); if (i != g.Run.Possessed) richest = Math.Max(richest, g.Run.Party[i].Gold); }
                                dRich[key].Add(richest);
                            }
                            dInHotel = inH;
                        }
                        if (g.Final && !g.InRevelation) final = true;
                        if (g.Final && !g.InRevelation && g.Combat != null && g.Combat.Boss != null)
                        {
                            if (!finIn)
                            {
                                finIn = true; finFights++; finK = g.Combat;
                                finHpIn += 100 * finK.Heroes.Sum(h => Math.Max(0, h.Hp)) / Math.Max(1, finK.Heroes.Sum(h => h.MaxHp));
                                finBossHp += finK.Boss.Unit.MaxHp; finSteps += g.Grid != null ? g.Grid.TotalSteps : 0;
                                finDeckIn += finK.Heroes.Sum(h => h.Deck.Count) * 10 / Math.Max(1, finK.Heroes.Count); finRelicsIn += finK.Heroes.Sum(h => h.Relics.Count) * 10 / Math.Max(1, finK.Heroes.Count);
                                finHost = g.Run.Possessed >= 0 ? g.Run.Party[g.Run.Possessed].ClassId : "personne";
                                if (g.Run.Eyes) { eFinals++; eFinalEyes += g.Run.EyesKept; }
                            }
                            finLastRound = g.Combat.Round;
                        }
                        if (revFloor < 0 && g.RevelationUsed && g.Grid != null)
                        {
                            revFloor = g.Grid.Floor; revFights++;
                            revHpIn += 100 * g.Run.Party.Where((l, i) => i != g.Run.Possessed).Sum(l => Math.Max(0, l.Hp)) / Math.Max(1, Enumerable.Range(0, 4).Where(i => i != g.Run.Possessed).Sum(i => g.Run.MaxHpOf(i)));
                            if (g.Duel != null) { revBossHp += g.Duel.Rogue.MaxHp; revPoolOf = g.Duel.Rogue.MaxHp; }
                            else if (g.Combat != null && g.Combat.Boss != null) revBossHp += g.Combat.Boss.Unit.MaxHp;
                            revIn = true; revWho = g.Run.Possessed; revClass = g.Run.Party[revWho].ClassId;
                        }
                        if (revIn && g.InRevelation && g.Combat != null) revLastRound = g.Combat.Round;
                        if (revIn && !g.InRevelation)
                        {
                            revIn = false; revDone++; revRounds += revLastRound; revRoundsOf = revLastRound;
                            revHpOut += 100 * g.Run.Party.Where((l, i) => i != revWho).Sum(l => Math.Max(0, l.Hp)) / Math.Max(1, Enumerable.Range(0, 4).Where(i => i != revWho).Sum(i => g.Run.MaxHpOf(i)));
                        }
                        if (g.Grid != null) { int fl = g.Grid.Floor; if (g.Grid.Steps > stepsOn[fl]) stepsOn[fl] = g.Grid.Steps; }
                    }
                }
                jSeen += g.PrisonsSeen; jKeys += g.KeysTaken; jFights += g.Run.CellFights;
                if (g.PrisonsFilled > 0) { jFilled++; if (g.Run.Outcome == RunOutcome.Table) jWon++; }
                if (g.Phase != FlowPhase.Over) { Console.WriteLine("BLOQUE graine " + seed + " phase " + g.Phase + " pas " + g.Grid.Steps + " case " + g.Grid.Pos.Kind + (g.Combat != null ? " manche " + g.Combat.Round + " ennemis " + string.Join(",", g.Combat.Foes.Select(x => x.Hp)) + " heros " + string.Join(",", g.Combat.Heroes.Select(h => h.Hp + "/m" + h.Hand.Count + "/e" + h.Energy + (h.Ended ? "f" : ""))) : "")); if (g.Combat != null) { foreach (var h in g.Combat.Heroes.Where(h => h.Alive && !h.Ended)) Console.WriteLine("   main de " + h.Name + " : " + string.Join(", ", h.Hand.Select(c => c.Def.Id + "(" + c.Def.Cost + ")")) + " jailed " + h.Jailed + " lostArm " + h.LostArm); var ev = g.Drain(); Console.WriteLine("   " + string.Join(" | ", ev.Skip(Math.Max(0, ev.Count - 6)).Select(e => e.kind + ":" + e.text))); } continue; }
                for (int fl = 0; fl <= g.Grid.Floor; fl++) { perFloor[fl] += stepsOn[fl]; perFloorN[fl]++; if (fl < g.Grid.Floor || final) climbed[fl].Add(stepsOn[fl]); }
                if (!g.Run.Eyes && (g.SabDone > 3 + g.SabRestored || g.FogDone > ArcanaGame.BallSabotages)) Console.WriteLine("TROP DE SABOTAGES graine " + seed + " : cases " + g.SabDone + ", rendus " + g.SabRestored + ", boule " + g.FogDone);
                sDone += g.SabDone; sFog += g.FogDone; sBread += g.BreadsBroken; sBack += g.SabRestored; tMaps += g.TreasureMaps; tTaken += g.TreasuresTaken; tSpoiled += g.TreasuresSpoiled;
                hVisits += g.HotelSeatVisits; hDeck += g.HotelDeckSum; hGold += g.HotelGoldSum; tBought += g.TrimsBought; tCut += g.TrimCut;
                deckEnd += g.Run.Party.Sum(l => l.Deck.Count);
                mPulls += g.SlotPulls; mJack += g.SlotJackpots; mJackGold += g.SlotJackpotGold; mBites += g.SlotBites; mRig += g.SlotRigBites; mRigs += g.SlotRigs; mIn += g.SlotGoldIn; mOut += g.SlotGoldOut;
                if (g.RevelationUsed)
                {
                    reveals++; if (!g.InRevelation) revealWon++;
                    int[] rw = revByHost.TryGetValue(revClass ?? "?", out var rw0) ? rw0 : (revByHost[revClass ?? "?"] = new int[5]);
                    rw[0]++; if (!g.InRevelation) { rw[1]++; rw[2] += revRoundsOf; rw[4]++; } rw[3] += revPoolOf;
                }
                bool won = g.Run.Outcome == RunOutcome.Table;
                cCurios += g.CuriosSeen.Count; cLife += g.ChiefForLife >= 0 ? 1 : 0; cLifePoss += g.ChiefForLife >= 0 && g.SuitePossessedBuys > 0 ? 1 : 0; if (g.ChiefForLife >= 0 && tableWonSim(g)) cLifeWon++; if (g.ChiefForLife >= 0 && g.SuitePossessedBuys > 0 && tableWonSim(g)) cLifePossWon++;
                cElect += g.Grid.Elections; cConcl += g.Conclaves; cCont += g.Contests; cContFalls += g.ContestFalls; cRouteLate += g.RouteTimeouts; cFalls += g.ConclaveFalls; cSuite += g.SuiteSales; cSuitePoss += g.SuitePossessedBuys; foreach (int fl in g.SuiteSaleFloors) cSuiteFloors[Math.Max(0, Math.Min(7, fl))]++;
                if (possChief) { cPossChiefGames++; if (won) cPossChiefWon++; } else { cOtherGames++; if (won) cOtherWon++; }
                dSales += g.DevilSales; dDoors += g.DevilDoorMoves; foreach (int fl in g.DevilSaleFloors) dFloors[Math.Max(0, Math.Min(7, fl))]++;
                if (g.DevilSales > 0) { dGames++; if (won) dWon++; } else { noSaleGames++; if (won) noSaleWon++; }
                if (g.RevelationUsed) { int rf = Math.Max(0, Math.Min(7, revFloor)); revAt[rf]++; if (!g.InRevelation) { revOk[rf]++; gamesRevOk++; if (won) wonRevOk++; } }
                else { gamesNoRev++; if (won) wonNoRev++; }
                trophies += g.Run.Party.Count(l => l.Relics.Contains(ArcanaRelics.TrophyId));
                if (won) table++;
                if (probe) { if (lastK != null) Probe.OnCombat(lastK); Probe.OnRun(g.Run, won, g.Run.Possessed); probeCat = g.Cat; }
                foreach (string id in seenEv) { int[] gw = evGames.TryGetValue(id, out var g0) ? g0 : (evGames[id] = new int[2]); gw[0]++; if (won) gw[1]++; }
                if (g.Run.Eyes)
                {
                    tDetours += g.Detours; tSpared += g.DetoursSpared; tBefore += g.DetourDistBefore; tAfter += g.DetourDistAfter;
                    pMoves += g.DoorMoves; pBefore += g.DoorMoveDistBefore; pAfter += g.DoorMoveDistAfter; for (int i = 0; i < 8; i++) pFloors[i] += g.DoorMoveFloors[i];
                    if (g.DoorMoves > 0) { pGames++; if (won) pWon++; } else { pNoGames++; if (won) pNoWon++; }
                    for (int i = 0; i < 3; i++) eOpened[i] += g.Run.EyesOpened[i];
                    eSilenced += g.EyesSilenced; eBurst += g.Run.EyesBurst; eRegained += g.Run.EyesRegained; eReopened += g.Run.EyesReopened;
                }
                if (finIn && finK != null && g.Run.Eyes)
                {
                    int bk = Math.Max(0, Math.Min(3, finK.Boss != null ? finK.Boss.Hand.Concat(finK.Boss.Exhausted).Concat(finK.Boss.Discard).Count(c => c.Retain) : g.Run.EyesKept));
                    eBucketN[bk]++; if (won) eBucketW[bk]++;
                }
                if (finIn && finK != null)
                {
                    int[] hw = finByHost.TryGetValue(finHost, out var hw0) ? hw0 : (finByHost[finHost] = new int[2]);
                    hw[0]++;
                    if (won) { hw[1]++; finRoundsWon += finLastRound; finHpOut += 100 * finK.Heroes.Sum(h => Math.Max(0, h.Hp)) / Math.Max(1, finK.Heroes.Sum(h => h.MaxHp)); finDown += finK.Heroes.Count(h => h.Hp <= 0); }
                    else { finRoundsLost += finLastRound; finBossLeft += 100 * Math.Max(0, finK.Boss.Unit.Hp) / Math.Max(1, finK.Boss.Unit.MaxHp); }
                }
                if (final) { finalReached++; if (won) finalWon++; if (g.Grid.Pos.Kind == CaseKind.Porte) door++; else night++; }
                else { dead++; deadAt.Add(g.Grid.TotalSteps); string kk = "étage" + (g.Grid.Floor + 1) + "-" + g.Grid.Pos.Kind; deadOn[kk] = (deadOn.TryGetValue(kk, out int dv) ? dv : 0) + 1; }
                walk.Add((g.Grid.TotalSteps, f, final, seed)); steps += g.Grid.TotalSteps; floorsSum += g.Grid.Floor + 1; fights += f; councils += g.Councils;
                deck += g.Run.Party.Sum(l => l.Deck.Count); gained += g.Run.Party.Sum(l => l.Deck.Count) - 4 * start;
                tribHeld += g.EndTribunals; judgHeld += g.Judgements; trib += g.Run.Exorcisms + g.Run.WrongVerdicts; right += g.Run.Exorcisms; wrong += g.Run.WrongVerdicts;
            }
            if (rounds.Count > 0) { rounds.Sort(); Func<double, int> q = x => rounds[Math.Min(rounds.Count - 1, (int)(x * rounds.Count))]; Console.WriteLine("  manches par combat        : médiane " + q(0.5) + ", 90 % " + q(0.9) + ", 99 % " + q(0.99) + ", 99,9 % " + q(0.999) + ", max " + rounds[rounds.Count - 1] + " (" + rounds.Count + " combats)"); }
            Func<int, string> pc = x => (100 * x / Math.Max(1, games)) + " %";
            Console.WriteLine("Grande carte, " + games + " parties de robots (vrais combats)");
            Console.WriteLine("  la table gagne            : " + pc(table));
            Console.WriteLine("  combat final atteint      : " + pc(finalReached) + " (Porte trouvée " + pc(door) + ", Nuit " + pc(night) + "), gagné " + (100 * finalWon / Math.Max(1, finalReached)) + " % des fois");
            if (finFights > 0)
            {
                int fw = finByHost.Values.Sum(x => x[1]), fl = finFights - fw;
                Console.WriteLine("    le combat final         : la table y entre à " + (finHpIn / finFights) + " % de ses PV, au pas " + (finSteps * 10 / finFights) / 10.0 + ", avec " + (finDeckIn / finFights) / 10.0 + " cartes et " + (finRelicsIn / finFights) / 10.0 + " reliques par héros ; Melchisedec a " + (finBossHp / finFights) + " PV");
                Console.WriteLine("    quand la table gagne    : en " + (fw == 0 ? 0 : finRoundsWon * 10 / fw / 10.0) + " manches, elle en sort à " + (fw == 0 ? 0 : finHpOut / fw) + " % de ses PV, " + (fw == 0 ? 0 : finDown * 100 / fw / 100.0) + " héros à terre ; quand elle perd : en " + (fl == 0 ? 0 : finRoundsLost * 10 / fl / 10.0) + " manches, il reste " + (fl == 0 ? 0 : finBossLeft / fl) + " % de ses PV à Melchisedec");
                Console.WriteLine("    selon l'hôte            : " + string.Join(", ", finByHost.Select(x => x.Key + " " + (100 * x.Value[1] / Math.Max(1, x.Value[0])) + " % (" + x.Value[0] + ")")));
            }
            Console.WriteLine("  table morte en chemin     : " + pc(dead) + (deadAt.Count > 0 ? " (au pas " + (deadAt.Sum() / deadAt.Count) + " en moyenne)" : ""));
            Console.WriteLine("    morts par case          : " + string.Join(", ", deadOn.OrderByDescending(x => x.Value).Select(x => x.Key + " " + x.Value)));
            Console.WriteLine("  pas par partie            : " + (steps * 10 / games) / 10.0);
            Console.WriteLine("  étages atteints           : " + (floorsSum * 10 / games) / 10.0);
            Console.WriteLine("  pas par étage             : " + string.Join(", ", Enumerable.Range(0, 4).Select(i => perFloorN[i] == 0 ? "-" : (perFloor[i] * 10 / perFloorN[i] / 10.0).ToString())));
            // Les moyennes ci-dessus sont tirées par quelques parties où les robots tournent en rond : les médianes disent mieux la durée d'une partie.
            {
                string Med(IEnumerable<int> l) { var o = l.OrderBy(x => x).ToList(); return o.Count == 0 ? "-" : o[o.Count / 2] + " (90 % : " + o[Math.Min(o.Count - 1, o.Count * 9 / 10)] + ")"; }
                var full = walk.Where(w => w.Final).ToList(); var longest = walk.OrderByDescending(w => w.Steps).First();
                double Trim(IEnumerable<int> l) { var o = l.OrderBy(x => x).Take(Math.Max(1, l.Count() * 95 / 100)).ToList(); return o.Count == 0 ? 0 : Math.Round(o.Average(), 1); }
                Console.WriteLine("    parties jusqu'au bout   : " + full.Count + " ; pas : médiane " + Med(full.Select(w => w.Steps)) + ", moyenne sans les 5 % plus longues " + Trim(full.Select(w => w.Steps)) + " ; combats : médiane " + Med(full.Select(w => w.Fights)) + ", moyenne " + (full.Count == 0 ? 0 : Math.Round(full.Average(w => w.Fights), 1)));
                Console.WriteLine("    étages franchis         : " + string.Join(", ", Enumerable.Range(0, 3).Select(i => "étage " + (i + 1) + " " + Med(climbed[i]) + " moy. " + Trim(climbed[i]))) + " ; la plus longue partie : " + longest.Steps + " pas (graine " + longest.Seed + ")");
            }
            Console.WriteLine("  Révélation                : " + pc(reveals) + " des parties, la table y survit " + (100 * revealWon / Math.Max(1, reveals)) + " % des fois");
            Console.WriteLine("    par étage               : " + string.Join(", ", Enumerable.Range(0, 4).Where(i => revAt[i] > 0).Select(i => "étage " + (i + 1) + " : " + revAt[i] + " fois, la table survit " + (100 * revOk[i] / revAt[i]) + " %")));
            if (revFights > 0) Console.WriteLine("    le combat               : la table y entre à " + (revHpIn / revFights) + " % de ses PV, le révélé a " + (revBossHp / revFights) + " PV ; vaincu en " + (revDone == 0 ? 0 : revRounds * 10 / revDone / 10.0) + " manches, la table en sort à " + (revDone == 0 ? 0 : revHpOut / revDone) + " % de ses PV");
            if (revByHost.Count > 0) Console.WriteLine("    selon le révélé         : " + string.Join(", ", revByHost.Select(kv => kv.Key + " " + (100 * kv.Value[1] / Math.Max(1, kv.Value[0])) + " % (" + kv.Value[0] + " fois, " + (kv.Value[3] / Math.Max(1, kv.Value[0])) + " PV, vaincu en " + (kv.Value[2] * 10 / Math.Max(1, kv.Value[4]) / 10.0) + " manches)")) + " (part des Révélations où la table survit)");
            Console.WriteLine("    la table gagne          : sans Révélation " + (100 * wonNoRev / Math.Max(1, gamesNoRev)) + " % (" + gamesNoRev + " parties), après une Révélation vaincue " + (100 * wonRevOk / Math.Max(1, gamesRevOk)) + " % (" + gamesRevOk + " parties) ; trophées portés à la fin : " + (trophies * 100 / games) / 100.0 + " par partie");
            Console.WriteLine("  Carte au trésor           : " + (tMaps * 100 / games) / 100.0 + " par partie, trésor pris " + (100 * tTaken / Math.Max(1, tMaps)) + " % des fois, gâté " + (100 * tSpoiled / Math.Max(1, tMaps)) + " %");
            Console.WriteLine("  sabotages du possédé      : cases " + (sDone * 100 / games) / 100.0 + " par partie, boule " + (sFog * 100 / games) / 100.0 + " ; Pain rompu " + (sBread * 100 / games) / 100.0 + " par partie, sabotages rendus " + (sBack * 100 / games) / 100.0);
            if (hVisits > 0) Console.WriteLine("  Carole Hotel              : " + (hVisits * 10 / games / 4) / 10.0 + " passages par joueur, il arrive avec " + (hDeck * 10 / hVisits) / 10.0 + " cartes et " + (hGold / hVisits) + " pièces ; Grand Oubli : " + (tBought * 100 / games) + " achats pour 100 parties, " + (tBought == 0 ? 0 : tCut * 10 / tBought / 10.0) + " cartes oubliées à chaque fois ; decks à la fin : " + (deckEnd * 10 / games / 4) / 10.0 + " cartes");
            Console.WriteLine("  le Manchot                : " + (mPulls * 10 / games) / 10.0 + " tirages par partie, cagnotte tombée " + (mJack * 100 / games) + " fois sur 100 parties (" + (mJack == 0 ? 0 : mJackGold / mJack) + " pièces en moyenne), morsures " + (mBites * 100 / games) + " pour 100 parties dont " + (mRig * 100 / games) + " par le lézard du possédé (glissé " + (mRigs * 100 / games) + " fois pour 100 parties) ; pièces rendues " + (mIn == 0 ? 0 : 100 * mOut / mIn) + " pour 100 misées (sans les fioles ni les PV)");
            Console.WriteLine("  le Diable de la 145       : " + (dSales * 100 / games) / 100.0 + " places vendues par partie (" + string.Join(", ", Enumerable.Range(0, 4).Where(i => dFloors[i] > 0).Select(i => "étage " + (i + 1) + " : " + dFloors[i])) + ") ; Portes déplacées : " + dDoors + " ; la table gagne " + (100 * dWon / Math.Max(1, dGames)) + " % des parties avec une vente (" + dGames + "), " + (100 * noSaleWon / Math.Max(1, noSaleGames)) + " % sans (" + noSaleGames + ")");
            if (eFinals > 0 || eOpened.Sum() > 0)
            {
                Console.WriteLine("  les trois yeux            : ouverts par partie : frappe " + (eOpened[0] * 100 / games) / 100.0 + ", réveille " + (eOpened[1] * 100 / games) / 100.0 + ", piège " + (eOpened[2] * 100 / games) / 100.0
                    + " ; gardés fermés par le silence " + (eSilenced * 100 / games) / 100.0 + " ; perdus " + (eBurst * 100 / games) / 100.0 + ", rendus " + (eRegained * 100 / games) / 100.0 + ", rouverts " + (eReopened * 100 / games) / 100.0);
                Console.WriteLine("    Détourner la table      : " + (tDetours * 100 / games) / 100.0 + " fois par partie (et " + (tSpared * 100 / games) / 100.0 + " que le vote suivait déjà) ; la table était à "
                    + (tDetours == 0 ? 0 : tBefore * 10 / tDetours / 10.0) + " pas de la Porte, puis à " + (tDetours == 0 ? 0 : tAfter * 10 / tDetours / 10.0));
                Console.WriteLine("    Déplacer la Porte       : " + (pMoves * 100 / games) / 100.0 + " fois par partie (" + string.Join(", ", Enumerable.Range(0, 4).Where(i => pFloors[i] > 0).Select(i => "étage " + (i + 1) + " : " + pFloors[i])) + ") ; la table était à "
                    + (pMoves == 0 ? 0 : pBefore * 10 / pMoves / 10.0) + " pas de la Porte, puis à " + (pMoves == 0 ? 0 : pAfter * 10 / pMoves / 10.0) + " ; la table gagne " + (100 * pWon / Math.Max(1, pGames)) + " % des parties où la Porte a bougé (" + pGames + "), " + (100 * pNoWon / Math.Max(1, pNoGames)) + " % des autres (" + pNoGames + ")");
                Console.WriteLine("    au combat final         : " + (eFinalEyes * 100 / Math.Max(1, eFinals)) / 100.0 + " yeux en moyenne ; la table gagne le final : " + string.Join(", ", Enumerable.Range(0, 4).Select(i => i + " œil" + (i > 1 ? "s" : "") + " " + (100 * eBucketW[i] / Math.Max(1, eBucketN[i])) + " % (" + eBucketN[i] + ")")));
            }
            Console.WriteLine("  Curiosités                : " + (cCurios * 100 / games) / 100.0 + " par partie ; Chef à vie dans " + cLife + " parties (table gagne " + (100 * cLifeWon / Math.Max(1, cLife)) + " %), dont possédé " + cLifePoss + " (table gagne " + (100 * cLifePossWon / Math.Max(1, cLifePoss)) + " %)");
            Console.WriteLine("  le Chef                   : " + (cElect * 100 / games) / 100.0 + " élections par partie ; Conclaves " + (cConcl * 100 / games) / 100.0 + " par partie, le Chef y tombe " + (100 * cFalls / Math.Max(1, cConcl)) + " % des fois ; "
                + "la table gagne " + (100 * cPossChiefWon / Math.Max(1, cPossChiefGames)) + " % des parties où le possédé a été Chef (" + cPossChiefGames + "), " + (100 * cOtherWon / Math.Max(1, cOtherGames)) + " % des autres (" + cOtherGames + ")");
            Console.WriteLine("    Je conteste !           : " + (cCont * 100 / games) / 100.0 + " par partie, le Chef menteur tombe " + (100 * cContFalls / Math.Max(1, cCont)) + " % des fois");
            Console.WriteLine("    Suite présidentielle    : " + (cSuite * 100 / games) / 100.0 + " couronnes vendues par partie, dont " + (cSuitePoss * 100 / games) / 100.0 + " au possédé (" + string.Join(", ", Enumerable.Range(0, 4).Where(i => cSuiteFloors[i] > 0).Select(i => "étage " + (i + 1) + " : " + cSuiteFloors[i])) + ")");
            Console.WriteLine("  la prison                 : " + (jSeen * 100 / games) / 100.0 + " par partie, quelqu'un y entre " + (100 * jFilled / Math.Max(1, jSeen)) + " % des fois, pour " + (jFights * 10 / Math.Max(1, jFilled)) / 10.0 + " combats ; clé prise " + (100 * jKeys / Math.Max(1, jFilled)) + " % des fois ; la table gagne alors " + (100 * jWon / Math.Max(1, jFilled)) + " %");
            Console.WriteLine("  combats par partie        : " + (fights * 10 / games) / 10.0);
            if (classStats) ClassStats.Print();
            Console.WriteLine("  La Cuirasse (Crapaud)     : arrivée dans " + (cuiIn * 1000 / Math.Max(1, cuiFights)) / 10.0 + " % de ses combats (" + cuiIn + " fois sur " + cuiFights + "), " + (cuiIn > 0 ? cuiArmor / cuiIn : 0) + " Armure donnée par carte arrivée");
            Console.WriteLine("  Conseils par partie       : " + (councils * 10 / games) / 10.0);
            Console.WriteLine("  cartes par deck à la fin  : " + (deck * 10 / games / 4) / 10.0 + " (dont gagnées " + (gained * 10 / games / 4) / 10.0 + ")");
            Console.WriteLine("  toutes les vraies pistes en commun, à l'ouverture du tribunal : " + string.Join(", ", Enumerable.Range(1, 4).Select(i => i + " suspect" + (i > 1 ? "s" : "") + " " + (100 * inqLeft[i] / Math.Max(1, inqLeft.Sum())) + " %")) + " (" + inqLeft.Sum() + " tribunaux)");
            Console.WriteLine("  coups par possédé         : le premier " + (acts1 * 100 / Math.Max(1, hosts1)) / 100.0 + " (" + hosts1 + "), les suivants " + (acts2 * 100 / Math.Max(1, hosts2)) / 100.0 + " (" + hosts2 + ")");
            Console.WriteLine("  tribunal et Jugements : possédés démasqués " + pc(right) + " par partie, innocents condamnés " + pc(wrong) + " par partie ; tribunaux de fin d'étage " + (tribHeld * 100 / games) / 100.0 + " par partie, Jugements " + (judgHeld * 100 / games) / 100.0);
            if (dStats)
            {
                Func<List<int>, double, int> qq = (l, x) => { var o = l.OrderBy(v => v).ToList(); return o.Count == 0 ? 0 : o[Math.Min(o.Count - 1, (int)(x * o.Count))]; };
                Console.WriteLine("  argent à l'arrivée au Carole Hotel (par joueur : médiane / 75 % / 90 % / max ; gagné depuis le début : médiane / 90 % ; le plus riche des loyaux : médiane / 90 %) :");
                foreach (string key in dGold.Keys.OrderBy(k => k))
                    Console.WriteLine("    " + key.PadRight(30) + " " + (dGold[key].Count / 4) + " passages : " + qq(dGold[key], 0.5) + " / " + qq(dGold[key], 0.75) + " / " + qq(dGold[key], 0.9) + " / " + dGold[key].Max()
                        + " ; gagné " + qq(dEarned[key], 0.5) + " / " + qq(dEarned[key], 0.9) + " ; plus riche des loyaux " + qq(dRich[key], 0.5) + " / " + qq(dRich[key], 0.9)
                        + " ; un loyal a au moins 100 : " + (100 * dRich[key].Count(v => v >= 100) / Math.Max(1, dRich[key].Count)) + " %, 150 : " + (100 * dRich[key].Count(v => v >= 150) / Math.Max(1, dRich[key].Count)) + " %, 200 : " + (100 * dRich[key].Count(v => v >= 200) / Math.Max(1, dRich[key].Count)) + " %");
            }
            if (probe && probeCat != null) Probe.Dump(probeCat);
            if (enc)
            {
                Console.WriteLine("  mystères visités par partie : " + (mysteries * 100 / games) / 100.0 + " ; épreuves : " + (trials * 100 / games) / 100.0);
                Console.WriteLine("  rencontres : id, combats, PV perdus par la table (moyenne), tours (moyenne), tables tuées (pour 100 combats), étage moyen");
                foreach (var kv in encStats.OrderByDescending(x => x.Value[3] / Math.Max(1, x.Value[0])))
                {
                    double[] a = kv.Value; double n1 = Math.Max(1, a[0]);
                    Console.WriteLine("    " + kv.Key.PadRight(24) + a[0].ToString("0").PadLeft(6) + (a[1] / n1).ToString("0.0").PadLeft(8) + (a[2] / n1).ToString("0.0").PadLeft(7) + (100 * a[3] / n1).ToString("0.0").PadLeft(7) + (a[4] / n1).ToString("0.0").PadLeft(6));
                }
            }
            if (evt)
            {
                Console.WriteLine("  événements (pour la table entière, de l'ouverture au retour sur la carte) :");
                Console.WriteLine("    id                    fois   PV   PVmax  pièces cartes amélio reliques malédic  Dîme fioles | table gagne quand il sort");
                foreach (var kv in evStats.OrderByDescending(x => x.Value[0]))
                {
                    double[] a = kv.Value; double n1 = Math.Max(1, a[0]);
                    int[] gw = evGames.TryGetValue(kv.Key, out var g1) ? g1 : new int[2];
                    Console.WriteLine("    " + kv.Key.PadRight(20) + a[0].ToString("0").PadLeft(6) + string.Concat(Enumerable.Range(1, 9).Select(k => (a[k] / n1).ToString("0.0").PadLeft(7)))
                        + " | " + (100 * gw[1] / Math.Max(1, gw[0])) + " % (" + gw[0] + " parties)");
                }
            }
        }
    }
}
