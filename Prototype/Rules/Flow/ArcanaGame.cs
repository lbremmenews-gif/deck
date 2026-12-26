using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules.Arcana;

namespace Deck.Rules.Flow
{
    /// Une partie entière, du tirage du possédé au combat final.
    /// Usage : AddPlayer × N, Start(), puis Apply(intention) pour chaque geste d'un joueur ;
    /// ViewFor(siège) donne ce que ce joueur a le droit de voir, Drain() le journal (à filtrer avec Visible).
    /// Les règles (combat, votes, Dîme, boutique du possédé, combat final) sont celles du fil combat
    /// (Deck.Rules.Arcana) : cette classe ne fait que les enchaîner.
    public sealed partial class ArcanaGame
    {
        public readonly ArcanaCatalog Cat;
        public readonly Rng Rng;
        public readonly FlowOptions Opt;
        public readonly ArcanaRun Run;

        public FlowPhase Phase { get; private set; }
        public int ChapterOrder { get; private set; }
        public bool Started { get; private set; }
        public readonly List<MapNode> Nodes = new List<MapNode>();
        public int Current { get; private set; }
        public ArcanaCombat Combat { get; private set; }
        public bool Final { get; private set; }
        /// La Révélation en duel (demande de Loïc du 12 décembre : le révélé combat avec son propre deck) : non nul pendant ce combat.
        /// Combat est alors le combat de la table (Duel.Table) ; le possédé révélé joue le sien (Duel.Solo).
        public ArcanaDuel Duel { get; private set; }
        /// Les sièges ne sont plus les héros du combat : au combat final et pendant une Révélation, le possédé a quitté la table.
        private bool Apart => Final || Duel != null;
        /// Pour les tests et les captures : impose le possédé du début (-1 : tirage au sort).
        public int ForcedPossessed = -1;

        private const int BossId = ArcanaCombat.BossPlayerId;
        private readonly List<FlowEvent> _events = new List<FlowEvent>();
        private readonly ArcanaCombat _describer;
        private int N => Run.Party.Count;
        private ChapterDef Chapter => FlowContent.Chapters[Opt.Chapters[ChapterOrder]];
        private bool LastChapter => ChapterOrder == Opt.Chapters.Count - 1;

        // carte
        private VoteSession _pathVote;
        private List<int> _pathOptions = new List<int>();
        private int[] _pathBallot = new int[0];
        private int _secretNode = -1;
        private int _fights;
        // combat
        private NodeKind _fightKind;
        // souvenirs
        private List<ArcanaCard>[] _offers = new List<ArcanaCard>[0];
        /// Les paquets montrés à chaque siège (gardés tels quels : PackOffers refait le tirage à chaque appel), et ce que chacun a pris.
        private List<CardPack>[] _packs = new List<CardPack>[0];
        private string[] _packTook = new string[0];
        private List<string>[] _packGone = new List<string>[0];
        private bool[] _rewardDone = new bool[0];
        private int _lastGold;
        private List<int> _lastBled = new List<int>(), _lastBack = new List<int>();   // le sang versé par ses propres cartes au dernier combat, et ce qui en est rendu
        private bool _thenHotel;
        // le trésor d'après combat (Encounter.Chest, Encounter.Insigne) : il s'ouvre une fois les souvenirs choisis
        private bool _treasureChest, _treasureInsigne, _inTreasure;
        private int _insigneNext;
        // événement
        private VoteEvent _ev;
        private VoteSession _evVote;
        private int[] _evBallot = new int[0];
        /// La Cène : le possédé a empoisonné son pain (décidé en secret pendant le vote, comme un événement de confiance).
        private bool _cenePoison;
        private bool _extraCast;
        private int _evStage;
        private bool _evSecret;
        private readonly List<string> _evLines = new List<string>();
        // le compte rendu du vote en images (EventCard) et, dans _evLines, où s'arrêtent les lignes qu'il montre déjà ; puis le compte rendu affiché
        private NoticeV _evCard, _noticeCard;
        private int _evMark;
        private readonly List<string> _usedEvents = new List<string>();
        // hôtel
        private sealed class ShopItem { public string Kind; public ArcanaCard Card; public Mention Mention; public Fiole Fiole; public int Price; public bool Sold; }
        /// Pour le simulateur : passages à l'hôtel (un par joueur), taille des decks et or à l'arrivée, Grands Oublis achetés et cartes oubliées.
        public int HotelSeatVisits, TrimsBought, TrimCut;
        public long HotelDeckSum, HotelGoldSum;
        private int[] _hotelAction = new int[0];
        private bool[] _hotelReady = new bool[0];
        private int[] _hotelHealed = new int[0];   // les PV vraiment rendus à chacun en arrivant
        private List<ShopItem>[] _shop = new List<ShopItem>[0];
        private bool _hotelBetween;
        /// Le Carole Hotel d'entre deux étages (après le Conseil), pas celui d'une case de la carte.
        public bool HotelBetween => _hotelBetween;
        // tribunal
        private Tribunal _trib;
        private bool _tribunalHeld;                 // sans la grande carte : un seul tribunal par partie, à la moitié du jeu (consigne du 7 décembre) ; sur la grande carte, un à chaque fin d'étage (14 décembre)
        private List<string> _chest;                // événement, étape 2 : les reliques du coffre ouvert
        private int[] _chestWish = new int[0];      // -2 pas encore dit, -1 peu importe, sinon index dans _chest
        private List<Relic> _insignes;              // événement, étape 3 : les insignes proposées
        private int _insigneFor = -1;
        private int _eventCardTier = -1;            // l'événement offre à chacun un écran de souvenirs de ce niveau
        private bool _fightAfterEvent;              // Le Pari : le combat attend la fin du vote
        private NodeKind _fightAfterKind;
        private int[] _tribBallot = new int[0];
        // le Bagage (avant le premier chemin)
        private bool[] _bagDone = new bool[0];
        // « L'Enlèvement » : le chapitre (ordre dans la partie) où l'ovni passe ; -1 : pas dans cette partie, ou déjà passé
        public const string AbductionId = "enlevement";
        public const string BackroomsId = "backrooms";
        /// « Le Jugement » (demande de Loïc du 10 décembre) : une fois par étage de la grande carte (ArcanaGame.Map.cs, EnterCase).
        public const string JudgementId = "jugement";
        /// Les événements rares : jamais dans le tirage ordinaire, ils sortent seulement quand la partie les doit (Enlèvement, Backrooms, Jugement).
        private static bool IsRare(string id) => id == AbductionId || id == BackroomsId || id == JudgementId;
        /// Les Backrooms : l'ordre des portes vu par chaque siège (les portes ne sont pas rangées pareil chez tout le monde).
        private int[][] _doorOrder;
        private int _abductChapter = -1;
        // souvenirs gagnés dans un choix personnel (Les Deux Casiers) : on ne montre pas qui choisit
        private bool _rewardHidden;
        private bool _rewardFight;   // cette récompense suit un combat (RewardV.fight)
        private List<int> _eventCardsFor;           // l'événement offre un écran de souvenirs à ces joueurs seulement (null : à tous)
        // compte rendu
        private int _noticeId;
        private string _noticeTitle = "";
        private List<string> _noticeLines = new List<string>();

        private readonly ulong _seed;

        public ArcanaGame(ArcanaCatalog cat, ulong seed, FlowOptions opt = null)
        {
            Cat = cat; _seed = seed; Rng = new Rng(seed); Opt = opt ?? FlowOptions.Full();
            Run = new ArcanaRun(cat, Rng);
            Run.Pages = Math.Max(0, Math.Min(ArcanaPages.Count, Opt.Pages));
            _describer = new ArcanaCombat(cat, new Rng(1));
            Phase = FlowPhase.Map;
        }

        public void AddPlayer(string classId, string name = null)
        {
            if (Started) throw new InvalidOperationException("La partie a commencé.");
            Run.AddPlayer(classId, name);
        }

        public void Start()
        {
            if (Started || N == 0) return;
            Started = true;
            foreach (HeroLoadout l in Run.Party) l.Gold = Opt.StartGold;
            Run.Eyes = Opt.Eyes && Opt.Grid;   // les trois yeux de Melchisédech (ArcanaGame.Eyes.cs)
            if (ForcedPossessed >= 0 && ForcedPossessed < N) Run.SetPossessed(ForcedPossessed); else Run.PickPossessed();
            Say("possession", "Melchisedec est entré en toi. Tu as mangé.", 1, Run.Possessed, "possession_traitre");
            for (int i = 0; i < N; i++)
                if (i != Run.Possessed) Say("possession", "L'un de vous a mangé. Ce n'est pas toi.", 1, i, "possession_loyal");
            Hush();
            Jingle("jingle_possession");
            EyesStart();
            InitClues();
            InitCouncil();
            // L'Enlèvement n'arrive qu'à peu près une partie sur cinq : s'il est dû, l'ovni passe dans la première moitié de la partie.
            if (Opt.Abduction && Cat.Events.ContainsKey(AbductionId) && Run.AbductionDue)
                _abductChapter = Rng.Next(Math.Max(1, (Opt.Chapters.Count + 1) / 2));
            WatchDecks();
            Narrate("partie_debut");
            if (GridOn) { Run.Steps = 0; Run.Walked = 0; }   // la grande carte : la force des anges et les paquets suivent les pas
            if (Opt.Bags) StartBags(); else EnterChapter(0);
        }

        // ================= Le Bagage =================
        // Avant le premier chemin, chacun choisit un bonus de départ parmi ceux qu'on lui propose (demande de Loïc du 8 décembre :
        // « on peut au début choisir des bonus comme dans Slay the Spire pour construire un deck »). Tous en même temps ; public une fois pris.

        private void StartBags()
        {
            Phase = FlowPhase.Bag;
            _bagDone = new bool[N];
            for (int i = 0; i < N; i++) if (Run.BagOffers(i).Count == 0) _bagDone[i] = true;
            if (_bagDone.All(d => d)) { EnterChapter(0); return; }
            if (Opt.AutoBags) { AutoBags(); return; }
            Say("bagage", "Avant de partir, chacun choisit un bagage.", 0, -1, "bagage");
            Narrate("bagage");
        }

        /// Chaque siège qui n'a pas encore choisi prend le bagage que prendrait un robot. Pour les tests, les captures,
        /// et un écran de jeu qui n'a pas encore l'écran du Bagage (FlowOptions.AutoBags).
        public void AutoBags()
        {
            UpSource from = UpgradeSource();
            for (int i = 0; i < N && Phase == FlowPhase.Bag; i++)
                if (!_bagDone[i]) BotStep(i, Rng);
            NoteUpgrades(from);
        }

        private bool BagIntent(FlowIntent it)
        {
            int p = it.player;
            if (it.Kind != IntentKind.Bag || p >= _bagDone.Length || _bagDone[p]) return false;
            List<StartBonus> offers = Run.BagOffers(p);
            if (it.a < 0 || it.a >= offers.Count) return false;
            if (!Run.TakeBag(p, offers[it.a].Id)) return false;
            _bagDone[p] = true;
            if (!_bagDone.All(d => d)) return true;
            // on ne dit qu'à la fin qui a pris quoi : le dernier à choisir est souvent le possédé, qui lisait son rôle (Hush)
            for (int i = 0; i < N; i++) if (BagNameOf(i).Length > 0) Say("bagage", NameOf(i) + " prend « " + BagNameOf(i) + " ».", 0, -1, "bagage_pris");
            EnterChapter(0);
            return true;
        }

        private BagOfferV BagOf(StartBonus b, int index)
        {
            var o = new BagOfferV
            {
                index = index, id = b.Id, kind = b.Kind.ToString().ToLowerInvariant(), name = b.Name, text = b.Text ?? "",
                style = b.Style != null && Cat.Styles.TryGetValue(b.Style, out StyleInfo st) ? st.Name : "", remove = b.Remove, upgrades = b.Upgrades
            };
            for (int i = 0; i < b.Cards.Count; i++) o.cards.Add(CardOf(Cat.Cards[b.Cards[i]], i));
            if (b.RelicId != null && Cat.Relics.TryGetValue(b.RelicId, out Relic r)) { o.hasRelic = true; o.relic = RelicOf(r, true); }
            return o;
        }

        /// Le bagage pris par ce joueur (son nom), vide tant qu'il n'a pas choisi.
        private string BagNameOf(int seat)
        {
            string id = Run.Party[seat].Bag;
            if (id == null) return "";
            StartBonus b = Run.BagOffers(seat).FirstOrDefault(o => o.Id == id);
            return b != null ? b.Name : "";
        }

        // ================= Journal =================

        private void Say(string kind, string text, int vis = 0, int forPlayer = -1, string key = "")
            => _events.Add(new FlowEvent { kind = kind, text = text ?? "", vis = vis, forPlayer = forPlayer, key = key ?? "" });

        /// La voix off : l'écran joue la réplique « key » (les textes et les sons viennent du fil audio).
        /// Une occasion de parler pour le Lecteur. L'hôte décide s'il parle et quelle réplique (voir Lecteur, côté hôte).
        /// amount = repère du tour de combat (une réplique au plus par tour), -1 hors combat ; card = bête concernée, ou précision (« public »,
        /// « deux »…) : une fois sur deux, le Lecteur prend la phrase propre à cette variante, s'il en a une.
        private void Narrate(string key, string variant = "")
            => _events.Add(new FlowEvent { kind = "voix_off", key = key, card = variant ?? "",
                amount = Phase == FlowPhase.Combat && Combat != null ? _fights * 100 + Combat.Round : -1 });
        /// Un jingle joué une fois par-dessus la musique (jingle_possession, jingle_victoire, jingle_defaite, jingle_verdict).
        private void Jingle(string key) => Say("jingle", "", 0, -1, key);
        private string ClassOf(int heroId)
        {
            HeroUnit h = Combat?.Heroes.FirstOrDefault(x => x.Id == heroId);
            return h != null && h.Class != null ? h.Class.Id ?? "" : "";
        }

        public List<FlowEvent> Drain()
        {
            var l = new List<FlowEvent>(_events);
            _events.Clear();
            return l;
        }

        public static bool Visible(FlowEvent e, int player) => e.vis == 0 || (e.vis == 1 && e.forPlayer == player) || (e.vis == 2 && e.forPlayer != player);

        /// Le possédé démasqué au tribunal ou au Jugement est délivré : tous les écrans jouent le film de la Délivrance
        /// (une version par table et par démasqué), qui ne montre jamais le nouvel hôte. Pas pour la Révélation battue en combat.
        public const string DeliveranceFilm = "film_delivrance";
        private void Deliverance(int freed) { if (freed >= 0) _events.Add(new FlowEvent { kind = DeliveranceFilm, text = "", vis = 0, target = freed }); }

        /// Melchisédech change d'âme au vu de tous (tribunal, Jugement, Révélation vaincue) : chacun lit en secret s'il est le nouvel hôte, et tous
        /// voient la cinématique, de la même durée. was : celui qu'il quitte.
        private void TellPossession(int was)
        {
            for (int i = 0; i < N; i++)
                Say("possession", i != Run.Possessed ? "Melchisedec est entré dans une autre âme. Ce n'est pas toi."
                    : i == was ? "Melchisedec revient en toi. Tu as mangé, encore." : "Melchisedec est entré en toi. Tu as mangé.",
                    1, i, i == Run.Possessed ? "possession_traitre" : "possession_loyal");
            Hush();
        }

        private void Notice(string title, IEnumerable<string> lines)
        {
            _noticeId++;
            _noticeTitle = title;
            _noticeCard = null;
            _noticeTiles.Clear();
            _noticeSub = "";
            _noticeLines = lines.Where(s => !string.IsNullOrEmpty(s)).ToList();
            Record(title, _noticeLines);
        }

        /// Écrit un compte rendu au journal de la partie et aux minutes du Conseil, sans l'ouvrir à l'écran.
        private void Record(string title, List<string> lines)
        {
            foreach (string s in lines) Say("compte_rendu", s);
            // le Conseil relit les comptes rendus du chapitre (événements, épreuves) pour en débattre
            if (Phase != FlowPhase.Council && Phase != FlowPhase.Vigil && Phase != FlowPhase.Tribunal && title != "Le trésor")
            {
                _minutes.Add(new NoticeV { id = _noticeId, title = title, lines = new List<string>(lines) });
                if (_minutes.Count > MinutesKept) _minutes.RemoveAt(0);
            }
        }

        // ================= Carte du chapitre =================

        private static readonly float[][] Rows =
        {
            new[] { 560f }, new[] { 380f, 720f }, new[] { 300f, 540f, 800f }, new[] { 400f, 700f }, new[] { 320f, 560f, 820f }, new[] { 560f }
        };

        private static readonly int[][] Links =
        {
            new[] { 0, 0, 1, 0 }, new[] { 0, 0, 1, 1 }, new[] { 1, 0, 2, 0 }, new[] { 1, 0, 2, 1 }, new[] { 1, 1, 2, 1 }, new[] { 1, 1, 2, 2 },
            new[] { 2, 0, 3, 0 }, new[] { 2, 1, 3, 0 }, new[] { 2, 1, 3, 1 }, new[] { 2, 2, 3, 1 }, new[] { 3, 0, 4, 0 }, new[] { 3, 0, 4, 1 },
            new[] { 3, 1, 4, 1 }, new[] { 3, 1, 4, 2 }, new[] { 4, 0, 5, 0 }, new[] { 4, 1, 5, 0 }, new[] { 4, 2, 5, 0 }
        };

        private void EnterChapter(int order)
        {
            if (GridOn) { GridStart(); return; }   // la grande carte : plus de chapitres
            ChapterOrder = order;
            Run.Chapter = Opt.ChapterEncounters ? Opt.Chapters[order] + 1 : 0;
            BuildMap();
            ResetChapterTally();
            _fights = 0;
            Say("chapitre", Chapter.Name.ToUpperInvariant() + ". " + Chapter.Subtitle, 0, -1, "chapitre_" + Chapter.Id);
            Narrate("chapitre_" + Chapter.Id);
            BackToMap();
        }

        private void BuildMap()
        {
            Nodes.Clear();
            _strokes.Clear();
            var kinds = new List<NodeKind>[]
            {
                new List<NodeKind> { NodeKind.Start },
                new List<NodeKind> { NodeKind.Combat, NodeKind.Combat },
                new List<NodeKind> { NodeKind.Mystery, NodeKind.Combat, NodeKind.Hotel },
                new List<NodeKind> { NodeKind.Elite, NodeKind.Mystery },
                new List<NodeKind> { NodeKind.Hotel, NodeKind.Combat, NodeKind.Mystery },
                new List<NodeKind> { NodeKind.Boss }
            };
            var ids = new int[6][];
            for (int c = 0; c < 6; c++)
            {
                Rng.Shuffle(kinds[c]);
                ids[c] = new int[Rows[c].Length];
                for (int j = 0; j < Rows[c].Length; j++)
                {
                    ids[c][j] = Nodes.Count;
                    Nodes.Add(new MapNode { Id = Nodes.Count, Column = c, Row = Rows[c][j], Kind = kinds[c][j] });
                }
            }
            foreach (int[] l in Links) Nodes[ids[l[0]][l[1]]].Next.Add(ids[l[2]][l[3]]);
            // La Main : le sous-boss. Elle barre toute une colonne du chemin, on ne la contourne pas.
            // Partie complète : la première étape du ciel qui a une rencontre « main » (le quatrième, juste après le tribunal).
            // Partie courte : à la place de l'élite de l'avant-dernier chapitre.
            int handColumn = FlowContent.HandColumn(Cat, Opt.Chapters[ChapterOrder], ChapterOrder, Opt.Chapters.Count, Opt.ChapterEncounters);
            if (handColumn > 0)
                foreach (int id in ids[handColumn]) { Nodes[id].Kind = NodeKind.Elite; Nodes[id].Hand = true; }
            // la zone secrète : une étape cachée, juste avant le gardien
            _secretNode = Nodes.Count;
            var secret = new MapNode { Id = _secretNode, Column = 4, Row = 856f, Kind = NodeKind.Secret, Hidden = true };
            secret.Next.Add(ids[5][0]);
            Nodes.Add(secret);
            foreach (int id in ids[4]) Nodes[id].Next.Add(_secretNode);
            Current = ids[0][0];
            Nodes[Current].Visited = true;
        }

