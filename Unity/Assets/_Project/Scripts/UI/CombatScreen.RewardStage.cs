using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// Les récompenses sur la scène de théâtre (24 décembre, « trop austère ») : le rideau du compte rendu de victoire reste ouvert pendant tout
    /// le choix, à la place de la page crème, et la colonne des vies s'efface. Le choix fait, le bilan du combat devient une affiche par héros,
    /// à sa couleur : sa carte, ses dégâts en grand, sa barre et ses étiquettes (PLUS GROS COUP, ENCHAÎNEMENT).
    /// Maquette : Docs/maquette-vfx/paquets.js, qui lit les mesures Rs… ci-dessous.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private const float RsCoinX = 1456f, RsCoinY = 136f, RsCoinW = 246f, RsCoinH = 52f;
        // une affiche du bilan : sa place, puis ce qu'elle porte, depuis son bord haut
        private const float RsTop = 222f, RsW = 344f, RsStep = 372f, RsBand = 66f, RsCardW = 126f, RsCardH = 197f, RsCardY = 88f, RsBarY = 318f, RsTagY = 364f, RsTagStep = 46f, RsH = 352f;

        private void RewardStage()
        {
            if (_othersSig != "grille" && _v != null) DrawOthers(_v);   // la colonne des vies laisse la place au rideau
            Stage(_phase, 1, 590f, 52f);
        }

        /// <summary>Les pièces gagnées, sur un billet à droite du titre.</summary>
        private void RewardCoins(int gold)
        {
            if (gold <= 0) return;
            RectTransform paper = Ticket(_phase, "", "", "", RsCoinX + RsCoinW * 0.5f - 26f, RsCoinY, RsCoinW, RsCoinH, -1.5f, null);
            Image coin = Img(paper, "pastille_compte", "Pièce");
            coin.color = UiKit.Ochre; coin.raycastTarget = false;
            Local(coin.rectTransform, 26f - RsCoinW * 0.5f, 0f, 32f, 32f);
            TextMeshProUGUI g = Txt(paper, "+" + gold + " PIÈCES", 25, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft, 3);
            Local(g.rectTransform, 24f, 0f, RsCoinW - 68f, 36f);
            g.enableAutoSizing = true; g.fontSizeMin = 15; g.fontSizeMax = 25; g.textWrappingMode = TextWrappingModes.NoWrap;
            g.raycastTarget = false;
        }

        /// <summary>Mon choix est fait : le bilan du combat (après un combat), les fioles trouvées, ce que j'ai pris, et l'attente des autres.</summary>
        private void DrawRewardDone(F.FlowView f, F.RewardV r)
        {
            float y = r.fight ? DrawRecap(f) : DrawChoosing(f);
            if (_fiolesFound.Count > 0) { DrawFiolesFound(f, y + 58f); y += 84f; }
            DrawRewardTaken(r, y + 64f);
            // au Sacre, je n'ai rien eu à choisir : dire qui l'on attend, pas « Choix fait »
            TextMeshProUGUI w = Txt(_phase, _rewardMine ? "Choix fait. En attente des autres…" : WaitFor(f), 30, WsGold, true);
            Place(w.rectTransform, 960, y + 128f, 1200, 60);
            WaitDots.On(w, _art != null ? _art.Ui("sablier") : null);
        }

        /// <summary>Aucun combat à raconter (la Longue-Vue, le Sacre, une Révélation) : à la place des affiches, les cartes de ceux qui choisissent encore. Rend leur bord bas.</summary>
        private float DrawChoosing(F.FlowView f)
        {
            const float w = 230f, h = w * 1.5625f, cy = 440f;
            List<F.SeatV> late = f.seats.Where(s => !s.ready && s.player != _v.playerId).ToList();
            for (int i = 0; i < late.Count; i++)
                BigCard(_phase, FlipNamed(ClassOf(f, late[i].player)), Deck.Vfx.CardFlipbook.Columns, Deck.Vfx.CardFlipbook.Rows, 12, 12f, 960f + (i - (late.Count - 1) * 0.5f) * (w + 70f), cy, w, h, 0f);
            return cy + h * 0.5f;
        }

        /// <summary>Le récapitulatif du combat (le même pour tous) : une affiche par héros, dégâts qui comptent jusqu'à leur valeur. Rend son bord bas.</summary>
        private float DrawRecap(F.FlowView f)
        {
            var heroes = f.reward.recap.Where(a => a.key == "recap").Take(4).ToList();
            if (heroes.Count == 0) return 420f;   // rien à montrer : les deux lignes restent au milieu de la scène
            List<F.AwardV> TagsOf(int player) => f.reward.recap.Where(t => t.player == player && (t.key == "recap_gros_coup" || t.key == "recap_enchainement")).ToList();
            int best = Mathf.Max(1, heroes.Max(a => a.amount));
            float start = _rewardShownAt, h = RsH + RsTagStep * heroes.Max(a => TagsOf(a.player).Count);
            for (int i = 0; i < heroes.Count; i++)
            {
                F.AwardV a = heroes[i];
                string cls = ClassOf(f, a.player);
                Image sheet = Img(_phase, "paquet_feuille", "Bilan " + cls);
                if (sheet.sprite == null) sheet.color = UiKit.Cream;
                sheet.raycastTarget = false;
                RectTransform s = sheet.rectTransform;
                Place(s, 960f + (i - (heroes.Count - 1) * 0.5f) * RsStep, RsTop + h * 0.5f, RsW, h);
                float top = -h * 0.5f;
                Image band = Img(s, "paquet_bandeau", "Bandeau"); band.raycastTarget = false;
                band.color = HeroBand(cls);
                Local(band.rectTransform, 0f, top + RsBand * 0.5f, RsW, RsBand);
                TextMeshProUGUI name = Txt(band.rectTransform, Caps(HeroName(cls)), 27, UiKit.Cream, true, TextAlignmentOptions.Center, 4);
                Local(name.rectTransform, 0f, 1f, RsW - 40f, 40f);
                name.enableAutoSizing = true; name.fontSizeMin = 16; name.fontSizeMax = 27; name.textWrappingMode = TextWrappingModes.NoWrap;
                name.raycastTarget = false;

                BigCard(s, FlipNamed(cls), Deck.Vfx.CardFlipbook.Columns, Deck.Vfx.CardFlipbook.Rows, 12, 12f, 0f, 0f, RsCardW, RsCardH, 0f);
                Local((RectTransform)s.GetChild(s.childCount - 1), 26f + (RsCardW - RsW) * 0.5f, top + RsCardY + RsCardH * 0.5f, RsCardW, RsCardH);
                float tx = (RsCardW + 26f) * 0.5f, tw = RsW - RsCardW - 62f;
                TextMeshProUGUI num = Txt(s, "0", 68, UiKit.Red, true, TextAlignmentOptions.Center);
                Local(num.rectTransform, tx, top + RsCardY + 76f, tw, 84f);
                num.enableAutoSizing = true; num.fontSizeMin = 30; num.fontSizeMax = 68; num.textWrappingMode = TextWrappingModes.NoWrap;
                num.raycastTarget = false;
                TextMeshProUGUI unit = Txt(s, "dégâts", 24, UiKit.Ink, false, TextAlignmentOptions.Center);
                Local(unit.rectTransform, tx, top + RsCardY + 134f, tw, 34f);
                unit.enableAutoSizing = true; unit.fontSizeMin = 14; unit.fontSizeMax = 24; unit.raycastTarget = false;

                RectTransform track = UiKit.Rect("Barre", s);
                Local(track, 0f, top + RsBarY, RsW - 52f, 16f);
                Image bg = Img(track, "__aucun", "Fond"); bg.sprite = null; bg.color = UiKit.Hex(0xc9bfa8); bg.raycastTarget = false; UiKit.Stretch(bg.rectTransform);
                Image fill = Img(track, "__aucun", "Plein"); fill.sprite = null; fill.color = UiKit.Red; fill.raycastTarget = false; UiKit.Stretch(fill.rectTransform);
                float ratio = a.amount / (float)best;
                int amount = a.amount;
                _mapAnim.Add((now, st) =>
                {
                    if (num == null || fill == null) return;
                    float k = Mathf.Clamp01((now - start) / 1.4f);
                    k = 1f - (1f - k) * (1f - k);
                    num.text = Mathf.RoundToInt(amount * k).ToString();
                    fill.rectTransform.anchorMax = new Vector2(ratio * k, 1f);
                });
                int row = 0;
                foreach (F.AwardV tag in TagsOf(a.player))
                {
                    bool hit = tag.key == "recap_gros_coup";
                    Image plate = Img(s, "__aucun", "Étiquette");
                    plate.sprite = null; plate.color = hit ? UiKit.Ochre : UiKit.Cream; plate.raycastTarget = false;
                    Local(plate.rectTransform, 0f, top + RsTagY + RsTagStep * row++, RsW - 60f, 36f);
                    UiKit.InkOutline(plate.gameObject, 2f);
                    TextMeshProUGUI tt = Txt(plate.rectTransform, hit ? "PLUS GROS COUP  " + tag.amount : "ENCHAÎNEMENT  ×" + tag.amount, 19, hit ? UiKit.Ink : UiKit.Blue, true, TextAlignmentOptions.Center, 3);
                    UiKit.Stretch(tt.rectTransform);
                    tt.enableAutoSizing = true; tt.fontSizeMin = 12; tt.fontSizeMax = 19; tt.textWrappingMode = TextWrappingModes.NoWrap;
                    tt.raycastTarget = false;
                }
            }
            return RsTop + h;
        }
    }
}
