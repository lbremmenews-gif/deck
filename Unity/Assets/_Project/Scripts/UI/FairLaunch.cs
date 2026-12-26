using System;
using System.Linq;
using Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// Essayer la fête foraine sans jouer jusqu'à elle (demande de Loïc du 21 décembre : « trouver un moyen que je puisse tester la fête
    /// foraine »). « -foire » ouvre une partie seule sur la grande carte et la mène tout de suite à la fête, quatre stands tirés au sort ;
    /// « -foire-stands tir,queue,tape,train » (ids de FairRules.Ids, ou numéros 1 à 20) fixe les stands ; « -foire-heros crapaud » choisit le
    /// héros (le Rat sinon). Ce n'est pas un argument « -deck- » : c'est le vrai jeu, robots au rythme normal ; seuls les films sont coupés
    /// (l'intro passerait par-dessus la fête). Branché dans OnlineGame.BuildTitle (saute l'accueil) et LocalGameController.Start (OpenFair).
    /// </summary>
    public static class FairLaunch
    {
        private static readonly string[] Heroes = { "rat", "crapaud", "hibou", "serpent", "poisson", "chien" };

        private static string[] Args()
        {
            try { return Environment.GetCommandLineArgs(); }
            catch (Exception) { return new string[0]; }
        }

        private static string After(string flag)
        {
            string[] a = Args();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == flag) return a[i + 1];
            return null;
        }

        public static bool Requested => Args().Contains("-foire");

        /// <summary>« -minijeu ouija » (ou statue, garde, cassette, mandela, zone51, radio, pape, chambre, champ, etables, machin, seau, passager, cube, bois, chaine, tricycle, borgne, sacre, manon : les ids de LiveGame.Ids) : ouvre ce mini-jeu tout de suite. Null : rien de demandé.
        /// « -foire-heros » choisit aussi le héros.</summary>
        public static string LiveGame
        {
            get
            {
                string id = (After("-minijeu") ?? "").Trim().ToLowerInvariant();
                return Array.IndexOf(Deck.Rules.Flow.LiveGame.Ids, id) >= 0 ? id : null;
            }
        }

        public static string Hero
        {
            get
            {
                string h = After("-foire-heros");
                h = h != null ? h.Trim().ToLowerInvariant() : "rat";
                return Heroes.Contains(h) ? h : "rat";
            }
        }

        /// <summary>Les stands voulus (indices du catalogue), ou null : quatre au hasard, comme dans une vraie partie.</summary>
        public static int[] Stands()
        {
            string s = After("-foire-stands");
            if (string.IsNullOrEmpty(s)) return null;
            var list = s.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(x => x.Trim().ToLowerInvariant())
                .Select(x => int.TryParse(x, out int n) ? n - 1 : Array.IndexOf(FairRules.Ids, x))
                .Where(i => i >= 0 && i < FairRules.Stands).Distinct().Take(4).ToArray();
            return list.Length > 0 ? list : null;
        }
    }
}
