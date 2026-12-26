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
        private int _hotelView;          // 0 la scène, 1 le comptoir, 2 l'amélioration, 3 le Manchot (CombatScreen.Slot.cs), 4 la chambre du Diable (CombatScreen.Devil.cs), 5 la Suite de Napoléon (CombatScreen.Suite.cs)
        private int _upPick = -1;        // carte choisie dans l'amélioration (index du deck)
        private bool _hotelArrived;
        private float _hotelArriveAt;

        private void DrawHotelV2(PlayerView v, F.FlowView f)
        {
            F.HotelV ho = f.hotel;
            if (ho.ready) { _hotelView = 0; _pendingBuy = -1; TrimReset(); }
            if (_pendingBuy >= 0 && _hotelView == 0) _hotelView = 1;
            PaperBack(_phase, "fond_hotel");
            // Le hall (9 déc., Loïc : « plus d'éléments qui font penser qu'on est dans un hôtel ») : couloir, moquette, tableau des clés.
            // Sans les images du hall (Resources/Decors/hall_carole), l'ancien écran reste tel quel.
            bool hall = SceneBack(_phase, "hall_carole");
            if (hall) HallToys();
            // la porte 145 et son Diable, sur le mur à gauche du couloir : avant les héros, qui passent devant (CombatScreen.Devil.cs) ;
            // avant lui, tout au bout du couloir, la double porte dorée de la Suite présidentielle (CombatScreen.Suite.cs) : la bulle du Diable passe devant
            // le casier « COURRIER », au mur entre le portrait et le tableau des clés : l'enveloppe (CombatScreen.Envelope.cs)
            if (hall && _hotelView == 0) { SuiteHall(f); DevilHall(f); EnvelopeHall(f); }
            Image sign = Img(_phase, hall ? "hotel_enseigne_neon" : "hotel_enseigne", "Enseigne");
            if (hall && sign.sprite != null)
            {
                Place(sign.rectTransform, 960, 125, 560, 150); sign.color = Color.white;
                // un jouet : un clic, et l'enseigne grésille
                ToyHit(sign, "enseigne", "neon", 0.35f);
                ToyAnim(sign.rectTransform, sign, "enseigne", ToyMove.Flicker);
            }
            else
            {
                Place(sign.rectTransform, 960, 138, 476, 110);
                if (sign.sprite == null) sign.color = UiKit.Cream;
            }

            if (!_hotelArrived) { _hotelArrived = true; _hotelArriveAt = Now; _arrived.Clear(); if (ho.healed.Any(x => x > 0)) Sfx.Play("soin", 1f, 1f, WalkInTime); WalkInSteps(); }
            HotelHeroes(v, f, hall);

            bool upOpen = ho.action < 0 && !ho.ready;
            bool shopOpen = !ho.ready;
            System.Action goUp = () => { _hotelView = 2; _upPick = -1; Redraw(); };
            System.Action goShop = () => { _hotelView = 1; Redraw(); };
            Shopkeeper(f, "taupe", 1000f, upOpen, "AMÉLIORER UNE CARTE", true, upOpen, ho.action < 0 ? "« Tu as dormi. »" : "« C'est fait. »", goUp, hall);
            Shopkeeper(f, "colporteur", 1400f, shopOpen, "LE COMPTOIR", false, false, "« Tout a un prix. »", goShop, hall);
            if (hall)
            {
                HotelDesk(upOpen, ho.action >= 0, shopOpen, goUp, goShop);
                // la sonnette, sur le comptoir, entre la Taupe et Salem (Loïc, 9 déc. : « elle fait cling et s'anime »)
                Image bell = ToyPiece(_phase, "jouet_sonnette", 1296, 620, 100, 62, 0.5f, 58f / 62f);
                if (bell != null) { ToyHit(bell, "sonnette", "sonnette", 0.8f); ToyAnim(bell.rectTransform, null, "sonnette", ToyMove.Squash); }
                // le Manchot, la machine à sous, debout contre le mur à droite de Salem (CombatScreen.Slot.cs, SlotHall)
                if (_hotelView == 0) SlotHall(f);
                else if (f.hotel.slot != null && f.hotel.slot.open) SlotTrack(f);
            }

            if (hall)
            {
                // le mot sous la languette, sur un petit carton : on le lit sur la moquette
                Image tag = Img(_phase, "carton_note", "Carton repartir");
                Place(tag.rectTransform, 1846, 1028, 150, 40);
            }
            // prêt à repartir, tant que les autres traînent : la même languette annule (retour des bêta-testeurs de la bêta 9 : « sinon on est lock »)
            bool leaving = ho.ready;
            SuiteTab(_phase, leaving ? "prêt · annuler" : "repartir", () => { _hotelView = 0; _pendingBuy = -1; PlayFlow(FK.HotelReady, leaving ? 0 : -1); }, false, false);

            if (_hotelView == 1) DrawCounter(f);
            else if (_hotelView == 2) DrawUpgrade(f);
            else if (_hotelView == 3) DrawSlot(f);
            else if (_hotelView == 4) DrawDevil(f);
            else if (_hotelView == 5) DrawSuite(f);
            else if (_hotelView == 6) DrawEnvelope(v, f);
        }

        /// <summary>Les héros de la table, aux mêmes places qu'au combat, posés sur le sol de l'hôtel ; « +16 PV » monte au-dessus à l'arrivée.</summary>
        private void HotelHeroes(PlayerView v, F.FlowView f, bool hall = false)
        {
            const float ground = 812f;
            var others = f.seats.Where(s => s.player != v.playerId).OrderBy(s => s.player).ToList();
            var list = new List<(F.SeatV s, float left, float w)>();
            // mêmes places qu'au combat (SyncUnits) : aucune carte n'en recouvre une autre
            int no = Mathf.Min(others.Count, 3);
            for (int i = 0; i < no; i++) list.Add((others[i], 428f - (no - 1 - i) * 188f, 172f));
            F.SeatV mine = f.seats.FirstOrDefault(s => s.player == v.playerId);
            if (mine != null) list.Add((mine, 630f, 232f));
            int order = 0;
            foreach (var (s, left, w) in list.OrderByDescending(q => q.left))
            {
                float h = w * 1.5625f, cx = left + w * 0.5f;
                Texture2D flip = s.fez ? (FlipNamed(s.classId + "_fez") ?? FlipNamed(s.classId)) : FlipNamed(s.classId);
                RectTransform card = BigCard(_phase, flip, Deck.Vfx.CardFlipbook.Columns, Deck.Vfx.CardFlipbook.Rows, 12, 12f, cx, ground - h * 0.5f, w, h, 0f);
                card.name = "Héros " + s.name;
                Transform shade = card.Find("Ombre");
                if (shade != null) shade.gameObject.SetActive(false);
                RectTransform holder = UiKit.Rect("Vie de " + s.name, _phase);
                Place(holder, cx, 836f, w * 0.9f, 30f);
                Bar(holder, 0, 0, w * 0.9f, 30f, out Image fill, out TextMeshProUGUI label);
                fill.fillAmount = Mathf.Clamp01(s.hp / (float)Mathf.Max(1, s.maxHp));
                label.text = s.hp + "/" + s.maxHp; label.fontSize = 21f;
                // chiffres clairs sur le rouge, vide de la barre en sombre : lisible partout (comme sous les cartes au combat)
                label.color = UiKit.Cream;
                Image trough = holder.GetComponentInChildren<Image>();
                if (trough != null) trough.color = new Color(0.27f, 0.25f, 0.3f, 1f);
                // L'entrée (Loïc, 9 déc. : « on voit les cartes se déplacer, elles gigotent sur leurs coins inférieurs, de la gauche hors cadre vers leur place »).
                // Le plus à droite entre le premier ; la barre de vie n'apparaît qu'une fois la carte posée.
                string toy = "heros" + s.player;
                WalkIn(card, cx, ground - h * 0.5f, w, h, _hotelArriveAt + order * 0.16f, holder, toy);
                ToyZoneIn(card, toy, w, h, "carte_pioche", 0.5f);
                order++;
                int heal = s.player >= 0 && s.player < f.hotel.healed.Count ? f.hotel.healed[s.player] : 0; // ce que CE héros a vraiment regagné
                if (heal > 0 && s.hp > 0 && Now - _hotelArriveAt < WalkInTime + 3f)
                {
                    TextMeshProUGUI up = Txt(_phase, "+" + heal + " PV", w > 200f ? 40 : 30, hall ? UiKit.Hex(0x8fe09a) : UiKit.Green, true, TextAlignmentOptions.Center, 1);
                    if (hall) InkHalo.Add(up, 3f, UiKit.Ink);
                    float y0 = ground - h - 40f, start = _hotelArriveAt + WalkInTime;
                    Place(up.rectTransform, cx, y0, w, 56);
                    RectTransform rt = up.rectTransform;
                    up.alpha = 0f;
                    _mapAnim.Add((now, st) =>
                    {
                        if (rt == null) return;
                        if (now < start) { up.alpha = 0f; return; }
                        float k = Mathf.Clamp01((now - start) / 2.4f);
                        rt.anchoredPosition = new Vector2(cx, -(y0 - 40f * Mathf.Sqrt(k)));
                        up.alpha = k < 0.75f ? 1f : 1f - (k - 0.75f) / 0.25f;
                    });
                }
            }
        }

        private void Shopkeeper(F.FlowView f, string id, float left, bool open, string sign, bool large, bool offered, string line, System.Action click, bool desk = false)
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
            if (desk) return; // dans le hall, la pancarte, l'étiquette et la réplique sont sur la réception (HotelDesk)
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

        /// <summary>
        /// La réception du Carole (9 déc.) : le comptoir passe DEVANT la Taupe et Salem (ils sont derrière), leurs pancartes deviennent
        /// deux plaques de laiton vissées dessus, leurs répliques deux petits cartons posés sur le plateau. Les cartes restent les boutons ; les plaques aussi.
        /// Maquette : /mnt/project-files/menus/maquette-carole-hotel-hall-2.png. Pièces : Docs/maquette-vfx/lieuxkit.js.
        /// </summary>
        private void HotelDesk(bool upOpen, bool upDone, bool shopOpen, System.Action up, System.Action shop)
        {
            Image desk = Img(_phase, "hotel_reception", "Réception");
            Place(desk.rectTransform, 1360, 740, 880, 240);
            if (desk.sprite == null) desk.color = UiKit.Hex(0x3a2b2c); else desk.color = Color.white;
            DeskPlaque(1145f, 768f, 360f, "AMÉLIORER UNE CARTE", upDone ? "c'est fait" : "offert, une fois", upOpen, up);
            DeskPlaque(1545f, 768f, 330f, "LE BAZAR DE SALEM", "cartes, fioles, repos", shopOpen, shop);
            DeskNote(1066f, 650f, upDone ? "« C'est fait. »" : "« Tu as dormi. »", 3f);
            DeskNote(1612f, 650f, "« Tout a un prix. »", -2.5f);
        }

        private void DeskPlaque(float cx, float cy, float w, string label, string sub, bool open, System.Action click)
        {
            Image p = Img(_phase, "plaque_laiton", "Plaque " + label);
            Place(p.rectTransform, cx, cy, w + 20f, 96f);
            if (p.sprite == null) { p.color = UiKit.Ochre; UiKit.InkOutline(p.gameObject, 4f); } else p.color = Color.white;
            TextMeshProUGUI t = Txt(p.rectTransform, label, 22, UiKit.Ink, true, TextAlignmentOptions.Center, 3);
            Local(t.rectTransform, 0, -14, w - 44f, 32);
            t.enableAutoSizing = true; t.fontSizeMin = 14; t.fontSizeMax = 24;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            TextMeshProUGUI u = Txt(p.rectTransform, sub, 20, UiKit.Ink, false);
            Local(u.rectTransform, 0, 18, w - 44f, 28);
            u.enableAutoSizing = true; u.fontSizeMin = 14; u.fontSizeMax = 20;
            u.textWrappingMode = TextWrappingModes.NoWrap;
            if (open)
            {
                MakeClickable(p, click);
                HoverLift.Add(p, p.rectTransform, new Vector2(0f, -4f));
            }
            else
            {
                var cg = p.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = 0.7f;
            }
        }

        private void DeskNote(float cx, float cy, string line, float tilt)
        {
            Image n = Img(_phase, "carton_note", "Carton " + line);
            Place(n.rectTransform, cx, cy, 236, 52);
            n.rectTransform.localEulerAngles = new Vector3(0, 0, tilt);
            if (n.sprite != null) n.color = Color.white;
            TextMeshProUGUI t = Txt(n.rectTransform, line, 21, UiKit.Ink, false);
            Local(t.rectTransform, 0, 0, 210, 32);
            t.fontStyle = FontStyles.Italic;
            t.enableAutoSizing = true; t.fontSizeMin = 14; t.fontSizeMax = 21;
            t.textWrappingMode = TextWrappingModes.NoWrap;
        }

        /// <summary>Vrai quand l'écran d'achat est posé sur le décor du bazar de Salem (bazarfond.js) : les places et les couleurs changent avec lui.</summary>
        private bool _bazar;

        private void HotelOverlay(string title, float ribbonW, string decor = null, int hue = 0, float raysX = 960f)
        {
            _bazar = decor != null && SceneBack(_phase, decor);
            if (_bazar)
            {
                // Salem, assis sur son armoire : un jouet (un clic, il saute et il miaule). Posé 16 px plus à droite que sa découpe
                // (x 1700) : il touchait le bout de la plaque « MENTIONS · FIOLES · OUBLI » (qui finit à x 1702), il a maintenant de l'air.
                Image cat = ToyPiece(_phase, "jouet_salem", 1716, 72, 140, 224, 50f / 140f, 118f / 224f);
                if (cat != null) { ToyHit(cat, "salem", "miaou", 0.6f); ToyAnim(cat.rectTransform, null, "salem", ToyMove.Hop); }
            }
            if (decor == null) Workshop(hue, raysX);
            else if (!_bazar) PaperVeil(_phase, 0.965f, 66f); // 0,93 avant : sur le parchemin clair, le hall se lisait encore sous les cartes
            HotelSign(title, ribbonW);
        }

        /// <summary>Le titre d'une page de l'hôtel sur son ruban ocre, dans l'écriture gothique, et la languette rouge du retour en bas à gauche.</summary>
        private Image HotelSign(string title, float w)
        {
            Image rib = Img(_phase, "ruban_titre", "Ruban");
            rib.raycastTarget = false;
            rib.color = rib.sprite == null ? UiKit.Cream : UiKit.Hex(0xe0ac35);
            Place(rib.rectTransform, 960f, 134f, w, 90f);
            TextMeshProUGUI t = Txt(rib.rectTransform, title, 42, UiKit.Ink, true, TextAlignmentOptions.Center);
            Gothic(t, title);
            Local(t.rectTransform, 0f, 1f, w - 140f, 60f);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.enableAutoSizing = true; t.fontSizeMin = 20; t.fontSizeMax = 42;
            Image back = Img(_phase, "languette_retour", "Retour");
            Place(back.rectTransform, 85f, 950f, 190f, 120f);
            if (back.sprite == null) back.color = UiKit.Red;
            MakeClickable(back, HotelBack);
            HoverLift.Add(back, back.rectTransform, new Vector2(8f, 0f));
            return back;
        }

        /// <summary>Captures : 0 la scène, 1 le comptoir, 2 l'amélioration (avec la première carte améliorable choisie).</summary>
        public void DebugHotel(int view)
        {
            _hotelView = view;
            _pendingBuy = -1;
            TrimReset();
            F.FlowView f = Flow;
            _upPick = view == 2 && f != null ? f.deck.Where(c => c.upgradable).Select(c => c.index).DefaultIfEmpty(-1).First() : -1;
            Redraw();
        }

        private void HotelBack()
        {
            if (_trimItem >= 0) { TrimReset(); _hotelView = 1; } // l'écran du Grand Oubli se referme : retour au bazar
            else if (_pendingBuy >= 0) { _pendingBuy = -1; _hotelView = 1; }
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
            if (_trimItem >= 0 && DrawTrim(f)) return; // le Grand Oubli : le choix des 20 cartes (CombatScreen.GrandOubli.cs)
            if (_pendingBuy >= 0)
            {
                // On dit ce que l'on est en train de faire, et l'on ne montre que les cartes qui peuvent le recevoir (12 décembre : « pas clair »).
                F.ShopItemV buying = ho.shop.FirstOrDefault(s => s.index == _pendingBuy);
                bool stamp = buying != null && buying.kind == "mention";
                string word = stamp ? MentionWord(buying.name) : "";
                float top = DrawDeckPick(f, stamp ? "TAMPONNER « " + Caps(word) + " » SUR QUELLE CARTE ?" : "QUELLE CARTE OUBLIER ?",
                    c => !stamp || MentionMayFit(buying.id, c),
                    c => { int item = _pendingBuy; _pendingBuy = -1; _hotelView = 1; PlayFlow(FK.Buy, item, c.index); }, stamp ? 1 : 2);
                if (stamp)
                {
                    TextMeshProUGUI why = Txt(_phase, buying.text + "   ·   " + MentionWho(buying.id) + " Une seule mention par carte.", 19, UiKit.Cream, false);
                    // entre le bas de la bannière (y 168) et le haut de la première rangée de cartes : à y 192, elle touchait les cartes (PC, 13 décembre)
                    float gap = Mathf.Max(38f, top - 168f);
                    Place(why.rectTransform, 960, 163f + gap * 0.5f, 1500, gap * 0.6f);
                    why.enableAutoSizing = true; why.fontSizeMin = 13; why.fontSizeMax = Mathf.Clamp(gap * 0.4f, 18f, 26f);
                }
                return;
            }
            HotelOverlay("LE BAZAR DE SALEM", 640, "bazar_salem");
            if (_bazar)
            {
                // l'enseigne de l'armoire : la plaque est dans le décor (bazarfond.js, x 1408 à 1702), les mots sont écrits ici pour changer de langue
                TextMeshProUGUI sign = Txt(_phase, "MENTIONS · FIOLES · OUBLI", 15, UiKit.Ink, true);
                Place(sign.rectTransform, 1555f, 197f, 236f, 26f);
                sign.enableAutoSizing = true; sign.fontSizeMin = 9; sign.fontSizeMax = 15; sign.textWrappingMode = TextWrappingModes.NoWrap; sign.raycastTarget = false;
            }
            _shopSpots.Clear();
            var cards = ho.shop.Where(s => s.kind == "carte").ToList();
            var bin = ho.shop.Where(s => s.kind == "retrait").ToList();
            var stamps = ho.shop.Where(s => s.kind != "carte" && s.kind != "retrait" && s.kind != "fiole" && s.kind != "soin" && s.kind != "grand_oubli").ToList();
            var trims = ho.shop.Where(s => s.kind == "grand_oubli").ToList();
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
                ShopZone(it, cx, 446f, 236f, 412f);
            }
            ArriveCards("comptoir|" + string.Join(",", cards.Select(c => c.card.id)), arrivals);
            DebugTrimArticle = "";
            if (trims.Count > 0) TrimArticle(f, trims[0], Mathf.Min(cards.Count, 4));
            // Au bazar : l'armoire de droite, deux colonnes (x 1500 et 1700), trois planches (articles à y 280, 470, 660 ; étiquettes à y + 118).
            float[,] spots = _bazar ? new float[,] { { 1500, 280 }, { 1700, 280 }, { 1500, 470 }, { 1700, 470 } } : new float[,] { { 1500, 330 }, { 1680, 330 }, { 1770, 560 }, { 1410, 560 } };
            // Les mentions : une fiche par planche de l'armoire, toute la largeur (CombatScreen.HotelV2.cs, MentionSlip). Sans le dessin
            // de la fiche (Resources/Ui/fiche_mention), les anciens tampons ronds restent.
            int rows = 0;
            DebugMentionSlips = 0;
            if (_bazar && _art != null && _art.Ui("fiche_mention") != null)
            {
                foreach (F.ShopItemV it in stamps.Where(x => x.kind == "mention").Take(2)) { MentionSlip(f, it, 1605f, 282f + rows * 190f); rows++; }
                stamps = stamps.Where(x => x.kind != "mention").ToList();
            }
            int used = rows * 2;
            for (int i = 0; i < stamps.Count && i + used < 4; i++)
            {
                F.ShopItemV it = stamps[i];
                float cx = spots[i + used, 0], cy = spots[i + used, 1];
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
                Local(b.rectTransform, 0, pre.Length > 0 ? 4 : 0, 92, 30); // dans l'anneau du sceau (« BROUILLONNE » en sortait)
                b.enableAutoSizing = true; b.fontSizeMin = 9; b.fontSizeMax = 19;
                if (!it.sold && ok) { F.ShopItemV item = it; MakeClickable(st, () => BuyItem(item)); HoverLift.Add(st, st.rectTransform, new Vector2(0f, -6f)); }
                PriceTag(cx + 6f, cy + (_bazar ? 118f : 98f), it.price, ok, it.sold);
                ShopZone(it, cx, cy + 35f, 160f, 214f);
            }
            DrawShopFioles(f, flasks, used + stamps.Count);
            if (nights.Count > 0) DrawNight(f, nights[0]);
            if (bin.Count > 0)
            {
                F.ShopItemV it = bin[0];
                bool ok = it.price <= f.gold;
                Image c = Img(_phase, "corbeille", "Corbeille");
                Place(c.rectTransform, _bazar ? 1600 : 1590, _bazar ? 666 : 555, 112, 121);
                if (it.sold) c.color = new Color(1, 1, 1, 0.35f);
                if (_bazar)
                {
                    // sur le meuble sombre du bazar, les bords du mot sortaient de la corbeille et ne se lisaient plus : une étiquette claire dessous
                    Image lab = Img(c.rectTransform, "carton_note", "Étiquette");
                    if (lab.sprite == null) lab.color = UiKit.Cream;
                    Local(lab.rectTransform, 0, -1, 146, 80); // le carton a des marges vides : plus grand, ses bords passent autour des deux lignes (vu le 11 déc.)
                }
                TextMeshProUGUI a = Txt(c.rectTransform, "OUBLIER", 17, UiKit.Ink, true);
                Local(a.rectTransform, 0, -14, 110, 24);
                TextMeshProUGUI b = Txt(c.rectTransform, "une carte", 15, UiKit.Ink, false);
                Local(b.rectTransform, 0, 12, 110, 22);
                if (!it.sold && ok) { F.ShopItemV item = it; MakeClickable(c, () => BuyItem(item)); HoverLift.Add(c, c.rectTransform, new Vector2(0f, -6f)); }
                PriceTag(_bazar ? 1606 : 1596, _bazar ? 778 : 652, it.price, ok, it.sold);
                ShopZone(it, _bazar ? 1600f : 1590f, _bazar ? 704f : 588f, 146f, 200f);
            }
            DrawShopCounter(f); // le carton sous la vitrine : l'article survolé, en grand (CombatScreen.ShopCounter.cs)
        }

        /// <summary>Tests : le nombre de fiches de mention posées dans l'armoire du bazar.</summary>
        public int DebugMentionSlips;

        /// <summary>« Mention « Vorace » » : le mot seul.</summary>
        private static string MentionWord(string name)
        {
            string w = name ?? "";
            if (w.ToLowerInvariant().StartsWith("mention ")) w = w.Substring(8);
            return w.Trim(' ', '«', '»', '\u00a0', '\u202f');
        }

        /// <summary>Sur quelles cartes la mention se pose, en une phrase (règle : ArcanaRun.MentionFits).</summary>
        private static string MentionWho(string id)
        {
            switch (id)
            {
                case "vive": return "Sur une carte qui coûte 2 ou plus.";
                case "lourde": return "Sur une carte qui fait des dégâts ou donne de l'Armure.";
                case "veilleuse": return "Sur une carte qui ne reste pas déjà en main.";
                case "marquee": return "Sur une attaque ou une parade.";
                case "vorace": return "Sur une carte qui frappe un ennemi.";
                case "brouillonne": return "Sur une carte qui vise un ennemi et coûte 2 ou plus.";
                default: return "Sur une carte de ton deck.";
            }
        }

        /// <summary>
        /// La carte peut-elle recevoir la mention ? On n'écarte que ce dont on est sûr d'ici (déjà tamponnée, Malédiction, Pouvoir, pas de
        /// cible ennemie, coût trop bas) ; les règles gardent le dernier mot.
        /// </summary>
        private static bool MentionMayFit(string id, F.CardV c)
        {
            if (!string.IsNullOrEmpty(c.mention) || c.kind == "malediction" || c.kind == "pouvoir") return false;
            switch (id)
            {
                case "vive": return c.cost >= 2 || c.up;
                case "vorace": return c.aim == 1;
                case "brouillonne": return c.aim == 1 && (c.cost >= 2 || c.up);
                default: return true;
            }
        }

        /// <summary>Une carte de mon deck peut-elle recevoir cette mention ? Sinon la fiche est grisée et le carton le dit (24 décembre : le choix s'ouvrait vide).</summary>
        private static bool MentionHasCard(F.FlowView f, F.ShopItemV it) => f.deck.Any(c => MentionMayFit(it.id, c));
        /// <summary>Tests : pareil, pour la partie affichée.</summary>
        public bool DebugMentionHasCard(F.ShopItemV it) => _v != null && _v.flow != null && MentionHasCard(_v.flow, it);

        /// <summary>
        /// Une mention du bazar (demande de Loïc du 12 décembre : « les mentions ne sont pas claires et c'est vraiment laid ») : une fiche
        /// de papier (Resources/Ui/fiche_mention, 400 x 156) avec son tampon dessiné (mention_&lt;id&gt;), son nom, ce qu'elle fait en clair
        /// et « pour une carte de ton deck ». L'étiquette du prix reste sur le bord de la planche. Dessins : Docs/maquette-vfx/bazarkit.js.
        /// </summary>
        private void MentionSlip(F.FlowView f, F.ShopItemV it, float cx, float cy)
        {
            bool fits = MentionHasCard(f, it), ok = it.price <= f.gold && fits;
            Image slip = Img(_phase, "fiche_mention", "Fiche " + it.name);
            Place(slip.rectTransform, cx, cy, 400, 156);
            RectTransform rt = slip.rectTransform;
            Image st = Img(rt, "mention_" + it.id, "Tampon " + it.name);
            if (st.sprite == null) st.sprite = _art.Ui("tampon_mention");
            Local(st.rectTransform, -128, -2, 116, 116);
            st.raycastTarget = false;
            TextMeshProUGUI head = Txt(rt, "MENTION", 12, UiKit.Red, true, TextAlignmentOptions.MidlineLeft, 5);
            Local(head.rectTransform, 52, -52, 220, 18);
            TextMeshProUGUI nm = Txt(rt, MentionWord(it.name), 28, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft);
            Local(nm.rectTransform, 52, -19, 220, 36);
            nm.enableAutoSizing = true; nm.fontSizeMin = 18; nm.fontSizeMax = 28;
            TextMeshProUGUI tx = Txt(rt, it.text, 16, UiKit.Ink, false, TextAlignmentOptions.TopLeft);
            Local(tx.rectTransform, 50, 17, 216, 40);
            tx.textWrappingMode = TextWrappingModes.Normal;
            tx.enableAutoSizing = true; tx.fontSizeMin = 11; tx.fontSizeMax = 16;
            TextMeshProUGUI foot = Txt(rt, "pour une carte de ton deck", 14, UiKit.Muted, false, TextAlignmentOptions.MidlineLeft);
            foot.fontStyle = FontStyles.Italic;
            Local(foot.rectTransform, 16, 52, 148, 16); // s'arrête 10 px avant l'étiquette du prix, pincée sur le coin
            foot.enableAutoSizing = true; foot.fontSizeMin = 10; foot.fontSizeMax = 14; foot.textWrappingMode = TextWrappingModes.NoWrap;
            foreach (TextMeshProUGUI t in new[] { head, nm, tx, foot }) t.raycastTarget = false;
            if (it.sold || !fits) { var cg = slip.gameObject.AddComponent<CanvasGroup>(); cg.alpha = it.sold ? 0.35f : 0.6f; }
            else if (ok) { F.ShopItemV item = it; MakeClickable(slip, () => BuyItem(item)); HoverLift.Add(slip, rt, new Vector2(0f, -6f)); }
            ShopZone(it, cx, cy, 400f, 172f);
            // Le prix est pincé sur le coin bas droit de la fiche. Pendu sous la planche (cy + 118) comme pour une fiole, il mordait
            // sur le haut de la fiche de la planche du dessous (les fiches prennent toute la largeur de l'armoire).
            PriceTag(cx + 150f, cy + 60f, it.price, ok, it.sold);
            DebugMentionSlips++;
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
            TextMeshProUGUI nm = Txt(_phase, "UNE NUIT DE PLUS", 19, _bazar ? UiKit.Cream : UiKit.Ink, true, TextAlignmentOptions.Center, 1);
            Place(nm.rectTransform, cx, cy + 100f, 250f, 26f);
            nm.enableAutoSizing = true; nm.fontSizeMin = 12; nm.fontSizeMax = 19;
            TextMeshProUGUI pv = Txt(_phase, it.full && !it.sold ? "tu as tous tes PV" : "+" + it.heal + " PV", it.full && !it.sold ? 18 : 28, it.full && !it.sold ? (_bazar ? UiKit.Hex(0xb9ac8f) : UiKit.Muted) : (_bazar ? UiKit.Hex(0x8fe09a) : UiKit.Green), !it.full || it.sold, TextAlignmentOptions.Center);
            Place(pv.rectTransform, cx, cy + 134f, 250f, 34f);
            if (!it.sold && ok) { F.ShopItemV item = it; MakeClickable(key, () => BuyItem(item)); HoverLift.Add(key, key.rectTransform, new Vector2(0f, -6f)); }
            ShopZone(it, cx, 460f, 236f, 380f);
            PriceTag(cx + 6f, 622f, it.price, it.price <= f.gold, it.sold);
        }

        private void BuyItem(F.ShopItemV item)
        {
            if (item.kind == "mention" && _v != null && _v.flow != null && !MentionHasCard(_v.flow, item)) return; // aucune carte à tamponner : le choix s'ouvrirait vide
            if (item.needsCard) { _pendingBuy = item.index; Redraw(); return; }
            PlayFlow(FK.Buy, item.index);
        }

        /// <summary>Tests : la phrase « ce que l'amélioration apporte » écrite sous la carte choisie à l'hôtel (vide : aucune).</summary>
        public string DebugUpGain = "";

        private void DrawUpgrade(F.FlowView f)
        {
            if (DrawUpgradeAnim(f)) return;
            DrawDeckPick(f, "UNE AMÉLIORATION OFFERTE", c => c.upgradable, c => { _upPick = c.index; Redraw(); });
            F.CardV pick = _upPick >= 0 ? f.deck.FirstOrDefault(c => c.index == _upPick) : null;
            if (pick == null || !pick.upgradable)
            {
                // à la place des deux cartes « avant / après » : la page de droite ne reste pas vide
                TextMeshProUGUI hint = Txt(_phase, "Clique la carte\nà améliorer.", 38, UiKit.Cream, true);
                Place(hint.rectTransform, 1550, 400, 560, 110);
                hint.lineSpacing = 12f;
                TextMeshProUGUI free = Txt(_phase, "Une seule, offerte par la Taupe.\nTu verras le résultat avant de valider.", 23, UiKit.Cream, false);
                Place(free.rectTransform, 1550, 510, 560, 80);
                free.lineSpacing = 10f;
                return;
            }
            Face(pick, 1260f + 115f, 250f + 180f, 230f, false, out _, out _);
            Face(pick, 1610f + 115f, 250f + 180f, 230f, true, out _, out _);
            Image arrow = Img(_phase, "fleche_suite", "Flèche");
            Place(arrow.rectTransform, 1547, 430, 96, 35);
            arrow.color = Color.white;
            TextMeshProUGUI a = Txt(_phase, "avant", 23, UiKit.Cream, false);
            Place(a.rectTransform, 1375, 638, 200, 32);
            TextMeshProUGUI b = Txt(_phase, "après", 23, WsGold, true);
            Place(b.rectTransform, 1725, 638, 200, 32);
            // Ce que l'amélioration apporte, en clair, entre les deux cartes et le bouton (retour de Loïc du 11 décembre : « certaines cartes
            // n'ont pas d'amélioration ») : le gain saute aux yeux même quand il tient en un mot qui disparaît (« Mue ») ou dans le coût.
            DebugUpGain = pick.upGain ?? "";
            if (!string.IsNullOrEmpty(pick.upGain))
            {
                TextMeshProUGUI g = Txt(_phase, pick.upGain, 25, WsGold, true);
                Place(g.rectTransform, 1550, 683, 640, 36);
                g.enableAutoSizing = true; g.fontSizeMin = 15; g.fontSizeMax = 25;
            }
            int idx = pick.index;
            KitButton(_phase, "bouton_jaune", "AMÉLIORER", 1550, 748, 300, 76, 30, UiKit.Ink, () => StartUpgrade(idx));
        }

        // la grille du choix : de x 200 (à droite de la languette du retour) à x 1225 (avant « avant / après ») ou 1830. Elle tient au-dessus de
        // l'établi (y 876) tant que les cartes y gardent 150 de large ; un très grand deck descend dessus, jusqu'à la bande du Lecteur (y 1000)
        private const float PickX = 200f, PickRightUp = 1225f, PickRight = 1830f, PickY = 206f, PickBench = 876f, PickBottom = 1000f, PickMaxW = 230f, PickGap = 20f;

        /// <summary>
        /// Le deck en grille, pour en choisir une carte. Les cartes pareilles se mettent en paquet et la grille prend la plus grande taille qui
        /// tient (24 décembre) : avant, seules les 18 premières cartes se montraient, et un grand deck ne pouvait plus améliorer ni oublier les autres.
        /// Rend le haut de la première rangée.
        /// </summary>
        private float DrawDeckPick(F.FlowView f, string title, System.Func<F.CardV, bool> allowed, System.Action<F.CardV> click, int hue = 0)
        {
            HotelOverlay(title, title.Length > 16 ? 880 : 560, null, hue, _hotelView == 2 ? WsRaysX : 960f);
            var stacks = StackCards(f.deck.Where(allowed).ToList());
            DebugStacks = stacks.Count;
            if (stacks.Count == 0) return PickY;
            float right = _hotelView == 2 ? PickRightUp : PickRight, areaW = right - PickX;
            float cw = 60f; int cols = 1;
            bool Fits(float areaH, float least)
            {
                for (float w = PickMaxW; w >= least; w -= 5f)
                {
                    int c = Mathf.Max(1, Mathf.FloorToInt((areaW + PickGap) / (w + PickGap)));
                    int rows = Mathf.CeilToInt(stacks.Count / (float)c);
                    cw = w; cols = c;
                    if (rows * (w * 1.5625f + PickGap) - PickGap <= areaH) return true;
                }
                return false;
            }
            if (!Fits(PickBench - PickY, 150f)) Fits(PickBottom - PickY, 60f);
            float ch = cw * 1.5625f, used = Mathf.CeilToInt(stacks.Count / (float)cols) * (ch + PickGap) - PickGap;
            // peu de cartes ne remplissent pas l'écran : la grille descend un peu, et le mot qui l'explique respire sous la bannière
            float top = PickY + (_hotelView == 2 ? 0f : Mathf.Clamp((PickBench - PickY - used) * 0.5f, 0f, 70f));
            for (int i = 0; i < stacks.Count; i++)
            {
                List<F.CardV> pile = stacks[i];
                F.CardV c = pile[0];
                float cx = PickX + cw * 0.5f + (i % cols) * (cw + PickGap), cy = top + ch * 0.5f + (i / cols) * (ch + PickGap);
                StackPapers(_phase, cx, cy, cw, ch, pile.Count);
                bool sel = pile.Any(x => x.index == _upPick);
                if (sel)
                {
                    Image ring = Img(_phase, "__aucun", "Choisie");
                    ring.sprite = null;
                    ring.color = UiKit.Ochre;
                    ring.raycastTarget = false;
                    Place(ring.rectTransform, cx, cy, cw + 16f, ch + 16f);
                }
                RectTransform face = Face(c, cx, cy, cw, false, out Image frame, out Image glow);
                StackBadge(face, pile.Count);
                MakeClickable(frame, () => click(c));
                foreach (F.CardV x in pile) DebugTarget("choix:carte" + x.index, frame);
                _hoverables.Add((face, cw / FaceW, glow));
            }
            return top;
        }
    }
}
