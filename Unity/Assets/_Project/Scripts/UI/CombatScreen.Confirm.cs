using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    // Confort (21 décembre) : dans le menu Échap du combat, QUITTER LE JEU et NOUVELLE PARTIE perdaient la partie en cours au premier
    // clic. Le premier clic arme le bouton (« SÛR ? CLIQUE ENCORE », petit bruit de papier), le second agit. Rien d'autre ne bouge.
    public sealed partial class CombatScreen
    {
        /// <summary>Le bouton demande un second clic avant d'agir. Le menu refermé puis rouvert le désarme (il est reconstruit).</summary>
        private void ConfirmTwice(Button b, string armedLabel, Action go)
        {
            if (b == null || go == null) return;
            bool armed = false;
            TextMeshProUGUI t = b.GetComponentInChildren<TextMeshProUGUI>(true);
            b.onClick.RemoveAllListeners();
            b.onClick.AddListener(() =>
            {
                if (armed) { go(); return; }
                armed = true;
                Sfx.Play("clic");
                if (t != null) t.text = armedLabel;
            });
        }
    }
}
