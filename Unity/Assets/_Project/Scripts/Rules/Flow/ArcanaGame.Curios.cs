using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules.Arcana;

namespace Deck.Rules.Flow
{
    // ===================================================================================================
    // Les Curiosités (demande de Loïc du 19 décembre 2026, ses mots : « je veux que ce soit pour toute la partie, et que toutes les cases
    // conclaves soient remplacées par d'autres événements aléatoires très cool »).
    //
    //   Les Conclaves n'existent plus (GrandMapRules.Conclaves = 0 dans FlowOptions.GrandMap()). À leur place, GrandMapRules.Curios cases par
    //     étage (2), posées au même endroit : des mystères comme les autres sur la carte (CaseKind.Event, MapCase.Curio), mais qui tirent leur
    //     événement dans une liste à part, CurioIds : six événements neufs, chacun une seule fois par partie (6 cases en 3 étages).
    //   Ces six-là ne sortent jamais dans le tirage ordinaire des mystères (InDraw).
    //   Deux d'entre eux paient en vérité sur la Porte (EvOp.DoorTruth, DoorTruthOne) : la table n'a plus de Conclave pour faire tomber un Chef
    //     qui ment, elle a de quoi le confondre.
    // ===================================================================================================
    public sealed partial class ArcanaGame
    {
        /// Les six Curiosités, dans l'ordre du catalogue (textes et règles : ArcanaContent.cs, section « Les Curiosités »).
        public static readonly string[] CurioIds = { "karaoke", "loch", "finlande", "bug2000", "dahu", "pilule" };

        public static bool IsCurio(string id) => Array.IndexOf(CurioIds, id) >= 0;

        /// Pour le Sim et les tests : les Curiosités sorties dans cette partie, dans l'ordre.
        public readonly List<string> CuriosSeen = new List<string>();

        /// La table entre sur une ancienne case de Conclave : une Curiosité pas encore vue dans cette partie. Faux s'il n'en reste pas
        /// (le mystère ordinaire prend alors la case).
        private bool StartCurio()
        {
            List<string> left = CurioIds.Where(id => !CuriosSeen.Contains(id) && Cat.Events.TryGetValue(id, out VoteEvent e) && Run.CanOffer(e)).ToList();
            if (left.Count == 0) return false;
            string pick = left[Rng.Next(left.Count)];
            CuriosSeen.Add(pick);
            StartEvent(false, pick);
            return true;
        }

        /// La vérité sur la Porte gagnée dans un événement : dite à toute la table et inscrite sur la carte (comme un Gardien vaincu),
        /// ou glissée à quelques-uns, pour eux seuls (comme la lucarne du Christ cosmique), sans dire à qui.
        private void PayTruth(EventOutcome o)
        {
            if (!GridOn || Grid == null) return;
            if (o.DoorTruth)
            {
                MapAnnounce a = Grid.AnnounceSure();
                _evLines.Add("La Porte de l'étage est à " + Pas(a.Val) + " d'ici. C'est sûr, et c'est inscrit sur la carte.");
            }
            foreach (int seat in o.TruthFor.Distinct())
            {
                if (seat < 0 || seat >= N) continue;
                MapAnnounce a = Grid.AnnouncePrivate(seat);
                Say("verite", "Tu vois le code : la Porte de l'étage est à " + Pas(a.Val) + " d'ici. C'est sûr. C'est inscrit sur ta carte, pour toi seul.", 1, seat, "verite_porte");
            }
        }
    }
}
