using System.Collections.Generic;
using Deck.Authority;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;
using FK = Deck.Rules.Flow.IntentKind;

namespace Deck.UI
{
    /// <summary>
    /// La Suite présidentielle de Napoléon, au bout du couloir du Carole Hotel (essai du Chef de l'étage, demandes de Loïc du 13 décembre au soir :
    /// « ajoutons dans le Carole Hotel la possibilité, en payant cher aussi, comme pour le Diable, de pouvoir devenir le chef ; étonne-moi pour le
    /// choix de ce personnage » ; règles : Rules/Flow/ArcanaGame.Suite.cs ; notice : Docs/CHEF.md).
    /// Dans le hall : tout au bout du couloir « CHAMBRES 101 À 144 », une double porte dorée qui s'écaille, une petite couronne au linteau, de la
    /// lumière dessous, et un tapis rouge mangé aux mites qui remonte le couloir. Elle n'est là que les fois où Napoléon reçoit (un Chef en place,
    /// trois joueurs au moins, pas au dernier étage). Une fanfare de mirliton crachote quand on passe. Un clic : la Suite (_hotelView 5).
    /// Dans la Suite (Napoléon v2, même mise en page que la chambre 145 du Diable) : la carte de tarot animée « IV · NAPOLÉON », sa réplique,
    /// l'affiche « À VENDRE » sur son chevalet, ce que ça fait, et « SE COURONNER · 250 » (deux clics : le premier demande « vraiment ? »).
    /// Le Chef déchu l'apprend à l'oreille (ligne privée « suite ») ; toute la table lit l'avis « Coup d'État » en revenant sur la carte.
    /// Images : Docs/maquette-vfx/cinematiques/suite.js (node rendu.js pieces suite &lt;Decors&gt; &lt;Ui&gt;), carte flip_napoleon (Docs/maquette-vfx/cards.js).
    /// Bruits : Audio/outils/bruitages_suite.py.
    /// Test au clic : lot CF.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private float _suiteHallAt = -99f;     // la porte vue pour la première fois à ce passage (la fanfare part de là)
        private float _suiteConfirmAt = -99f;  // le premier clic sur SE COURONNER (le second, dans les 4 secondes, achète)
        private bool _suiteFanfare;            // la fanfare de ce passage a été jouée
        private float _suiteCrownAt = -99f;    // le second clic (la couronne achetée) : la carte de Napoléon joue son action à partir de là

        /// <summary>Pour le test : la porte est dans le hall ; la Suite est à l'écran ; le bouton répond ; son libellé ; les achats envoyés ; le dernier murmure.</summary>
        public bool DebugSuiteHall, DebugSuiteScreen, DebugSuiteBuyButton, DebugSuiteCard, DebugSuiteCardAction;
        public string DebugSuiteLabel = "", DebugSuiteWhisper = "";
        public int DebugSuiteBuys;

        private const float SuiteConfirmSecs = 4f;

        /// <summary>On quitte l'hôtel : la prochaine visite rejoue la fanfare.</summary>
        private void SuiteLeave() { _suiteHallAt = -99f; _suiteConfirmAt = -99f; _suiteFanfare = false; _suiteCrownAt = -99f; }

        // ------------------------------------------------------------------ dans le hall

