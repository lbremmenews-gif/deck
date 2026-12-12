using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Deck.Authority;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;
using FK = Deck.Rules.Flow.IntentKind;

namespace Deck.UI
{
    /// <summary>
    /// Les fioles (potions) : trois poches par joueur. Les miennes dans la barre du haut (cliquables), celles des autres sous leur portrait ;
    /// bulle au survol (nom, texte). En combat : clic (aim 0), ou clic puis un ange (aim 1) ou un héros (aim 2) ; Échap ou clic droit annule.
    /// Hors combat : « donner à… » ou « jeter ». Fiole lancée : le flacon part en cloche et éclate en tache d'encre ; fiole bue : des bulles montent.
    /// Repères : Docs/maquette-vfx/README.md, « Fioles (8 décembre) ».
    /// </summary>
    public sealed partial class CombatScreen
    {
        private static readonly Dictionary<string, Texture2D> FioleTexs = new Dictionary<string, Texture2D>();
        private static readonly Color FioleViolet = UiKit.Hex(0x6b3fa0), FioleLiquid = UiKit.Hex(0x2b4f8f);

        private int _fioleAim = -1, _fioleAimKind, _fioleAimFrame = -1, _fioleMenu = -1;
        private TextMeshProUGUI _fiolePrompt;
        private readonly Dictionary<int, List<string>> _fioleSnapshot = new Dictionary<int, List<string>>();
        private readonly List<(int player, string id, string text)> _fiolesFound = new List<(int, string, string)>();
        private readonly List<(int slot, RectTransform rt)> _myFioleRts = new List<(int, RectTransform)>();

        private static Texture2D FioleTex(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (!FioleTexs.TryGetValue(id, out Texture2D t)) { t = Resources.Load<Texture2D>("Fioles/" + id); FioleTexs[id] = t; }
            return t;
        }

        /// <summary>Un flacon dessiné en code, dans la DA : col et bouchon, panse à l'encre sur papier, un peu de liquide.</summary>
        private void GenericFlask(Transform parent, float s, Color liquid)
        {
            Image neck = Img(parent, "__aucun", "Col"); neck.sprite = null; neck.color = UiKit.Ink;
            Local(neck.rectTransform, 0, -s * 0.28f, s * 0.24f, s * 0.34f);
            Image neckIn = Img(parent, "__aucun", "Col (papier)"); neckIn.sprite = null; neckIn.color = UiKit.Cream;
            Local(neckIn.rectTransform, 0, -s * 0.26f, s * 0.14f, s * 0.28f);
            Image cork = Img(parent, "__aucun", "Bouchon"); cork.sprite = null; cork.color = UiKit.Ochre;
            Local(cork.rectTransform, 0, -s * 0.44f, s * 0.26f, s * 0.1f);
            Image body = Img(parent, "pastille_nombre", "Panse"); body.color = UiKit.Ink;
            Local(body.rectTransform, 0, s * 0.12f, s * 0.7f, s * 0.7f);
            Image paper = Img(parent, "pastille_nombre", "Panse (papier)"); paper.color = UiKit.Cream;
            Local(paper.rectTransform, 0, s * 0.12f, s * 0.6f, s * 0.6f);
            Image liq = Img(parent, "pastille_nombre", "Liquide"); liq.color = liquid;
            Local(liq.rectTransform, 0, s * 0.18f, s * 0.44f, s * 0.44f);
        }

        /// <summary>Le flacon d'une fiole (image Resources/Fioles/&lt;id&gt; ou flacon dessiné), centré, côté s.</summary>
        private RectTransform FlaskArt(Transform parent, string id, bool louche, float s)
        {
            RectTransform holder = UiKit.Rect("Flacon", parent);
            holder.anchorMin = holder.anchorMax = new Vector2(0.5f, 0.5f);
            holder.sizeDelta = new Vector2(s, s);
            Texture2D tex = FioleTex(id);
            if (tex != null)
            {
                RectTransform rt = UiKit.Rect("Dessin", holder);
                var ri = rt.gameObject.AddComponent<RawImage>();
                ri.texture = tex; ri.raycastTarget = false;
                Local(rt, 0, 0, s, s);
            }
            else GenericFlask(holder, s, louche ? FioleViolet : FioleLiquid);
            return holder;
        }

