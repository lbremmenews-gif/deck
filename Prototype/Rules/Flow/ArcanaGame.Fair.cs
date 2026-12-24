using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules.Arcana;

namespace Deck.Rules.Flow
{
    /// « La Fête foraine du Diable » (demandes de Loïc du 19 décembre : « ajoute dans le jeu la fête foraine […] plein de mini-jeux première
    /// personne pour gagner des récompenses […] 5 mini-jeux » ; « des mini-jeux d'adresse, de rapidité, de mémoire, peut-être même du tir à la
    /// carabine » ; « uniquement disponible à l'étage 2 et dans un coin de la map un peu difficile à aller chercher » ; « la fête foraine du
    /// diable, dans cet esprit un petit peu malsain […] pas la Taupe finalement qui la dirige, mais le Diable »).
    ///
    ///   Où       une seule case, au 2e étage, dans un coin de la carte (le plus loin de la Porte) ; toute la table voit ses lampions de loin.
    ///   Quoi     quatre stands tirés au sort parmi vingt (FairRules.Ids ; demande du 20 décembre), chacun un mini-jeu à la première personne,
    ///            joué par chacun sur son écran, tous en même temps. Les cinq du 19 décembre :
    ///              0  Le Tir aux Yeux        la carabine
    ///              1  La Queue du Diable     l'adresse (un anneau le long de sa queue, sans la toucher)
    ///              2  Tape-Diablotins        la rapidité (pas la Taupe : elle tient la caisse, et elle sort parfois d'un trou)
    ///              3  Le Train fantôme       la mémoire
    ///              4  Le Palais des Glaces   le coup d'œil (un seul reflet n'est pas le tien)
    ///   Payé en  dents. Ici on paie en dents : bronze 1, argent 2, or 3 par stand. Un essai offert par stand ; rejouer coûte des pièces.
    ///   Les lots au comptoir (« la Bouche »), contre des dents : des pièces, une fiole, une carte rare améliorée de sa classe, une relique.
    ///   Le Gros Lot : dès que toute la table a gagné assez de dents ensemble, chacun reçoit une carte Légendaire de sa classe.
    ///   Le possédé  a donc intérêt à rater exprès… mais le tableau des scores est public : qui rate tout se voit.
    ///
    /// Le jeu d'adresse lui-même se joue sur l'écran du joueur (Unity : UI/FairGames.cs) ; ici on reçoit son score, de 0 à 100, et on compte.
    public sealed class FairRules
    {
        /// Le catalogue : vingt stands (demande de Loïc du 20 décembre : « une vingtaine, et à chaque fois 4 tirés au sort pour chaque partie
        /// où il y a la fête foraine »). Les cinq premiers sont ceux du 19 décembre. L'écran joue le jeu d'après son id (Unity : CombatScreen.FairGames*.cs).
        public const int Stands = 20;
        public const int Tir = 0, Queue = 1, Tape = 2, Train = 3, Glaces = 4;
        public static readonly string[] Ids =
        {
            "tir", "queue", "tape", "train", "glaces",
            "peche", "chamboule", "bonneteau", "roue", "marteau",
            "ascenseur", "bougies", "escargots", "ballons", "plateau",
            "grandhuit", "cartes", "erreurs", "cornes", "pince"
        };
        public static readonly string[] Names =
        {
            "Le Tir aux Yeux", "La Queue du Diable", "Tape-Diablotins", "Le Train fantôme", "Le Palais des Glaces",
            "La Pêche aux Âmes", "Le Chamboule-Têtes", "Le Bonneteau du Diable", "La Roue des Supplices", "Le Marteau du Bourreau",
            "L'Ascenseur", "L'Anniversaire du Diable", "La Course des Escargots", "Les Ballons d'Anges", "Le Room-Service",
            "Le Grand Huit", "La Diseuse", "La Chambre 145", "Le Lancer de Cornes", "La Pince"
        };
        public static readonly string[] Skills =
        {
            "Carabine", "Adresse", "Rapidité", "Mémoire", "Coup d'œil",
            "Patience", "Lancer", "Suivi", "Réflexe", "Force",
            "Mémoire", "Rapidité", "Endurance", "Fléchettes", "Équilibre",
            "Réflexe", "Mémoire", "Coup d'œil", "Lancer", "Précision"
        };
        /// La consigne de chaque stand, en une phrase (l'écran l'écrit avant de lancer le jeu).
        public static readonly string[] Rules =
        {
            "Tu as 12 balles. Tire dans les yeux ouverts. L'œil d'or compte double.",
            "Glisse l'anneau le long de sa queue, de la pointe au derrière. Ne la touche pas.",
            "Tape les diablotins, mais pas la Taupe.",
            "Regarde bien qui passe dans le noir. À la sortie, le Diable t'interroge.",
            "Bouge. Tes reflets te suivent. Un seul n'est pas toi : clique-le.",
            "Descends l'hameçon. Clique quand une âme mord, mais pas sur la main.",
            "Tu as 6 balles. Fais tomber les têtes d'anges. Tout doit tomber.",
            "La dent d'or est sous un gobelet. Suis-le des yeux.",
            "Clique pour arrêter la roue sur la case d'or.",
            "Frappe quand l'aiguille est dans le rouge. Fais sonner la cloche.",
            "Retiens l'ordre des étages, puis appuie dans le même ordre.",
            "Souffle les bougies avant qu'elles fondent. Elles se rallument.",
            "Clique en rythme pour pousser ton escargot. Trop vite, il glisse.",
            "Tu as 10 fléchettes. Crève les ballons. Vise devant : ils montent.",
            "Porte le plateau jusqu'au bout du couloir. Rien ne doit tomber.",
            "Penche-toi à gauche ou à droite. Évite les mains.",
            "Retourne les cartes deux par deux. Trouve les paires.",
            "Sept choses ont changé dans la chambre. Trouve-les.",
            "Maintiens le clic pour doser la force, puis lâche. Le cerceau doit tomber sur une corne.",
            "Place la pince, clique, elle descend. Attrape le plus beau lot."
        };
        /// Combien de stands ouvrent à chaque fête, tirés au sort parmi le catalogue (4). Fixed (essais) : ces stands-là, dans cet ordre.
        public int PerFair = 4;
        public int[] Fixed;

