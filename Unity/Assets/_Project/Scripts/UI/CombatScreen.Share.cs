using System.Collections.Generic;
using System.Linq;
using Deck.Authority;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// La pastille du carnet (barre du haut) : elle passe au rouge et bat quand un billet arrive sous ma porte, sans annonce (règle du
    /// 8 décembre), jusqu'à ce que j'ouvre le tableau d'enquête.
    /// « Montrer une fiche » à un autre joueur, qui vivait ici, est retiré : Loïc, 22 décembre (« je t'avais dit d'enlever le truc de montrer
    /// des fiches »). Chacun lit son propre carnet et dit ce qu'il veut de vive voix.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private int _unreadSeat = -1;                // le siège dont le carnet a une fiche qu'il n'a pas encore vue
        private Image _carnetBadge;
        private TextMeshProUGUI _carnetBadgeN;

        /// <summary>Tests : la pastille du carnet est rouge pour le siège affiché.</summary>
        public bool DebugCarnetUnread => _v != null && _unreadSeat == _v.playerId;

        /// <summary>Appelé à chaque vue (RenderFlow) avec les lignes neuves.</summary>
        private void WatchCarnet(PlayerView v, IReadOnlyList<EventLine> newLines)
        {
            if (v == null || newLines == null) return;
            if (newLines.Any(l => l.kind == "fiche" && l.targetId == v.playerId && l.vfx == "billet")) MarkUnread(v.playerId);
        }

        private void MarkUnread(int seat)
        {
            _unreadSeat = seat;
            PaintCarnetBadge();
        }

        /// <summary>Ouvrir le tableau d'enquête : la fiche est vue, la pastille redevient dorée.</summary>
        private void MarkCarnetRead()
        {
            if (_v != null && _unreadSeat == _v.playerId) _unreadSeat = -1;
            PaintCarnetBadge();
        }

        /// <summary>Retenue par CarnetIcon à chaque dessin de la barre du haut.</summary>
        private void KeepCarnetBadge(Image badge, TextMeshProUGUI n)
        {
            _carnetBadge = badge; _carnetBadgeN = n;
            PaintCarnetBadge();
        }

        private void PaintCarnetBadge()
        {
            if (_carnetBadge == null) return;
            bool red = DebugCarnetUnread;
            _carnetBadge.color = red ? UiKit.Red : TopGold;
            if (_carnetBadgeN != null) _carnetBadgeN.color = red ? UiKit.Cream : UiKit.Ink;
            if (!red) _carnetBadge.rectTransform.localScale = Vector3.one;
        }

        /// <summary>À chaque image.</summary>
        private void TickCarnetBadge()
        {
            float now = Time.realtimeSinceStartup;
            // la pastille rouge bat doucement tant que la fiche n'est pas vue
            if (_carnetBadge != null && DebugCarnetUnread)
            {
                float s = 1f + 0.14f * Mathf.Max(0f, Mathf.Sin(now * 5f));
                _carnetBadge.rectTransform.localScale = new Vector3(s, s, 1f);
            }
        }
    }
}
