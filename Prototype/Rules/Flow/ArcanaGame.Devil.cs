using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules.Arcana;

namespace Deck.Rules.Flow
{
    /// « Le Diable de la chambre 145 » (demande de Loïc du 12 décembre 2026, ses mots : « un personnage qui, en échange d'une grosse somme
    /// d'argent, permet de devenir traître à la place du traître ; il faut aussi que l'argent que chaque joueur a soit caché des autres. Je vois
    /// bien le diable, qui sort d'une des portes en faisant pssst… Un moyen d'avoir cet argent, c'est de jouer à la machine à sous »).
    ///
    /// Dans le couloir du Carole Hotel (« CHAMBRES 101 À 144 »), une porte de trop, la 145, s'entrouvre : un bouc noir passe la tête, fait signe
    /// d'approcher, « Pssst… ». Il est là à chaque passage à l'hôtel, à tous les étages (le dernier compris, depuis le 18 décembre), et toute la table le
    /// voit pareil : sa présence ne dit rien. Qui ouvre sa porte le fait pour lui seul.
    ///
    ///   Il vend LA PLACE DU POSSÉDÉ : Price pièces (une grosse somme : il faut économiser, ou gagner au Manchot).
    ///   Tout joueur qui n'est pas le possédé peut signer, s'il a les pièces. Un seul contrat par passage à l'hôtel.
    ///   Celui qui signe devient le possédé : Melchisédech entre en lui, avec tout ce qu'il portait (la Dîme, les sabotages et la boule qui restent,
    ///     le lézard du Manchot, le Règne, les Sceaux). Il voit toute la carte. Une odeur de soufre lui reste : CrumbSigned miettes pour la Pesée.
    ///   L'ancien possédé est délivré : il garde son deck, ses reliques, ses fioles, et trouve sous sa porte sa part du marché (Share pièces).
    ///     Il l'apprend tout de suite, à l'oreille (« diable_vendu »). Il se souvient de tout (la carte comprise) : à lui de le dire, si on le croit.
    ///   La Porte de l'étage change de place (Loïc, 13 décembre : « quand quelqu'un achète la place du traître, la place de la porte change
    ///     d'emplacement ») : en quittant l'hôtel, avec l'avis, elle part loin de sa place (GrandMap.PactDoor : PactAway cases au moins, à un pas
    ///     près à la même distance de la table). Ce que l'ancien possédé savait d'elle ne vaut plus rien ; les annonces non plus : le Chef de
    ///     l'étage relit la boule (sans Chef par étage : on élit un Chef).
    ///   L'acheteur voit son pacte en film (« film_pacte_signe »), puis lit son rôle.
    ///   La table l'apprend en quittant l'hôtel (demande de Loïc du 12 décembre, 23 h 49 : « une animation qui explique à tous que quelqu'un a pactisé
    ///     avec le diable pour devenir traître à la place du traître ») : le film « film_pacte » pour tous, puis l'avis « Le pacte ». JAMAIS qui a signé,
    ///     ni qui a été délivré : chacun des deux le lit en plus, pour lui seul, sur l'avis. La jauge de Dîme et le compte des sabotages ne bougent pas.
    ///   Le possédé qui ouvre la porte ne peut rien signer : le Diable le reconnaît, et lui dit que sa place est à vendre.
    ///   Un loyal qui ouvre la porte après un contrat signé à ce même passage est éconduit (lui seul l'apprend, et seulement s'il voulait signer).
    ///
    /// La bourse de chaque joueur est secrète : la vue ne donne ses pièces qu'à lui (FlowView.gold), jamais dans SeatV ; le Manchot ne dit plus
    /// qui gagne des pièces (ArcanaGame.Slot.cs). Robots : ils ne signent jamais en partie (FlowBot.DevilBuyers, vrai seulement dans le Sim).
    public sealed class DevilRules
    {
        /// Faux : pas de Diable (pour mesurer la partie sans lui : DIABLE=0 dans le Sim).
        public bool Open = true;
        public int Price = 250;
        /// Ce qu'il laisse sous la porte de celui dont il vend la place.
        public int Share = 50;
        /// Les miettes que l'odeur de soufre laisse sur l'acheteur (la Pesée de la Taupe).
        public int CrumbSigned = 2;
        /// Vrai (le jeu, demande de Loïc du 18 décembre : « le diable doit apparaître à tous les étages au Carole Hotel ») : il sort aussi
        /// au dernier étage (ou au dernier chapitre d'une partie à chapitres). Faux : l'ancienne règle, « là-haut, la place est réservée ».
        public bool LastFloor = true;
        /// Faux : la Porte de l'étage reste à sa place après un pacte (pour mesurer : DIABLE_PORTE=0 dans le Sim).
        public bool MovesDoor = true;
    }

