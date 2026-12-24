using System;
using Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// Le fil entre l'écran d'un mini-jeu et celui qui le fait tourner (Rules/Flow/LiveGame.cs). L'écran lit View et envoie la main du joueur par
    /// Send ; la partie seule (LocalGameController) et la table en ligne (NetTable) remplissent les deux. Une image arrive quinze fois par
    /// seconde : l'écran glisse de la précédente à la dernière.
    /// </summary>
    public static class LiveLink
    {
        /// <summary>La dernière scène reçue, celle d'avant, et l'heure (Time.unscaledTime) où la dernière est arrivée.</summary>
        public static LiveV View { get; private set; }
        public static LiveV Before { get; private set; }
        public static float At { get; private set; }
        /// <summary>Envoyer ma main à l'hôte.</summary>
        public static Action<LiveInput> Send;

        public static void Show(LiveV v, float now)
        {
            if (v == null) return;
            // une image en retard, ou celle d'un mini-jeu déjà fini, ne remplace jamais une plus récente
            if (View != null && (v.serial < View.serial || (v.serial == View.serial && v.tick <= View.tick))) return;
            Before = View != null && View.serial == v.serial ? View : v;
            View = v; At = now;
        }

        public static void Clear() { View = null; Before = null; }
    }
}
