using System.Collections.Generic;
using System.Linq;
using Deck.Authority;
using Deck.Rules.Flow;
using UnityEngine;

namespace Deck.UI
{
    /// <summary>
    /// La mémoire des événements d'une partie à l'autre, gardée dans PlayerPrefs sur l'ordinateur de l'hôte (retour de Loïc du
    /// 19 décembre : « j'ai l'impression de toujours voir les mêmes events »). Les ArcanaGame.EventMemory derniers événements vus ne
    /// ressortent pas tant qu'il en reste d'autres. Arm() avant chaque ArcanaAuthority.NewGame d'une vraie partie ; Disarm() pour les
    /// essais et les captures, qui doivent rejouer la même partie avec la même graine.
    /// </summary>
    public static class EventMemory
    {
        private const string Key = "evenements_vus";
        private static List<string> _before = new List<string>();

        public static List<string> Load()
            => PlayerPrefs.GetString(Key, "").Split(',').Where(x => x.Length > 0).ToList();

        public static void Arm()
        {
            // le test au clic rejoue des parties écrites d'avance : pas de mémoire pour lui
            if (ClickTest.DirFromArgs() != null) { Disarm(); return; }
            _before = Load();
            ArcanaAuthority.RecentEvents = new List<string>(_before);
            ArcanaAuthority.EventsShownChanged = Save;
        }

        public static void Disarm()
        {
            ArcanaAuthority.RecentEvents = null;
            ArcanaAuthority.EventsShownChanged = null;
        }

        private static void Save(IReadOnlyList<string> shown)
        {
            PlayerPrefs.SetString(Key, string.Join(",", ArcanaGame.Remember(_before, shown)));
            PlayerPrefs.Save();
        }
    }
}