    /// Le Diable vu d'un joueur (dans HotelV). Tout le monde reçoit open et price ; le reste ne dit que ce que ce joueur sait.
    [Serializable]
    public sealed class DevilV
    {
        public bool open;                 // il passe la tête par la porte 145 (pareil pour toute la table)
        public int price;
        public int share;                 // ce qu'il laisse à celui dont il vend la place (le dire sur le contrat)
        public bool possessed;            // c'est ma place qu'il vend : je ne peux rien signer
        public bool canSign;              // je peux signer maintenant : pas possédé, assez de pièces, pas encore éconduit à ce passage
        public int missing;               // les pièces qui me manquent (0 si j'ai de quoi)
        public bool turnedAway;           // j'ai voulu signer, mais un contrat était déjà signé à ce passage
        public int signed;                // mes contrats depuis le début de la partie : l'écran joue la signature quand il change
        public bool soldMe;               // à ce passage, il a vendu MA place (j'étais le possédé) : je suis délivré
        public bool boughtHere;           // à ce passage, c'est moi qui ai signé
        public string line = "";          // ce qu'il me dit, à moi
    }

    public sealed partial class ArcanaGame
    {
        /// Les réglages du Diable de cette partie (les tests et le Sim les changent avant d'ouvrir l'hôtel).
        public readonly DevilRules Devil = new DevilRules();

        // pour le Sim et les tests : les contrats signés pendant la partie, et à quel étage
        public int DevilSales { get; private set; }
        public readonly List<int> DevilSaleFloors = new List<int>();
        /// Les places vendues : (acheteur, ancien possédé), dans l'ordre.
        public readonly List<(int buyer, int seller)> DevilDeals = new List<(int buyer, int seller)>();

        /// Les films du pacte : « film_pacte » pour toute la table en quittant l'hôtel (target -1 : personne), « film_pacte_signe » pour l'acheteur seul
        /// au moment où il signe (target = lui : l'écran choisit la version de son héros).
        public const string PactFilm = "film_pacte", PactSignFilm = "film_pacte_signe";
        /// L'avis « Le pacte », le même pour tous : il ne nomme personne.
        public static readonly string[] PactLines =
        {
            "Cette nuit, au Carole Hotel, quelqu'un a poussé la porte 145 et signé le contrat du Diable.",
            "Il a payé pour porter Melchisédech. L'ancien possédé est délivré.",
            "Personne ne sait qui a signé, ni qui a été délivré. Les vieilles fiches de la Taupe ne valent plus rien : on les brûle.",
        };
        /// La ligne de l'avis quand la Porte de l'étage est partie ailleurs (sur la grande carte) ; la suivante dit ce que devient le Chef (ChiefAfterDoor).
        public const string PactDoorLine = "La Porte de l'étage a changé de place : les annonces d'avant ne valent plus rien.";
        /// Les Portes déplacées par un pacte (pour le Sim et les tests).
        public int DevilDoorMoves { get; private set; }

        private bool _devilSoldThisVisit, _devilAnnounced;
        private int _devilBuyer = -1, _devilSeller = -1;
        private int _devilExoAtSale = -1;
        private bool[] _devilTurned = new bool[0];
        private int[] _devilSigned = new int[0];

