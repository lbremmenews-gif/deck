using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Deck.Authority;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using F = Deck.Rules.Flow;
using FK = Deck.Rules.Flow.IntentKind;

namespace Deck.UI
{
    /// <summary>
    /// Essai en ligne : un invité qui joue avec de vrais clics (souris virtuelle de l'Input System, comme ClickTest), pas en envoyant
    /// directement ses intentions. Le robot (FlowBot) dit seulement QUOI faire ; l'invité le fait en cliquant là où un joueur cliquerait.
    /// Quand un écran n'a pas encore de geste connu ici, l'invité passe par le robot (Fallback) et le compte : le bilan dit combien
    /// d'actions ont été faites à la souris et combien par le robot, par sorte d'action.
    /// Lancé par OnlineGame avec « -deck-autotest join -deck-clickguest dossier_des_captures ».
    /// </summary>
    public sealed class NetClickGuest : MonoBehaviour
    {
        public Func<PlayerView> View;
        public Func<int> ViewVersion;
        public Func<bool> InLobby;
        public Func<bool> Connected;
        /// <summary>Le robot fait cette action à la place de la souris.</summary>
        public Action<F.FlowIntent> Fallback;
        public GreyboxUI Ui;
        public TitleMenu Title;
        public string ShotDir;
        public string Name = "Marie";
        public Camera Cam;

        private Mouse _mouse;
        private Keyboard _kb;
        private readonly Dictionary<string, int> _clicked = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _robot = new Dictionary<string, int>();
        private bool _combatShot, _tribunalShot, _pinned, _noted, _finalShot; private int _salemStep = -99; private readonly HashSet<int> _tribunalStages = new HashSet<int>();
        private bool _councilShot; private bool _intentNoted, _bondShot;
        public bool Done;
        /// <summary>Combien de fois cliquer REJOUER à la fin d'une partie (« -deck-rejouer N »), et quoi prévenir une fois revenu à la table.</summary>
        public int Replays;
        public Action Replayed;
        private bool _again;

        private CombatScreen Screen => Ui != null ? Ui.Combat : null;

        // le nom gardé sur ce PC (celui de Loïc) : l'invité y écrit « Marie » en jouant ; on le lui rend en quittant
        private string _savedName; private bool _hadName;
        private void OnApplicationQuit() { if (_hadName) PlayerPrefs.SetString("nom_joueur", _savedName); else PlayerPrefs.DeleteKey("nom_joueur"); PlayerPrefs.Save(); }

        public void Run()
        {
            _hadName = PlayerPrefs.HasKey("nom_joueur"); _savedName = PlayerPrefs.GetString("nom_joueur", "");
            // deux fenêtres sur le même PC : la souris virtuelle doit marcher même quand la fenêtre de l'invité n'a pas le focus
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            StartCoroutine(Loop());
        }

        private static void Log(string s) => Debug.Log("[INVITE] " + s);

        private void Count(Dictionary<string, int> d, string k) { d.TryGetValue(k, out int n); d[k] = n + 1; }

        public string Summary()
        {
            string Fmt(Dictionary<string, int> d) => d.Count == 0 ? "aucune" : string.Join(", ", d.OrderByDescending(x => x.Value).Select(x => x.Key + " " + x.Value));
            return "à la souris : " + Fmt(_clicked) + " | par le robot : " + Fmt(_robot) + " | attentes d'une carte en vol : " + _waitedFlying;
        }

        // ------------------------------------------------------------------ souris et clavier

        private void SendAt(Vector2 screen, bool left, bool right)
        {
            var st = new MouseState { position = screen };
            if (left) st = st.WithButton(MouseButton.Left, true);
            if (right) st = st.WithButton(MouseButton.Right, true);
            InputSystem.QueueStateEvent(_mouse, st);
        }

        private IEnumerator ClickScreen(Vector2 screen, bool right = false)
        {
            SendAt(screen, false, false); yield return null; yield return null; yield return null;
            SendAt(screen, !right, right); yield return null; yield return null; yield return null;
            SendAt(screen, false, false); yield return null; yield return null; yield return null; yield return null;
        }