        private void BackToMap()
        {
            if (GridOn) { GridResume(); return; }   // la grande carte : on revient sur sa case
            Phase = FlowPhase.Map;
            Combat = null; Final = false; Duel = null;
            _pathOptions = Nodes[Current].Next.Where(id => !Nodes[id].Hidden).ToList();
            _pathVote = new VoteSession(VoteMode.Public, _pathOptions.Count, Enumerable.Range(0, N), Run.Possessed) { TieBreaker = Chief };
            _pathBallot = Enumerable.Repeat(-1, N).ToArray();
        }

        private bool VotePath(int p, int option)
        {
            if (_pathVote == null || !_pathVote.Cast(p, option)) return false;
            _pathBallot[p] = option;
            if (!_pathVote.Complete) return true;
            VoteResult r = _pathVote.Resolve(Rng);
            int distinct = _pathBallot.Distinct().Count();
            if (r.Tie) { Say("vote", r.BrokenByChief ? "Égalité. Le Chef tranche : " + NameOf(Chief) + " choisit le chemin." : "Égalité. Le sort décide."); Narrate("vote_egalite"); }
            else if (distinct > 1) Narrate("vote_desaccord");
            int node = _pathOptions[r.Winner];
            if (Nodes[node].Kind == NodeKind.Secret) Say("vote", "La table fait le détour.");
            EnterNode(node);
            return true;
        }

        private void EnterNode(int id)
        {
            Current = id;
            MapNode n = Nodes[id];
            n.Visited = true;
            switch (n.Kind)
            {
                case NodeKind.Combat:
                case NodeKind.Elite:
                    {
                        // Le Pari se propose juste avant un combat : la table mise sur des anges plus forts pour de meilleurs souvenirs
                        string wager = Opt.WagerOdds > 0 && _fights >= 1 && !n.Hand ? Cat.Events.Keys.FirstOrDefault(e => Cat.Events[e].BeforeCombat && Run.CanOffer(Cat.Events[e])) : null;
                        if (wager != null && Rng.Next(Opt.WagerOdds) == 0) { _fightAfterEvent = true; _fightAfterKind = n.Kind; StartEvent(false, wager); }
                        else StartCombat(n.Kind);
                        break;
                    }
                case NodeKind.Boss:
                    // l'ovni n'a trouvé aucun mystère sur le chemin de ce chapitre : il passe juste avant le gardien
                    if (AbductionNow()) { _abductChapter = -1; _fightAfterEvent = true; _fightAfterKind = n.Kind; StartEvent(false, AbductionId); }
                    else StartCombat(n.Kind);
                    break;
                case NodeKind.Mystery:
                    // « L'Enlèvement » prend la place du premier mystère du chapitre tiré au départ
                    if (AbductionNow()) { _abductChapter = -1; StartEvent(false, AbductionId); }
                    else StartEvent(false);
                    break;
                case NodeKind.Secret:
                    StartEvent(true);
                    break;
                case NodeKind.Hotel:
                    StartHotel(false);
                    break;
                default:
                    BackToMap();
                    break;
            }
        }

        /// Vrai si l'ovni doit passer maintenant : l'Enlèvement est dû dans cette partie, on est arrivé au chapitre tiré (ou plus loin), et il n'est pas encore sorti.
        private bool AbductionNow() => _abductChapter >= 0 && ChapterOrder >= _abductChapter && !Final
            && Cat.Events.TryGetValue(AbductionId, out VoteEvent ab) && Run.CanOffer(ab);

        /// Un événement du tirage ordinaire : tout sauf l'Enlèvement, qui ne sort que s'il est dû (une partie sur cinq).
        /// Les événements qui paient en pistes (Les Archives, Les Deux Casiers, Le Trou de Serrure) attendent qu'un combat ait été joué :
        /// avant, la Taupe n'a rien à dire.
        private bool InDraw(string id)
        {
            if (IsRare(id) || IsCurio(id)) return false;   // les Curiosités ne sortent que sur leurs cases (ArcanaGame.Curios.cs)
            VoteEvent ev = Cat.Events[id];
            if (PaysClues(ev) && (!CluesOn || _fightLogs.Count == 0)) return false;
            return true;
        }

        /// Pas vu aux parties d'avant (FlowOptions.RecentEvents, tenu par l'hôte).
        private bool Fresh(string id) => Opt.RecentEvents == null || !Opt.RecentEvents.Contains(id);

        /// Les événements complotistes (11 décembre). Loïc, 19 décembre : « j'ai l'impression qu'il n'y a pas les événements
        /// conspirationnistes, les nouveaux qu'on a faits. Je veux vraiment les voir dans le jeu. » Ils étaient bien dans le tirage, mais
        /// noyés : 17 sur 39, pour moins de trois mystères ordinaires par partie. Tant qu'il en reste un que la table n'a pas vu, un mystère
        /// ordinaire sur ComplotPercent % en tire un (0 : le tirage d'avant, sans préférence ; le test au clic le garde pour ses graines).
        public static readonly string[] ComplotIds = { "mur_glace", "agartha", "pole", "ile", "reptiliens", "terre_plate", "illuminati", "trainees", "lune",
            "pigeons", "agents", "pyramides", "nibiru", "chapeau_alu", "dome", "triangle", "templiers",
            // les Pages du Livre (20 décembre) : ils ne sortent que si leur page est ouverte
            "atlantide", "phalene", "cercle" };
        public static int ComplotPercent = 75;
        /// Un mystère ordinaire sur PagePercent % tire un événement d'une Page du Livre que la table n'a pas encore vu (0 : sans préférence).
        public static int PagePercent = 60;
        public static bool IsComplot(string id) => Array.IndexOf(ComplotIds, id) >= 0;

        /// Ce que l'hôte retient d'une partie à l'autre : les EventMemory derniers événements vus. Une partie en montre sept ou huit depuis qu'un
        /// événement sur deux se joue (25 décembre : cinq mini-jeux, le reste au catalogue) : la mémoire en garde huit parties, comme avant.
        public const int EventMemory = 60;
        /// Tous déjà vus : on tire parmi ceux-là, les plus anciens de la mémoire.
        public const int OldestEvents = 6;
        /// La mémoire de l'hôte après une partie : l'ancienne, plus les événements de cette partie (les plus récents à la fin), coupée à « keep ».
        public static List<string> Remember(IEnumerable<string> before, IEnumerable<string> shown, int keep = EventMemory)
        {
            var l = new List<string>(before ?? Enumerable.Empty<string>());
            foreach (string id in shown ?? Enumerable.Empty<string>()) { l.Remove(id); l.Add(id); }
            if (l.Count > keep) l.RemoveRange(0, l.Count - keep);
            return l;
        }

        private readonly List<string> _eventsShown = new List<string>();
        /// Les événements du tirage ordinaire sortis dans cette partie, dans l'ordre : l'hôte les garde pour la partie suivante (FlowOptions.RecentEvents).
        public IReadOnlyList<string> EventsShown => _eventsShown;

        private static bool PaysClues(VoteEvent ev) => ev.Options.Any(o => o.Effects.Any(f => f.Op == EvOp.Clue || f.Op == EvOp.ClueOne));

        // ================= Combat =================

        private int HeroOf(int seat) => Apart && Run.FinalSeats != null ? Run.FinalSeats[seat] : seat;

        /// Le combat où joue ce siège, et son héros dans ce combat. Pendant une Révélation, le révélé joue dans le sien (Duel.Solo),
        /// avec son deck ; tous les autres, et tout le reste du jeu, dans Combat.
        private ArcanaCombat CombatOf(int seat, out int hero)
        {
            hero = HeroOf(seat);
            if (Duel != null && hero == BossId) { hero = Duel.Rogue.Id; return Duel.Solo; }
            return Combat;
        }

        private int SeatOf(int who)
        {
            if (!Apart || Run.FinalSeats == null) return who;
            if (who == BossId) return Run.Possessed;
            return Array.IndexOf(Run.FinalSeats, who);
        }

        private void StartCombat(NodeKind kind)
        {
            _fightKind = kind;
            Phase = FlowPhase.Combat;
            int ci = Opt.Chapters[ChapterOrder];
            if (kind == NodeKind.Boss && LastChapter)
            {
                Combat = Run.StartFinal();
                Final = Run.FinalSeats != null && Combat.Boss != null;
                Narrate("combat_final");
            }
            else
            {
                bool hand = Current >= 0 && Current < Nodes.Count && Nodes[Current].Hand;
                string slot = kind == NodeKind.Boss ? "boss" : kind == NodeKind.Elite ? "elite" : (_fights == 0 ? "a" : "x");
                if (hand)
                {
                    Say("main", "La main qui poussait vos pions ne les pousse plus. Elle s'abat sur le chemin.", 0, -1, "main_s_abat");
                    Combat = Run.StartCombat(FlowContent.HandEncounter(Cat, ci, Opt.ChapterEncounters));
                }
                else Combat = Run.StartCombat(FlowContent.Encounter(Cat, ci, slot, Rng, Opt.ChapterEncounters));
                Final = false;
                if (Run.Objective != null && Run.Possessed >= 0)
                    Say("objectif", "Ton objectif secret : " + Run.Objective.Name + ". " + Run.Objective.Text, 1, Run.Possessed);
                Narrate(hand ? "main_s_abat" : kind == NodeKind.Boss ? "gardien_" + Chapter.Id : kind == NodeKind.Elite ? "combat_elite" : Run.Fights == 1 ? "premier_combat" : "combat_debut");
            }
            _fights++;
            ApplyWatch();
            Pump();
        }

        private bool CombatIntent(FlowIntent it)
        {
            if (Combat == null || Combat.Over) return false;
            ArcanaCombat k = CombatOf(it.player, out int hero);
            if (k.Over) return false;
            bool ok = false;
            switch (it.Kind)
            {
                case IntentKind.PlayCard: ok = hero != BossId && k.Play(hero, it.a, it.b, it.c); break;
                case IntentKind.EndTurn: ok = hero != BossId && EndTurnOf(k, it.player, hero); break;
                case IntentKind.ResumeTurn: ok = hero != BossId && ResumeTurnOf(k, it.player, hero); break;
                case IntentKind.UseVoice: ok = hero != BossId && it.a >= 0 && it.a <= (int)(EyesOn ? ShadowOp.OeilReveil : ShadowOp.Malefice) && k.UseVoice(hero, (ShadowOp)it.a, it.b); if (ok) NoteVoice(it.player, 1); break;
                case IntentKind.UseFiole: ok = hero != BossId && k.UseFiole(hero, it.a, it.b); break;
                case IntentKind.BossPlay: ok = hero == BossId && k.BossPlayCard(it.a, it.b, it.c == 1); break;
                case IntentKind.BossCommit: ok = hero == BossId && k.BossCommit(); break;
            }
            Pump();
            return ok;
        }

        /// Un pas de robot pour ce siège, avec le joueur automatique du fil combat (il joue mieux que FlowBot, qui ne voit que sa vue).
        /// Ne sert qu'à remplir une table : le robot est du côté de l'hôte. Rend faux quand ce n'est pas à lui de jouer ici
        /// (hors combat et hors souvenirs) : l'appelant se rabat alors sur FlowBot.
        public bool BotStep(int seat, Rng rng)
        {
            UpSource from = UpgradeSource();
            bool ok = BotPlay(seat, rng);
            NoteUpgrades(from);
            return ok;
        }

        private bool BotPlay(int seat, Rng rng)
        {
            if (!Started || seat < 0 || seat >= N) return false;
            if (GridPhase) return false;   // les phases de la grande carte se jouent par la vue (GridBot)
            if (GridBotReveal(seat)) return true;
            BotStyle st = seat == Run.Possessed ? BotStyle.Traitre : BotStyle.Coordonne;
            if (Phase == FlowPhase.Combat && Combat != null && !Combat.Over)
            {
                ArcanaCombat k = CombatOf(seat, out int hero);
                if (k != Combat) st = BotStyle.Coordonne;   // le révélé ne se cache plus : il joue son deck de son mieux
                if (k.Over) return false;
                if (hero == BossId)
                {
                    if (!k.Announcing) return false;
                    ArcanaBot.PlayBoss(k, rng);
                    if (k.Announcing) k.BossCommit();
                    Pump();
                    return true;
                }
                if (k.Announcing) return false;
                HeroUnit h = k.Heroes.FirstOrDefault(x => x.Id == hero);
                if (h == null || !h.Alive || h.Ended) return false;
                // Enfermé par l'Index de la Main : il attend que la table le libère (il pourra alors jouer dans le même tour).
                // Son tour finit tout seul avec celui du dernier héros libre ; s'il n'en reste aucun, il le finit lui-même.
                if (h.Jailed > 0 && k.Heroes.Any(x => x != h && x.Alive && !x.Ended && x.Jailed == 0)) return false;
                int voices = h.Voices;
                if (st == BotStyle.Traitre && k == Combat) EyesBot(k, h, rng);   // les trois yeux : ses yeux de combat
                if (!ArcanaBot.PlayOne(k, hero, st, rng)) EndTurnOf(k, seat, hero);
                if (h.Voices < voices) NoteVoice(seat, voices - h.Voices);
                Pump();
                return true;
            }
            if (Phase == FlowPhase.Reward && seat < _packs.Length && _packs[seat] != null && !_rewardDone[seat] && _packs[seat].Any(p => p.Cards.Count > 1))
            {
                // Des paquets entiers : le robot prend celui dont les cartes lui plaisent le plus.
                CardPack best = ArcanaBot.PickPack(_packs[seat], Run.Party[seat], st, rng);
                // deck sans limite (11 déc.) : rien ne sort, le robot passe un paquet qui délaierait son deck
                if (ArcanaBot.SkipPacks && ArcanaBot.BetterSkipped(Cat, best, Run.Party[seat], st)) best = null;
                int at = best == null ? -1 : _packs[seat].IndexOf(best);
                return Apply(at >= 0 ? FlowIntent.Of(seat, IntentKind.TakeReward, at) : FlowIntent.Of(seat, IntentKind.SkipReward));
            }
            if (Phase == FlowPhase.Reward && seat < _offers.Length && _offers[seat] != null && !_rewardDone[seat])
            {
                ArcanaCard pick = ArcanaBot.PickReward(_offers[seat], Run.Party[seat], st, rng);
                int idx = pick == null ? -1 : _offers[seat].IndexOf(pick);
                return Apply(idx >= 0 ? FlowIntent.Of(seat, IntentKind.TakeReward, idx) : FlowIntent.Of(seat, IntentKind.SkipReward));
            }
            if (Phase == FlowPhase.Bag && seat < _bagDone.Length && !_bagDone[seat])
            {
                List<StartBonus> offers = Run.BagOffers(seat);
                StartBonus pick = ArcanaBot.PickBag(offers, st, rng);
                return pick != null && Apply(FlowIntent.Of(seat, IntentKind.Bag, offers.IndexOf(pick)));
            }
            return false;
        }

        /// <summary>
        /// Vrai si ce siège a encore un geste à faire dans le tour de combat en cours : héros debout, libre, qui n'a pas fini son tour,
        /// hors de l'annonce de Melchisédech. Les robots attendent que les vrais joueurs aient fini avant de jouer, pour que l'ordre
        /// se voie : les joueurs, puis les robots, puis les anges (retour des bêta-testeurs du 11 décembre : en solo, les anges
        /// frappaient « avant que les robots jouent leurs cartes » : les robots jouaient au début de la manche, avant même le joueur).
        /// </summary>
        public bool SeatCanAct(int seat)
        {
            if (!Started || seat < 0 || seat >= N || Phase != FlowPhase.Combat || Combat == null || Combat.Over) return false;
            ArcanaCombat k = CombatOf(seat, out int hero);
            if (hero == BossId || k.Over || k.Announcing) return false;
            HeroUnit h = k.Heroes.FirstOrDefault(x => x.Id == hero);
            return h != null && h.Alive && !h.Ended && h.Jailed == 0;
        }

        /// Fait jouer à la place de Melchisédech quand son joueur est absent (ou un robot).
        public void AutoBoss()
        {
            if (Duel != null)
            {
                // la Révélation : son tour entier, avec son deck (une carte à la fois, pour que la table les lise dans l'ordre)
                int guard = 0;
                while (Phase == FlowPhase.Combat && Duel != null && !Duel.Over && Duel.RogueTurn && guard++ < 120)
                {
                    if (!ArcanaBot.PlayOne(Duel.Solo, Duel.Rogue.Id, BotStyle.Coordonne, Rng)) EndTurnOf(Duel.Solo, _gRevealer, Duel.Rogue.Id);
                    Pump();
                }
                return;
            }
            if (Phase != FlowPhase.Combat || Combat == null || !Combat.Announcing) return;
            ArcanaBot.PlayBoss(Combat, Rng);
            if (Combat.Announcing) Combat.BossCommit();
            Pump();
        }

        private void Pump()
        {
            ArcanaCombat k = Combat;
            if (k == null) return;
            if (Duel != null) PumpDuel();
            else foreach (ArcanaEvent e in k.Drain()) PumpEvent(k, e);
            EyesLog(k);
            if (k.Over && Phase == FlowPhase.Combat) EndCombat();
        }

        /// La Révélation en duel : deux combats, deux journaux. La table lit le sien, le révélé lit le sien (leurs identifiants ne sont
        /// pas les mêmes : pour lui, les héros d'en face sont des ennemis). Chacun reçoit en plus la carte que l'autre camp vient de jouer.
        /// vis = 2 : tout le monde sauf forPlayer.
        private void PumpDuel()
        {
            ArcanaDuel d = Duel;
            List<ArcanaEvent> a = d.Table.Drain(), b = d.Solo.Drain();
            int i = 0, j = 0, rogue = _gRevealer;
            while (i < a.Count || j < b.Count)
            {
                bool table = j >= b.Count || (i < a.Count && a[i].Seq <= b[j].Seq);
                ArcanaEvent e = table ? a[i++] : b[j++];
                if (e.Visibility == Visibility.HostOnly) continue;
                if (table)
                {
                    int from = _events.Count;
                    PumpEvent(d.Table, e);
                    // un coup du révélé sur un héros de la table : la table voit le coup de sa carte, comme celui d'un héros, plus un coup
                    // de la Main du Paradis (retour de Loïc du 13 décembre)
                    if (e.Kind == AEvent.Damaged && e.Actor >= 0 && d.Table.Foe(e.Actor) == d.Body && d.Table.Hero(e.Target) != null && from < _events.Count && _events[from].kind == "Damaged")
                        _events[from].hit = RogueHitName(d, b, j);
                    // le révélé n'est pas à cette table : il ne lit pas ces lignes (le Lecteur, lui, parle pour tout le monde)
                    for (int n = from; n < _events.Count; n++)
                        if (_events[n].vis == 0 && _events[n].kind != "voix_off") { _events[n].vis = 2; _events[n].forPlayer = rogue; }
                    if (e.Kind == AEvent.CardPlayed && e.Visibility == Visibility.Public && e.Actor >= 0 && e.Actor < d.Shades.Count)
                        _events.Add(new FlowEvent { kind = "CardPlayed", key = "duel", text = e.Text ?? "", actor = d.Shades[e.Actor].Id, target = e.Target == d.Body.Id ? d.Rogue.Id : -1,
                            card = e.Card ?? "", vfx = e.Vfx ?? "", vis = 1, forPlayer = rogue });
                    continue;
                }
                var fe = new FlowEvent
                {
                    kind = e.Kind.ToString(), text = e.Text ?? "", actor = e.Actor, target = e.Target, amount = e.Amount, blocked = e.Blocked,
                    card = e.Card ?? "", vfx = e.Vfx ?? "", vis = 1, forPlayer = rogue
                };
                if (e.Kind == AEvent.CardPlayed && e.Card == "implant") fe.hit = "implant";
                // ses coups sur les ombres se dessinent comme sur un ange
                if (e.Kind == AEvent.CardPlayed && e.Actor >= 0) _lastSoloCard = e.Card ?? "";
                else if (e.Kind == AEvent.Buffed && e.Actor >= 0 && e.Vfx != null && e.Vfx.StartsWith("fiole")) _lastSoloCard = "";
                if ((e.Kind == AEvent.Damaged || e.Kind == AEvent.MarkApplied) && e.Actor == d.Rogue.Id && e.Target >= 0 && d.Solo.Foe(e.Target) != null)
                    fe.hit = e.Kind == AEvent.MarkApplied ? (e.Vfx == "signal" ? "signal" : "presage")
                        : FlowContent.HitOfKey(e.Vfx) ?? FlowContent.HitOf(string.IsNullOrEmpty(_lastSoloCard) ? null : _lastSoloCard, string.IsNullOrEmpty(_lastSoloCard) ? "" : d.Rogue.Class.Id, d.Rogue.Shadow);
                // le coup d'une ombre sur lui : il voit le coup de la carte du héros loyal qu'elle remplace (retour de Loïc du 13 décembre)
                else if (e.Kind == AEvent.Damaged && e.Actor >= 0 && d.Solo.Hero(e.Target) != null && d.Solo.Foe(e.Actor) is FoeUnit shade && d.Shades.Contains(shade))
                    fe.hit = ShadeHitName(d, shade, a, i);
                _events.Add(fe);
                // ce que la table voit de lui : la carte qu'il joue (ses coups, eux, arrivent par le combat de la table)
                if (e.Kind == AEvent.CardPlayed && e.Actor == d.Rogue.Id)
                    _events.Add(new FlowEvent { kind = "CardPlayed", key = "duel", text = e.Text ?? "", actor = d.Body.Id, target = d.Shades.FindIndex(s => s.Id == e.Target),
                        card = e.Card ?? "", vfx = e.Vfx ?? "", vis = 2, forPlayer = rogue });
            }
        }
        private string _lastSoloCard = "";

