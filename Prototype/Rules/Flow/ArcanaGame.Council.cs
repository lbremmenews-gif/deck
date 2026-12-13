using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules.Arcana;

namespace Deck.Rules.Flow
{
    // LE CONSEIL (demande de Loïc du 8 décembre : « une autre phase de jeu à la fin de chaque chapitre où les joueurs peuvent voter
    // et discuter de qui est le plus suspect, qui a le plus aidé l'équipe, qui a le plus frappé les monstres… voter à qui donner des
    // cartes spéciales qui n'appartiennent à aucune des 4 classes… élire un chef de groupe qui peut voler des cartes d'un deck pour
    // les donner à un autre »).
    //
    // Il se tient après chaque gardien vaincu, avant le Carole Hotel, vocal ouvert. Cinq temps, toujours les mêmes :
    //   0. LE BILAN. Ce que chacun a fait pendant le chapitre (dégâts, aide, PV perdus, énergie gaspillée) et trois titres :
    //      la Main lourde et la Bonne Âme touchent des pièces ; le Tire-au-flanc ne peut pas être élu Chef.
    //   1. LE CHEF. Chacun vote pour un AUTRE joueur, à patte levée. Le Chef le reste jusqu'au prochain Conseil :
    //      il tranche les égalités de tous les votes à patte levée, et il a droit à une Réquisition.
    //   2. LES ATOUTS. Deux cartes sans classe sur la table. Pour chacune, chacun vote pour un AUTRE joueur.
    //      Le possédé peut en piéger une (1 Dîme) : personne d'autre ne le sait.
    //   3. LA RÉQUISITION. Tous les decks sont ouverts. Le Chef peut prendre une carte à un joueur et la donner à un autre. Jamais pour lui.
    //   4. LE SOUPÇON. Chacun pose son épingle. Le plus épinglé (deux épingles au moins) passe sous surveillance : jusqu'au prochain Conseil,
    //      toute la table voit sa main. Si ce n'est pas le possédé, le possédé touche 1 Dîme en secret.
    //
    // Ce qui rend ces votes sérieux : au combat final, le possédé ne joue plus son héros. Toute carte laissée dans son deck est perdue pour la table.
    public sealed partial class ArcanaGame
    {
        public const int StageBilan = 0, StageChef = 1, StageAtouts = 2, StageRequisition = 3, StageSoupcon = 4;
        /// Énergie laissée sur la table pendant le chapitre à partir de laquelle le titre de Tire-au-flanc se donne.
        public const int SlackerEnergy = 3;
        private const int MinutesKept = 8;
        /// Il faut au moins ce nombre d'épingles sur le même joueur pour le mettre sous surveillance.
        public const int PinsToWatch = 2;

        /// Le Chef élu au dernier Conseil (-1 : personne).
        public int Chief { get; private set; } = -1;
        /// Le joueur sous surveillance jusqu'au prochain Conseil (-1 : personne).
        public int Watched { get; private set; } = -1;
        /// Nombre de Conseils tenus depuis le début de la partie.
        public int Councils { get; private set; }

        private bool CouncilOn => Opt.Council && N >= 3;

        // ce que chacun a fait pendant le chapitre
        private int[] _cDamage = new int[0], _cHelp = new int[0], _cHurt = new int[0], _cIdle = new int[0], _cCards = new int[0];
        private readonly List<NoticeV> _minutes = new List<NoticeV>();
        // le Conseil en cours
        private int _cStage;
        private int[] _cBallot = new int[0];
        private readonly List<AwardV> _cTitles = new List<AwardV>();
        private int _slacker = -1;
        private readonly List<CardInst> _cAtouts = new List<CardInst>();
        private readonly List<int> _cAtoutTo = new List<int>();
        private int _cAtout;
        private int _cTrap = -1;
        private bool _cTrapPaid;
        private readonly List<string> _cLines = new List<string>();
        private List<string> _atoutPool;
        private Rng _councilRng = new Rng(5);

        private void InitCouncil()
        {
            _councilRng = new Rng(_seed * 0x9E3779B97F4A7C15UL + 31);
            _atoutPool = new List<string>(Cat.Atouts);
            _councilRng.Shuffle(_atoutPool);
            ResetChapterTally();
        }

        private void ResetChapterTally()
        {
            _cDamage = new int[N]; _cHelp = new int[N]; _cHurt = new int[N]; _cIdle = new int[N]; _cCards = new int[N];
            _minutes.Clear();
        }

