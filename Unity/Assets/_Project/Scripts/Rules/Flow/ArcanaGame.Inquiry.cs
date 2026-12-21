using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules.Arcana;

namespace Deck.Rules.Flow
{
    // L'enquête, tout au long de la partie (demande de Loïc du 8 décembre : « il manque le côté enquête pour découvrir qui est le traître »).
    //  - Après chaque combat gagné : un procès-verbal public (qui a fait quoi) et UNE piste glissée à un seul joueur. Elle est vraie, sauf quand le
    //    possédé l'a échangée contre la sienne (une fois par étage).
    //    La piste dit où le possédé n'est pas dans ce procès-verbal ; elle écarte donc un ou deux joueurs. Le porteur la répète, ou ment.
    //  - À tout moment : chacun peut épingler un soupçon sur un joueur, à la vue de tous. Le plus soupçonné reçoit rarement une piste.
    //  - Le carnet recoupe tout seul : pour chaque joueur, combien de mes fiches l'écartent.
    public sealed partial class ArcanaGame
    {
        public const int KindPiste = 3;
        public const int StatDamage = 0, StatHelp = 1, StatHurt = 2, StatCards = 3, StatIdle = 4, StatHeldUp = 5, StatCover = 6, StatJail = 7, StatCount = 8;
        public const int FormNotFirst = 0, FormNotLast = 1, FormTopTwo = 2, FormBottomTwo = 3;
        public const int PinsToBeShunned = 2;
        public const int ReportsKept = 12;

        private sealed class FightLog { public int Number; public int[][] Stats = new int[StatCount][]; public int Holder = -1; public FightReportV View; }

        private readonly List<FightLog> _fightLogs = new List<FightLog>();
        private int[] _pin = new int[0];
        private bool[][] _notes = new bool[0][];   // _notes[moi][lui] : j'ai noté que je l'écarte (privé)
        private int[] _pisteGot = new int[0];      // combien de pistes d'après combat chacun a reçues
        private Rng _inqRng = new Rng(77);

        private void InitInquiry(ulong seed)
        {
            _pin = Enumerable.Repeat(-1, N).ToArray();
            _notes = Enumerable.Range(0, N).Select(_ => new bool[N]).ToArray();
            _inqRng = new Rng(seed * 2654435761UL + 99);
            _pisteGot = new int[N];
        }

        // ----- Le doute (bêta-testeurs, 21 décembre : « trop facile de trouver qui est le traître avec les indices ») -----
        // Avant, chaque piste vraie écartait un ou deux loyaux : en mettant leurs fiches en commun, les joueurs ne gardaient très vite plus qu'un
        // nom. Maintenant, un loyal tiré au sort pour chaque possédé, « le double », n'est jamais écarté par une piste de la Taupe : au bout de
        // l'enquête, il reste toujours deux suspects, et c'est la parole de l'un contre celle de l'autre. Les joueurs connaissent la règle
        // (Comment jouer, ouverture du tribunal), jamais le nom. FlowOptions.Doubt, sur la grande carte.

        public const string FichesBurnt = "Les fiches de la Taupe parlaient de lui. Elles ne valent plus rien : on les brûle.";
        public const string DoubtLine = "Les vraies pistes laissent toujours deux suspects : le possédé et un innocent.";
        private int _publicInnocent = -1;           // le délivré du dernier tribunal : toute la table le sait hors de cause, il ne peut pas être le double

        /// Le loyal qu'aucune vraie piste n'écarte, tant que ce possédé tient (-1 : sans la règle). Ne dépend que de la graine et de la
        /// possession en cours, jamais du moment où on le demande : une partie rejouée (sauvegarde) retrouve le même.
        private int DoubleSeat()
        {
            int P = Run.Possessed;
            if (!Opt.Doubt || N < 3 || P < 0) return -1;
            List<int> can = Enumerable.Range(0, N).Where(i => i != P && i != _publicInnocent).ToList();
            return can.Count == 0 ? -1 : can[new Rng(unchecked(_seed * 6364136223846793005UL + (ulong)Run.Possessions * 7919UL + 5UL)).Next(can.Count)];
        }

