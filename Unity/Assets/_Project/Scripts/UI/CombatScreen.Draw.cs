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
    /// Tracer sur la carte du chapitre : chacun dessine à la couleur de sa classe pour proposer un chemin.
    /// Clic gauche maintenu sur la feuille (ailleurs que sur une étape) : le trait se voit tout de suite chez moi et part à l'hôte
    /// au relâchement. Clic droit : j'efface mes traits. Les traits de tous (flow.map.strokes) passent sur les pointillés, sous les étapes.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private const float SheetX = 340f, SheetY = 80f, SheetW = 1248f, SheetH = 1000f;
        private readonly List<(RawImage img, RectTransform live)> _strokeLayers = new List<(RawImage, RectTransform)>();
        private string _strokeSig = "";
        private Texture2D _strokeTex;
        private Color32[] _strokePx;
        private readonly List<Vector2> _livePts = new List<Vector2>();
        private RectTransform _liveRt;
        private Vector2 _liveLastDot;
        private bool _drawing;
        private float _liveClearAt = -1f;
        private int _liveMineCount = -1;
        private Image _pencil;
        private bool _pencilOn;

        public static Color ClassInk(string classId)
        {
            switch (classId)
            {
                case "rat": return UiKit.Hex(0xc2412b);
                case "crapaud": return UiKit.Hex(0x4f7d55);
                case "hibou": return UiKit.Hex(0xd49a16);
                case "serpent": return UiKit.Hex(0x2b4f8f);
                case "poisson": return UiKit.Hex(0x3f8f9a);
                case "chien": return UiKit.Hex(0xa5683a);
                default: return UiKit.Ink;
            }
        }

        /// <summary>La couche des traits d'une feuille de carte (appelé par MapSheet, entre les pointillés et les étapes).</summary>
        private void StrokeLayer(Transform parent, Image sheet)
        {
            RectTransform holder = UiKit.Rect("Tracés", parent);
            PlaceTL(holder, SheetX, SheetY, SheetW, SheetH);
            var ri = holder.gameObject.AddComponent<RawImage>();
            ri.raycastTarget = false;
            RectTransform live = UiKit.Rect("Mon trait", parent);
            UiKit.Stretch(live);
            _strokeLayers.RemoveAll(l => l.img == null);
            _strokeLayers.Add((ri, live));
            _liveRt = live;
            var surf = sheet.gameObject.AddComponent<MapDrawSurface>();
            surf.down = e => OnDrawDown(parent as RectTransform, e);
            surf.drag = e => OnDrawDrag(parent as RectTransform, e);
            surf.up = e => OnDrawUp(e);
            surf.enter = () => _pencilOn = true;
            surf.exit = () => _pencilOn = false;
            _strokeSig = null; // une feuille neuve : même sans aucun trait, il faut lui donner sa texture (sinon elle reste toute blanche)
            RefreshStrokes();
        }

        private static Vector2 StagePoint(RectTransform parent, PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, e.position, e.pressEventCamera ?? e.enterEventCamera, out Vector2 lp);
            Rect r = parent.rect;
            return new Vector2(lp.x - r.xMin, r.yMax - lp.y);
        }

        private void OnDrawDown(RectTransform parent, PointerEventData e)
        {
            if (_v == null || parent == null) return;
            if (e.button == PointerEventData.InputButton.Right)
            {
                ClearLive();
                Emit(PlayerIntent.Flow(_v.playerId, FK.MapErase));
                Sfx.Play("clic", 0.4f);
                return;
            }
            if (e.button != PointerEventData.InputButton.Left) return;
            ClearLive();
            _drawing = true;
            Vector2 p = StagePoint(parent, e);
            _livePts.Add(p);
            _liveLastDot = p;
            LiveDot(p);
        }

        private void OnDrawDrag(RectTransform parent, PointerEventData e)
        {
            if (!_drawing || parent == null) return;
            Vector2 p = StagePoint(parent, e);
            p.x = Mathf.Clamp(p.x, SheetX + 6f, SheetX + SheetW - 6f);
            p.y = Mathf.Clamp(p.y, SheetY + 6f, SheetY + SheetH - 6f);
            Vector2 last = _livePts[_livePts.Count - 1];
            if ((p - last).magnitude >= 12f) _livePts.Add(p);
            // Le trait se voit tout de suite : une pastille tous les 4 px.
            float d = (p - _liveLastDot).magnitude;
            if (d >= 4f)
            {
                int n = Mathf.FloorToInt(d / 4f);
                Vector2 from = _liveLastDot;
                for (int i = 1; i <= n; i++) { _liveLastDot = Vector2.Lerp(from, p, i * 4f / d); LiveDot(_liveLastDot); }
            }
        }

        private void OnDrawUp(PointerEventData e)
        {
            if (!_drawing) return;
            _drawing = false;
            if (_v == null || _livePts.Count == 0) { ClearLive(); return; }
            Vector2 end = _liveLastDot;
            if ((end - _livePts[_livePts.Count - 1]).magnitude > 2f) _livePts.Add(end);
            if (_livePts.Count < 2) _livePts.Add(_livePts[0] + new Vector2(1f, 0f));
            var pts = new List<int>();
            foreach (Vector2 p in _livePts.Take(60)) { pts.Add(Mathf.RoundToInt(p.x)); pts.Add(Mathf.RoundToInt(p.y)); }
            F.FlowView f = Flow;
            _liveMineCount = f != null ? f.map.strokes.Count(s => s.player == _v.playerId) : 0;
            _liveClearAt = Now + 3f;
            _livePts.Clear();
            Emit(PlayerIntent.MapDraw(_v.playerId, pts));
        }

        private void LiveDot(Vector2 p)
        {
            if (_liveRt == null || _v == null) return;
            Image dot = Img(_liveRt, "trait_pastille", "Pastille");
            dot.raycastTarget = false;
            Color c = ClassInk(Flow != null ? Flow.classId : "");
            c.a = 0.82f;
            dot.color = c;
            Place(dot.rectTransform, p.x, p.y, 10.5f, 10.5f);
        }

        private void ClearLive()
        {
            _livePts.Clear();
            _liveClearAt = -1f;
            foreach (var l in _strokeLayers) if (l.live != null) UiKit.Clear(l.live);
        }

        /// <summary>Redessine les traits de tous quand ils changent (appelé à chaque vue et à chaque feuille dessinée).</summary>
        private void RefreshStrokes()
        {
            F.FlowView f = Flow;
            _strokeLayers.RemoveAll(l => l.img == null);
            if (f == null || f.map == null) return;
            var sb = new System.Text.StringBuilder();
            foreach (F.StrokeV s in f.map.strokes) { sb.Append(s.player).Append(':').Append(s.pts.Count); if (s.pts.Count > 1) sb.Append('@').Append(s.pts[0]).Append(',').Append(s.pts[1]); sb.Append('|'); }
            string sig = sb.ToString();
            // Mon trait envoyé : la couche vive s'efface quand l'hôte l'a pris (ou au bout de 3 s).
            if (_liveClearAt > 0f && _v != null && (f.map.strokes.Count(s => s.player == _v.playerId) != _liveMineCount || Now > _liveClearAt) && !_drawing)
            {
                _liveClearAt = -1f;
                foreach (var l in _strokeLayers) if (l.live != null) UiKit.Clear(l.live);
            }
            if (sig == _strokeSig) return;
            _strokeSig = sig;
            PaintStrokes(f.map.strokes);
            foreach (var l in _strokeLayers) { l.img.texture = _strokeTex; l.img.color = Color.white; }
        }

        /// <summary>Les traits peints dans une texture de la taille de la feuille : pastilles rondes tous les 4 px le long du trait lissé.</summary>
        private void PaintStrokes(List<F.StrokeV> strokes)
        {
            int w = (int)SheetW, h = (int)SheetH;
            if (_strokeTex == null)
            {
                _strokeTex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Tracés" };
                _strokePx = new Color32[w * h];
            }
            Array.Clear(_strokePx, 0, _strokePx.Length);
            for (int si = 0; si < strokes.Count; si++)
            {
                F.StrokeV s = strokes[si];
                if (s.pts == null || s.pts.Count < 2) continue;
                var pts = new List<Vector2>();
                for (int i = 0; i + 1 < s.pts.Count; i += 2) pts.Add(new Vector2(s.pts[i] - SheetX, s.pts[i + 1] - SheetY));
                pts = Smooth(Smooth(pts));
                Color ink = ClassInk(s.classId);
                var rng = new System.Random(s.player * 7919 + s.pts.Count * 31 + s.pts[0] * 3 + s.pts[1]);
                Stamp(pts[0], ink, rng, w, h);
                float carry = 0f;
                for (int i = 1; i < pts.Count; i++)
                {
                    Vector2 a = pts[i - 1], b = pts[i];
                    float len = (b - a).magnitude;
                    float t = 4f - carry;
                    while (t <= len) { Stamp(Vector2.Lerp(a, b, t / len), ink, rng, w, h); t += 4f; }
                    carry = len - (t - 4f);
                }
            }
            _strokeTex.SetPixels32(_strokePx);
            _strokeTex.Apply(false);
        }

        private static List<Vector2> Smooth(List<Vector2> p)
        {
            if (p.Count < 3) return p;
            var o = new List<Vector2> { p[0] };
            for (int i = 0; i + 1 < p.Count; i++)
            {
                o.Add(Vector2.Lerp(p[i], p[i + 1], 0.25f));
                o.Add(Vector2.Lerp(p[i], p[i + 1], 0.75f));
            }
            o.Add(p[p.Count - 1]);
            return o;
        }

        private void Stamp(Vector2 c, Color ink, System.Random rng, int w, int h)
        {
            c.x += (float)(rng.NextDouble() * 2.0 - 1.0);
            c.y += (float)(rng.NextDouble() * 2.0 - 1.0);
            const float r = 5.2f, alpha = 0.82f; // 9 px de trait plein, bord adouci
            int x0 = Mathf.FloorToInt(c.x - r - 1), x1 = Mathf.CeilToInt(c.x + r + 1);
            int y0 = Mathf.FloorToInt(c.y - r - 1), y1 = Mathf.CeilToInt(c.y + r + 1);
            for (int y = Mathf.Max(0, y0); y <= Mathf.Min(h - 1, y1); y++)
                for (int x = Mathf.Max(0, x0); x <= Mathf.Min(w - 1, x1); x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - c.x) * (x + 0.5f - c.x) + (y + 0.5f - c.y) * (y + 0.5f - c.y));
                    float a = Mathf.Clamp01(r + 0.5f - d) * alpha;
                    if (a <= 0f) continue;
                    int i = (h - 1 - y) * w + x; // la texture monte du bas
                    Color32 dst = _strokePx[i];
                    float da = dst.a / 255f, oa = a + da * (1f - a);
                    float k = oa > 0f ? a / oa : 0f;
                    _strokePx[i] = new Color32(
                        (byte)Mathf.RoundToInt(Mathf.Lerp(dst.r / 255f, ink.r, k) * 255f),
                        (byte)Mathf.RoundToInt(Mathf.Lerp(dst.g / 255f, ink.g, k) * 255f),
                        (byte)Mathf.RoundToInt(Mathf.Lerp(dst.b / 255f, ink.b, k) * 255f),
                        (byte)Mathf.RoundToInt(oa * 255f));
                }
        }

        /// <summary>Sous « CHOISISSEZ LE CHEMIN » : comment tracer, et la couleur de chacun.</summary>
        private void DrawHowToDraw(Transform parent, F.FlowView f)
        {
            Image box = Img(parent, "panneau_chemin", "Propose un chemin");
            PlaceTL(box.rectTransform, 30, 552, 288, 252);
            if (box.sprite == null) { box.color = UiKit.Cream; UiKit.InkOutline(box.gameObject, 4f); }
            TextMeshProUGUI t = Txt(parent, "PROPOSE UN CHEMIN", 17, UiKit.Ink, true, TextAlignmentOptions.Center, 2);
            t.enableAutoSizing = true; t.fontSizeMin = 13; t.fontSizeMax = 17;
            Place(t.rectTransform, 174, 590, 250, 30);
            TextMeshProUGUI h = Txt(parent, "Maintiens le clic et dessine.\nClic droit : efface tes traits.", 16, UiKit.Ink, false, TextAlignmentOptions.Center);
            Place(h.rectTransform, 174, 632, 270, 46);
            int i = 0;
            foreach (F.SeatV s in f.seats)
            {
                float y = 690f + (i / 2) * 50f, x = 70f + (i % 2) * 140f;
                Image sign = Img(parent, "signe_" + s.classId, "Couleur de " + s.name);
                Place(sign.rectTransform, x, y, 36, 36);
                RectTransform line = UiKit.Rect("Trait " + s.classId, parent);
                PlaceTL(line, x + 26f, y - 3f, 70f, 7f);
                var li = line.gameObject.AddComponent<Image>();
                li.sprite = _art != null ? _art.Ui("trait_pastille") : null;
                li.type = Image.Type.Sliced;
                li.raycastTarget = false;
                li.color = ClassInk(s.classId);
                if (li.sprite != null && li.sprite.border == Vector4.zero) li.type = Image.Type.Simple;
                i++;
            }
        }

        /// <summary>Le crayon de ma classe suit la souris sur la feuille (pointe au point 20 × 96 de l'image 40 × 100).</summary>
        private void TickPencil()
        {
            bool show = _pencilOn && _strokeLayers.Any(l => l.img != null && l.img.isActiveAndEnabled) && Flow != null && _topStage != null;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (!show || mouse == null)
            {
                if (_pencil != null && _pencil.gameObject.activeSelf) { _pencil.gameObject.SetActive(false); GameCursor.Pencil = false; }
                return;
            }
            if (_pencil == null)
            {
                RectTransform rt = UiKit.Rect("Crayon", _topStage);
                _pencil = rt.gameObject.AddComponent<Image>();
                _pencil.raycastTarget = false;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.04f);
                rt.sizeDelta = new Vector2(40f, 100f);
            }
            Sprite sp = _art != null ? _art.Ui("crayon_" + Flow.classId) : null;
            if (sp == null) { if (_pencil.gameObject.activeSelf) { _pencil.gameObject.SetActive(false); GameCursor.Pencil = false; } return; }
            _pencil.sprite = sp;
            Canvas cv = _topStage.GetComponentInParent<Canvas>();
            Camera cam = cv != null && cv.renderMode != RenderMode.ScreenSpaceOverlay ? cv.worldCamera : null;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_topStage, mouse.position.ReadValue(), cam, out Vector2 lp);
            _pencil.rectTransform.anchoredPosition = lp;
            _pencil.rectTransform.SetAsLastSibling();
            if (!_pencil.gameObject.activeSelf) _pencil.gameObject.SetActive(true);
            GameCursor.Pencil = true; // le crayon remplace la main d'ange (et la souris de Windows) le temps de dessiner
        }

        /// <summary>Pour les essais : la feuille de carte affichée (celle de la carte ouverte en priorité).</summary>
        public GameObject DebugMapSheet()
        {
            for (int i = _strokeLayers.Count - 1; i >= 0; i--)
                if (_strokeLayers[i].img != null && _strokeLayers[i].img.isActiveAndEnabled)
                {
                    Transform sheet = _strokeLayers[i].img.transform.parent.Find("Feuille");
                    if (sheet != null) return sheet.gameObject;
                }
            return null;
        }
    }

    /// <summary>Reçoit les gestes de la souris sur la feuille de carte.</summary>
    public sealed class MapDrawSurface : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler, IBeginDragHandler
    {
        public Action<PointerEventData> down, drag, up;
        public Action enter, exit;
        public void OnPointerDown(PointerEventData e) => down?.Invoke(e);
        public void OnBeginDrag(PointerEventData e) { }
        public void OnDrag(PointerEventData e) => drag?.Invoke(e);
        public void OnPointerUp(PointerEventData e) => up?.Invoke(e);
        public void OnPointerEnter(PointerEventData e) => enter?.Invoke();
        public void OnPointerExit(PointerEventData e) => exit?.Invoke();
    }
}

