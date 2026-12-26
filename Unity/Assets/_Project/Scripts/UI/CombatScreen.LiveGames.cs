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

        private const float GaTvX = 470f, GaTvY = 120f, GaTvW = 900f, GaTvH = 556f, GaDoorX = 44f, GaDoorY = 190f, GaDoorW = 300f, GaDoorH = 702f;   // l'écran de la télé et l'embrasure de ma porte : GARDE, dans Docs/maquette-vfx/minijeux.js
        private const float GaSeatY = 706f, GaScare = 0.95f, GaFly = 0.55f;   // une mascotte entre : elle est sur nous, puis elle saute sur le canapé
        private static readonly float[] GaSofa = { 1338f, 1552f, 1766f };     // les trois places du canapé
        private static readonly Color GaGreen = UiKit.Hex(0xc4dcc8), GaGlass = new Color(0.04f, 0.07f, 0.06f, 0.88f);

        /// <summary>La loge du gardien : à la télé, le couloir d'un autre ; à gauche, ma porte et sa sonnette. La consigne et le jeu ont la même.</summary>
        private sealed class GaRoom
        {
            public RectTransform tv, door, dent, bump, call; public RawImage cam; public readonly Image[] mask = new Image[F.LiveGarde.Seats];
            public Image eyes, cat, shut, lines, face, chime, bell, gate, peep, from; public TextMeshProUGUI name, warnT, closeT; public Button warn, close;
            public int shown = -1, who = -1, step; public float since = -100f, fuzz = -100f, down, hisDown;      // le couloir à l'écran, ce qui y marche, depuis quand ; où en sont les deux rideaux (1 : en bas)
            public float warned = -100f, rang = -100f, bong = -100f, hisBong = -100f;                            // quand je l'ai prévenu, quand on m'a prévenu, quand on s'est cogné
        }

        private GaRoom GaMake(RectTransform world)
        {
            var r = new GaRoom();
            RectTransform Dent(RectTransform parent, float w, float size)
            {
                RectTransform d = CuPoint("Bosse", parent); ToyPiece(d, "mini_garde_bosse", -w * 0.5f, -w * 0.47f, w, w * 0.94f);
                LiveOutlined(LiveFit(FairTxt(d, "BONG !", -w * 0.75f, w * 0.36f, w * 1.5f, size * 1.3f, size, UiKit.Ochre), 16f, true)); return d;
            }
            // ---- la télé : un couloir et ce qui y marche, le rideau de fer au bout ; en haut, celui qui garde cette porte, et sa sonnette
            r.tv = LiveMask(world, "Télé", GaTvX, GaTvY, GaTvW, GaTvH); r.cam = LiveDecor(r.tv, "mini_garde_cam_0", GaTvW, GaTvH, UiKit.Hex(0x35463c));
            r.eyes = ToyPiece(r.tv, "mini_garde_regard", 0, 0, 108, 57); r.cat = ToyPiece(r.tv, "mini_passager_salem_0", 355, 242, 190, 200, 0.5f, 1f);
            for (int m = 0; m < r.mask.Length; m++) r.mask[m] = ToyPiece(r.tv, "mini_garde_masque_" + m, 240, 0, 420, 560, 0.5f, 1f);
            r.shut = ToyPiece(r.tv, "mini_garde_rideau", 0, -600, 900, 600, 0.5f, 1f); r.dent = Dent(r.tv, 330f, 84f); r.lines = ToyPiece(r.tv, "mini_garde_lignes", 0, 0, GaTvW, GaTvH);
            FairBox(r.tv, 0, 0, GaTvW, 84, GaGlass, "Bandeau de la télé"); r.face = ToyPiece(r.tv, "lien_rond_hibou", 8, 4, 76, 76); r.chime = ToyPiece(r.tv, "mini_garde_sonnette_0", 88, 8, 68, 68);
            r.name = LiveFit(FairTxt(r.tv, "", 172, 10, 700, 64, 34, GaGreen, true, TextAlignmentOptions.MidlineLeft), 15f, true);
            // ---- ma porte : le noir, un rideau de fer ; au-dessus, sa plaque et sa sonnette
            r.door = LiveMask(world, "Ma porte", GaDoorX, GaDoorY, GaDoorW, GaDoorH); r.peep = ToyPiece(r.door, "mini_garde_yeux", 20, 90, 260, 195);
            r.gate = ToyPiece(r.door, "mini_garde_porte", -10, -702, 320, 702, 0.5f, 1f); r.bump = Dent(r.door, 270f, 62f);
            LiveFit(FairTxt(world, "TA PORTE", 34, 88, 204, 48, 31, UiKit.Ink), 13f, true); r.bell = ToyPiece(world, "mini_garde_sonnette_0", 252, 62, 100, 100);
            r.call = CuPoint("On me prévient", world, 200f, 590f); Image sign = FairBox(r.call, -128, -44, 284, 88, LiveRed, "Ruban"); UiKit.InkOutline(sign.gameObject, 5f);
            LiveFit(FairTxt(sign.transform, "FERME !", 66, 6, 200, 76, 42, UiKit.Cream), 16f, true); r.from = ToyPiece(r.call, "lien_rond_hibou", -176, -58, 116, 116);
            return r;
        }

        /// <summary>Les deux gestes, en toutes lettres : la télé et la porte se cliquent aussi.</summary>
        private void GaButtons(GaRoom r, RectTransform parent, Action warn, Action close)
        {
            r.warn = KitButton(parent, "bouton_rouge", "", 920, 846, 486, 94, 35, UiKit.Cream, warn); r.warnT = LiveFit(r.warn.GetComponentInChildren<TextMeshProUGUI>(), 13f, true); r.warnT.margin = new Vector4(36f, 0f, 42f, 10f);
            r.close = KitButton(parent, "bouton_rouge", "FERMER TA PORTE", 196, 936, 350, 82, 28, UiKit.Cream, close); r.closeT = LiveFit(r.close.GetComponentInChildren<TextMeshProUGUI>(), 12f, true); r.closeT.margin = new Vector4(28f, 0f, 34f, 10f);
        }

        private void GaName(GaRoom r, string name, string face) { LiveText(r.name, name + " GARDE CETTE PORTE"); SeSwap(r.face, face); }

        /// <summary>Ce que montre la télé. Dans le grésillement, elles sautent d'un endroit à l'autre, jamais en douceur. Vrai quand quelque chose vient d'y bouger.</summary>
        private bool GaTv(GaRoom r, float now, int cam, int who, int step)
        {
            if (now < r.since) r.since = r.fuzz = -100f;   // la consigne tourne en rond
            bool cut = cam != r.shown, moved = who != r.who || who >= 0 && step != r.step;
            if (cut) { r.shown = cam; Texture2D pic = GreyboxArt.Extra("Decors/mini_garde_cam_" + cam); if (pic != null) { r.cam.texture = pic; r.cam.color = Color.white; } }
            if (moved) { r.who = who; r.step = step; r.since = now; }
            if (moved || cut) r.fuzz = now;
            float t = now - r.since; int beat = Mathf.FloorToInt(t / 0.55f);
            if (r.eyes != null) { CuShow(r.eyes, who >= 0 && step == 0 && t % 1.9f < 1.74f); LivePut(r.eyes, 450f + (beat % 4 == 2 ? 9f : 0f), cam == 1 ? 194f : 262f); }   // l'escalier est plus haut
            for (int m = 0; m < r.mask.Length; m++)
            {
                Image k = r.mask[m]; bool on = who == m && step > 0; CuShow(k, on); if (!on || k == null) continue;
                if (step == 1) { k.color = GaGreen; k.transform.localScale = Vector3.one * 0.46f; LivePut(k, 450f + (beat % 2 == 0 ? -9f : 9f), 418f); LiveTurn(k, beat % 2 == 0 ? -3f : 3f); }
                else { k.color = UiKit.Hex(0xe6efe2); k.transform.localScale = Vector3.one * (1.2f + 0.07f * Mathf.Clamp01(t / 2f) + 0.012f * Mathf.Sin(now * 9f)); LivePut(k, 450f + 5f * Mathf.Sin(now * 31f), 690f); LiveTurn(k, 2f * Mathf.Sin(now * 2.3f)); }
            }
            CuShow(r.cat, who == F.LiveGarde.Cat && step > 0); if (r.cat != null) { r.cat.color = GaGreen; LiveTurn(r.cat, 2f * Mathf.Sin(now * 2f)); }
            float fuzz = Mathf.Clamp01(1f - (now - r.fuzz) / 0.35f);
            if (r.lines != null) { r.lines.color = new Color(1f, 1f, 1f, 0.45f + 0.55f * fuzz); LivePut(r.lines, 450f + 24f * fuzz * Mathf.Sin(now * 90f), 278f + 7f * Mathf.Sin(now * 3f)); }
            return moved;
        }

        /// <summary>Un rideau de fer tombe d'un coup et remonte vite ; coincé (2), il remonte cran par cran.</summary>
        private static float GaSlide(float down, int state, float up) => Mathf.MoveTowards(down, state == 2 ? 1f - Mathf.Floor(up * 12f) / 12f : state == 1 ? 1f : 0f, Time.unscaledDeltaTime * (state == 1 ? 9f : 4f));

        /// <summary>Les rideaux de fer, les bosses, les sonnettes : tout ce qui bouge pareil dans la consigne et dans le jeu. peep : deux yeux, juste derrière ma porte.</summary>
        private void GaMove(GaRoom r, float now, bool peep)
        {
            if (r.shut != null) LivePut(r.shut, GaTvW * 0.5f, GaTvH * r.hisDown); if (r.gate != null) LivePut(r.gate, GaDoorW * 0.5f, GaDoorH * r.down);
            void Dent(RectTransform d, float t, float x, float y, float lift)
            {
                bool on = t >= 0f && t < 1f && lift < 0.95f; if (d.gameObject.activeSelf != on) d.gameObject.SetActive(on); if (!on) return;
                d.localScale = Vector3.one * SeBounce(t / 0.18f); LivePut(d, x + 9f * Mathf.Sin(now * 75f) * Mathf.Clamp01(1f - t / 0.35f), y - 600f * lift);
            }
            Dent(r.dent, now - r.hisBong, 450f, 296f, 1f - r.hisDown); Dent(r.bump, now - r.bong, GaDoorW * 0.5f, 320f, 1f - r.down);
            void Chime(Image b, float t, float last) { bool on = t >= 0f && t < last; SeSwap(b, on ? "mini_garde_sonnette_1" : "mini_garde_sonnette_0"); if (b != null) { LiveTurn(b, on ? 17f * Mathf.Sin(now * 46f) : 0f); b.transform.localScale = Vector3.one * (on ? 1.18f : 1f); } }
            float rings = now - r.rang; bool calls = rings >= 0f && rings < 3.2f && r.down < 0.5f;
            Chime(r.chime, now - r.warned, 1.1f); Chime(r.bell, calls ? rings : -1f, 3.2f);
            if (r.call.gameObject.activeSelf != calls) r.call.gameObject.SetActive(calls); if (calls) r.call.localScale = Vector3.one * SeBounce(rings / 0.2f) * (1f + 0.05f * Mathf.Sin(now * 11f));
            CuShow(r.peep, peep); if (peep && r.peep != null) LivePut(r.peep, 150f + 4f * Mathf.Sin(now * 37f), 210f + 4f * Mathf.Cos(now * 29f));
        }

        /// <summary>À la consigne : elle approche à la télé, on clique la télé, et l'autre ferme sa porte ; puis c'est ma sonnette, et je ferme la mienne.</summary>
        private void GaTeaser(RectTransform world, F.FlowView f)
        {
            const float Loop = 10.6f, Far = 0.5f, Mid = 1.6f, Near = 2.7f, Tap = 3.3f, Fall = 3.7f, Hit = 4.2f, Rise = 5f, Ring = 5.8f, Close = 7.2f, Bump = 8.1f, Open = 9f;
            F.SeatV friend = f.seats.OrderBy(q => q.player).FirstOrDefault(q => _v == null || q.player != _v.playerId); string name = friend != null ? Caps(friend.name) : "HIBOU", face = "lien_rond_" + (friend != null ? Deck.Authority.ArcanaAuthority.ToArcana(friend.classId) : "hibou");
            GaRoom r = GaMake(world); GaButtons(r, world, null, null); GaName(r, name, face); SeSwap(r.from, face); LiveText(r.warnT, "PRÉVENIR " + name); PlaceTL(r.name.rectTransform, 172, 10, 506, 64);   // la feuille couvre le bout de la télé
            RectTransform hand = CuPoint("Souris", world); Action<char> mouse = LbMouse(hand, 0f, 0f); Image dark = FairBox(world, -40, -40, StageW + 80, StageH + 80, UiKit.Ink, "Noir");
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return; float t = Mathf.Repeat(now - _liveAt, Loop);
                float Drop(float from, float to) => t < from ? 0f : t < to ? Mathf.Clamp01((t - from) / 0.12f) : 1f - Mathf.Clamp01((t - to) / 0.3f);
                r.hisDown = Drop(Fall, Rise); r.down = Drop(Close, Open); r.warned = Tap; r.hisBong = Hit; r.rang = Ring; r.bong = Bump;
                GaTv(r, t, 0, t < Far || t > Hit ? -1 : 0, t < Mid ? 0 : t < Near ? 1 : 2); GaMove(r, t, t > Ring + 0.5f && t < Bump);
                Vector2 rest = new Vector2(700f, 730f), tv = new Vector2(1010f, 560f), door = new Vector2(292f, 740f), m = t < Tap + 0.6f ? Vector2.Lerp(rest, tv, EtSmooth((t - Tap + 0.8f) / 0.65f)) : Vector2.Lerp(tv, door, EtSmooth((t - Close + 1f) / 0.85f));
                LivePut(hand, m.x, m.y); mouse(t < Tap - 0.9f ? ' ' : t < Tap ? 'N' : t < Tap + 0.45f ? 'G' : t < Close - 1.05f ? ' ' : t < Close - 0.05f ? 'N' : t < Close + 0.45f ? 'G' : ' ');
                r.warn.transform.localScale = Vector3.one * (t > Tap && t < Tap + 0.2f ? 0.95f : 1f); r.close.transform.localScale = Vector3.one * (t > Close && t < Close + 0.2f ? 0.95f : 1f);
                LiveShow(dark, Mathf.Max(1f - Mathf.Clamp01(t / 0.2f), Mathf.Clamp01((t - Loop + 0.25f) / 0.22f)));
            });
        }

        /// <summary>Tests : où cliquer pour prévenir, et pour fermer ma porte.</summary>
        public Vector2 DebugGardeTv => new Vector2(GaTvX + 450f, GaTvY + 420f);
        public Vector2 DebugGardeDoor => new Vector2(GaDoorX + 150f, GaDoorY + 500f);

        private void GardeBuild(RectTransform world, RectTransform top, F.FlowView f)
        {
            List<F.SeatV> seats = f.seats.OrderBy(s => s.player).ToList(); int mine = _v != null ? _v.playerId : 0;
            F.SeatV At(int player) => seats.FirstOrDefault(s => s.player == player); string Who(int player) => At(player) != null ? Caps(At(player).name) : "";
            string Face(int player) => "lien_rond_" + (At(player) != null ? Deck.Authority.ArcanaAuthority.ToArcana(At(player).classId) : "hibou");
            GaRoom r = GaMake(world);

            // ---- à la télé, après une entrée : qui surveillait cette porte, et ce qu'il a fait
            Image said = FairBox(r.tv, 0, 426, GaTvW, 130, GaGlass, "Ce qui s'est passé"); Image blame = ToyPiece(said.transform, "lien_rond_hibou", 14, 10, 110, 110); TextMeshProUGUI saidT = LiveFit(FairTxt(said.transform, "", 142, 12, 734, 106, 39, UiKit.Cream, true, TextAlignmentOptions.MidlineLeft), 17f);

            // ---- l'horloge, de minuit à six heures ; le canapé, et ce qu'on y perd
            RectTransform hour = CuPoint("Aiguille", world, 1672f, 262f); FairBox(hour, -5, -86, 10, 98, UiKit.Ink, "Aiguille"); Image hub = ToyPiece(hour, "consigne_rond", -15, -15, 30, 30); if (hub != null) hub.color = UiKit.Ink;
            var sit = new Image[GaSofa.Length]; for (int i = 0; i < sit.Length; i++) { sit[i] = ToyPiece(world, "mini_garde_masque_0", GaSofa[i] - 105f, GaSeatY, 210, 280, 0.5f, 1f); CuShow(sit[i], false); }
            ToyPiece(world, "mini_garde_canape", 1200, 806, 704, 240);
            Image tag = FairBox(world, 1458, 622, 424, 54, UiKit.Hex(0xf1ead7), "À trois"); UiKit.InkOutline(tag.gameObject, 4f); LiveFit(FairTxt(tag.transform, "À TROIS, C'EST PERDU.", 20, 2, 384, 50, 28, LiveRed), 12f, true); tag.gameObject.SetActive(false);
            Image dawn = FairBox(world, -40, -40, StageW + 80, StageH + 80, new Color(1f, 0.78f, 0.36f, 0f), "Le jour");
            var scare = new Image[F.LiveGarde.Seats]; for (int m = 0; m < scare.Length; m++) { scare[m] = ToyPiece(world, "mini_garde_masque_" + m, 0, 0, 420, 560, 0.5f, 0.42f); CuShow(scare[m], false); }

            // ---- mes deux gestes, et la souris qui les montre tant que je ne les ai pas faits
            bool play = false, peeped = false, boo = false, seated = true; int told = 0, closed = 0, door = -1; float landed = -100f;
            void Warn() { if (!play || _lv.garde.his == 2 || Now - r.warned < 1.2f) return; r.warned = Now; told++; _liveAct = F.LiveGarde.Warn; Sfx.Play("mini_tricycle_sonnette", 0.4f, 1.3f); }
            void Close() { if (!play || _lv.garde.mine != 0) return; closed++; _liveAct = F.LiveGarde.Shut; }
            GaButtons(r, top, Warn, Close); Action<char> tapTv = LbMouse(top, 1180f, 796f, 72f), tapDoor = LbMouse(top, 390f, 884f, 72f);

            _mapAnim.Add((now, st) =>
            {
                if (_lv == null || world == null || _lv.garde.watch.Count <= mine) return;
                F.GardeV g = _lv.garde; bool over = _lv.over, rest = g.rest > 0f; play = !over && _liveT >= 0f && !rest;
                int seen = rest ? g.door : g.watch[mine], his = rest ? 0 : g.his, own = rest ? 0 : g.mine, who = rest || over ? -1 : g.who;
                if (seen != door) { bool first = door < 0; door = seen; _liveOld[1] = _liveOld[3] = _liveOld[7] = -1; r.hisBong = -100f; GaName(r, Who(door), Face(door)); if (!first) Sfx.Play("mini_chaine_clac", 0.7f); }
                if (GaTv(r, now, Mathf.Max(0, door) % 4, who, g.step) && who >= 0)
                {
                    Sfx.Play("mini_neige", g.step == 0 ? 0.3f : 0.6f, g.step == 0 ? 0.75f : 1f);
                    if (who == F.LiveGarde.Cat && g.step == 1) Sfx.Play("mini_passager_miaou", 0.45f, 1f, 0.2f); else if (g.step == 2) Sfx.Varied("mini_gratte", 0.6f, 0.1f);
                }
                if (LiveNew(0, g.bong)) { r.bong = now; LiveShake(15f); Sfx.Play("mini_etables_bong", 1f); }
                if (LiveNew(1, g.hisBong)) { r.hisBong = now; LiveShake(5f); Sfx.Play("mini_etables_bong", 0.5f, 1.3f); }
                if (LiveNew(2, g.nil)) { LivePop(214f, 470f, "POUR RIEN !", LiveRed, 400f); LiveShake(6f); Sfx.Play("foire_ferraille", 0.9f); }
                if (LiveNew(3, g.hisNil)) Sfx.Play("foire_ferraille", 0.45f, 1.2f);
                if (LiveNew(4, g.ring)) { r.rang = now; SeSwap(r.from, Face(g.by)); Sfx.Play("mini_tricycle_sonnette", 1f); }
                if (LiveNew(6, own == 1 ? 1 : 0)) { r.rang = -100f; Sfx.Play("mini_rideau", 0.9f); LiveShake(4f); }
                if (LiveNew(7, his == 1 ? 1 : 0)) Sfx.Play("mini_rideau", 0.4f, 1.2f);
                bool peep = g.eyes && !rest && !over; if (peep && !peeped) Sfx.Play("mini_souffle", 0.8f); peeped = peep;
                r.down = GaSlide(r.down, own, g.up); r.hisDown = GaSlide(r.hisDown, his, g.hisUp); GaMove(r, now, peep);
                LiveTurn(hour, 180f * Mathf.Lerp(_lvOld.garde.night, g.night, _lvK));

                // ---- elle est entrée : sur nous, puis sur le canapé ; et la télé dit pourquoi
                if (LiveNew(5, g.inside.Count)) { _liveScareAt = now; boo = true; seated = false; LiveShake(38f); Sfx.Play("foire_bouh", 1f); Sfx.Play("mini_neige", 0.8f, 0.7f); }
                float t = now - _liveScareAt; int last = g.inside.Count - 1;
                for (int m = 0; m < scare.Length; m++)
                {
                    bool on = boo && last >= 0 && g.inside[last] == m && t < GaScare + GaFly; CuShow(scare[m], on); if (!on || scare[m] == null) continue;
                    float near = Mathf.Clamp01(t / 0.14f), fly = EtSmooth((t - GaScare) / GaFly), shiver = t < GaScare ? 12f : 0f; float seat = GaSofa[Mathf.Min(last, GaSofa.Length - 1)];
                    scare[m].transform.localScale = Vector3.one * Mathf.Lerp(0.5f + 1.9f * near * near, 0.5f, fly); LiveTurn(scare[m], 360f * fly);
                    LivePut(scare[m], Mathf.Lerp(960f, seat, fly) + shiver * Mathf.Sin(now * 61f), Mathf.Lerp(540f, GaSeatY + 118f, fly) - 230f * Mathf.Sin(fly * Mathf.PI) + shiver * Mathf.Cos(now * 53f));
                }
                if (!seated && t >= GaScare + GaFly) { seated = true; landed = now; Sfx.Play("foire_pop", 0.9f, 0.8f); }
                for (int i = 0; i < sit.Length; i++)
                {
                    bool on = i < g.inside.Count && (i < last || seated); CuShow(sit[i], on); if (!on || sit[i] == null) continue;
                    SeSwap(sit[i], "mini_garde_masque_" + g.inside[i]); float glad = over && g.inside.Count >= sit.Length ? 1f : Mathf.Clamp01(1.2f - (now - landed));   // quand une autre arrive, elles sautent de joie
                    LivePut(sit[i], GaSofa[i], GaSeatY + 280f - 34f * glad * Mathf.Abs(Mathf.Sin(now * 9f + i))); LiveTurn(sit[i], 3f * Mathf.Sin(now * 1.7f + i * 2f));
                }
                bool told1 = rest && t > GaScare; if (said.gameObject.activeSelf != told1) said.gameObject.SetActive(told1);
                if (told1)
                {
                    string eye = Who(g.eye), own1 = Who(g.door); SeSwap(blame, Face(g.why == F.LiveGarde.Ajar || g.why == F.LiveGarde.Hasty ? g.door : g.eye));
                    LiveText(saidT, g.why == F.LiveGarde.Mute ? eye + " REGARDAIT, ET N'A RIEN DIT." : g.why == F.LiveGarde.Late ? eye + " A PRÉVENU TROP TARD." : g.why == F.LiveGarde.Ajar ? eye + " AVAIT PRÉVENU, " + own1 + " N'A PAS FERMÉ."
                        : (g.why == F.LiveGarde.Lied ? eye + " AVAIT CRIÉ" : own1 + " AVAIT FERMÉ") + " POUR RIEN : LA PORTE ÉTAIT COINCÉE.");
                }
                bool warnTag = seated && !over && g.inside.Count > 0 && g.inside.Count < sit.Length; if (tag.gameObject.activeSelf != warnTag) tag.gameObject.SetActive(warnTag);
                LiveShow(dawn, Mathf.MoveTowards(dawn.color.a, over && g.inside.Count < sit.Length ? 0.06f : 0f, Time.unscaledDeltaTime * 0.08f));

                // ---- mes deux boutons ; la télé et la porte se cliquent aussi
                bool alert = who >= 0 && who < F.LiveGarde.Cat && g.step > 0 && his == 0 && now - r.warned > 1.6f, rung = now - r.rang < 3.2f || peep;
                foreach (Button b in new[] { r.warn, r.close }) if (b.gameObject.activeSelf == (over || rest)) b.gameObject.SetActive(!over && !rest);
                r.warn.interactable = play && his != 2; LiveText(r.warnT, his == 2 ? "SA PORTE EST COINCÉE" : "PRÉVENIR " + Who(door)); r.warn.transform.localScale = Vector3.one * (play && alert ? 1f + 0.05f * Mathf.Abs(Mathf.Sin(now * 7f)) : 1f);
                r.close.interactable = play && own == 0; LiveText(r.closeT, own == 2 ? "ELLE REMONTE…" : own == 1 ? "FERMÉE" : "FERMER TA PORTE"); r.close.transform.localScale = Vector3.one * (play && own == 0 && rung ? 1f + 0.06f * Mathf.Abs(Mathf.Sin(now * 9f)) : 1f);
                char click = (now * 1.6f) % 1f < 0.5f ? 'G' : 'N'; tapTv(play && alert && told < 2 ? click : ' '); tapDoor(play && own == 0 && rung && closed < 2 ? click : ' ');
                if (!play) return;
                if (_liveRight) Warn();
                if (!_fairClick) return;
                if (_fairMx >= GaTvX && _fairMx <= GaTvX + GaTvW && _fairMy >= GaTvY && _fairMy <= GaTvY + GaTvH) Warn();
                else if (_fairMx >= 10f && _fairMx <= 378f && _fairMy >= 60f && _fairMy <= 890f) Close();
            });
        }
    }
}