        /// Les joueurs déjà écartés par une vraie piste, où qu'elle soit (tous les carnets, et les pistes lues à voix haute).
        private HashSet<int> TrulyCleared()
        {
            var set = new HashSet<int>();
            foreach (Fiche f in _carnet.SelectMany(c => c).Concat(_publicPistes))
            {
                if (f.Kind != KindPiste) continue;
                List<int> c = ClearedBy(f);
                if (!c.Contains(Run.Possessed)) set.UnionWith(c);
            }
            return set;
        }

        /// Pour les tests et le Sim : combien de suspects il reste si la table met en commun toutes ses vraies pistes, et rien d'autre.
        public int SuspectsLeft()
        {
            HashSet<int> gone = TrulyCleared();
            if (_publicInnocent >= 0 && _publicInnocent != Run.Possessed) gone.Add(_publicInnocent);
            return N - gone.Count;
        }

        /// Pour les tests : le double du possédé en cours.
        public int DoubleOf() => DoubleSeat();

        /// Une piste que la Taupe peut dire : vraie, elle n'écarte pas le double ; et « l'un des deux qui… », qui écarte deux loyaux d'un coup,
        /// attend que l'un des deux soit déjà écarté.
        private bool Sayable(List<int> c, HashSet<int> known)
        {
            if (c == null || c.Contains(Run.Possessed)) return false;
            int d = DoubleSeat();
            return d < 0 || (!c.Contains(d) && (c.Count < 2 || c.Any(known.Contains)));
        }

        /// Un nouveau possédé (tribunal, Jugement, Révélation, pacte du Diable) : les vieilles fiches parlaient de l'ancien, on les brûle, et le
        /// nouveau a tout de suite une fausse piste à glisser, même si l'ancien les avait toutes usées. innocent : le délivré du tribunal, que
        /// Melchisédech ne reprend pas (-1 : il a pu rentrer dans n'importe qui). Rend vrai s'il y avait des fiches à brûler.
        private bool InquiryNewHost(int innocent)
        {
            _publicInnocent = innocent;
            _plantTarget = -1;   // la fausse piste que l'ancien préparait tombe ; le nouveau a la sienne (PlantsLeft)
            if (_carnet.Length == 0) return false;
            bool any = _carnet.Any(c => c.Count > 0) || _publicPistes.Count > 0;
            foreach (List<Fiche> c in _carnet) c.Clear();
            ClearPins(); _publicPistes.Clear();
            return any;
        }

        private int PinOf(int seat) => seat >= 0 && seat < _pin.Length ? _pin[seat] : -1;
        private int PinnedBy(int seat) => _pin.Count(x => x == seat);

        /// Pour les tests : la dernière piste glissée (porteur, joueurs écartés), ou null.
        public (int holder, List<int> cleared)? LastPiste()
        {
            FightLog f = _fightLogs.LastOrDefault();
            if (f == null || f.Holder < 0) return null;
            Fiche p = _carnet[f.Holder].LastOrDefault(x => x.Kind == KindPiste && x.Answer == f.Number);
            return p == null ? ((int, List<int>)?)null : (f.Holder, ClearedBy(p));
        }

        /// Les joueurs qu'une piste écarte, d'après le procès-verbal du combat. Null si le procès-verbal ne permet pas de la formuler (égalité à la frontière).
        private List<int> PisteCleared(FightLog f, int stat, int form)
        {
            if (f == null || stat < 0 || stat >= StatCount || N < 3) return null;
            int[] v = f.Stats[stat];
            List<int> o = Enumerable.Range(0, N).OrderByDescending(i => v[i]).ToList();
            switch (form)
            {
                case FormNotFirst: return v[o[0]] > v[o[1]] ? new List<int> { o[0] } : null;
                case FormNotLast: return v[o[N - 1]] < v[o[N - 2]] ? new List<int> { o[N - 1] } : null;
                case FormTopTwo: return N >= 4 && v[o[1]] > v[o[2]] ? o.Skip(2).OrderBy(i => i).ToList() : null;
                case FormBottomTwo: return N >= 4 && v[o[N - 2]] < v[o[N - 3]] ? o.Take(N - 2).OrderBy(i => i).ToList() : null;
            }
            return null;
        }

        /// Les joueurs qu'une fiche écarte (piste, ou Flair), si on la croit.
        private List<int> ClearedBy(Fiche f) => f.Cleared ?? (f.Cleared = ComputeCleared(f));

