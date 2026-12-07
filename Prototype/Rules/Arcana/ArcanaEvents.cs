using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Arcana
{
    public enum EvOp
    {
        Nothing, HealAll, LoseHpAll, MaxHpAll, UpgradeAll, CurseAll, GoldAll, Dime,
        /// Sur le joueur désigné :
        HealOne, LoseHpOne, GoldOne, Anoint, Hammer, Search,
        /// Sur tous sauf le désigné :
        UpgradeOthers, HealOthers,
        /// La confiance : si le désigné est le possédé, les anges du prochain combat sont renforcés.
        /// La table lira seulement « Quelqu'un a payé la Dîme », comme pour un achat ordinaire du possédé :
        /// rien ne dit que cela vient de ce vote.
        Trust,
        /// « Le Fez » : le désigné porte le fez jusqu'au combat final. Rien ne se passe sur le moment, quel que soit son camp.
        Fez
    }

    public sealed class EvFx
    {
        public EvOp Op;
        public int Amount;
        public string CardId;
    }

    public sealed class VoteOption
    {
        public string Label;
        public string Text;
        public string Result;
        public List<EvFx> Effects = new List<EvFx>();
    }

    /// Ce que le porteur du Marteau peut infliger à celui qu'il soupçonne.
    public enum SanctionKind
    {
        /// La cible perd la moitié de son argent (et, si c'est le possédé, 1 Dîme, en secret).
        Saisie,
        /// La cible perd un souvenir au hasard (une carte gagnée ; à défaut, rien).
        Confiscation,
        /// La cible commence le prochain combat avec 1 énergie de moins (et, si c'est le possédé, 1 Voix de moins).
        Baillon
    }

    /// Un événement du chemin où la table vote.
    /// Vocal : le micro s'ouvre pour tout le monde pendant DiscussSeconds, puis on vote.
    public sealed class VoteEvent
    {
        public string Id;
        public string Name;
        public string Text;
        public VoteMode Mode;
        public bool Vocal;
        public int DiscussSeconds;
        /// Votes Public / Secret / Unanimity : une entrée par choix.
        /// Vote Designate : Options[0] = ce qui arrive au désigné (et aux autres).
        public List<VoteOption> Options = new List<VoteOption>();
        /// Le bulletin en plus du possédé (votes secrets) : compte comme l'option ExtraCountsAs, et ajoute ses effets.
        public VoteOption Extra;
        public int ExtraCountsAs;
        public bool PossessedBreaksTies;
        /// Ne peut arriver qu'une fois par partie (ArcanaRun.CanOffer).
        public bool Unique;
        /// Ce que le désigné lit, lui seul, selon son camp (EventOutcome.Whisper). La table, elle, lit la même chose dans les deux cas.
        public string WhisperLoyal;
        public string WhisperPossessed;
        /// « Le Guichet » : chacun écrit un nom en secret ; nommé au moins NamingThreshold fois, on paie.
        public bool Naming;
        public int NamingThreshold = 2;
        /// Pourquoi ce mode de vote (note de conception, pas affichée).
        public string Why;
    }

    public sealed class EventOutcome
    {
        public int Winner = -1;
        public int Designated = -1;
        public VoteResult Vote;
        /// Ce que toute la table lit.
        public List<string> Lines = new List<string>();
        /// Une ligne pour un seul joueur (WhisperTo), à ne montrer à personne d'autre. Null s'il n'y en a pas.
        public string Whisper;
        public int WhisperTo = -1;
        /// Le Marteau attend que son porteur frappe (ArcanaRun.UseHammer).
        public bool HammerPending;
        /// « La Fouille » : le deck du désigné, montré à tous.
        public List<string> Searched;
        public List<int> Named = new List<int>();
    }

    public sealed partial class ArcanaRun
    {
        public int PendingHammer = -1;

        /// Ouvre le vote d'un événement. L'écran y dépose les bulletins (Cast, CastExtra), puis appelle ResolveEvent.
        public VoteSession OpenVote(VoteEvent ev)
        {
            int options = ev.Mode == VoteMode.Designate ? Party.Count : ev.Options.Count;
            return new VoteSession(ev.Mode, options, Enumerable.Range(0, Party.Count), Possessed)
            {
                ExtraBallot = ev.Extra != null, PossessedBreaksTies = ev.PossessedBreaksTies
            };
        }

        /// Les événements déjà joués dans cette partie, et le droit de proposer celui-ci (les uniques ne reviennent pas).
        public readonly HashSet<string> SeenEvents = new HashSet<string>();
        public bool CanOffer(VoteEvent ev) => !(ev.Unique && SeenEvents.Contains(ev.Id));

        public EventOutcome ResolveEvent(VoteEvent ev, VoteSession vote)
        {
            var o = new EventOutcome { Vote = vote.Resolve(Rng) };
            SeenEvents.Add(ev.Id);
            o.Winner = o.Vote.Winner;
            foreach (ArcanaEvent e in o.Vote.Events) o.Lines.Add(e.Text);
            VoteOption opt;
            if (ev.Mode == VoteMode.Designate)
            {
                o.Designated = o.Winner;
                opt = ev.Options[0];
                o.Lines.Add(Party[o.Designated].Name + " est désigné.");
            }
            else opt = ev.Options[Math.Max(0, Math.Min(ev.Options.Count - 1, o.Winner))];
            if (!string.IsNullOrEmpty(opt.Result)) o.Lines.Add(opt.Result);
            foreach (EvFx fx in opt.Effects) ApplyEvent(fx, o);
            if (ev.Extra != null && vote.ExtraUsed)
            {
                if (!string.IsNullOrEmpty(ev.Extra.Result)) o.Lines.Add(ev.Extra.Result);
                foreach (EvFx fx in ev.Extra.Effects) ApplyEvent(fx, o);
            }
            if (ev.WhisperLoyal != null && o.Designated >= 0) { o.WhisperTo = o.Designated; o.Whisper = o.Designated == Possessed ? ev.WhisperPossessed : ev.WhisperLoyal; }
            return o;
        }

        /// « Le Guichet » : names[joueur] = le joueur nommé, ou -1 pour « rien à déclarer ».
        public EventOutcome ResolveNaming(VoteEvent ev, IDictionary<int, int> names)
        {
            var o = new EventOutcome();
            var tally = new int[Party.Count];
            foreach (KeyValuePair<int, int> n in names)
                if (n.Value >= 0 && n.Value < Party.Count && n.Value != n.Key) tally[n.Value]++;
            o.Lines.Add("Décompte des noms : " + string.Join(" / ", tally) + ".");
            for (int i = 0; i < Party.Count; i++)
            {
                if (tally[i] < ev.NamingThreshold) continue;
                o.Named.Add(i);
                Party[i].Deck.Add(new CardInst { Def = Catalog.Cards["stigmate"] });
                bool was = i == Possessed;
                DimeGauge = Math.Max(0, DimeGauge + (was ? -1 : 1));
                if (was) Dime = Math.Max(0, Dime - 1); else if (Possessed >= 0) Dime++;
                o.Lines.Add(Party[i].Name + " est noté : une malédiction. La Dîme " + (was ? "baisse" : "monte") + " d'un cran.");
            }
            if (o.Named.Count == 0) o.Lines.Add("Dossier incomplet. Revenez avec les pièces.");
            return o;
        }

        private void ApplyEvent(EvFx fx, EventOutcome o)
        {
            switch (fx.Op)
            {
                case EvOp.HealAll: for (int i = 0; i < Party.Count; i++) HealPlayer(i, fx.Amount); break;
                case EvOp.LoseHpAll: for (int i = 0; i < Party.Count; i++) Party[i].Hp = Math.Max(1, Party[i].Hp - fx.Amount); break;
                case EvOp.MaxHpAll:
                    for (int i = 0; i < Party.Count; i++)
                    {
                        Party[i].MaxHp = Math.Max(10, MaxHpOf(i) + fx.Amount);
                        Party[i].Hp = Math.Min(Party[i].MaxHp, Party[i].Hp + Math.Max(0, fx.Amount));
                    }
                    break;
                case EvOp.UpgradeAll: for (int i = 0; i < Party.Count; i++) UpgradeRandom(i, fx.Amount); break;
                case EvOp.UpgradeOthers: for (int i = 0; i < Party.Count; i++) if (i != o.Designated) UpgradeRandom(i, fx.Amount); break;
                case EvOp.HealOthers: for (int i = 0; i < Party.Count; i++) if (i != o.Designated) HealPlayer(i, fx.Amount); break;
                case EvOp.Fez:
                    Fez = o.Designated;
                    break;
                case EvOp.Trust:
                    if (o.Designated >= 0 && o.Designated == Possessed) { Pending.Add("benir"); Pending.Add("aiguiser"); }
                    break;
                case EvOp.CurseAll: foreach (HeroLoadout p in Party) p.Deck.Add(new CardInst { Def = Catalog.Cards[fx.CardId ?? "stigmate"] }); break;
                case EvOp.GoldAll: foreach (HeroLoadout p in Party) p.Gold = Math.Max(0, p.Gold + fx.Amount); break;
                case EvOp.Dime:
                    DimeGauge = Math.Max(0, DimeGauge + fx.Amount);
                    if (Possessed >= 0) Dime = Math.Max(0, Dime + fx.Amount);
                    break;
                case EvOp.HealOne: if (o.Designated >= 0) HealPlayer(o.Designated, fx.Amount); break;
                case EvOp.LoseHpOne: if (o.Designated >= 0) Party[o.Designated].Hp = Math.Max(1, Party[o.Designated].Hp - fx.Amount); break;
                case EvOp.GoldOne: if (o.Designated >= 0) Party[o.Designated].Gold = Math.Max(0, Party[o.Designated].Gold + fx.Amount); break;
                case EvOp.Anoint: if (o.Designated >= 0) Party[o.Designated].Anointed += Math.Max(1, fx.Amount); break;
                case EvOp.Hammer: PendingHammer = o.Designated; o.HammerPending = o.Designated >= 0; break;
                case EvOp.Search:
                    if (o.Designated >= 0) o.Searched = Party[o.Designated].Deck.Select(c => c.Label + (c.Def.Louche ? " (louche)" : "")).ToList();
                    break;
            }
        }

        private void UpgradeRandom(int player, int n)
        {
            for (int k = 0; k < Math.Max(1, n); k++)
            {
                List<CardInst> pool = Party[player].Deck.Where(c => !c.Up && c.Def.Kind != CardKind.Malediction).ToList();
                if (pool.Count == 0) return;
                pool[Rng.Next(pool.Count)].Up = true;
            }
        }

        /// Le porteur du Marteau frappe celui qu'il soupçonne. Renvoie ce que toute la table lit.
        /// Ce que le possédé perd en plus (Dîme, Voix) ne se voit pas.
        public string UseHammer(int judge, int target, SanctionKind kind)
        {
            if (judge != PendingHammer || target == judge || target < 0 || target >= Party.Count) return null;
            PendingHammer = -1;
            HeroLoadout t = Party[target];
            bool poss = target == Possessed;
            switch (kind)
            {
                case SanctionKind.Saisie:
                    {
                        int taken = t.Gold / 2;
                        t.Gold -= taken;
                        if (poss) Dime = Math.Max(0, Dime - 1);
                        return Party[judge].Name + " saisit " + taken + " pièces à " + t.Name + ".";
                    }
                case SanctionKind.Confiscation:
                    {
                        List<CardInst> pool = t.Deck.Where(c => c.Def.Rarity != Rarity.Depart && c.Def.Kind != CardKind.Malediction).ToList();
                        if (pool.Count == 0) return Party[judge].Name + " fouille " + t.Name + " : rien à confisquer.";
                        CardInst c = pool[Rng.Next(pool.Count)];
                        t.Deck.Remove(c);
                        return Party[judge].Name + " confisque « " + c.Label + " » à " + t.Name + ".";
                    }
                default:
                    t.FirstTurnEnergy -= 1;
                    if (poss) t.VoiceDelta -= 1;
                    return Party[judge].Name + " bâillonne " + t.Name + " : 1 énergie de moins au début du prochain combat.";
            }
        }
    }
}
