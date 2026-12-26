using System;
using System.Collections.Generic;
using Deck.Authority;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;
using FK = Deck.Rules.Flow.IntentKind;

namespace Deck.UI
{
    /// <summary>
    /// La Fête foraine du Diable (demandes de Loïc du 19 décembre : cinq mini-jeux à la première personne, tenue par le Diable, « quand on est le chien,
    /// on voit les pattes du chien »). Règles : Rules/Flow/ArcanaGame.Fair.cs (une case de l'étage 2, on paie en dents).
    /// Ici : l'allée (les quatre portes des stands tirés au sort parmi vingt, la Bouche où la Taupe échange les dents, l'ardoise des scores de toute la table, la sortie).
    /// Les jeux : CombatScreen.FairGames.cs (les cinq premiers) et CombatScreen.FairGames2.cs (quinze de plus ; le 20 déc. Loïc en a voulu une vingtaine, 4 tirés au sort à chaque fête). L'écran joue, compte un score de 0 à 100 et l'envoie (FairScore) ; l'hôte donne la médaille.
    /// Images : Docs/maquette-vfx/foirekit.js (aperçus : foireshot.js). Bruits : Audio/outils/bruitages_foire.py. Test au clic : lot FO.
    /// </summary>
    public sealed partial class CombatScreen
    {
        // les quatre portes des stands tirés (foire.js, PORTES) : la pièce foire_porte_<id> fait 340 x 540, son haut en y 104 ;
        // son ouverture (ce qu'on clique) va de x - 118 à x + 118 et de y 214 à 634
        private static readonly float[] FairDoorX = { 210f, 590f, 1330f, 1710f };
        private static readonly float[][] FairStandRect =
        {
            new[] { 92f, 214f, 328f, 634f }, new[] { 472f, 214f, 708f, 634f }, new[] { 1212f, 214f, 1448f, 634f }, new[] { 1592f, 214f, 1828f, 634f }
        };
        private static readonly float[] FairBouche = { 50f, 640f, 410f, 1080f }, FairSlate = { 1340f, 846f, 1870f, 1054f }, FairExit = { 1138f, 906f, 1312f, 972f };
        // la carte du Diable (la même qu'à la chambre 145), debout au milieu de l'allée ; celle de la Taupe, posée sur le comptoir de la Bouche
        private const float FairDevilX = 960f, FairDevilY = 775f, FairDevilW = 300f, FairMoleX = 214f, FairMoleY = 781f, FairMoleW = 190f;
        private static readonly string[] FairMedalName = { "RATÉ", "BRONZE", "ARGENT", "OR" };

        private int _fairPick = -1;           // le panneau ouvert dans l'allée : 0 à 4 un stand, 5 la Bouche, -1 rien
        private int _fairResultSeen = -1, _fairPrizeSeen = -1;
        private float _fairResultAt = -100f;
        private bool _fairJackSeen, _fairHello, _fairChampSeen, _fairPactSent;
        private float _fairPactAt = -100f;    // le Champion a choisi l'anneau : la petite scène joue, puis le choix part
        private RectTransform _fairStrip;

        /// <summary>Je joue à un stand : sa barre des points occupe le bas de l'écran, le Lecteur et les mots de la table attendent (GreyboxUI.Update).</summary>
        public bool AtStand => _fairGame >= 0;

        /// <summary>Tests : le panneau ouvert, le centre d'un stand, de la Bouche et de la sortie, le jeu en cours.</summary>
        public int DebugFairPick => _fairPick;
        public int DebugFairGame => _fairGame;
        public Vector2 DebugFairStand(int i) => new Vector2((FairStandRect[i][0] + FairStandRect[i][2]) * 0.5f, (FairStandRect[i][1] + FairStandRect[i][3]) * 0.5f);
        public Vector2 DebugFairBouche => new Vector2(230f, 1010f);
        public Vector2 DebugFairExit => new Vector2(1225f, 939f);
        /// <summary>Tests : les deux boutons du Champion (0 les pièces, 1 l'anneau), la scène de l'anneau en cours, les cartes du Diable et de la Taupe posées.</summary>
        public Vector2 DebugFairChampion(int i) => new Vector2(i == 0 ? FcLeft : FcRight, FcTop + FcButton);
        public bool DebugFairPact => Now - _fairPactAt < FairPactSecs;
        public bool DebugFairDevilCard, DebugFairMoleCard;
        public string DebugFairSay = "";
        private const float FairPactSecs = 2.6f;

