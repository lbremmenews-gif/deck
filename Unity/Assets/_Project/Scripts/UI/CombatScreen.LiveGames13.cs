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
    /// Les mini-jeux du lot 13 : Pas Très Brillant. Un tricycle pour toute la table, dans les couloirs d'un hôtel. Le couloir est en vraie perspective : ses murs et son
    /// sol sont dépliés par LiveCorridor, une feuille par image (LiveSheet) ; ce qui s'y tient est debout face à nous, coupé par les murs plus proches.
    /// Clic tenu : tirer sur ma poignée. Clic : pédaler, ou sonner. Clic droit, d'un côté de l'écran : crier de ne pas y aller.
    /// Les mesures sont celles de Docs/maquette-vfx/minijeux13.js (les images), tricycle3d.js (le couloir) et minijeuxfilm13.js (l'aperçu en film).
    /// </summary>
    public sealed partial class CombatScreen
    {
        // ================================================================== PAS TRÈS BRILLANT

        private const float TcY = 430f, TcBarX = 470f, TcBarW = 980f, TcBarY = 78f;   // l'horizon ; la course, en haut
        private const int TcRoll = F.LiveTricycle.Roll, TcBend = F.LiveTricycle.Bend, TcTable = F.LiveTricycle.Table, TcWall = F.LiveTricycle.Wall, TcStuck = F.LiveTricycle.Stuck;
        private static readonly Color TcDark = UiKit.Hex(0x1c1424), TcSoup = UiKit.Hex(0xd8402a), TcHot = UiKit.Hex(0xd9402c);
        private static readonly Rect TcFull = new Rect(0f, 0f, 1f, 1f);
        /// <summary>Le papier peint change un peu de couleur d'un couloir à l'autre.</summary>
        private static readonly Color32[] TcTint = { new Color32(255, 255, 255, 255), new Color32(0xdf, 0xec, 0xd2, 255), new Color32(0xff, 0xdc, 0xcf, 255), new Color32(0xd6, 0xe4, 0xf2, 255), new Color32(0xfb, 0xee, 0xc2, 255), new Color32(0xf6, 0xd0, 0xc6, 255) };
        // la pancarte : ma commande, et ce que fait ma souris
        private static readonly string[] TcWhat = { "TU AS LA GAUCHE", "TU AS LA DROITE", "TU AS LES PÉDALES", "TU AS LA LAMPE", "TU ES DERRIÈRE" };
        private static readonly string[] TcHow = { "Garde le clic : on tourne à gauche.", "Garde le clic : on tourne à droite.", "Clique vite : c'est toi le moteur.", "Tu vois les jumelles, pas les autres. Un clic sonne et réveille Salem.", "Tiens-toi bien, et crie ce que tu vois." };
        private static readonly Color[] TcInk = { UiKit.Hex(0x2f55a4), UiKit.Hex(0xc9452f), UiKit.Hex(0xa06a10), UiKit.Hex(0x4f7a48), UiKit.Hex(0x6b5a78) };
        /// <summary>Le chariot, le plateau et Salem qui dort : leur image, et leur taille en mètres.</summary>
        private static readonly string[] TcThing = { "chariot", "plateau", "salem_0" };
        private static readonly Vector2[] TcSize = { new Vector2(0.72f, 0.94f), new Vector2(0.6f, 0.414f), new Vector2(2.02f, 0.476f) };
        /// <summary>À quelle distance de la soupe chaque image du rétroviseur a été prise.</summary>
        private static readonly float[] TcFar = { 0.75f, 1.5f, 2.4f, 3.4f, 4.6f, 6f, 7.8f, 10f, 13f, 16.5f };

        /// <summary>Le couloir à l'écran. tilt : tout ce qui penche avec le tricycle ; stand : ce qui se tient debout, du plus loin au plus près ; door : l'ascenseur (la soupe, puis ses deux portes).</summary>
        private sealed class TcHall
        {
            public readonly LiveCorridor eye = new LiveCorridor(); public RectTransform tilt, mark; public LiveSheet ceiling, brass, back; public Image lamp; public TextMeshProUGUI word;
            public LiveSheet[] floor, wall, door, stand; public LiveMesh[] walls; public readonly List<TcStand> file = new List<TcStand>();
        }

        private struct TcStand { public string pic; public float x, z, up, w, h, light, alpha, turn, depth; }
        /// <summary>Une chose renversée, ou Salem qui bondit ; une tache de soupe sur l'écran.</summary>
        private struct TcFly { public int kind, way; public float x, s, at; }
        private struct TcDrop { public int kind; public float x, y, turn, size, at; }

        /// <summary>L'instant montré, entre les deux dernières images de l'hôte. v : le couloir et le moment où on en est.</summary>
        private struct TcNow { public F.TricycleV v; public float s, x, lean, speed, gap, done, soup, p; }

        /// <summary>Ce que l'écran garde d'un instant à l'autre : d'où on vient, le guidon qui suit, la pancarte, les bruits qui durent.</summary>
        private sealed class TcMind
        {
            public int room, from, look = 1, lookOld = 1, mine = -1, before = -1; public float len = 17f, old = 17f, slide, x, pen, wheel, lamp, gap = 13f, cardAt = -9f, pushAt = -9f, ringAt = -9f, rollAt = -9f, rubAt = -9f, dropAt = -9f, soupAt = -9f, catAt = -9f;
            public bool first = true; public readonly Dictionary<int, bool> gone = new Dictionary<int, bool>(); public readonly List<TcFly> flies = new List<TcFly>(); public readonly List<TcDrop> drops = new List<TcDrop>();
        }

        private static string Tc(string piece) => "mini_tricycle_" + piece;
        private static Texture TcDecor(string name) => GreyboxArt.Extra("Decors/" + Tc(name));
        private Texture TcPic(string piece) { Sprite s = FSp(Tc(piece)); return s != null ? s.texture : null; }

        private LiveSheet TcSheet(Transform parent, string name, Texture pic, float x, float y, float w, float h)
        {
            RectTransform rt = UiKit.Rect(name, parent); PlaceTL(rt, x, y, w, h); var s = rt.gameObject.AddComponent<LiveSheet>(); s.raycastTarget = false; s.Show(pic); s.Done(); return s;
        }

        // ------------------------------------------------------------------ le couloir

        private TcHall TcMake(RectTransform world)
        {
            var h = new TcHall(); RectTransform stage = CuStage(world); FairBox(stage, -60, -60, StageW + 120, StageH + 120, TcDark, "Nuit"); h.tilt = CuPoint("Bascule", stage, 960f, TcY);
            LiveSheet Sheet(string name, Texture pic) => TcSheet(h.tilt, name, pic, -LiveCorridor.Margin, -TcY, 2f * LiveCorridor.Margin, StageH);
            h.floor = new[] { Sheet("Moquette", TcDecor("sol_0")), Sheet("Parquet", TcDecor("sol_1")) }; h.ceiling = Sheet("Plafond", TcDecor("plafond")); h.brass = Sheet("Laiton", null); h.back = Sheet("Dos", null);
            h.wall = new[] { Sheet("Gauche", TcDecor("mur_g")), Sheet("Droite", TcDecor("mur_d")), Sheet("Fond", TcDecor("portrait_d")), Sheet("Ancien", TcDecor("portrait_g")), Sheet("Ascenseur", TcDecor("ascenseur")) }; h.walls = h.wall.Select(w => w.Mesh).ToArray();
            h.door = new[] { Sheet("Soupe", TcPic("vague_0")), Sheet("Porte gauche", TcPic("battant_0")), Sheet("Porte droite", TcPic("battant_1")) };
            // le mot peint sur la boiserie, au fond du quatrième couloir : il se lit dans le miroir ; et ses trois coulures
            h.mark = CuPoint("Mot", h.tilt); LoadCardFonts(); h.word = FairTxt(h.mark, "EPUOS", -400, -90, 800, 180, 100, UiKit.Hex(0xc9301f), false); if (_cardTitleFont != null) h.word.font = _cardTitleFont; LiveFit(h.word, 40f, true);
            foreach (Vector2 d in new[] { new Vector2(-0.52f, 0.2f), new Vector2(-0.12f, 0.27f), new Vector2(0.33f, 0.17f) }) FairBox(h.mark, d.x * 217f, 22f, 7.6f, d.y * 217f, UiKit.Hex(0xc9301f), "Coulure"); h.mark.gameObject.SetActive(false);
            h.stand = Enumerable.Range(0, 14).Select(i => Sheet("Debout", null)).ToArray(); h.lamp = ToyPiece(h.tilt, "mini_lueur", -460, -430, 920, 920); if (h.lamp != null) h.lamp.color = UiKit.Hex(0xffe296); LiveShow(h.lamp, 0f);
            if (QualitySettings.activeColorSpace == ColorSpace.Linear) h.eye.Fade = 1.8f;   // en lumière vraie, un mur à demi transparent paraît presque plein : le fond du couloir serait trop clair
            return h;
        }

        /// <summary>Peint le couloir vu d'ici. L'œil (h.eye) est déjà placé ; ouvre : de combien les portes de l'ascenseur sont ouvertes (0 à 1).</summary>
        private void TcPaint(TcHall h, F.TricycleV m, TcMind s, float now, float ouvre = 0f)
        {
            LiveCorridor e = h.eye; int room = m.room; e.Len = m.len; e.Old = s.old; e.Last = room == m.rooms - 1; e.Wax = F.LiveTricycle.Wax(room); e.Lamp = s.lamp; for (int i = 0; i < 3; i++) e.Tint[i] = TcTint[Mathf.Clamp(room - 1 + i, 0, TcTint.Length - 1)];
            foreach (LiveSheet t in h.floor.Concat(h.wall).Concat(h.door).Concat(h.stand)) t.Mesh.Clear(); h.ceiling.Mesh.Clear(); h.brass.Mesh.Clear(); h.back.Mesh.Clear();
            LiveMesh here = h.floor[room % 2].Mesh, other = h.floor[1 - room % 2].Mesh; h.wall[LiveCorridor.EndWall].Show(TcDecor(e.Last ? "sortie" : m.look < 0 ? "portrait_g" : "portrait_d")); h.wall[LiveCorridor.OldWall].Show(TcDecor(s.lookOld < 0 ? "portrait_g" : "portrait_d"));
            e.Look(); e.Ground(true, here, other, other); e.Ground(false, h.ceiling.Mesh, h.ceiling.Mesh, h.ceiling.Mesh); e.Brass(h.brass.Mesh); e.Backs(h.back.Mesh, TcDark); e.Walls(h.walls);
            if (e.From == 0)
            {
                const float U = 0.375f, W = 0.625f, High = 1.8086f; float d = 0.6f * ouvre, k = d / W; h.door[0].Show(TcPic("vague_" + Mathf.FloorToInt(now * 7f) % 2)); if (ouvre > 0f) e.Decal(h.door[0].Mesh, LiveCorridor.Lift, U, 2f * W, 0f, 1.35f, TcFull);
                e.Decal(h.door[1].Mesh, LiveCorridor.Lift, U, W - d, 0f, High, new Rect(k, 0f, 1f - k, 1f)); e.Decal(h.door[2].Mesh, LiveCorridor.Lift, U + W + d, W - d, 0f, High, new Rect(0f, 0f, 1f - k, 1f));
            }
            // ce qui se tient debout : du plus loin au plus près, une feuille chacun
            for (int i = 0; i < h.file.Count; i++) { TcStand t = h.file[i]; e.Spot(t.x, t.z, 0f, out _, out _, out _, out float depth, out _); t.depth = depth; h.file[i] = t; }
            h.file.Sort((a, b) => b.depth.CompareTo(a.depth)); int used = 0;
            foreach (TcStand t in h.file)
            {
                if (used >= h.stand.Length) break; e.Spot(t.x, t.z, t.up, out float sx, out _, out _, out _, out float far); float light = t.light > 0f ? t.light : e.Light(far, sx - LiveCorridor.Margin); Color c = Color.Lerp(TcDark, Color.white, light); c.a = t.alpha;
                LiveSheet sheet = h.stand[used]; if (e.Stand(sheet.Mesh, t.x, t.z, t.up, t.w, t.h, TcFull, c, t.turn)) { sheet.Show(TcPic(t.pic)); used++; }
            }
            h.file.Clear(); foreach (LiveSheet t in h.floor.Concat(h.wall).Concat(h.door).Concat(h.stand)) t.Done(); h.ceiling.Done(); h.brass.Done(); h.back.Done();
            // le mot peint : au fond du quatrième couloir, puis sur le mur qu'on quitte, le temps de tourner (il s'amincit comme le mur)
            bool turns = m.phase == TcBend || m.phase == TcTable, leaves = turns && room == 4, reads = room == 3 && !turns || leaves; float onX = leaves ? -e.From : 0f, onZ = leaves ? 0f : m.len + 1f, thin = 1f;
            e.Spot(onX, onZ, 0.46f, out float wx, out float wy, out float size, out float deep, out float away); reads &= deep > 0.3f && deep < 15f; if (h.mark.gameObject.activeSelf != reads) h.mark.gameObject.SetActive(reads);
            if (reads && leaves) { e.Spot(onX, -0.4f, 0.46f, out float ax, out _, out _, out float da, out _); e.Spot(onX, 0.4f, 0.46f, out float bx, out _, out _, out float db, out _); thin = da > 0.1f && db > 0.1f ? Mathf.Clamp01(Mathf.Abs(bx - ax) / (0.8f * size)) : 0f; }
            if (reads) { LivePut(h.mark, wx - LiveCorridor.Margin, wy - TcY); LiveTurn(h.mark, -2.9f); h.mark.localScale = new Vector3(thin, 1f, 1f) * (size * 0.0046f); float a = e.Veil(away, 0f); foreach (Graphic g in h.mark.GetComponentsInChildren<Graphic>(true)) LiveShow(g, a); }
            // la lampe : une clarté ronde au milieu
            LiveShow(h.lamp, 0.13f * s.lamp); LiveTurn(h.tilt, -s.pen * 2.58f);
        }

        private static void TcAdd(TcHall h, string pic, float x, float z, float w, float high, float light = 0f, float alpha = 1f, float up = 0f, float turn = 0f) { if (alpha > 0.01f) h.file.Add(new TcStand { pic = pic, x = x, z = z, up = up, w = w, h = high, light = light, alpha = alpha, turn = turn }); }

        /// <summary>L'instant à montrer. Quand un virage (ou un choc) commence entre deux images de l'hôte, l'ancien moment va d'abord jusqu'à son bout.</summary>
        private TcNow TcMoment()
        {
            F.TricycleV b = _lv.tricycle, a = _lvOld != null ? _lvOld.tricycle : b; float k = _lvK, span = _lvOld != null ? Mathf.Clamp(_lv.t - _lvOld.t, 0f, 0.3f) : 0f; var n = new TcNow { v = b, gap = Mathf.Lerp(a.gap, b.gap, k), done = Mathf.Lerp(a.done, b.done, k), soup = Mathf.Lerp(a.soup, b.soup, k), lean = Mathf.Lerp(a.lean, b.lean, k) };
            if (a.room == b.room && a.phase == b.phase && b.p >= a.p) { n.s = Mathf.Lerp(a.s, b.s, k); n.x = Mathf.Lerp(a.x, b.x, k); n.speed = Mathf.Lerp(a.speed, b.speed, k); n.p = Mathf.Lerp(a.p, b.p, k); return n; }
            float late = (1f - k) * span, since = b.p * TcTime(b.phase);
            if (b.phase == TcRoll ? k < 0.5f : since < late) { n.v = a; n.s = a.s + (a.phase == TcRoll ? a.speed * k * span : 0f); n.x = a.x; n.speed = a.speed; n.p = a.phase == TcRoll ? 0f : Mathf.Min(1f, a.p + k * span / TcTime(a.phase)); return n; }
            n.s = b.s; n.x = b.x; n.speed = b.speed; n.p = b.phase == TcRoll ? 0f : Mathf.Max(0f, (since - late) / TcTime(b.phase)); return n;
        }

        private static float TcTime(int phase) => phase == TcBend ? F.LiveTricycle.BendTime : phase == TcTable ? F.LiveTricycle.TableTime : phase == TcWall ? F.LiveTricycle.WallTime : F.LiveTricycle.StuckTime;

        /// <summary>Où est l'œil : au-dessus du guidon, ou en plein virage, ou nez à nez avec la table des jumelles.</summary>
        private static void TcEye(LiveCorridor e, TcNow n, TcMind s)
        {
            F.TricycleV m = n.v; float d = m.side, p = n.p; e.From = s.from; e.X = n.x; e.Z = n.s; e.Turn = n.lean * 0.075f + s.slide * 0.055f;
            if (m.phase == TcBend) { e.From = m.side; e.X = Mathf.Lerp(1.3f * d, n.x, 1f - (1f - p) * (1f - p)); e.Z = Mathf.Lerp(d * m.fromX, F.LiveTricycle.StartS, p * p); e.Turn = -Mathf.PI / 2f * d * (1f - EtSmooth(p)); }
            else if (m.phase == TcTable)
            {
                // le mauvais côté : on tombe sur la table, on reste bête, et on fait demi-tour devant la soupe qui arrive
                float g = -d; e.From = -m.side; if (p < 0.2f) { float u = p / 0.2f; e.X = Mathf.Lerp(1.3f * g, 0f, 1f - (1f - u) * (1f - u)); e.Z = Mathf.Lerp(g * m.fromX, -1.5f, u * u); e.Turn = -Mathf.PI / 2f * g * (1f + EtSmooth(u)); return; }
                float w = EtSmooth((p - 0.6f) / 0.36f); e.X = Mathf.Lerp(0f, n.x, w); e.Z = p < 0.6f ? Mathf.Lerp(-1.5f, -1.8f, (p - 0.2f) / 0.4f) : Mathf.Lerp(-1.8f, F.LiveTricycle.StartS, w); e.Turn = -Mathf.PI * g * (1f + w);
            }
        }

        // ------------------------------------------------------------------ la consigne

        /// <summary>À la consigne : l'ascenseur tremble, la soupe pousse les portes.</summary>
        private void TcTeaser(RectTransform world)
        {
            const float S = 960f / 2.42f, W = 0.625f * S, H = 1.8086f * S, X = 640f - W, Y = TcY + 0.62f * S - H; RectTransform hole = LiveMask(world, "Ascenseur", X, Y, 2f * W, H); Image left = ToyPiece(hole, Tc("battant_0"), 0, 0, W, H), right = ToyPiece(hole, Tc("battant_1"), W, 0, W, H);
            _mapAnim.Add((now, st) => { if (left == null || right == null) return; float d = W * (0.5f + 0.05f * Mathf.Sin(now * 2.3f) + (Mathf.Repeat(now, 1.9f) < 0.25f ? 0.05f * Mathf.Sin(now * 60f) : 0f)); LivePut(left, W * 0.5f - d, H * 0.5f); LivePut(right, W * 1.5f + d, H * 0.5f); });
        }

        // ------------------------------------------------------------------ la partie

        private void TcBuild(RectTransform world, RectTransform top, F.FlowView f)
        {
            List<string> hero = f.seats.OrderBy(q => q.player).Select(q => Deck.Authority.ArcanaAuthority.ToArcana(q.classId)).ToList(); string me = FairHero(); TcHall h = TcMake(world); var s = new TcMind();

            // ---- les trois fins, chacune son tableau
            RectTransform finale = UiKit.Rect("Fin", CuStage(world)); PlaceTL(finale, 0, 0, StageW, StageH); RawImage[] pic = { LiveDecor(finale, Tc("diner"), StageW, StageH, LiveNight), LiveDecor(finale, Tc("hall"), StageW, StageH, LiveNight), LiveDecor(finale, Tc("dehors"), StageW, StageH, LiveNight) };
            var raft = new Image[hero.Count]; var face = new Image[hero.Count]; for (int i = 0; i < hero.Count; i++) { raft[i] = ToyPiece(finale, Tc("radeau"), 0, 0, 240, 120); face[i] = ToyPiece(finale, "lien_rond_" + hero[i], 0, 0, 160, 160); }
            LiveStroke[] snow = Enumerable.Range(0, 4).Select(i => LiveInk(finale, "Neige", 1.613f * (3f + 1.6f * i), new Color(1f, 1f, 1f, 0.85f))).ToArray(); finale.gameObject.SetActive(false);

            // ---- la soupe sur l'écran, le rétroviseur, les étincelles du mur
            LiveStroke spark = LiveInk(top, "Etincelles", 6f, UiKit.Ochre); Image[] splash = Enumerable.Range(0, 12).Select(i => ToyPiece(top, Tc("giclee_0"), 0, 0, 360, 360)).ToArray(); foreach (Image i in splash) LiveShow(i, 0f); LiveSheet rise = TcSheet(top, "Montee", null, 0, 0, StageW, StageH);
            RectTransform mirror = CuPoint("Retro", top, 1530f, 640f); Image next = ToyPiece(mirror, Tc("reflet_9"), -106, -106, 212, 212), near = ToyPiece(mirror, Tc("reflet_8"), -106, -106, 212, 212); ToyPiece(mirror, Tc("retro"), -130, -126, 260, 500);

            // ---- le tricycle, vu de la selle ; mes pattes sont sur ma commande, et seulement les miennes : personne ne voit qui tient quoi
            RectTransform bike = CuPoint("Tricycle", top); Image[] pedal = { ToyPiece(bike, Tc("pedale"), 0, 0, 190, 150, 0.5f, 58f / 150f), ToyPiece(bike, Tc("pedale"), 0, 0, 190, 150, 0.5f, 58f / 150f) }, foot = { TcPaw(bike, me), TcPaw(bike, me) };
            RectTransform bar = CuPoint("Guidon", bike); Image[] pull = { ToyPiece(bar, Tc("lueur"), -563, -391, 390, 300), ToyPiece(bar, Tc("lueur"), 173, -391, 390, 300) }; Image beam = ToyPiece(bar, "mini_lueur", -175, -585, 350, 350); if (beam != null) beam.color = UiKit.Hex(0xfff0aa); LiveShow(beam, 0f); ToyPiece(bar, Tc("guidon"), -500, -470, 1000, 520); LiveStroke ding = LiveInk(bar, "Dring", 7f, UiKit.Ink, 400f, 400f); Image hand = TcPaw(bar, me);

            // ---- la course, de l'ascenseur à la sortie ; la pancarte de la porte, avec ma commande
            RectTransform race = CuPoint("Course", top); FairBox(race, TcBarX - 8, TcBarY + 2, TcBarW + 16, 60, new Color(0.05f, 0.04f, 0.07f, 0.35f)); ToyPiece(race, Tc("bandeau"), TcBarX - 10, TcBarY + 4, 1000, 56); Image red = FairBox(race, TcBarX, TcBarY + 12, 10, 40, TcSoup, "Soupe"), lead = ToyPiece(race, Tc("ico_soupe"), 0, 0, 70, 70);
            ToyPiece(race, Tc("ico_ascenseur"), TcBarX - 78, TcBarY - 8, 66, 81); ToyPiece(race, Tc("ico_sortie"), TcBarX + TcBarW + 12, TcBarY - 8, 66, 81); Image rider = ToyPiece(race, Tc("ico_tricycle"), 0, 0, 110, 90, 0.5f, 58f / 90f);
            RectTransform card = CuPoint("Pancarte", top); Image plate = ToyPiece(card, Tc("pancarte_4"), -165, -60, 330, 440); TextMeshProUGUI what = LiveFit(FairTxt(card, "", -139, 186, 278, 52, 27, TcInk[0]), 13f, true), how = LiveFit(FairTxt(card, "", -133, 238, 266, 122, 25, UiKit.Ink, false), 13f);

            // ---- la vague qui nous rattrape à la fin : devant tout, sauf la bande de la table
            RectTransform flood = CuPoint("Vague", CuStage(top)); Image crest = ToyPiece(flood, Tc("vague_0"), -100, 0, 2120, 1863); FairBox(flood, -40, 1500, StageW + 80, 1300, UiKit.Hex(0xa62a20), "Soupe"); flood.gameObject.SetActive(false);

            float overAt = -1f; bool lift = false, spill = false, turned = false, ended = false;
            _mapAnim.Add((now, st) =>
            {
                if (_lv == null || world == null || _lv.tricycle.rooms == 0) return; TcNow n = TcMoment(); F.TricycleV m = n.v, last = _lv.tricycle; float dt = Mathf.Min(0.1f, Time.unscaledDeltaTime); bool play = _liveT >= 0f && !_lv.over;
                if (s.first) { s.first = false; s.room = m.room; s.len = m.len; s.look = m.look; s.from = m.room == 0 ? 0 : m.side; s.x = n.x; s.mine = s.before = last.mine; s.gap = n.gap; if (_liveT > -0.5f) lift = spill = turned = true; if (_liveT > 0.5f) s.cardAt = 0.001f; }

                // ---- un autre couloir : celui qu'on quitte passe derrière
                if (m.room != s.room) { s.old = s.len; s.lookOld = s.look; s.from = m.phase == TcTable ? -m.side : m.side; s.room = m.room; s.gone.Clear(); s.flies.Clear(); } s.len = m.len; s.look = m.look;

                // ---- ce que l'hôte annonce : un choc, la sonnette, un coup de pédale, les commandes qui changent de pattes
                if (LiveNew(0, last.bumps))
                {
                    if (last.hit == F.LiveTricycle.Cart) { Sfx.Play("mini_tricycle_boum", 1f); LiveShake(26f); LivePop(960, 330, "BADABOUM !", TcHot); } else if (last.hit == F.LiveTricycle.Tray) { Sfx.Play("mini_tricycle_cloche", 1f); LiveShake(18f); LivePop(960, 330, "DZING !", TcHot); }
                    else if (last.hit == F.LiveTricycle.Cat) { s.catAt = now; Sfx.Play("mini_tricycle_salem", 1f); LiveShake(16f); LivePop(960, 330, "MRAOU !", TcHot); } else if (last.hit == 3) { Sfx.Play("mini_tricycle_mur", 1f, 1f, 0.1f); LiveShake(34f); LivePop(1210, 330, "AÏE, LE MUR !", TcHot); }
                    else { Sfx.Play("mini_tricycle_virage", 0.8f); Sfx.Play("mini_tricycle_jumelles", 1f, 1f, 0.45f); Sfx.Play("mini_tricycle_couverts", 1f, 1f, 0.62f); At(now + 0.62f, () => { if (world != null) LivePop(960, 640, "À TABLE !", UiKit.Ochre); }); }
                }
                if (LiveNew(1, last.rings)) { s.ringAt = now; Sfx.Play("mini_tricycle_sonnette", 0.8f); }
                if (LiveNew(2, last.pushes)) { if (now - s.pushAt > 0.2f || last.mine != F.LiveTricycle.Pedals) s.pushAt = now; Sfx.Play("mini_tricycle_pedale", last.mine == F.LiveTricycle.Pedals ? 0.55f : 0.3f, 0.92f + 0.04f * (last.pushes * 7 % 5)); }
                if (LiveNew(3, last.swaps)) { s.before = s.mine; s.cardAt = now + (last.phase == TcTable ? 2.6f : last.phase == TcWall ? 0.35f : 0f); Sfx.Play("mini_tricycle_change", 0.9f, 1f, s.cardAt - now); if (last.phase == TcBend) Sfx.Play("mini_tricycle_virage", 0.7f); }
                bool waits = now < s.cardAt; s.mine = waits ? s.before : last.mine; if (play && s.cardAt < 0f) s.cardAt = now;   // au départ aussi, la pancarte vient d'abord au milieu
                foreach (F.TricycleThingV t in m.things)
                {
                    if (t.gone && s.gone.TryGetValue(t.id, out bool was) && !was) { bool cat = t.kind == F.LiveTricycle.Cat; s.flies.Add(new TcFly { kind = t.kind, x = t.x, s = t.s, way = cat ? t.id % 2 == 0 ? -1 : 1 : t.x > n.x ? 1 : -1, at = now }); if (cat && now - s.catAt > 0.4f) Sfx.Play("mini_tricycle_salem", 0.8f); }
                    s.gone[t.id] = t.gone;
                }

                // ---- ma souris : tenir, cliquer, crier
                if (play && _fairClick) { if (last.mine == F.LiveTricycle.Pedals) { _liveAct = F.LiveTricycle.Push; s.pushAt = now; } else if (last.mine == F.LiveTricycle.Lamp) _liveAct = F.LiveTricycle.Ring; }
                if (play && _liveRight) _liveAct = _fairMx < 960f ? F.LiveTricycle.NotLeft : F.LiveTricycle.NotRight;

                // ---- ce qui suit avec un peu de retard : le guidon, la lampe, la roue
                float Follow(float from, float to, float rate) => Mathf.Lerp(from, to, 1f - Mathf.Exp(-rate * dt));
                s.slide = Follow(s.slide, m.phase == TcRoll && dt > 0f ? Mathf.Clamp((n.x - s.x) / dt, -2f, 2f) : 0f, 5.95f); s.x = n.x; s.pen = Follow(s.pen, n.lean + (m.phase == TcBend ? 1.1f * m.side * Mathf.Sin(n.p * Mathf.PI) : 0f), 10.7f); s.gap = Follow(s.gap, n.gap, 8.6f);
                s.wheel += (n.speed + (m.phase == TcBend ? 2.4f : m.phase == TcTable && n.p > 0.6f ? 1.6f : 0f)) * dt * 3.1f; s.lamp = Follow(s.lamp, last.mine == F.LiveTricycle.Lamp && m.phase != TcTable ? 1f : 0f, 5.2f);
                if (_lv.over) { if (overAt < 0f) overAt = now; Ending(now, now - overAt, n); return; }

                // ---- les bruits qui durent : les roues, sourdes sur la moquette, creuses sur le parquet ; le mur qu'on frotte ; la soupe
                bool waxed = F.LiveTricycle.Wax(m.room); if (play && m.phase == TcRoll && n.speed > 0.25f && now - s.rollAt > 0.5f) { s.rollAt = now; Sfx.Play(waxed ? "mini_tricycle_parquet" : "mini_tricycle_tapis", (waxed ? 0.75f : 0.55f) * Mathf.Clamp(n.speed / 3f, 0.2f, 1f), 0.85f + 0.033f * n.speed); }
                if (last.rub != 0 && now - s.rubAt > 0.3f) { s.rubAt = now; Sfx.Play("mini_tricycle_frotte", 0.5f); } if (play && n.gap < 9f && now - s.soupAt > 1.5f) { s.soupAt = now; Sfx.Play("mini_tricycle_soupe", Mathf.Clamp(1.1f - n.gap / 10f, 0.15f, 1f)); }

                // ---- l'œil ; au départ, face à l'ascenseur : il s'ouvre, tout déborde, demi-tour
                TcEye(h.eye, n, s); h.eye.Horizon = TcY + (m.phase == TcRoll && n.speed > 0.2f ? (waxed ? 5f : 2f) * Mathf.Abs(Mathf.Sin(n.s * 3.3f)) : 0f); float open = 0f;
                if (_liveT < 0f && m.room == 0)
                {
                    float w = _liveT + 3f, back = EtSmooth((w - 2.05f) / 0.8f); open = EtSmooth((w - 0.35f) / 0.75f); h.eye.X = 0f; h.eye.Z = F.LiveTricycle.StartS; h.eye.Turn = -Mathf.PI * (1f - back);
                    if (w > 0.05f && !lift) { lift = true; Sfx.Play("mini_tricycle_ascenseur", 0.9f); } if (w > 0.75f && !spill) { spill = true; Sfx.Play("mini_tricycle_flot", 1f); LiveShake(10f); } if (w > 2.05f && !turned) { turned = true; Sfx.Play("mini_tricycle_virage", 0.8f); }
                    if (w > 0.75f) { float u = EtSmooth((w - 0.75f) / 1.5f), z = Mathf.Lerp(-0.97f, -0.35f, u); TcAdd(h, "vague_" + Mathf.FloorToInt(now * 7f) % 2, 0f, z, Mathf.Lerp(1.3f, 2.05f, (z + 0.95f) * 1.6f), 1.6f * Mathf.Lerp(0.35f, 1f, EtSmooth(w - 0.75f)), 1f); }
                }
                Things(now, n); TcPaint(h, m, s, now, open); Around(now, n); Bike(now, n); Card(now);
            });

            // ---- tout ce qui se tient dans le couloir : la table des jumelles, les jumelles, les choses en travers, ce qui vole
            void Things(float now, TcNow n)
            {
                F.TricycleV m = n.v, last = _lv.tricycle; bool table = m.phase == TcTable;
                if (table) { TcAdd(h, "table_" + Mathf.FloorToInt(now * 6f) % 2, 0f, -3.7f, 1.98f, 1.469f, 1f); TcAdd(h, "vague_" + Mathf.FloorToInt(now * 7f) % 2, h.eye.From * Mathf.Max(1.3f, n.gap - 1.6f), 0f, 2.05f, 1.8f, 0.95f); }
                if (m.twins != 0 && m.phase != TcBend && !table) { float loin = m.len - n.s; TcAdd(h, loin < 6.5f || Mathf.FloorToInt(now * 0.7f) % 3 == 0 ? "soeurs_1" : "soeurs_0", 0.58f * m.twins, m.len - 0.1f, 1.09f, 1.34f, Mathf.Max(0.8f, h.eye.Light(loin, 0f)), Mathf.Clamp01((F.LiveTricycle.Seen - loin) / 1.2f) * (last.mine == F.LiveTricycle.Lamp ? 1f : 0.85f)); }
                foreach (F.TricycleThingV t in m.things) if (!t.gone) TcAdd(h, TcThing[Mathf.Clamp(t.kind, 0, 2)], t.x, t.s, TcSize[Mathf.Clamp(t.kind, 0, 2)].x, TcSize[Mathf.Clamp(t.kind, 0, 2)].y * (t.kind == F.LiveTricycle.Cat ? 1f + 0.04f * Mathf.Sin(now * 2.2f) : 1f));
                for (int i = s.flies.Count - 1; i >= 0; i--)
                {
                    TcFly q = s.flies[i]; float u = (now - q.at) / 0.85f; if (u >= 1f) { s.flies.RemoveAt(i); continue; }
                    if (q.kind == F.LiveTricycle.Cat) TcAdd(h, "salem_1", q.x + q.way * 1.5f * u, Mathf.Max(h.eye.Z + 0.55f, q.s - 1.4f * u), q.way, 0.62f, 1f, 1f, 0.1f + 2.6f * u - 1.2f * u * u, q.way * (0.5f * u + 0.001f));
                    else TcAdd(h, TcThing[q.kind], q.x + q.way * 1.7f * u, Mathf.Max(h.eye.Z + 0.8f, q.s + 1.3f * u), TcSize[q.kind].x, TcSize[q.kind].y, 1f, 1f, 2.9f * u - 2.4f * u * u, q.way * (7f * u + 0.001f));
                }
            }

            // ---- la soupe : dans le rétroviseur, sur la ligne de la course, et bientôt sur l'écran ; les étincelles du mur
            void Around(float now, TcNow n)
            {
                float g = s.gap; int i = 0; while (i < 8 && TcFar[i + 1] < g) i++; float w = Mathf.Max(0f, 6f - g) * 1.1f; LivePut(mirror, 1530f + w * Mathf.Sin(now * 31f), 640f + w * Mathf.Cos(now * 27f)); SeSwap(next, Tc("reflet_" + (i + 1))); SeSwap(near, Tc("reflet_" + i)); LiveShow(near, 1f - Mathf.Clamp01((g - TcFar[i]) / (TcFar[i + 1] - TcFar[i])));
                bool runs = _liveT > -0.9f; if (race.gameObject.activeSelf != runs) race.gameObject.SetActive(runs); float soup = Mathf.Max(0f, n.soup) * TcBarW, wide = Mathf.Max(0f, soup - 20f); CuShow(red, wide > 1f); red.rectTransform.sizeDelta = new Vector2(wide, 40f); LivePut(red, TcBarX + wide * 0.5f, TcBarY + 32f); CuShow(lead, n.soup > 0f); if (lead != null) LivePut(lead, TcBarX + soup - 27f, TcBarY + 32f + 3f * Mathf.Sin(now * 7f));
                if (rider != null) { LivePut(rider, TcBarX + Mathf.Clamp01(n.done) * TcBarW, TcBarY + 26f); LiveTurn(rider, n.speed > 0.2f ? 2.9f * Mathf.Sin(now * 12f) : 0f); rider.transform.localScale = new Vector3(-0.86f, 0.86f, 1f); }
                if (n.gap < 5.5f && _liveT >= 0f && now - s.dropAt > 0.16f + 0.12f * n.gap) { s.dropAt = now; float a = Mathf.Abs(Mathf.Sin(now * 91.7f)), b = Mathf.Abs(Mathf.Sin(now * 37.3f)); s.drops.Add(new TcDrop { at = now, kind = Mathf.Min(2, Mathf.FloorToInt(a * 3f)), x = a < 0.5f ? 90f + 900f * a : 1830f - 900f * (1f - a), y = 700f + 230f * b, turn = b * 344f, size = 0.34f + 0.4f * a }); if (s.drops.Count > splash.Length) s.drops.RemoveAt(0); }
                for (int k = 0; k < splash.Length; k++) { if (splash[k] == null) continue; float u = k < s.drops.Count ? (now - s.drops[k].at) / 1.3f : 1f; LiveShow(splash[k], u < 1f ? Mathf.Clamp01((1f - u) / 0.4f) : 0f); if (u >= 1f) continue; TcDrop q = s.drops[k]; SeSwap(splash[k], Tc("giclee_" + q.kind)); LivePut(splash[k], q.x, q.y + 90f * u * u); LiveTurn(splash[k], q.turn); splash[k].transform.localScale = Vector3.one * (q.size * SeBounce(u / 0.12f)); }
                float p = Mathf.Clamp01((6f - g) / 6f); rise.Mesh.Clear(); if (p > 0f) { Color32 a = TcSoup, b = TcSoup, c = TcSoup; a.a = (byte)(191f * p); b.a = 0; c.a = (byte)(95f * p); float y = LiveStripY - 420f * p; rise.Mesh.Open(); rise.Mesh.Add(960f, (y + LiveStripY) * 0.5f, 0.5f, 0.5f, c); rise.Mesh.Add(0f, LiveStripY, 0f, 0f, a); rise.Mesh.Add(0f, y, 0f, 1f, b); rise.Mesh.Add(StageW, y, 1f, 1f, b); rise.Mesh.Add(StageW, LiveStripY, 1f, 0f, a); } rise.Done();
                int rub = _lv.tricycle.rub; CuShow(spark, rub != 0); if (rub == 0) return; spark.Clear(); for (int k = 0; k < 7; k++) { float a = Mathf.Abs(Mathf.Sin(now * 53f + k * 9f)), b = Mathf.Abs(Mathf.Cos(now * 41f + k * 5f)), x = rub < 0 ? 40f + 130f * a : 1880f - 130f * a, y = 780f + 170f * b; spark.Dot(x, y, true).Dot(x - rub * (22f + 30f * b), y - 26f * a, false); } spark.Done();
            }

            // ---- le tricycle : les pédales tournent avec la roue, le guidon penche, la poignée qu'on tire s'allume (jamais qui la tire)
            void Bike(float now, TcNow n)
            {
                F.TricycleV last = _lv.tricycle; float bob = n.speed > 0.2f ? 3f * Mathf.Sin(n.s * 6.6f) : 0f, push = Mathf.Clamp01(1f - (now - s.pushAt) / 0.16f), ring = Mathf.Clamp01(1f - (now - s.ringAt) / 0.35f); int mine = s.mine;
                for (int k = 0; k < 2; k++)
                {
                    float d = k == 0 ? -1f : 1f, x = 960f + d * 128f + 20f * s.pen, y = 928f + bob + 25f * d * Mathf.Sin(s.wheel); if (pedal[k] != null) { LivePut(pedal[k], x, y); pedal[k].transform.localScale = Vector3.one * 0.78f; }
                    if (foot[k] == null) continue; CuShow(foot[k], mine == F.LiveTricycle.Pedals); LivePut(foot[k], x, y - 6f + 9f * push); LiveTurn(foot[k], d * 9.2f); foot[k].transform.localScale = new Vector3(0.56f * d, 0.56f, 1f);
                }
                LivePut(bar, 960f + 26f * s.pen, 1092f + bob); LiveTurn(bar, s.pen * 10.9f); bar.localScale = Vector3.one * 0.86f; LiveShow(pull[0], last.pullL ? 1f : 0f); LiveShow(pull[1], last.pullR ? 1f : 0f); LiveShow(beam, 0.6f * s.lamp);
                CuShow(ding, ring > 0f); if (ring > 0f) { ding.Clear(); for (int k = 0; k < 3; k++) { float r = 66f + 21f * k + 20f * (1f - ring); ding.Arc(178f, -374f, r, 16f, 41f).Arc(178f, -374f, r, -41f, -16f); } ding.color = new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, ring); ding.Done(); }
                if (hand == null) return; bool grip = mine == F.LiveTricycle.Left || mine == F.LiveTricycle.Right, held = grip && _fairHeld; float e = mine == F.LiveTricycle.Left ? -1f : 1f; CuShow(hand, grip || mine == F.LiveTricycle.Lamp);
                if (grip) { LivePut(hand, e * (370f + (held ? 9f : 0f)), -232f + (held ? 15f : 0f)); LiveTurn(hand, e * (held ? 22.9f : 17.2f)); hand.transform.localScale = new Vector3(-0.62f * e, 0.62f, 1f); } else { LivePut(hand, 194f, -342f + 13f * ring); LiveTurn(hand, 3.4f); hand.transform.localScale = new Vector3(-0.6f, 0.6f, 1f); }
            }

            // ---- la pancarte : elle se retourne quand les commandes changent de pattes, et vient d'abord au milieu, en grand
            void Card(float now)
            {
                float t = now - s.cardAt, flip = Mathf.Abs(Mathf.Cos(Mathf.Clamp01(t / 0.3f) * Mathf.PI)), big = s.cardAt > 0f && t > 0f ? EtSmooth(t / 0.25f) * (1f - EtSmooth((t - 1.35f) / 0.35f)) : 0f, z = Mathf.Lerp(0.86f, 1.18f, big); int show = t < 0.15f ? s.before : s.mine; if (show < 0 || show > 3) show = 4;
                float sway = 0.05f * Mathf.Sin(now * 1.7f) * (1f - big) + (t > 1.6f && t < 5f ? 0.12f * Mathf.Exp(-3f * (t - 1.6f)) * Mathf.Sin((t - 1.6f) * 11f) : 0f); LivePut(card, Mathf.Lerp(196f, 610f, big), Mathf.Lerp(740f, 400f, big) - 160f * z); LiveTurn(card, sway * Mathf.Rad2Deg); card.localScale = new Vector3(z * Mathf.Max(0.03f, flip), z, 1f);
                SeSwap(plate, Tc("pancarte_" + show)); LiveText(what, TcWhat[show]); what.color = TcInk[show]; LiveText(how, TcHow[show]);
            }

            // Gagné : on pousse les portes, et dehors la soupe gèle. Sinon la vague nous rattrape : jusqu'au hall, ou jusque dans le bol.
            void Ending(float now, float t, TcNow n)
            {
                int level = LiveLevel(_lv); bool won = level == 2; float cut = won ? 0.45f : 0.62f;
                if (!ended) { ended = true; foreach (Image i in splash) LiveShow(i, 0f); rise.Mesh.Clear(); rise.Done(); foreach (Component c in new Component[] { mirror, race, card, spark }) c.gameObject.SetActive(false); }
                if (t < cut) { float u = Mathf.Clamp01(t / cut); TcEye(h.eye, n, s); if (won) { h.eye.From = s.from; h.eye.X = n.x * (1f - u); h.eye.Z = Mathf.Lerp(n.s, n.v.len + 0.55f, u * u); h.eye.Turn = 0f; } Things(now, n); TcPaint(h, n.v, s, now); Bike(now, n); }
                else
                {
                    if (!finale.gameObject.activeSelf) { finale.gameObject.SetActive(true); h.tilt.gameObject.SetActive(false); bike.gameObject.SetActive(false); for (int k = 0; k < 3; k++) pic[k].enabled = k == level; foreach (Image r in raft) CuShow(r, !won); }
                    float e = t - cut; finale.localScale = Vector3.one * (won ? 1f + 0.16f * (1f - EtSmooth(e / 0.6f)) : 1f);
                    for (int i = 0; i < face.Length; i++)
                    {
                        if (face[i] == null) continue; Vector3 a = (won ? TcRide : level == 1 ? TcHallSeat : TcBowl)[i % 4]; if (won) { LivePut(face[i], a.x, a.y - 6f * Mathf.Abs(Mathf.Sin(now * 3f + i))); LiveTurn(face[i], a.z); face[i].transform.localScale = Vector3.one * 0.7f; continue; }
                        float y = a.y + 9f * Mathf.Sin(now * 1.7f + i * 1.6f), z = level == 1 ? 0.74f : 0.85f; LivePut(face[i], a.x, y - 38f * z / 0.74f); LiveTurn(face[i], 5f * Mathf.Sin(now * 1.45f + i)); face[i].transform.localScale = Vector3.one * z; if (raft[i] == null) continue; LivePut(raft[i], a.x, y + 32f); LiveTurn(raft[i], 2.9f * Mathf.Sin(now * 1.3f + i)); raft[i].transform.localScale = Vector3.one * (level == 1 ? 0.84f : 1f);
                    }
                    if (won) { foreach (LiveStroke q in snow) q.Clear(); for (int i = 0; i < 90; i++) snow[i % 4].Dot(Mathf.Repeat(i * 97.3f + 40f * Mathf.Sin(now * 0.9f + i), 1920f), Mathf.Repeat(i * 53.7f + (60f + i % 7 * 18f) * now, 1000f), true); foreach (LiveStroke q in snow) q.Done(); }
                }
                bool wave = !won && t < 1.15f; if (flood.gameObject.activeSelf != wave) flood.gameObject.SetActive(wave); if (wave) { SeSwap(crest, Tc("vague_" + Mathf.FloorToInt(now * 9f) % 2)); LivePut(flood, 0f, t < cut ? Mathf.Lerp(1000f, -260f, EtSmooth(t / cut)) : Mathf.Lerp(-260f, 1100f, EtSmooth((t - cut) / 0.53f))); }
            }
        }

        /// <summary>Où chacun est assis à la fin : sur le tricycle (et de combien il penche), sur un croûton dans le hall, sur un croûton dans le bol.</summary>
        private static readonly Vector3[] TcRide = { new Vector3(1300f, 338f, 0f), new Vector3(1468f, 486f, 2.9f), new Vector3(1484f, 384f, -4.6f), new Vector3(1592f, 560f, 5.7f) };
        private static readonly Vector3[] TcHallSeat = { new Vector3(640f, 640f, 0f), new Vector3(850f, 668f, 0f), new Vector3(1560f, 640f, 0f), new Vector3(1690f, 672f, 0f) };
        private static readonly Vector3[] TcBowl = { new Vector3(330f, 640f, 0f), new Vector3(640f, 676f, 0f), new Vector3(1290f, 676f, 0f), new Vector3(1590f, 640f, 0f) };

        private Image TcPaw(Transform parent, string hero) => ToyPiece(parent, "mini_ouija_patte_" + hero, 0, 0, 320, 420, 0.5f, 0.2f);

        // ================================================================== au combat suivant, la table arrive sans bruit

        /// <summary>Au combat, la tache d'encre s'ouvre (0,9 s) : la moquette attend qu'on y voie. Si des chaises tombent aussi, elle attend qu'elles soient tombées.</summary>
        private const float QuietAfter = 1f, QuietAfterChairs = 5.2f;
        private const float QuietY = 842f, QuietHigh = 44f, QuietZ = 0.5f, QuietRoll = 0.9f;   // le milieu de la moquette, sa largeur ; la taille du tricycle ; en combien de temps elle se déroule
        /// <summary>Pour l'essai : l'instant où le tricycle passe sous le nez des anges.</summary>
        public float DebugTricycleAt = -10f;
        public bool DebugQuietRide => _fx != null && _fx.Find("Moquette") != null;

        /// <summary>
        /// La table arrive sans bruit (ArcanaCombat.Quiet) : un rouleau de moquette se déroule en bas de la page, les héros passent dessus en tricycle, tout doucement devant
        /// les anges, et la moquette s'en va derrière eux. Une bande de papier dit ce que cela change.
        /// </summary>
        private void TricycleRolls(IReadOnlyList<Deck.Authority.EventLine> lines, string text, float now)
        {
            float start = now + (lines.Any(l => l.vfx == "chaises") ? QuietAfterChairs : QuietAfter); DebugTricycleAt = start + 2.4f;
            At(start, () => { _trapPhaseKey = _phaseKeyNow; PaperStrip(text, TrapY, false, 6f, null, ref _trapRt); QuietRide(); });
        }

        private void QuietRide()
        {
            if (_fx == null || _v == null || Flow == null) return;
            const float period = 924f * QuietHigh / 56f, high = QuietY - QuietHigh * 0.5f, low = QuietY + QuietHigh * 0.5f, away = 210f;   // period : onze paires d'yeux, la partie de l'image qui se répète
            RectTransform root = UiKit.Rect("Moquette", _fx); UiKit.Stretch(root);
            Image shade = FairBox(root, 0f, low - 3f, 10f, 9f, new Color(0.05f, 0.04f, 0.07f, 0.3f), "Ombre"); LiveSheet strip = TcSheet(root, "Bande", TcPic("bandeau"), 0f, 0f, StageW, StageH); Image tail = FairBox(root, 0f, high, 6f, QuietHigh, UiKit.Ink, "Bout");
            // le rouleau : son dos, rond au bout le plus loin, et le bout qu'on voit
            RectTransform roll = CuPoint("Rouleau", root); Color hessian = UiKit.Hex(0x8a3a2a); LiveStroke[] far = { LiveInk(roll, "Rond", 100f, UiKit.Ink, 0f, 0f), LiveInk(roll, "Dos rond", 100f, hessian, 0f, 0f) }; foreach (LiveStroke q in far) q.Clear().Dot(0f, 0f, true).Done();
            Image rim = FairBox(roll, 0f, 0f, 10f, QuietHigh, UiKit.Ink, "Bord"), body = FairBox(roll, 0f, 0f, 10f, QuietHigh, hessian, "Dos"), near = ToyPiece(roll, Tc("rouleau"), -85, -85, 170, 170);
            // le tricycle : dessiné tourné vers la gauche, il est vu dans un miroir. Ses roues tournent, ses pédales restent à plat. Les héros, eux, ne sont pas retournés.
            RectTransform trike = CuPoint("Tricycle", root), side = CuPoint("Profil", trike); side.localScale = new Vector3(-QuietZ, QuietZ, 1f);
            Image Part(string piece, float x, float y, float w, float h) => ToyPiece(side, Tc(piece), x - 310f - w * 0.5f, y - 464f - h * 0.5f, w, h);   // (x, y) : son milieu, dans l'image du tricycle
            Image shadow = ToyPiece(trike, "mini_lueur", -165f, -15f, 330f, 34f); if (shadow != null) { shadow.color = UiKit.Ink; LiveShow(shadow, 0.35f); shadow.transform.SetAsFirstSibling(); }
            Image[] wheel = { Part("roue_1", 512f, 406f, 140f, 140f), Part("roue_0", 190f, 340f, 270f, 270f), Part("roue_1", 418f, 416f, 150f, 150f) }, pad = { Part("patin", 190f, 340f, 90f, 44f), Part("patin", 190f, 340f, 90f, 44f) }; Part("cadre", 310f, 250f, 620f, 500f);
            Image[] rider = _v.heroes.Where(h => h.alive).OrderBy(h => h.playerId).Take(4).Select(h => Flow.seats.FirstOrDefault(s => s.player == h.playerId)).Where(s => s != null).Select(s => ToyPiece(trike, "lien_rond_" + Deck.Authority.ArcanaAuthority.ToArcana(s.classId), 0, 0, 160, 160)).ToArray();
            float x = -away, turn = 0f, last = 0f, gone = -1f; Sfx.Play("mini_tricycle_deroule", 0.8f);
            var fx = new Fx { rt = root, t0 = Now, life = 9f };
            fx.tick = (f, k) =>
            {
                float dt = Mathf.Clamp(k - last, 0f, 0.1f); last = k;
                // la moquette : elle se déroule vers la droite ; à la fin, on la tire
                float u = 1f - Mathf.Pow(1f - Mathf.Clamp01(k / QuietRoll), 1.7f), right = Mathf.Lerp(-50f, StageW + 90f, u), pulled = gone < 0f ? 0f : Mathf.Pow(Mathf.Clamp01((k - gone) / 0.5f), 2f) * (StageW + 120f), left = -20f + pulled;
                strip.Mesh.Clear(); for (float at = -20f + pulled; at < Mathf.Min(right, StageW + 20f); at += period) { float w = Mathf.Min(period, right - at), q = w / period; strip.Mesh.Quad(at + w * 0.5f, QuietY, w, QuietHigh, 0f, new Rect(0.043f, 0f, 0.924f * q, 1f), Color.white); } strip.Done();
                LivePut(shade, (left + right) * 0.5f + 4f, low + 1f); shade.rectTransform.sizeDelta = new Vector2(Mathf.Max(0f, right - left), 9f); LivePut(tail, left, QuietY); CuShow(tail, gone >= 0f);
                bool rolling = right < StageW + 80f; if (roll.gameObject.activeSelf != rolling) roll.gameObject.SetActive(rolling);
                if (rolling)
                {
                    float r = Mathf.Lerp(37f, 17f, u), wide = r * 1.045f; LivePut(roll, right, low - r); for (int i = 0; i < 2; i++) { LivePut(far[i], 0f, -QuietHigh); far[i].transform.localScale = Vector3.one * ((wide - 3f * i) / 62f); } if (near != null) { near.transform.localScale = Vector3.one * (r / 76f); LiveTurn(near, right / r * Mathf.Rad2Deg); }
                    LivePut(rim, 0f, -QuietHigh * 0.5f); rim.rectTransform.sizeDelta = new Vector2(2f * wide, QuietHigh); LivePut(body, 0f, -QuietHigh * 0.5f); body.rectTransform.sizeDelta = new Vector2(2f * wide - 6f, QuietHigh);
                }
                // le tricycle : vite, puis sur la pointe des roues devant les anges, puis dehors
                if (k > 0.55f && gone < 0f) { float speed = Mathf.Lerp(1080f, 430f, EtSmooth((x - 760f) / 300f) * (1f - EtSmooth((x - 1660f) / 160f))); x += speed * dt; turn += speed * dt / (124f * QuietZ); if (x > StageW + away) { gone = k; f.life = k + 0.55f; Sfx.Play("mini_tricycle_deroule", 0.5f, 1.5f); } }
                LivePut(trike, x, QuietY + 4f); LiveTurn(side, 0.7f * Mathf.Sin(turn * 0.5f)); if (wheel[1] != null) LiveTurn(wheel[1], -turn * Mathf.Rad2Deg); for (int i = 0; i < 3; i += 2) if (wheel[i] != null) LiveTurn(wheel[i], -turn * 1.94f * Mathf.Rad2Deg);
                for (int i = 0; i < 2; i++) if (pad[i] != null) { float a = 0.7f - turn + i * Mathf.PI; LivePut(pad[i], 190f - 310f + 52f * Mathf.Cos(a), 340f - 464f + 52f * Mathf.Sin(a)); }
                for (int i = 0; i < rider.Length; i++) if (rider[i] != null) { Vector3 a = QuietSeat[i]; LivePut(rider[i], (310f - a.x) * QuietZ, (a.y - 464f - 7f * Mathf.Abs(Mathf.Sin(turn * 0.5f + i))) * QuietZ); LiveTurn(rider[i], -a.z); rider[i].transform.localScale = Vector3.one * (0.83f * QuietZ); }
            };
            _fxList.Add(fx); fx.tick(fx, 0f);
        }

        /// <summary>Où chacun est assis sur le tricycle, dans son image (620 sur 500), et de combien il penche.</summary>
        private static readonly Vector3[] QuietSeat = { new Vector3(214f, 10f, 0f), new Vector3(414f, 186f, 2.9f), new Vector3(433f, 64f, -4.6f), new Vector3(562f, 274f, 5.7f) };

        /// <summary>Tests : ce que tient ce joueur, à l'écran (0 la gauche, 1 la droite, 2 les pédales, 3 la lampe).</summary>
        public int DebugTricycleMine => _lv != null && _lv.id == "tricycle" ? _lv.tricycle.mine : -1;
    }
}
