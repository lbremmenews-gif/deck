using System;
using System.Collections.Generic;

namespace Deck.Rules.Arcana
{
    /// Les quatre Présages : un par classe. Épée = Entaille (Crapaud), Bâton = Brûlure (Serpent),
    /// Coupe = Aveu (Hibou), Denier = Gage (Rat).
    public enum Suit { Epee = 0, Baton = 1, Coupe = 2, Denier = 3 }

    public enum Aim { None, Enemy, Ally, Other }

    public enum Sel { Target, Self, AllEnemies, RandomEnemy, AllHeroes, OtherHeroes, MostWounded,
        /// Un héros debout tiré au sort, celui qui joue compris (La Courte Paille).
        RandomHero }

    public enum CardKind { Attaque, Parade, Pouvoir, Malediction }

    /// Cinq niveaux de souvenirs : Commune, PeuCommune, Rare, Legendaire, Mythique. Plus c'est rare, plus c'est dur à obtenir.
    /// (Les nouvelles valeurs sont à la fin pour ne pas déplacer les anciennes.)
    public enum Rarity { Depart, Commune, Rare, Legendaire, Jeton, Interdit, PeuCommune, Mythique,
        /// Un Atout : une carte sans classe, que la table attribue par vote au Conseil (ArcanaAtouts.cs). Jamais proposée en souvenir.
        Atout }

    public enum Op
    {
        Damage, Armor, Mark, Heal, Draw, Energy, Force, TempForce, Sap, FoeForce, Weak, Thorns, TempThorns, Taunt,
        AddCard, DiscardPick, DiscardHand, ExhaustPick, ExhaustRandom, ExhaustHand, ExhaustNonAttacks,
        DoubleArmor, GiveArmorEqual, Expose, Relay, Decoction, DoubleMark, TriggerBurn, ConsumeMarks, RetainHand,
        DrawNext, EnergyNext, DrawLessNext, CashGage, ClearMarksAll, HealWoundedAny, LoseArmor, Revive, Pass,
        BurnExplode, LoseHp,
        /// Les quatre souvenirs interdits : La Porte, La Moufle, La Cloche, Neuf Heures.
        Seal, HoldHand, Bell, HalveHp, CutCard,
        /// Refonte : la Forge du Crapaud, le Double du Rat, les Cierges du Hibou, le Sang du Serpent, cartes d'équipe.
        Forge, Recall, EchoNext, CopyPick, CopyAllyLast, CopyHand, GiveCard, Light, Blow, CandlesAct, Flame,
        Drain, ExhaustCurses, TakeCurses, VoiceShield,
        /// Les deux formes du Hibou. Amount : 0 = passe en Lumière, 1 = passe en Ombre, 2 = change de forme.
        Form,
        /// Les familiers du Serpent. Summon : CardId = le familier. Bite : il mord Amount fois (sans familier : invoque CardId).
        /// Feed : +Amount PV et +Per Morsure (sans familier : invoque CardId). Devour : le Serpent le ravale et récupère ses PV.
        Summon, Bite, Feed, Devour,
        /// Les Atouts (ArcanaAtouts.cs) : la carte part dans la main de l'allié visé ; la main d'un héros se joue à découvert ;
        /// l'ange est marqué au nom de tous ; l'allié visé encaisse pour tout le monde ; tous à l'Armure du mieux protégé ;
        /// échange de PV ; chacun refait sa main ; les anges perdent leur tour ; toute son énergie à un allié.
        PassTo, Reveal, TagAll, TauntAlly, ShareArmor, SwapHp, Mulligan, StunAll, GiveEnergy,
        /// Les cartes OVNI (événement « L'Enlèvement »). Pierce : les anges visés perdent Amount PV, l'Armure n'arrête rien.
        /// Lift : la cible perd son prochain coup (un gardien : Affaibli Amount tours). Probe : montre à toute la table la main du héros visé.
        /// Signal : pose sur la cible Amount de chacune des quatre Marques.
        Pierce, Lift, Probe, Signal,
        /// Les héros à débloquer (ArcanaNewHeroes.cs).
        /// Le Poisson. Bubble : souffle une bulle de Amount, qui éclate au début de son prochain tour (Candle : 0 dégâts sur la cible,
        /// 1 Armure pour le héros visé, 2 dégâts à tous les anges). Pop : toutes ses bulles éclatent tout de suite.
        /// Slip : Glissant (le prochain coup d'ange est esquivé). Fish : repêche dans sa défausse la carte la plus chère (Candle 1 : une Attaque).
        Bubble, Pop, Slip, Fish,
        /// Le Chien. Fang : +Amount Croc pour le combat. DogBite : il mord Amount fois. Prey : l'ange visé devient sa Proie.
        Fang, DogBite, Prey,
        /// La Gueule du Serpent : Gober un ange (s'il meurt avant le prochain tour, une Bouchée arrive dans la main du Serpent) ; avaler une Bouchée.
        /// Le Couteau Planté du Rat : Amount dégâts à cet ange pour chaque autre carte que le Rat joue.
        Gobble, Swallow, Knife,
        /// Refonte du 10 décembre (La Longue Nuit du Hibou) : FreeKept, ses cartes Veille en main ne coûtent rien ce tour ;
        /// AgeKept, ses cartes Veille en main gagnent Amount tours (comme si elles étaient restées en main plus longtemps).
        FreeKept, AgeKept
    }

    /// Ce qui s'ajoute au montant d'un effet : Amount + Per × (ce que compte Scale).
    public enum Scale
    {
        None, Armor, MarkOnTarget, AttacksPlayed, ExhaustPile, OthersHitTarget, GageOnTarget, Kept, Counted,
        DoubleIfMarked,
        Forge, CreatedThisTurn, MissingHp, AlliesEnded, SuitsOnTarget, Dime,
        /// Cartes jouées par toute la table depuis le début du tour (L'Unisson).
        TablePlayed,
        /// Bulles en l'air du Poisson ; cartes dans sa défausse ; Croc du Chien.
        Bubbles, DiscardPile, Fang,
        /// Glissant du Poisson ; le double sur la Proie du Chien.
        Slip, DoubleIfPrey,
        /// Le Ventre du héros (Bouchées avalées depuis le début de la partie) × Per / Div.
        Belly,
        /// Cartes que le héros a jouées avant celle-ci, ce tour (Le Bonneteau du Rat : Final, Ardoise).
        CardsPlayed
    }

    public enum CostRule { None, PerAllyAttacker, PerExhaustAnyone, PerKept }

