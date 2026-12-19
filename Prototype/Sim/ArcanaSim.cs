using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Deck.Rules;
using Deck.Rules.Arcana;

namespace Deck.Sim
{
    /// Simulation du combat à deck : campagnes entières jouées par des bots, pour équilibrer.
    public static class ArcanaSim
    {
        // EVENT : un événement voté. Un seul tribunal par partie, à l'hôtel du milieu (demande de Loïc).
        private static bool MapMode;
        private static int MapLength = int.Parse(Environment.GetEnvironmentVariable("PAS") ?? "0");

        /// Une marche sur la grande carte : des cases tirées dans ses proportions (26 combats dont 15 % d'anges majeurs, 16 événements,
        /// 10 nuées, 6 coffres, 3 hôtels, 3 Gardiens, 3 Sacres, 7 cases sans effet sur les decks), le Tribunal après le 8e pas, puis la Porte.
        private static string[] MapPath(ArcanaCatalog cat, Rng rng)
        {
            int len = MapLength > 0 ? MapLength : 8 + rng.Next(7);
            List<string> plain = cat.Encounters.Values.Where(e => !e.Boss && !e.Elite && e.Foes.Count > 0 && e.Id != "final").Select(e => e.Id).ToList();
            List<string> elite = cat.Encounters.Values.Where(e => e.Elite && !e.Boss).Select(e => e.Id).ToList();
            List<string> guard = cat.Encounters.Values.Where(e => e.Boss && e.Id != "final" && e.Id != "diable").Select(e => e.Id).ToList();
            var path = new List<string>();
            bool guarded = false, slept = false;
            for (int i = 0; i < len - 1; i++)
            {
                // Proportions du fil « grande carte » (8 décembre au soir) : près d'un pas sur deux est un combat.
                int r = rng.Next(76);
                string step = r < 30 ? plain[rng.Next(plain.Count)] : r < 35 ? elite[rng.Next(elite.Count)] : r < 49 ? "EVENT" : r < 57 ? "NUEE" : r < 61 ? "VIDE"
                    : r < 67 ? "CHEST" : r < 70 ? "HOTEL" : r < 73 ? "GARDIEN" : "SACRE";
                // La première case est toujours calme ou un combat simple ; un seul Gardien et un seul hôtel par marche.
                if (i == 0 && (step == "GARDIEN" || elite.Contains(step))) step = plain[rng.Next(plain.Count)];
                if (step == "GARDIEN") { if (guarded || i < 3) step = plain[rng.Next(plain.Count)]; else { guarded = true; step = guard[rng.Next(guard.Count)]; } }
                if (step == "HOTEL") { if (slept) step = "NUEE"; else slept = true; }
                path.Add(step);
                if (i == 7) path.Add("TRIBUNAL");
            }
            path.Add("diable");
            return path.ToArray();
        }

        private static string[] Path = { "marge", "EVENT", "choeur", "HOTEL", "rature", "EVENT", "soupcon", "main_de_dieu", "HOTEL", "lune", "EVENT", "HOTEL", "diable" };

        /// La partie complète : six chapitres, deux rencontres normales, un hôtel, un élite, un hôtel, un boss.
        private static string[] ChapterPath()
        {
            var p = new List<string>();
            for (int ch = 1; ch <= 6; ch++)
            {
                // Le sous-boss, la Main de Dieu, barre l'entrée du quatrième ciel (juste après le tribunal du milieu).
                if (ch == 4) p.Add("ch4_main");
                p.Add("ch" + ch + "_a"); p.Add("EVENT"); p.Add("ch" + ch + "_b"); p.Add("ch" + ch + "_c"); p.Add("REPOS"); p.Add("ch" + ch + "_elite"); p.Add("EVENT"); p.Add("HOTEL");
                p.Add(ch == 6 ? "diable" : "ch" + ch + "_boss");
            }
            return p.ToArray();
        }
        private static readonly string[] Party = { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent };

        private sealed class Stat
        {
            public int Fights, Wins, Rounds, Arcanes, HpPct, Cards, HeroTurns, Damage;
            /// La Main de Dieu : héros enfermés, libérés par la table, relâchés au bout du délai, coups annulés par un doigt replié.
            public int Jails, Freed, Dropped, Cancels;
        }

        public static void Go(string[] args)
        {
            string mode = args.Length > 0 ? args[0] : "tout";
            int n = args.Length > 1 ? int.Parse(args[1]) : 500;
            ArcanaCatalog cat = ArcanaContent.Build();
            Env(cat);
            if (mode == "json") { Console.WriteLine(Json(cat)); return; }
            if (mode == "exemple") { Example(cat, args.Length > 1 ? ulong.Parse(args[1]) : 7UL); return; }
            if (mode == "cartes") { Cards(cat); return; }
            if (mode == "reliques") { Relics(cat); return; }
            if (mode == "fioles") { Fioles(cat); return; }

            // « vite » : seulement les deux parties avec possédé (courte, puis six chapitres), une ligne chacune. Pour régler.
            if (mode == "vite")
            {
                Console.Write("courte "); Campaigns(cat, n, 4, -1, true, true, true);
                Path = ChapterPath();
                Console.Write("longue "); Campaigns(cat, Math.Max(40, n / 3), 4, -1, true, true, true);
                return;
            }
            // « carte » : la grande carte ouverte. Une marche de PAS cases (8 à 14 au hasard sans PAS), tirées dans les proportions de la carte 9x9,
            // puis la Porte. La force des anges suit le nombre de pas (run.Steps). Une ligne par longueur avec « carte pas N ».
            if (mode == "carte")
            {
                AppDomain.CurrentDomain.ProcessExit += (o, e2) => Probe.Dump(cat);
                MapMode = true;
                if (args.Length > 2 && args[2] == "pas")
                    foreach (int len in new[] { 7, 9, 11, 13, 16 }) { MapLength = len; Console.Write(len + " pas : "); Campaigns(cat, n, 4, -1, true, true, true); }
                else { Console.Write("carte "); Campaigns(cat, n, 4, -1, true, true, true); }
                return;
            }
            if (mode == "chapitres")
            {
                Path = ChapterPath();
                Console.WriteLine("== Six chapitres à 4, sans possédé ==");
                Campaigns(cat, n, 4, -2, false);
                Console.WriteLine("== Six chapitres à 4, avec possédé, tribunal à chaque hôtel ==");
                Campaigns(cat, n, 4, -1, true);
                return;
            }
            Console.WriteLine("== Campagne à 4, sans possédé ==");
            Campaigns(cat, n, 4, -2, false);
            Console.WriteLine("== Campagne à 4, avec possédé (tiré au hasard), tribunal à l'hôtel ==");
            Campaigns(cat, n, 4, -1, true);
            for (int p = 0; p < 4; p++)
            {
                Console.WriteLine("== Possédé : " + Party[p] + " ==");
                Campaigns(cat, n / 2, 4, p, false, true);
            }
            for (int players = 3; players >= 2; players--)
            {
                Console.WriteLine("== Campagne à " + players + ", sans possédé ==");
                Campaigns(cat, n / 2, players, -2, false, true);
            }
        }

        private static string Tags(ArcanaCard d, bool gives)
        {
            var g = new HashSet<string>(); var w = new HashSet<string>();
            ArcanaLinks.Tags(d, g, w);
            return "[" + string.Join(",", (gives ? g : w).OrderBy(x => x).Select(x => "\"" + x + "\"")) + "]";
        }

