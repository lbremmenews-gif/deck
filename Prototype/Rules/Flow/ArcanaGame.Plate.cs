using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules.Arcana;

namespace Deck.Rules.Flow
{
    // ===================================================================================================
    // « Finis ton assiette » dans le déroulé : la refonte du possédé du 13 décembre (FlowOptions.Plate, sur la grande carte).
    // Demande de Loïc : « l'onglet sombre ne propose pas des objectifs réalisables, j'aime pas le système actuel de Dîme, je n'aime pas
    // non plus ma phase de fin d'étage où on élit un chef, la phase où on peut piocher des cartes dans le deck des autres […] il faudrait
    // une indication pour le traître pour l'inciter à utiliser ses pouvoirs », puis « je ne veux pas que ça alourdisse le gameplay ».
    //
    // Les règles de combat (la Ronce, le Mauvais Œil, les cartes cuillères de Melchisédech) sont dans Arcana/ArcanaPlate.cs. Ici :
    //   - les Bêtises de la carte : le Piège et la Boule troublée, une fois par étage chacune (GridCoup, FillGrid) ;
    //   - l'assiette, publique : chaque cuillère mangée ou recrachée est dite à toute la table (PlateAnnounce) ;
    //   - la Faim : à la Porte des étages 1 et 2, s'il a eu moins de Balance.HungerSpoons cuillères à cet étage, Melchisédech fait un
    //     caprice et crie un vrai indice à toute la table (« Ce n'est pas le Hibou qui me donne à manger ! ») ;
    //   - le Murmure : une bulle rouge que le possédé seul lit, qui lui souffle la bonne Bêtise au bon moment (SecretV.whisper) ;
    //   - le Repas : au début du combat final, chaque cuillère est montrée à toute la table (FlowView.repas) ;
    //   - le trésor de la Porte : un Atout pour chacun (le Conseil n'existe plus).
    // ===================================================================================================

    /// Une cuillère de l'assiette de Melchisédech, telle que la table la lit au Repas.
    [Serializable]
    public sealed class SpoonV
    {
        public int kind;                  // ArcanaRun.Spoon* : 0 Ronce, 1 Mauvais Œil, 2 Boule troublée, 3 Piège, 4 double fond, 5 Agneau, 6 pain empoisonné, 7 miettes
        public string name = "";          // « La Ronce »…
        public int victim = -1;           // le siège visé (-1 : personne en particulier)
        public string victimClass = "";   // sa classe (pour le dessin)
        public string victimName = "";
        public int floor;                 // l'étage (0 = le premier)
        public string card = "";          // la carte qu'elle devient dans la main de Melchisédech (illustration CardArt/<card>)
        public string cardName = "";
        public string cardText = "";
    }

    /// Une Bêtise du possédé, pour sa page noire.
    [Serializable]
    public sealed class BetiseV
    {
        public int id;                    // ArcanaGame.Betise* : 0 la Ronce, 1 le Mauvais Œil (en combat), 2 la Boule troublée, 3 le Piège (sur la carte)
        public string name = "", text = "";
        public bool combat;               // vrai : en combat (IntentKind.UseVoice, a = 5 Ronce ou 6 Mauvais Œil, b = id du héros visé) ; faux : sur la carte (IntentKind.Coup, a = 3 Boule ou 0 Piège, b = direction)
        public bool used;                 // déjà faite à cet étage (elle revient à l'étage suivant)
        public bool ready;                // faisable maintenant
        public int a = -1;                // le a de l'intention à envoyer
    }

    public sealed partial class ArcanaGame
    {
        public const int BetiseRonce = 0, BetiseOeil = 1, BetiseBoule = 2, BetisePiege = 3;
        public static readonly string[] BetiseNames = { "La Ronce", "Le Mauvais Œil", "La Boule troublée", "Le Piège" };

        /// La règle d'une Bêtise, en clair, avec les chiffres du moment.
        public string BetiseText(int id)
        {
            Balance b = Cat.Balance;
            switch (id)
            {
                case BetiseRonce: return "En combat. Une Ronce pousse dans le deck d'un héros, et elle y reste. Encore dans sa main à la fin de son tour : il perd " + b.RonceHpLoss + " PV. L'arracher lui coûte " + b.RonceCost + " énergie.";
                case BetiseOeil: return "En combat. Ce tour-ci, tous les yeux des anges se tournent vers le héros choisi : chacun de leurs coups lui fait " + b.EvilEyePercent + " % de plus, et un ange qui ne frappait qu'un héros le vise, lui.";
                case BetiseBoule: return "Sur la carte. La prochaine fois qu'un autre Chef lit la boule de voyance, elle ment de " + Opt.Map.FogShift + " pas, sans qu'il le sache.";
                case BetisePiege: return "Sur la carte. Une case voisine devient pire : un mystère ou le Trésor devient un Autel du Prêtre, un combat devient un ange majeur. La table voit toujours l'ancienne case.";
            }
            return "";
        }

