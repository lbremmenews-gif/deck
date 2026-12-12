using UnityEngine;

namespace Deck.Vfx
{
    /// <summary>Scène de démo : les cartes attaquent chacune à leur tour, en boucle.</summary>
    public sealed class CardsDemoDirector : MonoBehaviour
    {
        public CardFlipbook[] cards = new CardFlipbook[0];
        [Tooltip("Secondes entre deux attaques.")] public float interval = 1.4f;

        private int _next;
        private float _at;

        private void Update()
        {
            if (!Application.isPlaying || cards.Length == 0 || Time.time < _at) return;
            _at = Time.time + interval;
            CardFlipbook c = cards[_next % cards.Length];
            if (c != null) c.PlayAttack();
            _next++;
        }
    }
}
