using System;
using System.Collections;
using System.IO;
using Deck.Authority;
using UnityEngine;

namespace Deck.UI
{
    /// <summary>
    /// L'essai de la sauvegarde solo, dans le vrai jeu : « -deck-reprise dossier -deck-sauvegarde », à lancer DEUX fois de suite.
    /// Premier lancement (pas de sauvegarde d'essai) : une partie part de l'accueil, les robots jouent une quarantaine de gestes, la
    /// sauvegarde s'écrit, le jeu se ferme. Second lancement : la phrase de la couverture, le Livre s'ouvre, le billet « UNE PARTIE
    /// T'ATTEND », un vrai appui sur REPRENDRE, la partie revient au même geste avec la même empreinte, la sauvegarde d'essai s'efface.
    /// Au journal : des lignes « [REPRISE] … — OK » ou « — ÉCHEC ». Les fichiers sont ceux des essais (GameSave.Trial) : la vraie partie
    /// sauvegardée du joueur n'est pas touchée. Branché dans OnlineGame.BuildTitle et LocalGameController.Start.
    /// </summary>
    public sealed class ResumeTest : MonoBehaviour
    {
        private const int Steps = 40;

        /// <summary>« -deck-accueil » en plus : au lieu de fermer le jeu, Échap puis ACCUEIL ; un seul lancement suffit alors.</summary>
        private static bool HomeFromArgs() => Array.IndexOf(Environment.GetCommandLineArgs(), "-deck-accueil") >= 0;

        public static string DirFromArgs()
        {
            string[] a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-deck-reprise") return a[i + 1];
            return null;
        }

        /// <summary>La partie de l'essai vient d'être relue d'une sauvegarde (LocalGameController.ResumeGame) : combien de gestes, quelle empreinte.</summary>
        public static int ResumedSteps = -1;
        public static string ResumedPrint = "";

        public static void Say(string what, bool ok) => Debug.Log("[REPRISE] " + what + (ok ? " — OK" : " — ÉCHEC"));

        public void Run(LocalGameController c, string dir) => StartCoroutine(Loop(c, dir));

        private static IEnumerator Loop(LocalGameController c, string dir)
        {
            Directory.CreateDirectory(dir);
            string note = Path.Combine(dir, "reprise.txt");
            if (!GameSave.Enabled) { Say("il manque « -deck-sauvegarde »", false); yield return End(); yield break; }

            if (ResumedSteps < 0)
            {
                // premier lancement : jouer un peu, puis fermer comme un joueur
                int me = c.Seat;
                for (int i = 0; i < 4000 && c.Authority.Journal.Count < Steps && !c.Over; i++)
                {
                    c.StepSeat(me);
                    c.StepOthers(me);
                    if (i % 4 == 3) yield return null;
                }
                yield return new WaitForSecondsRealtime(4f);   // la sauvegarde s'écrit toutes les 3 secondes
                GameJournal j = GameSave.Read(GameSave.Solo, out string error);
                Say("partie jouée jusqu'au geste " + c.Authority.Journal.Count + ", sauvegarde au geste " + (j != null ? j.Count.ToString() : "? (" + error + ")"), j != null && j.Count >= Steps);
                if (HomeFromArgs())
                {
                    // le menu Échap, ACCUEIL : la partie est sauvée, l'accueil se recharge (TitleMenu.ResumeSlipTest prend la suite), et REPRENDRE la rend
                    c.Ui.SkipCinematic();
                    c.Ui.MarkRevealSeen(c.Seat);
                    yield return new WaitForSecondsRealtime(1f);
                    c.Ui.Combat.DebugShowMenu();
                    yield return new WaitForSecondsRealtime(1f);
                    yield return WindowShot(Path.Combine(dir, "unity_accueil_menu.png"));
                    GameObject home = GameObject.Find("Bouton ACCUEIL");
                    Say("le menu Échap a son bouton ACCUEIL", home != null);
                    if (home == null) { yield return End(); yield break; }
                    home.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();   // la scène change à la fin de l'image ; la sauvegarde est déjà écrite
                    j = GameSave.Read(GameSave.Solo, out _);
                    File.WriteAllText(note, j != null ? j.Count + " " + j.check : "rien");
                    Say("ACCUEIL : partie sauvée au geste " + (j != null ? j.Count.ToString() : "?"), j != null);
                    yield break;
                }
                File.WriteAllText(note, j != null ? j.Count + " " + j.check : "rien");
                yield return End();
                yield break;
            }

            string[] want = File.Exists(note) ? File.ReadAllText(note).Trim().Split(' ') : new string[0];
            string now = ResumedSteps + " " + ResumedPrint, before = string.Join(" ", want);
            Say("partie reprise au geste " + now + ", quittée au geste " + before + " (geste, empreinte)", before == now);
            yield return new WaitForSecondsRealtime(3f);
            yield return WindowShot(Path.Combine(dir, "unity_reprise_cinematique.png"));
            if (FilmPlayer.Playing) Say("un film « " + FilmPlayer.Current + " » repart à la reprise", !FilmPlayer.Current.StartsWith("intro_", StringComparison.Ordinal));
            Say("la cinématique du rôle ne repasse pas à la reprise", !c.Ui.CinematicPlaying);
            c.Ui.SkipCinematic();
            c.Ui.MarkRevealSeen(c.Seat);
            yield return new WaitForSecondsRealtime(1.5f);
            yield return WindowShot(Path.Combine(dir, "unity_reprise_partie.png"));
            int at = c.Authority.Journal.Count;
            for (int i = 0; i < 200 && c.Authority.Journal.Count < at + 10 && !c.Over; i++) { c.StepSeat(c.Seat); c.StepOthers(c.Seat); yield return null; }
            Say("la partie reprise continue : du geste " + at + " au geste " + c.Authority.Journal.Count, c.Authority.Journal.Count > at);
            c.DebugNoSave = true;   // rien ne se réécrit en fermant : le prochain essai repart de zéro
            GameSave.Delete(GameSave.Solo);
            File.Delete(note);
            Say("FIN", true);
            yield return End();
        }

        private static IEnumerator End() { yield return new WaitForSecondsRealtime(0.5f); Application.Quit(); }

        /// <summary>L'écran tel qu'il est, à la taille de la fenêtre.</summary>
        public static IEnumerator WindowShot(string file)
        {
            yield return new WaitForEndOfFrame();
            Texture2D tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(file, tex.EncodeToPNG());
            Destroy(tex);
        }
    }
}
