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
    /// Les mini-jeux du lot 5 : Aux Frontières du Champ. Chaque écran ne montre que ce que l'hôte lui envoie : celui qui tient l'appareil ne reçoit
    /// jamais où sont les formes. Les mesures sont celles de Docs/maquette-vfx/minijeux5.js (les images) et minijeuxfilm5.js (l'aperçu en film).
    /// </summary>
    public sealed partial class CombatScreen
    {
        // ================================================================== AUX FRONTIÈRES DU CHAMP

        private static readonly string[] ChampPlaces = { "grange", "silo", "cabane", "meule", "vache_0", "puits", "epouvantails", "vache_1", "camion", "vache_2" };
        /// <summary>Chaque cachette : son milieu, son sol, la largeur et la hauteur de son image.</summary>
        private static readonly float[][] ChampAt =
        {
            new[] { 300f, 600, 460, 370 }, new[] { 650f, 556, 150, 330 }, new[] { 930f, 566, 150, 220 }, new[] { 1440f, 590, 300, 210 }, new[] { 250f, 912, 360, 250 },
            new[] { 742f, 748, 230, 260 }, new[] { 1205f, 742, 320, 300 }, new[] { 985f, 958, 360, 250 }, new[] { 1690f, 806, 410, 270 }, new[] { 1420f, 962, 370, 230 }
        };
        /// <summary>La forme derrière elle : ses pieds, son échelle, sa pente en degrés (vers la droite), et le chemin qu'elle fait pour sortir.</summary>
        private static readonly float[][] ChampPeek =
        {
            new[] { 80f, 600, 0.42f, -10, 70, 0 }, new[] { 566f, 556, 0.4f, -10, 60, 0 }, new[] { 1000f, 566, 0.4f, 10, -60, 0 }, new[] { 1440f, 500, 0.46f, 0, 0, 110 }, new[] { 212f, 824, 0.56f, 0, 0, 130 },
            new[] { 856f, 748, 0.5f, 10, -50, 0 }, new[] { 1205f, 662, 0.5f, 0, 0, 60 }, new[] { 1035f, 876, 0.58f, 0, 0, 130 }, new[] { 1835f, 752, 0.54f, 0, 0, 130 }, new[] { 1375f, 932, 0.58f, 0, 0, 130 }
        };
        /// <summary>Où la souris la touche (gauche, haut, droite, bas) : la cachette, et ce qui en dépasse.</summary>
        private static readonly float[][] ChampZone =
        {
            new[] { 15f, 240, 525, 600 }, new[] { 515f, 230, 722, 560 }, new[] { 862f, 362, 1070, 570 }, new[] { 1300f, 310, 1585, 595 }, new[] { 75f, 600, 430, 915 },
            new[] { 632f, 492, 925, 750 }, new[] { 1050f, 445, 1360, 745 }, new[] { 808f, 645, 1165, 960 }, new[] { 1488f, 535, 1915, 808 }, new[] { 1238f, 700, 1600, 965 }
        };
        private static readonly int[] ChampOrder = { 1, 2, 3, 0, 6, 5, 8, 4, 7, 9 };   // du fond vers nous
        private static readonly string[] ChampShown = { "RIEN !", "LA VOILÀ !", "UN CERF !", "UN OURS !", "UN LAPIN !", "UNE VACHE !" };

        /// <summary>La cachette sous la souris (-1 : aucune). Deux zones se chevauchent : la plus proche gagne.</summary>
        private static int ChampUnder(float mx, float my)
        {
            int best = -1; float least = 1f;
            for (int i = 0; i < ChampZone.Length; i++)
            {
                float[] z = ChampZone[i]; float dx = (mx - (z[0] + z[2]) * 0.5f) / ((z[2] - z[0]) * 0.5f), dy = (my - (z[1] + z[3]) * 0.5f) / ((z[3] - z[1]) * 0.5f);
                if (Mathf.Abs(dx) > 1f || Mathf.Abs(dy) > 1f) continue;
                float d = (dx * dx + dy * dy) * 0.5f; if (d < least) { least = d; best = i; }
            }
            return best;
        }

        /// <summary>Tests : où cliquer pour toucher cette cachette.</summary>
        public static Vector2 DebugChampSpot(int i) => new Vector2((ChampZone[i][0] + ChampZone[i][2]) * 0.5f, (ChampZone[i][1] + ChampZone[i][3]) * 0.5f);

        /// <summary>Le milieu de ce qu'on photographie : entre la cachette et la tête qui dépasse.</summary>
        private static Vector2 ChampAim(int i) => new Vector2(ChampPeek[i][0] * 0.45f + ChampAt[i][0] * 0.55f, (ChampPeek[i][1] - 330f * ChampPeek[i][2]) * 0.5f + (ChampAt[i][1] - ChampAt[i][3] * 0.5f) * 0.5f);

        /// <summary>Ce qu'il y a sur une photo : à une vache où personne ne se cachait, on a une très belle photo de vache.</summary>
        private static int ChampSubject(F.PhotoV p) => p.kind == 0 && (p.place == 4 || p.place == 7 || p.place == 9) ? 5 : p.kind;

        /// <summary>Une cachette et la forme qui peut en dépasser. up : de 0 (cachée) à 1 (sortie).</summary>
        private sealed class ChampNook { public Image shape, spot; public int kind = 1; public float up; }

        private ChampNook[] ChampNooks(RectTransform world)
        {
            var o = new ChampNook[ChampPlaces.Length];
            foreach (int i in ChampOrder)
            {
                float[] q = ChampAt[i], p = ChampPeek[i]; float w = 300f * p[2], h = 420f * p[2];
                o[i] = new ChampNook { shape = ToyPiece(world, "mini_champ_forme_1", p[0] - w * 0.5f, p[1] - h, w, h, 0.5f, 1f), spot = ToyPiece(world, "mini_champ_" + ChampPlaces[i], q[0] - q[2] * 0.5f, q[1] - q[3], q[2], q[3], 0.5f, 1f) };
                if (o[i].shape != null) o[i].shape.enabled = false;
            }
            return o;
        }

        private void ChampPose(ChampNook n, int i, float now)
        {
            if (n.shape == null) return;
            bool on = n.up > 0f; if (n.shape.enabled != on) n.shape.enabled = on; if (!on) return;
            float[] p = ChampPeek[i]; float e = n.up * n.up * (3f - 2f * n.up), q = 1f - e;
            LivePut(n.shape, p[0] + p[4] * q, p[1] + p[5] * q + 2f * Mathf.Sin(now * 2.3f + i)); n.shape.color = new Color(1f, 1f, 1f, Mathf.Clamp01(e * 2.6f));
            n.shape.transform.localRotation = Quaternion.Euler(0f, 0f, -(p[3] * e + 1.2f * Mathf.Sin(now * 1.7f + i * 2f)));
        }

        /// <summary>À la consigne : trois formes dépassent déjà. Une seule n'a ni cornes ni oreilles.</summary>
        private void ChampTeaser(RectTransform world)
        {
            ChampNook[] n = ChampNooks(world); int[] kinds = { 0, 0, 4, 0, 1, 2, 0, 0, 0, 0 };
            for (int i = 0; i < n.Length; i++) if (kinds[i] > 0 && n[i].shape != null) { n[i].up = 1f; Sprite s = FSp("mini_champ_forme_" + kinds[i]); if (s != null) n[i].shape.sprite = s; }
            _mapAnim.Add((now, st) => { if (world == null) return; for (int i = 0; i < n.Length; i++) ChampPose(n[i], i, now); });
        }

        private void ChampBuild(RectTransform world, RectTransform top, F.FlowView f)
        {
            Color hot = UiKit.Hex(0xf0624a), blue = UiKit.Hex(0x2b4f8f); const int Film = F.LiveChamp.Film;
            Dictionary<int, string> names = f.seats.ToDictionary(s => s.player, s => s.name); int mine = _v != null ? _v.playerId : 0;
            Sprite[] shapes = Enumerable.Range(0, 5).Select(k => k == 0 ? null : FSp("mini_champ_forme_" + k)).ToArray(), pictures = Enumerable.Range(0, 6).Select(k => FSp("mini_champ_photo_" + k)).ToArray();
            ChampNook[] nook = ChampNooks(world);
            Image prints = ToyPiece(world, "mini_champ_traces", 0, 0, 300, 141); if (prints != null) prints.enabled = false;
            // la fin : la lumière descend dans le cercle, et elle s'en va avec
            Image beam = ToyPiece(world, "mini_champ_rayon", 496, -20, 300, 930), gone = ToyPiece(world, "mini_champ_forme_1", 553, 608, 186, 260, 0.5f, 1f); if (beam != null) beam.enabled = false; if (gone != null) gone.enabled = false;
            // l'éclair d'un appareil : une boule de lumière à la cachette, jamais tout l'écran
            Image flash = ToyPiece(world, "mini_lueur", 0, 0, 512, 512); if (flash != null) flash.enabled = false;
            // la ficelle, ses quatorze pinces : une pince vide, une photo qui reste
            for (int i = 0; i < 24; i++)
            {
                float a = i / 24f, b = (i + 1) / 24f, x0 = Mathf.Lerp(286f, 1694f, a), x1 = Mathf.Lerp(286f, 1694f, b), y0 = 86f + 52f * a * (1f - a), y1 = 86f + 52f * b * (1f - b);
                foreach ((float w, Color c) in new[] { (9f, UiKit.Ink), (4.5f, LiveRed) }) { Image s = FairBox(top, 0, 0, Vector2.Distance(new Vector2(x0, y0), new Vector2(x1, y1)) + 3f, w, c, "Ficelle"); LivePut(s, (x0 + x1) * 0.5f, (y0 + y1) * 0.5f); s.transform.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Atan2(y1 - y0, x1 - x0) * Mathf.Rad2Deg); if (w > 5f) s.transform.SetSiblingIndex(0); }
            }
            Vector2 SlotAt(int i) => new Vector2(344f + 98f * i, 90f + 10f * Mathf.Sin((i + 0.5f) / Film * Mathf.PI));
            float[] lean = { -3f, 2f, -1.5f, 3f, -2.5f, 1.5f, 2.5f };
            var photo = new Image[Film]; var by = new TextMeshProUGUI[Film];
            for (int i = 0; i < Film; i++)
            {
                Vector2 q = SlotAt(i); photo[i] = ToyPiece(top, "mini_champ_photo_0", q.x - 44f, q.y, 88, 100, 0.5f, 0f);
                if (photo[i] != null) { by[i] = LiveFit(FairTxt(photo[i].transform, "", 6, 72, 76, 24, 15, UiKit.Ink), 8f, true); photo[i].transform.localRotation = Quaternion.Euler(0f, 0f, -lean[i % 7]); photo[i].gameObject.SetActive(false); }
                ToyPiece(top, "mini_champ_pince", q.x - 13f, q.y - 22f, 26, 43);
            }
            // ce que j'ai pour moi : l'œil, ou l'appareil ; dessous, le compte
            Image pad = FairBox(top, 22, 80, 244, 124, UiKit.Hex(0xf1ead7), "Mon rôle"); UiKit.InkOutline(pad.gameObject, 4f);
            Image eye = ToyPiece(pad.transform, "mini_champ_temoin", 10, 4, 110, 88), cam = ToyPiece(pad.transform, "mini_champ_appareil", 10, 4, 110, 88);
            TextMeshProUGUI role = LiveFit(FairTxt(pad.transform, "", 122, 6, 118, 78, 27, blue), 12f), todo = LiveFit(FairTxt(pad.transform, "", 6, 90, 232, 30, 21, UiKit.Ink, false), 12f, true);
            Image sumB = FairBox(top, 22, 214, 244, 40, LiveNight, "Compte"); UiKit.InkOutline(sumB.gameObject, 3f); TextMeshProUGUI sum = LiveFit(FairTxt(sumB.transform, "", 4, 0, 236, 40, 22, UiKit.Cream), 11f, true);
            // le nom de la cachette sous la souris
            Image tagB = FairBox(top, 0, 0, 270, 36, LiveNight, "Nom de la cachette"); UiKit.InkOutline(tagB.gameObject, 3f); TextMeshProUGUI tag = LiveFit(FairTxt(tagB.transform, "", 6, 0, 258, 36, 22, UiKit.Cream), 11f, true); tagB.gameObject.SetActive(false);
            // le viseur, et le flash qui se recharge
            RectTransform finder = UiKit.Rect("Viseur", top); PlaceTL(finder, 0, 0, 320, 240); Image frame = ToyPiece(finder, "mini_champ_viseur", 0, 0, 320, 240);
            Image loadB = FairBox(finder, 78, 202, 164, 18, UiKit.Ink, "Flash"), load = FairBox(finder, 82, 206, 156, 10, UiKit.Ochre, "Charge"); load.rectTransform.pivot = new Vector2(0f, 0.5f); LivePut(load, 82f, 211f); finder.gameObject.SetActive(false);
            // sur chaque carte du bas : un œil ou un appareil
            float cell = StageW / Mathf.Max(1, f.seats.Count); List<int> order = f.seats.Select(s => s.player).OrderBy(p => p).ToList();
            var badge = new List<(int seat, Image see, Image shoot)>(); RectTransform badges = UiKit.Rect("Insignes", _phase); PlaceTL(badges, 0, 0, StageW, StageH);
            for (int i = 0; i < order.Count; i++) badge.Add((order[i], ToyPiece(badges, "mini_champ_temoin", i * cell + 34f, 1036, 50, 40), ToyPiece(badges, "mini_champ_appareil", i * cell + 34f, 1036, 50, 40)));
            LiveTimer(top, 1790, 122);
            // on échange : un carton au milieu, le temps que chacun comprenne ce qu'il a dans les mains
            Image swapB = FairBox(top, 560, 420, 800, 210, UiKit.Hex(0xf1ead7), "On échange"); UiKit.InkOutline(swapB.gameObject, 6f);
            Image swapE = ToyPiece(swapB.transform, "mini_champ_temoin", 30, 28, 190, 152), swapC = ToyPiece(swapB.transform, "mini_champ_appareil", 30, 28, 190, 152);
            TextMeshProUGUI swapT = FairTxt(swapB.transform, "ON ÉCHANGE !", 240, 16, 540, 100, 66, LiveRed), swapS = LiveFit(FairTxt(swapB.transform, "", 240, 116, 540, 70, 27, UiKit.Ink, false), 15f); Gothic(swapT, "ON ÉCHANGE !"); LiveFit(swapT, 30f, true); swapB.gameObject.SetActive(false);

            bool first = true, wasShoot = false; float roleAt = -10f, photoAt = -10f, rustleAt = -10f, chargeAt = -1f, overAt = -1f;
            _mapAnim.Add((now, st) =>
            {
                if (_lv == null || pad == null) { if (badges != null) badges.gameObject.SetActive(false); return; }
                F.ChampV a = _lv.champ; bool over = _lv.over, play = !over && _liveT >= 0f, shoot = mine >= 0 && mine < a.roles.Length && a.roles[mine] == '1';
                if (over && overAt < 0f) overAt = now;
                if (first) { first = false; wasShoot = shoot; badges.SetAsLastSibling(); }   // les insignes passent devant la bande de la table, posée après eux
                if (shoot != wasShoot) { wasShoot = shoot; roleAt = now; Sfx.Play("mini_champ_echange", 0.9f); }
                // une photo vient d'être prise
                if (LiveNew(0, a.stamp) && a.photos.Count > 0)
                {
                    F.PhotoV p = a.photos[a.photos.Count - 1]; int k = ChampSubject(p); Vector2 q = ChampAim(p.place); photoAt = now;
                    LivePop(q.x, Mathf.Max(330f, q.y - 150f), ChampShown[k], p.kind == F.LiveChamp.She ? UiKit.Ochre : hot); LiveShake(4f);
                    Sfx.Play("mini_photo", 0.8f); Sfx.Play("mini_champ_polaroid", 0.6f, 1f, 0.12f);
                    if (k == 5) Sfx.Play("mini_champ_meuh", 0.8f, 1f, 0.2f); else if (p.kind == F.LiveChamp.She) Sfx.Play("mini_chambre_juste", 0.7f, 1f, 0.2f);
                    if (p.seat == mine) chargeAt = now + F.LiveChamp.Recharge;
                }
                if (chargeAt > 0f && now >= chargeAt) { chargeAt = -1f; if (shoot && play) Sfx.Play("mini_champ_prete", 0.6f); }
                // les formes : elles sortent, se balancent, et rentrent plus vite qu'elles ne sont sorties
                bool rustle = false;
                for (int i = 0; i < nook.Length; i++)
                {
                    F.ShapeV s = null; foreach (F.ShapeV k in a.shapes) if (k.place == i) s = k;
                    if (s != null) { if (nook[i].up <= 0f) rustle = true; if (nook[i].kind != s.kind) { nook[i].kind = s.kind; if (nook[i].shape != null && shapes[Mathf.Clamp(s.kind, 1, 4)] != null) nook[i].shape.sprite = shapes[Mathf.Clamp(s.kind, 1, 4)]; } }
                    nook[i].up = Mathf.MoveTowards(nook[i].up, s != null ? 1f : 0f, Time.unscaledDeltaTime * (s != null ? 4.5f : 7f)); ChampPose(nook[i], i, now);
                }
                if (rustle && now - rustleAt > 0.7f) { rustleAt = now; Sfx.Play("mini_champ_froisse", 0.5f); }
                // ses traces, pour tout le monde, quand elle est partie
                if (prints != null) { bool on = a.prints >= 0 && a.prints < ChampAt.Length; prints.enabled = on; if (on) { LivePut(prints, ChampAt[a.prints][0], ChampAt[a.prints][1] - 3f); prints.color = new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Min(a.printsU * 9f, (1f - a.printsU) * 3.4f))); } }
                // l'éclair, puis la photo : elle se montre à la cachette et monte à sa pince
                float since = now - photoAt, z = 1f - since / 0.32f; int last = a.photos.Count - 1;
                if (flash != null) { flash.enabled = z > 0f && last >= 0; if (flash.enabled) { Vector2 q = ChampAim(a.photos[last].place); LivePut(flash, q.x, q.y); flash.transform.localScale = Vector3.one * (0.98f + 1.17f * (1f - z)); flash.color = new Color(1f, 0.985f, 0.9f, z); } }
                for (int i = 0; i < Film; i++)
                {
                    if (photo[i] == null) continue; bool on = i <= last; if (photo[i].gameObject.activeSelf != on) { photo[i].gameObject.SetActive(on); if (on) { int k = ChampSubject(a.photos[i]); if (pictures[k] != null) photo[i].sprite = pictures[k]; LiveText(by[i], names.TryGetValue(a.photos[i].seat, out string n) ? n : ""); } }
                    if (!on) continue;
                    Vector2 d = SlotAt(i); float m = 1f, s = 1f;
                    if (i == last && since < 1.1f) { Vector2 q = ChampAim(a.photos[i].place); m = Mathf.Clamp01((since - 0.65f) / 0.45f); m = m * m * (3f - 2f * m); s = Mathf.Lerp(0.7f + 1.3f * Mathf.Clamp01(since / 0.14f), 1f, m); d = Vector2.Lerp(new Vector2(q.x, q.y - 60f), d, m); if (m < 1f) photo[i].transform.SetAsLastSibling(); }
                    LivePut(photo[i], d.x, d.y); photo[i].transform.localScale = Vector3.one * s; photo[i].transform.localRotation = Quaternion.Euler(0f, 0f, -lean[i % 7] * (1f + 1.5f * (1f - m)));
                }
                // mon rôle
                Color rc = shoot ? LiveRed : blue; if (eye != null) eye.enabled = !shoot; if (cam != null) cam.enabled = shoot; float jump = Mathf.Clamp01((now - roleAt) / 0.4f), grow = 1f + 0.35f * Mathf.Sin(jump * Mathf.PI); if (eye != null) eye.transform.localScale = Vector3.one * grow; if (cam != null) cam.transform.localScale = Vector3.one * grow;
                LiveText(role, shoot ? "TU AS L'APPAREIL" : "TU LA VOIS"); role.color = rc; LiveText(todo, shoot ? "Écoute, puis clique." : "Clique pour la crier.");
                LiveText(sum, "BONNES PHOTOS : " + a.good + " / " + a.need); sum.color = a.good >= a.need ? UiKit.Ochre : UiKit.Cream;
                if (badges.gameObject.activeSelf != play) badges.gameObject.SetActive(play);
                foreach ((int seat, Image see, Image cams) in badge) { bool sh = seat < a.roles.Length && a.roles[seat] == '1'; if (see != null) see.enabled = !sh; if (cams != null) cams.enabled = sh; }
                // la souris : le nom de la cachette ; avec l'appareil, le viseur
                int under = play && a.swap < 0.6f ? ChampUnder(_fairMx, _fairMy) : -1;
                for (int i = 0; i < nook.Length; i++) if (nook[i].spot != null) nook[i].spot.transform.localScale = Vector3.one * (i == under ? 1.035f : 1f);
                if (tagB.gameObject.activeSelf != under >= 0) tagB.gameObject.SetActive(under >= 0);
                if (under >= 0) { LiveText(tag, F.LiveChamp.Spots[under]); LivePut(tagB, Mathf.Clamp(ChampAt[under][0], 150f, 1770f), Mathf.Min(952f, ChampAt[under][1] + 24f)); }
                bool aim = play && shoot && a.film > 0; if (finder.gameObject.activeSelf != aim) finder.gameObject.SetActive(aim);
                if (aim)
                {
                    LivePut(finder, _fairMx, _fairMy); if (frame != null) frame.transform.localScale = Vector3.one * (1f + 0.12f * a.flash);
                    bool busy = a.flash > 0f; loadB.enabled = load.enabled = busy; if (busy) load.rectTransform.sizeDelta = new Vector2(156f * (1f - a.flash), 10f);
                }
                // on échange
                bool swap = a.swap > 0f && !over; if (swapB.gameObject.activeSelf != swap) swapB.gameObject.SetActive(swap);
                if (swap)
                {
                    float e = 1f - a.swap, inn = Mathf.Clamp01(e / 0.1f), off = Mathf.Clamp01((e - 0.86f) / 0.14f); LivePut(swapB, 960f, 525f - 78f * (1f - inn * inn * (3f - 2f * inn)) - 78f * off * off * (3f - 2f * off));
                    swapB.transform.localScale = Vector3.one * Mathf.Min(1f, 0.8f + 2f * Mathf.Min(e, 1f - e)); if (swapE != null) swapE.enabled = !shoot; if (swapC != null) swapC.enabled = shoot;
                    LiveText(swapS, shoot ? "À toi l'appareil. Tu ne vois plus rien." : "Maintenant, tu la vois. Crie où elle est !");
                }
                // gagné : elle salue tout le monde, et la lumière l'emporte
                float w = over && _lv.level == 2 ? now - overAt - 0.15f : -1f; if (beam != null) { beam.enabled = w > 0f; beam.color = new Color(1f, 1f, 1f, Mathf.Clamp01(w / 0.25f)); }
                if (gone != null) { gone.enabled = w > 0f; float m = Mathf.Clamp01((w - 0.9f) / 1.3f); LivePut(gone, 646f, 868f - 980f * m * m); gone.transform.localScale = Vector3.one * (1f - 0.55f * m); gone.transform.localRotation = Quaternion.Euler(0f, 0f, -5f * Mathf.Sin(now * 9f)); }

                if (!_fairClick || under < 0) return;
                if (shoot && a.flash > 0f) Sfx.Play("toc", 0.4f); else _liveAct = under;
            });
        }
    }
}
