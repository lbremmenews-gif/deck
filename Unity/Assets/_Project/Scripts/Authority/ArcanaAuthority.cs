using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules.Flow;
using FK = Deck.Rules.Flow.IntentKind;

namespace Deck.Authority
{
    /// <summary>
    /// L'hôte de la PARTIE COMPLÈTE : il fait tourner ArcanaGame (six chapitres, votes, Carole Hotel,
    /// tribunal, combat final) et rend à chaque joueur sa vue privée.
    /// Même forme que GameAuthority (Start, Submit, ViewFor) pour que le réseau et les écrans existants
    /// continuent de marcher : les anciens champs de PlayerView sont remplis pour l'écran de combat,
    /// et PlayerView.flow porte tout le reste (carte du chapitre, événements, hôtel, boutique, secrets du possédé,
    /// main de Melchisédech). Aucune dépendance à Unity : testable seul (Prototype/AuthorityCheck).
    /// </summary>
    public sealed class ArcanaAuthority
    {
        /// <summary>Les classes, dans l'ordre des sièges par défaut.</summary>
        public static readonly string[] ClassIds = { "rat", "crapaud", "hibou", "serpent" };
        /// <summary>Tous les héros jouables, ceux à débloquer compris (demande de Loïc du 9 décembre : le Poisson, le Chien).</summary>
        public static readonly string[] AllClassIds = { "rat", "crapaud", "hibou", "serpent", "poisson", "chien" };
        /// <summary>Les robots qui complètent une table prennent les héros d'entrée, le Hibou d'abord : sans lui une table tient mal.</summary>
        public static readonly string[] RobotOrder = { "hibou", "rat", "crapaud", "serpent" };

        /// <summary>La table d'une partie seul : mon héros et trois héros d'entrée. Un héros à débloquer prend la place du Serpent
        /// (mesure des robots : c'est la table qui tient le mieux).</summary>
        public static string[] SoloTable(string mine)
        {
            if (Array.IndexOf(ClassIds, mine) >= 0 || Array.IndexOf(AllClassIds, mine) < 0) return ClassIds;
            return new[] { "rat", "crapaud", "hibou", mine };
        }

        /// <summary>Les indices (épreuves, Veillée, fiches de la Taupe). Faux tant que leurs écrans ne sont pas faits : sinon un joueur reste bloqué devant une phase sans écran.</summary>
        public static bool CluesEnabled = true;
        /// Les écrans du coffre de reliques et de l'insigne existent : tant que c'est faux, les reliques se distribuent toutes seules pour ne bloquer personne.
        public static bool RelicScreens = true;
        /// Le Conseil d'après gardien (phase 9, FlowView.council) : à passer à true quand son écran existe dans le jeu. Tant que c'est false, les parties sautent le Conseil.
        public static bool CouncilScreens = true;
        /// Vrai (le jeu) : sur la grande carte, le possédé a les trois yeux de Melchisédech (FlowOptions.Eyes). Faux : l'ancien possédé.
        public static bool EyesMode = true;
        /// Faux (le jeu, depuis les retours de Loïc du 18 décembre) : la direction se vote, personne ne conteste. Vrai : « Le Chef tranche » et
        /// « Je conteste ! » du 13 décembre, gardés pour le lot TC du test au clic (leurs écrans existent toujours).
        public static bool OldChiefRules = false;
        /// Le Bagage (phase 10, FlowView.bag) : le choix d'un bonus de départ avant le premier chemin. Tant que c'est false, chaque siège reçoit d'office le bagage que prendrait un robot.
        /// <summary>
        /// La grande carte (refonte décidée par Loïc le 8 décembre : plus de chapitres, une carte de 9 x 9 cases, départ au centre).
        /// Vrai : la prochaine partie créée se joue sur la grande carte (FlowOptions.GrandMap()) ; « full » ne compte plus.
        /// Mis à vrai par l'accueil (Jouer seul, table en ligne) ; les tests qui rejouent les chapitres le laissent à faux.
        /// Écran : UI/CombatScreen.Grid.cs.
        /// </summary>
        public static bool GrandMapMode = false;
        /// <summary>
        /// Essais seulement : les anges frappent comme avant le 19 décembre (Balance.FoeDamagePercent 100 au lieu de 200). Le test au clic
        /// l'allume : ses lots vérifient des écrans et ont besoin de robots qui vont loin dans la partie. Le vrai jeu ne l'allume jamais.
        /// </summary>
        public static bool SoftBlows = false;
        /// <summary>Essais seulement (le test au clic) : les étages d'avant le 19 décembre (75 % de combats, 15 % de mystères), pour que les
        /// lots écrits sur des graines précises retrouvent leurs cartes. Le vrai jeu : 70 % de combats, 30 % de mystères (GrandMapRules).</summary>
        public static bool OldFloors = false;
        public static bool BagScreens = true; // l'écran du Bagage : UI/CombatScreen.Bag.cs (mettre false pour que les bagages soient pris d'office, AutoBags)

        private readonly ArcanaGame _game;
        private readonly List<int> _players = new List<int>();
        private readonly Deck.Rules.Rng _botRng;

        public ArcanaGame Game => _game;
        /// <summary>La sauvegarde de cette partie : graine, table de départ et tous les gestes reçus (GameJournal). Null pendant une relecture.</summary>
        public GameJournal Journal { get; private set; }
        /// <summary>Vrai pendant que Resume rejoue les gestes d'une sauvegarde : rien ne s'ajoute au journal.</summary>
        private bool _replaying;
        public IReadOnlyList<int> Players => _players;
        /// <summary>La voix off, tenue par l'hôte. Lecteur.Frequency : 2 souvent, 1 parfois, 0 jamais.</summary>
        public Lecteur Lecteur { get; private set; }

