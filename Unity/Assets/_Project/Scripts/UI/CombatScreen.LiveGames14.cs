using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// Les mini-jeux du lot 14 : Le Trésor du Borgne. La carte déchirée est posée sur un orgue en os, et chacun tient trois morceaux sur une planche, à l'envers pour lui seul.
    /// Clic sur un des miens : le jouer. Clic droit (ou clic) sur celui d'un autre : lui crier de le jouer ; ma patte le montre à tout le monde.
    /// Où sont la carte et les mains : LiveBorgne (MapX, SlotX…), pour que les robots et les essais visent juste. Les images : Docs/maquette-vfx/minijeux14.js.
    /// </summary>
    public sealed partial class CombatScreen
    {
        // ================================================================== LE TRÉSOR DU BORGNE

        // un morceau : l'image de son papier, le bord de ce papier depuis son milieu, la taille d'un dessin entier ; sa taille dans une main, et sur la carte
        private const float BgSize = 160f, BgEdge = 70f, BgMark = 120f, BgInHand = F.LiveBorgne.Bit / 140f, BgOnMap = 1.056f, BgFly = 0.42f, BgFlip = 0.26f;
        private const float BgHandY = F.LiveBorgne.HandY, BgFeet = 866f, BgSlabY = 903f, BgSlabW = 384f, BgNotch = 36f, BgWheelR = 186f;   // le pied des planches ; les dalles ; de combien la pierre roule à chaque morceau
        private const int BgKeys = 14, BgSlabs = 5, BgSlots = F.LiveBorgne.Slots;
        private static readonly Vector2 BgDoor = new Vector2(1610f, 408f), BgEye = new Vector2(312f, 238f);
        private static readonly Vector2[] BgPipe = { new Vector2(566f, 92f), new Vector2(1352f, 92f), new Vector2(516f, 124f), new Vector2(1398f, 150f), new Vector2(470f, 170f) };
        private static readonly int[] BgWeak = { 0, 4, 1, 3, 2 };   // l'ordre où les dalles manquent, quand on arrive en cours de partie
        private static readonly Color BgHot = UiKit.Hex(0xd9402c), BgGold = UiKit.Hex(0xffd45e), BgDeep = UiKit.Hex(0x3d6fa0), BgInk = UiKit.Hex(0x4a2a1c);

        private static string Bg(string piece) => "mini_borgne_" + piece;

        /// <summary>Un morceau de la carte : son papier, le chemin en pointillés, et les deux dessins coupés par ses bords ; ou son dos, qui ne porte que son numéro.</summary>
        private sealed class BgBit
        {
            public RectTransform root; public Image paper, path, mark, back; public readonly Image[] half = new Image[2]; public TextMeshProUGUI digit; public int sig = int.MinValue;
        }

        /// <summary>Ce que tient un joueur : une planche sur un bâton, trois morceaux, un numéro sous chacun.</summary>
        private sealed class BgHand
        {
            public RectTransform root; public readonly BgBit[] bit = new BgBit[BgSlots]; public readonly Image[] tag = new Image[BgSlots]; public readonly TextMeshProUGUI[] number = new TextMeshProUGUI[BgSlots];
            public Image pillar, face, ring; public Image[] star;
        }

        /// <summary>La grotte : la pierre ronde, l'œil du Borgne, son perroquet, les dents du clavier, les nuages des tuyaux.</summary>
        private sealed class BgCave
        {
            public Image wheel, iris, bird; public readonly Image[] key = new Image[BgKeys], puff = new Image[BgPipe.Length];
            public readonly float[] keyAt = Enumerable.Repeat(-9f, BgKeys).ToArray(), puffAt = Enumerable.Repeat(-9f, BgPipe.Length).ToArray(); public Vector2 look; public float roll, peckAt = -9f; public int pecks, pecked;
        }

        /// <summary>Un morceau qu'on vient de jouer, en vol vers la carte ; s'il est faux, il y tremble, puis revient.</summary>
        private sealed class BgFlight { public BgBit bit; public float at = -9f; public bool good, blind; public Vector2 from, to; public F.BorgneBitV v; }

        // ------------------------------------------------------------------ un morceau

        private BgBit BgMake(Transform parent, int digit)
        {
            const float h = BgSize * 0.5f, m = BgMark * 0.5f; var b = new BgBit { root = CuPoint("Morceau", parent) };
            b.paper = ToyPiece(b.root, Bg("morceau_0"), -h, -h, BgSize, BgSize); b.path = ToyPiece(b.root, Bg("chemin_0"), -h, -h, BgSize, BgSize);
            for (int i = 0; i < 2; i++) { b.half[i] = ToyPiece(b.root, Bg("dessin_0"), -m, -m, BgMark, BgMark); if (b.half[i] != null) { b.half[i].type = Image.Type.Filled; b.half[i].fillAmount = 0.5f; } }
            b.mark = ToyPiece(b.root, Bg("bateau"), -52, -52, 104, 104); b.back = ToyPiece(b.root, Bg("dos_" + digit % 3), -h, -h, BgSize, BgSize);
            b.digit = FairTxt(b.root, digit > 0 ? digit.ToString() : "", -60, -62, 120, 120, 88, BgInk); return b;
        }

        /// <summary>Ce qu'on y voit : son dos, un papier qui n'a rien à faire là, ou un bout de chemin entre deux dessins coupés (la carte commence par le bateau et finit par la croix).</summary>
        private void BgDress(BgBit b, F.BorgneBitV v, bool back)
        {
            int sig = back ? -1 : v.joke > 0 ? -1 - v.joke : ((v.a + 1) * 32 + v.b + 1) * 16 + v.ina * 4 + v.outb; if (sig == b.sig) return; b.sig = sig;
            bool map = !back && v.joke == 0, ends = v.a < 0 || v.b < 0, bend = (v.ina + 2) % 4 != v.outb; CuShow(b.back, back); CuShow(b.digit, back); CuShow(b.paper, !back);
            if (!back) SeSwap(b.paper, v.joke > 0 ? Bg("blague_" + (v.joke - 1)) : Bg("morceau_" + (v.a * 3 + v.b + 4) % 4));
            CuShow(b.mark, map && ends); if (ends) SeSwap(b.mark, Bg(v.a < 0 ? "bateau" : "croix"));
            CuShow(b.path, map && !ends); if (map && !ends && b.path != null) { SeSwap(b.path, Bg(bend ? "chemin_1" : "chemin_0")); LiveTurn(b.path, 90f * (!bend ? v.ina % 2 : (v.ina + 3) % 4 == v.outb ? v.ina : v.outb)); }   // le coude dessiné va de la gauche vers le bas
            BgCut(b.half[0], map ? v.a : -1, v.ina); BgCut(b.half[1], map ? v.b : -1, v.outb);
        }

        /// <summary>La moitié d'un dessin, celle qui est du bon côté du bord (0 à gauche, 1 en haut, 2 à droite, 3 en bas).</summary>
        private void BgCut(Image half, int mark, int edge)
        {
            if (half == null) return; CuShow(half, mark >= 0); if (mark < 0) return; SeSwap(half, Bg("dessin_" + mark)); half.fillMethod = edge % 2 == 0 ? Image.FillMethod.Horizontal : Image.FillMethod.Vertical;
            half.fillOrigin = edge == 0 ? (int)Image.OriginHorizontal.Right : edge == 1 ? (int)Image.OriginVertical.Bottom : edge == 2 ? (int)Image.OriginHorizontal.Left : (int)Image.OriginVertical.Top;
            LivePut(half, edge == 0 ? -BgEdge : edge == 2 ? BgEdge : 0f, edge == 1 ? -BgEdge : edge == 3 ? BgEdge : 0f);
        }

        /// <summary>Un morceau qui se retourne : de face, de profil, puis de l'autre côté. Rend vrai tant qu'on voit encore le premier côté.</summary>
        private static bool BgTurnOver(BgBit b, float t, float scale) { float u = Mathf.Clamp01(t / BgFlip); b.root.localScale = new Vector3(scale * Mathf.Max(0.02f, Mathf.Abs(Mathf.Cos(u * Mathf.PI))), scale, 1f); return u < 0.5f; }

        // ------------------------------------------------------------------ la grotte

        private BgCave BgSet(RectTransform stage)
        {
            var c = new BgCave(); c.wheel = ToyPiece(stage, Bg("meule"), 0, 0, 400, 400); c.iris = ToyPiece(stage, Bg("iris"), 0, 0, 44, 44); c.bird = ToyPiece(stage, Bg("perroquet_0"), 38, 116, 160, 192, 0.5f, 1f);
            for (int i = 0; i < c.puff.Length; i++) { c.puff[i] = ToyPiece(stage, Bg("souffle"), 0, 0, 150, 140); CuShow(c.puff[i], false); }
            for (int i = 0; i < BgKeys; i++) c.key[i] = ToyPiece(stage, Bg(i == 9 ? "dent_2" : "dent_" + i % 2), 660f + 43f * i, 548, 42, 62, 0.5f, 0f); return c;
        }

        /// <summary>Ce qui bouge tout seul. lit : la case que l'œil regarde ; open : de combien de crans la porte est ouverte ; away : la pierre roule jusque dehors (de 0 à 1).</summary>
        private void BgPose(BgCave c, float now, Vector2 lit, float open, float away)
        {
            float dt = Mathf.Min(0.1f, Time.unscaledDeltaTime); Vector2 to = lit - BgEye; to = to.sqrMagnitude > 1f ? to.normalized : Vector2.zero; c.look = Vector2.Lerp(c.look, to, 1f - Mathf.Exp(-7f * dt)); if (c.iris != null) LivePut(c.iris, BgEye.x + 11f * c.look.x, BgEye.y + 12f * c.look.y);
            c.roll = Mathf.Lerp(c.roll, open, 1f - Mathf.Exp(-5f * dt)); float dx = c.roll * BgNotch + 560f * away * away; if (c.wheel != null) { LivePut(c.wheel, BgDoor.x + dx, BgDoor.y); LiveTurn(c.wheel, dx / BgWheelR * Mathf.Rad2Deg); }
            for (int i = 0; i < BgKeys; i++) if (c.key[i] != null) LivePut(c.key[i], 681f + 43f * i, 548f + 11f * Mathf.Clamp01(1f - (now - c.keyAt[i] - 0.3f) / 0.18f) * (now >= c.keyAt[i] ? 1f : 0f));
            for (int i = 0; i < c.puff.Length; i++) { float u = (now - c.puffAt[i]) / 0.8f; LiveShow(c.puff[i], u >= 0f && u < 1f ? Mathf.Clamp01((1f - u) / 0.4f) : 0f); if (u < 0f || u >= 1f || c.puff[i] == null) continue; LivePut(c.puff[i], BgPipe[i].x, BgPipe[i].y - 74f * EtSmooth(u)); c.puff[i].transform.localScale = Vector3.one * (0.24f + 0.42f * SeBounce(u * 2f)); }
            // le perroquet : un coup de bec par numéro, sans jamais dire de qui il parle
            float p = (now - c.peckAt) / 0.34f; int k = Mathf.FloorToInt(p); bool hits = p >= 0f && k < c.pecks && p - k < 0.45f; if (hits && k >= c.pecked) { c.pecked = k + 1; Sfx.Play("mini_borgne_toc", 0.75f, 1f + 0.03f * k); }
            if (c.bird != null) { SeSwap(c.bird, Bg(hits ? "perroquet_1" : "perroquet_0")); LiveTurn(c.bird, hits ? 5f : 1.6f * Mathf.Sin(now * 1.3f)); }
        }

        /// <summary>L'orgue joue : trois dents s'enfoncent pour un accord juste, quatre voisines pour un faux ; les tuyaux crachent un nuage.</summary>
        private static void BgChord(BgCave c, float now, int n, bool good)
        {
            for (int i = 0; i < (good ? 3 : 4); i++) c.keyAt[(n * 3 + i * (good ? 2 : 1)) % BgKeys] = now; for (int i = 0; i < (good ? 3 : 1); i++) c.puffAt[(n + i) % c.puffAt.Length] = now + 0.05f * i;
        }

        private BgHand BgHold(RectTransform stage, string hero, bool mine, float x)
        {
            var h = new BgHand { pillar = ToyPiece(stage, Bg("pilier"), x - 70f, BgSlabY + 2f, 140, 132) }; h.root = CuPoint("Main", stage, x, BgFeet); const float up = BgHandY - BgFeet; ToyPiece(h.root, Bg("planche"), -245f, up - 90f, 490, 270);
            for (int l = 0; l < BgSlots; l++) { h.bit[l] = BgMake(h.root, l + 1); LivePut(h.bit[l].root, BgOffset(l), up); h.bit[l].root.localScale = Vector3.one * BgInHand; h.tag[l] = ToyPiece(h.root, Bg("etiquette"), BgOffset(l) - 25f, up + 58f, 50, 50); h.number[l] = FairTxt(h.root, (l + 1).ToString(), BgOffset(l) - 25f, up + 58f, 50, 50, 31, BgInk); }
            h.face = ToyPiece(stage, "lien_rond_" + hero, x - 54f, 804, 108, 108); if (mine) { h.ring = ToyPiece(stage, "mini_passager_anneau", x - 64f, 794, 128, 128); if (h.ring != null) h.ring.color = UiKit.Ochre; }
            h.star = Enumerable.Range(0, 3).Select(i => ToyPiece(stage, "mini_bois_tournis_" + i % 2, x - 20f, 800, 40, 40)).ToArray(); foreach (Image s in h.star) CuShow(s, false); return h;
        }

        /// <summary>Où est un morceau sur sa planche, depuis le milieu.</summary>
        private static float BgOffset(int slot) => (slot - 1) * (F.LiveBorgne.Bit + F.LiveBorgne.Gap);

        // ------------------------------------------------------------------ la consigne

        /// <summary>À la consigne : la carte commencée, un morceau qui la continue dans la main d'un ami, et ma patte qui le montre ; à côté, les miens, à l'envers.</summary>
        private void BgTeaser(RectTransform world, F.FlowView f)
        {
            string me = FairHero(); F.SeatV other = f.seats.OrderBy(s => s.player).FirstOrDefault(s => _v == null || s.player != _v.playerId); string friend = other != null ? Deck.Authority.ArcanaAuthority.ToArcana(other.classId) : "crapaud"; RectTransform stage = CuStage(world); BgCave c = BgSet(stage);
            F.BorgneBitV V(int a, int b, int ina, int outb, int joke = 0) => new F.BorgneBitV { a = a, b = b, ina = ina, outb = outb, joke = joke };
            BgBit[] map = { BgMake(stage, 0), BgMake(stage, 0) }; BgDress(map[0], V(-1, 0, 0, F.LiveBorgne.Right), false); BgDress(map[1], V(0, 8, F.LiveBorgne.Left, F.LiveBorgne.Right), false); for (int i = 0; i < 2; i++) { LivePut(map[i].root, F.LiveBorgne.CellX(4 + i), F.LiveBorgne.CellY(4 + i)); map[i].root.localScale = Vector3.one * BgOnMap; }
            BgHand a = BgHold(stage, friend, false, 261f), b = BgHold(stage, me, true, 727f); F.BorgneBitV[] cards = { V(5, 14, 1, 2), V(8, 21, F.LiveBorgne.Left, F.LiveBorgne.Down), V(-1, -1, 0, 0, 1) };
            for (int l = 0; l < BgSlots; l++) { BgDress(a.bit[l], cards[l], false); BgDress(b.bit[l], cards[l], true); CuShow(b.tag[l], false); b.number[l].enabled = false; } foreach (BgHand h in new[] { a, b }) CuShow(h.pillar, false); Image[] slab = Enumerable.Range(0, BgSlabs).Select(i => BgSlab(stage, i)).ToArray(); foreach (BgHand h in new[] { a, b }) { h.face?.transform.SetAsLastSibling(); h.ring?.transform.SetAsLastSibling(); }
            Image paw = TcPaw(stage, me); float peck = 0f; Vector2 lit = new Vector2(F.LiveBorgne.CellX(6), F.LiveBorgne.CellY(6)); BgSpot spot = BgLit(stage);
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return; if (now - peck > 4f) { peck = now; c.peckAt = now; c.pecks = 2; c.pecked = 2; } BgPose(c, now, lit, 0f, 0f); BgGlow(spot, now, lit, 1f);
                if (paw != null) { LivePut(paw, 261f, BgHandY - 66f - 11f * Mathf.Abs(Mathf.Sin(now * 4f))); LiveTurn(paw, 180f); paw.transform.localScale = Vector3.one * 0.36f; }
            });
        }

        // ------------------------------------------------------------------ la case éclairée, et les dalles

        /// <summary>La case à remplir : un cadre d'or qui respire, et un point d'interrogation.</summary>
        private sealed class BgSpot { public RectTransform root; public Image glow; public LiveStroke frame; public TextMeshProUGUI ask; }

        private BgSpot BgLit(RectTransform stage)
        {
            var s = new BgSpot { root = CuPoint("Case", stage) }; s.glow = ToyPiece(s.root, "mini_lueur", -120, -120, 240, 240); if (s.glow != null) s.glow.color = BgGold; s.frame = LiveInk(s.root, "Cadre", 7f, BgGold, 0f, 0f);
            const float h = 64f, r = 9f; s.frame.Clear().Dot(-h + r, -h, true).Dot(h - r, -h, false).Dot(h, -h + r, false).Dot(h, h - r, false).Dot(h - r, h, false).Dot(-h + r, h, false).Dot(-h, h - r, false).Dot(-h, -h + r, false).Dot(-h + r, -h, false).Done(); s.ask = LiveOutlined(FairTxt(s.root, "?", -60, -64, 120, 124, 92, BgGold)); return s;
        }

        private static void BgGlow(BgSpot s, float now, Vector2 at, float alpha)
        {
            bool on = alpha > 0.01f; if (s.root.gameObject.activeSelf != on) s.root.gameObject.SetActive(on); if (!on) return; float beat = 0.5f + 0.5f * Mathf.Sin(now * 4.4f);
            LivePut(s.root, at.x, at.y); s.root.localScale = Vector3.one * (1f + 0.03f * beat); LiveShow(s.glow, alpha * (0.12f + 0.16f * beat)); LiveShow(s.frame, alpha * (0.65f + 0.35f * beat)); LiveShow(s.ask, alpha * (0.6f + 0.4f * beat));
        }

        private Image BgSlab(RectTransform stage, int i) => ToyPiece(stage, Bg("dalle_" + i * 2 % 3), i * BgSlabW - 8f, BgSlabY, 400, 132);

        // ------------------------------------------------------------------ la partie

        /// <summary>Le morceau sous ce point de l'écran (siège * 3 + emplacement), -1 : aucun. Un peu plus large que lui : on clique vite.</summary>
        private static int BgUnder(int all, float x, float y)
        {
            if (Mathf.Abs(y - BgHandY) > 88f) return -1; for (int k = 0; k < all * BgSlots; k++) if (Mathf.Abs(x - F.LiveBorgne.SlotX(all, k / BgSlots, k % BgSlots)) <= 76f) return k; return -1;
        }

        /// <summary>Tests : le milieu d'un morceau tenu, à l'écran.</summary>
        public Vector2 DebugBorgneSlot(int seat, int slot) => new Vector2(F.LiveBorgne.SlotX(_lv != null ? _lv.borgne.stuns.Count : 4, seat, slot), BgHandY);

        private void BgBuild(RectTransform world, RectTransform top, F.FlowView f)
        {
            List<F.SeatV> seats = f.seats.OrderBy(s => s.player).ToList(); int all = seats.Count, held = all * BgSlots, mine = Mathf.Clamp(_v != null ? _v.playerId : 0, 0, all - 1); List<string> hero = seats.Select(s => Deck.Authority.ArcanaAuthority.ToArcana(s.classId)).ToList(); float[] px = Enumerable.Range(0, all).Select(s => F.LiveBorgne.SlotX(all, s, 1)).ToArray();

            // ---- du fond vers le devant : la grotte, la carte, la marée, puis chacun sur sa dalle avec sa planche
            RectTransform stage = CuStage(world); BgCave cave = BgSet(stage); BgSpot spot = BgLit(stage); BgBit[] map = Enumerable.Range(0, F.LiveBorgne.Cols * F.LiveBorgne.Rows).Select(i => BgMake(stage, 0)).ToArray(); foreach (BgBit b in map) b.root.gameObject.SetActive(false);
            RectTransform sea = BgSea(stage); BgHand[] hand = Enumerable.Range(0, all).Select(s => BgHold(stage, hero[s], s == mine, px[s])).ToArray(); Image[] slab = Enumerable.Range(0, BgSlabs).Select(i => BgSlab(stage, i)).ToArray(); foreach (BgHand h in hand) { h.face?.transform.SetAsLastSibling(); h.ring?.transform.SetAsLastSibling(); foreach (Image s in h.star) s?.transform.SetAsLastSibling(); }
            RectTransform foam = BgSea(stage); foam.gameObject.SetActive(false); Image[] splash = Enumerable.Range(0, all).Select(i => ToyPiece(stage, Bg("souffle"), 0, 0, 150, 140)).ToArray(); foreach (Image i in splash) CuShow(i, false);
            Image[] paw = hero.Select(h => TcPaw(stage, h)).ToArray(); Image ghost = TcPaw(stage, hero[mine]); foreach (Image p in paw.Concat(new[] { ghost })) CuShow(p, false); BgFlight[] air = Enumerable.Range(0, 3).Select(i => new BgFlight { bit = BgMake(stage, 0) }).ToArray(); foreach (BgFlight q in air) q.bit.root.gameObject.SetActive(false);
            LiveTimer(top, 1836, 122);

            // ---- derrière la porte : la salle du trésor, vide, et sa pancarte
            RectTransform room = CuPoint("Salle", CuStage(top), 960f, 540f); LivePut(LiveDecor(room, Bg("salle"), StageW, StageH, UiKit.Ochre), 0f, 0f); Image[] guest = hero.Select(h => ToyPiece(room, "lien_rond_" + h, 0, 0, 160, 160)).ToArray(); RectTransform sign = CuPoint("Pancarte", room); ToyPiece(sign, Bg("pancarte"), -410, 0, 820, 384);
            LiveFit(FairTxt(sign, "Merci ! Mais le trésor est sur une autre case.", -345, 116, 690, 234, 62, BgInk), 30f); room.gameObject.SetActive(false);

            int[] ids = Enumerable.Repeat(-1, held).ToArray(), cried = new int[all]; float[] bornAt = Enumerable.Repeat(-9f, held).ToArray(), swapAt = Enumerable.Repeat(-9f, held).ToArray(), awayTo = Enumerable.Repeat(-9f, held).ToArray(), lift = new float[held], pawAt = Enumerable.Repeat(-9f, all).ToArray(), stunAt = Enumerable.Repeat(-9f, all).ToArray(), goneAt = Enumerable.Repeat(float.MaxValue, BgSlabs).ToArray();
            bool first = true, dropped = false, rolls = false, chord = false; int landing = -1; float openAt = float.MaxValue, landAt = -9f, overAt = -1f, waveAt = -9f, tide = 905f; Vector2 lit = BgEye;
            _mapAnim.Add((now, st) =>
            {
                if (_lv == null || world == null) return; F.BorgneV m = _lv.borgne; if (m.hands.Count < held || m.stuns.Count < all || m.map.Count == 0) return; bool play = _liveT >= 0f && !_lv.over;
                if (first) { for (int i = 0; i < Mathf.Clamp(m.floors - m.floor, 0, BgSlabs); i++) goneAt[BgWeak[i]] = -9f; cave.roll = m.good; for (int k = 0; k < held; k++) ids[k] = m.hands[k].id; for (int s = 0; s < all; s++) cried[s] = m.shows.Where(q => q.seat == s).Select(q => q.serial).DefaultIfEmpty(0).Max(); if (_liveT > 0.5f) openAt = -9f; }
                if (_liveT >= 0f && openAt == float.MaxValue) { openAt = now; Sfx.Play("mini_borgne_papier", 0.7f); }
                int from = Mathf.Clamp(m.seat, 0, all - 1) * BgSlots + Mathf.Clamp(m.slot, 0, BgSlots - 1);

                // ---- ce que l'hôte annonce : un bon morceau, un mauvais, le perroquet, quelqu'un qui montre
                if (LiveNew(0, m.good))
                {
                    int cell = m.cells[Mathf.Min(m.good + F.LiveBorgne.Given - 1, m.cells.Count - 1)]; landing = m.good + F.LiveBorgne.Given - 1; landAt = now + BgFly; Launch(now, m, from, new Vector2(F.LiveBorgne.CellX(cell), F.LiveBorgne.CellY(cell)), true); bornAt[from] = now + 0.6f; Sfx.Play("mini_borgne_vole", 0.6f);
                    int n = m.good; At(now + BgFly, () => { if (world == null) return; BgChord(cave, Now, n, true); Sfx.Play("mini_borgne_accord_" + Mathf.Clamp(n - 1, 0, 8), 0.95f); if (n < m.goal) Sfx.Play("mini_borgne_meule", 0.7f, 1f, 0.12f); });
                }
                if (LiveNew(1, m.bad))
                {
                    Launch(now, m, from, lit, false); awayTo[from] = now + 1.02f; stunAt[from / BgSlots] = now + 0.35f; Sfx.Play("mini_borgne_vole", 0.6f); int n = m.bad, near = Enumerable.Range(0, BgSlabs).Where(i => goneAt[i] == float.MaxValue).OrderBy(i => Mathf.Abs((i + 0.5f) * BgSlabW - px[from / BgSlots])).DefaultIfEmpty(-1).First(); if (near >= 0) goneAt[near] = now + 0.62f;
                    At(now + 0.3f, () => { if (world == null) return; BgChord(cave, Now, n * 5, false); Sfx.Play("mini_borgne_faux", 0.95f); LivePop(960f, 590f, "FAUSSE NOTE !", BgHot); Sfx.Play("mini_borgne_dalle", 0.95f, 1f, 0.3f); }); At(now + 0.62f, () => { if (world != null) LiveShake(16f); });
                }
                if (LiveNew(2, m.knock)) { cave.peckAt = now; cave.pecks = m.knocks; cave.pecked = 0; }
                for (int k = 0; k < held; k++) if (ids[k] != m.hands[k].id) { ids[k] = m.hands[k].id; if (first) continue; if (k == from && now < landAt + 0.3f) bornAt[k] = now + 0.6f; else { swapAt[k] = now + 0.35f; Sfx.Play("mini_borgne_papier", 0.45f, 1.1f, 0.35f); } }

                // ---- ma souris : jouer un des miens, montrer celui d'un autre
                int over = play && !(m.stuns[mine] > 0f) ? BgUnder(all, _fairMx, _fairMy) : -1; bool own = over >= 0 && over / BgSlots == mine; if (over >= 0 && (now < bornAt[over] || now < awayTo[over])) over = -1;
                if (over >= 0 && (_fairClick || _liveRight)) { if (!own) _liveAct = F.LiveBorgne.Show + over; else if (_fairClick) _liveAct = F.LiveBorgne.Play + over % BgSlots; }

                // ---- la carte : ce qui est posé, la case éclairée, et le dessin coupé qui l'attend
                int next = m.map.Count; bool lands = landing >= 0 && now < landAt; for (int i = 0; i < map.Length; i++)
                {
                    bool on = i < m.map.Count && !(lands && i >= landing) && !(_lv.over && i == map.Length - 1); if (map[i].root.gameObject.activeSelf != on) map[i].root.gameObject.SetActive(on); if (!on) continue; BgDress(map[i], m.map[i], false); LivePut(map[i].root, F.LiveBorgne.CellX(m.cells[i]), F.LiveBorgne.CellY(m.cells[i]));
                    float punch = i == landing ? Mathf.Clamp01(1f - (now - landAt) / 0.2f) : 0f; map[i].root.localScale = Vector3.one * (BgOnMap * (1f + 0.12f * punch)); bool tail = i == m.map.Count - 1 && !_lv.over; if (map[i].half[1] != null) map[i].half[1].transform.localScale = Vector3.one * (tail ? 1.03f + 0.05f * Mathf.Sin(now * 4.4f) : 1f);
                }
                if (next < m.cells.Count && !lands) lit = new Vector2(F.LiveBorgne.CellX(m.cells[next]), F.LiveBorgne.CellY(m.cells[next])); BgGlow(spot, now, lit, _lv.over || lands || _liveT < -0.6f ? 0f : 1f); if (spot.ask.enabled) spot.ask.enabled = !air.Any(q => !q.good && now - q.at < 1f);

                // ---- la marée : elle monte jusqu'aux planches quand le temps est passé
                float gone = 1f - Mathf.Clamp01(_lv.left / F.LiveBorgne.Seconds); if (!_lv.over) tide = Mathf.Lerp(905f, 668f, gone); BgWave(sea, now, tide, 22f); if (play && now - waveAt > (_lv.left < 12f ? 2.1f : 4.2f)) { waveAt = now; Sfx.Play("mini_borgne_maree", 0.18f + 0.4f * gone); }
                for (int i = 0; i < BgSlabs; i++) { float u = now - goneAt[i]; if (slab[i] == null) continue; bool on = goneAt[i] == float.MaxValue || u < 0.6f; CuShow(slab[i], on); if (!on) continue; float fall = goneAt[i] == float.MaxValue || u < 0f ? 0f : u, hint = goneAt[i] != float.MaxValue && u < 0f && u > -0.3f ? 3f * Mathf.Sin(now * 60f) : 0f; LivePut(slab[i], i * BgSlabW + 192f + hint, BgSlabY + 66f + 1500f * fall * fall); LiveTurn(slab[i], (i % 2 == 0 ? 34f : -34f) * fall); }

                // ---- les mains
                float flood = _lv.over && overAt >= 0f && LiveLevel(_lv) < 2 ? now - overAt : -1f; for (int s = 0; s < all; s++) Hand(now, s, m, over, flood);
                Shows(now, m, over, own); foreach (BgFlight q in air) Fly(now, q); BgPose(cave, now, lit, lands ? m.good - 1 : m.good, chord ? EtSmooth((now - overAt - 0.75f) / 0.8f) : 0f);
                if (_lv.over) { if (overAt < 0f) { overAt = now; foreach (Image p in paw.Concat(new[] { ghost })) CuShow(p, false); } Ending(now, now - overAt); } first = false;
            });

            void Launch(float now, F.BorgneV m, int k, Vector2 to, bool good)
            {
                BgFlight q = air.OrderBy(a => a.at).First(); q.at = now; q.good = good; q.from = new Vector2(F.LiveBorgne.SlotX(all, k / BgSlots, k % BgSlots), BgHandY); q.to = to; q.v = m.last; q.blind = k / BgSlots == mine && !m.bare; q.bit.root.gameObject.SetActive(true); q.bit.root.SetAsLastSibling();
            }

            // un morceau en vol : il se retourne en route si c'était un des miens ; faux, il tremble au bord de la carte et revient dans la main
            void Fly(float now, BgFlight q)
            {
                float t = now - q.at; bool on = t >= 0f && t < (q.good ? BgFly : 1.02f) && !(_lv.over && !q.good && t > 0.62f); if (q.bit.root.gameObject.activeSelf != on) q.bit.root.gameObject.SetActive(on); if (!on) return;
                float u = q.good ? EtSmooth(t / BgFly) : t < 0.3f ? EtSmooth(t / 0.3f) : t < 0.66f ? 1f : 1f - EtSmooth((t - 0.66f) / 0.36f), arc = Mathf.Sin(u * Mathf.PI), shake = !q.good && t > 0.28f && t < 0.66f ? 9f * Mathf.Sin(now * 62f) : 0f; Vector2 p = Vector2.Lerp(q.from, q.to, u);
                LivePut(q.bit.root, p.x + shake, p.y - 46f * arc); float z = Mathf.Lerp(BgInHand, BgOnMap, u) * (1f + 0.16f * arc); bool back = q.blind && t < BgFlip && BgTurnOver(q.bit, t, z); if (!q.blind || t >= BgFlip) q.bit.root.localScale = Vector3.one * z; if (q.blind && !q.good && t > 1.02f - BgFlip) back = !BgTurnOver(q.bit, t - 1.02f + BgFlip, z);
                BgDress(q.bit, q.v, back); LiveTurn(q.bit.root, q.good ? 0f : 0.8f * shake); Color c = !q.good && t > 0.28f && t < 0.66f ? Color.Lerp(Color.white, BgHot, 0.55f) : Color.white; if (q.bit.paper != null) q.bit.paper.color = c;
            }

            void Hand(float now, int s, F.BorgneV m, int over, float flood)
            {
                BgHand h = hand[s]; float x = px[s], hit = now - stunAt[s], swing = hit >= 0f && hit < 2.5f ? 7f * Mathf.Exp(-1.3f * hit) * Mathf.Sin(hit * 9f) : 0.5f * Mathf.Sin(now * 1.1f + s), y = 0f, sink = 0f; bool dizzy = m.stuns[s] > 0f && !_lv.over;
                if (flood >= 0f) { bool fell = m.floor <= 0; float u = flood - (fell ? 0.7f + 0.09f * s : 0f), raise = EtSmooth((flood - (fell ? 1.2f : 0.1f)) / 0.8f); if (fell && u > 0f) sink = Mathf.Min(1100f * u * u, 230f) * (1f - raise); y = sink - raise * 215f + (raise > 0f ? 7f * Mathf.Sin(now * 2.1f + s * 1.4f) : 0f); swing = raise * 5f * Mathf.Sin(now * 1.7f + s) + 14f * (s % 2 == 0 ? 1f : -1f) * Mathf.Clamp01(sink / 230f); }
                LivePut(h.root, x, BgFeet + y); LiveTurn(h.root, swing); if (h.pillar != null) { LivePut(h.pillar, x, BgSlabY + 68f + (flood > 0.62f && m.floor <= 0 ? 900f * (flood - 0.62f) * (flood - 0.62f) : 0f)); }
                bool bare = goneAt[Mathf.Clamp(Mathf.FloorToInt(x / BgSlabW), 0, BgSlabs - 1)] < now; float tilt = (dizzy ? 12f * Mathf.Sin(now * 8f) : bare ? 5f * Mathf.Sin(now * 3.1f + s) : 0f) + swing * 0.6f, hop = _lv.over && LiveLevel(_lv) == 2 ? 18f * Mathf.Abs(Mathf.Sin(now * 6f + s)) : 0f;
                if (h.face != null) { LivePut(h.face, x, 858f + y - hop); LiveTurn(h.face, tilt); } if (h.ring != null) LivePut(h.ring, x, 858f + y - hop);
                for (int i = 0; i < h.star.Length; i++) { CuShow(h.star[i], dizzy); if (!dizzy || h.star[i] == null) continue; float a = now * 4.2f + i * 2.09f; LivePut(h.star[i], x + 62f * Mathf.Cos(a), 806f + 15f * Mathf.Sin(a)); }
                for (int l = 0; l < BgSlots; l++)
                {
                    int k = s * BgSlots + l; BgBit b = h.bit[l]; bool mineBack = s == mine && !m.bare, back = mineBack || now < openAt, on = now >= bornAt[k] && now >= awayTo[k]; if (b.root.gameObject.activeSelf != on) b.root.gameObject.SetActive(on);
                    lift[k] = Mathf.Lerp(lift[k], k == over ? 1f : 0f, 1f - Mathf.Exp(-18f * Mathf.Min(0.1f, Time.unscaledDeltaTime))); float z = BgInHand * (1f + 0.07f * lift[k]) * (bornAt[k] > 0f ? SeBounce((now - bornAt[k]) / 0.24f) : 1f), wait = now - openAt - 0.05f * k, swap = now - swapAt[k]; bool old = false;
                    if (!mineBack && wait >= -0.05f * k && wait < BgFlip) back = wait < 0f || BgTurnOver(b, wait, z); else if (swap < 0f && swapAt[k] > 0f) old = true; else if (swap < BgFlip && swapAt[k] > 0f) old = BgTurnOver(b, swap, z);
                    if (!(wait >= 0f && wait < BgFlip && !mineBack) && !(swap >= 0f && swap < BgFlip && swapAt[k] > 0f)) b.root.localScale = Vector3.one * z;
                    if (!old) BgDress(b, m.hands[k], back); int called = m.shows.Count(q => q.to == s && q.slot == l); bool leaves = called >= Mathf.Max(1, all - 1); LivePut(b.root, BgOffset(l) + (leaves ? 4f * Mathf.Sin(now * 55f) : 0f), BgHandY - BgFeet - 9f * lift[k]);
                    if (b.back != null) b.back.color = dizzy ? UiKit.Hex(0xa8a0a8) : k == over ? UiKit.Hex(0xfff2cf) : Color.white; CuShow(h.tag[l], on && !b.back.enabled); h.number[l].enabled = on && !b.back.enabled;
                }
            }

            // les pattes : chacune montre un morceau, celle de l'ami qui a crié en dernier arrive d'un coup ; la mienne, en transparence, là où je vais crier
            void Shows(float now, F.BorgneV m, int over, bool own)
            {
                for (int s = 0; s < all; s++)
                {
                    F.BorgneShowV q = _lv.over ? null : m.shows.FirstOrDefault(k => k.seat == s); CuShow(paw[s], q != null); if (q == null || paw[s] == null) continue; if (q.serial != cried[s]) { cried[s] = q.serial; pawAt[s] = now; Sfx.Play("mini_borgne_montre", q.to == mine ? 0.9f : 0.55f, 0.94f + 0.05f * s); }
                    List<int> with = m.shows.Where(k => k.to == q.to && k.slot == q.slot).Select(k => k.seat).OrderBy(k => k).ToList(); float off = (with.IndexOf(s) - (with.Count - 1) * 0.5f) * 44f, come = 1f - EtSmooth((now - pawAt[s]) / 0.13f), tap = now - pawAt[s] < 1.2f ? 12f * Mathf.Abs(Mathf.Sin((now - pawAt[s]) * 8f)) : 3f * Mathf.Abs(Mathf.Sin(now * 3f + s));
                    LivePut(paw[s], F.LiveBorgne.SlotX(all, q.to, q.slot) + off, BgHandY - 66f - 70f * come - tap); LiveTurn(paw[s], 180f + off * 0.22f); paw[s].transform.localScale = Vector3.one * 0.36f; LiveShow(paw[s], Mathf.Clamp01((F.LiveBorgne.ShowTime - (_liveT - q.at)) / 0.35f));
                }
                bool aims = over >= 0 && !own && !_lv.over && !m.shows.Any(k => k.seat == mine && k.to == over / BgSlots && k.slot == over % BgSlots); LiveShow(ghost, aims ? 0.55f : 0f); if (!aims || ghost == null) return; int already = m.shows.Count(k => k.to == over / BgSlots && k.slot == over % BgSlots); float beside = already > 0 ? 22f * (already + 1) : 0f; LivePut(ghost, F.LiveBorgne.SlotX(all, over / BgSlots, over % BgSlots) + beside, BgHandY - 70f); LiveTurn(ghost, 180f + beside * 0.22f); ghost.transform.localScale = Vector3.one * 0.36f;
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
                if (t > BgFly + 0.12f && !chord) { chord = true; for (int i = 0; i < BgKeys; i++) cave.keyAt[i] = now + 0.02f * i; for (int i = 0; i < cave.puffAt.Length; i++) cave.puffAt[i] = now + 0.05f * i; Sfx.Play("mini_borgne_porte", 1f); LiveShake(8f); }
                BgBit cross = map[map.Length - 1]; bool on = chord && m.map.Count == map.Length; if (cross.root.gameObject.activeSelf != on) cross.root.gameObject.SetActive(on); if (on) { BgDress(cross, m.map[map.Length - 1], false); LivePut(cross.root, F.LiveBorgne.CellX(m.cells[map.Length - 1]), F.LiveBorgne.CellY(m.cells[map.Length - 1])); cross.root.localScale = Vector3.one * (BgOnMap * SeBounce((t - BgFly - 0.12f) / 0.25f)); }
                // on entre par la porte : elle grandit jusqu'à remplir l'écran, et ne vient au milieu que lorsque la grotte est assez grande pour en couvrir le bord droit
                float go = Mathf.Clamp01((t - 1.1f) / 0.45f), z = 1f + 6f * go * go; if (go > 0f && go < 1f) { Vector2 d = new Vector2(BgDoor.x - 960f, BgDoor.y + 20f - 540f); float aside = 1f - Mathf.Clamp01((z - 1f) * (StageW - BgDoor.x) / d.x); world.localScale = Vector3.one * z; world.anchoredPosition = new Vector2(960f + d.x * (aside - z), -540f - d.y * (aside - z)); }
                bool inside = go >= 1f; if (room.gameObject.activeSelf != inside) room.gameObject.SetActive(inside); if (!inside) return; float e = t - 1.55f; room.localScale = Vector3.one * (1f + 0.14f * (1f - EtSmooth(e / 0.45f)));
                if (!rolls) { rolls = true; Sfx.Play("mini_borgne_pancarte", 1f, 1f, 0.3f); } float fall = Mathf.Clamp01((e - 0.35f) / 0.3f), bounce = e > 0.65f ? 22f * Mathf.Exp(-5f * (e - 0.65f)) * Mathf.Abs(Mathf.Cos((e - 0.65f) * 13f)) : 0f; LivePut(sign, 0f, Mathf.Lerp(-960f, -520f, fall * fall) - bounce); LiveTurn(sign, e > 0.65f ? 2.4f * Mathf.Exp(-2.5f * (e - 0.65f)) * Mathf.Sin((e - 0.65f) * 9f) : 0f);
                for (int s = 0; s < all; s++) { if (guest[s] == null) continue; float side = s % 2 == 0 ? -1f : 1f, spotX = side * (330f + 170f * (s / 2)), run = EtSmooth((e - 0.06f * s) / 0.45f), sad = EtSmooth((e - 0.75f) / 0.25f); LivePut(guest[s], Mathf.Lerp(side * 1150f, spotX, run), 92f - 40f * Mathf.Abs(Mathf.Sin(run * 9.4f)) * (1f - run) + 12f * sad); LiveTurn(guest[s], side * 13f * sad); guest[s].transform.localScale = new Vector3(0.86f, 0.86f - 0.06f * sad, 1f); }
            }
        }

        /// <summary>L'eau : une bande de vagues qui se répète, et le bleu du fond dessous.</summary>
        private RectTransform BgSea(RectTransform stage)
        {
            RectTransform sea = CuPoint("Eau", stage); for (int i = 0; i < 6; i++) ToyPiece(sea, Bg("eau"), 480f * i, -30f, 481, 200); FairBox(sea, -480f, 168f, 2900f, 500f, BgDeep, "Fond de l'eau"); return sea;
        }

        private static void BgWave(RectTransform sea, float now, float y, float speed) => LivePut(sea, -480f + Mathf.Repeat(now * speed, 480f), y + 4f * Mathf.Sin(now * 1.3f));
    }
}
