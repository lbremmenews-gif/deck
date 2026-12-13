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
    ///   Il vend LA PLACE DE CHEF DE L'ÉTAGE : Price pièces. Tout joueur qui n'est pas le Chef peut l'acheter, le possédé compris (le cochon
    ///     ne demande rien à personne : il compte). Un seul coup d'État par passage à l'hôtel.
    ///   L'acheteur devient Chef tout de suite, pour le reste de l'étage (un Conclave peut encore le faire tomber). Il se couronne lui-même.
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

        private bool _suiteSold, _gSuiteNews;
        private int _suiteBuyer = -1, _suiteDeposed = -1;

        /// La Suite reçoit-elle à ce passage ? Sur la grande carte avec un Chef par étage, à trois au moins, un Chef en place.
        public bool SuiteHere => Suite.Open && Phase == FlowPhase.Hotel && ChiefPerFloor && N >= 3 && Grid.Chief >= 0 && !_hotelBetween && !_gInFinal;

        /// À chaque arrivée au Carole Hotel : une couronne à vendre.
        private void SuiteVisit()
        {
            _suiteSold = false;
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
            _gSuiteNews = true;
            SuiteSales++;
            if (p == Run.Possessed) SuitePossessedBuys++;
            SuiteSaleFloors.Add(Grid.Floor);
            SuiteDeals.Add((p, old));
            Say("suite", "Napoléon te tend la couronne sur son coussin. Tu te la poses toi-même. Te voilà Chef de l'étage, jusqu'à la Porte.", 1, p, "suite_achat");
            Say("suite", "Un groom glisse une enveloppe sous ta porte : « Votre couronne a été vendue. Voici votre parachute doré : " + Suite.Share + " pièces. Le Président vous remercie de vos services. »", 1, old, "suite_dechu");
            return true;
        }

        /// En revenant sur la carte (GridResume) : si la Suite a vendu la couronne à ce passage, toute la table l'apprend. Vrai si l'avis est ouvert.
        private bool SuiteNews()
        {
            if (!_gSuiteNews) return false;
            _gSuiteNews = false;
            if (_suiteBuyer < 0 || _suiteDeposed < 0 || N < 2) return false;
            Info("Coup d'État", new[]
            {
                NameOf(_suiteBuyer) + " a poussé la porte de la Suite présidentielle et payé " + Suite.Price + " pièces à Napoléon : il est Chef de l'étage, jusqu'à la Porte.",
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
            s.boughtHere = _suiteSold && seat == _suiteBuyer;
            s.deposedMe = _suiteSold && seat == _suiteDeposed;
            s.missing = Math.Max(0, Suite.Price - me.Gold);
            s.canBuy = !s.isChief && !s.sold && s.missing == 0 && !_hotelReady[seat];
            s.line = s.boughtHere ? "« Couronnez-vous. Là. Magnifique. Dehors, ils vont vous adorer. Ou vous haïr : c'est pareil, ça s'appelle gouverner. »"
                : s.deposedMe ? "« Votre couronne ? Vendue. Ne faites pas cette tête : voici votre parachute doré, " + Suite.Share + " pièces. Le Président vous remercie de vos services. »"
                : s.isChief ? "« Vous êtes déjà Chef. Fermez la porte en sortant, vous laissez entrer le peuple. »"
                : s.sold ? "« Complet. La couronne est partie ce soir. Repassez à l'étage suivant : elles reviennent toujours. »"
                : s.missing > 0 ? "« " + Suite.Price + " pièces, mon ami. La démocratie a un prix, et c'est celui-là. Le Manchot, en bas, est très généreux avec les futurs Chefs. »"
                : "« Entrez, entrez. Tous les animaux sont égaux ; certains sont Chefs. " + Suite.Price + " pièces, et la couronne de l'étage est à vous, tout de suite. Vous vous la poserez vous-même : ça se fait, chez moi. »";
        }
    }
}