        /// <summary>Ce joueur est-il le possédé en ce moment ? (hôte seulement : captures, tests)</summary>
        public bool IsPossessed(int player) => _game.ViewFor(player).possessed;

        public bool Over => _game.Phase == FlowPhase.Over;

        /// <summary>Accepte les anciens noms de classe (bouffon, guerrier, pretre, mage) comme les nouveaux.</summary>
        public static string ToArcana(string classId)
        {
            switch ((classId ?? "").ToLowerInvariant())
            {
                case "bouffon": case "rat": return "rat";
                case "guerrier": case "crapaud": return "crapaud";
                case "pretre": case "hibou": return "hibou";
                case "mage": case "serpent": return "serpent";
                case "poisson": return "poisson";
                case "chien": return "chien";
                default: return "rat";
            }
        }

        /// <summary>Le nom que les écrans existants attendent pour choisir l'illustration du héros.</summary>
        public static string LegacyClass(string classId)
        {
            switch (classId)
            {
                case "rat": return "bouffon";
                case "crapaud": return "guerrier";
                case "hibou": return "pretre";
                case "poisson": return "poisson";
                case "chien": return "chien";
                default: return "mage";
            }
        }

        public static string HeroLabel(string classId)
        {
            switch (classId)
            {
                case "rat": return "Le Rat";
                case "crapaud": return "Le Crapaud";
                case "hibou": return "Le Hibou";
                case "poisson": return "Le Poisson";
                case "chien": return "Le Chien";
                default: return "Le Serpent";
            }
        }

        public ArcanaAuthority(ulong seed, IList<string> classIds, IList<string> names = null, bool full = true, int forcedPossessed = -1)
        {
            FlowOptions opt = GrandMapMode ? FlowOptions.GrandMap() : full ? FlowOptions.Full() : FlowOptions.Short();
            opt.Clues = CluesEnabled; opt.AutoRelics = !RelicScreens;
            if (GrandMapMode && OldChiefRules && opt.Map != null) { opt.Map.ChiefDecides = true; opt.Map.Contest = true; }
            if (OldFloors && opt.Map != null) { opt.Map.FloorCombatPercent = 75; opt.Map.FloorEventPercent = 15; opt.Live = false; }   // ni mini-jeux : leurs graines sont fixées
            // Les trois yeux de Melchisédech (refonte du possédé, 13 décembre) remplacent le Conseil, la Dîme, les objectifs et les Voix sur la
            // grande carte. EyesMode faux : l'ancien possédé (le test au clic le garde pour ses lots écrits avant, sauf le lot YX des yeux).
            if (!EyesMode) opt.Eyes = false;
            opt.Council = CouncilScreens && !opt.Eyes;
            opt.AutoBags = !BagScreens;
            if (RecentEvents != null) opt.RecentEvents = new List<string>(RecentEvents);
            opt.Pages = PagesOverride >= 0 ? PagesOverride : Pages;   // les Pages du Livre ouvertes pour cette partie
            Deck.Rules.Arcana.ArcanaCatalog catalog = Deck.Rules.Arcana.ArcanaContent.Build();
            if (SoftBlows) catalog.Balance.FoeDamagePercent = 100;
            _game = new ArcanaGame(catalog, seed, opt) { ForcedPossessed = forcedPossessed, LiveHeld = true };
            Journal = new GameJournal
            {
                seed = seed, full = full, forcedPossessed = forcedPossessed, classes = new List<string>(classIds),
                names = new List<string>(), grandMap = GrandMapMode, clues = CluesEnabled, relics = RelicScreens, council = CouncilScreens,
                eyes = EyesMode, oldChief = OldChiefRules, oldFloors = OldFloors, softBlows = SoftBlows, bags = BagScreens,
                pages = Pages, pagesOverride = PagesOverride, recentEvents = RecentEvents != null ? new List<string>(RecentEvents) : null,
                saveable = TestCards == null && TestFezSeat < 0,
            };
            for (int i = 0; i < classIds.Count; i++) Journal.names.Add(names != null && i < names.Count ? names[i] ?? "" : "");
            Lecteur = new Lecteur(unchecked((int)seed), classIds.Count);
            for (int i = 0; i < classIds.Count; i++)
            {
                string cls = ToArcana(classIds[i]);
                string name = names != null && i < names.Count && !string.IsNullOrEmpty(names[i]) ? names[i] : HeroLabel(cls);
                _game.AddPlayer(cls, name);
                _players.Add(i);
            }
            _botRng = new Deck.Rules.Rng(seed * 2654435761UL + 17);
            // Essais seulement (-deck-cartes, -deck-cartes-seules, posées par LocalGameController) : jamais par une partie en ligne.
            if (TestCards != null && TestCardsSeat >= 0 && TestCardsSeat < _game.Run.Party.Count)
            {
                var deck = _game.Run.Party[TestCardsSeat].Deck;
                if (TestCardsOnly) deck.Clear();
                foreach (string id in TestCards)
                    if (_game.Cat.Cards.TryGetValue(id, out var def)) deck.Add(new Deck.Rules.Arcana.CardInst { Def = def });
                    else TestCardsUnknown.Add(id);
            }
            if (TestFezSeat >= 0 && TestFezSeat < _game.Run.Party.Count) _game.Run.Fez = TestFezSeat;
        }

