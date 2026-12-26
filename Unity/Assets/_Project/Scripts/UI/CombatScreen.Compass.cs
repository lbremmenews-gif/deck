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
    /// « Où aller ? » refait (Loïc, 19 décembre : « c'est pas clair ici que les joueurs doivent cliquer sur la boussole pour choisir où
    /// aller, rends ça plus clair et aussi la page est moche, rends ça beau, étonne-moi »).
    /// Une boussole vivante au milieu de la page : un œil qui suit la main du joueur et cligne, une aiguille aimantée par la souris
    /// (elle se cale sur la direction qu'on a montrée). Autour, quatre écriteaux fléchés, NORD, EST, SUD, OUEST : ce sont eux qu'on
    /// clique ; tant qu'on n'a rien montré, ils battent l'un après l'autre et une consigne surlignée dit « CLIQUE UNE DIRECTION ».
    /// Les pièces viennent de Docs/maquette-vfx/boussole.js (Resources/Ui) ; sans elles, la rose d'avant reste (CombatScreen.GridInk.cs).
    /// Le 24 décembre (« trop austère »), le tout est posé sur une enluminure : un grand panneau de couleur peint sur la page (PagePlate, y 282 à
    /// 644), bleu pour la boussole, violet pour la boule. Rien ne se touche : écriteau du nord y 299 à 361, cadran y 365 à 561, écriteau du
    /// sud y 565 à 627 ; consigne x 970 à 1290, à gauche de l'écriteau du nord (x 1315).
    /// </summary>
    public sealed partial class CombatScreen
    {
        /// <summary>Les pièces de la boussole vivante sont là.</summary>
        private bool GridCompassArt => _art != null && _art.Ui("boussole_cadran") != null && _art.Ui("boussole_aiguille") != null && _art.Ui("panneau_dir_0") != null;

        /// <summary>Pour les tests : la boussole vivante est à l'écran ; la consigne « CLIQUE UNE DIRECTION » est écrite ; où pointe l'aiguille (degrés, sens des aiguilles d'une montre depuis le nord).</summary>
        public bool DebugCompass { get; private set; }
        public bool DebugCompassCall { get; private set; }
        public float DebugCompassAngle => _compassAngle;
        /// <summary>Pour les tests : le texte de la ligne sous la consigne, et le décompte des joueurs qui ont montré une direction.</summary>
        public string DebugCompassCount { get; private set; } = "";

        private const float CompassX = 1415f, CompassY = 463f, CompassSize = 196f;
        // l'enluminure de la page de droite (image : Docs/maquette-vfx/enluminure.js)
        private const float PnY = 282f, PnW = 910f, PnH = 362f;
        private static readonly Color PnBlue = UiKit.Hex(0x2f548f), PnViolet = UiKit.Hex(0x5d4585), PnSoft = UiKit.Hex(0xc3c9d6);

        /// <summary>Le grand panneau de couleur peint sur la page de droite, derrière la boussole ou la boule : cadre d'encre, filet crème, rayons.</summary>
        private void PagePlate(Color hue)
        {
            Image plate = Img(_phase, "page_enluminure", "Enluminure");
            plate.color = hue; plate.raycastTarget = false;
            PlaceTL(plate.rectTransform, GridRx, PnY, PnW, PnH);
        }
        private float _compassAngle, _compassVel, _compassAt = -1f;

        private void GridMoveCompass(F.FlowView f, F.GridV g, int me)
        {
            DebugGridRose = true; DebugCompass = true;
            int mine = me >= 0 && me < g.votes.Count ? g.votes[me] : -2;
            float half = CompassSize * 0.5f;
            PagePlate(PnBlue);
            FresqueView(g);   // le paysage de l'étage dans le cadre (CombatScreen.Fresque.cs)

            // ---- le cadran, l'aiguille, l'œil
            // le cadran est une encre transparente, faite pour le papier : un rond crème la porte sur l'enluminure
            Image paper = Img(_phase, "pastille_nombre", "Fond du cadran"); paper.color = UiKit.Cream; paper.raycastTarget = false;
            Place(paper.rectTransform, CompassX, CompassY, CompassSize - 6f, CompassSize - 6f);
            Image dial = Img(_phase, "boussole_cadran", "Cadran de la boussole");
            Place(dial.rectTransform, CompassX, CompassY, CompassSize, CompassSize);
            Image needle = Img(_phase, "boussole_aiguille", "Aiguille de la boussole");
            Place(needle.rectTransform, CompassX, CompassY, CompassSize, CompassSize);
            Image eye = Img(_phase, "boussole_oeil", "Œil de la boussole");
            Place(eye.rectTransform, CompassX, CompassY, 54f, 54f);
            Image pupil = Img(_phase, "boussole_pupille", "Pupille");
            Place(pupil.rectTransform, CompassX, CompassY + 1f, 20f, 20f);
            Image lid = Img(_phase, "boussole_paupiere", "Paupière");
            Place(lid.rectTransform, CompassX, CompassY, 54f, 54f);
            lid.enabled = false;

            // la direction que la table montre le plus (à défaut de la mienne, l'aiguille s'y repose)
            int lead = -1, best = 0;
            for (int d = 0; d < 4; d++) { int n = g.votes.Count(v => v == d); if (n > best) { best = n; lead = d; } }
            int rest = mine >= 0 && mine < 4 ? mine : lead;
            RectTransform nrt = needle.rectTransform, prt = pupil.rectTransform;
            Vector2 pupilHome = prt.anchoredPosition;
            float t0 = Now, blinkAt = Now + 2.5f, blinkEnd = -1f;
            if (_compassAt < 0f) { _compassAngle = rest >= 0 ? rest * 90f : 0f; _compassVel = 0f; }
            nrt.localEulerAngles = new Vector3(0f, 0f, -_compassAngle);
            _fezAnim.Add(now =>
            {
                if (nrt == null || prt == null || lid == null) return false;
                // où est la main du joueur, dans le repère de la page (x vers la droite, y vers le bas)
                bool near = false; float dx = 0f, dy = 0f;
                var mouse = UnityEngine.InputSystem.Mouse.current;
                if (mouse != null && _phase != null)
                {
                    Canvas cv = _phase.GetComponentInParent<Canvas>();
                    Camera cam = cv != null && cv.renderMode != RenderMode.ScreenSpaceOverlay ? cv.worldCamera : null;
                    if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_phase, mouse.position.ReadValue(), cam, out Vector2 lp))
                    {
                        dx = lp.x - _phase.rect.xMin - CompassX; dy = _phase.rect.yMax - lp.y - CompassY;
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        near = dist > 24f && dist < 400f && dy > -190f && dy < 190f;
                    }
                }
                // l'œil suit la main, où qu'elle soit ; il cligne de temps en temps
                Vector2 look = new Vector2(dx, dy);
                if (look.sqrMagnitude > 1f) look = look.normalized * Mathf.Min(7f, look.magnitude * 0.03f);
                prt.anchoredPosition = Vector2.Lerp(prt.anchoredPosition, pupilHome + new Vector2(look.x, -look.y * 0.6f), 0.25f);
                if (now >= blinkAt) { blinkEnd = now + 0.13f; blinkAt = now + 2.8f + 3.2f * Mathf.Abs(Mathf.Sin(now * 1.7f)); }
                bool shut = now < blinkEnd;
                if (lid.enabled != shut) { lid.enabled = shut; prt.gameObject.SetActive(!shut); }
                // l'aiguille : aimantée par la main quand elle est près de la boussole ; sinon calée sur la direction montrée, ou
                // tremblante autour du nord. Un ressort peu amorti : elle dépasse, revient, se pose, comme une vraie.
                float target = near ? Mathf.Atan2(dx, -dy) * Mathf.Rad2Deg : rest >= 0 ? rest * 90f : 9f * Mathf.Sin((now - t0) * 0.9f);
                float dt = _compassAt < 0f ? 0f : Mathf.Clamp(now - _compassAt, 0f, 0.05f);
                _compassAt = now;
                float delta = Mathf.DeltaAngle(_compassAngle, target);
                _compassVel += (delta * 70f - _compassVel * 7.5f) * dt;
                _compassAngle = Mathf.Repeat(_compassAngle + _compassVel * dt, 360f);
                nrt.localEulerAngles = new Vector3(0f, 0f, -_compassAngle);
                return true;
            });

            // ---- les quatre écriteaux
            int shown = 0;
            for (int d = 0; d < 4; d++)
            {
                int dd = d;
                bool can = g.dirs.Contains(d), vertical = d % 2 == 0;
                F.GridCaseV to = g.cases.FirstOrDefault(c => c.x == g.x + GridDx[dd] && c.y == g.y + GridDy[dd]);
                string cap = !can || to == null ? "bord de la carte" : to.done ? "déjà traversée" : to.kind == 0 ? (g.floors > 1 && !g.seesAround ? "" : "face cachée") : GridKindName(to.kind);
                float w = vertical ? 200f : 236f, h = vertical ? 62f : 60f;
                float sx = d == 1 ? 1f : d == 3 ? -1f : 0f, sy = d == 2 ? 1f : d == 0 ? -1f : 0f;
                float cx = CompassX + sx * (half + 14f + w * 0.5f), cy = CompassY + sy * (half + 4f + h * 0.5f);

                RectTransform box = UiKit.Rect("Écriteau " + GridDirNames[d], _phase);
                Place(box, cx, cy, w, h);
                Image plate = Img(box, "panneau_dir_" + d, "Papier");
                Local(plate.rectTransform, 0f, 0f, w, h);
                if (!can) plate.color = new Color(0.66f, 0.66f, 0.7f, 1f);
                Image wash = null;
                if (can)
                {
                    wash = Img(box, "panneau_dir_rouge_" + d, d == mine ? "Ma direction" : "Survol");
                    Local(wash.rectTransform, 0f, 0f, w, h);
                }
                // le nom, dans la partie droite de l'écriteau (pas dans la pointe)
                Color ink = d == mine ? UiKit.Red : UiKit.Ink;
                TextMeshProUGUI lab = Txt(box, GridDirNames[d], vertical ? 24 : 26, ink, true, TextAlignmentOptions.Center, 4);
                Local(lab.rectTransform, vertical ? 0f : -sx * 17f, vertical ? -sy * 11f : 0f, 150f, 34f);
                if (!can)
                {
                    Image cross = Img(box, "panneau_dir_barre_" + d, "Raturé");
                    Local(cross.rectTransform, 0f, 0f, w, h);
                }
                // les sceaux de ceux qui la montrent : au-dessus de l'écriteau (est, ouest), où ils bougent avec lui ; après la légende
                // (nord, sud), plus bas dans cette boucle
                List<F.SeatV> who = f.seats.Where(s => s.player < g.votes.Count && g.votes[s.player] == dd).ToList();
                const float seal = 26f, gap = 3f;
                if (!vertical)
                    for (int j = 0; j < who.Count; j++)
                    {
                        Image sg = Img(box, "signe_" + who[j].classId, "Sceau de " + who[j].name);
                        Local(sg.rectTransform, -sx * (w * 0.5f - seal * 0.5f - j * (seal + gap)), -h * 0.5f - 3f - seal * 0.5f, seal, seal);
                    }
                shown += who.Count;

                // ce qu'il y a derrière : la case elle-même, en petit, comme sur la carte, et son nom. À droite de l'écriteau (nord, sud), dessous
                // (est, ouest). Face cachée, le dos de la case suffit : « seul le Chef la voit » s'écrivait trois fois, et la consigne le dit déjà.
                const float mini = 50f;
                bool tileOn = can && to != null;
                float tx = vertical ? cx + w * 0.5f + 14f + mini * 0.5f : d == 1 ? cx - w * 0.5f + 6f + mini * 0.5f : cx + w * 0.5f - 6f - mini * 0.5f;
                float ty = vertical ? cy - sy * 4f : cy + h * 0.5f + 7f + mini * 0.5f;
                if (tileOn) GridMiniCase(_phase, to, g, tx, ty, mini);
                TextMeshProUGUI note = Txt(_phase, cap, 21, can ? UiKit.Cream : PnSoft, false, d == 3 ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.MidlineLeft);
                note.fontStyle = FontStyles.Italic;
                note.textWrappingMode = TextWrappingModes.NoWrap;
                float nw = vertical ? 165f : 230f, wide = cap.Length > 0 ? Mathf.Min(nw, note.Measure(cap).x) : 0f;
                note.enableAutoSizing = true; note.fontSizeMin = 14; note.fontSizeMax = 21;
                float step = tileOn ? mini * 0.5f + 12f : -mini * 0.5f; // sans case dessinée, le mot prend sa place
                if (d == 3) PlaceTL(note.rectTransform, tx - step - nw, ty - 15f, nw, 30f);
                else PlaceTL(note.rectTransform, tx + step, ty - 15f, nw, 30f);
                InkHalo.Add(note, 2.5f, UiKit.Ink); // les mots sont posés sur le paysage
                if (vertical)
                {
                    // les sceaux de ceux qui la montrent se rangent juste après (quatre tiennent avant le bord de la page)
                    float sx0 = tx + step + wide + (wide > 0f ? 10f : 2f);
                    for (int j = 0; j < who.Count; j++) GridSeal(who[j], sx0 + seal * 0.5f + j * (seal + gap), ty, seal);
                }

                // la zone qu'on clique : tout l'écriteau (elle ne bouge pas, lui se soulève au survol)
                Image hit = GridBox(_phase, new Color(1f, 1f, 1f, 0f), "Aller " + GridDirNames[d]);
                Place(hit.rectTransform, cx, cy, w, h);
                if (!can) { hit.raycastTarget = false; continue; }
                MakeClickable(hit, () => PlayFlow(FK.MapMove, dd));
                Button bt = hit.GetComponent<Button>();
                if (d == mine) wash.canvasRenderer.SetColor(Color.white);
                else
                {
                    bt.transition = Selectable.Transition.ColorTint;
                    bt.targetGraphic = wash;
                    ColorBlock cb = bt.colors;
                    cb.normalColor = new Color(1f, 1f, 1f, 0f); cb.selectedColor = cb.normalColor;
                    cb.highlightedColor = new Color(1f, 1f, 1f, 0.6f); cb.pressedColor = new Color(1f, 1f, 1f, 1f);
                    cb.fadeDuration = 0.12f;
                    bt.colors = cb;
                    wash.canvasRenderer.SetColor(cb.normalColor);
                }
                HoverLift.Add(hit, box, new Vector2(sx * 6f, sy * 6f));
                DebugTarget("grid:dir" + d, hit);
                DebugGridDirs++;
                // tant que je n'ai rien montré : les écriteaux battent l'un après l'autre, dans le sens de l'aiguille
                if (mine < 0)
                {
                    float beat0 = Now;
                    _fezAnim.Add(now =>
                    {
                        if (box == null) return false;
                        float ph = Mathf.Repeat((now - beat0) / 2.4f - dd * 0.25f, 1f);
                        float k = ph < 0.25f ? Mathf.Sin(ph / 0.25f * Mathf.PI) : 0f;
                        box.localScale = Vector3.one * (1f + 0.055f * k);
                        return true;
                    });
                }
            }

            // ---- la consigne, en haut à gauche : à faire (surlignée, avec la flèche), ou ce que j'ai montré
            DebugCompassCall = mine < 0;
            if (mine < 0)
            {
                // 1er passage du PC : dans 225 px la consigne tombait à 14 points ; elle prend 330 px (les sceaux du nord sont partis à droite)
                // l'accent du « À » mordait le filet du cadre (bêta 15, PC) : un peu plus petit, un peu plus bas
                TextMeshProUGUI who = Txt(_phase, "À TOI :", 22, WsGold, true, TextAlignmentOptions.Center, 2);
                Place(who.rectTransform, 1130f, 316f, 300f, 30f);
                InkHalo.Add(who, 3f, UiKit.Ink);
                Image mark = Img(_phase, "__aucun", "Étiquette de la consigne"); mark.sprite = null; mark.color = UiKit.Ochre; mark.raycastTarget = false;
                Place(mark.rectTransform, 1132f, 354f, 308f, 42f);
                UiKit.InkOutline(mark.gameObject, 2.5f);
                TextMeshProUGUI what = Txt(_phase, "CLIQUE UNE DIRECTION", 21, UiKit.Ink, true, TextAlignmentOptions.Center, 1);
                what.enableAutoSizing = true; what.fontSizeMin = 15; what.fontSizeMax = 21;
                Place(what.rectTransform, 1132f, 353f, 290f, 32f);
                TipOnText(what.rectTransform, "Ta direction", "Clique un écriteau, ou une case voisine sur la carte. Tu peux changer tant que tout le monde n'a pas répondu.");
                Image arrow = Img(_phase, "fleche_courbe_claire", "Flèche vers la boussole");
                if (arrow.sprite != null)
                {
                    arrow.color = Color.white;
                    Place(arrow.rectTransform, 1150f, 403f, 64f, 48f);
                    RectTransform ar = arrow.rectTransform;
                    Vector2 home = ar.anchoredPosition;
                    float a0 = Now;
                    _fezAnim.Add(now =>
                    {
                        if (ar == null) return false;
                        float p = 0.5f + 0.5f * Mathf.Sin((now - a0) * 3.2f);
                        ar.anchoredPosition = home + new Vector2(4f * p, -3f * p);
                        return true;
                    });
                }
                else arrow.enabled = false;
            }
            else
            {
                TextMeshProUGUI you = Txt(_phase, "TU MONTRES", 20, UiKit.Cream, true, TextAlignmentOptions.Center, 2);
                Place(you.rectTransform, 1130f, 314f, 320f, 30f);
                TextMeshProUGUI where = Txt(_phase, (mine == 1 || mine == 3 ? "L'" : "LE ") + GridDirNames[mine], 30, WsGold, true, TextAlignmentOptions.Center, 3);
                Place(where.rectTransform, 1130f, 349f, 320f, 38f);
                TextMeshProUGUI still = Txt(_phase, "Tu peux encore changer.", 19, UiKit.Cream, false, TextAlignmentOptions.Center);
                still.fontStyle = FontStyles.Italic;
                Place(still.rectTransform, 1130f, 387f, 320f, 28f);
                InkHalo.Add(you, 2.5f, UiKit.Ink); InkHalo.Add(where, 3f, UiKit.Ink); InkHalo.Add(still, 2.5f, UiKit.Ink);
            }
            // Les deux lignes grises du bas sont parties (24 décembre) : les flèches de la carte montrent qu'on peut y cliquer (la bulle de la
            // consigne le dit aussi), et la rangée des joueurs dit déjà qui a répondu.
            DebugCompassCount = shown == 0 ? "Personne n'a encore montré de direction." : shown + " sur " + f.seats.Count + (shown > 1 ? " ont montré une direction." : " a montré une direction.");
        }

        /// <summary>Une case de la carte, en petit : son dos si on ne la connaît pas, sinon son dessin (mêmes couleurs que le plateau, GridBoard).</summary>
        private Image GridMiniCase(Transform parent, F.GridCaseV c, F.GridV g, float cx, float cy, float size)
        {
            Color region = UiKit.Hex(GridRegionHex[Mathf.Clamp(c.region, 0, 6)]);
            Image bg = GridBox(parent, GridCaseColor(c, region), "Petite case " + c.x + "," + c.y);
            Sprite tile = _art != null ? _art.Ui("case_tuile") : null;
            if (tile != null) bg.sprite = tile; else UiKit.InkOutline(bg.gameObject, 2f);
            bg.raycastTarget = false;
            Place(bg.rectTransform, cx, cy, size, size);
            if (c.kind == 0 && FresquePiece(bg, g, c.x, c.y, size)) return bg;
            string art = c.kind != 0 ? GridKindPicto(c.kind) : g.floors > 1 && g.theme >= 1 && g.theme <= 6 ? "motif_etage_" + g.theme : null;
            if (art == null) return bg;
            Image ic = Img(bg.transform, art, "Dessin");
            ic.raycastTarget = false;
            if (ic.sprite == null) { ic.enabled = false; return bg; }
            ic.color = new Color(1f, 1f, 1f, c.kind == 0 ? 0.3f : c.done ? 0.45f : 1f);
            Local(ic.rectTransform, 0f, 0f, size * 0.62f, size * 0.62f);
            return bg;
        }
    }
}