        private IEnumerator ClickStage(Vector2 stage, bool right = false) => ClickScreen(Screen.DebugStageToScreen(stage), right);

        private static Vector2 ScreenOf(RectTransform rt)
        {
            Canvas cv = rt.GetComponentInParent<Canvas>();
            Camera cam = cv != null && cv.renderMode != RenderMode.ScreenSpaceOverlay ? cv.worldCamera : null;
            return RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(rt.rect.center));
        }

        private static RectTransform Find(string name)
        {
            foreach (RectTransform rt in FindObjectsByType<RectTransform>(FindObjectsSortMode.None))
                if (rt.name == name && rt.gameObject.activeInHierarchy) return rt;
            return null;
        }

        private IEnumerator Type(string text)
        {
            foreach (char c in text) { InputSystem.QueueTextEvent(_kb, c); yield return null; yield return null; }
            InputSystem.QueueStateEvent(_kb, new KeyboardState(Key.Enter)); yield return null; yield return null;
            InputSystem.QueueStateEvent(_kb, new KeyboardState()); yield return null; yield return null;
        }

        private IEnumerator Shot(string file)
        {
            if (string.IsNullOrEmpty(ShotDir) || Cam == null) yield break;
            yield return new WaitForEndOfFrame();
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            float aspect = Cam.aspect;
            Cam.targetTexture = rt; Cam.aspect = 16f / 9f;
            Canvas.ForceUpdateCanvases();
            Cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            Cam.targetTexture = null; Cam.aspect = aspect;
            Directory.CreateDirectory(ShotDir);
            File.WriteAllBytes(Path.Combine(ShotDir, file), tex.EncodeToPNG());
            Destroy(rt); Destroy(tex);
            Log("capture " + file);
        }

        // ------------------------------------------------------------------ la partie

        private IEnumerator Loop()
        {
            // sa propre souris, la vraie coupée dans ce jeu-ci : comme ClickTest (21 décembre)
            foreach (Mouse real in InputSystem.devices.OfType<Mouse>().ToArray()) InputSystem.DisableDevice(real);
            _mouse = InputSystem.AddDevice<Mouse>("Souris de l'invité au clic");
            _mouse.MakeCurrent();
            _kb = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
            do { _again = false; yield return OneGame(); } while (_again);
            Log("bilan : " + Summary());
            Done = true;
        }

        /// <summary>La feuille de fin, puis un vrai clic sur REJOUER : l'invité doit se retrouver à la même table.</summary>
        private IEnumerator ReplayClick()
        {
            Replays--;
            RectTransform b = null;
            float until = Time.realtimeSinceStartup + 40f;
            while (b == null && Time.realtimeSinceStartup < until)
            {
                FilmPlayer.Skip();
                Screen.DebugSkipEndIntro(); Screen.DebugCloseUnlock(); Screen.DebugClosePage();
                yield return new WaitForSecondsRealtime(0.5f);
                b = Find("Bouton REJOUER");
            }
            if (b == null) { Log("REJOUER : ÉCHEC, pas de bouton sur la feuille de fin"); yield break; }
            yield return new WaitForSecondsRealtime(6f);   // l'hôte revient le premier : son nom se lit sous le bouton
            yield return Shot("invite_fin_rejouer.png");
            b = Find("Bouton REJOUER");                    // la feuille a pu se redessiner
            if (b != null) yield return ClickScreen(ScreenOf(b));
            until = Time.realtimeSinceStartup + 20f;
            while (!InLobby() && Time.realtimeSinceStartup < until) yield return null;
            _again = InLobby();
            Log("REJOUER : " + (_again ? "OK, revenu à la table" : "ÉCHEC, pas revenu à la table"));
            if (!_again) yield break;
            Count(_clicked, "rejouer");
            yield return new WaitForSecondsRealtime(1f);
            yield return Shot("invite_salon_retour.png");
            Replayed?.Invoke();
        }