    public enum PassiveKind
    {
        None, KeepArmorHalf, KeepArmor, TurnBabiole, DrawOnFirstExhaust, RevealIntents, OnArmorGainDamage,
        ShareArmorHalf, BabioleBonus, ArmorPerCardPlayed, BabioleAoe, DamagePerCardPlayed, ArmorOnAllyCard,
        EndTurnArmorPerHandCard, NoDiscard, WoundedArmorTurn, ArmorOnExhaust, DrawOnExhaust, TurnBurnAll,
        FirstCardTwice,
        SwordGash, SwordAoe, SwordTwice, SwordFree, TurnForge, HeavyArmor, HurtForce,
        CreateArmor, DrawDamage, ZeroTwice, KeepEnergy,
        CandleSlot, CandleOnKept, EternalCandles,
        BleedForce, LowHpEnergy, ExhaustDamageAll, BurnNoDecay,
        /// Récupère des PV à la fin de chaque combat gagné (le don de départ du Crapaud).
        HealAfterFight,
        /// Formes du Hibou : énergie et pioche au premier changement de forme du tour ; en Ombre, les cartes transformées frappent tous les anges.
        FormEnergy, ShadowAoe,
        /// Familiers du Serpent : chaque carte Muée lui donne de la Morsure ; un familier revient seul au début du tour ; il mord deux fois.
        ExhaustFeeds, TurnSummon, FamiliarTwice,
        /// Cartes pont (ArcanaBridges.cs) : l'ange qui te frappe reçoit des Entailles ; un ange qui te blesse te fait forger ; tes Babioles posent des Gages.
        HitGash, HurtForge, BabioleGage,
        /// Le Poisson : l'énergie non dépensée devient des bulles ; ses bulles sont plus grosses ; elles éclatent deux fois ;
        /// chaque coup esquivé souffle une bulle ; chaque carte repêchée blesse un ange ; un Glissant au début du tour s'il n'en a pas.
        EnergyBubble, BubbleGrow, BubbleTwice, SlipBubble, FishDamage, TurnSlip,
        /// Le Chien : il mord la cible de la première Attaque de chaque allié à chaque tour ; de toutes leurs Attaques ; il mord l'ange qui
        /// blesse un allié ; un ange qui le blesse lui donne du Croc ; il mord deux fois ; ses morsures touchent tous les anges ;
        /// les alliés frappent sa Proie plus fort ; du Croc au début de chaque tour.
        AllyBite, BiteEvery, GuardBite, HurtFang, BiteTwice, BiteAll, PreyShare, TurnFang,
        /// Une bulle au début de chaque tour (Poisson) ; plus de dégâts sur la Proie, qui se remplace seule ; chaque morsure protège le plus blessé (Chien).
        TurnBubble, PreyMore, BiteArmor,
        /// La Gueule du Serpent (ArcanaGueule.cs) : chaque Bouchée avalée frappe tous les anges ; chaque Bouchée avalée fait piocher.
        SwallowAoe, SwallowDraw,
        /// Refonte du 10 décembre. La Longue Nuit du Hibou : ses cartes Veille grandissent deux fois plus vite (KeptFast) ;
        /// +énergie au début du tour s'il a gardé 2 cartes Veille ou plus (KeptEnergy) ; à la fin de son tour, dégâts à tous les anges
        /// par carte Veille en main (EndTurnDamagePerKept) ; à la fin de son tour, ses cartes Veille agissent sans être jouées (KeptAct).
        /// Le Rat : des Babioles au début de chaque combat (FightBabiole, son don « Mains Lestes »).
        KeptFast, KeptEnergy, EndTurnDamagePerKept, KeptAct, FightBabiole,
        /// « La Cuirasse » (Forge maximale du Crapaud, 13 décembre) : à la fin de son tour, Armure égale à Balance.CuirassePercent % de sa Forge.
        ForgeArmor,
        /// Les Pages du Livre (20 décembre) : chaque carte que le héros Mue pose des Brûlures sur tous les anges (L'Encensoir du Serpent).
        ExhaustBurnAll
    }

    public sealed class Fx
    {
        public Op Op;
        public int Amount;
        public int Hits = 1;
        public bool X;
        public Sel Sel = Sel.Target;
        public Suit Suit;
        public Scale Scale;
        public int Per;
        public string CardId;
        public bool NoUp;
        public int Div = 1;
        public bool IfExhausted;
        /// Ne s'applique que si aucun AUTRE joueur n'a encore joué de carte ce tour.
        public bool IfFirst;
        /// L'effet ne s'applique que si le Hibou est en Ombre.
        public bool IfShadow;
        /// Couleur du cierge (0 rouge, 1 blanc, 2 noir) pour Op.Light.
        public int Candle;
    }

    public sealed class ArcanaCard
    {
        public string Id;
        public string ClassId;
        public string Name;
        public string Text;
        public int Cost = 1;
        public bool CostX;
        public CostRule CostRule;
        public CardKind Kind;
        public Rarity Rarity;
        public Aim Aim;
        public bool Exhaust;
        public bool Retain;
        public bool Sly;
        public bool Unplayable;
        public bool Louche;
        public bool Accord;
        public bool UpCost;
        public int EndTurnHpLoss;
        /// Éphémère : si elle est encore en main à la fin du tour, elle est Muée.
        public bool Ethereal;
        /// Fond du sac : jouable seulement quand la pioche est vide.
        public bool NeedsEmptyDraw;
        /// Trophée : gagne ce bonus de dégâts pour toute la partie chaque fois qu'elle achève un ennemi.
        public int KillGrow;
        /// « Rodage » : après ce nombre d'utilisations dans la partie, la carte s'améliore toute seule (0 : pas de Rodage).
        public int BreakIn;
        /// Améliorée, la carte n'est plus Muée (le mot « Mue » disparaît de son texte).
        public bool UpKeep;
        /// « Peau de Crapaud » : tant que la carte est dans la main, chaque ange qui frappe le héros perd ces PV (et le premier coup du tour donne 1 Force).
        public int HandThorns;
        /// Ce que fait le héros sur l'illustration, en une ligne (pour le fil qui dessine).
        public string Scene;
        public string Archetype;
        /// Carte « pont » : un second style. Elle compte pour les deux (« ton style ») et peut sortir dans les paquets des deux.
        public string Archetype2;
        /// Vrai si la carte appartient à ce style (le sien ou son second).
        public bool InStyle(string style) => style != null && (Archetype == style || Archetype2 == style);
        public string Vfx;
        public List<Fx> Effects = new List<Fx>();
        public PassiveKind Passive;
        public int PassiveValue;
        /// « Les Pages du Livre » (ArcanaPages.cs) : 0 pour les cartes de base ; sinon le numéro de la page qui l'ouvre. Une carte de page
        /// n'entre jamais dans HeroClass.Loot : elle est dans HeroClass.PageLoot, et ne sort que si la table a ouvert sa page (ArcanaRun.Pages).
        public int Page;
    }

    public enum MentionKind { Vive, Lourde, Veilleuse, Marquee, Vorace, Brouillonne }

    public sealed class Mention
    {
        public string Id;
        public MentionKind Kind;
        public string Name;
        public string Text;
        public bool Louche;
    }

    public enum MoveOp { Attack, AttackAll, Armor, Purge, HealAllies, Jam, JamAll, Shadow, Strengthen, Stigma, Numb, Dissonance, NumbAll,
        /// Coups propres à certains anges (ArcanaTraits.cs).
        Wait, Isolate, Spotlight, Stamp, Erase, Ember, Summon,
        /// La Main de Dieu, l'Index : elle désigne un héros et l'enferme (il ne joue plus, ne prend plus de coups) jusqu'à ce que la table la blesse assez.
        Point,
        /// Les cartes d'hôte de Melchisédech (ArcanaHost.cs) : ce qu'il a pris au héros qui le porte, retourné contre la table.
        /// Shell : Amount Armure et Extra Piquants jusqu'à son prochain tour. Anvil : Amount dégâts à un héros, +Extra Force pour le combat.
        /// Steal : vole toute l'Armure d'un héros. Pawn : Amount Gage sur un héros (il tombe dès que ses PV descendent à son Gage).
        /// Swoop : Amount dégâts à un héros, le double s'il n'a pas d'Armure. Veil : chaque héros perd Amount Armure
        /// (les deux cartes du Hibou ; jusqu'au 18 décembre elles jouaient sur les cartes face cachée, retirées par Loïc).
        /// Scorch : Amount Brûlures sur chaque héros. Bellows : double les Brûlures de chaque héros.
        /// DarkBubble : une bulle de Amount sur un héros, qui éclate à la fin de son prochain tour. Eel : Glissant Amount (les prochaines Attaques ratent).
        /// Hunt : un héros devient la Proie (chaque coup lui fait +Amount). Fetch : rejoue la carte posée juste avant.
        Shell, Anvil, Steal, Pawn, Swoop, Veil, Scorch, Bellows, DarkBubble, Eel, Hunt, Fetch,
        /// Les trois yeux de Melchisédech au combat final (refonte du possédé du 13 décembre, ArcanaEyes.cs). Glare : l'Œil qui frappe,
        /// ce tour-ci ses coups font double dégâts au héros visé (posé dès l'annonce). Mend : l'Œil qui réveille, lui ou l'ange le plus
        /// blessé à ses côtés regagne Amount % de la vie qu'il a perdue.
        Glare, Mend }

