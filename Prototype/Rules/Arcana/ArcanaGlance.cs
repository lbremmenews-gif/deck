using System.Text.RegularExpressions;

namespace Deck.Rules.Arcana
{
    /// Ce qu'une carte de la main fait, en un coup d'œil : ses dégâts et son Armure, lus dans la phrase du moment (« 7 dégâts, 2 fois. » donne « 7×2 »).
    /// Au repos, la main ne montre que le haut des cartes : l'écran pose ces chiffres sur l'image (CombatScreen.Glance.cs). Dans le doute, rien.
    public static class ArcanaGlance
    {
        private const RegexOptions O = RegexOptions.CultureInvariant | RegexOptions.IgnoreCase;
        // un chiffre qui s'ajoute (« +3 dégâts »), qui dépend d'autre chose (« 2 dégâts par Brûlure ») ou que je subis (« perds 3 Armure ») n'est pas la valeur de la carte
        private const string Before = @"(?<![+\d−-])(?<!perds? )(?<!subis )(?<!reçois )(?<!coûte )(?<!rend )(?<!X fois )";
        private const string After = @"\b(?! (?:de plus|de moins|en plus|en moins|par |pour chaque|à chaque|chaque fois|X fois))";
        private static readonly Regex Hit = new Regex(Before + @"(\d+) dégâts?" + After + @"(?: à [^.,;:]*)?(?:,? (\d+|deux|trois|quatre) fois)?(?<plus>, \+\d+ par [^.]*sur la cible)?", O);
        // un pouvoir qui attend quelque chose : son chiffre ne sort pas quand on la joue
        private static readonly Regex Waits = new Regex(@"^\s*(chaque |à la fin |au début |quand |pendant |tu fais |tes |ton )", O);
        private static readonly Regex Guard = new Regex(Before + @"(\d+) Armure" + After, O);

        public static string Damage(string text) => Read(Hit, text);
        public static string Armor(string text) => Read(Guard, text);

        /// « 7 », « 7×2 », ou « 4+ » quand la cible peut faire monter le chiffre ; vide si la carte ne fait rien de tel tout de suite.
        private static string Read(Regex rx, string text)
        {
            if (string.IsNullOrEmpty(text) || Waits.IsMatch(text)) return "";
            Match m = rx.Match(text);
            if (!m.Success || m.Groups[1].Value == "0") return "";
            string times = m.Groups[2].Value.ToLowerInvariant();
            times = times == "deux" ? "2" : times == "trois" ? "3" : times == "quatre" ? "4" : times;
            return m.Groups[1].Value + (times.Length > 0 && times != "1" ? "×" + times : "") + (m.Groups["plus"].Success ? "+" : "");
        }

        /// Le total d'une étiquette (« 7×2 » : 14), pour savoir si elle a monté ou baissé ; 0 si elle est vide.
        public static int Total(string label)
        {
            int total = 0;
            foreach (Match m in Regex.Matches(label ?? "", @"\d+")) total = total == 0 ? int.Parse(m.Value) : total * int.Parse(m.Value);
            return total;
        }
    }
}