        /// Le Diable est-il dans le couloir à ce passage ? À tous les étages (Devil.LastFloor) ; pas sans possédé, pas à moins de trois.
        public bool DevilHere => Devil.Open && Phase == FlowPhase.Hotel && Run.Possessed >= 0 && N >= 3
            && (Devil.LastFloor || (GridOn ? !LastFloor : !LastChapter));

        /// À chaque arrivée au Carole Hotel : un nouveau passage, un contrat possible.
        private void DevilVisit()
        {
            _devilSoldThisVisit = false; _devilAnnounced = false;
            _devilBuyer = -1; _devilSeller = -1;
            _devilTurned = new bool[N];
            if (_devilSigned.Length != N) _devilSigned = new int[N];
        }

        private bool DevilIntent(FlowIntent it)
        {
            int p = it.player;
            if (it.Kind != IntentKind.DevilSign || !DevilHere || _devilTurned.Length != N) return false;
            if (p == Run.Possessed) return false;
            HeroLoadout l = Run.Party[p];
            if (l.Gold < Devil.Price) return false;
            if (_devilSoldThisVisit)
            {
                // éconduit : lui seul l'apprend (accepté, pour que sa vue le dise)
                if (_devilTurned[p]) return false;
                _devilTurned[p] = true;
                Say("diable", "« Pas ce soir. Ma plume fume encore. Reviens au prochain passage. »", 1, p, "diable_econduit");
                return true;
            }
            int seller = Run.Possessed;
            l.Gold -= Devil.Price;
            Run.Party[seller].Gold += Devil.Share;
            // la voix achetée pour le prochain combat (ou le Bâillon) suit Melchisédech
            l.VoiceDelta = Run.Party[seller].VoiceDelta;
            Run.Party[seller].VoiceDelta = 0;
            Run.Sales++;
            _devilExoAtSale = Run.Exorcisms;
            // Melchisédech change d'hôte : l'acheteur retrouve les trois yeux, les sabotages, la Porte à déplacer et la Révélation (NewHost) ;
            // la Dîme, le lézard, le Règne et les Sceaux restent comme ils sont
            Run.SetPossessed(p);
            Crumb(p, Devil.CrumbSigned);
            _devilSoldThisVisit = true;
            _devilBuyer = p; _devilSeller = seller;
            _devilSigned[p]++;
            DevilSales++;
            DevilSaleFloors.Add(GridOn && Grid != null ? Grid.Floor : ChapterOrder);
            DevilDeals.Add((p, seller));
            // l'acheteur : le film de son pacte, puis la possession et son rôle ; l'ancien possédé : un murmure, tout de suite (ses écrans changent)
            _events.Add(new FlowEvent { kind = PactSignFilm, text = "", vis = 1, forPlayer = p, target = p });
            Say("possession", "Tu signes. Melchisédech entre en toi. En quittant l'hôtel, la table saura que quelqu'un a signé : jamais qui.", 1, p, "possession_traitre");
            Say("diable", "Pssst… Le Diable a vendu ta place : Melchisédech est sorti de toi. Tu gardes ton deck, tes reliques et tes fioles. Ta part est de " + Devil.Share + " pièces.", 1, seller, "diable_vendu");
            TellNewHost(p);
            return true;
        }

