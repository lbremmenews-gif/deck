using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// Le mini-jeu du lot 15 : Midsommeil. La table danse autour d'un mât. Mon danseur est toujours devant, les autres à leur place, et c'est le pré qui tourne derrière.
    /// Clic gauche, n'importe où : sauter ; mon danseur saute tout de suite, l'hôte confirme après. Clic droit sur un autre : tirer son ruban, il saute malgré lui.
    /// La guirlande ne glisse pas d'une image de l'hôte à l'autre : elle avance à sa vitesse depuis la dernière, pour qu'on la voie là où elle est vraiment.
    /// Règles : LiveSacre. Les images : Docs/maquette-vfx/minijeux15.js.
    /// </summary>
    public sealed partial class CombatScreen
    {
        // ================================================================== MIDSOMMEIL

        // le milieu de la ronde, ses deux rayons, où je danse (en degrés, dans le sens de la montre depuis la droite) ; où les rubans sont noués ; la hauteur d'un saut
        private const float SaCx = 960f, SaCy = 690f, SaRx = 590f, SaRy = 175f, SaFront = 112f, SaTie = 214f, SaHop = 118f;
        // tout l'horizon (deux images), sa hauteur ; le pas de la danse, par seconde ; ce que le pré tourne, en degrés par seconde
        private const float SaTour = 3840f, SaSky = 470f, SaBeat = 2.3f, SaSpin = 17f, SaBadge = 1.5f;
        private const int SaTufts = 10, SaKnots = 9;
        private static readonly Color SaGood = UiKit.Hex(0x7fbf6c), SaBad = UiKit.Hex(0xe0523a);
        private static readonly Color[] SaRibbon = { UiKit.Hex(0xe05a40), UiKit.Hex(0x4f7fd0), UiKit.Hex(0xf2c24a), UiKit.Hex(0xfffaf0) };
        private static readonly int[] SaLife = { 0, 1, 3 };   // la pivoine, la marguerite, le bouton d'or : une par vie ; celle du milieu tombe la dernière

        private static string Sa(string piece) => "mini_sacre_" + piece;
        private static Vector2 SaAt(float degrees, float far) { float a = degrees * Mathf.Deg2Rad; return new Vector2(SaCx + far * SaRx * Mathf.Cos(a), SaCy + far * SaRy * Mathf.Sin(a)); }
        /// <summary>La taille de ce qui est posé à cette hauteur de l'écran : plus c'est bas, plus c'est près.</summary>
        private static float SaNear(float y) => Mathf.LerpUnclamped(0.62f, 1.05f, (y - 515f) / 347f);
        private static float SaAngle(int seat, int mine, int all) => SaFront + 360f * ((seat - mine + all) % all) / all;

        /// <summary>Un danseur : sa carte, ses deux jambes, sa jupe, trois fleurs sur la tête, un ruban ; et, quand on le tire, le portrait de celui qui tire.</summary>
        private sealed class SaDancer
        {
            public int lives = 3; public float angle, size, side, phase; public Vector2 foot; public RectTransform root, body, bust, badge; public Image shade, paw, face, ring; public LiveStroke edge, ribbon;
            public readonly Image[] leg = new Image[2], life = new Image[3], bed = new Image[3], sleep = new Image[3];
            public readonly float[] lostAt = { -9f, -9f, -9f }; public float jumpAt = -9f, pullAt = -9f, fellAt = -9f, down, dir = 1f; public Vector2 hand;
        }

        /// <summary>Un bouquet de la guirlande, ou une touffe du pré : dans quel plan il est, pour ne changer de parent que lorsqu'il en change.</summary>
        private sealed class SaTuft { public Image im; public float far, angle; public int layer = -1, kind; public bool open; }

        private sealed class SaField
        {
            public int all; public SaDancer[] dancer; public readonly RawImage[] pane = new RawImage[2]; public RectTransform cross, under, over, crown; public RectTransform[] layer; public float[] depth;
            public readonly SaTuft[,] arm = new SaTuft[2, SaTufts]; public readonly int[] facing = new int[2]; public LiveStroke[] shadow; public List<SaTuft> grass = new List<SaTuft>(); public Image[] ring, petal;
            public float turn, spin = SaSpin, cheerAt = -9f; public int look;
        }

        /// <summary>Ce qu'un danseur fait à cette image : depuis combien de temps il a sauté (moins d'un : il est par terre), à quel point il est couché, ce que son ruban a de mou.</summary>
        private struct SaPose { public float air, flat, slack; public bool asleep; }

        // ------------------------------------------------------------------ on installe la fête

        private SaDancer SaMake(RectTransform field, string hero, float angle, int seat)
        {
            var d = new SaDancer { angle = angle, foot = SaAt(angle, 1f), phase = seat * 0.5f }; d.size = SaNear(d.foot.y); d.side = d.foot.x < SaCx - 5f ? 1f : -1f;   // la patte qui tient le ruban est du côté du mât
            d.edge = LiveInk(field, "Bord", 12f * d.size, UiKit.Ink); d.ribbon = LiveInk(field, "Ruban", 6.6f * d.size, SaRibbon[seat % SaRibbon.Length]);
            d.root = CuPoint("Danseur", field, d.foot.x, d.foot.y); d.root.localScale = Vector3.one * d.size; d.shade = ToyPiece(d.root, "mini_lueur", -112, -26, 224, 56); if (d.shade != null) d.shade.color = new Color(0.07f, 0.16f, 0.12f, 0.5f);
            d.body = CuPoint("Corps", d.root); for (int k = 0; k < 2; k++) { d.leg[k] = ToyPiece(d.body, Sa("jambe_" + hero + "_" + k), (k == 0 ? -29f : 29f) - 32f, -94, 64, 96, 0.5f, 0.1f); if (k == 0 && d.leg[k] != null) d.leg[k].transform.localScale = new Vector3(-1f, 1f, 1f); }
            d.bust = CuPoint("Buste", d.body, 0f, -66f); ToyPiece(d.bust, Sa("danseur_" + hero), -81.5f, -245, 163, 249, 0.5f, 1f); d.paw = TcPaw(d.bust, hero); if (d.paw != null) { LivePut(d.paw, d.side * 84f, -164f); d.paw.transform.localScale = Vector3.one * 0.19f; LiveTurn(d.paw, d.side * 16f); }
            ToyPiece(d.bust, Sa("jupe"), -101, -57, 203, 86, 0.5f, 0.05f); ToyPiece(d.bust, Sa("coiffe"), -103, -281, 206, 74); for (int i = 0; i < 3; i++) d.life[i] = ToyPiece(d.bust, Sa("vie_" + SaLife[i]), 0, 0, 64, 64);
            for (int i = 0; i < 3; i++) { d.bed[i] = ToyPiece(d.root, Sa("touffe_" + (i + seat) % 3), -128f + 82f * i, i == 1 ? -54f : -66f, 96, 81, 0.5f, 0.95f); CuShow(d.bed[i], false); d.sleep[i] = ToyPiece(d.root, Sa("dodo"), 0, 0, 44, 50); CuShow(d.sleep[i], false); }
            return d;
        }

        /// <summary>Tout ce qui danse, du fond vers le devant. field : là où sont le mât et la ronde (à la consigne, il est plus petit et à gauche).</summary>
        private SaField SaSet(RectTransform stage, RectTransform field, IReadOnlyList<string> hero, int mine)
        {
            var g = new SaField { all = hero.Count, dancer = new SaDancer[hero.Count] }; RectTransform sky = CuPoint("Horizon", stage); for (int i = 0; i < 2; i++) g.pane[i] = LiveDecor(sky, Sa("tour_" + i), StageW + 1f, SaSky, UiKit.Hex(0xb9d6cf)); sky.SetAsFirstSibling();
            // ceux qui dansent derrière, main dans la main : des anges, et un ours dont personne ne parle
            float[] rowX = g.all == 3 ? new[] { 1330f, 1170f, 790f, 400f, 230f, 1720f } : new[] { 600f, 760f, 240f, 1345f, 1680f }; g.ring = new Image[rowX.Length];   // l'ours d'abord ; jamais juste derrière quelqu'un de la table, où leurs fleurs se confondraient avec les siennes
            for (int i = 0; i < rowX.Length; i++) { float x = (rowX[i] - SaCx) / (1.42f * SaRx), y = SaCy - 1.42f * SaRy * Mathf.Sqrt(1f - x * x), w = 172f * SaNear(y) / 0.58f; g.ring[i] = ToyPiece(field, i == 0 ? Sa("ours_0") : Sa("ange_" + i % 3 + "0"), rowX[i] - w * 0.5f, y - w * 1.187f, w, w * 1.233f, 0.5f, 0.963f); }
            ToyPiece(field, Sa("cercle"), SaCx - 750f, SaCy - 260f, 1500, 520); g.under = CuPoint("Herbe", field); g.shadow = new[] { LiveInk(field, "Ombre", 30f, new Color(0.07f, 0.16f, 0.12f, 0.3f)), LiveInk(field, "Ombre", 30f, new Color(0.07f, 0.16f, 0.12f, 0.3f)) };
            // chacun à sa profondeur, le mât au milieu ; entre deux, un plan où la guirlande peut passer
            float[] y0 = Enumerable.Range(0, g.all).Select(s => SaAt(SaAngle(s, mine, g.all), 1f).y).ToArray(); List<int> order = Enumerable.Range(0, g.all).Append(-1).OrderBy(s => s < 0 ? SaCy + 12f : y0[s]).ToList(); g.layer = new RectTransform[g.all + 2]; g.depth = new float[g.all + 1];
            for (int i = 0; i <= order.Count; i++)
            {
                g.layer[i] = CuPoint("Fleurs", field); if (i == order.Count) break; int s = order[i]; g.depth[i] = s < 0 ? SaCy + 12f : y0[s]; if (s >= 0) { g.dancer[s] = SaMake(field, hero[s], SaAngle(s, mine, g.all), s); continue; }
                ToyPiece(field, Sa("mat"), SaCx - 56f, 154, 112, 552, 0.5f, 1f); g.crown = CuPoint("Couronne", field, SaCx, 172f); ToyPiece(g.crown, Sa("couronne"), -60, -88, 120, 96, 0.5f, 0.92f); g.cross = CuPoint("Bras", field, SaCx, 264f); ToyPiece(g.cross, Sa("croix"), -288, -32, 576, 264, 0.5f, 40f / 330f); ToyPiece(field, Sa("pied"), SaCx - 122f, 622, 244, 92);
            }
            for (int k = 0; k < 2; k++) for (int i = 0; i < SaTufts; i++) g.arm[k, i] = new SaTuft { im = ToyPiece(g.layer[0], Sa("bouquet_" + i % 3 + "0"), 0, 0, 102, 90), far = 0.16f + 0.122f * i, kind = i % 3 };
            g.over = CuPoint("Devant", field); foreach (SaDancer d in g.dancer) { d.badge = CuPoint("Tireur", field); d.ring = ToyPiece(d.badge, "mini_passager_anneau", -56, -56, 112, 112); d.badge.gameObject.SetActive(false); }
            // des touffes qui tournent avec le pré, loin des pattes de tout le monde ; des pétales dans l'air
            float[] far = { 0.36f, 0.62f, 1.34f, 0.5f, 1.3f, 0.7f }; for (int i = 0; i < 17; i++) { var t = new SaTuft { far = far[i % far.Length] + 0.03f * (i % 4), angle = i * 137.5f, kind = i % 4 }; t.im = ToyPiece(g.under, Sa("touffe_" + t.kind), 0, 0, 78, 66, 0.5f, 0.92f); t.layer = 0; g.grass.Add(t); }
            g.petal = Enumerable.Range(0, 11).Select(i => ToyPiece(field, Sa("petale_" + i % 3), 0, 0, 26, 26)).ToArray(); return g;
        }

        /// <summary>Le portrait de celui qui tire, sur le ruban.</summary>
        private void SaFace(SaDancer d, string hero) { if (d.face == null) d.face = ToyPiece(d.badge, "lien_rond_" + hero, -43, -43, 86, 86); else SeSwap(d.face, "lien_rond_" + hero); }

        // ------------------------------------------------------------------ tout bouge

        /// <summary>theta : où est la guirlande à l'écran, en degrés ; grow : la seconde, de 0 à 1 ; way : dans quel sens elle va ; look : de quel côté regarde l'ours.</summary>
        private void SaMove(SaField g, float now, float theta, float grow, float way, int look, SaPose[] pose)
        {
            float dt = Mathf.Min(0.1f, Time.unscaledDeltaTime); g.spin = Mathf.Lerp(g.spin, -Mathf.Clamp(way, -1f, 1f) * SaSpin, 1f - Mathf.Exp(-6f * dt)); g.turn += g.spin * dt;
            for (int i = 0; i < 2; i++) LivePut(g.pane[i], Mathf.Repeat(1920f * i + g.turn * SaTour / 360f + 1920f, SaTour) - 1920f + 960f, SaSky * 0.5f);
            if (g.cross != null) g.cross.localScale = new Vector3(Mathf.Cos(g.turn * Mathf.Deg2Rad), 1f, 1f); float beat = now * SaBeat * Mathf.PI; if (g.crown != null) { LivePut(g.crown, SaCx, 172f + 2f * Mathf.Sin(now * 1.7f)); LiveTurn(g.crown, 3f * Mathf.Sin(now * 1.1f)); }

            // la ronde du fond : un petit saut par temps ; ils lèvent les bras quand il se passe quelque chose, et l'ours regarde où il veut
            bool cheer = now - g.cheerAt < 0.8f; for (int i = 0; i < g.ring.Length; i++)
            {
                if (g.ring[i] == null) continue; float up = Mathf.Abs(Mathf.Sin(beat * 0.5f + i * 0.4f)) * (cheer && i > 0 ? 15f : 7f), x = g.ring[i].rectTransform.anchoredPosition.x, far = (x - SaCx) / (1.42f * SaRx); LivePut(g.ring[i], x, SaCy - 1.42f * SaRy * Mathf.Sqrt(1f - far * far) - up); LiveTurn(g.ring[i], 2.5f * Mathf.Sin(beat * 0.5f + i));
                if (i > 0) SeSwap(g.ring[i], Sa("ange_" + i % 3 + (cheer ? "1" : "0")));
            }
            if (g.ring[0] != null) { SeSwap(g.ring[0], Sa(look == 0 ? "ours_0" : "ours_1")); g.ring[0].transform.localScale = new Vector3(look < 0 ? -1f : 1f, 1f, 1f); }

            // les touffes du pré
            foreach (SaTuft t in g.grass)
            {
                if (t.im == null) continue; float a = t.angle + g.turn; Vector2 p = SaAt(a, t.far); bool front = t.far > 1f && Mathf.Sin(a * Mathf.Deg2Rad) > 0.2f; if (t.layer != (front ? 1 : 0)) { t.layer = front ? 1 : 0; t.im.transform.SetParent(front ? g.over : g.under, false); }
                LivePut(t.im, p.x, p.y); t.im.transform.localScale = Vector3.one * SaNear(p.y) * (1f + 0.045f * Mathf.Sin(now * 1.6f + t.angle));   // elles respirent
            }
            for (int i = 0; i < g.petal.Length; i++) { if (g.petal[i] == null) continue; float u = Mathf.Repeat(now * (0.05f + 0.011f * (i % 4)) + i * 0.37f, 1f), x = Mathf.Repeat(i * 391f + g.turn * 14f + 70f * Mathf.Sin(now * 0.8f + i), 2040f) - 60f; LivePut(g.petal[i], x, 60f + 900f * u); LiveTurn(g.petal[i], now * (40f + 13f * (i % 5)) + i * 60f); g.petal[i].transform.localScale = new Vector3(1f, 0.35f + 0.65f * Mathf.Abs(Mathf.Cos(now * 1.9f + i)), 1f); }

            for (int k = 0; k < 2; k++) SaGarland(g, k, now, theta + 180f * k, k == 0 ? 1f : grow); for (int s = 0; s < g.all; s++) SaDance(g, g.dancer[s], now, beat, pose[s]);
        }

        /// <summary>Une guirlande, du mât vers le dehors : ses bouquets passent devant ou derrière chacun selon leur profondeur, et leurs yeux s'ouvrent près des pattes.</summary>
        private void SaGarland(SaField g, int k, float now, float degrees, float grow)
        {
            LiveShow(g.shadow[k], grow > 0.02f ? 0.3f : 0f); if (grow > 0.02f) { Vector2 a = SaAt(degrees, 0.12f), b = SaAt(degrees, 1.28f * grow); g.shadow[k].Clear().Dot(a.x, a.y + 4f, true, 0.3f).Dot(b.x, b.y + 4f, false).Done(); }
            // devant le mât, le bout est le plus près de nous ; derrière, c'est le pied : l'ordre s'inverse
            int facing = Mathf.Sin(degrees * Mathf.Deg2Rad) >= 0f ? 1 : -1; bool sort = facing != g.facing[k]; g.facing[k] = facing; bool near = false; foreach (SaDancer d in g.dancer) if (Mathf.Abs(Mathf.DeltaAngle(degrees, d.angle)) < 34f) near = true;
            for (int n = 0; n < SaTufts; n++)
            {
                int i = facing > 0 ? n : SaTufts - 1 - n; SaTuft t = g.arm[k, i]; if (t.im == null) continue; bool on = grow > 0.02f && t.far * grow > 0.1f; CuShow(t.im, on); if (!on) continue; Vector2 p = SaAt(degrees, t.far * grow); float s = SaNear(p.y);
                int layer = 0; while (layer < g.depth.Length && p.y > g.depth[layer] + 1f) layer++; if (layer != t.layer) { t.layer = layer; t.im.transform.SetParent(g.layer[layer], false); } if (sort) t.im.transform.SetAsLastSibling();
                bool open = near && t.far > 0.7f; if (open != t.open) { t.open = open; SeSwap(t.im, Sa("bouquet_" + t.kind + (open ? "1" : "0"))); }
                LivePut(t.im, p.x, p.y - 27f * s - 4f * s * Mathf.Abs(Mathf.Sin(now * 7f + i * 0.9f))); LiveTurn(t.im, 9f * Mathf.Sin(now * 5f + i * 1.3f)); t.im.transform.localScale = Vector3.one * s * (open ? 1.08f : 0.98f) * (k == 0 ? 1f : Mathf.Clamp01(0.3f + grow));
            }
        }

        private void SaDance(SaField g, SaDancer d, float now, float beat, SaPose p)
        {
            float u = p.air >= 0f ? Mathf.Clamp01(p.air / F.LiveSacre.Air) : -1f, high = u >= 0f ? 4f * u * (1f - u) : 0f, step = Mathf.Sin(beat), flat = p.flat, up = 1f - flat; bool jumps = u >= 0f; float squash = !jumps && p.air < 0f && now - d.jumpAt < F.LiveSacre.Air + 0.12f && now - d.jumpAt > F.LiveSacre.Air ? 0.1f * (1f - (now - d.jumpAt - F.LiveSacre.Air) / 0.12f) : 0f;
            // debout, il saute et danse ; fauché, il bascule autour de ses pattes, et sa carte reste au milieu de sa place
            LivePut(d.body, -d.dir * 128f * flat, -SaHop * high - (jumps || flat > 0f ? 0f : 5f * Mathf.Abs(step)) - 34f * flat); LiveTurn(d.body, d.dir * 86f * flat + (jumps ? 0f : 2.6f * step * up)); d.body.localScale = new Vector3(1f + squash, 1f - squash, 1f); LiveTurn(d.bust, (jumps ? 5f * Mathf.Sin(u * Mathf.PI * 2f) * d.dir : -3.4f * step) * up);
            for (int k = 0; k < 2; k++) { if (d.leg[k] == null) continue; float s = k == 0 ? -1f : 1f, kick = Mathf.Max(0f, step * s); LiveTurn(d.leg[k], jumps ? -s * (12f + 26f * high) : flat > 0.3f ? s * 14f : -s * 15f * kick); LivePut(d.leg[k], s * 29f, -84.4f - (jumps ? 12f * high : 9f * kick)); }
            if (d.shade != null) { d.shade.transform.localScale = new Vector3((1f - 0.42f * high) * (1f + 0.45f * flat), 1f - 0.42f * high, 1f); LiveShow(d.shade, 0.5f - 0.2f * high); }

            // ses fleurs : une de moins à chaque chute, et elle s'envole
            for (int i = 0; i < 3; i++)
            {
                if (d.life[i] == null) continue; bool on = d.lives > (i == 1 ? 0 : i == 0 ? 1 : 2); float x = (i - 1) * 54f, y = i == 1 ? -272f : -254f, t = now - d.lostAt[i]; bool flies = !on && t >= 0f && t < 0.9f; LiveShow(d.life[i], on ? 1f : flies ? Mathf.Clamp01((0.9f - t) / 0.3f) : 0f); if (!on && !flies) continue;
                LivePut(d.life[i], flies ? x - d.dir * 230f * t : x, flies ? y - 330f * t + 620f * t * t : y); LiveTurn(d.life[i], flies ? 520f * t : 7f * Mathf.Sin(now * 2f + i * 2f + d.phase)); d.life[i].transform.localScale = Vector3.one * (flies ? 1f : 1f + 0.05f * Mathf.Sin(beat + i));
            }
            for (int i = 0; i < 3; i++)
            {
                CuShow(d.bed[i], p.asleep); if (p.asleep && d.bed[i] != null) d.bed[i].transform.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(now * 1.6f + i)); float z = Mathf.Repeat(now * 0.42f + i / 3f, 1f); LiveShow(d.sleep[i], p.asleep ? Mathf.Clamp01(Mathf.Min(z * 6f, (1f - z) * 3f)) : 0f); if (!p.asleep || d.sleep[i] == null) continue;
                LivePut(d.sleep[i], 40f + 34f * z + 12f * Mathf.Sin(z * 9f + i), -120f - 150f * z); d.sleep[i].transform.localScale = Vector3.one * (0.5f + 0.8f * z);
            }

            // le ruban, de sa patte au haut du mât : mou d'habitude, droit quand on le tire
            Vector2 hand = Vector2.Lerp(new Vector2(d.side * 88f, -262f - SaHop * high), new Vector2(d.dir * 60f, -66f), flat); d.hand = d.foot + d.size * hand; float pulled = now - d.pullAt, taut = pulled >= 0f && pulled < 0.34f ? 1f : 0f, sag = Mathf.Lerp(30f + 74f * p.slack + 34f * flat, 0f, taut), shiver = taut * 7f * Mathf.Sin(now * 90f); Vector2 tie = new Vector2(SaCx, SaTie), side = (tie - d.hand).normalized; side = new Vector2(-side.y, side.x);
            d.edge.Clear(); d.ribbon.Clear(); for (int i = 0; i < SaKnots; i++) { float t = i / (SaKnots - 1f), belly = Mathf.Sin(t * Mathf.PI); Vector2 q = Vector2.Lerp(d.hand, tie, t) + new Vector2(0f, sag * belly) + side * (shiver * belly + 5f * (1f - taut) * Mathf.Sin(now * 2.2f + t * 5f + d.angle) * belly); d.edge.Dot(q.x, q.y, i == 0); d.ribbon.Dot(q.x, q.y, i == 0); } d.edge.Done(); d.ribbon.Done(); LiveShow(d.edge, p.asleep ? 0.35f : 1f); LiveShow(d.ribbon, p.asleep ? 0.35f : 1f);
            bool shown = pulled >= 0f && pulled < SaBadge; if (d.badge.gameObject.activeSelf != shown) d.badge.gameObject.SetActive(shown); if (!shown) return; float at = Mathf.Lerp(0.34f, 0.5f, EtSmooth(pulled / 0.16f)); Vector2 m = Vector2.Lerp(d.hand, tie, at); LivePut(d.badge, m.x, m.y); d.badge.localScale = Vector3.one * SeBounce(pulled / 0.2f) * Mathf.Clamp01((SaBadge - pulled) / 0.15f) * (0.72f + 0.24f * d.size); LiveTurn(d.badge, 9f * Mathf.Sin(now * 14f) * Mathf.Clamp01(1f - pulled / 0.5f));
        }

        // ------------------------------------------------------------------ la consigne

        /// <summary>À la consigne : la ronde, en plus petit, à gauche de la feuille. Chacun saute quand la guirlande arrive, et ma patte tire le ruban d'un ami.</summary>
        private void SaTeaser(RectTransform world, F.FlowView f)
        {
            List<string> hero = f.seats.OrderBy(s => s.player).Select(s => Deck.Authority.ArcanaAuthority.ToArcana(s.classId)).ToList(); int mine = Mathf.Clamp(_v != null ? _v.playerId : 0, 0, hero.Count - 1); RectTransform stage = CuStage(world), field = CuPoint("Ronde", stage, -190f, 96f); field.localScale = Vector3.one * 0.8f;
            SaField g = SaSet(stage, field, hero, mine); var pose = new SaPose[hero.Count]; float tug = -9f, first = -1f; const float speed = 104f;
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return; if (first < 0f) { first = now; tug = now + 1.2f; } float theta = 240f + (now - first) * speed; if (now - tug > 4.6f) { tug = now; SaDancer d = g.dancer[(mine + 1 + Mathf.FloorToInt((now - first) / 4.6f) % Mathf.Max(1, hero.Count - 1)) % hero.Count]; d.pullAt = now; SaFace(d, hero[mine]); if (d.ring != null) d.ring.color = SaGood; }
                for (int s = 0; s < hero.Count; s++) { SaDancer d = g.dancer[s]; float before = Mathf.Repeat(d.angle - theta, 360f) / speed, after = Mathf.Repeat(theta - d.angle, 360f) / speed, air = before < 0.32f ? 0.32f - before : after < F.LiveSacre.Air - 0.32f ? 0.32f + after : -1f; pose[s] = new SaPose { air = air, slack = Mathf.Clamp01(1f - (now - d.pullAt) / 1.6f) }; if (air < 0f && now - d.pullAt < F.LiveSacre.Air) pose[s].air = now - d.pullAt; }
                SaMove(g, now, theta, 0f, 1f, 0, pose);
            });
        }

        // ------------------------------------------------------------------ la partie

        /// <summary>Le danseur sous la souris, -1 : aucun. Un peu plus large que lui : on clique vite.</summary>
        private static int SaUnder(int all, int mine, IReadOnlyList<int> lives, float x, float y)
        {
            int best = -1; float least = 1f; for (int s = 0; s < all; s++) { if (s == mine || lives[s] <= 0) continue; Vector2 p = SaAt(SaAngle(s, mine, all), 1f); float k = SaNear(p.y), far = Mathf.Max(Mathf.Abs(x - p.x) / (124f * k), Mathf.Abs(y - p.y + 190f * k) / (236f * k)); if (far < least) { least = far; best = s; } } return best;
        }

        /// <summary>Tests : le milieu d'un danseur, à l'écran.</summary>
        public Vector2 DebugSacreDancer(int seat) { int all = _lv != null ? Mathf.Max(1, _lv.sacre.lives.Count) : 4, mine = _v != null ? _v.playerId : 0; Vector2 p = SaAt(SaAngle(seat, mine, all), 1f); return new Vector2(p.x, p.y - 190f * SaNear(p.y)); }

        private void SaBuild(RectTransform world, RectTransform top, F.FlowView f)
        {
            List<F.SeatV> seats = f.seats.OrderBy(s => s.player).ToList(); int all = seats.Count, mine = Mathf.Clamp(_v != null ? _v.playerId : 0, 0, all - 1); List<string> hero = seats.Select(s => Deck.Authority.ArcanaAuthority.ToArcana(s.classId)).ToList();
            RectTransform stage = CuStage(world), field = CuPoint("Ronde", stage); SaField g = SaSet(stage, field, hero, mine); SaDancer me = g.dancer[mine]; var pose = new SaPose[all];

            // ---- à moi : l'étiquette sous mes pattes, la bobine qui dit quand je peux tirer, ma patte au bout de la souris
            Image tag = FairBox(field, me.foot.x - 44f, me.foot.y + 22f, 88, 32, UiKit.Ochre, "Toi"); UiKit.InkOutline(tag.gameObject, 3f); LiveFit(FairTxt(tag.transform, "TOI", 2, 0, 84, 32, 23, UiKit.Ink), 9f, true);
            RectTransform reel = CuPoint("Bobine", top, 1792f, 866f); LiveStroke track = LiveInk(reel, "Tour", 13f, new Color(0.05f, 0.04f, 0.07f, 0.55f), 0f, 0f), wound = LiveInk(reel, "Fil", 13f, UiKit.Ochre, 0f, 0f); track.Clear().Arc(0f, 0f, 78f, 0f, 360f).Done(); Image spool = ToyPiece(reel, Sa("bobine"), -62, -62, 124, 124); Image paw = TcPaw(top, hero[mine]); if (paw != null) paw.transform.localScale = Vector3.one * 0.27f; CuShow(paw, false); LiveTimer(top, 1836, 122);

            // ---- la fin, derrière un rideau de fleurs : la couronne, la robe, et l'ours
            RectTransform last = CuStage(top), end = CuPoint("Fin", last); LiveDecor(end, Sa("fin"), StageW, StageH, UiKit.Hex(0xb9d6cf)); end.gameObject.SetActive(false); Image[] veil = Enumerable.Range(0, 15).Select(i => ToyPiece(last, Sa("fleur_" + (i * 3 + i / 5) % 4), 0, 0, 400, 400)).ToArray(); foreach (Image i in veil) CuShow(i, false);

            int[] pulls = Enumerable.Repeat(0, all).ToArray(), ends = new int[all]; var wasUp = new bool[all]; float lag = 0f, theta = 0f, passAt = 0f, mineAt = -9f, overAt = -1f, emptyAt = -9f; bool first = true, ended = false; int turnsSeen = 0, seen = 0; float shownAt = -1f; System.Action<float, float> finale = null;
            _mapAnim.Add((now, st) =>
            {
                if (_lv == null || world == null) return; F.SacreV m = _lv.sacre; if (m.lives.Count < all || m.air.Count < all || m.down.Count < all) return; bool play = _liveT >= 0f && !_lv.over; float since = Mathf.Clamp(Time.unscaledTime - LiveLink.At, 0f, 0.25f);

                // ---- la guirlande : là où l'hôte la met, plus ce qu'elle a fait depuis ; un petit écart se rattrape sans se voir
                float real = SaFront + (m.a + m.w * (play ? since : 0f)) * Mathf.Rad2Deg - 360f * mine / all; if (first) theta = real; if (shownAt >= 0f) theta += m.w * Mathf.Rad2Deg * (now - shownAt) * (play ? 1f : 0f); shownAt = now; lag = Mathf.DeltaAngle(theta, real); theta += lag * (Mathf.Abs(lag) > 40f ? 1f : 1f - Mathf.Exp(-14f * Mathf.Min(0.1f, Time.unscaledDeltaTime)));
                float gap = Mathf.DeltaAngle(theta, me.angle); if (m.grow >= 1f) gap = Mathf.DeltaAngle(theta * 2f, me.angle * 2f) * 0.5f; if (play && Mathf.Abs(gap) < 40f && Mathf.Abs(passAt) < 40f && gap < 0f != passAt < 0f && m.lives[mine] > 0) Sfx.Play("mini_sacre_passe", 0.5f, 0.9f + 0.09f * Mathf.Abs(m.w)); passAt = gap;

                // ---- ce que l'hôte annonce
                if (first) { for (int s = 0; s < all; s++) { g.dancer[s].lives = m.lives[s]; pulls[s] = 0; } seen = m.pulls.Select(p => p.serial).DefaultIfEmpty(0).Max(); }
                if (LiveNew(0, m.turns)) { g.cheerAt = now; Sfx.Play("mini_sacre_flute", 0.5f, m.turns % 2 == 0 ? 1f : 0.89f); if (turnsSeen++ < 2) LivePop(960f, 190f, "DEMI-TOUR !", UiKit.Ochre); }
                if (LiveNew(1, m.grow > 0f ? 1 : 0)) { g.cheerAt = now; Sfx.Play("mini_sacre_deux", 0.85f); LivePop(960f, 190f, "ET DE DEUX !", LiveRed); }
                if (LiveNew(2, m.draws)) LivePop(960f, 190f, "ÉGALITÉ !", UiKit.Ochre);
                foreach (F.SacrePullV p in m.pulls)
                {
                    if (p.to < 0 || p.to >= all || p.seat < 0 || p.seat >= all) continue; SaDancer d = g.dancer[p.to];
                    if (p.serial > seen) { seen = p.serial; pulls[p.to] = p.serial; ends[p.to] = 0; d.pullAt = now; SaFace(d, hero[p.seat]); if (d.ring != null) { d.ring.color = UiKit.Ochre; d.ring.transform.SetAsLastSibling(); } Sfx.Play("mini_sacre_ruban", p.to == mine || p.seat == mine ? 0.85f : 0.5f, 0.94f + 0.05f * p.seat); }
                    if (p.serial == pulls[p.to] && p.end != ends[p.to]) { ends[p.to] = p.end; if (d.ring != null) d.ring.color = p.end == 1 ? SaGood : SaBad; d.pullAt = Mathf.Max(d.pullAt, now - 0.5f); if (p.end == 1) Sfx.Play("mini_sacre_sauve", 0.6f); }   // on a le temps de voir qui, et ce que ça a donné
                }

                // ---- ma souris
                int over = play && !(m.lives[mine] > 0 && m.down[mine] > 0f) ? SaUnder(all, mine, m.lives, _fairMx, _fairMy) : -1; bool ready = m.wait <= 0f; if (play && _liveRight) { if (over >= 0 && ready && m.slack[over] <= 0f && m.down[over] <= 0f) _liveAct = F.LiveSacre.Pull + over; else { emptyAt = now; Sfx.Play("mini_sacre_vide", 0.5f); } }
                else if (play && _fairClick && m.lives[mine] > 0) { _liveAct = F.LiveSacre.Jump; if (m.down[mine] <= 0f && now - me.jumpAt > F.LiveSacre.Air + F.LiveSacre.Rest) { mineAt = me.jumpAt = now; Sfx.Play("mini_sacre_saut", 0.6f); } }
                bool aims = over >= 0 && !_lv.over; LiveShow(paw, aims ? ready && m.slack[over] <= 0f ? 1f : 0.45f : 0f); if (aims && paw != null) { LivePut(paw, _fairMx, _fairMy + 26f); LiveTurn(paw, -14f + 5f * Mathf.Sin(now * 6f)); }
                float full = 1f - m.wait, shake = now - emptyAt < 0.3f ? 7f * Mathf.Sin(now * 70f) : 0f; bool reelOn = !_lv.over; if (reel.gameObject.activeSelf != reelOn) reel.gameObject.SetActive(reelOn); LivePut(reel, 1792f + shake, 866f); wound.Clear().Arc(0f, 0f, 78f, 0f, Mathf.Max(1f, 360f * full)).Done(); wound.color = ready ? UiKit.Ochre : UiKit.Cream; if (spool != null) { LiveTurn(spool, 720f * full + (ready ? 5f * Mathf.Sin(now * 3f) : 0f)); spool.transform.localScale = Vector3.one * (ready ? 1.05f + 0.04f * Mathf.Sin(now * 5f) : 0.92f); spool.color = ready ? Color.white : new Color(0.78f, 0.76f, 0.74f, 1f); }

                // ---- chacun
                for (int s = 0; s < all; s++)
                {
                    SaDancer d = g.dancer[s]; float air = m.air[s] >= 0f ? m.air[s] + (play ? since : 0f) : -1f; if (air >= 0f && Mathf.Abs(now - air - d.jumpAt) > (s == mine ? 0.26f : 0.12f)) { d.jumpAt = now - air; if (!first) Sfx.Play("mini_sacre_saut", s == mine ? 0.6f : 0.2f, 0.92f + 0.06f * s); }
                    float t = now - d.jumpAt; bool up = t >= 0f && t < F.LiveSacre.Air && m.down[s] <= 0f; if (wasUp[s] && !up && m.down[s] <= 0f) Sfx.Play("mini_sacre_pose", s == mine ? 0.42f : 0.12f, 0.95f + 0.05f * s); wasUp[s] = up;
                    if (m.lives[s] < d.lives)
                    {
                        int lost = d.lives == 3 ? 2 : d.lives == 2 ? 0 : 1; d.lives = m.lives[s]; d.lostAt[lost] = now; d.dir = m.w >= 0f == Mathf.Sin(d.angle * Mathf.Deg2Rad) >= 0f ? 1f : -1f; Sfx.Play("mini_sacre_chute", s == mine ? 0.95f : 0.6f, 0.94f + 0.05f * s); if (s == mine) LiveShake(9f);
                        if (d.lives <= 0) { g.cheerAt = now + 0.25f; Sfx.Play("mini_sacre_dodo", 0.75f, 0.9f + 0.08f * s, 0.35f); Sfx.Play("mini_sacre_souffle", 0.6f, 1f, 0.1f); if (!_lv.over) LivePop(960f, 190f, Caps(seats[s].name) + " S'ENDORT", LiveRed); }
                    }
                    if (m.down[s] > d.down + 0.4f) d.fellAt = now - (1f - m.down[s]) * F.LiveSacre.DownTime; d.down = m.down[s];   // sa chute se joue à mon horloge : celle du dernier continue quand l'hôte s'arrête
                    float gone = (now - d.fellAt) / F.LiveSacre.DownTime, flat = gone < 0.12f ? gone / 0.12f : m.lives[s] <= 0 || gone < 0.6f ? 1f : 1f - EtSmooth((gone - 0.6f) / 0.36f);
                    pose[s] = new SaPose { air = up ? t : -1f, flat = flat, slack = s < m.slack.Count ? m.slack[s] : 0f, asleep = m.lives[s] <= 0 };
                }
                SaMove(g, now, theta, EtSmooth(m.grow), play || _liveT < 0f ? m.w / 2f : 0f, m.hint, pose); first = false;
                if (!_lv.over) return; if (overAt < 0f) { overAt = now; CuShow(paw, false); g.cheerAt = now + 0.1f; Sfx.Play("mini_sacre_souffle", 0.9f); } float shut = now - overAt - 0.3f; if (!ended && shut > 0.78f) { ended = true; end.gameObject.SetActive(true); finale = SaEnd(end, hero, Mathf.Clamp(m.winner, 0, all - 1), m.bear); Sfx.Play("mini_sacre_fin", 0.7f); } SaVeil(veil, shut); finale?.Invoke(now, shut - 0.78f);   // on voit tomber le dernier, puis les fleurs se ferment
            });
        }

        /// <summary>Un rideau de grandes fleurs : elles poussent jusqu'à couvrir l'écran, puis elles s'ouvrent.</summary>
        private static void SaVeil(Image[] veil, float t)
        {
            for (int i = 0; i < veil.Length; i++)
            {
                if (veil[i] == null) continue; int c = i % 5, r = i / 5; float wait = 0.05f * (c + r), u = t < 0.78f ? Mathf.Clamp01((t - 0.16f - wait) / 0.3f) : 1f - Mathf.Clamp01((t - 0.86f - wait) / 0.34f); CuShow(veil[i], u > 0f); if (u <= 0f) continue;
                LivePut(veil[i], 192f + 384f * c, 170f + 360f * r); veil[i].transform.localScale = Vector3.one * 2.3f * EtSmooth(u); LiveTurn(veil[i], 70f * (1f - u) + 24f * i);
            }
        }

        /// <summary>La dernière image : le dernier debout, sous une montagne de fleurs ; le premier endormi, dans l'ours ; les autres dorment. Rend ce qui les fait bouger.</summary>
        private System.Action<float, float> SaEnd(RectTransform end, List<string> hero, int winner, int bear)
        {
            const float x0 = 960f, neck = 402f; if (bear == winner) bear = -1; RectTransform queen = CuPoint("Couronné", end, x0, 850f); ToyPiece(queen, Sa("robe_dos"), -450f, neck - 850f - 60f, 900, 520); RectTransform card = CuPoint("Carte", queen, 0f, neck - 850f + 96f); ToyPiece(card, Sa("danseur_" + hero[winner]), -95f, -290f, 190, 290, 0.5f, 1f); ToyPiece(card, Sa("coiffe"), -114f, -326f, 228, 82);
            Image gown = ToyPiece(queen, Sa("robe"), -450f, neck - 850f - 60f, 900, 520, 0.5f, 1f), crown = ToyPiece(end, Sa("couronne"), 0, 0, 210, 168, 0.5f, 0.9f); Image[] paws = { TcPaw(queen, hero[winner]), TcPaw(queen, hero[winner]) }; foreach (Image p in paws) if (p != null) p.transform.localScale = Vector3.one * 0.3f;
            var nap = new List<(RectTransform at, Image[] z)>(); float[] spot = { 372f, 600f, 250f }; int n = 0; for (int s = 0; s < hero.Count; s++)
            {
                if (s == winner || s == bear) continue; float x = spot[n % 3], y = 676f - 34f * (n % 2); RectTransform at = CuPoint("Dormeur", end, x, y); at.localScale = Vector3.one * (0.84f - 0.08f * (n % 2)); RectTransform lies = CuPoint("Dort", at, 118f, -64f); LiveTurn(lies, -86f); ToyPiece(lies, Sa("danseur_" + hero[s]), -81.5f, -245, 163, 249, 0.5f, 1f); ToyPiece(lies, Sa("jupe"), -101, -57, 203, 86, 0.5f, 0.05f); ToyPiece(lies, Sa("coiffe"), -103, -281, 206, 74);
                for (int i = 0; i < 3; i++) ToyPiece(at, Sa("touffe_" + (i + s) % 3), -140f + 90f * i, i == 1 ? -58f : -72f, 104, 88, 0.5f, 0.95f); nap.Add((at, Enumerable.Range(0, 3).Select(i => ToyPiece(at, Sa("dodo"), 0, 0, 44, 50)).ToArray())); n++;
            }
            RectTransform suit = null, head = null; if (bear >= 0) { suit = CuPoint("Ours", end, 1504f, 712f); ToyPiece(suit, Sa("costume"), -194f, -484f, 387, 484, 0.5f, 1f); head = CuPoint("Dedans", suit, 0f, -303f); ToyPiece(head, "lien_rond_" + hero[bear], -70, -70, 140, 140); ToyPiece(suit, Sa("crocs"), -88f, -386f, 176, 167); }
            Image[] petal = Enumerable.Range(0, 16).Select(i => ToyPiece(end, Sa("petale_" + i % 3), 0, 0, 32, 32)).ToArray(); bool rang = false, spoke = false;
            return (now, t) =>
            {
                if (end == null) return; float land = 0.86f, fall = Mathf.Clamp01((t - 0.5f) / (land - 0.5f)), bump = t > land ? 20f * Mathf.Exp(-6f * (t - land)) * Mathf.Abs(Mathf.Cos((t - land) * 13f)) : 0f, press = t > land ? 0.06f * Mathf.Exp(-7f * (t - land)) * Mathf.Cos((t - land) * 24f) : 0f;
                if (!rang && t > land) { rang = true; Sfx.Play("mini_sacre_couronne", 0.95f); } if (!spoke && bear >= 0 && t > 2f) { spoke = true; Sfx.Play("mini_sacre_ours", 0.62f); }
                card.localScale = new Vector3(1f + press, 1f - press, 1f); LiveTurn(card, 1.6f * Mathf.Sin(now * 1.4f)); if (crown != null) { LivePut(crown, x0 + 6f * Mathf.Sin(now * 1.4f), Mathf.Lerp(-120f, neck + 96f - 290f * (1f - press) + 14f, fall * fall) - bump); LiveTurn(crown, (1f - fall) * 26f + 1.6f * Mathf.Sin(now * 1.4f)); }
                if (gown != null) gown.transform.localScale = new Vector3(1f + 0.008f * Mathf.Sin(now * 1.7f), 1f + 0.014f * Mathf.Sin(now * 1.7f), 1f);   // la robe respire
                for (int k = 0; k < 2; k++) if (paws[k] != null) { float s = k == 0 ? -1f : 1f; LivePut(paws[k], s * 150f, neck - 850f + 66f - 5f * Mathf.Abs(Mathf.Sin(now * 5f + k))); LiveTurn(paws[k], s * (26f + 13f * Mathf.Sin(now * 5f + k * 1.6f))); }
                foreach ((RectTransform at, Image[] z) q in nap) for (int i = 0; i < 3; i++) { float u = Mathf.Repeat(now * 0.42f + i / 3f, 1f); LiveShow(q.z[i], Mathf.Clamp01(Mathf.Min(u * 6f, (1f - u) * 3f))); if (q.z[i] == null) continue; LivePut(q.z[i], 60f + 34f * u, -130f - 130f * u); q.z[i].transform.localScale = Vector3.one * (0.55f + 0.8f * u); }
                if (suit != null) { LiveTurn(suit, 2.2f * Mathf.Sin(now * 1.2f)); float peek = t > 2f && t < 3.1f ? Mathf.Sin((t - 2f) / 1.1f * Mathf.PI) : 0f; LivePut(head, 5f * Mathf.Sin(now * 2.3f), -303f + 6f - 12f * peek); LiveTurn(head, 12f * peek * Mathf.Sin(now * 17f)); }
                for (int i = 0; i < petal.Length; i++) { if (petal[i] == null) continue; float u = Mathf.Repeat(now * (0.13f + 0.02f * (i % 4)) + i * 0.29f, 1f); LivePut(petal[i], Mathf.Repeat(i * 263f + 50f * Mathf.Sin(now + i), 1920f), 40f + 700f * u); LiveTurn(petal[i], now * (60f + 17f * (i % 5)) + i * 40f); petal[i].transform.localScale = new Vector3(1f, 0.35f + 0.65f * Mathf.Abs(Mathf.Cos(now * 2.3f + i)), 1f); }
            };
        }
    }
}