        private void Tally(int[] into, int seat, int n) { if (!Apart && seat >= 0 && seat < into.Length && n > 0) into[seat] += n; }

        /// Pour les tests et les captures : ouvre un Conseil tout de suite, avec le chapitre tel qu'il est.
        public void ForceCouncil() { if (Started && Phase != FlowPhase.Over) StartCouncil(); }
        /// Pour les tests : les Atouts posés sur la table de ce Conseil, et celui que le possédé a piégé.
        public IReadOnlyList<CardInst> CouncilAtouts => _cAtouts;

        // ================= Le déroulé =================

        /// Le gardien du chapitre est tombé, les souvenirs et le trésor sont pris : le Conseil, puis le Carole Hotel.
        private void AfterGuardian()
        {
            if (CouncilOn) { StartCouncil(); return; }
            // la grande carte sans Conseil : on remonte sur la carte (l'étage suivant), sans hôtel d'entre deux chapitres.
            // « Finis ton assiette » : le Conseil n'existe plus, ses Atouts se trouvent derrière la Porte.
            if (GridOn) { if (PlateOn) DoorAtouts(); BackToMap(); return; }
            StartHotel(true);
        }

        private void StartCouncil()
        {
            Phase = FlowPhase.Council;
            Combat = null;
            Councils++;
            _cStage = StageBilan;
            _cBallot = Enumerable.Repeat(-2, N).ToArray();
            _cLines.Clear(); _cAtouts.Clear(); _cAtoutTo.Clear(); _cAtout = 0; _cTrap = -1; _cTrapPaid = false;
            if (_atoutPool == null) InitCouncil();
            int want = Math.Min(Cat.Balance.AtoutsPerCouncil, N - 1);
            for (int i = 0; i < want && _atoutPool.Count > 0; i++)
            {
                string id = _atoutPool[_atoutPool.Count - 1];
                _atoutPool.RemoveAt(_atoutPool.Count - 1);
                _cAtouts.Add(new CardInst { Def = Cat.Cards[id] });
                _cAtoutTo.Add(-1);
            }
            Titles();
            Say("conseil", GridOn ? "Le Conseil. Le gardien est tombé : on s'assoit dessus, et on règle les comptes de la route." : "Le Conseil. Le gardien est tombé : on s'assoit dessus, et on règle les comptes du chapitre.", 0, -1, "conseil");
            Narrate("conseil");
        }

        private static int Top(int[] v, int min)
        {
            int best = -1;
            for (int i = 0; i < v.Length; i++) if (best < 0 || v[i] > v[best]) best = i;
            if (best < 0 || v[best] < min) return -1;
            return v.Count(x => x == v[best]) == 1 ? best : -1;
        }

        /// Les trois titres du Bilan. Une égalité en tête : personne ne le reçoit.
        private void Titles()
        {
            _cTitles.Clear();
            int gold = Cat.Balance.TitleGold;
            int heavy = Top(_cDamage, 1), kind = Top(_cHelp, 1);
            _slacker = Top(_cIdle, SlackerEnergy);
            _cTitles.Add(new AwardV { key = "main_lourde", title = "LA MAIN LOURDE", player = heavy, amount = heavy >= 0 ? _cDamage[heavy] : 0,
                text = heavy >= 0 ? NameOf(heavy) + " : " + _cDamage[heavy] + " dégâts " + (GridOn ? "depuis le dernier Conseil" : "dans le chapitre") + ". Il touche " + gold + " pièces." : "Personne ne se détache." });
            _cTitles.Add(new AwardV { key = "bonne_ame", title = "LA BONNE ÂME", player = kind, amount = kind >= 0 ? _cHelp[kind] : 0,
                text = kind >= 0 ? NameOf(kind) + " : " + _cHelp[kind] + " d'Armure et de soins donnés aux autres. Il touche " + gold + " pièces." : "Personne ne se détache." });
            _cTitles.Add(new AwardV { key = "tire_au_flanc", title = "LE TIRE-AU-FLANC", player = _slacker, amount = _slacker >= 0 ? _cIdle[_slacker] : 0,
                text = _slacker >= 0 ? NameOf(_slacker) + " : " + _cIdle[_slacker] + " énergie laissée sur la table. Il ne peut pas être élu Chef à ce Conseil." : "Personne n'a traîné." });
            if (heavy >= 0) Run.Party[heavy].Gold += gold;
            if (kind >= 0) Run.Party[kind].Gold += gold;
            foreach (AwardV a in _cTitles) if (a.player >= 0) _cLines.Add(a.title[0] + a.title.Substring(1).ToLowerInvariant() + " : " + NameOf(a.player) + ".");
        }

