using System.Collections;
using System.IO;
using System.Linq;
using Deck.Authority;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Deck.UI
{
    /// <summary>
    /// Regarder un vrai combat : « -deck-watch dossier ». La partie part comme depuis l'écran d'accueil (partie complète, robots,
    /// rythme des robots normal), on va jusqu'au premier combat, puis on joue à la souris comme un joueur pendant trois manches :
    /// une carte, une deuxième carte cliquée pendant que les robots jouent (part-elle tout de suite ?), une carte tenue en visée
    /// 3 s pendant que les robots jouent, puis fin du tour. Le journal note, manche par manche, les actions d'alliés montrées,
    /// les coups d'anges montrés, la durée du tour des robots, et chaque lot reçu par l'écran ([LOT]). Captures dans le dossier.
    /// </summary>
    public sealed class WatchTest : MonoBehaviour
    {
        private LocalGameController _c;
        private string _dir;
        private Mouse _mouse;

        public static string DirFromArgs()
        {
            string[] a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-deck-watch") return a[i + 1];
            return null;
        }

        public void Run(LocalGameController c, string dir)
        {
            _c = c;
            _dir = dir;
            Directory.CreateDirectory(_dir);
            CombatScreen.LogBatches = true;
            StartCoroutine(Loop());
        }

        private CombatScreen Screen => _c.Ui.Combat;
        private PlayerView View(int seat) => _c.Authority.ViewFor(seat);
        private static void Log(string s) => Debug.Log("[REGARD] " + s);

        private void SendMouse(Vector2 stage, bool left)
        {
            var st = new MouseState { position = Screen.DebugStageToScreen(stage) };
            if (left) st = st.WithButton(MouseButton.Left, true);
            InputSystem.QueueStateEvent(_mouse, st);
        }

        private IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }
        private IEnumerator Move(Vector2 p) { SendMouse(p, false); yield return Frames(3); }
        private IEnumerator Click(Vector2 p)
        {
            SendMouse(p, false); yield return Frames(3);
            SendMouse(p, true); yield return Frames(3);
            SendMouse(p, false); yield return Frames(4);
        }

        private void Settle()
        {
            _c.Ui.SkipCinematic();
            if (_c.Ui.Entracte != null) _c.Ui.Entracte.Skip();
            Screen?.DebugDismissNotice();
        }

        private bool InCombat(int me) { var v = View(me); return v.phase == "Combat" && !v.over; }

        /// <summary>Une carte jouable qui vise un ange, et sa place dans ma main à l'écran.</summary>
        private bool PickCard(int me, out int slot, out int target)
        {
            slot = -1; target = -1;
            var cb = View(me).flow?.combat;
            if (cb == null) return false;
            var foe = cb.foes.FirstOrDefault(f => f.alive);
            if (foe == null) return false;
            foreach (var c in cb.hand)
            {
                if (!c.playable || c.aim != 1 || c.pick != 0) continue;
                int s = Screen.DebugHandSlotOf(c.index);
                if (s < 0) continue;
                slot = s; target = foe.id; _pickName = c.name;
                return true;
            }
            return false;
        }

        private string _pickName = "";

        /// <summary>Clique une carte de ma main comme un joueur : on attend qu'elle soit posée, on clique sa partie visible.</summary>
        private IEnumerator ClickCard(int slot)
        {
            float settle = Time.unscaledTime + 2f;
            while (Time.unscaledTime < settle && (Screen.DebugHandPosNow(slot) - Screen.DebugHandPos(slot)).magnitude > 6f) yield return null;
            Vector2 hp = Screen.DebugHandPos(slot);
            yield return Click(new Vector2(hp.x, Mathf.Min(hp.y, 1040f)));
        }

        private string HitsAt(Vector2 stage)
        {
            var es = UnityEngine.EventSystems.EventSystem.current;
            if (es == null) return "pas d'EventSystem";
            var data = new UnityEngine.EventSystems.PointerEventData(es) { position = Screen.DebugStageToScreen(stage) };
            var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
            es.RaycastAll(data, hits);
            return string.Join(" > ", hits.Take(4).Select(h => (h.gameObject.transform.parent != null ? h.gameObject.transform.parent.name + "/" : "") + h.gameObject.name));
        }

        // Le tour des robots, mesuré à part : de ma fin du tour au changement de manche.
        private IEnumerator WatchRounds(int me)
        {
            int round = -1; bool ended = false; float endAt = 0f; int steps0 = 0;
            while (true)
            {
                var v = View(me);
                if (v.phase == "Combat" && !v.over)
                {
                    if (v.round != round)
                    {
                        if (ended && round >= 0)
                            Log("tour des robots, manche " + round + " : " + (LocalGameController.DebugLastPacedAt - endAt).ToString("0.0") + " s de gestes après ma fin du tour (" + (LocalGameController.DebugPacedSteps - steps0) + " gestes), manche finie " + (Time.unscaledTime - endAt).ToString("0.0") + " s après");
                        round = v.round; ended = false;
                    }
                    if (!ended && v.endedTurn) { ended = true; endAt = Time.unscaledTime; steps0 = LocalGameController.DebugPacedSteps; LocalGameController.DebugLastPacedAt = endAt; }
                }
                yield return null;
            }
        }

        private IEnumerator Loop()
        {
            yield return new WaitForSecondsRealtime(2.5f);
            _mouse = Mouse.current ?? InputSystem.AddDevice<Mouse>();
            int me = _c.Seat;
            foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
            Screen.DebugCloseMemory(); Screen.DebugDismissNotice(); Settle();
            Log("rythme des robots " + LocalGameController.BotPace.ToString("0.00") + " s, partie " + (_c.fullGame ? "complète" : "courte") + ", robots " + _c.botsForOtherSeats);
            if (!_c.AdvanceUntil(me, v => v.phase == "Combat" && !v.over && v.hand.Count > 0 && !v.endedTurn))
            {
                Log("ÉCHEC : pas de combat");
                Application.Quit();
                yield break;
            }
            yield return new WaitForSecondsRealtime(2.5f);
            Settle(); Screen.DebugCloseMemory(); Screen.DebugDismissNotice();
            StartCoroutine(WatchRounds(me));
            yield return new WaitForSecondsRealtime(1f);
            Settle();
            for (int r = 1; r <= 3 && InCombat(me); r++)
            {
                int round0 = View(me).round;
                Screen.DebugAllyActs = 0; Screen.DebugAngelActs = 0;
                LocalGameController.DebugPacedSteps = 0;
                // 1. Une première carte : les robots commencent à jouer, un geste à la fois.
                if (PickCard(me, out int s1, out int t1))
                {
                    yield return ClickCard(s1); Log("manche " + r + " : clic sur « " + _pickName + " », visée " + Screen.DebugAimingCard);
                    yield return new WaitForSecondsRealtime(0.25f);
                    if (Screen.DebugAimingCard) yield return Click(Screen.DebugUnitPos(t1));
                }
                for (int k = 1; k <= 3; k++) { yield return new WaitForSecondsRealtime(0.6f); yield return Shot("unity_regard_m" + r + "_allies_" + k + ".png"); }
                // 2. Une carte cliquée pendant que les robots jouent : part-elle tout de suite ?
                if (InCombat(me) && !View(me).endedTurn && PickCard(me, out int s2, out int t2))
                {
                    int robotsBusy = LocalGameController.DebugPacedSteps;
                    float busy = Screen.AnimBusy;
                    yield return ClickCard(s2); Log("manche " + r + " : clic sur « " + _pickName + " », visée " + Screen.DebugAimingCard);
                    yield return new WaitForSecondsRealtime(0.2f);
                    float t0 = Time.unscaledTime;
                    Screen.DebugMyActAt = -10f;
                    if (Screen.DebugAimingCard) yield return Click(Screen.DebugUnitPos(t2));
                    while (Screen.DebugMyActAt < t0 && Time.unscaledTime - t0 < 5f) yield return null;
                    float delay = Screen.DebugMyActAt >= t0 ? Screen.DebugMyActAt - t0 : -1f;
                    Log("manche " + r + " : ma carte cliquée pendant que les robots jouent (" + robotsBusy + " gestes faits, " + busy.ToString("0.0") + " s d'animation en attente) part " + (delay < 0 ? "JAMAIS (5 s)" : "après " + delay.ToString("0.00") + " s"));
                }
                // 3. Une carte tenue en visée 3 s pendant que les robots jouent.
                if (InCombat(me) && !View(me).endedTurn && PickCard(me, out int s3, out int t3))
                {
                    int hand0 = View(me).hand.Count, steps0 = LocalGameController.DebugPacedSteps;
                    yield return ClickCard(s3); Log("manche " + r + " : clic sur « " + _pickName + " », visée " + Screen.DebugAimingCard);
                    yield return new WaitForSecondsRealtime(0.2f);
                    bool aimed = Screen.DebugAimingCard;
                    Vector2 hold = Vector2.Lerp(new Vector2(960f, 700f), Screen.DebugUnitPos(t3), 0.5f);
                    yield return Move(hold);
                    int lost = 0, frames = 0;
                    float h0 = Time.unscaledTime;
                    bool shot = false;
                    while (Time.unscaledTime - h0 < 3f)
                    {
                        frames++;
                        if (!Screen.DebugAimingCard) lost++;
                        if (!shot && Time.unscaledTime - h0 > 1.5f) { shot = true; yield return Shot("unity_regard_m" + r + "_visee.png"); }
                        yield return null;
                    }
                    bool still = Screen.DebugAimingCard;
                    int robots = LocalGameController.DebugPacedSteps - steps0;
                    { var foeNow = View(me).flow?.combat?.foes.FirstOrDefault(f => f.alive); yield return Click(Screen.DebugUnitPos(foeNow != null ? foeNow.id : t3)); }
                    yield return new WaitForSecondsRealtime(0.5f);
                    bool played = View(me).hand.Count < hand0;
                    Log("manche " + r + " : carte en visée 3 s pendant " + robots + " gestes de robots : visée prise " + aimed + ", toujours en visée au bout " + still + " (perdue " + lost + "/" + frames + " images), jouée au clic sur l'ange " + played);
                }
                // 4. Fin du tour : combien de temps les robots mettent-ils à finir ?
                yield return new WaitForSecondsRealtime(0.4f);
                if (InCombat(me) && View(me).round != round0) Log("manche " + r + " : mon tour s'est fini tout seul (plus d'énergie), la manche est déjà passée");
                else if (InCombat(me) && !View(me).endedTurn)
                {
                    Log("manche " + r + " : sous le bouton de fin du tour : " + HitsAt(new Vector2(1715f, 885f)));
                    yield return Click(new Vector2(1715f, 885f));
                    yield return new WaitForSecondsRealtime(0.3f);
                    if (!View(me).endedTurn) { Log("manche " + r + " : le bouton de fin du tour n'a pas répondu, fin par intention"); _c.Submit(PlayerIntent.Of(me, IntentKind.EndTurn)); }
                }
                float e0 = Time.unscaledTime;
                int stepsAtEnd = LocalGameController.DebugPacedSteps;
                LocalGameController.DebugLastPacedAt = e0;
                int k2 = 0;
                float nextShot = e0 + 0.7f;
                while (InCombat(me) && View(me).round == round0 && Time.unscaledTime - e0 < 40f)
                {
                    if (Time.unscaledTime >= nextShot && k2 < 6) { k2++; nextShot += 0.9f; yield return Shot("unity_regard_m" + r + "_fin_" + k2 + ".png"); }
                    yield return null;
                }
                float robotsTurn = LocalGameController.DebugLastPacedAt - e0;
                float roundEnd = Time.unscaledTime - e0;
                int angels0 = Screen.DebugAngelActs;
                // les anges frappent au changement de manche : on laisse l'écran les montrer
                float w0 = Time.unscaledTime;
                bool angelShot = false;
                while (Time.unscaledTime - w0 < 5f)
                {
                    if (!angelShot && Screen.DebugAngelActs > angels0) { angelShot = true; yield return new WaitForSecondsRealtime(0.6f); yield return Shot("unity_regard_m" + r + "_anges.png"); }
                    yield return null;
                }
                if (!angelShot) yield return Shot("unity_regard_m" + r + "_anges.png");
                Log("manche " + r + " : " + Screen.DebugAllyActs + " actions d'alliés montrées, " + Screen.DebugAngelActs + " suites de coups d'anges montrées, " + LocalGameController.DebugPacedSteps + " gestes de robots ("
                    + (LocalGameController.DebugPacedSteps - stepsAtEnd) + " après ma fin du tour) ; tour des robots après le mien " + robotsTurn.ToString("0.0") + " s, manche finie " + roundEnd.ToString("0.0") + " s après ma fin du tour");
                Settle();
                yield return new WaitForSecondsRealtime(0.5f);
            }
            Log("FIN");
            yield return new WaitForSecondsRealtime(1f);
            Application.Quit();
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
