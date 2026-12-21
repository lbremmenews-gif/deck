using System;
using System.Linq;
using Deck.Authority;

namespace Deck.AuthorityCheck
{
    /// Joue des parties entières par l'hôte Unity (ArcanaAuthority), tous sièges tenus par le robot,
    /// en passant par les mêmes vues et les mêmes intentions que les écrans. Sort en erreur au moindre blocage.
    public static class Program
    {
        /// « attente N [graine] » : N parties où un siège sur deux est un vrai joueur qui change d'avis (il reprend son tour, il n'est plus
        /// prêt, il clique deux fois), les autres des robots. En erreur si la table attend quelqu'un qui n'a rien à faire (21 décembre :
        /// Loïc voyait « En attente des autres », et « prêt » venait de devenir annulable).
        private static int Waiting(int games, int from)
        {
            ArcanaAuthority.GrandMapMode = true;
            int stuck = 0, errors = 0, turns = 0, readies = 0, over = 0;
            for (int g = 0; g < games; g++)
            {
                int seed = from + g;
                var rng = new Random(seed);
                var auth = ArcanaAuthority.NewGame((ulong)(uint)seed, ArcanaAuthority.ClassIds, null, true);
                auth.Start();
                int idle = 0;
                for (int i = 0; i < 60000 && auth.Game.Phase != Deck.Rules.Flow.FlowPhase.Over && idle < 40; i++)
                {
                    bool acted = false;
                    foreach (int p in auth.Players)
                    {
                        if (p % 2 == 0 && rng.Next(3) == 0) continue;   // un vrai joueur prend son temps
                        try
                        {
                            AuthorityUpdate u = auth.BotStep(p);
                            if (u != null && u.Ok) acted = true;
                            if (u != null && !u.Ok) { errors++; if (errors < 6) Console.WriteLine("graine " + seed + ", " + auth.Game.Phase + ", siège " + p + " : " + u.Error); }
                        }
                        catch (Exception e) { errors++; if (errors < 6) Console.WriteLine("graine " + seed + ", " + auth.Game.Phase + ", siège " + p + " : " + e); }
                        if (p % 2 != 0 || rng.Next(6) != 0) continue;
                        // il change d'avis : au plus une fois sur six, pour que la partie avance
                        PlayerView v = auth.ViewFor(p);
                        if (v.phase == "Combat" && v.endedTurn && v.flow.combat.canResume) { if (auth.Submit(PlayerIntent.Flow(p, Deck.Rules.Flow.IntentKind.ResumeTurn, -1, -1, -1)).Ok) turns++; }
                        else if (auth.Game.Phase == Deck.Rules.Flow.FlowPhase.Hotel && v.flow.hotel.ready) { if (auth.Submit(PlayerIntent.Flow(p, Deck.Rules.Flow.IntentKind.HotelReady, 0, -1, -1)).Ok) readies++; }
                        else if (auth.Game.Phase == Deck.Rules.Flow.FlowPhase.Fair) { if (auth.Submit(PlayerIntent.Flow(p, Deck.Rules.Flow.IntentKind.FairReady, 0, -1, -1)).Ok) readies++; }
                        else if (auth.Game.Phase == Deck.Rules.Flow.FlowPhase.MapInfo) auth.Submit(PlayerIntent.Flow(p, Deck.Rules.Flow.IntentKind.MapAck, -1, -1, -1));
                    }
                    idle = acted ? 0 : idle + 1;
                }
                if (auth.Game.Phase == Deck.Rules.Flow.FlowPhase.Over) { over++; continue; }
                stuck++;
                Console.WriteLine("BLOQUÉE graine " + seed + " : " + auth.Game.Phase + " ; prêts " + string.Join("", auth.ViewFor(0).flow.seats.Select(x => x.ready ? "1" : "0")));
            }
            Console.WriteLine(games + " parties : " + over + " finies, " + stuck + " bloquées, " + errors + " gestes refusés ou en erreur ; tours repris " + turns + ", « prêt » annulés " + readies);
            return stuck > 0 ? 1 : 0;
        }

