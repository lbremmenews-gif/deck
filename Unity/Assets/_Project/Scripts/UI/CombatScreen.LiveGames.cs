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
    /// Les trois premiers mini-jeux de la table : la Planche Ouija, la Statue, la Garde de Nuit. Chaque écran ne montre que ce que l'hôte lui envoie :
    /// mes lettres, le couloir que je regarde, ma caméra. Les mesures sont celles de Docs/maquette-vfx/minijeux.js.
    /// </summary>
    public sealed partial class CombatScreen
    {
        // ================================================================== LA PLANCHE OUIJA

        private static readonly Vector2[] OuijaCandleAt = { new Vector2(92, 535), new Vector2(124, 725), new Vector2(84, 907) };   // le pied de chaque bougie

        /// <summary>Les trois bougies ; lit : combien brûlent encore (null : toutes, sur la consigne). Elles s'éteignent de haut en bas.</summary>
        private void OuijaCandles(RectTransform world, Func<int> lit)
        {
            for (int i = 0; i < OuijaCandleAt.Length; i++)
            {
                Vector2 p = OuijaCandleAt[i]; int k = i;
                Image on = ToyPiece(world, "mini_ouija_bougie_1", p.x - 45, p.y - 174, 90, 180), off = ToyPiece(world, "mini_ouija_bougie_0", p.x - 45, p.y - 174, 90, 180);
                var fl = new Image[3];
                for (int j = 0; j < 3; j++) fl[j] = ToyPiece(world, "mini_flamme_" + j, p.x - 60, p.y - 105 - 112, 120, 150, 0.5f, 0.75f);
                if (off != null) off.enabled = false;
                _mapAnim.Add((now, st) =>
                {
                    bool burn = lit == null || k >= OuijaCandleAt.Length - lit();
                    if (on != null) on.enabled = burn;
                    if (off != null) off.enabled = !burn;
                    int f = ((int)(st * 9f) + k) % 3;
                    for (int j = 0; j < 3; j++) if (fl[j] != null) { fl[j].enabled = burn && j == f; fl[j].transform.localScale = new Vector3(1f, 1f + 0.08f * Mathf.Sin(now * 5f + k), 1f); }
                });
            }
        }

        /// <summary>Les pattes de la table sur la goutte : la mienne vient d'en bas, les autres des trois autres côtés. Rien ne dit qui tire où. Rend de quoi les poser : x, y, l'heure.</summary>
        private Action<float, float, float> OuijaPaws(RectTransform world, F.FlowView f)
        {
            int n = Mathf.Max(1, f.seats.Count), mine = _v != null ? _v.playerId : 0;
            int[] sides = n >= 4 ? new[] { 0, 1, 2, 3 } : n == 3 ? new[] { 0, 1, 3 } : new[] { 0, 2 };
            var paws = new List<(RectTransform rt, int side, float ph)>();
            foreach (F.SeatV s in f.seats)
            {
                int rel = ((s.player - mine) % n + n) % n;
                string hero = Deck.Authority.ArcanaAuthority.ToArcana(s.classId);
                Image paw = ToyPiece(world, "mini_ouija_patte_" + hero, 0, 0, 200, 262, PawTip(hero), 0.11f);
                if (paw == null) continue;
                int side = sides[Mathf.Min(rel, sides.Length - 1)];
                paw.rectTransform.localEulerAngles = new Vector3(0, 0, side == 0 ? 0f : side == 1 ? -90f : side == 2 ? 180f : 90f);
                paws.Add((paw.rectTransform, side, s.player * 1.7f));
            }
            return (x, y, now) =>
            {
                foreach (var w in paws)
                {
                    if (w.rt == null) continue;
                    float b = 3f * Mathf.Sin(now * 1.9f + w.ph);
                    if (w.side == 0) LivePut(w.rt, x + 40 + b, y + 66); else if (w.side == 1) LivePut(w.rt, x - 62, y + 6 + b); else if (w.side == 2) LivePut(w.rt, x - 8 + b, y - 66); else LivePut(w.rt, x + 62, y + 6 + b);
                }
            };
        }

        /// <summary>Une case du mot. Son milieu est à x ; y est en haut.</summary>
        private (Image back, Image face, TextMeshProUGUI t) OuijaTile(Transform at, float x, float y)
        {
            Image back = FairBox(at, x - 42, y, 84, 94, UiKit.Ink, "Case"), face = FairBox(back.transform, 5, 5, 74, 84, UiKit.Cream);
            TextMeshProUGUI t = FairTxt(back.transform, "", 0, 2, 84, 90, 58, UiKit.Ink); Gothic(t, "A"); t.text = "";
            return (back, face, t);
        }

        /// <summary>Une lettre gravée est en or, une lettre que je connais en rouge ; pour les autres, un « ? ». La case à écrire bat.</summary>
        private static void OuijaTilePose((Image back, Image face, TextMeshProUGUI t) tile, string letter, bool done, bool known, bool next, bool over, float now)
        {
            if (tile.t == null) return; string l = done || known || over ? letter : "?"; if (tile.t.text != l) tile.t.text = l;
            tile.face.color = done ? UiKit.Ochre : known || over ? UiKit.Cream : UiKit.Hex(0x4a4252); tile.t.color = done ? UiKit.Ink : known ? LiveRed : over ? UiKit.Ink : UiKit.Hex(0x9a90a4);
            tile.back.transform.localScale = Vector3.one * (next && !over ? 1.08f + 0.05f * Mathf.Sin(now * 6f) : 1f);
        }

        private void OuijaBuild(RectTransform world, RectTransform top, F.FlowView f)
        {
            OuijaCandles(world, () => _lv != null ? _lv.ouija.candles : F.LiveOuija.CandleCount);
            LiveStroke mineRing = LiveInk(world, "Ma lettre", 7f, UiKit.Ochre); int rung = -1;   // un cercle autour de la lettre que je suis seul à connaître, quand vient son tour
            Action<float, float, float> paws = OuijaPaws(world, f);
            Image drop = ToyPiece(world, "mini_ouija_goutte", 0, 0, 187, 216, 0.5f, 130f / 300f);
            var ring = new List<Image>();
            for (int i = 0; i < 16; i++) { Image d = Img(world, "visee_point", "Gravure"); d.color = LiveRed; Place(d.rectTransform, 0, 0, 13, 13); ring.Add(d); }
            Image gloom = FairBox(world, -40, -40, StageW + 80, StageH + 80, new Color(0.03f, 0.02f, 0.06f, 0f), "Une bougie de moins");

            // la question, puis le mot : mes lettres en rouge, les lettres gravées en or, un « ? » pour ce que je ne sais pas
            TextMeshProUGUI ask = LiveFit(FairTxt(top, "", 300, 74, 1320, 62, 42, UiKit.Cream, false), 24f, true); ask.fontStyle = FontStyles.Italic;
            var tiles = Enumerable.Range(0, 6).Select(i => OuijaTile(top, 960f + (i - 2.5f) * 94f, 142f)).ToArray();
            Image hintBack = FairBox(top, 610, 244, 700, 44, new Color(0.05f, 0.04f, 0.07f, 0.82f), "Aide");
            TextMeshProUGUI hint = LiveFit(FairTxt(top, "", 620, 244, 680, 44, 25, UiKit.Cream), 15f, true); hintBack.enabled = false;
            LiveTimer(top, 1790, 122);

            _mapAnim.Add((now, st) =>
            {
                if (_lv == null || drop == null || ask == null) return;
                F.OuijaV o = _lv.ouija, p = _lvOld.ouija;
                float jit = o.shake * 7f, x = Mathf.Lerp(p.x, o.x, _lvK) + jit * Mathf.Sin(now * 47f), y = Mathf.Lerp(p.y, o.y, _lvK) + jit * Mathf.Cos(now * 39f);
                LivePut(drop, x, y); drop.rectTransform.localEulerAngles = new Vector3(0, 0, Mathf.Clamp((p.x - o.x) * 0.5f, -14f, 14f));
                paws(x, y, now);
                float dw = Mathf.Lerp(o.dwell < p.dwell ? o.dwell : p.dwell, o.dwell, _lvK);
                for (int i = 0; i < ring.Count; i++)
                {
                    if (ring[i] == null) continue;
                    float an = i / (float)ring.Count * Mathf.PI * 2f; ring[i].enabled = dw > 0.02f && i < Mathf.CeilToInt(dw * ring.Count);
                    LivePut(ring[i], x + Mathf.Sin(an) * 52f, y - Mathf.Cos(an) * 52f);
                }
                if (gloom != null) gloom.color = new Color(0.03f, 0.02f, 0.06f, (F.LiveOuija.CandleCount - o.candles) * 0.2f);
                if (ask.text.Length == 0 && o.question.Length > 0) ask.text = "« " + o.question + " »";
                for (int i = 0; i < tiles.Length; i++) OuijaTilePose(tiles[i], i < o.slots.Length ? o.slots.Substring(i, 1) : "?", i < o.done, i < o.known.Length && o.known[i] == '1', i == o.done, _lv.over, now);
                bool play = !_lv.over && _liveT >= 0f; int next = play && o.mine && o.done < o.slots.Length ? o.slots[o.done] - 'A' : -1;
                if (next != rung) { rung = next; mineRing.Clear(); if (next >= 0) { F.LiveOuija.Spot(next, out float rx, out float ry); mineRing.Arc(rx, ry, 62f, 0f, 360f); } mineRing.Done(); }
                mineRing.color = new Color(UiKit.Ochre.r, UiKit.Ochre.g, UiKit.Ochre.b, 0.65f + 0.35f * Mathf.Sin(now * 7f));
                string say = !play ? "" : o.mine ? "C'est ta lettre : dis-la, ou clique-la." : "Un ami connaît cette lettre : écoute-le.";
                if (hint.text != say) { hint.text = say; hintBack.enabled = say.Length > 0; }
                // une lettre de plus, ou une bougie de moins
                if (LiveNew(0, o.stamp) && o.stampLetter >= 0)
                {
                    F.LiveOuija.Spot(o.stampLetter, out float lx, out float ly);
                    LivePop(lx, ly, ((char)('A' + o.stampLetter)).ToString(), o.stampOk ? UiKit.Ochre : UiKit.Hex(0xf0624a));
                    if (o.stampOk) { Sfx.Play("mini_lettre", 0.9f, 0.9f + 0.06f * o.done); LiveShake(5f); } else { Sfx.Play("mini_souffle", 1f); LiveShake(20f); }
                }
                // un clic sur une lettre : je la souffle ; un clic droit n'importe où : je souffle la mienne
                if (play && _liveRight && next >= 0) _liveAct = next;
                else if (play && (_fairClick || _liveRight))
                    for (int l = 0; l < 26; l++)
                    {
                        F.LiveOuija.Spot(l, out float lx, out float ly);
                        if (Mathf.Abs(_fairMx - lx) < 46f && Mathf.Abs(_fairMy - ly) < 52f) { _liveAct = l; break; }
                    }
            });
        }

        /// <summary>Où est le bout de la patte dans son image, en largeur (de 0 à 1) : celle du Serpent est sa tête, un peu à gauche.</summary>
        private static float PawTip(string hero) => hero == "serpent" ? 0.45f : 0.5f;

        // ================================================================== LA STATUE

        private float _liveLid;                 // 0 : mes yeux sont fermés, 1 : grands ouverts
        private bool _liveSaidOpen, _liveOpened; // mon dernier mot était « je prends … » ; j'ai déjà compris comment ouvrir les yeux

        /// <summary>Pose une statue dans son couloir : dist 100, tout au fond ; 0, elle est là. Le visage reste à hauteur du regard.</summary>
        private static void LiveAngel(Image im, int side, float dist, float x0 = 0f)
        {
            if (im == null) return;
            float t = 1f - Mathf.Clamp01(dist / 100f), s = 2.1f / (1f + dist / 100f * 11f);
            im.rectTransform.localScale = new Vector3(s, s, 1f);
            LivePut(im, 480f + side * 960f - x0, 420f + (548f + 262f * t) * s);
            float g = Mathf.Lerp(0.42f, 1f, Mathf.Clamp01((s - 0.17f) * 1.8f));   // au fond du couloir, elle est dans l'ombre
            im.color = new Color(g, g, Mathf.Lerp(g, 1f, 0.12f), 1f);
        }

        private void StatueBuild(RectTransform world, RectTransform top)
        {
            var angels = new Image[2, 3]; var dark = new Image[2];
            for (int s = 0; s < 2; s++)
            {
                RectTransform half = UiKit.Rect("Couloir " + s, world);
                PlaceTL(half, s * 960, 0, 960, StageH);
                half.gameObject.AddComponent<RectMask2D>();
                for (int k = 0; k < 3; k++) { angels[s, k] = ToyPiece(half, "mini_statue_" + k, 0, 0, 760, 960, 0.5f, 1f); if (angels[s, k] != null) angels[s, k].enabled = false; }
                dark[s] = FairBox(half, s == 0 ? 0 : 76, 0, 884, StageH, new Color(0.03f, 0.02f, 0.05f, 0f), "Nuit");
            }
            // mes paupières, de la couleur de mon héros (le Serpent les ferme sur les côtés)
            string hero = FairHero(); bool aside = hero == "serpent";
            Color lid = hero == "crapaud" ? UiKit.Green : aside ? UiKit.Blue : hero == "poisson" ? UiKit.Red : hero == "hibou" ? UiKit.Hex(0xe2d6b6) : hero == "chien" ? UiKit.Hex(0xe6c59c) : UiKit.Hex(0xd9c2a2);
            lid = new Color(lid.r * 0.3f, lid.g * 0.3f, lid.b * 0.34f, 1f);   // vues de l'intérieur
            Image lidA = FairBox(top, 0, 0, aside ? 970 : 1920, aside ? 1080 : 550, lid, "Paupière"), lidB = FairBox(top, 0, 0, aside ? 970 : 1920, aside ? 1080 : 550, lid, "Paupière");
            FairBox(lidA.transform, aside ? 958 : 0, aside ? 0 : 538, aside ? 12 : 1920, aside ? 1080 : 12, UiKit.Ink); FairBox(lidB.transform, 0, 0, aside ? 12 : 1920, aside ? 1080 : 12, UiKit.Ink);
            // les cils, au bord de la paupière du haut
            if (!aside)
                for (int i = 0; i < 17; i++)
                {
                    float u = (i - 8) / 8f; Image lash = FairBox(lidA.transform, 960f + 900f * u - 5f, 540f, 10f, 46f + 16f * (1f - u * u), UiKit.Ink, "Cil");
                    lash.rectTransform.pivot = new Vector2(0.5f, 1f); LivePut(lash, 960f + 900f * u, 544f); lash.rectTransform.localEulerAngles = new Vector3(0, 0, 34f * u);
                }
            lidA.transform.SetAsLastSibling();   // les cils passent devant la paupière du bas
            // les yeux fermés, on ne voit que de quel côté on tourne la tête
            var sideT = new[] { FairTxt(top, "COULOIR\nDE GAUCHE", 180, 600, 600, 130, 46, UiKit.Cream), FairTxt(top, "COULOIR\nDE DROITE", 1140, 600, 600, 130, 46, UiKit.Cream) };
            TextMeshProUGUI how = LiveFit(FairTxt(top, "", 460, 250, 1000, 60, 34, UiKit.Cream), 20f, true);
            // mon œil et ce qui lui reste
            Image eye = ToyPiece(top, "mini_statue_oeil", 852, 752, 216, 120);
            Image bar = FairBox(top, 832, 890, 256, 30, UiKit.Ink, "Fatigue"), fill = FairBox(bar.transform, 5, 5, 246, 20, UiKit.Blue);
            fill.rectTransform.pivot = new Vector2(0f, 0.5f);
            TextMeshProUGUI tell = LiveFit(FairTxt(top, "", 710, 924, 500, 44, 22, UiKit.Cream), 14f, true);
            Image tellBack = FairBox(top, 700, 926, 520, 40, new Color(0.05f, 0.04f, 0.07f, 0.85f)); tellBack.transform.SetSiblingIndex(tell.transform.GetSiblingIndex()); tellBack.enabled = false;
            LiveTimer(top, 960, 440);
            // la fin ratée : elle est sur nous
            Image scare = ToyPiece(world, "mini_statue_2", 0, 0, 760, 960, 0.5f, 0.17f); if (scare != null) scare.enabled = false;

            _mapAnim.Add((now, st) =>
            {
                if (_lv == null || lidA == null || eye == null) return;
                F.StatueV s = _lv.statue; bool over = _lv.over;
                if (over && bar.gameObject.activeSelf) { bar.gameObject.SetActive(false); eye.gameObject.SetActive(false); tellBack.enabled = false; tell.enabled = false; }
                int side = _fairMx < 960f ? 0 : 1; bool open = over || (_fairHeld && !s.forced);
                _liveLid = Mathf.MoveTowards(_liveLid, open ? 1f : 0f, Time.unscaledDeltaTime * (open ? 6f : 9f));
                // les paupières tombent un peu quand l'œil sèche
                float droop = open && !over && s.wet < 0.3f ? (0.3f - s.wet) * 0.9f + 0.03f * Mathf.Sin(now * 23f) : 0f, e = Mathf.Clamp01(_liveLid - droop);
                if (aside) { LivePut(lidA, 480f - 990f * e, 540f); LivePut(lidB, 1440f + 990f * e, 540f); }
                else { LivePut(lidA, 960f, 270f - 570f * e); LivePut(lidB, 960f, 810f + 570f * e); }
                for (int k = 0; k < 2; k++)
                {
                    float d = over ? (k == 0 ? s.dist0 : s.dist1) : s.open && s.side == k && side == k ? s.dist : -1f; int pose = over ? (d < 25f ? 2 : 1) : s.pose;
                    for (int j = 0; j < 3; j++) if (angels[k, j] != null) { bool on = d >= 0f && j == pose && !(over && s.touched == k); angels[k, j].enabled = on; if (on) LiveAngel(angels[k, j], k, Mathf.Max(d, 3f), k * 960f); }
                    if (dark[k] != null) { Color c = dark[k].color; c.a = Mathf.MoveTowards(c.a, over || k == side ? 0f : 0.9f, Time.unscaledDeltaTime * 7f); dark[k].color = c; }
                    sideT[k].enabled = _liveLid < 0.2f && _liveT >= 0f; sideT[k].color = k == side ? UiKit.Ochre : new Color(1f, 1f, 1f, 0.28f);
                }
                how.enabled = _liveLid < 0.2f && !over && _liveT >= 0f;   // pendant le décompte, le bandeau le dit déjà
                if (open && !over && _liveT >= 0f) _liveOpened = true;
                string say = s.forced ? "Tes yeux piquent trop. Laisse-les se reposer." : _liveOpened ? "" : "Garde le clic enfoncé pour ouvrir les yeux.";
                if (how.text != say) how.text = say;
                eye.transform.localScale = new Vector3(1f, Mathf.Lerp(0.1f, 1f, _liveLid), 1f);
                eye.color = Color.Lerp(UiKit.Hex(0xff8a78), Color.white, Mathf.Clamp01(s.wet * 1.6f));
                float wet = Mathf.Lerp(_lvOld.statue.wet, s.wet, _lvK);
                fill.rectTransform.sizeDelta = new Vector2(246f * wet, 20f); LivePut(fill, 5f, 15f);
                fill.color = wet < 0.3f || s.forced ? UiKit.Hex(0xe0452f) : UiKit.Hex(0x5b8fd6);
                // le clic droit dit ce que je fais : je ferme si j'avais les yeux ouverts (ou si je l'ai dit), sinon je prends ce côté
                bool close = open || _liveSaidOpen; string word = over || _liveT < 0f ? "" : "Clic droit : " + (close ? "« Je ferme ! »" : side == 0 ? "« Je prends la gauche ! »" : "« Je prends la droite ! »");
                if (tell.text != word) { tell.text = word; tellBack.enabled = word.Length > 0; }
                if (_liveRight && !over && _liveT >= 0f) { _liveAct = close ? F.LiveStatue.SayClose : side == 0 ? F.LiveStatue.SayLeft : F.LiveStatue.SayRight; _liveSaidOpen = !close; }
                if (LiveNew(1, s.scrape)) Sfx.Varied("mini_pierre", 0.75f, 0.12f);
                if (LiveNew(2, s.open ? 1 : 0)) Sfx.Play("paupiere", 0.35f);
                if (LiveNew(3, s.forced ? 1 : 0)) Sfx.Play("mini_souffle", 0.5f, 1.4f);
                if (scare != null && over && s.touched >= 0)
                {
                    float u = Mathf.Clamp01((now - _liveScareAt) / 0.3f);
                    scare.enabled = true; scare.transform.localScale = Vector3.one * Mathf.Lerp(0.7f, 2.6f, u * u);
                    LivePut(scare, Mathf.Lerp(s.touched == 1 ? 1440f : 480f, 960f, u), 420f);
                }
            });
        }

        // ================================================================== LA GARDE DE NUIT

        private static readonly string[] GardeCamDecor = { "mini_garde_cam_0", "mini_garde_cam_1", "mini_garde_cam_2", "mini_garde_cam_3" };
        private string _livePlanSig = "";

        private RectTransform GardeTv(RectTransform world)
        {
            RectTransform tv = UiKit.Rect("Écran de la télévision", world);
            PlaceTL(tv, 510, 116, 900, 556);
            tv.gameObject.AddComponent<RectMask2D>();
            return tv;
        }

        private void GardeCam(RectTransform tv, int cam)
        {
            RectTransform rt = UiKit.Rect("Caméra " + cam, tv);
            var ri = rt.gameObject.AddComponent<RawImage>();
            ri.texture = GreyboxArt.Extra("Decors/" + GardeCamDecor[Mathf.Clamp(cam, 0, 3)]); ri.raycastTarget = false;
            if (ri.texture == null) ri.color = UiKit.Hex(0x35463c);
            PlaceTL(rt, 0, 0, 900, 556);
        }

        private void GardeBuild(RectTransform world, RectTransform top, F.FlowView f)
        {
            Color green = UiKit.Hex(0xb9d8bf), red = UiKit.Hex(0xf0624a);
            RectTransform tv = GardeTv(world);
            RectTransform camAt = UiKit.Rect("Caméra", tv); PlaceTL(camAt, 0, 0, 900, 556);
            var masks = new Image[F.LiveGarde.Mascots]; var seenAt = new float[masks.Length]; var was = new bool[masks.Length];
            for (int m = 0; m < masks.Length; m++) { masks[m] = ToyPiece(tv, "mini_garde_masque_" + m, 0, 0, 420, 560, 0.5f, 1f); if (masks[m] != null) { masks[m].enabled = false; masks[m].color = UiKit.Hex(0xc4dcc8); } }
            Image beam = FairBox(tv, 0, 0, 900, 556, new Color(1f, 0.9f, 0.62f, 0f), "Lampe");
            Image lines = ToyPiece(tv, "mini_garde_lignes", 0, 0, 900, 556);
            Image off = FairBox(tv, 0, 0, 900, 556, new Color(0.03f, 0.04f, 0.04f, 0f), "Écran noir");
            FairBox(tv, 0, 496, 900, 60, new Color(0.05f, 0.09f, 0.08f, 0.78f), "Ligne du bas");
            TextMeshProUGUI camT = LiveFit(FairTxt(tv, "", 26, 14, 590, 44, 30, green, true, TextAlignmentOptions.MidlineLeft), 17f, true);
            TextMeshProUGUI hourT = LiveFit(FairTxt(tv, "", 640, 14, 234, 44, 34, green, true, TextAlignmentOptions.MidlineRight), 20f, true);
            TextMeshProUGUI cue = LiveFit(FairTxt(tv, "", 100, 440, 700, 50, 34, red), 20f, true);
            LiveFit(FairTxt(tv, "BATTERIE", 26, 500, 128, 40, 23, green, true, TextAlignmentOptions.MidlineLeft), 11f, true);
            Image bat = FairBox(tv, 160, 508, 210, 24, UiKit.Ink), batF = FairBox(bat.transform, 4, 4, 202, 16, green); batF.rectTransform.pivot = new Vector2(0f, 0.5f);
            TextMeshProUGUI flashT = LiveFit(FairTxt(tv, "", 390, 500, 220, 40, 23, green), 11f, true);
            TextMeshProUGUI hitsT = LiveFit(FairTxt(tv, "", 620, 500, 254, 40, 23, green, true, TextAlignmentOptions.MidlineRight), 11f, true);
            TextMeshProUGUI deadT = LiveFit(FairTxt(tv, "PLUS DE BATTERIE", 50, 230, 800, 90, 54, red), 28f, true); deadT.enabled = false;

            // les deux portes : un rideau de fer descend dans l'embrasure
            var doors = new Image[2]; var btn = new Image[2, 2]; var doorX = new[] { 70f, 1530f }; var slide = new float[2];
            for (int d = 0; d < 2; d++)
            {
                RectTransform hole = UiKit.Rect("Embrasure " + d, world); PlaceTL(hole, doorX[d], 190, 320, 660); hole.gameObject.AddComponent<RectMask2D>();
                doors[d] = ToyPiece(hole, "mini_garde_porte", 0, -40, 320, 700, 0.5f, 1f);
                for (int k = 0; k < 2; k++) btn[d, k] = ToyPiece(world, "mini_garde_bouton_" + k, doorX[d] + 80, 864, 160, 110);
            }
            Button cry = KitButton(top, "bouton_rouge", "ELLE EST LÀ !", 945, 706, 330, 62, 25, UiKit.Cream, () => _liveAct = GardeCry());

            TextMeshProUGUI cryT = cry.GetComponentInChildren<TextMeshProUGUI>(); if (cryT != null) LiveFit(cryT, 14f, true);

            // le plan sur le bureau : le chemin des mascottes, et qui regarde quelle caméra
            RectTransform plan = UiKit.Rect("Plan", world); PlaceTL(plan, 560, 772, 800, 190);
            // une mascotte vient d'entrer : elle est sur nous
            Image[] scare = new Image[masks.Length];
            for (int m = 0; m < masks.Length; m++) { scare[m] = ToyPiece(world, "mini_garde_masque_" + m, 0, 0, 420, 560, 0.5f, 0.42f); if (scare[m] != null) scare[m].enabled = false; }
            int camSeen = -1;

            _mapAnim.Add((now, st) =>
            {
                if (_lv == null || camT == null || lines == null) return;
                F.GardeV g = _lv.garde; bool over = _lv.over, dead = g.battery <= 0f, play = !over && _liveT >= 0f;
                if (camSeen != g.cam) { camSeen = g.cam; UiKit.Clear(camAt); GardeCam(camAt, g.cam); camT.text = "CAMÉRA " + (g.cam + 1) + " : " + F.LiveGarde.Cams[Mathf.Clamp(g.cam, 0, 3)]; }
                string sig = string.Join(",", g.cams) + (g.left ? "G" : "g") + (g.right ? "D" : "d");
                if (sig != _livePlanSig || plan.childCount == 0) { _livePlanSig = sig; GardePlan(plan, f, g); }
                int hour = Mathf.Clamp((int)(Mathf.Max(0f, _liveT) / F.LiveGarde.Seconds * 6f), 0, 6);
                string h = hour == 0 ? "MINUIT" : hour + " H"; if (hourT.text != h) hourT.text = h;
                // les mascottes que ma caméra voit : elles sautent d'une pose à l'autre, jamais en douceur
                for (int m = 0; m < masks.Length; m++)
                {
                    bool on = g.seen.Contains(m) && !dead;
                    if (on != was[m]) { was[m] = on; seenAt[m] = now; if (on) Sfx.Play("mini_neige", 0.6f); }
                    if (masks[m] == null) continue;
                    masks[m].enabled = on; if (!on) continue;
                    int beat = Mathf.FloorToInt((now - seenAt[m]) / 1.4f); bool near = g.cam == 1 || g.cam == 2;
                    float sc = (near ? 0.92f : 0.68f) + 0.05f * (beat % 3);
                    masks[m].transform.localScale = new Vector3(beat % 2 == 0 ? sc : -sc, sc, 1f);
                    LivePut(masks[m], 220f + 230f * m + 26f * (beat % 3), near ? 590f : 520f);
                }
                float noise = 0f; for (int m = 0; m < masks.Length; m++) noise = Mathf.Max(noise, 1f - (now - seenAt[m]) / 0.35f);
                lines.color = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f + 0.5f * noise)); LivePut(lines, 450f + (noise > 0f ? 22f * Mathf.Sin(now * 90f) : 0f), 278f + 8f * Mathf.Sin(st * 3f));
                Color bc = beam.color; bc.a = Mathf.MoveTowards(bc.a, 0f, Time.unscaledDeltaTime * 1.6f); beam.color = bc;
                Color oc = off.color; oc.a = Mathf.MoveTowards(oc.a, dead ? 0.94f : 0f, Time.unscaledDeltaTime * 4f); off.color = oc; deadT.enabled = dead && !over;
                float b = Mathf.Lerp(_lvOld.garde.battery, g.battery, _lvK) / 100f;
                batF.rectTransform.sizeDelta = new Vector2(202f * Mathf.Clamp01(b), 16f); LivePut(batF, 4f, 12f); batF.color = b < 0.25f ? red : green;
                string fl = g.flash <= 0f ? "FLASH PRÊT" : "FLASH : " + Mathf.CeilToInt(g.flash * F.LiveGarde.FlashRest) + " S"; if (flashT.text != fl) flashT.text = fl;
                string hi = "INTRUSIONS : " + g.hits + " / " + F.LiveGarde.MaxHits; if (hitsT.text != hi) { hitsT.text = hi; hitsT.color = g.hits > 0 ? red : green; }
                cue.enabled = g.scratching && !over && (st * 3f) % 2f < 1.4f; if (cue.text.Length == 0) cue.text = "On gratte à une porte…";
                for (int d = 0; d < 2; d++)
                {
                    bool shut = d == 0 ? g.left : g.right;
                    slide[d] = Mathf.MoveTowards(slide[d], shut ? 1f : 0f, Time.unscaledDeltaTime * (shut ? 7f : 4f));
                    if (doors[d] != null) LivePut(doors[d], 160f, 660f - 636f * (1f - slide[d]));
                    for (int k = 0; k < 2; k++) if (btn[d, k] != null) btn[d, k].enabled = (k == 1) == shut;
                }
                if (cry != null)
                {
                    if (cry.gameObject.activeSelf == over) cry.gameObject.SetActive(!over);   // à la fin, la mascotte est devant tout
                    cry.interactable = play; int c = GardeCry(); string w = c == F.LiveGarde.Cry ? "ELLE EST LÀ !" : c == F.LiveGarde.Cry + 1 ? "PORTE GAUCHE !" : "PORTE DROITE !";
                    if (cryT != null && cryT.text != w) cryT.text = w;
                }
                if (LiveNew(0, g.door)) { Sfx.Play("mini_rideau", 0.8f); LiveShake(5f); }
                if (LiveNew(1, g.scratch)) Sfx.Varied("mini_gratte", 0.9f, 0.1f);
                if (LiveNew(2, g.knock)) { Sfx.Play("toc", 1f, 0.7f); LiveShake(9f); }
                if (LiveNew(3, g.flashed)) LivePop(960f, 400f, "CHASSÉE !", UiKit.Ochre);
                if (LiveNew(4, g.hits)) { _liveScareAt = now; LiveShake(36f); Sfx.Play("foire_bouh", 1f); Sfx.Play("mini_neige", 0.9f, 0.7f); }
                float u = (now - _liveScareAt) / 1.1f;
                for (int m = 0; m < scare.Length; m++)
                {
                    if (scare[m] == null) continue;
                    bool on = u >= 0f && u < 1f && m == g.scare; scare[m].enabled = on; if (!on) continue;
                    float k = Mathf.Clamp01(u / 0.16f), gone = Mathf.Clamp01((u - 0.72f) / 0.28f);
                    scare[m].transform.localScale = Vector3.one * (0.5f + 1.9f * k * k); LivePut(scare[m], 960f, 500f + 1300f * gone * gone);
                }
                // la main : une porte (ou son bouton), ma télévision pour le flash, le clic droit pour crier
                if (!play) return;
                if (_liveRight) _liveAct = GardeCry();
                if (!_fairClick) return;
                for (int d = 0; d < 2; d++) if (_fairMx >= doorX[d] - 10f && _fairMx <= doorX[d] + 330f && _fairMy >= 170f && _fairMy <= 978f) _liveAct = d;
                if (_fairMx >= 510f && _fairMx <= 1410f && _fairMy >= 116f && _fairMy <= 672f && g.flash <= 0f && !dead)
                {
                    _liveAct = F.LiveGarde.Flash; Color c = beam.color; c.a = 0.42f; beam.color = c; Sfx.Play("mini_flash", 0.8f);
                }
            });
        }

        /// <summary>Ce que je crie : ma pièce ; ou ma porte, quand je garde une pièce proche, que je n'y vois plus rien et qu'on gratte.</summary>
        private int GardeCry()
        {
            F.GardeV g = _lv != null ? _lv.garde : null;
            if (g == null || !g.scratching || g.seen.Count > 0 || (g.cam != 1 && g.cam != 2)) return F.LiveGarde.Cry;
            return F.LiveGarde.Cry + g.cam;
        }

        /// <summary>Le plan : LE HALL mène à L'ESCALIER, puis à la porte gauche ; LE BAZAR mène à LA BUANDERIE, puis à la porte droite. Sous chaque pièce, qui la regarde.</summary>
        private void GardePlan(RectTransform plan, F.FlowView f, F.GardeV g)
        {
            UiKit.Clear(plan);
            float[] xs = { 28, 184, 478, 634 };
            LiveFit(FairTxt(plan, "PAR OÙ ELLES ARRIVENT", 60, 19, 680, 28, 18, LiveRed), 12f, true);
            for (int i = 0; i < 4; i++)
            {
                int cam = i; bool mine = cam == g.cam;
                Image box = FairBox(plan, xs[i], 52, 138, 96, mine ? UiKit.Hex(0xf3d27a) : UiKit.Hex(0xe3d8bd), "Pièce " + cam); UiKit.InkOutline(box.gameObject, 3f);
                LiveFit(FairTxt(plan, F.LiveGarde.Cams[cam], xs[i] + 5, 56, 128, 34, 17, UiKit.Ink), 9f, true);
                int seat = g.cams.IndexOf(cam); F.SeatV s = seat >= 0 ? f.seats.FirstOrDefault(k => k.player == seat) : null;
                TextMeshProUGUI who = FairTxt(plan, mine ? "TOI" : s != null ? s.name : "Personne", xs[i] + 4, 90, 130, 50, 20, mine ? LiveRed : UiKit.Ink, mine);
                who.enableAutoSizing = true; who.fontSizeMin = 12f; who.fontSizeMax = 20f;
            }
            Image us = FairBox(plan, 350, 52, 100, 96, UiKit.Hex(0x3b2f3a), "Vous"); UiKit.InkOutline(us.gameObject, 3f);
            FairTxt(plan, "VOUS", 350, 52, 100, 96, 24, UiKit.Cream);
            // les flèches et les deux portes
            FairTxt(plan, "›", 159, 76, 32, 44, 36, UiKit.Ink); FairTxt(plan, "‹", 609, 76, 32, 44, 36, UiKit.Ink);
            FairBox(plan, 331, 46, 11, 108, g.left ? LiveRed : UiKit.Hex(0xb9ac8f), "Porte gauche"); FairBox(plan, 458, 46, 11, 108, g.right ? LiveRed : UiKit.Hex(0xb9ac8f), "Porte droite");
            FairTxt(plan, g.left ? "FERMÉE" : "OUVERTE", 272, 150, 124, 26, 18, g.left ? LiveRed : UiKit.Ink); FairTxt(plan, g.right ? "FERMÉE" : "OUVERTE", 404, 150, 124, 26, 18, g.right ? LiveRed : UiKit.Ink);
        }
    }
}
