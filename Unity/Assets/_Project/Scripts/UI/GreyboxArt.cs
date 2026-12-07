using UnityEngine;

namespace Deck.UI
{
    /// <summary>
    /// Les images et matériaux de la DA utilisés par l'interface greybox (remplis par la scène).
    /// Sans eux, l'interface reste fonctionnelle en simples aplats.
    /// </summary>
    public sealed class GreyboxArt : MonoBehaviour
    {
        public Material paper;     // Deck/PaperBackground
        public Material cardInk;   // Deck/CardInk
        public Material vfx;       // Deck/PowerVfx

        public Texture2D rat, crapaud, hibou, serpent;
        public Texture2D gabriel, roue, seraphin, cherubin, melchisedech, possede;

        /// <summary>Carte d'un héros d'après le nom de sa classe (affiché ou identifiant).</summary>
        public Texture2D HeroCard(string className, out int vfxKind)
        {
            string c = (className ?? "").ToLowerInvariant();
            if (c.StartsWith("bouffon")) { vfxKind = 0; return rat; }
            if (c.StartsWith("guerrier")) { vfxKind = 1; return crapaud; }
            if (c.StartsWith("pr")) { vfxKind = 2; return hibou; }
            if (c.StartsWith("mage")) { vfxKind = 3; return serpent; }
            vfxKind = -1;
            return null;
        }

        /// <summary>Carte du Paradis d'un ennemi : le boss final est Melchisédech, les autres sont répartis de façon stable.</summary>
        public Texture2D EnemyCard(int unitId, string name, bool boss)
        {
            if (boss) return melchisedech;
            switch (((unitId % 4) + 4) % 4)
            {
                case 0: return gabriel;
                case 1: return roue;
                case 2: return seraphin;
                default: return cherubin;
            }
        }
    }
}
