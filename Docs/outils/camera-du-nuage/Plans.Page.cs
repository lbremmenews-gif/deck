// Les plans des petites vidéos de la page Steam : une seule action par plan, au rythme d'une vraie partie, rien de ce que montre le trailer.
using System; using System.Collections; using System.Collections.Generic; using System.Linq; using UnityEngine; using Deck.UI; using Deck.Authority; using Deck.Rules.Arcana; using Deck.Rules.Flow;
using PlayerView = Deck.Authority.PlayerView;
public static partial class Plans
{
    /// <summary>Le menu tel qu'il sera à la sortie : sans la plaque des notes de la bêta ni le numéro de version.</summary>
    sealed class SansBeta : MonoBehaviour { void LateUpdate() { foreach (var x in UnityEngine.Object.FindObjectsByType<TMPro.TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { string q = x.text ?? ""; if (q.StartsWith("version ")) x.gameObject.SetActive(false); else if (q == ReleaseNotes.Title && x.transform.parent != null) x.transform.parent.gameObject.SetActive(false); } } }
    /// <summary>Le menu : le Livre fermé sur la table, son œil suit la souris ; on clique dessus, il s'ouvre ; Échap le referme (la boucle est parfaite).</summary>
    public static IEnumerator Menu()
    {
        TitleMenu t = Plateau.Accueil(); t.gameObject.AddComponent<SansBeta>(); yield return 0.5f; if (t.DebugDiscordShown) { R.Appelle(t, "CloseDiscord"); yield return 0.8f; } yield return 1f; Film.Souris = new Vector2(1500, 1080 - 830); yield return 1f; Console.WriteLine("couverture : " + t.DebugOnCover + ", œil en " + TitleMenu.DebugCoverEye); Cadrage(); Film.Tourne = true;
        yield return 0.4f; yield return Film.Va(420, 760, 1.1f, 0.18f); yield return 0.25f; Vector2 o = TitleMenu.DebugCoverEye; yield return Film.Va(o.x, o.y, 0.9f, 0.12f); yield return 0.35f; yield return Film.Clic(); yield return Film.Va(1180, 760, 1.9f, 0.05f); yield return 3f; R.Appelle(t, "CloseBook"); yield return Film.Va(1500, 830, 1.35f); yield return 0.6f; Film.Tourne = false;
    }
    /// <summary>La collection, ouverte depuis le menu : un onglet de héros, le mur de cartes animées défile sans à-coup, puis l'onglet d'après.</summary>
    public static IEnumerator Collection()
    {
        TitleMenu t = Plateau.Accueil(); t.gameObject.AddComponent<SansBeta>(); yield return 1f; t.OpenBook(true); yield return 0.5f; t.OpenCollection(); yield return 0.8f; CombatScreen e = t.CollectionScreen; e.ShowCollectionTab((int)Film.N("onglet", 1)); yield return 1.2f; Cadrage(); Film.Tourne = true; float fin = Film.T + Film.N("sec", 8), v = Film.N("vitesse", 160), t0 = Film.T; while (Film.T < fin) { float u = Mathf.Clamp01((Film.T - t0 - 0.4f) / 1.2f) * Mathf.Clamp01((fin - 0.3f - Film.T) / 1.2f); e.DebugCollectionWheel(v * u / Film.Ips); yield return null; } Film.Tourne = false;
    }
    /// <summary>« VII · Le Chariot » : la carte coûte 1 de moins par ami qui a déjà attaqué ; on la garde levée, le prix tombe sous nos yeux, et on la joue pour rien.</summary>
    public static IEnumerator Chariot()
    {
        R.Reglages(); yield return Table(Film.O("rencontre", "ch2_c"), "crapaud", null, 3.4f, 2, 6); R.C.botsForOtherSeats = false; LocalGameController.BotPace = 9999; var f = R.K.Foes; int[] pv = (Film.O("pv") ?? "96,30,30").Split(',').Select(int.Parse).ToArray(); for (int i = 0; i < f.Count; i++) f[i].MaxHp = f[i].Hp = pv[Math.Min(i, pv.Length - 1)];
        R.Main(R.Moi, (int)Film.N("energie", 1), (Film.O("main") ?? "ventre_dur,chariot,bond").Split(',')); R.Main(0, 3, "pickpocket", "coup_fourre"); R.Main(2, 3, "regard_percant", "coup_de_bec"); R.Main(3, 3, "crachat", "morsure"); R.Rafraichis(); yield return 1.2f; Cadrage(); Film.Souris = new Vector2(1500, 1080 - 760); Film.Tourne = true;
        yield return 0.4f; Vector2 c = R.E.DebugHandPosNow(R.Place("chariot")); yield return Film.Va(c.x, c.y, 0.8f); yield return Tranquille(Film.N("avant", 1.1f));
        foreach (var (s, id) in new[] { (0, "pickpocket"), (2, "regard_percant"), (3, "crachat") }) { R.C.SubmitAs(PlayerIntent.Flow(s, Deck.Rules.Flow.IntentKind.PlayCard, R.Heros(s).Hand.FindIndex(x => x.Def.Id == id), R.K.Foes.First(x => x.Alive).Id, 0)); R.Rafraichis(); yield return Tranquille(Film.N("entre", 1.25f)); }
        yield return R.Tire(R.Place("chariot"), Ange(0), 0.3f, 0.6f, 0.15f); yield return Tranquille(Film.N("apres", 3.2f)); Film.Tourne = false;
    }
    /// <summary>Le possédé en plein combat : la page noire que lui seul voit, « L'Œil qui frappe », un ami visé ; puis ce que toute la table voit.</summary>
    public static IEnumerator Page()
    {
        int moi = (int)Film.N("siege", 2); yield return R.Partie(Graine, Film.O("heros", "hibou"), true, moi); R.Reglages(); R.Avance((int)Film.N("pas-carte", 4)); if (R.G.Run.Possessed != moi) R.G.Run.SetPossessed(moi); for (int i = 0; i < R.G.Run.EyeUsed.Length; i++) R.G.Run.EyeUsed[i] = false; R.Accepte(); foreach (var l in R.G.Run.Party) l.InPrison = false; R.Combat(Film.O("rencontre", "ch4_b"), R.Moi); yield return 0.6f; R.Accepte(); yield return 3.4f; R.Accepte(); R.C.botsForOtherSeats = false; LocalGameController.BotPace = 9999; Console.WriteLine("siège " + R.Moi + ", possédé " + R.G.Run.Possessed); foreach (var e in Vue(R.Moi).flow.secret.eyes) Console.WriteLine("œil " + e.id + " " + e.name + " prêt " + e.ready + " combat " + e.combat + " a " + e.a);
        Film.Souris = new Vector2(1330, 1080 - 560); foreach (var h in R.K.Heroes) h.Hp = h.MaxHp; if (Film.O("vies") != null) { int[] pv = Film.O("vies").Split(',').Select(int.Parse).ToArray(); for (int i = 0; i < R.K.Heroes.Count; i++) R.K.Heroes[i].Hp = Math.Min(R.K.Heroes[i].MaxHp, pv[i]); } foreach (var h in R.K.Heroes) Console.WriteLine("héros " + h.Id + " " + h.Name + " " + h.Hp + "/" + h.MaxHp + " + " + h.Armor + ", va recevoir " + R.K.IncomingFor(h)); R.Rafraichis(); yield return Tranquille(Film.N("calme", 1.5f)); Cadrage(); Film.Tourne = true; yield return 0.5f; yield return R.Clique(new Vector2(1806, 104), 0.8f); yield return 1.3f; yield return Film.Va(Film.N("ox", 411), Film.N("oy", 560), 0.8f); yield return Film.N("lit", 1.4f); yield return Film.Clic(); yield return 0.35f;
        int ami = (int)Film.N("ami", 3); Vector2 p = R.E.DebugUnitCenter(R.K.Heroes[ami].Id); yield return Film.Va(p.x, p.y, 0.8f); yield return 0.4f; yield return Film.Clic(); yield return Film.Va(p.x + 220, p.y + 330, 0.7f); yield return Film.N("apres", 3); Film.Tourne = false;
    }
    /// <summary>Le dernier combat vu par le possédé : il tient Melchisedec, choisit ses cartes d'or contre ses trois anciens amis, puis dit « J'ai parlé ».</summary>
    public static IEnumerator Trone()
    {
        int moi = (int)Film.N("siege", 2); yield return R.Partie(Graine, Film.O("heros", "hibou"), true, moi); R.Reglages();
        bool ok = R.C.AdvanceUntil(R.Moi, v => { bool s = v.over || R.G.Final && v.phase == "Combat" && v.hasFlow && v.flow.combat != null && v.flow.combat.iAmBoss && v.flow.combat.bossHand.Count > 0; if (!s) R.Immortels(true); return s; }, 90000); R.C.botsForOtherSeats = false; LocalGameController.BotPace = 9999; R.C.SelectSeat(R.Moi); Console.WriteLine("combat final : " + ok);
        for (int i = 0; i < 30; i++) { yield return 0.1f; R.Accepte(); } foreach (var h in R.K.Heroes) if (h.Hp > 0) h.Hp = h.MaxHp; R.Rafraichis(); yield return Tranquille(Film.N("calme", 14)); R.Accepte(); yield return Tranquille(1);
        var c = Vue(R.Moi).flow.combat; Console.WriteLine("annonce " + c.announcing + ", énergie " + c.bossEnergy + "/" + c.bossEnergyMax); foreach (var x in c.bossHand) Console.WriteLine("carte " + x.index + " " + x.id + " | " + x.name + " | " + x.cost + " | vise " + x.aim + " | " + (x.text ?? "").Replace("\n", " ")); foreach (var h in R.K.Heroes) Console.WriteLine("héros " + h.Id + " " + h.Hp + "/" + h.MaxHp + " en " + R.E.DebugUnitCenter(h.Id));
        Cadrage(); Film.Souris = new Vector2(1500, 1080 - 470); yield return 0.4f; Film.Tourne = true; yield return Tranquille(0.6f);
        foreach (string j in (Film.O("joue") ?? "oeil_frappe/1,hote_serres/1").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)) { var z = j.Split('/'); int k = Vue(R.Moi).flow.combat.bossHand.FindIndex(x => x.id == z[0] && x.playable); if (k < 0) { Console.WriteLine("! pas en main : " + z[0]); continue; } int place = R.E.DebugHandSlotOf(Vue(R.Moi).flow.combat.bossHand[k].index); Vector2 m = R.E.DebugHandPosNow(place); yield return Film.Va(m.x, m.y, 0.75f); yield return Tranquille(Film.N("lit", 1.1f)); Vector2 q = z.Length > 1 ? R.E.DebugUnitCenter(R.K.Heroes[int.Parse(z[1])].Id) : new Vector2(960, 470); yield return R.Tire(R.E.DebugHandSlotOf(Vue(R.Moi).flow.combat.bossHand[k].index), q, 0.1f, 0.6f, 0.15f); yield return Tranquille(Film.N("entre", 0.9f)); }
        if (Film.O("parle") != "0") { yield return R.Clique(new Vector2(Film.N("fx", 1722), Film.N("fy", 880)), 0.7f); yield return Film.Va(1500, 700, 0.6f); yield return Tranquille(Film.N("silence", 0.8f)); foreach (int j in R.C.Authority.Players) if (j != R.Moi) R.Finit(j); R.Rafraichis(); } yield return Tranquille(Film.N("apres", 4)); Film.Tourne = false;
    }
    /// <summary>Le tribunal, sans se presser : on hésite, on accuse, les bulletins tombent un par un, et cette fois c'était lui.</summary>
    public static IEnumerator Proces()
    {
        yield return Jusqua(Film.O("heros", "rat"), v => v.hasFlow && v.flow.phase == (int)FlowPhase.Tribunal && v.flow.tribunal.myVote == -2); R.C.botsForOtherSeats = false; int cible = (int)Film.N("accuse", 1), autre = (int)Film.N("retour", 2); foreach (var l in R.G.Run.Party) l.InPrison = false; Cadrage(); Film.Souris = new Vector2(1700, 1080 - 800); Film.Tourne = true; yield return Tranquille(Film.N("avant", 3.4f));
        var V = R.E.DebugVoteCards; if (V.TryGetValue(autre, out Vector2 q)) { yield return Film.Va(q.x, q.y, 0.8f); yield return Tranquille(0.6f); } if (V.TryGetValue(cible, out Vector2 p)) { yield return Film.Va(p.x, p.y, 0.7f); yield return Tranquille(0.5f); yield return Film.Clic(); } yield return Film.Va(1700, 830, 0.7f); yield return Tranquille(0.3f);
        foreach (int s in R.C.Authority.Players) if (s != R.Moi) { bool ok = R.C.SubmitAs(PlayerIntent.Flow(s, Deck.Rules.Flow.IntentKind.Accuse, s == cible ? autre : cible, 0, 0)); Console.WriteLine("siège " + s + " vote : " + ok + " à l'image " + Film.Index); yield return SansPancarte(Film.N("entre", 0.85f)); } yield return SansPancarte(Film.N("sec", 4)); Film.Tourne = false; Console.WriteLine("possédé : " + R.G.Run.Possessed);
    }
    /// <summary>La fête foraine du Diable : l'allée, une porte, puis le stand joué à la souris.</summary>
    public static IEnumerator Stand()
    {
        yield return Jusqua(Film.O("heros", "rat"), v => v.hasFlow && v.flow.phase != (int)FlowPhase.Bag && v.flow.phase != (int)FlowPhase.MapInfo && v.phase != "Combat", 2000); R.G.Fair.Fixed = (Film.O("stands") ?? "0,3,8,1").Split(',').Select(int.Parse).ToArray(); R.G.ForceFair(); R.Rafraichis(); yield return 1.5f; R.Accepte(); R.C.botsForOtherSeats = false; yield return 1.5f; Cadrage(); Film.Souris = new Vector2(1100, 1080 - 700); int porte = (int)Film.N("porte", 0); Film.Tourne = true; yield return Film.N("allee", 0.8f);
        yield return R.Clique(R.E.DebugFairStand(porte), 0.9f); yield return Film.N("fiche", 1.6f); yield return R.Clique(R.E.DebugFairPlay, 0.6f); yield return 0.1f; Console.WriteLine("stand : " + R.E.DebugFairId + " jeu " + R.E.DebugFairGame); float fin = Film.T + Film.N("sec", 9); while (Film.T < fin) { yield return JoueStand(R.E.DebugFairId, fin); yield return null; } Film.Tourne = false;
    }
    /// <summary>Un bon joueur au stand : il vise, attend, tire.</summary>
    static IEnumerator JoueStand(string id, float fin)
    {
        CombatScreen e = R.E; if (id == "tir") { float t = e.DebugFairTime; if (t < 0) { yield return null; yield break; } var ouvre = R.Lit<float[]>(e, "_tirOpen"); var ferme = R.Lit<float[]>(e, "_tirClose"); var X = R.Lit<float[]>(typeof(CombatScreen), "TirX"); var Y = R.Lit<float[]>(typeof(CombatScreen), "TirY"); int c = -1; for (int i = 0; i < 12; i++) if (ferme[i] > t + 0.75f && (c < 0 || ferme[i] < ferme[c])) c = i; if (c < 0) { yield return null; yield break; } yield return Film.Va(X[c % 4], Y[c / 4], 0.55f); yield return 0.08f; yield return Film.Clic(); yield return 0.35f; }
        else { yield return 0.5f; if (Film.O("clics") != null) yield return Film.Clic(); }
    }
    /// <summary>« Le sort est tombé sur toi » : la carte du Possédé, le secret, et la main qui accepte.</summary>
    public static IEnumerator Role()
    {
        ArcanaAuthority.GrandMapMode = true; string h = Film.O("heros", "rat"); GameLaunch.Solo(true, h); LocalGameController c = R.C = Plateau.Partie(Graine, false); yield return null; yield return null; c.DebugNoSave = true; R.G.Run.SetPossessed(c.Seat); PlayerPrefs.SetInt("salem_guide", 0); foreach (int p in c.Authority.Players) if (p != c.Seat) c.Ui.MarkRevealSeen(p); if (Film.O("oeil") == null) { for (int i = 0; i < 12; i++) { if (FilmPlayer.Playing) FilmPlayer.Stop(); c.Ui.SkipCinematic(); if (c.Ui.Entracte != null) c.Ui.Entracte.Skip(); yield return 0.1f; } }
        Narrator.Subtitles = false; Narrator.Hide(); R.Rafraichis(); yield return Film.N("attente", 0.6f); Console.WriteLine("rôle à l'écran : " + c.Ui.DebugRoleShown + ", film " + FilmPlayer.Playing); Cadrage(); Film.Souris = new Vector2(1500, 1080 - 900); Film.Tourne = true; yield return Film.N("sec", 6); yield return R.Clique(new Vector2(1835, 950), 0.8f); yield return 1.2f; Film.Tourne = false;
    }
    /// <summary>Le bazar de Salem : du hall au comptoir, on regarde trois articles, on en achète un.</summary>
    public static IEnumerator Bazar()
    {
        yield return Jusqua(Film.O("heros", "rat"), v => v.hasFlow && v.flow.phase != (int)FlowPhase.Bag && v.phase != "Combat", 2000); R.C.botsForOtherSeats = false; R.G.ForceHotel(); foreach (var l in R.G.Run.Party) l.Gold = 200; R.C.SelectSeat(R.Moi == 0 ? 2 : 0); R.Rafraichis(); yield return 1.5f; R.Accepte(); yield return 1.5f; foreach (var it in Vue(R.Moi).flow.hotel.shop) Console.WriteLine("article " + it.index + " " + it.kind + " " + it.name + " " + it.price); Cadrage(); Film.Souris = new Vector2(1000, 1080 - 900); Film.Tourne = true; yield return Film.N("hall", 1.2f); yield return R.Clique(new Vector2(Film.N("bx", 1535), Film.N("by", 830)), 0.8f); yield return 1f;
        foreach (string q in (Film.O("passe") ?? "430/330,630/330,1510/330").Split(',')) { var z = q.Split('/').Select(float.Parse).ToArray(); yield return Film.Va(z[0], z[1], 0.6f); yield return Film.N("regarde", 0.9f); } yield return Film.Clic(); yield return Film.N("apres", 3); Film.Tourne = false;
    }
    /// <summary>Lance un mini-jeu à quatre et attend qu'il parte.</summary>
    static IEnumerator LanceLive(string id)
    {
        yield return Jusqua(Film.O("heros", "rat"), v => v.hasFlow && v.flow.phase != (int)FlowPhase.Bag && v.flow.phase != (int)FlowPhase.MapInfo && v.phase != "Combat", 2000); LocalGameController.LiveRealTime = true; R.E.DebugDismissNotice(); R.G.ForceLive(id); R.Rafraichis(); yield return 1f; R.Accepte(); yield return 0.5f; yield return R.Clique(R.E.DebugLiveReady, 0.2f); for (int i = 0; i < 400 && (R.G.LiveNow == null || R.G.LiveNow.T < 0.2f); i++) yield return 0.05f; Console.WriteLine("mini-jeu parti : " + (R.G.LiveNow != null));
    }
    /// <summary>Le champ, la nuit : je vois la forme mais je n'ai pas d'appareil ; je crie la cachette, un ami prend la photo.</summary>
    public static IEnumerator Champ()
    {
        yield return LanceLive("champ"); var g = (LiveChamp)R.G.LiveNow; Console.WriteLine("témoin : " + !g.Shooter(R.Moi)); Film.Souris = new Vector2(1010, 1080 - 760); yield return Film.N("debut", 0.6f); Cadrage(); Film.Tourne = true; int dernier = -1; float fin = Film.T + Film.N("sec", 9);
        while (Film.T < fin && R.G.LiveNow != null) { int ou = g.SheIsAt; if (ou >= 0 && ou != dernier) { dernier = ou; Console.WriteLine("elle est à " + LiveChamp.Spots[ou] + " à l'image " + Film.Index); yield return 0.55f; Vector2 q = CombatScreen.DebugChampSpot(ou); yield return Film.Va(q.x, q.y, 0.65f); yield return 0.12f; yield return Film.Clic(); } yield return null; } Film.Tourne = false;
    }
    /// <summary>La statue : elle n'avance que si personne ne la regarde. On cligne des yeux ; à chaque fois, elle est plus près. La boucle finit et commence les yeux fermés.</summary>
    public static IEnumerator Statue()
    {
        yield return LanceLive("statue"); var g = (LiveStatue)R.G.LiveNow; Vector2 p = new Vector2(480, 540); Film.Pose(p, false); yield return 1.2f; float[] d = (Film.O("loin") ?? "74,46,20").Split(',').Select(float.Parse).ToArray(); g.Dist[0] = d[0]; Cadrage(); Film.Tourne = true; yield return Film.N("noir", 0.45f);
        for (int i = 0; i < d.Length; i++) { g.Dist[0] = d[i]; Film.Pose(p, true); yield return Film.N("ouvre", 2.2f) + (i == d.Length - 1 ? 0.5f : 0f); Film.Pose(p, false); yield return Film.N("ferme", 0.8f); } Film.Tourne = false;
    }
    /// <summary>Les rencontres du jeu, et leurs anges.</summary>
    public static IEnumerator ListeRencontres() { yield return R.Partie(Graine, "rat"); foreach (var e in R.G.Cat.Encounters) Console.WriteLine(e.Key + " | " + e.Value.Name + " | " + e.Value.Backdrop + " | " + string.Join(",", e.Value.Foes)); }
}