        private IEnumerator OneGame()
        {
            // le salon : écrire son nom, cliquer une bête libre, cliquer « prêt »
            while (!InLobby()) yield return new WaitForSecondsRealtime(0.3f);
            yield return new WaitForSecondsRealtime(1.5f);
            if (Title.DebugNameField != null)
            {
                yield return ClickScreen(ScreenOf((RectTransform)Title.DebugNameField.transform));
                yield return new WaitForSecondsRealtime(0.2f);
                bool focused = Title.DebugNameField.isFocused;
                yield return Type(Name);
                if (Title.DebugNameField.text == Name) Count(_clicked, "nom tapé");
                else
                {
                    // le clavier virtuel de l'essai n'atteint pas le champ (il lit les touches de Windows) : on écrit le nom pour lui
                    Log("champ du nom " + (focused ? "sélectionné au clic" : "PAS sélectionné au clic") + ", texte écrit par l'essai");
                    Title.DebugTypeName(Name);
                    Count(_robot, "nom (texte posé)");
                }
                yield return new WaitForSecondsRealtime(1f);
            }
            // les héros à débloquer : chacun voit ceux de son propre profil (lancer l'invité avec -deck-rien-debloque, l'hôte avec -deck-tout-debloque)
            Log("salon : " + Title.DebugThumbs + " vignettes dont " + Title.DebugLockedThumbs + " cachées ; poisson ouvert ici : " + Profile.Open("poisson") + ", chien : " + Profile.Open("chien"));
            RectTransform pv = Find("Vignette poisson");
            if (pv != null) { yield return ClickScreen(ScreenOf(pv)); yield return new WaitForSecondsRealtime(0.8f); }
            yield return Shot("invite_salon_heros.png");
            foreach (string cls in new[] { "serpent", "crapaud", "hibou", "rat" })
            {
                RectTransform v = Find("Vignette " + cls);
                if (v == null || v.Find("Pris") != null) continue;
                yield return ClickScreen(ScreenOf(v));
                Count(_clicked, "bête choisie");
                break;
            }
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Shot("invite_salon.png");
            RectTransform ok = Find("Prêt");
            if (ok != null) { yield return ClickScreen(ScreenOf(ok)); Count(_clicked, "prêt"); }
            Log("salon : nom, bête, prêt");

            int lastVersion = -1;
            float lastActAt = 0f;
            while (Connected())
            {
                yield return new WaitForSecondsRealtime(0.25f);
                PlayerView v = View();
                if (v == null || Screen == null) continue;
                if (v.over)
                {
                    yield return new WaitForSecondsRealtime(2f);
                    yield return Shot("invite_fin.png");
                    Log("fin de partie : " + (v.hasFlow && v.flow != null ? v.flow.over.title : v.winner));
                    if (Replays > 0) yield return ReplayClick();
                    break;
                }
                // ce qu'un joueur fait sans y penser : passer les cinématiques, lire et fermer les comptes rendus
                Ui.SkipCinematic();
                if (Ui.Entracte != null) Ui.Entracte.Skip();
                Screen.DebugDismissNotice();
                Screen.DebugCloseMemory();
                if (v.isTraitor) Ui.MarkRevealSeen(v.playerId);
                if (ViewVersion() == lastVersion && Time.time - lastActAt < 3f) continue;
                if (!v.hasFlow || v.flow == null) continue;
                yield return Extras(v);
                v = View();
                if (v == null || v.over || !v.hasFlow || v.flow == null) continue;
                F.FlowIntent fi = F.FlowBot.Act(v.flow, new Deck.Rules.Rng((ulong)(Time.frameCount * 7919 + v.playerId + 1)));
                if (fi == null) continue;
                lastVersion = ViewVersion();
                lastActAt = Time.time;
                yield return Perform(v, fi);
            }
        }