        internal static void Env(ArcanaCatalog cat)
        {
            string v;
            // PACKSET=style=carte,carte,carte;style=... : essayer d'autres cartes dans un paquet de style (sonde du fil de recherche).
            if ((v = Environment.GetEnvironmentVariable("PACKSET")) != null)
                foreach (string part in v.Split(';')) { string[] kv = part.Split('='); var st = cat.Styles[kv[0]]; st.Pack.Clear(); st.Pack.AddRange(kv[1].Split(',')); }
            // TWEAK=id.cost=1;id.pv=4;id.0.n=8;id.1.per=3 : retoucher des cartes pour un essai (coût, valeur de pouvoir, montant ou pas d'un effet).
            // B=EyesFinalHp=800;WakePercent=40 : changer des réglages de Balance pour un essai (les champs entiers, par leur nom).
            if ((v = Environment.GetEnvironmentVariable("B")) != null)
                foreach (string part in v.Split(';').Where(p => p.Contains('=')))
                {
                    string[] kv = part.Split('='); var fi = typeof(Balance).GetField(kv[0]);
                    if (fi == null || fi.FieldType != typeof(int)) throw new ArgumentException("B : pas de réglage entier " + kv[0]);
                    fi.SetValue(cat.Balance, int.Parse(kv[1]));
                }
            if ((v = Environment.GetEnvironmentVariable("SAISIE")) != null) cat.Balance.SeizeNow = v != "0";
            if ((v = Environment.GetEnvironmentVariable("SKIN")) != null) cat.Balance.SkinRegrows = v != "0";
            if ((v = Environment.GetEnvironmentVariable("RODAGE")) != null) foreach (var cd in cat.Cards.Values) if (cd.BreakIn > 0) cd.BreakIn = int.Parse(v);
            if ((v = Environment.GetEnvironmentVariable("TWEAK")) != null)
                foreach (string part in v.Split(';'))
                {
                    string[] kv = part.Split('='); string[] k = kv[0].Split('.'); int val = int.Parse(kv[1]); var cd = cat.Cards[k[0]];
                    if (k[1] == "cost") cd.Cost = val; else if (k[1] == "pv") cd.PassiveValue = val; else if (k[1] == "thorns") cd.HandThorns = val;
                    else { var fx = cd.Effects[int.Parse(k[1])]; if (k[2] == "n") fx.Amount = val; else if (k[2] == "per") fx.Per = val; else if (k[2] == "hits") fx.Hits = val; }
                }
            // SWING=p : rythme des anges. Dans chaque suite de coups, la plus grosse attaque monte de p %, la plus petite baisse de p %.
            if ((v = Environment.GetEnvironmentVariable("SWING")) != null)
            {
                int p = int.Parse(v);
                bool all = Environment.GetEnvironmentVariable("SWINGALL") == "1";
                foreach (Foe f in cat.Foes.Values.Where(f => all || !f.Unstoppable))
                    foreach (List<Move> pat in new[] { f.Pattern, f.EnragePattern })
                    {
                        List<Move> atk = pat.Where(m => m.IsAttack && m.Amount > 0).ToList();
                        if (atk.Count < 2) continue;
                        Move big = atk.OrderByDescending(m => m.Amount * m.Hits).First(), small = atk.OrderBy(m => m.Amount * m.Hits).First();
                        if (big.Amount * big.Hits == small.Amount * small.Hits) continue;
                        big.Amount = (big.Amount * (100 + p) + 50) / 100;
                        small.Amount = Math.Max(1, (small.Amount * (100 - p) + 50) / 100);
                    }
            }
            if ((v = Environment.GetEnvironmentVariable("HP")) != null) cat.Balance.FoeHpPercent = int.Parse(v);
            if ((v = Environment.GetEnvironmentVariable("DMG")) != null) cat.Balance.FoeDamagePercent = int.Parse(v);
            if ((v = Environment.GetEnvironmentVariable("GA")) != null) cat.Balance.ArcaneDamagePerMark = int.Parse(v);
            if ((v = Environment.GetEnvironmentVariable("FINHP")) != null) cat.Balance.FinalHp = int.Parse(v);
            if ((v = Environment.GetEnvironmentVariable("FIOLES")) != null) cat.Balance.FioleSlots = int.Parse(v);
            if ((v = Environment.GetEnvironmentVariable("FIOLEP")) != null) cat.Balance.FioleDropPercent = int.Parse(v);
            if ((v = Environment.GetEnvironmentVariable("FHP")) != null) cat.Balance.FinalLongHpPercent = int.Parse(v);
            // L'Éveil (grande carte) : AWAKE=pv,pvParPas,dégâts,dégâtsParPas et AFINAL=pv,pvParPas,dégâts,dégâtsParPas.
            if ((v = Environment.GetEnvironmentVariable("AWAKE")) != null) { int[] t = v.Split(',').Select(int.Parse).ToArray(); cat.Balance.AwakeHp = t[0]; cat.Balance.AwakeHpStep = t[1]; cat.Balance.AwakeDamage = t[2]; cat.Balance.AwakeDamageStep = t[3]; }
            if ((v = Environment.GetEnvironmentVariable("AFINAL")) != null) { int[] t = v.Split(',').Select(int.Parse).ToArray(); cat.Balance.AwakeFinalHp = t[0]; cat.Balance.AwakeFinalHpStep = t[1]; cat.Balance.AwakeFinalDamage = t[2]; cat.Balance.AwakeFinalDamageStep = t[3]; }
            if ((v = Environment.GetEnvironmentVariable("PSIZE")) != null) cat.Balance.PackSize = int.Parse(v);
            if ((v = Environment.GetEnvironmentVariable("PLONG")) != null) cat.Balance.PackSizeLong = v.Split(',').Select(int.Parse).ToArray();
            if ((v = Environment.GetEnvironmentVariable("PREM")) != null) cat.Balance.PackRemove = int.Parse(v);
            // PAQUETS_DEBUT=k : les k premières récompenses de combat sont des paquets, ensuite une carte (-1 : des paquets toute la partie)
            if ((v = Environment.GetEnvironmentVariable("PAQUETS_DEBUT")) != null) cat.Balance.PackEarly = int.Parse(v);
            // CUIRASSE=n : la Forge qui fait arriver « La Cuirasse » dans la main du Crapaud (0 : jamais)
            if ((v = Environment.GetEnvironmentVariable("CUIRASSE")) != null) cat.Balance.CuirasseForge = int.Parse(v);
            // CUIRASSE_PCT=p : « La Cuirasse » donne p % de la Forge en Armure à chaque fin de tour (100 par défaut)
            if ((v = Environment.GetEnvironmentVariable("CUIRASSE_PCT")) != null) cat.Balance.CuirassePercent = int.Parse(v);
            if ((v = Environment.GetEnvironmentVariable("FIRST")) != null) { int[] a = v.Split(',').Select(int.Parse).ToArray(); cat.Balance.FirstFightHp = a[0]; cat.Balance.FirstFightDamage = a[1]; }
            // La vie rare : SOIN=apres,hotel,plafond (par défaut 0,30,1). SOIN=15,30,0 = l'ancien réglage.
            if ((v = Environment.GetEnvironmentVariable("SOIN")) != null) { int[] a = v.Split(',').Select(int.Parse).ToArray(); cat.Balance.HealAfterFightPercent = a[0]; cat.Balance.HotelHealPercent = a[1]; cat.Balance.HealOnlyFightWounds = a[2] != 0; }
            if ((v = Environment.GetEnvironmentVariable("GOBE")) != null) { var gp = v.Split(','); cat.Balance.GobblePercent = int.Parse(gp[0]); if (gp.Length > 1) cat.Balance.GobbleBellyPer = int.Parse(gp[1]); if (gp.Length > 2) cat.Balance.BellyMax = int.Parse(gp[2]); if (gp.Length > 3) cat.Balance.GobbleBite = gp[3] != "0"; }
            if ((v = Environment.GetEnvironmentVariable("SANSCARTE")) != null) foreach (string id in v.Split(',')) foreach (HeroClass hc in cat.Classes.Values) hc.Loot.Remove(id);
            if ((v = Environment.GetEnvironmentVariable("AVEU")) != null) cat.Balance.AveuDecay = int.Parse(v);
            if ((v = Environment.GetEnvironmentVariable("SANGRETOUR")) != null) cat.Balance.SelfBleedReturnPercent = int.Parse(v);
            if ((v = Environment.GetEnvironmentVariable("SANGVITE")) != null) cat.Balance.SelfBleedFastRounds = int.Parse(v);
            if ((v = Environment.GetEnvironmentVariable("PONTSANS")) != null) foreach (string id in v.Split(',')) cat.Cards[id].Archetype2 = null;
            if ((v = Environment.GetEnvironmentVariable("PREMMAP")) != null) cat.Balance.PackRemoveMap = int.Parse(v);
            // PASSE=0 : les robots prennent toujours un paquet ; PASSEDES=n : ils passent les paquets faibles dès n cartes ; OUBLI=0 : jamais « Oublier une carte » à l'hôtel
            if ((v = Environment.GetEnvironmentVariable("PASSE")) != null) ArcanaBot.SkipPacks = v != "0";
            if ((v = Environment.GetEnvironmentVariable("PASSEDES")) != null) ArcanaBot.SkipFrom = int.Parse(v);
            if ((v = Environment.GetEnvironmentVariable("PASSEMAX")) != null) ArcanaBot.SkipAbove = int.Parse(v);
            if ((v = Environment.GetEnvironmentVariable("OUBLI")) != null) Deck.Rules.Flow.FlowBot.ForgetCards = v != "0";
            // GRAND_OUBLI=prix,gardées : le Grand Oubli du bazar (0,0 : retiré) ; GRAND_OUBLI_DES=n : les robots l'achètent dès n cartes (0 : jamais)
            if ((v = Environment.GetEnvironmentVariable("GRAND_OUBLI")) != null) { int[] t = v.Split(',').Select(int.Parse).ToArray(); cat.Balance.TrimPrice = t[0]; if (t.Length > 1) cat.Balance.TrimKeep = t[1]; }
            if ((v = Environment.GetEnvironmentVariable("GRAND_OUBLI_DES")) != null) Deck.Rules.Flow.FlowBot.TrimAt = int.Parse(v);
            if ((v = Environment.GetEnvironmentVariable("FSHP")) != null) cat.Balance.FinalShortHpPercent = int.Parse(v);
            if ((v = Environment.GetEnvironmentVariable("FSDMG")) != null) cat.Balance.FinalShortDamagePercent = int.Parse(v);
            if ((v = Environment.GetEnvironmentVariable("FDMG")) != null) cat.Balance.FinalLongDamagePercent = int.Parse(v);
            // La Révélation en duel : DUEL=coups,armure,crainte (en % de ce qui est écrit sur les cartes du révélé ; ce qu'un robot craint de lui au premier tour)
            if ((v = Environment.GetEnvironmentVariable("DUEL")) != null) { int[] t = v.Split(',').Select(int.Parse).ToArray(); cat.Balance.DuelDamagePercent = t[0]; if (t.Length > 1) cat.Balance.DuelArmorPercent = t[1]; if (t.Length > 2) cat.Balance.DuelGuess = t[2]; }
            if ((v = Environment.GetEnvironmentVariable("HOST")) != null)
            {
                // HOST=100,74,100,105 (crapaud, rat, hibou, serpent) ou HOST=rat:85,poisson:108 : PV de Melchisédech selon son hôte, en %
                string[] hv = v.Split(','); string[] hk = { "crapaud", "rat", "hibou", "serpent" };
                for (int i = 0; i < hv.Length; i++) { if (hv[i].Contains(':')) cat.Balance.FinalHostHpPercent[hv[i].Split(':')[0]] = int.Parse(hv[i].Split(':')[1]); else if (i < hk.Length) cat.Balance.FinalHostHpPercent[hk[i]] = int.Parse(hv[i]); }
            }
            if ((v = Environment.GetEnvironmentVariable("SHP")) != null) foreach (Encounter e in cat.Encounters.Values.Where(e => e.Chapter == 0)) e.HpPercent = int.Parse(v);
            if ((v = Environment.GetEnvironmentVariable("SDMG")) != null) foreach (Encounter e in cat.Encounters.Values.Where(e => e.Chapter == 0)) e.DamagePercent = int.Parse(v);
            if ((v = Environment.GetEnvironmentVariable("CHHP")) != null) { int[] t = v.Split(',').Select(int.Parse).ToArray(); foreach (Encounter e in cat.Encounters.Values.Where(e => e.Chapter > 0)) e.HpPercent = t[e.Chapter - 1]; }
            if ((v = Environment.GetEnvironmentVariable("CHDMG")) != null) { int[] t = v.Split(',').Select(int.Parse).ToArray(); foreach (Encounter e in cat.Encounters.Values.Where(e => e.Chapter > 0)) e.DamagePercent = t[e.Chapter - 1]; }
        }

