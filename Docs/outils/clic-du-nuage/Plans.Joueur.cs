// Une partie entière comme chez un joueur (à lancer par joueur.sh). Aucun argument « -deck-… » : le jeu ne sait pas qu'on l'essaie, il montre tout ce que
// les autres essais coupent : l'aide de Salem, l'entracte, les avis de cartes améliorées, l'arrivée des anges, les bandeaux, les mini-jeux en temps réel,
// les robots qui attendent mon tour. Mon siège est tenu par un joueur qui prend son temps : il lit une page deux secondes, puis clique son bouton à la souris ;
// en combat, un geste par seconde (les choix sont ceux des robots).
//   nuage Joueur --parle --graine 7 --heros serpent [--langue de] [--max 900] [--croise 1] [--photos 5] [--finales 2] [--pages 2] [--souvenir 1] [--evenements fez,cene] [--prison 1] [--revelation 1] [--tribunal 1] [--fort 1]
// Il dit ce qui cloche (« ÉCHEC »), et combien de temps le joueur attend.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Deck.Authority;
using Deck.Rules.Flow;
using Deck.UI;

public static partial class Plans { public static IEnumerator Joueur() => UnJoueur.Joue(); }

public static class UnJoueur
{
    /// <summary>Son siège : seul avec trois robots, ou à une table en ligne (Plans.JoueurEnLigne.cs).</summary>
    private static readonly Siege C = new Siege();
    private static CombatScreen Ecran => C.Ui != null ? C.Ui.Combat : null;
    private static float Heure => Time.unscaledTime;
    private static int _echecs; private static readonly HashSet<string> _dits = new HashSet<string>();
    private static void Dit(string s) => Console.WriteLine("[JOUEUR] " + Heure.ToString("0.0").PadLeft(6) + " s : " + s);
    private static void Echec(string s) { if (!_dits.Add(Regex.Replace(s, "[0-9]+", "#"))) return; _echecs++; Dit("ÉCHEC : " + s); Film.Photo("echec_" + _echecs); }

    private static PlayerView _vue; private static int _vueA = -9;
    private static PlayerView Vue { get { if (Time.frameCount - _vueA >= 3) { _vueA = Time.frameCount; _vue = C.Vue; } return _vue; } }
    private static FlowPhase Phase => Vue != null && Vue.hasFlow ? (FlowPhase)Vue.flow.phase : FlowPhase.Bag;
    private static bool Combat => Vue != null && Vue.phase == "Combat" && !Vue.over;
    private static string Spectacle => FilmPlayer.Playing ? "film " + FilmPlayer.Current : C.Ui.CinematicPlaying ? "la possession" : C.Ui.Entracte != null ? "l'entracte" : Ecran != null && Ecran.TrophyOpen ? "le trophée" : Ecran != null && Ecran.DebugAbductionOpen ? "la soucoupe" : "";

    // ------------------------------------------------------------------ la partie

    public static IEnumerator Joue()
    {
        Moteur.EachFrame.Clear(); InputSystem.devices.Clear(); InputSystem.devices.Add(Mouse.current); InputSystem.devices.Add(Keyboard.current); Moteur.EachFrame.Add(InputSystem.Flush); Croise.Branche();
        UnityEngine.Video.VideoPlayer.Duree = Film.N("film", 4f);   // pas de vidéo dans le nuage : un film est un écran d'encre de quatre secondes
        ArcanaAuthority.GrandMapMode = true; GameLaunch.Solo(true, Film.O("heros", "rat"));
        Plateau.Partie((int)Film.N("graine", 3), true); return LaPartie();
    }

    /// <summary>La partie elle-même, d'un bout à l'autre.</summary>
    internal static IEnumerator LaPartie()
    {
        if (Film.N("prison", 0f) > 0f) ArcanaGame.PrisonOdds = 1; if (Film.N("revelation", 0f) > 0f) ArcanaGame.BotsReveal = false;
        float max = Film.N("max", 5400), dit = 0f; var montre = System.Diagnostics.Stopwatch.StartNew(); IEnumerator geste = null; float fin = -1f;
        while (!Application.Fini && Heure < max)
        {
            Surveille();
            if (geste != null) { if (!geste.MoveNext()) geste = null; }
            else geste = Decide();
            if (C.Prete && C.Over && fin < 0f) { fin = Heure; Dit("la partie est finie"); }
            if (fin >= 0f && Heure - fin > 14f) break;
            if (_bloque || _juge && Heure > _jugeA + 48f) break;   // --tribunal : on est venu voir ce qui suit le verdict
            yield return null;
            if (Heure > dit + 60f) { dit = Heure; Dit("(" + montre.Elapsed.TotalSeconds.ToString("0") + " s de calcul)"); }
        }
        Film.Photo("zz_dernier_ecran");
        System.IO.Directory.CreateDirectory(Application.persistentDataPath); LocBoot.DumpMissing();
        Dit("temps : " + string.Join(", ", _temps.OrderByDescending(p => p.Value).Select(p => p.Key + " " + (p.Value / 60f).ToString("0.0") + " min")));
        if (_attentes.Count > 0) Dit("en combat, du dernier geste à la main suivante : " + _attentes.Average().ToString("0.0") + " s en moyenne, " + _attentes.Max().ToString("0.0") + " s au plus, sur " + _attentes.Count + " tours");
        Croise.Bilan();
        Dit("fin : " + (C.Over ? "partie finie" : _bloque ? "BLOQUÉE" : "partie coupée") + ", " + _echecs + " échecs, " + Moteur.Errors + " erreurs du jeu");
    }

