// Les plans hors combat : grande carte, hôtel, machine à sous, fête foraine, événements, mini-jeux, tribunal, révélation, combat final.
using System; using System.Collections; using System.Collections.Generic; using System.Linq; using UnityEngine; using Deck.UI; using Deck.Authority; using Deck.Rules.Arcana; using Deck.Rules.Flow;
using PlayerView = Deck.Authority.PlayerView;
public static partial class Plans
{
    static PlayerView Vue(int s) => R.C.Authority.ViewFor(s);
    /// <summary>Une partie avancée par les robots (héros increvables) jusqu'à l'écran voulu ; le Crapaud est le possédé (siège 1).</summary>
    static IEnumerator Jusqua(string heros, Func<PlayerView, bool> stop, int max = 30000, int possede = 1, bool vite = true)
    {
        yield return R.Partie(Graine, heros, true, possede); R.Reglages(); bool ok = R.C.AdvanceUntil(R.Moi, v => { bool s = v.over || stop(v); if (!s) R.Immortels(vite); return s; }, max); if (!ok || Vue(R.Moi).over) Console.WriteLine("! écran non atteint (phase " + (Vue(R.Moi).hasFlow ? ((FlowPhase)Vue(R.Moi).flow.phase).ToString() : "?") + ", fini " + Vue(R.Moi).over + ")"); R.Accepte(); yield return 0.3f; R.Accepte();
    }
    static IEnumerator Filme(float sec) { Cadrage(); Film.Tourne = true; yield return sec; Film.Tourne = false; }
    /// <summary>La grande carte : la table vote sa direction.</summary>
    public static IEnumerator Carte()
    {
        int pas = (int)Film.N("pas-carte", 5); yield return Jusqua(Film.O("heros", "rat"), v => v.hasFlow && v.flow.phase == (int)FlowPhase.GrandMap && v.flow.grid.totalSteps >= pas); yield return 2f; R.Accepte(); yield return 0.5f; Console.WriteLine("directions : " + string.Join(",", Vue(R.Moi).flow.grid.dirs)); Cadrage(); Film.Tourne = true; yield return 0.5f; R.C.StepOthers(R.Moi); yield return 0.8f; int d = Vue(R.Moi).flow.grid.dirs.FirstOrDefault(); Vector2 p = R.E.DebugTargetStage("grid:dir" + d); Console.WriteLine("flèche " + d + " en " + p); if (p.x > -900) yield return R.Clique(p, 0.4f); yield return 4f; Film.Tourne = false;
    }
    public static IEnumerator Hotel()
    {
        yield return Jusqua(Film.O("heros", "rat"), v => v.hasFlow && v.flow.phase != (int)FlowPhase.Bag && v.phase != "Combat", 2000); R.G.ForceHotel(); foreach (var l in R.G.Run.Party) l.Gold = 200; R.C.SelectSeat(R.Moi == 0 ? 2 : 0); R.Rafraichis(); yield return 1.5f; R.Accepte(); yield return 1.5f; Cadrage(); Film.Tourne = true; yield return 1.2f; R.E.DebugHotel(1); yield return 1.2f; R.E.DebugHotel(2); yield return 1.2f; R.E.DebugHotel(3); yield return 1f; yield return R.Clique(new Vector2(Film.N("mx", 960), Film.N("my", 900)), 0.3f); yield return 5f; Film.Tourne = false;
    }
    public static IEnumerator Foire() { yield return Jusqua(Film.O("heros", "rat"), v => v.hasFlow && v.flow.phase != (int)FlowPhase.Bag && v.flow.phase != (int)FlowPhase.MapInfo && v.phase != "Combat", 2000); R.G.Fair.Fixed = (Film.O("stands") ?? "0,3,4,1").Split(',').Select(int.Parse).ToArray(); R.G.ForceFair(); R.Rafraichis(); yield return 1.5f; R.Accepte(); yield return 1f; yield return Filme(5f); }
    public static IEnumerator Evt()
    {
        yield return Jusqua(Film.O("heros", "rat"), v => v.hasFlow && v.flow.phase != (int)FlowPhase.Bag && v.phase != "Combat", 2000); R.C.botsForOtherSeats = false; if (Film.O("sain") == "1") R.G.Run.Catalog.Balance.BackroomsMishapPercent = 0; R.G.ForceEvent(Film.O("id", "jugement")); R.Rafraichis(); yield return 1.2f; R.Accepte(); yield return 0.6f;
        Vector2 ok = R.E.DebugTargetStage("silence:ok"); if (ok.x > -900 && Film.O("micros") == null) { yield return R.Clique(ok, 0.2f); yield return 0.8f; }
        yield return 0.6f + Film.N("debut", 0f); Cadrage(); Film.Tourne = true; yield return Film.N("avant", 1.5f); int vote = (int)Film.N("vote", -1);
        if (vote >= 0) { Vector2 p = R.E.DebugTargetStage(Film.O("sur", "event:") + vote); Console.WriteLine("réponse " + vote + " en " + p); if (p.x > -900) { yield return Film.Va(p.x, p.y, Film.N("geste", 0.35f)); yield return Film.N("hesite", 0.1f); yield return Film.Clic(); } yield return Film.N("pause", 0.6f); }
        if (Film.O("seul") == null) { R.C.StepOthers(R.Moi); yield return Film.N("apres", 1.5f); R.C.StepAll(); } yield return Film.N("fin", 3f); Film.Tourne = false;
    }
    /// <summary>Un mini-jeu en temps réel : PRÊT, le décompte, puis la souris de « Jouer » ; les robots tiennent les autres places.</summary>
    public static IEnumerator Live()
    {
        string id = Film.O("id", "zone51"); yield return Jusqua(Film.O("heros", "rat"), v => v.hasFlow && v.flow.phase != (int)FlowPhase.Bag && v.flow.phase != (int)FlowPhase.MapInfo && v.phase != "Combat", 2000); LocalGameController.LiveRealTime = true; R.E.DebugDismissNotice(); R.G.ForceLive(id); R.Rafraichis(); yield return 1f; R.Accepte(); yield return 0.5f; yield return R.Clique(R.E.DebugLiveReady, 0.2f); for (int i = 0; i < 400 && (R.G.LiveNow == null || R.G.LiveNow.T < 0.2f); i++) yield return 0.05f; Console.WriteLine("mini-jeu parti : " + (R.G.LiveNow != null));
        yield return Film.N("debut", 0f); Cadrage(); Film.Tourne = true; float fin = Film.T + Film.N("sec", 12); while (Film.T < fin && R.G.LiveNow != null) { JoueLive(id); yield return null; } Film.Tourne = false;
    }
    /// <summary>Un joueur honnête, image par image : seulement les jeux qui ont besoin de la souris pour être beaux.</summary>
    static void JoueLive(string id)
    {
        var v = R.E.DebugLiveView; if (v == null) return;
        if (Film.O("robot") == "1") { MainDuRobot(); return; }
        if (id == "zone51") Film.Pose(new Vector2(960, 760), !v.zone.light && !v.zone.warn); else if (id == "statue") Film.Pose(new Vector2(480, 540), (Film.T % 6f) < 4.5f); else if (id == "pape") { var p = R.G.LiveNow as LivePape; Film.Pose(new Vector2(960, 850), p != null && p.SlipSeat >= 0 && v.pape.cool <= 0f && (Film.T % 0.5f) < 0.25f); }
    }
    static System.Reflection.MethodInfo _main;
    /// <summary>Le robot du jeu joue à ma place : sa main devient ma souris, et ses gestes partent au jeu.</summary>
    static void MainDuRobot()
    {
        var g = R.G.LiveNow; if (g == null || g.Over || g.T < 0f) return; _main ??= typeof(LiveGame).GetMethod("BotHand", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var h = (LiveInput)_main.Invoke(g, new object[] { R.Moi, 1f / Film.Ips }); g.Input(R.Moi, h); Film.Pose(new Vector2(h.x, h.y), h.held);
    }
    /// <summary>La machine à sous : on tire le bras, trois yeux, la cagnotte (tirage forcé comme dans les essais du jeu).</summary>
    public static IEnumerator Manchot()
    {
        yield return Jusqua(Film.O("heros", "rat"), v => v.hasFlow && v.flow.phase != (int)FlowPhase.Bag && v.phase != "Combat", 2000); R.C.botsForOtherSeats = false; R.G.ForceHotel(); foreach (var l in R.G.Run.Party) l.Gold = 200; R.C.SelectSeat(R.Moi == 0 ? 2 : 0); R.C.SelectSeat(0); yield return 1.5f; R.Accepte(); R.E.DebugHotel(3); yield return 1.2f; if (Film.O("tirage") == "lezard") { R.G.Slot.WJackpot = R.G.Slot.WFez = R.G.Slot.WTerre = R.G.Slot.WFiole = R.G.Slot.WPain = 0; R.G.Slot.WLezard = 1000; } else R.G.Slot.WJackpot = 1000; Cadrage(); Film.Tourne = true; yield return 0.3f; yield return R.Clique(new Vector2(1635, 690), 0.25f); yield return Film.N("sec", 6); Film.Tourne = false;
    }
    /// <summary>Après un combat gagné : la feuille de Victoire, puis les paquets de cartes.</summary>
    public static IEnumerator Paquets()
    {
        yield return Table(Film.O("rencontre", "ch1_b"), Film.O("heros", "rat"), null, 2.2f); foreach (var f in R.K.Foes) f.Hp = 1; R.Main(R.Moi, 6, "petard+", "babiole", "final"); R.Rafraichis(); yield return 0.8f; Cadrage(); Film.Tourne = true; yield return Joue("petard+", 1); yield return 5f; bool r0 = R.E.DebugTargetStage("reward:0").x > -900; Console.WriteLine("paquets à l'écran : " + r0); for (int i = 0; i < 12 && R.E.DebugTargetStage("reward:0").x < -900; i++) { if (R.E.DebugPvShown) yield return R.Clique(new Vector2(1835, 950), 0.2f); yield return 0.6f; } yield return 1.5f; for (int i = 0; i < 3; i++) { Vector2 p = R.E.DebugTargetStage("reward:" + i); if (p.x > -900) { yield return Film.Va(p.x, p.y, 0.3f); yield return 0.4f; } } Vector2 q = R.E.DebugTargetStage("reward:0"); if (q.x > -900) yield return R.Clique(q, 0.3f); yield return 2f; Film.Tourne = false;
    }
    /// <summary>Le tribunal de fin d'étage : les cartes des héros, le vote, le verdict.</summary>
    public static IEnumerator Tribunal()
    {
        yield return Jusqua(Film.O("heros", "rat"), v => v.hasFlow && v.flow.phase == (int)FlowPhase.Tribunal && v.flow.tribunal.myVote == -2); int cible = (int)Film.N("accuse", 3); Cadrage(); Film.Tourne = true; yield return 3f; R.Accepte(); foreach (var k in R.E.DebugVoteCards) Console.WriteLine("carte du siège " + k.Key + " en " + k.Value); if (R.E.DebugVoteCards.TryGetValue(cible, out Vector2 p)) yield return R.Clique(p, 0.35f); yield return 9f; Film.Tourne = false;
    }
    /// <summary>La Révélation : le Crapaud possédé se révèle en plein combat, vu par un héros loyal, puis le duel à trois contre un.</summary>
    public static IEnumerator Revele()
    {
        int poss = (int)Film.N("possede", 1); yield return R.Partie(Graine, Film.O("heros", "rat"), true, poss); R.Reglages(); bool ok = R.C.AdvanceUntil(poss, v => { bool s = v.over || v.phase == "Combat" && !v.endedTurn && v.hand.Count > 0 && v.hasFlow && v.flow.grid != null && v.flow.grid.canReveal; if (!s) R.Immortels(true); return s; }, 60000); Console.WriteLine("révélation possible : " + ok + ", possédé " + R.G.Run.Possessed); R.C.SelectSeat(0); yield return 1.5f; R.Accepte(); yield return 1f; Cadrage(); Film.Tourne = true; yield return 0.5f; bool b = R.C.SubmitAs(PlayerIntent.Flow(poss, Deck.Rules.Flow.IntentKind.Reveal, 0, 0, 0)); R.C.SelectSeat(0); Console.WriteLine("se révèle : " + b + ", duel " + (R.G.Duel != null)); for (int i = 0; i < 40; i++) { yield return 0.1f; if (FilmPlayer.Playing) FilmPlayer.Stop(); R.C.Ui.SkipCinematic(); } if (Film.O("joue") != null) { yield return Partition(Film.O("joue")); yield return Tranquille(Film.N("apres", 1)); Film.Tourne = false; yield break; } yield return 1.5f; for (int i = 0; i < 12; i++) { R.C.StepAll(); yield return 0.5f; } yield return 2f; Film.Tourne = false;
    }
    /// <summary>Le combat final : le possédé tient Melchisedec.</summary>
    public static IEnumerator Fin()
    {
        yield return R.Partie(Graine, Film.O("heros", "rat"), true, 1); R.Reglages(); if (Film.O("long") != null) { bool ok = R.C.AdvanceUntil(R.Moi, v => { bool s = v.over || R.G.Final && v.phase == "Combat" && v.hand.Count > 0; if (!s) R.Immortels(true); return s; }, 90000); Console.WriteLine("combat final : " + ok); } else { R.Avance(5); R.G.Run.StartFinal(); R.Rafraichis(); } yield return 1f; for (int i = 0; i < 20; i++) { yield return 0.1f; if (FilmPlayer.Playing) FilmPlayer.Stop(); R.C.Ui.SkipCinematic(); } R.Accepte(); yield return 3f; Cadrage(); Film.Tourne = true; if (Film.O("joue") != null) { yield return Partition(Film.O("joue")); yield return Tranquille(Film.N("apres", 1)); Film.Tourne = false; yield break; } for (int i = 0; i < 16; i++) { yield return 0.5f; R.C.StepAll(); } yield return 2f; Film.Tourne = false;
    }
    /// <summary>Ce que voit le possédé : son rôle, ses sabotages sur la carte, la page noire.</summary>
    public static IEnumerator Ombre()
    {
        yield return Jusqua("crapaud", v => v.hasFlow && v.flow.phase == (int)FlowPhase.GrandMap && v.flow.grid.totalSteps >= 5, 30000, 1); R.C.SelectSeat(1); yield return 2f; R.Accepte(); Cadrage(); Film.Tourne = true; yield return 1f; var coup = Vue(1).flow.grid.coups.FirstOrDefault(x => x.can && !x.used && x.dirs.Count > 0); foreach (var c in Vue(1).flow.grid.coups) Console.WriteLine("sabotage " + c.id + " " + c.name + " possible " + c.can); if (coup != null) { Vector2 at = R.E.DebugTargetStage("grid:coup" + coup.id); yield return R.Clique(at, 0.4f); yield return 0.7f; Vector2 dir = R.E.DebugTargetStage("grid:sab" + coup.dirs[0]); if (dir.x > -900) yield return R.Clique(dir, 0.4f); } yield return 6f; yield return R.Clique(new Vector2(1806, 104), 0.4f); yield return 2.5f; Film.Tourne = false;
    }
}
