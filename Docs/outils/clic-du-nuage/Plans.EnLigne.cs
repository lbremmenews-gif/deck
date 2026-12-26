// Le jeu en ligne sans Unity : la scène du menu (Net/Editor/NetSceneBuilder.cs), l'essai automatique du jeu (« -deck-autotest », Net/OnlineGame.cs)
// et, par-dessus, les mini-jeux joués en temps réel par les deux machines. À lancer par enligne.sh, un programme par joueur.
//   nuage EnLigne --parle --role hote|invite --port 47100 [--mj ouija,garde] [--chats 1] [--retard 4] [--accroc 20] -deck-autotest host|join -deck-codefile f
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Unity.Netcode;
using Deck.Authority;
using Deck.Net;
using Deck.Rules.Flow;
using Deck.UI;

public static partial class Plans { public static IEnumerator EnLigne() => Ligne.Joue(); }

public static class Ligne
{
    private static bool _hote;
    private static void Dit(string s) => Console.WriteLine("[LIGNE] " + s);
    private static int _bons, _rates;
    private static bool Juge(bool ok, string quoi) { if (ok) _bons++; else _rates++; Dit((ok ? "OK     " : "ÉCHEC  ") + (_hote ? "hôte : " : "invité : ") + quoi); return ok; }

    internal static T Dedans<T>(object o, string champ) where T : class =>
        o?.GetType().GetField(champ, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.GetValue(o) as T;

    /// <summary>La souris et le clavier de l'essai, et l'endroit où reviennent les tâches du jeu.</summary>
    public static void Branche()
    {
        var pompe = new Pompe(); SynchronizationContext.SetSynchronizationContext(pompe);
        Moteur.EachFrame.Clear(); InputSystem.devices.Clear(); InputSystem.devices.Add(Mouse.current); InputSystem.devices.Add(Keyboard.current);
        Moteur.EachFrame.Add(pompe.Passe); Moteur.EachFrame.Add(InputSystem.Flush); Croise.Branche();
    }

    public static void Accueil()
    {
        Plateau.Depart(RuntimeInitializeLoadType.SubsystemRegistration); Plateau.Depart(RuntimeInitializeLoadType.BeforeSceneLoad);
        var c = new GameObject("Caméra"); Camera cam = Plateau.Cam = c.AddComponent<Camera>();
        cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.11f, 0.10f, 0.12f);
        c.transform.position = new Vector3(0, 0, -10); c.tag = "MainCamera"; Camera.main = cam; c.AddComponent<AudioListener>();
        var es = new GameObject("EventSystem"); es.AddComponent<UnityEngine.EventSystems.EventSystem>(); es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        var table = new GameObject("Table"); table.SetActive(false); table.AddComponent<NetworkObject>(); table.AddComponent<NetTable>();
        new GameObject("NetworkManager").AddComponent<NetworkManager>().Table = table;
        var g = new GameObject("Jeu en ligne"); g.SetActive(false);
        var jeu = g.AddComponent<OnlineGame>(); jeu.uiCamera = cam; jeu.art = Plateau.Art(g); jeu.tablePrefab = table;
        g.SetActive(true);
        Plateau.Depart(RuntimeInitializeLoadType.AfterSceneLoad);
    }

    /// <summary>La souris, la prise avec les autres programmes, et le menu du jeu.</summary>
    internal static void Relie()
    {
        _hote = Film.O("role", "hote") == "hote";
        Branche();
        Prise.Retard = (int)Film.N("retard", 0); Prise.Accroc = (int)Film.N("accroc", 0);
        Prise.Ouvre(_hote, (int)Film.N("port", 47100), (int)Film.N("invites", 1));
        Moteur.EachFrame.Insert(0, Prise.Image);
        Accueil();
    }

