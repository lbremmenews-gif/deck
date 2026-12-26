using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// Les mini-jeux du lot 8 : Seau. Au-dessus du cadenas de chaque ami, une étiquette montre la clé qu'il lui faut ; ma baignoire n'est qu'à moi.
    /// Un seul geste, le clic : un objet part par-dessus bord tout de suite ; une clé attend l'hôte, puis vole toute seule vers son cadenas.
    /// Les mesures sont celles de Docs/maquette-vfx/minijeux8.js.
    /// </summary>
    public sealed partial class CombatScreen
    {
        // ================================================================== SEAU

        private const float SeFloor = 474f;   // le bas des grands cadenas
        private const int SeDentier = F.LiveSeau.Dentier, SeSavon = F.LiveSeau.Savon, SeKey = F.LiveSeau.KeyKind;
        private static readonly Color SePaper = UiKit.Hex(0xf1ead7), SeHot = UiKit.Hex(0xf0624a);
        private static float SeDoorX(int all) => all < 4 ? 1240f : 985f;   // entre deux postes

        /// <summary>Un joueur à son poste : le seau au-dessus de lui, la chaîne à son pied, et le cadenas du moment à sa droite.</summary>
        private sealed class SePost
        {
            public float x; public int seat, shown = -9; public bool mine;
            public Image bucket, hero, coat, chain, pic, shape, tag, want, free, flow, teeth; public readonly Image[] small = new Image[F.LiveSeau.Locks];
            public RectTransform pad, pour; public CanvasGroup veil;
        }

        /// <summary>Ce qu'un poste montre. aim : une clé vole vers lui ; drop, 0 à 1 : son cadenas ouvert tombe ; fresh, 0 à 1 : le suivant arrive ; pour : depuis quand son seau bascule (négatif, pas encore).</summary>
        private struct SeLook { public int open, shape, old; public bool free, aim, bitten; public float drop, fresh, lean, hop, pour; }

        /// <summary>Un objet de ma baignoire. x, y : où on le voit ; gx, gy : où l'hôte l'a mis ; gone : jusqu'à quand on le cache, il est parti par-dessus bord ; sent : ma clé attend son départ.</summary>
        private sealed class SeThing { public Image im, ghost; public int kind, angle, tick; public float x, y, fx, fy, gx, gy, at, move = -10f, gone; public bool rain, splash, sent, slid; }
        private sealed class SeFly { public Image im; public int kind, tick; public float x0, y0, a0; }
        private sealed class SeFall { public Image im; public float x, y, a, vx, vy, va, at; public bool melt; }

        private static string SePic(int kind) => kind >= SeKey ? "mini_seau_cle_" + (kind - SeKey) : "mini_seau_objet_" + kind;
        private Image SeDraw(Transform parent, int kind, float x = 0f, float y = 0f) { float w = F.LiveSeau.WidthOf(kind), h = F.LiveSeau.HeightOf(kind); return ToyPiece(parent, SePic(kind), x - w * 0.5f, y - h * 0.5f, w, h); }
        private void SeSwap(Image im, string sprite) { if (im == null) return; Sprite s = FSp(sprite); if (s != null && im.sprite != s) im.sprite = s; }
        private static float SeBounce(float u) { float v = Mathf.Clamp01(u) - 1f; return v * v * (2.70158f * v + 1.70158f) + 1f; }

        private const float SeTagW = 160f, SeTagH = 78f;   // plus large, l'étiquette du troisième poste mordait sur le miroir du mur
        private SePost SeStation(RectTransform world, int s, int all, string hero, bool mine)
        {
            float x = (s + 0.5f) * StageW / Mathf.Max(1, all), k = mine ? 0.86f : 0.72f, w = 140f * k, h = 180f * k, lx = x + 101f; var p = new SePost { x = x, seat = s, mine = mine };
            ToyPiece(world, "mini_seau_noeud", x - 31.5f, 65, 63, 54); ToyPiece(world, "mini_seau_anse", x - 53f, 104, 106, 75); p.bucket = ToyPiece(world, "mini_seau_seau_0", x - 62f, 138, 124, 118, 0.5f, 60f / 190f);
            p.hero = ToyPiece(world, "mini_seau_heros_" + hero, x - 156f, 280, 192, 272, 0.5f, 1f); p.coat = ToyPiece(world, "mini_seau_plumes_" + hero, x - 172f, 235, 224, 320, 0.5f, 317f / 320f); if (p.coat != null) p.coat.enabled = false;
            if (mine) { Image me = FairBox(world, x - 100f, 256, 80, 28, UiKit.Ochre, "Toi"); UiKit.InkOutline(me.gameObject, 3f); LiveFit(FairTxt(me.transform, "TOI", 2, 0, 76, 28, 20, UiKit.Ink), 9f, true); }
            p.chain = ToyPiece(world, "mini_seau_chaine", x + 1f, 473, 166, 38); if (p.chain != null) LiveTurn(p.chain, -1.2f);
            for (int i = 0; i < p.small.Length; i++) p.small[i] = ToyPiece(world, "mini_seau_petit_0", x + 27.5f + 42f * i, 486, 33, 40);
            p.pad = UiKit.Rect("Cadenas", world); PlaceTL(p.pad, lx - w * 0.5f, SeFloor - h, w, h); p.veil = p.pad.gameObject.AddComponent<CanvasGroup>(); p.veil.blocksRaycasts = false; p.veil.interactable = false;
            p.pic = ToyPiece(p.pad, "mini_seau_cadenas_0", 0, 0, w, h); p.shape = ToyPiece(p.pad, "mini_seau_forme_0", 30f * k, 78f * k, 80f * k, 80f * k);
            // la clé qu'il faut à un ami, dessinée comme dans ma baignoire ; la mienne ne m'aide pas : elle est chez les autres
            p.tag = FairBox(world, lx - 91f, SeFloor - h - SeTagH - 8f, SeTagW, SeTagH, SePaper, "Sa clé"); UiKit.InkOutline(p.tag.gameObject, 4f); p.want = ToyPiece(p.tag.transform, "mini_seau_cle_0", 7f, 3f, 146f, 72f); p.tag.gameObject.SetActive(false);
            p.free = FairBox(world, lx - 91f, 372, SeTagW, 56, UiKit.Hex(0xa9c8a0), "Libre"); UiKit.InkOutline(p.free.gameObject, 4f); LiveFit(FairTxt(p.free.transform, "LIBRE !", 5, 1, SeTagW - 10f, 54, 32, UiKit.Ink), 12f, true); p.free.gameObject.SetActive(false);
            p.teeth = ToyPiece(world, "mini_seau_dentier", x - 158f, 424, 109, 81); if (p.teeth != null) p.teeth.enabled = false;
            p.pour = LiveMask(world, "Colle", x - 200f, 178, 280, 392); p.flow = ToyPiece(p.pour, "mini_seau_coulee", 24, 0, 232, 392); p.pour.gameObject.SetActive(false);
            return p;
        }

        private void SePose(SePost p, float now, SeLook o)
        {
            SeSwap(p.bucket, o.pour > 0.45f ? "mini_seau_seau_1" : "mini_seau_seau_0"); if (p.bucket != null) LiveTurn(p.bucket, o.lean);
            // lui, ou lui couvert de plumes ; le dentier pendu à sa patte
            float since = o.pour - 0.5f; bool coat = since > 0f && p.coat != null; if (p.coat != null && p.coat.enabled != coat) p.coat.enabled = coat;
            if (coat) { float q = Mathf.Clamp01(since / 0.35f), z = 1f + 0.22f * Mathf.Sin(q * Mathf.PI * 2f) * (1f - q); p.coat.transform.localScale = new Vector3(2f - z, z, 1f); }
            if (p.hero != null) { if (p.hero.enabled == coat) p.hero.enabled = !coat; LivePut(p.hero, p.x - 60f + (o.bitten ? 5f * Mathf.Sin(now * 48f) : 0f), 552f - o.hop); }
            if (p.teeth != null) { if (p.teeth.enabled != o.bitten) p.teeth.enabled = o.bitten; if (o.bitten) LiveTurn(p.teeth, 14f * Mathf.Sin(now * 31f)); }
            if (p.chain != null && p.chain.enabled == o.free) p.chain.enabled = !o.free;
            for (int i = 0; i < p.small.Length; i++) { SeSwap(p.small[i], i < o.open ? "mini_seau_petit_1" : "mini_seau_petit_0"); if (p.small[i] != null) LiveTurn(p.small[i], 2.9f * Mathf.Sin(now * 2f + i + p.seat)); }

            // le grand cadenas : celui qui vient de s'ouvrir tombe, puis le suivant arrive ; plus de cadenas : « LIBRE ! »
            bool falls = o.drop < 1f, done = o.free && !falls; if (p.free.gameObject.activeSelf != done) { p.free.gameObject.SetActive(done); p.pad.gameObject.SetActive(!done); }
            int shape = falls ? o.old : o.shape; bool wanted = !p.mine && !falls && !done && shape >= 0; if (p.tag.gameObject.activeSelf != wanted) p.tag.gameObject.SetActive(wanted);
            if (shape != p.shown && shape >= 0) { p.shown = shape; SeSwap(p.shape, "mini_seau_forme_" + shape); SeSwap(p.want, "mini_seau_cle_" + shape); }
            if (wanted) p.tag.transform.localScale = Vector3.one * SeBounce(o.fresh);
            if (!done)
            {
                SeSwap(p.pic, falls ? "mini_seau_cadenas_1" : "mini_seau_cadenas_0"); float t = falls ? Mathf.Max(0f, o.drop - 0.5f) * 2f : 0f, h = p.pad.sizeDelta.y, up = falls ? -16f * Mathf.Sin(Mathf.Min(1f, o.drop * 3f) * Mathf.PI) + 250f * t * t : 0f;
                LivePut(p.pad, p.x + 101f + 26f * t, SeFloor - h * 0.5f + up); LiveTurn(p.pad, falls ? 52f * t : 1.15f * Mathf.Sin(now * 1.7f + p.seat)); p.veil.alpha = 1f - Mathf.Clamp01((t - 0.7f) / 0.3f);
                p.pad.localScale = Vector3.one * (falls ? o.drop < 0.2f ? 1f + 0.25f * Mathf.Sin(o.drop * 5f * Mathf.PI) : 1f : (o.aim ? 1.12f + 0.05f * Mathf.Sin(now * 22f) : 1f) * (0.4f + 0.6f * SeBounce(o.fresh)));
            }

            // la colle : elle descend, reste un instant, puis finit de couler
            bool wet = o.pour > 0.2f && o.pour < 1.15f; if (p.pour.gameObject.activeSelf != wet) p.pour.gameObject.SetActive(wet); if (!wet) return;
            float a = Mathf.Clamp01((o.pour - 0.2f) / 0.28f), b = Mathf.Clamp01((o.pour - 0.75f) / 0.4f), tall = 392f * (a - b); p.pour.sizeDelta = new Vector2(280f, tall); LivePut(p.pour, p.x - 60f, 178f + 392f * b + tall * 0.5f); if (p.flow != null) LivePut(p.flow, 140f, 196f - 392f * b);
        }

        /// <summary>À la fin, au-dessus d'un cadenas resté fermé : la clé qui manquait, et les portraits de ceux chez qui elle dormait encore.</summary>
        private RectTransform SeReveal(RectTransform world, SePost p, int shape, List<string> heroes)
        {
            float h = 180f * (p.mine ? 0.86f : 0.72f), tall = SeTagH + 126f; Image box = FairBox(world, p.x + 10f, SeFloor - h - tall - 8f, SeTagW, tall, SePaper, "Où elle dormait"); UiKit.InkOutline(box.gameObject, 4f); ToyPiece(box.transform, "mini_seau_cle_" + shape, 7f, 3f, 146f, 72f);
            LiveFit(FairTxt(box.transform, "ÉTAIT CHEZ", 4, SeTagH - 4f, SeTagW - 8f, 24, 20, LiveRed), 9f, true);
            for (int i = 0; i < heroes.Count; i++)
            {
                RectTransform r = UiKit.Rect("Portrait", box.transform); PlaceTL(r, SeTagW * 0.5f + (i - heroes.Count * 0.5f) * 72f + 4f, SeTagH + 22f, 64, 99); var face = r.gameObject.AddComponent<RawImage>(); face.texture = _art != null ? _art.HeroCard(heroes[i], out _) : null; face.raycastTarget = false; if (face.texture == null) face.color = UiKit.Muted;
            }
            return box.rectTransform;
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

        /// <summary>Un objet jeté : il part vers le haut et le côté, tourne, et retombe hors de l'écran.</summary>
        private static SeFall SeToss(Image im, float x, float y, float a, float now) { float side = x < 960f ? -1f : 1f; return new SeFall { im = im, x = x, y = y, a = a, vx = side * (260f + Mathf.Abs(x - 960f) * 0.9f), vy = -900f, va = side * 330f, at = now }; }

        /// <summary>À la consigne, toute la partie en quatre secondes : l'étiquette de mon voisin montre une clé, ma patte jette l'ours, clique la clé dessous, elle vole, son cadenas saute.</summary>
        private void SeTeaser(RectTransform world, F.FlowView f)
        {
            List<F.SeatV> seats = f.seats.OrderBy(s => s.player).ToList(); int me = Mathf.Max(0, seats.FindIndex(s => _v != null && s.player == _v.playerId));
            string Hero(int i) => seats.Count == 0 ? "rat" : Deck.Authority.ArcanaAuthority.ToArcana(seats[(me + i) % seats.Count].classId);
            float door = SeDoorX(4); ToyPiece(world, "mini_seau_porte_0", door - 88f, 196, 176, 350); for (int i = 0; i < 3; i++) ToyPiece(world, "mini_seau_verrou", door + 25f, 247f + 84f * i, 74, 30);
            SePost mine = SeStation(world, 0, 4, Hero(0), true), other = SeStation(world, 1, 4, Hero(1), false); ToyPiece(world, "mini_seau_robinet", 880, 520, 160, 80); Action<float, int> tv = SeScreen(world);
            SeDraw(world, 0, 560, 812); SeDraw(world, 1, 850, 684); SeDraw(world, 11, 1010, 842); Image key = SeDraw(world, SeKey + 4), bear = SeDraw(world, 8); SeDraw(world, 3, 1080, 720); ToyPiece(world, "mini_seau_bord", 416, 900, 1088, 90); Image tap = LbTap(world), paw = SePaw(world); const float kx = 742f, ky = 790f;
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return; float t = Mathf.Repeat(now - _liveAt, 4.4f), toss = t - 0.7f, u = EtSmooth((t - 1.6f) / 0.75f), open = t - 2.35f; bool thrown = toss > 0f, gone = open > 0f;
                SePose(mine, now, new SeLook { shape = 5, drop = 1f, fresh = 1f, pour = -1f, lean = -5f + 2.9f * Mathf.Sin(now * 1.6f) });
                SePose(other, now, new SeLook { open = gone ? 1 : 0, shape = 4, old = 4, drop = gone ? Mathf.Min(0.45f, open / 0.9f) : 1f, fresh = 1f, aim = u > 0f && !gone, pour = -1f, lean = -5f + 2.9f * Mathf.Sin(now * 1.6f + 1f) });
                tv(now, gone ? 2 : 0);
                if (bear != null) { LivePut(bear, thrown ? 748f - 430f * toss : 748f, thrown ? 772f - 900f * toss + 1300f * toss * toss : 772f); LiveTurn(bear, thrown ? -300f * toss : -8f); LiveShow(bear, 1f - Mathf.Clamp01((toss - 0.6f) / 0.25f)); }
                if (key != null) { if (key.enabled == gone) key.enabled = !gone; LivePut(key, Mathf.Lerp(kx, other.x + 101f, u), Mathf.Lerp(ky, 410f, u) - 90f * Mathf.Sin(u * Mathf.PI)); LiveTurn(key, 12f * (1f - u) + 360f * u); key.transform.localScale = Vector3.one * Mathf.Lerp(thrown ? 1f + 0.06f * Mathf.Sin(now * 8f) : 1f, 0.7f, u); }
                float go = EtSmooth(t / 0.5f), back = EtSmooth((t - 2.6f) / 0.8f), x = Mathf.Lerp(Mathf.Lerp(930f, 752f, go), 930f, back), y = Mathf.Lerp(Mathf.Lerp(900f, 772f, go), 900f, back); if (t > 0.95f && t < 2.6f) { float v = EtSmooth((t - 0.95f) / 0.35f); x = Mathf.Lerp(752f, kx - 40f, v); y = Mathf.Lerp(772f, ky, v); }
                bool second = t > 1.2f; LbTapAt(tap, second ? kx - 40f : 752f, second ? ky : 772f, second ? t - 1.5f : toss); SePawAt(paw, x, y + (t > 0.62f && t < 0.74f || t > 1.42f && t < 1.54f ? 12f : 0f));
            });
        }

        private void SeBuild(RectTransform world, RectTransform top, F.FlowView f)
        {
            List<F.SeatV> seats = f.seats.OrderBy(s => s.player).ToList(); int all = seats.Count, mine = _v != null ? _v.playerId : 0, me = Mathf.Max(0, seats.FindIndex(s => s.player == mine)); float doorX = SeDoorX(all), sackX = doorX - 25f;
            int At(int player) { for (int s = 0; s < all; s++) if (seats[s].player == player) return s; return -1; }

            // ---- du fond vers le devant : la porte et ses verrous, un par joueur à libérer ; les postes ; la télé ; ma baignoire
            Image door = ToyPiece(world, "mini_seau_porte_0", doorX - 88f, 196, 176, 350); var latch = new Image[Mathf.Max(0, all - 1)]; var latchAt = new float[latch.Length];
            for (int i = 0; i < latch.Length; i++) { latch[i] = ToyPiece(world, "mini_seau_verrou", doorX + 25f, 247f + 84f * i, 74, 30); latchAt[i] = -1f; }
            SePost[] post = seats.Select((s, i) => SeStation(world, i, all, Deck.Authority.ArcanaAuthority.ToArcana(s.classId), i == me)).ToArray(); ToyPiece(world, "mini_seau_robinet", 880, 520, 160, 80); Action<float, int> tv = SeScreen(world);
            RectTransform tub = UiKit.Rect("Ma baignoire", world); PlaceTL(tub, 0, 0, StageW, StageH); ToyPiece(world, "mini_seau_bord", 416, 900, 1088, 90); RectTransform air = UiKit.Rect("En l'air", world); PlaceTL(air, 0, 0, StageW, StageH);
            Image sack = ToyPiece(air, "mini_seau_sac", sackX - 96f, 0, 192, 232), paw = SePaw(world), teeth = null; if (sack != null) sack.enabled = false; if (paw != null) { paw.enabled = false; teeth = ToyPiece(paw.transform, "mini_seau_dentier", 32, -34, 156, 116); if (teeth != null) teeth.enabled = false; }
            LiveTimer(top, doorX, 148);

            float[] Far() { var a = new float[all]; for (int i = 0; i < all; i++) a[i] = -100f; return a; }
            float[] openAt = Far(), freeAt = Far(); var old = new int[all]; var hurt = new bool[all]; var shown = new RectTransform[all]; var things = new Dictionary<int, SeThing>(); var flies = new Dictionary<int, SeFly>(); var falls = new List<SeFall>(); var sent = new Dictionary<int, Vector3>(); Image[] plume = null;
            int max = -1, hover = -1, order = 0, tick = 0, mood = 0; float moodTo = -1f, creakAt = -1f, overAt = -1f, sackAt = -10f, bitAt = -10f, tapAt = -10f; bool shook = false, wasBitten = false;
            _mapAnim.Add((now, st) =>
            {
                if (_lv == null || world == null) return;
                F.SeauV m = _lv.seau; if (m.open.Count == 0) return; bool over = _lv.over, play = !over && _liveT >= 0f, bitten = !over && (now - bitAt < 0.4f || mine < m.bite.Count && m.bite[mine] > 0f); int level = _lv.level; float mx = _fairMx, my = _fairMy; tick++;
                if (over && overAt < 0f) overAt = now; float w = over ? now - overAt : -1f; int Open(int s) { int p = seats[s].player; return p < m.open.Count ? m.open[p] : 0; }

                // une clé vient d'arriver : le cadenas saute, et la marionnette râle
                if (LiveNew(0, m.stamp) && At(m.stampSeat) >= 0)
                {
                    int s = At(m.stampSeat); openAt[s] = now; old[s] = m.stampShape; mood = 2; moodTo = now + 1.3f; Sfx.Play("mini_seau_ouvre", 0.9f, 0.95f + 0.05f * Open(s));
                    if (Open(s) >= m.locks) { freeAt[s] = now; if (m.freed > 0 && m.freed <= latch.Length) latchAt[m.freed - 1] = now + 0.35f; LivePop(post[s].x + (s < all * 0.5f ? -80f : 135f), 195f, "LIBRE !", UiKit.Ochre); }   // sans passer sur l'heure
                }

                // les seaux penchent, grincent, et finissent par se renverser sur ceux qui restent, l'un après l'autre
                float gone = Mathf.Clamp01(1f - _lv.left / F.LiveSeau.Seconds); bool scare = play && _lv.left < 10f; if (creakAt < 0f) creakAt = now + 5f; int wet = 0;
                if (play && now > creakAt) { creakAt = now + (scare ? 1.6f : 7f); Sfx.Play("mini_seau_grince", scare ? 0.4f : 0.25f, 0.85f + 0.2f * Mathf.Repeat(now, 1f)); }
                for (int s = 0; s < all; s++)
                {
                    int p = seats[s].player, open = Open(s); bool free = open >= m.locks, pain = !over && (s == me ? bitten : p < m.bite.Count && m.bite[p] > 0f); float pour = over && !free ? w - 0.35f - 0.22f * wet++ : -1f, loose = now - freeAt[s];
                    if (pain && !hurt[s] && s != me) Sfx.Play("mini_seau_mord", 0.3f, 1.1f); hurt[s] = pain;
                    SePose(post[s], now, new SeLook
                    {
                        open = open, free = free, shape = p < m.shapes.Count ? m.shapes[p] : -1, old = old[s], aim = !over && m.flights.Any(v => v.to == p), bitten = pain, pour = pour,
                        drop = (now - openAt[s]) / 0.62f, fresh = (now - openAt[s] - 0.62f) / 0.3f, hop = !free ? 0f : over ? 26f * Mathf.Abs(Mathf.Sin(now * 5f + s)) : 22f * Mathf.Abs(Mathf.Sin(loose * 6f)) * Mathf.Clamp01(1.6f - loose),
                        lean = pour >= 0f ? -Mathf.Lerp(26f, 122f, SeBounce(pour / 0.3f)) : (free ? 0f : -3f - 23f * gone) + 1.1f * Mathf.Sin(now * 1.3f + s * 2f) + (scare && !free ? 2f * Mathf.Sin(now * 38f + s) : 0f)
                    });
                    // chez qui dormait la clé qui manque
                    if (!over || free || p >= m.keep.Count || p >= m.shapes.Count || m.shapes[p] < 0 || w < 1.1f) continue;
                    if (shown[s] == null) { shown[s] = SeReveal(world, post[s], m.shapes[p], seats.Where(q => (m.keep[p] >> q.player & 1) == 1).Select(q => q.classId).ToList()); post[s].tag.enabled = false; if (post[s].want != null) post[s].want.enabled = false; Sfx.Play("mini_seau_prise", 0.5f, 0.8f + 0.08f * s); }
                    shown[s].localScale = Vector3.one * SeBounce((w - 1.1f) / 0.25f);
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
                    int id = m.tub[i]; sum = sum * 31 + id; float hx = m.tub[i + 2], hy = m.tub[i + 3];
                    if (!things.TryGetValue(id, out SeThing t))
                    {
                        t = new SeThing { kind = m.tub[i + 1], angle = m.tub[i + 4], x = hx, y = hy, fx = hx, fy = hy, gx = hx, gy = hy, rain = known >= 0 && id > known, at = known < 0 ? now - 10f : now, splash = known < 0 };
                        if (t.rain) { if (now - sackAt > 1.4f) { sackAt = now; Sfx.Play("mini_seau_sac", 0.8f); } t.at = now + 0.26f + 0.035f * drops++; }
                        t.im = SeDraw(tub, t.kind); if (t.im != null) LiveTurn(t.im, t.angle); if (m.xray && t.kind >= SeKey) t.ghost = SeDraw(air, t.kind); if (t.ghost != null) { t.ghost.transform.SetAsFirstSibling(); LiveTurn(t.ghost, t.angle); } things[id] = t; if (id > max) max = id;
                    }
                    t.tick = tick; float age = now - t.at;
                    // le dentier a sauté, le savon a filé : l'image y va
                    if (Mathf.Abs(hx - t.gx) > 2f || Mathf.Abs(hy - t.gy) > 2f) { t.fx = t.x; t.fy = t.y; t.gx = hx; t.gy = hy; t.move = now; if (t.kind == SeDentier && play) Sfx.Play("mini_seau_dents", 0.3f, 0.95f + 0.02f * (id % 6)); }
                    float go = Mathf.Clamp01((now - t.move) / (t.kind == SeSavon ? 0.38f : 0.3f)), swell = 1f; t.x = Mathf.Lerp(t.fx, t.gx, EtSmooth(go)); t.y = Mathf.Lerp(t.fy, t.gy, EtSmooth(go)) - (t.kind == SeDentier ? 86f * Mathf.Sin(go * Mathf.PI) : 0f);
                    bool show = t.gone < now && age >= 0f; if (t.ghost != null) { bool peek = play && age > 0.5f && !t.sent; if (t.ghost.enabled != peek) t.ghost.enabled = peek; LivePut(t.ghost, t.x, t.y); t.ghost.color = new Color(1f, 0.42f, 0.36f, 0.42f + 0.16f * Mathf.Sin(now * 5f)); }
                    if (t.im == null) continue; if (t.im.enabled != show) t.im.enabled = show; if (!show) continue; float px = t.x, py = t.y;
                    if (t.rain && age < 0.6f)
                    {
                        float land = Mathf.Clamp01(age / 0.32f); px = Mathf.Lerp(sackX, t.x, land); py = Mathf.Lerp(452f, t.y, land * land); swell = Mathf.Lerp(0.55f, 1f, land); LiveTurn(t.im, t.angle + 300f * (1f - land));
                        if (land >= 1f) { swell = 1f + 0.12f * Mathf.Sin(Mathf.Clamp01((age - 0.32f) / 0.25f) * Mathf.PI); if (!t.splash) { t.splash = true; if (id % 3 == 0) Sfx.Play("mini_seau_plouf", 0.4f, 0.85f + 0.03f * (id * 7 % 10)); } }
                    }
                    else py += 1.6f * Mathf.Sin(now * 1.6f + id);
                    if (t.kind == SeDentier) { SeSwap(t.im, Mathf.Repeat(now * (go < 1f ? 9f : 2.6f) + id * 0.37f, 1f) < 0.5f ? "mini_seau_dentier" : "mini_seau_objet_5"); LiveTurn(t.im, t.angle * 0.4f + 12f * Mathf.Sin(go * Mathf.PI * 2f)); }
                    // une clé qu'on voit bat comme un cœur : c'est elle qu'on cherche
                    if (t.kind >= SeKey) { float a = t.angle * Mathf.Deg2Rad; bool clear = F.LiveSeau.Top(m.tub, hx - 48f * Mathf.Cos(a), hy - 48f * Mathf.Sin(a)) == id; swell *= t.sent ? 1.25f : clear && play ? 1.05f + 0.06f * Mathf.Sin(now * 9f) : 1f; }
                    LivePut(t.im, px, py); t.im.transform.localScale = Vector3.one * (id == hover && play && !bitten ? swell * 1.07f : swell);
                }
                if (things.Count * 5 > m.tub.Count) foreach (int id in things.Where(k => k.Value.tick != tick).Select(k => k.Key).ToList())
                {
                    SeThing t = things[id]; things.Remove(id); if (t.ghost != null) Destroy(t.ghost.gameObject); if (t.im == null) continue;
                    if (t.kind >= SeKey && !t.sent) { t.im.enabled = true; falls.Add(new SeFall { im = t.im, x = t.x, y = t.y, a = t.angle, at = now, melt = true }); } else Destroy(t.im.gameObject);   // un autre a lancé la même : la mienne fond
                }
                if (sum != order) { order = sum; int at = 0; for (int i = 0; i + 4 < m.tub.Count; i += 5) if (things.TryGetValue(m.tub[i], out SeThing t) && t.im != null) t.im.transform.SetSiblingIndex(at++); }
                hover = -1; for (int i = m.tub.Count - 5; i >= 0 && hover < 0; i -= 5) if (things.TryGetValue(m.tub[i], out SeThing t) && t.gone < now && !t.sent && now - t.at > 0.3f && F.LiveSeau.On(t.kind, t.x, t.y, t.angle, mx, my)) hover = m.tub[i];

                // ---- le clic : un objet s'envole, le savon glisse, le dentier mord, une clé part
                if (play && _fairClick && !bitten)
                {
                    tapAt = now;
                    if (hover >= 0)
                    {
                        SeThing t = things[hover]; _liveAct = hover; float pitch = 0.9f + 0.025f * (hover * 5 % 10);
                        if (t.kind >= SeKey) { t.sent = true; sent[t.kind] = new Vector3(t.x, t.y, t.angle); Sfx.Play("mini_seau_prise", 0.7f, 1.15f); }
                        else if (t.kind == SeSavon && !t.slid) { t.slid = true; Sfx.Play("mini_seau_glisse", 0.6f, pitch); }
                        else
                        {
                            t.gone = now + 0.8f; if (t.im != null) t.im.enabled = false;
                            if (t.kind == SeDentier) { bitAt = now; mood = 1; moodTo = now + 2f; LivePop(mx, my - 190f, "AÏE !", SeHot); LiveShake(10f); Sfx.Play("mini_seau_mord", 0.9f); }
                            else { falls.Add(SeToss(SeDraw(air, t.kind, t.x, t.y), t.x, t.y, t.angle, now)); Sfx.Play(t.kind == 0 ? "mini_seau_coin" : "mini_seau_jette", t.kind == 0 ? 0.35f : 0.5f, pitch); }
                        }
                    }
                }
                if (wasBitten && !bitten && paw != null) falls.Add(SeToss(ToyPiece(air, "mini_seau_dentier", mx - 78f, my - 58f, 156, 116), mx, my, 0f, now)); wasBitten = bitten;
                if (paw != null) { if (paw.enabled != play) paw.enabled = play; SePawAt(paw, mx + (bitten ? 5f * Mathf.Sin(now * 60f) : 0f), my + (now - tapAt < 0.09f ? 12f : 0f)); if (teeth != null) { bool on = play && bitten; if (teeth.enabled != on) teeth.enabled = on; if (on) { SeSwap(teeth, Mathf.Repeat(now * 7f, 1f) < 0.6f ? "mini_seau_dentier" : "mini_seau_objet_5"); LiveTurn(teeth, 9f * Mathf.Sin(now * 37f)); } } }

                // ---- le sac de la marionnette, au-dessus de ma baignoire
                float pours = now - sackAt; bool bag = pours < 1.15f && !over; if (sack != null) { if (sack.enabled != bag) sack.enabled = bag; if (bag) { LivePut(sack, sackX, pours < 0.2f ? Mathf.Lerp(-140f, 346f, SeBounce(pours / 0.2f)) : pours > 0.85f ? Mathf.Lerp(346f, -160f, EtSmooth((pours - 0.85f) / 0.3f)) : 346f + 9f * Mathf.Sin(now * 44f)); LiveTurn(sack, pours > 0.2f && pours < 0.85f ? 5f * Mathf.Sin(now * 31f) : 0f); } }

                // ---- les clés en l'air, d'une baignoire vers un cadenas
                foreach (F.SeauFlyV v in m.flights)
                {
                    int from = At(v.from), to = At(v.to); if (from < 0 || to < 0) continue; bool own = v.from == mine;
                    if (!flies.TryGetValue(v.serial, out SeFly y))
                    {
                        Vector3 o = own && sent.TryGetValue(v.kind, out Vector3 was) ? was : new Vector3(own ? 960f : post[from].x - 60f, own ? 760f : 380f, 0f); flies[v.serial] = y = new SeFly { kind = v.kind, im = SeDraw(air, v.kind), x0 = o.x, y0 = o.y, a0 = o.z }; Sfx.Play("mini_seau_lance", 0.6f, 0.95f + 0.07f * from);
                    }
                    y.tick = tick; float u = v.u; foreach (F.SeauFlyV o in _lvOld.seau.flights) if (o.serial == v.serial) u = Mathf.Lerp(o.u, v.u, _lvK); if (y.im == null) continue;
                    LivePut(y.im, Mathf.Lerp(y.x0, post[to].x + 101f, u), Mathf.Lerp(y.y0, 410f, u) - (own ? 90f : 170f) * Mathf.Sin(u * Mathf.PI)); LiveTurn(y.im, y.a0 * (1f - u) + 360f * u); y.im.transform.localScale = Vector3.one * Mathf.Lerp(own ? 1.2f : 0.62f, 0.5f, u);
                }
                if (flies.Count > m.flights.Count) foreach (int id in flies.Where(k => k.Value.tick != tick).Select(k => k.Key).ToList()) { if (flies[id].im != null) Destroy(flies[id].im.gameObject); flies.Remove(id); }
                for (int i = falls.Count - 1; i >= 0; i--)
                {
                    SeFall q = falls[i]; float t = now - q.at; if (q.im == null || t > (q.melt ? 0.4f : 1.3f)) { if (q.im != null) Destroy(q.im.gameObject); falls.RemoveAt(i); continue; }
                    if (q.melt) { q.im.transform.localScale = Vector3.one * (1.25f * (1f - t / 0.4f)); LiveTurn(q.im, q.a + 500f * t); continue; }
                    LivePut(q.im, q.x + q.vx * t, q.y + q.vy * t + 1500f * t * t); LiveTurn(q.im, q.a + q.va * t); q.im.transform.localScale = Vector3.one * (1f + 0.25f * Mathf.Clamp01(t / 0.3f));
                }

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
