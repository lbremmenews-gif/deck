using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules.Arcana;

namespace Deck.Rules.Flow
{
    /// Les indices : de quoi chercher le possédé, et de quoi en débattre au tribunal. Rien ici ne le désigne d'un coup.
    ///
    ///  1. LES MIETTES. Chaque geste sale laisse des miettes sur celui qui le fait, sans que personne le voie :
    ///     une Voix, un achat à la Dîme, un bulletin en trop (le possédé seulement) ; mais aussi une carte louche
    ///     jouée ou prise, de l'énergie laissée sur la table, une corde lâchée, un tronc boudé (tout le monde).
    ///     Un loyal maladroit en a donc aussi. Elles repartent de zéro après chaque tribunal.
    ///  2. LES ÉPREUVES (phase Trial) : Le Tronc, La Corde, La Question de la Taupe. Une avant chaque tribunal,
    ///     d'autres sur le chemin. On y voit qui œuvre pour la table, et on y gagne des bons.
    ///  3. LA VEILLÉE (phase Vigil), la nuit avant le tribunal : chacun interroge la Taupe. Une Pesée gratuite
    ///     (qui de ces deux-là a laissé le plus de miettes), un Flair par bon (le possédé est-il l'un de ces deux).
    ///     Les réponses sont des fiches privées. Le possédé, lui, fait un tour : semer des miettes chez un autre,
    ///     s'essuyer, ou retoucher les fiches d'un joueur (elles diront le contraire).
    ///  4. LE REGISTRE, public, au matin : ce que chacun a fait depuis le dernier tribunal, le nombre de miettes
    ///     balayées, le palier le plus propre, et s'il y a de l'encre fraîche sur une fiche.
    ///  5. LES DÉPOSITIONS : au tribunal, avant le vote, chacun pose une fiche devant tout le monde. La sienne,
    ///     telle quelle, ou une qu'il écrit lui-même. Rien ne distingue les deux. Elles sont retournées ensemble.
    public sealed partial class ArcanaGame
    {
        public const int CrumbVoice = 1, CrumbVoiceMaxPerFight = 2, CrumbSecretBuy = 1, CrumbExtraBallot = 1, CrumbLouche = 1, CrumbLoucheMaxPerFight = 1, CrumbLoucheTaken = 1,
            CrumbIdle = 1, CrumbIdleMaxPerFight = 2, CrumbRopeDropped = 2, CrumbStingy = 1, CrumbSown = 3, CrumbDowned = 1, CrumbLast = 1;
        public const int MaxBons = 2, FreePesees = 1;
        public const int TroncPainPrice = 5, TroncMaxPains = 3, TroncHeal = 12;
        public const int RopeGoldAll = 12, RopeGoldThief = 25, RopeHurt = 6;
        /// Les deux envoyés (Le Garde-Manger, La Consigne, L'Établi) : chacun tire deux jetons, Pain ou Cendre, et en pose un.
        public const int SacAshPercent = 40, SacGold = 15, CrumbAshChosen = 2, CrumbPassedCurse = 1;
        public const int KindPesee = 0, KindFlair = 1, KindTemoin = 2;
        public const int TrickSow = 0, TrickWipe = 1, TrickRetouch = 2;

        private bool CluesOn => Opt.Clues && Run.Possessed >= 0 && N >= 3;

        private sealed class Ledger { public int Damage, Help, EnergyLeft, Louche, HpLost, Crumbs, IdleThisFight, VoicesThisFight, LoucheThisFight, PassedThisFight, FightScore, FDamage, FHelp, FHurt, FCards, FIdle; }
        private sealed class Fiche
        {
            public int Night, Kind, A = -1, B = -1, Answer; public bool Nightly, Slipped, Trapped; public int From = -1; public List<int> Cleared;
            // à qui je l'ai déjà montrée, et à qui j'ai montré sa version piégée : on ne montre pas deux fois la même chose au même joueur
            public readonly List<int> ShownTo = new List<int>(), TrapTo = new List<int>();
        }
        private sealed class Ask { public int Kind, A, B; }

        private Ledger[] _led = new Ledger[0];
        private int[] _bons = new int[0];
        private List<Fiche>[] _carnet = new List<Fiche>[0];
        private int _night;
        private RegisterV _register = new RegisterV();

        private void InitClues()
        {
            _led = Enumerable.Range(0, N).Select(_ => new Ledger()).ToArray();
            _bons = new int[N];
            _carnet = Enumerable.Range(0, N).Select(_ => new List<Fiche>()).ToArray();
            _vigilReady = new bool[N];
            _endNote = new (int, bool)[N];
            _depo = new Fiche[N];
            InitInquiry(_seed);
        }

        private int BonsOf(int seat) => seat >= 0 && seat < _bons.Length ? _bons[seat] : 0;
        /// Pour les tests : les miettes d'un siège (jamais envoyées à un joueur).
        public int CrumbsOf(int seat) => seat >= 0 && seat < _led.Length ? _led[seat].Crumbs : 0;
        private string NameOf(int seat) => seat >= 0 && seat < N ? Run.Party[seat].Name : "?";

        // ================= Les miettes et le registre =================

        private bool Tracking(int seat) => CluesOn && !Apart && seat >= 0 && seat < _led.Length;

        private void Crumb(int seat, int n) { if (Tracking(seat)) _led[seat].Crumbs = Math.Max(0, _led[seat].Crumbs + n); }