        /// <summary>
        /// La double porte au bout du couloir, avant le Diable et les cartes des héros (la bulle « Pssst… » et les cartes passent devant).
        /// Boîtes de suite.js (HALLS) : lueur (424, 330, 180 × 200), porte (478, 368, 72 × 116), tapis (440, 474, 150 × 132). La zone à cliquer
        /// prend la porte et le haut du tapis (x 476 à 552, y 388 à 540) : sous la bulle du Diable (elle s'arrête à y 352, sa pointe à x 470).
        /// </summary>
        private void SuiteHall(F.FlowView f)
        {
            DebugSuiteHall = false;
            F.SuiteV s = f.hotel?.suite;
            if (s == null || !s.open) return;
            RectTransform box = UiKit.Rect("La Suite présidentielle (hall)", _phase);
            PlaceTL(box, 0, 0, StageW, StageH);
            Image glow = ToyPiece(box, "suite_lueur", 424, 330, 180, 200);
            Image carpet = ToyPiece(box, "suite_tapis", 440, 474, 150, 132);
            Image door = ToyPiece(box, "suite_porte", 478, 368, 72, 116);
            if (door == null) { Destroy(box.gameObject); return; }
            DebugSuiteHall = true;
            foreach (Image im in new[] { glow, carpet, door }) if (im != null) im.raycastTarget = false;
            Image hit = Img(box, "__aucun", "Zone de la Suite");
            hit.sprite = null; hit.color = new Color(1f, 1f, 1f, 0f);
            PlaceTL(hit.rectTransform, 476f, 388f, 76f, 152f);
            TipOnText(hit.rectTransform, "La Suite présidentielle", (s.forLife ? "Tout au bout du couloir, Napoléon vend la place de Chef pour toute la partie : " : "Tout au bout du couloir, Napoléon vend la place de Chef de l'étage : ") + s.price
                + " pièces. Toute la table saura qui l'a achetée ; le Chef déchu touche " + s.share + " pièces.");
            if (!f.hotel.ready)
            {
                MakeClickable(hit, () =>
                {
                    _hotelView = 5; _suiteConfirmAt = -99f;
                    Sfx.Play("suite_porte", 0.55f);
                    Redraw();
                });
                HoverLift.Add(hit, door.rectTransform, new Vector2(0f, -3f));
                DebugTarget("suite:porte", hit);
            }
            float now0 = Now;
            if (_suiteHallAt < -50f) _suiteHallAt = now0;
            float t0 = _suiteHallAt;
            // la fanfare crachote une fois par passage, après le « pssst » du Diable (1,4 s, il dure 1,5 s)
            if (!_suiteFanfare) { _suiteFanfare = true; Sfx.Play("suite_fanfare", 0.32f, 1f, Mathf.Max(0f, t0 + 3.1f - now0)); }
            _mapAnim.Add((now, st) =>
            {
                if (box == null || glow == null) return;
                // la lumière dorée de la Suite bat doucement, comme un lustre derrière la porte
                float t = now - t0;
                glow.color = new Color(1f, 1f, 1f, 0.72f + 0.18f * Mathf.Sin(t * 2.3f) + 0.06f * Mathf.Sin(t * 6.1f + 0.7f));
            });
        }

        // ------------------------------------------------------------------ dans la Suite

