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
    /// <summary>« Un seul tour » : un même combat raconté en plusieurs prises, vu chaque fois par un autre joueur ; les PV du gardien se suivent d'une prise à l'autre.
    /// --rencontre, --heros, --possede, --main « a,b+ », --energie, --forge, --ombre 1, --pouvoirs « ZeroTwice=1 » ; --pv et --pvmax : ce qui reste à l'ange, et le total de sa barre ; --yeux : ceux que Gabriel garde ouverts ; --vies : les PV des quatre ; --frappe : le coup qu'il prépare, sur tout le monde ; --vise 1 : il est déjà « visé » par le siège du Crapaud (dégâts doublés pour ses alliés).
    /// --joue : « @n » attend l'image n ; « carte », « carte+:0 » ou « carte:0:0.4 » joue une carte (cible, vitesse) ; « autres » ; « va/x/y/s » promène la souris ; « survole/carte/s » la pose sur une carte ; « bouton/s » la mène au bouton rouge du possédé ; « clic » ; « suit/3.4 » : la caméra suit la souris ;
    /// « table » : les trois autres finissent leur tour ; « main/a/b+ » change la main (celle du révélé pendant le duel). Écrit dans le journal chaque changement de PV, avec son image.</summary>
    public static IEnumerator Tour()
    {
        R.Reglages(); yield return Table(Film.O("rencontre", "ch1_boss"), Film.O("heros", "rat"), null, Film.N("attente", 3.2f), (int)Film.N("possede", -1), (int)Film.N("pas-carte", 6)); R.C.botsForOtherSeats = false; LocalGameController.BotPace = 9999;
        HeroUnit h = R.Je; R.Main(R.Moi, (int)Film.N("energie", 9), Film.O("main", "epee").Split(',')); h.Forge = (int)Film.N("forge", h.Forge); if (Film.O("ombre") != null) h.Shadow = Film.O("ombre") == "1";
        foreach (string q in (Film.O("pouvoirs") ?? "").Split(',').Where(x => x.Length > 0)) h.Powers[(PassiveKind)Enum.Parse(typeof(PassiveKind), q.Split('=')[0])] = int.Parse(q.Split('=')[1]);
        h.Fioles.Clear(); FoeUnit ange = R.K.Foes[0]; ange.SummonsDone = 99; ange.MaxHp = (int)Film.N("pvmax", 400); ange.Hp = (int)Film.N("pv", ange.MaxHp); if (Film.O("frappe") != null) { ange.Intent = new Move { Op = MoveOp.AttackAll, Amount = (int)Film.N("frappe", 40) }; ange.IntentTarget = -1; } if (Film.O("entailles") != null) ange.Marks[(int)Suit.Epee] = (int)Film.N("entailles", 0);
        if (Film.O("yeux") != null) ange.Counter = (int)Film.N("yeux", 0); if (Film.O("vies") != null) { var vs = Film.O("vies").Split(',').Select(int.Parse).ToArray(); for (int i = 0; i < R.K.Heroes.Count && i < vs.Length; i++) R.K.Heroes[i].Hp = vs[i]; }
        if (Film.O("vise") != null) { HeroUnit crapaud = R.K.Heroes.First(x => x.Class.Id == "crapaud"); ange.ExposedBy = crapaud.Id; }
        Console.WriteLine("sièges : " + string.Join(", ", R.K.Heroes.Select(x => x.Id + " " + x.Class.Id + (x.Possessed ? " (possédé)" : ""))) + " ; ange " + ange.Def.Id + " " + ange.Hp + "/" + ange.MaxHp);
        R.Rafraichis(); yield return Tranquille(0.9f); Cadrage(); int vu = ange.Hp; string traces = ""; float suit = 0f, large = Film.Souris.x; Film.Tourne = true;
        Moteur.EachFrame.Add(() => { if (FilmPlayer.Playing) { FilmPlayer.Stop(); R.C.Ui.SkipCinematic(); } if (!Film.Tourne) return; if (suit > 0f) { large += (Film.Souris.x - large) * 0.14f; Cadre.Coupe(large, 540, suit); } else large = Film.Souris.x; int q = R.G.Duel != null ? R.G.Duel.Rogue.Hp : ange.Hp; string w = string.Join("/", ange.Marks) + ", yeux " + ange.Counter + ", énergie " + R.Je.Energy; if (q != vu || w != traces) { vu = q; traces = w; Console.WriteLine("pv " + q + " à l'image " + Film.Index + " (marques " + w + ")"); } });
        foreach (string pas in (Film.O("joue") ?? "").Split(',').Where(x => x.Length > 0))
        {
            string[] m = pas.Split('/');
            if (pas[0] == '@') { int but = int.Parse(pas.Substring(1)); if (Film.Index > but) Console.WriteLine("! en retard de " + (Film.Index - but) + " images sur " + pas); while (Film.Index < but) { SansBandeau(); yield return null; } }
            else if (pas == "autres") R.C.StepOthers(R.Moi); else if (pas == "clic") { Console.WriteLine("clic à l'image " + Film.Index); yield return Film.Clic(); }
            else if (pas == "table") { foreach (int q in R.C.Authority.Players) if (q != R.Moi) R.Finit(q); }
            else if (m[0] == "suit") suit = float.Parse(m[1]); // la caméra suit la souris (grossissement ; 0 : elle s'arrête)
            else if (m[0] == "va") yield return Film.Va(float.Parse(m[1]), float.Parse(m[2]), float.Parse(m[3]));
            else if (m[0] == "survole") { Vector2 p = R.E.DebugHandPosNow(R.Place(m[1])); Console.WriteLine("carte " + m[1] + " en " + p.x.ToString("0") + "," + p.y.ToString("0")); yield return Film.Va(p.x, p.y, float.Parse(m[2])); }
            else if (m[0] == "bouton") { Vector2 p = R.E.DebugTargetStage("reveal"); Console.WriteLine("bouton « " + R.E.DebugRevealLabel + " » en " + p.x.ToString("0") + "," + p.y.ToString("0")); yield return Film.Va(p.x, p.y, float.Parse(m[1])); }
            else if (m[0] == "main") { HeroUnit x = R.G.Duel != null && R.G.Run.Possessed == R.Moi ? R.G.Duel.Rogue : R.Je; x.Hand.Clear(); foreach (string id in m.Skip(1)) x.Hand.Add(R.Carte(id.TrimEnd('+'), id.EndsWith("+"))); R.Rafraichis(); }
            else { string[] c = pas.Split(':'); Console.WriteLine("joue " + c[0] + " à l'image " + Film.Index); yield return Joue(c[0], c.Length > 1 ? int.Parse(c[1]) : -1, c.Length > 2 ? float.Parse(c[2]) : Film.N("vite", 0.5f)); }
        }
        yield return Tranquille(Film.N("apres", 1f)); Film.Tourne = false; Console.WriteLine("fin à l'image " + Film.Index + " : ange " + ange.Hp + "/" + ange.MaxHp + (R.G.Duel != null ? ", révélé " + R.G.Duel.Rogue.Hp + "/" + R.G.Duel.Rogue.MaxHp : ""));
    }
    /// <summary>Un événement où l'on choisit : --id, puis --carte siège (désigner un héros) ou --reponse n ; la souris part de --depart x/y, y va en --geste secondes, à l'image --quand, et clique. --heros : celui qui joue (on ne se désigne pas soi-même partout). --bots 1 : les autres votent aussitôt après.</summary>
    public static IEnumerator EvtVote()
    {
        yield return Jusqua(Film.O("heros", "hibou"), v => v.hasFlow && v.flow.phase != (int)FlowPhase.Bag && v.phase != "Combat", 2000); R.C.botsForOtherSeats = false; R.G.ForceEvent(Film.O("id", "lune")); R.Rafraichis(); yield return 1.2f; R.Accepte(); yield return 0.6f;
        Vector2 ok = R.E.DebugTargetStage("silence:ok"); if (ok.x > -900) { yield return R.Clique(ok, 0.2f); yield return 0.8f; } var de = (Film.O("depart") ?? "1300/980").Split('/').Select(float.Parse).ToArray(); yield return Film.Va(de[0], de[1], 0.05f); yield return 0.5f; Cadrage(); Film.Tourne = true;
        Vector2 p = new Vector2(-999, -999); if (Film.O("carte") != null) R.E.DebugVoteCards.TryGetValue((int)Film.N("carte", 0), out p); else p = R.E.DebugTargetStage("event:" + (int)Film.N("reponse", 0)); Console.WriteLine("cartes : " + string.Join(", ", R.E.DebugVoteCards.Select(k => k.Key + " en " + k.Value)) + " ; je clique en " + p);
        float geste = Film.N("geste", 0.35f); int but = (int)Film.N("quand", 40); while (Film.Index < but - (int)(geste * 60)) yield return null; if (p.x > -900) { yield return Film.Va(p.x, p.y, geste); Console.WriteLine("clic à l'image " + Film.Index); yield return Film.Clic(); } if (Film.O("bots") == "1") R.C.StepOthers(R.Moi); yield return Film.N("apres", 1f); Film.Tourne = false;
    }
    static Transform Trouve(Transform t, string nom) { if (t.name == nom) return t; for (int i = 0; i < t.childCount; i++) { Transform r = Trouve(t.GetChild(i), nom); if (r != null) return r; } return null; }
    /// <summary>La Zone 51, mise en scène. Tous les sièges font ce qu'on écrit (0 Rat, 1 Crapaud, 2 Hibou, 3 Serpent), le jeu fait le reste (repérés, sauvés, sirène).
    /// --vue : le siège qu'on filme ; --x « 40,30,20,10 » : où en est chacun au départ ; --tours « 3,0,1,1 » : qui a les jumelles, tour après tour ; --allume 1 : la lumière est déjà allumée ;
    /// --ordre : « image:court/0,1,2 » (ceux-là courent, les autres se cachent) ; « image:lumiere » (elle change ; les jumelles préviennent 1,1 s avant) ; « image:cri/3/STOP ! » ; « image:x/1/92 » ; « image:vite/2.5 » (tout le monde court plus vite) ;
    /// --suit « zoom/y/avance » : la caméra suit la troupe (ou seulement les sièges « 0+2+3 » d'un quatrième nombre ; « zoom/y/=720 » : elle ne bouge pas) ; « image:cam/zoom/y/avance » : une coupe franche vers un autre cadre.</summary>
    public static IEnumerator Zone()
    {
        yield return LanceLive("zone51"); var g = (LiveZone)R.G.LiveNow; R.C.botsForOtherSeats = false; int vue = (int)Film.N("vue", 0); if (vue != R.Moi) { R.C.SelectSeat(vue); R.E.DebugDismissNotice(); }
        var x = Dedans<float[]>(g, "_x"); var tours = Dedans<List<int>>(g, "_turns"); var t0 = Film.O("tours", "3,0,1,2").Split(',').Select(int.Parse).ToArray(); for (int i = 0; i < tours.Count; i++) tours[i] = t0[i % t0.Length]; Range(g, "_watch", 0);
        var pas = (Film.O("ordre") ?? "").Split('|').Where(q => q.Length > 0).Select(q => (image: int.Parse(q.Split(':')[0]), quoi: q.Substring(q.IndexOf(':') + 1).Split('/'))).OrderBy(q => q.image).ToList();
        var court = new HashSet<int>((Film.O("court") ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(int.Parse)); var crie = typeof(LiveGame).GetMethod("Bark", Cache); Vector2 souris = new Vector2(Film.N("mx", 1915), Film.N("my", 1075)); float vite = LiveZone.RunSeconds;
        var depart = Film.O("x", "40,30,20,10").Split(',').Select(float.Parse).ToArray(); Action pose = () => { for (int k = 0; k < x.Length; k++) x[k] = depart[k]; };
        Action main = () => { for (int k = 0; k < x.Length; k++) g.Input(k, new LiveInput { held = court.Contains(k), x = souris.x, y = souris.y }); Film.Pose(souris, court.Contains(vue)); };
        // la mise en place : la lumière voulue, chacun à sa place, assez longtemps pour que tout soit posé
        Range(g, "_next", Film.O("allume") == "1" ? g.T : 1e9f); for (int i = 0; i < 70; i++) { pose(); main(); if (i > 2) Range(g, "_next", 1e9f); yield return null; }
        Transform aide = Trouve(R.E.transform, "Aide"); if (aide != null) { aide.parent.GetChild(aide.GetSiblingIndex() + 1).gameObject.SetActive(false); aide.gameObject.SetActive(false); } // « Clic droit : … » : coupé en deux par nos cadres serrés
        string[] suit = Film.O("suit")?.Split('/'); float cx = -1f; float[] de = { 424, 354, 284, 214 }, vers = { 1620, 1578, 1536, 1494 };
        Action cadre = () =>
        {
            if (suit == null) return; if (suit[2][0] == '=') { Cadre.Coupe(float.Parse(suit[2].Substring(1)), float.Parse(suit[1]), float.Parse(suit[0])); return; } // « =720 » : la caméra ne bouge pas
            float but = 0f; int n = 0; for (int k = 0; k < x.Length; k++) if (suit.Length < 4 || suit[3].Split('+').Select(int.Parse).Contains(k)) { but += Mathf.Lerp(de[k], vers[k], x[k] / 100f); n++; }
            but = but / n + float.Parse(suit[2]); cx = cx < 0f ? but : cx + (but - cx) * 0.12f; Cadre.Coupe(cx, float.Parse(suit[1]), float.Parse(suit[0]));
        };
        Cadrage(); cadre(); Film.Tourne = true; float fin = Film.T + Film.N("sec", 10); int fait = 0, etat = -1, bascules = 0; bool avant = g.Light; var lampe = pas.Where(q => q.quoi[0] == "lumiere").Select(q => q.image).ToList();
        while (Film.T < fin && R.G.LiveNow != null)
        {
            if (g.Light != avant) { avant = g.Light; bascules++; } // la prochaine bascule de la lumière est écrite d'avance : les jumelles la voient venir
            Range(g, "_next", bascules < lampe.Count ? g.T + Math.Max(0, lampe[bascules] - Film.Index) / 60f : 1e9f);
            while (fait < pas.Count && Film.Index >= pas[fait].image)
            {
                var q = pas[fait++].quoi; if (q[0] == "court") { court.Clear(); foreach (string k in q[1].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)) court.Add(int.Parse(k)); }
                else if (q[0] == "cri") crie.Invoke(g, new object[] { int.Parse(q[1]), q[2] }); else if (q[0] == "x") x[int.Parse(q[1])] = float.Parse(q[2]); else if (q[0] == "cam") { suit = q.Skip(1).ToArray(); cx = -1f; } else if (q[0] == "vite") LiveZone.RunSeconds = vite / float.Parse(q[1]);
            }
            main(); cadre(); yield return null; int e = (g.Light ? 1 : 0) + 2 * Dedans<int>(g, "_caught"); if (e != etat) { etat = e; Console.WriteLine("lumière " + g.Light + ", repérés " + e / 2 + " à l'image " + Film.Index + " ; " + string.Join(" / ", x.Select(q => q.ToString("0")))); }
        }
        LiveZone.RunSeconds = vite; Film.Tourne = false;
    }
    /// <summary>Le trône (Plans.Page.cs) : le possédé tient Melchisedec. Il a en plus la Force dite par --force, pour que ses coups se voient à travers l'Armure.</summary>
    public static IEnumerator TroneFort()
    {
        var e = Trone(); int n = (int)Film.N("force", 5);
        while (e.MoveNext()) { if (R.C != null && R.G != null && R.G.Final && R.K != null) foreach (var f in R.K.Foes) f.Force = n; yield return e.Current; }
    }
    /// <summary>La Révélation (Plans.Lieux.cs), avec le possédé qu'on veut : --possede siège (0, le Rat), --vu siège du héros loyal qui regarde (2, le Hibou).</summary>
    public static IEnumerator ReveleQui()
    {
        int poss = (int)Film.N("possede", 0), vu = (int)Film.N("vu", 2); yield return R.Partie(Graine, Film.O("heros", "hibou"), true, poss); R.Reglages();
        bool ok = R.C.AdvanceUntil(poss, v => { bool s = v.over || v.phase == "Combat" && !v.endedTurn && v.hand.Count > 0 && v.hasFlow && v.flow.grid != null && v.flow.grid.canReveal; if (!s) R.Immortels(true); return s; }, 60000);
        Console.WriteLine("révélation possible : " + ok + ", possédé " + R.G.Run.Possessed); R.C.SelectSeat(vu); yield return 1.5f; R.Accepte(); yield return 1f; Cadrage(); Film.Tourne = true; yield return 0.5f;
        bool b = R.C.SubmitAs(PlayerIntent.Flow(poss, Deck.Rules.Flow.IntentKind.Reveal, 0, 0, 0)); R.C.SelectSeat(vu); Console.WriteLine("se révèle : " + b + ", duel " + (R.G.Duel != null));
        for (int i = 0; i < 40; i++) { yield return 0.1f; if (FilmPlayer.Playing) FilmPlayer.Stop(); R.C.Ui.SkipCinematic(); }
        yield return 1.5f; for (int i = 0; i < 12; i++) { R.C.StepAll(); yield return 0.5f; } yield return 2f; Film.Tourne = false;
    }
}
