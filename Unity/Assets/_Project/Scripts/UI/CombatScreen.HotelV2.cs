using System.Collections.Generic;
using System.Linq;
using Deck.Authority;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;
using FK = Deck.Rules.Flow.IntentKind;

namespace Deck.UI
{
    /// <summary>
    /// Carole Hotel, interface v2 : une scène comme un combat sans ennemis. Les héros à gauche, la Taupe (amélioration offerte)
    /// et le Colporteur (comptoir) debout à droite : ce sont eux, les boutons. La languette « repartir » au bord droit, c'est « prêt ».
    /// </summary>
    public sealed partial class CombatScreen
    {
        private int _hotelView;          // 0 la scène, 1 le comptoir, 2 l'amélioration
        private int _upPick = -1;        // carte choisie dans l'amélioration (index du deck)
        private bool _hotelArrived;
        private float _hotelArriveAt;

        private void DrawHotelV2(PlayerView v, F.FlowView f)
        {
            F.HotelV ho = f.hotel;
            if (ho.ready) { _hotelView = 0; _pendingBuy = -1; }
            if (_pendingBuy >= 0 && _hotelView == 0) _hotelView = 1;
            PaperBack(_phase, "fond_hotel");
            Image sign = Img(_phase, "hotel_enseigne", "Enseigne");
            Place(sign.rectTransform, 960, 138, 476, 110);
            if (sign.sprite == null) sign.color = UiKit.Cream;

            if (!_hotelArrived) { _hotelArrived = true; _hotelArriveAt = Now; _arrived.Clear(); if (ho.healAmount > 0) Sfx.Play("soin"); }
            HotelHeroes(v, f);

            bool upOpen = ho.action < 0 && !ho.ready;
            bool shopOpen = !ho.ready;
            Shopkeeper(f, "taupe", 1000f, upOpen, "AMÉLIORER UNE CARTE", true, upOpen, ho.action < 0 ? "« Tu as dormi. »" : "« C'est fait. »", () => { _hotelView = 2; _upPick = -1; Redraw(); });
            Shopkeeper(f, "colporteur", 1400f, shopOpen, "LE COMPTOIR", false, false, "« Tout a un prix. »", () => { _hotelView = 1; Redraw(); });

            SuiteTab(_phase, ho.ready ? "prêt" : "repartir", () => { _hotelView = 0; _pendingBuy = -1; PlayFlow(FK.HotelReady); }, ho.ready, false);

            if (_hotelView == 1) DrawCounter(f);
            else if (_hotelView == 2) DrawUpgrade(f);
        }

        /// <summary>Les héros de la table, aux mêmes places qu'au combat, posés sur le sol de l'hôtel ; « +16 PV » monte au-dessus à l'arrivée.</summary>
        private void HotelHeroes(PlayerView v, F.FlowView f)
        {
            const float ground = 812f;
            var others = f.seats.Where(s => s.player != v.playerId).OrderBy(s => s.player).ToList();
            var list = new List<(F.SeatV s, float left, float w)>();
            // mêmes places qu'au combat (SyncUnits) : aucune carte n'en recouvre une autre
            int no = Mathf.Min(others.Count, 3);
            for (int i = 0; i < no; i++) list.Add((others[i], 428f - (no - 1 - i) * 188f, 172f));
            F.SeatV mine = f.seats.FirstOrDefault(s => s.player == v.playerId);
            if (mine != null) list.Add((mine, 630f, 232f));
            int heal = f.hotel.healAmount;
            foreach (var (s, left, w) in list)
            {
                float h = w * 1.5625f, cx = left + w * 0.5f;
                Texture2D flip = s.fez ? (FlipNamed(s.classId + "_fez") ?? FlipNamed(s.classId)) : FlipNamed(s.classId);
                RectTransform card = BigCard(_phase, flip, Deck.Vfx.CardFlipbook.Columns, Deck.Vfx.CardFlipbook.Rows, 12, 12f, cx, ground - h * 0.5f, w, h, 0f);
                card.name = "Héros " + s.name;
                Transform shade = card.Find("Ombre");
                if (shade != null) shade.gameObject.SetActive(false);
                RectTransform holder = UiKit.Rect("Vie de " + s.name, _phase);
                Place(holder, cx, 833f, w * 0.82f, 24f);
                Bar(holder, 0, 0, w * 0.82f, 24f, out Image fill, out TextMeshProUGUI label);
                fill.fillAmount = Mathf.Clamp01(s.hp / (float)Mathf.Max(1, s.maxHp));
                label.text = s.hp + "/" + s.maxHp;
                // chiffres clairs sur le rouge, vide de la barre en sombre : lisible partout (comme sous les cartes au combat)
                label.color = UiKit.Cream; label.outlineColor = UiKit.Ink; label.outlineWidth = 0.2f;
                Image trough = holder.GetComponentInChildren<Image>();
                if (trough != null) trough.color = new Color(0.27f, 0.25f, 0.3f, 1f);
                if (heal > 0 && s.hp > 0 && Now - _hotelArriveAt < 3f)
                {
                    TextMeshProUGUI up = Txt(_phase, "+" + heal + " PV", w > 200f ? 40 : 30, UiKit.Green, true, TextAlignmentOptions.Center, 1);
                    float y0 = ground - h - 40f, start = _hotelArriveAt;
                    Place(up.rectTransform, cx, y0, w, 56);
                    RectTransform rt = up.rectTransform;
                    _mapAnim.Add((now, st) =>
                    {
                        if (rt == null) return;
                        float k = Mathf.Clamp01((now - start) / 2.4f);
                        rt.anchoredPosition = new Vector2(cx, -(y0 - 40f * Mathf.Sqrt(k)));
                        up.alpha = k < 0.75f ? 1f : 1f - (k - 0.75f) / 0.25f;
                    });
                }
            }
        }

