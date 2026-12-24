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

        private const float ReX = 1448f, ReY = 476f, ReW = 640f, ReH = 208f, ReStub = 140f, ReCard = 100f, ReOnY = 1006f, ReOnW = 980f, ReOnH = 104f;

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
            if (_hasBook && _current == Page.Cover)   // après ACCUEIL, le Livre peut être déjà ouvert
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
            // 24 décembre : agrandi, avec la carte du héros qui attend ; accueil : posé sur l'échelle de la page de droite, entre l'œil (qui doit
            // rester entier, son bas est à y 335) et la bulle de Salem ou les cartes du pied de l'échelle (y 640 et plus bas) ;
            // « Jouer à plusieurs » : sous les deux panneaux et le rappel du vocal (il finit à y 940)
            float w = online ? ReOnW : ReW, h = online ? ReOnH : ReH, y = online ? ReOnY : ReY;
            RectTransform slip = UiKit.Rect("Partie sauvegardée", _page);
            Place(slip, online ? 960f : ReX, y, w, h);
            Image shade = Img(slip, null, "Ombre"); shade.color = new Color(0.05f, 0.04f, 0.06f, 0.35f); Local(shade.rectTransform, 8f, 9f, w, h);
            bool billet = _art != null && _art.Ui("billet_papier") != null;
            Image paper = Img(slip, billet ? "billet_papier" : null, "Billet");
            Stretch(paper.rectTransform);
            if (billet) paper.type = Image.Type.Sliced; else { paper.color = UiKit.Cream; UiKit.InkOutline(paper.gameObject, 3f); }

            float left = -w * 0.5f + 34f;
            string cls = online ? null : GameSave.HeroId(kind);
            if (cls != null)
            {
                // le talon : la couleur du héros, sa carte posée dessus, un peu de travers
                Image stub = Img(slip, null, "Talon"); stub.color = CombatScreen.ClassInk(cls);
                Local(stub.rectTransform, -w * 0.5f + 14f + ReStub * 0.5f, 0f, ReStub, h - 28f);
                HomeCard(slip, cls, -w * 0.5f + 14f + ReStub * 0.5f, 0f, ReCard, 5f);
                left = -w * 0.5f + 14f + ReStub + 28f;
            }
            float tw = online ? w - 456f : w * 0.5f - 30f - left;
            TextMeshProUGUI head = Txt(slip, online ? "UNE PARTIE EN LIGNE T'ATTEND" : "UNE PARTIE T'ATTEND", online ? 22 : 27, UiKit.Hex(0xa8321f), true, TextAlignmentOptions.MidlineLeft, 2);
            TextMeshProUGUI sub = Txt(slip, summary, online ? 20 : 22, UiKit.Ink, false, TextAlignmentOptions.MidlineLeft);
            Local(head.rectTransform, left + tw * 0.5f, online ? -17f : -62f, tw, 38f);
            Local(sub.rectTransform, left + tw * 0.5f, online ? 18f : -22f, tw, 32f);
            head.enableAutoSizing = sub.enableAutoSizing = true;
            head.fontSizeMin = sub.fontSizeMin = 14f; head.fontSizeMax = head.fontSize; sub.fontSizeMax = sub.fontSize;

            Vector2 goAt = online ? new Vector2(w * 0.5f - 34f - 140f - 14f - 105f, 0f) : new Vector2(left + 115f, 44f);
            Vector2 noAt = online ? new Vector2(w * 0.5f - 34f - 70f, 0f) : new Vector2(left + 230f + 14f + 70f, 44f);
            Image go = Img(slip, "bouton_jaune", "Reprendre");
            Local(go.rectTransform, goAt.x, goAt.y, online ? 210f : 230f, 66f);
            if (go.sprite == null) go.color = UiKit.Ochre;
            TextMeshProUGUI gt = Txt(go.transform, "REPRENDRE", 22, UiKit.Ink, true, TextAlignmentOptions.Center, 2);
            Stretch(gt.rectTransform); gt.margin = new Vector4(10, 0, 14, 7);
            gt.enableAutoSizing = true; gt.fontSizeMin = 13f; gt.fontSizeMax = 22f;
            Clickable(go, () => { Sfx.Play("clic"); if (online) ResumeOnlineChosen?.Invoke(); else ResumeSoloChosen?.Invoke(); });

            Image forget = Img(slip, "bouton_creme", "Oublier");
            Local(forget.rectTransform, noAt.x, noAt.y, 140f, 56f);
            if (forget.sprite == null) forget.color = UiKit.Cream;
            TextMeshProUGUI ft = Txt(forget.transform, "OUBLIER", 17, UiKit.Hex(0x5c5347), true, TextAlignmentOptions.Center, 1);
            Stretch(ft.rectTransform); ft.margin = new Vector4(8, 0, 12, 6);
            ft.enableAutoSizing = true; ft.fontSizeMin = 11f; ft.fontSizeMax = 17f;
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
