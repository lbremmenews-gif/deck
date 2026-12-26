using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;
using FK = Deck.Rules.Flow.IntentKind;

namespace Deck.UI
{
    /// <summary>
    /// Éclats de carte : une carte peu commune ou plus rare qui apparaît (souvenirs, comptoir) joue la planche
    /// Resources/Eclats/eclat_rare (dessinée en blanc, teintée à la couleur de sa rareté). Peu commune : planche à 0,8, une fois, toujours
    /// derrière les cartes (jamais sur le texte d'une voisine), opacité 0,7. Légendaire et mythique : planche 1,25 fois
    /// plus grande, jouée deux fois, la carte tressaute (1,06), son plus riche. Les cartes arrivent une par une (0,12 s), la plus rare
    /// en dernier. Une carte améliorée joue Resources/Eclats/amelioration ; son texte passe à l'image 3. Fonds clairs : voile de papier.
    /// Repères : Docs/maquette-vfx/README.md, « Éclats de carte ».
    /// </summary>
    public sealed partial class CombatScreen
    {
        private const float EclatFps = 15f;
        private const int EclatImpact = 3, EclatFrames = 12, EclatCols = 4, EclatRows = 3;
        private static readonly Dictionary<string, Texture2D> EclatSheets = new Dictionary<string, Texture2D>();
        private readonly HashSet<string> _arrived = new HashSet<string>();

        /// <summary>Pour le test : nombre de planches d'éclat posées, la dernière (nom et rareté).</summary>
        public int DebugEclats;
        public string DebugLastEclat = "";
        public float DebugLastEclatAt = -10f;
        /// <summary>Captures : si la graine ne donne aucune carte rare, la dernière carte arrivée joue l'éclat de cette rareté.</summary>
        public string DebugEclatRarity = "";

        public static Texture2D EclatSheet(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (!EclatSheets.TryGetValue(name, out Texture2D t)) { t = Resources.Load<Texture2D>("Eclats/" + name); EclatSheets[name] = t; }
            return t;
        }

        private static int RarityRank(string r)
        {
            switch ((r ?? "").ToLowerInvariant())
            {
                case "peucommune": return 1;
                case "rare": return 2;
                case "legendaire": return 3;
                case "mythique": return 4;
                default: return 0;
            }
        }

        /// <summary>Le voile de papier clair (la scène reste à peine visible dessous), à partir de y = top.</summary>
        private RawImage PaperVeil(Transform parent, float alpha = 0.9f, float top = -60f)
        {
            RectTransform rt = UiKit.Rect("Voile de papier", parent);
            var ri = rt.gameObject.AddComponent<RawImage>();
            Texture2D t = DecorTex("fond_vote");
            ri.texture = t;
            if (t != null) ri.uvRect = new Rect(0f, 0.25f, 1f, 0.75f);
            ri.color = t != null ? new Color(1f, 1f, 1f, alpha) : new Color(0.902f, 0.875f, 0.8f, alpha);
            PlaceTL(rt, -60, top, StageW + 120, StageH + 60 - top);
            ri.raycastTarget = true;
            return ri;
        }