        /// Faux : pas de fête foraine sur la carte (pour mesurer la partie sans elle : FOIRE=0 dans le Sim).
        public bool Open = true;
        /// L'étage de la fête (compté de 0) : le 2e. Loïc : « uniquement disponible à l'étage 2 ».
        public int Floor = 1;
        /// Le score (0 à 100) qu'il faut pour le bronze, l'argent, l'or : 1, 2, 3 dents.
        public int Bronze = 30, Silver = 60, Gold = 85;
        /// Rejouer un stand déjà joué : RetryPrice pièces, Retries fois par joueur pour toute la fête. Le meilleur essai compte.
        public int RetryPrice = 20, Retries = 2;
        /// Les lots du comptoir, en dents.
        public int GoldTeeth = 1, GoldPerTooth = 15, FioleTeeth = 3, CardTeeth = 5, RelicTeeth = 8;
        /// Le Gros Lot : JackpotPerSeat dents par joueur à la table, gagnées ensemble (7 : un peu moins que l'argent partout, sur 4 stands).
        public int JackpotPerSeat = 7;
        /// Les dents qui restent en partant sont rachetées en pièces (GoldPerTooth chacune).
        public bool CashOut = true;
        /// Le Champion du festival (demandes de Loïc du 19 déc.) : le plus haut score cumulé sur tous les stands (à égalité : le plus de dents, puis le
        /// meilleur essai, puis le premier siège). Quand tout le monde est à la sortie, le Diable lui donne le choix : cette somme, ou pactiser avec lui
        /// et obtenir « l'anneau de commandement du Diable » : quand il l'active sur la grande carte, il choisit seul la direction, sans vote,
        /// pendant RingMoves déplacements (mots de Loïc : « choisir sans passer par le vote aux 5 prochains tours sur la carte »). Toute la table
        /// apprend ce qu'il a pris, et voit l'anneau s'allumer.
        public int RingMoves = 5;
        public int ChampionGold = 250;
        public bool ChampionPact = true;

        public int Medal(int score) => score >= Gold ? 3 : score >= Silver ? 2 : score >= Bronze ? 1 : 0;
    }