    public static IEnumerator Joue()
    {
        Relie();
        IEnumerator suite = Film.O("mj") != null ? MiniJeux(Film.O("mj")) : null;
        bool chats = Film.O("chats") != null;
        if (chats) { ArcanaGame.CatsOdds = 1; ArcanaGame.CatsSteps = 99; }   // la boîte sort dès qu'un mystère s'y prête
        float max = Film.N("max", 3600), dit = 0f; var montre = System.Diagnostics.Stopwatch.StartNew();
        while (!Application.Fini && Time.unscaledTime < max)
        {
            if (suite != null && !suite.MoveNext()) { suite = null; break; }
            yield return null;
            if (chats) RegardeLesChats();
            if (Time.unscaledTime > dit + 30f) { dit = Time.unscaledTime; Dit("à " + dit.ToString("0") + " s jouées, en " + montre.Elapsed.TotalSeconds.ToString("0") + " s"); }
        }
        if (!Application.Fini && Time.unscaledTime >= max) Juge(false, "essai coupé à " + max + " s");
        if (chats) Juge(_chats > 0 && _mainEnChats > 0, "les chats de la Boîte de Schrödinger : " + (_chats == 0 ? "la boîte n'est pas sortie, relancer" : _mainEnChats + " cartes de ma main changées en chats sous mes yeux"));
        foreach (var w in Fil.Weight) Dit("poids " + w.Key + " : " + w.Value.n + " messages, " + w.Value.bytes / w.Value.n + " octets en moyenne, " + w.Value.most + " au plus");
        Dit("fin : " + _bons + " OK, " + _rates + " échecs, " + Moteur.Errors + " erreurs du jeu");
    }

    /// <summary>--chats 1 : chez chacun, une fois les chats sortis, la première main se retourne et ne montre plus que des chats (Docs/CHATS.md).
    /// Chez l'hôte, jusque-là : un combat, puis rien que des mystères autour de la table, qui ne meurt pas en chemin.</summary>
    private static void RegardeLesChats()
    {
        PlayerView v = Vue; CombatScreen e = Ecran;
        if (v == null || e == null || v.over) return;
        if (v.phase == "Combat") _combat = true;
        ArcanaGame g = _hote ? Hote?.Game : null;
        if (_chats == 0 && g != null && g.Grid != null && v.flow.phase == (int)FlowPhase.GrandMap)
        {
            for (int i = 0; i < g.Run.Party.Count; i++) g.Run.Party[i].Hp = g.Run.MaxHpOf(i);
            for (int d = 0; d < 4; d++)
            {
                MapCase la = g.Grid.At(g.Grid.Pos.X + GrandMap.Dx[d], g.Grid.Pos.Y + GrandMap.Dy[d]);
                if (la != null && la != g.Grid.Door && !la.Done) la.Kind = la.Mask = _combat ? CaseKind.Event : CaseKind.Combat;
            }
        }
        if (_chats == 0 && v.flow.cats) { _chats = 1; Dit("les chats sont sortis"); }
        if (_chats == 0 || v.phase != "Combat" || _attente < 0f) return;
        // le robot jouerait la main avant qu'elle ait fini d'arriver : comme un joueur, il la regarde d'abord
        if (_attente == 0f) { _attente = Time.unscaledTime + 20f; Robot(false); }
        bool vu = e.DebugCatTurns > 0 && e.DebugCatTurns >= v.hand.Count && e.DebugCatHand.cats > 0 && e.DebugCatHand.plain == 0;
        if (!vu && Time.unscaledTime < _attente) return;
        _attente = -1f; Robot(true); if (!vu) return;
        _mainEnChats = e.DebugCatTurns; Film.Photo("chats_" + (_hote ? "hote" : "invite"));
    }
    private static int _chats, _mainEnChats; private static bool _combat; private static float _attente;

    // ------------------------------------------------------------------ les mini-jeux, à deux machines