        private void NoteCard(int seat, string cardId)
        {
            if (!Tracking(seat)) return;
            Ledger l = _led[seat];
            l.FCards++;
            if (cardId == null || !Cat.Cards.TryGetValue(cardId, out ArcanaCard d) || !d.Louche) return;
            l.Louche++;
            if (l.LoucheThisFight < CrumbLoucheMaxPerFight) { l.LoucheThisFight++; Crumb(seat, CrumbLouche); }
        }

        private void NoteDamage(int seat, int n) { if (Tracking(seat)) { _led[seat].Damage += n; _led[seat].FightScore += n; _led[seat].FDamage += n; } }
        private void NoteHurt(int seat, int n) { if (Tracking(seat)) { _led[seat].HpLost += n; _led[seat].FHurt += n; } }
        private void NoteHelp(int seat, int n) { if (Tracking(seat)) { _led[seat].Help += n; _led[seat].FightScore += n; _led[seat].FHelp += n; } }
        private void NoteDowned(int seat) => Crumb(seat, CrumbDowned);
        /// Passe-Passe : glisser une malédiction à un allié laisse une miette (une fois par combat). La table voit qu'une carte a été glissée, pas laquelle.
        private void NotePassed(int seat, string cardId)
        {
            if (!Tracking(seat) || cardId == null || !Cat.Cards.TryGetValue(cardId, out ArcanaCard d) || d.Kind != CardKind.Malediction) return;
            if (_led[seat].PassedThisFight++ == 0) Crumb(seat, CrumbPassedCurse);
        }
        private void NoteVoice(int seat, int n)
        {
            if (!Tracking(seat)) return;
            Ledger l = _led[seat];
            int add = Math.Min(n, CrumbVoiceMaxPerFight - l.VoicesThisFight);
            if (add > 0) { l.VoicesThisFight += add; Crumb(seat, add * CrumbVoice); }
        }

        /// Fin d'un combat gagné : celui qui a le moins apporté (dégâts, armure et soins donnés) laisse une miette. Un loyal en retrait en ramasse donc aussi.
        private void EndFightClues(ArcanaCombat k)
        {
            if (!CluesOn || Apart || _led.Length == 0) return;
            int min = _led.Min(l => l.FightScore);
            List<int> last = Enumerable.Range(0, N).Where(i => _led[i].FightScore == min).ToList();
            if (last.Count == 1) Crumb(last[0], CrumbLast);
            EndFightInquiry(k);
            DeliverDoor();
        }

        /// Finir son tour : l'énergie laissée sur la table se note (et, à partir de 2, laisse une miette).
        private bool EndTurnOf(ArcanaCombat k, int seat, int hero)
        {
            HeroUnit h = k.Hero(hero);
            int left = h != null && h.Alive && !h.Ended ? h.Energy : 0;
            if (!k.EndTurn(hero)) return false;
            Tally(_cIdle, seat, left);   // le Bilan du Conseil
            if (seat >= 0 && seat < _endNote.Length) _endNote[seat] = (left, false);
            if (Tracking(seat) && left > 0)
            {
                Ledger l = _led[seat];
                l.EnergyLeft += left; l.FIdle += left;
                if (left >= 1 && l.IdleThisFight < CrumbIdleMaxPerFight) { l.IdleThisFight++; Crumb(seat, CrumbIdle); _endNote[seat] = (left, true); }
            }
            return true;
        }

        /// Ce que la dernière fin de tour de chacun a fait noter (énergie laissée, miette) : reprendre son tour l'efface.
        private (int left, bool crumb)[] _endNote = new (int, bool)[0];

        /// Reprendre son tour avant que les autres aient fini : l'énergie n'était pas laissée, elle sort du registre.
        private bool ResumeTurnOf(ArcanaCombat k, int seat, int hero)
        {
            if (!k.ResumeTurn(hero)) return false;
            if (seat < 0 || seat >= _endNote.Length) return true;
            (int left, bool crumb) = _endNote[seat];
            _endNote[seat] = (0, false);
            if (!Apart && seat < _cIdle.Length) _cIdle[seat] = Math.Max(0, _cIdle[seat] - left);
            if (Tracking(seat) && left > 0)
            {
                Ledger l = _led[seat];
                l.EnergyLeft = Math.Max(0, l.EnergyLeft - left); l.FIdle = Math.Max(0, l.FIdle - left);
                if (crumb) { l.IdleThisFight = Math.Max(0, l.IdleThisFight - 1); Crumb(seat, -CrumbIdle); }
            }
            return true;
        }

        private void NewFight() { foreach (Ledger l in _led) { l.IdleThisFight = 0; l.VoicesThisFight = 0; l.LoucheThisFight = 0; l.PassedThisFight = 0; l.FightScore = 0; l.FDamage = l.FHelp = l.FHurt = l.FCards = l.FIdle = 0; } }

        private RegisterV BuildRegister(bool retouched)
        {
            var r = new RegisterV { known = true, night = _night, retouched = retouched };
            for (int i = 0; i < N; i++)
            {
                Ledger l = _led[i];
                r.rows.Add(new RegisterRowV { player = i, damage = l.Damage, help = l.Help, energyLeft = l.EnergyLeft, louche = l.Louche, hpLost = l.HpLost });
                r.crumbs += l.Crumbs;
            }
            // les miettes ne sont plus montrées aux joueurs (retour de Loïc du 8 décembre : « pas clair ») : le registre ne dit que des faits
            r.crumbs = 0; r.cleanest = -1;
            foreach (RegisterRowV row in r.rows)
                r.lines.Add(NameOf(row.player) + " : " + row.damage + " dégâts, " + row.help + " donnés aux autres, " + row.energyLeft + " énergie laissée"
                    + (row.louche > 0 ? ", " + row.louche + " carte" + (row.louche > 1 ? "s" : "") + " louche" + (row.louche > 1 ? "s" : "") : "") + ".");
            if (retouched) r.lines.Add("De l'encre fraîche : cette nuit, le possédé a retouché une fiche. Une des pistes est fausse.");
            return r;
        }

