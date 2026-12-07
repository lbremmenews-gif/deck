using System.Collections;
using System.IO;
using System.Linq;
using Deck.Authority;
using UnityEngine;

namespace Deck.UI
{
    /// <summary>
    /// Vérification en Play de l'écran de combat : avec « -deck-shots dossier », le jeu joue une courte séquence réelle
    /// (cartes jouées par l'écran, robots pour avancer) et enregistre le rendu de la caméra du jeu, rien d'autre :
    /// unity_1 loyal (carte jouée en cours d'animation), unity_2 traître (onglet des pouvoirs), unity_3 survol et visée,
    /// unity_4 butin, unity_5 carte du chapitre, unity_6 entracte de l'ange aux yeux. Puis il quitte.
    /// </summary>
    public sealed class PlayShots : MonoBehaviour
    {
        public static string DirFromArgs()
        {
            string[] a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-deck-shots") return a[i + 1];
            return null;
        }

        /// <summary>« -deck-short » : captures sur la partie courte (2 chapitres).</summary>
        public static bool FullFromArgs() => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-deck-short") < 0;

        private LocalGameController _c;
        private string _dir;

        public void Run(LocalGameController controller, string dir)
        {
            _c = controller;
            _dir = dir;
            StartCoroutine(Sequence());
        }

        private IEnumerator Sequence()
        {
            Directory.CreateDirectory(_dir);
            yield return new WaitForSecondsRealtime(1.5f);
            _c.Ui.SkipCinematic();
            yield return FullGame();
        }

        private void Calm()
        {
            _c.Ui.SkipCinematic();
            if (_c.Ui.Entracte != null) _c.Ui.Entracte.Skip();
            _c.Ui.Combat?.DebugDismissNotice();
            _c.Ui.Combat?.DebugClear();
        }

        private IEnumerator Settle(float t = 1.2f)
        {
            Calm();
            yield return new WaitForSecondsRealtime(0.3f);
            Calm();
            yield return new WaitForSecondsRealtime(t);
            Calm();
        }

        /// <summary>
        /// Partie complète, jouée par les robots, avec une capture de la caméra du jeu à chaque écran :
        /// carte du chapitre (les autres ont levé la main), combat, événement voté, Carole Hotel, tribunal,
        /// combat final vu par le possédé (puis par un héros), écran de fin.
        /// </summary>
        private IEnumerator FullGame()
        {
            ArcanaAuthority auth = _c.Authority;
            foreach (int p in auth.Players) _c.Ui.MarkRevealSeen(p);
            int possessed = auth.Players.First(p => auth.IsPossessed(p));
            int loyal = auth.Players.First(p => p != possessed);
            Debug.Log("[SHOTS] partie " + (_c.fullGame ? "complète" : "courte") + ", possédé au départ : siège " + possessed);

            if (_c.AdvanceUntil(loyal, x => x.phase == "PathChoice" && x.pathPending))
            {
                _c.StepOthers(loyal);
                yield return Settle();
                yield return Shot("carte.png");
            }
            else Debug.LogWarning("[SHOTS] carte non atteinte");

            if (_c.AdvanceUntil(loyal, x => x.phase == "Combat" && !x.over && x.hand.Count > 0 && !x.endedTurn))
            {
                yield return Settle(4f);
                CombatScreen screen = _c.Ui.Combat;
                screen.DebugHover(screen.HandShown.Count / 2);
                yield return new WaitForSecondsRealtime(0.5f);
                yield return Shot("combat.png");
                screen.DebugClear();
            }
            else Debug.LogWarning("[SHOTS] combat non atteint");

            if (_c.AdvanceUntil(loyal, x => x.phase == "Event" && x.eventPending && x.flow.evt.stage == 0))
            {
                _c.StepOthers(loyal);
                yield return Settle();
                Debug.Log("[SHOTS] événement : " + auth.ViewFor(loyal).flow.evt.title + " (mode " + auth.ViewFor(loyal).flow.evt.mode + ", vocal " + auth.ViewFor(loyal).flow.evt.vocal + ")");
                yield return Shot("evenement.png");
            }
            else Debug.LogWarning("[SHOTS] événement non atteint");

            if (_c.AdvanceUntil(loyal, x => x.phase == "Camp" && x.campPending))
            {
                yield return Settle();
                yield return Shot("carole_hotel.png");
            }
            else Debug.LogWarning("[SHOTS] Carole Hotel non atteint");

            if (_c.AdvanceUntil(loyal, x => x.phase == "Vote" && x.votePending))
            {
                yield return Settle();
                yield return Shot("tribunal.png");
            }
            else Debug.LogWarning("[SHOTS] tribunal non atteint");

            yield return FinalShots(auth);

            if (_c.AdvanceUntil(loyal, x => x.over, 200000))
            {
                yield return Settle();
                Debug.Log("[SHOTS] fin : " + auth.ViewFor(loyal).flow.over.title);
                yield return Shot("fin.png");
            }
            else Debug.LogWarning("[SHOTS] fin non atteinte");

            // Si les Restes sont tombés avant la fin, on rejoue d'autres parties (robots) jusqu'au combat final.
            for (int s = 8; s < 40 && !_finalShot; s++)
            {
                _c.NewGame(s);
                Calm();
                foreach (int p in _c.Authority.Players) _c.Ui.MarkRevealSeen(p);
                yield return null;
                yield return FinalShots(_c.Authority);
            }
            Debug.Log("[SHOTS] terminé");
            Application.Quit(0);
        }

        private bool _finalShot;

