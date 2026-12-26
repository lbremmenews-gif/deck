using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Authority;
using UnityEngine;

namespace Deck.UI
{
    /// <summary>
    /// Les films dessinés (FilmPlayer) côté table : l'intro muette une fois par partie, juste après la cinématique de la possession
    /// (et, pour le possédé, après « j'accepte » sur l'écran de son rôle) ; la fusion au début du combat final, à la place de l'entracte.
    /// La Délivrance (le possédé démasqué au tribunal ou au Jugement) passe dès que les règles l'annoncent, avant le compte rendu ;
    /// de même les deux films du pacte du Diable (celui qui signe, puis toute la table en quittant l'hôtel).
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

        /// <summary>Le film de la Délivrance dure 10,8 s : le décompte de la boule de voyance attend (comme pour l'intro).</summary>
        public const float DeliveranceBallHold = 12f;
        /// <summary>Melchisedec a changé d'hôte : sa cinématique attend son tour (NewHostTurn).</summary>
        private bool _newHostWaits;

        /// <summary>Pour les essais : films de la Délivrance lancés sur cet écran, et le nom du dernier.</summary>
        public int DebugDeliveranceFilms { get; private set; }
        public string DebugDeliveranceFilm { get; private set; } = "";

        /// <summary>Pour les essais : l'intro de cette partie a été lancée ou écartée.</summary>
        public bool IntroFilmDone => _introFilmDone;

        private void FilmsForNewGame()
        {
            _introFilmDone = false;
            DebugIntroBeforePossession = false;
            _fusionFilmDone = false;
            _newHostWaits = false;
            FilmPlayer.Stop();
        }

        /// <summary>
        /// Partie reprise d'une sauvegarde où ce joueur a déjà joué : il a vu l'intro et lu son rôle, le jeu reprend là où il était
        /// (24 décembre : l'intro puis la cinématique du rôle repassaient avant de rendre la main).
        /// </summary>
        public void StartAlreadySeen(int seat)
        {
            _introFilmDone = true;
            _cinema = CinemaState.Done;
            _revealSeen.Add(seat);
        }

        /// <summary>
        /// À chaque image : l'intro part au début de la partie, AVANT la cinématique qui désigne le possédé (demande de Loïc du 12 décembre :
        /// « après la sélection des personnages la cinématique se lance, puis la cinématique qui choisit le traître, puis le jeu commence »).
        /// Avant, c'était l'inverse : la possession, le rôle à lire, puis l'intro. Une fois par partie et par écran.
        /// </summary>
        private void TickFilms()
        {
            if (_introFilmDone || !Application.isPlaying) return;
            PlayerView v = _view;
            if (v == null) return;
            if (v.over || !FilmPlayer.Enabled) { _introFilmDone = true; return; }
            if (_cinema == CinemaState.Playing || _entracte != null || FilmPlayer.Playing) return;
            _introFilmDone = true;
            // partie déjà entamée (retour après une coupure, partie chargée) : pas d'intro
            // sur la grande carte, le premier étage (le Jardin) a déjà chapterOrder 1 : on regarde l'étage et les pas faits
            // (l'hôte d'une partie à 2 perdait l'intro quand sa cinématique finissait après le passage au Jardin, 11 déc.)
            bool started = v.hasFlow && v.flow != null && (v.flow.grid != null && v.flow.grid.on ? v.flow.grid.floor > 0 || v.flow.grid.totalSteps > 0 : v.flow.chapterOrder > 0);
            // le rôle a déjà été montré aussi : sa cinématique ne repasse pas (24 décembre) ; le possédé relit son rôle, il l'accepte d'un clic
            if (started && _cinema == CinemaState.NotPlayed) _cinema = CinemaState.Done;
            if (v.phase == "Combat" || started) return;
            if (FilmPlayer.Play(FilmNames.Intro(TableClasses(v)), AfterIntroFilm))
            {
                DebugIntroBeforePossession = _cinema == CinemaState.NotPlayed;
                // le décompte de la boule attend l'intro, puis la cinématique de la possession qui la suit
                ArcanaAuthority.BallClock.HoldUntil = Mathf.Max(ArcanaAuthority.BallClock.HoldUntil, Time.unscaledTime + IntroBallHold + Deck.Vfx.PossessionCinematic.Duration + 2f);
            }
        }