        // ================= Les épreuves =================

        private string _trial = "";
        private int _trialStage;
        private bool _trialThenVigil;
        private int[] _trialPick = new int[0];
        private readonly List<int> _roped = new List<int>();
        private int _questionStat, _questionAnswer;
        private readonly List<string> _trialBag = new List<string>();

        private static readonly string[] QuestionTexts =
        {
            "Qui a frappé les anges le plus fort depuis la dernière nuit au Carole ?",
            "Qui a le plus donné aux autres (armure, soins) ?",
            "Qui a laissé le plus d'énergie sur la table ?",
            "Qui a laissé le plus de PV aux anges ?"
        };

        private int StatOf(int stat, int seat)
        {
            Ledger l = _led[seat];
            return stat == 0 ? l.Damage : stat == 1 ? l.Help : stat == 2 ? l.EnergyLeft : l.HpLost;
        }

        /// Pour les tests et les captures : lance tout de suite cette épreuve (tronc, corde, question), suivie ou non de la Veillée et du tribunal.
        private bool _forceTribunal;

        public void ForceTrial(string id, bool thenVigil)
        {
            if (!Started || !CluesOn || Phase == FlowPhase.Over) return;
            _trialBag.Insert(0, id);
            _forceTribunal = thenVigil;
            StartTrial(thenVigil);
        }

        private void StartTrial(bool thenVigil)
        {
            _trialThenVigil = thenVigil;
            if (_trialBag.Count == 0) { _trialBag.AddRange(new[] { "tronc", "corde", "question", "sac", "sac" }); Rng.Shuffle(_trialBag); }
            _trial = _trialBag[0]; _trialBag.RemoveAt(0);
            if (_trial == "sac") { _trial = SacIds[_sacNext % SacIds.Length]; _sacNext++; }
            if (_trial == "question")
            {
                // une question dont la réponse existe : un seul joueur en tête
                List<int> ok = Enumerable.Range(0, QuestionTexts.Length).Where(s =>
                {
                    int max = Enumerable.Range(0, N).Max(i => StatOf(s, i));
                    return max > 0 && Enumerable.Range(0, N).Count(i => StatOf(s, i) == max) == 1;
                }).ToList();
                if (ok.Count == 0) _trial = "tronc";
                else
                {
                    _questionStat = ok[Rng.Next(ok.Count)];
                    _questionAnswer = Enumerable.Range(0, N).OrderByDescending(i => StatOf(_questionStat, i)).First();
                }
            }
            Phase = FlowPhase.Trial;
            _trialStage = 0;
            _trialPick = Enumerable.Repeat(-2, N).ToArray();
            _roped.Clear();
            Say("epreuve", TrialTitle() + ". " + TrialText(), 0, -1, "epreuve_" + _trial);
            Narrate("epreuve_" + _trial);
        }

        private static readonly string[] SacIds = { "garde_manger", "consigne", "etabli" };
        private int _sacNext;
        private readonly Dictionary<int, int[]> _sacTiles = new Dictionary<int, int[]>();
        private bool IsSac => Array.IndexOf(SacIds, _trial) >= 0;
        private bool TwoStage => _trial == "corde" || IsSac;

        private string TrialTitle()
        {
            switch (_trial)
            {
                case "tronc": return "Le Tronc";
                case "corde": return "La Corde";
                case "garde_manger": return "Le Garde-Manger";
                case "consigne": return "La Consigne";
                case "etabli": return "L'Établi";
                default: return "La Question de la Taupe";
            }
        }

        private string SacPlace() => _trial == "garde_manger" ? "Une porte de cave, deux serrures. Derrière, le garde-manger du Carole."
            : _trial == "consigne" ? "La consigne de l'hôtel. Des valises que personne n'est venu reprendre."
            : "Un établi sous une bâche, des outils qui ne sont à personne.";
        private string SacGood() => _trial == "garde_manger" ? SacGold + " pièces pour chacun"
            : _trial == "consigne" ? "une carte d'une autre classe pour chacun" : "une carte améliorée pour chacun";
        private string SacBad() => _trial == "garde_manger" ? "chacun reçoit un Membre fantôme (une carte inutile)"
            : "chacun reçoit un Stigmate (2 PV perdus s'il reste en main)";

        private string TrialText()
        {
            switch (_trial)
            {
                case "tronc":
                    return "Un tronc d'église. Chacun y glisse en secret de 0 à " + TroncMaxPains + " pains (" + TroncPainPrice
                        + " pièces le pain). À " + TroncGoal + " pains ou plus, chacun gagne " + TroncHeal
                        + " PV et le plus généreux reçoit un bon pour la Taupe. Sinon, tout est perdu et " + (EyesOn ? "un œil de Melchisédech se rouvre" : "la Dîme monte") + ". Chacun verra la patte de son voisin de gauche.";
                case "corde":
                    return _trialStage == 0
                        ? "Un puits, une corde, un sac au fond. Désignez deux volontaires : les deux plus nommés descendent."
                        : "Si les deux tiennent, chacun à la table gagne " + RopeGoldAll + " pièces et les deux reçoivent un bon. Si tu lâches, tu gagnes "
                          + RopeGoldThief + " pièces et vous perdez " + RopeHurt + " PV tous les deux. La table ne saura pas qui a lâché.";
                case "garde_manger": case "consigne": case "etabli":
                    return _trialStage == 0
                        ? SacPlace() + " Désignez deux envoyés. Chacun tire deux jetons en secret et en pose un. Avec le Pain, " + SacGood() + ". Avec la Cendre, " + SacBad() + ". On verra les jetons, pas qui a posé lequel."
                        : "Pose un de tes deux jetons. Avec le Pain, " + SacGood() + ". Avec la Cendre, " + SacBad() + ".";
                default:
                    return "La Taupe compte tout. « " + QuestionTexts[_questionStat] + " » Chacun écrit un nom en secret. Le bon nom rapporte un bon.";
            }
        }