        private static string FairSignature(F.FlowView f)
        {
            F.FairV a = f.fair;
            var sb = new System.Text.StringBuilder("foire");
            sb.Append(a.playing).Append('|').Append(a.serial).Append('|').Append(a.resultSerial).Append('|').Append(a.teeth).Append('|').Append(a.prizeSerial).Append('|')
              .Append(a.retriesLeft).Append(a.jackpot).Append(a.ready).Append(a.tableTeeth).Append('|').Append(a.stage).Append(a.champion).Append(a.iChoose).Append('|');
            foreach (F.FairRowV r in a.rows) sb.Append(r.player).Append(':').Append(string.Join("", r.medals)).Append(r.playing).Append(r.teeth).Append(r.ready).Append(r.total).Append(r.champion).Append(',');
            foreach (F.FairLotV l in a.lots) sb.Append(l.can ? '1' : '0');
            return sb.ToString();
        }

        /// <summary>Le héros de celui qui regarde (rat, crapaud, hibou, serpent, poisson, chien) : ses pattes, sa coiffe, son reflet.</summary>
        private string FairHero()
        {
            F.SeatV me = Flow?.seats.FirstOrDefault(s => _v != null && s.player == _v.playerId);
            return Deck.Authority.ArcanaAuthority.ToArcana(me != null ? me.classId : "");   // « crapaud » comme « guerrier » : avant le 24 décembre, le Crapaud, le Hibou et le Serpent voyaient les pattes du Rat
        }

        private Image FairBox(Transform parent, float x, float y, float w, float h, Color c, string name = "Fond")
        {
            RectTransform rt = UiKit.Rect(name, parent);
            var im = rt.gameObject.AddComponent<Image>();
            im.color = c; im.raycastTarget = false;
            PlaceTL(rt, x, y, w, h);
            return im;
        }

        private TextMeshProUGUI FairTxt(Transform parent, string s, float x, float y, float w, float h, float size, Color c, bool bold = true, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            TextMeshProUGUI t = Txt(parent, s, size, c, bold, align, bold ? size * 0.06f : 0f);
            t.textWrappingMode = TextWrappingModes.Normal;
            PlaceTL(t.rectTransform, x, y, w, h);
            return t;
        }

        private void FairLeave()
        {
            _fairPick = -1; _fairGame = -1; _fairSerialSeen = -1; _fairResultSeen = -1; _fairPrizeSeen = -1; _fairJackSeen = false; _fairHello = false; _fairSent = false;
            _fairChampSeen = false; _fairPactSent = false; _fairPactAt = -100f;
        }

