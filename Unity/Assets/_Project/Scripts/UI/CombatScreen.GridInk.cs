using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;
using FK = Deck.Rules.Flow.IntentKind;

namespace Deck.UI
{
    /// <summary>
    /// La page de droite du livre, sur l'écran de la carte, dessinée à l'encre au lieu de boîtes et de boutons
    /// (Loïc, 10 décembre, 21 h 03, sur « Où aller ? » : « j'aime pas, c'est pas beau, rends ça agréable à regarder »).
    /// Où aller : une rose des vents ; on montre une branche, la sienne prend un lavis rouge, les sceaux des autres se posent au bout
    /// de la leur, une branche qui sort de la carte est raturée. Qui sera Chef : les sceaux des candidats, un rond à l'encre rouge autour
    /// de son vote. Les pièces viennent de Docs/maquette-vfx/pagekit.js (Resources/Ui) ; sans elles, l'ancienne page reste.
    /// </summary>
    public sealed partial class CombatScreen
    {
        /// <summary>Les pièces dessinées de la page sont là (sinon : boîtes et boutons, comme avant).</summary>
        private bool GridInk => _art != null && _art.Ui("rose_vents") != null && _art.Ui("cercle_encre") != null;

        /// <summary>Pour les tests : la rose des vents est à l'écran ; le sceau de qui l'on a choisi est entouré à l'encre.</summary>
        public bool DebugGridRose { get; private set; }
        public int DebugGridElectRing { get; private set; } = -2;

        private const float RoseX = 1415f, RoseY = 470f, RoseSize = 280f;

        // ------------------------------------------------------------------ où aller : la rose des vents

