using System;
using System.Collections.Generic;
using Deck.Authority;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;
using FK = Deck.Rules.Flow.IntentKind;

namespace Deck.UI
{
    /// <summary>
    /// La Fête foraine du Diable (demandes de Loïc du 19 décembre : cinq mini-jeux à la première personne, tenue par le Diable, « quand on est le chien,
    /// on voit les pattes du chien »). Règles : Rules/Flow/ArcanaGame.Fair.cs (une case de l'étage 2, on paie en dents).
    /// Ici : l'allée (les cinq stands à cliquer, la Bouche où la Taupe échange les dents, l'ardoise des scores de toute la table, la sortie).
    /// Les cinq jeux : CombatScreen.FairGames.cs. L'écran joue, compte un score de 0 à 100 et l'envoie (FairScore) ; l'hôte donne la médaille.
    /// Images : Docs/maquette-vfx/foirekit.js (aperçus : foireshot.js). Bruits : Audio/outils/bruitages_foire.py. Test au clic : lot FO.
    /// </summary>
    public sealed partial class CombatScreen
    {
        // les places peintes dans le décor foire_allee (foire.js, ALLEE) : tir, queue, tape, train, glaces
        private static readonly float[][] FairStandRect =
        {
            new[] { 70f, 416f, 390f, 800f }, new[] { 430f, 340f, 750f, 750f }, new[] { 1170f, 340f, 1490f, 750f }, new[] { 760f, 150f, 1160f, 720f }, new[] { 1530f, 416f, 1850f, 800f }
        };
        private static readonly float[] FairBouche = { 60f, 746f, 400f, 1060f }, FairSlate = { 1330f, 836f, 1880f, 1064f }, FairExit = { 1090f, 900f, 1290f, 964f };
        private static readonly string[] FairMedalName = { "RATÉ", "BRONZE", "ARGENT", "OR" };

        private int _fairPick = -1;           // le panneau ouvert dans l'allée : 0 à 4 un stand, 5 la Bouche, -1 rien
        private int _fairResultSeen = -1, _fairPrizeSeen = -1;
        private float _fairResultAt = -100f;
        private bool _fairJackSeen, _fairHello;
        private RectTransform _fairStrip;

        /// <summary>Tests : le panneau ouvert, le centre d'un stand, de la Bouche et de la sortie, le jeu en cours.</summary>
        public int DebugFairPick => _fairPick;
        public int DebugFairGame => _fairGame;
        public Vector2 DebugFairStand(int i) => new Vector2((FairStandRect[i][0] + FairStandRect[i][2]) * 0.5f, (FairStandRect[i][1] + FairStandRect[i][3]) * 0.5f);
        public Vector2 DebugFairBouche => new Vector2(230f, 900f);
        public Vector2 DebugFairExit => new Vector2(1190f, 932f);
        public Vector2 DebugFairPlay => new Vector2(960f, 700f);
        public Vector2 DebugFairLot(int i) => new Vector2(960f, 420f + i * 86f);

        private static string FairSignature(F.FlowView f)
        {
            F.FairV a = f.fair;
            var sb = new System.Text.StringBuilder("foire");
            sb.Append(a.playing).Append('|').Append(a.serial).Append('|').Append(a.resultSerial).Append('|').Append(a.teeth).Append('|').Append(a.prizeSerial).Append('|')
              .Append(a.retriesLeft).Append(a.jackpot).Append(a.ready).Append(a.tableTeeth).Append('|');
            foreach (F.FairRowV r in a.rows) sb.Append(r.player).Append(':').Append(string.Join("", r.medals)).Append(r.playing).Append(r.teeth).Append(r.ready).Append(',');
            foreach (F.FairLotV l in a.lots) sb.Append(l.can ? '1' : '0');
            return sb.ToString();
        }

        /// <summary>Le héros de celui qui regarde (rat, crapaud, hibou, serpent, poisson, chien) : ses pattes, sa coiffe, son reflet.</summary>
        private string FairHero()
        {
            F.SeatV me = Flow?.seats.FirstOrDefault(s => _v != null && s.player == _v.playerId);
            string c = me != null ? me.classId : "";
            switch (c) { case "bouffon": return "rat"; case "guerrier": return "crapaud"; case "pretre": return "hibou"; case "mage": return "serpent"; case "poisson": return "poisson"; case "chien": return "chien"; default: return "rat"; }
        }

        private Image FairBox(Transform parent, float x, float y, float w, float h, Color c, string name = "Fond")
        {
            RectTransform rt = UiKit.Rect(name, parent);
            var im = rt.gameObject.AddComponent<Image>();
            im.color = c; im.raycastTarget = false;
            PlaceTL(rt, x, y, w, h);
            return im;
        }

