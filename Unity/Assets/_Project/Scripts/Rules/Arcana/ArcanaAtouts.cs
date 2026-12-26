using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Arcana
{
    // LES ATOUTS (demande de Loïc du 8 décembre : « des cartes spéciales qui n'appartiennent à aucune des 4 classes,
    // très originales, qui changent beaucoup le gameplay »).
    // Un Atout n'est jamais proposé en souvenir : la table le donne par vote, au Conseil de fin de chapitre.
    // Chacun parle de la table entière (qui encaisse, qui reçoit, qui joue en dernier) : ce sont des cartes à disputes.
    // Le possédé peut en piéger un au Conseil (CardInst.Trapped) : la première fois qu'on le joue, il ne fait pas son effet
    // et chaque héros perd Balance.TrapHpLoss PV.

    public static partial class ArcanaContent
    {
        public const string AtoutClass = "atout";

        public static void Atouts(ArcanaCatalog c)
        {
            const string K = AtoutClass;
            const Rarity T = Rarity.Atout;
            ArcanaCard d;

            d = Card(c, K, T, "atout", "atout_braise", "La Braise", 0, A, Aim.Other,
                "{0} dégâts à TOUS les anges, puis elle passe à l'allié choisi. Chacun peut la jouer une fois par tour. En fin de tour, celui qui la tient perd 7 PV.",
                Dmg(7, 1, Sel.AllEnemies), F(Op.PassTo));
            d.EndTurnHpLoss = 7; d.Accord = true;
            d.Scene = "Une braise rouge passe de patte en patte : le rat la lance, le crapaud la rattrape du bout de la langue.";

            d = Card(c, K, T, "atout", "oeil_taupe", "L'Œil de la Taupe", 0, P, Aim.Ally,
                "Jusqu'à la fin du combat, toute la table voit la main du héros choisi. Pioche {1}. Mue.",
                F(Op.Reveal), Draw(1));
            d.Exhaust = true; d.UpCost = false;
            d.Scene = "La Taupe, lunettes noires, soulève du bout de la canne les cartes qu'un héros tenait contre lui.";

            d = Card(c, K, T, "atout", "signal", "Le Signal", 2, A, Aim.Enemy,
                "Pose sur un ange {0} de chacune des quatre Marques : Entaille, Brûlure, Aveu et Gage. Mue.",
                F(Op.Signal, 4));
            d.Exhaust = true; d.Accord = true; d.UpCost = true;   // amélioré : 1 énergie de moins (le chiffre des Marques ne bouge pas)
            d.Scene = "Les quatre bêtes lèvent la patte en même temps vers le même ange.";

            d = Card(c, K, T, "atout", "atout_transfusion", "La Transfusion", 0, P, Aim.Other,
                "Perds 8 PV. L'allié choisi en récupère {1}.",
                new Fx { Op = Op.LoseHp, Amount = 8, Sel = Sel.Self, NoUp = true }, new Fx { Op = Op.Heal, Amount = 16, Sel = Sel.Target });
            d.Accord = true;
            d.Scene = "Deux bêtes reliées par un tuyau d'encre rouge ; l'une pâlit, l'autre se redresse.";

            d = Card(c, K, T, "atout", "bouc", "Le Bouc émissaire", 1, P, Aim.Other,
                "L'allié choisi gagne {0} Armure. Ce tour, il encaisse tous les coups des anges à la place de toute la table.",
                Arm(14, Sel.Target), F(Op.TauntAlly));
            d.Accord = true;
            d.Scene = "Trois bêtes montrent la quatrième du doigt ; elle porte des cornes de bouc en carton.";

            d = Card(c, K, T, "atout", "pot_commun", "Le Pot commun", 2, P, Aim.None,
                "Tous les héros montent à l'Armure de celui qui en a le plus.",
                F(Op.ShareArmor));
            d.Accord = true;
            d.Scene = "Une seule grande carapace, et les quatre bêtes serrées dessous.";

            d = Card(c, K, T, "atout", "vases", "Les Vases communicants", 1, P, Aim.Other,
                "Échange tes PV avec ceux de l'allié choisi. Mue.",
                F(Op.SwapHp));
            d.Exhaust = true; d.Accord = true; d.UpKeep = true; d.UpCost = false;   // amélioré : il ne se Mue plus
            d.Scene = "Deux bocaux reliés par un tube ; l'encre de l'un coule dans l'autre.";

            d = Card(c, K, T, "atout", "banquet", "Le Banquet", 2, P, Aim.None,
                "Chaque héros pioche 2 cartes et gagne 1 énergie. Mue.",
                new Fx { Op = Op.Draw, Amount = 2, Sel = Sel.AllHeroes, NoUp = true }, new Fx { Op = Op.Energy, Amount = 1, Sel = Sel.AllHeroes, NoUp = true });
            d.Exhaust = true; d.Accord = true;
            d.Scene = "Les quatre bêtes attablées sur le dos du gardien tombé, serviette au cou.";

            d = Card(c, K, T, "atout", "coup_de_theatre", "Coup de théâtre", 1, P, Aim.None,
                "Chaque héros défausse toute sa main et pioche autant de cartes. Mue.",
                F(Op.Mulligan));
            d.Exhaust = true; d.Accord = true; d.UpKeep = true; d.UpCost = false;   // amélioré : il ne se Mue plus
            d.Scene = "Un rideau rouge tombe d'un coup sur les quatre bêtes ; leurs cartes volent.";

            d = Card(c, K, T, "atout", "temps_mort", "Temps mort", 3, P, Aim.None,
                "Ce tour, aucun ange n'agit. Un gardien, lui, est seulement Affaibli. Mue.",
                F(Op.StunAll));
            d.Exhaust = true; d.Accord = true;
            d.Scene = "Une patte arrête le balancier d'une pendule ; derrière, les anges restent figés en l'air.";

            d = Card(c, K, T, "atout", "tribut", "Le Tribut", 0, P, Aim.None,
                "Chaque AUTRE héros perd 4 PV. Gagne 2 énergie et pioche {2} cartes.",
                new Fx { Op = Op.LoseHp, Amount = 4, Sel = Sel.OtherHeroes, NoUp = true }, new Fx { Op = Op.Energy, Amount = 2, Sel = Sel.Self, NoUp = true }, new Fx { Op = Op.Draw, Amount = 2, Sel = Sel.Self });
            d.UpCost = false;
            d.Scene = "Une bête assise sur un coussin, patte tendue ; les trois autres y déposent chacune une goutte d'encre rouge.";

            d = Card(c, K, T, "atout", "courte_paille", "La Courte Paille", 1, A, Aim.Enemy,
                "{0} dégâts. Un héros tiré au sort, toi compris, perd 8 PV.",
                Dmg(30), new Fx { Op = Op.LoseHp, Amount = 8, Sel = Sel.RandomHero, NoUp = true });
            d.Scene = "Quatre pailles dans une patte fermée ; une seule est courte, et personne ne veut tirer.";

            d = Card(c, K, T, "atout", "unisson", "L'Unisson", 1, A, Aim.Enemy,
                "{0} dégâts, +3 par carte que toute la table a jouée ce tour.",
                DmgS(4, Scale.TablePlayed, 3));
            d.Accord = true;
            d.Scene = "Les quatre bêtes frappent le même ange au même instant, chacune avec son arme.";

            d = Card(c, K, T, "atout", "a_toi", "À toi de jouer", 0, P, Aim.Other,
                "Donne toute ton énergie à l'allié choisi. Il pioche {1}.",
                F(Op.GiveEnergy), new Fx { Op = Op.Draw, Amount = 1, Sel = Sel.Target });
            d.Accord = true; d.UpCost = false;
            d.Scene = "Une bête pousse devant elle une autre bête, surprise, vers le devant de la scène.";

            foreach (ArcanaCard a in c.Cards.Values.Where(x => x.Rarity == T)) c.Atouts.Add(a.Id);
        }
    }

    public sealed partial class ArcanaCombat
    {
        /// La Braise : chacun ne peut la jouer qu'une fois par tour.
        public bool AtoutBlocked(HeroUnit h, CardInst c) =>
            c.Def.Effects.Any(f => f.Op == Op.PassTo) && PlayedThisRound.Any(p => p.Key == h.Id && p.Value == c);

        /// Un Atout piégé au Conseil : il ne fait pas son effet cette fois-ci, chaque héros debout perd des PV (jamais le dernier), et la carte redevient saine.
        private void SpringTrap(HeroUnit h, CardInst c)
        {
            c.Trapped = false;
            TrapsSprung++;
            Emit(AEvent.Cursed, actor: h.Id, card: c.Def.Id, amount: B.TrapHpLoss, vfx: "atout_piege",
                text: "La carte « " + c.Def.Name + " » était piégée : elle ne fait rien, et chaque héros perd " + B.TrapHpLoss + " PV. Elle est saine, maintenant.");
            foreach (HeroUnit t in AliveHeroes.ToList()) LoseHp(t, Math.Min(B.TrapHpLoss, t.Hp - 1), "le piège");
            h.Discard.Add(c);
        }

        /// Nombre d'Atouts piégés qui ont sauté pendant ce combat (public : toute la table l'a vu).
        public int TrapsSprung;

        private void ApplyAtout(HeroUnit h, CardInst c, Fx fx, FoeUnit tf, HeroUnit th, int n, ref int counted)
        {
            switch (fx.Op)
            {
                case Op.Reveal:
                    {
                        HeroUnit t = th ?? h;
                        t.Open = true;
                        Emit(AEvent.Buffed, actor: h.Id, target: t.Id, vfx: "oeil_taupe", text: "La Taupe regarde par-dessus l'épaule de " + t.Name + " : sa main se joue à découvert jusqu'à la fin du combat.");
                        break;
                    }
                case Op.TagAll:
                    if (tf == null || !tf.Alive) break;
                    foreach (Suit s in StandingSuits.ToList()) tf.Tagged[(int)s] = true;
                    Emit(AEvent.MarkApplied, actor: h.Id, target: tf.Id, amount: 0, vfx: "signal", text: h.Name + " donne le signal : " + tf.Name + " est marqué au nom de toute la table.");
                    CheckArcane(tf);
                    break;
                case Op.TauntAlly:
                    if (th == null || !th.Alive) break;
                    foreach (HeroUnit o in Heroes) o.Taunt = false;
                    th.Taunt = true;
                    Emit(AEvent.Taunting, actor: h.Id, target: th.Id, vfx: "bouc", text: h.Name + " désigne " + th.Name + " : ce tour, c'est lui qui encaisse tous les coups des anges.");
                    break;
                case Op.ShareArmor:
                    {
                        List<HeroUnit> all = AliveHeroes.ToList();
                        int max = all.Count > 0 ? all.Max(o => o.Armor) : 0;
                        foreach (HeroUnit o in all)
                            if (o.Armor < max) { int gain = max - o.Armor; GainArmor(o, gain, false, "pot_commun"); Cover(h, o, gain); }
                        break;
                    }
                case Op.SwapHp:
                    {
                        // tombé en posant la carte (la Vigie, un compte à payer) : un mort n'échange rien, sinon il se relevait à terre et son allié
                        // restait debout à 0 PV, et le tour ne finissait plus jamais
                        if (th == null || th == h || !th.Alive || !h.Alive) break;
                        int mine = h.Hp, his = th.Hp;
                        h.Hp = Math.Min(h.MaxHp, his); th.Hp = Math.Min(th.MaxHp, mine);
                        Emit(AEvent.Buffed, actor: h.Id, target: th.Id, vfx: "vases", text: h.Name + " et " + th.Name + " échangent leurs PV : " + h.Name + " en a " + h.Hp + ", " + th.Name + " en a " + th.Hp + ".");
                        break;
                    }
                case Op.Mulligan:
                    foreach (HeroUnit o in AliveHeroes.ToList())
                    {
                        List<CardInst> hand = o.Hand.Where(q => q != c).ToList();
                        int k = hand.Count;
                        foreach (CardInst p in hand) { if (!o.Hand.Contains(p)) continue; DiscardFromHand(o, p, null); if (Over) return; }
                        DrawCards(o, k);
                        counted += k;
                    }
                    Emit(AEvent.Buffed, actor: h.Id, vfx: "coup_de_theatre", text: "Coup de théâtre : chaque héros jette sa main et en pioche une autre.");
                    break;
                case Op.StunAll:
                    foreach (FoeUnit f in AliveFoes.ToList())
                    {
                        if (f.Def.Unstoppable) { f.Weak += B.ArcaneWeakTurns; Emit(AEvent.Weakened, actor: h.Id, target: f.Id, amount: B.ArcaneWeakTurns, vfx: "affaibli", text: f.Name + " ne s'arrête pas, mais il est Affaibli (" + f.Weak + ")."); }
                        else f.Stunned = true;
                    }
                    Emit(AEvent.Stunned, actor: h.Id, vfx: "temps_mort", text: "Temps mort : ce tour, aucun ange n'agit.");
                    break;
                case Op.GiveEnergy:
                    {
                        if (th == null || th == h || !th.Alive) break;
                        int e = h.Energy;
                        h.Energy = 0;
                        if (e <= 0) break;
                        if (th.Ended) th.EnergyNext += e; else th.Energy += e;
                        Emit(AEvent.Buffed, actor: h.Id, target: th.Id, amount: e, vfx: "energie", text: h.Name + " passe la main : " + th.Name + " gagne " + e + " énergie" + (th.Ended ? " au prochain tour." : "."));
                        break;
                    }
            }
        }
    }

    /// Ce que le joueur automatique pense d'un Atout (appelé par ArcanaBot.Score pour les effets qu'il ne connaît pas).
    public static class AtoutBot
    {
        private static int Incoming(ArcanaCombat k)
        {
            int n = Math.Max(1, k.AliveHeroes.Count());
            int total = 0;
            foreach (FoeUnit f in k.AliveFoes)
            {
                if (f.Stunned || f.Intent == null || !f.Intent.IsAttack) continue;
                int hit = k.HitValue(f, f.Intent.Amount) * f.Intent.Hits;
                total += f.Intent.Op == MoveOp.AttackAll ? hit * n : hit;
            }
            return total;
        }

        public static double Score(ArcanaCombat k, HeroUnit h, CardInst c, Fx fx, FoeUnit tf, HeroUnit th, int n, BotStyle st)
        {
            bool bad = st == BotStyle.Traitre;
            int heroes = k.AliveHeroes.Count();
            switch (fx.Op)
            {
                case Op.PassTo:
                    // un loyal la passe à un allié qui peut encore la jouer ; le possédé la colle à quelqu'un qui a fini son tour
                    if (th == null || !th.Alive) return -20;
                    bool stuck = th.Ended || k.PlayedThisRound.Any(p => p.Key == th.Id && p.Value == c);
                    return bad ? (stuck ? 9 : 1) : (stuck ? (th.Hp > 30 ? -3 : -14) : 5);
                case Op.Reveal: return bad ? -2 : k.Round <= 2 && th != null && th != h && !th.Open ? 4 : 1;
                case Op.TagAll:
                    if (tf == null || !tf.Alive || k.StandingSuits.Count() < 2) return -6;
                    return (bad ? -1 : 1) * (10 + Math.Min(tf.Hp, tf.MaxHp * (tf.Def.Unstoppable ? k.B.AssaultBossPercent : k.B.AssaultPercent) / 100) * 0.9 + heroes * 4);
                case Op.TauntAlly:
                    {
                        if (th == null || !th.Alive) return -20;
                        int load = Incoming(k) - th.Armor - 14;
                        if (bad) return load >= th.Hp ? 14 : load > 0 ? 6 : -2;
                        return load >= th.Hp ? -40 : load <= 0 ? 6 + Incoming(k) * 0.3 : -load * 0.8;
                    }
                case Op.ShareArmor:
                    {
                        int max = heroes > 0 ? k.AliveHeroes.Max(o => o.Armor) : 0;
                        double gain = k.AliveHeroes.Sum(o => Math.Min(max - o.Armor, Math.Max(0, Incoming(k) / Math.Max(1, heroes) - o.Armor)));
                        return bad ? -3 : gain * 1.1 - 4;
                    }
                case Op.SwapHp:
                    {
                        if (th == null || th == h || !th.Alive) return -20;
                        // utile quand celui qui va tomber prend les PV de celui qui tient
                        int diff = h.Hp - th.Hp;
                        if (bad) return diff < -15 ? 8 : -4;
                        bool saves = diff > 15 && th.Hp * 4 <= th.MaxHp && h.MaxHp >= th.MaxHp;
                        return saves ? 9 : -8;
                    }
                case Op.Mulligan:
                    {
                        double mine = h.Hand.Count(q => q != c && (q.Def.Unplayable || k.CostOf(h, q) > h.Energy)) * 2.2 - h.Hand.Count(q => q != c && !q.Def.Unplayable && k.CostOf(h, q) <= h.Energy) * 2.5;
                        int kept = k.Heroes.Where(o => o != h && o.Alive).Sum(o => o.Hand.Count(q => q.Retains || q.Kept > 0));
                        return bad ? 2 + kept * 3 : mine - kept * 4 + k.Heroes.Count(o => o != h && o.Alive && o.Ended) * 1.5;
                    }
                case Op.StunAll:
                    {
                        int inc = Incoming(k);
                        return bad ? -6 : inc >= 20 || k.AliveHeroes.Any(o => o.Hp * 3 <= o.MaxHp) ? 6 + inc * 0.45 : -4;
                    }
                case Op.GiveEnergy:
                    {
                        if (th == null || th == h || !th.Alive) return -20;
                        int e = h.Energy - k.CostOf(h, c);
                        if (bad) return th.Ended ? -1 : 0;
                        int rest = h.Hand.Count(q => q != c && !q.Def.Unplayable && k.CostOf(h, q) <= e);
                        return e <= 0 || th.Ended ? -6 : rest == 0 ? e * 3.5 : -3;
                    }
            }
            // les effets connus du robot, mais écrits ici pour une cible qu'il ne sait pas lire
            if (fx.Op == Op.LoseHp && fx.Sel == Sel.OtherHeroes)
                return bad ? 6 : -k.AliveHeroes.Where(o => o != h).Sum(o => o.Hp <= fx.Amount + 4 ? 30 : fx.Amount * (o.Hp * 3 <= o.MaxHp ? 1.6 : 0.7));
            if (fx.Op == Op.LoseHp && fx.Sel == Sel.RandomHero)
                return bad ? 3 : -(k.AliveHeroes.Any(o => o.Hp <= fx.Amount + 2) ? 25 : fx.Amount * 0.6);
            return 0;
        }
    }
}