        private void Shopkeeper(F.FlowView f, string id, float left, bool open, string sign, bool large, bool offered, string line, System.Action click)
        {
            const float w = 290f, ground = 812f;
            float h = w * 1.5625f, cx = left + w * 0.5f;
            RectTransform card = BigCard(_phase, FlipNamed(id), Deck.Vfx.CardFlipbook.Columns, Deck.Vfx.CardFlipbook.Rows, 12, 12f, cx, ground - h * 0.5f, w, h, 0f);
            card.name = id;
            if (open)
            {
                Image hit = Img(card, "__aucun", "Clic");
                hit.sprite = null;
                hit.color = new Color(0, 0, 0, 0);
                Local(hit.rectTransform, 0, 0, w, h);
                MakeClickable(hit, click);
                HoverLift.Add(hit, card, new Vector2(0f, -12f));
            }
            else
            {
                var cg = card.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = id == "taupe" ? 0.75f : 0.6f;
            }
            Image p = Img(_phase, large ? "pancarte_large" : "pancarte", "Pancarte " + sign);
            Place(p.rectTransform, cx, 302, large ? 432 : 276, 90);
            if (p.sprite == null) { p.color = UiKit.Cream; UiKit.InkOutline(p.gameObject, 4f); }
            TextMeshProUGUI t = Txt(p.rectTransform, sign, 23, UiKit.Ink, true, TextAlignmentOptions.Center, 5);
            Local(t.rectTransform, 0, -6, large ? 400 : 250, 40);
            t.enableAutoSizing = true; t.fontSizeMin = 14; t.fontSizeMax = 23;
            if (offered)
            {
                // L'étiquette porte déjà le mot « offert » dans son dessin : pas de texte par-dessus (il s'écrivait deux fois, décalé).
                // Posée au-dessus du bout droit de la pancarte, sans la toucher (retour des bêta-testeurs du 9 déc. : elle chevauchait « … CARTE »).
                Image tag = Img(_phase, "etiquette_offert", "Offert");
                Place(tag.rectTransform, cx + (large ? 216f : 138f) - 52f, 302f - 45f - 26f, 96, 41);
                tag.rectTransform.localEulerAngles = new Vector3(0, 0, -4f);
                if (tag.sprite == null)
                {
                    tag.color = UiKit.Ochre;
                    TextMeshProUGUI tt = Txt(tag.rectTransform, "offert", 18, UiKit.Ink, true);
                    Local(tt.rectTransform, 2, -2, 90, 30);
                }
            }
            TextMeshProUGUI l = Txt(_phase, line, 22, UiKit.Ink, false);
            Place(l.rectTransform, cx, 852, 420, 34);
        }

        private void HotelOverlay(string title, float ribbonW)
        {
            PaperVeil(_phase, 0.93f, 66f);
            Image rib = Img(_phase, "ruban_titre", "Ruban");
            Place(rib.rectTransform, 960, 132, ribbonW, 84);
            if (rib.sprite == null) rib.color = UiKit.Cream;
            TextMeshProUGUI t = Txt(rib.rectTransform, title, 32, UiKit.Ink, true, TextAlignmentOptions.Center, 8);
            Local(t.rectTransform, 0, -2, ribbonW - 140, 56);
            t.enableAutoSizing = true; t.fontSizeMin = 18; t.fontSizeMax = 32;
            Image back = Img(_phase, "languette_retour", "Retour");
            Place(back.rectTransform, 95 - 10, 950, 190, 120);
            if (back.sprite == null) back.color = UiKit.Red;
            MakeClickable(back, HotelBack);
            HoverLift.Add(back, back.rectTransform, new Vector2(8f, 0f));
        }

