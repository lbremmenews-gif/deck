// « La Boîte de Schrödinger » filmée dans le vrai jeu (Docs/CHATS.md) : Chats --prise vote | main | jeu | pattes | depart, et --heros rat (ou crapaud, hibou, serpent).
using System; using System.Collections; using System.Linq; using UnityEngine; using Deck.UI; using Deck.Authority; using Deck.Rules.Flow;
public static partial class Plans
{
    /// <summary>La case d'à côté devient un combat, et toute la table y entre.</summary>
    static void EntreAuCombat()
    {
        ArcanaGame g = R.G; MapCase ici = g.Grid.Pos;
        for (int d = 0; d < 4; d++)
        {
            MapCase la = g.Grid.At(ici.X + GrandMap.Dx[d], ici.Y + GrandMap.Dy[d]); if (la == null || la == g.Grid.Door) continue;
            la.Kind = la.Mask = CaseKind.Combat; la.Done = false; la.Rigged = false; foreach (int p in R.C.Authority.Players) R.C.SubmitAs(PlayerIntent.Flow(p, Deck.Rules.Flow.IntentKind.MapMove, d)); return;
        }
    }
    static IEnumerator Calme(float sec) { R.Accepte(); R.E.DebugDismissNotice(); yield return sec; R.Accepte(); R.E.DebugDismissNotice(); yield return null; }
    public static IEnumerator Chats()
    {
        string prise = Film.O("prise", "main"); ArcanaGame.CatsOdds = 1; ArcanaGame.TollOdds = 1000000;
        yield return Jusqua(Film.O("heros", "rat"), v => v.hasFlow && v.flow.phase == (int)FlowPhase.Place && v.flow.grid.placeId == ArcanaGame.CatsPlace, 9000, 2, false);
        R.C.botsForOtherSeats = false; R.Rafraichis(); yield return Calme(1.4f); Film.Souris = new Vector2(1500, 1080 - 900);
        if (prise == "vote")
        {
            yield return 1.5f; Film.Tourne = true; yield return 0.9f; Vector2 b = R.E.DebugTargetStage("event:1"), a = R.E.DebugTargetStage("event:0"); yield return Film.Va(b.x, b.y, 0.6f); yield return 0.7f; yield return Film.Va(a.x, a.y, 0.6f); yield return 0.6f; yield return Film.Clic(); yield return 0.5f;
            Film.Repere("vote"); R.C.StepOthers(R.Moi); yield return 0.4f; R.C.StepAll(); yield return Film.N("fin", 6f); Film.Tourne = false; yield break;
        }
        foreach (int p in R.C.Authority.Players) R.C.SubmitAs(PlayerIntent.Flow(p, Deck.Rules.Flow.IntentKind.PlaceVote, 0)); yield return Calme(0.6f);
        R.C.AdvanceUntil(R.Moi, v => v.over || v.hasFlow && v.flow.phase == (int)FlowPhase.GrandMap, 1500); R.C.botsForOtherSeats = false; yield return Calme(1f); Film.Souris = new Vector2(960, 1080 - 640);
        int avant = R.E.DebugCatTurns; EntreAuCombat(); if (prise == "main") { float t = 0f; while (Vue(R.Moi).phase != "Combat" || R.E.DebugCatHand.plain + R.E.DebugCatHand.cats == 0) { if ((t += 1f / 60f) > 20f) break; yield return null; } Film.Tourne = true; }
        for (float t = 0f; R.E.DebugCatTurns == avant && t < 20f; t += 1f / 60f) yield return null; Film.Repere("premier chat"); yield return 2.6f;
        Console.WriteLine("CHOIX graine " + Graine + " pas " + R.G.Grid.Steps + " étage " + R.G.Grid.Floor + " main " + Vue(R.Moi).hand.Count + " : " + string.Join(",", Vue(R.Moi).hand.Select(c => c.cardId)) + " · anges " + string.Join(",", R.K.Foes.Select(f => f.Def.Id)) + " · décor " + R.K.Encounter.Id);
        if (prise == "main") { foreach (float x in new[] { 420f, 1560f, 700f, 1250f, 960f }) { yield return Film.Va(x, 700f, 0.55f, 0.1f); yield return 0.18f; } yield return Film.N("fin", 1f); Film.Tourne = false; yield break; }
    }
}