        /// <summary>
        /// Les événements vus aux parties d'avant sur cet ordinateur (retour de Loïc du 19 décembre : « toujours les mêmes events »).
        /// Posés avant NewGame par celui qui crée la partie (UI/EventMemory.cs) : le tirage ne les ressort pas tant qu'il en reste d'autres.
        /// Null : aucune mémoire (essais, captures).
        /// </summary>
        public static List<string> RecentEvents;
        /// <summary>
        /// « Les Pages du Livre » (20 décembre) : combien de pages la prochaine partie ouvre. Posé avant NewGame par celui qui la crée : en solo
        /// le compte de ce joueur (Profile.Pages), en ligne le plus grand de la table (NetTable). PagesOverride (essais) passe devant s'il vaut 0 ou plus.
        /// </summary>
        public static int Pages;
        public static int PagesOverride = -1;
        /// <summary>Appelé quand un nouvel événement du tirage ordinaire sort dans la partie : la liste entière de la partie, dans l'ordre.</summary>
        public static Action<IReadOnlyList<string>> EventsShownChanged;
        private int _shownCount;

        /// <summary>Essais seulement : cartes ajoutées au jeu de départ d'un siège (TestCardsOnly : à la place du jeu de départ).</summary>
        public static string[] TestCards;
        public static int TestCardsSeat = -1;
        public static bool TestCardsOnly;
        public static readonly System.Collections.Generic.List<string> TestCardsUnknown = new System.Collections.Generic.List<string>();
        /// <summary>Essais seulement (-deck-fez) : ce siège porte le Fez dès le départ.</summary>
        public static int TestFezSeat = -1;

        public static ArcanaAuthority NewGame(ulong seed, IList<string> classIds, IList<string> names = null, bool full = true, int forcedPossessed = -1)
            => new ArcanaAuthority(seed, classIds, names, full, forcedPossessed);

        /// <summary>
        /// L'empreinte de la partie : phase, vie, pièces, deck et possession de chaque siège. Deux parties qui ont la même sont au même endroit
        /// (vérifie qu'une sauvegarde relue est revenue là où elle avait été écrite).
        /// </summary>
        public string Fingerprint()
        {
            unchecked
            {
                ulong h = 1469598103934665603UL;
                void Mix(string s) { foreach (char c in s ?? "") { h ^= c; h *= 1099511628211UL; } h ^= 0xff; h *= 1099511628211UL; }
                Mix(((int)_game.Phase).ToString());
                Mix(Journal != null ? Journal.Count.ToString() : "");
                foreach (int p in _players)
                {
                    PlayerView v = _game == null ? null : ViewFor(p);
                    if (v == null || v.flow == null) continue;
                    FlowView f = v.flow;
                    Mix(f.phase + "/" + f.hp + "/" + f.maxHp + "/" + f.gold + "/" + f.possessed + "/" + f.chief + "/" + f.chapterOrder + "/" + f.deck.Count);
                    foreach (var c in f.deck) Mix(c.id);
                }
                return h.ToString("x16");
            }
        }

        /// <summary>Écrit la sauvegarde (avec l'empreinte du moment). Null si cette partie ne se sauvegarde pas (essais).</summary>
        public string SaveText(string build)
        {
            if (Journal == null || !Journal.saveable) return null;
            Journal.build = build ?? "";
            Journal.lecteurFrequency = Lecteur != null ? Lecteur.Frequency : 2;
            Journal.check = Fingerprint();
            return Journal.Write();
        }

        /// <summary>
        /// Reprend une partie sauvegardée : une partie neuve avec la même graine et la même table, puis tous les gestes rejoués sans écran.
        /// Null (et la raison) si la sauvegarde ne se relit pas : autre version du jeu, ou empreinte différente à l'arrivée.
        /// </summary>
        public static ArcanaAuthority Resume(GameJournal j, string build, out string error)
        {
            error = null;
            if (j == null) { error = "pas de sauvegarde"; return null; }
            if (!string.IsNullOrEmpty(build) && !string.IsNullOrEmpty(j.build) && j.build != build) { error = "elle vient d'une autre version du jeu (" + j.build + ")"; return null; }
            // les réglages du moment de la partie, remis le temps de la construire
            bool g = GrandMapMode, cl = CluesEnabled, re = RelicScreens, co = CouncilScreens, ey = EyesMode, oc = OldChiefRules, of = OldFloors, sb = SoftBlows, bg = BagScreens;
            int pg = Pages, po = PagesOverride; List<string> rec = RecentEvents;
            ArcanaAuthority a;
            try
            {
                GrandMapMode = j.grandMap; CluesEnabled = j.clues; RelicScreens = j.relics; CouncilScreens = j.council; EyesMode = j.eyes;
                OldChiefRules = j.oldChief; OldFloors = j.oldFloors; SoftBlows = j.softBlows; BagScreens = j.bags;
                Pages = j.pages; PagesOverride = j.pagesOverride; RecentEvents = j.recentEvents;
                a = new ArcanaAuthority(j.seed, j.classes, j.names.Select(n => string.IsNullOrEmpty(n) ? null : n).ToList(), j.full, j.forcedPossessed);
            }
            finally
            {
                GrandMapMode = g; CluesEnabled = cl; RelicScreens = re; CouncilScreens = co; EyesMode = ey; OldChiefRules = oc; OldFloors = of; SoftBlows = sb; BagScreens = bg;
                Pages = pg; PagesOverride = po; RecentEvents = rec;
            }
            a.Lecteur.Frequency = j.lecteurFrequency;
            var saveEvents = EventsShownChanged; EventsShownChanged = null;   // la mémoire des événements ne compte pas deux fois ceux d'avant
            a._replaying = true;
            try
            {
                a._game.Start();
                a.Split(true, null, -1);
                foreach (string step in j.steps)
                {
                    a.Journal.steps.Add(step);
                    switch (step[0])
                    {
                        case 'S': a.Submit(GameJournal.ParseSubmit(step)); break;
                        case 'B': a.BotStep(int.Parse(step.Substring(2))); break;
                        case 'T': a.BallTimeout(); break;
                        case 'A': a.AutoBoss(); break;
                        case 'L': a.LiveFinish(step.Substring(2)); break;
                    }
                }
            }
            catch (Exception e) { error = "la relecture s'est arrêtée (" + e.Message + ")"; return null; }
            finally { a._replaying = false; EventsShownChanged = saveEvents; }
            a.Journal.build = j.build;
            if (!string.IsNullOrEmpty(j.check) && a.Fingerprint() != j.check) { error = "la partie relue n'arrive pas au même endroit"; return null; }
            a._shownCount = a._game.EventsShown.Count;
            return a;
        }