        /// Le Bagage : chaque joueur prend un bonus de départ. BAG=0 pour s'en passer, BAG=style / rare / leger / relique / rode pour forcer un genre.
        private static void Bags(ArcanaRun run, Rng rng)
        {
            string mode = Environment.GetEnvironmentVariable("BAG") ?? "";
            if (mode == "0") return;
            for (int i = 0; i < run.Party.Count; i++)
            {
                List<StartBonus> offers = run.BagOffers(i);
                StartBonus pick = mode == "" ? ArcanaBot.PickBag(offers, i == run.Possessed ? BotStyle.Traitre : BotStyle.Coordonne, rng)
                    : offers.FirstOrDefault(o => o.Kind.ToString().ToLowerInvariant() == mode) ?? offers[0];
                if (pick != null) run.TakeBag(i, pick.Id);
            }
        }

        /// Le Troc : un robot échange le souvenir contre une carte de base tant qu'il en a en double. TROC=0 pour s'en passer.
        private static void TakeCard(ArcanaRun run, int player, ArcanaCard pick)
        {
            int at = Environment.GetEnvironmentVariable("TROC") == "0" ? -1 : run.BasicIndex(player);
            if (at < 0 || !run.Swap(player, pick, at)) run.Take(player, pick);
        }

        /// possessed : -2 aucun, -1 au hasard, sinon l'index du joueur.
        private static void Campaigns(ArcanaCatalog cat, int n, int players, int possessed, bool tribunal, bool brief = false, bool oneLine = false)
        {
            var stats = new Dictionary<string, Stat>();
            string buyMode = Environment.GetEnvironmentVariable("BUY") ?? "mix";
            int finals = 0, finalsWon = 0, finalRounds = 0, objTried = 0, objDone = 0, dimeTotal = 0, sealsTotal = 0, covenant = 0, covenantWon = 0;
            var byReign = new SortedDictionary<int, int[]>();
            int abductions = 0; int campaignsWon = 0, exorcisms = 0, wrong = 0, tribunals = 0, deckSize = 0, events = 0, eventsSpoiled = 0, relics = 0, deckAll = 0, basicAll = 0, styleAll = 0;
            for (int g = 0; g < n; g++)
            {
                int gs = g + int.Parse(Environment.GetEnvironmentVariable("SEEDOFF") ?? "0");
                var rng = new Rng((ulong)(gs * 7919 + 13));
                var run = new ArcanaRun(cat, rng);
                int mapSteps = 0;
                if (MapMode) { Path = MapPath(cat, new Rng((ulong)(gs * 31 + 7))); run.Steps = 0; }
                for (int i = 0; i < players; i++) run.AddPlayer(Party[i]);
                if (possessed == -1) run.PickPossessed();
                else if (possessed >= 0) run.SetPossessed(possessed);
                Bags(run, rng);
                var suspicion = new int[players];
                // « L'Enlèvement » : à peu près une partie sur cinq, à la place d'un événement du chemin.
                int abductAt = -1;
                if (Environment.GetEnvironmentVariable("EVENTS") != "0" && Environment.GetEnvironmentVariable("OVNI") != "0"
                    && (run.AbductionDue || Environment.GetEnvironmentVariable("OVNI") == "1"))
                {
                    List<int> slots = Enumerable.Range(0, Path.Length).Where(q => Path[q] == "EVENT").ToList();
                    if (slots.Count > 0) { abductAt = slots[rng.Next(slots.Count)]; abductions++; }
                }
                bool alive = true;
                List<int> hotels = Enumerable.Range(0, Path.Length).Where(q => Path[q] == "HOTEL").ToList();
                int court = hotels.Count > 0 ? hotels[(hotels.Count - 1) / 2] : -1;
                for (int stepIndex = 0; stepIndex < Path.Length; stepIndex++)
                {
                    string step = Path[stepIndex];
                    if (!alive) break;
                    if (MapMode && step != "TRIBUNAL") run.Steps = ++mapSteps;
                    if (step == "VIDE") continue;
                    if (step == "NUEE")
                    {
                        // La Nuée : chacun améliore une carte gagnée, sinon retire une carte de base.
                        for (int i = 0; i < players; i++)
                        {
                            int up = run.Party[i].Deck.FindIndex(c => !c.Up && c.Def.Rarity != Rarity.Depart && c.Def.Kind != CardKind.Malediction);
                            if (up >= 0) run.Upgrade(i, up);
                            else { int at = run.BasicIndex(i); if (at >= 0) run.Party[i].Deck.RemoveAt(at); }
                        }
                        continue;
                    }
                    if (step == "SACRE")
                    {
                        // Le Sacre : un seul héros couronné : +12 PV max, soin complet, 2 cartes améliorées.
                        int who = rng.Next(players);
                        run.Party[who].MaxHp = run.MaxHpOf(who) + 12; run.Party[who].Hp = run.Party[who].MaxHp;
                        for (int q = 0; q < 2; q++) { int up = run.Party[who].Deck.FindIndex(c => !c.Up && c.Def.Rarity != Rarity.Depart && c.Def.Kind != CardKind.Malediction); if (up >= 0) run.Upgrade(who, up); }
                        continue;
                    }
                    if (step == "CHEST")
                    {
                        List<Relic> chest = run.OpenChest();
                        var wishes = new Dictionary<int, string>();
                        for (int i = 0; i < players; i++) wishes[i] = ArcanaBot.PickRelic(run, i, chest, i == run.Possessed ? BotStyle.Traitre : BotStyle.Coordonne, rng);
                        run.ResolveChest(wishes);
                        // Essai : COFFREPAQUET=1, le coffre contient aussi un paquet pour chacun (cartes un niveau plus rares).
                        if (Environment.GetEnvironmentVariable("COFFREPAQUET") == "1")
                            for (int i = 0; i < players; i++)
                            {
                                CardPack pack = ArcanaBot.PickPack(run.PackOffers(i, 1), run.Party[i], i == run.Possessed ? BotStyle.Traitre : BotStyle.Coordonne, rng);
                                if (pack != null) run.TakePack(i, pack);
                            }
                        continue;
                    }
                    if (step == "EVENT")
                    {
                        if (Environment.GetEnvironmentVariable("EVENTS") != "0") { events++; if (PlayEvent(cat, run, rng, suspicion, stepIndex == abductAt ? "enlevement" : null, tribunal && stepIndex < court)) eventsSpoiled++; }
                        continue;
                    }
                    if (step == "HOTEL" || step == "REPOS" || step == "TRIBUNAL")
                    {
                        for (int i = 0; i < players && step != "TRIBUNAL"; i++)
                        {
                            run.Rest(i);
                            int idx = run.Party[i].Deck.FindIndex(c => !c.Up && c.Def.Rarity != Rarity.Depart && c.Def.Kind != CardKind.Malediction);
                            if (idx < 0) idx = run.Party[i].Deck.FindIndex(c => !c.Up && c.Def.Kind != CardKind.Malediction);
                            if (idx >= 0) run.Upgrade(i, idx);
                        }
                        if (tribunal && run.Possessed >= 0 && (step == "TRIBUNAL" || (step == "HOTEL" && !MapMode && (stepIndex == court || Environment.GetEnvironmentVariable("TRIBUNAUX") == "tous"))))
                        {
                            tribunals++;
                            var t = new Tribunal(Enumerable.Range(0, players));
                            for (int i = 0; i < players; i++)
                            {
                                int bestP = -1, bestS = Path.Length > 12 ? 3 : 2;
                                for (int j = 0; j < players; j++)
                                {
                                    if (j == i) continue;
                                    int s = suspicion[j] + rng.Next(3);
                                    if (s > bestS) { bestS = s; bestP = j; }
                                }
                                t.Vote(i, bestP);
                            }
                            TribunalResult r = t.Resolve(rng, run.Possessed);
                            if (r.Convicted) { if (r.WasPossessed) exorcisms++; else wrong++; Array.Clear(suspicion, 0, players); }
                            run.ApplyVerdict(r);
                        }
                        continue;
                    }
                    if (step.Length > 3 && step.StartsWith("ch") && char.IsDigit(step[2])) run.Chapter = step[2] - '0';
                    else if (step == "diable" && run.Chapter > 0) run.Chapter = 6;
                    bool final = step == "diable" && run.Possessed >= 0;
                    if (final && Environment.GetEnvironmentVariable("FEZ") == "boss") run.Fez = run.Possessed;
                    if (final && Environment.GetEnvironmentVariable("FEZ") == "table") run.Fez = (run.Possessed + 1) % players;
                    ArcanaCombat k = final ? run.StartFinal() : run.StartCombat(step);
                    var seen = new List<int>();
                    int guard = 0;
                    int poss = final ? -1 : run.Possessed;
                    while (!k.Over && guard++ < 60)
                        ArcanaBot.PlayRound(k, id => id == poss ? BotStyle.Traitre : BotStyle.Coordonne, rng, seen);
                    if (!final) foreach (int s in seen) suspicion[s] += 2;
                    if (final)
                    {
                        finals++; finalRounds += k.Round; if (k.Won) finalsWon++;
                        dimeTotal += run.DimeGauge; sealsTotal += run.Seals.Count;
                        if (run.Covenant) { covenant++; if (k.Won) covenantWon++; }
                        int key = Math.Min(run.Reign, 6) * 10 + Math.Min(run.Seals.Count, 5);
                        if (!byReign.TryGetValue(key, out int[] br)) byReign[key] = br = new int[2];
                        br[0]++; if (k.Won) br[1]++;
                    }
                    else if (run.Possessed >= 0 && k.Won) { objTried++; if (run.ObjectiveMet(k)) objDone++; }
                    if (!stats.TryGetValue(step, out Stat st)) stats[step] = st = new Stat();
                    st.Fights++; st.Rounds += k.Round; st.Arcanes += k.GrandArcanes;
                    Probe.OnCombat(k); st.Cards += k.Log.Count(e => e.Kind == AEvent.CardPlayed); st.HeroTurns += k.Log.Count(e => e.Kind == AEvent.TurnEnded);
                    st.Damage += k.Log.Where(e => e.Kind == AEvent.Damaged && k.Foes.Any(f => f.Id == e.Target)).Sum(e => e.Amount);
                    st.Jails += k.Log.Count(e => e.Vfx == "enferme"); st.Freed += k.Log.Count(e => e.Vfx == "libere"); st.Dropped += k.Log.Count(e => e.Vfx == "relache"); st.Cancels += k.Log.Count(e => e.Vfx == "doigt_secoue");
                    if (k.Won)
                    {
                        st.Wins++;
                        st.HpPct += k.Heroes.Sum(h => h.Hp * 100 / h.MaxHp) / players;
                        run.AfterCombat(k);
                        if (final) continue;
                        if (run.Possessed >= 0 && buyMode != "rien")
                        {
                            string[] seals = { "sceau_chair", "sceau_colere", "sceau_hate", "sceau_silence", "sceau_trone" };
                            string[] now = { "benir", "aiguiser", "voix", "renfort", "sacre" };
                            int g2 = 0;
                            while (run.Dime > 0 && g2++ < 10)
                            {
                                string pick = null;
                                if (buyMode != "anges") pick = seals.FirstOrDefault(s => !run.Seals.Contains(s) && cat.Buys[s].Cost <= run.Dime);
                                if (pick == null && buyMode != "sceaux") { string c2 = now[rng.Next(now.Length)]; if (cat.Buys[c2].Cost <= run.Dime) pick = c2; }
                                if (pick == null || !run.Buy(run.Possessed, pick)) break;
                            }
                        }
                        for (int i = 0; i < players; i++)
                        {
                            BotStyle bst = i == run.Possessed ? BotStyle.Traitre : BotStyle.Coordonne;
                            if (Environment.GetEnvironmentVariable("PACK") == "0")
                            {
                                ArcanaCard pick = ArcanaBot.PickReward(run.Offers(i), run.Party[i], bst, rng);
                                if (pick != null) TakeCard(run, i, pick);
                            }
                            else
                            {
                                // Les paquets : le robot en prend un entier (une carte de base sort du deck).
                                CardPack pack = ArcanaBot.PickPack(run.PackOffers(i), run.Party[i], bst, rng);
                                if (ArcanaBot.SkipPacks && ArcanaBot.BetterSkipped(cat, pack, run.Party[i], bst)) pack = null;
                                if (pack != null && pack.Cards.Count == 1) TakeCard(run, i, pack.Cards[0]);
                                else run.TakePack(i, pack);
                            }
                        }
                        // Reliques : les combats n'en donnent pas, elles viennent des événements votés (coffres, couronnement).
                        // Pour essayer autre chose : RELIQUES=elite (coffre après chaque élite), RELIQUES=boss (insigne après chaque boss), RELIQUES=tout.
                        string relMode = Environment.GetEnvironmentVariable("RELIQUES") ?? "";
                        if (k.Encounter.Chest || (k.Encounter.Elite && (relMode == "elite" || relMode == "tout")))
                        {
                            List<Relic> chest = run.OpenChest();
                            var wishes = new Dictionary<int, string>();
                            for (int i = 0; i < players; i++) wishes[i] = ArcanaBot.PickRelic(run, i, chest, i == run.Possessed ? BotStyle.Traitre : BotStyle.Coordonne, rng);
                            run.ResolveChest(wishes);
                        }
                        if (k.Encounter.Insigne || (k.Encounter.Boss && (relMode == "boss" || relMode == "tout")))
                            for (int i = 0; i < players; i++)
                            {
                                string id = ArcanaBot.PickRelic(run, i, run.InsigneOffers(i), i == run.Possessed ? BotStyle.Traitre : BotStyle.Coordonne, rng);
                                if (id != null) run.GiveRelic(i, id);
                            }
                        // Le Fez : une fois par partie, après le deuxième combat. Les robots coiffent le possédé une fois sur deux (il plaide pour lui, la table n'en sait rien).
                        // FEZ=table|boss force le camp du porteur au combat final, FEZ=0 retire l'événement, FEZ=hasard coiffe n'importe qui.
                        string fezMode = Environment.GetEnvironmentVariable("FEZ");
                        if (run.Fez < 0 && run.Possessed >= 0 && fezMode != "0" && (step == "choeur" || step == "ch1_b"))
                        {
                            int[] loyal = Enumerable.Range(0, players).Where(i => i != run.Possessed).ToArray();
                            run.Fez = fezMode == "boss" ? run.Possessed : fezMode == "table" ? loyal[rng.Next(loyal.Length)] : fezMode == "hasard" ? rng.Next(players) : rng.Next(100) < 50 ? run.Possessed : loyal[rng.Next(loyal.Length)];
                        }
                        // Les souvenirs interdits tombent tard : après Gabriel (partie courte) ou le boss du chapitre IV.
                        if ((step == "lune" || step == "ch4_boss") && Environment.GetEnvironmentVariable("INTERDITS") != "0")
                            for (int i = 0; i < players; i++) run.GiveForbidden(i);
                    }
                    else alive = false;
                }
                Probe.OnRun(run, alive, run.Possessed); if (alive) { campaignsWon++; deckSize += run.Party.Sum(p => p.Deck.Count) / players; }
                deckAll += run.Party.Sum(p => p.Deck.Count); basicAll += run.Party.Sum(p => p.Deck.Count(c => c.Def.Rarity == Rarity.Depart));
                for (int i = 0; i < players; i++) { string st = run.StyleOf(i); if (st != null) styleAll += run.Party[i].Deck.Count(c => c.Def.InStyle(st)); }
                relics += run.Party.Sum(p => p.Relics.Count);
            }
            if (oneLine)
            {
                Console.WriteLine("table " + Pct(campaignsWon, n) + " | finale atteinte " + Pct(finals, n) + ", gagnée " + Pct(finalsWon, finals) + " | événements gâchés " + Pct(eventsSpoiled, events)
                    + " | reliques/joueur " + (relics / (double)(n * players)).ToString("0.0") + " | démasqué " + exorcisms + "/" + tribunals
                    + " | deck " + (deckAll / (double)(n * players)).ToString("0.0") + " cartes, dont " + (basicAll / (double)(n * players)).ToString("0.0") + " de départ et " + (styleAll / (double)(n * players)).ToString("0.0") + " de son style | enlèvements " + Pct(abductions, n));
                return;
            }
            Console.WriteLine("  campagnes gagnées : " + Pct(campaignsWon, n) + (campaignsWon > 0 ? "   deck final moyen : " + deckSize / campaignsWon + " cartes" : ""));
            if (events > 0) Console.WriteLine("  événements votés : " + events + "   récompense gâchée ou réduite : " + Pct(eventsSpoiled, events) + "   reliques par joueur en fin de partie : " + (relics / (double)(n * players)).ToString("0.0"));
            if (tribunals > 0) Console.WriteLine("  tribunaux : " + tribunals + "   possédé démasqué : " + exorcisms + "   innocent condamné : " + wrong);
            if (finals > 0)
            {
                Console.WriteLine("  combat final (Melchisédech tenu par le possédé) : joué " + finals + "   gagné par la table " + Pct(finalsWon, finals) + "   tours " + (finalRounds / (double)finals).ToString("0.0")
                    + "   Dîme moyenne " + (dimeTotal / (double)finals).ToString("0.0") + "   Sceaux " + (sealsTotal / (double)finals).ToString("0.0"));
                Console.WriteLine("  objectifs secrets réussis : " + Pct(objDone, objTried) + "   « Pour toujours » : " + covenant + " finales, gagnées par la table " + Pct(covenantWon, covenant));
                if (!brief) foreach (KeyValuePair<int, int[]> kv in byReign) Console.WriteLine("    règne " + kv.Key / 10 + ", sceaux " + kv.Key % 10 + " : " + kv.Value[0].ToString().PadLeft(4) + " finales, table " + Pct(kv.Value[1], kv.Value[0]));
            }
            if (brief) return;
            foreach (string step in Path.Where(s => s != "HOTEL" && s != "REPOS"))
            {
                if (!stats.TryGetValue(step, out Stat st)) continue;
                Console.WriteLine("  " + step.PadRight(8) + " joué " + st.Fights.ToString().PadLeft(5) + "   gagné " + Pct(st.Wins, st.Fights).PadLeft(5)
                    + "   tours " + (st.Rounds / (double)st.Fights).ToString("0.0") + "   assauts " + (st.Arcanes / (double)st.Fights).ToString("0.00") + "   cartes/tour " + (st.Cards / (double)Math.Max(1, st.HeroTurns)).ToString("0.0") + "   dégâts/tour/héros " + (st.Damage / (double)Math.Max(1, st.HeroTurns)).ToString("0")
                    + "   PV restants " + (st.Wins > 0 ? st.HpPct / st.Wins : 0) + " %"
                    + (st.Jails > 0 ? "\n           la Main : enfermés " + (st.Jails / (double)st.Fights).ToString("0.0") + " par combat, libérés par la table " + Pct(st.Freed, st.Jails) + ", relâchés au délai " + Pct(st.Dropped, st.Jails) + ", coups annulés " + (st.Cancels / (double)st.Fights).ToString("0.0") + " par combat" : ""));
            }
        }