    /// Une ligne du tableau des scores de la fête (public : toute la table le lit).
    [Serializable]
    public sealed class FairRowV
    {
        public int player;
        public int[] medals = new int[0];   // par stand : -1 pas encore joué, 0 raté, 1 bronze, 2 argent, 3 or
        public int playing = -1;            // le stand où il joue en ce moment (-1 : il flâne)
        public int teeth;                   // toutes ses dents gagnées (dépensées ou non)
        public bool ready;                  // il attend à la sortie
        public int total;                   // son score cumulé sur tous les stands (le meilleur essai de chacun)
        public bool champion;               // il mène : s'il mène encore à la sortie, il est le Champion du festival
    }

    [Serializable]
    public sealed class FairLotV
    {
        public int index;
        public string id = "";              // pieces, fiole, carte, relique
        public string name = "";
        public string text = "";
        public int price;                   // en dents
        public bool can;                    // j'ai assez de dents (et de la place)
    }

    /// La fête foraine vue d'un joueur (FlowView.fair, phase Fair).
    [Serializable]
    public sealed class FairV
    {
        public bool on;
        public int teeth;                   // mes dents à dépenser
        public int[] medals = new int[0];   // mes médailles par stand (-1 : pas encore joué)
        public int[] scores = new int[0];   // mon meilleur score par stand (0 à 100)
        public int playing = -1;            // le stand où je joue (l'écran lance le mini-jeu)
        public int serial;                  // monte à chaque essai commencé (l'écran relance le mini-jeu quand il change)
        public int lastStand = -1, lastScore, lastMedal, lastGain;   // mon dernier essai fini : stand, score, médaille, dents gagnées en plus
        public int resultSerial;            // monte à chaque essai fini
        public int retriesLeft, retryPrice;
        public int bronze, silver, gold;    // les seuils (score sur 100)
        public List<FairRowV> rows = new List<FairRowV>();
        public int tableTeeth, jackpotAt;   // le Gros Lot : les dents de toute la table, et combien il en faut
        public bool jackpot;                // le Gros Lot est tombé
        public string jackpotCard = "";     // la carte Légendaire que j'ai reçue (son nom)
        public List<FairLotV> lots = new List<FairLotV>();
        public int prizeSerial;             // monte à chaque lot que je prends
        public string prizeId = "", prizeText = "";
        public bool ready;
        public int championGold;            // ce que gagne le Champion du festival (le plus haut score cumulé)
        public int stage;                   // 0 : la fête ; 1 : tout le monde est à la sortie, le Champion choisit (les pièces ou le pacte)
        public int champion = -1;           // à l'étape 1 : le siège du Champion
        public bool iChoose;                // c'est moi le Champion, et je n'ai pas encore choisi
        public bool canPact;                // je peux pactiser : l'anneau de commandement
        public int ringMoves;               // combien de déplacements l'anneau commande
        public string[] names = new string[0], skills = new string[0], rules = new string[0];
        public string[] ids = new string[0];          // les stands ouverts à cette fête (tirés au sort), dans l'ordre des portes : l'écran choisit le jeu d'après l'id
        public int[] stands = new int[0];             // leur place dans le catalogue (FairRules.Ids)
    }

    public sealed partial class ArcanaGame
    {
        /// Les réglages de la fête foraine de cette partie (les tests et le Sim les changent avant d'y entrer).
        public readonly FairRules Fair = new FairRules();

        // pour le Sim et les tests
        public int FairVisits { get; private set; }
        public int FairPlays { get; private set; }
        public int FairTeeth { get; private set; }
        public int FairJackpots { get; private set; }
        public int FairLots { get; private set; }
        /// Les Champions du dernier festival (un seul, sauf égalité).
        public List<int> FairChampions { get; private set; } = new List<int>();
        /// Combien de Champions ont pactisé (pour le Sim et les tests).
        public int FairPacts { get; private set; }
        private int _fairStage, _fairChampion = -1, _fairChoice;

        /// Le Champion : le plus haut score cumulé ; à égalité le plus de dents, puis le meilleur essai, puis le premier siège. -1 si personne n'a marqué.
        public int FairLeader()
        {
            int best = -1;
            for (int i = 0; i < N; i++)
            {
                if (FairTotal(i) <= 0) continue;
                if (best < 0 || FairTotal(i) > FairTotal(best) || (FairTotal(i) == FairTotal(best) && (FairEarned(i) > FairEarned(best) || (FairEarned(i) == FairEarned(best) && _fairScore[i].Max() > _fairScore[best].Max())))) best = i;
            }
            return best;
        }

