// La partie de Plans.Joueur.cs, à plusieurs : un programme par joueur (à lancer par joueurs.sh). Aucun argument « -deck-… » ici non plus : chacun a l'écran
// d'un vrai joueur en ligne, avec l'aide de Salem, les films, les pages à lire, l'attente des autres et les robots des sièges vides. Chacun joue à son
// rythme, avec sa souris, dans sa langue ; les images des deux côtés portent la même heure.
//   nuage JoueurEnLigne --parle --role hote|invite --port 47100 --invites 1 --code <fichier> --nom Zoé --heros rat [les options de Joueur]
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Deck.Authority;
using Deck.Net;
using Deck.Rules.Flow;
using Deck.UI;

public static partial class Plans { public static IEnumerator JoueurEnLigne() => LaTable.Joue(); }

/// <summary>Le siège du joueur de l'essai : seul avec trois robots (LocalGameController), ou à une table en ligne (NetTable).</summary>
public sealed class Siege
{
    public static bool EnLigne;
    private static LocalGameController Seul => Plateau.Jeu;
    private static GreyboxUI _ui;
    private const BindingFlags Dedans = BindingFlags.Instance | BindingFlags.NonPublic;

    public GreyboxUI Ui { get { if (!EnLigne) return Seul.Ui; if (_ui == null) _ui = Ligne.Interface; return _ui; } }
    /// <summary>Le moteur de la partie : seul, ou chez l'hôte. Chez un invité, il n'y en a pas : il n'a que sa vue.</summary>
    public ArcanaAuthority Authority => EnLigne ? Ligne.Hote : Seul.Authority;
    public PlayerView Vue => EnLigne ? Ligne.Vue : Seul.Authority?.ViewFor(Seul.Seat);
    public bool Prete => EnLigne ? Ligne.Vue != null : Seul.Authority != null;
    public bool Over => EnLigne ? Ligne.Vue != null && Ligne.Vue.over : Seul.Over;
    public int Seat => EnLigne ? Ligne.Vue.playerId : Seul.Seat;
    /// <summary>Le journal : une ligne de plus, et la partie avance.</summary>
    public int Lignes => EnLigne ? NetTable.Instance.MyLog.Count : Seul.Authority.Journal?.Count ?? 0;
    /// <summary>En combat, c'est à moi de jouer.</summary>
    public bool AMoi
    {
        get
        {
            if (!EnLigne) return Seul.Authority.Game.SeatCanAct(Seul.Seat);
            CombatV k = Ligne.Vue?.flow?.combat; if (k == null || k.announcing) return false; if (k.iAmBoss) return true;
            HeroV h = k.heroes.FirstOrDefault(x => x.id == k.myHero); return h != null && h.alive && !h.ended && h.jailed == 0;
        }
    }
    public bool botsForOtherSeats { set { if (!EnLigne) Seul.botsForOtherSeats = value; } }
    public void RunBots() { if (EnLigne) Ligne.Appelle(NetTable.Instance, "RunBots"); else typeof(LocalGameController).GetMethod("RunBots", Dedans).Invoke(Seul, null); }
    public void SelectSeat(int siege) { if (!EnLigne) Seul.SelectSeat(siege); else if (Authority != null) Ligne.Renvoie(); }
    public bool SubmitAs(PlayerIntent i)
    {
        if (!EnLigne) return Seul.SubmitAs(i);
        AuthorityUpdate u = Authority.Submit(i); if (u.Ok) Ligne.Appelle(NetTable.Instance, "Distribute", u); return u.Ok;
    }

    private int _gestes, _fois; private string _dernier = "";
    /// <summary>Un geste de plus, choisi comme par un robot, mais d'après ma vue seulement ; il part par le réseau, comme celui d'un joueur.</summary>
    public void StepMine()
    {
        if (!EnLigne) { Seul.StepMine(); return; }
        PlayerView v = Ligne.Vue; FlowIntent g = null;
        for (int essai = 0; v.hasFlow && essai < 12; essai++)
        {
            g = FlowBot.Act(v.flow, new Deck.Rules.Rng((ulong)(++_gestes * 7919 + v.playerId + 1))); if (g == null) return;
            if (g.Kind != Deck.Rules.Flow.IntentKind.UseVoice) break;
            // le possédé : FlowBot ne connaît que les anciennes Voix. Ici, un œil de Melchisedec, sur une cible que son écran propose ; sinon, un autre geste
            List<OptionV> yeux = v.flow.combat.voiceOptions.Where(o => o.allowed && o.targets.Count > 0).ToList();
            if (yeux.Count > 0) { OptionV oeil = yeux[_gestes % yeux.Count]; g = FlowIntent.Of(v.playerId, g.Kind, oeil.index, oeil.targets[_gestes % oeil.targets.Count]); break; }
            g = null;
        }
        if (g == null) return;
        string quoi = v.flow.phase + " " + g.Kind + " " + g.a + " " + g.b + " " + g.c; _fois = quoi == _dernier ? _fois + 1 : 0; _dernier = quoi;
        if (_fois >= 3 && g.Kind == Deck.Rules.Flow.IntentKind.PlayCard) g = FlowIntent.Of(v.playerId, Deck.Rules.Flow.IntentKind.EndTurn);   // un ange refuse ce coup-là : il finit son tour
        PlayerIntent i = PlayerIntent.Flow(v.playerId, g.Kind, g.a, g.b, g.c); if (g.pts != null) i.s1 = string.Join(",", g.pts);
        NetTable.Instance.Submit(i);
    }
}

