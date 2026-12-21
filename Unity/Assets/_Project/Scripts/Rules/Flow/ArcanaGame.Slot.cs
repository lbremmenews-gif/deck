using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules.Arcana;

namespace Deck.Rules.Flow
{
    /// « Le Manchot » : la machine à sous du hall du Carole Hotel (demande de Loïc du 10 décembre : « une machine à sous au Carole Hotel
    /// pour parier son argent »). Un ange à qui il ne reste qu'un bras ; la Taupe l'a branché dans le hall. On glisse une pièce, on lui
    /// serre la main (c'est le levier), ses trois roues tournent. Le tirage se décide ici, chez l'hôte : l'écran déroule les roues sur le résultat.
    ///
    ///   trois Yeux      LA CAGNOTTE : 250 pièces, toujours, une fois sur cent. Juste le prix de la place du possédé chez le Diable de la
    ///                   chambre 145 (Loïc, 13 décembre : « je veux que la cagnotte du manchot soit de 250 exactement, ce qui permettrait
    ///                   d'acheter la place du possédé auprès du Diable »). Elle ne grossit plus avec les mises perdues.
    ///   trois Fez       50 pièces
    ///   trois Terres    30 pièces (la terre est plate : tout glisse vers toi)
    ///   trois Fioles    une fiole au hasard (poches pleines : la Taupe la rachète 25 pièces)
    ///   trois Pains     +5 PV, et des miettes sur la chemise (une miette pour la Pesée de la Taupe, au vu de tous)
    ///   trois Lézards   il mord : −5 PV (jamais en dessous de 1)
    ///   deux pareils    la pièce revient
    ///
    /// Quinze tirages par passage et par joueur (cinq avant le 19 décembre). En moyenne la machine rend un peu moins qu'elle ne prend (environ 94 pièces sur 100, cagnotte,
    /// fioles et PV comptés) : un jeu, pas une rente.
    /// Les PV gagnés au pain et perdus au lézard s'annulent en moyenne : la vie reste rare (décision de Loïc du 8 décembre).
    ///
    /// Le possédé y joue comme tout le monde. Une fois par partie, en secret et gratuitement, il peut glisser un lézard dans la machine :
    /// le prochain qui tire le bras (n'importe qui, lui compris) est mordu, et toute la table l'apprend (« Quelqu'un avait glissé un lézard »),
    /// pas qui. Ça laisse des miettes sur le possédé. Tant que le lézard attend, le bout de sa queue dépasse du bac à pièces : qui regarde bien le voit.
    public sealed class SlotRules
    {
        /// Les six symboles des roues, dans l'ordre des codes (le jeu dessine Resources/Ui/manchot_<symbole>).
        public static readonly string[] Symbols = { "oeil", "fez", "terre", "fiole", "pain", "lezard" };
        public static readonly string[] Plural = { "trois yeux", "trois fez", "trois terres plates", "trois fioles", "trois pains", "trois lézards" };
        public const int Oeil = 0, Fez = 1, Terre = 2, Fiole = 3, Pain = 4, Lezard = 5;
        public const int CrumbPain = 1, CrumbRig = 2;

        /// Faux : pas de machine dans le hall (pour mesurer la partie sans elle : MANCHOT=0 dans le Sim).
        public bool Open = true;
        public int Stake = 10;
        public int PullsPerVisit = 15;   // Loïc, 19 décembre : « je veux que tu passes à 15 tirs de manchot sur la machine à sous » (5 avant)
        /// La cagnotte : 250 pièces, le prix de la place du possédé (DevilRules.Price ; Loïc, 13 décembre). Les deux vont ensemble.
        public int PotStart = 250;
        /// Ce qu'une mise perdue met dans la cagnotte : rien depuis le 13 décembre, elle vaut toujours 250 (avant : 5, partant de 50 ;
        /// le Sim peut la refaire grossir avec MANCHOT_NOURRIT).
        public int PotFeed = 0;
        public int FezGold = 50, TerreGold = 30, FioleGold = 25, PainHp = 5, LezardHp = 5;
        /// Tirage pour mille : la cagnotte, trois fez, trois terres, trois fioles, trois pains, trois lézards, une paire ; le reste : rien.
        /// Trois yeux : 10 pour mille depuis que la cagnotte vaut 250 (à 18, comme avant, la machine aurait rendu 114 pièces sur 100).
        public int WJackpot = 10, WFez = 30, WTerre = 50, WFiole = 40, WPain = 40, WLezard = 40, WPair = 290;
    }