        public AuthorityUpdate Start()
        {
            _game.Start();
            return Split(true, null, -1);
        }

        /// <summary>La dernière intention acceptée de chaque joueur : la même, renvoyée et refusée, n'est qu'un doublon.</summary>
        private readonly Dictionary<int, string> _lastOk = new Dictionary<int, string>();

        public AuthorityUpdate Submit(PlayerIntent intent)
        {
            if (intent == null || !_players.Contains(intent.playerId)) return Split(false, "Joueur inconnu.", intent?.playerId ?? -1);
            _stirs++;
            if (!_replaying) Journal?.AddSubmit(intent);
            bool ok;
            try
            {
                FlowIntent fi = ToFlow(intent);
                ok = fi != null && _game.Apply(fi);
            }
            catch (Exception e) { return Split(false, "Action refusée : " + e.Message, intent.playerId); }
            string sig = intent.kind + "|" + intent.a + "|" + intent.b + "|" + intent.c + "|" + intent.d + "|" + intent.s1 + "|" + intent.s2;
            if (ok) { _lastOk[intent.playerId] = sig; return Split(true, null, intent.playerId); }
            AuthorityUpdate refused = Split(false, "Action refusée.", intent.playerId);
            refused.Duplicate = _lastOk.TryGetValue(intent.playerId, out string last) && last == sig;
            return refused;
        }

        /// <summary>
        /// Fait jouer un siège par le robot (siège vide, joueur absent). Renvoie null s'il n'a rien à faire.
        /// Le robot ne regarde que la vue de ce siège.
        /// </summary>
        public AuthorityUpdate BotStep(int seat)
        {
            if (_game.Phase == FlowPhase.Over) return null;
            // un mini-jeu en cours : les robots y jouent avec LiveTick ; en accéléré (Split), ils le finissent d'un coup, sinon la partie resterait là
            if (_game.LiveNow != null) return LiveRealTime || _replaying ? null : Split(true, null, seat);
            if (!_replaying) Journal?.AddBot(seat);
            // en combat et aux souvenirs : le joueur automatique du fil combat (plus fort) ; ailleurs : FlowBot
            if (_game.BotStep(seat, _botRng)) { _stirs++; return Split(true, null, seat); }
            FlowView v = _game.ViewFor(seat);
            FlowIntent it = FlowBot.Act(v, _botRng);
            if (it == null) return null;
            _stirs++;
            bool ok = _game.Apply(it);
            if (!ok && _game.Phase == FlowPhase.Combat)
                ok = _game.Apply(FlowIntent.Of(seat, it.Kind == FK.BossPlay ? FK.BossCommit : FK.EndTurn));
            if (!ok && _game.Phase == FlowPhase.Hotel) ok = _game.Apply(FlowIntent.Of(seat, FK.HotelReady));
            if (!ok && _game.Phase == FlowPhase.Fair) ok = _game.Apply(FlowIntent.Of(seat, FK.FairReady));
            return Split(ok, ok ? null : "Robot : action refusée.", seat);
        }

        /// <summary>Le décompte de la boule de voyance (demande de Loïc, 9 décembre au soir) : faux pour un test au clic qui prend son temps.</summary>
        public static bool BallTimer = true;
        /// <summary>Non nul tant que la boule attend le Chef : son clic, puis son nombre de pas (voir ArcanaGame.BallWaitKey).</summary>
        public string BallWaitKey => _game.BallWaitKey;
        /// <summary>La durée de l'attente en cours : 15 s pour toucher la boule, 30 s pour donner le nombre de pas (ArcanaGame.BallWaitSeconds).</summary>
        public int BallWaitSeconds => _game.BallWaitSeconds;
        /// <summary>Le Chef a laissé passer son temps (boule pas touchée, ou nombre de pas pas donné) : la table élit un autre Chef, sans lui
        /// (demande de Loïc du 13 décembre au soir). Null s'il n'y avait rien à faire.</summary>
        public AuthorityUpdate BallTimeout() { if (!_replaying) Journal?.AddBall(); return _game.BallTimeout() ? Split(true, null, -1) : null; }

        // ---------------------------------------------------------------- le Lecteur s'impatiente

        private int _stirs, _waitStirs = -1, _waitPhase = -1;   // gestes reçus depuis le début : tant que ça bouge, il ne dit rien
        private float _waitFrom, _idleSaidAt = -1000f;
        private bool _waitSaid;
        /// <summary>Secondes sans un geste avant que le Lecteur plaisante plus d'une fois sur « personne ne joue ».</summary>
        private const float IdleEvery = 300f;