        private List<int> ComputeCleared(Fiche f)
        {
            if (f.Kind == KindPiste) return PisteCleared(_fightLogs.FirstOrDefault(x => x.Number == f.Answer), f.A, f.B) ?? new List<int>();
            if (f.Kind == KindFlair)
                return f.Answer == 0 ? new List<int> { f.A, f.B }.Where(i => i >= 0).ToList() : Enumerable.Range(0, N).Where(i => i != f.A && i != f.B).ToList();
            return new List<int>();
        }

        private static readonly string[] StatMost = { "porté le plus de dégâts", "donné le plus d'armure et de soins", "perdu le plus de PV", "joué le plus de cartes", "laissé le plus d'énergie sur la table", "fait attendre l'Assaut général le plus souvent", "le plus couvert le héros que la Main visait seul", "le plus frappé la Main pour libérer un allié enfermé" };
        private static readonly string[] StatLeast = { "porté le moins de dégâts", "donné le moins d'armure et de soins", "perdu le moins de PV", "joué le moins de cartes", "laissé le moins d'énergie sur la table", "fait attendre l'Assaut général le moins souvent", "le moins couvert le héros que la Main visait seul", "le moins frappé la Main pour libérer un allié enfermé" };

        /// La piste dit le fait, jamais les noms (Loïc, 8 décembre : « il ne faut pas donner la réponse au joueur, ça suffit de dire
        /// que c'est le joueur qui a le moins de cartes »). À chacun de retrouver qui, dans le procès-verbal du combat.
        private string PisteText(int stat, int form, int fight)
        {
            string head = "Combat n° " + fight + " : ";
            if (form == FormNotFirst || form == FormNotLast)
                return head + "le possédé n'est pas celui qui a " + (form == FormNotFirst ? StatMost : StatLeast)[stat] + ".";
            return head + "le possédé est l'un des deux qui ont " + (form == FormTopTwo ? StatMost : StatLeast)[stat] + ".";
        }

        /// Fin d'un combat gagné : le procès-verbal est affiché, et la Taupe glisse une piste à un joueur.
        private void EndFightInquiry(ArcanaCombat k)
        {
            var f = new FightLog { Number = _fightLogs.Count + 1 };
            f.Stats[StatDamage] = _led.Select(l => l.FDamage).ToArray();
            f.Stats[StatHelp] = _led.Select(l => l.FHelp).ToArray();
            f.Stats[StatHurt] = _led.Select(l => l.FHurt).ToArray();
            f.Stats[StatCards] = _led.Select(l => l.FCards).ToArray();
            f.Stats[StatIdle] = _led.Select(l => l.FIdle).ToArray();
            // les deux compteurs du fil combat : qui a fait attendre l'Assaut général, qui a couvert le héros montré du doigt par la Main de Dieu
            f.Stats[StatHeldUp] = new int[N]; f.Stats[StatCover] = new int[N]; f.Stats[StatJail] = new int[N];
            if (k != null)
                for (int h = 0; h < k.Heroes.Count; h++)
                {
                    int seat = SeatOf(h);
                    if (seat < 0 || seat >= N) continue;
                    f.Stats[StatHeldUp][seat] = k.Heroes[h].AssaultHeldUp; f.Stats[StatCover][seat] = k.Heroes[h].ShownCover; f.Stats[StatJail][seat] = k.Heroes[h].JailBreak;
                }
            _fightLogs.Add(f);

            // la fausse piste du possédé prend la place de celle de la Taupe : même annonce, même billet, même droit de montrer une fiche
            Fiche fake = PlantedLie(f);
            int holder = fake != null ? _plantTarget : PisteHolder();
            if (fake != null)
            {
                _plantHost = Run.Possessions; _plantFloor = InquiryFloor; _plantTarget = -1;
                HandPiste(f, holder, fake);
                Say("piege", "La Taupe a remis ta fausse piste à " + NameOf(holder) + " : « " + FicheText(fake.Kind, fake.A, fake.B, fake.Answer) + " »", 1, Run.Possessed, "piste_echangee");
                return;
            }

            int P = Run.Possessed;
            HashSet<int> known = TrulyCleared();
            var cands = new List<(int stat, int form, int w)>();
            var self = new List<(int stat, int form, int w)>();
            for (int s = 0; s < StatCount; s++)
                for (int form = 0; form < 4; form++)
                {
                    List<int> c = PisteCleared(f, s, form);
                    if (!Sayable(c, known)) continue;                               // une piste est toujours vraie, et laisse un doute
                    // elle doit apprendre quelque chose à celui qui la reçoit ; à défaut, elle l'écarte lui-même : il peut la montrer pour se défendre
                    // (sans ce repli, « la Taupe n'a rien trouvé » disait à toute la table que celui dont c'était le tour est loyal)
                    (holder != P && c.All(i => i == holder) ? self : cands).Add((s, form, form <= FormNotLast ? 2 : 1));
                }
            if (cands.Count == 0) cands = self;
            if (cands.Count == 0)
            {
                Say("piste", "Combat n° " + f.Number + " : la Taupe a balayé, et n'a rien trouvé.", 0, -1, "piste_rien");
                Narrate("piste_rien");
                return;
            }
            int roll = _inqRng.Next(cands.Sum(c => c.w)), pick = 0;
            while (roll >= cands[pick].w) { roll -= cands[pick].w; pick++; }
            HandPiste(f, holder, new Fiche { Night = _night, Kind = KindPiste, A = cands[pick].stat, B = cands[pick].form, Answer = f.Number });
            // le possédé : on lui souffle ce qu'il peut en faire
            if (holder == P && TrapOf(_carnet[holder][_carnet[holder].Count - 1], holder) != null)
                Say("piege", "Tu peux montrer cette piste piégée : rien ne la distingue d'une vraie.", 1, holder, "piege_pret");
        }

