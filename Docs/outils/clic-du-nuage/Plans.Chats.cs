// « La Boîte de Schrödinger » filmée dans le vrai jeu (Docs/CHATS.md), avec la caméra du nuage. Une prise à la fois :
//   nuage.dll Chats --prise vote | main | ronron | jeu | mains | pattes | depart  [--graine 5] [--heros rat]
// vote : le laboratoire, la boîte, « Des chats partout ». main : la première main se retourne, puis les yeux suivent la souris. ronron : on s'attarde sur
// une carte (--carte 5). jeu : quelques cartes jouées.
// mains : la main de chacun. pattes : la vie de chat. depart : l'étage suivant, un seul chat reste.
using System; using System.Collections; using System.Linq; using UnityEngine; using Deck.UI; using Deck.Authority; using Deck.Rules.Arcana; using Deck.Rules.Flow;
public static partial class Plans
{
    /// <summary>La case d'à côté devient un combat, et toute la table y entre.</summary>
    static void EntreAuCombat()
    {
        ArcanaGame g = R.G; MapCase ici = g.Grid.Pos;
        for (int d = 0; d < 4; d++)
        {
            MapCase la = g.Grid.At(ici.X + GrandMap.Dx[d], ici.Y + GrandMap.Dy[d]); if (la == null || la == g.Grid.Door) continue;
            la.Kind = la.Mask = CaseKind.Combat; la.Done = false; la.Rigged = false;
            foreach (int p in R.C.Authority.Players) R.C.SubmitAs(PlayerIntent.Flow(p, Deck.Rules.Flow.IntentKind.MapMove, d));
            return;
        }
    }
    static IEnumerator Calme(float sec) { R.Accepte(); yield return sec; R.Accepte(); yield return null; }
    static IEnumerator JusquaLaMain() { for (float t = 0f; t < 20f && (Vue(R.Moi).phase != "Combat" || R.E.DebugCatHand.plain + R.E.DebugCatHand.cats == 0); t += 1f / Film.Ips) yield return null; }

