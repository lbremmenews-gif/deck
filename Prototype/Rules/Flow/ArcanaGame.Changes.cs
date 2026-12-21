using System.Collections.Generic;
using System.Linq;
using Deck.Rules.Arcana;

namespace Deck.Rules.Flow
{
    /// <summary>
    /// Les cartes améliorées d'office (Loïc, 22 décembre, devant la nuée : « ça serait bien qu'on voie quelles cartes sont améliorées »).
    /// La nuée, le Trésor, le Sacre et le Bras droit changeaient le jeu de chacun sans dire quoi. L'avis donne maintenant chaque carte,
    /// avant et après ; l'écran montre les vraies cartes (CombatScreen.Changes.cs), et les lignes les nomment pour le journal.
    /// </summary>
    public sealed partial class ArcanaGame
    {
        private readonly List<DeckChangeV> _noticeChanges = new List<DeckChangeV>();
        private string _noticeSub = "";

        /// Améliore cette carte et note ce qu'elle était : le gain (« 9 au lieu de 6. ») ne se lit que sur une carte pas encore améliorée.
        private bool UpgradeCard(int seat, int index, List<DeckChangeV> into)
        {
            CardV before = CardOf(Run.Party[seat].Deck[index], index);
            if (!Run.Upgrade(seat, index)) return false;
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

        /// Un avis avec ses cartes : une phrase sous le titre, une carte par changement, et les mêmes nouvelles en lignes pour le journal.
        private void ChangesNotice(string title, string sub, List<DeckChangeV> changes)
        {
            Notice(title, new[] { sub }.Concat(changes.Select(ChangeLine)));
            _noticeChanges.AddRange(changes);
            _noticeSub = sub;
        }
    }
}
