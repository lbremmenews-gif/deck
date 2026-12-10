using System;
using System.Linq;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// Les films dessinés (FilmPlayer) lancés par l'écran de combat : la fin, quand les Restes battent Melchisédech (avant l'écran de fin),
    /// et la Révélation, quand le possédé se dévoile en plein combat (avant le bandeau). Sans fichier, rien ne change.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private bool _finFilmTried;

        /// <summary>Les Restes l'emportent : le film de fin passe avant l'écran de fin, une fois. Vrai tant qu'il est à l'écran.</summary>
        private bool FinFilm(F.FlowView f, F.OverV o)
        {
            if (_finFilmTried) return FilmPlayer.Hushing && FilmPlayer.Current.StartsWith("fin_", StringComparison.Ordinal); // au fondu de sortie, l'écran de fin se pose dessous
            _finFilmTried = true;
            if (f == null || o == null || o.possessedPlayer < 0) return false;
            string name = FilmNames.Fin(f.seats.Select(s => s.classId).ToList(), ClassOf(f, o.possessedPlayer));
            return FilmPlayer.Play(name, () => Redraw());
        }

        /// <summary>Le possédé se dévoile : son film (une version par table et par possédé) passe d'abord, puis le bandeau et le son. Faux sans film.</summary>
        private bool RevelationFilm(F.FlowView f, Action after)
        {
            if (f == null || f.grid == null || f.grid.revealer < 0) return false;
            string hero = ClassOf(f, f.grid.revealer);
            return hero.Length > 0 && FilmPlayer.Play(FilmNames.Revelation(f.seats.Select(s => s.classId).ToList(), hero), after);
        }
    }
}
