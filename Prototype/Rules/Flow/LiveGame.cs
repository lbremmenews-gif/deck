using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Deck.Rules.Flow
{
    // ===================================================================================================
    // Les événements en mini-jeux (demande de Loïc du 24 décembre 2026 : « j'aime pas trop les événements où les joueurs doivent juste faire
    // un choix […] j'aime bien où c'est comme une sorte de mini-jeu, par exemple les backrooms »).
    //
    //   Toute la table joue EN MÊME TEMPS, dans la même scène, pendant une minute environ. Personne n'a toutes les informations : il faut se
    //   parler. Le possédé peut mentir ou tirer dans l'autre sens, et rien ne le montre du doigt.
    //
    //   L'hôte fait tourner le jeu (Step), reçoit les mains des joueurs (Input) et rend à chacun ce qu'il a le droit de voir (ViewFor).
    //   Rien d'autre que ce résultat (LiveResult) n'entre dans la partie : la sauvegarde rejoue le résultat, jamais les gestes.
    //   Déroulé, tirage et récompenses : ArcanaGame.Live.cs. Écrans : UI/CombatScreen.Live*.cs. Notice : Docs/MINI_JEUX.md.
    //
    //   Repère de toutes les positions : la scène de 1920 x 1080, y vers le bas.
    // ===================================================================================================

    /// Ce que fait la main d'un joueur : où elle est, si elle tient le clic, et un geste (act >= 0) quand il en fait un.
    [Serializable]
    public sealed class LiveInput
    {
        public float x = 960f, y = 540f;
        public bool held;
        public int act = -1;     // le sens dépend du jeu (voir chaque jeu) ; -1 : aucun geste
        public LiveInput() { }
        public LiveInput(float x, float y, bool held = false, int act = -1) { this.x = x; this.y = y; this.held = held; this.act = act; }
    }

    /// Un mot crié à toute la table (une bulle sur l'écran de chacun). Un joueur crie d'un clic ; un robot aussi.
    [Serializable]
    public sealed class LiveBarkV { public int serial; public int seat; public float at; public string text = ""; }

    /// La scène vue d'un joueur, envoyée par l'hôte plusieurs fois par seconde. Seul le bloc du jeu en cours est rempli.
    [Serializable]
    public sealed class LiveV
    {
        public string id = "";
        public int serial;               // monte à chaque mini-jeu de la partie
        public int tick;                 // monte à chaque envoi : l'écran ignore ce qui arrive en retard
        public float t;                  // le temps écoulé depuis le « partez » (négatif pendant le décompte)
        public float left;               // ce qui reste
        public bool over;
        public int level;                // à la fin : 2 réussi, 1 à moitié, 0 raté
        public List<LiveBarkV> barks = new List<LiveBarkV>();
        public OuijaV ouija = new OuijaV();
        public StatueV statue = new StatueV();
        public GardeV garde = new GardeV();
        public CassetteV cassette = new CassetteV();
        public MandelaV mandela = new MandelaV();
        public ZoneV zone = new ZoneV();
        public RadioV radio = new RadioV();
        public PapeV pape = new PapeV();
        public ChambreV chambre = new ChambreV();
        public ChampV champ = new ChampV();
        public EtablesV etables = new EtablesV();
        public MachinV machin = new MachinV();
        public SeauV seau = new SeauV();
        public PassagerV passager = new PassagerV();
        public CubeV cube = new CubeV();
        public BoisV bois = new BoisV();
        public ChaineV chaine = new ChaineV();
        public TricycleV tricycle = new TricycleV();
        public BorgneV borgne = new BorgneV();
        public SacreV sacre = new SacreV();
        public ManonV manon = new ManonV();
    }

    /// La scène part quinze fois par seconde vers chaque invité avec un bloc par jeu, et un seul est rempli : les vingt autres, vides, pesaient les
    /// trois quarts de l'envoi. Trim les ôte au départ (Net/NetCodec.PackLive) ; à l'arrivée, un bloc absent reste comme neuf (UnpackLive).
    public static class LiveWire
    {
        private static List<string> _empty;

        /// json : la scène écrite ; write : ce qui l'a écrite (la JsonUtility dans Unity), pour savoir à quoi ressemble un bloc vide.
        public static string Trim(string json, Func<object, string> write)
        {
            _empty ??= Empty(write(new LiveV()));
            var s = new System.Text.StringBuilder(json.Length);
            int at = 0;
            foreach (string e in _empty)
            {
                int k = json.IndexOf(e, at, StringComparison.Ordinal);
                if (k < 0) continue;   // le bloc du jeu en cours
                s.Append(json, at, k - at); at = k + e.Length;
            }
            return s.Append(json, at, json.Length - at).ToString();
        }

        /// Les blocs d'une scène neuve, chacun avec la virgule qui le précède : ,"ouija":{…}
        private static List<string> Empty(string blank)
        {
            var list = new List<string>();
            const string last = "\"barks\":[]";   // le dernier champ avant les blocs (LiveV)
            int at = blank.IndexOf(last, StringComparison.Ordinal);
            if (at < 0) return list;
            for (at += last.Length; at < blank.Length && blank[at] == ',';)
            {
                int from = at, deep = 0;
                do { if (blank[at] == '{') deep++; else if (blank[at] == '}') deep--; at++; } while (at < blank.Length && (deep > 0 || blank[at - 1] != '}'));
                list.Add(blank.Substring(from, at - from));
            }
            return list;
        }
    }

    /// Le résultat : c'est tout ce que la partie retient. level : 2 réussi, 1 à moitié, 0 raté ; n et m : deux nombres pour le compte rendu.
    public sealed class LiveResult
    {
        public int Level, N, M;
        public string Encode() => string.Join(",", new[] { Level, N, M }.Select(x => x.ToString(CultureInfo.InvariantCulture)));
        public static LiveResult Decode(string s)
        {
            string[] p = (s ?? "").Split(',');
            var v = new int[3];
            for (int i = 0; i < 3 && i < p.Length; i++) int.TryParse(p[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out v[i]);
            return new LiveResult { Level = Math.Max(0, Math.Min(2, v[0])), N = v[1], M = v[2] };
        }
    }

    /// Un mini-jeu en temps réel, sans rien d'Unity : il se joue aussi bien dans un essai, à mille images par seconde.
    public abstract class LiveGame
    {
        public const float Countdown = 3f, StepMax = 1f / 30f, BarkSeconds = 3f;
        public static readonly string[] Ids = { "ouija", "statue", "garde", "cassette", "mandela", "zone51", "radio", "pape", "chambre", "champ", "etables", "machin", "seau", "passager", "cube", "bois", "chaine", "tricycle", "borgne", "sacre", "manon" };
        /// Celui qui a sa propre case sur la carte (Le Sacre) : jamais tiré à un mystère.
        public static readonly string[] Placed = { "sacre" };
        /// Pas encore d'écran dans Unity : jamais tirés au sort en partie, mais les robots y jouent.
        public static readonly string[] Drafts = { };

        public string Id = "";
        public int Serial, N, Possessed = -1;
        public string[] Names = new string[0];
        public float T = -Countdown;
        public abstract float Length { get; }
        public bool Over { get; protected set; }
        /// Le jeu est fini depuis assez longtemps pour que tout le monde ait vu la dernière image : l'hôte peut rendre le résultat.
        public const float EndSeconds = 3f;
        /// Un jeu dont la fin raconte quelque chose peut demander un peu plus.
        protected virtual float EndTime => EndSeconds;
        public float OverFor { get; private set; }
        public bool Closed => Over && OverFor >= EndTime;
        protected Rng R;
        protected LiveInput[] In;
        protected readonly List<LiveBarkV> Barks = new List<LiveBarkV>();
        private int _barkSerial, _tick;
        private readonly float[] _barkAt = new float[8];

        /// seed : le même jeu repart pareil. possessed : le siège du possédé (-1 : personne).
        public static LiveGame Make(string id, int seats, int possessed, ulong seed, int serial = 1, IEnumerable<string> names = null)
        {
            LiveGame g = Fresh(id);
            g.Id = id; g.N = Math.Max(1, seats); g.Possessed = possessed; g.Serial = serial;
            g.R = new Rng(seed * 6364136223846793005UL + 1442695040888963407UL);
            g.In = Enumerable.Range(0, g.N).Select(_ => new LiveInput()).ToArray();
            g.Names = (names ?? Enumerable.Range(0, g.N).Select(i => "Joueur " + (i + 1))).ToArray();
            for (int i = 0; i < g._barkAt.Length; i++) g._barkAt[i] = -100f;
            g.Setup();
            return g;
        }

        private static LiveGame Fresh(string id)
        {
            switch (id)
            {
                case "ouija": return new LiveOuija();
                case "statue": return new LiveStatue();
                case "cassette": return new LiveCassette();
                case "mandela": return new LiveMandela();
                case "zone51": return new LiveZone();
                case "radio": return new LiveRadio();
                case "pape": return new LivePape();
                case "chambre": return new LiveChambre();
                case "champ": return new LiveChamp();
                case "etables": return new LiveEtables();
                case "machin": return new LiveMachin();
                case "seau": return new LiveSeau();
                case "passager": return new LivePassager();
                case "cube": return new LiveCube();
                case "bois": return new LiveBois();
                case "chaine": return new LiveChaine();
                case "tricycle": return new LiveTricycle();
                case "borgne": return new LiveBorgne();
                case "sacre": return new LiveSacre();
                case "manon": return new LiveManon();
                default: return new LiveGarde();
            }
        }

        protected abstract void Setup();
        protected abstract void Tick(float dt);
        protected virtual void Act(int seat, LiveInput i) { }
        protected abstract void Fill(LiveV v, int seat);
        public abstract LiveResult Result { get; }
        /// La main d'un robot, d'après ce que ce siège voit et entend. dt : le temps écoulé depuis la dernière fois.
        protected abstract LiveInput BotHand(int seat, float dt);

        /// L'hôte fait avancer le jeu ; bots : les sièges tenus par des robots.
        public void Step(float dt, ICollection<int> bots = null)
        {
            if (Over) { OverFor += dt; return; }
            while (dt > 0f && !Over)
            {
                float d = Math.Min(dt, StepMax); dt -= d;
                T += d;
                if (T < 0f) continue;
                if (bots != null) foreach (int b in bots) if (b >= 0 && b < N) Input(b, BotHand(b, d));
                Tick(d);
                Barks.RemoveAll(k => T - k.at > BarkSeconds);
                if (T >= Length) Finish();
            }
        }

        protected void Finish() { Over = true; }

        /// La main d'un joueur vient d'arriver.
        public void Input(int seat, LiveInput i)
        {
            if (Over || i == null || seat < 0 || seat >= N) return;
            i.x = Clamp(i.x, 0f, 1920f); i.y = Clamp(i.y, 0f, 1080f);
            In[seat] = i;
            if (i.act >= 0 && T >= 0f) Act(seat, i);
        }

        public LiveV ViewFor(int seat)
        {
            var v = new LiveV { id = Id, serial = Serial, tick = ++_tick, t = T, left = Math.Max(0f, Length - Math.Max(0f, T)), over = Over, level = Over ? Result.Level : 0 };
            foreach (LiveBarkV b in Barks) v.barks.Add(b);
            Fill(v, seat);
            return v;
        }

        /// Crier : une bulle pour toute la table. Pas plus d'une par seconde et par joueur. Rend faux si c'est trop tôt.
        protected bool Bark(int seat, string text)
        {
            if (seat < _barkAt.Length && T - _barkAt[seat] < 1f) return false;
            if (seat < _barkAt.Length) _barkAt[seat] = T;
            Barks.RemoveAll(b => b.seat == seat);
            Barks.Add(new LiveBarkV { serial = ++_barkSerial, seat = seat, at = T, text = text });
            return true;
        }

        /// Joue tout le jeu d'un coup avec des robots à tous les sièges (essais, simulateur, parties sans écran).
        public LiveResult PlayOut()
        {
            List<int> all = Enumerable.Range(0, N).ToList();
            for (int k = 0; k < 20000 && !Over; k++) Step(StepMax, all);
            return Result;
        }

        protected float F() => (float)((R.NextULong() >> 11) / 9007199254740992.0);
        protected float F(float a, float b) => a + (b - a) * F();
        protected static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
        protected static float Len(float x, float y) => (float)Math.Sqrt(x * x + y * y);
    }

    // =================================================================================================== LA PLANCHE OUIJA

    [Serializable]
    public sealed class OuijaV
    {
        public float x, y;               // la goutte
        public float shake;              // 0 à 1 : les doigts ne sont pas d'accord, elle tremble
        public string question = "";
        public string slots = "";        // le mot tel que je le vois : lettre gravée ou lettre que je connais, « ? » sinon
        public int done;                 // combien de lettres sont gravées
        public string known = "";        // « 1 » là où je connais la lettre, « 0 » sinon
        public bool mine;                // la prochaine lettre, c'est moi qui la connais
        public float dwell;              // 0 à 1 : la goutte est posée sur une lettre, elle se grave
        public int over = -1;            // la lettre sous la goutte (0 = A), -1 sinon
        public int candles;              // les bougies encore allumées
        public int stamp;                // monte à chaque lettre gravée ou refusée
        public int stampLetter = -1; public bool stampOk;
    }

    /// La Planche Ouija. Un esprit répond à une question par un mot de six lettres. Chacun connaît une ou deux lettres du mot, le possédé
    /// les connaît toutes. Tout le monde a un doigt sur la goutte : elle suit la moyenne des mains. Posée assez longtemps sur la bonne
    /// lettre, elle la grave ; sur une mauvaise, une bougie s'éteint. Clic sur une lettre : je la souffle à toute la table (act = la lettre).
    public sealed class LiveOuija : LiveGame
    {
        public static float Seconds = 50f, Speed = 760f, Reach = 150f, Radius = 44f, DwellTime = 0.7f, Ghost = 0.3f;
        public const int CandleCount = 3;
        public static readonly string[,] Words =
        {
            { "LEZARD", "Qui gouverne le monde ?" }, { "PIGEON", "Qui te surveille depuis le toit ?" }, { "MOUTON", "Comment on t'appelle, là-haut ?" },
            { "RITUEL", "Que font-ils au sous-sol ?" }, { "MASQUE", "Qu'y a-t-il sur ton visage ?" }, { "CLONES", "Par quoi a-t-on remplacé les stars ?" },
            { "COBAYE", "Qui es-tu vraiment ?" }, { "POISON", "Qu'y a-t-il dans l'eau du robinet ?" }, { "MIROIR", "Qui te regarde te brosser les dents ?" },
            { "ROBOTS", "Qui écrit les discours du Pape ?" }
        };

        public override float Length => Seconds;
        public string Word { get; private set; } = "";
        public int Done { get; private set; }
        public int Candles { get; private set; } = CandleCount;
        private string _question = "";
        private int[] _owner = new int[0];
        private float _x = 960f, _y = 860f, _vx, _vy, _shake, _dwell, _ghostA;
        private int _over = -1, _block = -1, _stamp, _stampLetter = -1;
        private bool _stampOk;
        private float[] _against = new float[0];
        // ce qui a été soufflé pour la lettre en cours : (siège, lettre)
        private readonly List<int[]> _said = new List<int[]>();
        private readonly HashSet<int> _liars = new HashSet<int>();
        private float[] _botSayAt, _botPullAt, _botJx, _botJy;
        private bool[] _botPull;

        /// Où est gravée une lettre (0 = A) : deux arcs de treize.
        public static void Spot(int letter, out float x, out float y)
        {
            int row = letter / 13, col = letter % 13;
            float u = (col - 6) / 6f;
            x = 960f + 640f * u; y = (row == 0 ? 440f : 610f) + 70f * u * u;
        }

        protected override void Setup()
        {
            int w = R.Next(Words.GetLength(0));
            Word = Words[w, 0]; _question = Words[w, 1];
            // chacun reçoit ses lettres à tour de rôle, dans un ordre tiré au sort : personne n'en manque
            var order = Enumerable.Range(0, N).ToList(); R.Shuffle(order);
            _owner = Enumerable.Range(0, Word.Length).Select(i => order[i % N]).ToArray();
            for (int i = _owner.Length - 1; i > 0; i--) { int j = R.Next(i + 1); int o = _owner[i]; _owner[i] = _owner[j]; _owner[j] = o; }
            _against = new float[N];
            _botSayAt = Enumerable.Range(0, N).Select(_ => F(0.7f, 1.6f)).ToArray();
            _botPullAt = new float[N]; _botPull = new bool[N]; _botJx = new float[N]; _botJy = new float[N];
            _ghostA = F(0f, 6.28f);
        }

        public int OwnerOf(int slot) => _owner[slot];
        public int NextLetter => Done < Word.Length ? Word[Done] - 'A' : -1;
        private bool Knows(int seat, int slot) => seat == Possessed || _owner[slot] == seat;

        protected override void Act(int seat, LiveInput i)
        {
            if (i.act > 25 || Done >= Word.Length) return;
            if (!Bark(seat, ((char)('A' + i.act)).ToString())) return;
            _said.RemoveAll(s => s[0] == seat);
            _said.Add(new[] { seat, i.act });
        }

        protected override void Tick(float dt)
        {
            // la goutte suit la moyenne des mains : chaque doigt tire vers sa souris, jamais plus fort qu'un autre ; l'esprit pousse un peu au hasard
            float sx = 0f, sy = 0f, force = 0f;
            Spot(Math.Max(0, NextLetter), out float gx, out float gy);
            for (int p = 0; p < N; p++)
            {
                float dx = In[p].x - _x, dy = In[p].y - _y, d = Len(dx, dy), k = d < 0.01f ? 0f : Math.Min(1f, d / Reach) / d;
                float fx = dx * k, fy = dy * k;
                sx += fx; sy += fy; force += Len(fx, fy);
                float gd = Len(gx - _x, gy - _y);
                if (gd > Radius && Len(fx, fy) > 0.5f && (fx * (gx - _x) + fy * (gy - _y)) / gd < -0.3f) _against[p] += dt;
            }
            _ghostA += dt * 1.1f;
            sx = sx / N + (float)Math.Cos(_ghostA) * Ghost * 0.5f; sy = sy / N + (float)Math.Sin(_ghostA * 1.3f) * Ghost * 0.5f;
            _shake += ((force / N - Len(sx, sy)) - _shake) * Math.Min(1f, dt * 6f);
            _vx += (sx * Speed - _vx) * Math.Min(1f, dt * 7f); _vy += (sy * Speed - _vy) * Math.Min(1f, dt * 7f);
            _x = Clamp(_x + _vx * dt, 260f, 1660f); _y = Clamp(_y + _vy * dt, 340f, 900f);

            int on = -1;
            for (int l = 0; l < 26; l++) { Spot(l, out float lx, out float ly); if (Len(lx - _x, ly - _y) < Radius) { on = l; break; } }
            if (on != _over) { _over = on; _dwell = 0f; if (on != _block) _block = -1; }
            if (on < 0 || on == _block) { _dwell = 0f; return; }
            _dwell += dt / DwellTime;
            if (_dwell < 1f) return;
            _dwell = 0f; _block = on; _stamp++; _stampLetter = on; _stampOk = on == NextLetter;
            if (_stampOk)
            {
                Done++; _said.Clear();
                for (int p = 0; p < N; p++) _botSayAt[p] = T + F(0.5f, 1.4f);
                if (Done >= Word.Length) Finish();
                return;
            }
            // une mauvaise lettre : la bougie s'éteint, et les robots ne croient plus celui qui l'avait soufflée
            foreach (int[] s in _said) if (s[1] == on) _liars.Add(s[0]);
            _said.RemoveAll(s => s[1] == on);
            if (--Candles <= 0) Finish();
        }

        public override LiveResult Result => new LiveResult
        {
            Level = Done >= Word.Length ? 2 : Done * 3 >= Word.Length * 2 ? 1 : 0, N = Done, M = (int)Math.Round(_against.Length == 0 ? 0f : _against.Max())
        };

        protected override void Fill(LiveV v, int seat)
        {
            OuijaV o = v.ouija;
            o.x = _x; o.y = _y; o.shake = Clamp(_shake, 0f, 1f); o.question = _question; o.done = Done; o.candles = Candles;
            for (int i = 0; i < Word.Length; i++)
            {
                bool k = Knows(seat, i);
                o.slots += i < Done || k || Over ? Word[i] : '?'; o.known += k ? '1' : '0';
            }
            o.mine = Done < Word.Length && Knows(seat, Done);
            o.dwell = Clamp(_dwell, 0f, 1f); o.over = _over; o.stamp = _stamp; o.stampLetter = _stampLetter; o.stampOk = _stampOk;
        }

        /// Un robot souffle sa lettre quand vient son tour (le possédé en souffle une fausse une fois sur trois), puis pousse vers la dernière
        /// lettre soufflée par quelqu'un qu'il croit encore. Le possédé tire à l'envers par à-coups.
        protected override LiveInput BotHand(int seat, float dt)
        {
            var hand = new LiveInput(960f, 720f);
            if (Done >= Word.Length) return hand;
            bool bad = seat == Possessed;
            if (T >= _botSayAt[seat] && _owner[Done] == seat)
            {
                _botSayAt[seat] = T + F(4f, 6f);
                hand.act = bad && R.Next(2) == 0 ? (NextLetter + 1 + R.Next(24)) % 26 : NextLetter;
            }
            int target = _owner[Done] == seat || bad ? NextLetter : -1;
            if (target < 0) for (int i = _said.Count - 1; i >= 0; i--) if (!_liars.Contains(_said[i][0])) { target = _said[i][1]; break; }
            if (target < 0) { hand.x = _x; hand.y = _y; return hand; }   // personne n'a parlé : il laisse son doigt où il est
            Spot(target, out float tx, out float ty);
            if (T >= _botPullAt[seat]) { _botPull[seat] = bad && R.Next(2) == 0; _botPullAt[seat] = T + F(0.9f, 1.8f); _botJx[seat] = F(-34f, 34f); _botJy[seat] = F(-34f, 34f); }
            tx += _botJx[seat]; ty += _botJy[seat];
            if (_botPull[seat]) { float dx = _x - tx, dy = _y - ty, d = Math.Max(1f, Len(dx, dy)); tx = _x + dx / d * 260f; ty = _y + dy / d * 260f; }
            hand.x = tx; hand.y = ty;
            return hand;
        }
    }

    // =================================================================================================== LA STATUE

    [Serializable]
    public sealed class StatueV
    {
        public bool open;                // mes yeux sont ouverts
        public float wet = 1f;           // ce qui reste avant que mes yeux se ferment tout seuls
        public bool forced;              // ils se sont fermés tout seuls : je ne peux pas les rouvrir tout de suite
        public int side;                 // le côté où je regarde (0 gauche, 1 droite)
        public float dist = -1f;         // la statue de ce côté : 100 loin, 0 elle me touche ; -1 : je ne vois rien
        public int pose;                 // sa pose change chaque fois qu'elle a bougé sans être vue
        public int scrape;               // monte chaque fois qu'une statue avance : de la pierre qui racle
        public int touched = -1;         // le côté de la statue qui a touché quelqu'un
        public float dist0 = -1f, dist1 = -1f;   // à la fin seulement : les deux
    }

    /// La Statue. Deux anges de pierre au bout du couloir, un à gauche, un à droite. Une statue n'avance que si personne ne la regarde.
    /// Tenir le clic garde les yeux ouverts, du côté où est la souris ; ils sèchent et se ferment tout seuls. Il faut se relayer à voix haute.
    /// Clic droit (act 0) : « JE FERME À GAUCHE ! » (ou à droite, là où est la souris) ; act 1 : « JE PRENDS LA GAUCHE ! » ; act 2 : « … LA DROITE ! ».
    /// À trois, les yeux tiennent plus longtemps et se reposent plus vite : il faut toujours deux regards.
    public sealed class LiveStatue : LiveGame
    {
        public static float Seconds = 40f, DrySeconds = 5.5f, RestSeconds = 3.4f, WalkStart = 5.6f, WalkEnd = 9f, FarLine = 34f, ReopenAt = 0.45f;
        public const int SayClose = 0, SayLeft = 1, SayRight = 2;
        private const string CloseLeft = "JE FERME À GAUCHE !", CloseRight = "JE FERME À DROITE !";

        public override float Length => Seconds;
        public readonly float[] Dist = { 100f, 100f };
        private readonly int[] _pose = new int[2];
        private readonly float[] _moved = new float[2];
        private float[] _wet = new float[0];
        private bool[] _forced = new bool[0], _open = new bool[0], _botOpen = new bool[0], _botLied = new bool[0];
        private float[] _botLazy = new float[0];
        private int[] _side = new int[0], _botSide = new int[0];
        private int _scrape, _touched = -1;
        private float _scrapeAt, _dry, _rest;

        protected override void Setup()
        {
            float few = 4f / Math.Max(2, Math.Min(4, N));   // moins on est, moins les yeux fatiguent
            _dry = DrySeconds * few; _rest = RestSeconds / few;
            _wet = Enumerable.Repeat(1f, N).ToArray(); _forced = new bool[N]; _open = new bool[N]; _side = new int[N];
            _botOpen = new bool[N]; _botLied = new bool[N]; _botLazy = Enumerable.Range(0, N).Select(_ => F(0f, 0.8f)).ToArray();
            _botSide = Enumerable.Range(0, N).Select(i => i % 2).ToArray();
        }

        public bool Watched(int side) { for (int p = 0; p < N; p++) if (_open[p] && _side[p] == side) return true; return false; }

        protected override void Act(int seat, LiveInput i) 
        {
            if (i.act == SayClose) Bark(seat, i.x < 960f ? CloseLeft : CloseRight);
            else if (i.act == SayLeft) Bark(seat, "JE PRENDS LA GAUCHE !");
            else if (i.act == SayRight) Bark(seat, "JE PRENDS LA DROITE !");
        }

        protected override void Tick(float dt)
        {
            for (int p = 0; p < N; p++)
            {
                _side[p] = In[p].x < 960f ? 0 : 1;
                _open[p] = In[p].held && !_forced[p];
                _wet[p] = Clamp(_wet[p] + (_open[p] ? -dt / _dry : dt / _rest), 0f, 1f);
                if (_wet[p] <= 0f) { _forced[p] = true; _open[p] = false; }
                else if (_forced[p] && _wet[p] >= ReopenAt) _forced[p] = false;
            }
            float walk = WalkStart + (WalkEnd - WalkStart) * Math.Min(1f, T / Seconds);
            for (int s = 0; s < 2; s++)
            {
                if (T < 2.5f || Watched(s)) { _moved[s] = 0f; continue; }   // le temps de se répartir
                Dist[s] = Math.Max(0f, Dist[s] - walk * dt); _moved[s] += dt;
                if (_moved[s] - dt <= 0f) _pose[s]++;
                if (T >= _scrapeAt) { _scrape++; _scrapeAt = T + 0.8f; }
                if (Dist[s] <= 0f) { _touched = s; Finish(); return; }
            }
        }

        public override LiveResult Result
        {
            get { float d = Math.Min(Dist[0], Dist[1]); return new LiveResult { Level = d <= 0f ? 0 : d >= FarLine ? 2 : 1, N = (int)Math.Ceiling(d), M = _touched }; }
        }

        protected override void Fill(LiveV v, int seat)
        {
            StatueV s = v.statue;
            s.open = _open[seat]; s.wet = _wet[seat]; s.forced = _forced[seat]; s.side = _side[seat]; s.scrape = _scrape; s.touched = _touched;
            // ce que je ne regarde pas, je ne le sais pas : rien ne part vers l'écran de celui qui a les yeux fermés
            if (s.open) { s.dist = Dist[s.side]; s.pose = _pose[s.side] % 3; }
            if (Over) { s.dist0 = Dist[0]; s.dist1 = Dist[1]; }
        }

        /// Deux robots par côté, qui se relaient : il ouvre quand il est reposé ou quand l'autre crie, il crie avant de fermer.
        /// Le possédé crie comme les autres, mais il garde les yeux fermés une fois sur deux.
        protected override LiveInput BotHand(int seat, float dt)
        {
            bool bad = seat == Possessed;
            // en nombre impair, le dernier robot n'a pas de côté : il va là où l'on ferme les yeux
            LiveBarkV closing = Barks.Where(b => b.seat != seat && (b.text == CloseLeft || b.text == CloseRight) && T - b.at < 1.2f).OrderByDescending(b => b.at).FirstOrDefault();
            if (closing != null && N % 2 == 1 && seat == N - 1 && (!_botOpen[seat] || _botLied[seat])) _botSide[seat] = closing.text == CloseLeft ? 0 : 1;
            int side = _botSide[seat];
            var hand = new LiveInput(side == 0 ? 480f : 1440f, 540f);
            if (T < _botLazy[seat]) return hand;
            if (_botOpen[seat])
            {
                if (_wet[seat] < 0.14f) { hand.act = SayClose; _botOpen[seat] = false; _botLazy[seat] = T + F(0.1f, 0.4f); }
            }
            else
            {
                bool call = Barks.Any(b => b.seat != seat && b.text == (side == 0 ? CloseLeft : CloseRight) && T - b.at < 1.2f);
                if (_wet[seat] >= 0.97f || (call && _wet[seat] > 0.5f)) { _botOpen[seat] = true; _botLied[seat] = bad && R.Next(2) == 0; hand.act = side == 0 ? SayLeft : SayRight; }
            }
            // le possédé qui ment laisse sécher un compteur imaginaire : il fermera « à l'heure », sans avoir jamais regardé
            hand.held = _botOpen[seat] && !_botLied[seat];
            if (_botOpen[seat] && _botLied[seat] && R.Next(150) == 0) { hand.act = SayClose; _botOpen[seat] = false; _botLazy[seat] = T + 2f; }
            return hand;
        }
    }

    // =================================================================================================== LA GARDE DE NUIT

    [Serializable]
    public sealed class GardeV
    {
        public List<int> watch = new List<int>();        // de chaque joueur, la porte que montre sa télé : le siège de celui qui la garde
        public int who = -1;                             // dans ce couloir : 0 à 2 une mascotte, 3 Salem, -1 personne
        public int step;                                 // 0 deux yeux au fond, 1 au milieu du couloir, 2 contre la porte
        public int mine, his;                            // ma porte, et celle de ma télé : 0 ouverte, 1 fermée, 2 coincée, elle remonte
        public float up, hisUp;                          // 0 à 1 : de combien une porte coincée est remontée
        public bool eyes;                                // derrière ma porte, deux yeux : elle entre
        public int bong, hisBong;                        // monte quand une mascotte se cogne dans la porte
        public int nil, hisNil;                          // monte quand la porte s'est fermée pour rien
        public int ring, by = -1;                        // monte quand on me prévient, et par qui
        public List<int> inside = new List<int>();       // les mascottes assises sur le canapé, dans l'ordre
        public int door = -1, eye = -1, why;             // la dernière entrée : la porte de qui, qui la surveillait, et ce qu'il avait fait
        public float rest;                               // depuis combien de secondes on regarde cette entrée (0 : on joue)
        public float night;                              // 0 à 1 : de minuit à six heures
    }

    /// La Garde de Nuit. Chacun garde une porte sans voir ce qui arrive derrière : son couloir est sur la télé d'un autre. Deux gestes : 0, fermer sa porte ;
    /// 1, prévenir celui dont on voit le couloir. Une mascotte se cogne dans une porte fermée et s'en va, et la porte se rouvre aussitôt. Fermée pour rien, la
    /// porte se coince : elle met des secondes à remonter, et tout passe dessous. Salem se promène aussi : de loin, ce sont deux yeux dans le noir, on peut s'y
    /// tromper. Celle qui entre s'assoit sur le canapé et ne rôde plus ; à trois, il n'y a plus de place. Après chaque entrée, la table voit qui surveillait
    /// cette porte et s'il avait prévenu, puis les télés changent de couloir.
    public sealed class LiveGarde : LiveGame
    {
        public static float Seconds = 48f, Far = 1.7f, Mid = 1.9f, Near = 2.4f, Glow = 1f, Bump = 0.3f, Reopen = 0.6f, Down = 1.3f, Jam = 9f, Pause = 4f, First = 1.15f, Last = 0.74f;
        /// Les robots, sur cent : distraits devant leur télé, distraits devant leur porte, trop pressés de prévenir, assez vifs quand ils voient les yeux ; puis le possédé.
        public static int Slip = 6, Deaf = 3, Jumpy = 10, Flinch = 45, BadMute = 30, BadDeaf = 20, BadLie = 4;
        public const int Seats = 3, Cat = 3, Shut = 0, Warn = 1;
        /// Pourquoi elle est entrée : il n'a rien dit ; il a prévenu trop tard ; l'autre n'a pas fermé ; la porte était coincée, parce qu'on avait crié pour rien, ou fermé tout seul.
        public const int Mute = 0, Late = 1, Ajar = 2, Lied = 3, Hasty = 4;

        public override float Length => Seconds + Seats * Pause + 1f;
        private float _clock, _rest, _catNext;
        private int[] _watch = new int[0], _who = new int[0], _step = new int[0], _door = new int[0], _jamBy = new int[0], _ring = new int[0], _ringBy = new int[0], _bong = new int[0], _nil = new int[0], _count = new int[0], _pass = new int[0], _mute = new int[0], _ajar = new int[0];
        private float[] _from = new float[0], _to = new float[0], _since = new float[0], _warned = new float[0], _cried = new float[0], _free = new float[0], _said = new float[0];
        private readonly float[] _next = new float[Seats];
        private readonly List<int> _inside = new List<int>();
        private int _lastDoor = -1, _lastEye = -1, _why;
        // les robots
        private float[] _botWarn = new float[0], _botShut = new float[0];
        private int[] _botSaw = new int[0], _botEyes = new int[0], _botRing = new int[0], _botGlow = new int[0];

        // Pour les essais : la porte que montre la télé de ce siège, ce qu'il y a dans un couloir, l'état d'une porte, qui est sur le canapé.
        public int WatchOf(int seat) => _watch[seat];
        public int EyeOf(int door) => Array.IndexOf(_watch, door);
        public int WhoAt(int door) => _who[door];
        public int StepAt(int door) => _step[door];
        public int DoorOf(int seat) => _door[seat];
        public int Inside => _inside.Count;
        public int Why => _why;
        public float Clock => _clock;
        public bool Resting => _rest > 0f;
        /// Combien de couloirs elles prennent à la fois : toujours une porte tranquille.
        private int Crowd => Math.Max(1, Math.Min(Seats, N - 1));
        private bool Mascot(int d) => _who[d] >= 0 && _who[d] < Cat;

        protected override void Setup()
        {
            int[] All(int v) => Enumerable.Repeat(v, N).ToArray(); float[] Alls(float v) => Enumerable.Repeat(v, N).ToArray();
            _watch = All(-1); _who = All(-1); _step = All(0); _door = All(0); _jamBy = All(-1); _ring = All(0); _ringBy = All(-1); _bong = All(0); _nil = All(0); _count = All(0); _pass = All(0); _mute = All(0); _ajar = All(0);
            _from = Alls(0f); _to = Alls(0f); _since = Alls(0f); _warned = Alls(-1f); _cried = Alls(-100f); _free = Alls(-100f); _said = Alls(-100f);
            _botWarn = Alls(float.MaxValue); _botShut = Alls(float.MaxValue); _botSaw = All(-1); _botEyes = All(-1); _botRing = All(0); _botGlow = All(-1);
            Deal(); for (int m = 0; m < Seats; m++) _next[m] = 0.4f + 1.9f * m; _catNext = F(9f, 12f);
        }

        /// Les télés changent de couloir : jamais le sien, et le moins possible celui d'avant.
        private void Deal()
        {
            int[] best = null; int least = int.MaxValue;
            for (int k = 0; k < 40; k++)
            {
                List<int> o = Enumerable.Range(0, N).ToList(); R.Shuffle(o);
                if (N > 1 && Enumerable.Range(0, N).Any(i => o[i] == i)) continue;
                int same = Enumerable.Range(0, N).Count(i => o[i] == _watch[i]); if (same < least) { least = same; best = o.ToArray(); }
            }
            _watch = best ?? Enumerable.Range(0, N).Select(i => (i + 1) % N).ToArray();
        }

        protected override void Act(int seat, LiveInput i)
        {
            if (_rest > 0f) return;
            if (i.act == Shut && _door[seat] == 0) { _door[seat] = 1; _since[seat] = _clock; }
            else if (i.act == Warn && _clock - _said[seat] >= 1.2f)
            {
                int d = _watch[seat]; if (!Bark(seat, Names[d].ToUpperInvariant() + ", FERME !")) return;
                _said[seat] = _clock; _ring[d]++; _ringBy[d] = seat;
                if (!Mascot(d)) _cried[d] = _clock; else if (_warned[d] < 0f) _warned[d] = _clock;
            }
        }

        /// Elles s'énervent au fil de la nuit ; la première visite à chaque porte prend son temps.
        private float Pace(int door) => (First + (Last - First) * Clamp(_clock / Seconds, 0f, 1f)) * (_count[door] <= 1 ? 1.15f : 1f);
        private void Walk(int d, int step) { _step[d] = step; _from[d] = _clock; _to[d] = _clock + (step == 0 ? Far : step == 1 ? Mid : Near) * Pace(d); }
        private void Leave(int d) { int m = _who[d]; _who[d] = -1; _free[d] = _clock; _warned[d] = -1f; if (m == Cat) _catNext = _clock + F(8f, 12f); else if (m >= 0) _next[m] = _clock + F(1f, 2.8f) * (Seats - _inside.Count) / Seats; }

        /// Un couloir vide, celui où l'on est le moins passé.
        private int Corridor()
        {
            List<int> free = Enumerable.Range(0, N).Where(d => _who[d] < 0 && _clock - _free[d] > 0.9f && _door[d] != 1).ToList(); if (free.Count == 0) return -1;
            int few = free.Min(d => _count[d]); free = free.Where(d => _count[d] == few).ToList(); return free[R.Next(free.Count)];
        }

        protected override void Tick(float dt)
        {
            if (_rest > 0f) { _rest += dt; if (_rest >= Pause) { _rest = 0f; if (_inside.Count >= Seats) Finish(); else Deal(); } return; }
            _clock += dt; if (_clock >= Seconds) { Finish(); return; }
            for (int d = 0; d < N; d++)
            {
                bool here = Mascot(d);
                if (_door[d] == 1 && here && _step[d] == 2 && _clock - Math.Max(_since[d], _from[d]) >= Bump) { _bong[d]++; _door[d] = 3; _since[d] = _clock; Leave(d); }
                else if (_door[d] == 1 && !here && _clock - _since[d] >= Down) { _door[d] = 2; _since[d] = _clock; _nil[d]++; _jamBy[d] = _clock - _cried[d] < Down + 2.5f ? EyeOf(d) : d; }
                else if (_door[d] == 3 && _clock - _since[d] >= Reopen || _door[d] == 2 && _clock - _since[d] >= Jam) { _door[d] = 0; _since[d] = _clock; }
                if (_who[d] < 0 || _clock < _to[d]) continue;
                if (_who[d] == Cat) { if (_step[d] == 0) Walk(d, 1); else Leave(d); }
                else if (_step[d] < 2) Walk(d, _step[d] + 1);
                else if (_door[d] != 1) { Enter(d); return; }
            }
            int busy = Enumerable.Range(0, N).Count(Mascot);
            for (int m = 0; m < Seats && busy < Crowd; m++)
            {
                if (_inside.Contains(m) || _clock < _next[m] || Array.IndexOf(_who, m) >= 0) continue;
                int d = Corridor(); if (d < 0) break; _who[d] = m; _count[d]++; _pass[d]++; _warned[d] = -1f; Walk(d, 0); busy++;
            }
            if (_clock >= _catNext && Array.IndexOf(_who, Cat) < 0) { int d = Corridor(); if (d >= 0) { _who[d] = Cat; _pass[d]++; Walk(d, 0); } }
        }

        private void Enter(int d)
        {
            int m = _who[d], w = EyeOf(d); _lastDoor = d; _lastEye = w;
            _why = _door[d] == 2 ? _jamBy[d] == w ? Lied : Hasty : _warned[d] < 0f ? Mute : _clock - _warned[d] < 0.8f ? Late : Ajar;
            if (_why == Ajar || _why == Hasty) _ajar[d]++; else _mute[w]++;
            _inside.Add(m); _rest = 1e-4f; _count[d] += 2;   // elles évitent un moment la porte par où l'une vient de passer
            for (int k = 0; k < N; k++) { _who[k] = -1; _door[k] = 0; _warned[k] = -1f; _cried[k] = _free[k] = -100f; _botWarn[k] = _botShut[k] = float.MaxValue; }
            for (int k = 0; k < Seats; k++) _next[k] = _clock + 0.5f + 1.2f * k; _catNext = Math.Max(_catNext, _clock + 5f);
        }

        /// N : combien sont entrées. M : deux bits par siège, les fois où une mascotte est passée sous ses yeux ; puis deux bits par siège, les fois où sa porte
        /// est restée ouverte alors que ça sonnait ; puis la dernière entrée.
        public override LiveResult Result => new LiveResult { Level = _inside.Count <= 1 ? 2 : _inside.Count == 2 ? 1 : 0, N = _inside.Count, M = Enumerable.Range(0, N).Sum(p => Math.Min(3, _mute[p]) << 2 * p | Math.Min(3, _ajar[p]) << 8 + 2 * p) | (_inside.Count > 0 ? _inside[_inside.Count - 1] : 0) << 16 };
        public static int MuteOf(int m, int seat) => m >> 2 * seat & 3;
        public static int AjarOf(int m, int seat) => m >> 8 + 2 * seat & 3;
        public static int LastOf(int m) => m >> 16 & 3;

        protected override void Fill(LiveV v, int seat)
        {
            GardeV g = v.garde; int d = _watch[seat]; g.watch.AddRange(_watch); g.inside.AddRange(_inside); g.night = Clamp(_clock / Seconds, 0f, 1f); g.rest = _rest;
            g.who = _who[d]; g.step = _step[d]; g.mine = Math.Min(2, _door[seat] == 3 ? 1 : _door[seat]); g.his = _door[d] == 3 ? 1 : _door[d];
            g.up = _door[seat] == 2 ? Clamp((_clock - _since[seat]) / Jam, 0f, 1f) : 0f; g.hisUp = _door[d] == 2 ? Clamp((_clock - _since[d]) / Jam, 0f, 1f) : 0f;
            g.eyes = Glows(seat); g.bong = _bong[seat]; g.hisBong = _bong[d]; g.nil = _nil[seat]; g.hisNil = _nil[d]; g.ring = _ring[seat]; g.by = _ringBy[seat];
            g.door = _lastDoor; g.eye = _lastEye; g.why = _why;
        }
        private bool Glows(int d) => Mascot(d) && _step[d] == 2 && _door[d] != 1 && _to[d] - _clock < Glow;

        /// Un robot prévient quand il reconnaît une mascotte, un peu plus tard s'il rêvassait ; parfois trop vite, sur deux yeux qui sont ceux du chat. Il ferme sa porte
        /// quand on le prévient, et de temps en temps juste à temps, quand il voit les yeux. Le possédé se tait une fois sur deux, crie pour rien, et n'entend pas toujours.
        protected override LiveInput BotHand(int seat, float dt)
        {
            var hand = new LiveInput(); if (_rest > 0f) return hand;
            bool bad = seat == Possessed; int d = _watch[seat], pass = _pass[d] * 8 + d;
            if (Mascot(d) && _step[d] >= 1 && _botSaw[seat] != pass)
            {
                _botSaw[seat] = pass; bool mute = R.Next(100) < (bad ? BadMute : Slip);
                float late = _clock + F(0.35f, 1.4f) + (mute ? bad ? 100f : F(1.4f, 3.4f) : 0f); if (_warned[d] < 0f) _botWarn[seat] = late;
            }
            if (_who[d] >= 0 && _step[d] == 0 && _botEyes[seat] != pass) { _botEyes[seat] = pass; if (!bad && R.Next(100) < Jumpy) _botWarn[seat] = _clock + F(0.4f, 1.1f); }
            if (_clock >= _botWarn[seat]) { _botWarn[seat] = float.MaxValue; if (_who[d] >= 0) { hand.act = Warn; return hand; } }
            if (bad && _who[d] < 0 && _door[d] == 0 && _clock > 6f && F() < dt * BadLie * 0.01f) { hand.act = Warn; return hand; }
            if (_ring[seat] != _botRing[seat]) { _botRing[seat] = _ring[seat]; if (R.Next(100) >= (bad ? BadDeaf : Deaf)) _botShut[seat] = Math.Min(_botShut[seat], _clock + F(0.3f, 0.9f)); }
            if (Glows(seat) && _botGlow[seat] != _pass[seat]) { _botGlow[seat] = _pass[seat]; if (!bad && R.Next(100) < Flinch) _botShut[seat] = Math.Min(_botShut[seat], _clock + F(0.4f, 0.7f)); }
            if (_clock >= _botShut[seat]) { _botShut[seat] = float.MaxValue; if (_door[seat] == 0) hand.act = Shut; }
            return hand;
        }
    }
}