        /// <summary>
        /// Un joueur que toute la table attend, une carte devant laquelle on hésite, un tribunal qui dure, ou plus rien qui bouge : le Lecteur finit
        /// par le dire. L'hôte l'appelle à chaque image (now : Time.unscaledTime ; robot : ce siège n'a pas de vrai joueur) et donne la phrase à
        /// tous ; null, presque toujours. Il ne dit que ce que montrent les pastilles à côté des noms : qui a fini, qui n'a pas fini.
        /// </summary>
        public AuthorityUpdate Impatience(float now, Func<int, bool> robot)
        {
            if (_stirs != _waitStirs || (int)_game.Phase != _waitPhase || now < BallClock.HoldUntil || _game.LiveNow != null)
            {
                _waitStirs = _stirs; _waitPhase = (int)_game.Phase; _waitFrom = now; _waitSaid = false;
                return null;
            }
            float quiet = now - _waitFrom;
            if (quiet < 15f || _game.Phase == FlowPhase.Over || (_waitSaid && (quiet < 90f || now - _idleSaidAt < IdleEvery))) return null;
            int real = 0, late = 0, who = -1;
            foreach (int p in _players)
            {
                if (robot != null && robot(p)) continue;
                real++;
                if (_game.Awaited(p)) { late++; who = p; }
            }
            if (late == 0) return null;   // ce sont les robots, ou l'écran, qu'on attend
            bool one = late == 1 && real > 1;   // les autres ont fini
            string key = null, variant = "";
            float after = 15f;
            switch (_game.Phase)
            {
                case FlowPhase.Combat: if (one) { key = "tour_dernier"; variant = _game.Run.Party[who].ClassId; after = 20f; } break;
                case FlowPhase.Reward: if (one) { key = "butin_lent"; after = 25f; } break;
                case FlowPhase.Event: if (one && _game.ViewFor(who).evt.stage == 0) key = "vote_lent"; break;
                case FlowPhase.Election: case FlowPhase.Place: if (one) key = "vote_lent"; break;
                case FlowPhase.GrandMap: key = one ? "vote_lent" : "carte_lente"; if (!one) after = 45f; break;
                case FlowPhase.Tribunal: if (real > 1) { key = "tribunal_long"; after = 75f; } break;
            }
            if (_waitSaid || key == null)
            {
                if (quiet < 90f || now - _idleSaidAt < IdleEvery || _game.Phase == FlowPhase.Tribunal) return null;
                key = "inactivite"; variant = ""; _idleSaidAt = now;
            }
            else if (quiet < after) return null;
            _waitSaid = true;
            Lecteur.Spoken sp = Lecteur?.Trigger(key, variant, -1);
            if (sp == null) return null;
            var u = new AuthorityUpdate { Ok = true, FromPlayer = -1 };
            foreach (int id in _players) u.EventsFor[id] = new List<EventLine> { SaidLine(sp) };
            return u;
        }

        /// <summary>kind « lecteur » : key = fichier son (Resources/Audio/VoixOff/key), text = sous-titre, amount = durée en dixièmes de seconde.</summary>
        private static EventLine SaidLine(Lecteur.Spoken sp) => new EventLine { kind = "lecteur", key = sp.id, text = sp.text, amount = (int)(sp.seconds * 10) };

        /// <summary>La table qui vient de perdre (les noms de ses sièges) : si elle relance une partie, le Lecteur la reconnaît.</summary>
        private static string _lastLost;
        private string Table => Journal == null ? "" : Journal.names.Count + ":" + string.Join("|", Journal.names);

        // ---------------------------------------------------------------- les événements en mini-jeux (Rules/Flow/LiveGame.cs)

        /// <summary>
        /// Vrai : celui qui tient la table appelle LiveTick à chaque image, et le mini-jeu se joue pour de bon. Faux (essais, captures, relecture
        /// en accéléré) : des robots le jouent d'un coup dès que tout le monde est prêt. Dans les deux cas le journal ne garde que le résultat.
        /// </summary>
        public bool LiveRealTime;
        /// <summary>Le temps entre deux images de la scène envoyées aux joueurs (quinze par seconde).</summary>
        public const float LiveEvery = 1f / 15f;
        private float _liveSend;

        /// <summary>Fait avancer le mini-jeu en cours. bots : les sièges sans joueur. send : il est temps d'envoyer sa scène à chacun (LiveViewFor).
        /// Rend une mise à jour quand il est fini, sinon null.</summary>
        public AuthorityUpdate LiveTick(float dt, ICollection<int> bots, out bool send)
        {
            send = false;
            LiveGame g = _game.LiveNow;
            if (g == null) return null;
            bool was = g.Over;
            g.Step(Math.Min(Math.Max(0f, dt), 0.25f), bots);
            _liveSend -= dt;
            if (_liveSend <= 0f || g.Over != was) { _liveSend = LiveEvery; send = true; }
            if (!g.Closed) return null;
            LiveFinish(g.Result.Encode());
            return Split(true, null, -1);
        }

        /// <summary>La scène du mini-jeu telle que ce joueur a le droit de la voir (null : aucun mini-jeu).</summary>
        public LiveV LiveViewFor(int player) => _game.LiveNow?.ViewFor(player);
        /// <summary>La main d'un joueur dans le mini-jeu : elle n'entre jamais dans la sauvegarde.</summary>
        public void LiveHand(int player, LiveInput i) { _game.LiveNow?.Input(player, i); }

        private void LiveFinish(string code)
        {
            if (_game.LiveNow == null) return;
            if (!_replaying) Journal?.AddLive(code);
            _game.LiveEnd(code);
        }

        /// <summary>Melchisédech joue seul son annonce (son joueur est absent ou trop lent).</summary>
        public AuthorityUpdate AutoBoss()
        {
            if (!_replaying) Journal?.AddAutoBoss();
            _game.AutoBoss();
            return Split(true, null, -1);
        }

