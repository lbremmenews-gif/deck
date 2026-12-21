using System;

namespace Deck.Authority
{
    /// <summary>Ce qu'un joueur demande à l'hôte. L'hôte valide tout : une intention n'est qu'une demande.</summary>
    public enum IntentKind
    {
        PlayCard = 0,       // A = carte (instance), B = cible (unité, -1 si aucune)
        EndTurn = 1,
        TakeReward = 2,     // S1 = carte proposée, S2 = carte du deck remplacée
        SkipReward = 3,
        UpgradeReward = 4,  // S1 = carte du deck à améliorer
        ChoosePath = 5,     // A = index du chemin
        ChooseEvent = 6,    // A = index de l'option
        ChooseCamp = 7,     // A = CampChoice, S1 = carte à forger
        UsePower = 8,       // A = ShadowKind, B = héros visé (unité), C = monstre (Murmure)
        Vote = 9,           // A = joueur soupçonné (-1 : fiche blanche)
        /// Partie complète (ArcanaAuthority) : une intention du déroulé, telle quelle.
        /// A = Deck.Rules.Flow.IntentKind, B, C, D = ses paramètres a, b, c.
        Flow = 10
    }

    [Serializable]
    public sealed class PlayerIntent
    {
        public int playerId;
        public int kind;
        public int a = -1;
        public int b = -1;
        public int c = -1;
        public int d = -1;
        public string s1 = "";
        public string s2 = "";

        public IntentKind Kind => (IntentKind)kind;

        public static PlayerIntent Of(int playerId, IntentKind kind, int a = -1, int b = -1, int c = -1, string s1 = "", string s2 = "")
            => new PlayerIntent { playerId = playerId, kind = (int)kind, a = a, b = b, c = c, s1 = s1 ?? "", s2 = s2 ?? "" };

        /// Une intention du déroulé complet (vote, hôtel, boutique, Marteau, Melchisédech…).
        public static PlayerIntent Flow(int playerId, Deck.Rules.Flow.IntentKind kind, int a = -1, int b = -1, int c = -1)
            => new PlayerIntent { playerId = playerId, kind = (int)IntentKind.Flow, a = (int)kind, b = a, c = b, d = c };

        /// Un tracé sur la carte du chapitre (Deck.Rules.Flow.IntentKind.MapDraw = 16) : les points, en pixels de la maquette 1920 × 1080, « x,y,x,y… ».
        public static PlayerIntent MapDraw(int playerId, System.Collections.Generic.IList<int> pts)
            => new PlayerIntent { playerId = playerId, kind = (int)IntentKind.Flow, a = 16, s1 = string.Join(",", pts) };

        /// <summary>« Le Tri » : je prends le paquet « pack » (Deck.Rules.Flow.IntentKind.TakeReward = 4) et je sors moi-même ces cartes.
        /// Les places voyagent dans s1 : 0..n-1 = une carte de mon jeu (view.deck), n + k = la k-ième carte du paquet.</summary>
        public static PlayerIntent TakePackSorted(int playerId, int pack, System.Collections.Generic.IList<int> places)
            => new PlayerIntent { playerId = playerId, kind = (int)IntentKind.Flow, a = 4, b = pack, c = -1, d = -1, s1 = string.Join(",", places) };

        /// <summary>« Le Grand Oubli » au bazar de Salem (Deck.Rules.Flow.IntentKind.Buy = 9) : l'article « item », et les places des cartes
        /// gardées dans mon deck (view.deck), exactement ShopItemV.keep. Elles voyagent dans s1, « 0,3,4… ».</summary>
        public static PlayerIntent Keep(int playerId, int item, System.Collections.Generic.IList<int> places)
            => new PlayerIntent { playerId = playerId, kind = (int)IntentKind.Flow, a = 9, b = item, c = -1, d = -1, s1 = string.Join(",", places) };

        /// <summary>Le possédé glisse une piste sous la porte d'un joueur (IntentKind.Plant = 33) : mesure, forme, n° du combat dans s1.</summary>
        public static PlayerIntent Plant(int playerId, int target, int stat, int form, int fight)
            => new PlayerIntent { playerId = playerId, kind = (int)IntentKind.Flow, a = 33, b = target, s1 = stat + "," + form + "," + fight };

        /// <summary>Tribunal : une fiche écrite de ma main (genre, joueur, joueur, réponse), voyage dans s1 comme un tracé.</summary>
        public static PlayerIntent DeposeWritten(int playerId, int kind, int a, int b, int answer)
            => new PlayerIntent { playerId = playerId, kind = (int)IntentKind.Flow, a = 22, b = -2, s1 = kind + "," + a + "," + b + "," + answer };
    }
}
