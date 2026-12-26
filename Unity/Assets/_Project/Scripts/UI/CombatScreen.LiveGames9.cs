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
    /// Les mini-jeux du lot 9 : Le Passager en Trop. Je clique un endroit du vaisseau, ou je garde le clic, et mon bocal y va ; sur Salem, il lui court
    /// après. Tout se voit : Salem, la chose, et où la porter. L'hôte calcule les pas de chacun : ici, on glisse d'une image à l'autre.
    /// Les mesures sont celles de Docs/maquette-vfx/minijeux9.js (les images).
    /// </summary>
    public sealed partial class CombatScreen
    {
        // ================================================================== LE PASSAGER EN TROP

        private static readonly Color PaHot = UiKit.Hex(0xf0624a), PaGold = UiKit.Hex(0xf0c04a);
        private static readonly Vector2[] PaSeats = { new Vector2(100, 490), new Vector2(100, 590), new Vector2(184, 480), new Vector2(184, 600) }, PaAside = { new Vector2(-9, -8), new Vector2(9, -8), new Vector2(-9, 9), new Vector2(9, 9) };

        /// <summary>Un joueur : son médaillon dans un bocal à poisson, et la chose dessus quand elle l'a trouvé.</summary>
        private sealed class PaPawn { public RectTransform root, head; public Image ring, hug, gauge; public GameObject tag; public float x, y, hugAt = -100f; public bool set, walks; public int state = -1; }

        /// <summary>Salem : une image par humeur, et ses deux yeux quand il passe dans un conduit.</summary>
        private sealed class PaCat { public readonly Image[] pose = new Image[5]; public Image eyes, shade; public float side = 1f, x; }

        /// <summary>La grosse flèche : sur Salem au début, puis sur la navette dès qu'on le porte.</summary>
        private sealed class PaMark { public RectTransform root; public Image wave, arrow; }

        private sealed class PaShip { public RectTransform hull; public readonly Image[] fire = new Image[2]; public Image empty, full; }

        private PaPawn PaMake(Transform world, string hero, bool mine)
        {
            var p = new PaPawn { root = UiKit.Rect("Joueur " + hero, world) }; PlaceTL(p.root, 0, 0, 160, 160);
            Image shade = ToyPiece(p.root, "mini_passager_ombre", 40, 110, 80, 34); LiveShow(shade, 0.28f);
            if (mine) { p.ring = ToyPiece(p.root, "mini_passager_anneau", 5, 5, 150, 150); if (p.ring != null) p.ring.color = UiKit.Ochre; }
            p.head = UiKit.Rect("Tête", p.root); PlaceTL(p.head, 0, 0, 160, 160); ToyPiece(p.head, "lien_rond_" + hero, 41, 41, 78, 78); ToyPiece(p.head, "mini_passager_bocal", 27, 29, 106, 111);
            p.hug = ToyPiece(p.root, "mini_passager_chose_3", 13, 11.5f, 134, 133); if (p.hug != null) p.hug.enabled = false;
            p.gauge = ToyPiece(p.root, "mini_passager_anneau", -15, -15, 190, 190); if (p.gauge != null) { p.gauge.color = PaHot; p.gauge.type = Image.Type.Filled; p.gauge.fillMethod = Image.FillMethod.Radial360; p.gauge.fillOrigin = (int)Image.Origin360.Top; p.gauge.fillClockwise = true; p.gauge.enabled = false; }
            if (mine) { Image me = FairBox(p.root, 50, -12, 60, 26, UiKit.Ochre, "Toi"); UiKit.InkOutline(me.gameObject, 3f); LiveFit(FairTxt(me.transform, "TOI", 2, 0, 56, 26, 19, UiKit.Ink), 8f, true); p.tag = me.gameObject; }
            return p;
        }

        /// <summary>left : les secondes pendant lesquelles elle le serre encore ; since : depuis quand.</summary>
        private void PaPose(PaPawn p, float now, float x, float y, float size, bool walks, bool seated, float left, float since)
        {
            LivePut(p.root, x, y); p.root.localScale = Vector3.one * size; LiveTurn(p.head, walks ? 4f * Mathf.Sin(now * 13f + p.root.GetSiblingIndex()) : 0f); bool held = left > 0f;
            if (p.tag != null) { if (p.tag.activeSelf == seated) p.tag.SetActive(!seated); LivePut(p.tag.transform, 80f, held ? -19f : 1f); }
            if (p.hug != null) { if (p.hug.enabled != held) p.hug.enabled = held; if (held) { LiveTurn(p.hug, 5f * Mathf.Sin(now * 8f)); p.hug.transform.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(now * 13f)) * (0.5f + 0.5f * SeBounce(since / 0.25f)); } }
            if (p.gauge != null) { if (p.gauge.enabled != held) p.gauge.enabled = held; if (held) p.gauge.fillAmount = left / F.LivePassager.HugTime; }
        }

        private PaCat PaSalem(Transform world)
        {
            var c = new PaCat { shade = ToyPiece(world, "mini_passager_ombre", 0, 0, 116, 49), eyes = ToyPiece(world, "mini_passager_yeux", 0, 0, 64, 34) }; float[] w = { 95, 140.4f, 118.8f, 70, 140.4f }, h = { 100, 88.4f, 113.4f, 130, 88.4f };
            for (int i = 0; i < 5; i++) { c.pose[i] = ToyPiece(world, "mini_passager_salem_" + i, 0, 0, w[i], h[i], i == 0 ? 0.45f : 0.5f, i == 0 ? 1f : i == 3 ? 0.2f : 0.5f); if (c.pose[i] != null) c.pose[i].enabled = false; }
            LiveShow(c.shade, 0f); if (c.eyes != null) c.eyes.enabled = false; return c;
        }

        /// <summary>state : 0 il se lave, 1 il file, 2 il est coincé, 3 on le porte (squirm : il se débat), -1 il n'est plus dans le couloir.</summary>
        private void PaCatAt(PaCat c, float now, int state, float x, float y, float squirm = 0f)
        {
            if (Mathf.Abs(x - c.x) > 0.5f) { c.side = x > c.x ? 1f : -1f; c.x = x; }
            F.Vaisseau.Place near = F.Vaisseau.Closest(x, y); bool duct = state == 1 && new Vector2(near.Px - x, near.Py - y).magnitude > 60f; int shown = state < 0 || duct ? -1 : state == 1 && Mathf.Repeat(now * 4.5f, 1f) > 0.5f ? 4 : state;
            for (int i = 0; i < 5; i++) if (c.pose[i] != null && c.pose[i].enabled != (i == shown)) c.pose[i].enabled = i == shown;
            if (c.eyes != null) { if (c.eyes.enabled != duct) c.eyes.enabled = duct; if (duct) LivePut(c.eyes, x, y + 1.8f * Mathf.Sin(now * 30f)); }
            LiveShow(c.shade, state >= 0 && state < 3 && !duct ? 0.28f : 0f); if (c.shade != null) LivePut(c.shade, x, y + 34f); if (shown < 0 || c.pose[shown] == null) return; Image im = c.pose[shown];
            if (state == 0) { LivePut(im, x - 4.7f, y + 36f); im.transform.localScale = new Vector3(1f, 1f + 0.03f * Mathf.Sin(now * 2.6f), 1f); }
            else if (state == 1) { LivePut(im, x, y - 6f - 5f * Mathf.Abs(Mathf.Sin(now * 14f))); im.transform.localScale = new Vector3(c.side, 1f, 1f); }
            else if (state == 2) { LivePut(im, x + 2.5f * Mathf.Sin(now * 55f), y - 14f); im.transform.localScale = new Vector3(c.side, 1f, 1f) * (1f + 0.03f * Mathf.Sin(now * 30f)); }
            else { LivePut(im, x + 79f, y - 20f); LiveTurn(im, 2.9f * Mathf.Sin(now * 3f) + squirm * 17f * Mathf.Sin(now * 26f)); }
        }

        private PaShip PaShuttle(Transform world)
        {
            var s = new PaShip { hull = UiKit.Rect("Navette", world) }; PlaceTL(s.hull, 0, 0, StageW, StageH);
            for (int i = 0; i < 2; i++) { s.fire[i] = ToyPiece(s.hull, "mini_passager_flamme_" + i, 214, 403 + 198 * i, 156, 76, 0f); if (s.fire[i] != null) s.fire[i].enabled = false; }
            ToyPiece(s.hull, "mini_passager_navette", 3, 405, 280, 270); s.empty = ToyPiece(s.hull, "mini_passager_panier_0", 104, 508, 74, 55); s.full = ToyPiece(s.hull, "mini_passager_panier_1", 104, 508, 74, 55); if (s.full != null) s.full.enabled = false;
            return s;
        }

        /// <summary>away : de combien elle est déjà partie vers la gauche ; fire, 0 à 1 : ses tuyères ; cat : Salem est dans son panier.</summary>
        private static void PaShuttleAt(PaShip s, float now, float away, float fire, bool cat)
        {
            LivePut(s.hull, 960f + away, 540f);
            for (int i = 0; i < 2; i++) if (s.fire[i] != null) { bool on = fire > 0.01f; if (s.fire[i].enabled != on) s.fire[i].enabled = on; if (on) s.fire[i].transform.localScale = new Vector3(fire * (0.9f + 0.1f * Mathf.Sin(now * 40f + i)), 0.9f, 1f); }
            if (s.empty != null && s.empty.enabled == cat) s.empty.enabled = !cat; if (s.full != null) { if (s.full.enabled != cat) s.full.enabled = cat; if (cat) LiveTurn(s.full, 2.9f * Mathf.Sin(now * 7f)); }
        }

        private PaMark PaArrow(Transform world)
        {
            var m = new PaMark { wave = ToyPiece(world, "mini_passager_onde", 0, 0, 160, 160), root = UiKit.Rect("Fleche", world) }; PlaceTL(m.root, 0, 0, 78, 84); m.root.pivot = new Vector2(0.5f, 0f);
            m.arrow = ToyPiece(m.root, "mini_passager_fleche", 0, 0, 78, 84); m.root.gameObject.SetActive(false); LiveShow(m.wave, 0f); return m;
        }

        /// <summary>La pointe de la flèche rebondit juste au-dessus de cet endroit.</summary>
        private static void PaPoint(PaMark m, float now, bool on, float x, float y, Color c)
        {
            if (m.root.gameObject.activeSelf != on) m.root.gameObject.SetActive(on); if (!on) { LiveShow(m.wave, 0f); return; }
            float beat = Mathf.Repeat(now * 1.4f, 1f); if (m.arrow != null) m.arrow.color = c; LivePut(m.root, x, y - 70f - 12f * Mathf.Abs(Mathf.Sin(now * 6f)));
            if (m.wave != null) { m.wave.color = c; LivePut(m.wave, x, y); m.wave.transform.localScale = Vector3.one * (50f + 40f * beat) / 70f; LiveShow(m.wave, 1f - beat); }
        }

        private Image PaWave(Transform world, Vector2 at, Color c) { Image im = ToyPiece(world, "mini_passager_onde", at.x - 80f, at.y - 80f, 160, 160); if (im != null) { im.color = c; im.enabled = false; } return im; }

        /// <summary>Où l'on est quand on a fait « u » (0 à 1) du chemin qui passe par ces points.</summary>
        private static Vector2 PaWalk(float u, params Vector2[] path)
        {
            float left = 0f; for (int i = 1; i < path.Length; i++) left += (path[i] - path[i - 1]).magnitude; left *= Mathf.Clamp01(u);
            for (int i = 1; i < path.Length; i++) { float d = (path[i] - path[i - 1]).magnitude; if (left <= d) return Vector2.Lerp(path[i - 1], path[i], left / d); left -= d; }
            return path[path.Length - 1];
        }

        /// <summary>À la consigne, toute la partie en sept secondes, en trois clics : barrer la route à Salem, l'attraper pendant qu'un ami arrive de l'autre côté, et la navette, la chose aux trousses.</summary>
        private void PaTeaser(RectTransform world, F.FlowView f)
        {
            List<F.SeatV> seats = f.seats.OrderBy(s => s.player).ToList(); int me = Mathf.Max(0, seats.FindIndex(s => _v != null && s.player == _v.playerId));
            string Hero(int i) => seats.Count == 0 ? "rat" : Deck.Authority.ArcanaAuthority.ToArcana(seats[(me + i) % seats.Count].classId);
            PaShip ship = PaShuttle(world); Image ring = PaWave(world, Vector2.zero, UiKit.Ochre); PaCat cat = PaSalem(world); PaPawn pal = PaMake(world, Hero(1), false), mine = PaMake(world, Hero(0), false); if (cat.pose[3] != null) cat.pose[3].transform.SetAsLastSibling();
            Image[] foe = PaCrawler(world); Action<char> mouse = LbMouse(world, 206f, 868f); Image tap = LbTap(world), paw = SePaw(world);
            Vector2 a = new Vector2(480, 540), b = new Vector2(625, 795), salem = new Vector2(792, 842), dock = new Vector2(150, 540), rest = new Vector2(560, 1130); float[] click = { 0.9f, 2.5f, 3.7f }; Vector2[] at = { b, salem, dock };
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return; float t = Mathf.Repeat(now - _liveAt, 7.6f); bool got = t > 3.05f, home = t > 6.1f; int k = t < click[1] ? 0 : t < click[2] ? 1 : 2;
                Vector2 p = t < 2.4f ? PaWalk((t - 0.95f) / 1.1f, a, b) : !got ? PaWalk((t - 2.55f) / 0.5f, b, salem - new Vector2(40, 11)) : PaWalk((t - 3.75f) / 2.3f, salem - new Vector2(40, 11), b, a, new Vector2(345, 540), dock), q = t < 3.6f ? PaWalk((t - 0.7f) / 1.6f, new Vector2(960, 665), new Vector2(960, 890), new Vector2(884, 868)) : PaWalk((t - 3.8f) / 2.9f, new Vector2(884, 868), b, a, dock);
                bool walks = t > 0.95f && t < 2.05f || t > 2.55f && t < 3.05f || t > 3.75f && t < 6.05f, palWalks = t > 0.7f && t < 2.3f || t > 3.8f && t < 6.7f; if (home) p = PaSeats[0]; if (t > 6.7f) q = PaSeats[1];
                PaShuttleAt(ship, now, 0f, t > 6.7f ? 0.5f : 0f, home); PaPose(mine, now, p.x, p.y, home ? 0.8f : 1f, walks, home, 0f, 1f); PaPose(pal, now, q.x, q.y, t > 6.7f ? 0.8f : 1f, palWalks, false, 0f, 1f);
                if (!got) cat.side = 1f; PaCatAt(cat, now, home ? -1 : got ? 3 : t > 1.7f ? 2 : 0, got ? p.x : salem.x, got ? p.y : salem.y, 0.25f);
                Vector2 z = PaWalk((t - 3.3f) / 2.9f, new Vector2(742, 680), new Vector2(700, 540), a, new Vector2(300, 540)); PaCrawl(foe, now, t > 2.9f, z.x, z.y, -1f, SeBounce((t - 2.9f) / 0.3f), t < 3.3f || home);
                bool wait = t >= click[k] && !(k == 0 ? t > 2.05f : k == 1 ? got : home); if (ring != null) { LivePut(ring, at[k].x, at[k].y); ring.transform.localScale = Vector3.one * (0.34f + 0.05f * Mathf.Sin(now * 8f)); LiveShow(ring, wait ? 0.9f : 0f); }
                float x = rest.x, y = rest.y; for (int i = 0; i < 3; i++) { float go = EtSmooth((t - click[i] + 0.55f) / 0.45f); Vector2 to = i == 1 ? at[i] + new Vector2(14, 20) : at[i]; x = Mathf.Lerp(x, to.x, go); y = Mathf.Lerp(y, to.y, go); } float back = EtSmooth((t - 4.3f) / 0.6f); x = Mathf.Lerp(x, rest.x, back); y = Mathf.Lerp(y, rest.y, back);
                float age = t - click[k]; SePawAt(paw, x, y + (age > -0.06f && age < 0.06f ? 12f : 0f)); LbTapAt(tap, at[k].x, at[k].y, age); mouse(age >= 0f && age < 0.3f ? 'G' : 'N');
            });
        }

        /// <summary>La chose : deux images de ses doigts qui courent, et son ombre.</summary>
        private Image[] PaCrawler(Transform world)
        {
            var a = new[] { ToyPiece(world, "mini_passager_ombre", 0, 0, 96, 41), ToyPiece(world, "mini_passager_chose_1", 0, 0, 114, 96), ToyPiece(world, "mini_passager_chose_2", 0, 0, 114, 96) }; LiveShow(a[0], 0f); for (int i = 1; i < 3; i++) if (a[i] != null) a[i].enabled = false; return a;
        }

        /// <summary>asleep : elle ne court pas, elle respire.</summary>
        private static void PaCrawl(Image[] a, float now, bool on, float x, float y, float side, float size = 1f, bool asleep = false)
        {
            LiveShow(a[0], on ? 0.28f : 0f); if (a[0] != null) { LivePut(a[0], x, y + 30f * size); a[0].transform.localScale = Vector3.one * size; } int step = !asleep && Mathf.Repeat(now * 5f, 1f) > 0.5f ? 2 : 1;
            for (int i = 1; i < 3; i++) { if (a[i] == null) continue; bool show = on && i == step; if (a[i].enabled != show) a[i].enabled = show; if (!show) continue; LivePut(a[i], x, y - 3f * size); a[i].transform.localScale = new Vector3(side, 1f + (asleep ? 0.05f * Mathf.Sin(now * 3.4f) : 0f), 1f) * size; LiveTurn(a[i], asleep ? 0f : 2.9f * Mathf.Sin(now * 12f)); }
        }

        private void PaBuild(RectTransform world, RectTransform top, F.FlowView f)
        {
            List<F.SeatV> seats = f.seats.OrderBy(s => s.player).ToList(); int all = seats.Count, mine = _v != null ? _v.playerId : 0, me = Mathf.Max(0, seats.FindIndex(s => s.player == mine)); string Hero(int s) => Deck.Authority.ArcanaAuthority.ToArcana(seats[s].classId);

            // ---- du fond vers le devant : la navette, mon but, Salem, les joueurs (moi au-dessus), la chose, la flèche
            PaShip ship = PaShuttle(world); Image goal = PaWave(world, Vector2.zero, UiKit.Ochre);
            PaCat cat = PaSalem(world); PaPawn[] pawn = new PaPawn[all]; foreach (int s in Enumerable.Range(0, all).OrderBy(s => s == me ? 1 : 0)) pawn[s] = PaMake(world, Hero(s), s == me); if (cat.pose[3] != null) cat.pose[3].transform.SetAsLastSibling();   // dans les bras : devant celui qui le porte
            Image[] foe = PaCrawler(world); PaMark arrow = PaArrow(world);
            LiveTimer(top, 150, 150); Image hint = FairBox(top, 44, 872, 430, 84, UiKit.Cream, "Conseil"); UiKit.InkOutline(hint.gameObject, 5f); TextMeshProUGUI said = LiveFit(FairTxt(hint.transform, "", 12, 2, 406, 80, 28, UiKit.Ink), 14f); hint.gameObject.SetActive(false);

            int was = 0; float overAt = -1f, alarm = 0f, meow = -10f, lostAt = -10f, walked = 0f, foeX = 0f, foeY = 0f, foeSide = 1f, foeSize = 1f, goalX = 0f, goalY = 0f, goalAt = -10f; bool cracked = false, gone = false, placed = false, slept = true;
            _mapAnim.Add((now, st) =>
            {
                if (_lv == null || world == null) return;
                F.PassagerV m = _lv.passager, o = _lvOld != null ? _lvOld.passager : m; if (m.xs.Count < all) return; if (o.xs.Count < all) o = m; bool over = _lv.over, play = !over && _liveT >= 0f; if (over && overAt < 0f) overAt = now; float w = over ? now - overAt : -1f;
                if (!cracked) { cracked = true; if (_liveT < 0f) Sfx.Play("mini_passager_oeuf", 0.8f, 1f, 0.3f); }

                // ---- ce que l'hôte annonce : des bruits et des mots
                int held = seats.FindIndex(s => m.state[s.player] == 1);
                if (LiveNew(1, m.hugs) && held >= 0) { pawn[held].hugAt = now; Sfx.Play("mini_passager_colle", held == me ? 1f : 0.75f); LiveShake(held == me ? 16f : 6f); LivePop(m.xs[seats[held].player], m.ys[seats[held].player] - 90f, "CÂLIN !", PaHot); }
                if (m.cat != was)
                {
                    if (m.cat < 3 && was == 3) { lostAt = now; Sfx.Play("mini_passager_glisse", 0.8f); LivePop(m.catX, m.catY - 90f, "IL A FILÉ !", PaHot); } else if (m.cat == 1 && now - meow > 4f) { meow = now; Sfx.Play("mini_passager_miaou", 0.55f); }
                    if (m.cat == 2) Sfx.Play("mini_passager_crache", 0.55f); if (m.cat == 3) { Sfx.Play("mini_passager_attrape", 0.85f); LivePop(m.catX, m.catY - 90f, "ATTRAPÉ !", UiKit.Ochre); }
                    if (m.cat == 4) { Sfx.Play("mini_passager_ronron", 0.9f); LivePop(420f, 300f, "SALEM EST À BORD !", UiKit.Ochre); }
                    was = m.cat;
                }

                // ---- la navette : les tuyères chauffent, puis elle part
                if (play && _lv.left < 10f && now > alarm) { alarm = now + (_lv.left < 4f ? 1.15f : 2.3f); Sfx.Play("mini_passager_alarme", 0.4f); }
                float part = over ? Mathf.Max(0f, w - 0.7f) : 0f, away = -620f * part * part; if (over && !gone && w > 0.45f) { gone = true; LiveShake(12f); }
                PaShuttleAt(ship, now, Mathf.Max(-900f, away), over ? Mathf.Clamp01((w - 0.3f) / 0.25f) : play && _lv.left < 5f ? 0.35f : 0f, m.cat == 4);

                // ---- chacun : à sa place dans la navette, sinon dans son couloir, un peu décalé pour qu'on voie tout le monde
                float slide = 1f - Mathf.Exp(-14f * Mathf.Min(0.1f, Time.unscaledDeltaTime)); Vector2 it = new Vector2(foeX, foeY);
                for (int s = 0; s < all; s++)
                {
                    PaPawn p = pawn[s]; int k = seats[s].player, state = m.state[k]; Vector2 to = state == 2 ? PaSeats[s % 4] : new Vector2(Mathf.Lerp(o.xs[k], m.xs[k], _lvK), Mathf.Lerp(o.ys[k], m.ys[k], _lvK)) + PaAside[s % 4];
                    if (!p.set) { p.set = true; p.x = to.x; p.y = to.y; } float dx = (to.x - p.x) * slide, dy = (to.y - p.y) * slide, gap = Mathf.Sqrt(dx * dx + dy * dy); p.x += dx; p.y += dy; p.walks = gap > 36f * Time.unscaledDeltaTime;
                    if (p.state == 1 && state != 1 && !over) { Sfx.Play("mini_passager_decolle", 0.8f); foeX = p.x; foeY = p.y; }   // elle saute de son visage
                    if (p.state >= 0 && p.state != 2 && state == 2) Sfx.Play("mini_passager_sas", 0.55f); p.state = state;
                    if (s == me && p.walks && play && (walked += gap) > 74f) { walked = 0f; Sfx.Play("mini_passager_pas", 0.16f, 0.9f + 0.2f * Mathf.Repeat(now * 7f, 1f)); }
                    PaPose(p, now, p.x + (state == 2 ? away : 0f), p.y, state == 2 ? 0.8f : 1f, p.walks && state != 2, state == 2, m.hug[k], now - p.hugAt);
                    if (p.ring != null) p.ring.color = play && state == 0 && m.nap <= 0f && held < 0 && (it - new Vector2(p.x, p.y)).magnitude < 240f && Mathf.Repeat(now * 5f, 1f) > 0.4f ? PaHot : UiKit.Ochre;   // elle est tout près : mon anneau clignote
                }
                int by = m.cat == 3 ? seats.FindIndex(s => s.player == m.carrier) : -1; float cu = o.cat == 3 || m.cat == 3 ? 1f : _lvK;
                PaCatAt(cat, now, m.cat == 4 ? -1 : by >= 0 ? 3 : Mathf.Min(m.cat, 2), by >= 0 ? pawn[by].x : Mathf.Lerp(o.catX, m.catX, cu), by >= 0 ? pawn[by].y : Mathf.Lerp(o.catY, m.catY, cu), m.squirm);

                // ---- la chose : elle court, elle saute d'un visage au bout d'un conduit, elle y dort un peu ; sur un visage, c'est le visage qui la montre
                if (!placed) { placed = true; foeX = m.foeX; foeY = m.foeY; } bool sleeps = m.nap > 0f; if (slept && !sleeps && play) Sfx.Play("mini_passager_conduit", 0.55f); slept = sleeps;
                float run = (m.foeX - foeX) * slide; if (Mathf.Abs(run) > 0.3f) foeSide = run > 0f ? 1f : -1f; foeX += run; foeY += (m.foeY - foeY) * slide; foeSize += ((sleeps ? 0.7f : 1.1f) - foeSize) * slide; PaCrawl(foe, now, held < 0, foeX, foeY, foeSide, foeSize, sleeps || over);

                // ---- la flèche : attrapez-le ; il est attrapé, par ici
                bool carried = play && m.cat == 3, seek = play && m.cat < 3 && (_liveT < 5f || now - lostAt < 2f); PaPoint(arrow, now, carried || seek, carried ? 150f : m.catX, carried ? 480f : m.catY, carried ? PaHot : PaGold);

                // ---- mon geste : cliquer, ou garder le clic, pour aller là
                int mode = m.state[mine]; if (play && mode != 1 && (_fairClick || _fairHeld)) { F.Vaisseau.Place at = F.Vaisseau.Closest(_fairMx, _fairMy); goalX = at.Px; goalY = at.Py; goalAt = now; if (_fairClick) _liveAct = F.LivePassager.Go; }
                if (goal != null) { bool on = play && mode == 0 && goalAt > 0f && new Vector2(goalX - m.xs[mine], goalY - m.ys[mine]).magnitude > 16f; LivePut(goal, goalX, goalY); goal.transform.localScale = Vector3.one * (0.34f + 0.05f * Mathf.Sin(now * 8f)); LiveShow(goal, on ? 0.9f : 0f); }

                // ---- un mot pour me dire où j'en suis
                if (hint.gameObject.activeSelf != play) hint.gameObject.SetActive(play); if (!play) return;
                int tip = mode == 1 ? 0 : m.carrier == mine ? 1 : m.cat == 3 ? 2 : 3; hint.color = tip == 0 ? UiKit.Hex(0xf2b8a6) : tip == 1 ? UiKit.Hex(0xf6d98b) : tip == 2 ? UiKit.Hex(0xbfe8c6) : UiKit.Cream;
                LiveText(said, tip == 0 ? "Tu ne vois plus rien. Un ami doit te toucher." : tip == 1 ? "Tu tiens Salem : à la navette, vite !" : tip == 2 ? "Un ami tient Salem : attire la chose ailleurs !" : "Salem file ? Arrivez des deux côtés à la fois !");
            });
        }
    }
}
