using System.Collections.Generic;
using System.Linq;
using Deck.Authority;
using UnityEngine;

namespace Deck.UI
{
    /// <summary>
    /// Les films dessinés (FilmPlayer) côté table : l'intro muette une fois par partie, juste après la cinématique de la possession
    /// (et, pour le possédé, après « j'accepte » sur l'écran de son rôle) ; la fusion au début du combat final, à la place de l'entracte.
    /// La fin et la Révélation se lancent depuis l'écran de combat (CombatScreen.Films.cs).
    /// </summary>
    public sealed partial class GreyboxUI
    {
        /// <summary>
        /// L'intro dure 90,8 s : le décompte de la boule de voyance ne court pas pendant ce temps, même si on l'a passée
        /// (en ligne, un Chef qui regarde encore le film ne doit pas perdre sa place ; l'hôte et chaque écran tiennent ce délai).
        /// </summary>
        public const float IntroBallHold = 93f;

        private bool _introFilmDone, _fusionFilmDone;

        /// <summary>Pour les essais : l'intro de cette partie a été lancée ou écartée.</summary>
        public bool IntroFilmDone => _introFilmDone;

        private void FilmsForNewGame()
        {
            _introFilmDone = false;
            _fusionFilmDone = false;
            FilmPlayer.Stop();
        }

        /// <summary>À chaque image : l'intro part dès que la possession est passée (une fois par partie et par écran).</summary>
        private void TickFilms()
        {
            if (_introFilmDone || !Application.isPlaying) return;
            PlayerView v = _view;
            if (v == null) return;
            if (v.over || !FilmPlayer.Enabled) { _introFilmDone = true; return; }
            if (_cinema != CinemaState.Done || _entracte != null || FilmPlayer.Playing) return;
            if (v.isTraitor && !_revealSeen.Contains(v.playerId)) return; // le possédé lit d'abord son rôle ; l'intro vient après « j'accepte »
            _introFilmDone = true;
            // partie déjà entamée (retour après une coupure, partie chargée) : pas d'intro
            // sur la grande carte, le premier étage (le Jardin) a déjà chapterOrder 1 : on regarde l'étage et les pas faits
            // (l'hôte d'une partie à 2 perdait l'intro quand sa cinématique finissait après le passage au Jardin, 11 déc.)
            bool started = v.hasFlow && v.flow != null && (v.flow.grid != null && v.flow.grid.on ? v.flow.grid.floor > 0 || v.flow.grid.totalSteps > 0 : v.flow.chapterOrder > 0);
            if (v.phase == "Combat" || started) return;
            if (FilmPlayer.Play(FilmNames.Intro(TableClasses(v)), null))
                ArcanaAuthority.BallClock.HoldUntil = Mathf.Max(ArcanaAuthority.BallClock.HoldUntil, Time.unscaledTime + IntroBallHold);
        }

        /// <summary>Début du combat final : le possédé sort de sa carte et fusionne avec Melchisédech. Faux s'il n'y a pas de film à jouer.</summary>
        private bool PlayFusionFilm(PlayerView v)
        {
            if (_fusionFilmDone || v == null || !v.hasFlow || v.flow == null || v.flow.combat == null || !v.flow.combat.final) return false;
            _fusionFilmDone = true;
            string possessed = TableClass(v, v.flow.combat.bossPlayer);
            return possessed != null && FilmPlayer.Play(FilmNames.Fusion(TableClasses(v), possessed), null);
        }

        /// <summary>Les classes des quatre sièges de la table (robots compris).</summary>
        private static IEnumerable<string> TableClasses(PlayerView v)
        {
            if (v.hasFlow && v.flow != null && v.flow.seats.Count > 0) return v.flow.seats.Select(s => s.classId).ToList();
            return v.seats.Select(s => s.className).ToList();
        }

        private static string TableClass(PlayerView v, int player)
        {
            if (player < 0 || v.flow == null) return null;
            Deck.Rules.Flow.SeatV s = v.flow.seats.FirstOrDefault(x => x.player == player);
            return s != null && !string.IsNullOrEmpty(s.classId) ? ArcanaAuthority.ToArcana(s.classId) : null;
        }
    }
}