        private TextMeshProUGUI FairTxt(Transform parent, string s, float x, float y, float w, float h, float size, Color c, bool bold = true, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            TextMeshProUGUI t = Txt(parent, s, size, c, bold, align, bold ? size * 0.06f : 0f);
            t.textWrappingMode = TextWrappingModes.Normal;
            PlaceTL(t.rectTransform, x, y, w, h);
            return t;
        }

        private void FairLeave()
        {
            _fairPick = -1; _fairGame = -1; _fairSerialSeen = -1; _fairResultSeen = -1; _fairPrizeSeen = -1; _fairJackSeen = false; _fairHello = false; _fairSent = false;
        }

        private void DrawFair(PlayerView v, F.FlowView f)
        {
            F.FairV a = f.fair;
            if (a.playing >= 0) { _fairPick = -1; DrawFairGame(v, f); return; }
            _fairGame = -1;
            if (!SceneBack(_phase, "foire_allee")) PaperVeil(_phase, 0.93f, 66f);
            if (!_fairHello) { _fairHello = true; Sfx.Play("foire_entree", 0.8f); }
            Color cream = UiKit.Cream, ink = UiKit.Ink;

            // ---- ce que dit le Diable, en haut : une phrase, pas plus
            string say = a.ready ? "Tu attends les autres à la sortie." : a.jackpot ? "Le Gros Lot est tombé. Tu me dois une faveur."
                : a.medals.All(m => m < 0) ? "Cinq stands. Un essai offert à chacun. Ici, on paie en dents." : a.teeth > 0 ? "Tes dents s'échangent à la Bouche." : "Rejoue, ou sors. La nuit est courte.";
            FairBox(_phase, 460, 22, 1000, 56, new Color(0.05f, 0.03f, 0.06f, 0.82f), "Bande du Diable");
            FairTxt(_phase, say, 470, 30, 980, 40, 24, cream, false);

            // ---- mes dents
            ToyPiece(_phase, "foire_dent", 40, 24, 64, 80);
            FairTxt(_phase, "× " + a.teeth, 110, 36, 160, 56, 42, cream, true, TextAlignmentOptions.MidlineLeft);

            // ---- les cinq stands : un clic ouvre leur fiche ; ma médaille pend à l'enseigne
            for (int i = 0; i < FairStandRect.Length && i < a.names.Length; i++)
            {
                float[] r = FairStandRect[i]; int stand = i;
                Image hit = FairBox(_phase, r[0], r[1], r[2] - r[0], r[3] - r[1], new Color(1f, 1f, 1f, 0f), "Stand " + a.names[i]);
                if (!a.ready) MakeClickable(hit, () => { _fairPick = _fairPick == stand ? -1 : stand; Redraw(); });
                int m = i < a.medals.Length ? a.medals[i] : -1;
                if (m >= 0)
                {
                    Image med = ToyPiece(_phase, "foire_medaille_" + m, r[2] - 86, r[1] - 20, 88, 104, 0.5f, 0f);
                    if (med != null) { RectTransform mrt = med.rectTransform; float ph = i * 1.3f; _mapAnim.Add((now, st) => { if (mrt != null) mrt.localEulerAngles = new Vector3(0, 0, 7f * Mathf.Sin(st * 1.6f + ph)); }); }
                }
                else
                {
                    TextMeshProUGUI tag = FairTxt(_phase, "ESSAI OFFERT", r[0], r[3] + 8, r[2] - r[0], 30, 18, UiKit.Ochre);
                    tag.raycastTarget = false;
                }
            }

            // ---- la Bouche : les lots
            Image bouche = FairBox(_phase, FairBouche[0], FairBouche[1], FairBouche[2] - FairBouche[0], FairBouche[3] - FairBouche[1], new Color(1f, 1f, 1f, 0f), "La Bouche");
            if (!a.ready) MakeClickable(bouche, () => { _fairPick = _fairPick == 5 ? -1 : 5; Redraw(); });

            // ---- l'ardoise : toute la table, à la craie. Qui rate tout se voit.
            float sx = FairSlate[0], sy = FairSlate[1], sw = FairSlate[2] - FairSlate[0];
            string head = a.jackpot ? "GROS LOT TOMBÉ" : "GROS LOT : " + a.tableTeeth + " / " + a.jackpotAt + " DENTS";
            FairTxt(_phase, head, sx, sy + 8, sw, 34, 22, a.jackpot ? UiKit.Ochre : cream);
            for (int k = 0; k < a.rows.Count && k < 4; k++)
            {
                F.FairRowV row = a.rows[k]; float y = sy + 52 + k * 42;
                FairTxt(_phase, SeatName(row.player), sx + 20, y, 190, 34, 21, cream, false, TextAlignmentOptions.MidlineLeft);
                for (int s = 0; s < row.medals.Length && s < 5; s++)
                {
                    if (row.medals[s] < 0) { FairBox(_phase, sx + 236 + s * 50, y + 14, 8, 8, new Color(1f, 1f, 1f, 0.25f), "Pas joué"); continue; }
                    ToyPiece(_phase, "foire_medaille_" + row.medals[s], sx + 220 + s * 50, y - 2, 36, 43);
                }
                FairTxt(_phase, row.playing >= 0 ? "joue…" : row.ready ? "sorti" : row.teeth + (row.teeth > 1 ? " dents" : " dent"), sx + sw - 150, y, 130, 34, 19, row.playing >= 0 ? UiKit.Ochre : cream, false, TextAlignmentOptions.MidlineRight);
            }

            // ---- la sortie
            if (!a.ready)
            {
                Image exit = FairBox(_phase, FairExit[0], FairExit[1], FairExit[2] - FairExit[0], FairExit[3] - FairExit[1], new Color(1f, 1f, 1f, 0f), "Sortie");
                MakeClickable(exit, () => { _fairPick = -1; PlayFlow(FK.FairReady); });
                if (a.teeth > 0) FairTxt(_phase, "tes dents restantes sont rachetées", 1010, 1040, 380, 28, 15, cream, false);
            }

            if (_fairPick >= 0 && _fairPick < 5) FairStandPanel(a, _fairPick);
            else if (_fairPick == 5) FairLotsPanel(a);

            // ---- les nouvelles : mon essai fini, un lot pris, le Gros Lot
            if (a.resultSerial != _fairResultSeen)
            {
                bool first = _fairResultSeen < 0;
                _fairResultSeen = a.resultSerial;
                if (!first || a.resultSerial > 0) { _fairResultAt = Now; Sfx.Play(a.lastMedal >= 3 ? "foire_or" : a.lastMedal >= 1 ? "foire_medaille" : "foire_rate", 0.9f); }
            }
            if (a.lastStand >= 0 && Now - _fairResultAt < 4.5f && _fairPick < 0) FairResultBanner(a);
            if (a.prizeSerial != _fairPrizeSeen)
            {
                bool first = _fairPrizeSeen < 0; _fairPrizeSeen = a.prizeSerial;
                if (!first && !string.IsNullOrEmpty(a.prizeText)) { Sfx.Play("foire_dent", 0.9f); BottomStrip(a.prizeText, 5f, null, ref _fairStrip); }
            }
            if (a.jackpot && !_fairJackSeen)
            {
                _fairJackSeen = true; Sfx.Play("foire_gros_lot", 1f);
                BottomStrip("GROS LOT ! Une carte Légendaire pour chacun" + (string.IsNullOrEmpty(a.jackpotCard) ? "." : " : " + a.jackpotCard + "."), 7f, null, ref _fairStrip);
            }
        }

