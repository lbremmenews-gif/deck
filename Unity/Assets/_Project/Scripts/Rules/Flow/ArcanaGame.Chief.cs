using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules.Arcana;

namespace Deck.Rules.Flow
{
    // ===================================================================================================
    // Le Chef de l'étage (essai demandé par Loïc le 13 décembre 2026 au soir, pour le prochain build).
    //
    // Ses mots : « on va faire un test pour le prochain build, ajoute un event, avec 2 cases par étage qui permettent de changer de chef,
    // et on élit un chef par étage, on va voir si ça crée de la discorde entre les joueurs, ça peut être fun » ; « expliquons bien au début
    // du jeu qu'on va élire un chef, que c'est pour tout l'étage, donc c'est très important de choisir quelqu'un de confiance » ; « explique
    // bien aussi que seul le chef peut voir les cases alentour et donner le nombre de pas » ; « gardons l'idée du timer : s'il met trop
    // longtemps à cliquer sur la boule ou à donner le nombre de pas, ça élit un nouveau chef pour ne pas bloquer la game ».
    //
    //   Un Chef par étage (GrandMapRules.ChiefPerFloor, vrai dans FlowOptions.GrandMap()) : on l'élit en arrivant à l'étage, il le reste
    //     jusqu'à la Porte. Le Chef de l'étage d'avant ne peut pas être réélu tout de suite (chacun son tour : la discorde tourne aussi).
    //     Une Porte qui bouge (case faussée, cloche, pacte, Déplacer la Porte) ne fait plus élire personne : le Chef relit la boule.
    //   Avant la toute première élection, l'avis « Le Chef de l'étage » dit la règle à toute la table (ChiefRules) : pour tout l'étage, lui seul
    //     voit les cases autour et donne le nombre de pas, un possédé peut mentir, comment le changer.
    //   Le Conclave (CaseKind.Conclave, GrandMapRules.Conclaves = 2 par étage, vus de tous) : la table qui y entre revote pour le Chef. Le Chef
    //     en place est rééligible : voter pour lui, c'est le garder ; à égalité, il reste. Le résultat se lit en clair : qui a voté pour qui.
    //   Le Chef trop lent (ArcanaGame.BallTimeout) : BallSeconds pour toucher la boule, AnnounceSeconds pour donner le nombre de pas ; passé
    //     ce temps, on élit un autre Chef pour l'étage, sans lui.
    //   La Suite présidentielle du Carole Hotel vend la place de Chef (ArcanaGame.Suite.cs).
    // ===================================================================================================
    public sealed partial class ArcanaGame
    {
        /// Un Chef par étage (la grande carte de FlowOptions.GrandMap()).
        public bool ChiefPerFloor => GridOn && Grid != null && Grid.K.ChiefPerFloor;

        /// L'avis « Le Chef de l'étage », lu par toute la table avant la toute première élection (Salem peut le reprendre dans ses bulles).
        public static readonly string[] ChiefRules =
        {
            "Élisez un Chef pour tout l'étage : quelqu'un de confiance.",
            "Lui seul voit les cases autour et lit la boule de voyance : il donne le nombre de pas jusqu'à la Porte.",
            "S'il est possédé, il peut mentir sur ce nombre.",
            "Deux Conclaves par étage, visibles sur la carte, permettent de le changer. Un Chef trop lent est remplacé.",
        };
        /// La dernière ligne de l'avis quand il n'y a plus de Conclave et que Napoléon vend la place pour toute la partie (19 décembre).
        public const string ChiefRulesLife = "Un Conclave par étage peut le changer. Au Carole Hotel, Napoléon vend la place pour toute la partie.";
        /// L'avis tel que cette partie le lit.
        public string[] ChiefRulesNow => Grid != null && Suite.Open && Suite.ForLife
            ? new[] { ChiefRules[0], ChiefRules[1], ChiefRules[2], ChiefRulesLife } : ChiefRules;
        /// La règle du Conclave, en une phrase (l'écran d'élection, quand GridV.conclave).
        public const string ConclaveRules = "On revote pour le Chef. En cas d'égalité, le Chef actuel garde sa place.";

        /// Ce qu'on dit après une Porte qui bouge : un Chef par étage relit la boule ; sinon on élit un nouveau Chef.
        public static string ChiefAfterDoor(bool chiefPerFloor) => chiefPerFloor ? "Le Chef relira la boule." : "On élit un nouveau Chef.";
        private string DoorChiefLine => ChiefAfterDoor(ChiefPerFloor);

        /// Pour le Sim et les tests : Conclaves tenus, Chefs tombés au Conclave, Chefs trop lents (à la boule, à l'annonce).
        public int Conclaves, ConclaveFalls, ChiefTimeouts, AnnounceTimeouts;

        private bool _gConclave, _gChiefExplained, _gMoleExplained;
        private bool _gMute;   // cette élection remplace un Chef trop lent : lui ne vote pas (GridV.outgoingMute)