namespace Deck.UI
{
    public sealed partial class CombatScreen
    {
        /// <summary>Pour les essais de vrais clics : un point de la scène 1920 × 1080 en pixels d'écran.</summary>
        public Vector2 DebugStageToScreen(Vector2 p)
        {
            Vector3 world = _stage.TransformPoint(new Vector3(p.x - StageW * 0.5f, StageH * 0.5f - p.y, 0f));
            Canvas cv = _stage.GetComponentInParent<Canvas>();
            Camera cam = cv != null && cv.renderMode != RenderMode.ScreenSpaceOverlay ? cv.worldCamera : null;
            return RectTransformUtility.WorldToScreenPoint(cam, world);
        }
        public int DebugHotelView => _hotelView;
        public int DebugEscapeSeen; public string DebugEscapeBranch = "";
        public string DebugEscapeState => "Échap vus " + DebugEscapeSeen + " (" + DebugEscapeBranch + ") ; fiole " + _fioleAim + "/" + _fioleMenu + " ; clavier " + (UnityEngine.InputSystem.Keyboard.current != null ? UnityEngine.InputSystem.Keyboard.current.name : "aucun") + " ; bloqué " + InputBlocked + " ; collection " + _colOpen + " ; fenêtre " + _popupOpen + " ; souvenir " + (_memoryLayer != null ? _memoryLayer.childCount : -1) + " ; vue hôtel " + _hotelView + " ; phase " + (Flow != null ? ((F.FlowPhase)Flow.phase).ToString() : "?");
        public bool DebugHovering => _hover != null;
        public int DebugHoverSlot => _hover != null ? _handOrder.IndexOf(_hover) : -1;
        public float DebugHandW => HandW(_handOrder.Count);
        public bool DebugAimingCard => _aimCard != null;
        public bool DebugPencil => _pencil != null && _pencil.gameObject.activeSelf;
        public int DebugHandCount => _handOrder.Count;
        /// <summary>Pour l'invité au clic : pourquoi une carte n'a pas été jouée (jouable, coût, énergie, choix d'une 2e carte, visée, état).</summary>
        public string DebugCardState(int flowIndex)
        {
            CardW c = _handOrder.FirstOrDefault(x => x.data != null && x.data.instanceId == flowIndex);
            if (c == null) return "absente de la main";
            var fc = FlowCard(flowIndex);
            return "jouable " + c.data.playable + ", coût " + c.data.cost + ", énergie " + (_v != null ? _v.energy : -1) + ", choix 2e carte " + (fc != null && fc.pick == 1) + ", invite de choix " + (_pickCard != null) + ", visée " + (_aimCard != null) + ", état " + c.state + ", en attente " + _pendingPlay.Contains(flowIndex) + ", saisie bloquée " + InputBlocked;
        }
        /// <summary>Où la carte i est affichée en ce moment (elle peut encore voler vers sa place).</summary>
        public Vector2 DebugHandPosNow(int i) => i >= 0 && i < _handOrder.Count ? _handOrder[i].pos : new Vector2(-999, -999);
        /// <summary>Pour l'invité au clic : les boutons du souvenir (reward:i) et des votes d'événement (event:i), en scène.</summary>
        public readonly Dictionary<string, RectTransform> DebugTargets = new Dictionary<string, RectTransform>();
        private void DebugTarget(string key, Graphic g) { if (g != null) DebugTargets[key] = g.rectTransform; }
        public Vector2 DebugTargetStage(string key) => DebugTargets.TryGetValue(key, out RectTransform rt) && rt != null && rt.gameObject.activeInHierarchy ? StageRectOf(rt).center : new Vector2(-999, -999);
        public int DebugHandSlotOf(int flowIndex) => _handOrder.FindIndex(x => x.data != null && x.data.instanceId == flowIndex);
        public Vector2 DebugUnitPos(int id) => _unitsById.TryGetValue(id, out UnitW u) && u.root != null ? u.shownCenter : new Vector2(-999, -999);
        public void DebugCancelAim() => CancelAim();
        public Vector2 DebugHandPos(int i)
        {
            if (i < 0 || i >= _handOrder.Count) return new Vector2(-999, -999);
            HandTarget(_handOrder[i], out Vector2 p, out _, out _);
            return p;
        }
    }
}
