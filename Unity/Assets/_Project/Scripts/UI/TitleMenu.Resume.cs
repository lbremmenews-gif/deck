using System;
using System.Collections;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// « Une partie t'attend » (sauvegarde d'une partie en cours, 21 décembre) : un billet de papier sur l'accueil quand une partie solo
    /// est sauvegardée, et sur la page « Jouer à plusieurs » quand l'hôte a une partie en ligne sauvegardée. REPRENDRE la relance là où
    /// elle s'était arrêtée ; OUBLIER efface la sauvegarde. Rien ne s'affiche sans sauvegarde (GameSave.Summary rend null).
    /// </summary>
    public sealed partial class TitleMenu
    {
        /// <summary>« Reprendre » sur l'accueil (partie solo) et sur « Jouer à plusieurs » (partie en ligne de l'hôte).</summary>
        public event Action ResumeSoloChosen, ResumeOnlineChosen;

        /// <summary>Pour le test : le billet « Une partie t'attend » est à l'écran.</summary>
        public bool DebugResumeShown { get; private set; }

        /// <summary>
        /// Second lancement de l'essai de la sauvegarde (ResumeTest) : la phrase de la couverture, le Livre s'ouvre, le billet est là, à côté
        /// de l'œil, et son bouton REPRENDRE relance la partie.
        /// </summary>
        public IEnumerator ResumeSlipTest(string dir)
        {
            Directory.CreateDirectory(dir);
            yield return new WaitForSecondsRealtime(1.2f);
            if (_hasBook)
            {
                ResumeTest.Say("Livre fermé, la couverture dit « " + (_coverHint != null ? _coverHint.text : "") + " »", _current == Page.Cover && _coverHint != null && _coverHint.text == CoverHintSaved);
                yield return Shot(Path.Combine(dir, "unity_reprise_couverture.png"));
                OpenBook(true);
            }
            yield return new WaitForSecondsRealtime(0.8f);
            var paper = _page.Find("Partie sauvegardée") as RectTransform;
            ResumeTest.Say("Livre ouvert, le billet « UNE PARTIE T'ATTEND » est à l'écran", DebugResumeShown && paper != null);
            yield return Shot(Path.Combine(dir, "unity_reprise_billet.png"));
            Transform go = paper != null ? paper.Find("Reprendre") : null;
            Button b = go != null ? go.GetComponent<Button>() : null;
            if (b == null) { ResumeTest.Say("pas de bouton REPRENDRE", false); Application.Quit(); yield break; }
            b.onClick.Invoke();   // la scène change ; ResumeTest prend la suite dans la partie
        }

        private void ResumeSlip(bool online)
        {
            DebugResumeShown = false;
            string kind = online ? GameSave.Online : GameSave.Solo;
            string summary = GameSave.Summary(kind);
            if (summary == null) return;
            DebugResumeShown = true;
            bool billet = _art != null && _art.Ui("billet_papier") != null;
            Image paper = Img(_page, billet ? "billet_papier" : null, "Partie sauvegardée");
            if (billet) paper.type = Image.Type.Sliced; else { paper.color = UiKit.Cream; UiKit.InkOutline(paper.gameObject, 3f); }
            // accueil : posé sur l'échelle de la page de droite, entre l'œil (qui doit rester entier) et la bulle de Salem ou les cartes du
            // pied de l'échelle (y 640 et plus bas) ; « Jouer à plusieurs » : sous les deux panneaux et le rappel du vocal
            if (online) Place(paper.rectTransform, 960, 1004, 700, 92);
            else Place(paper.rectTransform, 1448, 490, 560, 128);
            float w = online ? 700 : 560, h = online ? 92 : 128;
            TextMeshProUGUI head = Txt(paper.rectTransform, online ? "UNE PARTIE EN LIGNE T'ATTEND" : "UNE PARTIE T'ATTEND", online ? 19 : 21, UiKit.Red, true, TextAlignmentOptions.MidlineLeft, 3);
            TextMeshProUGUI sub = Txt(paper.rectTransform, summary, 18, UiKit.Ink, false, TextAlignmentOptions.MidlineLeft);
            if (online)
            {
                Local(head.rectTransform, -w * 0.5f + 30 + 190, -14, 380, 30);
                Local(sub.rectTransform, -w * 0.5f + 30 + 190, 16, 380, 26);
            }
            else
            {
                Local(head.rectTransform, -w * 0.5f + 30 + 160, -28, 320, 32);
                Local(sub.rectTransform, -w * 0.5f + 30 + 160, 6, 320, 28);
                TextMeshProUGUI hint = Txt(paper.rectTransform, "reprends là où tu t'étais arrêté", 15, UiKit.Muted, false, TextAlignmentOptions.MidlineLeft);
                hint.fontStyle = FontStyles.Italic;
                Local(hint.rectTransform, -w * 0.5f + 30 + 160, 34, 320, 24);
            }
            head.enableAutoSizing = sub.enableAutoSizing = true; head.fontSizeMin = 13; sub.fontSizeMin = 12;

            Image go = Img(paper.rectTransform, "bouton_jaune", "Reprendre");
            Local(go.rectTransform, w * 0.5f - 30 - 80 - (online ? 120 : 0), online ? 0 : -18, 160, 48);
            if (go.sprite == null) go.color = UiKit.Cream;
            TextMeshProUGUI gt = Txt(go.transform, "REPRENDRE", 17, UiKit.Ink, true, TextAlignmentOptions.Center, 2);
            Stretch(gt.rectTransform); gt.margin = new Vector4(6, 0, 10, 6);
            Clickable(go, () => { Sfx.Play("clic"); if (online) ResumeOnlineChosen?.Invoke(); else ResumeSoloChosen?.Invoke(); });

            Image forget = Img(paper.rectTransform, "bouton_creme", "Oublier");
            Local(forget.rectTransform, w * 0.5f - 30 - 55, online ? 0 : 34, 110, online ? 48 : 36);
            if (forget.sprite == null) forget.color = UiKit.Cream;
            TextMeshProUGUI ft = Txt(forget.transform, "OUBLIER", 14, UiKit.Muted, true, TextAlignmentOptions.Center, 1);
            Stretch(ft.rectTransform); ft.margin = new Vector4(4, 0, 8, 4);
            // deux clics, comme QUITTER : « SÛR ? » puis la sauvegarde s'efface
            bool armed = false;
            Clickable(forget, () =>
            {
                Sfx.Play("clic");
                if (!armed) { armed = true; ft.text = "SÛR ?"; ft.color = UiKit.Red; return; }
                GameSave.Delete(kind);
                Show(_current);
            });
        }
    }
}
