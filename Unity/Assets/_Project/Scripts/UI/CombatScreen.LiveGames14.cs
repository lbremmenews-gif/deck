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
    /// Les mini-jeux du lot 14 : Le Trésor du Borgne. Au pupitre, la moitié gauche d'un dessin et une place vide ; dessous, les trois cartes de chacun, les miennes à l'envers.
    /// Un seul geste, le clic : sur la carte d'un ami, je la lui montre ; sur une des miennes, quand on me la montre, je la joue.
    /// Où sont les mains : LiveBorgne (SlotX, HandY), pour que les robots et les essais visent juste. Les images : Docs/maquette-vfx/minijeux14.js, qui a les mêmes nombres.
    /// </summary>
    public sealed partial class CombatScreen
    {
        // ================================================================== LE TRÉSOR DU BORGNE

        // une demi-carte au pupitre : sa taille, et celle du dessin entier ; en main, elle est plus petite. Le milieu du dessin ; puis le temps d'un dessin recollé : la carte
        // vole, on le regarde, il part sur la carte du haut
        private const float BgCardW = 212f, BgCardH = 318f, BgDraw = 340f, BgInHand = F.LiveBorgne.Bit / BgCardW, BgMid = 960f, BgMidY = 365f, BgFly = 0.36f, BgSeen = 0.66f, BgNext = 0.92f, BgBack = 1.06f, BgFlip = 0.24f;
        private const float BgHandY = F.LiveBorgne.HandY, BgFeet = 884f, BgSlabY = 917f, BgNotch = 36f, BgWheelR = 186f, BgPlaced = 62f, BgTold = 2.8f;   // le pied des planches ; les dalles ; de combien la pierre roule à chaque dessin ; un dessin sur la carte du haut ; le perroquet
        private const int BgKeys = 14, BgSlots = F.LiveBorgne.Slots;
        private static int BgSlabs => F.LiveBorgne.Floors;
        private static float BgSlabW => StageW / (float)BgSlabs;
        private static readonly Vector2 BgDoor = new Vector2(1610f, 408f), BgEye = new Vector2(312f, 238f), BgHole = new Vector2(BgMid + BgCardW * 0.5f, BgMidY);
        private static readonly Vector2[] BgPipe = { new Vector2(566f, 92f), new Vector2(1352f, 92f), new Vector2(516f, 124f), new Vector2(1398f, 150f), new Vector2(470f, 170f) };
        private static readonly Color BgHot = UiKit.Hex(0xd9402c), BgGold = UiKit.Hex(0xffd45e), BgDeep = UiKit.Hex(0x3d6fa0), BgInk = UiKit.Hex(0x4a2a1c), BgLitCard = UiKit.Hex(0xffdc74);

        private static string Bg(string piece) => "mini_borgne_" + piece;
        /// <summary>La place d'un dessin recollé sur la carte du haut.</summary>
        private static Vector2 BgPlace(int i) => new Vector2(704f + 64f * i, 124f + (i % 2 == 1 ? 11f : -11f));

        /// <summary>Une demi-carte : son papier, la moitié du dessin contre son bord coupé (ou un papier qui n'a rien à faire là), son dos, et la croix quand on l'a déjà essayée.</summary>
        private sealed class BgBit { public RectTransform root; public Image paper, half, joke, back, cross; public int sig = int.MinValue; }

        /// <summary>Ce que tient un joueur : une planche sur un bâton, et trois cartes.</summary>
        private sealed class BgHand { public RectTransform root; public readonly BgBit[] bit = new BgBit[BgSlots]; public Image pillar, face, ring; }

        /// <summary>La grotte : la pierre ronde, l'œil du Borgne, son perroquet et ce qu'il répète, les dents du clavier, les nuages des tuyaux.</summary>
        private sealed class BgCave
        {
            public Image wheel, iris, bird, bubble; public TextMeshProUGUI talk; public readonly Image[] key = new Image[BgKeys], puff = new Image[BgPipe.Length];
            public readonly float[] keyAt = Enumerable.Repeat(-9f, BgKeys).ToArray(), puffAt = Enumerable.Repeat(-9f, BgPipe.Length).ToArray(); public Vector2 look; public float roll, talkAt = -9f;
        }

        /// <summary>Une carte qu'on vient de jouer, en vol vers la place vide. Bonne, elle y reste le temps qu'on regarde ; mauvaise, elle y tremble, puis revient barrée.</summary>
        private sealed class BgFlight { public BgBit bit; public float at = -9f; public bool good, blind; public Vector2 from; public F.BorgneBitV v; }

        /// <summary>Le pupitre : la moitié gauche du dessin, la place vide, le dessin entier quand il est recollé, et ceux qui sont déjà sur la carte du haut.</summary>
        private sealed class BgDesk { public BgBit left; public BgSpot spot; public Image whole; public Image[] place; public readonly F.BorgneBitV v = new F.BorgneBitV(); }

        /// <summary>La place à remplir : un cadre d'or qui respire, et un point d'interrogation.</summary>
        private sealed class BgSpot { public RectTransform root; public Image glow; public LiveStroke frame; public TextMeshProUGUI ask; }

        /// <summary>Sous mes cartes : pourquoi je ne les vois pas ; et, quand on m'en montre une, qui, et ce que je peux faire.</summary>
        private sealed class BgNote { public Image quiet, asked; public TextMeshProUGUI word, big, small; }

        // ------------------------------------------------------------------ une carte

        private BgBit BgMake(Transform parent, int n, bool left = false)
        {
            const float w = BgCardW + 24f, h = BgCardH + 24f, d = BgDraw * 0.5f; float cut = left ? BgCardW * 0.5f : -BgCardW * 0.5f; var b = new BgBit { root = CuPoint("Carte", parent) };
            b.paper = ToyPiece(b.root, Bg("carte_" + n % 4), -w * 0.5f, -h * 0.5f, w, h); if (left && b.paper != null) b.paper.transform.localScale = new Vector3(-1f, 1f, 1f);
            b.half = ToyPiece(b.root, Bg("dessin_0"), cut - d, -d, BgDraw, BgDraw); if (b.half != null) { b.half.type = Image.Type.Filled; b.half.fillMethod = Image.FillMethod.Horizontal; b.half.fillOrigin = (int)(left ? Image.OriginHorizontal.Left : Image.OriginHorizontal.Right); b.half.fillAmount = 0.5f; }
            b.joke = ToyPiece(b.root, Bg("blague_0"), -97, -97, 194, 194); b.back = ToyPiece(b.root, Bg("dos_" + n % 3), -w * 0.5f, -h * 0.5f, w, h); b.cross = ToyPiece(b.root, Bg("croix"), -92, -92, 184, 184);
            CuShow(b.joke, false); CuShow(b.back, false); CuShow(b.cross, false); return b;
        }

        /// <summary>Ce qu'on y voit : son dos, la moitié d'un dessin, ou un papier qui n'a rien à faire là.</summary>
        private void BgDress(BgBit b, F.BorgneBitV v, bool back)
        {
            CuShow(b.cross, v.crossed); int sig = back ? -1 : v.joke > 0 ? -1 - v.joke : v.pic; if (sig == b.sig) return; b.sig = sig;
            CuShow(b.back, back); CuShow(b.paper, !back); CuShow(b.half, !back && v.joke == 0 && v.pic >= 0); CuShow(b.joke, !back && v.joke > 0);
            if (!back && v.joke > 0) SeSwap(b.joke, Bg("blague_" + (v.joke - 1))); else if (!back && v.pic >= 0) SeSwap(b.half, Bg("dessin_" + v.pic));
        }

        private static void BgTint(BgBit b, Color c) { if (b.paper != null && b.paper.color != c) b.paper.color = c; if (b.back != null && b.back.color != c) b.back.color = c; }

        /// <summary>Une carte qui se retourne : de face, de profil, puis de l'autre côté. Rend vrai tant qu'on voit encore le premier côté.</summary>
        private static bool BgTurnOver(BgBit b, float t, float scale) { float u = Mathf.Clamp01(t / BgFlip); b.root.localScale = new Vector3(scale * Mathf.Max(0.02f, Mathf.Abs(Mathf.Cos(u * Mathf.PI))), scale, 1f); return u < 0.5f; }

        /// <summary>Une carte en vol : elle se retourne en route si c'était une des miennes.</summary>
        private void BgFlyPose(BgFlight q, float now, bool over)
        {
            float t = now - q.at; bool on = t >= 0f && t < (q.good ? BgSeen : BgBack) && !(over && !q.good && t > 0.68f); if (q.bit.root.gameObject.activeSelf != on) q.bit.root.gameObject.SetActive(on); if (!on) return;
            float u = q.good ? EtSmooth(t / BgFly) : t < 0.3f ? EtSmooth(t / 0.3f) : t < 0.7f ? 1f : 1f - EtSmooth((t - 0.7f) / 0.36f), arc = Mathf.Sin(u * Mathf.PI); bool shakes = !q.good && t > 0.28f && t < 0.7f; float shake = shakes ? 10f * Mathf.Sin(now * 62f) : 0f; Vector2 p = Vector2.Lerp(q.from, BgHole, u);
            LivePut(q.bit.root, p.x + shake + (shakes ? 9f : 0f), p.y - 46f * arc); float z = Mathf.Lerp(BgInHand, 1f, u) * (1f + 0.14f * arc); bool back = false;
            if (q.blind && t < BgFlip) back = BgTurnOver(q.bit, t, z); else if (q.blind && !q.good && t > BgBack - BgFlip) back = !BgTurnOver(q.bit, t - BgBack + BgFlip, z); else q.bit.root.localScale = Vector3.one * z;
            BgDress(q.bit, q.v, back); LiveTurn(q.bit.root, 0.7f * shake); BgTint(q.bit, shakes ? Color.Lerp(Color.white, BgHot, 0.55f) : Color.white); CuShow(q.bit.cross, !q.good && t > 0.34f);
        }

        // ------------------------------------------------------------------ le pupitre

        private BgDesk BgDeskMake(RectTransform stage)
        {
            var d = new BgDesk { place = new Image[F.LiveBorgne.Goal] };
            for (int i = 0; i < d.place.Length; i++) { d.place[i] = ToyPiece(stage, Bg("dessin_0"), 0, 0, BgPlaced, BgPlaced); if (d.place[i] != null) LivePut(d.place[i], BgPlace(i).x, BgPlace(i).y); CuShow(d.place[i], false); }
            d.spot = BgLit(stage); d.left = BgMake(stage, 0, true); return d;
        }

        /// <summary>Le dessin entier passe devant tout : on le pose en dernier.</summary>
        private void BgDeskTop(BgDesk d, RectTransform stage) { d.whole = ToyPiece(stage, Bg("dessin_0"), 0, 0, BgDraw, BgDraw); CuShow(d.whole, false); }

        /// <summary>want : le dessin demandé (-1 : aucun) ; done, count : ceux qui sont recollés ; u : depuis combien de temps le dernier l'est ; ask : la place vide se voit.</summary>
        private void BgDeskPose(BgDesk d, float now, int want, IList<int> done, int count, float u, float ask)
        {
            int last = count - 1; bool seen = count > 0 && u < BgSeen; d.v.pic = seen ? done[last] : want; bool on = d.v.pic >= 0 && (seen || ask > 0f); if (d.left.root.gameObject.activeSelf != on) d.left.root.gameObject.SetActive(on);
            if (on) { BgDress(d.left, d.v, false); LivePut(d.left.root, BgMid - BgCardW * 0.5f, BgMidY); d.left.root.localScale = Vector3.one * (seen || count == 0 && u > 9f ? 1f : Mathf.Max(0.05f, SeBounce((u - BgSeen) / 0.28f))); }
            BgGlow(d.spot, now, BgHole, want >= 0 && !seen && u >= BgNext ? ask : 0f);
            // recollé : on le voit entier, puis il s'accroche à la carte du haut
            bool whole = count > 0 && u >= BgFly && u < BgNext; CuShow(d.whole, whole);
            if (whole && d.whole != null) { float go = EtSmooth((u - BgSeen) / (BgNext - BgSeen)); Vector2 to = BgPlace(last); SeSwap(d.whole, Bg("dessin_" + done[last])); LivePut(d.whole, Mathf.Lerp(BgMid, to.x, go), Mathf.Lerp(BgMidY, to.y, go)); d.whole.transform.localScale = Vector3.one * Mathf.Lerp(1f + 0.16f * (1f - Mathf.Clamp01((u - BgFly) / 0.2f)), BgPlaced / BgDraw, go); }
            for (int i = 0; i < d.place.Length; i++)
            {
                bool there = i < last || i == last && u >= BgNext; if (d.place[i] == null) continue; if (there && !d.place[i].enabled) SeSwap(d.place[i], Bg("dessin_" + done[i])); CuShow(d.place[i], there);
                if (there) d.place[i].transform.localScale = Vector3.one * (i == last ? 1f + 0.5f * (1f - Mathf.Clamp01((u - BgNext) / 0.25f)) : 1f);
            }
        }

        private BgSpot BgLit(RectTransform stage)
        {
            var s = new BgSpot { root = CuPoint("Place vide", stage) }; s.glow = ToyPiece(s.root, "mini_lueur", -210, -230, 420, 460); if (s.glow != null) s.glow.color = BgGold; s.frame = LiveInk(s.root, "Cadre", 7f, BgGold, 0f, 0f);
            const float w = 92f, h = 146f, r = 12f; s.frame.Clear().Dot(-w + r, -h, true).Dot(w - r, -h, false).Dot(w, -h + r, false).Dot(w, h - r, false).Dot(w - r, h, false).Dot(-w + r, h, false).Dot(-w, h - r, false).Dot(-w, -h + r, false).Dot(-w + r, -h, false).Done(); s.ask = LiveOutlined(FairTxt(s.root, "?", -90, -130, 180, 260, 190, BgGold)); return s;
        }

        private static void BgGlow(BgSpot s, float now, Vector2 at, float alpha)
        {
            bool on = alpha > 0.01f; if (s.root.gameObject.activeSelf != on) s.root.gameObject.SetActive(on); if (!on) return; float beat = 0.5f + 0.5f * Mathf.Sin(now * 4.4f);
            LivePut(s.root, at.x, at.y); s.root.localScale = Vector3.one * (1f + 0.025f * beat); LiveShow(s.glow, alpha * (0.1f + 0.14f * beat)); LiveShow(s.frame, alpha * (0.65f + 0.35f * beat)); LiveShow(s.ask, alpha * (0.6f + 0.4f * beat));
        }

        // ------------------------------------------------------------------ la grotte

        private BgCave BgSet(RectTransform stage)
        {
            var c = new BgCave(); c.wheel = ToyPiece(stage, Bg("meule"), 0, 0, 400, 400); c.iris = ToyPiece(stage, Bg("iris"), 0, 0, 44, 44); c.bird = ToyPiece(stage, Bg("perroquet_0"), 38, 116, 160, 192, 0.5f, 1f);
            for (int i = 0; i < c.puff.Length; i++) { c.puff[i] = ToyPiece(stage, Bg("souffle"), 0, 0, 150, 140); CuShow(c.puff[i], false); }
            for (int i = 0; i < BgKeys; i++) c.key[i] = ToyPiece(stage, Bg(i == 9 ? "dent_2" : "dent_" + i % 2), 660f + 43f * i, 548, 42, 62, 0.5f, 0f); return c;
        }

        /// <summary>Ce que répète le perroquet : une bulle, au-dessus du chapeau.</summary>
        private void BgBubble(BgCave c, RectTransform stage)
        {
            c.bubble = ToyPiece(stage, "mini_bulle", 128, 60, 470, 118, 0.16f, 0.92f); if (c.bubble == null) return; c.talk = FairTxt(c.bubble.transform, "", 20, 9, 430, 70, 28, UiKit.Ink); c.bubble.gameObject.SetActive(false);
        }

        /// <summary>Ce qui bouge tout seul. lit : ce que l'œil regarde ; open : de combien de crans la porte est ouverte ; away : la pierre roule jusque dehors (de 0 à 1).</summary>
        private void BgPose(BgCave c, float now, Vector2 lit, float open, float away)
        {
            float dt = Mathf.Min(0.1f, Time.unscaledDeltaTime); Vector2 to = lit - BgEye; to = to.sqrMagnitude > 1f ? to.normalized : Vector2.zero; c.look = Vector2.Lerp(c.look, to, 1f - Mathf.Exp(-7f * dt)); if (c.iris != null) LivePut(c.iris, BgEye.x + 11f * c.look.x, BgEye.y + 12f * c.look.y);
            c.roll = Mathf.Lerp(c.roll, open, 1f - Mathf.Exp(-5f * dt)); float dx = c.roll * BgNotch + 560f * away * away; if (c.wheel != null) { LivePut(c.wheel, BgDoor.x + dx, BgDoor.y); LiveTurn(c.wheel, dx / BgWheelR * Mathf.Rad2Deg); }
            for (int i = 0; i < BgKeys; i++) if (c.key[i] != null) LivePut(c.key[i], 681f + 43f * i, 548f + 11f * Mathf.Clamp01(1f - (now - c.keyAt[i] - 0.3f) / 0.18f) * (now >= c.keyAt[i] ? 1f : 0f));
            for (int i = 0; i < c.puff.Length; i++) { float u = (now - c.puffAt[i]) / 0.8f; LiveShow(c.puff[i], u >= 0f && u < 1f ? Mathf.Clamp01((1f - u) / 0.4f) : 0f); if (u < 0f || u >= 1f || c.puff[i] == null) continue; LivePut(c.puff[i], BgPipe[i].x, BgPipe[i].y - 74f * EtSmooth(u)); c.puff[i].transform.localScale = Vector3.one * (0.24f + 0.42f * SeBounce(u * 2f)); }
            // le perroquet dodeline ; quand il répète un nom, il hoche la tête à chaque mot
            float t = now - c.talkAt; bool talks = t >= 0f && t < BgTold; if (c.bird != null) { SeSwap(c.bird, Bg(talks && Mathf.Repeat(t, 0.42f) < 0.2f ? "perroquet_1" : "perroquet_0")); LiveTurn(c.bird, talks ? 4f * Mathf.Sin(t * 15f) : 1.6f * Mathf.Sin(now * 1.3f)); }
            if (c.bubble == null) return; if (c.bubble.gameObject.activeSelf != talks) c.bubble.gameObject.SetActive(talks); if (talks) c.bubble.transform.localScale = Vector3.one * Mathf.Max(0.05f, SeBounce(t / 0.2f) * Mathf.Clamp01((BgTold - t) / 0.12f));
        }

        /// <summary>L'orgue joue : trois dents s'enfoncent pour un accord juste, quatre voisines pour un faux ; les tuyaux crachent un nuage.</summary>
        private static void BgChord(BgCave c, float now, int n, bool good)
        {
            for (int i = 0; i < (good ? 3 : 4); i++) c.keyAt[(n * 3 + i * (good ? 2 : 1)) % BgKeys] = now; for (int i = 0; i < (good ? 3 : 1); i++) c.puffAt[(n + i) % c.puffAt.Length] = now + 0.05f * i;
        }

        private BgHand BgHold(RectTransform stage, string hero, bool mine, float x)
        {
            var h = new BgHand { pillar = ToyPiece(stage, Bg("pilier"), x - 70f, BgSlabY + 2f, 140, 132) }; h.root = CuPoint("Main", stage, x, BgFeet); const float up = BgHandY - BgFeet; ToyPiece(h.root, Bg("planche"), -232f, up - 122f, 464, 330);
            for (int l = 0; l < BgSlots; l++) { h.bit[l] = BgMake(h.root, l + (int)(x / 480f)); LivePut(h.bit[l].root, BgOffset(l), up); h.bit[l].root.localScale = Vector3.one * BgInHand; }
            h.face = ToyPiece(stage, "lien_rond_" + hero, x - 49f, BgFeet - 49f, 98, 98); if (mine) { h.ring = ToyPiece(stage, "mini_passager_anneau", x - 58f, BgFeet - 58f, 116, 116); if (h.ring != null) h.ring.color = UiKit.Ochre; } return h;
        }

        /// <summary>Où est une carte sur sa planche, depuis le milieu.</summary>
        private static float BgOffset(int slot) => (slot - 1) * (F.LiveBorgne.Bit + F.LiveBorgne.Gap);

        private Image BgSlab(RectTransform stage, int i) => ToyPiece(stage, Bg("dalle_" + i * 2 % 3), i * BgSlabW - 8f, BgSlabY, BgSlabW + 16f, 132);

        /// <summary>Une patte qui montre une carte, et le médaillon de celui à qui elle est. reach : elle arrive (de 0 à 1) ; off : de côté, quand elles sont plusieurs.</summary>
        private static void BgPointAt(Image paw, Image chip, float x, float off, float reach, float tap)
        {
            float px = x + 22f + off, py = BgHandY - 84f - 70f * (1f - reach) - tap; if (paw != null) { LivePut(paw, px, py); LiveTurn(paw, 180f + off * 0.2f); paw.transform.localScale = Vector3.one * 0.46f; } if (chip != null) LivePut(chip, px - off * 0.1f, py - 96f);
        }

        private BgNote BgWord(RectTransform stage, float x)
        {
            var n = new BgNote { quiet = FairBox(stage, x - 214f, BgHandY + 48f, 428, 46, new Color(0.05f, 0.03f, 0.06f, 0.9f), "Pourquoi") }; n.word = LiveFit(FairTxt(n.quiet.transform, "", 10, 0, 408, 46, 25, UiKit.Cream), 14f, true);
            n.asked = FairBox(stage, x - 226f, BgHandY + 12f, 452, 114, UiKit.Ink, "La question"); FairBox(n.asked.transform, 5, 5, 442, 104, PpAsk, "Rouge"); n.big = LiveFit(FairTxt(n.asked.transform, "", 14, 9, 424, 48, 33, UiKit.Cream), 15f, true); n.small = LiveFit(FairTxt(n.asked.transform, "", 14, 56, 424, 48, 33, UiKit.Ochre), 15f, true); n.asked.gameObject.SetActive(false); return n;
        }

        private static void BgWordPose(BgNote n, float now, string quiet, string big, string small, float bump)
        {
            bool asked = big != null; if (n.asked.gameObject.activeSelf != asked) n.asked.gameObject.SetActive(asked); if (n.quiet.gameObject.activeSelf == asked) n.quiet.gameObject.SetActive(!asked);
            if (!asked) { LiveText(n.word, quiet); return; } LiveText(n.big, big); LiveText(n.small, small); n.asked.transform.localScale = Vector3.one * (1f + 0.14f * bump + 0.012f * Mathf.Sin(now * 8f));
        }

        // ------------------------------------------------------------------ la consigne

        /// <summary>À la consigne, les deux moitiés du jeu : l'autre moitié est chez un ami, je la lui montre et il la joue ; puis il m'en montre une à moi, je le crois, et je la joue.</summary>
        private void BgTeaser(RectTransform world, F.FlowView f)
        {
            const float Loop = 10.4f, Aim = 1.1f, Tap = 2.4f, Goes = 3.4f, His = 5.3f, Mine = 7.2f; int[] done = { 0, 4 };
            string me = FairHero(); F.SeatV other = f.seats.OrderBy(s => s.player).FirstOrDefault(s => _v == null || s.player != _v.playerId); string friend = other != null ? Deck.Authority.ArcanaAuthority.ToArcana(other.classId) : "crapaud", name = other != null ? Caps(other.name) : "CRAPAUD";
            RectTransform stage = CuStage(world); BgCave c = BgSet(stage); BgDesk desk = BgDeskMake(stage); float hx = F.LiveBorgne.SlotX(4, 0, 1), mx = F.LiveBorgne.SlotX(4, 1, 1); BgHand a = BgHold(stage, friend, false, hx), b = BgHold(stage, me, true, mx);
            F.BorgneBitV V(int pic, int joke = 0) => new F.BorgneBitV { pic = pic, joke = joke }; F.BorgneBitV[] his = { V(9), V(0), V(-1, 1) }; var hidden = new F.BorgneBitV { back = true }; for (int l = 0; l < BgSlots; l++) { BgDress(a.bit[l], his[l], false); BgDress(b.bit[l], hidden, true); }
            foreach (BgHand h in new[] { a, b }) CuShow(h.pillar, false); for (int i = 0; i < BgSlabs; i++) BgSlab(stage, i); foreach (BgHand h in new[] { a, b }) { h.face?.transform.SetAsLastSibling(); h.ring?.transform.SetAsLastSibling(); }
            BgNote note = BgWord(stage, mx); Image pawMine = TcPaw(stage, me), pawHis = TcPaw(stage, friend), chipMine = ToyPiece(stage, "lien_rond_" + me, 0, 0, 54, 54), chipHis = ToyPiece(stage, "lien_rond_" + friend, 0, 0, 54, 54); var fly = new[] { new BgFlight { bit = BgMake(stage, 1), good = true, from = new Vector2(hx, BgHandY), v = V(0) }, new BgFlight { bit = BgMake(stage, 2), good = true, blind = true, from = new Vector2(mx - 144f, BgHandY), v = V(4) } };
            BgDeskTop(desk, stage); Action<char> there = LbMouse(world, hx + 14f, BgHandY + 14f, 84f), here = LbMouse(world, mx - 144f - 66f, BgHandY - 84f, 84f); Image dark = FairBox(world, -40, -40, StageW + 80, StageH + 80, UiKit.Ink, "Noir");
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return; float t = Mathf.Repeat(now - _liveAt, Loop); bool two = t >= Mine; int count = two ? 2 : t >= Goes ? 1 : 0; float u = two ? t - Mine : t >= Goes ? t - Goes : 99f;
                BgPose(c, now, t > His && t < Mine ? new Vector2(mx, BgHandY) : BgHole, t >= Mine + BgFly ? 2f : t >= Goes + BgFly ? 1f : 0f, 0f); BgDeskPose(desk, now, count == 0 ? 0 : count == 1 ? 4 : 2, done, count, u, 1f);
                fly[0].at = now - t + Goes; fly[1].at = now - t + Mine; foreach (BgFlight q in fly) BgFlyPose(q, now, false);
                bool mineShown = t >= Tap && t < Goes, hisShown = t >= His && t < Mine; CuShow(pawMine, mineShown); CuShow(chipMine, mineShown); CuShow(pawHis, hisShown); CuShow(chipHis, hisShown); if (mineShown) BgPointAt(pawMine, chipMine, hx, 0f, EtSmooth((t - Tap) / 0.13f), 10f * Mathf.Abs(Mathf.Sin((t - Tap) * 8f))); if (hisShown) BgPointAt(pawHis, chipHis, mx - 144f, 0f, EtSmooth((t - His) / 0.13f), 10f * Mathf.Abs(Mathf.Sin((t - His) * 8f)));
                BgWordPose(note, now, "Seuls les autres les voient.", hisShown ? Deck.Rules.Loc.T(name + " TE LA MONTRE !") : null, "TU LE CROIS ? CLIQUE-LA !", 1f - Mathf.Clamp01((t - His) / 0.2f)); BgTint(a.bit[1], mineShown ? BgLitCard : Color.white); BgTint(b.bit[0], hisShown ? BgLitCard : Color.white);
                a.bit[1].root.gameObject.SetActive(t < Goes); b.bit[0].root.gameObject.SetActive(t < Mine); LivePut(b.bit[0].root, BgOffset(0), BgHandY - BgFeet - (hisShown ? 16f : 0f));
                there(t > Aim && t < Tap ? 'N' : t >= Tap && t < Tap + 0.45f ? 'G' : ' '); here(t > His + 0.5f && t < Mine - 0.1f ? 'N' : t >= Mine - 0.1f && t < Mine + 0.35f ? 'G' : ' '); LiveShow(dark, Mathf.Max(1f - Mathf.Clamp01(t / 0.2f), Mathf.Clamp01((t - Loop + 0.25f) / 0.22f)));
            });
        }

        // ------------------------------------------------------------------ la partie

        /// <summary>La carte sous ce point de l'écran (siège * 3 + emplacement), -1 : aucune.</summary>
        private static int BgUnder(int all, float x, float y)
        {
            if (Mathf.Abs(y - BgHandY) > 116f) return -1; for (int k = 0; k < all * BgSlots; k++) if (Mathf.Abs(x - F.LiveBorgne.SlotX(all, k / BgSlots, k % BgSlots)) <= 73f) return k; return -1;
        }

        /// <summary>Tests : le milieu d'une carte en main, à l'écran.</summary>
        public Vector2 DebugBorgneSlot(int seat, int slot) => new Vector2(F.LiveBorgne.SlotX(_lv != null ? _lvOldSeats : 4, seat, slot), BgHandY);
        private int _lvOldSeats => _lv.borgne.hands.Count / BgSlots;

        private void BgBuild(RectTransform world, RectTransform top, F.FlowView f)
        {
            List<F.SeatV> seats = f.seats.OrderBy(s => s.player).ToList(); int all = seats.Count, held = all * BgSlots, mine = Mathf.Clamp(_v != null ? _v.playerId : 0, 0, all - 1); List<string> hero = seats.Select(s => Deck.Authority.ArcanaAuthority.ToArcana(s.classId)).ToList(); float[] px = Enumerable.Range(0, all).Select(s => F.LiveBorgne.SlotX(all, s, 1)).ToArray(); string Who(int s) => Caps(seats[Mathf.Clamp(s, 0, all - 1)].name);

            // ---- du fond vers le devant : la grotte, le pupitre, la marée, puis chacun sur sa dalle avec sa planche
            RectTransform stage = CuStage(world); BgCave cave = BgSet(stage); BgDesk desk = BgDeskMake(stage); Image cross = ToyPiece(stage, Bg("croix"), 0, 0, 132, 132); LivePut(cross, 1280f, 124f); CuShow(cross, false);
            RectTransform sea = BgSea(stage); BgHand[] hand = Enumerable.Range(0, all).Select(s => BgHold(stage, hero[s], s == mine, px[s])).ToArray(); Image[] slab = Enumerable.Range(0, BgSlabs).Select(i => BgSlab(stage, i)).ToArray(); foreach (BgHand h in hand) { h.face?.transform.SetAsLastSibling(); h.ring?.transform.SetAsLastSibling(); }
            BgNote note = BgWord(stage, px[mine]); RectTransform foam = BgSea(stage); foam.gameObject.SetActive(false); Image[] splash = Enumerable.Range(0, all).Select(i => ToyPiece(stage, Bg("souffle"), 0, 0, 150, 140)).ToArray(); foreach (Image i in splash) CuShow(i, false);
            Image[] paw = hero.Select(h => TcPaw(stage, h)).ToArray(), chip = hero.Select(h => ToyPiece(stage, "lien_rond_" + h, 0, 0, 54, 54)).ToArray(); Image ghost = TcPaw(stage, hero[mine]); foreach (Image p in paw.Concat(chip).Concat(new[] { ghost })) CuShow(p, false); BgFlight[] air = Enumerable.Range(0, 3).Select(i => new BgFlight { bit = BgMake(stage, i) }).ToArray(); foreach (BgFlight q in air) q.bit.root.gameObject.SetActive(false);
            BgDeskTop(desk, stage); BgBubble(cave, stage); LiveTimer(top, 1836, 122); Action<char> tap = LbMouse(top, px[mine] + 132f, BgFeet + 30f, 74f);

            // ---- derrière la porte : la salle du trésor, vide, et sa pancarte
            RectTransform room = CuPoint("Salle", CuStage(top), 960f, 540f); LivePut(LiveDecor(room, Bg("salle"), StageW, StageH, UiKit.Ochre), 0f, 0f); Image[] guest = hero.Select(h => ToyPiece(room, "lien_rond_" + h, 0, 0, 160, 160)).ToArray(); RectTransform sign = CuPoint("Pancarte", room); ToyPiece(sign, Bg("pancarte"), -410, 0, 820, 384);
            LiveFit(FairTxt(sign, "Merci ! Mais le trésor est sur une autre case.", -345, 116, 690, 234, 62, BgInk), 30f); room.gameObject.SetActive(false);

            int[] ids = Enumerable.Repeat(-1, held).ToArray(), cried = new int[all]; float[] bornAt = Enumerable.Repeat(-9f, held).ToArray(), swapAt = Enumerable.Repeat(-9f, held).ToArray(), awayTo = Enumerable.Repeat(-9f, held).ToArray(), lift = new float[held], pawAt = Enumerable.Repeat(-9f, all).ToArray(), goneAt = Enumerable.Repeat(float.MaxValue, BgSlabs).ToArray();
            bool first = true, dropped = false, rolls = false, chord = false; int plays = 0, asker = 0; float openAt = float.MaxValue, joinAt = -99f, overAt = -1f, waveAt = -9f, tide = 905f, waitAt = -9f, askAt = -9f; Vector2 lit = BgEye;
            _mapAnim.Add((now, st) =>
            {
                if (_lv == null || world == null) return; F.BorgneV m = _lv.borgne; if (m.hands.Count < held) return; bool play = _liveT >= 0f && !_lv.over;
                if (first) { for (int i = 0; i < Mathf.Clamp(m.floors - m.floor, 0, BgSlabs); i++) goneAt[i] = -9f; cave.roll = m.placed; for (int k = 0; k < held; k++) ids[k] = m.hands[k].id; for (int s = 0; s < all; s++) cried[s] = m.shows.Where(q => q.seat == s).Select(q => q.serial).DefaultIfEmpty(0).Max(); if (_liveT > 0.5f) openAt = -9f; }
                if (_liveT >= 0f && openAt == float.MaxValue) { openAt = now; joinAt = now - BgSeen; Sfx.Play("mini_borgne_papier", 0.7f); }
                int from = Mathf.Clamp(m.seat, 0, all - 1) * BgSlots + Mathf.Clamp(m.slot, 0, BgSlots - 1);

                // ---- ce que l'hôte annonce : un dessin recollé, une mauvaise carte, les cartes neuves
                if (LiveNew(0, m.placed) && m.placed > 0)
                {
                    joinAt = now; Launch(now, m, from, true); bornAt[from] = now + 0.72f; Sfx.Play("mini_borgne_vole", 0.6f); int n = m.placed;
                    At(now + BgFly, () => { if (world == null) return; BgChord(cave, Now, n, true); Sfx.Play("mini_borgne_accord_" + Mathf.Clamp(n - 1, 0, 8), 0.7f); LiveShake(4f); if (n < F.LiveBorgne.Goal) Sfx.Play("mini_borgne_meule", 0.7f, 1f, 0.12f); });
                }
                if (LiveNew(1, m.bad) && m.bad > 0)
                {
                    Launch(now, m, from, false); awayTo[from] = now + BgBack - 0.02f; Sfx.Play("mini_borgne_vole", 0.6f); int n = m.bad, by = m.told.Count > 0 ? m.told[0] : from / BgSlots, near = Enumerable.Range(0, BgSlabs).Where(i => goneAt[i] == float.MaxValue).OrderBy(i => Mathf.Abs((i + 0.5f) * BgSlabW - px[Mathf.Clamp(by, 0, all - 1)])).DefaultIfEmpty(-1).First(); if (near >= 0) goneAt[near] = now + 0.62f; List<int> told = m.told.ToList();
                    At(now + 0.3f, () => { if (world == null) return; BgChord(cave, Now, n * 5, false); Sfx.Play("mini_borgne_faux", 0.62f); LivePop(960f, 590f, "FAUSSE NOTE !", BgHot); Sfx.Play("mini_borgne_dalle", 0.95f, 1f, 0.3f); }); At(now + 0.62f, () => { if (world != null) LiveShake(16f); });
                    // le perroquet a tout vu : il répète le nom de celui qui l'avait montrée
                    At(now + 0.95f, () => { if (world == null || cave.talk == null || told.Count == 0) return; string s = told.Count == 1 ? "C'EST " + Who(told[0]) + " ! C'EST " + Who(told[0]) + " !" : told.Count == 2 ? "C'EST " + Who(told[0]) + " ET " + Who(told[1]) + " !" : "C'EST VOUS TOUS ! TOUS !"; cave.talk.fontSize = 28f; LbPut(cave.talk, Deck.Rules.Loc.T(s), 20f, 9f, 430f, 70f, 15f); cave.talkAt = Now; Sfx.Play("mini_borgne_perroquet", 0.9f); });
                }
                for (int k = 0; k < held; k++) if (ids[k] != m.hands[k].id) { ids[k] = m.hands[k].id; if (first || k == from && now < joinAt + 0.5f) continue; swapAt[k] = now + 0.45f; Sfx.Play("mini_borgne_papier", 0.45f, 1.1f, 0.45f); }

                // ---- ma souris : montrer celle d'un autre, jouer une des miennes si on me la montre
                int over = play && m.ready ? BgUnder(all, _fairMx, _fairMy) : -1; bool own = over >= 0 && over / BgSlots == mine; if (over >= 0 && (now < bornAt[over] || now < awayTo[over])) over = -1;
                if (over >= 0 && _fairClick)
                {
                    bool called = m.shows.Any(q => q.to == mine && q.slot == over % BgSlots);
                    if (m.hands[over].crossed) Sfx.Play("foire_faux", 0.35f); else if (!own) _liveAct = F.LiveBorgne.Show + over; else if (called) { _liveAct = F.LiveBorgne.Play + over % BgSlots; plays++; } else { waitAt = now; Sfx.Play("foire_faux", 0.35f); }
                }

                // ---- le pupitre, et l'œil du Borgne : la place vide, celui qui vient de se tromper, ou un clin d'œil vers celui qui a la bonne moitié
                float since = now - joinAt; BgDeskPose(desk, now, m.want, m.map, m.placed, since, _lv.over || _liveT < 0f ? 0f : 1f); int watched = now - cave.talkAt < 1.6f && m.told.Count > 0 ? m.told[0] : m.eye; lit = watched >= 0 ? new Vector2(px[Mathf.Clamp(watched, 0, all - 1)], BgFeet) : BgHole;

                // ---- la marée : elle monte jusqu'aux planches quand le temps est passé
                float gone = 1f - Mathf.Clamp01(_lv.left / F.LiveBorgne.Seconds); if (!_lv.over) tide = Mathf.Lerp(905f, 668f, gone); BgWave(sea, now, tide, 22f); if (play && now - waveAt > (_lv.left < 12f ? 2.1f : 4.2f)) { waveAt = now; Sfx.Play("mini_borgne_maree", 0.18f + 0.4f * gone); }
                for (int i = 0; i < BgSlabs; i++) { float u = now - goneAt[i]; if (slab[i] == null) continue; bool on = goneAt[i] == float.MaxValue || u < 0.6f; CuShow(slab[i], on); if (!on) continue; float fall = goneAt[i] == float.MaxValue || u < 0f ? 0f : u, hint = goneAt[i] != float.MaxValue && u < 0f && u > -0.3f ? 3f * Mathf.Sin(now * 60f) : 0f; LivePut(slab[i], (i + 0.5f) * BgSlabW + hint, BgSlabY + 66f + 1500f * fall * fall); LiveTurn(slab[i], (i % 2 == 0 ? 34f : -34f) * fall); }

                // ---- les mains, les pattes, et ce qu'on me demande
                float flood = _lv.over && overAt >= 0f && LiveLevel(_lv) < 2 ? now - overAt : -1f; for (int s = 0; s < all; s++) Hand(now, s, m, over, flood);
                Shows(now, m, over, own); Ask(now, m, play); foreach (BgFlight q in air) BgFlyPose(q, now, _lv.over); BgPose(cave, now, lit, since < BgFly ? m.placed - 1 : m.placed, chord ? EtSmooth((now - overAt - 0.75f) / 0.8f) : 0f);
                if (_lv.over) { if (overAt < 0f) { overAt = now; foreach (Image p in paw.Concat(chip).Concat(new[] { ghost })) CuShow(p, false); } Ending(now, now - overAt); } first = false;
            });

            void Launch(float now, F.BorgneV m, int k, bool good)
            {
                BgFlight q = air.OrderBy(a => a.at).First(); q.at = now; q.good = good; q.from = new Vector2(F.LiveBorgne.SlotX(all, k / BgSlots, k % BgSlots), BgHandY); q.v = new F.BorgneBitV { id = m.last.id, pic = m.last.pic, joke = m.last.joke }; q.blind = k / BgSlots == mine && !m.bare; q.bit.root.gameObject.SetActive(true);
            }

            void Hand(float now, int s, F.BorgneV m, int over, float flood)
            {
                BgHand h = hand[s]; float x = px[s], swing = 0.4f * Mathf.Sin(now * 1.1f + s), y = 0f, sink = 0f;
                if (flood >= 0f) { bool fell = m.floor <= 0; float u = flood - (fell ? 0.7f + 0.09f * s : 0f), raise = EtSmooth((flood - (fell ? 1.2f : 0.1f)) / 0.8f); if (fell && u > 0f) sink = Mathf.Min(1100f * u * u, 230f) * (1f - raise); y = sink - raise * 215f + (raise > 0f ? 7f * Mathf.Sin(now * 2.1f + s * 1.4f) : 0f); swing = raise * 5f * Mathf.Sin(now * 1.7f + s) + 14f * (s % 2 == 0 ? 1f : -1f) * Mathf.Clamp01(sink / 230f); }
                LivePut(h.root, x, BgFeet + y); LiveTurn(h.root, swing); if (h.pillar != null) { LivePut(h.pillar, x, BgSlabY + 68f + (flood > 0.62f && m.floor <= 0 ? 900f * (flood - 0.62f) * (flood - 0.62f) : 0f)); }
                bool bare = goneAt[Mathf.Clamp(Mathf.FloorToInt(x / BgSlabW), 0, BgSlabs - 1)] < now; float tilt = (bare ? 6f * Mathf.Sin(now * 3.1f + s) : 0f) + swing * 0.6f, hop = _lv.over && LiveLevel(_lv) == 2 ? 18f * Mathf.Abs(Mathf.Sin(now * 6f + s)) : 0f;
                if (h.face != null) { LivePut(h.face, x, BgFeet + y - hop); LiveTurn(h.face, tilt); } if (h.ring != null) LivePut(h.ring, x, BgFeet + y - hop);
                for (int l = 0; l < BgSlots; l++)
                {
                    int k = s * BgSlots + l; BgBit b = h.bit[l]; bool mineBack = s == mine && !m.bare, back = mineBack || now < openAt, on = now >= bornAt[k] && now >= awayTo[k]; if (b.root.gameObject.activeSelf != on) b.root.gameObject.SetActive(on);
                    bool called = !_lv.over && m.shows.Any(q => q.to == s && q.slot == l), shaking = m.hint == k || s == mine && now - waitAt < 0.35f; lift[k] = Mathf.Lerp(lift[k], called && s == mine ? 1.7f : k == over || called ? 1f : 0f, 1f - Mathf.Exp(-18f * Mathf.Min(0.1f, Time.unscaledDeltaTime)));
                    float z = BgInHand * (1f + 0.045f * lift[k]) * (bornAt[k] > 0f ? Mathf.Max(0.05f, SeBounce((now - bornAt[k]) / 0.24f)) : 1f), wait = now - openAt - 0.05f * k, swap = now - swapAt[k]; bool old = false, turns = false;
                    if (!mineBack && wait >= -0.05f * k && wait < BgFlip) { turns = wait >= 0f; back = wait < 0f || BgTurnOver(b, wait, z); } else if (!mineBack && swap < 0f && swapAt[k] > 0f) old = true; else if (!mineBack && swap < BgFlip && swapAt[k] > 0f) { turns = true; old = BgTurnOver(b, swap, z); }
                    if (!turns) b.root.localScale = Vector3.one * z; if (!old) BgDress(b, m.hands[k], back); LivePut(b.root, BgOffset(l), BgHandY - BgFeet - 11f * lift[k]); LiveTurn(b.root, shaking ? 3.2f * Mathf.Sin(now * 34f) : 0f); BgTint(b, called ? BgLitCard : k == over ? UiKit.Hex(0xfff2cf) : Color.white);
                }
            }

            // les pattes : chacune montre une carte, avec le médaillon de son héros ; la mienne, en transparence, là où je vais montrer
            void Shows(float now, F.BorgneV m, int over, bool own)
            {
                for (int s = 0; s < all; s++)
                {
                    F.BorgneShowV q = _lv.over ? null : m.shows.FirstOrDefault(k => k.seat == s); CuShow(paw[s], q != null); CuShow(chip[s], q != null); if (q == null) continue; if (q.serial != cried[s]) { cried[s] = q.serial; pawAt[s] = now; Sfx.Play("mini_borgne_montre", q.to == mine ? 0.9f : 0.55f, 0.94f + 0.05f * s); }
                    List<int> with = m.shows.Where(k => k.to == q.to && k.slot == q.slot).Select(k => k.seat).OrderBy(k => k).ToList(); float off = (with.IndexOf(s) - (with.Count - 1) * 0.5f) * 50f, t = now - pawAt[s];
                    BgPointAt(paw[s], chip[s], F.LiveBorgne.SlotX(all, q.to, q.slot), off, EtSmooth(t / 0.13f), t < 1.2f ? 12f * Mathf.Abs(Mathf.Sin(t * 8f)) : 3f * Mathf.Abs(Mathf.Sin(now * 3f + s)));
                }
                bool aims = over >= 0 && !own && !_lv.over && !m.hands[over].crossed && !m.shows.Any(k => k.seat == mine && k.to == over / BgSlots && k.slot == over % BgSlots); LiveShow(ghost, aims ? 0.55f : 0f); if (aims) BgPointAt(ghost, null, F.LiveBorgne.SlotX(all, over / BgSlots, over % BgSlots), m.shows.Any(k => k.to == over / BgSlots && k.slot == over % BgSlots) ? 40f : 0f, 1f, 0f);
            }

            // sous mes cartes : pourquoi je ne les vois pas, ou ce qu'on me demande
            void Ask(float now, F.BorgneV m, bool play)
            {
                List<F.BorgneShowV> to = play ? m.shows.Where(q => q.to == mine).ToList() : new List<F.BorgneShowV>(); int newest = to.Count > 0 ? to.Max(q => q.serial) : 0; if (newest > asker) { asker = newest; askAt = now; LiveShake(3f); } int cards = to.Select(q => q.slot).Distinct().Count();
                string big = cards == 0 ? null : cards > 1 ? "ILS NE SONT PAS D'ACCORD !" : to.Count > 1 ? "ILS TE LA MONTRENT !" : Who(to[0].seat) + " TE LA MONTRE !", small = cards > 1 ? "QUI CROIS-TU ? CLIQUE !" : to.Count > 1 ? "TU LES CROIS ? CLIQUE-LA !" : "TU LE CROIS ? CLIQUE-LA !";
                BgWordPose(note, now, m.bare ? "Toi, tu les vois. Chut !" : now - waitAt < 1.8f ? "Attends qu'on te montre laquelle." : m.stuck ? "Elle est chez toi ! Demande laquelle." : "Seuls les autres les voient.", big, small, 1f - Mathf.Clamp01((now - askAt) / 0.2f)); bool quiet = play || _liveT < 0f; if (!quiet && note.quiet.gameObject.activeSelf) note.quiet.gameObject.SetActive(false);
                tap(big != null && plays < 2 && now - askAt > 0.6f ? (now * 1.6f) % 1f < 0.5f ? 'G' : 'N' : ' ');
            }

            // Gagné : la croix se pose, la pierre s'en va en roulant, on entre… et il n'y a rien, qu'une pancarte. Sinon, l'eau emporte tout le monde, chacun sur sa planche.
            void Ending(float now, float t)
            {
                int level = LiveLevel(_lv); F.BorgneV m = _lv.borgne;
                if (level < 2)
                {
                    bool fell = m.floor <= 0; float up = EtSmooth((t - (fell ? 1.1f : 0f)) / 0.9f); if (!foam.gameObject.activeSelf) { foam.gameObject.SetActive(true); foam.SetAsLastSibling(); } if (fell) for (int i = 0; i < BgSlabs; i++) if (goneAt[i] == float.MaxValue) goneAt[i] = now + 0.05f * i;
                    BgWave(sea, now, Mathf.Lerp(tide, 606f, up), 40f); BgWave(foam, now + 3f, Mathf.Lerp(1000f, 672f, up), -34f); if (!dropped && t > (fell ? 0.75f : 0.05f)) { dropped = true; Sfx.Play("mini_borgne_plouf", 1f); LiveShake(fell ? 22f : 8f); }
                    for (int s = 0; s < all; s++) { float u = (t - 0.86f - 0.09f * s) / 0.5f; LiveShow(splash[s], fell && u >= 0f && u < 1f ? 1f - u : 0f); if (splash[s] == null || u < 0f || u >= 1f) continue; LivePut(splash[s], px[s], 880f - 90f * EtSmooth(u)); splash[s].transform.localScale = Vector3.one * (0.5f + 1.1f * u); } return;
                }
                if (t > BgNext && !chord) { chord = true; for (int i = 0; i < BgKeys; i++) cave.keyAt[i] = now + 0.02f * i; for (int i = 0; i < cave.puffAt.Length; i++) cave.puffAt[i] = now + 0.05f * i; Sfx.Play("mini_borgne_porte", 0.85f); LiveShake(8f); }
                CuShow(cross, chord); if (chord && cross != null) cross.transform.localScale = Vector3.one * (0.62f * Mathf.Max(0.05f, SeBounce((t - BgNext) / 0.25f)));
                // on entre par la porte : elle grandit jusqu'à remplir l'écran, et ne vient au milieu que lorsque la grotte est assez grande pour en couvrir le bord droit
                float go = Mathf.Clamp01((t - 1.5f) / 0.45f), z = 1f + 6f * go * go; if (go > 0f && go < 1f) { Vector2 d = new Vector2(BgDoor.x - 960f, BgDoor.y + 20f - 540f); float aside = 1f - Mathf.Clamp01((z - 1f) * (StageW - BgDoor.x) / d.x); world.localScale = Vector3.one * z; world.anchoredPosition = new Vector2(960f + d.x * (aside - z), -540f - d.y * (aside - z)); }
                bool inside = go >= 1f; if (room.gameObject.activeSelf != inside) room.gameObject.SetActive(inside); if (!inside) return; float e = t - 1.95f; room.localScale = Vector3.one * (1f + 0.14f * (1f - EtSmooth(e / 0.45f)));
                if (!rolls) { rolls = true; Sfx.Play("mini_borgne_pancarte", 1f, 1f, 0.3f); } float fall = Mathf.Clamp01((e - 0.35f) / 0.3f), bounce = e > 0.65f ? 22f * Mathf.Exp(-5f * (e - 0.65f)) * Mathf.Abs(Mathf.Cos((e - 0.65f) * 13f)) : 0f; LivePut(sign, 0f, Mathf.Lerp(-960f, -520f, fall * fall) - bounce); LiveTurn(sign, e > 0.65f ? 2.4f * Mathf.Exp(-2.5f * (e - 0.65f)) * Mathf.Sin((e - 0.65f) * 9f) : 0f);
                for (int s = 0; s < all; s++) { if (guest[s] == null) continue; float side = s % 2 == 0 ? -1f : 1f, spotX = side * (330f + 170f * (s / 2)), run = EtSmooth((e - 0.06f * s) / 0.45f), sad = EtSmooth((e - 0.75f) / 0.25f); LivePut(guest[s], Mathf.Lerp(side * 1150f, spotX, run), 92f - 40f * Mathf.Abs(Mathf.Sin(run * 9.4f)) * (1f - run) + 12f * sad); LiveTurn(guest[s], side * 13f * sad); guest[s].transform.localScale = new Vector3(0.86f, 0.86f - 0.06f * sad, 1f); }
            }
        }

        /// <summary>L'eau : une bande de vagues qui se répète, et le bleu du fond dessous.</summary>
        private RectTransform BgSea(RectTransform stage)
        {
            RectTransform sea = CuPoint("Eau", stage); for (int i = 0; i < 6; i++) ToyPiece(sea, Bg("eau"), 480f * i, -30f, 481, 200); FairBox(sea, -480f, 168f, 2900f, 500f, BgDeep, "Fond"); return sea;
        }

        private static void BgWave(RectTransform sea, float now, float y, float speed) => LivePut(sea, -480f + Mathf.Repeat(now * speed, 480f), y + 4f * Mathf.Sin(now * 1.3f));
    }
}
