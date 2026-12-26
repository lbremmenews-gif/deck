using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
        /// <summary>« -deck-class poisson » (ou chien…) : le héros de l'essai ; sinon le Hibou, ou le Rat sur la grande carte.</summary>
        public static string ClassFromArgs()
        {
            string[] a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-deck-class") return a[i + 1];
            return GrandFromArgs() ? "rat" : SoloClass;
        }
        private readonly HashSet<string> _badges = new HashSet<string>();
        private int _combatNo = -1, _roundShot, _gobble, _fallShot, _gageShot, _bothShot, _seizeShot;
        private readonly Dictionary<int, int> _lastGage = new Dictionary<int, int>();
        private readonly HashSet<int> _rodUses = new HashSet<int>();
        private readonly HashSet<string> _tips = new HashSet<string>(), _words = new HashSet<string>();
        private int _belly, _wordCount;
        private readonly HashSet<string> _fezSeen = new HashSet<string>();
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
        private readonly HashSet<string> _hostCards = new HashSet<string>();
        private bool _veilShot, _finalEyesSeen;
        private readonly List<string> _trail = new List<string>();
        // le guide de Salem (« -deck-guide ») : une capture par bulle, puis « COMPRIS » ; « NE PLUS M'AIDER » essayé une fois
        private readonly HashSet<string> _guides = new HashSet<string>();
        private string _guideSaved;
        private bool _guideOffTried;

        /// <summary>
        /// « -deck-rythme » : la partie au rythme du vrai jeu. En combat, seul mon siège est joué par le robot de l'essai (un geste
        /// toutes les 0,4 s) ; les autres robots suivent le rythme du jeu (LocalGameController.Update : ils attendent que j'aie fini
        /// mon tour, puis un geste à la fois, puis les anges). Sert à voir l'ordre et les coups des anges comme un joueur les voit.
        /// </summary>
        public static bool PacedFromArgs() => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-deck-rythme") >= 0;
        private int _pacedSeen = -1, _strikeChecks, _strikeLate;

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
            StartCoroutine(WatchWords());
        }

        private void OnDestroy() => Application.logMessageReceived -= OnLog;

        private void OnLog(string msg, string stack, LogType type)
        {
            if (type != LogType.Exception && type != LogType.Error) return;
            if (msg.StartsWith("[SOLO]")) return;
            _errors++;
            if (_errors <= 15) Debug.Log("[SOLO] ERREUR " + msg + "\n" + stack);
        }

        /// <summary>
        /// Avec « -deck-films » : chaque film qui part est capturé (une image, le bouton pour passer, l'écran juste après), avec au journal
        /// les bruitages et la ligne du Lecteur pendant le film, le décompte de la boule, et la musique qui reprend ensuite.
        /// L'intro court 6 s avant d'être passée, les autres 3 s.
        /// </summary>
        private IEnumerator FilmWatch()
        {
            // l'intro est déjà partie quand on arrive ici : sans la compter, elle jouait 90 s d'affilée et aucun autre film ne pouvait partir (PC, 26 décembre)
            int seen = FilmPlayer.Playing ? FilmPlayer.Started - 1 : FilmPlayer.Started;
            Debug.Log("[SOLO] films : " + (FilmPlayer.Enabled ? "oui" : "non") + " ; dossier " + FilmPlayer.Folder + " ; intro de la table de base : " + FilmPlayer.Has(FilmNames.Intro(new[] { "serpent", "crapaud", "rat", "hibou" })));
            while (true)
            {
                CombatScreen scr = _c.Ui.Combat;
                if (FilmPlayer.Started > seen && FilmPlayer.Playing)
                {
                    _filmBusy = true;
                    seen = FilmPlayer.Started;
                    string name = FilmPlayer.Current;
                    int sfx0 = Sfx.Played, say0 = Narrator.Spoken;
                    Debug.Log("[SOLO] film « " + name + " » : il part (n° " + seen + ")");
                    yield return new WaitForSecondsRealtime(1.0f);
                    if (FilmPlayer.Playing) yield return WindowShot("film_" + name + ".png");
                    yield return new WaitForSecondsRealtime(1.5f);
                    if (FilmPlayer.Playing) yield return WindowShot("film_" + name + "_passer.png");
                    // le son du film sort-il vraiment ? (zip bêta n° 3 : « pas de son dans l'intro » ; le jeu n'avait pas d'oreilles, Ears.cs)
                    Debug.Log("[SOLO] film « " + name + " » : niveau de sortie " + Ears.OutputLevel().ToString("0.0000") + " (pointe sur 1,5 s " + Ears.RecentPeak.ToString("0.0000") + ")" + " (" + Ears.Count + " oreille(s))");
                    yield return new WaitForSecondsRealtime(name.StartsWith("intro_") ? 3.5f : 0.5f);
                    float hold = ArcanaAuthority.BallClock.HoldUntil - Time.unscaledTime;
                    Debug.Log("[SOLO] film « " + name + " » : " + (Sfx.Played - sfx0) + " bruitage(s) pendant le film ; Lecteur " + (Narrator.Spoken == say0 ? "muet" : "a parlé " + (Narrator.Spoken - say0) + " fois")
                              + " ; boule retenue encore " + hold.ToString("0.0") + " s ; le film joue encore : " + FilmPlayer.Playing);
                    if (FilmPlayer.Playing) FilmPlayer.Skip();
                    yield return new WaitForSecondsRealtime(3f);
                    yield return WindowShot("film_" + name + "_apres.png");
                    Debug.Log("[SOLO] après « " + name + " » : film fini " + !FilmPlayer.Playing + ", musique « " + MusicPlayer.CurrentKey + " », audible " + MusicPlayer.Audible + ", niveau de sortie " + Ears.OutputLevel().ToString("0.0000") + ", fond d'ambiance « " + AmbiencePlayer.CurrentKey + " »");
                    _filmBusy = false;
                }
                if (scr != null && scr.DebugFusedSheet.Length > 0 && !FilmPlayer.Playing && _fused.Add(scr.DebugFusedSheet))
                {
                    Debug.Log("[SOLO] combat final : Melchisedec fusionné, planche « " + scr.DebugFusedSheet + " »");
                    for (int k = 0; k < 3; k++) { yield return new WaitForSecondsRealtime(0.9f); yield return Shot("melchisedech_" + scr.DebugFusedSheet + "_" + k + ".png"); }
                }
                yield return new WaitForSecondsRealtime(0.1f);
            }
        }
        private readonly HashSet<string> _fused = new HashSet<string>();
        private bool _filmBusy;

        /// <summary>Capture de la fenêtre du jeu telle qu'elle s'affiche : le film est sur un canevas plein écran, hors de la caméra des captures.</summary>
        private IEnumerator WindowShot(string name)
        {
            yield return new WaitForEndOfFrame();
            Texture2D tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(_dir, name), tex.EncodeToPNG());
            Destroy(tex);
        }

        private IEnumerator Loop()
        {
            yield return new WaitForSecondsRealtime(2f);
            Debug.Log("[SOLO] partie " + (_c.fullGame ? "complète" : "courte") + ", siège " + _c.Seat + " (" + GameLaunch.ClassId + ")");
            float t0 = Time.realtimeSinceStartup;
            if (FilmPlayer.Enabled) StartCoroutine(FilmWatch());
            if (SalemGuide.Enabled) { _guideSaved = SalemGuide.DebugSaveState(); SalemGuide.Restart(); Debug.Log("[SOLO] guide de Salem : tout redire (le réglage du joueur sera rendu à la fin)"); }
            bool paced = PacedFromArgs();
            if (paced) Debug.Log("[SOLO] au rythme du jeu : en combat, les robots attendent la fin de mon tour, un geste à la fois");
            string last = "";
            int stuck = 0;
            var seen = new HashSet<string>();
            while (Time.realtimeSinceStartup - t0 < 1500f)
            {
                if (!FilmPlayer.Playing) _c.Ui.SkipCinematic(); // un film joue : on le laisse (FilmWatch le passe)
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
                        if (!FilmPlayer.Playing) _c.Ui.SkipCinematic();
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
                    // le combat final tenu par moi, possédé (12 décembre) : les cartes d'hôte de mon héros dans la main de Melchisédech, et le bouton grisé des Yeux du Hibou
                    // les trois yeux de Melchisédech (13 décembre) : au final, ceux qui restent sont des cartes en main dès le 1er tour
                    if (cb.final && !_finalEyesSeen && v.flow.eyesOn)
                    {
                        _finalEyesSeen = true;
                        Debug.Log("[SOLO] combat final : yeux de Melchisedec restants " + v.flow.eyes.Count(e => !e.lost) + " sur " + v.flow.eyes.Count + " (" + string.Join(", ", v.flow.eyes.Select(e => e.id + (e.lost ? " perdu" : ""))) + ")" + (cb.iAmBoss ? " ; je tiens Melchisedec" : ""));
                    }
                    if (cb.final && cb.iAmBoss)
                    {
                        foreach (var hc in cb.bossHand.ToList())
                            if ((hc.id ?? "").StartsWith("hote_") && _hostCards.Add(hc.id)) { Debug.Log("[SOLO] combat final : carte d'hôte en main « " + hc.name + " » (" + hc.id + ")"); if (_hostCards.Count <= 2) yield return HoverShot(cb.bossHand.IndexOf(hc), "carte_" + hc.id); }
                            else if ((hc.id ?? "").StartsWith("oeil_") && _hostCards.Add(hc.id)) { Debug.Log("[SOLO] combat final : œil en main « " + hc.name + " » (" + hc.id + ")"); if (!_hostCards.Any(x => x != hc.id && x.StartsWith("oeil_"))) yield return HoverShot(cb.bossHand.IndexOf(hc), "carte_" + hc.id); }
                        // les Yeux du Hibou : le robot les pose en dernier (coût 0) et parle aussitôt ; l'essai les pose d'abord, pour voir l'écran quand ils sont posés (plus aucune carte face cachée depuis le 18 décembre)
                        var eyes = cb.announcing && !_veilShot ? cb.bossHand.Find(b => b.id == "hote_yeux" && b.playable) : null;
                        if (eyes != null)
                        {
                            _veilShot = true;
                            _c.Submit(PlayerIntent.Flow(v.playerId, Deck.Rules.Flow.IntentKind.BossPlay, eyes.index, -1, 0));
                            yield return new WaitForSecondsRealtime(1.2f);
                            _c.Ui.Combat?.DebugDismissNotice();
                            yield return new WaitForSecondsRealtime(0.3f);
                            var scrV = _c.Ui.Combat;
                            PlayerView vv = _c.Authority.ViewFor(_c.Seat);
                            // le bouton grisé « TOUT FACE CACHÉE » est parti (Loïc, 13 décembre) : sous les Yeux, plus aucun bouton « face cachée »
                            Debug.Log("[SOLO] combat final : les Yeux posés, voile " + (vv.hasFlow && vv.flow != null && vv.flow.combat.bossVeil) + ", aucun bouton « face cachée » : " + (scrV != null && scrV.DebugFaceDownButton == "") + (scrV != null && scrV.DebugFaceDownButton != "" ? " (montré : « " + scrV.DebugFaceDownButton + " »)" : ""));
                            yield return Shot("solo_" + ClassFromArgs() + "_final_yeux.png");
                        }
                    }
                    foreach (var f in cb.foes)
                    {
                        int g = f.marks != null && f.marks.Count > 3 ? f.marks[3] : 0;
                        if (!f.alive && _seizeShot == 0 && _lastGage.TryGetValue(f.id, out int lg) && lg > 0) { _seizeShot = 1; Debug.Log("[SOLO] un ange au Gage " + lg + " est tombé (Saisie ?)"); yield return new WaitForSecondsRealtime(0.1f); yield return Shot("solo_" + ClassFromArgs() + "_saisi.png"); }
                        if (f.alive) _lastGage[f.id] = g; else _lastGage.Remove(f.id);
                    }
                    var rod = cb.hand.Find(h => h.breakIn > 0);
                    if (!_rodageShot && rod != null) { _rodageShot = true; Debug.Log("[SOLO] Rodage en main : " + rod.name + " " + rod.uses + " sur " + rod.breakIn); yield return BadgeShot("rodage"); }
                    // le compteur « n sur 4 » d'un combat à l'autre (une capture par nouvelle valeur), et sa bulle au survol
                    if (rod != null && _rodUses.Add(rod.uses)) { Debug.Log("[SOLO] Rodage : " + rod.name + " " + rod.uses + " sur " + rod.breakIn + " (combat " + (_combatNo + 1) + ")"); yield return BadgeShot("rodage_" + rod.uses + "_sur_" + rod.breakIn); }
                    if (rod != null && _tips.Add("rodage")) yield return HoverShot(cb.hand.IndexOf(rod), "bulle_rodage");
                    // la Gueule : une carte qui gobe, une Bouchée en main, le Ventre qui monte
                    var gob = cb.hand.Find(h => h.id == "crochet" || h.id == "gueule_beante" || h.id == "grosse_bouchee" || h.id == "salive");
                    if (gob != null && _tips.Add("gober")) yield return HoverShot(cb.hand.IndexOf(gob), "bulle_gober");
                    var bite = cb.hand.Find(h => h.id == "bouchee");
                    if (bite != null && _tips.Add("bouchee")) { Debug.Log("[SOLO] une Bouchée en main"); yield return HoverShot(cb.hand.IndexOf(bite), "bulle_bouchee"); }
                    var app = cb.hand.Find(h => h.id == "appetit");
                    if (app != null && _tips.Add("ventre")) yield return HoverShot(cb.hand.IndexOf(app), "bulle_ventre");
                    foreach (var h in cb.heroes) foreach (var s in h.statuses)
                        if (s.id == "ventre" && h.player == v.playerId && s.amount > _belly) { _belly = s.amount; Debug.Log("[SOLO] Ventre " + s.amount); if (s.amount == 2 || s.amount == 4) yield return BadgeShot("ventre_" + s.amount); }
                    if (_combatNo < 4 && _roundShot == 0 && cb.round >= 2) { _roundShot = 1; yield return BadgeShot("combat" + (_combatNo + 1) + "_tour2"); }
                }

                if (v.hasFlow && v.flow != null && v.flow.fez == v.playerId && _fezSeen.Add(v.phase)) { Debug.Log("[SOLO] je porte le Fez (" + v.phase + ")"); yield return new WaitForSecondsRealtime(0.8f); _c.Ui.Combat?.DebugDismissNotice(); yield return Shot("solo_" + ClassFromArgs() + "_fez_" + v.phase.ToLowerInvariant() + ".png"); }
                if (_c.Over) break;
                if (_guideSaved != null) yield return GuideShots();
                bool acted;
                if (paced && v.phase == "Combat" && !v.over)
                {
                    LocalGameController.BotPace = 0.45f;
                    var scr = _c.Ui.Combat;
                    // l'ordre à l'écran : les cartes des robots passent avant le premier coup d'ange de la manche
                    if (scr != null && scr.DebugFirstAngelStart >= 0f)
                    {
                        _strikeChecks++;
                        if (scr.DebugLastAllyStart > scr.DebugFirstAngelStart) { _strikeLate++; Debug.Log("[SOLO] ORDRE : une carte de robot passe après le premier coup d'ange (" + scr.DebugLastAllyStart.ToString("0.00") + " > " + scr.DebugFirstAngelStart.ToString("0.00") + " ; manche de la carte " + scr.DebugLastAllyRound + ", manche du coup " + scr.DebugFirstAngelRound + ", combat " + v.flow?.combat?.encounterId + (v.flow?.combat != null && v.flow.combat.final ? ", final" : "") + ")"); }
                        scr.DebugFirstAngelStart = -1f; scr.DebugLastAllyStart = -1f;
                    }
                    acted = _c.StepMine();
                    bool bots = LocalGameController.DebugPacedSteps != _pacedSeen;
                    _pacedSeen = LocalGameController.DebugPacedSteps;
                    stuck = acted || bots ? 0 : stuck + 1;
                    if (stuck > 1500) { Debug.Log("[SOLO] BLOQUÉ au rythme du jeu : ni moi ni les robots ne jouent " + key + " ; dernier refus d'un robot : " + LocalGameController.DebugBotRefusal); break; }
                    yield return new WaitForSecondsRealtime(acted ? 0.4f : 0.03f);
                    continue;
                }
                if (paced) LocalGameController.BotPace = 0f;
                acted = _c.StepAll();
                stuck = acted ? 0 : stuck + 1;
                if (stuck > 300) { Debug.Log("[SOLO] BLOQUÉ : plus personne ne joue à l'écran " + key); break; }
                yield return new WaitForSecondsRealtime(0.03f);
            }
            // le film de fin part au fondu de sortie : on le laisse se capturer avant l'écran de fin
            for (float w = 0f; FilmPlayer.Enabled && w < 4f && !FilmPlayer.Playing; w += 0.2f) yield return new WaitForSecondsRealtime(0.2f);
            for (float w = 0f; w < 20f && (FilmPlayer.Playing || _filmBusy); w += 0.2f) yield return new WaitForSecondsRealtime(0.2f);
            yield return new WaitForSecondsRealtime(1.5f);
            _c.Ui.Combat?.DebugSkipEndIntro();
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Shot("solo_99_dernier_ecran.png");
            if (_guideSaved != null)
            {
                Debug.Log("[SOLO] guide : " + _guides.Count + " bulles capturées : " + string.Join(", ", _guides));
                SalemGuide.DebugRestoreState(_guideSaved);
            }
            Debug.Log("[SOLO] à l'écran : " + (_mess.Count == 0 ? "rien n'a traîné d'un combat à l'autre" : string.Join(", ", _mess.Select(m => m.Key + " ×" + m.Value))) + " ; au début des combats, " + (_c.Ui.Combat != null ? _c.Ui.Combat.DebugSweptCards + " carte(s) et " + _c.Ui.Combat.DebugSweptHits + " coup(s) du combat d'avant enlevés" : "?"));
            PlayerView end = _c.Authority.ViewFor(_c.Seat);
            if (paced) Debug.Log("[SOLO] au rythme du jeu : " + LocalGameController.DebugPacedSteps + " gestes de robots, " + _strikeChecks + " manches d'anges regardées, " + _strikeLate + " carte(s) de robot après un coup d'ange");
            if (_hostCards.Count > 0 || _veilShot) Debug.Log("[SOLO] combat final tenu : cartes d'hôte vues " + string.Join(", ", _hostCards) + " ; les Yeux posés par l'essai : " + (_veilShot ? "oui" : "non"));
            Debug.Log("[SOLO] arrivé à la fin : " + _c.Over + (end.hasFlow && end.flow != null ? " — " + end.flow.over.title : "") + " ; erreurs : " + _errors +
                      " ; durée " + Mathf.RoundToInt(Time.realtimeSinceStartup - t0) + " s ; écrans : " + string.Join(" > ", _trail));
            Application.Quit(_c.Over && _errors == 0 ? 0 : 1);
        }

        /// <summary>Survole la carte de rang i de la main, attend la bulle, capture, puis relâche.</summary>
        private IEnumerator HoverShot(int index, string what)
        {
            var scr = _c.Ui.Combat;
            if (scr == null || index < 0) yield break;
            scr.DebugDismissNotice();
            scr.DebugHover(index);
            yield return new WaitForSecondsRealtime(0.9f);
            Debug.Log("[SOLO] survol " + what + " : carte " + index + ", survolée " + scr.DebugHovering);
            yield return Shot("solo_" + ClassFromArgs() + "_" + what + ".png");
            scr.DebugHover(-1); scr.SimulatedPointer = null;
        }

        /// <summary>Les mots qui s'écrivent à l'écran (GOBÉ, LA PEAU REPOUSSE, RODÉE) : une capture la première fois que chacun sort.</summary>
        /// <summary>Guette les mots à chaque image, à côté de la boucle (qui attend parfois près d'une seconde, plus que la vie d'un mot).</summary>
        private IEnumerator WatchWords()
        {
            while (true) { Tidy(); yield return WordShots(); yield return FoeShots(); yield return null; }
        }

        private readonly Dictionary<string, int> _mess = new Dictionary<string, int>();
        private bool _messNow;

        /// <summary>À chaque image : rien ne traîne d'un combat à l'autre (CombatScreen.DebugMess). Chaque sorte de défaut s'écrit au journal et se photographie une fois.</summary>
        private void Tidy()
        {
            CombatScreen cs = _c.Ui.Combat;
            string mess = cs != null ? cs.DebugMess() : "";
            bool was = _messNow;
            _messNow = mess != "";
            if (!_messNow || was) return;
            string kind = mess.Split('(')[0].Trim();
            _mess[kind] = _mess.TryGetValue(kind, out int n) ? n + 1 : 1;
            if (n > 0) return;
            _errors++;
            Debug.Log("[SOLO] DÉFAUT : " + mess);
            StartCoroutine(Shot("solo_defaut_" + _mess.Count + ".png"));
        }

        private int _fell;
        private readonly HashSet<string> _foeRows = new HashSet<string>();

        /// <summary>
        /// Retours bêta du 9 décembre : un ange tué avant les autres tombe en cendre (deux images : à l'instant, puis une fois tombé) ;
        /// la première fois qu'une rangée de 3 ou 4 anges paraît (Guetteurs, Reflets…), une image pour voir que leurs phrases ne se touchent pas.
        /// </summary>
        private IEnumerator FoeShots()
        {
            CombatScreen cs = _c.Ui.Combat;
            if (cs == null) yield break;
            if (cs.DebugFellMidFight != _fell)
            {
                _fell = cs.DebugFellMidFight;
                if (_fell <= 2)
                {
                    yield return null; // FinalizeDying passe juste après FellDeadFoes
                    Debug.Log("[SOLO] ange tombé en plein combat (" + _fell + ") : " + cs.DebugAshLog + " ; tombés avant le dernier coup : " + cs.DebugAshBeforeLast);
                    float wait = 0.25f;
                    var m = System.Text.RegularExpressions.Regex.Match(cs.DebugAshLog, @"cendre à \+([0-9]+[.,][0-9])");
                    if (m.Success && float.TryParse(m.Groups[1].Value.Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float f)) wait = f + 0.25f;
                    yield return new WaitForSecondsRealtime(wait); // la planche de cendre est en cours
                    yield return Shot("solo_" + ClassFromArgs() + "_cendre_" + _fell + ".png");
                    yield return new WaitForSecondsRealtime(1.4f);
                    yield return Shot("solo_" + ClassFromArgs() + "_cendre_" + _fell + "_b.png");
                }
            }
            PlayerView v = _c.Authority.ViewFor(_c.Seat);
            if (v == null || v.phase != "Combat" || v.over || v.monsters == null || v.monsters.Count < 3) yield break;
            string row = string.Join("+", v.monsters.Select(m => m.name).OrderBy(n => n));
            if (_foeRows.Count >= 6 || !_foeRows.Add(row)) yield break;
            Debug.Log("[SOLO] rangée d'anges : " + row);
            yield return new WaitForSecondsRealtime(1.5f);
            cs.DebugDismissNotice();
            yield return Shot("solo_" + ClassFromArgs() + "_anges_" + _foeRows.Count + ".png");
        }

        private IEnumerator WordShots()
        {
            if (Juice.DebugWordCount == _wordCount) yield break;
            _wordCount = Juice.DebugWordCount;
            string w = Juice.DebugLastWord ?? "";
            string key = w.StartsWith("GOBÉ") ? "gobe" : w.StartsWith("LA PEAU REPOUSSE") ? "peau_repousse" : w.StartsWith("RODÉE") ? "rodee" : w.StartsWith("SAISI") ? "saisi_mot" : null;
            if (key == null || !_words.Add(key)) yield break;
            Debug.Log("[SOLO] mot à l'écran : « " + w + " »");
            yield return null; // tout de suite : le mot ne vit qu'une seconde, et l'essai peut accélérer le temps
            yield return Shot("solo_" + ClassFromArgs() + "_mot_" + key + ".png");
            yield return new WaitForSecondsRealtime(0.45f);
            yield return Shot("solo_" + ClassFromArgs() + "_mot_" + key + "_b.png");
        }

        /// <summary>Le guide de Salem : la bulle de l'écran, capturée une fois, avec sa place ; puis « COMPRIS » pour laisser venir la suivante.</summary>
        private IEnumerator GuideShots()
        {
            CombatScreen cs = _c.Ui.Combat;
            for (int round = 0; round < 6 && cs != null && SalemGuide.Enabled; round++)
            {
                if (!cs.DebugGuidePending && cs.DebugGuideKey.Length == 0) yield break;
                for (float w = 0f; cs.DebugGuideKey.Length == 0 && w < 1.5f; w += 0.1f) yield return new WaitForSecondsRealtime(0.1f);
                string key = cs.DebugGuideKey;
                if (key.Length == 0 || key.StartsWith("__")) yield break;
                if (!_guides.Add(key)) { cs.DebugGuidePress(false); yield return new WaitForSecondsRealtime(0.6f); continue; }
                yield return new WaitForSecondsRealtime(0.5f);
                RectTransform b = cs.DebugGuideBubble;
                if (b != null) Debug.Log("[SOLO] bulle de Salem « " + key + " » : x " + Mathf.RoundToInt(b.anchoredPosition.x) + " à " + Mathf.RoundToInt(b.anchoredPosition.x + b.sizeDelta.x)
                                        + ", y " + Mathf.RoundToInt(-b.anchoredPosition.y) + " à " + Mathf.RoundToInt(-b.anchoredPosition.y + b.sizeDelta.y) + " (écran " + _c.Authority.ViewFor(_c.Seat).phase + ")");
                yield return Shot("guide_" + key + ".png");
                if (!_guideOffTried && key == "combat_fin")
                {
                    // « NE PLUS M'AIDER » : la bulle part tout de suite, Salem dit au revoir, puis plus rien ; on le rallume ensuite pour la suite des captures
                    _guideOffTried = true;
                    bool pressed = cs.DebugGuidePress(true);
                    yield return null;
                    Debug.Log("[SOLO] guide : NE PLUS M'AIDER " + (pressed ? "cliqué" : "INTROUVABLE") + " ; réglage " + (SalemGuide.Wanted ? "OUI (ÉCHEC)" : "NON") + " ; à l'écran : « " + cs.DebugGuideKey + " »");
                    yield return new WaitForSecondsRealtime(0.3f);
                    yield return Shot("guide_ne_plus_m_aider.png");
                    yield return new WaitForSecondsRealtime(5.5f);
                    Debug.Log("[SOLO] guide : 5,5 s après NON, à l'écran : « " + cs.DebugGuideKey + " » (attendu : rien)");
                    SalemGuide.Wanted = true;
                    yield break;
                }
                cs.DebugGuidePress(false);
                yield return new WaitForSecondsRealtime(0.7f);
                // le hall de l'hôtel : on passe au comptoir pour la bulle du bazar, puis on revient au hall
                if (key == "hotel") { cs.DebugHotel(1); yield return new WaitForSecondsRealtime(1.2f); }
                if (key == "bazar") { cs.DebugHotel(0); yield return new WaitForSecondsRealtime(0.6f); }
            }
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
