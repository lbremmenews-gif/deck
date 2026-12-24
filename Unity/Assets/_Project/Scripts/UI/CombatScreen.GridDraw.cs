using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Authority;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using F = Deck.Rules.Flow;
using FK = Deck.Rules.Flow.IntentKind;

namespace Deck.UI
{
    /// <summary>
    /// Le feutre sur la grande carte (demande de Loïc du 9 décembre : « permet à chacun de dessiner sur la carte et qu'on voie les
    /// tracés de feutre des autres joueurs »). Clic gauche maintenu sur le plateau : le trait suit la souris, à la couleur de ma classe,
    /// et part à l'hôte au relâchement. Clic droit sur le plateau : mon dernier trait s'efface. Un simple clic (sans glisser) garde
    /// son sens : voter une direction, viser un sabotage.
    /// Les traits de tous (flow.grid.strokes, en centièmes de case) sont peints dans une seule texture, posée sur chaque plateau
    /// dessiné (l'écran de la carte, la carte ouverte avec C, la scène du pas) : un trait qui arrive ne redessine pas l'écran.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private const int FeltPx = 792;        // côté de la texture des traits : le plateau de l'écran principal (9 cases de 88 px)
        private int _feltCols = 9, _feltRows = 9;                // la carte, en cases : 7 sur 7, 6 sur 6 ou 6 sur 5 selon l'étage, 9 sur 9 sur l'ancienne grande carte
        private int FeltSpan => Mathf.Max(1, Mathf.Max(_feltCols, _feltRows));   // la texture est carrée : elle couvre la plus grande dimension, en haut à gauche
        private float FeltUnits => 100f * FeltSpan;  // côté de la texture en unités de trait : une case = 100
        private float FeltScale => FeltSpan / 9f;    // les seuils du geste sont pensés en pixels d'écran : ils suivent la taille de la carte
        private static readonly Color FeltHalo = new Color(0.96f, 0.93f, 0.84f, 1f); // le liseré clair : le trait se lit aussi sur une case sombre
        private Texture2D _feltTex;
        private Color32[] _feltPix;
        private byte[] _feltMask;
        private string _feltSig = "";
        private readonly List<(RawImage img, RectTransform live, float size)> _feltLayers = new List<(RawImage, RectTransform, float)>();
        private readonly List<Vector2> _feltPts = new List<Vector2>(); // mon trait en cours, en unités de trait
        private RectTransform _feltBoard, _feltLive;
        private float _feltLiveSize;
        private bool _feltDown, _feltDrawing;
        private Vector2 _feltDownAt, _feltLastDot;
        private float _feltNoClickUntil = -1f, _feltLiveClearAt = -1f;
        private string _feltSentSig = "";

        /// <summary>Pour le test : traits de tous à l'écran, plateaux qui les montrent, traits envoyés par moi, traits effacés par moi.</summary>
        public int DebugFeltStrokes, DebugFeltLayers, DebugFeltSent, DebugFeltErased;
        /// <summary>Pour le test : la texture des traits a de l'encre (au moins un point peint).</summary>
        public bool DebugFeltInk;
        /// <summary>Pour le test : le crayon et son mot d'emploi sont posés à côté du plateau.</summary>
        public bool DebugFeltPen;

        /// <summary>Juste après un trait : le relâchement de la souris ne vote pas et ne vise pas un sabotage.</summary>
        private bool FeltJustDrew => Now < _feltNoClickUntil;

        /// <summary>L'encre du feutre : la couleur de la classe, un peu plus vive que sur le papier pour tenir sur les cases sombres.</summary>
        public static Color FeltInk(string classId)
        {
            switch (classId)
            {
                case "rat": return UiKit.Hex(0xd9472f);
                case "crapaud": return UiKit.Hex(0x58a063);
                case "hibou": return UiKit.Hex(0xe6a81a);
                case "serpent": return UiKit.Hex(0x3f74c9);
                case "poisson": return UiKit.Hex(0x45a8b4);
                case "chien": return UiKit.Hex(0xc27a44);
                default: return UiKit.Ink;
            }
        }

