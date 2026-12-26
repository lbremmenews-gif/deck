using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// Les mini-jeux du lot 3 : la Radio des Nombres, le Direct du Pape Reptilien. Chaque écran ne montre que ce que l'hôte lui envoie : le nombre de pattes
    /// sans leurs noms, MA caméra. Les mesures sont celles de Docs/maquette-vfx/minijeux3.js (les images).
    /// </summary>
    public sealed partial class CombatScreen
    {
        /// <summary>Un chiffre dans l'écriture des titres.</summary>
        private TextMeshProUGUI LiveDigit(Transform parent, string s, float x, float y, float w, float h, float size, Color c)
        {
            TextMeshProUGUI t = FairTxt(parent, s, x, y, w, h, size, c);
            Gothic(t, s); t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }

        private TextMeshProUGUI LiveOutlined(TextMeshProUGUI t) { InkHalo.Add(t, Mathf.Clamp(t.fontSize * 0.06f, 2.5f, 6f), UiKit.Ink); return t; }

        private static void LiveText(TextMeshProUGUI t, string s) { if (t.text != s) t.text = s; }

        // ================================================================== LA RADIO DES NOMBRES

        private const float RadioHinge = 1872f, RadioBx = 1555f, RadioBy = 481f;   // le bord de la porte où sont ses gonds ; le milieu du gros bouton
        private static readonly Color RadioGood = UiKit.Hex(0x2f8a4a), RadioFull = UiKit.Hex(0xcfeabf), RadioOver = UiKit.Hex(0xf6ab98);
        /// <summary>La poupée parle dans la langue du joueur. 0 à 6 : ce qu'elle dit (LiveRadio.Words) ; 7 : « non ! ».</summary>
        private static string RadioVoice(int word) => "mini_chiffre_" + word + (LocBoot.Language == Loc.French ? "" : "_" + LocBoot.Language);

        /// <summary>L'œil vert du poste s'allume à mesure que l'aiguille avance (de 0 à 1). Deux moitiés partent du haut.</summary>
        private Action<float> RadioEye(RectTransform parent)
        {
            ToyPiece(parent, "mini_radio_oeil_0", 567, 297, 106, 106);
            var half = new Image[2];
            for (int k = 0; k < 2; k++)
            {
                half[k] = ToyPiece(parent, "mini_radio_oeil_1", 567, 297, 106, 106);
                if (half[k] == null) continue;
                half[k].type = Image.Type.Filled; half[k].fillMethod = Image.FillMethod.Radial360; half[k].fillOrigin = (int)Image.Origin360.Top; half[k].fillClockwise = k == 0; half[k].fillAmount = 0f;
            }
            return f => { foreach (Image h in half) if (h != null) h.fillAmount = 0.5f * f; };
        }

        /// <summary>L'aiguille rouge derrière le verre, c'est l'horloge du jeu : 0 tout à gauche du cadran, 1 tout à droite, où l'attend le « BIP ! ».</summary>
        private Action<float> RadioNeedle(RectTransform parent, out TextMeshProUGUI bip)
        {
            FairBox(parent, 1052, 435, 31, 195, new Color(0.86f, 0.2f, 0.13f, 0.42f), "Bout du cadran"); bip = LiveOutlined(LiveFit(FairTxt(parent, "BIP !", 1000, 377, 100, 38, 27, UiKit.Cream), 12f, true));
            RectTransform rt = UiKit.Rect("Aiguille", parent); PlaceTL(rt, 606, 412, 28, 230);
            FairBox(rt, 7, 14, 14, 214, UiKit.Ink); FairBox(rt, 10, 17, 8, 208, LiveRed);
            Image rim = Img(rt, "visee_point", "Bord du bouton"); rim.color = UiKit.Ink; Place(rim.rectTransform, 14, 14, 26, 26);
            Image knob = Img(rt, "visee_point", "Bouton"); knob.color = LiveRed; Place(knob.rectTransform, 14, 14, 18, 18);
            return u => { if (rt != null) LivePut(rt, F.LiveRadio.DialX0 + (F.LiveRadio.DialX1 - F.LiveRadio.DialX0) * u, 527f); };
        }

        /// <summary>La poupée posée sur le poste, et la bulle où s'écrit ce qu'elle dit. word : -1, elle se tait ; twist : elle vient de changer d'avis ; said : depuis quand.</summary>
        private Action<float, int, bool, float> RadioDoll(RectTransform parent)
        {
            Image doll = ToyPiece(parent, "mini_radio_poupee", 142, 82, 252, 336, 0.5f, 0.86f); RectTransform bubble = CuPoint("Bulle", parent, 556f, 176f); LiveTurn(FairBox(bubble, -200, -30, 40, 40, UiKit.Ink, "Pointe"), 45f);
            Image sheet = FairBox(bubble, -184, -84, 368, 168, UiKit.Cream, "Bulle"); UiKit.InkOutline(sheet.gameObject, 6f); TextMeshProUGUI no = LiveFit(FairTxt(sheet.transform, "NON !", 14, 8, 340, 44, 36, LiveRed), 14f, true), word = LiveFit(FairTxt(sheet.transform, "", 8, 6, 352, 156, 92, UiKit.Ink), 24f);
            int shown = -2; bool was = false;
            return (now, w, twist, said) =>
            {
                if (doll == null) return; bool speaks = w >= 0; if (bubble.gameObject.activeSelf != speaks) bubble.gameObject.SetActive(speaks);
                if (speaks && (w != shown || twist != was))
                {
                    shown = w; was = twist; string text = F.LiveRadio.Words[Mathf.Clamp(w, 0, F.LiveRadio.Words.Length - 1)]; bool phrase = Deck.Rules.Loc.T(text).Trim().Contains(" "); no.enabled = twist; PlaceTL(word.rectTransform, 8, twist ? 46 : 6, 352, twist ? 116 : 156);
                    word.textWrappingMode = phrase ? TextWrappingModes.Normal : TextWrappingModes.NoWrap; word.fontSizeMax = !phrase ? twist ? 74f : 92f : w == F.LiveRadio.ButOne ? 35f : 50f;   // « TOUT LE MONDE » tient sur une ligne, « SAUF UN » sur l'autre
                    word.text = text; sheet.color = twist ? UiKit.Hex(0xffd45e) : UiKit.Cream;
                }
                bool talks = speaks && said < 0.9f; doll.transform.localScale = Vector3.one * (talks ? 1f + 0.035f * Mathf.Abs(Mathf.Sin(now * 13f)) : 1f); doll.transform.localEulerAngles = new Vector3(0, 0, talks ? 2.6f * Mathf.Sin(now * 26f) : 1.2f * Mathf.Sin(now * 1.3f));
                bubble.localScale = Vector3.one * SeBounce(said / 0.22f);
            };
        }

        /// <summary>Le gros bouton et les pattes posées dessus. La mienne est la mienne ; les autres portent toutes le même gant blanc : on les compte, on ne les reconnaît pas.</summary>
        private sealed class RadioPad { public RectTransform root; public Image off, on, mine; public Image[] glove = new Image[3]; public float[] up = new float[3]; public float me; }
        private static readonly float[,] RadioGlove = { { -98f, 30f, -21f }, { 104f, 34f, 22f }, { -34f, 4f, -7f } };   // où se pose le doigt de chacun, depuis le milieu du bouton, et comment vient son bras

        private RadioPad RadioPadMake(Transform parent, float x, float y, float size, string hero)
        {
            var b = new RadioPad { root = CuPoint("Gros bouton", parent, x, y) }; b.root.localScale = Vector3.one * size; RectTransform hole = LiveMask(b.root, "Cadre du bouton", -215, -181, 430, 362); RectTransform at = CuPoint("Milieu", hole, 215f, 181f);
            b.off = ToyPiece(at, "mini_radio_bouton_0", -182, -172, 364, 346); b.on = ToyPiece(at, "mini_radio_bouton_1", -182, -172, 364, 346); CuShow(b.on, false);
            for (int i = 0; i < 3; i++) { b.glove[i] = ToyPiece(at, "mini_radio_gant", 0, 0, 158, 205, 0.41f, 0.11f); CuShow(b.glove[i], false); }
            b.mine = ToyPiece(at, "mini_ouija_patte_" + hero, 0, 0, 250, 328, hero == "serpent" ? 0.45f : 0.5f, 0.11f); return b;
        }

        /// <summary>others : combien de pattes d'amis sont posées ; mine : la mienne, qui attend en bas du cadre tant que je ne clique pas.</summary>
        private void RadioPadPose(RadioPad b, float now, int others, bool mine)
        {
            float dt = Mathf.Min(0.1f, Time.unscaledDeltaTime); bool any = others > 0 || mine; CuShow(b.off, !any); CuShow(b.on, any); b.me = Mathf.MoveTowards(b.me, mine ? 1f : 0f, dt / 0.09f);
            for (int i = 0; i < 3; i++)
            {
                b.up[i] = Mathf.MoveTowards(b.up[i], i < others ? 1f : 0f, dt / 0.12f); Image g = b.glove[i]; if (g == null) continue; CuShow(g, b.up[i] > 0.01f); if (b.up[i] <= 0.01f) continue;
                float a = RadioGlove[i, 2] * Mathf.Deg2Rad, far = 230f * (1f - EtSmooth(b.up[i])); LivePut(g, RadioGlove[i, 0] - Mathf.Sin(a) * -far, RadioGlove[i, 1] + Mathf.Cos(a) * far); LiveTurn(g, -RadioGlove[i, 2] + 1.6f * Mathf.Sin(now * 8f + i * 2f));
            }
            if (b.mine != null) { float up = EtSmooth(b.me); LivePut(b.mine, 42f + 6f * (1f - up), 6f + (1f - up) * (104f + 5f * Mathf.Sin(now * 3f))); LiveTurn(b.mine, 5f); }
        }

        /// <summary>Les cases de la feuille : une par patte demandée. Elles se remplissent à mesure ; une patte de trop en ouvre une rouge.</summary>
        private sealed class RadioBoxes { public RectTransform[] root = new RectTransform[4]; public Image[] paper = new Image[4], glove = new Image[4], mine = new Image[4]; public int laid = -1; public float x, y; }

        private RadioBoxes RadioBoxesMake(Transform parent, float x, float y, string hero)
        {
            var b = new RadioBoxes { x = x, y = y };
            for (int i = 0; i < 4; i++)
            {
                b.root[i] = CuPoint("Case " + (i + 1), parent); FairBox(b.root[i], -51, -51, 102, 102, UiKit.Ink, "Bord"); b.paper[i] = FairBox(b.root[i], -45, -45, 90, 90, UiKit.Cream, "Papier"); RectTransform hole = LiveMask(b.root[i], "Dedans", -45, -45, 90, 90);
                b.glove[i] = ToyPiece(hole, "mini_radio_gant", 14, 6, 66, 86); b.mine[i] = ToyPiece(hole, "mini_ouija_patte_" + hero, hero == "serpent" ? -42 : -51, -12, 192, 252); b.root[i].gameObject.SetActive(false);
            }
            return b;
        }

        private void RadioBoxesPose(RadioBoxes b, int need, int down, bool mine)
        {
            int n = Mathf.Clamp(Mathf.Max(need, down), 0, 4);
            if (b.laid != n) { b.laid = n; for (int i = 0; i < 4; i++) { b.root[i].gameObject.SetActive(i < n); LivePut(b.root[i], b.x + (i - (n - 1) * 0.5f) * 122f, b.y); } }
            for (int i = 0; i < n; i++)
            {
                bool full = i < down, me = mine && i == 0; b.paper[i].color = i >= need ? RadioOver : full ? RadioFull : UiKit.Hex(0xfffdf4); CuShow(b.mine[i], me); CuShow(b.glove[i], !me); LiveShow(b.glove[i], me ? 0f : full ? 1f : 0.45f);
            }
        }

        /// <summary>À la consigne, le bouton est posé sur la table, devant le poste : « DEUX », un ami pose sa patte, je garde le clic, BIP, un chiffre ; « UN », je relâche, BIP.</summary>
        private void RadioTeaser(RectTransform world, F.FlowView f)
        {
            string hero = FairHero(); Action<float> eye = RadioEye(world), needle = RadioNeedle(world, out TextMeshProUGUI bip); Action<float, int, bool, float> doll = RadioDoll(world); Color led = UiKit.Hex(0x86e0b4);
            Image frame = FairBox(world, 377, 676, 386, 316, UiKit.Hex(0x232c31), "Cadre"); UiKit.InkOutline(frame.gameObject, 9f); RadioPad pad = RadioPadMake(world, 570f, 834f, 0.86f, hero); Action<char> mouse = LbMouse(world, 246f, 834f, 120f);
            Image code = FairBox(world, 812, 772, 316, 104, UiKit.Hex(0x0e1417), "Code"); UiKit.InkOutline(code.gameObject, 8f); var typed = new TextMeshProUGUI[4]; for (int i = 0; i < 4; i++) { FairBox(code.transform, 14 + 74 * i, 14, 66, 76, UiKit.Hex(0x1a2a26), "Chiffre"); typed[i] = LiveDigit(code.transform, "", 14 + 74 * i, 10, 66, 80, 58, led); }
            _mapAnim.Add((now, st) =>
            {
                if (world == null || frame == null) return; const float turn = 3.6f; float t = Mathf.Repeat(now - _liveAt, turn * 2f), beat = Mathf.Repeat(t, turn), u = Mathf.Clamp01(beat / 2.7f); bool second = t >= turn, rest = beat > 2.7f;
                doll(now, rest ? -1 : second ? 1 : 2, false, beat); needle(rest ? 1f - EtSmooth((beat - 3.1f) / 0.4f) : u); eye(rest ? 0f : u); bip.transform.localScale = Vector3.one * (1f + 0.7f * (rest ? 1f - Mathf.Clamp01((beat - 2.7f) / 0.4f) : 0f));
                bool friend = second || beat > 0.8f, me = second ? beat < 1.1f : beat > 1.5f; RadioPadPose(pad, now, friend ? 1 : 0, me); mouse(me ? 'T' : second ? 'N' : ' ');
                LiveText(typed[0], second || rest ? "2" : ""); LiveText(typed[1], second && rest ? "1" : ""); int hot = rest ? second ? 1 : 0 : -1; for (int i = 0; i < 2; i++) typed[i].transform.localScale = Vector3.one * (i == hot ? 1f + 0.5f * (1f - Mathf.Clamp01((beat - 2.7f) / 0.3f)) : 1f);
            });
        }

        private void RadioBuild(RectTransform world, RectTransform top)
        {
            Color led = UiKit.Hex(0x86e0b4), hot = UiKit.Hex(0xf0624a); const int Code = F.LiveRadio.Code; string hero = FairHero();
            Action<float> eye = RadioEye(world), needle = RadioNeedle(world, out TextMeshProUGUI bip); Action<float, int, bool, float> doll = RadioDoll(world);
            // la feuille : ce qu'il manque, ou ce qu'il y a de trop, et une case par patte demandée
            TextMeshProUGUI tell = LiveFit(FairTxt(world, "", 176, 718, 888, 60, 44, UiKit.Ink), 18f, true); RadioBoxes boxes = RadioBoxesMake(world, 620f, 838f, hero);
            // derrière la porte, la même pièce ; la porte elle-même, avec tout ce qu'elle porte, pivote sur ses gonds
            RawImage beyond = LiveDecor(world, "mini_radio_ouverte", 688, 834, UiKit.Hex(0x2a3330)); PlaceTL(beyond.rectTransform, 1222, 128, 688, 834); beyond.enabled = false;
            RectTransform door = UiKit.Rect("Battant", world); PlaceTL(door, 0, 0, StageW, StageH); door.pivot = new Vector2(RadioHinge / StageW, 0.5f); door.anchoredPosition = new Vector2(RadioHinge, -StageH * 0.5f);
            RawImage leaf = LiveDecor(door, "mini_radio", 628, 826, UiKit.Hex(0x7f8f86)); PlaceTL(leaf.rectTransform, 1246, 126, 628, 826); leaf.uvRect = new Rect(1246f / 1920f, 1f - 952f / 1080f, 628f / 1920f, 826f / 1080f); leaf.enabled = false;
            var slot = new Image[Code]; var typed = new TextMeshProUGUI[Code];
            for (int i = 0; i < Code; i++) { float x = RadioBx + (i - (Code - 1) * 0.5f) * 64f; slot[i] = FairBox(door, x - 27f, 162, 54, 64, UiKit.Hex(0x1a2a26), "Chiffre " + (i + 1)); typed[i] = LiveDigit(slot[i].transform, "", 0, -2, 54, 66, 50, led); }
            Image caret = FairBox(door, 0, 212, 40, 7, led, "Curseur"); RadioPad pad = RadioPadMake(door, RadioBx, RadioBy, 1f, hero);
            var lamp0 = new Image[F.LiveRadio.MaxStrikes]; var lamp1 = new Image[F.LiveRadio.MaxStrikes];
            for (int i = 0; i < lamp0.Length; i++) { lamp0[i] = ToyPiece(door, "mini_radio_alarme_0", 1375 + 130 * i, 742, 100, 106); lamp1[i] = ToyPiece(door, "mini_radio_alarme_1", 1375 + 130 * i, 742, 100, 106); if (lamp1[i] != null) lamp1[i].enabled = false; }
            Action<char> mouse = LbMouse(door, 1410f, 606f, 74f);   // tant que je n'ai pas posé ma patte une première fois

            int round = -1, others = 0, pip = 0; bool mine = false, there = false, twist = false, knows = false, tuned = false; float tickAt = -9f, saidAt = -9f, beepAt = -9f, typedAt = -9f, overAt = -1f;
            _mapAnim.Add((now, st) =>
            {
                if (_lv == null || tell == null || door == null) return;
                F.RadioV r = _lv.radio, o = _lvOld != null ? _lvOld.radio : r; bool over = _lv.over, play = !over && _liveT >= 0f, says = play && !r.rest; if (over && overAt < 0f) overAt = now;
                if (play && !tuned) { tuned = true; Sfx.Play("mini_boite", 0.4f); }

                // ---- elle dit un nombre ; elle change d'avis ; le BIP
                if (says && r.round != round) { round = r.round; twist = false; pip = 0; saidAt = now; Sfx.Play("mini_souffle_radio", 0.22f); Sfx.Play(RadioVoice(r.word), 1f, 1f, 0.08f); }
                if (says && r.twist && !twist) { twist = true; saidAt = now; Sfx.Play(RadioVoice(7), 1f); Sfx.Play(RadioVoice(r.word), 1f, 1f, 0.5f); }
                int tick = !says ? 0 : r.u >= 0.9f ? 3 : r.u >= 0.8f ? 2 : r.u >= 0.7f ? 1 : 0; if (tick > pip) { pip = tick; tickAt = now; Sfx.Play("mini_radio_top", 0.55f); }
                if (LiveNew(0, r.stamp))
                {
                    beepAt = now; there = mine; Sfx.Play("mini_radio_bip", 0.8f);
                    if (r.ok) { typedAt = now; Sfx.Play("mini_touche", 0.8f, 1f, 0.12f); Sfx.Play("mini_lettre", 0.7f, 0.9f + 0.05f * r.typed.Length, 0.16f); }
                    else { Sfx.Play("mini_alarme", 0.9f, 1f, 0.1f); LiveShake(18f); LivePop(1490f, 430f, "ALARME !", hot); }
                }
                doll(now, says ? r.word : -1, r.twist, now - saidAt);
                float u = o.round == r.round && !o.rest ? Mathf.Lerp(o.u, r.u, _lvK) : r.u; needle(!play ? over ? r.u : 0f : r.rest ? 1f - EtSmooth((now - beepAt - 0.45f) / 0.35f) : u); eye(says ? u : r.rest && now - beepAt < 0.3f ? 1f : 0f); bip.transform.localScale = Vector3.one * (1f + 0.7f * (1f - Mathf.Clamp01((now - beepAt) / 0.4f)) + 0.25f * (1f - Mathf.Clamp01((now - tickAt) / 0.2f)));

                // ---- le bouton : ma patte répond tout de suite, les autres comme l'hôte les compte
                bool held = play && _fairHeld; int them = play ? Mathf.Max(0, r.down - (r.mine ? 1 : 0)) : over ? Mathf.Max(0, r.was - (mine ? 1 : 0)) : 0;
                if (held != mine && play) { mine = held; if (held) Sfx.Play("mini_gros_bouton", 0.7f); else Sfx.Play("clic", 0.5f, 0.8f); }
                if (them != others) { Sfx.Play("clic", 0.7f, them > others ? 1f : 0.75f); others = them; }
                RadioPadPose(pad, now, them, mine); if (mine && now - saidAt > 0.4f) knows = true; mouse(says && !knows && !mine && r.down < r.need ? 'T' : ' ');
                if (play && _liveRight) _liveAct = F.LiveRadio.Shout;

                // ---- la feuille
                bool shut = r.rest || over; int have = shut ? r.was : r.down, gap = have - r.need; bool good = gap == 0;
                LiveText(tell, _liveT < 0f ? "" : shut ? good ? "Bien ! Un chiffre de plus sur la porte." : gap == -1 ? "Il manquait une patte." : gap < 0 ? "Il manquait " + -gap + " pattes." : gap == 1 ? "Il y avait une patte de trop." : "Il y avait " + gap + " pattes de trop."
                    : r.need == 0 && good ? "Zéro : que personne ne touche !" : good ? "Le compte est bon : ne bougez plus !" : gap == -1 ? "Il manque une patte !" : gap < 0 ? "Il manque " + -gap + " pattes !" : gap == 1 ? "Une patte de trop !" : gap + " pattes de trop !");
                tell.color = good ? RadioGood : LiveRed; RadioBoxesPose(boxes, _liveT < 0f ? 0 : r.need, _liveT < 0f ? 0 : have, shut ? there : r.mine);

                // ---- la porte : le code, les alarmes ; le code est bon, elle s'ouvre
                for (int i = 0; i < Code; i++) { LiveText(typed[i], i < r.typed.Length ? r.typed[i].ToString() : ""); float k = i == r.typed.Length - 1 ? 1f - Mathf.Clamp01((now - typedAt) / 0.35f) : 0f; typed[i].transform.localScale = Vector3.one * (1f + 0.9f * k * k); }
                caret.enabled = play && r.typed.Length < Code && Mathf.Repeat(now * 2f, 1f) < 0.6f; LivePut(caret, RadioBx + (r.typed.Length - (Code - 1) * 0.5f) * 64f, 215f);
                for (int i = 0; i < lamp0.Length; i++) { bool on = i < r.strikes && !(now - beepAt < 1.6f && !r.ok && i == r.strikes - 1 && Mathf.Repeat(now * 5f, 1f) < 0.45f); if (lamp0[i] != null) lamp0[i].enabled = !on; if (lamp1[i] != null) lamp1[i].enabled = on; }
                float op = over && _lv.level == 2 ? Mathf.Clamp01((now - overAt - 0.5f) / 0.9f) : 0f;
                beyond.enabled = leaf.enabled = op > 0f; leaf.color = Color.Lerp(Color.white, new Color(0.55f, 0.55f, 0.55f, 1f), op); door.localScale = new Vector3(1f - 0.95f * op * op * (3f - 2f * op), 1f, 1f);
            });
        }

        // ================================================================== LE DIRECT DU PAPE REPTILIEN
        // À gauche, mon écran, que moi seul vois ; à droite, l'antenne, que toute la table voit ; en bas, un seul bouton. Quand un autre clique, le bas de mon écran
        // demande « TU LE CROIS ? », et l'antenne attend la photo avec un point d'interrogation. Puis elle montre ce qu'il y avait vraiment, et à qui est cet écran.

        /// <summary>Son discours.</summary>
        private static readonly string[] PapeLines =
        {
            "« Mes frères, mes sœurs, gardons notre sang-froid. »", "« On dit des choses sur moi. Cela glisse sur ma peau. »", "« Aimez-vous les uns les autres. Surtout les mouches. »", "« Il fait un peu frais, ici. Quelqu'un a une lampe chauffante ? »",
            "« Je n'ai pas changé. J'ai seulement mué. »", "« Ne cherchez pas la petite bête. Je l'ai mangée. »", "« Le Malin a la langue fourchue. La mienne est au repos. »", "« Heureux les cœurs tièdes, car ils ont une bouillotte. »",
            "« Je ne rampe devant personne. Enfin, pas en public. »", "« Allez en paix, et laissez la lumière allumée. »"
        };

        /// <summary>Ce qu'on dit d'une photo : sa caméra (0 l'œil, 1 la main, 2 la bouche, 3 la mitre), et ce qu'elle montrait (0 rien, 1 les écailles, 2 et 3 une fausse alerte).</summary>
        private static readonly string[,] PapeSays =
        {
            { "Ce n'est qu'un œil.", "Le Vatican dit qu'il a les yeux fatigués.", "Il clignait de l'œil.", "C'était une mouche. Il la regarde beaucoup." },
            { "Ce n'est qu'une main.", "Le Vatican dit que ce sont des gants.", "Il croisait les doigts, c'est tout.", "C'était une perruche. Elle a l'air inquiète." },
            { "Ce n'est qu'une bouche.", "Le Vatican dit qu'il a mangé des épinards.", "Il se léchait les babines.", "C'était de la salade." },
            { "Ce n'est qu'un dos.", "Le Vatican dit que c'est une écharpe.", "C'était un pigeon, un vrai.", "C'était une pomme, pour son goûter." }
        };

        private static readonly Color PpNight = new Color(0.03f, 0.05f, 0.05f, 0.94f), PpAsk = UiKit.Hex(0x8c2a20), PpHot = UiKit.Hex(0xf0624a);
        /// <summary>Combien de temps l'antenne garde une photo, si personne ne clique avant.</summary>
        private const float PpLook = 3f;

        /// <summary>L'image d'une caméra du direct (0 l'œil, 1 la main, 2 la bouche, 3 la mitre). what : 0 calme, 1 les écailles, 2 et 3 une fausse alerte.</summary>
        private static Texture2D PapeShot(int cam, int what) => GreyboxArt.Extra("Decors/mini_pape_cam_" + Mathf.Clamp(cam, 0, 3) + Mathf.Clamp(what, 0, 3));

        /// <summary>Une image plus grande que son écran : le cadreur bouge toujours un peu.</summary>
        private static void PapeFrame(RawImage im, float w, float h, float zoom, float dx, float dy) { im.rectTransform.sizeDelta = new Vector2(w * zoom, h * zoom); LivePut(im, w * 0.5f + dx, h * 0.5f + dy); }

        private static void PpSwap(RawImage im, Texture2D t) { if (im == null || t == null || im.texture == t) return; im.texture = t; im.color = Color.white; }

        /// <summary>Le médaillon rond d'un joueur.</summary>
        private static string LiveFace(F.SeatV s) => "lien_rond_" + (s != null ? Deck.Authority.ArcanaAuthority.ToArcana(s.classId) : "hibou");

        /// <summary>Mon écran, la question, la pellicule, le bouton et ma patte : la consigne et le jeu montrent les mêmes.</summary>
        private sealed class PpRoom
        {
            public RawImage calm, other; public Image lines, ask, time, face, up, down, paw; public TextMeshProUGUI big, small;
            public RawImage[] proof; public TextMeshProUGUI[] num; public int cam = -1, what, full; public float pressed = -100f, filled = -100f;
        }

        private PpRoom PpMake(RectTransform world)
        {
            var r = new PpRoom(); RectTransform tv = LiveMask(world, "Mon écran", 100, 120, 900, 556);
            r.calm = LiveDecor(tv, "mini_pape_cam_00", 900, 556, UiKit.Hex(0xe0b08a)); r.other = LiveDecor(tv, "mini_pape_cam_01", 900, 556, UiKit.Hex(0x5f9a4f)); r.other.enabled = false;
            r.lines = ToyPiece(tv, "mini_garde_lignes", 0, 0, 900, 556); Image foot = FairBox(tv, 0, 504, 900, 52, PpNight, "Fond du nom");
            LiveFit(FairTxt(foot.transform, "Ton écran : personne d'autre ne le voit.", 20, 2, 860, 48, 27, UiKit.Cream), 15f, true);
            // un autre a cliqué : qui, la question, et le temps qui reste pour répondre
            r.ask = FairBox(tv, 0, 420, 900, 136, PpAsk, "La question"); FairBox(r.ask.transform, 0, 0, 900, 12, UiKit.Ink, "Fond du temps"); r.time = FairBox(r.ask.transform, 0, 0, 900, 12, UiKit.Ochre, "Temps"); r.face = ToyPiece(r.ask.transform, "lien_rond_hibou", 18, 22, 104, 104);
            r.big = LiveFit(FairTxt(r.ask.transform, "", 140, 18, 740, 58, 42, UiKit.Cream), 18f, true); r.small = LiveFit(FairTxt(r.ask.transform, "", 140, 74, 740, 54, 40, UiKit.Ochre), 18f, true); r.ask.gameObject.SetActive(false);
            // la pellicule : une case par preuve
            int n = F.LivePape.NeedWin; r.proof = new RawImage[n]; r.num = new TextMeshProUGUI[n];
            for (int i = 0; i < n; i++)
            {
                float x = 150f + 100f * i; r.num[i] = LiveDigit(world, (i + 1).ToString(), x, 806, 92, 92, 44, new Color(UiKit.Cream.r, UiKit.Cream.g, UiKit.Cream.b, 0.3f));
                r.proof[i] = LiveDecor(world, "mini_pape_cam_01", 92, 92, UiKit.Hex(0x5f9a4f)); LivePut(r.proof[i], x + 46f, 852f); r.proof[i].uvRect = new Rect(172f / 900f, 0f, 556f / 900f, 1f); r.proof[i].enabled = false;
            }
            r.up = ToyPiece(world, "mini_pape_bouton_0", 820, 726, 280, 227, 0.5f, 0.6f); r.down = ToyPiece(world, "mini_pape_bouton_1", 820, 726, 280, 227, 0.5f, 0.6f); CuShow(r.down, false); r.paw = SePaw(world);
            return r;
        }

        /// <summary>Mon écran : le même morceau du Pape, et par moments autre chose. Vrai à l'instant où une image nouvelle y apparaît.</summary>
        private static bool PpScreen(PpRoom r, float now, int cam, int what, float u)
        {
            float z = 1.05f + 0.012f * Mathf.Sin(now * 0.7f), dx = 9f * Mathf.Sin(now * 0.9f), dy = 6f * Mathf.Cos(now * 1.1f); bool fresh = what > 0 && what != r.what;
            if (r.cam != cam) { r.cam = cam; PpSwap(r.calm, PapeShot(cam, 0)); } if (fresh) PpSwap(r.other, PapeShot(cam, what)); r.what = what;
            PapeFrame(r.calm, 900, 556, z, dx, dy); r.other.enabled = what > 0; if (r.lines != null) LivePut(r.lines, 450f, 278f + 8f * Mathf.Sin(now * 3f));
            if (what > 0) { PapeFrame(r.other, 900, 556, z, dx + (what == 1 ? 3f * Mathf.Sin(now * 37f) : 0f), dy); r.other.color = new Color(1f, 1f, 1f, Mathf.Clamp01(u / 0.08f) * Mathf.Clamp01((1f - u) / 0.1f)); }
            return fresh;
        }

        /// <summary>La question, en bas de mon écran : qui appelle (rien : elle se range), ce qu'il dit, ce que je peux répondre, et le temps qui reste (de 1 à 0).</summary>
        private void PpQuestion(PpRoom r, string face, string big, string small, float left)
        {
            bool on = face != null; if (r.ask.gameObject.activeSelf != on) r.ask.gameObject.SetActive(on); if (!on) return;
            SeSwap(r.face, face); LiveText(r.big, big); LiveText(r.small, small); r.time.rectTransform.sizeDelta = new Vector2(900f * Mathf.Clamp01(left), 12f);
        }

        /// <summary>Le bouton s'enfonce sous ma patte ; il bat quand on attend mon clic. La dernière preuve saute dans la pellicule.</summary>
        private static void PpHands(PpRoom r, float now, bool wanted, string reel)
        {
            float t = now - r.pressed; bool pushed = t >= 0f && t < 0.24f; CuShow(r.up, !pushed); CuShow(r.down, pushed); float beat = wanted && !pushed ? 1f + 0.07f * Mathf.Abs(Mathf.Sin(now * 8f)) : 1f;
            if (r.up != null) r.up.transform.localScale = Vector3.one * beat;
            float reach = t < 0f || t > 0.6f ? 0f : t < 0.05f ? t / 0.05f : t < 0.2f ? 1f : 1f - EtSmooth((t - 0.2f) / 0.4f); CuShow(r.paw, reach > 0f); SePawAt(r.paw, 960f, Mathf.Lerp(1180f, 846f, reach));
            if (reel.Length != r.full) { if (reel.Length > r.full) r.filled = now; r.full = reel.Length; }
            for (int i = 0; i < r.proof.Length; i++)
            {
                bool on = i < reel.Length; if (on && !r.proof[i].enabled) PpSwap(r.proof[i], PapeShot(reel[i] - '0', 1)); r.proof[i].enabled = on; r.num[i].enabled = !on;
                if (on) r.proof[i].transform.localScale = Vector3.one * (i == reel.Length - 1 ? 1f + 1.2f * (1f - Mathf.Clamp01((now - r.filled) / 0.3f)) : 1f);
            }
        }

        /// <summary>À la consigne, les deux moitiés du jeu : des écailles sur mon écran, je clique ; puis un ami en voit, je le crois, et je clique aussi. Chaque fois, une preuve de plus.</summary>
        private void PapeTeaser(RectTransform world, F.FlowView f)
        {
            const float Loop = 9.4f, Mine = 1f, Tap = 2.3f, Done = 3.1f, His = 4.7f, Follow = 6.2f, Again = 7f;
            F.SeatV friend = f.seats.OrderBy(q => q.player).FirstOrDefault(q => _v == null || q.player != _v.playerId), me = f.seats.FirstOrDefault(q => _v != null && q.player == _v.playerId); string name = friend != null ? Caps(friend.name) : "HIBOU";
            PpRoom r = PpMake(world); Action<char> mouse = LbMouse(world, 1094f, 748f, 84f); Image dark = FairBox(world, -40, -40, StageW + 80, StageH + 80, UiKit.Ink, "Noir");
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return; float t = Mathf.Repeat(now - _liveAt, Loop); bool two = t > His;
                PpScreen(r, t, 0, t > Mine && t < Done ? 1 : 0, 0.5f); r.pressed = two ? Follow : Tap;
                if (t > Tap && t < Done) PpQuestion(r, LiveFace(me), "TU VOIS DES ÉCAILLES !", "ILS TE CROIENT ?", 1f - (t - Tap) / 2.4f);
                else if (two && t < Again) PpQuestion(r, LiveFace(friend), name + " VOIT DES ÉCAILLES !", t < Follow ? "TU LE CROIS ? CLIQUE !" : "TU LE CROIS !", 1f - (t - His) / 2.9f);
                else PpQuestion(r, null, "", "", 0f);
                PpHands(r, t, t > Mine + 0.4f && t < Tap || two && t < Follow, t < Done ? "" : t < Again ? "0" : "01");
                mouse(t > Mine + 0.4f && t < Tap || t > His + 0.5f && t < Follow ? 'N' : t >= Tap && t < Tap + 0.45f || t >= Follow && t < Follow + 0.45f ? 'G' : ' ');
                LiveShow(dark, Mathf.Max(1f - Mathf.Clamp01(t / 0.2f), Mathf.Clamp01((t - Loop + 0.25f) / 0.22f)));
            });
        }

        private void PapeBuild(RectTransform world, RectTransform top, F.FlowView f)
        {
            List<F.SeatV> seats = f.seats.OrderBy(s => s.player).ToList(); int me = _v != null ? _v.playerId : 0;
            F.SeatV At(int player) => seats.FirstOrDefault(s => s.player == player); string Who(int player) => At(player) != null ? Caps(At(player).name) : "";
            PpRoom r = PpMake(world);

            // ---- l'antenne : son discours ; un point d'interrogation quand une photo se prépare ; puis la photo, son auteur, et les chaises de la foule
            RectTransform air = LiveMask(world, "À l'antenne", 1110, 150, 690, 426); var pose = Enumerable.Range(0, 3).Select(k => GreyboxArt.Extra("Decors/mini_pape_antenne_" + k)).ToArray();
            RawImage wide = LiveDecor(air, "mini_pape_antenne_0", 690, 426, UiKit.Hex(0xb9b2a0)), snow = LiveDecor(air, "mini_cassette_neige", 690, 426, UiKit.Hex(0x59646a)); snow.enabled = false;
            TextMeshProUGUI doubt = LiveOutlined(LiveDigit(air, "?", 195, 44, 300, 330, 280, UiKit.Ochre)); doubt.enabled = false;
            var chair = new Image[F.LivePape.MaxScandals]; for (int i = 0; i < chair.Length; i++) { chair[i] = ToyPiece(air, "mini_pape_chaise", 0, 0, 210, 210); CuShow(chair[i], false); }
            ToyPiece(air, "mini_garde_lignes", 0, 0, 690, 426); Image glow = FairBox(air, 0, 0, 690, 426, new Color(1f, 0.91f, 0.69f, 0f), "Lueur"), sub = FairBox(air, 0, 334, 690, 92, PpNight, "Fond du sous-titre"), by = ToyPiece(sub.transform, "lien_rond_hibou", 12, 8, 76, 76);
            TextMeshProUGUI speech = FairTxt(sub.transform, "", 20, 4, 650, 84, 27, UiKit.Cream, false), said = FairTxt(sub.transform, "", 104, 4, 570, 84, 29, UiKit.Cream);
            // ---- les trois lampes des scandales, et l'ampoule de chacun : elle s'allume quand il clique
            var bad0 = new Image[F.LivePape.MaxScandals]; var bad1 = new Image[bad0.Length];
            for (int i = 0; i < bad0.Length; i++) { bad0[i] = ToyPiece(world, "mini_pape_voyant_0", 1372 + 68 * i, 628, 70, 70); bad1[i] = ToyPiece(world, "mini_pape_voyant_1", 1372 + 68 * i, 628, 70, 70); CuShow(bad1[i], false); }
            var bulb0 = new Image[seats.Count]; var bulb1 = new Image[seats.Count]; var lit = new float[seats.Count];
            for (int i = 0; i < seats.Count; i++)
            {
                float x = 1434f + (i - (seats.Count - 1) * 0.5f) * 140f; lit[i] = -100f;
                bulb0[i] = ToyPiece(world, "mini_pape_ampoule_0", x - 36f, 770, 72, 96, 0.5f, 1f); bulb1[i] = ToyPiece(world, "mini_pape_ampoule_1", x - 36f, 770, 72, 96, 0.5f, 1f); CuShow(bulb1[i], false);
                RectTransform who = LiveToken(world, seats[i], 56f); who.gameObject.SetActive(true); LivePut(who, x, 912f);
            }
            LiveTimer(top, 1730, 662); Action<char> tap = LbMouse(top, 1122f, 770f, 72f);

            int line = -1, clicks = 0; string told = ""; float shotAt = -100f, overAt = -1f;
            _mapAnim.Add((now, st) =>
            {
                if (_lv == null || world == null || r.calm == null) return;
                F.PapeV p = _lv.pape; bool over = _lv.over, play = !over && _liveT >= 0f, asked = p.who >= 0 && !over, hit = p.hit.Count > me && p.hit[me] == 1; if (over && overAt < 0f) overAt = now;
                // ---- mon écran, et la question
                if (PpScreen(r, now, p.cam, over ? 0 : p.what, p.u)) Sfx.Play("mini_point", 0.5f);
                if (LiveNew(1, p.call) && p.who != me) { Sfx.Play("mini_alerte", 0.75f); LiveShake(4f); }
                bool first = play && !asked && p.call == 0 && p.stamp == 0 && p.what == 1, yes = hit || now - r.pressed < 0.5f;
                if (first) PpQuestion(r, LiveFace(At(me)), "DES ÉCAILLES !", "CLIQUE !", 1f - p.u);
                else if (asked) PpQuestion(r, LiveFace(At(p.who)), p.who == me ? "TU VOIS DES ÉCAILLES !" : Who(p.who) + " VOIT DES ÉCAILLES !", p.who == me ? "ILS TE CROIENT ?" : yes ? "TU LE CROIS !" : "TU LE CROIS ? CLIQUE !", Mathf.Lerp(_lvOld.pape.who == p.who ? _lvOld.pape.left : 1f, p.left, _lvK));
                else PpQuestion(r, null, "", "", 0f);
                bool wanted = play && !yes && (asked || first); PpHands(r, now, wanted, p.reel); tap(wanted && clicks < 2 ? (now * 1.6f) % 1f < 0.5f ? 'G' : 'N' : ' ');

                // ---- l'antenne
                if (LiveNew(0, p.stamp))
                {
                    shotAt = now; bool proof = p.kind == F.LivePape.Proof, scandal = p.kind == F.LivePape.Scandal, scales = p.shotWhat == 1;
                    LivePop(1455f, 236f, proof ? "PREUVE !" : scandal ? "SCANDALE !" : scales ? "MANQUÉ !" : "FAUSSE ALERTE !", proof ? UiKit.Ochre : scandal ? PpHot : UiKit.Hex(0xd9cfb4), 620f); LiveShake(proof ? 6f : scandal ? 14f : 3f);
                    if (proof) { Sfx.Play("mini_photo", 1f); Sfx.Play("mini_foule_oh", 0.7f, 1f, 0.1f); Sfx.Play("mini_mue", 0.7f, 1f, 0.15f); }
                    else if (scandal) { Sfx.Play("mini_photo", 0.8f); Sfx.Play("mini_foule_hou", 0.9f, 1f, 0.1f); for (int i = 0; i < p.scandals; i++) Sfx.Play("foire_ferraille", 0.6f, 0.9f + 0.1f * i, 0.75f + 0.2f * i); }
                    else Sfx.Play(scales ? "foire_rate" : "foire_faux", 0.5f);
                    told = p.kind == F.LivePape.Unheard ? Who(p.shotSeat) + " DISAIT VRAI !" : p.kind == F.LivePape.Missed ? p.shotSeat < 0 ? "Personne n'a cliqué." : Who(p.shotSeat) + " AVAIT ÇA À L'ÉCRAN." : PapeSays[Mathf.Clamp(p.shotCam, 0, 3), Mathf.Clamp(p.shotWhat, 0, 3)];
                    said.fontSize = 29f; LbPut(said, Deck.Rules.Loc.T(told), p.shotSeat < 0 ? 20f : 104f, 4f, p.shotSeat < 0 ? 650f : 570f, 84f, 16f); SeSwap(by, LiveFace(At(p.shotSeat)));
                }
                float since = now - shotAt; bool cut = !asked && since < (over ? 1.6f : PpLook), won = over && _lv.level == 2, talk = !cut && !asked && !over && _liveT >= 0f; int beat = Mathf.FloorToInt(now * 2.6f);
                snow.enabled = doubt.enabled = asked; if (asked) { float k = Mathf.Floor(now * 14f); snow.uvRect = new Rect(0.3f * Mathf.Repeat(k * 0.37f, 1f), 0.3f * Mathf.Repeat(k * 0.61f, 1f), 0.7f, 0.7f); doubt.transform.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(now * 9f)); }
                PpSwap(wide, cut ? PapeShot(p.shotCam, p.shotWhat) : won ? pose[2] : talk && beat % 5 < 3 && beat % 2 == 1 ? pose[1] : pose[0]); PapeFrame(wide, 690, 426, cut ? 1.02f + 0.05f * since : won ? 1.06f + 0.03f * Mathf.Sin(now * 5f) : 1.02f, 0, won ? 6f * Mathf.Abs(Mathf.Sin(now * 5f)) : 0f);
                Color g = p.kind == F.LivePape.Proof ? new Color(1f, 0.91f, 0.69f, 1f) : LiveRed; g.a = cut && p.kind <= F.LivePape.Proof ? Mathf.Clamp(0.7f - since * 2.4f, 0f, 0.7f) : 0f; glow.color = g;
                if (talk && line != p.line) { line = p.line; speech.fontSize = 27f; LbPut(speech, Deck.Rules.Loc.T(PapeLines[line % PapeLines.Length]), 20f, 4f, 650f, 84f, 16f); Sfx.Play("mini_discours", 0.5f, 0.96f + 0.05f * (line % 3)); }
                if (sub.gameObject.activeSelf != (cut || talk)) sub.gameObject.SetActive(cut || talk); speech.enabled = talk; said.enabled = cut; CuShow(by, cut && p.shotSeat >= 0);
                // les chaises : une par scandale ; à la fin, si c'est perdu, la foule n'arrête plus
                bool rage = over && _lv.level == 0 && !cut; float thrown = rage ? Mathf.Repeat(now - overAt, 1.5f) : p.kind == F.LivePape.Scandal ? since - 0.25f : 9f;
                for (int i = 0; i < chair.Length; i++)
                {
                    float c = (thrown - 0.2f * i) / 0.75f; bool on = c > 0f && c < 1f && (rage || cut && i < p.scandals); CuShow(chair[i], on); if (!on || chair[i] == null) continue;
                    LivePut(chair[i], Mathf.Lerp(90f + 250f * i, 345f, c), Mathf.Lerp(470f, 190f, c) - 300f * c * (1f - c)); LiveTurn(chair[i], (i % 2 == 0 ? 560f : -560f) * c); chair[i].transform.localScale = Vector3.one * Mathf.Lerp(1.1f, 0.42f, c);
                }

                // ---- les scandales, les ampoules : qui a cliqué, puis qui avait cliqué, tant que la photo est là
                for (int i = 0; i < bad0.Length; i++) { bool on = i < p.scandals; CuShow(bad0[i], !on); CuShow(bad1[i], on); }
                for (int i = 0; i < seats.Count; i++)
                {
                    int s = seats[i].player; List<int> list = asked ? p.hit : cut ? p.with : null; bool on = list != null && s < list.Count && list[s] == 1 || asked && s == me && yes;
                    if (on && lit[i] < 0f) { lit[i] = now; if (asked && s != me && s != p.who) Sfx.Play("clic", 0.7f, 0.8f + 0.12f * i); } else if (!on) lit[i] = -100f;
                    CuShow(bulb0[i], !on); CuShow(bulb1[i], on); if (on && bulb1[i] != null) bulb1[i].transform.localScale = Vector3.one * (1f + 0.2f * Mathf.Clamp01(1f - (now - lit[i]) / 0.25f));
                }
                if (!play || !_fairClick || now - r.pressed < 0.3f) return;
                r.pressed = now; clicks++; _liveAct = F.LivePape.Press; Sfx.Play("mini_gros_bouton", 0.9f);
            });
        }
    }
}