        /// <summary>Tenue par l'hôte (table en ligne, partie solo) : vrai quand la même attente de la boule dure depuis « seconds » secondes
        /// (BallWaitSeconds : 15 s pour le clic, 30 s pour le nombre de pas).</summary>
        public sealed class BallClock
        {
            private string _key;
            private float _since;
            /// <summary>
            /// Heure (Time.unscaledTime) avant laquelle le décompte ne court pas : un film plein écran joue, ou l'intro de la partie dure encore
            /// (UI/FilmPlayer). Il repart de zéro ensuite : un Chef qui regarde le film ne perd pas sa place.
            /// </summary>
            public static float HoldUntil = -1f;
            public bool Due(string key, float now, int seconds = ArcanaGame.BallSeconds)
            {
                if (key == null || !BallTimer) { _key = null; return false; }
                if (key != _key) { _key = key; _since = now; return false; }
                if (now < HoldUntil) { _since = now; return false; }
                return now - _since >= seconds;
            }
        }

        private static int[] ParsePoints(string s)
        {
            if (string.IsNullOrEmpty(s)) return null;
            string[] parts = s.Split(',');
            var pts = new System.Collections.Generic.List<int>(parts.Length);
            foreach (string part in parts)
                if (int.TryParse(part, out int v)) pts.Add(v); else return null;
            return pts.Count >= 4 && pts.Count % 2 == 0 ? pts.ToArray() : null;
        }

        /// <summary>« Le Tri » : une courte liste de places, « 3,17 » (max : 8 ; le Grand Oubli en envoie une vingtaine). Rien de lisible : null.</summary>
        private static int[] ParsePlaces(string s, int max = 8)
        {
            if (string.IsNullOrEmpty(s)) return null;
            string[] parts = s.Split(',');
            if (parts.Length > max) return null;
            var r = new int[parts.Length];
            for (int k = 0; k < parts.Length; k++) if (!int.TryParse(parts[k], out r[k]) || r[k] < 0) return null;
            return r;
        }

        private FlowIntent ToFlow(PlayerIntent i)
        {
            int p = i.playerId;
            switch (i.Kind)
            {
                case IntentKind.Flow:
                    {
                        FlowIntent fi = FlowIntent.Of(p, (FK)i.a, i.b, i.c, i.d);
                        // un tracé sur la carte : ses points voyagent dans s1, « x,y,x,y… »
                        if (fi.Kind == FK.MapDraw) fi.pts = ParsePoints(i.s1);
                        // « Le Tri » : les cartes que le joueur sort en prenant un paquet (places dans son jeu ou dans le paquet)
                        if (fi.Kind == FK.TakeReward && !string.IsNullOrEmpty(i.s1)) fi.pts = ParsePlaces(i.s1);
                        // « Le Grand Oubli » : les places des cartes gardées (une vingtaine, jusqu'à 120)
                        if (fi.Kind == FK.Buy && !string.IsNullOrEmpty(i.s1)) fi.pts = ParsePlaces(i.s1, 120);
                        return fi;
                    }
                case IntentKind.PlayCard: return FlowIntent.Of(p, FK.PlayCard, i.a, i.b, i.c);
                case IntentKind.EndTurn: return FlowIntent.Of(p, FK.EndTurn);
                case IntentKind.TakeReward:
                    {
                        FlowView v = _game.ViewFor(p);
                        int idx = string.IsNullOrEmpty(i.s1) ? i.a : v.reward.offers.FindIndex(o => o.id == i.s1);
                        return idx < 0 ? null : FlowIntent.Of(p, FK.TakeReward, idx);
                    }
                case IntentKind.SkipReward: return FlowIntent.Of(p, FK.SkipReward);
                case IntentKind.ChoosePath: return FlowIntent.Of(p, FK.VotePath, i.a);
                case IntentKind.ChooseEvent:
                    {
                        FlowView v = _game.ViewFor(p);
                        // Le Marteau, vu par l'ancien panneau à choix : index = 3 × joueur puni + sanction
                        if (v.evt.stage == 1) return FlowIntent.Of(p, FK.Hammer, i.a / 3, i.a % 3);
                        if (i.a == ExtraOption) return FlowIntent.Of(p, FK.ExtraBallot);
                        return FlowIntent.Of(p, FK.VoteEvent, i.a);
                    }
                case IntentKind.ChooseCamp:
                    // ancien panneau à choix : 0 = quitter l'hôtel, 1 + n = améliorer la carte n du deck
                    return i.a <= 0 ? FlowIntent.Of(p, FK.HotelReady) : FlowIntent.Of(p, FK.HotelAction, 1, i.a - 1);
                case IntentKind.UsePower: return FlowIntent.Of(p, FK.UseVoice, i.a, i.b);
                case IntentKind.Vote: return FlowIntent.Of(p, FK.Accuse, i.a);
                default: return null;
            }
        }

        /// <summary>Dans l'ancien panneau à choix, l'option « bulletin en plus » du possédé.</summary>
        public const int ExtraOption = 99;

