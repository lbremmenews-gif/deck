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
    /// Les mini-jeux du lot 12 : La Chaîne Fantôme. Une vieille télé qui ne passe plus que de la neige. La patte du joueur suit sa souris sur la vitre, et la neige
    /// se calme en rond autour d'elle : c'est la même image qui, là, ne saute plus. Le fantôme est un morceau de cette image qui se promène : arrêté, on ne le voit
    /// plus. Clic gauche : poser la patte. Clic droit : crier « Ici ! ».
    /// Les mesures sont celles de Docs/maquette-vfx/minijeux12.js (les images) et minijeuxfilm12.js (l'aperçu en film).
    /// </summary>
    public sealed partial class CombatScreen
    {
        // ================================================================== LA CHAÎNE FANTÔME

        private const float ChX = F.LiveChaine.Left, ChY = F.LiveChaine.Top, ChW = F.LiveChaine.W, ChH = F.LiveChaine.H, ChPaw = 0.6f;   // la vitre ; la taille des pattes
        private const float ChSheetW = 200f, ChSheetH = 236f, ChMidX = 100f, ChMidY = 114f;                                               // un drap (ou une chaise dans la neige), et son milieu
        private static readonly Color ChHot = UiKit.Hex(0xf0624a), ChVeil = new Color(0.047f, 0.063f, 0.133f, 0.3f), ChPink = UiKit.Hex(0xf0b7a8), ChGold = UiKit.Hex(0xf6d98b), ChOff = UiKit.Hex(0x4a4256);
        private static readonly float[] ChButtonX = { 1497f, 1593f }, ChButtonY = { 462f, 534f, 606f };
        // les chaises s'empilent toutes seules sur la table : où, et tournées de combien (en degrés)
        private static readonly Vector2[] ChPile = { new Vector2(104f, 0f), new Vector2(92f, 174f), new Vector2(120f, 6f), new Vector2(82f, 83f), new Vector2(112f, 189f), new Vector2(94f, -9f), new Vector2(126f, 97f), new Vector2(98f, 3f), new Vector2(112f, 178f), new Vector2(90f, 11f), new Vector2(108f, 86f), new Vector2(96f, 0f) };
        private static float ChStack(int i) => 672f - 62f * i;
        // ce que passe chaque chaîne libérée
        private static readonly string[] ChLegend = { "Météo : il neige partout, même dans la télé.", "C'est prêt : la soupe vous regarde.", "Quatre chaises en bois, dont une possédée.", "La course d'escargots, en direct, troisième jour.", "Avis de recherche : on ne sait plus qui.", "Fin des programmes." };

        /// <summary>Un morceau de neige qui a la forme d'un fantôme (ou d'une chaise), et le voile blanc qui le trahit quand il bouge.</summary>
        private sealed class ChGhost { public RectTransform at; public Image shape, tint; public RawImage snow; public int id = -1, kind = -1; }

        /// <summary>Le rond où la neige s'est calmée. origin : le coin de la vitre, vu de dedans.</summary>
        private sealed class ChCalm { public Image disc; public RectTransform origin; public ChGhost[] ghost; }

        /// <summary>Le salon : le panneau de la télé, la pile de chaises (x : quand elle arrive ; y, z : d'où elle sort, si elle sort de la télé), la poupée.</summary>
        private sealed class ChRoom { public Image knob; public Image[] glow, button, chair, pupil; public TextMeshProUGUI[] number; public RectTransform doll; public float turn, near, lookX, lookY; public readonly List<Vector3> pile = new List<Vector3>(); }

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

        private ChCalm ChMakeCalm(RectTransform glass, int ghosts)
        {
            var c = new ChCalm { disc = ToyPiece(glass, "mini_chaine_calme", 0, 0, 256, 256), ghost = new ChGhost[ghosts] }; if (c.disc == null) return c; c.disc.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            c.origin = CuPoint("Coin", c.disc.transform); ChSnow(c.origin);
            for (int i = 0; i < ghosts; i++)
            {
                var g = new ChGhost { at = CuPoint("Forme", c.origin) }; g.shape = ToyPiece(g.at, "mini_chaine_forme_0", 0, 0, ChSheetW, ChSheetH); if (g.shape != null) { g.shape.gameObject.AddComponent<Mask>().showMaskGraphic = false; g.snow = ChSnow(g.shape.rectTransform); PlaceTL(g.snow.rectTransform, 0, 0, ChSheetW, ChSheetH); }
                g.tint = ToyPiece(g.at, "mini_chaine_forme_0", 0, 0, ChSheetW, ChSheetH); g.at.gameObject.SetActive(false); c.ghost[i] = g;
            }
            return c;
        }

        /// <summary>Le rond suit la patte ; la neige qu'il montre, elle, ne bouge pas.</summary>
        private static void ChPutCalm(ChCalm c, bool on, float x, float y)
        {
            if (c.disc == null) return; if (c.disc.gameObject.activeSelf != on) c.disc.gameObject.SetActive(on); if (!on) return; LivePut(c.disc, x - ChX, y - ChY); LivePut(c.origin, 128f - (x - ChX), 128f - (y - ChY));
        }

        /// <summary>stir : 0 arrêté, 1 à toute allure. Son haut tombe toujours sur les rangées de cinq de la neige : arrêté, rien ne le trahit.</summary>
        private void ChFloat(ChGhost g, bool on, int id = 0, int kind = 0, float x = 0f, float y = 0f, float stir = 0f)
        {
            if (g == null) return; if (g.at.gameObject.activeSelf != on) g.at.gameObject.SetActive(on); if (!on) return;
            if (g.id != id || g.kind != kind) { g.id = id; g.kind = kind; SeSwap(g.shape, "mini_chaine_forme_" + kind); SeSwap(g.tint, "mini_chaine_forme_" + kind); if (g.snow != null) g.snow.uvRect = new Rect(id * 211 % 880 / ChW, 1f - (id * 47 % 90 * 5f + ChSheetH) / ChH, ChSheetW / ChW, ChSheetH / ChH); }
            LivePut(g.at, x - ChMidX - ChX, Mathf.Round((y - ChMidY - ChY) / 5f) * 5f); LiveShow(g.tint, 0.17f * stir);
        }

        private ChRoom ChMakeRoom(RectTransform parent)
        {
            var r = new ChRoom(); ToyPiece(parent, "mini_chaine_cadre", 255, 100, 1180, 780); r.knob = ToyPiece(parent, "mini_chaine_molette", 1470, 255, 150, 150);
            Vector2 At(int i) => new Vector2(ChButtonX[i % 2], ChButtonY[i / 2]);
            r.glow = Enumerable.Range(0, 6).Select(i => ToyPiece(parent, "mini_lueur", At(i).x - 85f, At(i).y - 75f, 170, 150)).ToArray(); foreach (Image g in r.glow) LiveShow(g, 0f);
            r.button = Enumerable.Range(0, 6).Select(i => ToyPiece(parent, "mini_chaine_bouton_0", At(i).x - 48f, At(i).y - 36f, 96, 72)).ToArray(); r.number = r.button.Select((b, i) => FairTxt(b != null ? b.transform : parent, (i + 1).ToString(), 8, 6, 80, 58, 32, UiKit.Ink)).ToArray();
            r.chair = Enumerable.Range(0, 14).Select(i => ToyPiece(parent, "mini_chaine_chaise", 0, 0, 200, 280)).ToArray(); foreach (Image c in r.chair) CuShow(c, false);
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

        /// <summary>La pile : une chaise de plus à chaque chaîne libérée, et chaque chaise tombée de la télé vole jusqu'à elle.</summary>
        private void ChStackUp(ChRoom r, float now)
        {
            for (int i = 0; i < r.chair.Length; i++)
            {
                if (i >= r.pile.Count || now < r.pile[i].x) { CuShow(r.chair[i], false); continue; }
                Vector3 q = r.pile[i]; Vector2 p = ChPile[i % ChPile.Length]; float y = ChStack(i), t = now - q.x; bool flies = q.y >= 0f;
                if (flies && t < 0.75f) { float u = t / 0.75f, e = EtSmooth(u); ChSeat(r.chair[i], Mathf.Lerp(q.y, p.x, e), Mathf.Lerp(q.z, y, e) - 230f * Mathf.Sin(u * Mathf.PI), p.y + 401f * (1f - e), Mathf.Lerp(0.7f, 0.5f, e)); continue; }
                float v = flies ? t - 0.75f : t; ChSeat(r.chair[i], p.x, y, p.y + (v < 3f ? 9.2f * Mathf.Exp(-3.4f * v) * Mathf.Sin(21f * v) : 0f), 0.5f * (flies ? 1f : SeBounce(v / 0.2f)));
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

        /// <summary>À la consigne, six secondes de partie : une patte cherche, quelque chose bouge, « Ici ! », les autres arrivent, et on le tire de la télé.</summary>
        private void ChTeaser(RectTransform world, F.FlowView f)
        {
            List<string> heroes = f.seats.OrderBy(s => s.player).Select(s => Deck.Authority.ArcanaAuthority.ToArcana(s.classId)).Take(3).ToList(); while (heroes.Count < 3) heroes.Add("hibou");
            RectTransform glass = ChGlass(world, out RawImage boil, out _); ChCalm calm = ChMakeCalm(glass, 1); ChRoom room = ChMakeRoom(world); room.pile.Add(new Vector3(-9f, -1f, 0f)); room.lookX = -0.98f; room.lookY = -0.1f;
            Image ring = ToyPiece(world, "mini_chaine_anneau", 0, 0, 280, 280), wave = ToyPiece(world, "mini_chaine_anneau", 0, 0, 280, 280), shine = ToyPiece(world, "mini_lueur", 0, 0, 460, 460), sheet = ToyPiece(world, "mini_chaine_drap_0", 0, 0, ChSheetW, ChSheetH); if (wave != null) wave.color = BoTint(heroes[1]);
            RectTransform cry = CuPoint("Cri", world); Image box = FairBox(cry, -110, -36, 220, 72, UiKit.Cream, "Bulle"); UiKit.InkOutline(box.gameObject, 6f); LiveFit(FairTxt(box.transform, "ICI !", 10, 0, 200, 72, 46, UiKit.Ink), 16f, true);
            RectTransform[] paw = { ChMakePaw(world, heroes[0]), ChMakePaw(world, heroes[2]), ChMakePaw(world, heroes[1]) }; Vector4[] way = { new Vector4(360f, 800f, -66f, 40f), new Vector4(1080f, 760f, 62f, 46f) };
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return; float t = Mathf.Repeat(now, 6f), dt = Mathf.Min(0.1f, Time.unscaledDeltaTime), gx = 760f + 90f * Mathf.Sin(t * 1.5f), gy = 430f + 60f * Mathf.Sin(t * 2.3f), k = EtSmooth((t - 1.2f) / 0.5f); bool out_ = t > 4.1f;
                float x = t < 1.2f ? Mathf.Lerp(400f, 700f, EtSmooth(t / 1.2f)) : Mathf.Lerp(700f, gx, k), y = t < 1.2f ? Mathf.Lerp(640f, 470f, EtSmooth(t / 1.2f)) : Mathf.Lerp(470f, gy, k);
                ChBoil(boil, now); ChPutCalm(calm, !out_, x, y); ChFloat(calm.ghost[0], !out_, 3, 0, gx, gy, 1.9f); ChPanel(room, now, dt, t > 4.4f ? 1 : 0, 6, -9f); ChStackUp(room, now); ChWatch(room, now, dt, 0, -0.98f, -0.1f);
                CuShow(ring, !out_); if (ring != null) LivePut(ring, x, y); float u = (t - 2f) / 0.9f; LiveShow(wave, u > 0f && u < 1f ? 1f - u : 0f); if (wave != null) { LivePut(wave, x, y); wave.transform.localScale = Vector3.one * (0.3f + 1.1f * Mathf.Clamp01(u)); }
                bool says = t > 2f && t < 3.4f; if (cry.gameObject.activeSelf != says) cry.gameObject.SetActive(says); LivePut(cry, x - 20f, y - 190f); cry.localScale = Vector3.one * SeBounce((t - 2f) / 0.2f);
                float gone = Mathf.Clamp01((t - 4.9f) / 0.6f); LiveShow(shine, out_ ? 0.7f * (1f - gone) : 0f); if (shine != null) LivePut(shine, gx, gy); LiveShow(sheet, out_ ? 1f - gone : 0f); if (sheet != null) { LivePut(sheet, gx + 4f * Mathf.Sin(now * 50f), gy - 60f * gone); LiveTurn(sheet, 2.9f * Mathf.Sin(now * 41f)); sheet.transform.localScale = Vector3.one * (0.9f + 0.5f * SeBounce((t - 4.1f) / 0.18f)); }
                float b = Mathf.Clamp01((t - 2.5f) / 0.9f), e = EtSmooth(b); for (int i = 0; i < 2; i++) { if (paw[i].gameObject.activeSelf != b > 0f) paw[i].gameObject.SetActive(b > 0f); LivePut(paw[i], Mathf.Lerp(way[i].x, gx + way[i].z, e), Mathf.Lerp(way[i].y, gy + way[i].w, e)); } LivePut(paw[2], x, y);
            });
        }

        private void ChBuild(RectTransform world, RectTransform top, F.FlowView f)
        {
            List<F.SeatV> seats = f.seats.OrderBy(s => s.player).ToList(); int all = seats.Count, mine = Mathf.Clamp(_v != null ? _v.playerId : 0, 0, all - 1); const int Things = 3;
            List<string> hero = seats.Select(s => Deck.Authority.ArcanaAuthority.ToArcana(s.classId)).ToList(); int[] order = Enumerable.Range(1, all).Select(q => (mine + q) % all).ToArray();   // moi par-dessus les autres

            // ---- du fond vers le devant : le salon vidé (pour la fin), la vitre et tout ce qui se passe derrière elle
            RectTransform stage = CuStage(world); RawImage empty = LiveDecor(stage, "mini_chaine_vide", StageW, StageH, LiveNight); LiveShow(empty, 0f); RectTransform glass = ChGlass(stage, out RawImage boil, out Image veil); ChCalm calm = ChMakeCalm(glass, Things);
            Image[] outline = Enumerable.Range(0, Things).Select(i => ToyPiece(glass, "mini_chaine_contour_0", 0, 0, ChSheetW, ChSheetH, 0f, 0f)).ToArray(); foreach (Image o in outline) CuShow(o, false);
            var ring = new Image[all]; foreach (int s in order) { ring[s] = ToyPiece(glass, "mini_chaine_anneau", 0, 0, 280, 280); if (ring[s] != null) ring[s].color = s == mine ? Color.white : BoTint(hero[s]); CuShow(ring[s], false); }
            Image dark = FairBox(glass, 0, 0, ChW, ChH, UiKit.Hex(0x0b0e18), "Noir"); CuShow(dark, false); RawImage[] show = Enumerable.Range(0, 6).Select(i => LiveDecor(glass, "mini_chaine_image_" + i, ChW, ChH, UiKit.Muted)).ToArray(); foreach (RawImage s in show) LiveShow(s, 0f);
            Image strip = FairBox(glass, 0, 742f - ChY, ChW, 66, new Color(0.05f, 0.04f, 0.07f, 0.82f), "Sous-titre"); TextMeshProUGUI legend = LiveFit(FairTxt(strip.transform, "", 90, 1, ChW - 180f, 64, 38, UiKit.Cream), 18f, true); strip.gameObject.SetActive(false);
            Image reach = ToyPiece(glass, "mini_chaine_main", 0, 0, 420, 520); CuShow(reach, false); Image white = FairBox(glass, 0, 0, ChW, 8, Color.white, "Trait"); CuShow(white, false); Image halo = ToyPiece(glass, "mini_lueur", 470, 270, 160, 160), dot = ToyPiece(glass, "consigne_rond", 541, 341, 18, 18); LiveShow(halo, 0f); LiveShow(dot, 0f);
            RectTransform kept = CuPoint("Retenus", glass), prey = ChMakeDoll(kept, out Image[] stare), wave = CuPoint("Main", kept, 560f - ChX, 760f - ChY); ChLook(stare, 0f, 0.4f); ToyPiece(wave, "mini_chaine_main", -210, 0, 420, 520); kept.gameObject.SetActive(false);
            ChRoom room = ChMakeRoom(stage);

            // ---- sur la vitre : les traces, les cris, le fantôme qu'on tient, les pattes ; puis ce qui sort de la télé
            Image[] print = Enumerable.Range(0, 16).Select(i => ToyPiece(stage, "mini_chaine_trace", 0, 0, 100, 100)).ToArray(); foreach (Image p in print) CuShow(p, false);
            const int Calls = 6; Image[] ripple = Enumerable.Range(0, 2 * Calls).Select(i => ToyPiece(stage, "mini_chaine_anneau", 0, 0, 280, 280)).ToArray(), crier = Enumerable.Range(0, Calls).Select(i => ToyPiece(stage, "lien_rond_rat", 0, 0, 78, 78)).ToArray(); foreach (Image i in ripple.Concat(crier)) CuShow(i, false);
            RectTransform held = CuPoint("Tenu", stage); LiveShow(ToyPiece(held, "mini_lueur", -210, -210, 420, 420), 0.7f); Image sheet = ToyPiece(held, "mini_chaine_drap_0", -100, -118, ChSheetW, ChSheetH); int slots = Mathf.Max(1, all - 1); var slot = new Image[slots]; var mark = new Image[slots];
            for (int i = 0; i < slots; i++) { float x = (i - (slots - 1) * 0.5f) * 62f; Image rim = ToyPiece(held, "consigne_rond", x - 30f, -182, 60, 60); if (rim != null) rim.color = UiKit.Ink; slot[i] = ToyPiece(held, "consigne_rond", x - 25f, -177, 50, 50); mark[i] = ToyPiece(held, "mini_chaine_trace", x - 19f, -171, 38, 38); } held.gameObject.SetActive(false);
            var paw = new RectTransform[all]; var spark = new Image[all]; foreach (int s in order) { paw[s] = ChMakePaw(stage, hero[s]); spark[s] = ToyPiece(stage, "mini_chaine_jus_0", 0, 0, 240, 240); CuShow(spark[s], false); paw[s].gameObject.SetActive(false); }
            Image laugh = ToyPiece(stage, "mini_chaine_drap_1", 0, 0, ChSheetW, ChSheetH), won = ToyPiece(stage, "mini_chaine_drap_0", 0, 0, ChSheetW, ChSheetH), runner = ToyPiece(stage, "mini_chaine_fuyard_0", 0, 0, 200, 204); LiveShow(laugh, 0f); CuShow(won, false); CuShow(runner, false);

            // ---- autour : l'heure, sur l'horloge de la télé ; un conseil ; un mot, petit, à côté de ce qu'il raconte
            LiveTimer(top, 1545, 179); Image hint = FairBox(top, 430, 914, 830, 54, UiKit.Cream, "Conseil"); UiKit.InkOutline(hint.gameObject, 5f); TextMeshProUGUI said = LiveFit(FairTxt(hint.transform, "", 16, 1, 798, 52, 28, UiKit.Ink), 13f, true); hint.gameObject.SetActive(false);
            RectTransform word = CuPoint("Ruban", top); CanvasGroup wordVeil = word.gameObject.AddComponent<CanvasGroup>(); wordVeil.blocksRaycasts = false; Image cloth = ToyPiece(word, "ruban_titre", -290, -40, 580, 80); TextMeshProUGUI told = LiveFit(FairTxt(word, "", -225, -39, 450, 76, 34, UiKit.Cream), 13f, true); word.gameObject.SetActive(false);

            float[] ax = Enumerable.Repeat(845f, all).ToArray(), ay = Enumerable.Repeat(560f, all).ToArray(), shock = new float[all], shockAt = Enumerable.Repeat(-9f, all).ToArray(), pressAt = Enumerable.Repeat(-9f, all).ToArray(); var stirs = new Dictionary<int, float>(); var heard = new Dictionary<int, float>();
            float caughtAt = -9f, fledAt = -9f, wordAt = -9f, breathAt = -9f, heldAt = -9f, overAt = -1f, side = 1f; Vector2 caught = Vector2.zero, fled = Vector2.zero; int touched = 0; bool first = true, reached = false;
            void Hint(string text, Color paper) { bool on = text != null; if (hint.gameObject.activeSelf != on) hint.gameObject.SetActive(on); if (!on) return; LiveText(said, text); hint.color = paper; }
            void Word(float x, float y, string text, Color c) { wordAt = Now; LivePut(word, Mathf.Clamp(x, ChX + 290f, ChX + ChW - 290f), y < 470f ? y + 158f : y - 162f); LiveText(told, text); told.color = c.g > 0.5f ? UiKit.Ink : UiKit.Cream; if (cloth != null) cloth.color = c; }
            _mapAnim.Add((now, st) =>
            {
                if (_lv == null || world == null) return; F.ChaineV m = _lv.chaine, o = _lvOld != null && _lvOld.chaine.px.Count == _lv.chaine.px.Count ? _lvOld.chaine : m; if (m.px.Count < all || m.shocks.Count < all) return; float dt = Mathf.Min(0.1f, Time.unscaledDeltaTime);
                if (first) { first = false; int here = 1 + (m.freed >= m.goal ? m.caught - 1 : m.caught) + m.popped; while (room.pile.Count < here) room.pile.Add(new Vector3(-9f, -1f, 0f)); room.turn = 60f * m.freed; room.near = m.freed; }

                // ---- ce que l'hôte annonce : on en tient un, il s'est sauvé, une chaise est tombée, quelqu'un a pris le jus
                if (LiveNew(0, m.caught))
                {
                    caughtAt = now; caught = new Vector2(m.cx, m.cy); side = m.cx < 845f ? -1f : 1f; LiveShake(9f); Sfx.Play("mini_chaine_pop", 1f); Sfx.Play("mini_chaine_clac", 0.8f, 1f, 0.1f); Sfx.Play("mini_chaine_bouton", 0.8f, 1f, 0.72f);
                    if (!_lv.over) { Sfx.Play("mini_chaine_image_" + Mathf.Clamp(m.freed - 1, 0, 5), 0.75f, 1f, 0.18f); Sfx.Play("mini_chaine_pieds", 0.6f, 1f, 0.5f); Sfx.Play("mini_chaine_chaise", 0.6f, 1f, 1.1f); room.pile.Add(new Vector3(now + 1.1f, -1f, 0f)); }
                }
                if (LiveNew(1, m.fled)) { fledAt = now; fled = new Vector2(m.cx, m.cy); Sfx.Play("mini_chaine_rire", 0.9f); Word(m.cx, m.cy, m.need > 1 && touched >= m.need - 1 ? "IL MANQUAIT UNE PATTE !" : Caps(seats[Mathf.Clamp(m.first, 0, all - 1)].name) + ", TROP TÔT !", ChHot); }
                if (LiveNew(2, m.popped)) { room.pile.Add(new Vector3(now, m.hx, m.hy)); LiveShake(12f); Sfx.Play("mini_chaine_chaise_sort", 1f); Sfx.Play("mini_chaine_chaise", 0.8f, 1f, 0.75f); Word(m.hx, m.hy, "CE N'ÉTAIT QU'UNE CHAISE !", UiKit.Ochre); }
                for (int s = 0; s < all; s++) { if (m.shocks[s] > 0f && shock[s] <= 0f) { shockAt[s] = now; Sfx.Play("mini_chaine_jus", s == mine ? 0.9f : 0.5f); if (s == mine) LiveShake(14f); } shock[s] = m.shocks[s]; }
                if (m.held != 0) touched = m.hands.Count;
                foreach (F.ChaineTapV q in m.taps) if (!heard.ContainsKey(q.serial)) { heard[q.serial] = now; if (q.seat != mine && q.seat >= 0 && q.seat < all) pressAt[q.seat] = now; if (q.on == 1) Sfx.Play("mini_chaine_touche", 0.8f, 1f + 0.12f * m.hands.Count); else if (q.seat != mine) Sfx.Play("mini_chaine_patte", 0.35f); }
                foreach (F.ChaineCallV q in m.calls) if (!heard.ContainsKey(q.serial)) { heard[q.serial] = now; Sfx.Play("mini_chaine_ici", q.seat == mine ? 0.5f : 0.8f); }
                if (_lv.over) { if (overAt < 0f) { overAt = now; Close(); } Ending(now, dt, now - overAt); return; }

                // ---- mes gestes : ma patte suit ma souris tout de suite ; un clic, elle se pose ; un clic droit, je crie
                bool play = _liveT >= 0f, shows = m.show > 0f, numb = m.shocks[mine] > 0f, moves = false; float glide = 1f - Mathf.Exp(-22f * dt);
                for (int s = 0; s < all; s++) { if (s == mine) { ax[s] = _fairMx; ay[s] = _fairMy; continue; } ax[s] = Mathf.Lerp(ax[s], Mathf.Lerp(o.px[s], m.px[s], _lvK), glide); ay[s] = Mathf.Lerp(ay[s], Mathf.Lerp(o.py[s], m.py[s], _lvK), glide); }
                if (play && !numb && _fairClick) { _liveAct = F.LiveChaine.Press; pressAt[mine] = now; Sfx.Play("mini_chaine_patte", 0.6f); }
                if (play && !numb && _liveRight) _liveAct = F.LiveChaine.Call;

                // ---- derrière la vitre : la neige saute partout, sauf dans mon rond ; ce qui flotte tout près de ma patte
                ChBoil(boil, now); ChPutCalm(calm, play && !shows && !numb, ax[mine], ay[mine]); float span = Mathf.Max(0.02f, _lvOld != null ? _lv.t - _lvOld.t : LiveViewEvery);
                for (int i = 0; i < Things; i++)
                {
                    F.ChaineThingV t = play && !shows && i < m.things.Count ? m.things[i] : null; if (t == null) { ChFloat(calm.ghost[i], false); CuShow(outline[i], false); continue; }
                    F.ChaineThingV b = o.things.FirstOrDefault(q => q.id == t.id) ?? t; float d = Mathf.Sqrt((t.x - b.x) * (t.x - b.x) + (t.y - b.y) * (t.y - b.y)) / span, x = Mathf.Lerp(b.x, t.x, _lvK), y = Mathf.Lerp(b.y, t.y, _lvK), dx = x - ax[mine], dy = y - ay[mine];
                    stirs.TryGetValue(t.id, out float stir); stirs[t.id] = stir = Mathf.Lerp(stir, Mathf.Clamp01(d / 190f), 1f - Mathf.Exp(-10.7f * dt)); if (d > 60f && dx * dx + dy * dy < (F.LiveChaine.Calm + 30f) * (F.LiveChaine.Calm + 30f)) moves = true;
                    ChFloat(calm.ghost[i], true, t.id, t.kind, x, y, stir); CuShow(outline[i], m.bare); if (m.bare && outline[i] != null) { SeSwap(outline[i], "mini_chaine_contour_" + t.kind); LivePut(outline[i], x - ChMidX - ChX, y - ChMidY - ChY); }
                }
                if (moves && !numb && now - breathAt > 1.1f) { breathAt = now; Sfx.Play("mini_chaine_souffle", 0.55f, 0.9f + 0.2f * Mathf.Abs(Mathf.Sin(now * 3f))); }
                foreach (int s in order) { bool on = play && !shows && m.shocks[s] <= 0f; LiveShow(ring[s], on ? s == mine ? 1f : 0.5f : 0f); if (on && ring[s] != null) LivePut(ring[s], ax[s] - ChX, ay[s] - ChY); }
                float seen = 1f - (o.show > m.show ? Mathf.Lerp(o.show, m.show, _lvK) : m.show), clear = shows ? Mathf.Clamp01(seen / 0.09f) * Mathf.Clamp01((1f - seen) / 0.1f) : 0f; int channel = Mathf.Clamp(m.freed - 1, 0, 5); for (int i = 0; i < 6; i++) LiveShow(show[i], i == channel ? clear : 0f); bool caption = clear > 0.95f; if (strip.gameObject.activeSelf != caption) strip.gameObject.SetActive(caption); if (caption) LiveText(legend, ChLegend[channel]);

                // ---- le décompte : une main sort de la télé, tâte la pièce, et rentre
                CuShow(reach, !play); if (!play && reach != null) { float t = _liveT + 3f, u = t < 2.4f ? EtSmooth(t / 1.1f) : 1f - EtSmooth((t - 2.4f) / 0.35f); if (t > 0f && !reached) { reached = true; Sfx.Play("mini_chaine_main", 0.9f); } LivePut(reach, 600f + 16f * Mathf.Sin(now * 2.1f) - ChX, 250f + 240f * u - ChY); LiveTurn(reach, 5.7f * Mathf.Sin(now * 1.7f)); reach.transform.localScale = Vector3.one * (0.35f + u); LiveShow(reach, Mathf.Clamp01(3f * u)); }
                ChPanel(room, now, dt, m.freed, m.goal, caughtAt); ChStackUp(room, now); ChWatch(room, now, dt, m.freed, shows || !play ? 0f : m.lookX, shows || !play ? 0f : m.lookY);

                // ---- sur la vitre : les traces de pattes, les « Ici ! », le fantôme que quelqu'un touche, et que tout le monde voit alors
                for (int i = 0; i < print.Length; i++) { F.ChaineTapV q = play && i < m.taps.Count ? m.taps[m.taps.Count - 1 - i] : null; if (q == null || q.seat < 0 || q.seat >= all) { CuShow(print[i], false); continue; } float t = now - heard[q.serial]; if (print[i] == null) continue; print[i].color = BoTint(hero[q.seat]); LiveShow(print[i], 0.9f * Mathf.Clamp01(1f - t)); LivePut(print[i], q.x, q.y); print[i].transform.localScale = Vector3.one * (1f + 0.25f * Mathf.Max(0f, 1f - t / 0.12f)); }
                for (int i = 0; i < Calls; i++)
                {
                    F.ChaineCallV q = play && i < m.calls.Count ? m.calls[m.calls.Count - 1 - i] : null; if (q == null || q.seat < 0 || q.seat >= all) { CuShow(ripple[2 * i], false); CuShow(ripple[2 * i + 1], false); CuShow(crier[i], false); continue; } float t = now - heard[q.serial];
                    for (int j = 0; j < 2; j++) { Image r = ripple[2 * i + j]; if (r == null) continue; float u = (t - 0.28f * j) / 0.9f; r.color = BoTint(hero[q.seat]); LiveShow(r, u > 0f && u < 1f ? 1f - u : 0f); LivePut(r, q.x, q.y); r.transform.localScale = Vector3.one * (0.3f + 1.1f * EtSmooth(u)); }
                    if (crier[i] != null) { SeSwap(crier[i], "lien_rond_" + hero[q.seat]); LiveShow(crier[i], q.seat != mine && t < 2f ? Mathf.Clamp01((2f - t) / 0.3f) : 0f); LivePut(crier[i], q.x, q.y - 118f); crier[i].transform.localScale = Vector3.one * SeBounce(t / 0.2f); }
                }
                bool grabbed = m.held != 0; if (held.gameObject.activeSelf != grabbed) { held.gameObject.SetActive(grabbed); if (grabbed) heldAt = now; }
                if (grabbed) { LivePut(held, m.gx, m.gy); if (sheet != null) { LivePut(sheet, 5f * Mathf.Sin(now * 60f), 0f); LiveTurn(sheet, 2.9f * Mathf.Sin(now * 47f)); sheet.transform.localScale = Vector3.one * (0.85f + 0.2f * SeBounce((now - heldAt) / 0.12f)); } for (int i = 0; i < slots; i++) { bool on = i < m.hands.Count && m.hands[i] >= 0 && m.hands[i] < all; if (slot[i] != null) slot[i].color = on ? BoTint(hero[m.hands[i]]) : ChOff; LiveShow(mark[i], on ? 1f : 0.25f); } }
                for (int s = 0; s < all; s++)
                {
                    if (paw[s].gameObject.activeSelf != play) paw[s].gameObject.SetActive(play); bool jolt = play && m.shocks[s] > 0f; float x = ax[s] + (jolt ? 5f * Mathf.Sin(now * 70f + s) : 0f); LivePut(paw[s], x, ay[s]); paw[s].localScale = Vector3.one * (ChPaw * (s == mine ? 1f : 0.92f) * (1f - 0.12f * Mathf.Exp(-(now - pressAt[s]) / 0.07f)));
                    if (spark[s] == null) continue; LiveShow(spark[s], jolt ? Mathf.Clamp01(4f * m.shocks[s]) : 0f); if (!jolt) continue; SeSwap(spark[s], Mathf.FloorToInt(now * 14f) % 2 == 0 ? "mini_chaine_jus_0" : "mini_chaine_jus_1"); LivePut(spark[s], ax[s], ay[s]); spark[s].transform.localScale = Vector3.one * (0.72f + 0.25f * Mathf.Clamp01(1f - (now - shockAt[s]) / 0.3f));
                }

                // ---- il se sauve en riant ; ou bien son drap file jusqu'au bouton, et l'ange, tout nu, se sauve sur le tapis
                float tf = now - fledAt; LiveShow(laugh, tf < 0.6f ? Mathf.Clamp01((0.6f - tf) / 0.35f) : 0f); if (tf < 0.6f && laugh != null) { LivePut(laugh, fled.x + 10f * Mathf.Sin(now * 40f), fled.y - 60f * tf); LiveTurn(laugh, 6.9f * Mathf.Sin(now * 33f)); laugh.transform.localScale = Vector3.one * (1.05f + 0.5f * tf); }
                float tp = now - caughtAt; Vector2 lamp = new Vector2(ChButtonX[channel % 2], ChButtonY[channel / 2]); CuShow(won, tp < 0.8f); if (tp < 0.8f && won != null) { float u = Mathf.Clamp01((tp - 0.16f) / 0.6f), e = u * u; LivePut(won, Mathf.Lerp(caught.x, lamp.x, e), Mathf.Lerp(caught.y, lamp.y, e) - 170f * Mathf.Sin(u * Mathf.PI)); LiveTurn(won, side * 360f * e); won.transform.localScale = Vector3.one * (tp < 0.16f ? 1.05f + 0.45f * SeBounce(tp / 0.16f) : Mathf.Lerp(1.5f, 0.16f, e)); }
                bool flees = tp > 0.3f && tp < 1.9f; CuShow(runner, flees); if (flees && runner != null) { float u = (tp - 0.3f) / 1.6f, z = 0.8f * SeBounce((tp - 0.3f) / 0.15f); SeSwap(runner, Mathf.FloorToInt(now * 9f) % 2 == 0 ? "mini_chaine_fuyard_0" : "mini_chaine_fuyard_1"); LivePut(runner, caught.x + side * 1500f * u * u, 896f - 14f * Mathf.Abs(Mathf.Sin(now * 14f))); LiveTurn(runner, 3.4f * side); runner.transform.localScale = new Vector3(z * side, z, 1f); }

                // ---- autour
                if (!play || shows || tp < 1.9f) Hint(null, UiKit.Cream);
                else if (numb) Hint("Tu as pris le jus : ta patte ne calme plus la neige.", ChPink);
                else if (moves && !m.bare) Hint(m.freed == 2 || m.freed == 3 || m.freed == 5 ? "Ça bouge ! Un fantôme, ou une chaise ? Regarde bien." : "Il est là ! Clic droit pour crier « Ici ! », et suis-le.", ChGold);
                else Hint("Chaîne " + Mathf.Min(m.goal, m.freed + 1) + " sur " + m.goal + (m.freed >= 4 ? " : ils sont deux. Choisissez le même !" : " : il faut " + m.need + " pattes dessus, ensemble."), UiKit.Cream);
                Speak(now);
            });

            void Speak(float now) { float t = now - wordAt; bool on = t < 1.5f; if (word.gameObject.activeSelf != on) word.gameObject.SetActive(on); if (!on) return; wordVeil.alpha = Mathf.Clamp01((1.5f - t) / 0.25f); word.localScale = Vector3.one * SeBounce(t / 0.18f); }

            // la partie est finie : on range tout ce qui était sur la vitre
            void Close()
            {
                Hint(null, UiKit.Cream); word.gameObject.SetActive(false); held.gameObject.SetActive(false); strip.gameObject.SetActive(false); ChPutCalm(calm, false, 0f, 0f); foreach (RectTransform p in paw) p.gameObject.SetActive(false);
                foreach (Image i in outline.Concat(ring).Concat(print).Concat(ripple).Concat(crier).Concat(spark).Concat(new[] { laugh, won, runner, reach })) CuShow(i, false); foreach (RawImage s in show) LiveShow(s, 0f);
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
                    for (int i = 0; i < Mathf.Min(7, room.pile.Count); i++)
                    {
                        float d = t - 1.5f - 0.34f * i; if (d < 0f) continue; Vector2 p = ChPile[i % ChPile.Length]; float v = d / 0.5f; if (v < 1f) { ChSeat(room.chair[i], Mathf.Lerp(p.x, 170f, v), Mathf.Lerp(ChStack(i), 606f, v * v) - 80f * Mathf.Sin(v * Mathf.PI), p.y * (1f - v), Mathf.Lerp(0.5f, 0.74f, v)); continue; }
                        float s = d - 0.5f, hop = Mathf.Sin(7.2f * s); ChSeat(room.chair[i], 170f + 235f * s, 606f - 62f * Mathf.Abs(hop), 9.2f * hop, 0.74f);
                    }
                    return;
                }
                ChBoil(boil, now);
                if (level == 1) { float beat = Mathf.Sin(now * 2.3f); LiveShow(show[2], (beat > -0.76f ? 0.86f : 0.35f) * Mathf.Clamp01(t / 0.3f)); LivePut(show[2], ChW * 0.5f, ChH * 0.5f + (beat < -0.7f ? 30f * Mathf.Sin(now * 40f) : 0f)); ChStackUp(room, now); ChWatch(room, now, dt, m.freed, -1f, 0f); return; }
                float gone = Mathf.Clamp01((t - 0.1f) / 1f), k = gone * gone; LiveShow(empty, EtSmooth(t / 0.35f)); for (int i = 0; i < room.chair.Length; i++) { bool on = gone < 1f && i < room.pile.Count; CuShow(room.chair[i], on); if (!on) continue; Vector2 p = ChPile[i % ChPile.Length]; ChSeat(room.chair[i], Mathf.Lerp(p.x, 845f, k), Mathf.Lerp(ChStack(i), 490f, k), p.y + 516f * k * (i % 2 == 0 ? -1f : 1f), Mathf.Lerp(0.5f, 0.05f, k)); }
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