        // Un coup en duel part d'un combat et arrive dans l'autre avant la ligne du coup d'origine (ArcanaCombat.HitFoe : Duel.Strike,
        // puis Damaged). L'effet de la carte (feu, ombre, venin…) est écrit sur le coup d'origine : on le lit plus loin dans l'autre journal.

        /// Le coup que dessine un coup du révélé sur un héros de la table : celui de sa dernière carte (b : le journal du révélé, dès j).
        private string RogueHitName(ArcanaDuel d, List<ArcanaEvent> b, int j)
        {
            string vfx = null;
            for (int n = j; n < b.Count; n++)
            {
                ArcanaEvent x = b[n];
                if (x.Kind == AEvent.CardPlayed) break;
                if (x.Kind == AEvent.Damaged && x.Actor == d.Rogue.Id && d.Solo.Foe(x.Target) != null) { vfx = x.Vfx; break; }
            }
            bool card = !string.IsNullOrEmpty(_lastSoloCard);
            return FlowContent.HitOfKey(vfx) ?? FlowContent.HitOf(card ? _lastSoloCard : null, card ? d.Rogue.Class.Id : "", d.Rogue.Shadow);
        }

        /// Le coup que dessine l'ombre d'un héros loyal sur le révélé : celui de la dernière carte de ce héros (a : le journal de la table, dès i).
        private string ShadeHitName(ArcanaDuel d, FoeUnit shade, List<ArcanaEvent> a, int i)
        {
            HeroUnit real = d.RealOf(d.Solo, shade);
            if (real == null) return "coup";
            string vfx = null;
            for (int n = i; n < a.Count; n++)
            {
                ArcanaEvent x = a[n];
                if (x.Kind == AEvent.CardPlayed) break;
                if (x.Kind == AEvent.Damaged && x.Actor == real.Id && x.Target == d.Body.Id) { vfx = x.Vfx; break; }
            }
            _lastCardOf.TryGetValue(real.Id, out string last);
            bool card = !string.IsNullOrEmpty(last);
            return FlowContent.HitOfKey(vfx) ?? FlowContent.HitOf(card ? last : null, card ? real.Class?.Id ?? "" : "", real.Shadow);
        }

        private void PumpEvent(ArcanaCombat k, ArcanaEvent e)
        {
            if (e.Visibility == Visibility.HostOnly) return;
            var fe = new FlowEvent
            {
                kind = e.Kind.ToString(), text = e.Text ?? "", actor = e.Actor, target = e.Target, amount = e.Amount, blocked = e.Blocked,
                card = e.Card ?? "", vfx = e.Vfx ?? ""
            };
            if (e.Visibility == Visibility.Private) { fe.vis = 1; fe.forPlayer = SeatOf(e.ForPlayer); }
            // Les coups des héros : on retient la dernière carte posée par chacun, et chaque blessure d'un ange dit quel coup dessiner.
            if (e.Kind == AEvent.CardPlayed && e.Actor >= 0) _lastCardOf[e.Actor] = e.Card ?? "";
            else if (e.Kind == AEvent.Buffed && e.Actor >= 0 && e.Vfx != null && e.Vfx.StartsWith("fiole")) _lastCardOf[e.Actor] = "";
            else if (e.Kind == AEvent.RoundStarted) _lastCardOf.Clear();
            // Les cartes de l'ovni qui ne blessent pas ont aussi leur dessin (retour de la bêta 9 : « les cartes aliens n'ont pas d'animations ») :
            // le Rayon Tracteur sur l'ange soulevé, la Sonde sur l'allié sondé, le Membre Neuf sur celui qui le reçoit.
            if (e.Kind == AEvent.Weakened && e.Vfx == "rayon_tracteur" || e.Kind == AEvent.Probed) fe.hit = FlowContent.HitOfKey(e.Vfx) ?? "";
            else if (e.Kind == AEvent.CardPlayed && e.Card == "implant") fe.hit = "implant";
            // une chaise de la télé tombe toute seule : personne ne l'a lancée
            else if (e.Kind == AEvent.Damaged && e.Vfx == "chaise") fe.hit = FlowContent.HitOfKey(e.Vfx) ?? "";
            if ((e.Kind == AEvent.Damaged || e.Kind == AEvent.MarkApplied) && e.Actor >= 0 && e.Target >= 0 && k.Foe(e.Target) != null)
            {
                HeroUnit hu = k.Hero(e.Actor);
                if (hu != null)
                {
                    _lastCardOf.TryGetValue(e.Actor, out string last);
                    fe.hit = e.Kind == AEvent.MarkApplied ? (e.Vfx == "signal" ? "signal" : "presage")
                        : FlowContent.HitOfKey(e.Vfx) ?? FlowContent.HitOf(string.IsNullOrEmpty(last) ? null : last, string.IsNullOrEmpty(last) ? "" : ClassOf(e.Actor), hu.Shadow);
                }
            }
            // L'Assaut général a son propre dessin : quatre traits aux couleurs des héros, sur la carte de l'ange
            if (e.Kind == AEvent.GrandArcane && e.Target >= 0 && k.Foe(e.Target) != null) fe.hit = "assaut";
            _events.Add(fe);
            if (e.Visibility == Visibility.Public) Feel(k, e);
            switch (e.Kind)
            {
                case AEvent.Downed: Narrate("heros_tombe", ClassOf(e.Target)); NoteDowned(SeatOf(e.Target)); break;
                case AEvent.CardAdded: if (e.Visibility == Visibility.Private && e.Actor >= 0 && e.Actor != e.ForPlayer) NotePassed(SeatOf(e.Actor), e.Card); break;
                case AEvent.GrandArcane: Narrate("grand_arcane"); break;
                default:
                    // ce que toute la table voit de la Main et des familiers : autant d'occasions de parler pour le Lecteur
                    if (e.Visibility != Visibility.Public || string.IsNullOrEmpty(e.Vfx)) break;
                    if (e.Vfx == "doigt_replie") Narrate("main_doigt");
                    else if (e.Vfx == "poing" && e.Kind == AEvent.Weakened) Narrate("main_poing");
                    else if (e.Vfx == "montre_du_doigt") Narrate("main_montre", ClassOf(e.Target));
                    else if (e.Vfx == "enferme") Narrate("main_enferme", ClassOf(e.Target));
                    else if (e.Vfx == "libere") Narrate("main_libere", ClassOf(e.Target));
                    else if (e.Vfx == "relache") Narrate("main_relache", ClassOf(e.Target));
                    else if (e.Vfx == "familier_tombe") Narrate("familier_tombe");
                    else if (e.Vfx == "familier_couleuvre" || e.Vfx == "familier_hydre" || e.Vfx == "familier_basilic") Narrate("familier_nait");
                    break;
                case AEvent.RoundStarted: if (k.Round == 7) Narrate("combat_long"); break;
            }
        }

        // ---------------------------------------------------------------- ressenti
        // Les moments à mettre en scène (enchaînements, gros coups, coups de grâce, bilan du tour, récapitulatif).
        // Calculés ici, à partir de ce que toute la table voit déjà : chaque écran reçoit donc les mêmes,
        // et rien n'en sort qui renseigne sur le possédé. Lignes de journal kind « ressenti », le type dans key :
        //   enchainement  actor = héros, amount = cartes posées par lui dans le tour ; text non vide aux paliers (×5, ×8, ×12)
        //   degats_tour   actor = héros, amount = total de ses dégâts dans le tour (à afficher sous lui, à côté du ×N)
        //   carnage       actor = héros, amount = total : il vient de passer 100 dégâts dans le tour
        //   gros_coup     actor, target, amount ; vfx = « geant » à partir de 30
        //   coup_de_grace actor = dernier héros à avoir posé une carte, target = l'ange tombé ; double : amount = 2, 3…
        //   bilan_tour / record  amount = total de la table dans le tour (au moment où les anges agissent)
        //   rempart       les anges ont frappé et personne n'a perdu de PV
        //   recap, recap_gros_coup, recap_enchainement  après le combat : dégâts par héros, plus gros coup, plus long enchaînement
        private readonly Dictionary<int, string> _lastCardOf = new Dictionary<int, string>();
        private bool _lowHpSaid;
        private int _roundDamage, _killsThisCard, _angelHits, _angelDamage, _lastCardActor = -1;
        private readonly Dictionary<int, int> _heroChain = new Dictionary<int, int>(), _heroRound = new Dictionary<int, int>(), _heroFight = new Dictionary<int, int>();
        private int _bestHit, _bestHitBy = -1, _bestChain, _bestChainBy = -1;
        // toute la partie, par siège : pour les distinctions de fin
        private readonly Dictionary<int, int> _gDamage = new Dictionary<int, int>(), _gTaken = new Dictionary<int, int>(), _gKills = new Dictionary<int, int>();
        private int _gBestHit, _gBestHitBy = -1, _gBestChain, _gBestChainBy = -1;
        /// Meilleur total de dégâts infligés par la table en un seul tour, depuis le début de la partie.
        public int BestRound { get; private set; }

        private void Thrill(string key, string text, int amount, int actor = -1, int target = -1, string vfx = "")
            => _events.Add(new FlowEvent { kind = "ressenti", key = key, text = text, amount = amount, actor = actor, target = target, vfx = vfx });

        private static string ChainWord(int n) => n == 5 ? "ENCHAÎNEMENT ×5" : n == 8 ? "DÉCHAÎNEMENT ×8" : n == 12 ? "INARRÊTABLE ×12" : "";
        private static int Get(Dictionary<int, int> d, int k) => d.TryGetValue(k, out int v) ? v : 0;

        private void ResetRound() { _roundDamage = 0; _killsThisCard = 0; _angelHits = 0; _angelDamage = 0; _lastCardActor = -1; _heroChain.Clear(); _heroRound.Clear(); }

        // Ce que le Lecteur commente, en plus : les cartes d'Armure de chacun dans le tour, ceux que les anges ont visés (dans ce tour, dans celui
        // d'avant), et ce qui ne se dit qu'une fois par combat.
        private readonly Dictionary<int, int> _shields = new Dictionary<int, int>();
        private readonly HashSet<int> _aimedAt = new HashSet<int>(), _aimedBefore = new HashSet<int>();
        private readonly HashSet<string> _saidOnce = new HashSet<string>();

        /// Une carte qu'on vient de poser, si elle mérite une remarque. n : la combientième de ce héros dans le tour.
        private void NarrateCard(int hero, string cardId, int n)
        {
            if (Duel != null || cardId == null || !Cat.Cards.TryGetValue(cardId, out ArcanaCard c)) return;
            if (c.Kind == CardKind.Parade) _shields[hero] = Get(_shields, hero) + 1;
            switch (ClassOf(hero))
            {
                case "rat": if (n == 5) Narrate("rat_babioles"); break;
                case "crapaud": if (c.Kind == CardKind.Parade && Get(_shields, hero) == 3) Narrate("crapaud_armure"); break;
                case "serpent": if (c.CostX) Narrate("serpent_x"); else if (c.Exhaust && c.Kind != CardKind.Malediction) Narrate("serpent_mue"); break;
            }
        }

        /// Ce que le Lecteur dit d'un vote, d'après le seul décompte (toute la table l'a sous les yeux). open : on voit qui a voté quoi.
        /// yes : dans un vote à l'unanimité, le nombre d'accords (-1 sinon).
        private void NarrateVote(IEnumerable<int> tally, bool open, int yes = -1)
        {
            List<int> n = tally.Where(t => t > 0).OrderByDescending(t => t).ToList();
            int all = n.Sum();
            if (n.Count <= 1) Narrate("vote_unanime");
            else if (yes >= 0) Narrate(all - yes == 1 ? "vote_bloque" : "vote_desaccord");
            else if (n[0] == n[1]) Narrate(n[0] == 1 ? "vote_eparpille" : "vote_egalite");
            else if (all == 4 && n[0] == 3) Narrate("vote_3_1", open ? "public" : "secret");
            else Narrate("vote_desaccord");
        }

        private void Feel(ArcanaCombat k, ArcanaEvent e)
        {
            bool foeTarget = e.Target >= 0 && k.Foe(e.Target) != null;
            bool heroTarget = e.Target >= 0 && !foeTarget && k.Heroes.Any(h => h.Id == e.Target);
            bool heroActor = e.Actor >= 0 && k.Heroes.Any(h => h.Id == e.Actor);
            switch (e.Kind)
            {
                case AEvent.CombatStarted:
                    NewFight();
                    ResetRound(); _heroFight.Clear(); _lowHpSaid = false; _bestHit = 0; _bestHitBy = -1; _bestChain = 0; _bestChainBy = -1;
                    _shields.Clear(); _aimedAt.Clear(); _aimedBefore.Clear(); _saidOnce.Clear();
                    break;
                case AEvent.RoundStarted:
                    if (_angelHits > 0 && _angelDamage == 0) Thrill("rempart", "REMPART", _angelHits);
                    ResetRound();
                    _shields.Clear(); _aimedBefore.Clear(); _aimedBefore.UnionWith(_aimedAt); _aimedAt.Clear();
                    // le gardien change de coups sous un seuil de PV : son intention le montre, le Lecteur le dit
                    if (_fightKind == NodeKind.Boss && k.Foes.Any(f => f.Alive && f.Enraged) && _saidOnce.Add("emballe")) Narrate("gardien_emballe");
                    break;
                case AEvent.ArmorLost:
                    // au début du tour, avant toute carte : l'Armure de quelqu'un qu'aucun ange n'a visé
                    if (heroTarget && e.Vfx == "armure_tombe" && e.Amount >= 15 && _lastCardActor < 0 && !_aimedBefore.Contains(e.Target)) Narrate("armure_perdue");
                    break;
                case AEvent.TurnEnded:
                    if (!heroActor || Duel != null) break;
                    // l'énergie de chacun est écrite à côté de son nom : la table la voyait déjà
                    if (e.Amount >= 2 && !k.Hero(e.Actor).Has(PassiveKind.KeepEnergy)) Narrate("energie_restante");
                    else if (ClassOf(e.Actor) == "hibou" && Get(_heroChain, e.Actor) <= 1) Narrate("hibou_passif");
                    break;
                case AEvent.CardPlayed:
                    if (!heroActor) break;
                    int n = Get(_heroChain, e.Actor) + 1;
                    _heroChain[e.Actor] = n; _killsThisCard = 0; _lastCardActor = e.Actor;
                    NoteCard(SeatOf(e.Actor), e.Card); Tally(_cCards, SeatOf(e.Actor), 1);
                    if (n > _bestChain) { _bestChain = n; _bestChainBy = e.Actor; }
                    if (n > _gBestChain) { _gBestChain = n; _gBestChainBy = SeatOf(e.Actor); }
                    if (n >= 2) Thrill("enchainement", ChainWord(n), n, e.Actor);
                    NarrateCard(e.Actor, e.Card, n);
                    break;
                case AEvent.Damaged:
                case AEvent.GrandArcane:
                    if (foeTarget)
                    {
                        _roundDamage += e.Amount;
                        FoeUnit f = k.Foe(e.Target);
                        if (heroActor && e.Amount > 0)
                        {
                            int before = Get(_heroRound, e.Actor), total = before + e.Amount;
                            _heroRound[e.Actor] = total; _heroFight[e.Actor] = Get(_heroFight, e.Actor) + e.Amount;
                            Thrill("degats_tour", "", total, e.Actor);
                            if (before < 100 && total >= 100) Thrill("carnage", "CARNAGE", total, e.Actor);
                            if (e.Amount > _bestHit) { _bestHit = e.Amount; _bestHitBy = e.Actor; }
                            int seat = SeatOf(e.Actor); _gDamage[seat] = Get(_gDamage, seat) + e.Amount; NoteDamage(seat, e.Amount); Tally(_cDamage, seat, e.Amount);
                            if (e.Amount > _gBestHit) { _gBestHit = e.Amount; _gBestHitBy = seat; }
                        }
                        if (e.Kind == AEvent.Damaged && (e.Amount >= 25 || e.Amount >= Math.Max(15, f.MaxHp / 3)))
                        {
                            Thrill("gros_coup", "GROS COUP", e.Amount, e.Actor, e.Target, e.Amount >= 30 ? "geant" : "");
                            if (heroActor && Duel == null) Narrate("gros_coup_porte", ClassOf(e.Actor));
                        }
                        if (heroActor && Duel == null && e.Kind == AEvent.Damaged)
                        {
                            if (e.Amount >= 10 && e.TooMuch >= 2 * (e.Amount - e.TooMuch)) Narrate("acharnement");   // trois fois ce qu'il lui restait, ou plus
                            if (e.Vfx == "morsure_chien" && _saidOnce.Add("morsure")) Narrate("chien_mord");
                        }
                    }
                    else if (heroTarget && e.Kind == AEvent.Damaged && e.Actor >= 0 && !heroActor)
                    {
                        _angelHits++; _angelDamage += e.Amount; _aimedAt.Add(e.Target);
                        int hurt = SeatOf(e.Target); _gTaken[hurt] = Get(_gTaken, hurt) + e.Amount; NoteHurt(hurt, e.Amount); Tally(_cHurt, hurt, e.Amount);
                        HeroUnit hu = k.Heroes.First(h => h.Id == e.Target);
                        if (!_lowHpSaid && hu.Alive && e.Amount > 0 && hu.Hp * 4 <= hu.MaxHp) { _lowHpSaid = true; Narrate("pv_bas", ClassOf(hu.Id)); }
                        if (Duel == null && e.Amount * 100 >= 30 * hu.MaxHp) Narrate("gros_coup", ClassOf(hu.Id));
                    }
                    break;
                case AEvent.Buffed:
                    if (heroActor && foeTarget && Duel == null && e.Vfx == "bulle" && _saidOnce.Add("bulle")) Narrate("poisson_bulle");
                    break;
                case AEvent.ArmorGained:
                case AEvent.Healed:
                    if (heroTarget && _lastCardActor >= 0 && _lastCardActor != e.Target)
                    {
                        NoteHelp(SeatOf(_lastCardActor), e.Amount); Tally(_cHelp, SeatOf(_lastCardActor), e.Amount);
                        if (e.Amount > 0 && Duel == null && _saidOnce.Add("entraide")) Narrate("entraide");
                    }
                    break;
                case AEvent.FoeDied:
                    _killsThisCard++;
                    if (_lastCardActor >= 0) { int ks = SeatOf(_lastCardActor); _gKills[ks] = Get(_gKills, ks) + 1; }
                    if (_killsThisCard == 1) Thrill("coup_de_grace", "COUP DE GRÂCE", 1, _lastCardActor, e.Target);
                    else Thrill("double", _killsThisCard == 2 ? "DOUBLÉ" : "TRIPLÉ", _killsThisCard, _lastCardActor, e.Target);
                    break;
                case AEvent.MonsterTurn:
                    if (_roundDamage > 0)
                    {
                        bool record = _roundDamage > BestRound && BestRound > 0 && _roundDamage >= 20;
                        if (_roundDamage > BestRound) BestRound = _roundDamage;
                        Thrill(record ? "record" : "bilan_tour", record ? "RECORD DE LA TABLE" : "La table inflige " + _roundDamage + ".", _roundDamage);
                    }
                    _killsThisCard = 0; _lastCardActor = -1; _heroChain.Clear();
                    break;
            }
        }

