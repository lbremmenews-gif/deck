using UnityEngine;

namespace Deck.UI
{
    /// <summary>Réglages du son du joueur, gardés dans PlayerPrefs : volumes et fréquence de la voix off (appliquée par l'hôte).</summary>
    public static class SoundSettings
    {
        public const string MusicKey = "son_musique", VoiceKey = "son_voix", SfxKey = "son_bruitages", ReaderKey = "lecteur_frequence";

        /// <summary>2 = souvent, 1 = parfois, 0 = jamais. L'hôte le lit en créant la partie.</summary>
        public static int ReaderFrequency
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(ReaderKey, 2), 0, 2);
            set { PlayerPrefs.SetInt(ReaderKey, Mathf.Clamp(value, 0, 2)); PlayerPrefs.Save(); }
        }

        /// <summary>Les volumes enregistrés avant que le jeu ait des oreilles (11 décembre) ont été réglés sans rien entendre : remis par défaut une fois.</summary>
        private const string EarsKey = "son_oreilles_v1";

        public static void Load()
        {
            if (PlayerPrefs.GetInt(EarsKey, 0) == 0)
            {
                PlayerPrefs.DeleteKey(MusicKey); PlayerPrefs.DeleteKey(VoiceKey); PlayerPrefs.DeleteKey(SfxKey);
                PlayerPrefs.SetInt(EarsKey, 1);
                PlayerPrefs.Save();
            }
            MusicPlayer.Volume = PlayerPrefs.GetFloat(MusicKey, MusicPlayer.Volume);
            Narrator.Volume = PlayerPrefs.GetFloat(VoiceKey, Narrator.Volume);
            Sfx.Volume = PlayerPrefs.GetFloat(SfxKey, Sfx.Volume);
        }

        public static float Get(int which) => which == 0 ? MusicPlayer.Volume : which == 1 ? Narrator.Volume : Sfx.Volume;

        public static void Set(int which, float v)
        {
            v = Mathf.Clamp01(Mathf.Round(v * 10f) / 10f);
            if (which == 0) { MusicPlayer.Volume = v; PlayerPrefs.SetFloat(MusicKey, v); }
            else if (which == 1) { Narrator.Volume = v; PlayerPrefs.SetFloat(VoiceKey, v); }
            else { Sfx.Volume = v; PlayerPrefs.SetFloat(SfxKey, v); }
            PlayerPrefs.Save();
        }
    }
}
