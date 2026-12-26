using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// Le mini-jeu du lot 16 : MAnon, une parodie des complotistes et de leur prophète d'une seule lettre. Un meeting, la nuit : l'écran géant donne un ordre, tout le troupeau
    /// obéit, et la table aussi, dans ses costumes de laine… sauf quand la signature est un W. Celui qui la voit la lit sur le pupitre ; les autres n'y ont qu'un pli fermé.
    /// Tout le gros du dessin tient en une scène (MnSet), que la consigne et la partie font bouger (MnFlock, MnAct). À la fin (MnStorm), la caméra monte vers le ciel, il tombe
    /// une goutte, et le M bascule : c'est un W, et le troupeau retourne ses casquettes.
    /// Règles : LiveManon. Les images : Docs/maquette-vfx/minijeux16.js.
    /// </summary>
    public sealed partial class CombatScreen
    {
        // ================================================================== MANON

        // les boulons de l'enseigne (elle bascule autour) et sa taille ; les pieds des héros et leur taille ; le milieu du pupitre ; de combien la caméra monte à la fin
        private const float MnBoltX = 960f, MnBoltY = 250f, MnSign = 0.74f, MnFeet = 984f, MnBig = 0.86f, MnDeskX = 1716f, MnDeskY = 812f, MnTilt = 150f;
        // la toile de l'écran géant
        private const float MnWallX = 560f, MnWallY = 274f, MnWallW = 800f, MnWallH = 296f;
        private const int MnGoal = 7;   // l'ampoule qu'il faut allumer : LiveManon.Win
        private static readonly Color MnBlue = UiKit.Hex(0x2c57a6), MnGreen = UiKit.Hex(0x5f9a58), MnRed = UiKit.Hex(0xc2412b);

        /// <summary>Les ordres de M (LiveManon.Patte, Bele…) : ce qu'il dit, pourquoi, ce que fait ma main, et la petite souris.</summary>
        private static readonly string[,] MnSays =
        {
            { "LEVEZ LA PATTE !", "Ils savent pourquoi.", "Garde le clic enfoncé.", "t" },
            { "BÊLEZ !", "Les antennes vous entendent.", "Clique quatre fois.", "g" },
            { "NE BOUGEZ PLUS !", "C'est vous qu'on filme.", "Ne touche plus à ta souris.", "n" },
            { "REGARDEZ LE CIEL !", "Ce ne sont pas des nuages.", "Monte ta souris tout en haut.", "m" },
            { "SUIVEZ LE LAPIN BLANC !", "Il connaît la sortie.", "Garde ta souris sur le lapin.", "m" },
            { "FAITES TREIZE !", "M est la treizième lettre.", "Treize clics à vous tous, pas un de plus.", "g" },
            { "MONTREZ LE TRAÎTRE !", "N'importe lequel.", "Clique sur quelqu'un.", "g" },
            { "FERMEZ LES YEUX !", "Pour mieux voir.", "Garde le clic enfoncé.", "t" }
        };
        private static readonly string[] MnTrue = { "M est content.", "C'était prévu.", "Tout se tient.", "Rien n'arrive par hasard.", "M avait raison." };
        private static readonly string[] MnFalse = { "C'était prévu aussi.", "M n'a jamais dit ça.", "Bien imité.", "Le troupeau, lui, a obéi.", "La tondeuse passe." };
        /// <summary>La pose du troupeau pour chaque ordre (0 il attend, 1 la patte, 2 il bêle, 3 le ciel, 4 les yeux, 5 figé, 6 il montre, 7 il adore).</summary>
        private static readonly int[] MnPose = { 1, 2, 5, 3, 0, 0, 6, 4 };

        private static string Mn(string piece) => "mini_manon_" + piece;
        private static float MnBulbX(int i) => i < 5 ? 560f + 56f * i : 1136f + 56f * (i - 5);
        private static float MnHeroX(int seat, int all) => all <= 3 ? 480f + 420f * seat : 390f + 340f * seat;
        private static void MnSee(Component c, bool on) { if (c != null && c.gameObject.activeSelf != on) c.gameObject.SetActive(on); }
        private static void MnWrite(TextMeshProUGUI t, string s) { if (t != null && t.text != s) t.text = s; }

        private sealed class MnSheep { public RectTransform root, body; public Image coat, cap; public Vector2 at; public float size, phase, wait, changedAt = -9f, flip; public int pose = -1, rank, side; public bool black, shorn, bare; }

        /// <summary>Un héros dans son costume. body : tout ce qui saute et penche ; flip : sa casquette retournée, de 0 à 1.</summary>
        private sealed class MnHero
        {
            public string name; public RectTransform root, body, neck, cry, mark; public Image suit, cap, clip, vote; public readonly Image[] arm = new Image[2], tuft = new Image[3]; public readonly float[] turn = { -14f, -14f }, reach = { 1f, 1f };
            public RectTransform baa; public LiveStroke disc, sign; public Vector2 at, voteAt; public float phase, flip, hopAt = -9f, baaAt = -9f, cryAt = -9f, hurtAt = -9f, markAt = -9f; public int wool, bare = -1, heard;
        }

        /// <summary>L'écran géant : la mire quand il ne dit rien, l'ordre, puis la signature montrée à tous.</summary>
        private sealed class MnBoard { public RectTransform root, order, told, wool; public RawImage rest; public TextMeshProUGUI big, why, how, title, note; public Image mouse, clip; }

        private sealed class MnField
        {
            public RectTransform stage, sign, ram, over; public Vector2 home; public Image halo, veil, ramPic, rabbit, camera, clip; public readonly Image[] frame = new Image[2], lamp = new Image[3], bulb = new Image[F.LiveManon.Orders], fluff = new Image[6]; public Image goal;
            public readonly int[] bulbKind = new int[F.LiveManon.Orders]; public readonly float[] bulbAt = new float[F.LiveManon.Orders], fluffAt = new float[6]; public readonly Vector2[] fluffFrom = new Vector2[6]; public int fluffs; public RectTransform[] cloud; public Image storm, drop, nail;
            public List<MnSheep> flock = new List<MnSheep>(); public MnHero[] hero; public MnBoard board = new MnBoard(); public float cameraIn, skyIn, sweepAt = -9f; public int sweepTo;
        }

        // ------------------------------------------------------------------ on monte le meeting

        private MnSheep MnLamb(RectTransform parent, float x, float y, float size, int n, bool black)
        {
            var b = new MnSheep { size = size, at = new Vector2(x, y + 150f * size), phase = n * 1.9f, wait = 0.16f + 0.075f * (n * 5 % 9), black = black, rank = black ? 99 : (n * 5 + 3) % 12, side = n % 2 };   // at : sous ses sabots
            b.root = CuPoint(black ? "Mouton noir" : "Mouton", parent, b.at.x, b.at.y); b.root.localScale = Vector3.one * size; b.body = CuPoint("Corps", b.root); b.coat = ToyPiece(b.body, Mn((black ? "noir_" : "mouton_") + "0"), -120f, -300f, 240, 300, 0.5f, 1f);
            if (!black) { b.cap = ToyPiece(b.body, Mn(n % 3 == 1 ? "casquette_1" : "casquette_0"), -65.6f, -312.2f, 131.2f, 98.4f); if (b.cap != null) LivePut(b.cap, 0f, -263f); }
            return b;
        }

        private MnHero MnActor(MnField g, RectTransform stage, string name, float x, int seat)
        {
            var h = new MnHero { name = name, at = new Vector2(x, MnFeet), phase = seat * 1.3f, voteAt = new Vector2(x, MnFeet - 110f) }; h.root = CuPoint("Héros", stage, x, MnFeet); h.root.localScale = Vector3.one * MnBig; h.body = CuPoint("Corps", h.root);
            // depuis ses pieds : le trou de la cagoule est 212 plus haut, les épaules 134 plus haut
            h.suit = ToyPiece(h.body, Mn("costume_0"), -130f, -320f, 260, 320, 0.5f, 1f); h.neck = CuPoint("Tête", h.body, 0f, -212f); ToyPiece(h.neck, Mn("tete_" + name), -83f, -83f, 166, 166); h.cap = ToyPiece(h.body, Mn("casquette_0"), -73.5f, -361f, 147, 110);
            for (int k = 0; k < 2; k++) h.arm[k] = ToyPiece(h.body, Mn("manche_0"), (k == 0 ? -64f : 64f) - 42f, -160f, 84, 190, 0.5f, 26f / 190f);
            return h;
        }

        /// <summary>Ce qui passe devant un héros : sa touffe qui vole, la tondeuse, sa voix, et la pastille qui dit s'il a bien fait.</summary>
        private void MnFront(MnField g, MnHero h)
        {
            for (int i = 0; i < 3; i++) { h.tuft[i] = ToyPiece(g.over, Mn("touffe"), 0, 0, 110, 90); CuShow(h.tuft[i], false); }
            h.vote = ToyPiece(g.over, "lien_rond_" + h.name, 0, 0, 62, 62); CuShow(h.vote, false); h.clip = ToyPiece(g.over, Mn("tondeuse"), 0, 0, 100, 176, 0.5f, 0.1f); CuShow(h.clip, false);
            float side = h.at.x > 1290f ? -98f : 98f;   // à droite de la tête, sauf le dernier : le pupitre est tout près
            h.cry = CuPoint("Cri", g.over, h.at.x + side, 654f); Image burst = ToyPiece(h.cry, Mn("eclat"), -128f, -103f, 256, 207); if (burst != null) burst.color = MnRed; LiveFit(FairTxt(h.cry, "UN FAUX !", -80f, -48f, 160, 96, 44, UiKit.Cream), 16f); h.cry.gameObject.SetActive(false);
            h.baa = CuPoint("Bêlement", g.over, h.at.x - 96f, 650f); ToyPiece(h.baa, Mn("eclat"), -104f, -84f, 208, 168); LiveFit(FairTxt(h.baa, "BÊÊÊ !", -60f, -28f, 120, 56, 30, UiKit.Ink), 14f, true); h.baa.gameObject.SetActive(false);
            h.mark = CuPoint("Verdict", g.over, h.at.x + 78f, 896f); LiveInk(h.mark, "Bord", 54f, UiKit.Ink, 0f, 0f).Clear().Dot(0f, 0f, true).Done(); h.disc = LiveInk(h.mark, "Pastille", 43f, MnGreen, 0f, 0f); h.disc.Clear().Dot(0f, 0f, true).Done(); h.sign = LiveInk(h.mark, "Signe", 8f, UiKit.Cream, 0f, 0f); h.mark.gameObject.SetActive(false);
        }

        /// <summary>Tout le meeting, du ciel vers le devant. Le décor entre dans la scène : à la fin elle descend tout entière, et le haut du ciel est son reflet.</summary>
        private MnField MnSet(RectTransform world, IReadOnlyList<string> hero)
        {
            RectTransform stage = CuStage(world); var g = new MnField { stage = stage, home = stage.anchoredPosition, hero = new MnHero[hero.Count] };
            Transform back = world.Find("Décor mini_manon"); if (back != null) back.SetParent(stage, false); const float more = MnTilt + 40f; RawImage above = LiveDecor(stage, "mini_manon", StageW, more, LiveNight); PlaceTL(above.rectTransform, 0f, -more, StageW, more); above.uvRect = new Rect(0f, 1f, 1f, -more / StageH);
            g.veil = FairBox(stage, -60f, -more, StageW + 120f, StageH + more, UiKit.Hex(0x0b1030), "Nuit"); LiveShow(g.veil, 0f);

            // ce qui pend au-dessus de la scène, comme la lune : des nuages qui n'en sont pas
            float[] cloudX = { 330f, 716f, 1300f, 1590f }; g.cloud = cloudX.Select((x, i) => { RectTransform c = CuPoint("Nuage", stage, x, -200f); for (int k = 0; k < 2; k++) FairBox(c, (k == 0 ? -46f : 44f) - 1.5f, -330f, 3, 300, new Color(0.93f, 0.9f, 0.8f, 0.5f), "Ficelle"); ToyPiece(c, Mn("nuage"), -96f, -63f, 192, 126); return c; }).ToArray();

            // l'enseigne, ses ampoules, le cadre et la toile
            g.halo = ToyPiece(stage, Mn("halo"), 656f, -144f, 608, 608); if (g.halo != null) { g.halo.color = UiKit.Ochre; LiveShow(g.halo, 0.3f); }
            for (int i = 0; i < 2; i++) g.frame[i] = ToyPiece(stage, Mn("cadre_" + i), 504f, 220f, 912, 404);
            for (int i = 0; i < g.bulb.Length; i++) { g.bulb[i] = ToyPiece(stage, Mn("ampoule_0"), MnBulbX(i) - 32f, 155.5f, 64, 81); if (g.bulb[i] != null) LiveTurn(g.bulb[i], 180f); g.bulbAt[i] = -9f; }
            g.goal = ToyPiece(stage, "etat_mouton", MnBulbX(MnGoal - 1) - 33f, 85f, 66, 66); MnScreen(g, LiveMask(stage, "Toile", MnWallX, MnWallY, MnWallW, MnWallH));
            g.sign = CuPoint("Enseigne", stage, MnBoltX, MnBoltY); g.sign.localScale = Vector3.one * MnSign; for (int i = 0; i < 3; i++) { g.lamp[i] = ToyPiece(g.sign, Mn("enseigne_" + i), -170f, -246f, 340, 270, 0.5f, 246f / 270f); CuShow(g.lamp[i], i == 0); }

            g.ram = CuPoint("Bélier", stage, 1700f, 676f); g.ram.localScale = Vector3.one * 0.84f; g.ramPic = ToyPiece(g.ram, Mn("belier_0"), -200f, -453.6f, 400, 470, 0.5f, 0.965f);

            // le troupeau : douze blancs et un noir, au bout du dernier rang ; devant, ils regardent entre les héros
            for (int i = 0; i < 9; i++) g.flock.Add(MnLamb(stage, 92f + 172f * i, 694f + 8f * (i % 2), 0.64f, i == 0 ? 0 : i - 1, i == 0)); float[] near = hero.Count <= 3 ? new[] { 120f, 306f, 690f, 1110f } : new[] { 205f, 560f, 900f, 1240f }; for (int i = 0; i < 4; i++) g.flock.Add(MnLamb(stage, near[i], 764f, 0.78f, 8 + i, false));
            ToyPiece(stage, Mn("barriere"), -20f, 782f, 1560, 126); for (int s = 0; s < hero.Count; s++) g.hero[s] = MnActor(g, stage, hero[s], MnHeroX(s, hero.Count), s);
            g.rabbit = ToyPiece(stage, Mn("lapin_0"), 0, 0, 186, 154); CuShow(g.rabbit, false); g.camera = ToyPiece(stage, Mn("camera"), 0, 0, 234, 203, 0.5f, 0f); CuShow(g.camera, false); g.clip = ToyPiece(stage, Mn("tondeuse"), 0, 0, 112, 198, 0.5f, 0.1f); CuShow(g.clip, false);
            for (int i = 0; i < g.fluff.Length; i++) { g.fluff[i] = ToyPiece(stage, Mn("touffe"), 0, 0, 78, 64); CuShow(g.fluff[i], false); g.fluffAt[i] = -9f; }
            g.over = CuPoint("Devant", stage); foreach (MnHero h in g.hero) MnFront(g, h);
            return g;
        }

        /// <summary>Ce que l'écran géant sait montrer. Repère : le coin haut gauche de la toile.</summary>
        private void MnScreen(MnField g, RectTransform wall)
        {
            MnBoard b = g.board; b.root = wall; FairBox(wall, 0f, 0f, MnWallW, MnWallH, UiKit.Hex(0xf0e0b8), "Toile"); b.order = CuPoint("Ordre", wall, 0f, MnWallH * 0.5f); b.told = CuPoint("Signature", wall, 0f, MnWallH * 0.5f); const float up = -MnWallH * 0.5f;
            LiveFit(FairTxt(b.order, "M A DIT :", 60f, up + 16f, 680, 46, 34, UiKit.Ink), 18f, true); b.big = LiveFit(FairTxt(b.order, "", 24f, up + 56f, 752, 92, 78, MnRed), 30f, true); b.why = LiveFit(FairTxt(b.order, "", 40f, up + 144f, 720, 42, 31, UiKit.Ink, false), 16f, true); b.why.fontStyle = FontStyles.Italic;
            b.mouse = Img(b.order, "souris_g", "Souris"); b.mouse.raycastTarget = false; PlaceTL(b.mouse.rectTransform, 0f, up + 192f, 45, 48); b.how = LiveFit(FairTxt(b.order, "", 0f, up + 194f, 600, 44, 31, UiKit.Ink), 16f, true);
            b.wool = LiveMask(b.order, "Laine", 20f, up + 244f, 760f, 48f); ToyPiece(b.wool, Mn("ruban"), 0f, 1f, 800, 46); b.clip = ToyPiece(b.order, Mn("tondeuse"), 0, 0, 58, 102, 0.5f, 0.1f); if (b.clip != null) LiveTurn(b.clip, -86f);
            b.title = LiveFit(FairTxt(b.told, "", 286f, up + 52f, 494, 96, 58, MnBlue), 26f, true); b.note = LiveFit(FairTxt(b.told, "", 292f, up + 146f, 482, 104, 34, UiKit.Ink, false), 18f); b.note.fontStyle = FontStyles.Italic;
            b.rest = LiveDecor(wall, "mini_manon_mire", MnWallW, MnWallH, UiKit.Hex(0xf0e0b8)); MnSee(b.order, false); MnSee(b.told, false);
        }

        // ------------------------------------------------------------------ le troupeau et les héros bougent

        private void MnGraze(MnSheep b, float now, int pose, float lean, float hop, bool left)
        {
            if (b.pose != pose || b.bare != b.shorn) { b.pose = pose; b.bare = b.shorn; b.changedAt = now; SeSwap(b.coat, Mn((b.black ? "noir_" : b.shorn ? "tondu_" : "mouton_") + pose)); }
            float pop = 0.08f * Mathf.Sin(Mathf.Clamp01((now - b.changedAt) / 0.2f) * Mathf.PI), alive = pose == 5 ? 0f : 1f, breath = alive * 0.013f * Mathf.Sin(now * 2.3f + b.phase), wide = 1f - 0.6f * pop - 0.5f * breath;   // figé, il ne respire même plus
            LivePut(b.root, b.at.x, b.at.y - hop); LiveTurn(b.body, lean + alive * 1.7f * Mathf.Sin(now * 1.5f + b.phase)); b.body.localScale = new Vector3(left ? -wide : wide, 1f + pop + breath, 1f); if (b.cap == null) return;
            CuShow(b.cap, pose != 3); LivePut(b.cap, pose == 6 ? -26f : 0f, -263f - (pose == 5 ? 6f : 0f) - 64f * Mathf.Sin(b.flip * Mathf.PI) + 4f * b.flip); LiveTurn(b.cap, 180f * EtSmooth(b.flip) + 3f * Mathf.Sin(b.phase * 3f));
        }

        /// <summary>Tout le troupeau. kind : l'ordre qu'il suit (-1 : aucun), depuis since secondes ; black : le mouton noir obéit aussi ; mood : 1 il adore, 2 il a peur ; beat : la mesure sur laquelle il saute.</summary>
        private void MnFlock(MnField g, float now, int kind, float since, bool black, int mood, float rabbit = 960f)
        {
            foreach (MnSheep b in g.flock)
            {
                int pose = 0; float hop = 0f, lean = 0f; bool left = false;
                if (kind >= 0 && (b.black ? black : since > b.wait))
                {
                    pose = MnPose[kind];
                    if (kind == F.LiveManon.Bele) hop = 13f * Mathf.Abs(Mathf.Sin(now * 5.4f + b.phase));
                    else if (kind == F.LiveManon.Patte) lean = 3f * Mathf.Sin(now * 4.5f + b.phase * 0.4f);
                    else if (kind == F.LiveManon.Lapin) { float d = rabbit - b.at.x; lean = 13f * Mathf.Clamp(d / 500f, -1f, 1f); hop = 40f * Mathf.Clamp01(1f - Mathf.Abs(d) / 280f); }   // une vague le suit
                    else if (kind == F.LiveManon.Treize) hop = 17f * Mathf.Max(0f, Mathf.Sin(now * 9.4f));
                    else if (kind == F.LiveManon.Traitre) left = b.side == 1;   // n'importe lequel
                }
                else if (mood == 1 && !b.black) { pose = 7; hop = 22f * Mathf.Abs(Mathf.Sin(now * Mathf.PI / 0.62f + 0.12f * b.rank)); }
                else if (mood == 2 && !b.black) pose = 5;
                MnGraze(b, now, pose, lean, hop, left);
            }
        }

        /// <summary>Un héros. pose : comme les moutons, et 8 : il montre à gauche.</summary>
        private void MnAct(MnHero h, float now, float dt, int pose, float lean)
        {
            float ease = 1f - Mathf.Exp(-17f * dt), hurt = now - h.hurtAt, shaken = hurt >= 0f && hurt < 0.7f ? 7f * (1f - hurt / 0.7f) * Mathf.Sin(now * 55f) : 0f, up = Mathf.Clamp01((now - h.hopAt) / 0.24f), hop = 30f * Mathf.Sin(up * Mathf.PI), alive = pose == 5 ? 0f : 1f;
            LivePut(h.body, shaken, -hop); LiveTurn(h.body, lean + alive * 1.2f * Mathf.Sin(now * 1.9f + h.phase)); float squash = 0.05f * Mathf.Sin(Mathf.Clamp01((now - h.hopAt - 0.2f) / 0.16f) * Mathf.PI) + alive * 0.008f * Mathf.Sin(now * 2.6f + h.phase); h.body.localScale = new Vector3(1f + squash, 1f - squash, 1f);
            for (int k = 0; k < 2; k++)
            {
                // les bras : le long du corps, la patte levée, sur les yeux (en passant par dehors), qui montre, écartés pour bêler, ou en l'air
                if (h.arm[k] == null) continue; float to = -14f, reach = 1f; if (pose == 1 && k == 1) { to = -149f; reach = 1.14f; } else if (pose == 4) { to = -206f; reach = 0.72f; } else if (pose == 6 && k == 1 || pose == 8 && k == 0) to = -93f; else if (pose == 7) to = -146f; else if (pose == 2) to = -58f;
                h.turn[k] = Mathf.Lerp(h.turn[k], to, ease); h.reach[k] = Mathf.Lerp(h.reach[k], reach, ease); float side = k == 0 ? -1f : 1f, wave = pose == 1 && k == 1 || pose == 7 ? 7f * Mathf.Sin(now * 8f + k) : 0f; LiveTurn(h.arm[k], side * (h.turn[k] + wave)); h.arm[k].transform.localScale = new Vector3(side, h.reach[k], 1f);
            }
            if (h.bare != h.wool) { h.bare = h.wool; SeSwap(h.suit, Mn("costume_" + Mathf.Clamp(h.wool, 0, 3))); for (int k = 0; k < 2; k++) SeSwap(h.arm[k], Mn(h.wool >= F.LiveManon.WoolMax ? "manche_1" : "manche_0")); }
            bool sky = pose == 3; LivePut(h.neck, sky ? -5f : 0f, sky ? -219f : -212f); LiveTurn(h.neck, sky ? -17f : pose == 2 ? 5f * Mathf.Sin(now * 21f) : 0f);
            if (h.cap != null) { LivePut(h.cap, sky ? -17f : 0f, (sky ? -301f : -306f) - 64f * Mathf.Sin(h.flip * Mathf.PI) + 6f * h.flip); LiveTurn(h.cap, 180f * EtSmooth(h.flip) + (sky ? -19f : 2f * Mathf.Sin(h.phase * 5f))); }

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

        /// <summary>L'enseigne qui clignote, le bélier qui prêche, les nuages qu'on descend, la caméra qui nous regarde, les ampoules des ordres passés.</summary>
        private void MnLights(MnField g, float now, float dt, int preach, bool sky, bool film, bool dark)
        {
            int blink = Mathf.FloorToInt(now * 2.6f) % 2; for (int i = 0; i < 2; i++) CuShow(g.frame[i], i == Mathf.FloorToInt(now * 4f) % 2); for (int i = 0; i < 3; i++) CuShow(g.lamp[i], dark ? i == 2 : i == blink); LiveShow(g.halo, dark ? 0f : 0.26f + 0.06f * Mathf.Sin(now * 5f));
            for (int i = 0; i < g.bulb.Length; i++) { if (g.bulb[i] == null) continue; float u = (now - g.bulbAt[i]) / 0.35f; bool pop = u >= 0f && u < 1f; g.bulb[i].transform.localScale = Vector3.one * (pop ? 1f + 0.55f * Mathf.Sin(u * Mathf.PI) : 1f); LiveTurn(g.bulb[i], 180f + (pop && g.bulbKind[i] == 2 ? 14f * Mathf.Sin(now * 70f) : 0f)); }
            if (g.goal != null) { bool won = g.bulbKind[MnGoal - 1] == 1; LivePut(g.goal, MnBulbX(MnGoal - 1), 118f - (won ? 11f * Mathf.Abs(Mathf.Sin(now * 5f)) : 0f)); }
            if (g.ramPic != null) { SeSwap(g.ramPic, Mn("belier_" + preach)); float beat = preach == 2 ? 26f : preach == 1 ? 9f : 6f; LiveTurn(g.ramPic, (preach == 2 ? 2.2f : 2.6f) * Mathf.Sin(now * beat)); g.ramPic.transform.localScale = new Vector3(1f, 1f + 0.012f * Mathf.Sin(now * beat * 1.7f), 1f); }
            g.skyIn = Mathf.MoveTowards(g.skyIn, sky ? 1f : 0f, dt / 0.45f); for (int i = 0; i < g.cloud.Length; i++) { RectTransform c = g.cloud[i]; MnSee(c, g.skyIn > 0f); if (g.skyIn > 0f) { LivePut(c, c.anchoredPosition.x, Mathf.LerpUnclamped(-90f, 128f + 16f * (i % 2), SeBounce(g.skyIn * 1.25f - 0.08f * i)) + 4f * Mathf.Sin(now * 2f + i)); LiveTurn(c, 3f * Mathf.Sin(now * 1.6f + i * 2f)); } }
            g.cameraIn = Mathf.MoveTowards(g.cameraIn, film ? 1f : 0f, dt / 0.5f); CuShow(g.camera, g.cameraIn > 0f); if (g.cameraIn > 0f && g.camera != null) { LivePut(g.camera, 404f, Mathf.Lerp(-170f, 62f, EtSmooth(g.cameraIn))); LiveTurn(g.camera, 15f * Mathf.Sin(now * 1.7f)); }
        }

        /// <summary>Les ampoules : une de plus à gauche pour un ordre réussi, une qui éclate à droite pour un raté.</summary>
        private void MnBulbs(MnField g, float at, IReadOnlyList<int> done, bool quiet)
        {
            int good = done.Count(d => d == 1), bad = done.Count - good; for (int i = 0; i < g.bulb.Length; i++) { int k = i < good ? 1 : i >= g.bulb.Length - bad ? 2 : 0; if (k == g.bulbKind[i]) continue; g.bulbKind[i] = k; SeSwap(g.bulb[i], Mn("ampoule_" + k)); if (!quiet) g.bulbAt[i] = at; }
        }

        /// <summary>La tondeuse passe sur le troupeau, de gauche à droite : trois moutons de moins à chaque faux.</summary>
        private void MnSweep(MnField g, float now)
        {
            float u = (now - g.sweepAt) / 1.05f, x = Mathf.Lerp(-140f, 1720f, u); bool on = u >= 0f && u < 1f; CuShow(g.clip, on); if (on) { LivePut(g.clip, x, 628f + 10f * Mathf.Sin(now * 31f)); LiveTurn(g.clip, 82f + 4f * Mathf.Sin(now * 90f)); }
            if (u >= 0f) foreach (MnSheep b in g.flock) if (!b.shorn && b.rank < g.sweepTo && (x > b.at.x || u >= 1f)) { b.shorn = true; int i = g.fluffs++ % g.fluff.Length; g.fluffAt[i] = now; g.fluffFrom[i] = new Vector2(b.at.x, b.at.y - 150f * b.size); }
            for (int i = 0; i < g.fluff.Length; i++) { Image t = g.fluff[i]; if (t == null) continue; float k = (now - g.fluffAt[i]) / 0.8f; bool show = k >= 0f && k < 1f; CuShow(t, show); if (!show) continue; LivePut(t, g.fluffFrom[i].x + 90f * k, g.fluffFrom[i].y - 190f * k + 210f * k * k); LiveTurn(t, 240f * k); LiveShow(t, Mathf.Clamp01((1f - k) / 0.3f)); }
        }

        // ------------------------------------------------------------------ la consigne

        /// <summary>À la consigne, la caméra se pousse vers la gauche pour laisser la place à la feuille. L'écran géant montre les deux signatures ; tout le monde répète ses gestes.</summary>
        private void MnTeaser(RectTransform world, F.FlowView f)
        {
            const float aside = 300f; List<string> hero = f.seats.OrderBy(s => s.player).Select(s => Deck.Authority.ArcanaAuthority.ToArcana(s.classId)).ToList(); MnField g = MnSet(world, hero); g.stage.anchoredPosition = g.home + new Vector2(-aside, 0f);
            RawImage beyond = LiveDecor(g.stage, "mini_manon", aside + 40f, StageH, LiveNight); PlaceTL(beyond.rectTransform, StageW, 0f, aside + 40f, StageH); beyond.uvRect = new Rect(1f, 0f, -(aside + 40f) / StageW, 1f); beyond.transform.SetSiblingIndex(1);
            CuShow(g.goal, false); if (g.board.rest != null) g.board.rest.enabled = false; RectTransform wall = g.board.root; LiveFit(FairTxt(wall, "L'ŒIL EST TOUJOURS EN HAUT", 30f, 8f, 740, 44, 32, UiKit.Ink), 16f, true);
            Image[] seal = { ToyPiece(wall, Mn("cachet_1"), 214f - 90f, 54f, 180, 180), ToyPiece(wall, Mn("cachet_2"), 586f - 90f, 54f, 180, 180) }; LiveFit(FairTxt(wall, "VRAI : OBÉIS !", 24f, 238f, 366, 50, 30, MnBlue), 14f, true); LiveFit(FairTxt(wall, "FAUX : SURTOUT PAS !", 408f, 238f, 370, 50, 30, MnRed), 14f, true); FairBox(wall, 398.5f, 60f, 3, 220, new Color(0.08f, 0.07f, 0.1f, 0.35f), "Trait");
            int[] shown = { F.LiveManon.Patte, F.LiveManon.Bele, F.LiveManon.Ciel, F.LiveManon.Traitre, F.LiveManon.Yeux, F.LiveManon.Fige }; float first = -1f; int last = -1; const float each = 3.2f;
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return; if (first < 0f) first = now; float dt = Mathf.Min(0.1f, Time.unscaledDeltaTime), t = now - first; int n = Mathf.FloorToInt(t / each); float u = t - n * each; int kind = u < 2.3f ? shown[n % shown.Length] : -1; if (n != last) { last = n; if (shown[n % shown.Length] == F.LiveManon.Bele) foreach (MnHero h in g.hero) h.baaAt = now + 0.5f + 0.2f * h.phase; }
                MnFlock(g, now, kind, u, true, 0); for (int s = 0; s < g.hero.Length; s++) { bool obeys = kind >= 0 && u > 0.35f + 0.13f * s; int pose = !obeys ? 0 : kind == F.LiveManon.Traitre && s == g.hero.Length - 1 ? 8 : MnPose[kind]; MnAct(g.hero[s], now, dt, pose, 0f); }
                MnLights(g, now, dt, 0, kind == F.LiveManon.Ciel, kind == F.LiveManon.Fige, false); for (int i = 0; i < 2; i++) if (seal[i] != null) LiveTurn(seal[i], 24f * Mathf.Sin(now * 1.1f + i * 0.5f));
            });
        }

        // ------------------------------------------------------------------ la partie

        /// <summary>Le héros sous la souris, -1 : aucun, ou moi.</summary>
        private static int MnUnder(int all, int mine, float x, float y) { for (int s = 0; s < all; s++) if (s != mine && Mathf.Abs(x - MnHeroX(s, all)) < 128f && y > 640f && y < LiveStripY) return s; return -1; }

        /// <summary>Tests : le milieu d'un héros, à l'écran.</summary>
        public Vector2 DebugManonHero(int seat) => new Vector2(MnHeroX(seat, _lv != null ? Mathf.Max(3, _lv.manon.does.Count) : 4), 850f);

        private void MnBuild(RectTransform world, RectTransform top, F.FlowView f)
        {
            List<F.SeatV> seats = f.seats.OrderBy(s => s.player).ToList(); int all = seats.Count, mine = Mathf.Clamp(_v != null ? _v.playerId : 0, 0, all - 1); bool devil = !string.IsNullOrEmpty(f.live.whisper);   // le souffle de Melchisedec n'est que pour lui
            MnField g = MnSet(world, seats.Select(s => Deck.Authority.ArcanaAuthority.ToArcana(s.classId)).ToList()); MnBoard b = g.board; MnHero me = g.hero[mine];

            // ---- le pupitre : la lettre ouverte, ou le pli fermé ; ce qu'il faut en faire ; et la signature, qui part de là pour se coller sur l'écran géant
            RectTransform desk = CuPoint("Pupitre", g.stage, MnDeskX, MnDeskY); Image letter = ToyPiece(desk, Mn("lettre"), -139.5f, -164f, 279, 328), fold = ToyPiece(desk, Mn("pli"), -139.5f, -102f, 279, 205); RectTransform say = CuPoint("Consigne", g.stage, MnDeskX, 604f); Image strip = FairBox(say, -196f, -44f, 392, 88, UiKit.Ochre, "Papier"); UiKit.InkOutline(strip.gameObject, 4f); TextMeshProUGUI words = LiveFit(FairTxt(say, "", -184f, -40f, 368, 80, 26, UiKit.Ink), 15f);
            Image seal = ToyPiece(g.stage, Mn("cachet_1"), 0, 0, 260, 260), board = ToyPiece(g.stage, Mn("pancarte"), 0, 0, 104, 130, 0.5f, 0f); CuShow(seal, false); CuShow(board, false);
            // ---- à moi : l'étiquette sous mes pattes dit si j'obéis ; autour du lapin, un anneau se remplit tant que ma souris le suit. Sous la bande de la table, le noir : à la fin, la scène y descend
            FairBox(top, -40f, LiveStripY, StageW + 80f, 136f, LiveNight, "Sous la bande"); Image tag = FairBox(g.over, me.at.x - 78f, MnFeet - 38f, 156, 34, UiKit.Ochre, "Toi"); UiKit.InkOutline(tag.gameObject, 3f); TextMeshProUGUI tagText = LiveFit(FairTxt(tag.transform, "TOI", 4, 0, 148, 34, 23, UiKit.Ink), 10f, true); LiveStroke track = LiveInk(top, "Anneau", 12f, new Color(0.05f, 0.04f, 0.07f, 0.6f)), ring = LiveInk(top, "Anneau plein", 9f, UiKit.Ochre);
            TextMeshProUGUI end = LiveFit(FairTxt(b.root, "", 30f, 172f, 740, 68, 54, MnRed), 24f, true), after = LiveFit(FairTxt(b.root, "", 40f, 238f, 720, 50, 30, UiKit.Ink, false), 15f, true); after.fontStyle = FontStyles.Italic; end.enabled = after.enabled = false; System.Action<float, float> finale = null;

            int no = -9, phase = -9, flown = 0; float since = 0f, phaseAt = 0f, sealTurn = 0f, overAt = -1f, hopSound = -9f; bool first = true; int[] heard = new int[all], bleats = new int[all];
            _mapAnim.Add((now, st) =>
            {
                if (_lv == null || world == null) return; F.ManonV m = _lv.manon; if (m.does.Count < all || m.wool.Count < all || m.count.Count < all || m.wrong.Count < all) return; bool play = _liveT >= 0f && !_lv.over; float dt = Mathf.Min(0.1f, Time.unscaledDeltaTime); since = play ? Mathf.Clamp(Time.unscaledTime - LiveLink.At, 0f, 0.25f) : 0f;
                int kind = m.phase > 0 ? m.kind : -1; bool ask = m.phase == 1, told = m.phase == 2, fake = m.seal == 2; float left = Mathf.Max(0f, m.left - since), gone = m.window - left;

                // ---- l'hôte passe à la suite
                if (first) { MnBulbs(g, now, m.done, true); foreach (MnSheep q in g.flock) q.shorn = q.rank < 3 * m.shorn; for (int s = 0; s < all; s++) { g.hero[s].wool = m.wool[s]; bleats[s] = m.count[s]; } foreach (F.LiveBarkV k in _lv.barks) if (k.seat >= 0 && k.seat < all) heard[k.seat] = k.serial; }
                if (m.no != no || m.phase != phase)
                {
                    phaseAt = first ? now - gone : now; no = m.no; phase = m.phase;
                    if (ask)
                    {
                        MnWrite(b.big, MnSays[kind, 0]); MnWrite(b.why, MnSays[kind, 1]); MnWrite(b.how, MnSays[kind, 2]); SeSwap(b.mouse, "souris_" + MnSays[kind, 3]); float wide = Mathf.Min(600f, b.how.Measure(MnSays[kind, 2]).x + 8f), x = 400f - (wide + 56f) * 0.5f; LivePut(b.mouse, x + 22f, 68f); LivePut(b.how, x + 56f + 300f, 68f); b.how.alignment = TextAlignmentOptions.MidlineLeft;
                        for (int s = 0; s < all; s++) bleats[s] = 0; flown = 0;
                        if (!first) { Sfx.Play("mini_manon_ordre", 0.7f); Sfx.Play("mini_manon_lettre", m.mine ? 0.9f : 0.4f, m.mine ? 1f : 0.9f, 0.12f); }
                        if (!first) { if (kind == F.LiveManon.Bele) Sfx.Play("mini_manon_troupeau", 0.55f, 1f, 0.55f); else if (kind == F.LiveManon.Fige) Sfx.Play("mini_manon_camera", 0.7f, 1f, 0.2f); else if (kind != F.LiveManon.Lapin && kind != F.LiveManon.Treize) Sfx.Play("mini_manon_patte", 0.6f, 0.9f, 0.45f); }
                    }
                    else if (told)
                    {
                        // la signature se colle sur l'écran géant ; la tondeuse passe ; une ampoule s'allume, ou éclate
                        int wrongs = m.wrong.Count(w => w == 1), pick = Mathf.Abs(no * 3 + _lv.serial) % 5; bool ok = m.done.Count > 0 && m.done[m.done.Count - 1] == 1; MnWrite(b.title, fake ? "C'ÉTAIT UN FAUX !" : "C'ÉTAIT BIEN M !"); b.title.color = fake ? MnRed : MnBlue;
                        MnWrite(b.note, kind == F.LiveManon.Treize ? m.total + (m.total > 1 ? " coups de sabot." : " coup de sabot.") : ok ? (fake ? MnFalse : MnTrue)[pick] : fake ? "Et quelqu'un le savait." : "M est déçu. Il l'avait prévu.");
                        MnBulbs(g, now + 0.5f, m.done, first); g.sweepTo = 3 * m.shorn; if (fake && !first) g.sweepAt = now + 0.45f;
                        if (!first)
                        {
                            Sfx.Play("mini_manon_cachet", 0.85f, 1f, 0.2f); Sfx.Play(fake ? "mini_manon_faux" : "mini_manon_vrai", 0.62f, 1f, 0.42f); if (!ok) Sfx.Play("mini_manon_casse", 0.8f, 1f, 0.5f); if (fake || wrongs > 0) Sfx.Play("mini_manon_tonte", 0.6f, 1f, 0.45f);
                            for (int s = 0; s < all; s++) { MnMark(g.hero[s], m.wrong[s] == 1, now + 0.3f + 0.06f * s); if (m.wrong[s] == 1) { g.hero[s].hurtAt = now + 0.5f; Sfx.Play("mini_manon_touffe", s == mine ? 0.9f : 0.5f, 0.95f + 0.05f * s, 0.65f); } }
                        }
                    }
                }
                for (int s = 0; s < all; s++) if (m.wool[s] > g.hero[s].wool && now > g.hero[s].hurtAt + 0.18f) { g.hero[s].wool = m.wool[s]; if (s == mine) LiveShake(8f); if (m.wool[s] >= F.LiveManon.WoolMax) LivePop(g.hero[s].at.x, 640f, "TONDU !", MnRed, 520f); }   // sa laine tombe quand la tondeuse est sur lui
                foreach (F.LiveBarkV k in _lv.barks) if (k.seat >= 0 && k.seat < all && k.serial > heard[k.seat]) { heard[k.seat] = k.serial; g.hero[k.seat].cryAt = now; }

                // ---- ma souris
                int over = play && ask && kind == F.LiveManon.Traitre ? MnUnder(all, mine, _fairMx, _fairMy) : -1;
                if (play && _liveRight) _liveAct = F.LiveManon.Cry;
                else if (play && ask && _fairClick)
                {
                    if (kind == F.LiveManon.Bele) { _liveAct = F.LiveManon.Tap; me.baaAt = me.hopAt = now; Sfx.Play("mini_manon_bele", 0.8f, 0.88f + 0.09f * mine); }
                    else if (kind == F.LiveManon.Treize) { _liveAct = F.LiveManon.Tap; me.hopAt = now; Sfx.Play("mini_manon_sabot", 0.9f); }
                    else if (kind == F.LiveManon.Traitre) { _liveAct = over >= 0 ? F.LiveManon.Point + over : F.LiveManon.Drop; if (over >= 0) Sfx.Play("mini_manon_patte", 0.8f, 1.1f); }
                    else if (kind == F.LiveManon.Patte || kind == F.LiveManon.Yeux) Sfx.Play("mini_manon_patte", 0.7f);
                }
                if (ask && kind == F.LiveManon.Bele) for (int s = 0; s < all; s++) if (m.count[s] > bleats[s]) { if (s != mine) { g.hero[s].baaAt = g.hero[s].hopAt = now; Sfx.Play("mini_manon_bele", 0.35f, 0.88f + 0.09f * s); } bleats[s] = m.count[s]; }

                // ---- le lapin
                F.ManonV was = _lvOld != null && _lvOld.manon.no == m.no && _lvOld.manon.phase == m.phase ? _lvOld.manon : m; float lx = Mathf.Lerp(was.lx, m.lx, _lvK), ly = Mathf.Lerp(was.ly, m.ly, _lvK); bool runs = ask && kind == F.LiveManon.Lapin; CuShow(g.rabbit, runs || kind == F.LiveManon.Lapin && told && now - phaseAt < 0.4f);
                if (runs && g.rabbit != null) { float high = (F.LiveManon.Ground - ly) / 105f; SeSwap(g.rabbit, Mn(high > 0.35f ? "lapin_1" : "lapin_0")); LivePut(g.rabbit, lx, ly); if (Mathf.Abs(m.lx - was.lx) > 0.5f) g.rabbit.transform.localScale = new Vector3(m.lx > was.lx ? 1f : -1f, 1f, 1f); LiveTurn(g.rabbit, 0f); if (high < 0.2f && now - hopSound > 0.3f) { hopSound = now; Sfx.Play("mini_manon_lapin", 0.4f); } }
                else if (g.rabbit != null && g.rabbit.enabled) { float k = now - phaseAt; LivePut(g.rabbit, g.rabbit.rectTransform.anchoredPosition.x, 700f + 1500f * k * k); LiveTurn(g.rabbit, 60f * k); }   // il connaît la sortie : c'est un trou

                // ---- le troupeau, puis chacun de nous
                MnFlock(g, now, ask ? kind : told && now - phaseAt < 0.5f ? kind : -1, ask ? gone : 9f, m.black == 1, told && !fake && m.done.Count > 0 && m.done[m.done.Count - 1] == 1 ? 1 : told ? 2 : 0, lx); MnSweep(g, now);
                for (int s = 0; s < all; s++)
                {
                    MnHero h = g.hero[s]; bool does = m.does[s] == 1, mineNow = s == mine && play; int pose = 0; float lean = 0f; if (mineNow && ask) { if (kind == F.LiveManon.Patte || kind == F.LiveManon.Yeux) does = _fairHeld; else if (kind == F.LiveManon.Ciel) does = _fairMy < F.LiveManon.Sky; }   // les miens tout de suite, sans attendre l'hôte
                    if (ask && does) { pose = kind == F.LiveManon.Lapin || kind == F.LiveManon.Treize ? 0 : MnPose[kind]; if (kind == F.LiveManon.Traitre) pose = m.count[s] > s ? 6 : 8; else if (kind == F.LiveManon.Lapin) lean = 10f * Mathf.Clamp((lx - h.at.x) / 400f, -1f, 1f); }
                    else if (ask && kind == F.LiveManon.Bele && now - h.baaAt < 0.3f) pose = 2;
                    if (!_lv.over) MnAct(h, now, dt, pose, lean);
                    // qui montre qui : le portrait de celui qui montre se pose sur l'autre
                    int to = kind == F.LiveManon.Traitre ? m.count[s] : -1; CuShow(h.vote, to >= 0 && to < all); if (h.vote == null || to < 0 || to >= all) { h.voteAt = h.at + new Vector2(0f, -110f); continue; }
                    int rank = 0, votes = 0; for (int k = 0; k < all; k++) if (m.count[k] == to) { if (k < s) rank++; votes++; } h.voteAt = Vector2.Lerp(h.voteAt, new Vector2(g.hero[to].at.x + (rank - (votes - 1) * 0.5f) * 56f, MnFeet - 112f), 1f - Mathf.Exp(-14f * dt)); LivePut(h.vote, h.voteAt.x, h.voteAt.y);
                }
                CuShow(board, m.marked >= 0 && m.marked < all && !(told && kind == F.LiveManon.Traitre && now - phaseAt < 0.6f)); if (board != null && board.enabled) { if (flown == 0 && told && kind == F.LiveManon.Traitre && !first) { flown = 1; Sfx.Play("mini_manon_pancarte", 0.8f); } LivePut(board, g.hero[m.marked].at.x, 536f + 5f * Mathf.Sin(now * 2.4f)); LiveTurn(board, 4f * Mathf.Sin(now * 1.7f)); }

                // ---- l'écran géant
                float open = Mathf.Clamp01((now - phaseAt) / 0.12f); MnSee(b.order, ask && !_lv.over); MnSee(b.told, told && !_lv.over); if (b.rest != null) b.rest.enabled = !ask && !told && !_lv.over; b.order.localScale = b.told.localScale = new Vector3(1f, 0.04f + 0.96f * open, 1f);
                if (ask) { b.big.transform.localScale = Vector3.one * (1f + 0.22f * Mathf.Clamp01(1f - (now - phaseAt) / 0.3f)); float part = m.window > 0f ? left / m.window : 0f, wide = 760f * part, late = left < 1.2f ? 2.5f * Mathf.Sin(now * 60f) : 0f; b.wool.sizeDelta = new Vector2(Mathf.Max(1f, wide), 48f); LivePut(b.wool, 20f + wide * 0.5f, 120f); if (b.clip != null) LivePut(b.clip, 14f + wide, 120f + late); }

                // ---- le pupitre
                float come = now - phaseAt - 0.08f, land = SeBounce(come / 0.3f), drop = told ? 520f * Mathf.Pow(Mathf.Clamp01((now - phaseAt - 0.1f) / 0.35f), 2f) : 0f; bool sees = ask && m.seal > 0, desked = ask && come > 0f || told && drop < 500f; MnSee(desk, desked); if (desked) { CuShow(letter, sees || told); CuShow(fold, !sees && !told); float k = ask ? land : 1f; LivePut(desk, MnDeskX, Mathf.LerpUnclamped(560f, MnDeskY, k) + drop); desk.localScale = Vector3.one * Mathf.LerpUnclamped(0.3f, 1f, k); LiveTurn(desk, 2f + (m.mine && come < 0.9f ? 3f * Mathf.Sin(now * 24f) * (1f - come / 0.9f) : 0f)); }
                bool talks = ask && come > 0.12f; MnSee(say, talks); if (talks)
                {
                    say.localScale = Vector3.one * SeBounce((come - 0.12f) / 0.24f); MnWrite(words, m.mine ? devil ? "TOI SEUL VOIS LA SIGNATURE. DIS-LEUR CE QUE TU VEUX." : "TOI SEUL VOIS LA SIGNATURE. DIS-LEUR !" : m.seal > 0 ? "TU LA VOIS AUSSI. FAIS COMME SI DE RIEN N'ÉTAIT." : "L'UN DE VOUS VOIT LA SIGNATURE. ÉCOUTEZ-LE !");
                    strip.color = m.mine ? UiKit.Ochre : m.seal > 0 ? UiKit.Hex(0x2a1016) : UiKit.Cream; words.color = m.mine || m.seal == 0 ? UiKit.Ink : UiKit.Hex(0xf3b09c);
                }
                bool wax = !_lv.over && (sees && come > 0.15f || told); CuShow(seal, wax); if (wax && seal != null)
                {
                    SeSwap(seal, Mn(fake ? "cachet_2" : "cachet_1")); if (sees) sealTurn = m.turn + m.spin * since; float fly = told ? EtSmooth((now - phaseAt) / 0.22f) : 0f, thud = told ? 0.28f * Mathf.Clamp01(1f - Mathf.Abs(now - phaseAt - 0.2f) / 0.14f) : 0f; if (told && first) fly = 1f;
                    LivePut(seal, Mathf.Lerp(MnDeskX, MnWallX + 148f, fly), Mathf.Lerp(MnDeskY, MnWallY + 148f, fly) - 120f * Mathf.Sin(fly * Mathf.PI)); LiveTurn(seal, told ? Mathf.LerpAngle(sealTurn, -4f, fly) : sealTurn); seal.transform.localScale = Vector3.one * (Mathf.Lerp(0.86f * SeBounce((come - 0.15f) / 0.22f), 0.92f, told ? 1f : 0f) + thud);
                }

                // ---- mon étiquette, et l'anneau du lapin
                if (tag.gameObject.activeSelf == _lv.over) tag.gameObject.SetActive(!_lv.over);
                bool obey = ask && (kind == F.LiveManon.Patte || kind == F.LiveManon.Yeux ? _fairHeld : kind == F.LiveManon.Ciel ? _fairMy < F.LiveManon.Sky : m.does[mine] == 1); int mark = m.count[mine];
                string note = !ask ? "TOI" : kind == F.LiveManon.Treize ? mark > 0 ? "TOI : " + mark : "TOI" : obey ? "TU OBÉIS" : kind == F.LiveManon.Bele && mark > 0 ? mark + " / " + F.LiveManon.Bleats : kind == F.LiveManon.Fige && gone > 1.15f ? "TU BOUGES" : "TOI"; MnWrite(tagText, note); bool bad = note == "TU BOUGES", blue = note == "TU OBÉIS"; tag.color = bad ? MnRed : blue ? MnBlue : UiKit.Ochre; tagText.color = bad || blue ? UiKit.Cream : UiKit.Ink;
                track.Clear(); ring.Clear(); if (runs && play) { track.Arc(lx, ly, 108f, 0f, 360f); if (mark > 0) ring.Arc(lx, ly, 108f, 0f, 3.6f * mark); ring.color = mark >= 100 ? MnBlue : UiKit.Ochre; } track.Done(); ring.Done();

                // ---- la tempête
                if (_lv.over && overAt < 0f) { overAt = now; LiveEndWords(_lv, out string big, out string small); finale = MnStorm(g, end, after, big, small, LiveLevel(_lv)); Sfx.Play("mini_manon_tempete", 0.9f); }
                if (finale != null) finale(now, now - overAt); else MnLights(g, now, dt, told ? m.done.Count > 0 && m.done[m.done.Count - 1] == 1 ? 1 : 2 : 0, ask && kind == F.LiveManon.Ciel, ask && kind == F.LiveManon.Fige, told && m.done.Count > 0 && m.done[m.done.Count - 1] == 0 && now - phaseAt > 0.5f && now - phaseAt < 1.1f && Mathf.FloorToInt(now * 14f) % 2 == 0);
                first = false;
            });
        }

        // ------------------------------------------------------------------ la tempête

        /// <summary>« LA TEMPÊTE ARRIVE ! » : la caméra monte vers le ciel, un nuage vient, il tombe une goutte. Un clou saute, le M bascule : W. Le troupeau retourne ses casquettes. Rend ce qui fait bouger tout cela.</summary>
        private System.Action<float, float> MnStorm(MnField g, TextMeshProUGUI end, TextMeshProUGUI after, string big, string small, int level)
        {
            const float falls = 1.5f, hits = 1.82f, pops = 2.15f, tips = 2.12f, bang = 2.8f, sings = 3.5f; bool rain = false, nailed = false, tipped = false, banged = false, sang = false;
            g.storm = ToyPiece(g.stage, Mn("orage"), -500f, -110f, 292, 191); g.drop = ToyPiece(g.stage, Mn("goutte"), 0, 0, 30, 45); g.nail = ToyPiece(g.stage, Mn("clou"), 0, 0, 30, 51, 0.5f, 0.8f); Image[] splash = Enumerable.Range(0, 4).Select(i => ToyPiece(g.stage, Mn("goutte"), 0, 0, 13, 20)).ToArray(); foreach (Image i in splash) CuShow(i, false); CuShow(g.drop, false); CuShow(g.nail, false);
            Vector3[] shout = { new Vector3(268f, 566f, -9f), new Vector3(1476f, 552f, 8f), new Vector3(446f, 640f, 5f) }; RectTransform[] cheer = shout.Select(q => { RectTransform c = CuPoint("Chant", g.stage, q.x, q.y); ToyPiece(c, Mn("eclat"), -104f, -84f, 208, 168); FairTxt(c, "W !", -80f, -46f, 160, 92, 62, MnRed); c.gameObject.SetActive(false); return c; }).ToArray();
            return (now, t) =>
            {
                if (g.stage == null) return; float dt = Mathf.Min(0.1f, Time.unscaledDeltaTime), up = EtSmooth(t / 0.9f) * (1f - EtSmooth((t - 2.95f) / 0.7f)); g.stage.anchoredPosition = g.home + new Vector2(0f, -MnTilt * up); LiveShow(g.veil, 0.52f * EtSmooth(t / 0.6f) * (1f - 0.75f * EtSmooth((t - 3f) / 0.6f)));

                // le nuage entre, s'arrête au-dessus du M, puis s'en va, soulagé
                if (g.storm != null) { float x = t < 2.6f ? Mathf.Lerp(-260f, 948f, 1f - Mathf.Pow(1f - Mathf.Clamp01((t - 0.2f) / 1.15f), 2.4f)) : 948f + 1400f * Mathf.Pow(Mathf.Clamp01((t - 2.6f) / 1f), 1.6f); LivePut(g.storm, x, -18f + 5f * Mathf.Sin(now * 3f) + (t > falls - 0.25f && t < falls ? 7f : 0f)); LiveTurn(g.storm, 2f * Mathf.Sin(now * 2.2f)); }
                bool drips = t >= falls && t < hits; CuShow(g.drop, drips); if (drips && g.drop != null) { float u = (t - falls) / (hits - falls); LivePut(g.drop, 960f, Mathf.Lerp(66f, 150f, u * u)); }
                if (!rain && t >= hits) { rain = true; Sfx.Play("mini_manon_goutte", 1f); } for (int i = 0; i < splash.Length; i++) { float u = (t - hits) / 0.4f; bool on = u >= 0f && u < 1f; CuShow(splash[i], on); if (on && splash[i] != null) { float d = i - 1.5f; LivePut(splash[i], 960f + d * 62f * u, 150f - 70f * u + 110f * u * u - 12f * Mathf.Abs(1.5f - Mathf.Abs(d))); LiveTurn(splash[i], d * 40f); } }

                // un clou saute, le M tient encore un peu, puis bascule autour de l'autre
                if (!nailed && t >= pops - 0.2f) { nailed = true; Sfx.Play("mini_manon_clou", 0.9f); } bool flies = t >= pops - 0.2f && t < pops + 1.1f; CuShow(g.nail, flies); if (flies && g.nail != null) { float u = Mathf.Max(0f, t - pops); LivePut(g.nail, 884f - 190f * u, 246f - 560f * u + 1150f * u * u + (u <= 0f ? 2f * Mathf.Sin(now * 80f) : 0f)); LiveTurn(g.nail, u <= 0f ? 6f * Mathf.Sin(now * 60f) : -900f * u); }
                if (!tipped && t >= tips) { tipped = true; Sfx.Play("mini_manon_bascule", 1f); } float turn = 0f; if (t >= tips && t < bang) { float u = (t - tips) / (bang - tips); turn = 180f * u * u * u + 5f * Mathf.Sin(u * 26f) * (1f - u); } else if (t >= bang) turn = 180f + 30f * Mathf.Exp(-2.4f * (t - bang)) * Mathf.Sin(7.2f * (t - bang)); LiveTurn(g.sign, turn);
                if (!banged && t >= bang) { banged = true; LiveShake(13f); MnWrite(after, small); } bool dark = t > hits + 0.05f && (t < bang ? Mathf.FloorToInt(now * 17f) % 3 != 0 : false);

                // l'écran géant : la tempête, puis comment cela finit, sous le W
                bool told = t >= bang + 0.12f, warns = t < bang && Mathf.FloorToInt(t * 5f) % 4 != 3; MnWrite(end, told ? big : "LA TEMPÊTE ARRIVE !"); if (end.enabled != (told || warns)) end.enabled = told || warns; if (after.enabled != told) after.enabled = told; LivePut(end, 400f, told ? 206f : 148f); end.transform.localScale = Vector3.one * (told ? 0.7f + 0.3f * SeBounce((t - bang - 0.12f) / 0.25f) : 1f + 0.03f * Mathf.Sin(now * 22f)); end.color = told && level == 2 ? MnBlue : MnRed;

                // le troupeau : le nez en l'air, puis il a peur, puis il retourne ses casquettes et il adore W, ou il nous montre du sabot. Le mouton noir, non
                foreach (MnSheep b in g.flock) b.flip = Mathf.Clamp01((t - bang - 0.25f - 0.5f * b.at.x / 1920f) / 0.32f); foreach (MnHero h in g.hero) h.flip = level == 2 ? Mathf.Clamp01((t - sings - 0.2f * h.phase) / 0.32f) : 0f;
                int kind = t < hits ? F.LiveManon.Ciel : t >= sings && level == 0 ? F.LiveManon.Traitre : -1; MnFlock(g, now, kind, t < hits ? t : 9f, false, t < hits ? 0 : t >= sings - 0.1f ? 1 : 2); MnSweep(g, now); for (int s = 0; s < g.hero.Length; s++) MnAct(g.hero[s], now, dt, t < hits ? 3 : t < sings ? 5 : level == 2 ? 7 : level == 1 ? 0 : 5, 0f);
                if (!sang && t >= sings) { sang = true; Sfx.Play("mini_manon_adore", level == 0 ? 0.5f : 0.95f); }
                for (int i = 0; i < 3; i++) { float u = t - sings - 0.62f * i; bool on = u >= 0f && level > 0; MnSee(cheer[i], on); if (on) { cheer[i].localScale = Vector3.one * SeBounce(u / 0.22f) * (1f + 0.07f * Mathf.Abs(Mathf.Sin(now * Mathf.PI / 0.62f))); LiveTurn(cheer[i], shout[i].z); } }
                MnLights(g, now, dt, t < hits ? 1 : 2, false, false, dark);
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