public static class LaTable
{
    private static void Dit(string s) => Console.WriteLine("[JOUEUR] " + Time.unscaledTime.ToString("0.0").PadLeft(6) + " s : " + s);
    private static bool Attend(Func<bool> f, float sec, ref float depuis) { if (depuis < 0f) depuis = Time.unscaledTime; return !f() && Time.unscaledTime - depuis < sec; }

    public static IEnumerator Joue()
    {
        Siege.EnLigne = true; ArcanaAuthority.GrandMapMode = true;
        Ligne.Relie(); UnityEngine.Video.VideoPlayer.Duree = Film.N("film", 4f);
        IEnumerator salon = Salon(); while (salon.MoveNext()) yield return null;
        if (Ligne.Vue == null) { Dit("ÉCHEC : la partie n'a pas commencé"); yield break; }
        IEnumerator partie = UnJoueur.LaPartie();
        while (partie.MoveNext()) { Fuite(); yield return null; }
        if (NetTable.Instance != null) Dit("messages de la table lus : " + _messages);
        for (int k = 0; k < 600; k++) yield return null;   // les autres finissent de regarder : la table ne se ferme pas sous eux
    }

    /// <summary>Du menu à la partie : l'hôte crée la table, les autres la rejoignent par son code ; chacun donne son nom, prend son héros et se dit prêt.</summary>
    private static IEnumerator Salon()
    {
        bool hote = Film.O("role", "hote") == "hote"; string fichier = Film.O("code"), code = ""; int joueurs = 1 + (int)Film.N("invites", 1); float d = -1f;
        for (int k = 0; k < 30; k++) yield return null;
        TitleMenu titre = UnityEngine.Object.FindFirstObjectByType<TitleMenu>(); titre.SetVisible(false);
        if (hote)
        {
            Ligne.Appelle(Ligne.Jeu, "CreateGame");
            while (Attend(() => (code = Ligne.Dedans<string>(Ligne.Jeu, "_code") ?? "") != "", 20f, ref d)) yield return null; File.WriteAllText(fichier, code);
        }
        else
        {
            while (Attend(() => File.Exists(fichier) && (code = File.ReadAllText(fichier)) != "", 60f, ref d)) yield return null; Ligne.Appelle(Ligne.Jeu, "JoinGame", code);
        }
        d = -1f; while (Attend(() => NetTable.Instance != null && titre.TableMode && titre.Visible, 30f, ref d)) yield return null;
        Dit("au salon, code " + code); NetTable t = NetTable.Instance; if (t == null) yield break;
        t.Notice += m => { _messages++; Dit("message de la table : " + m); };
        for (int k = 0; k < 60; k++) yield return null;
        t.RequestName(Film.O("nom", "Zoé")); for (int k = 0; k < 30; k++) yield return null; t.RequestClass(Film.O("heros", "rat"));
        d = -1f; while (Attend(() => t.Lobby.seats.Count == joueurs && t.Lobby.seats.All(s => s.classId != ""), 30f, ref d)) yield return null;
        for (int k = 0; k < 60; k++) yield return null; Film.Photo("a_salon"); t.RequestReady(true); for (int k = 0; k < 20; k++) yield return null; Film.Photo("a_salon_pret");
        d = -1f; while (Attend(() => t.GameStarted && Ligne.Vue != null && Ligne.Interface?.Combat != null, 60f, ref d)) yield return null;
        if (Ligne.Vue != null) Dit("la partie part : siège " + Ligne.Vue.playerId + ", " + Ligne.Vue.className + (Ligne.Vue.isTraitor ? ", possédé" : ""));
    }
    private static int _messages, _lues; private static bool _possede;

    /// <summary>Un loyal ne reçoit jamais ce qui n'est qu'au possédé, ni la fin de l'histoire d'un autre.</summary>
    private static void Fuite()
    {
        PlayerView v = Ligne.Vue; if (v == null || v.over || v.flow == null) return;
        FlowView f = v.flow; List<EventLine> neuves = NetTable.Instance.MyLog.Skip(_lues).ToList(); _lues = NetTable.Instance.MyLog.Count; if (f.possessed) { _possede = true; return; } if (_possede) return;
        string quoi = f.secret != null && (f.secret.active || f.secret.objectiveName.Length > 0 || f.secret.shop.Count > 0 || f.secret.seals.Count > 0) ? "l'onglet du possédé"
            : v.powers.Count > 0 || v.traitorCharges > 0 || v.canUsePower ? "les voix du possédé"
            : neuves.Any(l => l.kind == "possession" && l.key == "possession_traitre" || l.kind == "objectif") ? "une ligne privée du possédé"
            : f.combat != null && f.combat.bossHand.Count > 0 ? "la main de Melchisedec" : null;
        if (quoi != null) { Dit("ÉCHEC : FUITE, un loyal reçoit " + quoi); _possede = true; }
    }
}