    /// Le Manchot vu d'un joueur (dans HotelV). La cagnotte, la queue du lézard et les nouvelles sont publiques ; le reste est à moi.
    [Serializable]
    public sealed class SlotV
    {
        public bool open;                 // la machine est dans le hall (phase Hotel)
        public int stake;                 // prix d'un tirage
        public int pot;                   // la cagnotte (publique)
        public int pullsLeft;             // tirages qu'il me reste à ce passage
        public int pullsMax;
        public int serial;                // mes tirages depuis le début de la partie : l'écran déroule les roues quand il change
        public int[] reels = new int[0];  // mon dernier tirage : trois symboles (SlotRules.Symbols), vide avant le premier
        public string outcome = "";       // mon dernier tirage : rien, paire, cagnotte, fez, terre, fiole, pain, lezard, piege
        public int gold;                  // pièces reçues à mon dernier tirage (ma pièce rendue, une cagnotte, un gain, une fiole rachetée)
        public int hp;                    // PV gagnés (+) ou perdus (−) à mon dernier tirage
        public string fiole = "";         // la fiole tombée dans le bac (id), vide sinon
        public string text = "";          // la phrase de mon dernier tirage
        public bool tail;                 // un lézard attend dans la machine : le bout de sa queue dépasse du bac (public, discret)
        public bool canRig;               // possédé seulement : il peut encore glisser un lézard (une fois par partie)
        public int newsSerial;            // le dernier grand moment au Manchot, pour toute la table : la cagnotte, un triple, une morsure
        public string news = "";
        public string newsKind = "";      // cagnotte, gain, lezard, piege
        public int newsPlayer = -1;       // qui (moi seul le sais quand c'est un gain en pièces : -1 chez les autres)
        public int newsSymbol = -1;       // le symbole du triple
        public int tablePulls;            // tirages de toute la table depuis le début de la partie (la machine du hall clignote quand il bouge)
        // le tableau des gains peint à côté de la machine (les réglages de la partie, pour que l'écran dise les vrais chiffres)
        public int fezGold, terreGold, fioleGold, painHp, lezardHp;
    }

    public sealed partial class ArcanaGame
    {
        /// Les réglages du Manchot de cette partie (les tests et le Sim les changent avant d'ouvrir l'hôtel).
        public readonly SlotRules Slot = new SlotRules();

        // pour le Sim : ce que la machine a fait pendant la partie
        public int SlotPulls { get; private set; }
        public int SlotJackpots { get; private set; }
        public int SlotJackpotGold { get; private set; }
        public int SlotBites { get; private set; }
        public int SlotRigBites { get; private set; }
        public int SlotRigs { get; private set; }
        public int SlotGoldIn { get; private set; }
        public int SlotGoldOut { get; private set; }

        private int _slotPot = -1;
        private int[] _slotPulls = new int[0];
        private int[] _slotSerial = new int[0];
        private int[][] _slotReels = new int[0][];
        private string[] _slotOutcome = new string[0], _slotText = new string[0], _slotFiole = new string[0];
        private int[] _slotGold = new int[0], _slotHp = new int[0];
        private bool _slotRigged, _slotRigUsed;
        private int _slotNewsSerial, _slotNewsPlayer = -1, _slotNewsSymbol = -1, _slotTablePulls;
        private string _slotNews = "", _slotNewsKind = "";
        // la nouvelle d'un gain en pièces ne dit pas qui : la bourse de chacun est secrète (demande de Loïc du 12 décembre, avec le Diable)
        private bool _slotNewsAnon;

