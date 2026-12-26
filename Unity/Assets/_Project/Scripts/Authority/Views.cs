using System;
using System.Collections.Generic;

namespace Deck.Authority
{
    // Ce que l'hôte envoie à UN joueur. Tout est construit pour ce joueur seulement :
    // sa main, son deck, ses offres, son rôle. Jamais ceux des autres.
    // Champs publics et listes : sérialisable tel quel (JsonUtility).

    [Serializable]
    public sealed class CardView
    {
        public int instanceId;
        public string cardId;
        public string name;
        public string text;
        public int cost;
        public bool playable;
        public int targetKind; // 0 aucune, 1 ennemi, 2 allié, 3 soi
        public List<int> validTargets = new List<int>();
        public string cardClass = "neutre"; // rat, crapaud, hibou, serpent, neutre, malediction
        public string cardType = "";        // Attaque, Compétence, Pouvoir, Malédiction
        public string picto = "etoile";     // epee, croc, bouclier, oeil, goutte, flamme, crane, coeur, eclair, main, couronne, etoile, fleche
    }

    [Serializable]
    public sealed class UnitView
    {
        public int id;
        public int playerId = -1;
        public string name;
        public int hp;
        public int maxHp;
        public int block;
        public int marks;
        public bool alive;
        public bool taunting;
        public bool endedTurn;
        public string intent = "";
        public string owner = "";
        public string defId = "";
        // Intention structurée (ennemis, pendant le tour des joueurs) : attaque, defense, bonus, malus, inconnue ; vide sinon.
        public string intentKind = "";
        public int intentValue;
        public int intentHits = 1;
        public bool intentAll;
        public int intentTarget = -1;
    }

    [Serializable]
    public sealed class DeckCardView
    {
        public string cardId;
        public string name;
        public string text;
        public bool replaceable;
        public bool upgradable;
        public bool forgeable;
    }

    [Serializable]
    public sealed class OfferView
    {
        public string cardId;
        public string name;
        public string text;
        public int cost;
        public string cardClass = "neutre";
        public string cardType = "";
        public string picto = "etoile";
    }

    [Serializable]
    public sealed class OptionView
    {
        public int index;
        public string label;
        public string text = "";
        public bool allowed = true;
        /// <summary>Un pouvoir du possédé (une Voix) : les unités qu'il peut viser (ids des héros ou des anges). Vide ailleurs.</summary>
        public List<int> targets = new List<int>();
    }

    [Serializable]
    public sealed class SeatView
    {
        public int playerId;
        public string className;
        public bool repenti;
        public bool ready; // a déjà fait son choix (butin, chemin, événement, camp, vote) ; jamais lequel
    }

    [Serializable]
    public sealed class PlayerView
    {
        public int playerId = -1;
        public string className = "";
        public string phase = "";
        public string phaseLabel = "";
        public int chapter;
        public string chapterName = "";
        public int round;
        public int corruption;
        public int corruptionThreshold;
        public bool over;
        public string winner = "";

        public bool isTraitor;
        public bool repenti;
        public List<SeatView> seats = new List<SeatView>();

        public int myUnitId = -1;
        public int energy;
        public int maxEnergy;
        public int drawCount;
        public int discardCount;
        public bool endedTurn;
        public bool downed;
        public List<UnitView> heroes = new List<UnitView>();
        public List<UnitView> creatures = new List<UnitView>();
        public List<UnitView> monsters = new List<UnitView>();
        public List<CardView> hand = new List<CardView>();

        public List<DeckCardView> deck = new List<DeckCardView>();
        public int hp;
        public int maxHp;

        public bool rewardPending;
        public List<OfferView> rewardOffers = new List<OfferView>();

        public bool pathPending;
        public List<OptionView> pathOptions = new List<OptionView>();

        public bool eventPending;
        public string eventTitle = "";
        public string eventText = "";
        public List<OptionView> eventOptions = new List<OptionView>();

        public bool campPending;
        public List<OptionView> campOptions = new List<OptionView>();

        public bool votePending;
        public List<OptionView> voteCandidates = new List<OptionView>();

        // Rempli seulement pour le traître, pendant un combat.
        public int traitorCharges;
        public bool canUsePower;
        public List<OptionView> powers = new List<OptionView>();

        // Partie complète (ArcanaAuthority) : tout le déroulé, filtré pour ce joueur.
        // Les champs ci-dessus restent remplis pour l'écran de combat ; les nouveaux écrans lisent flow.
        public bool hasFlow;
        public string heroName = "";
        public string classId = "";
        public Deck.Rules.Flow.FlowView flow = new Deck.Rules.Flow.FlowView();
    }

    [Serializable]
    public sealed class EventLine
    {
        public string kind;
        public string text;
        // Pour les animations : unités concernées et quantité. La source n'est donnée que si le texte la nomme déjà.
        public int sourceId = -1;
        public int targetId = -1;
        public int amount;
        // Un coup (Damaged) : ce que l'Armure a paré. L'écran la fait descendre d'autant à l'impact.
        public int blocked;
        // Partie complète : clé de voix off ou de cinématique, effet visuel, carte jouée.
        public string key = "";
        public string vfx = "";
        public string card = "";
        // Coup d'un héros sur un ange (FlowContent.HitNames) : planche Resources/Hits/touche_<hit>, vide sinon.
        public string hit = "";
    }

    [Serializable]
    public sealed class EventBatch
    {
        public List<EventLine> lines = new List<EventLine>();
    }
}
