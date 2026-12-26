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
        private int _stepLastPos = -1, _stepLastSteps = -1, _stepLastFloor = -1;
        private int _passageFloor = -1;   // l'étage dont le film du passage est déjà parti (ou a manqué) : il ne part qu'une fois par étage
        private bool _floorWaits, _floorGo;   // le nouvel étage attend qu'on referme la page ouverte (le verdict du tribunal) ; elle vient de l'être
        private readonly HashSet<int> _stepSeen = new HashSet<int>();

        /// <summary>Pour le test : nombre de pas montrés, la ligne écrite, le nombre de cases retournées, et si la scène est à l'écran.</summary>
        public int DebugGridSteps;
        public string DebugGridStepLine = "";
        public int DebugGridStepFlips;
        public bool DebugGridStepOpen => _stepLayer != null;

        private const float StepLife = 1.55f, StepFade = 0.22f;

        /// <summary>
        /// Un combat commence : l'entracte (ou le film du combat final) passe devant la scène du pas, qui s'en va. Elle se jouait dessous, personne ne
        /// la voyait ; depuis que l'horloge attend la fin de l'entracte (Juice.Hold), elle serait passée après lui, par-dessus l'ouverture du combat.
        /// </summary>
        public void DropStep()
        {
            if (_stepLayer == null) return;
            Destroy(_stepLayer.gameObject); _stepLayer = null;
        }

        /// <summary>Appelé à chaque vue : si la table vient de faire un pas, la scène se joue.</summary>
        private void DrawGridStep(PlayerView v, F.FlowView f)
        {
            F.GridV g = f != null ? f.grid : null;
            if (v == null || g == null || !g.on || g.cases.Count == 0) { _stepLastSteps = -1; _stepLastPos = -1; _stepLastFloor = -1; _passageFloor = -1; _stepSeen.Clear(); return; }
            int n = Mathf.Max(1, g.n);
            int pos = g.x + g.y * n;
            // un nouvel étage : sa pancarte passe devant (dès que l'écran de la carte est là), et on ne joue pas de « pas » entre deux cartes
            if (g.floors > 1 && g.floor != _stepLastFloor)
            {
                bool climbed = _stepLastFloor >= 0 && g.floor == _stepLastFloor + 1;   // la table vient de passer une Porte (pas une partie reprise en route)
                // au dernier étage, le tribunal s'ouvre dès l'arrivée : le film du passage passe avant lui, pas une fois le procès fini
                // (la pancarte, elle, attend toujours la carte : après le procès, elle redit où l'on est)
                if (climbed && (F.FlowPhase)f.phase == F.FlowPhase.Tribunal && _passageFloor != g.floor && GridStepScene && !v.over) { _passageFloor = g.floor; PassageFilm(f, g); }
                if (!GridPhaseOf((F.FlowPhase)f.phase)) return;   // un combat, un coffre, le Conseil : la pancarte attendra la carte
                // au tout début de la partie, « Les pistes de la Taupe » et « Le Chef de l'étage » s'ouvrent avant tout : la pancarte couvrait la première
                // (parties entières du 26 décembre sur le PC), puis plus haut « La Porte a bougé ». On les lit d'abord, puis l'étage s'annonce.
                // Le film du passage, lui, passe tout de suite : il prend tout l'écran, et la page est là quand il finit
                bool page = (F.FlowPhase)f.phase == F.FlowPhase.MapInfo && GridStepScene && !v.over;
                if (page && (!climbed || _passageFloor == g.floor)) return;
                // une page est ouverte (le verdict du tribunal, juste avant de monter) : le film ou la pancarte la couvraient (vu en filmant le jeu,
                // 25 décembre). On la lit d'abord ; l'étage s'annonce quand on la referme
                if (!_floorGo && GridStepScene && !v.over && (NoticeOpen || NoticeWanted(v, f)))
                {
                    if (FilmPlayer.Playing) _passageFloor = g.floor;   // un film passe déjà (la Délivrance) : après le verdict, la pancarte suffit
                    FloorAfterNotice();
                    return;
                }
                // on vient de monter : le film du passage (la page du Livre se tourne) ; sans film, la pancarte
                bool film = climbed && _passageFloor != g.floor && GridStepScene && !v.over && PassageFilm(f, g);
                _passageFloor = g.floor;
                if (page && !film) return;   // la pancarte attend la carte
                _stepLastFloor = g.floor;
                _stepLastSteps = g.steps; _stepLastPos = pos;
                _stepSeen.Clear();
                foreach (F.GridCaseV c in g.cases) if (c.kind != 0) _stepSeen.Add(c.x + c.y * n);
                if (GridStepScene && !v.over && !film) GridFloorShow(g);
                return;
            }
            bool stepped = _stepLastSteps >= 0 && g.steps == _stepLastSteps + 1 && pos != _stepLastPos && _stepLastPos >= 0;
            if (stepped && GridStepScene && !v.over)
            {
                // ce que CE joueur découvre : la case d'arrivée d'abord (elle se retourne quand le pion s'y pose), puis, pour le Chef, ses voisines
                var fresh = new List<int>();
                if (!_stepSeen.Contains(pos)) fresh.Add(pos);
                foreach (F.GridCaseV c in g.cases)
                    if (c.kind != 0 && !_stepSeen.Contains(c.x + c.y * n) && !(c.x == g.x && c.y == g.y)) fresh.Add(c.x + c.y * n);
                GridStepShow(v, f, _stepLastPos, fresh);
            }
            _stepLastSteps = g.steps; _stepLastPos = pos;
            _stepSeen.Clear();
            foreach (F.GridCaseV c in g.cases) if (c.kind != 0) _stepSeen.Add(c.x + c.y * n);
        }

        /// <summary>Le nouvel étage s'annonce (son film, ou sa pancarte) dès que la page ouverte est refermée.</summary>
        private void FloorAfterNotice()
        {
            if (_floorWaits) return;
            _floorWaits = Narrator.FloorWaits = true;
            _fezAnim.Add(now =>
            {
                if (NoticeOpen || FilmPlayer.Playing || HostWaits) return Narrator.FloorWaits = true;   // la réplique du nouvel étage attend aussi ; et le nouvel hôte passe avant (la pancarte se jouait sous sa cinématique)
                _floorWaits = Narrator.FloorWaits = false;
                F.FlowView f = Flow;
                if (_v == null || f == null) return false;
                _floorGo = true;
                try { DrawGridStep(_v, f); } finally { _floorGo = false; }
                return false;
            });
        }

        /// <summary>Une page à lire est ouverte (un compte rendu, un lieu de la carte) : la pancarte de l'étage ne se pose pas dessus.</summary>
        private bool PageToRead => NoticeOpen || (Flow != null && (F.FlowPhase)Flow.phase == F.FlowPhase.MapInfo);
        private bool FloorSignOpen => _stepLayer != null && _stepLayer.name == FloorSignName;
        private const string FloorSignName = "Nouvel étage";

        /// <summary>Pour le test : nombre de pancartes d'étage montrées, et ce que disait la dernière.</summary>
        public int DebugGridFloorScenes;
        public string DebugGridFloorLine = "";
        private const float FloorLife = 2.4f;

        /// <summary>Ce qu'on trouve à chaque étage, en une ligne (les décors du bestiaire).</summary>
        private static string GridFloorTag(int theme)
        {
            switch (theme)
            {
                case 1: return "Les premiers barreaux. Des blés mûrs, des chaussures rangées par paires.";
                case 2: return "L'intérieur de la coupole. Des étoiles clouées, des triangles qui regardent.";
                case 3: return "Une haie taillée au cordeau. Tout est à la même hauteur.";
                case 4: return "Le verre à perte de vue. Dessous, vos reflets ont un geste de retard.";
                case 5: return "Des guichets, des tampons, une file d'attente. Prenez un numéro.";
                case 6: return "Une table immense, déjà mise. Melchisedec garde la dernière Porte.";
                default: return "";
            }
        }

        /// <summary>La pancarte d'un nouvel étage : son numéro, son nom, une ligne sur ce qu'on y trouve, et l'échelle des étages.
        /// Elle passe devant deux secondes et demie et ne prend aucun clic.</summary>
        private void GridFloorShow(F.GridV g)
        {
            if (_topStage == null) return;
            if (_stepLayer != null) Destroy(_stepLayer.gameObject);
            RectTransform layer = UiKit.Rect(FloorSignName, _topStage);
            layer.anchorMin = layer.anchorMax = new Vector2(0f, 1f);
            layer.pivot = new Vector2(0f, 1f);
            layer.sizeDelta = new Vector2(StageW, StageH);
            layer.anchoredPosition = Vector2.zero;
            _stepLayer = layer;
            var cg = layer.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0f; cg.blocksRaycasts = false; cg.interactable = false;

            Image veil = GridBox(layer, new Color(0.114f, 0.102f, 0.137f, 0.5f), "Voile");
            PlaceTL(veil.rectTransform, -400f, 66f, StageW + 800f, StageH + 400f);
            // une affiche à la couleur de l'étage (24 décembre, « trop austère »), rayons et cadre de l'enluminure de la page de droite (PagePlate)
            const float sw = 1240f, sh = 493f;
            RectTransform sign = UiKit.Rect("Pancarte", layer);
            Place(sign, StageW * 0.5f, 500f, sw, sh);
            Image paper = Img(sign, "page_enluminure", "Affiche de l'étage");
            paper.color = Color.Lerp(UiKit.Hex(GridRegionHex[Mathf.Clamp(g.theme, 0, 6)]), UiKit.Ink, 0.34f);   // assez sombre pour une phrase crème
            Local(paper.rectTransform, 0f, 0f, sw, sh);
            bool last = g.floor >= g.floors - 1;
            // le motif de l'étage, en grand, de chaque côté du nom (le même, très pâle, est sur les cases face cachée de la carte)
            if (g.theme >= 1 && g.theme <= 6)
                for (int side = -1; side <= 1; side += 2)
                {
                    Image mo = Img(sign, "motif_etage_" + g.theme, "Motif de l'étage");
                    if (mo.sprite == null) { mo.enabled = false; continue; }
                    mo.color = WsGold;
                    Local(mo.rectTransform, side * 478f, -58f, 128f, 128f);
                }
            TextMeshProUGUI up = Txt(sign, (last ? "DERNIER ÉTAGE" : "ÉTAGE " + (g.floor + 1) + " SUR " + g.floors), 30, WsGold, true, TextAlignmentOptions.Center, 7);
            Local(up.rectTransform, 0f, -168f, 900f, 40f);
            TextMeshProUGUI name = Txt(sign, Caps(g.floorName), 104, UiKit.Cream, true, TextAlignmentOptions.Center, 6);
            name.enableAutoSizing = true; name.fontSizeMin = 40; name.fontSizeMax = 104;
            name.textWrappingMode = TextWrappingModes.NoWrap;
            Local(name.rectTransform, 0f, -72f, 800f, 128f);
            Gothic(name, g.floorName);
            string tag = GridFloorTag(g.theme);
            TextMeshProUGUI line = Txt(sign, tag, 27, UiKit.Cream, false);
            line.fontStyle = FontStyles.Italic;
            line.enableAutoSizing = true; line.fontSizeMin = 16; line.fontSizeMax = 27;
            line.textWrappingMode = TextWrappingModes.NoWrap;
            Local(line.rectTransform, 0f, 40f, 1100f, 42f);
            TextMeshProUGUI rule = Txt(sign, last ? "Melchisedec garde la Porte de cet étage." : "Trouvez la Porte de l'étage. Un sous-boss la garde.", 24, WsGold, true);
            Local(rule.rectTransform, 0f, 96f, 1100f, 36f);
            int df = DebugGridFloorBoxes, dn = DebugGridFloorNow;
            GridFloors(layer, g, StageW * 0.5f - 430f, 500f + 156f, 860f);
            DebugGridFloorBoxes = df; DebugGridFloorNow = dn;
            DebugGridFloorScenes++; DebugGridFloorLine = "ÉTAGE " + (g.floor + 1) + " · " + g.floorName + " · " + tag;

            float start = Now;
            Sfx.Play("vote_resultat", 0.55f, 0.85f);
            _fezAnim.Add(now =>
            {
                if (layer == null) return false;
                if (PageToRead && now - start < FloorLife) start = now - FloorLife;   // une page s'ouvre pendant qu'elle est là : elle lui laisse la place
                float t = now - start;
                if (t >= FloorLife + StepFade)
                {
                    if (_stepLayer == layer) _stepLayer = null;
                    Destroy(layer.gameObject);
                    return false;
                }
                cg.alpha = t < FloorLife ? Mathf.Clamp01(t / 0.16f) : Mathf.Clamp01(1f - (t - FloorLife) / StepFade);
                // la pancarte tombe à sa place, avec un petit rebond
                float e = Mathf.Clamp01(t / 0.4f);
                float drop = 1f - Mathf.Pow(1f - e, 3f);
                float k = Mathf.Lerp(1.12f, 1f, drop);
                sign.localScale = new Vector3(k, k, 1f);
                return true;
            });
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
                if (c.kind != 0 && Mathf.Abs(c.x - g.x) + Mathf.Abs(c.y - g.y) == 1 && c.x + c.y * n != from) fresh.Add(c.x + c.y * n);
            GridStepShow(_v, f, from, fresh);
            return true;
        }

        private void GridStepShow(PlayerView v, F.FlowView f, int from, List<int> fresh)
        {
            if (_topStage == null) return;
            if (_stepLayer != null) Destroy(_stepLayer.gameObject);
            F.GridV g = f.grid;
            int n = Mathf.Max(1, g.n);
            const float side = CgSide, x0 = CgX, y0 = CgY; // la même place que la carte en grand (C)
            float cell = side / GridSpan(g);
            Vector2 o = GridOrigin(g, x0, y0, cell);   // le coin des cases (une carte qui n'est pas carrée est centrée dans sa place)
            float s = _art != null && _art.Ui("case_tuile") != null ? Mathf.Round(cell * 0.9f) : cell - 6f; // la taille des cases de GridBoard
            float kk = Mathf.Clamp(cell / 88f, 0.9f, 1.5f);

            RectTransform layer = UiKit.Rect("Le pas", _topStage);
            layer.anchorMin = layer.anchorMax = new Vector2(0f, 1f);
            layer.pivot = new Vector2(0f, 1f);
            layer.sizeDelta = new Vector2(StageW, StageH);
            layer.anchoredPosition = Vector2.zero;
            _stepLayer = layer;
            var cg = layer.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0f; cg.blocksRaycasts = false; cg.interactable = false;   // la scène ne prend aucun clic

            // 24 décembre : un fond plein à la couleur de l'étage, au lieu d'une boîte crème sur le combat voilé
            Color ground;
            GridStageOn(layer, g, out ground).raycastTarget = false;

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
                if (_art != null && _art.Ui("case_tuile") != null) cov.sprite = _art.Ui("case_tuile");
                Place(cov.rectTransform, o.x + (c.x + 0.5f) * cell, o.y + (c.y + 0.5f) * cell, s, s);
                FresquePiece(cov, g, c.x, c.y, s);
                covers.Add(cov.rectTransform);
            }

            // le pion : le cadre rouge et son étiquette « ICI »
            float ax = o.x + (from % n + 0.5f) * cell, ay = o.y + (from / n + 0.5f) * cell;
            float bx = o.x + (g.x + 0.5f) * cell, by = o.y + (g.y + 0.5f) * cell;
            RectTransform pawn = UiKit.Rect("Pion", layer);
            Place(pawn, ax, ay, s, s);
            GridFrame(pawn, s + 6f, UiKit.Red, 6f);
            GridPin(pawn, s);
            GridHereTag(pawn, s, kk);   // la même étiquette que sur le plateau : rien ne saute à la fin du pas

            // la ligne du bas : la direction, et ce qu'il y a sur la case (ce que ce joueur en voit)
            int dx = g.x - from % n, dy = g.y - from / n;
            string dir = dx == 0 && dy == -1 ? "Vers le nord" : dx == 1 && dy == 0 ? "Vers l'est" : dx == 0 && dy == 1 ? "Vers le sud" : dx == -1 && dy == 0 ? "Vers l'ouest" : "";
            F.GridCaseV here = g.cases.FirstOrDefault(q => q.x == g.x && q.y == g.y);
            string what = here != null && here.kind != 0 ? GridKindName(here.kind) : "";
            string line = dir.Length > 0 && what.Length > 0 ? dir + "  ·  " + what : dir + what;
            DebugGridSteps++; DebugGridStepLine = line; DebugGridStepFlips = covers.Count;
            if (dir.Length > 0) GridOverlayText(layer, dir, 30, false, CgRightX, CgDirY, 420f, 46f);
            RectTransform goal = UiKit.Rect("Case d'arrivée", layer);   // elle se pose quand le pion arrive
            Place(goal, CgRightX, CgCaseY, CgCase, CgCase);
            if (here != null)
            {
                GridMiniCase(goal, here, g, 0f, 0f, CgCase);
                Local((RectTransform)goal.GetChild(0), 0f, 0f, CgCase, CgCase);
                Transform pic = goal.GetChild(0).Find("Dessin");
                if (pic != null) pic.GetComponent<Image>().color = Color.white;   // pas pâlie, même si la case est déjà jouée
            }
            goal.localScale = Vector3.zero;
            TextMeshProUGUI cap = null;
            if (what.Length > 0) { cap = GridOverlayText(layer, Caps(what), 50, true, CgRightX, CgKindY, 440f, 70f); Gothic(cap, what); cap.alpha = 0f; }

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
                float pop = Mathf.Clamp01((t - 0.55f) / 0.2f);
                float grow = pop < 1f ? pop * (1f + 0.35f * Mathf.Sin(pop * Mathf.PI)) : 1f;
                goal.localScale = new Vector3(grow, grow, 1f);
                if (cap != null) cap.alpha = Mathf.Clamp01((t - 0.62f) / 0.12f);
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