        /// « graines-conseil » : quelles parties courtes de robots arrivent jusqu'au Conseil (pour choisir les graines de ClickTest.LotConseil).
        /// Même boucle que LocalGameController.AdvanceUntil : chaque siège joue un geste de robot à son tour.
        private static int CouncilSeeds()
        {
            ArcanaAuthority.CouncilScreens = true;
            var good = new System.Collections.Generic.List<int>();
            for (int seed = 1; seed <= 60; seed++)
            {
                var auth = ArcanaAuthority.NewGame((ulong)(uint)seed, ArcanaAuthority.ClassIds, null, false);
                auth.Start();
                bool met = false;
                for (int i = 0; i < 20000 && !met && auth.Game.Phase != Deck.Rules.Flow.FlowPhase.Over; i++)
                {
                    bool acted = false;
                    foreach (int p in auth.Players)
                    {
                        AuthorityUpdate u = auth.BotStep(p);
                        if (u == null || !u.Ok) continue;
                        acted = true;
                        if (auth.Game.Phase == Deck.Rules.Flow.FlowPhase.Council) { met = true; break; }
                    }
                    if (!acted) break;
                }
                if (met) good.Add(seed);
            }
            Console.WriteLine("Parties courtes qui arrivent au Conseil (graines 1 à 60) : " + string.Join(", ", good));
            return 0;
        }