        /// Tout le monde est à la sortie : s'il y a un Champion, le Diable lui parle (étape 1) ; sinon la fête se ferme.
        private void FairClose()
        {
            _fairChampion = Fair.ChampionGold > 0 ? FairLeader() : -1;
            FairChampions = _fairChampion >= 0 ? new List<int> { _fairChampion } : new List<int>();
            if (_fairChampion < 0) { EndFair(); return; }
            _fairStage = 1;
            _fairReady[_fairChampion] = false;
            Say("foire", "Champion du festival : " + NameOf(_fairChampion) + ". Le Diable lui parle à l'oreille.", 0, -1, "foire_champion");
            Say("diable", "« Champion. " + Fair.ChampionGold + " pièces… ou mon anneau. Choisis. »", 1, _fairChampion, "foire_offre");
        }

        private bool FairCanPact(int p) => Fair.ChampionPact && Fair.RingMoves > 0 && Opt.Grid;

        /// Le choix du Champion : a = 0 les pièces, a = 1 le pacte : l'anneau de commandement passe à son doigt (l'écran joue la cinématique avant d'envoyer).
        private bool FairChampionChoice(int p, int a)
        {
            if (_fairStage != 1 || p != _fairChampion) return false;
            if (a == 1)
            {
                if (!FairCanPact(p)) return false;
                RingGive(p);
                FairPacts++; _fairChoice = 1;
                Say("foire", NameOf(p) + " pactise avec le Diable. Son anneau de commandement est à son doigt.", 0, -1, "foire_anneau");
            }
            else
            {
                Run.Party[p].Gold += Fair.ChampionGold; _fairChoice = 0;
                Say("foire", NameOf(p) + " prend les " + Fair.ChampionGold + " pièces. Le Diable hausse les épaules.", 0, -1, "foire_gain");
            }
            _fairReady[p] = true;
            EndFair();
            return true;
        }

        // ---------------------------------------------------------------- l'anneau de commandement du Diable

        /// Qui porte l'anneau (-1 : personne), combien de déplacements il commande encore une fois allumé, et s'il a déjà servi.
        public int RingHolder { get; private set; } = -1;
        public int RingLeft { get; private set; }
        public bool RingUsed { get; private set; }
        /// Combien de déplacements l'anneau a décidés (pour le Sim et les tests).
        public int RingRoutes { get; private set; }

        /// Les robots allument l'anneau dès qu'ils le peuvent (les tests peuvent l'éteindre).
        public static bool BotsRing = true;
        private void RingGive(int p) { RingHolder = p; RingLeft = 0; RingUsed = false; }
        private bool RingOn => RingHolder >= 0 && RingLeft > 0;
        private bool RingCan(int seat) => seat == RingHolder && !RingUsed && Phase == FlowPhase.GrandMap && !_gInFinal;

        /// Allumer l'anneau (IntentKind.Ring) : sur la grande carte, au moment de choisir la direction. Il ne s'éteint qu'après RingMoves déplacements.
        private bool RingIntent(FlowIntent it)
        {
            if (it.Kind != IntentKind.Ring || !RingCan(it.player)) return false;
            RingUsed = true; RingLeft = Fair.RingMoves;
            Say("carte", NameOf(it.player) + " allume l'anneau de commandement du Diable : on ne vote plus, il choisit seul la route, " + RingLeft + " fois.", 0, -1, "foire_anneau");
            Notice("L'anneau de commandement", new[] { NameOf(it.player) + " allume l'anneau du Diable.", "Pendant " + RingLeft + " déplacements, on ne vote plus : il choisit seul la route." });
            Tiles(HeroTile(it.player, "Il commande", "Il choisit seul la route."), PictureTile("foire_anneau_diable", "L'anneau du Diable", RingLeft + " déplacements", "D'ici là, on ne vote plus."));
            return true;
        }

