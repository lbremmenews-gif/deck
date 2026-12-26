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

        private static readonly string[] PapeCams = { "CAMÉRA 1 : L'ŒIL", "CAMÉRA 2 : LA MAIN", "CAMÉRA 3 : LA BOUCHE", "CAMÉRA 4 : LA MITRE" };
        private static readonly string[] PapeLines =
        {
            "« Mes frères, mes sœurs, gardons notre sang-froid. »", "« On dit des choses sur moi. Cela glisse sur ma peau. »", "« Aimez-vous les uns les autres. Surtout les mouches. »", "« Il fait un peu frais, ici. Quelqu'un a une lampe chauffante ? »",
            "« Je n'ai pas changé. J'ai seulement mué. »", "« Ne cherchez pas la petite bête. Je l'ai mangée. »", "« Le Malin a la langue fourchue. La mienne est au repos. »", "« Heureux les cœurs tièdes, car ils ont une bouillotte. »",
            "« Je ne rampe devant personne. Enfin, pas en public. »", "« Allez en paix, et laissez la lumière allumée. »"
        };

        /// <summary>L'image d'une caméra du direct (0 l'œil, 1 la main, 2 la bouche, 3 la mitre). what : 0 calme, 1 la peau glisse, 2 et 3 une fausse alerte.</summary>
        private static Texture2D PapeShot(int cam, int what) => GreyboxArt.Extra("Decors/mini_pape_cam_" + Mathf.Clamp(cam, 0, 3) + Mathf.Clamp(what, 0, 3));

        /// <summary>Une image plus grande que son écran : le cadreur bouge toujours un peu.</summary>
        private static void PapeFrame(RawImage im, float w, float h, float zoom, float dx, float dy) { im.rectTransform.sizeDelta = new Vector2(w * zoom, h * zoom); LivePut(im, w * 0.5f + dx, h * 0.5f + dy); }

        /// <summary>À la consigne : l'œil, et de temps en temps l'autre œil dessous.</summary>
        private void PapeTeaser(RectTransform world)
        {
            RectTransform tv = LiveMask(world, "Mon écran", 100, 120, 900, 556);
            RawImage calm = LiveDecor(tv, "mini_pape_cam_00", 900, 556, UiKit.Hex(0xe0b08a)), scale = LiveDecor(tv, "mini_pape_cam_01", 900, 556, UiKit.Hex(0x5f9a4f));
            PapeFrame(calm, 900, 556, 1.05f, 0, 0); PapeFrame(scale, 900, 556, 1.05f, 0, 0); ToyPiece(tv, "mini_garde_lignes", 0, 0, 900, 556); ToyPiece(world, "mini_pape_bouton_0", 820, 726, 280, 227);
            _mapAnim.Add((now, st) => { if (scale != null) scale.color = new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Sin(now * 1.6f) * 3f - 1f)); });
        }

        private void PapeBuild(RectTransform world, RectTransform top, F.FlowView f)
        {
            Color hot = UiKit.Hex(0xf0624a), night = new Color(0.03f, 0.05f, 0.05f, 0.94f);
            List<F.SeatV> seats = f.seats.OrderBy(s => s.player).ToList();
            // ma caméra : toujours la même image, et par moments autre chose
            RectTransform tv = LiveMask(world, "Mon écran", 100, 120, 900, 556);
            RawImage calm = LiveDecor(tv, "mini_pape_cam_00", 900, 556, UiKit.Hex(0xe0b08a)), other = LiveDecor(tv, "mini_pape_cam_01", 900, 556, UiKit.Hex(0x5f9a4f)); other.enabled = false;
            Image lines = ToyPiece(tv, "mini_garde_lignes", 0, 0, 900, 556); FairBox(tv, 0, 500, 900, 56, night, "Fond du nom");
            TextMeshProUGUI cam = FairTxt(tv, "", 26, 506, 390, 44, 27, UiKit.Cream, true, TextAlignmentOptions.MidlineLeft), only = FairTxt(tv, "Personne d'autre ne la voit.", 450, 506, 424, 44, 21, UiKit.Hex(0xb9d8bf), true, TextAlignmentOptions.MidlineRight);
            foreach (TextMeshProUGUI t in new[] { cam, only }) { t.enableAutoSizing = true; t.fontSizeMin = 14f; t.fontSizeMax = t.fontSize; t.textWrappingMode = TextWrappingModes.NoWrap; }
            // l'antenne : le balcon, ou ce que la table vient de montrer au monde
            RectTransform air = LiveMask(world, "À l'antenne", 1110, 150, 690, 426);
            RawImage wide = LiveDecor(air, "mini_pape_antenne_0", 690, 426, UiKit.Hex(0xb9b2a0)); ToyPiece(air, "mini_garde_lignes", 0, 0, 690, 426);
            Texture2D pose0 = GreyboxArt.Extra("Decors/mini_pape_antenne_0"), pose1 = GreyboxArt.Extra("Decors/mini_pape_antenne_1");
            Image glow = FairBox(air, 0, 0, 690, 426, new Color(1f, 0.91f, 0.69f, 0f), "Lueur"), subB = FairBox(air, 0, 346, 690, 80, new Color(0.03f, 0.03f, 0.05f, 0.95f), "Fond du sous-titre");
            TextMeshProUGUI sub = FairTxt(air, "", 20, 350, 650, 72, 27, UiKit.Cream, false); sub.enableAutoSizing = true; sub.fontSizeMin = 18f; sub.fontSizeMax = 27f;
            // la pellicule des preuves, et les trois lampes des scandales
            var proof = new RawImage[F.LivePape.Shots]; var miss = new RectTransform[F.LivePape.Shots]; var num = new TextMeshProUGUI[F.LivePape.Shots];
            for (int i = 0; i < proof.Length; i++)
            {
                float x = 150f + 100f * i; num[i] = LiveDigit(world, (i + 1).ToString(), x, 806, 92, 92, 44, new Color(UiKit.Cream.r, UiKit.Cream.g, UiKit.Cream.b, 0.3f));
                proof[i] = LiveDecor(world, "mini_pape_cam_01", 92, 92, UiKit.Hex(0x5f9a4f)); PlaceTL(proof[i].rectTransform, x, 806, 92, 92); proof[i].uvRect = new Rect(172f / 900f, 0f, 556f / 900f, 1f); proof[i].enabled = false;
                miss[i] = UiKit.Rect("Manquée " + (i + 1), world); PlaceTL(miss[i], x, 806, 92, 92); miss[i].gameObject.SetActive(false);
                foreach (float a in new[] { 45f, -45f }) FairBox(miss[i], 8, 40, 76, 12, LiveRed, "Croix").transform.localEulerAngles = new Vector3(0, 0, a);
            }
            var bad0 = new Image[F.LivePape.MaxScandals]; var bad1 = new Image[F.LivePape.MaxScandals];
            for (int i = 0; i < bad0.Length; i++) { bad0[i] = ToyPiece(world, "mini_pape_voyant_0", 1372 + 68 * i, 628, 70, 70); bad1[i] = ToyPiece(world, "mini_pape_voyant_1", 1372 + 68 * i, 628, 70, 70); if (bad1[i] != null) bad1[i].enabled = false; }
            // le gros bouton, et l'ampoule de chacun
            Image up = ToyPiece(world, "mini_pape_bouton_0", 820, 726, 280, 227), down = ToyPiece(world, "mini_pape_bouton_1", 820, 726, 280, 227); if (down != null) down.enabled = false;
            var bulb0 = new Image[seats.Count]; var bulb1 = new Image[seats.Count]; var lit = new bool[seats.Count];
            for (int i = 0; i < seats.Count; i++)
            {
                float x = 1434f + (i - (seats.Count - 1) * 0.5f) * 140f;
                bulb0[i] = ToyPiece(world, "mini_pape_ampoule_0", x - 36f, 770, 72, 96, 0.5f, 1f); bulb1[i] = ToyPiece(world, "mini_pape_ampoule_1", x - 36f, 770, 72, 96, 0.5f, 1f); if (bulb1[i] != null) bulb1[i].enabled = false;
                RectTransform who = LiveToken(world, seats[i], 56f); who.gameObject.SetActive(true); LivePut(who, x, 912f);
            }
            TextMeshProUGUI need = FairTxt(world, "", 1136, 728, 596, 36, 24, UiKit.Ochre); need.textWrappingMode = TextWrappingModes.NoWrap; need.enableAutoSizing = true; need.fontSizeMin = 15f; need.fontSizeMax = 24f;
            Image helpB = FairBox(top, 552, 946, 592, 40, new Color(0.05f, 0.04f, 0.07f, 0.85f), "Aide"); TextMeshProUGUI help = FairTxt(helpB.transform, "Clic : passer à l'antenne. Clic droit : crier « Maintenant ! ».", 8, 0, 576, 40, 22, UiKit.Cream); help.textWrappingMode = TextWrappingModes.NoWrap; help.enableAutoSizing = true; help.fontSizeMin = 13f; help.fontSizeMax = 20f;
            LiveTimer(top, 1730, 662);

            int mine = -1, seen = 0, line = -1, airKind = 0, airCam = 0; float airAt = -10f, pressAt = -10f;
            _mapAnim.Add((now, st) =>
            {
                if (_lv == null || sub == null || calm == null) return;
                F.PapeV p = _lv.pape; bool over = _lv.over, play = !over && _liveT >= 0f;
                if (mine != p.cam) { mine = p.cam; calm.texture = PapeShot(mine, 0); if (calm.texture != null) calm.color = Color.white; LiveText(cam, PapeCams[Mathf.Clamp(mine, 0, 3)]); }
                if (LiveNew(0, p.stamp))
                {
                    airAt = now; airKind = p.stampKind; airCam = p.stampCam;
                    if (airKind == 1)
                    {
                        LivePop(1455f, 380f, "PREUVE !", UiKit.Ochre, 620f); LiveShake(6f); Sfx.Play("mini_photo", 1f); Sfx.Play("mini_foule_oh", 0.7f, 1f, 0.1f); Sfx.Play("mini_mue", 0.7f, 1f, 0.15f);
                    }
                    else { LivePop(1455f, 380f, "SCANDALE !", hot, 620f); LiveShake(14f); Sfx.Play("mini_foule_hou", 0.9f); }
                }
                if (LiveNew(1, p.reel.Length) && p.reel[p.reel.Length - 1] == '-') Sfx.Play("foire_faux", 0.35f);
                // ma caméra
                float z = 1.05f + 0.012f * Mathf.Sin(now * 0.7f), dx = 9f * Mathf.Sin(now * 0.9f), dy = 6f * Mathf.Cos(now * 1.1f);
                PapeFrame(calm, 900, 556, z, dx, dy); other.enabled = p.what > 0;
                if (p.what > 0)
                {
                    if (seen != p.what) { other.texture = PapeShot(p.cam, p.what); Sfx.Play("mini_point", 0.5f); }
                    PapeFrame(other, 900, 556, z, dx + 3f * Mathf.Sin(now * 37f), dy); other.color = new Color(1f, 1f, 1f, Mathf.Clamp01(p.u / 0.1f) * Mathf.Clamp01((1f - p.u) / 0.12f));
                }
                seen = p.what; if (lines != null) LivePut(lines, 450f, 278f + 8f * Mathf.Sin(st * 3f));
                // l'antenne
                float since = now - airAt; bool cut = since < 1.7f; int beat = Mathf.FloorToInt(now * 2.6f);
                Texture2D tex = cut ? PapeShot(airCam, airKind == 1 ? 1 : 0) : !over && beat % 5 < 3 && beat % 2 == 1 ? pose1 : pose0; if (wide.texture != tex && tex != null) { wide.texture = tex; wide.color = Color.white; }
                PapeFrame(wide, 690, 426, cut ? 1.02f + 0.1f * since : 1.02f, 0, 0);
                Color g = airKind == 1 ? new Color(1f, 0.91f, 0.69f, 1f) : LiveRed; g.a = cut ? Mathf.Clamp(0.75f - since * 2.4f, 0f, 0.75f) : 0f; glow.color = g;
                LiveText(sub, cut ? (airKind == 1 ? "Le monde entier a vu." : "Le monde entier a vu un vieux monsieur lire.") : _liveT < 0f ? "" : PapeLines[p.line % PapeLines.Length]);
                sub.color = !cut ? UiKit.Cream : airKind == 1 ? UiKit.Ochre : hot; subB.enabled = sub.text.Length > 0;
                if (play && line != p.line) { line = p.line; Sfx.Play("mini_discours", 0.5f, 0.96f + 0.05f * (line % 3)); }
                // les preuves, les scandales
                for (int i = 0; i < proof.Length; i++)
                {
                    bool past = i < p.reel.Length, ok = past && p.reel[i] != '-'; num[i].enabled = !past;
                    if (ok && !proof[i].enabled) { Texture2D pt = PapeShot(p.reel[i] - '0', 1); if (pt != null) { proof[i].texture = pt; proof[i].color = Color.white; } }
                    proof[i].enabled = ok; if (miss[i].gameObject.activeSelf != (past && !ok)) miss[i].gameObject.SetActive(past && !ok);
                }
                for (int i = 0; i < bad0.Length; i++) { bool on = i < p.scandals; if (bad0[i] != null) bad0[i].enabled = !on; if (bad1[i] != null) bad1[i].enabled = on; }
                // le bouton répond tout de suite ; l'ampoule de chacun dit qui vient de cliquer
                bool pushed = now - pressAt < 0.3f || p.cool > 0.8f; if (up != null) up.enabled = !pushed; if (down != null) down.enabled = pushed;
                for (int i = 0; i < seats.Count; i++)
                {
                    int s = seats[i].player; float q = s < p.lit.Count ? p.lit[s] : -1f; bool on = q >= 0f; bool me = _v != null && s == _v.playerId;
                    if (on && !lit[i] && !me) Sfx.Play("clic", 0.7f, 0.7f + 0.12f * i); lit[i] = on;
                    if (bulb0[i] != null) bulb0[i].enabled = !on; if (bulb1[i] != null) { bulb1[i].enabled = on; bulb1[i].transform.localScale = Vector3.one * (on ? 1f + 0.16f * Mathf.Clamp01(1f - q / 0.25f) : 1f); }
                }
                LiveText(need, p.need <= 0 ? "" : "Il faut " + p.need + " clics presque ensemble.");
                if (helpB.gameObject.activeSelf != play) helpB.gameObject.SetActive(play);
                if (!play) return;
                if (_fairClick) { if (p.cool <= 0f && now - pressAt > 0.3f) { _liveAct = F.LivePape.Press; pressAt = now; Sfx.Play("mini_gros_bouton", 0.9f); } else Sfx.Play("toc", 0.4f); }
                else if (_liveRight) _liveAct = F.LivePape.SayNow;
            });
        }
    }
}