        private int TroncGoal => Math.Max(2, N * 2 - 2);
        private int TroncMax(int seat) => Math.Min(TroncMaxPains, Run.Party[seat].Gold / TroncPainPrice);

        private bool TrialActs(int seat) => !TwoStage || _trialStage == 0 || _roped.Contains(seat);
        private bool TrialSeatReady(int seat) => seat >= _trialPick.Length || !TrialActs(seat) || _trialPick[seat] != -2;

        private void GiveBon(int seat) { if (seat >= 0 && seat < N) _bons[seat] = Math.Min(MaxBons, _bons[seat] + 1); }

        private bool TrialIntent(FlowIntent it)
        {
            int p = it.player;
            if (it.Kind != IntentKind.TrialAct || !TrialActs(p) || _trialPick[p] != -2) return false;
            switch (_trial)
            {
                case "tronc": if (it.a < 0 || it.a > TroncMax(p)) return false; break;
                case "corde": case "garde_manger": case "consigne": case "etabli": if (_trialStage == 0 ? (it.a < 0 || it.a >= N) : (it.a != 0 && it.a != 1)) return false; break;
                default: if (it.a < 0 || it.a >= N) return false; break;
            }
            _trialPick[p] = it.a;
            if (Enumerable.Range(0, N).Any(i => !TrialSeatReady(i))) return true;
            var lines = new List<string>();
            switch (_trial)
            {
                case "tronc": ResolveTronc(lines); break;
                case "corde":
                    if (_trialStage == 0) { RopeTwo(); return true; }
                    ResolveRope(lines);
                    break;
                case "garde_manger": case "consigne": case "etabli":
                    if (_trialStage == 0) { RopeTwo(); return true; }
                    ResolveSac(lines);
                    break;
                default: ResolveQuestion(lines); break;
            }
            string title = TrialTitle();
            _trial = "";
            Notice(title, lines);
            if (_trialThenVigil) StartVigil(); else BackToMap();
            return true;
        }

        private void ResolveTronc(List<string> lines)
        {
            int total = 0, top = 0;
            for (int i = 0; i < N; i++)
            {
                int g = _trialPick[i];
                Run.Party[i].Gold -= g * TroncPainPrice;
                total += g; top = Math.Max(top, g);
                if (g == 0) Crumb(i, CrumbStingy);
            }
            bool ok = total >= TroncGoal;
            lines.Add("Dans le tronc : " + total + " pain" + (total > 1 ? "s" : "") + " (il en fallait " + TroncGoal + ").");
            if (ok)
            {
                for (int i = 0; i < N; i++) Run.Party[i].Hp = Math.Min(Run.MaxHpOf(i), Run.Party[i].Hp + TroncHeal);
                List<int> best = Enumerable.Range(0, N).Where(i => _trialPick[i] == top).ToList();
                foreach (int i in best) GiveBon(i);
                lines.Add("Le pain est partagé : chacun récupère " + TroncHeal + " PV.");
                lines.Add((best.Count == 1 ? "Le plus généreux : " : "Les plus généreux : ") + string.Join(", ", best.Select(NameOf)) + ". Un bon pour la Taupe.");
            }
            else
            {
                TableSlip();
                lines.Add("Pas assez. Le tronc garde tout, et " + (EyesOn ? "un œil de Melchisédech se rouvre." : "la Dîme monte d'un cran."));
                Narrate("dime_monte");
            }
            lines.Add("Chacun a vu la patte de son voisin de gauche. À lui de dire ce qu'il a vu.");
            for (int i = 0; i < N; i++)
            {
                int w = (i + 1) % N;
                GiveFiche(i, new Fiche { Night = _night + 1, Kind = KindTemoin, A = w, Answer = _trialPick[w] });
            }
        }

        private void RopeTwo()
        {
            var tally = new int[N];
            for (int i = 0; i < N; i++) tally[_trialPick[i]]++;
            List<int> order = Enumerable.Range(0, N).OrderByDescending(i => tally[i] * 1000 + Rng.Next(1000)).ToList();
            _roped.Clear(); _roped.Add(order[0]); _roped.Add(order[1]);
            var named = new List<string>();
            for (int i = 0; i < N; i++) named.Add(NameOf(i) + " : " + NameOf(_trialPick[i]));
            Say("epreuve", "À patte levée. " + string.Join(", ", named) + ". " + NameOf(_roped[0]) + " et " + NameOf(_roped[1]) + (IsSac ? " y vont." : " descendent."), 0, -1, IsSac ? "envoyes" : "corde_descente");
            _sacTiles.Clear();
            if (IsSac)
                foreach (int s in _roped)
                {
                    _sacTiles[s] = new[] { Rng.Next(100) < SacAshPercent ? 0 : 1, Rng.Next(100) < SacAshPercent ? 0 : 1 };
                    Say("epreuve", "Dans le sac, tu tires : " + TileName(_sacTiles[s][0]) + " et " + TileName(_sacTiles[s][1]) + ".", 1, s, "sac_tirage");
                }
            _trialStage = 1;
            _trialPick = Enumerable.Repeat(-2, N).ToArray();
        }