        private AuthorityUpdate Split(bool ok, string error, int fromPlayer)
        {
            if (!_replaying && !LiveRealTime && _game.LiveNow != null) LiveFinish(_game.LiveNow.PlayOut().Encode());
            var update = new AuthorityUpdate { Ok = ok, Error = error, FromPlayer = fromPlayer };
            List<FlowEvent> events = _game.Drain();
            if (_game.EventsShown.Count != _shownCount) { _shownCount = _game.EventsShown.Count; EventsShownChanged?.Invoke(_game.EventsShown); }
            // Le Lecteur : chaque occasion publique devient, ou non, une réplique. Décidé une fois, ici, pour toute la table.
            var said = new Dictionary<FlowEvent, Lecteur.Spoken>();
            foreach (FlowEvent e in events)
                if (e.kind == "voix_off")
                {
                    string key = e.key;
                    if (key == "partie_debut" && !_replaying) { if (_lastLost != null && _lastLost == Table) key = "partie_reprise"; _lastLost = null; }
                    Lecteur.Spoken sp = Lecteur?.Trigger(key, e.card, e.amount);
                    if (sp != null) said[e] = sp;
                }
            if (!_replaying && _game.Phase == FlowPhase.Over) _lastLost = _game.Run.Outcome == Deck.Rules.Arcana.RunOutcome.Table ? null : Table;
            foreach (int id in _players)
            {
                var lines = new List<EventLine>();
                foreach (FlowEvent e in events)
                {
                    if (!ArcanaGame.Visible(e, id)) continue;
                    if (e.kind == "voix_off")
                    {
                        if (said.TryGetValue(e, out Lecteur.Spoken sp)) lines.Add(SaidLine(sp));
                        continue;
                    }
                    lines.Add(new EventLine
                    {
                        kind = LegacyKind(e.kind), text = e.text, sourceId = e.actor, targetId = e.target, amount = e.amount, blocked = e.blocked,
                        key = e.key, vfx = e.vfx, card = e.card, hit = e.hit
                    });
                }
                update.EventsFor[id] = lines;
            }
            return update;
        }

        /// <summary>Les noms d'événements que l'écran de combat anime déjà.</summary>
        private static string LegacyKind(string kind)
        {
            switch (kind)
            {
                case "ArmorGained": return "Blocked";
                case "MarkApplied": return "Marked";
                default: return kind;
            }
        }

        // ---------------------------------------------------------------- vues

        public static string PhaseLabel(FlowView f)
        {
            switch ((FlowPhase)f.phase)
            {
                case FlowPhase.Map: return "Carte du chapitre";
                case FlowPhase.Combat: return f.combat.final ? "Combat final" : string.IsNullOrEmpty(f.combat.encounterName) ? "Combat" : f.combat.encounterName;
                case FlowPhase.Reward: return "Souvenirs";
                case FlowPhase.Event: return f.evt.title;
                case FlowPhase.Hotel: return "Carole Hotel";
                case FlowPhase.Tribunal: return "Le tribunal";
                case FlowPhase.Bag: return "Le Bagage";
                case FlowPhase.Fair: return "La Fête foraine du Diable";
                case FlowPhase.Live: return f.live.title;
                case FlowPhase.GrandMap: return "La carte";
                case FlowPhase.Election: return "L'élection du Chef";
                case FlowPhase.Lantern: return "La boule de voyance";
                case FlowPhase.Place: return string.IsNullOrEmpty(f.grid.title) ? "Un lieu" : f.grid.title;
                case FlowPhase.MapInfo: return string.IsNullOrEmpty(f.grid.title) ? "La carte" : f.grid.title;
                default: return "Fin";
            }
        }

        private static string LegacyPhase(FlowPhase p)
        {
            switch (p)
            {
                case FlowPhase.Map: return "PathChoice";
                case FlowPhase.Combat: return "Combat";
                case FlowPhase.Reward: return "Reward";
                case FlowPhase.Event: return "Event";
                case FlowPhase.Hotel: return "Camp";
                case FlowPhase.Tribunal: return "Vote";
                default: return "Over";
            }
        }

        public PlayerView ViewFor(int playerId)
        {
            FlowView f = _game.ViewFor(playerId);
            var phase = (FlowPhase)f.phase;
            var v = new PlayerView
            {
                playerId = playerId, hasFlow = true, flow = f, classId = f.classId, className = LegacyClass(f.classId),
                phase = LegacyPhase(phase), phaseLabel = PhaseLabel(f), chapter = f.chapterOrder + 1, chapterName = f.chapterName,
                corruption = f.dime, corruptionThreshold = f.dimeMax, over = phase == FlowPhase.Over,
                winner = phase == FlowPhase.Over ? f.over.title + ". " + f.over.text : "",
                isTraitor = f.possessed, hp = f.hp, maxHp = f.maxHp
            };
            foreach (SeatV s in f.seats)
            {
                v.seats.Add(new SeatView { playerId = s.player, className = LegacyClass(s.classId), ready = s.ready });
                if (s.player == playerId) v.heroName = s.name;
            }
            foreach (CardV c in f.deck)
                v.deck.Add(new DeckCardView { cardId = c.id, name = c.name, text = c.text, upgradable = c.upgradable, forgeable = c.upgradable });

            if (phase == FlowPhase.Combat) FillCombat(v, f);
            if (phase == FlowPhase.Reward)
            {
                v.rewardPending = !f.reward.done;
                foreach (CardV c in f.reward.offers)
                    v.rewardOffers.Add(new OfferView { cardId = c.id, name = c.name, text = c.text, cost = c.cost, cardClass = c.classId, cardType = TypeLabel(c.kind), picto = c.glyph });
            }
            if (phase == FlowPhase.Map)
            {
                v.pathPending = f.map.myVote < 0;
                for (int i = 0; i < f.map.options.Count; i++)
                {
                    NodeV n = f.map.nodes.FirstOrDefault(x => x.id == f.map.options[i]);
                    v.pathOptions.Add(new OptionView { index = i, label = n != null ? n.label : "?", text = "" });
                }
            }
            if (phase == FlowPhase.Event)
            {
                EventV e = f.evt;
                v.eventTitle = e.title; v.eventText = e.text;
                if (e.stage == 1)
                {
                    v.eventPending = e.judge == playerId;
                    v.eventText = e.judge == playerId ? "Tu tiens le Marteau. Qui frappes-tu, et comment ?" : "Le Marteau est levé. Tout le monde recule d'un pas.";
                    if (e.judge == playerId)
                        foreach (SeatV s in f.seats)
                        {
                            if (s.player == playerId) continue;
                            foreach (OptionV k in e.sanctions)
                                v.eventOptions.Add(new OptionView { index = s.player * 3 + k.index, label = k.label + " : " + s.name, text = k.text });
                        }
                }
                else
                {
                    v.eventPending = e.myVote == -2;
                    foreach (OptionV o in e.options) v.eventOptions.Add(new OptionView { index = o.index, label = o.label, text = o.text, allowed = o.allowed });
                    if (e.canExtra) v.eventOptions.Add(new OptionView { index = ExtraOption, label = "Bulletin en plus", text = e.extraLabel });
                }
            }
            if (phase == FlowPhase.Hotel)
            {
                v.campPending = !f.hotel.ready;
                v.campOptions.Add(new OptionView { index = 0, label = "Quitter l'hôtel", text = "Tu as dormi : +" + f.hotel.healAmount + " PV." });
                if (f.hotel.action < 0)
                    foreach (CardV c in f.deck)
                        if (c.upgradable) v.campOptions.Add(new OptionView { index = 1 + c.index, label = "Améliorer " + c.name, text = c.text });
            }
            if (phase == FlowPhase.Tribunal)
            {
                v.votePending = f.tribunal.myVote == -2;
                foreach (OptionV o in f.tribunal.candidates)
                    if (o.allowed) v.voteCandidates.Add(new OptionView { index = o.index, label = o.label, text = "" });
                v.voteCandidates.Add(new OptionView { index = -1, label = "Fiche blanche", text = "Tu n'accuses personne." });
            }
            return v;
        }

