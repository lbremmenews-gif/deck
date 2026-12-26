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
    /// Les mini-jeux du lot 4 : la Chambre Rouge. Chaque écran ne montre que ce que l'hôte lui envoie : le mot que J'entends, et pour qui il est.
    /// Les mesures sont celles de Docs/maquette-vfx/minijeux4.js (les images) et minijeuxfilm4.js (l'aperçu en film).
    /// </summary>
    public sealed partial class CombatScreen
    {
        // ================================================================== LA CHAMBRE ROUGE

        private static readonly string[] ChambreThings = { "lampe", "cafe", "tarte", "buche", "disque", "chouette", "bague", "miroir" };
        /// <summary>Le dessus des huit colonnes, et le pied des quatre fauteuils dans l'ordre où ils se remplissent.</summary>
        private static readonly Vector2[] ChambreStands = { new Vector2(185, 690), new Vector2(455, 690), new Vector2(1465, 690), new Vector2(1735, 690), new Vector2(320, 850), new Vector2(590, 850), new Vector2(1330, 850), new Vector2(1600, 850) };
        private static readonly Vector2[] ChambreChairs = { new Vector2(590, 596), new Vector2(1330, 596), new Vector2(320, 596), new Vector2(1600, 596) };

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
            Vector2 q = ChambreStands[stand];
            return ToyPiece(world, "mini_chambre_" + ChambreThings[thing], q.x - 75f, q.y - 143f, 150, 150, 0.5f, 0.95f);
        }

        /// <summary>Le carton où s'écrit mon mot : pour qui il est, le mot à l'envers, le temps qui lui reste.</summary>
        private sealed class ChambreCard { public RectTransform root, fill; public RawImage face; public TextMeshProUGUI who, word; public Image bar; }

        private ChambreCard ChambreCardMake(RectTransform parent)
        {
            var k = new ChambreCard { root = UiKit.Rect("Carton du mot", parent) };
            PlaceTL(k.root, 700, 618, 520, 190); ToyPiece(k.root, "mini_chambre_carton", 0, 0, 520, 190);
            RectTransform pr = UiKit.Rect("Portrait", k.root); PlaceTL(pr, 20, 31, 82, 128); k.face = pr.gameObject.AddComponent<RawImage>(); k.face.raycastTarget = false;
            k.who = LiveFit(FairTxt(k.root, "", 112, 27, 388, 34, 25, LiveRed), 13f, true); k.word = LiveFit(FairTxt(k.root, "", 112, 59, 388, 76, 62, UiKit.Ink), 28f, true);
            FairBox(k.root, 112, 141, 388, 14, UiKit.Ink, "Temps du mot"); k.bar = FairBox(k.root, 115, 144, 382, 8, UiKit.Ochre, "Reste"); k.fill = k.bar.rectTransform; k.fill.pivot = new Vector2(0f, 0.5f); LivePut(k.fill, 115f, 148f);
            return k;
        }

        private void ChambreCardSay(ChambreCard k, F.SeatV to, int word)
        {
            k.face.texture = to != null && _art != null ? _art.HeroCard(to.classId, out _) : null; k.face.color = k.face.texture != null ? Color.white : UiKit.Muted;
            LiveText(k.who, to != null ? "POUR " + Caps(to.name) : ""); string w = F.LiveChambre.Words[Mathf.Clamp(word, 0, F.LiveChambre.Things - 1)];
            if (k.word is LocText l) l.Put(w, Backwards(w)); else k.word.text = Backwards(w);
        }

        /// <summary>À la consigne : le rideau à moitié ouvert, ton double déjà assis, et un mot pour ton voisin.</summary>
        private void ChambreTeaser(RectTransform world, F.FlowView f)
        {
            Action<float> curtain = ChambreCurtain(world); ChambreDouble(world, FairHero(), 0);
            for (int i = 0; i < F.LiveChambre.Things; i++) ChambreThing(world, i, i);
            List<F.SeatV> seats = f.seats.OrderBy(s => s.player).ToList(); int me = seats.FindIndex(s => _v != null && s.player == _v.playerId);
            ChambreCard card = ChambreCardMake(world); card.root.anchoredPosition += new Vector2(-84f, 0f); if (seats.Count > 0) ChambreCardSay(card, seats[(me + 1) % seats.Count], 2);   // entier, à gauche de la feuille
            card.fill.sizeDelta = new Vector2(306f, 8f);
            _mapAnim.Add((now, st) => { if (card.root != null) curtain(0.35f + 0.1f * Mathf.Sin(now * 1.1f)); });
        }

        private void ChambreBuild(RectTransform world, RectTransform top, F.FlowView f)
        {
            Color hot = UiKit.Hex(0xf0624a), quiet = UiKit.Hex(0x9a90a4);
            Dictionary<int, F.SeatV> seats = f.seats.ToDictionary(s => s.player);
            string NameOf(int s) => seats.TryGetValue(s, out F.SeatV v) ? v.name : "";
            const int Chairs = F.LiveChambre.Chairs, Things = F.LiveChambre.Things;
            Action<float> curtain = ChambreCurtain(world);
            RectTransform sofa = UiKit.Rect("Fauteuils", world); PlaceTL(sofa, 0, 0, StageW, StageH);
            var twin = new Image[Chairs]; var satAt = new float[Chairs]; var landed = new bool[Chairs];
            var thing = new Image[Things]; for (int i = 0; i < Things; i++) thing[i] = ChambreThing(world, i, i);
            // la patte de celui qui touche, dans son rond
            Image ring = ToyPiece(world, "mini_rond", 0, 0, 176, 176); if (ring != null) ring.enabled = false;
            var paw = new Dictionary<int, Image>();
            foreach (F.SeatV s in f.seats) { Image p = ToyPiece(world, "mini_ouija_patte_" + ArcanaAuthority.ToArcana(s.classId), 0, 0, 140, 184, 0.5f, 0.11f); if (p == null) continue; p.enabled = false; paw[s.player] = p; }
            // le nom de la chose sous la souris, par-dessus la patte
            Image tagB = FairBox(world, 0, 0, 196, 40, LiveNight, "Nom de la chose"); UiKit.InkOutline(tagB.gameObject, 3f); TextMeshProUGUI tag = LiveFit(FairTxt(tagB.transform, "", 6, 0, 184, 40, 24, UiKit.Cream), 12f, true); tagB.gameObject.SetActive(false);
            // la lumière vacille : tout est noir, sauf les yeux de ceux qui sont assis
            Image night = FairBox(world, -40, -40, StageW + 80, StageH + 80, new Color(0.03f, 0.015f, 0.03f, 0f), "Noir");
            var eye = new Image[Chairs * 2]; for (int i = 0; i < eye.Length; i++) { eye[i] = Img(world, "visee_point", "Œil dans le noir"); Place(eye[i].rectTransform, ChambreChairs[i / 2].x + (i % 2 == 0 ? -15f : 15f), ChambreChairs[i / 2].y - 250f, 20, 14); eye[i].enabled = false; }
            // le compteur, pendu à la tringle ; mon mot ; ce qu'on me dit ; ce qu'était le mot perdu
            Image sum = FairBox(top, 890, 78, 140, 50, UiKit.Hex(0xf1ead7), "Compte"); UiKit.InkOutline(sum.gameObject, 4f); TextMeshProUGUI count = LiveFit(FairTxt(sum.transform, "", 4, 0, 132, 50, 32, UiKit.Ink), 18f, true);
            ChambreCard card = ChambreCardMake(top); card.root.gameObject.SetActive(false);
            Image hearB = FairBox(top, 690, 822, 540, 66, LiveNight, "On me parle"); UiKit.InkOutline(hearB.gameObject, 3f); TextMeshProUGUI hear = LiveFit(FairTxt(hearB.transform, "", 10, 3, 520, 44, 28, UiKit.Ochre), 15f, true);
            Image hearT = FairBox(hearB.transform, 20, 49, 500, 10, UiKit.Hex(0x4a4252), "Temps"), hearF = FairBox(hearB.transform, 20, 49, 500, 10, UiKit.Ochre, "Reste"); hearF.rectTransform.pivot = new Vector2(0f, 0.5f); LivePut(hearF, 20f, 54f);
            Image wasB = FairBox(top, 690, 900, 540, 70, LiveNight, "Le mot perdu"); UiKit.InkOutline(wasB.gameObject, 3f);
            TextMeshProUGUI was = LiveFit(FairTxt(wasB.transform, "", 10, 2, 520, 38, 28, hot), 15f, true), whose = LiveFit(FairTxt(wasB.transform, "", 10, 37, 520, 30, 21, UiKit.Cream, false), 12f, true);
            Image helpB = FairBox(top, 690, 902, 540, 44, new Color(0.05f, 0.04f, 0.07f, 0.92f), "Aide"); LiveFit(FairTxt(helpB.transform, "Clic droit sur la chose : lui dire ce mot.", 10, 0, 520, 44, 25, UiKit.Cream), 14f, true);
            foreach (Image b in new[] { hearB, wasB, helpB }) b.gameObject.SetActive(false);
            LiveTimer(top, 1790, 122);

            int[] shown = null; string word = ""; bool first = true; float open = 0f, dark = 0f, wordAt = -10f, wasAt = -10f, touchAt = -10f, overAt = -1f, crampAt = -10f; int touchBy = -1; bool touchOk = false; Vector2 touch = Vector2.zero;
            _mapAnim.Add((now, st) =>
            {
                if (_lv == null || count == null || sofa == null) return;
                F.ChambreV r = _lv.chambre; bool over = _lv.over, play = !over && _liveT >= 0f; if (r.slots.Count < Things) return;
                if (over && overAt < 0f) overAt = now;
                if (first) { first = false; shown = r.slots.ToArray(); open = r.done / (float)Mathf.Max(1, r.need); for (int i = 0; i < Chairs; i++) { satAt[i] = i < r.doubles.Count ? now - 10f : -1f; landed[i] = i < r.doubles.Count; } }
                // un mot vient d'être joué
                if (LiveNew(0, r.stamp))
                {
                    int at = r.stampTouch >= 0 ? r.slots.IndexOf(r.stampTouch) : -1; Vector2 q = at >= 0 ? ChambreStands[at] - new Vector2(0f, 70f) : new Vector2(960f, 660f);
                    if (at >= 0) { touchAt = now; touchBy = r.stampTo; touchOk = r.stampKind == 1; touch = q; }
                    if (r.stampKind == 1) { LivePop(q.x, q.y - 80f, "JUSTE !", UiKit.Ochre); Sfx.Play("mini_chambre_juste", 0.9f); Sfx.Play("mini_chambre_rideau", 0.9f, 1f, 0.1f); }
                    else
                    {
                        LivePop(q.x, q.y - 80f, r.stampKind == 2 ? "TROP TARD !" : "FAUX !", hot); Sfx.Play("mini_chambre_faux", 0.8f); Sfx.Play("mini_chambre_double", 1f, 1f, 0.1f);
                        wasAt = now; LiveText(was, "C'ÉTAIT " + F.LiveChambre.Words[Mathf.Clamp(r.stampWord, 0, Things - 1)] + "."); LiveText(whose, NameOf(r.stampFrom) + " l'entendait, et c'était pour " + MidName(NameOf(r.stampTo)) + ".");
                    }
                }
                // le rideau s'ouvre d'un pli par mot juste ; au dernier, en grand
                open = Mathf.MoveTowards(open, over && _lv.level == 2 ? 1f : 0.92f * r.done / Mathf.Max(1, r.need), Time.unscaledDeltaTime * (over ? 0.9f : 0.35f)); curtain(open * open * (3f - 2f * open));
                // les doubles : une cymbale à l'envers, puis il tombe dans son fauteuil. À la fin, il se retourne et s'en va, ou ils se lèvent
                float end = over ? Mathf.Clamp01((now - overAt - 0.7f) / 0.5f) : 0f, up = _lv.level != 2 && r.doubles.Count >= Chairs ? end : 0f, gone = _lv.level == 2 ? end : 0f;
                for (int i = 0; i < Chairs; i++)
                {
                    if (i >= r.doubles.Count) continue;
                    if (satAt[i] < 0f) satAt[i] = now + 0.86f;
                    if (twin[i] == null && seats.TryGetValue(r.doubles[i], out F.SeatV who)) twin[i] = ChambreDouble(sofa, who.classId, i);
                    if (twin[i] == null) continue;
                    float u = Mathf.Clamp01((now - satAt[i]) / 0.16f); twin[i].enabled = now >= satAt[i] && gone < 1f;
                    if (u > 0f && !landed[i]) { landed[i] = true; LiveShake(12f); }
                    LivePut(twin[i], ChambreChairs[i].x, ChambreChairs[i].y - 10f - 90f * (1f - u) * (1f - u) - 34f * up); twin[i].transform.localScale = new Vector3((1f + 0.12f * up) * (1f - gone), 1f + 0.12f * up, 1f);
                }
                // le noir : les choses n'y changent de place qu'une fois qu'on n'y voit plus rien
                if (LiveNew(1, r.dark ? 1 : 0)) Sfx.Play("mini_chambre_vacille", 0.9f);
                dark = Mathf.MoveTowards(dark, r.dark ? 1f : 0f, Time.unscaledDeltaTime * (r.dark ? 9f : 5f)); if (!r.dark || dark > 0.95f) shown = r.slots.ToArray();
                night.enabled = dark > 0f; night.color = new Color(0.03f, 0.015f, 0.03f, 0.95f * dark);
                for (int i = 0; i < eye.Length; i++) { eye[i].enabled = dark > 0f && i / 2 < r.doubles.Count && landed[i / 2]; eye[i].color = new Color(UiKit.Cream.r, UiKit.Cream.g, UiKit.Cream.b, dark); }
                // les choses, et celle qui est sous ma souris
                int hover = -1; if (play && !r.dark) for (int i = 0; i < Things; i++) { Vector2 q = ChambreStands[i]; if (Mathf.Abs(_fairMx - q.x) < 78f && _fairMy > q.y - 150f && _fairMy < q.y + 88f) hover = i; }
                float touched = now - touchAt;
                for (int i = 0; i < Things; i++)
                {
                    Image im = thing[shown[i]]; if (im == null) continue;
                    bool hit = touchOk && touched < 0.5f && shown[i] == r.stampTouch; LivePut(im, ChambreStands[i].x, ChambreStands[i].y - 0.5f);
                    im.transform.localScale = Vector3.one * (1f + (hit ? 0.12f * Mathf.Sin(touched / 0.5f * Mathf.PI) : i == hover ? 0.07f : 0f));
                }
                if (tagB.gameObject.activeSelf != hover >= 0) tagB.gameObject.SetActive(hover >= 0);
                if (hover >= 0) { LiveText(tag, F.LiveChambre.Words[r.slots[hover]]); LivePut(tagB, ChambreStands[hover].x, ChambreStands[hover].y + 44f); }
                float w0 = touched / 0.9f, away = Mathf.Clamp01((w0 - 0.7f) / 0.3f);
                if (ring != null) { ring.enabled = w0 < 1f; Color c = touchOk ? UiKit.Ochre : hot; c.a = 1f - away; ring.color = c; LivePut(ring, touch.x, touch.y); ring.transform.localScale = Vector3.one * (1f + 0.32f * w0); }
                foreach (KeyValuePair<int, Image> p in paw)
                {
                    bool on = p.Key == touchBy && touched < 0.9f; if (p.Value.enabled != on) p.Value.enabled = on; if (!on) continue;
                    LivePut(p.Value, touch.x, touch.y + 14f + 190f * (1f - Mathf.Clamp01(w0 / 0.12f)) + 120f * away); p.Value.color = new Color(1f, 1f, 1f, 1f - away);
                }
                // le compteur et mon mot : il arrive retourné, comme tout le reste ici
                LiveText(count, r.done + " / " + r.need); count.color = r.done >= r.need ? LiveRed : UiKit.Ink;
                string key = r.word >= 0 && !over ? r.word + "/" + r.to : "";
                if (key != word)
                {
                    word = key; if (card.root.gameObject.activeSelf != key.Length > 0) card.root.gameObject.SetActive(key.Length > 0);
                    if (key.Length > 0) { wordAt = now; ChambreCardSay(card, seats.TryGetValue(r.to, out F.SeatV to) ? to : null, r.word); Sfx.Play("mini_boite", 0.35f, 1.3f); Sfx.Play(ChambreVoice(r.word), 1f, 1f, 0.12f); }
                }
                if (key.Length > 0)
                {
                    float u = Mathf.Clamp01((now - wordAt) / 0.35f); card.root.localScale = new Vector3(Mathf.Lerp(-1f, 1f, u * u * (3f - 2f * u)), 1f, 1f);
                    card.fill.sizeDelta = new Vector2(382f * r.left, 8f); card.bar.color = r.left < 0.3f ? LiveRed : UiKit.Ochre;
                }
                // ce que je dois savoir : on me parle, ou ma main s'est endormie, ou rien
                bool numb = play && r.cramp > 0f; if (numb && now - crampAt > 1.6f) { crampAt = now; Sfx.Play("mini_chambre_crampe", 0.8f); }
                bool told = play && r.mine > 0f, still = play && !told && r.word < 0;
                if (hearB.gameObject.activeSelf != (told || numb || still)) hearB.gameObject.SetActive(told || numb || still);
                LiveText(hear, numb && !told ? "Personne ne te parlait : ta main s'endort." : told ? "On a un mot pour toi. Écoute !" : "La pièce se tait un instant."); hear.color = numb && !told ? hot : told ? UiKit.Ochre : quiet;
                hearT.enabled = hearF.enabled = told; if (told) { hearF.rectTransform.sizeDelta = new Vector2(500f * r.mine, 10f); hearF.color = r.mine < 0.3f ? hot : UiKit.Ochre; }
                bool lost = play && now - wasAt < 3.6f, help = play && !lost && r.word >= 0;
                if (wasB.gameObject.activeSelf != lost) wasB.gameObject.SetActive(lost); if (helpB.gameObject.activeSelf != help) helpB.gameObject.SetActive(help);
                if (hover < 0) return;
                if (_fairClick) { if (r.cramp <= 0f) _liveAct = r.slots[hover]; else Sfx.Play("toc", 0.4f); }
                else if (_liveRight && r.word >= 0) _liveAct = F.LiveChambre.Say + r.slots[hover];
            });
        }
    }
}