        private void EnsureFeltTex()
        {
            if (_feltTex != null) return;
            _feltTex = new Texture2D(FeltPx, FeltPx, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Feutres" };
            _feltPix = new Color32[FeltPx * FeltPx];
            _feltMask = new byte[FeltPx * FeltPx];
            _feltTex.SetPixels32(_feltPix);
            _feltTex.Apply(false);
            _feltSig = "";
        }

        /// <summary>
        /// La couche des traits d'un plateau (appelé par GridBoard, par-dessus les cases, sous les flèches).
        /// cases : les fonds de case qui reçoivent les gestes du feutre (null : ce plateau montre les traits sans qu'on y dessine).
        /// </summary>
        private void FeltLayer(Transform parent, float x0, float y0, float cell, IEnumerable<Image> cases)
        {
            EnsureFeltTex();
            // le plateau : exactement les cases ; il ne montre que sa part de la texture carrée (une carte de 6 sur 5 en laisse le bas vide)
            float size = FeltSpan * cell, u = _feltCols / (float)FeltSpan, w = _feltRows / (float)FeltSpan;
            RectTransform holder = UiKit.Rect("Feutres", parent);
            PlaceTL(holder, x0, y0, size * u, size * w);
            var ri = holder.gameObject.AddComponent<RawImage>();
            ri.raycastTarget = false;
            ri.texture = _feltTex;
            ri.uvRect = new Rect(0f, 1f - w, u, w);   // la texture monte du bas
            ri.color = Color.white;
            RectTransform live = UiKit.Rect("Mon feutre", parent);
            PlaceTL(live, x0, y0, size, size);
            _feltLayers.RemoveAll(l => l.img == null);
            _feltLayers.Add((ri, live, size));
            DebugFeltLayers = _feltLayers.Count;
            if (cases == null) return;
            foreach (Image bg in cases)
            {
                if (bg == null) continue;
                bg.raycastTarget = true;
                var surf = bg.gameObject.AddComponent<MapDrawSurface>();
                surf.down = e => FeltDown(holder, live, size, e);
                surf.drag = FeltDrag;
                surf.up = FeltUp;
            }
        }

        /// <summary>Le point de la souris en unités de trait (0 à 100 fois le nombre de cases sur chaque axe, y vers le bas).</summary>
        private Vector2 FeltPoint(RectTransform board, PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(board, e.position, e.pressEventCamera ?? e.enterEventCamera, out Vector2 lp);
            Rect r = board.rect;
            if (r.width < 1f || r.height < 1f) return Vector2.zero;
            return new Vector2(Mathf.Clamp01((lp.x - r.xMin) / r.width) * 100f * _feltCols, Mathf.Clamp01((r.yMax - lp.y) / r.height) * 100f * _feltRows);
        }

        private void FeltDown(RectTransform board, RectTransform live, float size, PointerEventData e)
        {
            if (_v == null || board == null) return;
            if (e.button == PointerEventData.InputButton.Right)
            {
                // clic droit : mon dernier trait s'en va (s'il y en a un)
                FeltClearLive();
                F.FlowView f = Flow;
                if (f != null && f.grid != null && f.grid.strokes.Any(s => s.player == _v.playerId))
                {
                    DebugFeltErased++;
                    Emit(PlayerIntent.Flow(_v.playerId, FK.MapErase, 1));
                    Sfx.Play("clic", 0.4f);
                }
                return;
            }
            if (e.button != PointerEventData.InputButton.Left) return;
            _feltBoard = board; _feltLive = live; _feltLiveSize = size;
            _feltDown = true; _feltDrawing = false;
            _feltPts.Clear();
            _feltDownAt = FeltPoint(board, e);
        }

        private void FeltDrag(PointerEventData e)
        {
            if (!_feltDown || _feltBoard == null || e.button != PointerEventData.InputButton.Left) return;
            Vector2 p = FeltPoint(_feltBoard, e);
            if (!_feltDrawing)
            {
                if ((p - _feltDownAt).magnitude < 22f * FeltScale) return; // moins de 19 px (un quart de case) : c'est encore un clic, la case le reçoit
                _feltDrawing = true;
                FeltClearLive();
                _feltPts.Add(_feltDownAt);
                _feltLastDot = _feltDownAt;
                FeltDot(_feltDownAt);
            }
            Vector2 last = _feltPts[_feltPts.Count - 1];
            if ((p - last).magnitude >= 12f * FeltScale) _feltPts.Add(p);
            // le trait se voit tout de suite chez moi : une pastille tous les 4 centièmes de case
            float d = (p - _feltLastDot).magnitude, gap = 4f * FeltScale;
            if (d >= gap)
            {
                int n = Mathf.FloorToInt(d / gap);
                Vector2 from = _feltLastDot;
                for (int i = 1; i <= n; i++) { _feltLastDot = Vector2.Lerp(from, p, i * gap / d); FeltDot(_feltLastDot); }
            }
        }

        private void FeltUp(PointerEventData e)
        {
            if (!_feltDown || e.button != PointerEventData.InputButton.Left) return;
            _feltDown = false;
            if (!_feltDrawing) return; // un simple clic : la case fait ce qu'elle a à faire
            _feltDrawing = false;
            _feltNoClickUntil = Now + 0.15f;
            FeltSend();
        }

        /// <summary>Mon trait part à l'hôte. La couche vive reste jusqu'à ce qu'il revienne dans la vue (ou 3 s).</summary>
        private void FeltSend()
        {
            if (_v == null || _feltPts.Count == 0) { FeltClearLive(); return; }
            if ((_feltLastDot - _feltPts[_feltPts.Count - 1]).magnitude > 2f) _feltPts.Add(_feltLastDot);
            if (_feltPts.Count < 2) _feltPts.Add(_feltPts[0] + new Vector2(1f, 0f));
            // l'hôte garde 40 points par trait : on lui en envoie 60 au plus, pris à pas régulier, les deux bouts compris
            var pts = new List<int>();
            int n = _feltPts.Count, keep = Mathf.Min(n, 60);
            for (int i = 0; i < keep; i++)
            {
                int k = keep == 1 ? 0 : Mathf.RoundToInt(i * (n - 1) / (float)(keep - 1));
                pts.Add(Mathf.RoundToInt(_feltPts[k].x)); pts.Add(Mathf.RoundToInt(_feltPts[k].y));
            }
            _feltSentSig = _feltSig;
            _feltLiveClearAt = Now + 3f;
            _feltPts.Clear();
            DebugFeltSent++;
            Emit(PlayerIntent.MapDraw(_v.playerId, pts));
        }

        private void FeltDot(Vector2 u)
        {
            if (_feltLive == null || _v == null) return;
            Image dot = Img(_feltLive, "trait_pastille", "Pastille");
            dot.raycastTarget = false;
            Color c = FeltInk(Flow != null ? Flow.classId : "");
            c.a = 0.9f;
            dot.color = c;
            float k = _feltLiveSize / FeltUnits;
            Local(dot.rectTransform, u.x * k - _feltLiveSize * 0.5f, u.y * k - _feltLiveSize * 0.5f, 10f, 10f);
        }

        private void FeltClearLive()
        {
            _feltLiveClearAt = -1f;
            foreach (var l in _feltLayers) if (l.live != null) UiKit.Clear(l.live);
        }

        /// <summary>Repeint les traits de tous quand ils changent (appelé à chaque vue). Ne redessine aucun écran.</summary>
        private void RefreshFelt()
        {
            F.FlowView f = Flow;
            _feltLayers.RemoveAll(l => l.img == null);
            DebugFeltLayers = _feltLayers.Count;
            if (f == null || f.grid == null || !f.grid.on) return;
            // le plateau où je dessinais vient d'être redessiné (un vote est arrivé) : mon trait part tel qu'il est
            if (_feltDown && _feltBoard == null)
            {
                _feltDown = false;
                if (_feltDrawing) { _feltDrawing = false; FeltSend(); }
            }
            _feltCols = Mathf.Max(1, f.grid.n); _feltRows = GridRows(f.grid);
            var sb = new System.Text.StringBuilder();
            sb.Append(_feltCols).Append('x').Append(_feltRows).Append('#');
            foreach (F.StrokeV s in f.grid.strokes)
            {
                sb.Append(s.player).Append(':').Append(s.pts.Count);
                if (s.pts.Count > 3) sb.Append('@').Append(s.pts[0]).Append(',').Append(s.pts[1]).Append('>').Append(s.pts[s.pts.Count - 2]).Append(',').Append(s.pts[s.pts.Count - 1]);
                sb.Append('|');
            }
            string sig = sb.ToString();
            // mon trait envoyé : la couche vive s'efface quand l'hôte l'a pris (la liste des traits a changé), ou au bout de 3 s
            if (_feltLiveClearAt > 0f && !_feltDown && (sig != _feltSentSig || Now > _feltLiveClearAt)) FeltClearLive();
            DebugFeltStrokes = f.grid.strokes.Count;
            EnsureFeltTex();
            if (sig != _feltSig) { _feltSig = sig; PaintFelt(f.grid.strokes); }
            foreach (var l in _feltLayers) if (l.img.texture != _feltTex) { l.img.texture = _feltTex; l.img.color = Color.white; }
        }

        /// <summary>Tous les traits dans la texture. Chaque trait : un liseré clair, puis l'encre, d'une couche égale (pas de cumul).</summary>
        private void PaintFelt(List<F.StrokeV> strokes)
        {
            Array.Clear(_feltPix, 0, _feltPix.Length);
            float k = FeltPx / FeltUnits;
            bool any = false;
            foreach (F.StrokeV s in strokes)
            {
                if (s.pts == null || s.pts.Count < 4) continue;
                var pts = new List<Vector2>();
                for (int i = 0; i + 1 < s.pts.Count; i += 2) pts.Add(new Vector2(s.pts[i] * k, s.pts[i + 1] * k));
                pts = Smooth(Smooth(pts));
                FeltPass(pts, 7.5f, FeltHalo, 0.62f);
                FeltPass(pts, 5f, FeltInk(s.classId), 0.92f);
                any = true;
            }
            DebugFeltInk = any;
            _feltTex.SetPixels32(_feltPix);
            _feltTex.Apply(false);
        }

        /// <summary>Un passage du feutre le long d'un trait : rayon r, encre ink, opacité alpha, la même sur tout le trait.</summary>
        private void FeltPass(List<Vector2> pts, float r, Color ink, float alpha)
        {
            int w = FeltPx, h = FeltPx;
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (Vector2 p in pts)
            {
                if (p.x < minX) minX = p.x; if (p.x > maxX) maxX = p.x;
                if (p.y < minY) minY = p.y; if (p.y > maxY) maxY = p.y;
            }
            int x0 = Mathf.Max(0, Mathf.FloorToInt(minX - r - 2f)), x1 = Mathf.Min(w - 1, Mathf.CeilToInt(maxX + r + 2f));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(minY - r - 2f)), y1 = Mathf.Min(h - 1, Mathf.CeilToInt(maxY + r + 2f));
            if (x1 < x0 || y1 < y0) return;
            for (int y = y0; y <= y1; y++) Array.Clear(_feltMask, y * w + x0, x1 - x0 + 1);
            // la couverture du trait : le plus fort des tampons ronds posés tous les 3 px
            FeltCover(pts[0], r);
            float carry = 0f;
            for (int i = 1; i < pts.Count; i++)
            {
                Vector2 a = pts[i - 1], b = pts[i];
                float len = (b - a).magnitude;
                if (len < 0.001f) continue;
                float t = 3f - carry;
                while (t <= len) { FeltCover(Vector2.Lerp(a, b, t / len), r); t += 3f; }
                carry = len - (t - 3f);
            }
            FeltCover(pts[pts.Count - 1], r);
            // l'encre posée sur la texture, d'après la couverture
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    byte m = _feltMask[y * w + x];
                    if (m == 0) continue;
                    float a = m / 255f * alpha;
                    int i = (h - 1 - y) * w + x; // la texture monte du bas
                    Color32 dst = _feltPix[i];
                    float da = dst.a / 255f, oa = a + da * (1f - a);
                    float kk = oa > 0f ? a / oa : 0f;
                    _feltPix[i] = new Color32(
                        (byte)Mathf.RoundToInt(Mathf.Lerp(dst.r / 255f, ink.r, kk) * 255f),
                        (byte)Mathf.RoundToInt(Mathf.Lerp(dst.g / 255f, ink.g, kk) * 255f),
                        (byte)Mathf.RoundToInt(Mathf.Lerp(dst.b / 255f, ink.b, kk) * 255f),
                        (byte)Mathf.RoundToInt(oa * 255f));
                }
        }

        private void FeltCover(Vector2 c, float r)
        {
            int w = FeltPx, h = FeltPx;
            int x0 = Mathf.Max(0, Mathf.FloorToInt(c.x - r - 1f)), x1 = Mathf.Min(w - 1, Mathf.CeilToInt(c.x + r + 1f));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(c.y - r - 1f)), y1 = Mathf.Min(h - 1, Mathf.CeilToInt(c.y + r + 1f));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float dx = x + 0.5f - c.x, dy = y + 0.5f - c.y;
                    float a = Mathf.Clamp01(r + 0.5f - Mathf.Sqrt(dx * dx + dy * dy));
                    if (a <= 0f) continue;
                    byte v = (byte)Mathf.RoundToInt(a * 255f);
                    int i = y * w + x;
                    if (v > _feltMask[i]) _feltMask[i] = v;
                }
        }

        /// <summary>
        /// Au-dessus du plateau de l'écran de la carte, à gauche : le crayon de ma classe, couché sur la page, et le mot « FEUTRE ».
        /// La bulle dit comment s'en servir. (x, y) : le milieu du crayon ; l'ensemble tient de x - 35 à x + 128, de y - 14 à y + 12.
        /// (Il était à cheval sur la pliure du livre, à x 896 : retour du PC, 10 décembre.)
        /// </summary>
        private void FeltPen(Transform parent, F.FlowView f, float x, float y)
        {
            DebugFeltPen = false;
            if (f == null) return;
            const string how = "Maintiens le clic sur la carte et dessine : tout le monde voit tes traits, à ta couleur. Clic droit sur la carte : ton dernier trait s'efface.";
            Image pen = Img(parent, "crayon_" + f.classId, "Feutre");
            if (pen.sprite != null)
            {
                // le feutre est couché sur la page (x - 35 à x + 35, y - 14 à y + 14), son nom et son trait de couleur à sa droite
                Place(pen.rectTransform, x, y, 28f, 70f);
                pen.rectTransform.localEulerAngles = new Vector3(0f, 0f, 90f);
                pen.raycastTarget = true;
                TipOnText(pen.rectTransform, "Le feutre", how);
            }
            else pen.enabled = false;
            TextMeshProUGUI lab = Txt(parent, "FEUTRE", 17, CountGrey, true, TextAlignmentOptions.Center, 1);
            lab.alignment = TextAlignmentOptions.MidlineLeft;
            Place(lab.rectTransform, x + 44f + 48f, y - 3f, 96f, 24f);
            lab.raycastTarget = true;
            TipOnText(lab.rectTransform, "Le feutre", how);
            RectTransform line = UiKit.Rect("Trait du feutre", parent);
            Place(line, x + 44f + 38f, y + 13f, 76f, 6f);
            var li = line.gameObject.AddComponent<Image>();
            li.sprite = _art != null ? _art.Ui("trait_pastille") : null;
            li.type = li.sprite != null && li.sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            li.raycastTarget = false;
            li.color = FeltInk(f.classId);
            DebugFeltPen = true;
        }

        /// <summary>Pour le test : un point du plateau de l'écran de la carte, en scène, d'après une position en cases (2.5 = le milieu de la 3e case).</summary>
        public Vector2 DebugGridPoint(float caseX, float caseY) => new Vector2(_gridOriginNow.x + caseX * _gridCellNow, _gridOriginNow.y + caseY * _gridCellNow);
    }
}