        /// L'anneau est allumé : seul son porteur choisit la direction, la table part tout de suite.
        private bool RingRoute(FlowIntent it)
        {
            int p = it.player;
            if (it.Kind != IntentKind.MapMove || p != RingHolder || it.a < 0 || it.a > 3 || Grid.Toward(it.a) == null) return false;
            MapCase c = March(Enumerable.Repeat(it.a, N).ToArray());
            RingLeft--; RingRoutes++;
            Say("carte", "L'anneau commande : " + (Detoured ? DirThe(it.a) : "la table part " + DirAt(it.a)) + "." + (RingLeft > 0 ? " Encore " + RingLeft + "." : " L'anneau s'éteint."), 0, -1, "chef_tranche");
            Arrive(c);
            return true;
        }

        private void FillRing(GridV g, int seat)
        {
            g.ringHolder = RingHolder; g.ringLeft = RingLeft; g.ringUsed = RingUsed; g.ringMoves = Fair.RingMoves;
            g.canRing = RingCan(seat);
        }

        private int[][] _fairMedal = new int[0][], _fairScore = new int[0][];
        private int[] _fairPlaying = new int[0], _fairSerial = new int[0], _fairSpent = new int[0], _fairRetries = new int[0];
        private int[] _fairLastStand = new int[0], _fairLastScore = new int[0], _fairLastMedal = new int[0], _fairLastGain = new int[0], _fairResult = new int[0];
        private int[] _fairPrize = new int[0];
        private string[] _fairPrizeId = new string[0], _fairPrizeText = new string[0], _fairJackCard = new string[0];
        private bool[] _fairReady = new bool[0];
        private bool _fairJackpot;

        /// Pour les tests et les captures : ouvre la fête foraine tout de suite, où que soit la table.
        public void ForceFair() { if (Started && Phase != FlowPhase.Over && Phase != FlowPhase.Bag) StartFair(); }

        private int FairEarned(int p) => _fairMedal[p].Sum(m => Math.Max(0, m));
        /// Le score cumulé d'un joueur : son meilleur essai à chaque stand.
        public int FairTotal(int p) => p >= 0 && p < _fairScore.Length ? _fairScore[p].Sum() : 0;
        private int FairTeethOf(int p) => FairEarned(p) - _fairSpent[p];
        private int FairTable => Enumerable.Range(0, N).Sum(FairEarned);
        public int FairJackpotAt => Fair.JackpotPerSeat * N;

        /// Les stands ouverts à cette fête (indices dans le catalogue), dans l'ordre des portes de l'allée.
        private int[] _fairStands = new int[0];
        public int[] FairOpenStands => _fairStands.ToArray();

        /// Tirer les stands de la fête : PerFair parmi le catalogue, sans doublon. Un tirage à part (graine de la partie et numéro de la visite) :
        /// le reste de la partie ne change pas, qu'il y ait une fête ou non.
        private int[] FairDraw()
        {
            if (Fair.Fixed != null && Fair.Fixed.Length > 0) return Fair.Fixed.Where(i => i >= 0 && i < FairRules.Stands).Distinct().ToArray();
            var rng = new Rng(_seed * 977UL + (ulong)FairVisits * 7919UL + 31UL);
            var pool = Enumerable.Range(0, FairRules.Stands).ToList();
            var pick = new List<int>();
            int n = Math.Max(1, Math.Min(Fair.PerFair, pool.Count));
            while (pick.Count < n) { int k = (int)(rng.NextULong() % (ulong)pool.Count); pick.Add(pool[k]); pool.RemoveAt(k); }
            return pick.ToArray();
        }

        private void StartFair()
        {
            Phase = FlowPhase.Fair;
            FairVisits++;
            _fairStands = FairDraw();
            int slots = _fairStands.Length;
            _fairMedal = Enumerable.Range(0, N).Select(_ => Enumerable.Repeat(-1, slots).ToArray()).ToArray();
            _fairScore = Enumerable.Range(0, N).Select(_ => new int[slots]).ToArray();
            _fairPlaying = Enumerable.Repeat(-1, N).ToArray();
            _fairSerial = new int[N]; _fairSpent = new int[N]; _fairRetries = new int[N];
            _fairLastStand = Enumerable.Repeat(-1, N).ToArray();
            _fairLastScore = new int[N]; _fairLastMedal = new int[N]; _fairLastGain = new int[N]; _fairResult = new int[N];
            _fairPrize = new int[N];
            _fairPrizeId = Enumerable.Repeat("", N).ToArray();
            _fairPrizeText = Enumerable.Repeat("", N).ToArray();
            _fairJackCard = Enumerable.Repeat("", N).ToArray();
            _fairReady = new bool[N];
            _fairJackpot = false;
            Say("foire", "La Fête foraine du Diable. Quatre stands ce soir, tirés au sort. Ici, on paie en dents.", 0, -1, "foire");
            Narrate("foire");
        }