        private bool CouncilActs(int seat)
        {
            if (_cStage == StageRequisition) return seat == Chief;
            return true;
        }

        private bool CouncilSeatReady(int seat) => seat >= _cBallot.Length || !CouncilActs(seat) || _cBallot[seat] != -2;

        /// Qui ce siège peut choisir à cette étape.
        private bool CouncilAllowed(int seat, int target)
        {
            if (target < 0 || target >= N) return false;
            switch (_cStage)
            {
                case StageChef: return target != seat && target != _slacker;
                case StageAtouts: return target != seat && !_cAtoutTo.Contains(target);
                case StageSoupcon: return target != seat;
                default: return false;
            }
        }

        /// Le plus de voix l'emporte. Égalité : le vote de « breaker » s'il porte sur un ex æquo, sinon le sort.
        private int Elect(int[] ballots, int breaker, out bool tie, out bool broken)
        {
            var tally = new int[N];
            foreach (int b in ballots) if (b >= 0 && b < N) tally[b]++;
            int max = tally.Max();
            List<int> best = Enumerable.Range(0, N).Where(i => tally[i] == max).ToList();
            tie = best.Count > 1; broken = false;
            if (max == 0) return -1;
            if (!tie) return best[0];
            if (breaker >= 0 && breaker < ballots.Length && best.Contains(ballots[breaker])) { broken = true; return ballots[breaker]; }
            return best[_councilRng.Next(best.Count)];
        }

        private string Ballots(int[] ballots) =>
            string.Join(", ", Enumerable.Range(0, N).Select(i => NameOf(i) + " pour " + (ballots[i] >= 0 ? NameOf(ballots[i]) : "personne"))) + ".";

        private void NextStage(int stage)
        {
            _cStage = stage;
            _cBallot = Enumerable.Repeat(-2, N).ToArray();
        }

