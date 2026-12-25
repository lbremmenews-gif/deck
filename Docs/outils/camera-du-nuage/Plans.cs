// Les plans du trailer : chaque méthode met l'écran dans l'état voulu, puis tourne.
using System; using System.Collections; using System.Collections.Generic; using System.Linq; using UnityEngine; using Deck.UI; using Deck.Authority;
public static partial class Plans
{
    static int Graine => (int)Film.N("graine", 3);
    public static IEnumerator Essai()
    {
        LocalGameController c = Plateau.Partie(Graine, true); yield return null; yield return null; Film.Photo("a0"); yield return 1f; Film.Photo("a1"); yield return 3f; Film.Photo("a4"); yield return 6f; Film.Photo("a10");
    }
    public static IEnumerator Liste() { yield return R.Partie(Graine, "rat"); Listes.Cartes(); }
    public static IEnumerator Combat1()
    {
        yield return R.Partie(Graine, "rat"); Film.Photo("b0"); R.Combat(Film.O("rencontre", "ch1_b")); yield return 0.2f; Film.Photo("b1"); yield return 0.8f; Film.Photo("b2"); yield return 1f; R.Accepte(); yield return 1f; Film.Photo("b3"); yield return 2f; Film.Photo("b4");
    }
    /// <summary>Mesure la vitesse de la caméra sur un combat posé.</summary>
    public static IEnumerator Vitesse()
    {
        yield return R.Partie(Graine, "rat"); R.Combat(Film.O("rencontre", "ch1_b")); yield return 2f; R.Accepte(); yield return 3f; Film.Photo("v0"); Film.Photo("v1"); var w = System.Diagnostics.Stopwatch.StartNew(); int n = (int)Film.N("n", 20); Film.Tourne = true; for (int i = 0; i < n; i++) yield return null;  long tot = w.ElapsedMilliseconds; Film.Tourne = false; if (Film.O("profil") != null) { Peintre.Temps = new Dictionary<string, (double, int)>(); var q = System.Diagnostics.Stopwatch.StartNew(); Film.Photo("p"); Console.WriteLine("photo " + q.ElapsedMilliseconds + " ms, dont pièces " + (int)Peintre.Temps.Sum(x => x.Value.Item1)); foreach (var x in Peintre.Temps.OrderByDescending(x => x.Value.Item1).Take(32)) Console.WriteLine(x.Value.Item1.ToString("0.0").PadLeft(8) + " ms  x" + x.Value.Item2 + "  " + x.Key); } Console.WriteLine(n + " images en " + w.ElapsedMilliseconds + " ms : " + w.ElapsedMilliseconds / n + " ms par image ; " + Peintre.Drawn + " pièces dessinées");
    }
}
public static partial class Listes
{
    /// <summary>Toutes les cartes du jeu, par classe : identifiant, nom, prix, rareté, texte.</summary>
    public static void Cartes()
    {
        var cat = R.G.Run.Catalog; foreach (var g in cat.Cards.Values.GroupBy(c => c.ClassId ?? "-")) { Console.WriteLine("== " + g.Key); foreach (var c in g) Console.WriteLine(c.Id + " | " + c.Name + " | " + c.Cost + " | " + c.Rarity + " | " + Lire(c)); }
        Console.WriteLine("== rencontres"); foreach (var e in cat.Encounters.Values) Console.WriteLine(e.Id + " | " + e.Name + " | " + string.Join(",", e.Foes) + (e.Boss ? " | boss" : e.Elite ? " | élite" : "")); Console.WriteLine("== reliques"); foreach (var r in cat.Relics.Values) Console.WriteLine(r.Id + " | " + r.Name + " | " + r.Text);
    }
    static string Lire(Deck.Rules.Arcana.ArcanaCard c) { foreach (string n in new[] { "Text", "RulesText", "Describe" }) { var f = c.GetType().GetField(n); if (f != null) return f.GetValue(c) + ""; var p = c.GetType().GetProperty(n); if (p != null) return p.GetValue(c) + ""; } return ""; }
}