        /// Pour les tests et les captures : ouvre le Carole Hotel tout de suite (soin de la chambre compris).
        public void ForceHotel() { if (Started && Phase != FlowPhase.Over && Phase != FlowPhase.Bag) StartHotel(false); }

        /// Pour les tests : la cagnotte actuelle, et si un lézard attend dans la machine.
        public int SlotPot => _slotPot < 0 ? Slot.PotStart : _slotPot;
        public bool SlotRigged => _slotRigged;

        /// À chaque arrivée au Carole Hotel : chacun a de nouveau ses tirages. La cagnotte et le lézard restent d'un passage à l'autre.
        private void SlotVisit()
        {
            if (_slotPot < 0) _slotPot = Slot.PotStart;
            if (_slotSerial.Length != N)
            {
                _slotSerial = new int[N];
                _slotReels = Enumerable.Range(0, N).Select(_ => new int[0]).ToArray();
                _slotOutcome = Enumerable.Repeat("", N).ToArray();
                _slotText = Enumerable.Repeat("", N).ToArray();
                _slotFiole = Enumerable.Repeat("", N).ToArray();
                _slotGold = new int[N];
                _slotHp = new int[N];
            }
            _slotPulls = new int[N];
        }

        private bool SlotIntent(FlowIntent it)
        {
            int p = it.player;
            if (!Slot.Open || _slotPulls.Length != N) return false;
            if (it.Kind == IntentKind.SlotRig)
            {
                if (p != Run.Possessed || _slotRigUsed || _slotRigged) return false;
                _slotRigUsed = true;
                _slotRigged = true;
                SlotRigs++;
                Crumb(p, SlotRules.CrumbRig);
                Say("manchot", "Un lézard dans le Manchot : le prochain qui tire le bras sera mordu. Pas toi.", 1, p);
                return true;
            }
            if (it.Kind != IntentKind.SlotPull) return false;
            HeroLoadout l = Run.Party[p];
            if (_slotPulls[p] >= Slot.PullsPerVisit || l.Gold < Slot.Stake) return false;
            l.Gold -= Slot.Stake;
            _slotPulls[p]++;
            _slotSerial[p]++;
            _slotTablePulls++;
            SlotPulls++;
            SlotGoldIn += Slot.Stake;
            SlotPull(p, l);
            return true;
        }