    /// Les Voix du possédé (anciennes règles) ; OeilFrappe et OeilReveil : les deux yeux de Melchisédech qui s'ouvrent en combat
    /// (refonte du possédé du 13 décembre, ArcanaEyes.cs).
    public enum ShadowOp { Murmure, Grippe, Dissonance, FauxPas, Malefice, OeilFrappe, OeilReveil }

    public sealed class Move
    {
        public MoveOp Op;
        public int Amount;
        public int Hits = 1;
        /// Pour Summon : l'ange appelé.
        public string FoeId;
        /// Le second chiffre d'une carte d'hôte (Piquants de la Carapace, Force de l'Enclume).
        public int Extra;

        public bool IsAttack => Op == MoveOp.Attack || Op == MoveOp.AttackAll || Op == MoveOp.Anvil || Op == MoveOp.Swoop;
    }

    public sealed class Foe
    {
        public string Id;
        public string Name;
        public string Text;
        public int Hp;
        public bool HiddenIntent;
        public bool Unstoppable;
        public List<Move> Pattern = new List<Move>();
        public int EnrageBelowPercent;
        public List<Move> EnragePattern = new List<Move>();
        /// La règle propre à cet ange (ArcanaTraits.cs) : son nom et sa phrase, montrés à toute la table.
        public Trait Trait;
        public int TraitValue;
        public string RuleName;
        public string Rule;
        /// Renforts : à chaque palier de PV perdus (en %), cet ange en appelle d'autres. SummonOnce : un seul palier.
        public int SummonEveryPercent;
        public string SummonId;
        public int SummonCount = 1;
        public bool SummonOnce;
    }

    /// Une carte de Melchisédech, quand c'est le possédé qui le joue au combat final.
    /// Il les pose AVANT le tour des héros (ce sont ses intentions), elles s'appliquent après.
    public sealed class BossCard
    {
        public string Id;
        public string Name;
        public string Text;
        public int Cost;
        public bool NeedsTarget;
        public bool Exhaust;
        public Move Move;
        public string Vfx;
        /// Une ligne d'ambiance sous l'effet (facultative).
        public string Flavor;
        /// Carte d'hôte : la classe du héros que Melchisédech porte quand il a cette carte (null : une carte à lui).
        public string HostClass;
        /// Gardée en main d'un tour à l'autre jusqu'à ce qu'il la joue, sans compter dans sa main (les yeux du combat final).
        public bool Retain;
    }

    public enum BuyKind { Benir, Aiguiser, Renfort, Sacre, Voix, SceauChair, SceauColere, SceauHate, SceauTrone, SceauSilence }

    /// Ce que le possédé peut s'offrir avec sa Dîme, en secret, entre deux combats.
    public sealed class PossessedBuy
    {
        public string Id;
        public string Name;
        public string Text;
        public int Cost;
        public BuyKind Kind;
        public int Value;
        /// Vrai : c'est un Sceau, il sert au combat final et ne s'achète qu'une fois.
        public bool Seal;
        /// Ce que toute la table lit quand l'achat fait effet (jamais qui a payé).
        public string PublicText;
    }

    public enum ObjectiveKind { Chute, Lenteur, Silence, Saignee, Indemne }

    /// L'objectif secret du possédé pour un combat. Réussi : +1 Dîme.
    public sealed class Objective
    {
        public string Id;
        public string Name;
        public string Text;
        public ObjectiveKind Kind;
    }

    public sealed class HeroClass
    {
        public string Id;
        public string Name;
        public string Animal;
        public string Arcana;
        public int MaxHp;
        public Suit Suit;
        public string Mechanic;
        public string MechanicText;
        public PassiveKind Innate;
        public int InnateValue;
        public string InnateName;
        public string InnateText;
        public List<string> Starter = new List<string>();
        public List<string> Loot = new List<string>();
        /// Les cartes de cette classe écrites sur une Page du Livre (ArcanaPages.cs) : hors de Loot, elles ne sortent qu'une fois leur page
        /// ouverte par la table. Pour tout ce qui pioche des souvenirs, passer par ArcanaRun.LootOf, qui ajoute à Loot celles qui sont ouvertes.
        public List<string> PageLoot = new List<string>();
        /// Le souvenir interdit de cette classe : une seule fois par partie, donné par ArcanaRun.GiveForbidden.
        public string Forbidden;
        /// Héros à débloquer : il n'a pas de Marque à lui (ni Entaille, ni Brûlure, ni Aveu, ni Gage).
        public bool NoSuit;
        /// Héros à débloquer : le camp dont les victoires rendent les morceaux de sa carte (Unlocks.ByTable, ByPossessed). Null : ouvert d'entrée.
        public string UnlockBy;
        /// Héros à débloquer : comment gagner un morceau de sa carte, en une phrase qui ne dit pas qui c'est ; elle suit toujours une phrase qui parle de la carte.
        public string UnlockText;
    }

    public sealed class Encounter
    {
        public string Id;
        public string Name;
        public bool Elite;
        public bool Boss;
        /// 0 = rencontre hors chapitre (prototype court). 1 à 6 : le chapitre où on la croise.
        public int Chapter;
        /// Difficulté du chapitre, appliquée aux PV et aux dégâts des anges de cette rencontre.
        public int HpPercent = 100;
        public int DamagePercent = 100;
        /// Le décor propre à ce combat : ce qu'on voit derrière (une phrase), dessiné dans Docs/maquette-vfx/decors.js.
        public string Backdrop;
        /// Ce combat gagné ouvre un coffre : une relique par joueur (toutes les élites, et le sous-boss la Main de Dieu).
        public bool Chest;
        /// Ce combat gagné donne à chaque joueur une relique insigne au choix (ArcanaRun.InsigneOffers puis GiveRelic).
        public bool Insigne;
        public List<string> Foes = new List<string>();
    }

