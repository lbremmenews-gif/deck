using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// Le mini-jeu du lot 16 : MAnon, une parodie des complotistes et de leur prophète d'une seule lettre. « Jacques a dit », mais c'est M : un meeting, la nuit, une enseigne
    /// géante qui tourne et s'arrête d'un coup sur un M ou sur un W, un ordre idiot, tout le troupeau qui obéit à tout, et la table dans ses costumes de laine. Le premier mot
    /// de la phrase est l'enseigne : [M] « A DIT : BÊLEZ ! ». Tout le gros du dessin tient en une scène (MnSet), que la consigne et la partie font bouger (MnSpin, MnFlock,
    /// MnAct). À la fin (MnStorm), la caméra monte vers le ciel, il tombe une goutte, l'enseigne s'emballe et s'arrête sur W : le troupeau retourne ses casquettes.
    /// Règles : LiveManon. Les images : Docs/maquette-vfx/minijeux16.js.
    /// </summary>
    public sealed partial class CombatScreen
    {
        // ================================================================== MANON

        // l'enseigne : le milieu de sa lettre (elle tourne autour) et sa taille ; les pieds des héros et leur taille ; le bélier ; de combien la caméra monte à la fin
        private const float MnSignX = 960f, MnSignY = 200f, MnSign = 1.25f, MnFeet = 984f, MnBig = 0.86f, MnRamX = 1716f, MnTilt = 150f;
        // la corde : là où elle pend, sa poulie, sa poignée, jusqu'où ma souris l'attrape, et de combien elle descend
        private const float MnRopeX = 1556f, MnPulley = 112f, MnHandle = 550f, MnReach = 95f, MnTug = 46f;
        // la toile de l'écran géant
        private const float MnWallX = 560f, MnWallY = 274f, MnWallW = 800f, MnWallH = 296f;
        private const int MnGoal = 7;   // l'ampoule qu'il faut allumer : LiveManon.Win
        private static readonly Color MnBlue = UiKit.Hex(0x2c57a6), MnGreen = UiKit.Hex(0x5f9a58), MnRed = UiKit.Hex(0xc2412b), MnPaper = UiKit.Hex(0xf0e0b8), MnGold = UiKit.Hex(0xffe39a), MnBlood = UiKit.Hex(0x9e2a1e);

        /// <summary>Les ordres (LiveManon.Bele, Patte…), et le bruit que fait celui qui obéit.</summary>
        private static readonly string[] MnSays = { "BÊLEZ !", "LEVEZ LA PATTE !", "REGARDEZ LE CIEL !", "FERMEZ LES YEUX !", "RÉVEILLEZ-VOUS !", "MONTREZ LE TRAÎTRE !", "SUIVEZ LE LAPIN !", "ACHETEZ LA CASQUETTE !", "TOURNEZ EN ROND !", "SAUTEZ !" };
        private static readonly string[] MnNoise = { "bele", "patte", "ciel", "yeux", "reveil", "traitre", "lapin", "caisse", "siffle", "lapin" };
        private static readonly string[] MnTrue = { "C'était prévu.", "Tout se tient.", "Rien n'arrive par hasard.", "M avait raison." };
        private static readonly string[] MnFalse = { "M n'a jamais dit ça.", "Le troupeau, lui, a obéi.", "Bien imité.", "La tondeuse passe." };

        private static string Mn(string piece) => "mini_manon_" + piece;
        private static float MnBulbX(int i) => i < 5 ? 548f + 50f * i : 1172f + 50f * (i - 5);
        private static float MnHeroX(int seat, int all) => all <= 3 ? 480f + 420f * seat : 390f + 340f * seat;
        /// <summary>Le traître, c'est toujours le voisin : à deux, ils se montrent l'un l'autre (1 : il est à ma droite).</summary>
        private static int MnPair(int seat, int all) => seat % 2 == 0 && seat + 1 < all ? 1 : -1;
        private static void MnSee(Component c, bool on) { if (c != null && c.gameObject.activeSelf != on) c.gameObject.SetActive(on); }
        private static void MnWrite(TextMeshProUGUI t, string s) { if (t != null && t.text != s) t.text = s; }

        private sealed class MnSheep { public RectTransform root, body; public Image coat, cap, more; public Vector2 at; public float size, phase, wait, changedAt = -9f, flip, capAt = -1f; public int pose = -1, rank, side; public bool black, shorn, bare; }

        /// <summary>Un héros dans son costume. body : tout ce qui saute et penche ; flip : ses casquettes retournées, de 0 à 1 ; more : celles qu'il a achetées en plus.</summary>
        private sealed class MnHero
        {
            public string name; public RectTransform root, body, neck, cry, mark, baa; public Image suit, cap, clip; public readonly Image[] arm = new Image[2], tuft = new Image[3], more = new Image[3]; public readonly float[] turn = { -14f, -14f }, reach = { 1f, 1f };
            public LiveStroke disc, sign; public Vector2 at; public float phase, flip, hopAt = -9f, baaAt = -9f, cryAt = -9f, hurtAt = -9f, markAt = -9f, capAt = -1f, actAt = -9f; public int wool, bare = -1, heard, did; public bool acts;
        }

        /// <summary>L'écran géant : la mire quand il ne dit rien, l'ordre et la laine que la tondeuse raccourcit (c'est le temps), puis ce qu'en pense M.</summary>
        private sealed class MnBoard { public RectTransform root, order, told, wool; public Image cloth, clip; public RawImage rest; public TextMeshProUGUI says, big, title, note; public float part = 1f; }

        private sealed class MnField
        {
            public RectTransform stage, sign, ram, over; public Vector2 home; public Image halo, veil, ramPic, rabbit, clip, axis, rope, glow; public readonly Image[] frame = new Image[2], lamp = new Image[5], bulb = new Image[F.LiveManon.Orders], fluff = new Image[6]; public Image goal;
            public readonly int[] bulbKind = new int[F.LiveManon.Orders]; public readonly float[] bulbAt = new float[F.LiveManon.Orders], fluffAt = new float[6]; public readonly Vector2[] fluffFrom = new Vector2[6]; public int fluffs; public RectTransform[] cloud; public Image storm, drop;
            public List<MnSheep> flock = new List<MnSheep>(); public MnHero[] hero; public MnBoard board = new MnBoard(); public float skyIn, sweepAt = -9f; public int sweepTo;
            // l'enseigne. letter : celle qu'on lit (0 : elle tourne) ; before : celle qu'on lisait avant ; goes : celle où elle va
            public int letter, before, goes, half; public float turn, from, to, turnAt, turnFor, landedAt = -9f, tug;
        }

        // ------------------------------------------------------------------ on monte le meeting

        private MnSheep MnLamb(RectTransform parent, float x, float y, float size, int n, bool black)
        {
            var b = new MnSheep { size = size, at = new Vector2(x, y + 150f * size), phase = n * 1.9f, wait = 0.16f + 0.05f * (n * 5 % 9), black = black, rank = black ? 99 : (n * 5 + 3) % 12, side = n % 2 };   // at : sous ses sabots
            b.root = CuPoint(black ? "Mouton noir" : "Mouton", parent, b.at.x, b.at.y); b.root.localScale = Vector3.one * size; b.body = CuPoint("Corps", b.root); b.coat = ToyPiece(b.body, Mn((black ? "noir_" : "mouton_") + "0"), -120f, -300f, 240, 300, 0.5f, 1f);
            if (!black) { b.cap = ToyPiece(b.body, Mn(n % 3 == 1 ? "casquette_1" : "casquette_0"), -65.6f, -312.2f, 131.2f, 98.4f); if (b.cap != null) LivePut(b.cap, 0f, -263f); }
            return b;
        }

        private MnHero MnActor(RectTransform stage, string name, float x, int seat)
        {
            var h = new MnHero { name = name, at = new Vector2(x, MnFeet), phase = seat * 1.3f }; h.root = CuPoint("Héros", stage, x, MnFeet); h.root.localScale = Vector3.one * MnBig; h.body = CuPoint("Corps", h.root);
            // depuis ses pieds : le trou de la cagoule est 212 plus haut, les épaules 134 plus haut
            h.suit = ToyPiece(h.body, Mn("costume_0"), -130f, -320f, 260, 320, 0.5f, 1f); h.neck = CuPoint("Tête", h.body, 0f, -212f); ToyPiece(h.neck, Mn("tete_" + name), -83f, -83f, 166, 166); h.cap = ToyPiece(h.body, Mn("casquette_0"), -73.5f, -361f, 147, 110);
            for (int i = 0; h.cap != null && i < 3; i++) { h.more[i] = ToyPiece(h.cap.transform, Mn(i % 2 == 0 ? "casquette_1" : "casquette_0"), 0f, 0f, 147, 110); CuShow(h.more[i], false); }
            for (int k = 0; k < 2; k++) h.arm[k] = ToyPiece(h.body, Mn("manche_0"), (k == 0 ? -64f : 64f) - 42f, -160f, 84, 190, 0.5f, 26f / 190f);
            return h;
        }

        /// <summary>Ce qui passe devant un héros : ses touffes qui volent, la tondeuse, sa voix, et la pastille qui dit s'il a bien fait.</summary>
        private void MnFront(MnField g, MnHero h)
        {
            for (int i = 0; i < 3; i++) { h.tuft[i] = ToyPiece(g.over, Mn("touffe"), 0, 0, 110, 90); CuShow(h.tuft[i], false); }
            h.clip = ToyPiece(g.over, Mn("tondeuse"), 0, 0, 100, 176, 0.5f, 0.1f); CuShow(h.clip, false); float side = h.at.x > 1290f ? -98f : 98f;   // à droite de la tête, sauf le dernier : la corde est tout près
            h.cry = CuPoint("Cri", g.over, h.at.x + side, 654f); Image burst = ToyPiece(h.cry, Mn("eclat"), -118f, -95f, 236, 190); if (burst != null) burst.color = MnRed; LiveFit(FairTxt(h.cry, "W !", -70f, -46f, 140, 92, 62, UiKit.Cream), 20f, true); h.cry.gameObject.SetActive(false);
            h.baa = CuPoint("Bêlement", g.over, h.at.x - side, 650f); ToyPiece(h.baa, Mn("eclat"), -104f, -84f, 208, 168); LiveFit(FairTxt(h.baa, "BÊÊÊ !", -60f, -28f, 120, 56, 30, UiKit.Ink), 14f, true); h.baa.gameObject.SetActive(false);
            h.mark = CuPoint("Verdict", g.over, h.at.x + 78f, 896f); LiveInk(h.mark, "Bord", 54f, UiKit.Ink, 0f, 0f).Clear().Dot(0f, 0f, true).Done(); h.disc = LiveInk(h.mark, "Pastille", 43f, MnGreen, 0f, 0f); h.disc.Clear().Dot(0f, 0f, true).Done(); h.sign = LiveInk(h.mark, "Signe", 8f, UiKit.Cream, 0f, 0f); h.mark.gameObject.SetActive(false);
        }

        /// <summary>Tout le meeting, du ciel vers le devant. Le décor entre dans la scène : à la fin elle descend tout entière, et le haut du ciel est son reflet.</summary>
        private MnField MnSet(RectTransform world, IReadOnlyList<string> hero)
        {
            RectTransform stage = CuStage(world); var g = new MnField { stage = stage, home = stage.anchoredPosition, hero = new MnHero[hero.Count] };
            Transform back = world.Find("Décor mini_manon"); if (back != null) back.SetParent(stage, false); const float more = MnTilt + 40f; RawImage above = LiveDecor(stage, "mini_manon", StageW, more, LiveNight); PlaceTL(above.rectTransform, 0f, -more, StageW, more); above.uvRect = new Rect(0f, 1f, 1f, -more / StageH);
            g.veil = FairBox(stage, -60f, -more, StageW + 120f, StageH + more, UiKit.Hex(0x0b1030), "Nuit"); LiveShow(g.veil, 0f);

            // ce qui pend au-dessus de la scène, comme la lune : des nuages qui n'en sont pas
            float[] cloudX = { 330f, 640f, 1372f, 1690f }; g.cloud = cloudX.Select((x, i) => { RectTransform c = CuPoint("Nuage", stage, x, -200f); for (int k = 0; k < 2; k++) FairBox(c, (k == 0 ? -46f : 44f) - 1.5f, -330f, 3, 300, new Color(0.93f, 0.9f, 0.8f, 0.5f), "Ficelle"); ToyPiece(c, Mn("nuage"), -96f, -63f, 192, 126); return c; }).ToArray();

            // le cadre, ses ampoules, la toile ; la corde, qui passe derrière l'enseigne ; et l'enseigne, qui tourne autour de son œil
            g.halo = ToyPiece(stage, Mn("halo"), MnSignX - 380f, MnSignY - 380f, 760, 760); if (g.halo != null) { g.halo.color = UiKit.Ochre; LiveShow(g.halo, 0.3f); }
            for (int i = 0; i < 2; i++) g.frame[i] = ToyPiece(stage, Mn("cadre_" + i), 504f, 220f, 912, 404);
            for (int i = 0; i < g.bulb.Length; i++) { g.bulb[i] = ToyPiece(stage, Mn("ampoule_0"), MnBulbX(i) - 32f, 155.5f, 64, 81); if (g.bulb[i] != null) LiveTurn(g.bulb[i], 180f); g.bulbAt[i] = -9f; }
            g.goal = ToyPiece(stage, "etat_mouton", MnBulbX(MnGoal - 1) - 29f, 96f, 58, 58); MnScreen(g, LiveMask(stage, "Toile", MnWallX, MnWallY, MnWallW, MnWallH));
            g.glow = ToyPiece(stage, Mn("halo"), MnRopeX - 150f, MnHandle - 150f, 300, 300); if (g.glow != null) { g.glow.color = UiKit.Ochre; LiveShow(g.glow, 0f); }
            g.rope = ToyPiece(LiveMask(stage, "Corde", MnRopeX - 90f, MnPulley, 180, 600), Mn("corde"), 30f, 60f - MnPulley, 120, 540, 0.5f, 0f); ToyPiece(stage, Mn("poulie"), 1532f - 34.5f, MnPulley - 34.5f, 69, 69);
            g.sign = CuPoint("Enseigne", stage, MnSignX, MnSignY); g.sign.localScale = Vector3.one * MnSign; for (int i = 0; i < 5; i++) { g.lamp[i] = ToyPiece(g.sign, Mn("enseigne_" + i), -166f, -124f, 340, 270, 166f / 340f, 124f / 270f); CuShow(g.lamp[i], i == 0); } g.axis = ToyPiece(stage, Mn("axe"), MnSignX - 32f, MnSignY - 32f, 64, 64);

            g.ram = CuPoint("Bélier", stage, MnRamX, 676f); g.ram.localScale = Vector3.one * 0.84f; g.ramPic = ToyPiece(g.ram, Mn("belier_0"), -200f, -453.6f, 400, 470, 0.5f, 0.965f);

            // le troupeau : douze blancs et un noir, au bout du dernier rang ; devant, ils regardent entre les héros
            for (int i = 0; i < 9; i++) g.flock.Add(MnLamb(stage, 92f + 172f * i, 694f + 8f * (i % 2), 0.64f, i == 0 ? 0 : i - 1, i == 0)); float[] near = hero.Count <= 3 ? new[] { 120f, 306f, 690f, 1110f } : new[] { 205f, 560f, 900f, 1240f }; for (int i = 0; i < 4; i++) g.flock.Add(MnLamb(stage, near[i], 764f, 0.78f, 8 + i, false));
            foreach (MnSheep b in g.flock) if (b.cap != null) { b.more = ToyPiece(b.cap.transform, Mn(b.side == 0 ? "casquette_1" : "casquette_0"), 0f, 0f, 131.2f, 98.4f); CuShow(b.more, false); }
            ToyPiece(stage, Mn("barriere"), -20f, 782f, 1560, 126); for (int s = 0; s < hero.Count; s++) g.hero[s] = MnActor(stage, hero[s], MnHeroX(s, hero.Count), s);
            g.rabbit = ToyPiece(stage, Mn("lapin_0"), 0, 0, 186, 154); CuShow(g.rabbit, false); g.clip = ToyPiece(stage, Mn("tondeuse"), 0, 0, 112, 198, 0.5f, 0.1f); CuShow(g.clip, false);
            for (int i = 0; i < g.fluff.Length; i++) { g.fluff[i] = ToyPiece(stage, Mn("touffe"), 0, 0, 78, 64); CuShow(g.fluff[i], false); g.fluffAt[i] = -9f; }
            g.over = CuPoint("Devant", stage); foreach (MnHero h in g.hero) MnFront(g, h);
            return g;
        }

        /// <summary>Ce que l'écran géant sait montrer. Repère : le coin haut gauche de la toile. L'enseigne en couvre le haut : l'ordre commence dessous.</summary>
        private void MnScreen(MnField g, RectTransform wall)
        {
            MnBoard b = g.board; b.root = wall; b.cloth = FairBox(wall, 0f, 0f, MnWallW, MnWallH, MnPaper, "Toile"); b.order = CuPoint("Ordre", wall, MnWallW * 0.5f, MnWallH * 0.5f); b.told = CuPoint("Verdict", wall, MnWallW * 0.5f, MnWallH * 0.5f); const float up = -MnWallH * 0.5f;
            b.says = LiveFit(FairTxt(b.order, "A DIT :", -340f, up + 72f, 680, 46, 38, UiKit.Ink), 18f, true); b.big = LiveFit(FairTxt(b.order, "", -346f, up + 116f, 692, 110, 88, UiKit.Ink), 30f, true);
            b.wool = LiveMask(b.order, "Laine", -380f, up + 236f, 760f, 48f); ToyPiece(b.wool, Mn("ruban"), 0f, 1f, 800, 46); b.clip = ToyPiece(b.order, Mn("tondeuse"), 0, 0, 58, 102, 0.5f, 0.1f); if (b.clip != null) LiveTurn(b.clip, -86f);
            b.title = LiveFit(FairTxt(b.told, "", -374f, up + 84f, 748, 108, 82, MnBlue), 30f, true); b.note = LiveFit(FairTxt(b.told, "", -360f, up + 194f, 720, 60, 38, UiKit.Ink, false), 18f, true); b.note.fontStyle = FontStyles.Italic;
            b.rest = LiveDecor(wall, "mini_manon_mire", MnWallW, MnWallH, MnPaper); MnSee(b.order, false); MnSee(b.told, false);
        }

        /// <summary>L'ordre à l'écran : sa couleur suit la lettre (1 : M, clair et doré ; 2 : W, rouge ; 0 : on ne sait pas encore), et la tondeuse mange la laine. pop : depuis que la lettre est là.</summary>
        private static void MnShout(MnBoard b, int letter, float part, float pop, float shiver)
        {
            b.cloth.color = letter == 2 ? MnBlood : letter == 1 ? MnGold : MnPaper; b.says.color = b.big.color = letter == 2 ? UiKit.Cream : UiKit.Ink; b.big.transform.localScale = Vector3.one * (1f + 0.13f * Mathf.Sin(Mathf.Clamp01(pop / 0.24f) * Mathf.PI));
            float wide = 760f * Mathf.Clamp01(part); b.wool.sizeDelta = new Vector2(Mathf.Max(1f, wide), 48f); LivePut(b.wool, -380f + wide * 0.5f, 112f); if (b.clip != null) LivePut(b.clip, -386f + wide, 112f + shiver);
        }

        /// <summary>Un mot sur une bande de papier, avec la petite souris : ce que fait ma main. Rend ce qui l'écrit ; sans mot, elle s'en va.</summary>
        private System.Action<string, string, Color> MnTip(RectTransform parent, float x, float y)
        {
            RectTransform tip = CuPoint("Aide", parent, x, y); Image strip = FairBox(tip, -180f, -37f, 360, 74, UiKit.Ochre, "Papier"); UiKit.InkOutline(strip.gameObject, 4f); Image mouse = Img(tip, "souris_g", "Souris"); mouse.raycastTarget = false; PlaceTL(mouse.rectTransform, 0f, -26f, 49, 52);
            TextMeshProUGUI words = LiveFit(FairTxt(tip, "", 0f, -35f, 440, 70, 42, UiKit.Ink), 18f, true); tip.gameObject.SetActive(false); string shown = ""; float at = -9f;
            return (icon, text, paper) =>
            {
                if (tip == null) return; MnSee(tip, text != ""); if (text == "") { shown = ""; return; }
                if (text != shown)
                {
                    shown = text; at = Now; SeSwap(mouse, "souris_" + icon); words.text = text; float w = Mathf.Min(440f, words.Measure(text).x + 6f), whole = w + 49f + 14f + 44f; strip.rectTransform.sizeDelta = new Vector2(whole, 74f); LivePut(mouse, -whole * 0.5f + 22f + 24.5f, 0f);
                    words.rectTransform.sizeDelta = new Vector2(w, 70f); LivePut(words, -whole * 0.5f + 22f + 63f + w * 0.5f, 0f); strip.color = paper; words.color = paper.g > 0.45f ? UiKit.Ink : UiKit.Cream;
                }
                tip.localScale = Vector3.one * SeBounce((Now - at) / 0.22f) * (1f + 0.025f * Mathf.Sin(Now * 9f));
            };
        }

        // ------------------------------------------------------------------ l'enseigne, le troupeau et les héros bougent

        /// <summary>L'enseigne. letter : là où elle doit être (1 : M, 2 : W tête en bas, 0 : elle tourne, à cette vitesse). Elle y va d'un coup, et toute sa tôle vibre. creaks : elle grince, elle va se retourner, ou pas. Rend vrai à l'instant où elle s'arrête.</summary>
        private bool MnSpin(MnField g, float now, float dt, int letter, float speed, bool creaks, bool quiet = false)
        {
            bool lands = false;
            if (letter == 0) { if (g.goes != 0) { g.goes = g.before = g.letter = 0; } g.turn = Mathf.Repeat(g.turn + speed * dt, 360f); int half = Mathf.FloorToInt((g.turn + 90f) / 180f); if (half != g.half && !quiet) Sfx.Play("mini_manon_tic", 0.4f, half % 2 == 0 ? 1f : 0.9f); g.half = half; }
            else
            {
                if (g.goes != letter) { g.before = g.letter; g.letter = 0; g.goes = letter; g.from = g.turn; float d = Mathf.Repeat((letter == 2 ? 180f : 0f) - g.turn, 360f); g.to = g.turn + d; g.turnAt = now; g.turnFor = Mathf.Clamp(d / 1300f, 0.05f, 0.24f); if (g.before > 0) g.turnFor = 0.2f; }
                if (g.letter == 0) { float u = Mathf.Clamp01((now - g.turnAt) / g.turnFor); g.turn = Mathf.Lerp(g.from, g.to, u * u); if (u >= 1f) { g.turn = g.to % 360f; g.letter = letter; g.landedAt = now; lands = true; } }
            }
            float rest = now - g.landedAt, ring = g.letter > 0 ? 11f * Mathf.Exp(-7f * rest) * Mathf.Sin(36f * rest) + (creaks ? 6f * Mathf.Sin(now * 47f) : 0f) : 0f; LiveTurn(g.sign, g.turn + ring); g.sign.localScale = Vector3.one * MnSign * (1f + 0.07f * Mathf.Exp(-9f * rest));
            bool head = Mathf.Abs(Mathf.DeltaAngle(g.turn, 0f)) < 90f; int blink = Mathf.FloorToInt(now * (g.letter > 0 ? 3.2f : 12f)) % 2, look = creaks && Mathf.FloorToInt(now * 19f) % 3 == 0 ? 2 : (head ? 0 : 3) + blink; for (int i = 0; i < g.lamp.Length; i++) CuShow(g.lamp[i], i == look);   // tête en haut, ses ampoules dorées ; tête en bas, les rouges ; et quand elle grince, elles lâchent un instant
            if (g.halo != null) { Color c = head ? UiKit.Ochre : MnRed; g.halo.color = new Color(c.r, c.g, c.b, g.halo.color.a); LiveShow(g.halo, 0.32f + 0.06f * Mathf.Sin(now * 5f) + 0.4f * Mathf.Exp(-5f * rest)); }
            return lands;
        }

        private void MnGraze(MnSheep b, float now, int pose, float lean, float hop, bool left, float width = 1f)
        {
            if (b.pose != pose || b.bare != b.shorn) { b.pose = pose; b.bare = b.shorn; b.changedAt = now; SeSwap(b.coat, Mn((b.black ? "noir_" : b.shorn ? "tondu_" : "mouton_") + pose)); }
            float pop = 0.08f * Mathf.Sin(Mathf.Clamp01((now - b.changedAt) / 0.2f) * Mathf.PI), alive = pose == 5 ? 0f : 1f, breath = alive * 0.013f * Mathf.Sin(now * 2.3f + b.phase), wide = (1f - 0.6f * pop - 0.5f * breath) * width;   // figé, il ne respire même plus
            LivePut(b.root, b.at.x, b.at.y - hop); LiveTurn(b.body, lean + alive * 1.7f * Mathf.Sin(now * 1.5f + b.phase)); b.body.localScale = new Vector3(left ? -wide : wide, 1f + pop + breath, 1f); if (b.cap == null) return;
            CuShow(b.cap, pose != 3); LivePut(b.cap, pose == 6 ? -26f : 0f, -263f - (pose == 5 ? 6f : 0f) - 64f * Mathf.Sin(b.flip * Mathf.PI) + 4f * b.flip); LiveTurn(b.cap, 180f * EtSmooth(b.flip) + 3f * Mathf.Sin(b.phase * 3f));
            if (b.more != null) { bool bought = b.capAt >= 0f && now > b.capAt; CuShow(b.more, bought && pose != 3); if (bought) LivePut(b.more, 65.6f + 5f * Mathf.Sin(b.phase * 7f), 49.2f - 34f - MnFall(now - b.capAt)); }
        }

        /// <summary>Une casquette de plus tombe du ciel : à quelle hauteur elle est encore, t secondes après.</summary>
        private static float MnFall(float t) { float u = Mathf.Clamp01(t / 0.26f); return 620f * (1f - u * u) + (t > 0.26f ? 13f * Mathf.Sin(Mathf.Clamp01((t - 0.26f) / 0.14f) * Mathf.PI) : 0f); }

        /// <summary>Un ordre, comme on l'exécute : la pose, de combien on saute et on penche, et la largeur (on tourne sur soi, comme du papier). t : depuis combien de temps ; pair : le traître est à droite (1) ou à gauche ; far : où est le lapin, vu d'ici.</summary>
        private static int MnObey(int kind, float now, float t, float phase, int pair, float far, out float hop, out float lean, out float wide)
        {
            hop = lean = 0f; wide = 1f;
            switch (kind)
            {
                case F.LiveManon.Bele: hop = 14f * Mathf.Abs(Mathf.Sin(now * 5.4f + phase)); return 2;
                case F.LiveManon.Patte: lean = 4f * Mathf.Sin(now * 4.5f + phase * 0.4f); return 1;
                case F.LiveManon.Ciel: lean = 2f * Mathf.Sin(now * 1.6f + phase); return 3;
                case F.LiveManon.Yeux: lean = 6f * Mathf.Sin(now * 2.3f + phase); return 4;
                case F.LiveManon.Reveil: lean = 4f * Mathf.Sin(now * 37f + phase); hop = 14f * Mathf.Abs(Mathf.Sin(now * 13f + phase)); return 7;
                case F.LiveManon.Traitre: lean = 6f * pair; return pair > 0 ? 6 : 8;
                case F.LiveManon.Lapin: lean = 13f * Mathf.Clamp(far / 500f, -1f, 1f); hop = 10f * Mathf.Abs(Mathf.Sin(now * 9f + phase)) + 76f * Mathf.Clamp01(1f - Mathf.Abs(far) / 280f); return 0;   // une vague le suit
                case F.LiveManon.Casquette: hop = 9f * Mathf.Abs(Mathf.Sin(now * 8f + phase)); return 0;
                case F.LiveManon.Rond: wide = Mathf.Cos(t * 11f); hop = 7f * Mathf.Abs(Mathf.Sin(t * 11f)); return 2;
                default: hop = 118f * Mathf.Abs(Mathf.Sin(t * Mathf.PI / 0.56f)); return hop > 22f ? 7 : 0;
            }
        }

        /// <summary>Tout le troupeau. kind : l'ordre qu'il suit (-1 : aucun), depuis since secondes ; black : le mouton noir obéit aussi ; mood : 1 il adore, 2 il a peur, 3 il attend en sautillant.</summary>
        private void MnFlock(MnField g, float now, int kind, float since, bool black, int mood, float rabbit = -999f)
        {
            foreach (MnSheep b in g.flock)
            {
                int pose = 0; float hop = 0f, lean = 0f, wide = 1f; bool left = false;
                if (kind >= 0 && (b.black ? black : since > b.wait))
                {
                    pose = MnObey(kind, now, since - b.wait, b.phase, b.side == 1 ? -1 : 1, rabbit - b.at.x, out hop, out lean, out wide); if (pose == 8) { pose = 6; left = true; } else if (kind == F.LiveManon.Reveil) pose = 5; else if (kind == F.LiveManon.Rond) pose = 0;
                    if (kind == F.LiveManon.Saute) hop *= 0.8f; else if (kind == F.LiveManon.Casquette && b.capAt < 0f) b.capAt = now;
                }
                else if (mood == 1 && !b.black) { pose = 7; hop = 22f * Mathf.Abs(Mathf.Sin(now * Mathf.PI / 0.62f + 0.12f * b.rank)); }
                else if (mood == 2 && !b.black) pose = 5;
                else if (mood == 3 && !b.black) hop = 5f * Mathf.Abs(Mathf.Sin(now * 7f + b.phase));
                MnGraze(b, now, pose, lean, hop, left, wide);
            }
        }

        /// <summary>Le lapin blanc traverse le meeting, encore et encore. t : depuis que la lettre est là (moins de zéro : il n'est pas là). Rend où il est.</summary>
        private float MnRabbit(MnField g, float t)
        {
            float u = t < 0f ? 2f : Mathf.Repeat(t, 1.75f) / 1.35f; bool on = u < 1f; CuShow(g.rabbit, on); if (!on || g.rabbit == null) return -999f; float beat = Mathf.Abs(Mathf.Sin(u * 7f * Mathf.PI)), x = Mathf.Lerp(-130f, 2050f, u);
            SeSwap(g.rabbit, Mn(beat > 0.4f ? "lapin_1" : "lapin_0")); LivePut(g.rabbit, x, 906f - 92f * beat); return x;
        }

        /// <summary>Un héros. pose : comme les moutons, et 8 : il montre à gauche. width : il tourne sur lui-même.</summary>
        private void MnAct(MnHero h, float now, float dt, int pose, float lean, float jump = 0f, float width = 1f)
        {
            float ease = 1f - Mathf.Exp(-17f * dt), hurt = now - h.hurtAt, shaken = hurt >= 0f && hurt < 0.7f ? 7f * (1f - hurt / 0.7f) * Mathf.Sin(now * 55f) : 0f, up = Mathf.Clamp01((now - h.hopAt) / 0.24f), hop = jump + 30f * Mathf.Sin(up * Mathf.PI), alive = pose == 5 ? 0f : 1f;
            LivePut(h.body, shaken, -hop); LiveTurn(h.body, lean + alive * 1.2f * Mathf.Sin(now * 1.9f + h.phase)); float squash = 0.05f * Mathf.Sin(Mathf.Clamp01((now - h.hopAt - 0.2f) / 0.16f) * Mathf.PI) + alive * 0.008f * Mathf.Sin(now * 2.6f + h.phase); h.body.localScale = new Vector3((1f + squash) * width, 1f - squash, 1f);
            for (int k = 0; k < 2; k++)
            {
                // les bras : le long du corps, la patte levée, sur les yeux (en passant par dehors), qui montre, écartés pour bêler, ou en l'air
                if (h.arm[k] == null) continue; float to = -14f, reach = 1f; if (pose == 1 && k == 1) { to = -149f; reach = 1.14f; } else if (pose == 4) { to = -206f; reach = 0.72f; } else if (pose == 6 && k == 1 || pose == 8 && k == 0) to = -93f; else if (pose == 7) to = -146f; else if (pose == 2) to = -58f;
                h.turn[k] = Mathf.Lerp(h.turn[k], to, ease); h.reach[k] = Mathf.Lerp(h.reach[k], reach, ease); float side = k == 0 ? -1f : 1f, wave = pose == 1 && k == 1 || pose == 7 ? 7f * Mathf.Sin(now * 8f + k) : 0f; LiveTurn(h.arm[k], side * (h.turn[k] + wave)); h.arm[k].transform.localScale = new Vector3(side, h.reach[k], 1f);
            }
            if (h.bare != h.wool) { h.bare = h.wool; SeSwap(h.suit, Mn("costume_" + Mathf.Clamp(h.wool, 0, 3))); for (int k = 0; k < 2; k++) SeSwap(h.arm[k], Mn(h.wool >= F.LiveManon.WoolMax ? "manche_1" : "manche_0")); }
            bool sky = pose == 3; LivePut(h.neck, sky ? -5f : 0f, sky ? -219f : -212f); LiveTurn(h.neck, sky ? -17f : pose == 2 ? 5f * Mathf.Sin(now * 21f) : 0f);
            if (h.cap != null) { LivePut(h.cap, sky ? -17f : 0f, (sky ? -301f : -306f) - 64f * Mathf.Sin(h.flip * Mathf.PI) + 6f * h.flip); LiveTurn(h.cap, 180f * EtSmooth(h.flip) + (sky ? -19f : 2f * Mathf.Sin(h.phase * 5f))); }
            for (int i = 0; i < 3; i++) { float t = h.capAt < 0f ? -1f : now - h.capAt - 0.16f * i; bool on = t >= 0f; CuShow(h.more[i], on); if (on && h.more[i] != null) { LivePut(h.more[i], 73.5f + 7f * Mathf.Sin(h.phase * 5f + i * 2.4f), 55f - 38f * (i + 1) - MnFall(t)); LiveTurn(h.more[i], 5f * Mathf.Sin(i * 2.9f + h.phase) + 1.5f * i * Mathf.Sin(now * 2.2f + h.phase)); } }

            // devant lui : la tondeuse, les touffes, sa voix, la pastille
            for (int i = 0; i < 3; i++) { Image t = h.tuft[i]; if (t == null) continue; float k = hurt - 0.1f - 0.07f * i; bool on = k > 0f && k < 0.95f; CuShow(t, on); if (!on) continue; LivePut(t, h.at.x + (i - 1) * 30f + (i - 1.2f) * 210f * k, 800f - 330f * k + 640f * k * k); LiveTurn(t, (i - 1) * 60f + 300f * k); t.transform.localScale = Vector3.one * (0.62f - 0.08f * i); LiveShow(t, Mathf.Clamp01((0.95f - k) / 0.25f)); }
            if (h.clip != null) { bool on = hurt > -0.05f && hurt < 0.62f; CuShow(h.clip, on); if (on) { float k = Mathf.Clamp01(hurt / 0.6f); LivePut(h.clip, h.at.x - 150f + 290f * k, 790f + 70f * Mathf.Sin(k * Mathf.PI) + 4f * Mathf.Sin(now * 90f)); LiveTurn(h.clip, 74f); } }
            if (h.cry != null) { float k = now - h.cryAt; bool on = k >= 0f && k < 1.7f; MnSee(h.cry, on); if (on) { h.cry.localScale = Vector3.one * SeBounce(k / 0.2f) * Mathf.Clamp01((1.7f - k) / 0.15f); LiveTurn(h.cry, -7f + 4f * Mathf.Sin(now * 26f) * Mathf.Clamp01(1f - k / 0.6f)); } }
            if (h.baa != null) { float k = (now - h.baaAt) / 0.75f; bool on = k >= 0f && k < 1f; MnSee(h.baa, on); if (on) { h.baa.localScale = Vector3.one * SeBounce(k / 0.25f) * Mathf.Clamp01((1f - k) / 0.15f); LiveTurn(h.baa, 8f + 5f * Mathf.Sin(now * 30f)); } }
            if (h.mark != null) { float k = now - h.markAt; bool on = k >= 0f && k < 1.45f; MnSee(h.mark, on); if (on) h.mark.localScale = Vector3.one * SeBounce(k / 0.22f) * Mathf.Clamp01((1.45f - k) / 0.12f); }
        }

        /// <summary>Bien fait : une coche. Trompé : une croix.</summary>
        private static void MnMark(MnHero h, bool wrong, float at)
        {
            if (h.mark == null) return; h.markAt = at; h.disc.color = wrong ? MnRed : MnGreen; h.sign.Clear();
            if (wrong) h.sign.Dot(-10f, -10f, true).Dot(10f, 10f, false).Dot(10f, -10f, true).Dot(-10f, 10f, false); else h.sign.Dot(-13f, 1f, true).Dot(-4f, 11f, false).Dot(13f, -11f, false); h.sign.Done();
        }

        /// <summary>Le cadre qui clignote, le bélier qui prêche, les nuages qu'on descend, les ampoules des ordres passés, la scène qui rougit sous un W.</summary>
        private void MnLights(MnField g, float now, float dt, int preach, bool sky, float red)
        {
            for (int i = 0; i < 2; i++) CuShow(g.frame[i], i == Mathf.FloorToInt(now * 4f) % 2); if (g.veil != null && red >= 0f) { g.veil.color = new Color(0.52f, 0.05f, 0.04f, Mathf.MoveTowards(g.veil.color.a, red, dt * 3f)); g.veil.enabled = g.veil.color.a > 0.004f; }
            for (int i = 0; i < g.bulb.Length; i++) { if (g.bulb[i] == null) continue; float u = (now - g.bulbAt[i]) / 0.35f; bool pop = u >= 0f && u < 1f; g.bulb[i].transform.localScale = Vector3.one * (pop ? 1f + 0.55f * Mathf.Sin(u * Mathf.PI) : 1f); LiveTurn(g.bulb[i], 180f + (pop && g.bulbKind[i] == 2 ? 14f * Mathf.Sin(now * 70f) : 0f)); }
            if (g.goal != null) { bool won = g.bulbKind[MnGoal - 1] == 1; LivePut(g.goal, MnBulbX(MnGoal - 1), 125f - (won ? 11f * Mathf.Abs(Mathf.Sin(now * 5f)) : 0f)); }
            if (g.ramPic != null) { SeSwap(g.ramPic, Mn("belier_" + preach)); float beat = preach == 2 ? 26f : preach == 1 ? 9f : 6f; LiveTurn(g.ramPic, (preach == 2 ? 2.2f : 2.6f) * Mathf.Sin(now * beat)); g.ramPic.transform.localScale = new Vector3(1f, 1f + 0.012f * Mathf.Sin(now * beat * 1.7f), 1f); }
            g.skyIn = Mathf.MoveTowards(g.skyIn, sky ? 1f : 0f, dt / 0.45f); for (int i = 0; i < g.cloud.Length; i++) { RectTransform c = g.cloud[i]; MnSee(c, g.skyIn > 0f); if (g.skyIn > 0f) { LivePut(c, c.anchoredPosition.x, Mathf.LerpUnclamped(-90f, 128f + 16f * (i % 2), SeBounce(g.skyIn * 1.25f - 0.08f * i)) + 4f * Mathf.Sin(now * 2f + i)); LiveTurn(c, 3f * Mathf.Sin(now * 1.6f + i * 2f)); } }
            if (g.rope != null) { LivePut(g.rope, 90f, 60f - MnPulley + g.tug); LiveTurn(g.rope, 0.9f * Mathf.Sin(now * 1.3f)); }
        }

        /// <summary>Les ampoules : une de plus à gauche pour un ordre réussi, une qui éclate à droite pour un raté.</summary>
        private void MnBulbs(MnField g, float at, IReadOnlyList<int> done, bool quiet)
        {
            int good = done.Count(d => d == 1), bad = done.Count - good; for (int i = 0; i < g.bulb.Length; i++) { int k = i < good ? 1 : i >= g.bulb.Length - bad ? 2 : 0; if (k == g.bulbKind[i]) continue; g.bulbKind[i] = k; SeSwap(g.bulb[i], Mn("ampoule_" + k)); if (!quiet) g.bulbAt[i] = at; }
        }

        /// <summary>La tondeuse passe sur le troupeau, de gauche à droite : trois moutons de moins à chaque W.</summary>
        private void MnSweep(MnField g, float now)
        {
            float u = (now - g.sweepAt) / 0.95f, x = Mathf.Lerp(-140f, 1720f, u); bool on = u >= 0f && u < 1f; CuShow(g.clip, on); if (on) { LivePut(g.clip, x, 628f + 10f * Mathf.Sin(now * 31f)); LiveTurn(g.clip, 82f + 4f * Mathf.Sin(now * 90f)); }
            if (u >= 0f) foreach (MnSheep b in g.flock) if (!b.shorn && b.rank < g.sweepTo && (x > b.at.x || u >= 1f)) { b.shorn = true; int i = g.fluffs++ % g.fluff.Length; g.fluffAt[i] = now; g.fluffFrom[i] = new Vector2(b.at.x, b.at.y - 150f * b.size); }
            for (int i = 0; i < g.fluff.Length; i++) { Image t = g.fluff[i]; if (t == null) continue; float k = (now - g.fluffAt[i]) / 0.8f; bool show = k >= 0f && k < 1f; CuShow(t, show); if (!show) continue; LivePut(t, g.fluffFrom[i].x + 90f * k, g.fluffFrom[i].y - 190f * k + 210f * k * k); LiveTurn(t, 240f * k); LiveShow(t, Mathf.Clamp01((1f - k) / 0.3f)); }
        }

        // ------------------------------------------------------------------ la consigne

        /// <summary>À la consigne, la scène se pousse vers la gauche pour laisser la place à la feuille, et montre tout le jeu : un M, chacun clique et obéit ; un W, personne ne touche à rien, et le troupeau se fait tondre.</summary>
        private void MnTeaser(RectTransform world, F.FlowView f)
        {
            const float aside = 300f, turns = 1.1f, holds = 3.9f, each = turns + holds; List<string> hero = f.seats.OrderBy(s => s.player).Select(s => Deck.Authority.ArcanaAuthority.ToArcana(s.classId)).ToList(); MnField g = MnSet(world, hero); g.stage.anchoredPosition = g.home + new Vector2(-aside, 0f); MnBoard b = g.board;
            RawImage beyond = LiveDecor(g.stage, "mini_manon", aside + 40f, StageH, LiveNight); PlaceTL(beyond.rectTransform, StageW, 0f, aside + 40f, StageH); beyond.uvRect = new Rect(1f, 0f, -(aside + 40f) / StageW, 1f); beyond.transform.SetSiblingIndex(1);
            CuShow(g.goal, false); if (b.rest != null) b.rest.enabled = false; MnSee(b.order, true); var tip = MnTip(g.over, 900f, 628f); int[] shown = { F.LiveManon.Bele, F.LiveManon.Saute, F.LiveManon.Patte, F.LiveManon.Rond, F.LiveManon.Ciel, F.LiveManon.Reveil }; int last = -1;
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return; float dt = Mathf.Min(0.1f, Time.unscaledDeltaTime), t = Mathf.Max(0f, now - _liveAt); int n = Mathf.FloorToInt(t / each), kind = shown[n % shown.Length]; float u = t - n * each, lit = u - turns; bool fake = n % 2 == 1, on = lit >= 0f;
                if (n != last) { last = n; MnWrite(b.big, MnSays[kind]); if (!fake) foreach (MnSheep q in g.flock) q.shorn = false; foreach (MnHero h in g.hero) h.baaAt = kind == F.LiveManon.Bele ? now - lit + 0.75f + 0.14f * h.phase : -9f; g.sweepTo = fake ? 12 : 0; g.sweepAt = fake ? now - lit + 2.2f : -9f; }
                MnSpin(g, now, dt, !on ? 0 : fake ? 2 : 1, 700f, false, true); MnShout(b, g.letter, on ? 1f - lit / (holds - 0.3f) : 1f, now - g.landedAt, 0f); tip(!on ? "n" : fake ? "x" : "g", !on ? "ATTENDS…" : fake ? "NE TOUCHE À RIEN !" : "CLIQUE !", !on ? UiKit.Cream : fake ? MnRed : UiKit.Ochre);
                MnFlock(g, now, on && lit < holds - 0.5f ? kind : -1, lit, !fake, on ? 0 : 3); MnSweep(g, now);
                for (int s = 0; s < g.hero.Length; s++)
                {
                    MnHero h = g.hero[s]; float mine = lit - 0.6f - 0.14f * h.phase; int pose = on && fake ? 5 : 0; float hop = 0f, lean = 0f, wide = 1f; if (!fake && mine > 0f && lit < holds - 0.5f) { if (!h.acts) h.hopAt = now; h.acts = true; pose = MnObey(kind, now, mine, h.phase, MnPair(s, g.hero.Length), -999f, out hop, out lean, out wide); } else h.acts = false;
                    MnAct(h, now, dt, pose, lean, hop, wide);
                }
                MnLights(g, now, dt, 0, on && kind == F.LiveManon.Ciel, on && fake ? 0.26f : 0f);
            });
        }

        // ------------------------------------------------------------------ la partie

        /// <summary>Tests : la poignée de la corde, à l'écran.</summary>
        public Vector2 DebugManonRope => new Vector2(MnRopeX, MnHandle);

        private void MnBuild(RectTransform world, RectTransform top, F.FlowView f)
        {
            List<F.SeatV> seats = f.seats.OrderBy(s => s.player).ToList(); int all = seats.Count, mine = Mathf.Clamp(_v != null ? _v.playerId : 0, 0, all - 1); MnField g = MnSet(world, seats.Select(s => Deck.Authority.ArcanaAuthority.ToArcana(s.classId)).ToList()); MnBoard b = g.board; MnHero me = g.hero[mine];
            // ---- à moi : l'étiquette sous mes pattes, et l'aide au-dessus de ma tête. Sous la bande de la table, le noir : à la fin, la scène y descend
            FairBox(top, -40f, LiveStripY, StageW + 80f, 136f, LiveNight, "Sous la bande"); Image tag = FairBox(g.over, me.at.x - 52f, MnFeet - 38f, 104, 34, UiKit.Ochre, "Toi"); UiKit.InkOutline(tag.gameObject, 3f); LiveFit(FairTxt(tag.transform, "TOI", 4, 0, 96, 34, 23, UiKit.Ink), 10f, true); var tip = MnTip(g.over, Mathf.Clamp(me.at.x, 300f, 1330f), 628f);
            foreach (MnHero h in g.hero) if (h != me) { float side = (h.at.x > me.at.x ? 1f : -1f) * (h.at.x > 1290f ? 84f : 98f); LivePut(h.cry, h.at.x + side, 654f); LivePut(h.baa, h.at.x + side, 650f); }   // leur voix part à l'opposé de mon aide
            // ---- au possédé seulement : la corde brille, un mot, et autant de points que de fois
            RectTransform fists = CuPoint("Encore", g.over, MnRopeX, 372f), tug = CuPoint("Tire", g.over, MnRopeX - 20f, 424f); Image paper = FairBox(tug, -72f, -26f, 144, 52, UiKit.Hex(0x2a1016), "Papier"); UiKit.InkOutline(paper.gameObject, 4f); LiveFit(FairTxt(tug, "TIRE !", -67f, -24f, 134, 48, 32, UiKit.Hex(0xf3b09c)), 14f, true); LiveStroke pips = LiveInk(fists, "Fois", 17f, UiKit.Ochre, 0f, 0f), used = LiveInk(fists, "Fois passées", 17f, new Color(0.1f, 0.08f, 0.12f, 0.75f), 0f, 0f); MnSee(tug, false); MnSee(fists, false);

            int no = -9, phase = -9, pulls = 0, left3 = -9; float phaseAt = 0f, litAt = -1f, overAt = -1f, clickAt = -9f, tugAt = -9f, rabbitX = -999f; bool first = true, creaked = false, helped = false; bool[] slip = new bool[3]; System.Action<float, float> finale = null;
            _mapAnim.Add((now, st) =>
            {
                if (_lv == null || world == null) return; F.ManonV m = _lv.manon; if (m.did.Count < all || m.wool.Count < all) return; bool play = _liveT >= 0f && !_lv.over; float dt = Mathf.Min(0.1f, Time.unscaledDeltaTime), since = play ? Mathf.Clamp(Time.unscaledTime - LiveLink.At, 0f, 0.25f) : 0f;
                bool spins = m.no >= 0 && m.phase == 0, ask = m.phase == 1, told = m.phase == 2, ok = m.done.Count > 0 && m.done[m.done.Count - 1] == 1, fake = m.letter == F.LiveManon.LetterW; int kind = m.kind; float left = Mathf.Max(0f, m.left - since);

                // ---- l'hôte passe à la suite
                if (first) { MnBulbs(g, now, m.done, true); foreach (MnSheep q in g.flock) q.shorn = q.rank < 3 * m.shorn; for (int s = 0; s < all; s++) { g.hero[s].wool = m.wool[s]; g.hero[s].did = m.did[s]; } foreach (F.LiveBarkV k in _lv.barks) if (k.seat >= 0 && k.seat < all) g.hero[k.seat].heard = k.serial; pulls = m.pulls; }
                if (m.no != no) { no = m.no; litAt = -1f; clickAt = -9f; if (!first) foreach (MnHero h in g.hero) h.did = 0; if (no >= 0) { MnWrite(b.big, MnSays[kind]); if (!first) Sfx.Play("mini_manon_ordre", 0.55f); } phase = -9; }
                if (m.phase != phase)
                {
                    phaseAt = first ? now - (m.window - left) : now; phase = m.phase;
                    if (told)
                    {
                        // une ampoule s'allume, ou éclate ; après un W, la tondeuse passe sur le troupeau : lui, il a obéi
                        int pick = Mathf.Abs(no * 3 + _lv.serial) % 4; MnWrite(b.title, fake ? "C'ÉTAIT W !" : ok ? "M EST CONTENT !" : "M EST DÉÇU !"); MnWrite(b.note, ok ? (fake ? MnFalse : MnTrue)[pick] : fake ? "Et vous avez obéi." : "Il l'avait prévu."); MnBulbs(g, now + 0.25f, m.done, first); g.sweepTo = 3 * m.shorn;
                        if (!first)
                        {
                            if (fake) { g.sweepAt = now + 0.1f; for (int s = 0; s < all; s++) if (m.did[s] < 2) MnMark(g.hero[s], false, now + 0.05f * s); Sfx.Play("mini_manon_tonte", 0.55f, 1f, 0.1f); }
                            if (m.did[mine] < 2) slip[fake ? 2 : 1] = false; Sfx.Play(ok ? "mini_manon_vrai" : "mini_manon_faux", 0.55f, 1f, 0.12f); if (!ok) Sfx.Play("mini_manon_casse", 0.8f, 1f, 0.25f);
                        }
                    }
                }
                for (int s = 0; s < all; s++)
                {
                    // qui vient d'obéir à M, et qui passe à la tondeuse : il a obéi à W, ou il dormait
                    MnHero h = g.hero[s]; int did = m.did[s]; if (did != h.did && !first)
                    {
                        if (did == 1) { MnMark(h, false, now + 0.1f); if (s != mine) { h.hopAt = now; Sfx.Play(Mn(MnNoise[kind]), 0.28f, 0.88f + 0.09f * s); if (kind == F.LiveManon.Bele) h.baaAt = now; } }
                        else if (did > 1)
                        {
                            h.hurtAt = now; MnMark(h, true, now + 0.1f); Sfx.Play("mini_manon_touffe", s == mine ? 0.95f : 0.5f, 0.95f + 0.05f * s, 0.16f);
                            if (s == mine) { slip[did == 2 ? 2 : 1] = true; LiveShake(10f); Sfx.Play("mini_manon_tonte", 0.6f); LivePop(h.at.x, 640f, did == 2 ? "TONDU !" : "TROP LENT !", MnRed, 520f); }
                        }
                    }
                    h.did = did; if (h.wool != m.wool[s] && (first || now > h.hurtAt + 0.18f)) h.wool = m.wool[s];   // sa laine tombe quand la tondeuse est sur lui
                }
                foreach (F.LiveBarkV k in _lv.barks) if (k.seat >= 0 && k.seat < all && k.serial > g.hero[k.seat].heard) { g.hero[k.seat].heard = k.serial; if (k.seat != mine || !helped) g.hero[k.seat].cryAt = now; }   // le mien est dans la bande de la table ; sous l'aide, on ne le verrait pas

                // ---- l'enseigne : elle tourne de moins en moins vite, elle s'arrête d'un coup ; dans la partie, elle peut encore se retourner
                int target = m.no < 0 ? 1 : spins ? 0 : m.letter > 0 ? m.letter : 1; bool lands = !_lv.over && MnSpin(g, now, dt, target, Mathf.Lerp(430f, 1150f, m.window > 0f ? left / m.window : 0f), m.creaks);
                if (m.creaks && !creaked) Sfx.Play("mini_manon_grince", 0.8f); creaked = m.creaks;
                if (lands && m.no >= 0 && !first)
                {
                    Sfx.Play("mini_manon_clonk", 0.75f); Sfx.Play(g.letter == 2 ? "mini_manon_w" : "mini_manon_m", 0.5f, 1f, 0.05f); LiveShake(g.letter == 2 ? 8f : 5f);
                    if (litAt < 0f) Sfx.Play(kind == F.LiveManon.Bele ? "mini_manon_troupeau" : Mn(MnNoise[kind]), 0.3f, 0.84f, 0.38f);   // le troupeau, lui, obéit à tout
                }
                if (litAt < 0f && g.letter > 0 && (ask || told)) litAt = now;

                // ---- ma souris : partout, elle obéit ; sur la corde, si je suis possédé, elle la tire
                bool near = m.rope >= 0 && new Vector2(_fairMx - MnRopeX, _fairMy - MnHandle).magnitude < MnReach;
                if (play && _liveRight) _liveAct = F.LiveManon.Cry;
                else if (play && _fairClick && near) { if (m.ready && now - tugAt > 0.6f) { _liveAct = F.LiveManon.Pull; tugAt = now; Sfx.Play("mini_manon_corde", 0.85f); } }
                else if (play && _fairClick && m.no >= 0 && m.did[mine] < 2)
                {
                    // la lettre que j'ai sous les yeux ; tant qu'elle se retourne, ou juste après, c'est encore un M ; si elle n'est pas arrêtée, cela ne compte pas
                    int saw = g.letter == 0 ? Mathf.Min(1, g.before) : g.letter == 2 && g.before == 1 && now - g.landedAt < 0.16f ? 1 : g.letter; me.hopAt = now;
                    if (!ask || saw == 0) Sfx.Play("mini_manon_sabot", 0.35f, 1.15f);
                    else { if (saw == 2 || m.did[mine] == 0) _liveAct = saw == 2 ? F.LiveManon.SawW : F.LiveManon.SawM; clickAt = now; Sfx.Play(Mn(MnNoise[kind]), 0.85f, 0.88f + 0.09f * mine); if (kind == F.LiveManon.Bele) me.baaAt = now; }
                }

                // ---- la corde : tout le monde la voit descendre
                if (m.pulls != pulls) { pulls = m.pulls; if (!first && now - tugAt > 1f) { tugAt = now; Sfx.Play("mini_manon_corde", 0.85f); } } float pulled = now - tugAt; g.tug = pulled < 0.13f ? MnTug * EtSmooth(pulled / 0.13f) : MnTug * Mathf.Exp(-4.5f * (pulled - 0.13f)) * Mathf.Cos(15f * (pulled - 0.13f));
                bool mayPull = m.rope >= 0 && play; MnSee(tug, mayPull && m.ready); MnSee(fists, mayPull && m.rope > 0); LiveShow(g.glow, mayPull && m.ready ? 0.5f + 0.25f * Mathf.Sin(now * 7f) + (near ? 0.2f : 0f) : 0f); tug.localScale = Vector3.one * ((near ? 1.12f : 1f) + 0.03f * Mathf.Sin(now * 9f));
                if (left3 != m.rope) { left3 = m.rope; pips.Clear(); used.Clear(); for (int i = 0; i < F.LiveManon.Pulls; i++) (i < m.rope ? pips : used).Dot((i - 1) * 27f, 0f, true); pips.Done(); used.Done(); }

                // ---- le troupeau, le lapin, puis chacun de nous
                bool busy = litAt >= 0f && (ask || told && now - phaseAt < 0.45f); rabbitX = MnRabbit(g, busy && kind == F.LiveManon.Lapin ? now - litAt : -1f);
                if (!_lv.over) { MnFlock(g, now, busy ? kind : -1, busy ? now - litAt : 0f, m.black == 1, busy ? 0 : told ? !fake && ok ? 1 : 2 : 3, rabbitX); MnSweep(g, now); }
                for (int s = 0; s < all && !_lv.over; s++)
                {
                    MnHero h = g.hero[s]; bool acts = busy && (h.did == 1 || h.did == 2 || s == mine && now - clickAt < 0.6f); if (acts && !h.acts) h.actAt = now; h.acts = acts; int pose = 0; float hop = 0f, lean = 0f, wide = 1f;   // les miens tout de suite, sans attendre l'hôte
                    if (acts) { pose = MnObey(kind, now, now - h.actAt, h.phase, MnPair(s, all), rabbitX - h.at.x, out hop, out lean, out wide); if (kind == F.LiveManon.Casquette && h.capAt < 0f) h.capAt = now; }
                    else if (told && h.did > 1 || ask && g.letter == 2) pose = 5;   // il ne touche à rien
                    else if (told && ok) { pose = 7; hop = 20f * Mathf.Abs(Mathf.Sin(now * 8f + h.phase)); }
                    MnAct(h, now, dt, pose, lean, hop, wide);
                }

                // ---- l'écran géant, et l'aide : aux deux premiers ordres, puis après une erreur
                MnSee(b.order, (spins || ask) && !_lv.over); MnSee(b.told, told || _lv.over); if (b.rest != null) b.rest.enabled = m.no < 0 && !_lv.over; b.order.localScale = new Vector3(1f, spins ? 0.04f + 0.96f * Mathf.Clamp01((now - phaseAt) / 0.12f) : 1f, 1f); b.told.localScale = Vector3.one * (told && !_lv.over ? 0.7f + 0.3f * SeBounce((now - phaseAt) / 0.22f) : 1f);
                float part = ask && m.window > 0f ? left / m.window : 1f; b.part = spins || part < b.part ? part : Mathf.MoveTowards(b.part, part, dt * 4f); if (spins || ask) MnShout(b, ask ? g.letter : 0, b.part, now - g.landedAt, ask && left < 0.8f ? 2.5f * Mathf.Sin(now * 60f) : 0f);
                else if (told && !_lv.over) { b.cloth.color = fake ? MnBlood : ok ? MnGold : MnPaper; b.title.color = fake ? UiKit.Cream : ok ? MnBlue : MnRed; b.note.color = fake ? UiKit.Cream : UiKit.Ink; }
                bool learns = m.no < 2 || slip[Mathf.Max(0, g.letter)]; string help = !play || m.no < 0 || told || !learns || Acted(m) ? "" : g.letter == 1 ? "CLIQUE !" : g.letter == 2 ? "NE TOUCHE À RIEN !" : m.no < 2 && spins ? "ATTENDS…" : ""; helped = help != ""; tip(g.letter == 1 ? "g" : g.letter == 2 ? "x" : "n", help, g.letter == 1 ? UiKit.Ochre : g.letter == 2 ? MnRed : UiKit.Cream);

                // ---- la tempête
                MnSee(tag, !_lv.over); if (_lv.over && overAt < 0f) { overAt = now; LiveEndWords(_lv, out string big, out string small); finale = MnStorm(g, big, small, LiveLevel(_lv)); Sfx.Play("mini_manon_tempete", 0.9f); }
                if (finale != null) finale(now, now - overAt); else MnLights(g, now, dt, told ? ok ? 1 : 2 : 0, busy && kind == F.LiveManon.Ciel, (ask || told) && g.letter == 2 ? 0.28f : 0f);
                first = false; bool Acted(F.ManonV q) => q.did[mine] > 1 || g.letter == 1 && (q.did[mine] == 1 || now - clickAt < 0.6f);   // j'ai fait ce qu'il fallait, ou c'est trop tard
            });
        }

        // ------------------------------------------------------------------ la tempête

        /// <summary>« LA TEMPÊTE ARRIVE ! » : la caméra monte vers le ciel, un nuage vient, il tombe une goutte. L'enseigne s'emballe, et s'arrête sur W. Le troupeau retourne ses casquettes. Rend ce qui fait bouger tout cela.</summary>
        private System.Action<float, float> MnStorm(MnField g, string big, string small, int level)
        {
            const float falls = 1.5f, hits = 1.82f, mad = 2.62f, bang = 3.3f, sings = 3.95f; bool rain = false, spun = false, sang = false; MnBoard b = g.board; MnSee(b.order, false); MnSee(b.told, true); if (b.rest != null) b.rest.enabled = false; b.cloth.color = MnPaper;
            g.storm = ToyPiece(g.stage, Mn("orage"), -500f, -110f, 292, 191); g.drop = ToyPiece(g.stage, Mn("goutte"), 0, 0, 30, 45); Image[] splash = Enumerable.Range(0, 4).Select(i => ToyPiece(g.stage, Mn("goutte"), 0, 0, 13, 20)).ToArray(); foreach (Image i in splash) CuShow(i, false); CuShow(g.drop, false);
            Vector3[] shout = { new Vector3(268f, 566f, -9f), new Vector3(1476f, 552f, 8f), new Vector3(446f, 640f, 5f) }; RectTransform[] cheer = shout.Select(q => { RectTransform c = CuPoint("Chant", g.stage, q.x, q.y); ToyPiece(c, Mn("eclat"), -104f, -84f, 208, 168); FairTxt(c, "W !", -80f, -46f, 160, 92, 62, MnRed); c.gameObject.SetActive(false); return c; }).ToArray();
            return (now, t) =>
            {
                if (g.stage == null) return; float dt = Mathf.Min(0.1f, Time.unscaledDeltaTime), up = EtSmooth(t / 0.9f) * (1f - EtSmooth((t - mad) / 0.6f)); g.stage.anchoredPosition = g.home + new Vector2(0f, -MnTilt * up); g.veil.color = UiKit.Hex(0x0b1030); LiveShow(g.veil, 0.52f * EtSmooth(t / 0.6f) * (1f - 0.75f * EtSmooth((t - mad) / 0.6f))); g.tug = 0f;

                // le nuage entre, s'arrête au-dessus de l'enseigne, puis s'en va, soulagé
                if (g.storm != null) { float x = t < 2.3f ? Mathf.Lerp(-260f, 948f, 1f - Mathf.Pow(1f - Mathf.Clamp01((t - 0.2f) / 1.15f), 2.4f)) : 948f + 1400f * Mathf.Pow(Mathf.Clamp01((t - 2.3f) / 0.9f), 1.6f); LivePut(g.storm, x, -18f + 5f * Mathf.Sin(now * 3f) + (t > falls - 0.25f && t < falls ? 7f : 0f)); LiveTurn(g.storm, 2f * Mathf.Sin(now * 2.2f)); }
                bool drips = t >= falls && t < hits; CuShow(g.drop, drips); if (drips && g.drop != null) { float u = (t - falls) / (hits - falls); LivePut(g.drop, MnSignX, Mathf.Lerp(66f, 168f, u * u)); }
                if (!rain && t >= hits) { rain = true; Sfx.Play("mini_manon_goutte", 1f); } for (int i = 0; i < splash.Length; i++) { float u = (t - hits) / 0.4f; bool on = u >= 0f && u < 1f; CuShow(splash[i], on); if (on && splash[i] != null) { float d = i - 1.5f; LivePut(splash[i], MnSignX + d * 62f * u, 166f - 70f * u + 110f * u * u - 12f * Mathf.Abs(1.5f - Mathf.Abs(d))); LiveTurn(splash[i], d * 40f); } }

                // l'enseigne : un M, bien sûr ; une goutte dans l'œil, et elle s'emballe ; elle s'arrête pour de bon, tête en bas
                if (!spun && t >= mad) { spun = true; Sfx.Play("mini_manon_bascule", 1f); } if (MnSpin(g, now, dt, t < mad ? 1 : t < bang ? 0 : 2, 1500f, t > hits + 0.45f && t < mad, t < mad) && t >= bang) { LiveShake(14f); Sfx.Play("mini_manon_clonk", 0.7f); }

                // l'écran géant : la tempête, puis comment cela finit, sous le W
                bool over = t >= bang + 0.1f, warns = t < hits && Mathf.FloorToInt(t * 5f) % 4 != 3, was = t >= hits + 0.1f && t < mad; MnWrite(b.title, over ? big : t >= hits ? "C'ÉTAIT LA TEMPÊTE." : "LA TEMPÊTE ARRIVE !"); MnWrite(b.note, small); b.title.enabled = over || warns || was; b.note.enabled = over; b.title.color = over && level == 2 ? MnBlue : over || !was ? MnRed : UiKit.Ink; b.note.color = UiKit.Ink;
                b.told.localScale = Vector3.one * (over ? 0.7f + 0.3f * SeBounce((t - bang - 0.1f) / 0.25f) : was ? 0.8f : 1f + 0.03f * Mathf.Sin(now * 22f));

                // le troupeau : le nez en l'air, puis il a peur, puis il retourne ses casquettes et il adore W, ou il nous montre du sabot. Le mouton noir, non
                foreach (MnSheep q in g.flock) q.flip = Mathf.Clamp01((t - bang - 0.25f - 0.5f * q.at.x / 1920f) / 0.32f); foreach (MnHero h in g.hero) h.flip = level == 2 ? Mathf.Clamp01((t - sings - 0.2f * h.phase) / 0.32f) : 0f;
                int kind = t < hits ? F.LiveManon.Ciel : t >= sings && level == 0 ? F.LiveManon.Traitre : -1; MnFlock(g, now, kind, t < hits ? t : 9f, false, t < hits ? 0 : t >= sings - 0.1f ? 1 : 2); MnSweep(g, now); for (int s = 0; s < g.hero.Length; s++) MnAct(g.hero[s], now, dt, t < hits ? 3 : t < sings ? 5 : level == 2 ? 7 : level == 1 ? 0 : 5, 0f);
                if (!sang && t >= sings) { sang = true; Sfx.Play("mini_manon_adore", level == 0 ? 0.5f : 0.95f); }
                for (int i = 0; i < 3; i++) { float u = t - sings - 0.62f * i; bool on = u >= 0f && level > 0; MnSee(cheer[i], on); if (on) { cheer[i].localScale = Vector3.one * SeBounce(u / 0.22f) * (1f + 0.07f * Mathf.Abs(Mathf.Sin(now * Mathf.PI / 0.62f))); LiveTurn(cheer[i], shout[i].z); } }
                MnLights(g, now, dt, t < hits ? 1 : 2, false, -1f);
            };
        }

        // ================================================================== au combat, un mouton devant chacun

        /// <summary>Un mouton de garde. spot : là où il se tient, son ombre dedans ; hitAt : l'heure du coup qu'il va prendre ; from et hops : il entre en sautant.</summary>
        private sealed class MnGuard
        {
            public int hero, amount, hops; public RectTransform spot; public CanvasGroup group; public Image shade; public Image[] tuft; public MnSheep sheep; public float size, side = 1f, x, y, enters = -1f, lands = -1f, hitAt = -1f, goneAt = -1f, fall; public bool here, thrown; public Vector2 thrownFrom;
        }

        /// <summary>La tache d'encre s'ouvre (0,9 s) : les moutons attendent qu'on y voie. Un saut dure FlockHop et fait FlockStride ; il se jette devant la carte FlockLeap avant le coup, puis vole FlockFlight.</summary>
        private const float FlockAfter = 1.1f, FlockHop = 0.27f, FlockStride = 170f, FlockLeap = 0.24f, FlockFlight = 1.25f;
        /// <summary>Ce qu'il fait quand on ne le frappe pas : il montre les anges, lève la patte, se cache les yeux.</summary>
        private static readonly int[] MnIdle = { 6, 1, 6, 4 };
        private RectTransform _flockLayer, _flockRt;
        private readonly Dictionary<int, MnGuard> _flock = new Dictionary<int, MnGuard>();
        private float _flockEnters = -10f;

        /// <summary>Tests : les moutons debout devant leur héros, ceux que l'on voit, ceux qui ont pris un coup, et l'heure du prochain coup pour l'un d'eux (-1 : aucun).</summary>
        public int DebugSheepHere => _flock.Values.Count(g => g.spot != null && g.here && !g.thrown && g.goneAt < 0f);
        public int DebugSheepSeen => _flockLayer == null || !_flockLayer.gameObject.activeInHierarchy ? 0 : _flock.Values.Count(g => g.spot != null && g.spot.gameObject.activeSelf && g.group.alpha > 0.05f);
        public int DebugSheepHits;
        public float DebugSheepHitAt => _flock.Values.Where(g => g.spot != null && !g.thrown && g.hitAt > 0f).Select(g => g.hitAt).DefaultIfEmpty(-1f).Min();

        /// <summary>
        /// Les moutons suivent la table (ArcanaCombat.FlockComes) : ils entrent par la gauche en sautant, l'un derrière l'autre, et chacun se plante au coin de la carte de son héros. Une bande
        /// de papier dit pourquoi, après celles des chaises et du tricycle s'ils sont là aussi.
        /// </summary>
        private void FlockComes(IReadOnlyList<Deck.Authority.EventLine> lines, string text, float now)
        {
            bool chairs = lines.Any(l => l.vfx == "chaises"), trike = lines.Any(l => l.vfx == "tricycle"); _flockEnters = now + FlockAfter;
            At(now + (trike ? (chairs ? QuietAfterChairs : QuietAfter) : chairs ? ChairsAfter : FlockAfter) + 0.3f, () => PaperStrip(text, TrapY, false, 5.5f, null, ref _flockRt)); At(_flockEnters, () => Sfx.Play("mini_manon_troupeau", 0.6f));
        }

        /// <summary>Après UpdateFamiliars : un mouton par héros qui en a un. Il s'en va avec son coup (SheepTakes) ; sans coup, il s'efface.</summary>
        private void UpdateFlock(F.FlowView f)
        {
            if (f == null || f.combat == null || _flockLayer == null) return; int order = 0;
            foreach (F.HeroV h in f.combat.heroes.OrderByDescending(q => _unitsById.TryGetValue(q.id, out UnitW u) ? u.center.x : 0f))
            {
                _flock.TryGetValue(h.id, out MnGuard g); bool guarded = h.statuses.Any(s => s.id == "mouton");
                if (!guarded || !_unitsById.TryGetValue(h.id, out UnitW uw) || uw.root == null) { if (g != null && g.hitAt < 0f && g.goneAt < 0f) g.goneAt = Now; continue; }
                float size = uw.h * 0.42f / 300f; if (g != null && g.spot != null && g.goneAt < 0f && !g.thrown && Mathf.Abs(g.size - size) < 0.01f) { g.side = h.hasFamiliar ? -1f : 1f; order++; continue; }   // le familier du Serpent a pris ce coin : le mouton passe de l'autre côté
                if (g != null && g.spot != null) DestroyNow(g.spot.gameObject); bool comes = _flockEnters > Now - 0.2f; _flock[h.id] = MnStand(h, uw, size, comes ? _flockEnters + 0.17f * order : -1f, order); order++;
            }
        }

        private MnGuard MnStand(F.HeroV h, UnitW uw, float size, float enters, int order)
        {
            var g = new MnGuard { hero = h.id, size = size, side = h.hasFamiliar ? -1f : 1f, enters = enters, here = enters < 0f, spot = CuPoint("Mouton de garde", _flockLayer) }; g.group = g.spot.gameObject.AddComponent<CanvasGroup>(); g.group.blocksRaycasts = false; g.group.interactable = false;
            g.shade = ToyPiece(g.spot, "mini_lueur", -72f * size, -14f * size, 144f * size, 28f * size); if (g.shade != null) { g.shade.color = UiKit.Ink; LiveShow(g.shade, 0.45f); }
            g.sheep = MnLamb(g.spot, 0f, -150f * size, size, order, false); g.sheep.flip = 1f; g.tuft = Enumerable.Range(0, 4).Select(i => { Image t = ToyPiece(g.spot, Mn("touffe"), 0, 0, 110f * size, 90f * size); CuShow(t, false); return t; }).ToArray();   // depuis la tempête, il ne jure que par W
            Vector2 at = MnPost(g, uw); g.x = at.x; g.y = at.y; if (enters >= 0f) { g.hops = Mathf.Max(1, Mathf.CeilToInt((at.x + 80f) / FlockStride)); g.lands = enters + g.hops * FlockHop; }
            var fx = new Fx { rt = g.spot, t0 = Now, life = 1e6f }; fx.tick = (q, k) => MnWatch(g); _fxList.Add(fx); MnWatch(g); return g;
        }

        /// <summary>Sa place : sous ses sabots, au coin bas de la carte de son héros.</summary>
        private static Vector2 MnPost(MnGuard g, UnitW uw) => new Vector2(uw.root.anchoredPosition.x + g.side * (uw.w * 0.5f - 2f), -uw.root.anchoredPosition.y + uw.h * 0.5f + 3f);

        /// <summary>Un ange frappe : le mouton se jette devant la carte, prend le coup, perd sa laine et s'envole. C'était prévu.</summary>
        private void SheepLeaps(Deck.Authority.EventLine l, float at)
        {
            if (!_flock.TryGetValue(l.targetId, out MnGuard g) || g.spot == null || g.thrown) return; g.hitAt = at; g.goneAt = -1f; g.amount = l.amount;
            At(Mathf.Max(Now, at - FlockLeap), () => Sfx.Play("mini_manon_bele", 0.9f, 1.06f));
        }

        private void MnWatch(MnGuard g)
        {
            if (g.spot == null) return; float now = Now; MnSheep b = g.sheep; bool known = _unitsById.TryGetValue(g.hero, out UnitW uw) && uw.root != null; if (g.enters >= 0f && now < g.enters) { g.group.alpha = 0f; return; }
            if (g.goneAt >= 0f && !g.thrown) { g.group.alpha = 1f - Mathf.Clamp01((now - g.goneAt) / 0.4f); if (now > g.goneAt + 0.4f) { DestroyNow(g.spot.gameObject); g.spot = null; } return; }
            if (known && !g.thrown) { Vector2 post = MnPost(g, uw); float dt = Mathf.Min(0.1f, Time.unscaledDeltaTime); g.x = g.here && Mathf.Abs(post.x - g.x) > 60f ? Mathf.MoveTowards(g.x, post.x, 620f * dt) : post.x; g.y = post.y; g.fall = Mathf.MoveTowards(g.fall, uw.fallen ? 1f : 0f, dt / 0.3f); }
            g.group.alpha = 1f - g.fall; float leap = g.hitAt < 0f ? -1f : 1f - (g.hitAt - now) / FlockLeap;

            // le coup : il est devant la carte
            if (leap >= 1f && !g.thrown)
            {
                g.thrown = true; DebugSheepHits++; b.shorn = true; g.thrownFrom = known ? new Vector2(g.x - g.side * uw.w * 0.5f, g.y - uw.h * 0.42f) : new Vector2(g.x, g.y - 150f * b.size); Sfx.Play("mini_manon_touffe", 1f); FamNumber(g.thrownFrom, "-" + g.amount, UiKit.Red); CuShow(g.shade, false);
                float big = known ? Mathf.Clamp(uw.w / 245f, 0.66f, 1f) : 0.66f; RectTransform cry = CuPoint("Cri du mouton", _fx, g.thrownFrom.x, g.thrownFrom.y - (known ? uw.h * 0.54f : 160f)); ToyPiece(cry, Mn("eclat"), -145f * big, -104f * big, 290f * big, 208f * big); LiveFit(FairTxt(cry, "C'ÉTAIT PRÉVU !", -92f * big, -46f * big, 184f * big, 92f * big, 34f * big, UiKit.Ink), 11f); var says = new Fx { rt = cry, t0 = now, life = 1.5f }; says.tick = (q, k) => { if (cry == null) return; cry.localScale = Vector3.one * SeBounce(k / 0.22f) * Mathf.Clamp01((1.5f - k) / 0.15f); LiveTurn(cry, -6f + 4f * Mathf.Sin(k * 24f) * Mathf.Clamp01(1f - k / 0.5f)); }; _fxList.Add(says); says.tick(says, 0f);
            }
            if (g.thrown)
            {
                // il tourne sur lui-même et passe par-dessus la page ; sa casquette continue toute seule, sa laine reste en l'air
                float t = now - g.hitAt, turn = -760f * t, a = turn * Mathf.Deg2Rad, r = 150f * b.size; if (t > FlockFlight) { DestroyNow(g.spot.gameObject); g.spot = null; return; }
                Vector2 mid = g.thrownFrom + new Vector2(-330f * t, -820f * t + 1500f * t * t); LivePut(g.spot, mid.x, mid.y); b.at = new Vector2(-r * Mathf.Sin(a), r * Mathf.Cos(a)); MnGraze(b, now, 2, turn, 0f, false); if (b.cap != null) { LivePut(b.cap, 260f * t, -263f - 620f * t); LiveTurn(b.cap, 180f + 900f * t); }
                for (int i = 0; i < g.tuft.Length; i++) { Image q = g.tuft[i]; if (q == null) continue; float k = t / 0.9f; CuShow(q, k < 1f); if (k >= 1f) continue; float away = 60f + 190f * (1f - Mathf.Pow(1f - k, 2f)); Vector2 p = g.thrownFrom - mid + new Vector2(away * Mathf.Cos(0.5f + i * 1.7f), away * 0.6f * Mathf.Sin(0.5f + i * 1.7f) - 60f * k + 120f * k * k); LivePut(q, p.x, p.y); LiveTurn(q, i * 80f + 200f * k); LiveShow(q, Mathf.Clamp01((1f - k) / 0.35f)); }
                return;
            }

            float hop = 0f, x = g.x, y = g.y, lean = 0f; int pose = 0;
            if (!g.here)
            {
                float u = Mathf.Clamp01((now - g.enters) / (g.lands - g.enters)); x = Mathf.Lerp(-80f, g.x, u); hop = 46f * Mathf.Abs(Mathf.Sin(u * g.hops * Mathf.PI)); lean = 7f; if (u >= 1f) { g.here = true; b.changedAt = now; Sfx.Play("mini_manon_bele", 0.45f, 0.9f + 0.08f * (g.hero % 4)); }
            }
            else if (leap > 0f) { x = Mathf.Lerp(g.x, g.x - g.side * (known ? uw.w * 0.5f : 0f), leap); y = g.y - (known ? uw.h * 0.42f - 150f * b.size : 0f) * EtSmooth(leap); hop = 60f * Mathf.Sin(leap * Mathf.PI); pose = 7; }
            else if (now < g.lands + 0.5f) pose = 2;
            else if (now >= _dimFrom && now < _dimTo) { pose = 5; lean = 1.6f * Mathf.Sin(now * 47f); }   // les anges jouent : il ne bouge plus, il tremble
            else { float beat = now / 6.5f + b.phase; int n = Mathf.FloorToInt(beat); if ((beat - n) * 6.5f < 1.1f) pose = MnIdle[n & 3]; }
            LivePut(g.spot, x, y); b.at = Vector2.zero; MnGraze(b, now, pose, lean, hop, false); if (g.shade != null) { g.shade.transform.localScale = Vector3.one * (1f - hop / 110f); LiveShow(g.shade, 0.45f * (1f - Mathf.Clamp01(leap))); }
        }
    }
}
