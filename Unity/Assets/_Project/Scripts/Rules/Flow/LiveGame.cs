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
        public int cam;                                  // ma caméra (0 hall, 1 escalier, 2 buanderie, 3 bazar)
        public List<int> cams = new List<int>();         // celle de chaque joueur : le plan sur le bureau dit qui regarde quoi
        public List<int> seen = new List<int>();         // les mascottes que j'y vois (0 à 2)
        public bool left, right;                         // les portes fermées
        public float battery = 100f;
        public int hits;                                 // combien sont entrées
        public int knock;                                // monte quand on frappe à une porte fermée
        public int scratch;                              // monte quand quelque chose arrive derrière une porte : « on gratte », sans dire laquelle
        public bool scratching;
        public int door;                                 // monte à chaque porte ouverte ou fermée
        public int scare = -1;                           // la dernière mascotte entrée
        public float flash;                              // 0 : mon flash est prêt ; 1 : je viens de m'en servir
        public int flashed;                              // monte quand mon flash chasse une mascotte
    }

    /// La Garde de Nuit. Quatre caméras, une par joueur ; deux portes, que tout le monde peut fermer ; trois mascottes qui rôdent. Elles passent
    /// d'une pièce lointaine à une pièce proche, puis à la porte de ce côté. Seul celui qui a la caméra proche sait de quel côté elle arrive.
    /// Une porte fermée vide la batterie. Gestes : 0 porte gauche, 1 porte droite, 2 flash (sur ma caméra), 3 crier « elle est là ! ».
    public sealed class LiveGarde : LiveGame
    {
        public static float Seconds = 45f, Drain = 0.5f, DoorDrain = 4.6f, KnockCost = 3f, DoorWait = 2.6f, FlashRest = 9f;
        public const int MaxHits = 3, Mascots = 3, Left = 0, Right = 1, Flash = 2, Cry = 3;
        public static readonly string[] Cams = { "LE HALL", "L'ESCALIER", "LA BUANDERIE", "LE BAZAR" };
        private const int Back = -1, AtLeft = 4, AtRight = 5;

        public override float Length => Seconds;
        public int Hits { get; private set; }
        public float Battery { get; private set; } = 100f;
        private readonly int[] _room = { Back, Back, Back };
        private readonly float[] _leave = new float[Mascots];
        private int[] _cam = new int[0];
        private readonly bool[] _shut = new bool[2];
        private float[] _flashAt = new float[0];
        private int[] _flashed = new int[0];
        private int _knock, _scratch, _door, _scare = -1, _count = Mascots;
        private float _scratchAt = -100f;
        // les robots
        private float[] _botAt = new float[0], _botOpenAt = new float[0], _botSeenAt = new float[0];
        private int[] _botPlan = new int[0], _botSaw = new int[0];
        private readonly int[] _botDoor = new int[8];

        protected override void Setup()
        {
            var order = Enumerable.Range(0, 4).ToList(); R.Shuffle(order);
            // à moins de quatre, ce sont les caméras lointaines qui restent sans personne, et une mascotte de moins rôde
            if (N < 4) order = order.OrderBy(c => c == 1 || c == 2 ? 0 : 1).Take(N).ToList();
            if (N < 4) R.Shuffle(order);
            _count = N < 4 ? Mascots - 1 : Mascots;
            _cam = Enumerable.Range(0, N).Select(i => order[i % order.Count]).ToArray();
            for (int m = 0; m < Mascots; m++) _leave[m] = 1f + m * 3.5f + F(0f, 2f);
            _flashAt = Enumerable.Repeat(-100f, N).ToArray(); _flashed = new int[N];
            _botAt = new float[N]; _botOpenAt = Enumerable.Repeat(-1f, N).ToArray(); _botSeenAt = Enumerable.Repeat(-1f, N).ToArray();
            _botPlan = Enumerable.Repeat(-1, N).ToArray(); _botSaw = Enumerable.Repeat(-1, N).ToArray();
        }

        public int CamOf(int seat) => _cam[seat];
        public int RoomOf(int mascot) => _room[mascot];
        public bool Shut(int door) => _shut[door];

        protected override void Act(int seat, LiveInput i)
        {
            if (i.act == Left || i.act == Right)
            {
                if (Battery <= 0f) return;
                _shut[i.act] = !_shut[i.act]; _door++;
            }
            else if (i.act == Flash)
            {
                if (T - _flashAt[seat] < FlashRest) return;
                _flashAt[seat] = T;
                for (int m = 0; m < _count; m++)
                    if (_room[m] == _cam[seat]) { _room[m] = Back; _leave[m] = T + Pause(2f, 4f); _flashed[seat]++; }
            }
            else if (i.act == Cry)
                Bark(seat, Cams[_cam[seat]] + " : ELLE EST LÀ !");
            else if (i.act == Cry + 1 || i.act == Cry + 2)
                Bark(seat, i.act == Cry + 1 ? "PORTE GAUCHE !" : "PORTE DROITE !");
        }

        /// Les mascottes s'énervent : de moins en moins de temps dans chaque pièce.
        private float Pause(float a, float b) => F(a, b) * (1f - 0.35f * Clamp(T / Seconds, 0f, 1f));

        protected override void Tick(float dt)
        {
            Battery = Clamp(Battery - dt * (Drain + (_shut[0] ? DoorDrain : 0f) + (_shut[1] ? DoorDrain : 0f)), 0f, 100f);
            if (Battery <= 0f && (_shut[0] || _shut[1])) { _shut[0] = _shut[1] = false; _door++; }
            for (int m = 0; m < _count; m++)
            {
                if (T < _leave[m]) continue;
                switch (_room[m])
                {
                    case Back: _room[m] = R.Next(2) == 0 ? 0 : 3; _leave[m] = T + Pause(3f, 5f); break;
                    case 0: case 3:
                        // la pièce proche du même côté, ou elle traverse l'hôtel
                        _room[m] = R.Next(4) == 0 ? 3 - _room[m] : _room[m] == 0 ? 1 : 2; _leave[m] = T + Pause(3f, 4.6f); break;
                    case 1: case 2: _room[m] = _room[m] == 1 ? AtLeft : AtRight; _leave[m] = T + DoorWait; _scratch++; _scratchAt = T; break;
                    default:
                        if (_shut[_room[m] - AtLeft]) { _knock++; Battery = Math.Max(0f, Battery - KnockCost); }
                        else { Hits++; _scare = m; if (Hits >= MaxHits) { Finish(); return; } }
                        _room[m] = Back; _leave[m] = T + Pause(2.5f, 5f);
                        break;
                }
            }
        }

        public override LiveResult Result => new LiveResult { Level = Hits == 0 ? 2 : Hits == 1 ? 1 : 0, N = Hits, M = (int)Battery };

        protected override void Fill(LiveV v, int seat)
        {
            GardeV g = v.garde;
            g.cam = _cam[seat]; g.cams.AddRange(_cam);
            for (int m = 0; m < _count; m++) { if (_room[m] == g.cam) g.seen.Add(m); if (_room[m] >= AtLeft) g.scratching = true; }
            g.left = _shut[0]; g.right = _shut[1]; g.battery = Battery; g.hits = Hits; g.knock = _knock; g.scratch = _scratch; g.door = _door; g.scare = _scare;
            g.flash = Clamp(1f - (T - _flashAt[seat]) / FlashRest, 0f, 1f); g.flashed = _flashed[seat];
        }

        /// Un robot flashe ce qu'il voit s'il le peut, crie la porte quand une mascotte quitte sa pièce proche, ferme la porte qu'on crie puis la
        /// rouvre. Le possédé crie l'autre porte ou se tait, ne flashe pas, et rouvre parfois une porte trop tôt.
        protected override LiveInput BotHand(int seat, float dt)
        {
            var hand = new LiveInput(); bool bad = seat == Possessed; int cam = _cam[seat], now = -1;
            for (int m = 0; m < _count; m++) if (_room[m] == cam) now = m;
            if (now != _botSaw[seat])
            {
                int was = _botSaw[seat]; _botSaw[seat] = now; _botSeenAt[seat] = T;
                if (was >= 0 && now < 0 && (cam == 1 || cam == 2) && _room[was] >= AtLeft && !(bad && R.Next(3) == 0))
                { _botPlan[seat] = (cam == 1) != (bad && R.Next(2) == 0) ? Cry + 1 : Cry + 2; _botAt[seat] = T + F(0.25f, 0.7f); }
            }
            if (_botPlan[seat] >= 0 && T >= _botAt[seat]) { hand.act = _botPlan[seat]; _botPlan[seat] = -1; return hand; }
            if (!bad && now >= 0 && T - _botSeenAt[seat] > 1.1f + 0.3f * seat && T - _flashAt[seat] >= FlashRest) { hand.act = Flash; return hand; }
            // le portier : le premier robot loyal qui n'a pas les mains prises ferme la porte criée (celui qui crie la ferme aussi s'il est seul)
            LiveBarkV cry = Barks.Where(b => b.text.StartsWith("PORTE ", StringComparison.Ordinal) && T - b.at > 0.25f && T - b.at < 1f).OrderByDescending(b => b.at).FirstOrDefault();
            if (_botOpenAt[seat] >= 0f)
            {
                if (T < _botOpenAt[seat]) return hand;
                int d = _botDoor[seat];
                _botOpenAt[seat] = -1f;
                if (_shut[d]) hand.act = d;
                return hand;
            }
            if (cry != null && !bad)
            {
                int d = cry.text.Contains("GAUCHE") ? 0 : 1;
                if (!_shut[d] && R.Next(6) == 0) { hand.act = d; _botDoor[seat] = d; _botOpenAt[seat] = T + DoorWait + F(0.1f, 0.6f); }
            }
            else if (!bad && !_shut[0] && !_shut[1] && T - _scratchAt > 1f && T - _scratchAt < DoorWait && R.Next(40) == 0)
            {
                // on gratte et personne n'a crié : il ferme une porte au hasard
                int d = R.Next(2); hand.act = d; _botDoor[seat] = d; _botOpenAt[seat] = T + DoorWait;
            }
            else if (bad && (_shut[0] || _shut[1]) && R.Next(260) == 0) hand.act = _shut[0] ? 0 : 1;
            return hand;
        }
    }
}
