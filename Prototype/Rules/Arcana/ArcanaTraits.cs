using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Arcana
{
    /// Points d'accroche pour les comportements propres à chaque ange (fil des monstres).
    /// Le moteur des cartes appelle ces méthodes aux bons moments ; elles ne font rien tant qu'aucun ange ne s'en sert.
    /// Règle de partage : ce fichier, ArcanaBestiary.cs, et dans les autres fichiers MonsterTurn / DoMove / HitHero /
    /// SetIntents / MoveText / AddFoe sont au fil des monstres. Resolve / Apply / HitFoe et les cartes sont au fil du combat.
    public sealed partial class ArcanaCombat
    {
        /// Un héros vient de jouer une carte (avant ses effets). Ex. : un ange qui punit les Parades ou compte les cartes.
        private void TraitOnCardPlayed(HeroUnit h, CardInst c, FoeUnit target) { }

        /// Faux : cette carte ne peut pas être jouée maintenant (ex. : un ange qui interdit un genre de carte, ou qu'un héros ne peut pas viser).
        private bool TraitAllowsPlay(HeroUnit h, CardInst c, FoeUnit target) => true;

        /// Les dégâts qu'un ange va subir d'un héros, avant son Armure. Renvoie les dégâts modifiés (ex. : en vol, moitié ; intangible, 1).
        private int TraitOnFoeHit(HeroUnit h, FoeUnit f, int damage, bool attack) => damage;

        /// Après le coup : dégâts réellement perdus (ex. : épines, réveil d'un dormeur, division à mi-vie).
        private void TraitAfterFoeHit(HeroUnit h, FoeUnit f, int dealt, bool attack) { }

        /// Un ange vient de frapper un héros : dégâts réellement perdus (ex. : un ange qui prend goût au sang).
        private void TraitOnHeroHurt(FoeUnit f, HeroUnit t, int dealt) { }

        /// Un ange vient de tomber (après le saut de ses Présages).
        private void TraitOnFoeDeath(FoeUnit f) { }

        /// Début de tour, après le choix des intentions et la pioche des héros.
        private void TraitOnRoundStart() { }

        /// Tous les héros ont fini, avant les Brûlures et le tour des anges.
        private void TraitOnHeroPhaseEnd() { }

        /// Une Voix sans auteur vient de porter (du possédé ou d'un ange).
        private void TraitOnVoice(ShadowOp op, int targetId) { }
    }
}
