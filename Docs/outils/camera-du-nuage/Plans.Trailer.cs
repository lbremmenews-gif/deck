// Les plans hors combat du trailer, réglés à l'image près. Option commune : --cadre x/y/zoom (cadrage fixe).
using System; using System.Collections; using System.Collections.Generic; using System.Linq; using UnityEngine; using Deck.UI; using Deck.Authority; using Deck.Rules.Arcana; using Deck.Rules.Flow;
using PlayerView = Deck.Authority.PlayerView;
public static partial class Plans
{
    /// <summary>« VISÉ ×2 » s'écrit en français dans les autres langues (mot composé, absent des tables) : corrigé ici en mémoire, à corriger dans le jeu.</summary>
    static void Corrige() { if (Film.O("langue") != "en") return; R.Lit<Dictionary<string, string>>(typeof(Deck.Rules.Loc), "Exact")["VISÉ ×2"] = "TARGETED ×2"; R.Lit<Dictionary<string, string>>(typeof(Deck.Rules.Loc), "Cache").Clear(); }
    static void Cadrage() { Corrige(); if (Film.O("calme-ecran") != null) Juice.ShakeOn = false; if (Film.O("souris") != null) { var q = Film.O("souris").Split('/').Select(float.Parse).ToArray(); Film.Souris = new Vector2(q[0], 1080 - q[1]); } if (Film.O("cadre") == null) return; var z = Film.O("cadre").Split('/').Select(float.Parse).ToArray(); Cadre.Coupe(z[0], z[1], z[2], z.Length > 3 ? z[3] : 0); }
    static IEnumerator Jusque(int image) { while (Film.Ici < image) yield return null; }
    static IEnumerator Tranquille(float sec) { float fin = Film.T + sec; while (Film.T < fin) { SansBandeau(); yield return null; } }
    /// <summary>La pancarte du nouvel étage arrive en même temps que le verdict : pour ce plan, elle attend dehors.</summary>
    static IEnumerator SansPancarte(float sec) { float fin = Film.T + sec; while (Film.T < fin) { var l = R.Lit<RectTransform>(R.E, "_stepLayer"); if (l != null) l.gameObject.SetActive(false); yield return null; } }
    /// <summary>--propre : les bandeaux de papier du haut (phrases de l'œil, comptes rendus) ne passent pas devant le combat.</summary>
    static void SansBandeau() { R.E.DebugDismissNotice(); if (Film.O("propre") == null) return; var n = R.Lit<RectTransform>(typeof(Narrator), "_box"); if (n != null) n.gameObject.SetActive(false); var l = R.Lit<RectTransform>(R.E, "_eyeStripRt"); if (l != null) l.gameObject.SetActive(false); l = R.Lit<RectTransform>(R.E, "_fezNoteRt"); if (l != null) l.gameObject.SetActive(false); l = R.Lit<RectTransform>(R.E, "_whisperRt"); if (l != null) l.gameObject.SetActive(false); var j = R.Lit<RectTransform>(typeof(Juice), "_layer"); if (j != null) for (int i = 0; i < j.childCount; i++) if (j.GetChild(i).name == "Ruban") j.GetChild(i).gameObject.SetActive(false); }
    /// <summary>Une partition : « @n » attend l'image n, « tous » fait jouer toute la table, « autres » tout le monde sauf le héros filmé, « zx/y/zoom » coupe sur un autre cadre. Les pancartes du haut restent dehors.</summary>
    static IEnumerator Partition(string partition)
    {
        foreach (string pas in partition.Split(',').Where(x => x.Length > 0))
        {
            if (pas[0] == '@') { int but = int.Parse(pas.Substring(1)); if (Film.Ici > but) Console.WriteLine("! en retard de " + (Film.Ici - but) + " images sur " + pas); while (Film.Ici < but) { SansBandeau(); yield return null; } continue; }
            if (pas == "tous") R.C.StepAll(); else if (pas == "autres") R.C.StepOthers(R.Moi); else if (pas[0] == 'z') { var z = pas.Substring(1).Split('/').Select(float.Parse).ToArray(); if (z.Length > 3) Cadre.Vers(z[0], z[1], z[2], z[3]); else Cadre.Coupe(z[0], z[1], z[2]); } else Console.WriteLine("! pas inconnu : " + pas);
        }
    }
    static readonly Func<PlayerView, bool> Carrefour = v => v.hasFlow && v.flow.phase == (int)FlowPhase.GrandMap && v.flow.grid.totalSteps >= (int)Film.N("pas-carte", 5);
    /// <summary>L'enclume du Carole Hotel : la souris clique AMÉLIORER, le trait de lumière passe, la carte change.</summary>
    public static IEnumerator Enclume()
    {
        yield return Jusqua(Film.O("heros", "rat"), v => v.hasFlow && v.flow.phase != (int)FlowPhase.Bag && v.phase != "Combat", 2000); R.C.botsForOtherSeats = false; R.G.ForceHotel(); foreach (var l in R.G.Run.Party) l.Gold = 200; R.C.SelectSeat(2); R.C.SelectSeat(R.Moi); yield return 1.5f; R.Accepte(); R.E.DebugHotel(2); yield return Tranquille(1.5f); Cadrage(); Film.Souris = new Vector2(1500, 300); Film.Tourne = true;
        yield return 0.15f; yield return R.Clique(new Vector2(Film.N("mx", 1543), Film.N("my", 738)), 0.2f); yield return Tranquille(Film.N("sec", 3)); Film.Tourne = false;
    }
    /// <summary>« Quelque chose d'horrible va se passer » : le possédé vient de saboter la carte, vu par un héros loyal.</summary>
    public static IEnumerator Gueule()
    {
        yield return Jusqua(Film.O("heros", "rat"), Carrefour); R.C.botsForOtherSeats = false; yield return Tranquille(6f); Cadrage(); var g = Vue(1).flow.grid; var coup = g.coups.FirstOrDefault(x => x.can && !x.used && x.dirs.Count > 0); foreach (var c in g.coups) Console.WriteLine("sabotage " + c.id + " " + c.name + " possible " + c.can + " dirs " + string.Join("/", c.dirs)); Film.Tourne = true; yield return Film.N("avant", 0.2f);
        bool ok = coup != null && R.C.SubmitAs(PlayerIntent.Flow(1, Deck.Rules.Flow.IntentKind.Coup, coup.id, coup.dirs[0], 0)); Console.WriteLine("saboté : " + ok); R.Rafraichis(); if (!R.E.DebugOmenOpen) R.E.DebugOmen(); yield return Tranquille(Film.N("sec", 3.4f)); Film.Tourne = false;
    }
    /// <summary>Les sabotages vus par le possédé : il passe sur chacun, en choisit un, vise une case.</summary>
    public static IEnumerator Sabote()
    {
        yield return Jusqua("crapaud", Carrefour, 30000, 1); R.C.botsForOtherSeats = false; R.C.SelectSeat(1); yield return Tranquille(6f); Cadrage(); var g = Vue(1).flow.grid; foreach (var c in g.coups) { Vector2 q = R.E.DebugTargetStage("grid:coup" + c.id); Console.WriteLine("sabotage " + c.id + " " + c.name + " possible " + c.can + " en " + q.x + "," + q.y); }
        var coup = g.coups.FirstOrDefault(x => x.id == (int)Film.N("coup", 0)) ?? g.coups.First(x => x.can); Vector2 at = R.E.DebugTargetStage("grid:coup" + coup.id); Film.Souris = new Vector2(1900, 1080 - 760); Film.Tourne = true; yield return 0.05f;
        foreach (string q in (Film.O("passe") ?? "").Split(',').Where(x => x.Length > 0)) { Vector2 s = R.E.DebugTargetStage("grid:coup" + q); if (s.x > -900) { yield return Film.Va(s.x, s.y, 0.16f); yield return 0.12f; } }
        yield return R.Clique(at, 0.2f); yield return Tranquille(Film.N("vise", 0.45f)); Vector2 dir = coup.dirs.Count > 0 ? R.E.DebugTargetStage("grid:sab" + coup.dirs[(int)Film.N("dir", 0)]) : new Vector2(-1000, 0); if (dir.x > -900) yield return R.Clique(dir, 0.22f); yield return Tranquille(Film.N("sec", 3)); Film.Tourne = false;
    }
    /// <summary>La page noire du possédé : les trois yeux de Melchisedec.</summary>
    public static IEnumerator PageNoire()
    {
        yield return Jusqua("crapaud", Carrefour, 30000, 1); R.C.botsForOtherSeats = false; R.C.SelectSeat(1); yield return Tranquille(6f); Cadrage(); Film.Souris = new Vector2(1700, 1080 - 200); Film.Tourne = true; yield return 0.05f; yield return R.Clique(new Vector2(Film.N("mx", 1806), Film.N("my", 104)), 0.18f); yield return Tranquille(Film.N("sec", 3)); Film.Tourne = false;
    }
    /// <summary>Le tribunal : les cartes défilent, toute la table accuse le même, le tampon tombe.</summary>
    public static IEnumerator Verdict()
    {
        yield return Jusqua(Film.O("heros", "rat"), v => v.hasFlow && v.flow.phase == (int)FlowPhase.Tribunal && v.flow.tribunal.myVote == -2); R.C.botsForOtherSeats = false; int cible = (int)Film.N("accuse", 3); Cadrage(); Film.Tourne = true; yield return Tranquille(Film.N("avant", 2f)); if (R.E.DebugVoteCards.TryGetValue(cible, out Vector2 p)) yield return R.Clique(p, 0.25f); if (Film.O("dehors") != null) yield return Film.Va(1700, 1075, 0.25f); yield return Tranquille(Film.N("pause", 0.4f));
        foreach (int s in R.C.Authority.Players) if (s != R.Moi) { bool ok = R.C.SubmitAs(PlayerIntent.Flow(s, Deck.Rules.Flow.IntentKind.Accuse, s == cible ? (int)Film.N("retour", 1) : cible, 0, 0)); Console.WriteLine("siège " + s + " vote : " + ok + " à l'image " + Film.Index); yield return SansPancarte(Film.N("entre", 0.4f)); } Film.Repere("verdict"); yield return SansPancarte(Film.N("sec", 5)); Film.Tourne = false; Console.WriteLine("condamné : " + R.G.Run.Possessed);
    }
}
