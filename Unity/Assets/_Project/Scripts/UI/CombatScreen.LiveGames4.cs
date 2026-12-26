using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Deck.Authority;
using Deck.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// Les mini-jeux du lot 4 : la Chambre Rouge. Toute la table lit le même mot, écrit à l'envers, et touche le même objet. Un seul geste, le clic ; mais la patte du joueur
    /// remplace sa souris, et elle va à l'envers (sauf celle du possédé). Où sont les colonnes : LiveChambre (StandX, StandY), pour que les robots et les essais visent juste ;
    /// ce sont les mesures de Docs/maquette-vfx/minijeux4.js, qui dessine la pièce.
    /// </summary>
    public sealed partial class CombatScreen
    {
        // ================================================================== LA CHAMBRE ROUGE

        private static readonly string[] ChambreThings = { "lampe", "cafe", "tarte", "buche", "disque", "chouette", "bague", "miroir" };
        /// <summary>Le pied des quatre fauteuils, dans l'ordre où ils se remplissent.</summary>
        private static readonly Vector2[] ChambreChairs = { new Vector2(590, 596), new Vector2(1330, 596), new Vector2(320, 596), new Vector2(1600, 596) };
        private const int ChambreOwl = 5;
        private const float ChambreMid = 960f, ChambreCardY = 713f, ChambreFlip = 0.24f, ChambrePawBig = 0.52f, ChambrePawSmall = 0.42f, ChambreChip = 54f, ChambreGap = 48f;   // le carton ; le temps qu'il met à se retourner ; les pattes ; les médaillons, et de l'un à l'autre
        private static readonly Color ChambreHot = UiKit.Hex(0xf0624a), ChambreGold = UiKit.Hex(0xffd873);

        private static Vector2 ChambreStand(int i) => new Vector2(F.LiveChambre.StandX[i], F.LiveChambre.StandY[i]);

        /// <summary>Le mot dans la langue du joueur, lu de droite à gauche, lettre par lettre (un accent reste sur sa lettre).</summary>
        private static string Backwards(string french)
        {
            string s = Loc.T(french); TextElementEnumerator e = StringInfo.GetTextElementEnumerator(s); var letters = new List<string>();
            while (e.MoveNext()) letters.Add(e.GetTextElement());
            letters.Reverse(); return string.Concat(letters);
        }

        /// <summary>La même voix, la bande retournée, dans la langue du joueur.</summary>
        private static string ChambreVoice(int word) => "mini_envers_" + word + (LocBoot.Language == Loc.French ? "" : "_" + LocBoot.Language);

        /// <summary>Le passage : la forêt derrière, les deux pans du rideau qui se resserrent vers les bords. De 0 (fermé) à 1 (ouvert).</summary>
        private Action<float> ChambreCurtain(RectTransform world)
        {
            RectTransform hole = LiveMask(world, "Passage", 772, 112, 376, 488);
            LiveDecor(hole, "mini_chambre_foret", 380, 488, UiKit.Hex(0x1d2a3c));
            Image left = ToyPiece(world, "mini_chambre_pan", 768, 96, 201, 503, 0f, 0f), right = ToyPiece(world, "mini_chambre_pan", 1152, 96, 201, 503, 0f, 0f);
            return u =>
            {
                float s = 1f - 0.76f * u;
                if (left != null) left.transform.localScale = new Vector3(s, 1f, 1f);
                if (right != null) right.transform.localScale = new Vector3(-s, 1f, 1f);
            };
        }

        private Image ChambreDouble(Transform parent, string classId, int chair)
        {
            Vector2 q = ChambreChairs[chair];
            return ToyPiece(parent, "mini_chambre_double_" + ArcanaAuthority.ToArcana(classId), q.x - 108f, q.y - 334f, 216, 324, 0.5f, 1f);
        }

        private Image ChambreThing(RectTransform world, int thing, int stand)
        {
            Vector2 q = ChambreStand(stand);
            return ToyPiece(world, "mini_chambre_" + ChambreThings[thing], q.x - 75f, q.y - 143f, 150, 150, 0.5f, 0.95f);
        }

        // ------------------------------------------------------------------ le mot

        /// <summary>Le carton où s'écrit le mot, et sous lui le temps qui reste.</summary>
        private sealed class ChambreCard { public RectTransform root, turn, time; public Image paper, bar; public TextMeshProUGUI word; public int sig = -1; }

        private ChambreCard ChambreCardMake(RectTransform parent, float x, float size = 1f)
        {
            RectTransform at = CuPoint("Le mot", parent, x, ChambreCardY); at.localScale = Vector3.one * size; var k = new ChambreCard { time = CuPoint("Temps du mot", at, 0f, 115f) };
            FairBox(k.time, -260f, -10f, 520f, 20f, UiKit.Ink, "Bord"); k.bar = FairBox(k.time, -256f, -6f, 512f, 12f, UiKit.Ochre, "Reste"); k.bar.rectTransform.pivot = new Vector2(0f, 0.5f); LivePut(k.bar, -256f, 0f);
            k.root = CuPoint("Carton du mot", at); k.paper = ToyPiece(k.root, "mini_chambre_carton", -260f, -95f, 520, 190);
            k.turn = CuPoint("Mot", k.root); k.word = LiveFit(FairTxt(k.turn, "", -238f, -62f, 476f, 124f, 88f, UiKit.Ink), 30f, true); return k;
        }

        /// <summary>way : comment le mot est écrit ; t : depuis quand il est là ; told : depuis quand on a la réponse (moins que zéro : on cherche encore) ; left : ce qui reste du temps, de 0 à 1.</summary>
        private static void ChambreCardPose(ChambreCard k, float now, int word, int way, float t, float told, bool good, float left)
        {
            bool answer = told >= ChambreFlip * 0.5f, turns = way == F.LiveChambre.Turns && !answer; string french = F.LiveChambre.Words[Mathf.Clamp(word, 0, F.LiveChambre.Things - 1)];
            int sig = word * 8 + (answer ? 7 : way); if (sig != k.sig)
            {
                k.sig = sig; string shown = answer || way == F.LiveChambre.Down || way == F.LiveChambre.Mirror ? Loc.T(french) : Backwards(french); if (k.word is LocText l) l.Put(french, shown); else k.word.text = shown;
                LiveTurn(k.turn, !answer && way == F.LiveChambre.Down ? 180f : 0f); k.turn.localScale = new Vector3(!answer && way == F.LiveChambre.Mirror ? -1f : 1f, 1f, 1f);
            }
            // il arrive retourné, comme tout le reste ici ; pour la réponse, il fait un tour sur lui-même, et le mot est à l'endroit
            float side = told >= 0f ? Mathf.Max(0.04f, Mathf.Abs(1f - 2f * Mathf.Clamp01(told / ChambreFlip))) : Mathf.Lerp(-1f, 1f, EtSmooth(t / 0.35f)), size = (turns ? 0.8f : 1f) * (answer ? 1f + 0.08f * Mathf.Sin(Mathf.Clamp01((told - 0.12f) / 0.3f) * Mathf.PI) : 1f);
            k.root.localScale = new Vector3(side * size, size, 1f); LiveTurn(k.root, turns ? 74f * t : 0f); LivePut(k.root, 0f, turns ? -118f * EtSmooth(t / 0.35f) : 0f);   // quand il tourne, il monte : il ne passe jamais sur le temps ni sur ce qui est écrit dessous
            if (k.paper != null) k.paper.color = !answer ? Color.white : good ? ChambreGold : UiKit.Hex(0xf5a08c);
            bool asks = told < 0f; if (k.time.gameObject.activeSelf != asks) k.time.gameObject.SetActive(asks); if (!asks) return;
            k.bar.rectTransform.sizeDelta = new Vector2(512f * Mathf.Clamp01(left), 12f); k.bar.color = left < 0.3f ? Color.Lerp(LiveRed, ChambreHot, 0.5f + 0.5f * Mathf.Sin(now * 14f)) : UiKit.Ochre;
        }

        /// <summary>Une patte : le bout de ses doigts est au point donné. tap : elle vient de toucher.</summary>
        private static void ChambrePawAt(Image paw, float x, float y, float size, bool tap) { if (paw == null) return; LivePut(paw, x, y + 44f * size - 16f + (tap ? 11f : 0f)); LiveTurn(paw, Mathf.Clamp((x - ChambreMid) * 0.016f, -14f, 14f)); paw.transform.localScale = Vector3.one * size; }

        // ------------------------------------------------------------------ la consigne

        /// <summary>À la consigne, deux mots : ma souris part à droite, ma patte part à gauche et touche l'objet, les autres le touchent aussi, et le mot se remet à l'endroit. Puis dans l'autre sens.</summary>
        private void ChambreTeaser(RectTransform world, F.FlowView f)
        {
            const float Each = 4.2f, Go = 0.8f, There = 2f, Tap = 2.3f, Told = 2.8f, Axis = 740f; int[] words = { 2, 6 }, ways = { F.LiveChambre.Letters, F.LiveChambre.Down }, stands = { 1, 5 }, slots = { 0, 2, 4, 5, 1, 6, 3, 7 };
            RectTransform stage = CuStage(world); Action<float> curtain = ChambreCurtain(stage); Image glow = ToyPiece(stage, "mini_lueur", 0, 0, 320, 320); if (glow != null) glow.color = ChambreGold;
            Image[] thing = Enumerable.Range(0, F.LiveChambre.Things).Select(i => ChambreThing(stage, slots[i], i)).ToArray(); ChambreCard card = ChambreCardMake(stage, 920f, 0.9f);   // entre les colonnes et la feuille
            List<F.SeatV> seats = f.seats.OrderBy(s => s.player).ToList(); int me = Mathf.Max(0, seats.FindIndex(s => _v != null && s.player == _v.playerId)); Image paw = TcPaw(stage, FairHero()); Image[] chip = seats.Select(s => ToyPiece(stage, LiveFace(s), 0, 0, ChambreChip, ChambreChip)).ToArray();
            // deux flèches, une sous la patte, une sous la souris : elles vont chacune de son côté
            Image[] arrow = Enumerable.Range(0, 2).Select(i => ToyPiece(stage, "mini_passager_fleche", 0, 0, 60, 65)).ToArray(); if (arrow[0] != null) arrow[0].color = ChambreHot; if (arrow[1] != null) arrow[1].color = UiKit.Ochre;
            RectTransform hand = CuPoint("Souris", stage); Action<char> mouse = LbMouse(hand, 0f, 0f, 84f); Image dark = FairBox(world, -40, -40, StageW + 80, StageH + 80, UiKit.Ink, "Noir");
            _mapAnim.Add((now, st) =>
            {
                if (world == null) return; float all = Mathf.Repeat(now - _liveAt, Each * 2f + 0.5f), t = Mathf.Min(all, Each * 2f); int n = t >= Each ? 1 : 0; t -= Each * n; bool told = t >= Told;
                Vector2 from = n == 0 ? new Vector2(Axis, 905f) : ChambreStand(stands[0]) - new Vector2(0f, F.LiveChambre.Tip), to = ChambreStand(stands[n]) - new Vector2(0f, F.LiveChambre.Tip), p = Vector2.Lerp(from, to, EtSmooth((t - Go) / (There - Go))); float side = to.x < from.x ? -1f : 1f;
                ChambrePawAt(paw, p.x, p.y, ChambrePawBig, t >= Tap && t < Tap + 0.1f); LivePut(hand, 2f * Axis - p.x, 905f); mouse(t >= Tap && t < Tap + 0.4f ? 'G' : 'M'); bool moves = t > Go - 0.25f && t < There; float push = 10f * Mathf.Sin(now * 9f);
                for (int i = 0; i < 2; i++) { CuShow(arrow[i], moves); float s = i == 0 ? side : -side; if (arrow[i] == null) continue; LivePut(arrow[i], (i == 0 ? p.x : 2f * Axis - p.x) + s * (88f + push), i == 0 ? p.y + 30f : 905f); LiveTurn(arrow[i], -90f * s); }
                for (int s = 0; s < chip.Length; s++) { float at = s == me ? Tap : Tap - 0.8f + 0.24f * s; bool on = t >= at; CuShow(chip[s], on); if (!on || chip[s] == null) continue; LivePut(chip[s], to.x + (s - (chip.Length - 1) * 0.5f) * ChambreGap, ChambreStand(stands[n]).y + 66f - (told ? 10f * Mathf.Abs(Mathf.Sin((t - Told) * 9f)) * Mathf.Clamp01(1.6f - t + Told) : 0f)); chip[s].transform.localScale = Vector3.one * Mathf.Max(0.05f, SeBounce((t - at) / 0.2f)); }
                for (int i = 0; i < thing.Length; i++) if (thing[i] != null) { bool hit = told && i == stands[n]; LivePut(thing[i], ChambreStand(i).x, ChambreStand(i).y - 0.5f - (hit ? 26f * Mathf.Abs(Mathf.Sin((t - Told) * 7f)) * Mathf.Clamp01(1f - (t - Told) / 0.9f) : 0f)); }
                if (glow != null) { LivePut(glow, to.x, ChambreStand(stands[n]).y - 70f); LiveShow(glow, told ? 0.75f * Mathf.Clamp01((t - Told) / 0.15f) : 0f); } ChambreCardPose(card, now, words[n], ways[n], t, told ? t - Told : -1f, true, 1f - t / 5f); curtain(EtSmooth(0.24f * (n + EtSmooth((t - Told) / 0.6f))));
                LiveShow(dark, Mathf.Max(1f - Mathf.Clamp01(all / 0.2f), Mathf.Clamp01((all - Each * 2f - 0.2f) / 0.28f)));
            });
        }

        // ------------------------------------------------------------------ la partie

        /// <summary>La colonne sous ce point de la pièce, -1 : aucune.</summary>
        private static int ChambreUnder(float x, float y)
        {
            int best = -1; float least = 86f; for (int i = 0; i < F.LiveChambre.Things; i++) { Vector2 q = ChambreStand(i); float d = Mathf.Abs(x - q.x); if (d < least && y > q.y - 165f && y < q.y + 104f) { least = d; best = i; } } return best;
        }

        /// <summary>Tests : où mettre la souris pour que ma patte touche cette chose.</summary>
        public Vector2 DebugChambreMouse(int thing) { F.ChambreV r = _lv.chambre; Vector2 q = ChambreStand(Mathf.Max(0, r.slots.IndexOf(thing))); return new Vector2(r.straight ? q.x : F.LiveChambre.Wide - q.x, q.y - F.LiveChambre.Tip); }

        private void ChambreBuild(RectTransform world, RectTransform top, F.FlowView f)
        {
            const int Chairs = F.LiveChambre.Chairs, Things = F.LiveChambre.Things; const float Lands = 0.86f;   // la cymbale à l'envers, puis le double tombe dans son fauteuil
            List<F.SeatV> seats = f.seats.OrderBy(s => s.player).ToList(); int all = seats.Count, mine = Mathf.Clamp(_v != null ? _v.playerId : 0, 0, all - 1); string Who(int s) => Caps(seats[Mathf.Clamp(s, 0, all - 1)].name);

            // ---- du fond vers le devant : le rideau, les fauteuils, les choses, les pattes (la mienne en dernier), puis qui touche quoi
            RectTransform stage = CuStage(world); Action<float> curtain = ChambreCurtain(stage); RectTransform sofa = CuPoint("Fauteuils", stage); var twin = new Image[Chairs]; var satAt = new float[Chairs]; var landed = new bool[Chairs];
            Image glow = ToyPiece(stage, "mini_lueur", 0, 0, 340, 340); if (glow != null) glow.color = ChambreGold; CuShow(glow, false); Image[] thing = Enumerable.Range(0, Things).Select(i => ChambreThing(stage, i, i)).ToArray();
            var paw = new Image[all]; foreach (int s in Enumerable.Range(0, all).OrderBy(s => s == mine ? 1 : 0)) paw[s] = TcPaw(stage, ArcanaAuthority.ToArcana(seats[s].classId));
            Image ring = ToyPiece(stage, "mini_passager_anneau", 0, 0, ChambreChip + 12f, ChambreChip + 12f); if (ring != null) ring.color = UiKit.Ochre; CuShow(ring, false); Image[] chip = seats.Select(s => ToyPiece(stage, LiveFace(s), 0, 0, ChambreChip, ChambreChip)).ToArray(), cross = seats.Select(s => ToyPiece(stage, "mini_cube_croix", 0, 0, 34, 34)).ToArray(); foreach (Image i in chip.Concat(cross)) CuShow(i, false);
            // le nom de la chose sous ma patte
            Image tagB = FairBox(stage, 0, 0, 184, 38, LiveNight, "Nom de la chose"); UiKit.InkOutline(tagB.gameObject, 3f); TextMeshProUGUI tag = LiveFit(FairTxt(tagB.transform, "", 6, 0, 172, 38, 24, UiKit.Cream), 12f, true); tagB.gameObject.SetActive(false);
            // la lumière vacille : tout est noir, sauf les yeux de ceux qui sont assis. Et ceux de la chouette
            Image night = FairBox(stage, -40, -40, StageW + 80, StageH + 80, new Color(0.03f, 0.015f, 0.03f, 0f), "Noir"); Image Eye(float x, float y) { Image e = Img(stage, "visee_point", "Œil dans le noir"); Place(e.rectTransform, x, y, 20, 14); e.enabled = false; return e; }
            Image[] eye = Enumerable.Range(0, Chairs * 2).Select(i => Eye(ChambreChairs[i / 2].x + (i % 2 == 0 ? -15f : 15f), ChambreChairs[i / 2].y - 250f)).ToArray(), owl = { Eye(0, 0), Eye(0, 0) };

            // ---- devant, ce qui se lit : le compteur pendu à la tringle, le mot, et ce qu'il faut savoir
            Image sum = FairBox(top, 890, 78, 140, 50, UiKit.Hex(0xf1ead7), "Compte"); UiKit.InkOutline(sum.gameObject, 4f); TextMeshProUGUI count = LiveFit(FairTxt(sum.transform, "", 4, 0, 132, 50, 32, UiKit.Ink), 18f, true);
            ChambreCard card = ChambreCardMake(top, ChambreMid); card.root.gameObject.SetActive(false); card.time.gameObject.SetActive(false);
            Image sayB = FairBox(top, 704, 852, 512, 54, LiveNight, "À savoir"); UiKit.InkOutline(sayB.gameObject, 3f); TextMeshProUGUI say = LiveFit(FairTxt(sayB.transform, "", 10, 0, 492, 54, 29, UiKit.Cream), 15f, true); sayB.gameObject.SetActive(false);

            int[] shown = null; int[] held = Enumerable.Repeat(-1, all).ToArray(); float[] heldAt = new float[all], px = new float[all], py = new float[all]; bool first = true; int guess = -1; float open = 0f, dark = 0f, wordAt = -10f, toldAt = -10f, movedAt = -10f, tapAt = -10f, guessAt = -10f, overAt = -1f, tickAt = -10f;
            _mapAnim.Add((now, st) =>
            {
                if (_lv == null || world == null) return; F.ChambreV r = _lv.chambre, o = _lvOld != null && _lvOld.chambre.px.Count == _lv.chambre.px.Count ? _lvOld.chambre : r; if (r.slots.Count < Things || r.px.Count < all || r.pick.Count < all) return;
                bool over = _lv.over, play = !over && _liveT >= 0f, asks = play && r.phase == 1 && !r.dark, told = r.phase == 2; if (over && overAt < 0f) overAt = now;
                if (first) { first = false; shown = r.slots.ToArray(); open = 0.92f * r.done / Mathf.Max(1, r.need); for (int i = 0; i < Chairs; i++) { landed[i] = i < r.doubles.Count; satAt[i] = landed[i] ? now - 10f : -1f; } for (int s = 0; s < all; s++) { px[s] = r.px[s]; py[s] = r.py[s]; held[s] = r.pick[s]; } }

                // ---- ce que l'hôte annonce : un mot arrive, il est jugé, la lumière vacille
                if (LiveNew(2, r.no + 1)) { wordAt = now; guess = -1; Sfx.Play("mini_boite", 0.35f, 1.3f); Sfx.Play(ChambreVoice(r.word), 1f, 1f, 0.12f); }
                if (LiveNew(0, r.stamp))
                {
                    toldAt = now; LivePop(ChambreMid, 520f, r.good ? "JUSTE !" : "FAUX !", r.good ? UiKit.Ochre : ChambreHot);
                    if (r.good) { Sfx.Play("mini_chambre_juste", 0.9f); Sfx.Play("mini_chambre_rideau", 0.9f, 1f, 0.25f); } else { Sfx.Play("mini_chambre_faux", 0.8f); Sfx.Play("mini_chambre_double", 1f, 1f, 0.1f); LiveShake(5f); }
                }
                if (LiveNew(1, r.swaps)) { Sfx.Play("mini_chambre_vacille", 0.9f); movedAt = now + F.LiveChambre.DarkTime; guess = -1; }

                // ---- ma patte remplace ma souris (sauf sur la barre du haut, où elle ne va pas), tout de suite ; celles des autres glissent
                if (!over && !_popupOpen && !_colOpen && _fairMy > 62f) GameCursor.Away(); float glide = 1f - Mathf.Exp(-16f * Mathf.Min(0.1f, Time.unscaledDeltaTime));
                for (int s = 0; s < all; s++) { if (s == mine) { px[s] = r.straight ? _fairMx : F.LiveChambre.Wide - _fairMx; py[s] = _fairMy; } else { px[s] = Mathf.Lerp(px[s], Mathf.Lerp(o.px[s], r.px[s], _lvK), glide); py[s] = Mathf.Lerp(py[s], Mathf.Lerp(o.py[s], r.py[s], _lvK), glide); } CuShow(paw[s], !over); ChambrePawAt(paw[s], px[s], py[s], s == mine ? ChambrePawBig : ChambrePawSmall, s == mine ? now - tapAt < 0.1f : now - heldAt[s] < 0.12f && held[s] >= 0); }
                int hover = !over && !r.dark && !told ? ChambreUnder(px[mine], py[mine]) : -1;
                if (hover >= 0 && asks && _fairClick) { tapAt = now; if (r.slots[hover] != r.pick[mine]) { _liveAct = guess = r.slots[hover]; guessAt = now; } }

                // ---- le rideau s'ouvre d'un cran par mot juste ; au dernier, en grand. Les fauteuils se remplissent
                open = Mathf.MoveTowards(open, over && _lv.level == 2 ? 1f : 0.92f * r.done / Mathf.Max(1, r.need), Time.unscaledDeltaTime * (over ? 0.9f : 0.35f)); curtain(EtSmooth(open)); Sit(now, r, over);

                // ---- le noir : les choses n'y changent de place qu'une fois qu'on n'y voit plus rien
                dark = Mathf.MoveTowards(dark, r.dark ? 1f : 0f, Time.unscaledDeltaTime * (r.dark ? 9f : 5f)); if (!r.dark || dark > 0.95f) shown = r.slots.ToArray(); night.enabled = dark > 0f; night.color = new Color(0.03f, 0.015f, 0.03f, 0.95f * dark);
                for (int i = 0; i < eye.Length; i++) { eye[i].enabled = dark > 0f && i / 2 < r.doubles.Count && landed[i / 2]; eye[i].color = new Color(UiKit.Cream.r, UiKit.Cream.g, UiKit.Cream.b, dark); }
                Vector2 perch = ChambreStand(Mathf.Max(0, Array.IndexOf(shown, ChambreOwl))); bool lid = Mathf.Repeat(now, 0.7f) < 0.1f; for (int i = 0; i < 2; i++) { LivePut(owl[i], perch.x + (i == 0 ? -15f : 13f), perch.y - 104f); owl[i].enabled = dark > 0.9f && !lid; owl[i].color = new Color(ChambreGold.r, ChambreGold.g, ChambreGold.b, dark); }

                // ---- les choses : celle du mot saute quand on sait ; celle qui est sous ma patte grossit, et dit son nom
                float since = now - toldAt; Vector2 right = ChambreStand(Mathf.Max(0, Array.IndexOf(shown, r.word))); if (glow != null) { LivePut(glow, right.x, right.y - 70f); LiveShow(glow, told && !over ? 0.8f * Mathf.Clamp01(since / 0.15f) : 0f); }
                for (int i = 0; i < Things; i++) { Image im = thing[shown[i]]; if (im == null) continue; bool hit = told && !over && shown[i] == r.word; LivePut(im, ChambreStand(i).x, ChambreStand(i).y - 0.5f - (hit ? 30f * Mathf.Abs(Mathf.Sin(since * 7f)) * Mathf.Clamp01(1f - since / 0.9f) : 0f)); im.transform.localScale = Vector3.one * (hit ? 1.1f : i == hover ? 1.08f : 1f); }
                if (tagB.gameObject.activeSelf != hover >= 0) tagB.gameObject.SetActive(hover >= 0); if (hover >= 0) { LiveText(tag, F.LiveChambre.Words[r.slots[hover]]); LivePut(tagB, ChambreStand(hover).x, ChambreStand(hover).y + 22f); }
                Touch(now, r, over);

                // ---- ce qui se lit
                LiveText(count, r.done + " / " + r.need); count.color = r.done >= r.need ? LiveRed : UiKit.Ink; bool there = play && r.word >= 0; if (card.root.gameObject.activeSelf != there) card.root.gameObject.SetActive(there); float left = r.left / Mathf.Max(0.1f, r.window);
                if (there) ChambreCardPose(card, now, r.word, r.way, now - wordAt, told ? since : -1f, r.good, left); else if (card.time.gameObject.activeSelf) card.time.gameObject.SetActive(false);
                if (asks && left < 0.3f && r.pick[mine] < 0 && now - tickAt > 0.4f) { tickAt = now; Sfx.Play("tictac", 0.4f); }
                int bad = r.wrong.Count; string line = !play ? null
                    : told ? bad == 0 ? null : r.good ? "SAUF " + Who(r.wrong[0]) + " !" : bad >= all ? "TOUT LE MONDE A FAUX !" : bad == 1 ? "ERREUR : " + Who(r.wrong[0]) + "." : bad == 2 ? "ERREURS : " + Who(r.wrong[0]) + " ET " + Who(r.wrong[1]) + "." : "TROIS ERREURS !"
                    : now > movedAt - 0.1f && now < movedAt + 1.8f ? "Tout a changé de place !" : r.no > 1 || r.dark ? null : r.pick[mine] >= 0 ? "Tu peux encore changer d'avis." : r.straight ? "Ta patte va droit. Celle des autres, non." : "Ta patte va à l'envers de ta souris !";
                bool talks = line != null && !(told && since < ChambreFlip * 0.5f); if (sayB.gameObject.activeSelf != talks) sayB.gameObject.SetActive(talks); if (talks) { LiveText(say, line); say.color = told && !r.good ? ChambreHot : told ? UiKit.Ochre : UiKit.Cream; }
            });

            // les doubles : une cymbale à l'envers, puis l'un d'eux tombe dans son fauteuil. À la fin, ils se retournent et s'en vont, ou ils se lèvent
            void Sit(float now, F.ChambreV r, bool over)
            {
                float end = over ? Mathf.Clamp01((now - overAt - 0.7f) / 0.5f) : 0f, up = _lv.level != 2 && r.doubles.Count >= Chairs ? end : 0f, gone = _lv.level == 2 ? end : 0f;
                for (int i = 0; i < Mathf.Min(Chairs, r.doubles.Count); i++)
                {
                    if (satAt[i] < 0f) satAt[i] = now + Lands; if (twin[i] == null) twin[i] = ChambreDouble(sofa, seats[Mathf.Clamp(r.doubles[i], 0, all - 1)].classId, i); if (twin[i] == null) continue;
                    float u = Mathf.Clamp01((now - satAt[i]) / 0.16f); twin[i].enabled = now >= satAt[i] && gone < 1f; if (u > 0f && !landed[i]) { landed[i] = true; LiveShake(12f); }
                    LivePut(twin[i], ChambreChairs[i].x, ChambreChairs[i].y - 10f - 90f * (1f - u) * (1f - u) - 34f * up); twin[i].transform.localScale = new Vector3((1f + 0.12f * up) * (1f - gone), 1f + 0.12f * up, 1f);
                }
            }

            // qui touche quoi : les médaillons, au pied de la chose. Quand on sait, les justes sautent, les autres sont barrés
            void Touch(float now, F.ChambreV r, bool over)
            {
                int[] pick = r.pick.ToArray(); if (guess >= 0 && r.phase == 1 && !r.dark && now - guessAt < 0.5f) pick[mine] = guess; bool told = r.phase == 2; float since = now - toldAt;
                for (int s = 0; s < all; s++)
                {
                    int p = pick[s]; if (p != held[s]) { held[s] = p; if (p >= 0) { heldAt[s] = now; Sfx.Play("toc", s == mine ? 0.55f : 0.3f, 0.92f + 0.07f * s); } }
                    bool on = p >= 0 && !r.dark && !over, wrong = on && told && r.wrong.Contains(s); CuShow(chip[s], on); CuShow(cross[s], wrong && since > 0.12f); if (s == mine) CuShow(ring, on); if (!on || chip[s] == null) continue;
                    int n = pick.Count(k => k == p), rank = pick.Take(s).Count(k => k == p); Vector2 q = ChambreStand(Mathf.Max(0, Array.IndexOf(shown, p))); float z = Mathf.Max(0.05f, SeBounce((now - heldAt[s]) / 0.2f)), x = q.x + (rank - (n - 1) * 0.5f) * ChambreGap + (wrong && since < 0.7f ? 5f * Mathf.Sin(now * 55f) : 0f), y = q.y + 66f - (told && !wrong ? 14f * Mathf.Abs(Mathf.Sin(since * 9f + s)) * Mathf.Clamp01(1.4f - since) : 0f);
                    LivePut(chip[s], x, y); chip[s].transform.localScale = Vector3.one * z; chip[s].color = wrong ? UiKit.Hex(0xff9a86) : Color.white; if (s == mine && ring != null) { LivePut(ring, x, y); ring.transform.localScale = Vector3.one * z; } if (cross[s] != null) LivePut(cross[s], x + 17f, y + 18f);
                }
            }
        }
    }
}
