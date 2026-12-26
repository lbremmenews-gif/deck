using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules.Arcana;

namespace Deck.Rules.Flow
{
    // ===================================================================================================
    // « Le Chef tranche » et « Je conteste ! » (idées proposées à Loïc le 13 décembre 2026 au soir, pour mettre plus de « traître contre
    // gentils » dans la carte ; sa réponse : « aller met ça »).
    //
    //   Le Chef tranche (GrandMapRules.ChiefDecides, vrai dans FlowOptions.GrandMap()) : plus de vote de direction. Le Chef de l'étage
    //     choisit seul où va la table ; les autres parlent au vocal, tracent au feutre, et jugent. Le possédé garde ses coups pendant ce temps
    //     (yeux, sabotages, « Déplacer la Porte »). Un Chef trop lent à choisir (RouteSeconds) est remplacé, comme à la boule (BallTimeout).
    //   Je conteste ! (GrandMapRules.Contest) : une fois par étage pour toute la table, un joueur qui n'est pas le Chef conteste le nombre de
    //     pas qu'il vient d'annoncer. La boule s'affiche pour tous : on lit ce qu'elle lui avait montré.
    //       Le Chef a menti : il perd sa place, on élit un autre Chef pour l'étage, sans lui (il ne peut pas être réélu tout de suite).
    //       Le Chef a dit vrai : celui qui a contesté perd ContestHurt PV (jamais en dessous de 1).
    //     Une boule troublée par le possédé montre ce qu'elle a montré au Chef : un Chef de bonne foi n'est jamais puni.
    // ===================================================================================================
    public sealed partial class ArcanaGame
    {
        /// Le Chef choisit seul la direction (un Chef par étage, à deux joueurs au moins).
        public bool ChiefDecides => ChiefPerFloor && Grid.K.ChiefDecides && N >= 2;
        /// « Je conteste ! » est ouvert à cette partie.
        public bool ContestOn => ChiefPerFloor && Grid.K.Contest && N >= 2;

        /// Le temps qu'a le Chef pour choisir la direction, une fois le nombre de pas donné.
        public const int RouteSeconds = 30;
        /// Ce que perd celui qui conteste un Chef qui avait dit vrai.
        public const int ContestHurt = 10;

        /// Pour le Sim et les tests : Chefs trop lents à choisir la direction ; contestations, et Chefs tombés parce qu'ils avaient menti.
        public int RouteTimeouts, Contests, ContestFalls;

        // la dernière annonce du Chef à cette case : ce qu'il a dit, ce que la boule lui montrait (-1 : rien à contester)
        private int _gAnnSaid = -1, _gAnnRead = -1, _gAnnChief = -1;
        private int _gContestFloor = -1;
        private ContestV _gContest;

        /// Le Chef annonce (LanternIntent) : on garde de quoi le contester.
        private void KeepAnnounce(int chief, int said, int read) { _gAnnChief = chief; _gAnnSaid = said; _gAnnRead = read; }
        /// La table bouge, la Porte bouge, un autre Chef lit la boule : plus rien à contester.
        private void DropAnnounce() { _gAnnChief = -1; _gAnnSaid = -1; _gAnnRead = -1; }

        /// Peut-on contester maintenant ? Pendant le choix de la direction, après une annonce faite à cette case, une fois par étage.
        private bool ContestCan(int seat) => ContestOn && Phase == FlowPhase.GrandMap && !_gInFinal && _gAnnRead >= 0 && _gAnnChief == Grid.Chief
            && seat != Grid.Chief && seat >= 0 && seat < N && _gContestFloor != Grid.Floor;

        /// Le Chef choisit la direction (MoveIntent, quand ChiefDecides) : la table part tout de suite.
        private bool RouteIntent(FlowIntent it)
        {
            int p = it.player;
            if (it.Kind != IntentKind.MapMove || p != Grid.Chief || it.a < 0 || it.a > 3 || Grid.Toward(it.a) == null) return false;
            MapCase c = March(Enumerable.Repeat(it.a, N).ToArray());
            Say("carte", NameOf(p) + " tranche : " + (Detoured ? DirThe(it.a) : "la table part " + DirAt(it.a)) + ".", 0, -1, "chef_tranche");
            DropAnnounce();
            Arrive(c);
            return true;
        }

        /// « Je conteste ! » (IntentKind.Contest).
        private bool ContestIntent(FlowIntent it)
        {
            int p = it.player;
            if (it.Kind != IntentKind.Contest || !ContestCan(p)) return false;
            int chief = Grid.Chief, said = _gAnnSaid, read = _gAnnRead;
            bool lied = said != read;
            _gContestFloor = Grid.Floor;
            Contests++;
            _gContest = new ContestV { by = p, chief = chief, said = said, ball = read, lied = lied, floor = Grid.Floor };
            var lines = new List<string>
            {
                NameOf(p) + " conteste : « Je conteste ! » La boule de voyance s'affiche pour toute la table.",
                "La boule montrait à " + NameOf(chief) + " : la Porte à " + Pas(read) + ". L'annonce du Chef : " + Pas(said) + ".",
            };
            if (lied)
            {
                ContestFalls++;
                lines.Add("Menteur : " + NameOf(chief) + " perd la place de Chef. On élit un autre Chef pour l'étage, et ce ne sera pas " + NameOf(chief) + ".");
                Notice("Je conteste !", lines);
                Narrate("conteste_menteur");
                DropAnnounce();
                Phase = FlowPhase.Election;
                _gConclave = false;
                _gMute = false;
                ResetVotes();
                return true;
            }
            Hurt(p, ContestHurt);
            lines.Add(NameOf(chief) + " avait dit vrai. " + NameOf(p) + " perd " + ContestHurt + " PV. Il ne reste plus de « Je conteste ! » à cet étage.");
            Notice("Je conteste !", lines);
            Narrate("conteste_vrai");
            return true;
        }

        /// La vue : qui choisit la direction, et « Je conteste ! ».
        private void FillTranche(GridV g, int seat)
        {
            g.chiefDecides = ChiefDecides;
            g.contestOn = ContestOn;
            g.canContest = ContestCan(seat);
            g.contestUsed = ContestOn && _gContestFloor == Grid.Floor;
            g.contestHurt = ContestHurt;
            g.contest = _gContest != null && _gContest.floor == Grid.Floor ? _gContest : null;
        }
    }

    /// La dernière contestation de l'étage, vue de toute la table (pour l'écran : la boule montrée à tous).
    [Serializable]
    public sealed class ContestV
    {
        public int by = -1;       // celui qui a contesté
        public int chief = -1;    // le Chef contesté
        public int said;          // ce qu'il avait annoncé
        public int ball;          // ce que la boule lui montrait
        public bool lied;         // il avait menti : il est tombé
        public int floor;
    }
}