        private void ResolveRope(List<string> lines)
        {
            int a = _roped[0], b = _roped[1];
            bool da = _trialPick[a] == 1, db = _trialPick[b] == 1;
            lines.Add(NameOf(a) + " et " + NameOf(b) + " sont descendus.");
            if (!da && !db)
            {
                foreach (HeroLoadout l in Run.Party) l.Gold += RopeGoldAll;
                GiveBon(a); GiveBon(b);
                lines.Add("La corde a tenu. Le sac remonte : " + RopeGoldAll + " pièces pour chacun, et un bon pour chacun des deux.");
            }
            else
            {
                foreach (int s in _roped) Run.Party[s].Hp = Math.Max(1, Run.Party[s].Hp - RopeHurt);
                if (da) Crumb(a, CrumbRopeDropped);
                if (db) Crumb(b, CrumbRopeDropped);
                if (da && db)
                {
                    TableSlip();
                    lines.Add("Les deux ont lâché. Le sac est resté au fond, et " + (EyesOn ? "un œil de Melchisédech se rouvre." : "la Dîme monte d'un cran."));
                }
                else
                {
                    Run.Party[da ? a : b].Gold += RopeGoldThief;
                    lines.Add("La corde a lâché d'un côté : pas de sac pour la table, et les pattes brûlées pour les deux (" + RopeHurt + " PV).");
                    lines.Add("Chacun des deux sait ce qu'il a fait. À eux de le dire.");
                }
            }
            Say("epreuve", da ? "Tu as lâché." + (db ? "" : " Le sac est à toi : " + RopeGoldThief + " pièces.") : db ? "Tu as tenu. L'autre a lâché." : "Tu as tenu. L'autre aussi.", 1, a, "corde_secret");
            Say("epreuve", db ? "Tu as lâché." + (da ? "" : " Le sac est à toi : " + RopeGoldThief + " pièces.") : da ? "Tu as tenu. L'autre a lâché." : "Tu as tenu. L'autre aussi.", 1, b, "corde_secret");
        }

        private static string TileName(int t) => t == 1 ? "un Pain" : "une Cendre";

        /// Les deux envoyés ont posé chacun un jeton. Chaque Pain aide toute la table, chaque Cendre la charge. La table voit les jetons, pas les mains.
        private void ResolveSac(List<string> lines)
        {
            int pains = 0, ashes = 0;
            foreach (int s in _roped)
            {
                int[] hand = _sacTiles[s];
                int played = hand[_trialPick[s]];
                if (played == 1) pains++;
                else { ashes++; if (hand[0] == 1 || hand[1] == 1) Crumb(s, CrumbAshChosen); }   // une Cendre forcée ne laisse pas de miette
            }
            lines.Add(NameOf(_roped[0]) + " et " + NameOf(_roped[1]) + " y sont allés.");
            lines.Add("Sur la table : " + (pains == 2 ? "deux Pains." : ashes == 2 ? "deux Cendres." : "un Pain et une Cendre."));
            for (int k = 0; k < pains; k++)
                for (int i = 0; i < N; i++)
                {
                    if (_trial == "garde_manger") Run.Party[i].Gold += SacGold;
                    else if (_trial == "consigne") { ArcanaCard c = OtherClassCard(i); if (c != null) Run.Take(i, c); }
                    else UpgradeOne(i);
                }
            string curse = _trial == "garde_manger" ? "parasite" : "stigmate";
            for (int k = 0; k < ashes; k++)
                foreach (HeroLoadout l in Run.Party) l.Deck.Add(new CardInst { Def = Cat.Cards[curse] });
            if (pains > 0) lines.Add((pains == 2 ? "Deux fois : " : "") + SacGood() + ".");
            if (ashes > 0) lines.Add((ashes == 2 ? "Deux fois : " : "") + SacBad() + ".");
            lines.Add(ashes == 0 ? "Personne n'a rien à expliquer." : ashes == 2 ? "Deux Cendres. Ou deux mauvais tirages."
                : "L'un des deux a posé la Cendre. Il n'avait peut-être que ça.");
        }

        private ArcanaCard OtherClassCard(int seat)
        {
            string mine = Run.Party[seat].ClassId;
            List<ArcanaCard> pool = Cat.Classes.Values.Where(c => c.Id != mine).SelectMany(c => Run.LootOf(c)).Select(id => Cat.Cards[id])
                .Where(d => !d.Louche && (d.Rarity == Rarity.Commune || d.Rarity == Rarity.PeuCommune || d.Rarity == Rarity.Rare)).ToList();
            return pool.Count == 0 ? null : pool[Rng.Next(pool.Count)];
        }

        private void UpgradeOne(int seat)
        {
            List<CardInst> pool = Run.Party[seat].Deck.Where(c => !c.Up && c.Def.Kind != CardKind.Malediction).ToList();
            if (pool.Count > 0) pool[Rng.Next(pool.Count)].Up = true;
        }

        private void ResolveQuestion(List<string> lines)
        {
            List<int> right = Enumerable.Range(0, N).Where(i => _trialPick[i] == _questionAnswer).ToList();
            foreach (int i in right) GiveBon(i);
            lines.Add("« " + QuestionTexts[_questionStat] + " » La Taupe répond : " + NameOf(_questionAnswer) + ".");
            lines.Add(string.Join(", ", Enumerable.Range(0, N).OrderByDescending(i => StatOf(_questionStat, i)).Select(i => NameOf(i) + " " + StatOf(_questionStat, i))) + ".");
            lines.Add(right.Count == 0 ? "Personne n'avait regardé. Pas de bon."
                : (right.Count == 1 ? "Un seul avait regardé : " : "Ils avaient regardé : ") + string.Join(", ", right.Select(NameOf)) + ". Un bon pour la Taupe.");
        }