    public sealed class Balance
    {
        public int HandSize = 5;
        public int MaxHand = 10;
        /// Plafond de la jauge de Dîme lue par les cartes (Denier du Culte).
        public int DimeScaleCap = 8;
        /// La Forge : dégâts de L'Épée avant tout coup de marteau.
        /// 12 depuis le 21 décembre (8 avant) : les bêta-testeurs trouvent le Crapaud « trop faible maintenant ». À 8, L'Épée (2 énergie) ne
        /// battait deux Coups de Langue qu'à partir de Forge 5 : forger ne payait qu'après plusieurs tours.
        public int SwordDamage = 12;
        /// La Forge maximale : la première fois dans un combat que la Forge d'un héros atteint CuirasseForge, « La Cuirasse » arrive dans sa main
        /// (demande de Loïc du 13 décembre : « une sorte de super armure, d'où le fait qu'il ait une armure sur lui sur la carte »). C'est aussi la
        /// Forge où l'écran met la cuirasse sur la carte du Crapaud (CombatScreen.ForgeSteps). 0 : jamais.
        public int CuirasseForge = 20;
        /// La Forge ne dépasse jamais ce chiffre dans un combat (0 : pas de plafond). 18 décembre, Loïc après la bêta 7 : « le Crapaud est
        /// trop fort », « il a trop d'armure et de dommage tous les tours ». Sans plafond, la Forge montait de 13 tous les deux tours avec
        /// le seul bagage : L'Épée passait de 22 à 45 dégâts par tour quand le combat durait, quand les autres styles restent plats.
        /// Le plafond est la Forge de la cuirasse (CuirasseForge, dernier palier de CombatScreen.ForgeSteps) : « Forge maximale » dit vrai.
        public int ForgeMax = 20;
        /// « La Cuirasse » : à la fin de chacun de ses tours, le héros gagne CuirassePercent % de sa Forge en Armure.
        /// 100 jusqu'au 18 décembre (20 Armure par tour, puis 40, 60… sans plafond : trois à quatre fois l'Armure des autres héros) ;
        /// 50 depuis : avec la Forge plafonnée à ForgeMax, c'est 10 Armure par tour, et la carte le dit en chiffre.
        /// 75 depuis le 21 décembre : 15 Armure par tour (les anges frappent 45 % plus fort que lorsque le chiffre de 10 a été choisi).
        public int CuirassePercent = 75;
        /// Le Poisson : une bulle d'Innate vaut tant par énergie non dépensée ; Glissant ne s'empile pas au-delà de SlipMax.
        public int SlipMax = 3;
        /// Le Chien : dégâts d'une morsure avant tout Croc ; ce que ses coups font en plus à sa Proie ; quand sa Proie tombe : pioche et énergie.
        /// 21 décembre, Loïc après la bêta 10 : « le chien est trop fort ». Dans un premier combat long, il faisait 350 à 380 dégâts quand les
        /// autres en faisaient 200, et ses morsures, presque toutes gratuites (pendant le tour des alliés), en faisaient plus des deux tiers.
        /// Morsure et Proie passent de 3 à 2, et le Croc a un plafond (il n'en avait pas : 24 vu chez les robots).
        public int DogBite = 2;
        /// Le Croc gagné dans un combat ne dépasse pas ce chiffre (0 : pas de plafond) : une morsure fait donc DogBite + FangMax au plus,
        /// avant Force, Marques et Proie. Comme la Forge du Crapaud (ForgeMax).
        public int FangMax = 6;
        public int PreyBonus = 2;
        public int PreyKillDraw = 1;
        public int PreyKillEnergy = 1;
        /// Les Cierges : emplacements, effets de fin de tour, facteur du souffle.
        /// Refonte du 10 décembre : plus aucune carte n'allume de cierge (La Longue Nuit les a remplacés) ; 0 bougeoir, rien à l'écran.
        public int CandleSlots = 0;
        public int RedCandle = 4;
        public int WhiteCandle = 3;
        public int WhiteCandleHeal = 4;
        public int BlackCandleStart = 6;
        public int BlackCandleGrow = 4;
        public int BlowFactor = 2;
        /// Chances d'un souvenir par niveau de rareté (Commune, Peu commune, Rare, Légendaire, Mythique), en pour mille.
        /// Une ligne par genre de combat : ordinaire, élite, boss de chapitre.
        public int[] RarityNormal = { 560, 310, 105, 22, 3 };
        public int[] RarityElite = { 360, 370, 200, 60, 10 };
        public int[] RarityBoss = { 0, 300, 450, 200, 50 };
        /// La malchance s'use : chaque écran de souvenirs sans Rare ou mieux ajoute ceci (pour mille) au Rare, pris sur le Commun.
        public int RarityPity = 40;
        public int Energy = 3;
        public int RewardOffers = 3;
        /// Construire son deck plus vite (demande de Loïc du 8 décembre). Le Bagage : BagChoices bonus de départ au choix (deux styles et une surprise) ;
        /// « Voyager Léger » retire BagRemove cartes de base, « Bien Rodé » en améliore BagUpgrades.
        /// Le fil rouge : StyleOffers des souvenirs proposés sont toujours du style du joueur.
        /// Une carte gagnée s'ajoute toujours au deck : le Troc (la prendre à la place d'une carte de base) est retiré. DÉCISION de Loïc, 22 décembre :
        /// « enlève le fait que quand on gagne des cartes on peut choisir de les faire remplacer par les cartes de bases ».
        /// Les paquets (récompense d'un combat) : PackSize cartes par paquet en partie courte ; en partie complète, PackSizeLong selon le combat
        /// (ordinaire, élite, boss). Prendre un paquet de plusieurs cartes retire PackRemove carte(s) de base.
        public int PackSize = 3;
        public int[] PackSizeLong = { 1, 1, 3 };
        /// Sur la grande carte, les PackEarly premières récompenses de combat sont des paquets de PackSize cartes ; ensuite, chaque récompense
        /// n'est plus qu'une carte, au choix parmi RewardOffers (demande de Loïc du 13 décembre : « au début, c'est bien de proposer des choix
        /// de trois cartes, pour le reste de la partie, il faut que ce soit seulement une carte par récompense »). -1 : des paquets toute la partie.
        /// DÉCISION de Loïc du 18 décembre : « je ne veux pas que les 3 premiers combats donnent 3 cartes, seulement le choix du début entre
        /// les 3 valises pour avoir un début de deck » : 0, chaque récompense de combat est une carte au choix dès le premier combat.
        /// Mesure (robots, 2 × 600 parties) : la table gagne 36-37 % contre 35-36 % avec 3 paquets : pas de retouche d'équilibre.
        public int PackEarly = 0;
        /// DÉCISION de Loïc, 11 décembre 10 h 53 : « ne mets pas de limite de carte dans le deck, ne remplace pas automatiquement les cartes de base
        /// quand on obtient de nouvelles cartes ». Un paquet ajoute toutes ses cartes et rien ne sort : PackRemove et PackRemoveMap à 0
        /// (le Tri ne se déclenche donc plus). Pour se délester, il reste des choix volontaires : Voyager Léger, la Nuée, oublier une carte à l'hôtel, le Grand Oubli.
        public int PackRemove = 0;
        /// Sur la grande carte (run.Steps >= 0), un paquet faisait sortir PackRemoveMap cartes de base (2 jusqu'au 11 décembre).
        public int PackRemoveMap = 0;
        /// « Le Tri » (grande carte, 9 décembre : une partie compte 16 combats et le deck finissait à 48 cartes). Un paquet, c'est toujours
        /// 3 cartes qui entrent et PackRemoveMap qui sortent. Tant qu'il reste des cartes de base en double, ce sont elles qui sortent.
        /// Ensuite le joueur choisit lui-même les cartes qui sortent (parmi tout son deck, cartes du paquet comprises, sauf les Malédictions).
        /// Le deck se construit puis s'affine : il gagne une carte par paquet au lieu de trois.
        public bool PackSort = true;
        /// La Gueule : vrai = un ange reste Gobé jusqu'à sa mort ; faux = seulement jusqu'au début du prochain tour.
        /// « Gober » : le Serpent avale tout rond un ange à qui il reste GobblePercent % de sa vie ou moins (plus GobbleBellyPer PV par point de Ventre).
        /// Les gardiens et Melchisédech sont trop gros : ils ne s'avalent pas.
        public int GobblePercent = 33;
        /// « La peau repousse » (Serpent) : quand il n'a plus rien à piocher, ses cartes Muées reviennent.
        public bool SkinRegrows = true;
        /// La Saisie tout de suite : un ange tombe dès que son Gage atteint ses PV (sinon, à la fin du tour des héros).
        public bool SeizeNow = true;
        public int GobbleBellyPer = 0;
        /// Gober un gardien ou Melchisédech : une Bouchée par tour au plus.
        public bool GobbleBite = true;
        /// Le Ventre ne grossit pas au-delà.
        public int BellyMax = 12;
        // La Maîtrise (paliers de style : une carte en plus au début du combat, puis une remise d'1 énergie par tour) est RETIRÉE
        // le 11 décembre, décision de Loïc : « enlève la Maîtrise dans le jeu, personne n'aime ça ». Suivre un style ne rapporte plus que
        // ce que ses cartes font ensemble. Ne pas la remettre.
        /// L'Éveil (grande carte ouverte, ArcanaRun.Steps >= 0) : la force des anges suit le nombre de pas, plus la région ni le chapitre.
        /// PV et dégâts en % : base + pas x palier. Melchisédech suit la même règle avec ses propres chiffres.
        /// Réglé le 8 décembre au soir par des parties de robots (Sim « arcanes carte N pas ») : une table gagne environ 48 % en 7 pas,
        /// 55 % en 9, 50 % en 11 et 13, 44 % en 16 (avant le bonus de la Nuit). Traîner coûte, se presser aussi.
        /// Le premier combat d'une partie : PV et dégâts des anges, en pourcentage de ce qu'ils auraient eu. On n'y joue que son jeu de départ
        /// et personne n'a encore choisi de paquet : perdre là n'apprend rien.
        /// L'Aveu (Marque du Hibou) baisse de AveuDecay à la fin de chaque tour, comme l'Entaille et la Brûlure.
        public int AveuDecay = 1;
        /// « Le Ciel s'impatiente » : à partir de ce tour d'un combat, chaque ange gagne ImpatienceForce Force au début de chaque tour, et ça s'ajoute.
        /// Filet contre les combats sans fin (10 déc. : un Hibou seul, intouchable sous l'Armure de l'Aveu, face à un Séraphin qu'il ne pouvait plus blesser,
        /// 22 890 tours chez les robots). Robots, 8 400 combats : médiane 3 tours, 99 % finissent avant le 15e. 0 : jamais.
        public int ImpatienceRound = 20, ImpatienceForce = 5;
        public int FirstFightHp = 75, FirstFightDamage = 80;
        /// L'Éveil marqué (Loïc, 20 décembre : « il faut que les monstres soient de plus en plus forts à force que les joueurs se déplacent,
        /// pour punir le fait de ne pas trouver vite la porte ») : il compte CHAQUE pas de la partie (ArcanaRun.Walked), plus un pas sur trois.
        /// Vie et coups des anges = AwakeHp / AwakeDamage % au départ, puis + AwakeGrowth centièmes de % de cette base à chaque pas
        /// (375 : +3,75 % par pas, les deux ensemble ; l'écran l'écrit « Éveil +N % »). Avant (94 + 5 et 23 + 1 tous les trois pas),
        /// la table au pas 12 avait 114 % et 27 % ; maintenant 116 % et 29 % : pareil au milieu de la partie, plus doux pour une table
        /// rapide (80 % et 20 % au départ), bien plus dur pour une table qui erre (pas 30 : 170 % et 42 %, contre 144 % et 33 %).
        /// Pas mesuré par les robots (ils meurent tous au 1er étage depuis les coups doublés du 19 décembre) : choisi pour croiser l'ancienne courbe.
        public int AwakeHp = 80, AwakeDamage = 20, AwakeGrowth = 375;
        /// Melchisédech sur la grande carte : PV et coups en % selon les pas faits. Demande de Loïc du 12 décembre (« le boss final n'est pas
        /// assez fort, il faut que ce soit un vrai challenge ») : ses coups passent de 38 à 48 %, avec les cartes d'hôte (ArcanaHost.cs).
        /// Robots : la table qui l'atteint le bat 57 fois sur 100 avec les quatre héros de départ (78 avant), voir Docs/COMBAT.md section 16.
        public int AwakeFinalHp = 48, AwakeFinalHpStep = 8, AwakeFinalDamage = 48, AwakeFinalDamageStep = 5;
        /// Melchisédech compte au moins ce nombre de crans d'Éveil (8 : comme au 24e pas), même si la table arrive plus vite (Loïc,
        /// 23 décembre : « trop faible »). Sans plancher, une table au 15e pas trouvait un boss à 88 % de PV et 73 % de coups, au lieu de
        /// 112 et 88 % ; les étages réduits du 22 décembre y mènent un peu plus vite.
        public int AwakeFinalMin = 8;
        public int BagChoices = 3;
        /// « L'Enlèvement » : chance, par partie, que l'événement arrive (ArcanaRun.AbductionDue), et nombre de cartes OVNI rapportées.
        public int AbductionPercent = 20;
        /// « Les Backrooms » (demande de Loïc du 10 décembre) : événement rare. Chance, par partie, qu'il arrive (ArcanaRun.BackroomsDue).
        public int BackroomsPercent = 25;
        /// L'eau d'amande : PV rendus à chacun, par héros présent derrière la même porte (à deux : 2 fois ; à quatre : 4 fois).
        public int BackroomsWaterPerHero = 5;
        /// Celui qui se perd a « Déjà-vu » pendant ce nombre de combats.
        public int BackroomsDejaVuFights = 3;
        /// Chance que les bouteilles d'un groupe soient vides sans que personne n'y soit pour rien : une porte vide n'est donc pas une preuve.
        public int BackroomsMishapPercent = 12;
        /// Les règles nouvelles des événements les plus plats (demande du 10 décembre au soir : « des règles nouvelles et originales, comme les Backrooms »).
        /// La Balance juste : balance droite = chacun ScalesEvenHeal PV et ScalesEvenUp carte(s) améliorée(s) ; penchée = seul le côté lourd paie.
        public int ScalesEvenHeal = 10, ScalesEvenUp = 1, ScalesLeftHeal = 8, ScalesRightUp = 1;
        /// La Gamelle (jeu de la poule mouillée) : personne ne se sert = chacun GamelleShare PV ; un seul = GamelleSolo PV pour lui ; deux ou plus = ça se renverse, GamelleSpill PV de moins à chacun d'eux.
        public int GamelleShare = 8, GamelleSolo = 30, GamelleSpill = 5;
        /// Le Trou (ordalie) : il mord le désigné de TrouBite PV, sauf une fois sur TrouSpareOneIn ; il ne mord jamais le possédé, sauf s'il le veut. Les autres améliorent TrouUp cartes.
        public int TrouBite = 10, TrouSpareOneIn = 3, TrouUp = 2;
        /// L'Onction (le possédé sait) : la bonne fiole = +1 énergie au premier tour des VialFights prochains combats pour chacun ; la mauvaise = VialBad PV de moins pour chacun.
        public int VialFights = 3, VialBad = 6;
        /// Les événements complotistes (11 décembre). Le Jugement : relique pour chacun des autres si le possédé est trouvé (JudgeGold pièces
        /// s'il n'y en a plus) ; innocent jugé = Opprobre et la Dîme monte de JudgeWrongDime. Le thermomètre des Reptiliens se trompe sur un
        /// honnête ColdMishapPercent fois sur 100. La Terre Plate : chaque exclu perd FlatExiled PV.
        public int JudgeGold = 40, JudgeWrongDime = 1, ColdMishapPercent = 25, FlatExiled = 6;
        public int OvniCards = 3;
        public int BagRemove = 3;
        public int BagUpgrades = 3;
        public int StyleOffers = 1;
        public int LoucheOfferPercent = 22;
        public int AccordOfferPercent = 18;
        public int VoiceCharges = 3;
        /// Les trois yeux de Melchisédech (refonte du possédé du 13 décembre, ArcanaEyes.cs). L'Œil qui frappe : +EvilEyePercent % aux coups
        /// sur le héros visé, ce tour-là (100 : double dégâts). L'Œil qui réveille : l'ange visé regagne WakePercent % de la vie qu'il a perdue.
        /// La Cène : CeneBread PV par pain reçu, CenePoison PV de moins pour le pain empoisonné du possédé.
        public int EvilEyePercent = 100, WakePercent = 50;
        public int CeneBread = 6, CenePoison = 10;
        /// Les PV de base de Melchisédech avec les trois yeux (FinalHp sinon) : plus de Règne, d'Alliance, de Dîme ni de Sceaux ;
        /// à la place, les yeux qui lui restent, dans sa main dès le premier tour.
        public int EyesFinalHp = 900;
        /// L'Assaut général (l'ancien « Grand Arcane ») : dès qu'un ange a été marqué par tous les héros debout,
        /// il perd AssaultPercent % de ses PV max (AssaultBossPercent pour un boss), il est sonné un tour (un boss est Affaibli
        /// ArcaneWeakTurns tours), et chaque héros debout pioche AssaultDraw carte. Les Marques restent ; il faut le marquer à nouveau.
        /// RETIRÉ du jeu le 8 décembre à 18 h 21 (Loïc : « enlève le truc que si tous les joueurs tapent un monstre ça fait un effet : c'est nul »).
        /// Assault = false : rien n'éclate, rien ne s'affiche. Le code reste, éteint.
        public bool Assault = false;
        /// Sceau du Silence : nombre de poses de Marque que Melchisédech avale au combat final.
        public int SilenceMarks = 4;
        public int AssaultPercent = 20;
        public int AssaultBossPercent = 10;
        public int AssaultDraw = 1;
        /// Énergie gagnée par chaque héros debout à l'Assaut général (tout de suite ; au tour suivant s'il a déjà fini le sien).
        public int AssaultEnergy = 1;
        /// La Main de Dieu, l'Index : le héros enfermé est libéré dès que la Main a perdu CagePercent % de ses PV max depuis qu'elle l'a pris,
        /// ou au bout de CageTurns tours.
        public int CagePercent = 10;
        public int CageTurns = 2;
        public int ArcaneWeakTurns = 2;
        /// Anciens réglages, gardés pour les écrans qui les lisent encore : une seule Marque de chaque héros suffit désormais.
        public int[] ArcaneThreshold = { 1, 1, 1, 1 };
        public int ArcaneDamagePerMark = 2;
        public int ArcaneHeal = 0;
        /// Le Fez (événement unique). Porté par un loyal au combat final : chaque héros a FezTableEnergy énergie et
        /// FezTableDraw carte de plus au premier tour, récupère FezTableHeal PV en entrant, et le porteur lit les intentions cachées.
        /// Porté par celui qui tient Melchisédech : FezBossCards copies de FezBossCard dans son deck, FezBossEnergy énergie de plus au premier tour et FezBossHpPercent % de PV en plus (le mauvais côté pèse plus lourd, exprès).
        public int FezTableEnergy = 1;
        public int FezTableDraw = 1;
        public int FezTableHeal = 0;
        public string FezBossCard = "poignee";
        public int FezBossCards = 2;
        public int FezBossEnergy = 1;
        public int FezBossHpPercent = 20;
        /// Soufflé au nouvel hôte quand la possession retombe sur le porteur du Fez.
        public string FezMovedLine = "Le chapeau est resté. Ce qu'il y a dessous a changé.";
        /// Quand un ange meurt, ses Présages sautent sur l'ange vivant le plus marqué.
        public bool MarksJumpOnDeath = true;
        /// La Brûlure, elle, s'éteint avec l'ange qui la porte (Loïc, 22 décembre : « quand on tue un monstre avec la brûlure, elle se propage,
        /// c'est pas normal »).
        public bool BurnJumpsOnDeath = false;
        /// Un ange ordinaire qui « efface les Présages » n'en efface que cette part (les boss effacent tout).
        public int PurgePercent = 50;
        public int UpgradePercent = 40;
        public int WeakPercent = 25;
        public int[] HpByPlayers = { 0, 28, 46, 72, 100 };
        public int[] DamageByPlayers = { 0, 60, 72, 88, 100 };
        /// Reliques : chance qu'une relique louche prenne une place dans un coffre ; or reçu quand le coffre n'a plus rien
        /// d'utilisable pour un joueur ; nombre d'insignes proposés après un boss ; PV de Melchisédech en plus par relique de son hôte.
        public int LoucheRelicPercent = 18;
        public int ChestGold = 30;
        public int InsigneOffers = 3;
        public int FinalRelicHpPercent = 3;
        /// Événements : ce que coûte au possédé, en Dîme, de gâcher une récompense quand la table lui a fait confiance.
        public int SpoilCost = 1;
        /// Le Pari : anges plus solides et plus forts au prochain combat ; or en plus pour chacun s'il est gagné.
        public int WagerHpPercent = 25;
        public int WagerDamagePercent = 15;
        public int WagerGold = 20;
        /// Fioles : emplacements par joueur, chance d'en trouver une après un combat gagné (elle bouge de Step à chaque combat), prix chez le Colporteur.
        public int FioleSlots = 3;
        public int FioleDropPercent = 40;
        public int FioleDropStep = 10;
        public int FioleDropMin = 10;
        public int FioleDropMax = 70;
        public int FiolePrice = 25;
        public int LoucheFioleWeight = 4;
        /// Le Hibou en Ombre : l'Armure et les soins de ses cartes deviennent des dégâts, à ce pourcentage (ShadowAllPercent quand la carte
        /// servait toute la table et frappe tous les anges), et ses Attaques font ShadowAttackPercent. 150, sans rien pour les Attaques, jusqu'au
        /// 24 décembre : Loïc le trouvait « trop faible quand il passe en forme d'ombre ». En échange, ses coups vont à l'ange désigné.
        public int ShadowPercent = 300;
        public int ShadowAllPercent = 200;
        public int ShadowAttackPercent = 200;
        /// Quand il revient en Lumière : Armure donnée à chaque héros, par carte qu'il a jouée en Ombre.
        public int DawnArmorPerCard = 2;
        /// PV de tous les anges, en %. 117 avant la refonte des cartes du 10 décembre ; 112 avec l'Éveil à 1/3 des pas (GrandMapRules,
        /// la Nuit retirée). 94 avec le deck sans limite du 11 décembre (les cartes de base ne sortent plus, decks vers 55 cartes).
        /// 82 depuis le retrait de la Maîtrise (11 décembre au soir) : sans sa carte en plus et sa remise d'1 énergie par tour, la table
        /// tombait de 54 % à 18 %. Réglé avec les dégâts ci-dessous par des parties de robots (Sim cartejeu, HP et DMG) : à 82 / 95 la
        /// table gagne 52 à 54 % (54 % dans la bêta n° 3), à 80 / 95 de 55 à 58 % ; les combats durent comme dans la bêta n° 3 (médiane
        /// 3 tours, 90 % en 7 au plus). Les dégâts ont des marches d'escalier (arrondis) : 100 au lieu de 95 fait perdre 15 points.
        /// 89 depuis le trophée de la Révélation (11 décembre, 23 h) : « Le Diable par la Queue » donne +1 énergie par tour à chacun
        /// des vainqueurs du possédé révélé, et la table des robots passait de 53 % à 66 %. Avec des robots qui ne se révèlent plus
        /// que devant une table à moins de 25 % de ses PV (ArcanaGame.BotsRevealHpPercent), 3 séries de 600 parties par réglage :
        /// 88 = 54, 60 et 57 % ; 89 = 53, 53 et 57 % ; 90 = 50, 52 et 53 %.
        /// 93 depuis « La Cuirasse » du Crapaud (13 décembre au soir, avec les paquets aux trois premiers combats seulement) : 3 séries
        /// de 600 parties (graines 0, 5000, 10000) : sans la Cuirasse à 89 = 52, 48 et 49 % ; avec elle à 89 = 54, 57 et 57 % ;
        /// avec elle à 91 = 55 et 55 % ; avec elle à 93 = 49, 52 et 50 %.
        /// 99 (et les coups à 100) depuis le 14 décembre : Loïc veut que la table perde 65 % des parties (« renforce les monstres »), et le
        /// tribunal à chaque fin d'étage l'avait fait monter de 44 à 51 %. 3 séries de 600 parties (graines 0, 600, 1200), coups / PV :
        /// 95 / 93 = 50, 51, 51 % ; 99 / 99 = 46 % ; 100 / 95 = 39, 39 % ; 100 / 97 = 36, 37, 38 % ; 100 / 99 = 35, 34, 35 % ; 100 / 100 = 32, 36, 32 %.
        /// Les coups ont une marche à 100 (en dessous, les petits coups perdent 1 à l'arrondi : 95 à 99 donnent la même chose).
        /// 18 décembre (retours de Loïc sur la bêta 7) : la direction se revote à chaque pas, plus de « Je conteste ! », Conclaves cachés (remis en vue le 19),
        /// une carte par récompense : la table tombait à 28-31 % (4 × 300 parties de robots). 96 : 31-36 % ; 95 : 34-39 %, la cible de 35 %.
        /// 93 depuis le 18 décembre : Loïc, après la bêta 7, trouve le Crapaud trop fort (« il a trop d'armure et de dommage tous les
        /// tours », « c'est vraiment la Forge qui forge trop »). Forge plafonnée à ForgeMax, cartes du bagage à Forge 3, Cuirasse à
        /// 10 Armure : la table tombait à 30 % (4 séries de 600 parties, graines 0, 5000, 10000, 15000 : 31, 33, 26, 29).
        /// À 97 : 30 % ; à 95 : 33 % ; à 93 : 34 % (35, 34, 31, 36) ; à 92 : 36 % ; à 91 : 36 %.
        /// Les deux ensemble (fusion du 18 décembre au soir, avec Melchisédech sans carte cachée), séries de 300 parties, graines 0, 5000,
        /// 10000 : à 90 : 31, 33 ; à 88 : 31, 34, 33 ; à 85 : 37, 41, 37. 87 : entre les deux, la cible de 35 %.
        /// 71 depuis le 22 décembre : Loïc retire le Troc (une carte gagnée prenait la place d'une carte de base). Les robots troquaient toujours :
        /// sans lui, leurs decks passent de 19 à 23 cartes et la table tombe de 12 à 3-4 % (séries de 600 parties, coups à 100, graines 0, 5000).
        /// À 86 : 4 % ; à 80 : 6 % ; à 74 : 10 % ; à 72 : 10, 10 % ; à 68 : 16 %. 71 : 10, 15, 11 % (graines 0, 5000, 10000), les chances d'avant.
        public int FoeHpPercent = 71;
        /// Coups de tous les anges, en %. 115 jusqu'au retrait de la Maîtrise, 95 ensuite, 100 depuis le 14 décembre (voir FoeHpPercent).
        /// 200 depuis le 19 décembre : Loïc, après le zip 7 ter, « il faut qu'ils frappent deux fois plus fort », sans mesure d'équilibre
        /// (sa consigne) : rien n'est compensé ailleurs, le taux de victoire de la table n'a pas été remesuré.
        /// 145 depuis le 20 décembre : Loïc, sur la bêta 8, d'abord « baisser un tout petit peu les dégâts des anges » (175), puis
        /// « baisse de 20 pour cent les dmg des ennemis » (remplace, ne s'ajoute pas). Calculé avec l'Éveil à chaque pas (AwakeGrowth,
        /// même jour) : sur une partie de 25 pas, les coups moyens passent de 200 × 26,7 (bêta 8 : 200 × (23 + pas / 3)) à 145 × 29,4
        /// (145 × 20 × (1 + 3,75 % par pas)), soit 20 % de moins. Une table rapide y gagne plus (−37 % au départ, −22 % au pas 12),
        /// une table qui erre un peu moins (−9 % au pas 25, −7 % au pas 30). Melchisédech et le combat final : FinalDamagePercent, inchangé.
        public int FoeDamagePercent = 145;
        /// Coups du combat final (Melchisédech, son escorte, la Révélation), en %, à la place de FoeDamagePercent. Loïc, 19 décembre,
        /// vingt minutes après le doublement : « Melchisédech est bien comme il est » : le combat final garde les coups d'avant.
        public int FinalDamagePercent = 100;
        /// PV de Melchisédech au combat final, en %, à la place de FoeHpPercent (il le suivait jusqu'au 23 décembre). Loïc, 23 décembre :
        /// « Melchisédech est trop faible, il faut vraiment le buff ». Le 22, les anges étaient passés de 87 à 71 % de PV et l'avaient
        /// affaibli avec eux. Il remonte à 80, et régler les anges ne le touche plus. Robots (ANGES_COUPS=45, 293 combats finaux), la table le
        /// bat : 44 % avant ; 16 % avec 4 énergies et 6 cartes seules ; avec le plancher AwakeFinalMin en plus : à 71 = 12 %, à 80 = 9 %, à 87 = 6 %.
        public int FinalHpPercent = 80;
        public int MurmureArmor = 10;
        public int FauxPasForce = 2;
        /// La vie est rare (demande de Loïc du 8 décembre, 21 h 58) : plus de soin après un combat. Les blessures restent d'un combat
        /// à l'autre, donc une table qui traîne arrive saignée devant Melchisédech.
        public int HealAfterFightPercent = 0;
        /// « Le sang versé revient à moitié » : à la fin d'un combat gagné, chaque héros récupère ce pourcentage des PV que SES PROPRES cartes
        /// lui ont fait perdre pendant ce combat (jamais les coups des anges). Choix de Loïc du 9 décembre, 9 h 06 : « Rendre la moitié, toujours ».
        /// Sans cela, avec la vie rare, le style du Sang tombait à 34 % de victoires.
        public int SelfBleedReturnPercent = 50;
        /// Si plus de 0 : ce sang ne revient que si le combat est gagné en ce nombre de tours au plus (la table qui traîne ne récupère rien).
        public int SelfBleedFastRounds = 0;
        /// Le Carole Hotel est le seul endroit sûr où l'on récupère des PV (avec quelques événements et deux fioles).
        public int HotelHealPercent = 30;
        /// « Une nuit de plus » au comptoir du Carole Hotel (demande de Loïc du 9 déc. : « pouvoir payer le Carole Hotel pour se soigner ») :
        /// ce pourcentage des PV max, contre HotelNightPrice pièces, une fois par passage. Cher exprès : la vie reste rare.
        public int HotelNightPercent = 20;
        public int HotelNightPrice = 50;
        /// En combat, un soin de carte ne rend que les PV perdus pendant CE combat : il ne remonte jamais au-dessus des PV
        /// que le héros avait en entrant (HeroUnit.StartHp). Les fioles ne sont pas concernées.
        public bool HealOnlyFightWounds = true;

