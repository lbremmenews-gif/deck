using System.Collections.Generic;
using System.Linq;
using Deck.Authority;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// Le familier du Serpent (couleuvre, hydre, basilic) : au pied du Serpent, côté anges, haut comme 40 % de sa carte ; une petite barre
    /// de PV et « Morsure N » dessous, sa bulle au survol. Images Resources/Familiers/familier_&lt;id&gt;(_mord).png (512 × 512, pieds en
    /// 256 × 452). Effets : il arrive (sort du sol d'un petit saut), mord (image _mord 0,35 s, il glisse vers l'ange), est nourri (grossit,
    /// chiffre vert), encaisse (lui tremble et porte le chiffre rouge), tombe (bascule et s'efface), est ravalé (glisse dans la gueule).
    /// </summary>
    public sealed partial class CombatScreen
    {
        private sealed class FamW
        {
            public int heroId;
            public float lift; // chez un allié : le familier se tient au-dessus du nom de la carte, ses étiquettes restent sous la carte
            public string id;
            public RectTransform root, body;
            public RawImage img;
            public Texture2D still, bite;
            public float size;
            public float hopAt = -10f, biteAt = -10f, fedAt = -10f, hurtAt = -10f, leaveAt = -10f;
            public bool swallowed, leaving;
        }

        private readonly Dictionary<int, FamW> _familiars = new Dictionary<int, FamW>();

        /// <summary>Pour le test : nombre de familiers à l'écran, et le dernier effet joué.</summary>
        public int DebugFamiliars => _familiars.Count(kv => kv.Value.root != null && !kv.Value.leaving);
        public string DebugFamiliarFx = "";

        private static Texture2D FamTex(string name) => Resources.Load<Texture2D>("Familiers/" + name);

        /// <summary>Après FlowHeroes : pose, met à jour ou retire le familier de chaque héros.</summary>
        private void UpdateFamiliars(F.FlowView f)
        {
            var seen = new HashSet<int>();
            DebugOpenHands = 0;
            if (f != null && f.combat != null)
                foreach (F.HeroV h in f.combat.heroes)
                {
                    if (_unitsById.TryGetValue(h.id, out UnitW su) && su.root != null) { ShownMark(su, h); JailMark(su, h, f); OpenMark(su, h, su.mine); }
                    if (!h.hasFamiliar || h.familiar == null || string.IsNullOrEmpty(h.familiar.id) || !_unitsById.TryGetValue(h.id, out UnitW uw) || uw.root == null) continue;
                    seen.Add(h.id);
                    if (!_familiars.TryGetValue(h.id, out FamW fw) || fw.root == null || fw.id != h.familiar.id || fw.leaving)
                    {
                        if (fw != null && fw.root != null && !fw.leaving) DestroyNow(fw.root.gameObject);
                        fw = MakeFamiliar(h, uw);
                        _familiars[h.id] = fw;
                    }
                    FamiliarLabels(fw, h.familiar);
                }
            foreach (int k in _familiars.Keys.ToList())
            {
                FamW fw = _familiars[k];
                if (seen.Contains(k)) continue;
                if (fw.root == null) { _familiars.Remove(k); continue; }
                if (fw.leaving) continue; // il finit de tomber ou d'être ravalé
                // parti sans effet attendu (fin de combat) : on le retire, sauf si un effet de départ arrive dans le même lot
                fw.leaving = true;
                fw.leaveAt = Now + 2.5f; // filet : s'efface tout seul si aucun effet ne vient
            }
        }

        private FamW MakeFamiliar(F.HeroV h, UnitW uw)
        {
            var fw = new FamW { heroId = h.id, id = h.familiar.id, still = FamTex("familier_" + h.familiar.id), bite = FamTex("familier_" + h.familiar.id + "_mord") };
            fw.size = uw.h * 0.4f / 0.86f * (uw.mine ? 1f : 0.8f); // plus petit chez un allié
            fw.lift = uw.mine ? 0f : uw.h * 0.16f; // le cartouche du nom fait environ 16 % de la hauteur de la carte
            fw.root = UiKit.Rect("Familier " + h.familiar.name, _pets);
            fw.root.anchorMin = fw.root.anchorMax = new Vector2(0f, 1f);
            fw.root.pivot = new Vector2(0.5f, 0.5f);
            fw.root.sizeDelta = new Vector2(fw.size, fw.size + 60f);
            fw.body = UiKit.Rect("Corps", fw.root);
            Local(fw.body, 0, 0, fw.size, fw.size);
            fw.img = fw.body.gameObject.AddComponent<RawImage>();
            fw.img.texture = fw.still;
            fw.img.raycastTarget = true;
            if (fw.still == null) fw.img.color = new Color(0.3f, 0.45f, 0.35f, 1f);
            string nm = h.familiar.name, tx = h.familiar.text;
            TipOnText(fw.body, nm, tx, "serpent");
            var fx = new Fx { rt = fw.root, t0 = Now, life = 1e6f };
            fx.tick = (ff, t) => TickFamiliar(fw);
            _fxList.Add(fx);
            return fw;
        }

        private void FamiliarLabels(FamW fw, F.FamiliarV q)
        {
            DestroyChildren(fw.root, "Étiquettes");
            RectTransform lab = UiKit.Rect("Étiquettes", fw.root);
            Local(lab, 0, 0, fw.size, fw.size + 60f);
            // sous la ligne des barres de PV des héros (elles passent juste sous les pieds du familier), pas dessus
            float barW = Mathf.Max(70f, fw.size * 0.62f), y = fw.size * 0.5f + 34f + fw.lift;
            Image bg = Img(lab, "__aucun", "Fond"); bg.sprite = null; bg.color = UiKit.Ink; Local(bg.rectTransform, 0, y, barW + 4f, 12f);
            Image back = Img(lab, "__aucun", "Vide"); back.sprite = null; back.color = UiKit.Cream; Local(back.rectTransform, 0, y, barW, 8f);
            float r = Mathf.Clamp01(q.hp / (float)Mathf.Max(1, q.maxHp));
            Image fill = Img(lab, "__aucun", "Plein"); fill.sprite = null; fill.color = UiKit.Red; Local(fill.rectTransform, -barW * (1f - r) * 0.5f, y, barW * r, 8f);
            TextMeshProUGUI hp = Txt(lab, q.hp + "/" + q.maxHp, 12, UiKit.Ink, true, TextAlignmentOptions.Center);
            hp.outlineWidth = 0.2f; hp.outlineColor = UiKit.Cream;
            hp.alignment = TextAlignmentOptions.Left;
            Local(hp.rectTransform, barW * 0.5f + 8f + 30f, y, 60f, 16f);
            string bite = "Morsure " + q.bite + (q.burn > 0 ? " · Brûlure " + q.burn : "") + (q.all ? " · tous" : "");
            TextMeshProUGUI b = Txt(lab, bite, 13, UiKit.Ink, true, TextAlignmentOptions.Center);
            b.outlineWidth = 0.2f; b.outlineColor = UiKit.Cream;
            Local(b.rectTransform, 0, y + 17f, fw.size + 60f, 18f);
            TipOnWord(b.rectTransform, "morsure_familier");
            foreach (Graphic g in lab.GetComponentsInChildren<Graphic>()) if (g != b) g.raycastTarget = false;
        }

        private void TickFamiliar(FamW fw)
        {
            if (fw.root == null) return;
            if (!_unitsById.TryGetValue(fw.heroId, out UnitW uw) || uw.root == null)
            {
                if (!fw.leaving) { fw.leaving = true; fw.leaveAt = Now; }
            }
            float now = Now;
            // au pied du héros, côté anges : les pieds (256 × 452 sur 512) au bas de sa carte
            Vector2 c = uw != null && uw.root != null ? new Vector2(uw.root.anchoredPosition.x, -uw.root.anchoredPosition.y) : new Vector2(-fw.root.anchoredPosition.x, 0f);
            float hh = uw != null ? uw.h : fw.size * 2.15f, ww = uw != null ? uw.w : fw.size;
            // le familier d'un allié reste devant sa propre carte (il ne mord plus sur la carte voisine) ; le mien, en bout de rang, déborde côté anges
            float side = uw != null && !uw.mine ? 0.30f : 0.22f; // au coin de sa carte, sur le jour entre deux cartes : il cache moins le nom
            float x = c.x + ww * 0.5f - fw.size * side, y = c.y + hh * 0.5f - fw.lift - fw.size * (452f / 512f - 0.5f);
            float sx = 1f, sy = 1f, rot = 0f, alpha = 1f, dx = 0f, dy = 0f;
            float th = now - fw.hopAt;
            if (th >= 0f && th < 0.45f)
            {
                float u = th / 0.45f;
                sy = Mathf.Lerp(0.2f, 1f, Mathf.Clamp01(u * 2f)); sx = Mathf.Lerp(1.15f, 1f, u);
                dy = -Mathf.Sin(u * Mathf.PI) * 34f;
            }
            float tb = now - fw.biteAt;
            bool biting = tb >= 0f && tb < 0.35f;
            fw.img.texture = biting && fw.bite != null ? fw.bite : fw.still;
            if (biting) dx = Mathf.Sin(tb / 0.35f * Mathf.PI) * 46f;
            float tf = now - fw.fedAt;
            if (tf >= 0f && tf < 0.4f) { float s = 1f + 0.22f * Mathf.Sin(tf / 0.4f * Mathf.PI); sx *= s; sy *= s; }
            float tu = now - fw.hurtAt;
            if (tu >= 0f && tu < 0.35f) { dx += Mathf.Sin(tu * 70f) * 7f * (1f - tu / 0.35f); fw.img.color = Color.Lerp(new Color(1f, 0.55f, 0.5f), Color.white, tu / 0.35f); }
            else if (fw.still != null) fw.img.color = Color.white;
            if (fw.leaving)
            {
                float tl = now - fw.leaveAt;
                if (tl >= 0f)
                {
                    float u = Mathf.Clamp01(tl / 0.6f);
                    if (fw.swallowed) { dx = Mathf.Lerp(0f, -ww * 0.4f, u); dy = Mathf.Lerp(0f, -hh * 0.35f, u); sx = sy = 1f - u * 0.8f; }
                    else { rot = -80f * u; dy = u * 10f; }
                    alpha = 1f - u;
                    if (u >= 1f) { DestroyNow(fw.root.gameObject); fw.root = null; return; }
                }
            }
            fw.root.anchoredPosition = new Vector2(x + dx, -(y + dy));
            fw.body.localScale = new Vector3(sx, sy, 1f);
            fw.body.localEulerAngles = new Vector3(0f, 0f, rot);
            var cg = fw.root.GetComponent<CanvasGroup>() ?? fw.root.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = alpha;
        }

        /// <summary>Un effet de familier, calé sur le moment du coup (at).</summary>
        private bool FamiliarFx(EventLine l, float at)
        {
            if (string.IsNullOrEmpty(l.vfx) || !l.vfx.StartsWith("familier_")) return false;
            string v = l.vfx;
            int owner = v == "familier_mord" ? l.sourceId : l.targetId;
            int amount = l.amount;
            At(at, () =>
            {
                DebugFamiliarFx = v;
                if (!_familiars.TryGetValue(owner, out FamW fw) || fw.root == null) return;
                Vector2 p = new Vector2(fw.root.anchoredPosition.x, -fw.root.anchoredPosition.y);
                switch (v)
                {
                    case "familier_mord": fw.biteAt = Now; Sfx.Play("morsure", 0.7f); break;
                    case "familier_nourri": fw.fedAt = Now; FamNumber(p, "+" + amount, UiKit.Green); Sfx.Play("bonus", 0.6f, 1.2f); break;
                    case "familier_encaisse": fw.hurtAt = Now; FamNumber(p, "-" + amount, UiKit.Red); Sfx.Hit(amount, true); break;
                    case "familier_tombe": fw.leaving = true; fw.swallowed = false; fw.leaveAt = Now + 0.1f; Sfx.Play("heros_tombe", 0.5f, 1.4f); break;
                    case "familier_avale": fw.leaving = true; fw.swallowed = true; fw.leaveAt = Now; Sfx.Play("bonus", 0.6f, 0.8f); break;
                    default: fw.hopAt = Now; Sfx.Play("bonus", 0.7f, 1.1f); break; // familier_couleuvre / _hydre / _basilic : il arrive
                }
            });
            return true;
        }

        private void FamNumber(Vector2 at, string text, Color col)
        {
            RectTransform rt = UiKit.Rect("Chiffre du familier " + text, _fx);
            Place(rt, at.x, at.y - 30f, 160f, 60f);
            TextMeshProUGUI t = Txt(rt, text, 40, col, true, TextAlignmentOptions.Center);
            t.outlineWidth = 0.22f; t.outlineColor = UiKit.Cream;
            UiKit.Stretch(t.rectTransform);
            float y0 = at.y - 30f;
            var fx = new Fx { rt = rt, t0 = Now, life = 0.9f };
            fx.tick = (ff, s) => { if (rt == null) return; rt.anchoredPosition = new Vector2(at.x, -(y0 - s * 50f)); t.alpha = 1f - Mathf.Clamp01((s - 0.5f) / 0.4f); };
            _fxList.Add(fx);
        }
    }
}