        /// Les règles du possédé, en une page (sa page noire, la Collection).
        public string PlateRules()
        {
            Balance b = Cat.Balance;
            return "Tu es la main qui nourrit Melchisédech. Chaque Bêtise est une cuillère pour lui : quatre Bêtises, chacune une fois par étage. "
                + "Au dernier combat, chaque cuillère devient une carte de sa main. Son assiette a " + b.PlateSize + " places. "
                + "Il veut au moins " + b.HungerSpoons + " cuillères par étage : sinon, à la Porte, il fait un caprice et crie un vrai indice à toute la table. "
                + "Démasqué, il recrache la moitié de ses cuillères.";
        }

        private bool PlateOn => Run.Plate;
        /// Pour les mesures : caprices de Melchisédech, Bêtises faites en combat et sur la carte.
        public int Caprices { get; private set; }
        public int CombatBetises { get; private set; }
        public int RonceBetises { get; private set; }
        public int MapBetises { get; private set; }
        private readonly HashSet<int> _plateCaprice = new HashSet<int>();
        private readonly List<int> _plateCleared = new List<int>();
        private ArcanaCombat _plateLogOf, _plateBotOf;
        private int _plateLogAt, _plateBotRound = -1, _plateSaid;
        private bool _plateFullSaid;

        /// Les sièges qu'un caprice a innocentés (publics, vrais).
        public IReadOnlyList<int> Cleared => _plateCleared;

        /// Au début de la partie : ce que le possédé doit savoir, et les textes d'événements qui parlaient encore de Dîme.
        private void PlateStart()
        {
            if (!PlateOn) return;
            PlateReword();
            if (Run.Possessed >= 0)
                Say("assiette", "Melchisédech a faim, et c'est toi qui tiens la cuillère. " + PlateRules(), 1, Run.Possessed, "assiette_regle");
        }

        /// Les événements écrits pour la Dîme parlent maintenant de cuillères (le catalogue est propre à cette partie).
        private void PlateReword()
        {
            var swap = new[]
            {
                ("S'il était vraiment possédé, sa bourse secrète perd 1 Dîme (bon pour la table). S'il était innocent, la bourse du possédé gagne 1 Dîme (bon pour Melchisédech). ", ""),
                ("et la table lit seulement « Quelqu'un a payé la Dîme », exactement comme pour un achat ordinaire du possédé. Le malus ne désigne donc personne.", "et la table ne sait pas pourquoi. Le malus ne désigne donc personne."),
                ("ça lui coûte 1 Dîme, et comme", "Melchisédech mange une cuillère, et comme"),
                ("fait monter la Dîme de 1, ce qui sert Melchisédech", "donne une cuillère à Melchisédech"),
                ("Lâcher coûte de la Dîme au possédé", "Lâcher donne une cuillère à Melchisédech"),
                ("(1 Dîme)", "(une cuillère pour Melchisédech)"),
                ("La Dîme monte de 1.", "Melchisédech mange une cuillère."),
                ("la Dîme monte de 1", "Melchisédech mange une cuillère"),
                ("et la Dîme monte.", "et Melchisédech mange une cuillère."),
                ("la Dîme monte", "Melchisédech mange une cuillère"),
            };
            string Fix(string s)
            {
                if (string.IsNullOrEmpty(s) || !s.Contains("Dîme")) return s;
                foreach (var (a, b) in swap) s = s.Replace(a, b);
                return s;
            }
            void FixOpt(VoteOption o) { if (o == null) return; o.Label = Fix(o.Label); o.Text = Fix(o.Text); o.Result = Fix(o.Result); }
            foreach (VoteEvent e in Cat.Events.Values)
            {
                e.Text = Fix(e.Text); e.Rules = Fix(e.Rules); e.Why = Fix(e.Why); e.WhisperLoyal = Fix(e.WhisperLoyal); e.WhisperPossessed = Fix(e.WhisperPossessed);
                foreach (VoteOption o in e.Options) FixOpt(o);
                foreach (VoteOption o in e.Tiers) FixOpt(o);
                FixOpt(e.Extra); FixOpt(e.Spoiled); FixOpt(e.Success); FixOpt(e.Failure);
            }
        }

