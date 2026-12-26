using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Arcana
{
    /// Les règles des événements complotistes et du Jugement (demande de Loïc du 11 décembre 2026 : « je veux des références à la terre creuse,
    /// Agartha, au mur de l'Antarctique, à l'île de Jeffrey Epstein, etc. Mets plein d'events liés à des théories du complot pour s'en moquer »).
    /// Les textes sont dans ArcanaContent.cs (section « Les complots »), les chiffres dans Balance (Judge*, Cold*, Flat*).
    public sealed partial class ArcanaRun
    {
        /// <summary>
        /// « Le Jugement » (une fois par étage, demande du 10 décembre) : la table délibère au vocal puis désigne, à patte levée, qui elle juge.
        /// Si c'était le possédé : il est délivré et revient avec son jeu du premier jour (tout le monde le voit), chacun des autres reçoit une
        /// relique (un objet à bonus passif), et Melchisédech entre en secret dans l'un des quatre, lui compris.
        /// Si c'était un innocent : il reçoit l'Opprobre (une Malédiction), et la Dîme monte de JudgeWrongDime.
        /// </summary>
        private void ResolveJudgement(VoteEvent ev, VoteSession vote, EventOutcome o)
        {
            Balance b = Catalog.Balance;
            int d = Math.Max(0, Math.Min(Party.Count - 1, o.Winner));
            o.Designated = d;
            o.Lines.Add(Party[d].Name + " est jugé.");
            if (Possessed < 0)
            {
                o.Lines.Add("Le juge regarde l'accusé longtemps, puis la salle. « Il n'y a personne à juger ici. » Il s'en va.");
                o.Stamp = "PERSONNE"; o.Verdict = "« Il n'y a personne à juger ici. »"; o.Short = new List<string> { "Le juge s'en va." };
                return;
            }
            if (d == Possessed)
            {
                o.Judged = true;
                HeroLoadout l = Party[d];
                l.Deck = Catalog.Classes[l.ClassId].Starter.Select(id => new CardInst { Def = Catalog.Cards[id] }).ToList();
                Exorcisms++; FormerPossessed.Add(d); Reign = 0;
                if (Eyes) o.EyeBurst = BurstEye();   // les trois yeux : Melchisédech perd un œil pour le combat final
                else { Dime /= Math.Max(1, b.DimeInheritDivisor); DimeGauge = Math.Max(0, DimeGauge - 1); }
                l.VoiceDelta = 0;
                o.Lines.Add("C'était lui. Le marteau tombe, et quelque chose sort " + (l.Name.StartsWith("Le ") ? "du " + l.Name.Substring(3) : "de " + l.Name) + " par la bouche, comme une fumée. Il est délivré, avec son jeu du premier jour.");
                o.Stamp = "DÉLIVRÉ"; o.Verdict = "C'était la bonne âme.";
                o.Short = new List<string> { "Il revient avec son jeu du premier jour." };
                if (Eyes)
                {
                    string burst = BurstLine(o.EyeBurst);
                    o.Lines.Add(burst); o.Short.Add(burst);
                }
                for (int i = 0; i < Party.Count; i++)
                {
                    if (i == d) continue;
                    string rel = UnmaskRelic(i);
                    if (rel == null) { Party[i].Gold += b.JudgeGold; o.JudgeGold[i] = b.JudgeGold; o.Lines.Add(Party[i].Name + " ne trouve rien à sa taille : " + b.JudgeGold + " pièces à la place."); continue; }
                    GiveRelic(i, rel);
                    o.JudgeRelics[i] = rel;
                    o.Lines.Add(Party[i].Name + " reçoit « " + Catalog.Relics[rel].Name + " ». " + Catalog.Relics[rel].Text);
                }
                // Melchisédech ne part pas : il entre dans l'un des quatre, au hasard, le délivré compris. Personne d'autre ne le sait.
                int next = Rng.Next(Party.Count);
                Party[d].VoiceDelta = 0;
                SetPossessed(next);
                o.NewPossessed = next;
                if (Fez >= 0 && Fez == next) { o.WhisperTo = Fez; o.Whisper = b.FezMovedLine; }
                o.Lines.Add("Mais Melchisedec ne part pas. Il est entré dans l'un de vous quatre. Personne ne sait qui.");
                o.Short.Add("Mais Melchisedec est entré dans l'un de vous quatre. Personne ne sait qui.");
                return;
            }
            o.Spoiled = true;
            WrongVerdicts++;
            if (Eyes) RegainEye();   // les trois yeux : un innocent condamné rend un œil à Melchisédech
            else { Dime += b.JudgeWrongDime; DimeGauge += b.JudgeWrongDime; }
            Party[d].Deck.Add(new CardInst { Def = Catalog.Cards["opprobre"] });
            string up = Eyes ? RegainLine(LastRegain) : "La Dîme monte de " + b.JudgeWrongDime + ".";
            o.Lines.Add("Ce n'était pas lui. Le marteau tombe quand même : « Opprobre » entre dans son deck. " + up + " Quelque part, quelqu'un se retient de rire.");
            o.Stamp = "INNOCENT"; o.Verdict = "Ce n'était pas la bonne âme.";
            o.JudgeCard = "opprobre";
            o.Short = new List<string> { up + " Quelque part, quelqu'un se retient de rire." };
        }

        /// Le possédé démasqué (tribunal, Jugement) : chacun des autres reçoit une relique PUISSANTE (Loïc, 20 décembre : « quand un traître
        /// est dévoilé lors d'un tribunal par exemple, il faut qu'une puissante relique soit donnée aux autres joueurs »). Une insigne,
        /// celles qui ne sortent qu'après un boss, que personne ne porte ; s'il n'y en a plus, une ordinaire ; sinon null (des pièces à la place).
        public string UnmaskRelic(int player)
        {
            List<Relic> pool = Catalog.Relics.Values.Where(r => r.Insigne && !r.Louche && !r.Trophy && CanUse(player, r) && !Party.Any(p => p.Relics.Contains(r.Id))).OrderBy(r => r.Id).ToList();
            return pool.Count > 0 ? pool[Rng.Next(pool.Count)].Id : JudgeRelic(player);
        }

        /// Donne à chacun, sauf au délivré, sa relique de démasquage (UnmaskRelic), ou JudgeGold pièces s'il n'y a plus rien à sa taille.
        public void GiveUnmaskRelics(int freed, Dictionary<int, string> relics, Dictionary<int, int> gold)
        {
            for (int i = 0; i < Party.Count; i++)
            {
                if (i == freed) continue;
                string rel = UnmaskRelic(i);
                if (rel == null) { Party[i].Gold += Catalog.Balance.JudgeGold; gold[i] = Catalog.Balance.JudgeGold; continue; }
                GiveRelic(i, rel);
                relics[i] = rel;
            }
        }

        /// Une relique ordinaire, jamais portée, que ce joueur peut utiliser (null s'il n'y en a plus).
        private string JudgeRelic(int player)
        {
            List<Relic> pool = Catalog.Relics.Values.Where(r => r.Ordinary && CanUse(player, r) && !Party.Any(p => p.Relics.Contains(r.Id))).OrderBy(r => r.Id).ToList();
            return pool.Count == 0 ? null : pool[Rng.Next(pool.Count)].Id;
        }

        /// <summary>
        /// « Le Gala des Reptiliens » (le thermomètre) : la table désigne qui on mesure. Un possédé a le sang froid, sauf s'il a payé pour
        /// réchauffer le thermomètre (Balance.SpoilCost de Dîme, en secret) ; un honnête a parfois le sang froid aussi (ColdMishapPercent),
        /// un mauvais thermomètre. Pendant la mesure, les autres pillent le buffet (Success).
        /// </summary>
        private void ResolveColdBlood(VoteEvent ev, VoteSession vote, EventOutcome o)
        {
            Balance b = Catalog.Balance;
            int d = Math.Max(0, Math.Min(Party.Count - 1, o.Winner));
            o.Designated = d;
            o.Lines.Add(Party[d].Name + " est désigné. On lui met le thermomètre sous la langue.");
            bool cold;
            if (d == Possessed)
            {
                bool warm = vote.Spoil && (Eyes || Dime >= b.SpoilCost);   // les trois yeux : le double fond ne coûte plus rien
                if (warm) { if (!Eyes) Dime -= b.SpoilCost; o.SpoiledBy = Possessed; }
                cold = !warm;
            }
            else cold = Rng.Next(100) < b.ColdMishapPercent;
            o.ColdRead = cold;
            o.Lines.Add(cold
                ? "Le mercure descend. SANG FROID. « Un des nôtres. » (Le thermomètre se trompe une fois sur " + Math.Max(1, 100 / Math.Max(1, b.ColdMishapPercent)) + ".)"
                : "37,2. Sang chaud. Les serveurs en smoking, déçus, lui reprennent sa coupe.");
            if (ev.Success != null)
            {
                if (!string.IsNullOrEmpty(ev.Success.Result)) o.Lines.Add(ev.Success.Result);
                foreach (EvFx fx in ev.Success.Effects) ApplyEvent(fx, o);
            }
        }

        /// <summary>Le nom d'un choix entre guillemets ; celui qui en porte déjà (« La Terre est plate ») n'en reçoit pas d'autres.</summary>
        internal static string Quoted(string label) => label.StartsWith("«") ? label : "« " + label + " »";

        /// <summary>
        /// « La Société de la Terre Plate » : chacun signe en secret l'une des deux pétitions. Tout le monde signe la même : chacun reçoit ce
        /// qu'elle promet. Sinon le plus grand nombre l'emporte, reçoit ce qu'elle promet, et ceux d'en face sont exclus (FlatExiled PV chacun).
        /// À égalité, c'est le schisme : personne ne reçoit rien. La table lit le compte, jamais qui.
        /// </summary>
        private void ResolveMajority(VoteEvent ev, VoteSession vote, EventOutcome o)
        {
            Balance b = Catalog.Balance;
            o.Lines.Clear(); o.Winner = -1;
            o.Counts = new int[2];
            var side = new int[Party.Count];
            for (int i = 0; i < Party.Count; i++) { side[i] = Math.Max(0, Math.Min(1, vote.BallotOf(i))); o.Counts[side[i]]++; }
            string[] ml = ev.MajorityLines != null && ev.MajorityLines.Length >= 4 ? ev.MajorityLines : null;
            o.Lines.Add((ml != null ? ml[0] : "Signatures") + " : " + o.Counts[0] + " pour " + Quoted(ev.Options[0].Label) + ", " + o.Counts[1] + " pour " + Quoted(ev.Options[1].Label) + ".");
            if (o.Counts[0] == o.Counts[1])
            {
                o.Spoiled = true;
                o.Lines.Add(ml != null ? ml[1] : "Égalité. La Société se coupe en deux, chaque moitié traite l'autre de vendue. Personne ne reçoit rien.");
                return;
            }
            int win = o.Counts[0] > o.Counts[1] ? 0 : 1;
            o.Winner = win;
            for (int i = 0; i < Party.Count; i++)
            {
                if (side[i] != win) { Party[i].Hp = Math.Max(1, Party[i].Hp - b.FlatExiled); continue; }
                o.Designated = i;
                foreach (EvFx fx in ev.Options[win].Effects) ApplyEvent(fx, o);
            }
            o.Designated = -1;
            int lose = Party.Count - o.Counts[win];
            if (lose == 0) { o.Lines.Add("Unanimité. " + ev.Options[win].Result); return; }
            o.Spoiled = true;
            if (Possessed >= 0 && side[Possessed] != win) o.SpoiledBy = Possessed;
            o.Lines.Add(ev.Options[win].Result + " " + (ml != null ? string.Format(ml[lose == 1 ? 2 : 3], lose) : lose == 1 ? "Un signataire d'en face est exclu" : lose + " signataires d'en face sont exclus") + " : " + b.FlatExiled + " PV de moins chacun. On ne dit pas qui.");
        }

        /// <summary>
        /// « Le Chantier des Pyramides » : chacun choisit en secret de porter une pierre (Options[0], ce que ça coûte à celui qui porte) ou non.
        /// S'il y a au moins ThresholdNeed porteurs, la pyramide tient et toute la table reçoit Success ; sinon Failure. On lit le compte, jamais qui.
        /// </summary>
        private void ResolveThreshold(VoteEvent ev, VoteSession vote, EventOutcome o)
        {
            o.Lines.Clear(); o.Winner = -1;
            List<int> carry = Enumerable.Range(0, Party.Count).Where(i => vote.BallotOf(i) == 0).ToList();
            o.Counts = new[] { carry.Count, Party.Count - carry.Count };
            foreach (int i in carry) { o.Designated = i; foreach (EvFx fx in ev.Options[0].Effects) ApplyEvent(fx, o); }
            o.Designated = -1;
            int need = Math.Min(Party.Count, Math.Max(1, ev.ThresholdNeed - (Party.Count < 4 ? 1 : 0)));
            o.Lines.Add(ev.ThresholdLine != null ? string.Format(ev.ThresholdLine, carry.Count, need)
                : carry.Count + (carry.Count > 1 ? " pierres portées" : " pierre portée") + " sur " + need + " qu'il fallait.");
            VoteOption res = carry.Count >= need ? ev.Success : ev.Failure;
            if (carry.Count < need)
            {
                o.Spoiled = true;
                if (Possessed >= 0 && !carry.Contains(Possessed)) o.SpoiledBy = Possessed;
            }
            if (res == null) return;
            if (!string.IsNullOrEmpty(res.Result)) o.Lines.Add(res.Result);
            foreach (EvFx fx in res.Effects) ApplyEvent(fx, o);
        }
    }
}
