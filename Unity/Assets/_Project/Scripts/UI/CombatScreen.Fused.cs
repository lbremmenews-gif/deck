using System;
using System.Collections.Generic;
using Deck.Authority;
using UnityEngine;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// Le combat final : la carte de Melchisédech montre l'animal du possédé, qui a enfilé ses habits vides (le film de fusion le montre
    /// juste avant). Demande de Loïc du 9 décembre : « la carte de Melchisédech doit être différente en fonction de l'animal qui fusionne ».
    /// Planches Resources/CardFlips/flip_melchisedech_(classe).png, au format des autres (9 × 6 images de 384 × 600, repos puis coup),
    /// dessinées par Docs/maquette-vfx/cinematiques (node rendu.js flip tous) et lues à la demande. Le Fez garde la priorité.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private string _fusedClass = "";
        private static readonly Dictionary<string, Texture2D> FusedSheets = new Dictionary<string, Texture2D>();
        /// <summary>Pour les tests : la planche fusionnée posée sur Melchisédech (vide sinon).</summary>
        public string DebugFusedSheet = "";

        private void SyncFused(PlayerView v)
        {
            F.FlowView f = v != null && v.hasFlow ? v.flow : null;
            string cls = f != null && f.combat != null && f.combat.final && f.combat.bossPlayer >= 0 ? ClassOf(f, f.combat.bossPlayer) : "";
            _fusedClass = string.IsNullOrEmpty(cls) ? "" : ArcanaAuthority.ToArcana(cls);
        }

        /// <summary>La classe du possédé si cette unité est Melchisédech au combat final, sinon vide.</summary>
        private string FusedFor(UnitView u, string kind)
        {
            if (kind != "m" || _fusedClass.Length == 0 || u == null) return "";
            return string.Equals(u.defId, "diable", StringComparison.OrdinalIgnoreCase) ? _fusedClass : "";
        }

        private static Texture2D FusedSheet(string cls)
        {
            if (string.IsNullOrEmpty(cls)) return null;
            if (!FusedSheets.TryGetValue(cls, out Texture2D t) || t == null) { t = Resources.Load<Texture2D>("CardFlips/flip_melchisedech_" + cls); FusedSheets[cls] = t; }
            return t;
        }
    }
}
