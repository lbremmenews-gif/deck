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
    /// Les mini-jeux du lot 7 : Le Machin. L'écran ne sait que ce que voit son joueur : la copie n'est nommée qu'au possédé, puis à tous quand son sang a bondi.
    /// Les mesures sont celles de Docs/maquette-vfx/minijeux7.js (les images) et minijeuxfilm7.js (l'aperçu en film).
    /// </summary>
    public sealed partial class CombatScreen
    {
        // ================================================================== LE MACHIN

        private const float MaDish = 868f, MaBlood = 863f, MaForm = 1356f, MaLine0 = 290f, MaLineH = 52f, MaUp = -700f;   // la coupelle, le sang, la fiche et ses lignes ; un bloc remonté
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
                Put("mini_machin_pince", x - 82f, 70, 164, 146); Put("mini_machin_etiquette", 710, 528, 500, 84); b.label = LiveFit(FairTxt(b.root, "", 760 - x + 5f, 542 - 35f, 400, 62, 31, UiKit.Ink), 13f, true);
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

        /// <summary>À la consigne : la glace montre tantôt un beignet, tantôt un pneu ; un peu de sang attend son tour.</summary>
        private void MaTeaser(RectTransform world)
        {
            Action<float, float> storm = MaWindow(world); for (int i = 0; i < 3; i++) ToyPiece(world, "mini_machin_bocal", MaJarX(i, 3) - 56f, 324, 112, 142);
            RectTransform left = UiKit.Rect("Bloc à gauche de la feuille", world); PlaceTL(left, -60, 0, StageW, StageH);
            MaBlock b = MaHang(left, 960f, true); foreach (float x in new[] { 240f, 720f }) ToyPiece(world, "mini_machin_coupelle", x - 140f, MaDish - 68f, 280, 150);
            Image blood = ToyPiece(world, "mini_machin_sang", 620, 690, 200, 200, 0.5f, 1f); int shown = -1;
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return; storm(now, 0f); MaSwing(b, now, true, true); int k = (int)(now / 1.5f) % 2;
                if (k != shown) { shown = k; MaThing(b.thing, k); LiveText(b.label, "TU VOIS : " + F.LiveMachin.Things[k]); }
                if (blood != null) LivePut(blood, 720f, 890f - 20f * Mathf.Abs(Mathf.Sin(now * 5f)));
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
            Sprite empty = FSp("mini_machin_bocal"), full = FSp("mini_machin_bocal_plein"); Image tag = FairBox(world, 196, 490, 228, 30, MaPaper, "Compte"); UiKit.InkOutline(tag.gameObject, 3f); TextMeshProUGUI score = LiveFit(FairTxt(tag.transform, "", 4, 0, 220, 30, 20, UiKit.Ink), 9f, true);

            // ---- la fiche : six lignes, dont deux à dire
            ToyPiece(world, "mini_machin_fiche", MaForm, 146, 510, 490); TextMeshProUGUI head = LiveFit(FairTxt(world, "", MaForm + 44f, 224, 420, 54, 30, LiveRed), 13f, true);
            var over1 = FairBox(world, MaForm + 44f, 0, 420, MaLineH - 4f, new Color(UiKit.Ochre.r, UiKit.Ochre.g, UiKit.Ochre.b, 0.4f), "Ligne visée"); over1.enabled = false;
            var line = new TextMeshProUGUI[F.LiveMachin.Lines]; var tick = new Image[F.LiveMachin.Lines];
            for (int i = 0; i < line.Length; i++)
            {
                float y = MaLine0 + i * MaLineH; Image b = FairBox(world, MaForm + 54f, y + 12f, 28, 28, UiKit.Hex(0xfffaf0), "Case"); UiKit.InkOutline(b.gameObject, 2.5f);
                tick[i] = ToyPiece(world, "mini_machin_coche", MaForm + 50f, y + 2f, 48, 41); if (tick[i] != null) tick[i].enabled = false; line[i] = LiveFit(FairTxt(world, "", MaForm + 98f, y, 362, MaLineH, 25, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft), 11f, true);
            }

            // ---- la glace : le bloc de chacun ; les deux petits, quand la copie est trouvée
            MaBlock ice = MaHang(world, 960f, true), others = MaHang(world, 782f, false), copy = MaHang(world, 1138f, false); others.label.text = "LES AUTRES"; copy.label.color = LiveRed;
            // le possédé sait tout : l'autre objet, et chez qui
            Image spy = FairBox(world, 1180, 262, 144, 232, MaPaper, "Le possédé sait"); UiKit.InkOutline(spy.gameObject, 4f); Image spyTop = FairBox(spy.transform, 0, 0, 144, 30, LiveRed, "Onglet"); UiKit.InkOutline(spyTop.gameObject, 3f);
            LiveFit(FairTxt(spyTop.transform, "TOI, TU SAIS", 4, 0, 136, 30, 17, UiKit.Cream), 8f, true); TextMeshProUGUI spyA = LiveFit(FairTxt(spy.transform, "", 4, 34, 136, 28, 18, UiKit.Ink), 8f, true), spyB = LiveFit(FairTxt(spy.transform, "", 4, 60, 136, 30, 22, LiveRed), 9f, true);
            Image spyIt = ToyPiece(spy.transform, "mini_machin_objet_0", 14, 98, 116, 116); spy.gameObject.SetActive(false);

            // ---- la table : ce que chacun a dit, son sang, et les médaillons de ceux qui l'accusent
            var slip = new Image[all * 2]; var slipT = new TextMeshProUGUI[all * 2]; var slipAt = new float[all * 2]; var slipKey = new int[all * 2]; float slipW = Mathf.Min(cell - 52f, 470f);
            for (int s = 0; s < all; s++) for (int k = 0; k < 2; k++)
            {
                int i = s * 2 + k; slipKey[i] = -1; slip[i] = ToyPiece(world, "mini_machin_papier", Cx(s) - slipW * 0.5f, (k == 0 ? 682f : 740f) - 27f, slipW, 55); if (slip[i] == null) continue;
                slipT[i] = LiveFit(FairTxt(slip[i].transform, "", 16, 1, slipW - 42f, 50, 27, UiKit.Ink), 11f, true); LiveTurn(slip[i], (s * 7 + (k + 1) * 3) % 5 * 0.4f - 0.8f); slip[i].gameObject.SetActive(false);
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

            int round = -1, phase = -1, target = -1, seen = -1, landed = 0; bool found = false; float hitAt = -100f, puffAt = -100f, wireX = -1f, wireY = -200f, wireAt = -10f, overAt = -1f;
            _mapAnim.Add((now, st) =>
            {
                if (_lv == null || world == null) return;
                F.MachinV m = _lv.machin; bool over = _lv.over, play = !over && _liveT >= 0f, talk = play && m.phase == 0 && m.facts.Count > 0; int level = _lv.level; float dt = Time.unscaledDeltaTime;
                if (over && overAt < 0f) overAt = now; float w = over ? now - overAt : -1f;
                float U = m.phase == _lvOld.machin.phase && m.round == _lvOld.machin.round ? Mathf.Lerp(_lvOld.machin.u, m.u, _lvK) : m.u;

                // une étape commence : un bloc descend, l'aiguille chauffe, le sang répond
                if (_liveT >= 0f && (m.phase != phase || m.round != round))
                {
                    if (m.round != round) { Sfx.Play("mini_machin_treuil", 0.7f); for (int i = 0; i < slip.Length; i++) { slipKey[i] = -1; if (slip[i] != null) slip[i].gameObject.SetActive(false); } }
                    if (m.phase == 1 && m.target >= 0) Sfx.Play("mini_machin_chauffe", 0.7f); else if (m.phase == 1) LivePop(960f, 600f, "PERSONNE ?", MaHot);
                    if (m.phase == 2 && m.target >= 0)
                    {
                        target = At(m.target); found = m.hit; float side = Cx(target) + (target < all * 0.5f ? cell : -cell);   // le mot saute à côté de la coupelle, pas dessus
                        if (found)
                        {
                            hitAt = now; LiveShake(16f); LivePop(side, 800f, "ÇA BOUGE !", MaHot); Sfx.Play("mini_machin_bond", 1f); Sfx.Play("mini_machin_bocal", 0.9f, 1f, 2.55f);
                            bool me = m.copy == mine; int same = me ? m.other : m.mine, odd = me ? m.mine : m.other; MaThing(others.thing, same); MaThing(copy.thing, odd); others.sub.text = F.LiveMachin.Things[same]; copy.sub.text = F.LiveMachin.Things[odd]; copy.label.text = "LA COPIE : " + Who(m.copy);
                            Sprite s = FSp(Face(target)); if (mask != null && s != null) mask.sprite = s;
                        }
                        else { puffAt = now; Sfx.Play("mini_machin_pschit", 0.9f); LivePop(side, 800f, "SANG NORMAL !", UiKit.Ochre); }
                    }
                    phase = m.phase; round = m.round;
                }
                bool hit = m.phase == 2 && m.hit; if (m.phase < 2) found = false;
                if (m.phase < 2 && !over && m.mine >= 0 && m.mine != seen && (ice.dy < -400f || seen < 0)) { seen = m.mine; MaThing(ice.thing, seen); LiveText(ice.label, "TU VOIS : " + F.LiveMachin.Things[seen]); }
                MaSwing(ice, now, play && (m.phase < 2 || (!hit && U < 0.8f)) && seen == m.mine); bool pair = hit && U > 0.06f && U < 0.9f && !(over && w > 0.3f); MaSwing(others, now, pair); MaSwing(copy, now, pair);
                bool knows = m.phase < 2 && m.copy >= 0 && !over && ice.dy > -60f; if (spy.gameObject.activeSelf != knows) spy.gameObject.SetActive(knows);
                if (knows) { bool me = m.copy == mine; LiveText(spyA, me ? "LES AUTRES" : "LA COPIE"); LiveText(spyB, me ? "" : Who(m.copy)); MaThing(spyIt, m.other); }
                storm(now, over && level == 2 ? EtSmooth(w / 1.3f) : 0f);

                // les bocaux : plein, encore vide, ou couché quand la copie court encore ; le dernier attend que le sang y tombe
                float since = now - hitAt; bool fly = since < 2.6f; int inside = 0;
                for (int i = 0; i < jar.Length; i++)
                {
                    if (jar[i] == null) continue; bool there = i < m.rounds; if (jar[i].enabled != there) jar[i].enabled = there; if (!there) continue;
                    char k = i < m.marks.Length ? m.marks[i] : ' '; bool last = i == m.marks.Length - 1, on = k == '1' && !(last && fly); if (on) inside++; Sprite s = on ? full : empty; if (s != null && jar[i].sprite != s) jar[i].sprite = s;
                    float pop = on && last ? Mathf.Clamp01((since - 2.6f) / 0.3f) : 1f; LivePut(jar[i], MaJarX(i, m.rounds), k == '0' ? 410f : 395f); LiveTurn(jar[i], k == '0' ? -90f : on ? 1.2f * Mathf.Sin(now * 5f + i * 2f) : 0f); jar[i].transform.localScale = Vector3.one * (1f + 0.18f * Mathf.Sin(pop * Mathf.PI));
                }
                if (inside > landed) LiveShake(5f); landed = inside; LiveText(score, inside > m.need ? inside + " EN BOCAL !" : "EN BOCAL : " + inside + " SUR " + m.need); score.color = inside >= m.need ? LiveRed : UiKit.Ink;

                // la fiche : ce que j'ai dit est coché ; la ligne sous la souris s'éclaire
                int said = m.said.Count(q => q / 10 == mine), left = F.LiveMachin.Says - said, row = -1;
                if (talk && left > 0 && _fairMx > MaForm + 44f && _fairMx < MaForm + 464f && _fairMy >= MaLine0) { row = Mathf.FloorToInt((_fairMy - MaLine0) / MaLineH); if (row >= line.Length || m.said.Contains(mine * 10 + row)) row = -1; }
                LiveText(head, m.phase != 0 || over ? "ON PIQUE !" : left > 1 ? "ENCORE 2 À DIRE" : left > 0 ? "ENCORE 1 À DIRE" : "TU AS TOUT DIT");
                over1.enabled = row >= 0; if (row >= 0) LivePut(over1, MaForm + 254f, MaLine0 + (row + 0.5f) * MaLineH);
                for (int i = 0; i < line.Length; i++) { bool done = m.said.Contains(mine * 10 + i); if (i < m.facts.Count) LiveText(line[i], F.LiveMachin.Facts[m.facts[i]]); line[i].alpha = done || (m.phase == 0 && left > 0) ? 1f : 0.42f; if (tick[i] != null && tick[i].enabled != done) tick[i].enabled = done; }

                // ce que chacun a dit, sur un bout de papier au-dessus de son sang
                for (int s = 0; s < all; s++)
                {
                    int n = 0; foreach (int q in m.said)
                    {
                        if (q / 10 != seats[s].player || n > 1) continue; int i = s * 2 + n++; if (slip[i] == null) continue;
                        if (slipKey[i] != q) { slipKey[i] = q; slipAt[i] = now; slip[i].gameObject.SetActive(true); LiveText(slipT[i], F.LiveMachin.Facts[m.facts[q % 10]]); Sfx.Play("mini_machin_papier", 0.6f, 0.9f + 0.05f * s); }
                        float u = Mathf.Clamp01((now - slipAt[i]) / 0.22f), v = u - 1f; LivePut(slip[i], Cx(s), (n == 1 ? 682f : 740f) + 60f * (1f - u)); slip[i].transform.localScale = Vector3.one * (0.6f + 0.4f * (v * v * (2.70158f * v + 1.70158f) + 1f));
                    }
                }

                // les coupelles, et qui accuse qui
                int aim = -1; if (talk && _fairMy > 800f && _fairMy < 946f) { int s = Mathf.FloorToInt(_fairMx / cell); if (s >= 0 && s < all && Mathf.Abs(_fairMx - Cx(s)) < 142f) aim = s; }
                for (int s = 0; s < all; s++)
                {
                    if (dish[s] != null) { bool gone = found && s == target; Sprite sp = gone ? dry : bloody; if (sp != null && dish[s].sprite != sp) dish[s].sprite = sp; dish[s].transform.localScale = Vector3.one * (s == aim ? 1.06f : 1f); }
                    if (token[s] == null) continue; int p = seats[s].player, on = p < m.votes.Count ? m.votes[p] : -1, d = on < 0 ? -1 : At(on);
                    if (d != tokenOn[s]) { if (d >= 0) { Sfx.Play("mini_machin_jeton", 0.6f, 0.9f + 0.06f * s); if (tokenOn[s] < 0) tokenAt[s] = new Vector2(Cx(s), 1000f); } tokenOn[s] = d; }
                    tokenA[s] = Mathf.MoveTowards(tokenA[s], d >= 0 ? 1f : 0f, 6f * dt); token[s].enabled = tokenA[s] > 0.01f; if (!token[s].enabled) continue;
                    if (d >= 0) { int before = 0; for (int k = 0; k < p && k < m.votes.Count; k++) if (m.votes[k] == on) before++; Vector2 q = MaSpots[before % 4]; tokenAt[s] = Vector2.Lerp(tokenAt[s], new Vector2(Cx(d) + q.x, MaDish + q.y), 1f - Mathf.Exp(-14f * dt)); }
                    LivePut(token[s], tokenAt[s].x, tokenAt[s].y); token[s].transform.localScale = Vector3.one * tokenA[s]; LiveShow(token[s], tokenA[s]);
                }

                // le fil de cuivre : il hésite entre ceux qu'on montre le plus, puis il pique
                if (wire != null)
                {
                    if (m.phase == 1 && m.target >= 0)
                    {
                        int most = 0; foreach (F.SeatV s in seats) most = Mathf.Max(most, m.votes.Count(q => q == s.player)); List<int> tie = seats.Where(s => most > 0 && m.votes.Count(q => q == s.player) == most).Select(s => At(s.player)).ToList();
                        float x = Cx(U < 0.62f && tie.Count > 1 ? tie[(int)(U * 7f) % tie.Count] : At(m.target)); if (!wire.enabled) { wire.enabled = true; wireX = x; } wireX = Mathf.Lerp(wireX, x, 1f - Mathf.Exp(-13f * dt)); wireAt = now;
                        wireY = U < 0.2f ? Mathf.Lerp(-40f, 640f, EtSmooth(U / 0.2f)) : U < 0.8f ? 640f + 12f * Mathf.Sin(now * 7f) : Mathf.Lerp(640f, MaBlood, Mathf.Pow((U - 0.8f) / 0.2f, 2f));
                    }
                    else if (wire.enabled) { if (now - wireAt > 0.2f) wireY -= 2400f * dt; if (wireY < -80f) wire.enabled = false; }
                    if (wire.enabled) { LivePut(wire, wireX, wireY); LiveTurn(wire, 2.9f * Mathf.Sin(now * 5f)); }
                }
                if (puff != null) { float u = (now - puffAt) / 1.1f; LiveShow(puff, u >= 0f && u < 1f ? 0.9f * (1f - Mathf.Clamp01((u - 0.35f) / 0.65f)) : 0f); if (puff.enabled && target >= 0) { LivePut(puff, Cx(target), 830f - 120f * u); LiveTurn(puff, 11f * u); puff.transform.localScale = Vector3.one * (0.3f + 0.5f * EtSmooth(u * 2f)); } }

                // le sang bondit, se montre, et file dans son bocal
                bool live = beast != null && since >= 0f && fly && target >= 0; if (beast != null && beast.gameObject.activeSelf != live) beast.gameObject.SetActive(live);
                if (live)
                {
                    float x0 = Cx(target), jx = MaJarX(m.marks.Length - 1, m.rounds), x = x0, y, z, r = 0f; int k;
                    if (since < 0.2f) { k = 0; z = 0.2f + 3.5f * since; y = 812f; }
                    else if (since < 0.95f) { float u = (since - 0.2f) / 0.75f; k = 1; z = 0.9f + 0.15f * Mathf.Sin(u * Mathf.PI); y = 812f - 60f * u - 230f * Mathf.Sin(u * Mathf.PI); r = 6.9f * Mathf.Sin(since * 30f); }
                    else if (since < 1.85f) { float u = (since - 0.95f) / 0.9f; k = 2; z = 0.9f + 0.08f * Mathf.Sin(Mathf.Clamp01(u * 5f) * Mathf.PI); y = 752f; x = x0 + 9f * Mathf.Sin(since * 21f); r = 4f * Mathf.Sin(since * 21f); }
                    else { float u = (since - 1.85f) / 0.75f; k = 1; z = Mathf.Lerp(0.9f, 0.36f, u); x = Mathf.Lerp(x0, jx, u); y = Mathf.Lerp(752f, 410f, u) - 210f * Mathf.Sin(u * Mathf.PI); r = (x0 >= jx ? -137f : 137f) * u; }
                    if (pose[k] != null && beast.sprite != pose[k]) beast.sprite = pose[k]; LivePut(beast, x, y); LiveTurn(beast, r); beast.transform.localScale = Vector3.one * z; LivePut(face, 154f, k == 0 ? 144f : k == 1 ? 110f : 114f);
                }

                // raté : la lumière s'en va, revient à peine, et ce n'est plus la peine de compter les yeux
                if (over && level == 0) { LiveShow(dark, w < 0.15f ? 0f : w < 0.3f ? 0.9f : w < 0.42f ? 0.25f : 0.93f); for (int i = 0; i < eyes.Length; i++) { if (eyes[i] == null) continue; float u = Mathf.Clamp01((w - watch[i].w) / 0.16f); eyes[i].enabled = u > 0f; eyes[i].transform.localScale = new Vector3(1f, u * (Mathf.Sin(now * 1.7f + watch[i].w * 9f) > 0.96f ? 0.1f : 1f), 1f); } }

                // la souris : une ligne de la fiche, ou un sang
                if (!talk || !_fairClick) return;
                if (row >= 0) _liveAct = row; else if (aim >= 0) _liveAct = F.LiveMachin.Blame + seats[aim].player;
            });
        }
    }
}
