using System;
using System.Linq;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// Les films dessinés (FilmPlayer) lancés par l'écran de combat : la fin, quand les Restes battent Melchisédech (avant l'écran de fin),
    /// la défaite, quand Melchisédech l'emporte (avant l'écran de fin aussi),
    /// et la Révélation, quand le possédé se dévoile en plein combat (avant le bandeau). Sans fichier, rien ne change.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private bool _finFilmTried;
        private bool _defaiteFilmTried;

        /// <summary>Le dernier film de défaite parti (pour les essais), et combien sont partis.</summary>
        public string DebugDefaiteFilm { get; private set; } = "";
        public int DebugDefaiteFilms { get; private set; }

        /// <summary>Les Restes l'emportent : le film de fin passe avant l'écran de fin, une fois. Vrai tant qu'il est à l'écran.</summary>
        private bool FinFilm(F.FlowView f, F.OverV o)
        {
            if (_finFilmTried) return FilmPlayer.Hushing && FilmPlayer.Current.StartsWith("fin_", StringComparison.Ordinal); // au fondu de sortie, l'écran de fin se pose dessous
            _finFilmTried = true;
            if (f == null || o == null || o.possessedPlayer < 0) return false;
            string name = FilmNames.Fin(f.seats.Select(s => s.classId).ToList(), ClassOf(f, o.possessedPlayer));
            return FilmPlayer.Play(name, () => Redraw());
        }

        /// <summary>
        /// Melchisédech l'emporte (la table est tombée, ou le possédé a gagné le combat final) : le film de la défaite passe avant l'écran de fin,
        /// une fois. Une version par table et par possédé (defaite_&lt;clé&gt;_&lt;possédé&gt;) : il montre qui portait Melchisédech, comme le texte de fin.
        /// Vrai tant qu'il est à l'écran. Sans possédé connu ou sans fichier, rien ne change.
        /// </summary>
        private bool DefaiteFilm(F.FlowView f, F.OverV o)
        {
            if (_defaiteFilmTried) return FilmPlayer.Hushing && FilmPlayer.Current.StartsWith("defaite_", StringComparison.Ordinal);
            _defaiteFilmTried = true;
            if (f == null || o == null || o.possessedPlayer < 0) return false;
            string name = FilmNames.Defaite(f.seats.Select(s => s.classId).ToList(), ClassOf(f, o.possessedPlayer));
            if (!FilmPlayer.Play(name, () => Redraw())) return false;
            DebugDefaiteFilm = name; DebugDefaiteFilms++;
            return true;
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
