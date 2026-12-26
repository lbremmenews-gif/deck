// La régie : met une vraie partie dans l'état voulu (combat, main, vies) et joue à la souris, comme un joueur.
using System; using System.Collections; using System.Collections.Generic; using System.Linq; using System.Reflection; using UnityEngine; using UnityEngine.InputSystem; using Deck.UI; using Deck.Authority; using Deck.Rules.Flow; using Deck.Rules.Arcana;
public static class R
{
    public static LocalGameController C; public static ArcanaGame G => C.Authority.Game; public static ArcanaCombat K => G.Combat; public static CombatScreen E => C.Ui.Combat; public static int Moi => C.Seat;
    const BindingFlags Tout = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    public static void Met(object o, string champ, object v) { Type t = o as Type ?? o.GetType(); for (; t != null; t = t.BaseType) { FieldInfo f = t.GetField(champ, Tout) ?? t.GetField("<" + champ + ">k__BackingField", Tout); if (f != null) { f.SetValue(f.IsStatic ? null : o, v is IConvertible && f.FieldType != v.GetType() && !f.FieldType.IsEnum ? Convert.ChangeType(v, f.FieldType) : v); return; } } throw new Exception("champ inconnu : " + champ); }
    public static T Lit<T>(object o, string champ) { Type t = o as Type ?? o.GetType(); for (; t != null; t = t.BaseType) { FieldInfo f = t.GetField(champ, Tout) ?? t.GetField("<" + champ + ">k__BackingField", Tout); if (f != null) return (T)f.GetValue(f.IsStatic ? null : o); PropertyInfo p = t.GetProperty(champ, Tout); if (p != null) return (T)p.GetValue(o); } throw new Exception("champ inconnu : " + champ); }
    public static object Appelle(object o, string nom, params object[] a) { Type t = o as Type ?? o.GetType(); for (; t != null; t = t.BaseType) { MethodInfo m = t.GetMethods(Tout).FirstOrDefault(x => x.Name == nom && x.GetParameters().Length >= a.Length && x.GetParameters().Skip(a.Length).All(p => p.IsOptional)); if (m != null) return m.Invoke(m.IsStatic ? null : o, a.Concat(m.GetParameters().Skip(a.Length).Select(p => p.DefaultValue)).ToArray()); } throw new Exception("méthode inconnue : " + nom); }

    /// <summary>Une vraie partie solo (comme depuis l'accueil), mon héros choisi ; l'introduction et la distribution des rôles sont déjà passées.</summary>
    public static IEnumerator Partie(int graine, string heros = "rat", bool robots = true, int possede = -1)
    {
        ArcanaAuthority.GrandMapMode = true; GameLaunch.Solo(true, heros); GameSaveOff(); C = Plateau.Partie(graine, robots); yield return null; yield return null; C.botsForOtherSeats = robots; Accepte(); if (possede >= 0) G.Run.SetPossessed(possede); yield return 0.1f; C.Ui.SkipCinematic(); Accepte(); yield return 0.3f;
    }
    /// <summary>Avance la vraie partie (robots) jusqu'au vote de la grande carte, après « pas » pas : reliques, fioles, pièces, deck, tout est vrai.</summary>
    public static bool Avance(int pas = 6, int max = 20000) { bool ok = C.AdvanceUntil(Moi, v => v.hasFlow && v.flow.phase == (int)FlowPhase.GrandMap && v.flow.grid.totalSteps >= pas, max); Accepte(); return ok; }
    static void GameSaveOff() { }
    public static void Accepte() { foreach (int p in C.Authority.Players) C.Ui.MarkRevealSeen(p); C.DebugNoSave = true; if (FilmPlayer.Playing) FilmPlayer.Stop(); C.Ui.SkipCinematic(); if (C.Ui.Entracte != null) C.Ui.Entracte.Skip(); E?.DebugDismissNotice(); E?.DebugCloseMemory(); GuideOff(); if (Film.O("lecteur") == null) { Narrator.Subtitles = false; Narrator.Hide(); } if (E != null && E.DebugAbductionOpen) FermeEnlevement(); }
    static void FermeEnlevement() { Console.WriteLine("! soucoupe à l'écran"); }
    /// <summary>Salem, qui explique tout au nouveau joueur, se tait (comme après « NE PLUS M'AIDER »).</summary>
    static void GuideOff() { PlayerPrefs.SetInt("salem_guide", 0); }