    public static IEnumerator Chats()
    {
        string prise = Film.O("prise", "main"); ArcanaGame.CatsOdds = 1; ArcanaGame.TollOdds = 1000000;
        yield return Jusqua(Film.O("heros", "rat"), v => v.hasFlow && v.flow.phase == (int)FlowPhase.Place && v.flow.grid.placeId == ArcanaGame.CatsPlace, 9000, 2, false);
        R.C.botsForOtherSeats = false; R.Rafraichis(); yield return Calme(1.4f); Film.Souris = new Vector2(1500, 1080 - 900);
        if (prise == "vote")
        {
            yield return 1.5f; Film.Tourne = true; yield return 0.8f;
            Vector2 ruban = R.E.DebugTargetStage("event:1"), boite = R.E.DebugTargetStage("event:0");
            yield return Film.Va(ruban.x, ruban.y, 0.6f); yield return 0.6f; yield return Film.Va(boite.x, boite.y, 0.6f); yield return 0.6f; yield return Film.Clic(); yield return 0.5f;
            Film.Repere("vote"); foreach (int p in R.C.Authority.Players) if (p != R.Moi) R.C.SubmitAs(PlayerIntent.Flow(p, Deck.Rules.Flow.IntentKind.PlaceVote, 0));
            yield return 0.3f; yield return Film.Va(1180f, 930f, 0.6f); yield return Film.N("fin", 4f); Film.Tourne = false; yield break;
        }
        foreach (int p in R.C.Authority.Players) R.C.SubmitAs(PlayerIntent.Flow(p, Deck.Rules.Flow.IntentKind.PlaceVote, 0));
        yield return Calme(0.6f); R.C.AdvanceUntil(R.Moi, v => v.over || v.hasFlow && v.flow.phase == (int)FlowPhase.GrandMap, 1500); yield return Calme(1f);
        Film.Souris = new Vector2(960, 1080 - 640); int avant = R.E.DebugCatTurns; EntreAuCombat();
        Film.Tourne = prise == "main"; yield return JusquaLaMain(); Film.Repere("la main arrive");
        for (float t = 0f; R.E.DebugCatTurns == avant && t < 20f; t += 1f / Film.Ips) yield return null;
        // les cartes se retournent de près, puis les oreilles poussent sur les héros et les anges, de loin
        Film.Repere("premier chat"); if (prise == "main") Cadre.Coupe(960, 800, 1.55f); yield return 1.12f; Cadre.Plein(); yield return 1.28f;
        Console.WriteLine("CHOIX graine " + Graine + " pas " + R.G.Grid.Steps + " étage " + R.G.Grid.Floor + " main " + Vue(R.Moi).hand.Count + " : " + string.Join(",", Vue(R.Moi).hand.Select(c => c.cardId)) + " · anges " + string.Join(",", R.K.Foes.Select(f => f.Def.Id)));
        if (prise == "main")
        {
            Film.Repere("gros plan"); Cadre.Coupe(960, 800, 1.55f);
            foreach (float x in new[] { 430f, 1500f, 620f, 1180f, 900f }) { yield return Film.Va(x, 745f, 0.6f, 0.08f); yield return 0.22f; }
            yield return Film.N("fin", 0.6f); Film.Tourne = false; yield break;
        }
        if (prise == "ronron")
        {
            // la souris s'attarde sur une carte : le chat ferme les yeux de contentement et ronronne
            Vector2 la = R.E.DebugHandPosNow((int)Film.N("carte", 5)); Cadre.Coupe(la.x + 25f, 790, 2.6f);
            yield return Film.Va(la.x, la.y, 0.4f); yield return 0.6f; Film.Tourne = true; yield return Film.N("fin", 2.7f); Film.Tourne = false; yield break;
        }
        if (prise == "jeu")
        {
            string[] main = Film.O("main", "pickpocket,mille_tours,couteau_plante,esquive,babiole,babiole").Split(','); R.Main(R.Moi, 9, main); R.Rafraichis(); yield return 1.2f; Film.Tourne = true; yield return 0.3f;
            foreach (string pas in Film.O("joue", "pickpocket:1,mille_tours,couteau_plante:0,babiole:2").Split(',')) { string[] q = pas.Split(':'); yield return Joue(q[0], q.Length > 1 ? int.Parse(q[1]) : -1, 1.5f); yield return Film.N("entre", 0.55f); }
            yield return Film.N("fin", 1.2f); Film.Tourne = false; yield break;
        }
        if (prise == "mains")
        {
            Cadre.Coupe(960, 800, 1.55f);
            foreach (int s in R.C.Authority.Players.Where(p => p != R.Moi))
            {
                R.C.SelectSeat(s); yield return Calme(1f); Film.Repere("siège " + s); Film.Souris = new Vector2(500, 1080 - 760); Film.Tourne = true;
                yield return Film.Va(1400f, 745f, 1f, 0.05f); yield return 0.25f; Film.Tourne = false;
            }
            yield break;
        }
        if (prise == "pattes")
        {
            foreach (HeroUnit h in R.K.Heroes) { h.Armor = 0; h.Hp = h == R.Je ? 4 : h.MaxHp; }
            R.Rafraichis(); yield return 1f; Film.Souris = new Vector2(1700, 1080 - 890); Film.Tourne = true; yield return 0.5f; yield return Film.Clic();
            foreach (int p in R.C.Authority.Players) if (p != R.Moi) R.Finit(p);
            for (float t = 0f; R.E.DebugCatLandings == 0 && t < 12f; t += 1f / Film.Ips) yield return null;
            Film.Repere("il saute"); yield return Film.N("fin", 2.8f); Film.Tourne = false; yield break;
        }
        // l'étage suivant : la partie avance toute seule, puis un combat
        bool ok = R.C.AdvanceUntil(R.Moi, v => { if (!v.over && R.G.Run.Cats.On) R.Immortels(true); return v.over || v.hasFlow && !R.G.Run.Cats.On && v.flow.phase == (int)FlowPhase.GrandMap; }, 30000);
        string garde = Vue(R.Moi).flow.catCard; Console.WriteLine("étage suivant : " + ok + ", le chat qui reste : " + garde);
        var jeu = R.G.Run.Party[R.Moi].Deck; foreach (CardInst c in jeu.Where(c => c.Def.Id != garde).Skip(5).ToList()) jeu.Remove(c);
        R.C.botsForOtherSeats = false; yield return Calme(1.2f); int retours = R.E.DebugCatBacks; EntreAuCombat(); yield return JusquaLaMain();
        for (float t = 0f; R.E.DebugCatBacks == retours && t < 20f; t += 1f / Film.Ips) { if (!Film.Tourne && t > 0f && R.E.DebugCatHand.cats > 0) { Film.Tourne = true; Film.Repere("la main arrive"); } yield return null; }
        Film.Repere("premier départ"); yield return Film.N("fin", 3.4f); Film.Tourne = false;
    }
}
