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
        public int pages;              // les Pages du Livre ouvertes sur sa machine (la partie ouvre celles du plus avancé de la table)
    }
}