    /// <summary>Ouvre une rencontre précise (« ch1_b »…) dans la partie en cours, comme si la table marchait dessus.</summary>
    public static void Combat(string rencontre, int siege = 0, Action<ArcanaCombat> regle = null)
    {
        if (Film.O("tous-chats") != null) Met(Lit<object>(G.Run, "Cats"), "On", true);
        ArcanaCombat k = G.Run.StartCombat(rencontre); regle?.Invoke(k); Met(G, "_fightKind", G.Cat.Encounters[rencontre].Boss ? NodeKind.Boss : G.Cat.Encounters[rencontre].Elite ? NodeKind.Elite : NodeKind.Combat); Met(G, "Phase", FlowPhase.Combat); Met(G, "Combat", k); Met(G, "Final", false); Met(G, "_fights", Lit<int>(G, "_fights") + 1); Appelle(G, "Pump"); C.SelectSeat(siege);
    }
    public static HeroUnit Heros(int siege) => K.Heroes[siege]; public static HeroUnit Je => K.Heroes[Moi];
    public static CardInst Carte(string id, bool plus = false) { if (!G.Run.Catalog.Cards.TryGetValue(id, out ArcanaCard d)) throw new Exception("carte inconnue : " + id); return new CardInst { Def = d, Up = plus }; }
    /// <summary>Ma main, exactement ces cartes (« id » ou « id+ »).</summary>
    public static void Main(int siege, int energie, params string[] ids) { HeroUnit h = Heros(siege); h.Hand.Clear(); foreach (string id in ids) h.Hand.Add(Carte(id.TrimEnd('+'), id.EndsWith("+"))); h.Energy = energie; }
    /// <summary>Les héros ne tombent pas ; vite : les anges n'ont plus qu'un PV (pour avancer).</summary>
    public static void Immortels(bool vite) { var k = G?.Combat; if (k == null || k.Over) return; foreach (var h in k.Heroes) if (h.Hp > 0) h.Hp = h.MaxHp; if (vite) foreach (var f in k.Foes) if (f.Hp > 0) f.Hp = 1; }
    /// <summary>Les robots ne sabotent pas et ne se révèlent pas : c'est la mise en scène qui décide.</summary>
    public static void Reglages() { if (Film.O("chats") == null) try { Met(typeof(ArcanaGame), "CatsOdds", 0); } catch (Exception) { } ArcanaGame.BotsSabotage = false; ArcanaGame.BotsReveal = false; ArcanaAuthority.BallTimer = false; }
    /// <summary>Ce siège finit son tour (sans clic).</summary>
    public static void Finit(int siege) { C.SubmitAs(PlayerIntent.Of(siege, Deck.Authority.IntentKind.EndTurn)); }
    public static void Rafraichis() => C.SelectSeat(Moi);

    // ------------------------------------------------------------------ gestes à la souris (repère du jeu : 1920 x 1080, origine en haut à gauche)
    public static IEnumerator Clique(Vector2 p, float sec = 0.25f) { yield return Film.Va(p.x, p.y, sec); yield return Film.Clic(); }
    public static int Place(string id) => E.DebugHandSlotOf(C.Authority.ViewFor(Moi).flow.combat.hand.FindIndex(c => c.id == id.TrimEnd((char)43) && (!id.EndsWith("+") || c.up)));
    /// <summary>Joue une carte de ma main sur une cible, en la tirant comme un joueur.</summary>
    public static IEnumerator Tire(int place, Vector2 cible, float monte = 0.22f, float vise = 0.30f, float tient = 0.05f)
    {
        Vector2 p = E.DebugHandPosNow(place); yield return Film.Va(p.x, p.y, monte); yield return 0.05f; yield return Film.Prend(); yield return Film.Va(cible.x, cible.y, vise, 0.12f); yield return tient; yield return Film.Lache();
    }
}