        // ================= La Veillée =================

        private bool[] _vigilReady = new bool[0];
        private List<Ask>[] _asks = new List<Ask>[0];
        private readonly List<Ask> _tricks = new List<Ask>();

        private void StartVigil()
        {
            Phase = FlowPhase.Vigil;
            _vigilReady = new bool[N];
            _asks = Enumerable.Range(0, N).Select(_ => new List<Ask>()).ToArray();
            _tricks.Clear();
            Say("veillee", "La Veillée. La Taupe est à son comptoir : chacun lui demande une piste de plus sur un combat, et un Flair par bon.", 0, -1, "veillee");
            Narrate("veillee");
        }

        private int FlairsAsked(int p) => _asks[p].Count(a => a.Kind == KindFlair);
        private int TricksAllowed(int p) => p == Run.Possessed ? Math.Max(0, 1 + _bons[p] - FlairsAsked(p)) : 0;
        private int FlairsLeft(int p) => Math.Max(0, _bons[p] - FlairsAsked(p) - (p == Run.Possessed ? Math.Max(0, _tricks.Count - 1) : 0));

        private bool VigilIntent(FlowIntent it)
        {
            int p = it.player;
            if (_vigilReady[p]) { if (it.Kind != IntentKind.VigilReady || it.a != 0) return false; _vigilReady[p] = false; return true; }   // « je me réveille »
            switch (it.Kind)
            {
                case IntentKind.VigilAsk:
                    {
                        if (it.a == KindPesee)
                        {
                            // la question gratuite : une piste de plus sur le combat n° b (les miettes et la Pesée ont disparu le 8 décembre)
                            if (_asks[p].Count(a => a.Kind == KindPesee) >= FreePesees || !_fightLogs.Any(f => f.Number == it.b)) return false;
                            _asks[p].Add(new Ask { Kind = KindPesee, A = it.b, B = -1 });
                            return true;
                        }
                        if (it.b < 0 || it.b >= N || it.c < 0 || it.c >= N || it.b == it.c) return false;
                        if (it.a == KindFlair)
                        {
                            if (FlairsLeft(p) <= 0) return false;
                            if (N > 3 && (it.b == p || it.c == p)) return false;
                        }
                        else return false;
                        _asks[p].Add(new Ask { Kind = it.a, A = it.b, B = it.c });
                        return true;
                    }
                case IntentKind.VigilTrick:
                    {
                        if (p != Run.Possessed || _tricks.Count >= TricksAllowed(p)) return false;
                        // un seul tour depuis le 8 décembre : retoucher les fiches d'un joueur (semer et s'essuyer ont disparu avec les miettes)
                        if (it.a != TrickRetouch || it.b < 0 || it.b >= N || it.b == p) return false;
                        _tricks.Add(new Ask { Kind = it.a, A = it.b });
                        return true;
                    }
                case IntentKind.VigilReady:
                    if (it.a == 0) return false;
                    _vigilReady[p] = true;
                    if (_vigilReady.All(r => r)) ResolveVigil();
                    return true;
            }
            return false;
        }

        private void ResolveVigil()
        {
            _night++;
            int poss = Run.Possessed;
            var retouched = new HashSet<int>();
            foreach (Ask t in _tricks)
            {
                retouched.Add(t.A);
            }
            if (poss >= 0) _bons[poss] = Math.Max(0, _bons[poss] - Math.Max(0, _tricks.Count - 1));
            bool ink = false;
            for (int p = 0; p < N; p++)
            {
                foreach (Ask a in _asks[p])
                {
                    var f = new Fiche { Night = _night, Kind = a.Kind, A = a.A, B = a.B, Nightly = true };
                    bool lie = retouched.Contains(p);
                    if (a.Kind == KindPesee)
                    {
                        Fiche extra = NightPiste(p, a.A, lie, out bool lied);
                        ink |= lied;
                        if (extra != null) GiveFiche(p, extra);
                        else Say("fiche", "La Taupe n'a rien de plus à dire sur ce combat.", 1, p, "fiche_rien");
                        continue;
                    }
                    if (a.Kind == KindFlair)
                    {
                        _bons[p] = Math.Max(0, _bons[p] - 1);
                        bool yes = a.A == poss || a.B == poss;
                        f.Answer = (yes != lie) ? 1 : 0;
                    }
                    else
                    {
                        int ca = _led[a.A].Crumbs, cb = _led[a.B].Crumbs;
                        f.Answer = ca > cb ? 0 : cb > ca ? 1 : 2;
                        if (lie) f.Answer = f.Answer == 0 ? 1 : f.Answer == 1 ? 0 : Rng.Next(2);
                    }
                    ink |= lie;
                    GiveFiche(p, f);
                }
            }
            // les fiches de Témoin gagnées au Tronc pendant le chapitre portaient déjà le numéro de cette nuit
            _register = BuildRegister(ink);
            Notice("Le registre de la Taupe", _register.lines);
            // les miettes se comptent nuit par nuit ; les fiches, elles, s'accumulent jusqu'au tribunal et servent ensuite aux votes du chemin
            bool forced = _forceTribunal; _forceTribunal = false;
            if (forced || TribunalNow()) StartTribunal();
            else { ResetLedger(); AfterHotel(); }
        }

