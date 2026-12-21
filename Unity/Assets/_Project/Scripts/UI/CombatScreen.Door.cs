using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Authority;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;
using FK = Deck.Rules.Flow.IntentKind;

namespace Deck.UI
{
    /// <summary>
    /// « Sous la porte » (demande de Loïc du 8 décembre : les joueurs se montrent parfois un indice) et la fausse piste du possédé (21 décembre).
    ///   - Une fiche trouvée sous sa porte le dit sur son billet (« sous ta porte ») : elle vient de la Taupe, et dit vrai.
    ///   - Montrer une fiche : dans le tableau d'enquête, « MONTRER UNE FICHE », on clique la fiche puis le joueur. Il en reçoit la copie
    ///     exacte (« montrée par… »). Les autres n'en savent rien (Loïc, 11 déc.). Une fois par chapitre (ou par mandat sur la grande carte).
    ///   - Le possédé : sur la page noire, « DONNER UNE FAUSSE PISTE », puis un joueur. À la fin du combat, la Taupe la lui remet à la place de la vraie.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private int _shareStep;                 // 0 : rien ; 1 : je choisis la fiche ; 2 : je choisis à qui
        private int _shareIndex = -1;           // la fiche choisie (FicheV.index)
        private bool _shareTrap;                // le possédé : c'est la version piégée qu'il montre (FicheV.trap)
        private int _deposePick = -1;           // dépositions, le possédé : la fiche cliquée, avant de choisir « la vraie » ou « la piégée »

        /// <summary>Tests : où en est le geste « montrer une fiche », et ce que montre la fenêtre du possédé.</summary>
        public int DebugShareStep => _shareStep;
        public bool DebugShareTrap => _shareTrap;
        /// <summary>Tests : le choix « la vraie / la piégée » est-il à l'écran (tableau d'enquête, dépositions).</summary>
        public bool DebugTrapChoice, DebugDeposeTrapChoice;
        /// <summary>Joueurs grisés dans « À qui la montrer ? » au dernier dessin (ils ont déjà lu cette fiche).</summary>
        public int DebugShareGreyed;
        private const string TrapTip = "Il lira une piste qui ment et t'écarte. Rien ne la distingue d'une vraie.";
        public int DebugPlantRows;
        public void DebugOpenPlant() => ShowPlantPopup();

        private const string DoorTip = "Trouvée sous ta porte, sans annonce. Elle vient de la Taupe : elle dit vrai.";
        private const string PisteTip = "Une piste de la Taupe dit vrai. Mais une fois par étage, le possédé peut l'échanger contre une fausse.";

        /// <summary>Le titre d'un billet : d'où vient la fiche (montrée par un joueur, trouvée sous la porte, ou donnée par le jeu).</summary>
        private string FicheHeadFull(F.FicheV fi)
        {
            F.FlowView f = Flow;
            int me = _v != null ? _v.playerId : -1;
            if (fi.from >= 0 && f != null) return (fi.kind == 3 ? "N° " + fi.answer : "Nuit " + fi.night) + " · montrée par " + ClueName(f, fi.from, me);
            if (fi.slipped && fi.kind == 3) return "Combat n° " + fi.answer + " · sous ta porte";
            return FicheHead(fi);
        }