        /// <summary>Captures : 0 la scène, 1 le comptoir, 2 l'amélioration (avec la première carte améliorable choisie).</summary>
        public void DebugHotel(int view)
        {
            _hotelView = view;
            _pendingBuy = -1;
            F.FlowView f = Flow;
            _upPick = view == 2 && f != null ? f.deck.Where(c => c.upgradable).Select(c => c.index).DefaultIfEmpty(-1).First() : -1;
            Redraw();
        }

        private void HotelBack()
        {
            if (_pendingBuy >= 0) { _pendingBuy = -1; _hotelView = 1; }
            else _hotelView = 0;
            _upPick = -1;
            Redraw();
        }

        /// <summary>Échap dans l'hôtel : du comptoir ou de l'amélioration, on revient à la scène.</summary>
        private bool EscapeScreen()
        {
            F.FlowView f = Flow;
            if (f == null || (F.FlowPhase)f.phase != F.FlowPhase.Hotel || _hotelView == 0 || _popupOpen) return false;
            HotelBack();
            return true;
        }

        private RectTransform Face(F.CardV c, float cx, float cy, float w, bool upgraded, out Image frame, out Image glow)
        {
            RectTransform face = BuildFace(_phase, "Carte " + c.name, c.classId, FlowType(c.kind), c.glyph,
                upgraded ? c.upName : c.name, upgraded ? c.upText : c.text, upgraded ? c.upCost : c.cost, out frame, out glow, out _, c.id, c);
            Place(face, cx, cy, FaceW, FaceH);
            float s = w / FaceW;
            face.localScale = new Vector3(s, s, 1f);
            return face;
        }

        private void PriceTag(float cx, float cy, int price, bool ok, bool sold)
        {
            Image tag = Img(_phase, ok && !sold ? "etiquette_prix_ok" : "etiquette_prix_grise", "Prix");
            Place(tag.rectTransform, cx, cy, 112, 49);
            if (tag.sprite == null) tag.color = ok ? UiKit.Ochre : new Color(0.7f, 0.68f, 0.64f);
            TextMeshProUGUI t = Txt(tag.rectTransform, sold ? "vendu" : price.ToString(), sold ? 19 : 25, UiKit.Ink, true);
            Local(t.rectTransform, -8, 0, 90, 40);
        }

