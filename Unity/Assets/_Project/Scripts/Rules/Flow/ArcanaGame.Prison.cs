using System.Collections.Generic;
using System.Linq;
using Deck.Rules.Arcana;

namespace Deck.Rules.Flow
{
    /// <summary>
    /// « La prison de Guantanamen » (Loïc, 24 décembre : « c'est un test, je ne sais pas si je vais le garder […] les joueurs doivent décider qui
    /// mettre en prison et que ce joueur est bloqué jusqu'à qu'on change d'étage […] ou jusqu'à qu'on aille chercher la clé qui est à un autre
    /// endroit de la carte. En échange de ça, les joueurs qui ne sont pas dans la prison obtiennent 2 améliorations de cartes et 2 reliques »,
    /// puis : « Il est possible de choisir de ne mettre personne en prison »).
    ///
    /// Une fois par partie au plus, à la place d'un mystère. La table vote un nom, ou refuse : personne n'entre, personne ne gagne rien.
    /// Le prisonnier vote et parle toujours, mais en combat il joue depuis sa cellule avec les cartes de la prison (Arcana/ArcanaPrison.cs).
    /// Il sort quand la table entre sur la case de la Clé (marquée pour tous), à l'étage suivant, devant Melchisédech, ou si le possédé se révèle.
    /// Un possédé en prison n'ouvre aucun œil en combat et ne peut pas se révéler ; ses sabotages de la carte restent.
    ///
    /// Pour couper l'événement : FlowOptions.Prison (enlever « Prison = true » de FlowOptions.GrandMap()).
    /// </summary>
    public sealed partial class ArcanaGame
    {
        public const string PrisonPlace = "prison", PrisonName = "La prison de Guantanamen", CleName = "La Clé";
        public const int PrisonUpgrades = 2, PrisonRelics = 2;
        /// Tant qu'elle n'est pas sortie, un mystère sur PrisonOdds est la prison (0 : jamais, pour les essais au clic écrits sur des graines d'avant).
        public static int PrisonOdds = 2;
        /// Réglage des robots : ils vont chercher la clé quand elle est à ce nombre de pas, ou moins.
        public static int BotsCleDist = 6;
        /// Pour la mesure : prisons rencontrées, joueurs enfermés, clés prises.
        public int PrisonsSeen, PrisonsFilled, KeysTaken;
        private bool _gPrisonDone;

        /// Le siège du prisonnier (-1 : la prison est vide).
        public int Prisoner => Run.Prisoner;
        private bool PrisonDue => Opt.Prison && PrisonOdds > 0 && !_gPrisonDone && N >= 3 && Prisoner < 0 && Grid.CanPlaceCle;

        public static string PrisonText => "Celui qui y entre se bat depuis sa cellule, sans son jeu, jusqu'à la clé ou l'étage suivant. Chacun des autres reçoit "
            + PrisonRelics + " reliques et " + PrisonUpgrades + " cartes améliorées.";

        private void StartPrison()
        {
            _gPrisonDone = true;
            PrisonsSeen++;
            var opts = new List<string>();
            for (int i = 0; i < N; i++) opts.Add(NameOf(i));
            opts.Add("Refuser : personne n'est enfermé, personne ne gagne rien.");
            StartPlace(PrisonPlace, PrisonName, PrisonText, opts);
        }

        /// La table a voté : who est un siège, ou N (« Refuser »).
        private void CloseCell(int who)
        {
            if (who >= N)
            {
                Info(PrisonName, new[] { "La table refuse. La cellule reste vide, et la clé reste au clou." }, "prison_refus");
                return;
            }
            PrisonsFilled++;
            Run.Party[who].InPrison = true;
            MapCase cle = Grid.PlaceCle();
            var changes = new List<DeckChangeV>();
            var lines = new List<string> { NameOf(who) + " entre en prison." };
            var tiles = new List<TileV>
            {
                HeroTile(who, "En prison", "Il se bat depuis sa cellule, avec les cartes de la prison."),
                cle == null ? null : PictureTile("case_cle", CleName, "À " + Pas(GrandMap.Dist(cle, Grid.Pos)) + " d'ici", "Elle est sur la carte. L'étage suivant le libère aussi.")
            };
            if (cle != null) lines.Add("La clé est marquée sur la carte, à " + Pas(GrandMap.Dist(cle, Grid.Pos)) + " d'ici.");
            for (int i = 0; i < N; i++)
            {
                if (i == who) continue;
                UpgradeSome(i, PrisonUpgrades, changes);
                List<string> got = Run.GivePrisonRelics(i, PrisonRelics);
                foreach (Relic r in got.Select(id => Cat.Relics[id]))
                {
                    lines.Add(NameOf(i) + " reçoit « " + r.Name + " ». " + r.Text);
                    tiles.Add(RelicTile(r, NameOf(i), i));
                }
                int missing = PrisonRelics - got.Count;
                if (missing <= 0) continue;
                // plus aucune relique à sa taille : des pièces à la place
                Run.Party[i].Gold += missing * Cat.Balance.JudgeGold;
                lines.Add(NameOf(i) + " reçoit " + missing * Cat.Balance.JudgeGold + " pièces.");
            }
            _events.Add(new FlowEvent { kind = "prison", text = NameOf(who) + " entre en prison.", target = who, key = "prison_ferme" });
            Notice(PrisonName, lines);
            Tiles(tiles.ToArray());
            Narrate("prison_ferme");
            // les cartes améliorées se lisent ensuite, dans leur propre message (ArcanaGame.Changes.cs)
            if (changes.Count > 0) ChangesNotice(PrisonName, "Voici les cartes améliorées.", changes);
            GridResume();
        }

        /// La table entre sur la case de la Clé.
        private void TakeCle()
        {
            int who = Prisoner;
            if (who < 0) { GridResume(); return; }
            KeysTaken++;
            Run.Party[who].InPrison = false;
            Grid.Cle = null;
            _events.Add(new FlowEvent { kind = "prison_ouvre", text = NameOf(who) + " sort de prison.", target = who, key = "prison_ouvre" });
            Info(CleName, new[] { "Elle pendait à un clou, bien en vue.", NameOf(who) + " sort de prison et retrouve son jeu, ses reliques et ses fioles." }, "prison_ouvre");
        }

        /// Le prisonnier sort sans la clé : nouvel étage, Melchisédech, ou Révélation.
        private void OpenPrison()
        {
            Grid?.DropCle();
            int who = Prisoner;
            if (who < 0) return;
            Run.Party[who].InPrison = false;
            string line = NameOf(who) + " sort de prison et retrouve son jeu, ses reliques et ses fioles.";
            _events.Add(new FlowEvent { kind = "prison_ouvre", text = line, target = who, key = "prison_ouvre" });
            Say("lieu", line, 0, -1, "prison_ouvre");
        }

        /// Le vote d'un robot : un loyal met à l'abri le joueur le plus blessé (rien ne l'atteint en cellule), et refuse une fois sur quatre ;
        /// le possédé enferme un autre joueur, le mieux portant.
        public static int PrisonVote(FlowView v, Rng rng)
        {
            if (v.possessed)
                return v.seats.Where(s => s.player != v.player).OrderByDescending(s => s.hp * 100 / System.Math.Max(1, s.maxHp)).ThenBy(s => s.player).First().player;
            if ((v.grid.totalSteps + v.grid.floor) % 4 == 0) return v.grid.options.Count - 1;
            return v.seats.OrderBy(s => s.hp * 100 / System.Math.Max(1, s.maxHp)).ThenBy(s => s.player).First().player;
        }
    }
}
