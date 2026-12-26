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
    /// Les mini-jeux du lot 11 : Au Coin du Bois. La table est autour du feu, dans ses sacs de couchage, avec une seule caméra, qui passe d'elle-même au suivant.
    /// Celui qui la tient a un viseur vert qui suit sa souris, et la Maîtresse n'existe que dedans : le même bois est dessiné deux fois, en couleurs pour tout le
    /// monde, en vert pour lui ; une flèche dit de quel côté elle est partie. Un clic, et l'on se retourne ; clic droit : « derrière toi ! ».
    /// Les mesures sont celles de Docs/maquette-vfx/minijeux11.js (les images).
    /// </summary>
    public sealed partial class CombatScreen
    {
        // ================================================================== AU COIN DU BOIS

        private const float BoY = 668f, BoFrameW = F.LiveBois.FrameW, BoFrameH = F.LiveBois.FrameH;   // la hauteur des visages ; ce que montre le viseur
        private static readonly Color BoHot = UiKit.Hex(0xf0624a), BoGreen = UiKit.Hex(0x2f8a4a), BoGlow = UiKit.Hex(0xe8ffde), BoGold = UiKit.Hex(0xf6d98b), BoPink = UiKit.Hex(0xf0b7a8), BoBoard = UiKit.Hex(0x2c5449);
        private static readonly Dictionary<string, Color> BoTints = new Dictionary<string, Color> { { "rat", UiKit.Hex(0xe8604a) }, { "crapaud", UiKit.Hex(0x7fb487) }, { "hibou", UiKit.Hex(0xeebb4e) }, { "serpent", UiKit.Hex(0x6a8fdc) }, { "poisson", UiKit.Hex(0xf09a55) }, { "chien", UiKit.Hex(0xb996dd) } };
        private static readonly int[] BoTrunk = { 1, 0, 2, 1, 0 };
        // les images qui changent en route : en couleurs, puis en vert
        private static readonly string[][] BoLady = BoNames("mini_bois_maitresse_", 6), BoFire = BoNames("mini_bois_feu_", 3), BoSack = { new[] { "mini_bois_sac", "mini_bois_sac_dos" }, new[] { "mini_bois_sac_n", "mini_bois_sac_dos_n" } };
        private static string[][] BoNames(string stem, int count) => new[] { "", "_n" }.Select(n => Enumerable.Range(0, count).Select(i => stem + i + n).ToArray()).ToArray();
        private const string BoLine = "Je ne filmerai plus la Maîtresse.";

        /// <summary>Un joueur dans son sac de couchage, de face ou de dos. Tout tourne autour du pied du sac.</summary>
        private sealed class BoBag { public RectTransform root, body; public Image sack, face, hat; public Image[] star; public Image ring; }

        /// <summary>Le bois : back, les arbres et la Maîtresse, qui passe devant ou derrière eux ; middle, la fumée et la lampe ; front, les joueurs et le feu.</summary>
        private sealed class BoWood { public int night, trunks; public RectTransform root, back, middle, front; public Image lady, fire; public BoBag[] bag; }

        private static Color BoTint(string hero) => BoTints.TryGetValue(hero, out Color c) ? c : UiKit.Cream;
        private static float BoSide(float x) => x > 960f ? -1f : 1f;   // la caméra est toujours du côté du feu

        private BoBag BoMakeBag(Transform parent, string hero, bool mine, int night)
        {
            var b = new BoBag { root = CuPoint("Joueur " + hero, parent) }; b.body = CuPoint("Sac", b.root); b.sack = ToyPiece(b.body, BoSack[night][0], -96, -266, 192, 267); if (night == 0 && b.sack != null) b.sack.color = BoTint(hero);
            if (mine && night == 0) { b.ring = ToyPiece(b.body, "mini_passager_anneau", -98, -270, 196, 196); if (b.ring != null) b.ring.color = UiKit.Ochre; }
            b.face = ToyPiece(b.body, "lien_rond_" + hero, -69, -241, 138, 138); if (night == 1 && b.face != null) b.face.color = UiKit.Hex(0x5fd07c);
            b.hat = ToyPiece(b.body, night == 1 ? "mini_bois_bonnet_n" : "mini_bois_bonnet", -101, -384, 202, 157); CuShow(b.hat, false);
            b.star = Enumerable.Range(0, 4).Select(i => ToyPiece(b.root, "mini_bois_tournis_" + i % 2, -22, -22, 44, 44)).ToArray(); foreach (Image s in b.star) CuShow(s, false);
            if (mine && night == 0) { Image me = FairBox(b.root, -34, -80, 68, 28, UiKit.Ochre, "Toi"); UiKit.InkOutline(me.gameObject, 3f); LiveFit(FairTxt(me.transform, "TOI", 2, 0, 64, 28, 21, UiKit.Ink), 8f, true); }
            return b;
        }

        /// <summary>pose : 0 assis, 1 retourné, 2 il a le tournis, 3 au coin. turned, hatted : depuis quand il a changé de côté, depuis quand il a le bonnet.</summary>
        private void BoSit(BoBag b, float now, int seat, float x, float y, int pose, float turned = 9f, float hatted = 9f, float size = 1f, int night = 0)
        {
            if (b == null) return; bool back = pose == F.LiveBois.Turned || pose == F.LiveBois.Corner, dizzy = pose == F.LiveBois.Dizzy; float u = Mathf.Clamp01(turned / 0.22f), thin = Mathf.Abs(Mathf.Cos((1f - u) * Mathf.PI)) * 0.94f + 0.06f; if (u < 0.5f) back = !back;
            LivePut(b.root, x, y + 172f * size); b.body.localScale = new Vector3(size * thin, size * (1f + 0.012f * Mathf.Sin(now * 2.4f + seat * 1.7f)), 1f); LiveTurn(b.body, dizzy ? 4f * Mathf.Sin(now * 5f) : pose == F.LiveBois.Corner ? 1.1f * Mathf.Sin(now * 21f) : 0f);
            SeSwap(b.sack, BoSack[night][back ? 1 : 0]); CuShow(b.face, !back); CuShow(b.ring, !back); bool hat = pose == F.LiveBois.Corner; CuShow(b.hat, hat); if (hat && b.hat != null) LivePut(b.hat, 0f, -305.5f - 90f * (1f - SeBounce(hatted / 0.3f)));
            for (int i = 0; i < b.star.Length; i++)
            {
                float a = now * 4.4f + i * Mathf.PI * 0.5f, d = Mathf.Sin(a); bool on = dizzy && d <= 0f; CuShow(b.star[i], on); if (!on || b.star[i] == null) continue;   // celles de devant cacheraient son visage
                LivePut(b.star[i], 82f * Mathf.Cos(a), -250f + 18f * d); LiveTurn(b.star[i], now * 172f); b.star[i].transform.localScale = Vector3.one * (0.85f + 0.2f * d);
            }
        }

        /// <summary>alone : ce joueur-là n'y est pas (dans son viseur, il ne se voit pas).</summary>
        private BoWood BoMake(Transform parent, IEnumerable<float> trees, List<string> heroes, int me, int night, bool alone)
        {
            string n = night == 1 ? "_n" : ""; var w = new BoWood { night = night, root = CuPoint(night == 1 ? "Verdure" : "Bois", parent), bag = new BoBag[heroes.Count] }; if (night == 1) LiveDecor(w.root, "mini_bois_n", StageW, StageH, BoGreen);
            w.back = CuPoint("Arbres", w.root); w.middle = CuPoint("Fumees", w.root); w.front = CuPoint("Table", w.root); foreach (float x in trees) { ToyPiece(w.back, "mini_bois_arbre_" + BoTrunk[w.trunks % BoTrunk.Length] + n, x - 180f, -140, 360, 800); w.trunks++; }
            w.lady = ToyPiece(w.back, BoLady[night][0], 0, 0, 640, 820); CuShow(w.lady, false); for (int s = 0; s < heroes.Count; s++) if (!(alone && s == me)) w.bag[s] = BoMakeBag(w.front, heroes[s], s == me, night);
            w.fire = ToyPiece(w.front, BoFire[night][0], 860, 734, 200, 215); ToyPiece(w.front, "mini_bois_pierres" + n, 770, 890, 380, 110); return w;
        }

        private void BoBurn(BoWood w, float now) => SeSwap(w.fire, BoFire[w.night][Mathf.FloorToInt(now * 8f) % 3]);

        /// <summary>La Maîtresse : elle court et guette derrière les arbres, se penche devant eux. lean : 0 à 1, jusqu'où elle s'est penchée ; startled : elle vient d'avoir peur.</summary>
        private void BoWalk(BoWood w, float now, bool on, float x, float y, int pose, int dir, float lean, bool startled)
        {
            Image im = w.lady; if (im == null) return; CuShow(im, on); if (!on) return; int img = Mathf.FloorToInt(now / 0.16f) % 2; float size = 0.56f, turn, side = dir;
            switch (pose)
            {
                case F.LiveBois.Walk: y -= 10f * Mathf.Abs(Mathf.Sin(now * 9.8f)); turn = 2.9f * dir; break;
                case F.LiveBois.Peek: img = 0; side = x < 260f ? 1f : x > 1660f ? -1f : dir; x += 74f * side; turn = 5.7f * side + 1.7f * Mathf.Sin(now * 2.3f); break;   // elle dépasse de l'arbre, jamais hors de l'écran
                case F.LiveBois.Come: size = Mathf.Lerp(0.56f, 0.84f, (y - F.LiveBois.WalkY) / (F.LiveBois.LoomY - F.LiveBois.WalkY)); y -= 10f * Mathf.Abs(Mathf.Sin(now * 9.8f)); turn = 0f; break;
                case F.LiveBois.Loom: img = 2; side = 1f; size = Mathf.Lerp(0.84f, 0.98f, EtSmooth(lean)); y += 6f * Mathf.Sin(now * 3.1f) - 16f * lean; turn = 1.4f * Mathf.Sin(now * 2.2f); break;
                case F.LiveBois.Point: img = 4; side = x > 960f ? -1f : 1f; size = 0.9f; turn = 1.7f * Mathf.Sin(now * 16f); break;
                default: if (startled) img = 3; size = startled ? 0.8f : 0.6f; turn = startled ? 3.4f * Mathf.Sin(now * 40f) : 9.2f * dir; y -= startled ? 30f : 14f * Mathf.Abs(Mathf.Sin(now * 15f)); break;
            }
            SeSwap(im, BoLady[w.night][img]); LivePut(im, x, y); LiveTurn(im, turn); im.transform.localScale = new Vector3(size * side, size, 1f);
            int at = pose <= F.LiveBois.Peek ? 0 : w.trunks; if (im.transform.GetSiblingIndex() != at) im.transform.SetSiblingIndex(at);
        }

        /// <summary>« Derrière toi ! » : la tête de celui qui crie, et sa bulle.</summary>
        private RectTransform BoShout(Transform parent, Color paper, out Image head)
        {
            RectTransform b = CuPoint("Cri", parent); LiveTurn(FairBox(b, 4, 16, 34, 34, UiKit.Ink, "Pointe"), 45f); Image box = FairBox(b, -150, -36, 334, 64, paper, "Bulle"); UiKit.InkOutline(box.gameObject, 6f);
            LiveFit(FairTxt(box.transform, "DERRIÈRE TOI !", 46, 0, 280, 64, 33, UiKit.Ink), 14f, true); head = ToyPiece(b, "lien_rond_rat", -193, -45, 82, 82); return b;
        }

        /// <summary>De la neige de télévision : un morceau pris au hasard dans la bande, jamais au-delà de son bord.</summary>
        private static void BoSnow(RawImage snow, float now, float w, float h)
        {
            if (snow == null) return; float k = Mathf.Floor(now * 18f); snow.uvRect = new Rect(Mathf.Repeat(k * 0.381f, 1f) * (1f - w), Mathf.Repeat(k * 0.273f, 1f) * (1f - h), w, h);
        }

        /// <summary>À la consigne : ma souris garde la Maîtresse dans le cadre, elle s'arrête derrière un ami, « derrière toi ! », il se retourne et elle s'enfuit. La caméra passe au suivant ; on me crie dessus, je clique, et je me retourne.</summary>
        private void BoTeaser(RectTransform world, F.FlowView f)
        {
            List<string> heroes = f.seats.OrderBy(s => _v != null && s.player == _v.playerId ? 9 : s.player).Select(s => Deck.Authority.ArcanaAuthority.ToArcana(s.classId)).ToList(); string mine = heroes[heroes.Count - 1]; heroes = heroes.Take(Mathf.Min(2, heroes.Count - 1)).ToList(); while (heroes.Count < 2) heroes.Add("hibou"); heroes.Add(mine);   // deux amis, et moi à droite
            float[] trees = { 30f, 405f, 775f, 1140f }, places = { 220f, 590f, 960f }; BoWood day = BoMake(world, trees, heroes, 2, 0, false); CuShow(day.fire, false); Image cam = ToyPiece(day.front, "mini_bois_camera_0", 0, 0, 190, 150), tap = LbTap(world);
            RectTransform finder = CuPoint("Viseur", world), glass = LiveMask(finder, "Verre", -BoFrameW * 0.5f, -BoFrameH * 0.5f, BoFrameW, BoFrameH); BoWood green = BoMake(glass, trees, heroes, 2, 1, true); CuShow(green.fire, false); ToyPiece(finder, "mini_bois_cadre", -320, -250, 640, 500);
            RectTransform cry = BoShout(world, UiKit.Cream, out Image head); Action<char> mouse = LbMouse(world, 960f, 896f);
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return; float t = Mathf.Repeat(now - _liveAt, 8.8f), fx, x, y = F.LiveBois.WalkY; int pose = t < 0.9f ? F.LiveBois.Walk : t < 1.6f ? F.LiveBois.Peek : t < 2.1f ? F.LiveBois.Come : t < 3.5f ? F.LiveBois.Loom : F.LiveBois.Flee; bool mineNow = t > 6.6f, films = t < 4.6f;
                x = t < 0.9f ? Mathf.Lerp(-120f, 400f, t / 0.9f) : t < 1.6f ? 400f : t < 2.1f ? Mathf.Lerp(400f, places[1], (t - 1.6f) / 0.5f) : t < 3.5f ? places[1] : mineNow ? Mathf.Lerp(places[2], -300f, (t - 7.2f) / 1.3f) : Mathf.Lerp(places[1], 1500f, t - 3.6f); if (pose == F.LiveBois.Come) y = Mathf.Lerp(F.LiveBois.WalkY, F.LiveBois.LoomY, (t - 1.6f) / 0.5f); else if (pose == F.LiveBois.Loom || mineNow && t < 7.2f) y = F.LiveBois.LoomY;
                fx = Mathf.Clamp(x, 280f, 840f); if (finder.gameObject.activeSelf != films) finder.gameObject.SetActive(films); LivePut(finder, fx, 446f); LivePut(green.root, BoFrameW * 0.5f - fx, BoFrameH * 0.5f - 446f); BoWalk(green, now, films, x, y, pose, 1, (t - 2.1f) / 1.4f, t < 3.9f); BoWalk(day, now, mineNow && t < 8.5f, x, y, F.LiveBois.Flee, -1, 0f, t < 7.2f);
                for (int s = 0; s < 3; s++) { float a = s == 1 ? 3.4f : s == 2 ? 6.55f : 99f, b = a + 1.7f; bool turned = t > a && t < b; float since = t < a ? 9f : t < b ? t - a : t - b; BoSit(day.bag[s], now, s, places[s], BoY, turned ? 1 : 0, since); BoSit(green.bag[s], now, s, places[s], BoY, turned ? 1 : 0, since, 9f, 1f, 1); }
                if (cam != null) { float u = Mathf.Clamp01((t - 4.8f) / 0.7f), h = Mathf.Sin(u * Mathf.PI), d = u < 0.5f ? -1f : 1f; LivePut(cam, Mathf.Lerp(places[2] - 104f, places[0] + 104f, u), BoY + 62f - 250f * h); LiveTurn(cam, u > 0f && u < 1f ? -516f * u : -28f * d); cam.transform.localScale = new Vector3((0.62f + 0.15f * h) * (u > 0f && u < 1f ? 1f : d), 0.62f + 0.15f * h, 1f); }
                bool his = t > 2.6f && t < 3.9f, me = t > 5.8f && t < 7f; if (cry.gameObject.activeSelf != (his || me)) cry.gameObject.SetActive(his || me); if (his || me) { SeSwap(head, "lien_rond_" + heroes[me ? 0 : 2]); LivePut(cry, me ? 930f : places[1], me ? BoY - 134f : BoY + 130f); cry.localScale = Vector3.one * SeBounce((t - (me ? 5.8f : 2.6f)) / 0.2f); }
                LbTapAt(tap, places[2], BoY + 40f, t - 6.5f); mouse(films ? 'M' : t > 6.5f && t < 6.8f ? 'G' : 'N');
            });
        }

        /// <summary>Tests : où est assis un joueur, à l'écran.</summary>
        public Vector2 DebugBoisSeat(int seat) => new Vector2(F.LiveBois.PlaceX(_lv != null ? _lv.bois.poses.Count : 4, seat), BoY);

        private void BoBuild(RectTransform world, RectTransform top, F.FlowView f)
        {
            List<F.SeatV> seats = f.seats.OrderBy(s => s.player).ToList(); int all = seats.Count, mine = Mathf.Clamp(_v != null ? _v.playerId : 0, 0, all - 1);
            List<string> hero = seats.Select(s => Deck.Authority.ArcanaAuthority.ToArcana(s.classId)).ToList(); float[] px = Enumerable.Range(0, all).Select(s => F.LiveBois.PlaceX(all, s)).ToArray(), trees = Enumerable.Range(0, all < 4 ? 4 : 5).Select(k => F.LiveBois.TreeX(all, k)).ToArray();

            // ---- du fond vers le devant : le bois en couleurs, la fumée, la lumière de la caméra, la table et le feu, la caméra elle-même
            RectTransform stage = CuStage(world); BoWood day = BoMake(stage, trees, hero, mine, 0, false);
            Image[] smoke = { ToyPiece(day.middle, "mini_bois_fumee_0", 838, 358, 245, 490, 0.5f, 480f / 490f), ToyPiece(day.middle, "mini_bois_fumee_1", 838, 358, 245, 490, 0.5f, 480f / 490f) }; foreach (Image s in smoke) LiveShow(s, 0.62f);
            Image lamp = ToyPiece(day.middle, "mini_bois_lampe", 580, 130, 760, 600), glow = ToyPiece(stage, "mini_bois_lampe", 0, 0, 300, 250), cam = ToyPiece(stage, "mini_bois_camera_0", 0, 0, 190, 150); CuShow(glow, false); LiveShow(lamp, 0.55f);   // en lumière vraie, une clarté à demi transparente paraît deux fois plus épaisse

            // ---- le viseur : le même bois, en vert, coupé au bord du cadre ; dans mon dos, il n'y a que de la neige et un point d'interrogation
            RectTransform finder = CuPoint("Viseur", stage), glass = LiveMask(finder, "Verre", -BoFrameW * 0.5f, -BoFrameH * 0.5f, BoFrameW, BoFrameH); BoWood green = BoMake(glass, trees, hero, mine, 1, true); const float Back = 2f * F.LiveBois.Blind;
            RectTransform blind = CuPoint("Dos", green.root, px[mine] - F.LiveBois.Blind); RawImage hiss = LiveDecor(blind, "mini_cassette_neige", Back, StageH, UiKit.Muted); FairBox(blind, 0, 0, Back, StageH, new Color(0.06f, 0.23f, 0.13f, 0.45f), "Voile");
            LiveOutlined(LiveFit(FairTxt(blind, "?", 10, 330, Back - 20, 240, 210, BoGlow), 60f, true)); LiveOutlined(LiveFit(FairTxt(blind, "TON DOS", 10, 556, Back - 20, 62, 40, BoGlow), 14f, true));
            Image sweep = FairBox(glass, 0, 0, BoFrameW, 56, new Color(0.91f, 1f, 0.87f, 0.1f), "Balayage"); ToyPiece(finder, "mini_bois_cadre", -320, -250, 640, 500); RectTransform rec = CuPoint("Bande", finder, -206f, -160f); Image dot = ToyPiece(rec, "consigne_rond", -12, -12, 24, 24); LiveOutlined(LiveFit(FairTxt(rec, "REC", 18, -24, 150, 48, 32, UiKit.Cream, true, TextAlignmentOptions.MidlineLeft), 12f, true)); finder.gameObject.SetActive(false); Image side = ToyPiece(stage, "mini_passager_fleche", 0, 0, 117, 126); if (side != null) side.color = BoGold; CuShow(side, false);   // de quel côté elle est partie

            // ---- par-dessus la scène : on m'a crié dessus, « crac ! », ce que je vois quand je me retourne, l'écorce, ses doigts
            RectTransform cry = BoShout(stage, UiKit.Hex(0xffd45e), out Image crier); cry.gameObject.SetActive(false); CanvasGroup cryVeil = cry.gameObject.AddComponent<CanvasGroup>(); cryVeil.blocksRaycasts = false;
            RectTransform crack = CuPoint("Crac", stage); CanvasGroup crackVeil = crack.gameObject.AddComponent<CanvasGroup>(); crackVeil.blocksRaycasts = false; ToyPiece(crack, "mini_bois_crac", -300, -121, 600, 242); LiveFit(FairTxt(crack, "CRAC !", -140, -62, 280, 122, 72, LiveRed), 24f, true); LiveTurn(crack, -2.9f); crack.gameObject.SetActive(false);
            RectTransform behind = CuPoint("Derriere", stage); LiveDecor(behind, "mini_bois_derriere", StageW, StageH, LiveNight); Image found = ToyPiece(behind, BoLady[0][3], 640, 190, 640, 820), fungus = ToyPiece(behind, "mini_bois_champignon", 840, 489, 240, 262);
            RectTransform ribbon = CuPoint("Ruban", behind, 960f, 838f); Image cloth = ToyPiece(ribbon, "ruban_titre", -430, -84, 860, 168); TextMeshProUGUI shout = LiveFit(FairTxt(ribbon, "", -330, -70, 660, 136, 84, UiKit.Ink), 30f, true); Image slip = FairBox(behind, 630, 918, 660, 52, UiKit.Cream, "Phrase"); UiKit.InkOutline(slip.gameObject, 5f); TextMeshProUGUI told = LiveFit(FairTxt(slip.transform, "", 10, 0, 640, 52, 29, UiKit.Ink), 13f, true); behind.gameObject.SetActive(false);
            RectTransform bark = CuPoint("Au coin", stage); LiveDecor(bark, "mini_bois_ecorce", StageW, StageH, LiveNight); Image board = FairBox(bark, 330, 416, 1260, 384, BoBoard, "Tableau"); UiKit.InkOutline(board.gameObject, 12f); string line = Deck.Rules.Loc.T(BoLine); var chalk = new TextMeshProUGUI[3];
            for (int i = 0; i < 3; i++) { LiveFit(FairTxt(board.transform, BoLine, 70, 24 + 114 * i, 1130, 108, 78, new Color(1f, 1f, 1f, 0.13f), true, TextAlignmentOptions.MidlineLeft), 30f, true); chalk[i] = LiveFit(FairTxt(board.transform, BoLine, 70, 24 + 114 * i, 1130, 108, 78, UiKit.Hex(0xfbf6e4), true, TextAlignmentOptions.MidlineLeft), 30f, true); chalk[i].maxVisibleCharacters = 0; }
            Image cap = ToyPiece(bark, "mini_bois_bonnet", 791, 175, 337, 262); bark.gameObject.SetActive(false);
            Image[] claw = { ToyPiece(stage, "mini_bois_doigts", 0, 0, 430, 760), ToyPiece(stage, "mini_bois_doigts", 0, 0, 430, 760) }; if (claw[1] != null) claw[1].transform.localScale = new Vector3(-1f, 1f, 1f); foreach (Image c in claw) CuShow(c, false);

            // ---- autour : la cassette, le temps, et ce qu'il faut faire maintenant
            RectTransform aside = UiKit.Rect("Autour", top); PlaceTL(aside, 0, 0, StageW, StageH); ToyPiece(aside, "mini_bois_compteur", 710, 72, 500, 104); Image[] reel = { ToyPiece(aside, "mini_bois_bobine", 744, 98, 52, 52), ToyPiece(aside, "mini_bois_bobine", 1124, 98, 52, 52) };
            FairBox(aside, 817, 131, 286, 15, UiKit.Hex(0x1c1e33), "Bande"); Image tape = FairBox(aside, 817, 131, 286, 15, UiKit.Ochre, "Pellicule"); tape.rectTransform.pivot = new Vector2(0f, 0.5f); LivePut(tape, 817f, 138.5f); Image light = ToyPiece(aside, "consigne_rond", 814, 92, 24, 24); TextMeshProUGUI count = LiveFit(FairTxt(aside, "", 842, 84, 262, 42, 31, UiKit.Cream), 14f, true);
            LiveTimer(top, 150, 150); Image hint = FairBox(aside, 40, 866, 700, 88, UiKit.Cream, "Conseil"); UiKit.InkOutline(hint.gameObject, 6f); TextMeshProUGUI said = LiveFit(FairTxt(hint.transform, "", 16, 3, 668, 82, 38, UiKit.Ink), 18f); hint.gameObject.SetActive(false);

            // ---- la fin : la caméra est tombée par terre et filme encore ; au milieu du bois, deux murs font un coin
            RectTransform end = CuPoint("Fin", stage, 960f, 370f), set = CuPoint("Plateau", end, -960f, -540f); LiveDecor(set, "mini_bois_fin", StageW, StageH, UiKit.Muted); Image star = ToyPiece(set, BoLady[0][5], 0, 0, 640, 820); BoBag[] last = Enumerable.Range(0, all).Select(s => BoMakeBag(set, hero[s], s == mine, 0)).ToArray();
            RectTransform after = CuPoint("Moniteur", stage); RawImage noise = LiveDecor(after, "mini_cassette_neige", StageW, StageH, UiKit.Muted);
            foreach (int sx in new[] { 1, -1 }) foreach (int sy in new[] { 1, -1 }) { float cx = sx > 0 ? 70f : 1850f, cy = sy > 0 ? 100f : 940f; foreach (float w in new[] { 17f, 8f }) { Color c = w > 10f ? UiKit.Ink : UiKit.Cream; FairBox(after, Mathf.Min(cx, cx + 90f * sx) - w * 0.5f, cy - w * 0.5f, 90f + w, w, c, "Repère"); FairBox(after, cx - w * 0.5f, Mathf.Min(cy, cy + 90f * sy) - w * 0.5f, w, 90f + w, c, "Repère"); } }
            Image red = ToyPiece(after, "consigne_rond", 110, 140, 36, 36); TextMeshProUGUI mark = LiveOutlined(LiveFit(FairTxt(after, "REC", 160, 122, 520, 74, 50, UiKit.Cream, true, TextAlignmentOptions.MidlineLeft), 20f, true)); end.gameObject.SetActive(false); after.gameObject.SetActive(false);

            int holder = -9, scratched = -1, wrote = -1, seen = 0; int[] poses = new int[all]; float[] posed = Enumerable.Repeat(-9f, all).ToArray(), hatted = Enumerable.Repeat(-9f, all).ToArray(); var heard = new Dictionary<int, float>(); bool rolled = false, saw = false, first = true;
            float fx = 960f, fy = 430f, held = -9f, spin = 0f, bend = 0f, crackAt = -9f, crackX = 960f, turnAt = -9f, lostAt = 9e9f, hintAt = -9f, scaredAt = -9f, barkAt = -9f, freeAt = -9f, overAt = -1f;
            Color hot = UiKit.Hex(0xff4a30), dark = UiKit.Hex(0x7a2a26), cold = UiKit.Hex(0x6b7090);
            void Hint(float now, string text, Color paper) { bool on = text != null; if (hint.gameObject.activeSelf != on) hint.gameObject.SetActive(on); if (!on) return; if (hint.color != paper) { hint.color = paper; hintAt = now; } LiveText(said, text); hint.transform.localScale = Vector3.one * (0.85f + 0.15f * SeBounce((now - hintAt) / 0.25f)); }
            _mapAnim.Add((now, st) =>
            {
                if (_lv == null || world == null) return; F.BoisV m = _lv.bois, o = _lvOld != null ? _lvOld.bois : m; if (m.poses.Count < all || m.lefts.Count < all) return; float dt = Mathf.Min(0.1f, Time.unscaledDeltaTime); bool blink = Mathf.FloorToInt(now * 2.4f) % 2 == 0;
                if (_lv.over) { if (overAt < 0f) { overAt = now; aside.gameObject.SetActive(false); CuShow(side, false); foreach (RectTransform r in new[] { cry, crack, behind, bark, blind }) r.gameObject.SetActive(false); foreach (Image c in claw) CuShow(c, false); CuShow(glow, false); CuShow(cam, false); finder.gameObject.SetActive(false); green.root.SetParent(stage, false); end.SetAsLastSibling(); after.SetAsLastSibling(); } Ending(now, now - overAt); return; }

                // ---- ce que l'hôte annonce : un « crac », la caméra qui change de mains, quelqu'un qui se retourne, une punition, un cri
                if (LiveNew(0, m.crack)) { crackAt = now; crackX = m.holder != mine ? 960f : fx < 960f ? 1500f : 420f; Sfx.Play("mini_bois_crac", 0.95f); LiveShake(9f); }   // jamais devant mon viseur
                if (m.holder != holder) { if (!first) Sfx.Play(m.holder < 0 ? "mini_bois_lance" : "mini_bois_attrape", 0.8f); if (m.holder >= 0) held = now; if (m.holder == mine) { fx = m.fx; fy = m.fy; lostAt = 9e9f; LivePop(960f, 300f, "À TOI DE FILMER !", UiKit.Ochre); } holder = m.holder; }
                for (int s = 0; s < all; s++)
                {
                    int a = poses[s], b = m.poses[s]; if (a == b) continue; poses[s] = b; if ((a == F.LiveBois.Turned || a == F.LiveBois.Corner) != (b == F.LiveBois.Turned || b == F.LiveBois.Corner)) posed[s] = now; if (b == F.LiveBois.Corner) hatted[s] = now;
                    if (b == F.LiveBois.Turned) Sfx.Play("mini_bois_tourne", s == mine ? 0.8f : 0.45f); if (s != mine) continue;
                    if (b == F.LiveBois.Dizzy) Sfx.Play("mini_bois_tournis", 0.45f); if (b == F.LiveBois.Turned) { turnAt = now; saw = m.there; Sfx.Play(m.there ? "mini_bois_bouh" : "mini_bois_personne", 0.9f, 1f, 0.14f); } if (b == F.LiveBois.Corner) { barkAt = now; wrote = -1; } if (a == F.LiveBois.Corner) freeAt = now;
                }
                if (LiveNew(1, m.scared)) { scaredAt = now; Sfx.Play("mini_bois_fuit", 0.8f, 1f, 0.05f); if (m.scaredBy != mine && m.scaredBy >= 0 && m.scaredBy < all) LivePop(px[m.scaredBy], 480f, "OUSTE !", UiKit.Ochre); }
                if (LiveNew(2, m.punished)) { Sfx.Play("mini_bois_regle", 1f); Sfx.Play("mini_bois_coin", 0.8f, 1f, 0.12f); Sfx.Play("mini_bois_rembobine", 0.7f, 1f, 0.6f); LiveShake(18f); if (m.victim != mine && m.victim >= 0 && m.victim < all) LivePop(px[m.victim], 480f, "AU COIN !", BoHot); }
                if (m.rolling != rolled) { rolled = m.rolling; if (!first) Sfx.Play(rolled ? "mini_bois_rec" : "mini_bois_stop", 0.35f); }
                bool play = _liveT >= 0f, films = m.holder == mine, upright = poses[mine] == F.LiveBois.Sits || poses[mine] == F.LiveBois.Dizzy; first = false;

                // ---- mes gestes : le viseur suit ma souris tout de suite, l'hôte le rattrape ; un clic, un clic droit
                if (films && play) { float dx = _fairMx - fx, dy = _fairMy - fy, d = Mathf.Sqrt(dx * dx + dy * dy), k = d < 0.01f ? 0f : Mathf.Min(1f, F.LiveBois.FrameSpeed * dt / d); fx = Mathf.Clamp(fx + dx * k, F.LiveBois.EdgeX, StageW - F.LiveBois.EdgeX); fy = Mathf.Clamp(fy + dy * k, 64f + BoFrameH * 0.5f, F.LiveBois.LowY); }
                else if (!films) { float k = 1f - Mathf.Exp(-16f * dt); fx = Mathf.Lerp(fx, Mathf.Lerp(o.fx, m.fx, _lvK), k); fy = Mathf.Lerp(fy, Mathf.Lerp(o.fy, m.fy, _lvK), k); }
                if (play && _fairClick) _liveAct = F.LiveBois.Turn;
                if (play && _liveRight && poses[mine] != F.LiveBois.Corner) { int to = -1; for (int s = 0; s < all; s++) if (s != mine && poses[s] != F.LiveBois.Corner && (to < 0 || Mathf.Abs(px[s] - _fairMx) < Mathf.Abs(px[to] - _fairMx))) to = s; if (to >= 0) _liveAct = F.LiveBois.Shout + to; }

                // ---- le bois : elle, si je la vois ; la fumée, qui penche ; la lumière de la caméra ; chacun dans son sac
                bool glide = o.she && Mathf.Abs(o.sx - m.sx) + Mathf.Abs(o.sy - m.sy) < 320f; float sx = glide ? Mathf.Lerp(o.sx, m.sx, _lvK) : m.sx, sy = glide ? Mathf.Lerp(o.sy, m.sy, _lvK) : m.sy; bool startled = m.pose == F.LiveBois.Flee && now - scaredAt < 0.4f, sees = films && upright;
                BoWalk(day, now, m.she && m.bare, sx, sy, m.pose, m.dir, m.su, startled); BoBurn(day, now); bend = Mathf.Lerp(bend, m.smoke, 1f - Mathf.Exp(-4f * dt)); int puff = Mathf.FloorToInt(now * 2.2f) % 2;
                for (int i = 0; i < 2; i++) if (smoke[i] != null) { CuShow(smoke[i], i == puff); LiveTurn(smoke[i], 24f * bend + 1.1f * Mathf.Sin(now * 1.3f)); smoke[i].transform.localScale = new Vector3(1f, 1f + 0.03f * Mathf.Sin(now * 2.1f), 1f); }
                bool shines = m.holder >= 0 && m.holder < all && poses[m.holder] != F.LiveBois.Turned; CuShow(lamp, shines); if (shines && lamp != null) { LivePut(lamp, fx, fy); lamp.transform.localScale = Vector3.one * (1f + 0.02f * Mathf.Sin(now * 13f)); }
                for (int s = 0; s < all; s++) BoSit(day.bag[s], now, s, px[s], BoY, poses[s], now - posed[s], now - hatted[s]);

                // ---- la caméra : près de celui qui la tient, ou en l'air
                if (cam != null)
                {
                    int from = Mathf.Clamp(m.from, 0, all - 1);
                    if (m.holder >= 0 && m.holder < all) { float d = BoSide(px[m.holder]), z = 0.62f * (0.8f + 0.2f * SeBounce((now - held) / 0.2f)); LivePut(cam, px[m.holder] + 104f * d, BoY + 62f); LiveTurn(cam, (-28.6f + 0.0115f * (fy - 700f)) * d); cam.transform.localScale = new Vector3(z * d, z, 1f); }
                    else if (m.to >= 0 && m.to < all) { float a = px[from] + 104f * BoSide(px[from]), b = px[m.to] + 104f * BoSide(px[m.to]), u = Mathf.Clamp01(o.holder < 0 && o.to == m.to ? Mathf.Lerp(o.fly, m.fly, _lvK) : m.fly), h = Mathf.Sin(u * Mathf.PI); LivePut(cam, Mathf.Lerp(a, b, u), BoY + 62f - 250f * h); LiveTurn(cam, u * 516f * (b > a ? 1f : -1f)); cam.transform.localScale = Vector3.one * (0.7f + 0.15f * h); }
                }

                // ---- mon viseur
                if (finder.gameObject.activeSelf != sees) finder.gameObject.SetActive(sees); if (!sees || m.she) lostAt = 9e9f; else if (lostAt > 1e9f) lostAt = now; bool nowhere = now - lostAt > 0.6f;   // plus longtemps qu'il ne lui en faut pour passer dans mon dos
                bool away = play && sees && m.she && Mathf.Abs(sx - fx) > BoFrameW * 0.5f; CuShow(side, away); if (away && side != null) { float d = sx < fx ? -1f : 1f; LivePut(side, fx + d * (392f + 14f * Mathf.Sin(now * 9f)), fy); LiveTurn(side, -90f * d); }
                if (sees)
                {
                    LivePut(finder, fx, fy); LivePut(green.root, BoFrameW * 0.5f - fx, BoFrameH * 0.5f - fy); BoWalk(green, now, m.she, sx, sy, m.pose, m.dir, m.su, startled); BoBurn(green, now); for (int s = 0; s < all; s++) BoSit(green.bag[s], now, s, px[s], BoY, poses[s], now - posed[s], now - hatted[s], 1f, 1);
                    BoSnow(hiss, now, 0.5f, 1f); LivePut(sweep, BoFrameW * 0.5f, Mathf.Repeat(now * 90f, BoFrameH + 60f) - 32f); if (rec.gameObject.activeSelf != m.rolling) rec.gameObject.SetActive(m.rolling); if (dot != null) dot.color = blink ? hot : dark;
                }

                // ---- par-dessus : le cri, le « crac », mes doigts… enfin, les siens
                F.BoisCallV call = null; foreach (F.BoisCallV c in m.calls) { if (c.to != mine || c.seat == mine) continue; if (!heard.ContainsKey(c.serial)) { heard[c.serial] = now; Sfx.Play("mini_bois_derriere", 0.9f); } if (now - heard[c.serial] < 2.2f) call = c; }
                if (cry.gameObject.activeSelf != (call != null)) cry.gameObject.SetActive(call != null); if (call != null) { float t = now - heard[call.serial]; SeSwap(crier, "lien_rond_" + hero[Mathf.Clamp(call.seat, 0, all - 1)]); LivePut(cry, Mathf.Clamp(px[mine], 250f, 1670f) + 5f * Mathf.Sin(now * 34f), BoY - 134f); cry.localScale = Vector3.one * 1.12f * SeBounce(t / 0.2f); cryVeil.alpha = Mathf.Clamp01((2.2f - t) / 0.3f); }
                float ct = now - crackAt; bool loud = ct < 0.95f; if (crack.gameObject.activeSelf != loud) crack.gameObject.SetActive(loud); if (loud) { LivePut(crack, crackX, 356f); crack.localScale = Vector3.one * SeBounce(ct / 0.16f); crackVeil.alpha = Mathf.Clamp01((0.95f - ct) / 0.25f); }
                bool grabs = m.claws > 0f && upright; for (int i = 0; i < 2; i++) { CuShow(claw[i], grabs); if (!grabs || claw[i] == null) continue; float u = EtSmooth(m.claws), w = 14f * Mathf.Sin(now * 17f) * u, x = -215f + 380f * u + (i == 0 ? w : -w); LivePut(claw[i], i == 0 ? x : StageW - x, i == 0 ? 550f : 530f); }
                if (grabs && scratched != m.crack) { scratched = m.crack; Sfx.Play("mini_bois_doigts", 0.9f); }

                // ---- je me suis retourné : tout l'écran avec moi. Elle a eu plus peur que moi, ou il n'y avait qu'un champignon
                float td = now - turnAt; bool look = td < 1.6f; if (behind.gameObject.activeSelf != look) behind.gameObject.SetActive(look);
                if (look)
                {
                    float u = td < 0.2f ? EtSmooth(td / 0.2f) : 1f - EtSmooth((td - 1.4f) / 0.2f), g = Mathf.Clamp01((td - 0.55f) / 0.75f); if (poses[mine] == F.LiveBois.Turned) saw = m.there; LivePut(behind, StageW * (1f - u), 0f); CuShow(found, saw); CuShow(fungus, !saw);
                    if (saw && found != null) { SeSwap(found, BoLady[0][g > 0.02f ? Mathf.FloorToInt(now / 0.1f) % 2 : 3]); LivePut(found, 960f + 420f * g * g, Mathf.Lerp(600f, 530f, g)); LiveTurn(found, g > 0.02f ? 6.9f : 2.9f * Mathf.Sin(now * 44f)); found.transform.localScale = Vector3.one * Mathf.Lerp(0.98f, 0.3f, EtSmooth(g)); }
                    if (!saw && fungus != null) { LiveTurn(fungus, 2.3f * Mathf.Sin(now * 3f)); fungus.transform.localScale = Vector3.one * (0.92f + 0.06f * SeBounce(td / 0.3f)); }
                    if (cloth != null) cloth.color = saw ? UiKit.Ochre : BoHot; shout.color = saw ? UiKit.Ink : UiKit.Cream; LiveText(shout, saw ? "BOUH !" : "PERSONNE"); LiveText(told, saw ? "C'est elle qui a eu peur." : "Juste un champignon. La tête te tourne."); ribbon.localScale = Vector3.one * (0.7f + 0.3f * SeBounce((td - 0.2f) / 0.16f));
                }

                // ---- je suis au coin, le nez contre l'écorce : la punition se copie toute seule
                float gone = now - freeAt; bool corner = poses[mine] == F.LiveBois.Corner, facing = corner || gone < 0.25f; if (bark.gameObject.activeSelf != facing) bark.gameObject.SetActive(facing);
                if (facing)
                {
                    LivePut(bark, 0f, -StageH * (1f - EtSmooth((now - barkAt) / 0.3f)) - (corner ? 0f : StageH * EtSmooth(gone / 0.25f))); int letters = corner ? Mathf.FloorToInt((1f - m.lefts[mine]) * 3f * line.Length + 0.001f) : 3 * line.Length;
                    for (int i = 0; i < 3; i++) chalk[i].maxVisibleCharacters = Mathf.Clamp(letters - i * line.Length, 0, line.Length); if (cap != null) LiveTurn(cap, 1.7f * Mathf.Sin(now * 5f)); if (corner && letters / 4 != wrote) { wrote = letters / 4; if (now - barkAt > 0.3f) Sfx.Play("mini_bois_craie", 0.45f, 0.9f + 0.2f * Mathf.Abs(Mathf.Sin(letters))); }
                }

                // ---- autour
                if (m.rolling) spin += 149f * dt; for (int i = 0; i < 2; i++) if (reel[i] != null) LiveTurn(reel[i], i == 0 ? spin : -spin); tape.rectTransform.localScale = new Vector3(Mathf.Clamp01(m.film / Mathf.Max(1f, m.goal)), 1f, 1f); tape.color = m.rolling ? UiKit.Hex(0xff6a48) : UiKit.Ochre;
                if (light != null) light.color = !m.rolling ? cold : blink ? hot : dark; count.color = m.rolling ? UiKit.Cream : UiKit.Hex(0xb9bfd8); int secs = Mathf.FloorToInt(m.film); if (secs != seen || count.text.Length == 0) { seen = secs; count.text = secs + " s sur " + Mathf.RoundToInt(m.goal); }
                string Name(int s) => s >= 0 && s < all ? seats[s].name : "";
                if (!play || corner || look) Hint(now, null, UiKit.Cream);
                else if (call != null && poses[mine] == F.LiveBois.Sits) Hint(now, "Elle est derrière toi : clique !", BoPink);
                else if (films && m.behind >= 0) Hint(now, "Crie « " + Name(m.behind) + " » : elle est dans son dos !", BoGold);
                else if (films && nowhere) Hint(now, "Elle n'est nulle part ? Elle est derrière toi : clique !", BoPink);
                else if (films) Hint(now, m.rolling ? "Garde-la dans le cadre." : "Suis-la avec ta souris !", UiKit.Cream);
                else if (poses[mine] == F.LiveBois.Dizzy) Hint(now, "Tu as le tournis : tu ne peux plus te retourner.", BoPink);
                else if (m.holder < 0) Hint(now, m.to == mine ? "Attrape ! C'est à toi de filmer." : "La caméra passe au joueur suivant.", UiKit.Cream);
                else Hint(now, Name(m.holder) + " filme. On crie ton nom ? Clique !", UiKit.Cream);
            });

            // t : depuis la fin. D'abord la chute, dans le viseur vert ; puis la caméra, couchée, filme ce qui se passe au coin
            void Ending(float now, float t)
            {
                bool falls = t < 0.45f; if (green.root.gameObject.activeSelf != falls) green.root.gameObject.SetActive(falls); if (day.root.gameObject.activeSelf) day.root.gameObject.SetActive(false); if (end.gameObject.activeSelf == falls) { end.gameObject.SetActive(!falls); after.gameObject.SetActive(!falls); }
                if (falls) { float u = t / 0.45f, z = 1f + 0.9f * t, a = 1.1f * u * u; CuShow(green.lady, false); for (int s = 0; s < all; s++) BoSit(green.bag[s], now, s, px[s], BoY, poses[s], 9f, 9f, 1f, 1); green.root.localScale = Vector3.one * z; LiveTurn(green.root, a * Mathf.Rad2Deg); LivePut(green.root, 960f - z * (960f * Mathf.Cos(a) - 540f * Mathf.Sin(a)), 540f - z * (960f * Mathf.Sin(a) + 540f * Mathf.Cos(a))); return; }
                float w = t - 0.45f; int level = _lv.level; LiveTurn(end, -4f + 1.15f * Mathf.Exp(-6f * w) * Mathf.Sin(w * 40f)); end.localScale = Vector3.one * 1.3f; float[] x4; float dance = 0f, y0 = 676f;
                if (level == 2) { x4 = BoWon; if (star != null) { SeSwap(star, BoLady[0][5]); LivePut(star, 960f + 3f * Mathf.Sin(now * 23f), 566f); LiveTurn(star, 0.7f * Mathf.Sin(now * 7f)); star.transform.localScale = Vector3.one * 0.6f; } dance = 14f; }
                else if (level == 1) { x4 = BoHalf; float u = EtSmooth((w - 0.35f) / 1.1f); if (star != null) { SeSwap(star, BoLady[0][u > 0f && u < 1f ? Mathf.FloorToInt(now / 0.12f) % 2 : 3]); LivePut(star, Mathf.Lerp(1130f, 1900f, u), 560f); LiveTurn(star, u > 0f ? 5.7f : 2.3f * Mathf.Sin(now * 40f)); star.transform.localScale = Vector3.one * 0.6f; } }
                else { x4 = BoLost; if (star != null) { SeSwap(star, BoLady[0][4]); LivePut(star, 500f, 560f); LiveTurn(star, 1.1f * Mathf.Sin(now * 6f)); star.transform.localScale = Vector3.one * 0.64f; } }
                for (int s = 0; s < all; s++) { int i = all < 4 && s == 2 ? 3 : s % 4; bool out_ = level == 0; BoSit(last[s], now, s, x4[i], out_ ? i == 0 || i == 3 ? 662f : 640f : y0 - dance * Mathf.Abs(Mathf.Sin(now * 5f + s)), out_ ? F.LiveBois.Corner : F.LiveBois.Sits, 9f, out_ ? w - 0.05f - 0.1f * s : 9f, out_ ? 0.7f : 0.8f); }
                bool lit = level == 1 || Mathf.FloorToInt(now * 2.4f) % 2 == 0; CuShow(red, lit); if (red != null) red.color = level == 1 ? cold : hot; LiveText(mark, level == 1 ? "FIN DE BANDE" : "REC"); BoSnow(noise, now, 0.8f, 0.8f); LiveShow(noise, Mathf.Max(1f - Mathf.Clamp01((w - 0.2f) / 0.22f), level == 1 ? 0.75f * Mathf.Clamp01((w - 1.3f) / 0.6f) : 0f));
            }
        }

        // où se tient chacun à la fin : devant elle, à côté de la porte qu'elle prend, ou le nez au mur
        private static readonly float[] BoWon = { 600f, 752f, 1168f, 1320f }, BoHalf = { 590f, 740f, 890f, 1290f }, BoLost = { 752f, 888f, 1032f, 1168f };
    }
}