        private static string TypeLabel(string kind)
        {
            switch (kind)
            {
                case "attaque": return "Attaque";
                case "parade": return "Parade";
                case "pouvoir": return "Pouvoir";
                case "boss": return "Melchisedec";
                default: return "Malédiction";
            }
        }

        private static void FillCombat(PlayerView v, FlowView f)
        {
            CombatV c = f.combat;
            v.round = c.round; v.myUnitId = c.myHero; v.energy = c.iAmBoss ? c.bossEnergy : c.energy; v.maxEnergy = c.iAmBoss ? c.bossEnergyMax : c.maxEnergy;
            List<int> foeIds = c.foes.Where(x => x.alive).Select(x => x.id).ToList();
            // le prisonnier de Guantanamen est dans sa cellule : ni une carte ni une fiole ne l'atteint, on ne le propose donc jamais comme cible
            List<int> heroIds = c.heroes.Where(x => x.alive && !x.cell).Select(x => x.id).ToList();
            foreach (HeroV h in c.heroes)
            {
                v.heroes.Add(new UnitView
                {
                    id = h.id, playerId = h.player, name = h.name, hp = h.hp, maxHp = h.maxHp, block = h.armor, alive = h.alive, taunting = h.taunt,
                    endedTurn = h.ended, defId = LegacyClass(h.classId)
                });
                if (h.id != c.myHero) continue;
                v.drawCount = h.drawCount; v.discardCount = h.discardCount; v.endedTurn = h.ended; v.downed = !h.alive;
            }
            if (c.iAmBoss) { v.drawCount = c.bossDraw; v.discardCount = c.bossDiscard; v.endedTurn = !c.announcing; }
            foreach (FoeV m in c.foes)
            {
                var u = new UnitView
                {
                    id = m.id, name = m.name, hp = m.hp, maxHp = m.maxHp, block = m.armor, marks = m.marks.Sum(), alive = m.alive, intent = m.intentText, defId = m.foeId
                };
                if (m.alive && m.intents.Count > 0)
                {
                    IntentV it = m.intents[0];
                    u.intentValue = it.value; u.intentHits = it.hits; u.intentTarget = it.target;
                    switch (it.kind)
                    {
                        case "attaque": u.intentKind = "attaque"; break;
                        case "attaque_tous": u.intentKind = "attaque"; u.intentAll = true; break;
                        case "armure": u.intentKind = "defense"; break;
                        case "renfort": case "soin": u.intentKind = "bonus"; break;
                        case "inconnu": u.intentKind = "inconnue"; u.intentValue = 0; break;
                        default: u.intentKind = "malus"; break;
                    }
                }
                v.monsters.Add(u);
            }
            foreach (CardV card in c.iAmBoss ? c.bossHand : c.hand)
            {
                var cv = new CardView
                {
                    instanceId = card.index, cardId = card.id, name = card.name, text = string.IsNullOrEmpty(card.flavor) ? card.text : card.text + "\n<i><size=80%>" + card.flavor + "</size></i>", cost = card.cost, playable = card.playable,
                    targetKind = card.aim == 0 ? 0 : card.aim == 1 ? 1 : 2, cardClass = card.classId, cardType = TypeLabel(card.kind), picto = card.glyph
                };
                if (c.iAmBoss) { if (card.aim != 0) cv.validTargets.AddRange(heroIds); }
                else if (card.aim == 1) cv.validTargets.AddRange(foeIds);
                else if (card.aim == 2) cv.validTargets.AddRange(c.heroes.Where(x => !x.cell).Select(x => x.id));
                // « un autre héros » : jamais un allié tombé (les règles refusaient la carte, qui revenait en main sans un mot)
                else if (card.aim == 3) cv.validTargets.AddRange(c.heroes.Where(x => x.id != c.myHero && x.alive && !x.cell).Select(x => x.id));
                v.hand.Add(cv);
            }
            v.traitorCharges = c.voices;
            v.canUsePower = c.voices > 0 && !c.announcing;
            foreach (OptionV o in c.voiceOptions) v.powers.Add(new OptionView { index = o.index, label = o.label, text = o.text, allowed = o.allowed, targets = new List<int>(o.targets) });
        }
    }
}