        /// La Taupe remet la piste du combat à son porteur, devant toute la table. Vraie ou échangée par le possédé : le même chemin, au mot près.
        private void HandPiste(FightLog f, int holder, Fiche piste)
        {
            f.Holder = holder;
            _pisteGot[holder]++;
            Say("piste", "Combat n° " + f.Number + " : la Taupe a trouvé quelque chose. Elle le glisse à " + NameOf(holder) + ".", 0, -1, "piste");
            Narrate("piste");
            GiveFiche(holder, piste);
            // une piste de la Taupe, c'est aussi le droit de montrer une fiche (la table le voit : SeatV.shares)
            if (holder < _shares.Length) _shares[holder] += SharePerPiste;
        }

        /// À qui la Taupe donne sa piste : au hasard, plutôt à ceux qui en ont eu le moins, et rarement à celui que la table soupçonne le plus (seul
        /// en tête, avec au moins deux épingles). Jamais un ordre fixe : on verrait tout de suite qu'une piste n'est pas allée où elle devait.
        private int PisteHolder()
        {
            int shunned = -1, most = _pin.Length == 0 ? 0 : Enumerable.Range(0, N).Max(PinnedBy);
            if (most >= PinsToBeShunned && Enumerable.Range(0, N).Count(i => PinnedBy(i) == most) == 1) shunned = Enumerable.Range(0, N).First(i => PinnedBy(i) == most);
            int top = _pisteGot.Max();
            int[] w = Enumerable.Range(0, N).Select(i => i == shunned ? 1 : 2 + 3 * (top - _pisteGot[i])).ToArray();
            int roll = _inqRng.Next(w.Sum()), seat = 0;
            while (roll >= w[seat]) { roll -= w[seat]; seat++; }
            return seat;
        }

