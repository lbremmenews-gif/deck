using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules.Arcana;

namespace Deck.Rules.Flow
{
    /// « La Suite présidentielle » du Carole Hotel (demande de Loïc du 13 décembre 2026 au soir, ses mots : « ajoutons dans le Carole Hotel la
    /// possibilité, en payant cher aussi, comme pour le Diable, de pouvoir devenir le chef ; étonne-moi pour le choix de ce personnage, je veux
    /// que tu sois créatif et fun »).
    ///
    /// Tout au bout du couloir, après la 145, une double porte dorée qui s'écaille et un tapis rouge mangé aux mites : la Suite présidentielle.
    /// Quand on passe devant, une fanfare de mirliton crachote derrière la porte. Dedans, NAPOLÉON : un cochon rose en peignoir de soie, dans une
    /// baignoire à pattes de lion pleine de bulletins de vote, cigare au groin, une couronne en carton doré posée sur un coussin. Aux murs, ses
    /// portraits officiels, tous de lui, et des affiches « VOTEZ POUR VOUS » ; sur la commode, une urne transparente pleine de bulletins tous
    /// pareils ; au revers du peignoir, un pin's en pyramide avec un œil. « Président à vie » de l'hôtel : personne ne se souvient de l'avoir élu.
    /// Sa devise, brodée sur le peignoir : « Tous les animaux sont égaux. Certains sont Chefs. »
    ///
    ///   Il vend LA PLACE DE CHEF : Price pièces. Tout joueur qui n'est pas le Chef peut l'acheter, le possédé compris (le cochon
    ///     ne demande rien à personne : il compte).
    ///   Demande de Loïc du 19 décembre 2026 (ses mots : « quand on achète la place de chef, c'est pour toute la partie », et « je veux que
    ///     celui qui achète le fait d'être chef auprès de Napoléon ait ce genre de chapeau-là de Napoléon sur sa tête, comme tu l'as fait pour
    ///     le Fez ») : SuiteRules.ForLife. L'acheteur est CHEF À VIE (ArcanaGame.ChiefForLife) : plus d'élection aux étages suivants, plus de
    ///     Chef remplacé pour lenteur (la boule parle à sa place, et dit vrai), et Napoléon n'a plus rien à vendre de toute la partie.
    ///     Il lui pose son bicorne sur la tête : SeatV.bicorne et FlowView.bicorne, vus de tous jusqu'à la fin, comme le Fez.
    ///     Dès l'achat, plus de Conclave (CloseConclaves) : leurs cases deviennent des Curiosités (ArcanaGame.Curios.cs).
    ///   Le Chef déchu touche un parachute doré (Share pièces) et l'apprend tout de suite, à l'oreille.
    ///   Toute la table l'apprend en revenant sur la carte, avec le nom de l'acheteur (le Chef se voit toujours) : l'avis « Coup d'État ».
    ///     Pourquoi payer si cher pour lire une boule ? À la table d'en juger : un loyal qui chasse un Chef douteux, ou le possédé qui veut la boule.
    ///   Seulement sur la grande carte avec un Chef par étage, à trois joueurs au moins, quand un Chef est en place.
    ///
    /// Robots : ils n'achètent jamais en partie (FlowBot.SuiteBuyers, vrai seulement dans le Sim : un loyal chasse un Chef pris à mentir, le
    /// possédé prend la couronne quand il en a les moyens).
    public sealed class SuiteRules
    {
        /// Faux : pas de Suite présidentielle (pour mesurer : SUITE=0 dans le Sim).
        public bool Open = true;
        /// Le prix du Diable : une grosse somme (au 2e étage, la moitié des joueurs ne l'a pas en arrivant à l'hôtel).
        public int Price = 250;
        /// Le parachute doré du Chef déchu.
        public int Share = 50;
        /// Loïc, 19 décembre : la place achetée vaut pour toute la partie (Chef à vie, bicorne sur la tête). Faux : l'ancien essai (pour l'étage).
        public bool ForLife = true;
    }