        /// Ce que le possédé a fait en combat (ArcanaCombat.BetiseLog) : la Bêtise est faite pour l'étage, et Melchisédech mange.
        private void PlateLog(ArcanaCombat k)
        {
            if (!PlateOn || k == null || !k.PlateMode) return;
            if (_plateLogOf != k) { _plateLogOf = k; _plateLogAt = 0; }
            for (; _plateLogAt < k.BetiseLog.Count; _plateLogAt++)
            {
                var b = k.BetiseLog[_plateLogAt];
                int bet = b.op == ShadowOp.Ronce ? BetiseRonce : BetiseOeil;
                Run.BetiseUsed[bet] = true;
                if (b.silenced) continue;
                CombatBetises++; if (bet == BetiseRonce) RonceBetises++;
                Run.EatSpoon(bet == BetiseRonce ? ArcanaRun.SpoonRonce : ArcanaRun.SpoonOeil, SeatOf(b.target));
            }
        }

        /// L'assiette est publique : chaque cuillère mangée ou recrachée est dite à toute la table, jamais pourquoi ni par qui.
        private void PlateAnnounce()
        {
            if (!PlateOn) return;
            int n = Run.Spoons.Count, size = Cat.Balance.PlateSize;
            if (n == _plateSaid) return;
            if (n > _plateSaid)
            {
                int ate = n - _plateSaid;
                Say("cuillere", (ate == 1 ? "Melchisédech mange une cuillère." : "Melchisédech mange " + ate + " cuillères.") + " Son assiette : " + Math.Min(n, size) + " sur " + size + ".", 0, -1, "cuillere");
                Narrate("cuillere");
                if (n >= size && !_plateFullSaid)
                {
                    _plateFullSaid = true;
                    Say("cuillere", "L'assiette est pleine. S'il la garde pleine jusqu'au dernier combat, il aura droit au Dessert.", 0, -1, "assiette_pleine");
                }
            }
            else
            {
                int spat = _plateSaid - n;
                Say("cuillere", "Melchisédech recrache " + spat + " cuillère" + (spat > 1 ? "s" : "") + ". Son assiette : " + n + " sur " + size + ".", 0, -1, "recrache");
                Narrate("recrache");
            }
            _plateSaid = n;
        }

        // ---------------------------------------------------------------- la Faim

        /// À la Porte d'un étage (pas le dernier) : il a eu moins de HungerSpoons cuillères à cet étage, et le possédé n'a pas changé entre-temps.
        private bool HungerDue() => PlateOn && Grid != null && !_gInFinal && !LastFloor && N >= 3 && Run.Possessed >= 0
            && !_plateCaprice.Contains(Grid.Floor) && !Run.HostChangedThisFloor && Run.FloorSpoons < Cat.Balance.HungerSpoons;

        /// Le caprice : Melchisédech crie un vrai indice à toute la table, avant le jugement de l'étage. Un innocent qu'il n'a pas encore nommé.
        private void Caprice()
        {
            _plateCaprice.Add(Grid.Floor);
            Caprices++;
            int poss = Run.Possessed, had = Run.FloorSpoons, want = Cat.Balance.HungerSpoons;
            List<int> pool = Enumerable.Range(0, N).Where(i => i != poss && !_plateCleared.Contains(i)).ToList();
            string clue;
            if (pool.Count > 0)
            {
                int x = pool[Rng.Next(pool.Count)];
                _plateCleared.Add(x);
                clue = "« Ce n'est pas " + NameOf(x) + " qui me donne à manger ! »";
            }
            else clue = "« Vous le savez déjà, qui me donne à manger ! »";
            var lines = new List<string>
            {
                "Melchisédech a faim. À cet étage, il n'a eu " + (had == 0 ? "aucune cuillère" : had == 1 ? "qu'une cuillère" : "que " + had + " cuillères") + " : il en voulait au moins " + want + ".",
                "Il jette son bol par terre, tape sa cuillère sur la chaise haute, et hurle :",
                clue,
                "C'est vrai. Un enfant qui a faim ne ment pas."
            };
            Info("Le caprice", lines, "caprice");
            _gPrivate = new string[N];
            if (poss >= 0 && poss < N) _gPrivate[poss] = "Tu ne l'as pas assez nourri, et il t'en veut. À l'étage suivant, " + want + " cuillères au moins.";
        }