        /// <summary>L'en-tête de « Ton carnet » dans le tableau d'enquête : le bouton pour montrer une fiche à un autre joueur.</summary>
        private void BoardShareHeader(F.FlowView f, int me, int ficheCount)
        {
            F.SeatV mine = f.seats.FirstOrDefault(s => s.player == me);
            int left = mine != null ? mine.shares : 0;
            DebugTrapChoice = false;
            if (left <= 0 || ficheCount == 0) { _shareStep = 0; _shareIndex = -1; _shareTrap = false; }
            if (ficheCount == 0) return;
            if (left <= 0)
            {
                TextMeshProUGUI done = Txt(_popup, ShareGiverLine(me), 18, CountGrey, false, TextAlignmentOptions.MidlineLeft);
                done.fontStyle = FontStyles.Italic;
                done.textWrappingMode = TextWrappingModes.NoWrap;
                done.enableAutoSizing = true; done.fontSizeMin = 13; done.fontSizeMax = 18;
                PlaceTL(done.rectTransform, 360, 820, 400, 32);
                return;
            }
            if (_shareStep == 0)
            {
                // une fiche à montrer au départ, une de plus à chaque piste de la Taupe : le bouton dit combien il en reste
                Button b = KitButton(_popup, "bouton_jaune", left > 1 ? "MONTRER UNE FICHE · " + left : "MONTRER UNE FICHE", 520, 836, 300, 44, 16, UiKit.Ink, () => { _shareStep = 1; _shareIndex = -1; _shareTrap = false; OpenBoard(); });
                DebugTarget("board:share", b.targetGraphic);
                TipOnText((RectTransform)b.transform, "Montrer une fiche", "Choisis une fiche, puis un joueur : lui seul la lit. Il t'en reste " + left + ".");
            }
            else
            {
                Button b = KitButton(_popup, "bouton_sombre", "ANNULER", 450, 836, 160, 44, 16, UiKit.Cream, () => { _shareStep = 0; _shareIndex = -1; _shareTrap = false; OpenBoard(); });
                DebugTarget("board:share", b.targetGraphic);
                if (_shareStep == 1)
                {
                    TextMeshProUGUI hint = Txt(_popup, "Clique une fiche.", 18, UiKit.Red, true, TextAlignmentOptions.MidlineLeft);
                    PlaceTL(hint.rectTransform, 545, 820, 220, 32);
                }
            }
        }