        private void GridMoveRose(F.FlowView f, F.GridV g, int me)
        {
            // la direction votée par tous (les règles du jeu depuis le 18 décembre) : la boussole vivante (CombatScreen.Compass.cs) ;
            // la rose ci-dessous reste pour « Le Chef tranche » (règle éteinte, gardée par ses essais) et quand les pièces manquent
            if (!(g.chiefDecides && g.chief >= 0) && GridCompassArt) { GridMoveCompass(f, g, me); return; }
            DebugGridRose = true;
            int mine = me >= 0 && me < g.votes.Count ? g.votes[me] : -2;
            // « Le Chef tranche » : la rose ne se clique que chez le Chef ; les autres la lisent (ce qu'il y a derrière chaque branche)
            bool route = g.chiefDecides && g.chief >= 0, pick = !route || g.chief == me;
            float k = RoseSize / 300f, tip = 136f * k;
            // la branche qu'on montre : un lavis rouge sous la rose
            if (mine >= 0 && mine < 4)
            {
                Image wash = Img(_phase, "rose_rouge_" + mine, "Ma direction");
                Place(wash.rectTransform, RoseX, RoseY, RoseSize, RoseSize);
            }
            // au survol, le lavis de la branche visée monte doucement (sous la rose, lui aussi)
            var hover = new Image[4];
            for (int d = 0; d < 4; d++)
            {
                if (!g.dirs.Contains(d) || d == mine || !pick) continue;
                hover[d] = Img(_phase, "rose_rouge_" + d, "Survol " + GridDirNames[d]);
                Place(hover[d].rectTransform, RoseX, RoseY, RoseSize, RoseSize);
            }
            Image rose = Img(_phase, "rose_vents", "Rose des vents");
            Place(rose.rectTransform, RoseX, RoseY, RoseSize, RoseSize);

            for (int d = 0; d < 4; d++)
            {
                int dd = d;
                bool can = g.dirs.Contains(d);
                F.GridCaseV to = g.cases.FirstOrDefault(c => c.x == g.x + GridDx[dd] && c.y == g.y + GridDy[dd]);
                string cap = !can || to == null ? "le bord de la carte" : to.done ? "déjà traversée" : to.kind == 0 ? (g.floors > 1 && !g.seesAround ? "seul le Chef la voit" : "face cachée") : GridKindName(to.kind);
                if (!can)
                {
                    Image cross = Img(_phase, "rose_barre_" + d, "Raturé " + GridDirNames[d]);
                    Place(cross.rectTransform, RoseX, RoseY, RoseSize, RoseSize);
                }
                // la zone qu'on clique : la branche et son nom
                bool vertical = d % 2 == 0;
                float sx = d == 1 ? 1f : d == 3 ? -1f : 0f, sy = d == 2 ? 1f : d == 0 ? -1f : 0f;
                Image hit = GridBox(_phase, new Color(1f, 1f, 1f, 0f), "Aller " + GridDirNames[d]);
                Place(hit.rectTransform, RoseX + sx * (tip * 0.62f + 14f), RoseY + sy * (tip * 0.62f + 14f), vertical ? 96f : tip + 40f, vertical ? tip + 40f : 96f);
                if (!pick) hit.raycastTarget = false;
                if (can && pick)
                {
                    MakeClickable(hit, () => PlayFlow(FK.MapMove, dd));
                    if (hover[d] != null)
                    {
                        Button bt = hit.GetComponent<Button>();
                        bt.transition = Selectable.Transition.ColorTint;
                        bt.targetGraphic = hover[d];
                        ColorBlock cb = bt.colors;
                        cb.normalColor = new Color(1f, 1f, 1f, 0f); cb.selectedColor = cb.normalColor;
                        cb.highlightedColor = new Color(1f, 1f, 1f, 0.55f); cb.pressedColor = new Color(1f, 1f, 1f, 0.9f);
                        cb.fadeDuration = 0.12f;
                        bt.colors = cb;
                        hover[d].canvasRenderer.SetColor(cb.normalColor);
                    }
                    DebugTarget("grid:dir" + d, hit);
                    DebugGridDirs++;
                }
                // le nom de la branche, au bout ; ce qu'il y a derrière, en italique ; les sceaux de ceux qui la montrent
                Color ink = d == mine ? UiKit.Red : can ? UiKit.Ink : CountGrey;
                TextMeshProUGUI lab = Txt(_phase, GridDirNames[d], 28, ink, true, vertical ? TextAlignmentOptions.Center : d == 1 ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.MidlineRight, 4);
                lab.textWrappingMode = TextWrappingModes.NoWrap;
                TextMeshProUGUI note = Txt(_phase, cap, 18, can ? UiKit.Ink : CountGrey, false, vertical ? TextAlignmentOptions.MidlineLeft : d == 1 ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.MidlineRight);
                note.fontStyle = FontStyles.Italic;
                note.enableAutoSizing = true; note.fontSizeMin = 12; note.fontSizeMax = 18;
                note.textWrappingMode = TextWrappingModes.NoWrap;
                List<F.SeatV> who = f.seats.Where(s => s.player < g.votes.Count && g.votes[s.player] == dd).ToList();
                const float seal = 28f, gap = 4f;
                float row = who.Count * (seal + gap) - gap;
                if (vertical)
                {
                    float y = RoseY + sy * (tip + 22f);
                    Place(lab.rectTransform, RoseX, y, 120f, 34f);
                    PlaceTL(note.rectTransform, RoseX + 62f, y - 14f, 330f, 28f);
                    for (int j = 0; j < who.Count; j++) GridSeal(who[j], RoseX - 62f - row + j * (seal + gap) + seal * 0.5f, y, seal);
                }
                else
                {
                    float x0 = RoseX + sx * (tip + 10f);
                    PlaceTL(lab.rectTransform, sx > 0 ? x0 : x0 - 200f, RoseY - 17f, 200f, 34f);
                    PlaceTL(note.rectTransform, sx > 0 ? x0 : x0 - 300f, RoseY + 18f, 300f, 26f);
                    for (int j = 0; j < who.Count; j++)
                    {
                        float x = sx > 0 ? x0 + 14f + j * (seal + gap) : x0 - 14f - j * (seal + gap);
                        GridSeal(who[j], x, RoseY + 62f, seal);
                    }
                }
            }
            if (route) { GridRouteHint(f, g, me, pick); return; }
            TextMeshProUGUI hint = Txt(_phase, mine >= 0 ? "Tu montres le " + GridDirNames[mine].ToLowerInvariant() + ". Tu peux encore changer." : "Clique une branche de la rose, ou une case voisine sur la carte.", 16, CountGrey, false, TextAlignmentOptions.TopLeft);
            hint.fontStyle = FontStyles.Italic;
            hint.textWrappingMode = TextWrappingModes.Normal;
            hint.enableAutoSizing = true; hint.fontSizeMin = 12; hint.fontSizeMax = 16;
            PlaceTL(hint.rectTransform, GridRx, RoseY + 112f, 260f, 46f);
        }

