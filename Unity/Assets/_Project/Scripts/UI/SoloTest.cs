using System.Collections;
using System.Collections.Generic;
using System.IO;
using Deck.Authority;
using UnityEngine;

namespace Deck.UI
{
    /// <summary>
    /// Essai d'une partie seul, lancée comme depuis JOUER SEUL : avec « -deck-solo-test dossier », l'écran de démarrage choisit
    /// la partie courte et le Hibou, puis un robot joue aussi mon siège jusqu'à la fin. Une capture de la caméra du jeu à chaque
    /// nouvel écran, le journal note les écrans traversés et les erreurs, puis le jeu se ferme.
    /// </summary>
    public sealed class SoloTest : MonoBehaviour
    {
        public const string SoloClass = "hibou";
        /// <summary>« -deck-class poisson » (ou chien…) : le héros de l'essai ; sinon le Hibou.</summary>
        public static string ClassFromArgs()
        {
            string[] a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-deck-class") return a[i + 1];
            return SoloClass;
        }
        private readonly HashSet<string> _badges = new HashSet<string>();
        private int _combatNo = -1, _roundShot, _gobble, _fallShot, _gageShot, _bothShot, _seizeShot;
        private readonly Dictionary<int, int> _lastGage = new Dictionary<int, int>();
        private bool _wasCombat, _styleTaken, _rodageShot, _wordsSeen, _roleSeen;
        public static string StyleFromArgs()
        {
            string[] a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-deck-style") return a[i + 1];
            return null;
        }
        private LocalGameController _c;
        private string _dir;
        private int _errors, _shots;
        private bool _fezVote, _fezFlight, _fezWorn, _fezFinal;
        private readonly List<string> _trail = new List<string>();

        public static bool GrandFromArgs() => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-deck-solo-grand") >= 0;

        public static string DirFromArgs()
        {
            string[] a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-deck-solo-test") return a[i + 1];
            return null;
        }

        public void Run(LocalGameController c, string dir)
        {
            _c = c;
            _dir = dir;
            Directory.CreateDirectory(_dir);
            Application.logMessageReceived += OnLog;
            StartCoroutine(Loop());
        }

        private void OnDestroy() => Application.logMessageReceived -= OnLog;

        private void OnLog(string msg, string stack, LogType type)
        {
            if (type != LogType.Exception && type != LogType.Error) return;
            if (msg.StartsWith("[SOLO]")) return;
            _errors++;
            if (_errors <= 15) Debug.Log("[SOLO] ERREUR " + msg + "\n" + stack);
        }

