namespace Deck.UI
{
    /// <summary>
    /// Ce que l'écran de démarrage a choisi pour une partie seul (partie courte ou complète, classe du joueur) :
    /// lu par LocalGameController au chargement de la scène de jeu. Sans demande, la scène garde son comportement de travail.
    /// </summary>
    public static class GameLaunch
    {
        public static bool Requested;
        public static bool FullGame = true;
        public static string ClassId = "rat";

        public static void Solo(bool full, string classId)
        {
            Requested = true;
            FullGame = full;
            ClassId = string.IsNullOrEmpty(classId) ? "rat" : classId;
        }
    }
}
