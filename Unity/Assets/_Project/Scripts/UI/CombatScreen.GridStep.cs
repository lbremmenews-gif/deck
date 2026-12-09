using System.Collections.Generic;
using System.Linq;
using Deck.Authority;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// « Le pas » sur la grande carte. Avant, le vote de direction finissait et l'écran sautait d'un coup au combat ou à l'événement :
    /// personne ne voyait où la table venait d'aller. Maintenant, à chaque pas, la carte passe devant une seconde et demie :
    /// le cadre rouge « ICI » glisse de l'ancienne case à la nouvelle, les cases que la table découvre se retournent une à une,
    /// et une ligne dit la direction et ce qu'il y a sur la case. La scène ne prend aucun clic : on peut jouer dessous.
    /// </summary>
    public sealed partial class CombatScreen
    {
        /// <summary>Interrupteur : faux, plus de scène du pas (secours).</summary>
        public static bool GridStepScene = true;

        private RectTransform _stepLayer;
        private int _stepLastPos = -1, _stepLastSteps = -1;
        private readonly HashSet<int> _stepSeen = new HashSet<int>();

        /// <summary>Pour le test : nombre de pas montrés, la ligne écrite, le nombre de cases retournées, et si la scène est à l'écran.</summary>
        public int DebugGridSteps;
        public string DebugGridStepLine = "";
        public int DebugGridStepFlips;
        public bool DebugGridStepOpen => _stepLayer != null;

        private const float StepLife = 1.55f, StepFade = 0.22f;

        /// <summary>Appelé à chaque vue : si la table vient de faire un pas, la scène se joue.</summary>
        private void DrawGridStep(PlayerView v, F.FlowView f)
        {
            F.GridV g = f != null ? f.grid : null;
            if (v == null || g == null || !g.on || g.cases.Count == 0) { _stepLastSteps = -1; _stepLastPos = -1; _stepSeen.Clear(); return; }
            int n = Mathf.Max(1, g.n);
            int pos = g.x + g.y * n;
            bool stepped = _stepLastSteps >= 0 && g.steps == _stepLastSteps + 1 && pos != _stepLastPos && _stepLastPos >= 0;
            if (stepped && GridStepScene && !v.over)
            {
                var fresh = new List<int>();
                foreach (F.GridCaseV c in g.cases)
                    if (c.seen && !_stepSeen.Contains(c.x + c.y * n) && !(c.x == g.x && c.y == g.y)) fresh.Add(c.x + c.y * n);
                GridStepShow(v, f, _stepLastPos, fresh);
            }
            _stepLastSteps = g.steps; _stepLastPos = pos;
            _stepSeen.Clear();
            foreach (F.GridCaseV c in g.cases) if (c.seen) _stepSeen.Add(c.x + c.y * n);
        }

        /// <summary>Pour le test : rejoue le dernier pas (de l'avant-dernière case du chemin à la dernière ; les voisines vues se retournent).</summary>
        public bool DebugGridStepReplay()
        {
            F.FlowView f = Flow;
            F.GridV g = f != null ? f.grid : null;
            if (_v == null || g == null || !g.on || g.trail.Count < 2) return false;
            int n = Mathf.Max(1, g.n), from = g.trail[g.trail.Count - 2];
            var fresh = new List<int>();
            foreach (F.GridCaseV c in g.cases)
                if (c.seen && Mathf.Abs(c.x - g.x) + Mathf.Abs(c.y - g.y) == 1 && c.x + c.y * n != from) fresh.Add(c.x + c.y * n);
            GridStepShow(_v, f, from, fresh);
            return true;
        }

        private void GridStepShow(PlayerView v, F.FlowView f, int from, List<int> fresh)
        {
            if (_topStage == null) return;
            if (_stepLayer != null) Destroy(_stepLayer.gameObject);
            F.GridV g = f.grid;
            int n = Mathf.Max(1, g.n);
            const float cell = 86f, y0 = 150f;
            float x0 = (StageW - cell * 9f) * 0.5f, s = cell - 6f;

            RectTransform layer = UiKit.Rect("Le pas", _topStage);
            layer.anchorMin = layer.anchorMax = new Vector2(0f, 1f);
            layer.pivot = new Vector2(0f, 1f);
            layer.sizeDelta = new Vector2(StageW, StageH);
            layer.anchoredPosition = Vector2.zero;
            _stepLayer = layer;
            var cg = layer.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0f; cg.blocksRaycasts = false; cg.interactable = false;   // la scène ne prend aucun clic

            Image veil = GridBox(layer, new Color(0.114f, 0.102f, 0.137f, 0.62f), "Voile");
            PlaceTL(veil.rectTransform, -400f, 66f, StageW + 800f, StageH + 400f);   // sous la barre du haut, comme la carte ouverte avec C
            Image paper = GridBox(layer, UiKit.Hex(0xe6dfcc), "Feuille");
            PlaceTL(paper.rectTransform, x0 - 30f, 84f, cell * 9f + 60f, 66f + cell * 9f + 50f);
            UiKit.InkOutline(paper.gameObject, 4f);
            TextMeshProUGUI title = Txt(layer, "LE PARADIS  ·  PAS " + g.steps, 26, UiKit.Ink, true, TextAlignmentOptions.Center, 4);
            Place(title.rectTransform, StageW * 0.5f, 114f, cell * 9f, 40f);

            // le plateau tel qu'il est après le pas, sans son cadre « ICI » : c'est le pion ci-dessous qui le porte
            int dc = DebugGridCases, ds = DebugGridSeen, dl = DebugGridLit, dr = DebugGridRigged;
            GridBoard(layer, v, f, x0, y0, cell, false, true);
            DebugGridCases = dc; DebugGridSeen = ds; DebugGridLit = dl; DebugGridRigged = dr;

            // les cases que la table découvre : d'abord leur dos, qui se retournera
            var covers = new List<RectTransform>();
            foreach (int idx in fresh.Take(8))
            {
                F.GridCaseV c = g.cases.FirstOrDefault(q => q.x + q.y * n == idx);
                if (c == null) continue;
                Color region = UiKit.Hex(GridRegionHex[Mathf.Clamp(c.region, 0, 6)]);
                Image cov = GridBox(layer, Color.Lerp(GridBack, region, 0.4f), "Dos de la case");
                Place(cov.rectTransform, x0 + (c.x + 0.5f) * cell, y0 + (c.y + 0.5f) * cell, s, s);
                covers.Add(cov.rectTransform);
            }

            // le pion : le cadre rouge et son étiquette « ICI »
            float ax = x0 + (from % n + 0.5f) * cell, ay = y0 + (from / n + 0.5f) * cell;
            float bx = x0 + (g.x + 0.5f) * cell, by = y0 + (g.y + 0.5f) * cell;
            RectTransform pawn = UiKit.Rect("Pion", layer);
            Place(pawn, ax, ay, s, s);
            GridFrame(pawn, s + 6f, UiKit.Red, 6f);
            Image tag = GridBox(pawn, UiKit.Red, "Ici");
            Local(tag.rectTransform, -s * 0.5f + 19f, -s * 0.5f + 12f, 32f, 17f);
            TextMeshProUGUI it = Txt(tag.transform, "ICI", 11, UiKit.Cream, true);
            UiKit.Stretch(it.rectTransform);

            // la ligne du bas : la direction, et ce qu'il y a sur la case (ce que ce joueur en voit)
            int dx = g.x - from % n, dy = g.y - from / n;
            string dir = dx == 0 && dy == -1 ? "Vers le nord" : dx == 1 && dy == 0 ? "Vers l'est" : dx == 0 && dy == 1 ? "Vers le sud" : dx == -1 && dy == 0 ? "Vers l'ouest" : "";
            F.GridCaseV here = g.cases.FirstOrDefault(q => q.x == g.x && q.y == g.y);
            string what = here != null && here.kind != 0 ? GridKindName(here.kind) : "";
            string line = dir.Length > 0 && what.Length > 0 ? dir + "  ·  " + what : dir + what;
            DebugGridSteps++; DebugGridStepLine = line; DebugGridStepFlips = covers.Count;
            TextMeshProUGUI cap = Txt(layer, line, 24, UiKit.Ink, true, TextAlignmentOptions.Center, 2);
            Place(cap.rectTransform, StageW * 0.5f, y0 + cell * 9f + 24f, cell * 9f, 34f);

            float start = Now;
            bool landed = false;
            int flipped = 0;
            Sfx.Play("chemin", 0.45f, 1.0f);
            _fezAnim.Add(now =>
            {
                if (layer == null) return false;
                float t = now - start;
                if (t >= StepLife + StepFade)
                {
                    if (_stepLayer == layer) _stepLayer = null;
                    Destroy(layer.gameObject);
                    return false;
                }
                cg.alpha = t < StepLife ? Mathf.Clamp01(t / 0.12f) : Mathf.Clamp01(1f - (t - StepLife) / StepFade);
                // 0,15 à 0,6 s : le pion glisse, avec un petit saut
                float e = Mathf.Clamp01((t - 0.15f) / 0.45f);
                e = e * e * (3f - 2f * e);
                float hop = Mathf.Sin(e * Mathf.PI);
                Place(pawn, Mathf.Lerp(ax, bx, e), Mathf.Lerp(ay, by, e) - hop * 10f, s, s);
                float land = Mathf.Clamp01((t - 0.6f) / 0.18f);
                float squash = t >= 0.6f ? Mathf.Sin(land * Mathf.PI) * 0.08f : 0f;
                pawn.localScale = new Vector3(1f + hop * 0.1f + squash, 1f + hop * 0.1f - squash, 1f);
                if (!landed && t >= 0.6f) { landed = true; Sfx.Play("etape", 0.55f, 1.0f); }
                // puis les cases découvertes se retournent, l'une après l'autre
                for (int k = 0; k < covers.Count; k++)
                {
                    RectTransform cov = covers[k];
                    if (cov == null) continue;
                    float ft = Mathf.Clamp01((t - (0.68f + k * 0.09f)) / 0.16f);
                    cov.localScale = new Vector3(1f - ft, 1f, 1f);
                    if (ft > 0f && k >= flipped) { flipped = k + 1; Sfx.Play("carte_pioche", 0.3f, 1.15f + k * 0.05f); }
                }
                return true;
            });
        }
    }
}
