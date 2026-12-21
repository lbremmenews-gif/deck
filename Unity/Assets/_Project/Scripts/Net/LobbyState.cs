using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Net
{
    /// <summary>
    /// Salon d'attente : public par nature (qui est là, quelle classe). Le traître n'y figure jamais :
    /// l'hôte le tire au sort au lancement, et seule la vue du traître l'apprend.
    /// </summary>
    [Serializable]
    public sealed class LobbyState
    {
        public const int MaxSeats = 4;
        public const int MinPlayers = 1; // les sièges vides sont tenus par des robots

        public List<LobbySeat> seats = new List<LobbySeat>();
        public bool started;
        /// <summary>Le tampon de version du jeu de l'hôte (BuildStamp) : un invité qui n'a pas le même n'entre pas.</summary>
        public string build = "";

        public LobbySeat SeatOf(ulong clientId) => seats.FirstOrDefault(s => s.clientId == (long)clientId);
        public bool ClassTaken(string classId, ulong except) => seats.Any(s => s.classId == classId && s.clientId != (long)except);
        public bool CanStart => !started && seats.Count >= MinPlayers && seats.All(s => !string.IsNullOrEmpty(s.classId));
        /// <summary>Tout le monde a une classe et a dit « prêt » : la partie part.</summary>
        public bool AllReady => CanStart && seats.All(s => s.ready);

        // ---------------------------------------------------------------- rejouer (22 décembre)

        /// <summary>
        /// Partie finie, quelqu'un a cliqué REJOUER : la même table rouvre. Ceux qui sont partis pendant la partie libèrent leur siège,
        /// chacun choisira de nouveau son héros. Tous sont d'abord « encore à l'écran de fin » (away) : chacun revient quand il clique
        /// REJOUER à son tour, sans être arraché à son film de fin ; la partie suivante ne part pas sans lui.
        /// </summary>
        public void Reopen()
        {
            started = false;
            seats.RemoveAll(s => !s.connected);
            foreach (LobbySeat s in seats) { s.classId = ""; s.ready = false; s.away = true; }
        }

        /// <summary>Un joueur a quitté l'écran de fin : il est de nouveau assis à la table.</summary>
        public void ComeBack(ulong clientId)
        {
            LobbySeat s = SeatOf(clientId);
            if (s != null) s.away = false;
        }

        /// <summary>
        /// Un joueur quitte la table avant le début. Vrai si tous les autres étaient prêts : on n'attendait que lui. La partie ne part pas
        /// toute seule sur ce départ (il est peut-être coupé et va revenir) : les autres redisent « prêt ».
        /// </summary>
        public bool Remove(LobbySeat gone)
        {
            seats.Remove(gone);
            if (seats.Count == 0 || !seats.All(s => s.ready)) return false;
            foreach (LobbySeat s in seats) s.ready = false;
            return true;
        }

        /// <summary>L'écran de fin, sous le bouton REJOUER : qui est déjà revenu à la table (vide : personne, ou la table n'a pas rouvert).</summary>
        public string BackNote(ulong me)
        {
            if (started) return "";
            var back = seats.Where(s => !s.away && s.clientId != (long)me).Select(s => string.IsNullOrEmpty(s.name) ? "Joueur " + (s.seat + 1) : s.name).ToList();
            if (back.Count == 0) return "";
            return back.Count == 1 ? back[0] + " t'attend à la table." : string.Join(", ", back.Take(back.Count - 1)) + " et " + back[back.Count - 1] + " t'attendent à la table.";
        }

        public static string ClassLabel(string classId)
        {
            switch (classId)
            {
                case "rat": return "Le Rat";
                case "crapaud": return "Le Crapaud";
                case "hibou": return "Le Hibou";
                case "serpent": return "Le Serpent";
                case "poisson": return "Le Poisson";
                case "chien": return "Le Chien";
                default: return "pas encore choisi";
            }
        }
    }

    [Serializable]
    public sealed class LobbySeat
    {
        public int seat;
        public long clientId;
        public string label = "";      // ce qu'on affiche au salon : le nom, suivi de « (hôte) » pour l'hôte
        public string name = "";       // le nom que le joueur s'est donné (vide : « Joueur N »)
        public string classId = "";
        public bool connected = true;
        public bool ready;
        public bool away;              // la table a rouvert après une partie, mais lui regarde encore l'écran de fin
        public int pages;              // les Pages du Livre ouvertes sur sa machine (la partie ouvre celles du plus avancé de la table)
    }
}