    internal static OnlineGame Jeu => UnityEngine.Object.FindFirstObjectByType<OnlineGame>();
    internal static GreyboxUI Interface => UnityEngine.Object.FindFirstObjectByType<GreyboxUI>();
    private static CombatScreen Ecran => Interface?.Combat;
    internal static PlayerView Vue => NetTable.Instance != null && NetTable.Instance.MyView != null && NetTable.Instance.MyView.hasFlow ? NetTable.Instance.MyView : null;
    /// <summary>Chez l'hôte seulement : le moteur de la partie.</summary>
    internal static ArcanaAuthority Hote => Dedans<ArcanaAuthority>(NetTable.Instance, "_auth");
    internal static void Appelle(object o, string methode, params object[] args) => o.GetType().GetMethod(methode, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Invoke(o, args);
    /// <summary>L'hôte renvoie sa vue à chacun, après un coup de pouce de l'essai.</summary>
    internal static void Renvoie() => Appelle(NetTable.Instance, "Distribute", new AuthorityUpdate { Ok = true });
    /// <summary>Le robot de l'essai automatique du jeu (OnlineGame.AutoStep) joue, ou laisse la main.</summary>
    private static void Robot(bool on) => typeof(OnlineGame).GetField("_autoNext", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(Jeu, on ? 0f : float.MaxValue);

    private static void Main(Vector2 scene, bool gauche = false, bool droite = false)
    {
        var m = new MouseState { position = Ecran.DebugStageToScreen(scene) };
        if (gauche) m = m.WithButton(MouseButton.Left);
        if (droite) m = m.WithButton(MouseButton.Right);
        InputSystem.QueueStateEvent(Mouse.current, m);
    }
    /// <summary>La main de chaque siège fait le tour de la scène : l'autre machine peut dire si elle la voit au bon endroit.</summary>
    private static Vector2 Rond(int siege, float t) => new Vector2(960f + 520f * Mathf.Cos(0.9f * t + siege * 1.7f), 610f + 270f * Mathf.Sin(0.9f * t + siege * 1.7f));

    /// <summary>Les deux machines s'attendent : un mini-jeu ne part que quand chacune est prête à le jouer.</summary>
    private static IEnumerator Ensemble() { Prise.Etape++; float d = -1f; while (Attend(() => Prise.EtapeDesAutres >= Prise.Etape, 60f, ref d)) yield return null; }
    private static bool Attend(Func<bool> f, float sec, ref float depuis) { if (depuis < 0f) depuis = Time.unscaledTime; return !f() && Time.unscaledTime - depuis < sec; }

    private static IEnumerator MiniJeux(string liste)
    {
        string[] ids = liste == "tous" ? LiveGame.Ids : liste.Split(',');
        int parties = 1 + (int)Film.N("rejoue", 0);
        for (int partie = 1; partie <= parties; partie++)
        {
            // le salon et le début de la partie : l'essai automatique du jeu s'en charge
            float d = -1f;
            while (Attend(() => Vue != null && !Vue.over && Calme((FlowPhase)Vue.flow.phase) && Ecran != null, 240f, ref d)) yield return null;
            if (!Juge(Vue != null && !Vue.over && Calme((FlowPhase)Vue.flow.phase), "partie " + partie + " : la carte est là (" + (Vue == null ? "pas de vue" : ((FlowPhase)Vue.flow.phase).ToString()) + ")")) yield break;
            Robot(false); NetTable.LiveRealTime = true;
            d = -1f; while (Attend(() => !FilmPlayer.Playing && !Interface.CinematicPlaying, 30f, ref d)) { Interface.SkipCinematic(); yield return null; }
            if (partie == 1) { IEnumerator echap = Echap(); while (echap.MoveNext()) yield return null; }
            // après REJOUER, un seul jeu suffit : c'est le passage d'une partie à l'autre qu'on regarde
            foreach (string id in partie == 1 ? ids : ids.Take(1))
            {
                IEnumerator un = MiniJeu(id, partie); while (un.MoveNext()) yield return null;
            }
            if (partie == parties) break;
            if (_hote) { Appelle(Hote.Game, "GameOver"); Renvoie(); }
            d = -1f; while (Attend(() => Vue == null || Vue.over, 10f, ref d)) yield return null;
            Robot(true);   // la feuille de fin, puis REJOUER (« -deck-rejouer »)
            d = -1f; while (Attend(() => NetTable.Instance != null && !NetTable.Instance.GameStarted, 60f, ref d)) yield return null;
            Juge(NetTable.Instance != null && !NetTable.Instance.GameStarted, "REJOUER : retour à la même table");
        }
        for (int k = 0; k < 60; k++) yield return null;
    }

    /// <summary>Le menu Échap pendant une partie en ligne (une fois partie la pancarte de l'étage, qui passe devant tout) : la fiche DISCORD se clique, Échap ramène au jeu.</summary>
    private static IEnumerator Echap()
    {
        for (int k = 0; k < 70 || k < 300 && Moteur.All<RectTransform>(false).Any(r => r.name == "Nouvel étage"); k++) { Ecran.DebugDismissNotice(); Ecran.DebugCloseMemory(); yield return null; }
        for (int k = 0; k < 40; k++) { InputSystem.QueueStateEvent(Keyboard.current, k < 4 ? new KeyboardState(Key.Escape) : new KeyboardState()); yield return null; }
        UnityEngine.UI.Button b = Moteur.All<UnityEngine.UI.Button>(false).LastOrDefault(x => x.name == "Bouton DISCORD");
        if (!Juge(b != null, "Échap : la fiche DISCORD est au menu")) yield break;
        var r = (RectTransform)b.transform; Canvas toile = b.GetComponentInParent<Canvas>(); int demandes = DiscordLink.Asked;
        var m = new MouseState { position = RectTransformUtility.WorldToScreenPoint(toile.renderMode == RenderMode.ScreenSpaceOverlay ? null : toile.worldCamera, r.TransformPoint(r.rect.center)) };
        for (int k = 0; k < 20; k++) { InputSystem.QueueStateEvent(Mouse.current, k >= 10 && k < 14 ? m.WithButton(MouseButton.Left) : m); yield return null; }
        string dit = b.GetComponentInChildren<TMPro.TextMeshProUGUI>().text;
        Juge(DiscordLink.Asked == demandes + 1 && dit == "OUVERT", "Échap : DISCORD cliqué, l'invitation est demandée et la fiche dit « " + dit + " »");
        Film.Photo("echap_" + (_hote ? "hote" : "invite"));
        for (int k = 0; k < 40; k++) { InputSystem.QueueStateEvent(Keyboard.current, k < 4 ? new KeyboardState(Key.Escape) : new KeyboardState()); yield return null; }
        Juge(!Moteur.All<UnityEngine.UI.Button>(false).Any(x => x.name == "Bouton DISCORD"), "Échap encore : le menu se referme");
    }

    private static bool Calme(FlowPhase p) => p == FlowPhase.GrandMap || p == FlowPhase.Lantern || p == FlowPhase.Election;

    private static IEnumerator MiniJeu(string id, int partie)
    {
        string nom = (partie > 1 ? "partie " + partie + ", " : "") + id;
        IEnumerator pret = Ensemble(); while (pret.MoveNext()) yield return null;
        if (_hote) { Hote.Game.ForceLive(id); Renvoie(); }
        float d = -1f;
        while (Attend(() => Vue != null && Vue.flow.live.on && Vue.flow.live.id == id && Ecran.DebugLiveId == id, 5f, ref d)) yield return null;
        for (int k = 0; k < 70; k++) { Ecran.DebugDismissNotice(); Ecran.DebugCloseMemory(); yield return null; }
        if (!Juge(Ecran.DebugLiveId == id && Vue.flow.live.stage == 0, nom + " : la consigne est à l'écran")) yield break;
        int moi = Vue.playerId, serie = Vue.flow.live.serial;
        for (int essai = 0; essai < 3 && Vue.flow.live.on && !Vue.flow.live.ready; essai++)
        {
            for (int k = 0; k < 12; k++) { Main(Ecran.DebugLiveReady, k >= 4 && k < 8); yield return null; }
            for (int k = 0; k < 40; k++) yield return null;
        }
        d = -1f; while (Attend(() => Vue.flow.live.stage == 1, 6f, ref d)) yield return null;
        if (!Juge(Vue.flow.live.stage == 1, nom + " : PRÊT à la souris, le jeu part chez les deux")) yield break;
        d = -1f; while (Attend(() => Ecran.DebugLiveView != null && Ecran.DebugLiveView.serial == serie, 3f, ref d)) yield return null;
        if (!Juge(Ecran.DebugLiveView != null && Ecran.DebugLiveView.serial == serie, nom + " : la scène de l'hôte arrive à l'écran")) { while (Vue != null && Vue.flow.live.on && Vue.flow.live.stage == 1) yield return null; yield break; }

        // toute la partie : ma main tourne, je clique de temps en temps ; combien de scènes, et la plus longue attente entre deux
        int scenes = 0, vues = -1, loin = 0, regards = 0, gestes = 0, photos = 0; float trou = 0f, avant = Time.unscaledTime, t0 = Time.unscaledTime, retard = 0f; bool fini = false;
        LiveInput[] mains = null; int images = 0, figees = 0; float heure = 0f; bool coupe = !_hote && _coupures-- > 0, revenu = coupe;
        while (Vue != null && Vue.flow.live.on && Vue.flow.live.serial == serie)
        {
            LiveV v = Ecran.DebugLiveView; float t = v != null ? v.t : 0f;
            if (coupe && t > 8f)
            {
                coupe = false; IEnumerator retour = Coupure(id, serie, nom); while (retour.MoveNext()) yield return null;
                if (!Encore(id, serie)) yield break;
                t0 += Time.unscaledTime - avant; avant = Time.unscaledTime; heure = 0f; v = Ecran.DebugLiveView; t = v.t;   // les scènes de son absence ne lui manquent pas
            }
            if (v != null && v.tick != vues) { vues = v.tick; scenes++; trou = Math.Max(trou, Time.unscaledTime - avant); avant = Time.unscaledTime; fini |= v.over; }
            // l'heure du jeu telle que l'écran la montre : elle doit avancer à chaque image, sinon ce qui bouge s'arrête et repart
            float h = (float)Horloge.GetValue(Ecran); if (v != null && !v.over && t > 1f) { images++; if (h - heure < 0.3f * Time.unscaledDeltaTime) figees++; } heure = h;
            int temps = (int)(t * 60f);
            Main(Rond(moi, t), temps % 90 < 6, temps % 200 > 190);
            if (_hote && Hote.Game.LiveNow is LiveGame g && !g.Over && g.T > 1f)
            {
                // la main de l'invité, telle que l'hôte l'a reçue
                mains = mains ?? (LiveInput[])typeof(LiveGame).GetField("In", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(g);
                for (int p = 0; p < g.N; p++) if (p != moi && !Bot(p)) { regards++; Vector2 ou = Rond(p, g.T - 0.12f - Prise.Retard / 30f); if ((new Vector2(mains[p].x, mains[p].y) - ou).magnitude > 160f) loin++; if (mains[p].act >= 0 || mains[p].held) gestes++; }
                retard = Math.Max(retard, g.T - t);
            }
            if (photos == 0 && t > 6f || photos == 1 && fini) { photos++; Film.Photo((partie > 1 ? "p" + partie + "_" : "") + id + (photos == 1 ? "_jeu_" : "_fin_") + (_hote ? "hote" : "invite")); }
            yield return null;
        }
        float duree = Time.unscaledTime - t0;
        Juge(images > 0 && figees <= images * (Prise.Accroc > 0 ? 0.15f : 0.02f), nom + " : l'image glisse sans s'arrêter (" + figees + " images figées sur " + images + ")");
        Juge(scenes > duree * 11f && trou < 0.15f + (Prise.Accroc > 0 ? 0.6f : 0f), nom + " : " + scenes + " scènes en " + duree.ToString("0") + " s, au plus " + trou.ToString("0.00") + " s entre deux, la fin " + (fini ? "vue" : "PAS vue"));
        if (_hote) Juge(regards > 0 && loin < regards * (Prise.Accroc > 0 ? 0.2f : 0.03f) && gestes > 0, nom + " : la main de l'invité est au bon endroit chez l'hôte (" + loin + " écarts sur " + regards + " images, " + gestes + " gestes)");
        for (int k = 0; k < 50; k++) yield return null;
        Juge(Vue != null && !Vue.flow.live.on && Ecran.DebugLiveId == "" && LiveLink.View == null, nom + " : fini, la partie reprend");
        if (revenu && Vue.isTraitor) { Juge(Interface.DebugRoleShown, nom + " : le jeu fini, il relit son rôle"); Interface.MarkRevealSeen(Vue.playerId); }
        for (int k = 0; k < 30; k++) { Ecran.DebugDismissNotice(); Ecran.DebugCloseMemory(); yield return null; }
    }

    private static int _coupures = (int)Film.N("coupure", 0);
    private static bool Encore(string id, int serie) => Vue != null && Vue.flow.live.on && Ecran != null && Ecran.DebugLiveId == id && Ecran.DebugLiveView != null && Ecran.DebugLiveView.serial == serie;

    /// <summary>L'invité perd Internet en plein mini-jeu (un robot prend sa place), puis revient avec le même code : il doit retrouver la scène en cours.</summary>
    private static IEnumerator Coupure(string id, int serie, string nom)
    {
        string code = Dedans<string>(Jeu, "_code");
        NetworkManager.Singleton.Shutdown();
        float d = -1f; while (Attend(() => NetTable.Instance == null && !NetworkManager.Singleton.IsListening, 5f, ref d)) yield return null;
        for (int k = 0; k < 180; k++) yield return null;   // le temps de retaper le code
        Appelle(Jeu, "JoinGame", code);
        d = -1f; while (Attend(() => Encore(id, serie), 10f, ref d)) yield return null;
        for (int k = 0; k < 20; k++) { Interface?.SkipCinematic(); yield return null; }   // au tout premier pas de la partie, elle repasse : ici, c'est toujours le premier
        Juge(Encore(id, serie), nom + " : coupé en plein jeu, il revient avec le code et retrouve la scène en cours");
        Juge(!Interface.DebugRoleShown && !Ecran.DebugNoticeOpen && !Ecran.DebugMemoryShown, nom + " : au retour, rien ne couvre le jeu" + (Vue.isTraitor ? " (il est possédé : il relira son rôle après)" : ""));
        Film.Photo(id + "_retour_invite");
    }

    private static readonly FieldInfo Horloge = typeof(CombatScreen).GetField("_liveT", BindingFlags.Instance | BindingFlags.NonPublic);
    private static bool Bot(int joueur) => Dedans<HashSet<int>>(NetTable.Instance, "_botPlayers").Contains(joueur);
}
