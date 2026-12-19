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
    ///   Quoi     cinq stands, chacun un mini-jeu à la première personne, joué par chacun sur son écran, tous en même temps :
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
        public const int Stands = 5;
        public const int Tir = 0, Queue = 1, Tape = 2, Train = 3, Glaces = 4;
        public static readonly string[] Ids = { "tir", "queue", "tape", "train", "glaces" };
        public static readonly string[] Names = { "Le Tir aux Yeux", "La Queue du Diable", "Tape-Diablotins", "Le Train fantôme", "Le Palais des Glaces" };
        public static readonly string[] Skills = { "Carabine", "Adresse", "Rapidité", "Mémoire", "Coup d'œil" };
        /// La consigne de chaque stand, en une phrase (l'écran l'écrit avant de lancer le jeu).
        public static readonly string[] Rules =
        {
            "12 balles. Tire dans les yeux ouverts. L'œil d'or compte double.",
            "Glisse l'anneau le long de sa queue, de la pointe au derrière. Ne la touche pas.",
            "Tape les diablotins. Pas la Taupe.",
            "Regarde bien qui passe dans le noir. À la sortie, le Diable t'interroge.",
            "Bouge. Tes reflets te suivent. Un seul n'est pas toi : clique-le."
        };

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
        /// Le Gros Lot : JackpotPerSeat dents par joueur à la table, gagnées ensemble (8 : un peu moins que l'argent partout).
        public int JackpotPerSeat = 8;
        /// Les dents qui restent en partant sont rachetées en pièces (GoldPerTooth chacune).
        public bool CashOut = true;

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
        public string[] names = new string[0], skills = new string[0], rules = new string[0];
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
        private int FairTeethOf(int p) => FairEarned(p) - _fairSpent[p];
        private int FairTable => Enumerable.Range(0, N).Sum(FairEarned);
        public int FairJackpotAt => Fair.JackpotPerSeat * N;

        private void StartFair()
        {
            Phase = FlowPhase.Fair;
            FairVisits++;
            _fairMedal = Enumerable.Range(0, N).Select(_ => Enumerable.Repeat(-1, FairRules.Stands).ToArray()).ToArray();
            _fairScore = Enumerable.Range(0, N).Select(_ => new int[FairRules.Stands]).ToArray();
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
            Say("foire", "La Fête foraine du Diable. Cinq stands. Ici, on paie en dents.", 0, -1, "foire");
            Narrate("foire");
        }

        private bool FairIntent(FlowIntent it)
        {
            int p = it.player;
            if (_fairReady.Length != N || p < 0 || p >= N) return false;
            HeroLoadout l = Run.Party[p];
            switch (it.Kind)
            {
                case IntentKind.FairStart:
                    {
                        int s = it.a;
                        if (_fairReady[p] || s < 0 || s >= FairRules.Stands) return false;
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
                        if (s < 0 || s >= FairRules.Stands || _fairPlaying[p] != s) return false;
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
                        Say("foire", NameOf(p) + " " + what[medal] + " : " + FairRules.Names[s] + ".", 0, -1, medal >= 3 ? "foire_or" : medal > 0 ? "foire_gain" : "foire_rate");
                        FairJackpotCheck();
                        return true;
                    }
                case IntentKind.FairBuy:
                    return !_fairReady[p] && _fairPlaying[p] < 0 && FairBuy(p, l, it.a);
                case IntentKind.FairReady:
                    {
                        if (_fairReady[p] || _fairPlaying[p] >= 0) return false;
                        _fairReady[p] = true;
                        if (_fairReady.All(r => r)) EndFair();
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
            Say("foire", "LE GROS LOT. " + FairTable + " dents à vous tous : le Diable paie. Une carte Légendaire pour chacun.", 0, -1, "foire_gros_lot");
            Narrate("foire_gros_lot");
        }

        /// Une carte de la classe du joueur, de cette rareté (sinon la plus proche au-dessous), jamais louche, de préférence une qu'il n'a pas.
        private ArcanaCard FairCard(int p, Rarity want)
        {
            HeroLoadout l = Run.Party[p];
            if (!Cat.Classes.TryGetValue(l.ClassId, out HeroClass cls)) return null;
            List<ArcanaCard> clean = cls.Loot.Select(id => Cat.Cards[id]).Where(d => !d.Louche).ToList();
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
            int best = Enumerable.Range(0, N).Max(FairEarned);
            var champs = Enumerable.Range(0, N).Where(i => FairEarned(i) == best).Select(NameOf).ToList();
            lines.Add("La table repart avec " + table + " dent" + (table > 1 ? "s" : "") + (best > 0 ? ". La meilleure mâchoire : " + string.Join(", ", champs) + "." : "."));
            lines.Add(_fairJackpot ? "Le Gros Lot est tombé : une carte Légendaire pour chacun." : "Le Gros Lot est resté accroché : il fallait " + FairJackpotAt + " dents à vous tous.");
            Notice("La Fête foraine", lines);
            Say("foire", "Les lampions s'éteignent derrière vous.", 0, -1, "foire_fin");
            _fairReady = new bool[0];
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
            for (int i = 0; i < N; i++)
                f.rows.Add(new FairRowV { player = i, medals = _fairMedal[i].ToArray(), playing = _fairPlaying[i], teeth = FairEarned(i), ready = _fairReady[i] });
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
            f.names = FairRules.Names; f.skills = FairRules.Skills; f.rules = FairRules.Rules;
        }
    }
}
