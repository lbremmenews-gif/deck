// Les plans des sneak-peeks du Discord, et l'inventaire du jeu dans la langue voulue.
using System; using System.Collections; using System.Collections.Generic; using System.Linq; using System.Reflection; using UnityEngine; using Deck.UI; using Deck.Authority; using Deck.Rules.Arcana; using Deck.Rules.Flow;
public static partial class Plans
{
    static string Dit(object o, int fond)
    {
        if (o == null) return ""; if (o is string s) return s.Length == 0 ? "" : Deck.Rules.Loc.T(s).Replace("\n", " / "); if (o is IEnumerable e && fond > 0) { var l = new List<string>(); foreach (var x in e) l.Add(Dit(x, fond - 1)); return "[" + string.Join(" ; ", l.Where(x => x.Length > 0)) + "]"; }
        Type t = o.GetType(); if (t.IsPrimitive || t.IsEnum || t == typeof(decimal)) return o.ToString(); if (fond <= 0 || t.Namespace == null || !t.Namespace.StartsWith("Deck")) return ""; var p = new List<string>();
        foreach (var f in t.GetFields(BindingFlags.Public | BindingFlags.Instance)) if (!typeof(Delegate).IsAssignableFrom(f.FieldType)) { string v = Dit(f.GetValue(o), fond - 1); if (v.Length > 0 && v != "0" && v != "False" && v != "[]") p.Add(f.Name + "=" + v); }
        foreach (var f in t.GetProperties(BindingFlags.Public | BindingFlags.Instance)) if (f.PropertyType == typeof(string) && f.GetIndexParameters().Length == 0) { try { string v = Dit(f.GetValue(o), 0 + 1); if (v.Length > 0) p.Add(f.Name + "=" + v); } catch { } }
        return "{" + string.Join(" | ", p) + "}";
    }
    /// <summary>Tout ce que contient le jeu, dans la langue de --langue : événements, reliques, fioles, anges, cartes, mini-jeux, stands.</summary>
    public static IEnumerator Inventaire()
    {
        yield return R.Partie(Graine, "rat"); var c = R.G.Cat; string q = Film.O("quoi", "evt,relique,fiole,ange,carte,stand,live");
        if (q.Contains("evt")) foreach (var e in c.Events) Console.WriteLine("EVT " + e.Key + " " + Dit(e.Value, 4)); if (q.Contains("relique")) foreach (var e in c.Relics) Console.WriteLine("RELIQUE " + e.Key + " " + Dit(e.Value, 2)); if (q.Contains("fiole")) foreach (var e in c.Fioles) Console.WriteLine("FIOLE " + e.Key + " " + Dit(e.Value, 2));
        if (q.Contains("ange")) foreach (var e in c.Foes) Console.WriteLine("ANGE " + e.Key + " " + Dit(e.Value, 2)); if (q.Contains("carte")) foreach (var e in c.Cards) Console.WriteLine("CARTE " + e.Key + " " + Dit(e.Value, 2)); if (q.Contains("style")) foreach (var e in c.Styles) Console.WriteLine("STYLE " + e.Key + " " + Dit(e.Value, 3)); if (q.Contains("boss")) foreach (var e in c.BossCards) Console.WriteLine("BOSS " + e.Key + " " + Dit(e.Value, 2)); if (q.Contains("familier")) foreach (var e in c.Familiars) Console.WriteLine("FAMILIER " + e.Key + " " + Dit(e.Value, 2));
        if (q.Contains("stand")) for (int i = 0; i < FairRules.Stands; i++) Console.WriteLine("STAND " + i + " " + FairRules.Ids[i] + " " + Deck.Rules.Loc.T(FairRules.Names[i]));
    }
    /// <summary>Un lieu où la table vote : ma souris hésite d'une réponse à l'autre et ne clique jamais (--cibles "0,1,0" ; « c2 » pour la carte du siège 2 quand on choisit un héros).</summary>
    public static IEnumerator Hesite()
    {
        yield return Jusqua(Film.O("heros", "rat"), v => v.hasFlow && v.flow.phase != (int)FlowPhase.Bag && v.phase != "Combat", 2000); R.C.botsForOtherSeats = false; R.G.ForceEvent(Film.O("id", "bug2000")); R.Rafraichis(); yield return 1.2f; R.Accepte(); yield return 0.6f;
        Vector2 ok = R.E.DebugTargetStage("silence:ok"); if (ok.x > -900) { yield return R.Clique(ok, 0.2f); yield return 0.8f; }
        var de = (Film.O("depart") ?? "1500/1040").Split('/').Select(float.Parse).ToArray(); yield return Film.Va(de[0], de[1], 0.05f); yield return 0.5f; Cadrage(); Film.Tourne = true; yield return Film.N("avant", 0.5f);
        foreach (string c in Film.O("cibles", "0,1,0").Split(','))
        {
            Vector2 p = new Vector2(-999, -999); if (c[0] == 'c') R.E.DebugVoteCards.TryGetValue(int.Parse(c.Substring(1)), out p); else p = R.E.DebugTargetStage("event:" + c); if (p.x < -900) { Console.WriteLine("! rien à survoler : " + c + " (" + string.Join(", ", R.E.DebugVoteCards.Keys) + ")"); continue; }
            yield return Film.Va(p.x, p.y, Film.N("geste", 0.3f)); yield return Film.N("tient", 0.6f);
        }
        yield return Film.N("apres", 0.4f); Film.Tourne = false;
    }
}
