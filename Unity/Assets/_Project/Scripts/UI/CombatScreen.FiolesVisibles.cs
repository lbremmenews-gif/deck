using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Deck.Authority;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// « Bois-moi » : les fioles qu'on voit (demande de Loïc du 13 décembre : « les potions, les objets à usage unique, ne sont pas assez
    /// visibles ; peut-être mettre une note quand on en a une ; étonne-moi »).
    ///  - En combat, mes fioles quittent la barre et pendent à des ficelles sous elle, aux crochets x 1486, 1570 et 1654 (les mêmes x que
    ///    les poches hors combat), flacons de 104 px sur un halo de papier. Elles se balancent ; plus fort, avec une lueur, quand je peux
    ///    m'en servir. Elles descendent au début de chaque combat et remontent dans leur poche à la fin.
    ///  - Au bon moment (un allié à terre, le coup qui vient me met à terre, un ange à achever, peu de PV, un gardien au premier tour),
    ///    la fiole utile toque deux fois et tend une étiquette « BOIS-MOI » / « LANCE-MOI » / « VERSE-MOI » qui dit pourquoi, avec une
    ///    manicule. Une étiquette par tour au plus, jamais deux fois la même raison dans un combat, jamais pendant que le Lecteur parle.
    ///  - Une fiole reçue (souvenirs d'un combat, événement, Manchot, cadeau d'un allié) s'annonce au milieu de l'écran sur une fiche
    ///    (« NOUVELLE FIOLE », son nom, ce qu'elle fait), puis file dans sa poche. Achetée au bazar : elle saute du comptoir dans la poche.
    /// Place : x 1436 à 1704, y 62 à 236 (étiquette comprise), à gauche des boutons du possédé (x 1708) et au-dessus des bulles
    /// d'intention des anges (y 241). Si une bulle entre dans ce coin (la Main de Dieu seule : y 141), les fioles rapetissent et
    /// l'étiquette passe à gauche. Maquette : Docs/maquette-vfx/fiolesmaquette.js ; pièces : fiolesvisibles.js.
    /// </summary>
    public sealed partial class CombatScreen
    {
        // ------------------------------------------------------------------ géométrie

        /// <summary>Les crochets, juste sous la barre du haut (son sombre s'arrête vers y 64).</summary>
        private const float HookY = 62f;
        private const float PocketStep = 84f, PocketRight = 1654f, PocketW = 68f, PocketH = 60f;
        /// <summary>Côté de l'image d'un flacon suspendu (le dessin en occupe 60 à 85 %) ; en petit quand une bulle d'ange entre dans le coin.</summary>
        private const float HangBig = 104f, HangSmall = 76f;

        private static float PocketX(int k, int slots)
        {
            int n = Mathf.Max(1, slots);
            return PocketRight - (n - 1 - Mathf.Clamp(k, 0, n - 1)) * PocketStep;
        }

        /// <summary>Où la ficelle s'attache sur chaque dessin (Resources/Fioles/&lt;id&gt;.png) : x du point le plus haut, haut et bas du dessin, en fractions de l'image.</summary>
        private static readonly Dictionary<string, Vector3> FlaskTops = new Dictionary<string, Vector3>
        {
            { "bis_repetita", new Vector3(0.496f, 0.172f, 0.938f) }, { "bouillon", new Vector3(0.486f, 0.098f, 0.934f) },
            { "cafe_de_sacristie", new Vector3(0.455f, 0.125f, 0.938f) }, { "colle_a_hosties", new Vector3(0.670f, 0.051f, 0.938f) },
            { "eau_benite", new Vector3(0.500f, 0.117f, 0.938f) }, { "eau_de_vie", new Vector3(0.494f, 0.125f, 0.938f) },
            { "eau_du_bain", new Vector3(0.576f, 0.207f, 0.938f) }, { "encens_liquide", new Vector3(0.496f, 0.039f, 0.934f) },
            { "fond_de_calice", new Vector3(0.533f, 0.160f, 0.934f) }, { "huile_de_coude", new Vector3(0.768f, 0.141f, 0.934f) },
            { "larmes_de_crocodile", new Vector3(0.494f, 0.094f, 0.938f) }, { "liqueur_des_peres", new Vector3(0.496f, 0.074f, 0.938f) },
            { "philtre_du_lundi", new Vector3(0.678f, 0.121f, 0.941f) }, { "sirop_de_cierge", new Vector3(0.676f, 0.055f, 0.938f) },
            { "tisane", new Vector3(0.498f, 0.105f, 0.938f) }, { "vin_de_messe", new Vector3(0.486f, 0.082f, 0.938f) },
            { "vinaigre", new Vector3(0.500f, 0.156f, 0.934f) },
        };
        private static Vector3 FlaskTop(string id) => id != null && FlaskTops.TryGetValue(id, out Vector3 t) ? t : new Vector3(0.5f, 0.12f, 0.93f);

        private static readonly Color FiolePaper = UiKit.Hex(0xf1ead7);

        /// <summary>Le catalogue des fioles (construit une fois : ArcanaContent.Build refait tout le contenu du jeu).</summary>
        private static Dictionary<string, Deck.Rules.Arcana.Fiole> _fioleCatalog;
        private static Dictionary<string, Deck.Rules.Arcana.Fiole> FioleCatalog => _fioleCatalog ?? (_fioleCatalog = Deck.Rules.Arcana.ArcanaContent.Build().Fioles);

        private RectTransform _rackLayer, _arriveLayer;

        // ------------------------------------------------------------------ les fioles suspendues (combat)

        private sealed class HangW
        {
            public string key, id;
            public int slot;
            public F.FioleV fv;
            public RectTransform root;    // pivot au crochet : c'est lui qui se balance
            public RectTransform cord;    // la ficelle, du crochet au flacon
            public RectTransform body;    // le flacon et sa lueur ; pivot à l'attache
            public RectTransform bottom;  // un repère au pied du dessin (où s'attache l'étiquette)
            public RectTransform hit;     // la zone cliquable (le dessin)
            public Image glow;
            public CanvasGroup group;     // les autres flacons pâlissent pendant qu'on en vise un
            public float x, targetX, len, size, bornAt = -10f, knockAt = -10f, phase;
            public bool usable, aimed, over, landed = true;
        }

        private readonly List<HangW> _hangs = new List<HangW>();
        private readonly Dictionary<string, (Vector2 pos, float at)> _hangGone = new Dictionary<string, (Vector2, float)>();
        private Image _rackHalo;
        private bool _rackOn, _rackSmall;
        private float _packUntil = -10f, _lastFioleView = -10f, _rackCheckAt = -10f;
        private bool _packRedraw;

        /// <summary>Les fioles pendent sous la barre : en combat, pour un héros (pas pour celui qui tient Melchisédech).</summary>
        private bool RackOn(PlayerView v)
        {
            if (v == null || !v.hasFlow || v.flow == null || v.phase != "Combat" || v.over) return false;
            F.CombatV c = v.flow.combat;
            if (c == null || c.iAmBoss || c.heroes.Count == 0) return false;
            return c.heroes.Any(h => h.player == v.playerId);
        }

        /// <summary>Après chaque vue : met les fioles suspendues à jour (nouvelles qui descendent, utilisées qui partent, les autres qui glissent).</summary>
        private void SyncFioleRack(PlayerView v, bool animate, bool seatChanged)
        {
            if (_rackLayer == null) return;
            _lastFioleView = Now;
            if (seatChanged)
            {
                bool had = _hangs.Count > 0;
                ClearRack(); _noteSaid.Clear();
                // la barre a été dessinée pendant que les fioles de l'autre place pendaient encore : ses poches attendaient un vol qui ne vient pas
                if (had) { _myRelicsSig = ""; UpdateBanner(); }
            }
            if (!RackOn(v))
            {
                if (_hangs.Count > 0) PackRack(animate && !seatChanged);
                _rackOn = false;
                HideFioleNote(false);
                return;
            }
            List<F.FioleV> list = MyFioles(v, out int slots, out bool usableNow).OrderBy(q => q.slot).ToList();
            slots = Mathf.Max(slots, list.Count);
            bool fresh = !_rackOn;
            if (fresh) { _noteSaid.Clear(); _noteRound = -1; }
            _rackOn = true;
            bool small = RackCrowded(HangBig), rebuilt = false;
            if (small != _rackSmall) { _rackSmall = small; ClearRack(); rebuilt = true; }
            var keys = new List<string>();
            var seen = new Dictionary<string, int>();
            foreach (F.FioleV fv in list) { seen.TryGetValue(fv.id, out int n); seen[fv.id] = n + 1; keys.Add(fv.id + "#" + n); }
            for (int i = _hangs.Count - 1; i >= 0; i--)
            {
                HangW h = _hangs[i];
                if (keys.Contains(h.key)) continue;
                // partie (lancée ou bue) : le vol part d'ici (ThrowFiole, DrinkFiole)
                _hangGone[h.id] = (HangCenter(h), Now);
                if (h.root != null) DestroyNow(h.root.gameObject);
                _hangs.RemoveAt(i);
                if (_noteHangKey == h.key) HideFioleNote(false);
            }
            for (int i = 0; i < list.Count; i++)
            {
                F.FioleV fv = list[i];
                string key = keys[i];
                float hx = PocketX(fv.slot, slots);
                HangW h = _hangs.FirstOrDefault(q => q.key == key);
                if (h == null)
                {
                    // nouveau combat : les flacons sortent de la barre l'un après l'autre ; une fiole qui arrive en plein combat
                    // descend seule de son crochet ; changement de siège ou de taille : tout de suite
                    float born = !animate || rebuilt ? -10f : fresh ? Now + 0.35f + i * 0.13f : Now + 0.05f;
                    h = MakeHang(fv, key, hx, born);
                    _hangs.Add(h);
                }
                h.fv = fv; h.slot = fv.slot; h.targetX = hx;
                h.usable = usableNow && fv.usable;
                h.aimed = _fioleAim >= 0 && _fioleAim == fv.slot;
                h.hit.GetComponent<Image>().raycastTarget = h.usable;
            }
            if (_rackHalo == null)
            {
                _rackHalo = Img(_rackLayer, "fiole_halo", "Halo des fioles");
                _rackHalo.rectTransform.SetAsFirstSibling();
            }
            _rackHalo.gameObject.SetActive(_hangs.Count > 0);
            TickFioleRack(Now);
        }

        /// <summary>Une fiole suspendue : la ficelle, le flacon (accroché par son point le plus haut), sa lueur, sa zone cliquable et sa bulle.</summary>
        private HangW MakeHang(F.FioleV fv, string key, float x, float bornAt)
        {
            float s = _rackSmall ? HangSmall : HangBig;
            var h = new HangW { key = key, id = fv.id, fv = fv, slot = fv.slot, x = x, targetX = x, bornAt = bornAt, size = s, landed = bornAt < 0f };
            h.len = _rackSmall ? 8f : 14f + (fv.slot % 2) * 5f;
            h.phase = (fv.slot * 1.9f + fv.id.Length * 0.41f) % 6.28f;
            h.root = UiKit.Rect("Fiole suspendue · " + fv.name, _rackLayer);
            h.root.anchorMin = h.root.anchorMax = new Vector2(0f, 1f);
            h.root.pivot = new Vector2(0.5f, 1f);
            h.root.sizeDelta = new Vector2(s, h.len + s);
            h.root.anchoredPosition = new Vector2(x, -HookY);
            h.group = h.root.gameObject.AddComponent<CanvasGroup>();

            Image cord = Img(h.root, "__aucun", "Ficelle"); cord.sprite = null;
            cord.color = new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.9f);
            h.cord = cord.rectTransform;
            h.cord.anchorMin = h.cord.anchorMax = new Vector2(0.5f, 1f);
            h.cord.pivot = new Vector2(0.5f, 1f);
            h.cord.sizeDelta = new Vector2(2.2f, h.len);
            h.cord.anchoredPosition = Vector2.zero;

            h.body = UiKit.Rect("Flacon", h.root);
            h.body.anchorMin = h.body.anchorMax = new Vector2(0.5f, 1f);
            h.body.pivot = new Vector2(0.5f, 1f);
            h.body.sizeDelta = new Vector2(s, s);
            h.body.anchoredPosition = new Vector2(0f, -h.len);

            Vector3 t = FlaskTop(fv.id);
            float cx = s * (0.5f - t.x), cy = s * (t.y - 0.5f); // centre de l'image, l'attache en (0, 0)
            h.glow = Img(h.body, "fiole_halo", "Lueur");
            h.glow.rectTransform.anchorMin = h.glow.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            h.glow.rectTransform.sizeDelta = new Vector2(s * 1.25f, s * 1.25f);
            h.glow.rectTransform.anchoredPosition = new Vector2(cx, cy - s * 0.06f);
            h.glow.color = new Color(TopGold.r, TopGold.g, TopGold.b, 0f);

            RectTransform art = FlaskArt(h.body, fv.id, fv.louche, s);
            art.anchorMin = art.anchorMax = new Vector2(0.5f, 1f);
            art.anchoredPosition = new Vector2(cx, cy);

            float drawH = (t.z - t.y) * s;
            h.bottom = UiKit.Rect("Pied du flacon", h.body);
            h.bottom.anchorMin = h.bottom.anchorMax = new Vector2(0.5f, 1f);
            h.bottom.sizeDelta = new Vector2(2f, 2f);
            h.bottom.anchoredPosition = new Vector2(cx, -drawH);

            Image hit = Img(h.body, "__aucun", "Zone"); hit.sprite = null; hit.color = new Color(1f, 1f, 1f, 0f);
            h.hit = hit.rectTransform;
            h.hit.anchorMin = h.hit.anchorMax = new Vector2(0.5f, 1f);
            h.hit.sizeDelta = new Vector2(s * 0.78f, drawH + 6f);
            h.hit.anchoredPosition = new Vector2(cx, -drawH * 0.5f);
            HangW me = h;
            // à cible : la flèche part dès l'appui (CombatScreen.FioleArrow.cs) ; sans cible : la fiole agit au clic
            MakeClickable(hit, () => { if (me.usable && me.fv != null && me.fv.aim == 0) ClickFiole(me.fv); });
            hit.gameObject.AddComponent<FiolePress>().press = () => PressFiole(me);
            hit.raycastTarget = false;
            string how = fv.aim == 1 ? "Clique-la, puis clique un ange au bout de la flèche." : fv.aim == 2 ? "Clique-la, puis clique qui la boit au bout de la flèche (toi compris)." : "Clique-la : elle agit tout de suite.";
            TipOnText(h.hit, fv.name, fv.text + (fv.louche ? "  (Louche : elle aide et elle abîme.)" : "") + "\n<i>Elle est gratuite et ne sert qu'une fois. " + how + "</i>", "");
            return h;
        }

        /// <summary>Le centre du dessin d'une fiole suspendue, sur la scène.</summary>
        private Vector2 HangCenter(HangW h) => h.hit != null ? StageRectOf(h.hit).center : new Vector2(h.x, HookY + 60f);

        /// <summary>Une bulle d'intention d'ange (ou le panneau du possédé) entre dans le coin des fioles : elles passent en petit.</summary>
        private bool RackCrowded(float size)
        {
            float bottom = HookY + 19f + size * 0.9f + 62f; // pied des flacons, puis l'étiquette (y 236 en grand) ; les bulles des anges commencent à y 241
            var zone = new Rect(PocketX(0, 3) - 62f, HookY, PocketStep * 2f + 124f, bottom - HookY);
            foreach (UnitW u in _unitsById.Values)
            {
                if (!u.monster || u.bubble == null || !u.bubble.gameObject.activeInHierarchy) continue;
                if (StageRectOf(u.bubble).Overlaps(zone)) return true;
            }
            return false;
        }

        /// <summary>Fin du combat : chaque flacon remonte dans sa poche de la barre (les poches restent vides le temps du vol).</summary>
        private void PackRack(bool animate)
        {
            int n = 0;
            float slots = Mathf.Max(3, _hangs.Count);
            foreach (HangW h in _hangs.OrderBy(q => q.slot))
            {
                if (animate && _arriveLayer != null && h.root != null)
                {
                    Vector2 from = HangCenter(h), to = new Vector2(PocketX(h.slot, (int)slots), 32f);
                    float delay = 0.08f + n * 0.07f, s0 = h.size * 0.86f;
                    RectTransform fly = UiKit.Rect("Fiole qui remonte", _arriveLayer);
                    FlaskArt(fly, h.id, h.fv != null && h.fv.louche, s0).anchoredPosition = Vector2.zero;
                    Place(fly, from.x, from.y, s0, s0);
                    var fx = new Fx { rt = fly, t0 = Now, life = delay + 0.45f };
                    fx.tick = (f, t) =>
                    {
                        float q = Ease(Mathf.Clamp01((t - delay) / 0.42f));
                        Vector2 p = Vector2.Lerp(from, to, q) + new Vector2(0f, -40f * 4f * q * (1f - q));
                        float s = Mathf.Lerp(s0, 54f, q);
                        Place(fly, p.x, p.y, s, s);
                        fly.localScale = Vector3.one * (s / s0);
                    };
                    _fxList.Add(fx);
                    _packUntil = Mathf.Max(_packUntil, Now + delay + 0.45f);
                    n++;
                }
            }
            ClearRack();
            if (n > 0) { _packRedraw = true; Sfx.Play("verre", 0.3f, 1f, 0.5f); }
            else { _myRelicsSig = ""; UpdateBanner(); }
        }

        private void ClearRack()
        {
            foreach (HangW h in _hangs) if (h.root != null) DestroyNow(h.root.gameObject);
            _hangs.Clear();
            if (_rackHalo != null) _rackHalo.gameObject.SetActive(false);
            HideFioleNote(false);
        }

        private static float EaseOutBack(float q)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            q = Mathf.Clamp01(q) - 1f;
            return 1f + c3 * q * q * q + c1 * q * q;
        }

        /// <summary>À chaque image : descente, glissade, balancement, lueur, survol ; le halo de papier suit le groupe.</summary>
        private void TickFioleRack(float now)
        {
            if (_packRedraw && now >= _packUntil) { _packRedraw = false; _myRelicsSig = ""; UpdateBanner(); }
            if (_hangs.Count == 0) return;
            float dt = Application.isPlaying ? Mathf.Min(Time.unscaledDeltaTime, 0.1f) : 1f;
            // une bulle d'ange arrive dans le coin (ou s'en va) : on refait les fioles à la bonne taille
            if (now - _rackCheckAt > 0.5f)
            {
                _rackCheckAt = now;
                if (RackCrowded(HangBig) != _rackSmall && _v != null) { _rackSmall = !_rackSmall; ClearRack(); SyncFioleRack(_v, false, false); return; }
            }
            Vector2 m = MouseMock();
            float minX = float.MaxValue, maxX = float.MinValue, maxBottom = 0f;
            foreach (HangW h in _hangs)
            {
                if (h.root == null) continue;
                h.aimed = _fioleAim >= 0 && _fioleAim == h.slot;
                h.x = Mathf.Lerp(h.x, h.targetX, 1f - Mathf.Exp(-9f * dt));
                h.root.anchoredPosition = new Vector2(h.x, -HookY);
                Vector3 t = FlaskTop(h.id);
                float drawH = (t.z - t.y) * h.size, full = h.len + drawH + 10f, drop = 0f;
                if (h.bornAt > -5f)
                {
                    float q = (now - h.bornAt) / 0.55f;
                    drop = q <= 0f ? full : q < 1f ? full * (1f - EaseOutBack(q)) : 0f;
                    if (q >= 1f && !h.landed) { h.landed = true; Sfx.Varied("verre", 0.22f, 0.12f); }
                }
                h.cord.sizeDelta = new Vector2(2.2f, Mathf.Max(0f, h.len - drop));
                h.body.anchoredPosition = new Vector2(0f, -(h.len - drop));
                Rect hr = StageRectOf(h.hit);
                h.over = h.usable && hr.Contains(m);
                float amp = (h.usable ? 3.0f : 1.3f) + (h.over ? 2.4f : 0f) + (h.aimed ? 1.5f : 0f);
                float ang = amp * Mathf.Sin(now * 2.5f + h.phase);
                float k = now - h.knockAt;
                if (k >= 0f && k < 1.4f) ang += 12f * Mathf.Exp(-4f * k) * Mathf.Sin(k * 24f);
                h.root.localEulerAngles = new Vector3(0f, 0f, ang);
                h.body.localScale = Vector3.one * (h.aimed ? AimedFlaskScale(now) : h.over ? 1.06f : 1f);
                if (h.group != null) h.group.alpha = Mathf.MoveTowards(h.group.alpha, _fioleAim >= 0 && !h.aimed && !h.over ? 0.45f : 1f, dt * 6f);
                Color gc = h.fv != null && h.fv.louche ? FioleViolet : TopGold;
                float ga = h.aimed ? 0.9f + 0.1f * Mathf.Sin(now * 7f) : h.usable ? 0.4f + 0.14f * Mathf.Sin(now * 3.1f + h.phase) : (h.fv != null && (h.fv.rare || h.fv.louche) ? 0.16f : 0f);
                h.glow.color = new Color(gc.r, gc.g, gc.b, ga);
                minX = Mathf.Min(minX, h.x); maxX = Mathf.Max(maxX, h.x);
                maxBottom = Mathf.Max(maxBottom, HookY + h.len + drawH);
            }
            if (_rackHalo != null && minX <= maxX)
            {
                float top = HookY - 6f, h0 = maxBottom - top + 40f;
                Place(_rackHalo.rectTransform, (minX + maxX) * 0.5f, top + h0 * 0.5f, maxX - minX + (_rackSmall ? 120f : 160f), h0);
                bool down = _hangs.All(q => q.landed);
                _rackHalo.color = new Color(FiolePaper.r, FiolePaper.g, FiolePaper.b, down ? 0.86f : 0.86f * Mathf.Clamp01(_hangs.Max(q => q.bornAt > -5f ? (now - q.bornAt) / 0.55f : 1f)));
            }
            TickFioleNote(now, maxBottom);
        }

        // ------------------------------------------------------------------ « le moment » : l'étiquette

        private struct FioleHint { public F.FioleV fv; public string word, why, said; }

        private RectTransform _noteRt, _noteTag, _noteCord, _notePaper;
        private Image _noteHand;
        private float _noteHandX;
        private string _noteHangKey = "";
        private float _noteAt = -10f, _noteOutAt = -10f;
        private bool _noteLeft;
        private int _noteRound = -1;
        private readonly HashSet<string> _noteSaid = new HashSet<string>();
        private const float NoteLife = 9f;

        private static int FioleNumber(string text, string pattern)
        {
            Match m = Regex.Match(text ?? "", pattern);
            return m.Success && int.TryParse(m.Groups[1].Value, out int n) ? n : 0;
        }

        /// <summary>Gardien d'étage, sous-boss, combat final ou duel du révélé : un combat où il ne faut rien garder.</summary>
        private static bool GuardianFight(F.CombatV c)
        {
            string e = c.encounterId ?? "";
            return c.final || c.duel || e.EndsWith("_boss") || e.EndsWith("_elite") || e.Contains("main") || e == "diable";
        }

        /// <summary>Les coups visibles qui tombent sur ce héros ce tour (attaques sur lui, sur toute la table), avant son Armure.</summary>
        private static int IncomingOn(F.CombatV c, F.HeroV me)
        {
            if (me.guardedBy >= 0 || me.jailed > 0 || me.cell) return 0;
            int sum = 0;
            foreach (F.FoeV f in c.foes)
            {
                if (!f.alive) continue;
                foreach (F.IntentV it in f.intents)
                {
                    if (it.hidden && it.value <= 0) continue;
                    if (it.kind == "attaque_tous" || (it.kind == "attaque" && (it.target == me.id || it.target < 0)))
                        sum += Mathf.Max(0, it.value) * Mathf.Max(1, it.hits);
                }
            }
            return sum;
        }

        /// <summary>Ce qu'une fiole vaut pour ouvrir un gros combat (0 : à garder pour un coup dur).</summary>
        private static int GuardianScore(F.FioleV f)
        {
            if (f.louche) return 0;
            string t = f.text ?? "";
            if (t.Contains("dégâts à un ennemi") || t.Contains("dégâts à tous")) return 5;
            if (t.Contains("Force pour ce combat") || t.Contains("jouée deux fois")) return 4;
            if (t.Contains("énergie")) return 3;
            if (t.Contains("Marque") || t.Contains("Brûlure") || t.Contains("Affaibli") || t.Contains("perdent")) return 2;
            if (t.Contains("pioche")) return 1;
            return 0;
        }

        private static string WordFor(F.FioleV f)
        {
            if (f.aim == 1) return "LANCE-MOI";
            string t = f.text ?? "";
            if (f.aim == 0 && (t.Contains("ennemi"))) return "LANCE-MOI";
            return "BOIS-MOI";
        }

        /// <summary>
        /// La fiole à utiliser maintenant, s'il y en a une, et pourquoi. Dans l'ordre : un allié à terre (Eau-de-Vie) ; le coup qui vient me
        /// met à terre (soin ou Armure) ; un ange à achever (dégâts) ; peu de PV (soin) ; beaucoup de coups sur moi (Armure) ; un gardien au
        /// premier tour (la meilleure fiole d'attaque).
        /// </summary>
        private static bool SuggestFiole(F.CombatV c, F.HeroV me, IList<F.FioleV> mine, out FioleHint hint)
        {
            hint = default;
            if (c == null || me == null || mine == null || !me.alive || me.ended || c.announcing) return false;
            var usable = mine.Where(q => q.usable).ToList();
            if (usable.Count == 0) return false;
            F.FioleV revive = usable.FirstOrDefault(q => q.id == "eau_de_vie" || (q.text ?? "").StartsWith("Relève", StringComparison.Ordinal));
            F.HeroV down = c.heroes.FirstOrDefault(h => !h.alive && h.id != me.id);
            if (revive != null && down != null)
            {
                hint = new FioleHint { fv = revive, word = "VERSE-MOI", why = down.name + " est à terre", said = "relever" + down.id };
                return true;
            }
            int net = Mathf.Max(0, IncomingOn(c, me) - me.armor);
            F.FioleV heal = usable.FirstOrDefault(q => q.aim == 2 && Regex.IsMatch(q.text ?? "", @"récupère \d+ PV"));
            F.FioleV armor = usable.FirstOrDefault(q => q.aim != 1 && !q.louche && Regex.IsMatch(q.text ?? "", @"\d+ Armure"));
            if (net >= me.hp && (heal != null || armor != null))
            {
                F.FioleV f = armor != null && FioleNumber(armor.text, @"(\d+) Armure") + me.hp > net ? armor : heal ?? armor;
                hint = new FioleHint { fv = f, word = "BOIS-MOI", why = "le coup qui vient te met à terre", said = "danger" + c.round };
                return true;
            }
            foreach (F.FioleV f in usable)
            {
                int one = f.aim == 1 ? FioleNumber(f.text, @"(\d+) dégâts à un ennemi") : 0;
                int all = FioleNumber(f.text, @"(\d+) dégâts à tous");
                if (one > 0)
                {
                    F.FoeV prey = c.foes.Where(x => x.alive && x.hp + x.armor <= one).OrderByDescending(x => x.maxHp).FirstOrDefault();
                    if (prey != null) { hint = new FioleHint { fv = f, word = "LANCE-MOI", why = "de quoi achever " + prey.name, said = "achever" + prey.id }; return true; }
                }
                if (all > 0)
                {
                    var preys = c.foes.Where(x => x.alive && x.hp + x.armor <= all).ToList();
                    if (preys.Count > 0)
                    {
                        hint = new FioleHint { fv = f, word = "LANCE-MOI", why = preys.Count == 1 ? "de quoi achever " + preys[0].name : "de quoi achever " + preys.Count + " anges", said = "achever_tous" + preys.Count };
                        return true;
                    }
                }
            }
            if (heal != null && me.hp <= Mathf.Max(1, me.maxHp * 3 / 10))
            {
                hint = new FioleHint { fv = heal, word = "BOIS-MOI", why = "il te reste " + me.hp + " PV", said = "peu_de_pv" };
                return true;
            }
            if (armor != null && net >= Mathf.Max(10, me.hp / 3))
            {
                hint = new FioleHint { fv = armor, word = "BOIS-MOI", why = net + " dégâts arrivent sur toi", said = "armure" };
                return true;
            }
            if (c.round <= 1 && GuardianFight(c))
            {
                F.FioleV best = usable.OrderByDescending(GuardianScore).FirstOrDefault();
                if (best != null && GuardianScore(best) > 0)
                {
                    string who = c.final ? "Melchisedec" : c.duel ? "le révélé" : "un gardien";
                    hint = new FioleHint { fv = best, word = WordFor(best), why = who + " : c'est le moment", said = "gardien" };
                    return true;
                }
            }
            return false;
        }

        private F.HeroV MyHeroV()
        {
            F.CombatV c = _v?.flow?.combat;
            if (c == null) return null;
            return c.heroes.FirstOrDefault(h => h.id == c.myHero) ?? c.heroes.FirstOrDefault(h => h.player == _v.playerId);
        }

        /// <summary>À chaque image : l'étiquette suit son flacon et s'en va à temps ; sinon, on cherche le bon moment pour en tendre une.</summary>
        private void TickFioleNote(float now, float maxBottom)
        {
            F.CombatV c = _v?.flow?.combat;
            F.HeroV me = MyHeroV();
            if (_noteRt != null)
            {
                HangW h = _hangs.FirstOrDefault(q => q.key == _noteHangKey);
                // le Lecteur reprend la parole et sa bande descend jusqu'à l'étiquette (toujours, quand elle est à gauche des fioles) : elle s'en va
                bool lecteur = Narrator.Showing && (_noteLeft || Narrator.BandBottom > DebugFioleNoteRect.yMin - 4f);
                bool gone = h == null || !h.usable || me == null || me.ended || !me.alive || _fioleAim >= 0 || now - _noteAt > NoteLife || lecteur;
                if (gone && _noteOutAt < 0f) _noteOutAt = now;
                PlaceFioleNote(now, h, maxBottom);
                if (_noteOutAt >= 0f && now - _noteOutAt > 0.3f) HideFioleNote(false);
                return;
            }
            if (!_rackOn || c == null || me == null || c.round == _noteRound) return;
            if (DebugHoldFioleNote || Narrator.Showing || _popupOpen || InputBlocked || _fioleAim >= 0 || AnimBusy > 0.15f || now - _lastFioleView < 0.9f || _arriving != null) return;
            if (!SuggestFiole(c, me, me.fioles, out FioleHint hint)) return;
            string said = hint.said + "|" + hint.fv.id;
            if (_noteSaid.Contains(said)) return;
            HangW target = _hangs.FirstOrDefault(q => q.slot == hint.fv.slot && q.id == hint.fv.id);
            if (target == null || !target.landed || !target.usable) return;
            _noteSaid.Add(said);
            _noteRound = c.round;
            ShowFioleNote(target, hint, now, maxBottom);
        }

        /// <summary>Le flacon toque deux fois, puis l'étiquette tombe au bout de sa ficelle ; un clic dessus utilise la fiole.</summary>
        private void ShowFioleNote(HangW h, FioleHint hint, float now, float maxBottom)
        {
            HideFioleNote(false);
            _noteHangKey = h.key;
            _noteAt = now + 0.5f;
            _noteOutAt = -10f;
            h.knockAt = now;
            Sfx.Play("toc", 0.5f);
            Sfx.Play("toc", 0.42f, 1.08f, 0.22f);
            Sfx.Play("plume", 0.45f, 1f, 0.5f);
            _noteRt = UiKit.Rect("Étiquette « " + hint.word + " »", _rackLayer);
            UiKit.Stretch(_noteRt);
            Image cord = Img(_noteRt, "__aucun", "Ficelle de l'étiquette"); cord.sprite = null;
            cord.color = new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.85f);
            _noteCord = cord.rectTransform;
            _noteCord.anchorMin = _noteCord.anchorMax = new Vector2(0f, 1f);
            _noteCord.pivot = new Vector2(0.5f, 1f);

            // L'étiquette sous les fioles ; si une bulle d'ange est là (la Main de Dieu seule), à gauche des fioles, retournée (le trou à droite).
            _noteLeft = _rackSmall;
            Image tag = Img(_noteRt, "fiole_etiquette", "Étiquette");
            _noteTag = tag.rectTransform;
            _noteTag.anchorMin = _noteTag.anchorMax = new Vector2(0f, 1f);
            _noteTag.sizeDelta = new Vector2(280f, 66f);
            _noteTag.pivot = new Vector2(15f / 280f, 1f - 31f / 66f); // le trou (le carton retourné tourne autour de lui)
            tag.raycastTarget = true;
            F.FioleV fv = h.fv;
            MakeClickable(tag, () => { if (fv != null && _hangs.Any(q => q.key == _noteHangKey && q.usable)) ClickFiole(fv); HideFioleNote(true); });
            _notePaper = UiKit.Rect("Papier", _noteTag);
            Local(_notePaper, -2f, -2f, 270f, 52f);

            // ce qui est écrit dessus ne se retourne pas avec le carton : un calque remis à l'endroit
            RectTransform face = UiKit.Rect("Écrit sur l'étiquette", _noteTag);
            Local(face, 0f, 0f, 280f, 66f);
            if (_noteLeft) face.localScale = new Vector3(-1f, 1f, 1f);
            _noteHandX = _noteLeft ? 89f : -112f;
            float textX = _noteLeft ? -35f : 31f, textW = _noteLeft ? 182f : 172f; // le mot du dessous touchait le bord droit du carton
            _noteHand = Img(face, "fiole_manicule", "Manicule");
            Local(_noteHand.rectTransform, _noteHandX, -1f, 60f, 28f);
            if (_noteLeft) _noteHand.rectTransform.localScale = new Vector3(-1f, 1f, 1f); // elle montre le mot, à sa gauche
            TextMeshProUGUI word = Txt(face, hint.word, 22, UiKit.Red, true, TextAlignmentOptions.Center, 1);
            Local(word.rectTransform, textX, -10f, textW, 28f);
            TextMeshProUGUI why = Txt(face, hint.why, 15, UiKit.Red, false, TextAlignmentOptions.Center);
            why.fontStyle = FontStyles.Italic;
            why.enableAutoSizing = true; why.fontSizeMin = 10; why.fontSizeMax = 15;
            why.overflowMode = TextOverflowModes.Ellipsis;
            Local(why.rectTransform, textX, 13f, textW, 22f);
            DebugFioleNote = hint.word + " | " + hint.why;
            DebugFioleNoteId = hint.fv.id;
            DebugFioleNotes++;
            PlaceFioleNote(now, h, maxBottom);
        }

        /// <summary>L'étiquette pend sous la rangée de fioles (ou à sa gauche), sa ficelle attachée au pied du flacon ; elle tombe, se balance, s'efface.</summary>
        private void PlaceFioleNote(float now, HangW h, float maxBottom)
        {
            if (_noteRt == null || _noteTag == null) return;
            float t = now - _noteAt;
            bool buttons = _secretTab != null || _revealBtn != null;
            float maxRight = buttons ? 1704f : 1904f;
            Vector2 foot = h != null && h.bottom != null ? StageRectOf(h.bottom).center : new Vector2(PocketX(1, 3), maxBottom);
            Vector2 hole;
            if (!_noteLeft)
            {
                // le carton (280 px) sous les fioles, un peu à droite de son flacon, sans passer sous les boutons du possédé
                float cx = Mathf.Clamp(foot.x + 30f, 1290f + 140f, maxRight - 140f);
                hole = new Vector2(cx - 140f + 15f, maxBottom + 8f + 26f);
            }
            else
            {
                // à gauche des fioles, à hauteur des flacons (le coin du Lecteur, qui se tait pendant ce temps)
                float left = _hangs.Count > 0 ? _hangs.Min(q => q.x) - 50f : 1436f;
                hole = new Vector2(left - 12f, 110f);
            }
            float drop = t < 0f ? 0f : Mathf.Clamp01(t / 0.28f);
            float fade = _noteOutAt >= 0f ? 1f - Mathf.Clamp01((now - _noteOutAt) / 0.3f) : 1f;
            Vector2 at = Vector2.Lerp(foot, hole, Ease(drop));
            _noteTag.anchoredPosition = new Vector2(at.x, -at.y);
            // penchée de 1° à peine, balancement léger : le bout du carton (258 px du trou) ne descend jamais jusqu'aux bulles des anges (y 241)
            float swing = t < 0f ? 0f : 10f * Mathf.Exp(-3.6f * t) * Mathf.Sin(t * 9f) + 0.8f * Mathf.Sin(now * 1.7f);
            _noteTag.localEulerAngles = new Vector3(0f, 0f, (_noteLeft ? 1f : -1f) * (1f + swing));
            float s = t < 0f ? 0f : Mathf.Lerp(0.35f, 1f, Ease(drop));
            _noteTag.localScale = new Vector3(_noteLeft ? -s : s, s, 1f);
            foreach (Graphic g in _noteRt.GetComponentsInChildren<Graphic>()) g.canvasRenderer.SetAlpha(fade * (t < 0f ? 0f : 1f));
            if (_noteHand != null)
            {
                float wag = 3f * Mathf.Sin(now * 9f) * (t > 0.3f ? 1f : 0f);
                _noteHand.rectTransform.anchoredPosition = new Vector2(_noteHandX + wag, 1f);
            }
            // la ficelle : du pied du flacon au trou du carton
            Vector2 d = at - foot;
            float len = d.magnitude;
            _noteCord.sizeDelta = new Vector2(1.6f, len);
            _noteCord.anchoredPosition = new Vector2(foot.x, -foot.y);
            _noteCord.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg);
            DebugFioleNoteRect = _notePaper != null ? StageRectOf(_notePaper) : StageRectOf(_noteTag);
        }

        private void HideFioleNote(bool used)
        {
            if (_noteRt != null) DestroyNow(_noteRt.gameObject);
            _noteRt = null; _noteTag = null; _noteCord = null; _noteHand = null; _notePaper = null;
            _noteHangKey = "";
            _noteOutAt = -10f;
            DebugFioleNote = "";
        }

        // ------------------------------------------------------------------ l'arrivée d'une fiole

        private sealed class Arrival
        {
            public string id, name, text, giver = "";
            public int slot;
            public bool rare, louche, shop;
            public Vector2 shopFrom;
            public float readyAt;
        }

        private readonly Queue<Arrival> _arrivals = new Queue<Arrival>();
        private Arrival _arriving;
        private RectTransform _arriveRt, _arriveSlip, _arriveFlask;
        private Image _arriveVeil;
        private float _arriveT0, _arriveFlyAt = -1f, _punchAt = -10f;
        private bool _arriveWhoosh;
        private int _punchSlot = -1;
        private readonly HashSet<int> _arrivingSlots = new HashSet<int>();
        private List<string> _myFiolePrev;
        private int _myFiolePrevSeat = -1;
        private readonly Dictionary<string, Vector2> _shopFioleAt = new Dictionary<string, Vector2>();
        private const float ArriveHold = 2.1f, ArriveFly = 0.5f;

        /// <summary>Après chaque vue : une fiole de plus dans mes poches → elle s'annonce, puis file dans sa poche.</summary>
        private void DetectFioleArrivals(PlayerView v, IReadOnlyList<EventLine> lines, bool animate, bool seatChanged)
        {
            if (v == null || !v.hasFlow || v.flow == null) return;
            F.SeatV me = v.flow.seats.FirstOrDefault(s => s.player == v.playerId);
            if (me == null) return;
            var now = me.fioles.OrderBy(q => q.slot).ToList();
            var ids = now.Select(q => q.id).ToList();
            // en combat, une fiole nouvelle descend de son crochet sous les yeux du joueur (SyncFioleRack) : pas de fiche par-dessus la table
            if (_myFiolePrev == null || seatChanged || _myFiolePrevSeat != v.playerId || !animate || RackOn(v))
            {
                _myFiolePrev = ids; _myFiolePrevSeat = v.playerId;
                return;
            }
            var left = new List<string>(_myFiolePrev);
            _myFiolePrev = ids;
            foreach (F.FioleV fv in now)
            {
                int i = left.IndexOf(fv.id);
                if (i >= 0) { left.RemoveAt(i); continue; }
                var a = new Arrival { id = fv.id, name = fv.name, text = fv.text, slot = fv.slot, rare = fv.rare, louche = fv.louche, readyAt = Now + 0.9f };
                // achetée au comptoir : elle saute de sa place sur le comptoir
                F.ShopItemV sold = v.flow.hotel != null && v.flow.hotel.shop != null ? v.flow.hotel.shop.FirstOrDefault(s => s.kind == "fiole" && s.id == fv.id && s.sold) : null;
                if (sold != null && _shopFioleAt.TryGetValue(fv.id, out Vector2 spot)) { a.shop = true; a.shopFrom = spot; a.readyAt = Now; }
                // tendue par un allié (ligne « X tend « … » à Y »)
                EventLine gift = lines?.LastOrDefault(l => l.kind == "fiole" && l.vfx == "fiole_donnee" && l.key == fv.id);
                if (gift != null)
                {
                    F.SeatV giver = v.flow.seats.FirstOrDefault(s => s.player == gift.sourceId);
                    if (giver != null && giver.player != v.playerId) a.giver = HeroName(giver.classId);
                    a.readyAt = Now + 0.2f;
                }
                _arrivals.Enqueue(a);
                _arrivingSlots.Add(fv.slot);
                DebugArrivalsQueued++;
            }
            if (_arrivals.Count > 0 || _arriving != null) { _myRelicsSig = ""; UpdateBanner(); }
        }

        /// <summary>À chaque image : la fiole qui arrive (fiche, puis vol jusqu'à sa poche) et le petit bond de la poche.</summary>
        private void TickFioleArrivals(float now)
        {
            if (_punchSlot >= 0)
            {
                float k = (now - _punchAt) / 0.35f;
                var p = _myFioleRts.FirstOrDefault(q => q.slot == _punchSlot);
                if (p.rt != null) p.rt.localScale = Vector3.one * (k >= 1f ? 1f : 1f + 0.35f * Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI) * (1f - k * 0.5f));
                if (k >= 1f) _punchSlot = -1;
            }
            if (_arrivals.Count == 0 && _arriving == null) return;
            // En combat ou à la fin de la partie : plus de fiche (en combat, la fiole pend déjà à son crochet).
            bool fight = RackOn(_v) || (_v != null && _v.over);
            if (fight || ArrivalCeremony())
            {
                // Pendant le Conseil, le tribunal, l'élection ou la Lanterne, on ne reçoit jamais de fiole : une annonce en attente vient
                // d'un écran sauté (essais, vue en retard). Elle se range sans fiche ; celle qui est à l'écran finit son vol (le voile
                // ne bloque rien), sauf en combat où elle file tout de suite.
                if (_arrivals.Count > 0) { foreach (Arrival a in _arrivals) _arrivingSlots.Remove(a.slot); _arrivals.Clear(); DebugArrivalsDropped++; _myRelicsSig = ""; UpdateBanner(); }
                if (_arriving != null && fight) { FinishArrival(now); return; }
            }
            if (_arriving == null)
            {
                if (_arrivals.Count == 0 || _arriveLayer == null) return;
                Arrival next = _arrivals.Peek();
                if (now < next.readyAt || ArrivalWaits(now)) return;
                _arriving = _arrivals.Dequeue();
                StartArrival(_arriving, now);
            }
            if (_arriving != null) StepArrival(now);
        }

        /// <summary>Une fiole neuve n'a pas encore été montrée : elle attend son tour, ou sa fiche est encore à l'écran.</summary>
        private bool FioleToShow => _arrivals.Count > 0 || (_arriving != null && _arriveFlyAt < 0f);

        /// <summary>Un écran où l'on ne reçoit jamais de fiole et où chacun doit voter ou lire : pas d'annonce.</summary>
        private bool ArrivalCeremony()
        {
            if (_v == null || !_v.hasFlow || _v.flow == null) return false;
            var ph = (F.FlowPhase)_v.flow.phase;
            return ph == F.FlowPhase.Council || ph == F.FlowPhase.Tribunal || ph == F.FlowPhase.Election || ph == F.FlowPhase.Lantern;
        }

        /// <summary>Quelque chose couvre l'écran (compte rendu, souvenir, fenêtre, film, le pas sur la carte, le Manchot qui tourne) : l'annonce attend.</summary>
        private bool ArrivalWaits(float now)
        {
            bool slotBusy = SlotRolling(now) || (_slotReveal > -50f && now < _slotReveal + 0.9f);
            return now < _finaleUntil || InputBlocked || _popupOpen || _colOpen || slotBusy || NoticeOpen || DebugMemoryShown || DebugBoardOpen
                || _stepLayer != null;
        }

        private const float FaY = 480f, FaW = 900f, FaH = 372f, FaStub = 300f, FaFlask = 224f;

        private void StartArrival(Arrival a, float now)
        {
            _arriveT0 = now;
            _arriveFlyAt = a.shop ? now : -1f;
            _arriveWhoosh = a.shop;
            _arriveRt = UiKit.Rect("Une fiole arrive · " + a.name, _arriveLayer);
            UiKit.Stretch(_arriveRt);
            float s0 = a.shop ? 120f : FaFlask;
            if (!a.shop)
            {
                _arriveVeil = Img(_arriveRt, "__aucun", "Voile"); _arriveVeil.sprite = null;
                _arriveVeil.color = new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0f);
                PlaceTL(_arriveVeil.rectTransform, -400f, 64f, StageW + 800f, StageH + 400f);
                // Le voile ne prend aucun clic : l'écran dessous reste jouable (13 déc. : au Conseil, il couvrait le bouton « vu » du Bilan).
                // Un clic n'importe où fait filer la fiole (StepArrival) ; un clic sur la fiche aussi, sans rien toucher dessous.
                _arriveVeil.raycastTarget = false;

                _arriveSlip = UiKit.Rect("Fiche", _arriveRt);
                // 24 décembre : la fiche agrandie. À gauche, un talon de couleur à rayons où tombe le flacon ; à droite, son nom et son effet
                Place(_arriveSlip, 960f, FaY, FaW, FaH);
                Color hue = a.louche ? NsFlats[2] : a.rare ? UiKit.Hex(0xb98518) : NsFlats[0];
                Image shade = Img(_arriveSlip, "__aucun", "Ombre"); shade.sprite = null; shade.color = new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.35f);
                Local(shade.rectTransform, 12f, 14f, FaW, FaH);
                Image paper = Img(_arriveSlip, "paquet_feuille", "Papier"); if (paper.sprite == null) paper.color = FiolePaper;
                UiKit.Stretch(paper.rectTransform);
                MakeClickable(paper, () => { if (_arriveFlyAt < 0f) _arriveFlyAt = Now; });
                RectTransform stub = UiKit.Rect("Talon", _arriveSlip);
                Local(stub, -FaW * 0.5f + 12f + FaStub * 0.5f, 0f, FaStub, FaH - 24f);
                stub.gameObject.AddComponent<RectMask2D>();
                Image flat = Img(stub, "__aucun", "Aplat"); flat.sprite = null; flat.color = hue; flat.raycastTarget = false; UiKit.Stretch(flat.rectTransform);
                Image rays = Img(stub, "notes_rayons", "Rayons du talon"); rays.raycastTarget = false; rays.color = UiKit.Glow(hue, 0.2f);
                if (rays.sprite == null) rays.enabled = false;
                Local(rays.rectTransform, 0f, 0f, 1100f, 1100f);
                Image seam = Img(_arriveSlip, "__aucun", "Pli"); seam.sprite = null; seam.color = UiKit.Ink; seam.raycastTarget = false;
                Local(seam.rectTransform, -FaW * 0.5f + 12f + FaStub, 0f, 6f, FaH - 24f);

                float tw = FaW - FaStub - 100f, tx = -FaW * 0.5f + 12f + FaStub + 42f + tw * 0.5f;
                string head = a.giver.Length > 0 ? Caps(a.giver) + " TE TEND" : a.louche ? "NOUVELLE FIOLE · LOUCHE" : a.rare ? "NOUVELLE FIOLE · RARE" : "NOUVELLE FIOLE";
                TextMeshProUGUI hd = Txt(_arriveSlip, head, 20, UiKit.Hex(0xa8321f), true, TextAlignmentOptions.MidlineLeft, 4);
                Local(hd.rectTransform, tx, -128f, tw, 30f);
                hd.enableAutoSizing = true; hd.fontSizeMin = 13; hd.fontSizeMax = 20;
                TextMeshProUGUI nm = Txt(_arriveSlip, a.name, 50, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft);
                Gothic(nm, a.name);
                nm.textWrappingMode = TextWrappingModes.Normal; nm.lineSpacing = -14f;
                nm.enableAutoSizing = true; nm.fontSizeMin = 30; nm.fontSizeMax = 50;
                Local(nm.rectTransform, tx, -60f, tw, 100f);
                Image rule = Img(_arriveSlip, "notes_trait", "Trait"); if (rule.sprite == null) rule.color = UiKit.Ink; rule.raycastTarget = false;
                Local(rule.rectTransform, tx, 2f, tw, 8f);
                bool inFight = _v != null && _v.phase == "Combat" && !_v.over;
                TextMeshProUGUI tt = Txt(_arriveSlip, a.text, 26, UiKit.Ink, false, TextAlignmentOptions.TopLeft);
                tt.textWrappingMode = TextWrappingModes.Normal;
                tt.enableAutoSizing = true; tt.fontSizeMin = 16; tt.fontSizeMax = 26;
                Local(tt.rectTransform, tx, inFight ? 66f : 82f, tw, inFight ? 96f : 128f);
                if (inFight)
                {
                    TextMeshProUGUI ft = Txt(_arriveSlip, "Elle est gratuite : clique-la quand c'est ton tour.", 19, UiKit.Hex(0x5c5347), false, TextAlignmentOptions.MidlineLeft);
                    ft.enableAutoSizing = true; ft.fontSizeMin = 13; ft.fontSizeMax = 19;
                    Local(ft.rectTransform, tx, 138f, tw, 28f);
                }
                Sfx.Play("butin", 0.55f);
            }
            _arriveFlask = UiKit.Rect("Flacon qui arrive", _arriveRt);
            Image glow = Img(_arriveFlask, "fiole_halo", "Lueur");
            glow.color = new Color((a.louche ? FioleViolet : TopGold).r, (a.louche ? FioleViolet : TopGold).g, (a.louche ? FioleViolet : TopGold).b, a.shop ? 0.35f : 0.62f);
            Local(glow.rectTransform, 0f, 0f, s0 * 1.4f, s0 * 1.4f);
            if (!a.shop)
                for (int i = 0; i < 12; i++)
                {
                    Image ray = Img(_arriveFlask, "__aucun", "Rayon"); ray.sprite = null; ray.color = new Color(TopGold.r, TopGold.g, TopGold.b, 0.9f);
                    RectTransform rr = ray.rectTransform;
                    float ang = i * 30f + 8f;
                    rr.anchorMin = rr.anchorMax = new Vector2(0.5f, 0.5f);
                    rr.pivot = new Vector2(0.5f, -4.2f); // tourne autour du centre du flacon, à distance
                    rr.sizeDelta = new Vector2(4f, 24f);
                    rr.anchoredPosition = Vector2.zero;
                    rr.localEulerAngles = new Vector3(0f, 0f, ang);
                }
            FlaskArt(_arriveFlask, a.id, a.louche, s0).anchoredPosition = Vector2.zero;
            Vector2 at0 = a.shop ? a.shopFrom : new Vector2(960f - FaW * 0.5f + 12f + FaStub * 0.5f, FaY + 4f);
            Place(_arriveFlask, at0.x, at0.y, s0, s0);
            DebugArriving = a.id;
        }

        private void StepArrival(float now)
        {
            Arrival a = _arriving;
            float t = now - _arriveT0;
            if (_arriveFlyAt < 0f && t >= ArriveHold) _arriveFlyAt = now;
            if (_arriveFlyAt < 0f && t > 0.25f && Application.isPlaying)
            {
                var mouse = UnityEngine.InputSystem.Mouse.current;
                if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)) _arriveFlyAt = now; // le clic va aussi à l'écran dessous
            }
            float s0 = a.shop ? 120f : FaFlask;
            Vector2 from = a.shop ? a.shopFrom : new Vector2(960f - FaW * 0.5f + 12f + FaStub * 0.5f, FaY + 4f);
            int slots = 3;
            if (_v != null && _v.flow != null) { F.SeatV me = _v.flow.seats.FirstOrDefault(s => s.player == _v.playerId); if (me != null) slots = Mathf.Max(me.fioleSlots, me.fioles.Count); }
            Vector2 to = new Vector2(PocketX(a.slot, slots), 32f);
            float fly = _arriveFlyAt < 0f ? 0f : Mathf.Clamp01((now - _arriveFlyAt) / (a.shop ? 0.55f : ArriveFly));
            if (!a.shop)
            {
                float pop = Mathf.Clamp01(t / 0.35f);
                float out0 = _arriveFlyAt < 0f ? 1f : 1f - Mathf.Clamp01((now - _arriveFlyAt) / 0.25f);
                if (_arriveVeil != null) _arriveVeil.color = new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.42f * Mathf.Clamp01(t / 0.2f) * out0);
                if (_arriveSlip != null)
                {
                    float sc = EaseOutBack(pop) * (0.85f + 0.15f * out0);
                    _arriveSlip.localScale = new Vector3(sc, sc, 1f);
                    foreach (Graphic g in _arriveSlip.GetComponentsInChildren<Graphic>()) g.canvasRenderer.SetAlpha(out0);
                }
            }
            // le flacon : il tombe sur la fiche en rebondissant, flotte, puis file en cloche jusqu'à sa poche
            Vector2 p; float size, rot = 0f;
            if (fly <= 0f)
            {
                float land = a.shop ? 1f : EaseOutBack(Mathf.Clamp01((t - 0.1f) / 0.45f));
                p = from + new Vector2(0f, (1f - land) * -60f + Mathf.Sin(t * 2.4f) * 4f);
                size = s0;
                rot = Mathf.Sin(t * 1.9f) * 4f;
            }
            else
            {
                float q = Ease(fly);
                Vector2 ctrl = new Vector2(Mathf.Lerp(from.x, to.x, 0.35f), Mathf.Min(from.y, to.y) - 160f);
                p = (1f - q) * (1f - q) * from + 2f * (1f - q) * q * ctrl + q * q * to;
                size = Mathf.Lerp(s0, 54f, q);
                rot = (1f - q) * 18f * Mathf.Sin(q * Mathf.PI);
                if (!_arriveWhoosh) { _arriveWhoosh = true; Sfx.Play("souffle", 0.3f); }
            }
            if (_arriveFlask != null)
            {
                Place(_arriveFlask, p.x, p.y, s0, s0);
                _arriveFlask.localScale = Vector3.one * (size / s0);
                _arriveFlask.localEulerAngles = new Vector3(0f, 0f, rot);
                for (int i = 0; i < _arriveFlask.childCount; i++)
                {
                    Transform ch = _arriveFlask.GetChild(i);
                    if (ch.name != "Rayon") continue;
                    ch.localEulerAngles = new Vector3(0f, 0f, i * 30f + 8f + t * 22f);
                    Graphic g = ch.GetComponent<Graphic>();
                    if (g != null) g.canvasRenderer.SetAlpha(fly > 0f ? 1f - Mathf.Clamp01(fly * 3f) : Mathf.Clamp01((t - 0.3f) / 0.3f));
                }
            }
            if (_arriveFlyAt >= 0f) SheetMayOpen(); // gagnée en combat : la feuille de Victoire s'ouvre pendant que la fiole file dans sa poche
            if (fly >= 1f) FinishArrival(now);
        }

        private void FinishArrival(float now)
        {
            Arrival a = _arriving;
            _arriving = null;
            if (_arriveRt != null) DestroyNow(_arriveRt.gameObject);
            _arriveRt = null; _arriveSlip = null; _arriveFlask = null; _arriveVeil = null;
            _arriveFlyAt = -1f;
            if (a != null) _arrivingSlots.Remove(a.slot);
            if (_arrivals.Count == 0) _arrivingSlots.Clear();
            _myRelicsSig = ""; UpdateBanner();
            if (a != null) { _punchSlot = a.slot; _punchAt = now; Sfx.Play("verre", 0.6f); }
            DebugArriving = "";
            DebugArrivalsDone++;
        }

        // ------------------------------------------------------------------ pour les tests (lot FI)

        public int DebugHangCount => _hangs.Count(h => h.root != null);
        public bool DebugRackSmall => _rackSmall;
        public string DebugFioleNote = "", DebugFioleNoteId = "";
        public int DebugFioleNotes, DebugArrivalsQueued, DebugArrivalsDone, DebugArrivalsDropped;
        /// <summary>Le voile de la fiche d'arrivée prend-il les clics ? (jamais : l'écran dessous reste jouable)</summary>
        public bool DebugArrivalVeilBlocks => _arriveVeil != null && _arriveVeil.raycastTarget;
        public Rect DebugFioleNoteRect;
        public string DebugArriving = "";
        public bool DebugRackLanded => _hangs.Count > 0 && _hangs.All(h => h.landed);
        /// <summary>Fiches d'arrivée en attente ou à l'écran.</summary>
        public int DebugArrivalsPending => _arrivals.Count + (_arriving != null ? 1 : 0);
        /// <summary>Vrai : aucune étiquette ne se pose (le temps d'une capture des fioles seules).</summary>
        public bool DebugHoldFioleNote;

        /// <summary>Le cadre (scène) du dessin de la fiole suspendue de la poche k, ou un cadre vide.</summary>
        public Rect DebugHangRect(int slot)
        {
            HangW h = _hangs.FirstOrDefault(q => q.slot == slot && q.hit != null);
            return h != null ? StageRectOf(h.hit) : Rect.zero;
        }

        /// <summary>Ce que les fioles suspendues (et l'étiquette) chevauchent : bulles d'intention des anges, boutons du possédé. Vide : rien.</summary>
        public string DebugRackOverlaps()
        {
            var obstacles = new List<(string name, Rect r)>();
            foreach (UnitW u in _unitsById.Values)
                if (u.monster && u.bubble != null && u.bubble.gameObject.activeInHierarchy) obstacles.Add(("bulle " + u.id, StageRectOf(u.bubble)));
            if (_secretTab != null) obstacles.Add(("ONGLET SOMBRE", StageRectOf(_secretTab)));
            if (_revealBtn != null) obstacles.Add(("SE RÉVÉLER", StageRectOf(_revealBtn)));
            // la zone cliquable déborde un peu du dessin, et le balancement la penche : 6 px de marge
            var mine = _hangs.Where(h => h.hit != null).Select(h => { Rect r = StageRectOf(h.hit); return ("fiole " + h.slot, new Rect(r.x + 6f, r.y + 6f, r.width - 12f, r.height - 12f)); }).ToList();
            if (_noteTag != null) mine.Add(("étiquette", DebugFioleNoteRect));
            var hits = new List<string>();
            foreach (var m in mine) foreach (var o in obstacles) if (m.Item2.Overlaps(o.r)) hits.Add(m.Item1 + " × " + o.name);
            return string.Join(", ", hits);
        }

        /// <summary>Le moment de l'étiquette sans attendre : oublie les raisons déjà dites et le tour de la dernière étiquette.</summary>
        public void DebugResetFioleNote() { _noteSaid.Clear(); _noteRound = -1; HideFioleNote(false); }

        /// <summary>Fait arriver une fiole dans ma poche k, comme après un combat (pour la capture de la fiche).</summary>
        public void DebugFioleArrival(string id, int slot)
        {
            if (!FioleCatalog.TryGetValue(id, out var fd)) return;
            _arrivals.Enqueue(new Arrival { id = id, name = fd.Name, text = fd.Text, slot = slot, rare = fd.Rare, louche = fd.Louche, readyAt = Now });
            _arrivingSlots.Add(slot);
            _myRelicsSig = ""; UpdateBanner();
        }

        /// <summary>Saute la fiche d'arrivée en cours (comme un clic sur le voile).</summary>
        public void DebugSkipArrival() { if (_arriving != null && _arriveFlyAt < 0f) _arriveFlyAt = Now; }
    }
}