        private bool CouncilIntent(FlowIntent it)
        {
            int p = it.player;
            if (it.Kind == IntentKind.CouncilTrap) return Trap(p, it.a);
            if (it.Kind != IntentKind.Council || !CouncilActs(p)) return false;
            switch (_cStage)
            {
                case StageBilan:
                    if (_cBallot[p] != -2) return false;
                    _cBallot[p] = 0;
                    if (_cBallot.All(b => b != -2))
                    {
                        NextStage(StageChef);
                        Say("conseil", "Qui commande jusqu'au prochain Conseil ? Chacun vote pour un autre que lui.", 0, -1, "conseil_chef");
                    }
                    return true;

                case StageChef:
                    {
                        if (!CouncilAllowed(p, it.a)) return false;
                        _cBallot[p] = it.a;
                        if (_cBallot.Any(b => b == -2)) return true;
                        int chief = Elect(_cBallot, Chief, out bool tie, out bool broken);
                        _cLines.Add("Le Chef : " + Ballots(_cBallot));
                        if (tie) _cLines.Add(broken ? "Égalité. Le Chef sortant tranche." : "Égalité. Le sort décide.");
                        Chief = chief;
                        _cLines.Add(NameOf(Chief) + " est élu Chef jusqu'au prochain Conseil : il tranche les égalités, et il a droit à une Réquisition.");
                        Say("conseil", NameOf(Chief) + " est élu Chef.", 0, -1, "conseil_chef_elu");
                        if (_cAtouts.Count > 0) { NextStage(StageAtouts); _cAtout = 0; Say("conseil", "Un Atout sur la table : « " + _cAtouts[0].Def.Name + " ». À qui le donner ?", 0, -1, "conseil_atout"); }
                        else OpenRequisition();
                        return true;
                    }

                case StageAtouts:
                    {
                        if (!CouncilAllowed(p, it.a)) return false;
                        _cBallot[p] = it.a;
                        if (_cBallot.Any(b => b == -2)) return true;
                        int to = Elect(_cBallot, Chief, out bool tie, out bool broken);
                        CardInst card = _cAtouts[_cAtout];
                        _cLines.Add("« " + card.Def.Name + " » : " + Ballots(_cBallot));
                        if (tie) _cLines.Add(broken ? "Égalité. Le Chef tranche." : "Égalité. Le sort décide.");
                        _cAtoutTo[_cAtout] = to;
                        card.Trapped = _cTrap == _cAtout;
                        Run.Party[to].Deck.Add(card);
                        _cLines.Add(NameOf(to) + " reçoit l'Atout « " + card.Def.Name + " ». " + ArcanaText.Describe(_describer, null, card));
                        Say("conseil", NameOf(to) + " reçoit « " + card.Def.Name + " ».", 0, -1, "conseil_atout_donne");
                        _cAtout++;
                        if (_cAtout < _cAtouts.Count) { NextStage(StageAtouts); Say("conseil", "Un autre Atout : « " + _cAtouts[_cAtout].Def.Name + " ». À qui le donner ?", 0, -1, "conseil_atout"); }
                        else OpenRequisition();
                        return true;
                    }

                case StageRequisition:
                    {
                        if (_cBallot[p] != -2) return false;
                        if (it.a >= 0)
                        {
                            if (!CanRequisition(it.a, it.b, it.c)) return false;
                            CardInst card = Run.Party[it.a].Deck[it.b];
                            Run.Party[it.a].Deck.RemoveAt(it.b);
                            Run.Party[it.c].Deck.Add(card);
                            _cLines.Add("Réquisition : " + NameOf(Chief) + " prend « " + card.Label + " » à " + NameOf(it.a) + " et la donne à " + NameOf(it.c) + ".");
                            Say("conseil", NameOf(Chief) + " réquisitionne « " + card.Label + " » : de " + NameOf(it.a) + " à " + NameOf(it.c) + ".", 0, -1, "conseil_requisition");
                        }
                        else
                        {
                            _cLines.Add("Réquisition : " + NameOf(Chief) + " ne prend rien.");
                            Say("conseil", NameOf(Chief) + " ne réquisitionne rien.", 0, -1, "conseil_requisition_rien");
                        }
                        NextStage(StageSoupcon);
                        Say("conseil", GridOn ? "Avant de se lever : chacun pose son épingle. Le plus épinglé restera sous surveillance jusqu'au prochain Conseil." : "Avant de se lever : chacun pose son épingle. Le plus épinglé passera le prochain chapitre sous surveillance.", 0, -1, "conseil_soupcon");
                        return true;
                    }

                case StageSoupcon:
                    {
                        if (it.a != -1 && !CouncilAllowed(p, it.a)) return false;
                        _cBallot[p] = it.a;
                        if (p < _pin.Length) _pin[p] = it.a;
                        if (_cBallot.Any(b => b == -2)) return true;
                        int w = Elect(_cBallot, Chief, out bool tie, out bool broken);
                        if (tie && !broken) w = -1;   // égalité que le Chef ne tranche pas : personne
                        bool few = w >= 0 && _cBallot.Count(b => b == w) < PinsToWatch;
                        if (few) w = -1;              // une seule épingle ne suffit pas
                        Watched = w;
                        _cLines.Add("Le Soupçon : " + Ballots(_cBallot));
                        if (few) _cLines.Add("Il faut au moins " + PinsToWatch + " épingles sur le même joueur.");
                        else if (tie) _cLines.Add(broken ? "Égalité. L'épingle du Chef l'emporte." : "Égalité, et le Chef n'a épinglé aucun des ex æquo.");
                        _cLines.Add(w >= 0 ? NameOf(w) + " passe sous surveillance : jusqu'au prochain Conseil, toute la table voit sa main en combat." : "Personne n'est sous surveillance.");
                        if (w >= 0) Say("conseil", NameOf(w) + " passe sous surveillance.", 0, -1, "conseil_surveillance");
                        // l'enjeu du Soupçon : si la table ne surveille pas le possédé, il touche une Dîme, en secret (la jauge publique ne bouge pas : rien ne le trahit)
                        int poss = Run.Possessed;
                        if (poss >= 0 && Cat.Balance.CouncilDime > 0)
                        {
                            if (w != poss) { Run.Dime += Cat.Balance.CouncilDime; Say("dime", "Le Conseil se lève sans t'avoir à l'œil : +" + Cat.Balance.CouncilDime + " Dîme.", 1, poss, "conseil_dime"); }
                            else Say("dime", "Le Conseil t'a à l'œil : pas de Dîme cette fois, et ta main se jouera à découvert.", 1, poss, "conseil_surveille");
                        }
                        EndCouncil();
                        return true;
                    }
            }
            return false;
        }