        /// <summary>Gestes en plus, une fois chacun : capture du combat et du tribunal, une épingle et une note au tableau.</summary>
        private IEnumerator Extras(PlayerView v)
        {
            F.FlowView f = v.flow;
            // le combat final contre Melchisédech, vu de l'invité (et les anges tombés en cendre en plein combat chez lui)
            int stepKey = f.grid != null ? f.grid.totalSteps : -1;
            if (v.phase == "Combat" && !v.over && f.grid != null && f.grid.floor >= f.grid.floors - 1 && stepKey != _salemStep)
            {
                _salemStep = stepKey; _finalShot = true;
                yield return new WaitForSecondsRealtime(3.5f);
                yield return Shot("invite_salem_combat_" + stepKey + ".png"); // le dernier de ces combats est le combat final
                Log("combat à Salem (le dernier est le combat final), vu de l'invité ; pas " + stepKey + " ; anges tombés en plein combat : " + Screen.DebugFellMidFight + ", dont avant le dernier coup de leur lot : " + Screen.DebugAshBeforeLast);
            }
            if (!_combatShot && v.phase == "Combat" && !v.over && v.hand.Count >= 5 && !v.endedTurn)
            {
                _combatShot = true;
                yield return new WaitForSecondsRealtime(3.5f);
                yield return Shot("invite_combat.png");
            }
            // chez l'invité aussi : chaque intention a sa phrase, et le médaillon du héros choisi par un ange (retours de Loïc du 11 déc.)
            if (!_intentNoted && v.phase == "Combat" && !v.over && Screen != null && Screen.DebugIntentTips > 0)
            {
                _intentNoted = true;
                Log("intentions : " + Screen.DebugIntentTips + " zone(s) de survol, " + Screen.DebugIntentNoHelp + " sans phrase ; " + string.Join(" | ", f.combat.foes.Where(x => x.alive).SelectMany(x => x.intents).Select(i => i.title + " : " + i.help)));
            }
            if (!_bondShot && v.phase == "Combat" && !v.over && f.combat != null && f.combat.foes.Any(x => x.alive && x.linkHero >= 0))
            {
                _bondShot = true;
                yield return new WaitForSecondsRealtime(2.5f);
                Log("lien : " + Screen.DebugBondLine + " (" + Screen.DebugBondMedals + " médaillon(s), " + Screen.DebugBondTokens + " jeton(s), " + Screen.DebugBondOverlaps + " sur un voisin)");
                yield return Shot("invite_lien.png");
            }
            if (f.phase == (int)F.FlowPhase.Tribunal && f.tribunal != null && !_tribunalStages.Contains(f.tribunal.stage))
            {
                _tribunalShot = true; _tribunalStages.Add(f.tribunal.stage);
                yield return new WaitForSecondsRealtime(1.5f);
                yield return new WaitForSecondsRealtime(1.0f); // les cartes entrent en marchant
                yield return Shot(f.tribunal.stage == 0 ? "invite_depositions.png" : "invite_tribunal_" + f.tribunal.stage + ".png");
            }
            if (!_councilShot && f.phase == (int)F.FlowPhase.Council)
            {
                _councilShot = true;
                yield return new WaitForSecondsRealtime(1.5f);
                yield return Shot("invite_conseil.png");
            }
            if (f.clues && f.phase == (int)F.FlowPhase.Vigil && (!_pinned || !_noted))
            {
                F.SeatV other = f.seats.FirstOrDefault(s => s.player != v.playerId);
                if (other == null) yield break;
                if (!_pinned)
                {
                    int n = f.seats.Count, i = f.seats.IndexOf(other);
                    yield return ClickStage(new Vector2(330f + i * 250f + (4 - n) * 125f, 470f), true);
                    _pinned = true;
                    Count(_clicked, "épingle (clic droit)");
                    yield return new WaitForSecondsRealtime(0.6f);
                }
                if (!_noted)
                {
                    Screen.DebugOpenCarnet();
                    yield return new WaitForSecondsRealtime(0.6f);
                    RectTransform card = Find("Épingler " + other.name);
                    if (card != null)
                    {
                        yield return ClickScreen(ScreenOf(card));
                        Count(_clicked, "note « écarté » (clic gauche)");
                        yield return new WaitForSecondsRealtime(0.6f);
                        yield return Shot("invite_tableau.png");
                    }
                    _noted = true;
                    Screen.DebugClosePopup();
                    yield return new WaitForSecondsRealtime(0.3f);
                }
            }
            // la page de droite à l'encre (082ee73) : la rose survolée puis votée, l'élection et mon vote, une annonce cochée ; le combat final fusionné
            if (f.grid != null && f.grid.on)
            {
                if (f.phase == (int)F.FlowPhase.Election && _inkElect != f.grid.floor)
                {
                    _inkElect = f.grid.floor;
                    yield return new WaitForSecondsRealtime(1.5f);
                    yield return Shot("invite_election_" + f.grid.floor + ".png");
                }
                if (f.phase == (int)F.FlowPhase.Election && _inkElectVote != f.grid.floor && Screen.DebugGridElectRing >= 0)
                {
                    _inkElectVote = f.grid.floor;
                    yield return new WaitForSecondsRealtime(0.6f);
                    yield return Shot("invite_election_mon_vote_" + f.grid.floor + ".png");
                    Log("élection à l'encre : rond rouge autour du siège " + Screen.DebugGridElectRing);
                }
                if (f.phase == (int)F.FlowPhase.GrandMap && Screen.DebugGridRose && _inkRose != f.grid.totalSteps)
                {
                    _inkRose = f.grid.totalSteps;
                    yield return new WaitForSecondsRealtime(1.0f);
                    yield return Shot("invite_rose_" + f.grid.totalSteps + ".png"); // une branche raturée apparaît quand une direction sort de la carte
                    if (!_inkHover)
                    {
                        for (int d = 0; d < 4 && !_inkHover; d++)
                        {
                            Vector2 p = Screen.DebugTargetStage("grid:dir" + d);
                            if (p.x < -900f) continue;
                            SendAt(Screen.DebugStageToScreen(p), false, false);
                            yield return new WaitForSecondsRealtime(0.5f);
                            yield return Shot("invite_rose_survol.png");
                            _inkHover = true;
                        }
                    }
                }
                if (f.phase == (int)F.FlowPhase.GrandMap && Screen.DebugGridRose && !_inkVoted && v.playerId < f.grid.votes.Count && f.grid.votes[v.playerId] >= 0)
                {
                    _inkVoted = true;
                    yield return new WaitForSecondsRealtime(0.8f);
                    yield return Shot("invite_rose_vote.png");
                }
                if (f.phase == (int)F.FlowPhase.GrandMap && !_inkAnn)
                {
                    Vector2 ann = Screen.DebugTargetStage("grid:ann0");
                    if (ann.x > -900f)
                    {
                        _inkAnn = true;
                        yield return ClickStage(ann);
                        yield return new WaitForSecondsRealtime(0.6f);
                        yield return Shot("invite_annonce_cochee.png");
                        yield return ClickStage(ann); // décochée
                        Count(_clicked, "annonce cochée puis décochée");
                    }
                }
            }
            if (v.phase == "Combat" && !v.over && f.combat != null && f.combat.final && Screen.DebugFusedSheet.Length > 0 && _fusedShots < 6 && !FilmPlayer.Playing)
            {
                yield return new WaitForSecondsRealtime(2.5f);
                yield return Shot("invite_final_" + _fusedShots + ".png");
                Log("combat final : Melchisédech fusionné, planche « " + Screen.DebugFusedSheet + " »");
                _fusedShots++;
            }
            // la grande carte : un trait de feutre à la souris par étage (clic maintenu), et une fois dans la partie le clic droit qui l'efface
            if (f.grid != null && f.grid.on && (f.phase == (int)F.FlowPhase.GrandMap || f.phase == (int)F.FlowPhase.Election) && _feltFloor != f.grid.floor)
            {
                int mine0 = f.grid.strokes.Count(s => s.player == v.playerId);
                if (mine0 == 0)
                {
                    yield return DragStage(new Vector2(140f, 262f), new Vector2(300f, 420f), new Vector2(140f, 580f));
                    float until = Time.time + 3f;
                    while (Time.time < until && View().flow.grid.strokes.Count(s => s.player == v.playerId) == 0) yield return null;
                    int mine1 = View().flow.grid.strokes.Count(s => s.player == v.playerId);
                    Log("feutre (étage " + (f.grid.floor + 1) + ") : trait tracé à la souris " + (mine1 > 0 ? "reçu par l'hôte" : "SANS EFFET") + " (" + mine1 + " à moi, " + View().flow.grid.strokes.Count + " en tout)");
                    if (mine1 > 0) Count(_clicked, "trait de feutre"); else Count(_robot, "trait de feutre (sans effet)");
                    if (mine1 > 0 && !_feltErased)
                    {
                        _feltErased = true;
                        yield return new WaitForSecondsRealtime(1.5f);
                        yield return Shot("invite_feutre.png");
                        yield return ClickStage(new Vector2(140f, 900f), true);
                        until = Time.time + 3f;
                        while (Time.time < until && View().flow.grid.strokes.Count(s => s.player == v.playerId) == mine1) yield return null;
                        int mine2 = View().flow.grid.strokes.Count(s => s.player == v.playerId);
                        Log("feutre : clic droit " + (mine2 < mine1 ? "efface mon dernier trait" : "SANS EFFET") + " (" + mine1 + " → " + mine2 + ")");
                        if (mine2 < mine1) Count(_clicked, "clic droit efface"); else Count(_robot, "clic droit (sans effet)");
                        yield return DragStage(new Vector2(140f, 262f), new Vector2(300f, 420f), new Vector2(140f, 580f));
                        yield return new WaitForSecondsRealtime(1f);
                    }
                }
                _feltFloor = f.grid.floor;
            }
        }