        private IEnumerator FinalShots(ArcanaAuthority auth)
        {
            if (_finalShot) yield break;
            if (!_c.AdvanceUntil(0, x => x.phase == "Combat" && x.flow.combat.final, 200000)) { Debug.LogWarning("[SHOTS] combat final non atteint (graine " + _c.seed + ")"); yield break; }
            int boss = auth.ViewFor(0).flow.combat.bossPlayer;
            Debug.Log("[SHOTS] combat final, Melchisédech tenu par le siège " + boss + " (graine " + _c.seed + ")");
            if (boss < 0 || !_c.AdvanceUntil(boss, x => x.phase == "Combat" && x.flow.combat.final && x.flow.combat.iAmBoss && x.flow.combat.announcing))
            { Debug.LogWarning("[SHOTS] annonce de Melchisédech non atteinte"); yield break; }
            yield return Settle(6f);
            yield return Shot("final_possede.png");
            int hero = auth.Players.First(p => p != boss);
            _c.SelectSeat(hero);
            yield return Settle(3f);
            yield return Shot("final_heros.png");
            _finalShot = true;
        }

        /// <summary>L'ancienne séquence de l'écran de combat (moteur prototype), gardée pour mémoire.</summary>
        private IEnumerator OldSequence()
        {
            Directory.CreateDirectory(_dir);
            yield return new WaitForSecondsRealtime(1.5f);
            Debug.Log("[SHOTS] cinématique en cours : " + _c.Ui.CinematicPlaying);
            yield return new WaitForSecondsRealtime(2.5f);
            _c.Ui.SkipCinematic();
            ArcanaAuthority auth = _c.Authority;
            int traitor = auth.Players.First(p => auth.IsPossessed(p));
            int loyal = auth.Players.First(p => p != traitor);
            foreach (int p in auth.Players) _c.Ui.MarkRevealSeen(p);
            CombatScreen screen = _c.Ui.Combat;
            if (screen == null) { Debug.LogError("[SHOTS] pas d'écran de combat"); Application.Quit(2); yield break; }

            // 3. Loyal : survol et visée en cours (avant de jouer quoi que ce soit).
            _c.SelectSeat(loyal);
            yield return new WaitForSecondsRealtime(1.4f);
            PlayerView v = auth.ViewFor(loyal);
            int aim = screen.FirstTargetedCard();
            if (aim >= 0 && v.monsters.Count > 0)
            {
                Vector2 c = screen.UnitCenter(v.monsters[v.monsters.Count - 1].id);
                screen.DebugAim(aim, c + new Vector2(-20, 40));
            }
            else screen.DebugHover(screen.HandShown.Count / 2);
            Debug.Log("[SHOTS] visée avec la carte " + aim);
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Shot("unity_3.png");
            screen.DebugClear();
            yield return new WaitForSecondsRealtime(0.5f);

            // 1. Loyal : une carte d'attaque jouée par l'écran, capturée pendant le coup.
            var hand = screen.HandShown;
            int idx = -1, target = -1;
            for (int i = 0; i < hand.Count; i++)
                if (hand[i].playable && hand[i].targetKind == 1 && hand[i].validTargets.Count > 0) { idx = i; target = hand[i].validTargets[0]; break; }
            if (idx < 0) for (int i = 0; i < hand.Count; i++) if (hand[i].playable) { idx = i; target = hand[i].validTargets.Count > 0 ? hand[i].validTargets[0] : -1; break; }
            Debug.Log("[SHOTS] carte jouée : " + (idx >= 0 ? hand[idx].name : "aucune"));
            if (idx >= 0) screen.DebugPlay(idx, target);
            yield return new WaitForSecondsRealtime(1.0f);
            yield return Shot("unity_1.png");
            yield return new WaitForSecondsRealtime(2.5f);

            // 2. Traître : l'onglet des pouvoirs maudits.
            _c.SelectSeat(traitor);
            yield return new WaitForSecondsRealtime(1.4f);
            yield return Shot("unity_2.png");

            // 4. Butin, carte du milieu survolée.
            if (_c.AdvanceUntil(loyal, x => x.phase == "Reward" && x.rewardPending))
            {
                yield return new WaitForSecondsRealtime(0.8f);
                screen.SimulatedPointer = new Vector2(960, 560);
                yield return new WaitForSecondsRealtime(0.6f);
                yield return Shot("unity_4.png");
                screen.SimulatedPointer = null;
            }
            else Debug.LogWarning("[SHOTS] butin non atteint");
            // 5. Carte du chapitre.
            if (_c.AdvanceUntil(loyal, x => (x.phase == "PathChoice" && x.pathPending)))
            {
                yield return new WaitForSecondsRealtime(1.0f);
                yield return Shot("unity_5.png");
            }
            else Debug.LogWarning("[SHOTS] carte du chapitre non atteinte");
            // 6. Entracte avant le combat suivant : l'ange aux yeux.
            if (_c.AdvanceUntil(loyal, x => x.phase == "Combat" && !x.over))
            {
                Debug.Log("[SHOTS] entracte à l'écran : " + _c.Ui.EntractePlaying);
                yield return new WaitForSecondsRealtime(3.4f);
                yield return Shot("unity_6.png");
                yield return new WaitForSecondsRealtime(2.6f);
                Debug.Log("[SHOTS] entracte fini : " + !_c.Ui.EntractePlaying);
            }
            else Debug.LogWarning("[SHOTS] combat suivant non atteint");
            Debug.Log("[SHOTS] terminé");
            Application.Quit(0);
        }

        /// <summary>Rendu de la caméra du jeu seule, en 1920 × 1080 (jamais l'écran du PC).</summary>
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
            string file = Path.Combine(_dir, name);
            File.WriteAllBytes(file, tex.EncodeToPNG());
            Destroy(rt);
            Destroy(tex);
            Canvas.ForceUpdateCanvases();
            Debug.Log("[SHOTS] " + file);
        }
    }
}