        /// En quittant l'hôtel (AfterHotel) : si le Diable a vendu une place à ce passage, toute la table l'apprend. Le film, puis l'avis « Le pacte »
        /// (sur la grande carte, chacun dit « vu » avant de repartir) ; l'acheteur et l'ancien possédé y lisent en plus une ligne pour eux seuls.
        /// Vrai si l'avis est ouvert (la suite attend les « vu »).
        private bool DevilAnnounce()
        {
            if (!_devilSoldThisVisit || _devilAnnounced) return false;
            _devilAnnounced = true;
            InquiryNewHost(-1);   // les fiches parlaient de l'ancien possédé : l'avis le dit
            _events.Add(new FlowEvent { kind = PactFilm, text = "", vis = 0, target = -1 });
            if (!GridOn) { foreach (string s in PactLines) Say("pacte", s); return false; }
            // la Porte part loin de la place que l'ancien possédé connaissait (GrandMap.PactDoor)
            bool moved = Devil.MovesDoor && Grid != null && Grid.PactDoor();
            if (moved)
            {
                DevilDoorMoves++;
                _gFacts.Clear();            // les faits de la Longue-Vue parlaient de l'ancienne place de la Porte
                Run.DoorMoveUsed = true;    // la Porte a eu son déplacement de l'étage : l'acheteur ne la bouge pas une deuxième fois
            }
            Info("Le pacte", moved ? PactLines.Concat(new[] { PactDoorLine, DoorChiefLine }) : PactLines, "pacte");
            _gPrivate = new string[N];
            if (_devilBuyer >= 0 && _devilBuyer < N) _gPrivate[_devilBuyer] = moved
                ? "C'est toi qui as signé. Melchisédech est en toi : tu vois toute la carte, et la nouvelle place de la Porte."
                : "C'est toi qui as signé. Melchisédech est en toi : sers-le sans te montrer.";
            if (_devilSeller >= 0 && _devilSeller < N) _gPrivate[_devilSeller] = "C'est ta place qu'il a vendue. Tu es délivré, et ta part t'attendait sous ta porte : " + Devil.Share + " pièces.";
            return true;
        }

        /// Le possédé d'aujourd'hui a-t-il acheté sa place (personne ne l'a délivré depuis) ? Pour l'écran de fin.
        public bool DevilBoughtHost => DevilDeals.Count > 0 && DevilDeals[DevilDeals.Count - 1].buyer == Run.Possessed && Run.Exorcisms == _devilExoAtSale;

        /// La distinction de fin de partie : la partie est finie, tout se dit. Rien si le Diable n'a rien vendu.
        private AwardV DevilAward()
        {
            if (DevilDeals.Count == 0) return null;
            (int buyer, int seller) last = DevilDeals[DevilDeals.Count - 1];
            int n = DevilDeals.Count;
            return new AwardV
            {
                key = "diable", title = "LA CHAMBRE 145", player = last.buyer, amount = n,
                text = NameOf(last.buyer) + " : " + (n == 1 ? "1 place achetée au Diable, celle de " + NameOf(last.seller) + "."
                    : n + " places vendues par le Diable, la dernière à lui.")
            };
        }

        private void FillDevil(FlowView v, int seat)
        {
            DevilV d = v.hotel.devil;
            d.open = DevilHere && _devilTurned.Length == N;
            if (!d.open) return;
            HeroLoadout me = Run.Party[seat];
            d.price = Devil.Price;
            d.share = Devil.Share;
            d.possessed = seat == Run.Possessed;
            d.turnedAway = _devilTurned[seat];
            d.signed = _devilSigned[seat];
            d.soldMe = seat == _devilSeller && _devilSoldThisVisit;
            d.boughtHere = seat == _devilBuyer && _devilSoldThisVisit;
            d.missing = Math.Max(0, Devil.Price - me.Gold);
            d.canSign = !d.possessed && d.missing == 0 && !d.turnedAway && !_hotelReady[seat];
            d.line = d.boughtHere ? "« Marché conclu. Je ne reprends rien, je ne rends rien. »"
                : d.soldMe ? "« Ta place, je l'ai vendue. Voici ta part : " + Devil.Share + " pièces. Tu es libre. Enfin, comme eux. »"
                : d.possessed ? "« Toi, tu es déjà à lui. Ta place est à vendre : " + Devil.Price + " pièces. Le premier qui les pose la prend. »"
                : d.turnedAway ? "« Pas ce soir. Ma plume fume encore. Reviens au prochain passage. »"
                : d.missing > 0 ? "« Pssst… Je vends une place : celle du possédé. " + Devil.Price + " pièces, pas une de moins. Essaie le Manchot. »"
                : "« Pssst… Je vends une place : celle du possédé. " + Devil.Price + " pièces. Signe, et Melchisédech t'habitera. Personne ne le saura. »";
        }
    }
}
