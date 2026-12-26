using System.Collections.Generic;
using System.Linq;
using Deck.Rules.Arcana;

namespace Deck.Rules.Flow
{
    /// <summary>
    /// Les cartes améliorées d'office (Loïc, 22 décembre, devant la nuée : « ça serait bien qu'on voie quelles cartes sont améliorées »).
    /// La nuée, le Trésor, le Sacre et le Bras droit changeaient le jeu de chacun sans dire quoi. L'avis donne maintenant chaque carte,
    /// avant et après ; l'écran montre les vraies cartes (CombatScreen.Changes.cs), et les lignes les nomment pour le journal.
    ///
    /// Puis, 22 décembre : « quand on a des améliorations de cartes, que ce soit des événements ou la nuée, il faut que ça montre absolument
    /// les cartes qui ont été améliorées ». Plutôt que de prévenir à chaque endroit qui améliore (et d'en oublier un), la partie compare les
    /// jeux après chaque action : une carte qui vient de s'améliorer, quelle qu'en soit la cause (événement, épreuve, relique, Rodage, bagage,
    /// hôtel), entre dans un message « cartes améliorées ». Dans un choix secret, chacun ne voit que les siennes.
    /// </summary>
    public sealed partial class ArcanaGame
    {
        private string _noticeSub = "";

        /// Améliore cette carte et note ce qu'elle était : le gain (« 9 au lieu de 6. ») ne se lit que sur une carte pas encore améliorée.
        private bool UpgradeCard(int seat, int index, List<DeckChangeV> into)
        {
            CardV before = CardOf(Run.Party[seat].Deck[index], index);
            if (!Run.Upgrade(seat, index)) return false;
            _plain.Remove(Run.Party[seat].Deck[index]);   // déjà montrée par l'avis du lieu : pas de second message
            into.Add(new DeckChangeV { player = seat, card = before });
            return true;
        }

        /// Améliore n cartes au hasard dans le jeu d'un joueur (moins s'il n'en a plus à améliorer).
        private void UpgradeSome(int seat, int n, List<DeckChangeV> into)
        {
            HeroLoadout l = Run.Party[seat];
            for (int k = 0; k < n; k++)
            {
                List<int> ok = Enumerable.Range(0, l.Deck.Count).Where(i => !l.Deck[i].Up && l.Deck[i].Def.Kind != CardKind.Malediction).ToList();
                if (ok.Count == 0) break;
                UpgradeCard(seat, ok[Rng.Next(ok.Count)], into);
            }
        }

        private string ChangeLine(DeckChangeV c)
            => c.card.id.Length == 0 ? "Le jeu de " + NameOf(c.player) + " ne change pas."
                : NameOf(c.player) + (c.gone ? " laisse une carte de départ dans la nuée : " : " améliore une carte : ") + c.card.name + ".";

        /// Le message d'un lieu qui change les jeux (la nuée, le Trésor, le Sacre, le Bras droit) : une phrase sous le titre, une carte par
        /// changement, et les mêmes nouvelles en lignes pour le journal. Il passe par la file des messages, pas par l'avis du moment :
        /// au Trésor, l'avis du coffre le remplaçait avant que tout le monde ait pu le lire.
        private void ChangesNotice(string title, string sub, List<DeckChangeV> changes)
        {
            if (changes.Count == 0) { Notice(title, new[] { sub }); return; }   // plus rien à améliorer : l'avis du lieu, comme avant
            Record(title, new[] { sub }.Concat(changes.Select(ChangeLine)).ToList());
            Publish(new UpNotice { Notice = new NoticeV { title = title, sub = sub, changes = changes } });
        }

        // ---------------------------------------------------------------- toute amélioration se montre

        /// D'où vient une amélioration : le titre du message, la phase où elle est arrivée, et si elle trahirait un choix secret.
        private sealed class UpSource { public string Title = "", Place = ""; public FlowPhase Phase; public bool Hidden, Personal; }

        private sealed class UpNotice { public NoticeV Notice; public bool Own; }

        public const int UpgradesKept = 6, UpgradesPerPlayer = 2;
        /// Les cartes des jeux qui ne sont pas encore améliorées, telles qu'on les a vues au dernier passage.
        private readonly HashSet<CardInst> _plain = new HashSet<CardInst>();
        private readonly List<UpNotice> _upWaiting = new List<UpNotice>(), _upNotices = new List<UpNotice>();
        /// Les cartes de base qu'un événement vient de retirer (La Laverie, Le Trou de Serrure, Les Agents en Noir) : elles se montrent avec les
        /// améliorations (26 décembre : la carte partait sans que personne sache laquelle).
        private readonly List<DeckChangeV> _gone = new List<DeckChangeV>();
        private int _upId;

        private void WatchDecks()
        {
            foreach (HeroLoadout l in Run.Party) foreach (CardInst c in l.Deck) if (!c.Up) _plain.Add(c);
        }

        private void NoteGone(EventOutcome o)
        {
            foreach (KeyValuePair<int, CardInst> d in o.Dropped) _gone.Add(new DeckChangeV { player = d.Key, gone = true, card = CardOf(d.Value, 0) });
        }