        /// Un événement voté joué par les robots. Les loyaux votent « bien » avec la chance SKILL (65 par défaut) ;
        /// le possédé gâche quand il le peut avec la chance SABOT (60 par défaut). Renvoie vrai si la récompense a été gâchée ou réduite.
        private static readonly string[] EventPool = { "reliquaire", "reliquaire", "arc", "arc", "offrande", "offrande", "couronnement", "garde", "onction", "balance", "champ", "trou", "gamelle",
            "archives", "archives", "casiers", "casiers", "serrure" };

        private static int EnvInt(string name, int def) => int.TryParse(Environment.GetEnvironmentVariable(name), out int v) ? v : def;

        private static bool PlayEvent(ArcanaCatalog cat, ArcanaRun run, Rng rng, int[] suspicion, string forced = null, bool courtAhead = false)
        {
            int players = run.Party.Count, poss = run.Possessed;
            int skill = EnvInt("SKILL", 65), sabot = EnvInt("SABOT", 60);
            VoteEvent ev = cat.Events[forced ?? EventPool[rng.Next(EventPool.Length)]];
            // L'enquête ou la puissance : un loyal ne prend la piste que si le tribunal est encore devant lui (CLUE = chance en %, 50 par défaut).
            int clue = EnvInt("CLUE", 50);
            VoteSession v = run.OpenVote(ev);
            List<int> loyal = Enumerable.Range(0, players).Where(i => i != poss).ToList();
            double hpPct = run.Party.Average(p => (p.Hp < 0 ? 100.0 : p.Hp * 100.0 / Math.Max(1, run.MaxHpOf(run.Party.IndexOf(p)))));
            bool sabotage = poss >= 0 && rng.Next(100) < sabot;
            if (ev.Mode == VoteMode.Designate)
            {
                bool harm = ev.Id == "trou";
                for (int i = 0; i < players; i++)
                {
                    int pick;
                    if (i == poss) pick = harm ? loyal.OrderBy(j => run.Party[j].Hp).First() : poss;
                    // une ordalie : on envoie celui qu'on soupçonne, ou à défaut le plus solide
                    else if (harm) pick = Enumerable.Range(0, players).Where(j => j != i).OrderByDescending(j => suspicion[j] * 10 + run.Party[j].Hp / 5 + rng.Next(6)).First();
                    else if (rng.Next(100) < skill) pick = ev.Id == "gamelle" ? loyal.OrderBy(j => run.Party[j].Hp).First() : loyal.OrderBy(j => suspicion[j] * 10 + rng.Next(10)).First();
                    else pick = rng.Next(players);
                    v.Cast(i, pick);
                }
                // Le Trou (ordalie) : le possédé désigné se laisse mordre une fois sur deux pour ne pas se trahir.
                if (poss >= 0) v.SetSpoil(poss, ev.Ordeal ? rng.Next(2) == 0 : sabotage);
            }
            else
            {
                for (int i = 0; i < players; i++)
                {
                    int pick;
                    if (ev.Id == "archives" || ev.Id == "casiers") pick = i != poss && courtAhead && rng.Next(100) < clue ? 0 : 1;
                    else if (ev.Id == "arc" || ev.Id == "offrande") pick = i == poss && sabotage ? 1 : 0;
                    // la Balance juste : la table s'entend (sièges pairs à gauche, impairs à droite) ; le possédé qui sabote pose de l'autre côté
                    else if (ev.Scales) pick = i == poss ? (sabotage ? 1 - i % 2 : i % 2) : (rng.Next(100) < skill ? i % 2 : rng.Next(2));
                    // la Gamelle : un loyal attend son tour (un gourmand sur huit se sert) ; le possédé se sert une fois sur deux quand il sabote
                    else if (ev.Chicken) pick = i == poss ? (sabotage && rng.Next(2) == 0 ? 1 : 0) : (rng.Next(100) < 12 ? 1 : 0);
                    // l'Onction : le possédé sait ; les loyaux devinent
                    else if (ev.Vials) pick = i == poss ? (sabotage ? 1 - run.VialGood : run.VialGood) : rng.Next(2);
                    else pick = (hpPct < 60) == (i != poss) ? 1 : 0;
                    v.Cast(i, pick);
                }
                if (ev.Extra != null && sabotage) v.CastExtra(poss, 0);
            }
            EventOutcome o = run.ResolveEvent(ev, v);
            if (o.Chest != null)
            {
                var wishes = new Dictionary<int, string>();
                List<Relic> chest = o.Chest.Select(id => cat.Relics[id]).ToList();
                for (int i = 0; i < players; i++) wishes[i] = ArcanaBot.PickRelic(run, i, chest, i == poss ? BotStyle.Traitre : BotStyle.Coordonne, rng);
                run.ResolveChest(wishes);
            }
            if (o.InsigneFor >= 0)
            {
                string id = ArcanaBot.PickRelic(run, o.InsigneFor, run.InsigneOffers(o.InsigneFor), BotStyle.Coordonne, rng);
                if (id != null) run.GiveRelic(o.InsigneFor, id);
            }
            // Les pistes : une piste lue par tous pèse lourd ; une piste confiée à un seul pèse moins, et le possédé qui la reçoit ment.
            if (poss >= 0)
            {
                suspicion[poss] += 2 * o.PublicClues;
                foreach (int i in o.ClueFor)
                {
                    if (i != poss) suspicion[poss] += 1;
                    else if (rng.Next(100) < 50) suspicion[loyal[rng.Next(loyal.Count)]] += 1;
                }
            }
            if (o.CardTier >= 0)
                for (int i = 0; i < players; i++)
                {
                    if (o.CardsFor.Count > 0 && !o.CardsFor.Contains(i)) continue;
                    ArcanaCard pick = ArcanaBot.PickReward(run.Offers(i, o.CardTier), run.Party[i], i == poss ? BotStyle.Traitre : BotStyle.Coordonne, rng);
                    if (pick != null) TakeCard(run, i, pick);
                }
            // Les robots se méfient de celui à qui on a fait confiance pour rien.
            if (o.Spoiled && o.Designated >= 0) suspicion[o.Designated] += 2;
            // la Gamelle renversée nomme ceux qui se sont servis ; l'Onction ratée montre qui a levé la patte pour la mauvaise fiole
            if (ev.Chicken && o.Named.Count > 1) foreach (int i in o.Named) suspicion[i] += 1;
            if (ev.Vials && o.Spoiled) for (int i = 0; i < players; i++) if (v.BallotOf(i) == o.Winner) suspicion[i] += 1;
            bool lost = o.Spoiled || (o.Designated >= 0 && o.Designated == poss && (ev.Id == "garde" || ev.Id == "couronnement" || ev.Id == "enlevement" || ev.Id == "serrure"));
            return lost;
        }

