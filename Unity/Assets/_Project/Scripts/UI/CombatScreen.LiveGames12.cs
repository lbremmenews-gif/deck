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
    /// Les mini-jeux du lot 12 : La Chaîne Fantôme. Une vieille télé qui ne passe plus que de la neige. La patte du joueur suit sa souris sur la vitre ; la neige se
    /// calme en rond autour d'elle, on y devine l'émission, et le fantôme s'il est là. Dès qu'une patte le touche, toute la table le voit. Une patte qui frotte
    /// trop vite fait des étincelles, et le fait fuir. Pas de clic. Les mesures sont celles de Docs/maquette-vfx/minijeux12.js (les images).
    /// </summary>
    public sealed partial class CombatScreen
    {
        // ================================================================== LA CHAÎNE FANTÔME

        private const float ChX = F.LiveChaine.Left, ChY = F.LiveChaine.Top, ChW = F.LiveChaine.W, ChH = F.LiveChaine.H, ChPaw = 0.55f;   // la vitre ; la taille des pattes
        private const float ChSheetW = 240f, ChSheetH = 283f, ChMidX = 120f, ChMidY = 137f;                                               // le drap d'un fantôme, et son milieu
        private static readonly Color ChVeil = new Color(0.047f, 0.063f, 0.133f, 0.3f), ChDusk = new Color(0.047f, 0.063f, 0.133f, 0.42f), ChPink = UiKit.Hex(0xf0b7a8), ChGold = UiKit.Hex(0xf6d98b), ChOff = UiKit.Hex(0x4a4256), ChSpark = UiKit.Hex(0xffd34f);
        private static readonly float[] ChButtonX = { 1497f, 1593f }, ChButtonY = { 462f, 534f, 606f };
        // les chaises s'empilent toutes seules sur la table, une par chaîne libérée : où, et tournées de combien (en degrés)
        private static readonly Vector2[] ChPile = { new Vector2(104f, 0f), new Vector2(92f, 174f), new Vector2(120f, 6f), new Vector2(82f, 83f), new Vector2(112f, 189f), new Vector2(94f, -9f), new Vector2(126f, 97f) };
        private static float ChStack(int i) => 672f - 62f * i;
        // ce que passe chaque chaîne libérée
        private static readonly string[] ChLegend = { "Météo : il neige partout, même dans la télé.", "C'est prêt : la soupe vous regarde.", "Quatre chaises en bois, dont une possédée.", "La course d'escargots, en direct, troisième jour.", "Avis de recherche : on ne sait plus qui.", "Fin des programmes." };

        /// <summary>Le rond où la neige s'est calmée : dedans, l'émission dans la pénombre, et les fantômes s'il y en a. origin : le coin de la vitre, vu de dedans.</summary>
        private sealed class ChCalm { public Image disc; public RectTransform origin; public RawImage[] show; public Image[] ghost; }

        /// <summary>Un fantôme que quelqu'un touche. Au-dessus, une place par patte qu'il faut ; autour, la prise qui se referme.</summary>
        private sealed class ChCatch { public RectTransform at; public Image sheet, gauge, ripple; public Image[] slot, mark; public int id, had; public float since; }

        /// <summary>Le salon : le panneau de la télé, la pile de chaises (quand chacune est arrivée), la poupée.</summary>
        private sealed class ChRoom { public Image knob; public Image[] glow, button, chair, pupil; public TextMeshProUGUI[] number; public RectTransform doll; public float turn, near, lookX, lookY; public readonly List<float> pile = new List<float>(); }

        /// <summary>La neige. Une seule image, répétée ; elle saute onze fois par seconde.</summary>
        private RawImage ChSnow(RectTransform parent)
        {
            RawImage r = LiveDecor(parent, "mini_chaine_neige", ChW, ChH, UiKit.Muted); if (r.texture != null) r.texture.wrapMode = TextureWrapMode.Repeat; return r;
        }

        private static void ChBoil(RawImage snow, float now) { int q = Mathf.FloorToInt(now * 11f) % 9973; snow.uvRect = new Rect(q * 397 % 1100 / 1100f, q * 61 % 700 / 700f, q % 2 == 0 ? 1f : -1f, 1f); }

        private RectTransform ChGlass(RectTransform parent, out RawImage boil, out Image veil)
        {
            RectTransform glass = LiveMask(parent, "Vitre", ChX, ChY, ChW, ChH); boil = ChSnow(glass); veil = FairBox(glass, 0, 0, ChW, ChH, ChVeil, "Voile"); return glass;
        }

        private ChCalm ChMakeCalm(RectTransform glass, int ghosts, int shows)
        {
            var c = new ChCalm { disc = ToyPiece(glass, "mini_chaine_calme", 0, 0, 256, 256) }; if (c.disc == null) return c; c.disc.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            c.origin = CuPoint("Coin", c.disc.transform); c.show = Enumerable.Range(0, shows).Select(i => LiveDecor(c.origin, "mini_chaine_image_" + i, ChW, ChH, UiKit.Muted)).ToArray(); FairBox(c.origin, 0, 0, ChW, ChH, ChDusk, "Pénombre");
            c.ghost = Enumerable.Range(0, ghosts).Select(i => ToyPiece(c.origin, "mini_chaine_drap_0", 0, 0, ChSheetW, ChSheetH, 0.5f, ChMidY / ChSheetH)).ToArray(); foreach (Image g in c.ghost) CuShow(g, false); return c;
        }

        /// <summary>Le rond suit la patte, et se referme quand elle va vite (size : 1, grand ouvert) ; ce qu'il montre, lui, ne bouge pas.</summary>
        private static void ChPutCalm(ChCalm c, bool on, float x = 0f, float y = 0f, float size = 1f, int channel = 0)
        {
            if (c.disc == null) return; if (c.disc.gameObject.activeSelf != on) c.disc.gameObject.SetActive(on); if (!on) return; float half = 128f * size; c.disc.rectTransform.sizeDelta = new Vector2(2f * half, 2f * half);
            LivePut(c.disc, x - ChX, y - ChY); LivePut(c.origin, half - (x - ChX), half - (y - ChY)); for (int i = 0; i < c.show.Length; i++) if (c.show[i].enabled != (i == channel)) c.show[i].enabled = i == channel;
        }

        /// <summary>Un fantôme qui flotte tranquillement, vu dans le rond.</summary>
        private static void ChFloat(Image g, bool on, float now = 0f, float x = 0f, float y = 0f) { CuShow(g, on); if (!on || g == null) return; LivePut(g, x - ChX, y - ChY); LiveTurn(g, 3.4f * Mathf.Sin(now * 2.6f + x * 0.004f)); }

        private ChCatch ChMakeCatch(Transform parent, int need)
        {
            var c = new ChCatch { at = CuPoint("Tenu", parent), slot = new Image[need], mark = new Image[need] }; c.ripple = ToyPiece(c.at, "mini_chaine_anneau", -140, -140, 280, 280); LiveShow(ToyPiece(c.at, "mini_lueur", -240, -240, 480, 480), 0.7f);
            c.gauge = ToyPiece(c.at, "mini_chaine_prise", -180, -180, 360, 360); if (c.gauge != null) { c.gauge.type = Image.Type.Filled; c.gauge.fillMethod = Image.FillMethod.Radial360; c.gauge.fillOrigin = (int)Image.Origin360.Top; c.gauge.fillAmount = 0f; }
            c.sheet = ToyPiece(c.at, "mini_chaine_drap_0", -ChMidX, -ChMidY, ChSheetW, ChSheetH, 0.5f, ChMidY / ChSheetH);
            for (int i = 0; i < need; i++) { float x = (i - (need - 1) * 0.5f) * 66f; Image rim = ToyPiece(c.at, "consigne_rond", x - 32f, -212, 64, 64); if (rim != null) rim.color = UiKit.Ink; c.slot[i] = ToyPiece(c.at, "consigne_rond", x - 27f, -207, 54, 54); c.mark[i] = ToyPiece(c.at, "mini_chaine_trace", x - 20f, -200, 40, 40); }
            c.at.gameObject.SetActive(false); return c;
        }

        /// <summary>hands : la couleur de chaque patte posée. Assez de pattes : il rit, ça chatouille, et la prise se referme.</summary>
        private void ChHold(ChCatch c, bool on, float now, int id = 0, float x = 0f, float y = 0f, float hold = 0f, IReadOnlyList<Color> hands = null)
        {
            if (c.at.gameObject.activeSelf != on) c.at.gameObject.SetActive(on); if (!on) { c.id = 0; c.had = 0; return; } if (c.id != id) { c.id = id; c.since = now; c.had = 0; }
            bool enough = hands.Count >= c.slot.Length; float t = now - c.since, u = t / 0.7f; LivePut(c.at, x, y); c.had = hands.Count;
            if (c.ripple != null) { LiveShow(c.ripple, u < 1f ? 1f - u : 0f); c.ripple.transform.localScale = Vector3.one * (0.8f + 1.5f * Mathf.Clamp01(u)); }
            if (c.gauge != null) { CuShow(c.gauge, hold > 0.01f); c.gauge.fillAmount = hold; c.gauge.color = ChGold; }
            if (c.sheet != null) { SeSwap(c.sheet, enough ? "mini_chaine_drap_1" : "mini_chaine_drap_0"); LivePut(c.sheet, enough ? 6f * Mathf.Sin(now * 60f) : 0f, 0f); LiveTurn(c.sheet, enough ? 5f * Mathf.Sin(now * 37f) : 3.4f * Mathf.Sin(now * 5f)); c.sheet.transform.localScale = Vector3.one * (0.85f + 0.15f * SeBounce(t / 0.15f) + 0.12f * hold); }
            for (int i = 0; i < c.slot.Length; i++) { bool has = i < hands.Count; if (c.slot[i] != null) c.slot[i].color = has ? hands[i] : ChOff; LiveShow(c.mark[i], has ? 1f : 0.3f); }
        }

        private ChRoom ChMakeRoom(RectTransform parent)
        {
            var r = new ChRoom(); ToyPiece(parent, "mini_chaine_cadre", 255, 100, 1180, 780); r.knob = ToyPiece(parent, "mini_chaine_molette", 1470, 255, 150, 150);
            Vector2 At(int i) => new Vector2(ChButtonX[i % 2], ChButtonY[i / 2]);
            r.glow = Enumerable.Range(0, 6).Select(i => ToyPiece(parent, "mini_lueur", At(i).x - 85f, At(i).y - 75f, 170, 150)).ToArray(); foreach (Image g in r.glow) LiveShow(g, 0f);
            r.button = Enumerable.Range(0, 6).Select(i => ToyPiece(parent, "mini_chaine_bouton_0", At(i).x - 48f, At(i).y - 36f, 96, 72)).ToArray(); r.number = r.button.Select((b, i) => FairTxt(b != null ? b.transform : parent, (i + 1).ToString(), 8, 6, 80, 58, 32, UiKit.Ink)).ToArray();
            r.chair = Enumerable.Range(0, ChPile.Length).Select(i => ToyPiece(parent, "mini_chaine_chaise", 0, 0, 200, 280)).ToArray(); foreach (Image c in r.chair) CuShow(c, false);
            r.doll = ChMakeDoll(parent, out r.pupil); LivePut(r.doll, F.LiveChaine.DollX, F.LiveChaine.DollY); return r;
        }

        private RectTransform ChMakeDoll(Transform parent, out Image[] pupil)
        {
            RectTransform d = CuPoint("Poupee", parent); ToyPiece(d, "mini_chaine_poupee", -128, -130, 260, 400); pupil = Enumerable.Range(0, 2).Select(i => ToyPiece(d, "mini_chaine_pupille", -16, -16, 32, 32)).ToArray(); ChLook(pupil, 0f, 0f); return d;
        }

        private static void ChLook(Image[] pupil, float x, float y) { if (pupil[0] != null) LivePut(pupil[0], -32f + 12f * x, 2f + 12f * y); if (pupil[1] != null) LivePut(pupil[1], 32f + 12f * x, -2f + 12f * y); }

        /// <summary>Une chaise, posée par son milieu. turn : en degrés.</summary>
        private static void ChSeat(Image im, float x, float y, float turn, float size) { if (im == null) return; CuShow(im, size > 0f); LivePut(im, x, y); LiveTurn(im, turn); im.transform.localScale = Vector3.one * size; }

        /// <summary>Le panneau : la molette avance d'un cran par chaîne libérée, son bouton s'allume, celui de la chaîne cherchée clignote.</summary>
        private void ChPanel(ChRoom r, float now, float dt, int freed, int goal, float caughtAt)
        {
            r.turn = Mathf.Lerp(r.turn, 60f * freed, 1f - Mathf.Exp(-14f * dt)); if (r.knob != null) LiveTurn(r.knob, r.turn); float since = now - caughtAt - 0.75f; bool blink = Mathf.FloorToInt(now * 2.6f) % 2 == 0;
            for (int i = 0; i < 6; i++)
            {
                bool last = i == freed - 1, lit = i < freed && !(last && since < 0f), looks = i == freed && freed < goal && blink; LiveShow(r.glow[i], lit ? 0.27f : 0f); r.number[i].color = lit || looks ? UiKit.Ink : UiKit.Hex(0xcfc6da);
                if (r.button[i] == null) continue; SeSwap(r.button[i], lit || looks ? "mini_chaine_bouton_1" : "mini_chaine_bouton_0"); r.button[i].transform.localScale = Vector3.one * (0.9f + (last && since > 0f ? 0.25f * Mathf.Max(0f, 1f - since / 0.3f) : 0f));
            }
        }

        /// <summary>La pile : une chaise de plus à chaque chaîne libérée. Personne ne l'a vue arriver ; elle se balance encore un peu.</summary>
        private static void ChStackUp(ChRoom r, float now)
        {
            for (int i = 0; i < r.chair.Length; i++)
            {
                if (i >= r.pile.Count || now < r.pile[i]) { CuShow(r.chair[i], false); continue; }
                float t = now - r.pile[i]; ChSeat(r.chair[i], ChPile[i].x, ChStack(i), ChPile[i].y + (t < 3f ? 9.2f * Mathf.Exp(-3.4f * t) * Mathf.Sin(21f * t) : 0f), 0.5f * SeBounce(t / 0.2f));
            }
        }

        /// <summary>La poupée : elle grandit un peu à chaque chaîne (elle s'approche), et ses yeux suivent quelque chose.</summary>
        private static void ChWatch(ChRoom r, float now, float dt, int freed, float x, float y)
        {
            r.near = Mathf.Lerp(r.near, freed, 1f - Mathf.Exp(-3f * dt)); r.lookX = Mathf.Lerp(r.lookX, x, 1f - Mathf.Exp(-8.6f * dt)); r.lookY = Mathf.Lerp(r.lookY, y, 1f - Mathf.Exp(-8.6f * dt));
            LiveTurn(r.doll, 1.15f * Mathf.Sin(now * 0.9f)); r.doll.localScale = Vector3.one * (0.62f + 0.045f * r.near); ChLook(r.pupil, r.lookX, r.lookY);
        }

        /// <summary>Une patte sur la vitre : la paume est au point, la manche descend et se perd.</summary>
        private RectTransform ChMakePaw(Transform parent, string hero) { RectTransform p = CuPoint("Patte " + hero, parent); ToyPiece(p, "mini_ouija_patte_" + hero, -160, -84, 320, 420); p.localScale = Vector3.one * ChPaw; return p; }

        /// <summary>Le drap part tout seul jusqu'au bouton de la chaîne, et l'ange, tout nu, se sauve sur le tapis. t : depuis qu'on l'a attrapé.</summary>
        private void ChPull(Image won, Image runner, float now, float t, Vector2 from, int button)
        {
            Vector2 lamp = new Vector2(ChButtonX[button % 2], ChButtonY[button / 2]); float side = from.x < 845f ? -1f : 1f; CuShow(won, t >= 0f && t < 0.8f);
            if (t >= 0f && t < 0.8f && won != null) { float u = Mathf.Clamp01((t - 0.16f) / 0.6f), e = u * u; LivePut(won, Mathf.Lerp(from.x, lamp.x, e), Mathf.Lerp(from.y, lamp.y, e) - 170f * Mathf.Sin(u * Mathf.PI)); LiveTurn(won, side * 360f * e); won.transform.localScale = Vector3.one * (t < 0.16f ? 1f + 0.35f * SeBounce(t / 0.16f) : Mathf.Lerp(1.35f, 0.14f, e)); }
            bool flees = t > 0.3f && t < 1.9f; CuShow(runner, flees); if (flees && runner != null) { float u = (t - 0.3f) / 1.6f, z = 0.8f * SeBounce((t - 0.3f) / 0.15f); SeSwap(runner, Mathf.FloorToInt(now * 9f) % 2 == 0 ? "mini_chaine_fuyard_0" : "mini_chaine_fuyard_1"); LivePut(runner, from.x + side * 1500f * u * u, 896f - 14f * Mathf.Abs(Mathf.Sin(now * 14f))); LiveTurn(runner, 3.4f * side); runner.transform.localScale = new Vector3(z * side, z, 1f); }
        }

        /// <summary>À la consigne, sept secondes de partie : ma patte cherche, il apparaît dessous, les autres arrivent, et on le tire de la télé.</summary>
        private void ChTeaser(RectTransform world, F.FlowView f)
        {
            List<string> heroes = f.seats.OrderBy(s => _v != null && s.player == _v.playerId ? -1 : s.player).Select(s => Deck.Authority.ArcanaAuthority.ToArcana(s.classId)).Take(3).ToList(); while (heroes.Count < 3) heroes.Add("hibou");   // moi, et deux amis
            RectTransform glass = ChGlass(world, out RawImage boil, out _); ChCalm calm = ChMakeCalm(glass, 1, 1); Image ring = ToyPiece(glass, "mini_chaine_anneau", 0, 0, 280, 280); RawImage show = LiveDecor(glass, "mini_chaine_image_0", ChW, ChH, UiKit.Muted); LiveShow(show, 0f); ChRoom room = ChMakeRoom(world); room.lookX = -0.98f; room.lookY = -0.1f;
            ChCatch held = ChMakeCatch(world, 3); RectTransform[] paw = { ChMakePaw(world, heroes[1]), ChMakePaw(world, heroes[2]), ChMakePaw(world, heroes[0]) }; Vector4[] way = { new Vector4(330f, 800f, -62f, 46f), new Vector4(1080f, 790f, 66f, 40f) }; Image won = ToyPiece(world, "mini_chaine_drap_1", 0, 0, ChSheetW, ChSheetH), runner = ToyPiece(world, "mini_chaine_fuyard_0", 0, 0, 200, 204); CuShow(won, false); CuShow(runner, false);
            Action<char> mouse = LbMouse(world, 845f, 800f); var tints = heroes.Select(BoTint).ToArray(); var hands = new List<Color>(); room.pile.Add(-9f); room.pile.Add(999999f);
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return; float t = Mathf.Repeat(now - _liveAt, 7.6f), dt = Mathf.Min(0.1f, Time.unscaledDeltaTime), gx = 690f + 60f * Mathf.Sin(t * 1.1f), gy = 420f + 40f * Mathf.Sin(t * 1.7f), k = EtSmooth((t - 1.9f) / 0.4f); const float Got = 5f; bool caught = t > Got; float s = t - Got;
                float x = t < 1f ? Mathf.Lerp(420f, 930f, EtSmooth(t)) : Mathf.Lerp(930f, gx - 6f, EtSmooth((t - 1f) / 1.1f)), y = t < 1f ? Mathf.Lerp(330f, 590f, EtSmooth(t)) : Mathf.Lerp(590f, gy + 50f, EtSmooth((t - 1f) / 1.1f)); if (caught) { float back = EtSmooth((t - 6.6f) / 0.9f); x = Mathf.Lerp(x, 420f, back); y = Mathf.Lerp(y, 330f, back); }
                bool touch = !caught && Mathf.Abs(x - gx) < 96f && Mathf.Abs(y - gy) < 112f && t > 1f; ChBoil(boil, now); ChPutCalm(calm, !caught, x, y); if (calm.disc != null) ChFloat(calm.ghost[0], !caught, now, gx, gy); CuShow(ring, !caught); if (ring != null) { LivePut(ring, x - ChX, y - ChY); ring.color = touch ? ChGold : Color.white; }
                hands.Clear(); if (touch) hands.Add(tints[0]);
                for (int i = 0; i < 2; i++) { float e = caught ? 1f - EtSmooth((s - 0.4f) / 0.7f) : EtSmooth((t - 2.5f - 0.35f * i) / 0.95f); if (paw[i].gameObject.activeSelf != e > 0f) paw[i].gameObject.SetActive(e > 0f); LivePut(paw[i], Mathf.Lerp(way[i].x, gx + way[i].z, e), Mathf.Lerp(way[i].y, gy + way[i].w, e)); if (touch && e > 0.8f) hands.Add(tints[i + 1]); }
                LivePut(paw[2], x, y); ChHold(held, touch, now, 1, gx, gy, Mathf.Clamp01((t - 3.8f) / 1.2f), hands); ChPull(won, runner, now, caught ? s : -1f, new Vector2(gx, gy), 0); LiveShow(show, caught ? Mathf.Clamp01(s / 0.12f) * Mathf.Clamp01((7.4f - t) / 0.2f) : 0f);
                room.pile[1] = caught && s > 0.9f ? now - s + 0.9f : now + 9f; ChPanel(room, now, dt, caught ? 1 : 0, 6, now - s); ChStackUp(room, now); ChWatch(room, now, dt, 0, -0.98f, -0.1f); mouse(caught && t < 6.6f ? ' ' : 'M');
            });
        }

        private void ChBuild(RectTransform world, RectTransform top, F.FlowView f)
        {
            List<F.SeatV> seats = f.seats.OrderBy(s => s.player).ToList(); int all = seats.Count, mine = Mathf.Clamp(_v != null ? _v.playerId : 0, 0, all - 1); const int Things = 2;
            List<string> hero = seats.Select(s => Deck.Authority.ArcanaAuthority.ToArcana(s.classId)).ToList(); int[] order = Enumerable.Range(1, all).Select(q => (mine + q) % all).ToArray();   // moi par-dessus les autres

            // ---- du fond vers le devant : le salon vidé (pour la fin), la vitre et tout ce qui se passe derrière elle
            RectTransform stage = CuStage(world); RawImage empty = LiveDecor(stage, "mini_chaine_vide", StageW, StageH, LiveNight); LiveShow(empty, 0f); RectTransform glass = ChGlass(stage, out RawImage boil, out Image veil); ChCalm calm = ChMakeCalm(glass, Things, 6);
            Image[] outline = Enumerable.Range(0, Things).Select(i => ToyPiece(glass, "mini_chaine_contour", 0, 0, ChSheetW, ChSheetH, 0.5f, ChMidY / ChSheetH)).ToArray(); foreach (Image o in outline) CuShow(o, false);
            var ring = new Image[all]; foreach (int s in order) { ring[s] = ToyPiece(glass, "mini_chaine_anneau", 0, 0, 280, 280); CuShow(ring[s], false); }
            Image dark = FairBox(glass, 0, 0, ChW, ChH, UiKit.Hex(0x0b0e18), "Noir"); CuShow(dark, false); RawImage[] show = Enumerable.Range(0, 6).Select(i => LiveDecor(glass, "mini_chaine_image_" + i, ChW, ChH, UiKit.Muted)).ToArray(); foreach (RawImage s in show) LiveShow(s, 0f);
            Image strip = FairBox(glass, 0, 742f - ChY, ChW, 66, new Color(0.05f, 0.04f, 0.07f, 0.82f), "Sous-titre"); TextMeshProUGUI legend = LiveFit(FairTxt(strip.transform, "", 90, 1, ChW - 180f, 64, 38, UiKit.Cream), 18f, true); strip.gameObject.SetActive(false);
            Image reach = ToyPiece(glass, "mini_chaine_main", 0, 0, 420, 520); CuShow(reach, false); Image white = FairBox(glass, 0, 0, ChW, 8, Color.white, "Trait"); CuShow(white, false); Image halo = ToyPiece(glass, "mini_lueur", 470, 270, 160, 160), dot = ToyPiece(glass, "consigne_rond", 541, 341, 18, 18); LiveShow(halo, 0f); LiveShow(dot, 0f);
            RectTransform kept = CuPoint("Retenus", glass), prey = ChMakeDoll(kept, out Image[] stare), wave = CuPoint("Main", kept, 560f - ChX, 760f - ChY); ChLook(stare, 0f, 0.4f); ToyPiece(wave, "mini_chaine_main", -210, 0, 420, 520); kept.gameObject.SetActive(false);
            ChRoom room = ChMakeRoom(stage);

            // ---- sur la vitre : les fantômes qu'une patte touche, les pattes et leurs étincelles ; puis celui qui se sauve, et celui qui sort de la télé
            ChCatch[] held = Enumerable.Range(0, Things).Select(_ => ChMakeCatch(stage, Mathf.Max(1, all - 1))).ToArray(); var paw = new RectTransform[all]; var spark = new Image[all]; foreach (int s in order) { paw[s] = ChMakePaw(stage, hero[s]); spark[s] = ToyPiece(stage, "mini_chaine_jus_0", 0, 0, 240, 240); CuShow(spark[s], false); paw[s].gameObject.SetActive(false); }
            Image[] scared = Enumerable.Range(0, 3).Select(i => ToyPiece(stage, "mini_chaine_drap_2", 0, 0, ChSheetW, ChSheetH)).Reverse().ToArray(); Image won = ToyPiece(stage, "mini_chaine_drap_1", 0, 0, ChSheetW, ChSheetH), runner = ToyPiece(stage, "mini_chaine_fuyard_0", 0, 0, 200, 204); foreach (Image i in scared.Concat(new[] { won, runner })) CuShow(i, false);

            // ---- autour : l'heure, sur l'horloge de la télé ; et une seule phrase, qui dit quoi faire maintenant
            LiveTimer(top, 1545, 179); RectTransform sign = CuPoint("Consigne", top, 845, 941); Image hint = FairBox(sign, -415, -29, 830, 58, UiKit.Cream, "Papier"); UiKit.InkOutline(hint.gameObject, 5f); TextMeshProUGUI said = LiveFit(FairTxt(hint.transform, "", 16, 1, 798, 56, 31, UiKit.Ink), 13f, true); sign.gameObject.SetActive(false);

            float[] ax = Enumerable.Repeat(845f, all).ToArray(), ay = Enumerable.Repeat(560f, all).ToArray(), shock = new float[all], shockAt = Enumerable.Repeat(-9f, all).ToArray(), hotAt = Enumerable.Repeat(-9f, all).ToArray(); var hands = new List<Color>();
            float caughtAt = -9f, fledAt = -9f, breathAt = -9f, crackAt = -9f, laughAt = -9f, signAt = -9f, overAt = -1f, speed = 0f, open = 1f; Vector2 caught = Vector2.zero, fled = Vector2.zero, flees = Vector2.up, was = new Vector2(_fairMx, _fairMy); bool first = true, reached = false;
            void Hint(string text, Color paper) { bool on = text != null; if (sign.gameObject.activeSelf != on) sign.gameObject.SetActive(on); if (!on) return; if (hint.color != paper) { hint.color = paper; signAt = Now; } LiveText(said, text); sign.localScale = Vector3.one * (1f + 0.06f * Mathf.Exp(-(Now - signAt) / 0.12f)); }
            _mapAnim.Add((now, st) =>
            {
                if (_lv == null || world == null) return; F.ChaineV m = _lv.chaine, o = _lvOld != null && _lvOld.chaine.px.Count == _lv.chaine.px.Count ? _lvOld.chaine : m; if (m.px.Count < all || m.shocks.Count < all) return; float dt = Mathf.Min(0.1f, Time.unscaledDeltaTime);
                if (first) { first = false; int here = 1 + (m.freed >= m.goal ? m.caught - 1 : m.caught); while (room.pile.Count < here) room.pile.Add(-9f); room.turn = 60f * m.freed; room.near = m.freed; }

                // ---- ce que l'hôte annonce : on en a tiré un de la télé, un autre s'est sauvé, une patte a pris le jus
                if (LiveNew(0, m.caught))
                {
                    caughtAt = now; caught = new Vector2(m.cx, m.cy); LiveShake(9f); Sfx.Play("mini_chaine_pop", 1f); Sfx.Play("mini_chaine_clac", 0.8f, 1f, 0.1f); Sfx.Play("mini_chaine_bouton", 0.8f, 1f, 0.72f);
                    if (!_lv.over) { Sfx.Play("mini_chaine_image_" + Mathf.Clamp(m.freed - 1, 0, 5), 0.75f, 1f, 0.18f); Sfx.Play("mini_chaine_pieds", 0.6f, 1f, 0.5f); Sfx.Play("mini_chaine_chaise", 0.6f, 1f, 1.1f); room.pile.Add(now + 1.1f); }
                }
                if (LiveNew(1, m.fled)) { fledAt = now; fled = new Vector2(m.fx, m.fy); flees = new Vector2(m.dx, m.dy); Sfx.Play("mini_chaine_peur", 0.9f); int who = Mathf.Clamp(m.scarer, 0, all - 1); LivePop(m.fx, m.fy < 470f ? m.fy + 190f : m.fy - 170f, who == mine ? "TROP VITE !" : Caps(seats[who].name) + " LUI A FAIT PEUR !", LiveRed, 1100f); }
                for (int s = 0; s < all; s++) { if (m.shocks[s] > 0f && shock[s] <= 0f) { shockAt[s] = now; Sfx.Play("mini_chaine_jus", s == mine ? 0.9f : 0.5f); if (s == mine) LiveShake(14f); } shock[s] = m.shocks[s]; }
                if (_lv.over) { if (overAt < 0f) { overAt = now; Close(); } Ending(now, dt, now - overAt); return; }

                // ---- mon seul geste : ma patte suit ma souris tout de suite. Trop vite, elle fait des étincelles, et la neige se referme
                bool play = _liveT >= 0f, shows = m.show > 0f, numb = m.shocks[mine] > 0f, near = false; float glide = 1f - Mathf.Exp(-22f * dt), dash = new Vector2(_fairMx - was.x, _fairMy - was.y).magnitude / Mathf.Max(0.001f, Time.unscaledDeltaTime); was = new Vector2(_fairMx, _fairMy);
                for (int s = 0; s < all; s++) { if (s == mine) { ax[s] = _fairMx; ay[s] = _fairMy; continue; } ax[s] = Mathf.Lerp(ax[s], Mathf.Lerp(o.px[s], m.px[s], _lvK), glide); ay[s] = Mathf.Lerp(ay[s], Mathf.Lerp(o.py[s], m.py[s], _lvK), glide); }
                speed += (dash - speed) * (1f - Mathf.Exp(-dt / F.LiveChaine.Smooth)); if (speed > F.LiveChaine.Fast) hotAt[mine] = now; foreach (int s in m.hot) if (s >= 0 && s < all) hotAt[s] = now; open = Mathf.Lerp(open, 1f - 0.55f * Mathf.Clamp01((speed - 450f) / (F.LiveChaine.Fast - 450f)), 1f - Mathf.Exp(-16f * dt)); bool hot = play && !shows && now - hotAt[mine] < 0.2f;
                if (hot && now - crackAt > 0.4f) { crackAt = now; Sfx.Play("mini_chaine_frotte", 0.45f, 0.92f + 0.16f * Mathf.Abs(Mathf.Sin(now * 7f))); }

                // ---- derrière la vitre : la neige saute partout, sauf dans mon rond ; ce qui flotte tout près de ma patte ; ce que quelqu'un touche, tout le monde le voit
                ChBoil(boil, now); ChPutCalm(calm, play && !shows && !numb, ax[mine], ay[mine], open, Mathf.Clamp(m.freed, 0, 5)); int touched = 0, best = 0; bool mineOn = false, tickled = false;
                for (int i = 0; i < Things; i++)
                {
                    F.ChaineGhostV g = play && !shows && i < m.ghosts.Count ? m.ghosts[i] : null; bool lit = g != null && g.hands.Count > 0; if (calm.disc != null) ChFloat(calm.ghost[i], false); if (g == null) { CuShow(outline[i], false); ChHold(held[i], false, now); continue; }
                    F.ChaineGhostV b = o.ghosts.FirstOrDefault(q => q.id == g.id) ?? g; float x = Mathf.Lerp(b.x, g.x, _lvK), y = Mathf.Lerp(b.y, g.y, _lvK); if (calm.disc != null) ChFloat(calm.ghost[i], !lit, now, x, y); CuShow(outline[i], m.bare && !lit); if (m.bare && outline[i] != null) LivePut(outline[i], x - ChX, y - ChY);
                    if (!lit) { if (Vector2.Distance(new Vector2(x, y), new Vector2(ax[mine], ay[mine])) < F.LiveChaine.Calm + 60f) near = true; ChHold(held[i], false, now); continue; }
                    touched++; best = Mathf.Max(best, g.hands.Count); if (g.hands.Contains(mine)) mineOn = true; if (g.hands.Count >= m.need) tickled = true; hands.Clear(); foreach (int s in g.hands) if (s >= 0 && s < all) hands.Add(BoTint(hero[s]));
                    if (held[i].id != g.id || g.hands.Count > held[i].had) Sfx.Play("mini_chaine_touche", 0.8f, 1f + 0.12f * (g.hands.Count - 1)); ChHold(held[i], true, now, g.id, x, y, Mathf.Lerp(b.hold, g.hold, _lvK), hands);
                }
                if (tickled && now - laughAt > 1.6f) { laughAt = now; Sfx.Play("mini_chaine_rire", 0.8f); }
                if (near && !numb && now - breathAt > 1.1f) { breathAt = now; Sfx.Play("mini_chaine_souffle", 0.55f, 0.9f + 0.2f * Mathf.Abs(Mathf.Sin(now * 3f))); }
                foreach (int s in order) { bool on = play && !shows && m.shocks[s] <= 0f, sparks = now - hotAt[s] < 0.2f; if (ring[s] == null) continue; ring[s].color = sparks ? ChSpark : s == mine ? Color.white : BoTint(hero[s]); LiveShow(ring[s], on ? s == mine ? 1f : 0.5f : 0f); if (!on) continue; LivePut(ring[s], ax[s] - ChX, ay[s] - ChY); ring[s].transform.localScale = Vector3.one * (s == mine ? open : sparks ? 0.45f : 1f); }
                float seen = 1f - (o.show > m.show ? Mathf.Lerp(o.show, m.show, _lvK) : m.show), clear = shows ? Mathf.Clamp01(seen / 0.09f) * Mathf.Clamp01((1f - seen) / 0.1f) : 0f; int channel = Mathf.Clamp(m.freed - 1, 0, 5); for (int i = 0; i < 6; i++) LiveShow(show[i], i == channel ? clear : 0f); bool caption = clear > 0.95f; if (strip.gameObject.activeSelf != caption) strip.gameObject.SetActive(caption); if (caption) LiveText(legend, ChLegend[channel]);

                // ---- le décompte : une main sort de la télé, tâte la pièce, et rentre
                CuShow(reach, !play); if (!play && reach != null) { float t = _liveT + 3f, u = t < 2.4f ? EtSmooth(t / 1.1f) : 1f - EtSmooth((t - 2.4f) / 0.35f); if (t > 0f && !reached) { reached = true; Sfx.Play("mini_chaine_main", 0.9f); } LivePut(reach, 600f + 16f * Mathf.Sin(now * 2.1f) - ChX, 250f + 240f * u - ChY); LiveTurn(reach, 5.7f * Mathf.Sin(now * 1.7f)); reach.transform.localScale = Vector3.one * (0.35f + u); LiveShow(reach, Mathf.Clamp01(3f * u)); }
                ChPanel(room, now, dt, m.freed, m.goal, caughtAt); ChStackUp(room, now); ChWatch(room, now, dt, m.freed, shows || !play ? 0f : m.lookX, shows || !play ? 0f : m.lookY);

                // ---- les pattes ; des étincelles au bout de celles qui frottent, et de grands éclairs sur celle qui vient de prendre le jus
                for (int s = 0; s < all; s++)
                {
                    if (paw[s].gameObject.activeSelf != play) paw[s].gameObject.SetActive(play); bool jolt = play && m.shocks[s] > 0f, sparks = play && !shows && !jolt && now - hotAt[s] < 0.2f; LivePut(paw[s], ax[s] + (jolt ? 5f * Mathf.Sin(now * 70f + s) : 0f), ay[s]); paw[s].localScale = Vector3.one * (ChPaw * (s == mine ? 1f : 0.92f));
                    if (spark[s] == null) continue; LiveShow(spark[s], jolt ? Mathf.Clamp01(4f * m.shocks[s]) : sparks ? 1f : 0f); if (!jolt && !sparks) continue; SeSwap(spark[s], Mathf.FloorToInt(now * 14f) % 2 == 0 ? "mini_chaine_jus_0" : "mini_chaine_jus_1"); LivePut(spark[s], ax[s], ay[s] - (jolt ? 0f : 14f)); spark[s].transform.localScale = Vector3.one * (jolt ? 0.8f + 0.25f * Mathf.Clamp01(1f - (now - shockAt[s]) / 0.3f) : 0.62f + 0.08f * Mathf.Sin(now * 40f));
                }

                // ---- il a eu peur : il saute en l'air, et file ; ou bien on l'a tiré de la télé
                float tf = now - fledAt; for (int i = 0; i < scared.Length; i++) { float t = tf - 0.045f * i, u = Mathf.Clamp01((t - 0.16f) / 0.5f), a = tf < 0.7f && t >= 0f && (i == 0 || t > 0.16f) ? (1f - 0.36f * i) * (1f - u * u) : 0f; LiveShow(scared[i], a); if (a <= 0f || scared[i] == null) continue; float jump = t < 0.16f ? 46f * Mathf.Sin(t / 0.16f * Mathf.PI) : 0f; LivePut(scared[i], fled.x + flees.x * 620f * u * u + (t < 0.16f ? 7f * Mathf.Sin(now * 80f) : 0f), fled.y + flees.y * 620f * u * u - jump); LiveTurn(scared[i], 16f * u * (flees.x < 0f ? -1f : 1f)); scared[i].transform.localScale = new Vector3(1.05f - 0.1f * u, 1.15f - 0.1f * u, 1f); }
                float tp = now - caughtAt; ChPull(won, runner, now, tp, caught, channel);

                // ---- la phrase du moment
                if (!play || shows || tp < 1.9f) Hint(null, UiKit.Cream);
                else if (numb) Hint("Aïe ! Ta patte a pris le jus.", ChPink);
                else if (hot) Hint("Doucement ! Ta patte fait des étincelles.", ChPink);
                else if (tickled) Hint(mineOn ? "Ça le chatouille : ne le lâchez pas !" : "Il est pris ! Ne lui faites pas peur.", ChGold);
                else if (touched > 1) Hint("Ils sont deux : choisissez le même !", ChGold);
                else if (touched > 0) Hint(mineOn ? "Tu le tiens ! Suis-le, les autres arrivent." : "Il est là ! Pose ta patte dessus, doucement.", ChGold);
                else Hint("Où est-il ? Il n'apparaît que sous ta patte.", UiKit.Cream);
            });

            // la partie est finie : on range tout ce qui était sur la vitre
            void Close()
            {
                Hint(null, UiKit.Cream); strip.gameObject.SetActive(false); ChPutCalm(calm, false); foreach (ChCatch c in held) ChHold(c, false, 0f); foreach (RectTransform p in paw) p.gameObject.SetActive(false);
                foreach (Image i in outline.Concat(ring).Concat(spark).Concat(scared).Concat(new[] { won, runner, reach })) CuShow(i, false); foreach (RawImage s in show) LiveShow(s, 0f);
            }

            // Gagné : la télé s'éteint, et les chaises s'en vont avec la table, à la queue leu leu. À moitié : de la publicité. Perdu : elle avale les meubles.
            void Ending(float now, float dt, float t)
            {
                F.ChaineV m = _lv.chaine; int level = _lv.level; ChPanel(room, now, dt, m.freed, m.goal, -9f);
                if (level == 2)
                {
                    CuShow(dark, true); CuShow(veil, false); CuShow(boil, false); float u = Mathf.Clamp01((t - 1.1f) / 0.16f), w = Mathf.Clamp01((t - 1.26f) / 0.18f), h = Mathf.Lerp(1f, 0.012f, u), g = Mathf.Clamp01(1f - (t - 1.44f) / 1.4f); LiveShow(show[5], u < 1f ? Mathf.Clamp01(t / 0.12f) : 0f); show[5].transform.localScale = new Vector3(1f, h, 1f);
                    LiveShow(white, u < 1f ? 2f * (u - 0.6f) : w < 1f ? 1f : 0f); white.rectTransform.sizeDelta = u < 1f ? new Vector2(ChW, ChH * h) : new Vector2(ChW * (1f - w), 8f); LivePut(white, ChW * 0.5f, ChH * 0.5f); LiveShow(halo, w < 1f ? 0f : g); LiveShow(dot, w < 1f ? 0f : g); if (halo != null) halo.transform.localScale = Vector3.one * (0.4f + 0.6f * g); if (dot != null) dot.transform.localScale = Vector3.one * (g + 0.2f);
                    ChStackUp(room, now); ChWatch(room, now, dt, m.goal, 0f, 0f);
                    for (int i = 0; i < Mathf.Min(room.chair.Length, room.pile.Count); i++)
                    {
                        float d = t - 1.5f - 0.34f * i; if (d < 0f) continue; Vector2 p = ChPile[i]; float v = d / 0.5f; if (v < 1f) { ChSeat(room.chair[i], Mathf.Lerp(p.x, 170f, v), Mathf.Lerp(ChStack(i), 606f, v * v) - 80f * Mathf.Sin(v * Mathf.PI), p.y * (1f - v), Mathf.Lerp(0.5f, 0.74f, v)); continue; }
                        float s = d - 0.5f, hop = Mathf.Sin(7.2f * s); ChSeat(room.chair[i], 170f + 235f * s, 606f - 62f * Mathf.Abs(hop), 9.2f * hop, 0.74f);
                    }
                    return;
                }
                ChBoil(boil, now);
                if (level == 1) { float beat = Mathf.Sin(now * 2.3f); LiveShow(show[2], (beat > -0.76f ? 0.86f : 0.35f) * Mathf.Clamp01(t / 0.3f)); LivePut(show[2], ChW * 0.5f, ChH * 0.5f + (beat < -0.7f ? 30f * Mathf.Sin(now * 40f) : 0f)); ChStackUp(room, now); ChWatch(room, now, dt, m.freed, -1f, 0f); return; }
                float gone = Mathf.Clamp01((t - 0.1f) / 1f), k = gone * gone; LiveShow(empty, EtSmooth(t / 0.35f)); for (int i = 0; i < room.chair.Length; i++) { bool on = gone < 1f && i < room.pile.Count; CuShow(room.chair[i], on); if (!on) continue; Vector2 p = ChPile[i]; ChSeat(room.chair[i], Mathf.Lerp(p.x, 845f, k), Mathf.Lerp(ChStack(i), 490f, k), p.y + 516f * k * (i % 2 == 0 ? -1f : 1f), Mathf.Lerp(0.5f, 0.05f, k)); }
                if (room.doll.gameObject.activeSelf != gone < 1f) room.doll.gameObject.SetActive(gone < 1f); LivePut(room.doll, Mathf.Lerp(F.LiveChaine.DollX, 845f, k), Mathf.Lerp(F.LiveChaine.DollY, 490f, k)); LiveTurn(room.doll, -458f * k); room.doll.localScale = Vector3.one * Mathf.Lerp(0.62f, 0.05f, k);
                bool inside = gone >= 1f; if (kept.gameObject.activeSelf != inside) kept.gameObject.SetActive(inside); if (!inside) return; float size = SeBounce((t - 1.1f) / 0.35f); LivePut(prey, 1130f - ChX, 470f - ChY); LiveTurn(prey, 2.9f * Mathf.Sin(now * 1.6f)); prey.localScale = Vector3.one * (1.05f * size); LiveTurn(wave, 180f + 13.8f * Mathf.Sin(now * 5.2f)); wave.localScale = Vector3.one * (1.15f * size);
            }
        }

        // ================================================================== les chaises suivent la table, au combat

        /// <summary>Au combat, la tache d'encre s'ouvre (0,9 s) et les anges se retournent un à un : la première chaise attend qu'on y voie. Puis une toutes les 0,2 s.</summary>
        private const float ChairsAfter = 1.6f, ChairGap = 0.12f;
        /// <summary>Pour l'essai : l'instant où la première chaise touche, et le lot en cours.</summary>
        public float DebugChairsAt = -10f;

        /// <summary>
        /// Une chaise par ange, au début du combat (ArcanaCombat.ChairsFall). Quand l'écran s'ouvre, elles sont déjà tombées pour les règles : chaque ange montre
        /// d'abord toute sa vie, qui descend à l'impact, et une bande de papier dit d'où elles viennent. Rend l'instant du premier impact.
        /// </summary>
        private float ChairsCome(IReadOnlyList<Deck.Authority.EventLine> lines, string text, float now)
        {
            float hit = now + ChairsAfter; DebugChairsAt = hit;
            foreach (Deck.Authority.EventLine l in lines)
            {
                if (l.hit != "chaise" || !_unitsById.TryGetValue(l.targetId, out UnitW uw) || uw.deferredHp >= 0) continue;
                uw.deferredHp = uw.shownHp; uw.shownHp = Mathf.Min(uw.maxHp, uw.shownHp + l.amount); uw.shown = uw.target = uw.trailShown = uw.shownHp / (float)uw.maxHp; uw.hpT.text = uw.shownHp + " / " + uw.maxHp;
            }
            At(hit - 0.5f, () => { _trapPhaseKey = _phaseKeyNow; PaperStrip(text, TrapY, false, 5.5f, null, ref _trapRt); });
            ResetHeroHits(hit); return hit;
        }
    }
}