        /// <summary>Pour les essais : l'intro de cette partie est partie avant la cinématique de la possession.</summary>
        public bool DebugIntroBeforePossession { get; private set; }

        /// <summary>L'intro est finie ou passée : la cinématique qui désigne le possédé prend la suite.</summary>
        private void AfterIntroFilm()
        {
            MaybeStartCinematic();
            Redraw();
        }

        /// <summary>Vrai tant que l'intro du début de partie n'a pas rendu la main : la cinématique de la possession et le rôle attendent.</summary>
        private bool IntroHoldsTheStart => Application.isPlaying && (!_introFilmDone || (FilmPlayer.Playing && FilmPlayer.Current.StartsWith("intro_", StringComparison.Ordinal)));

        /// <summary>Début du combat final : le possédé sort de sa carte et fusionne avec Melchisédech. Faux s'il n'y a pas de film à jouer.</summary>
        private bool PlayFusionFilm(PlayerView v)
        {
            if (_fusionFilmDone || v == null || !v.hasFlow || v.flow == null || v.flow.combat == null || !v.flow.combat.final) return false;
            _fusionFilmDone = true;
            string possessed = TableClass(v, v.flow.combat.bossPlayer);
            return possessed != null && FilmPlayer.Play(FilmNames.Fusion(TableClasses(v), possessed), null);
        }

        /// <summary>
        /// Le possédé est démasqué au tribunal ou au Jugement (ligne publique « film_delivrance » des règles, siège du délivré) :
        /// son film (une version par table et par démasqué) part avant que l'écran de combat lise les mêmes lignes, si bien que leurs
        /// bruitages se taisent et que le compte rendu se dessine dessous. Le film ne montre jamais le nouvel hôte ; sa cinématique
        /// de possession vient après le film et le compte rendu (NewHostTurn). Rien sans fichier, ni pendant les essais (FilmPlayer.Enabled).
        /// </summary>
        private void DeliveranceFilm(PlayerView v, IReadOnlyList<EventLine> fresh)
        {
            if (!Application.isPlaying || v == null || v.over || fresh == null || fresh.Count == 0) return;
            EventLine l = fresh.LastOrDefault(x => x.kind == Deck.Rules.Flow.ArcanaGame.DeliveranceFilm && x.targetId >= 0);
            if (l == null) return;
            string freed = TableClass(v, l.targetId);
            string name = freed != null ? FilmNames.Delivrance(TableClasses(v), freed) : null;
            if (name == null || !FilmPlayer.Play(name, Redraw)) return;
            DebugDeliveranceFilms++;
            DebugDeliveranceFilm = name;
            ArcanaAuthority.BallClock.HoldUntil = Mathf.Max(ArcanaAuthority.BallClock.HoldUntil, Time.unscaledTime + DeliveranceBallHold);
        }

        /// <summary>
        /// Le Diable de la chambre 145 a vendu la place du possédé (ArcanaGame.Devil.cs). Celui qui signe voit tout de suite son pacte
        /// (ligne privée « film_pacte_signe », son siège en cible : la version de son héros), puis la cinématique de la possession et son rôle,
        /// qui attendent la fin du film. En quittant l'hôtel, toute la table voit « film_pacte » (ligne publique, personne en cible) :
        /// quelqu'un a signé, à la place du possédé, sans jamais dire qui ; l'avis « Le pacte » se dessine dessous.
        /// </summary>
        private void PactFilm(PlayerView v, IReadOnlyList<EventLine> fresh)
        {
            if (!Application.isPlaying || v == null || v.over || fresh == null || fresh.Count == 0) return;
            EventLine own = fresh.LastOrDefault(x => x.kind == Deck.Rules.Flow.ArcanaGame.PactSignFilm && x.targetId >= 0);
            string name = null;
            if (own != null)
            {
                string hero = TableClass(v, own.targetId);
                name = hero != null ? FilmNames.PacteSigne(hero) : null;
            }
            else if (fresh.Any(x => x.kind == Deck.Rules.Flow.ArcanaGame.PactFilm)) name = FilmNames.Pacte(TableClasses(v));
            if (name == null || !FilmPlayer.Play(name, Redraw)) return;
            DebugPactFilms++;
            DebugPactFilm = name;
            ArcanaAuthority.BallClock.HoldUntil = Mathf.Max(ArcanaAuthority.BallClock.HoldUntil, Time.unscaledTime + PactBallHold);
        }

