using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules.Arcana;

namespace Deck.Rules.Flow
{
    /// Un événement tel qu'une page le montre : son nom et son récit.
    [Serializable]
    public sealed class PageEventV
    {
        public string id = "";
        public string name = "";
        public string text = "";
    }

    /// <summary>
    /// Une Page du Livre telle que l'écran la montre (fin de partie quand on vient de la gagner, Collection) : numéro, titre, la ligne
    /// écrite dessus et ce qu'elle ouvre. Une seule de ces trois listes est remplie, selon kind.
    /// </summary>
    [Serializable]
    public sealed class PageV
    {
        public int number;
        public string roman = "";
        public string title = "";
        public string lore = "";
        public string kind = "";            // cartes, reliques ou evenements
        public string classId = "";         // page de cartes : le héros
        public List<CardV> cards = new List<CardV>();
        public List<RelicV> relics = new List<RelicV>();
        public List<PageEventV> events = new List<PageEventV>();
    }

    public sealed partial class ArcanaGame
    {
        /// <summary>La page n (1 à ArcanaPages.Count) pour l'écran, sans partie en cours ; null hors des pages.</summary>
        public static PageV PageOf(int n, ArcanaCatalog cat = null)
        {
            PageDef p = ArcanaPages.Page(n);
            if (p == null) return null;
            return new ArcanaGame(cat ?? ArcanaContent.Build(), 1).Page(p);
        }

        /// <summary>Toutes les pages, de la première à la dernière (pour la Collection).</summary>
        public static List<PageV> PagesOf(ArcanaCatalog cat = null)
        {
            var g = new ArcanaGame(cat ?? ArcanaContent.Build(), 1);
            return ArcanaPages.All.Select(g.Page).ToList();
        }

        private PageV Page(PageDef p)
        {
            var v = new PageV
            {
                number = p.Number, roman = ArcanaPages.Roman(p.Number), title = p.Title, lore = p.Lore, classId = p.ClassId ?? "",
                kind = p.Kind == PageKind.Cartes ? "cartes" : p.Kind == PageKind.Reliques ? "reliques" : "evenements"
            };
            foreach (string id in p.Items)
                switch (p.Kind)
                {
                    case PageKind.Cartes: v.cards.Add(CardOf(Cat.Cards[id], v.cards.Count)); break;
                    case PageKind.Reliques: v.relics.Add(RelicOf(Cat.Relics[id], true)); break;
                    default:
                        VoteEvent ev = Cat.Events[id];
                        v.events.Add(new PageEventV { id = ev.Id, name = ev.Name ?? "", text = ev.Text ?? "" });
                        break;
                }
            return v;
        }
    }
}
