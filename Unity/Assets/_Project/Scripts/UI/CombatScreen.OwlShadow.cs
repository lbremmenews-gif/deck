using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// Le Hibou en Ombre, à l'écran (Loïc, 24 décembre : « il faut qu'il fasse beaucoup plus de dommages […] la contrepartie, c'est que ses
    /// coups sont aléatoires, mais que c'est marqué sur les monstres […] et que la DA des cartes affectées soit changée aussi »).
    /// - L'ange désigné (FoeV.shadowBy) : sa carte prend le bord d'encre violet de l'Ombre et un sceau à tête de hibou dans son coin haut droit.
    /// - Une carte qui tombera sur lui (CardV.fallsOn), survolée ou tenue : l'ange s'allume et le sceau gonfle, comme une cible qu'on vise.
    /// - Chaque carte que l'Ombre réécrit prend sa deuxième image, Resources/CardArt/&lt;id&gt;_ombre ; le changement se fait en fondu.
    /// - La carte du Hibou lui-même change aussi : planche Resources/CardFlips/flip_hibou&lt;tenue&gt;_ombre ; l'ancien portrait brûle par-dessus.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private const float SealSize = 92f;
        private readonly Dictionary<int, RectTransform> _shadowSeals = new Dictionary<int, RectTransform>();

        /// <summary>Pour le test : l'ange (id) qui porte le sceau de l'Ombre au dernier dessin (-1 : aucun), et l'image d'Ombre posée en dernier.</summary>
        public int DebugDesignated = -1;
        public string DebugShadowArt = "";

        /// <summary>Pour le test : vrai si le portrait du héros qu'un ange a choisi passe sur le sceau de l'Ombre.</summary>
        public bool DebugSealCovered()
        {
            foreach (UnitW uw in _unitsById.Values)
            {
                if (uw.body == null) continue;
                Transform seal = uw.body.Find("Ange désigné/Sceau"), bond = uw.body.Find("Lien");
                if (seal != null && bond != null && StageRectOf((RectTransform)seal).Overlaps(StageRectOf((RectTransform)bond))) return true;
            }
            return false;
        }

        /// <summary>L'ange sur qui tombera la carte survolée ou tenue, ou -1.</summary>
        public int ShadowFocus()
        {
            CardW c = _drag ?? _hover;
            if (c == null || c.data == null || c.state == 2 || c.state == 3) return -1;
            F.CardV meta = FlowCard(c.data.instanceId);
            return meta != null ? meta.fallsOn : -1;
        }

        /// <summary>Où file la carte jouée quand l'Ombre choisit à ma place : sur l'ange désigné ; -1 si elle ne tombe sur personne.</summary>
        private int ShadowTarget(CardW c)
        {
            F.CardV meta = c != null && c.data != null ? FlowCard(c.data.instanceId) : null;
            return meta != null ? meta.fallsOn : -1;
        }

        /// <summary>Pose ou retire le bord d'encre et le sceau sur la carte d'un ange (à chaque affichage).</summary>
        private void DesignatedMark(UnitW uw, F.FoeV foe)
        {
            bool on = foe.alive && foe.shadowBy >= 0 && uw.body != null && uw.card != null;
            _shadowSeals.TryGetValue(uw.id, out RectTransform seal);
            if (on) DebugDesignated = foe.id;
            if (on && seal != null && seal.parent == uw.body) return;   // déjà là : le souffle continue sans à-coup
            DestroyChildren(uw.body, "Ange désigné");
            _shadowSeals.Remove(uw.id);
            if (!on) return;

            RectTransform mark = UiKit.Rect("Ange désigné", uw.body);
            mark.anchorMin = mark.anchorMax = new Vector2(0.5f, 0.5f);
            mark.pivot = new Vector2(0.5f, 0.5f);
            mark.sizeDelta = new Vector2(uw.w, uw.h);
            mark.anchoredPosition = Vector2.zero;
            Image rim = Img(mark, "ombre_bord", "Bord d'encre");
            rim.raycastTarget = false;
            rim.enabled = rim.sprite != null;
            Local(rim.rectTransform, 0f, 0f, uw.w * 460f / 384f, uw.h * 680f / 600f);
            // le sceau : à cheval sur le coin haut droit, loin de la bulle d'intention (au-dessus, au milieu) et de la barre de vie (dessous).
            // Le coin haut gauche est pris par le portrait du héros qu'un ange a choisi (CombatScreen.Bonds.cs) : il cachait la tête de
            // hibou (revue 47, La Voix et le Crapaud). Le sceau gonfle au survol : il rentre assez pour ne pas passer sur la carte voisine.
            RectTransform s = UiKit.Rect("Sceau", mark);
            float size = Mathf.Min(SealSize, uw.w * 0.46f);
            Local(s, uw.w * 0.5f - size * 0.4f, -uw.h * 0.5f + size * 0.36f, size, size);
            Image pic = Img(s, "designe_sceau", "Tête de hibou");
            UiKit.Stretch(pic.rectTransform);
            TipOnText(s, "Ange désigné", "L'Ombre du Hibou l'a choisi au hasard : la prochaine carte du Hibou tombera sur lui, puis un autre ange sera désigné.");
            _shadowSeals[uw.id] = mark;

            int id = uw.id;
            float born = Now, seed = uw.id * 0.731f;
            _fezAnim.Add(now =>
            {
                if (mark == null || s == null) return false;
                float k = Mathf.Clamp01((Now - born) / 0.28f);
                float b = Mathf.Sin((now + seed) * 2.1f);
                bool focus = ShadowFocus() == id;
                // il se pose comme un coup de tampon (grand, puis à sa taille), respire doucement, et gonfle quand une carte va tomber dessus
                float size2 = 1f + 0.9f * (1f - k) * (1f - k) + 0.03f * b + (focus ? 0.22f + 0.05f * Mathf.Sin(now * 9f) : 0f);
                s.localScale = new Vector3(size2, size2, 1f);
                rim.color = new Color(1f, 1f, 1f, (focus ? 1f : 0.8f + 0.12f * b) * k);
                return true;
            });
        }

        /// <summary>Pour le test : la planche posée sur la carte du Hibou au dernier dessin.</summary>
        public string DebugOwlSheet = "";

        /// <summary>
        /// Le portrait du Hibou suit sa forme : les deux planches ont les mêmes gestes, image pour image (Docs/maquette-vfx/cards.js, shadowNames).
        /// Une tenue sans planche d'Ombre (pyjama de prison, forme démoniaque) garde la sienne.
        /// </summary>
        private void OwlPortrait(UnitW uw, bool shadow)
        {
            if (uw.card == null || uw.mat == null || !uw.flip) return;
            bool built = uw.light == null;   // la carte vient d'être construite : elle porte la planche de sa tenue
            if (built) uw.light = uw.card.texture;
            if (uw.light == null) return;
            // lue dès le premier dessin du combat : rien à charger à l'instant où il change de forme
            Texture2D dark = GreyboxArt.Extra("CardFlips/" + uw.light.name + "_ombre");
            Texture want = shadow && dark != null ? dark : uw.light, before = uw.card.texture;
            DebugOwlSheet = want.name;
            // chaque affichage repose le bord d'Ombre juste au-dessus de la carte : un portrait en train de brûler repasse dessous
            Transform burning = uw.body.Find(BurningName);
            if (burning != null) burning.SetSiblingIndex(uw.card.transform.GetSiblingIndex() + 1);
            if (before == want) return;
            uw.card.texture = want;
            uw.mat.mainTexture = want;
            if (!built) BurnPortrait(uw, before, shadow);
        }

        private const string BurningName = "Portrait d'avant";
        private const float BurnLife = 0.75f;

        /// <summary>L'ancien portrait se consume du bas vers le haut, au pas de l'encre, liseré violet (il entre en Ombre) ou doré (il en sort).</summary>
        private void BurnPortrait(UnitW uw, Texture before, bool shadow)
        {
            DestroyChildren(uw.body, BurningName);
            RectTransform old = UiKit.Rect(BurningName, uw.body);
            Local(old, 0f, 0f, uw.w * 1.2f, uw.h * 1.2f);
            old.SetSiblingIndex(uw.card.transform.GetSiblingIndex() + 1);
            var img = old.gameObject.AddComponent<RawImage>();
            img.raycastTarget = false;
            img.texture = before;
            var mat = new Material(uw.mat) { mainTexture = before };
            mat.SetFloat("_Shadow", 0f);   // l'ombre au fusain est déjà celle de la carte dessous
            mat.SetColor("_EatGlow", shadow ? new Color(0.80f, 0.66f, 1f) : new Color(1f, 0.90f, 0.55f));
            img.material = mat;
            float t0 = Now;
            _fezAnim.Add(now =>
            {
                float k = Mathf.Clamp01(Step(Now - t0) / BurnLife);
                if (old == null || k >= 1f)
                {
                    if (old != null) DestroyNow(old.gameObject);
                    Destroy(mat);
                    return false;
                }
                mat.SetFloat("_Eat", 2.1f * k);   // à 1, le haut de la carte tient encore (le shader ronge avec un grain) : 2,1 la finit
                mat.SetFloat("_Frame", Deck.Vfx.CardFlipbook.FrameAt(now, uw.attackStart, uw.idle));
                return true;
            });
        }

        /// <summary>L'image d'une carte de ma main : sa version d'Ombre quand l'Ombre réécrit la carte, sinon la sienne.</summary>
        private static string ShadowArtId(string artId, F.CardV meta)
        {
            if (string.IsNullOrEmpty(artId) || meta == null || string.IsNullOrEmpty(meta.shadowFull)) return artId;
            string dark = BaseArtId(artId) + "_ombre";
            return CardArt(dark) != null ? dark : artId;
        }

        /// <summary>La carte vient de changer d'image dans ma main (entrée en Ombre, retour en Lumière) : l'ancienne se dissout en un tiers de seconde.</summary>
        private void DissolveArt(CardW now, Texture before)
        {
            RawImage ri = HandArt(now);
            if (ri == null || before == null || ri.texture == before) return;
            RectTransform old = UiKit.Rect("Illustration d'avant", ri.transform);
            UiKit.Stretch(old);
            var img = old.gameObject.AddComponent<RawImage>();
            img.texture = before; img.raycastTarget = false;
            Color tint = CardTint.Of(now.data != null ? now.data.cardType : "");
            RawImage back = before.name.EndsWith("_ombre") ? null : CardTint.Back(img, tint); // l'ancien dessin est détouré : sa couleur part avec lui
            float t0 = Now;
            _fezAnim.Add(_ =>
            {
                if (old == null) return false;
                float k = Mathf.Clamp01((Now - t0) / 0.35f);
                img.color = new Color(1f, 1f, 1f, 1f - k);
                if (back != null) back.color = new Color(tint.r, tint.g, tint.b, 1f - k);
                if (k < 1f) return true;
                if (back != null) DestroyNow(back.gameObject);
                DestroyNow(old.gameObject);
                return false;
            });
        }

        private static RawImage HandArt(CardW c)
        {
            Transform ill = c != null && c.frame != null ? c.frame.transform.Find("Illustration") : null;
            return ill != null ? ill.GetComponent<RawImage>() : null;
        }
    }
}