        /// Un tirage : la machine choisit d'abord ce qui arrive, puis les roues qui vont avec (deux pareils : l'intrus est ailleurs ; rien : trois différents).
        private void SlotPull(int p, HeroLoadout l)
        {
            string who = l.Name;
            string arm = l.LostArm ? "Tu tires de la patte qui te reste. " : "";
            int max = Run.MaxHpOf(p);
            int gold = 0, hp = 0, sym = -1;
            string outcome, text, fiole = "", news = null, newsKind = "";
            bool anon = false;   // un gain en pièces : la table l'entend, elle ne sait pas qui
            int[] reels;
            if (_slotRigged)
            {
                // le lézard du possédé : trois lézards, quoi qu'il arrive
                _slotRigged = false;
                sym = SlotRules.Lezard; reels = new[] { sym, sym, sym };
                hp = -Math.Min(Slot.LezardHp, Math.Max(0, l.Hp - 1));
                l.Hp += hp;
                _slotPot += Slot.PotFeed;
                outcome = "piege";
                text = "Un lézard était caché dans la machine. Quelqu'un l'y avait glissé. Il te mord la patte : " + hp + " PV.";
                news = "Quelqu'un avait glissé un lézard dans le Manchot. Il mord " + who + " : " + hp + " PV.";
                newsKind = "piege";
                SlotBites++; SlotRigBites++;
            }
            else
            {
                int r = Rng.Next(1000), acc = 0;
                int code;
                if (r < (acc += Slot.WJackpot)) code = SlotRules.Oeil;
                else if (r < (acc += Slot.WFez)) code = SlotRules.Fez;
                else if (r < (acc += Slot.WTerre)) code = SlotRules.Terre;
                else if (r < (acc += Slot.WFiole)) code = SlotRules.Fiole;
                else if (r < (acc += Slot.WPain)) code = SlotRules.Pain;
                else if (r < (acc += Slot.WLezard)) code = SlotRules.Lezard;
                else if (r < (acc += Slot.WPair)) code = -1;    // deux pareils
                else code = -2;                                 // rien
                if (code >= 0)
                {
                    sym = code; reels = new[] { sym, sym, sym };
                    switch (code)
                    {
                        case SlotRules.Oeil:
                            gold = _slotPot; _slotPot = Slot.PotStart;
                            outcome = "cagnotte";
                            text = "TROIS YEUX. Le Manchot te regarde de tous ses yeux, puis il vomit la cagnotte : +" + gold + " pièces."
                                // de quoi signer chez le Diable, s'il est là et qu'on n'est pas déjà à lui
                                + (DevilHere && p != Run.Possessed && gold >= Devil.Price ? " Pile le prix d'une signature, chambre 145." : "");
                            news = "Quelqu'un tire le bras du Manchot : TROIS YEUX. La cagnotte tombe, " + gold + " pièces. Pour qui ? Il ne le dit pas.";
                            anon = true;
                            newsKind = "cagnotte";
                            SlotJackpots++; SlotJackpotGold += gold;
                            break;
                        case SlotRules.Fez:
                            gold = Slot.FezGold; outcome = "fez";
                            text = "Trois fez. La loge paie bien : +" + gold + " pièces.";
                            news = "Trois fez au Manchot : quelqu'un empoche " + gold + " pièces.";
                            anon = true;
                            newsKind = "gain";
                            break;
                        case SlotRules.Terre:
                            gold = Slot.TerreGold; outcome = "terre";
                            text = "Trois terres plates. Rien ne roule, tout glisse vers toi : +" + gold + " pièces.";
                            news = "Trois terres plates au Manchot : quelqu'un empoche " + gold + " pièces.";
                            anon = true;
                            newsKind = "gain";
                            break;
                        case SlotRules.Fiole:
                            {
                                outcome = "fiole";
                                _slotPot += Slot.PotFeed;
                                Fiole f = Run.RandomFiole();
                                if (f != null && Run.AddFiole(p, f.Id))
                                {
                                    fiole = f.Id;
                                    text = "Trois fioles. Une vraie tombe dans le bac : " + f.Name + ".";
                                    news = who + " : trois fioles au Manchot. Une fiole tombe dans le bac.";
                                }
                                else
                                {
                                    gold = Slot.FioleGold;
                                    text = "Trois fioles. Tes poches sont pleines : la Taupe te rachète la fiole, +" + gold + " pièces.";
                                    news = "Trois fioles au Manchot, revendues à la Taupe : quelqu'un empoche " + gold + " pièces.";
                                    anon = true;
                                }
                                newsKind = "gain";
                                break;
                            }
                        case SlotRules.Pain:
                            hp = Math.Max(0, Math.Min(Slot.PainHp, max - l.Hp));
                            l.Hp += hp;
                            _slotPot += Slot.PotFeed;
                            Crumb(p, SlotRules.CrumbPain);
                            outcome = "pain";
                            text = hp > 0 ? "Trois pains. Une tartine tiède sort de la fente : +" + hp + " PV. Des miettes sur ta chemise."
                                          : "Trois pains. Une tartine tiède. Tu n'avais pas faim, tu la manges quand même.";
                            news = who + " : trois pains au Manchot. Une tartine" + (hp > 0 ? ", +" + hp + " PV." : ".");
                            newsKind = "gain";
                            break;
                        default:
                            hp = -Math.Min(Slot.LezardHp, Math.Max(0, l.Hp - 1));
                            l.Hp += hp;
                            _slotPot += Slot.PotFeed;
                            outcome = "lezard";
                            text = "Trois lézards. Il te mord la patte : " + hp + " PV. Ils sont partout.";
                            news = who + " : trois lézards au Manchot. Il le mord, " + hp + " PV.";
                            newsKind = "lezard";
                            SlotBites++;
                            break;
                    }
                }
                else if (code == -1)
                {
                    sym = Rng.Next(SlotRules.Symbols.Length);
                    int odd = (sym + 1 + Rng.Next(SlotRules.Symbols.Length - 1)) % SlotRules.Symbols.Length;
                    int at = Rng.Next(3);
                    reels = new[] { sym, sym, sym };
                    reels[at] = odd;
                    gold = Slot.Stake;
                    outcome = "paire";
                    text = sym == SlotRules.Oeil ? "Deux yeux. Le troisième regardait ailleurs. Il te rend ta pièce."
                                                 : "Deux pareils. Il te rend ta pièce. Elle est tiède.";
                }
                else
                {
                    int a = Rng.Next(6), b = (a + 1 + Rng.Next(5)) % 6, c;
                    do c = Rng.Next(6); while (c == a || c == b);
                    reels = new[] { a, b, c };
                    _slotPot += Slot.PotFeed;
                    outcome = "rien";
                    string[] nothing =
                    {
                        "Rien. Le Manchot avale ta pièce et fait un petit bruit content.",
                        "Rien. Ses roues s'arrêtent. Ses yeux aussi.",
                        "Rien. Derrière le comptoir, la Taupe compte au toucher.",
                        "Rien. Quelque part dans la machine, quelque chose digère.",
                        "Rien. Ta pièce file droit dans la poche de la Taupe."
                    };
                    text = nothing[_slotSerial[p] % nothing.Length];
                }
            }
            l.Gold += gold;
            SlotGoldOut += gold;
            _slotReels[p] = reels;
            _slotOutcome[p] = outcome;
            _slotText[p] = arm + text;
            _slotGold[p] = gold;
            _slotHp[p] = hp;
            _slotFiole[p] = fiole;
            if (news != null)
            {
                _slotNewsSerial++;
                _slotNews = news; _slotNewsKind = newsKind; _slotNewsPlayer = p; _slotNewsSymbol = sym; _slotNewsAnon = anon;
                Say("manchot", news, 0, -1, newsKind);
            }
        }