        private static string Pct(int a, int b) => b == 0 ? "-" : (a * 100 / b) + " %";

        private static void Example(ArcanaCatalog cat, ulong seed)
        {
            var rng = new Rng(seed);
            var run = new ArcanaRun(cat, rng);
            foreach (string c in Party) run.AddPlayer(c);
            run.PickPossessed();
            Console.WriteLine("(possédé : " + run.Party[run.Possessed].Name + ")");
            ArcanaCombat k = run.StartCombat("marge");
            int guard = 0;
            while (!k.Over && guard++ < 40)
            {
                ArcanaBot.PlayRound(k, id => id == run.Possessed ? BotStyle.Traitre : BotStyle.Coordonne, rng);
                foreach (ArcanaEvent e in k.Drain())
                    if (e.Text != null && e.Visibility == Visibility.Public) Console.WriteLine(e.Text);
            }
        }

        /// Tableau des reliques (Markdown), pour les documents et les autres fils.
        private static void Relics(ArcanaCatalog cat)
        {
            Console.WriteLine("| Identifiant | Nom | Pour qui | Genre | Effet | Dessin |");
            Console.WriteLine("|---|---|---|---|---|---|");
            foreach (Relic r in cat.Relics.Values.OrderBy(r => r.Trophy ? 3 : r.Louche ? 2 : r.ClassId == "" ? 0 : 1).ThenBy(r => r.ClassId).ThenBy(r => r.Insigne))
                Console.WriteLine("| " + r.Id + " | " + r.Name + " | " + (r.Trophy ? "chaque vainqueur du possédé révélé" : r.ClassId == "" ? "tous" : cat.Classes[r.ClassId].Name) + " | " + (r.Trophy ? "trophée" : r.Louche ? "louche 🕳" : r.Insigne ? "insigne" : "ordinaire") + " | " + r.Text + " | " + r.Scene + " |");
        }

