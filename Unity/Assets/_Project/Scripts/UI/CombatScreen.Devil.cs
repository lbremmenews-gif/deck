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
    /// Le Diable de la chambre 145 (demande de Loïc du 12 décembre : « un personnage qui, en échange d'une grosse somme d'argent, permet de devenir
    /// traître à la place du traître […] le diable, qui sort d'une des portes en faisant pssst… » ; règles : Rules/Flow/ArcanaGame.Devil.cs).
    /// Dans le hall : une porte de trop, la 145, sur le mur à gauche du couloir « CHAMBRES 101 À 144 ». Elle n'est là que les fois où le Diable passe
    /// (à tous les étages, le dernier compris depuis le 18 décembre). Il passe la tête par l'entrebâillement, une main fait « viens », une bulle dit « Pssst… ». Un clic : sa chambre (_hotelView 4).
    /// Dans la chambre : sa carte (arcane CXLV), le contrat accroché au-dessus du pupitre (le prix écrit dessus), sa réplique, ce que ça fait en clair,
    /// et SIGNER (deux clics : le premier demande « vraiment ? »). Signer lance le film du pacte de celui qui signe (GreyboxUI.Films.cs), puis la possession
    /// et son rôle ; toute la table voit l'autre film en quittant l'hôtel. L'ancien possédé l'apprend à l'oreille (ligne privée « diable »).
    /// Images : Docs/maquette-vfx/cinematiques/pacte_pieces.js (node rendu.js pieces diable &lt;Decors&gt; &lt;Ui&gt;), découpées à leur place d'écran ;
    /// la carte : flip_diable (Resources/CardFlips). Bruits : Audio/outils/bruitages_diable.py. Test au clic : lot DI.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private float _devilHallAt = -99f;     // la porte vue pour la première fois à ce passage (les bulles et le « pssst » partent de là)
        private float _devilConfirmAt = -99f;  // le premier clic sur SIGNER (le second, dans les 4 secondes, signe)
        private bool _devilPsst;               // le « pssst » de ce passage a été joué

        /// <summary>Pour le test : la porte est dans le hall ; la chambre est à l'écran ; le bouton SIGNER répond ; son libellé ; les signatures envoyées ; le dernier murmure.</summary>
        public bool DebugDevilHall, DebugDevilScreen, DebugDevilSignButton, DebugDevilCard;
        public string DebugDevilLabel = "", DebugDevilWhisper = "";
        public int DebugDevilSigns;
        /// <summary>Pour le test : la bulle « Pssst… » du hall, 1 quand elle est là en entier (elle part 1,4 s après l'arrivée, reste 2 s, revient toutes les 7,5 s).</summary>
        public float DebugDevilBubble;

        private const float DevilConfirmSecs = 4f;

        /// <summary>On quitte l'hôtel : la prochaine visite rejoue le « pssst ».</summary>
        private void DevilLeave() { _devilHallAt = -99f; _devilConfirmAt = -99f; _devilPsst = false; }

        // ------------------------------------------------------------------ dans le hall

        /// <summary>
        /// La porte 145 entrouverte, derrière les cartes des héros (appelé avant elles). Les boîtes sont celles de pacte_pieces.js (HALL) :
        /// porte (126, 300, 220 × 345), lueur (110, 270, 400 × 400), tête (236, 300, 200 × 250, le cou en (306, 500)),
        /// main (290, 410, 150 × 130, l'épaule en (314, 536)), bulle (396, 268, 228 × 170, son milieu en (522, 312)).
        /// Ce qu'elle laisse libre : la colonne des PV (y &lt; 270), l'applique (x &lt; 112), la plaque du couloir (y &lt; 172) ; les cartes passent devant.
        /// </summary>
        private void DevilHall(F.FlowView f)
        {
            DebugDevilHall = false; DebugDevilBubble = 0f;
            F.DevilV d = f.hotel?.devil;
            if (d == null || !d.open) return;
            RectTransform box = UiKit.Rect("Le Diable (hall)", _phase);
            PlaceTL(box, 0, 0, StageW, StageH);
            Image glow = ToyPiece(box, "diable_lueur", 110, 270, 400, 400);
            Image door = ToyPiece(box, "diable_porte", 126, 300, 220, 345);
            if (door == null) { Destroy(box.gameObject); return; }
            DebugDevilHall = true;
            Image hand0 = ToyPiece(box, "diable_main_a", 290, 410, 150, 130, 24f / 150f, 126f / 130f);
            Image hand1 = ToyPiece(box, "diable_main_b", 290, 410, 150, 130, 24f / 150f, 126f / 130f);
            Image head = ToyPiece(box, "diable_tete", 236, 300, 200, 250, 70f / 200f, 200f / 250f);
            Image lids = null;
            if (head != null)
            {
                lids = Img(head.rectTransform, "diable_paupieres", "Paupières du Diable");
                UiKit.Stretch(lids.rectTransform);
                if (lids.sprite == null) { Destroy(lids.gameObject); lids = null; } else lids.color = new Color(1f, 1f, 1f, 0f);
            }
            Image bubble = ToyPiece(box, "diable_bulle", 396, 268, 228, 170, 126f / 228f, 44f / 170f);
            TextMeshProUGUI ps = null;
            if (bubble != null)
            {
                // « Pssst… » : écrit dans la bulle (son milieu est 12 px à droite et 41 px au-dessus du milieu de la découpe)
                ps = Txt(bubble.rectTransform, "Pssst…", 30, UiKit.Ink, true, TextAlignmentOptions.Center, 2f);
                Local(ps.rectTransform, 12f, -43f, 170f, 50f);
                ps.fontStyle = FontStyles.Italic;
            }
            // la zone à cliquer : la porte et la tête (les cartes des héros, posées après, gardent leurs clics)
            Image hit = Img(box, "__aucun", "Zone du Diable");
            hit.sprite = null; hit.color = new Color(1f, 1f, 1f, 0f);
            Place(hit.rectTransform, 262f, 462f, 252f, 330f);
            bool can = !f.hotel.ready;
            if (can)
            {
                MakeClickable(hit, () =>
                {
                    _hotelView = 4; _devilConfirmAt = -99f;
                    Sfx.Play("diable_porte", 0.7f);
                    Sfx.Play("diable_rire", 0.45f, 1f, 0.55f);
                    Redraw();
                });
                if (head != null) HoverLift.Add(hit, head.rectTransform, new Vector2(5f, -4f));
            }
            float now0 = Now;
            if (_devilHallAt < -50f) _devilHallAt = now0;
            float t0 = _devilHallAt;
            if (!_devilPsst) { _devilPsst = true; Sfx.Play("diable_pssst", 0.42f, 1f, Mathf.Max(0f, t0 + 1.4f - now0)); }
            _mapAnim.Add((now, st) =>
            {
                if (box == null) return;
                float t = now - t0;
                // la lueur rouge de la chambre : elle bat comme une flamme
                if (glow != null) glow.color = new Color(1f, 1f, 1f, 0.78f + 0.12f * Mathf.Sin(t * 3.1f) + 0.08f * Mathf.Sin(t * 7.7f + 1f));
                // la tête : elle se balance, se penche un peu plus quand la bulle part, cligne des yeux
                float cyc = Mathf.Repeat(t - 1.4f, 7.5f);
                bool talk = t >= 1.4f && cyc < 2.4f;
                float lean = talk ? Mathf.Sin(Mathf.Clamp01(cyc / 0.25f) * Mathf.PI * 0.5f) * (cyc > 2.1f ? (2.4f - cyc) / 0.3f : 1f) : 0f;
                if (head != null) head.rectTransform.localEulerAngles = new Vector3(0f, 0f, -(2.5f * Mathf.Sin(t * 1.3f) + 5f * lean));
                if (lids != null) lids.color = new Color(1f, 1f, 1f, Mathf.Repeat(t + 0.7f, 3.7f) < 0.13f ? 1f : 0f);
                // la main : l'index se dresse, se replie (« viens »), deux fois par seconde à peu près
                bool curl = Mathf.Repeat(t, 0.9f) > 0.45f;
                if (hand0 != null) hand0.color = new Color(1f, 1f, 1f, curl ? 0f : 1f);
                if (hand1 != null) hand1.color = new Color(1f, 1f, 1f, curl ? 1f : 0f);
                if (hand0 != null) hand0.rectTransform.localEulerAngles = new Vector3(0f, 0f, 3f * Mathf.Sin(t * 2.2f));
                if (hand1 != null) hand1.rectTransform.localEulerAngles = new Vector3(0f, 0f, 3f * Mathf.Sin(t * 2.2f));
                // la bulle : elle saute, reste deux secondes, s'efface
                if (bubble != null)
                {
                    float k = talk ? cyc : -1f;
                    float sc = k < 0f ? 0f : k < 0.16f ? Mathf.Lerp(0.55f, 1.08f, k / 0.16f) : k < 0.28f ? Mathf.Lerp(1.08f, 1f, (k - 0.16f) / 0.12f) : 1f;
                    float al = k < 0f ? 0f : k > 2.1f ? Mathf.Clamp01((2.4f - k) / 0.3f) : 1f;
                    bubble.rectTransform.localScale = Vector3.one * Mathf.Max(0.01f, sc);
                    bubble.color = new Color(1f, 1f, 1f, al);
                    if (ps != null) ps.alpha = al;
                    DebugDevilBubble = k >= 0.28f ? al : 0f;
                }
            });
        }

        // ------------------------------------------------------------------ dans la chambre

        /// <summary>
        /// La chambre 145 : le décor (diable_chambre : papier peint couleur sang, la porte entrouverte sur le couloir, le pupitre), l'ampoule qui se balance,
        /// la carte du Diable à gauche, sa réplique au-dessus, le contrat au mur (la tringle en (1300, 250), le prix à côté de la pile de pièces),
        /// ce que ça fait sur un carton posé sur le pupitre, le bouton, le titre et la languette du retour (comme devant le Manchot).
        /// </summary>
        private void DrawDevil(F.FlowView f)
        {
            F.DevilV d = f.hotel.devil;
            DebugDevilScreen = false; DebugDevilSignButton = false; DebugDevilCard = false;
            if (d == null || !d.open) { _hotelView = 0; return; }
            DebugDevilScreen = true;
            if (!SceneBack(_phase, "diable_chambre")) PaperVeil(_phase, 0.93f, 66f);
            RectTransform box = UiKit.Rect("La chambre 145", _phase);
            PlaceTL(box, 0, 0, StageW, StageH);

            // l'ampoule nue : le fil part du haut de l'écran (le pivot), elle se balance
            Image bulb = ToyPiece(box, "diable_ampoule", 1460, -4, 280, 420, 0.5f, 0f);

            // le Diable : sa carte, debout sur la moquette, à gauche du pupitre
            const float cw = 360f, ch = cw * 1.5625f, ccx = 650f, ground = 935f;
            Texture2D flip = FlipNamed("diable");
            if (flip != null)
            {
                RectTransform card = BigCard(box, flip, Deck.Vfx.CardFlipbook.Columns, Deck.Vfx.CardFlipbook.Rows, 12, 12f, ccx, ground - ch * 0.5f, cw, ch, 0f);
                card.name = "Le Diable";
                DebugDevilCard = true;
            }
            // sa réplique, sur un carton au-dessus de sa carte
            Image note = Img(box, "carton_aide", "Réplique du Diable");
            Place(note.rectTransform, ccx, 286, 680, 112);
            if (note.sprite != null) note.color = Color.white;
            TextMeshProUGUI said = Txt(note.rectTransform, d.line ?? "", 22, UiKit.Ink, false);
            said.fontStyle = FontStyles.Italic;
            said.textWrappingMode = TextWrappingModes.Normal;
            Local(said.rectTransform, 0, -2, 620, 88);
            said.enableAutoSizing = true; said.fontSizeMin = 15; said.fontSizeMax = 22;

            // le contrat, au mur au-dessus du pupitre : signé si c'est moi qui ai signé à ce passage ; le prix à droite de la pile de pièces
            ToyPiece(box, d.boughtHere ? "diable_contrat_signe" : "diable_contrat", 1050, 210, 500, 560);
            TextMeshProUGUI price = Txt(box, d.price.ToString(), 70, UiKit.Hex(0x2c2a33), true);
            Place(price.rectTransform, 1358, 474, 180, 84);

            // ce que ça fait, en clair, sur un carton posé sur le pupitre
            Image help = Img(box, "carton_aide", "Carton du contrat");
            Place(help.rectTransform, 1300, 822, 660, 118);
            if (help.sprite != null) help.color = Color.white;
            TextMeshProUGUI what = Txt(help.rectTransform, DevilExplain(d), 20, UiKit.Ink, false);
            what.textWrappingMode = TextWrappingModes.Normal;
            Local(what.rectTransform, 0, -2, 610, 96);
            what.enableAutoSizing = true; what.fontSizeMin = 14; what.fontSizeMax = 20;

            // le bouton : signer (deux clics), ou pourquoi on ne peut pas
            bool can = d.canSign && !f.hotel.ready;
            bool confirm = can && Now - _devilConfirmAt < DevilConfirmSecs;
            string label = DevilLabel(f, d, confirm);
            Button sign = KitButton(box, can ? "bouton_rouge" : "bouton_sombre", label, 1300, 952, 500, 84, label.Length > 22 ? 21 : 27, UiKit.Cream, () => DevilSign(f));
            sign.interactable = can;
            DebugDevilSignButton = can;
            DebugDevilLabel = label;
            TextMeshProUGUI lab = sign.GetComponentInChildren<TextMeshProUGUI>();

            // le titre et la languette du retour (comme devant le Manchot)
            Image rib = Img(_phase, "ruban_titre", "Ruban");
            Place(rib.rectTransform, 960, 132, 520, 84);
            if (rib.sprite == null) rib.color = UiKit.Cream;
            TextMeshProUGUI title = Txt(rib.rectTransform, "CHAMBRE 145", 32, UiKit.Ink, true, TextAlignmentOptions.Center, 8);
            Local(title.rectTransform, 0, -2, 380, 56);
            Image back = Img(_phase, "languette_retour", "Retour");
            Place(back.rectTransform, 85, 950, 190, 120);
            if (back.sprite == null) back.color = UiKit.Red;
            MakeClickable(back, HotelBack);
            HoverLift.Add(back, back.rectTransform, new Vector2(8f, 0f));

            float confirmAt = _devilConfirmAt;
            _mapAnim.Add((now, st) =>
            {
                if (box == null) return;
                if (bulb != null) bulb.rectTransform.localEulerAngles = new Vector3(0f, 0f, 6f * Mathf.Sin(now * 1.6f));
                // « vraiment ? » ne dure que quelques secondes : ensuite le bouton redit son prix
                if (confirm && lab != null && now - confirmAt >= DevilConfirmSecs)
                {
                    confirm = false;
                    lab.text = DevilLabel(f, d, false);
                    DebugDevilLabel = lab.text;
                }
            });
        }

        private static string DevilLabel(F.FlowView f, F.DevilV d, bool confirm)
        {
            if (f.hotel.ready) return "TU REPARS";
            if (d.boughtHere) return "C'EST SIGNÉ";
            if (d.soldMe) return "TU ES DÉLIVRÉ";
            if (d.possessed) return "TA PLACE EST À VENDRE";
            if (d.turnedAway) return "PAS CE SOIR";
            if (d.missing > 0) return "IL TE MANQUE " + d.missing + " PIÈCE" + (d.missing > 1 ? "S" : "");
            return confirm ? "VRAIMENT ? CLIQUE ENCORE" : "SIGNER  ·  " + d.price;
        }

        /// <summary>Ce que fait le contrat, pour moi, en deux phrases sans jargon.</summary>
        private static string DevilExplain(F.DevilV d)
        {
            if (d.boughtHere) return "Melchisédech est en toi : tu es le possédé. En quittant l'hôtel, la table apprendra qu'un pacte a été signé, jamais par qui.";
            if (d.soldMe) return "Ta place est vendue : Melchisédech est sorti de toi, tu joues de nouveau avec la table. Ta part, " + d.share + " pièces, est dans ta bourse.";
            if (d.possessed) return "C'est ta place qu'il vend. Si quelqu'un pose " + d.price + " pièces, Melchisédech sort de toi : tu redeviens l'un des leurs, avec " + d.share + " pièces.";
            if (d.turnedAway) return "Quelqu'un a déjà signé à ce passage. Un seul contrat à la fois : reviens au prochain hôtel.";
            return "Signe, et tu deviens le possédé à la place du possédé : il est délivré et reçoit " + d.share + " pièces. La table apprendra qu'un pacte a été signé, jamais par qui.";
        }

        /// <summary>Premier clic : « vraiment ? » ; second clic dans les 4 secondes : la plume gratte et le contrat part chez l'hôte.</summary>
        private void DevilSign(F.FlowView f)
        {
            F.DevilV d = f?.hotel?.devil;
            if (d == null || !d.canSign || f.hotel.ready) return;
            if (Now - _devilConfirmAt >= DevilConfirmSecs)
            {
                _devilConfirmAt = Now;
                Sfx.Play("diable_rire", 0.35f, 1.12f);
                Redraw();
                return;
            }
            _devilConfirmAt = -99f;
            Sfx.Play("diable_plume", 0.8f);
            DebugDevilSigns++;
            PlayFlow(FK.DevilSign);
        }

        /// <summary>Les lignes privées du Diable (« diable_vendu » : on a vendu ma place ; « diable_econduit » : un contrat était déjà signé) : à l'oreille.</summary>
        private void DevilLines(IReadOnlyList<EventLine> newLines)
        {
            if (newLines == null) return;
            foreach (EventLine l in newLines)
            {
                if (l.kind != "diable" || string.IsNullOrEmpty(l.text)) continue;
                ShowWhisper(l.text);
                DebugDevilWhisper = l.key ?? "";
                Sfx.Play("diable_rire", 0.4f, 0.95f, 0.2f);
            }
        }
    }
}
