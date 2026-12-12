using Deck.Authority;

namespace Deck.UI
{
    /// <summary>
    /// Ce que la cinématique « la possession » montre à un joueur, tiré de SA seule vue.
    /// Le traître voit le sort tomber sur sa carte (_Reveal = 1, _Chosen = sa classe) ;
    /// un loyal voit l'œil chercher puis se refermer sans choisir (_Reveal = 0, _Chosen = 0 pour tous les loyaux) :
    /// ses paramètres ne dépendent donc de rien qui touche au traître. La durée est la même pour tous.
    /// </summary>
    public readonly struct PossessionPlan
    {
        public readonly float Reveal;
        public readonly int Chosen;
        public readonly bool TraitorText;

        private PossessionPlan(float reveal, int chosen, bool traitorText)
        {
            Reveal = reveal;
            Chosen = chosen;
            TraitorText = traitorText;
        }

        /// <summary>Le même plan, la carte désignée à une autre place de la planche (planche propre à la table : GreyboxUI.CinemaAtlas).</summary>
        public PossessionPlan WithChosen(int slot) => new PossessionPlan(Reveal, slot, TraitorText);

        public static PossessionPlan For(PlayerView view)
        {
            if (view == null || !view.isTraitor) return new PossessionPlan(0f, 0, false);
            return new PossessionPlan(1f, ClassIndex(view.className), true);
        }

        /// <summary>Place de la carte de la classe dans la planche des héros : 0 rat (bouffon), 1 crapaud (guerrier), 2 hibou (prêtre), 3 serpent (mage).</summary>
        public static int ClassIndex(string className)
        {
            string c = (className ?? "").ToLowerInvariant();
            if (c.StartsWith("bouffon")) return 0;
            if (c.StartsWith("guerrier")) return 1;
            if (c.StartsWith("pr")) return 2;
            if (c.StartsWith("mage")) return 3;
            return 0;
        }

        public override string ToString() => "reveal=" + Reveal + " chosen=" + Chosen + " text=" + (TraitorText ? "traître" : "loyal");
    }
}