        private static void Fioles(ArcanaCatalog cat)
        {
            Console.WriteLine("| Identifiant | Nom | Usage | Genre | Effet | Dessin |");
            Console.WriteLine("|---|---|---|---|---|---|");
            foreach (Fiole f in cat.Fioles.Values.OrderBy(f => f.Louche ? 2 : f.Rare ? 1 : 0))
                Console.WriteLine("| " + f.Id + " | " + f.Name + " | " + (f.Aim == Aim.Enemy ? "à lancer sur un ange" : f.Aim == Aim.Ally ? "à boire ou à tendre" : "à déboucher") + " | " + (f.Louche ? "louche 🕳" : f.Rare ? "rare" : "ordinaire") + " | " + f.Text + " | " + f.Scene + " |");
        }

        private static void Cards(ArcanaCatalog cat)
        {
            string R(Rarity r) => r == Rarity.Depart ? "Geste" : r == Rarity.Commune ? "Commune" : r == Rarity.PeuCommune ? "Peu commune" : r == Rarity.Rare ? "Rare" : r == Rarity.Legendaire ? "Légendaire" : r == Rarity.Mythique ? "Mythique" : r == Rarity.Interdit ? "Interdit" : r == Rarity.Atout ? "Atout" : "Jeton";
            var gainK = new ArcanaCombat(cat, new Rng(1));
            void Table(IEnumerable<ArcanaCard> cards)
            {
                Console.WriteLine("| Carte | Coût | Type | Rareté | Effet | Améliorée |");
                Console.WriteLine("|---|---|---|---|---|---|");
                foreach (ArcanaCard d in cards.OrderBy(d => d.Rarity == Rarity.Depart ? 0 : d.Rarity == Rarity.Jeton ? 7 : d.Rarity == Rarity.Interdit ? 6 : ArcanaCombat.RarityRank(d.Rarity)))
                {
                    // La carte améliorée : son nouveau texte s'il change, sinon ce qu'elle gagne (coût, plus de Mue). Un jeton ne s'améliore pas.
                    string up = ArcanaText.Describe(cat, d, true);
                    if (up == ArcanaText.Describe(cat, d)) up = ArcanaText.UpgradeGain(gainK, new CardInst { Def = d });
                    else if (ArcanaCombat.PrintedCost(new CardInst { Def = d, Up = true }) < ArcanaCombat.PrintedCost(new CardInst { Def = d })) up += " Coûte 1 de moins.";
                    if (d.Exhaust && d.UpKeep) up = "Elle ne se Mue plus.";
                    if (up == "" || d.Rarity == Rarity.Jeton || d.Kind == CardKind.Malediction) up = "—";
                    string tag = d.Accord ? " 🤝" : d.Louche ? " 🕳" : "";
                    Console.WriteLine("| " + d.Name + tag + " | " + (d.CostX ? "X" : d.Cost.ToString()) + " | " + d.Kind + " | " + R(d.Rarity) + " | " + ArcanaText.Describe(cat, d) + " | " + up + " |");
                }
                Console.WriteLine();
            }
            foreach (HeroClass h in cat.Classes.Values)
            {
                Console.WriteLine("### " + h.Name + " : " + h.Mechanic);
                Table(cat.Cards.Values.Where(d => d.ClassId == h.Id));
            }
            // Sans classe : les cartes OVNI (L'Enlèvement) et les Atouts (donnés par vote au Conseil).
            Console.WriteLine("### Les cartes OVNI");
            Table(cat.Cards.Values.Where(d => d.Archetype == "ovni"));
            Console.WriteLine("### Les Atouts");
            Table(cat.Cards.Values.Where(d => d.Rarity == Rarity.Atout));

        }

        // ---------- Export pour la démo navigateur ----------

        private static string Q(string s) => s == null ? "null" : "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";