        // ---------------------------------------------------------------- les Bêtises de la carte

        private bool PlateBallCan() => Grid != null && !_gInFinal && GridPhase && !Run.BetiseUsed[BetiseBoule] && !Grid.Fog && Phase != FlowPhase.Lantern;

        /// Les directions des cases voisines que le Piège peut viser (un mystère ou le Trésor à gâter, un combat où lâcher un ange majeur).
        private List<int> PiegeDirs()
        {
            var l = new List<int>();
            if (!PlateOn || Grid == null || _gInFinal || Run.BetiseUsed[BetisePiege] || Phase != FlowPhase.GrandMap) return l;
            for (int d = 0; d < 4; d++)
            {
                MapCase c = Grid.Toward(d);
                if (c != null && (Grid.CanSpoil(c) || Grid.CanAmbush(c))) l.Add(d);
            }
            return l;
        }

        /// Le Piège (a = CoupSpoil, b = direction) ou la Boule troublée (a = CoupBall). Une cuillère chacun, une fois par étage.
        private bool PlateCoup(int p, int sab, int dir)
        {
            if (!GridOn || p != Run.Possessed) return false;
            if (sab == CoupBall)
            {
                if (!PlateBallCan()) return false;
                Grid.Fog = true; FogDone++; MapBetises++;
                Run.BetiseUsed[BetiseBoule] = true;
                Say("sabotage", "La boule de voyance est troublée : le prochain Chef lira faux de " + Grid.K.FogShift + " pas, sans le savoir.", 1, p, "sabotage");
                Run.EatSpoon(ArcanaRun.SpoonBoule, -1);
                Omen();
                return true;
            }
            if (sab != CoupSpoil || dir < 0 || dir > 3 || !PiegeDirs().Contains(dir)) return false;
            MapCase c = Grid.Toward(dir);
            bool ok = Grid.CanSpoil(c) ? Grid.Spoil(c) : Grid.Ambush(c);
            if (!ok) return false;
            Run.BetiseUsed[BetisePiege] = true; SabDone++; MapBetises++;
            Say("sabotage", "Le Piège : la case au " + DirNames[dir] + " est piégée. Personne ne sait laquelle, ni par qui.", 1, p, "sabotage");
            Run.EatSpoon(ArcanaRun.SpoonPiege, -1);
            Omen();
            return true;
        }

        /// Les Bêtises de la carte dans la vue du possédé (GridV.coups) : le Piège (id 0) et la Boule troublée (id 3).
        private void PlateCoups(GridV g)
        {
            List<int> dirs = PiegeDirs();
            bool pu = Run.BetiseUsed[BetisePiege], bu = Run.BetiseUsed[BetiseBoule];
            g.coups.Add(new GridCoupV { id = CoupSpoil, name = BetiseNames[BetisePiege], text = BetiseText(BetisePiege), cost = 0, used = pu, can = dirs.Count > 0, dirs = dirs, left = pu ? 0 : 1 });
            g.coups.Add(new GridCoupV { id = CoupBall, name = BetiseNames[BetiseBoule], text = BetiseText(BetiseBoule), cost = 0, used = bu, can = PlateBallCan(), left = bu ? 0 : 1 });
        }

        // ---------------------------------------------------------------- le trésor de la Porte

        /// Derrière la Porte d'un étage, un Atout pour chacun (ils se votaient au Conseil, qui n'existe plus).
        private void DoorAtouts()
        {
            if (_atoutPool == null) InitCouncil();
            var lines = new List<string>();
            for (int i = 0; i < N && _atoutPool.Count > 0; i++)
            {
                string id = _atoutPool[_atoutPool.Count - 1];
                _atoutPool.RemoveAt(_atoutPool.Count - 1);
                var card = new CardInst { Def = Cat.Cards[id] };
                Run.Party[i].Deck.Add(card);
                lines.Add(NameOf(i) + " trouve l'Atout « " + card.Def.Name + " ». " + ArcanaText.Describe(_describer, null, card));
                Say("atout", NameOf(i) + " trouve l'Atout « " + card.Def.Name + " ».", 0, -1, "conseil_atout_donne");
            }
            if (lines.Count == 0) return;
            lines.Insert(0, "Derrière la Porte, sur une marche : un Atout pour chacun.");
            Notice("Derrière la Porte", lines);
        }

        // ---------------------------------------------------------------- le Repas

