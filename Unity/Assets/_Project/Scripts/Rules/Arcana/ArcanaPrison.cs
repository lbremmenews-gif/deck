using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Arcana
{
    /// <summary>
    /// « La prison de Guantanamen » en combat (Loïc, 24 décembre : « les joueurs doivent décider qui mettre en prison et que ce joueur est bloqué
    /// jusqu'à qu'on change d'étage […] ou jusqu'à qu'on aille chercher la clé »). Le déroulé (le vote, la clé) est dans ArcanaGame.Prison.cs.
    ///
    /// « Bloqué » ne veut pas dire « spectateur ». Le prisonnier n'a plus ni son jeu, ni ses reliques, ni ses fioles : tout l'attend au greffe,
    /// intact. Depuis sa cellule il joue chaque tour avec les cartes de la prison. Rien ne l'atteint, ni ange ni allié : si tous les
    /// autres tombent, le combat est perdu, même s'il va très bien.
    /// </summary>
    public static partial class ArcanaContent
    {
        public const string PrisonStyle = "prison";
        /// Le jeu de la cellule : quatre assiettes, trois concerts, deux parloirs.
        public static readonly string[] PrisonDeck =
        {
            "assiette_volante", "assiette_volante", "assiette_volante", "assiette_volante",
            "concert_de_barreaux", "concert_de_barreaux", "concert_de_barreaux", "parloir", "parloir"
        };

        /// Sans classe, jamais proposées en souvenir : seul le prisonnier les a en main, le temps de sa peine.
        private static void PrisonCards(ArcanaCatalog c)
        {
            Card(c, "", Rarity.Rare, PrisonStyle, "assiette_volante", "Assiette Volante", 1, CardKind.Attaque, Aim.Enemy, "{0} dégâts.",
                new Fx { Op = Op.Damage, Amount = 6 }).Scene = "Le héros en pyjama rayé lance son assiette entre deux barreaux ; un ange la prend en pleine auréole.";
            Card(c, "", Rarity.Rare, PrisonStyle, "concert_de_barreaux", "Concert de Barreaux", 1, CardKind.Parade, Aim.None, "TOUS tes alliés gagnent {0} Armure.",
                new Fx { Op = Op.Armor, Amount = 3, Sel = Sel.OtherHeroes }).Scene = "Le héros en pyjama rayé frotte sa tasse contre les barreaux, l'air d'un grand chef d'orchestre.";
            Card(c, "", Rarity.Rare, PrisonStyle, "parloir", "Le Parloir", 0, CardKind.Parade, Aim.Other, "Un allié gagne {0} énergie.",
                new Fx { Op = Op.Energy, Amount = 1 }).Scene = "Deux combinés, une vitre : le héros en pyjama rayé chuchote un plan à un allié qui prend des notes.";
        }
    }

    public sealed partial class ArcanaCombat
    {
        private const string PrisonHelp = "Il se bat depuis sa cellule avec les cartes de la prison. Rien ne l'atteint, ni ange ni allié. Il sort avec la clé, ou à l'étage suivant.";
    }

    public sealed partial class ArcanaRun
    {
        /// Pour la mesure : combats joués depuis la cellule.
        public int CellFights;
        /// Le siège du prisonnier (-1 : la prison est vide).
        public int Prisoner => Party.FindIndex(l => l.InPrison);

        /// Le prisonnier tel qu'il entre en combat : lui-même, avec les cartes de la prison. Son vrai jeu, ses reliques et ses fioles ne bougent pas.
        private HeroLoadout CellLoadout(HeroLoadout l) => new HeroLoadout
        {
            ClassId = l.ClassId, Name = l.Name, Possessed = l.Possessed, Hp = l.Hp, MaxHp = l.MaxHp, RobotLimb = l.RobotLimb, Belly = l.Belly, InPrison = true,
            Deck = ArcanaContent.PrisonDeck.Select(id => new CardInst { Def = Catalog.Cards[id] }).ToList()
        };

        /// Deux reliques au plus pour un joueur resté dehors : des reliques ordinaires, que personne ne porte et qu'il peut utiliser. Rend celles qu'il a reçues.
        public List<string> GivePrisonRelics(int player, int count)
        {
            var got = new List<string>();
            for (int i = 0; i < count; i++)
            {
                string id = JudgeRelic(player);
                if (id == null || !GiveRelic(player, id)) break;
                got.Add(id);
            }
            return got;
        }
    }
}
