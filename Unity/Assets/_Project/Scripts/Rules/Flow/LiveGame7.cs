using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Flow
{
    // Les mini-jeux du lot 7 (demande de Loïc du 24 décembre 2026, 13 h 20 : « Trouve-moi des références comme ça ») : Le Machin, clin d'œil à The Thing.
    // Le moteur commun est dans LiveGame.cs.

    // =================================================================================================== LE MACHIN

    [Serializable]
    public sealed class MachinV
    {
        public int round, rounds;                              // le bloc de glace en cours, et combien il y en a
        public int phase;                                      // 0 : on parle et on accuse ; 1 : l'aiguille descend ; 2 : le sang répond
        public float u;                                        // 0 à 1 : où en est cette phase
        public int mine = -1;                                  // ce que je vois dans la glace
        public int other = -1, copy = -1;                      // ce que voit l'autre camp, et qui est la copie : chez le possédé dès le début, chez tout le monde quand on l'a trouvée, -1 sinon
        public List<int> facts = new List<int>();              // les six lignes de la fiche
        public List<int> said = new List<int>();               // ce qui s'est dit sur ce bloc, dans l'ordre : 10 fois le siège, plus la ligne
        public List<int> votes = new List<int>();              // pour chaque siège, le sang qu'il accuse (-1 : aucun)
        public int target = -1; public bool hit, tie;          // le sang piqué ; c'était la copie ; l'aiguille a hésité entre deux
        public string marks = "";                              // un chiffre par bloc passé : 1 la copie est trouvée, 0 elle court encore
        public int found, need;
    }

    /// Le Machin. Un objet est pris dans un bloc de glace, et chacun le voit sur son écran. Tout le monde voit le même, sauf un joueur : la copie. Elle voit
    /// autre chose, qui y ressemble, et personne ne le lui dit. On décrit ce qu'on voit sans le nommer, ou on coche une ligne de la fiche ; celui qui n'est
    /// jamais d'accord est la copie, et c'est peut-être soi. Chacun montre alors un sang, même le sien ; l'aiguille chauffée pique le plus montré, et le
    /// sang de la copie bondit. Trois blocs, quatre à trois joueurs. Si on la trouve, tout le monde voit les deux objets : un mensonge se lit alors tout seul. Sinon, on ne sait rien.
    /// Gestes : 0 à 5, dire cette ligne (deux fois par bloc) ; Blame + un siège, montrer ce sang.
    public sealed class LiveMachin : LiveGame
    {
        public const int Lines = 6, Says = 2, Blame = 10;
        public static float First = 17f, Talk = 15f, First3 = 14f, Talk3 = 11f, Needle = 1.7f, Show = 2.6f, ShowHit = 3.6f, Calm = 1.2f;

        /// Deux par deux, ils se ressemblent : le bloc montre l'un à tout le monde, et l'autre à la copie.
        public static readonly string[] Things =
        {
            "UN BEIGNET", "UN PNEU", "UN SAUCISSON", "UN TECKEL", "UN CACTUS", "UN HÉRISSON", "UN PARAPLUIE", "UNE CHAUVE-SOURIS", "UN FANTÔME", "UN DRAP",
            "UNE PIZZA", "UNE HORLOGE", "UNE PIEUVRE", "UN LUSTRE", "UNE SOUCOUPE", "UN CHAPEAU", "UN ACCORDÉON", "UN RADIATEUR"
        };
        /// Six lignes par paire : deux vraies pour le premier seulement, deux pour le second seulement, deux pour les deux.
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
        public const string Me = "C'EST MOI !";
        public static string Accuses(string name) => "C'EST " + (name ?? "").ToUpperInvariant() + " !";
        /// Cette ligne est-elle vraie pour cette chose ? (une ligne ne sert qu'à sa paire)
        public static bool True(int fact, int thing) { int k = fact % 6; return fact / 6 == thing / 2 && (k >= 4 || k / 2 == thing % 2); }
        public static bool Both(int fact) => fact % 6 >= 4;

        private int[] _pairs = new int[0], _facts = new int[Lines], _votes = new int[0];
        private readonly List<int> _said = new List<int>();
        private int _round = -1, _phase, _thing, _copy, _target = -1, _found;
        private float _at, _votedAt;
        private bool _hit, _tie;
        private string _marks = "";

        /// À trois, le possédé pèse lourd : un bloc de plus, et moins de monde à écouter pour chacun.
        public int Rounds => N < 4 ? 4 : 3;
        public override float Length => (N < 4 ? First3 + Talk3 * 3f : First + Talk * 2f) + Rounds * (Needle + ShowHit) + 1f;
        /// Pour les essais : le bloc en cours, sa phase, la copie, ce que voit la table, combien on en a trouvé.
        public int Round => _round;
        public int Phase => _phase;
        public int Copy => _copy;
        public int Thing => _thing;
        public int Found => _found;
        public int Target => _target;
        public int Sees(int seat) => seat == _copy ? _thing ^ 1 : _thing;
        public int[] Form => _facts;
        public int Need => 2;
        private float TalkTime => N < 4 ? _round == 0 ? First3 : Talk3 : _round == 0 ? First : Talk;

        protected override void Setup()
        {
            List<int> p = Enumerable.Range(0, Things.Length / 2).ToList(); R.Shuffle(p); _pairs = p.Take(Rounds).ToArray();
            _botSayAt = new float[N]; _botVoteAt = new float[N]; _botSaid = new int[N]; _doubt = Enumerable.Repeat(1f, N).ToArray();
        }

        private void Open()
        {
            _round++; _phase = 0; _at = T; _votedAt = T; _said.Clear(); _votes = Enumerable.Repeat(-1, N).ToArray(); _target = -1; _hit = _tie = false;
            _thing = _pairs[_round] * 2 + R.Next(2); _copy = R.Next(N);
            List<int> f = Enumerable.Range(_pairs[_round] * 6, 6).ToList(); R.Shuffle(f); _facts = f.ToArray();
            for (int s = 0; s < N; s++) { _botSayAt[s] = T + F(1.2f, 4f); _botVoteAt[s] = T + F(5.5f, 9f); _botSaid[s] = 0; }
        }

        protected override void Act(int seat, LiveInput i)
        {
            if (_phase != 0 || _round < 0) return;
            if (i.act < Lines)
            {
                if (_said.Count(k => k / 10 == seat) >= Says || _said.Contains(seat * 10 + i.act)) return;
                _said.Add(seat * 10 + i.act); Bark(seat, Facts[_facts[i.act]]); return;
            }
            int who = i.act - Blame; if (who < 0 || who >= N || _votes[seat] == who) return;
            _votes[seat] = who; _votedAt = T; Bark(seat, who == seat ? Me : Accuses(Names[who]));
        }

        protected override void Tick(float dt)
        {
            if (_round < 0) Open();
            if (_phase == 0)
            {
                // tout le monde a montré un sang et personne ne change plus d'avis : l'aiguille n'attend pas la fin du temps
                if (T - _at < TalkTime && !(_votes.All(v => v >= 0) && T - _votedAt >= Calm)) return;
                int most = _votes.Where(v => v >= 0).GroupBy(v => v).Select(g => g.Count()).DefaultIfEmpty(0).Max();
                List<int> top = Enumerable.Range(0, N).Where(k => most > 0 && _votes.Count(v => v == k) == most).ToList();
                _tie = top.Count > 1; _target = top.Count == 0 ? -1 : N < 4 && top.Contains(_copy) ? _copy : top[R.Next(top.Count)];   // à trois, à égalité, le sang de la copie frémit et l'attire
                _hit = _target == _copy; _phase = 1; _at = T;
            }
            else if (_phase == 1 && T - _at >= (_target < 0 ? 0.3f : Needle))
            {
                _phase = 2; _at = T; _marks += _hit ? '1' : '0'; if (!_hit) return;
                _found++; foreach (int k in _said) if (k / 10 != _copy && !True(_facts[k % 10], _thing)) _doubt[k / 10] = 6f;   // les robots ont de la mémoire : celui-là a menti
            }
            else if (_phase == 2 && T - _at >= (_hit ? ShowHit : Show)) { if (_round + 1 >= Rounds) Finish(); else Open(); }
        }

        /// N : les copies trouvées. M : les blocs où l'on a piqué quelqu'un d'autre, ou personne.
        public override LiveResult Result => new LiveResult { Level = _found >= Need ? 2 : _found >= 1 ? 1 : 0, N = _found, M = _marks.Count(c => c == '0') };

        protected override void Fill(LiveV v, int seat)
        {
            MachinV m = v.machin; m.round = Math.Max(0, _round); m.rounds = Rounds; m.need = Need; m.found = _found; m.marks = _marks;
            v.left = _round < 0 ? (N < 4 ? First3 : First) : _phase == 0 ? Math.Max(0f, TalkTime - (T - _at)) : 0f;   // la pendule compte jusqu'à l'aiguille, pas jusqu'à la fin
            if (_round < 0) return;
            float all = _phase == 0 ? TalkTime : _phase == 1 ? _target < 0 ? 0.3f : Needle : _hit ? ShowHit : Show; m.phase = _phase; m.u = Clamp((T - _at) / all, 0f, 1f);
            bool told = seat == Possessed || (_phase == 2 && _hit);   // le possédé sait tout ; les autres, seulement quand la copie est trouvée
            m.mine = Sees(seat); if (told) { m.other = m.mine ^ 1; m.copy = _copy; }
            m.facts.AddRange(_facts); m.said.AddRange(_said); m.votes.AddRange(_votes); m.target = _target; m.tie = _tie; m.hit = _phase == 2 && _hit;
        }

        // ------------------------------------------------------------------ les robots

        private float[] _botSayAt = new float[0], _botVoteAt = new float[0], _doubt = new float[0];
        private int[] _botSaid = new int[0];

        /// Un robot coche une ligne vraie pour ce qu'il voit, puis une autre, et montre le sang qui colle le moins avec le reste (le sien, si c'est lui
        /// l'intrus). Le possédé sait qui est la copie : il reste vague, ou coche une ligne de l'autre objet pour qu'on hésite, et montre quelqu'un d'autre.
        protected override LiveInput BotHand(int seat, float dt)
        {
            var hand = new LiveInput(In[seat].x, In[seat].y); if (_round < 0 || _phase != 0) return hand;
            bool bad = seat == Possessed;
            if (T >= _botSayAt[seat] && _botSaid[seat] < Says)
            {
                _botSaid[seat]++; _botSayAt[seat] = T + F(3f, 5.5f); int see = bad ? _thing : Sees(seat), roll = R.Next(100);
                // 0 : une ligne vraie pour ce que je vois seulement ; 1 : vraie pour les deux ; 2 : vraie pour l'autre objet
                int kind = !bad ? roll < 72 ? 0 : 1 : seat == _copy ? roll < 55 ? 0 : 1 : roll < (N < 4 ? 20 : 34) ? 2 : roll < 80 ? 1 : 0;   // à trois, un mensonge se voit trop
                List<int> mine = Enumerable.Range(0, Lines).Where(i => !_said.Contains(seat * 10 + i)).ToList(), fit = mine.Where(i => KindOf(_facts[i], see) == kind).ToList();
                if (fit.Count == 0) fit = mine.Where(i => KindOf(_facts[i], see) < 2).ToList();
                List<int> fresh = fit.Where(i => _said.All(k => k % 10 != i)).ToList(); if (fresh.Count > 0) fit = fresh;
                if (fit.Count > 0) hand.act = fit[R.Next(fit.Count)];
                return hand;
            }
            if (T >= _botVoteAt[seat])
            {
                _botVoteAt[seat] = T + F(1f, 1.8f); int who = bad ? Frame(seat) : Suspect(seat);
                if (who >= 0 && who != _votes[seat]) hand.act = Blame + who;
            }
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
                    foreach (int k in _said)
                    {
                        int p = k / 10; if (p == me) continue; int kind = KindOf(_facts[k % 10], see);   // vu d'ici : 0 comme moi, 1 les deux, 2 l'autre objet
                        bool same = copy != me && p != copy; if (!same) kind = 2 - kind;                 // celui-là voit-il la même chose que moi ?
                        w *= p == liar ? p == copy ? new[] { 0.05f, 0.4f, 0.55f }[kind] : new[] { 0.22f, 0.44f, 0.34f }[kind] : new[] { 0.72f, 0.26f, 0.02f }[kind];
                    }
                    weight[copy] += w;
                }
            int best = Enumerable.Range(0, N).OrderByDescending(k => weight[k]).First(); float sum = weight.Sum();
            if (_votes[me] >= 0 && weight[best] < weight[_votes[me]] * 1.25f) return _votes[me];   // il ne change pas d'avis pour si peu
            if (sum <= 0f || weight[best] / sum < 0.4f) { if (T - _at < TalkTime * 0.62f) return -1; if (R.Next(3) == 0) return R.Next(N); }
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
