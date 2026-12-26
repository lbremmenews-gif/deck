// Les mises en scène des vidéos verticales (Docs/reseaux/videos) : le vrai jeu, ses vrais écrans, mais c'est nous qui décidons du moment où les choses arrivent.
// Se copie à côté des autres Plans*.cs de la caméra du nuage avant de compiler (voir LISEZMOI.md de ce dossier).
using System; using System.Collections; using System.Collections.Generic; using System.Linq; using System.Reflection; using UnityEngine; using Deck.UI; using Deck.Authority; using Deck.Rules.Arcana; using Deck.Rules.Flow;
public static partial class Plans
{
    const BindingFlags Cache = BindingFlags.NonPublic | BindingFlags.Instance;
    static T Dedans<T>(object o, string champ) { for (Type t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(champ, Cache); if (f != null) return (T)f.GetValue(o); } throw new Exception("champ absent : " + champ); }
    static void Range(object o, string champ, object v) { for (Type t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(champ, Cache); if (f != null) { f.SetValue(o, v); return; } } throw new Exception("champ absent : " + champ); }
    /// <summary>« image:siège:texte|… » : ce que chacun crie, à l'image dite.</summary>
    sealed class Cris
    {
        readonly List<(int image, int siege, string texte)> _liste = new List<(int, int, string)>(); readonly LiveGame _jeu; readonly MethodInfo _crie = typeof(LiveGame).GetMethod("Bark", Cache); int _fait;
        public Cris(LiveGame jeu, string texte) { _jeu = jeu; foreach (string x in (texte ?? "").Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries)) { var q = x.Split(new[] { ':' }, 3); _liste.Add((int.Parse(q[0]), int.Parse(q[1]), q[2])); } }
        public void Suit() { while (_fait < _liste.Count && Film.Index >= _liste[_fait].image) { _crie.Invoke(_jeu, new object[] { _liste[_fait].siege, _liste[_fait].texte }); _fait++; } }
    }
    /// <summary>La statue du couloir de gauche, mise en scène. --clins « distance/yeux ouverts/yeux fermés,… » (secondes) ; --cris « image:siège:texte|… » ; --muets : les sièges qui ne crient que ce qu'on écrit. À la fin elle touche, sauf --touche 0.</summary>
    public static IEnumerator Couloir()
    {
        yield return LanceLive("statue"); var g = (LiveStatue)R.G.LiveNow; Vector2 p = new Vector2(Film.N("mx", 30), Film.N("my", 1075)); Film.Pose(p, false);
        foreach (string x in Film.O("muets", "1").Split(',')) { int k = int.Parse(x); Dedans<float[]>(g, "_botLazy")[k] = 1e9f; Dedans<bool[]>(g, "_botOpen")[k] = false; } Dedans<int[]>(g, "_botSide")[2] = 1;
        var cris = new Cris(g, Film.O("cris")); var clins = Film.O("clins", "74/2.2/0.8,46/2.2/0.8,20/2.7/0.8").Split(',').Select(x => x.Split('/').Select(float.Parse).ToArray()).ToArray();
        g.Dist[0] = clins[0][0]; yield return 1.2f; g.Dist[0] = clins[0][0]; Cadrage(); Film.Tourne = true;
        for (int i = 0; i < clins.Length; i++)
        {
            Film.Repere("ouvre " + clins[i][0]); Console.WriteLine("ouvre " + clins[i][0] + " à l'image " + Film.Index); Film.Pose(p, true); float fin = Film.T + clins[i][1]; Dedans<float[]>(g, "_wet")[R.Moi] = clins[i].Length > 3 ? clins[i][3] : 1f;
            while (Film.T < fin) { g.Dist[0] = clins[i][0]; g.Dist[1] = Math.Max(g.Dist[1], 60f); cris.Suit(); yield return null; }
            Console.WriteLine("ferme à l'image " + Film.Index); Film.Pose(p, false); fin = Film.T + clins[i][2]; while (Film.T < fin) { g.Dist[0] = clins[i][0]; g.Dist[1] = Math.Max(g.Dist[1], 60f); cris.Suit(); yield return null; }
        }
        if (Film.O("touche") != "0") { Console.WriteLine("touche à l'image " + Film.Index); g.Dist[0] = 0.01f; }
        float reste = Film.T + Film.N("apres", 2.5f); while (Film.T < reste) { cris.Suit(); yield return null; } Film.Tourne = false;
    }
    /// <summary>Le salon où un objet change. --objets « 0,5,2 » : ce qui change à chaque salon (0 portrait, 1 porte, 2 horloge, 3 chat, 4 lampe, 5 vase, 6 fenêtre, 7 livres, 8 bocal) ; --faux « 6,3,7 » : le faux souvenir ; --etat « 000000000 » : l'état de départ ;
    /// --dupe « -1,2,3 » : qui a le faux souvenir ; --votes « siège.objet.secondes,…;… » : ce que chacun montre, salon par salon.</summary>
    public static IEnumerator Salon()
    {
        yield return LanceLive("mandela"); var g = (LiveMandela)R.G.LiveNow; Film.Pose(new Vector2(Film.N("mx", 1915), Film.N("my", 1075)), false);
        int[] objets = Film.O("objets", "0,5,2").Split(',').Select(int.Parse).ToArray(), faux = Film.O("faux", "6,3,7").Split(',').Select(int.Parse).ToArray(), dupe = Film.O("dupe", "-1,2,2").Split(',').Select(int.Parse).ToArray(); string etat = Film.O("etat", "000000000");
        var votes = Film.O("votes", "").Split(';').Select(x => x.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(y => y.Split('.')).ToList()).ToList();
        var ordre = Dedans<List<int>>(g, "_order"); ordre.Clear(); for (int i = 0; i < 3; i++) { ordre.Add(objets[i]); ordre.Add(faux[i]); } for (int i = 0; i < LiveMandela.Things; i++) if (!ordre.Contains(i)) ordre.Add(i); while (ordre.Count < LiveMandela.Things) ordre.Add(ordre[0]);
        var avant = Dedans<bool[]>(g, "_was"); for (int i = 0; i < avant.Length; i++) avant[i] = etat[i] == '1'; typeof(LiveMandela).GetMethod("Look", Cache).Invoke(g, null);
        var at = Dedans<float[]>(g, "_botAt"); int salon = -1, phase = -1; float debut = 0f; Cadrage(); Film.Tourne = true; float fin = Film.T + Film.N("sec", 58);
        while (Film.T < fin && R.G.LiveNow != null)
        {
            int r = Dedans<int>(g, "_round"); if (r != salon) { salon = r; Range(g, "_fool", dupe[r]); }
            if (g.Phase != phase) { phase = g.Phase; debut = Film.T; Console.WriteLine("salon " + (salon + 1) + ", phase " + phase + " à l'image " + Film.Index); }
            for (int k = 0; k < at.Length; k++) at[k] = 1e9f;
            if (phase == 2 && salon < votes.Count) foreach (var v in votes[salon]) if (Film.T - debut >= float.Parse(v[2]) / 10f && Film.T - debut < float.Parse(v[2]) / 10f + 0.05f) g.Input(int.Parse(v[0]), new LiveInput { act = int.Parse(v[1]) });
            yield return null;
        }
        Film.Tourne = false;
    }
}
