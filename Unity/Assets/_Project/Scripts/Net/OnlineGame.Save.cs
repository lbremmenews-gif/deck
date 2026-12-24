using Deck.Authority;
using Deck.UI;
using UnityEngine;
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

        /// <summary>Essai : l'hôte reprend sa partie en ligne sauvegardée au lieu d'en créer une (« -deck-reprendre 1 », avec « -deck-sauvegarde »).</summary>
        private bool _autoResume;

        /// <summary>
        /// Une partie vient d'être reprise (ou n'a pas pu l'être) : la phrase attend que l'écran soit posé et que le code soit connu. Dite tout
        /// de suite par NetTable, elle se perdait : la table se relit en s'ouvrant, avant que cet écran ne l'écoute.
        /// </summary>
        private void ResumeGreeting()
        {
            if (_table == null || string.IsNullOrEmpty(_table.ResumeNote) || _code.Length == 0 || (_screen != Screen.Game && _screen != Screen.Lobby)) return;
            if (_screen == Screen.Lobby && _table.GameStarted) return;   // l'écran de la partie arrive à l'image suivante
            string note = _table.ResumeNote.Replace("{code}", _code);
            _table.ResumeNote = "";
            Debug.Log("[TABLE] à l'écran : " + note);
            if (_screen == Screen.Game) _ui.SetStatus(note, true);
            else { _message = note; _messageIsError = true; }
            _dirty = true;
        }

        /// <summary>L'hôte rouvre une table (nouveau code) qui reprend sa partie sauvegardée ; ses amis la rejoignent comme d'habitude.</summary>
        private void ResumeOnline()
        {
            GameJournal j = GameSave.Read(GameSave.Online, out string error);
            if (j == null) { Debug.LogWarning("[SAUVEGARDE] en ligne, pas de reprise : " + error); _message = "La sauvegarde ne se lit pas : " + error; _messageIsError = true; _dirty = true; return; }
            NetTable.PendingResume = j;
            _title.SetVisible(false);
            _ = CreateGame();
        }
    }
}
