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
    /// « Sous la porte » (demande de Loïc du 8 décembre : le possédé glisse de fausses pistes, les joueurs se montrent parfois un indice).
    ///   - Une fiche trouvée sous sa porte le dit sur son billet (« sous ta porte ») : elle vient de la Taupe, ou du possédé.
    ///   - Montrer une fiche : dans le tableau d'enquête, « MONTRER UNE FICHE », on clique la fiche puis le joueur. Il en reçoit la copie
    ///     exacte (« montrée par… »). Les autres n'en savent rien (Loïc, 11 déc.). Une fois par chapitre (ou par mandat sur la grande carte).
    ///   - Le possédé : dans l'onglet sombre, « GLISSER UNE PISTE SOUS UNE PORTE ». Il choisit une phrase (le jeu dit laquelle ment),
    ///     puis une porte. Le joueur la trouve après le prochain combat, sans annonce.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private int _shareStep;                 // 0 : rien ; 1 : je choisis la fiche ; 2 : je choisis à qui
        private int _shareIndex = -1;           // la fiche choisie (FicheV.index)
        private bool _shareTrap;                // le possédé : c'est la version piégée qu'il montre (FicheV.trap)
        private int _deposePick = -1;           // dépositions, le possédé : la fiche cliquée, avant de choisir « la vraie » ou « la piégée »
        private int _plantPick = -1;            // la phrase choisie dans la fenêtre du possédé

        /// <summary>Tests : où en est le geste « montrer une fiche », et ce que montre la fenêtre du possédé.</summary>
        public int DebugShareStep => _shareStep;
        public bool DebugShareTrap => _shareTrap;
        /// <summary>Tests : le choix « la vraie / la piégée » est-il à l'écran (tableau d'enquête, dépositions).</summary>
        public bool DebugTrapChoice, DebugDeposeTrapChoice;
        /// <summary>Joueurs grisés dans « À qui la montrer ? » au dernier dessin (ils ont déjà lu cette fiche).</summary>
        public int DebugShareGreyed;
        private const string TrapTip = "Il lira une piste du même genre, qui ment et t'écarte. Rien ne la distingue d'une vraie. Tu gardes la vraie dans ton carnet.";
        public int DebugPlantRows, DebugPlantLies;
        public void DebugOpenPlant() => ShowPlantPopup();

        private const string DoorTip = "Trouvée sous ta porte, sans annonce. Elle vient de la Taupe, qui dit vrai, ou du possédé, qui écrit ce qu'il veut. Compare-la au procès-verbal du combat.";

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
                TipOnText((RectTransform)b.transform, "Montrer une fiche", "Tu choisis une fiche, puis un joueur : lui seul la lit. Chaque piste que la Taupe te glisse te donne une fiche de plus à montrer. Il t'en reste " + left + ".");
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
                    Button bg = KitButton(_popup, "bouton_creme", Caps(s.name) + "\n<size=11><i>l'a déjà lue</i></size>", x, 972, 180, 60, 14, new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.55f), null);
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

        // ------------------------------------------------------------------ le possédé glisse une piste

        /// <summary>Dans l'onglet sombre : où en sont les fausses pistes, et le bouton qui ouvre la fenêtre.</summary>
        private void SecretPlantLines(F.FlowView f, List<string> left)
        {
            if (!f.clues) return;
            left.Add("");
            left.Add("<b>Sous les portes</b>");
            left.Add(f.plantsLeft > 0
                ? "Tu peux glisser " + (f.plantsLeft > 1 ? f.plantsLeft + " pistes" : "une piste") + " de ton choix sous une porte."
                : "Rien à glisser pour l'instant : tu gagnes une piste à écrire tous les deux combats.");
        }

        private void SecretPlantButton(F.FlowView f, RectTransform panel)
        {
            if (!f.clues || f.plantsLeft <= 0 || f.plantOptions.Count == 0) return;
            // 440 de large, centré sous la colonne de gauche : à 520, son bord droit passait sous « FERMER » (capture du 9 décembre)
            Button b = KitButton(panel, "bouton_sombre", "GLISSER UNE PISTE SOUS UNE PORTE", 0, 0, 440, 60, 16, UiKit.Cream, () => { ClosePopup(); _plantPick = -1; ShowPlantPopup(); });
            Center(b, -370, 388);
            DebugTarget("secret:plant", b.targetGraphic);
        }

        /// <summary>La fenêtre du possédé : dix phrases au plus (celles qui mentent d'abord), puis la porte.</summary>
        private void ShowPlantPopup()
        {
            F.FlowView f = Flow;
            if (f == null || _v == null || f.plantsLeft <= 0 || f.plantOptions.Count == 0) return;
            int me = _v.playerId;
            RectTransform panel = OpenPopup("Glisser une piste", 1400, 880);
            panel.name = "Glisser une piste (fenêtre)";
            TextMeshProUGUI title = Txt(panel, "GLISSER UNE PISTE SOUS UNE PORTE", 30, UiKit.Ink, true, TextAlignmentOptions.Center, 4);
            Local(title.rectTransform, 0, -388, 1200, 44);
            TextMeshProUGUI intro = Txt(panel, "Choisis une phrase, puis une porte. Le joueur la trouvera après le prochain combat, sans annonce, comme une piste de la Taupe.\n« MENT » : la phrase t'écarte alors qu'elle devrait te désigner. « VRAIE » : elle dit vrai, pour qu'on te croie plus tard.", 18, UiKit.Ink, false, TextAlignmentOptions.Top);
            intro.textWrappingMode = TextWrappingModes.Normal;
            intro.fontStyle = FontStyles.Italic;
            Local(intro.rectTransform, 0, -322, 1240, 64);

            List<F.PlantOptionV> rows = f.plantOptions.OrderByDescending(o => o.lie ? 1 : 0).ThenByDescending(o => o.fight).Take(10).ToList();
            DebugPlantRows = rows.Count; DebugPlantLies = rows.Count(o => o.lie);
            if (_plantPick >= rows.Count) _plantPick = -1;
            for (int i = 0; i < rows.Count; i++)
            {
                F.PlantOptionV o = rows[i];
                int idx = i;
                bool on = idx == _plantPick;
                float x = i % 2 == 0 ? -325f : 325f, y = -238f + (i / 2) * 76f;
                Image box = Img(panel, "__aucun", "Phrase " + i); box.sprite = null;
                box.color = on ? UiKit.Hex(0xf2dfa6) : new Color(1f, 1f, 1f, 0.35f);
                Local(box.rectTransform, x, y, 630, 66);
                UiKit.InkOutline(box.gameObject, on ? 3f : 1.5f);
                MakeClickable(box, () => { _plantPick = idx; ShowPlantPopup(); });
                DebugTarget("plant:opt" + i, box);
                TextMeshProUGUI t = Txt(box.rectTransform, o.text ?? "", 17, UiKit.Ink, false, TextAlignmentOptions.MidlineLeft);
                t.textWrappingMode = TextWrappingModes.Normal;
                t.enableAutoSizing = true; t.fontSizeMin = 12; t.fontSizeMax = 17;
                t.raycastTarget = false;
                Local(t.rectTransform, -52, 0, 500, 58);
                TextMeshProUGUI tag = Txt(box.rectTransform, o.lie ? "MENT" : "VRAIE", 15, o.lie ? UiKit.Red : CountGrey, true, TextAlignmentOptions.Center, 3);
                tag.raycastTarget = false;
                Local(tag.rectTransform, 262, 0, 90, 30);
            }

            TextMeshProUGUI q = Txt(panel, _plantPick < 0 ? "Choisis d'abord une phrase." : "Sous quelle porte ?", 24, UiKit.Ink, true, TextAlignmentOptions.Center);
            Local(q.rectTransform, 0, 212, 900, 40);
            List<F.SeatV> others = f.seats.Where(s => s.player != me).ToList();
            for (int k = 0; k < others.Count; k++)
            {
                F.SeatV s = others[k];
                int target = s.player;
                Button b = KitButton(panel, "bouton_sombre", Caps(s.name), 0, 0, 250, 64, 18, UiKit.Cream, () =>
                {
                    if (_plantPick < 0 || _plantPick >= rows.Count) return;
                    F.PlantOptionV o = rows[_plantPick];
                    _plantPick = -1;
                    ClosePopup();
                    Emit(PlayerIntent.Plant(me, target, o.stat, o.form, o.fight));
                });
                b.interactable = _plantPick >= 0;
                Center(b, (k - (others.Count - 1) * 0.5f) * 280f, 290);
                DebugTarget("plant:to" + target, b.targetGraphic);
            }
            TextMeshProUGUI foot = Txt(panel, "Il t'en reste " + f.plantsLeft + ". Personne ne saura qu'elle vient de toi.", 18, CountGrey, false, TextAlignmentOptions.Center);
            foot.fontStyle = FontStyles.Italic;
            Local(foot.rectTransform, 0, 372, 1000, 30);
        }
    }
}
