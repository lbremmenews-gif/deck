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
    /// À gauche de la consigne, le jeu se joue tout seul, en boucle, en cinq ou six secondes : on voit le geste et ce qu'il fait avant d'avoir lu
    /// (demande de Loïc du 26 décembre : des jeux faciles à comprendre). La feuille commence à x 1168 : tout ce qui compte se passe avant.
    /// Ici les premiers jeux ; les autres ont leur scène dans leur propre fichier.
    /// </summary>
    public sealed partial class CombatScreen
    {
        /// <summary>Une souris dessinée dans la scène : G cliquer, T garder enfoncé, N lâcher. Rend de quoi la changer, ou la cacher avec ' '.</summary>
        private Action<char> LbMouse(Transform parent, float x, float y, float w = 100f)
        {
            Image back = ToyPiece(parent, "consigne_rond", x - w * 0.72f, y - w * 0.72f, w * 1.44f, w * 1.44f); if (back != null) back.color = UiKit.Cream;
            var all = new Dictionary<char, Image>(); foreach (char c in "GTNM") { all[c] = ToyPiece(parent, "souris_" + char.ToLowerInvariant(c), x - w * 0.47f, y - w * 0.5f, w * 0.94f, w); LiveShow(all[c], 0f); }
            char now = ' '; LiveShow(back, 0f);
            return c => { if (c == now) return; now = c; foreach (KeyValuePair<char, Image> i in all) LiveShow(i.Value, i.Key == c ? 1f : 0f); LiveShow(back, c == ' ' ? 0f : 1f); };
        }

        // ------------------------------------------------------------------ la Planche Ouija

        private const string OuijaTeaserWord = "SECRET";   // six lettres, toutes à gauche de la feuille, et on le comprend dans presque toutes les langues

        /// <summary>Quatre pattes glissent la goutte de lettre en lettre ; à chaque arrêt, une case du mot se remplit.</summary>
        private void OuijaTeaser(RectTransform world, F.FlowView f)
        {
            OuijaCandles(world, null); Action<float, float, float> paws = OuijaPaws(world, f); Image drop = ToyPiece(world, "mini_ouija_goutte", 0, 0, 187, 216, 0.5f, 130f / 300f);
            const string word = OuijaTeaserWord; var tiles = Enumerable.Range(0, word.Length).Select(i => OuijaTile(world, 584f + (i - (word.Length - 1) * 0.5f) * 94f, 142f)).ToArray();
            LiveStroke ring = LiveInk(world, "Ma lettre", 7f, UiKit.Ochre); int rung = -1;
            _mapAnim.Add((now, st) =>
            {
                if (world == null || drop == null) return;
                const float each = 1.1f; float t = Mathf.Repeat(now - _liveAt, each * word.Length + 1.4f); int i = Mathf.Min(word.Length, Mathf.FloorToInt(t / each)); float u = i < word.Length ? EtSmooth((t - i * each) / 0.65f) : 1f;
                Vector2 At(int k) { if (k < 0) return new Vector2(960f, 800f); F.LiveOuija.Spot(word[k] - 'A', out float lx, out float ly); return new Vector2(lx, ly); }
                Vector2 a = At(i - 1), b = At(Mathf.Min(i, word.Length - 1)), p = Vector2.Lerp(a, b, u); int done = i < word.Length && u >= 1f && t - i * each > 0.85f ? i + 1 : i;
                if (t < each && i == 0) p = Vector2.Lerp(new Vector2(584f, 800f), b, u);
                LivePut(drop, p.x, p.y); LiveTurn(drop, Mathf.Clamp((b.x - a.x) * 0.02f * Mathf.Sin(u * Mathf.PI), -12f, 12f)); paws(p.x, p.y, now);
                for (int k = 0; k < tiles.Length; k++) OuijaTilePose(tiles[k], word.Substring(k, 1), k < done, k % 3 == 0, k == done, false, now);
                int want = done < word.Length && done % 3 == 0 ? done : -1; if (want != rung) { rung = want; ring.Clear(); if (want >= 0) { Vector2 r = At(want); ring.Arc(r.x, r.y, 62f, 0f, 360f); } ring.Done(); }
                ring.color = new Color(UiKit.Ochre.r, UiKit.Ochre.g, UiKit.Ochre.b, 0.65f + 0.35f * Mathf.Sin(now * 7f));
            });
        }

        // ------------------------------------------------------------------ la Statue

        /// <summary>Clic gardé, l'œil est ouvert et l'ange ne bouge pas. Clic lâché, l'œil se ferme, et l'ange est plus près.</summary>
        private void StatueTeaser(RectTransform world)
        {
            RectTransform half = LiveMask(world, "Couloir de gauche", 0, 0, 960, StageH); var pose = Enumerable.Range(0, 3).Select(k => ToyPiece(half, "mini_statue_" + k, 0, 0, 760, 960, 0.5f, 1f)).ToArray(); LiveAngel(ToyPiece(LiveMask(world, "Couloir de droite", 960, 0, 960, StageH), "mini_statue_0", 0, 0, 760, 960, 0.5f, 1f), 1, 60f, 960f);
            Image night = FairBox(world, -40, -40, 1000 + 40, StageH + 80, new Color(0.05f, 0.04f, 0.06f, 0f), "Yeux fermés"); Image eye = ToyPiece(world, "mini_statue_oeil", 372, 700, 216, 120); Action<char> mouse = LbMouse(world, 480f, 886f); float[] far = { 62f, 34f, 14f };
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return;
                float t = Mathf.Repeat(now - _liveAt, 7.2f), beat = Mathf.Repeat(t, 2.4f); int step = Mathf.FloorToInt(t / 2.4f); bool open = beat < 1.5f, moved = beat > 1.95f; int at = (moved ? step + 1 : step) % 3;
                for (int k = 0; k < 3; k++) if (pose[k] != null) { bool on = k == at; if (pose[k].enabled != on) pose[k].enabled = on; if (on) LiveAngel(pose[k], 0, far[at]); }
                float lid = open ? Mathf.Clamp01(beat / 0.12f) : 1f - Mathf.Clamp01((beat - 1.5f) / 0.12f); Color c = night.color; c.a = 0.97f * (1f - lid); night.color = c; if (eye != null) eye.transform.localScale = new Vector3(1f, Mathf.Lerp(0.1f, 1f, lid), 1f);
                mouse(open ? 'T' : 'N');
            });
        }

        // ------------------------------------------------------------------ la Cassette Maudite

        /// <summary>Une image de la bande passe, le téléphone demande combien, une patte clique la bonne cassette.</summary>
        private void CassetteTeaser(RectTransform world)
        {
            RectTransform screen = LiveMask(world, "Écran de la télévision", 510, 100, 900, 556), shot = UiKit.Rect("Image", screen); PlaceTL(shot, -120, 0, 900, 556); CassetteShot(shot, 0, 1, 2);
            RawImage snow = LiveDecor(screen, "mini_cassette_neige", 900, 556, UiKit.Hex(0x8a8a8a)); Image dim = FairBox(screen, 0, 0, 900, 556, new Color(0.03f, 0.05f, 0.05f, 0f), "Écran sombre"); ToyPiece(screen, "mini_garde_lignes", 0, 0, 900, 556);
            TextMeshProUGUI ask = FairTxt(screen, "", 24, 170, 610, 190, 70, UiKit.Cream); string q = F.LiveCassette.Ask(0, 0); Gothic(ask, q); LiveFit(ask, 34f); ask.text = q;
            var words = new TextMeshProUGUI[4]; Image glow = FairBox(world, CassetteX[1] - 122, 804, 244, 160, UiKit.Ochre, "Contour");
            for (int i = 0; i < 4; i++) { Image tape = ToyPiece(world, "mini_cassette_bande", CassetteX[i] - 116, 810, 232, 148); words[i] = FairTxt(tape != null ? tape.transform : world, F.LiveCassette.Option(0, i), 26, 15, 180, 48, 34, UiKit.Ink); LiveFit(words[i], 16f, true); }
            Image tap = LbTap(world), paw = SePaw(world);
            _mapAnim.Add((now, st) =>
            {
                if (world == null || snow == null) return; float t = Mathf.Repeat(now - _liveAt, 5.6f); bool tape = t < 2f, asked = t > 2.35f;
                int frame = Mathf.FloorToInt(now * 24f); snow.uvRect = new Rect((frame * 7 % 13) / 13f * 0.3f, (frame * 5 % 11) / 11f * 0.3f, 0.7f, 0.7f); snow.color = new Color(1f, 1f, 1f, tape ? Mathf.Clamp01(1f - t / 0.12f) : asked ? 0.16f : 1f); dim.color = new Color(0.03f, 0.05f, 0.05f, asked ? 0.62f : 0f);
                if (shot.gameObject.activeSelf != tape) shot.gameObject.SetActive(tape); ask.enabled = asked; foreach (TextMeshProUGUI w in words) w.enabled = asked;
                float go = EtSmooth((t - 2.9f) / 0.6f), back = EtSmooth((t - 4.7f) / 0.6f), k = go * (1f - back); SePawAt(paw, Mathf.Lerp(930f, CassetteX[1] + 40f, k), Mathf.Lerp(1130f, 902f, k) + (t > 3.62f && t < 3.74f ? 12f : 0f)); LbTapAt(tap, CassetteX[1] + 40f, 902f, t - 3.68f);
                glow.enabled = t > 3.68f; glow.color = t > 4.1f ? UiKit.Hex(0x7fce6a) : UiKit.Ochre;
            });
        }

        // ------------------------------------------------------------------ l'Effet Mandela

        /// <summary>Le salon, le noir, et le chat a changé de patte : une autre patte le clique.</summary>
        private void MandelaTeaser(RectTransform world)
        {
            Image[,] things = MandelaThings(world); Image[] frame = LiveFrame(world, UiKit.Ochre); Image tap = LbTap(world), paw = SePaw(world), night = FairBox(world, -40, -40, StageW + 80, StageH + 80, new Color(0.02f, 0.015f, 0.04f, 0f), "Le noir"); const int cat = 3;
            float x = MandelaRect[cat, 0], y = MandelaRect[cat, 1], w = MandelaRect[cat, 2], h = MandelaRect[cat, 3], cx = x + w * 0.66f, cy = y + h * 0.84f;
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return; float t = Mathf.Repeat(now - _liveAt, 6f); bool changed = t > 2f && t < 5.75f; for (int s = 0; s < 2; s++) if (things[cat, s] != null) things[cat, s].enabled = changed == (s == 1);
                float dark = Mathf.Max(Mathf.Clamp01(1f - Mathf.Abs(t - 2f) / 0.45f), Mathf.Clamp01(1f - Mathf.Abs(t - 5.8f) / 0.35f)); Color c = night.color; c.a = Mathf.Clamp01(dark * 2.2f) * 0.985f; night.color = c;
                float k = EtSmooth((t - 2.9f) / 0.7f) * (1f - EtSmooth((t - 5f) / 0.5f)); SePawAt(paw, Mathf.Lerp(930f, cx, k), Mathf.Lerp(1130f, cy, k) + (t > 3.72f && t < 3.84f ? 12f : 0f)); LbTapAt(tap, cx, cy, t - 3.78f);
                float pu = 6f + 3f * Mathf.Sin(now * 9f); LiveFrameAt(frame, t > 3.78f && t < 5.6f, x - pu, y - pu, w + 2f * pu, h + 2f * pu, 8f, UiKit.Ochre);
            });
        }

        // ------------------------------------------------------------------ Zone 51

        /// <summary>Clic gardé, tout le monde court. La lampe s'allume : clic lâché, des cactus. Un seul court encore : il recule.</summary>
        private void ZoneTeaser(RectTransform world, F.FlowView f)
        {
            List<F.SeatV> seats = f.seats.OrderBy(s => s.player).ToList(); int skip = Mathf.Max(0, 4 - seats.Count) / 2, me = _v != null ? _v.playerId : -1; Image lit = ToyPiece(world, "mini_zone51_lumiere", 0, 0, StageW, StageH), off = ZoneLamp(world, false), on = ZoneLamp(world, true);
            var run = seats.Select((s, i) => ZoneMake(world, s, Mathf.Min(3, i + skip))).ToList(); Action<char> mouse = LbMouse(world, 330f, 470f); int slow = seats.FindIndex(s => s.player != me);
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return; const float turn = 4.2f; float t = Mathf.Repeat(now - _liveAt, turn * 3f), beat = Mathf.Repeat(t, turn); int k = Mathf.FloorToInt(t / turn); bool light = beat > 2.1f && beat < 3.7f; float ran = Mathf.Min(beat, 1.8f) / 1.8f + (beat > 3.8f ? (beat - 3.8f) / 1.8f : 0f);
                for (int i = 0; i < run.Count; i++)
                {
                    bool caught = i == slow && k == 1; float stop = 1.8f + 0.08f * i, at = 15f + 12f * (k + ran) - 3.5f * i; int state = beat < stop || beat > 3.8f ? 1 : 0;
                    if (caught && beat >= stop) { state = beat < 2.2f ? 1 : beat < 3.7f ? 2 : 1; at -= 12f * EtSmooth((beat - 2.2f) / 0.6f); } else if (i == slow && k == 2) at -= 12f;
                    if (k == 2 && beat > 3.8f) at = Mathf.Lerp(at, 15f - 3.5f * i, EtSmooth((beat - 3.8f) / 0.4f)); ZonePose(run[i], state, at, Mathf.Min(3, i + skip), 0, now);
                }
                if (lit != null) { Color c = lit.color; c.a = Mathf.Clamp01(light ? (beat - 2.1f) / 0.12f : beat > 3.7f ? 1f - (beat - 3.7f) / 0.2f : 0f); lit.color = c; } if (on != null) on.enabled = light; if (off != null) off.enabled = !light;
                mouse(beat < 1.8f || beat > 3.8f ? 'T' : 'N');
            });
        }
    }
}