        private void OpenRequisition()
        {
            NextStage(StageRequisition);
            Say("conseil", "Les decks sont ouverts sur la table. " + NameOf(Chief) + " peut prendre une carte à l'un pour la donner à un autre.", 0, -1, "conseil_requisition_ouverte");
        }

        /// Une carte que le Chef peut prendre : ni Malédiction, ni souvenir interdit, et le deck doit garder sa taille minimale.
        private bool Takeable(int from, CardInst c) =>
            from != Chief && c.Def.Kind != CardKind.Malediction && c.Def.Rarity != Rarity.Interdit && Run.Party[from].Deck.Count > FlowContent.MinDeck;

        private bool CanRequisition(int from, int index, int to)
        {
            if (from < 0 || from >= N || to < 0 || to >= N || from == to || from == Chief || to == Chief) return false;
            List<CardInst> deck = Run.Party[from].Deck;
            return index >= 0 && index < deck.Count && Takeable(from, deck[index]);
        }

        /// Le possédé piège un Atout pas encore donné (une seule Dîme par Conseil ; il peut déplacer ou retirer son piège, la Dîme n'est pas rendue).
        private bool Trap(int p, int index)
        {
            if (_cStage != StageAtouts || p != Run.Possessed || index < -1 || index >= _cAtouts.Count) return false;
            if (index >= 0 && _cAtoutTo[index] >= 0) return false;
            if (_cTrap >= 0 && _cAtoutTo[_cTrap] >= 0) return false;      // le piège est déjà parti avec sa carte
            if (index == _cTrap) return false;
            if (index >= 0 && !_cTrapPaid)
            {
                if (Run.Dime < Cat.Balance.TrapCost) return false;
                Run.Dime -= Cat.Balance.TrapCost;
                _cTrapPaid = true;
                Crumb(p, CrumbSecretBuy);
            }
            _cTrap = index;
            Say("dime", index >= 0 ? "Tu pièges « " + _cAtouts[index].Def.Name + " » : la première fois qu'on le jouera, il ne fera rien, et chaque héros perdra " + Cat.Balance.TrapHpLoss + " PV." : "Tu retires ton piège.", 1, p);
            return true;
        }

        private void EndCouncil()
        {
            Notice("Le Conseil", _cLines);
            ResetChapterTally();
            if (GridOn) { BackToMap(); return; }   // la grande carte : pas d'hôtel d'entre deux chapitres
            StartHotel(true);
        }

        /// Au début d'un combat : la main du joueur sous surveillance se joue à découvert.
        private void ApplyWatch()
        {
            if (Watched < 0 || Combat == null) return;
            int hero = HeroOf(Watched);
            HeroUnit u = hero == BossId ? null : Combat.Hero(hero);
            if (u != null) u.Open = true;
        }

        // ================= Ce que chacun en voit =================

        private static readonly string[] StageTitles = { "Le Bilan", "Le Chef", "Les Atouts", "La Réquisition", "Le Soupçon" };

        private string StageText()
        {
            switch (_cStage)
            {
                case StageBilan: return "Le gardien est tombé. On s'assoit dessus, et on compte : qui a frappé, qui a aidé, qui a regardé.";
                case StageChef: return "Il faut quelqu'un pour trancher quand la table n'est pas d'accord.";
                case StageAtouts: return "Dans ce que le gardien laisse, il y a des cartes qui ne sont à personne.";
                case StageRequisition: return "Les decks sont ouverts sur la table. Le Chef regarde, et se sert pour un autre.";
                default: return "Avant de se lever, chacun regarde quelqu'un.";
            }
        }

