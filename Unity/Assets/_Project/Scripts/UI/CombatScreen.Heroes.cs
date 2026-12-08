using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// Ce que la vue dit en plus des héros : le Hibou (Ombre ou Lumière, ses cierges, sa Flamme), la Forge du Crapaud,
    /// le petit bouclier du héros couvert par un allié. Tout se pose au-dessus de la carte du héros, sans la cacher.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private static readonly Color CandleRed = UiKit.Hex(0xc2412b), CandleWhite = UiKit.Hex(0xf3ead3), CandleBlack = UiKit.Hex(0x1d1a23);

        /// <summary>Pour le test : combien de cartes de héros portent la déchirure du bras donné.</summary>
        public int DebugTornCards;

        private void FlowHeroes(F.FlowView f)
        {
            DebugTornCards = 0;
            if (f == null || f.combat == null) return;
            foreach (F.HeroV h in f.combat.heroes)
            {
                if (!_unitsById.TryGetValue(h.id, out UnitW uw) || uw.root == null) continue;
                DestroyChildren(uw.root, "Atours");
                RectTransform deco = UiKit.Rect("Atours", uw.root);
                deco.anchorMin = deco.anchorMax = new Vector2(0.5f, 0.5f);
                deco.sizeDelta = new Vector2(uw.w, uw.h);
                float top = -uw.h * 0.5f;
                string cls = (h.classId ?? "").ToLowerInvariant();
                // en ligne, chacun a son nom : une petite étiquette en haut de la carte dit quel joueur tient cette bête
                if (!string.IsNullOrEmpty(h.name) && h.name != Deck.Authority.ArcanaAuthority.HeroLabel(cls))
                {
                    Image tagBg = Img(deco, "__aucun", "Nom du joueur"); tagBg.sprite = null; tagBg.color = UiKit.Cream;
                    float tw = Mathf.Min(uw.w - 10f, 24f + h.name.Length * 10f);
                    Local(tagBg.rectTransform, 0, top - 2f, tw, 26f);
                    tagBg.rectTransform.localEulerAngles = new Vector3(0, 0, -1.5f);
                    UiKit.InkOutline(tagBg.gameObject, 2f);
                    TextMeshProUGUI tn = Txt(tagBg.rectTransform, h.name, 17, UiKit.Ink, true, TextAlignmentOptions.Center);
                    UiKit.Stretch(tn.rectTransform);
                    tn.enableAutoSizing = true; tn.fontSizeMin = 10; tn.fontSizeMax = 17;
                    tn.raycastTarget = false; tagBg.raycastTarget = false;
                }

                // Un bras donné (événement « Le Bras droit », demande de Loïc du 8 décembre) : un bout de la carte est arraché à l'épaule,
                // jusqu'à la Repousse. L'état « Un bras en moins » est aussi écrit en pastille sous la carte.
                if (h.lostArm)
                {
                    Image tear = Img(deco, "carte_dechirure", "Bras arraché");
                    float ts = uw.w * 0.5f;
                    Local(tear.rectTransform, uw.w * 0.5f - ts * 0.5f + 3f, -uw.h * 0.06f, ts, ts);
                    if (tear.sprite == null) tear.enabled = false;
                    DebugTornCards++;
                }

                // Le Hibou : en Ombre, portrait assombri et plumes noires ; en Lumière, plumes blanches.
                if (cls == "hibou")
                {
                    if (uw.card != null && h.alive) uw.card.color = h.shadow ? new Color(0.58f, 0.55f, 0.62f, 1f) : Color.white;
                    for (int i = 0; i < 3; i++)
                    {
                        Image p = Img(deco, "__aucun", h.shadow ? "Plume noire" : "Plume blanche");
                        p.sprite = null;
                        p.color = UiKit.Ink;
                        Local(p.rectTransform, uw.w * 0.5f - 14f - i * 9f, top + 22f + i * 4f, 9f, 26f);
                        p.rectTransform.localEulerAngles = new Vector3(0, 0, -20f + i * 18f);
                        Image fill = Img(p.transform, "__aucun", "Barbe"); fill.sprite = null;
                        fill.color = h.shadow ? CandleBlack : CandleWhite;
                        Local(fill.rectTransform, 0, 0, 5f, 22f);
                    }
                    if (h.shadow && h.shadowPlays > 0)
                    {
                        TextMeshProUGUI sp = Txt(deco, "Ombre ×" + h.shadowPlays, 15, UiKit.Cream, true, TextAlignmentOptions.Center, 1);
                        Local(sp.rectTransform, 0, top + 18f, uw.w, 22f);
                        sp.outlineWidth = 0.25f; sp.outlineColor = UiKit.Ink;
                        TipOnWord(sp.rectTransform, "ombre");
                    }
                    // Les cierges, posés au-dessus de la carte : bougeoirs vides en pointillé, cierges allumés à leur couleur.
                    int slots = Mathf.Max(h.candleSlots, h.candles.Count);
                    if (slots > 0)
                    {
                        RectTransform row = UiKit.Rect("Cierges", deco);
                        row.anchorMin = row.anchorMax = new Vector2(0.5f, 0.5f);
                        float step = 26f, x0 = -(slots - 1) * step * 0.5f;
                        Local(row, 0, top - 36f, slots * step + 20f, 60f);
                        for (int i = 0; i < slots; i++)
                        {
                            float x = x0 + i * step;
                            bool lit = i < h.candles.Count;
                            Image body = Img(row, "__aucun", lit ? "Cierge" : "Bougeoir");
                            body.sprite = null;
                            int kind = lit ? h.candles[i] : -1;
                            body.color = !lit ? new Color(0.11f, 0.1f, 0.14f, 0.25f) : kind == 0 ? CandleRed : kind == 1 ? CandleWhite : CandleBlack;
                            Local(body.rectTransform, x, 6f, 14f, 34f);
                            Image rim = Img(body.transform, "__aucun", "Trait"); rim.sprite = null; rim.color = UiKit.Ink;
                            Local(rim.rectTransform, 0, 15f, 18f, 4f);
                            if (lit)
                            {
                                Image fl = Img(row, "picto_flamme", "Flamme");
                                Local(fl.rectTransform, x, -20f, 18f, 18f);
                                if (kind == 2 && i < h.candleCharges.Count && h.candleCharges[i] > 0)
                                {
                                    TextMeshProUGUI ch = Txt(row, h.candleCharges[i].ToString(), 14, UiKit.Cream, true);
                                    Local(ch.rectTransform, x, 8f, 22f, 18f);
                                }
                            }
                        }
                        TipOnWord(row, "cierge");
                        if (h.flame > 0)
                        {
                            TextMeshProUGUI fl = Txt(deco, "Flamme " + h.flame, 15, UiKit.Red, true, TextAlignmentOptions.Center, 1);
                            Local(fl.rectTransform, 0, top - 76f, uw.w, 20f);
                            fl.outlineWidth = 0.2f; fl.outlineColor = UiKit.Cream;
                            TipOnWord(fl.rectTransform, "flamme");
                        }
                    }
                }

                // Le Crapaud : le bonus de L'Épée, un petit chiffre près de lui.
                if (cls == "crapaud" && h.forge > 0)
                {
                    Image sw = Img(deco, "picto_epee", "Forge");
                    Local(sw.rectTransform, -uw.w * 0.5f + 18f, top + 20f, 30f, 30f);
                    TextMeshProUGUI n = Txt(sw.transform, "+" + h.forge, 16, UiKit.Ink, true);
                    Local(n.rectTransform, 20f, 10f, 34f, 20f);
                    n.outlineWidth = 0.25f; n.outlineColor = UiKit.Cream;
                    TipOnWord(sw.rectTransform, "forge");
                }

                // Couvert par un allié (Provocation) : un petit bouclier, avec le nom de celui qui encaisse.
                if (h.guardedBy >= 0)
                {
                    Image sh = Img(deco, "picto_bouclier", "Couvert");
                    Local(sh.rectTransform, -uw.w * 0.5f + 16f, top + (cls == "crapaud" && h.forge > 0 ? 54f : 20f), 28f, 28f);
                    F.HeroV by = f.combat.heroes.FirstOrDefault(x => x.id == h.guardedBy);
                    TipOnText(sh.rectTransform, "Couvert", (by != null ? by.name : "Un allié") + " encaisse les coups à sa place ce tour.");
                }
            }
        }
    }
}
