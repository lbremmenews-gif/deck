using System.Linq;
using Deck.Authority;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    // ===================================================================================================
    // « La Cuirasse » du Crapaud (demande de Loïc du 13 décembre, fil « Refondre le gameplay des cartes ») : à la Forge maximale, la carte
    // arrive dans sa main. Le moment se voit de toute la table : la carte sort de la carte du Crapaud, grandit au-dessus de lui avec un
    // bandeau « FORGE MAXIMALE », puis file dans la main (si c'est mon héros) ou retourne sur sa carte (pour les autres).
    // Ensuite, à chaque fin de son tour, l'Armure qu'elle donne passe par le « + Armure » habituel (ArmorGained, clé « cuirasse »).
    // ===================================================================================================
    public sealed partial class CombatScreen
    {
        /// <summary>Pour le test : la dernière arrivée de la Cuirasse montrée (id du héros, -1 : aucune) et l'heure (temps réel).</summary>
        public int DebugCuirasseHero = -1;
        public float DebugCuirasseAt = -1f;

        /// <summary>Pour le test : rejoue l'arrivée de la Cuirasse sur ce héros (comme la vraie ligne Buffed « cuirasse »).</summary>
        public void DebugCuirasse(int hero) => CuirasseArrives(new EventLine { kind = "Buffed", vfx = "cuirasse", targetId = hero, sourceId = hero }, Now);

        /// <summary>La carte « La Cuirasse » arrive dans la main du Crapaud (ligne Buffed, vfx « cuirasse ») ; rend l'heure où le moment est lisible.</summary>
        private float CuirasseArrives(EventLine l, float at)
        {
            int hero = l.targetId;
            At(at, () =>
            {
                if (!_unitsById.TryGetValue(hero, out UnitW uw) || uw.root == null) return;
                DebugCuirasseHero = hero; DebugCuirasseAt = Time.realtimeSinceStartup;
                if (Application.isPlaying) { Juice.Flash(new Color(0.42f, 0.6f, 0.86f), 0.26f, 0.25f); Juice.Shake(6f, 0.2f); }
                Sfx.Play("marteau", 0.9f, 0.72f);
                Sfx.Play("bonus", 0.7f, 1f, 0.25f);
                CardView mine = _v != null && _v.hand != null ? _v.hand.FirstOrDefault(c => c.cardId == "cuirasse") : null;
                string text = mine != null && !string.IsNullOrEmpty(mine.text) ? mine.text : "À la fin de ton tour : Armure égale à ta Forge.";
                RectTransform face = BuildFace(_fx, "La Cuirasse arrive", "crapaud", "Pouvoir", mine != null ? mine.picto : "bouclier", "La Cuirasse", text,
                    mine != null ? mine.cost : 1, out _, out Image glow, out _, "cuirasse");
                if (glow != null) glow.gameObject.SetActive(true);
                foreach (Graphic g in face.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
                var cg = face.gameObject.AddComponent<CanvasGroup>(); cg.blocksRaycasts = false;
                // le bandeau au-dessus de la carte qui grandit
                RectTransform band = UiKit.Rect("Forge maximale", face);
                Image paper = Img(band, "panneau_chemin", "Papier");
                UiKit.Stretch(paper.rectTransform);
                if (paper.sprite == null) paper.color = UiKit.Cream;
                Local(band, 0f, -FaceH * 0.5f - 46f, 360f, 64f);
                TextMeshProUGUI t = Txt(band, "<color=#c2412b><b><cspace=0.16em>FORGE MAXIMALE</cspace></b></color>\n<size=80%>la cuirasse arrive dans la main</size>", 22, UiKit.Ink, false, TextAlignmentOptions.Center);
                t.richText = true; t.raycastTarget = false;
                UiKit.Stretch(t.rectTransform);
                bool toHand = Flow != null && Flow.combat != null && Flow.combat.myHero == hero;
                Vector2 from = uw.center, high = new Vector2(Mathf.Clamp(uw.center.x, 260f, 1660f), 470f), to = toHand ? new Vector2(960f, 1010f) : uw.center;
                const float grow = 0.3f, hold = 1.3f, fly = 0.45f, big = 0.62f;
                float start = Now;
                Place(face, from.x, from.y, FaceW, FaceH);
                face.localScale = Vector3.one * 0.15f;
                _fezAnim.Add(now =>
                {
                    if (face == null) return false;
                    float k = now - start;
                    if (k < grow)
                    {
                        float e = 1f - Mathf.Pow(1f - k / grow, 3f);
                        Place(face, Mathf.Lerp(from.x, high.x, e), Mathf.Lerp(from.y, high.y, e), FaceW, FaceH);
                        face.localScale = Vector3.one * Mathf.Lerp(0.15f, big * 1.06f, e);
                        cg.alpha = Mathf.Clamp01(k / 0.12f);
                    }
                    else if (k < grow + hold)
                    {
                        float q = (k - grow) / hold;
                        Place(face, high.x, high.y - 6f * Mathf.Sin(q * Mathf.PI), FaceW, FaceH);
                        face.localScale = Vector3.one * Mathf.Lerp(big * 1.06f, big, Mathf.Clamp01(q * 4f));
                        cg.alpha = 1f;
                    }
                    else if (k < grow + hold + fly)
                    {
                        float e = (k - grow - hold) / fly; e = e * e;
                        band.gameObject.SetActive(false);
                        Place(face, Mathf.Lerp(high.x, to.x, e), Mathf.Lerp(high.y, to.y, e), FaceW, FaceH);
                        face.localScale = Vector3.one * Mathf.Lerp(big, toHand ? HandCardW / FaceW : 0.12f, e);
                        cg.alpha = 1f - e * (toHand ? 0.4f : 1f);
                    }
                    else { Destroy(face.gameObject); return false; }
                    return true;
                });
            });
            return at + 0.3f;
        }
    }
}