        /// Fin de partie : les distinctions, les mêmes pour tous. Rien n'y est secret : la partie est finie.
        private List<AwardV> Awards()
        {
            var list = new List<AwardV>();
            string Name(int seat) => seat >= 0 && seat < Run.Party.Count ? Run.Party[seat].Name : "";
            // le Diable de la chambre 145 (ArcanaGame.Devil.cs) : en tête, l'écran n'en montre que cinq
            AwardV devil = DevilAward();
            if (devil != null) list.Add(devil);
            void Best(string key, string title, Dictionary<int, int> d, Func<int, string> text, int min)
            {
                if (d.Count == 0) return;
                KeyValuePair<int, int> top = d.OrderByDescending(x => x.Value).ThenBy(x => x.Key).First();
                if (top.Value < min || top.Key < 0) return;
                list.Add(new AwardV { key = key, title = title, player = top.Key, amount = top.Value, text = Name(top.Key) + " : " + text(top.Value) });
            }
            Best("main_lourde", "LA MAIN LOURDE", _gDamage, v => v + " dégâts en tout.", 1);
            if (_gBestHitBy >= 0 && _gBestHit > 0)
                list.Add(new AwardV { key = "coup_du_siecle", title = "LE COUP DU SIÈCLE", player = _gBestHitBy, amount = _gBestHit, text = Name(_gBestHitBy) + " : " + _gBestHit + " dégâts d'un seul geste." });
            if (_gBestChainBy >= 0 && _gBestChain >= 3)
                list.Add(new AwardV { key = "moulin", title = "LE MOULIN", player = _gBestChainBy, amount = _gBestChain, text = Name(_gBestChainBy) + " : " + _gBestChain + " cartes dans le même tour." });
            Best("dernier_mot", "LE DERNIER MOT", _gKills, v => v + (v > 1 ? " anges achevés." : " ange achevé."), 1);
            Best("paillasson", "LE PAILLASSON", _gTaken, v => v + " PV laissés aux anges.", 1);
            if (BestRound > 0)
                list.Add(new AwardV { key = "meilleur_tour", title = "LE MEILLEUR TOUR", player = -1, amount = BestRound, text = "La table : " + BestRound + " dégâts en un seul tour." });
            if (Run.Possessed >= 0)
                list.Add(new AwardV { key = "pretre", title = EyesOn ? "LES YEUX" : "L'ORDONNÉ", player = Run.Possessed, amount = EyesOn ? Run.EyesOpened.Sum() : Run.DimeGauge,
                    text = Name(Run.Possessed) + (EyesOn ? " : " + EyesOpenedLine() : " : Dîme à " + Run.DimeGauge) + (DevilBoughtHost ? ", place achetée au Diable."
                        : Run.Exorcisms > 0 ? ", " + Run.Exorcisms + " délivrance" + (Run.Exorcisms > 1 ? "s" : "") + " avant lui." : ", jamais pris.") });
            return list;
        }

        /// Après le combat : qui a fait quoi. Gratifiant, et une pièce au dossier pour le tribunal.
        private readonly List<AwardV> _lastRecap = new List<AwardV>();

        private void Recap(ArcanaCombat k)
        {
            _lastRecap.Clear();
            void Add(string key, string text, int amount, int heroId)
            {
                Thrill(key, text, amount, heroId);
                _lastRecap.Add(new AwardV { key = key, title = "", player = SeatOf(heroId), text = text, amount = amount });
            }
            foreach (HeroUnit h in k.Heroes)
                Add("recap", h.Name + " : " + Get(_heroFight, h.Id) + " dégâts.", Get(_heroFight, h.Id), h.Id);
            HeroUnit by = k.Heroes.FirstOrDefault(h => h.Id == _bestHitBy);
            if (by != null && _bestHit > 0) Add("recap_gros_coup", "Plus gros coup : " + _bestHit + ", par " + by.Name + ".", _bestHit, by.Id);
            by = k.Heroes.FirstOrDefault(h => h.Id == _bestChainBy);
            if (by != null && _bestChain >= 3) Add("recap_enchainement", "Plus long enchaînement : ×" + _bestChain + ", par " + by.Name + ".", _bestChain, by.Id);
        }

        private void EndCombat()
        {
            if (GridEndRevelation()) return;   // la Révélation a sa propre fin de combat
            ArcanaCombat k = Combat;
            bool wasBoss = _fightKind == NodeKind.Boss;
            Recap(k);
            if (k.Won) EndFightClues(k);
            CombatReport rep = Run.AfterCombat(k);
            GridAfterCombat(rep);
            if (k.Won && wasBoss && LastChapter && Run.Outcome == RunOutcome.None) Run.Outcome = RunOutcome.Table;
            if (Run.Outcome != RunOutcome.None) { GameOver(); return; }
            // Le souvenir interdit : il revient à chacun, en privé, tard dans la partie (après le gardien du quatrième ciel ;
            // en partie courte, après le premier gardien). Personne d'autre n'en voit le texte.
            if (wasBoss && !LastChapter && (Opt.Chapters[ChapterOrder] == 3 || !Opt.ChapterEncounters))
                for (int i = 0; i < N; i++)
                {
                    ArcanaCard fc = Run.GiveForbidden(i);
                    if (fc != null) _events.Add(new FlowEvent { kind = "souvenir_interdit", vis = 1, forPlayer = i, card = fc.Id, vfx = fc.Vfx ?? fc.Id, key = fc.Id,
                        text = "Un souvenir te revient : « " + fc.Name + " ». " + ArcanaText.Describe(_describer, null, new CardInst { Def = fc }) });
                }
            Jingle("jingle_victoire");
            bool narrow = k.Heroes.Any(h => !h.Alive) || k.Heroes.Where(h => !h.Cell).All(h => h.Hp * 10 <= h.MaxHp * 3);   // un héros à terre, ou toute la table au bout du rouleau
            Narrate(wasBoss ? "gardien_vaincu" : k.HeroHpLost == 0 ? "victoire_propre" : narrow ? "victoire_juste" : "victoire");
            if (rep.WagerWon) Say("pari", "Pari gagné : les souvenirs sont plus rares, et chacun touche un supplément.", 0, -1, "pari_gagne");
            if (rep.Gold > 0) Say("or", "Chacun ramasse " + rep.Gold + " pièces.");
            foreach (FioleDrop d in rep.Fioles)
            {
                if (!Cat.Fioles.TryGetValue(d.FioleId, out Fiole fd)) continue;
                string who = Run.Party[d.Player].Name;
                _events.Add(new FlowEvent { kind = "fiole", vis = 0, forPlayer = -1, actor = d.Player, key = fd.Id, vfx = "fiole_trouvee",
                    text = d.PassedBy < 0 ? who + " trouve une fiole : « " + fd.Name + " ». " + fd.Text
                        : Run.Party[d.PassedBy].Name + " trouve « " + fd.Name + " », ses poches sont pleines : elle va à " + who + ". " + fd.Text });
            }
            if (rep.DimeGained > 0) { Say("dime", "La Dîme monte de " + rep.DimeGained + "."); Narrate("dime_monte"); }
            if (rep.ObjectiveDone && Run.Possessed >= 0) Say("objectif", "Objectif réussi. La Dîme te revient.", 1, Run.Possessed);
            _lastGold = rep.Gold;
            _lastBled = new List<int>(rep.SelfBled); _lastBack = new List<int>(rep.BledBack);
            _treasureChest = k.Won && k.Encounter != null && k.Encounter.Chest;
            _treasureInsigne = k.Won && k.Encounter != null && k.Encounter.Insigne;
            _insigneNext = 0;
            StartReward(wasBoss && !LastChapter, -1, null, false, true, true);
            Run.CombatRewards++;   // les premières récompenses sont des paquets, ensuite une carte (Balance.PackEarly)
        }

        // ================= Souvenirs =================

        /// only : seuls ces joueurs choisissent un souvenir (un événement qui ne paie qu'eux) ; hidden : on ne montre pas qui choisit.
        /// packs : après un combat, des paquets de cartes (Run.PackOffers) ; sinon (événements) des souvenirs seuls, à ajouter ou à troquer.
        /// fight : elle suit un combat, l'écran montre d'abord sa feuille de Victoire (RewardV.fight).
        private void StartReward(bool thenHotel, int tier = -1, List<int> only = null, bool hidden = false, bool packs = false, bool fight = false)
        {
            Phase = FlowPhase.Reward;
            _thenHotel = thenHotel;
            _rewardHidden = hidden;
            _rewardFight = fight;
            _offers = new List<ArcanaCard>[N];
            _packs = new List<CardPack>[N];
            _packTook = new string[N];
            _packGone = new List<string>[N];
            _rewardDone = new bool[N];
            for (int i = 0; i < N; i++)
            {
                _packGone[i] = new List<string>(); _packTook[i] = "";
                if (only != null && !only.Contains(i)) { _offers[i] = new List<ArcanaCard>(); _packs[i] = new List<CardPack>(); _rewardDone[i] = true; continue; }
                if (packs) _packs[i] = tier >= 0 ? Run.PackOffers(i, tier) : Run.PackOffers(i);
                else
                {
                    string mine = Run.StyleOf(i);
                    _packs[i] = (tier >= 0 ? Run.Offers(i, tier) : Run.Offers(i))
                        .Select(c => new CardPack { Id = c.Id, Name = c.Name, Text = ArcanaBag.StyleName(Cat, c) ?? "", Style = c.Archetype, Mine = c.InStyle(mine), Cards = { c } }).ToList();
                }
                // la première carte de chaque paquet : ce que lisent encore l'ancien écran et les robots quand les paquets n'ont qu'une carte
                _offers[i] = _packs[i].Select(p => p.Cards[0]).ToList();
            }
        }

        private static List<StatusV> StatusesOf(List<StatusView> l) =>
            l == null ? new List<StatusV>() : l.Select(s => new StatusV { id = s.Id ?? "", name = s.Name ?? "", amount = s.Amount, bad = s.Bad, text = s.Text ?? "" }).ToList();

        private bool RewardIntent(FlowIntent it)
        {
            int p = it.player;
            if (_rewardDone[p]) return false;
            if (it.Kind == IntentKind.TakeReward)
            {
                if (it.a < 0 || it.a >= _packs[p].Count) return false;
                if (it.b != -1) return false;   // une carte gagnée s'ajoute, elle ne prend la place de rien (Troc retiré le 22 décembre)
                CardPack pack = _packs[p][it.a];
                if (pack.Cards.Count > 1)
                {
                    // « Le Tri » : pts porte les cartes que le joueur choisit de sortir (voir IntentKind.TakeReward) ; sans pts, le jeu choisit
                    _packGone[p] = Run.TakePack(p, pack, it.pts).Select(c => c.Name).ToList();
                    _packTook[p] = pack.Name;
                    // Toute la table sait quel paquet chacun prend (pas les cartes) ; rien si le choix est personnel (Les Deux Casiers).
                    if (!_rewardHidden) Say("paquet", Run.Party[p].Name + " prend « " + pack.Name + " ».", 0, -1, "paquet_pris");
                    Say("paquet", "Tu prends « " + pack.Name + " » : " + string.Join(", ", pack.Cards.Select(c => c.Name)) + "."
                        + (_packGone[p].Count > 0 ? " " + string.Join(", ", _packGone[p]) + " quitte ton jeu." : ""), 1, p, "paquet_detail");
                }
                else
                {
                    _packGone[p] = new List<string>();
                    Run.TakePack(p, pack);
                    _packTook[p] = pack.Cards[0].Name;
                }
                if (pack.Cards.Any(c => c.Louche)) Crumb(p, CrumbLoucheTaken);
            }
            else if (it.Kind != IntentKind.SkipReward) return false;
            _rewardDone[p] = true;
            if (_rewardDone.All(d => d))
            {
                _lastGold = 0; _rewardHidden = false; _lastBled.Clear(); _lastBack.Clear();
                if (!StartTreasure()) { if (_thenHotel) AfterGuardian(); else BackToMap(); }
            }
            return true;
        }

        /// <summary>Le trésor d'après combat : un coffre (une relique par joueur, comme le Reliquaire sans le vote), puis un insigne au choix
        /// pour chacun, l'un après l'autre. Il passe par les mêmes écrans que les événements (étapes 2 et 3). Renvoie faux s'il n'y a plus rien à ouvrir.</summary>
        private bool StartTreasure()
        {
            if (_treasureChest)
            {
                _treasureChest = false;
                List<Relic> opened = Run.OpenChest();
                if (opened != null && opened.Count > 0)
                {
                    BeginTreasure("Le coffre", "Un coffre. Une relique pour chacun : dites laquelle vous voulez.");
                    Narrate("coffre");
                    _evStage = 2; _chest = opened.Select(r => r.Id).ToList(); _chestWish = Enumerable.Repeat(-2, N).ToArray();
                    Say("evenement", "Un coffre. Chacun dit quelle relique il veut.", 0, -1, "coffre");
                    if (Opt.AutoRelics) for (int i = 0; i < N; i++) EventIntent(FlowIntent.Of(i, IntentKind.PickRelic, -1));
                    return true;
                }
            }
            while (_treasureInsigne && _insigneNext < N)
            {
                int p = _insigneNext++;
                List<Relic> offers = Run.InsigneOffers(p);
                if (offers == null || offers.Count == 0) continue;
                BeginTreasure("Les insignes", "Le gardien tombé laisse ses insignes. Chacun en choisit un, l'un après l'autre.");
                _evStage = 3; _insignes = offers; _insigneFor = p;
                Say("evenement", Run.Party[p].Name + " choisit son insigne.", 0, -1, "insigne");
                if (Opt.AutoRelics) EventIntent(FlowIntent.Of(p, IntentKind.PickRelic, 0));
                return true;
            }
            _treasureInsigne = false;
            return false;
        }

        private void BeginTreasure(string title, string text)
        {
            if (!_inTreasure) { _evLines.Clear(); _evTiles.Clear(); }
            _evCard = null;
            _inTreasure = true;
            Phase = FlowPhase.Event;
            _evSecret = false; _extraCast = false; _eventCardTier = -1; _evVote = null;
            _evBallot = Enumerable.Repeat(-2, N).ToArray();
            _ev = new VoteEvent { Id = "tresor", Name = title, Text = text, Mode = VoteMode.Public };
        }

        // ================= Événements votés =================

        private void StartEvent(bool secret, string only = null)
        {
            // un événement unique encore à sortir (Le Fez) passe avant l'épreuve : sinon les épreuves lui prendraient ses mystères
            string forced = only;
            if (forced == null && !secret && Opt.UniqueOdds > 0)
            {
                List<string> waiting = Cat.Events.Keys.Where(id => InDraw(id) && Fresh(id) && Cat.Events[id].Unique && !Cat.Events[id].BeforeCombat && !_usedEvents.Contains(id) && Run.CanOffer(Cat.Events[id])).ToList();
                if (waiting.Count > 0 && Rng.Next(Opt.UniqueOdds) == 0) forced = waiting[Rng.Next(waiting.Count)];
            }
            // une épreuve ne prend jamais la place d'un événement unique pas encore sorti (Le Fez)
            if (forced == null && !secret && CluesOn && Opt.TrialOdds > 0 && !Cat.Events.Values.Any(e => !IsRare(e.Id) && e.Unique && Run.CanOffer(e)) && Rng.Next(Opt.TrialOdds) == 0) { EventsChosen++; RevealSecretClue(); StartTrial(false); return; }
            Phase = FlowPhase.Event;
            _evSecret = secret; if (secret) Narrate("zone_secrete");
            _evStage = 0; _chest = null; _insignes = null; _insigneFor = -1; _eventCardTier = -1; _eventCardsFor = null;
            _extraCast = false; _cenePoison = false;
            _evLines.Clear(); _evTiles.Clear();
            _evCard = null;
            _evBallot = Enumerable.Repeat(-2, N).ToArray();
            if (secret) { _ev = FlowContent.SecretEvent(Chapter); if (EyesOn) EyesFix(_ev); }
            else
            {
                List<string> pool = Cat.Events.Keys.Where(id => InDraw(id) && !Cat.Events[id].BeforeCombat && !_usedEvents.Contains(id) && Run.CanOffer(Cat.Events[id])).ToList();
                if (pool.Count == 0) { _usedEvents.Clear(); pool = Cat.Events.Keys.Where(id => InDraw(id) && !Cat.Events[id].BeforeCombat && Run.CanOffer(Cat.Events[id])).ToList(); }
                // d'une partie à l'autre : d'abord ceux que cette table n'a pas vus aux parties d'avant ; quand il n'en reste plus (une partie a deux
                // fois plus de mystères depuis le 24 décembre), les OldestEvents vus il y a le plus longtemps (la mémoire va du plus ancien au plus récent)
                List<string> fresh = pool.Where(Fresh).ToList();
                pool = fresh.Count > 0 ? fresh : pool.OrderBy(id => Opt.RecentEvents.IndexOf(id)).Take(OldestEvents).ToList();
                // les événements d'une Page du Livre que cette table n'a pas encore vus passent d'abord (PagePercent) : on vient de les gagner
                if (Run.Pages > 0 && PagePercent > 0)
                {
                    List<string> neufs = pool.Where(id => Cat.Events[id].Page > 0 && Fresh(id)).ToList();
                    if (neufs.Count > 0 && neufs.Count < pool.Count && Rng.Next(100) < PagePercent) pool = neufs;
                }
                // les complots d'abord (ComplotPercent) : la table doit les croiser
                if (ComplotPercent > 0)
                {
                    List<string> complots = pool.Where(IsComplot).ToList();
                    if (complots.Count > 0 && complots.Count < pool.Count && Rng.Next(100) < ComplotPercent) pool = complots;
                }
                string id2 = pool[Rng.Next(pool.Count)];
                // les événements uniques (Le Fez) pèsent sur toute la fin de partie : tant qu'ils ne sont pas sortis,
                // ils ont une chance sur UniqueOdds de passer devant les autres, pour qu'une partie les voie presque toujours
                if (forced != null) id2 = forced;
                if (only == null) _usedEvents.Add(id2);
                if (only == null && !_eventsShown.Contains(id2)) _eventsShown.Add(id2);
                _ev = Cat.Events[id2];
                // l'indice de la zone secrète : il tombe au premier mystère du chapitre
                if (only == null) RevealSecretClue();
            }
            if (_ev.Id == BackroomsId) EventsPlayed++; else if (_ev.Id != JudgementId) EventsChosen++;   // un événement sur deux se joue (ArcanaGame.Live.cs)
            _evVote = _ev.Naming ? null : Run.OpenVote(_ev);
            _doorOrder = null;
            if (_ev.Doors)
            {
                // un dé à part : l'ordre des portes ne change rien au reste de la partie
                var dice = new Rng(unchecked(Rng.State * 131UL + 7UL));
                _doorOrder = new int[N][];
                for (int i = 0; i < N; i++) { var order = Enumerable.Range(0, _ev.Options.Count).ToList(); dice.Shuffle(order); _doorOrder[i] = order.ToArray(); }
            }
            if (_evVote != null) _evVote.TieBreaker = Chief;   // le Chef élu au Conseil tranche les égalités des votes à patte levée
            Say("evenement", _ev.Name + ". " + _ev.Text);
            if (!string.IsNullOrEmpty(_ev.Rules)) Say("regle", _ev.RulesFor(N));
            if (_ev.Id == AbductionId) Narrate("enlevement");
            else if (_ev.Vocal) Narrate("vote_ouvert");
        }

        /// L'événement en cours (son identifiant), null hors des événements : pour le simulateur, qui mesure ce que chacun rapporte.
        public string EventId => Phase == FlowPhase.Event && _ev != null ? _ev.Id : null;