        // ----- Le possédé, sa Dîme et le combat final -----
        public int DimePerCombat = 1;
        public int DimePerObjective = 1;
        public int DimeWrongVerdict = 2;
        /// À un exorcisme, la bourse non dépensée est divisée par ce nombre avant de passer au nouvel hôte.
        public int DimeInheritDivisor = 2;
        public int ObjectiveSlowRounds = 7;
        public int ObjectiveSlowRoundsBoss = 9;
        public int ObjectiveBleedPercent = 30;
        /// Melchisédech joué par le possédé : PV de base (pour 3 héros en face), énergie, main.
        public int FinalHp = 900;
        public int[] FinalHpByHeroes = { 0, 42, 70, 100, 128 };
        /// 4 énergies et 6 cartes depuis le 23 décembre (3 et 5 avant) : Loïc, « il faut vraiment le buff ». Seul contre trois, il pose une
        /// carte de plus par tour. C'est ce qui pèse le plus chez les robots, et le combat ne s'allonge pas (Docs/COMBAT.md section 16).
        public int BossEnergy = 4;
        public int BossHand = 6;
        /// Cartes que Melchisédech peut poser face cachée par tour. 0 depuis le 18 décembre (Loïc, en le jouant : « ça me propose
        /// encore de cacher mes cartes, je veux pas de ça ») : tout ce qu'il pose se voit.
        public int BossHiddenPerTurn = 0;
        /// La Révélation en duel (ArcanaDuel.cs) : le révélé joue son propre deck. Ce que ses coups et son Armure valent, en % de ce qui
        /// est écrit sur ses cartes (100 : tels quels), et ce qu'un robot de la table craint de lui avant de l'avoir vu jouer.
        public int DuelDamagePercent = 100, DuelArmorPercent = 100, DuelGuess = 10;
        /// Règne : chaque combat terminé sans être démasqué par l'hôte actuel.
        public int ReignHpPercent = 2;
        public int ReignMax = 8;
        public int UnspentDimeHpPercent = 1;
        /// « Pour toujours » : le premier possédé n'a jamais été démasqué.
        public int CovenantForce = 1;
        public string CovenantCard = "sans_pere";
        /// À la moitié de ses PV, les roues du Trône tournent : +1 énergie, deux cartes de plus.
        public int ThroneBelowPercent = 50;
        public string ThroneCard = "roues";
        public int ThroneCards = 2;
        public int SealFleshPercent = 10;
        public int SealWrathForce = 1;
        public string SealThroneEscort = "gomme";
        public int BlessHpPercent = 15;
        public int SharpenForce = 1;
        public string ReinforceFoe = "larve";
        public int CrownHpPercent = 20;
        public int CrownArmor = 25;
        /// Difficulté par chapitre (index 1 à 6) : les héros grossissent, les anges aussi.
        public int[] ChapterHp = { 100, 82, 110, 140, 172, 202, 232 };
        public int[] ChapterDamage = { 100, 24, 28, 33, 38, 44, 50 };   // les anges frappent tous les héros à la fois : la moitié de l'ancien réglage
        /// Melchisédech tenu par le possédé, au bout des six chapitres : sa difficulté propre.
        public int FinalLongHpPercent = 190;
        public int FinalLongDamagePercent = 120;
        /// La même chose en partie courte (deux chapitres).
        public int FinalShortHpPercent = 168;
        public int FinalShortDamagePercent = 124;
        /// PV de Melchisédech selon la classe de celui qui le tient : au combat final, la table joue sans cette classe, et toutes les absences
        /// ne pèsent pas pareil. Refait le 12 décembre avec les cartes d'hôte (le Serpent brûle toute la table, le Poisson aide peu), sur
        /// 8 tablées de robots : avant { crapaud 100, rat 74, hibou 100, serpent 105, poisson 100, chien 95 }.
        public Dictionary<string, int> FinalHostHpPercent = new Dictionary<string, int> { { "crapaud", 97 }, { "rat", 95 }, { "hibou", 92 }, { "serpent", 82 }, { "poisson", 130 }, { "chien", 95 } };
        /// Le Conseil : un Atout piégé par le possédé fait perdre ceci à chaque héros la première fois qu'on le joue ; ce que le piège lui coûte en Dîme ;
        /// nombre d'Atouts mis sur la table à chaque Conseil ; pièces données par un titre du Bilan.
        public int TrapHpLoss = 6;
        public int TrapCost = 1;
        public int AtoutsPerCouncil = 2;
        public int TitleGold = 15;
        /// Ce que le possédé touche, en secret, quand un Conseil se termine sans le mettre sous surveillance.
        public int CouncilDime = 1;
        public int GoldPerFight = 20;
        public int GoldElite = 35;
        public int GoldBoss = 50;
        public int MentionPrice = 45;
        /// « Le Grand Oubli », au bazar de Salem (demande de Loïc du 12 décembre : « permets de réduire son deck à 20 cartes en échange d'une
        /// somme d'argent ») : on ne garde que TrimKeep cartes de son deck, choisies par soi, contre TrimPrice pièces. Une fois par passage,
        /// seulement si le deck a plus de TrimKeep cartes. Prix mesuré aux robots (Docs/COMBAT.md section 13).
        public int TrimKeep = 20, TrimPrice = 150;
    }