        private int _feltFloor = -1;
        private int _inkElect = -1, _inkElectVote = -1, _inkRose = -99, _fusedShots;
        private bool _inkHover, _inkVoted, _inkAnn;
        private bool _feltErased;

        /// <summary>Un trait à la souris, bouton gauche maintenu, en passant par ces points de la scène 1920 × 1080.</summary>
        private IEnumerator DragStage(params Vector2[] pts)
        {
            SendAt(Screen.DebugStageToScreen(pts[0]), false, false); yield return null; yield return null;
            SendAt(Screen.DebugStageToScreen(pts[0]), true, false); yield return null; yield return null;
            for (int i = 1; i < pts.Length; i++)
                for (int k = 1; k <= 12; k++)
                {
                    SendAt(Screen.DebugStageToScreen(Vector2.Lerp(pts[i - 1], pts[i], k / 12f)), true, false);
                    yield return null; yield return null;
                }
            SendAt(Screen.DebugStageToScreen(pts[pts.Length - 1]), false, false); yield return null; yield return null; yield return null;
            SendAt(new Vector2(-50f, -50f), false, false); yield return null;
        }

        private bool _retry;
        private int _waitedFlying;
        private int _lastSlot = -1;
        private static string HandSig(PlayerView pv) => pv == null ? "" : pv.hand.Count + "|" + string.Join(",", pv.hand.Select(c => c.cardId));

