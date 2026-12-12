using UnityEngine;

namespace Deck.Net
{
    /// <summary>
    /// Le tampon de version du jeu : la date et l'heure du dernier « build », écrites dans Resources/build.txt juste avant de le fabriquer
    /// (voir Editor/BuildStampWriter). L'hôte et ses invités doivent avoir le même : sinon les deux jeux ne se comprennent pas.
    /// </summary>
    public static class BuildStamp
    {
        private static string _value;

        public static string Value
        {
            get
            {
                if (_value != null) return _value;
                TextAsset t = Resources.Load<TextAsset>("build");
                _value = t != null && !string.IsNullOrWhiteSpace(t.text) ? t.text.Trim() : "sans tampon";
                return _value;
            }
        }
    }
}