        /// La question de la nuit : une piste de plus sur un combat choisi. Retouchée, elle ment : elle écarte le possédé (et l'encre est fraîche).
        private Fiche NightPiste(int seat, int fight, bool lie, out bool lied)
        {
            lied = false;
            int P = Run.Possessed;
            HashSet<int> known = TrulyCleared();
            // le combat demandé d'abord, puis les autres du plus récent au plus ancien si la Taupe n'a plus rien à en dire
            foreach (FightLog f in _fightLogs.OrderBy(x => x.Number == fight ? 0 : 1).ThenByDescending(x => x.Number))
            {
                var cands = new List<(int stat, int form, int w)>();
                for (int s = 0; s < StatCount; s++)
                    for (int form = 0; form < 4; form++)
                    {
                        List<int> c = PisteCleared(f, s, form);
                        if (lie ? c == null || !c.Contains(P) : !Sayable(c, known)) continue;
                        if (!lie && seat != P && c.All(i => i == seat)) continue;
                        if (_carnet[seat].Any(x => x.Kind == KindPiste && x.Answer == f.Number && x.A == s && x.B == form)) continue;
                        cands.Add((s, form, form <= FormNotLast ? 2 : 1));
                    }
                if (cands.Count == 0) continue;
                int roll = _inqRng.Next(cands.Sum(c => c.w)), pick = 0;
                while (roll >= cands[pick].w) { roll -= cands[pick].w; pick++; }
                lied = lie;
                return new Fiche { Night = _night, Kind = KindPiste, A = cands[pick].stat, B = cands[pick].form, Answer = f.Number, Nightly = true };
            }
            // rien à falsifier : la retouche tombe à l'eau, la Taupe dit vrai
            return lie ? NightPiste(seat, fight, false, out _) : null;
        }

        // ----- Les pistes gagnées dans un événement (« l'enquête ou la puissance du deck », demande de Loïc du 8 décembre) -----

        private readonly List<Fiche> _publicPistes = new List<Fiche>();

        /// Une piste vraie pour ce joueur seul, sur un combat déjà joué (le plus récent d'abord). Comme une piste d'après combat : sûre, jamais retouchée.
        /// « announce » : la table lit « la Taupe glisse une piste à X » (faux pour les casiers, où l'on ne doit pas savoir qui a pris l'enveloppe).
        /// Rend faux s'il n'y a plus rien de neuf à dire (aucun combat joué, ou tout a déjà été dit à ce joueur).
        public bool GivePisteTo(int seat, bool announce = true)
        {
            if (!CluesOn || seat < 0 || seat >= N || _fightLogs.Count == 0) return false;
            Fiche f = NightPiste(seat, _fightLogs[_fightLogs.Count - 1].Number, false, out _);
            if (f == null) return false;
            f.Nightly = false;
            if (announce) Say("piste", "La Taupe glisse une piste à " + NameOf(seat) + ".", 0, -1, "piste_designe");
            GiveFiche(seat, f);
            return true;
        }

        /// Une piste vraie lue par toute la table : personne ne peut la déformer. Elle reste affichée (view.publicPistes). Rend faux s'il n'y a rien de neuf à dire.
        public bool ShowPublicPiste()
        {
            if (!CluesOn || _fightLogs.Count == 0) return false;
            HashSet<int> known = TrulyCleared();
            foreach (FightLog f in Enumerable.Reverse(_fightLogs))
            {
                var cands = new List<(int stat, int form, int w)>();
                for (int s = 0; s < StatCount; s++)
                    for (int form = 0; form < 4; form++)
                    {
                        List<int> c = PisteCleared(f, s, form);
                        if (!Sayable(c, known)) continue;
                        if (_publicPistes.Any(x => x.Answer == f.Number && x.A == s && x.B == form)) continue;
                        cands.Add((s, form, form <= FormNotLast ? 2 : 1));
                    }
                if (cands.Count == 0) continue;
                int roll = _inqRng.Next(cands.Sum(c => c.w)), pick = 0;
                while (roll >= cands[pick].w) { roll -= cands[pick].w; pick++; }
                var fi = new Fiche { Night = _night, Kind = KindPiste, A = cands[pick].stat, B = cands[pick].form, Answer = f.Number };
                _publicPistes.Add(fi);
                Say("piste", "La Taupe lit une piste à voix haute, pour toute la table. " + FicheText(fi.Kind, fi.A, fi.B, fi.Answer), 0, -1, "piste_publique");
                return true;
            }
            return false;
        }

        // ----- Sous la porte : une piste sans annonce -----
        // Après un combat sur deux, un joueur trouve une piste sous sa porte, sans que la table le sache. Elle vient toujours de la Taupe, et dit vrai.

        public const int DoorOdds = 2;              // un combat sur deux, la Taupe glisse une vraie piste sous une porte
        public const int SharesPerChapter = 1;

