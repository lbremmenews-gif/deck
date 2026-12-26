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
    /// Les mini-jeux du lot 7 : Le Machin. L'écran ne sait que ce que voit son joueur : celui qui voit autre chose n'est nommé qu'au possédé, puis à tous quand le
    /// sang a répondu. Les mesures sont celles de Docs/maquette-vfx/minijeux7.js (les images).
    /// </summary>
    public sealed partial class CombatScreen
    {
        // ================================================================== LE MACHIN

        private const float MaDish = 868f, MaBlood = 863f, MaSlip = 702f, MaForm = 1356f, MaLine0 = 292f, MaLineH = 76f, MaUp = -700f;   // la coupelle, le sang, la phrase de chacun, la fiche et ses lignes ; un bloc remonté
        private static readonly Vector2[] MaSpots = { new Vector2(-172f, -34f), new Vector2(172f, -34f), new Vector2(-178f, 42f), new Vector2(178f, 42f) };   // les médaillons autour d'une coupelle
        private static readonly Color MaPaper = UiKit.Hex(0xf1ead7), MaHot = UiKit.Hex(0xf0624a);

        /// <summary>Un bloc de glace au bout de sa chaîne : il se balance, il monte, il descend.</summary>
        private sealed class MaBlock { public RectTransform root; public Image thing; public TextMeshProUGUI label, sub; public float x, dy = MaUp; }

        /// <summary>big : le bloc du milieu et l'étiquette « TU VOIS » ; sinon un des deux petits, quand on compare.</summary>
        private MaBlock MaHang(RectTransform world, float x, bool big)
        {
            var b = new MaBlock { x = x }; b.root = UiKit.Rect(big ? "Bloc de glace" : "Petit bloc", world); PlaceTL(b.root, x - 5f, 35f, 10, 10);   // il tourne autour de ce point
            Image Put(string n, float px, float py, float w, float h, float ax = 0.5f, float ay = 0.5f) => ToyPiece(b.root, n, px - x + 5f, py - 35f, w, h, ax, ay);
            Put("mini_machin_chaine", x - 20f, big ? -388f : -348f, 40, 480);
            if (big)
            {
                const float K = 0.86f, X = 758f, Y = 162f; Put("mini_machin_bloc", X, Y, 470f * K, 440f * K); b.thing = Put("mini_machin_objet_0", X + 207f * K - 118f, Y + 243f * K - 118f, 236, 236); Put("mini_machin_glace", X, Y, 470f * K, 440f * K);
                Put("mini_machin_pince", x - 82f, 70, 164, 146); Put("mini_machin_etiquette", 710, 528, 500, 84); b.label = LiveFit(FairTxt(b.root, "", 756 - x + 5f, 540 - 35f, 408, 40, 30, UiKit.Ink), 13f, true);
                b.sub = LiveFit(FairTxt(b.root, "Ne dis pas son nom !", 756 - x + 5f, 576 - 35f, 408, 30, 20, LiveRed), 10f, true);
            }
            else
            {
                float X = x - 164f; const float Y = 162f; Put("mini_machin_cube", X, Y, 320, 320); b.thing = Put("mini_machin_objet_0", X + 47f, Y + 82f, 196, 196); Put("mini_machin_cube_glace", X, Y, 320, 320);
                Put("mini_machin_pince", x - 62f, 78, 124, 110); Put("mini_machin_etiquette", x - 170f, 480, 340, 86); b.label = LiveFit(FairTxt(b.root, "", -140 + 5f, 492 - 35f, 280, 40, 26, UiKit.Ink), 11f, true); b.sub = LiveFit(FairTxt(b.root, "", -140 + 5f, 526 - 35f, 280, 32, 21, UiKit.Ink, false), 10f, true);
            }
            LivePut(b.root, x, 40f + MaUp);
            return b;
        }

        private void MaSwing(MaBlock b, float now, bool down, bool snap = false)
        {
            b.dy = snap ? down ? 0f : MaUp : Mathf.MoveTowards(b.dy, down ? 0f : MaUp, (down ? Mathf.Max(250f, -b.dy * 5.7f) : 1700f) * Time.unscaledDeltaTime);
            bool on = b.dy > MaUp + 1f; if (b.root.gameObject.activeSelf != on) b.root.gameObject.SetActive(on); if (!on) return;
            LivePut(b.root, b.x, 40f + b.dy); LiveTurn(b.root, (0.016f * Mathf.Sin(now * 1.15f + b.x) + 0.00004f * b.dy * Mathf.Sin(now * 9f)) * Mathf.Rad2Deg);
        }

        /// <summary>Une phrase sur son bout de papier (w de large), en lignes égales : « MILIEU » restait tout seul en dessous, et l'allemand touchait le bord.</summary>
        private static void MaSay(TextMeshProUGUI t, string phrase, float w) { t.fontSize = 32f; LbPut(t, Deck.Rules.Loc.T(phrase), 28f, 8f, w - 64f, 88f, 13f); }

        private void MaThing(Image im, int thing) { if (im == null || thing < 0) return; Sprite s = FSp("mini_machin_objet_" + thing); if (s != null && im.sprite != s) im.sprite = s; }

        /// <summary>La fenêtre : la neige qui file derrière les vitres. Rend de quoi la faire tomber : 0, la tempête ; 1, le beau temps, et un bonhomme de neige.</summary>
        private Action<float, float> MaWindow(RectTransform world)
        {
            RectTransform pane = LiveMask(world, "Dehors", 612, 104, 696, 468);
            RawImage calm = LiveDecor(pane, "mini_machin_dehors", 712, 480, UiKit.Hex(0x2c4a8a)); PlaceTL(calm.rectTransform, -8, -6, 712, 480); calm.enabled = false;
            Image man = ToyPiece(pane, "mini_machin_bonhomme", 510, 294, 158, 224, 0.5f, 1f); if (man != null) man.enabled = false;
            var flake = new Image[34]; for (int i = 0; i < flake.Length; i++) { flake[i] = FairBox(pane, 0, 0, 46f + i * 53 % 80, 3f + i % 4 * 1.6f, Color.white, "Neige"); LiveTurn(flake[i], -19.8f); }
            ToyPiece(world, "mini_machin_fenetre", 584, 78, 752, 528);
            return (now, fair) =>
            {
                for (int i = 0; i < flake.Length; i++)
                {
                    LiveShow(flake[i], (0.35f + i % 5 * 0.12f) * (1f - fair)); if (fair >= 1f) continue; float back = Mathf.Repeat(now * (620f + i * 137 % 420) + i * 211f, 980f);
                    LivePut(flake[i], 1400f - back - 612f, 60f + i * 97 % 520 + back * 0.36f - 90f - 104f);
                }
                if (calm.enabled != fair > 0f) calm.enabled = fair > 0f; if (fair > 0f) calm.color = new Color(1f, 1f, 1f, calm.texture == null ? 0f : fair);
                if (man == null) return; float u = Mathf.Clamp01((fair - 0.45f) / 0.55f), v = u - 1f; man.enabled = fair > 0f; if (!man.enabled) return;
                LivePut(man, 589f, 518f + 240f * (1f - (v * v * (2.70158f * v + 1.70158f) + 1f))); LiveTurn(man, 2.9f * Mathf.Sin(now * 3f));
            };
        }

        private static float MaJarX(int i, int all) => 48f + 524f * (i + 0.5f) / Mathf.Max(1, all);

        /// <summary>À la consigne : trois amis, trois blocs. Deux voient un beignet, le troisième un pneu ; chacun dit une phrase, et on clique le sang qui n'est pas d'accord.</summary>
        private void MaTeaser(RectTransform world, F.FlowView f)
        {
            List<string> heroes = f.seats.OrderBy(q => _v != null && q.player == _v.playerId ? -1 : q.player).Select(q => Deck.Authority.ArcanaAuthority.ToArcana(q.classId)).ToList(); while (heroes.Count < 3) heroes.Add("hibou");   // moi, et deux amis
            const float Loop = 9f, Say = 1.4f, Tap = 3.9f, Prick = 5f, Jump = 5.65f; int[] sees = { 0, 0, 1 }, says = { 0, 0, 2 }; float X(int i) => 200f + 384f * i;
            Action<float, float> storm = MaWindow(world); var block = new MaBlock[3]; var slip = new RectTransform[3]; var token = new Image[3];
            for (int i = 0; i < 3; i++) { block[i] = MaHang(world, X(i), false); MaThing(block[i].thing, sees[i]); PlaceTL(block[i].label.rectTransform, -140 + 5f, 494 - 35f, 280, 58); LiveText(block[i].label, F.LiveMachin.Things[sees[i]]); ToyPiece(block[i].root, "lien_rond_" + heroes[i], -168f, 122f, 104, 104); }
            for (int i = 0; i < 3; i++) ToyPiece(world, "mini_machin_coupelle", X(i) - 140f, MaDish - 68f, 280, 150);
            for (int i = 0; i < 3; i++) { slip[i] = CuPoint("Phrase", world, X(i), MaSlip); Image paper = ToyPiece(slip[i], "mini_machin_papier", -180, -54, 360, 108); if (paper != null) MaSay(FairTxt(paper.transform, "", 0, 0, 10, 10, 32, UiKit.Ink), F.LiveMachin.Facts[says[i]], 360f); LiveTurn(slip[i], i * 1.6f - 1.6f); }
            for (int i = 0; i < 3; i++) token[i] = ToyPiece(world, "lien_rond_" + heroes[i], 0, 0, 80, 80);
            Image wire = ToyPiece(world, "mini_machin_aiguille", 0, 0, 120, 340, 0.5f, 0.96f), beast = ToyPiece(world, "mini_machin_sang", 0, 0, 260, 260); RectTransform hand = CuPoint("Souris", world); Action<char> mouse = LbMouse(hand, 0f, 0f); Image dark = FairBox(world, -40, -40, StageW + 80, StageH + 80, UiKit.Ink, "Noir");
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return; float t = Mathf.Repeat(now - _liveAt, Loop); storm(now, 0f);
                for (int i = 0; i < 3; i++)
                {
                    LivePut(block[i].root, X(i), 40f + MaUp * (1f - EtSmooth((t - 0.12f * i) / 0.7f))); LiveTurn(block[i].root, 0.9f * Mathf.Sin(now * 1.15f + i * 2f));
                    float u = t - Say - 0.45f * i; slip[i].localScale = Vector3.one * (u <= 0f ? 0f : SeBounce(u / 0.25f));
                    if (token[i] == null) continue; float k = t - Tap - 0.28f * i; CuShow(token[i], k > 0f); if (k > 0f) { LivePut(token[i], X(2) + new[] { -150f, 150f, -156f }[i], MaDish + new[] { -34f, -34f, 46f }[i]); token[i].transform.localScale = Vector3.one * SeBounce(k / 0.22f); }
                }
                if (wire != null) { bool on = t > Prick - 0.35f && t < Jump + 0.3f; CuShow(wire, on); if (on) LivePut(wire, X(2), t < Jump ? Mathf.Lerp(420f, MaBlood, EtSmooth((t - Prick + 0.35f) / (Jump - Prick + 0.3f))) : MaBlood - 1600f * (t - Jump)); }
                if (beast != null) { float u = (t - Jump) / 0.6f; CuShow(beast, u > 0f); if (u > 0f) { SeSwap(beast, u < 1f ? "mini_machin_sang_1" : "mini_machin_sang"); float z = Mathf.Clamp01(u); LivePut(beast, X(2) + (u > 1f ? 6f * Mathf.Sin(t * 21f) : 0f), 806f - 170f * Mathf.Sin(z * Mathf.PI)); beast.transform.localScale = Vector3.one * (0.4f + 0.5f * z); LiveTurn(beast, u > 1f ? 4f * Mathf.Sin(t * 21f) : 7f * Mathf.Sin(t * 30f)); } }
                Vector2 from = new Vector2(650f, 884f), to = new Vector2(X(2) + 26f, MaDish + 44f), m = Vector2.Lerp(from, to, EtSmooth((t - Tap + 0.8f) / 0.7f)); LivePut(hand, m.x, m.y); mouse(t < Tap - 0.85f ? ' ' : t < Tap - 0.05f ? 'N' : t < Tap + 0.5f ? 'G' : t < Tap + 0.8f ? 'N' : ' ');
                LiveShow(dark, Mathf.Max(1f - Mathf.Clamp01(t / 0.2f), Mathf.Clamp01((t - Loop + 0.25f) / 0.22f)));
            });
        }

        private Vector2 _maDish0; private float _maCell = StageW / 4f;
        /// <summary>Tests : le milieu de cette ligne de la fiche, et du sang de ce joueur.</summary>
        public Vector2 DebugMachinLine(int i) => new Vector2(MaForm + 250f, MaLine0 + (i + 0.5f) * MaLineH);
        public Vector2 DebugMachinDish(int seat) => _maDish0 + new Vector2(_maCell * seat, 0f);

        private void MaBuild(RectTransform world, RectTransform top, F.FlowView f)
        {
            List<F.SeatV> seats = f.seats.OrderBy(s => s.player).ToList(); int mine = _v != null ? _v.playerId : 0, all = seats.Count; float cell = StageW / Mathf.Max(1, all); _maCell = cell; _maDish0 = new Vector2(cell * 0.5f, MaBlood);
            float Cx(int s) => (s + 0.5f) * cell; int At(int player) => seats.FindIndex(s => s.player == player); string Who(int player) { int s = At(player); return s < 0 ? "" : Caps(seats[s].name); }
            string Face(int s) => "lien_rond_" + Deck.Authority.ArcanaAuthority.ToArcana(seats[s].classId);
            Action<float, float> storm = MaWindow(world);

            // ---- l'étagère : un bocal par bloc de glace, et le compte
            var jar = new Image[4]; for (int i = 0; i < jar.Length; i++) { jar[i] = ToyPiece(world, "mini_machin_bocal", 0, 324, 112, 142); if (jar[i] != null) jar[i].enabled = false; }
            Sprite empty = FSp("mini_machin_bocal"), full = FSp("mini_machin_bocal_plein"); Image tag = FairBox(world, 176, 488, 268, 36, MaPaper, "Compte"); UiKit.InkOutline(tag.gameObject, 3f); TextMeshProUGUI score = LiveFit(FairTxt(tag.transform, "", 6, 0, 256, 36, 23, UiKit.Ink), 10f, true);

            // ---- la fiche : quatre phrases, et on en clique une ; puis la question, et ce qu'il faut cliquer. Elle remonte quand l'aiguille descend
            RectTransform form = CuPoint("Fiche", world), rows = null, ask = null; ToyPiece(form, "mini_machin_fiche", MaForm, 146, 510, 490); TextMeshProUGUI head = LiveFit(FairTxt(form, "", MaForm + 44f, 222, 420, 56, 30, LiveRed), 13f, true);
            rows = CuPoint("Phrases", form); ask = CuPoint("Question", form); float formUp = 0f;
            var over1 = FairBox(rows, MaForm + 42f, 0, 426, MaLineH - 6f, new Color(UiKit.Ochre.r, UiKit.Ochre.g, UiKit.Ochre.b, 0.45f), "Ligne visée"); over1.enabled = false;
            var line = new TextMeshProUGUI[F.LiveMachin.Lines]; var tick = new Image[F.LiveMachin.Lines];
            for (int i = 0; i < line.Length; i++)
            {
                float y = MaLine0 + i * MaLineH; Image b = FairBox(rows, MaForm + 54f, y + 21f, 34, 34, UiKit.Hex(0xfffaf0), "Case"); UiKit.InkOutline(b.gameObject, 3f);
                tick[i] = ToyPiece(rows, "mini_machin_coche", MaForm + 50f, y + 8f, 60, 51); if (tick[i] != null) tick[i].enabled = false; line[i] = LiveFit(FairTxt(rows, "", MaForm + 106f, y + 3f, 356, MaLineH - 6f, 29, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft), 12f);
            }
            TextMeshProUGUI ask1 = LiveFit(FairTxt(ask, "", MaForm + 44f, 298, 420, 56, 33, UiKit.Ink), 13f, true), ask2 = LiveFit(FairTxt(ask, "C'est peut-être toi !", MaForm + 44f, 532, 420, 56, 28, UiKit.Ink, false), 13f, true);
            ToyPiece(ask, "mini_machin_coupelle", MaForm + 122f, 372, 252, 135); Action<char> tap = LbMouse(ask, MaForm + 306f, 470f, 78f);

            // ---- la glace : le bloc de chacun ; les deux petits, quand le sang a répondu
            MaBlock ice = MaHang(world, 960f, true), others = MaHang(world, 782f, false), copy = MaHang(world, 1138f, false); others.label.text = "LES AUTRES VOYAIENT"; copy.label.color = LiveRed;
            // le possédé sait tout : l'autre objet, et chez qui
            Image spy = FairBox(world, 1172, 250, 158, 246, MaPaper, "Le possédé sait"); UiKit.InkOutline(spy.gameObject, 4f); Image spyTop = FairBox(spy.transform, 0, 0, 158, 34, LiveRed, "Onglet"); UiKit.InkOutline(spyTop.gameObject, 3f);
            LiveFit(FairTxt(spyTop.transform, "TOI, TU SAIS", 4, 0, 150, 34, 19, UiKit.Cream), 8f, true); TextMeshProUGUI spyA = LiveFit(FairTxt(spy.transform, "", 5, 38, 148, 58, 22, LiveRed), 9f); Image spyIt = ToyPiece(spy.transform, "mini_machin_objet_0", 11, 100, 136, 136); spy.gameObject.SetActive(false);

            // ---- la table : la phrase de chacun, son sang, et les médaillons de ceux qui le montrent
            var note = new RectTransform[all]; var front = new Image[all]; var back = new Image[all]; var noteT = new TextMeshProUGUI[all]; var lie = new Image[all]; var noteAt = new float[all]; var there = new bool[all]; var turned = new bool[all]; float slipW = Mathf.Min(cell - 34f, 440f);
            for (int s = 0; s < all; s++)
            {
                note[s] = CuPoint("Phrase", world, Cx(s), MaSlip); LiveTurn(note[s], (s * 7 + 3) % 5 * 0.5f - 1f); back[s] = ToyPiece(note[s], "mini_machin_papier_dos", -slipW * 0.5f, -54, slipW, 108); front[s] = ToyPiece(note[s], "mini_machin_papier", -slipW * 0.5f, -54, slipW, 108);
                noteT[s] = FairTxt(front[s] != null ? front[s].transform : note[s], "", 20, 6, slipW - 48f, 92, 32, UiKit.Ink); lie[s] = FairBox(note[s], slipW * 0.5f - 152f, -76, 158, 52, UiKit.Hex(0xfffaf0), "Faux"); UiKit.InkOutline(lie[s].gameObject, 4f); LiveFit(FairTxt(lie[s].transform, "FAUX !", 6, 0, 146, 52, 32, LiveRed), 12f, true); LiveTurn(lie[s], 7f); lie[s].gameObject.SetActive(false); note[s].gameObject.SetActive(false);
            }
            var dish = new Image[all]; Sprite bloody = FSp("mini_machin_coupelle"), dry = FSp("mini_machin_coupelle_vide"); for (int s = 0; s < all; s++) dish[s] = ToyPiece(world, "mini_machin_coupelle", Cx(s) - 140f, MaDish - 68f, 280, 150);
            var token = new Image[all]; var tokenOn = new int[all]; var tokenAt = new Vector2[all]; var tokenA = new float[all];
            for (int s = 0; s < all; s++) { token[s] = ToyPiece(world, Face(s), 0, 0, 74, 74); tokenOn[s] = -1; tokenAt[s] = new Vector2(Cx(s), 1000f); if (token[s] != null) token[s].enabled = false; }
            Image puff = ToyPiece(world, "mini_machin_vapeur", 0, 0, 220, 220, 0.5f, 0.8f), wire = ToyPiece(world, "mini_machin_aiguille", 0, 0, 120, 340, 0.5f, 0.96f); if (puff != null) puff.enabled = false; if (wire != null) wire.enabled = false;
            // le sang : son masque est le médaillon de celui qu'il copie, tenu par deux bouts de ruban
            Image beast = ToyPiece(world, "mini_machin_sang_1", 0, 0, 300, 300), mask = null; Sprite[] pose = { FSp("mini_machin_sang_0"), FSp("mini_machin_sang_1"), FSp("mini_machin_sang") };
            RectTransform face = UiKit.Rect("Masque", beast != null ? beast.transform : world); PlaceTL(face, 117, 70, 74, 74); LiveTurn(face, -9f); if (all > 0) mask = ToyPiece(face, Face(0), 0, 0, 74, 74);
            foreach (Vector3 q in new[] { new Vector3(3f, 13f, -40f), new Vector3(77f, 19f, 34f) }) { Image tape = FairBox(face, q.x - 17f, q.y - 6f, 34, 12, new Color(0.98f, 0.94f, 0.8f, 0.92f), "Ruban"); LiveTurn(tape, q.z); }
            if (beast != null) beast.gameObject.SetActive(false); else face.gameObject.SetActive(false);

            // ---- raté : le noir, et des yeux
            Image dark = FairBox(top, 0, 0, StageW, LiveStripY, new Color(0.03f, 0.02f, 0.063f, 0f), "Le noir"); dark.enabled = false; Vector4[] watch = { new Vector4(330, 300, 0, 1f), new Vector4(1540, 236, 1, 1.35f), new Vector4(960, 330, 2, 1.7f), new Vector4(1240, 660, 0, 2.05f), new Vector4(470, 620, 1, 2.3f) };
            Image[] eyes = watch.Select(q => ToyPiece(top, "mini_machin_yeux_" + (int)q.z, q.x - 150f, q.y - 80f, 300, 160)).ToArray(); foreach (Image e in eyes) if (e != null) e.enabled = false;
            LiveTimer(top, 1790, 122);

            int round = -1, phase = -1, target = -1, truth = -1, seen = -1, landed = 0; bool found = false; float answerAt = -100f, wireX = -1f, wireY = -200f, wireAt = -10f, overAt = -1f, flipAt = -1f;
            _mapAnim.Add((now, st) =>
            {
                if (_lv == null || world == null) return;
                F.MachinV m = _lv.machin; bool over = _lv.over, play = !over && _liveT >= 0f, choose = play && m.phase == 0 && m.facts.Count > 0, blame = play && m.phase == 1; int level = _lv.level; float dt = Time.unscaledDeltaTime;
                if (over && overAt < 0f) overAt = now; float w = over ? now - overAt : -1f;
                float U = m.phase == _lvOld.machin.phase && m.round == _lvOld.machin.round ? Mathf.Lerp(_lvOld.machin.u, m.u, _lvK) : m.u;

                // une étape commence : un bloc descend, les phrases se retournent, l'aiguille chauffe, le sang répond
                if (_liveT >= 0f && (m.phase != phase || m.round != round))
                {
                    if (m.round != round) { Sfx.Play("mini_machin_treuil", 0.7f); flipAt = -1f; for (int s = 0; s < all; s++) { there[s] = turned[s] = false; note[s].gameObject.SetActive(false); lie[s].gameObject.SetActive(false); } }
                    if (m.phase == 1) flipAt = now; if (m.phase == 2 && m.target >= 0) Sfx.Play("mini_machin_chauffe", 0.7f); else if (m.phase == 2) LivePop(960f, 640f, "PERSONNE ?", MaHot);
                    if (m.phase == 3)
                    {
                        target = At(m.target); truth = At(m.copy); found = m.hit; answerAt = now; bool me = m.copy == mine; int same = me ? m.other : m.mine, odd = me ? m.mine : m.other;
                        MaThing(others.thing, same); MaThing(copy.thing, odd); others.sub.text = F.LiveMachin.Things[same]; copy.sub.text = F.LiveMachin.Things[odd]; copy.label.text = me ? "TOI, TU VOYAIS" : Who(m.copy) + " VOYAIT";
                        Sprite s = truth < 0 ? null : FSp(Face(truth)); if (mask != null && s != null) mask.sprite = s;
                        float side = target < 0 ? 960f : Cx(target) + (target < all * 0.5f ? cell : -cell);   // le mot saute à côté de la coupelle, pas dessus
                        if (found) { LiveShake(16f); LivePop(side, 800f, "TROUVÉ !", MaHot); Sfx.Play("mini_machin_bond", 1f); Sfx.Play("mini_machin_bocal", 0.9f, 1f, 2.55f); }
                        else { if (target >= 0) { Sfx.Play("mini_machin_pschit", 0.9f); LivePop(side, 800f, "RATÉ !", UiKit.Ochre); } Sfx.Play("mini_machin_bond", 0.55f, 1.25f, 1f); }
                    }
                    phase = m.phase; round = m.round;
                }
                bool told = m.phase == 3 && m.copy >= 0; if (m.phase < 3) found = false;
                if (m.phase < 3 && !over && m.mine >= 0 && m.mine != seen && (ice.dy < -400f || seen < 0)) { seen = m.mine; MaThing(ice.thing, seen); LiveText(ice.label, "TU VOIS : " + F.LiveMachin.Things[seen]); }
                MaSwing(ice, now, play && m.phase < 3 && seen == m.mine); bool pair = told && U > 0.06f && U < 0.94f && !(over && w > 0.3f); MaSwing(others, now, pair); MaSwing(copy, now, pair);
                bool knows = m.phase < 3 && m.copy >= 0 && !over && ice.dy > -60f; if (spy.gameObject.activeSelf != knows) spy.gameObject.SetActive(knows);
                if (knows) { LiveText(spyA, m.copy == mine ? "LES AUTRES VOIENT" : Who(m.copy) + " VOIT"); MaThing(spyIt, m.other); }
                storm(now, over && level == 2 ? EtSmooth(w / 1.3f) : 0f);

                // les bocaux : plein, encore vide, ou couché quand on l'a raté ; le dernier attend que le sang y tombe
                float since = now - answerAt; bool fly = found && since < 2.6f; int inside = 0;
                for (int i = 0; i < jar.Length; i++)
                {
                    if (jar[i] == null) continue; bool here = i < m.rounds; if (jar[i].enabled != here) jar[i].enabled = here; if (!here) continue;
                    char k = i < m.marks.Length ? m.marks[i] : ' '; bool last = i == m.marks.Length - 1, on = k == '1' && !(last && fly); if (on) inside++; Sprite s = on ? full : empty; if (s != null && jar[i].sprite != s) jar[i].sprite = s;
                    float pop = on && last ? Mathf.Clamp01((since - 2.6f) / 0.3f) : 1f; LivePut(jar[i], MaJarX(i, m.rounds), k == '0' ? 410f : 395f); LiveTurn(jar[i], k == '0' ? -90f : on ? 1.2f * Mathf.Sin(now * 5f + i * 2f) : 0f); jar[i].transform.localScale = Vector3.one * (1f + 0.18f * Mathf.Sin(pop * Mathf.PI));
                }
                if (inside > landed) LiveShake(5f); landed = inside; LiveText(score, "EN BOCAL : " + inside + " SUR " + m.need); score.color = inside >= m.need ? LiveRed : UiKit.Ink;

                // la fiche : quatre phrases, celle que j'ai prise est cochée ; puis la question
                int took = mine < m.said.Count ? m.said[mine] : -1, voted = mine < m.votes.Count ? m.votes[mine] : -1, row = -1; bool down = choose || blame; formUp = Mathf.MoveTowards(formUp, down ? 0f : 1f, (down ? 2.6f : 3.4f) * dt); LivePut(form, 0f, -760f * EtSmooth(formUp));
                if (choose && _fairMx > MaForm + 40f && _fairMx < MaForm + 470f && _fairMy >= MaLine0) { row = Mathf.FloorToInt((_fairMy - MaLine0) / MaLineH); if (row >= line.Length || row == took) row = -1; }
                if (choose != rows.gameObject.activeSelf && down) rows.gameObject.SetActive(choose); if (blame != ask.gameObject.activeSelf && down) ask.gameObject.SetActive(blame);
                if (choose) LiveText(head, took < 0 ? "CLIQUE UNE PHRASE VRAIE" : "ON ATTEND LES AUTRES"); else if (blame) { LiveText(head, "QUI VOIT AUTRE CHOSE ?"); LiveText(ask1, voted < 0 ? "Clique son sang." : "Tu peux changer d'avis."); tap(Mathf.Repeat(now - flipAt, 1.1f) < 0.4f ? 'G' : 'N'); }
                over1.enabled = row >= 0; if (row >= 0) LivePut(over1, MaForm + 255f, MaLine0 + (row + 0.5f) * MaLineH);
                if (choose) for (int i = 0; i < line.Length; i++) { bool done = took == i; if (i < m.facts.Count) LiveText(line[i], F.LiveMachin.Facts[m.facts[i]]); line[i].alpha = done || took < 0 || row == i ? 1f : 0.5f; if (tick[i] != null && tick[i].enabled != done) tick[i].enabled = done; }

                // la phrase de chacun : face cachée dès qu'elle est choisie, puis toutes se retournent
                if (_liveT >= 0f) for (int s = 0; s < all; s++)
                {
                    int p = seats[s].player, q = p < m.said.Count ? m.said[p] : -1; bool on = m.phase > 0 || q != -1; if (!on) continue;
                    if (!there[s]) { there[s] = true; noteAt[s] = now; note[s].gameObject.SetActive(true); if (m.phase == 0) Sfx.Play("mini_machin_jeton", 0.5f, 0.9f + 0.06f * s); }
                    float u = Mathf.Clamp01((now - noteAt[s]) / 0.22f), t = flipAt < 0f ? 0f : (now - flipAt - 0.11f * s) / 0.34f; bool open = t >= 0.5f;
                    if (open && !turned[s]) { turned[s] = true; MaSay(noteT[s], q < 0 || q >= m.facts.Count ? "…" : F.LiveMachin.Facts[m.facts[q]], slipW); Sfx.Play("mini_machin_papier", 0.7f, 0.9f + 0.05f * s); }
                    CuShow(front[s], open); noteT[s].enabled = open; CuShow(back[s], !open); LivePut(note[s], Cx(s), MaSlip + 60f * (1f - u)); float z = 0.6f + 0.4f * SeBounce(u); note[s].localScale = new Vector3(z * (t <= 0f || t >= 1f ? 1f : Mathf.Max(0.04f, Mathf.Abs(Mathf.Cos(t * Mathf.PI)))), z, 1f);
                    bool wrong = told && U > 0.3f && q >= 0 && q < m.facts.Count && !F.LiveMachin.True(m.facts[q], (p == m.copy) == (mine == m.copy) ? m.mine : m.other);
                    if (wrong && !lie[s].gameObject.activeSelf) { lie[s].gameObject.SetActive(true); Sfx.Play("mini_machin_jeton", 1f, 0.6f); LiveShake(5f); }
                    if (wrong) lie[s].transform.localScale = Vector3.one * (1f + 0.6f * Mathf.Clamp01(1f - (U - 0.3f) * 18f));
                }

                // les coupelles, et qui montre qui : un clic sur la phrase d'un joueur ou sur son sang, c'est pareil
                int aim = -1; if (blame && _fairMy > 640f && _fairMy < 960f) { int s = Mathf.FloorToInt(_fairMx / cell); if (s >= 0 && s < all && Mathf.Abs(_fairMx - Cx(s)) < 215f) aim = s; }
                for (int s = 0; s < all; s++)
                {
                    if (dish[s] != null) { bool gone = found && s == target; Sprite sp = gone ? dry : bloody; if (sp != null && dish[s].sprite != sp) dish[s].sprite = sp; dish[s].transform.localScale = Vector3.one * (s == aim ? 1.09f : blame && voted < 0 ? 1.02f + 0.025f * Mathf.Sin(now * 6f - s * 0.7f) : 1f); }
                    if (token[s] == null) continue; int p = seats[s].player, on = p < m.votes.Count ? m.votes[p] : -1, d = on < 0 ? -1 : At(on);
                    if (d != tokenOn[s]) { if (d >= 0) { Sfx.Play("mini_machin_jeton", 0.6f, 0.9f + 0.06f * s); if (tokenOn[s] < 0) tokenAt[s] = new Vector2(Cx(s), 1000f); } tokenOn[s] = d; }
                    tokenA[s] = Mathf.MoveTowards(tokenA[s], d >= 0 ? 1f : 0f, 6f * dt); token[s].enabled = tokenA[s] > 0.01f; if (!token[s].enabled) continue;
                    if (d >= 0) { int before = 0; for (int k = 0; k < p && k < m.votes.Count; k++) if (m.votes[k] == on) before++; Vector2 q = MaSpots[before % 4]; tokenAt[s] = Vector2.Lerp(tokenAt[s], new Vector2(Cx(d) + q.x, MaDish + q.y), 1f - Mathf.Exp(-14f * dt)); }
                    LivePut(token[s], tokenAt[s].x, tokenAt[s].y); token[s].transform.localScale = Vector3.one * tokenA[s]; LiveShow(token[s], tokenA[s]);
                }

                // le fil de cuivre : il hésite entre ceux qu'on montre le plus, puis il pique
                if (wire != null)
                {
                    if (m.phase == 2 && m.target >= 0)
                    {
                        int most = 0; foreach (F.SeatV s in seats) most = Mathf.Max(most, m.votes.Count(q => q == s.player)); List<int> tie = seats.Where(s => most > 0 && m.votes.Count(q => q == s.player) == most).Select(s => At(s.player)).ToList();
                        float x = Cx(U < 0.62f && tie.Count > 1 ? tie[(int)(U * 7f) % tie.Count] : At(m.target)); if (!wire.enabled) { wire.enabled = true; wireX = x; } wireX = Mathf.Lerp(wireX, x, 1f - Mathf.Exp(-13f * dt)); wireAt = now;
                        wireY = U < 0.2f ? Mathf.Lerp(-40f, 640f, EtSmooth(U / 0.2f)) : U < 0.8f ? 640f + 12f * Mathf.Sin(now * 7f) : Mathf.Lerp(640f, MaBlood, Mathf.Pow((U - 0.8f) / 0.2f, 2f));
                    }
                    else if (wire.enabled) { if (now - wireAt > 0.2f) wireY -= 2400f * dt; if (wireY < -80f) wire.enabled = false; }
                    if (wire.enabled) { LivePut(wire, wireX, wireY); LiveTurn(wire, 2.9f * Mathf.Sin(now * 5f)); }
                }
                if (puff != null) { float u = found || target < 0 ? -1f : since / 1.1f; LiveShow(puff, u >= 0f && u < 1f ? 0.9f * (1f - Mathf.Clamp01((u - 0.35f) / 0.65f)) : 0f); if (puff.enabled) { LivePut(puff, Cx(target), 830f - 120f * u); LiveTurn(puff, 11f * u); puff.transform.localScale = Vector3.one * (0.3f + 0.5f * EtSmooth(u * 2f)); } }

                // trouvé : le sang bondit, se montre, et file dans son bocal ; raté : il sort la tête de la bonne coupelle, il rit, et il y retourne
                bool live = beast != null && truth >= 0 && since >= 0f && (found ? fly : since > 1f && since < 3.7f); if (beast != null && beast.gameObject.activeSelf != live) beast.gameObject.SetActive(live);
                if (live)
                {
                    float x0 = Cx(truth), jx = MaJarX(m.marks.Length - 1, m.rounds), x = x0, y, z, r = 0f; int k;
                    if (!found) { float u = since - 1f; k = 0; z = 0.68f * SeBounce(u / 0.3f) * Mathf.Clamp01((2.7f - u) / 0.22f); y = 822f + 34f * Mathf.Clamp01(1f - z / 0.68f) - 7f * Mathf.Abs(Mathf.Sin(u * 11f)); r = 5f * Mathf.Sin(u * 11f); }
                    else if (since < 0.2f) { k = 0; z = 0.2f + 3f * since; y = 822f; }
                    else if (since < 0.95f) { float u = (since - 0.2f) / 0.75f; k = 1; z = 0.8f + 0.15f * Mathf.Sin(u * Mathf.PI); y = 822f - 290f * Mathf.Sin(u * Mathf.PI); r = 6.9f * Mathf.Sin(since * 30f); }
                    else if (since < 1.85f) { float u = (since - 0.95f) / 0.9f; k = 2; z = 0.76f + 0.08f * Mathf.Sin(Mathf.Clamp01(u * 5f) * Mathf.PI); y = 818f; x = x0 + 9f * Mathf.Sin(since * 21f); r = 4f * Mathf.Sin(since * 21f); }
                    else { float u = (since - 1.85f) / 0.75f; k = 1; z = Mathf.Lerp(0.76f, 0.36f, u); x = Mathf.Lerp(x0, jx, u); y = Mathf.Lerp(818f, 410f, u) - 210f * Mathf.Sin(u * Mathf.PI); r = (x0 >= jx ? -137f : 137f) * u; }
                    if (pose[k] != null && beast.sprite != pose[k]) beast.sprite = pose[k]; LivePut(beast, x, y); LiveTurn(beast, r); beast.transform.localScale = Vector3.one * z; LivePut(face, 154f, k == 0 ? 144f : k == 1 ? 110f : 114f);
                }

                // raté : la lumière s'en va, revient à peine, et ce n'est plus la peine de compter les yeux
                if (over && level == 0) { LiveShow(dark, w < 0.15f ? 0f : w < 0.3f ? 0.9f : w < 0.42f ? 0.25f : 0.93f); for (int i = 0; i < eyes.Length; i++) { if (eyes[i] == null) continue; float u = Mathf.Clamp01((w - watch[i].w) / 0.16f); eyes[i].enabled = u > 0f; eyes[i].transform.localScale = new Vector3(1f, u * (Mathf.Sin(now * 1.7f + watch[i].w * 9f) > 0.96f ? 0.1f : 1f), 1f); } }

                // la souris : une phrase de la fiche, puis un sang
                if (!_fairClick) return;
                if (row >= 0) _liveAct = row; else if (aim >= 0) _liveAct = F.LiveMachin.Blame + seats[aim].player;
            });
        }
    }
}