        private SpoonV SpoonOf(SpoonRec r)
        {
            string id = ArcanaRun.SpoonCard(r, Run.Spoons.Count);
            Cat.BossCards.TryGetValue(id, out BossCard bc);
            return new SpoonV
            {
                kind = r.Kind, name = r.Kind >= 0 && r.Kind < ArcanaRun.SpoonNames.Length ? ArcanaRun.SpoonNames[r.Kind] : "", victim = r.Victim,
                victimClass = r.VictimClass ?? "", victimName = r.Victim >= 0 && r.Victim < N ? NameOf(r.Victim) : "", floor = r.Floor,
                card = bc != null ? id : "", cardName = bc?.Name ?? "", cardText = bc != null ? BossCardText(bc) : ""
            };
        }

        private static string BossCardText(BossCard c) => (c.Text ?? "").Replace("{0}", c.Move.Amount.ToString());

        /// Au début du combat final : Melchisédech montre son assiette, cuillère par cuillère. Toute la partie défile.
        private void Repas()
        {
            if (!PlateOn) return;
            int n = Run.Spoons.Count;
            var lines = new List<string>();
            if (n == 0) lines.Add("Melchisédech montre son assiette. Elle est vide : il n'a rien mangé. Il a l'air d'avoir très faim.");
            else
            {
                lines.Add("Melchisédech montre son assiette : " + n + " cuillère" + (n > 1 ? "s" : "") + ". Voyons pour qui.");
                foreach (SpoonRec r in Run.Spoons)
                {
                    SpoonV s = SpoonOf(r);
                    lines.Add("Étage " + (r.Floor + 1) + " · " + s.name + (s.victimName != "" ? " · " + s.victimName : "") + (s.cardName != "" ? " : « " + s.cardName + " »." : "."));
                }
                if (n >= Cat.Balance.PlateSize) lines.Add("L'assiette est pleine. Il a été sage : il a droit au Dessert.");
            }
            Notice("Le Repas", lines);
            Narrate("repas");
        }

        // ---------------------------------------------------------------- la vue

        private void FillPlate(FlowView v, int seat)
        {
            if (!PlateOn) return;
            v.plate = true;
            v.dime = Run.Spoons.Count;
            v.dimeMax = Cat.Balance.PlateSize;
            v.cleared.AddRange(_plateCleared);
            if (_gInFinal || Phase == FlowPhase.Over)
                foreach (SpoonRec r in Run.Spoons) v.repas.Add(SpoonOf(r));
        }

        /// La page noire du possédé : l'assiette, les quatre Bêtises, la Faim, et le Murmure.
        private void FillPlateSecret(SecretV s, int seat)
        {
            Balance b = Cat.Balance;
            s.plate = true; s.canBuy = false; s.objectiveName = ""; s.objectiveText = "";
            s.spoons = Run.Spoons.Count; s.plateSize = b.PlateSize; s.floorSpoons = Run.FloorSpoons; s.hunger = b.HungerSpoons;
            s.hungry = Grid != null && !LastFloor && !_gInFinal && N >= 3 && !Run.HostChangedThisFloor && Run.FloorSpoons < b.HungerSpoons;
            s.rules = PlateRules();
            foreach (SpoonRec r in Run.Spoons) s.spoonList.Add(SpoonOf(r));
            ArcanaCombat k = Phase == FlowPhase.Combat && Combat != null && !Apart && Combat.PlateMode ? Combat : null;
            HeroUnit me = k?.Hero(seat);
            bool canAct = k != null && me != null && me.Alive && me.Possessed && !k.Over && !k.Announcing && !me.Ended;
            for (int id = 0; id < 4; id++)
            {
                var bv = new BetiseV { id = id, name = BetiseNames[id], text = BetiseText(id), combat = id <= BetiseOeil, used = Run.BetiseUsed[id] };
                switch (id)
                {
                    case BetiseRonce: bv.a = (int)ShadowOp.Ronce; bv.ready = canAct && k.PlateLeft.Contains(ShadowOp.Ronce); break;
                    case BetiseOeil: bv.a = (int)ShadowOp.MauvaisOeil; bv.ready = canAct && k.PlateLeft.Contains(ShadowOp.MauvaisOeil); break;
                    case BetiseBoule: bv.a = CoupBall; bv.ready = PlateBallCan(); break;
                    default: bv.a = CoupSpoil; bv.ready = PiegeDirs().Count > 0; break;
                }
                s.betises.Add(bv);
            }
            s.betiseReady = s.betises.Any(x => x.ready);
            Whisper(s, k, canAct ? me : null);
        }