        private static string Plural(int n, string word) => n + " " + word + (n > 1 ? "s" : "");

        private string FicheTitle(int kind) => kind == KindPesee ? "La Pesée" : kind == KindFlair ? "Le Flair" : kind == KindPiste ? "La Piste" : "Le Témoin";

        private string FicheText(int kind, int a, int b, int answer)
        {
            switch (kind)
            {
                case KindPiste: return PisteText(a, b, answer);
                case KindPesee:
                    return answer == 2 ? "Entre " + NameOf(a) + " et " + NameOf(b) + " : autant de miettes chez l'un que chez l'autre."
                        : "Entre " + NameOf(a) + " et " + NameOf(b) + " : c'est " + NameOf(answer == 0 ? a : b) + " qui a laissé le plus de miettes.";
                case KindFlair:
                    return answer == 1 ? NameOf(a) + " ou " + NameOf(b) + " : l'un des deux sent le pain." : "Ni " + NameOf(a) + " ni " + NameOf(b) + " ne sent le pain.";
                default:
                    return "Au Tronc, " + NameOf(a) + " a glissé " + (answer == 0 ? "sa patte vide" : Plural(answer, "pain")) + ".";
            }
        }

        private void GiveFiche(int seat, Fiche f)
        {
            _carnet[seat].Add(f);
            string origin = f.From >= 0 ? NameOf(f.From) + " te montre une fiche. " : f.Slipped ? "Un billet glissé sous ta porte, sans signature. " : "";
            // privé ; vfx « montree » (un joueur la montre, même une fiche qui venait de sous sa porte) ou « billet » (glissée sous la porte), card = le titre seul : l'écran en fait un billet bien visible
            _events.Add(new FlowEvent { kind = "fiche", text = origin + FicheTitle(f.Kind) + ". " + FicheText(f.Kind, f.A, f.B, f.Answer), vis = 1, forPlayer = seat,
                key = "fiche_" + (f.Kind == KindPesee ? "pesee" : f.Kind == KindFlair ? "flair" : f.Kind == KindPiste ? "piste" : "temoin"),
                target = seat, vfx = f.From >= 0 ? "montree" : f.Slipped ? "billet" : "", card = FicheTitle(f.Kind) });
        }

        private FicheV FicheOf(Fiche f, int index) => new FicheV
        {
            index = index, night = f.Night, kind = f.Kind, a = f.A, b = f.B, answer = f.Answer, title = FicheTitle(f.Kind), text = FicheText(f.Kind, f.A, f.B, f.Answer),
            // une piste ne dit pas qui elle écarte : le joueur le retrouve dans le procès-verbal (le Flair, lui, nomme déjà les joueurs)
            cleared = f.Kind == KindFlair ? ClearedBy(f) : new List<int>(), nightly = f.Nightly, slipped = f.Slipped, from = f.From
        };

        // ================= Les dépositions =================

        private int _tribStage = 1;
        private Fiche[] _depo = new Fiche[0];
        private static readonly Fiche Nothing = new Fiche { Kind = -1 };

        private void OpenDepositions()
        {
            _tribStage = CluesOn ? 0 : 1;
            _depo = new Fiche[N];
        }

        private bool Depose(int p, FlowIntent it)
        {
            if (_depo[p] != null) return false;
            Fiche f;
            if (it.a == -1) f = Nothing;
            else if (it.a >= 0)
            {
                if (it.a >= _carnet[p].Count) return false;
                f = _carnet[p][it.a];
                // c = 1 : le possédé dépose la version piégée de sa fiche (rien ne la distingue d'une vraie)
                if (it.c == ShareTrapped) { f = TrapOf(f, p); if (f == null) return false; TrapsShown++; }
            }
            else if (it.a == -2)
            {
                int[] q = it.pts;
                if (q == null || q.Length < 4) return false;
                int kind = q[0], a = q[1], b = q[2], ans = q[3];
                if (kind == KindPiste)
                {
                    // une piste écrite doit coller au procès-verbal affiché (pts = { 3, mesure, forme, n° du combat }) ; vraie ou non, personne ne peut le vérifier
                    if (PisteCleared(_fightLogs.FirstOrDefault(x => x.Number == ans), a, b) == null) return false;
                }
                else if (a < 0 || a >= N) return false;
                else if (kind == KindTemoin)
                {
                    // on ne témoigne que de son voisin de gauche, et seulement s'il y a eu un Tronc
                    if (!_carnet[p].Any(x => x.Kind == KindTemoin && x.A == a) || ans < 0 || ans > TroncMaxPains) return false;
                    b = -1;
                }
                else
                {
                    if (b < 0 || b >= N || a == b) return false;
                    if (kind == KindPesee) { if (ans < 0 || ans > 2) return false; }
                    else if (kind == KindFlair) { if (ans < 0 || ans > 1 || (N > 3 && (a == p || b == p))) return false; }
                    else return false;
                }
                f = new Fiche { Night = _night, Kind = kind, A = a, B = b, Answer = ans };
            }
            else return false;
            _depo[p] = f;
            if (_depo.Any(d => d == null)) return true;
            _tribStage = 1;
            var lines = new List<string>();
            for (int i = 0; i < N; i++)
                lines.Add(NameOf(i) + " dépose : " + (_depo[i].Kind < 0 ? "rien à déclarer." : FicheTitle(_depo[i].Kind) + ". " + FicheText(_depo[i].Kind, _depo[i].A, _depo[i].B, _depo[i].Answer)));
            foreach (string s in lines) Say("deposition", s);
            Narrate("depositions");
            return true;
        }

