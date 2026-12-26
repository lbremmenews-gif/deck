using System;
using System.Collections.Generic;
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
    /// La Porte qui change de place (demande de Loïc, 19 décembre) : l'œil de Melchisédech l'arrache de la page, ou la Cloche la fait fuir.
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
        /// Quand le procès se tient avant de monter (la règle d'aujourd'hui), il attend que chacun ait refermé la page du verdict (FloorAfterNotice).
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
                    if (!seen && _v != null && !_v.over && now != null && now.grid != null && now.grid.on && now.grid.floor == floor && GridPhaseOf((F.FlowPhase)now.phase) && !NoticeOpen) GridFloorShow(now.grid);
                    Redraw();
                })) return false;
            DebugPassageFilm = name; DebugPassageFilms++;
            ArcanaAuthority.BallClock.HoldUntil = Mathf.Max(ArcanaAuthority.BallClock.HoldUntil, Time.unscaledTime + PassageBallHold);
            return true;
        }

        /// <summary>Interrupteur : faux, plus de film quand la Porte change de place (secours).</summary>
        public static bool DoorFilmOn = true;
        /// <summary>Le film de la Porte dure 7,3 s : le décompte de la boule de voyance attend.</summary>
        public const float DoorBallHold = 9f;

        /// <summary>Le dernier film de la Porte parti (pour les essais), combien sont partis, et s'il en reste un en attente (1 : l'œil, 2 : la Cloche).</summary>
        public string DebugDoorFilm { get; private set; } = "";
        public int DebugDoorFilms { get; private set; }
        public int DebugDoorFilmPending => _doorFilmPending;
        /// <summary>Pour les essais : le dernier film de la Porte demandé (même quand les films sont coupés).</summary>
        public string DebugDoorFilmWanted { get; private set; } = "";

        private int _doorFilmMoves = -1, _doorFilmFloor = -1;   // le compte public des déplacements de la Porte (GridV.doorMoves) déjà vu, et à quel étage
        private int _doorFilmPending;                           // un film attend son tour : 1 l'œil, 2 la Cloche
        private bool _doorFilmHeld;                             // … derrière un compte rendu pas encore lu (NoticeRead le relance)

        /// <summary>
        /// Appelé à chaque vue. La Porte de l'étage vient de changer de place (GridV.doorMoves monte : « Déplacer la Porte » du possédé, pacte du
        /// Diable, case faussée, Cloche) : toute la table voit le film, une version par table. Il ne montre ni la carte ni la nouvelle place, et ne
        /// dit jamais qui l'a voulu ; l'avis des règles (« La Porte a changé de place », « Case faussée », « La Cloche ») se dessine dessous.
        /// La Cloche a sa version (personne n'a triché : pas d'œil). Si un autre film est à l'écran (le pacte), celui-ci attend que son avis
        /// soit refermé et part au retour sur la carte. Sans fichier ou films coupés : rien ne change.
        /// </summary>
        private void DoorFilmWatch(PlayerView v, F.FlowView f, IReadOnlyList<EventLine> newLines)
        {
            F.GridV g = f != null ? f.grid : null;
            if (v == null || g == null || !g.on || v.over) { _doorFilmMoves = -1; _doorFilmFloor = -1; _doorFilmPending = 0; _doorFilmHeld = false; return; }
            // un nouvel étage, une partie reprise en route : le compte repart de là, sans film
            if (_doorFilmMoves < 0 || g.floor != _doorFilmFloor) { _doorFilmFloor = g.floor; _doorFilmMoves = g.doorMoves; _doorFilmPending = 0; _doorFilmHeld = false; return; }
            F.FlowPhase phase = (F.FlowPhase)f.phase;
            bool fresh = g.doorMoves > _doorFilmMoves;
            if (fresh)
            {
                bool bell = (phase == F.FlowPhase.MapInfo && g.title == "La Cloche") || (newLines != null && newLines.Any(x => x.kind == "lieu" && x.key == "cloche"));
                _doorFilmPending = bell ? 2 : 1;
            }
            _doorFilmMoves = g.doorMoves;
            if (_doorFilmPending == 0) return;
            // pour les essais sans films : le film qui serait parti (l'essai vérifie que son fichier existe)
            if (fresh) DebugDoorFilmWanted = FilmNames.Porte(f.seats.Select(s => s.classId).ToList(), _doorFilmPending == 2);
            if (!DoorFilmOn || !FilmPlayer.Enabled) { _doorFilmPending = 0; return; }
            if (FilmPlayer.Playing) return;                               // le film du pacte passe d'abord
            if (EarlierToRead(v, f)) { _doorFilmHeld = true; return; }    // le compte rendu de l'événement d'avant n'est pas encore lu : le film le couvrirait
            if (!fresh && !_doorFilmHeld && phase == F.FlowPhase.MapInfo) return;   // … puis son avis : la Porte part quand la carte revient
            string name = FilmNames.Porte(f.seats.Select(s => s.classId).ToList(), _doorFilmPending == 2);
            _doorFilmPending = 0; _doorFilmHeld = false;
            if (!FilmPlayer.Play(name, () => Redraw())) return;
            DebugDoorFilm = name; DebugDoorFilms++;
            ArcanaAuthority.BallClock.HoldUntil = Mathf.Max(ArcanaAuthority.BallClock.HoldUntil, Time.unscaledTime + DoorBallHold);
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
