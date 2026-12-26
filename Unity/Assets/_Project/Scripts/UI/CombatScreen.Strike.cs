using System.Collections.Generic;
using Deck.Authority;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Les coups du Paradis : quand un ange frappe un héros, un coup dessiné à l'encre (Resources/Strikes/coup_&lt;nom&gt;, 4 × 4 images
    /// de 640 × 800, 12 images/s, impact à l'image 5) s'abat sur la carte du héros. Élan de l'ange, arrêt sur image, secousse,
    /// éclair, carte écrasée qui recule, poussière ; fissures bleues si l'Armure a tout pris ; cascade pour une attaque sur toute la table.
    /// Repères : Docs/maquette-vfx/README.md, « Les coups du Paradis ».
    /// </summary>
    public sealed partial class CombatScreen
    {
        // L'élan vaut le temps entre le départ de la carte de l'ange et l'impact de sa planche (CardFlipbook.HitTime - StrikeImpactTime) :
        // la carte part tout de suite, plus d'attente immobile au début du moment de l'ange (0,45 s avant le 13 décembre).
        private const float StrikeFps = 12f, StrikeElan = 0.25f;
        private const int StrikeImpact = 5, StrikeFrames = 16, StrikeCols = 4, StrikeRows = 4;
        // Le tour des anges, un ange à la fois (retour de Loïc du 12 décembre : « les animations des attaques des ennemis sont trop
        // rapides, ça rend l'écran illisible, et les attaques se superposent ») :
        //  - l'image d'impact est tenue 2 images de plus (le coup se lit) ; tout passe à 12 i/s, plus de coups suivants en double vitesse ;
        //  - un coup sur une carte coupe le précédent sur la même carte : jamais deux planches l'une sur l'autre ;
        //  - le coup suivant d'un même ange part 4 images après l'impact du précédent ; sur toute la table, une carte après l'autre
        //    (0,15 s) : une cascade qui se lit (les planches débordent de leur carte, c'est voulu : poussière, éclats) ; arrêt sur image et éclair
        //    au premier coup de la vague seulement (douze éclairs crème lavaient l'écran) ;
        //  - l'ange suivant attend que le coup du précédent soit fini.
        // Retour de Loïc du 13 décembre (bêta 6) : « quasiment pas de pause entre les attaques des ennemis, c'est trop long là ». Toujours un
        // ange à la fois, mais l'ange suivant part 0,05 s après l'impact lu du précédent (4 images après l'impact au lieu de 7, plus de pause
        // de 0,25 s, plus d'élan immobile) : d'un impact au suivant, 1,05 s au lieu de 1,7 s. La fin de l'éclaboussure du précédent s'efface
        // quand la planche suivante paraît (jamais deux planches de deux anges à l'écran).
        private const int StrikeHold = 2, StrikeShown = 9;
        private const float StrikeRepeatGap = 4f / 12f, StrikeAllStagger = 0.15f;
        /// <summary>La pause entre deux anges, une fois le coup du précédent lu (secondes d'écran) : presque rien.</summary>
        public const float FoePause = 0.05f;
        /// <summary>La fin d'une planche s'efface sur ce temps (au bout de sa vie, ou quand la planche d'un autre ange la coupe).</summary>
        private const float StrikeFadeOut = 0.12f;
        private static float StrikeImpactTime => StrikeImpact / StrikeFps;
        /// <summary>Durée d'une planche jouée en entier, impact tenu compris.</summary>
        private static float StrikeLife => (StrikeFrames + StrikeHold) / StrikeFps;
        /// <summary>La part d'un coup qui compte (élan du coup, impact tenu, éclaboussure) : l'ange suivant part après.</summary>
        private static float StrikeShownTime => StrikeShown / StrikeFps;
        private static readonly Dictionary<string, Texture2D> StrikeSheets = new Dictionary<string, Texture2D>();

        private float _dimFrom = -10f, _dimTo = -10f, _strikesUntil = -10f;
        private bool _strikeFast;
        /// <summary>Heure d'écran à partir de laquelle l'ennemi suivant peut prendre son moment (fin du précédent + pause).</summary>
        private float _foeFree = -10f;
        /// <summary>La dernière planche de coup posée sur chaque carte (le coup suivant sur la même carte la coupe).</summary>
        private readonly Dictionary<int, Fx> _strikeOn = new Dictionary<int, Fx>();
        /// <summary>Les planches de coup posées, avec le moment (l'ange) de chacune : celle d'un autre ange coupe leur fin.</summary>
        private readonly List<(int slot, Fx fx)> _liveStrikes = new List<(int, Fx)>();
        /// <summary>Une seule tache de blessure à la fois sur une carte de héros : jusqu'à quand dure la sienne.</summary>
        private readonly Dictionary<int, float> _woundUntil = new Dictionary<int, float>();

        /// <summary>Une suite de coups d'un même ange dans un même lot d'événements.</summary>
        private sealed class StrikeSeq
        {
            public int src = -1;
            public float start;
            public bool all;
            public string name;
            public readonly List<int> targets = new List<int>();
            public readonly Dictionary<int, int> reps = new Dictionary<int, int>();
            public float lastHit;
            /// <summary>Écart entre deux vagues de coups (une vague : un coup sur chaque cible) ; fin de la part visible du dernier coup.</summary>
            public float wavePeriod, end;
            /// <summary>Numéro du moment de cet ennemi (tests).</summary>
            public int slot;
        }

        /// <summary>Tests : les moments des ennemis, dans l'ordre (qui, début, fin en heure d'écran, avec des coups dessinés ou non).</summary>
        public readonly List<(int who, float from, float to, bool strikes)> DebugFoeSlots = new List<(int, float, float, bool)>();
        private readonly List<(int slot, int target, Fx fx)> _debugStrikeFx = new List<(int, int, Fx)>();

        private void NoteFoeSlot(int who, float from, float to, bool strikes)
        {
            DebugFoeSlots.Add((who, from, to, strikes));
            if (DebugFoeSlots.Count > 48) DebugFoeSlots.RemoveAt(0);
        }

        /// <summary>
        /// Tests : deux planches de coup à l'écran en même temps qui ne devraient pas l'être (deux ennemis différents, ou deux coups sur
        /// la même carte). Vide si tout passe l'un après l'autre.
        /// </summary>
        public string DebugStrikeOverlaps()
        {
            var bad = new List<string>();
            for (int i = 0; i < _debugStrikeFx.Count; i++)
                for (int j = i + 1; j < _debugStrikeFx.Count; j++)
                {
                    var a = _debugStrikeFx[i]; var b = _debugStrikeFx[j];
                    if (a.slot == b.slot && a.target != b.target) continue; // une vague sur toute la table : chaque coup dans sa carte
                    float from = Mathf.Max(a.fx.t0, b.fx.t0), to = Mathf.Min(a.fx.t0 + a.fx.life, b.fx.t0 + b.fx.life);
                    if (to - from > 0.03f) bad.Add((a.slot == b.slot ? "même carte " : "deux ennemis ") + a.target + "/" + b.target + " (" + (to - from).ToString("0.00") + " s)");
                }
            return string.Join(", ", bad);
        }

        /// <summary>Tests : oublie les moments et les planches notés (avant un tour des anges à vérifier).</summary>
        public void DebugClearFoeSlots() { DebugFoeSlots.Clear(); _debugStrikeFx.Clear(); }

        /// <summary>L'heure où l'ennemi suivant peut commencer : après ce qui est déjà montré, et après le moment de l'ennemi précédent.</summary>
        private float FoeSlotStart(float now, float cursor) => Mathf.Max(Mathf.Max(now + 0.15f, cursor), _foeFree);

        /// <summary>L'ennemi qui agit sort du voile pendant tout son moment.</summary>
        private void Lift(int unitId, float until)
        {
            if (_unitsById.TryGetValue(unitId, out UnitW uw)) uw.liftUntil = Mathf.Max(uw.liftUntil, until);
        }

        /// <summary>Le voile de la scène (20 %) couvre le moment d'un ennemi.</summary>
        private void DimFoeSlot(float from, float until)
        {
            _dimFrom = Mathf.Min(_dimFrom < Now - 5f ? from : _dimFrom, from);
            _dimTo = Mathf.Max(_dimTo, until);
        }

        /// <summary>Tests : moments d'ennemis sans coup dessiné (armure, force, soin, malédiction, sonné) ouverts à l'écran.</summary>
        public int DebugFoeOtherActs;
        private int _foeSlotN;
        private const int NoFoeActor = int.MinValue;

        /// <summary>
        /// Les intentions des anges telles qu'on les voyait pendant la manche (la vue d'avant le lot), dans leur ordre : le soin des anges
        /// et les Membres fantômes glissés ne nomment pas leur auteur ; on le retrouve par son intention annoncée.
        /// </summary>
        private readonly List<(int id, string kinds)> _foeIntents = new List<(int, string)>();

        /// <summary>
        /// Le coup dessiné de chaque ange, tel que la vue d'avant le disait : quand le combat vient de finir, la vue n'a plus d'anges, mais leurs
        /// derniers coups se jouent encore (26 décembre : l'éclat de la dernière Braise, et le coup qui fait perdre la table, tombaient en grandes mains).
        /// </summary>
        private readonly Dictionary<int, (string one, string all)> _foeStrikes = new Dictionary<int, (string, string)>();

        private void KeepFoeIntents(PlayerView old)
        {
            if (old == null || !old.hasFlow || old.flow == null || old.flow.combat == null) return;
            _foeIntents.Clear();
            foreach (var f in old.flow.combat.foes)
            {
                _foeStrikes[f.id] = (f.strike, f.strikeAll);
                var ks = new List<string>();
                foreach (var it in f.intents) ks.Add(it.kind);
                _foeIntents.Add((f.id, "," + string.Join(",", ks) + ","));
            }
        }

        private bool IsFoeUnit(int id) => id >= 0 && (FoeView(id) != null || (_unitsById.TryGetValue(id, out UnitW uw) && uw.monster));

        /// <summary>Le premier ange pas encore passé ce tour dont l'intention annonçait ce geste (soin, encombre…) ; -1 si personne.</summary>
        private int GuessFoeActor(string kind, HashSet<int> acted)
        {
            foreach (var (id, kinds) in _foeIntents)
                if (!acted.Contains(id) && (kinds.Contains("," + kind + ",") || kinds.Contains("," + kind + "_"))) return id;
            return -1;
        }

        /// <summary>
        /// Pendant le tour des anges : qui fait cette ligne (-1 : un ange qu'on ne sait pas nommer), et la famille d'une ligne sans auteur
        /// (soin, encombre ; les lignes suivantes de la même famille restent dans le même moment). NoFoeActor : la ligne suit le moment en cours.
        /// </summary>
        private int FoeActorOf(EventLine l, HashSet<int> acted, out string guess)
        {
            guess = null;
            if (l.vfx == "mouton") return NoFoeActor;   // un mouton va prendre ce coup : l'ange n'a qu'un moment, celui du coup, à la ligne suivante
            if (IsFoeUnit(l.sourceId)) return l.sourceId;
            if (l.sourceId >= 0) return NoFoeActor;
            bool onFoe = IsFoeUnit(l.targetId);
            if (onFoe && (l.kind == "Blocked" || l.kind == "Buffed" || l.kind == "Stunned")) return l.targetId;
            if (onFoe && l.kind == "Healed") { guess = "soin"; return GuessFoeActor("soin", acted); }
            if (!onFoe && l.kind == "Cursed" && l.vfx == "parasite") { guess = "encombre"; return GuessFoeActor("encombre", acted); }
            return NoFoeActor;
        }

        private readonly List<UnityEngine.EventSystems.RaycastResult> _rayHits = new List<UnityEngine.EventSystems.RaycastResult>();

        /// <summary>Le clic tombe sur un bouton ou sur une carte de ma main : ce n'est pas un « dépêche-toi » (il n'accélère pas les coups).</summary>
        private bool ClickOnSomething(Vector2 pos)
        {
            var es = UnityEngine.EventSystems.EventSystem.current;
            if (es == null) return false;
            var ped = new UnityEngine.EventSystems.PointerEventData(es) { position = pos };
            _rayHits.Clear();
            es.RaycastAll(ped, _rayHits);
            if (_rayHits.Count == 0 || _rayHits[0].gameObject == null) return false;
            Transform top = _rayHits[0].gameObject.transform;
            return top.GetComponentInParent<Selectable>() != null || (_hand != null && top.IsChildOf(_hand));
        }

        /// <summary>Blessé : l'encre de sa classe (3,6 s), une seule à la fois sur une carte. Avant, chaque coup en ajoutait une : trois coups, trois taches l'une sur l'autre.</summary>
        private void WoundVfx(int heroId)
        {
            float now = Now;
            if (_woundUntil.TryGetValue(heroId, out float until) && now < until) return;
            _woundUntil[heroId] = now + 3.6f - GreyboxUI.VfxLead;
            ShowClassVfx(heroId, false);
        }

        /// <summary>Pour le test : le coup dessiné de la dernière suite de coups d'un ange (« roue » pour les Roues du Trône).</summary>
        public string DebugLastStrike = "";

        private static Texture2D StrikeSheet(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (!StrikeSheets.TryGetValue(name, out Texture2D t))
            {
                t = StrikeLoads.TryGetValue(name, out ResourceRequest ahead) && ahead.isDone ? ahead.asset as Texture2D : Resources.Load<Texture2D>("Strikes/coup_" + name);
                StrikeLoads.Remove(name);
                StrikeSheets[name] = t;
            }
            return t;
        }

        private static readonly Dictionary<string, ResourceRequest> StrikeLoads = new Dictionary<string, ResourceRequest>();

        /// <summary>
        /// Chaque ange a son coup à lui (24 décembre) : les planches des anges de ce combat se chargent en tâche de fond dès qu'ils sont là,
        /// pour que le premier coup de chacun ne fasse pas attendre l'écran.
        /// </summary>
        private void PreloadStrikes()
        {
            if (!Application.isPlaying || _v == null || !_v.hasFlow || _v.flow == null || _v.flow.combat == null) return;
            foreach (var f in _v.flow.combat.foes) { PreloadStrike(f.strike); if (f.strikeAll != f.strike) PreloadStrike(f.strikeAll); }
        }

        private static void PreloadStrike(string name)
        {
            if (string.IsNullOrEmpty(name) || StrikeSheets.ContainsKey(name) || StrikeLoads.ContainsKey(name)) return;
            StrikeLoads[name] = Resources.LoadAsync<Texture2D>("Strikes/coup_" + name);
        }

        /// <summary>
        /// Le bruit propre à chaque coup, par-dessus celui des dégâts (les bruitages du jeu, plus graves ou plus aigus) : la paille et le bois
        /// de la fourche, le verre du miroir, le livre qui claque. Clé, volume, hauteur.
        /// </summary>
        private static readonly Dictionary<string, (string key, float volume, float pitch)> StrikeSounds = new Dictionary<string, (string, float, float)>
        {
            { "fourche", ("feuilles", 0.8f, 0.9f) }, { "note", ("foire_cloche", 0.55f, 0.7f) }, { "cisailles", ("foire_pince", 0.7f, 1.1f) }, { "mille_yeux", ("foire_bouton", 0.6f, 0.6f) },
            { "aplomb", ("foire_bois", 0.8f, 0.6f) }, { "compte", ("plume", 0.8f, 0.7f) }, { "projecteur", ("neon", 0.75f, 0.9f) }, { "croissant", ("lancer", 0.8f, 0.7f) },
            { "verre", ("foire_verre", 0.75f, 0.85f) }, { "fruit", ("splash", 0.8f, 0.8f) }, { "harpe", ("presage", 0.8f, 0.55f) }, { "ecriteau", ("marteau", 0.7f, 0.9f) },
            { "miroir", ("foire_miroir", 0.8f, 1f) }, { "livre", ("livre_ferme", 0.9f, 0.9f) }, { "epee_feu", ("feu", 0.7f, 1.1f) }, { "rature", ("plume", 0.9f, 0.9f) },
            { "rideau", ("foire_ferraille", 0.75f, 0.8f) }, { "couverts", ("tasse", 0.8f, 1.1f) }, { "cloche", ("foire_cloche_force", 0.5f, 0.75f) }
        };

        /// <summary>Le bruit du dernier coup d'ange (tests).</summary>
        public string DebugLastStrikeSound = "";

        private void StrikeSound(string name)
        {
            if (string.IsNullOrEmpty(name) || !StrikeSounds.TryGetValue(name, out var s)) return;
            DebugLastStrikeSound = s.key;
            Sfx.Play(s.key, s.volume, s.pitch);
        }

        /// <summary>Tests (lot AN) : joue le coup d'un ange sur le premier héros à l'écran ; rend l'heure d'écran de l'impact, -1 si la planche manque.</summary>
        public float DebugPlayStrike(string name, int amount)
        {
            if (StrikeSheet(name) == null) return -1f;
            UnitW pick = null;
            foreach (UnitW uw in _unitsById.Values) if (uw.root != null && uw.hero && !uw.creature && !uw.key.Contains(":demon:")) { pick = uw; break; }
            if (pick == null) return -1f;
            float t0 = Now + 0.05f, hit = t0 + StrikeImpactTime;
            int target = pick.id;
            DebugLastStrikeSound = "";
            SpawnStrike(name, target, t0, ++_foeSlotN);
            At(hit, () => StrikeImpactAt(target, amount, name));
            Pop(target, "-" + amount, UiKit.Red, null, hit, true, amount, true);
            return hit;
        }

        private Deck.Rules.Flow.FoeV FoeView(int id)
        {
            if (_v == null || !_v.hasFlow || _v.flow == null || _v.flow.combat == null) return null;
            foreach (var f in _v.flow.combat.foes) if (f.id == id) return f;
            return null;
        }

        /// <summary>Commence une suite de coups : qui frappe, sur qui, une fois ou sur toute la table.</summary>
        private StrikeSeq BeginStrikes(IReadOnlyList<EventLine> lines, int i, float start)
        {
            EventLine first = lines[i];
            var s = new StrikeSeq { src = first.sourceId, start = start };
            var counts = new Dictionary<int, int>();
            for (int j = i; j < lines.Count; j++)
            {
                EventLine l = lines[j];
                if (l.kind == "CardPlayed" || l.kind == "MonsterTurn" || l.kind == "RoundStarted") break;
                if (l.kind != "Damaged" || l.vfx != "coup_ange") continue;
                if (l.sourceId != s.src) break;
                if (!counts.ContainsKey(l.targetId)) { counts[l.targetId] = 0; s.targets.Add(l.targetId); }
                counts[l.targetId]++;
            }
            s.all = s.targets.Count >= 2;
            Deck.Rules.Flow.FoeV foe = FoeView(s.src);
            (string one, string all) his = foe != null ? (foe.strike, foe.strikeAll) : _foeStrikes.TryGetValue(s.src, out var was) ? was : ("", "");
            s.name = (s.all && !string.IsNullOrEmpty(his.all) ? his.all : his.one) ?? "";
            // Melchisédech : certaines de ses cartes ont leur propre coup (les Roues du Trône : la roue d'yeux). La carte est la dernière
            // ligne « carte jouée » de sa main avant ces coups (la Balle du Chien la redit sur sa ligne « balle »).
            for (int j = i - 1; j >= 0; j--)
            {
                EventLine p = lines[j];
                bool played = p.kind == "CardPlayed" && p.sourceId == s.src, fetched = p.vfx == "balle" && !string.IsNullOrEmpty(p.card);
                if (!played && !fetched) { if (p.kind == "MonsterTurn" || p.kind == "RoundStarted") break; continue; }
                string own = Deck.Rules.Flow.FlowContent.BossStrikeOf(p.card);
                if (own != "" && StrikeSheet(own) != null) s.name = own;
                break;
            }
            DebugLastStrike = s.name;
            if (StrikeSheet(s.name) == null) s.name = StrikeSheet("main") != null ? "main" : ""; // coup pas encore dessiné : la grande main
            // Le rythme de la suite : une vague = un coup sur chaque cible, une carte après l'autre ; la vague suivante part 4 images
            // après le dernier impact de la précédente. La fin de la suite dit quand l'ennemi suivant peut prendre son moment.
            int waves = 1;
            foreach (int c in counts.Values) waves = Mathf.Max(waves, c);
            float span = s.all ? (s.targets.Count - 1) * StrikeAllStagger : 0f;
            s.wavePeriod = span + StrikeImpactTime + StrikeRepeatGap;
            s.end = start + StrikeElan + (waves - 1) * s.wavePeriod + span + StrikeShownTime;
            return s;
        }

        /// <summary>Place un coup de la suite et rend l'heure de son impact (heure d'écran).</summary>
        private float ScheduleStrike(StrikeSeq s, EventLine l)
        {
            int rep = s.reps.TryGetValue(l.targetId, out int r) ? r : 0;
            s.reps[l.targetId] = rep + 1;
            int k = s.all ? Mathf.Max(0, s.targets.IndexOf(l.targetId)) : 0;
            // vague « rep », carte k : tout à 12 i/s (avant, les coups suivants partaient deux fois plus vite, par-dessus le premier)
            float t0 = s.start + StrikeElan + rep * s.wavePeriod + k * StrikeAllStagger;
            float hit = t0 + StrikeImpactTime;
            int target = l.targetId, amount = l.amount;
            string name = s.name;
            if (!string.IsNullOrEmpty(name)) SpawnStrike(name, target, t0, s.slot);
            bool lead = k == 0;
            At(hit, () => StrikeImpactAt(target, amount, name, lead));
            s.lastHit = Mathf.Max(s.lastHit, hit);
            _strikesUntil = Mathf.Max(_strikesUntil, t0 + StrikeShownTime);
            return hit;
        }

        /// <summary>
        /// L'élan : la scène s'assombrit de 20 %, l'ange qui frappe sort du voile pour tout son moment, puis avance vers la table ;
        /// son pas en avant tombe sur le premier impact.
        /// </summary>
        private void StrikeElanAt(StrikeSeq s)
        {
            int src = s.src;
            float from = s.start, until = s.end;
            At(from, () => { Lift(src, until); Sfx.Play("ange_elan", 0.6f); });
            float lunge = Mathf.Max(from, from + StrikeElan + StrikeImpactTime - Deck.Vfx.CardFlipbook.HitTime);
            At(lunge, () => { StartAttack(src, Now); Act(src, 0); });
            DimFoeSlot(from, until);
        }

        /// <summary>
        /// La planche du coup, ancrée sur la carte du héros (boîte x 195..445, y 275..665 de l'image). Un coup sur une carte coupe
        /// la planche précédente de cette carte (jamais deux planches l'une sur l'autre).
        /// </summary>
        private void SpawnStrike(string name, int targetId, float t0, int slot)
        {
            Texture2D sheet = StrikeSheet(name);
            if (sheet == null || !_unitsById.TryGetValue(targetId, out UnitW uw)) return;
            RectTransform rt = UiKit.Rect("Coup " + name, _fx);
            var ri = rt.gameObject.AddComponent<StrikeCell>();
            ri.texture = sheet; ri.raycastTarget = false;
            float k = uw.w / 250f;
            Place(rt, uw.center.x, uw.center.y - 70f * k, 640f * k, 800f * k);
            // sur ma carte, plus grande, l'image monte jusqu'à la barre du haut : le bras et la corde en descendent, net
            ri.soft = uw.center.y - 470f * k < 90f ? new Vector4(StrikeCell.FromSky.x, 0f, StrikeCell.FromSky.z, StrikeCell.FromSky.w) : StrikeCell.FromSky;
            var fx = new Fx { rt = rt, t0 = t0, life = StrikeLife + 0.05f };
            if (_strikeOn.TryGetValue(targetId, out Fx prev) && prev.rt != null && prev.t0 < t0) prev.life = Mathf.Min(prev.life, t0 - prev.t0);
            _strikeOn[targetId] = fx;
            // la planche d'un autre ange coupe la fin des éclaboussures du précédent (elles s'effacent juste avant) : l'ange suivant part
            // presque aussitôt, et jamais deux anges à l'écran en même temps
            for (int i = _liveStrikes.Count - 1; i >= 0; i--)
            {
                (int s, Fx o) = _liveStrikes[i];
                if (o.rt == null || o.t0 + o.life < Now - 0.5f) { _liveStrikes.RemoveAt(i); continue; }
                if (s != slot && o.t0 < t0) o.life = Mathf.Min(o.life, t0 - o.t0);
            }
            _liveStrikes.Add((slot, fx));
            _debugStrikeFx.Add((slot, targetId, fx));
            if (_debugStrikeFx.Count > 96) _debugStrikeFx.RemoveAt(0);
            fx.tick = (f, t) =>
            {
                if (t < 0f) { ri.enabled = false; return; }
                ri.enabled = true;
                float left = f.life - t; // coupée par l'ange suivant, ou au bout de sa planche : elle s'efface au lieu de disparaître d'un coup
                ri.color = new Color(1f, 1f, 1f, left < StrikeFadeOut ? Mathf.Clamp01(left / StrikeFadeOut) : 1f);
                // l'image d'impact tenue StrikeHold images de plus
                int d = Mathf.FloorToInt(t * StrikeFps);
                int fr = d <= StrikeImpact ? d : d <= StrikeImpact + StrikeHold ? StrikeImpact : d - StrikeHold;
                fr = Mathf.Clamp(fr, 0, StrikeFrames - 1);
                int col = fr % StrikeCols, row = fr / StrikeCols;
                ri.uvRect = new Rect(col / (float)StrikeCols, 1f - (row + 1) / (float)StrikeRows, 1f / StrikeCols, 1f / StrikeRows);
                if (_unitsById.TryGetValue(targetId, out UnitW u) && u.root != null)
                    Place(rt, u.center.x, u.center.y - 70f * k, 640f * k, 800f * k);
            };
            _fxList.Add(fx);
        }

        /// <summary>L'impact : arrêt sur image, secousse selon les dégâts, éclair, carte écrasée qui recule, poussière ; fissures si l'Armure a tout pris.</summary>
        private void StrikeImpactAt(int targetId, int amount, string name, bool lead = true)
        {
            if (!_unitsById.TryGetValue(targetId, out UnitW uw)) return;
            if (Application.isPlaying)
            {
                if (lead) StrikeSound(name);
                if (lead) Juice.HitStop(0.09f);
                Juice.Shake(name == "poing" ? 28f : amount <= 0 ? 4f : amount < 10 ? 6f : amount <= 20 ? 12f : 18f, name == "poing" ? 0.55f : 0.3f);
                if (name == "poing") Juice.HitStop(0.12f);
                if (lead) Juice.Flash(UiKit.Cream, 0.45f, 1f / 12f);
                if (name == "poing" || amount >= 12) ImageFx.Punch(uw.center, name == "poing" ? 1f : Mathf.Clamp01(amount / 30f)); // la page gondole
            }
            if (amount > 0)
            {
                uw.squashStart = Now;
                uw.recoilAmp = 14f;
                if (name == "corde") uw.liftStart = Now;
                Dust(uw);
            }
            else Cracks(uw);
        }

        private void Dust(UnitW uw)
        {
            Vector2 feet = uw.center + new Vector2(0f, uw.h * 0.5f - 6f);
            for (int i = 0; i < 7; i++)
            {
                Image p = Img(_fx, "pastille_nombre", "Poussière");
                p.color = new Color(0.93f, 0.89f, 0.78f, 0.9f);
                float ang = Mathf.Lerp(200f, 340f, i / 6f) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                float size = 18f + (i * 37 % 13);
                RectTransform rt = p.rectTransform;
                Place(rt, feet.x, feet.y, size, size);
                var fx = new Fx { rt = rt, t0 = Now, life = 0.55f };
                fx.tick = (f, t) =>
                {
                    float q = Step(t) / 0.55f;
                    Vector2 c = feet + new Vector2(dir.x * 70f * q, -Mathf.Abs(dir.y) * 34f * q);
                    Place(rt, c.x, c.y, size * (1f + q), size * (1f + q));
                    p.color = new Color(0.93f, 0.89f, 0.78f, 0.9f * (1f - q));
                };
                _fxList.Add(fx);
            }
        }

        /// <summary>L'Armure a tout pris : des fissures bleues sur le bouclier, pas de recul.</summary>
        private void Cracks(UnitW uw)
        {
            if (uw.blockRt == null) return;
            Vector2 at = uw.blockRt.anchoredPosition;
            for (int i = 0; i < 4; i++)
            {
                Image c = Img(uw.root, "__aucun", "Fissure");
                c.sprite = null;
                c.color = UiKit.Blue;
                RectTransform rt = c.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.sizeDelta = new Vector2(22f + i * 5f, 3f);
                rt.anchoredPosition = at;
                rt.localEulerAngles = new Vector3(0, 0, 25f + i * 85f);
                var fx = new Fx { rt = rt, t0 = Now, life = 0.8f };
                fx.tick = (f, t) => { float q = Mathf.Clamp01(t / 0.8f); c.color = new Color(UiKit.Blue.r, UiKit.Blue.g, UiKit.Blue.b, 1f - q * q); };
                _fxList.Add(fx);
            }
        }

        /// <summary>À chaque image : le voile de l'élan, et l'accélération (clic ou Espace : × 2, × 3 avant que les coups ne ralentissent) pendant les coups.</summary>
        private void TickStrikes(float dt)
        {
            float now = Now;
            float a = now >= _dimFrom && now < _dimTo ? 0.2f * Mathf.Clamp01((now - _dimFrom) / 0.15f) * Mathf.Clamp01((_dimTo - now) / 0.25f) : 0f;
            Color vc = _focusVeil.color; vc.a = a; _focusVeil.color = vc;
            if (now > _strikesUntil) { _strikeFast = false; return; }
            if (!Application.isPlaying || Juice.Held) return; // sous l'entracte, le clic tenu passe l'entracte : il ne presse pas les coups
            var mouse = UnityEngine.InputSystem.Mouse.current;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            // Espace, ou un clic sur la table : « dépêche-toi ». Un clic sur une carte de ma main ou sur un bouton n'accélère plus rien :
            // je prépare mon tour pendant les coups, et ils restaient illisibles (× 3 à chaque clic).
            bool click = mouse != null && mouse.leftButton.wasPressedThisFrame && !ClickOnSomething(mouse.position.ReadValue());
            if (click || (kb != null && kb.spaceKey.wasPressedThisFrame)) { _strikeFast = true; DebugStrikeFastSeen = true; }
            if (_strikeFast) _timeShift += dt;
        }
    }
}
