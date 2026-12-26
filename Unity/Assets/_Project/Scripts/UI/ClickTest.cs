using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Deck.Authority;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Deck.UI
{
    /// <summary>
    /// Essai de vrais clics : « -deck-click-test dossier ». La souris et le clavier sont simulés au niveau du système d'entrée
    /// (états de la souris envoyés à l'Input System) : l'EventSystem et l'écran les reçoivent comme ceux d'un joueur.
    /// On trace sur la carte, on efface, on vote une étape ; au combat on survole une carte ; à l'hôtel on ouvre le comptoir,
    /// on achète, Échap, on améliore une carte, on repart. Le journal note OK ou ÉCHEC pour chaque geste, puis le jeu se ferme.
    /// </summary>
    public sealed partial class ClickTest : MonoBehaviour
    {
        private LocalGameController _c;
        private string _dir;
        private int _fails, _oks;
        private Mouse _mouse;
        private Keyboard _kb;

        public static string DirFromArgs()
        {
            string[] a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-deck-click-test") return a[i + 1];
            return null;
        }

        public void Run(LocalGameController c, string dir)
        {
            _c = c;
            _dir = dir;
            // « -deck-entree » : les anges se retournent comme des cartes de tarot au début des combats, même pendant l'essai
            // (coupé d'habitude pour garder les captures ; CombatScreen.EntranceForce)
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-deck-entree") >= 0) { CombatScreen.EntranceForce = true; Debug.Log("[CLIC] -deck-entree : anges qui se retournent allumés"); }
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-deck-tour") >= 0) { CombatScreen.TurnBannerForce = true; Debug.Log("[CLIC] -deck-tour : bandeau « Tour n » allumé"); }
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-deck-ouverture") >= 0) { CombatScreen.InkOpenForce = true; Debug.Log("[CLIC] -deck-ouverture : tache d'encre à l'ouverture des combats allumée"); }
            // Depuis le 19 décembre les anges frappent deux fois plus fort et les robots tombent bien plus tôt. Les lots vérifient des écrans
            // et ont besoin de parties qui vont loin : le test garde les coups d'avant (« -deck-coups-vrais » pour les coups du vrai jeu).
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-deck-coups-vrais") < 0)
            {
                ArcanaAuthority.SoftBlows = true;
                // de même les étages d'avant (75 % de combats, 15 % de mystères), la Longue-Vue un mystère sur 4 et le Péage un combat sur 3 :
                // les lots écrits sur des graines précises retrouvent leurs cartes. Le lot RV vérifie les vrais réglages de son côté.
                ArcanaAuthority.OldFloors = true;
                Deck.Rules.Flow.ArcanaGame.LongueVueOdds = 4; Deck.Rules.Flow.ArcanaGame.TollOdds = 3; Deck.Rules.Flow.ArcanaGame.TollPerFloor = 0;
                Deck.Rules.Flow.ArcanaGame.ComplotPercent = 0; Deck.Rules.Flow.ArcanaGame.PrisonOdds = 0;   // la prison : seulement au lot PRI
                Deck.Rules.Flow.ArcanaGame.CatsOdds = 0;   // la Boîte de Schrödinger : seulement au lot CHATS (et toutes les cartes gardent leur image)
                if (c.Authority != null && c.Authority.Game != null) c.Authority.Game.Cat.Balance.FoeDamagePercent = 100; // la partie déjà ouverte par la scène
            }
            Debug.Log("[CLIC] coups des anges : " + (ArcanaAuthority.SoftBlows ? "ceux d'avant le 19 décembre (100 %)" : "ceux du vrai jeu"));
            int? want = LocalGameController.SeedFromArgs();
            if (want.HasValue && want.Value != c.seed) c.NewGame(want.Value); // la scène peut garder une graine fixe : -deck-seed passe avant
            Directory.CreateDirectory(_dir);
            StartCoroutine(Loop());
            StartCoroutine(WatchHits());
        }

        private void Check(bool ok, string what)
        {
            if (ok) _oks++; else _fails++;
            Debug.Log("[CLIC] " + (ok ? "OK     " : "ÉCHEC  ") + what);
        }

        private CombatScreen Screen => _c.Ui.Combat;
        private int Seat => _c.Seat;
        private PlayerView View(int seat) => _c.Authority.ViewFor(seat);

        // ------------------------------------------------------------------ souris et clavier simulés

        private Vector2 _pos;
        private MouseButton? _held;

        private bool _grownShot;
        private bool _aimedShot, _manyShot;   // la capture « carte grossie » est faite (une fois par essai)

        private void SendMouse(Vector2 stage, bool left, bool right)
        {
            if (!_mouse.enabled) InputSystem.EnableDevice(_mouse); // coupée en arrière-plan : on la rallume (essai seulement)
            _pos = Screen.DebugStageToScreen(stage);
            var st = new MouseState { position = _pos };
            if (left) st = st.WithButton(MouseButton.Left, true);
            if (right) st = st.WithButton(MouseButton.Right, true);
            InputSystem.QueueStateEvent(_mouse, st);
        }

        /// <summary>Diagnostic : les objets d'interface sous un point de la scène, du plus haut au plus bas.</summary>
        private string HitsAt(Vector2 stage)
        {
            var es = UnityEngine.EventSystems.EventSystem.current;
            if (es == null) return "pas d'EventSystem";
            var data = new UnityEngine.EventSystems.PointerEventData(es) { position = Screen.DebugStageToScreen(stage) };
            var hits = new List<UnityEngine.EventSystems.RaycastResult>();
            es.RaycastAll(data, hits);
            return string.Join(" > ", hits.Take(4).Select(h => (h.gameObject.transform.parent != null ? h.gameObject.transform.parent.name + "/" : "") + h.gameObject.name)) + " ; souris " + (Mouse.current == _mouse ? "virtuelle" : "réelle");
        }

        /// <summary>Le plus haut des objets que HitsAt a trouvés (sans le nom de son parent).</summary>
        private static string FirstHit(string hits)
        {
            int end = hits.IndexOf(" > ");
            if (end < 0) end = hits.IndexOf(" ; ");
            string top = end < 0 ? hits : hits.Substring(0, end);
            int slash = top.LastIndexOf('/');
            return slash < 0 ? top : top.Substring(slash + 1);
        }

        private IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }

        private IEnumerator Move(Vector2 stage) { SendMouse(stage, false, false); yield return Frames(3); }

        private IEnumerator Click(Vector2 stage, bool right = false)
        {
            SendMouse(stage, false, false); yield return Frames(3);
            SendMouse(stage, !right, right); yield return Frames(3);
            SendMouse(stage, false, false); yield return Frames(4);
        }

        private IEnumerator Drag(List<Vector2> path)
        {
            SendMouse(path[0], false, false); yield return Frames(3);
            SendMouse(path[0], true, false); yield return Frames(3);
            for (int i = 1; i < path.Count; i++) { SendMouse(path[i], true, false); yield return Frames(1); }
            SendMouse(path[path.Count - 1], false, false); yield return Frames(4);
        }

        private IEnumerator Key(Key k)
        {
            InputSystem.QueueStateEvent(_kb, new KeyboardState(k)); yield return Frames(3);
            InputSystem.QueueStateEvent(_kb, new KeyboardState()); yield return Frames(3);
        }

        /// <summary>Si je suis devenu le possédé en cours de partie (le Jugement), « j'accepte » : son écran couvre sinon tout le reste.</summary>
        /// <summary>Le nom sans son article (« Le Rat » → « Rat ») : les phrases contractent « à Le » en « au ».</summary>
        private static string Tail(string name) => name != null && name.StartsWith("Le ") ? name.Substring(3) : name;

        private void AcceptRole(int seat) { var v = View(seat); if (v != null && v.isTraitor) _c.Ui.MarkRevealSeen(seat); }

        private void Settle()
        {
            _c.Ui.SkipCinematic();
            if (_c.Ui.Entracte != null) _c.Ui.Entracte.Skip();
            Screen?.DebugDismissNotice();
        }

        // ------------------------------------------------------------------ le parcours

        private IEnumerator Loop()
        {
            yield return new WaitForSecondsRealtime(2f);
            // Le test tourne souvent sans le focus (autre fenêtre devant, deux jeux ouverts). Le vrai clavier est alors coupé en arrière-plan,
            // et les touches que le test lui envoie n'arrivent jamais au jeu (« Échap au comptoir » échouait une fois sur deux, puis 4 échecs
            // derrière). Un vrai joueur, lui, a le focus. Le test a donc son propre clavier, que rien ne coupe.
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            // La souris aussi (21 décembre) : le test pilotait la vraie, et un clic simulé se perdait quand Loïc bougeait la sienne ou changeait de
            // fenêtre (stands de la fête qui ne se lançaient pas, jamais les mêmes). La vraie est coupée dans ce jeu-ci, le temps de l'essai.
            foreach (Mouse real in InputSystem.devices.OfType<Mouse>().ToArray()) InputSystem.DisableDevice(real);
            _mouse = InputSystem.AddDevice<Mouse>("Souris du test au clic");
            _mouse.MakeCurrent();
            _kb = InputSystem.AddDevice<Keyboard>("Clavier du test au clic");
            // Les lots écrits avant les trois yeux de Melchisédech (13 décembre) gardent l'ancien possédé (Conseil, Dîme, objectifs, Voix) ;
            // seul le lot YX joue les yeux, comme le vrai jeu.
            ArcanaAuthority.EyesMode = false;
            // Les Pages du Livre (20 décembre) : l'essai ne lit ni n'écrit le fichier pages.txt du joueur, et joue le jeu de base (aucune page
            // ouverte) sauf dans le lot PG ; le profil d'essai a déjà ses 12 pages, pour qu'aucune fin de partie gagnée n'ajoute l'écran de la
            // page devant la feuille de fin des autres lots ; de même ses deux héros cachés, dont les morceaux de carte ont leur écran (lot N)
            Profile.DebugSetPages(12); ArcanaAuthority.PagesOverride = 0;
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-deck-rien-debloque") < 0) Profile.DebugSet("poisson", "chien");
            foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
            Settle();
            int me = Seat;
            int other = _c.Authority.Players.First(p => p != me);
            Debug.Log("[CLIC] siège " + me + " (" + View(me).flow.classId + ")");
            // « -deck-click-lots S,T,U » : seulement ces lots (pour reprendre vite un lot corrigé) ; le test complet reste la référence
            string[] args = System.Environment.GetCommandLineArgs();
            int li = System.Array.IndexOf(args, "-deck-click-lots");
            if (li >= 0 && li < args.Length - 1)
            {
                var lots = new HashSet<string>(args[li + 1].ToUpperInvariant().Split(','));
                if (lots.Contains("O")) yield return LotO(me);
                if (lots.Contains("C")) yield return LotConseil(me);
                if (lots.Contains("S")) yield return LotAllies(me);
                if (lots.Contains("T")) yield return LotLisible(me);
                if (lots.Contains("U")) yield return LotBagage(me);
                if (lots.Contains("V")) { _parkPointer = true; yield return LotGrandeCarte(me); _parkPointer = false; }
                if (lots.Contains("H")) yield return LotHeros(me);
                if (lots.Contains("F")) yield return LotForge(me);
                if (lots.Contains("E")) yield return LotEnlevement(me);
                if (lots.Contains("B")) yield return LotBackrooms(me);
                if (lots.Contains("J")) yield return LotManchot(me);
                if (lots.Contains("FO")) yield return LotFoire(me);
                if (lots.Contains("DI")) yield return LotDiable(me);
                if (lots.Contains("MJ")) yield return LotMiniJeux(me);
                if (lots.Contains("L")) yield return LotLieux(me);
                if (lots.Contains("R")) yield return LotComplots(me);
                if (lots.Contains("D")) yield return LotPorte(me);
                if (lots.Contains("K")) yield return LotRat(me);
                if (lots.Contains("Q")) yield return LotFamiliers(me);
                if (lots.Contains("X")) yield return LotChrist(me);
                if (lots.Contains("Y")) { _parkPointer = true; yield return LotLieuxCarte(me); _parkPointer = false; }
                if (lots.Contains("PRI")) { _parkPointer = true; yield return LotPrison(me); _parkPointer = false; }
                if (lots.Contains("CHATS")) yield return LotChats(me);   // la souris y est montrée : les yeux la suivent
                if (lots.Contains("W")) yield return LotVictoire(me);
                if (lots.Contains("P")) yield return LotPaquets(me);
                if (lots.Contains("M")) { _parkPointer = true; yield return LotMenace(me); _parkPointer = false; }
                if (lots.Contains("N")) { _parkPointer = true; yield return LotNouveaux(me); _parkPointer = false; }
                if (lots.Contains("Z")) { _parkPointer = true; yield return LotSalemDecor(me); _parkPointer = false; }
                if (lots.Contains("A")) { _parkPointer = true; yield return LotDelivrance(me); _parkPointer = false; }
                if (lots.Contains("G")) { _parkPointer = true; yield return LotDefaite(me); _parkPointer = false; }
                if (lots.Contains("ENL")) { _parkPointer = true; yield return LotApercuEnlevement(me); _parkPointer = false; }
                if (lots.Contains("I")) yield return LotIntentions(me);
                if (lots.Contains("TR")) yield return LotTrophee(me);
                if (lots.Contains("AN")) yield return LotCoupsDesAnges(me);
                if (lots.Contains("BEAU")) yield return LotBeau(me);
                if (lots.Contains("DEBUT")) yield return LotDebut(me);
                if (lots.Contains("CU")) yield return LotCurseur(me);
                if (lots.Contains("FD")) yield return LotFonds(me);
                if (lots.Contains("VX")) { _parkPointer = true; yield return LotVoix(me); _parkPointer = false; }
                if (lots.Contains("CH")) yield return LotCoupsChienPoisson(me);
                if (lots.Contains("CUIR")) yield return LotCuirasse(me);
                if (lots.Contains("FI")) { _parkPointer = true; yield return LotFioles(me); _parkPointer = false; }
                if (lots.Contains("YX")) yield return LotYeux(me);
                if (lots.Contains("CF")) yield return LotChef(me);
                if (lots.Contains("TC")) yield return LotTranche(me);
                if (lots.Contains("PO")) yield return LotPolir(me);
                if (lots.Contains("PG")) yield return LotPages(me);
                if (lots.Contains("R9")) yield return LotRetours9(me);
                if (lots.Contains("RV")) yield return LotRevue(me);
                if (lots.Contains("FR")) yield return LotFiolesRevele(me);
                if (lots.Contains("MP")) yield return LotMotsPeints();
                SoundReport();
                Debug.Log("[CLIC] vie du haut : " + Screen.DebugTopResync + " rattrapage(s) de la barre, " + Screen.DebugOthersResync + " de la colonne des autres (lignes « [VIE] » du journal)");
                Debug.Log("[CLIC] fin (lots " + args[li + 1] + ") : " + _oks + " OK, " + _fails + " échecs");
                yield return new WaitForSecondsRealtime(0.5f);
                Application.Quit(_fails == 0 ? 0 : 1);
                yield break;
            }
            var missing = Deck.Rules.Flow.FlowContent.StrikeNames.Where(n => { var t = Resources.Load<Texture2D>("Strikes/coup_" + n); return t == null || t.width < 2000; }).ToList();
            Check(missing.Count == 0, "les " + Deck.Rules.Flow.FlowContent.StrikeNames.Length + " planches de coups se chargent" + (missing.Count > 0 ? " (manquent : " + string.Join(", ", missing) + ")" : ""));
            var bossIds = Deck.Rules.Arcana.ArcanaContent.Build().BossDeck.Distinct().ToList();
            var bossMissing = bossIds.Where(id => Resources.Load<Texture2D>("CardArt/" + id) == null).ToList();
            Check(bossMissing.Count == 0, "les " + bossIds.Count + " cartes de Melchisedec ont leur image" + (bossMissing.Count > 0 ? " (manquent : " + string.Join(", ", bossMissing) + ")" : ""));
            var fioleIds = Deck.Rules.Arcana.ArcanaContent.Build().Fioles.Keys.ToList();
            var fioleMissing = fioleIds.Where(id => Resources.Load<Texture2D>("Fioles/" + id) == null).ToList();
            Check(fioleMissing.Count == 0, "les " + fioleIds.Count + " fioles ont leur image" + (fioleMissing.Count > 0 ? " (manquent : " + string.Join(", ", fioleMissing) + ")" : ""));
            var hitMissing = Deck.Rules.Flow.FlowContent.HitNames.Where(n => { var t = CombatScreen.HitSheet(n); return t == null || t.width < 2000; }).ToList();
            Check(hitMissing.Count == 0, "les " + Deck.Rules.Flow.FlowContent.HitNames.Length + " planches de coups des héros se chargent" + (hitMissing.Count > 0 ? " (manquent : " + string.Join(", ", hitMissing) + ")" : ""));
            var deathMissing = Deck.Rules.Flow.FlowContent.DeathNames.Where(n => { var t = CombatScreen.DeathSheet(n); return t == null || t.width < 2000; }).ToList();
            Check(deathMissing.Count == 0, "les " + Deck.Rules.Flow.FlowContent.DeathNames.Length + " planches de mort se chargent" + (deathMissing.Count > 0 ? " (manquent : " + string.Join(", ", deathMissing) + ")" : ""));

            // 1. La carte : tracer, voir le trait chez les autres, effacer, voter.
            _c.AdvanceUntil(me, v => v.phase == "PathChoice" && v.pathPending);
            _c.StepOthers(me);
            yield return new WaitForSecondsRealtime(1.2f);
            Settle();
            yield return new WaitForSecondsRealtime(0.5f);
            int robots = View(other).flow.map.strokes.Count(s => s.player != me);
            Check(robots >= 1, "les robots ont tracé leur plan avant de voter (" + robots + " traits)");
            var path = new List<Vector2>();
            for (int i = 0; i <= 30; i++) { float t = i / 30f; path.Add(new Vector2(560f + 420f * t, 960f - 330f * t + 60f * Mathf.Sin(t * 6f))); }
            yield return Move(path[0]);
            yield return new WaitForSecondsRealtime(0.3f);
            Check(Screen.DebugPencil, "le crayon de ma classe remplace la souris sur la feuille");
            yield return Drag(path);
            yield return new WaitForSecondsRealtime(0.4f);
            var mine = View(other).flow.map.strokes.Where(s => s.player == me).ToList();
            Check(mine.Count == 1 && mine[0].pts.Count >= 6, "mon trait est arrivé chez l'hôte et dans la vue d'un autre siège (" + (mine.Count > 0 ? mine[0].pts.Count / 2 : 0) + " points)");
            yield return new WaitForSecondsRealtime(0.8f);
            Check(View(me).flow.map.strokes.Any(s => s.player == me), "le trait reste après le relâchement");
            yield return Move(new Vector2(1100f, 140f));
            yield return Shot("../interface-v2/unity_carte_traces.png");
            MusicHeard("la carte de l'étage");
            robots = View(other).flow.map.strokes.Count(s => s.player != me);   // un robot peut tracer entre-temps : on recompte juste avant d'effacer
            yield return Click(new Vector2(1300f, 900f), true);
            yield return new WaitForSecondsRealtime(0.3f);
            Check(!View(other).flow.map.strokes.Any(s => s.player == me), "clic droit : mes traits sont effacés");
            Check(View(other).flow.map.strokes.Count(s => s.player != me) >= robots, "clic droit : les traits des autres restent");
            Deck.Rules.Flow.NodeV target = View(me).flow.map.nodes.FirstOrDefault(n => n.state == 3);
            if (target != null)
            {
                yield return Click(new Vector2(target.x, target.y));
                yield return new WaitForSecondsRealtime(0.3f);
                Check(View(me).flow.map.myVote >= 0 || View(me).phase != "PathChoice", "un clic sur une étape vote toujours");
            }
            else Check(false, "pas d'étape choisissable");

            // 2. Le combat : survoler une carte de la main.
            Screen.SimulatedPointer = null;
            if (_c.AdvanceUntil(me, v => v.phase == "Combat" && !v.over && v.hand.Count > 0 && !v.endedTurn))
            {
                yield return new WaitForSecondsRealtime(2.5f);
                Settle();
                Screen.DebugClear();
                yield return new WaitForSecondsRealtime(0.5f);
                yield return Shot("../illustrations-cartes/unity_main.png");
                MusicHeard("un combat");
                // la main au repos : 6 images à 0,5 s d'écart, pour voir que les cartes bougent peu et sans trembler
                yield return Move(new Vector2(960f, 300f));
                for (int k = 0; k < 6; k++) { yield return Shot("../cartes-calmes/main_" + k + ".png"); yield return new WaitForSecondsRealtime(0.5f); }
                yield return HandSizes(me);
                Vector2 hp = Screen.DebugHandPos(Mathf.Min(2, Screen.DebugHandCount - 1));
                yield return Move(hp + new Vector2(0f, 40f));
                yield return new WaitForSecondsRealtime(0.4f);
                Check(Screen.DebugHovering, "survol d'une carte de la main");
                yield return Shot("../interface-v2/unity_clic_survol.png");
                yield return Shot("../coups/unity_bulles.png");
                yield return Move(new Vector2(1100f, 400f));

                // 2 bis. Une attaque : la carte du héros joue son action sur place, sans gros plan.
                yield return new WaitForSecondsRealtime(0.4f);
                Screen.DebugMaxUnitScale = 1f;
                var atk = View(me).hand.FirstOrDefault(c => c.playable && c.targetKind == 1 && c.validTargets.Count > 0);
                if (atk != null)
                {
                    _c.Submit(PlayerIntent.Of(me, IntentKind.PlayCard, atk.instanceId, atk.validTargets[0]));
                    float t0 = Time.realtimeSinceStartup;
                    while (!Screen.DebugAtHit && Time.realtimeSinceStartup - t0 < 4f) yield return null;
                    Check(Screen.DebugAtHit, "une attaque joue l'action de la carte (coup à l'image du coup)");
                    yield return Shot("../interface-v2/unity_combat_action.png");
                    yield return new WaitForSecondsRealtime(1.5f);
                }
                else Debug.Log("[CLIC] (pas de carte d'attaque jouable)");

                // 2 ter. Un héros touché : il recule et tremble sans grossir.
                bool hitSeen = false;
                for (int round = 0; round < 80 && !hitSeen; round++)
                {
                    if (View(me).phase != "Combat" || View(me).over) break;
                    _c.StepSeat(me); // une action à la fois (le robot de mon siège finit par passer son tour)
                    _c.StepOthers(me);
                    float t1 = Time.realtimeSinceStartup;
                    while (!Screen.DebugHeroRecoil && Time.realtimeSinceStartup - t1 < 0.9f) yield return null;
                    if (round % 5 == 0) Debug.Log("[CLIC] (tour " + round + " : " + View(me).phase + ", fin de tour " + View(me).endedTurn + ", PV " + string.Join("/", View(me).heroes.Select(u => u.hp)) + ")");
                    if (Screen.DebugHeroRecoil) { hitSeen = true; yield return Shot("../coups/unity_coup_impact.png"); yield return new WaitForSecondsRealtime(0.22f); yield return Shot("../coups/unity_heros_touche.png"); yield return Shot("../interface-v2/unity_combat_touche.png"); }
                }
                Check(hitSeen, "un héros touché recule et tremble");
                { float tp = Time.realtimeSinceStartup; while (!Screen.DebugPunchSeen && Time.realtimeSinceStartup - tp < 2.5f) yield return null; }
                Check(Screen.DebugPunchSeen, "le nombre d'un coup d'ange jaillit à × 1,5");
                // 2 quater bis. Les piles : un clic sur la pioche ouvre sa grille, un clic à côté la referme ; puis la défausse.
                if (View(me).phase == "Combat" && !View(me).over)
                {
                    yield return new WaitForSecondsRealtime(1.2f);
                    Debug.Log("[CLIC] pioche : " + (View(me).hasFlow && View(me).flow.combat != null ? View(me).flow.combat.drawPile.Count : -1) + " cartes");
                    yield return Click(new Vector2(62f, 1008f));
                    yield return new WaitForSecondsRealtime(0.4f);
                    Check(Screen.DebugPopupOpen && Screen.DebugPopupTitle.StartsWith("Ta pioche"), "un clic sur la pioche ouvre la grille (" + Screen.DebugPopupTitle + ")");
                    Check(Juice.ChainsHidden, "la grille de la pioche cache le compteur « ×N / dégâts » de la toile du dessus");
                    var cb = View(me).flow.combat;
                    bool pileShot = cb.drawPile.Count >= cb.discardPile.Count;
                    if (pileShot) yield return Shot("../interface-v2/unity_pioche.png");
                    yield return Click(new Vector2(30f, 300f));
                    yield return new WaitForSecondsRealtime(0.3f);
                    Check(!Screen.DebugPopupOpen, "un clic à côté referme la grille");
                    yield return Click(new Vector2(1852f, 1008f));
                    yield return new WaitForSecondsRealtime(0.4f);
                    Check(Screen.DebugPopupOpen && Screen.DebugPopupTitle.StartsWith("Ta défausse"), "un clic sur la défausse ouvre la grille (" + Screen.DebugPopupTitle + ")");
                    if (!pileShot) yield return Shot("../interface-v2/unity_pioche.png"); // la grille la plus garnie
                    yield return Click(new Vector2(30f, 300f));
                    yield return new WaitForSecondsRealtime(0.3f);
                    // Le deck (D) rangé par coût (confort du 21 décembre) : icône du deck, intercalaire COÛT, puis retour au rangement d'avant.
                    int sortWas = Screen.DebugDeckSortMode; bool sortKey = PlayerPrefs.HasKey("tri_deck"); // revue PC 39 : les réglages de Loïc sont partagés
                    yield return Click(new Vector2(1856f, 30f));
                    yield return new WaitForSecondsRealtime(0.4f);
                    Check(Screen.DebugPopupOpen && Screen.DebugPopupTitle.StartsWith("Ton deck"), "un clic sur l'icône du deck ouvre sa grille (" + Screen.DebugPopupTitle + ")");
                    yield return Click(new Vector2(1673f, 186f));
                    yield return new WaitForSecondsRealtime(0.4f);
                    var costs = CombatScreen.DebugDeckShownCosts;
                    bool rising = true; for (int q = 1; q < costs.Count; q++) if (costs[q] < costs[q - 1]) rising = false;
                    Check(Screen.DebugDeckSortMode == 1 && Screen.DebugPopupTitle.StartsWith("Ton deck") && rising, "l'intercalaire COÛT range le deck par coût (" + string.Join(",", costs) + ")");
                    Check(Screen.DebugStacks > 0 && Screen.DebugStacks <= costs.Count, "les cartes pareilles du deck se mettent en paquet (" + costs.Count + " cartes, " + Screen.DebugStacks + " paquets)");
                    yield return Shot("../tri/unity_deck_par_cout.png");
                    if (sortWas != 1) { yield return Click(new Vector2(sortWas == 0 ? 1564f : 1764f, 186f)); yield return new WaitForSecondsRealtime(0.3f); }
                    Check(Screen.DebugDeckSortMode == sortWas, "le rangement d'avant revient (" + Screen.DebugDeckSortMode + ")");
                    if (!sortKey) { PlayerPrefs.DeleteKey("tri_deck"); PlayerPrefs.Save(); }
                    yield return Click(new Vector2(30f, 300f));
                    yield return new WaitForSecondsRealtime(0.3f);
                }
                // Captures des coups que la graine ne donne pas forcément (feu, épée) et d'une fin en plumes.
                if (View(me).phase == "Combat" && !View(me).over)
                {
                    _forcing = true;
                    foreach (string n in new[] { "feu", "epee" }) if (!_hitsShot.Contains(n)) { Screen.DebugPlayHit(n, n == "feu" ? 9 : 16); yield return new WaitForSecondsRealtime(1.3f); }
                    if (!_deathsShot.Contains("cendre")) { Screen.DebugPlayDeath("cendre"); yield return new WaitForSecondsRealtime(2.3f); }
                    _forcing = false;
                    // La chute d'un héros (demande de Loïc du 9 décembre) : ma carte et celle d'un allié se couchent, des croix sur les yeux, puis se relèvent.
                    float fallAt = Screen.DebugPlayFall(true, 2.6f);
                    Screen.DebugPlayFall(false, 2.6f);
                    if (fallAt >= 0f)
                    {
                        yield return new WaitForSecondsRealtime(0.3f);
                        yield return Shot("../coups/unity_heros_tombe_1.png"); // en train de basculer
                        while (Screen.DebugNow < fallAt + 1.1f) yield return null;
                        Check(Screen.DebugFallenNow >= 1 && Screen.DebugFallCrosses >= 1, "un héros à terre : sa carte est couchée, des croix sur les yeux (" + Screen.DebugFallenNow + " couchés, " + Screen.DebugFallCrosses + " croix)");
                        yield return Shot("../coups/unity_heros_tombe.png");
                        while (Screen.DebugNow < fallAt + 3.4f) yield return null;
                        Check(Screen.DebugFallenNow == 0 && Screen.DebugFallCrosses == 0, "relevé, le héros se redresse et les croix s'en vont");
                    }
                }
                // 2 quinquies. Espace pendant les coups des anges les accélère (un clic sur la table aussi ; plus un clic sur ma main ou un bouton).
                bool fastSeen = false;
                for (int round = 0; round < 60 && !fastSeen; round++)
                {
                    if (View(me).phase != "Combat" || View(me).over) break;
                    _c.StepSeat(me);
                    _c.StepOthers(me);
                    float t2 = Time.realtimeSinceStartup;
                    while (!Screen.DebugStrikesPlaying && Time.realtimeSinceStartup - t2 < 0.9f) yield return null;
                    if (!Screen.DebugStrikesPlaying) continue;
                    float ts = Screen.DebugTimeShift;
                    yield return Key(UnityEngine.InputSystem.Key.Space);
                    yield return new WaitForSecondsRealtime(0.3f);
                    fastSeen = true;
                    Check(Screen.DebugStrikeFastSeen && Screen.DebugTimeShift - ts > 0.2f, "Espace pendant les coups des anges les accélère (+" + (Screen.DebugTimeShift - ts).ToString("0.00") + " s)");
                }
                if (!fastSeen) Debug.Log("[CLIC] (pas de coup d'ange pour essayer l'accélération)");
                Check(Screen.DebugMaxUnitScale <= 1.081f, "aucune carte de la scène ne dépasse 1,08 (max " + Screen.DebugMaxUnitScale.ToString("0.000") + ")");
                // Loïc, 18 décembre (capture en ligne : 66/66 en haut, 60/66 sur la carte) : la vie de la barre du haut suit celle de ma carte
                yield return new WaitForSecondsRealtime(1.5f); Settle();
                PlayerView pvTop = View(me);
                var myTop = pvTop.phase == "Combat" && pvTop.flow?.combat != null ? pvTop.flow.combat.heroes.FirstOrDefault(h => h.id == pvTop.flow.combat.myHero) : null;
                if (myTop != null) Check(Screen.DebugTopHp == Screen.DebugShownHp(myTop.id, myTop.hp), "la vie de la barre du haut est celle de ma carte (" + Screen.DebugTopHp + " en haut, " + Screen.DebugShownHp(myTop.id, myTop.hp) + " sur la carte)");
                // les petites réactions des cartes (polir, 20 décembre : « trop austère ») : cri et sueur sur mon héros, spirale sur un ange,
                // étincelles sur un autre héros ; capture à 0,25 s (CombatScreen.Emanata.cs, coupées d'habitude en essai)
                if (myTop != null)
                {
                    var cbE = pvTop.flow.combat;
                    int foeE = cbE.foes.Where(x => x.alive).Select(x => x.id).DefaultIfEmpty(-1).First();
                    int allyE = cbE.heroes.Where(h => h.id != cbE.myHero).Select(h => h.id).DefaultIfEmpty(-1).First();
                    int em0 = CombatScreen.DebugEmotes;
                    bool cri = Screen.DebugEmote(myTop.id, "cri"), sp = foeE >= 0 && Screen.DebugEmote(foeE, "spirale"), ec = allyE >= 0 && Screen.DebugEmote(allyE, "eclat");
                    Screen.DebugEmote(myTop.id, "z");
                    yield return new WaitForSecondsRealtime(0.25f);
                    yield return Shot("../polir/unity_reactions.png");
                    Debug.Log("[CLIC] réactions : cri " + cri + ", spirale " + sp + ", étincelles " + ec + ", posées " + (CombatScreen.DebugEmotes - em0));
                    Check(cri, "une carte de héros pousse son cri (emo_cri trouvé)");
                    yield return new WaitForSecondsRealtime(2.5f); // tout est retombé
                    // revue PC 25 : la goutte qui perle (mon héros sous 25 %) et le saut de joie (un ange tombe), capturés aussi
                    int ch0 = CombatScreen.DebugCheers;
                    bool drop = Screen.DebugEmote(myTop.id, "goutte");
                    Screen.DebugCheerNow();
                    yield return new WaitForSecondsRealtime(0.2f);
                    yield return Shot("../polir/unity_reactions_saut.png");
                    Debug.Log("[CLIC] réactions 2 : goutte " + drop + ", sauts de joie " + (CombatScreen.DebugCheers - ch0));
                    Check(drop && CombatScreen.DebugCheers > ch0, "goutte de sueur et saut de joie des héros");
                    yield return new WaitForSecondsRealtime(1.8f);
                }
                // Loïc, 18 décembre : « parfois certaines cartes ne montrent pas le coût » (coût monté écrit en ocre sur la pastille dorée)
                if (Screen.DebugCostInks.Count > 0)
                    Check(Screen.DebugCostInks.Values.All(k => 0.2126f * k.r + 0.7152f * k.g + 0.0722f * k.b < 0.4f), "le coût de chaque carte de ma main s'écrit d'une encre sombre, lisible sur la pastille dorée (" + Screen.DebugCostInks.Count + " cartes)");
            }
            else Check(false, "pas de combat trouvé");

            // 2 quater. Le choix d'une carte en souvenir (illustrations).
            if (_c.AdvanceUntil(me, v => v.phase == "Reward" && v.rewardPending))
            {
                yield return new WaitForSecondsRealtime(0.4f);
                // L'enquête : le procès-verbal du combat, puis le billet de la Taupe qui vole vers son porteur (et s'ouvre si c'est moi).
                if (View(me).hasFlow && View(me).flow.clues)
                {
                    Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                    var reps = View(me).flow.reports;
                    for (float w = 0f; !Screen.DebugPvShown && w < 4f; w += 0.2f) yield return new WaitForSecondsRealtime(0.2f); // le procès-verbal vient après le fondu de la Victoire
                    Check(reps.Count > 0 && Screen.DebugPvShown, "Victoire : le procès-verbal du combat (" + reps.Count + ")");
                    yield return new WaitForSecondsRealtime(2.5f); // les tampons du dernier coup et le fondu de la Victoire sont passés
                    yield return Shot("../indices/unity_proces_verbal.png");
                    yield return new WaitForSecondsRealtime(1.5f);
                    if (reps.Count > 0) Debug.Log("[CLIC] (piste du combat n° " + reps[reps.Count - 1].number + " glissée au siège " + reps[reps.Count - 1].holder + ", moi " + me + ")");
                    yield return Shot("../indices/unity_piste.png");
                }
                else yield return new WaitForSecondsRealtime(0.6f);
                Screen.DebugSkipEndIntro();
                yield return new WaitForSecondsRealtime(2.0f);
                Settle();
                yield return new WaitForSecondsRealtime(0.3f);
                yield return Shot("../illustrations-cartes/unity_recompense.png");
                // Éclats : les cartes reviennent une par une, la plus rare en dernier, et jouent leur éclat.
                var rwd = View(me).flow.reward;
                var offers = rwd.packSize > 1 ? rwd.packs.SelectMany(pk => pk.cards).ToList() : rwd.offers;
                if (rwd.packSize > 1)
                {
                    Check(Screen.DebugPacks == rwd.packs.Count && Screen.DebugPackCards == rwd.packs.Sum(pk => pk.cards.Count), "les paquets de cartes : " + Screen.DebugPacks + " paquets, " + Screen.DebugPackCards + " cartes (« " + Screen.DebugPackLine + " »)");
                    yield return Shot("../paquets/unity_paquets.png");
                    yield return GuideOverlay("paquets", "paquets");
                }
                Debug.Log("[CLIC] raretés des souvenirs : " + string.Join(", ", offers.Select(o => o.name + " " + o.rarity)));
                if (!offers.Any(o => o.rarity == "peucommune" || o.rarity == "rare" || o.rarity == "legendaire" || o.rarity == "mythique")) Screen.DebugEclatRarity = "legendaire";
                int e0 = Screen.DebugEclats;
                Screen.DebugReplayArrival();
                yield return new WaitForSecondsRealtime(0.62f);
                yield return Shot("../interface-v2/unity_butin_rare.png");
                Check(Screen.DebugEclats > e0, "un souvenir rare joue son éclat (" + Screen.DebugLastEclat + ")");
                Screen.DebugEclatRarity = "";
                yield return new WaitForSecondsRealtime(1.6f);
                // Victoire : la ligne « … trouve une fiole » a sa rangée sous le bilan, avec son flacon
                Screen.DebugFioleFound();
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Shot("../interface-v2/unity_victoire_fiole.png");
                // la bande basse de Salem, avec la rangée des fioles trouvées : elle reste sous PRENDRE
                if (rwd.packSize > 1) yield return GuideOverlay("paquets", "paquets_fioles");
                else yield return GuideOverlay("souvenir", "souvenir_fioles");
                // les confettis de victoire (polir, 20 décembre) : lancés ici à la main (coupés d'habitude en essai), capture à 0,8 s
                {
                    int cf0 = Screen.DebugConfetti;
                    Screen.DebugConfettiNow();
                    yield return new WaitForSecondsRealtime(0.8f);
                    yield return Shot("../polir/unity_confettis.png");
                    Debug.Log("[CLIC] confettis : lancés " + (Screen.DebugConfetti - cf0) + ", à l'écran à 0,8 s : " + Screen.DebugConfettiLive);
                    Check(Screen.DebugConfetti > cf0 && Screen.DebugConfettiLive > 0, "confettis de victoire à l'écran");
                    yield return new WaitForSecondsRealtime(3.2f); // ils sont tous tombés avant l'essai du vol (calque vide)
                }
                // la carte prise qui file au deck, et les pièces au compteur (polir, 20 décembre) : capture en plein vol, calque vide après
                {
                    int d0 = Screen.DebugDeckFlights, c0 = Screen.DebugCoinFlights;
                    bool flew = Screen.DebugFlyFirstReward();
                    yield return new WaitForSecondsRealtime(0.3f);
                    yield return Shot("../polir/unity_vol_vers_le_deck.png");
                    yield return new WaitForSecondsRealtime(1.6f);
                    Debug.Log("[CLIC] vol vers le deck : souvenir trouvé " + flew + ", vols de carte " + (Screen.DebugDeckFlights - d0) + ", vols de pièces " + (Screen.DebugCoinFlights - c0) + ", calque après le vol " + Screen.DebugFlyLeft);
                    Check(!flew || (Screen.DebugDeckFlights > d0 && Screen.DebugCoinFlights > c0 && Screen.DebugFlyLeft == 0), "vol vers le deck : carte et pièces parties, calque vide ensuite");
                }
            }
            else Debug.Log("[CLIC] (pas d'écran de souvenirs)");

            // 3. L'hôtel : comptoir, achat, Échap, amélioration, repartir.
            // Le chemin des robots dépend du premier combat joué au clic : la table pouvait tomber avant le premier hôtel
            // (13 déc., « pas d'hôtel trouvé (phase Over) »). Hors combat, les héros encore debout retrouvent leur vie
            // le temps d'y arriver : l'essai regarde les écrans, pas l'équilibre.
            var runH = _c.Authority.Game.Run;
            System.Func<PlayerView, bool> atHotel = v =>
            {
                if (v.phase == "Camp" && v.hasFlow && !v.flow.hotel.ready)
                {
                    // à l'arrivée, mon héros garde une blessure : « Une nuit de plus » doit rester achetable au comptoir (4e passage du 13 déc. :
                    // héros soigné à fond, nuit grisée, et le clic ne l'achetait pas)
                    int mx = runH.MaxHpOf(me);
                    if (runH.Party[me].Hp >= mx) runH.Party[me].Hp = System.Math.Max(1, mx - 25);
                    return true;
                }
                if (v.phase != "Combat") for (int p = 0; p < runH.Party.Count; p++) if (runH.Party[p].Hp > 0) runH.Party[p].Hp = runH.MaxHpOf(p);
                return false;
            };
            if (_c.AdvanceUntil(me, atHotel))
            {
                yield return new WaitForSecondsRealtime(0.8f);
                yield return Shot("../interface-v2/unity_hall_entree.png"); // les cartes des héros entrent en basculant
                yield return new WaitForSecondsRealtime(2.7f);
                Settle();
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Shot("../interface-v2/unity_hall.png");
                MusicHeard("l'hôtel");
                yield return GuideOverlay("hotel", "hotel");
                yield return IdleToyShot("hall de l'hôtel", "../ambiance/unity_hall_jouet.png");
                // les jouets du hall (Loïc, 9 déc. : « la sonnette fait cling et s'anime ») : sonnette, puis une clé du tableau
                int toys0 = Screen.DebugToyClicks;
                yield return Click(new Vector2(1345f, 650f)); // la sonnette posée sur le comptoir, vue en capture à (1345, 655)
                yield return new WaitForSecondsRealtime(0.15f);
                yield return Shot("../interface-v2/unity_hall_sonnette.png");
                Check(Screen.DebugToyClicks > toys0 && Screen.DebugToyLast == "sonnette", "un clic sur la sonnette du comptoir la fait sonner (« " + Screen.DebugToyLast + " »)");
                yield return Click(new Vector2(1318f, 147f));
                yield return new WaitForSecondsRealtime(0.2f);
                Check(Screen.DebugToyLast.StartsWith("cle"), "un clic sur une clé du tableau la fait tinter (« " + Screen.DebugToyLast + " »)");
                yield return Shot("../interface-v2/unity_hall_cle.png");
                yield return new WaitForSecondsRealtime(0.6f);
                yield return Click(new Vector2(1545f, 586f));
                yield return new WaitForSecondsRealtime(0.4f);
                Check(Screen.DebugHotelView == 1, "clic sur le colporteur : le comptoir s'ouvre");
                int gold = View(me).flow.gold;
                var shop = View(me).flow.hotel.shop;
                var cards = shop.Where(s => s.kind == "carte").ToList();
                int pick = cards.FindIndex(s => !s.sold && s.price <= gold);
                if (pick >= 0)
                {
                    yield return Click(new Vector2(330f + 110f + pick * 270f, 408f));
                    yield return new WaitForSecondsRealtime(0.4f);
                    Check(View(me).flow.gold < gold, "achat d'une carte au comptoir (" + gold + " → " + View(me).flow.gold + " pièces)");
                }
                else Debug.Log("[CLIC] (pas assez de pièces pour une carte : " + gold + ")");
                yield return Shot("../interface-v2/unity_clic_comptoir.png");
                yield return GuideOverlay("bazar", "bazar");
                yield return Shot("../fioles/unity_fioles_comptoir.png");
                var fcat = Deck.Rules.Arcana.ArcanaContent.Build().Fioles;
                var flaskItem = View(me).flow.hotel.shop.Where(s => s.kind == "fiole" && !s.sold && !s.louche && s.price <= View(me).flow.gold)
                    .OrderByDescending(s => fcat.TryGetValue(s.id, out var fd) && fd.Aim == Deck.Rules.Arcana.Aim.Enemy).FirstOrDefault(); // une fiole à lancer, si possible
                if (flaskItem != null)
                {
                    int before = View(me).flow.seats.First(s => s.player == me).fioles.Count;
                    _c.Submit(PlayerIntent.Flow(me, Deck.Rules.Flow.IntentKind.Buy, flaskItem.index));
                    yield return new WaitForSecondsRealtime(0.4f);
                    Check(View(me).flow.seats.First(s => s.player == me).fioles.Count > before, "achat d'une fiole au comptoir (" + flaskItem.name + ")");
                    yield return Shot("../fioles/unity_fioles_comptoir_achat.png");
                }
                else Debug.Log("[CLIC] (pas de fiole abordable au comptoir)");
                // « Une nuit de plus » (la clé de la chambre, à gauche du comptoir) : un clic soigne et coûte son prix
                {
                    var night = View(me).flow.hotel.shop.FirstOrDefault(s => s.kind == "soin");
                    yield return Shot("../interface-v2/unity_hotel_nuit.png");
                    if (night != null && !night.sold && (night.full || night.price > View(me).flow.gold))
                    {
                        // pour essayer le clic : le héros perd des PV et reçoit de quoi payer (essai seulement)
                        var party = _c.Authority.Game.Run.Party[me];
                        party.Hp = System.Math.Max(1, party.Hp - 25); party.Gold = System.Math.Max(party.Gold, night.price + 10);
                        _c.SelectSeat(me); Settle(); yield return new WaitForSecondsRealtime(0.6f);
                        night = View(me).flow.hotel.shop.FirstOrDefault(s => s.kind == "soin");
                        yield return Shot("../interface-v2/unity_hotel_nuit_blesse.png");
                    }
                    if (night == null) Debug.Log("[CLIC] (pas de nuit au comptoir)");
                    else if (night.full || night.sold || night.price > View(me).flow.gold)
                        Debug.Log("[CLIC] nuit au comptoir : pas achetable (tous les PV " + night.full + ", vendue " + night.sold + ", prix " + night.price + ", pièces " + View(me).flow.gold + ")");
                    else
                    {
                        int g0 = View(me).flow.gold, hp0 = View(me).flow.seats.First(s => s.player == me).hp;
                        yield return Click(new Vector2(190f, 380f));
                        yield return new WaitForSecondsRealtime(0.5f);
                        var after = View(me).flow.hotel.shop.FirstOrDefault(s => s.kind == "soin");
                        int g1 = View(me).flow.gold, hp1 = View(me).flow.seats.First(s => s.player == me).hp;
                        Check(g1 == g0 - night.price && hp1 > hp0 && after != null && after.sold, "une nuit de plus : PV " + hp0 + " → " + hp1 + ", pièces " + g0 + " → " + g1 + ", vendue " + (after != null && after.sold));
                        yield return Shot("../interface-v2/unity_hotel_nuit_vendue.png");
                    }
                }
                yield return new WaitForSecondsRealtime(0.8f); // l'achat de la carte finit son geste avant Échap
                Debug.Log("[CLIC] avant Échap au comptoir : " + Screen.DebugEscapeState);
                yield return Key(UnityEngine.InputSystem.Key.Escape);
                yield return new WaitForSecondsRealtime(0.3f);
                if (Screen.DebugHotelView != 0) Debug.Log("[CLIC] après Échap au comptoir : " + Screen.DebugEscapeState);
                Check(Screen.DebugHotelView == 0, "Échap au comptoir : retour à l'hôtel");
                if (View(me).flow.hotel.action < 0)
                {
                    // retour de Loïc du 11 déc. (« certaines cartes n'ont pas d'amélioration ») : quatre cartes dont le gain tient en un mot, un coût ou deux nombres
                    var upRun = _c.Authority.Game.Run;
                    var upIds = new[] { "la_cloche", "vases", "neuf_heures", "coup_d_enclume" }.Where(id => upRun.Catalog.Cards.ContainsKey(id)).ToList();
                    var upHero = upRun.Party.FirstOrDefault(x => x.ClassId == (View(me).flow.classId ?? "")) ?? upRun.Party[me];
                    for (int k = 0; k < upIds.Count; k++) upHero.Deck.Insert(k, new Deck.Rules.Arcana.CardInst { Def = upRun.Catalog.Cards[upIds[k]] });
                    _c.SelectSeat(me); yield return new WaitForSecondsRealtime(0.3f); // la vue suit le deck changé
                    yield return Click(new Vector2(1145f, 586f));
                    yield return new WaitForSecondsRealtime(0.4f);
                    Check(Screen.DebugHotelView == 2, "clic sur la taupe : l'amélioration s'ouvre");
                    {
                        for (int k = 0; k < upIds.Count; k++)
                        {
                            var cv = View(me).flow.deck.FirstOrDefault(d => d.upgradable && d.id == upIds[k] && !d.up);
                            if (cv != null) yield return Click(Screen.DebugTargetStage("choix:carte" + cv.index));
                            yield return new WaitForSecondsRealtime(0.4f);
                            Check(cv != null && Screen.DebugUpGain.Length > 0 && Screen.DebugUpGain == cv.upGain, "à l'hôtel, « " + (cv?.name ?? "?") + " » dit ce que l'amélioration apporte : « " + Screen.DebugUpGain + " »");
                            yield return Shot("../interface-v2/unity_amelioration_gain_" + upIds[k] + ".png");
                        }
                    }
                    int upBefore = View(me).flow.deck.Count(d => d.up);
                    var hidden = View(me).flow.deck.Where(d => d.upgradable && Screen.DebugTargetStage("choix:carte" + d.index).x < -900f).ToList();
                    Check(hidden.Count == 0, "à l'hôtel, toutes les cartes améliorables se choisissent, même dans un grand deck (" + hidden.Count + " absentes, " + Screen.DebugStacks + " paquets)");
                    yield return Click(Screen.DebugTargetStage("choix:carte" + View(me).flow.deck.First(d => d.upgradable).index));
                    yield return new WaitForSecondsRealtime(0.4f);
                    yield return Shot("../interface-v2/unity_clic_amelioration.png");
                    yield return Click(new Vector2(1550f, 738f));
                    yield return new WaitForSecondsRealtime(0.3f);
                    yield return Shot("../interface-v2/unity_amelioration_eclat.png");
                    Check(Screen.DebugLastEclat == "amelioration", "AMÉLIORER joue l'éclat sur la carte");
                    yield return new WaitForSecondsRealtime(1.5f);
                    Check(View(me).flow.deck.Count(d => d.up) > upBefore, "amélioration d'une carte (AMÉLIORER)");
                }
                yield return Click(new Vector2(1835f, 950f));
                yield return new WaitForSecondsRealtime(0.4f);
                Check(View(me).flow.hotel.ready || View(me).phase != "Camp", "languette « repartir »");
            }
            else Check(false, "pas d'hôtel trouvé (phase " + View(me).phase + ", fin " + View(me).over + ")");

            // 3 bis. Les fioles en combat : bulle au survol, puis lancée (ou bue).
            System.Func<PlayerView, Deck.Rules.Flow.FioleV> usableFiole = v => v.hasFlow && v.flow != null && v.phase == "Combat" && !v.over && !v.endedTurn && v.flow.combat != null
                ? v.flow.combat.heroes.Where(h => h.player == me).SelectMany(h => h.fioles).FirstOrDefault(q => q.usable) : null;
            if (_c.AdvanceUntil(me, v => usableFiole(v) != null))
            {
                yield return new WaitForSecondsRealtime(2.5f);
                Settle();
                AcceptRole(me); // idem : l'écran du rôle couvrait la fiole (11 déc.)
                yield return new WaitForSecondsRealtime(0.5f);
                var fv = usableFiole(View(me));
                Vector2 fp = fv != null ? Screen.DebugFiolePos(fv.slot) : new Vector2(-1f, -1f);
                if (fv != null && fp.x >= 0f)
                {
                    yield return Move(fp);
                    yield return new WaitForSecondsRealtime(0.5f);
                    yield return Shot("../fioles/unity_fioles_combat.png");
                    yield return Click(fp);
                    yield return new WaitForSecondsRealtime(0.3f);
                    var cb = View(me).flow.combat;
                    int tgt = fv.aim == 1 ? cb.foes.Where(x => x.alive).Select(x => x.id).DefaultIfEmpty(-1).First() : fv.aim == 2 ? cb.myHero : -1;
                    if (fv.aim != 0)
                    {
                        Check(Screen.DebugFioleAiming, "clic sur une fiole à cible : le choix de la cible s'ouvre");
                        Check(Screen.DebugFioleArrow, "la souris encore sur la fiole, une flèche en sort déjà (pointe à " + Screen.DebugFioleArrowTip + ")");
                        yield return Shot("../fioles/unity_fiole_fleche_depart.png");
                        yield return Move(Screen.DebugUnitCenter(tgt)); yield return new WaitForSecondsRealtime(0.4f);
                        Check(Screen.DebugFioleArrowTarget == tgt && (Screen.DebugFioleArrowTip - Screen.DebugUnitCenter(tgt)).magnitude < 90f,
                            "la flèche s'accroche à la cible survolée (unité " + Screen.DebugFioleArrowTarget + ", pointe à " + Screen.DebugFioleArrowTip + ", « " + Screen.DebugFiolePromptNow + " »)");
                        yield return Shot("../fioles/unity_fiole_cible.png");
                        yield return Click(Screen.DebugUnitCenter(tgt));
                    }
                    yield return new WaitForSecondsRealtime(fv.aim == 1 ? 0.28f : 0.6f);
                    yield return Shot(fv.aim == 1 ? "../fioles/unity_fiole_lancee.png" : "../fioles/unity_fiole_bue.png");
                    yield return new WaitForSecondsRealtime(0.8f);
                    bool gone = !View(me).flow.combat.heroes.Where(h => h.player == me).SelectMany(h => h.fioles).Any(q => q.slot == fv.slot && q.id == fv.id);
                    Check(gone, "la fiole « " + fv.name + " » est utilisée (visée " + fv.aim + ")");
                }
                else Debug.Log("[CLIC] (fiole utilisable mais pas de poche à l'écran)");
            }
            else Debug.Log("[CLIC] (pas de combat avec une fiole utilisable)");

            // 3 ter. Les indices : une épreuve, le carnet, la Veillée (deux cartes, la Pesée), le vote du tribunal.
            // Depuis les règles du combat du 9 décembre (Saisie, Gage), la partie de la graine 11 s'arrête avant la Veillée : on prend
            // la première graine de cette liste dont la partie de robots arrive à la Veillée, et on la rejoue depuis le début pour ce lot.
            int vigilSeed = -1;
            foreach (int s in new[] { 11, 5, 3, 13, 21, 29, 34, 42, 7, 9, 17, 19, 23, 27, 31 })
            {
                _c.NewGame(s);
                if (_c.AdvanceUntil(me, v => v.hasFlow && v.flow.phase == 8 && !v.flow.vigil.ready) && View(me).flow.reports.Count > 0) { vigilSeed = s; break; }
            }
            Debug.Log("[CLIC] lot indices : graine " + vigilSeed + " (la première qui arrive à la Veillée)");
            if (vigilSeed >= 0)
            {
                _c.NewGame(vigilSeed); foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(0.5f);
                // la nouvelle partie rejoue la cinématique de la possession ; son voile prend les clics tant qu'elle dure (c'est voulu) :
                // on la laisse finir, sinon le premier clic de la Veillée tombe dessus
                for (float w = 0f; _c.Ui.CinematicPlaying && w < 15f; w += 0.2f) yield return new WaitForSecondsRealtime(0.2f);
            }
            if (View(me).hasFlow && View(me).flow.clues)
            {
                int turns0 = Screen.DebugPageTurns;
                if (_c.AdvanceUntil(me, v => v.hasFlow && v.flow.phase == 7 && v.flow.trial.iAct && v.flow.trial.myPick == -2))
                {
                    // l'ambiance du livre : la page tourne (0,6 s) en arrivant sur l'épreuve ; une capture au milieu du geste
                    yield return new WaitForSecondsRealtime(0.25f);
                    yield return Shot("../ambiance/unity_page_tourne.png");
                    Check(!CombatScreen.AmbienceOn || Screen.DebugPageTurns > turns0, "ambiance : la page tourne en changeant d'écran (" + turns0 + " > " + Screen.DebugPageTurns + ")");
                    yield return new WaitForSecondsRealtime(1.95f); // les cartes entrent en marchant dans la chambre (1,4 s) : on clique et on photographie une fois qu'elles sont posées
                    Check(Screen.DebugClueScreen.StartsWith("epreuve"), "l'épreuve a son écran (" + Screen.DebugClueScreen + ")");
                    Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null; yield return Shot("../indices/unity_epreuve.png");
                    yield return GuideOverlay("epreuve", "epreuve");
                    _c.StepSeat(me);
                    _c.StepOthers(me);
                    yield return new WaitForSecondsRealtime(0.6f);
                    if (View(me).hasFlow && View(me).flow.phase == 7 && View(me).flow.trial.iAct && View(me).flow.trial.myPick == -2) { Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null; yield return Shot("../indices/unity_epreuve_2.png"); _c.StepSeat(me); }
                }
                else Debug.Log("[CLIC] (pas d'épreuve rencontrée : phase " + View(me).phase + " / " + (View(me).hasFlow ? View(me).flow.phase.ToString() : "?") + ", fin " + _c.Over + (View(me).hasFlow && View(me).flow.over != null ? " : " + View(me).flow.over.winner + " · " + View(me).flow.over.title + " · " + View(me).flow.over.text : "") + ")");
                if (_c.AdvanceUntil(me, v => v.hasFlow && v.flow.phase == 8 && !v.flow.vigil.ready))
                {
                    yield return new WaitForSecondsRealtime(2.2f); // les cartes entrent en marchant dans la chambre (1,4 s) : on clique et on photographie une fois qu'elles sont posées
                    Check(Screen.DebugClueScreen == "veillee", "la Veillée a son écran"); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(0.3f);
                    int asks = View(me).flow.vigil.asks.Count;
                    var seatsNow = View(me).flow.seats; var others = Enumerable.Range(0, seatsNow.Count).Where(i => seatsNow[i].player != me).Take(2).ToList();
                    foreach (int i in others) { yield return Click(new Vector2(330f + i * 250f + (4 - View(me).flow.seats.Count) * 125f, 470f)); yield return new WaitForSecondsRealtime(0.25f); }
                    // un premier clic peut tomber pendant que la Veillée se pose encore : on reclique la carte qui n'a pas pris
                    foreach (int i in others) if (!Screen.DebugCluePicked(seatsNow[i].player)) { Debug.Log("[CLIC] Veillée : la carte du siège " + seatsNow[i].player + " n'a pas pris au premier clic, je reclique"); yield return Click(new Vector2(330f + i * 250f + (4 - View(me).flow.seats.Count) * 125f, 470f)); yield return new WaitForSecondsRealtime(0.25f); }
                    Check(Screen.DebugCluePicks == 2, "deux cartes cliquées à la Veillée");
                    Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null; yield return Shot("../indices/unity_veillee.png");
                    yield return GuideOverlay("veillee", "veillee");
                    yield return IdleToyShot("Veillée", "../ambiance/unity_veillee_jouet.png");
                    // Une piste de plus : un clic sur la dernière petite feuille de procès-verbal
                    int nRep = Mathf.Min(7, View(me).flow.reports.Count);
                    if (nRep > 0 && View(me).flow.vigil.peseesLeft > 0)
                    {
                        yield return Shot("../indices/unity_veillee_piste.png");
                        yield return Click(new Vector2(330f + (nRep - 1) * 78f, 966f));
                        yield return new WaitForSecondsRealtime(0.5f);
                        var asked = View(me).flow.vigil.asks;
                        Check(asked.Count == asks + 1 && asked.Last().kind == 0, "la Veillée demande une piste de plus (combat n° " + (asked.Count > 0 ? asked.Last().a : -1) + ")");
                    }
                    else Check(false, "la Veillée propose une piste de plus (procès-verbaux " + nRep + ", reste " + View(me).flow.vigil.peseesLeft + ")");
                    // Épingle : clic droit sur la carte d'un autre joueur
                    int pinOn = seatsNow[others[0]].player;
                    yield return Click(new Vector2(330f + others[0] * 250f + (4 - View(me).flow.seats.Count) * 125f, 470f), true);
                    yield return new WaitForSecondsRealtime(0.5f);
                    Check(View(me).flow.seats.First(s => s.player == me).pin == pinOn && View(me).flow.seats.First(s => s.player == pinOn).pinnedBy >= 1, "clic droit : une épingle de soupçon sur " + View(me).flow.seats.First(s => s.player == pinOn).name);
                    Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null; yield return Shot("../indices/unity_epingle.png");
                    Screen.DebugOpenCarnet();
                    yield return new WaitForSecondsRealtime(0.4f);
                    Check(Screen.DebugBoardOpen, "le tableau d'enquête s'ouvre (icône du carnet)");
                    // Lot Q : une note « écarté » posée à la main, une piste cliquée (sa colonne soulignée), aucune piste ne nomme un joueur
                    int noteOn = seatsNow[others[others.Count > 1 ? 1 : 0]].player;
                    Screen.DebugToggleNote(noteOn);
                    yield return new WaitForSecondsRealtime(0.5f);
                    Check(Screen.DebugLastNote == noteOn && View(me).flow.board.First(b => b.player == noteOn).noted, "clic gauche au tableau : je note pour moi seul que j'écarte " + View(me).flow.seats.First(s => s.player == noteOn).name);
                    var names = View(me).flow.seats.Select(s => s.name).Where(n => !string.IsNullOrEmpty(n)).ToList();
                    var pistes = View(me).flow.fiches.Where(x => x.kind == 3).ToList();
                    Check(pistes.All(p => !names.Any(n => p.text.Contains(n)) && p.cleared.Count == 0), "le texte d'une piste ne nomme aucun joueur (" + pistes.Count + " pistes" + (pistes.Count > 0 ? " ; « " + pistes[0].text + " »" : "") + ")");
                    if (Screen.DebugFocusFirstPiste())
                    {
                        yield return new WaitForSecondsRealtime(0.4f);
                        Check(Screen.DebugBoardOpen && Screen.DebugBoardFocus >= 0, "un clic sur une piste du carnet ouvre son procès-verbal, la colonne soulignée");
                    }
                    Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null; yield return Shot("../indices/unity_tableau_enquete.png");
                    Screen.DebugToggleNote(noteOn);
                    yield return new WaitForSecondsRealtime(0.5f);
                    Check(!View(me).flow.board.First(b => b.player == noteOn).noted, "la note « écarté » se retire d'un second clic");
                    _c.SelectSeat(me);
                    Screen.DebugClosePopup();
                    yield return new WaitForSecondsRealtime(0.3f);
                    _c.StepSeat(me);
                }
                else Debug.Log("[CLIC] (pas de Veillée rencontrée)");
                System.Func<PlayerView, bool> atVote = v => v.hasFlow && v.flow.phase == 5 && v.flow.tribunal.myVote == -2;
                bool tribunal = _c.AdvanceUntil(me, atVote);
                // la partie de la Veillée peut finir avant le tribunal (3e étage) : d'autres parties de robots, jusqu'à en trouver une qui y monte
                for (int ts = 1; !tribunal && ts <= 10; ts++)
                {
                    _c.NewGame(vigilSeed + 37 * ts);
                    foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                    tribunal = _c.AdvanceUntil(me, atVote);
                    if (tribunal) { Debug.Log("[CLIC] tribunal : graine " + (vigilSeed + 37 * ts)); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); }
                }
                if (tribunal)
                {
                    yield return new WaitForSecondsRealtime(2.6f); // les cartes des joueurs entrent en marchant 2 s, et ne se cliquent qu'à l'arrivée
                    Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
                    yield return GuideOverlay("tribunal_tableau", "tribunal_tableau"); // le trait d'encre vers l'icône du tableau d'enquête
                    // Le vote sur les cartes : un clic pose le bulletin plié, un autre clic le déplace, la fente prend la fiche blanche.
                    Check(Screen.DebugClueScreen == "tribunal_vote", "le tribunal vote sur les cartes des héros");
                    var keys = Screen.DebugVoteCards.Keys.ToList();
                    Check(!Screen.DebugVoteCards.ContainsKey(me), "ma propre carte n'est pas cliquable");
                    if (View(me).flow.tribunal.myVote == -2 && keys.Count >= 2)
                    {
                        // En partie locale les robots votent dès que je vote : les déplacements se vérifient à l'écran seulement.
                        Screen.DebugVotePreview = true;
                        // la cinématique de la possession peut tomber ici (graine 48) : on la passe, sinon le clic se perd dessous
                        for (float w = 0f; (_c.Ui.CinematicPlaying || Screen.DebugAbductionOpen) && w < 15f; w += 0.2f) { _c.Ui.SkipCinematic(); yield return new WaitForSecondsRealtime(0.2f); }
                        AcceptRole(me); // la possession a pu passer sur mon siège (le Jugement) : « le sort est tombé sur toi » couvrait les cartes
                        yield return new WaitForSecondsRealtime(0.4f);
                        yield return Click(Screen.DebugVoteCards[keys[0]]);
                        yield return new WaitForSecondsRealtime(0.5f);
                        Check(Screen.DebugBallotOn == keys[0], "clic sur une carte : le bulletin plié s'y pose");
                        yield return Click(Screen.DebugVoteCards[keys[1]]);
                        yield return new WaitForSecondsRealtime(0.15f);
                        Check(Screen.DebugBallotOn == keys[1], "un autre clic déplace le bulletin");
                        yield return new WaitForSecondsRealtime(0.4f);
                        Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
                        yield return Shot("../indices/unity_tribunal_vote.png");
                        MusicHeard("le tribunal");
                        yield return GuideOverlay("tribunal", "tribunal");
                        yield return Click(Screen.DebugBlankSlot);
                        yield return new WaitForSecondsRealtime(0.5f);
                        Check(Screen.DebugBallotOn == -1, "la fente prend la fiche blanche");
                        yield return Shot("../indices/unity_tribunal_fiche_blanche.png");
                        Screen.DebugVotePreview = false;
                        yield return Click(Screen.DebugVoteCards[keys[0]]);
                        yield return new WaitForSecondsRealtime(0.5f);
                        Check(!(View(me).flow.phase == 5 && View(me).flow.tribunal.myVote == -2), "le clic sur une carte envoie le vote");
                    }
                }
                else Debug.Log("[CLIC] (pas de tribunal rencontré)");
                // L'écran de fin de partie, une fois la partie finie (après le tribunal s'il y en a eu un)
                if (_c.AdvanceUntil(me, v => v.over))
                {
                    yield return new WaitForSecondsRealtime(2.5f);
                    Screen.DebugSkipEndIntro();
                    yield return new WaitForSecondsRealtime(1.5f);
                    Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
                    Check(View(me).over, "la fin de partie a son écran");
                    yield return Shot("../indices/unity_fin_de_partie.png");
                    MusicHeard("la fin de partie");
                }
                else Debug.Log("[CLIC] (pas de fin de partie atteinte)");
            }

            // 4. Reliques : le coffre, l'insigne, la règle en clair, le Pari (selon ce que la partie rencontre).
            bool seenChest = false, seenIns = false, seenRules = false, seenWager = false, seenSpoil = false;
            System.Func<PlayerView, int> what = v =>
            {
                if (!v.hasFlow || v.flow == null || v.over) return 0;
                var e = v.flow.evt;
                bool ev = v.flow.phase == (int)Deck.Rules.Flow.FlowPhase.Event && e != null;
                if (ev && e.stage == 0 && e.canSpoil && !e.spoil && e.myVote == -2 && !seenSpoil) return 5;
                if (ev && e.stage == 2 && e.myRelic == -2 && !seenChest) return 1;
                if (ev && e.stage == 3 && !seenIns) return 2;
                if (ev && e.stage == 0 && !string.IsNullOrEmpty(e.rules) && !seenRules) return 3;
                if (v.phase == "Combat" && v.flow.combat != null && v.flow.combat.wager && !seenWager) return 4;
                return 0;
            };
            // Des parties de robots dont on sait qu'elles ouvrent vite le coffre, l'insigne, Le Pari (77) et une règle en clair (90) : voir RelicSeedFinder.
            var relicSeeds = new Queue<int>(new[] { 77, 8, 24, 65, 109, 16, 19, 55, 69, 6, 103, 83, 12, 52, 17, 90, 58 });
            _c.NewGame(relicSeeds.Dequeue());
            foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
            for (int guard = 0; guard < 40 && !(seenChest && seenIns && seenRules && seenWager); guard++)
            {
                if (!_c.AdvanceUntil(me, v => what(v) != 0))
                {
                    if (relicSeeds.Count == 0) break;
                    Debug.Log("[CLIC] (partie de robots finie sans tout voir, graine suivante)");
                    _c.NewGame(relicSeeds.Dequeue());
                    foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                    continue;
                }
                int k = what(View(me));
                // au coffre, les robots attendent : sinon le dernier choix (le mien) lance le tirage tout de suite et « TON CHOIX » ne se voit pas
                bool relicBots = _c.botsForOtherSeats; if (k == 1) _c.botsForOtherSeats = false;
                yield return new WaitForSecondsRealtime(2.5f);
                Settle();
                yield return new WaitForSecondsRealtime(0.6f);
                var e = View(me).flow.evt;
                if (k == 1)
                {
                    seenChest = true;
                    Check(Screen.DebugRelicStage == 2, "le coffre s'ouvre (" + e.relics.Count + " reliques)");
                    yield return Shot("../reliques/unity_coffre.png");
                    int n = e.relics.Count, pick = e.relics.FindIndex(r => r.allowed);
                    if (pick >= 0)
                    {
                        float x = 960f + (pick - (n - 1) * 0.5f) * Mathf.Min(380f, 1500f / Mathf.Max(1, n));
                        yield return Move(new Vector2(x, 400f));
                        yield return new WaitForSecondsRealtime(0.5f);
                        yield return Shot("../reliques/unity_coffre_survol.png");
                        yield return Click(new Vector2(x, 400f));
                        // « TON CHOIX » allumé, avant que le tirage ne le recouvre
                        Debug.Log("[CLIC] coffre juste après mon clic : étape " + View(me).flow.evt?.stage + ", mon choix " + View(me).flow.evt?.myRelic);
                        yield return new WaitForSecondsRealtime(0.4f);
                        yield return Shot("../reliques/unity_coffre_ton_choix.png");
                        _c.botsForOtherSeats = relicBots;
                        yield return new WaitForSecondsRealtime(1.5f);
                        yield return new WaitForSecondsRealtime(0.5f);
                        var e2 = View(me).flow.evt;
                        Check(e2.stage != 2 || e2.myRelic == pick, "clic sur une relique du coffre : mon choix est pris (" + e2.myRelic + ")");
                        yield return Shot("../reliques/unity_coffre_choisi.png");
                    }
                    _c.botsForOtherSeats = relicBots; // aussi quand aucune relique n'est pour moi
                }
                else if (k == 2)
                {
                    seenIns = true;
                    Check(Screen.DebugRelicStage == 3, "l'écran de l'insigne (" + (e.relicFor == me ? "c'est moi qui choisis" : "un autre choisit") + ")");
                    yield return Shot("../reliques/unity_insigne.png");
                    if (e.relicFor == me && e.relics.Count > 0)
                    {
                        int n = e.relics.Count;
                        yield return Click(new Vector2(960f + (0 - (n - 1) * 0.5f) * Mathf.Min(380f, 1500f / n), 400f));
                        yield return new WaitForSecondsRealtime(0.5f);
                        Check(View(me).flow.evt == null || View(me).flow.evt.stage != 3, "clic sur une insigne : elle est prise");
                    }
                }
                else if (k == 3) { seenRules = true; yield return Shot("../reliques/unity_regle.png"); }
                else if (k == 4) { seenWager = true; yield return Shot("../reliques/unity_pari.png"); }
                else if (k == 5)
                {
                    seenSpoil = true;
                    // la soucoupe peut passer juste avant (un héros enlevé) : on attend qu'elle reparte avant de cliquer « je gâche »
                    for (float w = 0f; Screen.DebugAbductionOpen && w < 8f; w += 0.2f) yield return new WaitForSecondsRealtime(0.2f);
                    yield return Shot("../reliques/unity_gacher.png");
                    yield return Click(new Vector2(590f, 978f));
                    yield return new WaitForSecondsRealtime(0.5f);
                    var e3 = View(me).flow.evt;
                    Check(e3 == null || e3.stage != 0 || e3.spoil, "possédé : le bouton « je gâche » est pris en compte");
                    yield return Shot("../reliques/unity_gacher_pris.png");
                }
                if (View(me).flow.seats.Any(s => s.relics.Count > 0))
                {
                    // la soucoupe de l'Enlèvement peut couvrir l'écran : on attend qu'elle reparte
                    for (float w = 0f; Screen.DebugAbductionOpen && w < 8f; w += 0.2f) yield return new WaitForSecondsRealtime(0.2f);
                    yield return Shot("../reliques/unity_pastilles.png");
                }
            }
            Debug.Log("[CLIC] reliques : coffre " + seenChest + ", insigne " + seenIns + ", règle " + seenRules + ", pari " + seenWager);

            Check(Screen.DebugHeroHits > 0, "les coups des héros se dessinent sur les anges (" + Screen.DebugHeroHits + " planches ; vus : " + string.Join(", ", _hitsShot) + ")");
            if (_deathSeen) Check(true, "un ange tombé finit en planche de mort (" + Screen.DebugLastDeath + ")"); else Debug.Log("[CLIC] (aucun ange tombé pendant un rejeu animé)");
            // 5. La collection depuis le menu Échap : le bouton COLLECTION l'ouvre, un onglet se clique, Échap la referme.
            // une cinématique ou un entracte bloque les touches et les clics : on attend qu'il finisse
            float waitUntil = Time.realtimeSinceStartup + 20f;
            if (Screen.InputBlocked) Debug.Log("[CLIC] (cinématique en cours : on attend)");
            while (Screen.InputBlocked && Time.realtimeSinceStartup < waitUntil) yield return null;
            if (Screen.DebugMemoryShown)
            {
                // un souvenir interdit resté à l'écran passe devant le menu : Échap le referme d'abord
                yield return Key(UnityEngine.InputSystem.Key.Escape);
                yield return new WaitForSecondsRealtime(0.4f);
                if (Screen.DebugMemoryShown) { Debug.Log("[CLIC] (Échap non reçu : souvenir refermé directement)"); Screen.DebugCloseMemory(); }
                else Check(true, "Échap referme le souvenir interdit");
            }
            yield return Key(UnityEngine.InputSystem.Key.Escape);
            yield return new WaitForSecondsRealtime(0.4f);
            if (!Screen.DebugPopupOpen) { Debug.Log("[CLIC] (Échap non reçu : le clavier réel a pris la main ; menu ouvert directement)"); Screen.DebugShowMenu(); yield return new WaitForSecondsRealtime(0.3f); }
            if (Screen.DebugPopupOpen)
            {
                _c.Ui.SkipCinematic(); for (float w = 0f; (_c.Ui.CinematicPlaying || Screen.DebugAbductionOpen) && w < 15f; w += 0.2f) { _c.Ui.SkipCinematic(); yield return new WaitForSecondsRealtime(0.2f); } yield return new WaitForSecondsRealtime(0.5f); yield return Shot("../interface-v2/unity_menu_echap.png"); // le carton « NE PAS DÉRANGER »
                yield return Click(Screen.DebugMenuCollection);
                yield return new WaitForSecondsRealtime(0.6f);
                if (!Screen.CollectionOpen)
                {
                    Debug.Log("[CLIC] (le clic sur COLLECTION n'a rien ouvert ; sous la souris : " + HitsAt(Screen.DebugMenuCollection) + ")");
                    Screen.DebugPressMenu("COLLECTION");
                    yield return new WaitForSecondsRealtime(0.6f);
                }
                Check(Screen.CollectionOpen && Screen.DebugCollectionTab == 1, "menu Échap : COLLECTION ouvre la collection");
                yield return Click(Screen.DebugColTabCenters[3]);
                yield return new WaitForSecondsRealtime(0.4f);
                if (Screen.DebugCollectionTab != 3)
                {
                    Debug.Log("[CLIC] (le clic sur l'onglet Hibou n'a rien changé ; sous la souris : " + HitsAt(Screen.DebugColTabCenters[3]) + ")");
                    Screen.ShowCollectionTab(3);
                    yield return new WaitForSecondsRealtime(0.4f);
                }
                Check(Screen.DebugCollectionTab == 3 && Screen.DebugCollectionCards > 20, "un clic sur l'onglet Hibou montre ses cartes (" + Screen.DebugCollectionCards + ")");
                yield return Shot("../interface-v2/unity_collection_en_partie.png");
                // l'onglet Rat : le Croche-Patte (première carte) redessiné à deux jambes
                Screen.ShowCollectionTab(1);
                yield return new WaitForSecondsRealtime(0.8f);
                Check(Screen.DebugCollectionTab == 1 && Screen.DebugCollectionCards > 20, "onglet Rat (" + Screen.DebugCollectionCards + " cartes)");
                yield return Shot("../collection/unity_croche_patte.png");
                // l'onglet « Comment jouer » : neuf pages, réécrites pour la grande carte
                Screen.ShowCollectionTab(0);
                yield return new WaitForSecondsRealtime(0.8f);
                Check(Screen.DebugCollectionTab == 0 && Screen.DebugCollectionLast == "comment_jouer:9", "onglet Comment jouer : neuf pages (" + Screen.DebugCollectionLast + ")");
                Debug.Log("[CLIC] onglets de la Collection : bord droit à x " + Screen.DebugColTabsRight + " (doit rester ≤ 1844)");
                yield return Shot("../collection/unity_comment_jouer.png");
                yield return Key(UnityEngine.InputSystem.Key.Escape);
                yield return new WaitForSecondsRealtime(0.4f);
                if (Screen.CollectionOpen) { Debug.Log("[CLIC] (Échap non reçu : fermeture par la croix)"); yield return Click(new Vector2(1810f, 76f)); yield return new WaitForSecondsRealtime(0.4f); }
                Check(!Screen.CollectionOpen, "la collection se referme (Échap ou la croix)");
            }
            else Check(false, "Échap ouvre le menu");
            yield return LotO(me);
            yield return LotConseil(me);
            yield return LotAllies(me);
            yield return LotLisible(me);
            yield return LotBagage(me);
            _parkPointer = true; yield return LotGrandeCarte(me); _parkPointer = false;
            yield return LotHeros(me);
            yield return LotPorte(me);
            yield return LotChrist(me);
            yield return LotRat(me);
            yield return LotFamiliers(me);
            yield return LotVictoire(me);
            yield return LotPaquets(me);
            yield return LotIntentions(me);
            yield return LotTrophee(me);
            Debug.Log("[CLIC] compteurs : main rapprochée " + Screen.DebugHandRematches + " ; carte retenue " + Screen.DebugPlaysHeld + " ; cartes d'ennemi " + Screen.DebugFoeCards + " ; scène gardée sous le tableau " + Screen.DebugBoardKeptScene + " ; anges tombés en plein combat " + Screen.DebugFellMidFight);
            SoundReport();
            Debug.Log("[CLIC] vie du haut : " + Screen.DebugTopResync + " rattrapage(s) de la barre, " + Screen.DebugOthersResync + " de la colonne des autres (lignes « [VIE] » du journal)");
            Debug.Log("[CLIC] fin : " + _oks + " OK, " + _fails + " échecs");
            yield return new WaitForSecondsRealtime(0.5f);
            Application.Quit(_fails == 0 ? 0 : 1);
        }


        // ------------------------------------------------------------------ lot S : on voit jouer les alliés et frapper les anges

        /// <summary>
        /// Lot S (retour de Loïc : « je ne vois pas les animations de mes alliés ni celles des monstres quasiment tout le temps »).
        /// Les robots jouaient tout leur tour d'un seul coup : l'écran recevait plus de 8 cartes à la fois et n'animait rien.
        /// Ici, avec le rythme du vrai jeu (LocalGameController.BotPace), on compte les actions d'alliés et les coups d'anges montrés.
        /// Captures dans ArtDirection/animations/.
        /// </summary>
        // ------------------------------------------------------------------ lot U : le Bagage (le premier paquet, avant le premier chemin)
        private IEnumerator LotBagage(int me)
        {
            bool full = _c.fullGame;
            _c.fullGame = false;
            _c.NewGame(23);
            foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
            _c.SelectSeat(me);
            yield return new WaitForSecondsRealtime(0.6f);
            Settle();
            yield return new WaitForSecondsRealtime(1.2f);
            PlayerView v = View(me);
            bool inBag = v.hasFlow && v.flow.phase == (int)Deck.Rules.Flow.FlowPhase.Bag;
            Check(inBag, "lot U : la partie s'ouvre sur le Bagage");
            if (inBag)
            {
                var bag = v.flow.bag;
                Check(Screen.DebugBags == bag.offers.Count && Screen.DebugBagCards == bag.offers.Sum(o => o.cards.Count), "le Bagage : " + Screen.DebugBags + " bagages, " + Screen.DebugBagCards + " cartes (" + string.Join(", ", bag.offers.Select(o => o.name)) + ")");
                yield return Shot("../paquets/unity_bagage.png");
                yield return GuideOverlay("bagage", "bagage");
                int deck0 = v.deck.Count;
                Vector2 p0 = Screen.DebugTargetStage("bag:" + bag.offers[0].index);
                yield return Click(p0);
                yield return new WaitForSecondsRealtime(0.6f);
                v = View(me);
                Check(v.flow.bag.mine == bag.offers[0].index || v.flow.phase != (int)Deck.Rules.Flow.FlowPhase.Bag, "un clic sur PRENDRE prend le bagage (« " + Screen.DebugBagTaken + " », deck " + deck0 + " puis " + v.deck.Count + " cartes)");
                yield return Shot("../paquets/unity_bagage_pris.png");
            }
            // les trois styles du Crapaud et du Rat (phrases du 11 déc. : Le Rocher, La Saisie) : tout tient dans les malles
            foreach (string cls in new[] { "crapaud", "rat" })
            {
                bool req0 = GameLaunch.Requested; string cls0 = GameLaunch.ClassId;
                GameLaunch.Requested = true; GameLaunch.ClassId = cls;
                string want = cls == "crapaud" ? "Le Rocher" : "La Saisie";
                int seat = -1;
                for (int s = 23; s < 60; s++)
                {
                    _c.NewGame(s);
                    seat = _c.Authority.Players.FirstOrDefault(p => (View(p).flow?.classId ?? "") == cls);
                    var o = View(seat).flow?.bag;
                    if (o != null && o.offers.Any(x => x.style == want)) break;
                }
                GameLaunch.Requested = req0; GameLaunch.ClassId = cls0;
                foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                _c.SelectSeat(seat); yield return new WaitForSecondsRealtime(0.6f); Settle(); yield return new WaitForSecondsRealtime(1.2f);
                PlayerView bv = View(seat);
                bool ok = bv.hasFlow && bv.flow.phase == (int)Deck.Rules.Flow.FlowPhase.Bag && bv.flow.classId == cls;
                Check(ok, "lot U : le Bagage du " + cls + " (" + (bv.flow?.classId ?? "?") + ")");
                if (ok) { Debug.Log("[CLIC] lot U : bagages du " + cls + " : " + string.Join(" · ", bv.flow.bag.offers.Select(o => o.name + " : " + o.text))); yield return Shot("../paquets/unity_bagage_" + cls + ".png"); }
            }
            _c.SelectSeat(me);
            _c.fullGame = full;
        }

        // ------------------------------------------------------------------ lot V : la grande carte (refonte du 8 décembre)
        // Le plateau de l'étage (7 x 7 cases, 6 x 6 au 2e, 6 x 5 au dernier), l'élection du Chef, la boule de voyance, le vote de direction, les annonces à cocher, un lieu, la vue du possédé.

        /// <summary>
        /// Lot H : un héros au membre robot (enlevé par l'ovni) et un héros au bras donné (Le Bras droit), forcés sur deux sièges, au premier
        /// combat ; puis les mains de départ du Hibou et du Serpent (Coup d'Aile, Coup de Croc), et une carte de l'ovni glissée dans un deck.
        /// </summary>
        /// <summary>
        /// Lot PO (fil « Polir le jeu », 20 décembre) : le clavier en combat (1 à 0 prend une carte, une carte qui vise attend la cible,
        /// E finit le tour, étiquette « E » sur le bouton) et l'encre de la blessure (taches sous 60 % de vie, jamais devant les cartes).
        /// Captures ArtDirection/polir/unity_*.png.
        /// </summary>
        private IEnumerator LotPolir(int me)
        {
            const string dir = "../polir/";
            _c.NewGame(41);
            foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
            bool ok = _c.AdvanceUntil(me, v => v.phase == "Combat" && !v.over && v.hand.Count >= 3 && !v.endedTurn, 4000);
            Check(ok, "lot PO : un combat arrive, avec au moins trois cartes en main");
            if (!ok) yield break;
            _c.SelectSeat(me); Settle(); yield return new WaitForSecondsRealtime(1.5f); Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(1.0f);
            Screen.SimulatedPointer = null;
            SendMouse(new Vector2(960f, 300f), false, false); yield return Frames(3);   // la souris loin de la main
            bool keysWere = CombatScreen.KeysOn;
            CombatScreen.KeysOn = true;

            // 1) l'encre de la blessure : rien au-dessus de 60 %, puis trois stades
            CombatScreen.DebugWoundForce = -1f; yield return new WaitForSecondsRealtime(1.2f);
            Debug.Log("[CLIC] lot PO : vie lue " + CombatScreen.DebugWoundRatio.ToString("0.00") + ", encre " + CombatScreen.DebugWoundAlpha.ToString("0.00"));
            if (CombatScreen.DebugWoundRatio >= 0.6f) Check(CombatScreen.DebugWoundAlpha < 0.01f, "lot PO : au-dessus de 60 % de vie, pas d'encre (" + CombatScreen.DebugWoundAlpha.ToString("0.00") + ")");
            float last = -1f;
            foreach (float f in new[] { 0.5f, 0.25f, 0.05f })
            {
                CombatScreen.DebugWoundForce = f; yield return new WaitForSecondsRealtime(2.0f);
                float a = CombatScreen.DebugWoundAlpha;
                Check(a > 0.01f && a >= last - 0.01f, "lot PO : l'encre de la blessure monte quand la vie baisse (vie " + f.ToString("0.00") + ", encre " + a.ToString("0.00") + ")");
                last = a;
                yield return Shot(dir + "unity_encre_blessure_" + Mathf.RoundToInt(f * 100f).ToString("00") + ".png");
            }
            CombatScreen.DebugWoundForce = -1f; yield return new WaitForSecondsRealtime(1.5f);

            // 1 bis) les effets sur l'image entière (ImageFx.cs) : la même scène sans, légers, pleins, puis l'onde d'un gros coup au milieu de sa course
            Check(ImageFx.DebugReady, "lot PO : le shader des effets d'image est là et la carte graphique l'accepte");
            int fxWas = ImageFx.ForceLevel; string[] fxName = { "sans", "legers", "pleins" };
            for (int lv = 0; lv < 3; lv++)
            {
                ImageFx.ForceLevel = lv; int fx0 = ImageFx.DebugFrames; yield return new WaitForSecondsRealtime(0.4f);
                Check(lv == 0 ? ImageFx.DebugFrames == fx0 : ImageFx.DebugFrames > fx0, "lot PO : effets d'image " + fxName[lv] + " (" + (ImageFx.DebugFrames - fx0) + " images passées)");
                yield return Shot(dir + "unity_image_" + fxName[lv] + ".png");
            }
            ImageFx.Punch(new Vector2(1500f, 480f), 1f); ImageFx.DebugPunchAge = 0.3f; yield return Frames(2);
            yield return Shot(dir + "unity_image_onde.png"); // l'onde est centrée à droite, un peu au-dessus du milieu (pas en bas)
            ImageFx.DebugPunchAge = -1f; ImageFx.ForceLevel = fxWas; yield return Frames(2);

            // 2) le clavier : une touche par place, jusqu'à une carte qui part seule et une carte qui vise
            int hand0 = View(me).hand.Count;
            bool played = false, aimed = false;
            for (int slot = 0; slot < Mathf.Min(hand0, 9) && !(played && aimed); slot++)
            {
                Key k = (Key)((int)UnityEngine.InputSystem.Key.Digit1 + slot);
                int before = View(me).hand.Count;
                Screen.DebugLastKey = "";
                yield return Key(k); yield return new WaitForSecondsRealtime(0.4f);
                string got = Screen.DebugLastKey;
                Debug.Log("[CLIC] lot PO : touche " + (slot + 1) + " → « " + got + " » (visée en cours : " + Screen.DebugAimingCard + ", appui souris en l'air avant : " + Screen.DebugPressBefore + ", maintenant : " + Screen.DebugPressing + ", visée posée par : " + Screen.DebugAimWho + ", image " + Time.frameCount + ", cartes retenues " + Screen.DebugPlaysHeld + ")");
                if (got.EndsWith("vise") && !aimed)
                {
                    aimed = true;
                    SendMouse(new Vector2(960f, 300f), false, false); yield return Frames(2);
                    yield return Shot(dir + "unity_clavier_vise.png");
                    yield return Key(k); yield return new WaitForSecondsRealtime(0.3f);
                    Check(Screen.DebugLastKey.EndsWith("visée annulée") && View(me).hand.Count == before, "lot PO : une carte qui vise attend sa cible, la même touche la repose (« " + Screen.DebugLastKey + " »)");
                }
                else if (got.EndsWith("vise"))
                {
                    yield return Key(k); yield return new WaitForSecondsRealtime(0.3f);   // déjà vue : on la repose
                    Debug.Log("[CLIC] lot PO : touche " + (slot + 1) + " encore → « " + Screen.DebugLastKey + " » (visée en cours : " + Screen.DebugAimingCard + ")");
                }
                else if (got.EndsWith("jouée") && !played)
                {
                    Settle(); yield return new WaitForSecondsRealtime(1.2f); Settle();
                    played = View(me).hand.Count < before;
                    Check(!Screen.DebugAimingCard, "lot PO : après une carte jouée au clavier, aucune autre carte ne se met en visée (appui souris en l'air : " + Screen.DebugPressing + ")");
                    Check(played, "lot PO : une touche joue une carte sans cible (« " + got + " », main " + before + " → " + View(me).hand.Count + ")");
                    slot = -1;   // la main a changé : on repart de la gauche
                }
                else if (got.EndsWith("jouée")) { Settle(); yield return new WaitForSecondsRealtime(1.0f); slot = -1; }
            }
            Check(played, "lot PO : au moins une carte sans cible a été jouée au clavier");
            Debug.Log("[CLIC] lot PO : carte qui vise trouvée : " + aimed);

            // 2 bis) une carte qu'on ne peut pas jouer dit pourquoi, au-dessus d'elle, quand on la clique (26 décembre)
            {
                var party = _c.Authority.Game.Combat; var mine = party.Hero(View(me).flow.combat.myHero); int energyWas = mine.Energy;
                mine.Energy = 0; _c.SelectSeat(me); Settle(); yield return new WaitForSecondsRealtime(0.6f);
                var hand = View(me).flow.combat.hand; int dear = hand.FindIndex(x => x.whyNot.StartsWith("Pas assez d'énergie"));
                Check(dear >= 0 && dear < 9 && !hand[dear].playable, "lot PO : sans énergie, une carte est grise et sait dire pourquoi (" + string.Join(", ", hand.Select(x => x.name + " : " + x.whyNot)) + ")");
                if (dear >= 0 && dear < 9)
                {
                    yield return Key((Key)((int)UnityEngine.InputSystem.Key.Digit1 + dear)); yield return new WaitForSecondsRealtime(0.5f);
                    Check(Screen.DebugKeyHint.Length > 0 && Screen.DebugKeyHint != "" && Screen.DebugLastKey.EndsWith("refusée"), "lot PO : la carte refusée le dit au-dessus d'elle (« " + Screen.DebugKeyHint + " »)");
                    yield return Shot(dir + "unity_carte_refusee.png");
                }
                mine.Energy = energyWas; _c.SelectSeat(me); Settle(); yield return new WaitForSecondsRealtime(0.4f);
            }

            // 3) E : FIN DU TOUR, et l'étiquette sur le bouton
            yield return new WaitForSecondsRealtime(0.6f);
            SendMouse(new Vector2(960f, 300f), false, false); yield return Frames(2);
            yield return Shot(dir + "unity_clavier_bouton_e.png");
            // revue12 : E n'a rien lu, une carte était encore en visée (flèche sur la capture) ; on le dit, on annule au clic droit, puis E
            // (fil Polir, f79c415 : E repose d'abord la carte visée, puis finit le tour)
            Debug.Log("[CLIC] lot PO : avant E, visée en cours : " + Screen.DebugAimingCard);
            Screen.DebugLastKey = "";
            int calls0 = Screen.DebugEndTurnCalls, round0 = View(me).round;
            yield return Key(UnityEngine.InputSystem.Key.E); yield return new WaitForSecondsRealtime(0.5f); Settle();
            // revue16 : les robots finissent aussitôt, les anges jouent et un nouveau tour commence : « endedTurn » est déjà retombé
            bool ended = View(me).endedTurn || View(me).round != round0 || View(me).phase != "Combat" || View(me).over;
            Check(Screen.DebugLastKey == "E : fin du tour" && Screen.DebugEndTurnCalls == calls0 + 1 && ended,
                "lot PO : E finit le tour, une seule fois (« " + Screen.DebugLastKey + " », appels " + (Screen.DebugEndTurnCalls - calls0) + ", tour " + round0 + " → " + View(me).round + ")");
            CombatScreen.KeysOn = keysWere;
            yield return new WaitForSecondsRealtime(1.0f);
        }

        /// <summary>
        /// Lot PG, les Pages du Livre (fil des déblocages, 20 décembre) : les six lieux des événements des pages (laverie et phalene en votes
        /// « heros », les quatre autres en votes « objets »), avec les douze pages ouvertes ; la Collection, pages fermées puis ouvertes ;
        /// l'écran « Une page du Livre s'ouvre » sur la feuille de fin pour une page de cartes, de reliques et d'événements.
        /// Captures ArtDirection/scenes/unity_<id>.png et ArtDirection/pages/unity_*.png.
        /// </summary>
        private static readonly string[] PageEventIds = { "laverie", "photomaton", "atlantide", "phalene", "cercle", "page_blanche" };

        private IEnumerator LotPages(int me)
        {
            const string dir = "../pages/";
            bool full = _c.fullGame;
            // 1) les six lieux, toutes les pages ouvertes
            ArcanaAuthority.PagesOverride = 12; Profile.DebugSetPages(12);
            yield return LotLieux(me, PageEventIds, "photomaton");   // revue18 : la Laverie se vote sur les joueurs, pas de réponse à cliquer
            Check(_c.Authority.Game.Run.Pages == 12, "lot PG : la partie d'essai a ses 12 pages ouvertes (" + _c.Authority.Game.Run.Pages + ")");

            // 2) la Collection : un joueur sans page voit les cartes et reliques des pages fermées ; avec les 12, plus rien de fermé
            Profile.DebugSetPages(0);
            Screen.OpenCollection(2); yield return new WaitForSecondsRealtime(0.8f);
            int lockedCards = Screen.DebugCollectionLocked;
            Check(lockedCards == 3, "lot PG : Collection, onglet Crapaud, sans page : ses 3 cartes de page sont fermées (" + lockedCards + ")");
            Screen.DebugCollectionWheel(99999f); yield return new WaitForSecondsRealtime(0.4f);
            yield return Shot(dir + "unity_collection_crapaud_fermees.png");
            Screen.OpenCollection(7); yield return new WaitForSecondsRealtime(0.8f);
            Check(Screen.DebugCollectionLocked == 9, "lot PG : Collection, reliques, sans page : 9 reliques de page fermées (" + Screen.DebugCollectionLocked + ")");
            Screen.DebugCollectionWheel(99999f); yield return new WaitForSecondsRealtime(0.4f);
            yield return Shot(dir + "unity_collection_reliques_fermees.png");
            Profile.DebugSetPages(12);
            Screen.OpenCollection(2); yield return new WaitForSecondsRealtime(0.8f);
            Check(Screen.DebugCollectionLocked == 0, "lot PG : Collection, avec les 12 pages : plus rien de fermé (" + Screen.DebugCollectionLocked + ")");
            Screen.CloseCollection(); yield return new WaitForSecondsRealtime(0.3f);

            // 3) l'écran de la page gagnée, sur la feuille de fin d'une partie courte
            ArcanaAuthority.PagesOverride = 0; Profile.DebugSetPages(0);
            _c.fullGame = false;
            _c.NewGame(5);
            foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
            bool ended = _c.AdvanceUntil(me, v => v.over, 30000);
            Check(ended, "lot PG : une partie courte arrive à la feuille de fin");
            if (ended)
            {
                var o = View(me).flow.over;
                Debug.Log("[CLIC] lot PG : fin de partie, page gagnée par ce siège : " + o.pageWon + ", pages de la partie : " + o.pagesOpen + ", pages du joueur : " + Profile.Pages);
                foreach (var (n, items) in new[] { (1, 3), (2, 3), (4, 2) })   // une page de chaque sorte : cartes, reliques, événements
                {
                    _c.SelectSeat(me); Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                    yield return new WaitForSecondsRealtime(1.2f);
                    Screen.DebugSkipEndIntro(); Screen.DebugCloseUnlock();
                    Screen.DebugShowPage(n);
                    yield return new WaitForSecondsRealtime(1.6f);
                    Check(Screen.DebugPageOpen && Screen.DebugPageShown == n && Screen.DebugPageItems == items,
                        "lot PG : écran « Une page du Livre s'ouvre », page " + n + " « " + Screen.DebugPageTitle + " » (" + Screen.DebugPageItems + " choses posées, " + items + " attendues)");
                    yield return Move(new Vector2(960f, 1060f));
                    yield return Shot(dir + "unity_page_" + n + ".png");
                    Vector2 cont = Screen.DebugTargetStage("page:continuer");
                    Check(cont.x > -900f, "lot PG : bouton CONTINUER de la page à l'écran (" + cont + ")");
                    yield return Click(cont);
                    yield return new WaitForSecondsRealtime(0.6f);
                    Check(!Screen.DebugPageOpen, "lot PG : CONTINUER referme la page " + n);
                }
                yield return Shot(dir + "unity_fin_apres_page.png");
            }
            Profile.DebugSetPages(12); ArcanaAuthority.PagesOverride = 0;
            _c.fullGame = full;
            _c.SelectSeat(me);
        }

        private IEnumerator LotHeros(int me)
        {
            _c.NewGame(41);
            foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
            var run = _c.Authority.Game.Run;
            int armSeat = _c.Authority.Players.First(p => p != me);
            run.Party[me].RobotLimb = 1;
            run.Party[armSeat].LostArm = true;
            int serp = Enumerable.Range(0, run.Party.Count).FirstOrDefault(i => run.Party[i].ClassId == "serpent");
            int hib = Enumerable.Range(0, run.Party.Count).FirstOrDefault(i => run.Party[i].ClassId == "hibou");
            var ovni = new List<string> { "rayon_laser", "sonde", "implant", "rayon_tracteur", "signal_ovni" }.Where(id => run.Catalog.Cards.ContainsKey(id)).ToList();
            // la carte de l'ovni : sur le Serpent, tout son deck de départ en copies, pour qu'elle sorte sûrement à la première main
            foreach (string id in ovni) for (int k = 0; k < 3; k++) run.Party[serp].Deck.Add(new Deck.Rules.Arcana.CardInst { Def = run.Catalog.Cards[id] });
            bool ok = _c.AdvanceUntil(me, v => v.phase == "Combat" && !v.over && v.hand.Count > 0 && !v.endedTurn, 4000);
            if (!ok) { Check(false, "lot H : un combat arrive"); yield break; }
            _c.SelectSeat(armSeat); _c.SelectSeat(me);
            Settle(); yield return new WaitForSecondsRealtime(1.5f); Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(1.0f);
            long bytes = Screen.DebugRobotFlipBytes(out int nRobot);
            Debug.Log("[CLIC] planches robot chargées : " + nRobot + ", " + (bytes / 1024f / 1024f).ToString("0.0") + " Mo ; mémoire totale réservée " + (UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() / 1024f / 1024f).ToString("0") + " Mo, textures " + (UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver() / 1024f / 1024f).ToString("0") + " Mo (pilote graphique)");
            Check(Screen.DebugRobotCards > 0, "le héros enlevé par l'ovni a sa carte au membre robot (" + Screen.DebugRobotCards + " cartes robot dessinées)");
            yield return Shot("../grande-carte/unity_heros_robot.png");
            _c.SelectSeat(armSeat);
            Settle(); yield return new WaitForSecondsRealtime(1.5f); Settle(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(0.5f);
            Check(View(armSeat).flow.seats.Any(s => s.player == armSeat && s.lostArm), "le héros au bras donné est marqué (bras donné, carte déchirée)");
            yield return Shot("../grande-carte/unity_heros_bras.png");
            foreach (int s in new[] { hib, serp })
            {
                _c.SelectSeat(s);
                Settle(); yield return new WaitForSecondsRealtime(1.5f); Settle(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(0.5f);
                PlayerView hv = View(s);
                Debug.Log("[CLIC] main de " + run.Party[s].ClassId + " : " + string.Join(", ", hv.hand.Select(c => c.name)));
                yield return Shot("../mains/unity_main_" + run.Party[s].ClassId + ".png");
            }
            Check(View(serp).hand.Any(c => ovni.Contains(c.cardId)), "une carte de l'ovni est dans la main du Serpent");
            _c.SelectSeat(me);
        }

        /// <summary>
        /// Lot I (demandes de Loïc du 11 décembre au soir : « on ne comprend pas ce que va faire le boss, on ne peut pas passer la souris
        /// dessus », « un cœur avec le portrait de celui qu'il choisit ») : chaque intention d'ange s'explique au survol, les coups propres
        /// à un ange ont leur dessin, le Hibou voit les intentions cachées, et l'ange qui a choisi un héros le montre (médaillon sur l'ange,
        /// jeton sur le héros). Captures ArtDirection/intentions/unity_*.png.
        /// </summary>
        private IEnumerator LotIntentions(int me)
        {
            const string dir = "../intentions/";
            bool bots = _c.botsForOtherSeats, full = _c.fullGame;
            _c.fullGame = false;
            // 1) les images
            var pieces = new List<string> { "lien_coeur_fond", "lien_coeur_trait", "lien_rond_fond", "lien_rond_trait", "picto_miroir", "picto_echo",
                "picto_attend", "picto_ecluse", "picto_projecteur", "picto_tampon", "picto_rature", "picto_braise", "picto_appel", "picto_index" };
            foreach (string h in new[] { "rat", "crapaud", "hibou", "serpent", "poisson", "chien" }) { pieces.Add("lien_coeur_" + h); pieces.Add("lien_rond_" + h); }
            var lost = pieces.Where(n => Resources.Load<Sprite>("Ui/" + n) == null).ToList();
            Check(lost.Count == 0, "lot I : les " + pieces.Count + " dessins (médaillons, signes, coups) se chargent" + (lost.Count > 0 ? " (manquent : " + string.Join(", ", lost) + ")" : ""));

            // 2) un combat : chaque intention a sa zone de survol et sa phrase
            bool shown = false;
            foreach (int seed in new[] { 3, 5, 11, 13, 21 })
            {
                _c.NewGame(seed);
                foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                if (!_c.AdvanceUntil(me, v => v.phase == "Combat" && !v.over && v.flow?.combat != null && v.flow.combat.foes.Count(f => f.alive && f.intents.Count > 0) >= 2, 4000)) continue;
                yield return IntentSettle(me);
                shown = true;
                break;
            }
            Check(shown, "lot I : un combat avec au moins deux anges");
            if (!shown) { _c.botsForOtherSeats = bots; _c.fullGame = full; yield break; }
            var c = View(me).flow.combat;
            int want = c.foes.Where(f => f.alive).Sum(f => f.intents.Count);
            Check(want > 0 && Screen.DebugIntentTips == want, "chaque intention a sa zone de survol (" + Screen.DebugIntentTips + " pour " + want + " intentions)");
            Check(Screen.DebugIntentNoHelp == 0 && c.foes.Where(f => f.alive).SelectMany(f => f.intents).All(i => i.title.Length > 0 && i.help.Length > 20),
                "chaque intention a un titre et une phrase écrits par les règles (sans phrase : " + Screen.DebugIntentNoHelp + ")");
            foreach (var foe in c.foes.Where(f => f.alive)) foreach (var it in foe.intents) Debug.Log("[CLIC] intention de " + foe.name + " : « " + it.title + " » " + it.help);
            yield return Move(Screen.DebugIntentTipPos);
            yield return new WaitForSecondsRealtime(0.6f);
            Check(Screen.DebugTipBoxes > 0, "la souris sur une intention ouvre sa bulle (« " + Screen.DebugIntentTipTitle + " » : " + Screen.DebugIntentTipText + ")");
            yield return Shot(dir + "unity_intention_bulle.png");
            yield return Move(new Vector2(960f, 560f));
            yield return new WaitForSecondsRealtime(0.3f);

            // l'avis « Atout piégé » (fil des cartes du 11 déc.) : la bande sous la barre du haut ne cache ni les bulles des anges ni la liste des héros
            Screen.DebugShowTrap("La carte « Les Vases communicants » était piégée : elle ne fait rien, et chaque héros perd 6 PV. Elle est saine, maintenant.");
            yield return new WaitForSecondsRealtime(0.5f);
            Rect trap = Screen.DebugShowTrap("La carte « Les Vases communicants » était piégée : elle ne fait rien, et chaque héros perd 6 PV. Elle est saine, maintenant.");
            yield return new WaitForSecondsRealtime(0.6f);
            Check(Screen.DebugTrapNotice.Length > 0 && trap.width > 0, "l'avis « Atout piégé » s'affiche (bande de " + (int)trap.width + " x " + (int)trap.height + " à y " + (int)trap.y + ")");
            Check(trap.yMax <= Screen.DebugIntentTop, "la bande « Atout piégé » s'arrête au-dessus des bulles des anges (bas " + (int)trap.yMax + ", bulles à " + (int)Screen.DebugIntentTop + ")");
            yield return Shot(dir + "unity_atout_piege.png");

            // un allié à terre n'est plus proposé comme cible d'une carte « un autre héros » (fil des cartes du 11 déc.)
            {
                var gk = _c.Authority.Game.Combat;
                var mine = me < gk.Heroes.Count ? gk.Heroes[me] : gk.Heroes[0];
                var down = gk.Heroes.FirstOrDefault(x => x != mine && x.Alive);
                if (down != null && _c.Authority.Game.Run.Catalog.Cards.ContainsKey("vases"))
                {
                    int hp0 = down.Hp;
                    mine.Hand.Add(new Deck.Rules.Arcana.CardInst { Def = _c.Authority.Game.Run.Catalog.Cards["vases"] });
                    down.Hp = 0;
                    _c.SelectSeat(me); yield return new WaitForSecondsRealtime(0.6f);
                    var vc = View(me).hand.LastOrDefault(x => x.cardId == "vases");
                    Check(vc != null && !vc.validTargets.Contains(down.Id) && vc.validTargets.Count > 0, "Les Vases communicants : " + down.Name + " à terre n'est pas proposé (cibles : " + (vc == null ? "carte absente" : string.Join(", ", vc.validTargets)) + ")");
                    yield return Shot(dir + "unity_allie_tombe.png");
                    down.Hp = hp0; mine.Hand.RemoveAt(mine.Hand.Count - 1);
                    _c.SelectSeat(me); yield return new WaitForSecondsRealtime(0.4f);
                }
            }

            // 3) le héros choisi : les quatre dessins, posés d'office sur ce combat (les vrais dépendent de l'ange rencontré)
            foreach (string kind in new[] { "coeur", "miroir", "regard", "echo" })
            {
                var who = kind == "coeur" ? c.heroes.Where(h => h.alive).ToList() : c.heroes.Where(h => h.alive).Take(1).ToList();
                foreach (var h in who)
                {
                    Screen.DebugBondKind = kind; Screen.DebugBondHero = h.id;
                    _c.SelectSeat(me);
                    yield return new WaitForSecondsRealtime(0.5f);
                    int foes = View(me).flow.combat.foes.Count(f => f.alive && !CombatScreen.IsHand(f.foeId));
                    Check(Screen.DebugBondMedals == foes && Screen.DebugBondTokens >= 1 && Screen.DebugBondOverlaps == 0,
                        "« " + kind + " » sur " + h.name + " : " + Screen.DebugBondMedals + " médaillon(s) pour " + foes + " ange(s), " + Screen.DebugBondTokens + " jeton(s), " + Screen.DebugBondOverlaps + " sur la carte d'un voisin");
                    yield return Shot(dir + "unity_lien_" + kind + "_" + (h.classId ?? "").ToLowerInvariant() + ".png");
                }
                // la souris sur le médaillon, puis sur le jeton : la bulle
                yield return Move(Screen.DebugBondMedalRect.center);
                yield return new WaitForSecondsRealtime(0.6f);
                Check(Screen.DebugTipBoxes > 0, "« " + kind + " » : la souris sur le médaillon de l'ange ouvre une bulle");
                yield return Shot(dir + "unity_lien_" + kind + "_bulle_ange.png");
                yield return Move(Screen.DebugBondTokenRect.center);
                yield return new WaitForSecondsRealtime(0.6f);
                Check(Screen.DebugTipBoxes > 0, "« " + kind + " » : la souris sur le jeton du héros ouvre une bulle");
                yield return Shot(dir + "unity_lien_" + kind + "_bulle_heros.png");
                yield return Move(new Vector2(960f, 560f));
            }
            Screen.DebugBondKind = ""; Screen.DebugBondHero = -1;
            _c.SelectSeat(me);
            yield return new WaitForSecondsRealtime(0.3f);

            // 4) pour de vrai : une partie où la règle d'un ange désigne un héros ; puis l'Amoureux et son préféré, si on le croise
            foreach (string kind in new[] { "", "coeur" })
            {
                bool real = false;
                foreach (int seed in new[] { 3, 5, 11, 13, 21, 29, 34, 42 })
                {
                    _c.NewGame(seed);
                    foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                    if (!_c.AdvanceUntil(me, v => v.phase == "Combat" && !v.over && v.flow?.combat != null && v.flow.combat.foes.Any(f => f.alive && f.linkHero >= 0 && (kind.Length == 0 || f.link == kind)), kind.Length == 0 ? 8000 : 20000)) continue;
                    yield return IntentSettle(me);
                    real = true;
                    break;
                }
                if (!real) { if (kind.Length == 0) Check(false, "une partie où un ange désigne un héros"); else Debug.Log("[CLIC] (pas d'Amoureux avec son préféré dans ces 8 parties)"); continue; }
                var k = View(me).flow.combat;
                var linked = k.foes.First(f => f.alive && f.linkHero >= 0 && (kind.Length == 0 || f.link == kind));
                Check(Screen.DebugBondMedals >= 1 && Screen.DebugBondTokens >= 1 && Screen.DebugBondOverlaps == 0 && linked.linkText.Length > 20,
                    (kind.Length == 0 ? "en partie" : "l'Amoureux") + " : " + Screen.DebugBondLine + " (" + Screen.DebugBondMedals + " médaillon(s), " + Screen.DebugBondTokens + " jeton(s), " + Screen.DebugBondOverlaps + " sur un voisin) ; bulle : « " + linked.linkTitle + " » " + linked.linkText);
                yield return Shot(dir + (kind.Length == 0 ? "unity_lien_en_partie.png" : "unity_amoureux_prefere.png"));
                yield return Move(Screen.DebugBondMedalRect.center);
                yield return new WaitForSecondsRealtime(0.6f);
                yield return Shot(dir + (kind.Length == 0 ? "unity_lien_en_partie_bulle.png" : "unity_amoureux_prefere_bulle.png"));
                yield return Move(new Vector2(960f, 560f));
            }

            // 5) un coup propre à un ange (écluse, projecteur, tampon, rature, braise, renfort, repos…) a son dessin, plus un « ? »
            bool own = false;
            foreach (int seed in new[] { 3, 5, 11, 13, 21, 29 })
            {
                _c.NewGame(seed);
                foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                if (!_c.AdvanceUntil(me, v => v.phase == "Combat" && !v.over && v.flow?.combat != null && v.flow.combat.foes.Any(f => f.alive && f.intents.Any(i => i.picto.Length > 0 && !(i.hidden && i.text == "?"))), 12000)) continue;
                yield return IntentSettle(me);
                own = true;
                break;
            }
            if (!own) Debug.Log("[CLIC] (aucun coup propre à un ange dans ces 6 parties)");
            else
            {
                var it = View(me).flow.combat.foes.Where(f => f.alive).SelectMany(f => f.intents).First(i => i.picto.Length > 0 && !(i.hidden && i.text == "?"));
                Check(Screen.DebugIntentPictos.Contains("picto_" + it.picto), "le coup « " + it.title + " » a son dessin (picto_" + it.picto + ") au lieu d'un « ? » ; dessins à l'écran : " + string.Join(", ", Screen.DebugIntentPictos));
                yield return Move(Screen.DebugIntentTipPos);
                yield return new WaitForSecondsRealtime(0.6f);
                yield return Shot(dir + "unity_intention_coup_propre.png");
                yield return Move(new Vector2(960f, 560f));
            }

            // 6) l'Œil de Nuit : le Hibou voit les intentions cachées (vrai dessin, petit œil) ; les autres voient un « ? » qui s'explique
            bool veil = false;
            foreach (int seed in new[] { 3, 5, 11, 13, 21, 29 })
            {
                _c.NewGame(seed);
                foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                int owl = -1;
                foreach (int p in _c.Authority.Players) if ((View(p).flow?.classId ?? "") == "hibou") owl = p;
                if (owl < 0) continue;
                if (!_c.AdvanceUntil(owl, v => v.phase == "Combat" && !v.over && v.flow?.combat != null && v.flow.combat.heroes.Any(h => h.id == v.flow.combat.myHero && h.alive) && v.flow.combat.foes.Any(f => f.alive && f.intents.Any(i => i.hidden && i.text != "?")), 12000)) continue;
                yield return IntentSettle(owl);
                veil = true;
                Check(Screen.DebugIntentSeen >= 1, "le Hibou voit l'intention cachée (" + Screen.DebugIntentSeen + " avec le petit œil ; dessins : " + string.Join(", ", Screen.DebugIntentPictos) + ")");
                yield return Shot(dir + "unity_intention_cachee_hibou.png");
                int other = _c.Authority.Players.First(p => p != owl);
                yield return IntentSettle(other);
                Check(Screen.DebugIntentSeen == 0 && Screen.DebugIntentPictos.Contains("picto_inconnu"), "un autre héros ne voit qu'un « ? » (dessins : " + string.Join(", ", Screen.DebugIntentPictos) + ")");
                yield return Move(Screen.DebugIntentTipPos);
                yield return new WaitForSecondsRealtime(0.6f);
                yield return Shot(dir + "unity_intention_cachee_autre.png");
                yield return Move(new Vector2(960f, 560f));
                break;
            }
            if (!veil) Debug.Log("[CLIC] (aucune intention cachée vue par le Hibou dans ces 6 parties)");
            _c.SelectSeat(me);
            _c.botsForOtherSeats = bots; _c.fullGame = full;
        }

        /// <summary>Lot I : l'écran repart propre sur ce siège (la partie a sauté d'un combat à l'autre sans rien montrer).</summary>
        private IEnumerator IntentSettle(int seat)
        {
            int otherSeat = _c.Authority.Players.First(p => p != seat);
            _c.SelectSeat(otherSeat); _c.SelectSeat(seat);
            Settle(); yield return new WaitForSecondsRealtime(1.2f);
            Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
            yield return new WaitForSecondsRealtime(1.5f);
            for (float w = 0f; Screen.DebugAbductionOpen && w < 8f; w += 0.2f) yield return new WaitForSecondsRealtime(0.2f); // l'Enlèvement passe par-dessus tout
        }

        /// <summary>
        /// Lot ENL (sur demande seulement : « -deck-click-lots ENL ») : une courte vidéo de la scène de l'Enlèvement pour Loïc (11 déc.).
        /// Images de la fenêtre réduites à 960 x 540 (ArtDirection/apercus/enlevement/img_000.jpg…), l'heure de chacune (temps.txt,
        /// en secondes depuis la première) et le son qui sort du jeu au même moment (son.wav). Le fil prototype en fait un MP4.
        /// </summary>
        private IEnumerator LotApercuEnlevement(int me)
        {
            _c.NewGame(47);
            foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
            int other = _c.Authority.Players.First(p => p != me);
            _c.SelectSeat(other); _c.SelectSeat(me);
            Settle(); yield return new WaitForSecondsRealtime(1.5f); Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(1.0f);
            string dir = Path.Combine(_dir, "../apercus/enlevement");
            Directory.CreateDirectory(dir);
            foreach (string old in Directory.GetFiles(dir)) File.Delete(old);
            AudioListener ear = FindObjectOfType<AudioListener>();
            AudioTap tap = null;
            if (ear != null) { tap = ear.GetComponent<AudioTap>(); if (tap == null) tap = ear.gameObject.AddComponent<AudioTap>(); }
            // « Linear » : la capture est déjà en couleurs d'écran ; sans ça elles sont éclaircies une 2e fois (nuit grise au lieu de noire)
            var small = new RenderTexture(960, 540, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var img = new Texture2D(960, 540, TextureFormat.RGB24, false);
            var times = new List<string>();
            int n = 0, n0 = Screen.DebugAbductions;
            bool started = false;
            float closedAt = -1f;
            yield return new WaitForEndOfFrame();
            float t0 = Time.realtimeSinceStartup;
            if (tap != null) tap.Begin();
            while (Time.realtimeSinceStartup - t0 < 14f)
            {
                float t = Time.realtimeSinceStartup - t0;
                if (!started && t > 0.6f) { Screen.DebugAbduction(other, 1); started = true; } // une demi-seconde de l'écran avant
                if (started && closedAt < 0f && t > 1.5f && !Screen.DebugAbductionOpen) closedAt = t;
                if (closedAt >= 0f && t > closedAt + 0.8f) break;                             // et un peu après
                Texture2D full = ScreenCapture.CaptureScreenshotAsTexture();
                Graphics.Blit(full, small);
                RenderTexture was = RenderTexture.active; RenderTexture.active = small;
                img.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); img.Apply();
                RenderTexture.active = was;
                Destroy(full);
                File.WriteAllBytes(Path.Combine(dir, "img_" + n.ToString("000") + ".jpg"), img.EncodeToJPG(88));
                times.Add(t.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture));
                n++;
                yield return new WaitForEndOfFrame();
            }
            float end = Time.realtimeSinceStartup - t0;
            if (tap != null) tap.End();
            float sound = tap != null ? tap.Save(Path.Combine(dir, "son.wav")) : 0f;
            File.WriteAllLines(Path.Combine(dir, "temps.txt"), times);
            Destroy(img); small.Release(); Destroy(small);
            Debug.Log("[CLIC] lot ENL : " + n + " images en " + end.ToString("0.0") + " s (" + (n / Mathf.Max(0.1f, end)).ToString("0") + " par seconde), son " + sound.ToString("0.0") + " s, dossier " + Path.GetFullPath(dir));
            Check(Screen.DebugAbductions == n0 + 1 && n > 30 && closedAt > 0f, "aperçu de l'Enlèvement enregistré (" + n + " images, scène refermée à " + closedAt.ToString("0.0") + " s)");
            Check(tap != null && sound > end - 1f, "le son de l'aperçu est enregistré (" + sound.ToString("0.0") + " s)");
        }

        /// <summary>
        /// Lot E, l'Enlèvement à l'écran : la scène (soucoupe, rayon, la carte qui monte et retombe avec son membre en fer-blanc),
        /// d'abord jouée seule, puis par le vrai événement. Captures ArtDirection/grande-carte/unity_enlevement_1..3.png.
        /// </summary>
        private IEnumerator LotEnlevement(int me)
        {
            _c.NewGame(47);
            foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
            int other = _c.Authority.Players.First(p => p != me);
            _c.SelectSeat(other); _c.SelectSeat(me);
            Settle(); yield return new WaitForSecondsRealtime(1.5f); Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(0.5f);
            int n0 = Screen.DebugAbductions;
            Screen.DebugAbduction(other, 1);
            yield return new WaitForSecondsRealtime(1.7f);
            Check(Screen.DebugAbductions == n0 + 1 && Screen.DebugAbductionOpen, "la scène de l'Enlèvement se joue (planche du retour : « " + Screen.DebugAbductionSheet + " »)");
            Check(Screen.DebugAbductionSheet.Contains("_robot"), "le héros revient sur sa planche au membre en fer-blanc (« " + Screen.DebugAbductionSheet + " »)");
            yield return Shot("../grande-carte/unity_enlevement_1.png"); // la carte monte dans le rayon
            yield return new WaitForSecondsRealtime(2.2f);
            yield return Shot("../grande-carte/unity_enlevement_2.png"); // il est retombé, la phrase est écrite
            Debug.Log("[CLIC] phrase de l'Enlèvement : " + Screen.DebugAbductionLine);
            yield return new WaitForSecondsRealtime(2.4f);
            Check(!Screen.DebugAbductionOpen, "la scène de l'Enlèvement se referme toute seule");
            // vu par celui qui est enlevé : « La soucoupe t'emporte. »
            Screen.DebugAbduction(me, 2);
            yield return new WaitForSecondsRealtime(3.9f);
            yield return Shot("../grande-carte/unity_enlevement_3.png");
            Check(Screen.DebugAbductionLine.StartsWith("Tu reviens"), "vu par l'enlevé, la phrase lui parle (« " + Screen.DebugAbductionLine + " »)");
            yield return new WaitForSecondsRealtime(2.2f);
            // le Poisson et le Chien enlevés reviennent eux aussi avec un membre en fer-blanc (planches du 9 décembre ; -deck-tout-debloque)
            foreach (string want in new[] { "poisson", "chien" })
            {
                int seedW = -1, seatW = -1;
                bool req0 = GameLaunch.Requested; string cls0 = GameLaunch.ClassId;
                GameLaunch.Requested = true; GameLaunch.ClassId = want; // la table du héros choisi : le Poisson ou le Chien prend la place du Serpent
                for (int s = 1; s < 20 && seedW < 0; s++)
                {
                    _c.NewGame(s);
                    int pw = _c.Authority.Players.FirstOrDefault(p => View(p).className == want);
                    if (View(pw).className == want) { seedW = s; seatW = pw; }
                }
                GameLaunch.Requested = req0; GameLaunch.ClassId = cls0;
                if (seedW < 0) { Debug.Log("[CLIC] lot E : pas de " + want + " à la table (héros pas débloqués ?)"); continue; }
                foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                _c.SelectSeat(me); Settle(); yield return new WaitForSecondsRealtime(1.5f); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                for (int limb = 0; limb < (want == "chien" ? 4 : 1); limb++)
                {
                    Screen.DebugAbduction(seatW, limb);
                    yield return new WaitForSecondsRealtime(1.7f);
                    Check(Screen.DebugAbductionSheet.Contains("_robot") && Screen.DebugAbductionSheet.Contains(want), "le " + want + " enlevé revient en fer-blanc (membre " + limb + ", « " + Screen.DebugAbductionSheet + " »)");
                    yield return new WaitForSecondsRealtime(2.2f);
                    string named = want == "chien" ? "Chien" : "Poisson";
                    Check(seatW == me ? Screen.DebugAbductionLine.StartsWith("Tu ") : Screen.DebugAbductionLine.Contains(named), "la phrase nomme le bon héros (« " + Screen.DebugAbductionLine + " »)");
                    yield return Shot("../grande-carte/unity_enlevement_" + want + "_" + limb + ".png");
                    for (float w = 0f; Screen.DebugAbductionOpen && w < 8f; w += 0.2f) yield return new WaitForSecondsRealtime(0.2f);
                }
            }
            // le vrai événement : l'ovni passe, la table vote, la scène doit partir d'elle-même
            int n1 = Screen.DebugAbductions;
            Debug.Log("[CLIC] lot E : avant l'événement, phase " + (View(me).hasFlow ? ((Deck.Rules.Flow.FlowPhase)View(me).flow.phase).ToString() : View(me).phase));
            // le Bagage refuse les événements : on avance d'abord jusqu'à une phase hors Bagage et hors combat
            _c.AdvanceUntil(me, v => v.hasFlow && v.flow.phase != (int)Deck.Rules.Flow.FlowPhase.Bag && v.phase != "Combat", 2000);
            // et derrière elle, le message des cartes qui changent (Loïc, 22 décembre : « il faut que ça montre absolument les cartes »)
            Screen.DebugDismissNotice(); CombatScreen.UpgradesForce = true; yield return null; yield return null;
            _c.Authority.Game.ForceEvent("enlevement");
            Debug.Log("[CLIC] lot E : après ForceEvent, phase " + (View(me).hasFlow ? ((Deck.Rules.Flow.FlowPhase)View(me).flow.phase).ToString() : View(me).phase));
            bool taken = _c.AdvanceUntil(me, v => v.hasFlow && v.flow != null && v.flow.seats.Any(s => s.robotLimb >= 0), 600);
            Debug.Log("[CLIC] lot E : après la marche, phase " + (View(me).hasFlow ? ((Deck.Rules.Flow.FlowPhase)View(me).flow.phase).ToString() : View(me).phase) + ", fin " + _c.Over + ", membres " + string.Join(",", View(me).flow.seats.Select(s => s.robotLimb)) + ", événement « " + (View(me).flow.evt != null ? View(me).flow.evt.id : "?") + " »");
            Check(taken, "le vrai événement « L'Enlèvement » : un héros revient avec un membre en fer-blanc");
            yield return new WaitForSecondsRealtime(1.2f);
            Check(Screen.DebugAbductions > n1, "la scène part d'elle-même après le vote de l'Enlèvement (" + (Screen.DebugAbductions - n1) + " scène)");
            yield return new WaitForSecondsRealtime(5.5f);
            // le compte rendu d'abord ; une fois lu, le message s'ouvre tout seul, et « suite » passe au suivant
            for (int page = 0; page < 8; page++)
            {
                for (float w = 0f; Screen.DebugUpgradeTitle == "" && w < 4f; w += 0.2f)
                {
                    Screen.DebugCloseMemory();
                    if (Screen.DebugNoticeOpen && Screen.DebugUpgradeTitle == "") Screen.DebugReadNotice();
                    yield return new WaitForSecondsRealtime(0.2f);
                }
                if (Screen.DebugUpgradeTitle == "") { Check(page > 0, "après l'Enlèvement, le message des cartes s'ouvre tout seul (" + page + " messages lus, " + View(me).flow.upgrades.Count + " attendus)"); break; }
                yield return new WaitForSecondsRealtime(0.4f);
                Check(Screen.DebugUpgradeTitle == "L'Enlèvement" && Screen.DebugChanges > 0, "message « " + Screen.DebugUpgradeTitle + " » : " + Screen.DebugChanges + " cartes montrées");
                yield return Shot("../avis/unity_avis_enlevement_" + (page + 1) + ".png");
                Screen.DebugReadNotice(); yield return new WaitForSecondsRealtime(0.2f);
            }
            CombatScreen.UpgradesForce = false; Screen.DebugDismissNotice();
            Settle();
        }

        /// <summary>
        /// Lot B, Les Backrooms (événement rare, 10 décembre) : la carte jaune et ses trois portes, le ruban « MICROS COUPÉS », le bouton du possédé,
        /// puis le résultat (deux héros se retrouvent et boivent, deux se perdent) et la pastille « DÉJÀ-VU » au combat suivant.
        /// Sur demande seulement (-lots B). Captures ArtDirection/backrooms/unity_backrooms_*.png.
        /// </summary>
        // lot B : les deux premiers sièges prennent la même porte, les deux autres chacun la sienne
        private static int DoorOf(int seat) => seat < 2 ? 0 : seat - 1;
        private void Vote(int seat) { _c.SelectSeat(seat); _c.Submit(PlayerIntent.Flow(seat, Deck.Rules.Flow.IntentKind.VoteEvent, DoorOf(seat), -1, -1)); }

        private IEnumerator LotBackrooms(int me)
        {
            _c.NewGame(43);
            // les robots attendent : sinon ils choisissent une porte au hasard avant les votes posés plus bas, et ceux-ci sont refusés
            bool botsB = _c.botsForOtherSeats; _c.botsForOtherSeats = false;
            foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
            var game = _c.Authority.Game; var run = game.Run;
            int n = run.Party.Count;
            // le Bagage refuse les événements : on avance d'abord jusqu'à une phase hors Bagage et hors combat
            _c.AdvanceUntil(me, v => v.hasFlow && v.flow.phase != (int)Deck.Rules.Flow.FlowPhase.Bag && v.phase != "Combat", 2000);
            run.Catalog.Balance.BackroomsMishapPercent = 0;   // pas de bouteilles vides par accident dans cet essai
            int[] hp0 = new int[n];
            for (int i = 0; i < n; i++) { run.Party[i].Hp = Mathf.Max(1, run.Party[i].Hp - 25); hp0[i] = run.Party[i].Hp; }
            game.ForceEvent("backrooms");
            int other = _c.Authority.Players.First(p => p != me);
            _c.SelectSeat(other); _c.SelectSeat(me);
            Settle(); yield return new WaitForSecondsRealtime(1.5f); Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(0.5f);
            // le grand message du début (coupé d'habitude pendant les essais) : il cache les portes, un vrai clic le referme, et il ne revient pas
            CombatScreen.SilenceForce = true;
            _c.SelectSeat(other); _c.SelectSeat(me); Settle(); yield return new WaitForSecondsRealtime(0.5f);
            Check(Screen.DebugSilencePopup, "le message « COUPEZ VOS MICROS » ouvre l'événement");
            yield return Shot("../backrooms/unity_backrooms_micros.png");
            yield return Click(Screen.DebugTargetStage("silence:ok")); yield return new WaitForSecondsRealtime(0.5f);
            _c.SelectSeat(other); _c.SelectSeat(me); Settle();
            Check(!Screen.DebugSilencePopup, "« MON MICRO EST COUPÉ » referme le message, et il ne revient pas");
            CombatScreen.SilenceForce = false; Settle();
            Check(Screen.DebugShout == "COUPEZ VOS MICROS", "la consigne reste en rouge au-dessus de la règle (« " + Screen.DebugShout + " »)");
            var e = View(me).flow.evt;
            Check(e != null && e.id == "backrooms" && e.doors && e.options.Count == 3, "Les Backrooms : l'événement est ouvert, avec ses trois portes (« " + (e != null ? e.id : "?") + " », " + (e != null ? e.options.Count : 0) + " portes)");
            Check(Screen.DebugSilenceRibbon, "le ruban « MICROS COUPÉS » est à l'écran");
            Check(Screen.DebugBackroomsRoom && Screen.DebugBackroomsDoors == 3, "tout l'écran est la pièce jaune, avec trois portes à cliquer (" + Screen.DebugBackroomsDoors + " portes)");
            Check(!View(me).flow.voiceChat, "le vocal du jeu reste fermé pendant les Backrooms");
            var orders = _c.Authority.Players.Select(p => string.Join("", View(p).flow.evt.options.Select(o => o.index))).ToList();
            Debug.Log("[CLIC] lot B : ordre des portes par siège : " + string.Join(" / ", orders));
            yield return Shot("../backrooms/unity_backrooms_portes.png");
            Check(MusicPlayer.CurrentKey == "backrooms" && MusicPlayer.Audible, "son : les Backrooms ont leur fond sonore (« " + MusicPlayer.CurrentKey + " », audible " + MusicPlayer.Audible + ")");
            // chez le possédé : son bouton discret, sous la carte
            int poss = run.Possessed;
            if (poss >= 0)
            {
                _c.SelectSeat(poss); Settle(); yield return new WaitForSecondsRealtime(0.8f); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                Check(View(poss).flow.evt.canSpoil && View(poss).flow.evt.spoilLabel.Length > 0, "le possédé a son bouton « j'ai tout bu avant » (« " + View(poss).flow.evt.spoilLabel + " »)");
                Check(_c.Authority.Players.Where(p => p != poss).All(p => !View(p).flow.evt.canSpoil), "personne d'autre n'a ce bouton");
                yield return Shot("../backrooms/unity_backrooms_possede.png");
                // la bulle « gâcher » de Salem, à sa place sur cet écran (le possédé a son bouton : canSpoil)
                yield return GuideOverlay("possede_gacher", "possede_gacher");
                _c.SelectSeat(me); Settle();
            }
            // les deux premiers sièges prennent la même porte, les deux autres chacun la sienne
            // (Submit parle toujours pour le siège affiché : on change de siège avant chaque vote, sinon les quatre votes étaient ceux du même joueur
            // et l'événement ne se terminait jamais)
            Vote(me);
            Settle(); yield return new WaitForSecondsRealtime(0.6f);
            Check(View(me).flow.evt != null && View(me).flow.evt.stage == 0 && View(me).flow.evt.myVote == DoorOf(me), "ma porte est prise, on attend les autres (vote " + View(me).flow.evt?.myVote + ")");
            // le néon cassé et l'œil vivent : sur 12 s d'horloge, chacun passe par tous ses états
            var neonSeen = new HashSet<int>(); var eyeSeen = new HashSet<int>();
            for (float t = 0f; t < 12f; t += 0.02f) { neonSeen.Add(CombatScreen.BackroomNeon(t)); eyeSeen.Add(CombatScreen.BackroomEye(t)); }
            Check(neonSeen.Count == 3 && eyeSeen.Count == 4, "le néon cassé s'éteint et se rallume, l'œil se ferme et s'éteint (" + neonSeen.Count + " états du néon, " + eyeSeen.Count + " de l'œil)");
            yield return Shot("../backrooms/unity_backrooms_ma_porte.png");
            foreach (int p in _c.Authority.Players.Where(p => p != me)) Vote(p);
            _c.botsForOtherSeats = botsB; // tous ont voté : les robots reprennent la main
            _c.SelectSeat(other); _c.SelectSeat(me);
            Debug.Log("[CLIC] lot B : après les votes, étape " + View(me).flow.evt?.stage + ", phase " + View(me).flow.phase + ", mon vote " + View(me).flow.evt?.myVote);
            for (float w = 0f; w < 6f && View(me).flow.seats.All(s => s.dejaVu == 0); w += 0.3f) { Settle(); yield return new WaitForSecondsRealtime(0.3f); }
            var seats = View(me).flow.seats;
            Check(n < 4 || (seats[0].dejaVu == 0 && seats[1].dejaVu == 0 && seats[2].dejaVu > 0 && seats[3].dejaVu > 0), "ceux qui se sont perdus ont « Déjà-vu », les autres non (" + string.Join(",", seats.Select(s => s.dejaVu)) + ")");
            Check(n < 4 || (run.Party[0].Hp > hp0[0] && run.Party[1].Hp > hp0[1] && run.Party[2].Hp == hp0[2] && run.Party[3].Hp == hp0[3]), "ceux qui se sont retrouvés ont bu l'eau d'amande, les autres non (PV " + string.Join(",", run.Party.Select(l => l.Hp)) + ", avant " + string.Join(",", hp0) + ")");
            yield return Shot("../backrooms/unity_backrooms_resultat.png");
            Screen.DebugDismissNotice();
            // au combat suivant : la pastille « DÉJÀ-VU » sous un héros qui s'est perdu
            int lost = Mathf.Min(2, n - 1);
            bool ok = _c.AdvanceUntil(lost, v => v.phase == "Combat" && !v.over && v.hand.Count > 0 && !v.endedTurn, 4000);
            if (!ok) { Check(false, "lot B : un combat arrive après les Backrooms"); yield break; }
            yield return Move(new Vector2(1400f, 160f));
            _c.SelectSeat(other == lost ? me : other); _c.SelectSeat(lost);
            Settle(); yield return new WaitForSecondsRealtime(1.5f); Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(1.0f);
            Check(Screen.DebugStateLine.Contains("DÉJÀ-VU"), "la pastille « DÉJÀ-VU » est sous le héros qui s'est perdu (états à l'écran : « " + Screen.DebugStateLine + " »)");
            yield return Shot("../backrooms/unity_backrooms_deja_vu.png");
            Settle();
        }

        private static readonly string[] MiniSons = { "mini_entree", "mini_cri", "mini_lettre", "mini_souffle", "mini_pierre", "mini_cri_pierre", "mini_neige", "mini_rideau", "mini_gratte", "mini_flash",
            "mini_bande", "mini_saut", "mini_telephone", "mini_decroche", "mini_voix", "mini_noir", "mini_lumiere", "mini_projecteur", "mini_sirene", "mini_alerte", "mini_cactus", "mini_pas",
            "mini_boite", "mini_souffle_radio", "mini_touche", "mini_alarme", "mini_radio_top", "mini_radio_bip", "mini_porte_forte", "mini_point", "mini_gros_bouton", "mini_photo", "mini_mue", "mini_foule_oh", "mini_foule_hou", "mini_discours",
            "mini_chambre_vacille", "mini_chambre_double", "mini_chambre_rideau", "mini_chambre_juste", "mini_chambre_faux", "mini_chambre_ouvre",
            "mini_champ_meuh", "mini_champ_froisse", "mini_champ_polaroid", "mini_champ_prete", "mini_champ_gaffe", "mini_champ_galop", "mini_champ_fuite",
            "mini_etables_tourne", "mini_etables_machoire", "mini_etables_clac", "mini_etables_rate", "mini_etables_tard", "mini_etables_tablette", "mini_etables_alarme", "mini_etables_vague", "mini_etables_goutte", "mini_etables_lessive", "mini_etables_iris", "mini_etables_bong",
            "mini_machin_treuil", "mini_machin_papier", "mini_machin_jeton", "mini_machin_chauffe", "mini_machin_pschit", "mini_machin_bond", "mini_machin_bocal", "mini_machin_calme", "mini_machin_noir", "mini_machin_souffle", "mini_machin_the",
            "mini_seau_prise", "mini_seau_jette", "mini_seau_plouf", "mini_seau_coin", "mini_seau_lance", "mini_seau_ouvre", "mini_seau_dents", "mini_seau_mord", "mini_seau_glisse", "mini_seau_sac", "mini_seau_grince", "mini_seau_splaf", "mini_seau_plumes", "mini_seau_porte", "mini_seau_boude",
            "mini_passager_oeuf", "mini_passager_pas", "mini_passager_miaou", "mini_passager_crache", "mini_passager_attrape", "mini_passager_glisse", "mini_passager_ronron", "mini_passager_colle", "mini_passager_decolle", "mini_passager_conduit", "mini_passager_sas", "mini_passager_alarme", "mini_passager_depart",
            "mini_cube_porte", "mini_cube_roule", "mini_cube_oeil", "mini_cube_croix", "mini_cube_froid", "mini_cube_presse", "mini_cube_grille", "mini_cube_salle", "mini_cube_tour", "mini_cube_dehors",
            "mini_bois_crac", "mini_bois_lance", "mini_bois_attrape", "mini_bois_tourne", "mini_bois_tournis", "mini_bois_bouh", "mini_bois_personne", "mini_bois_fuit", "mini_bois_regle", "mini_bois_coin", "mini_bois_rembobine", "mini_bois_derriere", "mini_bois_rec", "mini_bois_stop", "mini_bois_doigts", "mini_bois_craie", "mini_bois_tombe", "mini_bois_neige", "mini_bois_renifle",
            "mini_chaine_pop", "mini_chaine_bouton", "mini_chaine_clac", "mini_chaine_image_0", "mini_chaine_image_1", "mini_chaine_image_2", "mini_chaine_image_3", "mini_chaine_image_4", "mini_chaine_image_5", "mini_chaine_chaise", "mini_chaine_pieds", "mini_chaine_rire", "mini_chaine_peur", "mini_chaine_jus", "mini_chaine_frotte", "mini_chaine_touche", "mini_chaine_souffle", "mini_chaine_main", "mini_chaine_eteint", "mini_chaine_sautille", "mini_chaine_avale",
            "mini_tricycle_tapis", "mini_tricycle_parquet", "mini_tricycle_pedale", "mini_tricycle_sonnette", "mini_tricycle_change", "mini_tricycle_virage", "mini_tricycle_frotte", "mini_tricycle_boum", "mini_tricycle_cloche", "mini_tricycle_salem", "mini_tricycle_mur", "mini_tricycle_jumelles", "mini_tricycle_couverts", "mini_tricycle_soupe", "mini_tricycle_ascenseur", "mini_tricycle_flot", "mini_tricycle_sortie", "mini_tricycle_vent", "mini_tricycle_gele", "mini_tricycle_deroule",
            "mini_borgne_accord_0", "mini_borgne_accord_1", "mini_borgne_accord_2", "mini_borgne_accord_3", "mini_borgne_accord_4", "mini_borgne_accord_5", "mini_borgne_accord_6", "mini_borgne_accord_7", "mini_borgne_accord_8", "mini_borgne_faux", "mini_borgne_dalle", "mini_borgne_perroquet", "mini_borgne_papier", "mini_borgne_vole", "mini_borgne_meule", "mini_borgne_porte", "mini_borgne_pancarte", "mini_borgne_montre", "mini_borgne_maree", "mini_borgne_plouf",
            "mini_sacre_saut", "mini_sacre_pose", "mini_sacre_passe", "mini_sacre_chute", "mini_sacre_flute", "mini_sacre_deux", "mini_sacre_ruban", "mini_sacre_sauve", "mini_sacre_vide", "mini_sacre_dodo", "mini_sacre_souffle", "mini_sacre_fin", "mini_sacre_couronne", "mini_sacre_ours",
            "mini_manon_bele", "mini_manon_troupeau", "mini_manon_ordre", "mini_manon_tic", "mini_manon_clonk", "mini_manon_m", "mini_manon_w", "mini_manon_grince", "mini_manon_corde", "mini_manon_patte", "mini_manon_ciel", "mini_manon_yeux", "mini_manon_reveil", "mini_manon_traitre", "mini_manon_lapin", "mini_manon_caisse", "mini_manon_siffle", "mini_manon_sabot", "mini_manon_vrai", "mini_manon_faux", "mini_manon_casse", "mini_manon_tonte", "mini_manon_touffe", "mini_manon_tempete", "mini_manon_goutte", "mini_manon_bascule", "mini_manon_adore" };
        private static readonly string[] MiniLangues = { "", "_en", "_es", "_it", "_de", "_ru", "_zh" };

        /// <summary>
        /// Lot MJ, les événements en mini-jeux (demande de Loïc du 24 décembre) : la consigne, PRÊT au clic, chaque jeu en temps réel avec la souris de
        /// l'essai (une lettre soufflée, les yeux ouverts puis le clic droit, une porte fermée puis le flash, un chiffre tapé à deux, l'écaille montrée à l'antenne, un mot dit à l'endroit, une cachette criée puis photographiée, un signe dessiné dans l'eau puis cliqué sur l'anneau, deux lignes dites puis un sang accusé, une clé sortie de la baignoire et lancée, la chose vue à l'écran puis montrée, une croix sur une porte et une botte dans une autre, la Maîtresse filmée, un nom crié et la caméra lancée, un fantôme trouvé dans la neige et tiré de la télé à plusieurs pattes, une poignée puis une pédale sur un tricycle, un morceau de carte crié à un ami, le mien joué, juste puis faux, un saut par-dessus une guirlande, un ruban tiré et une chute exprès, un clic sur un M, un W crié, puis un clic exprès sur un W), la fin et son compte rendu. Pour finir, au combat suivant, les chaises de la télé qui tombent sur les anges, et le tricycle qui passe sous leur nez.
        /// Les autres sièges sont des robots. Sur demande seulement (-deck-click-lots MJ), environ une minute par jeu. Captures ArtDirection/mini-jeux/.
        /// </summary>
        private IEnumerator LotMiniJeux(int me)
        {
            bool grand = Deck.Authority.ArcanaAuthority.GrandMapMode, live = LocalGameController.LiveRealTime; Deck.Authority.ArcanaAuthority.GrandMapMode = true;
            _c.NewGame(LocalGameController.SeedFromArgs() ?? 43);   // « -deck-seed 5 » : un autre possédé, un autre tirage
            bool bots = _c.botsForOtherSeats; _c.botsForOtherSeats = true;
            foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
            var game = _c.Authority.Game;
            _c.AdvanceUntil(me, v => v.hasFlow && v.flow.phase != (int)Deck.Rules.Flow.FlowPhase.Bag && v.flow.phase != (int)Deck.Rules.Flow.FlowPhase.MapInfo && v.phase != "Combat", 2000);
            LocalGameController.LiveRealTime = true;
            var art = new List<string> { "mini_bulle", "mini_ouija_goutte", "mini_ouija_planche", "mini_ouija_bougie_0", "mini_ouija_bougie_1", "mini_statue_main", "mini_statue_oeil", "mini_garde_lignes", "mini_garde_porte", "mini_garde_rideau", "mini_garde_bosse", "mini_garde_yeux", "mini_garde_regard", "mini_garde_sonnette_0", "mini_garde_sonnette_1", "mini_garde_canape", "mini_garde_tele", "manchot_fiole", "enveloppe_pieces_25" };
            for (int i = 0; i < 3; i++) art.AddRange(new[] { "mini_flamme_" + i, "mini_statue_" + i, "mini_garde_masque_" + i });
            art.AddRange(new[] { "rat", "crapaud", "hibou", "serpent", "poisson", "chien" }.Select(h => "mini_ouija_patte_" + h));
            art.AddRange(new[] { "mini_cassette_bande", "mini_cassette_telephone", "mini_cassette_telephone_1", "mini_mandela_fauteuil", "mini_zone51_cactus", "mini_zone51_hangar", "mini_zone51_iris", "mini_zone51_jumelles_0", "mini_zone51_jumelles_1", "mini_zone51_lumiere", "mini_zone51_projecteur", "mini_zone51_projecteur_0" });
            for (int i = 0; i < 8; i++) art.Add("mini_cassette_motif_" + i);
            art.AddRange(new[] { "mini_radio_poupee", "mini_radio_gant", "mini_radio_porte_1", "mini_pape_chaise", "enveloppe_pieces_50" });
            foreach (string n in new[] { "radio_oeil", "radio_alarme", "radio_bouton", "pape_bouton", "pape_ampoule", "pape_voyant", "pape_oeil" }) { art.Add("mini_" + n + "_0"); art.Add("mini_" + n + "_1"); }
            for (int i = 0; i < 3; i++) art.Add("mini_zone51_jambes_" + i);
            art.AddRange(new[] { "pan", "carton", "fauteuil", "lampe", "cafe", "tarte", "buche", "disque", "chouette", "bague", "miroir", "double_rat", "double_crapaud", "double_hibou", "double_serpent", "double_poisson", "double_chien" }.Select(n => "mini_chambre_" + n)); art.AddRange(new[] { "mini_rond", "mini_lueur", "mini_passager_fleche", "mini_passager_anneau", "mini_cube_croix" });
            art.AddRange(new[] { "grange", "silo", "cabane", "meule", "epouvantails", "camion", "chose", "fuite_0", "fuite_1", "photo_0", "photo_1", "photo_2", "pince", "viseur", "appareil", "rayon" }.Concat(new[] { "vache", "debout", "masque", "montre", "the", "couchee", "costume" }.SelectMany(n => new[] { n + "_0", n + "_1" })).Select(n => "mini_champ_" + n)); art.Add("mini_lueur");
            art.AddRange(new[] { "cadre", "anneau", "eau", "onde", "socle", "chevron_0", "chevron_1", "machoire_0", "machoire_1", "case", "tablette", "tablette_dos", "vague", "etable", "lessive", "joint", "hublot", "iris", "iris_1", "iris_2", "bosse", "dessin", "loupe" }.Select(n => "mini_etables_" + n)); art.AddRange(Enumerable.Range(0, 41).Select(i => "mini_etables_signe_" + i));
            foreach (string h in new[] { "rat", "crapaud", "hibou", "serpent", "poisson", "chien" }) { art.Add("mini_etables_bosse_" + h); art.Add("lien_rond_" + h); }
            art.AddRange(new[] { "fenetre", "bonhomme", "bloc", "glace", "cube", "cube_glace", "pince", "chaine", "etiquette", "coupelle", "coupelle_vide", "aiguille", "vapeur", "sang_0", "sang_1", "sang", "yeux_0", "yeux_1", "yeux_2", "bocal", "bocal_plein", "fiche", "coche", "papier", "papier_dos", "pique", "faux" }.Select(n => "mini_machin_" + n)); art.AddRange(Enumerable.Range(0, Deck.Rules.Flow.LiveMachin.Things.Length).Select(i => "mini_machin_objet_" + i));
            art.AddRange(new[] { "anse", "bord", "cadenas_0", "cadenas_1", "chaine", "coulee", "noeud", "petit_0", "petit_1", "plume_0", "plume_1", "plume_2", "porte_0", "porte_1", "robinet", "sac", "dentier", "seau_0", "seau_1", "verrou", "marionnette_0", "marionnette_1", "marionnette_2", "marionnette_3" }.Select(n => "mini_seau_" + n));
            foreach (string h in new[] { "rat", "crapaud", "hibou", "serpent", "poisson", "chien" }) { art.Add("mini_seau_heros_" + h); art.Add("mini_seau_plumes_" + h); }
            art.AddRange(Enumerable.Range(0, Deck.Rules.Flow.LiveSeau.Junk).Select(i => "mini_seau_objet_" + i)); art.AddRange(Enumerable.Range(0, Deck.Rules.Flow.LiveSeau.Shapes).SelectMany(i => new[] { "mini_seau_forme_" + i, "mini_seau_cle_" + i }));
            art.AddRange(new[] { "salem_0", "salem_1", "salem_2", "salem_3", "salem_4", "panier_0", "panier_1", "chose_0", "chose_1", "chose_2", "chose_3", "oeuf", "navette", "flamme_0", "flamme_1", "bocal", "fleche", "anneau", "onde", "ombre", "yeux" }.Select(n => "mini_passager_" + n));
            art.AddRange(new[] { "porte_0", "porte_1", "porte_2", "trappe_0", "trappe_1", "trappe_2", "oeil_0", "oeil_1", "oeil_2", "oeil_3", "piege_0", "piege_1", "piege_2", "forme_0", "forme_1", "case_0", "case_1", "jouet_0", "jouet_1", "botte", "miettes", "croix", "planches", "plaque", "plan" }.Concat(new[] { "rat", "crapaud", "hibou", "serpent", "poisson", "chien" }.Select(h => "morceaux_" + h)).Select(n => "mini_cube_" + n));
            art.AddRange(new[] { "arbre_0", "arbre_1", "arbre_2", "feu_0", "feu_1", "feu_2", "pierres", "sac", "sac_dos", "bonnet", "maitresse_0", "maitresse_1", "maitresse_2", "maitresse_3", "maitresse_4", "maitresse_5" }.SelectMany(n => new[] { "mini_bois_" + n, "mini_bois_" + n + "_n" }));   // le bois, puis le même vu à la caméra
            art.AddRange(new[] { "bobine", "cadre", "camera_0", "cassette", "champignon", "compteur", "crac", "doigts", "fumee_0", "fumee_1", "lampe", "punie", "regle", "tournis_0", "tournis_1" }.Select(n => "mini_bois_" + n));
            art.AddRange(new[] { "cadre", "calme", "anneau", "pupille", "contour", "prise", "drap_0", "drap_1", "drap_2", "fuyard_0", "fuyard_1", "bouton_0", "bouton_1", "jus_0", "jus_1", "chaise", "molette", "poupee", "trace", "main", "telecommande", "linge" }.Select(n => "mini_chaine_" + n));
            art.AddRange(new[] { "battant_0", "battant_1", "chariot", "plateau", "salem_0", "salem_1", "soeurs_0", "soeurs_1", "table_0", "table_1", "vague_0", "vague_1", "giclee_0", "giclee_1", "giclee_2", "guidon", "lueur", "pedale", "pedale_lum", "pancarte_0", "pancarte_1", "pancarte_2", "pancarte_3", "pancarte_4", "retro", "bandeau", "ico_ascenseur", "ico_sortie", "ico_tricycle", "ico_soupe", "radeau", "fleche",
                "tricycle", "moquette", "bol", "poignee", "jumelles", "cadre", "roue_0", "roue_1", "patin", "rouleau" }.Concat(Enumerable.Range(0, 10).Select(i => "reflet_" + i)).Select(n => "mini_tricycle_" + n));
            art.AddRange(new[] { "bateau", "croix", "meule", "planche", "pilier", "eau", "perroquet_0", "perroquet_1", "iris", "souffle", "pancarte" }.Concat(Enumerable.Range(0, 2 * Deck.Rules.Flow.LiveBorgne.Pictures).Select(i => "dessin_" + i)).Concat(Enumerable.Range(0, 4).SelectMany(i => new[] { "carte_" + i, "blague_" + i })).Concat(Enumerable.Range(0, 3).SelectMany(i => new[] { "dos_" + i, "dent_" + i, "dalle_" + i })).Select(n => "mini_borgne_" + n));
            art.AddRange(new[] { "bobine", "cercle", "coiffe", "costume", "couronne", "crocs", "croix", "dodo", "jupe", "mat", "ours_0", "ours_1", "pied", "robe", "robe_dos", "ruban", "vie_0", "vie_1", "vie_3" }.Concat(Enumerable.Range(0, 3).SelectMany(i => new[] { "ange_" + i + "0", "ange_" + i + "1", "bouquet_" + i + "0", "bouquet_" + i + "1", "petale_" + i })).Concat(Enumerable.Range(0, 4).SelectMany(i => new[] { "fleur_" + i, "touffe_" + i }))
                .Concat(new[] { "rat", "crapaud", "hibou", "serpent", "poisson", "chien" }.SelectMany(h => new[] { "danseur_" + h, "jambe_" + h + "_0", "jambe_" + h + "_1" })).Select(n => "mini_sacre_" + n));
            art.AddRange(new[] { "barriere", "cadre_0", "cadre_1", "casquette_0", "casquette_1", "enseigne_0", "enseigne_1", "enseigne_2", "enseigne_3", "enseigne_4", "axe", "corde", "poignee", "poulie", "ampoule_0", "ampoule_1", "ampoule_2", "belier_0", "belier_1", "belier_2", "lapin_0", "lapin_1", "tondeuse", "touffe", "ruban", "nuage", "orage", "goutte", "eclat", "halo", "manche_0", "manche_1" }
                .Concat(Enumerable.Range(0, 8).SelectMany(i => new[] { "mouton_" + i, "tondu_" + i, "noir_" + i })).Concat(Enumerable.Range(0, 4).Select(i => "costume_" + i)).Concat(new[] { "rat", "crapaud", "hibou", "serpent", "poisson", "chien" }.Select(h => "tete_" + h)).Select(n => "mini_manon_" + n)); art.Add("etat_mouton");
            foreach (string n in new[] { "portrait", "porte", "horloge", "chat", "lampe", "vase", "fenetre", "livres", "bocal" }) { art.Add("mini_mandela_" + n + "_0"); art.Add("mini_mandela_" + n + "_1"); }
            var missing = art.Where(n => Resources.Load<Sprite>("Ui/" + n) == null).ToList();
            missing.AddRange(new[] { "mini_ouija", "mini_statue", "mini_garde", "mini_garde_cam_0", "mini_garde_cam_1", "mini_garde_cam_2", "mini_garde_cam_3", "mini_cassette", "mini_cassette_neige", "mini_mandela", "mini_zone51", "mini_radio", "mini_radio_ouverte", "mini_pape", "mini_pape_antenne_0", "mini_pape_antenne_1", "mini_pape_antenne_2", "mini_chambre", "mini_chambre_foret", "mini_champ", "mini_etables", "mini_machin", "mini_machin_dehors", "mini_seau", "mini_passager", "mini_cube", "mini_cube_salle", "mini_cube_dehors", "mini_bois", "mini_bois_n", "mini_bois_derriere", "mini_bois_ecorce", "mini_bois_fin", "mini_chaine", "mini_chaine_vide", "mini_chaine_neige", "mini_tricycle", "mini_tricycle_dehors", "mini_tricycle_hall", "mini_tricycle_diner", "mini_tricycle_sol_0", "mini_tricycle_sol_1", "mini_tricycle_plafond", "mini_tricycle_mur_g", "mini_tricycle_mur_d", "mini_tricycle_portrait_g", "mini_tricycle_portrait_d", "mini_tricycle_sortie", "mini_tricycle_ascenseur", "mini_borgne", "mini_borgne_salle", "mini_sacre", "mini_sacre_fin", "mini_sacre_tour_0", "mini_sacre_tour_1", "mini_manon", "mini_manon_mire" }.Concat(Enumerable.Range(0, 6).Select(i => "mini_chaine_image_" + i)).Concat(Enumerable.Range(0, 8).Select(i => "mini_cassette_fond_" + i)).Concat(Enumerable.Range(0, 16).Select(i => "mini_pape_cam_" + i / 4 + i % 4)).Where(n => Resources.Load<Texture2D>("Decors/" + n) == null));
            // la poupée dit ses huit mots dans les sept langues, et la Chambre Rouge ses huit mots à l'envers
            missing.AddRange(MiniSons.Concat(Enumerable.Range(0, 8).SelectMany(d => MiniLangues.Select(l => "mini_chiffre_" + d + l))).Concat(Enumerable.Range(0, 8).SelectMany(d => MiniLangues.Select(l => "mini_envers_" + d + l))).Where(n => Resources.Load<AudioClip>("Audio/Sons/" + n) == null));
            missing.AddRange(new[] { "mini_chambre", "mini_champ", "mini_etables", "mini_machin", "mini_seau", "mini_passager", "mini_cube", "mini_bois", "mini_chaine", "mini_tricycle", "mini_borgne", "mini_sacre", "mini_manon" }.Where(n => Resources.Load<AudioClip>("Audio/Musique/" + n) == null).Select(n => "Musique/" + n));
            if (CombatScreen.HitSheet("chaise") == null) missing.Add("Hits/touche_chaise");
            Check(missing.Count == 0, "les dessins et les bruits des mini-jeux se chargent" + (missing.Count > 0 ? " (manquent : " + string.Join(", ", missing) + ")" : ""));
            // « -deck-mj etables,machin » : ces mini-jeux seulement, pour des essais courts (24 décembre : le PC chauffe)
            string[] mjArgs = System.Environment.GetCommandLineArgs(); int mjAt = System.Array.IndexOf(mjArgs, "-deck-mj");
            var mjOnly = mjAt >= 0 && mjAt + 1 < mjArgs.Length ? mjArgs[mjAt + 1].Split(',') : null;
            // « -deck-mj-scene 6 » : six photos de plus à la consigne, une toutes les 0,8 s, pour voir bouger la scène à côté de la feuille
            int sceneAt = System.Array.IndexOf(mjArgs, "-deck-mj-scene"), scene = sceneAt >= 0 && sceneAt + 1 < mjArgs.Length && int.TryParse(mjArgs[sceneAt + 1], out int many) ? many : 0;
            bool waited = false;
            foreach (string id in Deck.Rules.Flow.LiveGame.Ids)
            {
                if (mjOnly != null && !mjOnly.Contains(id)) continue;
                Screen.DebugDismissNotice(); game.ForceLive(id); _c.SelectSeat(me); Settle();
                yield return new WaitForSecondsRealtime(1.2f); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(0.5f);
                var l0 = View(me).flow.live;
                Check(Screen.DebugLiveId == id && l0.stage == 0 && !l0.ready, l0.title + " : la consigne est à l'écran (étape " + l0.stage + ")");
                yield return Shot("../mini-jeux/unity_" + id + "_consigne.png");
                for (int k = 1; k <= scene; k++) { yield return new WaitForSecondsRealtime(0.8f); yield return Shot("../mini-jeux/unity_" + id + "_consigne_" + k + ".png", false); }
                if (!waited)
                {
                    // la première fois, les robots me font attendre et je lis le menu : quand le jeu part, plus rien ne le couvre
                    waited = true; _c.botsForOtherSeats = false;
                    yield return Click(Screen.DebugLiveReady); yield return new WaitForSecondsRealtime(0.3f);
                    Screen.DebugMenu(true); yield return Frames(3); bool reading = Screen.DebugPopupOpen && game.LiveNow == null;
                    _c.botsForOtherSeats = true; _c.StepOthers(me); yield return Frames(3);
                    Check(reading && game.LiveNow != null && !Screen.DebugPopupOpen, "je lisais le menu en attendant les autres : le jeu part, et la fenêtre se referme");
                }
                else yield return Click(Screen.DebugLiveReady);
                yield return new WaitForSecondsRealtime(0.6f);
                Check(game.LiveNow != null, "PRÊT, et les robots aussi : le jeu part");
                if (game.LiveNow == null) continue;
                if (View(me).isTraitor) Check(!Screen.DebugSecretTab, "je suis le possédé : mon signet se retire, l'horloge et les conseils se lisent");
                yield return Shot("../mini-jeux/unity_" + id + "_decompte.png", false);
                while (game.LiveNow != null && game.LiveNow.T < 0.4f) yield return null;
                int sent = Screen.DebugLiveSent, cries = Screen.DebugLiveBubbles;
                if (id == "ouija")
                {
                    // je tire la goutte vers le A, puis je souffle une lettre
                    Deck.Rules.Flow.LiveOuija.Spot(0, out float ax, out float ay);
                    SendMouse(new Vector2(ax, ay), false, false); yield return new WaitForSecondsRealtime(0.8f);
                    yield return Click(new Vector2(ax, ay)); yield return new WaitForSecondsRealtime(0.3f);
                    Check(Screen.DebugLiveView != null && Screen.DebugLiveView.barks.Any(b => b.seat == me && b.text == "A"), "un clic sur le A : je le souffle à la table");
                    yield return Shot("../mini-jeux/unity_ouija_souffle.png", false);
                    yield return new WaitForSecondsRealtime(6f); yield return Shot("../mini-jeux/unity_ouija_jeu.png", false);
                }
                else if (id == "statue")
                {
                    yield return Shot("../mini-jeux/unity_statue_yeux_fermes.png", false);
                    SendMouse(new Vector2(480f, 540f), true, false); yield return new WaitForSecondsRealtime(1.2f);
                    Check(Screen.DebugLiveView != null && Screen.DebugLiveView.statue.open && Screen.DebugLiveView.statue.side == 0 && Screen.DebugLiveView.statue.dist > 0f, "clic tenu à gauche : mes yeux sont ouverts sur la statue de gauche");
                    yield return Shot("../mini-jeux/unity_statue_gauche.png", false);
                    SendMouse(new Vector2(480f, 540f), true, true); yield return Frames(4); SendMouse(new Vector2(480f, 540f), true, false); yield return new WaitForSecondsRealtime(0.3f);
                    Check(Screen.DebugLiveView != null && Screen.DebugLiveView.barks.Any(b => b.seat == me && b.text == "JE FERME À GAUCHE !"), "clic droit les yeux ouverts : « Je ferme à gauche ! »");
                    // ils tiennent 5,5 s à quatre et se rouvrent 1,5 s plus tard : on attend l'instant où ils se ferment (24 décembre : 7,5 s fixes tombaient après)
                    bool tired = false;
                    for (float t0 = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t0 < 12f && !tired && Screen.DebugLiveView != null && !Screen.DebugLiveView.over;) { tired = Screen.DebugLiveView.statue.forced; yield return null; }
                    Check(tired, "le clic toujours tenu : mes yeux se sont fermés tout seuls");
                    yield return new WaitForSecondsRealtime(0.3f);
                    yield return Shot("../mini-jeux/unity_statue_yeux_fatigues.png", false);
                    SendMouse(new Vector2(1440f, 540f), false, false); yield return new WaitForSecondsRealtime(2.5f);
                    SendMouse(new Vector2(1440f, 540f), true, false); yield return new WaitForSecondsRealtime(1.2f); yield return Shot("../mini-jeux/unity_statue_droite.png", false);
                    SendMouse(new Vector2(1440f, 540f), false, false);
                }
                else if (id == "cassette")
                {
                    // la bande passe, puis le téléphone sonne ; à la première question, je montre la deuxième cassette
                    for (float w = 0f; w < 6f && Screen.DebugLiveView != null && (Screen.DebugLiveView.cassette.shot < 1 || Screen.DebugLiveView.cassette.snow); w += 0.05f) yield return new WaitForSecondsRealtime(0.05f);
                    yield return new WaitForSecondsRealtime(0.6f); yield return Shot("../mini-jeux/unity_cassette_bande.png", false);
                    for (float w = 0f; w < 20f && Screen.DebugLiveView != null && Screen.DebugLiveView.cassette.phase < 1; w += 0.05f) yield return new WaitForSecondsRealtime(0.05f);
                    yield return new WaitForSecondsRealtime(0.4f); yield return Shot("../mini-jeux/unity_cassette_sonne.png", false);
                    for (float w = 0f; w < 6f && Screen.DebugLiveView != null && Screen.DebugLiveView.cassette.phase < 2; w += 0.05f) yield return new WaitForSecondsRealtime(0.05f);
                    yield return Click(new Vector2(837f, 884f)); yield return new WaitForSecondsRealtime(0.4f);
                    Check(Screen.DebugLiveView != null && me < Screen.DebugLiveView.cassette.votes.Count && Screen.DebugLiveView.cassette.votes[me] == 1, "un clic sur la deuxième cassette : toute la table voit ma réponse");
                    yield return Shot("../mini-jeux/unity_cassette_question.png", false);
                    for (float w = 0f; w < 9f && Screen.DebugLiveView != null && Screen.DebugLiveView.cassette.phase == 2; w += 0.05f) yield return new WaitForSecondsRealtime(0.05f);
                    Check(Screen.DebugLiveView != null && Screen.DebugLiveView.cassette.marks.Length == 1 && Screen.DebugLiveView.cassette.answer >= 0, "la vraie image revient, et une lampe du poste s'allume ou s'éteint");
                    yield return new WaitForSecondsRealtime(0.7f); yield return Shot("../mini-jeux/unity_cassette_reponse.png", false);
                }
                else if (id == "mandela")
                {
                    yield return Shot("../mini-jeux/unity_mandela_salon.png", false);
                    for (float w = 0f; w < 9f && Screen.DebugLiveView != null && Screen.DebugLiveView.mandela.phase < 1; w += 0.05f) yield return new WaitForSecondsRealtime(0.05f);
                    yield return new WaitForSecondsRealtime(0.8f); yield return Shot("../mini-jeux/unity_mandela_noir.png", false);
                    for (float w = 0f; w < 4f && Screen.DebugLiveView != null && Screen.DebugLiveView.mandela.phase < 2; w += 0.05f) yield return new WaitForSecondsRealtime(0.05f);
                    yield return new WaitForSecondsRealtime(0.4f); yield return Click(new Vector2(754f, 423f)); yield return new WaitForSecondsRealtime(0.4f);
                    Check(Screen.DebugLiveView != null && me < Screen.DebugLiveView.mandela.picks.Count && Screen.DebugLiveView.mandela.picks[me] == 3, "un clic sur le chat : mon portrait se pose à côté");
                    yield return Shot("../mini-jeux/unity_mandela_cherche.png", false);
                    for (float w = 0f; w < 11f && Screen.DebugLiveView != null && Screen.DebugLiveView.mandela.phase == 2; w += 0.05f) yield return new WaitForSecondsRealtime(0.05f);
                    Check(Screen.DebugLiveView != null && Screen.DebugLiveView.mandela.changed >= 0, "la réponse dit quel objet a changé");
                    yield return new WaitForSecondsRealtime(0.9f); yield return Shot("../mini-jeux/unity_mandela_reponse.png", false);
                }
                else if (id == "zone51")
                {
                    // le clic tenu : je cours ; je le lâche : le cactus ; clic droit : « Stop ! ». Ensuite je joue bien, pour voir la lumière, les jumelles et le hangar
                    var lane = new Vector2(960f, 760f); SendMouse(lane, true, false); yield return new WaitForSecondsRealtime(1.2f);
                    Check(Screen.DebugLiveView != null && me < Screen.DebugLiveView.zone.at.Count && Screen.DebugLiveView.zone.at[me] > 3f, "clic tenu : je cours vers le hangar");
                    yield return Shot("../mini-jeux/unity_zone51_course.png", false);
                    SendMouse(lane, false, false); yield return new WaitForSecondsRealtime(0.5f);
                    Check(Screen.DebugLiveView != null && Screen.DebugLiveView.zone.state[me] == 0, "clic lâché : je suis derrière mon cactus");
                    yield return Click(lane, true); yield return new WaitForSecondsRealtime(0.3f);
                    Check(Screen.DebugLiveView != null && Screen.DebugLiveView.barks.Any(b => b.seat == me), "clic droit : je crie, et ma bulle est à l'écran");
                    bool lightSeen = false, glassSeen = false, homeSeen = false;
                    for (float t0 = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t0 < 44f && Screen.DebugLiveView != null && !Screen.DebugLiveView.over && !homeSeen;)
                    {
                        var z = Screen.DebugLiveView.zone; SendMouse(lane, !z.light && !z.warn, false);
                        if (z.light && z.lamp > 0.3f && !lightSeen) { lightSeen = true; yield return Shot("../mini-jeux/unity_zone51_lumiere.png", false); }
                        if (z.watcher == me && z.warn && !glassSeen) { glassSeen = true; yield return Shot("../mini-jeux/unity_zone51_jumelles.png", false); }
                        if (z.state[me] == 3) { homeSeen = true; SendMouse(lane, false, false); yield return new WaitForSecondsRealtime(0.8f); yield return Shot("../mini-jeux/unity_zone51_hangar.png", false); }
                        yield return null;
                    }
                    SendMouse(lane, false, false);
                    Check(lightSeen && homeSeen, "le projecteur s'est allumé et je suis au hangar (jumelles eues : " + glassSeen + ")");
                }
                else if (id == "radio")
                {
                    // clic gardé, n'importe où : ma patte est sur le bouton ; clic droit : « MOI ! » ; clic lâché, elle se retire
                    var button = new Vector2(1555f, 480f);
                    SendMouse(button, true, false); yield return new WaitForSecondsRealtime(0.35f);
                    Check(Screen.DebugLiveView != null && Screen.DebugLiveView.radio.mine && Screen.DebugLiveView.radio.down > 0, "clic gardé : ma patte est sur le gros bouton");
                    yield return Shot("../mini-jeux/unity_radio_patte.png", false);
                    SendMouse(button, true, true); yield return Frames(4); SendMouse(button, true, false); yield return new WaitForSecondsRealtime(0.25f);
                    Check(Screen.DebugLiveView != null && Screen.DebugLiveView.barks.Any(b => b.seat == me && b.text == Deck.Rules.Flow.LiveRadio.Me), "clic droit : je crie « MOI ! » à la table");
                    SendMouse(button, false, false); yield return new WaitForSecondsRealtime(0.25f);
                    Check(Screen.DebugLiveView != null && !Screen.DebugLiveView.radio.mine, "clic lâché : ma patte se retire");
                    // ensuite je joue bien, sauf au troisième mot : je bouge au dernier moment, et c'est l'alarme
                    bool held = false, bad = false, badShot = false, goodShot = false, enoughShot = false, tooShot = false, twistShot = false, wordShot = false; int beeps = 0, typed = 0, strikes = 0; float next = 0f;
                    for (float t0 = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t0 < 75f && Screen.DebugLiveView != null && game.LiveNow is Deck.Rules.Flow.LiveRadio radio && !radio.Over;)
                    {
                        var r = Screen.DebugLiveView.radio; typed = radio.Typed.Length; strikes = radio.Strikes; float left = (1f - radio.Needle) * Deck.Rules.Flow.LiveRadio.Window(Mathf.Max(0, radio.Round));
                        if (radio.Resting)
                        {
                            held = false; SendMouse(button, false, false);
                            if (r.stamp > beeps && r.rest) { beeps = r.stamp; bool ok = r.ok; if (ok ? !goodShot : !badShot) { if (ok) goodShot = true; else badShot = true; yield return new WaitForSecondsRealtime(0.45f); yield return Shot("../mini-jeux/unity_radio_" + (ok ? "juste" : "alarme") + ".png", false); } }
                        }
                        else
                        {
                            if (radio.Round == 2 && !bad && left < 0.3f) { bad = true; if (radio.Down == radio.Need) held = !held; }
                            else if (!(bad && radio.Round == 2) && Time.realtimeSinceStartup > next && left > 0.35f)
                            {
                                next = Time.realtimeSinceStartup + 0.45f;
                                if (radio.Down < radio.Need) held = true; else if (radio.Down > radio.Need) held = false;
                            }
                            SendMouse(button, held, false);
                            if (r.down > r.need && !tooShot) { tooShot = true; yield return Shot("../mini-jeux/unity_radio_trop.png", false); }
                            if (r.down == r.need && r.need > 1 && r.mine && r.u > 0.5f && !enoughShot) { enoughShot = true; yield return Shot("../mini-jeux/unity_radio_compte.png", false); }
                            if (r.twist && !twistShot) { twistShot = true; yield return new WaitForSecondsRealtime(0.3f); yield return Shot("../mini-jeux/unity_radio_non.png", false); }
                            else if (r.word >= Deck.Rules.Flow.LiveRadio.Everyone && r.u > 0.15f && !wordShot) { wordShot = true; yield return Shot("../mini-jeux/unity_radio_phrase.png", false); }
                        }
                        yield return null;
                    }
                    SendMouse(new Vector2(1180f, 760f), false, false);
                    Check(typed > 0 && strikes > 0, "la porte a " + typed + " chiffres, et bouger au dernier moment a sonné l'alarme (" + strikes + ")");
                }
                else if (id == "pape")
                {
                    // la première fois, les écailles sont sur tous les écrans : je clique, et l'appel est à mon nom. Ensuite je crois les autres ; je mens une fois ; et une
                    // fois, je me tais devant mes écailles : la table doit voir la vérité à chaque fois
                    var button = new Vector2(960f, 850f); string[] kinds = { "scandale", "preuve", "disait_vrai", "manque", "fausse_alerte" }; var seen = new HashSet<int>();
                    int stamp = 0, call = 0, proofs = 0, late = -1; bool everywhere = false, called = false, asked = false, lure = false, lied = false, mute = false;
                    for (float t0 = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t0 < 70f && Screen.DebugLiveView != null && game.LiveNow is Deck.Rules.Flow.LivePape pape && !pape.Over;)
                    {
                        var p = Screen.DebugLiveView.pape; proofs = pape.Proofs;
                        if (p.stamp != stamp)
                        {
                            stamp = p.stamp; yield return new WaitForSecondsRealtime(0.5f);
                            if (seen.Add(p.kind)) yield return Shot("../mini-jeux/unity_pape_" + kinds[p.kind] + ".png", false);
                            continue;
                        }
                        if (p.what > 1 && p.u > 0.25f && !lure) { lure = true; yield return Shot("../mini-jeux/unity_pape_mouche.png", false); }
                        if (p.who >= 0 && p.call != call)
                        {
                            call = p.call; bool mine = p.who == me; yield return new WaitForSecondsRealtime(0.3f);
                            if (mine && !called) { called = true; yield return Shot("../mini-jeux/unity_pape_j_appelle.png", false); }
                            if (mine) continue;
                            if (!asked) { asked = true; yield return Shot("../mini-jeux/unity_pape_question.png", false); }
                            yield return Click(button); yield return new WaitForSecondsRealtime(0.15f); if (asked && seen.Count < 2) yield return Shot("../mini-jeux/unity_pape_je_le_crois.png", false);
                            continue;
                        }
                        if (p.who < 0 && p.what == 1 && p.u > 0.1f && late != p.stamp)
                        {
                            late = p.stamp;
                            if (p.call == 0) { everywhere = Enumerable.Range(0, pape.N).All(k => pape.WhatOf(k) == 1); yield return Shot("../mini-jeux/unity_pape_ecailles.png", false); }
                            if (lied && !mute) { mute = true; continue; }
                            yield return Click(button);
                        }
                        else if (p.who < 0 && p.what == 0 && proofs >= 2 && !lied) { lied = true; yield return new WaitForSecondsRealtime(1.4f); yield return Click(button); }
                        yield return null;
                    }
                    Check(everywhere, "la première fois, les écailles sont sur tous les écrans"); Check(called, "je clique le premier : l'appel est à mon nom"); Check(asked, "un autre appelle : le bas de mon écran demande si je le crois");
                    Check(proofs > 0 && seen.Count > 1, proofs + " preuves dans la pellicule, et toute la table a vu la vérité " + stamp + " fois (" + string.Join(", ", seen.Select(k => kinds[k])) + ")");
                }
                else if (id == "chambre")
                {
                    // ma patte va à l'envers de ma souris (celle du possédé va droit) ; un clic sur l'objet du mot : mon médaillon s'y pose, et le mot se remet à l'endroit
                    bool aimed = false, changed = false, own = false, dark = false, twin = false; int no = -1, told = 0, lie = -1, shots = 0; var ways = new HashSet<int>(); string[] way = { "mot", "mot_bas", "mot_miroir", "mot_tourne" };
                    for (float t0 = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t0 < 90f && Screen.DebugLiveView != null && game.LiveNow is Deck.Rules.Flow.LiveChambre room && !room.Over;)
                    {
                        var c = Screen.DebugLiveView.chambre;
                        if (c.dark) { if (!dark) { dark = true; yield return new WaitForSecondsRealtime(0.25f); yield return Shot("../mini-jeux/unity_chambre_noir.png", false); } yield return null; continue; }
                        if (c.phase == 2)
                        {
                            if (c.stamp == told) { yield return null; continue; }
                            told = c.stamp; if (lie >= 0) { own = c.wrong.Contains(me); Check(own, "je touche à côté : le mot remis à l'endroit dit que c'est moi"); lie = -1; }
                            int kind = !c.good ? 4 : c.wrong.Count > 0 ? 2 : 1; if ((shots & kind) == 0) { shots |= kind; yield return new WaitForSecondsRealtime(0.55f); yield return Shot("../mini-jeux/unity_chambre_" + (kind == 1 ? "juste" : kind == 2 ? "sauf" : "faux") + ".png", false); }
                            if (c.doubles.Count > 0 && !twin) { twin = true; yield return new WaitForSecondsRealtime(0.6f); yield return Shot("../mini-jeux/unity_chambre_double.png", false); }
                            continue;
                        }
                        if (c.phase != 1 || c.word < 0 || c.no == no && c.pick[me] >= 0) { yield return null; continue; }
                        if (c.no != no) { no = c.no; yield return new WaitForSecondsRealtime(0.7f); if (ways.Add(c.way)) yield return Shot("../mini-jeux/unity_chambre_" + way[c.way] + ".png", false); continue; }
                        Vector2 spot = Screen.DebugChambreMouse(c.word), beside = Screen.DebugChambreMouse((c.word + 3) % 8);
                        if (!aimed)
                        {
                            aimed = true; SendMouse(spot, false, false); yield return new WaitForSecondsRealtime(0.35f); int k = room.Slots.ToList().IndexOf(room.Word); float want = Deck.Rules.Flow.LiveChambre.StandX[k];
                            Check(Mathf.Abs(room.PawX(me) - want) < 30f && c.straight == (Mathf.Abs(spot.x - want) < 30f), c.straight ? "je suis le possédé : ma patte va droit" : "la souris d'un côté, ma patte de l'autre : elle est sur l'objet"); yield return Shot("../mini-jeux/unity_chambre_patte.png", false); continue;
                        }
                        if (no == 1 && !changed) { changed = true; yield return Click(beside); yield return new WaitForSecondsRealtime(0.25f); int before = Screen.DebugLiveView.chambre.pick[me]; yield return Click(spot); yield return new WaitForSecondsRealtime(0.2f); Check(before >= 0 && before != room.Word && room.Pick(me) == room.Word, "je touche à côté, puis je change d'avis"); continue; }
                        if (no == 2 || no > 4 && (shots & 4) == 0) { lie = no; yield return Click(beside); yield return new WaitForSecondsRealtime(0.25f); continue; }   // je me trompe exprès, jusqu'à voir un mot perdu
                        yield return Click(spot); yield return new WaitForSecondsRealtime(0.25f);
                    }
                    int done = Screen.DebugLiveView != null ? Screen.DebugLiveView.chambre.done : 0; Check(aimed && changed && own && done > 2 && ways.Count > 2, done + " mots justes, écrits de " + ways.Count + " façons (noir vu : " + dark + ", double vu : " + twin + ")");
                }
                else if (id == "champ")
                {
                    // la fausse vache se trahit : un clic dessus, et mon médaillon s'y pose ; quand toute la table sauf un la montre, la photo part et la chose se sauve
                    bool mineOn = false, changed = false, lied = false; int no = -1, stamp = 0, shots = 0, real = -1; var acts = new HashSet<int>(); string[] slip = { "", "debout", "tete", "montre", "the" };
                    for (float t0 = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t0 < 75f && Screen.DebugLiveView != null && game.LiveNow is Deck.Rules.Flow.LiveChamp field && !field.Over;)
                    {
                        var c = Screen.DebugLiveView.champ;
                        if (c.phase == 2)
                        {
                            if (c.stamp == stamp) { yield return null; continue; }
                            stamp = c.stamp; int kind = c.good ? 1 : 2; if ((shots & kind) != 0) continue; shots |= kind; yield return new WaitForSecondsRealtime(0.45f); yield return Shot("../mini-jeux/unity_champ_" + (c.good ? "costume" : "vraie") + ".png", false);
                            yield return new WaitForSecondsRealtime(c.good ? 0.3f : 0.9f); yield return Shot("../mini-jeux/unity_champ_" + (c.good ? "fuite" : "coucou") + ".png", false); continue;
                        }
                        if (c.phase != 1 || !field.Asks || c.cows.Count != field.Count) { yield return null; continue; }
                        if (c.no != no)
                        {
                            no = c.no; if (no > 0) continue; yield return Shot("../mini-jeux/unity_champ_troupeau.png", false);
                            bool bad = field.Possessed == me; Check((c.known == field.Fake) == bad && c.fake < 0, bad ? "je suis le possédé : je sais laquelle est fausse" : "rien ne me dit laquelle est fausse"); continue;
                        }
                        if (field.Slips && acts.Add(field.ActOf(field.Fake))) { yield return new WaitForSecondsRealtime(0.25f); yield return Shot("../mini-jeux/unity_champ_" + slip[Screen.DebugLiveView.champ.phase == 1 ? field.ActOf(field.Fake) : 0] + ".png", false); continue; }
                        if (field.Pick(me) >= 0 && (no != 2 || lied)) { yield return null; continue; }
                        if (no == 0 && acts.Count == 0) { yield return null; continue; }   // au premier troupeau, j'attends de l'avoir vue
                        if (no == 2 && !lied)
                        {
                            // toute la table montre la même vraie vache : la photo est perdue, et la fausse se lève
                            lied = true; real = (field.Fake + 1) % field.Count; yield return Click(Screen.DebugChampCow(real)); if (field.No == no && field.Asks) for (int s = 0; s < field.N; s++) if (s != me) field.Input(s, new Deck.Rules.Flow.LiveInput(960f, 640f, false, real)); continue;
                        }
                        if (no == 1 && !changed)
                        {
                            changed = true; real = (field.Fake + 1) % field.Count; yield return Click(Screen.DebugChampCow(real)); yield return new WaitForSecondsRealtime(0.2f); int before = field.Pick(me); if (field.No != no || !field.Asks) continue;
                            yield return Click(Screen.DebugChampCow(field.Fake)); yield return new WaitForSecondsRealtime(0.2f); if (field.No == no) Check(before == real && (field.Pick(me) == field.Fake || !field.Asks), "je montre une vraie vache, puis je change d'avis"); continue;
                        }
                        int want = field.Fake; SendMouse(Screen.DebugChampCow(want), false, false); yield return new WaitForSecondsRealtime(0.2f); if (field.No != no || !field.Asks) continue;
                        yield return Click(Screen.DebugChampCow(want)); yield return new WaitForSecondsRealtime(0.12f); if (mineOn) continue;
                        mineOn = true; Check(field.No != no || field.Pick(me) == want, "un clic sur la fausse vache, et je la montre à toute la table"); yield return Shot("../mini-jeux/unity_champ_clic.png", false);
                    }
                    int done = Screen.DebugLiveView != null ? Screen.DebugLiveView.champ.done : 0; Check(mineOn && lied && done > 2 && acts.Count > 1, done + " photos de la fausse vache, qui s'est trahie de " + acts.Count + " façons (changé d'avis : " + changed + ", une vraie vache prise en photo : " + ((shots & 2) != 0) + ")");
                }
                else if (id == "etables")
                {
                    // la tablette est à moi : je dessine le signe dans l'eau, clic tenu (la deuxième fois, un signe d'à côté, pour voir la table se tromper) ; sinon, un clic sur le bon signe, et l'anneau y va tout seul
                    bool drew = false, voted = false, missed = false, flown = false, watched = false; int turn = -1, stamp = 0, mine = 0; var rest = new Vector2(960f, 100f);
                    for (float t0 = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t0 < 66f && Screen.DebugLiveView != null && game.LiveNow is Deck.Rules.Flow.LiveEtables gate && !gate.Over;)
                    {
                        var e = Screen.DebugLiveView.etables;
                        if (e.stamp != stamp)
                        {
                            stamp = e.stamp; SendMouse(rest, false, false); bool right = e.stampKind == 1; if (right ? flown : missed) continue;
                            if (right) flown = true; else { missed = true; Check(e.sign == e.stampTrue, "un signe raté : la tablette se retourne, et je vois le vrai"); }
                            yield return new WaitForSecondsRealtime(right ? 0.35f : 1.2f); yield return Shot(right ? "../mini-jeux/unity_etables_engage.png" : "../mini-jeux/unity_etables_rate.png", false); continue;
                        }
                        if (gate.Teller < 0 || e.teller < 0 || e.turn == turn || e.rest > 0f) { yield return null; continue; }
                        turn = e.turn; int slot = gate.SignSlot;
                        if (gate.Teller == me)
                        {
                            int near = Enumerable.Range(0, 12).Where(k => k != slot && !e.address.Contains(e.ring[k])).OrderBy(k => Deck.Rules.Flow.LiveEtables.Family(e.ring[k]) == Deck.Rules.Flow.LiveEtables.Family(gate.Sign) ? 0 : 1).First(); mine++;
                            foreach (float[] s in Deck.Rules.Flow.LiveSigns.Strokes(mine == 2 ? e.ring[near] : gate.Sign))
                            {
                                Vector2 at = rest; for (int k = 0; k < s.Length; k += 2) { at = new Vector2(960f + (s[k] - 50f) * 3f, 532f + (s[k + 1] - 50f) * 3f); if (k == 0) { SendMouse(at, false, false); yield return Frames(2); } SendMouse(at, true, false); yield return Frames(2); }
                                SendMouse(at, false, false); yield return Frames(3);
                            }
                            yield return new WaitForSecondsRealtime(0.15f); if (drew || Screen.DebugLiveView == null) continue; drew = true;
                            Check(Screen.DebugLiveView.etables.ink.Count >= 9, "j'ai la tablette, clic tenu dans l'eau : mon dessin part chez les autres (" + Screen.DebugLiveView.etables.ink.Count / 3 + " points)"); yield return Shot("../mini-jeux/unity_etables_dessin.png", false);
                        }
                        else
                        {
                            if (!watched) { watched = true; yield return new WaitForSecondsRealtime(0.5f); yield return Shot("../mini-jeux/unity_etables_attend.png", false); }
                            yield return new WaitForSecondsRealtime(1.2f); yield return Click(Screen.DebugEtablesSlot(slot)); yield return new WaitForSecondsRealtime(0.3f);
                            if (voted || Screen.DebugLiveView == null) continue; voted = true; e = Screen.DebugLiveView.etables;
                            Check(me < e.hands.Count && (e.hands[me] == slot || e.stamp != stamp), "un clic sur un signe : mon médaillon s'y pose, et l'anneau tourne tout seul"); yield return Shot("../mini-jeux/unity_etables_clique.png", false);
                        }
                    }
                    SendMouse(rest, false, false);
                    Check(drew && voted, "j'ai dessiné, puis cliqué : " + (Screen.DebugLiveView != null ? Screen.DebugLiveView.etables.good : 0) + " signes engagés (signe envolé vers l'ardoise : " + flown + ", signe raté vu : " + missed + ")");
                }
                else if (id == "machin")
                {
                    // un clic sur une phrase vraie de la fiche, elle part face cachée ; quand toutes se retournent, un clic sur un sang ; l'aiguille répond, et on voit les deux objets.
                    // Au deuxième bloc je mens : ma phrase est estampillée « FAUX ! ». Au premier, je montre un mauvais sang : le bon sort la tête de sa coupelle
                    bool spoke = false, turned = false, blamed = false, needle = false, jumped = false, calm = false, stamped = false; int said = -1, voted = -1, marks = 0;
                    for (float t0 = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t0 < 95f && Screen.DebugLiveView != null && game.LiveNow is Deck.Rules.Flow.LiveMachin ice && !ice.Over;)
                    {
                        var m = Screen.DebugLiveView.machin;
                        if (m.phase == 2 && m.target >= 0 && !needle && m.u > 0.45f) { needle = true; yield return Shot("../mini-jeux/unity_machin_aiguille.png", false); continue; }
                        if (m.phase == 3 && m.marks.Length > marks)
                        {
                            marks = m.marks.Length; bool hit = m.hit, lied = m.said.Count > me && m.said[me] >= 0 && !Deck.Rules.Flow.LiveMachin.True(m.facts[m.said[me]], ice.Sees(me)); Check(m.copy == ice.Copy && m.other == (ice.Sees(me) ^ 1), "le sang a répondu : tout le monde voit les deux objets, et qui voyait l'autre");
                            if (hit ? !jumped : !calm) { if (hit) jumped = true; else calm = true; yield return new WaitForSecondsRealtime(hit ? 0.6f : 0.35f); yield return Shot(hit ? "../mini-jeux/unity_machin_bondit.png" : "../mini-jeux/unity_machin_rate.png", false); yield return new WaitForSecondsRealtime(hit ? 0.8f : 1.4f); yield return Shot(hit ? "../mini-jeux/unity_machin_compare.png" : "../mini-jeux/unity_machin_rit.png", false); }
                            if (lied && !stamped) { stamped = true; while (Screen.DebugLiveView != null && Screen.DebugLiveView.machin.phase == 3 && Screen.DebugLiveView.machin.u < 0.55f) yield return null; yield return Shot("../mini-jeux/unity_machin_faux.png", false); }
                            continue;
                        }
                        if (m.phase == 0 && ice.Phase == 0 && m.round == ice.Round && said != ice.Round && m.facts.Count > 0)
                        {
                            said = ice.Round; int see = ice.Sees(me); yield return new WaitForSecondsRealtime(2.2f); if (!spoke) yield return Shot("../mini-jeux/unity_machin_bloc.png", false); if (ice.Phase != 0) continue;
                            int row = Enumerable.Range(0, Deck.Rules.Flow.LiveMachin.Lines).First(i => Deck.Rules.Flow.LiveMachin.True(ice.Form[i], see) != (said == 1)); yield return Click(Screen.DebugMachinLine(row)); yield return new WaitForSecondsRealtime(0.3f); if (spoke || Screen.DebugLiveView == null) continue; spoke = true;
                            m = Screen.DebugLiveView.machin; Check(m.said[me] == row && Enumerable.Range(0, m.said.Count).All(q => q == me || m.said[q] < 0 || m.phase > 0), "un clic sur une phrase : elle est choisie, et celles des autres restent cachées"); yield return Shot("../mini-jeux/unity_machin_dit.png", false); continue;
                        }
                        if (m.phase == 1 && ice.Phase == 1 && voted != ice.Round)
                        {
                            voted = ice.Round; yield return new WaitForSecondsRealtime(1.3f); if (!turned) { turned = true; Check(Screen.DebugLiveView != null && Screen.DebugLiveView.machin.said.Any(q => q >= 0), "toutes les phrases se retournent ensemble"); yield return Shot("../mini-jeux/unity_machin_retourne.png", false); }
                            int who = voted == 0 ? (ice.Copy + 1) % ice.N : ice.Copy; yield return Click(Screen.DebugMachinDish(who)); yield return new WaitForSecondsRealtime(0.3f); if (blamed || Screen.DebugLiveView == null) continue; blamed = true;
                            Check(me < Screen.DebugLiveView.machin.votes.Count && Screen.DebugLiveView.machin.votes[me] == who, "un clic sur une coupelle : je montre ce sang, et mon médaillon s'y pose"); yield return Shot("../mini-jeux/unity_machin_accuse.png", false); continue;
                        }
                        yield return null;
                    }
                    Check(spoke && blamed && marks > 0, "j'ai parlé, puis montré un sang : " + (Screen.DebugLiveView != null ? Screen.DebugLiveView.machin.found : 0) + " trouvés (aiguille vue : " + needle + ", sang qui bondit vu : " + jumped + ", raté vu : " + calm + ", phrase fausse estampillée : " + stamped + ")");
                }
                else if (id == "seau")
                {
                    // un seul geste : un clic sur un objet, il part par-dessus bord ; sur le savon, il file d'abord à l'autre bout ; sur le dentier, il mord ; sur une clé, elle vole vers l'ami qui l'attend
                    bool threw = false, slid = false, bit = false, opened = false, poured = false; int size = 0;
                    yield return Shot("../mini-jeux/unity_seau_jeu.png", false);
                    for (float t0 = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t0 < 45f && Screen.DebugLiveView != null && game.LiveNow is Deck.Rules.Flow.LiveSeau bath && !bath.Over;)
                    {
                        var s = Screen.DebugLiveView.seau; var tub = s.tub; if (!poured && size > 0 && tub.Count > size + 25) { poured = true; yield return new WaitForSecondsRealtime(0.4f); yield return Shot("../mini-jeux/unity_seau_sac.png", false); if (Screen.DebugLiveView == null) break; s = Screen.DebugLiveView.seau; tub = s.tub; }
                        size = tub.Count; if (me < s.bite.Count && s.bite[me] > 0f) { yield return null; continue; }
                        // du dessus vers le fond, ce qui n'est pas couvert : une clé (son dessin est à gauche), une farce pas encore vue, sinon un objet
                        Vector2 Spot(int k) { float a = tub[k + 4] * Mathf.Deg2Rad, off = tub[k + 1] >= Deck.Rules.Flow.LiveSeau.KeyKind ? 48f : 0f; return new Vector2(tub[k + 2] - off * Mathf.Cos(a), tub[k + 3] - off * Mathf.Sin(a)); }
                        int Pick(System.Func<int, bool> kind) { for (int k = tub.Count - 5; k >= 0; k -= 5) { Vector2 q = Spot(k); if (kind(tub[k + 1]) && Deck.Rules.Flow.LiveSeau.Top(tub, q.x, q.y) == tub[k]) return k; } return -1; }
                        int item = Pick(k => k >= Deck.Rules.Flow.LiveSeau.KeyKind); if (item < 0 && threw && !slid) item = Pick(k => k == Deck.Rules.Flow.LiveSeau.Savon); if (item < 0 && threw && !bit) item = Pick(k => k == Deck.Rules.Flow.LiveSeau.Dentier);
                        if (item < 0) item = Pick(k => k < Deck.Rules.Flow.LiveSeau.KeyKind && k != Deck.Rules.Flow.LiveSeau.Dentier); if (item < 0) { yield return null; continue; }
                        int num = tub[item], kindOf = tub[item + 1], wasX = tub[item + 2], had = bath.Opened, to = kindOf >= Deck.Rules.Flow.LiveSeau.KeyKind ? s.shapes.IndexOf(kindOf - Deck.Rules.Flow.LiveSeau.KeyKind) : -1; Vector2 at = Spot(item);
                        yield return Click(at); yield return new WaitForSecondsRealtime(0.2f); if (Screen.DebugLiveView == null) break; s = Screen.DebugLiveView.seau; int where = -1; for (int k = 0; k < s.tub.Count; k += 5) if (s.tub[k] == num) where = k;
                        if (to >= 0)
                        {
                            if (opened) continue; bool flew = s.flights.Any(v => v.from == me && v.to == to); yield return Shot("../mini-jeux/unity_seau_vole.png", false); yield return new WaitForSecondsRealtime(0.5f); if (Screen.DebugLiveView == null) break;
                            opened = bath.Opened > had; if (opened) { Check(flew, "un clic sur une clé : elle vole toute seule jusqu'à l'ami qui l'attend, et son cadenas s'ouvre"); yield return Shot("../mini-jeux/unity_seau_ouvre.png", false); }
                        }
                        else if (kindOf == Deck.Rules.Flow.LiveSeau.Savon && !slid && where >= 0) { slid = true; Check(Mathf.Abs(s.tub[where + 2] - wasX) > 200, "un clic sur le savon : il file à l'autre bout de la baignoire"); yield return Shot("../mini-jeux/unity_seau_glisse.png", false); }
                        else if (kindOf == Deck.Rules.Flow.LiveSeau.Dentier && s.bite[me] > 0f) { bit = true; Check(where < 0, "un clic sur le dentier : il me mord, et tout le monde le voit"); yield return Shot("../mini-jeux/unity_seau_mord.png", false); }
                        else if (!threw && where < 0) { threw = true; Check(true, "un clic sur un objet : il part par-dessus bord"); }
                    }
                    SendMouse(new Vector2(1740f, 780f), false, false);
                    Check(threw && opened, "j'ai jeté des objets et libéré un ami : " + (Screen.DebugLiveView != null ? Screen.DebugLiveView.seau.opened : 0) + " cadenas ouverts, " + (Screen.DebugLiveView != null ? Screen.DebugLiveView.seau.freed : 0) + " joueurs libres (savon vu : " + slid + ", dentier : " + bit + ", sac : " + poured + ")");
                }
                else if (id == "passager")
                {
                    // un clic dans un couloir : mon bocal y va ; un clic sur Salem : il lui court après ; Salem dans les bras de quelqu'un : un clic sur la navette
                    var post = new Vector2(Deck.Rules.Flow.Vaisseau.X[3], Deck.Rules.Flow.Vaisseau.Y[3]); var ship = new Vector2(150f, 540f); bool went = false, hugged = false, blind = false, caught = false, held = false, near = false; float again = 0f;
                    yield return Shot("../mini-jeux/unity_passager_jeu.png", false);
                    for (float t0 = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t0 < 60f && Screen.DebugLiveView != null && !Screen.DebugLiveView.over;)
                    {
                        var p = Screen.DebugLiveView.passager; float now = Time.realtimeSinceStartup; if (me >= p.state.Count) { yield return null; continue; }
                        if (!blind && p.state[me] == 1) { blind = true; yield return new WaitForSecondsRealtime(0.4f); yield return Shot("../mini-jeux/unity_passager_moi.png", false); continue; }
                        if (!hugged && p.state[me] != 1 && p.state.Contains(1)) { hugged = true; yield return new WaitForSecondsRealtime(0.4f); yield return Shot("../mini-jeux/unity_passager_calin.png", false); continue; }
                        if (!caught && p.cat == 3) { caught = true; yield return new WaitForSecondsRealtime(0.3f); yield return Shot("../mini-jeux/unity_passager_attrape.png", false); continue; }
                        var at = new Vector2(p.xs[me], p.ys[me]); if (!held && p.carrier == me) { held = true; yield return Click(ship); yield return new WaitForSecondsRealtime(0.8f); yield return Shot("../mini-jeux/unity_passager_je_porte.png", false); continue; }
                        if (!near && p.state[me] == 0 && p.nap <= 0f && (at - new Vector2(p.foeX, p.foeY)).magnitude < 200f) { near = true; yield return Shot("../mini-jeux/unity_passager_tout_pres.png", false); continue; }
                        went |= (at - post).magnitude < 40f;
                        if (now > again && p.state[me] == 0) { again = now + (went ? 0.8f : 3f); yield return Click(!went ? post : p.cat == 3 ? ship : new Vector2(p.catX, p.catY)); continue; }
                        yield return null;
                    }
                    Check(went, "un clic dans un couloir : mon bocal y va"); Check(caught || hugged, "la table court après Salem (attrapé : " + caught + ", par moi : " + held + ", câlin vu : " + hugged + ", j'en ai eu un : " + blind + ")");
                }
                else if (id == "cube")
                {
                    // un œil me regarde : un clic, et ma croix s'y pose ; puis un clic sur la bonne porte, et mon médaillon y va
                    bool crossed = false, picked = false, passed = false, mixed = false, looked = false; float again = 0f;
                    for (float w = 0f; w < 4f && Screen.DebugLiveView != null && Screen.DebugLiveView.cube.phase < 1; w += 0.05f) yield return new WaitForSecondsRealtime(0.05f);
                    yield return new WaitForSecondsRealtime(0.4f); yield return Shot("../mini-jeux/unity_cube_jeu.png", false);
                    for (float t0 = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t0 < 70f && Screen.DebugLiveView != null && !Screen.DebugLiveView.over && game.LiveNow is Deck.Rules.Flow.LiveCube deck;)
                    {
                        var c = Screen.DebugLiveView.cube; float now = Time.realtimeSinceStartup; if (me >= c.picks.Count) { yield return null; continue; }
                        if (c.phase == 3)
                        {
                            if (c.good && !passed) { passed = true; yield return new WaitForSecondsRealtime(0.95f); yield return Shot("../mini-jeux/unity_cube_passe.png", false); }
                            else if (!c.good && !mixed) { mixed = true; yield return new WaitForSecondsRealtime(1.7f); yield return Shot("../mini-jeux/unity_cube_rate.png", false); }
                            yield return null; continue;
                        }
                        int eye = c.looks.IndexOf(1);
                        if (c.phase == 1 && c.crosses[me] < 0 && eye >= 0 && now > again)
                        {
                            if (!looked && c.room > 0) { looked = true; yield return new WaitForSecondsRealtime(0.15f); yield return Shot("../mini-jeux/unity_cube_yeux.png", false); }
                            again = now + 0.5f; yield return Click(Screen.DebugCubeDoor(eye)); yield return new WaitForSecondsRealtime(0.35f); if (Screen.DebugLiveView == null) break; if (crossed) continue;
                            crossed = true; Check(Screen.DebugLiveView.cube.crosses[me] == eye, "un clic sur la porte qui me regarde : ma croix s'y pose, pour toute la table"); yield return Shot("../mini-jeux/unity_cube_croix.png", false); continue;
                        }
                        if (c.phase == 2 && c.picks[me] != deck.Safe && now > again)
                        {
                            again = now + 0.6f; yield return Click(Screen.DebugCubeDoor(deck.Safe)); yield return new WaitForSecondsRealtime(0.4f); if (Screen.DebugLiveView == null) break;
                            if (!picked && Screen.DebugLiveView.cube.picks[me] == deck.Safe) { picked = true; yield return Shot("../mini-jeux/unity_cube_choix.png", false); } continue;
                        }
                        yield return null;
                    }
                    SendMouse(new Vector2(960f, 40f), false, false);
                    Check(crossed && picked, "j'ai mis ma croix, puis choisi la sortie : " + (Screen.DebugLiveView != null ? Screen.DebugLiveView.cube.passed : 0) + " salles passées (salle passée vue : " + passed + ", salle ratée vue : " + mixed + ")");
                }
                else if (id == "bois")
                {
                    // un clic, et je me retourne (pour rien, puis nez à nez) ; la caméra dans les pattes : mon cadre suit la souris, une flèche dit où elle est, clic droit sur celui qu'elle guette ; une fois, je me laisse prendre
                    const int sits = Deck.Rules.Flow.LiveBois.Sits, back = Deck.Rules.Flow.LiveBois.Turned, corner = Deck.Rules.Flow.LiveBois.Corner; bool alone = false, dizzy = false, lost = false, framed = false, cried = false, blind = false, boo = false, clawed = false, wall = false, passes = false, given = false; float again = 0f; int held = -1;
                    yield return new WaitForSecondsRealtime(0.4f); yield return Shot("../mini-jeux/unity_bois_jeu.png", false);
                    for (float t0 = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t0 < 60f && Screen.DebugLiveView != null && !Screen.DebugLiveView.over && game.LiveNow is Deck.Rules.Flow.LiveBois wood;)
                    {
                        var b = Screen.DebugLiveView.bois; float now = Time.realtimeSinceStartup; if (me >= b.poses.Count) { yield return null; continue; }
                        int pose = b.poses[me]; bool looms = wood.She == Deck.Rules.Flow.LiveBois.Loom, mine = looms && wood.Target == me; if (b.holder >= 0 && held >= 0 && b.holder != held) passes = true; if (b.holder >= 0) held = b.holder;
                        if (pose == corner) { if (!wall) { wall = true; yield return new WaitForSecondsRealtime(2.2f); yield return Shot("../mini-jeux/unity_bois_coin.png", false); } yield return null; continue; }
                        if (b.holder == me)
                        {
                            if (!given) { given = true; SendMouse(new Vector2(wood.X, wood.Y + 10f), false, false); yield return new WaitForSecondsRealtime(0.35f); yield return Shot("../mini-jeux/unity_bois_a_toi.png", false); continue; }
                            if (mine)
                            {
                                if (!blind) { SendMouse(Screen.DebugBoisSeat(me), false, false); yield return new WaitForSecondsRealtime(1f); if (Screen.DebugLiveView == null) break; blind = Screen.DebugLiveView.bois.holder == me && !Screen.DebugLiveView.bois.she; yield return Shot("../mini-jeux/unity_bois_dos.png", false); }   // dans mon propre dos : de la neige, et un point d'interrogation
                                if (pose == sits && now > again) { again = now + 0.4f; yield return Click(Screen.DebugBoisSeat(me)); yield return new WaitForSecondsRealtime(0.4f); if (Screen.DebugLiveView != null && !boo && Screen.DebugLiveView.bois.there) { boo = true; yield return Shot("../mini-jeux/unity_bois_bouh.png", false); } } yield return null; continue;
                            }
                            if (!lost && b.she) { SendMouse(new Vector2(wood.X < 960f ? 1560f : 360f, 430f), false, false); yield return new WaitForSecondsRealtime(0.6f); if (Screen.DebugLiveView == null) break; lost = Screen.DebugLiveView.bois.holder == me && !Screen.DebugLiveView.bois.rolling; yield return Shot("../mini-jeux/unity_bois_fleche.png", false); continue; }
                            SendMouse(new Vector2(wood.X, wood.Y + 10f), false, false); yield return null;
                            if (b.rolling && !framed) { framed = true; again = now; Check(b.she, "elle est dans mon cadre : je la vois, et la bande tourne"); yield return Shot("../mini-jeux/unity_bois_viseur.png", false); }
                            if (looms && b.behind >= 0 && now - again > 0.9f)
                            {
                                again = now; int who = wood.Target; yield return Click(Screen.DebugBoisSeat(who), true); yield return new WaitForSecondsRealtime(0.25f); if (cried || Screen.DebugLiveView == null) continue;
                                cried = true; Check(Screen.DebugLiveView.bois.calls.Any(c => c.seat == me && c.to == who) && Screen.DebugLiveView.barks.Any(k => k.seat == me), "clic droit sur celui qu'elle guette : je crie son nom"); yield return Shot("../mini-jeux/unity_bois_crie.png", false);
                            }
                            continue;
                        }
                        SendMouse(new Vector2(960f, 330f), false, false);
                        if (pose == sits && !alone && wood.Target != me && b.holder >= 0)
                        {
                            alone = true; yield return Click(new Vector2(960f, 330f)); yield return new WaitForSecondsRealtime(0.55f); if (Screen.DebugLiveView == null) break;
                            Check(Screen.DebugLiveView.bois.poses[me] == back && !Screen.DebugLiveView.bois.there, "un clic pour rien : je me retourne, et il n'y a qu'un champignon"); yield return Shot("../mini-jeux/unity_bois_personne.png", false); continue;
                        }
                        if (pose == Deck.Rules.Flow.LiveBois.Dizzy && !dizzy) { dizzy = true; yield return new WaitForSecondsRealtime(0.5f); yield return Shot("../mini-jeux/unity_bois_tournis.png", false); continue; }
                        if (mine && b.claws > 0.55f && !clawed) { clawed = true; yield return Shot("../mini-jeux/unity_bois_doigts.png", false); }
                        if (mine && pose == sits && wall && now > again)
                        {
                            again = now + 0.4f; yield return Click(new Vector2(960f, 330f)); yield return new WaitForSecondsRealtime(0.4f); if (Screen.DebugLiveView == null) break;
                            if (!boo && Screen.DebugLiveView.bois.there) { boo = true; yield return Shot("../mini-jeux/unity_bois_bouh.png", false); } continue;
                        }
                        yield return null;
                    }
                    SendMouse(new Vector2(960f, 40f), false, false);
                    Check(alone && framed && cried && passes, "je me suis retourné, j'ai filmé la Maîtresse, crié un nom, et la caméra a changé de pattes (nez à nez : " + boo + ", ses doigts : " + clawed + ", au coin : " + wall + ", hors du cadre : " + lost + ", dans mon dos : " + blind + ")");
                }
                else if (id == "chaine")
                {
                    // ma patte arrive doucement à côté du fantôme : je le vois dans mon rond ; je le touche, et toute la table le voit ; je frotte trop vite, il a peur et je prends le jus ;
                    // ensuite je le suis, les robots arrivent, et on le tire de la télé ; vers la fin, ils sont deux
                    bool seen = false, mineOn = false, afraid = false, together = false, pulled = false, aired = false, twin = false; Vector2 hand = new Vector2(845f, 700f); float near = 0f; SendMouse(hand, false, false);
                    yield return new WaitForSecondsRealtime(0.4f); yield return Shot("../mini-jeux/unity_chaine_jeu.png", false); float last = Time.realtimeSinceStartup;
                    for (float t0 = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t0 < 66f && Screen.DebugLiveView != null && !Screen.DebugLiveView.over && game.LiveNow is Deck.Rules.Flow.LiveChaine tv;)
                    {
                        var c = Screen.DebugLiveView.chaine; float now = Time.realtimeSinceStartup, dt = Mathf.Min(0.25f, now - last); last = now; if (me >= c.px.Count) { yield return null; continue; }
                        if (tv.Showing) { near = 0f; if (!aired) { aired = true; yield return new WaitForSecondsRealtime(0.5f); yield return Shot("../mini-jeux/unity_chaine_emission.png", false); } yield return null; continue; }
                        var prey = tv.Things.OrderByDescending(t => t.hands.Count(h => h != me)).ThenBy(t => Vector2.Distance(hand, new Vector2(t.x, t.y))).FirstOrDefault(); if (prey == null) { yield return null; continue; }
                        var at = new Vector2(prey.x, prey.y); float side = prey.x > 845f ? -1f : 1f; Vector2 aim = at + (seen ? new Vector2(34f * side, 60f) : new Vector2(128f * side, 40f)); float away = Vector2.Distance(hand, aim);
                        hand = Vector2.MoveTowards(hand, aim, (away > 240f ? 850f : 420f) * dt); SendMouse(hand, false, false); near = away < 24f ? near + dt : 0f; if (tv.Shocked(me) || near < 0.25f) { yield return null; continue; }
                        if (!seen) { seen = true; Check(c.ghosts.Any(g => g.id == prey.id) || Screen.DebugLiveView.chaine.ghosts.Count > 0, "tout près de ma patte la neige se calme, et le fantôme s'y voit"); yield return Shot("../mini-jeux/unity_chaine_fantome.png", false); continue; }
                        var held = c.ghosts.FirstOrDefault(g => g.id == prey.id); if (held == null || !held.hands.Contains(me)) { yield return null; continue; }
                        if (!mineOn) { mineOn = true; Check(true, "ma patte le touche : toute la table le voit"); yield return Shot("../mini-jeux/unity_chaine_tenu.png", false); continue; }
                        if (!afraid && pulled)
                        {
                            afraid = true; int fled = c.fled, had = c.caught; for (float w = 0f; w < 0.7f && Screen.DebugLiveView != null && Screen.DebugLiveView.chaine.fled == fled && Screen.DebugLiveView.chaine.caught == had; w += Time.unscaledDeltaTime) { side = -side; hand = at + new Vector2(95f * side, 0f); SendMouse(at + new Vector2(260f * side, 0f), false, false); yield return null; SendMouse(hand, false, false); yield return null; }
                            if (Screen.DebugLiveView == null || Screen.DebugLiveView.chaine.caught > had) { afraid = false; continue; }
                            Check(Screen.DebugLiveView.chaine.fled > fled, "une patte qui frotte trop vite : il a peur, et il se sauve"); yield return Shot("../mini-jeux/unity_chaine_peur.png", false); yield return new WaitForSecondsRealtime(0.3f); Check(tv.ScaresOf(me) > 0, "et c'est ma patte qui a pris le jus"); yield return Shot("../mini-jeux/unity_chaine_jus.png", false); near = 0f; last = Time.realtimeSinceStartup; continue;
                        }
                        if (c.ghosts.Count(g => g.hands.Count > 0) > 1 && !twin) { twin = true; yield return Shot("../mini-jeux/unity_chaine_deux.png", false); continue; }
                        if (held.hands.Count >= c.need && !together) { together = true; yield return Shot("../mini-jeux/unity_chaine_ensemble.png", false); continue; }
                        if (c.caught > 0 && !pulled) pulled = true;
                        yield return null; if (Screen.DebugLiveView != null && Screen.DebugLiveView.chaine.caught > c.caught && !pulled) { pulled = true; yield return Shot("../mini-jeux/unity_chaine_attrape.png", false); }
                    }
                    SendMouse(new Vector2(960f, 40f), false, false); int freed = Screen.DebugLiveView != null ? Screen.DebugLiveView.chaine.freed : 0;
                    Check(seen && mineOn && freed > 0, "j'ai trouvé le fantôme, et à plusieurs pattes on l'a tiré de la télé (chaînes : " + freed + ", ensemble : " + together + ", peur : " + afraid + ", deux fantômes touchés : " + twin + ")");
                }
                else if (id == "tricycle")
                {
                    // je me sers de ma commande : une voie à gauche, une voie à droite, ou un coup de pédale quand la mienne s'allume ; à chaque virage, les commandes changent de pattes
                    const int left = Deck.Rules.Flow.LiveTricycle.Left, foot = Deck.Rules.Flow.LiveTricycle.LeftFoot, feet = Deck.Rules.Flow.LiveTricycle.BothFeet, rolls = Deck.Rules.Flow.LiveTricycle.Roll, cat = Deck.Rules.Flow.LiveTricycle.Cat; var mid = new Vector2(960f, 540f); var jobs = new HashSet<int>();
                    bool bend = false, table = false, parquet = false, word = false, soup = false, arrow = false, salem = false, turned = false, pushed = false, card = false; int mine = -1, room = -1, laps = 0; float next = 0f;
                    yield return new WaitForSecondsRealtime(0.4f); yield return Shot("../mini-jeux/unity_tricycle_jeu.png", false);
                    for (float t0 = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t0 < 66f && Screen.DebugLiveView != null && !Screen.DebugLiveView.over && game.LiveNow is Deck.Rules.Flow.LiveTricycle tv;)
                    {
                        var c = Screen.DebugLiveView.tricycle; float now = Time.realtimeSinceStartup;
                        if (c.phase == Deck.Rules.Flow.LiveTricycle.Bend && !bend) { bend = true; yield return new WaitForSecondsRealtime(0.3f); yield return Shot("../mini-jeux/unity_tricycle_virage.png", false); continue; }
                        if (c.phase == Deck.Rules.Flow.LiveTricycle.Table && !table) { table = true; yield return new WaitForSecondsRealtime(1.1f); yield return Shot("../mini-jeux/unity_tricycle_table.png", false); continue; }
                        if (c.mine != mine) { if (c.room != room) laps++; room = c.room; mine = c.mine; jobs.Add(mine); if (laps == 2 && !card) { card = true; yield return new WaitForSecondsRealtime(1.2f); yield return Shot("../mini-jeux/unity_tricycle_change.png", false); } continue; }   // une nouvelle commande : la pancarte vient au milieu
                        if (c.phase != rolls || now < next) { yield return null; continue; }
                        if (Deck.Rules.Flow.LiveTricycle.Wax(c.room) && c.s > 5f && !parquet) { parquet = true; yield return Shot("../mini-jeux/unity_tricycle_parquet.png", false); continue; }
                        if (c.way != 0 && c.len - c.s < 6f && !arrow) { arrow = true; Check(c.way == tv.WayOf(tv.Room), "la flèche du bout montre le bon côté"); yield return Shot("../mini-jeux/unity_tricycle_fleche.png", false); continue; }
                        if (c.room == 3 && c.len - c.s < 7f && !word) { word = true; yield return Shot("../mini-jeux/unity_tricycle_mot.png", false); continue; }   // le mot peint au fond du quatrième couloir, à l'envers dans le miroir
                        if (c.things.Any(q => q.kind == cat && !q.gone && q.s - c.s > 1.5f && q.s - c.s < 5f) && !salem) { salem = true; yield return Shot("../mini-jeux/unity_tricycle_salem.png", false); continue; }
                        if (c.gap < 4f && !soup) { soup = true; yield return Shot("../mini-jeux/unity_tricycle_soupe.png", false); continue; }
                        if (mine >= foot)
                        {
                            if (mine != feet && c.foot != mine - foot) { yield return null; continue; }   // pas encore mon tour : elle est éteinte
                            int pushes = c.pushes; yield return Click(mid); next = now + 0.2f; if (pushed) continue; yield return new WaitForSecondsRealtime(0.15f); if (Screen.DebugLiveView == null) break;
                            pushed = true; Check(Screen.DebugLiveView.tricycle.pushes > pushes, "ma pédale est allumée, un clic : elle descend"); yield return Shot("../mini-jeux/unity_tricycle_pedales.png", false); continue;
                        }
                        // je tiens une poignée : si la route est barrée, ou si la flèche est de mon côté, un clic
                        var thing = tv.Things.Where(q => !q.gone && q.s > tv.S - 0.2f).OrderBy(q => q.s).FirstOrDefault(); bool ahead = thing != null && thing.s - tv.S < 6.5f; int lane = tv.LaneNow, way = mine == left ? -1 : 1;
                        bool Free(int l) => !ahead || !tv.Things.Any(q => !q.gone && Mathf.Abs(q.s - thing.s) < 0.6f && Mathf.Abs(l * Deck.Rules.Flow.LiveTricycle.Lane - q.x) < Deck.Rules.Flow.LiveTricycle.HalfOf(q.kind) + Deck.Rules.Flow.LiveTricycle.Wide);
                        bool go = Mathf.Abs(lane + way) <= 1 && (ahead ? !Free(lane) && (Free(lane + way) || lane == -way) : c.way == way && lane != way && c.len - c.s < 9f); if (!go) { yield return null; continue; }
                        int turns = c.lefts + c.rights; yield return Click(mid); next = now + 0.4f; if (turned) continue; yield return new WaitForSecondsRealtime(0.2f); if (Screen.DebugLiveView == null) break;
                        c = Screen.DebugLiveView.tricycle; if (c.phase != rolls || c.room != room || c.mine != mine) continue;   // un virage ou un mur est passé avant mon clic
                        turned = true; Check(c.lefts + c.rights > turns, "un clic : on change de voie, et ma poignée s'allume pour tout le monde"); yield return Shot("../mini-jeux/unity_tricycle_poignee.png", false);
                    }
                    SendMouse(new Vector2(960f, 40f), false, false);
                    Check(laps > 1 && jobs.Count > 1 && (turned || pushed), "on a changé de couloir, et ma commande a changé (commandes tenues : " + jobs.Count + ", couloirs : " + laps + ", poignée : " + turned + ", pédale : " + pushed + ", flèche : " + arrow + ", Salem : " + salem + ", virage : " + bend + ", dîner : " + table + ", soupe tout près : " + soup + ")");
                }
                else if (id == "borgne")
                {
                    // l'autre moitié est chez un ami : je la lui montre ; elle est chez moi : il faut qu'un ami me la montre (il le fait ici pour l'essai), et je la joue ; une fois, il m'en montre une fausse, et je le crois
                    bool showed = false, waits = false, played = false, wrong = false; int tries = 0; float again = 0f, seen = 0f; int step = -1; var rest = new Vector2(960f, 640f);
                    yield return new WaitForSecondsRealtime(1.1f); yield return Shot("../mini-jeux/unity_borgne_jeu.png", false);
                    var b0 = Screen.DebugLiveView != null ? Screen.DebugLiveView.borgne : null; Check(b0 != null && Enumerable.Range(0, b0.hands.Count).All(k => b0.hands[k].back == (k / 3 == me && !b0.bare)), "je vois les cartes des autres, et seulement le dos des miennes (possédé : " + (b0 != null && b0.bare) + ")");
                    void Show(int from, int seat, int slot) => game.LiveNow.Input(from, new Deck.Rules.Flow.LiveInput(960f, 700f, false, Deck.Rules.Flow.LiveBorgne.Show + 3 * seat + slot));
                    for (float t0 = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t0 < 66f && Screen.DebugLiveView != null && !Screen.DebugLiveView.over && game.LiveNow is Deck.Rules.Flow.LiveBorgne pirate;)
                    {
                        var b = Screen.DebugLiveView.borgne; float now = Time.realtimeSinceStartup; int friend = (me + 1) % game.Run.Party.Count; if (b.placed != step) { step = b.placed; seen = now; }
                        if (!pirate.Ready || !b.ready || now - seen < 1.3f || !pirate.Find(pirate.Placed + 1, false, out int seat, out int slot)) { SendMouse(rest, false, false); yield return null; continue; }   // le dessin suivant arrive : un clic ne compte pas
                        if (!waits && !b.shows.Any(q => q.to == me))
                        {
                            // une des miennes, que personne ne montre : il ne se passe rien, et l'écran me dit d'attendre
                            int before = b.bad + b.placed; yield return Click(Screen.DebugBorgneSlot(me, 0)); yield return new WaitForSecondsRealtime(0.2f); if (Screen.DebugLiveView == null) break; b = Screen.DebugLiveView.borgne; if (b.seat == me && b.bad + b.placed != before) continue;
                            waits = true; Check(b.seat != me || b.bad + b.placed == before, "une des miennes, que personne ne me montre : elle ne part pas"); yield return Shot("../mini-jeux/unity_borgne_attends.png", false); continue;
                        }
                        if (b.placed >= 2 && b.floor >= 2 && !wrong && tries < 6)
                        {
                            // un ami m'en montre une fausse, et je le crois
                            tries++; int bad = b.bad, floor = b.floor, no = Enumerable.Range(0, Deck.Rules.Flow.LiveBorgne.Slots).First(k => !(seat == me && slot == k) && !pirate.Crossed(me, k)); Show(friend, me, no); yield return new WaitForSecondsRealtime(0.5f); yield return Shot("../mini-jeux/unity_borgne_mensonge.png", false);
                            yield return Click(Screen.DebugBorgneSlot(me, no)); yield return new WaitForSecondsRealtime(0.5f); if (Screen.DebugLiveView == null) break; b = Screen.DebugLiveView.borgne; if (b.bad == bad || b.seat != me) continue;
                            wrong = true; Check(b.floor < floor && b.told.Contains(friend), "j'en joue une mauvaise : fausse note, une dalle tombe, et l'on sait qui me l'avait montrée"); yield return Shot("../mini-jeux/unity_borgne_faux.png", false); yield return new WaitForSecondsRealtime(0.8f); yield return Shot("../mini-jeux/unity_borgne_perroquet.png", false); continue;
                        }
                        if (seat == me && now - again > 1.2f)
                        {
                            again = now; int placed = b.placed; if (!b.shows.Any(q => q.to == me && q.slot == slot)) Show(friend, me, slot); yield return new WaitForSecondsRealtime(0.45f); if (Screen.DebugLiveView == null) break; if (!played) yield return Shot("../mini-jeux/unity_borgne_demande.png", false);
                            yield return Click(Screen.DebugBorgneSlot(me, slot)); yield return new WaitForSecondsRealtime(0.16f); if (Screen.DebugLiveView == null) break;
                            if (!played) { if (Screen.DebugLiveView.borgne.placed == placed) { yield return new WaitForSecondsRealtime(0.2f); if (Screen.DebugLiveView == null) break; } played = true; yield return Shot("../mini-jeux/unity_borgne_vole.png", false); yield return new WaitForSecondsRealtime(0.22f); yield return Shot("../mini-jeux/unity_borgne_recolle.png", false); Check(Screen.DebugLiveView != null && Screen.DebugLiveView.borgne.placed > placed, "on me la montre, je la joue : le dessin se recolle, et la porte s'ouvre d'un cran"); } continue;
                        }
                        if (seat != me && now - again > 2.6f)
                        {
                            again = now; int placed = b.placed; yield return Click(Screen.DebugBorgneSlot(seat, slot)); yield return new WaitForSecondsRealtime(0.25f); if (showed || Screen.DebugLiveView == null) continue; b = Screen.DebugLiveView.borgne;
                            showed = b.placed > placed || b.shows.Any(q => q.seat == me && q.to == seat && q.slot == slot); Check(showed, "un clic sur la carte d'un ami : ma patte la lui montre"); yield return Shot("../mini-jeux/unity_borgne_montre.png", false); continue;
                        }
                        yield return null;
                    }
                    SendMouse(new Vector2(960f, 40f), false, false);
                    Check(showed && played, "j'ai montré la carte d'un ami et joué une des miennes (une mauvaise exprès : " + wrong + ", dessins : " + (Screen.DebugLiveView != null ? Screen.DebugLiveView.borgne.placed : 0) + " sur " + Deck.Rules.Flow.LiveBorgne.Goal + ")");
                }
                else if (id == "sacre")
                {
                    // clic n'importe où quand la guirlande arrive : je saute ; clic droit sur un ami, juste avant qu'elle soit sur lui : je tire son ruban ; puis je ne saute plus, exprès, et je perds une fleur
                    bool hopped = false, tugged = false, fell = false, turned = false, bear = false, two = false, nap = false; int flowers = Deck.Rules.Flow.LiveSacre.Lives, turns = 0, hops = 0, tugs = 0, tries = 0; float again = 0f; var sky = new Vector2(300f, 170f);
                    // dans combien de temps une guirlande arrive sous un danseur, si elle continue comme elle va
                    float Before(Deck.Rules.Flow.SacreV v, int s) { float best = 9f; for (int k = 0; k < (v.grow > 0f ? 2 : 1); k++) best = Mathf.Min(best, Mathf.Repeat((Deck.Rules.Flow.LiveSacre.Spot(s, v.lives.Count) - v.a - k * Mathf.PI) * Mathf.Sign(v.w), 2f * Mathf.PI) / Mathf.Max(0.3f, Mathf.Abs(v.w))); return best; }
                    for (float t0 = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t0 < 70f && Screen.DebugLiveView != null && !Screen.DebugLiveView.over && game.LiveNow is Deck.Rules.Flow.LiveSacre;)
                    {
                        var m = Screen.DebugLiveView.sacre; float now = Time.realtimeSinceStartup, soon = Before(m, me); bool awake = m.lives[me] > 0, up = awake && m.down[me] <= 0f, calm = !awake || soon > 0.95f;   // calme : j'ai le temps d'une photo avant de devoir sauter
                        if (m.lives[me] < flowers) { flowers = m.lives[me]; if (!fell) { fell = true; Check(m.down[me] > 0f, "je n'ai pas sauté : la guirlande me fauche, et ma couronne perd une fleur (il en reste " + flowers + ")"); yield return Shot("../mini-jeux/unity_sacre_chute.png", false); continue; } }
                        if (!awake && !nap) { nap = true; yield return new WaitForSecondsRealtime(1f); yield return Shot("../mini-jeux/unity_sacre_dodo.png", false); continue; }
                        if (m.hint != 0 && !bear && calm) { bear = true; yield return Shot("../mini-jeux/unity_sacre_ours.png", false); continue; }   // l'ours, derrière, regarde d'où elle va revenir
                        if (m.turns != turns && calm) { turns = m.turns; if (!turned) { turned = true; yield return Shot("../mini-jeux/unity_sacre_demi_tour.png", false); continue; } }
                        if (m.grow >= 1f && !two && calm) { two = true; yield return Shot("../mini-jeux/unity_sacre_deux.png", false); continue; }
                        if (up && m.air[me] < 0f && soon < 0.42f && now - again > 0.7f && (fell || !hopped || !tugged || m.lives[me] < 2))
                        {
                            bool free = m.by[me] < 0; again = now; hops++; yield return Click(sky); if (hopped || !free) continue; yield return new WaitForSecondsRealtime(0.12f); if (Screen.DebugLiveView == null) break;
                            hopped = true; Check(Screen.DebugLiveView.sacre.air[me] >= 0f, "un clic, n'importe où : je saute"); yield return Shot("../mini-jeux/unity_sacre_saut.png", false); continue;
                        }
                        int to = -1; if (m.wait <= 0f && (!awake || up && soon > 0.8f)) for (int s = 0; s < m.lives.Count; s++) if (s != me && m.lives[s] > 0 && m.down[s] <= 0f && m.slack[s] <= 0f && m.air[s] < 0f && Before(m, s) > 0.34f && Before(m, s) < 0.6f) to = s;
                        if (to >= 0)
                        {
                            yield return Click(Screen.DebugSacreDancer(to), true); tugs++; if (tugged) continue; yield return new WaitForSecondsRealtime(0.12f); if (Screen.DebugLiveView == null) break;
                            if (!Screen.DebugLiveView.sacre.pulls.Any(p => p.seat == me && p.to == to) && ++tries < 6) continue;   // quelqu'un d'autre l'a tiré juste avant, ou il vient de tomber : je recommence
                            tugged = true; Check(Screen.DebugLiveView.sacre.pulls.Any(p => p.seat == me && p.to == to) && Screen.DebugLiveView.sacre.wait > 0f, "clic droit sur " + game.Run.Party[to].Name + " : je tire son ruban, il saute malgré lui, et ma bobine se rembobine"); yield return Shot("../mini-jeux/unity_sacre_ruban.png", false); continue;
                        }
                        yield return null;
                    }
                    SendMouse(new Vector2(960f, 40f), false, false);
                    Check(hopped && tugged && fell, "j'ai sauté, tiré un ruban et perdu une fleur (sauts : " + hops + ", rubans : " + tugs + ", fleurs qui me restent : " + flowers + ", l'ours a prévenu : " + bear + ", demi-tours : " + turns + ", deux guirlandes : " + two + ", endormi : " + nap + ")");
                }
                else if (id == "manon")
                {
                    // sur un M, je clique ; sur un W, je ne touche à rien, et la première fois je le crie au clic droit ; ensuite je clique exprès sur un W : la tondeuse. Possédé, je tire aussi la corde
                    var man = (Deck.Rules.Flow.LiveManon)game.LiveNow; var calm = new Vector2(1010f, 660f); string[] names = { "bele", "patte", "ciel", "yeux", "reveil", "traitre", "lapin", "casquette", "rond", "saute" }; var kinds = new HashSet<int>(); bool devil = View(me).isTraitor;
                    bool cried = false, held = false, wantsWrong = false, shorn = false, pulled = false, flipped = false, spun = false; int no = -1, clicks = 0, turns = 0, obeyed = 0; float at = 0f; SendMouse(calm, false, false);
                    for (float t0 = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t0 < 90f && Screen.DebugLiveView != null && !Screen.DebugLiveView.over && !man.Over;)
                    {
                        var m = Screen.DebugLiveView.manon; float now = Time.realtimeSinceStartup;
                        if (m.phase == 0 && m.no >= 1 && !spun && m.left < 0.9f) { spun = true; int did = m.no; yield return Click(calm); yield return new WaitForSecondsRealtime(0.1f); if (Screen.DebugLiveView == null) break; m = Screen.DebugLiveView.manon; Check(m.no != did || m.did[me] == 0, "je clique pendant qu'elle tourne : cela ne compte pas"); yield return Shot("../mini-jeux/unity_manon_tourne.png", false); continue; }
                        if (m.phase == 2 && m.no == no)
                        {
                            no = m.no + 100; bool w = m.letter == Deck.Rules.Flow.LiveManon.LetterW; yield return new WaitForSecondsRealtime(0.45f); if (Screen.DebugLiveView == null) break;
                            if (w && !held && m.did[me] == 0) { held = true; Check(Screen.DebugLiveView.manon.wool[me] == 0, "c'était W, je n'ai touché à rien : ma laine est toute là"); yield return Shot("../mini-jeux/unity_manon_verdict_w.png", false); }
                            else if (!w && obeyed == 1) yield return Shot("../mini-jeux/unity_manon_verdict_m.png", false);
                            continue;
                        }
                        if (m.phase != 1) { yield return null; continue; }
                        if (m.no != no) { no = m.no; at = now; clicks = 0; turns = 0; }
                        float t = now - at; bool isW = m.letter == Deck.Rules.Flow.LiveManon.LetterW; int kind = m.kind;
                        if (m.turns != turns) { turns = m.turns; if (!flipped && m.pulls == 0) { flipped = true; yield return new WaitForSecondsRealtime(0.3f); yield return Shot("../mini-jeux/unity_manon_retourne_" + (isW ? "w" : "m") + ".png", false); continue; } }
                        if (isW && !cried && t > 0.5f)
                        {
                            yield return Click(calm, true); yield return new WaitForSecondsRealtime(0.25f); if (Screen.DebugLiveView == null) break;
                            cried = Screen.DebugLiveView.barks.Any(b => b.seat == me && b.text == Deck.Rules.Flow.LiveManon.Shout); Check(cried && Screen.DebugLiveView.manon.did[me] == 0, "clic droit : je crie « " + Deck.Rules.Flow.LiveManon.Shout + " », et ce n'est pas obéir"); yield return Shot("../mini-jeux/unity_manon_cri.png", false); wantsWrong = true; continue;
                        }
                        if (devil && !pulled && m.no >= 2 && m.ready && t > 0.4f)
                        {
                            yield return Shot("../mini-jeux/unity_manon_tire.png", false); int before = m.letter, had = m.pulls; yield return Click(Screen.DebugManonRope); yield return new WaitForSecondsRealtime(0.45f); if (Screen.DebugLiveView == null) break; var q = Screen.DebugLiveView.manon;
                            pulled = true; Check(q.pulls == had + 1 && q.rope == Deck.Rules.Flow.LiveManon.Pulls - q.pulls && (q.letter != before || q.no != m.no || q.turns > 1) && q.did[me] != 1, "possédé, je tire la corde : l'enseigne se retourne, et je n'ai pas obéi"); yield return Shot("../mini-jeux/unity_manon_corde.png", false); continue;
                        }
                        if (isW && wantsWrong && !shorn && t > 0.7f && m.did[me] < 2 && m.no >= 2)
                        {
                            yield return Click(calm); yield return new WaitForSecondsRealtime(0.3f); if (Screen.DebugLiveView == null) break; var q = Screen.DebugLiveView.manon; if (q.no != m.no || q.did[me] != 2) continue;
                            shorn = true; Check(q.wool[me] > 0, "je clique sur un W : la tondeuse me prend une touffe (il m'en manque " + q.wool[me] + ")"); yield return Shot("../mini-jeux/unity_manon_tondu.png", false); continue;
                        }
                        if (!isW && t > 0.6f && clicks < 1 && m.did[me] == 0)
                        {
                            clicks++; yield return Click(calm); yield return new WaitForSecondsRealtime(0.32f); if (Screen.DebugLiveView == null) break; var q = Screen.DebugLiveView.manon;
                            if (q.no == m.no && q.turns == turns) { obeyed++; if (kinds.Add(kind)) { Check(q.did[me] == 1, "« " + names[kind] + " » : un clic, et j'obéis"); yield return Shot("../mini-jeux/unity_manon_ordre_" + names[kind] + ".png", false); } }
                            continue;
                        }
                        if (isW && t > 0.75f && kinds.Add(kind)) { yield return Shot("../mini-jeux/unity_manon_faux_" + names[kind] + ".png", false); continue; }
                        yield return null;
                    }
                    SendMouse(calm, false, false); Check(kinds.Count >= 6 && cried && held && shorn && spun && obeyed >= 3 && (pulled || !devil), "MAnon : " + kinds.Count + " ordres sur dix vus, " + obeyed + " obéis, " + man.Good + " réussis (crié : " + cried + ", tenu sur un W : " + held + ", tondu exprès : " + shorn + (devil ? ", possédé, corde tirée : " + pulled : "") + ", retournée : " + flipped + ")");
                    Check(devil || Screen.DebugLiveView == null || Screen.DebugLiveView.manon.rope == -1, "la corde n'est montrée qu'au possédé");
                }
                else
                {
                    // une mascotte à la télé : je clique la télé, et l'autre est prévenu ; on me sonne : je clique ma porte ; puis je la ferme pour rien, exprès, et elle se coince ; à la fin, je ne fais plus rien, pour qu'une mascotte entre
                    var watch = (Deck.Rules.Flow.LiveGarde)game.LiveNow; const int Salem = Deck.Rules.Flow.LiveGarde.Cat; bool jeu = false, eyes = false, near = false, cat = false, warned = false, shut = false, bong = false, behind = false, jammed = false, scare = false, why = false, sofa = false; int bumps = 0; float again = 0f;
                    for (float t0 = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t0 < 75f && Screen.DebugLiveView != null && !Screen.DebugLiveView.over && !watch.Over;)
                    {
                        var g = Screen.DebugLiveView.garde; float now = Time.realtimeSinceStartup; if (g.watch.Count == 0) { yield return null; continue; } int door = g.watch[me];
                        if (g.rest > 0f)
                        {
                            if (!scare && g.rest < 0.9f) { scare = true; yield return new WaitForSecondsRealtime(0.25f); yield return Shot("../mini-jeux/unity_garde_bouh.png", false); }
                            if (!why && g.rest > 1.9f) { why = true; Check(g.door >= 0 && g.eye >= 0 && g.inside.Count > 0, "une mascotte est entrée chez " + game.Run.Party[g.door].Name + " : la télé dit qui surveillait (" + game.Run.Party[g.eye].Name + ") et pourquoi"); yield return Shot("../mini-jeux/unity_garde_pourquoi.png", false); }
                            yield return null; continue;
                        }
                        if (why && !sofa) { sofa = true; yield return new WaitForSecondsRealtime(0.5f); yield return Shot("../mini-jeux/unity_garde_canape.png", false); continue; }
                        if (!jeu && g.who >= 0 && g.step == 0) { jeu = eyes = true; yield return Shot("../mini-jeux/unity_garde_jeu.png", false); continue; }
                        if (!cat && g.who == Salem && g.step == 1) { cat = true; yield return Shot("../mini-jeux/unity_garde_salem.png", false); continue; }
                        if (g.eyes && !behind) { behind = true; yield return Shot("../mini-jeux/unity_garde_derriere.png", false); continue; }
                        if (g.hisBong > bumps && !bong) { bong = true; yield return new WaitForSecondsRealtime(0.15f); yield return Shot("../mini-jeux/unity_garde_bong.png", false); continue; } bumps = g.hisBong;
                        if (g.who >= 0 && g.who < Salem && g.step > 0 && g.his == 0 && now - again > 1.6f && (!warned || !why))
                        {
                            again = now; if (!warned) { yield return Shot("../mini-jeux/unity_garde_mascotte.png", false); if (Screen.DebugLiveView == null || Screen.DebugLiveView.garde.watch[me] != door) continue; }
                            yield return Click(Screen.DebugGardeTv); yield return new WaitForSecondsRealtime(0.2f); if (warned || Screen.DebugLiveView == null) continue; string said = game.Run.Party[door].Name.ToUpperInvariant() + ", FERME !";
                            warned = Screen.DebugLiveView.barks.Any(b => b.seat == me && b.text == said); Check(warned, "un clic sur la télé : je préviens, « " + said + " »"); continue;
                        }
                        if (g.who >= 0 && g.who < Salem && g.step == 2 && !near) { near = true; yield return Shot("../mini-jeux/unity_garde_contre.png", false); continue; }
                        if (g.ring > 0 && g.mine == 0 && !shut && g.by >= 0)
                        {
                            yield return Shot("../mini-jeux/unity_garde_sonne.png", false); if (Screen.DebugLiveView == null) break; yield return Click(Screen.DebugGardeDoor); yield return new WaitForSecondsRealtime(0.25f); if (Screen.DebugLiveView == null) break;
                            shut = Screen.DebugLiveView.garde.mine > 0; Check(shut, "un clic sur ma porte : elle se ferme"); yield return Shot("../mini-jeux/unity_garde_porte.png", false); continue;
                        }
                        if (shut && !jammed && g.mine == 0 && !g.eyes && watch.Clock > 14f && watch.WhoAt(me) < 0)
                        {
                            yield return Click(Screen.DebugGardeDoor); yield return new WaitForSecondsRealtime(1.9f); if (Screen.DebugLiveView == null) break; if (Screen.DebugLiveView.garde.mine != 2) { yield return new WaitForSecondsRealtime(1f); continue; }
                            jammed = true; Check(true, "fermée pour rien, ma porte se coince et remonte cran par cran"); yield return Shot("../mini-jeux/unity_garde_coincee.png", false); continue;
                        }
                        yield return null;
                    }
                    Check(warned && eyes, "la Garde : prévenu (" + warned + "), fermé (" + shut + "), coincée (" + jammed + "), Salem vu (" + cat + "), des yeux derrière ma porte (" + behind + "), mascottes entrées : " + watch.Inside);
                }
                Check(Screen.DebugLiveSent > sent + 10 && (!CombatScreen.DebugLiveCry(id) || Screen.DebugLiveBubbles > cries), "ma main part vers l'hôte (" + (Screen.DebugLiveSent - sent) + " fois)" + (CombatScreen.DebugLiveCry(id) ? " et les bulles s'affichent (" + (Screen.DebugLiveBubbles - cries) + ")" : ""));
                for (float w = 0f; w < 70f && game.LiveNow != null && !game.LiveNow.Over; w += 0.1f) yield return new WaitForSecondsRealtime(0.1f);
                yield return new WaitForSecondsRealtime(0.5f); yield return Shot("../mini-jeux/unity_" + id + "_derniere_image.png", false);
                yield return new WaitForSecondsRealtime(1.0f); yield return Shot("../mini-jeux/unity_" + id + "_fin.png", false);
                if (id == "pape") { yield return new WaitForSecondsRealtime(0.8f); yield return Shot("../mini-jeux/unity_pape_balcon.png", false); }   // la dernière photo s'en va : le Pape tire la langue, ou les chaises volent
                if (id == "borgne") { yield return new WaitForSecondsRealtime(1.7f); yield return Shot("../mini-jeux/unity_borgne_pancarte.png", false); }   // la salle du trésor, et ce qui est écrit
                if (id == "sacre") { yield return new WaitForSecondsRealtime(1.5f); yield return Shot("../mini-jeux/unity_sacre_couronne.png", false); }   // la couronne est posée, et quelqu'un remue dans l'ours
                if (id == "manon") for (int i = 0; i < 5; i++) { yield return new WaitForSecondsRealtime(0.55f); yield return Shot("../mini-jeux/unity_manon_tempete_" + i + ".png", false); }   // la goutte, « C'était la tempête. », l'enseigne qui s'emballe, et W
                for (float w = 0f; w < 8f && game.LiveNow != null; w += 0.1f) yield return new WaitForSecondsRealtime(0.1f);
                Check(game.Phase != Deck.Rules.Flow.FlowPhase.Live && game.LivePlayed.Count > 0 && game.LivePlayed.Last().Key == id, "le mini-jeu est fini et la partie continue (phase " + game.Phase + ")");
                // le compte rendu s'ouvre tout seul : on le photographie avant de le fermer (Settle le ferme ; jusqu'au 24 décembre la photo montrait la page d'après)
                for (float w = 0f; w < 5f && !Screen.DebugNoticeOpen; w += 0.1f) yield return new WaitForSecondsRealtime(0.1f);
                Check(Screen.DebugNoticeOpen, "le compte rendu du mini-jeu est à l'écran");
                yield return new WaitForSecondsRealtime(1.6f); yield return Shot("../mini-jeux/unity_" + id + "_resultat.png", false);
                Settle();
            }
            // les chaises de la télé (le lot de « La Chaîne Fantôme ») : au combat suivant il en tombe une sur chaque ange, et la barre du haut dit combien de combats il reste ; puis le tricycle de l'hôtel (celui de
            // « Pas Très Brillant ») passe sous le nez des anges, qui ne font rien de ce tour
            game.Run.ChairFights = game.LiveK.ChaineFights; game.Run.ChairHit = game.LiveK.ChaineHit; game.Run.QuietFights = game.LiveK.TricycleFights; game.Run.SheepFights = game.LiveK.ManonFights; LocalGameController.LiveRealTime = false;
            bool fight = _c.AdvanceUntil(me, v => v.phase == "Combat" && !v.over && v.hand.Count > 0 && !v.endedTurn, 4000); float opens = Time.realtimeSinceStartup; Check(fight && game.Run.ChairFights == game.LiveK.ChaineFights - 1, "les chaises suivent la table : au combat suivant, il en reste " + game.Run.ChairFights);
            if (fight)
            {
                // l'entracte de l'ange aux yeux passe devant : l'horloge du combat attend dessous (avant le 26 décembre, les chaises et le tricycle s'y jouaient sans que personne ne les voie)
                yield return new WaitForSecondsRealtime(2.2f); float still = Screen.DebugNow; bool veiled = _c.Ui.EntractePlaying; yield return new WaitForSecondsRealtime(0.4f);
                Check(!veiled || (_c.Ui.EntractePlaying && Mathf.Abs(Screen.DebugNow - still) < 0.02f && Screen.DebugNow < Screen.DebugChairsAt), "sous l'entracte, les chaises attendent qu'on le voie (" + (veiled ? "horloge arrêtée, chaises dans " + (Screen.DebugChairsAt - Screen.DebugNow).ToString("0.0") + " s" : "pas d'entracte") + ")");
                if (_c.Ui.Entracte != null) _c.Ui.Entracte.Skip(); opens = Time.realtimeSinceStartup;
                Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); int hits = Screen.DebugHeroHits, foes = View(me).flow.combat.foes.Count; while (Screen.DebugNow < Screen.DebugChairsAt - 0.1f && Time.realtimeSinceStartup - opens < 4f) yield return null;
                yield return Shot("../mini-jeux/unity_chaises_1_avant.png", false); while (Screen.DebugNow < Screen.DebugChairsAt + 0.06f && Time.realtimeSinceStartup - opens < 6f) yield return null; yield return Shot("../mini-jeux/unity_chaises_2_impact.png", false);
                yield return new WaitForSecondsRealtime(1f); yield return Shot("../mini-jeux/unity_chaises_3_apres.png", false);
                Check(hits >= foes && Screen.DebugLastHeroHit == "chaise", "une chaise est tombée sur chaque ange (" + hits + " pour " + foes + ", dernier coup : " + Screen.DebugLastHeroHit + ")");
                string[] calm = { "Surprise", "Sommeil", "Intention cachée", "Coup caché" }; List<string> plans = View(me).flow.combat.foes.Where(q => q.alive).Select(q => q.intents.Count > 0 ? q.intents[0].title : "").ToList();
                Check(plans.All(q => calm.Contains(q)), "aucun ange n'a entendu venir la table : ils ne feront rien ce tour (" + string.Join(", ", plans) + ")");
                while (Screen.DebugNow < Screen.DebugTricycleAt && Time.realtimeSinceStartup - opens < 14f) yield return null; Check(Screen.DebugTricycleAt > 0f && Screen.DebugQuietRide, "le tricycle passe sous le nez des anges, sur sa moquette"); yield return Shot("../mini-jeux/unity_tricycle_combat.png", false);
                // les moutons de M (le lot de « MAnon ») : un devant chacun ; les anges passent leur premier tour (le tricycle), et au suivant le premier coup est pour un mouton
                int alive = View(me).flow.combat.heroes.Count(h => h.alive); Check(Screen.DebugSheepHere == alive && game.Run.SheepFights == game.LiveK.ManonFights - 1, "un mouton devant chaque héros (" + Screen.DebugSheepHere + " pour " + alive + "), encore " + game.Run.SheepFights + " combats");
                yield return new WaitForSecondsRealtime(3f); yield return Shot("../mini-jeux/unity_moutons_1_la.png", false); _c.botsForOtherSeats = false; string tag = "";   // personne ne joue : les anges vivent assez longtemps pour frapper
                for (int turn = 0; turn < 3 && Screen.DebugSheepHits == 0 && View(me).phase == "Combat"; turn++)
                {
                    if (turn > 0) { yield return new WaitForSecondsRealtime(0.5f); tag = Screen.DebugIncoming; yield return Shot("../mini-jeux/unity_moutons_1_annonce.png", false); }   // ce que mon étiquette attend : le coup du mouton n'y est pas
                    foreach (int p in _c.Authority.Players) if (View(p).phase == "Combat" && !View(p).endedTurn) _c.SubmitAs(PlayerIntent.Of(p, IntentKind.EndTurn)); int round = View(me).round; float from = Time.realtimeSinceStartup;
                    while (Screen.DebugSheepHitAt < 0f && Time.realtimeSinceStartup - from < 25f && View(me).phase == "Combat" && (View(me).round == round || Screen.AnimBusy > 0.1f)) yield return null;
                    if (Screen.DebugSheepHitAt < 0f) continue; float blow = Screen.DebugSheepHitAt;
                    while (Screen.DebugNow < blow - 0.09f && Time.realtimeSinceStartup - from < 40f) yield return null; yield return Shot("../mini-jeux/unity_moutons_2_saute.png", false);
                    while (Screen.DebugNow < blow + 0.08f && Time.realtimeSinceStartup - from < 40f) yield return null; yield return Shot("../mini-jeux/unity_moutons_3_coup.png", false);
                    while (Screen.DebugNow < blow + 0.42f && Time.realtimeSinceStartup - from < 40f) yield return null; yield return Shot("../mini-jeux/unity_moutons_4_vole.png", false);
                }
                Check(Screen.DebugSheepHits > 0 && Screen.DebugSheepHere < alive, "le premier coup est pour un mouton, qui l'avait prévu (" + Screen.DebugSheepHits + " parti, " + Screen.DebugSheepHere + " encore là ; mon étiquette disait « " + tag + " »)");
            }
            LocalGameController.LiveRealTime = live; _c.botsForOtherSeats = bots; Deck.Authority.ArcanaAuthority.GrandMapMode = grand;
        }

        /// <summary>
        /// Lot FO, la Fête foraine du Diable (demandes de Loïc du 19 décembre, puis le 20 : vingt stands, 4 tirés au sort à chaque fête ; mini-jeux à la première personne, « quand on est le chien, on voit
        /// les pattes du chien ») : l'allée, la fiche d'un stand, les cinq jeux lancés au clic (une capture de chacun, vue par le héros du siège),
        /// le Train fantôme et le Palais des Glaces joués pour de vrai au clic, les trois autres finis par l'essai, les médailles, la Bouche, la sortie.
        /// Sur demande seulement (-deck-click-lots FO). Captures ArtDirection/foire/unity_foire_*.png.
        /// </summary>
        private static readonly string[] FoireSons =
        {
            "foire_entree", "foire_cloche", "foire_tic", "foire_partez", "foire_tir", "foire_touche", "foire_paupiere", "foire_or", "foire_medaille", "foire_rate", "foire_dent", "foire_gros_lot",
            "foire_anneau", "foire_brule", "foire_sort", "foire_taupe_sort", "foire_tape", "foire_taupe", "foire_bois", "foire_juste", "foire_faux", "foire_bouh", "foire_miroir",
            "foire_plouf", "foire_ferraille", "foire_lancer", "foire_gobelet", "foire_roue_clic", "foire_cloche_force", "foire_bouton", "foire_souffle", "foire_pop", "foire_verre", "foire_vent", "foire_carte", "foire_pince", "foire_glisse"
        };

        private IEnumerator LotFoire(int me)
        {
            // la grande carte, comme chez un joueur : sans elle, le Champion ne peut pas prendre l'anneau (FairCanPact demande Opt.Grid)
            // et il n'y a pas de carte où l'allumer (PC, 19 décembre : 5 échecs puis une exception à l'étape du Champion)
            bool grandFo = Deck.Authority.ArcanaAuthority.GrandMapMode; Deck.Authority.ArcanaAuthority.GrandMapMode = true;
            _c.NewGame(43);
            bool botsFo = _c.botsForOtherSeats; _c.botsForOtherSeats = false;   // les robots joueraient et sortiraient avant nous
            foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
            var game = _c.Authority.Game; var run = game.Run;
            _c.AdvanceUntil(me, v => v.hasFlow && v.flow.phase != (int)Deck.Rules.Flow.FlowPhase.Bag && v.flow.phase != (int)Deck.Rules.Flow.FlowPhase.MapInfo && v.phase != "Combat", 2000);   // les deux avis du départ (Taupe, Chef) se ferment ici : sinon celui du Chef recouvrait le résultat de la fête (PC, 24 décembre)
            // la fête tire 4 stands sur 20 : l'essai fixe les portes (0 tir, 1 train, 2 glaces, 3 queue) ; les quinze autres jeux sont vus à la fin
            int[] fixedFo = game.Fair.Fixed; game.Fair.Fixed = new[] { 0, 3, 4, 1 };
            game.ForceFair();
            foreach (var l in run.Party) l.Gold = 200;
            int other = _c.Authority.Players.First(p => p != me);
            _c.SelectSeat(other); _c.SelectSeat(me);
            Settle(); yield return new WaitForSecondsRealtime(2.0f); Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(0.4f);
            // d'abord les quinze autres stands, quatre par fête relancée (lancés au clic, vus, un coup joué, finis par l'essai)
            yield return FoireLesQuinze(me, other, game);
            game.Fair.Fixed = new[] { 0, 3, 4, 1 }; game.ForceFair();
            Settle(); yield return new WaitForSecondsRealtime(1.0f); Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(0.4f);
            string[] heroes = { "rat", "crapaud", "hibou", "serpent", "poisson", "chien" };
            var art = new List<string> { "foire_bocal", "foire_viseur", "foire_balle", "foire_pif", "foire_pif_rouge", "foire_segment", "foire_pointe", "foire_diablotin", "foire_diablotin_ko", "foire_taupe", "foire_taupe_ko",
                "foire_trou_devant", "foire_arche", "foire_cadre", "foire_fissure", "foire_dent", "foire_anneau_diable", "foire_oeil_ferme", "foire_oeil_ouvert", "foire_oeil_or", "foire_oeil_creve", "case_foire" };
            foreach (string h in heroes) art.AddRange(new[] { "carabine", "anneau", "maillet", "wagon", "coiffe", "museau", "patte", "reflet" }.Select(k => "foire_" + k + "_" + h).Concat(new[] { "foire_reflet_" + h + "_rouge" }));
            for (int i = 0; i < 8; i++) art.Add("foire_spectre_" + i);
            for (int i = 0; i < 4; i++) art.Add("foire_medaille_" + i);
            var missingArt = art.Where(n => Resources.Load<Sprite>("Ui/" + n) == null).ToList();
            foreach (string id in Deck.Rules.Flow.FairRules.Ids) { if (Resources.Load<Texture2D>("Decors/foire_" + id) == null) missingArt.Add("Decors/foire_" + id); if (Resources.Load<Sprite>("Ui/foire_porte_" + id) == null) missingArt.Add("foire_porte_" + id); }
            if (Resources.Load<Texture2D>("Decors/foire_allee") == null) missingArt.Add("Decors/foire_allee");
            missingArt.AddRange(Foire2Art.Concat(heroes.Select(h => "foire_escargot_" + h)).Where(n => Resources.Load<Sprite>("Ui/" + n) == null));
            Check(missingArt.Count == 0, "les dessins de la fête foraine se chargent" + (missingArt.Count > 0 ? " (manquent : " + string.Join(", ", missingArt) + ")" : ""));
            var missingSfx = FoireSons.Where(k => Resources.Load<AudioClip>("Audio/Sons/" + k) == null).ToList();
            if (Resources.Load<AudioClip>("Audio/Musique/foire") == null) missingSfx.Add("Musique/foire");
            Check(missingSfx.Count == 0, "les " + FoireSons.Length + " bruits et la valse de la fête foraine se chargent" + (missingSfx.Count > 0 ? " (manquent : " + string.Join(", ", missingSfx) + ")" : ""));
            var f0 = View(me).flow;
            Check(f0.phase == (int)Deck.Rules.Flow.FlowPhase.Fair && f0.fair.on && f0.fair.names.Length == 4 && f0.fair.ids.Length == 4 && f0.fair.ids[1] == "train" && f0.fair.teeth == 0, "la fête foraine est ouverte : 4 portes (" + string.Join(", ", f0.fair.ids) + "), 0 dent (phase " + f0.phase + ")");
            yield return Shot("../foire/unity_foire_allee.png");
            // la fiche d'un stand, puis JOUER
            yield return Click(Screen.DebugFairStand(0)); yield return new WaitForSecondsRealtime(0.4f);
            Check(Screen.DebugFairPick == 0, "un clic sur le Tir aux Yeux ouvre sa fiche (panneau " + Screen.DebugFairPick + ")");
            yield return Shot("../foire/unity_foire_fiche.png");
            yield return Click(Screen.DebugFairPlay); yield return new WaitForSecondsRealtime(0.5f);
            Check(View(me).flow.fair.playing == 0 && Screen.DebugFairGame == 0, "JOUER lance le Tir aux Yeux (hôte " + View(me).flow.fair.playing + ", écran " + Screen.DebugFairGame + ")");
            yield return new WaitForSecondsRealtime(1.0f); yield return Shot("../foire/unity_foire_paupieres.png");
            yield return new WaitForSecondsRealtime(4.0f); yield return Shot("../foire/unity_foire_tir.png");
            // une balle tirée au clic : il en reste 11
            yield return Click(new Vector2(780f, 490f)); yield return new WaitForSecondsRealtime(0.3f);
            yield return Shot("../foire/unity_foire_tir_coup.png");
            yield return FoireFinish(me, 0, 70, 2, "le Tir aux Yeux à 70 points : l'argent, 2 dents");
            yield return Shot("../foire/unity_foire_resultat.png");
            // la Queue du Diable : lancée au clic, vue, finie par l'essai
            yield return FoireStart(me, 3); yield return new WaitForSecondsRealtime(4.5f); yield return Shot("../foire/unity_foire_queue.png");
            yield return FoireFinish(me, 3, 90, 3, "la Queue du Diable à 90 points : l'or, 3 dents");
            // le Train fantôme, joué pour de vrai : on regarde passer les cinq spectres, puis trois bonnes réponses au clic
            yield return FoireStart(me, 1); yield return new WaitForSecondsRealtime(6.5f); yield return Shot("../foire/unity_foire_train.png");
            for (float w = 0f; Screen.DebugTrainGood < 0 && w < 16f; w += 0.2f) yield return new WaitForSecondsRealtime(0.2f);
            Check(Screen.DebugTrainGood >= 0, "après les cinq spectres, le Diable interroge");
            yield return Shot("../foire/unity_foire_train_question.png");
            for (int q = 0; q < 3 && Screen.DebugTrainGood >= 0; q++) { yield return Click(Screen.DebugTrainCard(Screen.DebugTrainGood)); yield return new WaitForSecondsRealtime(0.5f); }
            yield return new WaitForSecondsRealtime(0.6f);
            var ft = View(me).flow.fair;
            Check(ft.playing < 0 && ft.medals[1] == 3 && ft.scores[1] == 100, "trois bonnes réponses au clic : 100 points, l'or (médaille " + ft.medals[1] + ", score " + ft.scores[1] + ")");
            // le Palais des Glaces, joué pour de vrai : l'imposteur cliqué cinq fois
            yield return FoireStart(me, 2); yield return new WaitForSecondsRealtime(3.4f);
            SendMouse(new Vector2(1500f, 300f), false, false); yield return new WaitForSecondsRealtime(0.8f); yield return Shot("../foire/unity_foire_glaces.png");
            for (int k = 0; k < 5 && View(me).flow.fair.playing == 2; k++) { yield return Click(Screen.DebugGlaceMirror(Screen.DebugGlaceImpostor)); yield return new WaitForSecondsRealtime(1.0f); }
            yield return new WaitForSecondsRealtime(0.6f);
            var fg = View(me).flow.fair;
            Check(fg.playing < 0 && fg.medals[2] == 3 && fg.scores[2] == 100, "l'imposteur trouvé cinq fois au clic : 100 points, l'or (médaille " + fg.medals[2] + ", score " + fg.scores[2] + ")");
            Check(fg.teeth == 11, "2 + 3 + 3 + 3 = 11 dents (" + fg.teeth + ")");
            // la Bouche : une dent contre des pièces
            int gold0 = View(me).flow.gold;
            yield return Click(Screen.DebugFairBouche); yield return new WaitForSecondsRealtime(0.4f);
            Check(Screen.DebugFairPick == 5, "un clic sur la Bouche ouvre les lots");
            yield return Shot("../foire/unity_foire_bouche.png");
            yield return Click(Screen.DebugFairLot(0)); yield return new WaitForSecondsRealtime(0.5f);
            var fb = View(me).flow;
            Check(fb.fair.teeth == 10 && fb.gold == gold0 + game.Fair.GoldPerTooth, "une dent rendue : " + fb.fair.teeth + " dents, " + gold0 + " → " + fb.gold + " pièces");
            yield return Click(new Vector2(200f, 200f)); yield return new WaitForSecondsRealtime(0.3f);
            // les pattes d'un autre héros : le siège voisin lance le Tir aux Yeux
            _c.SelectSeat(other); Settle(); yield return new WaitForSecondsRealtime(0.6f); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
            yield return FoireStart(other, 0); yield return new WaitForSecondsRealtime(4.0f); yield return Shot("../foire/unity_foire_tir_autre_heros.png");
            yield return FoireFinish(other, 0, 40, 1, "le voisin au Tir aux Yeux à 40 points : le bronze");
            _c.SelectSeat(me); Settle(); yield return new WaitForSecondsRealtime(0.6f);
            Check(View(me).flow.fair.rows.Any(r => r.player == other && r.medals[0] == 1), "l'ardoise montre la médaille du voisin");
            yield return Shot("../foire/unity_foire_ardoise.png");
            // la sortie
            yield return Click(Screen.DebugFairExit); yield return new WaitForSecondsRealtime(0.5f);
            Check(View(me).flow.fair.ready, "SORTIE : j'attends les autres");
            // le Champion du festival : les autres sortent sans jouer ; le plus haut total (moi : 360) choisit entre les pièces et l'anneau
            bool fairBots = Deck.Rules.Flow.FlowBot.FairBots; Deck.Rules.Flow.FlowBot.FairBots = false;
            _c.AdvanceUntil(me, v => v.hasFlow && (v.flow.phase != (int)Deck.Rules.Flow.FlowPhase.Fair || v.flow.fair.stage == 1), 400);
            Deck.Rules.Flow.FlowBot.FairBots = fairBots;
            Settle(); yield return new WaitForSecondsRealtime(0.6f);
            var fc = View(me).flow.fair;
            Check(fc.stage == 1 && fc.champion == me && fc.iChoose && fc.canPact && fc.championGold == 250, "tout le monde est sorti : je suis Champion du festival et je choisis (étape " + fc.stage + ", champion " + fc.champion + ", moi " + me + ", je choisis " + fc.iChoose + ", anneau possible " + fc.canPact + ", pièces " + fc.championGold + ")");
            Check(Screen.DebugFairDevilCard && Screen.DebugFairMoleCard, "les cartes du Diable et de la Taupe sont posées dans l'allée");
            yield return Shot("../foire/unity_foire_champion.png");
            int goldC = View(me).flow.gold;
            yield return Click(Screen.DebugFairChampion(1)); yield return new WaitForSecondsRealtime(0.8f);
            Check(Screen.DebugFairPact && game.Phase == Deck.Rules.Flow.FlowPhase.Fair, "L'ANNEAU DE COMMANDEMENT : la petite scène joue avant que le choix parte");
            yield return Shot("../foire/unity_foire_anneau.png");
            yield return new WaitForSecondsRealtime(2.6f); Settle(); yield return new WaitForSecondsRealtime(0.4f);
            Check(game.Phase != Deck.Rules.Flow.FlowPhase.Fair && game.RingHolder == me && game.FairPacts == 1 && View(me).flow.gold >= goldC && View(me).flow.gold < goldC + 250,
                "l'anneau est à mon doigt, pas de 250 pièces, la fête est finie (porteur " + game.RingHolder + ", phase " + game.Phase + ")");
            // le résultat de la fête, en vignettes (Loïc, 21 décembre : « tout collé, tout serré… rends ça beau ») ; puis les autres avis du même genre
            var endFair = View(me).flow.notice;
            Check(endFair.title == "La Fête foraine" && endFair.tiles.Count == 3, "le résultat de la fête a trois vignettes : le champion, son prix, le Gros Lot (" + endFair.tiles.Count + ")");
            yield return AvisEnVignettes(endFair, "unity_avis_foire.png");
            foreach (var kv in AvisEssais(me, other)) yield return AvisEnVignettes(kv.Value, kv.Key);
            // les cartes améliorées d'office : une colonne par joueur (la nuée), puis deux cartes chacun (le Bras droit)
            var mine = View(me).flow.deck.Where(c => c.upgradable).ToList();
            if (mine.Count > 0)
            {
                Deck.Rules.Flow.DeckChangeV Ch(int player, int k, bool gone = false) => new Deck.Rules.Flow.DeckChangeV { player = player, gone = gone, card = mine[k % mine.Count] };
                var cloud = new Deck.Rules.Flow.NoticeV { id = 1, title = "La nuée", sub = "Personne à combattre : chacun trie son jeu.", changes = new List<Deck.Rules.Flow.DeckChangeV> { Ch(0, 0), Ch(1, 6), Ch(2, 1, true), Ch(3, 7) } };
                var arm = new Deck.Rules.Flow.NoticeV { id = 1, title = "Le Bras droit", sub = "Le Rat donne son bras : il n'aura plus d'énergie un tour sur deux. Une case cachée fait repousser les bras.", changes = Enumerable.Range(0, 8).Select(k => Ch(k / 2, k * 3)).ToList() };
                foreach (var kv in new Dictionary<string, Deck.Rules.Flow.NoticeV> { { "unity_avis_nuee.png", cloud }, { "unity_avis_bras.png", arm } })
                {
                    Screen.DebugShowNotice(kv.Value); yield return new WaitForSecondsRealtime(0.4f);
                    Check(Screen.DebugChanges == kv.Value.changes.Count, "avis « " + kv.Value.title + " » : " + Screen.DebugChanges + " cartes améliorées ou laissées, montrées en entier");
                    yield return Shot("../avis/" + kv.Key);
                }
            }
            Screen.DebugDismissNotice();
            // sur la grande carte : le bouton ALLUMER, puis un seul clic de direction fait partir la table
            _c.AdvanceUntil(me, v => v.hasFlow && v.flow.phase == (int)Deck.Rules.Flow.FlowPhase.GrandMap && v.flow.grid.canRing, 4000);
            Settle(); yield return new WaitForSecondsRealtime(0.8f); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(0.3f);
            var gr = View(me).flow.grid;
            Check(View(me).flow.phase == (int)Deck.Rules.Flow.FlowPhase.GrandMap && gr.canRing && Screen.DebugRingLine.Contains("anneau"), "sur la carte, l'anneau éteint attend son porteur (« " + Screen.DebugRingLine + " »)");
            yield return Shot("../foire/unity_foire_anneau_carte.png");
            yield return Click(Screen.DebugRingButton); yield return new WaitForSecondsRealtime(0.6f); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(0.3f);
            Check(game.RingLeft == 5 && View(me).flow.grid.ringLeft == 5, "ALLUMER L'ANNEAU : 5 routes sans vote (" + game.RingLeft + ")");
            yield return Shot("../foire/unity_foire_anneau_allume.png");
            int steps0 = game.Grid.TotalSteps, dir0 = View(me).flow.grid.dirs[0];
            Check(!game.Apply(Deck.Rules.Flow.FlowIntent.Of(other, Deck.Rules.Flow.IntentKind.MapMove, dir0)) && game.Apply(Deck.Rules.Flow.FlowIntent.Of(me, Deck.Rules.Flow.IntentKind.MapMove, dir0))
                && game.Grid.TotalSteps == steps0 + 1 && game.RingLeft == 4, "le voisin ne vote plus ; ma seule direction fait partir la table, il reste 4 routes (" + game.RingLeft + ")");
            _c.botsForOtherSeats = botsFo; Deck.Authority.ArcanaAuthority.GrandMapMode = grandFo; game.Fair.Fixed = fixedFo;
        }

        /// <summary>Un avis montré et photographié (../avis/) : ses vignettes sont là, et leur écriture reste lisible.</summary>
        private IEnumerator AvisEnVignettes(Deck.Rules.Flow.NoticeV n, string file)
        {
            Screen.DebugShowNotice(n); yield return new WaitForSecondsRealtime(0.4f);
            Check(n.HasCard || (Screen.DebugTiles == n.tiles.Count && Screen.DebugTileText >= 16f), "avis « " + n.title + " » : " + Screen.DebugTiles + " vignettes, écriture " + Screen.DebugTileText.ToString("0"));
            yield return Shot("../avis/" + file);
        }

        /// <summary>Un exemple de chaque avis en vignettes, avec les textes les plus longs vus en partie.</summary>
        private static Dictionary<string, Deck.Rules.Flow.NoticeV> AvisEssais(int me, int other)
        {
            Deck.Rules.Flow.TileV T(string kind, string id, int player, string tag, string big, string text) => new Deck.Rules.Flow.TileV { kind = kind, id = id, player = player, tag = tag, big = big, text = text };
            Deck.Rules.Flow.NoticeV N(string title, params Deck.Rules.Flow.TileV[] tiles) => new Deck.Rules.Flow.NoticeV { id = 1, title = title, tiles = tiles.ToList() };
            return new Dictionary<string, Deck.Rules.Flow.NoticeV>
            {
                { "unity_avis_revelation.png", N("La Révélation",
                    T("heros", "", other, "Délivré", "Le Crapaud", "Il revient avec son jeu du premier jour."),
                    T("relique", "diable_par_la_queue", -1, "Pour chaque vainqueur", "Le Diable par la Queue", "+1 énergie à chaque tour."),
                    T("image", "oeil_perdu", -1, "Melchisedec", "Un œil en moins", "Il n'aura pas L'Œil qui réveille au combat final."),
                    T("image", "oeil_pret", -1, "Mais…", "Il est encore là", "Melchisedec est entré dans l'un de vous."),
                    T("image", "fiche_mention", -1, "La Taupe", "Pistes brûlées", "Elles parlaient de l'ancien possédé.")) },
                { "unity_avis_porte.png", N("Derrière la Porte",
                    T("carte", "atout_braise", 0, "Le Rat", "La Braise", "7 dégâts à TOUS les anges, puis elle passe à l'allié choisi. Chacun peut la jouer une fois par tour. En fin de tour, celui qui la tient perd 7 PV."),
                    T("carte", "bouc", 1, "Le Crapaud", "Le Bouc émissaire", "L'allié choisi gagne 14 Armure. Ce tour, il encaisse tous les coups des anges à la place de toute la table."),
                    T("carte", "signal", 2, "Le Hibou", "Le Signal", "Pose sur un ange 4 de chacune des quatre Marques : Entaille, Brûlure, Aveu et Gage. Mue."),
                    T("carte", "bouc", 3, "Le Serpent", "Le Bouc émissaire", "L'allié choisi gagne 14 Armure.")) },
                { "unity_avis_backrooms.png", N("Les Backrooms",
                    T("image", "porte_neon", -1, "La porte au néon", "Le Rat et Le Crapaud", "Ils se retrouvent et boivent : 10 PV chacun."),
                    T("image", "porte_entrouverte", -1, "La porte entrouverte", "Le Hibou", "Perdu tout seul : « Déjà-vu » pendant 3 combats."),
                    T("image", "porte_sortie", -1, "La porte SORTIE", "Le Serpent", "Perdu tout seul : « Déjà-vu » pendant 3 combats.")) },
                { "unity_avis_tresor.png", N("Le trésor", Enumerable.Range(0, 8).Select(i => T("relique", "diable_par_la_queue", i % 4, "Le Crapaud", "La Vertèbre de Secours", "Au début de ton tour, si tu es à la moitié de tes PV ou moins, gagne 6 Armure.")).ToArray()) },
                { "unity_avis_conclave.png", new Deck.Rules.Flow.NoticeV { id = 1, title = "Le Conclave", votes = new List<int> { 3, 3, -1, 1 }, focus = 3, stamp = "CHEF", verdict = "Fumée blanche : Le Serpent remplace Le Hibou." } },
                { "unity_avis_lignes.png", new Deck.Rules.Flow.NoticeV { id = 1, title = "Le Tronc", lines = new List<string> { "Dans le tronc : 6 pains (il en fallait 6).", "Le pain est partagé : chacun récupère 12 PV.",
                    "Les plus généreux : Le Crapaud, Le Hibou, Le Serpent. Un bon pour la Taupe.", "Chacun a vu la patte de son voisin de gauche. À lui de dire ce qu'il a vu." } } },
            };
        }

        private static readonly string[] Foire2Art =
        {
            "foire_ame", "foire_ame_or", "foire_main_eau", "foire_hamecon", "foire_canne", "foire_tete", "foire_boule", "foire_gobelet", "foire_dent_or", "foire_main_diable",
            "foire_roue", "foire_roue_fleche", "foire_palet", "foire_aiguille", "foire_bouton", "foire_bouton_on", "foire_bougie", "foire_flamme", "foire_souffle", "foire_escargot_diable",
            "foire_ballon_0", "foire_ballon_1", "foire_ballon_2", "foire_ballon_3", "foire_ballon_or", "foire_flechette", "foire_plateau", "foire_verre", "foire_main_ange",
            "foire_carte_dos", "foire_carte_0", "foire_carte_1", "foire_carte_2", "foire_carte_3", "foire_carte_4", "foire_carte_5", "foire_erreurs_a", "foire_erreurs_b", "foire_rond",
            "foire_cerceau", "foire_pince_ouverte", "foire_pince_fermee", "foire_lot_0", "foire_lot_1", "foire_lot_2", "foire_lot_3", "foire_lot_4"
        };

        /// <summary>
        /// Les quinze stands ajoutés le 20 décembre (Loïc : « une vingtaine, et à chaque fois 4 tirés au sort ») : quatre fêtes relancées, quatre portes
        /// chacune ; chaque jeu est lancé au clic (l'écran choisit le bon jeu d'après l'id de la porte), vu à travers les yeux du héros, joué d'un vrai
        /// coup de souris (un clic, ou un appui tenu pour le Lancer de Cornes), puis fini par l'essai avec un score qui donne une médaille connue.
        /// Captures ../foire/unity_foire_<id>.png et unity_foire_<id>_coup.png ; l'allée de chaque fête : unity_foire_allee_<n>.png.
        /// </summary>
        private IEnumerator FoireLesQuinze(int me, int other, Deck.Rules.Flow.ArcanaGame game)
        {
            string[] ids = Deck.Rules.Flow.FairRules.Ids;
            var news = Enumerable.Range(5, ids.Length - 5).ToList();
            var coup = new Dictionary<string, Vector2>
            {
                { "peche", new Vector2(900f, 760f) }, { "chamboule", new Vector2(960f, 450f) }, { "bonneteau", new Vector2(960f, 660f) }, { "roue", new Vector2(960f, 540f) },
                { "marteau", new Vector2(960f, 540f) }, { "ascenseur", new Vector2(960f, 580f) }, { "bougies", new Vector2(900f, 330f) }, { "escargots", new Vector2(960f, 540f) },
                { "ballons", new Vector2(960f, 500f) }, { "plateau", new Vector2(1300f, 540f) }, { "grandhuit", new Vector2(300f, 540f) }, { "cartes", new Vector2(600f, 290f) },
                { "erreurs", new Vector2(1440f, 320f) }, { "cornes", new Vector2(960f, 600f) }, { "pince", new Vector2(1100f, 540f) }
            };
            int[] scores = { 20, 45, 70, 95 }, medals = { 0, 1, 2, 3 };
            for (int g = 0; g * 4 < news.Count; g++)
            {
                var four = news.Skip(g * 4).Take(4).ToList();
                while (four.Count < 4) four.Add(four.Count == 3 ? 0 : 2);   // la dernière fête complète avec des stands déjà vus
                game.Fair.Fixed = four.ToArray(); game.ForceFair();
                int seat = g % 2 == 0 ? me : other;   // deux héros différents : leurs pattes, leur museau, leur coiffe
                _c.SelectSeat(seat); Settle(); yield return new WaitForSecondsRealtime(1.0f); Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(0.3f);
                var a0 = View(seat).flow.fair;
                Check(a0.ids.Length == 4 && Enumerable.Range(0, 4).All(i => a0.ids[i] == ids[four[i]]), "fête " + (g + 1) + " : les portes " + string.Join(", ", a0.ids));
                yield return Shot("../foire/unity_foire_allee_" + (g + 1) + ".png");
                for (int slot = 0; slot < 4; slot++)
                {
                    string id = ids[four[slot]];
                    if (four[slot] < 5) continue;
                    yield return FoireStart(seat, slot);
                    Check(Screen.DebugFairId == id, "la porte " + slot + " lance « " + id + " » (écran : " + Screen.DebugFairId + ")");
                    // la capture montre la bulle du Diable : elle ne doit pas couvrir l'endroit où l'on joue
                    Vector2 at = coup[id];
                    yield return new WaitForSecondsRealtime(2.4f); Screen.DebugFairTaunt(); yield return new WaitForSecondsRealtime(1.2f);
                    yield return Shot("../foire/unity_foire_" + id + ".png");
                    Check(!Screen.DebugFairBubble.Contains(at), "« " + id + " » : la bulle du Diable (" + Screen.DebugFairBubble + ") laisse le jeu libre");
                    if (id == "cornes") { SendMouse(at, true, false); yield return new WaitForSecondsRealtime(0.5f); SendMouse(at, false, false); yield return new WaitForSecondsRealtime(0.35f); }
                    else if (id == "plateau" || id == "grandhuit") { SendMouse(at, false, false); yield return new WaitForSecondsRealtime(1.2f); }
                    else { yield return Click(at); yield return new WaitForSecondsRealtime(id == "chamboule" || id == "ballons" ? 0.4f : 0.25f); }
                    yield return Shot("../foire/unity_foire_" + id + "_coup.png");
                    Check(View(seat).flow.fair.playing == slot, "« " + id + " » tient après un coup de souris (le jeu continue)");
                    yield return FoireFinish(seat, slot, scores[slot], medals[slot], "« " + id + " » fini à " + scores[slot] + " points");
                }
            }
            _c.SelectSeat(me); Settle(); yield return new WaitForSecondsRealtime(0.4f);
        }

        private IEnumerator FoireStart(int seat, int stand)
        {
            string under = HitsAt(Screen.DebugFairStand(stand));   // en cas d'échec, le journal dit ce qui a pris le clic et quelle souris Unity écoutait
            yield return Click(Screen.DebugFairStand(stand)); yield return new WaitForSecondsRealtime(0.3f);
            int pick = Screen.DebugFairPick;
            yield return Click(Screen.DebugFairPlay); yield return new WaitForSecondsRealtime(0.4f);
            if (View(seat).flow.fair.playing != stand) Debug.Log("[CLIC] foire, stand " + stand + " : sous la porte " + under + " ; fiche ouverte " + pick + " ; focus " + Application.isFocused);
            Check(View(seat).flow.fair.playing == stand && Screen.DebugFairGame == stand, "le stand " + stand + " se lance au clic (hôte " + View(seat).flow.fair.playing + ", écran " + Screen.DebugFairGame + ")");
        }

        private IEnumerator FoireFinish(int seat, int stand, int score, int medal, string what)
        {
            Screen.DebugFairFinish(score); yield return new WaitForSecondsRealtime(0.6f);
            var a = View(seat).flow.fair;
            Check(a.playing < 0 && a.medals[stand] == medal && a.scores[stand] == score, what + " (médaille " + a.medals[stand] + ", score " + a.scores[stand] + ")");
        }

        /// <summary>
        /// Lot J, le Manchot (demande de Loïc du 10 décembre : « une machine à sous au Carole Hotel pour parier son argent ») : la machine au bout
        /// du comptoir du hall, un clic pour s'en approcher, un tirage au bouton puis un à la main (c'est le levier), la cagnotte et le lézard
        /// forcés, le cinquième tirage qui l'endort, Échap ; puis le lézard glissé par le possédé et la morsure vue d'un autre siège, dans le hall.
        /// Sur demande seulement (-deck-click-lots J). Captures ArtDirection/manchot/unity_*.png.
        /// </summary>
        private static readonly string[] ManchotUi =
        {
            "manchot_corps", "manchot_aureole", "manchot_feux_a", "manchot_feux_b", "manchot_oeil_ouvert", "manchot_oeil_reptile", "manchot_vitre",
            "manchot_queue", "manchot_rotule", "manchot_bras", "manchot_bete",
            "manchot_petit", "manchot_petit_feux_a", "manchot_petit_feux_b", "manchot_petit_oeil", "manchot_petit_reptile", "manchot_petit_queue",
            "manchot_petit_rotule", "manchot_petit_bras"
        };
        private static readonly string[] ManchotSons = { "manchot_piece", "manchot_levier", "manchot_roues", "manchot_arret", "manchot_rien", "manchot_paire", "manchot_gain", "manchot_cagnotte", "manchot_lezard" };
        private static readonly Vector2 ManchotButton = new Vector2(1635f, 690f), ManchotHand = new Vector2(1257f, 440f), ManchotRig = new Vector2(1635f, 820f), ManchotHall = new Vector2(1826f, 537f);

        private IEnumerator LotManchot(int me)
        {
            _c.NewGame(43);
            bool botsJ = _c.botsForOtherSeats; _c.botsForOtherSeats = false;   // les robots attendent : ils tireraient le bras et repartiraient avant nous
            foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
            var game = _c.Authority.Game; var run = game.Run;
            // le Bagage refuse l'hôtel : on avance d'abord jusqu'à une phase hors Bagage et hors combat
            _c.AdvanceUntil(me, v => v.hasFlow && v.flow.phase != (int)Deck.Rules.Flow.FlowPhase.Bag && v.phase != "Combat", 2000);
            game.ForceHotel();
            foreach (var l in run.Party) l.Gold = 200;
            int other = _c.Authority.Players.First(p => p != me);
            _c.SelectSeat(other); _c.SelectSeat(me);
            Settle(); yield return new WaitForSecondsRealtime(3.0f); Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(0.4f);
            var missingArt = ManchotUi.Concat(Deck.Rules.Flow.SlotRules.Symbols.SelectMany(x => new[] { "manchot_" + x, "manchot_" + x + "_flou", "manchot_" + x + "_seul" }))
                .Where(n => Resources.Load<Sprite>("Ui/" + n) == null).ToList();
            if (Resources.Load<Texture2D>("Decors/manchot_coin") == null) missingArt.Add("Decors/manchot_coin");
            Check(missingArt.Count == 0, "les 38 dessins du Manchot se chargent" + (missingArt.Count > 0 ? " (manquent : " + string.Join(", ", missingArt) + ")" : ""));
            var missingSfx = ManchotSons.Where(k => Resources.Load<AudioClip>("Audio/Sons/" + k) == null).ToList();
            Check(missingSfx.Count == 0, "les 9 bruits du Manchot se chargent" + (missingSfx.Count > 0 ? " (manquent : " + string.Join(", ", missingSfx) + ")" : ""));
            var s0 = View(me).flow.hotel.slot;
            Check(View(me).phase == "Camp" && s0.open && s0.pullsLeft == 15 && s0.stake == 10, "au Carole Hotel, le Manchot est ouvert : 15 tirages à 10 pièces (phase " + View(me).phase + ", ouvert " + s0.open + ", " + s0.pullsLeft + " tirages)");
            Check(Screen.DebugSlotHall, "le Manchot est dans le hall, contre le mur à droite de Salem");
            yield return Shot("../manchot/unity_manchot_hall.png");
            // ce qui prend le clic : la machine sur elle-même, la plaque du bazar jusqu'à son bout droit, la languette « repartir » (vu au PC le 10 déc.)
            string atSlot = HitsAt(ManchotHall), atPlaque = HitsAt(new Vector2(1712f, 768f)), atTab = HitsAt(new Vector2(1835f, 950f));
            Check(FirstHit(atSlot).EndsWith("Zone du Manchot"), "un clic sur la machine du hall va à la machine (" + atSlot + ")");
            Check(FirstHit(atPlaque).Contains("Plaque LE BAZAR"), "le bout droit de la plaque du bazar reste à la plaque (" + atPlaque + ")");
            Check(FirstHit(atTab).EndsWith("Suite"), "la languette « repartir » reste à elle (" + atTab + ")");
            yield return GuideOverlay("manchot_hall", "manchot_hall");
            // un clic sur la machine : on s'en approche
            yield return Click(ManchotHall);
            yield return new WaitForSecondsRealtime(0.5f);
            Check(Screen.DebugHotelView == 3 && Screen.DebugSlotScreen, "un clic sur le Manchot : on s'en approche (vue " + Screen.DebugHotelView + ")");
            bool rigMine = Screen.DebugSlotRigButton;
            yield return Shot("../manchot/unity_manchot.png");
            yield return GuideOverlay("manchot", "manchot");
            Check(TextOn("15 sur 15"), "devant le Manchot : « Tirages : 15 sur 15 » (Loïc, 19 décembre : quinze tirages par passage)");
            game.Slot.PullsPerVisit = 5;   // l'essai en tire cinq (bouton, levier, cagnotte, lézard, le dernier) : le vrai jeu en donne quinze
            var w0 = (j: game.Slot.WJackpot, f: game.Slot.WFez, t: game.Slot.WTerre, o: game.Slot.WFiole, p: game.Slot.WPain, l: game.Slot.WLezard);
            // 1. au bouton, 2. à la main (le levier), 3. la cagnotte forcée, 4. le lézard forcé, 5. le dernier tirage du passage
            yield return ManchotPull(me, ManchotButton, "TIRER LE BRAS", "../manchot/unity_manchot_roues.png", "../manchot/unity_manchot_tirage.png", 0.6f);
            yield return ManchotPull(me, ManchotHand, "la main du Manchot (le levier)", null, null, 0.3f);
            int pot0 = View(me).flow.hotel.slot.pot;
            game.Slot.WJackpot = 1000;
            yield return ManchotPull(me, ManchotButton, "la cagnotte (forcée)", null, "../manchot/unity_manchot_cagnotte.png", 0.7f);
            var sj = View(me).flow.hotel.slot;
            Check(sj.outcome == "cagnotte" && sj.gold == pot0 && sj.pot == game.Slot.PotStart, "trois yeux : la cagnotte tombe (" + sj.gold + " pièces, elle était à " + pot0 + ") et reste à " + sj.pot);
            // Loïc, 13 décembre : « la cagnotte du manchot soit de 250 exactement, ce qui permettrait d'acheter la place du possédé auprès du Diable »
            Check(pot0 == 250 && pot0 == game.Devil.Price, "la cagnotte vaut exactement la place du possédé chez le Diable (" + pot0 + " pièces, le Diable en demande " + game.Devil.Price + ")");
            game.Slot.WJackpot = 0; game.Slot.WFez = 0; game.Slot.WTerre = 0; game.Slot.WFiole = 0; game.Slot.WPain = 0; game.Slot.WLezard = 1000;
            int hp0 = run.Party[me].Hp;
            yield return ManchotPull(me, ManchotButton, "trois lézards (forcés)", null, "../manchot/unity_manchot_lezard.png", 0.35f);
            var sl = View(me).flow.hotel.slot;
            Check(sl.outcome == "lezard" && run.Party[me].Hp == hp0 - Mathf.Min(5, hp0 - 1), "trois lézards : il mord (PV " + hp0 + " → " + run.Party[me].Hp + ")");
            game.Slot.WJackpot = w0.j; game.Slot.WFez = w0.f; game.Slot.WTerre = w0.t; game.Slot.WFiole = w0.o; game.Slot.WPain = w0.p; game.Slot.WLezard = w0.l;
            yield return ManchotPull(me, ManchotButton, "cinquième tirage", null, null, 0.3f);
            {
                int serial = View(me).flow.hotel.slot.serial, pulls = Screen.DebugSlotPulls;
                yield return Click(ManchotButton); yield return Click(ManchotHand);
                yield return new WaitForSecondsRealtime(0.4f);
                Check(View(me).flow.hotel.slot.pullsLeft == 0 && View(me).flow.hotel.slot.serial == serial && Screen.DebugSlotPulls == pulls && !Screen.DebugSlotRolling,
                    "au dernier tirage du passage (ramené à cinq pour l'essai) : il dort, ni le bouton ni sa main ne répondent");
                yield return Shot("../manchot/unity_manchot_dort.png");
            }
            yield return Key(UnityEngine.InputSystem.Key.Escape);
            yield return new WaitForSecondsRealtime(0.4f);
            Check(Screen.DebugHotelView == 0, "Échap devant le Manchot : retour au hall");
            // le possédé, et lui seul, peut glisser un lézard (une fois par partie) ; la morsure se voit du hall, chez un autre
            int poss = run.Possessed;
            Check(rigMine == (poss == me), "le bouton « GLISSER UN LÉZARD » n'est que chez le possédé (chez moi : " + rigMine + ", possédé : siège " + poss + ", moi : " + me + ")");
            if (poss >= 0)
            {
                _c.SelectSeat(poss); Screen.DebugHotel(3); Settle(); yield return new WaitForSecondsRealtime(0.8f); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                Check(Screen.DebugSlotRigButton, "chez le possédé : le bouton « GLISSER UN LÉZARD »");
                yield return Shot("../manchot/unity_manchot_possede.png");
                yield return Click(ManchotRig);
                yield return new WaitForSecondsRealtime(0.5f);
                Check(game.SlotRigged && !View(poss).flow.hotel.slot.canRig && !Screen.DebugSlotRigButton && Screen.DebugSlotTail,
                    "le possédé glisse un lézard : son bouton s'en va, le bout de la queue dépasse du bac");
                yield return Shot("../manchot/unity_manchot_queue.png");
                int watcher = poss != me ? me : other;
                int victim = _c.Authority.Players.First(p => p != poss && p != watcher);
                _c.SelectSeat(watcher); Screen.DebugHotel(0); Settle(); yield return new WaitForSecondsRealtime(0.8f); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                Check(Screen.DebugSlotHall && Screen.DebugSlotTail, "dans le hall, chez un autre : la queue dépasse aussi de la petite machine");
                yield return Shot("../manchot/unity_manchot_hall_queue.png");
                Narrator.Hide();
                int hpV = run.Party[victim].Hp;
                var u = _c.Authority.Submit(PlayerIntent.Flow(victim, Deck.Rules.Flow.IntentKind.SlotPull));
                _c.SelectSeat(watcher);
                yield return new WaitForSecondsRealtime(0.5f);
                var sv = View(victim).flow.hotel.slot;
                Check(u.Ok && sv.outcome == "piege" && (run.Party[victim].Hp < hpV || hpV <= 1) && !game.SlotRigged,
                    "le suivant qui tire le bras se fait mordre (siège " + victim + ", « " + sv.outcome + " », PV " + hpV + " → " + run.Party[victim].Hp + ")");
                Check(Screen.DebugSlotNews.Contains("lézard") && !Screen.DebugSlotTail, "la morsure s'écrit en bas de l'écran du hall et la queue a disparu (« " + Screen.DebugSlotNews + " »)");
                yield return Shot("../manchot/unity_manchot_hall_morsure.png");
                _c.SelectSeat(me);
            }
            _c.botsForOtherSeats = botsJ;
            Settle();
        }

        /// <summary>Lot J : un tirage par un clic (le bouton ou la main), jusqu'à l'arrêt des roues ; vérifie la mise, le gain et les roues à l'écran.</summary>
        private IEnumerator ManchotPull(int seat, Vector2 at, string how, string shotSpin, string shotEnd, float endDelay)
        {
            var before = View(seat).flow;
            int gold0 = before.gold, serial0 = before.hotel.slot.serial, pulls0 = Screen.DebugSlotPulls;
            yield return Click(at);
            yield return new WaitForSecondsRealtime(0.25f);
            Check(Screen.DebugSlotPulls == pulls0 + 1 && Screen.DebugSlotRolling, how + " : la pièce tombe, le bras descend, les roues tournent (roues « " + Screen.DebugSlotReels + " »)");
            if (shotSpin != null) { yield return new WaitForSecondsRealtime(0.45f); yield return Shot(shotSpin); }
            for (float w = 0f; !Screen.DebugSlotRevealed && w < 6f; w += 0.1f) yield return new WaitForSecondsRealtime(0.1f);
            var s = View(seat).flow.hotel.slot;
            int gold1 = View(seat).flow.gold;
            string want = s.reels.Length == 3 ? string.Join(",", s.reels.Select(r => Deck.Rules.Flow.SlotRules.Symbols[r])) : "?";
            Check(Screen.DebugSlotRevealed && s.serial == serial0 + 1 && gold1 == gold0 - s.stake + s.gold,
                how + " : « " + s.outcome + " », " + gold0 + " → " + gold1 + " pièces (mise " + s.stake + ", rendu " + s.gold + ")");
            Check(Screen.DebugSlotReels == want, how + " : les roues s'arrêtent sur le tirage de l'hôte (écran « " + Screen.DebugSlotReels + " », hôte « " + want + " »)");
            Debug.Log("[CLIC] lot J : " + how + " → " + s.text);
            yield return new WaitForSecondsRealtime(endDelay);
            if (shotEnd != null) yield return Shot(shotEnd);
        }

        /// <summary>
        /// Lot DI, le Diable de la chambre 145 (demande de Loïc du 12 décembre : « un personnage qui, en échange d'une grosse somme d'argent, permet
        /// de devenir traître à la place du traître ») : la porte 145 dans le hall, la bulle de Salem, la chambre, SIGNER en deux clics (le premier
        /// demande « vraiment ? »), la place qui change de main (250 pièces payées, 50 laissées à l'ancien possédé), le murmure chez l'ancien possédé,
        /// puis l'avis « Le pacte » pour toute la table en quittant l'hôtel, qui ne nomme personne, et la Porte de l'étage qui change de place.
        /// Sur la grande carte (comme les vraies parties ; sans elle, l'avis et la Porte ne se vérifient pas). Les films sont coupés pendant les essais.
        /// Sur demande seulement (-deck-click-lots DI). Captures ArtDirection/diable/unity_*.png.
        /// </summary>
        private static readonly string[] DiableUi = { "diable_porte", "diable_lueur", "diable_tete", "diable_paupieres", "diable_main_a", "diable_main_b", "diable_bulle", "diable_ampoule", "diable_contrat", "diable_contrat_signe" };
        private static readonly string[] DiableSons = { "diable_pssst", "diable_porte", "diable_rire", "diable_plume" };
        private static readonly Vector2 DiableDoor = new Vector2(232f, 420f), DiableSign = new Vector2(1300f, 952f);

        private IEnumerator LotDiable(int me)
        {
            bool grandD = Deck.Authority.ArcanaAuthority.GrandMapMode; Deck.Authority.ArcanaAuthority.GrandMapMode = true;   // la grande carte : la Porte, l'avis dans son lieu
            _c.NewGame(47);
            bool botsD = _c.botsForOtherSeats; _c.botsForOtherSeats = false;   // les robots attendent : ils repartiraient de l'hôtel avant nous
            foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
            var game = _c.Authority.Game; var run = game.Run;
            _c.AdvanceUntil(me, v => v.hasFlow && v.flow.phase != (int)Deck.Rules.Flow.FlowPhase.Bag && v.phase != "Combat", 2000);
            game.ForceHotel();
            int poss = run.Possessed;
            int buyer = me != poss ? me : _c.Authority.Players.First(p => p != poss);
            foreach (var l in run.Party) l.Gold = 120;
            run.Party[buyer].Gold = game.Devil.Price + 30;
            _c.SelectSeat(poss >= 0 ? poss : me); _c.SelectSeat(buyer);
            Settle(); yield return new WaitForSecondsRealtime(3.0f); Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(0.4f);
            var missingArt = DiableUi.Where(n => Resources.Load<Sprite>("Ui/" + n) == null).ToList();
            if (Resources.Load<Texture2D>("Decors/diable_chambre") == null) missingArt.Add("Decors/diable_chambre");
            if (Resources.Load<Texture2D>("CardFlips/flip_diable") == null) missingArt.Add("CardFlips/flip_diable");
            Check(missingArt.Count == 0, "les 13 dessins du Diable se chargent" + (missingArt.Count > 0 ? " (manquent : " + string.Join(", ", missingArt) + ")" : ""));
            var missingSfx = DiableSons.Where(k => Resources.Load<AudioClip>("Audio/Sons/" + k) == null).ToList();
            Check(missingSfx.Count == 0, "les 4 bruits du Diable se chargent" + (missingSfx.Count > 0 ? " (manquent : " + string.Join(", ", missingSfx) + ")" : ""));
            var d0 = View(buyer).flow.hotel.devil;
            Check(poss >= 0 && d0.open && d0.price == game.Devil.Price && d0.canSign && !d0.possessed,
                "au Carole Hotel, la porte 145 est là : le Diable vend la place du possédé " + d0.price + " pièces, et je peux signer (ouvert " + d0.open + ", peut signer " + d0.canSign + ")");
            Check(Screen.DebugDevilHall, "la porte 145 est dans le hall, à gauche du couloir");
            // la bulle « Pssst… » part 1,4 s après l'arrivée, reste 2 s et revient toutes les 7,5 s : la capture l'attend (temps réel)
            float bubbleBy = Time.realtimeSinceStartup + 9f;
            while (Screen.DebugDevilBubble < 0.99f && Time.realtimeSinceStartup < bubbleBy) yield return null;
            Check(Screen.DebugDevilBubble >= 0.99f, "la bulle « Pssst… » se montre au-dessus de la porte 145");
            yield return Shot("../diable/unity_diable_hall.png");
            // ce qui prend le clic : la porte ; les cartes des héros, posées devant, gardent les leurs
            string atDoor = HitsAt(DiableDoor), atCard = HitsAt(new Vector2(320f, 640f));
            Check(FirstHit(atDoor).EndsWith("Zone du Diable"), "un clic sur la porte 145 va au Diable (" + atDoor + ")");
            Check(!FirstHit(atCard).EndsWith("Zone du Diable"), "la carte du héros posée devant la porte garde son clic (" + atCard + ")");
            yield return GuideOverlay("diable_hall", "diable_hall");
            // la chambre : la carte du Diable, le contrat, le prix, SIGNER
            yield return Click(DiableDoor);
            yield return new WaitForSecondsRealtime(0.6f);
            Check(Screen.DebugHotelView == 4 && Screen.DebugDevilScreen && Screen.DebugDevilCard, "un clic sur la porte : la chambre 145, la carte du Diable debout (vue " + Screen.DebugHotelView + ")");
            Check(Screen.DebugDevilSignButton && Screen.DebugDevilLabel.StartsWith("SIGNER"), "le bouton dit SIGNER et son prix (« " + Screen.DebugDevilLabel + " »)");
            yield return Shot("../diable/unity_diable_chambre.png");
            // premier clic : il demande ; rien n'est signé
            int gold0 = run.Party[buyer].Gold, goldP = run.Party[poss].Gold;
            yield return Click(DiableSign);
            yield return new WaitForSecondsRealtime(0.4f);
            Check(run.Possessed == poss && run.Party[buyer].Gold == gold0 && Screen.DebugDevilLabel.StartsWith("VRAIMENT"),
                "un premier clic sur SIGNER demande « vraiment ? » et ne signe rien (« " + Screen.DebugDevilLabel + " »)");
            yield return Shot("../diable/unity_diable_vraiment.png");
            // second clic : signé. La place change de main, l'argent aussi.
            yield return Click(DiableSign);
            yield return new WaitForSecondsRealtime(0.8f);
            for (float w = 0f; _c.Ui.CinematicPlaying && w < 10f; w += 0.2f) { _c.Ui.SkipCinematic(); yield return new WaitForSecondsRealtime(0.2f); }
            _c.Ui.MarkRevealSeen(buyer); Settle(); yield return new WaitForSecondsRealtime(0.5f);
            Check(Screen.DebugDevilSigns >= 1 && run.Possessed == buyer && run.Party[buyer].Gold == gold0 - game.Devil.Price && run.Party[poss].Gold == goldP + game.Devil.Share,
                "le second clic signe : je deviens le possédé (siège " + run.Possessed + "), " + game.Devil.Price + " pièces payées, " + game.Devil.Share + " laissées à l'ancien possédé (" + goldP + " → " + run.Party[poss].Gold + ")");
            Check(View(buyer).isTraitor && View(buyer).flow.hotel.devil.boughtHere && !Screen.DebugDevilSignButton && Screen.DebugDevilLabel == "C'EST SIGNÉ",
                "après la signature : le contrat est signé, le bouton dit « C'EST SIGNÉ » (« " + Screen.DebugDevilLabel + " »)");
            yield return Shot("../diable/unity_diable_signe.png");
            // l'ancien possédé : délivré, et le Diable le lui souffle
            _c.SelectSeat(poss); Screen.DebugHotel(4); Settle(); yield return new WaitForSecondsRealtime(0.8f); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
            var dp = View(poss).flow.hotel.devil;
            Check(!View(poss).isTraitor && dp.soldMe && Screen.DebugDevilLabel == "TU ES DÉLIVRÉ", "chez l'ancien possédé : délivré, le bouton dit « TU ES DÉLIVRÉ » (« " + Screen.DebugDevilLabel + " »)");
            yield return Shot("../diable/unity_diable_vendu.png");
            // en quittant l'hôtel : l'avis « Le pacte », le même pour tous, qui ne nomme personne
            int witness = _c.Authority.Players.First(p => p != buyer && p != poss);
            var doorWas = game.Grid != null ? game.Grid.Door : null;
            foreach (int p in _c.Authority.Players) _c.Authority.Submit(PlayerIntent.Flow(p, Deck.Rules.Flow.IntentKind.HotelReady));
            _c.SelectSeat(witness); Settle(); yield return new WaitForSecondsRealtime(1.0f);
            var fw = View(witness).flow;
            bool grid = fw.grid != null && fw.grid.on;
            Check(grid, "la partie du lot se joue sur la grande carte (sinon ni l'avis dans la chambre ni la Porte ne se vérifient)");
            if (grid)
            {
                bool same = fw.grid.lines != null && fw.grid.lines.Count >= Deck.Rules.Flow.ArcanaGame.PactLines.Length
                    && Deck.Rules.Flow.ArcanaGame.PactLines.Select((x, i) => fw.grid.lines[i] == x).All(b => b);
                Check(fw.phase == (int)Deck.Rules.Flow.FlowPhase.MapInfo && fw.grid.title == "Le pacte" && same,
                    "en quittant l'hôtel, toute la table lit « Le pacte » (phase " + fw.phase + ", titre « " + fw.grid.title + " »)");
                string said = string.Join(" ", fw.grid.lines.Take(Deck.Rules.Flow.ArcanaGame.PactLines.Length));
                string nb = fw.seats.First(x => x.player == buyer).name, np = fw.seats.First(x => x.player == poss).name;
                Check(!said.Contains(nb) && !said.Contains(np), "l'avis ne nomme ni celui qui a signé (" + nb + "), ni l'ancien possédé (" + np + ")");
                // Loïc, 13 décembre : la Porte de l'étage change de place ; l'avis le dit, dans la chambre du Diable (lieu_pacte)
                var door = game.Grid.Door;
                var gb = View(buyer).flow.grid;
                Check(doorWas != null && door != doorWas && fw.grid.lines.Any(l => l.StartsWith(Deck.Rules.Flow.ArcanaGame.PactDoorLine)),
                    "la Porte de l'étage a changé de place (" + (doorWas != null ? doorWas.X + "," + doorWas.Y : "?") + " → " + door.X + "," + door.Y + ") et l'avis le dit");
                Check(gb != null && gb.doorX == door.X && gb.doorY == door.Y && fw.grid.doorX < 0,
                    "le nouveau possédé voit la nouvelle place de la Porte, la table ne la voit pas");
                Check(Screen.DebugMapSceneId == "lieu_pacte", "l'avis « Le pacte » s'affiche dans la chambre 145, le contrat signé au mur (lieu « " + Screen.DebugMapSceneId + " »)");
            }
            else Check(View(witness).flow != null, "partie à chapitres : l'avis du pacte passe dans le journal");
            yield return Shot("../diable/unity_diable_annonce.png");
            // l'avis le plus long : celui de l'acheteur, qui lit en plus sa ligne à lui (la nouvelle place de la Porte)
            if (grid) { _c.SelectSeat(buyer); Settle(); yield return new WaitForSecondsRealtime(0.6f); yield return Shot("../diable/unity_diable_annonce_acheteur.png"); }
            _c.SelectSeat(me);
            _c.botsForOtherSeats = botsD;
            Deck.Authority.ArcanaAuthority.GrandMapMode = grandD;
            Settle();
        }

        /// <summary>
        /// Lot L, chaque événement dans son lieu (demande de Loïc, 10 décembre) : les 19 événements s'ouvrent l'un après l'autre ; chacun doit
        /// remplir l'écran de son décor (Resources/Scenes/scene_&lt;id&gt;.json), avec ses réponses à cliquer dans le lieu ou les cartes des joueurs
        /// sous l'enseigne. Puis un vrai clic sur un plateau de la Balance, et les horloges de toutes les pièces qui bougent.
        /// Sur demande seulement (-deck-click-lots L). Captures ArtDirection/scenes/unity_&lt;id&gt;.png.
        /// </summary>
        private static readonly string[] LieuxIds = { "balance", "arc", "champ", "offrande", "pari", "archives", "casiers",
            "trou", "gamelle", "guichet", "marteau", "onction", "garde", "reliquaire", "couronnement", "serrure", "enlevement", "fez", "fouille" };

        /// Le Jugement et les événements complotistes (11 décembre) : lot R, mêmes contrôles que le lot L (fichiers, horloges, lieu à l'écran,
        /// une capture par lieu dans ArtDirection/scenes/unity_<id>.png), puis un vrai clic sur le bouton « AGARTHA » de l'ascenseur.
        private static readonly string[] ComplotsIds = { "jugement", "mur_glace", "agartha", "pole", "ile", "reptiliens", "terre_plate", "illuminati",
            "trainees", "lune", "pigeons", "agents", "pyramides", "nibiru", "chapeau_alu", "dome", "triangle", "templiers",
            "karaoke", "loch", "finlande", "bug2000", "dahu", "pilule" };   // les six Curiosités (19 décembre)

        private IEnumerator LotComplots(int me) => LotLieux(me, ComplotsIds, "agartha");

        private IEnumerator LotLieux(int me) => LotLieux(me, LieuxIds, null);

        private IEnumerator LotLieux(int me, string[] LieuxIds, string clickId)
        {
            _c.NewGame(43);
            // les robots attendent : sinon ils votent et l'événement se referme avant la capture
            bool botsL = _c.botsForOtherSeats; _c.botsForOtherSeats = false;
            foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
            var game = _c.Authority.Game;
            // le Bagage refuse les événements : on avance d'abord jusqu'à une phase hors Bagage et hors combat
            _c.AdvanceUntil(me, v => v.hasFlow && v.flow.phase != (int)Deck.Rules.Flow.FlowPhase.Bag && v.phase != "Combat", 2000);
            // un autre joueur porte une fiole : la deuxième ligne de sa rangée doit tenir sur la feuille du décor (12 déc.)
            { var fr = game.Run; string fid = fr.Catalog.Fioles.Keys.FirstOrDefault(); int o2 = _c.Authority.Players.First(p => p != me); if (fid != null && fr.Party[o2].Fioles.Count == 0) fr.Party[o2].Fioles.Add(fid); }
            int other = _c.Authority.Players.First(p => p != me);
            yield return Move(new Vector2(1400f, 160f)); // la souris sur le titre : aucune réponse ne se soulève sur les captures
            // les fichiers : chaque lieu a son décor, ses images et ses bruits
            foreach (string id in LieuxIds)
            {
                var spec = CombatScreen.SceneOf(id);
                if (spec == null) { Check(false, "lieu « " + id + " » : Resources/Scenes/scene_" + id + ".json se charge"); continue; }
                var miss = new List<string>();
                if (Resources.Load<Texture2D>("Decors/" + spec.decor) == null) miss.Add("Decors/" + spec.decor);
                foreach (var o in spec.objets) { if (Resources.Load<Sprite>("Ui/" + o.sprite) == null) miss.Add(o.sprite); if (!string.IsNullOrEmpty(o.son) && Resources.Load<AudioClip>("Audio/Sons/" + o.son) == null) miss.Add(o.son + ".wav"); }
                foreach (var c in spec.calques)
                {
                    foreach (string fr in c.frames) if (!string.IsNullOrEmpty(fr) && Resources.Load<Sprite>("Ui/" + fr) == null) miss.Add(fr);
                    foreach (string so in c.sons) if (!string.IsNullOrEmpty(so) && Resources.Load<AudioClip>("Audio/Sons/" + so) == null) miss.Add(so + ".wav");
                }
                Check(miss.Count == 0, "lieu « " + id + " » : décor, " + spec.objets.Length + " réponses et " + spec.calques.Length + " calques se chargent" + (miss.Count > 0 ? " (manquent : " + string.Join(", ", miss.Distinct()) + ")" : ""));
            }
            // les horloges : sur deux tours de boucle, chaque calque passe par toutes ses images
            var stuck = new List<string>();
            foreach (string id in LieuxIds)
            {
                var spec = CombatScreen.SceneOf(id); if (spec == null) continue;
                for (int k = 0; k < spec.calques.Length; k++)
                {
                    var c = spec.calques[k]; if (c.frames.Length <= 1) continue;
                    float total = c.durees.Sum(d => Mathf.Max(0.01f, d));
                    var seen = new HashSet<int>();
                    for (float t = 0f; t < total * 2f; t += 0.005f) seen.Add(CombatScreen.SceneStep(c, t));
                    if (seen.Count != Mathf.Min(c.frames.Length, c.durees.Length)) stuck.Add(id + "#" + k + " (" + seen.Count + "/" + c.frames.Length + ")");
                }
            }
            Check(stuck.Count == 0, "les pièces qui bougent passent par toutes leurs images" + (stuck.Count > 0 ? " (bloquées : " + string.Join(", ", stuck) + ")" : ""));
            // à l'écran : un lieu après l'autre
            foreach (string id in LieuxIds)
            {
                var spec = CombatScreen.SceneOf(id); if (spec == null) continue;
                game.ForceEvent(id);
                _c.SelectSeat(other); _c.SelectSeat(me);
                Settle(); yield return new WaitForSecondsRealtime(1.2f); Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(0.3f);
                var e = View(me).flow.evt;
                if (e == null || e.id != id) { Check(false, "lieu « " + id + " » : l'événement s'ouvre (à l'écran : « " + (e != null ? e.id : "?") + " », phase " + View(me).flow.phase + ")"); continue; }
                Check(Screen.DebugSceneOn && Screen.DebugSceneId == id, "« " + e.title + " » se joue dans son lieu, plein écran (lieu à l'écran : « " + Screen.DebugSceneId + " »)");
                if (spec.layout == "objets")
                {
                    int want = spec.objets.Count(o => o.option >= 0 && e.options.Any(x => x.index == o.option));
                    Check(want >= 2 && Screen.DebugSceneObjets == want, "« " + e.title + " » : ses " + want + " réponses sont des choses à cliquer dans le lieu (" + Screen.DebugSceneObjets + " à l'écran)");
                    Check(spec.objets.Where(o => o.option >= 0).All(o => Screen.DebugTargetStage("event:" + o.option).x > 0f), "« " + e.title + " » : chaque réponse est bien à l'écran");
                    // les choix à mi-hauteur, dans la moitié vide du décor, l'un sous l'autre (Loïc, 22 et 23 décembre) ; la chose reste dans le lieu, à gauche
                    var mids = spec.objets.Where(o => o.option >= 0 && e.options.Any(x => x.index == o.option)).Select(o => Screen.DebugTargetStage("event:" + o.option)).OrderBy(m => m.y).ToList();
                    bool apart = true; for (int k = 1; k < mids.Count; k++) if (mids[k].y - mids[k - 1].y < 120f) apart = false;
                    Check(mids.Count > 0 && apart && mids.All(m => Mathf.Abs(m.x - spec.colonne) < 5f && m.y > 250f && m.y < 850f), "« " + e.title + " » : les choix sont l'un sous l'autre, à mi-hauteur (" + string.Join(" ", mids) + ")");
                    var things = spec.objets.Where(o => o.option >= 0 && e.options.Any(x => x.index == o.option)).Select(o => Screen.DebugTargetStage("chose:" + o.option)).ToList();
                    Check(things.All(m => m.x > 0f && m.x < spec.colonne - 290f), "« " + e.title + " » : ses choses se voient dans le décor, hors de la colonne (" + string.Join(" ", things) + ")");
                }
                else Check(!Screen.DebugBackroomsRoom, "« " + e.title + " » : les cartes des joueurs sont posées dans le lieu, sous l'enseigne");
                if (spec.layout != "objets") yield return new WaitForSecondsRealtime(2.4f); // les cartes des joueurs entrent en marchant : la capture attend qu'elles soient posées
                yield return Shot("../scenes/unity_" + id + ".png");
            }
            if (clickId != null)
            {
                // un vrai clic sur la première réponse du lieu
                game.ForceEvent(clickId);
                _c.SelectSeat(other); _c.SelectSeat(me);
                Settle(); yield return new WaitForSecondsRealtime(1.0f); Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                yield return Click(Screen.DebugTargetStage("event:0"));
                Settle(); yield return new WaitForSecondsRealtime(0.8f);
                var ec = View(me).flow.evt;
                Check(ec != null && ec.id == clickId && ec.myVote == 0, "un clic sur la première réponse de « " + clickId + " » vote pour elle (vote " + (ec != null ? ec.myVote : -9) + ")");
                yield return Move(new Vector2(1400f, 160f));
                yield return Shot("../scenes/unity_" + clickId + "_choisi.png");
                _c.botsForOtherSeats = botsL;
                Settle();
                yield break;
            }
            // un vrai clic : le plateau de gauche de la Balance
            game.ForceEvent("balance");
            _c.SelectSeat(other); _c.SelectSeat(me);
            Settle(); yield return new WaitForSecondsRealtime(1.0f); Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
            Vector2 pan = Screen.DebugTargetStage("event:0");
            Debug.Log("[CLIC] lot L : plateau de gauche à " + pan + " : " + HitsAt(pan));
            yield return Click(pan);
            Settle(); yield return new WaitForSecondsRealtime(0.8f);
            var eb = View(me).flow.evt;
            Check(eb != null && eb.id == "balance" && eb.myVote == 0, "un clic sur le plateau de gauche vote pour lui (vote " + (eb != null ? eb.myVote : -9) + ")");
            yield return Move(new Vector2(1400f, 160f));
            yield return Shot("../scenes/unity_balance_choisi.png");
            // l'Onction (vote à patte levée, règle du 10 déc. au soir) : un clic sur la fiole de gauche ; les signes des votants partent du coin
            // gauche de l'étiquette, le tampon « TON CHOIX » garde le coin droit (capture à relire : rien ne se touche)
            game.ForceEvent("onction");
            _c.SelectSeat(other); _c.SelectSeat(me);
            Settle(); yield return new WaitForSecondsRealtime(1.0f); Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
            yield return Click(Screen.DebugTargetStage("event:0"));
            Settle(); yield return new WaitForSecondsRealtime(0.8f);
            var eo = View(me).flow.evt;
            Check(eo != null && eo.id == "onction" && eo.myVote == 0, "un clic sur la fiole de gauche vote pour elle (vote " + (eo != null ? eo.myVote : -9) + ")");
            yield return Move(new Vector2(1400f, 160f));
            yield return Shot("../scenes/unity_onction_choisi.png");
            // le Fez joué jusqu'au bout : tout le monde désigne le même joueur, et le chapeau tombe sur sa tête, sur sa carte du compte rendu
            game.ForceEvent("fez");
            _c.SelectSeat(other); _c.SelectSeat(me);
            Settle(); yield return new WaitForSecondsRealtime(1.2f); Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(0.3f);
            var ef = View(me).flow.evt;
            if (ef == null || ef.id != "fez") Check(false, "le Fez s'ouvre pour être joué jusqu'au bout (à l'écran : « " + (ef != null ? ef.id : "?") + " »)");
            else
            {
                int chosen = ef.options.Any(x => x.index == other) ? other : ef.options.Count > 0 ? ef.options[0].index : -1;
                int flights0 = Screen.DebugFezFlights;
                foreach (int p in _c.Authority.Players) _c.SubmitAs(PlayerIntent.Flow(p, Deck.Rules.Flow.IntentKind.VoteEvent, chosen, -1, -1));
                Settle();
                for (float w = 0f; (Screen.DebugFezFlights == flights0 || Screen.DebugFezLanded == "") && w < 6f; w += 0.1f) { Settle(); yield return new WaitForSecondsRealtime(0.1f); }
                string wears = View(me).flow.seats.First(x => x.player == chosen).classId;
                Check(Screen.DebugFezFlights > flights0 && Screen.DebugFezLanded == wears && View(me).flow.fez == chosen,
                    "le Fez désigne son porteur : il tombe sur sa tête, sur sa carte du compte rendu (envol " + (Screen.DebugFezFlights - flights0) + ", posé sur « " + Screen.DebugFezLanded + " », porteur " + View(me).flow.fez + ", voulu " + chosen + ")");
                yield return new WaitForSecondsRealtime(0.5f); // la carte a fini son petit rebond : la capture montre le compte rendu entier, le héros coiffé
                yield return Shot("../scenes/unity_fez_pose.png");
            }
            _c.botsForOtherSeats = botsL;
            Settle();
        }

        /// <summary>
        /// Lot F, la Forge se voit : l'épée du Crapaud grandit sur sa carte (cinq tailles), et le repère « vie en entrant » est posé sur
        /// la barre de vie d'un héros entré blessé. Captures ArtDirection/lisibilite/unity_forge_0..4.png.
        /// </summary>
        private IEnumerator LotForge(int me)
        {
            _c.NewGame(43);
            foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
            var run = _c.Authority.Game.Run;
            int crap = Enumerable.Range(0, run.Party.Count).FirstOrDefault(i => run.Party[i].ClassId == "crapaud");
            int other = _c.Authority.Players.First(p => p != crap);
            // le Crapaud entre blessé : le repère doit se poser vers les deux tiers de sa barre
            int max = run.Party[crap].MaxHp > 0 ? run.Party[crap].MaxHp : run.Catalog.Classes["crapaud"].MaxHp;
            run.Party[crap].Hp = Mathf.Max(1, max * 2 / 3);
            // douze « L'Épée » dans son deck, pour qu'il en ait une en main dès le premier tour : son image doit grossir aussi
            if (run.Catalog.Cards.ContainsKey("epee")) for (int k = 0; k < 12; k++) run.Party[crap].Deck.Add(new Deck.Rules.Arcana.CardInst { Def = run.Catalog.Cards["epee"] });
            if (run.Catalog.Cards.ContainsKey("fourneau")) for (int k = 0; k < 6; k++) run.Party[crap].Deck.Add(new Deck.Rules.Arcana.CardInst { Def = run.Catalog.Cards["fourneau"] }); // de quoi forger pour de vrai
            bool ok = _c.AdvanceUntil(crap, v => v.phase == "Combat" && !v.over && v.hand.Count > 0 && !v.endedTurn, 4000);
            if (!ok) { Check(false, "lot F : un combat arrive"); yield break; }
            yield return Move(new Vector2(1400f, 160f)); // la souris loin de la main : aucune carte ne grossit sur les captures
            _c.SelectSeat(other); _c.SelectSeat(crap);
            Settle(); yield return new WaitForSecondsRealtime(1.5f); Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(1.0f);
            Check(Screen.DebugStartMarks >= 1, "le repère « vie en entrant » est posé sur la barre du héros entré blessé (" + Screen.DebugStartMarks + " repère, à " + Screen.DebugStartMarkAt.ToString("0.00") + " de la barre)");
            Check(Screen.DebugForgeTier == 0, "sans Forge, le Crapaud a sa petite épée (taille " + Screen.DebugForgeTier + ", planche « " + Screen.DebugForgeSheet + " »)");
            yield return Shot("../lisibilite/unity_forge_0.png");
            int[] steps = Deck.UI.CombatScreen.ForgeSteps;
            int grown = Screen.DebugForgeGrowths;
            int swordWords0 = Screen.DebugSwordWords;
            for (int t = 1; t <= steps.Length; t++)
            {
                Screen.DebugForgeForce = steps[t - 1];
                _c.SelectSeat(other); _c.SelectSeat(crap);
                Settle(); yield return new WaitForSecondsRealtime(0.6f);
                Check(Screen.DebugForgeTier == t && Screen.DebugForgeSheet == "flip_crapaud_forge" + t, "Forge " + steps[t - 1] + " : l'épée passe à la taille " + t + " (affichée : " + Screen.DebugForgeTier + ", planche « " + Screen.DebugForgeSheet + " »)");
                bool swordInHand = View(crap).hand.Any(c => c.cardId != null && c.cardId.StartsWith("epee") && !c.cardId.Contains("nenuphar"));
                if (swordInHand) Check(Screen.DebugSwordArt == "epee_forge" + t, "la carte « L'Épée » de la main prend l'image de la taille " + t + " (image : « " + Screen.DebugSwordArt + " »)");
                else Debug.Log("[CLIC] lot F : pas de « L'Épée » dans la main, l'image de la carte n'est pas vérifiée");
                Check(Screen.DebugStateLine.Contains("FORGE " + steps[t - 1]), "le chiffre de la Forge est écrit en pastille sous le Crapaud (« FORGE " + steps[t - 1] + " » ; états à l'écran : « " + Screen.DebugStateLine + " »)");
                Check(Screen.DebugSwordWords == swordWords0 + t, "le mot de l'épée s'écrit sur la carte quand elle grandit (« " + Screen.DebugLastSwordWord + " », ligne " + Screen.DebugSwordWordRank + ", " + (Screen.DebugSwordWords - swordWords0) + " mot(s))");
                if (t == 1) yield return Shot("../lisibilite/unity_forge_grandit.png"); // le mot « L'ÉPÉE GRANDIT » est encore à l'écran
                yield return new WaitForSecondsRealtime(1.8f);
                Settle();
                yield return Shot("../lisibilite/unity_forge_" + t + ".png");
            }
            Check(Screen.DebugForgeGrowths - grown == steps.Length, "l'épée a grandi " + (Screen.DebugForgeGrowths - grown) + " fois à l'écran (attendu : " + steps.Length + ")");
            Screen.DebugForgeForce = -1;
            _c.SelectSeat(other); _c.SelectSeat(crap);
            Settle(); yield return new WaitForSecondsRealtime(0.4f);
            Check(Screen.DebugForgeTier == 0, "sans forçage, l'épée revient à la vraie Forge du combat (taille " + Screen.DebugForgeTier + ")");
            // Une VRAIE Forge (sans forçage) : le Crapaud joue « Ventre-Fourneau » (Forge 4) ; le mot « +4 FORGE » sort sur sa carte,
            // puis la pastille « FORGE 4 » reste sous lui, et la carte « L'Épée » de la main prend son image de taille 1.
            {
                var cbF = View(crap).flow?.combat;
                var forgeCard = cbF?.hand.FirstOrDefault(c => c.playable && c.id != null && (c.id.StartsWith("fourneau") || c.id.StartsWith("coup_d_enclume")));
                var foeF = cbF?.foes.FirstOrDefault(f => f.alive);
                if (forgeCard != null && foeF != null)
                {
                    int forge0 = cbF.heroes.First(h => h.player == crap).forge;
                    int words0 = Screen.DebugStateWords; Screen.DebugStateWordLog = "";
                    _c.Submit(PlayerIntent.Flow(crap, Deck.Rules.Flow.IntentKind.PlayCard, forgeCard.index, forgeCard.aim == 1 ? foeF.id : -1, -1));
                    yield return new WaitForSecondsRealtime(0.7f);
                    int forge1 = View(crap).flow.combat.heroes.First(h => h.player == crap).forge;
                    Check(forge1 > forge0, "vraie Forge : « " + forgeCard.name + " » fait monter la Forge du Crapaud (" + forge0 + " → " + forge1 + ")");
                    Check(Screen.DebugStateWords > words0 && Screen.DebugStateWordLog.Contains("+" + (forge1 - forge0) + " FORGE"), "vraie Forge : le mot « +" + (forge1 - forge0) + " FORGE » sort sur la carte (mots : « " + Screen.DebugStateWordLog + " »)");
                    yield return new WaitForSecondsRealtime(0.9f); // les mots sortent après le coup : « +4 FORGE », puis « L'ÉPÉE GRANDIT » une ligne plus haut
                    yield return Shot("../lisibilite/unity_forge_vraie.png");
                    yield return new WaitForSecondsRealtime(2.6f); Settle();
                    Check(Screen.DebugStateLine.Contains("FORGE " + forge1), "vraie Forge : la pastille dit « FORGE " + forge1 + " » (états : « " + Screen.DebugStateLine + " »)");
                    if (View(crap).flow.combat.hand.Any(c => c.id != null && c.id.StartsWith("epee") && !c.id.Contains("nenuphar")))
                        Check(Screen.DebugSwordArt == "epee_forge" + Deck.UI.CombatScreen.ForgeTier(forge1), "vraie Forge : « L'Épée » en main a l'image de sa taille (« " + Screen.DebugSwordArt + " »)");
                    var swordV = View(crap).flow.combat.hand.FirstOrDefault(c => c.id == "epee");
                    if (swordV != null) { var mm = System.Text.RegularExpressions.Regex.Match(swordV.text ?? "", @"(\d+) dégâts"); Check(mm.Success && int.Parse(mm.Groups[1].Value) >= 8 + forge1, "vraie Forge : le texte de « L'Épée » compte la Forge (« " + swordV.text + " »)"); }
                    yield return Shot("../lisibilite/unity_forge_vraie_apres.png");
                    // la carte « L'Épée » survolée : son chiffre de dégâts compte la Forge de ce combat
                    yield return Move(new Vector2(530f, 1000f)); yield return new WaitForSecondsRealtime(0.8f);
                    yield return Shot("../lisibilite/unity_forge_vraie_epee.png");
                    yield return Move(new Vector2(1400f, 160f)); yield return new WaitForSecondsRealtime(0.3f);
                }
                else Debug.Log("[CLIC] lot F : pas de carte de Forge jouable en main, la vraie Forge n'est pas capturée");
            }
            // la fin du combat (écran de Victoire), puis le combat suivant : rien ne casse, l'épée suit la Forge du nouveau combat
            int fights0 = View(crap).hasFlow ? View(crap).flow.reports.Count : 0;
            bool won = _c.AdvanceUntil(crap, v => v.over || (v.phase == "Reward" && v.rewardPending), 4000) && View(crap).phase == "Reward";
            if (won)
            {
                Settle(); yield return new WaitForSecondsRealtime(1.0f); Settle();
                Check(View(crap).phase == "Reward", "lot F : l'écran de Victoire s'ouvre après le combat de la Forge");
                bool next = _c.AdvanceUntil(crap, v => v.over || (v.phase == "Combat" && !v.endedTurn && v.hand.Count > 0 && v.hasFlow && v.flow.reports.Count > fights0 && v.flow.combat != null), 6000) && View(crap).phase == "Combat";
                if (next)
                {
                    _c.SelectSeat(other); _c.SelectSeat(crap);
                    Settle(); yield return new WaitForSecondsRealtime(1.2f); Settle();
                    var hv = View(crap).flow.combat.heroes.FirstOrDefault(h => h.player == crap);
                    int want = hv != null ? Deck.UI.CombatScreen.ForgeTier(hv.forge) : 0;
                    Check(Screen.DebugForgeTier == want, "au combat suivant, l'épée suit la Forge du nouveau combat (Forge " + (hv != null ? hv.forge : -1) + " : taille " + Screen.DebugForgeTier + ", attendu " + want + ", planche « " + Screen.DebugForgeSheet + " »)");
                    yield return Shot("../lisibilite/unity_forge_combat_suivant.png");
                }
                else Debug.Log("[CLIC] lot F : pas de combat suivant (fin " + _c.Over + ")");
            }
            else Debug.Log("[CLIC] lot F : le combat n'a pas été gagné (fin " + _c.Over + ")");
            _c.SelectSeat(me);
        }

        /// <summary>
        /// Lot D, la fausse piste : vu du possédé, il choisit un joueur ; à la fin du combat suivant, la Taupe la remet à ce joueur, devant tous, à la
        /// place de la vraie.
        /// </summary>
        private IEnumerator LotPorte(int me)
        {
            _c.NewGame(17);
            foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
            int ps = _c.Authority.Players.FirstOrDefault(p => View(p).hasFlow && View(p).flow.possessed);
            bool bots = Deck.Rules.Flow.FlowBot.BotsPlant; Deck.Rules.Flow.FlowBot.BotsPlant = false;   // sinon le robot choisit avant le clic
            bool ok = _c.AdvanceUntil(ps, v => v.hasFlow && v.flow.plantsLeft > 0 && v.phase != "Combat" && !v.over, 8000);
            Deck.Rules.Flow.FlowBot.BotsPlant = bots;
            if (!ok) { Check(false, "lot D : le possédé a une fausse piste à donner (reste " + (View(ps).hasFlow ? View(ps).flow.plantsLeft : -1) + ", fin " + _c.Over + ")"); yield break; }
            _c.SelectSeat(ps);
            Settle(); yield return new WaitForSecondsRealtime(1.2f); Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(0.3f);
            Screen.DebugOpenPlant(); yield return new WaitForSecondsRealtime(0.4f);
            Check(Screen.DebugPlantRows == 3, "lot D : le possédé ouvre « une fausse piste » (" + Screen.DebugPlantRows + " joueurs)");
            yield return Shot("../indices/unity_fausse_piste.png");
            int to = _c.Authority.Players.First(p => p != ps);
            yield return Click(Screen.DebugTargetStage("plant:to" + to)); yield return new WaitForSecondsRealtime(0.6f);
            Check(View(ps).flow.plantTarget == to && View(ps).flow.plantsLeft == 1, "lot D : la fausse piste attend la fin du combat (pour le siège " + View(ps).flow.plantTarget + ")");
            int reports0 = View(to).flow.reports.Count;
            ok = _c.AdvanceUntil(to, v => v.hasFlow && v.flow.reports.Count > reports0 && v.phase != "Combat", 8000);
            Check(ok && _c.LogOf(ps).Any(l => l.key == "piste_echangee") && View(to).flow.fiches.Any(x => x.kind == 3 && !x.slipped), "lot D : après le combat, la Taupe la remet au joueur choisi");
            if (ok)
            {
                _c.SelectSeat(to);
                Settle(); yield return new WaitForSecondsRealtime(1.2f); Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                Screen.DebugOpenCarnet(); yield return new WaitForSecondsRealtime(0.6f);
                yield return Shot("../indices/unity_fausse_piste_recue.png");
                // le tableau d'enquête avec une piste cliquée (sa colonne soulignée) : la grande partie de robots finit souvent avant la Veillée, depuis que la vie est rare
                if (Screen.DebugFocusFirstPiste()) { yield return new WaitForSecondsRealtime(0.5f); Check(Screen.DebugBoardOpen && Screen.DebugBoardFocus >= 0, "lot A : un clic sur une piste ouvre son procès-verbal, la colonne soulignée"); yield return Shot("../indices/unity_tableau_enquete.png"); }
                else Debug.Log("[CLIC] lot D : aucune piste à cliquer dans le carnet");
                Screen.DebugClosePopup();
            }
            _c.SelectSeat(me);
        }

        /// <summary>Lot K : la carte de héros du Rat au premier combat (le couteau dans la patte), vue de son siège.</summary>
        private IEnumerator LotRat(int me)
        {
            _c.NewGame(23);
            foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
            var run = _c.Authority.Game.Run;
            int rat = Enumerable.Range(0, run.Party.Count).FirstOrDefault(i => run.Party[i].ClassId == "rat");
            bool ok = _c.AdvanceUntil(rat, v => v.phase == "Combat" && !v.over && v.hand.Count > 0 && !v.endedTurn, 4000);
            Check(ok, "lot K : un combat avec le Rat");
            if (!ok) yield break;
            yield return Move(new Vector2(1400f, 160f));
            _c.SelectSeat(me); _c.SelectSeat(rat);
            Settle(); yield return new WaitForSecondsRealtime(1.5f); Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(3.5f);
            Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(1.5f);
            yield return Shot("../lisibilite/unity_rat_couteau.png");
            _c.SelectSeat(me);
        }

        /// <summary>
        /// Lot Q (demande de Loïc du 10 décembre : « les invocations du Serpent toutes différentes et animées ») : la Couleuvre, l'Hydre et le
        /// Basilic tour à tour sur la carte du Serpent (au-dessus de son nom). Chacun : sa planche (planche_&lt;id&gt;), la boucle de repos qui tourne, puis la morsure (capture
        /// au claquement des crocs), le coup reçu et la mort joués à la main. Enfin une vraie morsure de fin de tour, jouée par les robots.
        /// Captures dans ArtDirection/familiers/.
        /// </summary>
        private IEnumerator LotFamiliers(int me)
        {
            bool full = _c.fullGame;
            _c.fullGame = false;
            int snake = -1;
            bool ok = false;
            foreach (int seed in new[] { 7, 23, 3, 11 })
            {
                _c.NewGame(seed);
                foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                var run = _c.Authority.Game.Run;
                snake = Enumerable.Range(0, run.Party.Count).Where(i => run.Party[i].ClassId == "serpent").DefaultIfEmpty(-1).First();
                if (snake < 0) continue;
                ok = _c.AdvanceUntil(snake, v => v.phase == "Combat" && !v.over && v.flow?.combat != null && v.hand.Count > 0 && !v.endedTurn, 4000);
                if (ok) break;
            }
            Check(ok, "lot Q : un combat avec le Serpent");
            if (!ok) { _c.fullGame = full; _c.SelectSeat(me); yield break; }
            yield return Move(new Vector2(1400f, 160f));
            // Les gestes joués à la main ne doivent pas être coupés par la partie qui tourne derrière : dans le test complet, les robots des
            // autres sièges jouent en temps réel, et un coup d'ange sur la bête (« coup reçu ») remplaçait la mort du Basilic (case 41 au lieu
            // de 55 à 60, retour du PC du 10 décembre). Comme aux lots B, L et P : robots arrêtés le temps des gestes, puis rendus.
            bool botsQ = _c.botsForOtherSeats; _c.botsForOtherSeats = false;
            foreach (string id in new[] { "couleuvre", "hydre", "basilic" })
            {
                var k = _c.Authority.Game.Combat;
                var hero = k != null && snake < k.Heroes.Count ? k.Heroes[snake] : null;
                if (hero == null || !hero.Alive) { Check(false, "lot Q : le Serpent est debout pour invoquer " + id); break; }
                k.Summon(hero, id);
                _c.SelectSeat(snake);
                Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                yield return new WaitForSecondsRealtime(1.5f);
                Settle();
                // au repos : la boucle tourne (8 images par seconde), ce n'est plus une image fixe
                var seen = new HashSet<int>();
                for (int i = 0; i < 30; i++) { seen.Add(Screen.DebugFamiliarFrame); yield return new WaitForSecondsRealtime(0.05f); }
                Check(Screen.DebugFamiliarId == id && Screen.DebugFamiliarSheet == "planche_" + id && seen.Count >= 4,
                    "lot Q : " + id + " sur la carte du Serpent, animé au repos (" + seen.Count + " images différentes en 1,5 s, planche « " + Screen.DebugFamiliarSheet + " »)");
                yield return Shot("../familiers/unity_" + id + "_repos.png");
                // sa place (retour du PC du 10 décembre) : toute sa case sur la carte du Serpent, pieds au-dessus du cartouche du nom (14 % du bas)
                Rect fbox = Screen.DebugFamiliarBox, fcard = Screen.DebugFamiliarCard;
                float nameTop = fcard.yMax - fcard.height * 0.14f, feet = Screen.DebugFamiliarFeet;
                Check(fbox.width > 0f && fbox.xMin >= fcard.xMin - 2f && fbox.xMax <= fcard.xMax + 2f && feet <= nameTop - 2f,
                    "lot Q : " + id + " reste sur la carte du Serpent, au-dessus du nom (case x " + fbox.xMin.ToString("0") + "-" + fbox.xMax.ToString("0") + ", carte x " + fcard.xMin.ToString("0") + "-" + fcard.xMax.ToString("0") + ", pieds y " + feet.ToString("0") + ", nom dès y " + nameTop.ToString("0") + ")");
                // la morsure : capture au claquement des crocs (image 5 du geste, case 33)
                Screen.DebugPlayFamiliar("mord");
                yield return new WaitForSecondsRealtime(0.43f);
                int fb = Screen.DebugFamiliarFrame;
                Check(fb >= 31 && fb <= 35, "lot Q : " + id + " mord (case " + fb + ", les crocs claquent à la case 33)");
                yield return Shot("../familiers/unity_" + id + "_morsure.png");
                yield return new WaitForSecondsRealtime(1f);
                Screen.DebugPlayFamiliar("touche");
                yield return new WaitForSecondsRealtime(0.2f);
                int ft = Screen.DebugFamiliarFrame;
                Check(ft >= 38 && ft <= 43, "lot Q : " + id + " recule sous un coup (case " + ft + ", geste « " + Screen.DebugFamiliarClip + " »)");
                yield return new WaitForSecondsRealtime(0.8f);
                int hurts0 = Screen.DebugFamiliarHurts;
                Screen.DebugPlayFamiliar("mort");
                yield return new WaitForSecondsRealtime(0.5f);
                int fm = Screen.DebugFamiliarFrame;
                Check(fm >= 55 && fm <= 60, "lot Q : " + id + " meurt (case " + fm + ", geste « " + Screen.DebugFamiliarClip + " »"
                    + (Screen.DebugFamiliarHurts > hurts0 ? ", un vrai coup d'ange l'a interrompu" : "") + ")");
                yield return Shot("../familiers/unity_" + id + "_mort.png");
                yield return new WaitForSecondsRealtime(1.2f);
                Check(Screen.DebugFamiliarFrame >= 0 && Screen.DebugFamiliarFrame < 16, "lot Q : " + id + " revient au repos après le geste (case " + Screen.DebugFamiliarFrame + ")");
            }
            _c.botsForOtherSeats = botsQ;
            // Une vraie morsure : tous les sièges finissent le tour PAS À PAS, comme en partie (une action par siège, l'écran anime chaque
            // petit lot), et le familier mord à la fin du tour des héros. Un seul grand saut de tout le tour (AdvanceUntil) dépassait, quand
            // aucun robot n'avait joué avant, les 24 cartes au-delà desquelles l'écran ne rejoue rien (BacklogCards) : 0 morsure animée au
            // test complet, alors que les règles avaient bien mordu (retour du PC du 11 décembre).
            int bites0 = Screen.DebugFamiliarBites, lines0 = Screen.DebugFamiliarBiteLines;
            int round0 = View(snake).flow?.combat?.round ?? 0;
            for (int i = 0; i < 400; i++)
            {
                var v = View(snake);
                if (v == null || v.phase != "Combat" || v.over || v.flow?.combat == null || v.flow.combat.round > round0) break;
                Settle();
                if (!_c.StepAll()) break;
                yield return new WaitForSecondsRealtime(0.05f);
            }
            float w0 = Time.realtimeSinceStartup;
            while (Screen.DebugFamiliarBites <= bites0 && Time.realtimeSinceStartup - w0 < 12f) { Settle(); yield return new WaitForSecondsRealtime(0.1f); }
            Check(Screen.DebugFamiliarBites > bites0, "lot Q : à la fin du tour du Serpent, son familier mord pour de vrai (" + (Screen.DebugFamiliarBites - bites0) + " morsure(s) animée(s), "
                + (Screen.DebugFamiliarBiteLines - lines0) + " dans les règles, dernier effet « " + Screen.DebugFamiliarFx + " »)");
            // le combat suivant commence : la bête du combat d'avant ne reste pas dessous, avec ses mots (partie entière du 26 décembre sur le PC)
            var kq = _c.Authority.Game.Combat;
            if (kq != null && !kq.Over && snake < kq.Heroes.Count && kq.Heroes[snake].Alive) kq.Summon(kq.Heroes[snake], "couleuvre");
            _c.SelectSeat(snake); Settle(); yield return new WaitForSecondsRealtime(1.2f);
            int beasts0 = Screen.DebugFamiliarsSeen;
            string before = View(snake).flow?.combat?.encounterId ?? "";
            if (beasts0 > 0 && _c.AdvanceUntil(snake, v => v.phase == "Combat" && !v.over && v.flow?.combat != null && v.flow.combat.encounterId != before, 6000))
            {
                yield return null; yield return null;
                int owed = View(snake).flow.combat.heroes.Count(h => h.hasFamiliar);
                Check(Screen.DebugFamiliarsSeen == owed, "lot Q : au combat suivant (« " + View(snake).flow.combat.encounterName + " »), plus de familier du combat d'avant (" + Screen.DebugFamiliarsSeen + " à l'écran, "
                    + owed + " dans les règles, " + beasts0 + " avant)");
                yield return Shot("../familiers/unity_combat_suivant.png");
            }
            else Check(false, "lot Q : un combat suivant après celui du familier (" + beasts0 + " à l'écran avant)");
            _c.fullGame = full;
            _c.SelectSeat(me);
        }

        /// <summary>
        /// Lot P : quatre paquets au choix (relique « Œil de verre ») : les colonnes se resserrent (1800 / 4 = 450) et tiennent dans l'écran,
        /// avec la bande basse de Salem ; puis un souvenir seul (après un événement), avec sa bande basse ; plus de bouton « À LA PLACE DE » (Troc retiré le 22 décembre).
        /// </summary>
        private IEnumerator LotPaquets(int me)
        {
            bool full = _c.fullGame;
            _c.fullGame = false;
            bool four = false;
            foreach (int seed in new[] { 11, 5, 21 })
            {
                _c.NewGame(seed);
                foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                if (!_c.Authority.Game.Run.GiveRelic(me, "oeil_de_verre")) { Debug.Log("[CLIC] lot P : relique « oeil_de_verre » refusée"); break; }
                if (!_c.AdvanceUntil(me, v => v.over || (v.phase == "Reward" && v.rewardPending && v.hasFlow && v.flow.reward.packSize > 1), 4000) || View(me).phase != "Reward") continue;
                four = true;
                _c.SelectSeat(me);
                Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); Screen.DebugSkipEndIntro();
                yield return Move(new Vector2(960f, 1060f));
                yield return new WaitForSecondsRealtime(2.5f);
                Settle(); Screen.DebugCloseMemory(); yield return null;
                Check(Screen.DebugPacks == 4, "lot P : quatre paquets au choix avec l'Œil de verre (" + Screen.DebugPacks + ")");
                Check(Mathf.Abs(Screen.DebugPackColumn - 450f) < 0.5f, "lot P : une colonne de paquet fait 450 de large (" + Screen.DebugPackColumn + ")");
                yield return Shot("../paquets/unity_paquets_4.png");
                yield return GuideOverlay("paquets", "paquets_4");
                yield return Move(new Vector2(1500f, 730f)); yield return new WaitForSecondsRealtime(0.8f);
                yield return Shot("../paquets/unity_paquets_4_survol.png");
                yield return Move(new Vector2(960f, 1060f));
                Screen.DebugFioleFound(); yield return new WaitForSecondsRealtime(0.5f);
                yield return Shot("../paquets/unity_paquets_4_fioles.png");
                yield return GuideOverlay("paquets", "paquets_4_fioles");
                break;
            }
            Check(four, "lot P : un écran de quatre paquets");
            // un souvenir seul : les Archives, toute la table vote « Vider les tiroirs » (un souvenir d'élite chacun), robots en attente
            bool single = false;
            {
                _c.NewGame(5);
                foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                _c.AdvanceUntil(me, v => v.hasFlow && v.flow.phase != (int)Deck.Rules.Flow.FlowPhase.Bag && v.phase != "Combat", 2000);
                bool botsP = _c.botsForOtherSeats; _c.botsForOtherSeats = false;
                _c.Authority.Game.ForceEvent("archives");
                Settle(); yield return new WaitForSecondsRealtime(0.5f);
                var ev = View(me).hasFlow ? View(me).flow.evt : null;
                var vider = ev != null ? ev.options.FirstOrDefault(o => o.label.Contains("Vider")) : null;
                Debug.Log("[CLIC] lot P : Archives ouvertes " + (ev != null && ev.id == "archives") + ", option « Vider les tiroirs » " + (vider != null ? vider.index : -1));
                if (vider != null)
                    foreach (int p in _c.Authority.Players) _c.SubmitAs(PlayerIntent.Flow(p, Deck.Rules.Flow.IntentKind.VoteEvent, vider.index, -1, -1));
                _c.botsForOtherSeats = botsP;
                single = vider != null && _c.AdvanceUntil(me, v => v.over || (v.phase == "Reward" && v.rewardPending && v.hasFlow && v.flow.reward != null && v.flow.reward.packSize <= 1 && v.flow.reward.offers.Count > 0), 3000) && View(me).phase == "Reward";
                if (single)
                {
                    _c.SelectSeat(me);
                    Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); Screen.DebugSkipEndIntro();
                    yield return Move(new Vector2(960f, 1060f));
                    yield return new WaitForSecondsRealtime(2.5f);
                    Settle(); Screen.DebugCloseMemory(); yield return null;
                    Check(OnScreen("À LA PLACE DE").Count == 0, "lot P : un souvenir seul s'ajoute au deck, rien ne propose de remplacer une carte");
                    yield return Shot("../salem/unity_souvenir_seul.png");
                    yield return GuideOverlay("souvenir", "souvenir");
                }
            }
            Check(single, "lot P : un souvenir seul (après un événement)");
            _c.SelectSeat(me);
            _c.fullGame = full;
        }

        /// <summary>
        /// Lot W : l'écran de Victoire refait (feuille dessinée, tampon, barres, billet de la Taupe). Un vrai combat gagné en mode enquête,
        /// vu d'un siège qui ne reçoit pas la piste, puis du siège qui la reçoit ; aucun cadre ne mord sur un autre, ni sur l'équipe en haut
        /// à gauche, ni sur ONGLET SOMBRE en haut à droite.
        /// </summary>
        private IEnumerator LotVictoire(int me)
        {
            bool full = _c.fullGame;
            _c.fullGame = false;
            bool shown = false;
            foreach (int seed in new[] { 3, 5, 11, 13, 21, 29, 34, 42 })
            {
                _c.NewGame(seed);
                foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                if (!_c.AdvanceUntil(me, v => v.over || (v.phase == "Reward" && v.rewardPending), 4000)) continue;
                PlayerView v0 = View(me);
                if (v0.phase != "Reward" || !v0.hasFlow || !v0.flow.clues || v0.flow.reports.Count == 0) continue;
                int holder = v0.flow.reports[v0.flow.reports.Count - 1].holder;
                if (holder < 0) { Debug.Log("[CLIC] lot W : graine " + seed + ", la Taupe n'a rien glissé ; suivante"); continue; }
                shown = true;
                int poss = _c.Authority.Players.FirstOrDefault(p => View(p).flow.possessed);
                int other = _c.Authority.Players.Where(p => p != holder).OrderBy(p => p == poss ? 1 : 0).First();
                Debug.Log("[CLIC] lot W : graine " + seed + ", piste glissée au siège " + holder + " ; vue du siège " + other);
                foreach (var (seat, file) in new[] { (other, "unity_victoire.png"), (holder, "unity_victoire_ma_piste.png") })
                {
                    _c.SelectSeat(seat);
                    Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                    yield return Move(new Vector2(960f, 1060f));
                    yield return new WaitForSecondsRealtime(2.5f);
                    Settle(); Screen.DebugCloseMemory(); yield return null;
                    Check(Screen.DebugPvShown && Screen.DebugReportCols >= 5, "Victoire (siège " + seat + (seat == holder ? ", ma piste" : "") + ") : le procès-verbal du combat (" + Screen.DebugReportCols + " colonnes, " + Screen.DebugVictoryRows + " rangées)");
                    VictoryOverlaps(seat == poss);
                    yield return Shot("../victoire/" + file);
                }
                break;
            }
            Check(shown, "lot W : un combat gagné en mode enquête, avec une piste glissée");
            // la feuille de Victoire avec le sang versé par ses propres cartes : chaque héros a des « Saignée » (Perds 2 PV) dans son deck
            {
                bool bledShown = false;
                foreach (int seed in new[] { 5, 11, 21 })
                {
                    _c.NewGame(seed);
                    foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                    var runB = _c.Authority.Game.Run;
                    if (!runB.Catalog.Cards.ContainsKey("saignee")) break;
                    foreach (var hero in runB.Party) for (int k = 0; k < 5; k++) hero.Deck.Add(new Deck.Rules.Arcana.CardInst { Def = runB.Catalog.Cards["saignee"] });
                    if (!_c.AdvanceUntil(me, v => v.over || (v.phase == "Reward" && v.rewardPending), 4000) || View(me).phase != "Reward") continue;
                    _c.SelectSeat(me);
                    Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                    yield return Move(new Vector2(960f, 1060f));
                    yield return new WaitForSecondsRealtime(2.5f);
                    Settle(); Screen.DebugCloseMemory(); yield return null;
                    if (Screen.DebugVictoryBled.Length == 0) { Debug.Log("[CLIC] lot W : graine " + seed + ", pas de sang versé par ses propres cartes ; suivante"); continue; }
                    bledShown = true;
                    Check(Screen.DebugVictoryBled.Contains("rendu"), "Victoire : la ligne du sang versé par ses propres cartes (« " + Screen.DebugVictoryBled + " »)");
                    VictoryOverlaps(View(me).flow.possessed);
                    yield return Shot("../grande-carte/unity_victoire_sang.png");
                    break;
                }
                Check(bledShown, "lot W : une Victoire avec du sang versé par ses propres cartes");
            }
            _c.SelectSeat(me);
            _c.fullGame = full;
        }

        /// <summary>Les cadres de l'écran de Victoire, deux à deux, plus l'équipe (haut gauche) et ONGLET SOMBRE (haut droite, possédé).</summary>
        private void VictoryOverlaps(bool possessed)
        {
            var boxes = new Dictionary<string, Rect>(Screen.DebugVictoryBoxes);
            Rect team = Screen.DebugOthersRect();
            if (team.width > 0f) boxes["équipe"] = team;
            if (possessed) boxes["onglet sombre"] = new Rect(1708f, 82f, 196f, 44f);
            // posés exprès sur la feuille : le tampon, le billet qui arrive dans la colonne de son porteur
            var onSheet = new HashSet<string> { "tampon", "billet" };
            var keys = boxes.Keys.ToList();
            var bad = new List<string>();
            for (int i = 0; i < keys.Count; i++)
                for (int j = i + 1; j < keys.Count; j++)
                {
                    Rect a = boxes[keys[i]], b = boxes[keys[j]];
                    if (!a.Overlaps(b)) continue;
                    bool sheetPair = (keys[i] == "feuille" && onSheet.Contains(keys[j])) || (keys[j] == "feuille" && onSheet.Contains(keys[i]));
                    if (sheetPair) continue;
                    float ox = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin), oy = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
                    bad.Add(keys[i] + " × " + keys[j] + " (" + ox.ToString("0") + "×" + oy.ToString("0") + ")");
                }
            Debug.Log("[CLIC] cadres de la Victoire : " + string.Join(" ; ", boxes.Select(kv => kv.Key + " " + kv.Value.x.ToString("0") + "," + kv.Value.y.ToString("0") + " " + kv.Value.width.ToString("0") + "×" + kv.Value.height.ToString("0"))));
            Check(bad.Count == 0, "Victoire : aucun cadre ne mord sur un autre" + (bad.Count > 0 ? " (" + string.Join(", ", bad) + ")" : " (" + boxes.Count + " cadres)"));
        }

        /// <summary>Lot X : la table arrive sur le Christ cosmique (case 13) de la grande carte. Sa chambre en plein écran (10 déc. au soir) :
        /// deux réponses à cliquer dans le lieu ; je regarde par la lucarne, je lis la vraie distance, seul ; la table lit combien ont cru.</summary>
        private IEnumerator LotChrist(int me)
        {
            const int Info = (int)Deck.Rules.Flow.FlowPhase.MapInfo, PlacePh = (int)Deck.Rules.Flow.FlowPhase.Place;
            bool full = _c.fullGame;
            Deck.Authority.ArcanaAuthority.GrandMapMode = true;
            Deck.Rules.Flow.ArcanaGame.BotsSabotage = false; // pas de bandeau « Quelque chose d'horrible » ni de soucoupe devant les captures
            bool ok = false;
            for (int seed = 31; seed < 61 && !ok; seed++)
            {
                _c.NewGame(seed);
                foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                ok = _c.AdvanceUntil(me, v => v.hasFlow && v.flow.phase == PlacePh && v.flow.grid.placeId == "christ", 6000);
            }
            if (ok)
            {
                _c.SelectSeat(me);
                Settle(); yield return new WaitForSecondsRealtime(1.0f); Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(0.4f);
                for (float w = 0f; (_c.Ui.CinematicPlaying || Screen.DebugAbductionOpen || Screen.TrophyOpen) && w < 15f; w += 0.2f) { _c.Ui.SkipCinematic(); yield return new WaitForSecondsRealtime(0.2f); } // le trophée de la Révélation (6 s) passe aussi par-dessus tout
                // depuis le tribunal à chaque fin d'étage (14 déc.), Melchisédech a pu changer d'hôte avant le Christ : sa cinématique est passée,
                // et si le nouvel hôte est mon siège, « le sort est tombé sur toi » couvrait la chambre (clics perdus au 1er passage) : « j'accepte »
                foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(0.5f);
                Check(Screen.DebugChristOn && Screen.DebugSceneId == "christ" && Screen.DebugSceneObjets == 2, "le Christ cosmique reçoit dans sa chambre, en plein écran, deux réponses à cliquer (" + Screen.DebugSceneObjets + ")");
                SendMouse(new Vector2(1400f, 1060f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                // la bande « … SE RÉVÈLE » peut passer à ce moment : on attend qu'elle soit partie, sinon elle couvre LA RÈGLE sur la capture
                for (float w = 0f; Screen.DebugOmenOpen && w < 12f; w += 0.2f) yield return new WaitForSecondsRealtime(0.2f);
                yield return Shot("../grande-carte/unity_christ_chambre.png");
                yield return new WaitForSecondsRealtime(1.3f);
                yield return Shot("../grande-carte/unity_christ_chambre_b.png");   // les singes ont tourné, les notes sont montées
                // je regarde par la lucarne (réponse 1) : la longue-vue, à gauche
                int hp0 = _c.Authority.Game.Run.Party[me].Hp;
                yield return Click(Screen.DebugTargetStage("event:1"));
                yield return new WaitForSecondsRealtime(0.6f);
                Check(View(me).flow.phase == Info || (View(me).flow.grid.votes.Count > me && View(me).flow.grid.votes[me] == 1), "clic sur la longue-vue : mon choix est la lucarne");
                int other = _c.Authority.Players.First(p => p != me);
                Check(View(other).flow.phase != PlacePh || View(other).flow.grid.votes[me] == -3, "un autre voit que j'ai choisi, pas quoi");
                yield return Shot("../grande-carte/unity_christ_mon_choix.png");
                if (_c.AdvanceUntil(me, v => v.hasFlow && v.flow.phase == Info, 400))
                {
                    _c.SelectSeat(me);
                    Settle(); yield return new WaitForSecondsRealtime(0.8f);
                    for (float w = 0f; _c.Ui.CinematicPlaying && w < 15f; w += 0.2f) { _c.Ui.SkipCinematic(); yield return new WaitForSecondsRealtime(0.2f); }
                    foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                    Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(0.3f);
                    Check(Screen.DebugChristInfo, "le compte rendu se lit dans la chambre");
                    Check(Screen.DebugChristPrivate.StartsWith("La Porte est à "), "par la lucarne, je lis la vraie distance, moi seul (« " + Screen.DebugChristPrivate + " »)");
                    Check(View(me).flow.grid.announces.Any(a => a.by == -3), "ma distance « sûre, toi seul » s'inscrit sur ma carte");
                    bool otherLooked = View(other).flow.grid.privateLine.Length > 0;
                    Check(otherLooked || !View(other).flow.grid.announces.Any(a => a.by == -3), "un autre ne voit pas ma distance (sauf s'il a regardé aussi)");
                    Check(_c.Authority.Game.Run.Party[me].Hp == hp0, "qui regarde par la lucarne ne regagne pas de PV");
                    yield return Shot("../grande-carte/unity_christ_compte_rendu.png");
                    Debug.Log("[CLIC] Christ : « " + string.Join(" / ", View(me).flow.grid.lines) + " » ; PV " + string.Join(", ", _c.Authority.Game.Run.Party.Select(p => p.Hp)));
                    yield return Click(Screen.DebugTargetStage("grid:ack"));
                    yield return new WaitForSecondsRealtime(0.4f);
                    Check(View(me).flow.phase != Info || View(me).flow.grid.acked, "CONTINUER referme la chambre");
                }
                else Check(false, "lot X : le compte rendu du Christ cosmique");
            }
            else Check(false, "lot X : la table arrive sur le Christ cosmique");
            // un événement ordinaire dans le livre du Lecteur (menus, lot 3) : carte à gauche, texte et réponses à droite
            {
                bool evOk = false;
                for (int seed = 31; seed < 61 && !evOk; seed++)
                {
                    _c.NewGame(seed);
                    foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                    evOk = _c.AdvanceUntil(me, v => v.hasFlow && v.flow.phase == (int)Deck.Rules.Flow.FlowPhase.Event && v.flow.evt.stage == 0 && v.flow.evt.mode != 2 && v.flow.evt.mode != 5, 4000) && !View(me).flow.possessed;
                }
                if (evOk)
                {
                    foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                    _c.SelectSeat(me); Settle(); yield return new WaitForSecondsRealtime(1.2f);
                    Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(0.8f);
                    for (float w = 0f; Screen.DebugAbductionOpen && w < 10f; w += 0.2f) yield return new WaitForSecondsRealtime(0.2f);
                    yield return Shot("../grande-carte/unity_evenement_livre.png");
                    yield return GuideOverlay("evenement", "evenement");
                    int poss = _c.Authority.Players.FirstOrDefault(p => View(p).flow.possessed);
                    _c.SelectSeat(poss); Settle(); yield return new WaitForSecondsRealtime(1.0f); foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p); Settle(); yield return new WaitForSecondsRealtime(0.5f);
                    Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(0.5f);
                    Check(poss != me && View(poss).flow.possessed, "le livre vu du possédé (siège " + poss + ", moi " + me + ")");
                    yield return Shot("../grande-carte/unity_evenement_livre_possede.png");
                    _c.SelectSeat(me);
                }
                Check(evOk, "un événement ordinaire s'ouvre dans le livre (capture)");
            }
            // un événement où la table nomme l'un des siens (modes 2 et 5, page_vote) : vu d'un joueur ordinaire, puis du possédé
            {
                bool dOk = false;
                for (int seed = 31; seed < 91 && !dOk; seed++)
                {
                    _c.NewGame(seed);
                    foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                    dOk = _c.AdvanceUntil(me, v => v.hasFlow && v.flow.phase == (int)Deck.Rules.Flow.FlowPhase.Event && v.flow.evt.stage == 0 && (v.flow.evt.mode == 2 || v.flow.evt.mode == 5), 4000) && !View(me).flow.possessed;
                }
                if (dOk)
                {
                    foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                    _c.SelectSeat(me); Settle(); yield return new WaitForSecondsRealtime(1.0f);
                    Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                    for (float w = 0f; Screen.DebugAbductionOpen && w < 10f; w += 0.2f) yield return new WaitForSecondsRealtime(0.2f);
                    yield return new WaitForSecondsRealtime(2.4f); // les cartes entrent en marchant
                    yield return Shot("../grande-carte/unity_evenement_nommer.png");
                    yield return GuideOverlay("evenement", "evenement_nommer");
                    { int toys0 = Screen.DebugToyClicks; yield return Click(new Vector2(86f, 898f)); yield return new WaitForSecondsRealtime(0.5f);
                      if (Screen.DebugSceneOn) Debug.Log("[CLIC] page où l'on nomme : dans son lieu, pas de sablier (« " + Screen.DebugSceneId + " »)");
                      else Check(Screen.DebugToyClicks > toys0, "page où l'on nomme : le sablier répond au clic (« " + Screen.DebugToyLast + " »)");
                      yield return Shot("../grande-carte/unity_evenement_nommer_sablier.png"); yield return Move(new Vector2(1500f, 600f)); }
                    int poss = _c.Authority.Players.FirstOrDefault(p => View(p).flow.possessed);
                    _c.SelectSeat(poss); Settle(); yield return new WaitForSecondsRealtime(1.0f);
                    foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p); Settle();
                    Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(2.4f);
                    Check(poss != me && View(poss).flow.possessed, "la page où l'on nomme, vue du possédé (siège " + poss + ", mode " + View(poss).flow.evt.mode + ")");
                    yield return Shot("../grande-carte/unity_evenement_nommer_possede.png");
                    _c.SelectSeat(me);
                }
                Check(dOk, "un événement où la table nomme l'un des siens (capture)");
            }
            // la Carte au trésor (règles du 9 décembre au soir) : une case marquée, vue de tous, puis le Trésor pris
            {
                bool seen = false, took = false, shotCase = false;
                for (int seed = 31; seed < 91 && !took; seed++)
                {
                    _c.NewGame(seed);
                    foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                    if (!_c.AdvanceUntil(me, v => v.hasFlow && v.flow.grid != null && v.flow.phase != (int)Deck.Rules.Flow.FlowPhase.Combat && v.flow.grid.cases.Any(c => c.kind == 17), 6000)) continue;
                    seen = true;
                    int chiefT = View(me).flow.grid.chief;
                    int other = _c.Authority.Players.First(p => p != chiefT);
                    if (!shotCase)
                    {
                        _c.SelectSeat(other);
                        Settle(); yield return new WaitForSecondsRealtime(1.2f); Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(0.4f);
                        Check(true, "une Carte au trésor marque une case TRÉSOR, vue d'un joueur qui n'est pas le Chef (siège " + other + ")");
                        yield return Shot("../grande-carte/unity_tresor_case.png");
                        shotCase = true;
                    }
                    int taken0 = _c.Authority.Game.TreasuresTaken;
                    _c.AdvanceUntil(other, v => _c.Authority.Game.TreasuresTaken > taken0 || v.over || (v.hasFlow && v.flow.grid != null && !v.flow.grid.cases.Any(c => c.kind == 17)), 6000);
                    took = _c.Authority.Game.TreasuresTaken > taken0;
                    Debug.Log("[CLIC] Carte au trésor, partie " + seed + " : pris " + took + ", gâtés " + _c.Authority.Game.TreasuresSpoiled + ", fin " + _c.Over);
                    if (took)
                    {
                        _c.SelectSeat(other); Settle(); yield return new WaitForSecondsRealtime(1.0f); Settle();
                        yield return Shot("../grande-carte/unity_tresor_pris.png");
                    }
                }
                if (!seen) Check(false, "lot X : une Carte au trésor marque une case (60 parties essayées)");
                else Check(took, "la table entre sur la case et prend le Trésor");
            }
            Deck.Authority.ArcanaAuthority.GrandMapMode = false; _c.fullGame = full; Deck.Rules.Flow.ArcanaGame.BotsSabotage = true;
        }
        /// <summary>
        /// Lot Y, les lieux de la grande carte (Loïc, 10 décembre au soir : « change toutes ces interfaces ») : les votes de lieu (Péage, Sacre,
        /// Longue-vue, Bras droit), les comptes rendus (Autel du Prêtre, Pain rompu, Gardien, Cloche, Porte, Repousse…) et les avis (ange majeur,
        /// Trésor, Case faussée, nuée) se lisent chacun dans son lieu plein écran (CombatScreen.MapScenes.cs, Resources/Scenes/scene_lieu_*.json).
        /// D'abord les fichiers de tous les lieux, puis des parties de robots : chaque lieu croisé est vérifié et capturé une fois
        /// (ArtDirection/scenes/unity_lieu_*.png) ; un vrai clic dans le premier vote, un vrai CONTINUER dans le premier compte rendu.
        /// Sur demande seulement (-deck-click-lots Y).
        /// </summary>
        private IEnumerator LotLieuxCarte(int me)
        {
            const int PlacePh = (int)Deck.Rules.Flow.FlowPhase.Place, InfoPh = (int)Deck.Rules.Flow.FlowPhase.MapInfo;
            string[] votes = { "peage", "sacre", "longue_vue", "bras" };
            // les fichiers : chaque lieu a son décor, ses images et ses bruits
            foreach (string id in CombatScreen.MapScenes.Values.Distinct())
            {
                var spec = CombatScreen.SceneOf(id);
                if (spec == null) { Check(false, "lieu « " + id + " » : Resources/Scenes/scene_" + id + ".json se charge"); continue; }
                var miss = new List<string>();
                if (Resources.Load<Texture2D>("Decors/" + spec.decor) == null) miss.Add("Decors/" + spec.decor);
                foreach (var o in spec.objets) { if (Resources.Load<Sprite>("Ui/" + o.sprite) == null) miss.Add(o.sprite); if (!string.IsNullOrEmpty(o.son) && Resources.Load<AudioClip>("Audio/Sons/" + o.son) == null) miss.Add(o.son + ".wav"); }
                foreach (var c in spec.calques)
                {
                    foreach (string fr in c.frames) if (!string.IsNullOrEmpty(fr) && Resources.Load<Sprite>("Ui/" + fr) == null) miss.Add(fr);
                    foreach (string so in c.sons) if (!string.IsNullOrEmpty(so) && Resources.Load<AudioClip>("Audio/Sons/" + so) == null) miss.Add(so + ".wav");
                }
                Check(miss.Count == 0, "lieu « " + id + " » : décor, " + spec.objets.Length + " pièces et " + spec.calques.Length + " calques se chargent" + (miss.Count > 0 ? " (manquent : " + string.Join(", ", miss.Distinct()) + ")" : ""));
            }
            bool full = _c.fullGame;
            Deck.Authority.ArcanaAuthority.GrandMapMode = true;
            var seen = new HashSet<string>();       // « vote:peage », « info:La Cloche », « avis:Un ange majeur »
            bool clicked = false, acked = false;
            int lastNotice = -1;
            for (int seed = 61; seed < 71 && seen.Count < 14; seed++)
            {
                _c.NewGame(seed);
                foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                lastNotice = -1;
                for (int guard = 0; guard < 40 && !_c.Over; guard++)
                {
                    bool got = _c.AdvanceUntil(me, v => v.over || !v.hasFlow || v.flow.grid == null ? v.over
                        : (v.flow.phase == PlacePh && votes.Contains(v.flow.grid.placeId) && !seen.Contains("vote:" + v.flow.grid.placeId))
                        || (v.flow.phase == InfoPh && !v.flow.grid.acked && CombatScreen.MapScenes.ContainsKey(v.flow.grid.title) && !seen.Contains("info:" + v.flow.grid.title))
                        || (v.flow.phase != InfoPh && v.flow.notice != null && v.flow.notice.id > lastNotice && CombatScreen.MapScenes.ContainsKey(v.flow.notice.title ?? "") && !seen.Contains("avis:" + v.flow.notice.title)), 6000);
                    if (_c.Over) break;
                    if (!got) continue;
                    var vv = View(me);
                    _c.SelectSeat(me);
                    Settle(); yield return new WaitForSecondsRealtime(1.0f); Settle(); Screen.DebugCloseMemory();
                    for (float w = 0f; (_c.Ui.CinematicPlaying || Screen.DebugAbductionOpen) && w < 15f; w += 0.2f) { _c.Ui.SkipCinematic(); yield return new WaitForSecondsRealtime(0.2f); }
                    { float o0 = Time.realtimeSinceStartup; while (Screen.DebugOmenOpen && Time.realtimeSinceStartup - o0 < 5f) yield return null; }
                    var g = vv.flow.grid;
                    if (vv.flow.phase == PlacePh && votes.Contains(g.placeId) && !seen.Contains("vote:" + g.placeId))
                    {
                        seen.Add("vote:" + g.placeId);
                        Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(0.4f);
                        string id = "lieu_" + g.placeId;
                        var spec = CombatScreen.SceneOf(id);
                        Check(Screen.DebugMapSceneId == id && Screen.DebugSceneOn, "« " + g.title + " » : le vote se fait dans son lieu, plein écran (« " + Screen.DebugMapSceneId + " »)");
                        var onScreen = spec == null ? new List<int>() : spec.objets.Select(o => o.option).Where(k => Screen.DebugTargetStage("event:" + k).x > 0f).ToList();
                        Check(onScreen.Count == Screen.DebugGridOptions && onScreen.Count >= 2, "« " + g.title + " » : ses " + g.options.Count + " réponses sont des choses à cliquer (" + onScreen.Count + " à l'écran : " + string.Join(" · ", g.options) + ")");
                        yield return Move(new Vector2(1400f, 1060f));
                        yield return Shot("../scenes/unity_" + id + ".png");
                        if (!clicked && onScreen.Count > 0 && g.votes.Count > me && g.votes[me] == -2)
                        {
                            clicked = true;
                            int slot = onScreen[0];
                            yield return Click(Screen.DebugTargetStage("event:" + slot));
                            yield return new WaitForSecondsRealtime(0.6f);
                            var g2 = View(me).flow.grid;
                            Check(View(me).flow.phase != PlacePh || (g2.votes.Count > me && g2.votes[me] >= 0), "un clic sur une chose du lieu vote (mon vote : " + (g2.votes.Count > me ? g2.votes[me] : -9) + ")");
                            if (View(me).flow.phase == PlacePh) { yield return Move(new Vector2(1400f, 1060f)); yield return Shot("../scenes/unity_" + id + "_choisi.png"); }
                        }
                        continue;
                    }
                    if (vv.flow.phase == InfoPh && CombatScreen.MapScenes.ContainsKey(g.title) && !seen.Contains("info:" + g.title))
                    {
                        seen.Add("info:" + g.title);
                        Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(0.4f);
                        string id = CombatScreen.MapScenes[g.title];
                        Check(Screen.DebugMapSceneId == id, "« " + g.title + " » : le compte rendu se lit dans son lieu (« " + Screen.DebugMapSceneId + " »)");
                        Vector2 ack = Screen.DebugTargetStage("grid:ack");
                        Check(ack.x > 0f && ack.y > 0f, "« " + g.title + " » : CONTINUER est à l'écran (" + ack + ")");
                        yield return Move(new Vector2(1400f, 1060f));
                        yield return Shot("../scenes/unity_" + id + "_compte_rendu" + (id == "lieu_porte" && g.title != "La Porte" ? "_etage" : "") + ".png");
                        Debug.Log("[CLIC] lot Y : « " + g.title + " » : " + string.Join(" / ", g.lines));
                        if (!acked && ack.x > 0f)
                        {
                            acked = true;
                            yield return Click(ack);
                            yield return new WaitForSecondsRealtime(0.5f);
                            Check(View(me).flow.phase != InfoPh || View(me).flow.grid.acked, "CONTINUER referme le compte rendu");
                        }
                        continue;
                    }
                    if (vv.flow.notice != null && CombatScreen.MapScenes.ContainsKey(vv.flow.notice.title ?? ""))
                    {
                        lastNotice = vv.flow.notice.id;
                        string t = vv.flow.notice.title;
                        if (seen.Contains("avis:" + t)) continue;
                        yield return new WaitForSecondsRealtime(0.4f);
                        // un avis déjà lu par l'écran (un compte rendu du même nom) ne revient pas : on ne compte que ceux qui s'ouvrent
                        if (Screen.DebugNoticeSceneId == "") { Debug.Log("[CLIC] lot Y : avis « " + t + " » pas ouvert à l'écran (déjà lu)"); continue; }
                        seen.Add("avis:" + t);
                        Check(Screen.DebugNoticeSceneId == CombatScreen.MapScenes[t], "avis « " + t + " » : il se lit dans son lieu (« " + Screen.DebugNoticeSceneId + " »)");
                        yield return Move(new Vector2(1400f, 1060f));
                        yield return Shot("../scenes/unity_" + CombatScreen.MapScenes[t] + "_avis.png");
                        Screen.DebugDismissNotice();
                    }
                }
            }
            Debug.Log("[CLIC] lot Y : lieux vus : " + string.Join(", ", seen.OrderBy(x => x)));
            Check(seen.Any(x => x.StartsWith("vote:")), "lot Y : la partie croise au moins un vote de lieu");
            Check(seen.Any(x => x.StartsWith("info:")), "lot Y : la partie croise au moins un compte rendu");
            Check(clicked, "lot Y : un vrai clic dans un lieu");
            Deck.Authority.ArcanaAuthority.GrandMapMode = false; _c.fullGame = full;
        }

        /// <summary>
        /// Lot PRI, la prison de Guantanamen (Loïc, 24 décembre ; règle : Rules/Flow/ArcanaGame.Prison.cs), en trois parties : le vote dans son lieu
        /// (un vrai clic sur un boulet), l'entrée en prison en vignettes, les cartes améliorées, la clé et « en prison » sur la carte, l'endroit de
        /// la clé ; un combat vu du prisonnier, puis d'un allié ; le refus. Captures : ArtDirection/prison/.
        /// Sur demande seulement (-deck-click-lots PRI).
        /// </summary>
        private IEnumerator LotPrison(int me)
        {
            const string dir = "../prison/", Name = Deck.Rules.Flow.ArcanaGame.PrisonName;
            const int PlacePh = (int)Deck.Rules.Flow.FlowPhase.Place, InfoPh = (int)Deck.Rules.Flow.FlowPhase.MapInfo, MovePh = (int)Deck.Rules.Flow.FlowPhase.GrandMap;
            var away = new Vector2(1400f, 1060f);   // la souris loin des réponses : aucun survol sur les captures
            var air = new Vector2(1040f, 800f);     // en combat, « away » est sur la main (une carte se levait) : la page vide entre mon héros et les anges
            bool grand0 = ArcanaAuthority.GrandMapMode, bots0 = _c.botsForOtherSeats, timer0 = ArcanaAuthority.BallTimer, sab0 = Deck.Rules.Flow.ArcanaGame.BotsSabotage;
            int odds0 = Deck.Rules.Flow.ArcanaGame.PrisonOdds, dist0 = Deck.Rules.Flow.ArcanaGame.BotsCleDist;
            System.Action restore = () =>
            {
                ArcanaAuthority.GrandMapMode = grand0; _c.botsForOtherSeats = bots0; ArcanaAuthority.BallTimer = timer0; Deck.Rules.Flow.ArcanaGame.BotsSabotage = sab0;
                Deck.Rules.Flow.ArcanaGame.PrisonOdds = odds0; Deck.Rules.Flow.ArcanaGame.BotsCleDist = dist0; CombatScreen.UpgradesForce = false; _c.SelectSeat(me);
            };
            // le premier mystère est la prison, et les robots laissent la clé où elle est
            ArcanaAuthority.GrandMapMode = true; ArcanaAuthority.BallTimer = false; Deck.Rules.Flow.ArcanaGame.BotsSabotage = false;
            Deck.Rules.Flow.ArcanaGame.PrisonOdds = 1; Deck.Rules.Flow.ArcanaGame.BotsCleDist = -1; _c.botsForOtherSeats = false;

            var missing = new[] { "case_cle", "prison_cage", "prison_barre", "prison_cadenas", "prison_pancarte", "prison_grille" }.Where(n => Resources.Load<Sprite>("Ui/" + n) == null)
                .Concat(Deck.Rules.Arcana.ArcanaContent.PrisonDeck.Distinct().Where(n => Resources.Load<Texture2D>("CardArt/" + n) == null))
                .Concat(new[] { "rat", "crapaud", "hibou", "serpent", "poisson", "chien" }.Select(n => "flip_" + n + "_prison").Where(n => Resources.Load<Texture2D>("CardFlips/" + n) == null)).ToList();
            Check(missing.Count == 0, "lot PRI : la case de la clé, la cage, les six prisonniers et les trois cartes de la cellule se chargent" + (missing.Count > 0 ? " (manquent : " + string.Join(", ", missing) + ")" : ""));

            System.Func<int, bool> reach = first =>
            {
                for (int seed = first; seed < first + 30; seed++)
                {
                    _c.NewGame(seed);
                    foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                    if (_c.AdvanceUntil(me, v => v.over || (v.hasFlow && v.flow.phase == PlacePh && v.flow.grid.placeId == Deck.Rules.Flow.ArcanaGame.PrisonPlace), 6000) && !View(me).over) return true;
                }
                return false;
            };
            System.Action<int, bool> vote = (answer, all) =>
            {
                foreach (int p in _c.Authority.Players)
                    if (all || p != me) _c.SubmitAs(PlayerIntent.Flow(p, Deck.Rules.Flow.IntentKind.PlaceVote, answer));
            };

            // 1. le vote, l'entrée en prison, la carte, la clé
            bool at = reach(31);
            Check(at, "lot PRI : un mystère ouvre « " + Name + " »");
            if (!at) { restore(); yield break; }
            var game = _c.Authority.Game;
            int cell = _c.Authority.Players.First(p => p != me && p != game.Run.Possessed);
            _c.SelectSeat(me); yield return BeauCalm(1.2f);
            var slots = Enumerable.Range(0, 10).Where(k => Screen.DebugTargetStage("event:" + k).x > 0f).ToList();
            Check(Screen.DebugMapSceneId == "lieu_prison" && slots.Count == _c.Authority.Players.Count + 1, "lot PRI : le vote se fait dans son lieu, un boulet par joueur et la clé pour refuser (« " + Screen.DebugMapSceneId + " », " + slots.Count + " choses à cliquer)");
            yield return Move(away); yield return Shot(dir + "unity_prison_vote.png");
            yield return Click(Screen.DebugTargetStage("event:" + cell)); yield return new WaitForSecondsRealtime(0.6f);
            Check(View(me).flow.grid.votes[me] == cell, "lot PRI : un clic sur un boulet vote (" + View(me).flow.grid.votes[me] + ")");
            yield return Move(away); yield return Shot(dir + "unity_prison_choisi.png");
            vote(cell, false);
            _c.SelectSeat(me); yield return new WaitForSecondsRealtime(1.6f);
            Check(game.Prisoner == cell && Screen.DebugTiles == 8 && Screen.DebugTileText >= 16f, "lot PRI : l'entrée en prison en 8 vignettes (" + Screen.DebugTiles + ", écriture " + Screen.DebugTileText.ToString("0") + ")");
            yield return Move(away); yield return Shot(dir + "unity_prison_entree.png");
            CombatScreen.UpgradesForce = true;
            for (float w = 0f; Screen.DebugUpgradeTitle == "" && w < 5f; w += 0.2f) { if (Screen.DebugNoticeOpen) Screen.DebugReadNotice(); yield return new WaitForSecondsRealtime(0.2f); }
            yield return new WaitForSecondsRealtime(3.6f);   // les six cartes se retournent l'une après l'autre
            Check(Screen.DebugUpgradeTitle == Name && Screen.DebugChanges == 6, "lot PRI : puis les 6 cartes améliorées (« " + Screen.DebugUpgradeTitle + " », " + Screen.DebugChanges + ")");
            yield return Shot(dir + "unity_prison_ameliorations.png");
            CombatScreen.UpgradesForce = false;
            bool walk = _c.AdvanceUntil(me, v => v.over || (v.hasFlow && v.flow.phase == MovePh), 1500) && !View(me).over && game.Prisoner == cell;
            _c.SelectSeat(me); yield return BeauCalm(1.2f);
            var g = View(me).flow;
            Check(walk && g.grid.cases.Count(c => c.kind == (int)Deck.Rules.Flow.CaseKind.Cle) == 1 && g.seats.Count(s => s.prison) == 1, "lot PRI : la clé est sur la carte de tous et le prisonnier porte « en prison »");
            yield return Move(away); yield return Shot(dir + "unity_prison_carte.png");
            // la table est posée à côté de la clé, puis tout le monde vote d'y entrer
            var cle = game.Grid.Cle;
            int into = cle == null ? -1 : Enumerable.Range(0, 4).FirstOrDefault(d => { var n = game.Grid.At(cle.X - Deck.Rules.Flow.GrandMap.Dx[d], cle.Y - Deck.Rules.Flow.GrandMap.Dy[d]); return n != null && n != game.Grid.Door; });
            if (walk && cle != null)
            {
                var from = game.Grid.At(cle.X - Deck.Rules.Flow.GrandMap.Dx[into], cle.Y - Deck.Rules.Flow.GrandMap.Dy[into]);
                from.Done = true; from.Seen = true; game.Grid.Pos = from;
                foreach (int p in _c.Authority.Players) _c.SubmitAs(PlayerIntent.Flow(p, Deck.Rules.Flow.IntentKind.MapMove, into));
                _c.SelectSeat(me); yield return BeauCalm(2.2f);
                Check(game.Prisoner < 0 && View(me).flow.phase == InfoPh && Screen.DebugMapSceneId == "lieu_cle", "lot PRI : la clé libère le prisonnier, dans son lieu (« " + Screen.DebugMapSceneId + " », prisonnier " + game.Prisoner + ")");
                yield return Move(away); yield return Shot(dir + "unity_prison_cle.png");
            }

            // 2. un combat, vu de la cellule puis d'un allié
            bool fight = false;
            for (int first = 131; first < 431 && !fight; first += 100)
            {
                if (!reach(first)) continue;
                game = _c.Authority.Game;
                cell = _c.Authority.Players.First(p => p != me && p != game.Run.Possessed);
                vote(cell, true);
                fight = _c.AdvanceUntil(cell, v => v.over || game.Prisoner < 0 || (v.phase == "Combat" && v.hand.Count > 0 && !v.endedTurn), 6000) && !View(cell).over && game.Prisoner == cell;
            }
            Check(fight, "lot PRI : un combat commence avec un joueur en prison");
            if (fight)
            {
                _c.SelectSeat(cell); yield return BeauCalm(2.6f);
                var mine = View(cell); int unit = mine.flow.combat.myHero;
                Check(mine.hand.All(c => Deck.Rules.Arcana.ArcanaContent.PrisonDeck.Contains(c.cardId)) && mine.hand.Any(c => c.playable) && Screen.DebugCellHero == unit,
                    "lot PRI : le prisonnier a les cartes de la prison en main, dans sa cage (" + string.Join(", ", mine.hand.Select(c => c.cardId)) + ")");
                string sheet = "flip_" + mine.flow.combat.heroes.First(h => h.id == unit).classId.ToLowerInvariant() + "_prison";
                Check(Screen.DebugPrisonSheet == sheet && Screen.DebugCageBars >= 4 && Screen.DebugCageSign == "EN PRISON",
                    "lot PRI : sa carte est en pyjama rayé, derrière des barreaux, sous la pancarte (« " + Screen.DebugPrisonSheet + " », " + Screen.DebugCageBars + " barreaux, « " + Screen.DebugCageSign + " »)");
                Check(Screen.DebugCellNote.StartsWith("Rien ne t'atteint"), "lot PRI : au premier tour, la règle est écrite sous sa pastille (« " + Screen.DebugCellNote.Replace("\n", " ") + " »)");
                yield return Move(air); yield return Shot(dir + "unity_prison_combat_cellule.png");
                _c.SelectSeat(me); yield return BeauCalm(1.6f);
                Check(Screen.DebugCellHero == unit && Screen.DebugPrisonSheet == sheet && Screen.DebugCellBadges == 1 && View(me).hand.All(c => !c.validTargets.Contains(unit)),
                    "lot PRI : un allié voit la cage, les barreaux sur l'écusson, et aucune de ses cartes ne peut viser le prisonnier (« " + Screen.DebugPrisonSheet + " », " + Screen.DebugCellBadges + " écusson)");
                Check(Screen.DebugCellNote == "", "lot PRI : ce mot n'est écrit que chez le prisonnier");
                yield return Move(air); yield return Shot(dir + "unity_prison_combat_allie.png");
                // la cage tombe (au début d'un vrai combat ; ici, à la demande), puis le prisonnier lance une assiette : les barreaux tremblent chez son allié
                Screen.DebugDropCage(); yield return new WaitForSecondsRealtime(0.2f);
                yield return Shot(dir + "unity_prison_cage_tombe.png", false);
                yield return new WaitForSecondsRealtime(1.2f);
                int rattles = Screen.DebugCageRattles;
                bool thrown = DuelAttack(cell, out string plate);
                for (float w = 0f; Screen.DebugCageRattles == rattles && w < 4f; w += 0.05f) yield return new WaitForSecondsRealtime(0.05f);
                Check(thrown && Screen.DebugCageRattles > rattles, "lot PRI : le prisonnier joue « " + plate + " », ses barreaux tremblent chez son allié (" + (Screen.DebugCageRattles - rattles) + ")");
                yield return new WaitForSecondsRealtime(Deck.Vfx.CardFlipbook.HitTime); yield return Shot(dir + "unity_prison_barreaux_tremblent.png", false);
                _c.SelectSeat(cell); yield return BeauCalm(1f);
                Check(View(cell).endedTurn || View(cell).discardCount == 0 || Screen.DebugCellNote == "", "lot PRI : une carte jouée, le mot laisse sa place au compteur de dégâts");
            }

            // 3. la table refuse
            if (reach(531))
            {
                vote(_c.Authority.Players.Count, true);
                _c.SelectSeat(me); yield return BeauCalm(1.6f);
                Check(_c.Authority.Game.Prisoner < 0 && View(me).flow.phase == InfoPh && Screen.DebugMapSceneId == "lieu_prison", "lot PRI : la table refuse, la cellule reste vide (« " + Screen.DebugMapSceneId + " »)");
                yield return Move(away); yield return Shot(dir + "unity_prison_refus.png");
            }
            else Check(false, "lot PRI : une troisième prison, pour le refus");
            restore();
        }

        private IEnumerator LotGrandeCarte(int me)
        {
            const int Elec = (int)Deck.Rules.Flow.FlowPhase.Election, Move = (int)Deck.Rules.Flow.FlowPhase.GrandMap, Lant = (int)Deck.Rules.Flow.FlowPhase.Lantern,
                      Place = (int)Deck.Rules.Flow.FlowPhase.Place, Info = (int)Deck.Rules.Flow.FlowPhase.MapInfo;
            bool full = _c.fullGame;
            Deck.Authority.ArcanaAuthority.GrandMapMode = true;
            Deck.Rules.Flow.ArcanaGame.BotsSabotage = false;   // les sabotages se font au clic plus bas
            bool ballTimer0 = Deck.Authority.ArcanaAuthority.BallTimer; Deck.Authority.ArcanaAuthority.BallTimer = false; // le décompte de la boule ne joue que là où on l'essaie
            _c.NewGame(31);
            foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
            _c.SelectSeat(me);
            // 0 a. le tout premier avis (22 décembre) : les pistes de la Taupe peuvent être fausses
            {
                bool moleNote = _c.AdvanceUntil(me, v => v.hasFlow && ((v.flow.phase == Info && v.flow.grid.title == Deck.Rules.Flow.ArcanaGame.MoleTitle) || v.flow.phase == Elec), 400);
                Settle(); yield return new WaitForSecondsRealtime(1.0f);
                for (float w = 0f; Screen.DebugGridStepOpen && w < 6f; w += 0.2f) yield return new WaitForSecondsRealtime(0.2f);
                Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
                bool seen = moleNote && View(me).flow.phase == Info;
                Check(seen && Screen.DebugMoleInfoRows == 3 && Screen.DebugMoleInfoSize >= 16f,
                    "au tout début, l'avis « Les pistes de la Taupe » en trois lignes lisibles (" + Screen.DebugMoleInfoRows + " lignes, texte " + Screen.DebugMoleInfoSize.ToString("0") + " px)");
                if (seen) yield return Shot("../grande-carte/unity_pistes_de_la_taupe_avis.png");
            }
            // 0. l'avis « Le Chef de l'étage » (Chef par étage, 13 décembre au soir), lu par toute la table avant la toute première élection
            {
                bool chiefNote = _c.AdvanceUntil(me, v => v.hasFlow && ((v.flow.phase == Info && v.flow.grid.title == "Le Chef de l'étage") || v.flow.phase == Elec), 400);
                Settle(); yield return new WaitForSecondsRealtime(1.0f);
                for (float w = 0f; Screen.DebugGridStepOpen && w < 6f; w += 0.2f) yield return new WaitForSecondsRealtime(0.2f); // la pancarte de l'étage passe d'abord
                Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
                var gc = View(me).flow;
                bool seen = chiefNote && gc.phase == Info;
                Check(seen && gc.grid.lines.Count == 4 && Screen.DebugChiefInfoRows == 4 && Screen.DebugChiefInfoSize >= 15f,
                    "avant la première élection, l'avis « Le Chef de l'étage » en quatre lignes lisibles (" + Screen.DebugChiefInfoRows + " lignes, texte " + Screen.DebugChiefInfoSize.ToString("0") + " px)");
                if (seen) yield return Shot("../grande-carte/unity_chef_de_l_etage_avis.png");
            }
            // 1. l'élection (le Bagage est pris par les robots)
            bool ok = _c.AdvanceUntil(me, v => v.hasFlow && v.flow.phase == Elec, 400);
            Settle(); yield return new WaitForSecondsRealtime(1.0f);
            Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
            int gn = ok ? View(me).flow.grid.n : 0, floorsN = ok ? View(me).flow.grid.floors : 0;
            Check(ok && gn >= 5 && Screen.DebugGridCases == gn * gn, "lot V : la partie arrive à l'élection du Chef au premier étage (carte de " + gn + " x " + gn + ", " + Screen.DebugGridCases + " cases dessinées, " + Screen.DebugGridSeen + " vues, écran « " + Screen.DebugGridTitle + " »)");
            if (!ok) { Deck.Authority.ArcanaAuthority.GrandMapMode = false; Deck.Rules.Flow.ArcanaGame.BotsSabotage = true; Deck.Authority.ArcanaAuthority.BallTimer = ballTimer0; _c.fullGame = full; yield break; }
            // les étages (demande de Loïc du 9 décembre) : la pancarte de l'étage passe devant, l'échelle des étages est sous le plateau
            Check(floorsN == 3 && Screen.DebugGridFloorScenes >= 1 && Screen.DebugGridFloorLine.Length > 0, "la pancarte du premier étage s'est montrée (« " + Screen.DebugGridFloorLine + " », " + floorsN + " étages)");
            if (Screen.DebugGridStepOpen) yield return Shot("../grande-carte/unity_etage_pancarte.png", false);
            Check(Screen.DebugGridFloorBoxes == floorsN && Screen.DebugGridFloorNow == 1, "l'échelle des étages est sous le plateau (" + Screen.DebugGridFloorBoxes + " cases, étage cerclé : " + Screen.DebugGridFloorNow + ")");
            Check(Mathf.Abs(Screen.DebugGridCell * gn - CombatScreen.DebugGridSide) < 1f, "les cases grandissent pour remplir le plateau (case de " + Screen.DebugGridCell.ToString("0") + " px pour une carte de " + gn + ")");
            {
                // la table ne voit que les cases traversées et les Carole Hotels ; seul le Chef voit les cases autour (décision de Loïc du 9 décembre)
                var far = new Deck.Rules.Flow.GrandMapRules();
                int gentil = _c.Authority.Players.FirstOrDefault(p => !View(p).flow.possessed);
                var gg = View(gentil).flow.grid;
                // les Conclaves (case 18, Chef par étage, 13 déc. au soir) se voient aussi de toute la table
                int seenOther = gg.cases.Count(c => c.kind != 0 && c.kind != 7 && c.kind != 18 && !c.done && !(c.x == gg.x && c.y == gg.y));
                int hotelsFar = gg.cases.Count(c => c.kind == 7 && Mathf.Abs(c.x - gg.x) + Mathf.Abs(c.y - gg.y) > 1);
                Check(seenOther == 0 && !gg.seesAround, "avant l'élection, un joueur qui n'est pas le possédé ne voit que sa case, les Carole Hotels et les Conclaves (" + seenOther + " autres cases vues)");
                if (far.SeeHotels) Check(hotelsFar >= 1, "les Carole Hotels se voient de loin par toute la table (" + hotelsFar + " au départ)");
                if (!View(me).flow.possessed) Check(!Screen.DebugGridDarkNote, "pas de mot « cases sombres » pour un joueur qui n'est ni le possédé ni le Chef");
                if (gentil != me)
                {
                    // la même carte, vue d'un joueur qui n'est pas le possédé : sa case et les Carole Hotels, rien d'autre
                    _c.SelectSeat(gentil); Settle(); yield return new WaitForSecondsRealtime(0.8f);
                    Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
                    Check(!Screen.DebugGridDarkNote, "pas de mot « cases sombres » pour un joueur qui n'est pas le possédé");
                    {
                        var lg = View(gentil).flow.grid;
                        int hidden = lg.cases.Count(c => c.kind == 0);
                        Check(Screen.DebugGridMotifs == hidden && hidden > 0, "au départ, chez un joueur loyal, le motif de l'étage est posé sur chaque case face cachée (" + Screen.DebugGridMotifs + " motifs, " + hidden + " cases face cachée sur " + (lg.n * lg.n) + ")");
                        Check(Screen.DebugGridAwake == "+" + lg.awake + " %" && Screen.DebugTopAwake == "ÉVEIL +" + lg.awake + " %", "la jauge de l'Éveil des anges est posée au-dessus de la carte et dans la barre du haut (« " + Screen.DebugGridAwake + " », « " + Screen.DebugTopAwake + " », " + lg.totalSteps + " pas)");
                    }
                    yield return Shot("../grande-carte/unity_election_loyal.png");
                    _c.SelectSeat(me); Settle(); yield return new WaitForSecondsRealtime(0.8f);
                    Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
                }
            }
            yield return Shot("../grande-carte/unity_election.png");
            yield return GuideOverlay("election", "election");
            // les robots attendent pendant mon vote : sinon le Chef robot lit la boule et annonce avant qu'on ait pu la regarder
            bool botsBeforeVote = _c.botsForOtherSeats; _c.botsForOtherSeats = false;
            int cand = _c.Authority.Players.First(p => p != me && p != View(me).flow.grid.outgoing);
            yield return Click(Screen.DebugTargetStage("grid:elect" + cand));
            yield return new WaitForSecondsRealtime(0.5f);
            PlayerView v1 = View(me);
            Check(v1.flow.phase != Elec || v1.flow.seats.Any(s => s.player == me && s.ready), "un clic sur VOTER donne ma voix");
            Check(v1.flow.phase != Elec || Screen.DebugGridElectRing == cand, "élection : mon bulletin se pose sur la carte choisie (" + Screen.DebugGridElectRing + ", voulu " + cand + ")");
            // l'élection refaite le 13 décembre (« rends ça beau ») : les cartes des héros sur le sol ocre, la couronne au-dessus, une ligne qui dit qui on attend
            Check(v1.flow.phase != Elec || (Screen.DebugElectCrown && Screen.DebugElectCards.Count == v1.flow.seats.Count && Screen.DebugElectHint.Length > 0),
                "élection : la couronne flotte au-dessus des " + Screen.DebugElectCards.Count + " cartes des héros (« " + Screen.DebugElectHint + " »)");
            if (v1.flow.phase == Elec) yield return Shot("../grande-carte/unity_election_mon_vote.png");
            // 2. la boule de voyance (demande de Loïc du 9 décembre) : la table voit le Chef penché dessus, sans chiffre ; le Chef la clique,
            //    elle s'éclaire pour lui seul, puis il annonce. Les robots sont coupés le temps de regarder les deux vues.
            ok = _c.AdvanceUntil(me, v => v.flow.phase == Lant || v.flow.phase == Move, 400);
            Settle(); yield return new WaitForSecondsRealtime(0.8f);
            Check(Screen.DebugGridCrowns >= 1, "la couronne tombe sur le nouveau Chef (" + Screen.DebugGridCrowns + ")");
            if (View(me).flow.phase == Lant)
            {
                bool botsWere = _c.botsForOtherSeats;
                _c.botsForOtherSeats = false;
                int chief = View(me).flow.grid.chief;
                int watcher = _c.Authority.Players.First(p => p != chief && !View(p).flow.possessed);
                _c.SelectSeat(watcher);
                Settle(); yield return new WaitForSecondsRealtime(0.9f);
                Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
                Check(Screen.DebugBallShown && !Screen.DebugBallWaits && Screen.DebugBallNumber < 0 && Screen.DebugTargetStage("grid:say1").x < -900f,
                    "la table voit le Chef penché sur la boule, sans chiffre ni bouton d'annonce (titre « " + Screen.DebugGridTitle + " »)");
                yield return Shot("../grande-carte/unity_boule_table.png");
                Check(!Screen.DebugBallHint, "chez les autres, pas de « CLIQUE LA BOULE » (seul le Chef la voit)");
                _c.SelectSeat(chief);
                Settle(); yield return new WaitForSecondsRealtime(0.9f);
                Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
                Check(Screen.DebugBallShown && Screen.DebugBallWaits && View(chief).flow.grid.lantern < 0 && Screen.DebugBallSays == 0,
                    "chez le Chef, la boule attend son clic : pas encore de chiffre (attend " + Screen.DebugBallWaits + ", chiffre " + Screen.DebugBallNumber + ")");
                Check(View(chief).flow.grid.seesAround && Screen.DebugGridDarkNote, "le Chef voit les cases autour de la table (cases sombres : lui seul les voit)");
                Check(Screen.DebugBallHint, "chez le Chef, « À TOI, CHEF : CLIQUE LA BOULE » et la flèche à côté de la boule");
                yield return Shot("../grande-carte/unity_boule_attend.png");
                int reveals = Screen.DebugBallReveals;
                yield return Click(Screen.DebugTargetStage("grid:ball"));
                yield return new WaitForSecondsRealtime(0.22f);
                yield return Shot("../grande-carte/unity_boule_eclair.png", false);   // la boule s'éclaire
                yield return new WaitForSecondsRealtime(1.0f);
                int read = View(chief).flow.grid.lantern, cn = View(chief).flow.grid.n;
                Check(read >= 1 && Screen.DebugBallNumber == read && Screen.DebugBallReveals == reveals + 1, "un clic sur la boule montre la distance au Chef seul (" + read + " pas, éclairs : " + Screen.DebugBallReveals + ")");
                Check(Screen.DebugBallSays == 2 * (cn - 1), "le Chef peut annoncer de 1 à " + (2 * (cn - 1)) + " pas (" + Screen.DebugBallSays + " boutons)");
                Check(View(watcher).flow.grid.lantern < 0 && !View(watcher).flow.grid.ballReady, "le chiffre de la boule n'est pas envoyé aux autres joueurs");
                yield return Shot("../grande-carte/unity_boule_chiffre.png");
                if (read >= 1)
                {
                    int before = View(chief).flow.grid.announces.Count;
                    yield return Click(Screen.DebugTargetStage("grid:say" + Mathf.Clamp(read, 1, 2 * (cn - 1))));
                    yield return new WaitForSecondsRealtime(0.5f);
                    Check(View(chief).flow.grid.announces.Count == before + 1, "le Chef annonce en cliquant un chiffre (la boule montrait " + read + ")");
                }
                _c.botsForOtherSeats = botsWere;
                _c.SelectSeat(me);
            }
            else Check(false, "lot V : pas de boule de voyance après l'élection (phase " + (Deck.Rules.Flow.FlowPhase)View(me).flow.phase + ")");
            _c.botsForOtherSeats = botsBeforeVote;
            // 3. le vote de direction, une annonce cochée, un clic sur une case voisine
            ok = _c.AdvanceUntil(me, v => v.flow.phase == Move, 600);
            // « Le Chef tranche » (13 décembre au soir) : le Chef seul choisit la direction et la table part aussitôt. Un Chef robot partirait
            // avant qu'on ait vu l'écran : les robots attendent jusqu'au clic du Chef, plus bas.
            bool botsRoute = _c.botsForOtherSeats; _c.botsForOtherSeats = false;
            var gR = View(me).flow.grid;
            bool route = ok && gR.chiefDecides && gR.chief >= 0;
            int routeChief = route ? gR.chief : -1;
            Settle(); yield return new WaitForSecondsRealtime(0.8f);
            Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
            if (route && routeChief != me)
            {
                Check(Screen.DebugGridDirs == 0 && gR.dirs.Count >= 2 && Screen.DebugTargetStage("grid:case" + gR.dirs[0]).x < -900f && Screen.DebugRouteLine.Contains("Le Chef choisit"),
                    "le Chef tranche : chez un autre joueur, aucune direction à cliquer, « " + Screen.DebugRouteLine + " » (" + gR.dirs.Count + " directions possibles)");
                string wantBtn = !gR.contestOn ? "" : gR.canContest ? "pret" : gR.contestUsed ? "fait" : "attend";
                Check(Screen.DebugContestButton == wantBtn, "le bouton JE CONTESTE ! chez un autre joueur (« " + Screen.DebugContestButton + " », voulu « " + wantBtn + " »)");
                SendMouse(new Vector2(1880f, 560f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                yield return Shot("../grande-carte/unity_route_table.png");
            }
            else Check(ok && Screen.DebugGridDirs >= 2, "le vote de direction : " + Screen.DebugGridDirs + " directions, " + Screen.DebugGridAnnounces + " annonces écrites");
            Check(Screen.DebugGridRose, "vote de direction : la rose des vents à l'encre est sur la page de droite");
            yield return Shot("../grande-carte/unity_direction.png");
            // Loïc, 19 décembre : « c'est pas clair ici que les joueurs doivent cliquer sur la boussole […] rends ça beau, étonne-moi » :
            // la boussole vivante, sa consigne tant qu'on n'a rien montré, et l'aiguille qui suit la souris jusqu'à un écriteau
            if (ok && !route && gR.dirs.Count > 0)
            {
                bool voted = me < gR.votes.Count && gR.votes[me] >= 0;
                Check(Screen.DebugCompass && (voted || Screen.DebugCompassCall), "vote de direction : la boussole vivante et la consigne « CLIQUE UNE DIRECTION » (compte : « " + Screen.DebugCompassCount + " »)");
                int dHover = gR.dirs[0];
                SendMouse(Screen.DebugTargetStage("grid:dir" + dHover), false, false); yield return Frames(3);
                yield return new WaitForSecondsRealtime(1.4f);
                float off = Mathf.Abs(Mathf.DeltaAngle(Screen.DebugCompassAngle, dHover * 90f));
                Check(!Screen.DebugCompass || off < 30f, "la souris sur l'écriteau " + dHover + " : l'aiguille de la boussole la suit (écart " + off.ToString("0") + "°)");
                yield return Shot("../grande-carte/unity_boussole_survol.png");
                SendMouse(new Vector2(1880f, 560f), false, false); yield return Frames(3);
            }
            // la Nuit est retirée (demande de Loïc) : la carte ne s'assombrit plus, le sous-boss ne vient plus quand on traîne
            Check(!Screen.DebugGridNight, "plus de Nuit : la carte garde son papier clair");
            Vector2 ann = Screen.DebugTargetStage("grid:ann0");
            if (ann.x > -900f)
            {
                yield return Click(ann);
                yield return new WaitForSecondsRealtime(0.4f);
                Check(Screen.DebugGridLit > 0, "cocher une annonce allume les cases à cette distance (" + Screen.DebugGridLit + " cases)");
                yield return Shot("../grande-carte/unity_annonce_cochee.png");
            }
            else Check(false, "pas d'annonce à cocher après la première lecture de la boule");
            Screen.DebugMap(true);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Shot("../grande-carte/unity_carte_par_dessus.png");
            Screen.DebugMap(false);
            yield return new WaitForSecondsRealtime(0.2f);
            // 3 ter. le feutre : je dessine sur la carte, le trait arrive chez tout le monde, les autres dessinent, le clic droit efface
            if (View(me).flow.phase == Move)
            {
                int o1 = _c.Authority.Players.First(p => p != me);
                int vote0 = me < View(me).flow.grid.votes.Count ? View(me).flow.grid.votes[me] : -2;
                Check(Screen.DebugFeltPen && Screen.DebugFeltLayers >= 1, "le crayon « FEUTRE » est posé à côté du plateau (" + Screen.DebugFeltLayers + " plateau prêt à recevoir les traits)");
                var felt = new List<Vector2>();
                int fn = View(me).flow.grid.n;
                float fk = fn / 9f;   // les traits du test étaient pensés pour une carte de 9 : ils suivent la taille de l'étage
                for (int i = 0; i <= 26; i++) { float t = i / 26f; felt.Add(Screen.DebugGridPoint((1.5f + 3.4f * t) * fk, (1.4f + 1.5f * t + 0.45f * Mathf.Sin(t * 6f)) * fk)); }
                yield return Drag(felt);
                yield return new WaitForSecondsRealtime(0.5f);
                var mineFelt = View(o1).flow.grid.strokes.Where(x => x.player == me).ToList();
                Check(mineFelt.Count == 1 && mineFelt[0].pts.Count >= 8, "mon trait de feutre est arrivé chez l'hôte et dans la vue d'un autre joueur (" + mineFelt.Count + " trait, " + (mineFelt.Count > 0 ? mineFelt[0].pts.Count / 2 : 0) + " points, envoyés : " + Screen.DebugFeltSent + ")");
                // un trait commencé ENTRE deux cases (sur la feuille, pas sur une case) part aussi (Loïc, 13 décembre : « on ne peut dessiner
                // sur la carte que si on commence à le faire depuis une case, entre ça bug »)
                var gapFelt = new List<Vector2>();
                for (int i = 0; i <= 20; i++) { float t = i / 20f; gapFelt.Add(Screen.DebugGridPoint(2.0f + 2.0f * t, 2.5f + 1.2f * t + 0.3f * Mathf.Sin(t * 5f))); }
                Debug.Log("[CLIC] feutre : départ entre deux cases à " + gapFelt[0] + " : " + HitsAt(gapFelt[0]));
                yield return Drag(gapFelt);
                yield return new WaitForSecondsRealtime(0.5f);
                int mineGap = View(o1).flow.grid.strokes.Count(x => x.player == me);
                Check(mineGap == 2, "un trait commencé entre deux cases part aussi (" + mineGap + " traits à moi chez un autre joueur, envoyés : " + Screen.DebugFeltSent + ")");
                yield return Shot("../grande-carte/unity_feutre_entre_deux_cases.png");
                int vote1 = me < View(me).flow.grid.votes.Count ? View(me).flow.grid.votes[me] : -2;
                Check(View(me).flow.phase != Move || vote1 == vote0, "dessiner ne vote pas une direction (vote avant " + vote0 + ", après " + vote1 + ")");
                // les autres joueurs dessinent aussi (chacun sa couleur) : une croix, une flèche, un rond
                int k = 0;
                foreach (int p in _c.Authority.Players.Where(x => x != me))
                {
                    var pts = new List<int>();
                    if (k == 0) pts.AddRange(new[] { 620, 520, 700, 600, 780, 680 });
                    else if (k == 1) for (int i = 0; i <= 16; i++) { float a = i / 16f * Mathf.PI * 2f; pts.Add(Mathf.RoundToInt(250f + 70f * Mathf.Cos(a))); pts.Add(Mathf.RoundToInt(650f + 70f * Mathf.Sin(a))); }
                    else pts.AddRange(new[] { 520, 760, 600, 740, 700, 760, 790, 800 });
                    for (int i = 0; i < pts.Count; i++) pts[i] = Mathf.RoundToInt(pts[i] * fk);
                    _c.Authority.Submit(PlayerIntent.MapDraw(p, pts));
                    if (k == 0) _c.Authority.Submit(PlayerIntent.MapDraw(p, new List<int> { 780, 520, 700, 600, 620, 680 }.Select(x => Mathf.RoundToInt(x * fk)).ToList()));
                    k++;
                }
                _c.SelectSeat(me); // les traits arrivent par l'hôte : la vue de mon siège est redemandée, comme quand l'hôte renvoie les vues en ligne
                yield return new WaitForSecondsRealtime(0.6f);
                int others = View(me).flow.grid.strokes.Count(x => x.player != me), mineNow = View(me).flow.grid.strokes.Count(x => x.player == me);
                Check(others >= 3 && Screen.DebugFeltStrokes == others + mineNow && Screen.DebugFeltInk, "les traits des autres joueurs se voient chez moi (" + others + " traits des autres, " + mineNow + " à moi, " + Screen.DebugFeltStrokes + " à l'écran)");
                Screen.SimulatedPointer = new Vector2(1500f, 760f);
                yield return new WaitForSecondsRealtime(0.3f);
                yield return Shot("../grande-carte/unity_feutre.png");
                Screen.DebugMap(true);
                yield return new WaitForSecondsRealtime(0.4f);
                Check(Screen.DebugFeltLayers >= 2, "la carte ouverte avec C montre aussi les traits de feutre (" + Screen.DebugFeltLayers + " plateaux)");
                yield return Shot("../grande-carte/unity_feutre_carte_ouverte.png");
                Screen.DebugMap(false);
                Screen.SimulatedPointer = null;
                yield return new WaitForSecondsRealtime(0.2f);
                // clic droit sur le plateau : mon dernier trait s'efface, ceux des autres restent
                yield return Click(Screen.DebugGridPoint(fn - 0.5f, fn - 0.5f), true);
                yield return new WaitForSecondsRealtime(0.4f);
                int mineLeft = View(o1).flow.grid.strokes.Count(x => x.player == me), othersLeft = View(o1).flow.grid.strokes.Count(x => x.player != me);
                Check(mineLeft == mineNow - 1 && othersLeft == others, "un clic droit sur la carte efface mon dernier trait, pas ceux des autres (à moi : " + mineNow + " → " + mineLeft + ", aux autres : " + othersLeft + ")");
            }
            if (View(me).flow.phase == Move && View(me).flow.grid.dirs.Count > 0)
            {
                int d = View(me).flow.grid.dirs[0];
                // le Chef tranche : c'est lui qui clique (siège affiché : le sien)
                int clicker = route ? routeChief : me;
                int steps0 = View(me).flow.grid.steps;
                // la flèche choisie pleine, les autres pâles : les robots votent avant moi et le pas part dès mon clic, on la montre donc
                // choisie avant de cliquer (CombatScreen.DebugForceMyDir), le temps d'une capture
                CombatScreen.DebugForceMyDir = d; _c.SelectSeat(clicker);
                SendMouse(new Vector2(1500f, 760f), false, false); yield return new WaitForSecondsRealtime(0.4f);
                Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
                if (route) Check(Screen.DebugGridDirs >= 2 && Screen.DebugRouteLine.StartsWith("Clique une branche") && Screen.DebugContestButton == "",
                    "le Chef tranche : chez le Chef, les directions se cliquent, son décompte, pas de bouton JE CONTESTE ! (« " + Screen.DebugRouteLine + " »)");
                yield return Shot("../grande-carte/unity_direction_choisie.png");
                CombatScreen.DebugForceMyDir = -1; _c.SelectSeat(clicker);
                yield return new WaitForSecondsRealtime(0.2f);
                yield return Click(Screen.DebugTargetStage("grid:case" + d));
                yield return new WaitForSecondsRealtime(0.5f);
                PlayerView v2 = View(me);
                if (route) Check(v2.flow.phase != Move || v2.flow.grid.steps > steps0, "le Chef clique une case voisine : la table part tout de suite (pas " + steps0 + " → " + v2.flow.grid.steps + ")");
                else Check(v2.flow.phase != Move || v2.flow.grid.steps > 0 || (me < v2.flow.grid.votes.Count && v2.flow.grid.votes[me] == d), "un clic sur une case voisine montre cette direction");
                _c.SelectSeat(me);
                // si les robots avaient déjà voté, le pas part aussitôt : on photographie l'arrivée, pas la transition
                Settle(); yield return new WaitForSecondsRealtime(0.6f); Settle(); yield return new WaitForSecondsRealtime(0.3f);
                yield return Shot("../grande-carte/unity_direction_votee.png");
            }
            _c.botsForOtherSeats = botsRoute;
            // 3 bis. le pas : la carte passe devant, le cadre « ICI » glisse, les cases découvertes se retournent
            if (_c.AdvanceUntil(me, v => v.hasFlow && v.flow.grid.trail.Count >= 2, 3000))
            {
                Settle(); yield return new WaitForSecondsRealtime(0.4f);
                float s0 = Time.realtimeSinceStartup;
                while (Screen.DebugGridStepOpen && Time.realtimeSinceStartup - s0 < 3f) yield return null;
                int stepsShown = Screen.DebugGridSteps;
                SendMouse(new Vector2(1500f, 760f), false, false); yield return new WaitForSecondsRealtime(0.3f); // la souris hors du plateau : pas de bulle sous la scène
                bool replay = Screen.DebugGridStepReplay();
                yield return new WaitForSecondsRealtime(0.38f);
                yield return Shot("../grande-carte/unity_pas_1.png", false);   // le cadre à mi-chemin
                yield return new WaitForSecondsRealtime(0.55f);
                yield return Shot("../grande-carte/unity_pas_2.png", false);   // arrivé, les cases retournées, la ligne du bas
                Check(replay && Screen.DebugGridSteps == stepsShown + 1 && Screen.DebugGridStepLine.Length > 0, "le pas se montre : « " + Screen.DebugGridStepLine + " », " + Screen.DebugGridStepFlips + " cases retournées");
                {
                    // l'Éveil des anges (Loïc, 20 décembre) : il monte à chaque pas, la jauge et la barre du haut l'écrivent
                    // (lu une fois la scène du pas refermée : pendant qu'elle rejoue, la carte dessous peut encore être celle d'avant le pas)
                    for (float w = 0f; Screen.DebugGridStepOpen && w < 3f; w += 0.1f) yield return new WaitForSecondsRealtime(0.1f);
                    Settle(); yield return new WaitForSecondsRealtime(0.4f);
                    var gw = View(me).flow.grid;
                    // un pas qui mène à un combat ouvre le combat : la carte n'est pas redessinée, seule la barre du haut compte alors
                    bool mapShown = View(me).phase != "Combat" && View(me).flow.phase == Move;
                    Check(gw.totalSteps >= 1 && gw.awake > 0 && (!mapShown || Screen.DebugGridAwake == "+" + gw.awake + " %") && Screen.DebugTopAwake == "ÉVEIL +" + gw.awake + " %",
                        "l'Éveil des anges se voit : « " + Screen.DebugGridAwake + " » sur la carte, « " + Screen.DebugTopAwake + " » en haut, après " + gw.totalSteps + " pas (vie " + gw.angelHp + " %, coups " + gw.angelDamage + " %)");
                }
                // la souris sur une case de la carte dessous, pendant la scène : aucune bulle ne passe sous la feuille
                if (Screen.DebugGridStepOpen || Screen.DebugGridStepReplay())
                {
                    int stepN = View(me).flow.grid.n;
                    SendMouse(Screen.DebugGridPoint(1.5f, stepN - 1.5f), false, false); yield return new WaitForSecondsRealtime(0.45f);
                    bool open = Screen.DebugGridStepOpen;
                    yield return Shot("../beta3/unity_pas_survol_case.png", false);
                    Check(!open || Screen.DebugTipBoxes == 0, "scène du pas : la souris sur une case dessous n'ouvre aucune bulle (" + Screen.DebugTipBoxes + ")");
                    SendMouse(new Vector2(1500f, 760f), false, false);
                }
                s0 = Time.realtimeSinceStartup;
                while (Screen.DebugGridStepOpen && Time.realtimeSinceStartup - s0 < 3f) yield return null;
                Check(!Screen.DebugGridStepOpen, "la scène du pas se referme toute seule");
            }
            else Check(false, "lot V : la table fait un premier pas");
            bool trailChecked = false;
            // 4. un lieu à lire, un lieu à vote (si la partie en croise un dans les pas qui suivent)
            if (_c.AdvanceUntil(me, v => v.hasFlow && v.flow.phase == Info, 6000))
            {
                Settle(); yield return new WaitForSecondsRealtime(0.8f);
                foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p); _c.SelectSeat(me); yield return new WaitForSecondsRealtime(0.4f); // la possession tombe parfois sur ce pas : son écran passait devant le lieu
                Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
                yield return Shot("../grande-carte/unity_lieu_a_lire.png");
                if (!trailChecked) { trailChecked = true; Check(Screen.DebugGridTrail >= 1, "après le premier pas, hors vote de direction, le chemin fait se voit en agrafes (" + Screen.DebugGridTrail + ")"); }
                if (Screen.DebugChristInfo)
                {
                    Check(Screen.DebugSceneId == "christ", "le compte rendu du Christ cosmique se lit dans sa chambre");
                    yield return Shot("../grande-carte/unity_christ_cosmique_partie.png");
                }
                else Debug.Log("[CLIC] (le lieu lu n'est pas le Christ cosmique : « " + Screen.DebugGridTitle + " »)");
                // avec les films (-deck-films), un film ou une cinématique pouvait encore couvrir le lieu : le clic tombait dessus (13 décembre)
                if (FilmPlayer.Playing || _c.Ui.CinematicPlaying) { yield return SkipFilms(); Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(0.5f); }
                string infoTitle = View(me).flow.grid.title;
                yield return Click(Screen.DebugTargetStage("grid:ack"));
                yield return new WaitForSecondsRealtime(0.4f);
                // un autre lieu peut s'ouvrir juste derrière (6e passage du 14 déc. : « La Carte au trésor », puis « La Porte de l'étage ») : il compte comme refermé
                Check(View(me).flow.phase != Info || View(me).flow.grid.acked || View(me).flow.grid.title != infoTitle, "CONTINUER referme le lieu (« " + infoTitle + " », puis « " + View(me).flow.grid.title + " »)");
            }
            if (!_c.Over && _c.AdvanceUntil(me, v => v.hasFlow && v.flow.phase == Place, 6000))
            {
                Settle(); yield return new WaitForSecondsRealtime(0.8f);
                Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
                yield return Shot("../grande-carte/unity_lieu_a_vote.png");
                if (!trailChecked) { trailChecked = true; Check(Screen.DebugGridTrail >= 1, "après le premier pas, hors vote de direction, le chemin fait se voit en agrafes (" + Screen.DebugGridTrail + ")"); }
            }
            // 5. ce que voit le possédé : toutes les cases, la Porte, ses coups
            bool moving = !_c.Over && _c.AdvanceUntil(me, v => v.hasFlow && v.flow.phase == Move, 6000);
            if (!moving)
            {
                // la partie a fini avant (la vie est rare) : une nouvelle, jusqu'à sa première marche
                Debug.Log("[CLIC] lot V : la partie a fini avant une autre marche (fin " + _c.Over + ") ; nouvelle partie pour les sabotages");
                _c.NewGame(31);
                foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                moving = _c.AdvanceUntil(me, v => v.hasFlow && v.flow.phase == Move, 2000);
            }
            if (moving)
            {
                // robots coupés jusqu'à la fin des sabotages : avec « le Chef tranche », un Chef robot part dès la phase de marche, et le possédé
                // n'avait plus le temps de saboter ni de troubler la boule (1er passage du tribunal à chaque étage, 14 déc. : 2 faux échecs)
                bool botsMove = _c.botsForOtherSeats; _c.botsForOtherSeats = false;
                // le vote de direction vu par un joueur loyal qui n'est pas le Chef, puis par le Chef (après au moins un pas : le chemin en agrafes)
                {
                    var gv = View(me).flow.grid;
                    int chiefD = gv.chief;
                    int loyalD = _c.Authority.Players.FirstOrDefault(p => p != chiefD && !View(p).flow.possessed);
                    if (gv.steps >= 1 && loyalD != chiefD && chiefD >= 0)
                    {
                        _c.SelectSeat(loyalD); Settle(); yield return new WaitForSecondsRealtime(1.0f);
                        Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
                        Check(!View(loyalD).flow.grid.seesAround && !Screen.DebugGridDarkNote, "le vote de direction vu par un joueur loyal qui n'est pas le Chef : pas de cases autour (pas " + View(loyalD).flow.grid.steps + ", " + Screen.DebugGridTrail + " agrafes du chemin)");
                        yield return Shot("../grande-carte/unity_direction_loyal.png");
                        _c.SelectSeat(chiefD); Settle(); yield return new WaitForSecondsRealtime(1.0f);
                        Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
                        Check(View(chiefD).flow.grid.seesAround, "le même vote vu par le Chef : il voit les cases autour");
                        yield return Shot("../grande-carte/unity_direction_chef.png");
                    }
                    else Debug.Log("[CLIC] lot V : pas de vue loyale de la direction (pas " + gv.steps + ", Chef " + chiefD + ", loyal " + loyalD + ")");
                }
                int poss = _c.Authority.Players.FirstOrDefault(p => View(p).flow.possessed);
                _c.SelectSeat(poss);
                Settle(); yield return new WaitForSecondsRealtime(2.5f); Settle(); yield return new WaitForSecondsRealtime(0.5f);
                Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
                int pn = View(poss).flow.grid.n;
                Check(Screen.DebugGridCoups == 4 && Screen.DebugGridSeen == pn * pn, "le possédé voit toute la carte de l'étage et ses quatre sabotages (" + Screen.DebugGridSeen + " cases vues sur " + (pn * pn) + ", " + Screen.DebugGridCoups + " sabotages)");
                Check(Screen.DebugGridDarkNote, "le possédé lit « cases sombres : toi seul les vois » au-dessus du plateau");
                yield return Shot("../grande-carte/unity_possede.png");
                yield return GuideOverlay("carte", "carte_possede");
                // l'onglet sombre du possédé, sur la grande carte : ses sabotages, et la Dîme gardée pour le dernier combat
                yield return Click(new Vector2(1806f, 104f));
                yield return new WaitForSecondsRealtime(0.6f);
                Check(Screen.DebugPopupOpen, "le possédé ouvre l'onglet sombre sur la grande carte");
                SendMouse(new Vector2(960f, 1060f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                yield return Shot("../grande-carte/unity_onglet_sombre.png");
                Screen.DebugClosePopup(); yield return new WaitForSecondsRealtime(0.4f);
                yield return Shot("../grande-carte/unity_sabotage_choix.png");
                // 6. les sabotages, en deux clics : le sabotage, puis la case voisine (plateau) ou sa direction (bandeau) ; ANNULER revient
                int done0 = View(poss).flow.grid.coups.Count(c => c.used), rigView = Screen.DebugGridRigged;
                // « Fausser la Porte » passe en premier si elle est possible : la case FAUSSÉE se vérifie ensuite
                List<int> order = View(poss).flow.grid.coups.Where(c => c.can && !c.used && c.dirs.Count > 0).OrderBy(c => c.id == 2 ? 0 : 1).Select(c => c.id).ToList();
                int paths = 0, gone = 0;
                bool rigDone = false;
                for (int k = 0; k < order.Count && paths < 2; k++)
                {
                    if (!View(poss).hasFlow || View(poss).flow.phase != Move) break;
                    Deck.Rules.Flow.GridCoupV c = View(poss).flow.grid.coups.FirstOrDefault(x => x.id == order[k]);
                    if (c == null || !c.can || c.used || c.dirs.Count == 0) { gone++; continue; }   // le premier sabotage peut avoir pris la seule case voisine possible
                    int d = c.dirs[0];
                    yield return Click(Screen.DebugTargetStage("grid:coup" + c.id));
                    yield return new WaitForSecondsRealtime(0.5f);
                    Check(Screen.DebugGridCoupPick == c.id && Screen.DebugGridSabDirs == c.dirs.Count, "sabotage « " + c.name + " » choisi : " + Screen.DebugGridSabDirs + " direction(s) proposée(s)");
                    if (paths == 0)
                    {
                        Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
                        SendMouse(new Vector2(1400f, 600f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                        yield return Shot("../grande-carte/unity_sabotage_cible.png");
                        // ANNULER, puis on le choisit de nouveau
                        yield return Click(Screen.DebugTargetStage("grid:sabcancel"));
                        yield return new WaitForSecondsRealtime(0.4f);
                        Check(Screen.DebugGridCoupPick < 0 && Screen.DebugGridSabDirs == 0, "ANNULER range le sabotage choisi");
                        yield return Click(Screen.DebugTargetStage("grid:coup" + c.id));
                        yield return new WaitForSecondsRealtime(0.5f);
                    }
                    string key = paths == 0 ? "grid:sabcase" + d : "grid:sab" + d;
                    yield return Click(Screen.DebugTargetStage(key));
                    yield return new WaitForSecondsRealtime(0.8f);
                    Deck.Rules.Flow.GridCoupV after = View(poss).flow.grid.coups.FirstOrDefault(x => x.id == c.id);
                    Check(after != null && after.used, "sabotage « " + c.name + " » fait par " + (paths == 0 ? "la case voisine du plateau" : "le bouton de direction") + " (" + key + ")");
                    if (after != null && after.used && c.id == 2) rigDone = true;
                    paths++;
                }
                Check(paths >= 1 && paths >= Mathf.Min(2, order.Count - gone), "les sabotages de case se font par les deux chemins (" + paths + " faits sur " + order.Count + " possibles à cet endroit, " + gone + " devenus impossibles après le premier)");
                yield return new WaitForSecondsRealtime(0.4f);
                Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
                if (View(poss).hasFlow && View(poss).flow.phase == Move)
                {
                    int used = View(poss).flow.grid.coups.Count(c => c.used);
                    Check(Screen.DebugGridCoupsDone == used && used >= done0 + paths, "un sabotage fait passe en gris « fait » (" + Screen.DebugGridCoupsDone + " boutons « fait », " + used + " sabotages faits)");
                    if (rigDone) Check(Screen.DebugGridRigged > rigView, "la case faussée s'écrit « FAUSSÉE » chez le possédé (" + Screen.DebugGridRigged + ")");
                    SendMouse(new Vector2(1400f, 800f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                    yield return Shot("../grande-carte/unity_sabotage_fait.png");
                }
                int loyal = _c.Authority.Players.First(p => p != poss);
                _c.SelectSeat(loyal);
                Settle(); yield return new WaitForSecondsRealtime(0.8f);
                if (rigDone) Check(Screen.DebugGridRigged == 0, "aucune case « FAUSSÉE » chez un joueur loyal (siège " + loyal + " : " + Screen.DebugGridRigged + ")");
                // Loïc, 10 décembre au soir : « il peut les utiliser plus qu'une fois par partie ? ». Le bandeau dit combien il en reste,
                // et la carte d'un loyal montre le compte en rouge au-dessus du feutre.
                if (paths >= 1)
                {
                    Check(Screen.DebugOmenRest.Contains("ne lui en reste que") || Screen.DebugOmenRest.Contains("dernier"), "sous « Quelque chose d'horrible », le compte des sabotages qui restent (« " + Screen.DebugOmenRest + " »)");
                    int sl = View(loyal).hasFlow ? View(loyal).flow.grid.sabLeft : -1;
                    if (View(loyal).hasFlow && View(loyal).flow.phase == Move)
                    {
                        Check(sl >= 0 && sl <= 5 - paths && Screen.DebugGridSabLeft == sl, "un loyal voit qu'il reste " + sl + " sabotage(s) au possédé (écran : " + Screen.DebugGridSabLeft + ")");
                        SendMouse(new Vector2(1400f, 800f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                        yield return Shot("../grande-carte/unity_sabotages_restants.png");
                    }
                }
                // 6 bis. « Troubler la boule » : un clic, sans case à montrer ; le prochain Chef qui n'est pas le possédé lit faux, et le possédé voit la boule violette
                _c.SelectSeat(poss);
                Settle(); yield return new WaitForSecondsRealtime(0.6f);
                Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
                Deck.Rules.Flow.GridCoupV fogCoup = View(poss).hasFlow ? View(poss).flow.grid.coups.FirstOrDefault(x => x.id == 3) : null;
                if (fogCoup != null && fogCoup.can && !fogCoup.used && Screen.DebugTargetStage("grid:coup3").x > -900f)
                {
                    int left0 = fogCoup.left;
                    yield return Click(Screen.DebugTargetStage("grid:coup3"));
                    yield return new WaitForSecondsRealtime(0.6f);
                    Deck.Rules.Flow.GridCoupV fogAfter = View(poss).flow.grid.coups.FirstOrDefault(x => x.id == 3);
                    Check(View(poss).flow.grid.fog && fogAfter != null && fogAfter.left == left0 - 1, "« Troubler la boule » part d'un clic (boule troublée : " + View(poss).flow.grid.fog + ", reste " + (fogAfter != null ? fogAfter.left : -1) + " fois)");
                    SendMouse(new Vector2(1400f, 800f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                    yield return Shot("../grande-carte/unity_boule_troublee_bouton.png");
                    bool botsWere = _c.botsForOtherSeats;
                    _c.botsForOtherSeats = false;
                    int fogFloor = View(poss).flow.grid.floor;
                    // on s'arrête aussi si l'étage change : le brouillard part avec la carte de l'étage s'il n'a pas été lu
                    // … et si la possession change de tête (le Fez la fait passer à un autre siège) : ce siège ne voit plus la boule violette
                    bool reached = _c.AdvanceUntil(poss, v => v.hasFlow && (v.flow.grid.floor != fogFloor || !v.flow.possessed || v.flow.phase == Lant && v.flow.grid.chief != poss), 3000);
                    if (reached && View(poss).flow.grid.floor != fogFloor)
                    { Debug.Log("[CLIC] lot V : l'étage a changé avant qu'un autre Chef lise la boule ; le trouble est perdu (étage " + fogFloor + " → " + View(poss).flow.grid.floor + ")"); reached = false; }
                    else if (reached && !View(poss).flow.possessed)
                    { Debug.Log("[CLIC] lot V : la possession a quitté le siège " + poss + " avant la lecture de la boule (le Fez) ; vérification sautée"); reached = false; }
                    if (reached)
                    {
                        Settle(); yield return new WaitForSecondsRealtime(0.9f);
                        // la cinématique de l'œil puis « le sort est tombé sur toi » peuvent passer devant la boule : on les laisse finir, puis « j'accepte »
                        for (float w = 0f; _c.Ui.CinematicPlaying && w < 12f; w += 0.2f) yield return new WaitForSecondsRealtime(0.2f);
                        _c.Ui.MarkRevealSeen(poss); yield return new WaitForSecondsRealtime(0.5f);
                        Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
                        Debug.Log("[CLIC] boule : montrée " + Screen.DebugBallShown + ", troublée " + Screen.DebugBallTroubled + ", phase " + View(poss).flow.phase + ", siège " + poss + " possédé " + View(poss).flow.possessed + ", fog " + View(poss).flow.grid.fog + ", Chef " + View(poss).flow.grid.chief + ", siège vu " + _c.Seat + ", traîtres " + string.Join(",", _c.Authority.Players.Where(p => View(p).isTraitor)));
                        Check(Screen.DebugBallShown && Screen.DebugBallTroubled, "le possédé voit la boule troublée (violette) quand un autre Chef la lit");
                        yield return Shot("../grande-carte/unity_boule_troublee.png");
                    }
                    else Debug.Log("[CLIC] lot V : pas de lecture de la boule par un autre Chef après le trouble (fin " + _c.Over + ")");
                    _c.botsForOtherSeats = botsWere;
                }
                else Check(false, "lot V : « Troubler la boule » n'est pas proposé au possédé pendant la marche");
                _c.botsForOtherSeats = botsMove;
                _c.SelectSeat(me);
            }
            else Debug.Log("[CLIC] lot V : pas de phase de marche pour le possédé (fin " + _c.Over + ", phase " + (View(me).hasFlow ? ((Deck.Rules.Flow.FlowPhase)View(me).flow.phase).ToString() : View(me).phase) + ")");
            // 6 bis. le tribunal de la fin de l'étage : sa page se lit d'abord, ni la pancarte ni le film du nouvel étage ne la couvrent (25 décembre)
            {
                const int Trib = (int)Deck.Rules.Flow.FlowPhase.Tribunal;
                bool judged = false;
                for (int seed = 31; seed < 43 && !judged; seed++)
                {
                    _c.NewGame(seed);
                    foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                    if (!_c.AdvanceUntil(me, v => v.hasFlow && v.flow.phase == Trib && v.flow.grid.on && v.flow.grid.floor == 0 && v.flow.tribunal.myVote == -2, 60000)) continue;
                    judged = true;
                    _c.SelectSeat(me);
                    Settle(); yield return new WaitForSecondsRealtime(0.6f); Settle(); yield return null;
                    int scenes = Screen.DebugGridFloorScenes, films = Screen.DebugPassageFilms;
                    // la table condamne un innocent (pas de film de la Délivrance) ; mon vote tombe en dernier, pendant qu'un sabotage s'annonce
                    int blamed = _c.Authority.Players.First(p => !View(p).isTraitor);
                    Screen.DebugOmen();
                    VoteAll(me, Deck.Rules.Flow.IntentKind.Accuse, p => p == blamed ? _c.Authority.Players.First(q => q != p) : blamed);
                    yield return new WaitForSecondsRealtime(1.5f);
                    Check(Screen.DebugNoticeOpen && Screen.DebugOmenOpen && !Screen.DebugOmenShown, "la gueule d'un sabotage attend que le verdict soit lu (page ouverte : " + Screen.DebugNoticeOpen + ", gueule en attente : " + Screen.DebugOmenOpen + ", à l'écran : " + Screen.DebugOmenShown + ")");
                    Check(Screen.DebugNoticeOpen && View(me).flow.grid.floor == 1 && !Screen.DebugGridStepOpen && Screen.DebugGridFloorScenes == scenes && Screen.DebugPassageFilms == films,
                        "le verdict se lit avant l'annonce du nouvel étage (page ouverte : " + Screen.DebugNoticeOpen + ", étage " + (View(me).flow.grid.floor + 1) + ", pancarte à l'écran : " + Screen.DebugGridStepOpen + ")");
                    Check(!Narrator.LastKey.StartsWith("chapitre_", System.StringComparison.Ordinal) || !Narrator.DebugVisible, "la réplique du nouvel étage attend aussi (« " + Narrator.LastSubtitle + " »)");
                    yield return Shot("../grande-carte/unity_etage_2_verdict.png", false);
                    Screen.DebugReadNotice(); yield return new WaitForSecondsRealtime(0.6f);
                    Check(Screen.DebugGridFloorScenes == scenes + 1 || Screen.DebugPassageFilms == films + 1, "la page du verdict refermée, le deuxième étage s'annonce (« " + Screen.DebugGridFloorLine + " », film « " + Screen.DebugPassageFilm + " »)");
                    yield return Shot("../grande-carte/unity_etage_2_apres_verdict.png", false);
                    for (float w = 0f; (Screen.DebugGridStepOpen || FilmPlayer.Playing) && w < 4f; w += 0.2f) { if (FilmPlayer.Playing) FilmPlayer.Skip(); yield return new WaitForSecondsRealtime(0.2f); }
                    for (float w = 0f; !Screen.DebugOmenShown && w < 3f; w += 0.1f) { if (FilmPlayer.Playing) FilmPlayer.Skip(); Screen.DebugReadNotice(); yield return new WaitForSecondsRealtime(0.1f); }
                    Check(Screen.DebugOmenShown, "… puis elle s'ouvre, une fois la page et l'annonce de l'étage passées");
                    for (float w = 0f; Screen.DebugOmenOpen && w < 5f; w += 0.2f) yield return new WaitForSecondsRealtime(0.2f);
                }
                if (!judged) Debug.Log("[CLIC] lot V : aucune partie de robots n'arrive au tribunal du premier étage (fin " + _c.Over + ")");
            }
            // 7. l'étage suivant, puis le dernier étage (réduits les 22 et 24 décembre : 6 sur 6, puis 6 colonnes sur 5 lignes) : des parties de robots jusqu'à y arriver
            {
                bool second = false, final = false;
                for (int seed = 31; seed < 43 && !(second && final); seed++)
                {
                    _c.NewGame(seed);
                    foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                    int scenes = Screen.DebugGridFloorScenes; // avant d'avancer : la vue du nouvel étage arrive pendant AdvanceUntil
                    int films = Screen.DebugPassageFilms;
                    if (!second && _c.AdvanceUntil(me, v => v.hasFlow && v.flow.grid.on && v.flow.grid.floor == 1 && (v.flow.phase == Elec || v.flow.phase == Lant || v.flow.phase == Move), 60000))
                    {
                        second = true;
                        AcceptRole(me);   // le tribunal de la fin du 1er étage a pu faire passer Melchisédech sur mon siège
                        _c.SelectSeat(me);
                        Settle(); yield return new WaitForSecondsRealtime(0.9f);
                        Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
                        // un tribunal à chaque fin d'étage (Loïc, 14 décembre) : il s'est tenu après la 1re Porte, avant de monter
                        if (View(me).flow.grid.tribunalEveryFloor)
                        {
                            bool said = _c.LogOf(me).Any(l => l.kind == "tribunal" && l.text.StartsWith("La Porte de l'étage est tombée"));
                            Check(_c.Authority.Game.EndTribunals >= 1 && View(me).flow.grid.tribunals >= 1 && said,
                                "un tribunal s'est tenu à la fin du premier étage, avant de monter (" + _c.Authority.Game.EndTribunals + " tribunal(aux), ligne « La Porte de l'étage est tombée… » " + (said ? "lue" : "absente") + ")");
                            Check(Screen.DebugGridStatus.Contains("tribunal à la fin de l'étage"), "au deuxième étage, la ligne du haut annonce « tribunal à la fin de l'étage » (« " + Screen.DebugGridStatus + " »)");
                        }
                        Check(Screen.DebugGridFloorScenes >= scenes + 1 || Screen.DebugPassageFilms > films, "en arrivant au deuxième étage, sa pancarte passe devant, ou le film du passage (« " + Screen.DebugGridFloorLine + " », film « " + Screen.DebugPassageFilm + " »)");
                        if (Screen.DebugGridStepOpen) yield return Shot("../grande-carte/unity_etage_2_pancarte.png", false);
                        Check(Screen.DebugGridFloorNow == 2 && View(me).flow.grid.strokes.Count == 0, "l'échelle cercle le deuxième étage, et les traits de feutre de l'étage d'avant sont effacés (étage cerclé : " + Screen.DebugGridFloorNow + ")");
                        // le plateau du 2e étage : 6 sur 6 depuis le 24 décembre, il remplit sa page
                        {
                            var g2 = View(me).flow.grid; int r2 = CombatScreen.GridRows(g2);
                            Check(g2.n == 6 && r2 == 6 && Screen.DebugGridCases == 36, "le deuxième étage est plus petit que le premier : carte de " + g2.n + " x " + r2 + ", " + Screen.DebugGridCases + " cases dessinées");
                            Vector2 left = Screen.DebugGridPoint(0f, 0f), right = Screen.DebugGridPoint(g2.n, r2);
                            Check(Mathf.Abs((left.x + right.x) * 0.5f - (80f + CombatScreen.DebugGridSide * 0.5f)) < 1f, "le plateau du deuxième étage est centré dans sa page (de x " + left.x.ToString("0") + " à x " + right.x.ToString("0") + ")");
                        }
                        // le Chef de l'étage d'avant n'est pas rééligible, mais il vote : sa note ne dit plus « ne vote pas » (26 décembre)
                        if (View(me).flow.phase == Elec && View(me).flow.grid.outgoing >= 0)
                            Check(Screen.DebugElectNote == "Chef sortant" && !Screen.DebugElectHint.StartsWith("Trop lent"), "à l'élection du deuxième étage, le Chef d'avant est « " + Screen.DebugElectNote + " » : il vote comme les autres (« " + Screen.DebugElectHint + " »)");
                        SendMouse(new Vector2(1500f, 760f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                        yield return Shot("../grande-carte/unity_etage_2.png");
                    }
                    if (!final && !_c.Over && _c.AdvanceUntil(me, v => v.hasFlow && v.flow.grid.on && v.flow.grid.floor == v.flow.grid.floors - 1 && v.flow.phase == Move, 200000))
                    {
                        final = true;
                        _c.SelectSeat(me);
                        Settle(); yield return new WaitForSecondsRealtime(0.9f);
                        Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
                        float w0 = Time.realtimeSinceStartup;
                        while (Screen.DebugGridStepOpen && Time.realtimeSinceStartup - w0 < 4f) yield return null;
                        int ln = View(me).flow.grid.n, lr = CombatScreen.GridRows(View(me).flow.grid);
                        if (View(me).flow.grid.tribunalEveryFloor)
                            Check(!Screen.DebugGridStatus.Contains("tribunal"), "au dernier étage, plus de tribunal annoncé : derrière la Porte, Melchisedec (« " + Screen.DebugGridStatus + " »)");
                        Check(ln == 6 && lr == 5 && Screen.DebugGridCases == 30 && Screen.DebugGridFloorNow == View(me).flow.grid.floors, "le dernier étage est le plus petit : carte de " + ln + " x " + lr + ", " + Screen.DebugGridCases + " cases dessinées, étage cerclé : " + Screen.DebugGridFloorNow);
                        // la table part du milieu (l'une des deux cases du milieu de la ligne du milieu), et sa case est bien dessinée sur le plateau
                        { var gv = View(me).flow.grid; int sx = gv.trail.Count > 0 ? gv.trail[0] % ln : -1, sy = gv.trail.Count > 0 ? gv.trail[0] / ln : -1; Check(sx >= 2 && sx <= 3 && sy == 2, "le dernier étage part du milieu de la carte (case " + sx + ", " + sy + ")"); }
                        SendMouse(new Vector2(1500f, 760f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                        yield return Shot("../grande-carte/unity_etage_final.png");
                        Screen.DebugMap(true);
                        yield return new WaitForSecondsRealtime(0.4f);
                        yield return Shot("../grande-carte/unity_etage_final_carte_ouverte.png");
                        Screen.DebugMap(false);
                        yield return new WaitForSecondsRealtime(0.2f);
                    }
                }
            // « Comment jouer » pendant une partie de la grande carte : les pages « Les étages » (la flèche) et « Le Chef et la boule »
            {
                Screen.OpenCollection(0);
                Screen.HowToGo(4);
                yield return new WaitForSecondsRealtime(0.8f);
                Check(Screen.CollectionOpen && Screen.DebugCollectionTab == 0, "Comment jouer s'ouvre pendant la grande carte (" + Screen.DebugCollectionLast + ")");
                SendMouse(new Vector2(960f, 1060f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                yield return Shot("../aide/unity_comment_jouer_etages.png");
                Screen.CloseCollection();
                yield return new WaitForSecondsRealtime(0.3f);
            }
                Check(second, "lot V : une partie de robots arrive au deuxième étage");
                Check(final, "lot V : une partie de robots arrive au dernier étage");
            }
            // le décompte de la boule (demande de Loïc du 9 décembre) : 15 s sans toucher la boule ; depuis le Chef par étage (13 décembre au soir),
            // la table élit alors un autre Chef, et le Chef a encore 30 s pour donner le nombre de pas.
            // Partie neuve, à part : un Chef changé au milieu du lot dérangeait les contrôles suivants.
            {
                _c.NewGame(31);
                foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                _c.SelectSeat(me);
                bool lantOk = _c.AdvanceUntil(me, v => v.hasFlow && v.flow.phase == Lant, 800);
                bool botsWas = _c.botsForOtherSeats; _c.botsForOtherSeats = false;
                if (!lantOk) Check(false, "décompte de la boule : la partie n'arrive pas à la boule (phase " + (Deck.Rules.Flow.FlowPhase)View(me).flow.phase + ")");
                else
                {
                    int chief = View(me).flow.grid.chief;
                    int watcher = _c.Authority.Players.First(p => p != chief);
                    _c.SelectSeat(chief); Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                    // partie neuve : avec les films (-deck-films), le film d'intro passait encore devant la boule et le décompte ne partait pas (13 décembre)
                    yield return SkipFilms(); Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(0.3f);
                    // en partie, le décompte attend toute la durée de l'intro et de la cinématique (BallClock.HoldUntil, environ 105 s), même
                    // passées : un Chef qui la regarde ne perd pas sa place. L'essai les a passées : il lève cette attente.
                    Deck.Authority.ArcanaAuthority.BallClock.HoldUntil = -1f;
                    Deck.Authority.ArcanaAuthority.BallTimer = true; // l'hôte et l'écran partent ensemble, comme en jeu
                    yield return new WaitForSecondsRealtime(3f); Settle(); yield return null;
                    int leftSeen = Screen.DebugBallLeft;
                    yield return Shot("../grande-carte/unity_boule_decompte_chef.png");
                    // une page vient cacher la boule au Chef : son décompte attend qu'il l'ait lue, puis repart à quinze (partie en ligne du 26 décembre)
                    Screen.DebugShowNotice(new Deck.Rules.Flow.NoticeV { id = 999, title = "La nuée", lines = new List<string> { "Une page à lire." } });
                    yield return new WaitForSecondsRealtime(3f);
                    int leftUnder = Screen.DebugBallLeft;
                    Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(2f);
                    Check(leftUnder == Deck.Rules.Flow.ArcanaGame.BallSeconds && Screen.DebugBallLeft >= 13 && View(me).flow.phase == Lant,
                        "une page lui cache la boule : le décompte du Chef attend (" + leftUnder + " s sous la page, " + Screen.DebugBallLeft + " s deux secondes après)");
                    _c.SelectSeat(watcher); Settle(); yield return new WaitForSecondsRealtime(0.5f);
                    Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
                    yield return Shot("../grande-carte/unity_boule_decompte_table.png");
                    _c.SelectSeat(chief); Settle();
                    // Chef par étage (13 décembre au soir) : trop lent, la table élit un autre Chef, sans lui (il ne vote pas, il n'est pas éligible)
                    for (float w = 0f; w < 16f && View(me).flow.phase == Lant; w += 0.1f) yield return new WaitForSecondsRealtime(0.1f);
                    var ge = View(me).flow;
                    Check(leftSeen >= 10 && leftSeen <= 13 && ge.phase == Elec && ge.grid.outgoing == chief && !ge.grid.conclave,
                        "le Chef ne touche pas la boule : décompte vu (" + leftSeen + " s), puis la table élit un autre Chef, sans lui (phase " + (Deck.Rules.Flow.FlowPhase)ge.phase + ", Chef sortant " + ge.grid.outgoing + ", était " + chief + ")");
                    if (ge.phase == Elec)
                    {
                        _c.SelectSeat(watcher); Settle(); yield return new WaitForSecondsRealtime(0.6f);
                        Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
                        Check(Screen.DebugElectCards.Count == ge.seats.Count && Screen.DebugTargetStage("grid:elect" + chief).x < -900f,
                            "l'élection du Chef trop lent : les cartes des héros, le Chef sortant ne se clique pas");
                        Check(Screen.DebugElectNote == "Chef sortant · ne vote pas", "… et sa note dit qu'il ne vote pas cette fois (« " + Screen.DebugElectNote + " »)");
                        yield return Shot("../grande-carte/unity_chef_trop_lent_election.png");
                    }
                    _c.AdvanceUntil(me, v => v.hasFlow && v.flow.phase != Elec, 200);
                    int chief2 = View(me).flow.grid.chief;
                    Check(chief2 != chief && chief2 >= 0 && View(me).flow.phase == Lant && View(me).flow.grid.ballWaiting,
                        "un autre Chef est élu (siège " + chief + " → " + chief2 + "), la boule l'attend");
                    _c.SelectSeat(chief2); Settle(); yield return new WaitForSecondsRealtime(0.6f);
                    Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
                    Check(Screen.DebugBallLeft >= 13 && Screen.DebugBallHint, "chez le nouveau Chef, le décompte est reparti (" + Screen.DebugBallLeft + " s) avec « CLIQUE LA BOULE »");
                    yield return Shot("../grande-carte/unity_boule_nouveau_chef.png");
                    // le second décompte : la boule lue, 30 s pour donner le nombre de pas ; trop lent, on élit encore
                    Vector2 ballAt = Screen.DebugTargetStage("grid:ball");
                    string atBall = HitsAt(ballAt);
                    Check(FirstHit(atBall).EndsWith("Toucher la boule"), "chez le nouveau Chef, rien ne couvre la boule (" + atBall + ")");
                    yield return Click(ballAt);
                    yield return new WaitForSecondsRealtime(1.2f);
                    if (!View(chief2).flow.grid.announceWaiting)
                    {
                        // 4e passage du 13 déc. : au clic complet, la boule n'avait pas pris le clic ; le contrôle du dessus dit ce qui la couvrait,
                        // la lecture part à la main pour mesurer quand même le second décompte
                        Debug.Log("[CLIC] la boule du nouveau Chef n'a pas pris le clic (" + HitsAt(ballAt) + ", guide " + SalemGuide.Enabled + ") : lecture envoyée à la main");
                        _c.SubmitAs(PlayerIntent.Flow(chief2, Deck.Rules.Flow.IntentKind.MapAck));
                        yield return new WaitForSecondsRealtime(0.6f);
                    }
                    Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
                    var ga = View(chief2).flow.grid;
                    Check(ga.announceWaiting && ga.waitSeconds == Deck.Rules.Flow.ArcanaGame.AnnounceSeconds && ga.lantern >= 0 && Screen.DebugBallLeft >= 25 && Screen.DebugBallLeft <= 30,
                        "la boule lue, le Chef a " + ga.waitSeconds + " s pour donner le nombre de pas (décompte à " + Screen.DebugBallLeft + " s)");
                    yield return Shot("../grande-carte/unity_annonce_decompte_chef.png");
                    _c.SelectSeat(watcher == chief2 ? chief : watcher); Settle(); yield return new WaitForSecondsRealtime(0.6f);
                    Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
                    yield return Shot("../grande-carte/unity_annonce_decompte_table.png");
                    _c.SelectSeat(chief2); Settle();
                    for (float w = 0f; w < 33f && View(me).flow.phase == Lant; w += 0.2f) yield return new WaitForSecondsRealtime(0.2f);
                    var gl = View(me).flow;
                    Check(gl.phase == Elec && gl.grid.outgoing == chief2, "le Chef ne donne pas le nombre de pas à temps : la table élit un autre Chef (phase " + (Deck.Rules.Flow.FlowPhase)gl.phase + ", Chef sortant " + gl.grid.outgoing + ")");
                    Deck.Authority.ArcanaAuthority.BallTimer = false;
                }
                _c.botsForOtherSeats = botsWas;
                _c.SelectSeat(me);
            }
            Deck.Authority.ArcanaAuthority.GrandMapMode = false;
            Deck.Rules.Flow.ArcanaGame.BotsSabotage = true; Deck.Authority.ArcanaAuthority.BallTimer = ballTimer0;
            _c.fullGame = full;
        }


        // ------------------------------------------------------------------ lot M : la menace, le Péage, le Tri, la Révélation (demandes de Loïc du 9 décembre)
        private readonly List<float> _finaleHolds = new List<float>();
        // ------------------------------------------------------------------ lot N : les nouveaux héros (Poisson, Chien)
        // Les morceaux de carte (26 décembre) : la partie gagnée en donne un, chaque morceau a son écran, le dernier rend la carte entière et le héros
        // (« Nouveau héros ») ; CONTINUER les referme. Puis la forme démoniaque du Rat, du Poisson et du Chien à la Révélation,
        // vue d'un loyal : la carte doit rester lisible (le journal dit ce qui est dessiné par-dessus).
        /// Les déchirures tiennent debout, quel que soit le nombre de morceaux : ils couvrent toute la carte, sans trou ni double, et chacun a sa phrase.
        private void CheckTorn()
        {
            const float whole = TornShapes.W * TornShapes.H;
            foreach (string id in Deck.Rules.Arcana.ArcanaContent.UnlockClasses)
                for (int n = 1; n <= 8; n++)
                {
                    TornShapes.Shape[] bits = TornShapes.Tear(id, n).bits;
                    float area = bits.Sum(b => b.area), filled = 0f, least = bits.Min(b => b.area);
                    foreach (TornShapes.Shape b in bits)
                        for (int i = 0; i < b.triangles.Length; i += 3)
                            filled += Mathf.Abs(TornShapes.Area(new[] { b.edge[b.triangles[i]], b.edge[b.triangles[i + 1]], b.edge[b.triangles[i + 2]] }));
                    Check(bits.Length == n && Mathf.Abs(area - whole) < whole * 0.002f && Mathf.Abs(filled - whole) < whole * 0.002f && least > whole * 0.03f && bits.All(b => b.says.Length > 0),
                        "lot N : la carte du " + id + " en " + n + " : " + bits.Length + " morceaux, " + (100f * area / whole).ToString("0.0") + " % de la carte, " + (100f * filled / whole).ToString("0.0") + " % remplis, le plus petit " + (100f * least / whole).ToString("0") + " %");
                }
        }

        private IEnumerator LotNouveaux(int me)
        {
            bool full = _c.fullGame;
            string launchCls = GameLaunch.ClassId;
            CheckTorn();
            // ces écrans se posent sur la feuille de fin : une partie courte jusqu'au bout d'abord ; le joueur d'essai a déjà deux morceaux de chaque carte
            Profile.DebugSet("poisson:2", "chien:2");
            _c.fullGame = false;
            _c.NewGame(5);
            foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
            bool ended = _c.AdvanceUntil(me, v => v.over, 30000);
            Check(ended, "lot N : une partie courte arrive à la feuille de fin");
            _c.SelectSeat(me); Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
            yield return new WaitForSecondsRealtime(1.5f);
            Screen.DebugSkipEndIntro();
            yield return new WaitForSecondsRealtime(0.6f);
            string won = View(me).flow.over.piece;
            Check(Profile.PiecesOf("poisson") == (won == "poisson" ? 3 : 2) && Profile.PiecesOf("chien") == (won == "chien" ? 3 : 2) && Screen.DebugUnlockShown == won && Screen.DebugUnlockOpen == won.Length > 0,
                "lot N : la fin de partie donne « " + won + " » à ce joueur : " + Profile.PiecesOf("poisson") + " morceaux du Poisson, " + Profile.PiecesOf("chien") + " du Chien, écran « " + Screen.DebugUnlockShown + " »");
            Screen.DebugCloseUnlock(); Screen.DebugClosePage();
            Profile.DebugSet("poisson", "chien");
            foreach (string id in new[] { "poisson", "chien" })
                for (int n = 1; n < Deck.Rules.Arcana.Unlocks.Pieces; n++)
                {
                    _c.SelectSeat(me); Settle();
                    Screen.DebugShowUnlock(id, n);
                    yield return new WaitForSecondsRealtime(0.8f);
                    TornCard torn = FindFirstObjectByType<TornCard>();
                    Check(Screen.DebugUnlockOpen && !Screen.DebugUnlockWhole && Screen.DebugUnlockPiece == n && torn != null && torn.Bits.Count == n,
                        "lot N : morceau " + n + " du " + id + " : " + (torn != null ? torn.Bits.Count : 0) + " morceaux sur la carte");
                    if (n == 1 || n == 3) yield return Shot("../heros/unity_morceau_" + id + "_" + n + ".png");
                    Vector2 cont = Screen.DebugTargetStage("unlock:continuer");
                    yield return Click(cont);
                    yield return new WaitForSecondsRealtime(0.4f);
                    Check(cont.x > -900f && !Screen.DebugUnlockOpen, "lot N : CONTINUER referme le morceau " + n + " du " + id + " (" + cont + ")");
                }
            // avec toute la scène : un clic n'importe où pose le morceau tout de suite ; le dernier morceau finit sur la carte entière
            Screen.DebugShowUnlock("poisson", 2, true);
            yield return new WaitForSecondsRealtime(1.0f);
            yield return Click(new Vector2(960f, 700f));
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Click(Screen.DebugTargetStage("unlock:continuer"));
            yield return new WaitForSecondsRealtime(0.4f);
            Check(!Screen.DebugUnlockOpen, "lot N : un clic pendant la chute pose le morceau, CONTINUER répond aussitôt");
            Screen.DebugShowUnlock("chien", Deck.Rules.Arcana.Unlocks.Pieces, true);
            for (float t = 0f; t < 12f && !Screen.DebugUnlockWhole; t += 0.25f) yield return new WaitForSecondsRealtime(0.25f);
            Check(Screen.DebugUnlockOpen && Screen.DebugUnlockWhole && FindFirstObjectByType<TornCard>() == null, "lot N : au dernier morceau, la carte du Chien se recolle et devient la carte entière");
            Screen.DebugCloseUnlock();
            foreach (string id in new[] { "poisson", "chien" })
            {
                _c.SelectSeat(me); Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                yield return new WaitForSecondsRealtime(0.5f);
                Screen.DebugShowUnlock(id);
                yield return new WaitForSecondsRealtime(1.6f);
                Check(Screen.DebugUnlockOpen && Screen.DebugUnlockShown == id, "écran « Nouveau héros » : " + id + " (montré « " + Screen.DebugUnlockShown + " »)");
                yield return Shot("../heros/unity_nouveau_heros_" + id + ".png");
                Vector2 cont = Screen.DebugTargetStage("unlock:continuer");
                Check(cont.x > -900f, "bouton CONTINUER à l'écran (" + cont + ")");
                yield return Click(cont);
                yield return new WaitForSecondsRealtime(0.6f);
                Check(!Screen.DebugUnlockOpen, "CONTINUER referme l'écran « Nouveau héros » (" + id + ")");
            }
            Deck.Authority.ArcanaAuthority.GrandMapMode = true;
            Deck.Rules.Flow.ArcanaGame.BotsReveal = false;
            var want = new List<string> { "bouffon", "poisson", "chien" };
            var seeds = new Dictionary<string, int>();
            var seedCls = new Dictionary<string, string>();
            // le Poisson ou le Chien ne vient à table que choisi (il prend la place du Serpent) : on le choisit, le temps de trouver la graine
            foreach (string pick in new[] { "hibou", "poisson", "chien" })
            {
                GameLaunch.ClassId = pick;
                for (int s = 1; s < 120; s++)
                {
                    _c.NewGame(s);
                    int pp = _c.Authority.Players.FirstOrDefault(p => View(p).flow.possessed);
                    string cn = View(pp).className;
                    if (want.Contains(cn) && !seeds.ContainsKey(cn) && (pick == "hibou" ? cn == "bouffon" : cn == pick)) { seeds[cn] = s; seedCls[cn] = pick; break; }
                }
            }
            Debug.Log("[CLIC] lot N : graines des possédés : " + string.Join(", ", seeds.Select(kv => kv.Key + " " + kv.Value)));
            Check(seeds.ContainsKey("poisson") && seeds.ContainsKey("chien"), "le Poisson et le Chien peuvent être possédés (graines trouvées : " + seeds.Count + ")");
            foreach (var kv in seeds)
            {
                GameLaunch.ClassId = seedCls[kv.Key];
                _c.NewGame(kv.Value);
                foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                int poss = _c.Authority.Players.FirstOrDefault(p => View(p).flow.possessed);
                int loyal = _c.Authority.Players.First(p => p != poss);
                // premier étage : le bouton est là, éteint, chez le possédé seulement
                if (_c.AdvanceUntil(poss, v => v.over || (v.phase == "Combat" && !v.endedTurn && v.hand.Count > 0 && v.hasFlow && v.flow.possessed && v.flow.grid != null && v.flow.grid.floor == 0), 8000) && !View(poss).over)
                {
                    _c.SelectSeat(poss); Settle(); yield return new WaitForSecondsRealtime(1.2f); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                    Check(Screen.DebugRevealLocked && !Screen.DebugRevealButton, "lot N : étage 1, le possédé voit le bouton éteint (" + kv.Key + ")");
                    yield return Shot("../coups/unity_reveler_etage1_" + kv.Key + ".png");
                    _c.SelectSeat(loyal); Settle(); yield return new WaitForSecondsRealtime(0.4f);
                    Check(!Screen.DebugRevealLocked && !Screen.DebugRevealButton, "lot N : étage 1, les autres ne voient aucun bouton (" + kv.Key + ")");
                    // la même partie, reprise du début : s'arrêter à l'étage 1 change la suite
                    _c.NewGame(kv.Value);
                    foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                }
                bool can = _c.AdvanceUntil(poss, v => v.over || (v.phase == "Combat" && !v.endedTurn && v.hand.Count > 0 && v.hasFlow && v.flow.grid != null && v.flow.grid.canReveal), 8000) && !View(poss).over;
                if (!can && !View(poss).flow.possessed) { Debug.Log("[CLIC] lot N : " + kv.Key + ", démasqué avant l'étage 2 : pas de Révélation, c'est la règle"); continue; }
                if (!can) { Debug.Log("[CLIC] lot N : " + kv.Key + ", pas de Révélation possible"); Check(false, "Révélation possible pour " + kv.Key); continue; }
                _c.SelectSeat(poss); Settle(); yield return new WaitForSecondsRealtime(1.2f); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                // la scène de l'Enlèvement (moins de six secondes) passe par-dessus tout, exprès : on attend sa fin
                for (float w = 0f; Screen.DebugAbductionOpen && w < 8f; w += 0.2f) yield return new WaitForSecondsRealtime(0.2f);
                Check(!Screen.DebugAbductionOpen && !Screen.DebugRevealLocked, "lot N : rien ne reste devant le bouton, et pas de bouton éteint à l'étage 2 (" + kv.Key + ")");
                yield return GuideOverlay("possede_reveler", "reveler_" + kv.Key);
                // Loïc, 11 déc. (bêta n° 4) : « on ne peut plus se révéler ». Deux VRAIS clics de souris sur le bouton (avant : appel direct),
                // pour voir ce qui pourrait passer par-dessus (bulle de Salem, billet, bandeau…).
                Vector2 rp = Screen.DebugTargetStage("reveal");
                string under = HitsAt(rp);
                Debug.Log("[CLIC] lot N : bouton SE RÉVÉLER en " + rp + " ; dessous : " + under);
                int sent0 = Screen.DebugRevealSent, clicks0 = Screen.DebugRevealClicks;
                if (rp.x > -900f)
                {
                    yield return Click(rp); yield return new WaitForSecondsRealtime(0.4f);
                    string label = Screen.DebugRevealLabel;
                    yield return Click(rp); yield return new WaitForSecondsRealtime(0.6f);
                    Check(Screen.DebugRevealSent == sent0 + 1 && View(poss).flow.grid.revelation,
                        "deux vrais clics sur SE RÉVÉLER : le possédé se révèle (" + kv.Key + " ; clics reçus " + (Screen.DebugRevealClicks - clicks0) + ", après le 1er « " + label + " » ; dessous : " + under + ")");
                }
                else Check(false, "le bouton SE RÉVÉLER est à l'écran du possédé (" + kv.Key + ")");
                if (!View(poss).flow.grid.revelation) { Screen.DebugRevealClick(); yield return new WaitForSecondsRealtime(0.4f); Screen.DebugRevealClick(); yield return new WaitForSecondsRealtime(0.6f); }
                _c.SelectSeat(loyal); Settle();
                // on attend que tout se taise (bandeau, coups, rayons) avant de juger la carte
                float t0 = Time.realtimeSinceStartup;
                var covers = new HashSet<string>();
                while (Time.realtimeSinceStartup - t0 < 8f && (Screen.DebugOmenOpen || Time.realtimeSinceStartup - t0 < 4f)) { Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); string cv = Screen.DebugDemonCover(); if (covers.Add(cv)) Debug.Log("[CLIC] lot N : à " + (Time.realtimeSinceStartup - t0).ToString("0.0") + " s, par-dessus la carte : " + cv); yield return new WaitForSecondsRealtime(0.2f); }
                SendMouse(new Vector2(1880f, 600f), false, false);
                yield return new WaitForSecondsRealtime(0.8f);
                Debug.Log("[CLIC] lot N : par-dessus la carte démoniaque (" + kv.Key + ") : " + Screen.DebugDemonCover());
                Check(Screen.DebugDemonSheet.Contains("_demon"), "le loyal voit la forme démoniaque (" + kv.Key + " : « " + Screen.DebugDemonSheet + " »)");
                string tag = kv.Key == "bouffon" ? "rat" : kv.Key;
                yield return Shot("../coups/unity_revelation_" + tag + ".png");
            }
            _c.SelectSeat(me);
            Deck.Authority.ArcanaAuthority.GrandMapMode = false;
            Deck.Rules.Flow.ArcanaGame.BotsReveal = true;
            GameLaunch.ClassId = launchCls;            _c.NewGame(11);
            _c.fullGame = full;
        }

        // ------------------------------------------------------------------ lot TR : le trophée de la Révélation (demande de Loïc du 11 décembre)
        /// <summary>
        /// Lot TR : « Le Diable par la Queue ». La bulle du bouton SE RÉVÉLER dit l'enjeu au possédé ; il se révèle, et la table gagne ce
        /// combat (son Melchisédech est mis à 1 PV) : la scène du trophée passe par-dessus tout, la cinématique du nouvel hôte attend sa
        /// fin ; chaque vainqueur porte ensuite la relique, avec sa petite couronne, et le vaincu rien ; la bulle de la pastille dit la
        /// seule façon de la gagner ; la Collection range le trophée à part, sous les reliques des coffres.
        /// Captures ArtDirection/trophee/unity_*.png et ArtDirection/salem/unity_bulle_reveler_trophee.png.
        /// </summary>
        /// <summary>Lot TR : ce siège joue une attaque sur son premier ennemi debout (le corps du révélé, ou une ombre). Faux : aucune à jouer.</summary>
        private bool DuelAttack(int seat, out string card)
        {
            card = "";
            var cv = View(seat).flow?.combat;
            // revue12 : « Venin de Nichée » sans familier invoque une Couleuvre au lieu de frapper : une carte qui écrit « dégâts » d'abord
            var atk = cv?.hand.Where(c => c.playable && c.aim == 1 && c.kind == "attaque" && c.pick == 0)
                .OrderByDescending(c => (c.text ?? "").Contains("dégât")).FirstOrDefault();
            var foe = cv?.foes.FirstOrDefault(f => f.alive);
            if (atk == null || foe == null) return false;
            card = atk.id;
            // le siège qui joue n'est pas celui qu'on regarde : SubmitAs, sinon la carte partait au nom du siège affiché (refusée)
            return _c.SubmitAs(PlayerIntent.Flow(seat, Deck.Rules.Flow.IntentKind.PlayCard, atk.index, foe.id, -1));
        }

        /// <summary>
        /// Lot TR : les places du duel (« h*@1510d m@70g … », CombatScreen.DebugUnitSides). Chez le révélé : lui seul à droite, les
        /// ombres à gauche ; chez la table : les héros à gauche, le corps du révélé seul à droite.
        /// </summary>
        private static bool DuelSidesOk(string sides, bool rogueView, int shades)
        {
            var parts = sides.Split(' ').Where(x => x.Length > 2 && x.Contains("@")).ToList();
            int X(string x) { int at = x.IndexOf('@'); return int.TryParse(x.Substring(at + 1, x.Length - at - 2), out int v) ? v : -1; }
            bool Right(string x) => x.EndsWith("d");
            var heroes = parts.Where(x => x[0] == 'h').ToList();
            var foes = parts.Where(x => x[0] == 'm').ToList();
            if (rogueView) return heroes.Count == 1 && X(heroes[0]) > 1200 && Right(heroes[0]) && foes.Count == shades && foes.All(f => X(f) < 900 && !Right(f));
            return heroes.Count >= 2 && heroes.All(h => X(h) < 900 && !Right(h)) && foes.Count == 1 && X(foes[0]) > 1200 && Right(foes[0]);
        }

        /// <summary>Passe les films et les cinématiques encore à l'écran (lots joués avec -deck-films), puis laisse l'écran se redessiner.</summary>
        private IEnumerator SkipFilms(float max = 10f)
        {
            // l'intro passée, la cinématique de la possession la suit un instant plus tard : on attend 0,6 s sans rien à l'écran
            float idle = 0f;
            for (float w = 0f; w < max && idle < 0.6f; w += 0.2f)
            {
                if (FilmPlayer.Playing) { FilmPlayer.Skip(); idle = 0f; }
                else if (_c.Ui.CinematicPlaying) { _c.Ui.SkipCinematic(); idle = 0f; }
                else idle += 0.2f;
                yield return new WaitForSecondsRealtime(0.2f);
            }
        }

        /// <summary>
        /// Lot FR (sur demande : « -deck-click-lots FR »). Loïc, 18 décembre, en jouant la bêta 7 : « on n'arrive pas à jouer certains items
        /// contre les joueurs révélés » (il ne sait plus lesquels). Dans le duel de la Révélation, de vrais clics : un héros loyal lance
        /// une fiole sur le révélé, en boit une, en débouche une ; puis le révélé fait de même sur l'ombre d'un héros. Et la bandelette
        /// du révélé ne passe pas sur ses fioles pendues. Captures fioles/unity_fioles_duel_*.png.
        /// </summary>
        private IEnumerator LotFiolesRevele(int me)
        {
            const string dir = "../fioles/";
            bool bots = _c.botsForOtherSeats, grand = ArcanaAuthority.GrandMapMode, botsReveal = Deck.Rules.Flow.ArcanaGame.BotsReveal;
            ArcanaAuthority.GrandMapMode = true;
            Deck.Rules.Flow.ArcanaGame.BotsReveal = false;
            bool done = false;
            for (int seed = 1; seed <= 30 && !done; seed++)
            {
                _c.botsForOtherSeats = bots;
                _c.NewGame(seed);
                foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                int poss = _c.Authority.Players.FirstOrDefault(p => View(p).flow.possessed);
                bool can = _c.AdvanceUntil(poss, v => v.over || (v.phase == "Combat" && !v.endedTurn && v.hand.Count > 0 && v.hasFlow && v.flow.grid != null && v.flow.grid.canReveal), 8000) && !View(poss).over;
                if (!can) { Debug.Log("[CLIC] lot FR : graine " + seed + ", pas de Révélation possible : graine suivante"); continue; }
                int loyal = _c.Authority.Players.First(p => p != poss);
                _c.SelectSeat(poss); Settle(); yield return new WaitForSecondsRealtime(1.2f); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                for (float w = 0f; (Screen.DebugAbductionOpen || _c.Ui.CinematicPlaying) && w < 8f; w += 0.2f) { _c.Ui.SkipCinematic(); yield return new WaitForSecondsRealtime(0.2f); }
                _c.botsForOtherSeats = false;
                Screen.DebugRevealClick(); yield return new WaitForSecondsRealtime(0.4f); Screen.DebugRevealClick(); yield return new WaitForSecondsRealtime(0.8f);
                Deck.Rules.Flow.ArcanaGame game = _c.Authority.Game;
                if (!View(poss).flow.grid.revelation || game.Duel == null) { Debug.Log("[CLIC] lot FR : graine " + seed + ", la Révélation n'est pas partie : graine suivante"); continue; }
                done = true;
                Settle(); yield return new WaitForSecondsRealtime(4.5f); // le bandeau de la Révélation
                Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(0.4f);
                // les poches, posées par l'essai : à lancer, à lancer, à boire chez le héros loyal ; à lancer, à boire, sans cible chez le révélé
                var cat = game.Run.Catalog;
                int loyalHero = View(loyal).flow.combat.myHero;
                var lh = game.Duel.Table.Hero(loyalHero);
                lh.Fioles.Clear(); foreach (string id in new[] { "vinaigre", "colle_a_hosties", "eau_benite" }) lh.Fioles.Add(cat.Fioles[id]);
                game.Duel.Rogue.Fioles.Clear(); foreach (string id in new[] { "vinaigre", "eau_benite", "encens_liquide" }) game.Duel.Rogue.Fioles.Add(cat.Fioles[id]);

                // ---- 1. la table : un héros loyal contre le révélé
                _c.SelectSeat(loyal); Settle(); yield return new WaitForSecondsRealtime(2.2f); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
                Check(!View(loyal).flow.combat.announcing && View(loyal).flow.combat.duel, "lot FR : le duel a commencé, c'est le tour de la table (graine " + seed + ", possédé " + poss + ", héros loyal " + loyal + ")");
                SendMouse(new Vector2(960f, 620f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                // la colonne de gauche dit la vie de la carte du révélé, pas sa vie d'avant le duel (retour de Loïc du 19 décembre)
                foreach (var q in View(loyal).flow.combat.foes.Where(x => x.heroPlayer >= 0))
                    Check(Screen.DebugOtherLife(q.heroPlayer) == q.hp + "/" + q.maxHp, "lot FR : chez la table, la colonne de gauche dit la vie de la carte du révélé (colonne « " + Screen.DebugOtherLife(q.heroPlayer) + " », carte " + q.hp + "/" + q.maxHp + ")");
                yield return Shot(dir + "unity_fioles_duel_table.png");
                foreach (string id in new[] { "vinaigre", "colle_a_hosties", "eau_benite" })
                    yield return FioleInDuel(loyal, id, "la table", dir + "unity_fioles_duel_table_" + id + ".png");

                // ---- 2. le révélé : la table finit son tour, il joue
                foreach (int p in _c.Authority.Players) if (p != poss && View(p).phase == "Combat" && !View(p).endedTurn) _c.SubmitAs(PlayerIntent.Of(p, IntentKind.EndTurn));
                for (float w = 0f; View(poss).flow.combat.announcing && w < 6f; w += 0.1f) yield return new WaitForSecondsRealtime(0.1f);
                _c.SelectSeat(poss); Settle(); yield return new WaitForSecondsRealtime(2.2f); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
                // la ligne « possession » du début de partie, lue la première fois que l'écran passe sur ce siège, relance la cinématique
                // et la carte « Le sort est tombé sur toi » (revue 10 : le clic sur le Vinaigre tombait dessus) : on la passe et on accepte
                for (float w = 0f; _c.Ui.CinematicPlaying && w < 8f; w += 0.2f) { _c.Ui.SkipCinematic(); yield return new WaitForSecondsRealtime(0.2f); }
                AcceptRole(poss); yield return new WaitForSecondsRealtime(0.3f);
                Check(!View(poss).flow.combat.announcing, "lot FR : c'est le tour du révélé");
                SendMouse(new Vector2(960f, 620f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                Rect rack = Screen.DebugRackRect(), cap = Screen.DebugDuelCapRect();
                Check(rack.width > 0f && (cap.width <= 0f || !cap.Overlaps(rack)), "lot FR : chez le révélé, la bandelette de consigne ne passe pas sur ses fioles (fioles " + rack + ", bandelette " + cap + ")");
                foreach (var q in View(poss).flow.combat.foes.Where(x => x.heroPlayer >= 0))
                    Check(Screen.DebugOtherLife(q.heroPlayer) == q.hp + "/" + q.maxHp, "lot FR : chez le révélé, la colonne de gauche dit la vie de l'ombre du siège " + q.heroPlayer + " (colonne « " + Screen.DebugOtherLife(q.heroPlayer) + " », carte " + q.hp + "/" + q.maxHp + ")");
                yield return Shot(dir + "unity_fioles_duel_revele.png");
                foreach (string id in new[] { "vinaigre", "eau_benite", "encens_liquide" })
                    yield return FioleInDuel(poss, id, "le révélé", dir + "unity_fioles_duel_revele_" + id + ".png");
            }
            Check(done, "lot FR : un duel de la Révélation a pu être joué");
            _c.botsForOtherSeats = bots; ArcanaAuthority.GrandMapMode = grand; Deck.Rules.Flow.ArcanaGame.BotsReveal = botsReveal;
            // ---- 3. le combat final : la table contre Melchisédech, que tient le possédé
            yield return FiolesContreMelchisedech(dir);
            _c.botsForOtherSeats = bots; ArcanaAuthority.GrandMapMode = grand;
            _c.SelectSeat(me);
        }

        // ------------------------------------------------------------------ lot RV : la revue des demandes de Loïc depuis la bêta 7
        // « -deck-click-lots RV » : chaque demande du 18 décembre au soir et du 19, vérifiée dans le jeu, une ligne « RV n : … » par demande.
        // Le jeu tourne comme chez un joueur : grande carte, les trois yeux de Melchisédech.

        /// <summary>Toutes les chaînes d'un objet et de ce qu'il contient (champs publics), avec leur chemin : pour y chercher un mot interdit.</summary>
        private static void Strings(object o, string path, List<KeyValuePair<string, string>> acc, int depth, HashSet<object> seen)
        {
            if (o == null || depth > 7 || acc.Count > 60000) return;
            if (o is string str) { acc.Add(new KeyValuePair<string, string>(path, str)); return; }
            System.Type t = o.GetType();
            if (t.IsPrimitive || t.IsEnum || o is System.Delegate) return;
            if (!t.IsValueType) { if (!seen.Add(o)) return; }
            if (o is System.Collections.IDictionary dict) { foreach (System.Collections.DictionaryEntry kv in dict) Strings(kv.Value, path + "[" + kv.Key + "]", acc, depth + 1, seen); return; }
            if (o is System.Collections.IEnumerable list) { int i = 0; foreach (object x in list) Strings(x, path + "[" + (i++) + "]", acc, depth + 1, seen); return; }
            if (t.Namespace == null || !t.Namespace.StartsWith("Deck")) return;
            foreach (System.Reflection.FieldInfo fi in t.GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
                Strings(fi.GetValue(o), path + "." + fi.Name, acc, depth + 1, seen);
        }

        private static List<string> Mentions(object o, string root, string word)
        {
            var acc = new List<KeyValuePair<string, string>>();
            Strings(o, root, acc, 0, new HashSet<object>());
            return acc.Where(kv => kv.Value.IndexOf(word, System.StringComparison.OrdinalIgnoreCase) >= 0)
                      .Select(kv => kv.Key + " : « " + (kv.Value.Length > 90 ? kv.Value.Substring(0, 90) + "…" : kv.Value) + " »").ToList();
        }

        private List<string> OnScreen(string word) => FindObjectsByType<TMPro.TMP_Text>(FindObjectsSortMode.None)
            .Where(t => t.isActiveAndEnabled && t.text != null && t.text.IndexOf(word, System.StringComparison.OrdinalIgnoreCase) >= 0)
            .Select(t => t.text.Length > 80 ? t.text.Substring(0, 80) + "…" : t.text).Distinct().ToList();

        private float _rvWhite, _rvJump; private int _rvFrames; private readonly List<string> _rvDime = new List<string>();

        /// <summary>Une image de la fenêtre du jeu : la part de points presque blancs, et le saut de clarté depuis l'image d'avant.</summary>
        private IEnumerator RvFrame(string shotIfWhite)
        {
            yield return new WaitForEndOfFrame();
            Texture2D t = ScreenCapture.CaptureScreenshotAsTexture();
            int w = t.width, h = t.height, n = 0, white = 0; float lum = 0f;
            for (int y = 12; y < h; y += 24)
                for (int x = 12; x < w; x += 24)
                {
                    Color c = t.GetPixel(x, y);
                    if (Mathf.Min(c.r, Mathf.Min(c.g, c.b)) >= 0.93f) white++;
                    lum += 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b; n++;
                }
            float frac = white / (float)Mathf.Max(1, n), mean = lum / Mathf.Max(1, n);
            if (_rvFrames > 0) _rvJump = Mathf.Max(_rvJump, mean - _rvLast);
            _rvLast = mean; _rvFrames++;
            if (frac > _rvWhite) { _rvWhite = frac; if (frac >= 0.3f && shotIfWhite != null) SaveBytes(Path.Combine(_dir, shotIfWhite), t.EncodeToPNG()); }
            Destroy(t);
        }
        private float _rvLast;

        /// <summary>Une erreur dans une partie de la revue s'écrit et n'arrête que cette partie.</summary>
        private IEnumerator RvSafe(string name, IEnumerator part)
        {
            var stack = new Stack<IEnumerator>();
            stack.Push(part);
            while (stack.Count > 0)
            {
                object cur = null; bool moved;
                try { moved = stack.Peek().MoveNext(); if (moved) cur = stack.Peek().Current; }
                catch (System.Exception e) { Check(false, "RV : « " + name + " » va au bout (erreur : " + e.GetType().Name + " : " + e.Message + ")"); Debug.Log("[CLIC] RV : " + e); yield break; }
                if (!moved) { stack.Pop(); continue; }
                if (cur is IEnumerator inner) { stack.Push(inner); continue; }
                yield return cur;
            }
        }

        private void RvKeepUp(bool weakFoes)
        {
            var g = _c.Authority.Game;
            if (g == null || g.Combat == null || g.Combat.Over) return;
            foreach (var h in g.Combat.Heroes) if (h.Hp > 0) h.Hp = h.MaxHp;
            if (weakFoes && !g.Final) foreach (var foe in g.Combat.Foes) if (foe.Hp > 0) foe.Hp = 1;
        }

        private IEnumerator LotRevue(int me)
        {
            const string dir = "../revue/";
            bool bots = _c.botsForOtherSeats, grand = ArcanaAuthority.GrandMapMode, eyes = ArcanaAuthority.EyesMode, full = _c.fullGame, park = _parkPointer;
            ArcanaAuthority.GrandMapMode = true; ArcanaAuthority.EyesMode = true; _parkPointer = true;
            // le lot RV joue avec les réglages du vrai jeu (étages à 50 % de mystères, Longue-Vue, Péage, complots d'abord)
            bool oldFloors = ArcanaAuthority.OldFloors; int lv = Deck.Rules.Flow.ArcanaGame.LongueVueOdds, to = Deck.Rules.Flow.ArcanaGame.TollOdds, tf = Deck.Rules.Flow.ArcanaGame.TollPerFloor, cp = Deck.Rules.Flow.ArcanaGame.ComplotPercent;
            ArcanaAuthority.OldFloors = false; Deck.Rules.Flow.ArcanaGame.LongueVueOdds = 8; Deck.Rules.Flow.ArcanaGame.TollOdds = 8; Deck.Rules.Flow.ArcanaGame.TollPerFloor = 1; Deck.Rules.Flow.ArcanaGame.ComplotPercent = 75;
            yield return RvSafe("combat, flashs, Dîme, récompense", RvCombat(me, dir));
            yield return RvSafe("énergie 0/4", RvEnergie(me, dir));
            yield return RvSafe("Diable au dernier étage", RvDiable(me, dir));
            yield return RvSafe("Melchisedec tenu par le possédé", RvBoss(dir));
            _c.botsForOtherSeats = bots; ArcanaAuthority.GrandMapMode = grand; ArcanaAuthority.EyesMode = eyes; _c.fullGame = full; _parkPointer = park;
            ArcanaAuthority.OldFloors = oldFloors; Deck.Rules.Flow.ArcanaGame.LongueVueOdds = lv; Deck.Rules.Flow.ArcanaGame.TollOdds = to; Deck.Rules.Flow.ArcanaGame.TollPerFloor = tf; Deck.Rules.Flow.ArcanaGame.ComplotPercent = cp;
            FilmPlayer.Stop();
            _c.NewGame(11); _c.SelectSeat(me);
        }

        private IEnumerator RvCombat(int me, string dir)
        {
            _c.botsForOtherSeats = false;
            _c.NewGame(3);
            foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
            bool ok = _c.AdvanceUntil(me, v => v.over || (v.phase == "Combat" && !v.endedTurn && v.hand.Count > 0), 4000) && !View(me).over;
            if (!ok) { Check(false, "RV : une partie arrive à un combat"); yield break; }
            _c.SelectSeat(me);
            yield return SkipFilms(); Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(1.2f);
            var game = _c.Authority.Game;
            Check(game.Opt.Eyes && game.Opt.Grid, "RV : la partie tourne comme chez un joueur (grande carte " + game.Opt.Grid + ", trois yeux " + game.Opt.Eyes + ")");
            // RV 13. « j'ai l'impression de toujours voir les mêmes events », « il n'y a pas les événements conspirationnistes […] je veux vraiment les voir »
            var complotsAbsents = Deck.Rules.Flow.ArcanaGame.ComplotIds.Where(id => !game.Cat.Events.ContainsKey(id)).ToList();
            Check(game.Opt.Map != null && game.Opt.Map.FloorEventPercent == 50 && Deck.Rules.Flow.ArcanaGame.ComplotPercent == 75 && complotsAbsents.Count == 0,
                "RV 13 : les étages ont 50 % de mystères, et trois mystères ordinaires sur quatre tirent un des " + Deck.Rules.Flow.ArcanaGame.ComplotIds.Length + " complots (mystères " + (game.Opt.Map != null ? game.Opt.Map.FloorEventPercent : -1) + " %, complots d'abord " + Deck.Rules.Flow.ArcanaGame.ComplotPercent + " %, absents du catalogue : " + complotsAbsents.Count + ")");

            // RV 4. « ça parle de la dime, il faut retirer toutes les mentions à ça dans le jeu » : le lexique, « Comment jouer », la collection, ma vue
            var codex = Mentions(game.Codex(), "collection", "dîme");
            var view = Mentions(View(me).flow, "vue", "dîme");
            var events = Mentions(game.Cat.Events, "événements", "dîme");
            Check(codex.Count == 0, "RV 4 : aucune mention de la Dîme dans la collection, le lexique et « Comment jouer » (" + codex.Count + (codex.Count > 0 ? " : " + string.Join(" | ", codex.Take(4)) : "") + ")");
            Check(view.Count == 0, "RV 4 : aucune mention de la Dîme dans ce que je vois en combat (" + view.Count + (view.Count > 0 ? " : " + string.Join(" | ", view.Take(4)) : "") + ")");
            Check(events.Count == 0, "RV 4 : aucune mention de la Dîme dans les textes des événements de cette partie (" + events.Count + (events.Count > 0 ? " : " + string.Join(" | ", events.Take(6)) : "") + ")");
            _rvDime.Clear(); _rvDime.AddRange(OnScreen("dîme"));

            // RV 1. « les flashs c'est vraiment chiant » (demandé quatre fois) : une vingtaine de secondes de combat, image par image
            Check(!Juice.Flashes, "RV 1 : l'éclair plein écran est éteint (Juice.Flashes " + Juice.Flashes + ")");
            _rvWhite = 0f; _rvJump = 0f; _rvFrames = 0;
            int top0 = Screen.DebugTopResync, oth0 = Screen.DebugOthersResync;
            _c.botsForOtherSeats = true;
            float t0 = Time.realtimeSinceStartup, nextStep = 0f;
            while (Time.realtimeSinceStartup - t0 < 24f && View(me).phase == "Combat" && !View(me).over)
            {
                float at = Time.realtimeSinceStartup - t0;
                if (at >= nextStep) { RvKeepUp(false); _c.StepMine(); nextStep = at + 0.7f; foreach (string d in OnScreen("dîme")) if (!_rvDime.Contains(d)) _rvDime.Add(d); }
                yield return RvFrame(dir + "unity_revue_image_la_plus_blanche.png");
            }
            Check(_rvFrames > 60 && _rvWhite < 0.5f, "RV 1 : aucun flash blanc plein écran pendant " + _rvFrames + " images de combat (au pire " + (100f * _rvWhite).ToString("0") + " % de l'écran presque blanc, plus grand saut de clarté " + (100f * _rvJump).ToString("0") + " %)");
            // RV 3. « il y a un problème sur les points de vie affichés » : la vie du haut et la colonne de gauche suivent les cartes
            Debug.Log("[CLIC] RV 3 : pendant ce combat, le filet a rattrapé la barre du haut " + (Screen.DebugTopResync - top0) + " fois et la colonne des autres " + (Screen.DebugOthersResync - oth0) + " fois (lignes « [VIE] »)");
            if (View(me).phase == "Combat" && !View(me).over)
            {
                var cb = View(me).flow.combat;
                var mine = cb.heroes.FirstOrDefault(h => h.id == cb.myHero);
                yield return new WaitForSecondsRealtime(2.5f); Settle();
                cb = View(me).flow.combat; mine = cb.heroes.FirstOrDefault(h => h.id == cb.myHero);
                if (mine != null) Check(Screen.DebugTopHp == Screen.DebugShownHp(mine.id, mine.hp), "RV 3 : la vie du haut est celle écrite sous ma carte (" + Screen.DebugTopHp + " en haut, " + Screen.DebugShownHp(mine.id, mine.hp) + " sous la carte)");
                foreach (var h in cb.heroes.Where(x => x.player != me))
                    Check(Screen.DebugOtherLife(h.player) == Screen.DebugShownHp(h.id, h.hp) + "/" + h.maxHp, "RV 3 : dans la colonne de gauche, le siège " + h.player + " a la vie écrite sous sa carte (colonne « " + Screen.DebugOtherLife(h.player) + " », carte " + Screen.DebugShownHp(h.id, h.hp) + "/" + h.maxHp + ")");
                yield return Shot(dir + "unity_revue_combat_vie.png");
            }
            // RV 2. « mets un choix d'une carte parmi 3 », « seulement le choix du début entre les 3 valises » : la récompense du premier combat
            _c.botsForOtherSeats = false;
            bool rew = _c.AdvanceUntil(me, v => { RvKeepUp(true); return v.over || (v.hasFlow && v.flow.phase == (int)Deck.Rules.Flow.FlowPhase.Reward && v.flow.reward != null && !v.flow.reward.done && v.flow.reward.packs.Count > 0); }, 6000) && !View(me).over;
            if (!rew) { Check(false, "RV 2 : le combat se gagne et la récompense s'ouvre"); yield break; }
            _c.SelectSeat(me); Settle(); yield return new WaitForSecondsRealtime(4.5f); Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
            var rwd = View(me).flow.reward;
            Check(rwd.packSize == 1 && rwd.packs.Count == 3 && rwd.packs.All(k => k.cards.Count == 1), "RV 2 : après le premier combat, une carte à choisir parmi 3, pas de paquets (" + rwd.packs.Count + " choix de " + rwd.packSize + " carte)");
            foreach (string d in OnScreen("dîme")) if (!_rvDime.Contains(d)) _rvDime.Add(d);
            yield return Shot(dir + "unity_revue_recompense.png");
            Check(_rvDime.Count == 0, "RV 4 : aucun texte à l'écran ne parle de la Dîme pendant ce combat et sa récompense (" + _rvDime.Count + (_rvDime.Count > 0 ? " : " + string.Join(" | ", _rvDime.Take(4)) : "") + ")");
        }

        private IEnumerator RvEnergie(int me, string dir)
        {
            // RV 5. « le diable par la queue […] quand tu as tout dépensé ça met 0/3 au lieu de 0/4 »
            _c.botsForOtherSeats = false;
            _c.NewGame(3);
            foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
            var game = _c.Authority.Game;
            bool before = _c.AdvanceUntil(me, v => v.hasFlow && v.flow.phase != (int)Deck.Rules.Flow.FlowPhase.Bag, 2000);
            bool got = game.Run.GiveRelic(me, Deck.Rules.Arcana.ArcanaRelics.TrophyId);
            bool ok = _c.AdvanceUntil(me, v => v.over || (v.phase == "Combat" && !v.endedTurn && v.hand.Count > 0), 4000) && !View(me).over;
            if (!before || !got || !ok) { Check(false, "RV 5 : un combat avec Le Diable par la Queue (relique donnée " + got + ", combat " + ok + ")"); yield break; }
            _c.SelectSeat(me);
            yield return SkipFilms(); Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(1.2f);
            int max = View(me).maxEnergy;
            string full = Screen.DebugEnergyText != null ? Screen.DebugEnergyText.text : "?";
            Check(max == 4 && full == View(me).energy + "/4", "RV 5 : avec Le Diable par la Queue, l'énergie se lit sur 4 au début du tour (« " + full + " », maximum " + max + ")");
            string spent = "";
            for (int i = 0; i < 12 && View(me).phase == "Combat" && !View(me).endedTurn && View(me).energy > 0; i++) { RvKeepUp(false); _c.StepMine(); Settle(); yield return new WaitForSecondsRealtime(0.5f); }
            yield return new WaitForSecondsRealtime(0.8f); Settle();
            spent = Screen.DebugEnergyText != null ? Screen.DebugEnergyText.text : "?";
            if (View(me).phase == "Combat" && View(me).energy == 0 && !View(me).endedTurn)
            {
                Check(spent == "0/4", "RV 5 : tout dépensé, l'énergie s'écrit 0/4 (« " + spent + " »)");
                yield return Shot(dir + "unity_revue_energie_0_sur_4.png");
            }
            else Check(spent.EndsWith("/4"), "RV 5 : après mes cartes, l'énergie se lit toujours sur 4 (« " + spent + " », il m'en reste " + View(me).energy + ")");
        }

        private IEnumerator RvDiable(int me, string dir)
        {
            // RV 6. « le diable doit apparaître à tous les étages au Carole Hotel » : le dernier étage aussi
            _c.botsForOtherSeats = false;
            bool at = false;
            foreach (int seed in new[] { 47, 3, 11, 21 })
            {
                _c.NewGame(seed);
                foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                at = _c.AdvanceUntil(me, v => { RvKeepUp(true); return v.over || (v.hasFlow && v.flow.grid != null && v.flow.grid.on && v.flow.grid.floors > 1 && v.flow.grid.floor >= v.flow.grid.floors - 1 && v.phase != "Combat" && v.flow.phase != (int)Deck.Rules.Flow.FlowPhase.Reward); }, 30000) && !View(me).over;
                Debug.Log("[CLIC] RV 6 : graine " + seed + (at ? " : au dernier étage (étage " + (View(me).flow.grid.floor + 1) + " sur " + View(me).flow.grid.floors + ")" : " : la partie n'arrive pas au dernier étage"));
                if (at) break;
            }
            if (!at) { Check(false, "RV 6 : une partie arrive au dernier étage"); yield break; }
            var game = _c.Authority.Game;
            FilmPlayer.Stop(); _c.Ui.SkipCinematic();
            game.ForceHotel();
            int poss = game.Run.Possessed;
            int seat = me != poss ? me : _c.Authority.Players.First(p => p != poss);
            _c.SelectSeat(seat); Settle();
            yield return SkipFilms(); yield return new WaitForSecondsRealtime(3f); Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(0.5f);
            var fl = View(seat).flow;
            bool last = fl.grid != null && fl.grid.floor >= fl.grid.floors - 1;
            Check(last && fl.hotel != null && fl.hotel.devil != null && fl.hotel.devil.open, "RV 6 : au Carole Hotel du dernier étage, le Diable passe la tête par la porte 145 (dernier étage " + last + ", porte ouverte " + (fl.hotel != null && fl.hotel.devil != null && fl.hotel.devil.open) + ")");
            Check(Screen.DebugDevilHall, "RV 6 : la porte 145 est dessinée dans le hall du dernier étage");
            foreach (string d in OnScreen("dîme")) Check(false, "RV 4 : l'hôtel ne parle pas de la Dîme (« " + d + " »)");
            yield return Shot(dir + "unity_revue_diable_dernier_etage.png");
            // RV 11. « au Carole Hotel, je veux que tu passes à 15 tirs de manchot sur la machine à sous »
            var slot = fl.hotel != null ? fl.hotel.slot : null;
            Check(slot != null && slot.open && slot.pullsLeft == 15 && slot.pullsMax == 15, "RV 11 : le Manchot donne 15 tirages par passage (" + (slot != null ? slot.pullsLeft + " sur " + slot.pullsMax : "pas de machine") + ")");
            // RV 12. « je veux que l'argent qu'on puisse se donner au Carole Hotel soit donné immédiatement »
            int giver = _c.Authority.Players.First(p => p != seat);
            game.Run.Party[giver].Gold = 200;
            int g0 = game.Run.Party[seat].Gold;
            _c.Authority.Submit(PlayerIntent.Flow(giver, Deck.Rules.Flow.IntentKind.Envelope, seat, 1));
            _c.SelectSeat(seat); Settle(); yield return new WaitForSecondsRealtime(0.6f);
            int g1 = View(seat).flow.gold;
            Check(game.Run.Party[seat].Gold == g0 + 50 && g1 == g0 + 50 && TextOn(g1.ToString()),
                "RV 12 : une enveloppe de 50 pièces arrive tout de suite dans la bourse de celui qui la reçoit, et son écran le montre (" + g0 + " → " + g1 + ", reçu à ce passage " + View(seat).flow.hotel.envelope.received + ")");
            yield return Shot(dir + "unity_revue_enveloppe_recue.png");
        }

        private IEnumerator RvBoss(string dir)
        {
            // RV 7 à 10. Le possédé tient Melchisédech : plus de carte face cachée, la bulle de Salem, les Roues, le col du Serpent, sa vie du haut
            ArcanaAuthority.GrandMapMode = false; _c.fullGame = false;
            bool ready = false; int poss = -1; string cls = "";
            int[] seeds = Enumerable.Range(1, 40).ToArray();
            // d'abord une graine où le possédé est le Serpent (son col), sinon la première qui arrive au combat final
            for (int pass = 0; pass < 2 && !ready; pass++)
                foreach (int seed in seeds)
                {
                    FilmPlayer.Stop();
                    _c.botsForOtherSeats = false;
                    _c.NewGame(seed);
                    foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                    poss = _c.Authority.Players.FirstOrDefault(p => View(p).flow.possessed);
                    cls = ArcanaAuthority.ToArcana(View(poss).flow.classId);
                    if (pass == 0 && cls != "serpent") continue;
                    ready = _c.AdvanceUntil(poss, v => { RvKeepUp(true); return v.over || (_c.Authority.Game.Final && v.phase == "Combat" && v.hasFlow && v.flow.combat != null && v.flow.combat.iAmBoss && v.flow.combat.bossHand.Count > 0); }, 12000)
                            && !View(poss).over && _c.Authority.Game.Final;
                    Debug.Log("[CLIC] RV : combat final, graine " + seed + ", possédé " + cls + (ready ? " : il tient Melchisedec" : " : pas de combat final"));
                    if (ready) break;
                    if (pass == 0 && seed > 24) break;
                }
            if (!ready) { Check(false, "RV 7 : une partie arrive au combat final"); yield break; }
            _c.SelectSeat(poss);
            for (float w = 0f; w < 3f; w += 0.2f) { if (FilmPlayer.Playing) FilmPlayer.Skip(); else if (_c.Ui.CinematicPlaying) _c.Ui.SkipCinematic(); yield return new WaitForSecondsRealtime(0.2f); }
            for (float w = 0f; (FilmPlayer.Playing || _c.Ui.CinematicPlaying) && w < 8f; w += 0.2f) { if (FilmPlayer.Playing) FilmPlayer.Skip(); else _c.Ui.SkipCinematic(); yield return new WaitForSecondsRealtime(0.2f); }
            Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(2f); Settle();
            var cb = View(poss).flow.combat;
            // RV 7. « sous melchisedec ça me propose encore de cacher mes cartes, je veux pas de ça »
            var hidden = OnScreen("face cachée");
            Check(hidden.Count == 0, "RV 7 : en tenant Melchisedec, rien ne propose de poser une carte face cachée (" + hidden.Count + (hidden.Count > 0 ? " : " + string.Join(" | ", hidden.Take(3)) : "") + ")");
            // RV 8. « au boss final ça parle de carte en face cachée dans les conseils de Salem »
            SalemGuide.Tip tip = SalemGuide.Get("melchisedech");
            Check(tip != null && tip.text.IndexOf("cach", System.StringComparison.OrdinalIgnoreCase) < 0, "RV 8 : la bulle de Salem au combat final ne parle plus de carte cachée (« " + (tip != null ? tip.text : "absente") + " »)");
            var salemAll = SalemGuide.Tips.Where(t => t.text != null && t.text.IndexOf("face cachée", System.StringComparison.OrdinalIgnoreCase) >= 0).Select(t => t.key).ToList();
            Debug.Log("[CLIC] RV 8 : bulles de Salem qui parlent encore de « face cachée » : " + (salemAll.Count == 0 ? "aucune" : string.Join(", ", salemAll)));
            // RV 9. « quand j'ai joué les roues du trône, je n'ai pas vu l'animation des roues »
            string wheel = Deck.Rules.Flow.FlowContent.BossStrikeOf("roues");
            Check(wheel == "roue" && Resources.Load<Texture2D>("Strikes/coup_" + wheel) != null, "RV 9 : les Roues du Trône ont leur planche de coup (« coup_" + wheel + " », dessin chargé " + (Resources.Load<Texture2D>("Strikes/coup_" + wheel) != null) + ")");
            // RV 3 (suite). la vie du haut du possédé est celle de la carte de Melchisédech qu'il tient
            var boss = cb.foes.FirstOrDefault(q => q.playedBySomeone);
            string topText = boss != null ? Screen.DebugTopHp + "/" + boss.maxHp : "?";
            Check(boss != null && Screen.DebugTopHp == Screen.DebugShownHp(boss.id, boss.hp), "RV 3 : en tenant Melchisedec, la vie du haut est celle de sa carte (" + topText + " en haut, " + (boss != null ? boss.hp + "/" + boss.maxHp : "?") + " sur la carte)");
            // RV 10. « le serpent est décentré au niveau du col » : la carte à regarder
            Debug.Log("[CLIC] RV 10 : Melchisedec porté par " + cls + " (capture unity_revue_melchisedech_" + cls + ".png)");
            yield return Shot(dir + "unity_revue_melchisedech_" + cls + ".png");
            foreach (string d in OnScreen("dîme")) Check(false, "RV 4 : le combat final ne parle pas de la Dîme (« " + d + " »)");
        }

        /// <summary>Lot FR, suite : au combat final, un héros loyal lance ses fioles sur Melchisédech (vrais clics).</summary>
        private IEnumerator FiolesContreMelchisedech(string dir)
        {
            bool full = _c.fullGame;
            _c.fullGame = false; ArcanaAuthority.GrandMapMode = false;
            bool ready = false; int loyal = -1;
            foreach (int seed in new[] { 5, 11, 13, 21 })
            {
                FilmPlayer.Stop();
                _c.NewGame(seed);
                foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                int poss = _c.Authority.Players.FirstOrDefault(p => View(p).flow.possessed);
                loyal = _c.Authority.Players.First(p => p != poss);
                // les héros restent debout ; avant le combat final les anges n'ont qu'un PV (on y arrive vite), Melchisédech garde les siens
                ready = _c.AdvanceUntil(loyal, v =>
                {
                    var g = _c.Authority.Game;
                    if (g != null && g.Combat != null && !g.Combat.Over)
                    {
                        foreach (var h in g.Combat.Heroes) if (h.Hp > 0) h.Hp = h.MaxHp;
                        if (!g.Final) foreach (var foe in g.Combat.Foes) if (foe.Hp > 0) foe.Hp = 1;
                    }
                    return v.over || (g != null && g.Final && v.phase == "Combat" && !v.endedTurn && v.hand.Count > 0 && v.hasFlow && v.flow.combat != null && !v.flow.combat.announcing);
                }, 12000) && !View(loyal).over && _c.Authority.Game.Final;
                Debug.Log("[CLIC] lot FR : combat final, graine " + seed + (ready ? " : c'est le tour de la table" : " : pas de combat final"));
                if (ready) break;
            }
            if (!ready) { Check(false, "lot FR : une partie arrive au combat final"); _c.fullGame = full; yield break; }
            _c.botsForOtherSeats = false;
            _c.SelectSeat(loyal);
            // le film de la fusion ou la cinématique : passés par le code, la scène est à l'écran
            for (float w = 0f; w < 3f; w += 0.2f) { if (FilmPlayer.Playing) FilmPlayer.Skip(); else if (_c.Ui.CinematicPlaying) _c.Ui.SkipCinematic(); yield return new WaitForSecondsRealtime(0.2f); }
            for (float w = 0f; (FilmPlayer.Playing || _c.Ui.CinematicPlaying) && w < 8f; w += 0.2f) { if (FilmPlayer.Playing) FilmPlayer.Skip(); else _c.Ui.SkipCinematic(); yield return new WaitForSecondsRealtime(0.2f); }
            Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(1.5f);
            Deck.Rules.Flow.ArcanaGame game = _c.Authority.Game;
            var cat = game.Run.Catalog;
            var hu = game.Combat.Hero(View(loyal).flow.combat.myHero);
            if (hu == null) { Check(false, "lot FR : le héros loyal est au combat final"); _c.fullGame = full; yield break; }
            hu.Fioles.Clear(); foreach (string id in new[] { "vinaigre", "colle_a_hosties", "eau_benite" }) hu.Fioles.Add(cat.Fioles[id]);
            _c.SelectSeat(loyal); Settle(); yield return new WaitForSecondsRealtime(1.2f); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
            var cb = View(loyal).flow.combat;
            Check(game.Final && !cb.announcing && cb.foes.Any(x => x.alive), "lot FR : combat final, c'est le tour de la table face à " + string.Join(", ", cb.foes.Where(x => x.alive).Select(x => x.name + " (" + x.id + ")")));
            SendMouse(new Vector2(960f, 620f), false, false); yield return new WaitForSecondsRealtime(0.3f);
            yield return Shot(dir + "unity_fioles_final_table.png");
            foreach (string id in new[] { "vinaigre", "colle_a_hosties", "eau_benite" })
                yield return FioleInDuel(loyal, id, "la table contre Melchisedec", dir + "unity_fioles_final_" + id + ".png");
            _c.fullGame = full;
        }

        /// <summary>Lot FR : le siège affiché clique sa fiole « id » puis sa cible (le premier ennemi, ou lui-même), pour de vrai.</summary>
        private IEnumerator FioleInDuel(int seat, string id, string who, string shot)
        {
            AcceptRole(seat);
            var cb = View(seat).flow.combat;
            var mine = cb.heroes.Where(h => h.player == seat).SelectMany(h => h.fioles).ToList();
            var fv = mine.FirstOrDefault(q => q.id == id);
            if (fv == null || !fv.usable) { Check(false, "lot FR : " + who + " a la fiole « " + id + " » utilisable (poches : " + string.Join(", ", mine.Select(q => q.id + (q.usable ? "" : " éteinte"))) + ")"); yield break; }
            Vector2 fp = Screen.DebugFiolePos(fv.slot);
            if (fp.x < 0f) { Check(false, "lot FR : la fiole « " + id + " » de " + who + " pend à l'écran"); yield break; }
            yield return Move(fp); yield return new WaitForSecondsRealtime(0.4f);
            string underFiole = HitsAt(fp);
            yield return Click(fp); yield return new WaitForSecondsRealtime(0.35f);
            int tgt = fv.aim == 1 ? cb.foes.Where(x => x.alive).Select(x => x.id).DefaultIfEmpty(-1).First() : fv.aim == 2 ? cb.myHero : -1;
            int hp0 = tgt >= 0 && fv.aim == 1 ? cb.foes.First(x => x.id == tgt).hp : 0;
            if (fv.aim != 0)
            {
                Check(Screen.DebugFioleAiming, "lot FR : " + who + ", clic sur « " + fv.name + " » : le choix de la cible s'ouvre (« " + Screen.DebugFiolePromptText + " » ; sous le clic : " + underFiole + ")");
                Vector2 up = Screen.DebugUnitPos(tgt), uc = Screen.DebugUnitCenter(tgt);
                yield return Move(up); yield return new WaitForSecondsRealtime(0.3f);
                yield return Shot(shot);
                string underUnit = HitsAt(up);
                yield return Click(up);
                Debug.Log("[CLIC] lot FR : " + who + " vise l'unité " + tgt + " à " + up + " (place de repos " + uc + ") ; sous le clic : " + underUnit);
            }
            yield return new WaitForSecondsRealtime(0.9f);
            var after = View(seat).flow.combat;
            bool gone = !after.heroes.Where(h => h.player == seat).SelectMany(h => h.fioles).Any(q => q.id == id);
            string effect = fv.aim == 1 && after.foes.Any(x => x.id == tgt) ? " ; PV de la cible " + hp0 + " → " + after.foes.First(x => x.id == tgt).hp : "";
            Check(gone && !Screen.DebugFioleAiming, "lot FR : " + who + " utilise « " + fv.name + " »" + (fv.aim == 1 ? " sur son adversaire" : fv.aim == 2 ? " sur lui-même" : "") + " (partie " + gone + effect + ")");
            if (id == "vinaigre" && fv.aim == 1 && after.foes.Any(x => x.id == tgt))
                Check(after.foes.First(x => x.id == tgt).hp < hp0 || after.foes.First(x => x.id == tgt).armor > 0, "lot FR : le Vinaigre de " + who + " fait mal à sa cible (" + hp0 + " → " + after.foes.First(x => x.id == tgt).hp + ")");
            Screen.DebugDismissNotice();
            yield return new WaitForSecondsRealtime(0.8f);
        }

        private IEnumerator LotTrophee(int me)
        {
            const string dir = "../trophee/";
            bool full = _c.fullGame, bots = _c.botsForOtherSeats, grand = ArcanaAuthority.GrandMapMode, botsReveal = Deck.Rules.Flow.ArcanaGame.BotsReveal;
            string launchCls = GameLaunch.ClassId;
            ArcanaAuthority.GrandMapMode = true;
            Deck.Rules.Flow.ArcanaGame.BotsReveal = false;
            Check(Resources.Load<Texture2D>("Relics/diable_par_la_queue") != null, "lot TR : le dessin du trophée se charge");
            bool seen = false;
            for (int seed = 1; seed <= 30 && !seen; seed++)
            {
                _c.NewGame(seed);
                foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                int poss = _c.Authority.Players.FirstOrDefault(p => View(p).flow.possessed);
                bool can = _c.AdvanceUntil(poss, v => v.over || (v.phase == "Combat" && !v.endedTurn && v.hand.Count > 0 && v.hasFlow && v.flow.grid != null && v.flow.grid.canReveal), 8000) && !View(poss).over;
                if (!can) { Debug.Log("[CLIC] lot TR : graine " + seed + ", pas de Révélation possible (démasqué avant, ou partie finie) : graine suivante"); continue; }
                int loyal = _c.Authority.Players.First(p => p != poss);
                _c.SelectSeat(poss); Settle(); yield return new WaitForSecondsRealtime(1.2f); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                for (float w = 0f; (Screen.DebugAbductionOpen || _c.Ui.CinematicPlaying) && w < 8f; w += 0.2f) { _c.Ui.SkipCinematic(); yield return new WaitForSecondsRealtime(0.2f); }

                // 1) l'enjeu, dit au possédé avant qu'il clique : la bulle du bouton, puis celle de Salem
                string stake = Screen.RevealTipText();
                Check(stake.Contains("Le Diable par la Queue") && stake.Contains("+1 énergie à chaque tour") && stake.Contains("jeu du premier jour") && stake.Contains("ton propre deck"),
                    "lot TR : la bulle de SE RÉVÉLER dit l'enjeu, et qu'il combat avec son propre deck (« " + stake + " »)");
                // le duel du 12 décembre : la réserve de PV qu'il aurait est écrite sur le bouton
                int pool = View(poss).flow.grid.revealPool;
                Check(pool > 1000, "lot TR : le révélé part avec plus de 1000 PV (" + pool + ") (Loïc, 19 décembre)");
                Check(pool > 0 && Screen.DebugRevealPool == pool && Screen.DebugRevealLabel.Contains(pool + " PV"), "lot TR : le bouton dit la réserve de PV du révélé (« " + Screen.DebugRevealLabel + " », réserve " + pool + ")");
                Vector2 rp = Screen.DebugTargetStage("reveal");
                if (rp.x > -900f)
                {
                    yield return Move(rp); yield return new WaitForSecondsRealtime(0.7f);
                    // une scène du pas ou une cinématique qui finit retient les bulles un instant : on laisse 4 s, et l'état est écrit si rien ne vient
                    for (float w = 0f; Screen.DebugTipBoxes == 0 && w < 4f; w += 0.25f) yield return new WaitForSecondsRealtime(0.25f);
                    Check(Screen.DebugTipBoxes > 0 && Screen.DebugTipLastText == stake, "lot TR : la bulle s'ouvre au survol du bouton SE RÉVÉLER (" + Screen.DebugTipBoxes + " bulle ; " + Screen.DebugTipState + ")");
                    yield return Shot(dir + "unity_bulle_se_reveler.png");
                    SendMouse(new Vector2(1880f, 600f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                }
                else Check(false, "lot TR : le bouton SE RÉVÉLER est à l'écran du possédé (graine " + seed + ")");
                yield return GuideOverlay("possede_reveler", "reveler_trophee");

                // 2) il se révèle : le duel (12 décembre), chacun son écran de héros. Puis la table gagne : le révélé est mis à 1 PV.
                Screen.DebugDemonSheet = "";
                // le duel se joue à la main ici (les coups des deux camps sont vérifiés et capturés) : pas de robots pour les autres sièges
                bool duelBots = _c.botsForOtherSeats;
                _c.botsForOtherSeats = false;
                Screen.DebugRevealClick(); yield return new WaitForSecondsRealtime(0.4f); Screen.DebugRevealClick(); yield return new WaitForSecondsRealtime(0.8f);
                if (!View(poss).flow.grid.revelation) { _c.botsForOtherSeats = duelBots; Check(false, "lot TR : le possédé se révèle (graine " + seed + ")"); continue; }
                Deck.Rules.Flow.ArcanaGame game = _c.Authority.Game;
                Settle(); yield return new WaitForSecondsRealtime(4.5f); // le bandeau de la Révélation
                Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(0.4f);
                {
                    Deck.Rules.Flow.CombatV dc = View(poss).flow.combat;
                    var loyalClasses = View(poss).flow.seats.Where(x => x.player != poss).Select(x => (x.classId ?? "").ToLowerInvariant()).OrderBy(x => x).ToList();
                    var shades = Screen.DebugShadeCards.Split(',').Where(x => x.Length > 0).OrderBy(x => x).ToList();
                    Check(dc.duel && !dc.final && !dc.iAmBoss && dc.duelRogue == poss, "lot TR : le révélé joue un duel avec son écran de héros (duel " + dc.duel + ", final " + dc.final + ", iAmBoss " + dc.iAmBoss + ")");
                    Check(shades.SequenceEqual(loyalClasses), "lot TR : chez le révélé, chaque ombre porte la carte de son héros (" + string.Join(",", shades) + " ; attendu " + string.Join(",", loyalClasses) + ")");
                    Check(dc.announcing && Screen.DebugDuelPanel.StartsWith("LA TABLE"), "lot TR : chez le révélé, pendant le tour de la table, le panneau le dit (« " + Screen.DebugDuelPanel + " », tour de la table " + dc.announcing + ")");
                    Check(Screen.DebugDemonSheet.Contains("_demon"), "lot TR : sa propre carte prend sa forme démoniaque (« " + Screen.DebugDemonSheet + " »)");
                    // retour de Loïc du 13 décembre : chez lui, il se tient à droite (comme Melchisédech au combat final), les ombres à gauche
                    string sides = Screen.DebugUnitSides();
                    Check(Screen.DebugRogueRight && DuelSidesOk(sides, true, loyalClasses.Count), "lot TR : chez le révélé, sa carte est à droite et les ombres des " + loyalClasses.Count + " autres à gauche (« " + sides + " »)");
                    yield return Shot(dir + "unity_duel_vu_du_revele.png");
                    // un héros loyal frappe son corps : chez lui, l'ombre de ce héros fait son pas et le coup de sa carte se dessine
                    // (planche des coups des héros, venue de la gauche), plus un coup de la Main du Paradis
                    int hits0 = Screen.DebugDuelHits, mir0 = Screen.DebugHitsMirrored, angels0 = Screen.DebugAngelActs, rev0 = Screen.DebugRevealedHits;
                    if (DuelAttack(loyal, out string loyalCard))
                    {
                        for (float w = 0f; Screen.DebugDuelHits == hits0 && w < 5f; w += 0.05f) yield return new WaitForSecondsRealtime(0.05f);
                        // en temps réel : compté en images, l'attente finissait avant l'impact quand le jeu hors écran tourne très vite
                        // (13 décembre : captures sans coup dessiné, PV encore pleins)
                        { float t0 = Time.realtimeSinceStartup; while (Screen.DebugNow < Screen.DebugDuelHitAt + 0.03f && Time.realtimeSinceStartup - t0 < 6f) yield return null; }
                        Check(Screen.DebugDuelHits > hits0 && Screen.DebugHitsMirrored == mir0 && Screen.DebugAngelActs == angels0,
                            "lot TR : chez le révélé, le coup d'une ombre est un coup de héros, celui de la carte jouée (« " + Screen.DebugDuelLastHit + " », " + loyalCard + "), venu de la gauche, sans coup de la Main");
                        // les coups du révélé (18 décembre) ne sont qu'à lui : l'ombre d'un héros loyal garde le coup ordinaire de sa carte
                        Check(Screen.DebugRevealedHits == rev0, "lot TR : chez le révélé, le coup d'une ombre reste un coup de héros ordinaire (planches du révélé posées : " + (Screen.DebugRevealedHits - rev0) + ")");
                        yield return Shot(dir + "unity_duel_coup_sur_le_revele.png");
                        yield return new WaitForSecondsRealtime(1.2f);
                    }
                    else Check(false, "lot TR : un héros loyal a une attaque à jouer sur le corps du révélé (tour de la table " + View(poss).flow.combat.announcing + ")");
                }
                Screen.DebugDemonSheet = "";
                _c.SelectSeat(loyal); Settle(); yield return new WaitForSecondsRealtime(0.8f);
                Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
                {
                    Deck.Rules.Flow.CombatV lc = View(loyal).flow.combat;
                    Check(lc.duel && lc.foes.Count == 1 && lc.foes[0].foeId == Deck.Rules.Arcana.ArcanaDuel.BodyFoe && Screen.DebugDemonSheet.Contains("_demon"),
                        "lot TR : la table voit un seul ennemi, le révélé sous sa forme démoniaque (" + lc.foes.Count + " ennemi, « " + Screen.DebugDemonSheet + " »)");
                    string tsides = Screen.DebugUnitSides();
                    Check(!Screen.DebugRogueRight && DuelSidesOk(tsides, false, 0), "lot TR : chez la table, le révélé est à droite et les héros à gauche (« " + tsides + " »)");
                    yield return Shot(dir + "unity_duel_vu_de_la_table.png");
                    // la table finit son tour, le révélé joue une attaque : chez la table, son corps fait son pas et le coup de sa carte
                    // tombe sur un héros, la planche retournée (il frappe depuis la droite)
                    foreach (int p in _c.Authority.Players) if (p != poss && View(p).phase == "Combat" && !View(p).endedTurn) _c.SubmitAs(PlayerIntent.Of(p, IntentKind.EndTurn));
                    for (float w = 0f; View(poss).flow.combat.announcing && w < 4f; w += 0.1f) yield return new WaitForSecondsRealtime(0.1f);
                    yield return new WaitForSecondsRealtime(1.5f);
                    int th0 = Screen.DebugDuelHits, tm0 = Screen.DebugHitsMirrored, ta0 = Screen.DebugAngelActs, tr0 = Screen.DebugRevealedHits;
                    string rogueClass = (View(poss).flow.classId ?? "").ToLowerInvariant();
                    if (DuelAttack(poss, out string rogueCard))
                    {
                        for (float w = 0f; Screen.DebugDuelHits == th0 && w < 5f; w += 0.05f) yield return new WaitForSecondsRealtime(0.05f);
                        // en temps réel : compté en images, l'attente finissait avant l'impact quand le jeu hors écran tourne très vite
                        // (13 décembre : captures sans coup dessiné, PV encore pleins)
                        { float t0 = Time.realtimeSinceStartup; while (Screen.DebugNow < Screen.DebugDuelHitAt + 0.03f && Time.realtimeSinceStartup - t0 < 6f) yield return null; }
                        Check(Screen.DebugDuelHits > th0 && Screen.DebugHitsMirrored > tm0 && Screen.DebugAngelActs == ta0,
                            "lot TR : chez la table, le coup du révélé est celui de sa carte (« " + Screen.DebugDuelLastHit + " », " + rogueCard + "), retourné : il vient de la droite, sans coup de la Main");
                        // demande de Loïc du 18 décembre : en mode révélé, chaque héros frappe avec un coup à lui, plus gros (planche touche_revele_<classe>_…)
                        Check(Screen.DebugRevealedHits > tr0 && Screen.DebugLastRevealedHit.StartsWith(rogueClass + "_"),
                            "lot TR : chez la table, le coup du révélé est un coup démoniaque de son héros (« " + Screen.DebugLastRevealedHit + " », " + rogueClass + ", " + (Screen.DebugRevealedHits - tr0) + " planche)");
                        yield return Shot(dir + "unity_duel_coup_du_revele.png");
                        yield return new WaitForSecondsRealtime(1.2f);
                    }
                    else Check(false, "lot TR : le révélé a une attaque à jouer sur la table (tour " + (View(poss).flow.combat.announcing ? "de la table" : "à lui") + ")");
                    // les douze coups du révélé, un à un, sur un héros de la table : l'élan, l'impact, ce qui reste sur la carte
                    foreach (string n in Deck.Rules.Flow.FlowContent.RevealedHitNames)
                    {
                        int e0 = Screen.DebugRevealedHits;
                        float t = Screen.DebugPlayRevealedHit(n, 14);
                        Check(t > 0f && Screen.DebugRevealedHits == e0 + 1, "lot TR : la planche du révélé « " + n + " » se joue sur un héros");
                        if (t <= 0f) continue;
                        float r0 = Time.realtimeSinceStartup;
                        while (Screen.DebugNow < t - 0.14f && Time.realtimeSinceStartup - r0 < 3f) yield return null;
                        yield return Shot(dir + "unity_revele_" + n + "_1_elan.png", false);
                        while (Screen.DebugNow < t + 0.01f && Time.realtimeSinceStartup - r0 < 3f) yield return null;
                        yield return Shot(dir + "unity_revele_" + n + "_2_impact.png", false);
                        while (Screen.DebugNow < t + 0.3f && Time.realtimeSinceStartup - r0 < 3f) yield return null;
                        yield return Shot(dir + "unity_revele_" + n + "_3_apres.png", false);
                        yield return new WaitForSecondsRealtime(1.0f);
                    }
                }
                _c.botsForOtherSeats = duelBots;
                // la table gagne : le révélé tombe à 1 PV (son corps suit), le premier coup le fait tomber
                if (game.Duel != null && game.Duel.Rogue != null) { game.Duel.Rogue.Hp = 1; game.Duel.Sync(); }
                else if (game.Combat != null && game.Combat.Boss != null && game.Combat.Boss.Unit != null) game.Combat.Boss.Unit.Hp = 1;
                Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                int before = Screen.DebugTrophies;
                _c.AdvanceUntil(loyal, v => v.over || !(v.hasFlow && v.flow.grid != null && v.flow.grid.revelation), 8000);
                yield return null;
                if (View(loyal).over) { Debug.Log("[CLIC] lot TR : graine " + seed + ", la table a perdu la Révélation malgré tout : graine suivante"); continue; }
                seen = true;
                int winners = _c.Authority.Players.Count() - 1;
                // la chute du révélé se voit d'abord (WaitsForFinale) : le trophée s'ouvre quand elle est finie
                for (float w = 0f; Screen.DebugTrophies == before && w < 9f; w += 0.05f) yield return new WaitForSecondsRealtime(0.05f);
                Check(Screen.DebugTrophies == before + 1 && Screen.TrophyOpen, "lot TR : le possédé révélé est vaincu, la scène du trophée s'ouvre (graine " + seed + ", scènes " + (Screen.DebugTrophies - before) + ")");
                Check(!_c.Ui.CinematicPlaying, "lot TR : la cinématique du nouvel hôte attend la fin du trophée");
                for (float w = 0f; Screen.TrophyOpen && Screen.DebugTrophyAge < 2.0f && w < 6f; w += 0.05f) yield return new WaitForSecondsRealtime(0.05f);
                yield return Shot(dir + "unity_trophee_1_relique.png", false);
                for (float w = 0f; Screen.TrophyOpen && Screen.DebugTrophyAge < 4.2f && w < 6f; w += 0.05f) yield return new WaitForSecondsRealtime(0.05f);
                Check(Screen.TrophyOpen && !_c.Ui.CinematicPlaying, "lot TR : à quatre secondes, la scène est encore là, seule à l'écran");
                yield return Shot(dir + "unity_trophee_2_vainqueurs.png", false);
                Check(Screen.DebugTrophyName == "Le Diable par la Queue" && Screen.DebugTrophyText.Contains("énergie") && Screen.DebugTrophyWinners == winners,
                    "lot TR : la scène dit le nom, l'effet, et montre les " + winners + " vainqueurs (« " + Screen.DebugTrophyName + " », « " + Screen.DebugTrophyText + " », " + Screen.DebugTrophyWinners + ")");
                Check(Screen.DebugTrophyLine.StartsWith("Gagné sur ") && !Screen.DebugTrophyLine.Contains("sur toi"), "lot TR : un vainqueur lit sur qui il l'a gagné (« " + Screen.DebugTrophyLine + " »)");
                for (float w = 0f; Screen.TrophyOpen && w < 6f; w += 0.2f) yield return new WaitForSecondsRealtime(0.2f);
                Check(!Screen.TrophyOpen, "lot TR : la scène se referme seule");

                // 3) une chose à la fois : la page « La Révélation » s'ouvre quand le trophée s'efface, et la cinématique du nouvel hôte attend qu'elle
                //    soit lue. Elle dit le trophée ; chacun des vainqueurs le porte, le vaincu non
                yield return new WaitForSecondsRealtime(0.8f);
                Deck.Rules.Flow.FlowView fv = View(loyal).flow;
                Check(Screen.DebugNoticeOpen && !_c.Ui.CinematicPlaying, "lot TR : la page « La Révélation » se lit avant la cinématique du nouvel hôte");
                Check(fv.notice != null && fv.notice.lines.Any(l => l.Contains("Le Diable par la Queue")), "lot TR : l'avis « La Révélation » dit le trophée");
                yield return Shot(dir + "unity_trophee_3_avis.png");
                Check(fv.seats.All(s => (s.player != poss) == s.relics.Any(r => r.trophy)), "lot TR : chaque vainqueur porte le trophée, le vaincu non");
                Screen.DebugDismissNotice();
                bool cinema = false;
                for (float w = 0f; w < 2f && !cinema; w += 0.1f) { cinema = _c.Ui.CinematicPlaying; yield return new WaitForSecondsRealtime(0.1f); }
                Check(cinema, "lot TR : la cinématique du nouvel hôte passe une fois la page lue");
                for (float w = 0f; _c.Ui.CinematicPlaying && w < 15f; w += 0.2f) { _c.Ui.SkipCinematic(); yield return new WaitForSecondsRealtime(0.2f); }
                foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                Screen.DebugCloseMemory();
                yield return new WaitForSecondsRealtime(0.6f);
                Check(Screen.DebugTrophyMarks > 0, "lot TR : la petite couronne est dessinée sur les pastilles (" + Screen.DebugTrophyMarks + ")");
                Vector2 pill = Screen.DebugTrophyPillMine;
                if (pill.x < -900f) pill = Screen.DebugTrophyPillOther;
                if (pill.x > -900f)
                {
                    yield return Move(pill); yield return new WaitForSecondsRealtime(0.7f);
                    Check(Screen.DebugTipBoxes > 0 && Screen.DebugTipLastTitle == "Le Diable par la Queue" && Screen.DebugTipLastText.Contains("ne se gagne que d'une façon"),
                        "lot TR : la bulle de la pastille dit l'effet et la seule façon de la gagner (« " + Screen.DebugTipLastText + " »)");
                    yield return Shot(dir + "unity_trophee_4_pastille.png");
                    SendMouse(new Vector2(1880f, 600f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                }
                else Check(false, "lot TR : une pastille du trophée est à l'écran après la Révélation");

                // 4) au combat suivant : la relique est sur la barre du haut et dans la colonne des autres, et elle donne son énergie
                if (_c.AdvanceUntil(loyal, v => v.over || (v.phase == "Combat" && !v.endedTurn && v.hand.Count > 0 && v.hasFlow && v.flow.grid != null && !v.flow.grid.revelation), 4000) && !View(loyal).over)
                {
                    foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                    Settle(); yield return new WaitForSecondsRealtime(1.2f); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                    for (float w = 0f; (Screen.DebugAbductionOpen || _c.Ui.CinematicPlaying || Screen.TrophyOpen) && w < 8f; w += 0.2f) { _c.Ui.SkipCinematic(); yield return new WaitForSecondsRealtime(0.2f); }
                    for (float w = 0f; Screen.DebugOmenOpen && w < 8f; w += 0.2f) yield return new WaitForSecondsRealtime(0.2f); // la gueule d'un sabotage retient le combat : aucune bulle dessous
                    Vector2 mine = Screen.DebugTrophyPillMine, other = Screen.DebugTrophyPillOther;
                    Check(mine.x > -900f && other.x > -900f, "lot TR : au combat suivant, ma pastille et celle d'un autre portent la couronne (" + mine + ", " + other + ")");
                    if (other.x > -900f)
                    {
                        yield return Move(other); yield return new WaitForSecondsRealtime(0.7f);
                        Check(Screen.DebugTipBoxes > 0 && Screen.DebugTipLastTitle == "Le Diable par la Queue", "lot TR : la bulle s'ouvre aussi sur la pastille d'un autre (« " + Screen.DebugTipLastTitle + " »)");
                    }
                    yield return Shot(dir + "unity_trophee_5_combat.png");
                    SendMouse(new Vector2(1880f, 600f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                }
                else Debug.Log("[CLIC] lot TR : pas de combat après la Révélation sur la graine " + seed + " (partie finie)");

                // 5) vu par le vaincu : la même scène lui dit qu'il n'a rien ; un clic la passe
                _c.SelectSeat(poss); Settle(); yield return new WaitForSecondsRealtime(0.8f); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                for (float w = 0f; _c.Ui.CinematicPlaying && w < 8f; w += 0.2f) { _c.Ui.SkipCinematic(); yield return new WaitForSecondsRealtime(0.2f); }
                Check(View(poss).flow.seats.First(s => s.player == poss).relics.All(r => !r.trophy), "lot TR : le vaincu ne porte pas le trophée");
                // la gueule d'un sabotage attend derrière : l'horloge du combat, celle du trophée, doit avancer quand même (26 décembre : les deux s'attendaient)
                Screen.DebugOmen();
                Screen.DebugTrophy(poss);
                for (float w = 0f; Screen.TrophyOpen && Screen.DebugTrophyAge < 4.2f && w < 6f; w += 0.05f) yield return new WaitForSecondsRealtime(0.05f);
                Check(Screen.TrophyOpen && Screen.DebugTrophyAge >= 4.2f, "lot TR : la scène avance même quand la gueule d'un sabotage attend derrière (" + Screen.DebugTrophyAge.ToString("0.0") + " s)");
                Check(Screen.TrophyOpen && Screen.DebugTrophyLine.Contains("Gagné sur toi") && Screen.DebugTrophyLine.Contains("Toi, rien"), "lot TR : le vaincu lit qu'il n'a rien (« " + Screen.DebugTrophyLine + " »)");
                yield return Shot(dir + "unity_trophee_6_vaincu.png", false);
                yield return Click(new Vector2(960f, 1010f));
                yield return new WaitForSecondsRealtime(1.0f);
                Check(!Screen.TrophyOpen, "lot TR : un clic passe la scène");
                for (float w = 0f; Screen.DebugOmenOpen && w < 8f; w += 0.2f) yield return new WaitForSecondsRealtime(0.2f);
                float fightClock = Screen.DebugNow;
                yield return new WaitForSecondsRealtime(0.3f);
                Check(!Screen.DebugOmenOpen && Screen.DebugNow > fightClock, "lot TR : la gueule passe ensuite, puis le combat repart");

                // 6) la Collection : les reliques des coffres en grille, le trophée à part tout en bas, avec la façon de le gagner
                Screen.OpenCollection(7);
                yield return new WaitForSecondsRealtime(0.8f);
                // les reliques des Pages du Livre (20 décembre) sont dans la grille aussi, fermées tant que la page ne l'est pas
                int relicsAll = Deck.Rules.Flow.ArcanaGame.CodexOf().relics.Count;
                Check(Screen.CollectionOpen && Screen.DebugCollectionTrophies == 1 && Screen.DebugCollectionCards == relicsAll,
                    "lot TR : Collection, onglet des reliques : " + (relicsAll - 1) + " en grille et le trophée à part (" + Screen.DebugCollectionCards + " en tout, " + Screen.DebugCollectionTrophies + " trophée)");
                Check(Screen.DebugCollectionTrophyHow.Contains("ne se gagne que d'une façon"), "lot TR : la Collection dit comment on le gagne (« " + Screen.DebugCollectionTrophyHow + " »)");
                yield return Shot(dir + "unity_collection_reliques_haut.png");
                Screen.DebugCollectionWheel(99999f);
                yield return new WaitForSecondsRealtime(0.4f);
                yield return Shot(dir + "unity_collection_trophee.png");
                Screen.CloseCollection();
                yield return new WaitForSecondsRealtime(0.4f);
            }
            Check(seen, "lot TR : une Révélation vaincue a été jouée jusqu'au trophée");
            _c.SelectSeat(me);
            ArcanaAuthority.GrandMapMode = grand;
            Deck.Rules.Flow.ArcanaGame.BotsReveal = botsReveal;
            GameLaunch.ClassId = launchCls;
            _c.fullGame = full; _c.botsForOtherSeats = bots;
            _c.NewGame(11);
        }

        /// <summary>
        /// Lot A (avec « -deck-films ») : le film de la Délivrance. Un tribunal qui condamne le possédé, un tribunal qui condamne un innocent
        /// (pas de film), puis un Jugement qui désigne le possédé. Le film part une fois, sans bruitage, avec du son ; le compte rendu est là
        /// après ; la cinématique de possession du nouvel hôte vient une fois qu'il est lu.
        /// </summary>
        private IEnumerator LotDelivrance(int me)
        {
            bool bots = _c.botsForOtherSeats;
            if (!FilmPlayer.Enabled) { Check(false, "lot A : lancer avec « -deck-films »"); yield break; }
            string guideSaved = SalemGuide.Enabled ? SalemGuide.DebugSaveState() : null;
            if (guideSaved != null) SalemGuide.Restart();
            // 1 et 2. Le tribunal : la première graine dont la partie de robots arrive au vote du tribunal
            int seed = -1;
            foreach (int s in new[] { 3, 5, 11, 13, 21, 29, 34, 42, 7, 9, 17, 19 })
            {
                _c.NewGame(s);
                if (_c.AdvanceUntil(me, v => v.hasFlow && v.flow.phase == 5 && v.flow.tribunal.myVote == -2)) { seed = s; break; }
            }
            Debug.Log("[CLIC] lot A : graine " + seed + " (la première qui arrive au vote du tribunal)");
            if (seed < 0) { Check(false, "lot A : une partie arrive au vote du tribunal"); yield break; }
            // le tribunal juste, rejoué sur d'autres graines tant que le nouvel hôte n'est pas mon siège (sa cinématique vue de chez lui) ; puis un innocent
            var seeds = new List<int> { seed };
            foreach (int s in new[] { 5, 11, 13, 21, 29, 34, 42, 7 }) if (s != seed) seeds.Add(s);
            DeliveranceHostSeen = false;
            for (int pass = 0; pass < 6; pass++)
            {
                bool guilty = pass < 5;
                if (guilty && pass > 0 && DeliveranceHostSeen) continue;
                if (pass > 0)
                {
                    _c.NewGame(guilty ? seeds[pass] : seed);
                    if (!_c.AdvanceUntil(me, v => v.hasFlow && v.flow.phase == 5 && v.flow.tribunal.myVote == -2)) { Debug.Log("[CLIC] lot A : la graine " + (guilty ? seeds[pass] : seed) + " n'arrive pas au tribunal"); continue; }
                }
                foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                for (float w = 0f; _c.Ui.CinematicPlaying && w < 15f; w += 0.2f) { _c.Ui.SkipCinematic(); yield return new WaitForSecondsRealtime(0.2f); }
                Settle(); yield return new WaitForSecondsRealtime(0.8f);
                int poss = _c.Authority.Players.FirstOrDefault(p => View(p).isTraitor);
                int innocent = _c.Authority.Players.First(p => p != poss);
                int target = guilty ? poss : innocent;
                yield return DeliveranceVote(me, poss, guilty, "tribunal", "Le tribunal", () =>
                {
                    VoteAll(me, Deck.Rules.Flow.IntentKind.Accuse, p => p == target ? _c.Authority.Players.First(q => q != p) : target);
                });
            }
            // 3. Le Jugement : désigné à patte levée par toute la table
            _c.NewGame(43);
            _c.botsForOtherSeats = false;
            foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
            _c.AdvanceUntil(me, v => v.hasFlow && v.flow.phase != (int)Deck.Rules.Flow.FlowPhase.Bag && v.phase != "Combat", 2000);
            for (float w = 0f; _c.Ui.CinematicPlaying && w < 15f; w += 0.2f) { _c.Ui.SkipCinematic(); yield return new WaitForSecondsRealtime(0.2f); }
            _c.Authority.Game.ForceEvent("jugement");
            _c.SelectSeat(me);
            Settle(); yield return new WaitForSecondsRealtime(1.2f); Settle();
            int possJ = _c.Authority.Players.FirstOrDefault(p => View(p).isTraitor);
            yield return DeliveranceVote(me, possJ, true, "jugement", "Le Jugement", () =>
            {
                VoteAll(me, Deck.Rules.Flow.IntentKind.VoteEvent, p => p == possJ ? _c.Authority.Players.First(q => q != p) : possJ);
            });
            if (guideSaved != null) SalemGuide.DebugRestoreState(guideSaved);
            _c.botsForOtherSeats = bots;
        }

        /// <summary>Chaque siège vote à son tour (le siège courant parle seul) ; le mien en dernier, pour que le verdict tombe sous mes yeux.</summary>
        private void VoteAll(int me, Deck.Rules.Flow.IntentKind kind, System.Func<int, int> pick)
        {
            bool bots = _c.botsForOtherSeats; _c.botsForOtherSeats = false;
            foreach (int p in _c.Authority.Players.Where(p => p != me).Concat(new[] { me })) { _c.SelectSeat(p); _c.Submit(PlayerIntent.Flow(p, kind, pick(p), -1, -1)); }
            _c.SelectSeat(me); _c.botsForOtherSeats = bots;
        }

        private IEnumerator DeliveranceVote(int me, int poss, bool guilty, string where, string title, System.Action vote)
        {
            int films0 = _c.Ui.DebugDeliveranceFilms, sfx0 = Sfx.Played;
            string cls = View(poss).flow.classId;
            Debug.Log("[CLIC] lot A : " + where + ", possédé siège " + poss + " (" + cls + "), " + (guilty ? "la table le désigne" : "la table désigne un innocent"));
            vote();
            float t0 = Time.realtimeSinceStartup;
            while (!FilmPlayer.Playing && Time.realtimeSinceStartup - t0 < 4f) yield return null;
            if (!guilty)
            {
                yield return new WaitForSecondsRealtime(2f);
                Check(_c.Ui.DebugDeliveranceFilms == films0 && !FilmPlayer.Current.StartsWith("delivrance_"), "Délivrance (" + where + ") : un innocent condamné, pas de film (« " + FilmPlayer.Current + " »)");
                yield return Shot("../animations/unity_delivrance_" + where + "_innocent.png");
                yield break;
            }
            sfx0 = Sfx.Played; // les bruitages comptent à partir du film (le verdict a sa cloche juste avant)
            Check(_c.Ui.DebugDeliveranceFilms == films0 + 1 && _c.Ui.DebugDeliveranceFilm.StartsWith("delivrance_") && _c.Ui.DebugDeliveranceFilm.EndsWith("_" + cls),
                "Délivrance (" + where + ") : le film part une fois (« " + _c.Ui.DebugDeliveranceFilm + " », " + (_c.Ui.DebugDeliveranceFilms - films0) + " film(s), dernier lancé « " + FilmPlayer.LastStarted + " »)");
            yield return new WaitForSecondsRealtime(2.5f);
            float lvl = Mathf.Max(Ears.OutputLevel(), Ears.RecentPeak);
            // le film est sur sa propre toile par-dessus tout : la caméra de l'interface ne le voit pas, on prend la fenêtre entière
            yield return new WaitForEndOfFrame();
            { Texture2D tex = ScreenCapture.CaptureScreenshotAsTexture(); SaveBytes(Path.Combine(_dir, "../animations/unity_delivrance_" + where + "_film.png"), tex.EncodeToPNG()); Destroy(tex); }
            Debug.Log("[CLIC] lot A : film « " + FilmPlayer.Current + " » à l'écran, " + where);
            Check(lvl > 0.0003f, "Délivrance (" + where + ") : le film a du son (niveau de sortie " + lvl.ToString("0.0000") + ")");
            for (float w = 0f; FilmPlayer.Playing && w < 30f; w += 0.1f) yield return new WaitForSecondsRealtime(0.1f);
            int sfxDuring = Sfx.Played - sfx0;
            Check(sfxDuring == 0, "Délivrance (" + where + ") : aucun bruitage pendant le film (" + sfxDuring + ")");
            // une chose à la fois : le compte rendu se lit d'abord, la cinématique du nouvel hôte attend qu'on le referme
            int host = _c.Authority.Players.FirstOrDefault(p => View(p).isTraitor);
            bool early = false;
            for (float w = 0f; w < 1.2f; w += 0.1f) { early |= _c.Ui.CinematicPlaying; yield return new WaitForSecondsRealtime(0.1f); }
            Check(Screen.DebugNoticeOpen && !early, "Délivrance (" + where + ") : le compte rendu se lit après le film, avant la cinématique du nouvel hôte");
            yield return Shot("../animations/unity_delivrance_" + where + "_apres" + (host == me ? "_hote" : "") + ".png");
            string all = string.Join(" ", FindObjectsByType<TMPro.TMP_Text>(FindObjectsSortMode.None).Where(t => t.isActiveAndEnabled).Select(t => t.text));
            Check(all.IndexOf(title, System.StringComparison.OrdinalIgnoreCase) >= 0, "Délivrance (" + where + ") : le compte rendu « " + title + " » est là après le film (écran " + Screen.DebugClueScreen + ")");
            Screen.DebugDismissNotice();
            bool cinema = false;
            for (float w = 0f; w < 4f && !cinema; w += 0.1f) { cinema = _c.Ui.CinematicPlaying; yield return new WaitForSecondsRealtime(0.1f); }
            // toute la table la voit (« est entré en toi » ou « dans une autre âme ») : si le nouvel hôte était seul à la regarder, les autres liraient
            // qu'on n'attend plus que lui, et sauraient qui c'est (26 décembre)
            Debug.Log("[CLIC] lot A : après le compte rendu, nouvel hôte siège " + host + ", cinématique de possession " + (cinema ? "vue" : "pas vue") + " sur l'écran du siège " + _c.Seat + (host == me ? "" : " (il n'est pas le nouvel hôte)"));
            Check(cinema, "Délivrance (" + where + ") : la cinématique de possession vient une fois le compte rendu lu" + (host == me ? " (chez le nouvel hôte)" : " (un loyal la voit aussi)"));
            if (cinema) { yield return new WaitForSecondsRealtime(1f); yield return Shot("../animations/unity_delivrance_" + where + "_possession" + (host == me ? "_hote" : "") + ".png"); }
            for (float w = 0f; _c.Ui.CinematicPlaying && w < 15f; w += 0.2f) yield return new WaitForSecondsRealtime(0.2f);
            yield return new WaitForSecondsRealtime(0.8f);
            if (host == me && SalemGuide.Enabled)
            {
                // Salem attend « j'accepte » : aucune bulle sous l'écran « le sort est tombé sur toi », la bulle revient après
                Debug.Log("[CLIC] lot A : écran du rôle, bulle de Salem « " + Screen.DebugGuideKey + " », en attente : " + Screen.DebugGuidePending + ", Salem attend : " + Screen.GuideWait);
                Check(Screen.DebugGuideKey == "", "Délivrance (" + where + ") : pas de bulle de Salem sous l'écran du rôle (« " + Screen.DebugGuideKey + " »)");
                _c.Ui.MarkRevealSeen(host); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                for (float w = 0f; Screen.DebugGuideKey == "" && w < 4f; w += 0.1f) yield return new WaitForSecondsRealtime(0.1f);
                Debug.Log("[CLIC] lot A : après « j'accepte », bulle de Salem « " + Screen.DebugGuideKey + " » (en attente : " + Screen.DebugGuidePending + ")");
                Check(Screen.DebugGuideKey != "" || !Screen.DebugGuidePending, "Délivrance (" + where + ") : la bulle de Salem revient après « j'accepte »");
                yield return new WaitForSecondsRealtime(0.6f);
                yield return Shot("../animations/unity_delivrance_" + where + "_salem_apres_accepte.png");
            }
            if (host == me) DeliveranceHostSeen = true;
            _c.Ui.MarkRevealSeen(host); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
        }
        private bool DeliveranceHostSeen;

        /// <summary>
        /// Lot G (avec « -deck-films ») : le film de la défaite. La table tombe avant le combat final (film vu en entier), le possédé gagne le
        /// combat final (film passé au clic), la table tombe sur la grande carte (film passé à Échap) ; puis une victoire, qui joue le film de fin.
        /// À chaque fois : un seul film, avant le bandeau ; ni jingle, ni musique du jeu, ni bruitage dessous ; l'écran de fin se lit après.
        /// </summary>
        private IEnumerator LotDefaite(int me)
        {
            if (!FilmPlayer.Enabled) { Check(false, "lot G : lancer avec « -deck-films »"); yield break; }
            bool full = _c.fullGame;
            _c.fullGame = false;
            yield return EndFilm(me, "avant_final", new[] { 3, 5, 11 }, false, true, 0);
            yield return EndFilm(me, "combat_final", new[] { 5, 11, 13, 21 }, true, true, 1);
            Deck.Authority.ArcanaAuthority.GrandMapMode = true;
            yield return EndFilm(me, "grande_carte", new[] { 31, 7, 12 }, false, true, 2);
            Deck.Authority.ArcanaAuthority.GrandMapMode = false;
            yield return EndFilm(me, "victoire", new[] { 11, 13, 21, 5 }, true, false, 1);
            _c.fullGame = full;
            _c.NewGame(11);
        }

        /// <summary>Les héros restent debout jusqu'au combat voulu, puis la table (lose) ou le boss (!lose) n'a plus qu'un PV à chaque geste.</summary>
        private bool Tilt(bool atFinal, bool kill, bool lose)
        {
            var g = _c.Authority.Game;
            if (g == null || g.Combat == null || g.Combat.Over) return false;
            bool here = kill && g.Final == atFinal;
            foreach (var h in g.Combat.Heroes)
                if (h.Hp > 0) { h.Hp = here && lose ? 1 : h.MaxHp; if (here && lose) h.Armor = 0; }
            foreach (var foe in g.Combat.Foes)
                if (foe.Hp > 0) { if (here && lose) foe.Hp = foe.MaxHp; else foe.Hp = 1; }
            return false;
        }

        private bool TextOn(string s) => FindObjectsByType<TMPro.TMP_Text>(FindObjectsSortMode.None)
            .Any(t => t.isActiveAndEnabled && t.text != null && t.text.IndexOf(s, System.StringComparison.OrdinalIgnoreCase) >= 0);

        private IEnumerator WindowShot(string file)
        {
            yield return new WaitForEndOfFrame();
            Texture2D tex = ScreenCapture.CaptureScreenshotAsTexture();
            SaveBytes(Path.Combine(_dir, file), tex.EncodeToPNG()); Destroy(tex);
        }

        /// <summary>Une fin de partie et son film. way : 0 vu en entier, 1 passé au clic tenu deux secondes, 2 passé à Échap tenu.</summary>
        private IEnumerator EndFilm(int me, string where, int[] seeds, bool atFinal, bool lose, int way)
        {
            string tag = (lose ? "Défaite (" : "Fin (") + where + ")", prefix = lose ? "defaite_" : "fin_", head = lose ? "MELCHISEDEC L'EMPORTE" : "LES RESTES L'EMPORTENT";
            bool ready = false;
            foreach (int seed in seeds)
            {
                FilmPlayer.Stop();
                _c.NewGame(seed);
                foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                ready = _c.AdvanceUntil(me, v => { Tilt(atFinal, false, lose); return v.phase == "Combat" && !v.over && _c.Authority.Game.Final == atFinal; }, 12000) && !View(me).over;
                Debug.Log("[CLIC] lot G : " + where + ", graine " + seed + (ready ? " : au combat" : " : pas de combat voulu"));
                if (ready) break;
            }
            if (!ready) { Check(false, tag + " : une partie arrive au combat voulu"); yield break; }
            // le film de la fusion, la cinématique de possession : passés, la scène est à l'écran
            for (float w = 0f; w < 3f; w += 0.2f) { if (FilmPlayer.Playing) FilmPlayer.Skip(); else if (_c.Ui.CinematicPlaying) _c.Ui.SkipCinematic(); yield return new WaitForSecondsRealtime(0.2f); }
            for (float w = 0f; (FilmPlayer.Playing || _c.Ui.CinematicPlaying) && w < 8f; w += 0.2f) { if (FilmPlayer.Playing) FilmPlayer.Skip(); else _c.Ui.SkipCinematic(); yield return new WaitForSecondsRealtime(0.2f); }
            Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(0.5f);

            int started0 = FilmPlayer.Started, def0 = Screen.DebugDefaiteFilms;
            bool over = _c.AdvanceUntil(me, v => { Tilt(atFinal, true, lose); return v.over; }, 12000);
            if (!over || !View(me).hasFlow) { Check(false, tag + " : la partie finit"); yield break; }
            var f = View(me).flow;
            Check((f.over.winner == "restes") == !lose, tag + " : la partie finit comme voulu (« " + f.over.winner + " », « " + f.over.title + " », possédé siège " + f.over.possessedPlayer + ", moi " + me + ")");
            string cls = Deck.Authority.ArcanaAuthority.ToArcana(f.seats.First(s => s.player == f.over.possessedPlayer).classId);
            bool headEarly = false, jingleSeen = false; float jingleVol = 0f, jingleOut = 0f;
            float t0 = Time.realtimeSinceStartup;
            while (!FilmPlayer.Playing && Time.realtimeSinceStartup - t0 < 8f) { headEarly |= TextOn(head); jingleSeen |= MusicPlayer.JinglePlaying; jingleVol = MusicPlayer.JingleVolume; jingleOut = Ears.OutputLevel(); yield return null; }
            float wait = Time.realtimeSinceStartup - t0;
            // le départ du film, image par image : le jingle en cours s'efface (pas de coupure nette), puis se tait
            if (jingleSeen)
            {
                float f0 = Time.realtimeSinceStartup, vol0 = jingleVol, prev = jingleVol, step = 0f, silentAt = -1f, frameMax = 0f, lastT = f0; int between = 0;
                var fade = new List<string> { "avant " + jingleVol.ToString("0.000") + " (sortie " + jingleOut.ToString("0.000") + ")" };
                while (Time.realtimeSinceStartup - f0 < 1f)
                {
                    float vol = MusicPlayer.JingleVolume, at = Time.realtimeSinceStartup - f0;
                    step = Mathf.Max(step, prev - vol); prev = vol; frameMax = Mathf.Max(frameMax, Time.realtimeSinceStartup - lastT); lastT = Time.realtimeSinceStartup;
                    if (vol > 0f && vol < vol0 * 0.98f) between++;
                    if (!MusicPlayer.JinglePlaying && silentAt < 0f) silentAt = at;
                    if (fade.Count < 40 && (fade.Count < 2 || at < 0.5f)) fade.Add(at.ToString("0.00") + " s " + vol.ToString("0.000") + " / " + Ears.OutputLevel().ToString("0.000"));
                    yield return null;
                }
                Debug.Log("[CLIC] lot G : " + where + ", fondu du jingle (volume / sortie) : " + string.Join(" · ", fade) + " ; image la plus longue " + frameMax.ToString("0.000") + " s");
                if (vol0 <= 0f) Debug.Log("[CLIC] lot G : " + where + ", le jingle était fini avant le film");
                else Check(between >= 4 && step < vol0 * 0.4f && silentAt >= 0f && silentAt < 0.5f, tag + " : le jingle s'efface en fondu au départ du film (" + between + " images de fondu, plus grande marche " + (100f * step / vol0).ToString("0") + " %, silence à " + silentAt.ToString("0.00") + " s)");
            }

            string film = FilmPlayer.Current;
            Check(FilmPlayer.Started == started0 + 1 && film.StartsWith(prefix) && film.EndsWith("_" + cls), tag + " : le bon film part, une fois (« " + film + " », possédé " + cls + ", " + (FilmPlayer.Started - started0) + " film(s), " + wait.ToString("0.0") + " s après le dernier coup)");
            Check(!headEarly, tag + " : pas de bandeau « " + head + " » avant le film");
            Debug.Log("[CLIC] lot G : jingle entendu avant le film : " + jingleSeen + " (dernier demandé « " + MusicPlayer.LastJingle + " »)");
            if (!FilmPlayer.Playing) yield break;

            int sfx0 = Sfx.Played, n = 0, clash = 0, banner = 0; float lvlMax = 0f, start = Time.realtimeSinceStartup, nextShot = 3f;
            var levels = new List<string>();
            float stopAt = way == 0 ? 80f : 5f;
            while (FilmPlayer.Hushing && Time.realtimeSinceStartup - start < stopAt)
            {
                yield return new WaitForSecondsRealtime(0.5f);
                if (!FilmPlayer.Hushing) break;
                n++;
                if (MusicPlayer.JinglePlaying || MusicPlayer.BedPlaying) clash++;
                if (TextOn(head)) banner++;
                float l = Ears.RecentPeak; lvlMax = Mathf.Max(lvlMax, l);
                float at = Time.realtimeSinceStartup - start;
                if (n % 8 == 0) levels.Add(at.ToString("0") + " s " + l.ToString("0.000"));
                if (at >= nextShot) { yield return WindowShot("../defaite/unity_" + where + "_film_" + at.ToString("00") + "s.png"); nextShot += 10f; }
            }
            if (way != 0)
            {
                // demande du 19 décembre : un appui bref ne passe plus rien, il faut rester appuyé deux secondes et un rond se remplit
                string how = way == 1 ? "clic" : "Échap";
                int done0 = SkipHold.Completed;
                if (way == 1) yield return Click(new Vector2(960f, 540f)); else yield return Key(UnityEngine.InputSystem.Key.Escape);
                yield return new WaitForSecondsRealtime(0.6f);
                bool shortSkips = !FilmPlayer.Hushing; float left = SkipHold.LastProgress;
                Check(!shortSkips, tag + " : un " + how + " bref ne passe pas le film");
                if (!shortSkips)
                {
                    Check(left <= 0.02f, tag + " : relâché, le rond se vide (" + left.ToString("0.00") + ")");
                    float h0 = Time.realtimeSinceStartup, ringMid = -1f;
                    if (way == 1) SendMouse(new Vector2(960f, 540f), true, false); else InputSystem.QueueStateEvent(_kb, new KeyboardState(UnityEngine.InputSystem.Key.Escape));
                    while (FilmPlayer.Hushing && Time.realtimeSinceStartup - h0 < 4f)
                    {
                        if (ringMid < 0f && Time.realtimeSinceStartup - h0 >= 1.1f) { ringMid = SkipHold.LastProgress; yield return WindowShot("../defaite/unity_" + where + "_passer_rond.png"); }
                        else yield return null;
                    }
                    float held = Time.realtimeSinceStartup - h0;
                    if (way == 1) SendMouse(new Vector2(960f, 540f), false, false); else InputSystem.QueueStateEvent(_kb, new KeyboardState());
                    yield return Frames(3);
                    Check(!FilmPlayer.Hushing && held >= SkipHold.Seconds - 0.2f && held <= SkipHold.Seconds + 0.8f && SkipHold.Completed == done0 + 1,
                        tag + " : " + how + " tenu, le film passe au bout de deux secondes (" + held.ToString("0.00") + " s, " + (SkipHold.Completed - done0) + " appui long)");
                    Check(ringMid > 0.35f && ringMid < 0.85f, tag + " : le rond se remplit pendant l'appui (à mi-chemin : " + ringMid.ToString("0.00") + ")");
                }
            }
            for (float w = 0f; FilmPlayer.Hushing && w < 2f; w += 0.05f) yield return new WaitForSecondsRealtime(0.05f);
            float took = Time.realtimeSinceStartup - start;
            Debug.Log("[CLIC] lot G : " + where + ", niveaux du film : " + string.Join(" · ", levels));
            Check(lvlMax > 0.0003f, tag + " : le film a du son (plus fort niveau " + lvlMax.ToString("0.0000") + ")");
            Check(clash == 0, tag + " : ni jingle ni musique du jeu pendant le film (" + clash + " / " + n + " mesures)");
            Check(Sfx.Played == sfx0, tag + " : aucun bruitage pendant le film (" + (Sfx.Played - sfx0) + (Sfx.Played != sfx0 ? " ; derniers joués : " + string.Join(", ", Sfx.Recent) : "") + ")");
            Check(banner == 0, tag + " : pas de bandeau dessous pendant le film (" + banner + " / " + n + ")");
            Check(!FilmPlayer.Hushing, tag + " : le film " + (way == 0 ? "va au bout" : way == 1 ? "se passe au clic tenu" : "se passe à Échap tenu") + " (" + took.ToString("0.0") + " s)");
            for (float w = 0f; FilmPlayer.Playing && w < 3f; w += 0.05f) yield return new WaitForSecondsRealtime(0.05f);
            yield return new WaitForSecondsRealtime(1f);
            Check(TextOn(head), tag + " : le bandeau « " + head + " » vient après le film");
            yield return WindowShot("../defaite/unity_" + where + "_bandeau.png");
            yield return new WaitForSecondsRealtime(2.5f);
            Debug.Log("[CLIC] lot G : musique après le film « " + MusicPlayer.CurrentKey + " », jingle " + MusicPlayer.JinglePlaying + ", niveau " + Ears.RecentPeak.ToString("0.0000"));
            Check(MusicPlayer.BedPlaying && MusicPlayer.CurrentKey == (lose ? "fin_melchisedech" : "fin_restes"), tag + " : la musique de fin reprend après le film (« " + MusicPlayer.CurrentKey + " »)");
            Screen.DebugSkipEndIntro(); yield return new WaitForSecondsRealtime(1.5f);
            yield return WindowShot("../defaite/unity_" + where + "_ecran_de_fin.png");
            var stamps = FindObjectsByType<RectTransform>(FindObjectsSortMode.None).Where(r => r.name.StartsWith("Tampon ") || r.name.StartsWith("Mot ")).Select(r => r.name).ToList();
            Check(stamps.Count == 0, tag + " : rien du combat par-dessus l'écran de fin (" + string.Join(", ", stamps) + ")");
            if (lose) Check(f.seats.Where(s => s.player != f.over.possessedPlayer).All(s => s.hp == 0), tag + " : les tombés sont à 0 PV sur l'écran de fin (" + string.Join(" · ", f.seats.Select(s => s.classId + " " + s.hp + "/" + s.maxHp)) + ")");
            Check(TextOn(f.hp + "/" + f.maxHp), tag + " : mes PV en haut sont ceux de la fin (" + f.hp + "/" + f.maxHp + ")");
            Check(FilmPlayer.Started == started0 + 1, tag + " : le film ne repart pas (" + (FilmPlayer.Started - started0) + ")");
            Check(Screen.DebugDefaiteFilms == def0 + (lose ? 1 : 0), tag + " : films de défaite comptés (" + (Screen.DebugDefaiteFilms - def0) + ")");
        }

        /// <summary>Lot Z : le décor des combats de Salem (l'écriteau « C'EST PRÊT » en haut à droite), vu d'un loyal puis du possédé.</summary>
        private IEnumerator LotSalemDecor(int me)
        {
            Deck.Authority.ArcanaAuthority.GrandMapMode = true;
            Deck.Rules.Flow.ArcanaGame.BotsReveal = false;
            bool shot = false;
            for (int seed = 41; seed < 49 && !shot; seed++)
            {
                _c.NewGame(seed);
                foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                _c.SelectSeat(me);
                bool got = _c.AdvanceUntil(me, v => v.hasFlow && v.phase == "Combat" && v.flow.chapterId == "salem" && v.flow.combat.foes.Count(f => f.hp > 0) >= 3, 40000);
                if (!got || _c.Over) { Debug.Log("[CLIC] lot Z : graine " + seed + " sans combat de Salem à 3 anges (fin " + _c.Over + ")"); continue; }
                shot = true;
                int poss = _c.Authority.Game.Run.Possessed;
                int loyal = poss == me ? (me + 1) % _c.Authority.Players.Count() : me;
                _c.SelectSeat(loyal); Settle(); yield return new WaitForSecondsRealtime(2.5f); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                SendMouse(new Vector2(960f, 1060f), false, false); yield return new WaitForSecondsRealtime(1.0f);
                Check(View(loyal).flow.combat.foes.Count(f => f.hp > 0) >= 3, "lot Z : un combat de Salem à " + View(loyal).flow.combat.foes.Count + " anges (graine " + seed + ")");
                yield return Shot("../beta3/unity_salem_ecriteau_loyal.png");
                _c.SelectSeat(poss); Settle(); yield return new WaitForSecondsRealtime(2.0f); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                SendMouse(new Vector2(960f, 1060f), false, false); yield return new WaitForSecondsRealtime(1.0f);
                Check(View(poss).flow.possessed, "lot Z : vu du possédé (siège " + poss + ")");
                yield return Shot("../beta3/unity_salem_ecriteau_possede.png");
                _c.SelectSeat(me);
            }
            if (!shot) Check(false, "lot Z : aucune partie n'a atteint un combat de Salem à 3 anges");
            Deck.Authority.ArcanaAuthority.GrandMapMode = false;
            Deck.Rules.Flow.ArcanaGame.BotsReveal = true;
            _c.NewGame(11);
        }

        private IEnumerator LotMenace(int me)
        {
            const int Move = (int)Deck.Rules.Flow.FlowPhase.GrandMap, Place = (int)Deck.Rules.Flow.FlowPhase.Place;
            bool full = _c.fullGame;
            Deck.Authority.ArcanaAuthority.GrandMapMode = true;
            Deck.Rules.Flow.ArcanaGame.BotsReveal = false;
            _c.NewGame(31);
            foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
            _c.SelectSeat(me);
            // a. la menace : le bandeau « Quelque chose d'horrible va se passer » sur la carte
            if (_c.AdvanceUntil(me, v => v.hasFlow && v.flow.phase == Move, 600))
            {
                Settle(); yield return new WaitForSecondsRealtime(1.0f); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                int o0 = Screen.DebugOmens;
                Screen.DebugOmen();
                // la gueule laisse d'abord passer la pancarte de l'étage : on attend qu'elle se montre avant de compter son temps
                float omenAt = Time.realtimeSinceStartup;
                while (!Screen.DebugOmenShown && Time.realtimeSinceStartup - omenAt < 6f) yield return null;
                yield return new WaitForSecondsRealtime(1.3f);
                Check(Screen.DebugOmens == o0 + 1 && Screen.DebugOmenOpen, "la menace passe sur la carte (« " + Screen.DebugOmenText + " »)");
                yield return Shot("../coups/unity_menace.png");
                yield return new WaitForSecondsRealtime(2.5f);
                Check(!Screen.DebugOmenOpen, "le bandeau de la menace s'en va tout seul");
            }
            // e. le Péage, g. le Tri : on avance la partie et on prend ce qui vient.
            // Depuis la décision de Loïc du 11 décembre (deck sans limite), un paquet ne fait plus rien sortir et le Tri ne s'ouvre plus
            // en partie (Balance.PackRemoveMap = 0). Son écran reste dans le jeu : ce lot le vérifie avec l'ancien réglage (2 cartes qui sortent),
            // remis à la fin (13 décembre : « ÉCHEC lot M : un Tri au clic », aucun paquet à Tri n'arrivait plus).
            var triBalance = _c.Authority.Game.Run.Catalog.Balance;
            int removeMap0 = triBalance.PackRemoveMap;
            triBalance.PackRemoveMap = 2;
            // 18 décembre : plus de paquets après les combats (Balance.PackEarly = 0) ; le Tri ne vient qu'avec un paquet : le lot en redonne
            int packEarly0 = triBalance.PackEarly;
            triBalance.PackEarly = -1;
            bool peage = false, triSmall = false, triBig = false;
            int omensSeen = Screen.DebugOmens;
            for (int guard = 0; guard < 40 && !_c.Over && !(peage && triSmall && triBig); guard++)
            {
                bool got = _c.AdvanceUntil(me, v => v.over
                    || (!peage && v.hasFlow && v.flow.phase == Place && v.flow.grid != null && v.flow.grid.placeId == "peage")
                    || (v.phase == "Reward" && v.rewardPending && v.hasFlow && v.flow.reward != null && v.flow.reward.packs.Any(p => p.sort > 0) && (!triSmall || (!triBig && v.flow.deck.Count >= 22))), 6000);
                if (!got || _c.Over) break;
                var vv = View(me);
                if (vv.hasFlow && vv.flow.phase == Place && vv.flow.grid.placeId == "peage")
                {
                    peage = true;
                    Settle(); yield return new WaitForSecondsRealtime(1.0f); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                    SendMouse(new Vector2(1500f, 760f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                    Check(Screen.DebugGridOptions == 3, "le Péage propose ses trois réponses (" + Screen.DebugGridOptions + " : " + string.Join(" · ", vv.flow.grid.options) + ")");
                    Check(Screen.DebugMapSceneId == "lieu_peage", "le Péage se joue dans son lieu, plein écran (« " + Screen.DebugMapSceneId + " »)");
                { float o0 = Time.realtimeSinceStartup; while (Screen.DebugOmenOpen && Time.realtimeSinceStartup - o0 < 5f) yield return null; }
                    yield return Shot("../coups/unity_peage.png");
                    _c.Authority.Submit(PlayerIntent.Flow(me, Deck.Rules.Flow.IntentKind.PlaceVote, 0, -1, -1)); // Se battre
                    continue;
                }
                if (vv.phase != "Reward") continue;
                // la feuille de Victoire d'abord, puis les paquets
                float t0 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t0 < 12f && Screen.DebugTargetStage("reward:0").x < -900f)
                {
                    Settle(); Screen.DebugCloseMemory(); Screen.DebugSkipEndIntro();
                    if (Screen.DebugPvShown) yield return Click(new Vector2(1835f, 950f));
                    yield return new WaitForSecondsRealtime(0.5f);
                }
                yield return new WaitForSecondsRealtime(2.0f);
                var packs = View(me).flow.reward.packs;
                int pi = packs.FindIndex(p => p.sort > 0);
                if (pi < 0 || Screen.DebugTargetStage("reward:" + pi).x < -900f) { Debug.Log("[CLIC] lot M : pas de paquet à Tri à l'écran"); _c.Authority.Submit(PlayerIntent.Flow(me, Deck.Rules.Flow.IntentKind.TakeReward, packs.Count > 0 ? packs[0].index : -1, -1, -1)); continue; }
                SendMouse(new Vector2(960f, 1060f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                { float o0 = Time.realtimeSinceStartup; while (Screen.DebugOmenOpen && Time.realtimeSinceStartup - o0 < 5f) yield return null; }
                SendMouse(new Vector2(1880f, 600f), false, false); yield return new WaitForSecondsRealtime(0.4f);
                if (!triSmall) yield return Shot("../coups/unity_paquets_tri.png");
                yield return Click(Screen.DebugTargetStage("reward:" + pi));
                yield return new WaitForSecondsRealtime(1.2f);
                Check(Screen.DebugTriOpen, "PRENDRE un paquet qui demande un Tri ouvre « LE TRI » (" + Screen.DebugTriCards + " cartes, " + Screen.DebugTriNeed + " à choisir ; « " + Screen.DebugTriLine + " »)");
                if (!Screen.DebugTriOpen) continue;
                bool big = triSmall;
                SendMouse(new Vector2(960f, 1060f), false, false); yield return new WaitForSecondsRealtime(0.4f);
                yield return Shot(big ? "../coups/unity_tri.png" : "../coups/unity_tri_petit.png");
                if (big) triBig = true; else triSmall = true;
                for (int k = 0; k < Screen.DebugTriCards && Screen.DebugTriPicked < Screen.DebugTriNeed; k++)
                {
                    Vector2 cp = Screen.DebugTargetStage("tri:carte" + k);
                    if (cp.x < -900f) continue;
                    yield return Click(cp); yield return new WaitForSecondsRealtime(0.3f);
                }
                Check(Screen.DebugTriPicked == Screen.DebugTriNeed, "au clic, les cartes cochées « SORT » (" + Screen.DebugTriPicked + " / " + Screen.DebugTriNeed + ")");
                if (!big) { SendMouse(new Vector2(960f, 1060f), false, false); yield return new WaitForSecondsRealtime(0.4f); yield return Shot("../coups/unity_tri_coche.png"); }
                int deckBefore = View(me).flow.deck.Count, sent0 = Screen.DebugTriSent;
                yield return Click(Screen.DebugTargetStage("tri:sortir"));
                yield return new WaitForSecondsRealtime(1.2f);
                Check(Screen.DebugTriSent > sent0 && !Screen.DebugTriOpen, "« SORTIR CES CARTES » envoie le Tri (deck " + deckBefore + " → " + View(me).flow.deck.Count + ")");
            }
            triBalance.PackRemoveMap = removeMap0; triBalance.PackEarly = packEarly0;
            Check(peage, "lot M : la partie croise un Péage");
            Check(triSmall, "lot M : un Tri au clic (avec l'ancien réglage : 2 cartes sortent par paquet)");
            if (!triBig) Debug.Log("[CLIC] lot M : pas de second Tri avec un gros jeu (fin " + _c.Over + ")");
            Debug.Log("[CLIC] lot M : menaces pendant la partie des robots : " + (Screen.DebugOmens - omensSeen));
            // le dernier coup (CombatScreen.Finale.cs) : la scène du combat reste le temps que le dernier ange brûle, puis la feuille
            for (int round = 0, shots = 0; round < 3; round++)
            {
                if (round == 0) { _c.NewGame(23); foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p); _c.SelectSeat(me); }
                bool near = _c.AdvanceUntil(me, v => v.over || (v.phase == "Combat" && v.monsters.Count > 0 && v.monsters.Sum(m => m.hp) <= 14), 8000) && !View(me).over;
                if (!near) { Debug.Log("[CLIC] lot M : pas de fin de combat à regarder (manche " + round + ")"); break; }
                int foes = View(me).monsters.Count;
                Settle(); yield return new WaitForSecondsRealtime(1.5f); { float o0 = Time.realtimeSinceStartup; while (Screen.DebugOmenOpen && Time.realtimeSinceStartup - o0 < 5f) yield return null; } Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                int f0 = Screen.DebugFinales, d0 = Screen.DebugFinaleDeaths;
                bool end = _c.AdvanceUntil(me, v => v.over || v.phase != "Combat", 3000);
                float t0 = Time.realtimeSinceStartup; bool holding = false;
                while (Time.realtimeSinceStartup - t0 < 1.0f && !(holding = Screen.DebugFinaleHolding)) yield return null;
                if (holding && shots == 0) { yield return new WaitForSecondsRealtime(0.45f); yield return Shot("../coups/unity_dernier_coup.png", false); _deathsShot.Add("cendre"); yield return new WaitForSecondsRealtime(0.45f); yield return Shot("../coups/unity_mort_cendre.png", false); yield return new WaitForSecondsRealtime(0.5f); if (Screen.DebugFinaleHolding) yield return Shot("../coups/unity_mort_cendre_tas.png", false); }
                while (Screen.DebugFinaleHolding && Time.realtimeSinceStartup - t0 < 6f) yield return null;
                _finaleHolds.Add(Screen.DebugFinaleHold);
                Check(end && Screen.DebugFinales > f0 && Screen.DebugFinaleDeaths > d0, "fin de combat regardée (" + foes + " ange(s) debout au dernier tour) : le dernier coup se joue avant la feuille (" + (Screen.DebugFinaleDeaths - d0) + " mort(s), " + Screen.DebugFinaleLines + " lignes rejouées, attente " + Screen.DebugFinaleHold.ToString("0.00") + " s)");
                if (holding && shots == 0) { shots++; yield return new WaitForSecondsRealtime(0.5f); yield return Shot("../coups/unity_dernier_coup_feuille.png", false); }
                if (_c.Over) break;
            }
            Debug.Log("[CLIC] lot M : attente du dernier coup mesurée : " + string.Join(" · ", _finaleHolds.Select(x => x.ToString("0.00") + " s")));
            // f. la Révélation : le possédé se révèle en plein combat, vue du possédé puis d'un loyal
            // le Rat révélé (planche refaite : queue de diable, éclipse) : une graine où le Rat est possédé
            int ratSeed = -1;
            for (int s = 1; s < 80 && ratSeed < 0; s++)
            {
                _c.NewGame(s);
                int pp = _c.Authority.Players.FirstOrDefault(p => View(p).flow.possessed);
                if (View(pp).className == "bouffon") ratSeed = s;
            }
            Debug.Log("[CLIC] lot M : graine où le Rat est possédé : " + ratSeed);
            // le Poisson et le Chien révélés (formes démoniaques, demande de Loïc du 9 décembre) : il faut les héros débloqués (-deck-tout-debloque)
            var seeds = new List<int> { 31, 7 };
            if (ratSeed > 0) seeds.Add(ratSeed);
            foreach (string want in new[] { "poisson", "chien" })
            {
                int found = -1;
                bool req0 = GameLaunch.Requested; string cls0 = GameLaunch.ClassId;
                GameLaunch.Requested = true; GameLaunch.ClassId = want; // la table du héros choisi
                for (int s = 1; s < 160 && found < 0; s++)
                {
                    _c.NewGame(s);
                    int pp = _c.Authority.Players.FirstOrDefault(p => View(p).flow.possessed);
                    if (View(pp).className == want) found = s;
                }
                GameLaunch.Requested = req0; GameLaunch.ClassId = cls0;
                Debug.Log("[CLIC] lot M : graine où le " + want + " est possédé : " + found);
                if (found > 0) seeds.Add(want == "poisson" ? -found : -1000 - found); // négatif : à rejouer avec la table de ce héros
            }
            foreach (int seedCode in seeds)
            {
                // graine négative : la table du Poisson (-s) ou du Chien (-1000-s)
                int seed = seedCode >= 0 ? seedCode : (seedCode <= -1000 ? -seedCode - 1000 : -seedCode);
                bool req0 = GameLaunch.Requested; string cls0 = GameLaunch.ClassId;
                if (seedCode < 0) { GameLaunch.Requested = true; GameLaunch.ClassId = seedCode <= -1000 ? "chien" : "poisson"; }
                _c.NewGame(seed);
                GameLaunch.Requested = req0; GameLaunch.ClassId = cls0;
                foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                int poss = _c.Authority.Players.FirstOrDefault(p => View(p).flow.possessed);
                int loyal = _c.Authority.Players.First(p => p != poss);
                bool can = _c.AdvanceUntil(poss, v => v.over || (v.phase == "Combat" && !v.endedTurn && v.hand.Count > 0 && v.hasFlow && v.flow.grid != null && v.flow.grid.canReveal), 8000) && !View(poss).over;
                if (!can) { Debug.Log("[CLIC] lot M : graine " + seed + ", pas de Révélation possible"); continue; }
                string cls = View(poss).className;
                _c.SelectSeat(poss); Settle(); yield return new WaitForSecondsRealtime(1.5f); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                SendMouse(new Vector2(1400f, 160f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                Check(Screen.DebugRevealButton, "le possédé (" + cls + ") a le bouton « " + Screen.DebugRevealLabel + " » en combat");
                string tag = seed == 31 ? "" : "_" + cls;
                yield return Shot("../coups/unity_reveler_bouton" + tag + ".png");
                Screen.DebugRevealClick(); yield return new WaitForSecondsRealtime(0.4f);
                Check(Screen.DebugRevealLabel.Contains("SÛR"), "premier clic : « " + Screen.DebugRevealLabel + " »");
                yield return Shot("../coups/unity_reveler_sur" + tag + ".png");
                int sent = Screen.DebugRevealSent;
                Screen.DebugRevealClick(); yield return new WaitForSecondsRealtime(0.6f);
                Check(Screen.DebugRevealSent > sent, "second clic : la Révélation part");
                if (FilmPlayer.Enabled)
                {
                    // -deck-films : le film de la Révélation joue avant le bandeau ; on le capture (fenêtre du jeu), on le passe, le combat reprend
                    _c.SelectSeat(loyal); // pas de Settle ici : il passerait le film qui vient de partir
                    for (float w = 0f; !FilmPlayer.Playing && w < 4f; w += 0.2f) yield return new WaitForSecondsRealtime(0.2f);
                    string film = FilmPlayer.Current; int sfx0 = Sfx.Played;
                    if (film.Length == 0) Debug.Log("[CLIC] lot M : pas de film de Révélation pour cette table (" + cls + ") : les films n'existent que pour la table de base");
                    else Check(film.StartsWith("revelation_"), "lot M : le film de la Révélation part (« " + film + " »)");
                    yield return new WaitForSecondsRealtime(2.4f);
                    yield return new WaitForEndOfFrame();
                    var tex = ScreenCapture.CaptureScreenshotAsTexture();
                    SaveBytes(System.IO.Path.Combine(_dir, "../films/unity_" + (film.Length > 0 ? film : "revelation") + ".png"), tex.EncodeToPNG()); Destroy(tex);
                    Check(Sfx.Played == sfx0, "lot M : aucun bruitage pendant le film (" + (Sfx.Played - sfx0) + ")");
                    FilmPlayer.Skip();
                    yield return new WaitForSecondsRealtime(1.5f);
                    Check(!FilmPlayer.Playing && MusicPlayer.Audible, "lot M : après le film, le combat reprend avec sa musique (« " + MusicPlayer.CurrentKey + " »)");
                }
                _c.SelectSeat(loyal); Settle(); yield return new WaitForSecondsRealtime(0.7f);
                yield return Shot("../coups/unity_revelation_bandeau" + tag + ".png");
                yield return new WaitForSecondsRealtime(3.5f); Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                Check(Screen.DebugDemonSheet.Length > 0, "le loyal voit la carte démoniaque du révélé (« " + Screen.DebugDemonSheet + " », " + Screen.DebugRevelations + " révélation)");
                yield return Shot("../coups/unity_revelation_loyal" + tag + ".png");
                {
                    var g = _c.Authority.Game;
                    var boss = g.Combat != null ? g.Combat.Boss : null;
                    int floorIx = g.Grid != null ? g.Grid.Floor : -1;
                    Debug.Log("[CLIC] lot M : révélé (" + cls + ") à l'étage " + (floorIx + 1) + " : PV " + (boss != null ? boss.Unit.Hp + "/" + boss.Unit.MaxHp : "?") + ", coups à " + (g.Combat != null ? g.Combat.EaseDamagePercent : -1) + " %");
                    Check(floorIx >= 1, "pas de Révélation au premier étage (révélé à l'étage " + (floorIx + 1) + ")");
                }
                _c.SelectSeat(poss); Settle(); yield return new WaitForSecondsRealtime(1.2f); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                yield return Shot("../coups/unity_revelation_revele" + tag + ".png");
                if (cls == "bouffon") { _c.SelectSeat(loyal); Settle(); yield return new WaitForSecondsRealtime(3.5f); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); SendMouse(new Vector2(960f, 1060f), false, false); yield return new WaitForSecondsRealtime(0.4f); yield return Shot("../coups/unity_revelation_rat.png"); _c.SelectSeat(poss); Settle(); }
                // la fin du combat du révélé : le compte rendu, puis un nouveau possédé en secret
                bool done = _c.AdvanceUntil(loyal, v => v.over || v.phase != "Combat", 6000);
                _c.SelectSeat(loyal); Settle(); yield return new WaitForSecondsRealtime(1.5f);
                yield return Shot("../coups/unity_revelation_fin" + tag + ".png");
                int newPoss = _c.Authority.Players.FirstOrDefault(p => View(p).hasFlow && View(p).flow.possessed);
                Debug.Log("[CLIC] lot M : après la Révélation (" + cls + ") : fin du combat " + done + ", partie finie " + _c.Over + ", possédé maintenant siège " + newPoss + " (avant " + poss + ")");
                if (!_c.Over)
                {
                    _c.SelectSeat(newPoss); Settle(); yield return new WaitForSecondsRealtime(1.0f);
                    yield return Shot("../coups/unity_revelation_nouveau" + tag + ".png");
                }
            }
            _c.SelectSeat(me);
            Deck.Authority.ArcanaAuthority.GrandMapMode = false;
            Deck.Rules.Flow.ArcanaGame.BotsReveal = true;
            _c.fullGame = full;
        }
        // ------------------------------------------------------------------ lot T : combats lisibles
        // Les états en pastilles sous les anges et les héros (malus rouge, bonus vert, nom écrit), sans les ronds de l'Assaut général ;
        // la mise en place avec 3, 6 et 10 états par carte ; le tampon ENCHAÎNEMENT au-dessus des cartes ; le mot d'un état qui arrive.
        private IEnumerator LotLisible(int me)
        {
            bool bots = _c.botsForOtherSeats, full = _c.fullGame;
            _c.fullGame = false;
            bool shown = false;
            foreach (int seed in new[] { 3, 5, 11, 13, 21 })
            {
                _c.NewGame(seed);
                foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                if (!_c.AdvanceUntil(me, v => v.phase == "Combat" && !v.over && v.flow?.combat != null && v.flow.combat.foes.Any(f => f.alive && f.statuses.Count >= 2), 4000)) continue;
                // la partie a sauté d'un combat à un autre sans rien montrer : on repart d'un écran propre (autre siège puis le mien),
                // et on attend la fin de la révélation du possédé avant de photographier
                int otherSeat = _c.Authority.Players.First(p => p != me);
                _c.SelectSeat(otherSeat); _c.SelectSeat(me);
                Settle(); yield return new WaitForSecondsRealtime(1.2f);
                Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                yield return new WaitForSecondsRealtime(1.5f);
                // revue27 : les anges abattus des combats sautés finissaient de tomber sur la capture (cartes empilées) : on attend qu'ils soient partis
                for (float t = 0f; t < 6f && Screen.DebugDyingCount > 0; t += 0.25f) { Settle(); yield return new WaitForSecondsRealtime(0.25f); }
                Settle(); yield return new WaitForSecondsRealtime(0.4f);
                int aliveFoes = View(me).flow.combat.foes.Count(f => f.alive);
                Debug.Log("[CLIC] lot T : cartes d'anges à l'écran " + Screen.DebugAngelsOnScreen + ", anges vivants " + aliveFoes + ", chutes en cours " + Screen.DebugDyingCount);
                Check(Screen.DebugAngelsOnScreen == aliveFoes, "lot T : autant de cartes d'anges à l'écran que d'anges vivants (" + Screen.DebugAngelsOnScreen + " pour " + aliveFoes + ")");
                shown = true;
                break;
            }
            Check(shown, "lot T : un ange porte au moins deux états");
            if (!shown) { _c.botsForOtherSeats = bots; _c.fullGame = full; yield break; }
            Check(Screen.DebugStatePills >= 2, "les états en pastilles sous les anges et les héros (" + Screen.DebugStatePills + " pastilles : " + Screen.DebugStateLine + ")");
            Check(Screen.DebugStateBottom <= 915f, "aucune pastille ne descend sur la main (la plus basse finit à y " + Screen.DebugStateBottom.ToString("0") + ")");
            yield return Shot("../lisibilite/unity_etats.png");
            // survol d'une pastille : la bulle dit la phrase de l'état, avec ses chiffres
            yield return Move(Screen.DebugPillPos);
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Shot("../lisibilite/unity_etat_bulle.png");
            yield return Move(new Vector2(960f, 560f));
            // la mise en place quand une carte porte beaucoup d'états
            foreach (int n in new[] { 3, 6, 10 })
            {
                Screen.DebugStateStress = n;
                _c.SelectSeat(me);
                yield return new WaitForSecondsRealtime(0.5f);
                Check(Screen.DebugStateBottom <= 915f, n + " états par carte : rien ne descend sur la main (bas à y " + Screen.DebugStateBottom.ToString("0") + ", " + Screen.DebugStatePills + " pastilles)");
                yield return Shot("../lisibilite/unity_etats_" + n + ".png");
            }
            Screen.DebugStateStress = 0;
            _c.SelectSeat(me);
            yield return new WaitForSecondsRealtime(0.3f);
            // le tampon : plus petit, au-dessus des cartes et des intentions
            Juice.Stamp("ENCHAÎNEMENT ×5", UiKit.Ochre, 110f);
            yield return new WaitForSecondsRealtime(0.35f);
            Check(Juice.DebugStamp.Length > 0 && Juice.DebugStampY < 250f && Juice.DebugStampSize <= 64f, "le tampon ENCHAÎNEMENT claque au-dessus des cartes (y " + Juice.DebugStampY.ToString("0") + ", lettres de " + Juice.DebugStampSize.ToString("0") + ")");
            yield return Shot("../lisibilite/unity_tampon.png");
            yield return new WaitForSecondsRealtime(1.2f);
            // en jouant : un état qui arrive s'écrit sur la carte, et le compteur du tour se range sous les états
            int w0 = Screen.DebugStateWords;
            bool word = false, tally = false;
            for (int step = 0; step < 400 && !(word && tally); step++)
            {
                PlayerView pv = View(me);
                if (pv.phase != "Combat" || pv.over) break;
                if (!_c.StepAll()) break;
                yield return null; yield return null;
                if (!word && Screen.DebugStateWords > w0)
                {
                    float at = Screen.DebugStateWordAt;
                    while (Screen.DebugNow < at + 0.3f) yield return null;
                    yield return Shot("../lisibilite/unity_mot_etat.png");
                    word = true;
                }
                if (!tally && Juice.DebugChainBottom > 0f && pv.flow?.combat != null && pv.flow.combat.heroes.Any(h => h.alive && h.statuses.Count > 0))
                {
                    yield return new WaitForSecondsRealtime(0.3f);
                    yield return Shot("../lisibilite/unity_compteur_sous_etats.png");
                    tally = true;
                }
                if (step % 20 == 19) yield return new WaitForSecondsRealtime(0.3f);
            }
            Check(word, "un état qui arrive s'écrit sur la carte (« " + Screen.DebugLastStateWord + " »)");
            Check(Juice.DebugChainBottom <= 915f, "le compteur du tour reste au-dessus de la main (bas à y " + Juice.DebugChainBottom.ToString("0") + ", lettres de " + Juice.DebugChainMinSize.ToString("0") + " au plus petit)");
            yield return new WaitForSecondsRealtime(1f);
            _c.botsForOtherSeats = bots; _c.fullGame = full;
        }

        private IEnumerator LotAllies(int me)
        {
            float pace = LocalGameController.BotPace;
            bool bots = _c.botsForOtherSeats, full = _c.fullGame;
            _c.fullGame = false;
            _c.botsForOtherSeats = false;
            _c.NewGame(17);
            foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
            if (!_c.AdvanceUntil(me, v => v.phase == "Combat" && !v.over && v.hand.Count > 0 && !v.endedTurn))
            {
                Check(false, "lot S : un combat commence");
                _c.botsForOtherSeats = bots; _c.fullGame = full;
                yield break;
            }
            yield return new WaitForSecondsRealtime(2.5f);
            Settle(); Screen.DebugCloseMemory();
            yield return new WaitForSecondsRealtime(0.5f);
            LocalGameController.BotPace = 0.45f;
            LocalGameController.DebugPacedSteps = 0;
            Screen.DebugAllyActs = 0; Screen.DebugAngelActs = 0;
            _c.botsForOtherSeats = true;
            int round0 = View(me).round;
            // Je joue une carte : les robots commencent leur tour, un geste à la fois.
            // (main du déroulé : la main « classique » de la vue est vide en partie Arcana)
            var cbv = View(me).flow?.combat;
            var mine = cbv?.hand.FirstOrDefault(c => c.playable && c.aim == 1 && c.pick == 0);
            var foeV = cbv?.foes.FirstOrDefault(f => f.alive);
            LocalGameController.DebugBotsWaited = false;
            if (mine != null && foeV != null) _c.Submit(PlayerIntent.Flow(me, Deck.Rules.Flow.IntentKind.PlayCard, mine.index, foeV.id, -1));
            // Les robots attendent que j'aie fini mon tour (retour des bêta-testeurs du 11 décembre : moi, puis les robots, puis les anges).
            yield return new WaitForSecondsRealtime(2.5f);
            if (LocalGameController.BotsAfterMe && mine != null && foeV != null)
                Check(LocalGameController.DebugPacedSteps == 0 && LocalGameController.DebugBotsWaited, "en combat, les robots attendent que j'aie fini mon tour (" + LocalGameController.DebugPacedSteps + " geste(s) pendant mon tour)");
            // retour de Loïc du 23 décembre (« latence sur les dommages ») : ma carte touche 0,2 s après le clic au plus
            if (mine != null && foeV != null) Check(Screen.DebugLastHeroLead >= 0f && Screen.DebugLastHeroLead <= 0.21f, "ma carte touche presque au clic (" + Screen.DebugLastHeroLead.ToString("0.00") + " s)");
            Screen.DebugLastAllyStart = -1f; Screen.DebugFirstAngelStart = -1f;
            Screen.DebugClearFoeSlots();
            int blockSteps0 = Screen.DebugBlockSteps;
            int myUnit = View(me).myUnitId;
            int hpBefore = Screen.DebugHpState(myUnit).shown;
            if (View(me).phase == "Combat" && !View(me).endedTurn) _c.Submit(PlayerIntent.Of(me, IntentKind.EndTurn));
            Debug.Log("[CLIC] lot S : ma fin du tour : " + LocalGameController.DebugLastIntent + ", fin " + View(me).endedTurn + ", manche " + View(me).round);
            for (int k = 1; k <= 3; k++) { yield return new WaitForSecondsRealtime(0.9f); yield return Shot("../animations/unity_allies_" + k + ".png"); }
            float t0 = Time.realtimeSinceStartup;
            while (Screen.DebugAllyActs < 3 && Time.realtimeSinceStartup - t0 < 25f) yield return null;
            Check(LocalGameController.DebugPacedSteps >= 3, "les robots jouent un geste à la fois (" + LocalGameController.DebugPacedSteps + " gestes ; phase du déroulé " + _c.Authority.Game.Phase + ", rythme " + LocalGameController.BotPace + ", robots " + _c.botsForOtherSeats + ", ma carte : " + LocalGameController.DebugLastIntent + ", ma vue " + View(me).phase + " fin " + View(me).endedTurn + ", dernier refus d'un robot : " + LocalGameController.DebugBotRefusal + ", écran occupé " + _c.Ui.CombatBusy.ToString("0.0") + " s)");
            Check(Screen.DebugAllyActs >= 3, "les cartes des alliés font leur action à l'écran (" + Screen.DebugAllyActs + " actions vues)");
            // Quand les robots ont fini, les anges frappent, et on le voit.
            Debug.Log("[CLIC] lot S : robots : " + string.Join(" | ", _c.Authority.Players.Where(p => p != me).Select(p => p + " fin " + View(p).endedTurn + " énergie " + (View(p).flow?.combat?.energy ?? -1) + " main " + (View(p).flow?.combat?.hand.Count ?? -1))));
            t0 = Time.realtimeSinceStartup;
            while (View(me).phase == "Combat" && View(me).round == round0 && Time.realtimeSinceStartup - t0 < 40f) yield return null;
            Check(View(me).phase != "Combat" || View(me).round > round0, "la manche se termine quand les robots ont fini leur tour");
            // La vie de mon héros ne baisse qu'à l'impact des coups, coup par coup (retour des bêta-testeurs du 11 décembre).
            if (View(me).phase == "Combat")
            {
                var st = Screen.DebugHpState(myUnit);
                int real = View(me).heroes.Where(h => h.id == myUnit).Select(h => h.hp).DefaultIfEmpty(-1).First();
                Debug.Log("[CLIC] lot S : vie de mon héros à l'arrivée des coups : avant " + hpBefore + ", montrée " + st.shown + ", vraie " + real + ", coups en route " + st.pending);
                if (real >= 0 && hpBefore >= 0 && real < hpBefore)
                    Check(st.shown == hpBefore && st.pending > 0, "la vie de mon héros ne baisse pas avant l'impact des coups (montrée " + st.shown + ", avant " + hpBefore + ", vraie " + real + ", " + st.pending + " coup(s) en route)");
                // une volée d'anges en images : toutes les 0,35 s sur 7 s (le tour des anges, un ange à la fois, depuis le 13 décembre),
                // avec la vie montrée de chaque héros (elle doit descendre coup par coup)
                for (int k = 0; k < 20; k++)
                {
                    Debug.Log("[CLIC] lot S : volée " + k + " (" + (k * 0.35f).ToString("0.00") + " s) : vie montrée " + string.Join(" · ", View(me).heroes.Select(h => h.id + "=" + Screen.DebugHpState(h.id).shown + (Screen.DebugHpState(h.id).pending > 0 ? "(" + Screen.DebugHpState(h.id).pending + " en route, vraie " + h.hp + ")" : ""))));
                    yield return Shot("../animations/unity_volee_" + k.ToString("00") + ".png");
                    yield return new WaitForSecondsRealtime(0.35f);
                }
                float tw = Time.realtimeSinceStartup;
                while (Screen.DebugHpState(myUnit).pending > 0 && Time.realtimeSinceStartup - tw < 12f) yield return null;
                var end = Screen.DebugHpState(myUnit);
                Debug.Log("[CLIC] lot S : pas d'Armure montrés pendant le tour : " + (Screen.DebugBlockSteps - blockSteps0) + " (dernier : " + Screen.DebugLastBlockStep + ")");
                if (real >= 0) Check(end.shown == real, "après les coups, la vie montrée est la vraie (" + end.shown + " / " + real + ", dernier pas : " + Screen.DebugLastHpStep + ")");
                // Retour de Loïc du 12 décembre (« trop rapide, illisible, les attaques se superposent ») : un ennemi à la fois, une petite
                // pause entre deux, et jamais deux planches de coup l'une sur l'autre (deux ennemis, ou deux coups sur la même carte).
                tw = Time.realtimeSinceStartup;
                while (Screen.DebugStrikesPlaying && Time.realtimeSinceStartup - tw < 15f) yield return null;
                var slots = Screen.DebugFoeSlots.ToList();
                string gaps = "";
                bool inOrder = slots.Count > 0;
                float minGap = float.MaxValue;
                for (int i = 1; i < slots.Count; i++)
                {
                    float gap = slots[i].from - slots[i - 1].to;
                    gaps += (gaps.Length > 0 ? ", " : "") + gap.ToString("0.00");
                    if (gap < CombatScreen.FoePause - 0.02f) inOrder = false;
                    minGap = Mathf.Min(minGap, gap);
                }
                // retour de Loïc du 13 décembre (« quasiment pas de pause entre les attaques des ennemis, c'est trop long là ») :
                // deux anges qui se suivent dans le même tour, le second part presque aussitôt
                if (slots.Count >= 2) Check(minGap <= CombatScreen.FoePause + 0.12f, "presque pas de pause entre deux anges (plus petit écart " + minGap.ToString("0.00") + " s, pause voulue " + CombatScreen.FoePause.ToString("0.00") + " s)");
                string slotList = string.Join(" ; ", slots.Select(s => s.who + (s.strikes ? " coups " : " geste ") + s.from.ToString("0.00") + "→" + s.to.ToString("0.00")));
                Debug.Log("[CLIC] lot S : moments des ennemis : " + slotList + (slots.Count > 0 ? " (tour des anges : " + (slots[slots.Count - 1].to - slots[0].from).ToString("0.0") + " s)" : ""));
                if (slots.Count > 0)
                {
                    Check(inOrder, "un ennemi à la fois : " + slots.Count + " moment(s), chacun après la fin du précédent et une pause (écarts " + (gaps.Length > 0 ? gaps : "—") + " s)");
                    string over = Screen.DebugStrikeOverlaps();
                    Check(over.Length == 0, "les coups des anges ne se superposent plus" + (over.Length > 0 ? " (" + over + ")" : ""));
                }
            }
            t0 = Time.realtimeSinceStartup;
            while (!Screen.DebugStrikesPlaying && Screen.DebugAngelActs == 0 && Time.realtimeSinceStartup - t0 < 6f) yield return null;
            yield return new WaitForSecondsRealtime(0.7f);
            yield return Shot("../animations/unity_anges_frappent.png");
            if (View(me).phase == "Combat") Check(Screen.DebugAngelActs >= 1, "les anges frappent à l'écran (" + Screen.DebugAngelActs + " suites de coups vues)");
            if (Screen.DebugFirstAngelStart >= 0f)
                Check(Screen.DebugLastAllyStart >= 0f && Screen.DebugLastAllyStart < Screen.DebugFirstAngelStart, "à l'écran, les cartes des robots passent avant les coups des anges (dernière carte d'un robot à " + Screen.DebugLastAllyStart.ToString("0.00") + ", premier coup d'ange à " + Screen.DebugFirstAngelStart.ToString("0.00") + ")");
            else Debug.Log("[CLIC] lot S : le combat a fini avant le tour des anges (rien à vérifier pour leurs coups)");
            yield return new WaitForSecondsRealtime(2.5f);
            LocalGameController.BotPace = pace;
            _c.botsForOtherSeats = bots; _c.fullGame = full;
        }

        // ------------------------------------------------------------------ lot O : Assaut général, familier, la Main de Dieu, trésors

        private const string LotODir = "../combat-8-decembre/";

        /// <summary>
        /// Le guide de Salem (coupé pendant ce test) : sa bulle posée à la main sur l'écran du moment, à la place qu'elle y aurait ;
        /// sa place au journal, une capture dans salem/, puis on la retire.
        /// </summary>
        private bool _catShots, _stripShots;
        private IEnumerator GuideOverlay(string key, string shot)
        {
            // une cinématique (la possession, une révélation) peut couvrir l'écran : on la passe d'abord
            for (float w = 0f; (_c.Ui.CinematicPlaying || Screen.DebugAbductionOpen) && w < 15f; w += 0.2f) { _c.Ui.SkipCinematic(); yield return new WaitForSecondsRealtime(0.2f); }
            Screen.DebugDismissNotice();
            yield return null;
            RectTransform b = Screen.DebugGuideShow(key, true); // avec « NE PLUS M'AIDER », comme chez un joueur
            Check(b != null, "Salem : la bulle « " + key + " » se pose sur cet écran");
            if (b == null) yield break;
            float gap = SalemGuide.DebugButtonsGap(b);
            Check(gap >= 6f, "Salem « " + key + " » : « NE PLUS M'AIDER » finit avant « COMPRIS » (" + Mathf.RoundToInt(gap) + " px de vide)");
            yield return new WaitForSecondsRealtime(0.3f);
            Debug.Log("[CLIC] bulle de Salem « " + key + " » : x " + Mathf.RoundToInt(b.anchoredPosition.x) + " à " + Mathf.RoundToInt(b.anchoredPosition.x + b.sizeDelta.x)
                      + ", y " + Mathf.RoundToInt(-b.anchoredPosition.y) + " à " + Mathf.RoundToInt(-b.anchoredPosition.y + b.sizeDelta.y) + (Screen.DebugGuideHidden > 0 ? " ; phrases cachées sous la bulle : " + Screen.DebugGuideHidden : ""));
            yield return Shot("../salem/unity_bulle_" + shot + ".png");
            if (key == "possede_reveler")
            {
                float bx0 = b.anchoredPosition.x, bx1 = bx0 + b.sizeDelta.x, by1 = -b.anchoredPosition.y + b.sizeDelta.y, ht = Screen.DebugHeroTopUnder(bx0, bx1);
                Check(by1 + 6f <= ht, "Salem « possede_reveler » : le bas de la bulle (" + Mathf.RoundToInt(by1) + ") reste au-dessus du haut de la carte du héros, cadre doré compris (" + Mathf.RoundToInt(ht) + "), avec au moins 6 px de vide");
            }
            if (!_stripShots && b.sizeDelta.y < 100f)
            {
                // la bande basse : trois captures à 1 s d'écart (la queue ne doit pas toucher le mot SALEM)
                _stripShots = true;
                for (int k = 1; k <= 3; k++) { yield return new WaitForSecondsRealtime(1f); yield return Shot("../salem/unity_bande_chat_" + k + ".png"); }
            }
            if (!_catShots && b.sizeDelta.y > 100f)
            {
                // Salem animé dans sa bulle : trois captures à 1 s d'écart (queue, tête, yeux, bouche changent)
                _catShots = true;
                Check(Screen.DebugGuideCatAnimated, "Salem : le chat de la bulle est animé (« " + key + " »)");
                for (int k = 1; k <= 3; k++) { yield return new WaitForSecondsRealtime(1f); yield return Shot("../salem/unity_bulle_chat_" + k + ".png"); }
            }
            Screen.DebugGuideShow(null);
            yield return null;
        }

        /// <summary>Le son : une musique joue ici, volume au-dessus de zéro, et elle sort vraiment (un seul AudioListener, niveau mesuré à la sortie).
        /// Avant le 11 décembre, ce contrôle passait alors que le jeu n'avait pas d'oreilles : on n'entendait rien (Ears.cs).</summary>
        private void MusicHeard(string where)
        {
            float lvl = Mathf.Max(Ears.OutputLevel(), Ears.RecentPeak);
            Check(MusicPlayer.Audible, "son : une musique joue sur " + where + " (« " + MusicPlayer.CurrentKey + " », volume " + MusicPlayer.Volume.ToString("0.00") + ")");
            Check(Ears.Count == 1 && lvl > 0.0003f, "son : on l'entend vraiment sur " + where + " (" + Ears.Count + " oreille(s), niveau de sortie " + lvl.ToString("0.0000") + ")");
            string bed = AmbiencePlayer.BedFor(MusicPlayer.CurrentKey);
            if (bed.Length > 0) Check(AmbiencePlayer.Audible && AmbiencePlayer.CurrentKey == bed, "son : le fond d'ambiance « " + bed + " » joue sous la musique sur " + where + " (fond « " + AmbiencePlayer.CurrentKey + " »)");
            else Check(AmbiencePlayer.CurrentKey.Length == 0, "son : pas de fond d'ambiance sur " + where + " (fond « " + AmbiencePlayer.CurrentKey + " »)");
        }

        /// <summary>Le son, en fin de test : bruitages joués, bruitages et musiques demandés sans fichier (les deux listes doivent rester vides), volumes de départ.</summary>
        private void SoundReport()
        {
            Debug.Log("[CLIC] son : " + Sfx.Played + " bruitages joués ; bruitages sans fichier : [" + string.Join(", ", Sfx.Missing) + "] ; musiques demandées : [" + string.Join(", ", MusicPlayer.Asked) + "] ; musiques sans fichier : [" + string.Join(", ", MusicPlayer.Missing) + "]");
            Debug.Log("[CLIC] son : fonds d'ambiance demandés : [" + string.Join(", ", AmbiencePlayer.Asked) + "] ; sans fichier : [" + string.Join(", ", AmbiencePlayer.Missing) + "]");
            Check(Sfx.Missing.Count == 0 && MusicPlayer.Missing.Count == 0 && AmbiencePlayer.Missing.Count == 0, "son : aucun bruitage, musique ni fond d'ambiance demandé sans fichier");
            Check(MusicPlayer.Volume > 0f && Sfx.Volume > 0f, "son : les curseurs de volume partent au-dessus de zéro (musique " + MusicPlayer.Volume.ToString("0.00") + ", bruitages " + Sfx.Volume.ToString("0.00") + ")");
        }

        /// <summary>L'ambiance : au bout de 6 à 12 s, un jouet de l'écran part seul ; capture juste après son départ.</summary>
        private IEnumerator IdleToyShot(string where, string shot)
        {
            if (!CombatScreen.AmbienceOn) yield break;
            int n0 = Screen.DebugIdleToys;
            float w = 0f;
            for (; Screen.DebugIdleToys == n0 && w < 14f; w += 0.1f) yield return new WaitForSecondsRealtime(0.1f);
            Check(Screen.DebugIdleToys > n0, "ambiance : un jouet part seul dans " + where + " (au bout de " + w.ToString("0.0") + " s)");
            yield return new WaitForSecondsRealtime(0.2f);
            yield return Shot(shot);
        }

        private static bool HandFoe(PlayerView v) => v.phase == "Combat" && !v.over && v.flow?.combat != null && v.flow.combat.foes.Any(f => f.alive && CombatScreen.IsHand(f.foeId));

        private static bool HandAhead(PlayerView v)
        {
            var cols = new HashSet<int>(v.flow.map.nodes.Where(n => n.hand).Select(n => n.column));
            return cols.Count > 0 && !v.flow.map.nodes.Any(n => cols.Contains(n.column) && (n.state == 1 || n.state == 2));
        }

        private bool _deathP;

        /// <summary>Lot P : la première mort d'ange vue pendant un combat animé, capturée en cours de planche.</summary>

        /// <summary>
        /// Chevauchements du combat : la main à 5, 8 et 10 cartes (chaque carte se survole, pas de recouvrement jusqu'à 8),
        /// les captures sans chevauchement, puis la même table vue par le possédé (bouton « Pouvoirs »).
        /// </summary>
        private IEnumerator HandSizes(int me)
        {
            var game = _c.Authority.Game;
            var hero = game.Combat != null && me < game.Combat.Heroes.Count ? game.Combat.Heroes[me] : null;
            if (hero == null) { Check(false, "main à 5, 8, 10 : pas de héros"); yield break; }
            yield return Move(new Vector2(960f, 300f));
            yield return new WaitForSecondsRealtime(0.6f);
            Settle(); Screen.DebugClear();
            yield return Shot("../combat-8-decembre/unity_sans_chevauchement_4.png");
            int energy0 = hero.Energy; hero.Energy = 9; // assez pour jouer les cartes des bords
            foreach (int want in new[] { 5, 8, 10 })
            {
                if (hero.Hand.Count < want) game.Combat.DrawCards(hero, want - hero.Hand.Count);
                _c.SelectSeat(me);
                yield return new WaitForSecondsRealtime(1.6f);
                Settle(); Screen.DebugClear();
                int n = Screen.DebugHandCount;
                float minGap = 9999f;
                for (int i = 1; i < n; i++) minGap = Mathf.Min(minGap, Screen.DebugHandPos(i).x - Screen.DebugHandPos(i - 1).x);
                int hovered = 0; var missed = new List<string>();
                for (int i = 0; i < n; i++)
                {
                    yield return Move(Screen.DebugHandPos(i) + new Vector2(0f, -100f));
                    // attendre le survol en temps réel (5e passage du 13 déc. : juste après l'entracte, le jeu rame et 0,35 s ne suffisait pas)
                    { float th = Time.realtimeSinceStartup; yield return new WaitForSecondsRealtime(0.35f); while (Screen.DebugHoverSlot != i && Time.realtimeSinceStartup - th < 1.5f) yield return null; }
                    if (Screen.DebugHoverSlot == i) hovered++; else missed.Add(i + "→" + Screen.DebugHoverSlot + " @" + Screen.DebugHandPos(i).ToString("0") + " vise " + Screen.DebugAimingCard);
                }
                yield return Move(new Vector2(960f, 300f));
                yield return new WaitForSecondsRealtime(0.5f);
                // plus aucune carte survolée avant de mesurer les bords : une voisine survolée écarte les autres de 20 à 46 px
                { float tr = Time.realtimeSinceStartup; while (Screen.DebugHoverSlot >= 0 && Time.realtimeSinceStartup - tr < 1.5f) yield return null; }
                Debug.Log("[CLIC] main de " + n + " cartes : écart mini " + minGap.ToString("0") + ", " + hovered + "/" + n + " survolées" + (missed.Count > 0 ? " (ratées : " + string.Join(", ", missed) + ")" : "") + ", gauche " + Screen.DebugHandPos(0).x.ToString("0") + ", droite " + Screen.DebugHandPos(n - 1).x.ToString("0"));
                Check(hovered == n, "main de " + n + " cartes : chaque carte se survole (" + hovered + "/" + n + ")");
                if (n <= 8) Check(minGap >= 190f, "main de " + n + " cartes : pas de recouvrement (écart " + minGap.ToString("0") + ")");
                Check(Screen.DebugHandPos(0).x > 260f && Screen.DebugHandPos(n - 1).x < 1660f, "main de " + n + " cartes : la pioche, l'énergie, la défausse et la fin du tour restent libres");
                if (n >= 8)
                {
                    // le bord extérieur de la première et de la dernière carte, sur la partie visible : la carte reste levée, immobile, et un clic la prend
                    float half = Screen.DebugHandW * 0.5f - 8f;
                    foreach (int e in new[] { 0, n - 1 })
                    {
                        Vector2 rest = Screen.DebugHandPos(e);
                        Vector2 edge = new Vector2(rest.x + (e == 0 ? -half : half), 1040f);
                        yield return Move(edge);
                        yield return new WaitForSecondsRealtime(0.4f);
                        int flips = 0, last = Screen.DebugHoverSlot, held = 0;
                        for (int f = 0; f < 60; f++) { yield return null; int h = Screen.DebugHoverSlot; if (h != last) flips++; if (h == e) held++; last = h; }
                        Check(held == 60 && flips == 0, "main de " + n + " cartes : survol du bord " + (e == 0 ? "gauche" : "droit") + " (x " + edge.x.ToString("0") + ") stable (" + held + "/60 images, " + flips + " sauts)");
                        int before = View(me).hand.Count; int energyBefore = game.Combat.Heroes[me].Energy;
                        yield return Click(edge);
                        yield return new WaitForSecondsRealtime(0.4f);
                        bool played = game.Combat.Heroes[me].Energy < energyBefore || View(me).hand.Count < before; // une carte qui pioche peut laisser la main au même compte
                        bool took = Screen.DebugAimingCard || played;
                        Check(took, "main de " + n + " cartes : un clic sur le bord " + (e == 0 ? "gauche" : "droit") + " prend la carte" + (Screen.DebugAimingCard ? " (visée)" : " (jouée)"));
                        if (Screen.DebugAimingCard) { Screen.DebugCancelAim(); yield return new WaitForSecondsRealtime(0.3f); }
                        if (View(me).hand.Count < before) { var hero2 = _c.Authority.Game.Combat.Heroes[me]; game.Combat.DrawCards(hero2, before - hero2.Hand.Count); _c.SelectSeat(me); yield return new WaitForSecondsRealtime(1.4f); Settle(); }
                        yield return Move(new Vector2(960f, 300f));
                        yield return new WaitForSecondsRealtime(0.3f);
                    }
                    // entre deux voisines au milieu : le survol passe de l'une à l'autre
                    int a = Screen.DebugHandCount / 2 - 1; // la main a pu changer de taille (carte jouée qui pioche)
                    Vector2 pa = Screen.DebugHandPos(a), pb = Screen.DebugHandPos(a + 1);
                    yield return Move(new Vector2(pa.x, 1040f)); yield return new WaitForSecondsRealtime(0.35f);
                    int ha = Screen.DebugHoverSlot; bool sa = ha == a;
                    pb = Screen.DebugHandPosNow(a + 1); // la voisine, là où elle est pendant que la première est levée (elle peut s'écarter)
                    yield return Move(new Vector2(pb.x, 1040f)); yield return new WaitForSecondsRealtime(0.35f);
                    int hb = Screen.DebugHoverSlot; bool sb = hb == a + 1;
                    Check(sa && sb, "main de " + n + " cartes : le survol passe d'une carte du milieu à sa voisine" + (sa && sb ? "" : " (survol " + ha + " puis " + hb + ", attendu " + a + " puis " + (a + 1) + ", x " + pa.x.ToString("0") + " → " + pb.x.ToString("0") + ", cartes " + Screen.DebugHandCount + ", visée " + Screen.DebugAimingCard + ")"));
                    yield return Move(new Vector2(960f, 300f));
                    yield return new WaitForSecondsRealtime(0.3f);
                }
                if (n == 8) yield return Shot("../combat-8-decembre/unity_sans_chevauchement_main8.png");
                if (n == 10) yield return Shot("../combat-8-decembre/unity_main10.png");
            }
            hero.Energy = energy0;
            // la même table vue par le possédé, pour le bouton « Pouvoirs »
            int was = game.Run.Possessed;
            game.Run.SetPossessed(me);
            _c.SelectSeat(me);
            yield return new WaitForSecondsRealtime(1.2f);
            Settle(); Screen.DebugClear();
            yield return Move(new Vector2(960f, 300f));
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Shot("../combat-8-decembre/unity_sans_chevauchement_possede.png");
            Debug.Log("[CLIC] sous « Pouvoirs » : " + HitsAt(new Vector2(1464f, 892f)));
            game.Run.SetPossessed(was);
            _c.SelectSeat(me);
            yield return new WaitForSecondsRealtime(0.8f);
        }
        private IEnumerator WatchDeathP()
        {
            float seen = Screen.DebugLastDeathAt;
            while (!_deathP)
            {
                yield return null;
                if (Screen.DebugLastDeathAt == seen) continue;
                float at = Screen.DebugLastDeathAt;
                seen = at;
                while (Screen.DebugNow < at + 0.25f) yield return null;
                if (View(Seat).phase != "Combat") continue;
                yield return Shot(LotODir + "unity_mort_ange.png");
                _deathP = true;
            }
        }

        private IEnumerator LotO(int me)
        {
            // les 11 images du Serpent
            var snake = new[] { "oeuf", "au_pied", "becquee", "nid", "hydre", "restes", "donner_de_soi", "basilic", "ravaler", "nichee", "charmeur" };
            var snakeMissing = snake.Where(id => Resources.Load<Texture2D>("CardArt/" + id) == null).ToList();
            Check(snakeMissing.Count == 0, "les 11 nouvelles images du Serpent se chargent" + (snakeMissing.Count > 0 ? " (manquent : " + string.Join(", ", snakeMissing) + ")" : ""));
            var famMissing = new[] { "couleuvre", "hydre", "basilic" }.Where(id => { var t = Resources.Load<Texture2D>("Familiers/planche_" + id); return t == null || t.width < 2000; }).ToList();
            Check(famMissing.Count == 0, "les 3 planches animées des familiers se chargent" + (famMissing.Count > 0 ? " (manquent : " + string.Join(", ", famMissing) + ")" : ""));

            bool full = _c.fullGame;
            _c.fullGame = false;
            bool cases = false, assault = false, familiar = false, chest = false, map = false, hand = false, index = false, jail = false, poing = false, pouce = false;
            var seeds = new Queue<int>(new[] { 3, 5, 11, 13, 21, 29, 34, 42, 57, 61, 77, 88 });
            while (seeds.Count > 0 && !(cases && familiar && chest && map && hand && index && poing))
            {
                int seed = seeds.Dequeue();
                _c.NewGame(seed);
                foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                Debug.Log("[CLIC] lot O : partie courte, graine " + seed);
                // a) l'Assaut général est retiré (8 décembre) : à sa place, les états en pastilles sous les anges (détail : lot T)
                if (!cases && _c.AdvanceUntil(me, v => v.phase == "Combat" && !v.over && v.flow?.combat != null && v.flow.combat.foes.Any(f => f.alive && f.statuses.Count >= 1), 4000))
                {
                    Settle(); yield return new WaitForSecondsRealtime(1.2f);
                    cases = Screen.DebugStatePills > 0;
                    assault = true;
                    Check(cases, "les états sous l'ange (" + Screen.DebugStatePills + " pastilles ; « " + Screen.DebugStateLine + " »)");
                }
                // b) un familier sur la carte du Serpent
                if (!familiar && _c.AdvanceUntil(me, v => v.phase == "Combat" && !v.over && v.flow?.combat != null && v.flow.combat.heroes.Any(h => h.alive && h.hasFamiliar), 6000))
                {
                    Settle(); yield return new WaitForSecondsRealtime(1.2f);
                    familiar = Screen.DebugFamiliars > 0;
                    Check(familiar, "le familier se tient sur la carte du Serpent (" + Screen.DebugFamiliars + ", dernier effet « " + Screen.DebugFamiliarFx + " »)");
                    yield return Shot(LotODir + "unity_familier.png");
                }
                // c) le coffre après un combat gagné, et la suite ne bloque pas
                if (!chest && _c.AdvanceUntil(me, v => v.hasFlow && v.flow != null && v.flow.phase == (int)Deck.Rules.Flow.FlowPhase.Event && v.flow.evt != null && v.flow.evt.stage == 2, 6000))
                {
                    Settle(); Screen.DebugCloseMemory(); yield return new WaitForSecondsRealtime(1.2f);
                    chest = Screen.DebugRelicStage == 2;
                    Check(chest, "après le combat : le coffre s'ouvre (" + View(me).flow.evt.relics.Count + " reliques à toucher)");
                    yield return Shot(LotODir + "unity_coffre_apres_combat.png");
                    bool next = _c.AdvanceUntil(me, v => !v.hasFlow || v.flow == null || v.over || v.flow.phase == (int)Deck.Rules.Flow.FlowPhase.Map || v.flow.phase == (int)Deck.Rules.Flow.FlowPhase.Hotel || v.phase == "Combat", 3000);
                    Check(next, "après le coffre, la partie repart (chemin, hôtel ou combat) : phase " + View(me).flow?.phase);
                }
                // d) la Main sur le chemin, puis sa chute
                if (!map && _c.AdvanceUntil(me, v => v.hasFlow && v.flow != null && !v.over && v.flow.phase == (int)Deck.Rules.Flow.FlowPhase.Map && HandAhead(v), 12000))
                {
                    Settle(); Screen.DebugCloseMemory(); yield return new WaitForSecondsRealtime(1.2f);
                    map = Screen.DebugMapHand > 0;
                    Check(map, "la Main plane au-dessus de sa colonne sur le chemin, « LA MAIN »");
                    yield return Shot(LotODir + "unity_chemin_main.png");
                }
                if (map && !hand && _c.AdvanceUntil(me, HandFoe, 6000))
                {
                    int falls = Screen.DebugHandFalls;
                    Settle();
                    if (Screen.DebugHandFalls == falls) Screen.DebugHandFall();
                    float t0 = Screen.DebugNow;
                    while (Screen.DebugNow < t0 + 0.1f) yield return null;
                    Check(Screen.DebugHandFallSprite == "main_chemin_levee", "la Main se lève au-dessus des pions");
                    while (Screen.DebugNow < t0 + 0.45f) yield return null;
                    Check(Screen.DebugHandFallSprite == "main_chemin_abattue", "puis elle s'abat sur les pions");
                    yield return Shot(LotODir + "unity_chemin_main_abattue.png");
                    yield return new WaitForSecondsRealtime(2.2f);
                    Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                    yield return new WaitForSecondsRealtime(0.5f);
                    hand = Screen.DebugHandPose.StartsWith("main");
                    Check(hand, "la Main de Dieu au combat, seule, plus grande (pose « " + Screen.DebugHandPose + " »)");
                    yield return Shot(LotODir + "unity_main_de_dieu.png");
                }
                if (hand && !pouce && _c.AdvanceUntil(me, v => HandFoe(v) && !v.endedTurn, 3000))
                {
                    // Le nom du doigt s'écrit sur la Main juste avant son coup. AdvanceUntil fait défiler les tours sans écran : on joue ici
                    // quelques tours au vrai bouton « Fin du tour », jusqu'à voir passer le Pouce, et on capture à l'instant où son nom s'écrit.
                    for (int round = 0; round < 7 && !pouce; round++)
                    {
                        if (!HandFoe(View(me))) break;
                        Settle(); yield return new WaitForSecondsRealtime(0.8f);
                        Screen.DebugFingerWord = "";
                        if (View(me).endedTurn) _c.StepOthers(me);
                        else { yield return Click(new Vector2(1715f, 885f)); yield return new WaitForSecondsRealtime(0.3f); if (!View(me).endedTurn) _c.Submit(PlayerIntent.Of(me, IntentKind.EndTurn)); _c.StepOthers(me); }
                        float tw = Time.realtimeSinceStartup;
                        while (Screen.DebugFingerWord == "" && Time.realtimeSinceStartup - tw < 8f) yield return null;
                        if (Screen.DebugFingerWord != "LE POUCE") { Debug.Log("[CLIC] tour de la Main : « " + Screen.DebugFingerWord + " »"); yield return new WaitForSecondsRealtime(2f); continue; }
                        while (Screen.DebugNow < Screen.DebugFingerWordAt + 0.3f && Time.realtimeSinceStartup - tw < 12f) yield return null;
                        pouce = true;
                        yield return Shot(LotODir + "unity_main_pouce.png");
                    }
                    if (!pouce) Debug.Log("[CLIC] (pas de Pouce en 7 tours avec cette graine)");
                }
                if (hand && !index && _c.AdvanceUntil(me, v => HandFoe(v) && v.flow.combat.foes.Any(f => f.alive && CombatScreen.IsHand(f.foeId) && f.finger == 1 && f.counter > 1), 3000))
                {
                    Settle(); yield return new WaitForSecondsRealtime(1.5f);
                    index = Screen.DebugHandPose == "main_index";
                    Check(index, "c'est le tour de l'Index : planche main_index");
                    yield return Shot(LotODir + "unity_main_index.png");
                }
                if (hand && !jail && _c.AdvanceUntil(me, v => HandFoe(v) && v.flow.combat.heroes.Any(h => h.alive && h.jailed > 0), 3000))
                {
                    Settle(); yield return new WaitForSecondsRealtime(1.8f);
                    {
                        // la première capture montre un allié enfermé : si l'Index m'a pris, la prise passe à un allié le temps de l'image
                        var k0 = _c.Authority.Game.Combat;
                        var j0 = k0?.Heroes.FirstOrDefault(h => h.Jailed > 0);
                        var ally = k0?.Heroes.FirstOrDefault(h => h.Alive && k0.Heroes.IndexOf(h) != me);
                        if (j0 != null && ally != null && k0.Heroes.IndexOf(j0) == me) { ally.Jailed = j0.Jailed; j0.Jailed = 0; _c.SelectSeat(me); yield return new WaitForSecondsRealtime(1.2f); Settle(); }
                    }
                    jail = Screen.DebugJailedHero >= 0;
                    Check(jail, "l'Index a enfermé un héros : barreaux sur sa carte et étiquette « ENFERMÉ »");
                    yield return Shot(LotODir + "unity_main_enferme.png");
                    // c'est moi l'enfermé : bandeau au-dessus de la main et bouton « PASSER (ENFERMÉ) »
                    if (jail)
                    {
                        var k = _c.Authority.Game.Combat;
                        var jailedU = k?.Heroes.FirstOrDefault(h => h.Jailed > 0);
                        var meU = k != null && me < k.Heroes.Count ? k.Heroes[me] : null;
                        if (jailedU != null && meU != null && meU.Alive)
                        {
                            int turns = jailedU.Jailed;
                            jailedU.Jailed = 0; meU.Jailed = turns;
                            _c.SelectSeat(me);
                            Settle(); yield return new WaitForSecondsRealtime(1.5f);
                            Screen.DebugClear();
                            yield return Move(new Vector2(960f, 300f));
                            yield return new WaitForSecondsRealtime(0.4f);
                            bool myJail = View(me).flow.combat.heroes.Any(h => h.player == me && h.jailed > 0) && View(me).hand.All(c => !c.playable);
                            Check(myJail, "c'est moi l'enfermé : cartes injouables, bandeau et bouton « PASSER (ENFERMÉ) »");
                            Debug.Log("[CLIC] sous le bandeau d'enfermé : " + HitsAt(new Vector2(960f, 884f)) + " ; sous Fin du tour : " + HitsAt(new Vector2(1715f, 885f)));
                            yield return Shot(LotODir + "unity_main_enferme_moi.png");
                            meU.Jailed = 0; jailedU.Jailed = turns;
                            _c.SelectSeat(me);
                            yield return new WaitForSecondsRealtime(0.8f);
                        }
                    }
                }
                if (hand && !poing && _c.AdvanceUntil(me, v => HandFoe(v) && v.flow.combat.foes.Any(f => f.alive && CombatScreen.IsHand(f.foeId) && f.counter == 1), 4000))
                {
                    Settle(); yield return new WaitForSecondsRealtime(1.5f);
                    poing = Screen.DebugHandPose == "main_poing";
                    Check(poing, "la Main fermée en poing (planche main_poing)");
                    yield return Shot(LotODir + "unity_main_poing.png");
                }
            }
            Debug.Log("[CLIC] lot O : cases " + cases + ", assaut " + assault + ", familier " + familiar + ", coffre " + chest + ", chemin " + map + ", Main " + hand + ", index " + index + ", enfermé " + jail + ", poing " + poing);
            Check(pouce, "le nom du doigt « LE POUCE » s'écrit sur la carte de la Main quand elle frappe");
            // lot P : un vrai Assaut général et une mort d'ange en jouant, une carte « en Ombre », le procès-verbal à colonnes
            bool realAssault = false, death = false, shadowShot = false, pvCols = false;
            _deathP = false;
            Coroutine dw = StartCoroutine(WatchDeathP());
            var seeds2 = new Queue<int>(new[] { 3, 5, 11, 13, 21, 29, 34, 42 });
            while (seeds2.Count > 0 && !(realAssault && death && shadowShot && pvCols && _grownShot))
            {
                int seed = seeds2.Dequeue();
                _c.NewGame(seed);
                foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                Debug.Log("[CLIC] lot P : partie courte, graine " + seed);
                for (int fight = 0; fight < 6 && !(realAssault && death && shadowShot && pvCols && _grownShot); fight++)
                {
                    if (!_c.AdvanceUntil(me, v => v.phase == "Combat" && !v.over && v.flow?.combat != null && v.flow.combat.foes.Any(f => f.alive), 6000)) break;
                    Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                    // pas à pas, animé : on guette l'Assaut, la mort d'un ange, une carte en Ombre
                    int fx0 = Screen.DebugStateWords;
                    float death0 = Screen.DebugLastDeathAt;
                    for (int step = 0; step < 600; step++)
                    {
                        PlayerView pv = View(me);
                        if (pv.phase != "Combat" || pv.over) break;
                        // Loïc, 19 décembre : une carte qui a grossi en main (tours en main, Forge…) écrit son chiffre du moment, en vert
                        if (!_grownShot && pv.flow?.combat != null && pv.flow.combat.hand.Any(c => !string.IsNullOrEmpty(c.textBase) || !string.IsNullOrEmpty(c.shadowBase)))
                        {
                            var gc = pv.flow.combat.hand.First(c => !string.IsNullOrEmpty(c.textBase) || !string.IsNullOrEmpty(c.shadowBase));
                            // 1er passage du PC : la capture tombait sur la carte du chapitre, avant que le combat soit à l'écran
                            Settle(); yield return new WaitForSecondsRealtime(1.5f);
                            // 2e passage : la scène de l'Enlèvement jouait encore par-dessus le combat
                            for (float w = 0f; (Screen.DebugAbductionOpen || FilmPlayer.Playing || _c.Ui.CinematicPlaying) && w < 12f; w += 0.2f) { Settle(); yield return new WaitForSecondsRealtime(0.2f); }
                            Screen.DebugCalm(); yield return new WaitForSecondsRealtime(1.2f);
                            Check(Screen.DebugGrownFaces > 0, "une carte qui a grossi en main écrit son chiffre du moment en vert (« " + gc.textBase + " » devenu « " + gc.text + " », " + Screen.DebugGrownFaces + " face(s))");
                            Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                            // la carte se lit quand on la survole : on la lève pour la capture (le chiffre vert est dans son texte)
                            int gi = pv.flow.combat.hand.IndexOf(gc);
                            Screen.DebugHover(gi); yield return new WaitForSecondsRealtime(0.8f);
                            yield return Shot(LotODir + "unity_carte_grossie.png");
                            Screen.DebugHover(-1);
                            _grownShot = true;
                        }
                        // Loïc, 23 décembre : le chiffre change aussi sur la carte (vert s'il monte, rouge s'il baisse). Tenue au-dessus d'un ange
                        // qui porte des Entailles, ou dont la règle change le coup, la carte écrit ce qu'elle fera à cet ange.
                        if (!_aimedShot && pv.flow?.combat != null && pv.flow.combat.hand.Any(c => c.playable && c.aimed.Count > 0))
                        {
                            int ai = pv.flow.combat.hand.FindIndex(c => c.playable && c.aimed.Count > 0);
                            var ac = pv.flow.combat.hand[ai];
                            Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                            yield return new WaitForSecondsRealtime(1.5f);
                            if (Screen.DebugAim(ai, Screen.DebugUnitCenter(ac.aimed[0].target)))
                            {
                                yield return new WaitForSecondsRealtime(0.8f);
                                Check(Screen.DebugAimedText == ac.aimed[0].text, "la carte qui vise un ange écrit ce qu'elle lui fera (« " + ac.text + " » devient « " + ac.aimed[0].text + " », lu « " + Screen.DebugAimedText + " »)");
                                yield return Shot(LotODir + "unity_carte_visee.png");
                                _aimedShot = true;
                            }
                            Screen.DebugCancelAim(); Screen.DebugHover(-1);
                        }
                        if (!shadowShot && pv.flow?.combat != null && pv.flow.combat.hand.Any(c => !string.IsNullOrEmpty(c.shadowText)))
                        {
                            int si = pv.flow.combat.hand.FindIndex(c => !string.IsNullOrEmpty(c.shadowText));
                            var sc = pv.flow.combat.hand[si];
                            // revue 46 : la Main qui tombe sur le chemin, le Souffle et les coups déjà joués passaient encore sur les captures
                            Settle(); Screen.DebugCalm(); yield return new WaitForSecondsRealtime(4f); Settle(); Screen.DebugCalm(); yield return new WaitForSecondsRealtime(1.2f);
                            // Loïc, 14 décembre : le texte de la carte change en Ombre (plus de ligne ajoutée dessous), et un halo d'ombre
                            // entoure la carte du Hibou tant qu'il est en Ombre
                            Check(!string.IsNullOrEmpty(sc.shadowFull) && Screen.DebugShadowFaces > 0 && sc.shadowFull.Contains("dégâts à"),
                                "une carte du Hibou en Ombre : son texte est réécrit à sa place (« " + sc.text + " » devient « " + sc.shadowFull + " »)");
                            // Loïc, 24 décembre : en Ombre, ses coups tombent au hasard, mais l'ange est désigné d'avance et marqué à l'écran
                            var named = pv.flow.combat.hand.Where(c => (c.shadowFull ?? "").Contains("ange désigné")).ToList();
                            int struck = pv.flow.combat.foes.Where(x => x.alive && x.shadowBy >= 0).Select(x => x.id).DefaultIfEmpty(-1).First();
                            Check(named.All(c => c.fallsOn == struck && c.aim != 1), "en Ombre, chaque carte qui frappe « l'ange désigné » tombe sur lui sans qu'on vise (" + named.Count + " carte(s), ange " + struck + ")");
                            Check(struck >= 0 && Screen.DebugDesignated == struck, "l'ange désigné porte le sceau du Hibou à l'écran (ange " + struck + ", sceau sur " + Screen.DebugDesignated + ")");
                            // et l'illustration des cartes que l'Ombre change passe à sa version d'Ombre
                            Check(Screen.DebugShadowArt.EndsWith("_ombre"), "une carte changée par l'Ombre prend son image d'Ombre (« " + Screen.DebugShadowArt + " »)");
                            bool inShadow = pv.flow.combat.heroes.Any(h => h.id == pv.flow.combat.myHero && h.shadow);
                            if (inShadow)
                            {
                                float ts = Time.realtimeSinceStartup; while (Screen.DebugShadowHaloAlpha < 0.6f && Time.realtimeSinceStartup - ts < 4f) yield return null;
                                Check(Screen.DebugShadowHalos >= 1, "le Hibou en Ombre : un halo d'ombre autour de sa carte (" + Screen.DebugShadowHalos + " halo, volutes à " + Screen.DebugShadowHaloAlpha.ToString("0.00") + ")");
                                Check(Screen.DebugShadowBorders >= 1, "le Hibou en Ombre : le bord de sa carte rongé d'encre (" + Screen.DebugShadowBorders + " bord)");
                                Check(Screen.DebugOwlSheet.EndsWith("_ombre"), "le Hibou en Ombre : son portrait change aussi (« " + Screen.DebugOwlSheet + " »)");
                                // 18 décembre : un robot montrait une fiche au même moment, son billet couvrait le Hibou sur les deux captures
                                Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                                SendMouse(new Vector2(1500f, 200f), false, false); yield return new WaitForSecondsRealtime(0.2f);
                                yield return Shot(LotODir + "unity_halo_ombre.png");
                            }
                            Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                            Screen.DebugHover(si);
                            yield return new WaitForSecondsRealtime(0.8f);
                            yield return Shot(LotODir + "unity_texte_ombre.png");
                            // 24 décembre : le compteur du tour (« 23 dégâts ») passait devant la carte levée et sa bulle ; il s'efface quand on lit dessous
                            foreach (var h in pv.flow.combat.heroes) if (h.alive) Juice.Chain(h.id, new Vector2(960f, 760f), 3, 23);
                            yield return new WaitForSecondsRealtime(0.5f);
                            Check(Juice.DebugChainsOverReading == 0, "aucun compteur du tour devant la carte levée ni sa bulle (" + Juice.DebugChainsAway + " effacé(s), " + Juice.DebugChainsOverReading + " devant)");
                            Juice.ClearChains();
                            // la carte survolée allume l'ange sur qui elle tombera
                            int fi = pv.flow.combat.hand.FindIndex(c => c.fallsOn >= 0);
                            if (fi >= 0)
                            {
                                Screen.DebugHover(fi);
                                yield return new WaitForSecondsRealtime(0.8f);
                                Check(Screen.ShadowFocus() == struck, "la carte survolée allume l'ange désigné (" + Screen.ShadowFocus() + ")");
                                yield return Shot(LotODir + "unity_ange_designe.png");
                            }
                            Screen.DebugHover(-1);
                            shadowShot = true;
                        }
                        // le même, avec plusieurs anges debout (la première capture se joue souvent contre la Main de Dieu, seule en face)
                        if (!_manyShot && pv.flow?.combat != null && pv.flow.combat.foes.Count(x => x.alive) >= 2 && pv.flow.combat.hand.Any(c => c.fallsOn >= 0))
                        {
                            _manyShot = true;
                            Settle(); Screen.DebugCalm(); yield return new WaitForSecondsRealtime(3f); Settle(); Screen.DebugCalm(); yield return new WaitForSecondsRealtime(1f);
                            Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                            Screen.DebugHover(pv.flow.combat.hand.FindIndex(c => c.fallsOn >= 0));
                            yield return new WaitForSecondsRealtime(0.8f);
                            Check(!Screen.DebugSealCovered(), "le sceau du Hibou et le portrait du héros choisi par l'ange ne se cachent pas");
                            yield return Shot(LotODir + "unity_ange_designe_plusieurs.png");
                            Screen.DebugHover(-1);
                        }
                        if (!_c.StepAll()) break;
                        yield return null; yield return null;
                        // (l'Assaut général est retiré : on guette à la place le mot d'un état qui arrive)
                        if (!realAssault && Screen.DebugStateWords > fx0)
                        {
                            realAssault = true;
                            Check(true, "en jouant, un état qui arrive s'écrit sur la carte (« " + Screen.DebugLastStateWord + " »)");
                        }
                        if (false)
                        {
                            float at = Screen.DebugLastDeathAt;
                            while (Screen.DebugNow < at + 0.4f) yield return null;
                            yield return Shot(LotODir + "unity_mort_ange.png");
                            death = true;
                            Check(true, "un ange tombe : sa planche de mort à l'encre (" + Screen.DebugLastDeath + ")");
                            yield return new WaitForSecondsRealtime(0.5f);
                        }
                        if (step % 20 == 19) yield return new WaitForSecondsRealtime(0.3f);
                    }
                    // le procès-verbal du combat gagné, s'il a les colonnes « a fait attendre » ou « a couvert »
                    if (_c.AdvanceUntil(me, v => v.over || v.phase == "Combat" || (v.phase == "Reward" && v.rewardPending), 3000) && View(me).phase == "Reward" && View(me).hasFlow && View(me).flow.clues)
                    {
                        var reps = View(me).flow.reports;
                        var last = reps.Count > 0 ? reps[reps.Count - 1] : null;
                        if (!pvCols && last != null && last.rows.Any(r => r.heldUp != 0 || r.cover != 0))
                        {
                            Settle(); { float p0 = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - p0 < 6f) { Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); Screen.DebugSkipFinale(); if (Time.realtimeSinceStartup - p0 > 1.2f && !Screen.DebugFinaleHolding) break; yield return new WaitForSecondsRealtime(0.3f); } } // le dernier coup ne retient pas la feuille
                            yield return new WaitForSecondsRealtime(2.6f);
                            pvCols = Screen.DebugPvShown && Screen.DebugReportCols > 5;
                            Check(pvCols, "le procès-verbal montre « a fait attendre » / « a couvert » (" + Screen.DebugReportCols + " colonnes ; feuille " + Screen.DebugPvShown + ", dernier coup en cours " + Screen.DebugFinaleHolding + ", phase " + View(me).phase + ", lignes " + last.rows.Count + ")");
                            Screen.DebugMap(false); Screen.DebugClosePopup(); Settle(); yield return new WaitForSecondsRealtime(1.2f); Screen.DebugClosePopup(); yield return new WaitForSecondsRealtime(2.4f); // la carte du chapitre (« la Main s'abat », 2,2 s, relancée par la ligne qui arrive au redessin) se referme en fondu
                            yield return Shot("../indices/unity_proces_verbal_colonnes.png");
                        }
                    }
                }
            }
            StopCoroutine(dw);
            death = _deathP;
            if (death) Check(true, "un ange tombe : sa planche de mort à l'encre, en cours d'animation");
            Debug.Log("[CLIC] lot P : assaut vrai " + realAssault + ", mort " + death + ", ombre " + shadowShot + ", procès-verbal à colonnes " + pvCols);
            _c.fullGame = full;
        }

        /// <summary>
        /// Lot R : le Conseil d'après gardien (Docs/CONSEIL.md). Les robots sont coupés pendant le Conseil : les autres sièges votent
        /// par le test (ils m'élisent Chef, pour essayer la Réquisition), moi à la souris. Un écran et une capture par étape.
        /// </summary>
        private IEnumerator LotConseil(int me)
        {
            var cat = Deck.Rules.Arcana.ArcanaContent.Build();
            var artMissing = cat.Atouts.Where(id => Resources.Load<Texture2D>("CardArt/" + id) == null).ToList();
            Check(cat.Atouts.Count > 0 && artMissing.Count == 0, "les " + cat.Atouts.Count + " Atouts ont leur image" + (artMissing.Count > 0 ? " (manquent : " + string.Join(", ", artMissing) + ")" : ""));
            bool full = _c.fullGame, bots = _c.botsForOtherSeats, was = ArcanaAuthority.CouncilScreens;
            _c.fullGame = false;
            ArcanaAuthority.CouncilScreens = true;
            System.Func<PlayerView, int, bool> at = (v, st) => v.hasFlow && !v.over && v.flow.phase == 9 && v.flow.council.stage == st;
            System.Func<int, int, PlayerIntent> vote = (p, a) => PlayerIntent.Flow(p, Deck.Rules.Flow.IntentKind.Council, a);
            bool met = false;
            var seeds = new Queue<int>(new[] { 3, 5, 11, 13, 21, 29, 34, 42 });
            while (seeds.Count > 0 && !met)
            {
                int seed = seeds.Dequeue();
                _c.botsForOtherSeats = bots;
                _c.NewGame(seed);
                foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                if (!_c.AdvanceUntil(me, v => at(v, 0))) { Debug.Log("[CLIC] lot R : pas de Conseil avec la graine " + seed); continue; }
                met = true;
                Debug.Log("[CLIC] lot R : le Conseil, partie courte, graine " + seed);
                _c.botsForOtherSeats = false;
                var others = _c.Authority.Players.Where(p => p != me).ToList();

                // 0. le Bilan
                yield return new WaitForSecondsRealtime(1.0f);
                Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return Move(new Vector2(960f, 330f)); yield return new WaitForSecondsRealtime(1.0f); // l'étape finit d'apparaître
                Check(Screen.DebugCouncilScreen == "conseil:0", "le Conseil s'ouvre sur le Bilan");
                Check(View(me).flow.council.rows.Count == View(me).flow.playerCount && View(me).flow.council.titles.Count == 3, "le Bilan : une ligne par joueur, trois titres");
                Check(Screen.DebugCouncilCols == 5, "le Bilan : cinq colonnes avec picto et barre (" + Screen.DebugCouncilCols + ")");
                yield return Shot("../conseil/unity_bilan.png");
                bool hasVu = Screen.DebugCouncilSpots.TryGetValue("vu", out Vector2 vu);
                if (hasVu) { yield return Click(vu); yield return new WaitForSecondsRealtime(0.4f); }
                if (View(me).flow.council.myVote == -2 && at(View(me), 0)) Debug.Log("[CLIC] lot R : « vu » sans effet (bouton trouvé " + hasVu + (hasVu ? " en " + vu : "") + ", sous la souris : " + HitsAt(vu) + ", écran " + Screen.DebugCouncilScreen + ", popup " + Screen.DebugClueScreen + ")");
                Check(View(me).flow.council.myVote != -2 || !at(View(me), 0), "« vu » : j'ai lu le Bilan");
                foreach (int p in others) _c.Authority.Submit(vote(p, 0));
                _c.SelectSeat(me);

                // 1. le Chef : les autres m'élisent (sauf si je suis le Tire-au-flanc, qu'on ne peut pas élire)
                yield return new WaitForSecondsRealtime(1.4f); // les cartes entrent en marchant dans la salle du Conseil
                Check(at(View(me), 1) && Screen.DebugCouncilScreen == "conseil:1", "étape 2 : l'élection du Chef");
                var keys = Screen.DebugVoteCards.Keys.ToList();
                Check(keys.Count > 0 && !Screen.DebugVoteCards.ContainsKey(me), "le Chef : je vote pour un autre, jamais pour moi");
                foreach (int p in others)
                {
                    var mine = View(p).flow.council.candidates.FirstOrDefault(o => o.index == me && o.allowed);
                    var any = View(p).flow.council.candidates.FirstOrDefault(o => o.index >= 0 && o.allowed);
                    if (mine != null || any != null) _c.Authority.Submit(vote(p, mine != null ? me : any.index));
                }
                _c.SelectSeat(me);
                yield return new WaitForSecondsRealtime(0.5f);
                Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return Move(new Vector2(960f, 330f)); yield return new WaitForSecondsRealtime(1.0f); // l'étape finit d'apparaître
                yield return Shot("../conseil/unity_chef.png");
                { int toys0 = Screen.DebugToyClicks; yield return Click(new Vector2(1800f, 232f)); yield return new WaitForSecondsRealtime(0.4f); Check(Screen.DebugToyClicks > toys0 && Screen.DebugToyLast == "bougie_conseil", "Conseil : un clic sur la bougie la souffle (« " + Screen.DebugToyLast + " »)"); yield return Shot("../conseil/unity_bougie_soufflee.png"); yield return Move(new Vector2(960f, 330f)); }
                if (keys.Count > 0) { yield return Click(Screen.DebugVoteCards[keys[0]]); yield return new WaitForSecondsRealtime(0.5f); }
                Check(!at(View(me), 1) && View(me).flow.chief >= 0, "mon vote posé : un Chef est élu");

                // 2. les Atouts : un vote par carte
                int rounds = 0;
                while (at(View(me), 2) && rounds++ < 4)
                {
                    yield return new WaitForSecondsRealtime(0.6f);
                    int cur = View(me).flow.council.atoutIndex;
                    if (rounds == 1)
                    {
                        Check(Screen.DebugCouncilScreen == "conseil:2", "étape 3 : un Atout sur la table");
                        Check(View(me).flow.council.atouts.Count > 0 && View(me).flow.council.atouts.All(a => a.atout && a.classId == "atout"), "les Atouts portent leur cadre à quatre couleurs");
                    }
                    foreach (int p in others)
                    {
                        var any = View(p).flow.council.candidates.FirstOrDefault(o => o.index >= 0 && o.allowed);
                        if (any != null) _c.Authority.Submit(vote(p, any.index));
                    }
                    _c.SelectSeat(me);
                    yield return new WaitForSecondsRealtime(0.5f);
                    Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return Move(new Vector2(960f, 330f)); yield return new WaitForSecondsRealtime(1.0f); // l'étape finit d'apparaître
                    if (rounds == 1) yield return Shot("../conseil/unity_atout.png");
                    var k2 = Screen.DebugVoteCards.Keys.ToList();
                    if (k2.Count == 0) { Check(false, "Atouts : une carte à cliquer pour voter"); break; }
                    yield return Click(Screen.DebugVoteCards[k2[0]]);
                    yield return new WaitForSecondsRealtime(0.5f);
                    Check(!(at(View(me), 2) && View(me).flow.council.atoutIndex == cur), "mon vote posé : l'Atout est donné");
                }

                // 3. la Réquisition : les decks ouverts ; si je suis le Chef, je prends une carte et je la donne
                if (at(View(me), 3))
                {
                    yield return new WaitForSecondsRealtime(0.6f);
                    Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return Move(new Vector2(960f, 330f)); yield return new WaitForSecondsRealtime(1.0f); // l'étape finit d'apparaître
                    Check(Screen.DebugCouncilScreen == "conseil:3" && View(me).flow.council.decks.Count == View(me).flow.playerCount, "étape 4 : la Réquisition, tous les decks ouverts");
                    if (View(me).flow.council.iAct)
                    {
                        string spot = Screen.DebugCouncilSpots.Keys.FirstOrDefault(k => k.StartsWith("carte:"));
                        Check(spot != null, "le Chef a des cartes à prendre");
                        if (spot != null)
                        {
                            yield return Click(Screen.DebugCouncilSpots[spot]);
                            yield return new WaitForSecondsRealtime(0.5f);
                            bool byMouse = Screen.DebugReqFrom >= 0;
                            if (!byMouse) { string[] q = spot.Split(':'); Screen.DebugReqPick(int.Parse(q[1]), int.Parse(q[2])); yield return new WaitForSecondsRealtime(0.3f); }
                            Check(byMouse, "clic sur une carte d'un deck : le Chef la tient");
                            yield return Move(new Vector2(960f, 210f)); yield return new WaitForSecondsRealtime(0.8f);
                            yield return Shot("../conseil/unity_requisition.png");
                            var pour = Screen.DebugCouncilSpots.Where(kv => kv.Key.StartsWith("pour:")).Select(kv => kv.Value).ToList();
                            Check(pour.Count > 0, "le Chef voit à qui il peut la donner");
                            if (pour.Count > 0) { yield return Click(pour[0]); yield return new WaitForSecondsRealtime(0.5f); }
                            Check(!at(View(me), 3), "la Réquisition est faite");
                        }
                    }
                    else
                    {
                        yield return Move(new Vector2(960f, 210f)); yield return new WaitForSecondsRealtime(0.8f);
                        yield return Shot("../conseil/unity_requisition.png");
                        _c.AdvanceUntil(me, v => !at(v, 3));
                    }
                }
                else Check(false, "la Réquisition suit les Atouts");

                // 4. le Soupçon : les autres s'épinglent entre eux, je glisse ma fiche blanche
                if (at(View(me), 4))
                {
                    yield return new WaitForSecondsRealtime(0.6f);
                    Check(Screen.DebugCouncilScreen == "conseil:4", "étape 5 : le Soupçon");
                    foreach (int p in others) _c.Authority.Submit(vote(p, others.First(o => o != p)));
                    _c.SelectSeat(me);
                    yield return new WaitForSecondsRealtime(0.5f);
                    Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return Move(new Vector2(960f, 330f)); yield return new WaitForSecondsRealtime(1.0f); // l'étape finit d'apparaître
                    yield return Shot("../conseil/unity_soupcon.png");
                    yield return Click(Screen.DebugBlankSlot);
                    yield return new WaitForSecondsRealtime(0.8f);
                    Check(!(View(me).hasFlow && View(me).flow.phase == 9), "ma fiche blanche glissée : le Conseil se lève");
                    if (others.Count >= 3) Check(View(me).flow.watched == others[0], "le plus épinglé passe sous surveillance");
                    yield return new WaitForSecondsRealtime(1.0f);
                    yield return Shot("../conseil/unity_compte_rendu.png");
                    Screen.DebugDismissNotice();
                }
                else Check(false, "le Soupçon suit la Réquisition");

                // au combat suivant, la main du joueur surveillé se voit
                _c.botsForOtherSeats = bots;
                if (View(me).flow.watched >= 0 && _c.AdvanceUntil(me, v => v.hasFlow && !v.over && v.phase == "Combat" && v.flow.combat.heroes.Any(h => h.open && h.openHand.Count > 0)))
                {
                    yield return new WaitForSecondsRealtime(1.5f);
                    Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return Move(new Vector2(960f, 330f)); yield return new WaitForSecondsRealtime(1.0f); // l'étape finit d'apparaître
                    Check(Screen.DebugOpenHands > 0, "en combat, la main du joueur sous surveillance est montrée à la table");
                    yield return Shot("../conseil/unity_main_a_decouvert.png");
                }
            }
            Check(met, "une partie courte arrive jusqu'au Conseil");
            _c.fullGame = full;
            _c.botsForOtherSeats = bots;
            ArcanaAuthority.CouncilScreens = was;
        }

        // ------------------------------------------------------------------ lot BEAU : la galerie de tout le jeu (12 décembre)

        /// <summary>
        /// Lot BEAU (« -deck-click-lots BEAU », sur demande seulement ; demande de Loïc du 12 décembre : « je veux que tout soit plus beau »).
        /// Il ne contrôle presque rien, il CAPTURE : une image JPEG (qualité 88, 1920 x 1080) par écran du jeu, dans
        /// ArtDirection/beau/&lt;dossier&gt;/. Le dossier se choisit avec « -deck-beau-dossier apres » (« avant » sans l'argument ; un chemin
        /// complet est pris tel quel) : le même lot, relancé après les retouches, donne les images « après » sous les mêmes noms.
        /// Les parties se jouent comme « JOUER » dans le vrai jeu (grande carte, partie complète), sauf l'enquête (épreuve, Veillée,
        /// tribunal), prise sur l'ancienne carte comme dans le test complet. Chaque partie du lot est à part : si l'une
        /// casse, les autres passent quand même. Le titre, le choix du héros et la table en ligne ne sont pas dans cette scène : ils
        /// viennent de « -deck-title-shots » (voir Tools/beau-captures.sh, qui lance les deux et range tout au même endroit).
        /// </summary>
        private string _beau;
        private int _beauCombats;
        private readonly List<string> _beauShots = new List<string>();
        private readonly List<string> _beauMissed = new List<string>();
        private readonly HashSet<string> _beauSeen = new HashSet<string>();
        private static readonly string[] BeauEvents = { "guichet", "offrande", "serrure", "balance", "fez", "reptiliens", "terre_plate", "illuminati",
            "agartha", "archives", "couronnement", "backrooms", "jugement" };

        private static string BeauDirFromArgs(string sub = "avant")
        {
            string[] a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-deck-beau-dossier") sub = a[i + 1];
            if (Path.IsPathRooted(sub)) return sub;
            // le jeu exporté : Build/Melchisedec_Data ; l'éditeur : Unity/Assets. Deux crans au-dessus, c'est le dépôt.
            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "ArtDirection", "beau", sub));
        }

        private static string BeauSlug(string s)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char ch in (s ?? "").ToLowerInvariant().Normalize(System.Text.NormalizationForm.FormD))
            {
                if ((ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9')) sb.Append(ch);
                else if (ch == ' ' || ch == '-' || ch == '_' || ch == '\'' || ch == '’') sb.Append('_');
            }
            return sb.ToString().Trim('_');
        }

        private IEnumerator B(string name, bool waitStep = true) { yield return Shot(name + ".jpg", waitStep); }

        /// <summary>Une capture au survol : la souris reste où elle est pendant la photo (sinon elle est rangée hors de l'écran, et la bulle s'en va).</summary>
        private IEnumerator BHover(string name, Vector2 at, float wait = 1.2f)
        {
            SendMouse(at, false, false); yield return Frames(3);
            Screen.SimulatedPointer = at;
            yield return new WaitForSecondsRealtime(wait);
            Debug.Log("[CLIC] BEAU : survol " + name + " : " + Screen.DebugTipBoxes + " bulle(s), « " + Screen.DebugTipLastTitle + " »");
            yield return B(name);
            Screen.SimulatedPointer = null;
        }

        private void BeauMiss(string what) { _beauMissed.Add(what); Debug.Log("[CLIC] BEAU : SAUTÉ : " + what); }

        private void BeauAccept() { foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p); }

        private void BeauFresh(int seed)
        {
            _c.NewGame(seed);
            BeauAccept(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
        }

        /// <summary>La sorte du combat en cours : « sous_boss » (il garde la Porte), « gardien » (élite) ou « anges ».</summary>
        private string BeauKind(string encounterId)
        {
            var cat = _c.Authority.Game.Cat;
            if (string.IsNullOrEmpty(encounterId) || !cat.Encounters.TryGetValue(encounterId, out var e)) return "anges";
            return e.Boss ? "sous_boss" : e.Elite ? "gardien" : "anges";
        }

        private int BeauPoss() => _c.Authority.Game.Run.Possessed;

        /// <summary>Le siège à montrer : celui demandé s'il est loyal, sinon un autre (le possédé a ses boutons et voit toute la carte).</summary>
        private int BeauLoyal(int prefer) { int q = BeauPoss(); return prefer != q ? prefer : _c.Authority.Players.First(p => p != q); }

        /// <summary>Les héros ne tombent pas (la partie de robots va au bout) ; fast : les anges n'ont plus qu'un PV (les combats déjà pris passent vite).</summary>
        private void BeauImmortal(bool fast)
        {
            var k = _c.Authority.Game != null ? _c.Authority.Game.Combat : null;
            if (k == null || k.Over) return;
            foreach (var h in k.Heroes) if (h.Hp > 0) h.Hp = h.MaxHp;
            if (fast) foreach (var foe in k.Foes) if (foe.Hp > 0) foe.Hp = 1;
        }

        /// <summary>La table tombe : les héros à 1 PV sans armure, les anges à leur plein.</summary>
        private void BeauDoom()
        {
            var k = _c.Authority.Game != null ? _c.Authority.Game.Combat : null;
            if (k == null || k.Over) return;
            foreach (var h in k.Heroes) if (h.Hp > 0) { h.Hp = 1; h.Armor = 0; }
            foreach (var foe in k.Foes) if (foe.Hp > 0) foe.Hp = foe.MaxHp;
        }

        /// <summary>Tout ce qui passe devant l'écran s'en va (cinématique, soucoupe, trophée, souvenir, bandeau de menace, scène du pas), puis on attend.</summary>
        private IEnumerator BeauCalm(float wait, bool keepNotice = false)
        {
            BeauAccept();
            for (float w = 0f; (_c.Ui.CinematicPlaying || FilmPlayer.Playing || Screen.DebugAbductionOpen || Screen.TrophyOpen) && w < 15f; w += 0.2f) { _c.Ui.SkipCinematic(); yield return new WaitForSecondsRealtime(0.2f); }
            if (_c.Ui.Entracte != null) _c.Ui.Entracte.Skip();
            if (!keepNotice) Screen.DebugDismissNotice();
            Screen.DebugCloseMemory();
            yield return new WaitForSecondsRealtime(wait);
            for (float w = 0f; (Screen.DebugOmenOpen || Screen.DebugGridStepOpen || _c.Ui.CinematicPlaying) && w < 8f; w += 0.2f) { _c.Ui.SkipCinematic(); yield return new WaitForSecondsRealtime(0.2f); }
            BeauAccept();
            if (!keepNotice) Screen.DebugDismissNotice();
            Screen.DebugCloseMemory();
            yield return null;
        }

        /// <summary>Joue une partie du lot pas à pas : une erreur dedans s'écrit au journal et n'arrête que cette partie.</summary>
        private IEnumerator BeauSafe(string name, IEnumerator part)
        {
            var stack = new Stack<IEnumerator>();
            stack.Push(part);
            while (stack.Count > 0)
            {
                object cur = null; bool moved;
                try { moved = stack.Peek().MoveNext(); if (moved) cur = stack.Peek().Current; }
                catch (System.Exception e) { BeauMiss("la suite de « " + name + " » (erreur : " + e.GetType().Name + " : " + e.Message + ")"); Debug.Log("[CLIC] BEAU : " + e); yield break; }
                if (!moved) { stack.Pop(); continue; }
                if (cur is IEnumerator inner) { stack.Push(inner); continue; }
                yield return cur;
            }
        }

        // ------------------------------------------------------------------ lot CU : le curseur du jeu (la main d'ange à l'œil)
        // « -deck-click-lots CU » : pendant le lot, la main se montre (GameCursor.ForceShow) ; captures rapprochées et écrans dans <dossier>/curseur/.

        private static readonly string[] GazeNames = { "au centre", "à droite", "en haut à droite", "en haut", "en haut à gauche", "à gauche", "en bas à gauche", "en bas", "en bas à droite" };
        private static string Gz(int d) => d >= 0 && d < GazeNames.Length ? GazeNames[d] : "?";

        /// <summary>Capture l'écran (toile du curseur comprise, ce que Shot ne voit pas) : un gros plan autour du bout du doigt et l'écran entier.</summary>
        private IEnumerator Grab(string name, GameCursor gc)
        {
            yield return new WaitForEndOfFrame();
            Texture2D full = ScreenCapture.CaptureScreenshotAsTexture();
            Vector2 tip = gc.DebugTip;
            int w = Mathf.Min(320, full.width), h = Mathf.Min(220, full.height);
            int x0 = Mathf.Clamp(Mathf.RoundToInt(tip.x) - 110, 0, full.width - w), y0 = Mathf.Clamp(Mathf.RoundToInt(tip.y) - 150, 0, full.height - h);
            var crop = new Texture2D(w, h, TextureFormat.RGB24, false);
            crop.SetPixels(full.GetPixels(x0, y0, w, h));
            crop.Apply();
            string d = Path.Combine(_dir, "curseur");
            Directory.CreateDirectory(d);
            File.WriteAllBytes(Path.Combine(d, name + ".png"), crop.EncodeToPNG());
            File.WriteAllBytes(Path.Combine(d, name + "_ecran.jpg"), full.EncodeToJPG(90));
            Destroy(crop);
            Destroy(full);
        }

        /// <summary>
        /// Lot FD : les 33 fonds de combat du Livre (PR 33), chacun posé sous un vrai combat (CombatScreen.DebugForceFightBack),
        /// une capture par lieu dans « fonds/ » pour voir que rien ne passe derrière les cartes.
        /// </summary>
        private IEnumerator LotFonds(int me)
        {
            // Partie complète sur l'ancienne carte : chaque rencontre y porte son lieu (ch1_a…), donc le combat a son propre fond à
            // retrouver une fois le forçage levé (une partie courte commence par un combat sans lieu peint : le contrôle final échouait).
            bool bots = _c.botsForOtherSeats, full = _c.fullGame, grand = ArcanaAuthority.GrandMapMode;
            ArcanaAuthority.GrandMapMode = false;
            _c.fullGame = true;
            _c.botsForOtherSeats = false;
            _c.NewGame(17);
            foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
            if (!_c.AdvanceUntil(me, v => v.phase == "Combat" && !v.over && v.hand.Count > 0 && !v.endedTurn))
            {
                Check(false, "lot FD : un combat commence");
                _c.botsForOtherSeats = bots; _c.fullGame = full; ArcanaAuthority.GrandMapMode = grand;
                yield break;
            }
            var fight = View(me).flow != null ? View(me).flow.combat : null;
            string fid = fight == null ? "" : fight.final ? "final" : (fight.encounterId ?? "");
            string own = fid == "ch4_main" || fid == "main_de_dieu" ? "main" : fid == "diable" ? "final" : fid;
            yield return new WaitForSecondsRealtime(2.5f);
            Settle(); Screen.DebugCloseMemory();
            yield return new WaitForSecondsRealtime(0.5f);
            int ok = 0;
            var wrong = new List<string>();
            foreach (string key in CombatScreen.FightBackKeys)
            {
                CombatScreen.DebugForceFightBack = key;
                _c.SelectSeat(me);
                yield return new WaitForSecondsRealtime(0.4f);
                if (Screen.DebugFightBack == key) ok++; else wrong.Add(key + " (à l'écran : « " + Screen.DebugFightBack + " »)");
                yield return Shot("../fonds/unity_fond_" + key + ".png");
            }
            CombatScreen.DebugForceFightBack = "";
            _c.SelectSeat(me);
            yield return null;
            Check(ok == CombatScreen.FightBackKeys.Length, "lot FD : les " + CombatScreen.FightBackKeys.Length + " fonds de combat se posent chacun sous un combat (" + ok + " posés" + (wrong.Count > 0 ? " ; ratés : " + string.Join(", ", wrong) : "") + ")");
            Check(own.Length > 0 && Screen.DebugFightBack == own, "lot FD : sans le forçage, le combat retrouve son propre lieu (« " + Screen.DebugFightBack + " », attendu « " + own + " »)");
            _c.botsForOtherSeats = bots; _c.fullGame = full; ArcanaAuthority.GrandMapMode = grand;
        }

        /// <summary>Les états écrits sous une carte, tels que l'écran les a posés (« FORCE 2, ENGOURDI 1 »), vide s'il n'y en a pas.</summary>
        private string StatesOf(string who, int id)
        {
            string head = who + " " + id + " : ";
            foreach (string part in Screen.DebugStateLine.Split(new[] { " | " }, System.StringSplitOptions.None))
                if (part.StartsWith(head)) return part.Substring(head.Length);
            return "";
        }

        /// <summary>
        /// Lot VX : les cinq Voix du possédé, au clic (demande du 13 décembre : « FAUX PAS puis un ange → pastille Force +2 »).
        /// Le bouton POUVOIRS, la Voix dans la feuille noire, puis sa cible ; chaque fois, l'effet dans les règles, la charge dépensée,
        /// la pastille sous la carte quand il y en a une, et une capture.
        /// </summary>
        private IEnumerator LotVoix(int me)
        {
            const string dir = "../voix/";
            bool bots = _c.botsForOtherSeats, full = _c.fullGame, botsReveal = Deck.Rules.Flow.ArcanaGame.BotsReveal;
            _c.fullGame = false;
            _c.botsForOtherSeats = false;
            Deck.Rules.Flow.ArcanaGame.BotsReveal = false;
            int poss = -1;
            bool ready = false;
            for (int seed = 3; seed <= 24 && !ready; seed++)
            {
                _c.NewGame(seed);
                foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                var possList = _c.Authority.Players.Where(p => View(p).isTraitor || (View(p).hasFlow && View(p).flow != null && View(p).flow.possessed)).ToList();
                if (possList.Count == 0) continue;
                poss = possList[0];
                ready = _c.AdvanceUntil(poss, v => v.over || (v.phase == "Combat" && !v.endedTurn && v.hand.Count > 0 && v.isTraitor && v.powers.Count == 5
                    && v.monsters.Count(m => m.alive) >= 2 && !(v.hasFlow && v.flow != null && (v.flow.combat.final || v.flow.combat.duel))), 6000) && !View(poss).over;
            }
            if (!ready)
            {
                Check(false, "lot VX : le possédé arrive à un combat contre au moins deux anges, avec ses Voix");
                _c.botsForOtherSeats = bots; _c.fullGame = full; Deck.Rules.Flow.ArcanaGame.BotsReveal = botsReveal;
                yield break;
            }
            _c.SelectSeat(poss); Settle(); yield return new WaitForSecondsRealtime(1.5f); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
            for (float w = 0f; (Screen.DebugAbductionOpen || _c.Ui.CinematicPlaying) && w < 8f; w += 0.2f) { _c.Ui.SkipCinematic(); yield return new WaitForSecondsRealtime(0.2f); }
            Deck.Rules.Arcana.ArcanaCombat k = _c.Authority.Game.Combat;
            Deck.Rules.Arcana.HeroUnit rogue = k.Heroes.FirstOrDefault(h => h.Possessed);
            if (rogue == null) { Check(false, "lot VX : le possédé est dans le combat"); _c.botsForOtherSeats = bots; _c.fullGame = full; Deck.Rules.Flow.ArcanaGame.BotsReveal = botsReveal; yield break; }
            // cinq charges pour l'essai (il en a trois par combat), pas de silence des rangs, et un ange marqué pour Parjure
            rogue.Voices = 5;
            k.VoiceShieldRound = -1;
            Deck.Rules.Arcana.FoeUnit marked = k.Foes.Where(f => f.Alive).OrderByDescending(f => f.Marks.Sum()).First();
            if (marked.Marks.Sum() == 0) marked.Marks[0] = 6;
            _c.SelectSeat(poss); yield return new WaitForSecondsRealtime(0.6f);
            Check(View(poss).canUsePower && View(poss).traitorCharges == 5, "lot VX : le bouton POUVOIRS est là, avec ses charges (« " + Screen.DebugTargetStage("pouvoirs") + " », " + View(poss).traitorCharges + " charges)");

            string[] slugs = { "murmure", "grippe", "parjure", "faux_pas", "malefice" };
            int[] order = { 3, 0, 2, 1, 4 }; // Faux pas d'abord : c'est celui que Loïc a vu ne pas marcher
            bool popupShot = false;
            foreach (int vi in order)
            {
                PlayerView pv = View(poss);
                string label = Deck.Rules.Flow.FlowContent.VoiceNames[vi];
                var opt = pv.powers.FirstOrDefault(o => o.index == vi);
                if (opt == null || !opt.allowed || opt.targets == null || opt.targets.Count == 0)
                {
                    Check(false, "lot VX : « " + label + " » est permise et a une cible (" + (opt == null ? "absente" : "permise " + opt.allowed + ", " + (opt.targets != null ? opt.targets.Count : 0) + " cibles") + ")");
                    continue;
                }
                bool onFoe = vi == 0 || vi == 2 || vi == 3;
                int target = vi == 2 && opt.targets.Contains(marked.Id) ? marked.Id : opt.targets[0];
                if (!onFoe) { var others = opt.targets.Where(t => t != rogue.Id).ToList(); if (others.Count > 0) target = others[0]; } // sur un autre héros que lui
                Deck.Rules.Arcana.FoeUnit tf = onFoe ? k.Foes.FirstOrDefault(f => f.Id == target) : null;
                Deck.Rules.Arcana.HeroUnit th = onFoe ? null : k.Heroes.FirstOrDefault(h => h.Id == target);
                int force0 = tf != null ? tf.Force : 0, armor0 = tf != null ? tf.Armor : 0, marks0 = tf != null ? tf.Marks.Sum() : 0;
                int energy0 = th != null ? th.EnergyNext : 0, draw0 = th != null ? th.Draw.Count : 0, charges0 = pv.traitorCharges;

                // 1) le bouton POUVOIRS ouvre la feuille noire
                yield return Click(Screen.DebugTargetStage("pouvoirs"));
                yield return new WaitForSecondsRealtime(0.5f);
                Vector2 vp = Screen.DebugTargetStage("pouvoir_" + vi);
                if (vp.x < -900f) { Check(false, "lot VX : la feuille des pouvoirs s'ouvre et propose « " + label + " » (" + HitsAt(Screen.DebugTargetStage("pouvoirs")) + ")"); continue; }
                if (!popupShot) { popupShot = true; yield return Shot(dir + "unity_voix_0_feuille.png"); }
                // 2) la Voix, puis 3) sa cible
                yield return Click(vp);
                yield return new WaitForSecondsRealtime(0.35f);
                Vector2 tp = Screen.DebugUnitCenter(target);
                yield return Click(tp);
                for (float w = 0f; View(poss).traitorCharges == charges0 && w < 3f; w += 0.1f) yield return new WaitForSecondsRealtime(0.1f);
                yield return new WaitForSecondsRealtime(1.4f);
                PlayerView after = View(poss);
                bool spent = after.traitorCharges == charges0 - 1;
                string states = StatesOf(onFoe ? "ange" : "héros", target);
                switch (vi)
                {
                    case 3:
                        Check(spent && tf.Force == force0 + 2 && states.IndexOf("FORCE " + tf.Force, System.StringComparison.OrdinalIgnoreCase) >= 0,
                            "lot VX : Faux pas sur un ange, puis sa pastille Force +2 (Force " + force0 + " → " + tf.Force + ", sous sa carte : « " + states + " », charges " + charges0 + " → " + after.traitorCharges + ")");
                        break;
                    case 0:
                        Check(spent && tf.Armor >= armor0 + 10, "lot VX : Murmure donne 10 Armure à un ange (" + armor0 + " → " + tf.Armor + ", charges " + charges0 + " → " + after.traitorCharges + ")");
                        break;
                    case 2:
                        Check(spent && tf.Marks.Sum() < marks0, "lot VX : Parjure efface la moitié de la Marque d'un ange (" + marks0 + " → " + tf.Marks.Sum() + ", sous sa carte : « " + states + " »)");
                        break;
                    case 1:
                        Check(spent && th.EnergyNext == energy0 - 1 && states.IndexOf("ENGOURDI", System.StringComparison.OrdinalIgnoreCase) >= 0,
                            "lot VX : Grippe engourdit un héros, sa pastille le dit (énergie du prochain tour " + energy0 + " → " + th.EnergyNext + ", sous sa carte : « " + states + " »)");
                        break;
                    case 4:
                        Check(spent && th.Draw.Count == draw0 + 1, "lot VX : Maléfice glisse un Stigmate dans la pioche d'un héros (" + draw0 + " → " + th.Draw.Count + " cartes)");
                        break;
                }
                yield return Shot(dir + "unity_voix_" + (System.Array.IndexOf(order, vi) + 1) + "_" + slugs[vi] + ".png");
            }
            Check(View(poss).traitorCharges == 0, "lot VX : les cinq Voix ont chacune dépensé une charge (il en reste " + View(poss).traitorCharges + ")");
            _c.botsForOtherSeats = bots; _c.fullGame = full; Deck.Rules.Flow.ArcanaGame.BotsReveal = botsReveal;
        }

        /// <summary>
        /// Lot FI (13 déc., « Rendre les fioles bien visibles ») : en combat, les fioles pendent sous la barre et se balancent ; au bon moment,
        /// l'une d'elles toque et tend son étiquette (« BOIS-MOI », la raison) ; un clic sur l'étiquette l'utilise ; rien ne touche les bulles
        /// des anges ni les boutons du possédé ; à la fin du combat, elles remontent dans leurs poches ; une fiole reçue s'annonce au milieu.
        /// </summary>
        private IEnumerator LotFioles(int me)
        {
            const string dir = "../fioles-visibles/";
            bool bots = _c.botsForOtherSeats, full = _c.fullGame;
            _c.fullGame = false;
            _c.botsForOtherSeats = false;
            System.Func<PlayerView, bool> plainFight = v => v.phase == "Combat" && !v.over && !v.endedTurn && v.hand.Count > 0 && v.hasFlow && v.flow != null
                && v.flow.combat != null && !v.flow.combat.final && !v.flow.combat.duel && !v.flow.combat.iAmBoss && v.flow.combat.myHero >= 0;
            bool ready = false;
            for (int seed = 17; seed <= 30 && !ready; seed++)
            {
                _c.NewGame(seed);
                foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                ready = _c.AdvanceUntil(me, plainFight, 6000) && !View(me).over;
            }
            Deck.Rules.Arcana.ArcanaCombat k = ready ? _c.Authority.Game.Combat : null;
            int heroId = ready ? View(me).flow.combat.myHero : -1;
            Deck.Rules.Arcana.HeroUnit hero = k != null ? k.Heroes.FirstOrDefault(h => h.Id == heroId) : null;
            if (hero == null)
            {
                Check(false, "lot FI : un combat ordinaire commence, avec mon héros");
                _c.botsForOtherSeats = bots; _c.fullGame = full;
                yield break;
            }
            _c.SelectSeat(me); Settle(); yield return new WaitForSecondsRealtime(1.5f); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
            for (float w = 0f; (Screen.DebugAbductionOpen || _c.Ui.CinematicPlaying) && w < 8f; w += 0.2f) { _c.Ui.SkipCinematic(); yield return new WaitForSecondsRealtime(0.2f); }
            AcceptRole(me);
            System.Func<Rect, string> at = r => "x " + r.xMin.ToString("0") + " à " + r.xMax.ToString("0") + ", y " + r.yMin.ToString("0") + " à " + r.yMax.ToString("0");
            System.Func<int> myCount = () => View(me).flow.combat.heroes.Where(h => h.id == heroId).Select(h => h.fioles.Count).DefaultIfEmpty(0).First();

            // 1. trois fioles, PV pleins : elles descendent de la barre et pendent sous leurs crochets (x 1486, 1570, 1654), sans étiquette
            Screen.DebugHoldFioleNote = true;
            hero.Fioles.Clear();
            foreach (string id in new[] { "eau_benite", "vinaigre", "huile_de_coude" })
                if (k.Catalog.Fioles.TryGetValue(id, out Deck.Rules.Arcana.Fiole fio)) hero.Fioles.Add(fio);
            hero.Hp = hero.MaxHp;
            _c.SelectSeat(me);
            for (float w = 0f; !(Screen.DebugHangCount == 3 && Screen.DebugRackLanded) && w < 4f; w += 0.1f) yield return new WaitForSecondsRealtime(0.1f);
            yield return new WaitForSecondsRealtime(0.4f);
            Rect r0 = Screen.DebugHangRect(0), r1 = Screen.DebugHangRect(1), r2 = Screen.DebugHangRect(2);
            bool small = Screen.DebugRackSmall;
            Check(Screen.DebugHangCount == 3 && Screen.DebugRackLanded, "lot FI : trois fioles descendent de la barre et pendent (" + Screen.DebugHangCount + " suspendues, posées " + Screen.DebugRackLanded + ")");
            Check(Mathf.Abs(r0.center.x - 1486f) < 40f && Mathf.Abs(r1.center.x - 1570f) < 40f && Mathf.Abs(r2.center.x - 1654f) < 40f && r0.height >= (small ? 55f : 80f),
                "lot FI : chacune sous son crochet, bien grande (" + at(r0) + " ; " + at(r1) + " ; " + at(r2) + (small ? " ; en petit : une bulle d'ange est dans le coin" : "") + ")");
            string ov = Screen.DebugRackOverlaps();
            Check(ov == "", "lot FI : les fioles ne touchent ni les bulles des anges ni les boutons du possédé (" + (ov == "" ? "rien" : ov) + ")");
            yield return Shot(dir + "unity_fioles_suspendues.png");

            // 2. le moment : peu de PV, la fiole utile toque et tend son étiquette
            hero.Hp = Mathf.Max(1, hero.MaxHp / 4);
            Screen.DebugHoldFioleNote = false;
            Screen.DebugResetFioleNote();
            int notes0 = Screen.DebugFioleNotes;
            _c.SelectSeat(me);
            for (float w = 0f; Screen.DebugFioleNotes == notes0 && w < 10f; w += 0.1f) yield return new WaitForSecondsRealtime(0.1f);
            yield return new WaitForSecondsRealtime(1.1f); // elle tombe au bout de sa ficelle et se pose
            string note = Screen.DebugFioleNote, noteId = Screen.DebugFioleNoteId;
            Check(Screen.DebugFioleNotes > notes0 && (note.StartsWith("BOIS-MOI") || note.StartsWith("LANCE-MOI") || note.StartsWith("VERSE-MOI")),
                "lot FI : avec " + hero.Hp + " PV sur " + hero.MaxHp + ", une fiole toque et tend son étiquette (« " + note + " », " + noteId + ")");
            Rect nr = Screen.DebugFioleNoteRect;
            ov = Screen.DebugRackOverlaps();
            Check(nr.width > 100f && nr.xMin >= 0f && nr.xMax <= 1920f && nr.yMin >= 64f && nr.yMax <= 560f && ov == "",
                "lot FI : l'étiquette tient sous les fioles sans rien couvrir (" + at(nr) + ", " + (ov == "" ? "rien" : ov) + ")");
            yield return Shot(dir + "unity_fioles_bois_moi.png");

            // 3. un clic sur l'étiquette : la fiole s'utilise (on choisit qui la boit, ou l'ange)
            Deck.Rules.Flow.FioleV nf = View(me).flow.combat.heroes.Where(h => h.id == heroId).SelectMany(h => h.fioles).FirstOrDefault(q => q.id == noteId);
            int count0 = myCount(), hp0 = hero.Hp;
            if (nf != null && nr.width > 0f)
            {
                yield return Click(nr.center);
                yield return new WaitForSecondsRealtime(0.3f);
                if (nf.aim != 0)
                {
                    Check(Screen.DebugFioleAiming, "lot FI : un clic sur l'étiquette ouvre le choix de la cible (" + HitsAt(nr.center) + ")");
                    var cv = View(me).flow.combat;
                    int tgt = nf.aim == 2 ? heroId : cv.foes.Where(x => x.alive).OrderBy(x => x.hp + x.armor).Select(x => x.id).DefaultIfEmpty(-1).First();
                    yield return Click(Screen.DebugUnitCenter(tgt));
                }
                for (float w = 0f; myCount() == count0 && w < 3f; w += 0.1f) yield return new WaitForSecondsRealtime(0.1f);
                yield return new WaitForSecondsRealtime(1.2f); // le vol, la gorgée, les autres glissent vers la gauche
                int count1 = myCount();
                Check(count1 == count0 - 1 && Screen.DebugHangCount == count1, "lot FI : la fiole de l'étiquette est utilisée, les autres pendent encore (" + count0 + " → " + count1 + " fioles, "
                    + Screen.DebugHangCount + " suspendues" + (nf.aim == 2 ? ", PV " + hp0 + " → " + hero.Hp : "") + ")");
                yield return Shot(dir + "unity_fioles_apres_usage.png");
            }
            else Check(false, "lot FI : l'étiquette désigne une de mes fioles (« " + noteId + " »)");
            hero.Hp = hero.MaxHp; // pour que les robots gagnent le combat

            // 3 bis. la flèche (23 déc.) : on tire une fiole dans le vide, elle revient ; tirée jusqu'à un héros, il la boit
            Screen.DebugHoldFioleNote = true;
            if (k.Catalog.Fioles.TryGetValue("eau_benite", out Deck.Rules.Arcana.Fiole eau))
            {
                var rest = hero.Fioles.ToList();
                hero.Fioles.Clear(); hero.Fioles.Add(eau);
                _c.SelectSeat(me);
                for (float w = 0f; !(Screen.DebugHangCount == 1 && Screen.DebugRackLanded) && w < 4f; w += 0.1f) yield return new WaitForSecondsRealtime(0.1f);
                yield return new WaitForSecondsRealtime(0.4f);
                Vector2 fa = Screen.DebugFiolePos(0), hc = Screen.DebugUnitCenter(heroId), none = new Vector2(1000f, 760f);
                yield return Drag(new List<Vector2> { fa, Vector2.Lerp(fa, none, 0.3f), Vector2.Lerp(fa, none, 0.7f), none });
                Check(!Screen.DebugFioleAiming && myCount() == 1, "lot FI : une fiole tirée dans le vide revient à sa ficelle (" + myCount() + " fiole)");
                yield return Drag(new List<Vector2> { fa, Vector2.Lerp(fa, hc, 0.3f), Vector2.Lerp(fa, hc, 0.7f), hc, hc });
                for (float w = 0f; myCount() == 1 && w < 3f; w += 0.1f) yield return new WaitForSecondsRealtime(0.1f);
                Check(!Screen.DebugFioleAiming && myCount() == 0, "lot FI : une fiole tirée jusqu'à mon héros est bue (" + myCount() + " fiole)");
                hero.Fioles.AddRange(rest);
                _c.SelectSeat(me);
                yield return new WaitForSecondsRealtime(1f);
            }
            Screen.DebugHoldFioleNote = false;

            // 4. vu du possédé : les fioles et l'étiquette restent à gauche de ses deux boutons (x 1708)
            int poss = _c.Authority.Players.Where(p => View(p).isTraitor).DefaultIfEmpty(-1).First();
            PlayerView pv = poss >= 0 ? View(poss) : null;
            int pid = pv != null && pv.hasFlow && pv.flow != null && pv.flow.combat != null && !pv.flow.combat.iAmBoss ? pv.flow.combat.myHero : -1;
            Deck.Rules.Arcana.HeroUnit ph = poss != me ? k.Heroes.FirstOrDefault(h => h.Id == pid) : null;
            if (ph != null)
            {
                var keep = ph.Fioles.ToList();
                int php = ph.Hp;
                ph.Fioles.Clear();
                foreach (string id in new[] { "sirop_de_cierge", "eau_benite", "cafe_de_sacristie" })
                    if (k.Catalog.Fioles.TryGetValue(id, out Deck.Rules.Arcana.Fiole fio)) ph.Fioles.Add(fio);
                ph.Hp = Mathf.Max(1, ph.MaxHp / 5);
                _c.SelectSeat(poss); Settle(); AcceptRole(poss);
                Screen.DebugResetFioleNote();
                int n0 = Screen.DebugFioleNotes;
                for (float w = 0f; Screen.DebugFioleNotes == n0 && w < 8f; w += 0.1f) yield return new WaitForSecondsRealtime(0.1f);
                yield return new WaitForSecondsRealtime(1.1f);
                ov = Screen.DebugRackOverlaps();
                Check(Screen.DebugHangCount == 3 && ov == "", "lot FI : vu du possédé, ni les fioles ni l'étiquette ne touchent ses boutons (étiquette « " + Screen.DebugFioleNote + " », "
                    + at(Screen.DebugFioleNoteRect) + ", " + (ov == "" ? "rien" : ov) + ")");
                yield return Shot(dir + "unity_fioles_vu_du_possede.png");
                ph.Fioles.Clear(); ph.Fioles.AddRange(keep); ph.Hp = php;
                _c.SelectSeat(me); Settle();
                yield return new WaitForSecondsRealtime(0.6f);
            }
            else Debug.Log("[CLIC] (lot FI : je suis le possédé, ou il ne combat pas ici : capture vue du possédé sautée)");

            // 5. fin du combat : les fioles remontent dans leurs poches de la barre (une fiole trouvée s'annonce)
            _c.botsForOtherSeats = true;
            bool done = _c.AdvanceUntil(me, v => v.over || v.phase != "Combat", 8000) && !View(me).over;
            if (!done)
            {
                Check(false, "lot FI : les robots finissent le combat (fin de partie : " + View(me).over + ")");
                _c.botsForOtherSeats = bots; _c.fullGame = full;
                yield break;
            }
            _c.botsForOtherSeats = false;
            Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
            bool foundShot = false;
            for (float w = 0f; Screen.DebugArrivalsPending > 0 && w < 15f; w += 0.2f)
            {
                if (Screen.DebugArriving != "")
                {
                    if (!foundShot) { foundShot = true; yield return new WaitForSecondsRealtime(0.9f); yield return Shot(dir + "unity_fiole_trouvee.png"); }
                    Screen.DebugSkipArrival();
                }
                yield return new WaitForSecondsRealtime(0.2f);
            }
            yield return new WaitForSecondsRealtime(1.0f);
            Deck.Rules.Flow.SeatV seat = View(me).flow.seats.First(s => s.player == me);
            Check(Screen.DebugHangCount == 0 && seat.fioles.All(q => Screen.DebugFiolePos(q.slot).x >= 0f),
                "lot FI : hors combat, plus rien ne pend ; chaque fiole est dans sa poche de la barre (" + seat.fioles.Count + " fioles : " + string.Join(", ", seat.fioles.Select(q => q.id)) + ")");
            yield return Shot(dir + "unity_fioles_poches.png");

            // 6. une fiole reçue : elle s'annonce au milieu (« NOUVELLE FIOLE »), puis file dans sa poche ; un clic sur la fiche l'y envoie tout de suite.
            // Pas pendant le Conseil, le tribunal, l'élection ou la Lanterne (l'annonce s'y range sans fiche) : on attend un écran calme.
            System.Func<PlayerView, bool> calm = v => v.over || (v.hasFlow && v.flow != null && v.phase != "Combat" && v.flow.phase != 9 && v.flow.phase != 5 && v.flow.phase != 21 && v.flow.phase != 22);
            if (!calm(View(me))) { _c.botsForOtherSeats = true; _c.AdvanceUntil(me, calm, 4000); _c.botsForOtherSeats = false; Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(1f); }
            if (View(me).over) { Check(false, "lot FI : un écran calme après le combat (fin de partie)"); _c.botsForOtherSeats = bots; _c.fullGame = full; yield break; }
            seat = View(me).flow.seats.First(s => s.player == me);
            var party = _c.Authority.Game.Run.Party[me];
            if (party.Fioles.Count >= Mathf.Max(1, seat.fioleSlots)) party.Fioles.RemoveAt(party.Fioles.Count - 1);
            party.Fioles.Add("huile_de_coude");
            int done0 = Screen.DebugArrivalsDone;
            _c.SelectSeat(me);
            for (float w = 0f; Screen.DebugArriving != "huile_de_coude" && w < 8f; w += 0.1f) yield return new WaitForSecondsRealtime(0.1f);
            yield return new WaitForSecondsRealtime(0.9f);
            Check(Screen.DebugArriving == "huile_de_coude", "lot FI : une fiole reçue s'annonce au milieu de l'écran (« " + Screen.DebugArriving + " », phase " + View(me).phase + ")");
            yield return Shot(dir + "unity_fiole_nouvelle.png");
            // le voile ne prend aucun clic : l'écran dessous reste jouable (13 déc. : au Conseil, il couvrait le bouton « vu » du Bilan)
            string under = HitsAt(new Vector2(1835f, 950f));
            Check(!Screen.DebugArrivalVeilBlocks && !FirstHit(under).StartsWith("Voile"), "lot FI : le voile de la fiche laisse passer les clics vers l'écran dessous (sous (1835, 950) : " + under + ")");
            yield return Click(new Vector2(1180f, 598f)); // sur la fiche (x 640 à 1280, y 320 à 620), hors des textes
            for (float w = 0f; Screen.DebugArrivalsDone == done0 && w < 5f; w += 0.1f) yield return new WaitForSecondsRealtime(0.1f);
            yield return new WaitForSecondsRealtime(0.5f);
            seat = View(me).flow.seats.First(s => s.player == me);
            Deck.Rules.Flow.FioleV hu = seat.fioles.FirstOrDefault(q => q.id == "huile_de_coude");
            Check(Screen.DebugArrivalsDone > done0 && hu != null && Screen.DebugFiolePos(hu.slot).x >= 0f,
                "lot FI : un clic sur la fiche, et elle file dans sa poche (poche " + (hu != null ? hu.slot.ToString() : "?") + ", " + (hu != null ? Screen.DebugFiolePos(hu.slot).ToString() : "") + ")");
            yield return Shot(dir + "unity_fiole_dans_sa_poche.png");
            // la fiche d'une fiole rare, puis d'une louche : le tirage n'en donne pas à coup sûr, on les fait arriver pour l'image
            var flasks = Deck.Rules.Arcana.ArcanaContent.Build().Fioles;
            foreach (bool louche in new[] { false, true })
            {
                string id = flasks.Where(k => louche ? k.Value.Louche : k.Value.Rare && !k.Value.Louche).Select(k => k.Key).FirstOrDefault();
                string kind = louche ? "louche" : "rare";
                if (id == null) { Check(false, "lot FI : une fiole " + kind + " existe"); continue; }
                Screen.DebugFioleArrival(id, 0);
                for (float w = 0f; Screen.DebugArriving != id && w < 8f; w += 0.1f) yield return new WaitForSecondsRealtime(0.1f);
                yield return new WaitForSecondsRealtime(0.9f);
                Check(Screen.DebugArriving == id, "lot FI : la fiche d'une fiole " + kind + " (« " + Screen.DebugArriving + " »)");
                yield return Shot(dir + "unity_fiole_nouvelle_" + kind + ".png");
                Screen.DebugSkipArrival();
                for (float w = 0f; Screen.DebugArriving != "" && w < 5f; w += 0.1f) yield return new WaitForSecondsRealtime(0.1f);
            }
            _c.botsForOtherSeats = bots; _c.fullGame = full;
        }

        private IEnumerator LotCurseur(int me)
        {
            GameCursor gc = GameCursor.Instance;
            Check(gc != null && gc.Ready && gc.DebugCells == 40, "le curseur du jeu existe et sa planche se charge (" + (gc != null ? gc.DebugCells : 0) + " cellules sur 40)");
            if (gc == null || !gc.Ready) yield break;
            Check(!gc.Active && !gc.DebugShown, "pendant un essai, la main d'ange se cache et laisse la souris de Windows");
            bool bots = _c.botsForOtherSeats, full = _c.fullGame;
            _c.fullGame = false;
            _c.botsForOtherSeats = false;
            _c.NewGame(17);
            foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
            if (!_c.AdvanceUntil(me, v => v.phase == "Combat" && !v.over && v.hand.Count > 0 && !v.endedTurn))
            {
                Check(false, "lot CU : un combat commence");
                _c.botsForOtherSeats = bots; _c.fullGame = full;
                yield break;
            }
            yield return new WaitForSecondsRealtime(2.5f);
            Settle(); Screen.DebugCloseMemory();
            yield return new WaitForSecondsRealtime(0.5f);
            GameCursor.ForceShow = true;

            // 1. au repos sur la table : la main remplace la souris de Windows, le bout du doigt est pile sous la souris
            Vector2 empty = new Vector2(860f, 770f);
            yield return Move(empty);
            yield return new WaitForSecondsRealtime(0.4f);
            Vector2 tipScr = Screen.DebugStageToScreen(empty);
            Check(gc.DebugShown && !Cursor.visible, "à l'écran, la main d'ange remplace la souris de Windows (main " + gc.DebugShown + ", souris de Windows " + Cursor.visible + ", cellule de " + gc.DebugSize + " px)");
            Check((gc.DebugTip - tipScr).magnitude < 1.5f, "le bout du doigt est pile sous la souris (écart " + (gc.DebugTip - tipScr).magnitude.ToString("0.0") + " px)");
            Check(!gc.DebugHover && !gc.DebugRays, "sur la table vide, pas de rayons (survol " + gc.DebugHover + ", cible « " + gc.DebugTarget + " »)");
            yield return Grab("curseur_1_repos", gc);

            // 2. l'œil regarde où va la souris
            for (int i = 1; i <= 10; i++) yield return Move(empty + new Vector2(i * 24f, 0f));
            int right = gc.DebugGaze;
            yield return Grab("curseur_2_regarde_a_droite", gc);
            for (int i = 1; i <= 12; i++) yield return Move(empty + new Vector2(240f - i * 30f, 0f));
            int left = gc.DebugGaze;
            yield return Grab("curseur_3_regarde_a_gauche", gc);
            for (int i = 1; i <= 8; i++) yield return Move(empty + new Vector2(-120f, -i * 24f));
            int up = gc.DebugGaze;
            Check((right == 1 || right == 2 || right == 8) && left >= 4 && left <= 6 && up >= 2 && up <= 4,
                  "l'œil regarde où va la souris (vers la droite : " + Gz(right) + ", vers la gauche : " + Gz(left) + ", vers le haut : " + Gz(up) + ")");

            // 3. survol d'une carte de la main : l'œil la fixe, le doigt rayonne
            int slot = Screen.DebugHandCount / 2;
            Vector2 card = Screen.DebugHandPos(slot);
            yield return Move(card + new Vector2(-10f, 0f));
            yield return new WaitForSecondsRealtime(0.45f);
            bool hovered = Screen.DebugHovering, rays = gc.DebugRays, fix = gc.DebugFix;
            yield return Grab("curseur_4_survol_carte", gc);
            Check(hovered && gc.DebugHover && rays && fix, "sur une carte de la main, le doigt rayonne et l'œil la fixe (carte survolée " + hovered + ", rayons " + rays + ", fente fine " + fix + ", regard " + Gz(gc.DebugGaze) + ")");

            // 4. survol d'un bouton (FIN DU TOUR, par l'EventSystem)
            Vector2 endBtn = new Vector2(1715f, 890f);
            yield return Move(endBtn + new Vector2(-30f, 10f));
            yield return new WaitForSecondsRealtime(0.4f);
            Check(gc.DebugHover && gc.DebugRays, "sur le bouton « FIN DU TOUR », le doigt rayonne aussi (cible « " + gc.DebugTarget + " »)");
            yield return Grab("curseur_5_survol_bouton", gc);

            // 5. clic sur la table : la main s'enfonce, la tache d'encre éclate
            yield return Move(empty);
            yield return new WaitForSecondsRealtime(0.4f);
            SendMouse(empty, true, false);
            yield return new WaitForSecondsRealtime(0.1f);
            float pressed = gc.DebugBodyScale; int splash = gc.DebugSplashFrame;
            yield return Grab("curseur_6_clic", gc);
            yield return new WaitForSecondsRealtime(0.1f);
            yield return Grab("curseur_7_tache", gc);
            SendMouse(empty, false, false);
            yield return new WaitForSecondsRealtime(0.4f);
            Check(pressed < 0.95f && splash >= 0 && splash < 4 && gc.DebugSplashFrame < 0, "au clic, la main s'enfonce (× " + pressed.ToString("0.00") + "), une tache d'encre éclate (image " + splash + ") puis s'efface");

            // 6. le crayon de la carte remplace la main le temps de dessiner
            GameCursor.Pencil = true; yield return Frames(3);
            bool pencilHides = !gc.DebugShown && !Cursor.visible;
            GameCursor.Pencil = false; yield return Frames(3);
            Check(pencilHides && gc.DebugShown, "le crayon de la carte remplace la main le temps de dessiner, puis elle revient");

            // 7. immobile : l'œil cligne, s'assoupit (8 s), s'endort (14 s) ; un mouvement le réveille en sursaut
            float t0 = Time.realtimeSinceStartup; bool blinked = false;
            while (Time.realtimeSinceStartup - t0 < 9f) { if (gc.DebugLid > 0 && Time.realtimeSinceStartup - t0 < 7.5f) blinked = true; yield return null; }
            int doze = gc.DebugLid;
            yield return Grab("curseur_8_assoupi", gc);
            while (Time.realtimeSinceStartup - t0 < 15.5f) yield return null;
            bool asleep = gc.DebugAsleep && gc.DebugLid == 2;
            yield return Grab("curseur_9_endormi", gc);
            yield return Move(empty + new Vector2(40f, -10f));
            yield return new WaitForSecondsRealtime(0.35f);
            Check(blinked && doze == 1 && asleep && !gc.DebugAsleep && gc.DebugLid == 0 && gc.DebugFix,
                  "immobile, l'œil cligne (" + blinked + "), s'assoupit (paupière " + doze + ") puis s'endort (" + asleep + ") ; la souris bouge : il se réveille en sursaut (paupière " + gc.DebugLid + ", fixe " + gc.DebugFix + ")");
            yield return Grab("curseur_10_reveil", gc);

            // 8. hors du lot, la main se cache de nouveau (essai) et rend la souris de Windows
            GameCursor.ForceShow = false;
            yield return Frames(3);
            Check(!gc.DebugShown && Cursor.visible, "après le lot, la main se cache et rend la souris de Windows");
            _c.botsForOtherSeats = bots; _c.fullGame = full;
        }

        // ------------------------------------------------------------------ lot DEBUT : l'ordre du début d'une partie
        // « -deck-click-lots DEBUT -deck-films » : l'intro, puis la cinématique de la possession, puis le rôle (si le sort tombe sur moi), puis le jeu
        // (demande de Loïc du 12 décembre). Sans « -deck-films » : la cinématique part tout de suite, comme dans les autres essais.

        private string DebutState()
            => "film « " + FilmPlayer.Current + " » (en cours " + FilmPlayer.Playing + "), cinématique " + _c.Ui.CinematicPlaying + ", intro avant possession " + _c.Ui.DebugIntroBeforePossession
               + ", rôle à l'écran " + _c.Ui.DebugRoleShown + ", intro lancée ou écartée " + _c.Ui.IntroFilmDone;

        private IEnumerator LotDebut(int me)
        {
            _beau = BeauDirFromArgs(Path.GetFullPath(Path.Combine(_dir, "..", "debut")));   // à côté des autres images de l'essai : ArtDirection/beau/avant garde celles du 12 décembre
            Directory.CreateDirectory(_beau);
            bool full = _c.fullGame, grand = ArcanaAuthority.GrandMapMode, park = _parkPointer;
            _parkPointer = true; ArcanaAuthority.GrandMapMode = true; _c.fullGame = true;
            Debug.Log("[CLIC] DEBUT : films " + (FilmPlayer.Enabled ? "oui" : "non") + ", captures dans " + _beau);
            // une graine où je suis loyal, une où je suis le possédé
            int loyalSeed = -1, possSeed = -1;
            for (int seed = 1; seed <= 60 && (loyalSeed < 0 || possSeed < 0); seed++)
            {
                _c.NewGame(seed);
                if (BeauPoss() == me) { if (possSeed < 0) possSeed = seed; } else if (loyalSeed < 0) loyalSeed = seed;
                _c.Ui.SkipCinematic(); FilmPlayer.Stop();
                yield return null;
            }
            Debug.Log("[CLIC] DEBUT : graine loyale " + loyalSeed + ", graine du possédé " + possSeed);
            if (FilmPlayer.Enabled)
            {
                if (loyalSeed >= 0) yield return BeauSafe("le début, joueur loyal", DebutFilms(me, loyalSeed, false));
                if (possSeed >= 0) yield return BeauSafe("le début, joueur possédé", DebutFilms(me, possSeed, true));
            }
            else if (loyalSeed >= 0) yield return BeauSafe("le début sans films", DebutSansFilms(me, loyalSeed));
            _c.Ui.SkipCinematic(); FilmPlayer.Stop();
            yield return BeauSafe("l'entracte et l'appui long", EntracteHold(me));
            yield return BeauSafe("le mot de la table et la Main", TableNewsAndHand(me));
            _beau = null; _parkPointer = park; ArcanaAuthority.GrandMapMode = grand; _c.fullGame = full;
        }

        /// <summary>L'entracte de l'ange aux yeux : un clic bref ne le passe plus, le clic tenu deux secondes le passe (19 décembre).</summary>
        private IEnumerator EntracteHold(int me)
        {
            var v = View(me);
            if (v == null || v.monsters == null) { Debug.Log("[CLIC] DEBUT : pas de vue pour l'entracte"); yield break; }
            if (_c.Ui.Entracte != null) _c.Ui.Entracte.Skip();
            yield return Frames(2);
            _c.Ui.PlayEntracte(v);
            var e = _c.Ui.Entracte;
            if (e == null) { Debug.Log("[CLIC] DEBUT : pas d'entracte (pièces absentes)"); yield break; }
            yield return new WaitForSecondsRealtime(1f);
            yield return Click(new Vector2(960f, 300f));
            float still = Screen.DebugNow;
            yield return new WaitForSecondsRealtime(0.3f);
            Check(_c.Ui.Entracte == e, "lot DEBUT : un clic bref ne passe pas l'entracte");
            Check(_c.Ui.Entracte == e && Mathf.Abs(Screen.DebugNow - still) < 0.02f, "lot DEBUT : sous l'entracte, l'horloge du combat attend (" + (Screen.DebugNow - still).ToString("0.00") + " s)");
            float h0 = Time.realtimeSinceStartup; bool ringShot = false; float ringMid = -1f;
            SendMouse(new Vector2(960f, 300f), true, false);
            while (_c.Ui.Entracte == e && Time.realtimeSinceStartup - h0 < 3.4f)
            {
                if (!ringShot && Time.realtimeSinceStartup - h0 >= 1.1f) { ringShot = true; ringMid = SkipHold.LastProgress; yield return Shot("debut_5_entracte_rond.jpg", false); }
                else yield return null;
            }
            float held = Time.realtimeSinceStartup - h0;
            SendMouse(new Vector2(960f, 300f), false, false); yield return Frames(2);
            Check(_c.Ui.Entracte == null && held >= SkipHold.Seconds - 0.2f && held <= SkipHold.Seconds + 0.8f && ringMid > 0.35f && ringMid < 0.85f,
                "lot DEBUT : clic tenu, l'entracte passe au bout de deux secondes (" + held.ToString("0.00") + " s, rond à mi-chemin " + ringMid.ToString("0.00") + ")");
            if (_c.Ui.Entracte != null) _c.Ui.Entracte.Skip();
            yield return Frames(3); still = Screen.DebugNow; yield return new WaitForSecondsRealtime(0.4f);
            Check(Screen.DebugNow - still > 0.2f, "lot DEBUT : l'entracte parti, l'horloge du combat repart (" + (Screen.DebugNow - still).ToString("0.00") + " s)");
        }

        /// <summary>
        /// Un mot de la table en ligne (26 décembre) : sur sa bande de papier, en bas hors combat, sous la barre du haut en combat, loin des fiches des
        /// alliés, puis il s'en va. Et la Main de Dieu qui me vise : son étiquette et le compte des coups, l'un au-dessus de l'autre.
        /// </summary>
        private IEnumerator TableNewsAndHand(int me)
        {
            yield return SayNews("Action refusée.", 1000f, 1080f, "hors combat", null);
            if (!_c.AdvanceUntil(me, v => v.over || (v.phase == "Combat" && !v.endedTurn && v.hand.Count > 0), 4000) || View(me).over) { Debug.Log("[CLIC] DEBUT : pas de combat pour le mot de la table"); yield break; }
            Settle(); yield return Frames(3);
            for (float w = 0f; (_c.Ui.CinematicPlaying || FilmPlayer.Playing || _c.Ui.Entracte != null || Screen.DebugOmenOpen) && w < 12f; w += 0.2f) { _c.Ui.SkipCinematic(); if (_c.Ui.Entracte != null) _c.Ui.Entracte.Skip(); yield return new WaitForSecondsRealtime(0.2f); }
            Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
            yield return new WaitForSecondsRealtime(3f);
            yield return SayNews("Marie ne répond plus : un robot joue à sa place.", 74f, 240f, "en combat", "debut_6_mot_de_la_table.jpg");
            Rect[] hand = Screen.DebugHandAtMe(true);
            yield return Frames(3);
            hand = Screen.DebugHandAtMe(true);
            Check(hand[0].width > 0f && hand[1].width > 0f && !hand[0].Overlaps(hand[1]), "lot DEBUT : « La Main te vise » et « " + Screen.DebugIncoming + " » ne se touchent pas (" + hand[0] + ", " + hand[1] + ")");
            yield return Shot("debut_7_la_main_me_vise.jpg", false);
            Screen.DebugHandAtMe(false);
        }

        private IEnumerator SayNews(string news, float top, float bottom, string where, string shot)
        {
            _c.Ui.SetStatus(news, true);
            Rect r = new Rect();
            for (float w = 0f; w < 8f && r.width <= 0f; w += 0.1f) { yield return new WaitForSecondsRealtime(0.1f); r = Screen.DebugNewsRect; }
            Check(r.width > 0f && r.yMin >= top && r.yMax <= bottom && (top > 900f || r.xMin >= 412f), "lot DEBUT : " + where + ", « " + news + " » tient sur sa bande, loin des fiches des alliés (" + r + ")");
            if (shot != null) { yield return new WaitForSecondsRealtime(0.3f); yield return Shot(shot, false); }
            yield return new WaitForSecondsRealtime(news.Length < 24 ? 3f : 6f);
            Check(Screen.DebugNewsRect.width <= 0f, "lot DEBUT : " + where + ", « " + news + " » s'en va seul");
        }

        private IEnumerator DebutFilms(int me, int seed, bool possessed)
        {
            string who = possessed ? "possédé" : "loyal";
            _c.NewGame(seed);
            _c.SelectSeat(me);
            Check((BeauPoss() == me) == possessed, "lot DEBUT (" + who + ") : graine " + seed + ", le possédé est le siège " + BeauPoss() + ", je suis le siège " + me);
            // a) l'intro part en premier ; ni cinématique ni rôle pendant ce temps
            float w = 0f;
            while (!(FilmPlayer.Playing && FilmPlayer.Current.StartsWith("intro_")) && w < 10f) { yield return new WaitForSecondsRealtime(0.1f); w += 0.1f; }
            Check(FilmPlayer.Playing && FilmPlayer.Current.StartsWith("intro_"), "lot DEBUT (" + who + ") : l'intro part en premier, " + w.ToString("0.0") + " s après le début de la partie — " + DebutState());
            Check(!_c.Ui.CinematicPlaying && _c.Ui.DebugIntroBeforePossession && !_c.Ui.DebugRoleShown, "lot DEBUT (" + who + ") : pendant l'intro, ni cinématique ni écran du rôle — " + DebutState());
            // b) trois secondes d'intro, puis on la passe comme un clic du joueur
            yield return new WaitForSecondsRealtime(3f);
            Check(FilmPlayer.Playing && FilmPlayer.Current.StartsWith("intro_") && !_c.Ui.CinematicPlaying && !_c.Ui.DebugRoleShown, "lot DEBUT (" + who + ") : après 3 s l'intro tourne toujours, seule — " + DebutState());
            if (!possessed) yield return Shot("debut_1_intro.jpg", false);
            if (possessed)
            {
                // demande du 19 décembre : Espace tapé ne passe plus l'intro, Espace tenu deux secondes la passe
                yield return Key(UnityEngine.InputSystem.Key.Space);
                yield return new WaitForSecondsRealtime(0.4f);
                Check(FilmPlayer.Playing && FilmPlayer.Hushing, "lot DEBUT (possédé) : Espace tapé ne passe pas l'intro — " + DebutState());
                float h0 = Time.realtimeSinceStartup; bool ringShot = false; float ringMid = -1f;
                InputSystem.QueueStateEvent(_kb, new KeyboardState(UnityEngine.InputSystem.Key.Space));
                while (FilmPlayer.Hushing && Time.realtimeSinceStartup - h0 < 4f)
                {
                    if (!ringShot && Time.realtimeSinceStartup - h0 >= 1.1f) { ringShot = true; ringMid = SkipHold.LastProgress; yield return WindowShot("../debut/unity_intro_passer_rond.png"); }
                    else yield return null;
                }
                float held = Time.realtimeSinceStartup - h0;
                InputSystem.QueueStateEvent(_kb, new KeyboardState()); yield return Frames(2);
                Check(!FilmPlayer.Hushing && held >= SkipHold.Seconds - 0.2f && held <= SkipHold.Seconds + 0.8f && ringMid > 0.35f && ringMid < 0.85f,
                    "lot DEBUT (possédé) : Espace tenu, l'intro passe au bout de deux secondes (" + held.ToString("0.00") + " s, rond à mi-chemin " + ringMid.ToString("0.00") + ") — " + DebutState());
                if (FilmPlayer.Playing && FilmPlayer.Hushing) _c.Ui.SkipCinematic();
            }
            else _c.Ui.SkipCinematic();
            // c) la cinématique de la possession prend la suite dans la seconde
            w = 0f;
            while (!(_c.Ui.CinematicPlaying && !FilmPlayer.Playing) && w < 1f) { yield return new WaitForSecondsRealtime(0.05f); w += 0.05f; }
            Check(!FilmPlayer.Playing && _c.Ui.CinematicPlaying, "lot DEBUT (" + who + ") : l'intro passée, la cinématique de la possession prend la suite (" + w.ToString("0.00") + " s) — " + DebutState());
            Check(!_c.Ui.DebugRoleShown, "lot DEBUT (" + who + ") : pas d'écran du rôle pendant la cinématique — " + DebutState());
            yield return new WaitForSecondsRealtime(3f);
            Check(_c.Ui.CinematicPlaying && !_c.Ui.DebugRoleShown, "lot DEBUT (" + who + ") : à 3 s la cinématique tourne encore, sans le rôle — " + DebutState());
            if (!possessed) yield return Shot("debut_2_possession.jpg", false);
            // d) elle finit seule (joueur loyal) ou on la passe à 4 s (possédé)
            if (possessed)
            {
                // un clic bref ne la passe plus ; le clic tenu deux secondes la passe, et le rond se remplit
                yield return Click(new Vector2(960f, 300f));
                yield return new WaitForSecondsRealtime(0.4f);
                Check(_c.Ui.CinematicPlaying, "lot DEBUT (possédé) : un clic bref ne passe pas la cinématique de la possession — " + DebutState());
                float h0 = Time.realtimeSinceStartup; bool ringShot = false; float ringMid = -1f;
                SendMouse(new Vector2(960f, 300f), true, false);
                while (_c.Ui.CinematicPlaying && Time.realtimeSinceStartup - h0 < 4f)
                {
                    if (!ringShot && Time.realtimeSinceStartup - h0 >= 1.1f) { ringShot = true; ringMid = SkipHold.LastProgress; yield return Shot("debut_2b_possession_rond.jpg", false); }
                    else yield return null;
                }
                float held = Time.realtimeSinceStartup - h0;
                SendMouse(new Vector2(960f, 300f), false, false); yield return Frames(2);
                Check(!_c.Ui.CinematicPlaying && held >= SkipHold.Seconds - 0.2f && held <= SkipHold.Seconds + 0.8f && ringMid > 0.35f && ringMid < 0.85f,
                    "lot DEBUT (possédé) : clic tenu, la cinématique passe au bout de deux secondes (" + held.ToString("0.00") + " s, rond à mi-chemin " + ringMid.ToString("0.00") + ") — " + DebutState());
                if (_c.Ui.CinematicPlaying) _c.Ui.SkipCinematic();
            }
            else for (w = 0f; _c.Ui.CinematicPlaying && w < 12f; w += 0.1f) yield return new WaitForSecondsRealtime(0.1f);
            yield return new WaitForSecondsRealtime(0.6f);
            Check(!_c.Ui.CinematicPlaying && !FilmPlayer.Playing, "lot DEBUT (" + who + ") : la cinématique est finie, aucun film — " + DebutState());
            if (possessed)
            {
                Check(_c.Ui.DebugRoleShown, "lot DEBUT (possédé) : l'écran du rôle arrive maintenant, après la cinématique — " + DebutState());
                yield return new WaitForSecondsRealtime(1.2f);
                yield return Shot("debut_3_role.jpg", false);
            }
            else Debug.Log("[CLIC] DEBUT (loyal) : après la cinématique — " + DebutState());
            if (_c.Ui.DebugRoleShown) { _c.Ui.MarkRevealSeen(me); yield return new WaitForSecondsRealtime(0.6f); }
            Check(!_c.Ui.DebugRoleShown, "lot DEBUT (" + who + ") : « j'accepte » ferme l'écran du rôle — " + DebutState());
            // e) plus rien ne repart, et le jeu est là
            bool again = false;
            for (w = 0f; w < 3f; w += 0.1f) { if (FilmPlayer.Playing || _c.Ui.CinematicPlaying) again = true; yield return new WaitForSecondsRealtime(0.1f); }
            PlayerView v = View(me);
            string screen = v == null ? "aucune vue" : v.phase + (v.hasFlow && v.flow != null ? " / " + (Deck.Rules.Flow.FlowPhase)v.flow.phase : "");
            Check(!again && v != null && !v.over, "lot DEBUT (" + who + ") : ni film ni cinématique ne repart pendant 3 s, premier écran de la partie : " + screen + " — " + DebutState());
            Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Shot(possessed ? "debut_4_jeu_possede.jpg" : "debut_3_jeu.jpg", false);
        }

        private IEnumerator DebutSansFilms(int me, int seed)
        {
            _c.NewGame(seed);
            _c.SelectSeat(me);
            float w = 0f;
            while (!_c.Ui.CinematicPlaying && w < 2f) { yield return new WaitForSecondsRealtime(0.05f); w += 0.05f; }
            Check(_c.Ui.CinematicPlaying && !FilmPlayer.Playing && !_c.Ui.DebugIntroBeforePossession, "lot DEBUT (sans films) : la cinématique de la possession part tout de suite (" + w.ToString("0.00") + " s), sans intro — " + DebutState());
            _c.Ui.SkipCinematic();
            yield return new WaitForSecondsRealtime(0.5f);
            Check(!_c.Ui.CinematicPlaying && !FilmPlayer.Playing, "lot DEBUT (sans films) : la cinématique passée, plus rien ne tourne — " + DebutState());
        }

        private IEnumerator LotBeau(int me)
        {
            _beau = BeauDirFromArgs();
            Directory.CreateDirectory(_beau);
            Debug.Log("[CLIC] BEAU : captures dans " + _beau);
            bool full = _c.fullGame, bots = _c.botsForOtherSeats, grand = ArcanaAuthority.GrandMapMode, sab = Deck.Rules.Flow.ArcanaGame.BotsSabotage,
                 rev = Deck.Rules.Flow.ArcanaGame.BotsReveal, ball = ArcanaAuthority.BallTimer, council = ArcanaAuthority.CouncilScreens, park = _parkPointer;
            _parkPointer = true;
            var parts = new (string name, System.Func<IEnumerator> run)[]
            {
                ("le possédé", () => BeauPossede(me)),
                ("la partie sur la grande carte", () => BeauMarche(me)),
                ("les fonds peints des combats", () => BeauFonds(me)),
                ("le Carole Hotel", () => BeauHotel(me)),
                ("les mentions du bazar", () => BeauBazar(me)),
                ("le Conseil", () => BeauConseil(me)),
                ("les événements", () => BeauEvenements(me)),
                ("l'enquête", () => BeauEnquete(me)),
                ("les fins de partie", () => BeauFins(me)),
                ("le Grand Oubli", () => BeauGrandOubli(me)),
                ("la mention Marquée", () => BeauMarquee(me)),
            };
            // « -deck-beau-parties 0,4 » : ne refaire que ces parties (rangs dans la liste ci-dessus), pour reprendre quelques captures
            string[] argv = System.Environment.GetCommandLineArgs(); var only = new HashSet<int>();
            for (int ai = 0; ai + 1 < argv.Length; ai++)
                if (argv[ai] == "-deck-beau-parties") foreach (string w in argv[ai + 1].Split(',')) if (int.TryParse(w, out int pi)) only.Add(pi);
            int rank = -1;
            foreach (var part in parts)
            {
                rank++;
                if (only.Count > 0 && !only.Contains(rank)) continue;
                // chaque partie repart des mêmes réglages : la grande carte, partie complète, comme « JOUER » dans le vrai jeu ;
                // pas de sabotage ni de Révélation des robots, pas de décompte de la boule (rien ne passe devant les captures)
                ArcanaAuthority.GrandMapMode = true; _c.fullGame = true; _c.botsForOtherSeats = bots;
                Deck.Rules.Flow.ArcanaGame.BotsSabotage = false; Deck.Rules.Flow.ArcanaGame.BotsReveal = false; ArcanaAuthority.BallTimer = false; ArcanaAuthority.CouncilScreens = true;
                Screen.DebugClosePopup(); Screen.DebugClear(); Screen.DebugGuideShow(null);
                if (Screen.CollectionOpen) Screen.CloseCollection();
                Debug.Log("[CLIC] BEAU : --- " + part.name);
                yield return BeauSafe(part.name, part.run());
            }
            ArcanaAuthority.GrandMapMode = grand; _c.fullGame = full; _c.botsForOtherSeats = bots;
            Deck.Rules.Flow.ArcanaGame.BotsSabotage = sab; Deck.Rules.Flow.ArcanaGame.BotsReveal = rev; ArcanaAuthority.BallTimer = ball; ArcanaAuthority.CouncilScreens = council;
            _parkPointer = park;
            Check(_beauShots.Count > 0, "lot BEAU : " + _beauShots.Count + " captures dans " + _beau);
            Debug.Log("[CLIC] BEAU : fichiers : " + string.Join(", ", _beauShots));
            Debug.Log("[CLIC] BEAU : sautés (" + _beauMissed.Count + ") : " + string.Join(" ; ", _beauMissed));
            _beau = null;
        }

        /// <summary>Lot BEAU, a : l'écran du rôle, la carte vue par le possédé, un sabotage choisi, l'onglet sombre (carte et combat),
        /// le combat du possédé, la bulle de Salem de l'objectif, POUVOIRS, puis SE RÉVÉLER et la Révélation à partir de l'étage 2.</summary>
        private IEnumerator BeauPossede(int me)
        {
            const int Move = (int)Deck.Rules.Flow.FlowPhase.GrandMap;
            _c.NewGame(31);
            int poss = BeauPoss();
            foreach (int p in _c.Authority.Players) if (p != poss) _c.Ui.MarkRevealSeen(p);
            _c.SelectSeat(poss);
            yield return new WaitForSecondsRealtime(0.5f);
            for (float w = 0f; (_c.Ui.CinematicPlaying || FilmPlayer.Playing) && w < 15f; w += 0.2f) { _c.Ui.SkipCinematic(); yield return new WaitForSecondsRealtime(0.2f); }
            Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
            yield return new WaitForSecondsRealtime(1.5f);
            yield return B("possede_ecran_du_role");
            _c.Ui.MarkRevealSeen(poss);

            bool moving = _c.AdvanceUntil(poss, v => v.over || (v.hasFlow && v.flow.phase == Move && v.flow.possessed), 3000) && !View(poss).over;
            if (moving)
            {
                _c.SelectSeat(poss);
                yield return BeauCalm(2.2f);
                SendMouse(new Vector2(1400f, 800f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                yield return B("possede_carte");
                var coup = View(poss).flow.grid.coups.FirstOrDefault(x => x.can && !x.used && x.dirs.Count > 0);
                Vector2 at = coup != null ? Screen.DebugTargetStage("grid:coup" + coup.id) : new Vector2(-999f, -999f);
                if (at.x > -900f)
                {
                    yield return Click(at); yield return new WaitForSecondsRealtime(0.6f);
                    SendMouse(new Vector2(1400f, 600f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                    yield return B("possede_carte_sabotage_choisi");
                    Vector2 cancel = Screen.DebugTargetStage("grid:sabcancel");
                    if (cancel.x > -900f) { yield return Click(cancel); yield return new WaitForSecondsRealtime(0.4f); }
                }
                else BeauMiss("possede_carte_sabotage_choisi (aucun sabotage à viser sur cette case)");
                yield return Click(new Vector2(1806f, 104f)); yield return new WaitForSecondsRealtime(0.6f);
                if (Screen.DebugPopupOpen)
                {
                    SendMouse(new Vector2(960f, 1060f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                    yield return B("possede_onglet_sombre_carte");
                    if (Screen.DebugShadowOpen)
                    {
                        // la page noire (12 décembre) : quatre sceaux sur la grande carte, la bulle d'un sceau sous la souris
                        Check(Screen.DebugShadowSeals == 4 && Screen.DebugShadowSealsDone == 0, "lot BEAU : la page noire, sur la carte, montre 4 sceaux, aucun fait (" + Screen.DebugShadowSeals + " sceaux, " + Screen.DebugShadowSealsDone + " faits ; objectif « " + Screen.DebugShadowObjective + " »)");
                        yield return BHover("possede_page_noire_sceau_survole", new Vector2(1070f, 350f));
                    }
                }
                else BeauMiss("possede_onglet_sombre_carte (le clic n'ouvre rien ; dessous : " + HitsAt(new Vector2(1806f, 104f)) + ")");
                Screen.DebugClosePopup(); yield return new WaitForSecondsRealtime(0.4f);
                // un sabotage fait pour de bon, puis la page noire de nouveau : son sceau porte le ruban « FAIT »
                coup = View(poss).flow.grid.coups.FirstOrDefault(x => x.can && !x.used && x.dirs.Count > 0);
                at = coup != null ? Screen.DebugTargetStage("grid:coup" + coup.id) : new Vector2(-999f, -999f);
                if (at.x > -900f)
                {
                    Debug.Log("[CLIC] BEAU : bande des sabotages : " + Screen.DebugGridSeals + " sceaux sur les boutons");
                    yield return Click(at); yield return new WaitForSecondsRealtime(0.5f);
                    Vector2 dir = Screen.DebugTargetStage("grid:sab" + coup.dirs[0]);
                    if (dir.x > -900f) { yield return Click(dir); yield return new WaitForSecondsRealtime(0.9f); }
                    var done = View(poss).flow.grid.coups.FirstOrDefault(x => x.id == coup.id);
                    Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
                    if (done != null && done.used)
                    {
                        // le bandeau « QUELQUE CHOSE D'HORRIBLE VA SE PASSER » passe d'abord
                        yield return new WaitForSecondsRealtime(1.0f);
                        for (float w = 0f; Screen.DebugOmenOpen && w < 8f; w += 0.2f) yield return new WaitForSecondsRealtime(0.2f);
                        yield return new WaitForSecondsRealtime(0.6f);
                        SendMouse(new Vector2(1400f, 800f), false, false); yield return new WaitForSecondsRealtime(0.4f);
                        yield return B("possede_carte_apres_sabotage");
                        yield return Click(new Vector2(1806f, 104f)); yield return new WaitForSecondsRealtime(0.6f);
                        if (Screen.DebugPopupOpen)
                        {
                            SendMouse(new Vector2(960f, 1060f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                            if (Screen.DebugShadowOpen) Check(Screen.DebugShadowSealsDone >= 1, "lot BEAU : après « " + coup.name + " », la page noire marque un sceau « FAIT » (" + Screen.DebugShadowSealsDone + " sur " + Screen.DebugShadowSeals + ")");
                            yield return B("possede_onglet_sombre_carte_apres_sabotage");
                        }
                        Screen.DebugClosePopup(); yield return new WaitForSecondsRealtime(0.4f);
                    }
                    else BeauMiss("possede_onglet_sombre_carte_apres_sabotage (le sabotage « " + coup.name + " » ne se fait pas)");
                }
                else BeauMiss("possede_onglet_sombre_carte_apres_sabotage (aucun sabotage possible ici)");
            }
            else BeauMiss("possede_carte, sabotage, onglet sombre sur la carte (pas de marche pour le possédé)");

            if (_c.AdvanceUntil(poss, v => v.over || (v.phase == "Combat" && !v.endedTurn && v.hand.Count > 0 && v.hasFlow && v.flow.possessed && v.flow.combat != null && !v.flow.combat.final), 8000) && !View(poss).over)
            {
                _c.SelectSeat(poss);
                yield return BeauCalm(2.2f);
                Screen.DebugClear();
                SendMouse(new Vector2(1100f, 400f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                Debug.Log("[CLIC] BEAU : combat du possédé, objectif « " + View(poss).flow.secret.objectiveName + " », bouton « " + Screen.DebugRevealLabel + " » (éteint : " + Screen.DebugRevealLocked + ")");
                yield return B("possede_combat");
                yield return Click(new Vector2(1806f, 104f)); yield return new WaitForSecondsRealtime(0.6f);
                if (Screen.DebugPopupOpen)
                {
                    SendMouse(new Vector2(960f, 1060f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                    if (Screen.DebugShadowOpen) Check(Screen.DebugShadowObjective != "ombre_objectif_dos", "lot BEAU : en combat, la page noire montre la carte de l'objectif « " + View(poss).flow.secret.objectiveName + " » (" + Screen.DebugShadowObjective + ")");
                    yield return B("possede_onglet_sombre_combat");
                }
                else BeauMiss("possede_onglet_sombre_combat (le clic n'ouvre rien ; dessous : " + HitsAt(new Vector2(1806f, 104f)) + ")");
                Screen.DebugClosePopup(); yield return new WaitForSecondsRealtime(0.4f);
                RectTransform bub = Screen.DebugGuideShow("possede_objectif", false);
                if (bub != null) { yield return new WaitForSecondsRealtime(0.5f); yield return B("possede_bulle_objectif"); Screen.DebugGuideShow(null); yield return null; }
                else BeauMiss("possede_bulle_objectif (la bulle de Salem ne se pose pas)");
                yield return Click(new Vector2(1464f, 892f)); yield return new WaitForSecondsRealtime(0.6f);
                if (Screen.DebugPopupOpen)
                {
                    SendMouse(new Vector2(960f, 1060f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                    yield return B("possede_pouvoirs");
                    Screen.DebugClosePopup(); yield return new WaitForSecondsRealtime(0.4f);
                }
                else BeauMiss("possede_pouvoirs (le bouton POUVOIRS n'ouvre rien à ce moment ; dessous : " + HitsAt(new Vector2(1464f, 892f)) + ")");
            }
            else BeauMiss("possede_combat, onglet sombre en combat, bulle de l'objectif, POUVOIRS (pas de combat pour le possédé)");

            // SE RÉVÉLER n'est offert qu'à partir de l'étage 2 : la partie continue (héros debout, anges à 1 PV) ; d'autres graines si le possédé est démasqué avant
            bool revealed = false;
            int[] more = { 31, 7, 12, 5 };
            for (int k = 0; k < more.Length && !revealed; k++)
            {
                if (k > 0) BeauFresh(more[k]);
                poss = BeauPoss();
                if (poss < 0) continue;
                bool can = _c.AdvanceUntil(poss, v =>
                {
                    bool stop = v.over || (v.phase == "Combat" && !v.endedTurn && v.hand.Count > 0 && v.hasFlow && v.flow.grid != null && v.flow.grid.canReveal);
                    if (!stop) BeauImmortal(true);
                    return stop;
                }, 60000) && !View(poss).over;
                if (!can) { Debug.Log("[CLIC] BEAU : graine " + more[k] + ", pas de Révélation possible (démasqué avant, ou partie finie)"); continue; }
                revealed = true;
                int loyal = _c.Authority.Players.First(p => p != poss);
                _c.SelectSeat(poss);
                yield return BeauCalm(1.8f);
                Screen.DebugClear();
                SendMouse(new Vector2(1100f, 400f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                yield return B("possede_combat_se_reveler");
                Screen.DebugRevealClick(); yield return new WaitForSecondsRealtime(0.4f);
                yield return B("possede_combat_se_reveler_sur");
                Screen.DebugRevealClick(); yield return new WaitForSecondsRealtime(0.6f);
                if (!View(poss).flow.grid.revelation) { BeauMiss("revelation (le second clic ne révèle pas)"); break; }
                _c.SelectSeat(loyal); Settle(); yield return new WaitForSecondsRealtime(0.7f);
                yield return B("revelation_bandeau", false);
                yield return new WaitForSecondsRealtime(3.5f); Settle(); Screen.DebugCloseMemory();
                SendMouse(new Vector2(1880f, 600f), false, false); yield return new WaitForSecondsRealtime(0.5f);
                if (CombatScreen.PaintedFights) Check(Screen.DebugFightBack == "revelation" && Screen.DebugFightBackGrains > 0, "lot BEAU : la Révélation a son fond peint (« " + Screen.DebugFightBack + " », " + Screen.DebugFightBackGrains + " grains)");
                yield return B("revelation_combat_vu_d_un_loyal");
                _c.SelectSeat(poss); Settle(); yield return new WaitForSecondsRealtime(1.2f); Screen.DebugCloseMemory();
                yield return B("revelation_combat_vu_du_possede");
            }
            if (!revealed) BeauMiss("possede_combat_se_reveler, revelation (aucune des quatre parties n'arrive à une Révélation possible)");
        }

        /// <summary>Lot BEAU, b et c : une partie de robots sur la grande carte, héros debout ; on s'arrête sur chaque écran pas encore pris
        /// (Bagage, élection, boule, direction, combats de décors différents, feuille de Victoire, paquets, Tri, coffre, lieux, avis, fin).</summary>
        private IEnumerator BeauMarche(int me)
        {
            const int Bag = (int)Deck.Rules.Flow.FlowPhase.Bag, Elec = (int)Deck.Rules.Flow.FlowPhase.Election, Move = (int)Deck.Rules.Flow.FlowPhase.GrandMap,
                      Lant = (int)Deck.Rules.Flow.FlowPhase.Lantern, Place = (int)Deck.Rules.Flow.FlowPhase.Place, Info = (int)Deck.Rules.Flow.FlowPhase.MapInfo,
                      Evt = (int)Deck.Rules.Flow.FlowPhase.Event, Council = (int)Deck.Rules.Flow.FlowPhase.Council;
            var seen = _beauSeen;
            int lastNotice = -1;
            var perFloor = new Dictionary<int, int>();
            System.Func<PlayerView, string> want = v =>
            {
                if (!v.hasFlow || v.flow == null) return null;
                var f = v.flow; int ph = f.phase;
                if (ph == Bag) return seen.Contains("bagage") ? null : "bagage";
                if (ph == Elec && !seen.Contains("election")) return "election";
                if (ph == Lant && !seen.Contains("boule") && f.grid.chief >= 0 && f.grid.chief != BeauPoss()) return "boule";
                if (ph == Move && f.grid.steps >= 1 && !seen.Contains("direction") && f.grid.chief >= 0 && f.grid.chief != BeauPoss()) return "direction";
                if (ph == Move && f.grid.floor >= 1 && !seen.Contains("etage:" + f.grid.floor)) return "etage:" + f.grid.floor;
                if (v.phase == "Combat" && !v.over && f.combat != null && v.hand.Count > 0 && !v.endedTurn)
                {
                    // sur la grande carte toutes les rencontres s'appellent « _carte » : le décor suit le ciel de l'étage (chapitre) ;
                    // un combat par ciel et par sorte (anges, gardien, sous-boss), plus le combat final
                    string id = f.combat.final ? "final" : (f.chapterId ?? "") + "_" + BeauKind(f.combat.encounterId);
                    if (!seen.Contains("combat:" + id)) return "combat:" + id;
                }
                if (v.phase == "Reward" && v.rewardPending && f.reward != null)
                {
                    if (!seen.Contains("victoire")) return "victoire";
                    if (!seen.Contains("tri") && f.reward.packs.Any(p => p.sort > 0)) return "tri";
                }
                if (ph == Evt && f.evt != null)
                {
                    if (f.evt.stage == 2 && f.evt.myRelic == -2 && !seen.Contains("coffre")) return "coffre";
                    if (f.evt.stage == 3 && !seen.Contains("insigne")) return "insigne";
                }
                if (ph == Place && f.grid != null && !string.IsNullOrEmpty(f.grid.placeId))
                {
                    string k = "lieu_vote:" + f.grid.placeId;
                    if (!seen.Contains(k) && (f.grid.placeId == "christ" || seen.Count(x => x.StartsWith("lieu_vote:")) < 3)) return k;
                }
                if (ph == Info && f.grid != null && !f.grid.acked)
                {
                    string k = "lieu_info:" + f.grid.title;
                    if (!seen.Contains(k) && seen.Count(x => x.StartsWith("lieu_info:")) < 3) return k;
                }
                if (ph != Info && f.notice != null && f.notice.id > lastNotice && CombatScreen.MapScenes.ContainsKey(f.notice.title ?? "") && !seen.Contains("avis")) return "avis";
                if (ph == Council && f.council != null && f.council.stage == 0 && !seen.Contains("conseil")) return "conseil";
                return null;
            };
            foreach (int seed in new[] { 31, 44, 52, 7 })
            {
                // une partie montre trois ciels et Salem : on en rejoue tant qu'il manque des décors, le Tri ou la fin
                int skies = seen.Where(x => x.StartsWith("combat:") && x != "combat:final").Select(x => x.Substring(7, x.LastIndexOf('_') - 7)).Distinct().Count();
                if (seen.Contains("fin_de_partie_victoire") && seen.Contains("combat:final") && skies >= 5 && seen.Contains("tri")) break;
                BeauFresh(seed); lastNotice = -1;
                Debug.Log("[CLIC] BEAU : partie sur la grande carte, graine " + seed);
                for (int guard = 0; guard < 400 && !_c.Over; guard++)
                {
                    string key = null;
                    bool got = _c.AdvanceUntil(me, v =>
                    {
                        if (v.over) return true;
                        key = want(v);
                        if (key != null) return true;
                        BeauImmortal(true);
                        return false;
                    }, 60000);
                    if (!got) { Debug.Log("[CLIC] BEAU : la partie n'avance plus (graine " + seed + ", phase " + View(me).phase + ")"); break; }
                    if (View(me).over) { yield return BeauEnd(me); break; }
                    if (key == null) continue;
                    int s = BeauLoyal(me);
                    seen.Add(key);
                    if (key == "bagage") { _c.SelectSeat(s); yield return BeauCalm(1.5f); yield return B("bagage"); }
                    else if (key == "election") { _c.SelectSeat(s); yield return BeauCalm(1.4f); yield return B("carte_election_du_chef"); }
                    else if (key == "boule")
                    {
                        int chief = View(me).flow.grid.chief;
                        int watcher = _c.Authority.Players.First(p => p != chief && p != BeauPoss());
                        bool b0 = _c.botsForOtherSeats; _c.botsForOtherSeats = false;
                        _c.SelectSeat(watcher); yield return BeauCalm(1.0f); yield return B("carte_loyal_pendant_la_boule");
                        _c.SelectSeat(chief); yield return BeauCalm(1.0f); yield return B("carte_chef_boule");
                        Vector2 ball = Screen.DebugTargetStage("grid:ball");
                        if (ball.x > -900f)
                        {
                            yield return Click(ball); yield return new WaitForSecondsRealtime(1.3f);
                            SendMouse(new Vector2(1500f, 760f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                            yield return B("carte_chef_boule_chiffre");
                        }
                        else BeauMiss("carte_chef_boule_chiffre (la boule n'est pas à l'écran du Chef)");
                        _c.botsForOtherSeats = b0; _c.SelectSeat(me);
                    }
                    else if (key == "direction")
                    {
                        int chief = View(me).flow.grid.chief;
                        int loyal = _c.Authority.Players.First(p => p != chief && p != BeauPoss());
                        _c.SelectSeat(loyal); yield return BeauCalm(1.2f);
                        SendMouse(new Vector2(1500f, 760f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                        yield return B("carte_loyal_direction");
                        _c.SelectSeat(chief); yield return BeauCalm(1.0f);
                        yield return B("carte_chef_direction");
                        _c.SelectSeat(me);
                    }
                    else if (key.StartsWith("etage:"))
                    {
                        _c.SelectSeat(s); yield return BeauCalm(1.4f);
                        SendMouse(new Vector2(1500f, 760f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                        yield return B("carte_etage_" + (View(s).flow.grid.floor + 1));
                    }
                    else if (key.StartsWith("combat:"))
                    {
                        var cb = View(me).flow.combat;
                        int floor = View(me).flow.grid != null ? View(me).flow.grid.floor : 0;
                        perFloor[floor] = (perFloor.TryGetValue(floor, out int n0) ? n0 : 0) + 1;
                        yield return BeauCombat(s, cb.final, key.Substring(7), floor);
                    }
                    else if (key == "victoire" || key == "tri") yield return BeauVictoire(s, key == "victoire");
                    else if (key == "coffre") { _c.SelectSeat(s); yield return BeauCalm(2.5f); yield return B("coffre_reliques"); }
                    else if (key == "insigne") { _c.SelectSeat(s); yield return BeauCalm(2.5f); yield return B("coffre_insigne"); }
                    else if (key.StartsWith("lieu_vote:"))
                    {
                        string pid = key.Substring(10);
                        _c.SelectSeat(s); yield return BeauCalm(1.4f);
                        SendMouse(new Vector2(1400f, 1060f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                        yield return B(pid == "christ" ? "evenement_christ_cosmique" : "carte_lieu_" + BeauSlug(pid));
                    }
                    else if (key.StartsWith("lieu_info:"))
                    {
                        string title = key.Substring(10);
                        string id = CombatScreen.MapScenes.TryGetValue(title, out string sid) ? sid : BeauSlug(title);
                        _c.SelectSeat(s); yield return BeauCalm(1.2f);
                        SendMouse(new Vector2(1400f, 1060f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                        Debug.Log("[CLIC] BEAU : compte rendu « " + title + " » : " + string.Join(" / ", View(s).flow.grid.lines));
                        yield return B("carte_compte_rendu_" + id);
                    }
                    else if (key == "avis")
                    {
                        lastNotice = View(me).flow.notice.id;
                        string title = View(me).flow.notice.title;
                        _c.SelectSeat(me);
                        for (float w = 0f; (_c.Ui.CinematicPlaying || Screen.DebugAbductionOpen) && w < 15f; w += 0.2f) { _c.Ui.SkipCinematic(); yield return new WaitForSecondsRealtime(0.2f); }
                        BeauAccept(); yield return new WaitForSecondsRealtime(1.0f);
                        if (Screen.DebugNoticeSceneId == "") { seen.Remove("avis"); Debug.Log("[CLIC] BEAU : avis « " + title + " » pas ouvert à l'écran (déjà lu)"); }
                        else
                        {
                            SendMouse(new Vector2(1400f, 1060f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                            yield return B("carte_avis_" + Screen.DebugNoticeSceneId);
                        }
                        Screen.DebugDismissNotice();
                    }
                    else if (key == "conseil") yield return BeauConseilScreens(me);
                }
            }
            if (!seen.Contains("boule")) BeauMiss("carte du Chef avec la boule (aucune élection n'a donné un Chef loyal)");
            if (!seen.Contains("direction")) BeauMiss("carte_loyal_direction, carte_chef_direction");
            if (!seen.Contains("victoire")) BeauMiss("victoire_feuille_du_combat, recompenses_paquets");
            if (!seen.Contains("tri")) BeauMiss("tri (aucun paquet à Tri sur ces parties)");
            if (!seen.Contains("coffre")) BeauMiss("coffre_reliques (aucun coffre sur ces parties)");
            if (!seen.Contains("avis")) BeauMiss("carte_avis (aucun avis de lieu sur ces parties)");
            if (!seen.Any(x => x.StartsWith("lieu_info:"))) BeauMiss("carte_compte_rendu (aucun lieu à lire sur ces parties)");
        }

        /// <summary>Lot BEAU : les fonds peints (12 décembre). Une partie complète de robots sur l'ancienne carte, où chaque rencontre porte
        /// son nom (ch1_a … ch6_boss, ch4_main, final) : on s'arrête au premier tour de chaque rencontre pas encore vue, on contrôle que le
        /// fond peint est le sien (DebugFightBack) et que ses grains passent, et on capture. Après le premier combat : les écrans d'après
        /// combat (feuille de Victoire, souvenirs), où le lieu doit rester sous le voile.</summary>
        private IEnumerator BeauFonds(int me)
        {
            ArcanaAuthority.GrandMapMode = false; _c.fullGame = true;
            var ids = new HashSet<string>();
            bool after = false;
            foreach (int seed in new[] { 11, 23, 37 })
            {
                BeauFresh(seed);
                Debug.Log("[CLIC] BEAU : fonds peints, partie complète sur l'ancienne carte, graine " + seed);
                for (int guard = 0; guard < 200 && !_c.Over; guard++)
                {
                    string id = null;
                    bool got = _c.AdvanceUntil(me, v =>
                    {
                        if (v.over) return true;
                        if (v.phase == "Combat" && v.hasFlow && v.flow.combat != null && v.hand.Count > 0 && !v.endedTurn)
                        {
                            string k = v.flow.combat.final ? "final" : (v.flow.combat.encounterId ?? "");
                            if (k.Length > 0 && !ids.Contains(k)) { id = k; return true; }
                        }
                        BeauImmortal(true);
                        return false;
                    }, 60000);
                    if (!got || View(me).over || id == null) break;
                    ids.Add(id);
                    _c.SelectSeat(me);
                    yield return BeauCalm(6.0f);
                    Screen.DebugClear();
                    SendMouse(new Vector2(1100f, 400f), false, false); yield return new WaitForSecondsRealtime(0.5f);
                    string expected = id == "ch4_main" || id == "main_de_dieu" ? "main" : id == "diable" ? "final" : id;
                    var cb = View(me).flow.combat;
                    Check(Screen.DebugFightBack == expected && Screen.DebugFightBackGrains > 0, "lot BEAU : la rencontre « " + id + " » (" + cb.encounterName + ") a son fond peint « " + expected + " » (à l'écran : « " + Screen.DebugFightBack + " », " + Screen.DebugFightBackGrains + " grains ; " + cb.foes.Count + " anges, main " + View(me).hand.Count + ")");
                    yield return B("fond_" + BeauSlug(expected));
                    if (after) continue;
                    after = true;
                    if (!_c.AdvanceUntil(me, v => { if (v.over || (v.phase == "Reward" && v.rewardPending)) return true; BeauImmortal(true); return false; }, 6000) || View(me).over) continue;
                    _c.SelectSeat(me);
                    BeauAccept(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                    SendMouse(new Vector2(960f, 1060f), false, false);
                    yield return new WaitForSecondsRealtime(3.0f);
                    Check(Screen.DebugFightBack == expected, "lot BEAU : après le combat, le fond peint reste sous le voile (« " + Screen.DebugFightBack + " »)");
                    yield return B("fond_apres_combat_feuille");
                    float t0 = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup - t0 < 12f && Screen.DebugTargetStage("reward:0").x < -900f)
                    {
                        Settle(); Screen.DebugCloseMemory(); Screen.DebugSkipEndIntro();
                        if (Screen.DebugPvShown) yield return Click(new Vector2(1835f, 950f));
                        yield return new WaitForSecondsRealtime(0.5f);
                    }
                    yield return new WaitForSecondsRealtime(2.0f);
                    SendMouse(new Vector2(1880f, 600f), false, false); yield return new WaitForSecondsRealtime(0.4f);
                    Debug.Log("[CLIC] BEAU : souvenirs après le combat, fond « " + Screen.DebugFightBack + " »");
                    yield return B("fond_apres_combat_souvenirs");
                }
                // une autre partie seulement s'il manque encore un des lieux demandés
                if (new[] { "ch1_a", "ch2_boss", "ch3_b", "ch4_c", "ch5_elite", "ch5_boss", "ch6_a", "ch4_main", "final" }.All(ids.Contains)) break;
            }
            Debug.Log("[CLIC] BEAU : fonds peints vus (" + ids.Count + ") : " + string.Join(", ", ids.OrderBy(x => x)));
            foreach (string w in new[] { "ch1_a", "ch2_boss", "ch3_b", "ch4_c", "ch5_elite", "ch5_boss", "ch6_a", "ch4_main", "final" })
                if (!ids.Contains(w)) BeauMiss("fond_" + (w == "ch4_main" ? "main" : w) + " (la rencontre n'est pas venue sur ces parties)");
        }

        /// <summary>Lot BEAU : un combat à son premier tour, main pleine, sans bulle ; au premier, en plus : une carte survolée, la pioche
        /// ouverte, le menu Échap, la carte ouverte par-dessus, le coup d'un ange ; au combat final, la vue du possédé (il tient Melchisédech).</summary>
        private IEnumerator BeauCombat(int s, bool final, string id, int floor)
        {
            var seen = _beauSeen;
            _beauCombats++;
            _c.SelectSeat(s);
            yield return BeauCalm(6.0f); // le bandeau de la voix off a le temps de partir
            Screen.DebugClear();
            SendMouse(new Vector2(1100f, 400f), false, false); yield return new WaitForSecondsRealtime(0.5f);
            var cb = View(s).flow.combat;
            string name = final ? "combat_final_melchisedech" : "combat_" + _beauCombats.ToString("00") + "_etage" + (floor + 1) + "_" + BeauSlug(id);
            Debug.Log("[CLIC] BEAU : " + name + " : rencontre « " + id + " » (" + cb.encounterName + "), chapitre « " + View(s).flow.chapterId + " », anges " + string.Join(", ", cb.foes.Select(f => f.foeId)) + ", main " + View(s).hand.Count);
            if (CombatScreen.PaintedFights)
                Check(Screen.DebugFightBack.Length > 0 && Screen.DebugFightBackGrains > 0, "lot BEAU : " + name + " (« " + cb.encounterName + " ») a un fond peint (« " + Screen.DebugFightBack + " », " + Screen.DebugFightBackGrains + " grains)");
            yield return B(name);
            if (final)
            {
                int poss = BeauPoss();
                if (poss >= 0 && poss != s)
                {
                    _c.SelectSeat(poss); yield return BeauCalm(1.6f);
                    yield return B("possede_combat_final");
                    // « TES BONUS » : une plaque, le détail en bulle au survol
                    yield return BHover("possede_combat_final_bonus_survole", new Vector2(150f, 304f));
                    SendMouse(new Vector2(1100f, 400f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                    _c.SelectSeat(s); yield return BeauCalm(0.6f);
                }
            }
            if (seen.Add("survol") && Screen.DebugHandCount > 0)
            {
                Screen.DebugHover(Mathf.Min(2, Screen.DebugHandCount - 1));
                yield return new WaitForSecondsRealtime(0.8f);
                yield return B("combat_carte_survolee");
                Screen.DebugHover(-1); Screen.DebugClear();
                yield return new WaitForSecondsRealtime(0.3f);
            }
            if (seen.Add("pioche"))
            {
                yield return Click(new Vector2(62f, 1008f));
                yield return new WaitForSecondsRealtime(0.5f);
                if (Screen.DebugPopupOpen) { SendMouse(new Vector2(1100f, 400f), false, false); yield return new WaitForSecondsRealtime(0.3f); yield return B("pile_de_pioche"); }
                else BeauMiss("pile_de_pioche (le clic sur la pioche n'ouvre rien)");
                Screen.DebugClosePopup(); yield return new WaitForSecondsRealtime(0.3f);
            }
            if (seen.Add("menu"))
            {
                Screen.DebugShowMenu(); yield return new WaitForSecondsRealtime(0.7f);
                yield return B("menu_echap");
                Screen.DebugShowSettings(); yield return new WaitForSecondsRealtime(0.5f);
                yield return B("menu_reglages");
                Screen.DebugClosePopup(); yield return new WaitForSecondsRealtime(0.3f);
            }
            if (seen.Add("carte_ouverte"))
            {
                Screen.DebugMap(true); yield return new WaitForSecondsRealtime(0.6f);
                yield return B("carte_ouverte_en_combat");
                Screen.DebugMap(false); yield return new WaitForSecondsRealtime(0.3f);
            }
            if (!seen.Contains("coup_ange"))
            {
                // comme le test complet : un geste de robot à la fois, jusqu'à voir un héros reculer sous le coup d'un ange
                for (int round = 0; round < 80; round++)
                {
                    if (View(s).phase != "Combat" || View(s).over) break;
                    BeauImmortal(false);
                    _c.StepSeat(s); _c.StepOthers(s);
                    float t2 = Time.realtimeSinceStartup;
                    while (!Screen.DebugHeroRecoil && Time.realtimeSinceStartup - t2 < (Screen.DebugStrikesPlaying ? 2.5f : 0.9f)) yield return null;
                    if (!Screen.DebugHeroRecoil) continue;
                    seen.Add("coup_ange");
                    yield return B("combat_coup_d_un_ange", false);
                    yield return new WaitForSecondsRealtime(0.25f);
                    yield return B("combat_heros_touche", false);
                    yield return new WaitForSecondsRealtime(1.5f);
                    break;
                }
                if (!seen.Contains("coup_ange")) Debug.Log("[CLIC] BEAU : pas de coup d'ange vu sur ce combat (« " + id + " »)");
            }
        }

        /// <summary>Lot BEAU : la feuille de Victoire d'un combat gagné, puis les paquets de cartes ; un paquet à Tri ouvre « LE TRI ».</summary>
        private IEnumerator BeauVictoire(int s, bool sheet)
        {
            var seen = _beauSeen;
            _c.SelectSeat(s);
            BeauAccept(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
            SendMouse(new Vector2(960f, 1060f), false, false);
            if (sheet)
            {
                for (float w = 0f; !Screen.DebugPvShown && w < 4f; w += 0.2f) yield return new WaitForSecondsRealtime(0.2f);
                yield return new WaitForSecondsRealtime(2.6f);
                Settle(); Screen.DebugCloseMemory(); yield return null;
                Debug.Log("[CLIC] BEAU : feuille de Victoire (procès-verbal à l'écran : " + Screen.DebugPvShown + ")");
                yield return B("victoire_feuille_du_combat");
            }
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 12f && Screen.DebugTargetStage("reward:0").x < -900f)
            {
                Settle(); Screen.DebugCloseMemory(); Screen.DebugSkipEndIntro();
                if (Screen.DebugPvShown) yield return Click(new Vector2(1835f, 950f));
                yield return new WaitForSecondsRealtime(0.5f);
            }
            yield return new WaitForSecondsRealtime(2.0f);
            SendMouse(new Vector2(1880f, 600f), false, false); yield return new WaitForSecondsRealtime(0.4f);
            if (Screen.DebugTargetStage("reward:0").x < -900f) { if (sheet) BeauMiss("recompenses_paquets (les paquets ne viennent pas après la feuille)"); yield break; }
            if (sheet) yield return B("recompenses_paquets");
            var packs = View(s).flow.reward.packs;
            int pi = packs.FindIndex(p => p.sort > 0);
            if (pi < 0 || seen.Contains("tri_fait") || Screen.DebugTargetStage("reward:" + pi).x < -900f) yield break;
            seen.Add("tri"); seen.Add("tri_fait");
            yield return Click(Screen.DebugTargetStage("reward:" + pi));
            yield return new WaitForSecondsRealtime(1.2f);
            if (!Screen.DebugTriOpen) { BeauMiss("tri (PRENDRE un paquet à Tri n'ouvre pas « LE TRI »)"); yield break; }
            SendMouse(new Vector2(960f, 1060f), false, false); yield return new WaitForSecondsRealtime(0.4f);
            yield return B("tri");
            for (int k = 0; k < Screen.DebugTriCards && Screen.DebugTriPicked < Screen.DebugTriNeed; k++)
            {
                Vector2 cp = Screen.DebugTargetStage("tri:carte" + k);
                if (cp.x < -900f) continue;
                yield return Click(cp); yield return new WaitForSecondsRealtime(0.3f);
            }
            SendMouse(new Vector2(960f, 1060f), false, false); yield return new WaitForSecondsRealtime(0.4f);
            yield return B("tri_cartes_cochees");
            Vector2 go = Screen.DebugTargetStage("tri:sortir");
            if (go.x > -900f) { yield return Click(go); yield return new WaitForSecondsRealtime(1.2f); }
        }

        /// <summary>Lot BEAU : l'écran de fin de partie (victoire ou défaite), et « Nouveau héros » s'il se pose dessus.</summary>
        private IEnumerator BeauEnd(int me)
        {
            int s = BeauLoyal(me);
            _c.SelectSeat(s);
            for (float w = 0f; (FilmPlayer.Playing || _c.Ui.CinematicPlaying) && w < 8f; w += 0.2f) { _c.Ui.SkipCinematic(); yield return new WaitForSecondsRealtime(0.2f); }
            yield return new WaitForSecondsRealtime(2.5f);
            Screen.DebugSkipEndIntro();
            yield return new WaitForSecondsRealtime(1.5f);
            Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
            var over = View(s).hasFlow ? View(s).flow.over : null;
            string nm = over != null && over.winner == "restes" ? "fin_de_partie_victoire" : "fin_de_partie_defaite";
            Debug.Log("[CLIC] BEAU : fin de partie « " + (over != null ? over.winner + " · " + over.title : "?") + " »");
            if (Screen.DebugUnlockOpen)
            {
                if (_beauSeen.Add("nouveau_heros")) yield return B("nouveau_heros");
                Vector2 cont = Screen.DebugTargetStage("unlock:continuer");
                if (cont.x > -900f) { yield return Click(cont); yield return new WaitForSecondsRealtime(0.8f); }
            }
            SendMouse(new Vector2(960f, 1060f), false, false); yield return new WaitForSecondsRealtime(0.3f);
            if (_beauSeen.Add(nm)) yield return B(nm);
        }

        /// <summary>Lot BEAU : le hall du Carole Hotel, le bazar de Salem, l'amélioration d'une carte, le Manchot (de près, roues qui tournent, tirage).</summary>
        private IEnumerator BeauHotel(int me)
        {
            BeauFresh(43);
            bool b0 = _c.botsForOtherSeats; _c.botsForOtherSeats = false;
            var game = _c.Authority.Game;
            _c.AdvanceUntil(me, v => v.hasFlow && v.flow.phase != (int)Deck.Rules.Flow.FlowPhase.Bag && v.phase != "Combat", 2000);
            game.ForceHotel();
            foreach (var l in game.Run.Party) l.Gold = 200;
            int s = BeauLoyal(me), other = _c.Authority.Players.First(p => p != s);
            _c.SelectSeat(other); _c.SelectSeat(s);
            yield return BeauCalm(3.4f);
            if (View(s).phase != "Camp") { BeauMiss("hotel_hall, bazar, amélioration, Manchot (l'hôtel ne s'ouvre pas : phase " + View(s).phase + ")"); _c.botsForOtherSeats = b0; yield break; }
            SendMouse(new Vector2(960f, 1060f), false, false); yield return new WaitForSecondsRealtime(0.3f);
            yield return B("hotel_hall");
            Screen.DebugHotel(1); yield return new WaitForSecondsRealtime(0.9f);
            yield return B("hotel_bazar_de_salem");
            Screen.DebugHotel(2); yield return new WaitForSecondsRealtime(0.9f);
            yield return B("hotel_amelioration");
            Screen.DebugHotel(3); yield return new WaitForSecondsRealtime(0.9f);
            yield return B("hotel_manchot");
            yield return Click(ManchotButton); yield return new WaitForSecondsRealtime(0.7f);
            yield return B("hotel_manchot_roues", false);
            for (float w = 0f; !Screen.DebugSlotRevealed && w < 6f; w += 0.1f) yield return new WaitForSecondsRealtime(0.1f);
            yield return new WaitForSecondsRealtime(0.6f);
            SendMouse(new Vector2(960f, 1060f), false, false); yield return new WaitForSecondsRealtime(0.3f);
            yield return B("hotel_manchot_tirage");
            Screen.DebugHotel(0); yield return new WaitForSecondsRealtime(0.4f);
            _c.botsForOtherSeats = b0;
        }

        /// <summary>Ouvre le bazar de Salem d'une partie neuve (graine donnée) pour un siège loyal, 200 pièces en poche. Rend le siège, -1 si l'hôtel ne s'ouvre pas.</summary>
        private int BeauOpenBazar(int me, int seed)
        {
            BeauFresh(seed);
            _c.botsForOtherSeats = false;
            var game = _c.Authority.Game;
            _c.AdvanceUntil(me, v => v.hasFlow && v.flow.phase != (int)Deck.Rules.Flow.FlowPhase.Bag && v.phase != "Combat", 2000);
            game.ForceHotel();
            foreach (var l in game.Run.Party) l.Gold = 200;
            int s = BeauLoyal(me), other = _c.Authority.Players.First(p => p != s);
            _c.SelectSeat(other); _c.SelectSeat(s);
            return View(s).phase == "Camp" && View(s).flow.hotel != null ? s : -1;
        }

        /// <summary>Lot BEAU : « Le Grand Oubli » au bazar (demande de Loïc du 12 décembre, 23 h 17). L'article grisé avec un deck de 10 cartes,
        /// puis, avec 34 cartes, l'article dans la vitrine, le choix (20 gardées d'avance), une carte survolée, une carte oubliée de plus
        /// (19 / 20, bouton éteint), remise, l'achat au clic, l'article vendu. Parties : « -deck-beau-parties 9 ».</summary>
        private IEnumerator BeauGrandOubli(int me)
        {
            bool b0 = _c.botsForOtherSeats;
            int s = BeauOpenBazar(me, 43);
            if (s < 0) { BeauMiss("Grand Oubli : le bazar ne s'ouvre pas (graine 43)"); _c.botsForOtherSeats = b0; yield break; }
            var game = _c.Authority.Game;
            yield return BeauCalm(3.0f);
            Screen.DebugHotel(1); yield return new WaitForSecondsRealtime(1.0f);
            var item0 = View(s).flow.hotel.shop.FirstOrDefault(x => x.kind == "grand_oubli");
            Check(item0 != null && Screen.DebugTrimArticle == (View(s).flow.deck.Count <= 20 ? "plein" : "ok"),
                "lot BEAU : le Grand Oubli est dans la vitrine du bazar (" + Screen.DebugTrimArticle + ", deck de " + View(s).flow.deck.Count + ")");
            if (item0 == null) { _c.botsForOtherSeats = b0; yield break; }
            // un deck de 34 cartes : des cartes de sa classe, comme après une longue partie
            var l = game.Run.Party[s];
            var pool = game.Cat.Cards.Values.Where(c => c.ClassId == l.ClassId && !c.Louche && c.Kind != Deck.Rules.Arcana.CardKind.Malediction
                && c.Rarity != Deck.Rules.Arcana.Rarity.Depart).OrderBy(c => c.Id).ToList();
            for (int i = 0; l.Deck.Count < 34 && pool.Count > 0; i++) l.Deck.Add(new Deck.Rules.Arcana.CardInst { Def = pool[i % pool.Count], Up = i % 4 == 0 });
            _c.SelectSeat(s); yield return new WaitForSecondsRealtime(0.4f);
            Screen.DebugHotel(1); yield return new WaitForSecondsRealtime(1.0f);
            SendMouse(new Vector2(960f, 1060f), false, false); yield return new WaitForSecondsRealtime(0.3f);
            Check(Screen.DebugTrimArticle == "ok", "lot BEAU : avec 34 cartes, le Grand Oubli s'achète (" + Screen.DebugTrimArticle + ")");
            yield return B("hotel_bazar_grand_oubli");
            Vector2 art = Screen.DebugTargetStage("bazar:grand_oubli");
            yield return BHover("hotel_bazar_grand_oubli_survole", art);
            yield return Click(art); yield return new WaitForSecondsRealtime(1.0f);
            SendMouse(new Vector2(960f, 1060f), false, false); yield return new WaitForSecondsRealtime(0.3f);
            Check(Screen.DebugTrimOpen && Screen.DebugTrimCards == 34 && Screen.DebugTrimKept == 20 && Screen.DebugTrimReady,
                "lot BEAU : le choix du Grand Oubli s'ouvre, 34 cartes, 20 gardées d'avance (" + Screen.DebugTrimCards + ", " + Screen.DebugTrimKept + ")");
            yield return B("grand_oubli_choix");
            var item = View(s).flow.hotel.shop.First(x => x.kind == "grand_oubli");
            int first = item.keepHint.Count > 0 ? item.keepHint[0] : 0;
            Vector2 card = Screen.DebugTargetStage("oubli:carte" + first);
            yield return BHover("grand_oubli_carte_survolee", card);
            yield return Click(card); yield return new WaitForSecondsRealtime(0.6f);
            Check(Screen.DebugTrimKept == 19 && !Screen.DebugTrimReady, "lot BEAU : une carte gardée cliquée part : 19 / 20, le bouton s'éteint (" + Screen.DebugTrimKept + ")");
            yield return BHover("grand_oubli_19_sur_20", card);
            yield return Click(Screen.DebugTargetStage("oubli:carte" + first)); yield return new WaitForSecondsRealtime(0.6f);
            Check(Screen.DebugTrimKept == 20 && Screen.DebugTrimReady, "lot BEAU : recliquée, elle revient : 20 / 20 (" + Screen.DebugTrimKept + ")");
            int gold = l.Gold;
            yield return Click(Screen.DebugTargetStage("oubli:oublier")); yield return new WaitForSecondsRealtime(1.0f);
            SendMouse(new Vector2(960f, 1060f), false, false); yield return new WaitForSecondsRealtime(0.3f);
            var after = View(s).flow.hotel.shop.First(x => x.kind == "grand_oubli");
            Check(after.sold && View(s).flow.deck.Count == 20 && l.Gold == gold - after.price && !Screen.DebugTrimOpen,
                "lot BEAU : « OUBLIER LES 14 AUTRES » : deck de " + View(s).flow.deck.Count + ", " + (gold - l.Gold) + " pièces, article " + (after.sold ? "vendu" : "pas vendu"));
            Check(Screen.DebugTrimArticle == "vendu", "lot BEAU : l'article du Grand Oubli passe à « vendu » (" + Screen.DebugTrimArticle + ")");
            yield return B("hotel_bazar_grand_oubli_vendu");
            Screen.DebugHotel(0);
            _c.botsForOtherSeats = b0;
        }

        /// <summary>Lot BEAU : les mentions du bazar de Salem (12 décembre : des fiches de papier). Le bazar avec deux fiches, avec une seule,
        /// une fiche survolée, les étiquettes grises (pas assez de pièces), l'écran « TAMPONNER … SUR QUELLE CARTE ? », la fiche vendue, l'oubli.</summary>
        private IEnumerator BeauBazar(int me)
        {
            bool b0 = _c.botsForOtherSeats;
            int two = -1, one = -1;
            for (int seed = 43; seed < 75 && (two < 0 || one < 0); seed++)
            {
                int s0 = BeauOpenBazar(me, seed);
                if (s0 < 0) continue;
                int n = View(s0).flow.hotel.shop.Count(x => x.kind == "mention");
                if (n >= 2 && two < 0) two = seed;
                if (n == 1 && one < 0) one = seed;
            }
            Debug.Log("[CLIC] BEAU : bazar, graine à deux mentions : " + two + ", à une mention : " + one);
            if (one >= 0)
            {
                int s1 = BeauOpenBazar(me, one);
                yield return BeauCalm(3.0f);
                Screen.DebugHotel(1); yield return new WaitForSecondsRealtime(1.2f);
                SendMouse(new Vector2(960f, 1060f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                Check(Screen.DebugMentionSlips == 1, "lot BEAU : le bazar à une mention pose une fiche (" + Screen.DebugMentionSlips + ")");
                yield return B("hotel_bazar_une_mention");
                Screen.DebugHotel(0);
            }
            else BeauMiss("hotel_bazar_une_mention (aucune graine de 43 à 74 ne donne une seule mention)");
            int seedMain = two >= 0 ? two : one;
            if (seedMain < 0) { BeauMiss("bazar : fiches de mention (aucune mention au bazar sur 32 graines)"); _c.botsForOtherSeats = b0; yield break; }
            int s = BeauOpenBazar(me, seedMain);
            var game = _c.Authority.Game;
            yield return BeauCalm(3.0f);
            Screen.DebugHotel(1); yield return new WaitForSecondsRealtime(1.2f);
            SendMouse(new Vector2(960f, 1060f), false, false); yield return new WaitForSecondsRealtime(0.3f);
            var shop = View(s).flow.hotel.shop;
            Debug.Log("[CLIC] BEAU : bazar (graine " + seedMain + ") : " + string.Join(" ; ", shop.Select(x => x.kind + " « " + x.name + " » " + x.price + " : " + x.text)));
            Check(Screen.DebugMentionSlips == Mathf.Min(2, shop.Count(x => x.kind == "mention")), "lot BEAU : le bazar pose ses fiches de mention (" + Screen.DebugMentionSlips + ")");
            yield return B(two >= 0 ? "hotel_bazar_deux_mentions" : "hotel_bazar_mentions");
            // le carton sous la vitrine : la bourse, puis l'article survolé, en grand (24 décembre)
            Check(Screen.DebugShopTalk == "bourse", "lot BEAU : sans rien sous la souris, le carton du bazar montre la bourse (" + Screen.DebugShopTalk + ")");
            yield return this.Move(new Vector2(440f, 410f)); yield return new WaitForSecondsRealtime(0.6f);
            Check(Screen.DebugShopTalk.StartsWith(shop.First(x => x.kind == "carte").name + " | "), "lot BEAU : le carton du bazar dit la carte survolée (" + Screen.DebugShopTalk + ")");
            yield return BHover("hotel_bazar_carton_carte", new Vector2(446f, 414f));
            yield return BHover("hotel_bazar_carton_fiole", new Vector2(1454f, 666f));
            Debug.Log("[CLIC] BEAU : carton du bazar sur la planche du bas : " + Screen.DebugShopTalk);
            yield return this.Move(new Vector2(1640f, 282f)); yield return new WaitForSecondsRealtime(0.6f);
            Check(Screen.DebugShopTalk.StartsWith("Mention « "), "lot BEAU : le carton du bazar dit la mention survolée (" + Screen.DebugShopTalk + ")");
            yield return BHover("hotel_bazar_fiche_survolee", new Vector2(1652f, 288f));
            Debug.Log("[CLIC] BEAU : sous la souris, sur la fiche : " + HitsAt(new Vector2(1652f, 288f)));
            SendMouse(new Vector2(960f, 1060f), false, false); yield return new WaitForSecondsRealtime(0.3f);
            // pas assez de pièces : les étiquettes passent au gris
            foreach (var l in game.Run.Party) l.Gold = 5;
            _c.SelectSeat(s); yield return new WaitForSecondsRealtime(0.4f);
            Screen.DebugHotel(1); yield return new WaitForSecondsRealtime(1.0f);
            yield return B("hotel_bazar_etiquettes_grises");
            foreach (var l in game.Run.Party) l.Gold = 200;
            _c.SelectSeat(s); yield return new WaitForSecondsRealtime(0.4f);
            Screen.DebugHotel(1); yield return new WaitForSecondsRealtime(1.0f);
            // un clic sur la première fiche : le choix de la carte à tamponner
            // (de la première fiche qui a une carte à tamponner ; une fiche sans carte possible est grise et ne s'ouvre pas)
            var slips = View(s).flow.hotel.shop.Where(x => x.kind == "mention").Take(2).ToList();
            int gray = slips.FindIndex(x => !Screen.DebugMentionHasCard(x)), good = Mathf.Max(0, slips.FindIndex(x => Screen.DebugMentionHasCard(x)));
            if (gray >= 0)
            {
                yield return this.Move(new Vector2(1640f, 282f + gray * 190f)); yield return new WaitForSecondsRealtime(0.6f);
                Check(Screen.DebugShopTalk.EndsWith("Aucune carte ne convient"), "lot BEAU : une mention sans carte possible le dit (" + Screen.DebugShopTalk + ")");
                yield return BHover("hotel_bazar_mention_sans_carte", new Vector2(1652f, 288f + gray * 190f));
            }
            var mention = slips[good];
            yield return Click(new Vector2(1640f, 282f + good * 190f)); yield return new WaitForSecondsRealtime(1.0f);
            SendMouse(new Vector2(960f, 1060f), false, false); yield return new WaitForSecondsRealtime(0.3f);
            yield return B("hotel_bazar_tamponner_quelle_carte");
            // l'achat lui-même, par les règles : la première carte du deck qui accepte la mention
            bool bought = false;
            foreach (var card in View(s).flow.deck.ToList())
            {
                if (!string.IsNullOrEmpty(card.mention)) continue;
                _c.Authority.Submit(PlayerIntent.Flow(s, Deck.Rules.Flow.IntentKind.Buy, mention.index, card.index));
                var after = View(s).flow.hotel.shop.FirstOrDefault(x => x.index == mention.index);
                if (after != null && after.sold) { bought = true; Debug.Log("[CLIC] BEAU : « " + mention.name + " » tamponnée sur « " + card.name + " »"); break; }
            }
            Check(bought && View(s).flow.deck.Any(c => !string.IsNullOrEmpty(c.mention)), "lot BEAU : l'achat d'une mention marche toujours (une carte du deck la porte)");
            _c.SelectSeat(s); yield return new WaitForSecondsRealtime(0.4f);
            Screen.DebugHotel(1); yield return new WaitForSecondsRealtime(1.0f);
            SendMouse(new Vector2(960f, 1060f), false, false); yield return new WaitForSecondsRealtime(0.3f);
            yield return B("hotel_bazar_mention_vendue");
            // la corbeille : « QUELLE CARTE OUBLIER ? »
            yield return Click(new Vector2(1600f, 666f)); yield return new WaitForSecondsRealtime(1.0f);
            SendMouse(new Vector2(960f, 1060f), false, false); yield return new WaitForSecondsRealtime(0.3f);
            yield return B("hotel_bazar_oublier_quelle_carte");
            Screen.DebugHotel(0); yield return new WaitForSecondsRealtime(0.4f);
            _c.botsForOtherSeats = b0;
        }

        /// <summary>Lot BEAU : la mention « Marquée » (demande de Loïc du 13 décembre : « la carte marquée doit être obligatoirement dans ta main
        /// quand un combat commence »). Sa fiche au bazar (tampon : trois cartes en éventail, celle du milieu marquée d'un œil), survolée, le choix
        /// de la carte (les parades la prennent aussi), l'achat sur une parade, puis le combat suivant : la carte est dans la main de départ, son
        /// texte entier sur la carte. Seule : « -deck-beau-parties 10 ».</summary>
        private IEnumerator BeauMarquee(int me)
        {
            bool b0 = _c.botsForOtherSeats;
            int found = -1;
            for (int seed = 43; seed < 140 && found < 0; seed++)
            {
                int s0 = BeauOpenBazar(me, seed);
                if (s0 >= 0 && View(s0).flow.hotel.shop.Where(x => x.kind == "mention").Take(2).Any(x => x.id == "marquee")) found = seed;
            }
            Debug.Log("[CLIC] BEAU : graine dont le bazar montre « Marquée » : " + found);
            if (found < 0) { BeauMiss("hotel_bazar_marquee (aucune graine de 43 à 139 ne montre « Marquée » au bazar)"); _c.botsForOtherSeats = b0; yield break; }
            int s = BeauOpenBazar(me, found);
            yield return BeauCalm(3.0f);
            Screen.DebugHotel(1); yield return new WaitForSecondsRealtime(1.2f);
            SendMouse(new Vector2(960f, 1060f), false, false); yield return new WaitForSecondsRealtime(0.3f);
            var shown = View(s).flow.hotel.shop.Where(x => x.kind == "mention").Take(2).ToList();
            int row = shown.FindIndex(x => x.id == "marquee");
            var marquee = shown[row];
            Check(marquee.text == "Toujours en main au début d'un combat.", "lot BEAU : la fiche « Marquée » dit ce qu'elle fait (« " + marquee.text + " »)");
            yield return B("hotel_bazar_marquee");
            Vector2 slip = new Vector2(1640f, 282f + row * 190f);
            yield return BHover("hotel_bazar_marquee_survolee", slip + new Vector2(12f, 6f));
            SendMouse(new Vector2(960f, 1060f), false, false); yield return new WaitForSecondsRealtime(0.3f);
            // un clic sur la fiche : « TAMPONNER … SUR QUELLE CARTE ? », les parades comprises
            yield return Click(slip); yield return new WaitForSecondsRealtime(1.0f);
            SendMouse(new Vector2(960f, 1060f), false, false); yield return new WaitForSecondsRealtime(0.3f);
            yield return B("hotel_bazar_marquee_quelle_carte");
            // l'achat, par les règles : sur une parade (avant le 13 décembre, « Marquée » n'allait que sur une carte qui vise un ange)
            var parry = View(s).flow.deck.FirstOrDefault(c => c.kind == "parade" && string.IsNullOrEmpty(c.mention));
            if (parry == null) { BeauMiss("hotel_bazar_marquee_vendue (pas de parade sans mention dans le deck)"); Screen.DebugHotel(0); _c.botsForOtherSeats = b0; yield break; }
            _c.Authority.Submit(PlayerIntent.Flow(s, Deck.Rules.Flow.IntentKind.Buy, marquee.index, parry.index));
            var sold = View(s).flow.hotel.shop.FirstOrDefault(x => x.index == marquee.index);
            Check(sold != null && sold.sold && View(s).flow.deck.Any(c => c.index == parry.index && c.mention == "Marquée"),
                "lot BEAU : « Marquée » se tamponne sur une parade (« " + parry.name + " »)");
            _c.SelectSeat(s); yield return new WaitForSecondsRealtime(0.4f);
            Screen.DebugHotel(1); yield return new WaitForSecondsRealtime(1.0f);
            SendMouse(new Vector2(960f, 1060f), false, false); yield return new WaitForSecondsRealtime(0.3f);
            yield return B("hotel_bazar_marquee_vendue");
            Screen.DebugHotel(0); yield return new WaitForSecondsRealtime(0.4f);
            // le combat suivant : la parade Marquée est dans la main de départ
            bool fight = _c.AdvanceUntil(s, v =>
            {
                if (v.over) return true;
                BeauImmortal(false);
                return v.phase == "Combat" && v.round == 1 && v.hand.Count > 0 && !v.endedTurn;
            }, 60000) && !View(s).over;
            if (!fight) { BeauMiss("combat_main_carte_marquee (pas de combat après le bazar)"); _c.botsForOtherSeats = b0; yield break; }
            var hand = View(s).hand;
            Debug.Log("[CLIC] BEAU : main de départ du combat suivant : " + string.Join(" ; ", hand.Select(c => c.name + " : " + c.text)));
            int slot = hand.FindIndex(c => c.text != null && c.text.Contains("[Marquée]"));
            Check(slot >= 0, "lot BEAU : la carte Marquée est dans la main de départ du combat suivant (" + hand.Count + " cartes)");
            Check(slot >= 0 && Deck.Rules.Flow.FlowGlossary.For(hand[slot].text).Any(k => k.name == "Marquée" && k.text.StartsWith("Toujours en main au début d'un combat.")),
                "lot BEAU : la carte Marquée a sa bulle « Marquée » qui explique la mention");
            _c.SelectSeat(s);
            yield return BeauCalm(6.0f);
            Screen.DebugClear();
            SendMouse(new Vector2(1100f, 400f), false, false); yield return new WaitForSecondsRealtime(0.5f);
            yield return B("combat_main_carte_marquee");
            Vector2 at = slot >= 0 ? Screen.DebugHandPos(slot) : new Vector2(-999f, -999f);
            if (at.x > -900f) yield return BHover("combat_carte_marquee_survolee", at);
            _c.botsForOtherSeats = b0;
        }

        /// <summary>Lot BEAU : le Conseil, s'il n'est pas venu pendant la partie sur la grande carte : on l'ouvre de force après quelques combats.</summary>
        private IEnumerator BeauConseil(int me)
        {
            if (_beauSeen.Contains("conseil")) yield break;
            BeauFresh(43);
            bool met = _c.AdvanceUntil(me, v =>
            {
                if (v.over || (v.hasFlow && v.flow.phase == 9 && v.flow.council.stage == 0)) return true;
                BeauImmortal(true);
                return v.hasFlow && v.flow.reports != null && v.flow.reports.Count >= 2 && v.flow.phase != (int)Deck.Rules.Flow.FlowPhase.Combat && v.flow.phase != (int)Deck.Rules.Flow.FlowPhase.Reward;
            }, 20000) && !View(me).over;
            if (met && !(View(me).flow.phase == 9)) { _c.Authority.Game.ForceCouncil(); _c.SelectSeat(me); }
            if (!(View(me).hasFlow && View(me).flow.phase == 9 && View(me).flow.council.stage == 0)) { BeauMiss("conseil_bilan, conseil_election_du_chef, conseil_atouts (le Conseil ne s'ouvre pas : phase " + View(me).phase + ")"); yield break; }
            _beauSeen.Add("conseil");
            yield return BeauConseilScreens(me);
        }

        /// <summary>Lot BEAU : le Bilan, l'élection du Chef, un Atout sur la table. Les robots attendent ; les autres sièges votent par le test.</summary>
        private IEnumerator BeauConseilScreens(int me)
        {
            System.Func<PlayerView, int, bool> at = (v, st) => v.hasFlow && !v.over && v.flow.phase == 9 && v.flow.council.stage == st;
            System.Func<int, int, PlayerIntent> vote = (p, a) => PlayerIntent.Flow(p, Deck.Rules.Flow.IntentKind.Council, a);
            bool b0 = _c.botsForOtherSeats; _c.botsForOtherSeats = false;
            var others = _c.Authority.Players.Where(p => p != me).ToList();
            _c.SelectSeat(me);
            yield return BeauCalm(2.0f);
            yield return Move(new Vector2(960f, 330f)); yield return new WaitForSecondsRealtime(1.0f);
            yield return B("conseil_bilan");
            foreach (int p in _c.Authority.Players) _c.Authority.Submit(vote(p, 0));
            _c.SelectSeat(me);
            yield return new WaitForSecondsRealtime(1.6f);
            if (at(View(me), 1))
            {
                foreach (int p in others)
                {
                    var mine = View(p).flow.council.candidates.FirstOrDefault(o => o.index == me && o.allowed);
                    var any = View(p).flow.council.candidates.FirstOrDefault(o => o.index >= 0 && o.allowed);
                    if (mine != null || any != null) _c.Authority.Submit(vote(p, mine != null ? me : any.index));
                }
                _c.SelectSeat(me);
                yield return BeauCalm(1.0f);
                yield return Move(new Vector2(960f, 330f)); yield return new WaitForSecondsRealtime(1.0f);
                yield return B("conseil_election_du_chef");
                var mineAny = View(me).flow.council.candidates.FirstOrDefault(o => o.index >= 0 && o.allowed);
                _c.Authority.Submit(vote(me, mineAny != null ? mineAny.index : -1));
                _c.SelectSeat(me);
                yield return new WaitForSecondsRealtime(0.8f);
            }
            else BeauMiss("conseil_election_du_chef (étape " + (View(me).hasFlow && View(me).flow.council != null ? View(me).flow.council.stage : -1) + " après le Bilan)");
            if (at(View(me), 2))
            {
                foreach (int p in others)
                {
                    var any = View(p).flow.council.candidates.FirstOrDefault(o => o.index >= 0 && o.allowed);
                    if (any != null) _c.Authority.Submit(vote(p, any.index));
                }
                _c.SelectSeat(me);
                yield return BeauCalm(1.0f);
                yield return Move(new Vector2(960f, 330f)); yield return new WaitForSecondsRealtime(1.0f);
                yield return B("conseil_atouts");
            }
            else BeauMiss("conseil_atouts (étape " + (View(me).hasFlow && View(me).flow.council != null ? View(me).flow.council.stage : -1) + " après le Chef)");
            _c.botsForOtherSeats = b0;
            _c.SelectSeat(me);
        }

        /// <summary>Lot BEAU, d : des événements dans leur lieu (robots en attente), un compte rendu d'événement, puis le Christ cosmique
        /// (un lieu de la grande carte : des parties de robots jusqu'à tomber dessus) si la partie de la grande carte ne l'a pas croisé.</summary>
        private IEnumerator BeauEvenements(int me)
        {
            BeauFresh(43);
            bool b0 = _c.botsForOtherSeats; _c.botsForOtherSeats = false;
            var game = _c.Authority.Game;
            _c.AdvanceUntil(me, v => v.hasFlow && v.flow.phase != (int)Deck.Rules.Flow.FlowPhase.Bag && v.phase != "Combat", 2000);
            int s = BeauLoyal(me), other = _c.Authority.Players.First(p => p != s);
            yield return Move(new Vector2(1400f, 160f));
            foreach (string id in BeauEvents)
            {
                game.ForceEvent(id);
                _c.SelectSeat(other); _c.SelectSeat(s);
                yield return BeauCalm(1.5f);
                var e = View(s).flow.evt;
                if (e == null || e.id != id) { BeauMiss((id == "jugement" ? "jugement" : "evenement_" + id) + " (à l'écran : « " + (e != null ? e.id : "rien") + " », phase " + View(s).flow.phase + ")"); continue; }
                var spec = CombatScreen.SceneOf(id);
                if (spec == null || spec.layout != "objets") yield return new WaitForSecondsRealtime(2.4f); // les cartes des joueurs entrent en marchant
                Debug.Log("[CLIC] BEAU : événement « " + e.title + " » (" + id + "), dans son lieu : " + Screen.DebugSceneOn + " (« " + Screen.DebugSceneId + " »)");
                yield return B(id == "jugement" ? "jugement" : "evenement_" + id);
            }
            // un compte rendu : toute la table prend la première réponse de la Balance
            game.ForceEvent("balance");
            _c.SelectSeat(other); _c.SelectSeat(s);
            yield return BeauCalm(1.2f);
            var eb = View(s).flow.evt;
            if (eb != null && eb.id == "balance" && eb.options.Count > 0)
            {
                int opt = eb.options[0].index;
                yield return Click(Screen.DebugTargetStage("event:" + opt));
                yield return new WaitForSecondsRealtime(0.8f);
                yield return Move(new Vector2(1400f, 160f));
                yield return B("evenement_balance_mon_choix");
                VoteAll(s, Deck.Rules.Flow.IntentKind.VoteEvent, p => opt);
                for (float w = 0f; (_c.Ui.CinematicPlaying || Screen.DebugAbductionOpen) && w < 10f; w += 0.2f) { _c.Ui.SkipCinematic(); yield return new WaitForSecondsRealtime(0.2f); }
                BeauAccept(); yield return new WaitForSecondsRealtime(1.6f);
                var nt = View(s).flow.notice;
                Debug.Log("[CLIC] BEAU : après les votes de la Balance : phase " + View(s).flow.phase + ", avis « " + (nt != null ? nt.title : "") + " »");
                yield return B("evenement_compte_rendu");
                Screen.DebugDismissNotice();
            }
            else BeauMiss("evenement_compte_rendu (la Balance ne s'ouvre pas)");
            _c.botsForOtherSeats = b0;
            if (!_beauSeen.Contains("lieu_vote:christ"))
            {
                const int PlacePh = (int)Deck.Rules.Flow.FlowPhase.Place;
                bool ok = false;
                for (int seed = 31; seed < 61 && !ok; seed++)
                {
                    BeauFresh(seed);
                    ok = _c.AdvanceUntil(me, v => { if (v.over) return true; if (v.hasFlow && v.flow.phase == PlacePh && v.flow.grid.placeId == "christ") return true; BeauImmortal(true); return false; }, 6000) && !View(me).over;
                }
                if (ok)
                {
                    _beauSeen.Add("lieu_vote:christ");
                    s = BeauLoyal(me);
                    _c.SelectSeat(s); yield return BeauCalm(1.6f);
                    SendMouse(new Vector2(1400f, 1060f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                    yield return B("evenement_christ_cosmique");
                }
                else BeauMiss("evenement_christ_cosmique (30 parties de robots sans tomber sur sa case)");
            }
        }

        /// <summary>Lot BEAU, c : l'enquête, sur l'ancienne carte comme dans le test complet : une épreuve, la Veillée, le tableau d'enquête,
        /// le vote du tribunal.</summary>
        private IEnumerator BeauEnquete(int me)
        {
            ArcanaAuthority.GrandMapMode = false; _c.fullGame = false;
            int vigilSeed = -1;
            foreach (int sd in new[] { 11, 5, 3, 13, 21, 29, 34, 42, 7, 9, 17, 19, 23, 27, 31 })
            {
                _c.NewGame(sd);
                if (_c.AdvanceUntil(me, v => v.hasFlow && v.flow.phase == 8 && !v.flow.vigil.ready) && View(me).flow.reports.Count > 0) { vigilSeed = sd; break; }
            }
            Debug.Log("[CLIC] BEAU : enquête, graine " + vigilSeed + " (la première qui arrive à la Veillée)");
            if (vigilSeed < 0) { BeauMiss("epreuve, veillee, tableau d'enquête, tribunal (aucune partie de robots n'arrive à la Veillée)"); yield break; }
            BeauFresh(vigilSeed);
            yield return new WaitForSecondsRealtime(0.5f);
            if (_c.AdvanceUntil(me, v => v.hasFlow && v.flow.phase == 7 && v.flow.trial.iAct && v.flow.trial.myPick == -2))
            {
                _c.SelectSeat(me);
                yield return BeauCalm(2.6f);
                Debug.Log("[CLIC] BEAU : épreuve « " + View(me).flow.trial.title + " » (écran " + Screen.DebugClueScreen + ")");
                yield return B("epreuve");
            }
            else BeauMiss("epreuve (pas d'épreuve sur cette partie)");
            if (_c.AdvanceUntil(me, v => v.hasFlow && v.flow.phase == 8 && !v.flow.vigil.ready))
            {
                _c.SelectSeat(me);
                yield return BeauCalm(2.6f);
                yield return B("veillee");
                Screen.DebugOpenCarnet(); yield return new WaitForSecondsRealtime(0.6f);
                yield return B("tableau_d_enquete");
                Screen.DebugClosePopup(); yield return new WaitForSecondsRealtime(0.3f);
            }
            else BeauMiss("veillee, tableau_d_enquete");
            System.Func<PlayerView, bool> atVote = v => v.hasFlow && v.flow.phase == 5 && v.flow.tribunal.myVote == -2;
            bool tribunal = _c.AdvanceUntil(me, atVote);
            for (int ts = 1; !tribunal && ts <= 10; ts++)
            {
                BeauFresh(vigilSeed + 37 * ts);
                tribunal = _c.AdvanceUntil(me, atVote);
            }
            if (!tribunal) { BeauMiss("tribunal_vote (aucune partie n'arrive au tribunal)"); yield break; }
            _c.SelectSeat(me);
            yield return BeauCalm(3.0f);
            var keys = Screen.DebugVoteCards.Keys.ToList();
            if (keys.Count == 0) { BeauMiss("tribunal_vote (pas de carte à cliquer)"); yield break; }
            Screen.DebugVotePreview = true;
            yield return Click(Screen.DebugVoteCards[keys[0]]);
            yield return new WaitForSecondsRealtime(0.9f);
            yield return Move(new Vector2(960f, 330f));
            yield return B("tribunal_vote");
            Screen.DebugVotePreview = false;
        }

        /// <summary>Lot BEAU : la défaite (la table tombe au premier combat, sur la grande carte) ; puis, si la partie de la grande carte
        /// n'est pas allée au bout, le combat final et la victoire sur une partie courte de l'ancienne carte.</summary>
        private IEnumerator BeauFins(int me)
        {
            if (!_beauSeen.Contains("fin_de_partie_defaite"))
            {
                bool done = false;
                foreach (int seed in new[] { 31, 7, 12 })
                {
                    BeauFresh(seed);
                    if (!(_c.AdvanceUntil(me, v => v.over || v.phase == "Combat", 12000) && !View(me).over)) continue;
                    yield return BeauCalm(1.0f);
                    if (!_c.AdvanceUntil(me, v => { BeauDoom(); return v.over; }, 12000)) continue;
                    yield return BeauEnd(me);
                    done = true;
                    break;
                }
                if (!done) BeauMiss("fin_de_partie_defaite (la table ne tombe pas)");
            }
            if (!_beauSeen.Contains("fin_de_partie_victoire") || !_beauSeen.Contains("combat:final"))
            {
                ArcanaAuthority.GrandMapMode = false; _c.fullGame = false;
                bool done = false;
                foreach (int seed in new[] { 11, 13, 21, 5 })
                {
                    BeauFresh(seed);
                    bool ready = _c.AdvanceUntil(me, v =>
                    {
                        if (v.over || (v.phase == "Combat" && _c.Authority.Game.Final && v.hand.Count > 0 && !v.endedTurn)) return true;
                        BeauImmortal(true);
                        return false;
                    }, 20000) && !View(me).over;
                    if (!ready) continue;
                    if (_beauSeen.Add("combat:final")) yield return BeauCombat(BeauLoyal(me), true, "final", 0);
                    if (!_c.AdvanceUntil(me, v => { BeauImmortal(true); return v.over; }, 12000)) continue;
                    yield return BeauEnd(me);
                    done = true;
                    break;
                }
                if (!done) BeauMiss("combat_final_melchisedech, fin_de_partie_victoire (aucune partie courte n'arrive au combat final)");
            }
        }

        /// <summary>
        /// Lot YX : les trois yeux de Melchisédech (refonte du possédé, 13 décembre), sur la grande carte comme « JOUER ». La barre du haut montre
        /// trois yeux à la place de la Dîme ; au bas de la carte, un seul coup, l'Œil qui piège ; la page noire montre les trois yeux et le Murmure,
        /// sans carte d'objectif ; La Cène se joue dans son lieu, sans « Personne », et le possédé empoisonne son pain ; en combat, l'Œil qui frappe
        /// se clique dans la page noire puis sur un héros (l'œil s'ouvre sur sa carte, le bandeau, la pastille VISÉ), l'Œil qui réveille passe par
        /// « Les yeux de Melchisédech » et un ange blessé. Captures dans ArtDirection/yeux/.
        /// </summary>
        private IEnumerator LotYeux(int me)
        {
            const string dir = "../yeux/";
            const int Move = (int)Deck.Rules.Flow.FlowPhase.GrandMap, Ev = (int)Deck.Rules.Flow.FlowPhase.Event;
            bool full = _c.fullGame, bots = _c.botsForOtherSeats, grand = ArcanaAuthority.GrandMapMode, eyes = ArcanaAuthority.EyesMode,
                 sab = Deck.Rules.Flow.ArcanaGame.BotsSabotage, rev = Deck.Rules.Flow.ArcanaGame.BotsReveal, ball = ArcanaAuthority.BallTimer, park = _parkPointer;
            System.Action restore = () =>
            {
                ArcanaAuthority.GrandMapMode = grand; ArcanaAuthority.EyesMode = eyes; _c.fullGame = full; _c.botsForOtherSeats = bots;
                Deck.Rules.Flow.ArcanaGame.BotsSabotage = sab; Deck.Rules.Flow.ArcanaGame.BotsReveal = rev; ArcanaAuthority.BallTimer = ball; _parkPointer = park;
            };
            ArcanaAuthority.GrandMapMode = true; ArcanaAuthority.EyesMode = true; _c.fullGame = true; _c.botsForOtherSeats = false;
            Deck.Rules.Flow.ArcanaGame.BotsSabotage = false; Deck.Rules.Flow.ArcanaGame.BotsReveal = false; ArcanaAuthority.BallTimer = false;
            _parkPointer = true;

            // 0) les dessins
            string[] sprites = { "porte_prete", "porte_faite", "porte_barre", "porte_barre_faite", "detour_barre", "detour_barre_fait", "oeil_pret", "oeil_ferme", "oeil_perdu", "oeil_vise", "oeil_puce", "oeil_murmure", "oeil_barre_ouvert", "oeil_barre_ferme", "oeil_barre_perdu", "etat_mauvais_oeil", "oeil_ciel_rouge", "oeil_ciel_or" };
            var noSprite = sprites.Where(n => Resources.Load<Sprite>("Ui/" + n) == null).ToList();
            Check(noSprite.Count == 0, "lot YX : les " + sprites.Length + " dessins des yeux se chargent" + (noSprite.Count > 0 ? " (manquent : " + string.Join(", ", noSprite) + ")" : ""));
            var noArt = new[] { "oeil_frappe", "oeil_reveil", "oeil_piege" }.Where(id => Resources.Load<Texture2D>("CardArt/" + id) == null).ToList();
            Check(noArt.Count == 0, "lot YX : les trois cartes des yeux du combat final ont leur illustration" + (noArt.Count > 0 ? " (manquent : " + string.Join(", ", noArt) + ")" : ""));
            Check(CombatScreen.SceneOf("cene") != null, "lot YX : La Cène a son lieu (Resources/Scenes/scene_cene)");

            // 1) la partie, la barre du haut, l'Œil qui piège au bas de la carte
            _c.NewGame(31);
            int poss = BeauPoss();
            foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
            _c.SelectSeat(poss);
            yield return BeauCalm(1.0f);
            var f0 = View(poss).flow;
            Check(f0.eyesOn && f0.eyes.Count == 3 && f0.secret.active && f0.secret.eyesOn && f0.secret.eyes.Count == 3 && f0.dimeMax == 0,
                "lot YX : la partie sur la grande carte joue les trois yeux (eyesOn " + f0.eyesOn + ", " + f0.eyes.Count + " yeux publics, page noire " + f0.secret.eyesOn + ", Dîme max " + f0.dimeMax + ")");
            bool moving = _c.AdvanceUntil(poss, v => v.over || (v.hasFlow && v.flow.phase == Move && v.flow.possessed), 3000) && !View(poss).over;
            if (!moving) { Check(false, "lot YX : le possédé arrive sur la carte"); restore(); yield break; }
            _c.SelectSeat(poss);
            yield return BeauCalm(2.0f);
            Check(Screen.DebugTopEyes == "ouvert,ouvert,ouvert", "lot YX : la barre du haut montre les trois yeux ouverts, à la place de la Dîme (« " + Screen.DebugTopEyes + " »)");
            SendMouse(new Vector2(1400f, 800f), false, false); yield return new WaitForSecondsRealtime(0.3f);
            yield return Shot(dir + "unity_yeux_01_carte_barre.png");
            var coups = View(poss).flow.grid.coups;
            var trap = coups.FirstOrDefault(c => c.id == Deck.Rules.Flow.ArcanaGame.CoupSpoil);
            var doorCoup = coups.FirstOrDefault(c => c.id == Deck.Rules.Flow.ArcanaGame.CoupDoor);
            Check(doorCoup != null && doorCoup.direct && doorCoup.can && !doorCoup.used && Screen.DebugGridDoorButton.StartsWith("pret"),
                "lot YX : au bas de la carte, « Déplacer la Porte » part d'un clic et se clique (bouton « " + Screen.DebugGridDoorButton + " »)");
            // les sabotages de la carte sont remis à côté des yeux (FlowOptions.EyesSabotages), sans « Fausser la Porte » depuis le 24 décembre : six coups
            // avec l'Œil qui piège, le détour et la Porte
            int wantCoups = coups.Any(c => c.id >= Deck.Rules.Flow.ArcanaGame.SabEyesBase) ? 6 : 3;
            Check(trap != null && coups.Count == wantCoups && coups[0] == trap && coups[coups.Count - 1] == doorCoup && trap.name == "L'Œil qui piège",
                "lot YX : au bas de la carte, " + wantCoups + " coups, l'Œil qui piège en premier, la Porte en dernier (« " + (trap != null ? trap.name : "aucun") + " », " + coups.Count + " coups)");
            Vector2 at = trap != null ? Screen.DebugTargetStage("grid:coup" + trap.id) : new Vector2(-999f, -999f);
            if (at.x > -900f && trap.can)
            {
                yield return Click(at); yield return new WaitForSecondsRealtime(0.6f);
                SendMouse(new Vector2(1400f, 600f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                yield return Shot(dir + "unity_yeux_02_oeil_qui_piege_choisi.png");
                Vector2 cancel = Screen.DebugTargetStage("grid:sabcancel");
                if (cancel.x > -900f) { yield return Click(cancel); yield return new WaitForSecondsRealtime(0.4f); }
            }
            else Debug.Log("[CLIC] lot YX : l'Œil qui piège n'a pas de case à viser ici (pas de capture)");

            // 2) la page noire sur la carte
            yield return Click(new Vector2(1806f, 104f)); yield return new WaitForSecondsRealtime(0.6f);
            Check(Screen.DebugShadowOpen && Screen.DebugShadowObjective == "", "lot YX : l'onglet sombre ouvre la page noire des yeux, sans carte d'objectif (ouverte " + Screen.DebugShadowOpen + ", objectif « " + Screen.DebugShadowObjective + " »)");
            string[] st = Screen.DebugShadowEyeStates.Split(',');
            string trapWant = trap != null && trap.can ? "pret" : "reserve";
            Check(Screen.DebugShadowDoorState == "pret", "lot YX : sur la carte, la page noire dit « Déplacer la Porte » prêt (« " + Screen.DebugShadowDoorState + " »)");
            Check(st.Length == 3 && st[0] == "reserve" && st[1] == "reserve" && st[2] == trapWant,
                "lot YX : sur la carte, la page noire dit les deux yeux de combat en réserve et l'Œil qui piège « " + trapWant + " » (« " + Screen.DebugShadowEyeStates + " »)");
            SendMouse(new Vector2(960f, 1060f), false, false); yield return new WaitForSecondsRealtime(0.3f);
            yield return Shot(dir + "unity_yeux_03_page_noire_carte.png");
            Screen.DebugClosePopup(); yield return new WaitForSecondsRealtime(0.3f);

            int other = _c.Authority.Players.First(p => p != poss);

            // 2 bis) « Déplacer la Porte », une fois par étage : la table à 2 pas de la Porte, le Murmure le souffle ; un clic, la Porte part loin,
            // toute la table lit l'avis (jamais qui), on élit un nouveau Chef ; la ligne du bas et la petite porte du haut sont barrées pour tous
            {
                var game = _c.Authority.Game; var m = game.Grid;
                var to = m.Cases.FirstOrDefault(c => c != m.Pos && !c.Done && (c.Kind == Deck.Rules.Flow.CaseKind.Combat || c.Kind == Deck.Rules.Flow.CaseKind.Event || c.Kind == Deck.Rules.Flow.CaseKind.Nuee)
                    && Deck.Rules.Flow.GrandMap.Dist(c, m.Pos) == 2);
                if (to != null) { m.Door.Kind = Deck.Rules.Flow.CaseKind.Nuee; to.Kind = Deck.Rules.Flow.CaseKind.Porte; to.Encounter = null; m.Door = to; }
                _c.SelectSeat(other); _c.SelectSeat(poss); yield return BeauCalm(1.0f);
                var sv = View(poss).flow.secret;
                Check(to != null && sv.doorMove.ready && sv.whisperEye == Deck.Rules.Flow.ArcanaGame.DoorMoveId && sv.eyeReady,
                    "lot YX : la table à 2 pas de la Porte, le Murmure souffle de la déplacer (« " + sv.whisper + " », œil soufflé " + sv.whisperEye + ")");
                Check(Screen.DebugGridDoorButton == "pret,souffle", "lot YX : le bouton « Déplacer la Porte » porte l'anneau rouge du Murmure (« " + Screen.DebugGridDoorButton + " »)");
                SendMouse(new Vector2(1400f, 800f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                yield return Shot(dir + "unity_yeux_03b_carte_porte_soufflee.png");
                yield return Click(new Vector2(1806f, 104f)); yield return new WaitForSecondsRealtime(0.6f);
                Check(Screen.DebugShadowDoorState == "pret" && Screen.DebugShadowWhisperEye == Deck.Rules.Flow.ArcanaGame.DoorMoveId,
                    "lot YX : la page noire montre la Porte prête, cerclée par le Murmure (« " + Screen.DebugShadowDoorState + " », soufflé " + Screen.DebugShadowWhisperEye + ")");
                SendMouse(new Vector2(960f, 1060f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                yield return Shot(dir + "unity_yeux_03c_page_noire_porte_soufflee.png");
                Screen.DebugClosePopup(); yield return new WaitForSecondsRealtime(0.3f);
                _c.SelectSeat(other); yield return BeauCalm(1.0f);
                Check(Screen.DebugGridDoorLine == "encore" && Screen.DebugTopDoor == "encore" && View(other).flow.grid.coups.Count == 0,
                    "lot YX : un autre joueur lit en bas « le possédé peut encore déplacer la Porte » et voit la petite porte en haut (« " + Screen.DebugGridDoorLine + " », « " + Screen.DebugTopDoor + " »)");
                SendMouse(new Vector2(1400f, 800f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                yield return Shot(dir + "unity_yeux_03d_carte_vue_par_un_autre.png");
                Screen.DebugDismissNotice();
                _c.SelectSeat(poss); yield return BeauCalm(1.0f);
                // un compte rendu que l'autre joueur n'a pas encore pu lire quand la Porte s'en va (26 décembre : il disparaissait)
                var tell = typeof(Deck.Rules.Flow.ArcanaGame).GetMethod("Notice", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                if (tell != null) tell.Invoke(game, new object[] { "Seau", new[] { "Chacun gagne 40 pièces." } });
                var oldDoor = m.Door; int d0 = m.DoorDistance;
                Vector2 dAt = Screen.DebugTargetStage("grid:coup" + Deck.Rules.Flow.ArcanaGame.CoupDoor);
                if (dAt.x > -900f) { yield return Click(dAt); yield return new WaitForSecondsRealtime(0.8f); }
                Check(game.Run.DoorMoveUsed && m.Door != oldDoor && m.DoorDistance >= d0, "lot YX : un clic sur « Déplacer la Porte » la fait partir ailleurs, jamais plus près (bouton à " + dAt + ", " + d0 + " pas → " + m.DoorDistance + ")");
                var gi = View(other).flow;
                Check(gi.phase == (int)Deck.Rules.Flow.FlowPhase.MapInfo && gi.grid.title == "La Porte a changé de place" && gi.grid.lines.Count == 3
                    && gi.grid.lines.All(l => l.IndexOf(game.Run.Party[poss].Name, System.StringComparison.Ordinal) < 0),
                    "lot YX : toute la table lit « " + gi.grid.title + " » en " + gi.grid.lines.Count + " lignes, sans le nom du possédé");
                // le film de la Porte qui change de place (Loïc, 19 décembre) : celui de l'œil (pas la Cloche), et son fichier est là
                Check(Screen.DebugDoorFilmWanted.StartsWith("porte_") && !Screen.DebugDoorFilmWanted.StartsWith("porte_cloche_") && FilmPlayer.Has(Screen.DebugDoorFilmWanted),
                    "lot YX : la Porte déplacée demande son film (« " + Screen.DebugDoorFilmWanted + " », fichier présent : " + FilmPlayer.Has(Screen.DebugDoorFilmWanted) + ")");
                // avec -deck-films : le film part pour de vrai, par-dessus l'avis, et finit seul (7,3 s)
                if (FilmPlayer.Enabled)
                {
                    float tf = Time.realtimeSinceStartup; while (!FilmPlayer.Playing && Time.realtimeSinceStartup - tf < 4f) yield return null;
                    Check(FilmPlayer.Playing && Screen.DebugDoorFilm.StartsWith("porte_"), "lot YX : le film de la Porte part pour de vrai (« " + Screen.DebugDoorFilm + " », " + Screen.DebugDoorFilms + " film(s), en cours " + FilmPlayer.Playing + ")");
                    // le film a sa propre toile, au-dessus de la caméra des captures : on photographie la fenêtre du jeu elle-même
                    foreach (var (wait, tag) in new[] { (1.4f, "f_film_porte_oeil"), (1.3f, "g_film_porte_arrachee"), (2.4f, "h_film_porte_poteau") })
                    {
                        yield return new WaitForSecondsRealtime(wait); yield return new WaitForEndOfFrame();
                        Texture2D ftex = ScreenCapture.CaptureScreenshotAsTexture();
                        SaveBytes(Path.Combine(_dir, dir + "unity_yeux_03" + tag + ".png"), ftex.EncodeToPNG()); Destroy(ftex);
                    }
                    for (float w = 0f; FilmPlayer.Playing && w < 12f; w += 0.1f) yield return new WaitForSecondsRealtime(0.1f);
                    Check(!FilmPlayer.Playing, "lot YX : le film de la Porte finit seul");
                }
                _c.SelectSeat(other); yield return new WaitForSecondsRealtime(1.2f);
                if (tell != null)
                {
                    bool first = Screen.DebugNoticeOpen && View(other).flow.earlier.Any(n => n.title == "Seau");
                    yield return Click(new Vector2(1835f, 950f)); yield return new WaitForSecondsRealtime(0.6f);
                    Check(first && !Screen.DebugNoticeOpen, "lot YX : le compte rendu d'avant se lit d'abord, la Porte déplacée vient derrière (page ouverte : " + first + ", refermée d'un clic : " + !Screen.DebugNoticeOpen + " ; en attente : " + string.Join(", ", View(other).flow.earlier.Select(n => n.id + " " + n.title)) + ")");
                }
                Settle(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(0.3f);
                SendMouse(new Vector2(1400f, 800f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                yield return Shot(dir + "unity_yeux_03e_porte_deplacee_avis.png");
                _c.SelectSeat(poss);
                bool back = _c.AdvanceUntil(poss, v => v.over || (v.hasFlow && v.flow.phase == Move), 3000) && !View(poss).over;
                Check(back, "lot YX : après l'avis (le Chef de l'étage relit la boule), la table revient au vote de direction (phase " + View(poss).flow.phase + ")");
                _c.SelectSeat(poss); yield return BeauCalm(1.0f);
                Check(Screen.DebugGridDoorButton == "fait" && View(poss).flow.secret.doorMove.used, "lot YX : le bouton du possédé dit maintenant « fait » (« " + Screen.DebugGridDoorButton + " »)");
                _c.SelectSeat(other); yield return BeauCalm(1.0f);
                Check(Screen.DebugGridDoorLine == "fait" && Screen.DebugTopDoor == "fait", "lot YX : pour la table, la ligne du bas et la petite porte du haut sont barrées (« " + Screen.DebugGridDoorLine + " », « " + Screen.DebugTopDoor + " »)");
                SendMouse(new Vector2(1400f, 800f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                yield return Shot(dir + "unity_yeux_03f_porte_faite_vue_par_un_autre.png");
                _c.SelectSeat(poss); yield return BeauCalm(0.6f);
            }

            // 2 ter) « Détourner la table » (Loïc, 24 décembre), une fois par étage : le possédé choisit une direction au bas de la carte, toute la table
            // vote ailleurs, elle part quand même où il a voulu ; l'avis montre les deux écriteaux, jamais qui l'a fait
            {
                var game = _c.Authority.Game; var m = game.Grid;
                int detourId = Deck.Rules.Flow.ArcanaGame.CoupDetour;
                var dc = View(poss).flow.grid.coups.FirstOrDefault(c => c.id == detourId);
                Check(dc != null && dc.can && !dc.used && dc.dirs.Count > 1 && Screen.DebugGridDetourButton.StartsWith("pret") && Screen.DebugTopDetour == "encore",
                    "lot YX : au bas de la carte, « Détourner la table » se clique (bouton « " + Screen.DebugGridDetourButton + " », barre du haut « " + Screen.DebugTopDetour + " »)");
                int went = dc != null && dc.dirs.Count > 1 ? dc.dirs[0] : -1, wanted = went >= 0 ? dc.dirs[1] : -1;
                Vector2 dAt = Screen.DebugTargetStage("grid:coup" + detourId);
                if (went >= 0 && dAt.x > -900f)
                {
                    yield return Click(dAt); yield return new WaitForSecondsRealtime(0.6f);
                    SendMouse(new Vector2(1400f, 600f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                    yield return Shot(dir + "unity_yeux_03i_detour_choix.png");
                    Vector2 sAt = Screen.DebugTargetStage("grid:sab" + went);
                    if (sAt.x > -900f) { yield return Click(sAt); yield return new WaitForSecondsRealtime(0.6f); }
                    Check(Screen.DebugGridDetourButton.StartsWith("vise" + went) && View(poss).flow.secret.detourDir == went,
                        "lot YX : la direction choisie se lit sur le bouton (« " + Screen.DebugGridDetourButton + " », voulu " + went + ")");
                    SendMouse(new Vector2(1400f, 800f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                    yield return Shot(dir + "unity_yeux_03j_detour_choisi.png");
                    var fo = View(other).flow;
                    Check(fo.detourLeft && fo.grid.coups.Count == 0 && fo.grid.detourTook < 0 && fo.secret.detourDir < 0, "lot YX : avant le départ, un autre joueur ne sait rien du détour");
                    // la case d'arrivée est tenue pour déjà traversée : la table revient au vote juste après l'avis
                    var dest = m.Toward(went); bool wasDone = dest.Done; dest.Done = true;
                    _c.SelectSeat(other);
                    foreach (int p in _c.Authority.Players) _c.SubmitAs(PlayerIntent.Flow(p, Deck.Rules.Flow.IntentKind.MapMove, wanted));
                    yield return new WaitForSecondsRealtime(0.3f);
                    var gi = View(other).flow;
                    Check(m.Pos == dest && game.Run.DetourUsed && gi.phase == (int)Deck.Rules.Flow.FlowPhase.MapInfo && gi.grid.title == Deck.Rules.Flow.ArcanaGame.DetourTitle
                        && gi.grid.lines.All(l => l.IndexOf(game.Run.Party[poss].Name, System.StringComparison.Ordinal) < 0),
                        "lot YX : la table vote " + wanted + " et part " + went + " ; toute la table lit « " + gi.grid.title + " », sans le nom du possédé");
                    _c.SelectSeat(other); Settle(); yield return new WaitForSecondsRealtime(1.2f); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(0.3f);
                    Check(Screen.DebugDetourSigns == wanted + ">" + went, "lot YX : l'avis montre l'écriteau voulu et celui où la table est partie (« " + Screen.DebugDetourSigns + " »)");
                    SendMouse(new Vector2(1400f, 800f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                    yield return Shot(dir + "unity_yeux_03k_table_detournee_avis.png");
                    bool again = _c.AdvanceUntil(poss, v => v.over || (v.hasFlow && v.flow.phase == Move), 3000) && !View(poss).over;
                    dest.Done = wasDone;
                    Check(again, "lot YX : après l'avis du détour, la table revient au vote de direction (phase " + View(poss).flow.phase + ")");
                    _c.SelectSeat(other); yield return BeauCalm(1.0f);
                    Check(Screen.DebugGridDetourLine == "fait" && Screen.DebugTopDetour == "fait", "lot YX : pour la table, le détour est barré en bas et en haut (« " + Screen.DebugGridDetourLine + " », « " + Screen.DebugTopDetour + " »)");
                    SendMouse(new Vector2(1400f, 800f), false, false); yield return new WaitForSecondsRealtime(0.3f);
                    yield return Shot(dir + "unity_yeux_03l_detour_fait_vu_par_un_autre.png");
                    _c.SelectSeat(poss); yield return BeauCalm(1.0f);
                    Check(Screen.DebugGridDetourButton == "fait", "lot YX : le bouton du détour dit « fait » (« " + Screen.DebugGridDetourButton + " »)");
                }
                else Check(false, "lot YX : le bouton « Détourner la table » se trouve à l'écran (" + dAt + ")");
            }

            // 3) La Cène, dans son lieu ; le possédé empoisonne son pain
            _c.Authority.Game.ForceEvent("cene");
            _c.SelectSeat(other); _c.SelectSeat(poss);
            Settle(); yield return new WaitForSecondsRealtime(1.2f); Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(0.3f);
            var ce = View(poss).flow.evt;
            if (ce == null || ce.id != "cene" || View(poss).flow.phase != Ev) Check(false, "lot YX : La Cène s'ouvre (à l'écran : « " + (ce != null ? ce.id : "?") + " », phase " + View(poss).flow.phase + ")");
            else
            {
                Check(Screen.DebugSceneOn && Screen.DebugSceneId == "cene", "lot YX : La Cène se joue dans son lieu (« " + Screen.DebugSceneId + " »)");
                Check(ce.options.All(o => o.index >= 0) && Screen.DebugBlankSlot.x < -900f, "lot YX : La Cène n'a ni « Rien à déclarer » ni carte « Personne » (" + ce.options.Count + " noms, carte blanche à " + Screen.DebugBlankSlot + ")");
                Check(ce.canSpoil && ce.spoilLabel == "Empoisonner mon pain" && _c.Authority.Players.Where(p => p != poss).All(p => !View(p).flow.evt.canSpoil),
                    "lot YX : seul le possédé a le bouton « " + ce.spoilLabel + " »");
                yield return new WaitForSecondsRealtime(2.4f); // les cartes des joueurs entrent en marchant
                yield return Shot(dir + "unity_yeux_04_la_cene_possede.png");
                Vector2 sp = Screen.DebugTargetStage("spoil");
                if (sp.x > -900f) { yield return Click(sp); yield return new WaitForSecondsRealtime(0.6f); }
                Check(View(poss).flow.evt.spoil, "lot YX : un clic sur « Empoisonner mon pain » l'empoisonne (bouton à " + sp + ")");
                yield return Shot(dir + "unity_yeux_05_pain_empoisonne.png");
                _c.SelectSeat(other); yield return new WaitForSecondsRealtime(2.6f);
                yield return Shot(dir + "unity_yeux_06_la_cene_vue_par_un_autre.png");
                _c.SelectSeat(poss);
                bool done = _c.AdvanceUntil(poss, v => v.over || !(v.hasFlow && v.flow.phase == Ev && v.flow.evt != null && v.flow.evt.id == "cene" && v.flow.evt.stage == 0), 600);
                Settle(); yield return new WaitForSecondsRealtime(1.0f);
                Check(done && !View(poss).over, "lot YX : tout le monde tend son pain, La Cène se termine (phase " + View(poss).flow.phase + ")");
                yield return Shot(dir + "unity_yeux_07_la_cene_apres.png");
            }

            // 4) en combat : la page noire, l'Œil qui frappe, l'Œil qui réveille
            bool fight = _c.AdvanceUntil(poss, v => v.over || (v.phase == "Combat" && !v.endedTurn && v.hand.Count > 0 && v.isTraitor && v.hasFlow && v.flow.combat != null
                && !v.flow.combat.final && !v.flow.combat.duel && !v.flow.combat.announcing), 8000) && !View(poss).over;
            if (!fight) { Check(false, "lot YX : le possédé arrive à un combat"); restore(); yield break; }
            _c.SelectSeat(poss); Settle(); yield return new WaitForSecondsRealtime(1.5f); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
            for (float w = 0f; (Screen.DebugAbductionOpen || _c.Ui.CinematicPlaying) && w < 8f; w += 0.2f) { _c.Ui.SkipCinematic(); yield return new WaitForSecondsRealtime(0.2f); }
            Deck.Rules.Arcana.ArcanaCombat k = _c.Authority.Game.Combat;
            Deck.Rules.Arcana.HeroUnit rogue = k != null ? k.Heroes.FirstOrDefault(h => h.Possessed) : null;
            if (rogue == null || !k.EyesMode) { Check(false, "lot YX : le possédé est dans un combat des yeux"); restore(); yield break; }
            // les deux yeux de combat pour l'essai (un robot a pu en ouvrir un avant), et un ange blessé pour l'Œil qui réveille
            foreach (var op in new[] { Deck.Rules.Arcana.ShadowOp.OeilFrappe, Deck.Rules.Arcana.ShadowOp.OeilReveil }) if (!k.EyesLeft.Contains(op)) k.EyesLeft.Add(op);
            rogue.Voices = k.EyesLeft.Count;
            Deck.Rules.Arcana.FoeUnit hurt = k.Foes.Where(x => x.Alive).OrderByDescending(x => x.MaxHp).First();
            if (hurt.Hp > hurt.MaxHp / 2) hurt.Hp = System.Math.Max(1, hurt.MaxHp / 2);
            _c.SelectSeat(other); _c.SelectSeat(poss); yield return new WaitForSecondsRealtime(0.8f);

            yield return Click(new Vector2(1806f, 104f)); yield return new WaitForSecondsRealtime(0.6f);
            st = Screen.DebugShadowEyeStates.Split(',');
            Check(Screen.DebugShadowOpen && st.Length == 3 && st[0] == "pret" && st[1] == "pret",
                "lot YX : en combat, la page noire dit les deux yeux de combat prêts (« " + Screen.DebugShadowEyeStates + " », murmure « " + Screen.DebugShadowWhisper + " », œil soufflé " + Screen.DebugShadowWhisperEye + ")");
            SendMouse(new Vector2(960f, 1060f), false, false); yield return new WaitForSecondsRealtime(0.3f);
            yield return Shot(dir + "unity_yeux_08_page_noire_combat.png");
            Vector2 eyeAt = Screen.DebugTargetStage("oeil_0");
            int target = k.Heroes.Where(h => h.Alive && h.Id != rogue.Id).Select(h => h.Id).DefaultIfEmpty(-1).First();
            if (eyeAt.x < -900f || target < 0) { Check(false, "lot YX : l'Œil qui frappe se clique dans la page noire (" + eyeAt + ", cible " + target + ")"); Screen.DebugClosePopup(); }
            else
            {
                yield return Click(eyeAt); yield return new WaitForSecondsRealtime(0.4f);
                Check(!Screen.DebugPopupOpen, "lot YX : un clic sur l'œil ferme la page noire pour viser");
                float t0 = Time.realtimeSinceStartup;
                yield return Click(Screen.DebugUnitCenter(target));
                while (k.EyesLeft.Contains(Deck.Rules.Arcana.ShadowOp.OeilFrappe) && Time.realtimeSinceStartup - t0 < 3f) yield return new WaitForSecondsRealtime(0.1f);
                Deck.Rules.Arcana.HeroUnit th = k.Heroes.First(h => h.Id == target);
                Check(!k.EyesLeft.Contains(Deck.Rules.Arcana.ShadowOp.OeilFrappe) && th.EvilEyeRound == k.Round, "lot YX : l'Œil qui frappe s'ouvre sur " + th.Name + " (tour visé " + th.EvilEyeRound + ", tour " + k.Round + ")");
                while (!(Screen.DebugEyeFx == "mauvais_oeil" && Screen.DebugEyeFxTarget == target) && Time.realtimeSinceStartup - t0 < 5f) yield return null;
                Check(Screen.DebugEyeFx == "mauvais_oeil" && Screen.DebugEyeFxTarget == target && Screen.DebugEyeStrip.StartsWith("L'ŒIL QUI FRAPPE"),
                    "lot YX : l'œil rouge s'ouvre sur la carte visée, avec son bandeau (« " + Screen.DebugEyeStrip + " »)");
                // le bandeau tient la bande du haut : ni tampon ni bilan par-dessus (parties entières du 26 décembre sur le PC)
                int ribbons = Juice.DebugRibbons; Juice.Stamp("ENCHAÎNEMENT ×5", UiKit.Ochre, 110f); Juice.Ribbon("La table inflige 47.");
                yield return new WaitForSecondsRealtime(0.45f);
                Check(Screen.DebugEyeStripUp && !Juice.DebugStampShown && !Juice.DebugRibbonShown && Juice.DebugRibbons == ribbons, "lot YX : rien ne s'écrit par-dessus le bandeau de l'œil (bandeau " + Screen.DebugEyeStripUp + ", tampon " + Juice.DebugStampShown + ", bilan " + Juice.DebugRibbonShown + ")");
                yield return Shot(dir + "unity_yeux_09_oeil_qui_frappe.png", false);
                yield return new WaitForSecondsRealtime(2.2f);
                string states = StatesOf("héros", target);
                Check(states.IndexOf("VISÉ", System.StringComparison.OrdinalIgnoreCase) >= 0, "lot YX : sous la carte visée, la pastille VISÉ (« " + states + " »)");
                Check(Screen.DebugTopEyes.StartsWith("ferme"), "lot YX : dans la barre du haut, l'Œil qui frappe est maintenant fermé (« " + Screen.DebugTopEyes + " »)");
                yield return Shot(dir + "unity_yeux_10_pastille_visee.png");
                _c.SelectSeat(other); yield return new WaitForSecondsRealtime(1.2f);
                Check(Screen.DebugTopEyes.StartsWith("ferme") && !View(other).flow.secret.active, "lot YX : un autre joueur voit aussi l'œil fermé, sans page noire (« " + Screen.DebugTopEyes + " »)");
                yield return Shot(dir + "unity_yeux_11_vu_par_un_autre.png");
                _c.SelectSeat(poss); yield return new WaitForSecondsRealtime(0.6f);
            }

            Vector2 powers = Screen.DebugTargetStage("pouvoirs");
            if (powers.x > -900f) { yield return Click(powers); yield return new WaitForSecondsRealtime(0.5f); }
            Vector2 wake = Screen.DebugTargetStage("pouvoir_" + (int)Deck.Rules.Arcana.ShadowOp.OeilReveil);
            if (wake.x < -900f) { Check(false, "lot YX : « Les yeux de Melchisedec » propose l'Œil qui réveille (bouton POUVOIRS à " + powers + ")"); Screen.DebugClosePopup(); }
            else
            {
                yield return Shot(dir + "unity_yeux_12_feuille_des_yeux.png");
                int hp0 = hurt.Hp; float t1 = Time.realtimeSinceStartup;
                yield return Click(wake); yield return new WaitForSecondsRealtime(0.35f);
                yield return Click(Screen.DebugUnitCenter(hurt.Id));
                while (k.EyesLeft.Contains(Deck.Rules.Arcana.ShadowOp.OeilReveil) && Time.realtimeSinceStartup - t1 < 3f) yield return new WaitForSecondsRealtime(0.1f);
                Check(!k.EyesLeft.Contains(Deck.Rules.Arcana.ShadowOp.OeilReveil) && hurt.Hp > hp0, "lot YX : l'Œil qui réveille rend des PV à " + hurt.Name + " (" + hp0 + " → " + hurt.Hp + ")");
                while (!(Screen.DebugEyeFx == "oeil_reveil" && Screen.DebugEyeFxTarget == hurt.Id) && Time.realtimeSinceStartup - t1 < 5f) yield return null;
                Check(Screen.DebugEyeFx == "oeil_reveil" && Screen.DebugEyeFxTarget == hurt.Id && Screen.DebugEyeStrip.StartsWith("L'ŒIL QUI RÉVEILLE"),
                    "lot YX : l'œil d'or s'ouvre sur l'ange, avec son bandeau (« " + Screen.DebugEyeStrip + " »)");
                yield return new WaitForSecondsRealtime(0.45f);
                yield return Shot(dir + "unity_yeux_13_oeil_qui_reveille.png", false);
                yield return new WaitForSecondsRealtime(2.4f);
                Check(Screen.DebugTopEyes.StartsWith("ferme,ferme"), "lot YX : les deux yeux de combat sont fermés dans la barre du haut (« " + Screen.DebugTopEyes + " »)");
                yield return Shot(dir + "unity_yeux_14_apres_les_deux_yeux.png");
            }
            restore();
        }

        // ------------------------------------------------------------------ lot CH : les coups du Chien et du Poisson (retour de Loïc du 13 décembre)
        /// <summary>
        /// Lot CH : « pourquoi les attaques du chien sur les anges, c'est les crocs et la bouche bleue qui descend d'en haut du serpent ? ».
        /// Le Chien puis le Poisson jouent de vraies cartes d'attaque : chaque coup neuf est capturé à son impact, et aucun ne doit être celui
        /// d'une autre classe. Puis les cinq planches neuves (patte, morsure, nageoire, bulle, vague) jouées une à une : avant, impact, après.
        /// </summary>
        /// <summary>
        /// Lot CU (fil « Refondre le gameplay des cartes », 13 décembre) : à la Forge maximale, « La Cuirasse » arrive dans la main du Crapaud.
        /// Le moment rejoué sur la carte du Crapaud : la carte grandit au-dessus de lui avec « FORGE MAXIMALE », puis file dans la main.
        /// </summary>
        private IEnumerator LotCuirasse(int me)
        {
            bool full = _c.fullGame, req0 = GameLaunch.Requested; string cls0 = GameLaunch.ClassId;
            _c.fullGame = false;
            const string dir = "../cuirasse/";
            GameLaunch.Requested = true; GameLaunch.ClassId = "crapaud";
            _c.NewGame(9);
            foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
            int seat = _c.Authority.Players.FirstOrDefault(p => (View(p).flow?.classId ?? "") == "crapaud");
            bool at = _c.AdvanceUntil(seat, v => v.over || (v.phase == "Combat" && !v.endedTurn && v.hasFlow && v.flow.combat != null && v.flow.combat.hand.Count > 0), 8000) && !View(seat).over;
            Check(at, "lot CUIR : le Crapaud arrive en combat");
            if (at)
            {
                _c.SelectSeat(seat); Settle(); yield return new WaitForSecondsRealtime(1.2f); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                for (float w = 0f; (_c.Ui.CinematicPlaying || Screen.DebugAbductionOpen) && w < 15f; w += 0.2f) { _c.Ui.SkipCinematic(); yield return new WaitForSecondsRealtime(0.2f); }
                int myUnit = View(seat).flow?.combat?.myHero ?? -1;
                Check(Resources.Load<Texture2D>("CardArt/cuirasse") != null, "lot CUIR : « La Cuirasse » a son illustration (CardArt/cuirasse)");
                float t0 = Time.realtimeSinceStartup;
                Screen.DebugCuirasse(myUnit);
                while (Screen.DebugCuirasseHero != myUnit && Time.realtimeSinceStartup - t0 < 2f) yield return null;
                Check(Screen.DebugCuirasseHero == myUnit, "lot CUIR : la carte de la Cuirasse sort de la carte du Crapaud (" + Screen.DebugCuirasseHero + ", attendu " + myUnit + ")");
                while (Time.realtimeSinceStartup - Screen.DebugCuirasseAt < 0.8f) yield return null;
                yield return Shot(dir + "unity_cuirasse_1_forge_maximale.png", false);
                while (Time.realtimeSinceStartup - Screen.DebugCuirasseAt < 1.82f) yield return null;
                yield return Shot(dir + "unity_cuirasse_2_vers_la_main.png", false);
                yield return new WaitForSecondsRealtime(1.0f);
                yield return Shot(dir + "unity_cuirasse_3_apres.png");
            }
            GameLaunch.Requested = req0; GameLaunch.ClassId = cls0; _c.fullGame = full;
        }

        private static readonly string[] ChefUi = { "case_conclave", "suite_porte", "suite_lueur", "suite_tapis", "suite_a_vendre", "suite_vendu", "suite_lustre" };
        private static readonly string[] ChefSons = { "suite_fanfare", "suite_porte", "suite_couronne" };

        /// <summary>
        /// Lot CF : le Chef de l'étage (essai du 13 décembre au soir). Les deux Conclaves vus de toute la table, l'élection du Conclave (le Chef en place
        /// rééligible, les votes lus en clair : il tombe), la Suite présidentielle de Napoléon au bout du couloir de l'hôtel (deux clics pour se
        /// couronner, le Chef déchu touche son parachute doré), et l'avis « Coup d'État » en revenant sur la carte.
        /// </summary>
        private IEnumerator LotChef(int me)
        {
            const string dir = "../chef/";
            const int Move = (int)Deck.Rules.Flow.FlowPhase.GrandMap, Elec = (int)Deck.Rules.Flow.FlowPhase.Election, Info = (int)Deck.Rules.Flow.FlowPhase.MapInfo;
            bool grand0 = Deck.Authority.ArcanaAuthority.GrandMapMode, bots0 = _c.botsForOtherSeats, timer0 = Deck.Authority.ArcanaAuthority.BallTimer;
            System.Action restore = () => { Deck.Authority.ArcanaAuthority.GrandMapMode = grand0; _c.botsForOtherSeats = bots0; Deck.Authority.ArcanaAuthority.BallTimer = timer0; _c.SelectSeat(me); };
            Deck.Authority.ArcanaAuthority.GrandMapMode = true; Deck.Authority.ArcanaAuthority.BallTimer = false;
            var missingArt = ChefUi.Where(n => Resources.Load<Sprite>("Ui/" + n) == null).ToList();
            if (Resources.Load<Texture2D>("Decors/suite_chambre") == null) missingArt.Add("Decors/suite_chambre");
            if (Resources.Load<Texture2D>("CardFlips/flip_napoleon") == null) missingArt.Add("CardFlips/flip_napoleon");
            Check(missingArt.Count == 0, "lot CF : les 9 dessins du Conclave et de la Suite (carte de Napoléon comprise) se chargent" + (missingArt.Count > 0 ? " (manquent : " + string.Join(", ", missingArt) + ")" : ""));
            var missingSfx = ChefSons.Where(k => Resources.Load<AudioClip>("Audio/Sons/" + k) == null).ToList();
            Check(missingSfx.Count == 0, "lot CF : les 3 bruits de la Suite se chargent" + (missingSfx.Count > 0 ? " (manquent : " + string.Join(", ", missingSfx) + ")" : ""));
            _c.NewGame(31);
            _c.botsForOtherSeats = false;
            foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
            var game = _c.Authority.Game; var run = game.Run;
            bool atMove = _c.AdvanceUntil(me, v => v.hasFlow && v.flow.phase == Move, 1500) && !View(me).over;
            var g0 = View(me).flow.grid;
            Check(atMove && g0 != null && g0.on && g0.chiefPerFloor && g0.chief >= 0, "lot CF : la grande carte, un Chef pour l'étage (Chef " + (g0 != null ? g0.chief : -9) + ")");
            if (!atMove || g0 == null || !g0.on || g0.chief < 0) { restore(); yield break; }
            int chief = g0.chief, poss = run.Possessed;
            int loyal = _c.Authority.Players.FirstOrDefault(p => p != chief && p != poss);
            var gl = View(loyal).flow.grid;
            int conc = gl.cases.Count(c => c.kind == 18);
            // Loïc, 19 décembre : « finalement je veux que les conclaves soient visibles par tous »
            int concPoss = poss >= 0 ? View(poss).flow.grid.cases.Count(c => c.kind == 18) : -1;
            // Loïc, 19 décembre 16 h 32 : « laisse une case conclave par étage, sauf quand quelqu'un achète le fait d'être chef auprès de Napoléon »
            Check(conc == 1 && concPoss == 1, "lot CF : un Conclave sur la carte du premier étage, vu d'un joueur qui n'est ni le Chef ni le possédé (" + conc + "), et du possédé (" + concPoss + ")");
            // Loïc, 18 décembre : « pour se déplacer ça doit rester au vote », « enlève le truc pour contester »
            Check(!g0.chiefDecides && !g0.contestOn && !gl.canContest, "lot CF : la direction se vote (le Chef ne tranche pas) et personne ne peut contester");
            _c.SelectSeat(loyal); Settle(); yield return new WaitForSecondsRealtime(1.0f); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
            SendMouse(new Vector2(1880f, 560f), false, false); yield return new WaitForSecondsRealtime(0.25f); // aucune bulle de survol sur la capture
            yield return Shot(dir + "unity_conclaves_sur_la_carte.png");
            // la table est posée à côté d'un Conclave, puis tout le monde vote d'y entrer
            var cc = game.Grid.Cases.FirstOrDefault(c => c.Kind == Deck.Rules.Flow.CaseKind.Conclave && !c.Done);
            Deck.Rules.Flow.MapCase nb = null; int into = -1;
            if (cc != null)
                for (int d = 0; d < 4 && nb == null; d++)
                {
                    var n0 = game.Grid.At(cc.X - Deck.Rules.Flow.GrandMap.Dx[d], cc.Y - Deck.Rules.Flow.GrandMap.Dy[d]);
                    if (n0 != null && n0 != game.Grid.Door && n0.Kind != Deck.Rules.Flow.CaseKind.Conclave) { nb = n0; into = d; }
                }
            Check(nb != null, "lot CF : une case voisine d'un Conclave");
            if (nb == null) { restore(); yield break; }
            nb.Done = true; nb.Seen = true; game.Grid.Pos = nb;
            foreach (int far in new[] { 5, 4, 3 }) game.Grid.Announce(chief, far); // plusieurs annonces : la liste raccourcie sous l'élection se voit sur l'image
            foreach (int p in _c.Authority.Players) _c.Authority.Submit(PlayerIntent.Flow(p, Deck.Rules.Flow.IntentKind.MapMove, into));
            yield return new WaitForSecondsRealtime(0.6f);
            var ge = View(loyal).flow;
            Check(ge.phase == Elec && ge.grid.conclave && ge.grid.outgoing == -1, "lot CF : en entrant dans le Conclave, la table revote pour le Chef, le Chef en place rééligible (phase " + (Deck.Rules.Flow.FlowPhase)ge.phase + ", Conclave " + ge.grid.conclave + ")");
            if (ge.phase != Elec) { restore(); yield break; }
            _c.SelectSeat(loyal); Settle(); yield return new WaitForSecondsRealtime(1.0f); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
            Check(Screen.DebugGridTitle == "LE CONCLAVE" && Screen.DebugTargetStage("grid:elect" + chief).x > -900f && Screen.DebugElectCards.Count == ge.seats.Count,
                "lot CF : l'écran « Le Conclave », la carte du Chef en place se clique (« " + Screen.DebugGridTitle + " », « " + Screen.DebugElectHint + " »)");
            SendMouse(new Vector2(1880f, 560f), false, false); yield return new WaitForSecondsRealtime(0.25f); // aucune bulle de survol sur la capture
            yield return Shot(dir + "unity_conclave_election.png");
            // il tombe : tout le monde vote pour T, T vote pour le Chef, le Chef vote blanc
            int T = _c.Authority.Players.First(p => p != chief && p != loyal);
            yield return Click(Screen.DebugTargetStage("grid:elect" + T));
            yield return new WaitForSecondsRealtime(0.4f);
            SendMouse(new Vector2(1880f, 560f), false, false); yield return new WaitForSecondsRealtime(0.25f); // aucune bulle de survol sur la capture
            yield return Shot(dir + "unity_conclave_mon_vote.png");
            foreach (int p in _c.Authority.Players.Where(p => p != loyal))
                _c.Authority.Submit(PlayerIntent.Flow(p, Deck.Rules.Flow.IntentKind.Elect, p == chief ? -1 : p == T ? chief : T));
            _c.SelectSeat(loyal); yield return new WaitForSecondsRealtime(1.0f);   // l'écran suit (l'avis « Le Conclave » passe par-dessus la carte)
            var fn = View(loyal).flow;
            string tName = fn.seats.First(s => s.player == T).name;
            Check(game.Grid.Chief == T && fn.notice != null && fn.notice.title == "Le Conclave" && fn.notice.lines.Any(l => l.Contains("Fumée blanche")) && fn.notice.lines.Any(l => l.StartsWith("Les votes")),
                "lot CF : fumée blanche, le Chef tombe et " + tName + " le remplace ; l'avis dit qui a voté pour qui (Chef " + game.Grid.Chief + ")");
            SendMouse(new Vector2(1880f, 560f), false, false); yield return new WaitForSecondsRealtime(0.25f); // aucune bulle de survol sur la capture
            yield return Shot(dir + "unity_conclave_fumee_blanche.png");
            // la case du Conclave redevient neuve : l'achat chez Napoléon doit la faire disparaître de la carte (plus de Conclave de la partie)
            cc.Done = false;
            // la Suite présidentielle : l'hôtel, de quoi payer pour un joueur qui n'est pas le Chef
            game.ForceHotel();
            int buyer = me != T ? me : loyal;
            foreach (var l in run.Party) l.Gold = 120;
            run.Party[buyer].Gold = game.Suite.Price + 30;
            _c.SelectSeat(buyer); Settle(); yield return new WaitForSecondsRealtime(3.0f); Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(0.4f);
            var s0 = View(buyer).flow.hotel.suite;
            Check(s0.open && s0.canBuy && s0.price == game.Suite.Price && s0.chief == T, "lot CF : au Carole Hotel, Napoléon reçoit : la place de Chef à " + s0.price + " pièces, je peux l'acheter (ouvert " + s0.open + ", peut " + s0.canBuy + ")");
            Check(Screen.DebugSuiteHall, "lot CF : la double porte dorée est au bout du couloir");
            Vector2 suiteDoor = new Vector2(512f, 520f);   // le bas de la porte et le tapis : sous les « +21 PV » de l'arrivée et la bulle du Diable
            string atDoor = HitsAt(suiteDoor);
            Check(FirstHit(atDoor).EndsWith("Zone de la Suite"), "lot CF : un clic au bout du couloir va à la Suite (" + atDoor + ")");
            SendMouse(new Vector2(1880f, 560f), false, false); yield return new WaitForSecondsRealtime(0.25f); // aucune bulle de survol sur la capture
            yield return Shot(dir + "unity_suite_hall.png");
            yield return Click(suiteDoor);
            yield return new WaitForSecondsRealtime(0.6f);
            Check(Screen.DebugHotelView == 5 && Screen.DebugSuiteScreen && Screen.DebugSuiteBuyButton && Screen.DebugSuiteLabel.StartsWith("CHEF À VIE"),
                "lot CF : la Suite de Napoléon, le bouton « " + Screen.DebugSuiteLabel + " » (vue " + Screen.DebugHotelView + ")");
            Check(Screen.DebugSuiteCard, "lot CF : la carte de tarot « IV · NAPOLÉON » est debout dans la Suite");
            SendMouse(new Vector2(1880f, 560f), false, false); yield return new WaitForSecondsRealtime(0.25f); // aucune bulle de survol sur la capture
            yield return Shot(dir + "unity_suite_chambre.png");
            int gold0 = run.Party[buyer].Gold, goldT = run.Party[T].Gold;
            Vector2 buyAt = Screen.DebugTargetStage("suite:acheter");
            yield return Click(buyAt);
            yield return new WaitForSecondsRealtime(0.4f);
            Check(game.Grid.Chief == T && run.Party[buyer].Gold == gold0 && Screen.DebugSuiteLabel.StartsWith("VRAIMENT"), "lot CF : un premier clic demande « vraiment ? » et n'achète rien (« " + Screen.DebugSuiteLabel + " »)");
            yield return Click(buyAt);
            yield return new WaitForSecondsRealtime(0.9f);
            Check(Screen.DebugSuiteCardAction, "lot CF : au second clic, la carte de Napoléon joue son action (la couronne rayonne)");
            SendMouse(new Vector2(1880f, 560f), false, false); yield return new WaitForSecondsRealtime(0.25f); // aucune bulle de survol sur la capture
            yield return Shot(dir + "unity_suite_carte_action.png");
            { float ta = Time.realtimeSinceStartup; while (Screen.DebugSuiteCardAction && Time.realtimeSinceStartup - ta < 5f) yield return null; }
            Check(!Screen.DebugSuiteCardAction, "lot CF : puis la carte reprend son repos en boucle");
            Check(game.Grid.Chief == buyer && run.Party[buyer].Gold == gold0 - game.Suite.Price && run.Party[T].Gold == goldT + game.Suite.Share && Screen.DebugSuiteLabel == "TU ES CHEF À VIE" && game.ChiefForLife == buyer,
                "lot CF : le second clic : Chef à vie, " + game.Suite.Price + " pièces payées, " + game.Suite.Share + " au Chef déchu (« " + Screen.DebugSuiteLabel + " »)");
            SendMouse(new Vector2(1880f, 560f), false, false); yield return new WaitForSecondsRealtime(0.25f); // aucune bulle de survol sur la capture
            yield return Shot(dir + "unity_suite_couronne.png");
            _c.SelectSeat(T); Screen.DebugHotel(5); Settle(); yield return new WaitForSecondsRealtime(0.8f); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
            Check(View(T).flow.hotel.suite.deposedMe && Screen.DebugSuiteLabel == "TA PLACE EST VENDUE", "lot CF : chez le Chef déchu, « " + Screen.DebugSuiteLabel + " »");
            SendMouse(new Vector2(1880f, 560f), false, false); yield return new WaitForSecondsRealtime(0.25f); // aucune bulle de survol sur la capture
            yield return Shot(dir + "unity_suite_dechu.png");
            // en revenant sur la carte : l'avis « Coup d'État », le même pour tous, avec le nom de l'acheteur
            int witness = _c.Authority.Players.First(p => p != buyer && p != T);
            // par SubmitAs, pas _c.Authority.Submit : sans lui, les lignes du retour sur la carte (dont la ligne « lieu » qui lance le film)
            // n'arrivaient jamais dans le journal des sièges (7e passage : film jamais lancé) ; les robots sont coupés dans ce lot
            foreach (int p in _c.Authority.Players) _c.SubmitAs(PlayerIntent.Flow(p, Deck.Rules.Flow.IntentKind.HotelReady));
            // ces lignes ne sont « fraîches » que pour le siège affiché : on le garde le temps qu'elles arrivent
            yield return new WaitForSecondsRealtime(0.5f);
            _c.SelectSeat(witness); yield return new WaitForSecondsRealtime(1.0f); Screen.DebugCloseMemory(); yield return null;
            // avec les films (-deck-films) : le film « Coup d'État » de l'acheteur passe d'abord, pour toute la table
            if (FilmPlayer.Enabled)
            {
                string wantFilm = "coup_d_etat_" + Deck.Authority.ArcanaAuthority.ToArcana(View(witness).flow.seats.First(s => s.player == buyer).classId);
                Check(_c.Ui.DebugCoupFilm == wantFilm, "lot CF : en revenant sur la carte, le film « " + wantFilm + " » passe pour toute la table (lancé : « " + _c.Ui.DebugCoupFilm + " »)");
                yield return SkipFilms(); Settle(); Screen.DebugCloseMemory(); yield return new WaitForSecondsRealtime(0.4f);
            }
            var fc = View(witness).flow;
            string bName = fc.seats.First(s => s.player == buyer).name;
            Check(fc.phase == Info && fc.grid.title == "Coup d'État" && fc.grid.lines.Count == 3 && fc.grid.lines[0].Contains(bName),
                "lot CF : en revenant sur la carte, l'avis « Coup d'État » nomme l'acheteur (" + bName + ") ; « " + (fc.grid.lines.Count > 0 ? fc.grid.lines[0] : "") + " »");
            SendMouse(new Vector2(1880f, 560f), false, false); yield return new WaitForSecondsRealtime(0.25f); // aucune bulle de survol sur la capture
            yield return Shot(dir + "unity_coup_d_etat.png");
            // le bicorne de Napoléon sur la tête de l'acheteur, vu de toute la table ; plus de Conclave sur la carte
            int badges0 = Screen.DebugBicorneBadges;
            Screen.DebugDismissNotice(); Settle(); yield return new WaitForSecondsRealtime(0.8f);
            string bCls = Deck.Authority.ArcanaAuthority.ToArcana(fc.seats.First(s => s.player == buyer).classId);
            var fw = View(witness).flow;
            Check(fw.bicorne == buyer && fw.seats.First(s => s.player == buyer).bicorne && Resources.Load<Texture2D>("CardFlips/flip_" + bCls + "_bicorne") != null,
                "lot CF : " + bName + " porte le bicorne, vu de toute la table, et sa carte a sa planche « flip_" + bCls + "_bicorne » (bicorne " + fw.bicorne + ")");
            Check(Screen.DebugBicorneBadges > 0, "lot CF : la pièce bicorne est posée sur l'écusson de l'acheteur (" + Screen.DebugBicorneBadges + " posées, " + badges0 + " avant)");
            int concLeft = fw.grid.cases.Count(c => c.kind == 18 && !c.done);
            Check(concLeft == 0 && cc.Kind != Deck.Rules.Flow.CaseKind.Conclave, "lot CF : après l'achat, plus aucun Conclave sur la carte (" + concLeft + " restant, la case est devenue « " + cc.Kind + " »)");
            SendMouse(new Vector2(1880f, 560f), false, false); yield return new WaitForSecondsRealtime(0.25f);
            yield return Shot(dir + "unity_chef_a_vie_carte.png");
            restore();
        }

        // ------------------------------------------------------------------ lot TC : le Chef tranche, « Je conteste ! », l'enveloppe, les six coups
        // Idées validées par Loïc le 13 décembre au soir (« aller met ça ») ; règles du fil du possédé (ArcanaGame.Tranche.cs, Envelope.cs) ;
        // écrans CombatScreen.Contest.cs, CombatScreen.Envelope.cs, et le bas de la carte (CombatScreen.Grid.cs, GridBottom).
        private static readonly string[] TrancheUi = { "enveloppe_casier", "enveloppe_porte", "enveloppe", "enveloppe_pieces_25", "enveloppe_pieces_50", "enveloppe_pieces_100" };

        private void TrancheSet(object game, string field, object value)
        {
            var fi = typeof(Deck.Rules.Flow.ArcanaGame).GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (fi != null) fi.SetValue(game, value); else Debug.Log("[CLIC] lot TC : champ introuvable « " + field + " »");
        }
        private int TrancheGet(object game, string field)
        {
            var fi = typeof(Deck.Rules.Flow.ArcanaGame).GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            return fi != null ? (int)fi.GetValue(game) : -99;
        }

        /// <summary>
        /// Lot AN (24 décembre, Loïc : « l'épouvantail met des coups de main ») : chaque ange a son coup à lui. Les planches se chargent, aucun coup
        /// ne sert à deux anges, puis les coups propres se jouent un à un sur un héros : captures ArtDirection/coups-anges/unity_ange_*.
        /// </summary>
        private IEnumerator LotCoupsDesAnges(int me)
        {
            const string dir = "../coups-anges/";
            _c.NewGame(31);
            foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
            _c.SelectSeat(me);
            bool fight = _c.AdvanceUntil(me, v => v.phase == "Combat", 1500) && !View(me).over;
            Check(fight, "lot AN : un combat commence");
            if (!fight) yield break;
            yield return BeauCalm(2.5f);
            var foes = _c.Authority.Game.Cat.Foes.Keys.Where(Deck.Rules.Flow.FlowContent.HasOwnStrike).ToList();
            var names = foes.Select(Deck.Rules.Flow.FlowContent.StrikeOf).Distinct().ToList();
            Check(foes.Count >= 34 && names.Count >= foes.Count - 1, "lot AN : " + foes.Count + " anges, " + names.Count + " coups différents (les deux Greffiers partagent le leur)");
            foreach (string n in names)
            {
                float t = Screen.DebugPlayStrike(n, 14);
                Check(t > 0f, "lot AN : le coup « " + n + " » se joue sur un héros");
                if (t <= 0f) continue;
                float r0 = Time.realtimeSinceStartup;
                while (Screen.DebugNow < t - 0.12f && Time.realtimeSinceStartup - r0 < 3f) yield return null;
                yield return Shot(dir + "unity_ange_" + n + "_1_elan.png", false);
                while (Screen.DebugNow < t + 0.02f && Time.realtimeSinceStartup - r0 < 3f) yield return null;
                yield return Shot(dir + "unity_ange_" + n + "_2_impact.png", false);
                while (Screen.DebugNow < t + 0.35f && Time.realtimeSinceStartup - r0 < 3f) yield return null;
                yield return Shot(dir + "unity_ange_" + n + "_3_apres.png", false);
                yield return new WaitForSecondsRealtime(1.0f);
            }
        }

        private IEnumerator LotTranche(int me)
        {
            const string dir = "../chef/";
            const int Move = (int)Deck.Rules.Flow.FlowPhase.GrandMap, Elec = (int)Deck.Rules.Flow.FlowPhase.Election, Info = (int)Deck.Rules.Flow.FlowPhase.MapInfo;
            bool grand0 = Deck.Authority.ArcanaAuthority.GrandMapMode, bots0 = _c.botsForOtherSeats, timer0 = Deck.Authority.ArcanaAuthority.BallTimer, eyes0 = Deck.Authority.ArcanaAuthority.EyesMode;
            System.Action restore = () =>
            {
                Deck.Authority.ArcanaAuthority.GrandMapMode = grand0; _c.botsForOtherSeats = bots0; Deck.Authority.ArcanaAuthority.BallTimer = timer0;
                Deck.Authority.ArcanaAuthority.EyesMode = eyes0; Deck.Authority.ArcanaAuthority.OldChiefRules = false; _c.SelectSeat(me);
            };
            Deck.Authority.ArcanaAuthority.GrandMapMode = true; Deck.Authority.ArcanaAuthority.BallTimer = false;
            // Loïc, 18 décembre : « Le Chef tranche » et « Je conteste ! » sont retirés du jeu ; ce lot garde leurs écrans à l'essai, avec l'enveloppe et les six coups
            Deck.Authority.ArcanaAuthority.OldChiefRules = true;
            Deck.Authority.ArcanaAuthority.EyesMode = true;   // les six coups du possédé : les trois yeux, trois sabotages, le détour et la Porte
            var missingArt = TrancheUi.Where(n => Resources.Load<Sprite>("Ui/" + n) == null).ToList();
            if (Resources.Load<Texture2D>("Decors/enveloppe_couloir") == null) missingArt.Add("Decors/enveloppe_couloir");
            Check(missingArt.Count == 0, "lot TC : les 7 dessins de l'enveloppe se chargent" + (missingArt.Count > 0 ? " (manquent : " + string.Join(", ", missingArt) + ")" : ""));
            _c.NewGame(31);
            _c.botsForOtherSeats = false;
            foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
            var game = _c.Authority.Game; var run = game.Run;
            bool atMove = _c.AdvanceUntil(me, v => v.hasFlow && v.flow.phase == Move, 1500) && !View(me).over;
            var g0 = View(me).flow.grid;
            Check(atMove && g0 != null && g0.chiefDecides && g0.contestOn && g0.chief >= 0, "lot TC : la grande carte, le Chef tranche et « Je conteste ! » sont là (Chef " + (g0 != null ? g0.chief : -9) + ")");
            if (!atMove || g0 == null || g0.chief < 0) { restore(); yield break; }
            int chief = g0.chief, poss = run.Possessed;
            int loyal = _c.Authority.Players.FirstOrDefault(p => p != chief && p != poss);

            // 1. le Chef tranche : chez un loyal, aucune direction à cliquer, « Le Chef choisit », JE CONTESTE ! prêt
            _c.SelectSeat(loyal); Settle(); yield return new WaitForSecondsRealtime(1.0f); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
            var gl = View(loyal).flow.grid;
            Check(Screen.DebugGridDirs == 0 && Screen.DebugRouteLine.Contains("Le Chef choisit") && gl.canContest && Screen.DebugContestButton == "pret",
                "lot TC : chez un loyal, pas de direction à cliquer, « " + Screen.DebugRouteLine + " », JE CONTESTE ! prêt (« " + Screen.DebugContestButton + " »)");
            SendMouse(new Vector2(1880f, 560f), false, false); yield return new WaitForSecondsRealtime(0.25f);
            yield return Shot(dir + "unity_tranche_table.png");
            int steps0 = game.Grid.Steps;
            if (gl.dirs.Count > 0) _c.SubmitAs(PlayerIntent.Flow(loyal, Deck.Rules.Flow.IntentKind.MapMove, gl.dirs[0]));
            yield return new WaitForSecondsRealtime(0.4f);
            Check(game.Grid.Steps == steps0 && View(loyal).flow.phase == Move, "lot TC : la direction donnée par un autre que le Chef est refusée (pas " + steps0 + " → " + game.Grid.Steps + ")");
            _c.SelectSeat(chief); Settle(); yield return new WaitForSecondsRealtime(0.8f); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
            Check(Screen.DebugGridDirs >= 1 && Screen.DebugRouteLine.StartsWith("Clique une branche") && Screen.DebugContestButton == "",
                "lot TC : chez le Chef, les directions se cliquent, « " + Screen.DebugRouteLine + " », pas de bouton JE CONTESTE !");
            SendMouse(new Vector2(1880f, 560f), false, false); yield return new WaitForSecondsRealtime(0.25f);
            yield return Shot(dir + "unity_tranche_chef.png");

            // 2. JE CONTESTE ! : le Chef avait dit vrai (forcé), le contestataire perd des PV, le bouton se barre
            int read = TrancheGet(game, "_gAnnRead");
            Check(read >= 0, "lot TC : le Chef a lu la boule et donné un chiffre (boule " + read + ")");
            TrancheSet(game, "_gAnnSaid", read);
            _c.SelectSeat(loyal); Settle(); yield return new WaitForSecondsRealtime(0.6f); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
            int hp0 = run.Party[loyal].Hp;
            Vector2 btn = Screen.DebugTargetStage("grid:conteste");
            Check(btn.x > -900f && FirstHit(HitsAt(btn)).Length > 0, "lot TC : le bouton JE CONTESTE ! se clique (" + HitsAt(btn) + ")");
            yield return Click(btn);
            yield return new WaitForSecondsRealtime(0.3f);
            Check(Screen.DebugContestLabel.StartsWith("SÛR") && View(loyal).flow.grid.contest == null, "lot TC : un premier clic demande « sûr ? » et ne conteste pas encore (« " + Screen.DebugContestLabel + " »)");
            yield return Click(Screen.DebugTargetStage("grid:conteste"));
            yield return new WaitForSecondsRealtime(0.5f);
            var c1 = View(loyal).flow.grid.contest;
            Check(c1 != null && !c1.lied && c1.by == loyal && c1.ball == read && run.Party[loyal].Hp == System.Math.Max(1, hp0 - Deck.Rules.Flow.ArcanaGame.ContestHurt),
                "lot TC : le second clic conteste ; le Chef avait dit vrai, le contestataire perd " + Deck.Rules.Flow.ArcanaGame.ContestHurt + " PV (" + hp0 + " → " + run.Party[loyal].Hp + ")");
            yield return new WaitForSecondsRealtime(0.5f);   // pas de Settle() ici : il referme l'avis (DebugDismissNotice)
            Check(Screen.DebugContestCard && Screen.DebugContestBall == read, "lot TC : la scène « Je conteste ! » montre la boule à toute la table (" + Screen.DebugContestBall + " pas)");
            { float ts = Time.realtimeSinceStartup; while (!Screen.DebugContestStamped && Time.realtimeSinceStartup - ts < 4f) yield return null; }
            yield return new WaitForSecondsRealtime(0.5f);
            Check(Screen.DebugContestStamped && Screen.DebugContestStamp == "VRAI", "lot TC : le tampon « " + Screen.DebugContestStamp + " » tombe sur la carte du Chef");
            SendMouse(new Vector2(1880f, 560f), false, false); yield return new WaitForSecondsRealtime(0.25f);
            yield return Shot(dir + "unity_conteste_vrai.png");
            Screen.DebugDismissNotice(); Settle(); yield return new WaitForSecondsRealtime(0.6f); Screen.DebugDismissNotice(); yield return null;
            Check(View(loyal).flow.phase == Move && Screen.DebugContestButton == "fait", "lot TC : une fois par étage : le bouton est grisé et barré (« " + Screen.DebugContestButton + " »)");
            SendMouse(new Vector2(1880f, 560f), false, false); yield return new WaitForSecondsRealtime(0.25f);
            yield return Shot(dir + "unity_conteste_fait.png");

            // 3. JE CONTESTE ! quand le Chef a menti (forcé : un autre chiffre, contestation rouverte) : MENTEUR, il tombe, on revote
            TrancheSet(game, "_gContestFloor", -1);
            TrancheSet(game, "_gAnnSaid", read + 2);
            _c.SubmitAs(PlayerIntent.Flow(loyal, Deck.Rules.Flow.IntentKind.Contest));
            yield return new WaitForSecondsRealtime(0.5f);
            var fm = View(loyal).flow;
            Check(fm.grid.contest != null && fm.grid.contest.lied && fm.phase == Elec && fm.grid.outgoing == chief, "lot TC : le Chef avait menti : il tombe et la table élit un autre Chef, sans lui (phase " + (Deck.Rules.Flow.FlowPhase)fm.phase + ")");
            _c.SelectSeat(loyal); yield return new WaitForSecondsRealtime(0.5f);   // sans Settle() : l'avis doit rester
            { float ts = Time.realtimeSinceStartup; while (!Screen.DebugContestStamped && Time.realtimeSinceStartup - ts < 4f) yield return null; }
            yield return new WaitForSecondsRealtime(0.5f);
            Check(Screen.DebugContestCard && Screen.DebugContestStamped && Screen.DebugContestStamp == "MENTEUR", "lot TC : le tampon « " + Screen.DebugContestStamp + " »");
            SendMouse(new Vector2(1880f, 560f), false, false); yield return new WaitForSecondsRealtime(0.25f);
            yield return Shot(dir + "unity_conteste_menteur.png");
            Screen.DebugDismissNotice(); yield return null;

            // 4. les six coups du possédé (l'Œil qui piège, trois sabotages, le détour, Déplacer la Porte) et les gouttes des sabotages pour la table
            bool back = _c.AdvanceUntil(me, v => v.hasFlow && v.flow.phase == Move, 1500) && !View(me).over;
            if (back && poss >= 0)
            {
                int vchief = View(poss).flow.grid.chief;
                int watcher = _c.Authority.Players.First(p => p != poss && p != vchief);
                _c.SelectSeat(poss); Settle(); yield return new WaitForSecondsRealtime(0.8f); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
                var gp = View(poss).flow.grid;
                Check(gp.coups.Count == 6 && Screen.DebugGridSixCoups && Screen.DebugGridCoups == 6,
                    "lot TC : chez le possédé, six coups au bas de la carte (" + gp.coups.Count + " coups, " + Screen.DebugGridCoups + " boutons)");
                SendMouse(new Vector2(1880f, 560f), false, false); yield return new WaitForSecondsRealtime(0.25f);
                yield return Shot(dir + "unity_six_coups.png");
                _c.SelectSeat(watcher); Settle(); yield return new WaitForSecondsRealtime(0.8f); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
                var gw = View(watcher).flow.grid;
                Check(gw.sabotagesLeft >= 0 && Screen.DebugGridSabDrops == gw.sabotagesLeft && Screen.DebugGridDoorLine.Length > 0,
                    "lot TC : la table voit combien de sabotages il reste au possédé (" + Screen.DebugGridSabDrops + ", voulu " + gw.sabotagesLeft + ") et la ligne de la Porte (« " + Screen.DebugGridDoorLine + " »)");
                SendMouse(new Vector2(1880f, 560f), false, false); yield return new WaitForSecondsRealtime(0.25f);
                yield return Shot(dir + "unity_sabotages_table.png");
            }
            else Check(false, "lot TC : la table revient au choix de direction après l'élection (phase " + (Deck.Rules.Flow.FlowPhase)View(me).flow.phase + ", possédé " + poss + ")");

            // 5. l'enveloppe du Carole Hotel : le casier du hall, le couloir des chambres, une porte, une somme, un clic
            game.ForceHotel();
            foreach (var l in run.Party) l.Gold = 120;
            int sender = loyal, receiver = _c.Authority.Players.First(p => p != sender);
            _c.SelectSeat(sender); Settle(); yield return new WaitForSecondsRealtime(3.0f); Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(0.4f);
            var e0 = View(sender).flow.hotel.envelope;
            Check(e0.open && e0.canSend && e0.amounts.Count == 3, "lot TC : au Carole Hotel, l'enveloppe est ouverte (sommes " + string.Join("/", e0.amounts) + ")");
            Vector2 rackAt = new Vector2(1080f, 300f);
            string atRack = HitsAt(rackAt);
            Check(Screen.DebugEnvHall && FirstHit(atRack).EndsWith("enveloppe_casier"), "lot TC : le casier « COURRIER » est au mur du hall, rien ne le couvre (" + atRack + ")");
            SendMouse(new Vector2(1880f, 560f), false, false); yield return new WaitForSecondsRealtime(0.25f);
            yield return Shot(dir + "unity_enveloppe_hall.png");
            yield return Click(rackAt);
            yield return new WaitForSecondsRealtime(0.6f);
            int nOthers = View(sender).flow.seats.Count - 1;
            Check(Screen.DebugHotelView == 6 && Screen.DebugEnvScreen && Screen.DebugEnvDoors == nOthers && !Screen.DebugEnvButton && Screen.DebugEnvLabel == "CHOISIS UNE PORTE ET UNE SOMME",
                "lot TC : le couloir des chambres, une porte par autre joueur (" + Screen.DebugEnvDoors + "), « " + Screen.DebugEnvLabel + " »");
            SendMouse(new Vector2(1880f, 560f), false, false); yield return new WaitForSecondsRealtime(0.25f);
            yield return Shot(dir + "unity_enveloppe_couloir.png");
            yield return Click(Screen.DebugTargetStage("enveloppe:porte" + receiver));
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Click(Screen.DebugTargetStage("enveloppe:somme50"));
            yield return new WaitForSecondsRealtime(0.3f);
            Check(Screen.DebugEnvButton && Screen.DebugEnvLabel.StartsWith("GLISSER") && Screen.DebugEnvLabel.Contains("50"), "lot TC : une porte et 50 pièces choisies : « " + Screen.DebugEnvLabel + " »");
            SendMouse(new Vector2(1880f, 560f), false, false); yield return new WaitForSecondsRealtime(0.25f);
            yield return Shot(dir + "unity_enveloppe_choisie.png");
            int gs = run.Party[sender].Gold, gr = run.Party[receiver].Gold;
            yield return Click(Screen.DebugTargetStage("enveloppe:glisser"));
            yield return new WaitForSecondsRealtime(0.45f);
            bool slid = Screen.DebugEnvSliding;
            yield return Shot(dir + "unity_enveloppe_glisse.png", false);
            Check(slid, "lot TC : l'enveloppe file sous la porte choisie");
            { float ts = Time.realtimeSinceStartup; while (Screen.DebugEnvSliding && Time.realtimeSinceStartup - ts < 3f) yield return null; }
            yield return new WaitForSecondsRealtime(0.3f);
            Check(run.Party[sender].Gold == gs - 50 && run.Party[receiver].Gold == gr + 50 && Screen.DebugEnvLabel == "C'EST GLISSÉ" && Screen.DebugEnvWhisper == "enveloppe_glissee",
                "lot TC : 50 pièces passent de main en main (" + gs + " → " + run.Party[sender].Gold + ", " + gr + " → " + run.Party[receiver].Gold + "), « " + Screen.DebugEnvLabel + " », murmure « " + Screen.DebugEnvWhisper + " »");
            SendMouse(new Vector2(1880f, 560f), false, false); yield return new WaitForSecondsRealtime(0.25f);
            yield return Shot(dir + "unity_enveloppe_glissee.png");
            _c.SelectSeat(receiver); Screen.DebugHotel(0); Settle(); yield return new WaitForSecondsRealtime(0.8f); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return null;
            Check(View(receiver).flow.hotel.envelope.received == 50 && Screen.DebugEnvHall, "lot TC : chez celui qui la reçoit, « +50 » sur le casier du hall (reçu " + View(receiver).flow.hotel.envelope.received + ")");
            SendMouse(new Vector2(1880f, 560f), false, false); yield return new WaitForSecondsRealtime(0.25f);
            yield return Shot(dir + "unity_enveloppe_recue.png");
            // en revenant sur la carte : l'avis « Les enveloppes », qui a reçu combien, jamais de qui
            foreach (int p in _c.Authority.Players) _c.Authority.Submit(PlayerIntent.Flow(p, Deck.Rules.Flow.IntentKind.HotelReady));
            int witness = _c.Authority.Players.First(p => p != sender && p != receiver);
            _c.SelectSeat(witness); yield return new WaitForSecondsRealtime(1.0f);
            if (FilmPlayer.Playing || _c.Ui.CinematicPlaying) yield return SkipFilms();
            Settle(); Screen.DebugCloseMemory(); yield return new WaitForSecondsRealtime(0.4f);
            var fe = View(witness).flow;
            string rName = fe.seats.First(s => s.player == receiver).name, sName = fe.seats.First(s => s.player == sender).name;
            Check(fe.phase == Info && fe.grid.title == "Les enveloppes" && fe.grid.lines.Any(l => l.Contains(rName) && l.Contains("50")) && !fe.grid.lines.Any(l => l.Contains(sName) && sName != rName),
                "lot TC : en revenant sur la carte, l'avis « Les enveloppes » dit que " + rName + " a reçu 50 pièces, sans nommer qui l'a glissée (« " + fe.grid.title + " »)");
            SendMouse(new Vector2(1880f, 560f), false, false); yield return new WaitForSecondsRealtime(0.25f);
            yield return Shot(dir + "unity_enveloppes_avis.png");
            restore();
        }

        /// <summary>
        /// Lot R9, les retours des bêta-testeurs de la bêta 9 (21 décembre) : les cinq cartes OVNI ont leur dessin, le tour fini se reprend
        /// au clic (« REPRENDRE MON TOUR ») mais pas avec E, et Melchisédech montre toutes ses cartes posées, plus seulement trois.
        /// Captures ArtDirection/retours9/unity_*.png.
        /// </summary>
        private IEnumerator LotRetours9(int me)
        {
            const string dir = "../retours9/";
            bool full = _c.fullGame, map = ArcanaAuthority.GrandMapMode, bots = _c.botsForOtherSeats;
            _c.fullGame = false; ArcanaAuthority.GrandMapMode = false;

            // 1) les cinq planches neuves, posées sur un ange, puis les vraies cartes jouées
            _c.NewGame(7);
            foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
            bool ok = _c.AdvanceUntil(me, v => v.phase == "Combat" && !v.over && v.hand.Count > 0 && !v.endedTurn, 4000);
            Check(ok, "lot R9 : un combat arrive");
            if (ok)
            {
                _c.botsForOtherSeats = false;
                _c.SelectSeat(me); Settle(); yield return new WaitForSecondsRealtime(1.5f); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                foreach (string n in new[] { "rayon", "tracteur", "signal", "sonde", "implant" })
                {
                    float t = Screen.DebugPlayHit(n, 12);
                    Check(t > 0f, "lot R9 : la planche « " + n + " » se joue");
                    if (t <= 0f) continue;
                    float r0 = Time.realtimeSinceStartup;
                    while (Screen.DebugNow < t + 0.14f && Time.realtimeSinceStartup - r0 < 3f) yield return null;
                    yield return Shot(dir + "unity_alien_" + n + ".png", false);
                    yield return new WaitForSecondsRealtime(0.9f);
                }
                var game = _c.Authority.Game;
                foreach (string id in new[] { "rayon_laser", "rayon_tracteur", "signal_ovni", "sonde", "implant" })
                {
                    PlayerView v = View(me);
                    if (v.phase != "Combat" || v.over || v.endedTurn) break;
                    var hu = game.Combat.Hero(v.flow.combat.myHero);
                    foreach (var foe in game.Combat.Foes) if (foe.Hp > 0) foe.Hp = foe.MaxHp;   // le combat ne doit pas finir ici
                    hu.Energy = 9; hu.Hand.Add(new Deck.Rules.Arcana.CardInst { Def = game.Run.Catalog.Cards[id] });
                    _c.SelectSeat(me); yield return null;
                    var card = View(me).flow.combat.hand.LastOrDefault(x => x.id == id);
                    if (card == null) { Check(false, "lot R9 : « " + id + " » est en main"); continue; }
                    int target = card.aim == 0 ? -1 : View(me).hand.Where(x => x.cardId == id).SelectMany(x => x.validTargets).DefaultIfEmpty(-1).First();
                    int hits0 = Screen.DebugHeroHits;
                    _c.SubmitAs(PlayerIntent.Flow(me, Deck.Rules.Flow.IntentKind.PlayCard, card.index, target, -1));
                    yield return new WaitForSecondsRealtime(0.45f);
                    yield return Shot(dir + "unity_alien_carte_" + id + ".png", false);
                    yield return new WaitForSecondsRealtime(0.9f);
                    Check(Screen.DebugHeroHits > hits0, "lot R9 : jouer « " + card.name + " » dessine son coup (" + (Screen.DebugHeroHits - hits0) + " planche(s))");
                }

                // Charité Aveugle : un héros entré presque mort ne prend plus la place de celui qu'on peut soigner, et la carte dit qui ce sera
                if (View(me).phase == "Combat" && !View(me).over && !View(me).endedTurn)
                {
                    var hs = game.Combat.Heroes.Where(x => x.Alive).ToList();
                    var hu = game.Combat.Hero(View(me).flow.combat.myHero);
                    var entered = hs.First(x => x != hu); var hurt = hs.Last(x => x != hu);
                    foreach (var x in hs) { x.Hp = x.StartHp = x.MaxHp; }
                    foreach (var foe in game.Combat.Foes) if (foe.Hp > 0) foe.Hp = foe.MaxHp;
                    entered.Hp = entered.StartHp = 5; hurt.Hp -= 20;
                    hu.Energy = 9; hu.Hand.Add(new Deck.Rules.Arcana.CardInst { Def = game.Run.Catalog.Cards["charite_aveugle"] });
                    _c.SelectSeat(me); yield return new WaitForSecondsRealtime(0.8f);
                    var card = View(me).flow.combat.hand.LastOrDefault(x => x.id == "charite_aveugle");
                    Check(card != null && card.text.Contains("Ce sera " + hurt.Name), "lot R9 : Charité Aveugle dit qui elle va soigner (« " + (card != null ? card.text : "") + " »)");
                    yield return Shot(dir + "unity_charite_aveugle.png");
                    int hp0 = hurt.Hp;
                    if (card != null) _c.SubmitAs(PlayerIntent.Flow(me, Deck.Rules.Flow.IntentKind.PlayCard, card.index, -1, -1));
                    yield return new WaitForSecondsRealtime(1.2f);
                    Check(hurt.Hp == hp0 + 14, "lot R9 : elle rend 14 PV au blessé de ce combat (" + hp0 + " puis " + hurt.Hp + ")");
                }

                // Loïc, 24 décembre : un effet qui augmente les dégâts change le chiffre de toutes les cartes de la main (vert), un effet qui les baisse aussi (rouge)
                if (View(me).phase == "Combat" && !View(me).over && !View(me).endedTurn)
                {
                    var hu = game.Combat.Hero(View(me).flow.combat.myHero);
                    int force = hu.Force;
                    hu.Hand.Add(new Deck.Rules.Arcana.CardInst { Def = game.Run.Catalog.Cards["bond"] });
                    foreach (var (gain, name) in new[] { (3, "verts"), (-2, "rouges") })
                    {
                        hu.Force = force + gain;
                        _c.SelectSeat(me); yield return new WaitForSecondsRealtime(0.8f);
                        var hand = View(me).flow.combat.hand;
                        var moved = hand.Where(x => !string.IsNullOrEmpty(x.textBase) && (gain > 0 ? Deck.Rules.Arcana.ArcanaText.GrownNumbers(x.textBase, x.text) : Deck.Rules.Arcana.ArcanaText.ShrunkNumbers(x.textBase, x.text)).Count > 0).ToList();
                        Check(moved.Any(x => x.id == "bond"), "lot R9 : chiffres " + name + " en main, " + moved.Count + " carte(s) (« " + string.Join(" », « ", moved.Select(x => x.textBase + " devenu " + x.text)) + " »)");
                        Screen.DebugHover(hand.FindIndex(x => x.id == "bond")); yield return new WaitForSecondsRealtime(0.8f);
                        yield return Shot(dir + "unity_chiffres_" + name + ".png");
                        Screen.DebugHover(-1);
                    }
                    hu.Force = force;
                    _c.SelectSeat(me); yield return new WaitForSecondsRealtime(0.4f);
                }

                // 2) FIN DU TOUR, puis REPRENDRE MON TOUR ; E ne reprend jamais
                if (View(me).phase == "Combat" && !View(me).over && !View(me).endedTurn)
                {
                    Vector2 end = new Vector2(1715f, 885f);
                    yield return Click(end); yield return new WaitForSecondsRealtime(0.15f);
                    Check(View(me).endedTurn, "lot R9 : FIN DU TOUR finit mon tour");
                    yield return Click(end); yield return new WaitForSecondsRealtime(0.8f);
                    Check(View(me).endedTurn, "lot R9 : un double clic ne le reprend pas");
                    Check(Screen.DebugEndInteractable && Screen.DebugEndText == "REPRENDRE MON TOUR", "lot R9 : le bouton propose de le reprendre (« " + Screen.DebugEndText + " »)");
                    yield return Shot(dir + "unity_reprendre_tour.png");
                    bool keys = CombatScreen.KeysOn; CombatScreen.KeysOn = true;
                    yield return Key(UnityEngine.InputSystem.Key.E); yield return new WaitForSecondsRealtime(0.3f);
                    CombatScreen.KeysOn = keys;
                    Check(View(me).endedTurn, "lot R9 : la touche E ne reprend pas le tour");
                    yield return Click(end); yield return new WaitForSecondsRealtime(0.4f);
                    Check(!View(me).endedTurn && Screen.DebugEndText.StartsWith("FIN DU TOUR"), "lot R9 : un clic le reprend (« " + Screen.DebugEndText + " »)");
                }
                else Check(false, "lot R9 : encore mon tour après les cartes OVNI");
            }

            // 3) le combat final : cinq cartes posées, cinq dessins dans la bulle
            _c.botsForOtherSeats = bots;
            bool ready = false; int loyal = -1;
            foreach (int seed in new[] { 5, 11, 13, 21 })
            {
                FilmPlayer.Stop();
                _c.NewGame(seed);
                foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                int poss = _c.Authority.Players.FirstOrDefault(p => View(p).flow.possessed);
                loyal = _c.Authority.Players.First(p => p != poss);
                ready = _c.AdvanceUntil(loyal, v =>
                {
                    var g = _c.Authority.Game;
                    if (g != null && g.Combat != null && !g.Combat.Over)
                    {
                        foreach (var h in g.Combat.Heroes) if (h.Hp > 0) h.Hp = h.MaxHp;
                        if (!g.Final) foreach (var foe in g.Combat.Foes) if (foe.Hp > 0) foe.Hp = 1;
                    }
                    return v.over || (g != null && g.Final && v.phase == "Combat" && !v.endedTurn && v.hand.Count > 0 && v.hasFlow && v.flow.combat != null && !v.flow.combat.announcing);
                }, 12000) && !View(loyal).over && _c.Authority.Game.Final;
                if (ready) break;
            }
            Check(ready, "lot R9 : une partie arrive au combat final");
            if (ready)
            {
                _c.botsForOtherSeats = false;
                _c.SelectSeat(loyal);
                for (float w = 0f; w < 11f && (w < 3f || FilmPlayer.Playing || _c.Ui.CinematicPlaying); w += 0.2f) { if (FilmPlayer.Playing) FilmPlayer.Skip(); else if (_c.Ui.CinematicPlaying) _c.Ui.SkipCinematic(); yield return new WaitForSecondsRealtime(0.2f); }
                Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(1.0f);
                var posed = _c.Authority.Game.Combat.Boss.Committed;
                Check(posed.Count > 0, "lot R9 : Melchisedec a posé des cartes (" + posed.Count + ")");
                for (int i = 0; posed.Count > 0 && posed.Count < 5; i++) posed.Add(posed[i]);
                _c.SelectSeat(loyal); yield return new WaitForSecondsRealtime(0.8f);
                int shown = View(loyal).flow.combat.foes.Where(x => x.alive).Sum(x => x.intents.Count);
                Check(shown >= 5 && Screen.DebugIntentTips == shown, "lot R9 : toutes ses cartes posées se voient (" + Screen.DebugIntentTips + " à l'écran pour " + shown + ")");
                yield return Shot(dir + "unity_melchisedech_cinq_cartes.png");
                // Au tour suivant : avant sa première carte, l'écriteau « MELCHISEDEC CHOISIT… » ; dès qu'il en a posé une, sa bulle prend la
                // place, avec trois points au bout. Ils se couvraient l'un l'autre (partie en ligne du 26 décembre).
                bool Final(PlayerView v, bool begun)
                {
                    var g = _c.Authority.Game;
                    if (g != null && g.Combat != null && !g.Combat.Over) foreach (var h in g.Combat.Heroes) if (h.Hp > 0) h.Hp = h.MaxHp;
                    return v.over || (v.phase == "Combat" && v.hasFlow && v.flow.combat != null && v.flow.combat.final && v.flow.combat.announcing
                        && v.flow.combat.foes.Any(x => x.playedBySomeone && x.alive && x.intents.Count > 0) == begun);
                }
                bool empty = _c.AdvanceUntil(loyal, v => Final(v, false), 400) && !View(loyal).over;
                Settle(); yield return new WaitForSecondsRealtime(1.0f);
                Check(empty && Screen.DebugBossSign && !Screen.DebugBossDots, "lot R9 : avant sa première carte, l'écriteau dit que Melchisedec choisit (écriteau " + Screen.DebugBossSign + ", points " + Screen.DebugBossDots + ")");
                yield return Shot(dir + "unity_melchisedech_choisit.png");
                int holder = View(loyal).flow.combat.bossPlayer;
                var card = View(holder).flow.combat.bossHand.FirstOrDefault(b => b.playable && b.aim == 0) ?? View(holder).flow.combat.bossHand.FirstOrDefault(b => b.playable);
                if (card != null) _c.SubmitAs(PlayerIntent.Flow(holder, Deck.Rules.Flow.IntentKind.BossPlay, card.index, card.aim == 0 ? -1 : View(loyal).flow.combat.heroes.First(h => h.alive).id, 0));
                _c.SelectSeat(loyal); Settle(); yield return new WaitForSecondsRealtime(1.0f);
                bool begun = Final(View(loyal), true) && !View(loyal).over;
                Check(begun && Screen.DebugBossDots && !Screen.DebugBossSign, "lot R9 : dès sa première carte, sa bulle remplace l'écriteau, avec trois points au bout (écriteau " + Screen.DebugBossSign + ", points " + Screen.DebugBossDots + ")");
                yield return Shot(dir + "unity_melchisedech_choisit_encore.png");
            }
            // 4) « On attend … » : l'avis du Chef, lu par moi et un autre ; le sablier est à gauche des mots, jamais dessus (capture à regarder)
            _c.botsForOtherSeats = false; ArcanaAuthority.GrandMapMode = true;
            _c.NewGame(31);
            foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
            bool info = _c.AdvanceUntil(me, v => v.hasFlow && v.flow.phase == (int)Deck.Rules.Flow.FlowPhase.MapInfo && !v.flow.grid.acked, 400);
            Check(info, "lot R9 : un avis de la carte attend toute la table");
            if (info)
            {
                foreach (int p in _c.Authority.Players) if (p != me) { _c.SubmitAs(PlayerIntent.Flow(p, Deck.Rules.Flow.IntentKind.MapAck, -1, -1, -1)); break; }
                _c.SubmitAs(PlayerIntent.Flow(me, Deck.Rules.Flow.IntentKind.MapAck, -1, -1, -1));
                Settle(); yield return new WaitForSecondsRealtime(1.0f);
                for (float w = 0f; Screen.DebugGridStepOpen && w < 6f; w += 0.2f) yield return new WaitForSecondsRealtime(0.2f);
                Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(0.5f);
                Check(Screen.DebugWaitFor.StartsWith("On attend ") && Screen.DebugWaitFor.Contains(" et "), "lot R9 : l'attente dit qui manque (« " + Screen.DebugWaitFor + " »)");
                yield return Shot(dir + "unity_attente_sablier.png");
            }
            // 5) la même attente après le choix d'une carte : « Choix fait. En attente des autres… » (deuxième capture de Loïc)
            _c.botsForOtherSeats = bots;
            const int Rew = (int)Deck.Rules.Flow.FlowPhase.Reward;
            if (_c.AdvanceUntil(me, v => v.hasFlow && v.flow.phase == Rew && !v.flow.reward.done, 3000))
            {
                _c.botsForOtherSeats = false;
                _c.SubmitAs(PlayerIntent.Flow(me, Deck.Rules.Flow.IntentKind.SkipReward, -1, -1, -1));
                Settle(); yield return new WaitForSecondsRealtime(2.5f);
                Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); yield return new WaitForSecondsRealtime(0.5f);
                if (View(me).flow.phase == Rew && View(me).flow.reward.done) yield return Shot(dir + "unity_attente_choix_fait.png");
                else Debug.Log("[CLIC] lot R9 : les autres avaient déjà choisi, pas d'attente à photographier");
            }
            else Check(false, "lot R9 : une récompense arrive");
            _c.botsForOtherSeats = bots; _c.fullGame = full; ArcanaAuthority.GrandMapMode = map;
        }

        private IEnumerator LotCoupsChienPoisson(int me)
        {
            bool full = _c.fullGame, req0 = GameLaunch.Requested; string cls0 = GameLaunch.ClassId;
            _c.fullGame = false;
            string dir = "../coups-chien-poisson/";
            var others = new[] { "lame", "lancer", "langue", "epee", "choc", "bec", "lumiere", "ombre", "crocs", "venin" };
            var mine = new Dictionary<string, string[]> { { "chien", new[] { "patte", "morsure" } }, { "poisson", new[] { "nageoire", "bulle", "vague" } } };
            int lastSeat = me;
            foreach (string cls in new[] { "chien", "poisson" })
            {
                GameLaunch.Requested = true; GameLaunch.ClassId = cls;
                _c.NewGame(7);
                foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                int seat = _c.Authority.Players.FirstOrDefault(p => (View(p).flow?.classId ?? "") == cls);
                Check((View(seat).flow?.classId ?? "") == cls, "lot CH : un siège joue le " + cls + " (" + (View(seat).flow?.classId ?? "?") + ")");
                System.Func<PlayerView, bool> ready = v => v.over || (v.phase == "Combat" && !v.endedTurn && v.hasFlow && v.flow.combat != null && v.flow.combat.hand.Any(c => c.playable && c.aim == 1 && c.kind == "attaque" && c.pick == 0));
                bool at = _c.AdvanceUntil(seat, ready, 8000) && !View(seat).over;
                Check(at, "lot CH : le " + cls + " arrive en combat avec une attaque en main");
                if (!at) continue;
                lastSeat = seat;
                _c.SelectSeat(seat); Settle(); yield return new WaitForSecondsRealtime(1.2f); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
                for (float w = 0f; (_c.Ui.CinematicPlaying || Screen.DebugAbductionOpen) && w < 15f; w += 0.2f) { _c.Ui.SkipCinematic(); yield return new WaitForSecondsRealtime(0.2f); }
                // de vraies cartes : jusqu'à trois attaques de sa main, chacune sur un ange
                // seuls comptent les coups de CE héros : les robots des autres sièges frappent pendant l'attente (1re passe sur le PC, 13 déc. :
                // « lancer, langue, presage, lame, bec » vus chez le Chien venaient du Rat, du Crapaud et du Hibou)
                var seen = new List<string>(); var elsewhere = new List<string>();
                int myUnit = View(seat).flow?.combat?.myHero ?? -1;
                Check(myUnit >= 0, "lot CH : la vue du " + cls + " dit quelle carte de héros est la sienne (" + myUnit + ")");
                for (int k = 0; k < 3; k++)
                {
                    PlayerView v = View(seat);
                    if (v.phase != "Combat" || v.over || v.endedTurn) break;
                    var cv = v.flow?.combat;
                    // revue12 : « Venin de Nichée » sans familier invoque une Couleuvre au lieu de frapper : une carte qui écrit « dégâts » d'abord
            var atk = cv?.hand.Where(c => c.playable && c.aim == 1 && c.kind == "attaque" && c.pick == 0)
                .OrderByDescending(c => (c.text ?? "").Contains("dégât")).FirstOrDefault();
                    var foe = cv?.foes.FirstOrDefault(f => f.alive);
                    if (atk == null || foe == null) break;
                    Debug.Log("[CLIC] lot CH : le " + cls + " joue « " + atk.id + " »");
                    float last = Screen.DebugLastHeroHitAt;
                    _c.SubmitAs(PlayerIntent.Flow(seat, Deck.Rules.Flow.IntentKind.PlayCard, atk.index, foe.id, -1));
                    float t0 = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup - t0 < 3.5f)
                    {
                        yield return null;
                        if (Screen.DebugLastHeroHitAt == last) continue;
                        last = Screen.DebugLastHeroHitAt;
                        string n = Screen.DebugLastHeroHit;
                        if (Screen.DebugLastHeroHitSrc != myUnit) { if (!elsewhere.Contains(n)) elsewhere.Add(n); continue; }
                        if (seen.Contains(n)) continue;
                        seen.Add(n);
                        yield return Shot(dir + "unity_vrai_" + cls + "_" + atk.id + "_" + n + ".png", false);
                    }
                    yield return new WaitForSecondsRealtime(0.4f);
                }
                Debug.Log("[CLIC] lot CH : coups vus pour le " + cls + " : " + string.Join(", ", seen) + " ; venus d'autres sièges pendant ce temps : " + string.Join(", ", elsewhere));
                Check(seen.Count > 0 && seen.All(n => System.Array.IndexOf(mine[cls], n) >= 0), "lot CH : les cartes du " + cls + " frappent avec ses propres coups (vus : " + string.Join(", ", seen) + ")");
                Check(!seen.Any(n => System.Array.IndexOf(others, n) >= 0), "lot CH : aucun coup d'une autre classe chez le " + cls);
            }
            // les cinq planches neuves, une à une, sur un ange : juste avant l'impact, à l'impact, puis ce qui reste sur la carte
            if (View(lastSeat).phase == "Combat" && !View(lastSeat).over)
            {
                _forcing = true;
                foreach (string n in new[] { "patte", "morsure", "nageoire", "bulle", "vague" })
                {
                    float t = Screen.DebugPlayHit(n, 12);
                    Check(t > 0f, "lot CH : la planche « " + n + " » se joue sur un ange");
                    if (t <= 0f) continue;
                    float r0 = Time.realtimeSinceStartup;
                    while (Screen.DebugNow < t - 0.07f && Time.realtimeSinceStartup - r0 < 3f) yield return null;
                    yield return Shot(dir + "unity_touche_" + n + "_1_avant.png", false);
                    while (Screen.DebugNow < t && Time.realtimeSinceStartup - r0 < 3f) yield return null;
                    yield return Shot(dir + "unity_touche_" + n + "_2_impact.png", false);
                    while (Screen.DebugNow < t + 0.3f && Time.realtimeSinceStartup - r0 < 3f) yield return null;
                    yield return Shot(dir + "unity_touche_" + n + "_3_apres.png", false);
                    Check(Screen.DebugLastHeroHit == n, "lot CH : l'impact de « " + n + " » a eu lieu (dernier : " + Screen.DebugLastHeroHit + ")");
                    yield return new WaitForSecondsRealtime(0.9f);
                }
                _forcing = false;
            }
            else Check(false, "lot CH : plus de combat pour jouer les planches neuves");
            GameLaunch.Requested = req0; GameLaunch.ClassId = cls0;
            _c.fullGame = full;
            _c.SelectSeat(me);
        }

        private readonly List<string> _hitsShot = new List<string>();
        private bool _deathSeen;
        private bool _forcing;
        private readonly List<string> _deathsShot = new List<string>();

        /// <summary>En fond : capture chaque coup de héros voulu à l'image d'impact, et une mort en plumes auréole en l'air.</summary>
        private IEnumerator WatchHits()
        {
            float lastHit = -10f, lastDeath = -10f;
            var want = new[] { "lame", "feu", "epee" };
            while (true)
            {
                yield return null;
                if (_c == null || _c.Ui == null || Screen == null) continue;
                if (_beau != null) { lastHit = Screen.DebugLastHeroHitAt; lastDeath = Screen.DebugLastDeathAt; continue; } // lot BEAU : il prend ses images lui-même
                if (Screen.DebugLastHeroHitAt != lastHit)
                {
                    lastHit = Screen.DebugLastHeroHitAt;
                    string n = Screen.DebugLastHeroHit;
                    if (!_hitsShot.Contains(n)) { _hitsShot.Add(n); if (System.Array.IndexOf(want, n) >= 0) yield return Shot("../coups/unity_touche_" + n + ".png"); }
                }
                if (Screen.DebugLastDeathAt != lastDeath)
                {
                    lastDeath = Screen.DebugLastDeathAt;
                    if (!_forcing) _deathSeen = true;
                    string d = Screen.DebugLastDeath;
                    float at = lastDeath;
                    while (Screen.DebugNow < at + 0.55f) yield return null;
                    if (!_deathsShot.Contains(d) && View(Seat).phase == "Combat" && !View(Seat).over && Screen.DebugShownPhase == "Combat" && !Screen.DebugOmenOpen)
                    {
                        _deathsShot.Add(d);
                        Screen.DebugMap(false); Screen.DebugCloseMemory(); yield return null; // la scène du combat seule (pas la carte ni sa légende par-dessus)
                        yield return Shot("../coups/unity_mort_" + d + ".png");
                        // le tas de cendre, une fois la carte brûlée (il reste posé 0,7 s)
                        if (d == "cendre") { while (Screen.DebugNow < at + 1.5f) yield return null; if (View(Seat).phase == "Combat" && !View(Seat).over) yield return Shot("../coups/unity_mort_cendre_tas.png"); }
                    }
                }
            }
        }

        /// <summary>Lot de la grande carte : la vraie souris, posée sur la fenêtre, ouvrait la bulle d'une case sur presque toutes les captures.
        /// Le temps d'une capture, la souris simulée est rangée hors de l'écran (sauf si le test l'a posée lui-même quelque part).</summary>
        private bool _parkPointer;

        /// <summary>Écrit une capture en créant son dossier s'il manque (13 décembre : les lots A et G s'arrêtaient sur « dossier introuvable »).</summary>
        private static void SaveBytes(string path, byte[] data)
        {
            string full = Path.GetFullPath(path);
            Directory.CreateDirectory(Path.GetDirectoryName(full));
            File.WriteAllBytes(full, data);
        }

        private IEnumerator Shot(string name, bool waitStep = true)
        {
            // la scène du pas (la carte qui passe devant une seconde et demie) : on attend qu'elle soit partie, sauf pour la photographier
            float w0 = Time.realtimeSinceStartup;
            while (waitStep && Screen.DebugGridStepOpen && Time.realtimeSinceStartup - w0 < 3f) yield return null;
            bool parked = _parkPointer && !Screen.SimulatedPointer.HasValue;
            if (parked) { Screen.SimulatedPointer = new Vector2(-999f, -999f); yield return null; yield return null; }
            yield return new WaitForEndOfFrame();
            Camera cam = _c.uiCamera;
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            float aspect = cam.aspect;
            cam.targetTexture = rt;
            cam.aspect = 16f / 9f;
            Canvas.ForceUpdateCanvases();
            string touched = WaitDots.DebugTouching();
            if (touched != null) Check(false, "sablier posé sur les lettres de « " + touched + " » (" + Path.GetFileName(name) + ")");
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            cam.aspect = aspect;
            // lot BEAU : tout part en JPEG (qualité 88) dans son dossier, sous le nom seul du fichier
            string path = _beau != null ? Path.Combine(_beau, Path.GetFileNameWithoutExtension(name) + ".jpg") : Path.GetFullPath(Path.Combine(_dir, name));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, _beau != null ? tex.EncodeToJPG(88) : tex.EncodeToPNG());
            if (_beau != null) { _beauShots.Add(Path.GetFileName(path)); Debug.Log("[CLIC] BEAU : capture " + Path.GetFileName(path)); }
            Destroy(rt);
            Destroy(tex);
            if (parked) Screen.SimulatedPointer = null;
        }
    }
}
