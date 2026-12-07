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
        public const int MinPlayers = 2;

        public List<LobbySeat> seats = new List<LobbySeat>();
        public bool started;

        public LobbySeat SeatOf(ulong clientId) => seats.FirstOrDefault(s => s.clientId == (long)clientId);
        public bool ClassTaken(string classId, ulong except) => seats.Any(s => s.classId == classId && s.clientId != (long)except);
        public bool CanStart => !started && seats.Count >= MinPlayers && seats.All(s => !string.IsNullOrEmpty(s.classId));

        public static string ClassLabel(string classId)
        {
            switch (classId)
            {
                case "bouffon": return "Rat · bouffon";
                case "guerrier": return "Crapaud · guerrier";
                case "pretre": return "Hibou · prêtre";
                case "mage": return "Serpent · mage";
                default: return "pas encore choisi";
            }
        }
    }

    [Serializable]
    public sealed class LobbySeat
    {
        public int seat;
        public long clientId;
        public string label = "";
        public string classId = "";
        public bool connected = true;
    }
}
