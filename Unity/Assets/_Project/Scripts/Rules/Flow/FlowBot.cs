using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Flow
{
    /// Un robot simple qui joue un siège à partir de ce que ce siège voit (FlowView), et de rien d'autre.
    /// Sert à remplir les sièges vides, à remplacer un joueur absent, et aux tests de bout en bout.
    public static class FlowBot
    {
        /// Le prochain geste de ce siège, ou null s'il n'a rien à faire pour l'instant.
        /// Sim seulement (MANCHOT=2) : au Manchot, les robots tirent tant qu'ils ont de quoi miser, après leurs achats. Pour voir ce que
        /// devient la partie quand toute la table joue sa monnaie. Faux partout ailleurs (le jeu, les tests).
        public static bool SlotGambler;

        /// Le Diable de la chambre 145 (ArcanaGame.Devil.cs). Faux (le jeu, les tests) : un robot ne signe jamais, pour ne pas prendre sa place
        /// à un vrai joueur possédé. Vrai (Sim, DIABLE=1) : un loyal qui a de quoi payer signe une fois sur DevilWhim passages.
        public static bool DevilBuyers;
        public static int DevilWhim = 2;
        /// La Suite présidentielle : faux (par défaut), les robots n'achètent jamais la place de Chef. Vrai (Sim, SUITE=1) : un loyal qui a de quoi
        /// chasse un Chef pris à mentir ; le possédé qui a de quoi prend la couronne une fois sur SuiteWhim passages.
        public static bool SuiteBuyers;
        public static int SuiteWhim = 2;

        /// Faux : les robots n'achètent jamais « Oublier une carte » à l'hôtel (pour mesurer ce que cela change).
        public static bool ForgetCards = true;
        /// « Le Grand Oubli » : un robot l'achète quand son deck a au moins TrimAt cartes (0 : jamais), et garde ce que le jeu lui propose.
        public static int TrimAt = 30;

        /// La carte qu'un robot oublie à l'hôtel : une Malédiction d'abord ; sinon, si son deck a au moins 15 cartes et garde encore
        /// 3 cartes de base non améliorées, l'une d'elles (une attaque avant une parade). -1 : rien à oublier.
        private static int Forgettable(FlowView v)
        {
            CardV curse = v.deck.FirstOrDefault(c => c.kind == "malediction");
            if (curse != null) return curse.index;
            if (v.deck.Count < 15) return -1;
            List<CardV> basics = v.deck.Where(c => c.rarity == "depart" && !c.up).ToList();
            if (basics.Count < 3) return -1;
            return (basics.FirstOrDefault(c => c.kind == "attaque") ?? basics[0]).index;
        }

        /// La Fête foraine du Diable : un robot ne joue pas le mini-jeu, il rend un score. FairSkill = le score moyen d'un loyal (sur 100) ;
        /// le possédé rate exprès une fois sur deux. FairBots faux : les robots vont droit à la sortie.
        public static bool FairBots = true;
        public static int FairSkill = 62;

        private static FlowIntent FairAct(FlowView v, Rng rng)
        {
            int p = v.player; FairV f = v.fair;
            if (f == null || !f.on) return null;
            if (f.stage == 1) return f.iChoose ? FlowIntent.Of(p, IntentKind.FairChampion, 0) : null;   // un robot Champion prend les pièces : il ne signe jamais
            if (f.ready) return null;
            if (f.playing >= 0)
            {
                int score = FairSkill - 30 + rng.Next(61);
                if (v.possessed && rng.Next(2) == 0) score -= 40;
                return FlowIntent.Of(p, IntentKind.FairScore, f.playing, System.Math.Max(0, System.Math.Min(100, score)));
            }
            if (FairBots)
            {
                for (int s = 0; s < f.medals.Length; s++) if (f.medals[s] < 0) return FlowIntent.Of(p, IntentKind.FairStart, s);
                // le plus beau lot d'abord
                FairLotV lot = f.lots.Where(l => l.can).OrderByDescending(l => l.price).FirstOrDefault();
                if (lot != null) return FlowIntent.Of(p, IntentKind.FairBuy, lot.index);
            }
            return FlowIntent.Of(p, IntentKind.FairReady);
        }

        public static FlowIntent Act(FlowView v, Rng rng)
        {
            int p = v.player;
            if ((FlowPhase)v.phase == FlowPhase.Fair) return FairAct(v, rng);
            if (v.grid.on && v.phase >= (int)FlowPhase.GrandMap) return GridBot.Act(v, rng);   // la grande carte
            switch ((FlowPhase)v.phase)
            {
                case FlowPhase.Map:
                    {
                        if (v.clues && v.playerCount >= 3)
                        {
                            int want = PinWanted(v), have = v.seats.Where(x => x.player == p).Select(x => x.pin).DefaultIfEmpty(-1).First();
                            if (want != have) return FlowIntent.Of(p, IntentKind.Pin, want);
                            // le possédé fait remettre une fausse piste à un loyal dès qu'il le peut
                            FlowIntent lie = PlantLie(v);
                            if (lie != null) return lie;
                            // un loyal montre sa piste la plus sûre à un voisin ; le possédé montre la sienne piégée
                            FlowIntent show = ShowFiche(v, v.chapterOrder);
                            if (show != null) return show;
                        }
                        if (v.map.myVote >= 0 || v.map.options.Count == 0) return null;
                        // Le robot a un plan (toujours le même pour une étape donnée), il le trace à sa couleur, puis il vote pour.
                        NodeV here = v.map.nodes.FirstOrDefault(n => n.state == 2);
                        int choice = here == null ? rng.Next(v.map.options.Count) : (p * 5 + here.id * 3 + v.chapterOrder) % v.map.options.Count;
                        NodeV first = v.map.nodes.FirstOrDefault(n => n.id == v.map.options[choice]);
                        if (here != null && first != null)
                        {
                            List<StrokeV> mine = v.map.strokes.Where(s => s.player == p).ToList();
                            float off = (p - 1.5f) * 7f;
                            int sx = (int)(here.x + off), sy = (int)here.y;
                            bool current = mine.Any(s => s.pts.Count >= 2 && s.pts[0] == sx && s.pts[1] == sy);
                            if (mine.Count > 0 && !current) return FlowIntent.Of(p, IntentKind.MapErase);
                            if (!current)
                            {
                                var path = new List<NodeV> { here, first };
                                NodeV then = first.next.Count == 0 ? null : v.map.nodes.FirstOrDefault(n => n.id == first.next[(p + first.id) % first.next.Count]);
                                if (then != null) path.Add(then);
                                var pts = new List<int>();
                                for (int i = 0; i < path.Count; i++)
                                {
                                    if (i > 0)
                                    {
                                        // un point au milieu, un peu de côté : un trait de main, pas une règle
                                        pts.Add((int)((path[i - 1].x + path[i].x) * 0.5f + off + (i % 2 == 0 ? 10 : -10)));
                                        pts.Add((int)((path[i - 1].y + path[i].y) * 0.5f));
                                    }
                                    pts.Add((int)(path[i].x + off)); pts.Add((int)path[i].y);
                                }
                                return FlowIntent.Draw(p, pts.ToArray());
                            }
                        }
                        return FlowIntent.Of(p, IntentKind.VotePath, choice);
                    }
                case FlowPhase.Combat: return Fight(v, rng);
                case FlowPhase.Bag:
                    {
                        // Le Bagage : un paquet de style d'abord (il lance un deck), sinon ce qui se présente. Le possédé prend au hasard.
                        if (v.bag.mine >= 0 || v.bag.offers.Count == 0) return null;
                        if (v.possessed) return FlowIntent.Of(p, IntentKind.Bag, rng.Next(v.bag.offers.Count));
                        double BagScore(BagOfferV o) => (o.kind == "style" ? 5 : o.kind == "rare" ? 4.5 : o.kind == "relique" ? 4 : o.kind == "rode" ? 3.5 : 3) + rng.Next(100) / 40.0;
                        return FlowIntent.Of(p, IntentKind.Bag, v.bag.offers.OrderByDescending(BagScore).First().index);
                    }
                case FlowPhase.Reward:
                    {
                        if (v.reward.done) return null;
                        if (v.reward.packSize > 1 && v.reward.packs.Count > 0)
                        {
                            // Des paquets entiers : le sien d'abord (son style), sinon le plus rare ; le possédé aime le paquet où traîne une carte louche.
                            int pick = -1; double top = double.MinValue;
                            foreach (PackV pk in v.reward.packs)
                            {
                                bool louche = pk.cards.Any(c => c.louche);
                                double s = pk.cards.Sum(c => (double)Rank(c)) + (pk.mine ? 3 : 0) + (louche ? (v.possessed ? 30 : -30) : 0) + rng.Next(100) / 100.0;
                                if (s > top) { top = s; pick = pk.index; }
                            }
                            return pick < 0 ? FlowIntent.Of(p, IntentKind.SkipReward) : FlowIntent.Of(p, IntentKind.TakeReward, pick);
                        }
                        if (v.reward.offers.Count == 0) return FlowIntent.Of(p, IntentKind.SkipReward);
                        int best = -1;
                        for (int i = 0; i < v.reward.offers.Count; i++)
                        {
                            CardV c = v.reward.offers[i];
                            if (c.louche != v.possessed) continue;
                            if (best < 0 || Rank(c) > Rank(v.reward.offers[best])) best = i;
                        }
                        if (best < 0)
                            for (int i = 0; i < v.reward.offers.Count; i++)
                                if (!v.reward.offers[i].louche && (best < 0 || Rank(v.reward.offers[i]) > Rank(v.reward.offers[best]))) best = i;
                        // Le Troc : tant qu'il a une carte de base en double, le souvenir prend sa place (le jeu s'affine au lieu de grossir)
                        return best < 0 ? FlowIntent.Of(p, IntentKind.SkipReward) : FlowIntent.Of(p, IntentKind.TakeReward, best, v.reward.swapIndex >= 0 ? -2 : -1);
                    }
                case FlowPhase.Event:
                    {
                        EventV e = v.evt;
                        if (e.stage == 1)
                        {
                            if (e.judge != p) return null;
                            List<int> others = Enumerable.Range(0, v.playerCount).Where(i => i != p).ToList();
                            return FlowIntent.Of(p, IntentKind.Hammer, others[rng.Next(others.Count)], rng.Next(3));
                        }
                        if (e.stage == 2)
                        {
                            if (e.myRelic != -2) return null;
                            List<int> can = Enumerable.Range(0, e.relics.Count).Where(i => e.relics[i].allowed).ToList();
                            return FlowIntent.Of(p, IntentKind.PickRelic, can.Count > 0 ? can[rng.Next(can.Count)] : -1);
                        }
                        if (e.stage == 3) return e.relicFor == p && e.relics.Count > 0 ? FlowIntent.Of(p, IntentKind.PickRelic, rng.Next(e.relics.Count)) : null;
                        if (e.canSpoil && !e.spoil && e.myVote == -2 && rng.Next(2) == 0) return FlowIntent.Of(p, IntentKind.Spoil, 1);
                        if (e.canExtra && rng.Next(2) == 0) return FlowIntent.Of(p, IntentKind.ExtraBallot);
                        if (e.myVote != -2) return null;
                        List<OptionV> ok = e.options.Where(o => o.allowed).ToList();
                        if (ok.Count == 0) return null;
                        // Le Fez : chacun se sait de son camp, donc chacun le veut pour lui (même geste dans les deux camps : rien ne se lit)
                        if (e.id == "fez" && ok.Any(o => o.index == p)) return FlowIntent.Of(p, IntentKind.VoteEvent, p);
                        // Les règles nouvelles des événements plats : la Balance (la table s'entend sur deux et deux, le possédé fait pencher une fois sur deux),
                        // la Gamelle (on attend son tour, sauf un gourmand de temps en temps ; le possédé se sert parfois), l'Onction (le possédé sait laquelle est bonne).
                        if (e.id == "balance" && ok.Count == 2) return FlowIntent.Of(p, IntentKind.VoteEvent, v.possessed && rng.Next(2) == 0 ? 1 - p % 2 : p % 2);
                        if (e.id == "gamelle" && ok.Count == 2) return FlowIntent.Of(p, IntentKind.VoteEvent, rng.Next(100) < (v.possessed ? 40 : 12) ? 1 : 0);
                        // La Cène : on nourrit le plus blessé des autres ; le possédé tend son pain (empoisonné ou non, décidé plus haut) au hasard
                        if (e.id == "cene")
                        {
                            List<OptionV> others = ok.Where(o => o.index >= 0 && o.index != p).ToList();
                            if (others.Count > 0 && v.possessed) return FlowIntent.Of(p, IntentKind.VoteEvent, others[rng.Next(others.Count)].index);
                            if (others.Count > 0)
                            {
                                double Ratio(OptionV o) { SeatV s = v.seats.FirstOrDefault(x => x.player == o.index); return s == null || s.maxHp <= 0 ? 1.0 : (double)s.hp / s.maxHp; }
                                double low = others.Min(Ratio);
                                List<OptionV> weak = others.Where(o => Ratio(o) <= low + 0.05).ToList();
                                return FlowIntent.Of(p, IntentKind.VoteEvent, weak[rng.Next(weak.Count)].index);
                            }
                        }
                        if (e.id == "onction" && v.possessed)
                        {
                            OptionV good = ok.FirstOrDefault(o => o.text.StartsWith("Tu le sais"));
                            if (good != null) return FlowIntent.Of(p, IntentKind.VoteEvent, rng.Next(100) < 60 ? ok.First(o => o != good).index : good.index);
                        }
                        return FlowIntent.Of(p, IntentKind.VoteEvent, ok[rng.Next(ok.Count)].index);
                    }
                case FlowPhase.Hotel:
                    {
                        if (v.hotel.ready) return null;
                        if (v.secret.active && v.secret.canBuy)
                        {
                            ShopItemV s = v.secret.shop.FirstOrDefault(x => !x.sold && x.price <= v.secret.dime);
                            if (s != null && rng.Next(2) == 0) return FlowIntent.Of(p, IntentKind.SecretBuy, s.index);
                        }
                        // le Diable d'abord (avant de dépenser au comptoir) : décidé une fois par passage, sans tirage (le pas de la table et la bourse)
                        DevilV dv = v.hotel.devil;
                        if (DevilBuyers && dv != null && dv.open && dv.canSign && (p * 7 + v.grid.steps * 13 + v.gold / 10) % System.Math.Max(1, DevilWhim) == 0)
                            return FlowIntent.Of(p, IntentKind.DevilSign);
                        SuiteV su = v.hotel.suite;
                        if (SuiteBuyers && su != null && su.open && su.canBuy && v.grid != null
                            && (v.possessed ? (p * 5 + v.grid.steps * 11 + v.gold / 10) % System.Math.Max(1, SuiteWhim) == 0 : GridBot.Liar(v.grid, su.chief)))
                            return FlowIntent.Of(p, IntentKind.SuiteBuy);
                        if (v.hotel.action < 0)
                        {
                            CardV up = v.deck.FirstOrDefault(c => c.upgradable && c.rarity != "depart") ?? v.deck.FirstOrDefault(c => c.upgradable);
                            if (up != null) return FlowIntent.Of(p, IntentKind.HotelAction, 1, up.index);
                        }
                        ShopItemV buy = v.hotel.shop.FirstOrDefault(x => !x.sold && x.kind == "carte" && x.price <= v.gold && x.card.louche == v.possessed)
                            ?? v.hotel.shop.FirstOrDefault(x => !x.sold && x.kind == "carte" && x.price <= v.gold && !x.card.louche);
                        // Une fiole d'abord quand les poches sont vides (elle sauve un combat), sinon après les cartes s'il reste de l'or et de la place.
                        SeatV seat = v.seats.FirstOrDefault(x => x.player == p);
                        bool room = seat != null && seat.fioles.Count < seat.fioleSlots;
                        ShopItemV flask = room ? v.hotel.shop.Where(x => !x.sold && x.kind == "fiole" && x.price <= v.gold && (!x.louche || v.possessed)).OrderByDescending(x => x.price).FirstOrDefault() : null;
                        // Une nuit de plus quand il reste moins de la moitié de ses PV : la vie est rare, elle passe avant le reste.
                        ShopItemV night = v.hotel.shop.FirstOrDefault(x => !x.sold && x.kind == "soin" && !x.full && x.price <= v.gold);
                        if (night != null && seat != null && seat.hp * 2 < seat.maxHp) return FlowIntent.Of(p, IntentKind.Buy, night.index);
                        if (flask != null && seat.fioles.Count == 0) return FlowIntent.Of(p, IntentKind.Buy, flask.index);
                        // Le Grand Oubli quand le deck a trop grossi : il garde les cartes que le jeu lui coche d'avance.
                        ShopItemV trim = TrimAt > 0 ? v.hotel.shop.FirstOrDefault(x => !x.sold && x.kind == "grand_oubli" && !x.full && x.price <= v.gold && x.keepHint.Count == x.keep) : null;
                        if (trim != null && v.deck.Count >= TrimAt) return new FlowIntent { player = p, kind = (int)IntentKind.Buy, a = trim.index, pts = trim.keepHint.ToArray() };
                        // Deck sans limite (11 déc.) : plus rien ne sort tout seul. Le robot paie pour oublier une Malédiction, ou une carte de base
                        // quand son deck grossit, avant d'acheter une carte (une carte de plus délaie son deck).
                        ShopItemV forget = ForgetCards ? v.hotel.shop.FirstOrDefault(x => !x.sold && x.kind == "retrait" && x.price <= v.gold) : null;
                        int worst = forget != null ? Forgettable(v) : -1;
                        if (worst >= 0) return FlowIntent.Of(p, IntentKind.Buy, forget.index, worst);
                        if (buy != null) return FlowIntent.Of(p, IntentKind.Buy, buy.index);
                        if (flask != null) return FlowIntent.Of(p, IntentKind.Buy, flask.index);
                        // Le Manchot, une fois les achats faits : le possédé y glisse parfois son lézard ; un robot qui a des pièces de côté
                        // tire le bras une à trois fois (une chance sur deux à chaque fois), et se méfie à moitié d'une queue qui dépasse du bac (le possédé, lui, sait ce qu'elle veut dire).
                        SlotV m = v.hotel.slot;
                        if (m != null && m.open)
                        {
                            if (m.canRig && rng.Next(3) == 0) return FlowIntent.Of(p, IntentKind.SlotRig);
                            if (SlotGambler && m.pullsLeft > 0 && v.gold >= m.stake && !(m.tail && v.possessed)) return FlowIntent.Of(p, IntentKind.SlotPull);
                            if (m.pullsLeft > 0 && m.pullsMax - m.pullsLeft < 3 && v.gold >= m.stake + 60 && (!m.tail || (!v.possessed && rng.Next(2) == 0)) && rng.Next(2) == 0)
                                return FlowIntent.Of(p, IntentKind.SlotPull);
                        }
                        return FlowIntent.Of(p, IntentKind.HotelReady);
                    }
                case FlowPhase.Tribunal:
                    {
                        if (v.tribunal.stage == 0) return v.tribunal.deposed ? null : Deposition(v, rng);
                        if (v.tribunal.myVote != -2) return null;
                        List<OptionV> ok = v.tribunal.candidates.Where(o => o.allowed).ToList();
                        if (v.clues)
                        {
                            int pick = Suspect(v, rng);
                            if (pick != -2) return FlowIntent.Of(p, IntentKind.Accuse, pick);
                        }
                        if (rng.Next(3) == 0) return FlowIntent.Of(p, IntentKind.Accuse, -1);
                        return FlowIntent.Of(p, IntentKind.Accuse, ok[rng.Next(ok.Count)].index);
                    }
                case FlowPhase.Trial:
                    {
                        TrialV t = v.trial;
                        if (!t.iAct || t.myPick != -2) return null;
                        if (t.id == "tronc")
                        {
                            // un loyal met sa part (2 pains s'il peut) ; le possédé boude une fois sur deux, et parfois achète le bon
                            int give = v.possessed ? (rng.Next(2) == 0 ? 0 : t.maxPick) : System.Math.Min(2, t.maxPick);
                            if (!v.possessed && rng.Next(6) == 0) give = System.Math.Max(0, give - 1);
                            return FlowIntent.Of(p, IntentKind.TrialAct, give);
                        }
                        if (t.tiles.Count == 2)
                        {
                            // un loyal pose un Pain s'il en a un ; le possédé pose une Cendre deux fois sur trois quand il a le choix
                            int pain = t.tiles.IndexOf(1), ash = t.tiles.IndexOf(0);
                            bool bad = v.possessed && rng.Next(3) != 0;
                            return FlowIntent.Of(p, IntentKind.TrialAct, bad ? (ash >= 0 ? ash : 0) : (pain >= 0 ? pain : 0));
                        }
                        if (t.id == "corde" && t.stage == 1)
                            return FlowIntent.Of(p, IntentKind.TrialAct, v.possessed ? rng.Next(2) : (rng.Next(8) == 0 ? 1 : 0));
                        return FlowIntent.Of(p, IntentKind.TrialAct, rng.Next(v.playerCount));
                    }
                case FlowPhase.Vigil:
                    {
                        VigilV g = v.vigil;
                        if (g.ready) return null;
                        List<int> others = Enumerable.Range(0, v.playerCount).Where(i => i != p).ToList();
                        if (v.possessed && g.tricksLeft > 0)
                        {
                            return FlowIntent.Of(p, IntentKind.VigilTrick, 2, others[rng.Next(others.Count)]);
                        }
                        if (others.Count >= 2)
                        {
                            int a = others[rng.Next(others.Count)], b = others.Where(i => i != a).ElementAt(rng.Next(others.Count - 1));
                            if (!v.possessed && g.flairsLeft > 0 && !g.flairSelf)
                            {
                                // le Flair va là où mes fiches hésitent encore
                                List<int> open = others.OrderByDescending(c => Score(v, c, false)).Take(2).ToList();
                                bool asked = v.fiches.Any(f => f.kind == 1 && ((f.a == open[0] && f.b == open[1]) || (f.a == open[1] && f.b == open[0]))) || g.asks.Any(q => q.kind == 1);
                                return asked ? FlowIntent.Of(p, IntentKind.VigilAsk, 1, a, b) : FlowIntent.Of(p, IntentKind.VigilAsk, 1, open[0], open[1]);
                            }
                            if (g.flairsLeft > 0 && g.flairSelf && !v.possessed) return FlowIntent.Of(p, IntentKind.VigilAsk, 1, p, a);
                        }
                        if (g.peseesLeft > 0 && v.reports.Count > 0) return FlowIntent.Of(p, IntentKind.VigilAsk, 0, v.reports[rng.Next(v.reports.Count)].number);
                        return FlowIntent.Of(p, IntentKind.VigilReady);
                    }
                case FlowPhase.Council: return Council(v, rng);
            }
            return null;
        }

        // ---------- Le Conseil : ce qu'un robot y fait ----------

        private static int CardRank(CardV c)
        {
            switch (c.rarity)
            {
                case "atout": case "mythique": return 5;
                case "legendaire": return 4;
                case "rare": return 3;
                case "peucommune": return 2;
                case "commune": return 1;
                default: return 0;
            }
        }

        /// Un loyal élit et récompense celui que son carnet innocente le plus, épingle et dépouille celui qu'il accuse nettement.
        /// Le possédé vote au hasard, piège un Atout une fois sur deux, et, Chef, prend la meilleure carte d'un loyal pour la donner à un autre.
        private static FlowIntent Council(FlowView v, Rng rng)
        {
            CouncilV c = v.council;
            int p = v.player;
            List<int> others = Enumerable.Range(0, v.playerCount).Where(i => i != p).ToList();
            switch (c.stage)
            {
                case 0: return c.myVote == -2 ? FlowIntent.Of(p, IntentKind.Council, 0) : null;
                case 1:
                case 2:
                    {
                        if (c.stage == 2 && v.possessed && c.canTrap && c.trapped < 0 && c.myVote == -2 && c.atoutIndex >= 0 && rng.Next(2) == 0)
                            return FlowIntent.Of(p, IntentKind.CouncilTrap, c.atoutIndex);
                        if (c.myVote != -2) return null;
                        List<int> ok = c.candidates.Where(o => o.allowed && o.index >= 0).Select(o => o.index).ToList();
                        if (ok.Count == 0) return null;
                        if (v.possessed) return FlowIntent.Of(p, IntentKind.Council, ok[rng.Next(ok.Count)]);
                        // le moins suspect d'abord ; à soupçon égal, celui qui a le plus frappé
                        int pick = ok.OrderBy(i => Score(v, i, false)).ThenByDescending(i => c.rows.Where(r => r.player == i).Select(r => r.damage + r.help).FirstOrDefault()).ThenBy(i => (i + p + c.number) % v.playerCount).First();
                        return FlowIntent.Of(p, IntentKind.Council, pick);
                    }
                case 3:
                    {
                        if (!c.iAct) return null;
                        if (others.Count < 2) return FlowIntent.Of(p, IntentKind.Council, -1);
                        int from, to;
                        if (v.possessed)
                        {
                            if (rng.Next(3) == 0) return FlowIntent.Of(p, IntentKind.Council, -1);
                            from = others[rng.Next(others.Count)];
                            to = others.Where(i => i != from).ElementAt(rng.Next(others.Count - 1));
                        }
                        else
                        {
                            var ranked = others.Select(i => new { i, s = Score(v, i, false) }).OrderByDescending(x => x.s).ThenBy(x => x.i).ToList();
                            if (ranked[0].s < 3 || ranked[0].s - ranked[1].s < 1.5) return FlowIntent.Of(p, IntentKind.Council, -1);
                            from = ranked[0].i; to = ranked[ranked.Count - 1].i;
                        }
                        DeckV deck = c.decks.FirstOrDefault(d => d.player == from);
                        CardV best = deck == null ? null : deck.cards.Where(x => x.takeable).OrderByDescending(CardRank).ThenByDescending(x => x.up ? 1 : 0).FirstOrDefault();
                        if (best == null || CardRank(best) == 0) return FlowIntent.Of(p, IntentKind.Council, -1);
                        return FlowIntent.Of(p, IntentKind.Council, from, best.index, to);
                    }
                default:
                    return c.myVote != -2 ? null : FlowIntent.Of(p, IntentKind.Council, PinWanted(v));
            }
        }

        // ---------- Les indices : ce qu'un robot en fait ----------

        /// BotsPlant = false : le possédé robot ne se sert pas de sa fausse piste (pour mesurer ce qu'elle change).
        public static bool BotsPlant = true;

        /// La fausse piste du possédé : une par étage, remise par la Taupe. Sans tirage : le hasard du robot ne doit pas dépendre de l'enquête.
        public static FlowIntent PlantLie(FlowView v)
        {
            if (!BotsPlant || !v.clues || !v.possessed || v.playerCount < 3 || v.plantsLeft <= 0 || v.plantTarget >= 0) return null;
            return FlowIntent.Of(v.player, IntentKind.Plant, (v.player + 1 + v.reports.Count % (v.playerCount - 1)) % v.playerCount);
        }

        /// BotsShowFiches = false : les robots ne montrent aucune fiche (pour mesurer ce que la fiche piégée change).
        public static bool BotsShowFiches = true;
        /// BotsTrapFiches = false : le robot possédé ne montre rien (les loyaux montrent toujours leurs vraies pistes).
        public static bool BotsTrapFiches = true;

        /// Montrer une fiche dès qu'on en a le droit : un loyal, sa piste la plus sûre (reçue de la Taupe après un combat) ; le possédé, la
        /// version piégée de sa dernière piste. Sans tirage : le hasard du robot ne doit pas dépendre de l'enquête.
        public static FlowIntent ShowFiche(FlowView v, int turn)
        {
            int p = v.player;
            if (!BotsShowFiches || !v.clues || v.playerCount < 3) return null;
            SeatV me = v.seats.FirstOrDefault(x => x.player == p);
            if (me == null || me.shares <= 0) return null;
            int to = (p + 1 + System.Math.Abs(turn) % (v.playerCount - 1)) % v.playerCount;
            if (to == p) to = (to + 1) % v.playerCount;
            // jamais deux fois la même fiche au même joueur : la plus récente d'abord, au premier voisin qui ne l'a pas encore lue
            List<int> order = Enumerable.Range(0, v.playerCount).Select(k => (to + k) % v.playerCount).Where(t => t != p).ToList();
            if (v.possessed)
            {
                if (!BotsTrapFiches) return null;
                foreach (FicheV trap in Enumerable.Reverse(v.fiches).Where(f => f.kind == 3 && f.trap != ""))
                    foreach (int t in order)
                        if (!trap.trapShownTo.Contains(t)) return FlowIntent.Of(p, IntentKind.Share, trap.index, t, ArcanaGame.ShareTrapped);
                return null;
            }
            foreach (FicheV sure in Enumerable.Reverse(v.fiches).Where(f => f.kind == 3 && !f.nightly && f.from < 0))
                foreach (int t in order)
                    if (!sure.shownTo.Contains(t)) return FlowIntent.Of(p, IntentKind.Share, sure.index, t);
            return null;
        }

        /// Ce qu'un robot lit dans une piste, comme un joueur : la piste dit le fait (« pas celui qui a joué le plus de cartes »),
        /// le procès-verbal du combat dit qui c'est. Rend les joueurs écartés ; vide si le procès-verbal n'est plus là ou ne tranche pas.
        public static List<int> Reads(FlowView v, FicheV f)
        {
            var none = new List<int>();
            if (v == null || f == null || f.kind != 3) return none;
            FightReportV r = v.reports.FirstOrDefault(x => x.number == f.answer);
            int n = r == null ? 0 : r.rows.Count;
            if (n < 3) return none;
            int[] val = new int[n];
            foreach (FightRowV row in r.rows)
            {
                if (row.player < 0 || row.player >= n) return none;
                val[row.player] = f.a == 0 ? row.damage : f.a == 1 ? row.help : f.a == 2 ? row.hpLost : f.a == 3 ? row.cards : f.a == 4 ? row.energyLeft : f.a == 5 ? row.heldUp : f.a == 6 ? row.cover : row.jailBreak;
            }
            List<int> o = Enumerable.Range(0, n).OrderByDescending(i => val[i]).ToList();
            switch (f.b)
            {
                case 0: return val[o[0]] > val[o[1]] ? new List<int> { o[0] } : none;
                case 1: return val[o[n - 1]] < val[o[n - 2]] ? new List<int> { o[n - 1] } : none;
                case 2: return n >= 4 && val[o[1]] > val[o[2]] ? o.Skip(2).OrderBy(i => i).ToList() : none;
                case 3: return n >= 4 && val[o[n - 2]] < val[o[n - 3]] ? o.Take(n - 2).OrderBy(i => i).ToList() : none;
            }
            return none;
        }

        /// Ce que dit une fiche si « c » est le possédé : positif, elle l'accuse ; négatif, elle l'innocente.
        private static double Weigh(FlowView v, FicheV f, int c)
        {
            bool inPair = f.a == c || f.b == c;
            switch (f.kind)
            {
                case 3: { List<int> read = Reads(v, f); return read.Count == 0 ? 0 : read.Contains(c) ? -3 : 1; }
                case 1: return f.answer == 1 ? (inPair ? 2 : -3) : (inPair ? -3 : 1.5);
                case 0: return f.answer == 2 || !inPair ? 0 : ((f.answer == 0 ? f.a : f.b) == c ? 1 : -1);
                default: return f.a == c && f.answer == 0 ? 1 : 0;
            }
        }

        /// Mes fiches comptent double : je sais qu'elles sont vraies (sauf retouche). Celles des autres comptent simple,
        /// et celle du suspect lui-même ne compte pas : s'il est possédé, il l'a écrite.
        private static double Score(FlowView v, int c, bool withDepositions)
        {
            double s = 0;
            // une piste d'après combat est presque sûre (le possédé en échange une par étage) ; une fiche de la nuit a pu être retouchée
            foreach (FicheV f in v.fiches)
            {
                // une fiche montrée par le suspect lui-même ne compte pas : s'il est possédé, elle est peut-être piégée ; montrée par un autre, elle pèse moins qu'une des miennes
                if (f.from == c) continue;
                s += (f.nightly ? 1 : f.from >= 0 ? 1.5 : 2.5) * Weigh(v, f, c);
            }
            if (withDepositions)
                foreach (DepositionV d in v.tribunal.depositions)
                {
                    if (d.nothing || d.player == v.player || d.player == c) continue;
                    s += Weigh(v, d.fiche, c);
                }
            if (v.register.known && v.register.cleanest == c) s -= 0.5;
            return s;
        }

        /// Sur la grande carte, les vraies pistes laissent toujours deux suspects (ArcanaGame.DoubtLine). Si l'une m'écarte et qu'il ne reste qu'un autre nom,
        /// c'est qu'une piste ment : celui qu'elle désigne est sans doute l'innocent. Le possédé est alors plutôt celui qu'une seule piste écarte, quand les
        /// autres en ont plusieurs pour eux. Rend son siège, -1 si rien ne le distingue, -2 si aucune piste ne semble mentir.
        private static int LiarClue(FlowView v, List<int> others)
        {
            if (!v.grid.on) return -2;
            var clues = v.fiches.Concat(v.publicPistes).Concat(v.tribunal.depositions.Where(d => !d.nothing && d.player != v.player).Select(d => d.fiche)).Where(f => f.kind == 3)
                .GroupBy(f => (f.answer, f.a, f.b)).Select(x => Reads(v, x.First())).ToList();   // la même piste, montrée deux fois, ne compte qu'une fois
            int Times(int c) => clues.Count(r => r.Contains(c));
            List<int> cleared = others.Where(c => Times(c) > 0).OrderBy(Times).ToList();
            if (Times(v.player) == 0 || others.Count - cleared.Count > 1 || cleared.Count == 0) return -2;
            return cleared.Count == 1 || Times(cleared[0]) < Times(cleared[1]) ? cleared[0] : -1;
        }

        /// L'épingle d'un robot : un loyal épingle celui que son carnet désigne nettement ; le possédé suit la meute, ou épingle son voisin.
        private static int PinWanted(FlowView v)
        {
            int p = v.player;
            List<int> others = Enumerable.Range(0, v.playerCount).Where(i => i != p).ToList();
            if (v.possessed)
            {
                SeatV hot = v.seats.Where(x => x.player != p && x.pinnedBy > 0).OrderByDescending(x => x.pinnedBy).ThenBy(x => x.player).FirstOrDefault();
                return hot != null ? hot.player : v.fiches.Count == 0 && v.reports.Count < 2 ? -1 : others[(p + v.night) % others.Count];
            }
            var ranked = others.Select(c => new { c, s = Score(v, c, false) }).OrderByDescending(x => x.s).ThenBy(x => x.c).ToList();
            return ranked[0].s >= 3 && ranked[0].s - ranked[1].s >= 1.5 ? ranked[0].c : -1;
        }

        /// Le nom à écrire au tribunal, -1 pour s'abstenir, -2 si le robot n'a rien pour décider.
        private static int Suspect(FlowView v, Rng rng)
        {
            int p = v.player;
            List<int> others = Enumerable.Range(0, v.playerCount).Where(i => i != p).ToList();
            bool any = v.fiches.Count > 0 || v.tribunal.depositions.Any(d => !d.nothing);
            if (!any) return -2;
            if (v.possessed)
            {
                // il suit la meute : le loyal que les dépositions accusent le plus
                var heat = others.Select(c => new { c, s = v.tribunal.depositions.Where(d => !d.nothing && d.player != c).Sum(d => Weigh(v, d.fiche, c)) + rng.Next(100) / 200.0 }).OrderByDescending(x => x.s).First();
                return heat.c;
            }
            int liar = LiarClue(v, others);
            if (liar > -2) return liar;
            var ranked = others.Select(c => new { c, s = Score(v, c, true) }).OrderByDescending(x => x.s).ToList();
            if (ranked[0].s >= 3 && ranked[0].s - ranked[1].s >= 1.5) return ranked[0].c;
            return -1;
        }

        private static FlowIntent Deposition(FlowView v, Rng rng)
        {
            int p = v.player;
            List<int> others = Enumerable.Range(0, v.playerCount).Where(i => i != p).ToList();
            if (v.possessed)
            {
                // une fausse piste qui l'écarte lui-même, quand un procès-verbal le permet : il a été seul en tête ou seul en queue d'une mesure
                if (rng.Next(2) == 0)
                    foreach (FightReportV r in Enumerable.Reverse(v.reports))
                        for (int stat = 0; stat < 5; stat++)
                        {
                            List<int> vals = r.rows.OrderBy(x => x.player).Select(x => stat == 0 ? x.damage : stat == 1 ? x.help : stat == 2 ? x.hpLost : stat == 3 ? x.cards : x.energyLeft).ToList();
                            // la règle (PisteCleared) lit une ligne par joueur, sièges 0 à N-1, et seulement à trois ou plus : sinon la piste était refusée sans fin
                            if (v.playerCount < 3 || vals.Count != v.playerCount || r.rows.Select(x => x.player).Distinct().Count() != v.playerCount || r.rows.Any(x => x.player < 0 || x.player >= v.playerCount)) continue;
                            if (vals.Where((x, i) => i != p).All(x => x < vals[p])) return new FlowIntent { player = p, kind = (int)IntentKind.Depose, a = -2, pts = new[] { 3, stat, 0, r.number } };
                            if (vals.Where((x, i) => i != p).All(x => x > vals[p])) return new FlowIntent { player = p, kind = (int)IntentKind.Depose, a = -2, pts = new[] { 3, stat, 1, r.number } };
                        }
                // une fausse fiche : un Flair qui met deux loyaux dans le même sac (à trois : une Pesée)
                if (others.Count >= 2 && rng.Next(4) != 0)
                {
                    int a = others[rng.Next(others.Count)], b = others.Where(i => i != a).ElementAt(rng.Next(others.Count - 1));
                    return new FlowIntent { player = p, kind = (int)IntentKind.Depose, a = -2, pts = new[] { v.playerCount > 3 ? 1 : 0, a, b, v.playerCount > 3 ? 1 : rng.Next(2) } };
                }
                return FlowIntent.Of(p, IntentKind.Depose, -1);
            }
            // un loyal montre sa fiche la plus parlante : un Flair d'abord, puis le plus récent
            FicheV best = v.fiches.OrderByDescending(f => (f.kind == 1 ? 100 : f.kind == 3 ? 80 + f.answer : f.kind == 2 && f.answer == 0 ? 50 : 0) + f.night).FirstOrDefault();
            return FlowIntent.Of(p, IntentKind.Depose, best == null ? -1 : best.index);
        }

        private static int Rank(CardV c) => c.rarity == "legendaire" ? 3 : c.rarity == "rare" ? 2 : 1;

        /// Les fioles : on les garde pour quand ça chauffe (un héros sous la moitié de ses PV, le combat final),
        /// et on n'en laisse pas dormir quand les poches sont pleines. Le possédé, lui, « aide » un allié avec une fiole louche.
        private static FlowIntent Fiole(FlowView v, CombatV c, HeroV me, List<HeroV> alive, List<FoeV> foes)
        {
            if (me.fioles.Count == 0 || alive.Count == 0) return null;
            int p = v.player;
            HeroV weak = alive.OrderBy(h => h.hp * 100 / System.Math.Max(1, h.maxHp)).First();
            bool hot = weak.hp * 2 < weak.maxHp || c.final;
            bool full = c.round == 1 && me.fioles.Count >= 3;
            foreach (FioleV f in me.fioles)
            {
                if (!f.usable) continue;
                if (v.possessed)
                {
                    HeroV other = alive.FirstOrDefault(h => h.id != me.id);
                    if (f.louche && f.aim == 2 && other != null) return FlowIntent.Of(p, IntentKind.UseFiole, f.slot, other.id);
                    if (!hot) continue;
                }
                if (!hot && !(full && !f.rare)) continue;
                if (f.louche && !v.possessed && f.aim == 2 && weak.hp * 3 < weak.maxHp) continue; // pas de fiole à double tranchant sur un mourant
                if (f.aim == 1) return FlowIntent.Of(p, IntentKind.UseFiole, f.slot, foes.OrderBy(x => x.hp).First().id);
                if (f.aim == 2) return FlowIntent.Of(p, IntentKind.UseFiole, f.slot, f.louche ? me.id : weak.id);
                return FlowIntent.Of(p, IntentKind.UseFiole, f.slot, -1);
            }
            return null;
        }

        private static FlowIntent Fight(FlowView v, Rng rng)
        {
            CombatV c = v.combat;
            int p = v.player;
            List<HeroV> alive = c.heroes.Where(h => h.alive).ToList();
            if (c.iAmBoss)
            {
                if (!c.announcing) return null;
                foreach (CardV b in c.bossHand.OrderByDescending(x => x.cost))
                {
                    if (!b.playable) continue;
                    if (b.aim == 0) return FlowIntent.Of(p, IntentKind.BossPlay, b.index, -1, 0);
                    if (alive.Count == 0) continue;
                    HeroV t = alive.OrderBy(h => h.hp + h.armor).First();
                    return FlowIntent.Of(p, IntentKind.BossPlay, b.index, t.id, 0);
                }
                return FlowIntent.Of(p, IntentKind.BossCommit);
            }
            if (c.announcing) return null;
            HeroV me = c.heroes.FirstOrDefault(h => h.id == c.myHero);
            if (me == null || !me.alive || me.ended) return null;
            // Enfermé par l'Index : attendre que les autres le libèrent ou finissent (leur fin de tour clôt aussi le sien)
            if (me.jailed > 0 && c.heroes.Any(h => h.id != me.id && h.alive && !h.ended && h.jailed == 0)) return null;
            // Garde-fou : certaines cartes se recopient sans fin (copie d'une copie à 0). Un robot s'arrête à douze cartes par tour.
            if (me.played >= 12) return FlowIntent.Of(p, IntentKind.EndTurn);
            List<FoeV> foes = c.foes.Where(f => f.alive).ToList();
            if (foes.Count == 0) return null;

            if (v.possessed && c.voices > 0 && rng.Next(5) == 0)
                return FlowIntent.Of(p, IntentKind.UseVoice, 0, foes[rng.Next(foes.Count)].id);

            FlowIntent fiole = Fiole(v, c, me, alive, foes);
            if (fiole != null) return fiole;

            bool taunt = alive.Any(h => h.taunt);
            int incoming = 0;
            foreach (FoeV f in foes)
                foreach (IntentV it in f.intents)
                {
                    if (it.kind == "attaque_tous") incoming += it.value * it.hits;
                    else if (it.kind == "attaque" && (taunt ? me.taunt : it.target == me.id)) incoming += it.value * it.hits;
                    else if (it.kind == "inconnu") incoming += 3;
                }
            int need = incoming - me.armor;

            CardV best = null; double bs = 0.5; int bt = -1;
            foreach (CardV card in c.hand)
            {
                if (!card.playable || card.kind == "malediction") continue;
                if (card.louche && !v.possessed) continue;
                int target = -1;
                if (card.aim == 1) target = foes.OrderBy(f => f.hp + f.armor).First().id;
                // un héros derrière sa porte (ou de l'autre côté de l'écluse) ne reçoit rien de ses alliés : le viser était refusé sans fin
                else if (card.aim == 2) target = alive.Where(h => h.id == me.id || !h.sealedOff).OrderBy(h => h.hp * 100 / System.Math.Max(1, h.maxHp)).First().id;
                else if (card.aim == 3)
                {
                    HeroV o = alive.Where(h => h.id != me.id && !h.sealedOff).OrderBy(h => h.hp).FirstOrDefault();
                    if (o == null) continue;
                    target = o.id;
                }
                double s;
                if (card.kind == "attaque") s = 5 + card.cost * 1.5;
                else if (card.kind == "parade") s = need > 0 ? 8 + card.cost : 1.5;
                else s = c.round <= 2 ? 7 : 3;
                if (card.louche) s += 3;
                s += rng.Next(100) / 200.0;
                if (s > bs) { bs = s; best = card; bt = target; }
            }
            if (best == null) return FlowIntent.Of(p, IntentKind.EndTurn);
            return FlowIntent.Of(p, IntentKind.PlayCard, best.index, bt);
        }
    }
}