        /// <summary>
        /// Une poche : la fiole (liseré violet si louche, doré si rare, bulle au survol) ou, vide, un contour pointillé.
        /// </summary>
        private RectTransform FioleIcon(Transform parent, F.FioleV fv, float cx, float cy, float s, bool tip = true, bool glow = false, bool onDark = false)
        {
            RectTransform holder = UiKit.Rect(fv == null ? "Poche vide" : "Fiole " + fv.name, parent);
            Place(holder, cx, cy, s, s);
            if (fv == null)
            {
                float d = Mathf.Max(3f, s * 0.12f), th = Mathf.Max(1.5f, s * 0.05f), half = s * 0.42f;
                for (float k = -half; k < half; k += d * 2f)
                {
                    foreach (var p in new[] { (k + d * 0.5f, -half, d, th), (k + d * 0.5f, half, d, th), (-half, k + d * 0.5f, th, d), (half, k + d * 0.5f, th, d) })
                    {
                        Image dash = Img(holder, "__aucun", "Pointillé"); dash.sprite = null; dash.color = onDark ? new Color(UiKit.Cream.r, UiKit.Cream.g, UiKit.Cream.b, 0.6f) : new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.55f);
                        Local(dash.rectTransform, p.Item1, p.Item2, p.Item3, p.Item4);
                    }
                }
                return holder;
            }
            if (glow)
            {
                Image g = Img(holder, "pastille_nombre", "Prête");
                g.color = new Color(TopGold.r, TopGold.g, TopGold.b, 0.45f);
                Local(g.rectTransform, 0, 0, s * 1.22f, s * 1.22f);
            }
            if (fv.louche || fv.rare)
            {
                Image ring = Img(holder, "pastille_nombre", "Liseré");
                ring.color = fv.louche ? FioleViolet : TopGold;
                Local(ring.rectTransform, 0, 0, s * 1.04f, s * 1.04f);
                Image inner = Img(holder, "pastille_nombre", "Fond");
                inner.color = UiKit.Hex(0xf1ead7);
                Local(inner.rectTransform, 0, 0, s * 0.9f, s * 0.9f);
            }
            RectTransform art = FlaskArt(holder, fv.id, fv.louche, s * (fv.louche || fv.rare ? 0.84f : 1f));
            art.anchoredPosition = Vector2.zero;
            if (tip) TipOnText(holder, fv.name, fv.text + (fv.louche ? "  (Louche : elle aide et elle abîme.)" : ""), "");
            return holder;
        }

        // ------------------------------------------------------------------ mes poches (barre du haut)

        private List<F.FioleV> MyFioles(PlayerView v, out int slots, out bool combat)
        {
            F.FlowView f = v.flow;
            F.SeatV me = f.seats.FirstOrDefault(s => s.player == v.playerId);
            slots = me != null ? me.fioleSlots : 0;
            combat = v.phase == "Combat" && f.combat != null && f.combat.heroes.Count > 0 && !f.combat.final;
            if (combat)
            {
                F.HeroV h = f.combat.heroes.FirstOrDefault(x => x.player == v.playerId);
                if (h != null) return h.fioles;
            }
            return me != null ? me.fioles : new List<F.FioleV>();
        }

        private string FioleSig(PlayerView v)
        {
            var sb = new StringBuilder("f");
            List<F.FioleV> mine = MyFioles(v, out int slots, out bool combat);
            foreach (F.FioleV fv in mine) sb.Append(fv.slot).Append(fv.id).Append(fv.usable ? '+' : '-');
            sb.Append(slots).Append(combat).Append('m').Append(_fioleMenu).Append('a').Append(_fioleAim);
            return sb.ToString();
        }