        /// L'avis « Les pistes de la Taupe », le tout premier de la partie. Demande de Loïc du 22 décembre : « préciser au début que le traître
        /// peut donner de fausses pistes. Comme ça, les joueurs savent que les indices donnés par la Taupe peuvent être faussés ».
        public const string MoleTitle = "Les pistes de la Taupe";
        public static readonly string[] MoleRules =
        {
            "Après chaque combat, la Taupe glisse une piste à l'un de vous, pour démasquer le possédé.",
            "Attention : une fois par étage, le possédé peut l'échanger contre une fausse piste.",
            "Rien ne le signale, même à celui qui la reçoit. Comparez vos pistes avant d'accuser.",
        };

        /// Avant tout le reste, quand la partie a des pistes : l'avis de la Taupe, lu par chacun. Vrai s'il est ouvert.
        private bool ExplainMole()
        {
            if (!CluesOn || _gMoleExplained) return false;
            _gMoleExplained = true;
            Info(MoleTitle, MoleRules, "taupe_explique");
            return true;
        }

        /// Avant la toute première élection d'un Chef d'étage : l'avis qui dit la règle. Vrai s'il est ouvert (l'élection suit les « vu »).
        private bool ExplainChief()
        {
            if (!ChiefPerFloor || _gChiefExplained || N < 2) return false;
            _gChiefExplained = true;
            Info("Le Chef de l'étage", ChiefRulesNow, "chef_explique");
            return true;
        }

        private string ElectionLine()
        {
            if (!ChiefPerFloor)
                return Grid.Chief < 0 ? "On élit un Chef. Lui seul lira la boule de voyance et verra les cases autour." : "Le mandat de " + NameOf(Grid.Chief) + " est fini. On élit un nouveau Chef.";
            return Grid.Chief < 0 ? "On élit le Chef de l'étage, jusqu'à la Porte."
                : "Nouvel étage : on élit son Chef, jusqu'à la Porte. " + NameOf(Grid.Chief) + " a été Chef de l'étage d'avant : il ne peut pas l'être tout de suite.";
        }

        /// La table entre dans un Conclave : on revote pour le Chef de l'étage, le Chef en place compris.
        /// Napoléon a vendu la place pour toute la partie (Loïc, 19 décembre : « là plus de conclave, plus de moyen de changer le chef ») :
        /// les Conclaves pas encore tenus de l'étage deviennent des Curiosités, cachées comme les autres mystères. Rend leur nombre.
        internal int CloseConclaves()
        {
            if (Grid == null || ChiefForLife < 0) return 0;
            int n = 0;
            foreach (MapCase c in Grid.Cases)
                if (c != null && c.Kind == CaseKind.Conclave && !c.Done) { c.Kind = CaseKind.Event; c.Curio = true; c.Seen = false; n++; }
            return n;
        }

        private void StartConclave()
        {
            if (N < 2 || Grid.Chief < 0) { GridResume(); return; }
            // un Chef à vie ne se revote pas (la case aurait dû être fermée par CloseConclaves : ceinture et bretelles)
            if (ChiefForLife >= 0) { if (!StartCurio()) GridResume(); return; }
            Phase = FlowPhase.Election;
            _gConclave = true;
            _gMute = false;
            ResetVotes();
            Say("conclave", "Le Conclave : on revote pour le Chef de l'étage. " + NameOf(Grid.Chief) + " reste Chef si vous votez pour lui, ou en cas d'égalité.", 0, -1, "conclave");
            Narrate("conclave");
        }

        /// Fin du vote du Conclave (ElectIntent). Fumée blanche : le Chef reste ou tombe ; toute la table lit qui a voté pour qui.
        /// Puis la case est faite, et le Chef (nouveau ou pas) lit la boule à cette case.
        private void EndConclave()
        {
            _gConclave = false;
            int old = Grid.Chief;
            int chief = Grid.Recount(_gVotes);
            Chief = chief;
            Conclaves++;
            var parts = new List<string>();
            for (int i = 0; i < N; i++) parts.Add(NameOf(i) + " : " + (_gVotes[i] < 0 ? "blanc" : NameOf(_gVotes[i])));
            string votes = "Les votes : " + string.Join(", ", parts) + ".";
            if (chief != old)
            {
                ConclaveFalls++;
                Say("election", "Fumée blanche. " + NameOf(old) + " tombe : " + NameOf(chief) + " est Chef de l'étage, jusqu'à la Porte.", 0, -1, "conclave_tombe");
                Notice("Le Conclave", new[] { "Fumée blanche : " + NameOf(old) + " tombe, " + NameOf(chief) + " est Chef de l'étage jusqu'à la Porte.", votes });
                _noticeCard = ConclaveCard(old, chief);
                Narrate("conclave_tombe");
            }
            else
            {
                Say("election", "Fumée blanche. " + NameOf(chief) + " reste Chef de l'étage.", 0, -1, "conclave_reste");
                Notice("Le Conclave", new[] { "Fumée blanche : " + NameOf(chief) + " reste Chef de l'étage.", votes });
                _noticeCard = ConclaveCard(old, chief);
                Narrate("conclave_reste");
            }
            GridResume();
        }
    }
}
