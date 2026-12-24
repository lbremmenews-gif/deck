using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// L'atelier de la Taupe (24 décembre, « trop austère ») : le fond des écrans de l'hôtel où l'on choisit une carte de son deck, à la place de la
    /// page crème. Une couleur par écran : bleu pour améliorer, sauge pour tamponner, violet pour oublier. L'enclume n'est là que pour améliorer.
    /// Images (atelier_etabli, atelier_enclume, atelier_marteau) et maquette : Docs/maquette-vfx/atelier.js, qui lit les mesures Ws… ci-dessous.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private const float WsBenchY = 892f;                                                         // le dessus de l'établi
        private const float WsRays = 0.1f, WsRaysSize = 2700f, WsRaysX = 1550f, WsRaysY = 430f;      // les rayons partent des cartes « avant / après »
        private const float WsAnvilX = 1420f, WsAnvilY = 802f, WsAnvilW = 280f, WsAnvilH = 152f;
        private const float WsHammerX = 1690f, WsHammerY = 838f, WsHammerW = 170f, WsHammerH = 116f;
        private static readonly Color[] WsWalls = { UiKit.Hex(0x2f548f), UiKit.Hex(0x42694a), UiKit.Hex(0x5d4585) };
        private static readonly Color WsGold = UiKit.Hex(0xf0c04a);

        /// <summary>Le mur, ses rayons (centrés sur raysX) et l'établi. hue : 0 bleu (améliorer, avec l'enclume), 1 sauge (tamponner), 2 violet (oublier).</summary>
        private void Workshop(int hue, float raysX)
        {
            Color wall = WsWalls[Mathf.Clamp(hue, 0, WsWalls.Length - 1)];
            Image flat = Img(_phase, "__aucun", "Mur de l'atelier"); flat.sprite = null; flat.color = wall; flat.raycastTarget = true;
            PlaceTL(flat.rectTransform, -400f, 0f, StageW + 800f, StageH + 400f);
            Image rays = Img(_phase, "notes_rayons", "Rayons"); rays.raycastTarget = false;
            if (rays.sprite == null) rays.enabled = false;
            rays.color = UiKit.Glow(wall, WsRays);
            Place(rays.rectTransform, raysX, WsRaysY, WsRaysSize, WsRaysSize);
            RectTransform rrt = rays.rectTransform;
            _fezAnim.Add(now =>
            {
                if (rrt == null) return false;
                rrt.localEulerAngles = new Vector3(0f, 0f, Mathf.Floor(now * 8f) * 0.15f % 360f);
                return true;
            });
            Image bench = Img(_phase, "atelier_etabli", "Établi"); bench.raycastTarget = false;
            PlaceTL(bench.rectTransform, 0f, WsBenchY - 10f, StageW, StageH - WsBenchY + 10f);
            if (bench.sprite == null) bench.enabled = false;
            if (hue != 0) return;
            Image anvil = ToyPiece(_phase, "atelier_enclume", WsAnvilX, WsAnvilY, WsAnvilW, WsAnvilH, 0.5f, 1f);
            Image hammer = ToyPiece(_phase, "atelier_marteau", WsHammerX, WsHammerY, WsHammerW, WsHammerH, 0.06f, 0.88f);
            if (anvil == null || hammer == null) return;
            ToyHit(anvil, "enclume", "marteau", 0.8f, null, 0.14f);
            ToyHit(hammer, "enclume", "marteau", 0.8f, null, 0.14f);
            ToyAnim(hammer.rectTransform, null, "enclume", ToyMove.Strike);
        }
    }
}