        /// <summary>Mes poches, de droite à gauche à partir de x. Rend le nouveau bord gauche.</summary>
        private float DrawMyFioleRack(PlayerView v, float x)
        {
            _myFioleRts.Clear();
            List<F.FioleV> list = MyFioles(v, out int slots, out bool combat);
            slots = Mathf.Max(slots, list.Count);
            if (slots <= 0) return x;
            x -= 12f;
            for (int k = slots - 1; k >= 0; k--)
            {
                x -= 44f;
                F.FioleV fv = list.FirstOrDefault(q => q.slot == k);
                if (fv == null && k < list.Count && list.All(q => q.slot == 0)) fv = list[k]; // vue sans numéros de poche
                bool usable = fv != null && combat && fv.usable;
                RectTransform rt = FioleIcon(_myRelics, fv, x + 22f, 32f, 40f, true, usable || (fv != null && _fioleAim == fv.slot), true);
                if (fv == null) continue;
                _myFioleRts.Add((fv.slot, rt));
                F.FioleV f = fv;
                Image hit = Img(rt, "__aucun", "Zone"); hit.sprite = null; hit.color = new Color(1, 1, 1, 0);
                UiKit.Stretch(hit.rectTransform);
                if (combat)
                {
                    if (usable) { MakeClickable(hit, () => ClickFiole(f)); HoverLift.Add(hit, rt, new Vector2(0f, 4f)); }
                }
                else
                {
                    MakeClickable(hit, () => { _fioleMenu = _fioleMenu == f.slot ? -1 : f.slot; _myRelicsSig = ""; UpdateBanner(); });
                    HoverLift.Add(hit, rt, new Vector2(0f, 4f));
                }
            }
            if (!combat && _fioleMenu >= 0)
            {
                var anchor = _myFioleRts.FirstOrDefault(p => p.slot == _fioleMenu);
                F.FioleV f = list.FirstOrDefault(q => q.slot == _fioleMenu);
                if (anchor.rt != null && f != null) FioleMenu(v, f, anchor.rt.anchoredPosition.x);
                else _fioleMenu = -1;
            }
            return x;
        }

        private void ClickFiole(F.FioleV f)
        {
            if (f.aim == 0) { PlayFlow(FK.UseFiole, f.slot, -1); return; }
            _fioleAim = f.slot;
            _fioleAimKind = f.aim;
            _fioleAimFrame = Time.frameCount;
            ShowFiolePrompt(f.aim == 1 ? "Lance « " + f.name + " » sur un ange" : "Qui boit « " + f.name + " » ? Clique un héros (toi compris)");
            _myRelicsSig = "";
            UpdateBanner();
        }

        private void ShowFiolePrompt(string text)
        {
            if (_fiolePrompt == null)
            {
                _fiolePrompt = Txt(_hud, "", 26, UiKit.Ink, true, TextAlignmentOptions.Center, 1);
                Place(_fiolePrompt.rectTransform, 960f, 850f, 1300f, 44f);
                _fiolePrompt.outlineWidth = 0.2f; _fiolePrompt.outlineColor = UiKit.Cream;
            }
            _fiolePrompt.text = text == null ? "" : text + "   ·   clic droit : annuler";
            _fiolePrompt.gameObject.SetActive(text != null);
        }

        /// <summary>Échap : ferme le choix de cible ou le petit menu d'une fiole. Vrai si quelque chose s'est fermé.</summary>
        private bool CancelFiole()
        {
            if (_fioleAim < 0 && _fioleMenu < 0) return false;
            _fioleAim = -1; _fioleMenu = -1;
            ShowFiolePrompt(null);
            _myRelicsSig = "";
            UpdateBanner();
            return true;
        }