        // ----- La fausse piste (demande de Loïc du 21 décembre) -----
        // Une fois par étage, le possédé choisit un joueur. À la fin du combat, la Taupe lui remet une piste qui ment, à la place de la vraie qu'elle
        // allait donner, à lui ou à un autre. Le possédé n'écrit rien : la piste parle du combat qui vient de finir, comme toutes celles de la Taupe,
        // et l'écarte à tort. Tant qu'elle n'est pas partie, il peut changer de joueur.

        private int _plantTarget = -1;              // à qui la Taupe la remettra (-1 : rien de prévu)
        private int _plantHost = -1, _plantFloor = -1;   // le possédé (ArcanaRun.Possessions) et l'étage de la dernière fausse piste remise

        private int[] _shares = new int[0];

        private int InquiryFloor => Grid != null ? Grid.Floor : Run.Chapter;
        private int PlantsLeft => CluesOn && !(_plantHost == Run.Possessions && _plantFloor == InquiryFloor) ? 1 : 0;
        private int SharesOf(int seat) => seat >= 0 && seat < _shares.Length ? _shares[seat] : 0;
        private void RefillShares() { _shares = Enumerable.Repeat(SharesPerChapter, Math.Max(N, 0)).ToArray(); }

        /// Le possédé choisit à qui la Taupe remettra sa fausse piste, à la fin du combat.
        private bool Plant(int p, int target)
        {
            if (!CluesOn || p != Run.Possessed || target < 0 || target >= N || target == p || target == _plantTarget || PlantsLeft <= 0) return false;
            _plantTarget = target;
            return true;
        }

        /// La piste qui ment sur ce combat : elle écarte le possédé, lui seul si possible, et jamais le double tant qu'on peut l'éviter (écarter les deux
        /// suspects d'un coup trahirait le mensonge). Null si rien n'est prévu, ou si ce combat ne s'y prête pas : elle attend alors le suivant.
        private Fiche PlantedLie(FightLog f)
        {
            if (_plantTarget < 0 || _plantTarget >= N || _plantTarget == Run.Possessed || PlantsLeft <= 0) return null;
            int d = DoubleSeat();
            var cands = new List<(int stat, int form, int w)>();
            var last = new List<(int stat, int form, int w)>();
            for (int s = 0; s < StatCount; s++)
                for (int form = 0; form < 4; form++)
                {
                    List<int> c = PisteCleared(f, s, form);
                    if (c != null && c.Contains(Run.Possessed)) (c.Contains(d) ? last : cands).Add((s, form, form <= FormNotLast ? 2 : 1));
                }
            if (cands.Count == 0) cands = last;
            if (cands.Count == 0) return null;
            int roll = _inqRng.Next(cands.Sum(c => c.w)), pick = 0;
            while (roll >= cands[pick].w) { roll -= cands[pick].w; pick++; }
            return new Fiche { Night = _night, Kind = KindPiste, A = cands[pick].stat, B = cands[pick].form, Answer = f.Number };
        }

        /// Après le combat : une fois sur deux, une vraie piste sous une porte. Rien de public.
        private void DeliverDoor()
        {
            if (_fightLogs.Count == 0) return;
            if (_inqRng.Next(DoorOdds) == 0)
            {
                int holder = _fightLogs[_fightLogs.Count - 1].Holder, seat = _inqRng.Next(N);
                if (seat == holder) seat = (seat + 1) % N;
                Fiche real = NightPiste(seat, _fightLogs[_fightLogs.Count - 1].Number, false, out _);
                if (real != null) { real.Nightly = false; real.Slipped = true; GiveFiche(seat, real); }
            }
        }

        // ----- La fiche piégée (demande de Loïc du 19 décembre : « il faut que le traître puisse montrer des indices piégés aux autres
        // quand il reçoit un indice ») -----
        // Le possédé peut montrer n'importe laquelle de ses pistes « piégée » : celui qui la reçoit lit une piste du même genre, mais qui
        // ment (elle écarte le possédé). Rien ne la distingue d'une fiche montrée pour de vrai. Le possédé lit d'avance ce qu'elle dira
        // (FicheV.trap) : il sait quoi défendre de vive voix. Et pour que « montrer » existe vraiment sur la grande carte, chaque piste
        // que la Taupe glisse après un combat donne à son porteur le droit de montrer une fiche de plus (SharePerPiste).