        /// <summary>La fiche d'un stand : son nom, ce qu'il demande, les trois seuils, mon record, JOUER.</summary>
        private void FairStandPanel(F.FairV a, int i)
        {
            Color cream = UiKit.Cream;
            Image shade = FairBox(_phase, 0, 0, StageW, StageH, new Color(0f, 0f, 0f, 0.55f), "Ombre");
            MakeClickable(shade, () => { _fairPick = -1; Redraw(); });
            Image panel = FairBox(_phase, 560, 250, 800, 540, new Color(0.07f, 0.04f, 0.08f, 0.96f), "Fiche du stand");
            panel.raycastTarget = true;
            FairBox(_phase, 560, 250, 800, 8, UiKit.Red); FairBox(_phase, 560, 782, 800, 8, UiKit.Red);
            FairTxt(_phase, Caps(a.names[i]), 580, 276, 760, 60, 44, cream);
            FairTxt(_phase, i < a.skills.Length ? Caps(a.skills[i]) : "", 580, 340, 760, 32, 20, UiKit.Ochre);
            FairTxt(_phase, i < a.rules.Length ? a.rules[i] : "", 620, 384, 680, 96, 25, cream, false);
            // les trois seuils, en médailles
            int[] th = { a.bronze, a.silver, a.gold };
            for (int m = 1; m <= 3; m++)
            {
                float x = 740 + (m - 1) * 170;
                ToyPiece(_phase, "foire_medaille_" + m, x, 492, 66, 78);
                FairTxt(_phase, th[m - 1] + " pts\n" + m + (m > 1 ? " dents" : " dent"), x + 62, 496, 110, 70, 18, cream, false, TextAlignmentOptions.MidlineLeft);
            }
            int medal = i < a.medals.Length ? a.medals[i] : -1;
            if (medal >= 0) FairTxt(_phase, "Ton record : " + a.scores[i] + " · " + FairMedalName[Mathf.Clamp(medal, 0, 3)], 580, 590, 760, 34, 22, cream, false);
            bool free = medal < 0, can = free || (a.retriesLeft > 0 && Flow != null && Flow.gold >= a.retryPrice);
            string label = free ? "JOUER" : a.retriesLeft <= 0 ? "PLUS DE REVANCHE" : "REJOUER · " + a.retryPrice + " PIÈCES";
            Button b = KitButton(_phase, can ? "bouton_rouge" : "bouton_sombre", label, 960, 700, 420, 84, label.Length > 14 ? 22 : 30, cream, () => { if (can) { _fairPick = -1; PlayFlow(FK.FairStart, i); } });
            b.interactable = can;
            if (!free && a.retriesLeft > 0) FairTxt(_phase, "revanches : " + a.retriesLeft + " · le meilleur score compte", 580, 748, 760, 28, 16, cream, false);
        }