        /// <summary>Le choix de la cible d'une fiole : un ange (aim 1) ou un héros (aim 2) sous la souris.</summary>
        private void HandleFioleAim(bool down, bool cancel, Vector2 m)
        {
            if (cancel) { CancelFiole(); return; }
            if (!down || Time.frameCount == _fioleAimFrame) return;
            foreach (UnitW u in _unitsById.Values)
            {
                if (u.root == null || !(_fioleAimKind == 1 ? u.monster : u.hero)) continue;
                if (!TryUnitRect(u.id, out Vector2 c, out Vector2 size)) continue;
                if (Mathf.Abs(m.x - c.x) > size.x * 0.5f || Mathf.Abs(m.y - c.y) > size.y * 0.5f) continue;
                int slot = _fioleAim;
                CancelFiole();
                PlayFlow(FK.UseFiole, slot, u.id);
                return;
            }
        }

        /// <summary>Hors combat : « donner à… » (un joueur par ligne, grisé si ses poches sont pleines) et « jeter ».</summary>
        private void FioleMenu(PlayerView v, F.FioleV f, float cx)
        {
            F.FlowView fl = v.flow;
            var others = fl.seats.Where(s => s.player != v.playerId).ToList();
            float w = 300f, rowH = 44f, h = 46f + others.Count * rowH + 56f;
            float left = Mathf.Clamp(cx - w * 0.5f, 12f, StageW - 12f - w);
            Image ink = Img(_myRelics, "__aucun", "Menu fiole"); ink.sprite = null; ink.color = UiKit.Ink;
            PlaceTL(ink.rectTransform, left, 62f, w, h);
            ink.raycastTarget = true;
            Image paper = Img(_myRelics, "__aucun", "Menu fiole (papier)"); paper.sprite = null; paper.color = UiKit.Cream;
            PlaceTL(paper.rectTransform, left + 3f, 65f, w - 6f, h - 6f);
            TextMeshProUGUI title = Txt(_myRelics, "DONNER « " + Caps(f.name) + " » À…", 17, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft, 2);
            PlaceTL(title.rectTransform, left + 16f, 72f, w - 32f, 32f);
            title.enableAutoSizing = true; title.fontSizeMin = 11; title.fontSizeMax = 17;
            float y = 108f;
            foreach (F.SeatV s in others)
            {
                bool full = s.fioles.Count >= Mathf.Max(1, s.fioleSlots);
                int to = s.player, slot = f.slot;
                Image row = Img(_myRelics, "__aucun", "Donner à " + s.name); row.sprite = null;
                row.color = full ? new Color(0.85f, 0.82f, 0.76f, 1f) : UiKit.Hex(0xe8dfc8);
                PlaceTL(row.rectTransform, left + 10f, y, w - 20f, rowH - 6f);
                Image sign = Img(_myRelics, "signe_" + s.classId, "Signe");
                Place(sign.rectTransform, left + 34f, y + (rowH - 6f) * 0.5f, 30, 30);
                TextMeshProUGUI nt = Txt(_myRelics, Caps(HeroName(s.classId)) + (full ? "  · poches pleines" : ""), 17, full ? CountGrey : UiKit.Ink, true, TextAlignmentOptions.MidlineLeft, 1);
                PlaceTL(nt.rectTransform, left + 58f, y, w - 76f, rowH - 6f);
                if (!full) { MakeClickable(row, () => { _fioleMenu = -1; PlayFlow(FK.PassFiole, slot, to); }); HoverLift.Add(row, row.rectTransform, new Vector2(4f, 0f)); }
                y += rowH;
            }
            int dropSlot = f.slot;
            Image drop = Img(_myRelics, "__aucun", "Jeter"); drop.sprite = null; drop.color = UiKit.Hex(0x2b2833);
            PlaceTL(drop.rectTransform, left + 10f, y + 6f, w - 20f, 40f);
            TextMeshProUGUI dt = Txt(drop.rectTransform, "JETER", 18, UiKit.Ochre, true, TextAlignmentOptions.Center, 3);
            dt.margin = Vector4.zero; UiKit.Stretch(dt.rectTransform);
            MakeClickable(drop, () => { _fioleMenu = -1; PlayFlow(FK.DropFiole, dropSlot); });
            HoverLift.Add(drop, drop.rectTransform, new Vector2(4f, 0f));
        }