        /// <summary>
        /// Les cartes d'un écran arrivent une par une (0,12 s d'écart, la plus rare en dernier) ; celles peu communes ou plus rares
        /// jouent leur éclat. Une seule fois par écran : un nouveau dessin du même écran les pose directement.
        /// </summary>
        private void ArriveCards(string screen, List<(RectTransform face, float scale, string rarity, string id)> cards, float eclat = 0f)
        {
            string key = screen;
            if (!_arrived.Add(key)) return;
            var order = Enumerable.Range(0, cards.Count).OrderBy(i => RarityRank(cards[i].rarity)).ThenBy(i => i).ToList();
            float t0 = Now + 0.15f;
            // le rang le plus bas des cartes de l'écran : l'éclat d'une peu commune passe sous toutes, il ne couvre jamais le texte d'une voisine
            Transform layer = cards.Count > 0 && cards[0].face != null ? cards[0].face.parent : null;
            int bottom = cards.Where(c => c.face != null && c.face.parent == layer).Select(c => c.face.GetSiblingIndex()).DefaultIfEmpty(-1).Min();
            for (int k = 0; k < order.Count; k++)
            {
                var c = cards[order[k]];
                float at = t0 + k * 0.12f;
                RectTransform face = c.face;
                // pas de « ?? » sur un composant Unity : dans l'éditeur, GetComponent rend un faux « null » que « ?? » ne voit pas
                // (les essais EditMode tombaient sur « no CanvasGroup attached to Bagage 0 carte… »)
                CanvasGroup cg = face.GetComponent<CanvasGroup>();
                if (cg == null) cg = face.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = 0f;
                Vector2 home = face.anchoredPosition;
                string rarity = k == order.Count - 1 && DebugEclatRarity.Length > 0 && RarityRank(c.rarity) == 0 ? DebugEclatRarity : c.rarity;
                int rank = RarityRank(rarity);
                float baseScale = c.scale;
                float bumpAt = at + EclatImpact / EclatFps;
                _mapAnim.Add((now, st) =>
                {
                    if (face == null) return;
                    float u = Mathf.Clamp01((now - at) / 0.2f);
                    float e = 1f - (1f - u) * (1f - u) * (1f - u);
                    cg.alpha = u;
                    face.anchoredPosition = home + new Vector2(0f, -36f * (1f - e));
                    if (rank >= 3)
                    {
                        // la carte tressaute à l'impact de chaque passage (1,06 au plus)
                        float b = EclatBump(now - bumpAt) + EclatBump(now - bumpAt - EclatFrames / EclatFps);
                        if (b > 0f) face.localScale = new Vector3(baseScale * (1f + 0.06f * b), baseScale * (1f + 0.06f * b), 1f);
                    }
                });
                if (rank >= 1) SpawnEclat(face, eclat > 0f ? eclat : baseScale, rarity, at, bottom); // « eclat » : la taille de la planche quand la « carte » n'a pas la forme d'une carte
            }
        }

        private static float EclatBump(float t) => t < 0f || t > 0.3f ? 0f : Mathf.Sin(t / 0.3f * Mathf.PI);

        /// <summary>L'éclat d'une carte rare : teinté de la rareté, derrière la carte puis devant à l'image 3 ; deux passages pour les plus rares.</summary>
        private void SpawnEclat(RectTransform face, float scale, string rarity, float at, int bottom = -1)
        {
            Texture2D sheet = EclatSheet("eclat_rare");
            if (sheet == null) return;
            int rank = RarityRank(rarity);
            Color tint = RarityTint(rarity, out _) ?? Color.white;
            tint.a = 1f;
            // peu commune : planche à 0,8, jouée une fois, toujours derrière les cartes, opacité 0,7
            if (rank == 1) tint.a = 0.7f;
            float size = rank >= 3 ? 1.25f : rank == 1 ? 0.8f : 1f;
            int passes = rank >= 3 ? 2 : 1;
            for (int p = 0; p < passes; p++)
                // rare : derrière les cartes, comme la peu commune (au bazar, ses rayons passaient devant le texte des deux voisines,
                // captures du 12 décembre) ; seules les plus rares repassent devant à l'impact
                SheetOnCard(face, scale, sheet, tint, size, at + p * EclatFrames / EclatFps, "Éclat " + rarity, rank <= 2 ? Mathf.Max(0, bottom) : -1);
            At(at, () =>
            {
                if (rank >= 3) { Sfx.Play("palier"); Sfx.Play("bonus", 0.8f, 1.1f, 0.1f); Sfx.Play("bonus", 0.6f, 1.3f, EclatFrames / EclatFps); }
                else Sfx.Play("bonus", 0.7f, rank == 2 ? 1.1f : 1f);
            });
            DebugEclats++;
            DebugLastEclat = "eclat_rare " + rarity;
            DebugLastEclatAt = at;
        }