        private bool FairIntent(FlowIntent it)
        {
            int p = it.player;
            if (_fairReady.Length != N || p < 0 || p >= N) return false;
            HeroLoadout l = Run.Party[p];
            if (_fairStage == 1 && it.Kind != IntentKind.FairChampion) return false;   // la fête est finie : il ne reste que le choix du Champion
            switch (it.Kind)
            {
                case IntentKind.FairStart:
                    {
                        int s = it.a;
                        if (_fairReady[p] || s < 0 || s >= _fairStands.Length) return false;
                        if (_fairPlaying[p] == s) return true;      // l'écran redemande le stand où je suis déjà (retour après coupure)
                        if (_fairPlaying[p] >= 0) return false;
                        if (_fairMedal[p][s] >= 0)
                        {
                            // rejouer : des pièces, et pas plus de Retries fois ; inutile si l'or est déjà pris
                            if (_fairMedal[p][s] >= 3 || _fairRetries[p] >= Fair.Retries || l.Gold < Fair.RetryPrice) return false;
                            l.Gold -= Fair.RetryPrice;
                            _fairRetries[p]++;
                        }
                        _fairPlaying[p] = s;
                        _fairSerial[p]++;
                        FairPlays++;
                        return true;
                    }
                case IntentKind.FairScore:
                    {
                        int s = it.a;
                        if (s < 0 || s >= _fairStands.Length || _fairPlaying[p] != s) return false;
                        int score = Math.Max(0, Math.Min(100, it.b));
                        int medal = Fair.Medal(score), before = Math.Max(0, _fairMedal[p][s]);
                        int gain = Math.Max(0, medal - before);
                        _fairPlaying[p] = -1;
                        _fairScore[p][s] = Math.Max(_fairScore[p][s], score);
                        _fairMedal[p][s] = Math.Max(before, medal);
                        _fairLastStand[p] = s; _fairLastScore[p] = score; _fairLastMedal[p] = medal; _fairLastGain[p] = gain;
                        _fairResult[p]++;
                        FairTeeth += gain;
                        string[] what = { "rate tout", "décroche le bronze", "décroche l'argent", "décroche l'or" };
                        Say("foire", NameOf(p) + " " + what[medal] + " : " + FairRules.Names[_fairStands[s]] + ".", 0, -1, medal >= 3 ? "foire_or" : medal > 0 ? "foire_gain" : "foire_rate");
                        FairJackpotCheck();
                        return true;
                    }
                case IntentKind.FairChampion:
                    return FairChampionChoice(p, it.a);
                case IntentKind.FairBuy:
                    return !_fairReady[p] && _fairPlaying[p] < 0 && FairBuy(p, l, it.a);
                case IntentKind.FairReady:
                    {
                        if (it.a == 0) { bool was = _fairReady[p]; _fairReady[p] = false; return was; }   // « je reviens » : on ressort de la sortie
                        if (_fairReady[p] || _fairPlaying[p] >= 0) return false;
                        _fairReady[p] = true;
                        if (_fairReady.All(r => r)) FairClose();
                        return true;
                    }
            }
            return false;
        }

        /// Le Gros Lot : la table a gagné assez de dents ensemble. Chacun reçoit une carte Légendaire de sa classe, tout de suite.
        private void FairJackpotCheck()
        {
            if (_fairJackpot || FairTable < FairJackpotAt) return;
            _fairJackpot = true;
            FairJackpots++;
            for (int i = 0; i < N; i++)
            {
                ArcanaCard d = FairCard(i, Rarity.Legendaire);
                if (d == null) continue;
                Run.Party[i].Deck.Add(new CardInst { Def = d });
                _fairJackCard[i] = d.Name;
            }
            Say("foire", "LE GROS LOT. " + FairTable + " dents à vous tous : le Diable paie une carte Légendaire à chacun.", 0, -1, "foire_gros_lot");
            Narrate("foire_gros_lot");
        }

