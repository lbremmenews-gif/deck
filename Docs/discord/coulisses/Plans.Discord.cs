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
    /// <summary>Un stand de la fête foraine joué par un habitué, sans l'allée ni la fiche. --id train (les spectres, puis la question --question 0 à 2), glaces (--manche 0 à 4, la souris tourne en rond toutes les --boucle secondes),
    /// bonneteau (--manche 0 à 4, s'arrête sur la question), ascenseur (--manche, 3 étages + la manche), grandhuit (--baffe n : la main qui touche), pince (--vise "1100,900" ; --glisse n : l'essai qui échappe),
    /// marteau (--forces "0.4,0.7,1"), roue (--cases "4,0" : le supplice voulu, 0 = la dent d'or). --tirage n : un autre hasard. --avant : secondes du décompte gardées. --tient : secondes sur la dernière image.</summary>
    public static IEnumerator Forain()
    {
        string id = Film.O("id", "train"); yield return Jusqua(Film.O("heros", "rat"), v => v.hasFlow && v.flow.phase != (int)FlowPhase.Bag && v.flow.phase != (int)FlowPhase.MapInfo && v.phase != "Combat", 2000); R.G.Fair.Fixed = new[] { Array.IndexOf(FairRules.Ids, id) }; R.G.ForceFair(); R.Rafraichis(); yield return 1.5f; R.Accepte(); R.C.botsForOtherSeats = false; yield return 1.5f;
        CombatScreen e = R.E; yield return R.Clique(e.DebugFairStand(0), 0.2f); yield return 0.8f; yield return R.Clique(e.DebugFairPlay, 0.2f); float lim = Film.T + 4; while (e.DebugFairGame < 0 && Film.T < lim) yield return null; if (e.DebugFairId != id) Console.WriteLine("! stand ouvert : " + e.DebugFairId);
        int manche = (int)Film.N("manche", 0); if (Film.O("tirage") != null) R.Met(e, "_fairRng", new System.Random((int)Film.N("tirage", 0))); float tient = Film.N("tient", 2f);
        if (id == "train") { R.Appelle(e, "TrainInit"); R.Met(e, "_trainQ", (int)Film.N("question", 1)); }
        else if (id == "glaces") { R.Appelle(e, "GlaceInit"); R.Met(e, "_glaceRound", manche); }
        else if (id == "bonneteau") { R.Met(e, "_bnRound", manche); R.Appelle(e, "BonnRound", 0f); }
        else if (id == "ascenseur") { R.Appelle(e, "AscInit"); R.Met(e, "_asRound", manche); }
        else if (id == "grandhuit") R.Appelle(e, "HuitInit"); else if (id == "pince") R.Appelle(e, "PinceInit"); else if (id == "marteau") R.Appelle(e, "MartInit"); else if (id == "roue") R.Appelle(e, "RoueInit");
        R.Appelle(e, "Redraw"); yield return Film.Va(id == "bonneteau" ? 1650 : 960, id == "ascenseur" ? 900 : 760, 0.05f); while (e.DebugFairTime < -Film.N("avant", 0f)) yield return null; Cadrage(); Film.Tourne = true; float debut = Film.T; while (e.DebugFairTime < 0) yield return null;
        if (id == "train")
        {
            Console.WriteLine("spectres : " + string.Join(", ", R.Lit<int[]>(e, "_trainSeq").Select(k => k + " " + Deck.Rules.Loc.T(R.Lit<string[]>(typeof(CombatScreen), "TrainNames")[k])))); while (R.Lit<int>(e, "_trainStage") == 0) yield return null; int q = R.Lit<int>(e, "_trainQ"); Console.WriteLine("question à l'image " + Film.Index + ", choix : " + string.Join(", ", R.Lit<int[][]>(e, "_trainOpt")[q]) + ", réponse n° " + (e.DebugTrainGood + 1));
            yield return tient; if (Film.O("repond") != null) { Vector2 p = e.DebugTrainCard(e.DebugTrainGood); yield return R.Clique(p, 0.6f); yield return 1.2f; }
        }
        else if (id == "glaces")
        {
            Console.WriteLine("l'imposteur est le miroir n° " + (e.DebugGlaceImpostor + 1)); float w = 2 * Mathf.PI / Film.N("boucle", 3f), fin = Film.T + Film.N("sec", 6), t0 = Film.T;
            while (Film.T < fin) { float a = (Film.T - t0) * w; Film.Pose(new Vector2(960 + 900 * Mathf.Sin(a), 560 + 420 * Mathf.Sin(2 * a)), false); yield return null; }
        }
        else if (id == "bonneteau") { while (R.Lit<int>(e, "_bnPhase") < 2) yield return null; int d = R.Lit<int>(e, "_bnTooth"); Console.WriteLine("mélangé à l'image " + Film.Index + " ; la dent est sous le gobelet n° " + (R.Lit<int[]>(e, "_bnSlot")[d] + 1) + " ; le Diable montre le n° " + (R.Lit<int>(e, "_bnLure") < 0 ? "aucun" : "" + (R.Lit<int[]>(e, "_bnSlot")[R.Lit<int>(e, "_bnLure")] + 1))); yield return tient; }
        else if (id == "ascenseur") { var nom = R.Lit<string[]>(typeof(CombatScreen), "AscLabel"); Console.WriteLine("étages : " + string.Join(" ", R.Lit<int[]>(e, "_asSeq").Take(3 + manche).Select(k => nom[k]))); while (R.Lit<int>(e, "_asState") == 0) yield return null; Console.WriteLine("à moi à l'image " + Film.Index); yield return tient; }
        else if (id == "grandhuit")
        {
            var voie = R.Lit<int[]>(e, "_ghLaneOf"); var fait = R.Lit<int[]>(e, "_ghDone"); int baffe = (int)Film.N("baffe", -1); float fin = Film.T + Film.N("sec", 9), x = 960; Console.WriteLine("mains : " + string.Join(" ", voie.Take(12)));
            while (Film.T < fin) { int i = Array.IndexOf(fait, 0); if (i < 0) break; int ici = x < 700 ? 0 : x > 1220 ? 2 : 1, but = i == baffe ? voie[i] : ici != voie[i] ? ici : ici == 1 ? (i % 2 == 0 ? 0 : 2) : 1; float veut = but == 0 ? 420 : but == 2 ? 1500 : 960; x = Mathf.MoveTowards(x, veut, 48); Film.Pose(new Vector2(x, 700), false); yield return null; }
        }
        else if (id == "pince")
        {
            int k = 0, glisse = (int)Film.N("glisse", -1); foreach (float but in (Film.O("vise") ?? "1100,900").Split(',').Select(float.Parse))
            {
                yield return Film.Va(but, 620, 0.5f); while (Mathf.Abs(R.Lit<float>(e, "_pzX") - but) > 9 || Mathf.Abs(R.Lit<float>(e, "_pzV")) > 40) yield return null; Console.WriteLine("clic à l'image " + Film.Index); yield return Film.Clic();
                while (R.Lit<int>(e, "_pzState") < 3) yield return null; R.Met(e, "_pzSlip", k == glisse); R.Met(e, "_pzSlipAt", 0.55f); while (R.Lit<int>(e, "_pzState") != 0 && !R.Lit<bool>(e, "_fairSent")) yield return null; Console.WriteLine("lot à l'image " + Film.Index + " : " + e.DebugFairPoints + " points"); k++;
            }
            yield return tient;
        }
        else if (id == "marteau") { foreach (float f in (Film.O("forces") ?? "0.4,0.7,1").Split(',').Select(float.Parse)) { while (R.Lit<int>(e, "_mtState") != 0) yield return null; yield return 0.35f; float av = 0; while (true) { float p = (float)R.Appelle(e, "MartNeedle", e.DebugFairTime); if (p >= f - 0.045f && p > av && p < f + 0.05f) break; av = p; yield return null; } Console.WriteLine("frappe à l'image " + Film.Index); yield return Film.Clic(); } yield return tient; }
        else if (id == "roue")
        {
            foreach (int c in (Film.O("cases") ?? "4,0").Split(',').Select(int.Parse))
            {
                while (R.Lit<int>(e, "_rwState") != 0) yield return null; R.Met(e, "_rwFlick", -1f); yield return 0.7f; float veut = (12 - c) % 12 * 30f; while (true) { float m = Mathf.Repeat((float)R.Appelle(e, "RoueAngle", e.DebugFairTime) + R.Lit<float>(e, "_rwSpeed") * (0.45f + 1 / 60f) - veut + 180f, 360f) - 180f; if (Mathf.Abs(m) < 5f) break; yield return null; } Console.WriteLine("frein à l'image " + Film.Index); yield return Film.Clic(); while (R.Lit<int>(e, "_rwState") != 2) yield return null;
            }
            yield return tient;
        }
        Film.Tourne = false;
    }
}