        private void DrawCounter(F.FlowView f)
        {
            F.HotelV ho = f.hotel;
            if (_pendingBuy >= 0) { DrawDeckPick(f, "QUELLE CARTE ?", c => true, c => { int item = _pendingBuy; _pendingBuy = -1; _hotelView = 1; PlayFlow(FK.Buy, item, c.index); }); return; }
            HotelOverlay("LE COMPTOIR", 560);
            var cards = ho.shop.Where(s => s.kind == "carte").ToList();
            var bin = ho.shop.Where(s => s.kind == "retrait").ToList();
            var stamps = ho.shop.Where(s => s.kind != "carte" && s.kind != "retrait" && s.kind != "fiole" && s.kind != "soin").ToList();
            var nights = ho.shop.Where(s => s.kind == "soin").ToList();
            var flasks = ho.shop.Where(s => s.kind == "fiole").ToList();
            var arrivals = new List<(RectTransform, float, string, string)>();
            for (int i = 0; i < cards.Count && i < 4; i++)
            {
                F.ShopItemV it = cards[i];
                float cx = 330f + 110f + i * 270f, cy = 236f + 172f;
                bool ok = it.price <= f.gold;
                RectTransform face = Face(it.card, cx, cy, 220f, false, out Image frame, out Image glow);
                if (it.sold)
                {
                    var cg = face.gameObject.AddComponent<CanvasGroup>();
                    cg.alpha = 0.35f;
                }
                else
                {
                    F.ShopItemV item = it;
                    if (ok) MakeClickable(frame, () => BuyItem(item));
                    _hoverables.Add((face, 220f / FaceW, glow));
                }
                if (!it.sold) arrivals.Add((face, 220f / FaceW, it.card.rarity, it.card.id + "#" + i));
                PriceTag(cx + 6f, 622f, it.price, ok, it.sold);
            }
            ArriveCards("comptoir|" + string.Join(",", cards.Select(c => c.card.id)), arrivals);
            float[,] spots = { { 1500, 330 }, { 1680, 330 }, { 1770, 560 }, { 1410, 560 } };
            for (int i = 0; i < stamps.Count && i < 4; i++)
            {
                F.ShopItemV it = stamps[i];
                float cx = spots[i, 0], cy = spots[i, 1];
                bool ok = it.price <= f.gold;
                Image st = Img(_phase, "tampon_mention", "Tampon " + it.name);
                Place(st.rectTransform, cx, cy, 140, 140);
                if (it.secret) st.color = UiKit.Hex(0x8f8a99);
                if (it.sold) st.color = new Color(1, 1, 1, 0.35f);
                string word = it.name;
                string pre = "";
                if (word.ToLowerInvariant().StartsWith("mention ")) { pre = "mention"; word = word.Substring(8); }
                TextMeshProUGUI a = Txt(st.rectTransform, pre, 17, UiKit.Red, false);
                Local(a.rectTransform, 0, -24, 110, 24);
                TextMeshProUGUI b = Txt(st.rectTransform, Caps(word), 19, UiKit.Red, true);
                Local(b.rectTransform, 0, pre.Length > 0 ? 4 : 0, 112, 30);
                b.enableAutoSizing = true; b.fontSizeMin = 11; b.fontSizeMax = 19;
                if (!it.sold && ok) { F.ShopItemV item = it; MakeClickable(st, () => BuyItem(item)); HoverLift.Add(st, st.rectTransform, new Vector2(0f, -6f)); }
                PriceTag(cx + 6f, cy + 98f, it.price, ok, it.sold);
            }
            DrawShopFioles(f, flasks, stamps.Count);
            if (nights.Count > 0) DrawNight(f, nights[0]);
            if (bin.Count > 0)
            {
                F.ShopItemV it = bin[0];
                bool ok = it.price <= f.gold;
                Image c = Img(_phase, "corbeille", "Corbeille");
                Place(c.rectTransform, 1590, 555, 112, 121);
                if (it.sold) c.color = new Color(1, 1, 1, 0.35f);
                TextMeshProUGUI a = Txt(c.rectTransform, "OUBLIER", 17, UiKit.Ink, true);
                Local(a.rectTransform, 0, -14, 110, 24);
                TextMeshProUGUI b = Txt(c.rectTransform, "une carte", 15, UiKit.Ink, false);
                Local(b.rectTransform, 0, 12, 110, 22);
                if (!it.sold && ok) { F.ShopItemV item = it; MakeClickable(c, () => BuyItem(item)); HoverLift.Add(c, c.rectTransform, new Vector2(0f, -6f)); }
                PriceTag(1596, 652, it.price, ok, it.sold);
            }
            TextMeshProUGUI h1 = Txt(_phase, "Étiquette grise : il te manque des pièces.", 21, UiKit.Ink, false);
            Place(h1.rectTransform, 960, 717, 1000, 32);
            TextMeshProUGUI h2 = Txt(_phase, "Survole un article pour le lire en grand. Clique pour acheter.", 21, UiKit.Ink, false);
            Place(h2.rectTransform, 960, 753, 1000, 32);
            if (stamps.Count > 0 || bin.Count > 0)
            {
                string desc = string.Join("   ·   ", nights.Concat(stamps).Concat(bin).Concat(flasks).Where(s => !s.sold).Select(s => s.name + " : " + s.text));
                TextMeshProUGUI d = Txt(_phase, desc, 17, UiKit.Muted, false);
                Place(d.rectTransform, 960, 810, 1500, 58); // deux lignes au plus : la ligne seule sortait de l'écran des deux côtés
                d.color = UiKit.Hex(0x6f6559);
                d.enableAutoSizing = true; d.fontSizeMin = 11; d.fontSizeMax = 17; d.textWrappingMode = TextWrappingModes.Normal;
            }
        }

