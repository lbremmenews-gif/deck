using Deck.Authority;
using Deck.UI;
using UnityEngine.SceneManagement;

namespace Deck.Net
{
    /// <summary>
    /// Reprendre une partie sauvegardée (21 décembre) : le billet « Une partie t'attend » de l'accueil (solo) et de « Jouer à plusieurs »
    /// (partie en ligne de l'hôte), voir UI/TitleMenu.Resume.cs, UI/GameSave.cs et Authority/GameJournal.cs.
    /// </summary>
    public sealed partial class OnlineGame
    {
        private void SaveHookup()
        {
            _title.ResumeSoloChosen += ResumeSolo;
            _title.ResumeOnlineChosen += ResumeOnline;
        }

        private void ResumeSolo()
        {
            GameJournal j = GameSave.Read(GameSave.Solo, out string error);
            if (j == null) { _message = "La sauvegarde ne se lit pas : " + error; _messageIsError = true; _dirty = true; return; }
            string cls = j.localSeat >= 0 && j.localSeat < j.classes.Count ? j.classes[j.localSeat] : "rat";
            ArcanaAuthority.GrandMapMode = j.grandMap;
            GameLaunch.Solo(j.full, cls);
            GameLaunch.Resume = j;
            SceneManager.LoadScene(localTestScene);
        }

        /// <summary>L'hôte rouvre une table (nouveau code) qui reprend sa partie sauvegardée ; ses amis la rejoignent comme d'habitude.</summary>
        private void ResumeOnline()
        {
            GameJournal j = GameSave.Read(GameSave.Online, out string error);
            if (j == null) { _message = "La sauvegarde ne se lit pas : " + error; _messageIsError = true; _dirty = true; return; }
            NetTable.PendingResume = j;
            _title.SetVisible(false);
            _ = CreateGame();
        }
    }
}