    // ------------------------------------------------------------------ ce qu'il regarde

    private static string _clef = ""; private static float _photo1 = -1f, _photo2 = -1f, _photoSuite; private static int _photos; private static bool _sale;
    private static readonly Dictionary<string, float> _temps = new Dictionary<string, float>(); private static readonly List<float> _attentes = new List<float>(); private static float _finTour = -1f;

    private static void Surveille()
    {
        CombatScreen e = Ecran; if (e == null || Vue == null) return;
        string film = Spectacle, mess = e.DebugMess();
        if (mess != "" && !_sale) Echec(mess); _sale = mess != "";
        string evt = Vue.hasFlow && Phase == FlowPhase.Event ? Vue.flow.evt.id : "", page = Page(out _);
        string ou = film != "" ? film : Combat ? "combat, tour " + Vue.flow.combat.round : Phase + (evt != "" ? " " + evt : "") + (e.DebugLiveId != "" ? " " + e.DebugLiveId : "") + (_piece != "" && Phase == FlowPhase.Hotel ? " " + _piece : "");
        string clef = ou + (page != "" ? " · " + page : "");
        string genre = film.StartsWith("film") ? "films" : film != "" ? film : page != "" ? "pages à lire" : Combat ? (C.AMoi ? "mes tours" : "tours des autres") : e.DebugLiveId != "" ? "mini-jeux" : "la carte, les choix";
        _temps[genre] = (_temps.TryGetValue(genre, out float s) ? s : 0f) + Time.unscaledDeltaTime;
        if (Combat && film == "")
        {
            bool moi = C.AMoi;
            if (!moi && _finTour < 0f) _finTour = Heure; if (moi && _finTour >= 0f) { _attentes.Add(Heure - _finTour); _finTour = -1f; }
        }
        else _finTour = -1f;
        // un écran neuf hors combat : le joueur le regarde avant de choisir (au moins 2,4 s), le dernier coup et la feuille de Victoire compris (6 s)
        if (clef != _clef && !Combat) _agi = Mathf.Max(_agi, Heure + (Phase == FlowPhase.Reward && page == "" ? 3.6f : 0f));
        bool nouvelle = clef != _clef;
        if (nouvelle) { _clef = clef; Dit(clef); _photo1 = Heure + 0.45f; _photo2 = Heure + 1.7f; _photoSuite = Heure + Film.N("photos", 6f); }
        if (_photo1 > 0f && Heure >= _photo1) { _photo1 = -1f; Prends(); } if (_photo2 > 0f && Heure >= _photo2) { _photo2 = -1f; Prends(); }
        if (Heure >= _photoSuite) { _photoSuite = Heure + Film.N("photos", 6f); Prends(); }
        // --finales 2 : les deux premières fins de combat image par image (tous les cinquièmes de seconde, pendant six secondes) : le dernier coup, puis la page d'après
        bool combat = Combat && film == ""; if (_combattait && !Combat && _finales < (int)Film.N("finales", 0f)) { _finales++; _finaleJusqu = Heure + (Offre() ? 16f : 6f); _finaleA = Heure; } _combattait = combat || (_combattait && Combat);
        // --pages 2 : pareil pour les deux premières pages à lire (rideau qui s'ouvre, chapeau qui tombe…), pendant quatre secondes
        if (nouvelle && page != "" && page != "Salem" && _pagesVues < (int)Film.N("pages", 0f)) { _pagesVues++; _pageJusqu = Heure + 4f; _pageA = Heure; }
        if (Heure < _pageJusqu && Heure >= _pageA) { _pageA = Heure + 0.2f; Film.Photo("g" + _pagesVues + "_" + ((int)(Heure * 100f)).ToString("000000") + "_" + Regex.Replace(clef, "[^A-Za-z0-9]+", "_").Trim('_')); }
        // --coups 10 : les coups des héros et des anges image par image, quinze par seconde de coup, pendant les dix premières secondes où il y en a à l'écran ;
        // --coupsde corde,main : ceux-là seulement (les noms des planches de Resources/Strikes et Hits)
        if (_coupsVus < Film.N("coups", 0f) && Combat && Heure >= _coupA)
        {
            string coups = string.Join("_", Moteur.All<StrikeCell>(false).Where(q => q.enabled && q.gameObject.activeInHierarchy && q.uvRect.width > 0f).Select(q => q.name).Distinct().Take(3));
            if (coups != "" && (_coupsDe.Length == 0 || _coupsDe.Any(n => coups.Contains(" " + n)))) { _coupsVus += 1f / 15f; _coupA = Heure + 1f / 15f; Film.Photo("c_" + ((int)(Heure * 100f)).ToString("000000") + "_" + Regex.Replace(coups, "[^A-Za-z0-9]+", "_").Trim('_')); }
        }
        if (Heure < _finaleJusqu && Heure >= _finaleA) { _finaleA = Heure + 0.2f; Film.Photo("f" + _finales + "_" + ((int)(Heure * 100f)).ToString("000000") + "_" + Regex.Replace(clef, "[^A-Za-z0-9]+", "_").Trim('_')); }
    }
    // --souvenir 1 : à la première de ces fins de combat, le souvenir interdit et une nouvelle fiole arrivent ensemble (chez un joueur : après le premier gardien)
    private static bool Offre()
    {
        if (_finales != (int)Film.N("souvenir", 0f)) return false;
        Deck.Rules.Arcana.ArcanaCard carte = C.Authority.Game.Run.GiveForbidden(C.Seat); if (carte == null) return false;
        const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic; Type t = typeof(CombatScreen);
        ((IDictionary)t.GetField("_memoryPending", F).GetValue(Ecran))[C.Seat] = new EventLine { kind = "souvenir_interdit", card = carte.Id, text = "Un souvenir te revient : « " + carte.Name + " ». " };
        t.GetField("_memoryNew", F).SetValue(Ecran, true);
        C.SelectSeat(C.Seat); Ecran.DebugFioleArrival("sirop_de_cierge", 0); Dit("un souvenir et une fiole arrivent avec cette fin de combat"); return true;
    }
    private static float _coupsVus, _coupA = -1f;
    private static readonly string[] _coupsDe = (Film.O("coupsde") ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
    private static bool _combattait; private static int _finales, _pagesVues; private static float _finaleJusqu = -1f, _finaleA = -1f, _pageJusqu = -1f, _pageA = -1f;
    // --evenements fez,cene : ces événements-là d'abord, un par un, dès que la table revient à la carte (un mini-jeu, la boîte des chats, les cases de la carte et le combat final aussi, voir Lieu)
    private static readonly Queue<string> _forces = new Queue<string>((Film.O("evenements") ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
    private static void Prends() { if (++_photos <= 900) Film.Photo("p_" + ((int)(Heure * 10f)).ToString("00000") + "_" + Regex.Replace(_clef, "[^A-Za-z0-9]+", "_").Trim('_')); }

    // ------------------------------------------------------------------ ce qu'il fait

    private static readonly string[] Couches = { "Révélation", "Fenêtres", "Souvenir interdit", "Compte rendu", "Salem" };
    /// <summary>--rythme 1.6 : il lit et joue plus lentement ; à plusieurs, chacun a le sien, et les autres l'attendent.</summary>
    private static readonly float Rythme = Film.N("rythme", 1f);
    private static string _page = ""; private static float _pageDepuis, _bouge, _agi; private static int _pas = -1, _essais; private static bool _bloque;

    /// <summary>La page ouverte devant la partie : la première couche de devant qui a un bouton qu'on peut atteindre.</summary>
    private static string Page(out List<Bouton> boutons)
    {
        foreach (string nom in Couches)
        {
            Transform c = Couche(nom); if (c == null || c.childCount == 0) continue;
            boutons = Boutons(c); if (boutons.Count > 0) return nom;
        }
        boutons = null; return "";
    }
    private static readonly Dictionary<string, Transform> _couches = new Dictionary<string, Transform>();
    private static Transform Couche(string nom) { if (!_couches.TryGetValue(nom, out Transform t) || t == null) _couches[nom] = t = Moteur.All<RectTransform>(false).FirstOrDefault(r => r.name == nom); return t != null && t.gameObject.activeInHierarchy ? t : null; }

    private static IEnumerator Decide()
    {
        if (!C.Prete || Ecran == null || C.Over) return null;
        int pas = C.Lignes; string film = Spectacle;
        if (pas != _pas || film != "") { _pas = pas; _bouge = Heure; }
        if (film != "") return null;
        string page = Page(out List<Bouton> boutons);
        if (page != _page) { _page = page; _pageDepuis = Heure; _essais = 0; }
        if (page != "") return Heure - _pageDepuis < 2.2f * Rythme ? null : Ferme(page, boutons);
        if (Ecran.DebugLiveId != "") return MiniJeu();
        if (Heure - _bouge > 75f * Mathf.Max(1f, Rythme * 0.5f)) { _bloque = true; Echec("plus rien ne bouge depuis " + (Heure - _bouge).ToString("0") + " s (" + _clef + ") ; boutons : " + string.Join(", ", Boutons(null).Select(b => "« " + b.dit + " »"))); return null; }
        if (Combat) { if (Heure - _agi < 1f * Rythme || Juice.Held || Ecran.DebugInkOpenShown || !C.AMoi && !Vue.flow.combat.announcing) return null; }   // sous l'encre de l'ouverture, un joueur ne voit pas encore ses cartes
        else if (Heure - _agi < 2.4f * Rythme) return null;
        // la feuille de Victoire : il tourne la page par la languette « suite », puis il regarde ses trois cartes avant de choisir
        if (Phase == FlowPhase.Reward)
        {
            List<Bouton> la = Boutons(null); Bouton suite = la.LastOrDefault(b => b.nom == "Suite"); if (suite != null) return Tourne(suite);
            if (!Vue.flow.reward.done && !la.Any(b => b.dit == "PASSER")) { _agi = Heure; return null; }   // ses fioles se présentent encore : il choisit une fois les cartes devant lui
        }
        if (Demande()) { if (_clicVoulu == null) return null; Vector2 ou = _clicVoulu.Value; _clicVoulu = null; return Clique(ou); }
        if (_forces.Count > 0 && C.Authority != null && !Combat && (Phase == FlowPhase.GrandMap || Phase == FlowPhase.Lantern && _forces.Peek() != "avis:porte")) { _agi = Heure; string id = _forces.Dequeue(); Dit("événement demandé : " + id); if (!Lieu(id)) C.Authority.Game.ForceEvent(id); C.SelectSeat(C.Seat); return null; }
        _agi = Heure; C.StepMine(); return null;
    }

    // se demandent aussi comme un événement : un mini-jeu (manon, radio…), la boîte des chats, et deux lieux de la carte où la table prend la carte à choisir,
    // la malle de la Longue-Vue et la couronne du Sacre (pour un autre que moi)
    private static string _lieu = ""; private static float _robotsA = -1f; private static bool _consigne; private static readonly Queue<string> _feuilles = new Queue<string>();
    private static bool Lieu(string id)
    {
        ArcanaGame g = C.Authority.Game;
        System.Reflection.MethodInfo Regle(string nom) => typeof(ArcanaGame).GetMethod(nom, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        if (id == ArcanaGame.CatsPlace) { Regle("StartCats").Invoke(g, null); return true; }
        if (id == "finale") { g.Grid.Floor = g.Grid.K.Floors - 1; Regle("GridFinal").Invoke(g, null); return true; }   // le combat final, tout de suite : avec des jeux de départ, ajouter --fort 1
        if (id == "peage") { Regle("StartToll").Invoke(g, null); return true; }
        if (id == "visite")
        {
            var l = g.Run.Party[C.Seat]; l.Gold = 400;
            var reserve = g.Cat.Cards.Values.Where(k => k.ClassId == l.ClassId && !k.Louche && k.Kind != Deck.Rules.Arcana.CardKind.Malediction && k.Rarity != Deck.Rules.Arcana.Rarity.Depart).OrderBy(k => k.Id).ToList();
            for (int i = 0; l.Deck.Count < 26 && reserve.Count > 0; i++) l.Deck.Add(new Deck.Rules.Arcana.CardInst { Def = reserve[i % reserve.Count], Up = i % 4 == 0 });
            foreach (string piece in Pieces) _visite.Enqueue(piece); C.botsForOtherSeats = false; g.ForceHotel(); return true;
        }
        if (id.StartsWith("case:"))   // une case de la carte, comme si la table venait d'y entrer : case:nuee, case:bras, case:christ, case:coffre… (les noms de CaseKind, GrandMap.cs)
        {
            // case:nuee+boule : et le Chef relit la boule juste après, comme sur une case où la table vient de marcher
            string[] mots = id.Substring(5).Split('+');
            if (mots.Contains("boule")) typeof(ArcanaGame).GetField("_gBallKey", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(g, -1);
            string chef = mots.FirstOrDefault(m => m.StartsWith("chef")); if (chef != null) g.Grid.Appoint(int.Parse(chef.Substring(4)));   // case:nuee+boule+chef1 : et le Chef est l'invité
            MapCase c = g.Grid.Pos; c.Kind = (CaseKind)Enum.Parse(typeof(CaseKind), mots[0], true); c.Done = false; c.Seen = true;
            Regle("EnterCase").Invoke(g, new object[] { c }); return true;
        }
        if (id.StartsWith("consigne:"))   // la feuille d'un mini-jeu seulement, puis celle d'après : consigne:radio, ou consigne:toutes
        {
            string[] jeux = id == "consigne:toutes" ? LiveGame.Ids.ToArray() : new[] { id.Substring(9) }; _consigne = true;
            foreach (string j in jeux.Skip(1)) _feuilles.Enqueue(j); Regle("StartLive").Invoke(g, new object[] { jeux[0] }); return true;
        }
        if (id.StartsWith("avis:")) { Dit("l'avis s'ouvre : " + Avis(g, id.Substring(5), Regle)); return true; }
        if (id != "sacre" && LiveGame.Ids.Contains(id)) { Regle("StartLive").Invoke(g, new object[] { id }); return true; }
        if (id != "longue_vue" && id != "sacre") return false;
        _lieu = id;
        Regle("StartPlace").Invoke(g, id == "sacre"
            ? new object[] { id, "Le Sacre", "Une seule couronne. Celui qui la porte gagne 12 PV max, un soin complet, 2 cartes améliorées et une nouvelle carte.", g.Run.Party.Select(l => l.Name).ToList() }
            : new object[] { id, "La Longue-Vue", "Une longue-vue au bord du nuage, une malle à ses pieds. Un seul choix.", new List<string> { "Regarder : un fait vrai sur la Porte, dit à tous.", "Fouiller : une carte pour chacun, au choix." } });
        return true;
    }

    // les pages à lire de la carte, par la vraie règle : avis:porte (le possédé déplace la Porte), avis:enveloppes, avis:coup (Napoléon a vendu sa place),
    // avis:pacte (le Diable), avis:pain, avis:carte (au trésor), avis:gardien, avis:nuit (puis le combat de la Porte)
    private static object Avis(ArcanaGame g, string nom, Func<string, System.Reflection.MethodInfo> regle)
    {
        void Met(string champ, object v) => typeof(ArcanaGame).GetField(champ, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(g, v);
        int moi = C.Seat, n = g.Run.Party.Count, a = (moi + 1) % n, b = (moi + 2) % n;
        switch (nom)
        {
            case "porte": return regle("DoorMoveCoup").Invoke(g, new object[] { g.Run.Possessed });
            case "enveloppes": { int[] recu = new int[n]; recu[a] = 50; recu[b] = 25; Met("_envGot", recu); Met("_gEnvNews", true); return regle("EnvelopeNews").Invoke(g, null); }
            case "coup": typeof(ArcanaGame).GetProperty("ChiefForLife").SetValue(g, a); g.Grid.Appoint(a); Met("_suiteBuyer", a); Met("_suiteDeposed", b); Met("_gSuiteNews", true); return regle("SuiteNews").Invoke(g, null);
            case "pacte": Met("_devilSoldThisVisit", true); Met("_devilAnnounced", false); Met("_devilBuyer", moi); Met("_devilSeller", a); return regle("DevilAnnounce").Invoke(g, null);
            case "pain": regle("BrokenBread").Invoke(g, null); return true;
            case "carte": return regle("TreasureMap").Invoke(g, null);
            case "gardien": g.Grid.Pos.Kind = CaseKind.Gardien; g.Grid.Pos.Done = false; Met("_gStage", 1); regle("GridResume").Invoke(g, null); return true;
            case "nuit": g.Grid.Steps = 99; g.Grid.Pos.Done = true; regle("GridResume").Invoke(g, null); return true;
            default: return "inconnu : " + nom;
        }
    }

    // --prison 1 : le premier mystère est la prison, et la table m'y enferme. --revelation 1 : au premier combat, le possédé se révèle ; au deuxième tour il ne
    // lui reste presque rien et la table gagne (--revelation 2 : il garde ses PV). --tribunal 1 : au premier tribunal, la table désigne le possédé ; --tribunal 2 :
    // elle me condamne, ou un innocent si je suis possédé. Le journal dit qui est le possédé : une autre graine pour l'être ou ne pas l'être.
    private static bool _enferme, _revele, _tombe, _juge; private static float _jugeA;
    // --fort 1 : pour voir les étages du haut, le combat final et la page de fin, la table ne meurt pas : elle se soigne à chaque tour, et les anges arrivent
    // blessés ; au quatrième tour du combat final, il ne reste presque rien à Melchisedec. --fort 2 : pareil jusqu'au combat final, que la table joue seule.
    private static int _fortTour = -1;
    private static void Fort(ArcanaGame g)
    {
        Deck.Rules.Arcana.ArcanaCombat k = g.Combat; int tour = g.Run.Fights * 100 + (k != null ? k.Round : 0);
        if (k == null || g.Duel != null || tour == _fortTour) return; _fortTour = tour;
        if (g.Final && Film.N("fort", 0f) > 1f) return;
        foreach (Deck.Rules.Arcana.HeroUnit h in k.Heroes) if (h.Alive) h.Hp = h.MaxHp;
        if (k.Round <= 1 && k.Boss == null) foreach (Deck.Rules.Arcana.FoeUnit f in k.Foes) f.Hp = Mathf.Max(1, f.Hp * (f.Def.Unstoppable ? 25 : 45) / 100);
        if (k.Boss != null && k.Round >= 4) k.Boss.Unit.Hp = Mathf.Min(k.Boss.Unit.Hp, 60);
        C.SelectSeat(C.Seat);
    }
    // « visite » (--evenements visite) : le Carole Hotel pièce par pièce, comme un joueur qui ouvre tout : le hall, le bazar (une mention, la corbeille, le
    // Grand Oubli), l'amélioration, le Manchot, la chambre du Diable, la Suite, les enveloppes. Il a 400 pièces et un jeu de 26 cartes.
    private static string _piece = ""; private static readonly Queue<string> _visite = new Queue<string>();
    private static readonly string[] Pieces = { "hall", "bazar", "bazar mention", "bazar corbeille", "bazar grand_oubli", "amelioration", "manchot", "manchot joue", "diable", "suite", "enveloppe", "hall depart" };
    private static bool Visite(ArcanaGame g)
    {
        if (_visite.Count == 0) { if (_piece == "") return false; _piece = ""; _agi = Heure; C.botsForOtherSeats = true; C.SelectSeat(C.Seat); return false; }
        _piece = _visite.Dequeue(); _agi = Heure + 1.4f; _bouge = Heure; CombatScreen e = Ecran; string quoi = _piece.Substring(_piece.IndexOf(' ') + 1);
        switch (_piece)
        {
            case "hall": case "hall depart": e.DebugHotel(0); break;
            case "bazar mention": case "bazar corbeille":
            {
                ShopItemV it = Vue.flow.hotel.shop.FirstOrDefault(x => x.needsCard && !x.sold && (quoi == "mention") == (x.kind == "mention"));
                if (it == null) { Dit("visite : rien à acheter pour « " + _piece + " »"); break; }
                e.DebugHotel(1); typeof(CombatScreen).GetMethod("BuyItem", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(e, new object[] { it }); break;
            }
            case "bazar grand_oubli": if (!e.DebugOpenTrim()) Dit("visite : le Grand Oubli ne s'ouvre pas (" + e.DebugTrimArticle + ")"); break;
            case "manchot joue": { Bouton b = Boutons(null).FirstOrDefault(x => Vue.flow.hotel.slot != null && Regex.IsMatch(x.dit, "·\\s+" + Vue.flow.hotel.slot.stake + "\\b")); Dit(b != null ? "visite : je clique « " + b.dit + " »" : "visite : pas de levier ; boutons : " + string.Join(", ", Boutons(null).Select(x => "« " + x.dit + " »"))); if (b != null) _clicVoulu = b.ou; break; }
            default: e.DebugHotel(_piece == "bazar" ? 1 : _piece == "amelioration" ? 2 : _piece == "manchot" ? 3 : _piece == "diable" ? 4 : _piece == "suite" ? 5 : 6); break;
        }
        return true;
    }
    private static Vector2? _clicVoulu;
    private static bool Demande()
    {
        if (C.Authority == null) return false;   // un invité : ce qui force la partie se passe chez l'hôte
        ArcanaGame g = C.Authority.Game; if (Phase == FlowPhase.Hotel && (_visite.Count > 0 || _piece != "") && Visite(g)) return true; int n = (int)Film.N("revelation", 0f); if (Film.N("fort", 0f) > 0f && Combat) Fort(g);
        if (_robotsA > 0f)
        {
            if (Heure < _robotsA) return true;
            _robotsA = -1f; _agi = Heure; C.botsForOtherSeats = true; C.RunBots(); C.SelectSeat(C.Seat); return true;
        }
        if (Film.N("prison", 0f) > 0f && !_enferme && Phase == FlowPhase.Place && Vue.flow.grid.placeId == ArcanaGame.PrisonPlace)
        {
            _enferme = true; _agi = Heure; Dit("la table m'enferme");
            foreach (int p in C.Authority.Players) C.SubmitAs(PlayerIntent.Flow(p, Deck.Rules.Flow.IntentKind.PlaceVote, C.Seat)); C.SelectSeat(C.Seat); return true;
        }
        if (_lieu != "" && Phase == FlowPhase.Place && Vue.flow.grid.placeId == _lieu)
        {
            int choix = _lieu == "sacre" ? (C.Seat + 1) % g.Run.Party.Count : 1; _agi = Heure;
            if (_lieu == "sacre") { C.botsForOtherSeats = false; _robotsA = Heure + 10f; }   // le couronné prend dix secondes pour choisir sa carte, comme un vrai joueur : l'écran de ceux qui attendent
            _lieu = ""; Dit("la table choisit « " + Vue.flow.grid.options[choix] + " »");
            foreach (int q in C.Authority.Players.OrderBy(x => x == C.Seat)) C.SubmitAs(PlayerIntent.Flow(q, Deck.Rules.Flow.IntentKind.PlaceVote, choix)); C.SelectSeat(C.Seat); return true;
        }
        if (Film.N("tribunal", 0f) > 0f && !_juge && Phase == FlowPhase.Tribunal)
        {
            // les robots ont peut-être déjà voté : le tribunal se rouvre, et tous votent d'un coup, avant qu'un robot ne parle
            C.botsForOtherSeats = false; typeof(ArcanaGame).GetMethod("StartTribunal", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(g, null);
            _juge = true; _jugeA = _agi = Heure; int p = g.Run.Possessed, vise = Film.N("tribunal", 0f) < 2f ? p : C.Seat != p ? C.Seat : (p + 1) % g.Run.Party.Count;
            int voix = C.Authority.Players.ToList().Count(q => C.SubmitAs(PlayerIntent.Flow(q, Deck.Rules.Flow.IntentKind.Accuse, q == vise ? (q + 1) % g.Run.Party.Count : vise)));
            C.botsForOtherSeats = true; C.SelectSeat(C.Seat); Dit("la table désigne (" + voix + " voix) le siège " + vise + (vise == C.Seat ? " (moi)" : "") + ", " + (vise == p ? "le possédé" : "un innocent"));
            _finales++; _finaleJusqu = Heure + 26f; _finaleA = Heure; return true;   // la suite image par image : le film, le compte rendu, le nouvel hôte
        }
        if (n > 0 && Combat && !_revele && Vue.flow.combat.round >= 2)
        {
            _revele = true; _agi = Heure; int p = g.Run.Possessed, etage = g.Grid.Floor;
            g.Grid.Floor = Mathf.Max(etage, ArcanaGame.RevealFirstFloor); bool ok = C.SubmitAs(PlayerIntent.Flow(p, Deck.Rules.Flow.IntentKind.Reveal)); g.Grid.Floor = etage; C.SelectSeat(C.Seat);   // chez un joueur : à partir du deuxième étage
            Dit("le possédé (siège " + p + (p == C.Seat ? ", moi" : "") + ") se révèle : " + (ok ? "oui" : "NON")); return true;
        }
        if (n == 1 && _revele && !_tombe && g.Duel != null && Combat && Vue.flow.combat.round >= 2)
        {
            _tombe = true; g.Duel.Rogue.Hp = Mathf.Min(g.Duel.Rogue.Hp, 8); g.Duel.Sync(); C.SelectSeat(C.Seat); Dit("il ne reste que 8 PV au révélé"); return true;
        }
        return false;
    }

    private static IEnumerator Ferme(string page, List<Bouton> boutons)
    {
        // une fenêtre (le tableau d'enquête, ouvert par la bulle de Salem au tribunal) se ferme par sa croix, ou par Échap si elle n'en a pas
        Bouton b = page == "Fenêtres" ? boutons.LastOrDefault(x => Regex.IsMatch(x.dit + "|" + x.nom, "(?i)ferm|retour|croix|[✕×]"))
            : boutons.LastOrDefault(x => Regex.IsMatch(x.dit, "(?i)compris|suite|accepte|continuer|fermer|ouvrir")) ?? boutons[boutons.Count - 1];
        string avant = Contenu(page); Dit(b != null ? "je clique « " + b.dit + " » (" + page + ")" : "j'appuie sur Échap (" + page + ")");
        IEnumerator g = b != null ? Clique(b.ou) : Touche(Key.Escape); while (g.MoveNext()) yield return null;
        for (int k = 0; k < 40; k++) yield return null;
        if (Contenu(page) != avant) { _pageDepuis = Heure; _essais = 0; yield break; }
        if (++_essais == 3) { Echec("la page « " + page + " » ne se ferme pas : « " + (b != null ? b.dit : "Échap") + " », trois fois ; boutons : " + string.Join(", ", boutons.Select(x => "« " + x.dit + " »"))); if (page == "Compte rendu" || page == "Souvenir interdit") Ecran.DebugDismissNotice(); }
        if (_essais >= 6) _bloque = true;
    }
    private static IEnumerator Tourne(Bouton b)
    {
        Dit("je tourne la feuille (« suite »)"); IEnumerator g = Clique(b.ou); while (g.MoveNext()) yield return null;
        _agi = _bouge = Heure; _photo1 = Heure + 0.45f; _photo2 = Heure + 1.7f;
    }
    private static string Contenu(string couche) { Transform c = Couche(couche); return c == null ? "" : string.Join("|", Moteur.Walk<TMP_Text>(c, false).Select(t => t.text).Take(30)) + c.childCount; }

    private static IEnumerator MiniJeu()
    {
        LiveInfoV l = Vue.flow.live; _bouge = Heure;
        if (_consigne)
        {
            for (int k = 0; k < 130; k++) yield return null;   // le temps de deux photos
            string suivante = _feuilles.Count > 0 ? _feuilles.Dequeue() : _forces.Count > 0 && _forces.Peek().StartsWith("consigne:") ? _forces.Dequeue().Substring(9) : ""; if (suivante == "") { _consigne = false; yield break; }
            typeof(ArcanaGame).GetMethod("StartLive", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(C.Authority.Game, new object[] { suivante }); C.SelectSeat(C.Seat); yield break;
        }
        if (l.stage == 0)
        {
            for (int k = 0; k < 150 * Rythme; k++) yield return null;   // il lit la consigne
            if (Vue.flow.live.on && !Vue.flow.live.ready) { Vector2 p = Ecran.DebugStageToScreen(Ecran.DebugLiveReady); IEnumerator g = Clique(p); while (g.MoveNext()) yield return null; }
            for (int k = 0; k < 40; k++) yield return null; yield break;
        }
        float t = Heure * 0.9f; var m = new MouseState { position = Ecran.DebugStageToScreen(new Vector2(960f + 520f * Mathf.Cos(t), 610f + 270f * Mathf.Sin(t))) };
        InputSystem.QueueStateEvent(Mouse.current, Time.frameCount % 90 < 6 ? m.WithButton(MouseButton.Left) : m);
    }

    // ------------------------------------------------------------------ sa main

    private sealed class Bouton { public string dit, nom; public Vector2 ou; }
    private static readonly List<RaycastResult> _dessous = new List<RaycastResult>();
    private static List<Bouton> Boutons(Transform dans)
    {
        var l = new List<Bouton>(); if (EventSystem.current == null) return l;
        foreach (UnityEngine.UI.Button b in dans != null ? Moteur.Walk<UnityEngine.UI.Button>(dans, false) : Moteur.All<UnityEngine.UI.Button>(false))
        {
            if (!b.enabled || !b.IsInteractable()) continue; var r = (RectTransform)b.transform; Canvas toile = b.GetComponentInParent<Canvas>(); if (toile == null) continue;
            Vector2 p = RectTransformUtility.WorldToScreenPoint(toile.renderMode == RenderMode.ScreenSpaceOverlay ? null : toile.worldCamera, r.TransformPoint(r.rect.center)); if (p.x < 0 || p.y < 0 || p.x > 1920 || p.y > 1080) continue;
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = p }, _dessous); if (_dessous.Count == 0) continue;
            Transform h = _dessous[0].gameObject.transform; while (h != null && !ReferenceEquals(h, b.transform)) h = h.parent; if (h == null) continue;   // autre chose est devant
            string dit = string.Join(" ", Moteur.Walk<TMP_Text>(b.transform, false).Select(t => Regex.Replace(t.text ?? "", "<[^>]*>", ""))).Trim(); l.Add(new Bouton { dit = dit != "" ? dit : b.name, nom = b.name, ou = p });
        }
        return l;
    }
    private static IEnumerator Touche(Key k) { InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(k)); for (int i = 0; i < 4; i++) yield return null; InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); yield return null; }
    private static Vector2 _souris = new Vector2(960f, 40f);
    private static IEnumerator Clique(Vector2 but)
    {
        Vector2 de = _souris;
        for (int k = 1; k <= 14; k++) { _souris = Vector2.Lerp(de, but, k / 14f); InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = _souris }); yield return null; }
        for (int k = 0; k < 10; k++) { var m = new MouseState { position = _souris }; InputSystem.QueueStateEvent(Mouse.current, k >= 3 && k < 7 ? m.WithButton(MouseButton.Left) : m); yield return null; }
    }
}
