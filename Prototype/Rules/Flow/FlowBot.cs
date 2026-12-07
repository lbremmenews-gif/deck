using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Flow
{
    /// Un robot simple qui joue un siège à partir de ce que ce siège voit (FlowView), et de rien d'autre.
    /// Sert à remplir les sièges vides, à remplacer un joueur absent, et aux tests de bout en bout.
    public static class FlowBot
    {
        /// Le prochain geste de ce siège, ou null s'il n'a rien à faire pour l'instant.
        public static FlowIntent Act(FlowView v, Rng rng)
        {
            int p = v.player;
            switch ((FlowPhase)v.phase)
            {
                case FlowPhase.Map:
                    {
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
                case FlowPhase.Reward:
                    {
                        if (v.reward.done) return null;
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
                        return best < 0 ? FlowIntent.Of(p, IntentKind.SkipReward) : FlowIntent.Of(p, IntentKind.TakeReward, best);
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
                        if (e.canExtra && rng.Next(2) == 0) return FlowIntent.Of(p, IntentKind.ExtraBallot);
                        if (e.myVote != -2) return null;
                        List<OptionV> ok = e.options.Where(o => o.allowed).ToList();
                        if (ok.Count == 0) return null;
                        // Le Fez : chacun se sait de son camp, donc chacun le veut pour lui (même geste dans les deux camps : rien ne se lit)
                        if (e.id == "fez" && ok.Any(o => o.index == p)) return FlowIntent.Of(p, IntentKind.VoteEvent, p);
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
                        if (v.hotel.action < 0)
                        {
                            CardV up = v.deck.FirstOrDefault(c => c.upgradable && c.rarity != "depart") ?? v.deck.FirstOrDefault(c => c.upgradable);
                            if (up != null) return FlowIntent.Of(p, IntentKind.HotelAction, 1, up.index);
                        }
                        ShopItemV buy = v.hotel.shop.FirstOrDefault(x => !x.sold && x.kind == "carte" && x.price <= v.gold && x.card.louche == v.possessed)
                            ?? v.hotel.shop.FirstOrDefault(x => !x.sold && x.kind == "carte" && x.price <= v.gold && !x.card.louche);
                        if (buy != null) return FlowIntent.Of(p, IntentKind.Buy, buy.index);
                        return FlowIntent.Of(p, IntentKind.HotelReady);
                    }
                case FlowPhase.Tribunal:
                    {
                        if (v.tribunal.myVote != -2) return null;
                        if (rng.Next(3) == 0) return FlowIntent.Of(p, IntentKind.Accuse, -1);
                        List<OptionV> ok = v.tribunal.candidates.Where(o => o.allowed).ToList();
                        return FlowIntent.Of(p, IntentKind.Accuse, ok[rng.Next(ok.Count)].index);
                    }
            }
            return null;
        }

        private static int Rank(CardV c) => c.rarity == "legendaire" ? 3 : c.rarity == "rare" ? 2 : 1;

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
            // Garde-fou : certaines cartes se recopient sans fin (copie d'une copie à 0). Un robot s'arrête à douze cartes par tour.
            if (me.played >= 12) return FlowIntent.Of(p, IntentKind.EndTurn);
            List<FoeV> foes = c.foes.Where(f => f.alive).ToList();
            if (foes.Count == 0) return null;

            if (v.possessed && c.voices > 0 && rng.Next(5) == 0)
                return FlowIntent.Of(p, IntentKind.UseVoice, 0, foes[rng.Next(foes.Count)].id);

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
                else if (card.aim == 2) target = alive.OrderBy(h => h.hp * 100 / System.Math.Max(1, h.maxHp)).First().id;
                else if (card.aim == 3)
                {
                    HeroV o = alive.Where(h => h.id != me.id).OrderBy(h => h.hp).FirstOrDefault();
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