        /// Après le verdict : les miettes repartent de zéro. Si le possédé est délivré, les vieilles fiches parlaient de lui : elles ne valent plus rien.
        private void AfterVerdict(TribunalResult r, List<string> lines)
        {
            if (!CluesOn && _led.Length == 0) return;
            ResetLedger();
            if (r.Convicted && r.WasPossessed)
            {
                bool any = _carnet.Any(c => c.Count > 0);
                foreach (List<Fiche> c in _carnet) c.Clear();
                ClearPins(); _publicPistes.Clear(); _plantQueue.Clear();
                if (any) lines.Add("Les fiches de la Taupe parlaient de lui. Elles ne valent plus rien : on les brûle.");
            }
            _tribStage = 1;
        }

        private void ResetLedger()
        {
            foreach (Ledger l in _led) { l.Damage = l.Help = l.EnergyLeft = l.Louche = l.HpLost = l.Crumbs = l.IdleThisFight = l.VoicesThisFight = l.LoucheThisFight = l.PassedThisFight = l.FightScore = 0; }
        }

        // ================= Ce que chacun en voit =================

        private void FillClues(FlowView v, int seat)
        {
            v.clues = CluesOn;
            v.night = _night;
            if (_carnet.Length <= seat) return;
            for (int i = 0; i < _carnet[seat].Count; i++)
            {
                FicheV fv = FicheOf(_carnet[seat][i], i);
                // la fiche piégée : le possédé lit d'avance ce que dira la version qui ment (ArcanaGame.Inquiry.cs, TrapOf)
                Fiche trap = TrapOf(_carnet[seat][i], seat);
                if (trap != null) { fv.trap = FicheText(trap.Kind, trap.A, trap.B, trap.Answer); fv.trapFight = trap.Answer; }
                fv.shownTo.AddRange(_carnet[seat][i].ShownTo); fv.trapShownTo.AddRange(_carnet[seat][i].TrapTo);
                v.fiches.Add(fv);
            }
            v.register = _register;
            if (CluesOn) FillInquiry(v, seat);
            if (Phase == FlowPhase.Trial) FillTrial(v, seat);
            if (Phase == FlowPhase.Vigil)
            {
                VigilV g = v.vigil;
                g.ready = _vigilReady[seat];
                g.peseesLeft = _fightLogs.Count == 0 ? 0 : FreePesees - _asks[seat].Count(a => a.Kind == KindPesee);
                g.flairsLeft = FlairsLeft(seat);
                g.flairSelf = N <= 3;
                foreach (Ask a in _asks[seat]) g.asks.Add(new AskV { kind = a.Kind, a = a.A, b = a.B });
                if (seat == Run.Possessed)
                {
                    g.tricksLeft = Math.Max(0, TricksAllowed(seat) - _tricks.Count);
                    g.tricks.Add(new OptionV { index = TrickRetouch, label = "Retoucher", text = "Choisis un joueur : cette nuit, ses fiches mentiront pour t'écarter. La table saura qu'une fiche est retouchée, pas laquelle." });
                    foreach (Ask t in _tricks) g.myTricks.Add(new AskV { kind = t.Kind, a = t.A });
                }
            }
            if (Phase == FlowPhase.Tribunal)
            {
                v.tribunal.stage = _tribStage;
                v.tribunal.deposed = _depo.Length > seat && _depo[seat] != null;
                if (_tribStage == 0) v.tribunal.votedCount = _depo.Count(d => d != null);
                else if (_depo.Length == N && _depo.All(d => d != null))
                    for (int i = 0; i < N; i++)
                        v.tribunal.depositions.Add(new DepositionV { player = i, nothing = _depo[i].Kind < 0, fiche = _depo[i].Kind < 0 ? new FicheV() : FicheOf(_depo[i], -1) });
            }
        }

        private void FillTrial(FlowView v, int seat)
        {
            TrialV t = v.trial;
            t.id = _trial; t.title = TrialTitle(); t.text = TrialText(); t.stage = _trialStage;
            t.iAct = TrialActs(seat); t.myPick = _trialPick[seat];
            t.votedCount = Enumerable.Range(0, N).Count(i => TrialActs(i) && _trialPick[i] != -2);
            t.roped.AddRange(_roped);
            if (_trial == "tronc")
            {
                t.maxPick = TroncMax(seat); t.witnessOf = (seat + 1) % N;
                for (int i = 0; i <= TroncMaxPains; i++)
                    t.options.Add(new OptionV { index = i, label = i == 0 ? "Rien" : Plural(i, "pain"), text = i == 0 ? "" : i * TroncPainPrice + " pièces", allowed = i <= t.maxPick });
            }
            else if (IsSac && _trialStage == 1)
            {
                if (_sacTiles.TryGetValue(seat, out int[] hand))
                {
                    t.tiles.AddRange(hand);
                    for (int i = 0; i < 2; i++)
                        t.options.Add(new OptionV { index = i, label = hand[i] == 1 ? "Pain" : "Cendre", text = hand[i] == 1 ? SacGood() + "." : SacBad() + "." });
                }
            }
            else if (_trial == "corde" && _trialStage == 1)
            {
                t.options.Add(new OptionV { index = 0, label = "Tenir", text = "Si l'autre tient aussi, le sac remonte pour toute la table.", allowed = t.iAct });
                t.options.Add(new OptionV { index = 1, label = "Lâcher", text = "Le sac est pour toi seul. La corde brûle les deux.", allowed = t.iAct });
            }
            else
                for (int i = 0; i < N; i++) t.options.Add(new OptionV { index = i, label = Run.Party[i].Name, text = Run.Party[i].ClassId });
        }
    }
}