        /// Pour les tests et les captures : lance tout de suite cet événement (archives, casiers, serrure, enlevement, fez…).
        public void ForceEvent(string id)
        {
            if (!Started || Phase == FlowPhase.Over || Phase == FlowPhase.Bag || id == null || !Cat.Events.ContainsKey(id)) return;
            StartEvent(false, id);
        }

        private void RevealSecretClue()
        {
            MapNode s = _secretNode >= 0 ? Nodes[_secretNode] : null;
            if (s == null || !s.Hidden) return;
            s.Hidden = false;
            Say("indice", Chapter.SecretClue, 0, -1, "indice_" + Chapter.Id);
        }

        private bool EventIntent(FlowIntent it)
        {
            int p = it.player;
            if (_ev == null) return false;
            if (_evStage == 1)
            {
                if (it.Kind != IntentKind.Hammer || p != Run.PendingHammer || it.b < 0 || it.b > 2) return false;
                string line = Run.UseHammer(p, it.a, (SanctionKind)it.b);
                if (line == null) return false;
                _evLines.Add(line);
                FinishEvent(-1);
                return true;
            }
            if (_evStage == 2)
            {
                // le coffre : chacun dit quelle relique il veut ; deux joueurs sur la même, le sort décide
                if (it.Kind != IntentKind.PickRelic || _chest == null || p >= _chestWish.Length || _chestWish[p] != -2 || it.a < -1 || it.a >= _chest.Count) return false;
                if (it.a >= 0 && !Run.CanUse(p, Cat.Relics[_chest[it.a]])) return false;
                _chestWish[p] = it.a;
                if (_chestWish.Any(w => w == -2)) return true;
                var wishes = new Dictionary<int, string>();
                for (int i = 0; i < N; i++) if (_chestWish[i] >= 0) wishes[i] = _chest[_chestWish[i]];
                foreach (ChestResult c in Run.ResolveChest(wishes))
                {
                    string who = Run.Party[c.Player].Name;
                    if (c.RelicId == null) EventTile(who + " ne trouve rien à sa taille dans le coffre : " + c.Gold + " pièces à la place.",
                        new TileV { kind = "image", id = "enveloppe_pieces_25", player = c.Player, tag = who, big = c.Gold + " pièces", text = "Rien à sa taille dans le coffre." });
                    else
                    {
                        Relic got = Cat.Relics[c.RelicId];
                        EventTile(who + (c.Lost ? " perd le tirage au sort et repart avec « " : c.Contested ? " gagne le tirage au sort : « " : " prend « ") + got.Name + " ». " + got.Text, RelicTile(got, who, c.Player));
                    }
                }
                FinishEvent(-1);
                return true;
            }
            if (_evStage == 3)
            {
                if (it.Kind != IntentKind.PickRelic || p != _insigneFor || _insignes == null || it.a < 0 || it.a >= _insignes.Count) return false;
                Relic ins = _insignes[it.a];
                if (!Run.GiveRelic(p, ins.Id)) return false;
                EventTile(Run.Party[p].Name + " reçoit l'insigne « " + ins.Name + " ». " + ins.Text, RelicTile(ins, Run.Party[p].Name, p));
                FinishEvent(-1);
                return true;
            }
            if (it.Kind == IntentKind.Spoil)
            {
                // La Cène : le possédé empoisonne (ou non) son pain, tant que tout le monde n'a pas tendu le sien
                if (_ev.Bread) { if (_evStage != 0 || p != Run.Possessed) return false; _cenePoison = it.a != 0; return true; }
                // événement de confiance : le possédé décide en secret, pendant le vote, de gâcher la récompense s'il est désigné
                if (_evStage != 0 || _evVote == null || _ev.Spoiled == null || p != Run.Possessed) return false;
                return _evVote.SetSpoil(p, it.a != 0);
            }
            if (it.Kind == IntentKind.ExtraBallot)
            {
                if (_evVote == null || _ev.Extra == null || p != Run.Possessed || _extraCast) return false;
                if (!_evVote.CastExtra(p, _ev.ExtraCountsAs)) return false;
                _extraCast = true;
                Crumb(p, CrumbExtraBallot);
                return true;
            }
            if (it.Kind != IntentKind.VoteEvent) return false;
            if (_ev.Naming)
            {
                if (it.a < (_ev.Bread ? 0 : -1) || it.a >= N || it.a == p) return false;   // La Cène : son pain va forcément à un autre
                _evBallot[p] = it.a;
                if (_evBallot.Any(b => b == -2)) return true;
                var names = new Dictionary<int, int>();
                for (int i = 0; i < N; i++) names[i] = _evBallot[i];
                if (_ev.Bread)
                {
                    EventOutcome bread = Run.ResolveBread(_ev, names, _cenePoison && Run.Possessed >= 0);
                    _evLines.AddRange(bread.Lines);
                    _evCard = NamingCard(bread); _evMark = _evLines.Count;
                    Narrate(bread.Designated >= 0 ? "cene_poison" : "cene_bonne");
                    FinishEvent(-1);
                    return true;
                }
                EventOutcome o = Run.ResolveNaming(_ev, names);
                _evLines.AddRange(o.Lines);
                _evCard = NamingCard(o); _evMark = _evLines.Count;
                if (o.Named.Count == 0) Narrate(names.Values.Distinct().Count() == N ? "vote_eparpille" : "vote_desaccord");
                FinishEvent(-1);
                return true;
            }
            if (!_evVote.Cast(p, it.a)) return false;
            _evBallot[p] = it.a;
            if (!_evVote.Complete) return true;
            {
                EventOutcome o = Run.ResolveEvent(_ev, _evVote);
                VoteResult r = o.Vote;
                NoteGone(o);
                if (_ev.Judgement) JudgementAftermath(o);
                // une ligne pour le seul désigné (Le Fez) : elle dépend de son camp, personne d'autre ne la reçoit
                if (o.Whisper != null && o.WhisperTo >= 0) Say("souffle", o.Whisper, 1, o.WhisperTo, _ev.Id);
                bool pub = _ev.Mode == VoteMode.Public || _ev.Mode == VoteMode.Designate;
                if (_ev.Doors) { }   // Les Backrooms : les règles disent tout (qui a retrouvé qui, qui s'est perdu), sauf qui a bu
                else if (_ev.Personal)
                {
                    // chacun pour soi, en secret : la table ne lit que le compte (la dernière ligne des règles), jamais qui
                    if (o.Lines.Count > 0) _evLines.Add(o.Lines[o.Lines.Count - 1]);
                    o.Lines.Clear();
                }
                else if (pub)
                    for (int i = 0; i < N; i++)
                        _evLines.Add(Run.Party[i].Name + " : " + (_ev.Mode == VoteMode.Designate ? Run.Party[_evBallot[i]].Name : _ev.Options[_evBallot[i]].Label) + ".");
                else
                {
                    var parts = new List<string>();
                    for (int i = 0; i < r.Tally.Length && i < _ev.Options.Count; i++) parts.Add(r.Tally[i] + " pour " + ArcanaRun.Quoted(_ev.Options[i].Label));
                    _evLines.Add("Dans l'urne : " + string.Join(", ", parts) + ".");
                }
                foreach (string s in o.Lines)
                    if (!s.StartsWith("Vote à patte levée") && !s.StartsWith("Décompte :")) _evLines.Add(s);
                _evCard = EventCard(o, r, pub); _evMark = _evLines.Count;
                BackroomTiles(o);
                // les cartes en double se comptent (« 5 Esquive ») au lieu de se répéter
                if (o.Searched != null) _evLines.Add("Dans ses poches : " + string.Join(", ", o.Searched.GroupBy(s => s).Select(g => (g.Count() > 1 ? g.Count() + " " : "") + g.Key)) + ".");
                if (_ev.Personal || _ev.Doors) { }
                else if (r.BallotCount > N) Narrate("vote_bulletin_en_trop");
                else NarrateVote(r.Tally, pub, _ev.Mode == VoteMode.Unanimity ? r.Tally[0] : -1);
                if (o.SpoiledBy >= 0) Crumb(o.SpoiledBy, CrumbExtraBallot);
                if (o.CardTier >= 0) _eventCardTier = o.CardTier;
                PayClues(o);
                PayTruth(o);   // les Curiosités : la vraie distance jusqu'à la Porte (ArcanaGame.Curios.cs)
                if (o.CardsFor.Count > 0) _eventCardsFor = o.CardsFor.Distinct().ToList();
                if (o.Doors != null)
                    // l'écran joue la sortie : chacun ressort par sa porte (a = porte, amount = PV rendus, -1 s'il s'est perdu)
                    for (int i = 0; i < N; i++)
                        _events.Add(new FlowEvent { kind = "backrooms", text = "", target = i, amount = o.Lost.Contains(i) ? -1 : o.Water[i], card = o.Doors[i].ToString() });
                if (o.Abducted >= 0)
                {
                    NoteGained(_ev.Name, NameOf(o.Abducted) + " revient avec ces cartes dans son jeu.", o.Abducted, o.Ovni);
                    // l'écran joue l'enlèvement : la lumière verte, le héros qui monte, et son retour avec un membre en fer-blanc
                    _events.Add(new FlowEvent { kind = "enlevement", text = "", target = o.Abducted, amount = o.RobotLimb, key = "enlevement", card = string.Join(",", o.Ovni) });
                    Narrate("enlevement_retour", Run.Party[o.Abducted].ClassId);
                }
                if (o.HammerPending)
                {
                    _evStage = 1;
                    Say("evenement", Run.Party[Run.PendingHammer].Name + " tient le Marteau.");
                    return true;
                }
                if (o.Chest != null && o.Chest.Count > 0)
                {
                    _evStage = 2; _chest = o.Chest; _chestWish = Enumerable.Repeat(-2, N).ToArray();
                    Say("evenement", "Le coffre s'ouvre. Chacun dit quelle relique il veut.", 0, -1, "coffre");
                    if (Opt.AutoRelics) for (int i = 0; i < N; i++) EventIntent(FlowIntent.Of(i, IntentKind.PickRelic, -1));
                    return true;
                }
                if (o.InsigneFor >= 0)
                {
                    _insignes = Run.InsigneOffers(o.InsigneFor);
                    if (_insignes != null && _insignes.Count > 0)
                    {
                        _evStage = 3; _insigneFor = o.InsigneFor;
                        Say("evenement", Run.Party[_insigneFor].Name + " choisit son insigne.", 0, -1, "insigne");
                        if (Opt.AutoRelics) EventIntent(FlowIntent.Of(_insigneFor, IntentKind.PickRelic, 0));
                        return true;
                    }
                }
                FinishEvent(r.Winner);
            }
            return true;
        }

        /// L'enquête contre la puissance : les pistes gagnées dans un événement. Lue à toute la table (Les Archives), ou glissée à un seul
        /// (Le Trou de Serrure, Les Deux Casiers : là, sans dire à qui). Si la Taupe n'a plus rien de neuf à dire, elle paie en pièces.
        private void PayClues(EventOutcome o)
        {
            for (int k = 0; k < o.PublicClues; k++)
            {
                if (ShowPublicPiste())
                {
                    Fiche f = _publicPistes[_publicPistes.Count - 1];
                    _evLines.Add("La Taupe lit à voix haute : « " + FicheText(f.Kind, f.A, f.B, f.Answer) + " »");
                }
                else
                {
                    for (int i = 0; i < N; i++) Run.Party[i].Gold += ClueConsolation;
                    _evLines.Add("La Taupe n'a rien de neuf à dire. Elle paie le dérangement : " + ClueConsolation + " pièces chacun.");
                }
            }
            foreach (int seat in o.ClueFor)
            {
                if (seat < 0 || seat >= N) continue;
                bool secret = _ev != null && _ev.Personal;
                // l'annonce a sa propre clé : la clé « piste » est celle de la piste d'après combat (une seule par combat, à tour de rôle)
                if (GivePisteTo(seat, false))
                {
                    if (!secret) Say("piste", "La Taupe glisse une piste à " + NameOf(seat) + ".", 0, -1, "piste_designe");
                    Say("piste", "La Taupe te glisse une piste. Elle est dans ton carnet.", 1, seat, "piste_evenement");
                }
                else
                {
                    Run.Party[seat].Gold += ClueConsolation;
                    Say("piste", "La Taupe n'a rien de neuf à te dire. Elle te paie le dérangement : " + ClueConsolation + " pièces.", 1, seat, "piste_rien");
                }
            }
        }

        public const int ClueConsolation = 15;

        /// <summary>
        /// Le compte rendu d'un vote d'événement en images (Loïc, 12 déc. : « ce genre d'écran avec que du texte est illisible, rends ça plus
        /// simple avec moins de mots ») : la voix de chacun, le désigné ou l'option qui l'emporte, ce que chacun reçoit, et peu de mots.
        /// Null quand il n'y a rien à montrer ainsi (Les Backrooms, un choix de chacun pour soi) : l'écran garde les lignes.
        /// </summary>
        private NoticeV EventCard(EventOutcome o, VoteResult r, bool pub)
        {
            if (_ev == null || _ev.Doors) return null;
            var c = new NoticeV();
            if (_ev.Personal)
            {
                // chacun pour soi : le compte de chaque choix, jamais qui
                foreach (VoteOption op in _ev.Options) { c.choices.Add(op.Label); c.tally.Add(0); }
                foreach (int b in _evBallot) if (b >= 0 && b < c.tally.Count) c.tally[b]++;
                c.verdict = "À chacun de dire ce qu'il a choisi.";
                return c;
            }
            bool designate = _ev.Mode == VoteMode.Designate;
            if (pub) for (int i = 0; i < N; i++) c.votes.Add(_evBallot[i] >= 0 ? _evBallot[i] : -1);
            else for (int i = 0; i < r.Tally.Length && i < _ev.Options.Count; i++) c.tally.Add(r.Tally[i]);
            if (designate) c.focus = o.Designated >= 0 ? o.Designated : r.Winner;
            else { foreach (VoteOption op in _ev.Options) c.choices.Add(op.Label); c.winner = ShownWinner(o, r); }
            c.stamp = o.Stamp ?? ""; c.verdict = o.Verdict ?? "";
            foreach (KeyValuePair<int, string> kv in o.JudgeRelics)
                if (Cat.Relics.TryGetValue(kv.Value, out Relic rel)) c.gifts.Add(new GiftV { player = kv.Key, kind = "relique", id = rel.Id, name = rel.Name, text = rel.Text });
            foreach (KeyValuePair<int, int> kv in o.JudgeGold) c.gifts.Add(new GiftV { player = kv.Key, kind = "or", name = kv.Value + " pièces", text = "Rien à sa taille." });
            if (o.JudgeCard != null && c.focus >= 0 && Cat.Cards.TryGetValue(o.JudgeCard, out ArcanaCard cd))
                c.gifts.Add(new GiftV { player = c.focus, kind = "carte", id = cd.Id, name = cd.Name, text = "Une Malédiction dans son deck." });
            c.gifts.Sort((a, b) => a.player.CompareTo(b.player));
            if (o.Short != null) c.rest.AddRange(o.Short);
            else foreach (string s in o.Lines) if (!s.StartsWith("Vote à patte levée") && !s.StartsWith("Décompte :")) c.rest.Add(s);
            return c;
        }

        /// <summary>
        /// L'option mise en avant dans le compte rendu : celle qui l'emporte. Là où chacun décide pour soi (L'Offrande, La Gamelle, Le Cercle),
        /// aucune ne gagne : à deux contre deux, une option tirée au sort s'allumait en or pour rien. Elle ne s'allume que si tous l'ont prise,
        /// ou si le compte y est.
        /// </summary>
        private int ShownWinner(EventOutcome o, VoteResult r)
        {
            if (_ev.Threshold && !o.Spoiled) return 0;
            if (_ev.Tiers.Count > 0 || _ev.Chicken || _ev.Threshold) return r.Tally.Count(t => t > 0) == 1 ? Array.FindIndex(r.Tally, t => t > 0) : -1;
            return o.Winner;
        }

        /// <summary>
        /// Le Guichet et La Cène en images : les cartes des héros, le compte de chacun au-dessus, et celui à qui il arrive quelque chose soulevé
        /// (c'était une liste : « Dénonciations reçues : le Rat 0, le Crapaud 0, le Hibou 1… »).
        /// </summary>
        private NoticeV NamingCard(EventOutcome o)
        {
            var c = new NoticeV { sub = _ev.Bread ? "Pains reçus" : "Dénonciations reçues" };
            c.tally.AddRange(o.Counts);
            c.focus = _ev.Bread ? o.Designated : o.Named.Count == 1 ? o.Named[0] : -1;
            if (Cat.Cards.TryGetValue("stigmate", out ArcanaCard curse))
                foreach (int i in o.Named) c.gifts.Add(new GiftV { player = i, kind = "carte", id = curse.Id, name = curse.Name, text = "Une Malédiction dans son deck." });
            c.rest.AddRange(o.Short);
            return c;
        }

        private void FinishEvent(int winner)
        {
            if (_inTreasure)
            {
                // le trésor d'après combat : on enchaîne (coffre, puis un insigne par joueur) et on ne rend compte qu'à la fin
                _ev = null; _evVote = null; _chest = null; _insignes = null; _insigneFor = -1;
                if (StartTreasure()) return;
                _inTreasure = false;
                Notice("Le trésor", _evLines);
                Tiles(_evTiles.Select(kv => kv.Value).ToArray());
                if (_thenHotel) AfterGuardian(); else BackToMap();
                return;
            }
            Notice(_ev.Name, _evLines);
            if (_evCard != null) { _evCard.rest.AddRange(_evLines.Skip(Math.Min(_evMark, _evLines.Count))); TilesToGifts(_evCard); _noticeCard = _evCard; }
            else Tiles(_evTiles.Select(kv => kv.Value).ToArray());
            _evCard = null;
            if (_ev.Silence) _noticeSub = "Vous pouvez rallumer vos micros.";
            bool dig = _evSecret && winner == 0;
            int tier = _eventCardTier; _eventCardTier = -1;
            bool fight = _fightAfterEvent; _fightAfterEvent = false;
            List<int> cardsFor = _eventCardsFor; _eventCardsFor = null;
            bool personal = _ev.Personal;
            _ev = null; _evVote = null; _chest = null; _insignes = null; _insigneFor = -1;
            if (fight) StartCombat(_fightAfterKind);
            else if (tier >= 0 && cardsFor != null) StartReward(false, tier, cardsFor, personal);
            else if (tier >= 0) StartReward(false, tier);
            else if (dig) StartReward(false);
            else BackToMap();
        }

        // ================= Carole Hotel =================

        private void StartHotel(bool between)
        {
            Phase = FlowPhase.Hotel;
            _hotelBetween = between;
            _hotelAction = Enumerable.Repeat(-1, N).ToArray();
            _hotelReady = new bool[N];
            _hotelHealed = new int[N];
            _shop = new List<ShopItem>[N];
            List<Mention> mentions = Cat.Mentions.Values.ToList();
            for (int i = 0; i < N; i++)
            {
                int tired = Run.Party[i].Hp;
                Run.Rest(i); // la chambre et la soupe : soin pour tout le monde, puis chacun améliore une carte
                _hotelHealed[i] = Run.Party[i].Hp - tired;
                var items = new List<ShopItem>();
                foreach (ArcanaCard d in Run.Offers(i, 1)) items.Add(new ShopItem { Kind = "carte", Card = d, Price = FlowContent.PriceOf(d) });
                for (int m = 0; m < 2 && mentions.Count > 0; m++)
                {
                    Mention mm = mentions[Rng.Next(mentions.Count)];
                    if (items.Any(x => x.Mention == mm)) continue;
                    items.Add(new ShopItem { Kind = "mention", Mention = mm, Price = Cat.Balance.MentionPrice });
                }
                foreach (Fiole f in Run.FioleStock(2)) items.Add(new ShopItem { Kind = "fiole", Fiole = f, Price = Run.FiolePrice(f) });
                items.Add(new ShopItem { Kind = "retrait", Price = FlowContent.RemovePrice });
                if (Cat.Balance.TrimKeep > 0) items.Add(new ShopItem { Kind = "grand_oubli", Price = Cat.Balance.TrimPrice });
                items.Add(new ShopItem { Kind = "soin", Price = Cat.Balance.HotelNightPrice });
                _shop[i] = items;
                HotelSeatVisits++; HotelDeckSum += Run.Party[i].Deck.Count; HotelGoldSum += Run.Party[i].Gold;
            }
            SlotVisit();   // le Manchot, la machine à sous du hall (ArcanaGame.Slot.cs)
            DevilVisit();  // le Diable de la chambre 145, dans le couloir (ArcanaGame.Devil.cs)
            SuiteVisit();  // Napoléon, la Suite présidentielle au bout du couloir : il vend la place de Chef (ArcanaGame.Suite.cs)
            EnvelopeVisit();  // une enveloppe de pièces à glisser sous la porte d'un autre (ArcanaGame.Envelope.cs)
            Say("hotel", between ? "Le Carole Hotel. La Taupe a gardé vos chambres." : "Le Carole Hotel. Une chambre, une soupe, un comptoir.");
            Narrate("hotel");
        }