        /// <summary>À chaque image : un clic droit ferme le menu d'une fiole hors combat.</summary>
        private void TickFioles()
        {
            if (_fioleMenu < 0 || !Application.isPlaying) return;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse != null && mouse.rightButton.wasPressedThisFrame) CancelFiole();
        }

        // ------------------------------------------------------------------ poches des autres

        /// <summary>Trois petites poches sous le portrait d'un autre joueur.</summary>
        private void OtherFioles(F.SeatV s, float cx, float y)
        {
            if (s == null) return;
            int slots = Mathf.Max(s.fioleSlots, s.fioles.Count);
            for (int k = 0; k < slots; k++)
            {
                F.FioleV fv = s.fioles.FirstOrDefault(q => q.slot == k);
                if (fv == null && k < s.fioles.Count && s.fioles.All(q => q.slot == 0)) fv = s.fioles[k];
                FioleIcon(_others, fv, cx + (k - (slots - 1) * 0.5f) * 21f, y, 19f);
            }
        }

        // ------------------------------------------------------------------ animations

        /// <summary>Après chaque vue : les fioles de chaque héros, pour savoir laquelle vient d'être utilisée.</summary>
        private void SnapshotFioles(PlayerView v)
        {
            if (v == null || !v.hasFlow || v.flow == null || v.flow.combat == null) return;
            foreach (F.HeroV h in v.flow.combat.heroes) _fioleSnapshot[h.id] = h.fioles.Select(q => q.id).ToList();
        }

        private string UsedFioleId(int heroId)
        {
            if (!_fioleSnapshot.TryGetValue(heroId, out List<string> before)) return "";
            var now = new List<string>();
            F.HeroV h = _v?.flow?.combat?.heroes.FirstOrDefault(x => x.id == heroId);
            if (h != null) now = h.fioles.Select(q => q.id).ToList();
            foreach (string id in now) before = before.Where((x, i) => i != before.IndexOf(id)).ToList();
            return before.FirstOrDefault() ?? "";
        }

        /// <summary>Ligne Buffed d'une fiole : lancée sur un ange, elle part en cloche et éclate ; bue, des bulles montent sur la carte.</summary>
        private float AnimateFiole(EventLine l, float at)
        {
            string id = UsedFioleId(l.sourceId);
            bool louche = l.vfx == "fiole_louche";
            if (_unitsById.TryGetValue(l.targetId, out UnitW tgt) && tgt.monster)
            {
                At(at, () => ThrowFiole(l.sourceId, l.targetId, id, louche));
                return at + 0.55f;
            }
            At(at, () => DrinkFiole(l.targetId, id, louche));
            return at + 0.3f;
        }

        private void ThrowFiole(int srcId, int tgtId, string id, bool louche)
        {
            if (!_unitsById.TryGetValue(tgtId, out UnitW tgt)) return;
            Vector2 from = _unitsById.TryGetValue(srcId, out UnitW src) ? src.center + new Vector2(0f, -src.h * 0.2f) : new Vector2(700f, 500f);
            Vector2 to = tgt.center + new Vector2(0f, -tgt.h * 0.1f);
            RectTransform rt = UiKit.Rect("Fiole lancée", _fx);
            FlaskArt(rt, id, louche, 78f).anchoredPosition = Vector2.zero;
            Place(rt, from.x, from.y, 78f, 78f);
            Sfx.Play("lancer", 0.6f);
            const float fly = 0.55f;
            var fx = new Fx { rt = rt, t0 = Now, life = fly };
            fx.tick = (f, t) =>
            {
                float q = Mathf.Clamp01(t / fly);
                Vector2 p = Vector2.Lerp(from, to, q) + new Vector2(0f, -220f * 4f * q * (1f - q)); // en cloche
                Place(rt, p.x, p.y, 78f, 78f);
                rt.localEulerAngles = new Vector3(0, 0, -q * 540f);
            };
            _fxList.Add(fx);
            At(Now + fly, () => InkSplat(to, louche));
            DebugFioleThrownAt = Now;
        }

        /// <summary>La tache d'encre : une grosse goutte, des éclaboussures autour, qui s'effacent.</summary>
        private void InkSplat(Vector2 at, bool louche)
        {
            if (Application.isPlaying) { Juice.Shake(6f, 0.2f); Sfx.Play("splash", 0.7f); }
            Color ink = louche ? FioleViolet : UiKit.Ink;
            var rng = new System.Random(Mathf.RoundToInt(at.x * 7f + at.y));
            for (int i = 0; i < 12; i++)
            {
                Image d = Img(_fx, "pastille_nombre", "Encre");
                d.color = ink;
                float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
                float dist = i == 0 ? 0f : 40f + (float)rng.NextDouble() * 90f;
                float size = i == 0 ? 120f : 14f + (float)rng.NextDouble() * 30f;
                Vector2 end = at + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) * 0.8f) * dist;
                RectTransform rt = d.rectTransform;
                var fx = new Fx { rt = rt, t0 = Now, life = 1.1f };
                fx.tick = (f, t) =>
                {
                    float grow = Ease(Mathf.Clamp01(t / 0.12f));
                    Vector2 p = Vector2.Lerp(at, end, grow);
                    float s = size * (0.4f + 0.6f * grow);
                    Place(rt, p.x, p.y, s, s * (i == 0 ? 0.82f : 1f));
                    d.color = new Color(ink.r, ink.g, ink.b, 0.92f * (1f - Mathf.Clamp01((t - 0.6f) / 0.5f)));
                };
                _fxList.Add(fx);
            }
        }

        private void DrinkFiole(int heroId, string id, bool louche)
        {
            if (!_unitsById.TryGetValue(heroId, out UnitW uw)) return;
            Vector2 c = uw.center;
            RectTransform flask = UiKit.Rect("Fiole bue", _fx);
            FlaskArt(flask, id, louche, 70f).anchoredPosition = Vector2.zero;
            var ff = new Fx { rt = flask, t0 = Now, life = 0.7f };
            ff.tick = (f, t) =>
            {
                float q = Mathf.Clamp01(t / 0.7f);
                Place(flask, c.x + 30f, c.y - uw.h * 0.42f - 20f * q, 70f, 70f);
                flask.localEulerAngles = new Vector3(0, 0, 20f + 110f * Ease(q));
                foreach (Graphic g in flask.GetComponentsInChildren<Graphic>()) { Color col = g.color; col.a = 1f - Mathf.Clamp01((q - 0.7f) / 0.3f); g.color = col; }
            };
            _fxList.Add(ff);
            Sfx.Play("boire", 0.6f);
            Color liquid = louche ? FioleViolet : FioleLiquid;
            var rng = new System.Random(heroId * 31 + 7);
            for (int i = 0; i < 12; i++)
            {
                Image b = Img(_fx, "pastille_nombre", "Bulle");
                float x0 = c.x + ((float)rng.NextDouble() - 0.5f) * uw.w * 0.7f;
                float y0 = c.y + uw.h * 0.4f;
                float size = 10f + (float)rng.NextDouble() * 16f;
                float delay = 0.25f + i * 0.06f, rise = uw.h * (0.6f + (float)rng.NextDouble() * 0.4f);
                RectTransform rt = b.rectTransform;
                Place(rt, x0, y0, 0, 0);
                var fx = new Fx { rt = rt, t0 = Now + delay, life = 1.0f };
                fx.tick = (f, t) =>
                {
                    if (t < 0f) return;
                    float q = Mathf.Clamp01(t / 1.0f);
                    Place(rt, x0 + Mathf.Sin(t * 9f + i) * 6f, y0 - rise * Ease(q), size, size);
                    b.color = new Color(liquid.r, liquid.g, liquid.b, 0.85f * (1f - q * q));
                };
                _fxList.Add(fx);
            }
        }

        // ------------------------------------------------------------------ écran des souvenirs : fioles trouvées

        private void CollectFiolesFound(IReadOnlyList<EventLine> lines)
        {
            if (lines == null) return;
            foreach (EventLine l in lines)
                if (l.kind == "fiole" && l.vfx == "fiole_trouvee") _fiolesFound.Add((l.sourceId, l.key, l.text));
        }

        /// <summary>Hauteur de la rangée des fioles trouvées sous le bilan (0 sans fiole) : l'écran des souvenirs descend d'autant.</summary>
        private float FiolesFoundRow => _fiolesFound.Count > 0 ? 52f : 0f;

        /// <summary>
        /// Une rangée à elle, sous le bilan et ses étiquettes (ENCHAÎNEMENT, PLUS GROS COUP, jusqu'à y 357) : un petit flacon et
        /// « … trouve une fiole » par fiole trouvée, centrés en y 392.
        /// </summary>
        private void DrawFiolesFound(F.FlowView f)
        {
            int n = Mathf.Min(4, _fiolesFound.Count);
            if (n == 0) return;
            const float cy = 392f, step = 440f;
            for (int i = 0; i < n; i++)
            {
                var it = _fiolesFound[i];
                float x = 960f + (i - (n - 1) * 0.5f) * step;
                RectTransform flask = UiKit.Rect("Fiole trouvée", _phase);
                Place(flask, x - 180f, cy, 40f, 40f);
                FlaskArt(flask, it.id, false, 40f).anchoredPosition = Vector2.zero;
                // « X trouve une fiole : « Nom ». » en haut, ce qu'elle fait en petit dessous
                string text = it.text ?? "";
                int cut = text.IndexOf("». ", StringComparison.Ordinal);
                string head = cut >= 0 ? text.Substring(0, cut + 1) : text;
                string rest = cut >= 0 ? text.Substring(cut + 3) : "";
                TextMeshProUGUI t = Txt(_phase, head, 17, UiKit.Ink, false, TextAlignmentOptions.MidlineLeft);
                t.enableAutoSizing = true; t.fontSizeMin = 11; t.fontSizeMax = 17;
                PlaceTL(t.rectTransform, x - 152f, cy - 24f, 370f, 24f);
                if (rest.Length == 0) { t.rectTransform.anchoredPosition += new Vector2(0f, -12f); continue; }
                TextMeshProUGUI e = Txt(_phase, rest, 13, UiKit.Ink, false, TextAlignmentOptions.TopLeft);
                e.textWrappingMode = TextWrappingModes.Normal;
                e.enableAutoSizing = true; e.fontSizeMin = 9; e.fontSizeMax = 13;
                e.fontStyle = FontStyles.Italic;
                e.color = new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.75f);
                PlaceTL(e.rectTransform, x - 152f, cy + 1f, 370f, 26f);
            }
        }

        /// <summary>Captures : ajoute une fiole trouvée à l'écran des souvenirs (si le combat n'en a pas donné).</summary>
        public void DebugFioleFound()
        {
            if (_fiolesFound.Count > 0) return;
            var cat = Deck.Rules.Arcana.ArcanaContent.Build().Fioles;
            var fd = cat.Values.First();
            _fiolesFound.Add((_v != null ? _v.playerId : 0, fd.Id, "Le Hibou trouve une fiole : « " + fd.Name + " ». " + fd.Text));
            Redraw();
        }

        /// <summary>Comptoir du Colporteur : les fioles, aux places libres à droite (après les tampons) ; grisées si mes poches sont pleines.</summary>
        private void DrawShopFioles(F.FlowView f, List<F.ShopItemV> flasks, int stampsUsed)
        {
            // au bazar de Salem (décor sombre, armoire à trois planches) : mêmes cases que les mentions, puis la rangée du bas à gauche de la corbeille
            float[,] spots = _bazar ? new float[,] { { 1500, 280 }, { 1700, 280 }, { 1500, 470 }, { 1700, 470 }, { 1450, 660 }, { 1750, 660 } } : new float[,] { { 1500, 330 }, { 1680, 330 }, { 1770, 560 }, { 1410, 560 }, { 1500, 470 }, { 1680, 470 } };
            F.SeatV me = f.seats.FirstOrDefault(s => s.player == _v.playerId);
            bool full = me != null && me.fioles.Count >= Mathf.Max(1, me.fioleSlots);
            for (int i = 0; i < flasks.Count; i++)
            {
                int si = Mathf.Min(stampsUsed + i, spots.GetLength(0) - 1);
                F.ShopItemV it = flasks[i];
                float cx = spots[si, 0], cy = spots[si, 1];
                bool ok = it.price <= f.gold && !full;
                var fv = new F.FioleV { id = it.id, name = it.name, text = it.text, rare = it.rare, louche = it.louche };
                RectTransform icon = FioleIcon(_phase, fv, cx, cy, 120f);
                if (it.sold || full)
                {
                    var cg = icon.gameObject.AddComponent<CanvasGroup>();
                    cg.alpha = 0.38f;
                }
                TextMeshProUGUI nm = Txt(_phase, Caps(it.name), 15, UiKit.Cream, true, TextAlignmentOptions.Center, 1);
                Place(nm.rectTransform, cx, cy + (_bazar ? 84f : 70f), 170f, 22f);
                nm.enableAutoSizing = true; nm.fontSizeMin = 10; nm.fontSizeMax = 15;
                if (_bazar && si >= 4)
                {
                    // Planche du bas, de part et d'autre de « OUBLIER » : le nom tient dans l'armoire (x 1400 à 1810), sur deux lignes
                    // s'il le faut. Sur une ligne de 170 px il sortait du meuble des deux côtés (capture du 12 décembre).
                    // Deux lignes bien détachées (elles se touchaient), un peu plus haut pour rester loin de l'étiquette du prix.
                    Place(nm.rectTransform, si == 4 ? 1475f : 1735f, cy + 78f, 146f, 34f);
                    nm.textWrappingMode = TextWrappingModes.Normal;
                    nm.fontSizeMin = 9; nm.fontSizeMax = 12; nm.lineSpacing = 6f;
                }
                if (full && !it.sold)
                {
                    TextMeshProUGUI pf = Txt(_phase, "poches pleines", 14, UiKit.Hex(0xb9ac8f), false, TextAlignmentOptions.Center);
                    Place(pf.rectTransform, cx, cy - 72f, 170f, 20f);
                }
                if (!it.sold && ok)
                {
                    F.ShopItemV item = it;
                    Image hit = Img(icon, "__aucun", "Zone"); hit.sprite = null; hit.color = new Color(1, 1, 1, 0);
                    UiKit.Stretch(hit.rectTransform);
                    MakeClickable(hit, () => BuyItem(item));
                    HoverLift.Add(hit, icon, new Vector2(0f, -6f));
                }
                PriceTag(cx + 6f, cy + (_bazar ? 118f : 104f), it.price, ok, it.sold);
            }
        }

        /// <summary>Pour le test : le centre (scène) de ma poche k, et l'heure du dernier lancer.</summary>
        public Vector2 DebugFiolePos(int slot)
        {
            foreach (var p in _myFioleRts) if (p.slot == slot && p.rt != null) return StageRectOf(p.rt).center;
            return new Vector2(-1f, -1f);
        }
        public float DebugFioleThrownAt = -10f;
        public bool DebugFioleAiming => _fioleAim >= 0;
        public Vector2 DebugUnitCenter(int id) => _unitsById.TryGetValue(id, out UnitW u) ? u.center : new Vector2(-1f, -1f);
    }
}