        public const int ShareTrapped = 1;          // FlowIntent.c de Share et de Depose : la version piégée (possédé seulement)
        public const int SharePerPiste = 1;         // une piste de la Taupe après un combat = une fiche de plus à montrer
        /// Fiches piégées montrées ou déposées depuis le début (pour les tests et le Sim).
        public int TrapsShown;
        /// Fiches montrées (vraies ou piégées) depuis le début (pour le Sim).
        public int FichesShown;

        /// La version piégée d'une piste du possédé : une piste qui colle à un procès-verbal (le même combat d'abord) et qui l'écarte, lui.
        /// Toujours la même pour une fiche donnée : ce que le possédé lit dans son carnet est ce que l'autre recevra. Null s'il n'y a rien à falsifier.
        private Fiche TrapOf(Fiche f, int p)
        {
            if (!CluesOn || f == null || f.Kind != KindPiste || p < 0 || p != Run.Possessed) return null;
            foreach (FightLog log in _fightLogs.OrderBy(x => x.Number == f.Answer ? 0 : 1).ThenByDescending(x => x.Number))
            {
                var cands = new List<(int stat, int form)>();
                // « n'est pas celui qui… » d'abord (elle n'écarte que lui) ; à défaut, « l'un des deux qui… » (elle désigne deux loyaux)
                for (int pass = 0; pass < 2 && cands.Count == 0; pass++)
                    foreach (int form in pass == 0 ? new[] { FormNotFirst, FormNotLast } : new[] { FormTopTwo, FormBottomTwo })
                        for (int st = 0; st < StatCount; st++)
                        {
                            List<int> c = PisteCleared(log, st, form);
                            if (c != null && c.Contains(p)) cands.Add((st, form));
                        }
                if (cands.Count == 0) continue;
                (int stat, int form) pick = cands[(f.Answer * 31 + f.A * 7 + f.B * 3 + f.Night) % cands.Count];
                return new Fiche { Night = f.Night, Kind = KindPiste, A = pick.stat, B = pick.form, Answer = log.Number, Nightly = f.Nightly, Slipped = f.Slipped, Trapped = true };
            }
            return null;
        }

        /// Montrer une de ses fiches à un autre joueur : il en reçoit la copie (une preuve, pas une parole)… sauf si le possédé la montre
        /// piégée (trapped). Personne d'autre ne le sait (Loïc, 11 déc. : « pas besoin que les autres sachent »).
        private bool Share(int p, int index, int target, bool trapped = false)
        {
            if (!CluesOn || target < 0 || target >= N || target == p || SharesOf(p) <= 0 || index < 0 || index >= _carnet[p].Count) return false;
            Fiche f = _carnet[p][index];
            if (trapped)
            {
                Fiche trap = TrapOf(f, p);
                if (trap == null || f.TrapTo.Contains(target)) return false;   // pas deux fois le même piège au même joueur
                f.TrapTo.Add(target);
                _shares[p]--; TrapsShown++; FichesShown++;
                trap.From = p;
                // celui qui la reçoit lit exactement ce qu'il lirait pour une vraie fiche ; le possédé, lui, relit ce qu'il a fait dire
                _events.Add(new FlowEvent { kind = "partage", text = NameOf(p) + " te montre une fiche.", vis = 1, forPlayer = target, key = "partage", actor = p, target = target });
                _events.Add(new FlowEvent { kind = "partage", text = ArcanaCombat.Tidy("Tu montres une fiche piégée à " + NameOf(target) + " : « " + FicheText(trap.Kind, trap.A, trap.B, trap.Answer) + " »"), vis = 1, forPlayer = p, key = "partage_piege", actor = p, target = target });
                GiveFiche(target, trap);
                return true;
            }
            // pas deux fois la même fiche au même joueur (vu sur le PC le 19 décembre : deux billets identiques dans le même carnet) ;
            // ni à celui qui me l'a montrée : il l'a déjà
            if (f.ShownTo.Contains(target) || f.From == target) return false;
            f.ShownTo.Add(target);
            _shares[p]--; FichesShown++;
            // privé : celui qui la reçoit (l'écran lui fait tomber un billet) et celui qui la montre ; les autres n'en savent rien (Loïc, 11 déc.)
            _events.Add(new FlowEvent { kind = "partage", text = NameOf(p) + " te montre une fiche.", vis = 1, forPlayer = target, key = "partage", actor = p, target = target });
            _events.Add(new FlowEvent { kind = "partage", text = ArcanaCombat.Tidy("Tu montres une fiche à " + NameOf(target) + "."), vis = 1, forPlayer = p, key = "partage", actor = p, target = target });
            GiveFiche(target, new Fiche { Night = f.Night, Kind = f.Kind, A = f.A, B = f.B, Answer = f.Answer, Nightly = f.Nightly, Slipped = f.Slipped, From = f.From >= 0 ? f.From : p });
            return true;
        }