        /// Les PV d'« Une nuit de plus » pour ce joueur.
        private int NightHeal(int p) => Math.Max(1, Run.MaxHpOf(p) * Cat.Balance.HotelNightPercent / 100);

        private bool HotelIntent(FlowIntent it)
        {
            int p = it.player;
            // « Prêt » se reprend tant que les autres ne le sont pas tous (retour de la bêta 9 : « sinon on est lock »)
            if (_hotelReady[p]) { if (it.Kind != IntentKind.HotelReady || it.a != 0) return false; _hotelReady[p] = false; return true; }
            HeroLoadout l = Run.Party[p];
            switch (it.Kind)
            {
                case IntentKind.HotelAction:
                    // a = 1 : améliorer la carte b. (Le soin est donné à tout le monde en arrivant.)
                    if (_hotelAction[p] >= 0 || it.a != 1) return false;
                    if (it.b < 0 || it.b >= l.Deck.Count || !Run.Upgrade(p, it.b)) return false;
                    _hotelAction[p] = it.a;
                    return true;
                case IntentKind.Buy:
                    {
                        if (it.a < 0 || it.a >= _shop[p].Count) return false;
                        ShopItem item = _shop[p][it.a];
                        if (item.Sold || l.Gold < item.Price) return false;
                        if (item.Kind == "carte") { l.Gold -= item.Price; Run.Take(p, item.Card); if (item.Card.Louche) Crumb(p, CrumbLoucheTaken); }
                        else if (item.Kind == "fiole") { if (!Run.BuyFiole(p, item.Fiole.Id)) return false; }
                        else if (item.Kind == "mention")
                        {
                            if (it.b < 0 || it.b >= l.Deck.Count || !Run.BuyMention(p, it.b, item.Mention.Id)) return false;
                        }
                        else if (item.Kind == "grand_oubli")
                        {
                            // le Grand Oubli : pts = les places des cartes gardées (exactement Balance.TrimKeep)
                            int before = l.Deck.Count;
                            if (!Run.Trim(p, it.pts)) return false;
                            l.Gold -= item.Price;
                            int cut = before - l.Deck.Count;
                            TrimsBought++; TrimCut += cut;
                            // pour lui seul : actor = lui, amount = les cartes oubliées
                            _events.Add(new FlowEvent { kind = "grand_oubli", vis = 1, forPlayer = p, actor = p, amount = cut, key = "grand_oubli",
                                text = "Salem prend " + cut + " cartes et les range au fond de son armoire. Il t'en reste " + l.Deck.Count + "." });
                        }
                        else if (item.Kind == "soin")
                        {
                            // une nuit de plus : rien à soigner, rien à payer
                            int max = Run.MaxHpOf(p);
                            if (l.Hp >= max) return false;
                            l.Gold -= item.Price;
                            l.Hp = Math.Min(max, l.Hp + NightHeal(p));
                        }
                        else
                        {
                            if (it.b < 0 || it.b >= l.Deck.Count || l.Deck.Count <= FlowContent.MinDeck) return false;
                            l.Gold -= item.Price;
                            l.Deck.RemoveAt(it.b);
                        }
                        item.Sold = true;
                        return true;
                    }
                case IntentKind.SlotPull:
                case IntentKind.SlotRig:
                    return SlotIntent(it);
                case IntentKind.DevilSign:
                    return DevilIntent(it);
                case IntentKind.SuiteBuy:
                    return SuiteIntent(it);
                case IntentKind.Envelope:
                    return EnvelopeIntent(it);
                case IntentKind.HotelReady:
                    if (it.a == 0) return false;   // « je reviens » : rien à reprendre, il n'était pas prêt
                    _hotelReady[p] = true;
                    if (_hotelReady.All(r => r))
                    {
                        // avec les indices : une épreuve et une Veillée à chaque Carole entre deux chapitres, tribunal ou pas
                        if (CluesOn && (TribunalNow() || _hotelBetween)) StartTrial(true);
                        else if (TribunalNow()) StartTribunal();
                        else AfterHotel();
                    }
                    return true;
            }
            return false;
        }

        /// Un seul tribunal par partie, à la moitié du jeu : à l'hôtel d'entre deux chapitres le plus proche du milieu
        /// (après le troisième chapitre sur six, entre les deux chapitres d'une partie courte).
        private bool TribunalNow()
        {
            if (!Opt.Tribunal || Run.Possessed < 0 || N < 3) return false;
            if (GridOn) return false;   // sur la grande carte, le tribunal se tient au pas TribunalAt (GridResume)
            if (Opt.TribunalAtEveryHotel) return true;
            if (_tribunalHeld || !_hotelBetween) return false;
            return ChapterOrder == (Opt.Chapters.Count - 2) / 2;
        }

        private void AfterHotel()
        {
            if (DevilAnnounce()) return;   // le Diable a vendu une place à ce passage : la table l'apprend avant de repartir (ArcanaGame.Devil.cs)
            if (_hotelBetween) EnterChapter(ChapterOrder + 1); else BackToMap();
        }

        // ================= Tribunal =================

        private void StartTribunal()
        {
            Phase = FlowPhase.Tribunal;
            _tribunalHeld = true;
            _trib = new Tribunal(Enumerable.Range(0, N));
            _tribBallot = Enumerable.Repeat(-2, N).ToArray();
            Say("tribunal", "Le tribunal. Chacun glisse une fiche sous la porte : un nom, ou rien." + (DoubleSeat() >= 0 ? " " + DoubtLine : ""));
            Narrate("tribunal_ouvert");
        }

        private bool TribunalIntent(FlowIntent it)
        {
            int p = it.player;
            if (it.Kind != IntentKind.Accuse || _trib == null || !_trib.Vote(p, it.a)) return false;
            _tribBallot[p] = it.a;
            if (!_trib.Complete) return true;
            int before = Run.Possessed;
            TribunalResult r = _trib.Resolve(Rng, Run.Possessed);
            Run.ApplyVerdict(r);
            // la possession retombe sur le porteur du Fez : lui seul le lit
            if (r.Whisper != null && r.WhisperTo >= 0) Say("souffle", r.Whisper, 1, r.WhisperTo, "fez");
            var lines = new List<string>();
            var parts = new List<string>();
            for (int i = 0; i < N; i++) if (r.Tally[i] > 0) parts.Add(Run.Party[i].Name + " " + r.Tally[i]);
            lines.Add("La Taupe compte au toucher. " + (parts.Count > 0 ? string.Join(", ", parts) + "." : "Aucun nom.") + (r.Abstentions > 0 ? " Fiches blanches : " + r.Abstentions + "." : ""));
            if (!r.Convicted)
            {
                lines.Add("Pas de majorité. Personne n'est condamné.");
                Narrate(parts.Count == 0 ? "tribunal_personne" : "tribunal_rien", r.Tally.Max() == 2 ? "deux" : parts.Count >= 3 ? "chacun" : "");
            }
            else if (r.WasPossessed)
            {
                lines.Add(Run.Party[r.Accused].Name + " portait Melchisedec : il est délivré. La table souffle et se soigne.");
                foreach (KeyValuePair<int, string> kv in r.Relics)
                    if (Cat.Relics.TryGetValue(kv.Value, out Relic gift)) lines.Add(Run.Party[kv.Key].Name + " reçoit « " + gift.Name + " ». " + gift.Text);
                foreach (KeyValuePair<int, int> kv in r.Gold) lines.Add(Run.Party[kv.Key].Name + " ne trouve rien à sa taille : " + kv.Value + " pièces à la place.");
                if (EyesOn) lines.Add(ArcanaRun.BurstLine(Run.LastBurst));
                lines.Add("Mais Melchisedec ne part pas. Il est entré dans une autre âme.");
                Narrate("tribunal_juste");
                Say("delivrance", "Tu es délivré. Tu te souviens de tout ce qu'il a fait avec tes pattes.", 1, before, "delivrance");
                Deliverance(before);
                // chacun l'apprend, comme au Jugement : si le nouvel hôte seul voyait la cinématique, la table qui l'attend saurait son nom
                if (Run.Possessed >= 0) TellPossession(before);
                TellNewHost(Run.Possessed);
            }
            else
            {
                lines.Add(Run.Party[r.Accused].Name + " n'avait rien mangé, et reçoit l'Opprobre" + (EyesOn ? ". " + Run.RegainLine(Run.LastRegain) : ", et la Dîme monte."));
                Narrate("tribunal_erreur");
            }
            Jingle("jingle_verdict");
            AfterVerdict(r, lines);
            _trib = null;
            Notice("Le tribunal", lines);
            _noticeCard = TribunalCard(r, lines);
            AfterHotel();
            return true;
        }

        /// Le compte rendu du tribunal en images : le compte de chacun au-dessus de sa carte (vote secret, on ne dit pas qui), le condamné
        /// soulevé et tamponné, une phrase courte, ce qu'il reste à dire.
        private NoticeV TribunalCard(TribunalResult r, List<string> lines)
        {
            var c = new NoticeV();
            for (int i = 0; i < N; i++) c.tally.Add(i < r.Tally.Length ? r.Tally[i] : 0);
            if (!r.Convicted) { c.verdict = "Pas de majorité. Personne n'est condamné."; }
            else if (r.WasPossessed)
            {
                c.focus = r.Accused; c.stamp = "DÉLIVRÉ"; c.verdict = "C'était la bonne âme.";
                // la relique puissante de chacun des autres, en images sous les cartes (Loïc, 20 décembre)
                foreach (KeyValuePair<int, string> kv in r.Relics)
                    if (Cat.Relics.TryGetValue(kv.Value, out Relic gift)) c.gifts.Add(new GiftV { player = kv.Key, kind = "relique", id = gift.Id, name = gift.Name, text = gift.Text });
                foreach (KeyValuePair<int, int> kv in r.Gold) c.gifts.Add(new GiftV { player = kv.Key, kind = "or", name = kv.Value + " pièces", text = "Rien à sa taille." });
                c.gifts.Sort((a, b) => a.player.CompareTo(b.player));
                c.rest.Add("Délivrance. La table souffle, se soigne, et chacun des autres reçoit une relique puissante.");
                if (EyesOn) c.rest.Add(ArcanaRun.BurstLine(Run.LastBurst));
                c.rest.Add("Mais Melchisedec est entré dans une autre âme.");
            }
            else
            {
                c.focus = r.Accused; c.stamp = "INNOCENT"; c.verdict = "Ce n'était pas la bonne âme.";
                if (Cat.Cards.TryGetValue("opprobre", out ArcanaCard cd)) c.gifts.Add(new GiftV { player = r.Accused, kind = "carte", id = cd.Id, name = cd.Name, text = "Une Malédiction dans son deck." });
                c.rest.Add(EyesOn ? Run.RegainLine(Run.LastRegain) : "La Dîme monte.");
            }
            if (r.Abstentions > 0) c.rest.Add("Fiches blanches : " + r.Abstentions + ".");
            foreach (string l in lines) if (l == FichesBurnt) c.rest.Add("Les pistes de la Taupe ne valent plus rien : on les brûle.");
            return c;
        }

        // ================= Fin =================

        private void GameOver()
        {
            Phase = FlowPhase.Over;
            bool table = Run.Outcome == RunOutcome.Table;
            if (!table) Jingle("jingle_defaite");
            // la table est tombée : les PV de l'écran de fin sont ceux de la fin du combat, pas ceux d'avant (une barre pleine à côté d'une carte couchée)
            if (!table && Combat != null)
                for (int i = 0; i < N; i++)
                {
                    HeroUnit h = Combat.Hero(Run.FinalSeats != null ? Run.FinalSeats[i] : i);
                    if (h != null) Run.Party[i].Hp = Math.Max(0, h.Hp);
                }
            Say("fin", table ? "Melchisedec tombe. Le Paradis se referme comme un livre." : "Les Restes sont tombés. Le pain est servi.", 0, -1, table ? "fin_restes" : "fin_melchisedech");
            Narrate(table ? "fin_restes" : "fin_melchisedech");
        }

        // ================= Intentions =================

        public bool Apply(FlowIntent it)
        {
            UpSource from = UpgradeSource();
            FlowPhase before = Phase;
            bool ok = ApplyIntent(it);
            NoteUpgrades(from);   // toute carte améliorée, quelle qu'en soit la cause, se montre (ArcanaGame.Changes.cs)
            if (ok && _mum) Heard(it.player, before);
            return ok;
        }

        // ---- le possédé vient d'être tiré : lui seul a une page de plus à lire (son rôle). « On attend Zoé… » et sa pastille vide disaient alors à
        // ---- toute la table qui c'était (partie en ligne du 26 décembre). Tant que chacun n'a pas fait un geste depuis le tirage, et jusqu'à la fin
        // ---- de l'écran en cours, personne ne voit qui a déjà choisi : ni pastille, ni nom, ni bagage.
        private bool _mum;
        private readonly HashSet<int> _unheard = new HashSet<int>();

        private void Hush()
        {
            _mum = true;
            _unheard.Clear();
            for (int i = 0; i < N; i++) _unheard.Add(i);
        }

        private void Heard(int seat, FlowPhase before)
        {
            _unheard.Remove(seat);
            _unheard.RemoveWhere(i => Run.Party[i].InPrison);   // lui n'a rien à faire, et toute la table le sait
            if (_unheard.Count == 0 && Phase != before) _mum = false;
        }

        private bool ApplyIntent(FlowIntent it)
        {
            if (!Started || it == null || it.player < 0 || it.player >= N || Phase == FlowPhase.Over) return false;
            if (it.Kind == IntentKind.SecretBuy) return !GridOn && SecretBuy(it.player, it.a);
            if (it.Kind == IntentKind.Coup) return GridCoup(it.player, it.a, it.b);
            if (it.Kind == IntentKind.Reveal) return GridReveal(it.player);
            // le feutre sur la grande carte : à tout moment, même pendant un vote de la carte (demande de Loïc du 9 décembre)
            if (GridOn && it.Kind == IntentKind.MapDraw) return MapDraw(it.player, it.pts);
            if (GridOn && it.Kind == IntentKind.MapErase) return MapErase(it.player, it.a == 1);
            // Ce qui se fait à tout moment passe AVANT les phases de la carte : sur la grande carte, l'hôte refusait l'épingle, la note,
            // la fausse piste et la fiole tendue, alors que l'écran les proposait (9 décembre).
            if (it.Kind == IntentKind.Pin) return Pin(it.player, it.a);
            if (it.Kind == IntentKind.Note) return Note(it.player, it.a);
            if (it.Kind == IntentKind.Plant) return Plant(it.player, it.a);
            if (it.Kind == IntentKind.PassFiole) return PassFiole(it.player, it.a, it.b);
            if (it.Kind == IntentKind.DropFiole) return Phase != FlowPhase.Combat && Run.DropFiole(it.player, it.a);
            if (GridPhase) return GridIntent(it);
            if (it.Kind == IntentKind.MapDraw) return MapDraw(it.player, it.pts);
            if (it.Kind == IntentKind.MapErase) return MapErase(it.player, it.a == 1);
            switch (Phase)
            {
                case FlowPhase.Map: return it.Kind == IntentKind.VotePath && VotePath(it.player, it.a);
                case FlowPhase.Combat: return CombatIntent(it);
                case FlowPhase.Reward: return RewardIntent(it);
                case FlowPhase.Event: return EventIntent(it);
                case FlowPhase.Hotel: return HotelIntent(it);
                case FlowPhase.Fair: return FairIntent(it);
                case FlowPhase.Live: return LiveIntent(it);
                case FlowPhase.Tribunal: return TribunalIntent(it);
                case FlowPhase.Trial: return TrialIntent(it);
                case FlowPhase.Vigil: return VigilIntent(it);
                case FlowPhase.Council: return CouncilIntent(it);
                case FlowPhase.Bag: return BagIntent(it);
            }
            return false;
        }

        // ================= Tracés sur la carte =================
        // Chaque joueur dessine à sa couleur sur la carte du chapitre pour proposer un chemin. Rien que du dessin :
        // aucun effet sur les règles, visible de tous, effacé au chapitre suivant.

        public const int MaxStrokesPerPlayer = 8, MaxStrokePoints = 40;
        /// Sur la grande carte, les traits restent toute la partie : chacun en garde davantage (le plus vieux s'efface).
        public const int MaxGridStrokesPerPlayer = 14;
        private sealed class Stroke { public int Player; public int[] Pts; }
        private readonly List<Stroke> _strokes = new List<Stroke>();

        private bool MapDraw(int p, int[] pts)
        {
            if (pts == null || pts.Length < 4) return false;
            int n = pts.Length / 2, keep = Math.Min(n, MaxStrokePoints);
            var o = new int[keep * 2];
            for (int i = 0; i < keep; i++)
            {
                int k = keep == 1 ? 0 : (int)Math.Round(i * (n - 1) / (double)(keep - 1));   // trop de points : on en garde à pas régulier, les deux bouts compris
                o[i * 2] = Math.Max(0, Math.Min(1920, pts[k * 2]));
                o[i * 2 + 1] = Math.Max(0, Math.Min(1080, pts[k * 2 + 1]));
            }
            _strokes.Add(new Stroke { Player = p, Pts = o });
            int max = GridOn ? MaxGridStrokesPerPlayer : MaxStrokesPerPlayer;
            while (_strokes.Count(s => s.Player == p) > max) _strokes.Remove(_strokes.First(s => s.Player == p));
            return true;
        }

        private bool MapErase(int p, bool lastOnly)
        {
            if (!_strokes.Any(s => s.Player == p)) return false;
            if (lastOnly) _strokes.Remove(_strokes.Last(s => s.Player == p));
            else _strokes.RemoveAll(s => s.Player == p);
            return true;
        }

        /// Où se pose une étape sur la carte v2 (repère 1920 × 1080) : on monte du départ, en bas, au gardien, en haut.
        private static void NodeXY(MapNode n, out float x, out float y)
        {
            if (n.Kind == NodeKind.Secret) { x = 1440f; y = 250f; return; }
            int k = Rows[n.Column].Length, j = Math.Max(0, Array.IndexOf(Rows[n.Column], n.Row));
            x = 850f + (j - (k - 1) * 0.5f) * 280f + (n.Column % 2 == 1 ? 26f : -18f);
            y = 990f - 158f * n.Column - (n.Column == Rows.Length - 1 ? 14f : 0f);
        }

        /// Hors combat : tendre une fiole à un allié. Tout le monde le voit.
        private bool PassFiole(int from, int slot, int to)
        {
            if (Phase == FlowPhase.Combat || slot < 0 || slot >= Run.Party[from].Fioles.Count) return false;
            string id = Run.Party[from].Fioles[slot];
            if (!Run.PassFiole(from, slot, to)) return false;
            string name = Cat.Fioles.TryGetValue(id, out Fiole f) ? f.Name : id;
            _events.Add(new FlowEvent { kind = "fiole", vis = 0, forPlayer = -1, actor = from, key = id, vfx = "fiole_donnee",
                text = Run.Party[from].Name + " tend « " + name + " » à " + Run.Party[to].Name + "." });
            return true;
        }

        /// Les fioles d'un joueur à cet instant : pendant un combat, celles de son héros (la poche de la partie n'est remise à jour qu'à la fin).
        private IList<string> SeatFioles(int player)
        {
            ArcanaCombat k = Combat;
            if (Phase == FlowPhase.Combat && k != null)
            {
                int hero = HeroOf(player);
                HeroUnit u = hero == BossId ? null : k.Hero(hero);
                if (u != null) return u.Fioles.Select(f => f.Id).ToList();
            }
            return Run.Party[player].Fioles;
        }