        private string StageRules()
        {
            Balance b = Cat.Balance;
            switch (_cStage)
            {
                case StageBilan:
                    return "Ce tableau additionne tous les combats " + (GridOn ? "depuis le dernier Conseil" : "du chapitre") + ". La Main lourde (le plus de dégâts) et la Bonne Âme (le plus d'Armure et de soins donnés) touchent " + b.TitleGold
                        + " pièces. Le Tire-au-flanc (le plus d'énergie laissée sur la table) ne peut pas être élu Chef. Discutez, puis cliquez sur « Vu ».";
                case StageChef:
                    return "Vote à patte levée : chacun choisit un AUTRE joueur. Le plus de voix devient Chef jusqu'au prochain Conseil. Le Chef tranche les égalités de tous les votes à patte levée, "
                        + "et il a droit à une Réquisition : prendre une carte à un joueur pour la donner à un autre." + (Chief >= 0 ? " Égalité : le vote du Chef sortant (" + NameOf(Chief) + ") l'emporte." : " Égalité : le sort décide.");
                case StageAtouts:
                    return "Un Atout est une carte sans classe, plus forte que les autres. Vote à patte levée : chacun choisit un AUTRE joueur, qui la met dans son deck. Égalité : le vote du Chef l'emporte. "
                        + "Personne ne reçoit deux Atouts au même Conseil. Attention : au combat final, le possédé ne joue plus son héros, donc un Atout donné au possédé est perdu.";
                case StageRequisition:
                    return "Le Chef peut prendre UNE carte dans le deck d'un joueur et la donner à un autre joueur. Jamais pour lui, jamais dans son propre deck. Il peut aussi ne rien prendre. "
                        + "Toute la table voit ce qu'il fait. On ne prend ni Malédiction ni souvenir interdit, et un deck garde au moins " + FlowContent.MinDeck + " cartes.";
                default:
                    return "Chacun pose son épingle sur un joueur, ou sur personne. Le plus épinglé, s'il a au moins " + PinsToWatch + " épingles, passe sous surveillance : jusqu'au prochain Conseil, toute la table voit sa main en combat. "
                        + "Égalité : l'épingle du Chef l'emporte, sinon personne n'est surveillé. Si le possédé n'est pas celui qu'on surveille, il touche " + b.CouncilDime + " Dîme en secret.";
            }
        }

        private void FillCouncil(FlowView v, int seat)
        {
            CouncilV c = v.council;
            c.number = Councils; c.stage = _cStage; c.title = StageTitles[_cStage]; c.text = StageText(); c.rules = StageRules();
            c.chief = Chief; c.trapCost = Cat.Balance.TrapCost;
            for (int i = 0; i < N; i++)
                c.rows.Add(new CouncilRowV { player = i, damage = _cDamage[i], help = _cHelp[i], hpLost = _cHurt[i], energyLeft = _cIdle[i], cards = _cCards[i] });
            c.titles.AddRange(_cTitles);
            c.minutes.AddRange(_minutes);
            c.lines.AddRange(_cLines);
            for (int i = 0; i < _cAtouts.Count; i++)
            {
                CardV cv = CardOf(_cAtouts[i], i);
                cv.trapped = seat == Run.Possessed && _cTrap == i;
                c.atouts.Add(cv);
            }
            c.atoutTo.AddRange(_cAtoutTo);
            c.atoutIndex = _cStage == StageAtouts ? _cAtout : -1;
            if (seat == Run.Possessed)
            {
                c.trapped = _cTrap;
                bool gone = _cTrap >= 0 && _cAtoutTo[_cTrap] >= 0;
                c.canTrap = _cStage == StageAtouts && !gone && (_cTrapPaid || Run.Dime >= Cat.Balance.TrapCost);
            }
            if (_cStage == StageChef || _cStage == StageAtouts || _cStage == StageSoupcon)
            {
                for (int i = 0; i < N; i++)
                    c.candidates.Add(new OptionV { index = i, label = NameOf(i), text = Run.Party[i].ClassId, allowed = CouncilAllowed(seat, i) });
                if (_cStage == StageSoupcon) c.candidates.Add(new OptionV { index = -1, label = "Personne", text = "" });
                for (int i = 0; i < N; i++)
                    if (_cBallot[i] != -2) c.ballots.Add(new BallotV { player = i, option = _cBallot[i] });
            }
            c.myVote = _cBallot[seat];
            c.votedCount = _cBallot.Count(b => b != -2);
            c.iAct = CouncilActs(seat) && (_cStage != StageBilan && _cStage != StageRequisition || _cBallot[seat] == -2);
            if (_cStage == StageRequisition)
                for (int i = 0; i < N; i++)
                {
                    var dv = new DeckV { player = i };
                    List<CardInst> deck = Run.Party[i].Deck;
                    for (int k = 0; k < deck.Count; k++)
                    {
                        // un souvenir interdit ne se montre qu'à son propriétaire : les autres n'en voient que le dos
                        bool secret = deck[k].Def.Rarity == Rarity.Interdit && i != seat;
                        CardV cv = secret ? new CardV { index = k, id = "", name = "Souvenir interdit", text = "Il ne se montre pas.", kind = "", classId = Run.Party[i].ClassId, rarity = "interdit" } : CardOf(deck[k], k);
                        cv.takeable = Takeable(i, deck[k]);
                        dv.cards.Add(cv);
                    }
                    c.decks.Add(dv);
                }
        }
    }
}
