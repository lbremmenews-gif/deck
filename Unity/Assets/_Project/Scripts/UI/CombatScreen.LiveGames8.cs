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
    /// Les mini-jeux du lot 8 : Seau. Ma baignoire n'est qu'à moi ; la serrure d'un autre reste un trou noir tant que l'hôte ne la montre pas.
    /// L'objet que je prends suit ma souris tout de suite, et ce que je lâche tombe tout de suite : l'hôte confirme après.
    /// Les mesures sont celles de Docs/maquette-vfx/minijeux8.js (les images) et minijeuxfilm8.js (l'aperçu en film).
    /// </summary>
    public sealed partial class CombatScreen
    {
        // ================================================================== SEAU

        private const float SeFloor = 474f;   // le bas des grands cadenas
        private static readonly Color SePaper = UiKit.Hex(0xf1ead7), SeHot = UiKit.Hex(0xf0624a);
        private static float SeDoorX(int all) => all < 4 ? 1240f : 985f;   // entre deux postes

        /// <summary>Un joueur à son poste : le seau au-dessus de lui, la chaîne à son pied, et le cadenas du moment à sa droite.</summary>
        private sealed class SePost
        {
            public float x; public int seat, shown = -9; public bool red;
            public Image glow, bucket, hero, coat, chain, pic, shape, tag, free, flow; public readonly Image[] small = new Image[F.LiveSeau.Locks], glue = new Image[3];
            public RectTransform pad, pour; public CanvasGroup veil; public TextMeshProUGUI name;
        }

        /// <summary>Ce qu'un poste montre. drop, 0 à 1 : son cadenas ouvert tombe ; fresh, 0 à 1 : le suivant arrive ; pour : depuis quand son seau bascule (négatif, pas encore).</summary>
        private struct SeLook { public int open, shape, old; public bool free, red, aim, glued; public float drop, fresh, shake, lean, hop, pour; }

        /// <summary>Un objet de ma baignoire. wait : jusqu'à quand il reste où je l'ai lâché, l'hôte ne l'a pas encore dit ; gone : jusqu'à quand on le cache, il est tombé dehors.</summary>
        private sealed class SeThing { public Image im; public int kind, angle, tick; public float x, y, at, rx, ry, wait, gone; public bool rain, splash; }
        private sealed class SeFly { public Image im; public int kind, tick; public float x0, y0, a0, x, y, a; }
        private sealed class SeFall { public Image im; public float x, y, a, vx, va, at; }

        private static string SePic(int kind) => kind >= F.LiveSeau.KeyKind ? "mini_seau_cle_" + (kind - F.LiveSeau.KeyKind) : "mini_seau_objet_" + kind;
        private Image SeDraw(Transform parent, int kind, float x = 0f, float y = 0f) { float w = F.LiveSeau.WidthOf(kind), h = F.LiveSeau.HeightOf(kind); return ToyPiece(parent, SePic(kind), x - w * 0.5f, y - h * 0.5f, w, h); }
        private void SeSwap(Image im, string sprite) { if (im == null) return; Sprite s = FSp(sprite); if (s != null && im.sprite != s) im.sprite = s; }
        private static float SeBounce(float u) { float v = Mathf.Clamp01(u) - 1f; return v * v * (2.70158f * v + 1.70158f) + 1f; }

        /// <summary>Le nom d'une forme dans la langue du joueur ; long, il se coupe en deux lignes à peu près égales.</summary>
        private static string SeName(int shape)
        {
            string s = Deck.Rules.Loc.T(F.LiveSeau.Shapes[shape]); if (s.Length < 9) return s; int cut = -1, most = 99;
            for (int i = 1; i < s.Length - 1; i++) { int l = Mathf.Max(i, s.Length - i - 1); if (s[i] == ' ' && l < most) { most = l; cut = i; } }
            return cut < 0 ? s : s.Substring(0, cut) + "\n" + s.Substring(cut + 1);
        }

        /// <summary>La largeur de l'étiquette d'un cadenas (« LA FRAISE ») : plus large, celle du troisième poste mordait sur le miroir du mur.</summary>
        private const float SeTagW = 160f;
        private SePost SeStation(RectTransform world, int s, int all, string hero, bool mine)
        {
            float x = (s + 0.5f) * StageW / Mathf.Max(1, all), k = mine ? 0.86f : 0.72f, w = 140f * k, h = 180f * k, lx = x + 101f; var p = new SePost { x = x, seat = s };
            p.glow = FairBox(world, x - 168f, 246, 374, 310, new Color(0.94f, 0.75f, 0.29f, 0.5f), "Poste visé"); p.glow.enabled = false;
            ToyPiece(world, "mini_seau_noeud", x - 31.5f, 65, 63, 54); ToyPiece(world, "mini_seau_anse", x - 53f, 104, 106, 75); p.bucket = ToyPiece(world, "mini_seau_seau_0", x - 62f, 138, 124, 118, 0.5f, 60f / 190f);
            p.hero = ToyPiece(world, "mini_seau_heros_" + hero, x - 156f, 280, 192, 272, 0.5f, 1f); p.coat = ToyPiece(world, "mini_seau_plumes_" + hero, x - 172f, 235, 224, 320, 0.5f, 317f / 320f); if (p.coat != null) p.coat.enabled = false;
            if (mine) { Image me = FairBox(world, x - 100f, 256, 80, 28, UiKit.Ochre, "Toi"); UiKit.InkOutline(me.gameObject, 3f); LiveFit(FairTxt(me.transform, "TOI", 2, 0, 76, 28, 20, UiKit.Ink), 9f, true); }
            p.chain = ToyPiece(world, "mini_seau_chaine", x + 1f, 473, 166, 38); if (p.chain != null) LiveTurn(p.chain, -1.2f);
            for (int i = 0; i < p.small.Length; i++) p.small[i] = ToyPiece(world, "mini_seau_petit_0", x + 27.5f + 42f * i, 486, 33, 40);
            p.pad = UiKit.Rect("Cadenas", world); PlaceTL(p.pad, lx - w * 0.5f, SeFloor - h, w, h); p.veil = p.pad.gameObject.AddComponent<CanvasGroup>(); p.veil.blocksRaycasts = false; p.veil.interactable = false;
            p.pic = ToyPiece(p.pad, "mini_seau_cadenas_0", 0, 0, w, h); p.shape = ToyPiece(p.pad, "mini_seau_serrure", 30f * k, 78f * k, 80f * k, 80f * k);
            p.tag = FairBox(world, lx - 91f, SeFloor - h - 64f, SeTagW, 56, SePaper, "Forme"); UiKit.InkOutline(p.tag.gameObject, 4f); p.name = LiveFit(FairTxt(p.tag.transform, "", 5, 1, SeTagW - 10f, 54, 32, UiKit.Ink), 9f, true); p.tag.gameObject.SetActive(false);
            p.free = FairBox(world, lx - 91f, 372, SeTagW, 56, UiKit.Hex(0xa9c8a0), "Libre"); UiKit.InkOutline(p.free.gameObject, 4f); LiveFit(FairTxt(p.free.transform, "LIBRE !", 5, 1, SeTagW - 10f, 54, 32, UiKit.Ink), 12f, true); p.free.gameObject.SetActive(false);
            for (int i = 0; i < 3; i++) { p.glue[i] = ToyPiece(world, "mini_seau_plume_" + (i == 0 ? 0 : 3 - i), x - (i == 0 ? 143f : i == 1 ? 37f : 89f), i == 0 ? 361 : i == 1 ? 327 : 401, 50, 78); if (p.glue[i] == null) continue; LiveTurn(p.glue[i], i == 0 ? -34f : i == 1 ? 29f : 9f); p.glue[i].enabled = false; }
            p.pour = LiveMask(world, "Colle", x - 200f, 178, 280, 392); p.flow = ToyPiece(p.pour, "mini_seau_coulee", 24, 0, 232, 392); p.pour.gameObject.SetActive(false);
            return p;
        }

        private void SePose(SePost p, float now, SeLook o)
        {
            if (p.glow.enabled != o.aim) p.glow.enabled = o.aim;
            SeSwap(p.bucket, o.pour > 0.45f ? "mini_seau_seau_1" : "mini_seau_seau_0"); if (p.bucket != null) LiveTurn(p.bucket, o.lean);
            // lui, ou lui couvert de plumes
            float since = o.pour - 0.5f; bool coat = since > 0f && p.coat != null; if (p.coat != null && p.coat.enabled != coat) p.coat.enabled = coat;
            if (coat) { float q = Mathf.Clamp01(since / 0.35f), z = 1f + 0.22f * Mathf.Sin(q * Mathf.PI * 2f) * (1f - q); p.coat.transform.localScale = new Vector3(2f - z, z, 1f); }
            if (p.hero != null) { if (p.hero.enabled == coat) p.hero.enabled = !coat; LivePut(p.hero, p.x - 60f, 552f - o.hop); }
            foreach (Image g in p.glue) if (g != null && g.enabled != o.glued) g.enabled = o.glued;
            if (p.chain != null && p.chain.enabled == o.free) p.chain.enabled = !o.free;
            for (int i = 0; i < p.small.Length; i++) { SeSwap(p.small[i], i < o.open ? "mini_seau_petit_1" : "mini_seau_petit_0"); if (p.small[i] != null) LiveTurn(p.small[i], 2.9f * Mathf.Sin(now * 2f + i + p.seat)); }

            // le grand cadenas : celui qui vient de s'ouvrir tombe, puis le suivant arrive ; plus de cadenas : « LIBRE ! »
            bool falls = o.drop < 1f, done = o.free && !falls; if (p.free.gameObject.activeSelf != done) { p.free.gameObject.SetActive(done); p.pad.gameObject.SetActive(!done); }
            int shape = falls ? o.old : o.shape; bool named = !falls && !done && shape >= 0; if (p.tag.gameObject.activeSelf != named) p.tag.gameObject.SetActive(named);
            if (shape != p.shown) { p.shown = shape; SeSwap(p.shape, shape >= 0 ? "mini_seau_forme_" + shape : "mini_seau_serrure"); if (shape >= 0) LocText.PutShown(p.name, SeName(shape)); }
            if (named && p.red != o.red) { p.red = o.red; p.tag.color = o.red ? LiveRed : SePaper; p.name.color = o.red ? UiKit.Cream : UiKit.Ink; }
            if (!done)
            {
                SeSwap(p.pic, falls ? "mini_seau_cadenas_1" : "mini_seau_cadenas_0"); float t = falls ? Mathf.Max(0f, o.drop - 0.5f) * 2f : 0f, h = p.pad.sizeDelta.y, up = falls ? -16f * Mathf.Sin(Mathf.Min(1f, o.drop * 3f) * Mathf.PI) + 250f * t * t : 0f;
                LivePut(p.pad, p.x + 101f + 26f * t + (falls ? 0f : 11f * o.shake * Mathf.Sin(now * 60f)), SeFloor - h * 0.5f + up); LiveTurn(p.pad, falls ? 52f * t : 1.15f * Mathf.Sin(now * 1.7f + p.seat)); p.veil.alpha = 1f - Mathf.Clamp01((t - 0.7f) / 0.3f);
                p.pad.localScale = Vector3.one * (falls ? o.drop < 0.2f ? 1f + 0.25f * Mathf.Sin(o.drop * 5f * Mathf.PI) : 1f : (o.aim ? 1.12f : 1f) * (0.4f + 0.6f * SeBounce(o.fresh)));
            }

            // la colle : elle descend, reste un instant, puis finit de couler
            bool wet = o.pour > 0.2f && o.pour < 1.15f; if (p.pour.gameObject.activeSelf != wet) p.pour.gameObject.SetActive(wet); if (!wet) return;
            float a = Mathf.Clamp01((o.pour - 0.2f) / 0.28f), b = Mathf.Clamp01((o.pour - 0.75f) / 0.4f), tall = 392f * (a - b); p.pour.sizeDelta = new Vector2(280f, tall); LivePut(p.pour, p.x - 60f, 178f + 392f * b + tall * 0.5f); if (p.flow != null) LivePut(p.flow, 140f, 196f - 392f * b);
        }

        /// <summary>La marionnette à la télé : 0 calme, 1 elle rit, 2 elle est fâchée, 3 elle boude, de dos.</summary>
        private Action<float, int> SeScreen(RectTransform world)
        {
            RectTransform pane = LiveMask(world, "Écran", 86, 640, 270, 220); Image doll = ToyPiece(pane, "mini_seau_marionnette_0", 0, 0, 270, 220), lines = ToyPiece(pane, "mini_garde_lignes", 0, 0, 450, 278); int shown = 0; float at = -10f;
            return (now, face) =>
            {
                if (face != shown) { shown = face; at = now; SeSwap(doll, "mini_seau_marionnette_" + face); }
                if (doll != null) LivePut(doll, 135f, 110f + 3f * Mathf.Sin(now * (face == 1 ? 24f : 2.2f))); if (lines != null) { LivePut(lines, 225f, 139f + 6f * Mathf.Sin(now * 3f)); LiveShow(lines, now - at < 0.15f ? 0.85f : 0.3f); }
            };
        }

        private Image SePaw(RectTransform world)
        {
            string hero = FairHero(); return ToyPiece(world, "mini_ouija_patte_" + hero, 0, 0, 220, 289, hero == "serpent" ? 0.45f : 0.5f, 0.13f);
        }

        private static void SePawAt(Image paw, float x, float y) { if (paw == null) return; LivePut(paw, x, y); LiveTurn(paw, Mathf.Clamp((x - 960f) * 0.023f, -23f, 23f)); }

        /// <summary>À la consigne, toute la partie en trois secondes et demie : mon voisin crie sa forme, ma patte sort la clé de ma baignoire et la lui apporte, son cadenas saute.</summary>
        private void SeTeaser(RectTransform world, F.FlowView f)
        {
            List<F.SeatV> seats = f.seats.OrderBy(s => s.player).ToList(); int me = Mathf.Max(0, seats.FindIndex(s => _v != null && s.player == _v.playerId));
            string Hero(int i) => seats.Count == 0 ? "rat" : Deck.Authority.ArcanaAuthority.ToArcana(seats[(me + i) % seats.Count].classId);
            float door = SeDoorX(4); ToyPiece(world, "mini_seau_porte_0", door - 88f, 196, 176, 350); for (int i = 0; i < 3; i++) ToyPiece(world, "mini_seau_verrou", door + 25f, 247f + 84f * i, 74, 30);
            SePost mine = SeStation(world, 0, 4, Hero(0), true), other = SeStation(world, 1, 4, Hero(1), false); ToyPiece(world, "mini_seau_robinet", 880, 520, 160, 80); Action<float, int> tv = SeScreen(world);
            Image bubble = ToyPiece(world, "mini_bulle", 698, 256, 264, 66, 40f / 264f, 1f); if (bubble != null) LiveFit(FairTxt(bubble.transform, "L'ÉTOILE !", 10, 3, 244, 42, 28, UiKit.Ink), 11f, true);
            SeDraw(world, 0, 560, 800); SeDraw(world, 1, 780, 690); SeDraw(world, 11, 930, 840); SeDraw(world, 8, 1060, 720); ToyPiece(world, "mini_seau_bord", 416, 900, 1088, 90); Image key = SeDraw(world, F.LiveSeau.KeyKind + 4), paw = SePaw(world);
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return; float t = Mathf.Repeat(now, 3.6f), u = EtSmooth((t - 0.9f) / 1.1f), x = Mathf.Lerp(700f, other.x + 101f, u), y = Mathf.Lerp(810f, 420f, u) - 60f * Mathf.Sin(u * Mathf.PI), back = Mathf.Clamp01((t - 2.05f) / 0.5f); bool given = t > 2.05f;
                SePose(mine, now, new SeLook { shape = 5, drop = 1f, fresh = 1f, pour = -1f, lean = -5f + 2.9f * Mathf.Sin(now * 1.6f) });
                SePose(other, now, new SeLook { open = given ? 1 : 0, shape = -1, old = 4, drop = given ? Mathf.Min(0.45f, (t - 2.05f) / 0.9f) : 1f, fresh = 1f, aim = u > 0.5f && !given, pour = -1f, lean = -5f + 2.9f * Mathf.Sin(now * 1.6f + 1f) });
                tv(now, given ? 2 : 0); if (bubble != null) { bool on = t > 0.25f && !given; if (bubble.gameObject.activeSelf != on) bubble.gameObject.SetActive(on); bubble.transform.localScale = Vector3.one * SeBounce((t - 0.25f) / 0.2f); }
                if (key != null) { if (key.enabled == given) key.enabled = !given; LivePut(key, x, y); LiveTurn(key, 14f * (1f - u)); key.transform.localScale = Vector3.one * Mathf.Lerp(1f, 0.8f, u); } SePawAt(paw, x + 30f * back, y + 60f * back);
            });
        }

        private void SeBuild(RectTransform world, RectTransform top, F.FlowView f)
        {
            List<F.SeatV> seats = f.seats.OrderBy(s => s.player).ToList(); int all = seats.Count, mine = _v != null ? _v.playerId : 0, me = Mathf.Max(0, seats.FindIndex(s => s.player == mine)); float cell = StageW / Mathf.Max(1, all), doorX = SeDoorX(all);
            int At(int player) { for (int s = 0; s < all; s++) if (seats[s].player == player) return s; return -1; }

            // ---- du fond vers le devant : la porte et ses verrous, un par joueur à libérer ; les postes ; la télé ; ma baignoire
            Image door = ToyPiece(world, "mini_seau_porte_0", doorX - 88f, 196, 176, 350); var latch = new Image[Mathf.Max(0, all - 1)]; var latchAt = new float[latch.Length];
            for (int i = 0; i < latch.Length; i++) { latch[i] = ToyPiece(world, "mini_seau_verrou", doorX + 25f, 247f + 84f * i, 74, 30); latchAt[i] = -1f; }
            SePost[] post = seats.Select((s, i) => SeStation(world, i, all, Deck.Authority.ArcanaAuthority.ToArcana(s.classId), i == me)).ToArray(); ToyPiece(world, "mini_seau_robinet", 880, 520, 160, 80); Action<float, int> tv = SeScreen(world);
            RectTransform tub = UiKit.Rect("Ma baignoire", world); PlaceTL(tub, 0, 0, StageW, StageH); ToyPiece(world, "mini_seau_bord", 416, 900, 1088, 90); RectTransform air = UiKit.Rect("En l'air", world); PlaceTL(air, 0, 0, StageW, StageH);
            Image shade = SeDraw(world, 0), carry = SeDraw(world, 0), paw = SePaw(world); if (shade != null) { shade.color = new Color(0.1f, 0.08f, 0.14f, 0.3f); shade.enabled = false; } if (carry != null) carry.enabled = false; if (paw != null) paw.enabled = false;
            var stuck = new Image[3]; if (paw != null) for (int i = 0; i < 3; i++) { stuck[i] = ToyPiece(paw.transform, "mini_seau_plume_" + i, i == 0 ? 48f : i == 1 ? 114f : 84f, i == 0 ? 14 : i == 1 ? 28 : -24, 56, 88); if (stuck[i] == null) continue; LiveTurn(stuck[i], i == 0 ? -40f : i == 1 ? 34f : 6f); stuck[i].enabled = false; }
            LiveTimer(top, doorX, 148); TextMeshProUGUI late = LiveOutlined(FairTxt(top, "-3 S", doorX + 66f, 120, 120, 60, 40, SeHot)); late.enabled = false;
            Image sticky = FairBox(top, 0, 0, 260, 40, SePaper, "Colle"); UiKit.InkOutline(sticky.gameObject, 4f); LiveFit(FairTxt(sticky.transform, "TA PATTE COLLE !", 4, 0, 252, 40, 24, LiveRed), 10f, true); sticky.gameObject.SetActive(false);

            float[] Far() { var a = new float[all]; for (int i = 0; i < all; i++) a[i] = -100f; return a; }
            float[] openAt = Far(), wrongAt = Far(), freeAt = Far(); var old = new int[all]; var things = new Dictionary<int, SeThing>(); var flies = new Dictionary<int, SeFly>(); var falls = new List<SeFall>(); Image[] plume = null;
            int max = -1, held = -1, hover = -1, order = 0, tick = 0, mood = 0; float heldAt = 0f, fromX = 0f, fromY = 0f, sentX = 960f, sentY = 700f, sentA = 0f, moodTo = -1f, lateAt = -100f, creakAt = -1f, overAt = -1f; bool shook = false;
            _mapAnim.Add((now, st) =>
            {
                if (_lv == null || world == null) return;
                F.SeauV m = _lv.seau; if (m.open.Count == 0) return; bool over = _lv.over, play = !over && _liveT >= 0f, glued = !over && mine < m.glue.Count && m.glue[mine] > 0f; int level = _lv.level; float mx = _fairMx, my = _fairMy; tick++;
                if (over && overAt < 0f) overAt = now; float w = over ? now - overAt : -1f; int Open(int s) { int p = seats[s].player; return p < m.open.Count ? m.open[p] : 0; }

                // une clé vient d'arriver : le cadenas saute, ou la marionnette rit
                if (LiveNew(0, m.stamp) && At(m.stampSeat) >= 0)
                {
                    int s = At(m.stampSeat); float word = post[s].x + (s < all * 0.5f ? -80f : 135f);   // le mot saute au-dessus de ce poste, sans passer sur l'heure
                    if (m.stampKind == 1)
                    {
                        openAt[s] = now; old[s] = m.stampShape; mood = 2; moodTo = now + 1.3f; Sfx.Play("mini_seau_ouvre", 0.9f, 0.95f + 0.05f * Open(s));
                        if (Open(s) >= m.locks) { freeAt[s] = now; if (m.freed > 0 && m.freed <= latch.Length) latchAt[m.freed - 1] = now + 0.35f; LivePop(word, 195f, "LIBRE !", UiKit.Ochre); }
                    }
                    else { wrongAt[s] = lateAt = now; mood = 1; moodTo = now + 2.2f; LiveShake(12f); LivePop(word, 195f, "RATÉ !", SeHot); Sfx.Play("mini_seau_rate", 0.95f); Sfx.Play("mini_seau_colle", 0.8f, 1f, 0.15f); }
                }

                // les seaux penchent, grincent, et finissent par se renverser sur ceux qui restent, l'un après l'autre
                float gone = Mathf.Clamp01(1f - _lv.left / F.LiveSeau.Seconds); bool scare = play && _lv.left < 10f; if (creakAt < 0f) creakAt = now + 5f;
                if (play && now > creakAt) { creakAt = now + (scare ? 1.6f : 7f); Sfx.Play("mini_seau_grince", scare ? 0.4f : 0.25f, 0.85f + 0.2f * Mathf.Repeat(now, 1f)); }
                int aim = play && held >= 0 && my < F.LiveSeau.Line ? Mathf.Clamp((int)(mx / cell), 0, all - 1) : -1, wet = 0;
                for (int s = 0; s < all; s++)
                {
                    int p = seats[s].player, open = Open(s); bool free = open >= m.locks; float pour = over && !free ? w - 0.35f - 0.22f * wet++ : -1f, wrong = now - wrongAt[s], loose = now - freeAt[s];
                    SePose(post[s], now, new SeLook
                    {
                        open = open, free = free, shape = p < m.shapes.Count ? m.shapes[p] : -1, old = old[s], red = s != me || wrong < 4f, aim = aim == s && s != me, glued = !over && p < m.glue.Count && m.glue[p] > 0f, pour = pour,
                        drop = (now - openAt[s]) / 0.62f, fresh = (now - openAt[s] - 0.62f) / 0.3f, shake = Mathf.Clamp01(1f - wrong / 0.6f), hop = !free ? 0f : over ? 26f * Mathf.Abs(Mathf.Sin(now * 5f + s)) : 22f * Mathf.Abs(Mathf.Sin(loose * 6f)) * Mathf.Clamp01(1.6f - loose),
                        lean = pour >= 0f ? -Mathf.Lerp(26f, 122f, SeBounce(pour / 0.3f)) : (free ? 0f : -3f - 23f * gone) + 1.1f * Mathf.Sin(now * 1.3f + s * 2f) + (scare && !free ? 2f * Mathf.Sin(now * 38f + s) : 0f)
                    });
                }
                if (over && wet > 0 && !shook && w > 0.7f) { shook = true; LiveShake(22f); }
                tv(now, over && w > 0.6f ? level == 2 ? 3 : level == 1 ? 2 : 1 : now < moodTo ? mood : 0);
                bool ajar = over && level == 2 && w > 0.5f; SeSwap(door, ajar ? "mini_seau_porte_1" : "mini_seau_porte_0");
                for (int i = 0; i < latch.Length; i++)
                {
                    if (latch[i] == null) continue; if (i < m.freed && latchAt[i] < 0f) latchAt[i] = now - 10f; float t = latchAt[i] < 0f ? -1f : now - latchAt[i]; bool there = !ajar && t < 0.7f; if (latch[i].enabled != there) latch[i].enabled = there;
                    if (there && t > 0f) { LivePut(latch[i], doorX + 62f + 60f * t, 262f + 84f * i - 160f * t + 900f * t * t); LiveTurn(latch[i], 286f * t); }
                }

                // ---- ma baignoire, du fond vers le dessus : ce que l'hôte dit, corrigé de ce que ma patte vient de faire
                int known = max, drops = 0, sum = 17;
                for (int i = 0; i + 4 < m.tub.Count; i += 5)
                {
                    int id = m.tub[i]; sum = sum * 31 + id;
                    if (!things.TryGetValue(id, out SeThing t))
                    {
                        t = new SeThing { kind = m.tub[i + 1], angle = m.tub[i + 4], rain = known >= 0 && id > known, at = known < 0 ? now - 10f : now, splash = known < 0 }; if (t.rain) t.at += 0.12f * drops++;
                        t.im = SeDraw(tub, t.kind); if (t.im != null) LiveTurn(t.im, t.angle); things[id] = t; if (id > max) max = id;
                    }
                    t.tick = tick; t.x = m.tub[i + 2]; t.y = m.tub[i + 3];
                    if (t.wait > now) { if (m.hold != id && Mathf.Abs(t.x - t.rx) < 3f && Mathf.Abs(t.y - t.ry) < 3f) t.wait = 0f; else { t.x = t.rx; t.y = t.ry; } }
                    if (t.im == null) continue; float age = now - t.at, y = t.y, swell = 1f; bool show = id != held && t.gone < now && age >= 0f; if (t.im.enabled != show) t.im.enabled = show; if (!show) continue;
                    if (age < 0.7f)
                    {
                        float land = t.rain ? 0.36f : 0.16f; y = t.rain ? Mathf.Lerp(-160f, y, Mathf.Pow(Mathf.Clamp01(age / land), 2f)) : Mathf.Lerp(600f, y, EtSmooth(age / land));
                        if (age > land) { swell = 1f + 0.12f * Mathf.Sin(Mathf.Clamp01((age - land) / 0.25f) * Mathf.PI); if (!t.splash) { t.splash = true; Sfx.Play("mini_seau_plouf", 0.45f, 0.85f + 0.03f * (id * 7 % 10)); } }
                    }
                    else y += 1.6f * Mathf.Sin(now * 1.6f + id);
                    LivePut(t.im, t.x, y); t.im.transform.localScale = Vector3.one * (id == hover && play && held < 0 && !glued ? swell * 1.07f : swell);
                }
                if (things.Count * 5 > m.tub.Count) foreach (int id in things.Where(k => k.Value.tick != tick).Select(k => k.Key).ToList()) { if (things[id].im != null) Destroy(things[id].im.gameObject); things.Remove(id); }
                if (sum != order) { order = sum; int at = 0; for (int i = 0; i + 4 < m.tub.Count; i += 5) if (things.TryGetValue(m.tub[i], out SeThing t) && t.im != null) t.im.transform.SetSiblingIndex(at++); }
                hover = -1; for (int i = m.tub.Count - 5; i >= 0 && hover < 0; i -= 5) if (things.TryGetValue(m.tub[i], out SeThing t) && t.gone < now && now - t.at > 0.3f && F.LiveSeau.On(t.kind, t.x, t.y, t.angle, mx, my)) hover = m.tub[i];

                // ---- ce que je tiens, et ma patte
                if (held >= 0 && (!things.ContainsKey(held) || (now - heldAt > 0.6f && m.hold != held))) held = -1;   // l'hôte a dit non
                if (held >= 0 && (!play || glued || !_fairHeld))
                {
                    SeThing t = things[held]; bool key = t.kind >= F.LiveSeau.KeyKind, inside = mx > F.LiveSeau.EdgeX0 && mx < F.LiveSeau.EdgeX1 && my > F.LiveSeau.EdgeY0 && my < F.LiveSeau.EdgeY1;
                    if (play && !glued)
                    {
                        bool send = aim >= 0 && aim != me; _liveAct = send ? F.LiveSeau.Throw + seats[aim].player : F.LiveSeau.Drop; t.rx = mx; t.ry = my; t.wait = now + 0.8f; if (send) { sentX = mx; sentY = my; sentA = t.angle; }
                        else if (key) { t.rx = Mathf.Clamp(mx, 120f, 1800f); t.ry = Mathf.Clamp(my, F.LiveSeau.Line + 60f, 940f); }   // une clé ne se perd pas : elle reste par terre, à portée
                        else if (!inside)
                        {
                            t.gone = now + 0.8f; float side = mx < 960f ? -1f : 1f; falls.Add(new SeFall { im = SeDraw(air, t.kind, mx, my), x = mx, y = my, a = t.angle, vx = (mx - 960f) * 0.5f, va = 220f * side, at = now });
                            Sfx.Play(t.kind == 0 ? "mini_seau_coin" : "mini_seau_jette", t.kind == 0 ? 0.3f : 0.45f, 0.9f + 0.025f * (held * 5 % 10));
                        }
                    }
                    if (t.gone < now && t.im != null) { t.im.enabled = true; LivePut(t.im, play && !glued ? t.rx : t.x, play && !glued ? t.ry : t.y); t.im.transform.SetAsLastSibling(); }   // sans clignoter jusqu'à l'image suivante
                    held = -1;
                }
                else if (play && _fairClick && held < 0 && !glued && hover >= 0)
                {
                    held = hover; heldAt = now; SeThing t = things[held]; fromX = t.x; fromY = t.y; t.wait = 0f; _liveAct = F.LiveSeau.Grab + held; Sfx.Play("mini_seau_prise", 0.4f, 0.9f + 0.02f * (held * 3 % 10));
                    foreach (Image im in new[] { shade, carry }) { if (im == null) continue; SeSwap(im, SePic(t.kind)); im.rectTransform.sizeDelta = new Vector2(F.LiveSeau.WidthOf(t.kind), F.LiveSeau.HeightOf(t.kind)); LiveTurn(im, t.angle); im.transform.localScale = Vector3.one * 1.06f; }
                }
                bool full = held >= 0; if (carry != null) { if (carry.enabled != full) carry.enabled = shade.enabled = full; if (full) { float u = Mathf.Clamp01((now - heldAt) / 0.08f); LivePut(carry, Mathf.Lerp(fromX, mx, u), Mathf.Lerp(fromY, my, u)); LivePut(shade, Mathf.Lerp(fromX, mx, u) + 6f, Mathf.Lerp(fromY, my, u) + 12f); if (things[held].im != null) things[held].im.enabled = false; } }
                if (paw != null) { if (paw.enabled != play) paw.enabled = play; SePawAt(paw, mx, my); foreach (Image q in stuck) if (q != null && q.enabled != (glued && play)) q.enabled = glued && play; }
                if (sticky.gameObject.activeSelf != (glued && play)) sticky.gameObject.SetActive(glued && play); LivePut(sticky, Mathf.Clamp(mx, 140f, 1780f), Mathf.Min(my + 170f, 950f));
                float ago = now - lateAt; late.enabled = play && ago < 1.4f; if (late.enabled) LivePut(late, doorX + 126f, 150f - 26f * ago);
                // clic droit : sur une clé, « j'ai celle-là » ; ailleurs, la forme qu'il me faut
                if (play && _liveRight) { int id = full ? held : hover; _liveAct = id >= 0 && things.TryGetValue(id, out SeThing t) && t.kind >= F.LiveSeau.KeyKind ? F.LiveSeau.Have + id : F.LiveSeau.Need; }

                // ---- ce qui vole d'un poste à l'autre ; une mauvaise clé revient ; un canard reçu sur la tête tombe par terre
                foreach (F.SeauFlyV v in m.flights)
                {
                    int from = At(v.from), to = At(v.to); if (from < 0 || to < 0) continue; bool own = v.from == mine, key = v.kind >= F.LiveSeau.KeyKind;
                    if (!flies.TryGetValue(v.serial, out SeFly y)) { flies[v.serial] = y = new SeFly { kind = v.kind, im = SeDraw(air, v.kind), x0 = own ? sentX : post[from].x - 60f, y0 = own ? sentY : 380f, a0 = own ? sentA : 0f }; Sfx.Play("mini_seau_lance", 0.6f, 0.95f + 0.07f * from); }
                    y.tick = tick; float u = v.u; foreach (F.SeauFlyV o in _lvOld.seau.flights) if (o.serial == v.serial && o.back == v.back) u = Mathf.Lerp(o.u, v.u, _lvK); if (y.im == null) continue;
                    float lx = post[to].x + 101f, ax = v.back ? lx : y.x0, ay = v.back ? 410f : y.y0, bx = v.back ? own ? 960f : post[from].x - 60f : key ? lx : post[to].x - 60f, by = v.back ? own ? 620f : 400f : key ? 410f : 310f;
                    y.x = Mathf.Lerp(ax, bx, u); y.y = Mathf.Lerp(ay, by, u) - (own && !v.back ? 70f : 170f) * Mathf.Sin(u * Mathf.PI); y.a = y.a0 * (1f - u) + (v.back ? -360f : 360f) * u;
                    LivePut(y.im, y.x, y.y); LiveTurn(y.im, y.a); y.im.transform.localScale = Vector3.one * (v.back ? Mathf.Lerp(0.5f, own ? 1f : 0.35f, u) : Mathf.Lerp(own ? 1f : 0.62f, 0.45f, u));
                }
                if (flies.Count > m.flights.Count) foreach (int id in flies.Where(k => k.Value.tick != tick).Select(k => k.Key).ToList())
                {
                    SeFly y = flies[id]; flies.Remove(id); if (y.im == null) continue; if (y.kind >= F.LiveSeau.KeyKind) { Destroy(y.im.gameObject); continue; }
                    falls.Add(new SeFall { im = y.im, x = y.x, y = y.y, a = y.a, vx = 90f, va = 260f, at = now }); Sfx.Play(y.kind == 0 ? "mini_seau_coin" : "mini_seau_jette", y.kind == 0 ? 0.35f : 0.5f, 1.15f);
                }
                for (int i = falls.Count - 1; i >= 0; i--) { SeFall q = falls[i]; float t = now - q.at; if (q.im == null || t > 1.2f) { if (q.im != null) Destroy(q.im.gameObject); falls.RemoveAt(i); continue; } LivePut(q.im, q.x + q.vx * t, q.y - 120f * t + 1500f * t * t); LiveTurn(q.im, q.a + q.va * t); }

                // ---- des plumes partout
                if (!over || wet == 0) return; if (plume == null) { plume = new Image[wet * 9]; for (int i = 0; i < plume.Length; i++) plume[i] = ToyPiece(air, "mini_seau_plume_" + i % 3, 0, 0, 42, 66); }
                for (int s = 0, k = 0; s < all && k * 9 < plume.Length; s++)
                {
                    if (Open(s) >= m.locks) continue;
                    for (int i = 0; i < 9; i++) { Image q = plume[k * 9 + i]; if (q == null) continue; float t = w - 0.85f - 0.22f * k - 0.05f * i; LiveShow(q, t < 0f ? 0f : Mathf.Clamp01(3f - t)); if (!q.enabled) continue; LivePut(q, post[s].x - 60f + (i - 4) * 34f * Mathf.Min(1f, t * 2.4f) + 26f * Mathf.Sin(t * 2.6f + i * 1.9f), 330f - 150f * Mathf.Sin(Mathf.Min(1f, t * 1.7f) * Mathf.PI) + 92f * t * (1f + i % 3 * 0.25f)); LiveTurn(q, 52f * Mathf.Sin(t * 2.6f + i)); }
                    k++;
                }
            });
        }
    }
}
