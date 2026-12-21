using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Arcana
{
    /// <summary>
    /// Les codes de triche de la bêta (demande de Loïc du 21 décembre 2026 : « un cheat code menu… où on peut cliquer pour débloquer
    /// automatiquement le chien, le poisson, tout ce qui est débloquable », pour que les bêta-testeurs puissent tout essayer).
    ///
    /// La triche est une feuille posée PAR-DESSUS ce que le joueur a gagné, jamais mélangée à lui : l'enlever rend exactement la
    /// progression d'avant, et les victoires gagnées pendant qu'elle est posée comptent quand même. Fichier du joueur : triches.txt
    /// (« poisson,chien,pages »), tenu par l'écran (Profile).
    /// </summary>
    public sealed class Cheats
    {
        public const string PagesKey = "pages";

        private readonly List<string> _on = new List<string>();

        /// Tout ce qui se débloque dans le jeu : les héros cachés, puis les Pages du Livre.
        public static IEnumerable<string> Keys => ArcanaContent.UnlockClasses.Concat(new[] { PagesKey });

        public bool Any => _on.Count > 0;
        public bool Has(string key) => key != null && _on.Contains(key);

        /// Pose ou enlève une triche. Vrai si quelque chose a changé ; un mot inconnu ne fait rien.
        public bool Set(string key, bool on)
        {
            if (key == null || !Keys.Contains(key) || Has(key) == on) return false;
            if (on) _on.Add(key); else _on.Remove(key);
            return true;
        }

        public void Clear() => _on.Clear();

        /// Les Pages du Livre ouvertes, triche comprise, pour un joueur qui en a gagné « earned ».
        public int Pages(int earned) => Has(PagesKey) ? ArcanaPages.Count : earned;

        /// Lit triches.txt. Un fichier vide, abîmé ou d'une autre version ne pose que ce qui se reconnaît.
        public static Cheats Parse(string saved)
        {
            var c = new Cheats();
            foreach (string s in (saved ?? "").Split(new[] { ',', ';', ' ', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries))
                c.Set(s.Trim().ToLowerInvariant(), true);
            return c;
        }

        public string Format() => string.Join(",", Keys.Where(Has));
    }
}