        /// <summary>
        /// Le Coup d'État (Napoléon a vendu la place de Chef à l'hôtel, ArcanaGame.Suite.cs ; demande de Loïc du 13 décembre à 23 h 16 :
        /// « une animation qui annonce qu'il y a un nouveau chef si quelqu'un paye Napoléon ») : en revenant sur la carte, toute la table voit
        /// coup_d_etat_&lt;classe de l'acheteur&gt; (6,6 s), juste avant l'avis « Coup d'État » qui se dessine dessous. Les règles ouvrent l'avis
        /// avec la ligne « lieu » de clé « coup_d_etat » ; l'acheteur est le Chef de l'étage à ce moment-là (Grid.Appoint).
        /// </summary>
        private void CoupFilm(PlayerView v, IReadOnlyList<EventLine> fresh)
        {
            if (!Application.isPlaying || v == null || v.over || fresh == null || fresh.Count == 0 || v.flow == null || v.flow.grid == null) return;
            if (!fresh.Any(x => x.kind == "lieu" && x.key == "coup_d_etat")) return;
            string hero = TableClass(v, v.flow.grid.chief);
            string name = hero != null ? "coup_d_etat_" + hero : null;
            if (name == null || !FilmPlayer.Has(name) || !FilmPlayer.Play(name, Redraw)) return;
            DebugCoupFilms++;
            DebugCoupFilm = name;
            ArcanaAuthority.BallClock.HoldUntil = Mathf.Max(ArcanaAuthority.BallClock.HoldUntil, Time.unscaledTime + CoupBallHold);
        }

        /// <summary>Le film du Coup d'État dure 6,6 s : la boule de voyance du nouveau Chef attend.</summary>
        public const float CoupBallHold = 8f;

        /// <summary>Pour les essais : films du Coup d'État lancés sur cet écran, et le nom du dernier.</summary>
        public int DebugCoupFilms { get; private set; }
        public string DebugCoupFilm { get; private set; } = "";

        /// <summary>Le film du pacte pour la table dure 10,9 s (celui de l'acheteur 8,8 s) : la boule de voyance attend.</summary>
        public const float PactBallHold = 12f;

        /// <summary>Pour les essais : films du pacte lancés sur cet écran, et le nom du dernier.</summary>
        public int DebugPactFilms { get; private set; }
        public string DebugPactFilm { get; private set; } = "";

        /// <summary>Un film qui retient la cinématique de la possession : la Délivrance, ou le pacte (celui de l'acheteur la précède).</summary>
        private static bool DeliveranceFilmOn => FilmPlayer.Playing
            && (FilmPlayer.Current.StartsWith("delivrance_", StringComparison.Ordinal) || FilmPlayer.Current.StartsWith("pacte_", StringComparison.Ordinal));

        /// <summary>
        /// Une chose à la fois : le film de la Délivrance ou le trophée de la Révélation, puis la page qui raconte ce qui vient d'arriver, et quand on l'a
        /// lue, la cinématique du nouvel hôte. Avant (parties jouées comme un joueur, 26 décembre), elle couvrait la page, qui revenait après elle.
        /// À la fin de l'image : elle part dans celle même où la page se ferme (l'écran du dessous se voyait un instant).
        /// </summary>
        private void NewHostTurn()
        {
            if (_newHostWaits && !DeliveranceFilmOn && (_combat == null || !(_combat.TrophyOpen || _combat.PageOpen)))
            {
                _newHostWaits = false;
                PossessionCinematic(_view);
            }
            if (_combat != null) _combat.HostWaits = _newHostWaits || CinematicPlaying || (_overlay != null && _overlay.childCount > 0);   // son rôle à lire compris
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