        /// Une carte de la classe du joueur, de cette rareté (sinon la plus proche au-dessous), jamais louche, de préférence une qu'il n'a pas.
        private ArcanaCard FairCard(int p, Rarity want)
        {
            HeroLoadout l = Run.Party[p];
            if (!Cat.Classes.TryGetValue(l.ClassId, out HeroClass cls)) return null;
            List<ArcanaCard> clean = Run.LootOf(cls).Select(id => Cat.Cards[id]).Where(d => !d.Louche).ToList();
            Rarity[] order = want == Rarity.Legendaire ? new[] { Rarity.Legendaire, Rarity.Rare, Rarity.PeuCommune, Rarity.Commune }
                                                       : new[] { Rarity.Rare, Rarity.PeuCommune, Rarity.Commune };
            foreach (Rarity r in order)
            {
                List<ArcanaCard> pool = clean.Where(d => d.Rarity == r).ToList();
                if (pool.Count == 0) continue;
                List<ArcanaCard> fresh = pool.Where(d => l.Deck.All(k => k.Def != d)).ToList();
                if (fresh.Count > 0) pool = fresh;
                return pool[Rng.Next(pool.Count)];
            }
            return null;
        }

        private static readonly string[] FairLotIds = { "pieces", "fiole", "carte", "relique" };
        private int FairLotPrice(int lot) => lot == 0 ? Fair.GoldTeeth : lot == 1 ? Fair.FioleTeeth : lot == 2 ? Fair.CardTeeth : Fair.RelicTeeth;

        private Relic FairRelic(int p)
        {
            List<Relic> pool = Cat.Relics.Values.Where(r => r.Ordinary && Run.CanUse(p, r) && Run.Party.All(q => !q.Relics.Contains(r.Id))).ToList();
            if (pool.Count == 0) pool = Cat.Relics.Values.Where(r => r.Ordinary && Run.CanUse(p, r)).ToList();
            return pool.Count == 0 ? null : pool[Rng.Next(pool.Count)];
        }

        private bool FairBuy(int p, HeroLoadout l, int lot)
        {
            if (lot < 0 || lot >= FairLotIds.Length) return false;
            int price = FairLotPrice(lot);
            if (FairTeethOf(p) < price) return false;
            string text;
            switch (lot)
            {
                case 0:
                    l.Gold += Fair.GoldPerTooth * Fair.GoldTeeth;
                    text = "+" + Fair.GoldPerTooth * Fair.GoldTeeth + " pièces. Elles sont tièdes.";
                    break;
                case 1:
                    {
                        Fiole f = Run.RandomFiole();
                        if (f == null || !Run.AddFiole(p, f.Id)) return false;   // poches pleines : rien n'est pris
                        text = f.Name + ". Le bouchon a été mâché.";
                        break;
                    }
                case 2:
                    {
                        ArcanaCard d = FairCard(p, Rarity.Rare);
                        if (d == null) return false;
                        l.Deck.Add(new CardInst { Def = d, Up = true });
                        text = d.Name + ", déjà améliorée.";
                        break;
                    }
                default:
                    {
                        Relic r = FairRelic(p);
                        if (r == null || !Run.GiveRelic(p, r.Id)) return false;
                        text = r.Name + ". " + r.Text;
                        Say("foire", NameOf(p) + " repart du comptoir avec une relique : " + r.Name + ".", 0, -1, "foire_lot");
                        break;
                    }
            }
            _fairSpent[p] += price;
            _fairPrize[p]++;
            _fairPrizeId[p] = FairLotIds[lot];
            _fairPrizeText[p] = text;
            FairLots++;
            return true;
        }