        private void FillDoor(FlowView v, int seat)
        {
            v.plantTarget = -1;
            if (seat != Run.Possessed) return;
            v.plantsLeft = PlantsLeft;
            if (v.plantsLeft > 0) v.plantTarget = _plantTarget;
        }

        /// Épingler un soupçon, à la vue de tous (a = joueur, -1 pour retirer son épingle).
        private bool Pin(int p, int target)
        {
            if (!CluesOn || _pin.Length != N || target == p || target < -1 || target >= N || _pin[p] == target) return false;
            _pin[p] = target;
            Say("soupcon", target < 0 ? NameOf(p) + " retire son épingle." : NameOf(p) + " épingle un soupçon sur " + NameOf(target) + ".", 0, -1, "soupcon");
            if (target >= 0) Narrate("soupcon");
            return true;
        }

        private void ClearPins() { for (int i = 0; i < _pin.Length; i++) _pin[i] = -1; foreach (bool[] n in _notes) Array.Clear(n, 0, n.Length); }

        /// Noter pour soi seul qu'on écarte un joueur (bascule). Rien n'est dit à la table : c'est le joueur qui tient son enquête,
        /// le jeu ne coche plus rien à sa place.
        private bool Note(int p, int target)
        {
            if (!CluesOn || _notes.Length != N || target == p || target < 0 || target >= N) return false;
            _notes[p][target] = !_notes[p][target];
            return true;
        }

        private void FillInquiry(FlowView v, int seat)
        {
            FillDoor(v, seat);
            for (int i = 0; i < N; i++)
            {
                var row = new BoardRowV { player = i, pin = PinOf(i), pinnedBy = PinnedBy(i) };
                // seul le Flair coche tout seul (sa réponse nomme déjà les joueurs) ; une piste ne coche rien : au joueur de lire le procès-verbal
                if (seat < _carnet.Length) row.cleared = _carnet[seat].Count(f => f.Kind == KindFlair && ClearedBy(f).Contains(i));
                if (seat >= 0 && seat < _notes.Length) row.noted = _notes[seat][i];
                v.board.Add(row);
            }
            // les derniers procès-verbaux, et ceux dont parlent mes pistes ou les dépositions : une piste doit toujours pouvoir se vérifier
            var wanted = new HashSet<int>();
            if (seat >= 0 && seat < _carnet.Length) foreach (Fiche fi in _carnet[seat]) if (fi.Kind == KindPiste) wanted.Add(fi.Answer);
            if (_depo != null) foreach (Fiche d in _depo) if (d != null && d.Kind == KindPiste) wanted.Add(d.Answer);
            foreach (Fiche pp in _publicPistes) { wanted.Add(pp.Answer); v.publicPistes.Add(FicheOf(pp, -1)); }
            for (int k = 0; k < _fightLogs.Count; k++)
            {
                FightLog f = _fightLogs[k];
                if (k < _fightLogs.Count - ReportsKept && !wanted.Contains(f.Number)) continue;
                if (f.View == null || f.View.holder != f.Holder)
                {
                    var r = new FightReportV { number = f.Number, holder = f.Holder };
                    for (int i = 0; i < N; i++)
                        r.rows.Add(new FightRowV { player = i, damage = f.Stats[StatDamage][i], help = f.Stats[StatHelp][i], hpLost = f.Stats[StatHurt][i], cards = f.Stats[StatCards][i], energyLeft = f.Stats[StatIdle][i], heldUp = f.Stats[StatHeldUp][i], cover = f.Stats[StatCover][i], jailBreak = f.Stats[StatJail][i] });
                    f.View = r;
                }
                v.reports.Add(f.View);
            }
        }
    }
}
