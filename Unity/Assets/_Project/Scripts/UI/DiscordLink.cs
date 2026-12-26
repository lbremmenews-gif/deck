using TMPro;
using UnityEngine;

namespace Deck.UI
{
    /// <summary>
    /// Le lien vers le Discord du jeu (Loïc, 25 décembre : « ajoute dans le jeu un bouton pour rejoindre le Discord »).
    /// Une seule adresse pour tout le jeu : l'invitation permanente et publique. Celle des testeurs est privée, elle ne va jamais ici.
    /// La page s'ouvre dans le navigateur, qui passe la main à l'application Discord si elle est installée.
    /// Les boutons : TitleMenu.Discord.cs (les menus) et CombatScreen.Pause.cs (Échap, pendant une partie en ligne).
    /// </summary>
    public static class DiscordLink
    {
        public const string Url = "https://discord.gg/myTv5FXJMW";

        /// <summary>Pour les essais : combien de fois un bouton a demandé la page depuis le lancement.</summary>
        public static int Asked { get; private set; }

        private static float _askedAt = -10f;

        /// <summary>
        /// Ouvre l'invitation. Le mot du bouton devient « said » quelques secondes : selon l'ordinateur, la page peut s'ouvrir derrière le jeu.
        /// Un essai (lancé avec un argument « -deck-… ») compte le clic, mais n'ouvre rien sur la machine qui le joue.
        /// </summary>
        public static void Open(TextMeshProUGUI word, string said)
        {
            if (Time.unscaledTime - _askedAt < 1f) return; // un double clic n'ouvre pas deux pages
            _askedAt = Time.unscaledTime;
            Asked++;
            Debug.Log("[DISCORD] invitation demandée : " + Url);
            if (!TitleMenu.TestLaunch()) Application.OpenURL(Url);
            if (word != null) DiscordWord.Say(word, said);
        }
    }

    /// <summary>Le mot d'un bouton Discord après le clic : il dit où regarder, puis redevient ce qu'il était.</summary>
    internal sealed class DiscordWord : MonoBehaviour
    {
        private const float Stay = 4f;
        private TextMeshProUGUI _word;
        private string _was;
        private float _until, _size;

        /// <summary>
        /// Le mot tient dans sa boîte, à « most » au plus. Sa taille est posée ici : quand TextMeshPro la choisissait seul, « REJOINDRE LE DISCORD »
        /// dépassait de vingt points sur le PC (26 décembre) et touchait la couture de la plaque. Sept pour cent de marge : il mesure un peu court.
        /// </summary>
        public static void Fit(TextMeshProUGUI word, float most)
        {
            word.enableAutoSizing = false;
            word.fontSize = most;
            float need = word.Measure(word.text).x * 1.07f, room = word.rectTransform.rect.width;
            if (need > room && room > 0f) word.fontSize = Mathf.Max(12f, most * room / need);
        }

        public static void Say(TextMeshProUGUI word, string said)
        {
            var d = word.GetComponent<DiscordWord>();
            if (d == null) { d = word.gameObject.AddComponent<DiscordWord>(); d._word = word; d._was = word.text; d._size = word.fontSize; }
            d._until = Time.unscaledTime + Stay;
            word.text = said;
            if (!word.enableAutoSizing) Fit(word, d._size);
        }

        private void Update()
        {
            if (Time.unscaledTime < _until) return;
            _word.text = _was;
            if (!_word.enableAutoSizing) _word.fontSize = _size;
            Destroy(this);
        }
    }
}