        /// <summary>
        /// La Suite, sur la mise en page de la chambre 145 du Diable (Napoléon v2, fil du possédé, 13 déc. ; maquettes
        /// /mnt/project-files/chef/napoleon_v2_ecran_de_la_suite.jpg et napoleon_v2_ecran_vendu.jpg) : la chambre vide suite_chambre,
        /// le lustre qui se balance, la carte de tarot « IV · NAPOLÉON » debout sur le tapis (x 650, sol à 935), sa réplique sur un carton
        /// au-dessus, l'affiche « À VENDRE » sur son chevalet à droite (le prix posé dessus ; « VENDU » sans prix une fois la couronne partie),
        /// ce que ça fait sur un carton devant le chevalet, et « SE COURONNER · 250 » (deux clics : le premier demande « vraiment ? »).
        /// Chez l'acheteur, au second clic, la carte joue son action (la couronne rayonne, les bulletins s'envolent).
        /// </summary>
        private void DrawSuite(F.FlowView f)
        {
            F.SuiteV s = f.hotel.suite;
            DebugSuiteScreen = false; DebugSuiteBuyButton = false; DebugSuiteCard = false;
            if (s == null || !s.open) { _hotelView = 0; return; }
            DebugSuiteScreen = true;
            if (!SceneBack(_phase, "suite_chambre")) PaperVeil(_phase, 0.93f, 66f);
            RectTransform box = UiKit.Rect("La Suite présidentielle", _phase);
            PlaceTL(box, 0, 0, StageW, StageH);

            // le lustre : il pend du haut de l'écran (le pivot) et se balance à peine
            Image chandelier = ToyPiece(box, "suite_lustre", 1190, -4, 300, 320, 0.5f, 0f);

            // Napoléon : sa carte, debout sur le tapis, à gauche du chevalet
            const float cw = 360f, ch = cw * 1.5625f, ccx = 650f, ground = 935f;
            SheetPlayer sheet = null;
            Texture2D flip = FlipNamed("napoleon");
            if (flip != null)
            {
                RectTransform card = BigCard(box, flip, Deck.Vfx.CardFlipbook.Columns, Deck.Vfx.CardFlipbook.Rows, Deck.Vfx.CardFlipbook.IdleFrames, Deck.Vfx.CardFlipbook.Fps, ccx, ground - ch * 0.5f, cw, ch, 0f);
                card.name = "Napoléon";
                sheet = card.GetComponentInChildren<SheetPlayer>();
                DebugSuiteCard = true;
            }
            // sa réplique, sur un carton au-dessus de sa carte
            Image note = Img(box, "carton_aide", "Réplique de Napoléon");
            Place(note.rectTransform, ccx, 286, 680, 112);
            if (note.sprite != null) note.color = Color.white;
            TextMeshProUGUI said = Txt(note.rectTransform, s.line ?? "", 22, UiKit.Ink, false);
            said.fontStyle = FontStyles.Italic;
            said.textWrappingMode = TextWrappingModes.Normal;
            Local(said.rectTransform, 0, -2, 620, 88);
            said.enableAutoSizing = true; said.fontSizeMin = 15; said.fontSizeMax = 22;

            // l'affiche sur son chevalet : « À VENDRE » et le prix, ou « VENDU » sans rien écrire
            bool gone = s.sold || s.boughtHere || s.deposedMe;
            ToyPiece(box, gone ? "suite_vendu" : "suite_a_vendre", 1050, 200, 500, 680);
            if (!gone)
            {
                TextMeshProUGUI price = Txt(box, s.price.ToString(), 70, UiKit.Hex(0x2c2a33), true);
                Place(price.rectTransform, 1362, 550, 180, 84);
            }

            // ce que ça fait, en clair, sur un carton posé devant le chevalet
            Image help = Img(box, "carton_aide", "Carton de la Suite");
            Place(help.rectTransform, 1300, 822, 660, 118);
            if (help.sprite != null) help.color = Color.white;
            TextMeshProUGUI what = Txt(help.rectTransform, SuiteExplain(s), 20, UiKit.Ink, false);
            what.textWrappingMode = TextWrappingModes.Normal;
            Local(what.rectTransform, 0, -2, 610, 96);
            what.enableAutoSizing = true; what.fontSizeMin = 14; what.fontSizeMax = 20;

            // le bouton : se couronner (deux clics), ou pourquoi on ne peut pas
            bool can = s.canBuy && !f.hotel.ready;
            bool confirm = can && Now - _suiteConfirmAt < SuiteConfirmSecs;
            string label = SuiteLabel(f, s, confirm);
            Button buy = KitButton(box, can ? "bouton_jaune" : "bouton_sombre", label, 1300, 952, 500, 84, label.Length > 22 ? 21 : 27, can ? UiKit.Ink : UiKit.Cream, () => SuiteBuy(f));
            buy.interactable = can;
            DebugSuiteBuyButton = can;
            DebugSuiteLabel = label;
            if (can) DebugTarget("suite:acheter", buy.targetGraphic);
            TextMeshProUGUI lab = buy.GetComponentInChildren<TextMeshProUGUI>();

            // le titre et la languette du retour (comme devant le Manchot et le Diable)
            Image rib = Img(_phase, "ruban_titre", "Ruban");
            Place(rib.rectTransform, 960, 132, 520, 84);
            if (rib.sprite == null) rib.color = UiKit.Cream;
            TextMeshProUGUI title = Txt(rib.rectTransform, "SUITE PRÉSIDENTIELLE", 26, UiKit.Ink, true, TextAlignmentOptions.Center, 6);
            Local(title.rectTransform, 0, -2, 440, 56);
            title.enableAutoSizing = true; title.fontSizeMin = 18; title.fontSizeMax = 26;
            Image back = Img(_phase, "languette_retour", "Retour");
            Place(back.rectTransform, 85, 950, 190, 120);
            if (back.sprite == null) back.color = UiKit.Red;
            MakeClickable(back, HotelBack);
            HoverLift.Add(back, back.rectTransform, new Vector2(8f, 0f));
            DebugTarget("suite:retour", back);

            float confirmAt = _suiteConfirmAt, crownAt = _suiteCrownAt;
            const int idle = Deck.Vfx.CardFlipbook.IdleFrames, action = Deck.Vfx.CardFlipbook.AttackFrames;
            _mapAnim.Add((now, st) =>
            {
                if (box == null) return;
                if (chandelier != null) chandelier.rectTransform.localEulerAngles = new Vector3(0f, 0f, 3f * Mathf.Sin(now * 1.3f));
                // la couronne achetée : la carte joue son action une fois (42 images), puis reprend son repos en boucle
                if (sheet != null && crownAt > 0f)
                {
                    int k = Mathf.FloorToInt((now - crownAt) * Deck.Vfx.CardFlipbook.Fps);
                    if (k >= 0 && k < action) { sheet.hold = true; sheet.frames = idle + action; sheet.Show(idle + k); DebugSuiteCardAction = true; }
                    else if (sheet.hold) { sheet.frames = idle; sheet.hold = false; DebugSuiteCardAction = false; }
                }
                // « vraiment ? » ne dure que quelques secondes : ensuite le bouton redit son prix
                if (confirm && lab != null && now - confirmAt >= SuiteConfirmSecs)
                {
                    confirm = false;
                    lab.text = SuiteLabel(f, s, false);
                    DebugSuiteLabel = lab.text;
                }
            });
        }