    public sealed class ArcanaCatalog
    {
        public readonly Dictionary<string, ArcanaCard> Cards = new Dictionary<string, ArcanaCard>();
        public readonly Dictionary<string, Mention> Mentions = new Dictionary<string, Mention>();
        public readonly Dictionary<string, Foe> Foes = new Dictionary<string, Foe>();
        public readonly Dictionary<string, HeroClass> Classes = new Dictionary<string, HeroClass>();
        public readonly Dictionary<string, Encounter> Encounters = new Dictionary<string, Encounter>();
        public readonly List<string> Neutral = new List<string>();
        /// Les Atouts : cartes sans classe, données par vote au Conseil de fin de chapitre.
        public readonly List<string> Atouts = new List<string>();
        public readonly Dictionary<string, BossCard> BossCards = new Dictionary<string, BossCard>();
        /// Le deck de base de Melchisédech (identifiants répétés).
        public readonly List<string> BossDeck = new List<string>();
        /// Les cartes d'hôte : pour chaque classe, ce que Melchisédech ajoute à son deck quand ce héros le porte (identifiants répétés).
        public readonly Dictionary<string, List<string>> HostDeck = new Dictionary<string, List<string>>();
        public readonly Dictionary<string, PossessedBuy> Buys = new Dictionary<string, PossessedBuy>();
        public readonly Dictionary<string, Objective> Objectives = new Dictionary<string, Objective>();
        public readonly Dictionary<string, VoteEvent> Events = new Dictionary<string, VoteEvent>();
        public readonly Dictionary<string, Relic> Relics = new Dictionary<string, Relic>();
        public readonly Dictionary<string, Fiole> Fioles = new Dictionary<string, Fiole>();
        public readonly Dictionary<string, Familiar> Familiars = new Dictionary<string, Familiar>();
        /// Les styles de jeu des classes (clé = ArcanaCard.Archetype) : nom, phrase, et les trois cartes de leur bagage.
        public readonly Dictionary<string, StyleInfo> Styles = new Dictionary<string, StyleInfo>();
        public Balance Balance = new Balance();

        /// Un identifiant ne sert qu'une fois : une deuxième carte du même nom de code effacerait la première sans rien dire
        /// (c'est arrivé : deux Atouts avaient pris la place de la Braise et de la Transfusion du Serpent).
        public void Add(ArcanaCard c)
        {
            if (Cards.ContainsKey(c.Id)) throw new InvalidOperationException("Deux cartes portent l'identifiant « " + c.Id + " ».");
            Cards[c.Id] = c;
        }
        public void Add(Mention m) => Mentions[m.Id] = m;
        public void Add(Foe f) => Foes[f.Id] = f;
        public void Add(HeroClass h) => Classes[h.Id] = h;
        public void Add(Encounter e) => Encounters[e.Id] = e;
        public void Add(BossCard b) => BossCards[b.Id] = b;
        public void Add(PossessedBuy b) => Buys[b.Id] = b;
        public void Add(Objective o) => Objectives[o.Id] = o;
        public void Add(VoteEvent e) => Events[e.Id] = e;
    }
}