        private UpSource UpgradeSource()
        {
            var from = new UpSource { Phase = Phase, Title = "Cartes améliorées" };
            if (Phase == FlowPhase.Event && _ev != null)
            {
                from.Title = _ev.Name;
                from.Place = _ev.Id;
                from.Personal = _ev.Personal;
                from.Hidden = _ev.Personal || _ev.Mode == VoteMode.Secret;
            }
            else if (Phase == FlowPhase.Combat) from.Title = "Après le combat";
            else if (Phase == FlowPhase.Hotel) from.Title = "Carole Hotel";
            else if (Phase == FlowPhase.Bag) from.Title = "Le Bagage";
            else if (Phase == FlowPhase.Trial) from.Title = TrialTitle();
            return from;
        }

        private void NoteUpgrades(UpSource from)
        {
            if (!Started) return;
            if (Phase == FlowPhase.Over) { _upWaiting.Clear(); _gone.Clear(); return; }
            // en combat, à l'hôtel et au bagage, tout se montre d'un coup à la sortie
            if (Phase == from.Phase && (Phase == FlowPhase.Combat || Phase == FlowPhase.Hotel || Phase == FlowPhase.Bag)) return;
            var found = new List<DeckChangeV>();
            for (int i = 0; i < N; i++)
            {
                List<CardInst> deck = Run.Party[i].Deck;
                for (int k = 0; k < deck.Count; k++)
                {
                    CardInst c = deck[k];
                    if (!c.Up) { _plain.Add(c); continue; }
                    if (!_plain.Remove(c)) continue;
                    c.Up = false;
                    CardV before = CardOf(c, k);
                    c.Up = true;
                    found.Add(new DeckChangeV { player = i, card = before });
                }
            }
            bool up = found.Count > 0, cut = _gone.Count > 0;
            found.InsertRange(0, _gone.OrderBy(d => d.player));
            _gone.Clear();
            if (found.Count > 0)
            {
                // un vote secret où tout le monde a gagné la même chose ne trahit personne ; sinon chacun ne voit que ses cartes
                bool own = from.Hidden && (from.Personal || Enumerable.Range(0, N).Select(i => found.Count(c => c.player == i)).Distinct().Count() > 1);
                bool worn = from.Phase == FlowPhase.Combat && found.All(c => c.card.breakIn > 0 && c.card.uses >= c.card.breakIn);
                string sub = cut && own ? up ? "Voici ce que tu as retiré et amélioré. Les autres ne le voient pas." : "Voici ce que tu as retiré. Les autres ne le voient pas."
                    : cut ? up ? "Voici les cartes retirées et améliorées." : "Voici les cartes retirées."
                    : own ? "Voici ce que tu as amélioré. Les autres ne le voient pas."
                    : worn ? "À force de servir, ces cartes se sont améliorées toutes seules."
                    : from.Phase == FlowPhase.Hotel ? "Voici ce que chacun a amélioré pendant la nuit."
                    : "Voici les cartes améliorées.";
                QueueUpgrades(from, sub, found, own);
            }
            // pendant un événement en plusieurs temps (coffre, insigne), le message attend le compte rendu
            if (Phase == FlowPhase.Event) return;
            foreach (UpNotice n in _upWaiting) Publish(n);
            _upWaiting.Clear();
        }

        private void Publish(UpNotice n)
        {
            n.Notice.id = ++_upId;
            _upNotices.Add(n);
            while (_upNotices.Count > UpgradesKept) _upNotices.RemoveAt(0);
        }

        /// Deux cartes par joueur et par message, pour qu'elles restent grandes ; le reste vient dans le message suivant. Un seul joueur sur la page :
        /// quatre cartes tiennent côte à côte (26 décembre : trois cartes d'un même héros faisaient deux pages de suite).
        private void QueueUpgrades(UpSource from, string sub, List<DeckChangeV> changes, bool own)
        {
            var rank = new int[N];
            int most = own || changes.All(c => c.player == changes[0].player) ? 2 * UpgradesPerPlayer : UpgradesPerPlayer;
            foreach (IGrouping<int, DeckChangeV> page in changes.GroupBy(c => rank[c.player]++ / most).OrderBy(g => g.Key))
                _upWaiting.Add(new UpNotice { Own = own, Notice = new NoticeV { title = from.Title, place = from.Place, sub = sub, changes = page.ToList() } });
        }

        /// Des cartes données d'office par un événement, montrées de la même façon.
        private void NoteGained(string title, string sub, int seat, IEnumerable<string> ids)
        {
            var got = ids.Where(id => Cat.Cards.ContainsKey(id)).Select((id, i) => new DeckChangeV { player = seat, gained = true, card = CardOf(Cat.Cards[id], i) }).ToList();
            if (got.Count > 0) _upWaiting.Add(new UpNotice { Notice = new NoticeV { title = title, place = _ev.Id, sub = sub, changes = got } });
        }

        private void FillUpgrades(FlowView v, int seat)
        {
            foreach (UpNotice n in _upNotices)
            {
                List<DeckChangeV> mine = n.Notice.changes.Where(c => !n.Own || c.player == seat).Select(c => c.Copy()).ToList();
                if (mine.Count > 0) v.upgrades.Add(new NoticeV { id = n.Notice.id, title = n.Notice.title, place = n.Notice.place, sub = n.Notice.sub, changes = mine });
            }
        }
    }
}
