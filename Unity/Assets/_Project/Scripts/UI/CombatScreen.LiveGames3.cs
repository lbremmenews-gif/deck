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
    /// Les mini-jeux du lot 3 : la Radio des Nombres, le Direct du Pape Reptilien. Chaque écran ne montre que ce que l'hôte lui envoie : MES deux
    /// chiffres, MA caméra. Les mesures sont celles de Docs/maquette-vfx/minijeux3.js (les images) et minijeuxfilm3.js (l'aperçu en film).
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

        private TextMeshProUGUI LiveOutlined(TextMeshProUGUI t, float width = 0.22f) { t.outlineWidth = width; t.outlineColor = new Color32(29, 26, 35, 255); return t; }

        private static void LiveText(TextMeshProUGUI t, string s) { if (t.text != s) t.text = s; }

        // ================================================================== LA RADIO DES NOMBRES

        private const float RadioHinge = 1872f;      // le bord de la porte où sont ses gonds
        private static Vector2 RadioKey(int i) => new Vector2(1555f + (i % 3 - 1) * 146f, 480f + (i / 3 - 1) * 124f);
        /// <summary>La voix d'enfant dit le chiffre dans la langue du joueur.</summary>
        private static string RadioVoice(int digit) => "mini_chiffre_" + digit + (LocBoot.Language == Loc.French ? "" : "_" + LocBoot.Language);

        /// <summary>L'œil vert du poste : plus la voix est proche, plus il se ferme (de 0 à 1). Deux moitiés partent du haut, le coin noir reste en bas.</summary>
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

        /// <summary>L'aiguille rouge derrière le verre. u : 0 tout à gauche du cadran, 1 tout à droite.</summary>
        private Action<float> RadioNeedle(RectTransform parent)
        {
            RectTransform rt = UiKit.Rect("Aiguille", parent); PlaceTL(rt, 606, 412, 28, 230);
            FairBox(rt, 7, 14, 14, 214, UiKit.Ink); FairBox(rt, 10, 17, 8, 208, LiveRed);
            Image rim = Img(rt, "visee_point", "Bord du bouton"); rim.color = UiKit.Ink; Place(rim.rectTransform, 14, 14, 26, 26);
            Image knob = Img(rt, "visee_point", "Bouton"); knob.color = LiveRed; Place(knob.rectTransform, 14, 14, 18, 18);
            return u => { if (rt != null) LivePut(rt, F.LiveRadio.DialX0 + (F.LiveRadio.DialX1 - F.LiveRadio.DialX0) * u, 527f); };
        }

        /// <summary>La poupée posée sur le poste. Elle tremble quand elle parle, un peu quand on approche de sa voix.</summary>
        private Action<float, bool, float> RadioDoll(RectTransform parent)
        {
            Image doll = ToyPiece(parent, "mini_radio_poupee", 142, 82, 252, 336, 0.5f, 0.86f);
            return (now, says, near) =>
            {
                if (doll == null) return;
                doll.transform.localScale = Vector3.one * (says ? 1f + 0.03f * Mathf.Abs(Mathf.Sin(now * 13f)) : 1f);
                doll.transform.localEulerAngles = new Vector3(0, 0, says ? 2.4f * Mathf.Sin(now * 26f) : 1.2f * Mathf.Sin(now * 1.3f) + near * 1.5f * Mathf.Sin(now * 40f));
            };
        }

        private void RadioBuild(RectTransform world, RectTransform top)
        {
            Color led = UiKit.Hex(0x86e0b4), hot = UiKit.Hex(0xf0624a), violet = UiKit.Hex(0x7a5a9c), faded = UiKit.Hex(0x8a8278);
            const int Max = 12;   // deux chiffres par joueur : huit à quatre ; on garde de la place
            Action<float> eye = RadioEye(world), needle = RadioNeedle(world); Action<float, bool, float> doll = RadioDoll(world);
            // ce que dit la poupée : le chiffre, son nom, et ce qu'il reste à écouter
            TextMeshProUGUI hiss = LiveOutlined(FairTxt(world, "KCHHH…", 380, 130, 320, 90, 50, UiKit.Cream)), said = LiveOutlined(LiveDigit(world, "8", 410, 96, 260, 140, 136, UiKit.Cream)), word = LiveOutlined(FairTxt(world, "", 400, 212, 280, 48, 34, UiKit.Ochre));
            hiss.textWrappingMode = word.textWrappingMode = TextWrappingModes.NoWrap;
            Image hearB = FairBox(world, 440, 262, 200, 16, UiKit.Ink, "Écoute"), hearF = FairBox(hearB.transform, 3, 3, 194, 10, UiKit.Ochre); hearF.rectTransform.pivot = new Vector2(0f, 0.5f);
            // la feuille : les places du code, et ce que j'ai noté
            TextMeshProUGUI tell = FairTxt(world, "", 150, 720, 920, 50, 31, UiKit.Ink); tell.enableAutoSizing = true; tell.fontSizeMin = 20f; tell.fontSizeMax = 31f;
            var box = new RectTransform[Max]; var edge = new Image[Max]; var paper = new Image[Max]; var note = new TextMeshProUGUI[Max];
            for (int i = 0; i < Max; i++)
            {
                box[i] = UiKit.Rect("Case " + (i + 1), world); PlaceTL(box[i], 0, 776, 96, 112);
                edge[i] = FairBox(box[i], 0, 0, 96, 112, UiKit.Ink, "Bord"); paper[i] = FairBox(box[i], 5, 5, 86, 102, UiKit.Hex(0xfffdf4), "Papier");
                FairTxt(box[i], (i + 1).ToString(), 6, 3, 34, 28, 20, faded); note[i] = LiveDigit(box[i], "", 6, 14, 84, 90, 70, LiveRed);
            }
            // derrière la porte, la même pièce ; la porte elle-même, avec tout ce qu'elle porte, pivote sur ses gonds
            RawImage beyond = LiveDecor(world, "mini_radio_ouverte", 688, 834, UiKit.Hex(0x2a3330)); PlaceTL(beyond.rectTransform, 1222, 128, 688, 834); beyond.enabled = false;
            RectTransform door = UiKit.Rect("Battant", world); PlaceTL(door, 0, 0, StageW, StageH); door.pivot = new Vector2(RadioHinge / StageW, 0.5f); door.anchoredPosition = new Vector2(RadioHinge, -StageH * 0.5f);
            RawImage leaf = LiveDecor(door, "mini_radio", 628, 826, UiKit.Hex(0x7f8f86)); PlaceTL(leaf.rectTransform, 1246, 126, 628, 826); leaf.uvRect = new Rect(1246f / 1920f, 1f - 952f / 1080f, 628f / 1920f, 826f / 1080f); leaf.enabled = false;
            var slot = new Image[Max]; var typed = new TextMeshProUGUI[Max];
            for (int i = 0; i < Max; i++) { slot[i] = FairBox(door, 0, 162, 54, 64, UiKit.Hex(0x1a2a26), "Chiffre " + (i + 1)); typed[i] = LiveDigit(slot[i].transform, "", 0, -2, 54, 66, 50, led); }
            Image caret = FairBox(door, 0, 212, 40, 7, led, "Curseur"), jam = FairBox(door, 1290, 154, 530, 80, new Color(0.63f, 0.1f, 0.08f, 0.5f), "Bloqué");
            TextMeshProUGUI want = FairTxt(door, "", 1290, 248, 530, 40, 28, UiKit.Ink); want.enableAutoSizing = true; want.fontSizeMin = 17f; want.fontSizeMax = 28f; want.textWrappingMode = TextWrappingModes.NoWrap;
            var key = new RectTransform[F.LiveRadio.Keys]; var face = new Image[F.LiveRadio.Keys]; var glove = new Image[F.LiveRadio.Keys]; var paw = new Image[F.LiveRadio.Keys]; var at = new float[F.LiveRadio.Keys]; string hero = FairHero();
            for (int i = 0; i < key.Length; i++)
            {
                Vector2 q = RadioKey(i); key[i] = UiKit.Rect("Touche " + (i + 1), door); PlaceTL(key[i], q.x - 65f, q.y - 55f, 130, 110);
                face[i] = ToyPiece(key[i], "mini_radio_touche", 0, 0, 130, 110); LiveDigit(key[i], (i + 1).ToString(), 15, 5, 100, 90, 62, UiKit.Ink);
            }
            for (int i = 0; i < key.Length; i++)
            {
                Vector2 q = RadioKey(i);
                glove[i] = ToyPiece(door, "mini_radio_gant", q.x - 12f, q.y - 6f, 86, 112, 0.43f, 0.1f); paw[i] = ToyPiece(door, "mini_ouija_patte_" + hero, q.x - 55f, q.y + 8f - 0.11f * 184f, 140, 184, 0.5f, 0.11f);
                if (glove[i] != null) glove[i].enabled = false; if (paw[i] != null) paw[i].enabled = false;
            }
            var lamp0 = new Image[F.LiveRadio.MaxStrikes]; var lamp1 = new Image[F.LiveRadio.MaxStrikes];
            for (int i = 0; i < lamp0.Length; i++) { lamp0[i] = ToyPiece(door, "mini_radio_alarme_0", 1375 + 130 * i, 742, 100, 106); lamp1[i] = ToyPiece(door, "mini_radio_alarme_1", 1375 + 130 * i, 742, 100, 106); if (lamp1[i] != null) lamp1[i].enabled = false; }
            Image cryB = FairBox(top, 1300, 942, 510, 40, new Color(0.05f, 0.04f, 0.07f, 0.85f), "Aide"); TextMeshProUGUI cry = FairTxt(cryB.transform, "Clic droit sur une touche : crier ce chiffre.", 5, 0, 500, 40, 23, UiKit.Cream); cry.enableAutoSizing = true; cry.fontSizeMin = 14f; cry.fontSizeMax = 23f;
            LiveTimer(top, 84, 122);

            int laid = 0, flKey = -1; bool flOk = false, tuneOn = false; float flAt = -10f, noteAt = -10f, hissAt = -10f, voiceAt = -10f, overAt = -1f; string keys = "";
            _mapAnim.Add((now, st) =>
            {
                if (_lv == null || tell == null || door == null) return;
                F.RadioV r = _lv.radio; bool over = _lv.over, play = !over && _liveT >= 0f, says = r.saying > 0 && !over; int n = Mathf.Clamp(r.length, 1, Max);
                if (over && overAt < 0f) overAt = now;
                if (laid != n)
                {
                    laid = n;
                    for (int i = 0; i < Max; i++)
                    {
                        box[i].gameObject.SetActive(i < n); slot[i].gameObject.SetActive(i < n);
                        LivePut(box[i], 620f + (i - (n - 1) * 0.5f) * 108f, 832f); LivePut(slot[i], 1555f + (i - (n - 1) * 0.5f) * 64f, 194f);
                    }
                }
                if (LiveNew(0, r.stamp))
                {
                    flAt = now; flKey = r.stampKey - 1; flOk = r.stampOk;
                    if (flOk) { Sfx.Play("mini_touche", 1f); Sfx.Play("mini_lettre", 0.7f, 0.9f + 0.07f * r.typed.Length); LivePop(1555f, 250f, r.stampKey.ToString(), UiKit.Ochre); }
                    else { Sfx.Play("mini_alarme", 0.9f); LiveShake(18f); LivePop(1490f, 430f, "ALARME !", hot); }
                }
                if (LiveNew(1, r.pos.Count)) { noteAt = now; Sfx.Play("mini_crayon", 0.8f); }
                // le poste
                float tune = r.done || over ? 0f : r.tune;
                eye(r.done || over ? 0f : Mathf.Lerp(0.2f, 1f, tune)); needle(Mathf.Lerp(_lvOld.radio.needle, r.needle, _lvK)); doll(now, says, tune);
                said.enabled = word.enabled = hearB.enabled = hearF.enabled = says;
                if (says)
                {
                    LiveText(said, r.saying.ToString()); LiveText(word, F.LiveRadio.Words[Mathf.Clamp(r.saying, 0, 9)]); LivePut(said, 540f + 5f * Mathf.Sin(now * 31f), 166f);
                    hearF.rectTransform.sizeDelta = new Vector2(194f * r.hear, 10f); LivePut(hearF, 3f, 8f);
                }
                hiss.enabled = play && !says && !r.done && r.tune > 0.05f;
                if (hiss.enabled) { hiss.color = new Color(UiKit.Cream.r, UiKit.Cream.g, UiKit.Cream.b, 0.4f + 0.6f * r.tune); LivePut(hiss, 540f + 6f * Mathf.Sin(now * 53f), 175f); }
                if (play && !tuneOn) { tuneOn = true; Sfx.Play("mini_boite", 0.45f); }
                if (play && !r.done && now - hissAt > 0.95f) { hissAt = now; Sfx.Play("mini_souffle_radio", 0.12f + 0.3f * (1f - r.tune)); }
                if (!says) voiceAt = -10f; else if (now - voiceAt > 1.05f) { voiceAt = now; Sfx.Play(RadioVoice(r.saying), 1f); }
                // la feuille
                LiveText(tell, _liveT < 0f ? "" : r.done ? "Dis tes deux chiffres aux autres, avec leur place." : says ? "Ne bouge plus : la voix parle." : r.tune > 0.05f ? "Tu chauffes : l'œil vert se ferme." : "Garde le clic sur le cadran, et cherche la voix.");
                tell.color = says ? LiveRed : UiKit.Ink;
                for (int i = 0; i < n; i++)
                {
                    int mine = r.pos.IndexOf(i); bool done = i < r.typed.Length;
                    edge[i].color = i == r.typed.Length && !over ? LiveRed : UiKit.Ink; paper[i].color = done ? UiKit.Hex(0xd9cfb4) : UiKit.Hex(0xfffdf4);
                    LiveText(note[i], mine >= 0 && mine < r.digits.Count ? r.digits[mine].ToString() : i < r.code.Length ? r.code[i].ToString() : done ? r.typed[i].ToString() : "");
                    note[i].color = mine >= 0 ? LiveRed : i < r.code.Length ? violet : faded; note[i].fontSize = mine >= 0 ? 70f : 54f;
                    float u = mine >= 0 && mine == r.pos.Count - 1 ? 1f - Mathf.Clamp01((now - noteAt) / 0.4f) : 0f; note[i].transform.localScale = Vector3.one * (1f + 1.1f * u * u);
                    LiveText(typed[i], done ? r.typed[i].ToString() : "");
                }
                // la porte
                caret.enabled = !over && r.jam <= 0f && r.typed.Length < n && Mathf.Repeat(now * 2f, 1f) < 0.6f; LivePut(caret, 1555f + (r.typed.Length - (n - 1) * 0.5f) * 64f, 215f);
                jam.enabled = r.jam > 0f; jam.color = new Color(0.63f, 0.1f, 0.08f, 0.45f + 0.35f * Mathf.Sin(now * 20f));
                LiveText(want, !play ? "" : r.jam > 0f ? "Le clavier est bloqué." : r.typed.Length == 0 ? "Il manque le 1er chiffre." : "Il manque le " + (r.typed.Length + 1) + "e chiffre.");
                int hover = -1;
                if (play) for (int i = 0; i < key.Length; i++) { Vector2 q = RadioKey(i); if (Mathf.Abs(_fairMx - q.x) < 68f && Mathf.Abs(_fairMy - q.y) < 58f) hover = i; }
                for (int i = 0; i < key.Length; i++)
                {
                    Vector2 q = RadioKey(i); char c = i < r.keys.Length ? r.keys[i] : '0', was = i < keys.Length ? keys[i] : '0';
                    if (c != was && c != '0') { at[i] = now; Sfx.Play("clic", 0.8f, 0.8f); }
                    bool flash = i == flKey && now - flAt < 0.45f, down = c == '2' || flash;
                    LivePut(key[i], q.x, q.y + (down ? 7f : 0f)); key[i].localScale = Vector3.one * (i == hover && r.jam <= 0f ? 1.04f : 1f);
                    if (face[i] != null) face[i].color = r.jam > 0f ? new Color(0.68f, 0.44f, 0.4f, 1f) : flash ? (flOk ? new Color(0.62f, 1f, 0.55f, 1f) : new Color(1f, 0.48f, 0.42f, 1f)) : c != '0' ? new Color(1f, 0.9f, 0.55f, 1f) : Color.white;
                    float up = 60f * (1f - Mathf.Clamp01((now - at[i]) / 0.14f));
                    if (glove[i] != null) { glove[i].enabled = c == '1'; LivePut(glove[i], q.x - 12f + 0.43f * 86f, q.y - 6f + 0.1f * 112f + up); glove[i].transform.localEulerAngles = new Vector3(0, 0, 11.5f + 2.3f * Mathf.Sin(now * 9f)); }
                    if (paw[i] != null) { paw[i].enabled = c == '2'; LivePut(paw[i], q.x + 15f, q.y + 8f + up); paw[i].transform.localEulerAngles = new Vector3(0, 0, -3.4f); }
                }
                keys = r.keys;
                for (int i = 0; i < lamp0.Length; i++) { bool on = i < r.strikes && !(r.jam > 0f && i == r.strikes - 1 && Mathf.Repeat(now * 5f, 1f) < 0.45f); if (lamp0[i] != null) lamp0[i].enabled = !on; if (lamp1[i] != null) lamp1[i].enabled = on; }
                // le code est bon : la porte s'ouvre
                float op = over && _lv.level == 2 ? Mathf.Clamp01((now - overAt - 0.25f) / 0.9f) : 0f;
                beyond.enabled = leaf.enabled = op > 0f; leaf.color = Color.Lerp(Color.white, new Color(0.55f, 0.55f, 0.55f, 1f), op); door.localScale = new Vector3(1f - 0.95f * op * op * (3f - 2f * op), 1f, 1f);
                if (cryB.gameObject.activeSelf != play) cryB.gameObject.SetActive(play);
                if (hover >= 0 && _fairClick && r.jam <= 0f) _liveAct = hover;
                else if (hover >= 0 && _liveRight) _liveAct = F.LiveRadio.Shout + hover;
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
            Color hot = UiKit.Hex(0xf0624a), night = new Color(0.03f, 0.05f, 0.05f, 0.75f);
            List<F.SeatV> seats = f.seats.OrderBy(s => s.player).ToList();
            // ma caméra : toujours la même image, et par moments autre chose
            RectTransform tv = LiveMask(world, "Mon écran", 100, 120, 900, 556);
            RawImage calm = LiveDecor(tv, "mini_pape_cam_00", 900, 556, UiKit.Hex(0xe0b08a)), other = LiveDecor(tv, "mini_pape_cam_01", 900, 556, UiKit.Hex(0x5f9a4f)); other.enabled = false;
            Image lines = ToyPiece(tv, "mini_garde_lignes", 0, 0, 900, 556); FairBox(tv, 0, 500, 900, 56, night, "Fond du nom");
            TextMeshProUGUI cam = FairTxt(tv, "", 26, 506, 390, 44, 27, UiKit.Cream, true, TextAlignmentOptions.MidlineLeft), only = FairTxt(tv, "Personne d'autre ne voit cette image.", 450, 506, 424, 44, 21, UiKit.Hex(0xb9d8bf), true, TextAlignmentOptions.MidlineRight);
            foreach (TextMeshProUGUI t in new[] { cam, only }) { t.enableAutoSizing = true; t.fontSizeMin = 14f; t.fontSizeMax = t.fontSize; t.textWrappingMode = TextWrappingModes.NoWrap; }
            // l'antenne : le balcon, ou ce que la table vient de montrer au monde
            RectTransform air = LiveMask(world, "À l'antenne", 1110, 150, 690, 426);
            RawImage wide = LiveDecor(air, "mini_pape_antenne_0", 690, 426, UiKit.Hex(0xb9b2a0)); ToyPiece(air, "mini_garde_lignes", 0, 0, 690, 426);
            Texture2D pose0 = GreyboxArt.Extra("Decors/mini_pape_antenne_0"), pose1 = GreyboxArt.Extra("Decors/mini_pape_antenne_1");
            Image glow = FairBox(air, 0, 0, 690, 426, new Color(1f, 0.91f, 0.69f, 0f), "Lueur"), subB = FairBox(air, 0, 346, 690, 80, new Color(0.03f, 0.03f, 0.05f, 0.84f), "Fond du sous-titre");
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