    /// La Suite présidentielle vue d'un joueur (dans HotelV). Tout le monde reçoit open, price, share et chief.
    [Serializable]
    public sealed class SuiteV
    {
        public bool open;                 // la Suite reçoit à ce passage (pareil pour toute la table)
        public int price;
        public int share;                 // le parachute doré du Chef déchu (le dire sur l'écran)
        public int chief = -1;            // le Chef de l'étage, celui dont il vend la place
        public bool isChief;              // je suis le Chef : rien à acheter
        public bool canBuy;               // je peux acheter maintenant : pas Chef, assez de pièces, couronne pas encore vendue à ce passage
        public int missing;               // les pièces qui me manquent (0 si j'ai de quoi)
        public bool sold;                 // la couronne est déjà partie à ce passage
        public bool boughtHere;           // à ce passage, c'est moi qui l'ai achetée
        public bool deposedMe;            // à ce passage, c'est ma couronne qu'il a vendue
        public string line = "";          // ce que Napoléon me dit, à moi
        public bool forLife;              // la place se vend pour toute la partie (le dire sur l'écran : « CHEF À VIE »)
        public int lifeChief = -1;        // le Chef à vie, s'il y en a un (il porte le bicorne) : la Suite n'a alors plus rien à vendre
    }

    public sealed partial class ArcanaGame
    {
        /// Les réglages de la Suite présidentielle de cette partie (les tests et le Sim les changent avant d'ouvrir l'hôtel).
        public readonly SuiteRules Suite = new SuiteRules();

        /// Le nom du cochon, pour les écrans et les bulles.
        public const string SuiteHost = "Napoléon";

        // pour le Sim et les tests
        public int SuiteSales { get; private set; }
        public int SuitePossessedBuys { get; private set; }
        public readonly List<int> SuiteSaleFloors = new List<int>();
        /// Les couronnes vendues : (acheteur, Chef déchu), dans l'ordre.
        public readonly List<(int buyer, int deposed)> SuiteDeals = new List<(int buyer, int deposed)>();

        /// Le Chef à vie : celui qui a acheté la place à Napoléon (-1 : personne). Il porte le bicorne jusqu'à la fin de la partie.
        public int ChiefForLife { get; private set; } = -1;

        private bool _suiteSold, _gSuiteNews;
        private int _suiteBuyer = -1, _suiteDeposed = -1;

        /// La Suite reçoit-elle à ce passage ? Sur la grande carte avec un Chef par étage, à trois au moins, un Chef en place.
        public bool SuiteHere => Suite.Open && Phase == FlowPhase.Hotel && ChiefPerFloor && N >= 3 && Grid.Chief >= 0 && !_hotelBetween && !_gInFinal;

        /// À chaque arrivée au Carole Hotel : une couronne à vendre.
        private void SuiteVisit()
        {
            _suiteSold = ChiefForLife >= 0;   // la place d'un Chef à vie ne se revend pas
            _suiteBuyer = -1; _suiteDeposed = -1;
        }

        private bool SuiteIntent(FlowIntent it)
        {
            int p = it.player;
            if (it.Kind != IntentKind.SuiteBuy || !SuiteHere || _suiteSold || p == Grid.Chief) return false;
            HeroLoadout l = Run.Party[p];
            if (l.Gold < Suite.Price) return false;
            int old = Grid.Chief;
            l.Gold -= Suite.Price;
            Run.Party[old].Gold += Suite.Share;
            Grid.Appoint(p); Chief = p;
            _suiteSold = true; _suiteBuyer = p; _suiteDeposed = old;
            if (Suite.ForLife) { ChiefForLife = p; CloseConclaves(); }
            _gSuiteNews = true;
            SuiteSales++;
            if (p == Run.Possessed) SuitePossessedBuys++;
            SuiteSaleFloors.Add(Grid.Floor);
            SuiteDeals.Add((p, old));
            Say("suite", Suite.ForLife ? "Napoléon ôte son bicorne et te le pose sur la tête. Te voilà Chef à vie : jusqu'à la fin de la partie."
                : "Napoléon te tend la couronne sur son coussin. Tu te la poses toi-même. Te voilà Chef de l'étage, jusqu'à la Porte.", 1, p, "suite_achat");
            Say("suite", "Un groom glisse une enveloppe sous ta porte : « Votre place a été vendue. Voici votre parachute doré : " + Suite.Share + " pièces. Le Président vous remercie de vos services. »", 1, old, "suite_dechu");
            return true;
        }

