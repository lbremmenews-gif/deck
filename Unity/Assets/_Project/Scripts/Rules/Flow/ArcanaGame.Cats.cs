using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules.Arcana;

namespace Deck.Rules.Flow
{
    /// <summary>
    /// « La Boîte de Schrödinger » (Loïc, 26 décembre : « j'aimerais bien un événement qui fait que toutes les cartes du jeu, comme dans la vidéo
    /// TikTok, soient remplacées par des chats et que ça fasse une petite modification visuelle, pas forcément autre chose. Si, ça pourrait
    /// être une petite modification »).
    ///
    /// Une boîte ronronne dans un vieux laboratoire. La table vote : l'ouvrir, ou la refermer. Les chats sortent de toute façon, et jusqu'à la fin de l'étage toutes
    /// les cartes de la partie sont des chats : l'écran change leurs images (CardChats/), leurs noms, leurs coûts et leurs effets ne bougent pas.
    /// La petite modification : un chat retombe sur ses pattes. Le premier héros qui tombe se relève, une fois (Arcana/ArcanaCats.cs).
    /// À l'étage suivant les chats s'en vont ; il en reste un sur une carte de chacun, jusqu'à la fin de la partie (une image, rien d'autre).
    ///
    /// Une fois par partie au plus, en début d'étage pour que ça dure quelques combats, et pas deux parties de suite.
    /// Pour couper l'événement : FlowOptions.Cats (enlever « Cats = true » de FlowOptions.GrandMap()).
    /// </summary>
    public sealed partial class ArcanaGame
    {
        public const string CatsPlace = "boite", CatsName = "La Boîte de Schrödinger", CatsOutName = "Des chats partout", CatsMemory = "lieu_boite";
        public const string CatsText = "Dans un vieux laboratoire, une boîte ronronne. L'étiquette : « Chat mort et vivant. Ne pas vérifier. »";
        public static readonly string[] CatsOptions = { "Ouvrir la boîte", "Refermer la boîte" };
        /// Tant qu'elle n'est pas sortie, un mystère à choix sur CatsOdds est la boîte, dans les CatsSteps premiers pas d'un étage (0 : jamais, pour
        /// les essais au clic écrits sur des graines d'avant).
        public static int CatsOdds = 1, CatsSteps = 8;
        /// Elle ne revient pas tant qu'elle est dans les CatsRest derniers événements vus par cette table (deux ou trois parties).
        public const int CatsRest = 24;
        /// Pour la mesure : boîtes ouvertes, et combats joués avec des chats.
        public int CatsSeen;
        private bool _gCatsDone;

        /// Un dé à part (LiveDice) : quand la boîte ne sort pas, le reste de la partie ne change pas d'un cheveu.
        private bool CatsDue => Opt.Cats && CatsOdds > 0 && !_gCatsDone && _fights >= 1 && Grid.Steps <= CatsSteps
            && !(Opt.RecentEvents ?? new List<string>()).Skip(Math.Max(0, (Opt.RecentEvents?.Count ?? 0) - CatsRest)).Contains(CatsMemory)
            && LiveDice(23).Next(CatsOdds) == 0;

        private void StartCats()
        {
            _gCatsDone = true;
            if (!_eventsShown.Contains(CatsMemory)) _eventsShown.Add(CatsMemory);
            StartPlace(CatsPlace, CatsName, CatsText, CatsOptions);
        }

        /// La table a voté. Les chats sortent dans les deux cas : personne n'a jamais fait obéir un chat.
        private void CatsOut(bool opened)
        {
            CatsSeen++;
            Run.Cats.On = true; Run.Cats.Life = true;
            _events.Add(new FlowEvent { kind = "chats", text = "Toutes les cartes sont des chats.", target = -1, key = "chats_sortent" });
            Info(CatsOutName, new[]
            {
                opened ? "Le chat est vivant. Tous les autres aussi." : "Trois tours de ruban. Le chat sort par l'autre côté, avec tous les autres.",
                "Jusqu'à la fin de l'étage, toutes les cartes sont des chats. Elles font la même chose qu'avant.",
                "Un chat retombe sur ses pattes : le premier héros qui tombe se relève avec " + ArcanaCombat.CatLifeHp + " PV."
            }, "chats_sortent");
        }

        /// Un nouvel étage : les chats s'en vont. Un seul reste chez chacun, couché sur une carte gagnée en route (sinon sur une carte de départ).
        private void CatsLeave()
        {
            if (!Run.Cats.On) return;
            Run.Cats.On = false; Run.Cats.Life = false;
            Rng dice = LiveDice(29);
            foreach (HeroLoadout l in Run.Party)
            {
                List<string> own = l.Deck.Where(c => c.Def.Kind != CardKind.Malediction).Select(c => c.Def.Id).Distinct().ToList();
                List<string> won = l.Deck.Where(c => c.Def.Kind != CardKind.Malediction && c.Def.Rarity != Rarity.Depart).Select(c => c.Def.Id).Distinct().ToList();
                if (won.Count > 0) own = won;
                l.CatCard = own.Count > 0 ? own[dice.Next(own.Count)] : "";
            }
            const string line = "Les chats sont partis. Un seul est resté, sur une carte de chacun.";
            _events.Add(new FlowEvent { kind = "chats_partent", text = line, target = -1, key = "chats_partent" });
            Say("lieu", line, 0, -1, "chats_partent");
        }
    }
}
