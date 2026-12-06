using System.Collections.Generic;

namespace Deck.Rules
{
    public sealed class HeroState
    {
        public int PlayerId;
        public string ClassId;
        public int Hp;
        public int MaxHp;
        public readonly List<string> Deck = new List<string>();
    }
}