        /// En revenant sur la carte (GridResume) : si la Suite a vendu la couronne à ce passage, toute la table l'apprend. Vrai si l'avis est ouvert.
        private bool SuiteNews()
        {
            if (!_gSuiteNews) return false;
            _gSuiteNews = false;
            if (_suiteBuyer < 0 || _suiteDeposed < 0 || N < 2) return false;
            Info("Coup d'État", Suite.ForLife ? new[]
            {
                NameOf(_suiteBuyer) + " a payé " + Suite.Price + " pièces à Napoléon, qui lui a posé son bicorne sur la tête : Chef à vie.",
                "Plus d'élection : il lira la boule jusqu'à la fin de la partie. " + NameOf(_suiteDeposed) + " touche " + Suite.Share + " pièces de parachute doré.",
                "Pourquoi payer si cher pour lire une boule ? À vous de voir.",
            } : new[]
            {
                NameOf(_suiteBuyer) + " a poussé la porte de la Suite présidentielle et payé " + Suite.Price + " pièces à Napoléon : nouveau Chef de l'étage, jusqu'à la Porte.",
                NameOf(_suiteDeposed) + " perd sa couronne, et touche un parachute doré de " + Suite.Share + " pièces.",
                "Pourquoi payer si cher pour lire une boule ? À vous de voir.",
            }, "coup_d_etat");
            return true;
        }

        private void FillSuite(FlowView v, int seat)
        {
            SuiteV s = v.hotel.suite;
            s.open = SuiteHere;
            if (!s.open) return;
            HeroLoadout me = Run.Party[seat];
            s.price = Suite.Price;
            s.share = Suite.Share;
            s.chief = Grid.Chief;
            s.isChief = seat == Grid.Chief;
            s.sold = _suiteSold;
            s.forLife = Suite.ForLife; s.lifeChief = ChiefForLife;
            s.boughtHere = _suiteSold && seat == _suiteBuyer;
            s.deposedMe = _suiteSold && seat == _suiteDeposed;
            s.missing = Math.Max(0, Suite.Price - me.Gold);
            s.canBuy = !s.isChief && !s.sold && s.missing == 0 && !_hotelReady[seat];
            bool life = Suite.ForLife;
            s.line = s.boughtHere ? (life ? "« Mon bicorne vous va mieux qu'à moi. Chef à vie ! Dehors, ils vont vous adorer. Ou vous haïr : c'est pareil, ça s'appelle régner. »"
                    : "« Couronnez-vous. Là. Magnifique. Dehors, ils vont vous adorer. Ou vous haïr : c'est pareil, ça s'appelle gouverner. »")
                : s.deposedMe ? "« Votre place ? Vendue. Ne faites pas cette tête : voici votre parachute doré, " + Suite.Share + " pièces. Le Président vous remercie de vos services. »"
                : life && ChiefForLife == seat ? "« Sire ! Gardez le bicorne, il vous va. Et fermez la porte : vous laissez entrer le peuple. »"
                : life && ChiefForLife >= 0 ? "« Complet. J'ai vendu mon bicorne, et il n'y en avait qu'un. Adressez-vous au Chef à vie : c'est lui, là, avec mon chapeau. »"
                : s.isChief ? "« Vous êtes déjà Chef. Fermez la porte en sortant, vous laissez entrer le peuple. »"
                : s.sold ? "« Complet. La couronne est partie ce soir. Repassez à l'étage suivant : elles reviennent toujours. »"
                : s.missing > 0 ? "« " + Suite.Price + " pièces, l'ami. " + (life ? "Un trône à vie a un prix, et c'est celui-là." : "La démocratie a un prix, et c'est celui-là.") + " Le Manchot, en bas, est très généreux avec les futurs Chefs. »"
                : life ? "« Entrez, entrez. Tous les animaux sont égaux ; certains sont Chefs. " + Suite.Price + " pièces, et vous êtes Chef à vie : plus jamais d'élection. Je vous donne même mon bicorne. »"
                : "« Entrez, entrez. Tous les animaux sont égaux ; certains sont Chefs. " + Suite.Price + " pièces, et la couronne de l'étage est à vous, tout de suite. Vous vous la poserez vous-même : ça se fait, chez moi. »";
        }
    }
}