        private FioleV FioleOf(Fiole f, int slot, bool usable = false) =>
            new FioleV { slot = slot, id = f.Id, name = f.Name, text = f.Text, aim = f.Aim == Aim.Enemy ? 1 : f.Aim == Aim.Ally ? 2 : 0, rare = f.Rare, louche = f.Louche, usable = usable };

        private List<FioleV> FiolesOf(IList<string> ids, bool usable = false)
        {
            var l = new List<FioleV>();
            for (int i = 0; i < ids.Count; i++)
                if (Cat.Fioles.TryGetValue(ids[i], out Fiole f)) l.Add(FioleOf(f, i, usable));
            return l;
        }

        private bool SecretBuy(int p, int index)
        {
            if (p != Run.Possessed || Phase == FlowPhase.Combat || Phase == FlowPhase.Over) return false;
            List<PossessedBuy> all = Cat.Buys.Values.ToList();
            if (index < 0 || index >= all.Count) return false;
            if (!Run.Buy(p, all[index].Id)) return false;
            Crumb(p, CrumbSecretBuy);
            Say("dime", "Tu paies : " + all[index].Name + ".", 1, p);
            return true;
        }

        // ================= Vue par joueur =================

        private static string Frame(ArcanaCard d)
        {
            if (d.Kind == CardKind.Malediction) return "malediction";
            switch (d.ClassId)
            {
                case ArcanaContent.Crapaud: case ArcanaContent.Rat: case ArcanaContent.Hibou: case ArcanaContent.Serpent: case ArcanaContent.Poisson: case ArcanaContent.Chien: case ArcanaContent.AtoutClass: return d.ClassId;
                default: return d.Archetype == "ovni" ? "ovni" : "neutre";
            }
        }

        private static string Glyph(string mainOp, CardKind kind)
        {
            switch (mainOp)
            {
                case "Damage": case "BurnExplode": return "epee";
                case "Armor": case "DoubleArmor": case "GiveArmorEqual": return "bouclier";
                case "Mark": case "DoubleMark": case "ConsumeMarks": case "Expose": return "oeil";
                case "Heal": case "HealWoundedAny": case "Revive": return "coeur";
                case "Draw": case "DrawNext": case "Relay": return "main";
                case "Energy": case "EnergyNext": return "eclair";
                case "Force": case "TempForce": case "TriggerBurn": return "flamme";
                case "Weak": case "Sap": case "Decoction": return "goutte";
                case "Taunt": return "couronne";
                case "Thorns": case "TempThorns": return "croc";
                case "AddCard": return "etoile";
            }
            switch (kind)
            {
                case CardKind.Attaque: return "epee";
                case CardKind.Parade: return "bouclier";
                case CardKind.Malediction: return "crane";
                default: return "etoile";
            }
        }

        private static string KindName(CardKind k)
        {
            switch (k)
            {
                case CardKind.Attaque: return "attaque";
                case CardKind.Parade: return "parade";
                case CardKind.Pouvoir: return "pouvoir";
                default: return "malediction";
            }
        }

        /// <summary>Le coût écrit sur la carte hors combat : amélioration et mention comprises.</summary>
        private static int BaseCost(CardInst c) => ArcanaCombat.PrintedCost(c);

        private CardV CardOf(CardInst c, int index)
        {
            ArcanaCard d = c.Def;
            bool canUp = !c.Up && d.Kind != CardKind.Malediction;
            var after = canUp ? new CardInst { Def = d, Up = true, Mention = c.Mention, Perm = c.Perm } : null;
            return new CardV
            {
                upName = canUp ? after.Label : "", upText = canUp ? ArcanaText.Describe(_describer, null, after) : "", upCost = canUp ? BaseCost(after) : 0,
                upGain = canUp ? ArcanaText.UpgradeGain(_describer, c) : "",
                index = index, id = d.Id, name = c.Label, text = ArcanaText.Describe(_describer, null, c), cost = BaseCost(c),
                aim = (int)d.Aim, kind = KindName(d.Kind), classId = Frame(d), rarity = d.Rarity.ToString().ToLowerInvariant(),
                glyph = Glyph(d.Effects.Count > 0 ? d.Effects[0].Op.ToString() : "", d.Kind), up = c.Up, louche = d.Louche,
                mention = c.Mention != null ? c.Mention.Name : "", upgradable = !c.Up && d.Kind != CardKind.Malediction, atout = d.Rarity == Rarity.Atout,
                breakIn = d.BreakIn, uses = c.Uses,
                style = ArcanaBag.StyleName(Cat, d) ?? "", ovni = d.Archetype == "ovni", page = d.Page
            };
        }

        private CardV CardOf(ArcanaCard d, int index, int price = 0)
        {
            CardV v = CardOf(new CardInst { Def = d }, index);
            v.price = price;
            return v;
        }

        private static string IntentKindName(string op)
        {
            switch (op)
            {
                case "Attack": return "attaque";
                case "AttackAll": return "attaque_tous";
                case "Armor": return "armure";
                case "Purge": return "purge";
                case "HealAllies": return "soin";
                case "Jam": return "encombre";
                case "JamAll": return "encombre_tous";
                case "Shadow": return "ombre";
                case "Strengthen": return "renfort";
                case "Stigma": return "stigmate";
                case "Numb": case "NumbAll": return "engourdit";
                case "Dissonance": return "dissonance";
                // les cartes d'hôte de Melchisédech : le genre le plus proche (le dessin vient de IntentV.picto)
                case "Anvil": case "Swoop": return "attaque";
                case "Shell": return "armure";
                case "Eel": case "Fetch": return "renfort";
                case "Veil": return "ombre";
                case "Steal": return "engourdit";
                case "Pawn": case "DarkBubble": case "Hunt": return "stigmate";
                case "Scorch": case "Bellows": return "encombre_tous";
                default: return "inconnu";
            }
        }

        private string NodeLabel(MapNode n)
        {
            if (n.Hand) return "LA MAIN";
            switch (n.Kind)
            {
                case NodeKind.Start: return "DÉPART";
                case NodeKind.Combat: return "COMBAT";
                case NodeKind.Elite: return "ÉLITE";
                case NodeKind.Mystery: return "MYSTÈRE";
                case NodeKind.Hotel: return "CAROLE HOTEL";
                case NodeKind.Boss: return LastChapter ? "LE TRÔNE" : "GARDIEN";
                default: return Chapter.SecretName.ToUpperInvariant();
            }
        }

        private string Music()
        {
            switch (Phase)
            {
                case FlowPhase.Combat:
                    // La Révélation (duel) et Melchisédech ont chacun leur musique (retour de Loïc du 13 décembre : la berceuse « final » était hors sujet).
                    // La seconde moitié démarre au 4e tour, ou plus tôt quand un ange enrage ou que le corps du révélé tombe à moitié ; elle ne revient plus en arrière.
                    if (Duel != null) return MusicPhase2() ? "revelation_2" : "revelation";
                    if (Final || (_fightKind == NodeKind.Boss && LastChapter)) return MusicPhase2() ? "melchisedech_2" : "melchisedech";
                    return _fightKind == NodeKind.Boss ? "boss_" + Chapter.Id : _fightKind == NodeKind.Elite ? "elite" : "combat_" + Chapter.Id;
                case FlowPhase.Event: return _ev != null && _ev.Id == BackroomsId ? "backrooms" : _evSecret ? "zone_secrete" : "evenement";   // les Backrooms : le bourdonnement des néons, pas de musique
                case FlowPhase.Hotel: case FlowPhase.Vigil: return "hotel";
                case FlowPhase.Fair: return "foire";
                case FlowPhase.Live: return Array.IndexOf(LiveMusic, LiveId) >= 0 ? "mini_" + LiveId : "zone_secrete";
                case FlowPhase.Trial: case FlowPhase.Council: return "evenement";
                case FlowPhase.Tribunal: return "tribunal";
                case FlowPhase.Over: return Run.Outcome == RunOutcome.Table ? "fin_restes" : "fin_melchisedech";
                default: return "carte_" + Chapter.Id;
            }
        }

        private ArcanaCombat _music2Of;
        private bool MusicPhase2()
        {
            if (Combat == null) return false;
            if (_music2Of == Combat) return true;
            bool late = Combat.Round >= 4 || Combat.Foes.Any(f => f.Alive && f.Enraged)
                || (Duel != null && Duel.Body != null && Duel.Body.MaxHp > 0 && Duel.Body.Hp * 2 <= Duel.Body.MaxHp);
            if (late) _music2Of = Combat;
            return late;
        }

        /// La table attend encore quelque chose de ce siège (la pastille que tous voient à côté de son nom). Pour le Lecteur, qui s'impatiente.
        public bool Awaited(int seat) => Started && Phase != FlowPhase.Over && seat >= 0 && seat < N && !SeatReady(seat);

        private bool SeatReady(int i)
        {
            switch (Phase)
            {
                case FlowPhase.GrandMap: case FlowPhase.Election: case FlowPhase.Lantern: case FlowPhase.Place: case FlowPhase.MapInfo: return GridSeatReady(i);
                case FlowPhase.Map: return _pathBallot.Length > i && _pathBallot[i] >= 0;
                case FlowPhase.Reward: return !_rewardHidden && _rewardDone.Length > i && _rewardDone[i];
                case FlowPhase.Bag: return _bagDone.Length > i && _bagDone[i];
                case FlowPhase.Event:
                    if (_evStage == 1) return i != Run.PendingHammer;
                    if (_evStage == 2) return _chestWish.Length > i && _chestWish[i] != -2;
                    if (_evStage == 3) return i != _insigneFor;
                    return _evBallot.Length > i && _evBallot[i] != -2;
                case FlowPhase.Hotel: return _hotelReady.Length > i && _hotelReady[i];
                case FlowPhase.Fair: return _fairReady.Length > i && _fairReady[i];
                case FlowPhase.Live: return _liveReady.Length > i && _liveReady[i];
                case FlowPhase.Tribunal: return _tribBallot.Length > i && _tribBallot[i] != -2;
                case FlowPhase.Trial: return TrialSeatReady(i);
                case FlowPhase.Vigil: return _vigilReady.Length > i && _vigilReady[i];
                case FlowPhase.Council: return CouncilSeatReady(i);
                case FlowPhase.Combat:
                    {
                        if (Combat == null) return false;
                        ArcanaCombat ck = CombatOf(i, out int h);
                        if (h == BossId) return !Combat.Announcing;
                        HeroUnit u = ck.Hero(h);
                        return u == null || !u.Alive || u.Ended;
                    }
            }
            return false;
        }

        public FlowView ViewFor(int seat)
        {
            var v = new FlowView
            {
                player = seat, phase = (int)Phase, playerCount = N, chapterOrder = ChapterOrder, chapterCount = Opt.Chapters.Count,
                chapterId = Chapter.Id, chapterName = Chapter.Name, chapterSubtitle = Chapter.Subtitle, lastChapter = LastChapter,
                dime = Run.DimeGauge, dimeMax = Math.Max(Opt.DimeMax, Run.DimeGauge), music = Music()
            };
            if (!Started || seat < 0 || seat >= N) return v;
            HeroLoadout me = Run.Party[seat];
            bool poss = seat == Run.Possessed;
            FillEyes(v);
            v.possessed = poss; v.gold = me.Gold; v.hp = me.Hp; v.maxHp = Run.MaxHpOf(seat); v.classId = me.ClassId;
            v.voiceChat = Phase == FlowPhase.Tribunal || Phase == FlowPhase.Trial || Phase == FlowPhase.Council || (Phase == FlowPhase.Event && _ev != null && _ev.Vocal);
            bool mum = _mum && Phase != FlowPhase.Combat;
            for (int i = 0; i < N; i++)
            {
                HeroLoadout l = Run.Party[i];
                bool told = !mum || i == seat;
                v.seats.Add(new SeatV { player = i, name = l.Name, classId = l.ClassId, hp = l.Hp, maxHp = Run.MaxHpOf(i), deckCount = l.Deck.Count, ready = told && SeatReady(i), bag = told || Phase != FlowPhase.Bag ? BagNameOf(i) : "", robotLimb = l.RobotLimb, lostArm = l.LostArm, prison = l.InPrison, dejaVu = l.DejaVu, fez = Run.Fez == i, bicorne = ChiefForLife == i, chief = Chief == i, watched = Watched == i, bons = BonsOf(i), pin = PinOf(i), pinnedBy = PinnedBy(i), relics = l.Relics.Where(id => Cat.Relics.ContainsKey(id)).Select(id => RelicOf(Cat.Relics[id], true)).ToList(),
                    fioles = FiolesOf(SeatFioles(i)), fioleSlots = Cat.Balance.FioleSlots });
            }
            v.sheep = Run.SheepFights;
            v.fez = Run.Fez; v.bicorne = ChiefForLife; v.chief = Chief; v.watched = Watched; v.chairs = Run.ChairFights; v.chairHit = Run.ChairHit; v.quiet = Run.QuietFights;
            v.cats = Run.Cats.On; v.catLife = Run.Cats.On && Run.Cats.Life; v.catCard = me.CatCard;
            FillGrid(v, seat);
            for (int i = 0; i < me.Deck.Count; i++) v.deck.Add(CardOf(me.Deck[i], i));
            v.notice = new NoticeV { id = _noticeId, title = _noticeTitle, lines = new List<string>(_noticeLines) };
            v.notice.tiles = _noticeTiles.Select(t => t.Copy()).ToList();
            v.notice.sub = _noticeSub;
            FillUpgrades(v, seat);
            if (_noticeCard != null)
            {
                NoticeV c = _noticeCard, n = v.notice;
                n.votes = new List<int>(c.votes); n.choices = new List<string>(c.choices); n.tally = new List<int>(c.tally);
                n.focus = c.focus; n.winner = c.winner; n.stamp = c.stamp; n.verdict = c.verdict; n.rest = new List<string>(c.rest);
                if (c.sub.Length > 0) n.sub = c.sub;
                n.gifts = c.gifts.Select(g => new GiftV { player = g.player, kind = g.kind, id = g.id, name = g.name, text = g.text }).ToList();
            }

            // la carte du chapitre (toujours envoyée : l'onglet CARTE s'ouvre à tout moment)
            foreach (MapNode n in Nodes)
            {
                if (n.Hidden) continue;
                bool pick = Phase == FlowPhase.Map && _pathOptions.Contains(n.Id);
                NodeXY(n, out float nx, out float ny);
                var nv = new NodeV
                {
                    id = n.Id, column = n.Column, row = n.Row, kind = (int)n.Kind, label = NodeLabel(n),
                    x = nx, y = ny, hand = n.Hand && !n.Visited,
                    state = n.Id == Current ? 2 : pick ? 3 : n.Visited ? 1 : 0
                };
                nv.next.AddRange(n.Next.Where(id => !Nodes[id].Hidden));
                v.map.nodes.Add(nv);
            }
            foreach (Stroke st in _strokes)
                v.map.strokes.Add(new StrokeV { player = st.Player, classId = Run.Party[st.Player].ClassId, pts = new List<int>(st.Pts) });
            MapNode sn = _secretNode >= 0 && _secretNode < Nodes.Count ? Nodes[_secretNode] : null;
            v.map.secretRevealed = sn != null && !sn.Hidden;
            v.map.secretName = v.map.secretRevealed ? Chapter.SecretName : "";
            if (Phase == FlowPhase.Map)
            {
                v.map.options.AddRange(_pathOptions);
                v.map.myVote = _pathBallot[seat];
                for (int i = 0; i < N; i++)
                    if (_pathBallot[i] >= 0) { v.map.votedCount++; v.map.ballots.Add(new BallotV { player = i, option = _pathBallot[i] }); }
            }

            if (Phase == FlowPhase.Combat && Combat != null) FillCombat(v, seat);
            if (Phase == FlowPhase.Reward)
            {
                v.reward.done = _rewardDone[seat];
                v.reward.goldGained = _lastGold;
                v.reward.selfBled.AddRange(_lastBled); v.reward.bledBack.AddRange(_lastBack);
                v.reward.recap.AddRange(_lastRecap);
                v.reward.hidden = _rewardHidden;
                v.reward.fight = _rewardFight;
                if (seat < _packTook.Length) { v.reward.took = _packTook[seat] ?? ""; if (_packGone[seat] != null) v.reward.gone.AddRange(_packGone[seat]); }
                if (!v.reward.done && seat < _packs.Length && _packs[seat] != null)
                {
                    string mine = Run.StyleOf(seat);
                    v.reward.packSize = _packs[seat].Count == 0 ? 1 : _packs[seat].Max(p => p.Cards.Count);
                    v.reward.packRemove = v.reward.packSize > 1 ? Run.PackRemoveNow : 0;   // 1 en partie à chapitres, 2 sur la grande carte
                    for (int i = 0; i < _packs[seat].Count; i++)
                    {
                        CardPack pk = _packs[seat][i];
                        var pv = new PackV { index = i, id = pk.Id ?? "", name = pk.Name ?? "", text = pk.Text ?? "", style = pk.Style ?? "", mine = pk.Mine, remove = pk.Cards.Count > 1 ? pk.Remove : 0, sort = pk.Cards.Count > 1 ? Run.SortCount(seat) : 0 };   // compté sur le deck d'aujourd'hui, comme le fera TakePack
                        for (int c = 0; c < pk.Cards.Count; c++)
                        {
                            CardV cv = CardOf(pk.Cards[c], c);
                            cv.myStyle = cv.style.Length > 0 && pk.Cards[c].InStyle(mine);
                            cv.goesWith = Run.GoesWithLine(seat, pk.Cards[c]) ?? "";
                            pv.cards.Add(cv);
                        }
                        v.reward.packs.Add(pv);
                    }
                    // paquets d'une seule carte : l'ancienne liste reste remplie (une carte = un souvenir)
                    if (v.reward.packSize <= 1)
                    {
                        for (int i = 0; i < _offers[seat].Count; i++)
                        {
                            CardV cv = CardOf(_offers[seat][i], i);
                            cv.myStyle = cv.style.Length > 0 && _offers[seat][i].InStyle(mine);
                            cv.goesWith = Run.GoesWithLine(seat, _offers[seat][i]) ?? "";
                            v.reward.offers.Add(cv);
                        }
                    }
                }
            }
            if (Phase == FlowPhase.Bag)
            {
                List<StartBonus> bags = Run.BagOffers(seat);
                for (int i = 0; i < bags.Count; i++)
                {
                    v.bag.offers.Add(BagOf(bags[i], i));
                    if (bags[i].Id == me.Bag) v.bag.mine = i;
                }
            }
            if (Phase == FlowPhase.Event && _ev != null) FillEvent(v, seat);
            if (Phase == FlowPhase.Council) FillCouncil(v, seat);
            if (Phase == FlowPhase.Fair) FillFair(v, seat);
            if (Phase == FlowPhase.Live) FillLive(v, seat);
            if (Phase == FlowPhase.Hotel)
            {
                v.hotel.action = _hotelAction[seat];
                v.hotel.ready = _hotelReady[seat];
                v.hotel.healAmount = _hotelHealed[seat];
                v.hotel.healed.AddRange(_hotelHealed);
                for (int i = 0; i < _shop[seat].Count; i++)
                {
                    ShopItem s = _shop[seat][i];
                    var sv = new ShopItemV { index = i, kind = s.Kind, price = s.Price, sold = s.Sold };
                    if (s.Kind == "carte") { sv.id = s.Card.Id; sv.name = s.Card.Name; sv.card = CardOf(s.Card, i, s.Price); sv.text = sv.card.text; }
                    else if (s.Kind == "fiole") { sv.id = s.Fiole.Id; sv.name = s.Fiole.Name; sv.text = s.Fiole.Text; sv.rare = s.Fiole.Rare; sv.louche = s.Fiole.Louche; }
                    else if (s.Kind == "mention") { sv.id = s.Mention.Id; sv.name = "Mention « " + s.Mention.Name + " »"; sv.text = s.Mention.Text; sv.needsCard = true; }
                    else if (s.Kind == "soin")
                    {
                        sv.id = "nuit"; sv.name = "Une nuit de plus"; sv.heal = NightHeal(seat);
                        sv.text = "La Taupe te garde ta chambre : tu gagnes " + sv.heal + " PV, une fois par passage.";
                        sv.full = Run.Party[seat].Hp >= Run.MaxHpOf(seat);
                    }
                    else if (s.Kind == "grand_oubli")
                    {
                        int n = Cat.Balance.TrimKeep;
                        sv.id = "grand_oubli"; sv.name = "Le Grand Oubli"; sv.keep = n;
                        sv.text = "Ne garde que " + n + " cartes de ton deck, celles que tu choisis. Les autres sont oubliées pour de bon.";
                        sv.full = me.Deck.Count <= n;
                        if (!sv.full && !s.Sold) sv.keepHint = Run.TrimHint(seat);
                    }
                    else { sv.id = "retrait"; sv.name = "Oublier une carte"; sv.text = "Retire une carte de ton deck, pour de bon."; sv.needsCard = true; }
                    v.hotel.shop.Add(sv);
                }
                FillSlot(v, seat);
                FillDevil(v, seat);
                FillSuite(v, seat);
                FillEnvelope(v, seat);
            }
            if (Phase == FlowPhase.Tribunal)
            {
                v.tribunal.myVote = _tribBallot[seat];
                v.tribunal.votedCount = _tribBallot.Count(b => b != -2);
                for (int i = 0; i < N; i++)
                    v.tribunal.candidates.Add(new OptionV { index = i, label = Run.Party[i].Name, text = Run.Party[i].ClassId, allowed = i != seat });
            }
            if (Phase == FlowPhase.Over)
            {
                bool table = Run.Outcome == RunOutcome.Table;
                string who = Run.Possessed >= 0 ? Run.Party[Run.Possessed].Name : "Personne";
                v.over = new OverV
                {
                    winner = table ? "restes" : "melchisedech",
                    title = table ? "IL RESTE TOUJOURS UN RESTE" : "PRÊTRE POUR TOUJOURS",
                    text = table
                        ? (Run.Possessed >= 0 ? "Melchisedec tombe et lâche " + (who.StartsWith("Le ") ? "le " + who.Substring(3) : who) + ". " : "Melchisedec tombe. ") + "Le Paradis se referme comme un livre."   // pas d'accord sur le nom : ce peut être un pseudo
                        : "Les Restes sont tombés. " + who + " portait Melchisedec, et s'assoit à table. Le pain est servi.",
                    possessedPlayer = Run.Possessed, chaptersCleared = FloorsCleared(table), exorcisms = Run.Exorcisms, wrongVerdicts = Run.WrongVerdicts,
                    awards = Awards()
                };
                v.over.piece = Unlocks.Earned(Run.Outcome, Run.Possessed, seat) ?? "";
                v.over.pageWon = ArcanaPages.Won(Run.Outcome, Run.Possessed, seat);
                v.over.pagesOpen = Run.Pages;
            }

            FillClues(v, seat);

            // ce que seul le possédé voit
            if (poss && Phase != FlowPhase.Over)
            {
                SecretV s = v.secret;
                // sur la grande carte, la boutique de l'ombre n'existe plus (SecretBuy est refusé) : la vue le dit, sinon le possédé robot
                // tentait un achat refusé à l'hôtel et repartait aussitôt, sans rien acheter ni passer au Manchot (vu au Sim le 10 décembre)
                s.active = true; s.dime = Run.Dime; s.canBuy = Phase != FlowPhase.Combat && !GridOn;
                if (Run.Objective != null && Phase == FlowPhase.Combat) { s.objectiveName = Run.Objective.Name; s.objectiveText = Run.Objective.Text; }
                if (EyesOn) { FillEyesSecret(s, seat); BossLoadout fl = Run.FinalLoadout(); s.finalNotes.AddRange(fl.Notes); s.finalShort.AddRange(fl.Short); return v; }
                List<PossessedBuy> open = Run.Shop();
                int idx = 0;
                foreach (PossessedBuy b in Cat.Buys.Values)
                    s.shop.Add(new ShopItemV { index = idx++, kind = "secret", id = b.Id, name = b.Name, text = b.Text, price = b.Cost, sold = !open.Contains(b), secret = true });
                foreach (string id in Run.Seals) s.seals.Add(Cat.Buys[id].Name);
                foreach (string id in Run.Pending) s.pending.Add(Cat.Buys[id].Name);
                s.finalNotes.AddRange(Run.FinalLoadout().Notes);
            }
            return v;
        }