        /// <summary>Le sceau d'un joueur (le signe de sa classe), posé au centre (x, y).</summary>
        private Image GridSeal(F.SeatV s, float x, float y, float size)
        {
            Image sg = Img(_phase, "signe_" + s.classId, "Sceau de " + s.name);
            Place(sg.rectTransform, x, y, size, size);
            return sg;
        }

        // ------------------------------------------------------------------ qui sera Chef : les sceaux des candidats

        private void GridElectSeals(F.FlowView f, F.GridV g, int me)
        {
            F.SeatV mineSeat = f.seats.FirstOrDefault(s => s.player == me);
            bool voted = mineSeat != null && mineSeat.ready;
            DebugGridElectRing = voted ? _gridElectPick : -2;
            const float y = 372f, size = 84f;
            for (int i = 0; i < f.seats.Count; i++)
            {
                F.SeatV s = f.seats[i];
                float cx = GridSeatX(i);
                bool can = s.player != me && s.player != g.outgoing;
                int target = s.player;
                bool picked = voted && _gridElectPick == target;
                Image sign = GridSeal(s, cx, y, size);
                TextMeshProUGUI nm = Txt(_phase, ClueName(f, s.player, me), 19, can ? UiKit.Ink : CountGrey, true, TextAlignmentOptions.Center);
                nm.enableAutoSizing = true; nm.fontSizeMin = 13; nm.fontSizeMax = 19;
                Place(nm.rectTransform, cx, y + 70f, 210f, 28f);
                if (!can)
                {
                    sign.color = new Color(1f, 1f, 1f, 0.35f);
                    TextMeshProUGUI no = Txt(_phase, s.player == me ? "toi" : "Chef sortant", 16, CountGrey, false);
                    no.fontStyle = FontStyles.Italic;
                    Place(no.rectTransform, cx, y + 98f, 210f, 24f);
                    continue;
                }
                if (picked)
                {
                    Image ring = Img(_phase, "cercle_encre", "Mon vote");
                    Place(ring.rectTransform, cx, y, size + 28f, size + 28f);
                    TextMeshProUGUI mv = Txt(_phase, "mon vote", 16, UiKit.Red, false);
                    mv.fontStyle = FontStyles.Italic;
                    Place(mv.rectTransform, cx, y + 98f, 210f, 24f);
                }
                if (!voted)
                {
                    Image hit = GridBox(_phase, new Color(1f, 1f, 1f, 0f), "Voter pour " + s.name);
                    Place(hit.rectTransform, cx, y + 14f, 200f, 140f);
                    MakeClickable(hit, () => { _gridElectPick = target; PlayFlow(FK.Elect, target); });
                    // au survol, le sceau monte un peu (comme les cartes)
                    HoverLift.Add(hit, sign.rectTransform, new Vector2(0f, 6f));
                    DebugTarget("grid:elect" + target, hit);
                }
            }
            // le vote blanc : quelques mots soulignés, pas un bouton
            bool blank = voted && _gridElectPick == -1;
            TextMeshProUGUI w = Txt(_phase, blank ? "<u>Tu votes blanc</u>" : "<u>Voter blanc</u>", 19, blank ? UiKit.Red : voted ? CountGrey : UiKit.Ink, false);
            w.fontStyle = FontStyles.Italic;
            Place(w.rectTransform, RoseX, 520f, 260f, 32f);
            if (!voted)
            {
                Image hitW = GridBox(_phase, new Color(1f, 1f, 1f, 0f), "Vote blanc");
                Place(hitW.rectTransform, RoseX, 520f, 220f, 40f);
                MakeClickable(hitW, () => { _gridElectPick = -1; PlayFlow(FK.Elect, -1); });
                DebugTarget("grid:elect-1", hitW);
            }
            int n = f.seats.Count(s => s.ready);
            WaitLine(_phase, (voted ? "Tu as voté. " : "Clique un sceau pour voter. ") + n + " vote" + (n > 1 ? "s" : "") + " sur " + f.seats.Count + ".", 580f, RoseX, 900f);
        }
    }
}