        /// « essai-conseil » : rejoue sans écran les gestes de ClickTest.LotConseil (les autres m'élisent Chef, je donne les Atouts,
        /// je réquisitionne une carte, les autres s'épinglent, je glisse ma fiche blanche) et dit ce que la vue montre à chaque étape.
        private static int CouncilWalk()
        {
            ArcanaAuthority.CouncilScreens = true;
            int done = 0;
            foreach (int seed in new[] { 3, 5, 11, 13, 21, 29, 34, 42 })
            {
                var auth = ArcanaAuthority.NewGame((ulong)(uint)seed, ArcanaAuthority.ClassIds, null, false);
                auth.Start();
                const int me = 0;
                Func<int, bool> at = st => { PlayerView v = auth.ViewFor(me); return v.hasFlow && !v.over && v.flow.phase == 9 && v.flow.council.stage == st; };
                Func<bool> stepAll = () => { bool acted = false; foreach (int p in auth.Players) { AuthorityUpdate u = auth.BotStep(p); if (u != null && u.Ok) { acted = true; if (at(0)) return true; } } return acted; };
                for (int i = 0; i < 20000 && !at(0) && auth.Game.Phase != Deck.Rules.Flow.FlowPhase.Over; i++) if (!stepAll()) break;
                if (!at(0)) { Console.WriteLine("graine " + seed + " : pas de Conseil"); continue; }
                var others = auth.Players.Where(p => p != me).ToList();
                Func<int, int, int, int, bool> say = (p, a, b, c) => auth.Submit(PlayerIntent.Flow(p, Deck.Rules.Flow.IntentKind.Council, a, b, c)).Ok;
                var cz = auth.ViewFor(me).flow.council;
                Console.WriteLine("graine " + seed + " : Bilan, " + cz.rows.Count + " lignes, titres " + string.Join(" / ", cz.titles.Select(t => t.title + " " + t.player)) + ", faits " + cz.minutes.Count + ", règle " + cz.rules.Length + " car.");
                if (!say(me, 0, -1, -1)) return Fail("« vu » refusé");
                foreach (int p in others) say(p, 0, -1, -1);
                if (!at(1)) return Fail("pas d'élection après le Bilan");
                foreach (int p in others)
                {
                    var cs = auth.ViewFor(p).flow.council.candidates;
                    var mine = cs.FirstOrDefault(o => o.index == me && o.allowed); var any = cs.FirstOrDefault(o => o.index >= 0 && o.allowed);
                    say(p, mine != null ? me : any.index, -1, -1);
                }
                cz = auth.ViewFor(me).flow.council;
                Console.WriteLine("  Chef : " + cz.ballots.Count + " votes visibles, règle " + cz.rules.Length + " car.");
                say(me, cz.candidates.First(o => o.index >= 0 && o.allowed).index, -1, -1);
                if (at(1) || auth.ViewFor(me).flow.chief < 0) return Fail("pas de Chef élu");
                Console.WriteLine("  Chef élu : " + auth.ViewFor(me).flow.chief + (auth.ViewFor(me).flow.chief == me ? " (moi)" : ""));
                int rounds = 0;
                while (at(2) && rounds++ < 4)
                {
                    cz = auth.ViewFor(me).flow.council;
                    int cur = cz.atoutIndex;
                    Console.WriteLine("  Atout " + cur + " : " + cz.atouts[cur].name + " (cadre " + cz.atouts[cur].classId + ", atout " + cz.atouts[cur].atout + ", texte " + cz.atouts[cur].text.Length + " car.)");
                    foreach (int p in others) { var any = auth.ViewFor(p).flow.council.candidates.FirstOrDefault(o => o.index >= 0 && o.allowed); if (any != null) say(p, any.index, -1, -1); }
                    var mineOk = auth.ViewFor(me).flow.council.candidates.FirstOrDefault(o => o.index >= 0 && o.allowed);
                    if (mineOk == null) return Fail("aucun joueur à qui donner l'Atout");
                    say(me, mineOk.index, -1, -1);
                    if (at(2) && auth.ViewFor(me).flow.council.atoutIndex == cur) return Fail("l'Atout n'est pas donné");
                }
                if (!at(3)) return Fail("pas de Réquisition après les Atouts");
                cz = auth.ViewFor(me).flow.council;
                Console.WriteLine("  Réquisition : decks " + string.Join(", ", cz.decks.Select(d => d.player + ":" + d.cards.Count + " cartes dont " + d.cards.Count(k => k.takeable) + " prenables")) + ", à moi de jouer " + cz.iAct);
                if (cz.iAct)
                {
                    var from = cz.decks.First(d => d.cards.Any(k => k.takeable));
                    var card = from.cards.First(k => k.takeable);
                    int to = auth.Players.First(p => p != me && p != from.player);
                    if (!say(me, from.player, card.index, to)) return Fail("Réquisition refusée");
                    Console.WriteLine("  je prends « " + card.name + " » à " + from.player + " pour " + to);
                }
                else for (int i = 0; i < 50 && at(3); i++) stepAll();
                if (!at(4)) return Fail("pas de Soupçon après la Réquisition");
                foreach (int p in others) say(p, others.First(o => o != p), -1, -1);
                Console.WriteLine("  Soupçon : " + auth.ViewFor(me).flow.council.ballots.Count + " épingles visibles");
                say(me, -1, -1, -1);
                PlayerView end = auth.ViewFor(me);
                if (end.hasFlow && end.flow.phase == 9) return Fail("le Conseil ne se lève pas");
                Console.WriteLine("  levé : phase " + end.flow.phase + ", surveillé " + end.flow.watched + " (attendu " + others[0] + "), compte rendu « " + end.flow.notice.title + " » " + end.flow.notice.lines.Count + " lignes");
                if (others.Count >= 3 && end.flow.watched != others[0]) return Fail("le plus épinglé n'est pas surveillé");
                // jusqu'au combat suivant : la main du surveillé est-elle montrée ?
                for (int i = 0; i < 4000; i++)
                {
                    PlayerView v = auth.ViewFor(me);
                    if (v.over) break;
                    if (v.phase == "Combat" && v.flow.combat.heroes.Any(h => h.open && h.openHand.Count > 0)) { Console.WriteLine("  combat suivant : main à découvert de " + string.Join(", ", v.flow.combat.heroes.Where(h => h.open).Select(h => h.name + " (" + h.openHand.Count + " cartes)"))); break; }
                    if (!stepAll()) break;
                }
                done++;
            }
            Console.WriteLine("OK : " + done + " Conseils menés comme le test au clic.");
            return done > 0 ? 0 : 1;
        }