        private void FillCombat(FlowView v, int seat)
        {
            ArcanaCombat k = CombatOf(seat, out int hero);
            bool rogue = k != Combat;   // la Révélation : le révélé regarde son propre combat
            PlayerView pv = k.ViewFor(hero);
            CombatV c = v.combat;
            c.canResume = hero != BossId && k.CanResumeTurn(hero);
            c.duel = Duel != null; c.duelRogue = Duel != null ? _gRevealer : -1; c.duelRogueTurn = Duel != null && Duel.RogueTurn;
            c.encounterId = k.Encounter != null ? k.Encounter.Id : "";
            c.wager = k.WagerHpPercent > 0;
            c.encounterName = k.Encounter != null ? k.Encounter.Name : "";
            c.round = k.Round; c.final = Final; c.bossPlayer = Final ? Run.Possessed : -1; c.announcing = k.Announcing;
            c.iAmBoss = hero == BossId; c.myHero = hero == BossId ? -1 : hero; c.maxEnergy = pv.EnergyMax;
            foreach (HeroView h in pv.Heroes)
            {
                HeroUnit u = k.Hero(h.Id);
                c.heroes.Add(new HeroV
                {
                    id = h.Id, player = rogue ? seat : SeatOf(h.Id), name = h.Name, classId = h.ClassId, hp = h.Hp, maxHp = h.MaxHp, armor = h.Armor, force = h.Force,
                    alive = u != null && u.Alive, ended = h.Ended, taunt = u != null && u.Taunt, sealedOff = u != null && u.Sealed, energy = h.Energy, handCount = h.HandCount, drawCount = h.DrawCount,
                    discardCount = h.DiscardCount, exhaustCount = h.ExhaustCount, played = u != null ? u.CardsPlayed : 0,
                    forge = h.Forge, startHp = h.StartHp, flame = h.Flame, candleSlots = h.CandleSlots, candles = new List<int>(h.Candles), candleCharges = new List<int>(h.CandleCharges),
                    shadow = h.Shadow, shadowPlays = h.ShadowPlays, guardedBy = u != null ? u.GuardedBy : -1, robotLimb = h.RobotLimb, lostArm = u != null && u.LostArm, cell = u != null && u.Cell,
                    fioles = FiolesOf(h.Fioles, h.Id == hero && u != null && u.Alive && !u.Ended && !k.Announcing && !k.Over),
                    shown = h.Shown, assaultHeldUp = h.AssaultHeldUp, shownCover = h.ShownCover, jailed = h.Jailed, jailBreak = h.JailBreak,
                    statuses = StatusesOf(h.Statuses),
                    open = u != null && u.Open, openHand = OpenHand(u),
                    hasFamiliar = h.Familiar != null,
                    familiar = h.Familiar == null ? new FamiliarV() : new FamiliarV
                    {
                        id = h.Familiar.Id, name = h.Familiar.Name, hp = h.Familiar.Hp, maxHp = h.Familiar.MaxHp,
                        bite = h.Familiar.Bite, burn = h.Familiar.Burn, all = h.Familiar.All, text = h.Familiar.Text ?? ""
                    }
                });
                if (h.Id != hero || h.Hand == null) continue;
                c.energy = h.Energy;
                for (int i = 0; i < h.Hand.Count; i++)
                {
                    CardView cv = h.Hand[i];
                    ArcanaCard d = Cat.Cards[cv.Id];
                    c.hand.Add(new CardV
                    {
                        index = i, id = cv.Id, name = cv.Name, text = cv.Text, cost = cv.Cost, baseCost = cv.PrintedCost, costWhy = cv.CostWhy ?? "", playable = cv.Playable, aim = (int)cv.Aim,
                        kind = KindName(cv.Kind), classId = Frame(d), rarity = cv.Rarity.ToString().ToLowerInvariant(), glyph = Glyph(cv.MainOp, cv.Kind),
                        up = cv.Up, louche = d.Louche, shadowText = cv.ShadowText ?? "", shadowFull = cv.ShadowFull ?? "", textBase = cv.TextBase ?? "", shadowBase = cv.ShadowBase ?? "", fallsOn = cv.FallsOn, atout = d.Rarity == Rarity.Atout,
                        breakIn = cv.BreakIn, uses = cv.Uses,
                        aimed = cv.Aimed.Select(a => new AimedV { target = a.Target, text = a.Text, basis = a.Basis ?? "" }).ToList(),
                        ephemeral = u != null && i < u.Hand.Count && u.Hand[i].Ephemeral,
                        pick = d.Effects.Any(f => f.Op == Op.DiscardPick || f.Op == Op.ExhaustPick || f.Op == Op.CopyPick || f.Op == Op.GiveCard) ? 1 : 0
                    });
                }
                if (u != null)
                {
                    // Mes piles, à consulter à tout moment : la pioche est rangée par nom (son ordre reste caché), la défausse et l'oubli dans l'ordre d'arrivée.
                    int n = 0;
                    foreach (CardInst ci in u.Draw.OrderBy(x => x.Label, StringComparer.Ordinal).ThenBy(x => x.Up)) c.drawPile.Add(CardOf(ci, n++));
                    n = 0; foreach (CardInst ci in u.Discard) c.discardPile.Add(CardOf(ci, n++));
                    n = 0; foreach (CardInst ci in u.Exhausted) c.exhaustPile.Add(CardOf(ci, n++));
                }
                if (h.Possessed)
                {
                    c.voices = h.Voices;
                    // les trois yeux : plus de Voix, les deux yeux de combat (index 5 l'Œil qui frappe, sur un héros ; 6 l'Œil qui réveille, sur un ange)
                    if (EyesOn && k.EyesMode)
                        foreach (ShadowOp op in new[] { ShadowOp.OeilFrappe, ShadowOp.OeilReveil })
                        {
                            List<int> aims = k.VoiceTargets(op);
                            int eye = op == ShadowOp.OeilFrappe ? ArcanaRun.EyeFrappe : ArcanaRun.EyeReveil;
                            c.voiceOptions.Add(new OptionV { index = (int)op, label = ArcanaRun.EyeNames[eye], text = EyeText(eye), allowed = h.Voices > 0 && aims.Count > 0, targets = aims });
                        }
                    // chaque Voix dit ce qu'elle peut viser (des anges ou des héros) : l'écran ne propose que ces cibles
                    else for (int i = 0; i < FlowContent.VoiceNames.Length; i++)
                    {
                        List<int> aims = k.VoiceTargets((ShadowOp)i);
                        c.voiceOptions.Add(new OptionV { index = i, label = FlowContent.VoiceNames[i], text = FlowContent.VoiceTexts[i], allowed = h.Voices > 0 && aims.Count > 0, targets = aims });
                    }
                }
            }
            foreach (FoeView f in pv.Foes)
            {
                var fv = new FoeV
                {
                    id = f.Id, foeId = f.FoeId, name = f.Name, hp = f.Hp, maxHp = f.MaxHp, gobbleAt = f.GobbleAt, armor = f.Armor, alive = f.Hp > 0, force = f.Force, weak = f.Weak,
                    intentText = f.Intent ?? "", playedBySomeone = f.PlayedBySomeone,
                    ruleName = f.RuleName ?? "", rule = f.Rule ?? "", ruleState = f.RuleState ?? "", bound = f.Bound, shadowBy = f.ShadowBy, finger = f.Finger, cage = f.Cage,
                    link = f.Link ?? "", linkHero = f.LinkHero, linkTitle = f.LinkTitle ?? "", linkText = f.LinkText ?? "",
                    heroClass = f.HeroClass ?? "", heroPlayer = f.HeroId < 0 || Duel == null ? -1 : rogue ? SeatOf(f.HeroId) : _gRevealer,
                    strike = FlowContent.StrikeOf(f.FoeId), strikeAll = FlowContent.StrikeAllOf(f.FoeId), death = FlowContent.DeathOf(f.FoeId)
                };
                if (f.Marks != null) fv.marks.AddRange(f.Marks);
                fv.statuses = StatusesOf(f.Statuses);
                if (f.Tagged != null) fv.tagged.AddRange(f.Tagged);
                if (f.AssaultMissing != null) fv.assaultMissing.AddRange(f.AssaultMissing);
                FoeUnit fu = k.Foes.FirstOrDefault(x => x.Id == f.Id);
                if (fu != null) fv.counter = fu.Counter;
                // La Main, poing fermé : son coup n'est plus la main à plat, c'est le poing. Le Pouce qui écrase et l'Auriculaire
                // qui donne ses pichenettes : un seul doigt s'abat sur le héros.
                if (fu != null && f.FoeId == "main_dieu")
                {
                    if (fu.Counter <= 1) { fv.strike = "poing"; fv.strikeAll = "poing"; }
                    else if (f.Finger == 0 || f.Finger == 4) fv.strike = "doigt";
                }
                foreach (IntentView iv in f.Intents)
                    fv.intents.Add(new IntentV { kind = iv.Hidden && iv.Text == "?" ? "inconnu" : IntentKindName(iv.Kind), value = iv.Amount, hits = iv.Hits, target = iv.Target, hidden = iv.Hidden, text = iv.Text ?? "", title = iv.Title ?? "", help = iv.Help ?? "", picto = iv.Picto ?? "" });
                c.foes.Add(fv);
            }
            if (pv.Boss != null)
            {
                c.bossEnergy = pv.Boss.Energy; c.bossEnergyMax = pv.Boss.EnergyMax; c.bossHiddenLeft = pv.Boss.HiddenLeft; c.bossVeil = pv.Boss.VeilAll;
                c.bossDraw = pv.Boss.DrawCount; c.bossDiscard = pv.Boss.DiscardCount;
                for (int i = 0; i < pv.Boss.Hand.Count; i++)
                {
                    BossCardView b = pv.Boss.Hand[i];
                    c.bossHand.Add(new CardV
                    {
                        index = i, id = b.Id, name = b.Name, text = b.Text, textBase = b.TextBase ?? "", cost = b.Cost, playable = b.Playable, aim = b.NeedsTarget ? 2 : 0,
                        kind = "boss", classId = "malediction", rarity = "boss", glyph = BossGlyph(b.MainOp),
                        flavor = Cat.BossCards.TryGetValue(b.Id, out BossCard bc) && bc.Flavor != null ? bc.Flavor : ""
                    });
                }
                c.bossNotes.AddRange(Run.FinalLoadout().Notes);
            }
        }

        /// La main d'un héros qui joue à découvert (sous surveillance, ou L'Œil de la Taupe) : toute la table la voit.
        private List<CardV> OpenHand(HeroUnit u)
        {
            var l = new List<CardV>();
            if (u == null || !u.Open) return l;
            for (int i = 0; i < u.Hand.Count; i++) l.Add(CardOf(u.Hand[i], i));
            return l;
        }

        private static string BossGlyph(string op)
        {
            switch (op)
            {
                case "Attack": case "AttackAll": case "Anvil": case "Swoop": case "DarkBubble": case "Hunt": return "croc";
                case "Armor": case "Shell": case "Eel": return "bouclier";
                case "Scorch": case "Bellows": return "flamme";
                case "Steal": case "Pawn": return "crane";
                case "HealAllies": return "coeur";
                case "Strengthen": return "flamme";
                case "Stigma": case "Purge": case "Dissonance": return "crane";
                case "Numb": case "NumbAll": return "goutte";
                default: return "oeil";
            }
        }

        private static RelicV RelicOf(Relic r, bool allowed) => new RelicV { id = r.Id, name = r.Name, text = r.Text, classId = r.ClassId ?? "", insigne = r.Insigne, allowed = allowed, trophy = r.Trophy, how = r.How ?? "", louche = r.Louche, page = r.Page };

        private void FillEvent(FlowView v, int seat)
        {
            EventV e = v.evt;
            e.id = _ev.Id; e.title = _ev.Name; e.text = _ev.Text; e.vocal = _ev.Vocal; e.discussSeconds = _ev.DiscussSeconds;
            e.secretZone = _evSecret; e.stage = _evStage; e.personal = _ev.Personal;
            e.mode = _ev.Naming ? 5 : (int)_ev.Mode;
            bool designate = _ev.Naming || _ev.Mode == VoteMode.Designate;
            if (designate)
            {
                // la règle (quand il y en a une) dit déjà ce que promet le choix : la phrase de l'option s'y répétait (lot R, 11 déc.)
                if (_ev.Options.Count > 0 && string.IsNullOrEmpty(_ev.Rules)) e.text += " " + _ev.Options[0].Text;
                for (int i = 0; i < N; i++)
                    e.options.Add(new OptionV { index = i, label = Run.Party[i].Name, text = Run.Party[i].ClassId, allowed = !_ev.Naming || i != seat });
                if (_ev.Naming && !_ev.Bread) e.options.Add(new OptionV { index = -1, label = "Rien à déclarer", text = "" });
            }
            else if (_ev.Doors && _doorOrder != null && seat >= 0 && seat < _doorOrder.Length)
                foreach (int i in _doorOrder[seat])
                    e.options.Add(new OptionV { index = i, label = _ev.Options[i].Label, text = _ev.Options[i].Text });
            else
                for (int i = 0; i < _ev.Options.Count; i++)
                    e.options.Add(new OptionV { index = i, label = _ev.Options[i].Label, text = _ev.Options[i].Text });
            e.doors = _ev.Doors; e.silence = _ev.Silence;
            e.myVote = _evBallot[seat];
            e.votedCount = _evBallot.Count(b => b != -2);
            bool pub = !_ev.Naming && (_ev.Mode == VoteMode.Public || _ev.Mode == VoteMode.Designate);
            if (pub)
                for (int i = 0; i < N; i++)
                    if (_evBallot[i] != -2) e.ballots.Add(new BallotV { player = i, option = _evBallot[i] });
            if (seat == Run.Possessed && _ev.Extra != null && _evStage == 0)
            {
                e.canExtra = !_extraCast; e.extraCast = _extraCast;
                e.extraLabel = _ev.Extra.Label + " : " + _ev.Extra.Text;
            }
            e.rules = _ev.RulesFor(N) ?? ""; e.beforeCombat = _ev.BeforeCombat;
            if (seat == Run.Possessed && _ev.Spoiled != null && _evStage == 0 && _evVote != null) { e.canSpoil = true; e.spoil = _evVote.Spoil; e.spoilLabel = _ev.Doors || _ev.Ordeal || _ev.ColdBlood ? _ev.Spoiled.Label : ""; }
            // La Cène : le bouton du possédé pour empoisonner son pain (pas de vote ouvert : c'est un tour de noms, comme le Guichet)
            if (seat == Run.Possessed && _ev.Bread && _evStage == 0) { e.canSpoil = true; e.spoil = _cenePoison; e.spoilLabel = _ev.Spoiled.Label; }
            // L'Onction : seul le possédé sait quelle fiole est la bonne (tirée à l'ouverture du vote).
            if (_ev.Vials && seat == Run.Possessed && _evStage == 0)
                foreach (OptionV o in e.options) if (o.index == Run.VialGood) o.text = "Tu le sais, toi : c'est la bonne. " + o.text;
            if (_evStage == 2 && _chest != null)
            {
                foreach (string id in _chest) e.relics.Add(RelicOf(Cat.Relics[id], Run.CanUse(seat, Cat.Relics[id])));
                e.myRelic = _chestWish[seat];
                e.votedCount = _chestWish.Count(w => w != -2);
            }
            if (_evStage == 3 && _insignes != null)
            {
                foreach (Relic r in _insignes) e.relics.Add(RelicOf(r, seat == _insigneFor));
                e.relicFor = _insigneFor;
            }
            if (_evStage == 1)
            {
                e.judge = Run.PendingHammer;
                for (int i = 0; i < FlowContent.SanctionNames.Length; i++)
                    e.sanctions.Add(new OptionV { index = i, label = FlowContent.SanctionNames[i], text = FlowContent.SanctionTexts[i] });
            }
        }
    }
}