        /// <summary>La Bouche : la Taupe échange les dents.</summary>
        private void FairLotsPanel(F.FairV a)
        {
            Color cream = UiKit.Cream;
            Image shade = FairBox(_phase, 0, 0, StageW, StageH, new Color(0f, 0f, 0f, 0.55f), "Ombre");
            MakeClickable(shade, () => { _fairPick = -1; Redraw(); });
            float h = 190 + a.lots.Count * 86;
            Image panel = FairBox(_phase, 560, 240, 800, h, new Color(0.07f, 0.04f, 0.08f, 0.96f), "Les lots");
            panel.raycastTarget = true;
            FairBox(_phase, 560, 240, 800, 8, UiKit.Red);
            FairTxt(_phase, "LA BOUCHE", 580, 262, 760, 56, 42, cream);
            FairTxt(_phase, "Tu as " + a.teeth + (a.teeth > 1 ? " dents." : " dent."), 580, 322, 760, 34, 22, UiKit.Ochre, false);
            for (int k = 0; k < a.lots.Count; k++)
            {
                F.FairLotV lot = a.lots[k]; int idx = lot.index; bool can = lot.can;
                string label = lot.price + (lot.price > 1 ? " DENTS" : " DENT") + " · " + Caps(lot.name);
                Button b = KitButton(_phase, can ? "bouton_jaune" : "bouton_sombre", label, 960, 420 + k * 86, 640, 70, 22, can ? UiKit.Ink : cream, () => { if (can) PlayFlow(FK.FairBuy, idx); });
                b.interactable = can;
            }
            FairTxt(_phase, "En partant, chaque dent restante est rachetée.", 580, 240 + h - 52, 760, 30, 17, cream, false);
        }

        private void FairResultBanner(F.FairV a)
        {
            int m = Mathf.Clamp(a.lastMedal, 0, 3);
            RectTransform box = UiKit.Rect("Résultat du stand", _phase);
            PlaceTL(box, 660, 96, 600, 150);
            FairBox(box, 0, 0, 600, 150, new Color(0.07f, 0.04f, 0.08f, 0.95f));
            FairBox(box, 0, 0, 600, 6, m >= 1 ? UiKit.Ochre : UiKit.Red);
            ToyPiece(box, "foire_medaille_" + m, 24, 12, 104, 123);
            string name = a.lastStand < a.names.Length ? a.names[a.lastStand] : "";
            FairTxt(box, Caps(name), 140, 14, 440, 34, 20, UiKit.Cream, true, TextAlignmentOptions.MidlineLeft);
            FairTxt(box, FairMedalName[m] + " · " + a.lastScore, 140, 46, 440, 52, 38, m >= 1 ? UiKit.Ochre : UiKit.Cream, true, TextAlignmentOptions.MidlineLeft);
            FairTxt(box, a.lastGain > 0 ? "+" + a.lastGain + (a.lastGain > 1 ? " dents" : " dent") : m >= 1 ? "Pas mieux que ton record." : "Le Diable rit.", 140, 100, 440, 34, 21, UiKit.Cream, false, TextAlignmentOptions.MidlineLeft);
            float t0 = _fairResultAt; var cg = box.gameObject.AddComponent<CanvasGroup>(); cg.blocksRaycasts = false;
            _mapAnim.Add((now, st) =>
            {
                if (box == null) return;
                float u = now - t0;
                box.localScale = Vector3.one * (u < 0.25f ? 0.7f + 1.4f * u : 1.05f - 0.05f * Mathf.Clamp01((u - 0.25f) * 6f));
                cg.alpha = u > 4.5f ? 0f : u > 4f ? 1f - (u - 4f) * 2f : 1f;
            });
        }
    }
}