        public static int Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "attente") return Waiting(args.Length > 1 ? int.Parse(args[1]) : 40, args.Length > 2 ? int.Parse(args[2]) : 1);
            if (args.Contains("graines-conseil")) return CouncilSeeds();
            if (args.Contains("essai-conseil")) return CouncilWalk();
            if (args.Contains("sauvegarde-ecrire")) return SaveCheck.CrossWrite(args[1], args.Contains("carte"));
            if (args.Contains("sauvegarde-lire")) return SaveCheck.CrossRead(args[1]);
            if (args.Contains("sauvegarde")) return SaveCheck.Run(args.Length > 1 && int.TryParse(args[1], out int sg) ? sg : 10, args.Contains("carte"));
            int games = args.Length > 0 ? int.Parse(args[0]) : 20;
            // « indices » en deuxième argument : les épreuves, la Veillée et les dépositions sont jouées aussi (ce que fera le jeu quand leurs écrans seront là).
            if (args.Length > 1 && args[1] == "indices") ArcanaAuthority.CluesEnabled = true;
            // « conseil » : le Conseil d'après gardien est joué aussi (dans le jeu, il attend encore son écran).
            if (args.Contains("conseil")) ArcanaAuthority.CouncilScreens = true;
            if (args.Contains("carte")) ArcanaAuthority.GrandMapMode = true; // la grande carte (FlowOptions.GrandMap())
            // « taille » en dernier argument : mesure ce que pèse une vue envoyée à un invité (JSON compressé, comme NetCodec côté Unity).
            bool sizes = args.Length > 0 && args[args.Length - 1] == "taille";
            // « chahut » : entre deux gestes des robots, un joueur envoie n'importe quoi (mauvais moment, mauvaise cible, valeurs absurdes),
            // comme un vrai joueur qui clique partout ou un jeu d'une autre version. L'hôte doit refuser sans erreur et la partie doit finir.
            bool rowdy = args.Contains("chahut") || args.Contains("sieges");
            // « sieges » seul : les classes tournent de siège en siège, sans demandes au hasard
            int rowdyChance = args.Contains("chahut") ? 30 : 0;
            var rowdyRng = new Random(20261208);
            var faults = new System.Collections.Generic.Dictionary<string, int>();
            int rowdySent = 0, rowdyTaken = 0;
            var lastTaken = new System.Collections.Generic.List<string>();
            long sizeSum = 0; int sizeN = 0, sizeMax = 0, rawMax = 0; string sizeWhere = "";
            var jsonOpt = new System.Text.Json.JsonSerializerOptions { IncludeFields = true };
            int table = 0, finals = 0, spoken = 0, thrills = 0, councils = 0, plantsSent = 0, sharesSent = 0;
            for (int g = 0; g < games; g++)
            {
                bool full = g % 2 == 0;
                string[] classes = { "bouffon", "guerrier", "pretre", "mage" };
                // en chahut, les classes changent de siège d'une partie à l'autre (l'hôte n'est pas toujours le Rat)
                if (rowdy) classes = Enumerable.Range(0, 4).Select(i => classes[(i + g / 2) % 4]).ToArray();
                var auth = ArcanaAuthority.NewGame((ulong)(g + 1), classes, null, full);
                auth.Start();
                int steps = 0; bool sawFinal = false, wasCouncil = false, planted = false, shared = false;
                while (true)
                {
                    PlayerView v0 = auth.ViewFor(0);
                    if (v0.over) break;
                    bool inCouncil = auth.Game.Phase == Deck.Rules.Flow.FlowPhase.Council;
                    if (inCouncil && !wasCouncil) councils++;
                    wasCouncil = inCouncil;
                    bool moved = false;
                    foreach (int p in auth.Players)
                    {
                        PlayerView v = auth.ViewFor(p);
                        if (v.over) break;
                        if (!v.hasFlow || v.flow.player != p) return Fail("vue sans déroulé");
                        if (!v.isTraitor && (v.flow.secret.active || v.traitorCharges > 0 || v.powers.Count > 0)) return Fail("fuite chez un loyal");
                        if (v.flow.combat.final) sawFinal = true;
                        // « Sous la porte », par le chemin de l'écran (PlayerIntent) : une fois par partie, le possédé glisse une piste
                        // et un joueur montre une fiche. L'hôte doit accepter les deux (voir UI/CombatScreen.Door.cs).
                        if (!planted && v.flow.possessed && v.flow.plantsLeft > 0 && v.flow.plantOptions.Count > 0)
                        {
                            var o = v.flow.plantOptions[0];
                            int to = auth.Players.First(x => x != p);
                            if (!auth.Submit(PlayerIntent.Plant(p, to, o.stat, o.form, o.fight)).Ok) return Fail("l'hôte refuse une piste glissée sous une porte (partie " + g + ")");
                            if (auth.ViewFor(p).flow.plantsLeft != v.flow.plantsLeft - 1) return Fail("la piste glissée n'est pas comptée");
                            planted = true; plantsSent++;
                            v = auth.ViewFor(p);
                        }
                        if (!shared && v.flow.fiches.Count > 0 && v.flow.seats.First(x => x.player == p).shares > 0)
                        {
                            int to = auth.Players.First(x => x != p), before = auth.ViewFor(to).flow.fiches.Count;
                            if (!auth.Submit(PlayerIntent.Flow(p, Deck.Rules.Flow.IntentKind.Share, v.flow.fiches[0].index, to)).Ok) return Fail("l'hôte refuse une fiche montrée (partie " + g + ")");
                            var got = auth.ViewFor(to).flow.fiches;
                            if (got.Count != before + 1 || got[got.Count - 1].from != p) return Fail("la fiche montrée n'arrive pas chez l'autre joueur");
                            shared = true; sharesSent++;
                            v = auth.ViewFor(p);
                        }
                        if (sizes && steps % 7 == 0)
                        {
                            byte[] raw = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(v, jsonOpt);
                            using var ms = new System.IO.MemoryStream();
                            using (var gz = new System.IO.Compression.GZipStream(ms, System.IO.Compression.CompressionLevel.Fastest, true)) gz.Write(raw, 0, raw.Length);
                            int z = (int)ms.Length;
                            sizeSum += z; sizeN++;
                            if (z > sizeMax) { sizeMax = z; rawMax = raw.Length; sizeWhere = "partie " + g + ", phase " + v.phase; }
                        }
                        if (rowdyChance > 0 && rowdyRng.Next(100) < rowdyChance)
                        {
                            PlayerIntent wild = Wild(rowdyRng, auth.Players.Count);
                            AuthorityUpdate w;
                            try { w = auth.Submit(wild); }
                            catch (Exception e) { return Fail("partie " + g + ", phase " + auth.ViewFor(0).phase + " : erreur non rattrapée sur " + Show(wild) + " : " + e); }
                            rowdySent++;
                            if (w.Ok) { moved = true; rowdyTaken++; lastTaken.Add(auth.ViewFor(0).phase + " : " + Show(wild)); if (lastTaken.Count > 8) lastTaken.RemoveAt(0); }
                            else if (w.Error != null && w.Error.StartsWith("Action refusée : "))
                            {
                                string key = auth.ViewFor(0).phase + " | " + Show(wild) + " | " + w.Error;
                                string kind = auth.ViewFor(0).phase + " | genre " + wild.kind + (wild.kind == 10 ? "/" + wild.a : "") + " | " + w.Error;
                                faults[kind] = faults.TryGetValue(kind, out int n) ? n + 1 : 1;
                                if (faults.Count <= 12 && faults[kind] == 1) Console.Error.WriteLine("  erreur rattrapée, partie " + g + " : " + key);
                            }
                            if (auth.ViewFor(0).over) break;
                        }
                        AuthorityUpdate u = auth.BotStep(p);
                        if (u == null) continue;
                        moved |= u.Ok;
                        if (!u.EventsFor.ContainsKey(p)) return Fail("événements manquants");
                        // le Lecteur dit la même chose à toute la table
                        string heard = string.Join("|", u.EventsFor[p].Where(l => l.kind == "lecteur").Select(l => l.key));
                        foreach (int q in auth.Players)
                            if (string.Join("|", u.EventsFor[q].Where(l => l.kind == "lecteur").Select(l => l.key)) != heard) return Fail("le Lecteur ne dit pas la même chose à tous");
                        if (u.EventsFor[p].Any(l => l.kind == "voix_off")) return Fail("occasion de voix off non filtrée");
                        spoken += u.EventsFor[p].Count(l => l.kind == "lecteur");
                        thrills += u.EventsFor[p].Count(l => l.kind == "ressenti");
                    }
                    if (!moved)
                    {
                        foreach (string l in lastTaken) Console.Error.WriteLine("  demande acceptée avant le blocage : " + l);
                        var cb = auth.ViewFor(0).flow.combat;
                        Console.Error.WriteLine("  combat " + cb.encounterId + ", tour " + cb.round + ", final " + cb.final + ", annonce " + cb.announcing + ", boss " + cb.bossPlayer);
                        foreach (var h in cb.heroes) Console.Error.WriteLine("    héros " + h.player + " " + h.classId + " pv " + h.hp + " debout " + h.alive + " fini " + h.ended + " énergie " + h.energy + " main " + h.handCount);
                        foreach (var f in cb.foes) Console.Error.WriteLine("    ange " + f.foeId + " pv " + f.hp);
                        foreach (int q in auth.Players) { var vq = auth.ViewFor(q).flow; Console.Error.WriteLine("    vue " + q + " : " + Deck.Authority.ArcanaAuthority.PhaseLabel(vq)); }
                        return Fail("partie " + g + " bloquée en phase " + auth.ViewFor(0).phase);
                    }
                    if (++steps > 200000) return Fail("partie " + g + " trop longue");
                }
                PlayerView end = auth.ViewFor(0);
                if (end.flow.over.winner == "restes") table++;
                if (sawFinal) finals++;
            }
            if (sizes && sizeN > 0) Console.WriteLine("Taille d'une vue compressée : moyenne " + (sizeSum / sizeN) + " octets, maximum " + sizeMax + " octets (" + rawMax + " avant compression ; " + sizeWhere + ").");
            if (rowdyChance > 0)
            {
                Console.WriteLine("Chahut : " + rowdySent + " demandes au hasard, " + rowdyTaken + " acceptées (elles étaient permises), " + faults.Values.Sum() + " erreurs rattrapées de " + faults.Count + " sortes.");
                foreach (var kv in faults.OrderByDescending(k => k.Value).Take(30)) Console.WriteLine("  " + kv.Value + " × " + kv.Key);
                if (faults.Count > 0) return Fail("des demandes absurdes font lever une erreur dans les règles (l'état de la partie peut en rester abîmé)");
            }
            if (ArcanaAuthority.CouncilScreens) Console.WriteLine("Conseils tenus : " + councils + ".");
            if (ArcanaAuthority.CluesEnabled) Console.WriteLine("Sous la porte, par le chemin de l'écran : " + plantsSent + " pistes glissées, " + sharesSent + " fiches montrées.");
            Console.WriteLine("OK : " + games + " parties jouées par l'hôte Unity. La table gagne " + table + ", combat final atteint " + finals + ". Répliques du Lecteur : " + spoken + ", moments de ressenti : " + thrills + ".");
            return 0;
        }

        private static readonly int[] Odd = { -2, -1, 0, 1, 2, 3, 4, 5, 6, 7, 9, 12, 40, 99, 1000, int.MinValue, int.MaxValue };
        private static readonly string[] OddText = { "", "", "", "abc", "1,2,3,4", "5,5", "3,0,0,1", "3,9,9,99", "-1,-1,-1,-1", "1,2,3", "900,500,1000,520,1100,560", "x,y", null };

        /// Une demande tirée au hasard : souvent une intention du déroulé (genre 10), avec des paramètres plausibles ou absurdes.
        private static PlayerIntent Wild(Random r, int players)
        {
            var i = new PlayerIntent { playerId = r.Next(20) == 0 ? r.Next(-1, players + 2) : r.Next(players), kind = r.Next(4) == 0 ? r.Next(-1, 12) : 10 };
            bool tame = r.Next(3) > 0;   // deux fois sur trois, des petites valeurs : celles qui passent les premiers contrôles
            i.a = i.kind == 10 ? r.Next(-1, 34) : tame ? r.Next(-1, 6) : Odd[r.Next(Odd.Length)];
            i.b = tame ? r.Next(-1, 8) : Odd[r.Next(Odd.Length)];
            i.c = tame ? r.Next(-1, 8) : Odd[r.Next(Odd.Length)];
            i.d = tame ? r.Next(-1, 8) : Odd[r.Next(Odd.Length)];
            i.s1 = OddText[r.Next(OddText.Length)];
            return i;
        }

        private static string Show(PlayerIntent i) => "joueur " + i.playerId + ", genre " + i.kind + ", a " + i.a + ", b " + i.b + ", c " + i.c + ", d " + i.d + ", s1 « " + i.s1 + " »";

        private static int Fail(string why) { Console.Error.WriteLine("ÉCHEC : " + why); return 1; }
    }
}
