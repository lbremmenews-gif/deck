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
    /// La Main sur le chemin : map.nodes[i].hand marque les étapes où elle attend (toute une colonne). Au repos, l'image main_chemin
    /// (512 × 800, le poignet en haut) plane au-dessus de cette colonne, le poignet coupé par le haut de l'écran, avec « LA MAIN ».
    /// Quand on y entre (ligne « main », clé « main_s_abat ») : la carte revient par-dessus l'écran, main_chemin_levee un quart de
    /// seconde, puis main_chemin_abattue tombe sur les pions avec une secousse ; puis la carte s'efface et le combat commence.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private const string HandFallName = "La Main s'abat";
        private Dictionary<int, Vector2> _mapPos = new Dictionary<int, Vector2>();
        private bool _handFalling;
        public int DebugMapHand;
        public int DebugHandFalls;
        public string DebugHandFallSprite = "";

        /// <summary>Le rectangle de la main au-dessus des étapes données : centre x, bas (le bout des doigts), largeur, hauteur.</summary>
        private static Rect HandRect(List<Vector2> pts, float tipOffset, float tipFrac)
        {
            // tipFrac : où tombe le bout des doigts dans l'image (bas opaque / 800) ; le poignet sort par le haut de l'écran
            float x = pts.Average(p => p.x), tip = pts.Min(p => p.y) + tipOffset;
            float h = Mathf.Max(560f, (tip + 40f) / tipFrac), w = h * 512f / 800f;
            return new Rect(x - w * 0.5f, tip - h * tipFrac, w, h);
        }

        private Image HandImage(Transform parent, string sprite, Rect r)
        {
            Image im = Img(parent, sprite, "Main " + sprite);
            if (im.sprite == null) return null;
            im.color = Color.white;
            im.preserveAspect = false;
            PlaceTL(im.rectTransform, r.x, r.y, r.width, r.height);
            return im;
        }

        /// <summary>Appelé par MapSheet : la Main au repos au-dessus de sa colonne, si elle attend encore.</summary>
        private void MapHand(Transform parent, F.FlowView f, Dictionary<int, Vector2> pos)
        {
            _mapPos = pos;
            // seulement tant qu'on n'a pas atteint sa colonne
            var handCols = new HashSet<int>(f.map.nodes.Where(n => n.hand).Select(n => n.column));
            if (f.map.nodes.Any(n => handCols.Contains(n.column) && (n.state == 1 || n.state == 2))) return;
            var pts = f.map.nodes.Where(n => n.hand && pos.ContainsKey(n.id)).Select(n => pos[n.id]).ToList();
            if (pts.Count == 0) return;
            Rect r = HandRect(pts, -58f, 587f / 800f);
            if (HandImage(parent, "main_chemin", r) == null) return;
            DebugMapHand++;
            HandLabel(parent, pts);
        }

        private void HandLabel(Transform parent, List<Vector2> pts)
        {
            float x = pts.Max(p => p.x) + 70f, y = pts.Average(p => p.y);
            TextMeshProUGUI t = Txt(parent, "LA MAIN", 26, UiKit.Red, true, TextAlignmentOptions.MidlineLeft, 6);
            t.outlineWidth = 0.25f; t.outlineColor = UiKit.Cream;
            PlaceTL(t.rectTransform, x, y - 18f, 200f, 36f);
            t.rectTransform.localEulerAngles = new Vector3(0, 0, 4f);
        }

        /// <summary>La Main s'abat : la carte par-dessus l'écran, la main levée 0,25 s, puis abattue avec une secousse, puis la carte s'efface.</summary>
        private void HandFall(F.FlowView f)
        {
            if (f == null || f.map == null || f.map.nodes.Count == 0 || _topStage == null) return;
            Transform old = _topStage.Find(HandFallName);
            if (old != null) Destroy(old.gameObject);
            RectTransform root = UiKit.Rect(HandFallName, _topStage);
            UiKit.Stretch(root);
            var cg = root.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = true;
            Image veil = Img(root, "__aucun", "Voile");
            veil.sprite = null;
            veil.color = new Color(0.114f, 0.102f, 0.137f, 0.7f);
            PlaceTL(veil.rectTransform, -200, -200, StageW + 400, StageH + 400);
            veil.raycastTarget = true;
            _handFalling = true;
            try { MapSheet(root, _v, f, false); } finally { _handFalling = false; }
            // les étapes de la Main : celles où l'on se tient (la colonne de l'étape actuelle)
            F.NodeV here = f.map.nodes.FirstOrDefault(n => n.state == 2);
            var col = f.map.nodes.Where(n => (here != null ? n.column == here.column : n.hand) && _mapPos.ContainsKey(n.id)).Select(n => _mapPos[n.id]).ToList();
            if (col.Count == 0) { Destroy(root.gameObject); return; }
            Rect up = HandRect(col, -120f, 571f / 800f), down = HandRect(col, 18f, 723f / 800f);
            Image raised = HandImage(root, "main_chemin_levee", up);
            Image struck = HandImage(root, "main_chemin_abattue", down);
            HandLabel(root, col);
            DebugHandFalls++;
            DebugHandFallSprite = "main_chemin_levee";
            if (struck != null) struck.enabled = false;
            Sfx.Play("ange_elan", 0.8f, 0.7f);
            float t0 = Now;
            const float fall = 0.12f;
            var fx = new Fx { rt = root, t0 = t0, life = 2.2f };
            fx.tick = (ff, t) =>
            {
                if (root == null) return;
                if (t >= 0.25f && struck != null)
                {
                    if (raised != null) raised.enabled = false;
                    struck.enabled = true;
                    DebugHandFallSprite = "main_chemin_abattue";
                    float k = Mathf.Clamp01((t - 0.25f) / fall);
                    float y0 = down.y - 220f;
                    struck.rectTransform.anchoredPosition = new Vector2(down.x + down.width * 0.5f, -(Mathf.Lerp(y0, down.y, k * k) + down.height * 0.5f));
                }
                cg.alpha = t < 1.55f ? 1f : Mathf.Clamp01(1f - (t - 1.55f) / 0.45f);
            };
            _fxList.Add(fx);
            At(t0 + 0.25f + fall, () =>
            {
                if (!Application.isPlaying) return;
                Juice.Shake(26f, 0.5f); Juice.HitStop(0.1f); Juice.Flash(UiKit.Cream, 0.35f, 0.1f);
                Sfx.Play("marteau", 1f, 0.6f);
            });
            At(t0 + 2.05f, () => { if (root != null) Destroy(root.gameObject); });
        }

        /// <summary>Pour le test : rejouer la chute de la Main sur la carte actuelle.</summary>
        public void DebugHandFall() => HandFall(Flow);
    }
}