        private IEnumerator Loop()
        {
            yield return new WaitForSecondsRealtime(2f);
            Debug.Log("[SOLO] partie " + (_c.fullGame ? "complète" : "courte") + ", siège " + _c.Seat + " (" + GameLaunch.ClassId + ")");
            float t0 = Time.realtimeSinceStartup;
            string last = "";
            int stuck = 0;
            var seen = new HashSet<string>();
            while (Time.realtimeSinceStartup - t0 < 1500f)
            {
                _c.Ui.SkipCinematic();
                if (_c.Ui.Entracte != null) _c.Ui.Entracte.Skip();
                PlayerView v = _c.Authority.ViewFor(_c.Seat);
                string chapter = v.hasFlow && v.flow != null ? v.flow.chapterId : "";
                string grid = v.hasFlow && v.flow != null && v.flow.grid != null && v.flow.grid.on ? " · " + (Deck.Rules.Flow.FlowPhase)v.flow.phase : "";
                string key = v.phase + (v.over ? " (fin)" : "") + " · " + chapter + grid;
                if (key != last)
                {
                    last = key;
                    _trail.Add(key);
                    Debug.Log("[SOLO] écran : " + key + (v.hasFlow && v.flow != null && v.phase == "Event" ? " — " + v.flow.evt.title : ""));
                    string kind = v.phase + (v.over ? "_fin" : "") + grid.Replace(" · ", "_");
                    if (seen.Add(kind + chapter) && _shots < 30)
                    {
                        yield return new WaitForSecondsRealtime(1.2f);
                        _c.Ui.Combat?.DebugDismissNotice();
                        yield return new WaitForSecondsRealtime(0.3f);
                        _shots++;
                        yield return Shot("solo_" + _shots.ToString("00") + "_" + kind.ToLowerInvariant() + (chapter.Length > 0 ? "_" + chapter : "") + ".png");
                    }
                }
                if (v.hasFlow && v.flow != null)
                {
                    if (!_fezVote && v.phase == "Event" && v.flow.evt.id == "fez")
                    {
                        _fezVote = true;
                        yield return new WaitForSecondsRealtime(1.5f);
                        yield return Shot("unity_fez.png");
                        Debug.Log("[SOLO] le Fez sort");
                    }
                    if (_fezVote && !_fezFlight && v.flow.fez >= 0)
                    {
                        _fezFlight = true;
                        Debug.Log("[SOLO] le Fez va au siège " + v.flow.fez);
                        yield return new WaitForSecondsRealtime(1.0f);
                        yield return Shot("unity_fez_envol.png");
                    }
                    if (_fezFlight && !_fezWorn && v.phase == "Combat" && !v.over)
                    {
                        _fezWorn = true;
                        int back = _c.Seat;
                        _c.SelectSeat(v.flow.fez);
                        yield return new WaitForSecondsRealtime(2.5f);
                        _c.Ui.Combat?.DebugDismissNotice();
                        _c.Ui.Combat?.DebugClear();
                        Juice.ClearChains();
                        yield return new WaitForSecondsRealtime(1.2f);
                        yield return Shot("unity_fez_porte.png");
                        _c.SelectSeat(back);
                    }
                    if (_fezWorn && !_fezFinal && v.phase == "Combat" && v.flow.combat.final)
                    {
                        _fezFinal = true;
                        foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                        _c.Ui.SkipCinematic();
                        yield return new WaitForSecondsRealtime(0.6f);
                        _c.Ui.Combat?.DebugDismissNotice();
                        yield return new WaitForSecondsRealtime(1.5f);
                        yield return Shot("unity_fez_final.png");
                    }
                }
                // « -deck-style gober » : au Bagage, mon siège prend ce style s'il est proposé (pour voir la Gueule du Serpent, etc.)
                string wantStyle = StyleFromArgs();
                if (wantStyle != null && !_styleTaken && v.hasFlow && v.flow != null && v.flow.bag != null && v.flow.bag.offers != null && (Deck.Rules.Flow.FlowPhase)v.flow.phase == Deck.Rules.Flow.FlowPhase.Bag)
                {
                    var offer = v.flow.bag.offers.Find(o => o.id == "style_" + wantStyle);
                    _styleTaken = true;
                    Debug.Log("[SOLO] style « " + wantStyle + " » " + (offer != null ? "pris" : "pas proposé (" + string.Join(", ", v.flow.bag.offers.ConvertAll(o => o.id)) + ")"));
                    if (offer != null) { _c.Submit(PlayerIntent.Flow(v.playerId, Deck.Rules.Flow.IntentKind.Bag, offer.index)); yield return new WaitForSecondsRealtime(0.5f); }
                }
                // Les nouveaux héros (Poisson, Chien) : un tour 2 par combat, la 1re apparition de chaque pastille, le 1er héros tombé, un ange qu'on peut gober
                // si le sort tombe sur moi, « j'accepte » : sinon la carte du Possédé reste devant toutes les captures
                if (v.isTraitor && !_roleSeen) { _roleSeen = true; Debug.Log("[SOLO] je suis le possédé : j'accepte"); _c.Ui.MarkRevealSeen(v.playerId); yield return new WaitForSecondsRealtime(0.3f); }
                bool inFight = v.phase == "Combat" && !v.over && v.hasFlow && v.flow != null && v.flow.combat != null;
                if (inFight && !_wasCombat) { _combatNo++; _roundShot = 0; }
                _wasCombat = inFight;
                if (inFight)
                {
                    var cb = v.flow.combat;
                    foreach (var f in cb.foes) foreach (var s in f.statuses)
                        if (_badges.Add("ange:" + s.id)) { Debug.Log("[SOLO] pastille d'ange : " + s.id + " « " + s.name + " » " + s.amount); if (_badges.Count < 14) yield return BadgeShot("ange_" + s.id); }
                    foreach (var h in cb.heroes) foreach (var s in h.statuses)
                        if (_badges.Add("heros:" + s.id)) { Debug.Log("[SOLO] pastille de héros : " + s.id + " « " + s.name + " » " + s.amount + " sur " + h.classId); if (_badges.Count < 14) yield return BadgeShot("heros_" + s.id); }
                    if (_gobble == 0 && cb.foes.Exists(f => f.alive && f.gobbleAt > 0 && f.hp <= f.gobbleAt)) { _gobble = 1; Debug.Log("[SOLO] un ange peut être gobé"); yield return BadgeShot("gober"); }
                    if (_fallShot == 0 && cb.heroes.Exists(h => !h.alive)) { _fallShot = 1; Debug.Log("[SOLO] un héros tombé"); yield return new WaitForSecondsRealtime(1.5f); yield return BadgeShot("heros_tombe"); }
                    // le Gage du Rat (9 décembre) : trait doré sur la barre de vie, puis SAISI quand le Gage rattrape les PV
                    var scr = _c.Ui.Combat;
                    if (scr != null && _gageShot == 0 && scr.DebugGageMarks > 0) { _gageShot = 1; Debug.Log("[SOLO] trait doré du Gage à " + scr.DebugGageAt.ToString("0.00")); yield return BadgeShot("gage_trait"); }
                    if (scr != null && _bothShot == 0 && scr.DebugGageMarks > 0 && scr.DebugGobbleMarks > 0) { _bothShot = 1; Debug.Log("[SOLO] trait doré " + scr.DebugGageAt.ToString("0.00") + " et croc vert " + scr.DebugGobbleAt.ToString("0.00") + " sur les barres"); yield return BadgeShot("gage_et_croc"); }
                    foreach (var f in cb.foes)
                    {
                        int g = f.marks != null && f.marks.Count > 3 ? f.marks[3] : 0;
                        if (!f.alive && _seizeShot == 0 && _lastGage.TryGetValue(f.id, out int lg) && lg > 0) { _seizeShot = 1; Debug.Log("[SOLO] un ange au Gage " + lg + " est tombé (Saisie ?)"); yield return new WaitForSecondsRealtime(0.1f); yield return Shot("solo_" + ClassFromArgs() + "_saisi.png"); }
                        if (f.alive) _lastGage[f.id] = g; else _lastGage.Remove(f.id);
                    }
                    var rod = cb.hand.Find(h => h.breakIn > 0);
                    if (!_rodageShot && rod != null) { _rodageShot = true; Debug.Log("[SOLO] Rodage en main : " + rod.name + " " + rod.uses + " sur " + rod.breakIn); yield return BadgeShot("rodage"); }
                    if (_combatNo < 4 && _roundShot == 0 && cb.round >= 2) { _roundShot = 1; yield return BadgeShot("combat" + (_combatNo + 1) + "_tour2"); }
                }
                if (_c.Over) break;
                bool acted = _c.StepAll();
                stuck = acted ? 0 : stuck + 1;
                if (stuck > 300) { Debug.Log("[SOLO] BLOQUÉ : plus personne ne joue à l'écran " + key); break; }
                yield return new WaitForSecondsRealtime(0.03f);
            }
            yield return new WaitForSecondsRealtime(1.5f);
            _c.Ui.Combat?.DebugSkipEndIntro();
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Shot("solo_99_dernier_ecran.png");
            PlayerView end = _c.Authority.ViewFor(_c.Seat);
            Debug.Log("[SOLO] arrivé à la fin : " + _c.Over + (end.hasFlow && end.flow != null ? " — " + end.flow.over.title : "") + " ; erreurs : " + _errors +
                      " ; durée " + Mathf.RoundToInt(Time.realtimeSinceStartup - t0) + " s ; écrans : " + string.Join(" > ", _trail));
            Application.Quit(_c.Over && _errors == 0 ? 0 : 1);
        }

        private IEnumerator BadgeShot(string what)
        {
            yield return new WaitForSecondsRealtime(0.8f);
            _c.Ui.Combat?.DebugDismissNotice();
            yield return Shot("solo_" + ClassFromArgs() + "_" + what + ".png");
        }

        private IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            Camera cam = _c.uiCamera;
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            float aspect = cam.aspect;
            cam.targetTexture = rt;
            cam.aspect = 16f / 9f;
            Canvas.ForceUpdateCanvases();
            _c.Ui.Combat?.Tick();
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            cam.aspect = aspect;
            File.WriteAllBytes(Path.Combine(_dir, name), tex.EncodeToPNG());
            Destroy(rt);
            Destroy(tex);
        }
    }
}
