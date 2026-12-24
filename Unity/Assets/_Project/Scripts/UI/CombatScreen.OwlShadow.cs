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