        private void DrawFair(PlayerView v, F.FlowView f)
        {
            F.FairV a = f.fair;
            if (a.playing >= 0) { _fairPick = -1; DrawFairGame(v, f); return; }
            _fairGame = -1;
            if (!SceneBack(_phase, "foire_allee")) PaperVeil(_phase, 0.93f, 66f);
            if (!_fairHello) { _fairHello = true; Sfx.Play("foire_entree", 0.8f); }
            Color cream = UiKit.Cream, ink = UiKit.Ink;

            // ---- le Diable (sa carte de la chambre 145) au milieu de l'allée, la Taupe derrière son comptoir
            DebugFairDevilCard = false; DebugFairMoleCard = false;
            Texture2D flipMole = FlipNamed("taupe"), flipDevil = FlipNamed("diable");
            if (flipMole != null) { BigCard(_phase, flipMole, Deck.Vfx.CardFlipbook.Columns, Deck.Vfx.CardFlipbook.Rows, 12, 12f, FairMoleX, FairMoleY, FairMoleW, FairMoleW * 1.5625f, -1.5f).name = "La Taupe"; DebugFairMoleCard = true; }
            if (flipDevil != null) { BigCard(_phase, flipDevil, Deck.Vfx.CardFlipbook.Columns, Deck.Vfx.CardFlipbook.Rows, 12, 12f, FairDevilX, FairDevilY, FairDevilW, FairDevilW * 1.5625f, 0f).name = "Le Diable"; DebugFairDevilCard = true; }

            // ---- ce que dit le Diable, sur la marge de papier du haut : une phrase, pas plus
            bool allTried = a.medals.All(m => m >= 0);
            string say = a.stage == 1 ? "Le festival a son Champion." : a.ready ? "Tu attends les autres à la sortie." : a.jackpot ? "Le Gros Lot est tombé. Tu me dois une faveur."
                : a.medals.All(m => m < 0) ? "Quatre stands ce soir. Chacun a un essai offert. Ici, on paie en dents."
                : allTried ? "Le plus haut total sera mon Champion : " + a.championGold + " pièces, ou mon anneau." : a.teeth > 0 ? "Tes dents s'échangent à la Bouche." : "Rejoue, ou sors. La nuit est courte.";
            DebugFairSay = say;
            FairTxt(_phase, "« " + say + " »", 330, 8, 1260, 44, 25, ink, false).fontStyle = FontStyles.Italic;

            // le Champion du festival : l'allée s'efface derrière lui (ni stands, ni ardoise, ni sortie sous ses boutons)
            if (a.stage == 1) { _fairPick = -1; FairChampionStage(a); return; }

            // ---- mes dents, dans la marge
            ToyPiece(_phase, "foire_dent", 24, 5, 40, 50);
            FairTxt(_phase, "× " + a.teeth, 70, 6, 200, 48, 34, ink, true, TextAlignmentOptions.MidlineLeft);

            FairDoors(a, true);

            // ---- la Bouche : les lots
            Image bouche = FairBox(_phase, FairBouche[0], FairBouche[1], FairBouche[2] - FairBouche[0], FairBouche[3] - FairBouche[1], new Color(1f, 1f, 1f, 0f), "La Bouche");
            if (!a.ready) MakeClickable(bouche, () => { _fairPick = _fairPick == 5 ? -1 : 5; Redraw(); });

            FairSlateRows(a);

            // ---- la sortie
            if (!a.ready)
            {
                Image exit = FairBox(_phase, FairExit[0], FairExit[1], FairExit[2] - FairExit[0], FairExit[3] - FairExit[1], new Color(1f, 1f, 1f, 0f), "Sortie");
                MakeClickable(exit, () => { _fairPick = -1; PlayFlow(FK.FairReady); });
                if (a.teeth > 0) FairNote("tes dents sont rachetées", 1218f, 1008f, 190f, 0f, UiKit.Ink, 64f);
            }
            else
            {
                // déjà sorti, les autres jouent encore : on peut revenir
                Image back = FairBox(_phase, FairExit[0], FairExit[1], FairExit[2] - FairExit[0], FairExit[3] - FairExit[1], new Color(1f, 1f, 1f, 0f), "Revenir");
                MakeClickable(back, () => PlayFlow(FK.FairReady, 0));
                FairNote("clique pour revenir", 1218f, 1008f, 190f, 0f, UiKit.Ink, 64f);
            }

            if (_fairPick >= 0 && _fairPick < a.names.Length) FairStandPanel(a, _fairPick);
            else if (_fairPick == 5) FairLotsPanel(a);

            // ---- les nouvelles : mon essai fini, un lot pris, le Gros Lot
            if (a.resultSerial != _fairResultSeen)
            {
                bool first = _fairResultSeen < 0;
                _fairResultSeen = a.resultSerial;
                if (!first || a.resultSerial > 0) { _fairResultAt = Now; Sfx.Play(a.lastMedal >= 3 ? "foire_or" : a.lastMedal >= 1 ? "foire_medaille" : "foire_rate", 0.9f); }
            }
            if (a.lastStand >= 0 && Now - _fairResultAt < 4.5f && _fairPick < 0) FairResultBanner(a);
            if (a.prizeSerial != _fairPrizeSeen)
            {
                bool first = _fairPrizeSeen < 0; _fairPrizeSeen = a.prizeSerial;
                if (!first && !string.IsNullOrEmpty(a.prizeText)) { Sfx.Play("foire_dent", 0.9f); BottomStrip(a.prizeText, 5f, null, ref _fairStrip); }
            }
            if (a.jackpot && !_fairJackSeen)
            {
                _fairJackSeen = true; Sfx.Play("foire_gros_lot", 1f);
                BottomStrip("GROS LOT ! Une carte Légendaire pour chacun" + (string.IsNullOrEmpty(a.jackpotCard) ? "." : " : " + a.jackpotCard + "."), 7f, null, ref _fairStrip);
            }
        }

