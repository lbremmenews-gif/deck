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

        // ------------------------------------------------------------------ La Forge se voit : l'épée du Crapaud grandit
        // Demande de Loïc du 8 décembre : « la forge du crapaud doit apparaître visuellement sur la carte, par exemple l'épée pourrait
        // être de plus en plus grande ou épaisse ». Cinq tailles : la planche de base, puis Resources/CardFlips/flip_crapaud_forge1..4
        // (chargées seulement quand le palier est atteint, rendues à la fin du combat). Seulement pour le Crapaud sans fez ni membre robot.

        /// <summary>Forge à partir de laquelle l'épée passe à la taille 1, 2, 3, 4.</summary>
        public static readonly int[] ForgeSteps = { 1, 6, 12, 20 };
        private static readonly System.Collections.Generic.Dictionary<int, Texture2D> ForgeSheets = new System.Collections.Generic.Dictionary<int, Texture2D>();
        private readonly System.Collections.Generic.Dictionary<int, int> _forgeShown = new System.Collections.Generic.Dictionary<int, int>();
        /// <summary>Pour le test : taille d'épée affichée sur la carte du Crapaud (0 à 4, -1 s'il n'y a pas de Crapaud simple à l'écran).</summary>
        public int DebugForgeTier = -1;
        /// <summary>Pour le test : nombre de fois où l'épée a grandi à l'écran depuis le début de la partie.</summary>
        public int DebugForgeGrowths;
        /// <summary>Pour le test : nom de la planche posée sur la carte du Crapaud.</summary>
        public string DebugForgeSheet = "";
        /// <summary>Pour le test : force une Forge sur le Crapaud à l'écran (-1 : la vraie).</summary>
        public int DebugForgeForce = -1;

        public static int ForgeTier(int forge)
        {
            int t = 0;
            for (int i = 0; i < ForgeSteps.Length; i++) if (forge >= ForgeSteps[i]) t = i + 1;
            return t;
        }

        private Texture2D ForgeSheet(int tier)
        {
            if (tier <= 0) return FlipNamed("crapaud");
            if (!ForgeSheets.TryGetValue(tier, out Texture2D t) || t == null) { t = Resources.Load<Texture2D>("CardFlips/flip_crapaud_forge" + tier); ForgeSheets[tier] = t; }
            return t;
        }

        /// <summary>Hors combat : on rend la mémoire des grandes planches de la Forge.</summary>
        private void ForgeRelease()
        {
            _forgeShown.Clear();
            _myForgeTier = 0;
            DebugForgeTier = -1; DebugForgeSheet = ""; DebugSwordArt = "";
            if (ForgeSheets.Count == 0) return;
            // une carte encore à l'écran porte une de ces planches (écran de défaite, par exemple) : on attend qu'elle soit partie
            foreach (UnitW u in _unitsById.Values)
                if (u.card != null && u.card.texture != null && u.card.texture.name.StartsWith("flip_crapaud_forge")) return;
            foreach (Texture2D t in ForgeSheets.Values) if (t != null) Resources.UnloadAsset(t);
            ForgeSheets.Clear();
        }

        /// <summary>Pose sur la carte du Crapaud la planche de la taille d'épée voulue. L'épée ne rapetisse jamais pendant un combat.</summary>
        private void ForgeOnCard(UnitW uw, F.HeroV h)
        {
            if (uw.card == null || uw.mat == null || !uw.flip) return;
            Texture cur = uw.card.texture;
            string name = cur != null ? cur.name : "";
            if (name != "flip_crapaud" && !name.StartsWith("flip_crapaud_forge")) return; // fez, membre robot : la carte garde sa planche
            int forge = DebugForgeForce >= 0 ? DebugForgeForce : h.forge;
            int want = ForgeTier(forge);
            int had = name == "flip_crapaud" ? 0 : (int)char.GetNumericValue(name[name.Length - 1]);
            Texture2D sheet = null;
            int got = want;
            for (; got > 0; got--) { sheet = ForgeSheet(got); if (sheet != null) break; } // planche absente : la taille d'en dessous
            if (got == 0) sheet = ForgeSheet(0);
            DebugForgeTier = sheet != null ? got : had;
            if (sheet == null || sheet == cur) { DebugForgeSheet = name; _forgeShown[uw.id] = DebugForgeTier; return; }
            uw.mat.mainTexture = sheet;
            uw.card.texture = sheet;
            DebugForgeSheet = sheet.name;
            bool known = _forgeShown.TryGetValue(uw.id, out int before);
            _forgeShown[uw.id] = got;
            if (known && got > before && h.alive)
            {
                // l'épée vient de grandir : la carte se tasse puis se redresse, un coup de marteau, et le mot s'écrit en bas de la carte
                DebugForgeGrowths++;
                uw.squashStart = Now; uw.squashX = -0.08f; uw.squashY = 0.1f; uw.squashLife = 0.3f;
                Sfx.Play("marteau", 0.7f, 0.85f + got * 0.07f);
                // le mot sort avec les mots d'état (StateChanges), juste au-dessus de « +3 FORGE » : les deux ne se recouvrent jamais
                // à la dernière taille (Forge 20), le Crapaud met aussi sa cuirasse (demande de Loïc du 9 décembre) : elle est dessinée sur la planche flip_crapaud_forge4.
                // « cuirasse » et non « armure » : à l'écran, « Armure » est le mot des points qui parent les coups.
                _swordWords[uw.id] = got >= ForgeSteps.Length ? "EN CUIRASSE" : "L'ÉPÉE GRANDIT";
            }
        }

        // La Forge se voit aussi sur la carte « L'Épée » de ma main : son image passe à Resources/CardArt/epee_forge1..4.
        private int _myForgeTier;
        /// <summary>Pour le test : image posée sur la carte « L'Épée » de ma main (vide si elle n'y est pas).</summary>
        public string DebugSwordArt = "";

        /// <summary>L'image d'une carte : celle de « L'Épée » grossit avec ma Forge pendant le combat ; les autres cartes ne changent pas.</summary>
        private string ForgeArtId(string artId)
        {
            if (_myForgeTier <= 0 || string.IsNullOrEmpty(artId) || !artId.StartsWith("epee")) return artId;
            int cut = 0;
            while (cut < artId.Length && (char.IsLetterOrDigit(artId[cut]) || artId[cut] == '_')) cut++;
            string b = artId.Substring(0, cut);
            foreach (string suf in new[] { "_plus", "_up", "_amelioree", "_ameliore" }) if (b.EndsWith(suf)) b = b.Substring(0, b.Length - suf.Length);
            if (b != "epee") return artId;
            for (int t = _myForgeTier; t > 0; t--) if (CardArt("epee_forge" + t) != null) return "epee_forge" + t;
            return artId;
        }

        /// <summary>Ma Forge a changé de palier : la carte « L'Épée » déjà dans ma main change d'image.</summary>
        private void ForgeInHand(int tier)
        {
            _myForgeTier = tier;
            DebugSwordArt = "";
            foreach (CardW c in _cards.Values)
            {
                if (c == null || c.data == null || c.frame == null || string.IsNullOrEmpty(c.data.cardId) || !c.data.cardId.StartsWith("epee")) continue;
                string id = ForgeArtId(c.data.cardId);
                if (id == c.data.cardId && tier > 0) continue; // une autre carte dont le nom commence pareil (L'Épée dans le Nénuphar)
                Texture2D want = CardArt(id);
                Transform ill = c.frame.transform.Find("Illustration");
                RawImage ri = ill != null ? ill.GetComponent<RawImage>() : null;
                if (ri == null || want == null) continue;
                if (ri.texture != want) ri.texture = want;
                DebugSwordArt = want.name;
            }
        }

        // ------------------------------------------------------------------ La vie en entrant dans le combat
        // Depuis « la vie est rare » (8 décembre), une carte de soin ne remonte pas plus haut que la vie qu'on avait en entrant.
        // Un petit repère à l'encre, posé sur le bord haut de la barre de vie, dit où est ce plafond. Rien si on est entré en pleine forme.

        /// <summary>Pour le test : nombre de repères « vie en entrant » dessinés, et la place du dernier (x dans la barre, de 0 à 1).</summary>
        public int DebugStartMarks;
        public float DebugStartMarkAt = -1f;

        private void StartHpMark(RectTransform deco, UnitW uw, F.HeroV h)
        {
            if (!h.alive || h.maxHp <= 0 || h.startHp <= 0 || h.startHp >= h.maxHp) return;
            float barW = uw.w * 0.82f, barTop = uw.h * 0.5f + 16f; // la barre : 20 px de haut, centrée 26 px sous la carte
            float k = Mathf.Clamp01(h.startHp / (float)h.maxHp);
            float x = Mathf.Clamp((k - 0.5f) * barW, -barW * 0.5f + 20f, barW * 0.5f - 5f); // à gauche, l'écu d'armure garde sa place
            // une zone de survol plus large que le trait, pour la bulle
            Image zone = Img(deco, "__aucun", "Vie en entrant"); zone.sprite = null; zone.color = new Color(0f, 0f, 0f, 0f);
            Local(zone.rectTransform, x, barTop - 5f, 22f, 16f);
            Image head = Img(zone.transform, "__aucun", "Tête"); head.sprite = null; head.color = UiKit.Ink; head.raycastTarget = false;
            Local(head.rectTransform, 0f, -2f, 10f, 5f);
            Image stem = Img(zone.transform, "__aucun", "Trait"); stem.sprite = null; stem.color = UiKit.Ink; stem.raycastTarget = false;
            Local(stem.rectTransform, 0f, 3f, 4f, 10f);
            TipOnText(zone.rectTransform, "Vie en entrant : " + h.startHp, "Ta vie en entrant dans ce combat. Une carte de soin ne remonte pas plus haut.");
            DebugStartMarks++; DebugStartMarkAt = k;
        }

        // ------------------------------------------------------------------ Le halo d'ombre du Hibou
        // Loïc, 14 décembre : « j'aimerais bien aussi que le hibou ait un halo d'ombre autour de sa carte quand il passe en ombre ».
        // Tant que le Hibou est en Ombre, une nappe d'encre violet-noir déborde de sa carte et des volutes de fumée en montent
        // (Resources/Ui/ombre_halo, ombre_volutes : Docs/maquette-vfx/cinematiques/ombre.js). Le halo vit dans la couche « Encre derrière
        // les cartes » : il passe sous toutes les cartes (ses flancs ne couvrent jamais un voisin) et suit la carte du Hibou à chaque image
        // (coups, secousses, chute). Il ne se refait pas à chaque dessin : la respiration et la fumée continuent sans à-coup.
        // Les cartes voisines ne sont qu'à 16 px : la nappe se verrait peu. Le « bord d'Ombre » (Ui/ombre_bord) ronge donc aussi le bord de
        // la carte elle-même, DEVANT elle mais sous la pastille du tour, les plumes et les cierges, sans jamais sortir de la carte
        // (la surbrillance jaune reste entière).

        private readonly System.Collections.Generic.Dictionary<int, RectTransform> _shadowHalos = new System.Collections.Generic.Dictionary<int, RectTransform>();

        /// <summary>Pour le test : halos d'ombre posés, et la dernière opacité des volutes (0 à 1).</summary>
        public int DebugShadowHalos => _shadowHalos.Count(kv => kv.Value != null);
        public float DebugShadowHaloAlpha = -1f;

        private void ShadowHalo(UnitW uw, bool on)
        {
            _shadowHalos.TryGetValue(uw.id, out RectTransform old);
            string tag = "Halo d'Ombre " + (uw.body != null ? uw.body.GetInstanceID() : 0);
            if (!on || _back == null || uw.body == null)
            {
                if (old != null) DestroyNow(old.gameObject);
                _shadowHalos.Remove(uw.id);
                return;
            }
            if (old != null && old.name == tag) return;   // déjà là, sous cette carte : l'animation continue
            if (old != null) DestroyNow(old.gameObject);
            RectTransform holder = UiKit.Rect(tag, _back);
            holder.anchorMin = holder.anchorMax = new Vector2(0.5f, 0.5f);
            holder.pivot = new Vector2(0.5f, 0.5f);
            holder.sizeDelta = new Vector2(uw.w, uw.h);
            holder.position = uw.body.position;
            // l'image : 560 × 760 pour une carte de 300 × 469, son centre 5,2 % de la carte plus haut (la fumée monte)
            float hw = uw.w * 1.867f, hh = uw.h * 1.62f, hy = -uw.h * 0.052f;
            Image halo = Img(holder, "ombre_halo", "Nappe");
            if (halo.sprite == null) { DestroyNow(holder.gameObject); _shadowHalos.Remove(uw.id); return; }
            halo.raycastTarget = false;
            Local(halo.rectTransform, 0f, hy, hw, hh);
            var smoke = new Image[2];
            var basePos = new Vector2[2];
            for (int k = 0; k < 2; k++)
            {
                smoke[k] = Img(holder, "ombre_volutes", k == 0 ? "Volutes" : "Volutes retournées");
                smoke[k].raycastTarget = false;
                Local(smoke[k].rectTransform, 0f, hy, hw, hh);
                if (k == 1) smoke[k].rectTransform.localScale = new Vector3(-1f, 1f, 1f);
                basePos[k] = smoke[k].rectTransform.anchoredPosition;
                if (smoke[k].sprite == null) smoke[k].enabled = false;
            }
            _shadowHalos[uw.id] = holder;
            RectTransform body = uw.body;
            float seed = uw.id * 0.731f;
            _fezAnim.Add(now =>
            {
                if (holder == null) return false;
                if (body == null) { DestroyNow(holder.gameObject); return false; }
                holder.position = body.position;
                holder.rotation = body.rotation;
                float t = now + seed;
                // la nappe respire (4,8 s), sans jamais s'éteindre
                float b = Mathf.Sin(t * 1.31f);
                halo.color = new Color(1f, 1f, 1f, 0.8f + 0.14f * b);
                float sc = 1f + 0.022f * b;
                halo.rectTransform.localScale = new Vector3(sc, sc, 1f);
                // deux fumées qui montent de 22 px en 3,4 s, l'une une demi-période après l'autre ; l'opacité suit un demi-sinus :
                // nulle au début et à la fin du tour, la boucle ne saute pas
                for (int k = 0; k < 2; k++)
                {
                    if (smoke[k] == null) continue;
                    float p = Mathf.Repeat(t / 3.4f + k * 0.5f, 1f);
                    float a = Mathf.Sin(p * Mathf.PI);
                    smoke[k].color = new Color(1f, 1f, 1f, 0.92f * a);
                    smoke[k].rectTransform.anchoredPosition = basePos[k] + new Vector2(0f, 22f * p);
                    float sy = 1f + 0.05f * p;
                    smoke[k].rectTransform.localScale = new Vector3(k == 1 ? -1f : 1f, sy, 1f);
                    if (k == 0) DebugShadowHaloAlpha = a;
                }
                return true;
            });
        }

        /// <summary>Pour le test : bords d'Ombre posés sur une carte de héros au dernier dessin.</summary>
        public int DebugShadowBorders;

        private void ShadowBorder(UnitW uw, bool on)
        {
            DestroyChildren(uw.body, "Bord d'Ombre");
            if (!on || uw.body == null || uw.card == null) return;
            Image b = Img(uw.body, "ombre_bord", "Bord d'Ombre");
            if (b.sprite == null) { DestroyNow(b.gameObject); return; }
            b.raycastTarget = false;
            Local(b.rectTransform, 0f, 0f, uw.w * 460f / 384f, uw.h * 680f / 600f);
            // juste au-dessus de la carte : la pastille du tour et les atours (plumes, cierges, nom) passent devant
            b.rectTransform.SetSiblingIndex(uw.card.transform.GetSiblingIndex() + 1);
            DebugShadowBorders++;
            float seed = uw.id * 0.731f;
            _fezAnim.Add(now =>
            {
                if (b == null) return false;
                float s = Mathf.Sin((now + seed) * 1.31f);   // le même souffle que la nappe
                b.color = new Color(1f, 1f, 1f, 0.86f + 0.12f * s);
                return true;
            });
        }

        private void FlowHeroes(F.FlowView f)
        {
            DebugTornCards = 0; DebugStartMarks = 0; DebugStartMarkAt = -1f; DebugShadowBorders = 0;
            if (f == null || f.combat == null) return;
            foreach (F.HeroV h in f.combat.heroes)
            {
                if (!_unitsById.TryGetValue(h.id, out UnitW uw) || uw.root == null) continue;
                // les atours sont posés sur le corps de la carte : ils la suivent quand elle avance, et tombent avec elle (HeroFall)
                DestroyChildren(uw.root, "Atours");
                DestroyChildren(uw.body, "Atours");
                RectTransform deco = UiKit.Rect("Atours", uw.body);
                deco.anchorMin = deco.anchorMax = new Vector2(0.5f, 0.5f);
                deco.sizeDelta = new Vector2(uw.w, uw.h);
                float top = -uw.h * 0.5f;
                string cls = (h.classId ?? "").ToLowerInvariant();
                ShadowHalo(uw, cls == "hibou" && h.shadow && h.alive);
                ShadowBorder(uw, cls == "hibou" && h.shadow && h.alive);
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

                // Le Hibou : en Ombre, portrait assombri et plumes noires ; en Lumière, plumes blanches. (En prison, ses plumes et ses cierges
                // l'attendent dehors avec son jeu : la pancarte de la cage prend leur place.)
                if (cls == "hibou" && !h.cell)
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

                StartHpMark(deco, uw, h);

                // Le Crapaud : son épée grandit avec la Forge, et le bonus de L'Épée s'écrit en petit chiffre près de lui.
                if (cls == "crapaud")
                {
                    ForgeOnCard(uw, h);
                    if (h.id == f.combat.myHero) ForgeInHand(ForgeTier(DebugForgeForce >= 0 ? DebugForgeForce : h.forge));
                }
                // Le chiffre de la Forge n'est plus un petit « +12 » dans le coin de la carte : c'est une pastille « FORGE 12 » sous le
                // Crapaud, avec les autres états (Rules/Arcana/ArcanaStatus.cs), et le mot « +3 FORGE » s'écrit à chaque coup de forge.

                // Couvert par un allié (Provocation) : un petit bouclier, avec le nom de celui qui encaisse.
                if (h.guardedBy >= 0)
                {
                    Image sh = Img(deco, "picto_bouclier", "Couvert");
                    Local(sh.rectTransform, -uw.w * 0.5f + 16f, top + 20f, 28f, 28f);
                    F.HeroV by = f.combat.heroes.FirstOrDefault(x => x.id == h.guardedBy);
                    TipOnText(sh.rectTransform, "Couvert", (by != null ? by.name : "Un allié") + " encaisse les coups à sa place ce tour.");
                }
            }
        }
    }
}