        /// <summary>
        /// « Une nuit de plus » (demande de Loïc du 9 déc. : « pouvoir payer le Carole Hotel pour se soigner ») : la clé de la chambre,
        /// à gauche des cartes du comptoir, avec les PV qu'elle rend et son prix. Grisée si l'on a déjà tous ses PV ou trop peu de pièces.
        /// </summary>
        private void DrawNight(F.FlowView f, F.ShopItemV it)
        {
            const float cx = 190f, cy = 380f;
            bool ok = it.price <= f.gold && !it.full;
            Image key = Img(_phase, "cle_chambre", "Une nuit de plus");
            Place(key.rectTransform, cx, cy, 160, 160);
            if (key.sprite == null) key.color = UiKit.Ochre;
            if (it.sold || !ok) key.color = new Color(1f, 1f, 1f, it.sold ? 0.35f : 0.55f);
            TextMeshProUGUI nm = Txt(_phase, "UNE NUIT DE PLUS", 19, UiKit.Ink, true, TextAlignmentOptions.Center, 1);
            Place(nm.rectTransform, cx, cy + 100f, 250f, 26f);
            nm.enableAutoSizing = true; nm.fontSizeMin = 12; nm.fontSizeMax = 19;
            TextMeshProUGUI pv = Txt(_phase, it.full && !it.sold ? "tu as tous tes PV" : "+" + it.heal + " PV", it.full && !it.sold ? 18 : 28, it.full && !it.sold ? UiKit.Muted : UiKit.Green, !it.full || it.sold, TextAlignmentOptions.Center);
            Place(pv.rectTransform, cx, cy + 134f, 250f, 34f);
            if (!it.sold && ok) { F.ShopItemV item = it; MakeClickable(key, () => BuyItem(item)); HoverLift.Add(key, key.rectTransform, new Vector2(0f, -6f)); }
            TipOnText(key.rectTransform, "Une nuit de plus", it.text);
            PriceTag(cx + 6f, 622f, it.price, it.price <= f.gold, it.sold);
        }

        private void BuyItem(F.ShopItemV item)
        {
            if (item.needsCard) { _pendingBuy = item.index; Redraw(); return; }
            PlayFlow(FK.Buy, item.index);
        }

        private void DrawUpgrade(F.FlowView f)
        {
            if (DrawUpgradeAnim(f)) return;
            DrawDeckPick(f, "UNE AMÉLIORATION OFFERTE", c => c.upgradable, c => { _upPick = c.index; Redraw(); });
            F.CardV pick = _upPick >= 0 ? f.deck.FirstOrDefault(c => c.index == _upPick) : null;
            if (pick == null || !pick.upgradable)
            {
                TextMeshProUGUI hint = Txt(_phase, "Clique la carte à améliorer.", 22, UiKit.Ink, false);
                Place(hint.rectTransform, 683, f.deck.Count(c => c.upgradable) > 12 ? 960 : 809, 800, 34);
                return;
            }
            Face(pick, 1260f + 115f, 250f + 180f, 230f, false, out _, out _);
            Face(pick, 1610f + 115f, 250f + 180f, 230f, true, out _, out _);
            Image arrow = Img(_phase, "fleche_suite", "Flèche");
            Place(arrow.rectTransform, 1547, 430, 96, 35);
            arrow.color = Color.white;
            TextMeshProUGUI a = Txt(_phase, "avant", 22, UiKit.Ink, false);
            Place(a.rectTransform, 1375, 638, 200, 32);
            TextMeshProUGUI b = Txt(_phase, "après", 22, UiKit.Hex(0x9a6a10), false);
            Place(b.rectTransform, 1725, 638, 200, 32);
            int idx = pick.index;
            KitButton(_phase, "bouton_jaune", "AMÉLIORER", 1550, 738, 300, 76, 30, UiKit.Ink, () => StartUpgrade(idx));
        }

        /// <summary>Le deck en grille (largeur 160, 6 par rangée, pas de 178 x 290 à partir de (150, 214)).</summary>
        private void DrawDeckPick(F.FlowView f, string title, System.Func<F.CardV, bool> allowed, System.Action<F.CardV> click)
        {
            HotelOverlay(title, title.Length > 16 ? 800 : 560);
            var cards = f.deck.Where(allowed).Take(18).ToList();
            bool small = cards.Count > 12; // trois rangées : un peu plus petites, pour garder le bas libre
            float cw = small ? 140f : 160f, sx = small ? 158f : 178f, sy = small ? 246f : 290f, top = small ? 200f : 214f;
            for (int i = 0; i < cards.Count; i++)
            {
                F.CardV c = cards[i];
                float cx = 150f + cw * 0.5f + (i % 6) * sx, cy = top + cw * 0.78f + (i / 6) * sy;
                RectTransform face = Face(c, cx, cy, cw, false, out Image frame, out Image glow);
                bool sel = c.index == _upPick;
                if (sel)
                {
                    Image ring = Img(_phase, "__aucun", "Choisie");
                    ring.sprite = null;
                    ring.color = UiKit.Ochre;
                    Place(ring.rectTransform, cx, cy, cw + 22f, cw * 1.5625f + 20f);
                    ring.transform.SetSiblingIndex(face.GetSiblingIndex());
                }
                MakeClickable(frame, () => click(c));
                _hoverables.Add((face, cw / FaceW, glow));
            }
        }
    }
}
