using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// Les mini-jeux du lot 6 : La Porte des Étables. Seul celui qui a la tablette (et le possédé) reçoit le signe à trouver ; les autres ne le voient qu'après une
    /// erreur. Les mesures sont celles de Docs/maquette-vfx/minijeux6.js (les images).
    /// </summary>
    public sealed partial class CombatScreen
    {
        // ================================================================== LA PORTE DES ÉTABLES

        private const float EtSign = 333f, EtLight = 436f, EtToken = 226f, EtCx = F.LiveEtables.Cx, EtCy = F.LiveEtables.Cy;   // depuis le milieu de l'anneau : les signes, les chevrons, les jetons
        private const int EtHome = 40;                                                                                       // le signe d'ici : il finit l'adresse
        private static readonly float[] EtLights = { -120f, -80f, -40f, 40f, 80f, 120f };
        private static readonly Vector2[] EtDents = { new Vector2(-92f, -84f), new Vector2(98f, -52f), new Vector2(-70f, 92f), new Vector2(92f, 96f) };
        private static readonly Color EtUsed = new Color(0.353f, 0.251f, 0.118f, 0.45f), EtHot = UiKit.Hex(0xf0624a), EtClay = UiKit.Hex(0x4a3218), EtGlow = new Color(0.56f, 0.816f, 0.878f, 0.22f), EtLine = UiKit.Hex(0xfff6d8);

        /// <summary>La porte : l'eau, ce qu'on y voit (inside), le cadre, l'anneau et ses douze signes, les chevrons, la mâchoire du haut.</summary>
        private sealed class EtGate
        {
            public RectTransform inside, ring; public Image water, open, shut;
            public readonly Image[] ripple = new Image[4], sign = new Image[F.LiveEtables.Slots], halo = new Image[F.LiveEtables.Slots], light = new Image[EtLights.Length];
            public LiveStroke gaugeInk, gauge;
        }

        private static float EtSmooth(float u) { u = Mathf.Clamp01(u); return u * u * (3f - 2f * u); }
        /// <summary>Le point à cette distance du milieu de l'anneau, à cet angle depuis le haut, dans le sens de la montre.</summary>
        private static Vector2 EtAt(float degrees, float radius) => new Vector2(EtCx + Mathf.Sin(degrees * Mathf.Deg2Rad) * radius, EtCy - Mathf.Cos(degrees * Mathf.Deg2Rad) * radius);
        private Sprite EtGlyph(int sign) => FSp("mini_etables_signe_" + sign);

        /// <summary>Une image qui paraît et s'efface ; à zéro, elle ne coûte plus rien.</summary>
        private static void LiveShow(Graphic g, float alpha)
        {
            if (g == null) return;
            bool on = alpha > 0.004f; if (g.enabled != on) g.enabled = on;
            if (on) { Color c = g.color; c.a = Mathf.Clamp01(alpha); g.color = c; }
        }

        private static void LiveTurn(Component c, float clockwise) { c.transform.localRotation = Quaternion.Euler(0f, 0f, -clockwise); }

        private LiveStroke LiveInk(Transform parent, string name, float width, Color c, float w = StageW, float h = StageH)
        {
            RectTransform rt = UiKit.Rect(name, parent); PlaceTL(rt, 0, 0, w, h);
            var s = rt.gameObject.AddComponent<LiveStroke>(); s.Width = width; s.color = c; s.raycastTarget = false;
            return s;
        }

        /// <summary>Tests : le milieu de cette case de l'anneau, à l'écran.</summary>
        public Vector2 DebugEtablesSlot(int i) => EtAt((_lv != null ? _lv.etables.angle : 0f) + F.LiveEtables.Step30 * i, EtSign);

        private EtGate EtMake(RectTransform world)
        {
            var g = new EtGate();
            LiveFit(FairTxt(world, "ESSUYEZ VOS PATTES", 1333, 908, 92, 54, 19, UiKit.Ink), 8f); LiveFit(FairTxt(world, "OBJETS TROUVÉS", 1589, 906, 210, 52, 25, UiKit.Ink), 11f, true);
            g.water = ToyPiece(world, "mini_etables_eau", EtCx - 270f, EtCy - 270f, 540, 540);
            for (int i = 0; i < g.ripple.Length; i++) g.ripple[i] = ToyPiece(world, "mini_etables_onde", EtCx - 270f, EtCy - 270f, 540, 540);
            g.inside = UiKit.Rect("Dans l'eau", world); PlaceTL(g.inside, 0, 0, StageW, StageH);
            ToyPiece(world, "mini_etables_cadre", EtCx - 480f, EtCy - 480f, 960, 960);
            g.ring = UiKit.Rect("Anneau", world); PlaceTL(g.ring, EtCx - 412f, EtCy - 412f, 824, 824); ToyPiece(g.ring, "mini_etables_anneau", 0, 0, 824, 824);
            for (int i = 0; i < F.LiveEtables.Slots; i++)
            {
                Vector2 p = EtAt(F.LiveEtables.Step30 * i, EtSign) - new Vector2(EtCx - 412f, EtCy - 412f);
                g.halo[i] = ToyPiece(g.ring, "mini_rond", p.x - 67f, p.y - 67f, 134, 134); LiveShow(g.halo[i], 0f);
                g.sign[i] = ToyPiece(g.ring, "mini_etables_signe_0", p.x - 55f, p.y - 55f, 110, 110);
            }
            for (int i = 0; i < EtLights.Length; i++) { Vector2 p = EtAt(EtLights[i], EtLight); g.light[i] = ToyPiece(world, "mini_etables_chevron_0", p.x - 55f, p.y - 48f, 110, 96); if (g.light[i] != null) LiveTurn(g.light[i], EtLights[i]); }
            g.gaugeInk = LiveInk(world, "Jauge, bord", 17f, UiKit.Ink); g.gauge = LiveInk(world, "Jauge", 9f, EtHot);
            g.open = ToyPiece(world, "mini_etables_machoire_0", EtCx - 105f, 12, 210, 140); g.shut = ToyPiece(world, "mini_etables_machoire_1", EtCx - 105f, 12, 210, 140); LiveShow(g.shut, 0f);
            ToyPiece(world, "mini_etables_socle", 650, 932, 620, 170); LiveFit(FairTxt(world, "PORTE DES ÉT··LES", 816, 942, 288, 42, 25, UiKit.Ink), 12f, true);
            return g;
        }

        /// <summary>L'eau tourne lentement, l'anneau comme l'hôte le dit, la mâchoire descend avec sa jauge.</summary>
        private void EtPose(EtGate g, float now, float angle, float jaw, bool open, float waveAt)
        {
            if (g.water != null) LiveTurn(g.water, now * 0.05f * Mathf.Rad2Deg);
            for (int i = 0; i < g.ripple.Length; i++)
            {
                if (g.ripple[i] == null) continue; float u = i < 3 ? Mathf.Repeat(now * 0.21f + i / 3f, 1f) : (now - waveAt) / 0.9f;
                LiveShow(g.ripple[i], u <= 0f || u >= 1f ? 0f : (i < 3 ? 0.5f : 1f) * (1f - u)); g.ripple[i].transform.localScale = Vector3.one * (0.12f + 0.86f * Mathf.Clamp01(u));
            }
            LiveTurn(g.ring, angle); foreach (Image i in g.sign) if (i != null) LiveTurn(i, -angle);   // la pierre tourne, les signes restent droits : on les reconnaît partout
            bool on = jaw > 0.01f; if (g.gauge.enabled != on) g.gauge.enabled = g.gaugeInk.enabled = on;
            if (on) { g.gaugeInk.Clear().Arc(EtCx, EtCy - EtSign, 68f, 0f, 360f * jaw).Done(); g.gauge.Clear().Arc(EtCx, EtCy - EtSign, 68f, 0f, 360f * jaw).Done(); }
            float y = 74f + 18f * EtSmooth(jaw) + (open ? 14f : 0f) + 8f; if (g.open != null) LivePut(g.open, EtCx, y); if (g.shut != null) LivePut(g.shut, EtCx, y); LiveShow(g.shut, open ? 1f : jaw);
        }

        private void EtSigns(EtGate g, List<int> ring) { for (int i = 0; i < g.sign.Length && i < ring.Count; i++) { Sprite s = EtGlyph(ring[i]); if (g.sign[i] != null) { if (s != null) g.sign[i].sprite = s; g.sign[i].color = UiKit.Ink; } } }

        /// <summary>À la consigne : l'un dessine le signe de la tablette dans l'eau, les trois autres le cliquent sur l'anneau, qui tourne tout seul et l'engage.</summary>
        private void EtTeaser(RectTransform world, F.FlowView f)
        {
            List<string> heroes = f.seats.OrderBy(q => _v != null && q.player == _v.playerId ? -1 : q.player).Select(q => Deck.Authority.ArcanaAuthority.ToArcana(q.classId)).ToList(); while (heroes.Count < 4) heroes.Add("hibou");   // moi, et trois amis
            const int Sign = 8, Slot = 8; const float Loop = 8.6f, From = 0.7f, To = 3.4f, Tap = 4.3f, Shut = 6.2f, Clac = 6.75f;
            EtGate g = EtMake(world); EtSigns(g, new List<int> { 0, 17, 5, 30, 2, 36, 13, 22, Sign, 33, 10, 38 }); Sprite lightOff = FSp("mini_etables_chevron_0"), lightOn = FSp("mini_etables_chevron_1");
            Image slab = ToyPiece(world, "mini_etables_tablette", 61, 366, 330, 400); if (slab != null) { LiveTurn(slab, -2f); Image it = ToyPiece(slab.transform, "mini_etables_signe_" + Sign, 53, 70, 224, 224); if (it != null) it.color = EtClay; }
            ToyPiece(world, "lien_rond_" + heroes[0], 318, 322, 112, 112);   // celui qui dessine
            LiveStroke glow = LiveInk(g.inside, "Lueur du dessin", 26f, EtGlow), line = LiveInk(g.inside, "Dessin", 12f, EtLine);
            var token = new Image[3]; for (int i = 0; i < 3; i++) token[i] = ToyPiece(world, "lien_rond_" + heroes[i + 1], 0, 0, 84, 84);
            // le trait, de point en point, et le chemin parcouru jusqu'à chacun ; plume levée, on va plus vite
            var path = new List<Vector3>(); foreach (float[] k in F.LiveSigns.Strokes(Sign)) for (int i = 0; i < k.Length; i += 2) path.Add(new Vector3(EtCx + (k[i] - 50f) * 3.4f, EtCy + (k[i + 1] - 50f) * 3.4f, i == 0 ? 1f : 0f));
            var far = new float[path.Count]; for (int i = 1; i < path.Count; i++) far[i] = far[i - 1] + Vector2.Distance(path[i - 1], path[i]) * (path[i].z > 0f ? 0.35f : 1f);
            RectTransform hand = CuPoint("Souris", world); Action<char> mouse = LbMouse(hand, 0f, 0f); Image dark = FairBox(world, -40, -40, StageW + 80, StageH + 80, UiKit.Ink, "Noir");
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return; float t = Mathf.Repeat(now - _liveAt, Loop), angle = 120f * EtSmooth((t - Tap - 0.35f) / (Shut - Tap - 0.35f)), d = far[far.Length - 1] * Mathf.Clamp01((t - From) / (To - From)), wet = 1f - Mathf.Clamp01((t - Clac) / 0.6f); Vector2 pen = path[0];
                EtPose(g, now, angle, t < Clac ? Mathf.Clamp01((t - Shut) / (Clac - Shut)) : 0f, t >= Clac, t >= Clac ? now - (t - Clac) : -10f);
                glow.Clear(); line.Clear();
                if (t > From && wet > 0f) for (int i = 0; i < path.Count; i++)
                {
                    bool whole = far[i] <= d; Vector2 q = whole || i == 0 ? (Vector2)path[i] : Vector2.Lerp(path[i - 1], path[i], (d - far[i - 1]) / Mathf.Max(0.01f, far[i] - far[i - 1])); pen = q;
                    if (whole || path[i].z == 0f) { glow.Dot(q.x, q.y, path[i].z > 0f, wet); line.Dot(q.x, q.y, path[i].z > 0f, wet); } if (!whole) break;
                }
                glow.Done(); line.Done(); bool tapped = t >= Tap;
                for (int i = 0; i < 3; i++) { if (token[i] == null) continue; float u = t - Tap - 0.3f * i; CuShow(token[i], u > 0f); if (u <= 0f) continue; Vector2 q = EtAt(angle + F.LiveEtables.Step30 * Slot + (i - 1) * 21f, EtToken - 8f); LivePut(token[i], q.x, q.y); token[i].transform.localScale = Vector3.one * SeBounce(u / 0.22f); }
                LiveShow(g.halo[Slot], tapped ? 1f : 0f); if (g.halo[Slot] != null) g.halo[Slot].color = UiKit.Ochre; if (g.sign[Slot] != null) g.sign[Slot].transform.localScale = Vector3.one * (t >= Clac ? 1.1f + 0.5f * Mathf.Exp(-5f * (t - Clac)) : tapped ? 1.1f : 1f);
                if (g.light[0] != null) { g.light[0].sprite = t >= Clac ? lightOn : lightOff; g.light[0].transform.localScale = Vector3.one * (t >= Clac ? 1f + 0.4f * Mathf.Exp(-5f * (t - Clac)) : 1f); }
                Vector2 spot = EtAt(F.LiveEtables.Step30 * Slot, EtSign) + new Vector2(-84f, 78f), near = pen + new Vector2(96f, 84f); float go = EtSmooth((t - To - 0.15f) / 0.6f); Vector2 m = t < From ? (Vector2)path[0] + new Vector2(96f, 84f) : Vector2.Lerp(near, spot, go); LivePut(hand, m.x, m.y);
                mouse(t > From && t < To ? 'T' : t > Tap - 0.08f && t < Tap + 0.5f ? 'G' : t < Tap + 0.9f ? 'N' : ' '); LiveShow(dark, Mathf.Max(1f - Mathf.Clamp01(t / 0.2f), Mathf.Clamp01((t - Loop + 0.25f) / 0.22f)));
            });
        }

        private void EtBuild(RectTransform world, RectTransform top, F.FlowView f)
        {
            const int Slots = F.LiveEtables.Slots; const float Step = F.LiveEtables.Step30;
            List<F.SeatV> seats = f.seats.OrderBy(s => s.player).ToList(); int mine = _v != null ? _v.playerId : 0;
            string Face(F.SeatV s) => "lien_rond_" + Deck.Authority.ArcanaAuthority.ToArcana(s.classId);
            // les deux lampes d'alarme, derrière tout le reste
            var alarm = new Image[2]; for (int i = 0; i < 2; i++) { alarm[i] = ToyPiece(world, "mini_lueur", (i == 0 ? 452 : 1468) - 300, 112 - 300, 600, 600); if (alarm[i] != null) { alarm[i].color = new Color(1f, 0.34f, 0.23f, 0f); alarm[i].enabled = false; } }
            EtGate g = EtMake(world);

            // ---- dans l'eau : le dessin, puis la fin
            LiveStroke glow = LiveInk(g.inside, "Lueur du dessin", 26f, EtGlow), line = LiveInk(g.inside, "Dessin", 12f, EtLine);
            TextMeshProUGUI here = LiveFit(FairTxt(g.inside, "", EtCx - 190f, EtCy - 40f, 380, 80, 38, UiKit.Cream, false), 18f, true); here.enabled = false;
            Image Inside(string n) { Image im = ToyPiece(g.inside, n, EtCx - 270f, EtCy - 270f, 540, 540); if (im != null) im.enabled = false; return im; }
            Image stable = Inside("mini_etables_etable"), stir = Inside("mini_etables_onde"), wash = Inside("mini_etables_lessive"), rim = Inside("mini_etables_joint"), iris = Inside("mini_etables_iris_2");
            Sprite lightOff = FSp("mini_etables_chevron_0"), lightOn = FSp("mini_etables_chevron_1");
            Sprite[] shutter = { FSp("mini_etables_iris_2"), FSp("mini_etables_iris_1"), FSp("mini_etables_iris") };
            var dent = new Image[seats.Count]; var jump = new Image[seats.Count]; var bump = new Image[seats.Count]; var token = new Image[seats.Count];
            for (int s = 0; s < seats.Count; s++)
            {
                Vector2 d = EtDents[s % 4]; dent[s] = ToyPiece(g.inside, "mini_etables_bosse_" + Deck.Authority.ArcanaAuthority.ToArcana(seats[s].classId), EtCx + d.x - 82f, EtCy + d.y - 82f, 164, 164);
                jump[s] = ToyPiece(g.inside, Face(seats[s]), 0, 0, 96, 96); if (dent[s] != null) dent[s].enabled = false; if (jump[s] != null) jump[s].enabled = false;
            }

            // ---- par-dessus la porte : ceux qui s'y cognent, la vague, le jeton de chacun sous le signe qu'il a cliqué, et la croix sur un signe faux
            for (int s = 0; s < seats.Count; s++) { bump[s] = ToyPiece(world, Face(seats[s]), 0, 0, 96, 96); if (bump[s] != null) bump[s].enabled = false; }
            Image wave = ToyPiece(world, "mini_etables_vague", EtCx - 450f, EtCy - 450f, 900, 900); if (wave != null) wave.enabled = false;
            for (int s = 0; s < seats.Count; s++) { token[s] = ToyPiece(world, Face(seats[s]), 0, 0, 72, 72); if (token[s] != null) token[s].enabled = false; }
            RectTransform cross = UiKit.Rect("Croix", world); PlaceTL(cross, 0, 0, 84, 84);
            foreach ((float w, Color c) in new[] { (17f, UiKit.Ink), (10f, EtHot) }) LiveInk(cross, "Trait", w, c, 84, 84).Dot(0, 0, true).Dot(84, 84, false).Dot(84, 0, true).Dot(0, 84, false).Done();
            cross.gameObject.SetActive(false);

            // ---- la tablette, sur le chariot : devant pour celui qui l'a (et le possédé), le dos pour les autres
            RectTransform slab = UiKit.Rect("Tablette", world); PlaceTL(slab, 61, 366, 330, 400);
            Image back = ToyPiece(slab, "mini_etables_tablette_dos", 0, 0, 330, 400), front = ToyPiece(slab, "mini_etables_tablette", 0, 0, 330, 400), carved = ToyPiece(slab, "mini_etables_signe_0", 53, 70, 224, 224); if (carved != null) carved.color = EtClay;
            RectTransform label = UiKit.Rect("Étiquette", slab); PlaceTL(label, 67, 256, 196, 72); LiveTurn(label, -2.9f);
            LiveFit(FairTxt(label, "PRÊT DU MUSÉE", 0, 0, 196, 34, 22, UiKit.Ink), 10f, true); LiveFit(FairTxt(label, "À rendre avant 1923", 0, 32, 196, 34, 20, LiveRed, false), 9f, true);
            Image card = FairBox(world, 58, 246, 336, 104, UiKit.Hex(0xf1ead7), "Carton de la tablette"); UiKit.InkOutline(card.gameObject, 4f);
            Image who = ToyPiece(card.transform, "lien_rond_fond", 4, 10, 84, 84); TextMeshProUGUI whoT = LiveFit(FairTxt(card.transform, "", 96, 4, 226, 52, 25, UiKit.Ink), 11f, true), whoS = LiveFit(FairTxt(card.transform, "", 96, 52, 226, 48, 19, UiKit.Ink, false), 11f);
            Image told = FairBox(world, 268, 372, 118, 30, LiveRed, "Le possédé voit"); UiKit.InkOutline(told.gameObject, 3f); LiveFit(FairTxt(told.transform, "TOI, TU VOIS", 2, 0, 114, 30, 15, UiKit.Cream), 7f, true);
            Image leftB = FairBox(world, 74, 772, 304, 24, UiKit.Ink, "Temps de la tablette"), left = FairBox(leftB.transform, 5, 5, 294, 14, UiKit.Ochre, "Reste"); left.rectTransform.pivot = new Vector2(0f, 0.5f); LivePut(left, 5f, 12f);
            foreach (Graphic hide in new Graphic[] { front, carved }) if (hide != null) hide.enabled = false; foreach (Image hide in new[] { card, told, leftB }) hide.gameObject.SetActive(false);   // tant que l'hôte n'a rien dit

            // ---- l'ardoise : une case par signe, et la dernière pour le signe d'ici
            TextMeshProUGUI head = FairTxt(world, "L'ADRESSE", 1560, 240, 290, 54, 40, UiKit.Cream); Gothic(head, "L'ADRESSE"); LiveFit(head, 18f, true);
            var box = new Image[6]; var glyph = new Image[6]; for (int i = 0; i < 6; i++) { box[i] = ToyPiece(world, "mini_etables_case", 0, 0, 108, 108); glyph[i] = ToyPiece(world, "mini_etables_signe_0", 0, 0, 92, 92); if (box[i] != null) box[i].enabled = false; if (glyph[i] != null) glyph[i].enabled = false; }
            Vector2 Spot(int i, int need) => i == 4 && need == 4 ? new Vector2(1705f, 646f) : new Vector2(i % 2 == 1 ? 1768f : 1642f, (need > 4 ? 358f : 366f) + 130f * (i / 2));
            Image fly = ToyPiece(world, "mini_etables_signe_0", 0, 0, 100, 100); if (fly != null) fly.enabled = false;
            LiveTimer(top, 1790, 122);

            bool first = true, pen = false, alarmed = false; int turn = -1, teller = -1, tellerOld = -1, sign = -1, signOld = -1, hits = 0; float tabAt = -10f, stampAt = -10f, flyAt = -10f, waveAt = -10f, turnAt = -10f, overAt = -1f, jawOld = 0f;
            var lightAt = new float[EtLights.Length]; for (int i = 0; i < lightAt.Length; i++) lightAt[i] = -10f;
            var told0 = new int[seats.Count]; var votedAt = new float[seats.Count]; for (int i = 0; i < told0.Length; i++) { told0[i] = -1; votedAt[i] = -10f; }
            var ink = new List<Vector4>();   // mon dessin : x, y, son heure, 1 si la plume vient de se poser. Il paraît tout de suite, sans attendre l'hôte.
            _mapAnim.Add((now, st) =>
            {
                if (_lv == null || slab == null) return;
                F.EtablesV a = _lv.etables; bool over = _lv.over, play = !over && _liveT >= 0f, won = over && _lv.level == 2, me = a.teller >= 0 && a.teller == mine, missed = !over && a.rest > 0f && a.stamp > 0 && a.stampKind != 1; int alert = a.need - 2;
                if (first && a.ring.Count == Slots) { first = false; EtSigns(g, a.ring); }
                if (over && overAt < 0f) overAt = now;
                float w = over ? now - overAt : -1f, angle = Mathf.LerpAngle(_lvOld.etables.angle, a.angle, _lvK); int lit = won ? EtLights.Length : a.good + EtLights.Length - a.need;
                // la tablette change de main
                if (a.teller >= 0 && a.turn != turn) { if (turn >= 0 || _liveT >= 0f) { tabAt = now; Sfx.Play("mini_etables_tablette", 0.7f, 1f, 0.12f); } tellerOld = teller; signOld = sign; teller = a.teller; sign = a.sign; turn = a.turn; }
                // un signe s'engage : juste, faux, ou trop tard
                if (LiveNew(0, a.stamp))
                {
                    stampAt = now;
                    if (a.stampKind == 1)
                    {
                        flyAt = waveAt = now; if (lit > 0 && lit <= lightAt.Length) lightAt[lit - 1] = now + 0.05f; LiveShake(9f);
                        Sfx.Play("mini_etables_clac", 0.95f); Sfx.Play("mini_chambre_juste", 0.7f, 0.9f + 0.05f * a.good, 0.1f); if (!over) LivePop(EtCx, 330f, "ENGAGÉ !", UiKit.Ochre);
                    }
                    else { bool late = a.stampKind == 2; Sfx.Play(late ? "mini_etables_tard" : "mini_etables_rate", 0.85f); LiveShake(late ? 6f : 15f); LivePop(EtCx, 330f, late ? "TROP TARD !" : "RATÉ !", EtHot); if (sign < 0) { tabAt = now; tellerOld = teller; signOld = sign; sign = a.stampTrue; } }   // la tablette se retourne : toute la table voit le signe, à côté du dessin
                }
                bool near = a.good >= alert; if (near && !alarmed && !over) Sfx.Play("mini_etables_alarme", 0.5f, 1f, 0.5f); alarmed = near;
                for (int i = 0; i < 2; i++) LiveShow(alarm[i], (near && !over) || won ? 0.62f * (0.5f + 0.5f * Mathf.Sin(now * 7f + i * Mathf.PI)) : 0f);
                if (play && Mathf.Abs(a.speed) > 14f && now - turnAt > 0.36f) { turnAt = now; Sfx.Play("mini_etables_tourne", Mathf.Clamp(Mathf.Abs(a.speed) / 60f, 0.2f, 0.8f), 0.85f + Mathf.Abs(a.speed) / 300f); }
                if (play && a.jaw > 0.02f && jawOld <= 0.02f) Sfx.Play("mini_etables_machoire", 0.6f); jawOld = a.jaw;

                // l'anneau : le signe sous la souris grossit, celui qu'on a cliqué a un rond, celui qui est déjà engagé s'efface ; après une erreur, le bon signe bat et le faux est barré
                EtPose(g, now, angle, over ? 0f : Mathf.Lerp(_lvOld.etables.jaw, a.jaw, _lvK), won && w > 0.25f, waveAt);
                float mx = _fairMx - EtCx, my = _fairMy - EtCy, far = Mathf.Sqrt(mx * mx + my * my); int right = missed ? a.ring.IndexOf(a.stampTrue) : -1, wrong = missed && a.stampSign >= 0 ? a.ring.IndexOf(a.stampSign) : -1, under = play && !me && a.rest <= 0f && far > 256f && far < 414f ? Mathf.RoundToInt(Mathf.Repeat(Mathf.Atan2(mx, -my) * Mathf.Rad2Deg - angle, 360f) / Step) % Slots : -1;
                for (int i = 0; i < Slots && i < a.ring.Count; i++)
                {
                    bool used = a.address.Contains(a.ring[i]), my1 = mine >= 0 && mine < a.hands.Count && a.hands[mine] == i, some = !over && a.hands.Contains(i), best = i == right;
                    if (g.sign[i] != null) { g.sign[i].color = used ? EtUsed : UiKit.Ink; g.sign[i].transform.localScale = Vector3.one * (best ? 1.18f + 0.1f * Mathf.Sin(now * 10f) : i == under && !used ? 1.16f : my1 || i == a.want ? 1.08f : 1f); }
                    if (g.halo[i] != null) { g.halo[i].color = best || my1 && !missed ? UiKit.Ochre : UiKit.Cream; LiveShow(g.halo[i], best ? 1f : some && !missed ? my1 ? 1f : 0.7f : 0f); }
                }
                for (int i = 0; i < g.light.Length; i++)
                {
                    if (g.light[i] == null) continue; Sprite s = i < lit ? lightOn : lightOff; if (s != null && g.light[i].sprite != s) g.light[i].sprite = s;
                    float u = Mathf.Clamp01((now - lightAt[i]) / 0.5f); g.light[i].transform.localScale = Vector3.one * (1f + 0.3f * Mathf.Sin(u * Mathf.PI));
                }

                // le dessin dans l'eau : le mien tout de suite, celui d'un autre comme l'hôte l'envoie
                bool draw = play && me && a.rest <= 0f; glow.Clear(); line.Clear();
                if (draw)
                {
                    ink.RemoveAll(p => now - p.z > F.LiveEtables.InkLife); bool wet = _fairHeld && far <= F.LiveEtables.Water; if (!wet) pen = false;
                    else { bool close = pen && ink.Count > 0 && Vector2.Distance(ink[ink.Count - 1], new Vector2(_fairMx, _fairMy)) < F.LiveEtables.InkGap; if (!close) ink.Add(new Vector4(_fairMx, _fairMy, now, pen ? 0f : 1f)); pen = true; }
                    foreach (Vector4 p in ink) { float o = Mathf.Clamp01((F.LiveEtables.InkLife - now + p.z) / 1.1f); glow.Dot(p.x, p.y, p.w > 0f, o); line.Dot(p.x, p.y, p.w > 0f, o); }
                }
                else { if (!missed) ink.Clear(); pen = false; if (missed && ink.Count > 0) foreach (Vector4 p in ink) { glow.Dot(p.x, p.y, p.w > 0f, 1f); line.Dot(p.x, p.y, p.w > 0f, 1f); } else if (!over && !me) for (int i = 0; i + 2 < a.ink.Count; i += 3) { float o = missed ? 1f : Mathf.Clamp01((F.LiveEtables.InkLife * 10f - a.ink[i + 2]) / 11f), x = Mathf.Abs(a.ink[i]); glow.Dot(x, a.ink[i + 1], a.ink[i] < 0, o); line.Dot(x, a.ink[i + 1], a.ink[i] < 0, o); } }
                glow.Done(); line.Done();
                bool dry = play && a.teller >= 0 && a.rest <= 0f && (me ? ink.Count == 0 : a.ink.Count == 0); here.enabled = dry; if (dry) { LiveText(here, me ? "Dessine ici" : (seats.FirstOrDefault(s => s.player == a.teller)?.name ?? "") + " dessine…"); here.alpha = 0.6f + 0.25f * Mathf.Sin(now * 4f); }

                // qui a cliqué quoi : son médaillon au bord de l'eau, sous le signe
                for (int s = 0; s < token.Length; s++)
                {
                    if (token[s] == null) continue; int p = seats[s].player, slot = !over && p < a.hands.Count ? a.hands[p] : -1; if (slot != told0[s]) { told0[s] = slot; votedAt[s] = now; if (slot >= 0 && play) Sfx.Play("toc", p == mine ? 0.7f : 0.45f, p == mine ? 1f : 0.85f + 0.06f * s); } if (token[s].enabled != slot >= 0) token[s].enabled = slot >= 0; if (slot < 0) continue;
                    int all = 0, before = 0; for (int k = 0; k < a.hands.Count; k++) if (a.hands[k] == slot) { if (k < p) before++; all++; }
                    Vector2 q = EtAt(angle + Step * slot + (before - (all - 1) * 0.5f) * 18f, EtToken); LivePut(token[s], q.x, q.y); token[s].transform.localScale = Vector3.one * SeBounce((now - votedAt[s]) / 0.22f);
                }
                bool no = wrong >= 0 && wrong != right; if (cross.gameObject.activeSelf != no) cross.gameObject.SetActive(no);
                if (no) { Vector2 q = EtAt(angle + Step * wrong, EtSign); LivePut(cross, q.x, q.y); cross.localScale = Vector3.one * (1.6f - 0.6f * Mathf.Clamp01((now - stampAt) / 0.18f)); }

                // la tablette se retourne en changeant de main, et après une erreur
                float tu = Mathf.Clamp01((now - tabAt) / 0.42f), wide = Mathf.Max(0.03f, Mathf.Abs(Mathf.Cos(tu * Mathf.PI))); int holds = tu < 0.5f ? tellerOld : teller, seen = tu < 0.5f ? signOld : sign; bool face = seen >= 0;
                LivePut(slab, 226f, 566f - 40f * Mathf.Sin(tu * Mathf.PI)); LiveTurn(slab, (-0.035f + 0.012f * Mathf.Sin(now * 1.3f)) * Mathf.Rad2Deg); slab.localScale = new Vector3(wide, 1f, 1f);
                if (front != null) front.enabled = face; if (back != null) back.enabled = !face; if (label.gameObject.activeSelf == face) label.gameObject.SetActive(!face);
                if (carved != null) { carved.enabled = face; if (face) { Sprite s = EtGlyph(seen); if (s != null && carved.sprite != s) carved.sprite = s; } }
                bool on = (a.teller >= 0 || missed) && holds >= 0 && !over, mineNow = holds == mine; if (card.gameObject.activeSelf != on) card.gameObject.SetActive(on); if (leftB.gameObject.activeSelf != (on && !missed)) leftB.gameObject.SetActive(on && !missed);
                bool spy = on && face && !mineNow && !missed; if (told.gameObject.activeSelf != spy) told.gameObject.SetActive(spy);
                if (on)
                {
                    F.SeatV h = seats.FirstOrDefault(s => s.player == holds); if (h != null && who != null) { Sprite s = FSp(Face(h)); if (s != null && who.sprite != s) who.sprite = s; }
                    string n = h != null ? h.name : ""; LiveText(whoT, missed ? "C'ÉTAIT CELUI-LÀ" : mineNow ? "À TOI DE DESSINER" : Caps(n) + " DESSINE"); whoT.color = mineNow || missed ? LiveRed : UiKit.Ink;
                    LiveText(whoS, missed ? mineNow ? "Compare avec ton dessin." : "Compare avec son dessin." : mineNow ? "Garde le clic,\ndans l'eau." : "Clique le même signe.");
                    left.rectTransform.sizeDelta = new Vector2(294f * a.turnLeft, 14f); left.color = a.turnLeft < 0.3f ? EtHot : UiKit.Ochre;
                }

                // l'ardoise ; le signe engagé y vole depuis le haut de l'anneau
                float fu = now - flyAt; bool flying = fu >= 0f && fu < 0.75f && a.good > 0;
                for (int i = 0; i < box.Length; i++)
                {
                    if (box[i] == null || glyph[i] == null) continue; bool used = i <= a.need, last = i == a.need, next = i == a.good && !over; if (box[i].enabled != used) box[i].enabled = used; if (!used) { glyph[i].enabled = false; continue; }
                    Vector2 q = Spot(i, a.need); LivePut(box[i], q.x, q.y); LivePut(glyph[i], q.x, q.y); box[i].color = last ? new Color(UiKit.Ochre.r, UiKit.Ochre.g, UiKit.Ochre.b, 0.9f) : next ? Color.white : new Color(0.79f, 0.785f, 0.706f, 0.75f); box[i].transform.localScale = Vector3.one * (next ? 1f + 0.05f * Mathf.Sin(now * 6f) : 1f);
                    int k = last ? won && w > 0.25f ? EtHome : -1 : i < a.address.Count && !(flying && i == a.good - 1) ? a.address[i] : -1; bool there = k >= 0; if (there && !glyph[i].enabled) { Sprite s = EtGlyph(k); if (s != null) glyph[i].sprite = s; } glyph[i].enabled = there;
                    if (last) { float u = Mathf.Clamp01((w - 0.25f) / 0.25f); glyph[i].color = UiKit.Ochre; glyph[i].transform.localScale = Vector3.one * (1.5f - 0.5f * u); } else glyph[i].color = UiKit.Cream;
                }
                if (fly != null)
                {
                    if (flying && !fly.enabled) { Sprite s = EtGlyph(a.address[a.good - 1]); if (s != null) fly.sprite = s; } fly.enabled = flying;
                    if (flying) { float u = EtSmooth((fu - 0.12f) / 0.6f); Vector2 q = Spot(a.good - 1, a.need); LivePut(fly, Mathf.Lerp(EtCx, q.x, u), Mathf.Lerp(EtCy - EtSign, q.y, u) - 120f * Mathf.Sin(u * Mathf.PI)); fly.transform.localScale = Vector3.one * Mathf.Lerp(1.5f, 0.92f, u); LiveTurn(fly, 360f * u); fly.color = u < 0.35f ? EtHot : UiKit.Cream; }
                }

                // la fin : l'étable et sa soucoupe ; ou la machine à laver ; ou la porte fermée, et chacun s'y cogne
                if (over)
                {
                    if (won)
                    {
                        LiveShow(stable, (w - 0.75f) / 0.35f); float r = Mathf.Repeat((w - 0.8f) * 0.5f, 1f); if (stir != null) { LiveShow(stir, w > 0.8f ? 0.6f * (1f - r) : 0f); stir.transform.localScale = Vector3.one * (0.12f + 0.86f * r); }
                        for (int s = 0; s < jump.Length; s++) { if (jump[s] == null) continue; float m = (w - 1.5f - 0.34f * s) / 0.5f, from = s - (jump.Length - 1) * 0.5f; jump[s].enabled = m > 0f && m < 1f; if (!jump[s].enabled) continue; LivePut(jump[s], EtCx + from * Mathf.Lerp(190f, 26f, m), Mathf.Lerp(830f, 600f, m) - 190f * Mathf.Sin(m * Mathf.PI)); jump[s].transform.localScale = Vector3.one * (1.25f - 1.05f * m * m); LiveTurn(jump[s], m * 286f); }
                        if (wave != null) { float u = w - 0.55f, k = u < 0f || u > 0.8f ? 0f : u < 0.24f ? 0.1f + 1.12f * Mathf.Sin(u / 0.24f * Mathf.PI * 0.5f) : 1.22f * (1f - EtSmooth((u - 0.24f) / 0.5f)); wave.enabled = k > 0.02f; wave.transform.localScale = Vector3.one * k; LiveTurn(wave, u * 28f); }
                    }
                    else if (_lv.level == 1) { float o = (w - 0.15f) / 0.3f; LiveShow(wash, o); LiveShow(rim, o); if (wash != null) LiveTurn(wash, w * 240f); if (rim != null) LivePut(rim, EtCx + 2f * Mathf.Sin(now * 55f), EtCy + 2f * Mathf.Cos(now * 47f)); }
                    else
                    {
                        if (iris != null) { iris.enabled = w > 0.1f; Sprite s = shutter[w < 0.24f ? 0 : w < 0.38f ? 1 : 2]; if (s != null && iris.sprite != s) iris.sprite = s; }
                        for (int s = 0; s < bump.Length; s++)
                        {
                            float m = w - 0.8f - 0.36f * s, u = m / 0.22f, z = m - 0.22f, side = s % 2 == 1 ? 1f : -1f; Vector2 d = EtDents[s % 4]; if (dent[s] != null) dent[s].enabled = m > 0.22f; if (m > 0.22f && hits <= s) { hits = s + 1; LiveShake(9f); }
                            if (bump[s] == null) continue; bump[s].enabled = m > 0f && m < 1.1f; if (!bump[s].enabled) continue;
                            if (u < 1f) { LivePut(bump[s], Mathf.Lerp(EtCx + (s - (bump.Length - 1) * 0.5f) * 240f, EtCx + d.x, u), Mathf.Lerp(1060f, EtCy + d.y, u)); bump[s].transform.localScale = Vector3.one * (1.23f - 0.23f * u); }
                            else { LivePut(bump[s], EtCx + d.x + side * 90f * z, EtCy + d.y - 160f * z + 1150f * z * z); bump[s].transform.localScale = Vector3.one; LiveTurn(bump[s], side * 286f * z); }
                        }
                    }
                }

                // la souris : la tablette dessine ; les autres cliquent un signe
                if (under >= 0 && _fairClick) { if (under < a.ring.Count && !a.address.Contains(a.ring[under])) _liveAct = under; else Sfx.Play("toc", 0.3f, 0.7f); }
            });
        }
    }
}