        private static string SuiteLabel(F.FlowView f, F.SuiteV s, bool confirm)
        {
            if (f.hotel.ready) return "TU REPARS";
            if (s.boughtHere) return s.forLife ? "TU ES CHEF À VIE" : "TU ES CHEF DE L'ÉTAGE";
            if (s.forLife && s.lifeChief >= 0 && s.isChief) return "TU ES CHEF À VIE";
            if (s.deposedMe) return s.forLife ? "TA PLACE EST VENDUE" : "TA COURONNE EST VENDUE";
            if (s.isChief) return "TU ES DÉJÀ CHEF";
            if (s.sold) return "COMPLET";
            if (s.missing > 0) return "IL TE MANQUE " + s.missing + " PIÈCE" + (s.missing > 1 ? "S" : "");
            return confirm ? "VRAIMENT ? CLIQUE ENCORE" : (s.forLife ? "CHEF À VIE  ·  " : "SE COURONNER  ·  ") + s.price;
        }

        /// <summary>Ce que fait la couronne, pour moi, en deux phrases sans jargon.</summary>
        private static string SuiteExplain(F.SuiteV s)
        {
            if (s.forLife)
            {
                if (s.boughtHere) return "Tu es Chef à vie : plus d'élection ni de Conclave jusqu'à la fin de la partie, et son bicorne sur ta tête. En revenant sur la carte, toute la table le saura.";
                if (s.deposedMe) return "Ta place de Chef est vendue. Ton parachute doré, " + s.share + " pièces, est dans ta bourse.";
                if (s.lifeChief >= 0 && s.isChief) return "Tu es Chef à vie. Personne ne peut plus acheter ta place.";
                if (s.lifeChief >= 0 || s.sold) return "Napoléon a vendu son bicorne : il y a un Chef à vie, et plus rien à acheter ici de toute la partie.";
                if (s.isChief) return "C'est ta place qu'il vend. Si quelqu'un pose " + s.price + " pièces, il devient Chef à vie, et tu touches " + s.share + " pièces.";
                return "Paie " + s.price + " pièces : tu es Chef tout de suite et pour toute la partie : plus d'élection, plus de Conclave. Tu portes son bicorne : toute la table saura que c'est toi.";
            }
            if (s.boughtHere) return "Tu es Chef de l'étage, jusqu'à la Porte (un Conclave peut encore te faire tomber). En revenant sur la carte, toute la table saura que tu l'as achetée.";
            if (s.deposedMe) return "Ta place de Chef est vendue. Ton parachute doré, " + s.share + " pièces, est dans ta bourse.";
            if (s.isChief) return "C'est ta place qu'il vend. Si quelqu'un pose " + s.price + " pièces, il devient Chef à ta place, et tu touches " + s.share + " pièces.";
            if (s.sold) return "La couronne est déjà partie à ce passage : une seule par hôtel.";
            return "Paie " + s.price + " pièces : tu deviens Chef de l'étage tout de suite, jusqu'à la Porte. L'ancien Chef touche " + s.share + " pièces. Toute la table saura que c'est toi.";
        }

        /// <summary>Premier clic : « vraiment ? » ; second clic dans les 4 secondes : la couronne, et l'achat part chez l'hôte.</summary>
        private void SuiteBuy(F.FlowView f)
        {
            F.SuiteV s = f?.hotel?.suite;
            if (s == null || !s.canBuy || f.hotel.ready) return;
            if (Now - _suiteConfirmAt >= SuiteConfirmSecs)
            {
                _suiteConfirmAt = Now;
                Sfx.Play("suite_fanfare", 0.3f, 1.12f);
                Redraw();
                return;
            }
            _suiteConfirmAt = -99f;
            _suiteCrownAt = Now;
            Sfx.Play("suite_couronne", 0.6f);
            if (Application.isPlaying) Juice.Flash(UiKit.Ochre, 0.18f, 0.3f);
            DebugSuiteBuys++;
            PlayFlow(FK.SuiteBuy);
        }

        /// <summary>Les lignes privées de la Suite (« suite_achat » : je me suis couronné ; « suite_dechu » : ma couronne est vendue) : à l'oreille.</summary>
        private void SuiteLines(IReadOnlyList<EventLine> newLines)
        {
            if (newLines == null) return;
            foreach (EventLine l in newLines)
            {
                if (l.kind != "suite" || string.IsNullOrEmpty(l.text)) continue;
                ShowWhisper(l.text);
                DebugSuiteWhisper = l.key ?? "";
                Sfx.Play("suite_fanfare", 0.25f, 0.9f, 0.2f);
            }
        }
    }
}