        public static string Json(ArcanaCatalog cat)
        {
            var sb = new StringBuilder();
            Balance b = cat.Balance;
            sb.Append("{\"balance\":{");
            sb.Append("\"handSize\":" + b.HandSize + ",\"maxHand\":" + b.MaxHand + ",\"energy\":" + b.Energy + ",\"voiceCharges\":" + b.VoiceCharges);
            sb.Append(",\"arcaneThreshold\":[" + string.Join(",", b.ArcaneThreshold) + "],\"arcaneDamagePerMark\":" + b.ArcaneDamagePerMark + ",\"arcaneHeal\":" + b.ArcaneHeal + ",\"arcaneWeakTurns\":" + b.ArcaneWeakTurns
                + ",\"assaultPercent\":" + b.AssaultPercent + ",\"assaultBossPercent\":" + b.AssaultBossPercent + ",\"assaultDraw\":" + b.AssaultDraw + ",\"assaultEnergy\":" + b.AssaultEnergy + ",\"cagePercent\":" + b.CagePercent + ",\"cageTurns\":" + b.CageTurns);
            sb.Append(",\"upgradePercent\":" + b.UpgradePercent + ",\"weakPercent\":" + b.WeakPercent + ",\"murmureArmor\":" + b.MurmureArmor + ",\"fauxPasForce\":" + b.FauxPasForce);
            sb.Append(",\"hpByPlayers\":[" + string.Join(",", b.HpByPlayers) + "],\"damageByPlayers\":[" + string.Join(",", b.DamageByPlayers) + "]");
            sb.Append(",\"rewardOffers\":" + b.RewardOffers + ",\"loucheOfferPercent\":" + b.LoucheOfferPercent + ",\"accordOfferPercent\":" + b.AccordOfferPercent + ",\"healAfterFightPercent\":" + b.HealAfterFightPercent + ",\"skinRegrows\":" + J(b.SkinRegrows) + ",\"seizeNow\":" + J(b.SeizeNow) + ",\"gobblePercent\":" + b.GobblePercent + ",\"bellyMax\":" + b.BellyMax + ",\"gobbleBite\":" + J(b.GobbleBite) + ",\"healOnlyFightWounds\":" + (b.HealOnlyFightWounds ? "true" : "false") + ",\"selfBleedReturnPercent\":" + b.SelfBleedReturnPercent + ",\"hotelHealPercent\":" + b.HotelHealPercent
                + ",\"foeHp\":" + b.FoeHpPercent + ",\"foeDamage\":" + b.FoeDamagePercent + ",\"swordDamage\":" + b.SwordDamage + ",\"candleSlots\":" + b.CandleSlots + ",\"redCandle\":" + b.RedCandle
                + ",\"whiteCandle\":" + b.WhiteCandle + ",\"whiteCandleHeal\":" + b.WhiteCandleHeal + ",\"blackStart\":" + b.BlackCandleStart + ",\"blackGrow\":" + b.BlackCandleGrow + ",\"blowFactor\":" + b.BlowFactor
                + ",\"dimeScaleCap\":" + b.DimeScaleCap + ",\"rarityPity\":" + b.RarityPity + ",\"rarityNormal\":[" + string.Join(",", b.RarityNormal) + "],\"rarityElite\":[" + string.Join(",", b.RarityElite) + "],\"rarityBoss\":[" + string.Join(",", b.RarityBoss) + "]"
                + ",\"shadowPercent\":" + b.ShadowPercent + ",\"dawnArmorPerCard\":" + b.DawnArmorPerCard + ",\"fioleSlots\":" + b.FioleSlots + ",\"fioleDropPercent\":" + b.FioleDropPercent
                + ",\"fioleDropStep\":" + b.FioleDropStep + ",\"fioleDropMin\":" + b.FioleDropMin + ",\"fioleDropMax\":" + b.FioleDropMax + ",\"loucheFioleWeight\":" + b.LoucheFioleWeight
                + ",\"wagerHp\":" + b.WagerHpPercent + ",\"wagerDamage\":" + b.WagerDamagePercent + ",\"spoilCost\":" + b.SpoilCost + ",\"loucheRelicPercent\":" + b.LoucheRelicPercent
                + ",\"insigneOffers\":" + b.InsigneOffers + ",\"finalRelicHp\":" + b.FinalRelicHpPercent
                + ",\"trapHpLoss\":" + b.TrapHpLoss + ",\"trapCost\":" + b.TrapCost + ",\"atoutsPerCouncil\":" + b.AtoutsPerCouncil + ",\"titleGold\":" + b.TitleGold + ",\"councilDime\":" + b.CouncilDime + "},");
            sb.Append("\"final\":{\"hp\":" + b.FinalHp + ",\"hpByHeroes\":[" + string.Join(",", b.FinalHpByHeroes) + "],\"energy\":" + b.BossEnergy + ",\"hand\":" + b.BossHand + ",\"hidden\":" + b.BossHiddenPerTurn
                + ",\"reignHp\":" + b.ReignHpPercent + ",\"reignMax\":" + b.ReignMax + ",\"unspentHp\":" + b.UnspentDimeHpPercent + ",\"covenantForce\":" + b.CovenantForce + ",\"covenantCard\":" + Q(b.CovenantCard)
                + ",\"throneBelow\":" + b.ThroneBelowPercent + ",\"throneCard\":" + Q(b.ThroneCard) + ",\"throneCards\":" + b.ThroneCards + ",\"sealFlesh\":" + b.SealFleshPercent + ",\"sealWrath\":" + b.SealWrathForce
                + ",\"sealEscort\":" + Q(b.SealThroneEscort) + ",\"blessHp\":" + b.BlessHpPercent + ",\"sharpen\":" + b.SharpenForce + ",\"reinforce\":" + Q(b.ReinforceFoe) + ",\"crownHp\":" + b.CrownHpPercent + ",\"crownArmor\":" + b.CrownArmor
                + ",\"dimeCombat\":" + b.DimePerCombat + ",\"dimeObjective\":" + b.DimePerObjective + ",\"dimeWrong\":" + b.DimeWrongVerdict + ",\"inheritDiv\":" + b.DimeInheritDivisor + ",\"hostHp\":{" + string.Join(",", b.FinalHostHpPercent.Select(kv => "\"" + kv.Key + "\":" + kv.Value)) + "}"
                + ",\"fez\":{\"tableEnergy\":" + b.FezTableEnergy + ",\"tableDraw\":" + b.FezTableDraw + ",\"tableHeal\":" + b.FezTableHeal + ",\"bossCard\":" + Q(b.FezBossCard) + ",\"bossCards\":" + b.FezBossCards + ",\"bossEnergy\":" + b.FezBossEnergy + ",\"bossHp\":" + b.FezBossHpPercent + "}"
                + ",\"slow\":" + b.ObjectiveSlowRounds + ",\"slowBoss\":" + b.ObjectiveSlowRoundsBoss + ",\"bleed\":" + b.ObjectiveBleedPercent + "},");
            sb.Append("\"bag\":{\"choices\":" + b.BagChoices + ",\"remove\":" + b.BagRemove + ",\"upgrades\":" + b.BagUpgrades + ",\"styleOffers\":" + b.StyleOffers + ",\"swap\":" + J(b.RewardSwap)
                 + ",\"firstFightHp\":" + b.FirstFightHp + ",\"firstFightDamage\":" + b.FirstFightDamage + ",\"aveuDecay\":" + b.AveuDecay + ",\"abductionPercent\":" + b.AbductionPercent + ",\"ovniCards\":" + b.OvniCards + ",\"finalShortHp\":" + b.FinalShortHpPercent + ",\"finalShortDmg\":" + b.FinalShortDamagePercent + ",\"packSize\":" + b.PackSize + ",\"packRemove\":" + (b.PackSort ? b.PackRemoveMap : b.PackRemove) + ",\"packSort\":" + (b.PackSort ? "true" : "false") + ",\"rewardOffers\":" + b.RewardOffers + ",\"louchePercent\":" + b.LoucheOfferPercent + ",\"silenceMarks\":" + b.SilenceMarks + "},");
            sb.Append("\"styles\":{" + string.Join(",", cat.Styles.Values.Select(x =>
                Q(x.Id) + ":{\"id\":" + Q(x.Id) + ",\"cls\":" + Q(x.ClassId) + ",\"name\":" + Q(x.Name) + ",\"text\":" + Q(x.Text) + ",\"pack\":[" + string.Join(",", x.Pack.Select(Q)) + "]}")) + "},");
            sb.Append("\"bossCards\":{" + string.Join(",", cat.BossCards.Values.Select(c =>
                Q(c.Id) + ":{\"id\":" + Q(c.Id) + ",\"name\":" + Q(c.Name) + ",\"text\":" + Q(c.Text) + ",\"cost\":" + c.Cost + ",\"target\":" + J(c.NeedsTarget) + ",\"exhaust\":" + J(c.Exhaust)
                + ",\"flavor\":" + Q(c.Flavor ?? "") + ",\"op\":" + Q(c.Move.Op.ToString()) + ",\"n\":" + c.Move.Amount + ",\"hits\":" + c.Move.Hits + "}")) + "},");
            sb.Append("\"bossDeck\":[" + string.Join(",", cat.BossDeck.Select(Q)) + "],");
            sb.Append("\"buys\":[" + string.Join(",", cat.Buys.Values.Select(x => "{\"id\":" + Q(x.Id) + ",\"name\":" + Q(x.Name) + ",\"text\":" + Q(x.Text) + ",\"cost\":" + x.Cost + ",\"kind\":" + Q(x.Kind.ToString()) + ",\"seal\":" + J(x.Seal) + "}")) + "],");
            sb.Append("\"objectives\":[" + string.Join(",", cat.Objectives.Values.Select(x => "{\"id\":" + Q(x.Id) + ",\"name\":" + Q(x.Name) + ",\"text\":" + Q(x.Text) + ",\"kind\":" + Q(x.Kind.ToString()) + "}")) + "],");
            sb.Append("\"relics\":{" + string.Join(",", cat.Relics.Values.Select(r =>
                Q(r.Id) + ":{\"id\":" + Q(r.Id) + ",\"name\":" + Q(r.Name) + ",\"cls\":" + Q(r.ClassId) + ",\"insigne\":" + J(r.Insigne) + ",\"louche\":" + J(r.Louche) + ",\"note\":" + r.Note
                + ",\"text\":" + Q(r.Text) + ",\"scene\":" + Q(r.Scene) + ",\"fx\":[" + string.Join(",", r.Effects.Select(e => "{\"kind\":" + Q(e.Kind.ToString()) + ",\"n\":" + e.Amount + ",\"every\":" + e.Every
                    + ",\"passive\":" + Q(e.Passive.ToString()) + ",\"card\":" + Q(e.CardId) + "}")) + "]}")) + "},");
            sb.Append("\"fioles\":{" + string.Join(",", cat.Fioles.Values.Select(f =>
                Q(f.Id) + ":{\"id\":" + Q(f.Id) + ",\"name\":" + Q(f.Name) + ",\"aim\":" + Q(f.Aim.ToString()) + ",\"rare\":" + J(f.Rare) + ",\"louche\":" + J(f.Louche) + ",\"note\":" + f.Note
                + ",\"text\":" + Q(f.Text) + ",\"scene\":" + Q(f.Scene) + ",\"fx\":[" + string.Join(",", f.Effects.Select(e => "{\"op\":" + Q(e.Op.ToString()) + ",\"n\":" + e.Amount + ",\"hits\":" + e.Hits
                    + ",\"sel\":" + Q(e.Sel.ToString()) + ",\"suit\":" + (int)e.Suit + ",\"card\":" + Q(e.CardId) + "}")) + "]}")) + "},");
            sb.Append("\"familiars\":{" + string.Join(",", cat.Familiars.Values.Select(f =>
                Q(f.Id) + ":{\"id\":" + Q(f.Id) + ",\"name\":" + Q(f.Name) + ",\"hp\":" + f.Hp + ",\"bite\":" + f.Bite + ",\"burn\":" + f.Burn + ",\"all\":" + J(f.All) + ",\"weak\":" + f.Weak
                + ",\"text\":" + Q(f.Text) + ",\"scene\":" + Q(f.Scene) + "}")) + "},");
            sb.Append("\"familiarRule\":" + Q(ArcanaFamiliars.Rule) + ",");
            sb.Append("\"cards\":{" + string.Join(",", cat.Cards.Values.Select(d =>
                Q(d.Id) + ":{\"id\":" + Q(d.Id) + ",\"cls\":" + Q(d.ClassId) + ",\"name\":" + Q(d.Name) + ",\"text\":" + Q(d.Text) + ",\"cost\":" + d.Cost + ",\"costX\":" + J(d.CostX)
                + ",\"costRule\":" + Q(d.CostRule.ToString()) + ",\"kind\":" + Q(d.Kind.ToString()) + ",\"rarity\":" + Q(d.Rarity.ToString()) + ",\"aim\":" + Q(d.Aim.ToString())
                + ",\"exhaust\":" + J(d.Exhaust) + ",\"retain\":" + J(d.Retain) + ",\"sly\":" + J(d.Sly) + ",\"unplayable\":" + J(d.Unplayable) + ",\"louche\":" + J(d.Louche) + ",\"accord\":" + J(d.Accord)
                + ",\"breakIn\":" + d.BreakIn + ",\"handThorns\":" + d.HandThorns + ",\"upCost\":" + J(d.UpCost) + ",\"endTurnHpLoss\":" + d.EndTurnHpLoss + ",\"ethereal\":" + J(d.Ethereal) + ",\"needsEmptyDraw\":" + J(d.NeedsEmptyDraw) + ",\"killGrow\":" + d.KillGrow + ",\"scene\":" + Q(d.Scene ?? "") + ",\"gives\":" + Tags(d, true) + ",\"wants\":" + Tags(d, false) + ",\"arch\":" + Q(d.Archetype) + ",\"arch2\":" + Q(d.Archetype2 ?? "") + ",\"passive\":" + Q(d.Passive.ToString()) + ",\"passiveValue\":" + d.PassiveValue
                + ",\"fx\":[" + string.Join(",", d.Effects.Select(f => "{\"op\":" + Q(f.Op.ToString()) + ",\"n\":" + f.Amount + ",\"hits\":" + f.Hits + ",\"x\":" + J(f.X) + ",\"sel\":" + Q(f.Sel.ToString())
                    + ",\"suit\":" + (int)f.Suit + ",\"scale\":" + Q(f.Scale.ToString()) + ",\"per\":" + f.Per + ",\"div\":" + f.Div + ",\"card\":" + Q(f.CardId) + ",\"noUp\":" + J(f.NoUp) + ",\"ifEx\":" + J(f.IfExhausted) + ",\"ifFirst\":" + J(f.IfFirst) + ",\"ifShadow\":" + J(f.IfShadow) + ",\"candle\":" + f.Candle + "}")) + "]}")) + "},");
            sb.Append("\"classes\":{" + string.Join(",", cat.Classes.Values.Select(h =>
                Q(h.Id) + ":{\"id\":" + Q(h.Id) + ",\"name\":" + Q(h.Name) + ",\"arcana\":" + Q(h.Arcana) + ",\"hp\":" + h.MaxHp + ",\"suit\":" + (int)h.Suit + ",\"mechanic\":" + Q(h.Mechanic) + ",\"mechanicText\":" + Q(h.MechanicText)
                + ",\"innate\":" + Q(h.Innate.ToString()) + ",\"innateValue\":" + h.InnateValue + ",\"innateName\":" + Q(h.InnateName) + ",\"innateText\":" + Q(h.InnateText)
                + ",\"starter\":[" + string.Join(",", h.Starter.Select(Q)) + "],\"loot\":[" + string.Join(",", h.Loot.Select(Q)) + "],\"forbidden\":" + Q(h.Forbidden) + "}")) + "},");
            sb.Append("\"neutral\":[" + string.Join(",", cat.Neutral.Select(Q)) + "],");
            sb.Append("\"atouts\":[" + string.Join(",", cat.Atouts.Select(Q)) + "],");
            sb.Append("\"foes\":{" + string.Join(",", cat.Foes.Values.Select(f =>
                Q(f.Id) + ":{\"id\":" + Q(f.Id) + ",\"name\":" + Q(f.Name) + ",\"text\":" + Q(f.Text) + ",\"hp\":" + f.Hp + ",\"hidden\":" + J(f.HiddenIntent) + ",\"unstoppable\":" + J(f.Unstoppable)
                + ",\"enrage\":" + f.EnrageBelowPercent + ",\"pattern\":" + Moves(f.Pattern) + ",\"enragePattern\":" + Moves(f.EnragePattern)
                + ",\"trait\":" + Q(f.Trait.ToString()) + ",\"traitValue\":" + f.TraitValue + ",\"ruleName\":" + Q(f.RuleName ?? "") + ",\"rule\":" + Q(f.Rule ?? "")
                + ",\"summonPct\":" + f.SummonEveryPercent + ",\"summonId\":" + Q(f.SummonId ?? "") + ",\"summonCount\":" + f.SummonCount + ",\"summonOnce\":" + J(f.SummonOnce) + "}")) + "},");
            sb.Append("\"events\":{" + string.Join(",", cat.Events.Values.Select(e =>
                Q(e.Id) + ":{\"id\":" + Q(e.Id) + ",\"name\":" + Q(e.Name) + ",\"text\":" + Q(e.Text) + ",\"rules\":" + Q(e.Rules ?? "") + ",\"mode\":" + Q(e.Mode.ToString()) + ",\"personal\":" + J(e.Personal)
                + ",\"mishap\":" + e.MishapPercent + ",\"spoiled\":" + (e.Spoiled == null ? "null" : Opt(e.Spoiled)) + ",\"options\":[" + string.Join(",", e.Options.Select(Opt)) + "],\"tiers\":[" + string.Join(",", e.Tiers.Select(Opt)) + "]}")) + "},");
            sb.Append("\"encounters\":{" + string.Join(",", cat.Encounters.Values.Select(e =>
                Q(e.Id) + ":{\"id\":" + Q(e.Id) + ",\"name\":" + Q(e.Name) + ",\"elite\":" + J(e.Elite) + ",\"boss\":" + J(e.Boss) + ",\"chapter\":" + e.Chapter + ",\"hpPct\":" + e.HpPercent + ",\"dmgPct\":" + e.DamagePercent + ",\"chest\":" + J(e.Chest) + ",\"insigne\":" + J(e.Insigne) + ",\"backdrop\":" + Q(e.Backdrop ?? "") + ",\"foes\":[" + string.Join(",", e.Foes.Select(Q)) + "]}")) + "}}");
            return sb.ToString();
        }

        private static string J(bool b) => b ? "true" : "false";
        private static string Opt(VoteOption o) => "{\"label\":" + Q(o.Label) + ",\"text\":" + Q(o.Text) + ",\"result\":" + Q(o.Result ?? "") + "}";
        private static string Moves(List<Move> l) => "[" + string.Join(",", l.Select(m => "{\"op\":" + Q(m.Op.ToString()) + ",\"n\":" + m.Amount + ",\"hits\":" + m.Hits + "}")) + "]";
    }
}
