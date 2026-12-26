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
    /// Les mini-jeux du lot 10 : Le Casse-Tête. Les yeux des portes s'ouvrent ; l'un d'eux me regarde, et je suis le seul écran à le voir : un clic, et ma
    /// croix s'y pose, pour toute la table. Puis un clic sur la sortie : mon médaillon va devant, et la porte la plus choisie s'ouvre.
    /// Les mesures sont celles de Docs/maquette-vfx/minijeux10.js (les images).
    /// </summary>
    public sealed partial class CombatScreen
    {
        // ================================================================== LE CASSE-TÊTE

        private const float CuX = 960f, CuY = 524f, CuSide = 2202f, CuDoor = 316f, CuStand = 384f, CuWait = 333.75f;   // le milieu de la salle, son côté, et à quelle distance sont les yeux, les joueurs devant une porte, ceux qui attendent
        private static readonly Color CuHot = UiKit.Hex(0xf0624a);
        private static readonly Color[] CuTints = { UiKit.Hex(0xee6a50), UiKit.Hex(0x5b93dd), UiKit.Hex(0xf4bd4c), UiKit.Hex(0x7cbd92), UiKit.Hex(0xb08ad0), UiKit.Hex(0xf09a62) };
        private static readonly float[] CuCorner = { 3.5f, 0.5f, 2.5f, 1.5f };   // le coin où chacun attend, en quarts de tour depuis le haut
        private static readonly Vector2[] CuWay = { Vector2.zero, new Vector2(0f, -1f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(-1f, 0f) };
        private static readonly Vector2[] CuOut = { new Vector2(560, 300), new Vector2(770, 168), new Vector2(1150, 168), new Vector2(1370, 300) }, CuIn = { new Vector2(952, 501), new Vector2(952, 638), new Vector2(1090, 501), new Vector2(1090, 638) };
        private static readonly string[] CuFront = { "mini_cube_porte_0", "mini_cube_porte_1", "mini_cube_porte_2" }, CuHatch = { "mini_cube_trappe_0", "mini_cube_trappe_1", "mini_cube_trappe_2" }, CuEyes = { "mini_cube_oeil_0", "mini_cube_oeil_1", "mini_cube_oeil_3", "mini_cube_oeil_3", "mini_cube_oeil_2" };   // fermé, il me regarde, à droite, à gauche (le même, retourné), et la paupière à mi-chemin
        private static readonly string[] CuTrap = { "mini_cube_piege_0", "mini_cube_piege_1", "mini_cube_piege_2" }, CuNoise = { "mini_cube_froid", "mini_cube_presse", "mini_cube_grille" };
        private static readonly Vector2 CuCell = new Vector2(952f, 501f);   // la case du jouet où était la salle

        /// <summary>La salle. walls : les murs, les portes, les numéros, chacun tourné comme son mur. upright : tout ce qui se lit droit, les yeux, les pièges, les croix, les joueurs.</summary>
        private sealed class CuRoom
        {
            public RectTransform cam, walls, upright, players; public CanvasGroup veil; public RawImage face; public Image planks; public Image[,] head; public int heads;
            public readonly Image[] door = new Image[F.LiveCube.Doors], gold = new Image[F.LiveCube.Doors], eye = new Image[F.LiveCube.Doors], trap = new Image[F.LiveCube.Doors], bits = new Image[F.LiveCube.Doors];
            public readonly RectTransform[] cross = new RectTransform[F.LiveCube.Doors]; public readonly GameObject[] plate = new GameObject[F.LiveCube.Doors]; public readonly TextMeshProUGUI[] number = new TextMeshProUGUI[F.LiveCube.Doors];
        }

        /// <summary>Un joueur : son médaillon, ou ce qu'un piège en a fait (un glaçon, un dé, des morceaux).</summary>
        private sealed class CuPawn { public RectTransform root, body; public Image shade, ring, face, ice, die, bits; public GameObject tag; public Vector2 at; }

        private static void CuShow(Graphic g, bool on) { if (g != null && g.enabled != on) g.enabled = on; }
        private static RectTransform CuPoint(string name, Transform parent, float x = 0f, float y = 0f) { RectTransform rt = UiKit.Rect(name, parent); PlaceTL(rt, x, y, 0f, 0f); return rt; }   // un point : ce qu'on y accroche se place depuis lui

        /// <summary>La scène, coupée à ses bords : les murs de la salle dépassent de partout.</summary>
        private RectTransform CuStage(RectTransform world) { RectTransform s = UiKit.Rect("Scène", LiveMask(world, "Cadre", -40, -40, StageW + 80, StageH + 80)); PlaceTL(s, 40, 40, StageW, StageH); return s; }

        /// <summary>Le milieu d'une porte, depuis le milieu de la salle.</summary>
        private static Vector2 CuPlace(int door, float radius = CuDoor) { if (door <= 0) return Vector2.zero; float a = (door - 1) * Mathf.PI * 0.5f; return new Vector2(Mathf.Sin(a) * radius, -Mathf.Cos(a) * radius); }

        /// <summary>Où se tient un joueur : dans son coin tant qu'il n'a rien choisi, sinon devant sa porte, à côté des autres.</summary>
        private static Vector2 CuSpot(int s, int[] picks)
        {
            int p = picks[s]; float a = (p < 0 ? CuCorner[s % 4] : p - 1) * Mathf.PI * 0.5f; if (p < 0) return new Vector2(Mathf.Sin(a) * CuWait, -Mathf.Cos(a) * CuWait);
            int here = 0, rank = 0; for (int k = 0; k < picks.Length; k++) if (picks[k] == p) { if (k < s) rank++; here++; } float i = rank - (here - 1) * 0.5f;
            return p == 0 ? new Vector2(i * 74f, 150f) : CuPlace(p, CuStand) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (i * 84f);
        }

        /// <summary>La porte sous ce point de l'écran, -1 : aucune. Un peu plus large que son cadre : on clique vite.</summary>
        private static int CuUnder(float x, float y)
        {
            if (y > LiveStripY) return -1; float px = x - CuX, py = y - CuY; if (Mathf.Abs(px) < 126f && Mathf.Abs(py) < 126f) return 0;
            for (int d = 1; d < F.LiveCube.Doors; d++) { if (py < -180f && py > -500f && Mathf.Abs(px) < 6f - 0.62f * py) return d; float q = px; px = py; py = -q; }   // un quart de tour, et la porte suivante est en haut
            return -1;
        }

        private CuRoom CuMake(RectTransform stage, List<string> heroes)
        {
            var r = new CuRoom { cam = CuPoint("Salle", stage, CuX, CuY), head = new Image[F.LiveCube.Doors, heroes.Count], heads = heroes.Count }; r.veil = r.cam.gameObject.AddComponent<CanvasGroup>(); r.veil.blocksRaycasts = false; r.veil.interactable = false;
            r.walls = CuPoint("Murs", r.cam); r.upright = CuPoint("Droit", r.cam); r.face = LiveDecor(r.walls, "mini_cube_salle", CuSide, CuSide, UiKit.Muted); LivePut(r.face, 0f, 0f);
            for (int k = 1; k <= F.LiveCube.Doors; k++)
            {
                int d = k % F.LiveCube.Doors; RectTransform wall = CuPoint("Mur " + d, r.walls); if (d > 0) LiveTurn(wall, 90f * (d - 1)); float x = d > 0 ? -260f : -120f, y = d > 0 ? -474f : -120f, w = d > 0 ? 520f : 240f, h = d > 0 ? 270f : 240f;   // celle d'en face en dernier
                r.door[d] = ToyPiece(wall, d > 0 ? CuHatch[0] : CuFront[0], x, y, w, h); r.gold[d] = ToyPiece(wall, d > 0 ? CuHatch[1] : CuFront[1], x, y, w, h); LiveShow(r.gold[d], 0f);
                RectTransform plate = CuPoint("Numéro", wall, 0f, d > 0 ? -207f : -128f); ToyPiece(plate, "mini_cube_plaque", -41, -17, 82, 34); r.number[d] = LiveFit(FairTxt(plate, "", -41, -17, 82, 34, 23, UiKit.Cream), 10f, true); r.plate[d] = plate.gameObject;
            }
            for (int d = 0; d < F.LiveCube.Doors; d++) { r.eye[d] = ToyPiece(r.upright, CuEyes[0], 0, 0, 112, 88); r.trap[d] = ToyPiece(r.upright, CuTrap[0], 0, 0, 132, 132); CuShow(r.trap[d], false); }
            r.planks = ToyPiece(r.upright, "mini_cube_planches", 0, 0, 208, 168); CuShow(r.planks, false);
            for (int d = 0; d < F.LiveCube.Doors; d++)
            {
                r.cross[d] = CuPoint("Croix", r.upright); ToyPiece(r.cross[d], "mini_cube_croix", -66, -66, 132, 132); for (int s = heroes.Count - 1; s >= 0; s--) { r.head[d, s] = ToyPiece(r.cross[d], "lien_rond_" + heroes[s], 25, 23, 50, 50); CuShow(r.head[d, s], false); }
                r.cross[d].gameObject.SetActive(false);
            }
            r.players = CuPoint("Joueurs", r.upright);
            for (int d = 0; d < F.LiveCube.Doors; d++) { r.bits[d] = ToyPiece(r.upright, "mini_cube_miettes", 0, 0, 130, 90); LiveShow(r.bits[d], 0f); }
            return r;
        }

        private CuPawn CuMakePawn(Transform parent, string hero, bool mine)
        {
            var p = new CuPawn { root = CuPoint("Joueur " + hero, parent) }; p.shade = ToyPiece(p.root, "mini_passager_ombre", -38, -16, 76, 32); LiveShow(p.shade, 0.28f); p.body = CuPoint("Corps", p.root);
            if (mine) { p.ring = ToyPiece(p.body, "mini_passager_anneau", -60, -60, 120, 120); if (p.ring != null) p.ring.color = UiKit.Ochre; }
            p.die = ToyPiece(p.body, "mini_cube_forme_1", -54, -62, 112, 112); p.face = ToyPiece(p.body, "lien_rond_" + hero, -39, -39, 78, 78); p.ice = ToyPiece(p.body, "mini_cube_forme_0", -54, -60, 112, 112);
            p.bits = ToyPiece(p.body, "mini_cube_morceaux_" + hero, -50, -50, 100, 100);
            if (mine) { Image me = FairBox(p.root, -26, -74, 52, 24, UiKit.Ochre, "Toi"); UiKit.InkOutline(me.gameObject, 3f); LiveFit(FairTxt(me.transform, "TOI", 2, 0, 48, 24, 18, UiKit.Ink), 8f, true); p.tag = me.gameObject; }
            return p;
        }

        /// <summary>form : -1 entier, 0 pris dans un glaçon, 1 changé en dé, 2 en morceaux. below : l'étiquette « TOI » passe dessous (devant la porte du haut, elle serait coupée).</summary>
        private static void CuPose(CuPawn p, Vector2 at, float size, float turn, int form, bool below = false)
        {
            bool on = size > 0.02f; if (p.root.gameObject.activeSelf != on) p.root.gameObject.SetActive(on); if (!on) return;
            LivePut(p.root, at.x, at.y); p.body.localScale = Vector3.one * size; LiveTurn(p.body, turn); if (p.shade != null) { LivePut(p.shade, 0f, 40f * size); p.shade.transform.localScale = Vector3.one * size; }
            CuShow(p.ring, form < 0); CuShow(p.die, form == 1); CuShow(p.face, form != 2); CuShow(p.ice, form == 0); CuShow(p.bits, form == 2);
            if (p.face != null) { LivePut(p.face, form == 1 ? -4f : 0f, form == 1 ? 2f : 0f); p.face.transform.localScale = Vector3.one * (form == 1 ? 0.82f : 1f); }
            if (p.tag == null) return; bool tag = size > 0.75f; if (p.tag.activeSelf != tag) p.tag.SetActive(tag); LivePut(p.tag.transform, 0f, below ? 62f : form == 0 || form == 1 ? -72f : -62f);
        }

        /// <summary>state, par porte : 0 fermée, 1 ouverte sur la suite, 2 ouverte sur des dents. gold : la bonne porte, pour qui la connaît déjà.</summary>
        private void CuWalls(CuRoom r, float now, int room, int[] state, int gold)
        {
            if (r.face.texture != null) r.face.color = CuTints[room % CuTints.Length];
            for (int d = 0; d < F.LiveCube.Doors; d++) { SeSwap(r.door[d], (d > 0 ? CuHatch : CuFront)[state[d]]); LiveShow(r.gold[d], d == gold ? 0.52f + 0.2f * Mathf.Sin(now * 4f) : 0f); }
        }

        /// <summary>L'œil d'une porte : 0 fermé, 1 il me regarde, 2 il regarde à droite, 3 à gauche, 4 la paupière à mi-chemin.</summary>
        private void CuEye(CuRoom r, int door, Vector2 at, bool on, int look, float size) { Image im = r.eye[door]; if (im == null) return; CuShow(im, on); if (!on) return; SeSwap(im, CuEyes[look]); LivePut(im, at.x, at.y); im.transform.localScale = new Vector3(look == 3 ? -size : size, size, 1f); }

        /// <summary>Une croix, et la tête de ceux qui l'ont mise. age : depuis quand. size : elle rapetisse quand les portes s'ouvrent.</summary>
        private static void CuCross(CuRoom r, int door, Vector2 at, float age, Func<int, int> rank, float size = 1f)
        {
            LivePut(r.cross[door], at.x, at.y); r.cross[door].localScale = Vector3.one * (0.4f + 0.6f * SeBounce(age / 0.2f)) * size;
            for (int s = 0; s < r.heads; s++) { int i = rank(s); CuShow(r.head[door, s], i >= 0); if (i >= 0 && r.head[door, s] != null) LivePut(r.head[door, s], 50f - 40f * i, 48f); }
        }

        /// <summary>À la consigne, toute une salle en sept secondes : un œil me regarde, je clique, ma croix s'y pose, les autres mettent la leur ; je clique la porte qui n'en a pas, toute la table y va, et elle s'ouvre.</summary>
        private void CuTeaser(RectTransform world, F.FlowView f)
        {
            const float mid = 584f, big = 1.2f; List<string> heroes = f.seats.OrderBy(s => _v != null && s.player == _v.playerId ? -1 : s.player).Select(s => Deck.Authority.ArcanaAuthority.ToArcana(s.classId)).ToList(); int all = heroes.Count;   // moi d'abord
            CuRoom r = CuMake(CuStage(world), heroes); LivePut(r.cam, mid, CuY); r.cam.localScale = Vector3.one * big; foreach (GameObject g in r.plate) g.SetActive(false); Action<char> mouse = LbMouse(world, 130f, 880f); Image tap = LbTap(world), paw = SePaw(world);
            CuPawn[] pawn = heroes.Select(h => CuMakePawn(r.players, h, false)).ToArray(); int[] mark = { 4, 1, 2, 3 }, state = new int[F.LiveCube.Doors], corner = Enumerable.Repeat(-1, all).ToArray(), front = new int[all]; float[] crossAt = { 1.7f, 2.3f, 2.6f, 2.9f }; bool nailed = all < 4;   // à trois, une porte est clouée
            if (nailed && r.planks != null) { Vector2 q = CuPlace(3); CuShow(r.planks, true); LivePut(r.planks, q.x, q.y); } float left = mid + big * CuPlace(4).x;
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return; float t = Mathf.Repeat(now - _liveAt, 7.4f); bool open = t > 5.1f; state[0] = open ? 1 : 0; CuWalls(r, now, 0, state, -1);
                for (int d = 0; d < F.LiveCube.Doors; d++)
                {
                    int by = Array.IndexOf(mark, d); if (by >= all) by = -1; bool crossed = by >= 0 && t > crossAt[by]; Vector2 q = CuPlace(d); float peek = t - 0.35f - 0.12f * d; int look = t > 3f || peek < 0f ? 0 : d == 4 ? 1 : peek < 0.9f || peek > 1.5f && peek < 2.3f ? 2 + d % 2 : 0;
                    CuEye(r, d, q, !(d == 0 && open) && !(d == 3 && nailed), look, look == 1 ? 1.12f : 1f); if (r.cross[d].gameObject.activeSelf != crossed) r.cross[d].gameObject.SetActive(crossed); if (crossed) CuCross(r, d, q, t - crossAt[by], s => s == by ? 0 : -1);
                }
                for (int s = 0; s < all; s++)
                {
                    float u = EtSmooth((t - 4.2f - 0.14f * s) / 0.45f), w = EtSmooth((t - 5.4f - 0.1f * s) / 0.4f); Vector2 p = Vector2.Lerp(Vector2.Lerp(CuSpot(s, corner), CuSpot(s, front), u), Vector2.zero, w); p.y -= 40f * Mathf.Sin(u * Mathf.PI); CuPose(pawn[s], p, 1f - w, 0f, -1);
                }
                float a = EtSmooth((t - 1f) / 0.55f), b = EtSmooth((t - 3.4f) / 0.6f), c = EtSmooth((t - 4.6f) / 0.6f); Vector2 hand = Vector2.Lerp(Vector2.Lerp(Vector2.Lerp(new Vector2(420f, 1130f), new Vector2(left, CuY + 16f), a), new Vector2(mid, CuY + 16f), b), new Vector2(mid - 60f, 1130f), c);
                bool two = t > 3f; float age = t - (two ? 4.1f : 1.65f); SePawAt(paw, hand.x, hand.y + (age > -0.06f && age < 0.06f ? 12f : 0f)); LbTapAt(tap, two ? mid : left, CuY, age); mouse(age >= 0f && age < 0.3f ? 'G' : 'N');
            });
        }

        /// <summary>Tests : le milieu d'une porte, à l'écran.</summary>
        public Vector2 DebugCubeDoor(int door) { Vector2 p = CuPlace(door); return new Vector2(CuX + p.x, CuY + p.y); }

        private void CuBuild(RectTransform world, RectTransform top, F.FlowView f)
        {
            List<F.SeatV> seats = f.seats.OrderBy(s => s.player).ToList(); int all = seats.Count, n = F.LiveCube.Doors, mine = _v != null ? _v.playerId : 0, me = Mathf.Max(0, seats.FindIndex(s => s.player == mine));
            List<string> hero = seats.Select(s => Deck.Authority.ArcanaAuthority.ToArcana(s.classId)).ToList(); var order = new Dictionary<int, int>(); for (int s = 0; s < all; s++) order[seats[s].player] = s; IEnumerable<int> meLast = Enumerable.Range(0, all).OrderBy(s => s == me ? 1 : 0);

            // ---- du fond vers le devant : le dehors (on ne le voit qu'à la fin), la salle et ce qu'elle contient, les joueurs une fois sortis
            RectTransform outside = UiKit.Rect("Dehors", world); PlaceTL(outside, 0, 0, StageW, StageH); LiveDecor(outside, "mini_cube_dehors", StageW, StageH, LiveNight); RectTransform toy = CuPoint("Jouet", outside, 960f, 500f);
            Image[] twist = { ToyPiece(toy, "mini_cube_jouet_0", -459, -350, 1000, 640), ToyPiece(toy, "mini_cube_jouet_1", -459, -350, 1000, 640) }; outside.gameObject.SetActive(false);
            CuRoom r = CuMake(CuStage(world), hero); RectTransform hands = UiKit.Rect("Mains", world); PlaceTL(hands, 0, 0, StageW, StageH); hands.gameObject.SetActive(false);
            CuPawn[] pawn = new CuPawn[all], last = new CuPawn[all]; foreach (int s in meLast) { pawn[s] = CuMakePawn(r.players, hero[s], s == me); last[s] = CuMakePawn(hands, hero[s], s == me); }

            // ---- autour : les salles passées, le temps, ce qu'il faut faire maintenant, et « ça s'ouvre »
            RectTransform aside = UiKit.Rect("Autour", top); PlaceTL(aside, 0, 0, StageW, StageH); Image[] cell = Enumerable.Range(0, F.LiveCube.Goal).Select(i => ToyPiece(aside, "mini_cube_case_0", 102, 262 + 116 * i, 96, 96)).ToArray(); float[] cellAt = Enumerable.Repeat(-9f, cell.Length).ToArray(); LiveTimer(top, 150, 150);
            Image hint = FairBox(aside, 40, 806, 452, 146, UiKit.Cream, "Conseil"); UiKit.InkOutline(hint.gameObject, 6f); TextMeshProUGUI said = LiveFit(FairTxt(hint.transform, "", 14, 4, 424, 138, 38, UiKit.Ink), 18f); hint.gameObject.SetActive(false);
            Image soon = FairBox(aside, 1556, 116, 320, 68, LiveRed, "Ouverture"); UiKit.InkOutline(soon.gameObject, 6f); TextMeshProUGUI count = LiveFit(FairTxt(soon.transform, "", 6, 0, 308, 68, 36, UiKit.Cream), 14f, true); soon.gameObject.SetActive(false);

            int room = -1, phase = -1, dir = 0, passed = 0, sec = -1; float at = 0f, hintAt = -9f, overAt = -1f; bool shook = true, told = true;
            int[] state = new int[n], picks = new int[all], cross = Enumerable.Repeat(-1, all).ToArray(), look = new int[n]; float[] crossAt = Enumerable.Repeat(-9f, all).ToArray(), lookAt = Enumerable.Repeat(-9f, n).ToArray(); int before = -1;
            _mapAnim.Add((now, st) =>
            {
                if (_lv == null || world == null) return; F.CubeV m = _lv.cube; if (m.picks.Count < all || m.plates.Count < n || m.looks.Count < n) return; bool over = _lv.over, first = phase < 0, play = !over && _liveT >= 0f;
                if (over)
                {
                    // ---- la fin : la salle n'était qu'une case. Elle rapetisse, et voici le jouet, et celui qui joue avec
                    if (overAt < 0f) { overAt = now; outside.gameObject.SetActive(true); hands.gameObject.SetActive(true); aside.gameObject.SetActive(false); r.upright.gameObject.SetActive(false); foreach (GameObject g in r.plate) g.SetActive(false); CuWalls(r, now, Mathf.Max(0, m.room), state, -1); }
                    float w = now - overAt, u = EtSmooth(w / 0.75f); Vector2 mid = Vector2.Lerp(new Vector2(CuX, CuY), CuCell, u); float side = Mathf.Exp(Mathf.Lerp(Mathf.Log(CuSide), Mathf.Log(132f), u)), far = side / 132f;
                    // tout recule d'un seul mouvement, les mains avec le jouet : la salle reste dans sa case du début à la fin
                    outside.localScale = Vector3.one * far; LivePut(outside, mid.x + (StageW * 0.5f - CuCell.x) * far, mid.y + (StageH * 0.5f - CuCell.y) * far); bool win = _lv.level == 2, turned = !win && w > 1.5f && Mathf.FloorToInt((w - 1.5f) / 0.4f) % 2 == 0; CuShow(twist[0], !turned); CuShow(twist[1], turned);
                    bool still = w < 1.1f; if (r.cam.gameObject.activeSelf != still) r.cam.gameObject.SetActive(still); if (still) { LivePut(r.cam, mid.x, mid.y); r.cam.localRotation = Quaternion.identity; r.cam.localScale = Vector3.one * (side / CuSide); r.veil.alpha = 1f - Mathf.Clamp01((w - 0.8f) / 0.3f); }
                    for (int s = 0; s < all; s++)
                    {
                        float z = Mathf.Clamp01((w - 0.95f - 0.17f * s) / 0.45f); if (z <= 0f) { CuPose(last[s], Vector2.zero, 0f, 0f, -1); continue; } Vector2 p = win ? Vector2.Lerp(CuCell, CuOut[s % 4], z) : CuIn[s % 4];
                        if (win) p.y -= 190f * Mathf.Sin(z * Mathf.PI) + (z >= 1f ? 9f * Mathf.Abs(Mathf.Sin(now * 5f + s)) : 0f); else if (turned) p.y += 4f * Mathf.Sin(now * 60f + s);
                        CuPose(last[s], p, win ? 0.3f + 0.95f * z : 0.72f * SeBounce(z), win ? 344f * (1f - z) : 0f, win ? -1 : m.form);
                    }
                    return;
                }

                // ---- ce que l'hôte annonce : une autre salle, la suite, une croix, un œil qui s'ouvre
                if (m.room != room) { room = m.room; for (int d = 0; d < n; d++) r.number[d].text = m.plates[d].ToString(); for (int s = 0; s < all; s++) cross[s] = -1; }
                for (int s = 0; s < all; s++) picks[s] = m.picks[seats[s].player];
                if (m.phase != phase)
                {
                    phase = m.phase; at = first ? now - (phase == 0 ? m.u * F.LiveCube.Enter : phase == 3 ? m.u * F.LiveCube.Show : 9f) : now; shook = told = first; hintAt = now; if (phase == 3) dir = m.good ? m.safe : -1; else before = m.form;
                    if (!first && phase == 1) Sfx.Play("mini_cube_oeil", 0.6f, 1f, 0.2f); if (!first && phase == 0) Sfx.Play("mini_cube_porte", 0.35f, 1f, 0.45f); if (!first && phase == 2) Sfx.Play("mini_cube_tour", 0.5f);
                    if (!first && phase == 3) { Sfx.Play("mini_cube_porte", 0.9f, 1f, 0.35f); if (!m.good) Sfx.Play(CuNoise[Mathf.Clamp(m.form, 0, 2)], 0.9f, 1f, 0.55f); if (!m.good || m.passed < m.goal) Sfx.Play(m.good ? "mini_cube_salle" : "mini_cube_roule", 0.8f, 1f, m.good ? 1.6f : 2.7f); }
                }
                float t = now - at; if (phase == 3 && !shook && t > 0.55f) { shook = true; LiveShake(m.good ? 6f : 22f); } if (phase == 3 && !told && t > 0.6f) { told = true; LivePop(CuX, 330f, m.good ? "ON PASSE !" : "REMÉLANGÉS !", m.good ? UiKit.Ochre : CuHot); }
                for (int s = 0; s < all; s++) { int c = m.crosses[seats[s].player]; if (c == cross[s]) continue; cross[s] = c; crossAt[s] = now; if (c >= 0 && !first) Sfx.Play("mini_cube_croix", s == me ? 0.7f : 0.45f, 0.9f + 0.08f * s); }
                for (int d = 0; d < n; d++) if (m.looks[d] != look[d]) { look[d] = m.looks[d]; lookAt[d] = now; }

                // ---- la caméra : on arrive par où l'on est sorti, et on s'en va par la porte ; une salle ratée tombe. De la dernière, on ne sort pas ici : la fin s'en charge
                Vector2 shift = Vector2.zero, way = dir > 0 ? CuWay[dir] : CuWay[1]; float zoom = 1f, spin = 0f, go = m.good ? 1.65f : 2.75f;
                if (phase == 0) { float u = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.7f), 3f); if (room == 0) zoom = Mathf.Lerp(0.9f, 1f, u); else if (dir == 0) zoom = Mathf.Lerp(0.42f, 1f, u); else shift = new Vector2(way.x * 1700f, way.y * 1500f) * (1f - u); }
                else if (phase == 3 && t > go && !(m.good && m.passed >= m.goal)) { float u = Mathf.Clamp01((t - go) / 0.65f); u *= u; if (dir == 0) zoom = Mathf.Lerp(1f, 4.6f, u); else { shift = new Vector2(way.x * -1700f, way.y * -1500f) * u; spin = dir < 0 ? 90f * u : 0f; } }
                LivePut(r.cam, CuX + shift.x, CuY + shift.y); r.cam.localScale = Vector3.one * zoom; LiveTurn(r.cam, spin);

                // ---- les portes, leurs yeux, leurs pièges, et les croix de la table : d'abord celle qu'on a choisie s'ouvre, puis toutes les autres
                bool search = play && (phase == 1 || phase == 2); int under = search ? CuUnder(_fairMx, _fairMy) : -1; if (under == m.seal) under = -1;
                for (int d = 0; d < n; d++) { bool shown = phase == 3 && t > (d == m.exit ? 0.5f : 1f); state[d] = !shown || d == m.seal ? 0 : d == m.safe ? 1 : 2; }
                CuWalls(r, now, room, state, phase == 1 || phase == 2 ? m.safe : -1); CuShow(r.planks, m.seal >= 0); if (m.seal >= 0 && r.planks != null) { Vector2 q = CuPlace(m.seal); LivePut(r.planks, q.x, q.y); }
                for (int d = 0; d < n; d++)
                {
                    Vector2 q = CuPlace(d); bool teeth = state[d] == 2; float bite = t - (d == m.exit ? 0.5f : 1f), since = now - lookAt[d]; int shut = since < 0.07f ? 4 : look[d]; if (phase != 1) shut = 0;
                    CuEye(r, d, q, state[d] == 0 && d != m.seal, shut, (shut == 1 ? 1.12f + 0.1f * Mathf.Sin(Mathf.Min(1f, since * 3f) * Mathf.PI) : 1f) * (d == under ? 1.09f : 1f));
                    if (r.trap[d] != null) { CuShow(r.trap[d], teeth); int kind = teeth ? Mathf.Clamp(m.traps[d], 0, 2) : 0; if (teeth) { SeSwap(r.trap[d], CuTrap[kind]); LivePut(r.trap[d], q.x, q.y); LiveTurn(r.trap[d], kind == 0 ? now * 28.6f : 0f); r.trap[d].transform.localScale = Vector3.one * SeBounce(bite / 0.25f) * (1f + 0.04f * Mathf.Sin(now * 9f + d)); } }
                    float fall = bite / 0.9f; bool crumbs = teeth && d == m.exit && fall < 1f; LiveShow(r.bits[d], crumbs ? 1f - fall * fall : 0f); if (crumbs && r.bits[d] != null) { LivePut(r.bits[d], q.x, q.y + 40f + 160f * fall * fall); LiveTurn(r.bits[d], fall * 40f); }
                    // une croix, plus petite et de côté quand la porte est ouverte : on voit encore qui l'a mise, et sur quoi
                    float last = -9f; for (int s = 0; s < all; s++) if (cross[s] == d) last = Mathf.Max(last, crossAt[s]); bool crossed = last > -9f; if (r.cross[d].gameObject.activeSelf != crossed) r.cross[d].gameObject.SetActive(crossed); if (!crossed) continue;
                    float aside2 = state[d] > 0 ? EtSmooth(bite / 0.2f) : 0f; CuCross(r, d, q + new Vector2(d == 2 ? -34f : d == 4 ? 34f : 74f, d == 2 || d == 4 ? 96f : d == 3 ? 6f : d == 1 ? -6f : 58f) * aside2, now - last, s => { if (cross[s] != d) return -1; int i = 0; for (int k = 0; k < s; k++) if (cross[k] == d) i++; return i; }, 1f - 0.34f * aside2);
                }

                // ---- chacun : dans son coin, devant sa porte ; puis toute la table devant la plus choisie, et dedans. Un piège les secoue, et les rend en cubes
                float slide = 1f - Mathf.Exp(-13f * Mathf.Min(0.1f, Time.unscaledDeltaTime)); if (phase == 3 && m.exit >= 0) for (int s = 0; s < all; s++) picks[s] = m.exit;
                for (int s = 0; s < all; s++)
                {
                    Vector2 to = CuSpot(s, picks); float size = 1f, twirl = 0f; int form = phase == 3 && t < 0.62f ? before : m.form;
                    if (phase == 0) { size = room == 0 && _liveT < -2.4f ? 0f : SeBounce((t - 0.25f - 0.06f * s) / 0.3f); pawn[s].at = to; }
                    pawn[s].at = Vector2.Lerp(pawn[s].at, to, slide); Vector2 p = pawn[s].at; if (phase == 3 && !m.good && t > 0.5f && t < 0.9f) p.x += 7f * Mathf.Sin(now * 70f + s);
                    if (phase == 3 && m.good) { float u = EtSmooth((t - 0.95f - 0.1f * s) / 0.42f); p = Vector2.Lerp(p, CuPlace(m.safe), u); p.y -= 70f * Mathf.Sin(u * Mathf.PI); size = 1f - u; twirl = 46f * u; }
                    CuPose(pawn[s], p, size, twirl, form, p.y < -330f);
                }

                // ---- mon geste : cliquer une porte
                if (search && _fairClick && under >= 0) { _liveAct = F.LiveCube.Click + under; if (phase == 2 && picks[me] != under) Sfx.Play("mini_passager_pas", 0.5f); }

                // ---- autour
                if (m.passed != passed) { if (m.passed > passed && m.passed <= cellAt.Length) cellAt[m.passed - 1] = now; passed = m.passed; }
                for (int i = 0; i < cell.Length; i++) if (cell[i] != null) { bool gone = i < m.passed; SeSwap(cell[i], gone ? "mini_cube_case_1" : "mini_cube_case_0"); cell[i].transform.localScale = Vector3.one * (gone ? 0.6f + 0.4f * SeBounce((now - cellAt[i]) / 0.3f) : 1f); }
                if (hint.gameObject.activeSelf != search) hint.gameObject.SetActive(search);
                if (search)
                {
                    hint.color = phase == 1 ? UiKit.Cream : UiKit.Hex(0xf6d98b); hint.transform.localScale = Vector3.one * (0.8f + 0.2f * SeBounce((now - hintAt) / 0.3f));
                    LiveText(said, phase == 1 ? cross[me] >= 0 ? "Ta croix est posée. Tu peux encore la déplacer." : m.safe >= 0 ? "La porte dorée est la bonne. Dis le contraire !" : "Une porte te regarde ? C'est un piège : clique-la !" : picks[me] < 0 ? "Par où sortir ? Clique la porte sans croix !" : "Tu as choisi. Tu peux encore changer.");
                }
                bool opens = search && m.wait > 0f && m.wait < 4.05f && (phase == 2 || cross[me] < 0); if (soon.gameObject.activeSelf != opens) soon.gameObject.SetActive(opens); if (!opens) { sec = -1; return; }
                int left = Mathf.CeilToInt(m.wait); if (left != sec) { sec = left; count.text = (phase == 1 ? "VITE : " : "ÇA S'OUVRE : ") + left; Sfx.Play("tictac", 0.45f, 0.8f); } soon.transform.localScale = Vector3.one * (1f + 0.1f * Mathf.Clamp01(1f - (left - m.wait) / 0.3f));
            });
        }
    }
}
