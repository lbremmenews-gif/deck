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
    /// Les mini-jeux du lot 2 : la Cassette Maudite, l'Effet Mandela, Zone 51. Chaque écran ne montre que ce que l'hôte lui envoie : MA bande, MON
    /// souvenir du salon, les jumelles seulement quand je les ai. Les mesures sont celles de Docs/maquette-vfx/minijeux2.js.
    /// </summary>
    public sealed partial class CombatScreen
    {
        /// <summary>Le petit portrait d'un joueur, bordé de noir (d'or pour moi) : il montre qui répond quoi. Son milieu se pose avec LivePut.</summary>
        private RectTransform LiveToken(RectTransform parent, F.SeatV s, float w)
        {
            float h = w * 81f / 52f; bool me = _v != null && s.player == _v.playerId;
            Image back = FairBox(parent, 0, 0, w + 8, h + 8, me ? UiKit.Ochre : UiKit.Ink, "Jeton " + s.name);
            RectTransform pr = UiKit.Rect("Portrait", back.transform); PlaceTL(pr, 4, 4, w, h);
            var ri = pr.gameObject.AddComponent<RawImage>(); ri.texture = _art != null ? _art.HeroCard(s.classId, out _) : null; ri.raycastTarget = false;
            if (ri.texture == null) ri.color = UiKit.Muted;
            back.gameObject.SetActive(false);
            return back.rectTransform;
        }

        private RectTransform LiveMask(RectTransform world, string name, float x, float y, float w, float h)
        {
            RectTransform m = UiKit.Rect(name, world); PlaceTL(m, x, y, w, h); m.gameObject.AddComponent<RectMask2D>();
            return m;
        }

        private RawImage LiveDecor(RectTransform parent, string decor, float w, float h, Color without)
        {
            RectTransform rt = UiKit.Rect(decor, parent);
            var ri = rt.gameObject.AddComponent<RawImage>(); ri.texture = GreyboxArt.Extra("Decors/" + decor); ri.raycastTarget = false;
            if (ri.texture == null) ri.color = without;
            PlaceTL(rt, 0, 0, w, h);
            return ri;
        }

        // ================================================================== LA CASSETTE MAUDITE

        private static readonly float[] CassetteX = { 593f, 837f, 1083f, 1327f };      // les quatre cassettes de l'étagère (milieu), à la hauteur 884
        private static readonly Color[] CassetteColors = { UiKit.Hex(0xd9402c), UiKit.Hex(0x3f6fd0), UiKit.Hex(0xf0c233), UiKit.Hex(0x3f9a5a) };
        /// <summary>La hauteur de chaque motif sur la bande, et ce que descend un motif sur deux.</summary>
        private static readonly float[,] CassetteY = { { 350, 20 }, { 312, 0 }, { 150, 0 }, { 150, 250 }, { 410, 0 }, { 150, 60 }, { 330, 24 }, { 180, 0 } };

        private static Vector2 CassettePlace(int motif, int n, int i)
        {
            float step = n <= 1 ? 0f : n == 2 ? 320f : n == 3 ? 240f : 200f;
            return new Vector2(450f + (i - (n - 1) * 0.5f) * step, CassetteY[motif, 0] + (i % 2) * CassetteY[motif, 1]);
        }

        /// <summary>Une image de la bande : son lieu en gris, et les choses à compter, les seules à avoir une couleur. count : de 0 (une) à 3 (quatre).</summary>
        private List<Image> CassetteShot(RectTransform at, int motif, int count, int color)
        {
            UiKit.Clear(at);
            var list = new List<Image>();
            LiveDecor(at, "mini_cassette_fond_" + motif, 900, 556, UiKit.Hex(0x77756f));
            for (int i = 0; i <= count; i++)
            {
                Vector2 p = CassettePlace(motif, count + 1, i);
                Image im = ToyPiece(at, "mini_cassette_motif_" + motif, p.x - 120f, p.y - 150f, 240, 300, 0.5f, motif == 7 ? 0f : motif == 2 ? 0f : motif == 3 || motif == 5 ? 0.5f : 1f);
                if (im == null) continue;
                im.color = CassetteColors[color]; list.Add(im);
            }
            return list;
        }

        private void CassetteBuild(RectTransform world, RectTransform top, F.FlowView f)
        {
            Color green = UiKit.Hex(0x86e0b4), red = UiKit.Hex(0xf0624a);
            RectTransform tv = LiveMask(world, "Écran de la télévision", 510, 100, 900, 556);
            RectTransform shot = UiKit.Rect("Image de la bande", tv); PlaceTL(shot, 0, 0, 900, 556);
            RawImage snow = LiveDecor(tv, "mini_cassette_neige", 900, 556, UiKit.Hex(0x8a8a8a));
            Image dim = FairBox(tv, 0, 0, 900, 556, new Color(0.03f, 0.05f, 0.05f, 0f), "Écran sombre");
            Image lines = ToyPiece(tv, "mini_garde_lignes", 0, 0, 900, 556);
            Image bar = FairBox(tv, 0, 0, 900, 44, new Color(1f, 1f, 1f, 0.35f), "La bande saute");
            TextMeshProUGUI osd = LiveFit(FairTxt(tv, "", 30, 16, 460, 44, 30, green, true, TextAlignmentOptions.MidlineLeft), 17f, true), num = LiveFit(FairTxt(tv, "", 530, 16, 340, 44, 30, green, true, TextAlignmentOptions.MidlineRight), 17f, true);
            osd.outlineWidth = num.outlineWidth = 0.2f; osd.outlineColor = num.outlineColor = new Color32(8, 13, 13, 255);   // il se lit aussi sur une image claire
            Image tellBack = FairBox(tv, 0, 486, 900, 70, new Color(0.03f, 0.05f, 0.05f, 0.8f), "Fond de la ligne");
            TextMeshProUGUI tell = LiveFit(FairTxt(tv, "", 20, 490, 860, 62, 34, UiKit.Cream), 17f, true); tellBack.enabled = false;
            TextMeshProUGUI ask = FairTxt(tv, "", 60, 170, 780, 190, 76, UiKit.Cream); Gothic(ask, "Combien ?"); ask.enableAutoSizing = true; ask.fontSizeMin = 40f; ask.fontSizeMax = 78f; ask.text = "";
            // les cinq lampes du poste : une par question
            var lamps = new Image[F.LiveCassette.Shots];
            for (int i = 0; i < lamps.Length; i++)
            {
                Image rim = Img(world, "visee_point", "Lampe " + i); rim.color = UiKit.Ink; Place(rim.rectTransform, 748 + i * 50, 692, 34, 34);
                lamps[i] = Img(world, "visee_point", "Ampoule " + i); Place(lamps[i].rectTransform, 748 + i * 50, 692, 24, 24);
            }
            TextMeshProUGUI clock = FairTxt(world, "", 1134, 720, 144, 48, 34, green);
            // les quatre cassettes de l'étagère : les réponses
            var tapes = new Image[4]; var words = new TextMeshProUGUI[4]; var bands = new Image[4]; var glow = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                glow[i] = FairBox(world, CassetteX[i] - 122, 804, 244, 160, UiKit.Ochre, "Contour " + i); glow[i].enabled = false;
                tapes[i] = ToyPiece(world, "mini_cassette_bande", CassetteX[i] - 116, 810, 232, 148);
                RectTransform on = tapes[i] != null ? tapes[i].rectTransform : FairBox(world, CassetteX[i] - 116, 810, 232, 148, UiKit.Ink).rectTransform;
                bands[i] = FairBox(on, 27, 17, 178, 44, Color.white, "Couleur"); bands[i].enabled = false;
                words[i] = FairTxt(on, "", 26, 15, 180, 48, 34, UiKit.Ink); words[i].enableAutoSizing = true; words[i].fontSizeMin = 16f; words[i].fontSizeMax = 34f;
            }
            var tokens = f.seats.OrderBy(s => s.player).ToDictionary(s => s.player, s => LiveToken(world, s, 40f));
            Image phone0 = ToyPiece(world, "mini_cassette_telephone", 1536, 452, 340, 300, 0.5f, 0.92f), phone1 = ToyPiece(world, "mini_cassette_telephone_1", 1536, 452, 340, 300, 0.5f, 0.92f);
            if (phone1 != null) phone1.enabled = false;
            TextMeshProUGUI dring = LiveFit(FairTxt(world, "DRING !", 1458, 376, 340, 80, 58, UiKit.Ochre), 30f, true); dring.enabled = false; dring.outlineWidth = 0.22f; dring.outlineColor = new Color32(29, 26, 35, 255);

            int seen = -9, count = -1; float ringAt = -10f; var items = new List<Image>(); var home = new List<Vector2>(); bool hopped = false;
            _mapAnim.Add((now, st) =>
            {
                if (_lv == null || tell == null || snow == null) return;
                F.CassetteV k = _lv.cassette; bool over = _lv.over, tape = k.phase == 0 && k.shot >= 0, reply = k.phase == 3;
                // l'image à l'écran : ma bande, puis, à chaque réponse, la vraie
                int key = tape ? (k.snow ? 500 + k.shot : k.shot * 1000 + k.motif * 100 + k.count * 10 + k.color + 10000) : reply ? 90000 + k.q : -1;
                if (key != seen)
                {
                    bool first = seen == -9; seen = key;
                    items.Clear(); home.Clear(); UiKit.Clear(shot);
                    if ((tape && !k.snow) || reply) { items = CassetteShot(shot, k.motif, k.count, k.color); foreach (Image im in items) home.Add(im.rectTransform.anchoredPosition); }
                    if (tape) Sfx.Play(first || k.shot == 0 ? "mini_bande" : "mini_saut", 0.8f);
                }
                for (int i = 0; i < items.Count; i++)
                {
                    if (items[i] == null) continue;
                    float ph = now * 1.7f + i * 1.9f; bool fly = k.motif == 3;
                    items[i].transform.localEulerAngles = new Vector3(0, 0, fly ? 26f * Mathf.Sin(ph * 0.7f) : (k.motif == 7 ? 4f : 1.6f) * Mathf.Sin(ph));
                    items[i].rectTransform.anchoredPosition = home[i] + (fly ? new Vector2(16f * Mathf.Sin(ph * 2.3f), 12f * Mathf.Cos(ph * 3.1f)) : k.motif == 5 ? new Vector2(0f, 8f * Mathf.Sin(ph * 0.8f)) : Vector2.zero);
                }
                // la neige : toute la bande quand elle est brouillée, un voile entre deux images et pendant les questions
                float cut = tape ? Mathf.Clamp01(1f - k.u / 0.09f) : 0f;
                snow.color = new Color(1f, 1f, 1f, tape && k.snow ? 1f : tape ? cut : reply ? 0f : 0.16f);
                // un morceau de la neige, jamais au-delà de son bord : Unity y étire la dernière colonne en longues rayures (vu sur le PC le 24 décembre)
                int frame = Mathf.FloorToInt(now * 24f); float sx = (frame * 7 % 13) / 13f * 0.3f, sy = (frame * 5 % 11) / 11f * 0.3f; bool rx = frame % 2 == 1, ry = frame % 3 != 0;
                snow.uvRect = new Rect(rx ? sx + 0.7f : sx, ry ? sy + 0.7f : sy, rx ? -0.7f : 0.7f, ry ? -0.7f : 0.7f);
                dim.color = new Color(0.03f, 0.05f, 0.05f, tape || reply ? 0f : 0.62f);
                bool hop = tape && k.hop; float kick = hop ? 12f * Mathf.Sin(now * 61f) * (Mathf.Sin(now * 7f) > 0.2f ? 1f : 0.15f) : 0f;
                LivePut(shot, 450f + kick, 278f + (hop ? 9f * Mathf.Sin(now * 43f) : 0f));
                bar.enabled = hop; if (hop) LivePut(bar, 450f, 556f - (now * 340f) % 600f);
                if (hop && !hopped) Sfx.Play("mini_neige", 0.5f); hopped = hop;
                if (lines != null) LivePut(lines, 450f, 278f + 8f * Mathf.Sin(st * 3f));
                string o = tape ? "LECTURE" : k.phase >= 2 ? "QUESTION " + (k.q + 1) + " SUR " + F.LiveCassette.Shots : "", n = tape ? "IMAGE " + (k.shot + 1) + " SUR " + F.LiveCassette.Shots : "";
                if (osd.text != o) osd.text = o; if (num.text != n) num.text = n;
                string say = tape ? (k.snow ? "Ta bande est brouillée. Les autres ont vu l'image." : k.hop ? "Ta bande saute : tu as peut-être mal vu." : "") : k.phase == 2 ? "Clique ta réponse. La plus montrée compte." : reply ? "C'était bien cette image." : "";
                if (tell.text != say) tell.text = say; tellBack.enabled = say.Length > 0;
                string q = k.phase == 1 ? "Le téléphone sonne…" : k.phase == 2 && k.q >= 0 ? F.LiveCassette.Ask(k.qMotif, k.qKind) : "";
                if (ask.text != q) ask.text = q;
                for (int i = 0; i < lamps.Length; i++) if (lamps[i] != null) lamps[i].color = i >= k.marks.Length ? UiKit.Hex(0x5b2a24) : k.marks[i] == '1' ? UiKit.Hex(0xf6d04f) : UiKit.Hex(0x1d1a23);
                // l'heure du magnétoscope : ce qui reste pour répondre
                string cl = tape ? "0:0" + Mathf.Clamp(k.shot * 2 + (int)(k.u * 2f), 0, 9) : k.phase == 2 ? "0:0" + Mathf.Clamp(Mathf.CeilToInt((1f - k.u) * F.LiveCassette.AskTime), 0, 9) : "0:00";
                if (clock.text != cl) { clock.text = cl; if (k.phase == 2 && (1f - k.u) * F.LiveCassette.AskTime < 3f) Sfx.Play("tictac", 0.5f); }
                clock.color = k.phase == 2 && (1f - k.u) * F.LiveCassette.AskTime < 3f ? red : green;
                // les cassettes et ceux qui les montrent
                int mine = _v != null && _v.playerId < k.votes.Count ? k.votes[_v.playerId] : -1, hover = -1;
                if (k.phase == 2 && !over) for (int i = 0; i < 4; i++) if (Mathf.Abs(_fairMx - CassetteX[i]) < 122f && _fairMy > 800f && _fairMy < 968f) hover = i;
                var slot = new int[4];
                for (int i = 0; i < 4; i++)
                {
                    string w = k.phase >= 2 ? F.LiveCassette.Option(k.qKind, i) : ""; if (words[i].text != w) words[i].text = w;
                    bool col = k.phase >= 2 && k.qKind == 1; bands[i].enabled = col; if (col) { bands[i].color = CassetteColors[i]; words[i].color = i == 2 ? UiKit.Ink : UiKit.Cream; } else words[i].color = UiKit.Ink;
                    bool good = reply && i == k.answer, bad = reply && i == k.chosen && k.chosen != k.answer;
                    glow[i].enabled = good || bad || (k.phase == 2 && i == mine) || i == hover; glow[i].color = good ? UiKit.Hex(0x7fce6a) : bad ? red : i == mine ? UiKit.Ochre : new Color(1f, 1f, 1f, 0.5f);
                    if (tapes[i] != null) tapes[i].color = k.phase < 2 ? UiKit.Hex(0x8d8590) : reply && !good && !bad ? UiKit.Hex(0xa49ca6) : Color.white;
                }
                foreach (KeyValuePair<int, RectTransform> t in tokens)
                {
                    if (t.Value == null) continue;
                    int v = k.phase >= 2 && t.Key < k.votes.Count ? k.votes[t.Key] : -1; bool on = v >= 0 && v < 4;
                    if (t.Value.gameObject.activeSelf != on) t.Value.gameObject.SetActive(on);
                    if (on) LivePut(t.Value, CassetteX[v] - 76f + 51f * slot[v]++, 920f);
                }
                // le téléphone : il sonne par deux fois, puis quelqu'un décroche
                bool ring = k.phase == 1 && k.u < 0.86f, lifted = k.phase >= 2;
                if (phone0 != null) { phone0.enabled = !lifted; phone0.transform.localEulerAngles = new Vector3(0, 0, ring && Mathf.Repeat(k.u * 2.2f, 1.1f) < 0.8f ? 4f * Mathf.Sin(now * 70f) : 0f); }
                if (phone1 != null) { phone1.enabled = lifted; phone1.transform.localEulerAngles = new Vector3(0, 0, k.phase == 2 ? 0.8f * Mathf.Sin(now * 13f) : 0f); }
                dring.enabled = ring && Mathf.Repeat(k.u * 2.2f, 1.1f) < 0.8f; dring.transform.localEulerAngles = new Vector3(0, 0, 6f + 3f * Mathf.Sin(now * 40f));
                if (ring && now - ringAt > 1.05f) { ringAt = now; Sfx.Play("mini_telephone", 1f); LiveShake(4f); }
                if (LiveNew(0, lifted ? 1 : 0)) Sfx.Play("mini_decroche", 0.9f);
                if (k.phase == 2 && count != k.q) { count = k.q; Sfx.Play("mini_voix", 0.9f, 0.94f + 0.04f * k.q); }
                if (LiveNew(1, k.reveal)) { bool ok = k.chosen == k.answer; LivePop(960f, 380f, ok ? "JUSTE !" : k.chosen < 0 ? "PAS D'ACCORD !" : "FAUX !", ok ? UiKit.Ochre : red); Sfx.Play(ok ? "foire_juste" : "foire_faux", 0.8f); if (!ok) LiveShake(10f); }
                if (hover >= 0 && _fairClick && _liveT >= 0f && hover != mine) { _liveAct = hover; Sfx.Play("clic", 0.7f); }
            });
        }

        // ================================================================== L'EFFET MANDELA

        /// <summary>Les neuf choses du salon, dans l'ordre de LiveMandela.ThingNames : x, y, largeur, hauteur.</summary>
        private static readonly float[,] MandelaRect = { { 838, 84, 244, 316 }, { 64, 196, 276, 612 }, { 396, 150, 196, 664 }, { 676, 328, 156, 190 }, { 1664, 196, 212, 676 }, { 1090, 300, 168, 218 }, { 1326, 168, 232, 352 }, { 684, 790, 236, 146 }, { 1040, 752, 196, 184 } };
        /// <summary>La hauteur des portraits de ceux qui montrent une chose : à côté d'elle, jamais dessus ce qui peut changer.</summary>
        private static readonly float[] MandelaToken = { 440, 526, 480, 556, 526, 556, 486, 746, 710 };
        private static readonly string[] MandelaPiece = { "portrait", "porte", "horloge", "chat", "lampe", "vase", "fenetre", "livres", "bocal" };
        /// <summary>Ce que chaque chose était avant de changer, dans son premier état et dans son second.</summary>
        private static readonly string[,] MandelaWas =
        {
            { "Il n'avait pas de monocle.", "Il avait un monocle." }, { "C'était la chambre 145.", "C'était la chambre 154." }, { "Elle marquait trois heures.", "Elle marquait neuf heures." },
            { "Il levait l'autre patte.", "Il levait l'autre patte." }, { "Son abat-jour était rouge.", "Son abat-jour était vert." }, { "Ses fleurs étaient rouges.", "Ses fleurs étaient jaunes." },
            { "On y voyait la lune.", "On y voyait une soucoupe." }, { "Il y en avait trois.", "Il y en avait quatre." }, { "Il n'y avait qu'un poisson.", "Il y avait deux poissons." }
        };

        /// <summary>Les neuf choses, dans leurs deux états ; l'écran n'en allume qu'un. Le fauteuil passe devant l'horloge.</summary>
        private Image[,] MandelaThings(RectTransform world)
        {
            var im = new Image[F.LiveMandela.Things, 2];
            for (int i = 0; i < F.LiveMandela.Things; i++)
                for (int s = 0; s < 2; s++) { im[i, s] = ToyPiece(world, "mini_mandela_" + MandelaPiece[i] + "_" + s, MandelaRect[i, 0], MandelaRect[i, 1], MandelaRect[i, 2], MandelaRect[i, 3], 0.5f, 1f); if (im[i, s] != null) im[i, s].enabled = s == 0; }
            ToyPiece(world, "mini_mandela_fauteuil", 440, 636, 270, 330);
            return im;
        }

        /// <summary>Un cadre d'or autour d'une chose (quatre traits, rien dessus).</summary>
        private Image[] LiveFrame(RectTransform parent, Color c)
        {
            var b = new Image[4]; for (int i = 0; i < 4; i++) { b[i] = FairBox(parent, 0, 0, 10, 10, c, "Cadre"); b[i].enabled = false; }
            return b;
        }

        private static void LiveFrameAt(Image[] b, bool on, float x, float y, float w, float h, float lw, Color c)
        {
            for (int i = 0; i < 4; i++) { if (b[i] == null) return; b[i].enabled = on; b[i].color = c; }
            if (!on) return;
            b[0].rectTransform.sizeDelta = b[1].rectTransform.sizeDelta = new Vector2(w + 2f * lw, lw); b[2].rectTransform.sizeDelta = b[3].rectTransform.sizeDelta = new Vector2(lw, h);
            LivePut(b[0], x + w * 0.5f, y - lw * 0.5f); LivePut(b[1], x + w * 0.5f, y + h + lw * 0.5f); LivePut(b[2], x - lw * 0.5f, y + h * 0.5f); LivePut(b[3], x + w + lw * 0.5f, y + h * 0.5f);
        }

        private void MandelaBuild(RectTransform world, RectTransform top, F.FlowView f)
        {
            Color red = UiKit.Hex(0xf0624a);
            Image[,] things = MandelaThings(world);
            Image[] hoverF = LiveFrame(world, UiKit.Cream), goodF = LiveFrame(world, UiKit.Ochre);
            var tokens = f.seats.OrderBy(s => s.player).ToDictionary(s => s.player, s => LiveToken(world, s, 44f));
            // le noir, et ce qui y regarde encore
            Image night = FairBox(world, -40, -40, StageW + 80, StageH + 80, new Color(0.02f, 0.015f, 0.04f, 0f), "Le noir");
            var eyes = new List<Image>(); var eyeAt = new[] { new Vector2(936, 232), new Vector2(986, 232), new Vector2(1758, 640), new Vector2(1794, 640), new Vector2(218, 700), new Vector2(246, 700), new Vector2(1362, 470), new Vector2(1386, 470) };
            foreach (Vector2 e in eyeAt) { Image d = Img(world, "visee_point", "Regard"); d.color = UiKit.Ochre; Place(d.rectTransform, e.x, e.y, 15, 19); d.enabled = false; eyes.Add(d); }
            TextMeshProUGUI hush = LiveFit(FairTxt(world, "", 460, 470, 1000, 100, 60, UiKit.Cream), 34f, true);
            // en haut à gauche : ce qu'il faut faire, et le temps qui reste
            Image head = FairBox(top, 32, 72, 590, 84, new Color(0.05f, 0.04f, 0.07f, 0.88f), "Consigne du moment");
            TextMeshProUGUI what = FairTxt(top, "", 48, 74, 558, 52, 34, UiKit.Cream);
            LiveFit(what, 18f, true);
            Image timeB = FairBox(top, 48, 130, 558, 16, UiKit.Ink), timeF = FairBox(timeB.transform, 3, 3, 552, 10, UiKit.Ochre); timeF.rectTransform.pivot = new Vector2(0f, 0.5f);
            // les trois salons, en haut à droite : retrouvé, raté, à venir
            var rooms = new Image[F.LiveMandela.Rounds];
            for (int i = 0; i < rooms.Length; i++) { Image rim = Img(top, "visee_point", "Salon " + i); rim.color = UiKit.Ink; Place(rim.rectTransform, 1724 + i * 62, 106, 48, 48); rooms[i] = Img(top, "visee_point", "Lampe " + i); rooms[i].color = UiKit.Hex(0x4a4252); Place(rooms[i].rectTransform, 1724 + i * 62, 106, 36, 36); }
            // la réponse, sur un papier, du côté où l'objet n'est pas
            Image paper = FairBox(top, 560, 780, 800, 176, UiKit.Hex(0xf1ead7), "Réponse"); UiKit.InkOutline(paper.gameObject, 5f);
            TextMeshProUGUI ans = FairTxt(paper.transform, "", 24, 10, 752, 74, 52, LiveRed), was = LiveFit(FairTxt(paper.transform, "", 24, 82, 752, 40, 28, UiKit.Ink, false), 18f, true), who = LiveFit(FairTxt(paper.transform, "", 24, 122, 752, 40, 26, LiveRed), 16f, true);
            Gothic(ans, "C'était"); ans.enableAutoSizing = true; ans.fontSizeMin = 30f; ans.fontSizeMax = 54f; ans.text = ""; paper.gameObject.SetActive(false);

            string shown = ""; var popAt = new float[F.LiveMandela.Things]; var pick = new int[8]; var pickAt = new float[8]; for (int i = 0; i < 8; i++) pick[i] = -1;
            bool toldBefore = false; var marks = new int[F.LiveMandela.Rounds];
            _mapAnim.Add((now, st) =>
            {
                if (_lv == null || night == null || what == null) return;
                F.MandelaV m = _lv.mandela; bool over = _lv.over, dark = m.phase == 1, find = m.phase == 2 && !over, reply = m.phase == 3;
                if (m.room != shown && m.room.Length == F.LiveMandela.Things)
                {
                    shown = m.room;
                    for (int i = 0; i < F.LiveMandela.Things; i++) for (int s = 0; s < 2; s++) if (things[i, s] != null) things[i, s].enabled = (m.room[i] == '1') == (s == 1);
                }
                // le noir tombe d'un coup, la lumière revient en tremblant
                Color nc = night.color; float to = dark ? 0.985f : m.phase == 2 && m.u < 0.05f && (int)(now * 22f) % 2 == 0 ? 0.7f : 0f; nc.a = Mathf.MoveTowards(nc.a, to, Time.unscaledDeltaTime * (dark ? 12f : 9f)); night.color = nc;
                bool look = dark && m.u > 0.22f;
                for (int i = 0; i < eyes.Count; i++) if (eyes[i] != null) { eyes[i].enabled = look && m.u > 0.22f + 0.12f * (i / 2); eyes[i].transform.localScale = new Vector3(1f, Mathf.Abs(Mathf.Sin(now * 2.1f + i / 2)) < 0.12f ? 0.1f : 1f, 1f); }
                string h = dark ? "Ne bougez plus." : ""; if (hush.text != h) hush.text = h;
                string w = m.phase == 0 ? "Salon " + (m.round + 1) + " : retenez tout." : m.phase == 2 ? "Qu'est-ce qui a changé ?" : ""; if (what.text != w) what.text = w;
                timeF.rectTransform.sizeDelta = new Vector2(552f * (1f - m.u), 10f); LivePut(timeF, 3f, 8f); timeF.color = m.phase == 2 && m.u > 0.66f ? red : UiKit.Ochre;
                head.enabled = what.enabled = timeB.enabled = timeF.enabled = w.Length > 0 && !over;   // dans le noir et à la réponse, il n'y a rien à faire
                // ce que je survole, ce que chacun montre
                int hover = -1; float best = 1e9f;
                if (find && _liveT >= 0f)
                    for (int i = 0; i < F.LiveMandela.Things; i++)
                    {
                        float x = MandelaRect[i, 0], y = MandelaRect[i, 1], tw = MandelaRect[i, 2], th = MandelaRect[i, 3];
                        if (_fairMx < x - 8f || _fairMx > x + tw + 8f || _fairMy < y - 8f || _fairMy > y + th + 8f || tw * th >= best) continue;
                        best = tw * th; hover = i;   // le plus petit gagne : le chat passe devant la cheminée
                    }
                LiveFrameAt(hoverF, hover >= 0, hover < 0 ? 0 : MandelaRect[hover, 0], hover < 0 ? 0 : MandelaRect[hover, 1], hover < 0 ? 0 : MandelaRect[hover, 2], hover < 0 ? 0 : MandelaRect[hover, 3], 5f, UiKit.Cream);
                int mine = _v != null && _v.playerId < m.picks.Count ? m.picks[_v.playerId] : -1;
                var slot = new int[F.LiveMandela.Things]; var total = new int[F.LiveMandela.Things];
                foreach (int p in m.picks) if (p >= 0 && p < total.Length) total[p]++;
                foreach (KeyValuePair<int, RectTransform> t in tokens)
                {
                    if (t.Value == null) continue;
                    int p = m.phase >= 2 && t.Key < m.picks.Count ? m.picks[t.Key] : -1; bool on = p >= 0;
                    if (t.Value.gameObject.activeSelf != on) t.Value.gameObject.SetActive(on);
                    if (t.Key < pick.Length && pick[t.Key] != p) { pick[t.Key] = p; pickAt[t.Key] = now; if (on) Sfx.Play("foire_pop", 0.5f, 0.9f + 0.08f * t.Key); }
                    if (!on) continue;
                    float cx = MandelaRect[p, 0] + MandelaRect[p, 2] * 0.5f + (slot[p]++ - (total[p] - 1) * 0.5f) * 56f, cy = MandelaToken[p], u = Mathf.Clamp01((now - pickAt[Mathf.Min(t.Key, 7)]) / 0.16f);
                    LivePut(t.Value, cx, cy); t.Value.localScale = Vector3.one * (0.5f + 0.5f * u + 0.15f * Mathf.Sin(u * Mathf.PI));
                }
                // la réponse
                if (LiveNew(0, m.reveal))
                {
                    bool ok = m.chosen == m.changed; if (m.round < marks.Length) marks[m.round] = ok ? 1 : 2;
                    Sfx.Play(ok ? "foire_juste" : "foire_faux", 0.9f); if (!ok) LiveShake(10f);
                    if (m.changed >= 0) { popAt[m.changed] = now; }
                }
                bool told = reply && m.changed >= 0;
                if (paper.gameObject.activeSelf != (told && !over)) paper.gameObject.SetActive(told && !over);
                if (told)
                {
                    int c = m.changed; bool low = MandelaRect[c, 1] + MandelaRect[c, 3] > 700f && MandelaRect[c, 1] > 500f;
                    LivePut(paper, 960f, low ? 420f : 868f);
                    string thing = F.LiveMandela.ThingNames[c].ToLowerInvariant(), a = (m.chosen == c ? "Oui : " : m.chosen < 0 ? "Pas d'accord : " : "Non : ") + (thing.StartsWith("les ") ? "c'étaient " : "c'était ") + thing + "."; if (ans.text != a) ans.text = a;
                    string old = MandelaWas[c, m.room[c] == '1' ? 0 : 1]; if (was.text != old) was.text = old;
                    F.SeatV fs = m.fooled >= 0 ? f.seats.FirstOrDefault(s => s.player == m.fooled) : null; string fw = fs == null ? "" : _v != null && fs.player == _v.playerId ? "Tu avais un faux souvenir." : fs.name + " avait un faux souvenir."; if (who.text != fw) who.text = fw;
                    // l'objet se balance entre ce qu'il était et ce qu'il est
                    bool before = !over && (now - popAt[c]) % 1.0f > 0.55f; for (int s = 0; s < 2; s++) if (things[c, s] != null) things[c, s].enabled = ((m.room[c] == '1') == (s == 1)) != before;
                    float pu = 6f + 3f * Mathf.Sin(now * 9f); LiveFrameAt(goodF, true, MandelaRect[c, 0] - pu, MandelaRect[c, 1] - pu, MandelaRect[c, 2] + 2f * pu, MandelaRect[c, 3] + 2f * pu, 8f, UiKit.Ochre);
                }
                else LiveFrameAt(goodF, false, 0, 0, 0, 0, 0, UiKit.Ochre);
                if (toldBefore && !told) shown = "";   // l'objet qui se balançait reprend son état
                toldBefore = told;
                for (int i = 0; i < rooms.Length; i++) if (rooms[i] != null) rooms[i].color = marks[i] == 1 ? UiKit.Hex(0xf6d04f) : marks[i] == 2 ? LiveRed : UiKit.Hex(0x4a4252);
                if (LiveNew(1, m.round * 4 + m.phase)) { if (dark) Sfx.Play("mini_noir", 1f); else if (m.phase == 2) Sfx.Play("mini_lumiere", 0.9f); else if (m.phase == 0) Sfx.Play("mini_lumiere", 0.6f, 1.1f); }
                if (hover >= 0 && _fairClick && hover != mine) _liveAct = hover;
            });
        }

        // ================================================================== ZONE 51

        private const float ZoneLampX = 1180f, ZoneLampY = 206f;
        /// <summary>Les quatre pistes : leur hauteur, la taille de qui y court, et leurs deux bouts, en biais pour que personne ne cache personne.</summary>
        private static readonly float[] ZoneLane = { 700, 772, 848, 928 }, ZoneScale = { 0.8f, 0.87f, 0.95f, 1.04f }, ZoneFrom = { 424, 354, 284, 214 }, ZoneTo = { 1620, 1578, 1536, 1494 };

        /// <summary>Le projecteur sur le toit du mirador : un gros œil de verre, fermé tant qu'il est éteint.</summary>
        private Image ZoneLamp(RectTransform world, bool lit) => ToyPiece(world, lit ? "mini_zone51_projecteur" : "mini_zone51_projecteur_0", ZoneLampX - 75f, ZoneLampY - 59f, 150, 130);

        /// <summary>Un coureur : la carte de son héros sur deux petites jambes, et son cactus en carton. Le point (0, 0) de root est sous ses pieds.</summary>
        private sealed class ZoneRunner { public RectTransform root, card; public Image cactus, shade; public RawImage face; public Image[] legs; public TextMeshProUGUI mark; public int was = -1; public float at, x; }

        private ZoneRunner ZoneMake(RectTransform world, F.SeatV s, int lane)
        {
            var z = new ZoneRunner { root = UiKit.Rect("Coureur " + s.name, world), legs = new Image[3] };
            z.root.anchorMin = z.root.anchorMax = new Vector2(0f, 1f); z.root.pivot = new Vector2(0f, 1f); z.root.sizeDelta = Vector2.zero; z.root.localScale = Vector3.one * ZoneScale[lane];
            bool me = _v != null && s.player == _v.playerId;
            z.shade = Img(z.root, "visee_point", "Ombre"); z.shade.color = new Color(0.1f, 0.05f, 0.1f, 0.35f); Place(z.shade.rectTransform, 0, 0, 130, 20);
            for (int k = 0; k < 3; k++) { z.legs[k] = ToyPiece(z.root, "mini_zone51_jambes_" + k, -66, -66, 132, 66, 0.5f, 1f); if (z.legs[k] != null) z.legs[k].enabled = k == 1; }
            z.card = UiKit.Rect("Carte", z.root); Place(z.card, 0, -58, 104, 162); z.card.pivot = new Vector2(0.5f, 0f);
            Image edge = FairBox(z.card, -5, -5, 114, 172, me ? UiKit.Ochre : UiKit.Ink, "Bord");
            RectTransform fr = UiKit.Rect("Portrait", edge.transform); PlaceTL(fr, 5, 5, 104, 162);
            z.face = fr.gameObject.AddComponent<RawImage>(); z.face.texture = _art != null ? _art.HeroCard(s.classId, out _) : null; z.face.raycastTarget = false; if (z.face.texture == null) z.face.color = UiKit.Muted;
            z.cactus = ToyPiece(z.root, "mini_zone51_cactus", -78, -192, 156, 198, 0.5f, 1f);
            z.mark = FairTxt(z.root, me ? "TOI" : "", -70, -270, 140, 40, 30, UiKit.Ochre); z.mark.outlineWidth = 0.22f; z.mark.outlineColor = new Color32(29, 26, 35, 255);
            return z;
        }

        /// <summary>state : 0 derrière son cactus, 1 il court, 2 pris dans la lumière, 3 au hangar.</summary>
        private static void ZonePose(ZoneRunner z, int state, float at, int lane, int homeSlot, float now)
        {
            if (z.root == null) return;
            if (z.was != state) { z.was = state; z.at = now; }
            float u = Mathf.Clamp01((now - z.at) / 0.14f), x = Mathf.Lerp(ZoneFrom[lane], ZoneTo[lane], at / 100f), y = ZoneLane[lane];
            bool run = state == 1, home = state == 3; float s = ZoneScale[lane];
            if (home) { x = Mathf.Lerp(ZoneTo[lane], 1640f + 78f * homeSlot, Mathf.Clamp01((now - z.at) / 0.5f)); y = Mathf.Lerp(ZoneLane[lane], 950f, Mathf.Clamp01((now - z.at) / 0.5f)); s = Mathf.Lerp(s, 0.62f, Mathf.Clamp01((now - z.at) / 0.5f)); }
            z.x = x; z.root.anchoredPosition = new Vector2(x, -y); z.root.localScale = Vector3.one * s;
            int step = Mathf.FloorToInt(now * 11f) % 4; int leg = run ? (step == 0 ? 0 : step == 2 ? 2 : 1) : 1;
            for (int k = 0; k < 3; k++) if (z.legs[k] != null) z.legs[k].enabled = state != 0 && k == leg;
            float bob = run ? 7f * Mathf.Abs(Mathf.Sin(now * 17f)) : 0f, drop = state == 0 ? 58f * u : 0f;
            z.card.anchoredPosition = new Vector2(state == 0 ? 14f * u : 0f, 58f + bob - drop);
            z.card.localEulerAngles = new Vector3(0, 0, run ? -7f + 3f * Mathf.Sin(now * 17f) : state == 2 ? 14f * Mathf.Sin(now * 24f) : home ? 4f * Mathf.Sin(now * 7f + homeSlot) : 0f);
            z.face.color = state == 2 ? new Color(1f, 0.55f, 0.48f, 1f) : state == 0 ? new Color(0.8f, 0.8f, 0.8f, 1f) : Color.white;
            if (z.cactus != null) { z.cactus.enabled = state == 0; z.cactus.transform.localScale = new Vector3(1f, u + 0.18f * Mathf.Sin(u * Mathf.PI), 1f); z.cactus.transform.localEulerAngles = new Vector3(0, 0, 1.6f * Mathf.Sin(now * 2.2f + lane)); }
        }

        private void ZoneBuild(RectTransform world, RectTransform top, F.FlowView f)
        {
            Color red = UiKit.Hex(0xf0624a);
            List<F.SeatV> seats = f.seats.OrderBy(s => s.player).ToList(); int skip = Mathf.Max(0, 4 - seats.Count) / 2;
            // la lumière du mirador (tout le sable, jamais l'intérieur du hangar), l'œil de verre qui la jette, et son iris
            Image lit = ToyPiece(world, "mini_zone51_lumiere", 0, 0, StageW, StageH); if (lit != null) lit.color = new Color(1f, 1f, 1f, 0f);
            Image lampOff = ZoneLamp(world, false), lampOn = ZoneLamp(world, true), iris = ToyPiece(world, "mini_zone51_iris", ZoneLampX - 13, ZoneLampY - 13, 26, 26);
            var run = new List<ZoneRunner>(); for (int i = 0; i < seats.Count; i++) run.Add(ZoneMake(world, seats[i], Mathf.Min(3, i + skip)));
            // les jumelles : l'image du garde pour celui qui les a, son nom pour les autres
            Image see0 = ToyPiece(top, "mini_zone51_jumelles_0", 470, 78, 504, 288), see1 = ToyPiece(top, "mini_zone51_jumelles_1", 470, 78, 504, 288);
            Image tellB = FairBox(top, 470, 372, 504, 56, new Color(0.05f, 0.04f, 0.07f, 0.88f), "Fond"); TextMeshProUGUI tell = FairTxt(top, "", 480, 374, 484, 52, 30, UiKit.Cream); LiveFit(tell, 16f, true); tellB.enabled = false;
            Image homeB = FairBox(top, 1372, 88, 342, 68, new Color(0.05f, 0.04f, 0.07f, 0.88f), "Au hangar"); TextMeshProUGUI home = FairTxt(top, "", 1382, 90, 322, 64, 28, UiKit.Cream); home.textWrappingMode = TextWrappingModes.NoWrap; home.enableAutoSizing = true; home.fontSizeMin = 16f; home.fontSizeMax = 28f;
            Image cryB = FairBox(top, 660, 938, 600, 40, new Color(0.05f, 0.04f, 0.07f, 0.85f), "Aide"); TextMeshProUGUI cry = LiveFit(FairTxt(top, "", 670, 938, 580, 40, 23, UiKit.Cream), 14f, true); cryB.enabled = false;
            LiveTimer(top, 1790, 122);
            float stepAt = 0f, warnAt = -10f; bool warned = false; int myWas = -1;

            _mapAnim.Add((now, st) =>
            {
                if (_lv == null || tell == null || run.Count == 0) return;
                F.ZoneV z = _lv.zone, o = _lvOld.zone; bool over = _lv.over, play = !over && _liveT >= 0f; int me = _v != null ? _v.playerId : -1; bool iSee = play && z.watcher == me;
                int slot = 0;
                for (int i = 0; i < run.Count; i++)
                {
                    int p = seats[i].player; if (p >= z.at.Count || p >= z.state.Count) continue;
                    int state = z.state[p]; float at = p < o.at.Count && Mathf.Abs(o.at[p] - z.at[p]) < 40f ? Mathf.Lerp(o.at[p], z.at[p], _lvK) : z.at[p];
                    // ma main répond tout de suite à l'écran : je n'attends pas l'hôte pour lever ou planter mon cactus
                    if (p == me && play && state < 2) state = _fairHeld ? 1 : 0;
                    ZonePose(run[i], state, at, Mathf.Min(3, i + skip), state == 3 ? slot++ : 0, now);
                    if (p == me) { if (myWas != state && myWas >= 0 && state == 0) Sfx.Play("mini_cactus", 0.7f); myWas = state; }
                    if (state == 1 && p == me && now - stepAt > 0.17f) { stepAt = now; Sfx.Varied("mini_pas", 0.4f, 0.12f); }
                }
                // la lumière : l'œil s'ouvre, tout le sable s'éclaire, et l'iris cherche
                if (lit != null) { Color lc = lit.color; lc.a = Mathf.MoveTowards(lc.a, z.light ? 1f : 0f, Time.unscaledDeltaTime * 8f); lit.color = lc; }
                if (lampOn != null) lampOn.enabled = z.light; if (lampOff != null) lampOff.enabled = !z.light;
                if (iris != null) { iris.enabled = z.light; LivePut(iris, ZoneLampX + 13f * Mathf.Sin(z.lamp * Mathf.PI * 4f), ZoneLampY + 2f * Mathf.Sin(now * 5f)); }
                // les jumelles
                bool awake = z.warn || z.light; if (see0 != null) see0.enabled = iSee && !awake; if (see1 != null) { see1.enabled = iSee && awake; see1.transform.localScale = Vector3.one * (z.warn ? 1f + 0.03f * Mathf.Sin(now * 30f) : 1f); }
                F.SeatV ws = seats.FirstOrDefault(s => s.player == z.watcher);
                string t = !play ? "" : iSee ? (z.warn ? "IL VA RALLUMER !" : z.light ? "Attendez qu'il éteigne." : "Tu as les jumelles. Surveille-le.") : ws != null ? ws.name + " a les jumelles." : "";
                if (tell.text != t) tell.text = t; tell.color = z.warn ? red : UiKit.Cream; tellB.enabled = t.Length > 0; LivePut(tellB, 722f, iSee ? 400f : 116f); LivePut(tell, 722f, iSee ? 400f : 116f);
                if (z.warn && !warned) { warnAt = now; Sfx.Play("mini_alerte", 0.9f); } warned = z.warn;
                string hm = "AU HANGAR : " + z.home + " SUR " + seats.Count; if (home.text != hm) home.text = hm; homeB.enabled = home.enabled = !over;
                bool mineHome = me >= 0 && me < z.state.Count && z.state[me] == 3;
                string cw = !play ? "" : mineHome ? "Tu es au hangar. Clic droit : aider les autres." : z.light ? "Clic droit : « Courez ! »" : "Clic droit : « Stop ! »"; if (cry.text != cw) { cry.text = cw; cryB.enabled = cw.Length > 0; }
                if (LiveNew(0, z.turn)) Sfx.Play("mini_projecteur", 0.9f);
                if (LiveNew(1, z.caught))
                {
                    Sfx.Play("mini_sirene", 0.8f); LiveShake(10f);
                    for (int i = 0; i < run.Count; i++) if (seats[i].player < z.state.Count && z.state[seats[i].player] == 2) LivePop(run[i].x, ZoneLane[Mathf.Min(3, i + skip)] - 230f, "REPÉRÉ !", red);
                }
                if (LiveNew(2, z.home)) { Sfx.Play("ovni", 0.7f); LivePop(1520f, 560f, z.home + (z.home > 1 ? " SAUVÉS !" : " SAUVÉ !"), UiKit.Ochre); }
                if (play && _liveRight) _liveAct = z.light ? F.LiveZone.SayRun : F.LiveZone.SayStop;
            });
        }
    }
}
