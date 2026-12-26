using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Flow
{
    // Les mini-jeux du lot 7 (demande de Loïc du 24 décembre 2026, 13 h 20 : « Trouve-moi des références comme ça ») : Le Machin, clin d'œil à The Thing.
    // Refait le 26 décembre 2026 (« il faut que les jeu soit amusant et facile à comprendre ») : une phrase chacun, retournées ensemble, puis un sang à montrer.
    // Le moteur commun est dans LiveGame.cs.

    // =================================================================================================== LE MACHIN

    [Serializable]
    public sealed class MachinV
    {
        public int round, rounds;                              // le bloc de glace en cours, et combien il peut y en avoir
        public int phase;                                      // 0 : chacun choisit une phrase ; 1 : elles sont retournées, on montre un sang ; 2 : l'aiguille descend ; 3 : le sang répond
        public float u;                                        // 0 à 1 : où en est cette phase
        public int mine = -1;                                  // ce que je vois dans la glace
        public int other = -1, copy = -1;                      // ce que voit l'autre camp, et qui voit autre chose : chez le possédé dès le début, chez tout le monde quand le sang a répondu, -1 sinon
        public List<int> facts = new List<int>();              // les quatre phrases de la fiche
        public List<int> said = new List<int>();               // pour chaque siège, la ligne choisie ; -1 : aucune ; -2 : choisie, mais cachée tant que tout n'est pas retourné
        public List<int> votes = new List<int>();              // pour chaque siège, le sang qu'il montre (-1 : aucun)
        public int target = -1; public bool hit, tie;          // le sang piqué ; c'était le bon ; l'aiguille a hésité entre deux
        public string marks = "";                              // un chiffre par bloc passé : 1 trouvé, 0 raté
        public int found, need;
    }

    /// Le Machin. Un objet est pris dans un bloc de glace, et chacun le voit sur son écran. Tous voient le même, sauf un joueur : la copie, qui voit autre chose
    /// et ne le sait pas. Chacun choisit une phrase vraie pour son objet ; quand tous ont choisi, les phrases se retournent ensemble. Chacun montre alors le sang
    /// de celui qui voit autre chose, et c'est peut-être le sien ; l'aiguille chauffée pique le plus montré, et le bon sang bondit. Trouvé ou non, tout le monde
    /// voit ensuite les deux objets : une phrase fausse se lit toute seule. Il en faut deux, en trois blocs (quatre à trois joueurs).
    /// Gestes : 0 à 3, choisir cette phrase (on peut changer d'avis) ; Blame + un siège, montrer ce sang.
    public sealed class LiveMachin : LiveGame
    {
        public const int Lines = 4, Blame = 10, Need = 2;
        public static float Say1 = 15f, SayNext = 11f, Blame1 = 15f, BlameNext = 12f, Settle = 0.7f, Calm = 1.2f, Needle = 1.7f, Show = 4f;
        public static int BadLie = 45, BadLie3 = 20, BadCopy = 40;   // le possédé, en robot : sur cent, ses phrases fausses

        /// Deux par deux, ils se ressemblent : le bloc montre l'un à tout le monde, et l'autre à la copie.
        public static readonly string[] Things =
        {
            "UN BEIGNET", "UN PNEU", "UN SAUCISSON", "UN TECKEL", "UN CACTUS", "UN HÉRISSON", "UN PARAPLUIE", "UNE CHAUVE-SOURIS", "UN FANTÔME", "UN DRAP",
            "UNE PIZZA", "UNE HORLOGE", "UNE PIEUVRE", "UN LUSTRE", "UNE SOUCOUPE", "UN CHAPEAU", "UN ACCORDÉON", "UN RADIATEUR"
        };
        /// Six phrases par paire : deux vraies pour le premier seulement, deux pour le second seulement, deux pour les deux. La fiche en montre quatre : une, une, et deux.
        public static readonly string[] Facts =
        {
            "ÇA SE MANGE", "C'EST SUCRÉ", "ÇA ROULE", "ÇA SE GONFLE", "C'EST ROND", "IL Y A UN TROU AU MILIEU",
            "ÇA SE COUPE EN RONDELLES", "ÇA PEND À UNE FICELLE", "ÇA ABOIE", "ÇA COURT APRÈS LA BALLE", "C'EST TOUT EN LONGUEUR", "ÇA SENT FORT",
            "ÇA VIT DANS UN POT", "ÇA FAIT DES FLEURS", "ÇA MANGE DES LIMACES", "ÇA SE MET EN BOULE", "ÇA PIQUE", "ÇA NE SE CARESSE PAS",
            "ÇA SERT QUAND IL PLEUT", "ÇA S'OUBLIE DANS LE TRAIN", "ÇA VOLE", "ÇA DORT LA TÊTE EN BAS", "C'EST NOIR", "ÇA S'OUVRE EN GRAND",
            "ÇA FAIT PEUR", "ÇA TRAVERSE LES MURS", "ÇA SE REPASSE", "ÇA VA SUR UN LIT", "C'EST BLANC", "ÇA FLOTTE AU VENT",
            "ÇA SORT DU FOUR", "ÇA SE PARTAGE", "ÇA FAIT TIC-TAC", "ÇA DONNE L'HEURE", "C'EST ROND ET PLAT", "ÇA FAIT QUATRE QUARTS",
            "ÇA VIT DANS L'EAU", "ÇA CRACHE DE L'ENCRE", "ÇA PEND AU PLAFOND", "ÇA S'ALLUME LE SOIR", "ÇA A PLEIN DE BRAS", "ÇA PREND DE LA PLACE",
            "ÇA VIENT DU CIEL", "ÇA ENLÈVE LES VACHES", "ÇA SE MET SUR LA TÊTE", "ÇA CACHE LES OREILLES", "IL Y A UN REBORD", "ÇA S'ENVOLE",
            "ÇA JOUE DE LA MUSIQUE", "ÇA S'ÉTIRE", "ÇA CHAUFFE", "IL Y A DE L'EAU DEDANS", "C'EST PLEIN DE PLIS", "C'EST LOURD"
        };
        /// Cette phrase est-elle vraie pour cette chose ? (une phrase ne sert qu'à sa paire)
        public static bool True(int fact, int thing) { int k = fact % 6; return fact / 6 == thing / 2 && (k >= 4 || k / 2 == thing % 2); }
        public static bool Both(int fact) => fact % 6 >= 4;

        private int[] _pairs = new int[0], _facts = new int[Lines], _votes = new int[0], _said = new int[0], _wrong = new int[0], _false = new int[0];
        private int _round = -1, _phase, _thing, _copy, _target = -1, _found;
        private float _at, _lastAt;
        private bool _hit, _tie;
        private string _marks = "";

        /// À trois, le possédé pèse lourd : un bloc de plus.
        public int Rounds => N < 4 ? 4 : 3;
        public override float Length => Say1 + Blame1 + (Rounds - 1) * (SayNext + BlameNext) + Rounds * (Needle + Show) + 1f;
        /// Pour les essais : le bloc en cours, sa phase, la copie, ce que voit la table, combien on en a trouvé.
        public int Round => _round;
        public int Phase => _phase;
        public int Copy => _copy;
        public int Thing => _thing;
        public int Found => _found;
        public int Target => _target;
        public int Sees(int seat) => seat == _copy ? _thing ^ 1 : _thing;
        public int[] Form => _facts;
        /// Les fois où ce siège montrait un mauvais sang, et ses phrases fausses.
        public int WrongOf(int seat) => _wrong[seat];
        public int FalseOf(int seat) => _false[seat];
        private float PhaseTime => _phase == 0 ? _round == 0 ? Say1 : SayNext : _phase == 1 ? _round == 0 ? Blame1 : BlameNext : _phase == 2 ? _target < 0 ? 0.3f : Needle : Show;

        protected override void Setup()
        {
            List<int> p = Enumerable.Range(0, Things.Length / 2).ToList(); R.Shuffle(p); _pairs = p.Take(Rounds).ToArray(); _wrong = new int[N]; _false = new int[N];
            _botAt = new float[N]; _doubt = Enumerable.Repeat(1f, N).ToArray();
        }

        private void Open()
        {
            _round++; Enter(0); _said = Enumerable.Repeat(-1, N).ToArray(); _votes = Enumerable.Repeat(-1, N).ToArray(); _target = -1; _hit = _tie = false;
            _thing = _pairs[_round] * 2 + R.Next(2); _copy = R.Next(N);
            int k = _pairs[_round] * 6; List<int> f = new List<int> { k + R.Next(2), k + 2 + R.Next(2), k + 4, k + 5 }; R.Shuffle(f); _facts = f.ToArray();
        }

        private void Enter(int phase)
        {
            _phase = phase; _at = _lastAt = T; if (phase < 2) for (int s = 0; s < N; s++) _botAt[s] = T + (phase == 0 ? F(1.2f, 5f) : F(3f, 7.5f));
        }

        protected override void Act(int seat, LiveInput i)
        {
            if (_round < 0) return;
            if (_phase == 0) { if (i.act < Lines && _said[seat] != i.act) { _said[seat] = i.act; _lastAt = T; } return; }
            int who = i.act - Blame; if (_phase == 1 && who >= 0 && who < N && _votes[seat] != who) { _votes[seat] = who; _lastAt = T; }
        }

        protected override void Tick(float dt)
        {
            if (_round < 0) Open();
            bool late = T - _at >= PhaseTime;
            // tout le monde a choisi, et personne ne change plus d'avis : on n'attend pas la fin du temps
            if (_phase == 0) { if (late || (_said.All(k => k >= 0) && T - _lastAt >= Settle)) Enter(1); }
            else if (_phase == 1)
            {
                if (!late && !(_votes.All(v => v >= 0) && T - _lastAt >= Calm)) return;
                int most = _votes.Where(v => v >= 0).GroupBy(v => v).Select(g => g.Count()).DefaultIfEmpty(0).Max();
                List<int> top = Enumerable.Range(0, N).Where(k => most > 0 && _votes.Count(v => v == k) == most).ToList();
                _tie = top.Count > 1; _target = top.Count == 0 ? -1 : N < 4 && top.Contains(_copy) ? _copy : top[R.Next(top.Count)];   // à trois, à égalité, le bon sang frémit et l'attire
                _hit = _target == _copy; Enter(2);
            }
            else if (_phase == 2 && late)
            {
                Enter(3); _marks += _hit ? '1' : '0'; if (_hit) _found++;
                for (int s = 0; s < N; s++) { if (_votes[s] >= 0 && _votes[s] != _copy) _wrong[s]++; if (_said[s] >= 0 && !True(_facts[_said[s]], Sees(s))) { _false[s]++; _doubt[s] = 6f; } }   // les robots ont de la mémoire : celui-là a menti
            }
            else if (_phase == 3 && late) { if (_found >= Need || _round + 1 >= Rounds) Finish(); else Open(); }
        }

        /// N : les bons sangs trouvés. M, deux bits par siège : les fois où il montrait un mauvais sang ; puis deux bits par siège : ses phrases fausses.
        public override LiveResult Result => new LiveResult { Level = _found >= Need ? 2 : _found >= 1 ? 1 : 0, N = _found, M = Enumerable.Range(0, N).Sum(s => Math.Min(3, _wrong[s]) << (2 * s) | Math.Min(3, _false[s]) << (8 + 2 * s)) };

        protected override void Fill(LiveV v, int seat)
        {
            MachinV m = v.machin; m.round = Math.Max(0, _round); m.rounds = Rounds; m.need = Need; m.found = _found; m.marks = _marks;
            v.left = _round < 0 ? Say1 : _phase < 2 ? Math.Max(0f, PhaseTime - (T - _at)) : 0f;   // la pendule compte jusqu'à la fin de cette étape, pas jusqu'à la fin du jeu
            if (_round < 0) return;
            m.phase = _phase; m.u = Clamp((T - _at) / PhaseTime, 0f, 1f); bool told = seat == Possessed || _phase == 3;   // le possédé sait tout ; les autres, seulement quand le sang a répondu
            m.mine = Sees(seat); if (told) { m.other = m.mine ^ 1; m.copy = _copy; }
            m.facts.AddRange(_facts); m.votes.AddRange(_votes); m.target = _target; m.tie = _tie; m.hit = _phase == 3 && _hit;
            for (int s = 0; s < N; s++) m.said.Add(_phase > 0 || s == seat || _said[s] < 0 ? _said[s] : -2);
        }

        // ------------------------------------------------------------------ les robots

        private float[] _botAt = new float[0], _doubt = new float[0];

        /// Un robot choisit une phrase vraie pour ce qu'il voit, puis montre le sang qui colle le moins avec le reste (le sien, si c'est lui). Le possédé sait qui
        /// est la copie : il reste vague, ou prend une phrase de l'autre objet pour qu'on hésite, et il montre quelqu'un d'autre.
        protected override LiveInput BotHand(int seat, float dt)
        {
            var hand = new LiveInput(In[seat].x, In[seat].y); if (_round < 0 || _phase > 1 || T < _botAt[seat]) return hand;
            bool bad = seat == Possessed;
            if (_phase == 0)
            {
                if (_said[seat] >= 0) return hand; int see = bad ? _thing : Sees(seat), roll = R.Next(100);
                // 0 : une phrase vraie pour ce que je vois seulement ; 1 : vraie pour les deux ; 2 : vraie pour l'autre objet
                int kind = !bad ? roll < 72 ? 0 : 1 : seat == _copy ? roll < BadCopy ? 0 : 1 : roll < (N < 4 ? BadLie3 : BadLie) ? 2 : roll < 85 ? 1 : 0;
                List<int> fit = Enumerable.Range(0, Lines).Where(i => KindOf(_facts[i], see) == kind).ToList(); hand.act = fit[R.Next(fit.Count)];
                return hand;
            }
            _botAt[seat] = T + F(1f, 1.8f); int who = bad ? Frame(seat) : Suspect(seat);
            if (who >= 0 && who != _votes[seat]) hand.act = Blame + who;
            return hand;
        }

        private static int KindOf(int fact, int thing) => Both(fact) ? 1 : True(fact, thing) ? 0 : 2;

        /// Pour chaque copie possible, à quel point ce qui s'est dit s'explique, qu'un des autres mente ou non.
        private int Suspect(int me)
        {
            int see = Sees(me); var weight = new float[N];
            for (int copy = 0; copy < N; copy++)
                for (int liar = -1; liar < N; liar++)   // -1 : cette fois, personne ne ment
                {
                    if (liar == me) continue; float w = liar < 0 ? 1.2f : _doubt[liar];
                    for (int p = 0; p < N; p++)
                    {
                        if (p == me || _said[p] < 0) continue; int kind = KindOf(_facts[_said[p]], see);   // vu d'ici : 0 comme moi, 1 les deux, 2 l'autre objet
                        bool same = copy != me && p != copy; if (!same) kind = 2 - kind;                 // celui-là voit-il la même chose que moi ?
                        w *= p == liar ? p == copy ? new[] { 0.05f, 0.4f, 0.55f }[kind] : new[] { 0.22f, 0.44f, 0.34f }[kind] : new[] { 0.72f, 0.26f, 0.02f }[kind];
                    }
                    weight[copy] += w;
                }
            int best = Enumerable.Range(0, N).OrderByDescending(k => weight[k]).First(); float sum = weight.Sum();
            if (_votes[me] >= 0 && weight[best] < weight[_votes[me]] * 1.25f) return _votes[me];   // il ne change pas d'avis pour si peu
            if (sum <= 0f || weight[best] / sum < 0.4f) { if (T - _at < PhaseTime * 0.62f) return -1; if (R.Next(3) == 0) return R.Next(N); }
            return best;
        }

        /// Le possédé montre celui que la table soupçonne déjà, tant que ce n'est pas la copie.
        private int Frame(int me)
        {
            List<int> ok = Enumerable.Range(0, N).Where(k => k != me && k != _copy).ToList(); if (ok.Count == 0) return -1;
            if (_votes[me] >= 0 && _votes[me] != _copy && _votes.Count(v => v == _votes[me]) > 1) return _votes[me];
            int most = ok.Max(k => _votes.Where((v, s) => s != me && v == k).Count()); List<int> top = ok.Where(k => _votes.Where((v, s) => s != me && v == k).Count() == most).ToList();
            return _votes[me] >= 0 && top.Contains(_votes[me]) ? _votes[me] : top[R.Next(top.Count)];
        }
    }
}
