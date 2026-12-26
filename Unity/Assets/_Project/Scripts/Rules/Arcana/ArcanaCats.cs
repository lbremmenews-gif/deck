using System;

namespace Deck.Rules.Arcana
{
    /// « La Boîte de Schrödinger » (Flow/ArcanaGame.Cats.cs) : ce que les chats laissent à la table. Le même objet pour la partie et pour ses
    /// combats, pour qu'une vie prise ne revienne jamais, même si le combat ne va pas à son terme (une Révélation l'interrompt).
    public sealed class CatLuck
    {
        /// Toutes les cartes sont des chats. L'écran change leurs images ; aucune ne fait autre chose qu'avant.
        public bool On;
        /// Un chat retombe sur ses pattes : le premier héros qui tombe se relève (ArcanaCombat.CatLifeHp). Une fois.
        public bool Life;
    }

    public sealed partial class ArcanaRun
    {
        public readonly CatLuck Cats = new CatLuck();
    }

    public sealed partial class ArcanaCombat
    {
        /// Neuf vies, donc 9 PV.
        public const int CatLifeHp = 9;
        public CatLuck Cats;
        /// Pour la mesure : combien de fois un héros est retombé sur ses pattes dans ce combat.
        public int CatLandings;

        /// Un héros vient de tomber à 0 PV pendant que les cartes sont des chats : il se relève tout de suite, une seule fois pour toute la table.
        /// Plus aucun coup d'ange ne l'atteint avant le tour suivant : ils frappent tout le monde, il retomberait aussitôt.
        /// Pas pendant une Révélation : les deux camps y ont leur propre compte (ArcanaDuel.cs).
        private bool LandsOnFeet(HeroUnit h)
        {
            if (Cats == null || !Cats.Life || Duel != null || h.Cell) return false;
            Cats.Life = false; CatLandings++;
            h.Hp = Math.Min(h.MaxHp, CatLifeHp);
            h.Gage = 0; h.Burn = 0; h.DarkBubble = 0;   // ce qui le tuait ne le tue pas une deuxième fois
            h.CatRound = Round;
            Emit(AEvent.Revived, actor: h.Id, target: h.Id, amount: h.Hp, vfx: "neuf_vies", text: h.Name + " retombe sur ses pattes, avec " + h.Hp + " PV.");
            return true;
        }
    }
}