        /// <summary>Une planche 4 × 3 posée sur une carte (même repère que les coups : la carte occupe x 195..445, y 275..665) ; behindAt ≥ 0 : posée à ce rang, sous les cartes, et y reste.</summary>
        private void SheetOnCard(RectTransform face, float scale, Texture2D sheet, Color tint, float size, float t0, string name, int behindAt = -1)
        {
            RectTransform rt = UiKit.Rect(name, face.parent);
            rt.SetSiblingIndex(behindAt >= 0 ? behindAt : face.GetSiblingIndex());
            var ri = rt.gameObject.AddComponent<RawImage>();
            ri.texture = sheet; ri.raycastTarget = false; ri.enabled = false; ri.color = tint;
            ri.uvRect = new Rect(0, 0, 0, 0);
            float k = FaceW * scale / 250f * size;
            bool front = behindAt >= 0; // « derrière » : ne repasse jamais devant
            void Put()
            {
                if (face == null) return;
                Vector2 c = face.anchoredPosition;
                rt.anchorMin = face.anchorMin; rt.anchorMax = face.anchorMax; rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(640f * k, 800f * k);
                // le centre de la carte est 70 px sous le centre de l'image (repère 640 × 800)
                float py = face.pivot.y - 0.5f;
                rt.anchoredPosition = new Vector2(c.x - (face.pivot.x - 0.5f) * face.sizeDelta.x * face.localScale.x,
                    c.y + py * face.sizeDelta.y * face.localScale.y + 70f * k);
            }
            Put();
            var fx = new Fx { rt = rt, t0 = t0, life = EclatFrames / EclatFps + 0.05f };
            fx.tick = (f, t) =>
            {
                if (t < 0f || face == null) { ri.enabled = false; return; }
                ri.enabled = true;
                int fr = Mathf.Clamp(Mathf.FloorToInt(t * EclatFps), 0, EclatFrames - 1);
                ri.uvRect = new Rect(fr % EclatCols / (float)EclatCols, 1f - (fr / EclatCols + 1) / (float)EclatRows, 1f / EclatCols, 1f / EclatRows);
                if (!front && fr >= EclatImpact) { front = true; rt.SetAsLastSibling(); }
                Put();
            };
            _fxList.Add(fx);
        }

        // ------------------------------------------------------------------ amélioration

        private float _upAnimAt = -1f;
        private int _upAnimIdx = -1;

        /// <summary>AMÉLIORER : la carte seule au milieu, le trait de lumière et le « + » tamponné ; le texte change à l'image 3, puis on envoie.</summary>
        private void StartUpgrade(int idx)
        {
            _upAnimAt = Now;
            _upAnimIdx = idx;
            Sfx.Play("amelioration");
            _toyAt["enclume"] = Now + EclatImpact / EclatFps - 0.14f;   // le marteau de l'atelier frappe avec le tampon
            float t0 = _upAnimAt;
            At(t0 + EclatImpact / EclatFps, () => { Sfx.Play("marteau", 0.8f); if (_upAnimAt == t0) Redraw(); });
            At(t0 + EclatFrames / EclatFps + 0.45f, () =>
            {
                if (_upAnimAt != t0) return;
                _upAnimAt = -1f; _upPick = -1; _hotelView = 0;
                PlayFlow(FK.HotelAction, 1, idx);
            });
            Redraw();
        }

        private bool DrawUpgradeAnim(F.FlowView f)
        {
            if (_upAnimAt < 0f) return false;
            F.CardV pick = f.deck.FirstOrDefault(c => c.index == _upAnimIdx);
            if (pick == null) { _upAnimAt = -1f; return false; }
            HotelOverlay("UNE AMÉLIORATION OFFERTE", 880);
            bool after = Now >= _upAnimAt + EclatImpact / EclatFps;
            const float w = 330f;
            RectTransform face = Face(pick, 960f, 560f, w, after, out _, out _);
            Texture2D sheet = EclatSheet("amelioration");
            if (sheet != null) SheetOnCard(face, w / FaceW, sheet, Color.white, 1f, _upAnimAt, "Éclat amélioration");
            DebugLastEclat = "amelioration";
            DebugLastEclatAt = _upAnimAt;
            TextMeshProUGUI n = Txt(_phase, after ? pick.upName : pick.name, 28, after ? WsGold : UiKit.Cream, true, TextAlignmentOptions.Center, 4);
            Place(n.rectTransform, 960, 854, 800, 42);
            return true;
        }

        /// <summary>Captures : lance l'amélioration de la première carte améliorable (comme le bouton AMÉLIORER, sans l'envoyer).</summary>
        public bool DebugUpgradeEclat()
        {
            F.FlowView f = Flow;
            F.CardV c = f != null ? f.deck.FirstOrDefault(x => x.upgradable) : null;
            if (c == null) return false;
            _hotelView = 2;
            _upAnimAt = Now;
            _upAnimIdx = c.index;
            float t0 = _upAnimAt;
            At(t0 + EclatImpact / EclatFps, () => { if (_upAnimAt == t0) Redraw(); });
            At(t0 + EclatFrames / EclatFps + 0.45f, () => { if (_upAnimAt == t0) { _upAnimAt = -1f; Redraw(); } });
            Redraw();
            return true;
        }

        /// <summary>Captures : rejoue l'arrivée des cartes de l'écran en cours (souvenirs ou comptoir).</summary>
        public void DebugReplayArrival() { _arrived.Clear(); Redraw(); }
    }
}
