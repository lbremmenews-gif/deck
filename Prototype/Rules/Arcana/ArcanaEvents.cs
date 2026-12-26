using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Arcana
{
    public enum EvOp
    {
        Nothing, HealAll, LoseHpAll, MaxHpAll, UpgradeAll, CurseAll, GoldAll, Dime,
        /// Sur le joueur désigné :
        HealOne, LoseHpOne, GoldOne, Anoint, Hammer, Search,
        /// Sur tous sauf le désigné :
        UpgradeOthers, HealOthers,
        /// La confiance : si le désigné est le possédé, les anges du prochain combat sont renforcés.
        /// La table lira seulement « Quelqu'un a payé la Dîme », comme pour un achat ordinaire du possédé :
        /// rien ne dit que cela vient de ce vote.
        Trust,
        /// « Le Fez » : le désigné porte le fez jusqu'au combat final. Rien ne se passe sur le moment, quel que soit son camp.
        Fez,
        /// Les grosses récompenses : un coffre de reliques pour la table (EventOutcome.Chest, puis ArcanaRun.ResolveChest),
        /// une relique insigne au choix pour le désigné (EventOutcome.InsigneFor, puis InsigneOffers et GiveRelic),
        /// un écran de souvenirs pour chacun au niveau Amount (EventOutcome.CardTier : 1 élite, 2 boss).
        Chest, InsigneOne, CardsAll,
        /// « Le Pari » : le prochain combat est plus dur, et paie mieux s'il est gagné (ArcanaRun.Wager).
        Wager,
        /// L'enquête contre la puissance. Clue : la table reçoit Amount piste(s) vraie(s), lue(s) par tous (EventOutcome.PublicClues).
        /// ClueOne : le désigné (ou, dans un choix personnel, celui qui a pris cette option) reçoit une piste pour lui seul (EventOutcome.ClueFor).
        /// CardsOne : il choisit un souvenir de niveau Amount (EventOutcome.CardsFor, CardTier). TrimOthers : chacun des autres retire
        /// une carte de base de son deck et améliore Amount carte(s).
        Clue, ClueOne, CardsOne, TrimOthers,
        /// « L'Enlèvement » : le désigné revient avec un membre robot (HeroLoadout.RobotLimb), des cartes OVNI et un Membre fantôme.
        Abduct,
        /// Les événements complotistes (11 décembre) : sur le joueur désigné (ou, dans un choix personnel, sur celui qui a pris l'option).
        /// UpgradeOne : il améliore Amount carte(s). TrimOne : il retire Amount carte(s) de base de son deck. EnergyOne : +Amount énergie
        /// au premier tour de ses Amount prochains combats (comme l'Onction). LoseHpOthers, GoldOthers : sur tous sauf le désigné.
        UpgradeOne, TrimOne, EnergyOne, LoseHpOthers, GoldOthers,
        /// Les Curiosités (19 décembre, à la place des Conclaves). DoorTruth : toute la table lit la vraie distance jusqu'à la Porte de l'étage
        /// (EventOutcome.DoorTruth ; le déroulé l'inscrit sur la carte, comme un Gardien vaincu). DoorTruthOne : le désigné (ou, dans un choix
        /// personnel, celui qui a pris l'option) la lit pour lui seul (EventOutcome.TruthFor), comme par la lucarne du Christ cosmique.
        DoorTruth, DoorTruthOne
    }

    public sealed class EvFx
    {
        public EvOp Op;
        public int Amount;
        public string CardId;
    }

    public sealed class VoteOption
    {
        public string Label;
        public string Text;
        public string Result;
        public List<EvFx> Effects = new List<EvFx>();
    }

    /// Ce que le porteur du Marteau peut infliger à celui qu'il soupçonne.
    public enum SanctionKind
    {
        /// La cible perd la moitié de son argent (et, si c'est le possédé, 1 Dîme, en secret).
        Saisie,
        /// La cible perd un souvenir au hasard (une carte gagnée ; à défaut, rien).
        Confiscation,
        /// La cible commence le prochain combat avec 1 énergie de moins (et, si c'est le possédé, 1 Voix de moins).
        Baillon
    }

    /// Un événement du chemin où la table vote.
    /// Vocal : le micro s'ouvre pour tout le monde pendant DiscussSeconds, puis on vote.
    public sealed class VoteEvent
    {
        public string Id;
        public string Name;
        public string Text;
        /// La règle de l'événement en clair, à afficher sous le texte d'ambiance : ce qu'on fait, ce que ça coûte, ce que ça rapporte.
        public string Rules;
        public VoteMode Mode;
        public bool Vocal;
        public int DiscussSeconds;
        /// Votes Public / Secret / Unanimity : une entrée par choix.
        /// Vote Designate : Options[0] = ce qui arrive au désigné (et aux autres).
        public List<VoteOption> Options = new List<VoteOption>();
        /// Le bulletin en plus du possédé (votes secrets) : compte comme l'option ExtraCountsAs, et ajoute ses effets.
        public VoteOption Extra;
        public int ExtraCountsAs;
        public bool PossessedBreaksTies;
        /// Ne peut arriver qu'une fois par partie (ArcanaRun.CanOffer).
        public bool Unique;
        /// Ce que le désigné lit, lui seul, selon son camp (EventOutcome.Whisper). La table, elle, lit la même chose dans les deux cas.
        public string WhisperLoyal;
        public string WhisperPossessed;
        /// « Le Guichet » : chacun écrit un nom en secret ; nommé au moins NamingThreshold fois, on paie.
        public bool Naming;
        public int NamingThreshold = 2;
        /// « La Cène » (avec Naming) : chacun tend son pain à un autre joueur, en secret. Chaque pain reçu rend Balance.CeneBread PV ; le possédé
        /// peut empoisonner le sien (Spoiled.Label = son bouton) : celui qui le reçoit perd Balance.CenePoison PV à la place (ArcanaRun.ResolveBread).
        public bool Bread;
        /// Événement de confiance (vote Designate) : ce qui arrive à la place d'Options[0] quand le désigné trahit.
        /// Seul le possédé peut trahir (VoteSession.SetSpoil), et cela lui coûte Balance.SpoilCost de Dîme, en secret.
        public VoteOption Spoiled;
        /// Chance qu'un désigné honnête échoue quand même, avec le même texte : un échec n'est donc pas une preuve.
        public int MishapPercent;
        /// « L'Offrande » (vote secret à deux choix, 0 = donner, 1 = garder) : le résultat dépend du nombre de « garder ».
        /// Tiers[0] si tout le monde donne, Tiers[1] pour un « garder », etc. (le dernier vaut pour tout ce qui dépasse).
        public List<VoteOption> Tiers = new List<VoteOption>();
        /// Ce que gagne, pour lui seul, celui qui garde.
        public int KeepGold;
        /// Les phrases du compte, quand ce ne sont pas des enveloppes : [0] personne n'a gardé, [1] un seul, [2] plusieurs ({0} = combien).
        public string[] KeptLines;
        /// Vote à la majorité (Majority) qui n'est pas une pétition : [0] le mot du compte (« Signatures »), [1] la phrase de l'égalité,
        /// [2] un seul perdant, [3] plusieurs ({0} = combien) ; la phrase se finit toute seule par « : N PV de moins chacun. On ne dit pas qui. »
        public string[] MajorityLines;
        /// Choix personnel : chacun choisit pour lui seul, en secret, et reçoit les effets de SON option.
        /// La table lit seulement combien ont pris chaque option, jamais qui.
        public bool Personal;
        /// « Les Backrooms » : chacun choisit une porte en secret, sans parler. Ce qui compte, c'est avec qui on passe (ArcanaRun.ResolveDoors).
        /// Options = les portes. Spoiled.Label = ce que lit le possédé sur son bouton pour vider les bouteilles de son groupe.
        public bool Doors;
        /// Les joueurs sont priés de couper leur micro pendant DiscussSeconds (le contraire de Vocal).
        public bool Silence;
        /// À proposer juste avant un combat (Le Pari).
        public bool BeforeCombat;
        /// Les règles nouvelles des événements plats (10 décembre au soir), chacune résolue à part (ArcanaRun.ResolveScales, ResolveChicken,
        /// ResolveOrdeal, ResolveVials). Scales : la balance juste (Options 0 gauche, 1 droite). Chicken : la gamelle (0 attendre, 1 se servir).
        /// Ordeal : le Trou (désigner ; Spoiled.Label = le bouton du possédé, gratuit). Vials : deux fioles, le possédé seul sait laquelle est bonne.
        public bool Scales, Chicken, Ordeal, Vials;
        /// Les règles des événements complotistes (demande de Loïc du 11 décembre : « plein d'events liés à des théories du complot pour s'en moquer »).
        /// Judgement : « Le Jugement », une fois par étage (ArcanaRun.ResolveJudgement). ColdBlood : le thermomètre du Gala des Reptiliens
        /// (ResolveColdBlood). Majority : la Société de la Terre Plate, la minorité est exclue (ResolveMajority). Threshold : le Chantier des
        /// Pyramides, il faut ThresholdNeed porteurs (ResolveThreshold). Vials marche aussi à 3 réponses, avec Success / Failure à la place des
        /// chiffres de l'Onction.
        public bool Judgement, ColdBlood, Majority, Threshold;
        public int ThresholdNeed = 3;
        /// Ce nombre à une table de n joueurs, et la règle qui le dit : « {0} porteurs », sans « (2 si vous êtes trois) ».
        public int NeedOf(int players) => Math.Min(players, Math.Max(1, ThresholdNeed - (players < 4 ? 1 : 0)));
        public string RulesFor(int players) => Threshold && Rules != null ? string.Format(Rules, NeedOf(players)) : Rules;
        /// Le compte d'un seuil, si l'événement n'est pas celui des pyramides : {0} ceux qui ont porté, {1} ce qu'il fallait.
        public string ThresholdLine;
        /// « Les Pages du Livre » : 0 pour les événements de base ; sinon le numéro de la page qui l'ouvre (ArcanaRun.CanOffer).
        public int Page;
        /// Ce qui arrive à toute la table quand ça réussit (Vials : la bonne réponse ; Threshold : assez de porteurs ; ColdBlood : ce que gagnent
        /// les autres), et quand ça rate. Null : les chiffres d'origine.
        public VoteOption Success, Failure;
        /// Pourquoi ce mode de vote (note de conception, pas affichée).
        public string Why;
    }

    public sealed class EventOutcome
    {
        public int Winner = -1;
        public int Designated = -1;
        public VoteResult Vote;
        /// Ce que toute la table lit.
        public List<string> Lines = new List<string>();
        /// Une ligne pour un seul joueur (WhisperTo), à ne montrer à personne d'autre. Null s'il n'y en a pas.
        public string Whisper;
        public int WhisperTo = -1;
        /// Le Marteau attend que son porteur frappe (ArcanaRun.UseHammer).
        public bool HammerPending;
        /// « La Fouille » : le deck du désigné, montré à tous.
        public List<string> Searched;
        public List<int> Named = new List<int>();
        /// Un coffre de reliques s'ouvre pour la table : l'écran recueille les souhaits puis appelle ArcanaRun.ResolveChest.
        public List<string> Chest;
        /// Ce joueur choisit une relique insigne (ArcanaRun.InsigneOffers puis GiveRelic). -1 : personne.
        public int InsigneFor = -1;
        /// Chaque joueur reçoit un écran de souvenirs de ce niveau (ArcanaRun.Offers(joueur, CardTier)). -1 : non.
        public int CardTier = -1;
        public bool Wagered;
        /// La récompense a été gâchée ou réduite. Public : la table le lit dans le texte. Ce qui suit ne l'est pas.
        public bool Spoiled;
        /// PRIVÉ, jamais montré à la table : le joueur qui a gâché ou réduit la récompense (-1 si personne, ou si c'était un accident).
        /// Sert aux indices (miettes) et aux robots.
        public int SpoiledBy = -1;
        /// Les trois yeux : l'œil que Melchisédech a perdu quand le Jugement a démasqué le possédé (-1 : aucun).
        public int EyeBurst = -1;
        /// « L'Offrande » : combien ont gardé (public), sans dire qui.
        public int Kept;
        /// L'enquête : nombre de pistes vraies que toute la table lit. Le déroulé (fil des indices) les écrit.
        public int PublicClues;
        /// L'enquête : les joueurs qui reçoivent chacun une piste vraie, pour eux seuls. PRIVÉ quand l'événement est un choix personnel.
        public List<int> ClueFor = new List<int>();
        /// Les Curiosités : la vraie distance jusqu'à la Porte, dite à toute la table (DoorTruth) ou à ces seuls joueurs (TruthFor ; PRIVÉ).
        public bool DoorTruth;
        public List<int> TruthFor = new List<int>();
        /// Les joueurs qui choisissent un souvenir de niveau CardTier (ArcanaRun.Offers(joueur, CardTier)). PRIVÉ quand l'événement est un choix personnel.
        public List<int> CardsFor = new List<int>();
        /// Choix personnel : combien ont pris chaque option (public).
        public int[] Counts;
        /// « Les Backrooms » : la porte prise par chaque joueur (public une fois le choix fait), ceux qui se sont perdus (seuls derrière leur porte),
        /// les PV rendus à chacun par l'eau d'amande, et la porte dont les bouteilles étaient vides (-1 : aucune).
        public int[] Doors;
        public List<int> Lost = new List<int>();
        public int[] Water;
        public int DryDoor = -1;
        /// « L'Enlèvement » : le joueur enlevé (-1 : personne), le membre remplacé et les cartes OVNI qu'il rapporte.
        public int Abducted = -1;
        public int RobotLimb = -1;
        public List<string> Ovni = new List<string>();
        /// Les cartes de base qui viennent de quitter les jeux (joueur, carte). PRIVÉ quand l'événement est un choix personnel.
        public List<KeyValuePair<int, CardInst>> Dropped = new List<KeyValuePair<int, CardInst>>();
        /// « Le Jugement » : le désigné était le possédé (public : il revient avec son jeu du premier jour), le nouveau possédé (PRIVÉ),
        /// et les reliques données aux autres (joueur → relique).
        public bool Judged;
        public int NewPossessed = -1;
        public Dictionary<int, string> JudgeRelics = new Dictionary<int, string>();
        /// Les pièces données à la place d'une relique (joueur → pièces), et la carte que reçoit l'innocent jugé (« opprobre »).
        public Dictionary<int, int> JudgeGold = new Dictionary<int, int>();
        public string JudgeCard;
        /// Le thermomètre du Gala : sang froid (public).
        public bool ColdRead;
        /// L'écran du compte rendu, en peu de mots (Loïc, 12 déc.) : le tampon sur le désigné, la phrase courte, ce qui reste à dire.
        /// Null ou vide : l'écran prend les lignes (Lines) telles quelles.
        public string Stamp = "";
        public string Verdict = "";
        public List<string> Short;
    }

    public sealed partial class ArcanaRun
    {
        public int PendingHammer = -1;
        /// « Le Pari » est tenu : le prochain combat est plus dur (Balance.WagerHpPercent, WagerDamagePercent) et, s'il est gagné,
        /// les souvenirs sont tirés un niveau au-dessus et chacun touche Balance.WagerGold.
        public bool Wager;
        private bool _wagered;

        /// Ouvre le vote d'un événement. L'écran y dépose les bulletins (Cast, CastExtra), puis appelle ResolveEvent.
        public VoteSession OpenVote(VoteEvent ev)
        {
            int options = ev.Mode == VoteMode.Designate ? Party.Count : Math.Max(2, ev.Options.Count);
            if (ev.Vials) VialGood = Rng.Next(Math.Max(2, ev.Options.Count));
            return new VoteSession(ev.Mode, options, Enumerable.Range(0, Party.Count), Possessed)
            {
                ExtraBallot = ev.Extra != null, PossessedBreaksTies = ev.PossessedBreaksTies
            };
        }

        /// Les événements déjà joués dans cette partie, et le droit de proposer celui-ci (les uniques ne reviennent pas).
        public readonly HashSet<string> SeenEvents = new HashSet<string>();
        public bool CanOffer(VoteEvent ev) => !(ev.Unique && SeenEvents.Contains(ev.Id)) && !(ev.Bread && (!Eyes || Party.Count < 3)) && Open(ev);

        public EventOutcome ResolveEvent(VoteEvent ev, VoteSession vote)
        {
            var o = new EventOutcome { Vote = vote.Resolve(Rng) };
            SeenEvents.Add(ev.Id);
            o.Winner = o.Vote.Winner;
            foreach (ArcanaEvent e in o.Vote.Events) o.Lines.Add(e.Text);
            VoteOption opt;
            if (ev.Scales) { ResolveScales(ev, vote, o); return o; }
            if (ev.Chicken) { ResolveChicken(ev, vote, o); return o; }
            if (ev.Vials) { ResolveVials(ev, vote, o); return o; }
            if (ev.Ordeal) { ResolveOrdeal(ev, vote, o); return o; }
            if (ev.Judgement) { ResolveJudgement(ev, vote, o); return o; }
            if (ev.ColdBlood) { ResolveColdBlood(ev, vote, o); return o; }
            if (ev.Majority) { ResolveMajority(ev, vote, o); return o; }
            if (ev.Threshold) { ResolveThreshold(ev, vote, o); return o; }
            if (ev.Mode == VoteMode.Designate)
            {
                o.Designated = o.Winner;
                opt = ev.Options[0];
                o.Lines.Add(Party[o.Designated].Name + " est désigné.");
                if (ev.Spoiled != null)
                {
                    // La confiance : le possédé désigné peut gâcher (ça lui coûte de la Dîme) ; un honnête échoue parfois aussi.
                    bool betray = o.Designated == Possessed && vote.Spoil && (Eyes || Dime >= Catalog.Balance.SpoilCost);   // les trois yeux : gratuit
                    if (betray) { if (!Eyes) Dime -= Catalog.Balance.SpoilCost; o.SpoiledBy = Possessed; }
                    if (betray || Rng.Next(100) < ev.MishapPercent) { opt = ev.Spoiled; o.Spoiled = true; }
                }
            }
            else if (ev.Doors) { ResolveDoors(ev, vote, o); return o; }
            else if (ev.Personal)
            {
                // Chacun pour soi, en secret : la table ne lit que le compte.
                o.Counts = new int[ev.Options.Count];
                o.Winner = -1;
                for (int i = 0; i < Party.Count; i++)
                {
                    int b = Math.Max(0, Math.Min(ev.Options.Count - 1, vote.BallotOf(i)));
                    o.Counts[b]++;
                    o.Designated = i;
                    foreach (EvFx fx in ev.Options[b].Effects) ApplyEvent(fx, o);
                }
                o.Designated = -1;
                o.Lines.Add(string.Join(" ", Enumerable.Range(0, ev.Options.Count).Select(k => Quoted(ev.Options[k].Label) + " : " + o.Counts[k] + ".")));
                return o;
            }
            else if (ev.Tiers.Count > 0)
            {
                // L'Offrande : on compte les « garder », sans dire qui. Personne ne tranche rien : à deux contre deux, pas d'« Égalité. Le sort décide. »
                o.Lines.RemoveAll(s => s.StartsWith("Égalité"));
                o.Kept = o.Vote.Tally.Length > 1 ? o.Vote.Tally[1] : 0;
                opt = ev.Tiers[Math.Min(o.Kept, ev.Tiers.Count - 1)];
                o.Spoiled = o.Kept > 0;
                for (int i = 0; i < Party.Count; i++)
                    if (vote.BallotOf(i) == 1) { Party[i].Gold += ev.KeepGold; if (i == Possessed) o.SpoiledBy = i; }
                o.Lines.Add(ev.KeptLines != null && ev.KeptLines.Length >= 3 ? string.Format(ev.KeptLines[Math.Min(2, o.Kept)], o.Kept)
                    : o.Kept == 0 ? "Tout le monde a donné." : o.Kept == 1 ? "Quelqu'un a gardé son enveloppe." : o.Kept + " enveloppes sont restées dans les poches.");
            }
            else
            {
                opt = ev.Options[Math.Max(0, Math.Min(ev.Options.Count - 1, o.Winner))];
                // L'unanimité brisée par le seul possédé : rien ne le dit à la table, mais les indices le savent.
                if (ev.Mode == VoteMode.Unanimity && o.Winner != 0 && Possessed >= 0 && vote.BallotOf(Possessed) != 0
                    && Enumerable.Range(0, Party.Count).All(i => i == Possessed || vote.BallotOf(i) == 0)) { o.Spoiled = true; o.SpoiledBy = Possessed; }
            }
            if (!string.IsNullOrEmpty(opt.Result)) o.Lines.Add(opt.Result);
            foreach (EvFx fx in opt.Effects) ApplyEvent(fx, o);
            if (ev.Extra != null && vote.ExtraUsed)
            {
                if (!string.IsNullOrEmpty(ev.Extra.Result)) o.Lines.Add(ev.Extra.Result);
                foreach (EvFx fx in ev.Extra.Effects) ApplyEvent(fx, o);
            }
            if (ev.WhisperLoyal != null && o.Designated >= 0) { o.WhisperTo = o.Designated; o.Whisper = o.Designated == Possessed ? ev.WhisperPossessed : ev.WhisperLoyal; }
            return o;
        }

        /// « Le Guichet » : names[joueur] = le joueur nommé, ou -1 pour « rien à déclarer ».
        public EventOutcome ResolveNaming(VoteEvent ev, IDictionary<int, int> names)
        {
            var o = new EventOutcome();
            var tally = new int[Party.Count];
            foreach (KeyValuePair<int, int> n in names)
                if (n.Value >= 0 && n.Value < Party.Count && n.Value != n.Key) tally[n.Value]++;
            o.Counts = tally;
            o.Short = new List<string>();
            o.Lines.Add("Dénonciations reçues : " + string.Join(", ", Enumerable.Range(0, Party.Count).Select(i => Party[i].Name + " " + tally[i])) + ".");
            for (int i = 0; i < Party.Count; i++)
            {
                if (tally[i] < ev.NamingThreshold) continue;
                o.Named.Add(i);
                Party[i].Deck.Add(new CardInst { Def = Catalog.Cards["stigmate"] });
                // Rien de public ne dit si le dénoncé était possédé : seule la bourse secrète bouge, et lui seul le sait.
                bool was = i == Possessed;
                o.Lines.Add(Party[i].Name + " a été dénoncé " + tally[i] + " fois : une Malédiction (Stigmate) entre dans son deck.");
                o.Short.Add(Party[i].Name + " a été dénoncé " + tally[i] + " fois.");
                if (Eyes) continue;   // les trois yeux : plus de bourse secrète
                if (was) Dime = Math.Max(0, Dime - 1); else if (Possessed >= 0) Dime++;
                o.Lines.Add("Le guichet a transmis. Si c'était le possédé, sa bourse perd 1 Dîme ; si c'était un innocent, elle en gagne 1. Le guichet ne dit pas lequel.");
                if (Possessed >= 0)
                {
                    o.WhisperTo = Possessed;
                    o.Whisper = (o.Whisper == null ? "" : o.Whisper + " ") + (was ? "C'est toi qu'ils ont dénoncé : ta bourse perd 1 Dîme." : "Ils ont dénoncé un innocent : ta bourse gagne 1 Dîme.");
                }
            }
            if (o.Named.Count == 0)
            {
                o.Lines.Add("Personne n'a été dénoncé deux fois. Il ne se passe rien, le guichet ferme.");
                o.Short.Add("Personne n'a été dénoncé deux fois."); o.Short.Add("Il ne se passe rien, le guichet ferme.");
            }
            return o;
        }

        /// « La Cène » : gifts[joueur] = celui à qui il tend son pain. La table lit combien de pains chacun a reçus et qui a mordu dans le pain
        /// empoisonné (Designated), jamais qui a tendu quoi. Le pain du possédé n'est empoisonné que s'il l'a voulu (poisoned).
        public EventOutcome ResolveBread(VoteEvent ev, IDictionary<int, int> gifts, bool poisoned)
        {
            Balance b = Catalog.Balance;
            var o = new EventOutcome();
            SeenEvents.Add(ev.Id);
            var got = new int[Party.Count];
            int victim = -1;
            foreach (KeyValuePair<int, int> g in gifts)
            {
                if (g.Value < 0 || g.Value >= Party.Count || g.Value == g.Key) continue;
                if (poisoned && g.Key == Possessed) victim = g.Value; else got[g.Value]++;
            }
            o.Counts = Enumerable.Range(0, Party.Count).Select(i => got[i] + (i == victim ? 1 : 0)).ToArray();
            o.Short = new List<string>();
            o.Lines.Add("Pains reçus : " + string.Join(", ", Enumerable.Range(0, Party.Count).Select(i => Party[i].Name + " " + o.Counts[i])) + ".");
            for (int i = 0; i < Party.Count; i++) if (got[i] > 0) HealPlayer(i, got[i] * b.CeneBread);
            if (victim >= 0)
            {
                Party[victim].Hp = Math.Max(1, Party[victim].Hp - b.CenePoison);
                o.Designated = victim;
                o.Lines.Add(Party[victim].Name + " a mordu dans un pain empoisonné : " + b.CenePoison + " PV de moins. Quelqu'un le lui a tendu en souriant.");
                o.Short.Add(Party[victim].Name + " a mordu dans un pain empoisonné : " + b.CenePoison + " PV de moins."); o.Short.Add("Quelqu'un le lui a tendu en souriant.");
            }
            else
            {
                o.Lines.Add("Tous les pains étaient bons : chacun regagne " + b.CeneBread + " PV par pain reçu.");
                o.Short.Add("Tous les pains étaient bons."); o.Short.Add("Chacun regagne " + b.CeneBread + " PV par pain reçu.");
            }
            return o;
        }

        private void ApplyEvent(EvFx fx, EventOutcome o)
        {
            switch (fx.Op)
            {
                case EvOp.HealAll: for (int i = 0; i < Party.Count; i++) HealPlayer(i, fx.Amount); break;
                case EvOp.LoseHpAll: for (int i = 0; i < Party.Count; i++) Party[i].Hp = Math.Max(1, Party[i].Hp - fx.Amount); break;
                case EvOp.MaxHpAll:
                    for (int i = 0; i < Party.Count; i++)
                    {
                        Party[i].MaxHp = Math.Max(10, MaxHpOf(i) + fx.Amount);
                        Party[i].Hp = Math.Min(Party[i].MaxHp, Party[i].Hp + Math.Max(0, fx.Amount));
                    }
                    break;
                case EvOp.UpgradeAll: for (int i = 0; i < Party.Count; i++) UpgradeRandom(i, fx.Amount); break;
                case EvOp.UpgradeOthers: for (int i = 0; i < Party.Count; i++) if (i != o.Designated) UpgradeRandom(i, fx.Amount); break;
                case EvOp.HealOthers: for (int i = 0; i < Party.Count; i++) if (i != o.Designated) HealPlayer(i, fx.Amount); break;
                case EvOp.Fez:
                    Fez = o.Designated;
                    break;
                case EvOp.Chest: o.Chest = OpenChest().Select(r => r.Id).ToList(); break;
                case EvOp.InsigneOne: o.InsigneFor = o.Designated; break;
                case EvOp.CardsAll: o.CardTier = Math.Max(0, Math.Min(2, fx.Amount)); OfferTier = o.CardTier; break;
                case EvOp.Wager: Wager = true; o.Wagered = true; break;
                case EvOp.Clue: o.PublicClues += Math.Max(1, fx.Amount); break;
                case EvOp.ClueOne: if (o.Designated >= 0) o.ClueFor.Add(o.Designated); break;
                case EvOp.DoorTruth: o.DoorTruth = true; break;
                case EvOp.DoorTruthOne: if (o.Designated >= 0) o.TruthFor.Add(o.Designated); break;
                case EvOp.CardsOne:
                    if (o.Designated >= 0) { o.CardsFor.Add(o.Designated); o.CardTier = Math.Max(0, Math.Min(2, fx.Amount)); OfferTier = o.CardTier; }
                    break;
                case EvOp.TrimOthers:
                    for (int i = 0; i < Party.Count; i++)
                    {
                        if (i == o.Designated) continue;
                        DropBasics(i, 1, o.Dropped);
                        UpgradeRandom(i, fx.Amount);
                    }
                    break;
                case EvOp.Abduct: if (o.Designated >= 0) Abduct(o.Designated, o); break;
                case EvOp.UpgradeOne: if (o.Designated >= 0) UpgradeRandom(o.Designated, Math.Max(1, fx.Amount)); break;
                case EvOp.TrimOne: if (o.Designated >= 0) DropBasics(o.Designated, Math.Max(1, fx.Amount), o.Dropped); break;
                case EvOp.EnergyOne: if (o.Designated >= 0) Party[o.Designated].AnointFights = Math.Max(Party[o.Designated].AnointFights, Math.Max(1, fx.Amount)); break;
                case EvOp.LoseHpOthers: for (int i = 0; i < Party.Count; i++) if (i != o.Designated) Party[i].Hp = Math.Max(1, Party[i].Hp - fx.Amount); break;
                case EvOp.GoldOthers: for (int i = 0; i < Party.Count; i++) if (i != o.Designated) Party[i].Gold = Math.Max(0, Party[i].Gold + fx.Amount); break;
                case EvOp.Trust:
                    if (o.Designated >= 0 && o.Designated == Possessed) { Pending.Add("benir"); Pending.Add("aiguiser"); }
                    break;
                case EvOp.CurseAll: foreach (HeroLoadout p in Party) p.Deck.Add(new CardInst { Def = Catalog.Cards[fx.CardId ?? "stigmate"] }); break;
                case EvOp.GoldAll: foreach (HeroLoadout p in Party) p.Gold = Math.Max(0, p.Gold + fx.Amount); break;
                case EvOp.Dime:
                    if (Eyes) { for (int i = 0; i < fx.Amount; i++) ReopenEye(); break; }   // les trois yeux : la table a raté, un œil déjà ouvert se rouvre
                    DimeGauge = Math.Max(0, DimeGauge + fx.Amount);
                    if (Possessed >= 0) Dime = Math.Max(0, Dime + fx.Amount);
                    break;
                case EvOp.HealOne: if (o.Designated >= 0) HealPlayer(o.Designated, fx.Amount); break;
                case EvOp.LoseHpOne: if (o.Designated >= 0) Party[o.Designated].Hp = Math.Max(1, Party[o.Designated].Hp - fx.Amount); break;
                case EvOp.GoldOne: if (o.Designated >= 0) Party[o.Designated].Gold = Math.Max(0, Party[o.Designated].Gold + fx.Amount); break;
                case EvOp.Anoint: if (o.Designated >= 0) Party[o.Designated].Anointed += Math.Max(1, fx.Amount); break;
                case EvOp.Hammer: PendingHammer = o.Designated; o.HammerPending = o.Designated >= 0; break;
                case EvOp.Search:
                    if (o.Designated >= 0) o.Searched = Party[o.Designated].Deck.Select(c => c.Label + (c.Def.Louche ? " (louche)" : "")).ToList();
                    break;
            }
        }

        private bool? _backrooms;
        /// « Les Backrooms » n'arrivent qu'à peu près une partie sur quatre (Balance.BackroomsPercent). Tiré une fois par partie, à la première lecture.
        /// Le tirage a son propre dé, pour ne rien changer au reste de la partie.
        public bool BackroomsDue
        {
            get { if (_backrooms == null) _backrooms = new Rng(unchecked(Rng.State * 31UL + 977UL)).Next(100) < Catalog.Balance.BackroomsPercent; return _backrooms.Value; }
            set { _backrooms = value; }
        }

        private static string Names(IList<string> n) => n.Count <= 1 ? string.Concat(n) : string.Join(", ", n.Take(n.Count - 1)) + " et " + n[n.Count - 1];

        /// « Les Backrooms » : ceux qui ont pris la même porte se retrouvent et boivent l'eau d'amande (Balance.BackroomsWaterPerHero PV
        /// par héros présent derrière cette porte). Celui qui est seul derrière la sienne se perd : pas d'eau, et « Déjà-vu » pendant
        /// Balance.BackroomsDejaVuFights combats. Le possédé qui retrouve quelqu'un peut avoir tout bu avant (Balance.SpoilCost de Dîme, en secret) ;
        /// les bouteilles sont parfois vides toutes seules (Balance.BackroomsMishapPercent) : une porte vide n'est pas une preuve.
        /// Tout est public, sauf qui a bu.
        private void ResolveDoors(VoteEvent ev, VoteSession vote, EventOutcome o)
        {
            Balance b = Catalog.Balance;
            o.Lines.Clear(); o.Winner = -1;
            int n = ev.Options.Count;
            var behind = new List<int>[n];
            for (int d = 0; d < n; d++) behind[d] = new List<int>();
            o.Doors = new int[Party.Count]; o.Water = new int[Party.Count]; o.Counts = new int[n];
            for (int i = 0; i < Party.Count; i++)
            {
                int d = Math.Max(0, Math.Min(n - 1, vote.BallotOf(i)));
                o.Doors[i] = d; behind[d].Add(i); o.Counts[d]++;
            }
            if (Possessed >= 0 && vote.Spoil && (Eyes || Dime >= b.SpoilCost) && behind[o.Doors[Possessed]].Count >= 2)
            {
                if (!Eyes) Dime -= b.SpoilCost;
                o.SpoiledBy = Possessed; o.DryDoor = o.Doors[Possessed];
            }
            else if (Rng.Next(100) < b.BackroomsMishapPercent)
            {
                List<int> groups = Enumerable.Range(0, n).Where(d => behind[d].Count >= 2).ToList();
                if (groups.Count > 0) o.DryDoor = groups[Rng.Next(groups.Count)];
            }
            o.Spoiled = o.DryDoor >= 0;
            for (int d = 0; d < n; d++)
            {
                if (behind[d].Count < 2) continue;
                string who = Names(behind[d].Select(i => Party[i].Name).ToList());
                if (d == o.DryDoor) { o.Lines.Add("« " + ev.Options[d].Label + " » : " + who + " se retrouvent. Les bouteilles d'eau d'amande sont là, débouchées, vides. Personne ne gagne de PV."); continue; }
                int heal = b.BackroomsWaterPerHero * behind[d].Count;
                foreach (int i in behind[d]) { int before = Party[i].Hp; HealPlayer(i, heal); o.Water[i] = Party[i].Hp - before; }
                o.Lines.Add("« " + ev.Options[d].Label + " » : " + who + " se retrouvent et boivent l'eau d'amande. " + heal + " PV chacun.");
            }
            for (int d = 0; d < n; d++)
            {
                if (behind[d].Count != 1) continue;
                int i = behind[d][0];
                Party[i].DejaVu = Math.Max(Party[i].DejaVu, b.BackroomsDejaVuFights);
                o.Lost.Add(i);
                o.Lines.Add("« " + ev.Options[d].Label + " » : " + Party[i].Name + " l'a prise tout seul. Il ressort longtemps après les autres, et pas tout à fait seul. Il garde Déjà-vu pendant " + b.BackroomsDejaVuFights + " combats.");
            }
            if (o.Lost.Count == 0 && o.DryDoor < 0 && behind.Any(g => g.Count == Party.Count) && Party.Count > 1) o.Lines.Add("Personne ne manque. Derrière vous, la porte n'est plus là.");
        }

        // ---------------------------------------------------------------- les règles nouvelles des événements plats (10 décembre au soir)

        /// « La Balance juste » : chacun pose un caillou en secret. Droite (autant de chaque côté ; à un près si la table est impaire) :
        /// chacun ScalesEvenHeal PV et ScalesEvenUp carte améliorée. Penchée : seul le côté le plus lourd paie, moins. La table lit les deux
        /// comptes, jamais qui. Il faut donc s'entendre à voix haute sur qui pose où ; celui qui fait pencher se cache dans le compte.
        private void ResolveScales(VoteEvent ev, VoteSession vote, EventOutcome o)
        {
            Balance b = Catalog.Balance;
            o.Lines.Clear(); o.Winner = -1;
            o.Counts = new int[2];
            for (int i = 0; i < Party.Count; i++) o.Counts[Math.Max(0, Math.Min(1, vote.BallotOf(i)))]++;
            int l = o.Counts[0], r = o.Counts[1];
            // le compte des cailloux, la table le lit déjà dans l'urne (ArcanaGame : « Dans l'urne : … »)
            if (Math.Abs(l - r) <= Party.Count % 2)
            {
                for (int i = 0; i < Party.Count; i++) { HealPlayer(i, b.ScalesEvenHeal); UpgradeRandom(i, b.ScalesEvenUp); }
                o.Lines.Add("La balance reste droite. Elle sonne comme une cloche : chacun récupère " + b.ScalesEvenHeal + " PV et améliore " + Cards(b.ScalesEvenUp) + ".");
                return;
            }
            o.Spoiled = true;
            o.Winner = l > r ? 0 : 1;
            // PRIVÉ : le possédé du côté lourd a fait pencher (les indices le savent, la table ne lit que le compte)
            if (Possessed >= 0 && vote.BallotOf(Possessed) == o.Winner) o.SpoiledBy = Possessed;
            if (o.Winner == 0) { for (int i = 0; i < Party.Count; i++) HealPlayer(i, b.ScalesLeftHeal); o.Lines.Add("Elle penche à gauche. Le plateau touche terre : chacun récupère " + b.ScalesLeftHeal + " PV, pas plus."); }
            else { for (int i = 0; i < Party.Count; i++) UpgradeRandom(i, b.ScalesRightUp); o.Lines.Add("Elle penche à droite. Le plateau touche terre : chacun améliore " + Cards(b.ScalesRightUp) + ", pas plus."); }
        }

        /// « La Gamelle » (la poule mouillée) : chacun choisit en secret d'attendre son tour ou de se servir. Personne ne se sert : on partage,
        /// GamelleShare PV chacun. Un seul se sert : GamelleSolo PV pour lui, et toute la table sait qui. Deux ou plus : la gamelle se renverse,
        /// chacun d'eux perd GamelleSpill PV, et toute la table sait qui.
        private void ResolveChicken(VoteEvent ev, VoteSession vote, EventOutcome o)
        {
            Balance b = Catalog.Balance;
            o.Lines.Clear(); o.Winner = -1;
            List<int> took = Enumerable.Range(0, Party.Count).Where(i => vote.BallotOf(i) == 1).ToList();
            o.Counts = new[] { Party.Count - took.Count, took.Count };
            o.Named.AddRange(took);
            if (took.Count == 0)
            {
                for (int i = 0; i < Party.Count; i++) HealPlayer(i, b.GamelleShare);
                o.Lines.Add("Tout le monde a attendu son tour. Alors on partage, une cuillère chacun : " + b.GamelleShare + " PV pour tout le monde.");
                return;
            }
            o.Spoiled = true;
            if (Possessed >= 0 && took.Contains(Possessed)) o.SpoiledBy = Possessed;
            if (took.Count == 1)
            {
                HealPlayer(took[0], b.GamelleSolo);
                o.Designated = took[0];
                o.Lines.Add(Party[took[0]].Name + " s'est servi pendant que les autres attendaient. Il vide la gamelle : " + b.GamelleSolo + " PV pour lui seul.");
                return;
            }
            foreach (int i in took) Party[i].Hp = Math.Max(1, Party[i].Hp - b.GamelleSpill);
            o.Lines.Add(Names(took.Select(i => Party[i].Name).ToList()) + " ont plongé la patte en même temps. La gamelle se renverse : personne ne mange, et chacun d'eux perd " + b.GamelleSpill + " PV.");
        }

        /// « Le Trou » (l'ordalie) : la table désigne qui descend. Le Trou mord un loyal de TrouBite PV (sauf une fois sur TrouSpareOneIn) ;
        /// il ne mord jamais le possédé, sauf si celui-ci l'a voulu (bouton discret, gratuit) pour ne pas se trahir. Les autres améliorent
        /// TrouUp cartes, quoi qu'il arrive. La table lit seulement s'il a été mordu ou non.
        private void ResolveOrdeal(VoteEvent ev, VoteSession vote, EventOutcome o)
        {
            Balance b = Catalog.Balance;
            o.Designated = o.Winner;
            int d = o.Designated;
            o.Lines.Add(Party[d].Name + " est désigné. Il descend.");
            bool poss = d == Possessed;
            bool bitten = poss ? vote.Spoil : Rng.Next(Math.Max(1, b.TrouSpareOneIn)) != 0;
            if (bitten)
            {
                Party[d].Hp = Math.Max(1, Party[d].Hp - b.TrouBite);
                o.Lines.Add("Le Trou l'a mordu : il perd " + b.TrouBite + " PV. Il remonte en serrant les dents.");
            }
            else
            {
                o.Spoiled = true;   // public : « il n'a rien » ; ce qui suit ne l'est pas
                o.Lines.Add("Il remonte sans une égratignure. Le Trou ne mord jamais ce qui lui appartient… ou il n'avait pas faim.");
            }
            for (int i = 0; i < Party.Count; i++) if (i != d) UpgradeRandom(i, b.TrouUp);
            o.Lines.Add("Les autres améliorent " + Cards(b.TrouUp) + ".");
        }

        /// « L'Onction » (le possédé sait) : deux fioles, une seule est bonne ; seul le possédé le sait (VialGood, tiré à l'ouverture du vote).
        /// Vote à patte levée. Bonne : +1 énergie au premier tour des VialFights prochains combats pour chacun. Mauvaise : VialBad PV de moins
        /// pour chacun. La table apprend ensuite laquelle était la bonne : qui a poussé vers l'autre ?
        private void ResolveVials(VoteEvent ev, VoteSession vote, EventOutcome o)
        {
            Balance b = Catalog.Balance;
            string tie = o.Lines.FirstOrDefault(s => s.StartsWith("Égalité"));   // à deux contre deux, on dit qui tranche
            o.Lines.Clear();
            int n = Math.Max(2, ev.Options.Count);
            int w = Math.Max(0, Math.Min(n - 1, o.Winner));
            o.Winner = w;
            o.Counts = new int[n];
            for (int i = 0; i < Party.Count; i++) o.Counts[Math.Max(0, Math.Min(n - 1, vote.BallotOf(i)))]++;
            o.Lines.Add(tie ?? (ev.Success != null ? "La table choisit « " : "La table boit « ") + ev.Options[w].Label + " » (" + o.Counts[w] + " patte" + (o.Counts[w] > 1 ? "s" : "") + " levée" + (o.Counts[w] > 1 ? "s" : "") + ").");
            if (w == VialGood)
            {
                if (ev.Success != null)
                {
                    if (!string.IsNullOrEmpty(ev.Success.Result)) o.Lines.Add(ev.Success.Result);
                    foreach (EvFx fx in ev.Success.Effects) ApplyEvent(fx, o);
                    return;
                }
                foreach (HeroLoadout p in Party) p.AnointFights = Math.Max(p.AnointFights, b.VialFights);
                o.Lines.Add("C'était la bonne. Ça sent le pain chaud : chacun a 1 énergie de plus au premier tour des " + b.VialFights + " prochains combats.");
            }
            else
            {
                o.Spoiled = true;
                if (Possessed >= 0 && vote.BallotOf(Possessed) == w) o.SpoiledBy = Possessed;
                if (ev.Failure != null)
                {
                    if (!string.IsNullOrEmpty(ev.Failure.Result)) o.Lines.Add(ev.Failure.Result);
                    foreach (EvFx fx in ev.Failure.Effects) ApplyEvent(fx, o);
                    o.Lines.Add("La bonne était « " + ev.Options[VialGood].Label + " ».");
                    return;
                }
                foreach (HeroLoadout p in Party) p.Hp = Math.Max(1, p.Hp - b.VialBad);
                o.Lines.Add("C'était la mauvaise. Ça brûle : chacun perd " + b.VialBad + " PV. La bonne était « " + ev.Options[VialGood].Label + " ».");
            }
        }

        /// L'Onction : la fiole qui est bonne (0 ou 1), tirée à l'ouverture du vote ; seul le possédé la connaît.
        public int VialGood;

        private static string Cards(int n) => n <= 1 ? "une carte" : n + " cartes";

        private bool? _abduction;
        /// « L'Enlèvement » n'arrive qu'à peu près une partie sur cinq (Balance.AbductionPercent). Tiré une fois par partie, à la première lecture :
        /// le déroulé le lit au départ et, si c'est vrai, glisse l'événement « enlevement » à la place d'un événement du chemin.
        public bool AbductionDue
        {
            get { if (_abduction == null) _abduction = Rng.Next(100) < Catalog.Balance.AbductionPercent; return _abduction.Value; }
            set { _abduction = value; }
        }

        /// Le joueur enlevé revient : un membre en moins (un Membre fantôme entre dans son deck), un membre robot à la place (visible de tous),
        /// et des cartes OVNI : toujours le Rayon Laser, les autres tirées au hasard. Rien, dans ce que lit la table, ne dépend de son camp.
        private void Abduct(int player, EventOutcome o)
        {
            HeroLoadout l = Party[player];
            l.RobotLimb = Rng.Next(4);
            List<string> pool = Catalog.Cards.Values.Where(c => c.Archetype == "ovni" && c.Id != "rayon_laser").Select(c => c.Id).OrderBy(_ => Rng.Next(1000)).ToList();
            var got = new List<string> { "rayon_laser" };
            got.AddRange(pool.Take(Math.Max(0, Catalog.Balance.OvniCards - 1)));
            foreach (string id in got) l.Deck.Add(new CardInst { Def = Catalog.Cards[id] });
            l.Deck.Add(new CardInst { Def = Catalog.Cards["parasite"] });
            o.Abducted = player; o.RobotLimb = l.RobotLimb; o.Ovni = got;
            // le Poisson n'a que sa queue (planche robot0), le Chien a quatre pattes
            string limb = l.ClassId == ArcanaContent.Serpent ? "le bout de sa queue"
                : l.ClassId == "poisson" ? "sa queue"
                : l.ClassId == "chien" ? new[] { "sa patte avant gauche", "sa patte avant droite", "sa patte arrière gauche", "sa patte arrière droite" }[l.RobotLimb]
                : new[] { "son bras gauche", "son bras droit", "sa jambe gauche", "sa jambe droite" }[l.RobotLimb];
            o.Lines.Add(l.Name + " revient au matin, posé au milieu du chemin comme un colis. Il lui manque " + limb + " ; à la place, quelque chose en fer-blanc qui bourdonne.");
            o.Lines.Add("Dans son deck : " + string.Join(", ", got.Select(id => "« " + Catalog.Cards[id].Name + " »")) + ", et un « Membre fantôme ».");
        }

        private void UpgradeRandom(int player, int n)
        {
            for (int k = 0; k < Math.Max(1, n); k++)
            {
                List<CardInst> pool = Party[player].Deck.Where(c => !c.Up && c.Def.Kind != CardKind.Malediction).ToList();
                if (pool.Count == 0) return;
                pool[Rng.Next(pool.Count)].Up = true;
            }
        }

        /// Le porteur du Marteau frappe celui qu'il soupçonne. Renvoie ce que toute la table lit.
        /// Ce que le possédé perd en plus (Dîme, Voix) ne se voit pas.
        public string UseHammer(int judge, int target, SanctionKind kind)
        {
            if (judge != PendingHammer || target == judge || target < 0 || target >= Party.Count) return null;
            PendingHammer = -1;
            HeroLoadout t = Party[target];
            bool poss = target == Possessed;
            switch (kind)
            {
                case SanctionKind.Saisie:
                    {
                        int taken = t.Gold / 2;
                        t.Gold -= taken;
                        if (poss) Dime = Math.Max(0, Dime - 1);
                        return Party[judge].Name + " saisit " + taken + " pièces à " + t.Name + ".";
                    }
                case SanctionKind.Confiscation:
                    {
                        List<CardInst> pool = t.Deck.Where(c => c.Def.Rarity != Rarity.Depart && c.Def.Kind != CardKind.Malediction).ToList();
                        if (pool.Count == 0) return Party[judge].Name + " fouille " + t.Name + ", qui n'a rien qu'on puisse confisquer.";
                        CardInst c = pool[Rng.Next(pool.Count)];
                        t.Deck.Remove(c);
                        return Party[judge].Name + " confisque « " + c.Label + " » à " + t.Name + ".";
                    }
                default:
                    t.FirstTurnEnergy -= 1;
                    if (poss) t.VoiceDelta -= 1;
                    return Party[judge].Name + " bâillonne " + t.Name + ", qui aura 1 énergie de moins au début du prochain combat.";
            }
        }
    }
}
