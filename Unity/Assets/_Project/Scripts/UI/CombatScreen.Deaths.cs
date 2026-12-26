using System.Collections.Generic;
using System.Linq;
using Deck.Authority;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// La fin des anges : quand un ange tombe, sa carte finit d'une façon dessinée à l'encre (Resources/Deaths/mort_&lt;nom&gt;,
    /// 4 × 4 images de 640 × 800, 12 images/s) : en tas de cendre (demande de Loïc du 9 décembre, la fin de tous les anges),
    /// ou plumes, déchirure, encre (foes[i].death). Le tas de cendre reste posé un instant avant de s'effacer. La planche démarre 2 images après l'impact
    /// du dernier coup ; la carte disparaît à l'image 1 avec sa barre de vie, sa bulle et ses icônes ; les autres anges ne se resserrent
    /// qu'une fois la planche finie. Repères : Docs/maquette-vfx/README.md, « La fin des anges ».
    /// </summary>
    public sealed partial class CombatScreen
    {
        private const float DeathFps = 12f, DeathDelay = 2f / 12f;
        private const int DeathFrames = 16, DeathCols = 4, DeathRows = 4;
        /// <summary>Le tas de cendre reste posé ce temps-là après la dernière image, puis s'efface (les autres fins s'arrêtent net).</summary>
        private const float AshLinger = 0.7f, AshFade = 0.3f;
        /// <summary>Durée d'une fin, attente du tas comprise.</summary>
        public static float DeathLife(string death) => DeathFrames / DeathFps + (death == "cendre" ? AshLinger : 0f);
        private static readonly Dictionary<string, Texture2D> DeathSheets = new Dictionary<string, Texture2D>();
        private readonly Dictionary<int, float> _deathHit = new Dictionary<int, float>();
        private readonly List<int> _foeOrder = new List<int>();
        private float _relayoutAt = -10f;

        /// <summary>Pour le test : la dernière planche de mort posée.</summary>
        public string DebugLastDeath = "";
        public float DebugLastDeathAt = -10f;
        public float DebugNow => Now;

        /// <summary>Tests (captures) : joue un coup de héros sur un ange, comme s'il venait des règles ; rend l'heure d'impact.</summary>
        public float DebugPlayHit(string name, int amount)
        {
            foreach (UnitW uw in _unitsById.Values)
            {
                if (!uw.monster) continue;
                ResetHeroHits(Now + 0.25f);
                var l = new EventLine { kind = "Damaged", targetId = uw.id, amount = amount, hit = name };
                float t = ScheduleHeroHit(l, Now + 0.25f, false);
                Pop(uw.id, "-" + amount, UiKit.Red, null, t, true, amount, true);
                return t;
            }
            return -1f;
        }

        /// <summary>Tests (captures) : joue une planche de mort sur le dernier ange, sa carte cachée le temps de la planche.</summary>
        public float DebugPlayDeath(string name)
        {
            Texture2D sheet = DeathSheet(name);
            UnitW last = null;
            foreach (UnitW uw in _unitsById.Values) if (uw.monster && (last == null || uw.center.x > last.center.x)) last = uw;
            if (sheet == null || last == null) return -1f;
            string keep = last.death; float keepStart = last.dyingStart;
            last.death = name; last.dyingStart = Now + 0.05f;
            SpawnDeath(last, sheet);
            last.death = keep; last.dyingStart = keepStart;
            UnitW u = last;
            var gs = u.root.GetComponentsInChildren<Graphic>();
            At(Now + 0.05f + 1f / DeathFps, () => { foreach (Graphic g in gs) if (g != null) g.canvasRenderer.SetAlpha(0f); });
            At(Now + 0.05f + DeathLife(name), () => { foreach (Graphic g in gs) if (g != null) g.canvasRenderer.SetAlpha(1f); });
            return Now + 0.05f;
        }

        public static Texture2D DeathSheet(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (!DeathSheets.TryGetValue(name, out Texture2D t)) { t = Resources.Load<Texture2D>("Deaths/mort_" + name); DeathSheets[name] = t; }
            return t;
        }

        /// <summary>Retient comment l'ange finira, tant qu'il est encore dans la vue.</summary>
        private void CacheDeath(UnitW uw)
        {
            Deck.Rules.Flow.FoeV f = FoeView(uw.id);
            if (f != null && !string.IsNullOrEmpty(f.death)) uw.death = f.death;
        }

        /// <summary>Vrai pendant la mise en place de la scène d'un autre siège que celui d'avant (Render).</summary>
        private bool _freshSeat;

        /// <summary>Ordre des anges à l'écran : ceux d'avant gardent leur place (les mourants compris), les nouveaux s'ajoutent à droite.</summary>
        private List<object> FoeLayoutOrder(PlayerView v)
        {
            var alive = new Dictionary<int, UnitView>();
            // Un ange mort n'a plus de place, sauf s'il est encore à l'écran : ce lot rejoue d'abord son dernier coup (FellDeadFoes le fait tomber ensuite).
            // Sur un autre siège (essais, table locale), les cartes à l'écran sont celles de l'écran d'avant : elles ne gardent rien. En duel, les
            // deux combats ont des identifiants qui se recoupent (les ombres chez le révélé, les anges tombés chez la table) : une ombre d'avant
            // faisait revenir un ange mort, qui tombait en cendre à côté du révélé (capture du lot TR du 13 décembre).
            bool fresh = _freshSeat;
            foreach (UnitView u in v.monsters) if (u.alive || (!fresh && _unitsById.ContainsKey(u.id))) alive[u.id] = u;
            var dying = new Dictionary<int, UnitW>();
            if (!fresh)
            {
                foreach (UnitW d in _dying) if (d.monster && d.root != null && DeathSheet(d.death) != null && (d.dyingPending ? Now - d.dyingStart < 4f : Now - d.dyingStart < DeathLife(d.death))) dying[d.id] = d; // une chute jamais lancée (lot non rejoué) ne garde pas sa place plus de 4 s
                foreach (UnitW d in _unitsById.Values) if (d.monster && !alive.ContainsKey(d.id) && DeathSheet(d.death) != null) dying[d.id] = d;
            }
            var list = new List<object>();
            var order = new List<int>();
            foreach (int id in _foeOrder)
            {
                if (alive.TryGetValue(id, out UnitView u)) { list.Add(u); order.Add(id); alive.Remove(id); }
                else if (dying.TryGetValue(id, out UnitW d)) { list.Add(d); order.Add(id); }
            }
            foreach (UnitView u in v.monsters) if (alive.ContainsKey(u.id)) { list.Add(u); order.Add(u.id); }
            _foeOrder.Clear();
            _foeOrder.AddRange(order);
            return list;
        }

        /// <summary>
        /// Les anges morts dans ce lot, une fois leurs coups rejoués (le dernier nombre s'affiche encore sur leur carte) : ils quittent la scène
        /// et tombent en cendre. Avant, un ange abattu en plein combat restait debout, grisé, à 0 PV (capture de Loïc du 9 décembre, « Le Reflet ») :
        /// la vue garde les anges morts dans sa liste, et seul un ange disparu de la liste tombait.
        /// </summary>
        private void FellDeadFoes(PlayerView v, bool animate)
        {
            if (v == null) return;
            foreach (UnitView u in v.monsters)
            {
                if (u.alive || !_unitsById.TryGetValue(u.id, out UnitW uw) || !uw.monster) continue;
                _unitsById.Remove(u.id);
                if (!animate) { DestroyNow(uw.root.gameObject); continue; }
                EmptyAtLastHit(uw);
                uw.dyingStart = Mathf.Max(Now, _lastHitAt) + DeathDelay;
                uw.dyingPending = true;
                _dying.Add(uw);
                // comme dans SyncUnits : sa règle et ses états s'effacent tout de suite, le voisin resté debout élargit la sienne au même endroit
                // (partie en russe, 26 décembre : deux règles l'une sur l'autre pendant les derniers coups)
                DestroyChildren(uw.root, "Règle de l'ange");
                if (uw.status != null) uw.status.gameObject.SetActive(false);
                DebugFellMidFight++;
            }
        }
        /// <summary>Pour le test : les cartes d'anges à l'écran (vivants, et ceux qui finissent de tomber).</summary>
        public int DebugAngelsOnScreen { get { int n = 0; foreach (Transform layer in new Transform[] { _units, _focusLayer }) if (layer != null) foreach (Transform c in layer) if (c.gameObject.activeSelf && c.name.StartsWith("Ange ")) n++; return n; } }
        public int DebugDyingCount => _dying.Count;

        /// <summary>Pour l'essai, qui saute des combats entiers : tout ce qui est encore programmé se fait d'un coup, puis les anges qui tombent et les
        /// effets quittent l'écran (revue 46 : les combats d'avant se jouaient encore sur les captures).</summary>
        public void DebugCalm()
        {
            float now = Now;
            for (int i = 0; i < 2000 && _timeline.Count > 0; i++) { Timed t = _timeline[0]; _timeline.RemoveAt(0); t.act(); }
            _animEnd = now; _lastHitAt = now; _strikesUntil = now; _foeFree = now;
            foreach (UnitW uw in _dying) if (uw != null && uw.root != null) DestroyNow(uw.root.gameObject);
            _dying.Clear();
            foreach (Fx f in _fxList) if (f.life < 1000f) f.life = 0.01f; // (les familiers et les états animés restent) chaque effet finit à sa prochaine image, comme d'habitude (matières rendues)
        }
        private string _fightKey = "";
        /// <summary>Le combat à l'écran : sa case, son nom, et si c'est un duel. La Révélation prend la place d'un combat sans qu'on quitte la table : c'en est un autre.</summary>
        private static string FightKey(PlayerView v)
        {
            Deck.Rules.Flow.FlowView f = v.hasFlow ? v.flow : null;
            if (f == null) return "";
            return (f.grid != null && f.grid.on ? f.grid.totalSteps : -1) + "/" + (f.combat != null ? f.combat.encounterId + (f.combat.duel ? "/duel" : "") + (f.combat.final ? "/final" : "") : "");
        }

        /// <summary>Pour le test : ce qui restait du combat d'avant quand un nouveau a commencé (cartes qui finissaient de tomber, coups en file).</summary>
        public int DebugSweptCards, DebugSweptHits;

        /// <summary>
        /// Un combat commence : la table est nette. La file des coups d'avant peut durer vingt secondes, et les numéros des unités resservent d'un combat
        /// à l'autre : un ange qui finissait de tomber restait debout sous le nouveau, sa règle et ses pastilles mêlées aux siennes (parties entières du
        /// 26 décembre sur le PC : « FAIM » sous « LA ROUE TOURNE »), et ses derniers coups tombaient sur un ange neuf. Les cartes des héros sont refaites
        /// aussi : un coup retiré de la file laissait leur vie en attente pour toujours.
        /// </summary>
        private void SweepLastFight()
        {
            DebugSweptCards += _dying.Count; DebugSweptHits += _timeline.Count(t => t.fight);
            _timeline.RemoveAll(t => t.fight);
            foreach (UnitW uw in _dying.Concat(_unitsById.Values)) if (uw != null && uw.root != null) DestroyNow(uw.root.gameObject);
            _dying.Clear(); _unitsById.Clear();
            _foeOrder.Clear(); _deathHit.Clear(); _popLifts.Clear(); _woundUntil.Clear(); _strikeOn.Clear(); _liveStrikes.Clear();
            for (int i = _fxList.Count - 1; i >= 0; i--)
            {
                Fx f = _fxList[i];
                if (f.rt != null) DestroyNow(f.rt.gameObject);
                if (f.rt2 != null) DestroyNow(f.rt2.gameObject);
                DestroyAsset(f.mat); DestroyAsset(f.mat2);
                _fxList.RemoveAt(i);
            }
            // les familiers aussi : celui du combat d'avant restait sous le nouveau (deux bêtes, deux étiquettes), et celui du Serpent révélé sur la carte
            // du Hibou (partie entière du 26 décembre sur le PC). UpdateFamiliars refait ceux qui sont là
            UiKit.Clear(_pets); _familiars.Clear(); _famArrive.Clear(); UiKit.Clear(_flockLayer); _flock.Clear(); _flockEnters = -10f;
            _relayoutAt = _finaleUntil = _dimFrom = _dimTo = -10f; _myCardNext = 0f;
            _animEnd = _lastHitAt = _strikesUntil = _foeFree = Now;
            Juice.DropLater(); Juice.ClearStamps(); Juice.ClearChains();
        }

        private float _messSince = -1f;
        /// <summary>
        /// Pour l'essai, à chaque image : ce qui traîne à l'écran depuis plus d'une demi-seconde et ne devrait pas (vide si tout est net) : un ange qui
        /// tombe sous un ange vivant, la carte du pas, deux mots dans la bande du haut ; hors d'un combat, le bandeau d'un œil, le bilan du tour ou un tampon.
        /// </summary>
        public string DebugMess()
        {
            string mess = "";
            if ((_v != null && _v.phase == "Combat" && !_v.over) || Now < _finaleUntil)
            {
                foreach (UnitW a in _dying)
                    foreach (UnitW b in _unitsById.Values)
                        if (a.monster && b.monster && a.root != null && b.root != null && Mathf.Abs(a.center.x - b.center.x) < Mathf.Min(a.w, b.w) * 0.4f) mess = "un ange qui tombe sous un autre (n° " + a.id + " et n° " + b.id + ")";
                if (_stepLayer != null) mess = "la carte du pas par-dessus le combat";
                else if (PetsPiled()) mess = "deux familiers l'un sur l'autre";
                else if (PetsOnStates()) mess = "les mots d'un familier sur les états de son héros";
                else if (Juice.DebugBandItems > 1) mess = "deux mots à la fois dans la bande du haut (« " + Juice.DebugStamp + " »)";
            }
            else mess = _eyeStripRt != null ? "le bandeau d'un œil hors du combat" : Juice.DebugRibbonShown ? "le bilan du tour hors du combat" : Juice.DebugStampShown ? "un tampon hors du combat (« " + Juice.DebugStamp + " »)" : "";
            if (mess == "" && FloorSignOpen && PageToRead) mess = "la pancarte de l'étage par-dessus une page à lire";
            if (mess == "" && DebugOmenShown && PageToRead) mess = "la gueule d'un sabotage par-dessus une page à lire";
            if (mess == "" && _guideBubble != null && (DebugOmenShown || _guideTop && (_eyeStripRt != null || Juice.DebugBandItems > 0))) mess = "la bulle de Salem sous une annonce";
            if (mess == "") { _messSince = -1f; return ""; }
            if (_messSince < 0f) _messSince = Now;
            return Now - _messSince > 0.5f ? mess : "";
        }

        /// <summary>Deux familiers visibles au même endroit : celui d'un combat fini, resté sous le nouveau.</summary>
        private bool PetsPiled()
        {
            for (int i = 1; i < _pets.childCount; i++)
                for (int j = 0; j < i; j++)
                {
                    var a = (RectTransform)_pets.GetChild(i); var b = (RectTransform)_pets.GetChild(j);
                    if (!a.gameObject.activeSelf || !b.gameObject.activeSelf || Vector2.Distance(a.anchoredPosition, b.anchoredPosition) > a.sizeDelta.x * 0.4f) continue;
                    if (a.GetComponent<CanvasGroup>().alpha > 0.5f && b.GetComponent<CanvasGroup>().alpha > 0.5f) return true;
                }
            return false;
        }

        /// <summary>Les mots d'un familier (« Morsure 3 · Brûlure 1 ») écrits sur les pastilles de son héros.</summary>
        private bool PetsOnStates()
        {
            foreach (FamW fw in _familiars.Values)
                if (fw != null && fw.root != null && fw.labels != null && fw.labels.gameObject.activeSelf && fw.group.alpha > 0.5f
                    && _unitsById.TryGetValue(fw.heroId, out UnitW uw) && uw.root != null && uw.status != null && uw.status.childCount > 0
                    && -uw.root.anchoredPosition.y - uw.status.anchoredPosition.y < FamLabelsBottom(fw.heroId) - 2f) return true;
            return false;
        }

        /// <summary>Pour le test : anges tombés en plein combat (pas au dernier coup).</summary>
        public int DebugFellMidFight;
        /// <summary>Pour le test : un ange tombé avant le dernier coup de son lot (il n'attend pas les autres), et la dernière chute.</summary>
        public int DebugAshBeforeLast; public string DebugAshLog = "";

        /// <summary>La ligne FoeDied : l'heure du dernier coup qui a abattu cet ange.</summary>
        private void NoteDeathHit(EventLine l, float hit)
        {
            if (l.targetId >= 0) _deathHit[l.targetId] = hit;
            if (l.sourceId >= 0) _deathHit[l.sourceId] = hit;
        }

        /// <summary>Après le rejeu des événements : chaque ange tombé démarre sa planche 2 images après son dernier coup.</summary>
        private void FinalizeDying()
        {
            foreach (UnitW uw in _dying)
            {
                if (!uw.dyingPending) continue;
                uw.dyingPending = false;
                float hit = _deathHit.TryGetValue(uw.id, out float h) ? h : _lastHitAt;
                DebugAshLog = (_deathHit.ContainsKey(uw.id) ? "coup mortel" : "sans coup mortel") + " : cendre à +" + (Mathf.Max(Now, hit) - Now).ToString("0.0") + " s, dernier coup du lot à +" + (Mathf.Max(Now, _lastHitAt) - Now).ToString("0.0") + " s";
                if (_lastHitAt - hit > 0.3f) DebugAshBeforeLast++;
                uw.dyingStart = Mathf.Max(Now, hit) + DeathDelay;
                Texture2D sheet = DeathSheet(uw.death);
                if (sheet == null) continue;
                SpawnDeath(uw, sheet);
                float end = uw.dyingStart + DeathLife(uw.death);
                _relayoutAt = Mathf.Max(_relayoutAt, end + 0.02f);
                At(end + 0.02f, Relayout);
            }
            _deathHit.Clear();
        }

        /// <summary>Planche finie : les anges restants se resserrent.</summary>
        private void Relayout()
        {
            if (Now < _relayoutAt - 0.001f || _v == null) return;
            if (_v.phase == "Combat" && !_v.over) SyncUnits(_v, true);
        }

        private void SpawnDeath(UnitW uw, Texture2D sheet)
        {
            RectTransform rt = UiKit.Rect("Mort " + uw.death, _fx);
            var ri = rt.gameObject.AddComponent<RawImage>();
            ri.texture = sheet; ri.raycastTarget = false; ri.enabled = false;
            ri.uvRect = new Rect(0, 0, 0, 0);
            float k = uw.w / 250f;
            UnitW u = uw;
            float life = DeathLife(uw.death);
            bool lingers = life > DeathFrames / DeathFps + 0.01f;
            var fx = new Fx { rt = rt, t0 = uw.dyingStart, life = life + 0.02f };
            fx.tick = (f, t) =>
            {
                if (t < 0f) { ri.enabled = false; return; }
                ri.enabled = true;
                int fr = Mathf.Clamp(Mathf.FloorToInt(t * DeathFps), 0, DeathFrames - 1);
                ri.uvRect = new Rect(fr % DeathCols / (float)DeathCols, 1f - (fr / DeathCols + 1) / (float)DeathRows, 1f / DeathCols, 1f / DeathRows);
                if (lingers) ri.color = new Color(1f, 1f, 1f, Mathf.Clamp01((life - t) / AshFade)); // le tas s'efface sur la fin de son attente
                Place(rt, u.center.x, u.center.y - 70f * k, 640f * k, 800f * k);
            };
            Place(rt, uw.center.x, uw.center.y - 70f * k, 640f * k, 800f * k);
            _fxList.Add(fx);
            DebugLastDeath = uw.death;
            DebugLastDeathAt = uw.dyingStart;
        }

        /// <summary>Un ange qui tombe : -1 sans planche (ancien fondu), 0 en cours, 1 fini.</summary>
        private int TickDeath(UnitW uw, float now, float st, float dt)
        {
            if (DeathSheet(uw.death) == null) return -1;
            if (uw.dyingPending) { if (now - uw.dyingStart > 4f) return 1; TickUnit(uw, now, st, dt); return 0; } // jamais lancée (lot non rejoué) : on la retire
            float t = now - uw.dyingStart;
            if (t >= DeathLife(uw.death)) return 1;
            if (t < 1f / DeathFps) { TickUnit(uw, now, st, dt); return 0; }
            // Image 1 : la carte, sa barre, sa bulle et ses icônes disparaissent ; la planche continue seule.
            foreach (Graphic g in uw.root.GetComponentsInChildren<Graphic>()) g.canvasRenderer.SetAlpha(0f);
            return 0;
        }
    }
}
