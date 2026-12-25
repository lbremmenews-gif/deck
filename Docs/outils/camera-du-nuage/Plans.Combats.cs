// Les plans de combat : le vrai jeu, une vraie table, des mains et des anges choisis.
using System; using System.Collections; using System.Collections.Generic; using System.Linq; using UnityEngine; using Deck.UI; using Deck.Authority; using Deck.Rules.Arcana;
public static partial class Plans
{
    /// <summary>Ouvre un combat, attend que la table soit posée, et règle vies et mains.</summary>
    static IEnumerator Table(string rencontre, string heros, Action<ArcanaCombat> regle = null, float attente = 3.2f, int possede = -1, int pas = 6)
    {
        yield return R.Partie(Graine, heros, true, possede); if (pas > 0) { bool ok = R.Avance(pas); if (!ok) Console.WriteLine("! grande carte non atteinte"); yield return 0.2f; R.Accepte(); } R.Combat(rencontre, R.Moi, regle); yield return 0.6f; R.Accepte(); yield return attente; R.Accepte();
    }
    static Vector2 Ange(int i) => R.E.DebugUnitCenter(R.K.Foes.Where(f => f.Alive).ElementAt(Math.Min(i, R.K.Foes.Count(f => f.Alive) - 1)).Id);
    static IEnumerator Joue(string id, int ange = -1, float vite = 1f) { int p = R.Place(id); if (p < 0) { Console.WriteLine("! pas en main : " + id); yield break; } Vector2 a = ange >= 0 ? Ange(ange) : new Vector2(960, 470); yield return R.Tire(p, a, 0.16f * vite, 0.20f * vite, 0.02f); }
    public static IEnumerator RatA()
    {
        yield return Table("ch1_b", "rat"); R.Je.Powers[PassiveKind.BabioleAoe] = 1; R.Main(0, 6, "babiole", "babiole", "poignee+", "babiole", "petard+", "trois_gobelets+", "final+"); foreach (var f in R.K.Foes) f.MaxHp = f.Hp = 90; R.Rafraichis(); yield return 0.8f;
        Film.Tourne = true; yield return 0.3f; yield return Joue("babiole", 1); yield return 0.12f; yield return Joue("babiole", 0); yield return 0.12f; yield return Joue("poignee+"); yield return 0.5f; yield return Joue("trois_gobelets+", 1); yield return 0.3f; yield return Joue("petard+", 1); yield return 0.3f; yield return Joue("final+", 0); yield return 1.6f; Film.Tourne = false;
    }
    /// <summary>Un coup d'œil à n'importe quelle rencontre, robots compris.</summary>
    public static IEnumerator Voir()
    {
        yield return Table(Film.O("rencontre", "ch1_b"), Film.O("heros", "rat"), null, 2.5f, -1, (int)Film.N("pas-carte", 6)); Film.Tourne = true; for (int i = 0; i < 14; i++) { yield return 0.5f; if (i % 1 == 0) R.C.StepAll(); } yield return 2f; Film.Tourne = false;
    }
    /// <summary>Un essai de combat décrit sur la ligne de commande : --rencontre --heros --main "a,b+" --joue "a:0,b+:1,t0.5,autres,tous,fin" --pv 90 --energie 6 --forge 30 --ombre 1 --pouvoirs "SwordTwice=1".</summary>
    public static IEnumerator Jeu()
    {
        if (Film.O("sabotages") == null) R.Reglages(); yield return Table(Film.O("rencontre", "ch1_b"), Film.O("heros", "rat"), null, Film.N("attente", 3.2f), (int)Film.N("possede", -1), (int)Film.N("pas-carte", 4)); HeroUnit h = R.Je; if (Film.O("main") != null) R.Main(R.Moi, (int)Film.N("energie", 6), Film.O("main").Split(',')); h.Forge = (int)Film.N("forge", h.Forge); if (Film.O("ombre") != null) h.Shadow = true;
        foreach (string q in (Film.O("pouvoirs") ?? "").Split(',').Where(x => x.Length > 0)) h.Powers[(PassiveKind)Enum.Parse(typeof(PassiveKind), q.Split('=')[0])] = int.Parse(q.Split('=')[1]); if (Film.O("pv") != null) { var pv = Film.O("pv").Split(',').Select(int.Parse).ToArray(); for (int i = 0; i < R.K.Foes.Count; i++) R.K.Foes[i].MaxHp = R.K.Foes[i].Hp = pv[Math.Min(i, pv.Length - 1)]; } if (Film.O("vies") != null) { var vs = Film.O("vies").Split(',').Select(int.Parse).ToArray(); for (int i = 0; i < R.K.Heroes.Count && i < vs.Length; i++) if (vs[i] > 0) R.K.Heroes[i].Hp = vs[i]; } if (Film.O("arm") != null) h.Armor = (int)Film.N("arm", 0); LocalGameController.BotPace = 9999; R.Rafraichis(); yield return 0.9f; Cadrage(); Film.Tourne = true; yield return Film.N("avant", 0.3f);
        foreach (string pas in (Film.O("joue") ?? "").Split(',').Where(x => x.Length > 0)) { if (pas[0] == 't' && char.IsDigit(pas[1])) { yield return float.Parse(pas.Substring(1)); continue; } if (pas[0] == '@') { int but = int.Parse(pas.Substring(1)); if (Film.Index > but) Console.WriteLine("! en retard de " + (Film.Index - but) + " images sur " + pas); while (Film.Index < but) { if (Film.O("propre") != null) SansBandeau(); yield return null; } continue; } if (pas.StartsWith("pv") && pas.Contains('=')) { R.K.Heroes[int.Parse(pas.Substring(2).Split('=')[0])].Hp = int.Parse(pas.Split('=')[1]); R.Rafraichis(); continue; } if (pas == "autres") { R.C.StepOthers(R.Moi); continue; } if (pas == "tous") { R.C.StepAll(); continue; } if (pas[0] == 'z') { var z = pas.Substring(1).Split('/').Select(float.Parse).ToArray(); if (z.Length > 3) Cadre.Vers(z[0], z[1], z[2], z[3]); else Cadre.Coupe(z[0], z[1], z[2]); continue; } if (pas == "anges") { foreach (int q in R.C.Authority.Players) if (q != R.Moi) R.Finit(q); R.Finit(R.Moi); continue; } if (pas == "fin") { Vector2 b = R.E.DebugTargetStage("end"); yield return R.Clique(b, 0.3f); continue; } string[] m = pas.Split(':'); yield return Joue(m[0], m.Length > 1 ? int.Parse(m[1]) : -1, m.Length > 2 ? float.Parse(m[2]) : Film.N("vite", 1f)); yield return Film.N("pause", 0.35f); }
        if (Film.O("propre") != null) yield return Tranquille(Film.N("apres", 2f)); else yield return Film.N("apres", 2f); Film.Tourne = false; foreach (var f in R.K.Foes) Console.WriteLine("ange " + f.Def.Id + " " + f.Hp + "/" + f.MaxHp);
    }
}