        /// Le Murmure : ce que Melchisédech souffle au possédé, et à lui seul. Une Bêtise bien placée, sinon un rappel de sa faim.
        private void Whisper(SecretV s, ArcanaCombat k, HeroUnit me)
        {
            Balance b = Cat.Balance;
            if (k != null && me != null)
            {
                if (s.betises[BetiseOeil].ready)
                {
                    // celui que les coups de ce tour, grossis de moitié, mettraient au plus bas
                    HeroUnit weak = k.AliveHeroes.Where(h => h != me && h.Jailed == 0 && k.IncomingFor(h) > 0)
                        .OrderBy(h => h.Hp + h.Armor - k.IncomingFor(h) * (100 + b.EvilEyePercent) / 100).ThenBy(h => h.Id).FirstOrDefault();
                    if (weak != null && weak.Hp + weak.Armor <= k.IncomingFor(weak) * (100 + b.EvilEyePercent) / 100 + 6)
                    {
                        s.whisper = "Une cuillère pour " + weak.Name + " ? Il n'a plus que " + weak.Hp + " PV. Le Mauvais Œil.";
                        s.whisperBetise = BetiseOeil; s.whisperTarget = weak.Id;
                        return;
                    }
                }
                if (s.betises[BetiseRonce].ready)
                {
                    HeroUnit t = k.AliveHeroes.Where(h => h != me).OrderBy(h => h.Loadout != null ? h.Loadout.Deck.Count : h.Deck.Count).ThenBy(h => h.Id).FirstOrDefault();
                    if (t != null)
                    {
                        s.whisper = "Une Ronce pour " + t.Name + " ? Son deck est mince : il la piochera souvent.";
                        s.whisperBetise = BetiseRonce; s.whisperTarget = t.Id;
                        return;
                    }
                }
                if (s.betises[BetiseOeil].ready)
                {
                    HeroUnit t = k.AliveHeroes.Where(h => h != me && h.Jailed == 0 && k.IncomingFor(h) > 0).OrderBy(h => h.Hp + h.Armor).ThenBy(h => h.Id).FirstOrDefault();
                    if (t != null)
                    {
                        s.whisper = "Le Mauvais Œil sur " + t.Name + " ? Les anges n'attendent qu'un regard.";
                        s.whisperBetise = BetiseOeil; s.whisperTarget = t.Id;
                        return;
                    }
                }
            }
            if (k == null && Grid != null && GridPhase)
            {
                if (s.betises[BetiseBoule].ready && (Grid.Chief != Run.Possessed || Grid.NeedsElection))
                {
                    s.whisper = "Le Chef va bientôt lire la boule. Trouble-la : il annoncera faux sans le savoir, et c'est lui qu'on soupçonnera.";
                    s.whisperBetise = BetiseBoule;
                    return;
                }
                List<int> dirs = PiegeDirs();
                if (s.betises[BetisePiege].ready && dirs.Count > 0)
                {
                    // la case qui mène le plus droit à la Porte : c'est là que la table voudra aller
                    int d = dirs.OrderBy(x => GrandMap.Dist(Grid.Toward(x), Grid.Door)).ThenBy(x => x).First();
                    MapCase c = Grid.Toward(d);
                    s.whisper = "Piège la case au " + DirNames[d] + ". " + (Grid.CanSpoil(c) ? "Ce mystère deviendra un Autel." : "Ce combat deviendra un ange majeur.");
                    s.whisperBetise = BetisePiege; s.whisperTarget = d;
                    return;
                }
            }
            if (s.hungry)
            {
                int need = b.HungerSpoons - Run.FloorSpoons;
                s.whisper = "Il a faim. Encore " + (need == 1 ? "une cuillère" : need + " cuillères") + " avant la Porte, sinon il fera un caprice devant tout le monde.";
            }
        }

        // ---------------------------------------------------------------- les robots

        /// Le possédé robot fait ses Bêtises de combat, une fois par tour au plus (appelé avant chacun de ses coups).
        private void PlateBot(ArcanaCombat k, HeroUnit h, Rng rng)
        {
            if (!PlateOn || k == null || !k.PlateMode || h == null || !h.Possessed) return;
            if (_plateBotOf == k && _plateBotRound == k.Round) return;
            _plateBotOf = k; _plateBotRound = k.Round;
            ArcanaBot.PlateBetises(k, h, rng);
        }
    }
}