        /// <summary>Étape 2 de « montrer une fiche » : la fiche choisie à gauche, les autres joueurs à droite.</summary>
        private void BoardShareTargets(F.FlowView f, int me, F.FicheV fi)
        {
            // Le possédé, sur une piste qui a sa version piégée (FicheV.trap) : il choisit laquelle part, la vraie ou celle qui ment
            // (Loïc, 19 décembre : « il faut que le traître puisse montrer des indices piégés aux autres »). Les loyaux ne voient rien de tout ça.
            bool canTrap = !string.IsNullOrEmpty(fi.trap);
            if (!canTrap) _shareTrap = false;
            bool trap = canTrap && _shareTrap;
            DebugTrapChoice = canTrap;
            DebugShareGreyed = 0;
            if (trap)
                Ticket(_popup, "Combat n° " + fi.trapFight + " · piégée", FicheBody(new F.FicheV { kind = 3, text = fi.trap }), "il lira ceci : elle ment", 300f, 960f, 300f, 140f, -0.5f, null, false, true);
            else
                FicheTicket(_popup, fi, "c'est celle-ci que tu montres", 300f, 960f, 300f, 140f, -0.5f, null);
            TextMeshProUGUI q = Txt(_popup, "À qui la montrer ?", 24, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft);
            PlaceTL(q.rectTransform, 480, 892, canTrap ? 240 : 500, 36);
            if (canTrap)
            {
                // deux boutons sur la ligne de la question (x 730 à 1080, y 890 à 930) : au-dessus des noms (y 942), sous le filet du carnet
                Button bt = KitButton(_popup, trap ? "bouton_creme" : "bouton_jaune", "LA VRAIE", 815, 910, 170, 40, 15, UiKit.Ink, () => { _shareTrap = false; OpenBoard(); });
                DebugTarget("board:true", bt.targetGraphic);
                Button bp = KitButton(_popup, trap ? "bouton_jaune" : "bouton_sombre", "LA PIÉGÉE", 995, 910, 170, 40, 15, trap ? UiKit.Ink : UiKit.Cream, () => { _shareTrap = true; OpenBoard(); });
                DebugTarget("board:trap", bp.targetGraphic);
                TipOnText((RectTransform)bp.transform, "La fiche piégée", TrapTip);
            }
            float x = 570f;
            foreach (F.SeatV s in f.seats.Where(s => s.player != me))
            {
                int target = s.player, index = fi.index;
                // la règle refuse de montrer deux fois la même chose au même joueur, ou de rendre une fiche à celui qui nous l'a montrée
                // (19 décembre : deux billets identiques dans le même carnet) : ce joueur-là est grisé, et dit pourquoi
                bool had = trap ? fi.trapShownTo.Contains(target) : (fi.shownTo.Contains(target) || fi.from == target);
                if (had)
                {
                    Button bg = KitButton(_popup, "bouton_creme", Caps(s.name) + "\n<size=13><i>l'a déjà lue</i></size>", x, 972, 180, 60, 14, new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.8f), null);
                    bg.interactable = false;
                    DebugShareGreyed++;
                    TipOnText((RectTransform)bg.transform, "Déjà montrée", fi.from == target && !trap ? "C'est ce joueur qui te l'a montrée : il l'a déjà." : "Tu lui as déjà montré cette fiche. On ne montre pas deux fois la même.");
                    x += 196f;
                    continue;
                }
                Button b = KitButton(_popup, "bouton_jaune", Caps(s.name), x, 972, 180, 60, 16, UiKit.Ink, () =>
                {
                    _shareStep = 0; _shareIndex = -1; _shareTrap = false;
                    PlayFlow(FK.Share, index, target, trap ? F.ArcanaGame.ShareTrapped : -1);
                    OpenBoard();
                });
                DebugTarget("board:to" + target, b.targetGraphic);
                x += 196f;
            }
        }

        // ------------------------------------------------------------------ la fausse piste du possédé

        /// <summary>Page noire : où en est la fausse piste, en une ligne.</summary>
        private string PlantLine(F.FlowView f)
            => f.plantsLeft <= 0 ? "Déjà remise à cet étage." : f.plantTarget >= 0 ? "La Taupe la remettra à " + SeatName(f.plantTarget) + "." : "Encore une à cet étage.";

        /// <summary>Page noire : le bouton qui ouvre la fenêtre, tant que la fausse piste n'est pas partie.</summary>
        private void PlantButton(RectTransform panel, F.FlowView f, float y)
        {
            if (!f.clues || f.plantsLeft <= 0) return;
            // 440 de large, sous la page de gauche : son bord droit s'arrête avant « FERMER »
            Button b = KitButton(panel, "bouton_sombre", f.plantTarget >= 0 ? "CHANGER DE JOUEUR" : "DONNER UNE FAUSSE PISTE", 0, 0, 440, 60, 16, UiKit.Cream, () => { ClosePopup(); ShowPlantPopup(); });
            Local((RectTransform)b.transform, -400f, y, 440, 60);
            DebugTarget("secret:plant", b.targetGraphic);
        }

        /// <summary>La fenêtre du possédé : à qui la Taupe remettra la fausse piste. Un clic sur un joueur suffit.</summary>
        private void ShowPlantPopup()
        {
            F.FlowView f = Flow;
            if (f == null || _v == null || f.plantsLeft <= 0) return;
            int me = _v.playerId;
            RectTransform panel = OpenPopup("La fausse piste", 1000, 500);   // le titre et FERMER viennent avec la fenêtre
            panel.name = "La fausse piste (fenêtre)";
            TextMeshProUGUI intro = Txt(panel, "À la fin du combat, la Taupe la remettra à la place de la vraie. Elle t'écartera à tort, et rien ne la distinguera d'une autre.", 21, UiKit.Ink, false, TextAlignmentOptions.Center);
            intro.textWrappingMode = TextWrappingModes.Normal;
            intro.fontStyle = FontStyles.Italic;
            Local(intro.rectTransform, 0, -116, 820, 76);
            TextMeshProUGUI q = Txt(panel, "À qui la donner ?", 26, UiKit.Ink, true, TextAlignmentOptions.Center);
            Local(q.rectTransform, 0, -28, 800, 40);
            List<F.SeatV> others = f.seats.Where(s => s.player != me).ToList();
            DebugPlantRows = others.Count;
            for (int k = 0; k < others.Count; k++)
            {
                F.SeatV s = others[k];
                int target = s.player;
                bool on = target == f.plantTarget;
                float x = (k - (others.Count - 1) * 0.5f) * 280f;
                Button b = KitButton(panel, "bouton_sombre", Caps(s.name), 0, 0, 250, 64, 18, UiKit.Cream, () => { ClosePopup(); Emit(PlayerIntent.Plant(me, target)); });
                b.interactable = !on;
                Center(b, x, 48);
                DebugTarget("plant:to" + target, b.targetGraphic);
                if (!on) continue;
                TextMeshProUGUI tag = Txt(panel, "CHOISI", 16, UiKit.Red, true, TextAlignmentOptions.Center, 3);
                Local(tag.rectTransform, x, 96, 240, 26);
            }
            TextMeshProUGUI foot = Txt(panel, "Une fois par étage. Tu peux changer de joueur jusqu'à la fin du combat.", 18, CountGrey, false, TextAlignmentOptions.Center);
            foot.fontStyle = FontStyles.Italic;
            Local(foot.rectTransform, 0, 140, 800, 30);
        }
    }
}
