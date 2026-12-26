// Les plans des captures d'écran de la page Steam (captures.sh, captures.txt) : l'écran entier du jeu, un instant bien choisi, rien de caché.
using System; using System.Collections; using System.Collections.Generic; using System.Linq; using UnityEngine; using Deck.UI; using Deck.Authority; using Deck.Rules.Arcana; using Deck.Rules.Flow;
using PlayerView = Deck.Authority.PlayerView;
public static partial class Plans
{
    /// <summary>La Boîte de Schrödinger change toutes les cartes en chats : jamais par hasard dans une capture (--chats 1 : exprès). Ce réglage n'existe pas avant la bêta 16.</summary>
    static void SansChats() { try { R.Met(typeof(ArcanaGame), "CatsOdds", 0); } catch (Exception) { } }
    /// <summary>La grande carte vue par le Chef : lui seul voit les cases autour, et chacun a tracé sa route au feutre. --traits « siège:x/y;x/y…|… » en centièmes de case, ou @fichier.</summary>
    public static IEnumerator Boussole()
    {
        SansChats(); yield return Jusqua(Film.O("heros", "rat"), Carrefour, 30000, (int)Film.N("possede", 1)); R.C.botsForOtherSeats = false; R.G.Grid.Appoint((int)Film.N("chef", R.Moi)); foreach (var l in R.G.Run.Party) l.InPrison = false; R.Rafraichis();
        var g = Vue(R.Moi).flow.grid; Console.WriteLine("table en " + g.x + "," + g.y + " sur " + g.n + "x" + g.rows + ", étage " + g.floor + " " + g.floorName + ", chef " + g.chief + ", directions " + string.Join("/", g.dirs) + ", je suis " + R.Moi);
        for (int i = 0; i < 12; i++) { yield return Tranquille(0.4f); R.E.DebugSkipArrival(); R.E.DebugCloseMemory(); if (R.E.DebugPvShown) yield return R.Clique(new Vector2(1835, 950), 0.2f); }
        string traits = Film.O("traits") ?? ""; if (traits.StartsWith("@")) traits = System.IO.File.ReadAllText(traits.Substring(1));
        foreach (string t in traits.Trim().Split('|', StringSplitOptions.RemoveEmptyEntries)) { var z = t.Split(':'); var pts = z[1].Split(';', '/').Select(int.Parse).ToList(); bool ok = R.C.SubmitAs(PlayerIntent.MapDraw(int.Parse(z[0]), pts)); if (!ok) Console.WriteLine("! trait refusé " + t); }
        R.Rafraichis(); yield return Tranquille(1f); Cadrage(); int d = (int)Film.N("dir", g.dirs.FirstOrDefault()); Vector2 p = R.E.DebugTargetStage("grid:dir" + d); Console.WriteLine("flèche " + d + " en " + p); Film.Tourne = true; if (Film.O("souris") == null && p.x > -900) yield return Film.Va(p.x + Film.N("dx", 0), p.y + Film.N("dy", 0), 0.4f); yield return Tranquille(Film.N("sec", 2)); Film.Tourne = false;
    }
    /// <summary>Après un combat gagné : les paquets de trois cartes, la souris sur l'un d'eux (--paquet).</summary>
    public static IEnumerator Butin()
    {
        SansChats(); yield return Table(Film.O("rencontre", "ch1_b"), Film.O("heros", "rat"), null, Film.N("attente", 3.4f), (int)Film.N("possede", 3), (int)Film.N("pas-carte", 6)); for (int i = 0; i < 20 && R.E.DebugInkOpenShown; i++) yield return 0.2f; LocalGameController.BotPace = 9999; foreach (var f in R.K.Foes) f.Hp = 1; R.Main(R.Moi, 6, "cierge_noir", "petard+", "braise+", "seisme"); R.Je.Armor = 30; R.Rafraichis(); yield return Tranquille(0.6f);
        string coup = Film.O("coup") ?? "petard+"; yield return Joue(coup, 1); for (int i = 0; i < 60 && R.E.DebugTargetStage("reward:0").x < -900; i++) { yield return Tranquille(0.3f); if (R.E.DebugPvShown) yield return R.Clique(new Vector2(1835, 950), 0.2f); } yield return Tranquille(1.5f); for (int i = 0; i < 5; i++) Console.WriteLine("paquet " + i + " en " + R.E.DebugTargetStage("reward:" + i));
        Cadrage(); Film.Tourne = true; Vector2 p = R.E.DebugTargetStage("reward:" + (int)Film.N("paquet", 1)); if (p.x > -900) yield return Film.Va(p.x + Film.N("dx", 0), p.y + Film.N("dy", 0), 0.5f); yield return Tranquille(Film.N("sec", 2)); Film.Tourne = false;
    }
}
