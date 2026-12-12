using System;
using System.Linq;
using Deck.Authority;
using UnityEngine;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// Les films dessinés (FilmPlayer) lancés par l'écran de combat : la fin, quand les Restes battent Melchisédech (avant l'écran de fin),
    /// la défaite, quand Melchisédech l'emporte (avant l'écran de fin aussi),
    /// et la Révélation, quand le possédé se dévoile en plein combat (avant le bandeau). Sans fichier, rien ne change.
    /// Le passage d'un étage à l'autre (demande de Loïc, 12 décembre) : la Porte s'ouvre, la page du Livre se tourne, le nouvel étage se déplie.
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

        /// <summary>Le film du passage dure 10,4 s : le décompte de la boule de voyance attend (comme pour l'intro et la Délivrance).</summary>
        public const float PassageBallHold = 12f;
        /// <summary>Un film de passage vu au moins ce temps-là a montré le numéro et le nom de l'étage : la pancarte ne repasse pas derrière.</summary>
        private const float PassageSeen = 8.2f;

        /// <summary>Le dernier film de passage parti (pour les essais), et combien sont partis.</summary>
        public string DebugPassageFilm { get; private set; } = "";
        public int DebugPassageFilms { get; private set; }

        /// <summary>
        /// La table vient de monter d'un étage : le film du passage (une version par table et par étage d'arrivée) passe avant la carte du
        /// nouvel étage. Il finit sur le numéro et le nom de l'étage ; si on le passe avant, la pancarte de l'étage les redonne.
        /// Faux sans film (fichier absent, films coupés, un autre film à l'écran) : la pancarte passe comme avant.
        /// À l'arrivée au dernier étage, il part devant le tribunal (DrawGridStep) : la table monte, puis on juge ; la pancarte passe après le procès.
        /// </summary>
        private bool PassageFilm(F.FlowView f, F.GridV g)
        {
            if (f == null || g == null) return false;
            string name = FilmNames.Passage(f.seats.Select(s => s.classId).ToList(), g.floor + 1, g.theme);
            int floor = g.floor;
            float start = Time.unscaledTime;
            if (!FilmPlayer.Play(name, () =>
                {
                    F.FlowView now = Flow;
                    bool seen = Time.unscaledTime - start >= PassageSeen;
                    if (!seen && _v != null && !_v.over && now != null && now.grid != null && now.grid.on && now.grid.floor == floor && GridPhaseOf((F.FlowPhase)now.phase)) GridFloorShow(now.grid);
                    Redraw();
                })) return false;
            DebugPassageFilm = name; DebugPassageFilms++;
            ArcanaAuthority.BallClock.HoldUntil = Mathf.Max(ArcanaAuthority.BallClock.HoldUntil, Time.unscaledTime + PassageBallHold);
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