        private void EndFair()
        {
            int table = FairTable;
            var lines = new List<string>();
            for (int i = 0; i < N; i++)
            {
                int left = FairTeethOf(i);
                if (Fair.CashOut && left > 0) { Run.Party[i].Gold += left * Fair.GoldPerTooth; _fairSpent[i] += left; }
            }
            lines.Add("La table repart avec " + table + " dent" + (table > 1 ? "s" : "") + ".");
            lines.Add(_fairJackpot ? "Le Gros Lot est tombé : chacun reçoit une carte Légendaire." : "Le Gros Lot est resté accroché : il fallait " + FairJackpotAt + " dents à vous tous.");
            if (_fairChampion >= 0)
                lines.Insert(0, "Champion du festival : " + NameOf(_fairChampion) + ", " + FairTotal(_fairChampion) + " points. " + (_fairChoice == 1 ? "Il a pactisé : il porte l'anneau de commandement du Diable. Quand il l'allume, il choisit seul la route, " + Fair.RingMoves + " fois." : "Il a pris les " + Fair.ChampionGold + " pièces."));
            Notice("La Fête foraine", lines);
            FairTiles(table);
            Say("foire", "Les lampions s'éteignent derrière vous.", 0, -1, "foire_fin");
            _fairReady = new bool[0]; _fairStage = 0;
            GridOrMapResume();
        }

        /// La suite après la fête : la grande carte reprend sur sa case (ou la carte à chemins, pour les essais sans grande carte).
        private void GridOrMapResume() { if (GridOn && Grid != null) GridResume(); else BackToMap(); }

        private void FillFair(FlowView v, int seat)
        {
            FairV f = v.fair;
            f.on = Phase == FlowPhase.Fair && _fairReady.Length == N;
            if (!f.on) return;
            f.teeth = FairTeethOf(seat);
            f.medals = _fairMedal[seat].ToArray();
            f.scores = _fairScore[seat].ToArray();
            f.playing = _fairPlaying[seat];
            f.serial = _fairSerial[seat];
            f.lastStand = _fairLastStand[seat]; f.lastScore = _fairLastScore[seat]; f.lastMedal = _fairLastMedal[seat]; f.lastGain = _fairLastGain[seat];
            f.resultSerial = _fairResult[seat];
            f.retriesLeft = Math.Max(0, Fair.Retries - _fairRetries[seat]);
            f.retryPrice = Fair.RetryPrice;
            f.bronze = Fair.Bronze; f.silver = Fair.Silver; f.gold = Fair.Gold;
            int lead = Enumerable.Range(0, N).Max(FairTotal);
            for (int i = 0; i < N; i++)
                f.rows.Add(new FairRowV { player = i, medals = _fairMedal[i].ToArray(), playing = _fairPlaying[i], teeth = FairEarned(i), ready = _fairReady[i], total = FairTotal(i), champion = lead > 0 && i == FairLeader() });
            f.championGold = Fair.ChampionGold;
            f.stage = _fairStage; f.champion = _fairStage == 1 ? _fairChampion : -1;
            f.iChoose = _fairStage == 1 && seat == _fairChampion; f.canPact = f.iChoose && FairCanPact(seat);
            f.ringMoves = Fair.RingMoves;
            f.tableTeeth = FairTable;
            f.jackpotAt = FairJackpotAt;
            f.jackpot = _fairJackpot;
            f.jackpotCard = _fairJackCard[seat];
            string[] names = { "Une poignée de pièces", "Une fiole", "Une carte rare", "Une relique" };
            string[] texts =
            {
                "+" + Fair.GoldPerTooth * Fair.GoldTeeth + " pièces.",
                "Une fiole au hasard.",
                "Une carte rare de ta classe, déjà améliorée.",
                "Une relique au hasard."
            };
            bool pockets = !Run.HasFioleRoom(seat);
            for (int k = 0; k < FairLotIds.Length; k++)
            {
                int price = FairLotPrice(k);
                f.lots.Add(new FairLotV { index = k, id = FairLotIds[k], name = names[k], text = texts[k], price = price,
                    can = !_fairReady[seat] && _fairPlaying[seat] < 0 && f.teeth >= price && !(k == 1 && pockets) });
            }
            f.prizeSerial = _fairPrize[seat];
            f.prizeId = _fairPrizeId[seat];
            f.prizeText = _fairPrizeText[seat];
            f.ready = _fairReady[seat];
            f.stands = _fairStands.ToArray();
            f.ids = _fairStands.Select(i => FairRules.Ids[i]).ToArray();
            f.names = _fairStands.Select(i => FairRules.Names[i]).ToArray();
            f.skills = _fairStands.Select(i => FairRules.Skills[i]).ToArray();
            f.rules = _fairStands.Select(i => FairRules.Rules[i]).ToArray();
        }
    }
}