        private void FillSlot(FlowView v, int seat)
        {
            SlotV s = v.hotel.slot;
            s.open = Slot.Open && Phase == FlowPhase.Hotel && _slotPulls.Length == N;
            if (!s.open) return;
            s.stake = Slot.Stake;
            s.pot = _slotPot;
            s.pullsMax = Slot.PullsPerVisit;
            s.pullsLeft = Math.Max(0, Slot.PullsPerVisit - _slotPulls[seat]);
            s.serial = _slotSerial[seat];
            s.reels = _slotReels[seat].ToArray();
            s.outcome = _slotOutcome[seat];
            s.gold = _slotGold[seat];
            s.hp = _slotHp[seat];
            s.fiole = _slotFiole[seat];
            s.text = _slotText[seat];
            s.tail = _slotRigged;
            s.canRig = seat == Run.Possessed && !_slotRigUsed && !_slotRigged;
            s.newsSerial = _slotNewsSerial;
            s.news = _slotNews;
            s.newsKind = _slotNewsKind;
            s.newsPlayer = _slotNewsAnon && _slotNewsPlayer != seat ? -1 : _slotNewsPlayer;   // un gain en pièces : seul le gagnant sait que c'est lui
            s.newsSymbol = _slotNewsSymbol;
            s.tablePulls = _slotTablePulls;
            s.fezGold = Slot.FezGold; s.terreGold = Slot.TerreGold; s.fioleGold = Slot.FioleGold; s.painHp = Slot.PainHp; s.lezardHp = Slot.LezardHp;
        }
    }
}
