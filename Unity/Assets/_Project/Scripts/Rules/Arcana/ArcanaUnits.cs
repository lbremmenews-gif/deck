using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Arcana
{
    public enum AEvent
    {
        CombatStarted, RoundStarted, IntentSet, CardPlayed, Damaged, ArmorGained, Healed, MarkApplied, MarksConsumed,
        GrandArcane, Stunned, Weakened, Taunting, Drawn, CardAdded, Exhausted, Discarded, Buffed, Cursed, Seized,
        Downed, Revived, FoeDied, Voice, MonsterTurn, Purged, TurnEnded, Victory, Defeat, Error,
        /// « La Sonde » : la main d'un héros est montrée à toute la table (le texte de l'événement donne les noms des cartes).
        Probed,
        /// L'Armure qui tombe, au début du tour d'un héros ou quand un ange agit (ArmorLost, sans texte), et celle qu'une carte fait garder (ArmorKept, avec la raison).
        ArmorLost, ArmorKept,
        /// Un héros qui avait fini son tour le reprend (les autres jouaient encore).
        TurnResumed
    }

    public sealed class ArcanaEvent
    {
        public AEvent Kind;
        public Visibility Visibility = Visibility.Public;
        public int ForPlayer = -1;
        public int Actor = -1;
        public int Target = -1;
        public int Amount;
        /// Damaged : ce que l'Armure a paré de ce coup (elle a baissé d'autant). L'écran la fait descendre coup par coup.
        public int Blocked;
        /// Damaged, d'un héros sur un ange : les dégâts en trop, une fois ses PV à zéro.
        public int TooMuch;
        public string Card;
        public string Vfx;
        public string Text;
        /// La Révélation en duel : le rang de cette ligne parmi celles des deux combats (ArcanaDuel.NextSeq). 0 ailleurs.
        public long Seq;

        public override string ToString() => Text ?? Kind.ToString();
    }

    /// Une carte précise dans le deck d'un joueur (avec son amélioration et sa mention).
    public sealed class CardInst
    {
        public ArcanaCard Def;
        public bool Up;
        public Mention Mention;
        public int Kept;
        public int Bonus;
        public bool Token;
        /// Copie : coûte 0.
        public bool Free;
        /// Copie : disparaît à la fin du tour ou une fois jouée.
        public bool Ephemeral;
        /// Bonus de dégâts gagné pour toute la partie (Trophée).
        public int Perm;
        /// Atout piégé par le possédé au Conseil : la première fois qu'on le joue, il ne fait pas son effet et chaque héros perd des PV. Ensuite il est sain.
        public bool Trapped;
        /// Repêchée par le Poisson : elle coûte 0 jusqu'à la fin de ce tour.
        public bool FreeTurn;
        /// « Rodage » : combien de fois la carte a été jouée dans la partie (Def.BreakIn utilisations l'améliorent).
        public int Uses;

        public string Label => Def.Name + (Up ? "+" : "");
        public bool Retains => Def.Retain || (Mention != null && Mention.Kind == MentionKind.Veilleuse);
        /// Mention « Marquée » : toujours dans la main de départ d'un combat (ArcanaCombat.MarkedOnTop).
        public bool Marked => Mention != null && Mention.Kind == MentionKind.Marquee;
    }

    /// Un cierge du Hibou. Kind : 0 rouge (frappe), 1 blanc (protège), 2 noir (grossit, puis explose quand on le souffle).
    public sealed class Candle
    {
        public int Kind;
        public int Charge;
    }

    /// Une bulle du Poisson : elle flotte jusqu'au début de son prochain tour, puis éclate. Kind : 0 dégâts sur un ange (Target, sinon au hasard),
    /// 1 Armure pour un héros (Target), 2 dégâts à tous les anges.
    public sealed class Bubble
    {
        public int Kind;
        public int Amount;
        public int Target = -1;
    }

    public abstract class Fighter
    {
        public int Id;
        public string Name;
        public int Hp;
        public int MaxHp;
        public int Armor;
        public bool Alive => Hp > 0;
    }

    public sealed class HeroUnit : Fighter
    {
        public HeroClass Class;
        public bool Possessed;
        public int Voices;
        /// L'Œil qui frappe (les trois yeux de Melchisédech, ArcanaEyes.cs) : le tour où il a été désigné ; ce tour-là, les coups d'ange
        /// sur lui font +EvilEyePercent % (le double).
        public int EvilEyeRound = -1;
        /// Le tour où il est retombé sur ses pattes (ArcanaCats.cs) : plus aucun coup d'ange ne l'atteint avant le tour suivant.
        public int CatRound = -1;
        /// PV perdus ce combat par les cartes du héros lui-même (Saignée, Sang Brûlant...).
        public int SelfBled;
        /// « Le Ventre » : Bouchées avalées depuis le début de la PARTIE (HeroLoadout.Belly). Certaines cartes de la Gueule frappent plus fort avec lui.
        public int Belly;
        /// Le tour de sa dernière bouchée arrachée à un gardien (une seule par tour).
        public int BitRound = -1;
        public readonly List<CardInst> Deck = new List<CardInst>();
        public readonly List<CardInst> Draw = new List<CardInst>();
        public readonly List<CardInst> Hand = new List<CardInst>();
        public readonly List<CardInst> Discard = new List<CardInst>();
        public readonly List<CardInst> Exhausted = new List<CardInst>();
        public readonly Dictionary<PassiveKind, int> Powers = new Dictionary<PassiveKind, int>();
        public readonly List<Relic> Relics = new List<Relic>();
        /// Les fioles en poche (trois au plus). Publiques.
        public readonly List<Fiole> Fioles = new List<Fiole>();
        public readonly HashSet<int> AveuUsed = new HashSet<int>();
        public int Energy;
        public int EnergyNext;
        public int DrawNext;
        public int Force;
        public int TempForce;
        public int Thorns;
        /// Bouchées avalées ce tour (La Gueule). Tour où la Peau de Crapaud a déjà donné sa Force.
        public int Swallowed, SkinRound = -1;
        public int TempThorns;
        public int BurnOnHit;
        public bool Taunt;
        /// Le Hibou : false = prêtre de Lumière (ses cartes telles qu'écrites), true = prêtre d'Ombre
        /// (l'Armure et les soins de ses cartes deviennent des dégâts). Il y reste jusqu'à ce qu'une carte le fasse basculer.
        public bool Shadow;
        /// Cartes jouées en Ombre depuis qu'il y est entré : payées en Armure pour toute la table au retour en Lumière.
        public int ShadowPlays;
        /// L'ange que l'Ombre a désigné, tiré au hasard : les coups du Hibou en Ombre tombent sur lui. -1 : aucun.
        public int ShadowFoe = -1;
        public bool FormSwitched;
        /// Le héros qui, ce tour, encaisse à sa place les attaques des anges (Provocation). -1 : personne.
        public int GuardedBy = -1;
        /// La Porte : ce tour, les alliés ne peuvent rien jouer sur lui.
        public bool Sealed;
        /// L'Éclusier l'a mis de l'autre côté : au prochain tour, il sera séparé de ses alliés.
        public bool Isolated;
        /// La Moufle : ce tour, le coup qui le ferait tomber va à celui qui lui tient la main.
        public int HeldBy = -1;
        /// Neuf Heures : les cartes coupées, retirées du deck pour le reste de la partie.
        public readonly List<CardInst> Cut = new List<CardInst>();
        public bool RetainAll;
        public bool Ended;
        /// Il a fini son tour de lui-même : il peut le reprendre tant qu'un autre joue (ArcanaCombat.CanResumeTurn).
        public bool EndedByChoice;
        public bool FirstCardDone;
        public bool ExhaustedThisTurn;
        public bool AttackedThisTurn;
        public int CardsPlayed;
        public int AttacksPlayed;
        /// La Forge : ce que L'Épée a gagné pendant ce combat.
        public int Forge;
        /// Vrai quand « La Cuirasse » lui a déjà été donnée dans ce combat (Forge maximale : une seule fois).
        public bool CuirasseGiven;
        /// « Déjà-vu » (Les Backrooms) : combats qu'il lui reste à vivre deux fois (0 : il ne l'a pas). Public.
        /// Sa première carte de chaque tour est jouée deux fois ; le premier coup d'ange qu'il reçoit à chaque tour, il le reçoit deux fois.
        public int DejaVu;
        /// Le coup de ce tour est déjà revenu.
        public bool DejaVuHit;
        /// Un mouton de M se tient devant lui (mini-jeu « MAnon ») : il prendra le prochain coup d'ange à sa place.
        public bool Sheep;
        /// Bis : nombre de prochaines cartes jouées deux fois ce tour.
        public int EchoNext;
        /// Cartes créées dans sa main ce tour (Babioles, copies).
        public int CreatedThisTurn;
        /// Les cierges allumés, du plus ancien au plus récent, et la Flamme qui les renforce.
        public readonly List<Candle> Candles = new List<Candle>();
        public int Flame;
        /// Le familier du Serpent, s'il en a un.
        public FamiliarUnit Familiar;
        /// Pour l'enquête (publics, par combat) : tours finis où ce héros était le SEUL à ne pas avoir marqué un ange pour l'Assaut général ;
        /// Armure et soins donnés à un allié que la Main de Dieu montrait du doigt (une Garde compte pour 20).
        public int AssaultHeldUp;
        public int ShownCover;
        /// Sa main se joue à découvert : toute la table la voit jusqu'à la fin du combat (sous surveillance, ou L'Œil de la Taupe).
        public bool Open;
        /// Enfermé par l'Index de la Main de Dieu : tours restants (0 = libre). Il ne joue aucune carte et ne reçoit aucun coup.
        public int Jailed;
        /// En prison (événement « La prison de Guantanamen », ArcanaPrison.cs) : ni les anges ni les alliés ne l'atteignent, il n'est pas debout avec la table
        /// (AliveHeroes ne le compte pas), mais il joue son tour depuis sa cellule, avec les cartes de la prison.
        public bool Cell;
        public int RobotLimb = -1;
        /// « Le Bras droit » : son bras a été donné. Aucune énergie aux tours pairs, jusqu'à la Repousse.
        public bool LostArm;
        /// L'Armure gardée du tour précédent (0 : aucune), et le nom de la carte ou de la relique qui l'a fait garder.
        /// Ses PV en entrant dans ce combat : un soin de carte ne le remonte pas plus haut (Balance.HealOnlyFightWounds).
        public int StartHp;
        public int KeptArmor;
        public string KeptArmorBy;
        /// Pour l'enquête (public, par combat) : dégâts infligés à la Main pendant qu'un allié était enfermé, tant que la prise tenait.
        public int JailBreak;
        /// Le Poisson : ses bulles en l'air ; Glissant (coups d'ange qu'il esquivera).
        public readonly List<Bubble> Bubbles = new List<Bubble>();
        public int Slip;
        /// Le Chien : le Croc gagné pendant ce combat ; les alliés dont il a déjà suivi une Attaque ce tour ; les anges déjà mordus ce tour pour avoir blessé un allié.
        public int Fang;
        /// Ce que Melchisédech pose sur un héros avec ses cartes d'hôte (ArcanaHost.cs). Gage : il tombe dès que ses PV descendent à ce chiffre.
        /// Burn : Brûlures (à la fin de son tour, autant de dégâts, puis une de moins). DarkBubble : la bulle qui éclatera à la fin de son
        /// prochain tour ; DarkBubbleRound : le tour où elle a été soufflée (elle n'éclate pas ce tour-là).
        public int Gage, Burn, DarkBubble, DarkBubbleRound;
        public readonly HashSet<int> Followed = new HashSet<int>();
        public readonly HashSet<int> Avenged = new HashSet<int>();

        public int Power(PassiveKind k)
        {
            int v = Powers.TryGetValue(k, out int x) ? x : 0;
            if (Class.Innate == k && !Cell) v += Class.InnateValue;
            return v;
        }
        public bool Has(PassiveKind k) => Power(k) > 0;
    }

    public sealed class FoeUnit : Fighter
    {
        public Foe Def;
        public readonly int[] Marks = new int[4];
        /// Qui a marqué cet ange depuis le dernier Assaut général (une case par Marque, donc par classe).
        public readonly bool[] Tagged = new bool[4];
        public readonly HashSet<int> HitBy = new HashSet<int>();
        public int Force;
        public int Sap;
        public int Weak;
        public bool Stunned;
        public Move Intent;
        /// Le coup du schéma dont l'intention est tirée (la Main de Dieu le refait à chaque doigt replié).
        public Move Shape;
        public int IntentTarget = -1;
        public int PatternIndex;
        public bool Enraged;
        public int ExposedBy = -1;
        /// Gobé par ce héros (-1 : non) jusqu'au début du prochain tour : s'il meurt d'ici là, ce héros reçoit une Bouchée.
        /// Le Couteau Planté : qui l'a planté (-1 : personne), combien il fait par carte, et la carte elle-même (elle revient si l'ange meurt).
        public int KnifeBy = -1, Knife;
        public CardInst KnifeCard;
        public int RelayBy = -1;
        // ----- État des règles propres aux anges (ArcanaTraits.cs) -----
        /// Compteur lisible par la table : yeux ouverts, tours avant la fauche...
        public int Counter;
        /// Face ou posture du tour (Pendu à l'envers, face du Vivant, Lune noire).
        public int Mode;
        /// Le héros lié à cet ange (son reflet, son préféré). -1 : personne.
        public int Bound = -1;
        /// La Main de Dieu : dégâts qu'il reste à lui infliger pour qu'elle lâche le héros enfermé ; son coup du tour est annulé (doigt replié à temps).
        public int Cage;
        public bool Flinch;
        public bool Awake;
        public bool HitThisRound;
        public int HpAtRoundStart;
        public int BigHit;
        public int BigHitBy = -1;
        public int SummonsDone;
        public readonly Dictionary<int, int> DamageBy = new Dictionary<int, int>();
        /// La Proie du Chien : le héros qui l'a flairé (-1 : personne).
        public int PreyOf = -1;
        /// Melchisédech porté par le Crapaud ou le Poisson : Piquants (chaque Attaque qui le touche rend ce chiffre, jusqu'à son prochain tour)
        /// et Glissant (les prochaines Attaques contre lui passent à côté).
        public int Thorns, Slip;
    }

    public sealed class HeroLoadout
    {
        public string ClassId;
        public string Name;
        /// Le bagage pris au départ (StartBonus.Id), et le style qu'il a lancé (clé de Catalog.Styles). Null : pas encore choisi, ou aucun style.
        public string Bag;
        public string Style;
        /// « L'Enlèvement » : le membre arraché et remplacé par un membre robot. -1 : aucun ; 0 bras gauche, 1 bras droit, 2 jambe gauche, 3 jambe droite.
        /// Public : toute la table le voit sur la carte du héros.
        public int RobotLimb = -1;
        /// « Le Bras droit » (grande carte) : la table a donné son bras. Il n'a aucune énergie un tour sur deux (les tours pairs),
        /// jusqu'à ce que la table trouve la Repousse. Public : sa carte est déchirée à l'épaule.
        public bool LostArm;
        /// « La Boîte de Schrödinger » : les chats sont partis, un seul est resté, sur cette carte de son jeu (son identifiant). Une image, rien d'autre.
        public string CatCard = "";
        /// « La prison de Guantanamen » (grande carte) : la table l'a mis en prison. Jusqu'à sa sortie, il se bat depuis sa cellule (ArcanaPrison.cs). Public.
        public bool InPrison;
        public bool Possessed;
        /// « Le Ventre » du Serpent : Bouchées avalées depuis le début de la partie. Public : toute la table voit la bosse.
        public int Belly;
        public int Hp = -1;
        /// PV max du joueur (0 = ceux de sa classe). Certains événements les font bouger.
        public int MaxHp;
        /// L'argent du Colporteur.
        public int Gold;
        /// « Déjà-vu » (Les Backrooms) : nombre de combats pendant lesquels tout lui arrive deux fois (0 : rien). Public.
        public int DejaVu;
        /// Énergie en plus (ou en moins) au premier tour du prochain combat : Onction, Bâillon.
        public int FirstTurnEnergy;
        /// Énergie en plus au premier tour de CHAQUE combat (l'ancienne Onction).
        public int Anointed;
        /// L'Onction, la bonne fiole : +1 énergie au premier tour, pendant ce nombre de combats encore. Public.
        public int AnointFights;
        /// Voix en plus (achat du possédé) ou en moins (Bâillon) au prochain combat.
        public int VoiceDelta;
        public List<CardInst> Deck = new List<CardInst>();
        /// Les reliques du joueur (identifiants). Visibles de toute la table.
        public List<string> Relics = new List<string>();
        /// Les fioles du joueur (identifiants de Catalog.Fioles), trois au plus. Visibles de toute la table.
        public List<string> Fioles = new List<string>();

        public static HeroLoadout Starter(ArcanaCatalog c, string classId, string name = null, bool possessed = false)
        {
            HeroClass cls = c.Classes[classId];
            return new HeroLoadout
            {
                ClassId = classId, Name = name ?? cls.Name, Possessed = possessed,
                Deck = cls.Starter.Select(id => new CardInst { Def = c.Cards[id] }).ToList()
            };
        }
    }
}