        private IEnumerator Perform(PlayerView v, F.FlowIntent fi)
        {
            F.FlowView f = v.flow;
            var kind = fi.Kind;
            string what = kind.ToString();
            string label = ""; bool clicked = false;
            int before = ViewVersion();
            string handBefore = HandSig(View());
            switch (kind)
            {
                case FK.PlayCard:
                    {
                        int slot = Screen.DebugHandSlotOf(fi.a); _lastSlot = slot;
                        if (slot < 0 || fi.c >= 0) break;
                        // une carte qui vole encore (pioche, main qui se resserre) n'est pas encore à sa place : un joueur attend qu'elle se pose
                        float settle = Time.time + 2f;
                        while (Time.time < settle && (Screen.DebugHandPosNow(slot) - Screen.DebugHandPos(slot)).magnitude > 6f) yield return null;
                        if (Time.time > settle - 1.8f) _waitedFlying++;
                        { Vector2 hp = Screen.DebugHandPos(slot); yield return ClickStage(new Vector2(hp.x, Mathf.Min(hp.y, 1040f))); } // la partie visible de la carte, comme un joueur
                        yield return new WaitForSecondsRealtime(0.25f);
                        if (fi.b >= 0)
                        {
                            Vector2 u = Screen.DebugUnitPos(fi.b);
                            if (u.x < -900f) { Screen.DebugCancelAim(); break; }
                            yield return ClickStage(u);
                        }
                        label = "carte jouée"; clicked = true;
                        break;
                    }
                case FK.EndTurn:
                    yield return ClickStage(new Vector2(1715f, 890f));
                    label = "fin du tour"; clicked = true;
                    break;
                case FK.VotePath:
                    {
                        if (f.map == null || fi.a < 0 || fi.a >= f.map.options.Count) break;
                        F.NodeV n = f.map.nodes.FirstOrDefault(x => x.id == f.map.options[fi.a]);
                        if (n == null || (n.x == 0f && n.y == 0f)) break;
                        yield return ClickStage(new Vector2(n.x, n.y));
                        label = "vote du chemin"; clicked = true;
                        break;
                    }
                case FK.PickRelic:
                    {
                        F.EventV e = f.evt;
                        if (e == null || e.relics.Count == 0 || fi.a < 0) break;
                        int cnt = e.relics.Count;
                        float x = 960f + (fi.a - (cnt - 1) * 0.5f) * Mathf.Min(380f, 1500f / Mathf.Max(1, cnt));
                        yield return ClickStage(new Vector2(x, 400f));
                        label = e.stage == 3 ? "insigne" : "relique du coffre"; clicked = true;
                        break;
                    }
                case FK.Accuse:
                    {
                        if (fi.a < 0 || !Screen.DebugVoteCards.TryGetValue(fi.a, out Vector2 p)) break;
                        yield return ClickStage(p);
                        label = "vote du tribunal"; clicked = true;
                        break;
                    }
                case FK.TakeReward:
                    {
                        // « Le Tri » : le paquet pris demande de choisir les cartes qui sortent ; l'invité du test laisse le jeu choisir
                        if (Screen.DebugTriOpen)
                        {
                            Vector2 q = Screen.DebugTargetStage("tri:jeu");
                            if (q.x < -900f) break;
                            yield return ClickStage(q);
                            label = "Tri : le jeu choisit"; clicked = true;
                            break;
                        }
                        Vector2 p = Screen.DebugTargetStage("reward:" + fi.a);
                        if (p.x < -900f && Screen.DebugPvShown)
                        {
                            // la feuille de Victoire est encore devant les paquets : un joueur clique la flèche « suite » en bas à droite
                            yield return ClickStage(new Vector2(1835f, 950f));
                            Count(_clicked, "Victoire : suite");
                            float w = Time.time + 2.5f;
                            while (Time.time < w && Screen.DebugTargetStage("reward:" + fi.a).x < -900f) yield return null;
                            yield return new WaitForSecondsRealtime(0.6f);
                            p = Screen.DebugTargetStage("reward:" + fi.a);
                        }
                        if (p.x < -900f) break;
                        yield return ClickStage(p);
                        label = "souvenir choisi"; clicked = true;
                        break;
                    }
                case FK.Coup:
                    {
                        // un sabotage se fait en deux clics : le choisir, puis montrer la direction de la case voisine
                        if (Screen.DebugGridCoupPick != fi.a)
                        {
                            Vector2 p0 = Screen.DebugTargetStage("grid:coup" + fi.a);
                            if (p0.x < -900f) break;
                            yield return ClickStage(p0);
                            yield return null; yield return null; yield return null;
                        }
                        if (fi.a == 3) { label = "Troubler la boule"; clicked = true; break; }   // la boule se trouble d'un seul clic, sans case à montrer
                        Vector2 p1 = Screen.DebugTargetStage("grid:sab" + fi.b);
                        if (p1.x < -900f) break;
                        yield return ClickStage(p1);
                        label = "sabotage " + fi.a + " vers la direction " + fi.b; clicked = true;
                        break;
                    }
                case FK.MapMove:
                case FK.Elect:
                case FK.Announce:
                case FK.PlaceVote:
                case FK.MapAck:
                    {
                        // la grande carte : chaque geste du robot a son bouton (UI/CombatScreen.Grid.cs)
                        string gk = fi.Kind == FK.MapMove ? "grid:dir" + fi.a : fi.Kind == FK.Elect ? "grid:elect" + fi.a : fi.Kind == FK.Announce ? "grid:say" + fi.a
                            : fi.Kind == FK.PlaceVote ? "grid:opt" + fi.a : v.flow.grid != null && v.flow.grid.ballReady ? "grid:ball" : "grid:ack";   // le Chef clique la boule de voyance
                        Vector2 p = Screen.DebugTargetStage(gk);
                        if (p.x < -900f) break;
                        yield return ClickStage(p);
                        label = "grande carte (" + gk + ")"; clicked = true;
                        break;
                    }
                case FK.Bag:
                    {
                        Vector2 p = Screen.DebugTargetStage("bag:" + fi.a);
                        if (p.x < -900f) break;
                        yield return ClickStage(p);
                        label = "bagage choisi"; clicked = true;
                        break;
                    }
                case FK.VoteEvent:
                    {
                        Vector2 p = Screen.DebugTargetStage("event:" + fi.a);
                        if (p.x < -900f && !Screen.DebugVoteCards.TryGetValue(fi.a >= 0 ? fi.a : -1, out p)) break;
                        yield return ClickStage(p);
                        label = "vote d'événement"; clicked = true;
                        break;
                    }
                case FK.UseFiole:
                    {
                        Vector2 p = Screen.DebugFiolePos(fi.a);
                        if (p.x < 0f) break;
                        yield return ClickStage(p);
                        yield return new WaitForSecondsRealtime(0.3f);
                        if (fi.b >= 0)
                        {
                            Vector2 u = Screen.DebugUnitPos(fi.b);
                            if (u.x < -900f) break;
                            yield return ClickStage(u);
                        }
                        label = "fiole"; clicked = true;
                        break;
                    }
                case FK.Council:
                    {
                        // le Conseil : « vu » au Bilan, une carte de héros (ou la fente) aux votes ; la Réquisition du Chef est laissée au robot
                        int st = f.council.stage;
                        if (st == 0)
                        {
                            if (!Screen.DebugCouncilSpots.TryGetValue("vu", out Vector2 vu)) break;
                            yield return ClickStage(vu);
                            label = "conseil : vu"; clicked = true;
                        }
                        else if (st == 1 || st == 2 || st == 4)
                        {
                            Vector2 spot;
                            if (fi.a == -1) spot = Screen.DebugBlankSlot;
                            else if (!Screen.DebugVoteCards.TryGetValue(fi.a, out spot)) break;
                            yield return ClickStage(spot);
                            label = "conseil : vote"; clicked = true;
                        }
                        break;
                    }
                case FK.VigilAsk:
                    {
                        if (fi.a != 0) break;
                        int k = f.reports.FindIndex(r => r.number == fi.b);
                        if (k < 0 || k >= 7) break;
                        yield return ClickStage(new Vector2(330f + k * 78f, 966f));
                        label = "veillée : une piste de plus"; clicked = true;
                        break;
                    }
            }
            if (clicked)
            {
                // le clic a-t-il porté ? l'hôte renvoie une vue neuve, même après un refus : pour une carte, elle doit avoir quitté la main
                bool Took() { if (ViewVersion() == before) return false; if (fi.Kind != FK.PlayCard) return true; return HandSig(View()) != handBefore; }
                float until = Time.time + 3f;
                while (!Took() && Time.time < until) yield return null;
                if (Took()) { Count(_clicked, label); Log("clic : " + label); yield break; }
                Screen.DebugCancelAim();
                if (!_retry)
                {
                    // l'écran était peut-être encore occupé (pioche, animation) : un joueur recliquerait une fois
                    _retry = true;
                    yield return new WaitForSecondsRealtime(1.2f);
                    PlayerView again = View();
                    if (again != null && again.hasFlow && again.flow != null && !Took()) { yield return Perform(again, fi); _retry = false; yield break; }
                    _retry = false;
                    if (Took()) { Count(_clicked, label); yield break; }
                }
                Log("clic sans effet : " + label + " (" + what + " a=" + fi.a + " b=" + fi.b + ")" + (label == "carte jouée" ? " ; main de " + Screen.DebugHandCount + " cartes, rang " + _lastSlot + ", survol " + Screen.DebugHoverSlot + " ; " + Screen.DebugCardState(fi.a) : "") + " ; le robot le fait");
                Screen.DebugCancelAim();
                what += " (clic sans effet)";
            }
            // pas de geste connu pour cet écran : le robot le fait, par le même chemin réseau
            Count(_robot, what);
            Log("robot : " + what);
            Fallback(fi);
        }
    }
}
