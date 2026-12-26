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
    /// Les mini-jeux du lot 5 : Aux Frontières du Champ. Tout le monde voit le même troupeau. L'hôte dit ce que fait chaque vache ; laquelle était fausse, il ne le dit
    /// qu'une fois la photo prise, et tout le temps au possédé. Où se posent les vaches : LiveChamp (SlotX, SlotY), pour que les robots et les essais visent juste ;
    /// les images : Docs/maquette-vfx/minijeux5.js.
    /// </summary>
    public sealed partial class CombatScreen
    {
        // ================================================================== AUX FRONTIÈRES DU CHAMP

        /// <summary>Le fond du pré, du plus loin au plus près : le milieu, le sol, la largeur, la hauteur.</summary>
        private static readonly (string name, float x, float y, float w, float h)[] ChampFar =
        {
            ("silo", 650f, 556f, 150f, 330f), ("cabane", 930f, 566f, 150f, 220f), ("meule", 1440f, 590f, 300f, 210f), ("grange", 300f, 600f, 460f, 370f), ("camion", 1745f, 690f, 348f, 230f)
        };
        /// <summary>Ce que fait une vache, dans l'ordre de LiveChamp : son image, la hauteur de l'image, et la sienne, des sabots au sommet.</summary>
        private static readonly string[] ChampActs = { "vache", "debout", "masque", "montre", "the", "couchee", "vache" };
        private static readonly float[] ChampTall = { 250f, 370f, 350f, 250f, 330f, 250f, 250f }, ChampTop = { 222f, 344f, 324f, 222f, 306f, 190f, 222f };
        private const float ChampChip = 54f, ChampGap = 50f, ChampPrintW = 106f, ChampPrintH = 120f, ChampPinAt = 1.15f;   // les médaillons, et de l'un à l'autre ; une photo ; quand elle arrive à sa pince
        private static readonly Color ChampHot = UiKit.Hex(0xf0624a);

        /// <summary>Une vache est plus grande devant que derrière.</summary>
        private static float ChampSize(float y) => Mathf.Lerp(0.68f, 0.86f, (y - 755f) / 190f);

        /// <summary>Le fond du pré. Rend les deux épouvantails : ils se penchent.</summary>
        private Image ChampScene(RectTransform world)
        {
            foreach ((string name, float x, float y, float w, float h) in ChampFar) ToyPiece(world, "mini_champ_" + name, x - w * 0.5f, y - h, w, h, 0.5f, 1f);
            return ToyPiece(world, "mini_champ_epouvantails", 1150f - 174f, 655f - 255f, 348, 255, 0.5f, 1f);
        }

        /// <summary>La ficelle où l'on pend les photos : une pince par photo qu'il faut, et sa place vide. Rend les photos ; chacune est déjà à sa place.</summary>
        private Image[] ChampLine(RectTransform parent, float mid, int need)
        {
            float half = need * 66f + 44f, sag = half * 0.036f; float Sag(float x) { float a = (x - mid) / half; return 74f + sag * (1f - a * a); } int bits = need * 2 + 2; float[] lean = { -3f, 2f, -1.5f, 3f, -2.5f, 1.5f };
            foreach ((float w, Color c) in new[] { (9f, UiKit.Ink), (4.5f, LiveRed) }) for (int i = 0; i < bits; i++)
            {
                float x0 = mid - half + 2f * half * i / bits, x1 = mid - half + 2f * half * (i + 1) / bits, y0 = Sag(x0), y1 = Sag(x1); Image s = FairBox(parent, 0, 0, Vector2.Distance(new Vector2(x0, y0), new Vector2(x1, y1)) + 3f, w, c, "Ficelle"); LivePut(s, (x0 + x1) * 0.5f, (y0 + y1) * 0.5f); LiveTurn(s, Mathf.Atan2(y1 - y0, x1 - x0) * Mathf.Rad2Deg);
            }
            return Enumerable.Range(0, need).Select(i =>
            {
                float x = mid + (i - (need - 1) * 0.5f) * 132f, y = Sag(x); Image print = ToyPiece(parent, "mini_champ_photo_1", x - ChampPrintW * 0.5f, y - 8f, ChampPrintW, ChampPrintH); if (print != null) LiveTurn(print, lean[i % lean.Length]); ToyPiece(parent, "mini_champ_pince", x - 13f, y - 21f, 26, 43); return print;
            }).ToArray();
        }

        private static void ChampHang(Image[] print, int hung) { for (int i = 0; i < print.Length; i++) if (print[i] != null) print[i].color = i < hung ? Color.white : new Color(0.05f, 0.05f, 0.12f, 0.42f); }

        private static Vector2 ChampPin(Image[] print, int i) { Image p = print.Length == 0 ? null : print[Mathf.Clamp(i, 0, print.Length - 1)]; if (p == null) return new Vector2(960f, 126f); Vector2 a = p.rectTransform.anchoredPosition; return new Vector2(a.x, -a.y); }

        // ------------------------------------------------------------------ une vache

        /// <summary>Une vache à l'écran : son point d'attache est entre ses sabots.</summary>
        private sealed class ChampCow { public RectTransform root; public Image body; public int act = -1, coat = -1; public float x, y, size = 1f, top = ChampTopGrazes, actAt = -10f; public bool on; }
        private const float ChampTopGrazes = 222f;

        private ChampCow[] ChampCows(RectTransform stage, int n)
        {
            return Enumerable.Range(0, n).Select(i => { RectTransform root = CuPoint("Vache " + i, stage); var c = new ChampCow { root = root, body = ToyPiece(root, "mini_champ_vache_0", -180, -242, 360, 250, 0.5f, 1f) }; root.gameObject.SetActive(false); return c; }).ToArray();
        }

        /// <summary>u : où elle en est de ce qu'elle fait, de 0 à 1 ; walks : elle marche ; k : son numéro, pour qu'elles ne respirent pas toutes ensemble.</summary>
        private void ChampPose(ChampCow c, float now, bool on, float x, float y, int face, int coat, int act, float u, bool walks, int k)
        {
            c.on = on; if (c.root.gameObject.activeSelf != on) c.root.gameObject.SetActive(on); act = Mathf.Clamp(act, 0, ChampActs.Length - 1);
            if (c.act != act || c.coat != coat) { if (c.act >= 0 && c.act != act) c.actAt = now; c.act = act; c.coat = coat; SeSwap(c.body, "mini_champ_" + ChampActs[act] + "_" + coat); if (c.body != null) c.body.rectTransform.sizeDelta = new Vector2(360f, ChampTall[act]); }
            float hop = act == F.LiveChamp.Hops ? 4f * u * (1f - u) : 0f, step = walks ? Mathf.Sin(now * 9f + k * 2f) : 0f, jolt = Mathf.Sin(Mathf.Clamp01((now - c.actAt) / 0.2f) * Mathf.PI), breath = Mathf.Sin(now * 2.1f + k * 1.7f);
            c.x = x; c.y = y; c.size = ChampSize(y); c.top = Mathf.MoveTowards(c.top, ChampTop[act], 900f * Mathf.Min(0.1f, Time.unscaledDeltaTime)); LivePut(c.root, x, y); c.root.localScale = new Vector3(face < 0 ? -c.size : c.size, c.size, 1f);
            if (c.body == null) return;
            LivePut(c.body, 0f, 8f - 74f * hop - 8f * Mathf.Abs(step)); LiveTurn(c.body, 2.2f * step - 5f * hop); c.body.transform.localScale = new Vector3(1f - 0.07f * jolt, 1f + 0.13f * jolt + 0.012f * breath, 1f);
        }

        /// <summary>Le viseur autour d'une vache : où, et à quelle taille. Quand elle est debout, on vise la tête et les épaules.</summary>
        private static float ChampAim(ChampCow c, out Vector2 at) { float tall = c.top * c.size; at = new Vector2(c.x, c.y - Mathf.Max(tall * 0.5f, tall - 105f)); return 1.12f * c.size; }

        /// <summary>Celles de devant passent devant.</summary>
        private static void ChampSort(ChampCow[] cows) { foreach (ChampCow c in cows.OrderBy(c => c.y)) c.root.SetAsLastSibling(); }

        // ------------------------------------------------------------------ qui montre quoi

        /// <summary>Au-dessus d'une vache qu'on montre : le médaillon de chacun, le premier d'abord, et un rond vide pour chaque clic qui manque.</summary>
        private sealed class ChampCrowd { public Image[] chip, cross, hole; public Image ring; public int[] held; public float[] at; }

        private ChampCrowd ChampCrowdMake(RectTransform stage, List<F.SeatV> seats)
        {
            Image Hidden(Image i) { CuShow(i, false); return i; } int n = seats.Count;
            return new ChampCrowd
            {
                hole = Enumerable.Range(0, n * 3).Select(i => Hidden(ToyPiece(stage, "mini_passager_anneau", 0, 0, ChampChip - 6f, ChampChip - 6f))).ToArray(), ring = Hidden(ToyPiece(stage, "mini_passager_anneau", 0, 0, ChampChip + 12f, ChampChip + 12f)),
                chip = seats.Select(s => Hidden(ToyPiece(stage, LiveFace(s), 0, 0, ChampChip, ChampChip))).ToArray(), cross = seats.Select(s => Hidden(ToyPiece(stage, "mini_cube_croix", 0, 0, 34, 34))).ToArray(), held = Enumerable.Repeat(-1, n).ToArray(), at = Enumerable.Repeat(-10f, n).ToArray()
            };
        }

        /// <summary>pick : la vache que montre chacun ; order : le premier qui l'a fait en tête ; crew : combien il en faut ; since : depuis quand la photo est prise (moins que zéro : elle ne l'est pas) ; heard : avec les bruits.</summary>
        private static void ChampCrowdPose(ChampCrowd c, float now, int[] pick, List<int> order, int mine, int crew, ChampCow[] cows, int shot, bool good, float since, bool heard)
        {
            int holes = 0; bool told = since >= 0f;
            for (int s = 0; s < c.chip.Length; s++)
            {
                int p = pick[s]; if (p != c.held[s]) { c.held[s] = p; if (p >= 0) { c.at[s] = now; if (heard) Sfx.Play("mini_champ_prete", s == mine ? 0.5f : 0.35f, 0.72f + 0.16f * pick.Count(k => k == p)); } }
                bool on = p >= 0 && p < cows.Length && (!told || p == shot); CuShow(c.chip[s], on); CuShow(c.cross[s], on && told && !good && since > 0.25f); if (s == mine) CuShow(c.ring, on); if (!on || c.chip[s] == null) continue;
                List<int> with = order.Where(k => k < pick.Length && pick[k] == p).Concat(Enumerable.Range(0, pick.Length).Where(k => pick[k] == p && !order.Contains(k))).ToList(); int rank = with.IndexOf(s), all = told ? with.Count : Mathf.Max(crew, with.Count);
                ChampCow w = cows[p]; float y = Mathf.Max(196f, w.y - (told && good ? 150f : w.top) * w.size - 36f), x0 = Mathf.Clamp(w.x, 40f + all * ChampGap * 0.5f, StageW - 40f - all * ChampGap * 0.5f), x = x0 + (rank - (all - 1) * 0.5f) * ChampGap, z = Mathf.Max(0.05f, SeBounce((now - c.at[s]) / 0.2f));
                if (told) { if (good) y -= 16f * Mathf.Abs(Mathf.Sin(since * 9f + s)) * Mathf.Clamp01(1.5f - since); else if (since < 0.7f) x += 5f * Mathf.Sin(now * 55f); }
                LivePut(c.chip[s], x, y); c.chip[s].transform.localScale = Vector3.one * z; c.chip[s].color = told && !good ? UiKit.Hex(0xff9a86) : Color.white; if (s == mine && c.ring != null) { LivePut(c.ring, x, y); c.ring.color = UiKit.Ochre; c.ring.transform.localScale = Vector3.one * z; } if (c.cross[s] != null) LivePut(c.cross[s], x + 17f, y + 18f);
                if (rank == 0) for (int k = with.Count; k < all && holes < c.hole.Length; k++) { Image h = c.hole[holes++]; if (h == null) continue; CuShow(h, true); LivePut(h, x0 + (k - (all - 1) * 0.5f) * ChampGap, y); h.transform.localScale = Vector3.one * (1f + 0.07f * Mathf.Sin(now * 6f + k)); h.color = new Color(1f, 1f, 1f, 0.8f + 0.2f * Mathf.Sin(now * 6f + k)); }
            }
            for (; holes < c.hole.Length; holes++) CuShow(c.hole[holes], false);
        }

        // ------------------------------------------------------------------ une photo

        /// <summary>L'éclair, puis ce qu'il découvre : le costume qui tombe et la chose qui se sauve, ou la photo d'une vache qui n'a rien demandé.</summary>
        private sealed class ChampShot { public Image flash, suit, thing, print; }

        private ChampShot ChampShotMake(RectTransform stage, RectTransform over)
        {
            var k = new ChampShot { suit = ToyPiece(stage, "mini_champ_costume_0", 0, 0, 360, 180, 0.5f, 1f), thing = ToyPiece(stage, "mini_champ_fuite_0", 0, 0, 300, 340, 0.5f, 1f), flash = ToyPiece(stage, "mini_lueur", 0, 0, 512, 512), print = ToyPiece(over, "mini_champ_photo_1", 0, 0, ChampPrintW, ChampPrintH) };
            foreach (Image i in new[] { k.suit, k.thing, k.flash, k.print }) CuShow(i, false); return k;
        }

        /// <summary>since : depuis l'éclair ; x, y, face, coat : la vache photographiée ; pin : où va la photo si c'était elle. La chose se sauve vers le bord le plus proche, et la photo sort de l'autre côté.</summary>
        private void ChampShotPose(ChampShot k, float now, float since, bool good, float x, float y, int face, int coat, Vector2 pin)
        {
            float s = ChampSize(y), z = 1f - since / 0.32f, mid = y - 130f * s; bool on = since >= 0f, left = x < 960f;
            CuShow(k.flash, on && z > 0f); if (on && z > 0f && k.flash != null) { LivePut(k.flash, x, mid); k.flash.transform.localScale = Vector3.one * (0.98f + 1.17f * (1f - z)); k.flash.color = new Color(1f, 0.985f, 0.9f, z); }
            // elle : le costume s'affaisse, la chose bondit et file vers le bord, sabots et clochette compris
            bool bare = on && good; float run = since - 0.3f, way = left ? -1f : 1f, gone = x + way * (90f * EtSmooth(run / 0.3f) + 900f * Mathf.Max(0f, run - 0.25f)); CuShow(k.suit, bare); CuShow(k.thing, bare && gone > -200f && gone < StageW + 200f);
            if (bare && k.suit != null) { SeSwap(k.suit, "mini_champ_costume_" + coat); float fall = SeBounce((since - 0.05f) / 0.3f); LivePut(k.suit, x, y + 8f); k.suit.transform.localScale = new Vector3((face < 0 ? -s : s) * Mathf.Lerp(0.8f, 1f, fall), s * Mathf.Lerp(1.9f, 1f, fall), 1f); }
            if (bare && k.thing != null) { SeSwap(k.thing, "mini_champ_fuite_" + (Mathf.Repeat(now, 0.24f) < 0.12f ? 0 : 1)); LivePut(k.thing, gone, y + 8f - 70f * Mathf.Sin(Mathf.Clamp01(run / 0.3f) * Mathf.PI) - (run > 0.3f ? 12f * Mathf.Abs(Mathf.Sin(now * 13f)) : 0f)); k.thing.transform.localScale = new Vector3(way * s, s, 1f); LiveTurn(k.thing, way * 7f); }
            // la photo sort de l'éclair, en grand ; la bonne monte à sa pince, l'autre tombe
            float rise = EtSmooth((since - 0.65f) / (ChampPinAt - 0.65f)), drop = Mathf.Max(0f, since - 0.95f), big = 0.6f + 1.2f * Mathf.Clamp01(since / 0.14f); CuShow(k.print, on && (good ? since < ChampPinAt : drop < 0.8f)); if (!on || k.print == null) return;
            SeSwap(k.print, good ? "mini_champ_photo_1" : "mini_champ_photo_2"); Vector2 from = new Vector2(x + (left ? 230f : -230f) * s, mid - 60f), p = good ? Vector2.Lerp(from, pin, rise) : from + new Vector2(0f, 900f * drop * drop); LivePut(k.print, p.x, p.y);
            k.print.transform.localScale = Vector3.one * (good ? Mathf.Lerp(big, 1f, rise) : big); LiveTurn(k.print, good ? 8f * (1f - rise) : 6f + 260f * drop); k.print.color = new Color(1f, 1f, 1f, good ? 1f : Mathf.Clamp01(1.6f - 2f * drop));
        }

        // ------------------------------------------------------------------ la consigne

        /// <summary>À la consigne, deux troupeaux : une vache se lève, puis une autre soulève sa tête. Je la montre, deux autres aussi, la photo part, et la chose se sauve.</summary>
        private void ChampTeaser(RectTransform world, F.FlowView f)
        {
            const float Each = 6.4f, Slips = 0.8f, Go = 1.2f, There = 2f, Tap = 2.2f, Shot = 3.7f; int[][] slots = { new[] { 0, 1, 4, 5 }, new[] { 0, 5, 4, 1 } }, coats = { new[] { 0, 1, 0, 1 }, new[] { 0, 0, 1, 1 } }, faces = { new[] { 1, -1, 1, -1 }, new[] { 1, -1, -1, 1 } }; int[] fake = { 1, 0 }, acts = { F.LiveChamp.Stands, F.LiveChamp.Breathes };
            RectTransform stage = CuStage(world); Image scare = ChampScene(stage); Image[] print = ChampLine(stage, 584f, 3); RectTransform herd = CuPoint("Troupeau", stage); ChampCow[] cow = ChampCows(herd, 4); ChampShot shot = ChampShotMake(stage, stage);
            List<F.SeatV> seats = f.seats.OrderBy(s => s.player).ToList(); int n = seats.Count, me = Mathf.Max(0, seats.FindIndex(s => _v != null && s.player == _v.playerId)), crew = F.LiveChamp.CrewAt(n); ChampCrowd crowd = ChampCrowdMake(stage, seats); List<int> first = Enumerable.Range(0, n).OrderBy(s => s == me ? 0 : 1).ToList(); var pick = new int[n];
            Image finder = ToyPiece(stage, "mini_champ_viseur", 0, 0, 320, 240); RectTransform hand = CuPoint("Souris", stage); Action<char> mouse = LbMouse(hand, 0f, 0f, 84f); Image dark = FairBox(world, -40, -40, StageW + 80, StageH + 80, UiKit.Ink, "Noir"); int scene = -1;
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return; float all = Mathf.Repeat(now - _liveAt, Each * 2f), t = Mathf.Repeat(all, Each); int k = all >= Each ? 1 : 0, she = fake[k]; bool told = t >= Shot;
                for (int i = 0; i < cow.Length; i++)
                {
                    int slot = slots[k][i], act = i == she ? t >= Slips && !told ? acts[k] : F.LiveChamp.Grazes : i == (she + 2) % 4 && t > 2.6f && t < 4.4f ? F.LiveChamp.Lies : F.LiveChamp.Grazes;
                    ChampPose(cow[i], now, i != she || !told, F.LiveChamp.SlotX[slot], F.LiveChamp.SlotY[slot], faces[k][i], coats[k][i], act, 0f, false, i);
                }
                if (scene != k) { scene = k; ChampSort(cow); }
                ChampCow it = cow[she]; float go = EtSmooth((t - Go) / (There - Go)), size = Mathf.Lerp(0.62f, ChampAim(it, out Vector2 to), go) * (t >= Tap && t < Tap + 0.12f ? 0.9f : 1f); Vector2 p = Vector2.Lerp(new Vector2(700f, 660f), to, go);
                for (int s = 0; s < n; s++) { int rank = first.IndexOf(s); pick[s] = rank < crew && t >= Tap + 0.55f * rank ? she : -1; }
                ChampCrowdPose(crowd, now, pick, first, me, crew, cow, she, true, told ? t - Shot : -1f, false); ChampShotPose(shot, now, told ? t - Shot : -1f, true, it.x, it.y, faces[k][she], coats[k][she], ChampPin(print, k)); ChampHang(print, k + (told && t - Shot >= ChampPinAt ? 1 : 0));
                CuShow(finder, !told); if (finder != null) { LivePut(finder, p.x, p.y); finder.transform.localScale = Vector3.one * size; finder.color = t >= Tap ? UiKit.Ochre : Color.white; }
                LivePut(hand, p.x + 196f * size, Mathf.Min(900f, p.y + 90f * size)); mouse(told ? ' ' : t >= Tap && t < Tap + 0.4f ? 'G' : 'M'); if (scare != null) LiveTurn(scare, 3.5f * Mathf.Clamp((it.x - 1150f) / 700f, -1f, 1f));
                LiveShow(dark, Mathf.Max(1f - Mathf.Clamp01(t / 0.25f), Mathf.Clamp01((t - Each + 0.25f) / 0.25f)));
            });
        }

        // ------------------------------------------------------------------ la partie

        /// <summary>Tests : où cliquer pour montrer cette vache.</summary>
        public Vector2 DebugChampCow(int i) { F.CowV c = _lv.champ.cows[i]; return new Vector2(c.x, c.y - 0.5f * ChampTopGrazes * ChampSize(c.y)); }

        private void ChampBuild(RectTransform world, RectTransform top, F.FlowView f)
        {
            const int Herd = F.LiveChamp.Herd;
            List<F.SeatV> seats = f.seats.OrderBy(s => s.player).ToList(); int all = seats.Count, mine = Mathf.Clamp(_v != null ? _v.playerId : 0, 0, all - 1); string Who(int s) => Caps(seats[Mathf.Clamp(s, 0, all - 1)].name);

            // ---- du fond vers le devant : le pré, le troupeau, le costume et la chose, puis qui montre quoi, et mon viseur
            RectTransform stage = CuStage(world); Image scare = ChampScene(stage), glow = ToyPiece(stage, "mini_lueur", 0, 0, 520, 520); CuShow(glow, false); RectTransform herd = CuPoint("Troupeau", stage); ChampCow[] cow = ChampCows(herd, Herd); Image spy = ToyPiece(stage, "oeil_barre_ouvert", 0, 0, 46, 46), beam = ToyPiece(stage, "mini_champ_rayon", 496, -20, 300, 930), leaves = ToyPiece(stage, "mini_champ_chose", 0, 0, 200, 280, 0.5f, 1f); foreach (Image i in new[] { spy, beam, leaves }) CuShow(i, false);
            ChampShot shot = ChampShotMake(stage, top); ChampCrowd crowd = ChampCrowdMake(stage, seats); Image finder = ToyPiece(stage, "mini_champ_viseur", 0, 0, 320, 240); CuShow(finder, false);

            // ---- devant : la ficelle, une pince par photo qu'il faut ; dessous, ce qu'il faut savoir
            Image[] print = ChampLine(top, 960f, F.LiveChamp.NeedAt(all)); if (shot.print != null) shot.print.transform.SetAsLastSibling();
            Image sayB = FairBox(top, 650, 218, 620, 54, LiveNight, "À savoir"); UiKit.InkOutline(sayB.gameObject, 3f); TextMeshProUGUI say = LiveFit(FairTxt(sayB.transform, "", 10, 0, 600, 54, 29, UiKit.Cream), 15f, true); sayB.gameObject.SetActive(false);
            LiveTimer(top, 1790, 122);

            int[] did = new int[Herd]; float fx = 960f, fy = 640f, fs = 0.62f, bend = 0f, shotAt = -10f, tapAt = -10f, guessAt = -10f, overAt = -1f; int herdNo = -1, guess = -1, taken = -1; ChampCow it = null; int itFace = 1, itCoat = 0;
            _mapAnim.Add((now, st) =>
            {
                if (_lv == null || world == null) return; F.ChampV r = _lv.champ, o = _lvOld != null && _lvOld.champ.no == r.no && _lvOld.champ.cows.Count == r.cows.Count ? _lvOld.champ : r; if (r.pick.Count < all) return;
                bool over = _lv.over, asks = !over && r.phase == 1, told = r.phase == 2 && r.shot >= 0 && r.shot < r.cows.Count; if (over && overAt < 0f) overAt = now; float end = over ? now - overAt : -1f;

                // ---- ce que l'hôte annonce : un troupeau arrive, une photo est prise
                if (r.no != herdNo) { if (r.no >= 0) Sfx.Play("mini_champ_galop", 0.6f); herdNo = r.no; guess = -1; Array.Clear(did, 0, did.Length); }
                if (LiveNew(0, r.stamp + 1) && told)
                {
                    shotAt = now; Sfx.Play("mini_photo", 0.8f); Sfx.Play("mini_champ_polaroid", 0.6f, 1f, 0.12f); LiveShake(4f); LivePop(960f, 430f, r.good ? "DÉMASQUÉE !" : "C'EST UNE VRAIE !", r.good ? UiKit.Ochre : ChampHot);
                    if (r.good) { Sfx.Play("mini_champ_froisse", 0.7f, 1f, 0.1f); Sfx.Play("mini_champ_fuite", 0.8f, 1f, 0.35f); } else Sfx.Play("mini_champ_meuh", 0.9f, 1f, 0.15f);
                }
                float since = told ? now - shotAt : -1f;

                // ---- le troupeau. Si tout a raté, elles se lèvent toutes, l'une après l'autre
                for (int i = 0; i < Herd; i++)
                {
                    if (i >= r.cows.Count) { ChampPose(cow[i], now, false, 0f, 0f, 1, 0, 0, 0f, false, i); continue; }
                    F.CowV a = o.cows[i], b = r.cows[i]; bool all4 = over && _lv.level == 0 && end > 0.1f + 0.24f * i, vexed = told && !r.good && i == r.shot && since < 0.5f; int act = all4 ? F.LiveChamp.Stands : vexed ? F.LiveChamp.Hops : b.act;
                    ChampPose(cow[i], now, !(told && r.good && i == r.fake), Mathf.Lerp(a.x, b.x, _lvK), Mathf.Lerp(a.y, b.y, _lvK), b.face, b.coat, act, vexed ? since / 0.5f : b.u, !over && Mathf.Abs(b.x - a.x) + Mathf.Abs(b.y - a.y) > 0.6f, i);
                    if (did[i] != act) { did[i] = act; if (act >= F.LiveChamp.Stands && act <= F.LiveChamp.Tea) Sfx.Play("mini_champ_gaffe", told || over ? 0.6f : 0.32f, over ? 0.8f + 0.08f * i : 1f); }
                }
                if (r.phase == 0 || _lvK < 0.5f) ChampSort(cow);
                if (told) { it = cow[r.shot]; itFace = r.cows[r.shot].face; itCoat = r.cows[r.shot].coat; }
                if (it != null) ChampShotPose(shot, now, since, r.good, it.x, it.y, itFace, itCoat, ChampPin(print, r.done - 1));
                bool shows = told && !r.good && r.fake >= 0 && r.fake < r.cows.Count && r.cows[r.fake].act == F.LiveChamp.Stands; CuShow(glow, shows); if (shows && glow != null) { LivePut(glow, cow[r.fake].x, cow[r.fake].y - 150f * cow[r.fake].size); glow.color = new Color(1f, 0.9f, 0.6f, 0.55f + 0.2f * Mathf.Sin(now * 6f)); }
                bool mineToKnow = !over && r.known >= 0 && r.known < r.cows.Count && !(told && r.good); CuShow(spy, mineToKnow); if (mineToKnow && spy != null) { LivePut(spy, cow[r.known].x, cow[r.known].y + 4f); spy.transform.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(now * 4f)); }
                bend = Mathf.Lerp(bend, asks ? r.lean : 0f, 1f - Mathf.Exp(-2.5f * Mathf.Min(0.1f, Time.unscaledDeltaTime))); if (scare != null) LiveTurn(scare, 3.5f * bend + 0.4f * Mathf.Sin(now * 1.3f));

                // ---- mon viseur remplace ma souris (sauf sur la barre du haut) : il se cale sur la vache qui est dessous ; un clic la montre
                bool free = !over && !_popupOpen && !_colOpen && _fairMy > 62f && r.no >= 0; if (free) GameCursor.Away(); int hover = free && asks ? Under(_fairMx, _fairMy) : -1;
                if (hover >= 0 && _fairClick) { tapAt = now; if (hover != r.pick[mine]) { _liveAct = guess = hover; guessAt = now; } }
                float glide = 1f - Mathf.Exp(-24f * Mathf.Min(0.1f, Time.unscaledDeltaTime)), wide = 0.62f; Vector2 aim = new Vector2(_fairMx, _fairMy); if (hover >= 0) wide = ChampAim(cow[hover], out aim);
                fx = hover >= 0 ? Mathf.Lerp(fx, aim.x, glide) : aim.x; fy = hover >= 0 ? Mathf.Lerp(fy, aim.y, glide) : aim.y; fs = Mathf.Lerp(fs, wide, glide); CuShow(finder, free); if (finder != null) { LivePut(finder, fx, fy); finder.transform.localScale = Vector3.one * fs * (now - tapAt < 0.1f ? 0.9f : 1f); }
                int[] pick = r.pick.ToArray(); if (guess >= 0 && asks && now - guessAt < 0.5f) pick[mine] = guess; if (over || r.phase == 0) for (int s = 0; s < all; s++) pick[s] = -1; if (finder != null) finder.color = hover >= 0 && hover == pick[mine] ? UiKit.Ochre : asks ? Color.white : new Color(1f, 1f, 1f, 0.5f);
                ChampCrowdPose(crowd, now, pick, r.order, mine, r.crew, cow, r.shot, r.good, since, true);

                ChampHang(print, r.done - (told && r.good && since < ChampPinAt ? 1 : 0));

                // ---- ce qui se lit
                int most = asks ? pick.Where(p => p >= 0).GroupBy(p => p).Select(g => g.Count()).DefaultIfEmpty(0).Max() : 0, left = r.crew - most, lead = told ? r.order.FindIndex(s => s < r.pick.Count && r.pick[s] == r.shot) : -1;
                string line = over || _liveT < 0f ? null : told ? since < 0.5f || lead < 0 ? null : Who(r.order[lead]) + " L'A MONTRÉE EN PREMIER !" : !asks ? null : most > 0 ? left == 1 ? "Encore un clic pour la photo !" : left > 1 ? "Encore " + left + " clics pour la photo !" : null
                    : r.no == 0 ? "Elle va se trahir : ouvre l'œil !" : r.done == 1 ? "Se coucher, ça va. Boire du thé, non." : null;
                if (sayB.gameObject.activeSelf != (line != null)) sayB.gameObject.SetActive(line != null); if (line != null) { LiveText(say, line); say.color = told ? r.good ? UiKit.Ochre : ChampHot : UiKit.Cream; }

                // ---- gagné : la lumière descend dans le cercle, et elle s'en va avec. La vache qui passait par là aussi
                float w = over && _lv.level == 2 ? end - 0.15f : -1f; CuShow(beam, w > 0f); CuShow(leaves, w > 0f); if (w <= 0f) return; float m = Mathf.Clamp01((w - 0.9f) / 1.3f), v = Mathf.Clamp01((w - 1.2f) / 1.5f);
                if (taken < 0) { taken = Herd; for (int i = 0; i < Herd; i++) if (cow[i].on && cow[i].y > 850f && Mathf.Abs(cow[i].x - 646f) < 150f) taken = i; }
                if (beam != null) beam.color = new Color(1f, 1f, 1f, Mathf.Clamp01(w / 0.25f)); if (leaves != null) { LivePut(leaves, 600f + 46f * m, 930f - 1150f * m * m); leaves.transform.localScale = Vector3.one * (1f - 0.55f * m); LiveTurn(leaves, 5f * Mathf.Sin(now * 9f)); }
                if (taken < Herd && v > 0f) { ChampCow c = cow[taken]; LivePut(c.root, Mathf.Lerp(c.x, 646f, 2f * v), c.y - 1250f * v * v); c.root.localScale *= 1f - 0.5f * v; LiveTurn(c.root, 16f * Mathf.Sin(now * 6f) * Mathf.Clamp01(5f * v)); }
            });

            // la vache sous ce point du pré ; deux se touchent : la plus proche
            int Under(float x, float y)
            {
                int best = -1; float least = 1f;
                for (int i = 0; i < cow.Length; i++)
                {
                    ChampCow c = cow[i]; if (!c.on) continue; float half = c.top * c.size * 0.5f, dx = Mathf.Abs(x - c.x) / (172f * c.size), dy = Mathf.Abs(y - c.y + half) / (half + 26f); if (dx > 1f || dy > 1f) continue;
                    float d = (dx * dx + dy * dy) * 0.5f; if (d < least) { least = d; best = i; }
                }
                return best;
            }
        }
    }
}
