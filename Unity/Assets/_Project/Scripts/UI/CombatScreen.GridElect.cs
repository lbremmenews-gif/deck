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
    /// « Qui sera Chef ? » sur la page de droite de la carte (Loïc, 13 décembre, 0 h 15, sur la capture de l'élection :
    /// « c'est vraiment laid, rends ça beau »). Avant : la rangée des joueurs, puis une seconde rangée de sceaux, un long paragraphe
    /// de règle et des phrases grises éparses. Maintenant, comme au tribunal et dans l'intro : les cartes des quatre héros debout sur le
    /// sol ocre, la couronne qui flotte au-dessus d'eux dans ses rayons, on vote en cliquant une carte et un bulletin plié s'y pose.
    /// Le nom de chacun s'écrit sur le sol, avec sa coche quand il a voté (le vote reste secret : on ne voit que son propre bulletin).
    /// Pièces : sol_chef (Docs/maquette-vfx/chefkit.js), picto_couronne, scene_couronnement_rayons, bulletin, coche_encre, attente_encre.
    /// Sans le sol, les sceaux à l'encre d'avant (CombatScreen.GridInk.cs) restent.
    /// </summary>
    public sealed partial class CombatScreen
    {
        // Agrandie le 24 décembre (le bas de la page restait vide) : la couronne (y 184 à 276), les cartes (204 x 318, y 292 à 610), le sol ocre
        // jusqu'à y 694 avec les noms dessus, une ligne d'aide à y 726 ; « ce qui a été dit » descend de ElectSaidDy (GridSaid, Grid.cs).
        private const float ElectCardY = 451f, ElectCardW = 204f, ElectCardH = 318f, ElectStep = 230f;
        private const float ElectCrownY = 230f, ElectCrownSize = 92f, ElectGroundY = 604f, ElectGroundH = 190f, ElectNameY = 636f, ElectNoteY = 663f, ElectHintY = 728f;
        private const float ElectSaidDy = 112f;
        private const float ElectBlankX = 1772f;
        // la tenture rouge derrière la couronne et les cartes (24 décembre, « trop austère ») ; Docs/maquette-vfx/tenture.js lit ces mesures
        private const float ElectClothY = 178f, ElectClothW = 940f, ElectClothH = 442f;

        private int _electBallotFor = -2;
        private float _electBallotAt = -10f;

        /// <summary>Pour les tests : le centre de chaque carte de l'élection (joueur → centre) ; la couronne est à l'écran.</summary>
        public readonly Dictionary<int, Vector2> DebugElectCards = new Dictionary<int, Vector2>();
        public bool DebugElectCrown { get; private set; }
        public string DebugElectHint { get; private set; } = "";
        /// <summary>Pour les tests : la note sous la carte du Chef sortant, avant traduction (vide : pas de Chef sortant).</summary>
        public string DebugElectNote { get; private set; } = "";

        /// <summary>Les pièces de la nouvelle élection sont là (le sol ocre ; le reste existe depuis longtemps).</summary>
        private bool GridElectStage => _art != null && _art.Ui("sol_chef") != null && _art.Ui("picto_couronne") != null;

        private static float ElectCardX(int i, int n) => RoseX + (i - (n - 1) * 0.5f) * ElectStep;

        private void GridElectCards(F.FlowView f, F.GridV g, int me)
        {
            F.SeatV mineSeat = f.seats.FirstOrDefault(s => s.player == me);
            bool voted = mineSeat != null && mineSeat.ready;
            int myVote = voted ? _gridElectPick : -2;
            DebugGridElectRing = myVote;
            DebugElectCards.Clear();
            DebugElectNote = "";
            int n = f.seats.Count;

            Image cloth = Img(_phase, "election_tenture", "Tenture"); cloth.raycastTarget = false;
            if (cloth.sprite == null) cloth.enabled = false;
            Place(cloth.rectTransform, RoseX, ElectClothY + ElectClothH * 0.5f, ElectClothW, ElectClothH);

            // la couronne en l'air, dans ses rayons (l'intro : la couronne flotte au-dessus des héros avant de tomber sur l'élu)
            Image rays = Img(_phase, "scene_couronnement_rayons", "Rayons de la couronne");
            Place(rays.rectTransform, RoseX, ElectCrownY, 190f, 190f);
            rays.color = new Color(1f, 1f, 1f, 0.9f);
            Image crown = Img(_phase, "picto_couronne", "Couronne");
            Place(crown.rectTransform, RoseX, ElectCrownY, ElectCrownSize, ElectCrownSize);
            DebugElectCrown = crown.sprite != null;
            RectTransform crt = crown.rectTransform, rrt = rays.rectTransform;
            _mapAnim.Add((now, st) =>
            {
                if (crt == null || rrt == null) return;
                crt.anchoredPosition = new Vector2(RoseX, -(ElectCrownY + 4f * Mathf.Sin(now * 1.6f)));
                crt.localEulerAngles = new Vector3(0f, 0f, 3f * Mathf.Sin(now * 1.1f));
                rrt.localEulerAngles = new Vector3(0f, 0f, -now * 9f);
                float k = 1f + 0.06f * Mathf.Sin(now * 1.6f + 1f);
                rrt.localScale = new Vector3(k, k, 1f);
            });

            // le sol ocre, sous les pieds des cartes
            Image ground = Img(_phase, "sol_chef", "Sol ocre");
            Place(ground.rectTransform, RoseX, ElectGroundY, 940f, ElectGroundH);

            for (int i = 0; i < n; i++)
            {
                F.SeatV s = f.seats[i];
                float cx = ElectCardX(i, n);
                bool self = s.player == me, outgoing = s.player == g.outgoing, can = !self && !outgoing;
                RectTransform card = BigCard(_phase, FlipNamed(s.classId), Deck.Vfx.CardFlipbook.Columns, Deck.Vfx.CardFlipbook.Rows, 12, 12f,
                    cx, ElectCardY, ElectCardW, ElectCardH, i % 2 == 0 ? -0.6f : 0.7f);
                card.name = "Carte de " + s.name;
                // le Chef sortant ne peut pas être réélu : sa carte pâlit (une teinte, pas de transparence : le sol ocre passait au travers
                // sur la maquette). Ma propre carte reste comme au tribunal, seulement sans clic.
                if (outgoing)
                    foreach (RawImage ri in card.GetComponentsInChildren<RawImage>()) ri.color = new Color(0.80f, 0.77f, 0.72f, 1f);
                // le nom sur le sol (« toi » pour sa propre carte, comme au tribunal), puis sa coche : a voté, ou réfléchit encore
                string label = self ? "toi" : ClueName(f, s.player, me);
                TextMeshProUGUI nm = Txt(_phase, label, 24, self ? TrSoft : UiKit.Ink, !self, TextAlignmentOptions.Center);
                if (self) nm.fontStyle = FontStyles.Italic;
                nm.textWrappingMode = TextWrappingModes.NoWrap;
                nm.enableAutoSizing = true; nm.fontSizeMin = 14; nm.fontSizeMax = 24;
                Place(nm.rectTransform, cx, ElectNameY, 172f, 32f);
                float tw = Mathf.Min(172f, nm.Measure(label).x);
                // un Chef trop lent ne vote pas (bulletin blanc d'office) : pas de coche, la note le dit. Celui de l'étage d'avant, lui, vote comme les
                // autres (26 décembre, vu en ligne : la note disait « ne vote pas » pendant que toute la table attendait son bulletin)
                bool silent = outgoing && g.outgoingMute;
                if (!silent)
                {
                    Image mark = Img(_phase, s.ready ? "coche_encre" : "attente_encre", s.ready ? "A voté" : "Réfléchit encore");
                    Place(mark.rectTransform, cx + tw * 0.5f + 18f, ElectNameY, 24f, 24f);
                }
                if (outgoing)
                {
                    DebugElectNote = silent ? "Chef sortant · ne vote pas" : "Chef sortant";
                    TextMeshProUGUI no = Txt(_phase, DebugElectNote, 18, UiKit.Ink, false);
                    no.fontStyle = FontStyles.Italic;
                    no.textWrappingMode = TextWrappingModes.NoWrap;
                    no.enableAutoSizing = true; no.fontSizeMin = 12; no.fontSizeMax = 18;
                    // 186 de large (210 avant) : sous la carte de droite, la note touchait le bord du sol ocre (capture du 18 décembre)
                    Place(no.rectTransform, cx, ElectNoteY, 186f, 24f);
                }
                else if (g.conclave && s.player == g.chief)
                {
                    // le Conclave : le Chef en place est rééligible (sa carte reste nette et cliquable) ; voter pour lui, c'est le garder
                    TextMeshProUGUI no = Txt(_phase, "Chef en place", 18, UiKit.Ink, true);
                    no.fontStyle = FontStyles.Italic;
                    Place(no.rectTransform, cx, ElectNoteY, 200f, 24f);
                }
                if (can && !voted)
                {
                    int target = s.player;
                    Image hit = Img(_phase, "__aucun", "Voter pour " + s.name);
                    hit.sprite = null; hit.color = new Color(1f, 1f, 1f, 0.004f);
                    hit.canvasRenderer.cullTransparentMesh = false;
                    Place(hit.rectTransform, cx, ElectCardY, ElectCardW + 20f, ElectCardH + 20f);
                    PressClick(hit, () => { _gridElectPick = target; PlayFlow(FK.Elect, target); });
                    // au survol, la carte se soulève (comme au tribunal) ; elle reste sous la couronne
                    HoverLift.Add(hit, card, new Vector2(0f, -10f));
                    DebugTarget("grid:elect" + target, hit);
                }
                DebugElectCards[s.player] = new Vector2(cx, ElectCardY);
            }

            // mon bulletin, plié, posé sur la carte choisie (rien sur les autres : le vote est secret)
            int ci = myVote >= 0 ? f.seats.FindIndex(s => s.player == myVote) : -1;
            if (ci >= 0) ElectBallot(new Vector2(ElectCardX(ci, n) + 24f, ElectCardY + 42f), myVote); // au-dessus du nom écrit sur la carte
            else _electBallotFor = myVote;

            // une ligne sous le sol : ce qu'on fait, ou qui on attend ; à droite, le vote blanc (quelques mots soulignés et un petit bulletin)
            List<string> waiting = f.seats.Where(s => !s.ready && s.player != me).Select(s => MidName(ClueName(f, s.player, me))).ToList();
            string hint = !voted ? (g.conclave ? (g.chief == me ? "Tu es le Chef en place : vote pour un autre, ou blanc." : "Clique la carte de celui que tu veux pour Chef.") : "Clique la carte de celui que tu veux pour Chef.")
                : waiting.Count == 0 ? "Tout le monde a voté."
                : (me == g.outgoing && g.outgoingMute ? "Trop lent : tu ne votes pas. " : myVote == -1 ? "Tu votes blanc. " : "Ton bulletin est posé. ") + "On attend " + JoinEt(waiting) + ".";
            DebugElectHint = hint;
            TextMeshProUGUI ht = Txt(_phase, hint, 25, voted ? CountGrey : UiKit.Ink, !voted, TextAlignmentOptions.MidlineLeft);
            if (voted) ht.fontStyle = FontStyles.Italic;
            ht.textWrappingMode = TextWrappingModes.NoWrap;
            ht.enableAutoSizing = true; ht.fontSizeMin = 16; ht.fontSizeMax = 25;
            PlaceTL(ht.rectTransform, GridRx + 12f, ElectHintY - 17f, ElectBlankX - 126f - GridRx - 12f, 34f);

            bool blank = myVote == -1;
            Image slip = Img(_phase, blank ? "bulletin_pose" : "bulletin_attendu", "Bulletin blanc");
            Place(slip.rectTransform, ElectBlankX - 80f, ElectHintY, 42f, 30f);
            if (voted && !blank) slip.color = new Color(1f, 1f, 1f, 0.45f);
            TextMeshProUGUI w = Txt(_phase, blank ? "<u>tu votes blanc</u>" : "<u>voter blanc</u>", 23, blank ? UiKit.Red : voted ? CountGrey : UiKit.Ink, false, TextAlignmentOptions.MidlineLeft);
            w.fontStyle = FontStyles.Italic;
            w.textWrappingMode = TextWrappingModes.NoWrap;
            w.enableAutoSizing = true; w.fontSizeMin = 14; w.fontSizeMax = 23;
            PlaceTL(w.rectTransform, ElectBlankX - 50f, ElectHintY - 16f, 154f, 32f);
            if (!voted)
            {
                Image hitW = Img(_phase, "__aucun", "Vote blanc");
                hitW.sprite = null; hitW.color = new Color(1f, 1f, 1f, 0.004f);
                hitW.canvasRenderer.cullTransparentMesh = false;
                PlaceTL(hitW.rectTransform, ElectBlankX - 106f, ElectHintY - 20f, 212f, 40f);
                PressClick(hitW, () => { _gridElectPick = -1; PlayFlow(FK.Elect, -1); });
                HoverLift.Add(hitW, slip.rectTransform, new Vector2(0f, -4f));
                DebugTarget("grid:elect-1", hitW);
            }
        }

        /// <summary>« A », « A et B », « A, B et C ».</summary>
        private static string JoinEt(List<string> xs)
            => xs.Count <= 1 ? string.Join("", xs) : string.Join(", ", xs.Take(xs.Count - 1)) + " et " + xs[xs.Count - 1];

        /// <summary>Le bulletin plié se pose sur la carte choisie (0,35 s, petit rebond), comme au tribunal.</summary>
        private void ElectBallot(Vector2 to, int target)
        {
            if (target != _electBallotFor) { _electBallotFor = target; _electBallotAt = Now; Sfx.Play("vote", 0.8f); }
            RectTransform b = UiKit.Rect("Bulletin plié", _phase);
            Place(b, to.x, to.y, 96f, 66f);
            Image paper = Img(b, "bulletin", "Papier");
            Local(paper.rectTransform, 0f, 0f, 96f, 66f);
            if (paper.sprite == null) paper.color = TicketPaper;
            Vector2 from = to + new Vector2(50f, -260f);
            float at = _electBallotAt;
            System.Action<float, float> anim = (now, st) =>
            {
                if (b == null) return;
                float u = Mathf.Clamp01((now - at) / 0.35f);
                float e = 1f - (1f - u) * (1f - u);
                Vector2 p = Vector2.Lerp(from, to, e);
                float hop = Mathf.Sin(u * Mathf.PI) * -40f;
                b.anchoredPosition = new Vector2(p.x, -(p.y + hop));
                float sq = u >= 1f ? 1f : 1f + 0.08f * Mathf.Sin(u * Mathf.PI * 2f);
                b.localScale = new Vector3(sq, 1f / sq, 1f);
                b.localEulerAngles = new Vector3(0f, 0f, -(8f + (1f - e) * 25f));
            };
            anim(Now, 0f);
            _mapAnim.Add(anim);
        }
    }
}