        /// <summary>
        /// L'anneau de commandement sur la grande carte, au moment de choisir la direction (à gauche du panneau SUD, y 604 à 656 ; le bouton ALLUMER sous « coche une annonce », y 702 à 750) :
        /// qui le porte, s'il est allumé et pour combien de routes ; chez son porteur, le bouton ALLUMER.
        /// </summary>
        public string DebugRingLine = "";
        public Vector2 DebugRingButton => new Vector2(1740f, 726f);
        private void GridRing(F.FlowView f, F.GridV g, int me)
        {
            DebugRingLine = "";
            if (g.ringHolder < 0 || (g.ringUsed && g.ringLeft <= 0)) return;
            bool mine = g.ringHolder == me, lit = g.ringLeft > 0;
            // à gauche du panneau SUD (x 1315 à 1515, y 565 à 627), qui occupe le milieu de la bande sous la boussole (PC, 19 décembre)
            Image ic = ToyPiece(_phase, "foire_anneau_diable", GridRx + 18f, 578f, 44f, 48f, 0.5f, 0f);
            if (ic != null && lit) { RectTransform irt = ic.rectTransform; _mapAnim.Add((now, st) => { if (irt != null) irt.localEulerAngles = new Vector3(0, 0, 9f * Mathf.Sin(st * 3f)); }); }
            string line = lit ? (mine ? "Ton anneau commande : clique une direction, la table part. Encore " + g.ringLeft + "." : SeatName(g.ringHolder) + " porte l'anneau du Diable : il choisit seul. Encore " + g.ringLeft + ".")
                : mine ? "L'anneau du Diable : " + g.ringMoves + " routes sans vote." : SeatName(g.ringHolder) + " porte l'anneau du Diable, éteint.";
            DebugRingLine = line;
            TextMeshProUGUI t = Txt(_phase, line, 18, lit ? WsGold : UiKit.Cream, lit, TextAlignmentOptions.MidlineLeft);
            t.textWrappingMode = TextWrappingModes.Normal; t.enableAutoSizing = true; t.fontSizeMin = 11; t.fontSizeMax = 17;
            PlaceTL(t.rectTransform, GridRx + 72f, 576f, 280f, 52f);
            if (g.canRing)
            {
                Button b = KitButton(_phase, "bouton_rouge", "ALLUMER L'ANNEAU", 1740f, 726f, 270f, 48f, 19f, UiKit.Cream, () => { Sfx.Play("foire_anneau", 1f); PlayFlow(FK.Ring); });
                DebugTarget("grid:anneau", b.targetGraphic);
            }
        }

        /// <summary>Un mot sur un petit carton crème : il se lit sur la moquette comme sur les portes sombres. Il ne prend pas le clic.</summary>
        private void FairNote(string text, float cx, float cy, float w, float tilt, Color ink, float h = 46f)
        {
            Image card = Img(_phase, "carton_note", "Carton " + text);
            card.raycastTarget = false;
            if (card.sprite == null) card.color = UiKit.Cream;
            Place(card.rectTransform, cx, cy, w, h);
            card.rectTransform.localEulerAngles = new Vector3(0f, 0f, tilt);
            TextMeshProUGUI t = Txt(card.rectTransform, text, 20, ink, true, TextAlignmentOptions.Center);
            t.raycastTarget = false; t.textWrappingMode = h > 50f ? TextWrappingModes.Normal : TextWrappingModes.NoWrap; t.lineSpacing = -12f;
            t.enableAutoSizing = true; t.fontSizeMin = 13; t.fontSizeMax = 20;
            Local(t.rectTransform, 0f, 0f, w - 28f, h * 0.82f - 8f);   // le papier du dessin n'occupe que 82 % de sa hauteur, trait compris
        }
    }
}
