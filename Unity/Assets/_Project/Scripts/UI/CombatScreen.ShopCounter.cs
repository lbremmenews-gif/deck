using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// Le carton sous la vitrine du bazar de Salem (24 décembre, polissage). Avant : deux lignes d'aide et, dessous, tous les articles
    /// expliqués à la fois en petit et en gris (« tout collé, tout serré », Loïc). Maintenant : un seul article à la fois, celui que la
    /// souris survole, en grand : son dessin, son nom, ce qu'il fait, et à droite s'il s'achète (ce qu'il restera, ou ce qu'il manque).
    /// Sans rien sous la souris : la bourse. Maquette : Docs/maquette-vfx/bazar.js (lit les mesures Sc… ici).
    /// </summary>
    public sealed partial class CombatScreen
    {
        // le carton : centre et taille ; puis, dans le carton (depuis son coin haut gauche), la vignette, les textes, le filet, l'achat
        private const float ScW = 1260f, ScH = 184f, ScY = 780f;
        private const float ScPicX = 112f, ScPicS = 124f, ScTextX = 206f, ScTextW = 616f, ScNameY = 54f, ScDescY = 116f;
        private const float ScRuleX = 860f, ScBuyX = 1048f, ScBuyW = 312f;

        private sealed class ShopSpot
        {
            public F.ShopItemV item;
            public Rect zone;        // coordonnées de la scène, y vers le bas
        }

        private readonly List<ShopSpot> _shopSpots = new List<ShopSpot>();
        private RectTransform _shopPaper, _shopTalk;
        private int _shopGold;
        private bool _shopPocketsFull;

        /// <summary>Tests : ce que dit le carton du bazar (« nom | état »), « bourse » sans rien sous la souris.</summary>
        public string DebugShopTalk = "";

        private void ShopZone(F.ShopItemV it, float cx, float cy, float w, float h)
            => _shopSpots.Add(new ShopSpot { item = it, zone = new Rect(cx - w * 0.5f, cy - h * 0.5f, w, h) });

        private void DrawShopCounter(F.FlowView f)
        {
            _shopGold = f.gold;
            F.SeatV me = f.seats.Find(s => s.player == _v.playerId);
            _shopPocketsFull = me != null && me.fioles.Count >= Mathf.Max(1, me.fioleSlots);
            Image paper = Img(_phase, "carton_aide", "Carton du bazar");
            Place(paper.rectTransform, _bazar ? 722f : 960f, ScY, ScW, ScH);
            paper.color = paper.sprite != null ? Color.white : UiKit.Cream;
            paper.raycastTarget = false;
            _shopPaper = paper.rectTransform;
            _shopTalk = null;
            ShopCounter c = paper.gameObject.AddComponent<ShopCounter>();
            c.owner = this;
            c.Look(true);
        }

        /// <summary>L'article sous la souris (aucun quand une fenêtre est ouverte par-dessus).</summary>
        private F.ShopItemV ShopUnderMouse()
        {
            if (_popupOpen) return null;
            Vector2 m = MouseMock();
            foreach (ShopSpot s in _shopSpots) if (s.zone.Contains(m)) return s.item;
            return null;
        }

        /// <summary>Écrit le carton pour un article, ou pour la bourse (null).</summary>
        private RectTransform ShopSay(F.ShopItemV it)
        {
            if (_shopPaper == null) return null;
            if (_shopTalk != null) Destroy(_shopTalk.gameObject);
            RectTransform box = _shopTalk = UiKit.Rect("Dit du carton", _shopPaper);
            Local(box, 0f, 0f, ScW, ScH);
            ShopPicture(box, it);
            string name = it == null ? "Tu as " + Coins(_shopGold) : it.kind == "mention" ? "Mention « " + MentionWord(it.name) + " »" : it.name;
            TextMeshProUGUI nm = Txt(box, name, 34, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft);
            Local(nm.rectTransform, ScTextX + ScTextW * 0.5f - ScW * 0.5f, ScNameY - ScH * 0.5f, ScTextW, 46f);
            nm.enableAutoSizing = true; nm.fontSizeMin = 24; nm.fontSizeMax = 34; nm.textWrappingMode = TextWrappingModes.NoWrap;
            string line = ShopLine(it);
            float low = line.Length < 48 && line.IndexOf('\n') < 0 ? 14f : 0f; // une seule ligne : le nom et elle descendent, au milieu du carton
            nm.rectTransform.anchoredPosition += new Vector2(0f, -low);
            float wide = it == null ? ScW - ScTextX - 60f : ScTextW;
            TextMeshProUGUI tx = Txt(box, line, 23, UiKit.Ink, false, TextAlignmentOptions.TopLeft);
            Local(tx.rectTransform, ScTextX + wide * 0.5f - ScW * 0.5f, ScDescY + low - ScH * 0.5f, wide, 70f);
            tx.textWrappingMode = TextWrappingModes.Normal; tx.lineSpacing = 8f;
            tx.enableAutoSizing = true; tx.fontSizeMin = 18; tx.fontSizeMax = 23;
            if (it == null) { DebugShopTalk = "bourse"; return box; }

            Image rule = Img(box, "__aucun", "Filet"); rule.sprite = null;
            rule.color = new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.28f); rule.raycastTarget = false;
            Local(rule.rectTransform, ScRuleX - ScW * 0.5f, 0f, 3f, ScH - 64f);
            string head = ShopState(it, out string sub, out Color ink);
            TextMeshProUGUI a = Txt(box, head, 26, ink, true);
            Local(a.rectTransform, ScBuyX - ScW * 0.5f, sub.Length > 0 ? -18f : 0f, ScBuyW, 36f);
            a.enableAutoSizing = true; a.fontSizeMin = 18; a.fontSizeMax = 26; a.textWrappingMode = TextWrappingModes.NoWrap;
            if (sub.Length > 0)
            {
                TextMeshProUGUI b = Txt(box, sub, 20, UiKit.Ink, false);
                Local(b.rectTransform, ScBuyX - ScW * 0.5f, 20f, ScBuyW, 30f);
                b.enableAutoSizing = true; b.fontSizeMin = 16; b.fontSizeMax = 20; b.textWrappingMode = TextWrappingModes.NoWrap;
            }
            DebugShopTalk = name + " | " + head;
            return box;
        }

        private static string Coins(int n) => n + (n > 1 ? " pièces" : " pièce");

        /// <summary>Ce que fait l'article, en une ou deux lignes.</summary>
        private static string ShopLine(F.ShopItemV it)
        {
            if (it == null) return "Survole un article pour savoir ce qu'il fait.";
            switch (it.kind)
            {
                case "carte": return RarityTitle(it.card.rarity, 1) + ". Elle rejoint ton deck.";
                case "mention": return it.text + "\n" + MentionWho(it.id);
                case "fiole": return it.text + (it.louche ? "\nLouche : elle aide et elle abîme." : "");
                default: return it.text;
            }
        }

        /// <summary>S'achète-t-il ? La grande ligne, la petite dessous, et leur encre.</summary>
        private string ShopState(F.ShopItemV it, out string sub, out Color ink)
        {
            sub = "";
            ink = UiKit.Hex(0x6f6559);
            if (it.sold) return "Vendu";
            if (it.kind == "soin" && it.full) return "Tu as tous tes PV";
            if (it.kind == "grand_oubli" && it.full) { sub = it.keep + " cartes ou moins"; return "Ton deck est léger"; }
            if (it.kind == "mention" && _v != null && _v.flow != null && !MentionHasCard(_v.flow, it)) { sub = "Dans ton deck, pour l'instant."; return "Aucune carte ne convient"; }
            if (it.kind == "fiole" && _shopPocketsFull) { sub = "Bois une fiole d'abord."; return "Poches pleines"; }
            ink = UiKit.Red;
            if (it.price > _shopGold) { sub = "Prix : " + Coins(it.price); return "Il te manque " + Coins(it.price - _shopGold); }
            ink = UiKit.Hex(0x2f6b45);
            sub = it.price == _shopGold ? "Il ne te restera rien." : "Il te restera " + Coins(_shopGold - it.price) + ".";
            return "Clique pour acheter";
        }

        private void ShopPicture(RectTransform box, F.ShopItemV it)
        {
            float x = ScPicX - ScW * 0.5f;
            if (it != null && it.kind == "fiole")
            {
                RectTransform flask = FioleIcon(box, new F.FioleV { id = it.id, name = it.name, text = it.text, rare = it.rare, louche = it.louche }, 0f, 0f, ScPicS, false);
                Local(flask, x, 0f, ScPicS, ScPicS);
                return;
            }
            string sprite = it == null ? "jouet_piece" : it.kind == "carte" ? "lien_rond_" + it.card.classId : it.kind == "mention" ? "mention_" + it.id
                : it.kind == "soin" ? "cle_chambre" : it.kind == "grand_oubli" ? "grand_oubli" : "corbeille";
            Image pic = Img(box, sprite, "Vignette");
            pic.raycastTarget = false;
            pic.preserveAspect = true;
            if (pic.sprite == null) pic.color = new Color(1f, 1f, 1f, 0f); // une carte sans classe (Atout) : pas de médaillon
            Local(pic.rectTransform, x, 0f, ScPicS, ScPicS);
        }

        /// <summary>Suit la souris au-dessus des étagères ; à chaque article, la fiche remonte d'un cran, en trois temps comme les autres papiers.</summary>
        private sealed class ShopCounter : MonoBehaviour
        {
            public CombatScreen owner;
            private F.ShopItemV _over;
            private RectTransform _said;
            private float _since;

            public void Look(bool first)
            {
                F.ShopItemV now = owner.ShopUnderMouse();
                if (!first && now == _over) return;
                _over = now;
                _said = owner.ShopSay(now);
                _since = first ? 1f : 0f;
            }

            private void Update()
            {
                if (owner == null) return;
                Look(false);
                if (_said == null || _since > 0.2f) return;
                _since += Time.unscaledDeltaTime;
                float drop = _since < 0.05f ? 9f : _since < 0.1f ? 4f : 0f;
                _said.anchoredPosition = new Vector2(_said.anchoredPosition.x, -drop);
            }
        }
    }
}
