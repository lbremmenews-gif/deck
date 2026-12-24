using System.Linq;
using Deck.Authority;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// « La prison de Guantanamen » à l'écran (Loïc, 24 décembre ; la règle : Rules/Flow/ArcanaGame.Prison.cs). Le vote, le refus et la clé sont
    /// des lieux de la carte (CombatScreen.MapScenes.cs, scene_lieu_prison et scene_lieu_cle) ; l'entrée en prison est un avis en vignettes
    /// (CombatScreen.Tiles.cs), suivi des cartes améliorées (CombatScreen.Changes.cs). Ici, le combat : la grille devant la carte du
    /// prisonnier, et un mot au-dessus de sa main au premier tour.
    /// </summary>
    public sealed partial class CombatScreen
    {
        /// <summary>Pour les tests : le héros derrière la grille (-1 : aucun).</summary>
        public int DebugCellHero = -1;

        /// <summary>La grille devant la carte du prisonnier, tant que cell est vrai. La pastille « En prison », sous la carte, dit le reste.</summary>
        private void CellMark(UnitW uw, F.HeroV h)
        {
            DestroyChildren(uw.root, "Grille de la cellule");
            if (!h.cell || !h.alive) { if (DebugCellHero == h.id) DebugCellHero = -1; return; }
            DebugCellHero = h.id;
            Image bars = Img(uw.root, "prison_barreaux", "Grille de la cellule");
            if (bars.sprite == null) bars.enabled = false;
            Local(bars.rectTransform, 0, 0, uw.w, uw.h);
        }

        /// <summary>Le bandeau du prisonnier au-dessus de sa main, au premier tour de chaque combat (null : pas de bandeau).</summary>
        private static string CellWords(PlayerView v)
        {
            F.CombatV c = v != null && v.hasFlow && v.flow != null ? v.flow.combat : null;
            F.HeroV me = c?.heroes.FirstOrDefault(h => h.id == c.myHero);
            return me != null && me.cell && c.round <= 1 ? "Tu te bats depuis ta cellule. Rien ne t'atteint, et ton jeu t'attend dehors." : null;
        }
    }
}
