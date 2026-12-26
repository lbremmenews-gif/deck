using System.Collections.Generic;

namespace Deck.Authority
{
    // Copie de la classe définie dans GameAuthority.cs (qui dépend de l'ancien moteur et n'est pas compilée ici).
    public sealed class AuthorityUpdate
    {
        public bool Ok;
        public string Error;
        public bool Duplicate;
        public int FromPlayer = -1;
        public readonly Dictionary<int, List<EventLine>> EventsFor = new Dictionary<int, List<EventLine>>();
    }
}
