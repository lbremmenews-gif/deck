using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Arcana
{
    /// Ce que fait une relique. Une relique peut porter plusieurs effets.
    public enum RelicKind
    {
        /// Au début de chaque combat (au premier tour, main piochée).
        StartArmor, StartForce, StartMarkAll, StartBurnAll, StartForge, StartCandle, StartBabioles, StartEcho, StartArmorWounded, StartCurseAlly,
        /// Avant le premier tour : cartes ou énergie en plus au premier tour.
        StartDraw, StartEnergy,
        /// À chaque tour (ou tous les Every tours).
        TurnArmor, TurnEnergy, TurnDraw, TurnLowHpArmor,
        /// Quand un ange tombe (avant le 8 décembre au soir : quand la table déclenchait un Assaut général).
        ArcaneArmorAll, ArcaneEnergyAll,
        /// Hors combat.
        MaxHp, HealAfter, HotelHeal, Gold, GoldAllies, ExtraOffer,
        /// Pour le possédé seulement : Voix en plus par combat.
        Voices,
        /// Un pouvoir permanent du jeu (PassiveKind), actif dès le début de chaque combat.
        Passive,
        /// Les Pages du Livre (20 décembre, ArcanaPages.cs). Au début de chaque combat : Glissant ; du Croc ; un allié au hasard perd des PV.
        StartSlip, StartFang, StartHurtAlly,
        /// Quand un ange tombe : chaque héros pioche Amount cartes.
        ArcaneDrawAll,
        /// Après chaque combat gagné : Amount cartes de son deck améliorées au hasard.
        UpgradeAfter
    }

    public sealed class RelicFx
    {
        public RelicKind Kind;
        public int Amount;
        public int Every;
        public PassiveKind Passive;
        public string CardId;
    }

    /// Une relique : un objet volé au Paradis, gardé toute la partie, visible de toute la table.
    /// Comme dans le jeu d'origine : une de départ par classe (le don de la classe), un coffre après chaque élite
    /// (une relique par joueur, deux joueurs ne prennent pas la même), une relique insigne au choix après chaque boss.
    public sealed class Relic
    {
        public string Id;
        public string Name;
        /// "" : pour tout le monde. Sinon réservée à cette classe.
        public string ClassId = "";
        /// Relique insigne : ne sort qu'après un boss.
        public bool Insigne;
        /// Louche : elle a l'air bonne pour celui qui la porte, elle abîme la table (ou sert mieux le possédé).
        public bool Louche;
        /// Trophée : ne sort d'aucun coffre, d'aucun choix d'insigne, d'aucun événement. On ne le gagne que d'une seule façon, écrite dans How.
        public bool Trophy;
        /// Pour un trophée : la seule façon de le gagner, en une phrase (pour la Collection et la bulle).
        public string How = "";
        /// Ordinaire : ce qui peut sortir d'un coffre, du Bagage ou du Jugement.
        public bool Ordinary => !Insigne && !Louche && !Trophy;
        public string Text;
        /// Ce qu'on dessine : l'objet.
        public string Scene;
        /// Note pour les robots.
        public int Note;
        public List<RelicFx> Effects = new List<RelicFx>();
        /// « Les Pages du Livre » : 0 pour les reliques de base ; sinon le numéro de la page qui l'ouvre (ArcanaRun.Pages, ArcanaRun.CanUse).
        public int Page;

        public int Sum(RelicKind k) => Effects.Where(e => e.Kind == k).Sum(e => e.Amount);
    }

    /// Ce que le coffre a donné à un joueur.
    public sealed class ChestResult
    {
        public int Player;
        /// null : rien d'utilisable ne restait, le joueur reçoit de l'or à la place.
        public string RelicId;
        /// Deux joueurs voulaient la même : le coffre a tiré au sort.
        public bool Contested;
        /// Ce joueur a perdu le tirage et a reçu autre chose que ce qu'il voulait.
        public bool Lost;
        public int Gold;
    }

    public static class ArcanaRelics
    {
        private static RelicFx E(RelicKind k, int n = 1, int every = 0) => new RelicFx { Kind = k, Amount = n, Every = every };
        private static RelicFx P(PassiveKind p, int n = 1) => new RelicFx { Kind = RelicKind.Passive, Passive = p, Amount = n };

        private static void Add(ArcanaCatalog c, string id, string name, string cls, bool insigne, int note, string text, string scene, params RelicFx[] fx)
        {
            var r = new Relic { Id = id, Name = name, ClassId = cls, Insigne = insigne, Note = note, Text = text, Scene = scene };
            r.Effects.AddRange(fx);
            c.Relics[id] = r;
        }

        public static void Build(ArcanaCatalog c)
        {
            const string All = "";
            // --- Pour tout le monde, dans les coffres des élites ---
            Add(c, "dent_de_lait", "La Dent de Lait", All, false, 6, "Au début de chaque combat, gagne 8 Armure.",
                "Une minuscule dent d'ange dans un écrin beaucoup trop grand.", E(RelicKind.StartArmor, 8));
            Add(c, "auriculaire", "L'Auriculaire Béni", All, false, 8, "Au premier tour de chaque combat, pioche 2 cartes de plus.",
                "Un petit doigt dressé sous une cloche de verre ; il pointe toujours vers la sortie.", E(RelicKind.StartDraw, 2));
            Add(c, "plume_tombee", "La Plume Tombée", All, false, 8, "Au premier tour de chaque combat, gagne 1 énergie.",
                "Une plume blanche, longue comme un bras, pliée en quatre dans une poche.", E(RelicKind.StartEnergy, 1));
            Add(c, "fiole_larmes", "La Fiole de Larmes", All, false, 6, "Au Carole Hotel, récupère 12 PV de plus.",
                "Une fiole bouchée à la cire ; dedans, une seule larme, énorme.", E(RelicKind.HotelHeal, 12));
            Add(c, "rotule", "La Rotule du Portier", All, false, 5, "+8 PV max.",
                "Une rotule polie comme une boule d'escalier, avec une étiquette de consigne.", E(RelicKind.MaxHp, 8));
            Add(c, "ongle_incarne", "L'Ongle Incarné", All, false, 7, "Au début de chaque combat, pose 1 de ta Marque sur chaque ennemi.",
                "Un ongle doré planté dans un coussin de velours, comme une épingle.", E(RelicKind.StartMarkAll, 1));
            Add(c, "tronc", "Le Tronc des Pauvres", All, false, 3, "Après chaque combat gagné, gagne 12 pièces de plus.",
                "Un tronc d'église arraché du mur, encore avec ses vis ; il tinte quand on marche.", E(RelicKind.Gold, 12));
            Add(c, "oeil_de_verre", "L'Œil de Verre", All, false, 6, "Tes écrans de souvenirs proposent une carte de plus.",
                "Un œil de verre qui regarde ailleurs que là où on le pose.", E(RelicKind.ExtraOffer, 1));
            Add(c, "chapelet", "Le Chapelet Sans Fin", All, false, 7, "Tous les 3 tours, gagne 1 énergie.",
                "Un chapelet dont on ne trouve pas le bout ; il fait trois fois le tour du cou.", E(RelicKind.TurnEnergy, 1, 3));
            Add(c, "vertebre", "La Vertèbre de Secours", All, false, 6, "Au début de ton tour, si tu es à la moitié de tes PV ou moins, gagne 6 Armure.",
                "Une vertèbre accrochée derrière une vitre, avec un petit marteau.", E(RelicKind.TurnLowHpArmor, 6));
            Add(c, "calice", "Le Calice Ébréché", All, false, 6, "Quand un ange tombe, chaque héros gagne 6 Armure.",
                "Un calice ébréché d'un côté ; quatre pailles dedans.", E(RelicKind.ArcaneArmorAll, 6));
            Add(c, "clochette", "La Clochette du Bedeau", All, false, 5, "Au début de chaque combat, le héros le plus blessé gagne 10 Armure.",
                "Une clochette sans battant ; elle sonne quand même quand quelqu'un a mal.", E(RelicKind.StartArmorWounded, 10));

            // --- Pour tout le monde, insignes (après un boss) ---
            Add(c, "suaire", "Le Suaire à Carreaux", All, true, 10, "+1 énergie à chaque tour. Tu pioches 1 carte de moins à chaque tour.",
                "Un grand drap à carreaux de nappe, avec la marque d'un visage qui sourit.", E(RelicKind.TurnEnergy, 1, 1), E(RelicKind.TurnDraw, -1));
            Add(c, "tibia", "Le Tibia de Saint Personne", All, true, 9, "Au début de chaque combat, gagne 2 Force.",
                "Un tibia dans une châsse dorée ; la plaque du nom a été grattée.", E(RelicKind.StartForce, 2));
            Add(c, "aureole_cabossee", "L'Auréole Cabossée", All, true, 9, "À chaque combat, la première carte que tu joues est jouée deux fois.",
                "Une auréole tordue, redressée à la main, qui ne tient plus qu'avec du fil de fer.", E(RelicKind.StartEcho, 1));
            Add(c, "coeur_en_bocal", "Le Cœur en Bocal", All, true, 8, "+20 PV max.",
                "Un bocal à cornichons ; dedans un cœur bat lentement, étiquette « ne pas secouer ».", E(RelicKind.MaxHp, 20));
            Add(c, "langue_de_feu", "La Langue de Feu", All, true, 9, "Quand un ange tombe, chaque héros gagne 1 énergie.",
                "Une petite flamme qui flotte au-dessus d'un bougeoir vide et tire la langue.", E(RelicKind.ArcaneEnergyAll, 1));

            // --- Le Crapaud ---
            Add(c, "pierre_a_aiguiser", "La Pierre à Aiguiser", ArcanaContent.Crapaud, false, 9, "Au début de chaque combat, Forge 3 (L'Épée arrive dans ta main).",
                "Une pierre à aiguiser usée en creux, posée sur un nénuphar.", E(RelicKind.StartForge, 3));
            Add(c, "coquille", "La Coquille d'Œuf", ArcanaContent.Crapaud, false, 8, "Au début de chaque tour, gagne 3 Armure.",
                "Une demi-coquille d'œuf portée en casque, fendue et recollée.", E(RelicKind.TurnArmor, 3));
            Add(c, "mouche_du_coche", "La Mouche du Coche", ArcanaContent.Crapaud, true, 9, "Chaque fois qu'une de tes cartes te donne de l'Armure, un ennemi au hasard subit 3 dégâts.",
                "Une grosse mouche attachée par un fil à une roue de chariot ; c'est elle qui tire.", P(PassiveKind.OnArmorGainDamage, 3));

            // --- Le Rat ---
            Add(c, "de_pipe", "Le Dé Pipé", ArcanaContent.Rat, false, 8, "Au début de chaque combat, reçois 2 Babioles en main.",
                "Un dé qui n'a que des six, et un sept.", E(RelicKind.StartBabioles, 2));
            Add(c, "patte_de_lapin", "La Patte de Lapin", ArcanaContent.Rat, false, 8, "Tes Babioles font 2 dégâts de plus.",
                "Une patte de lapin au bout d'une chaînette ; le lapin, vexé, est encore au bout de la patte.", P(PassiveKind.BabioleBonus, 2));
            Add(c, "couronne_en_carton", "La Couronne en Carton", ArcanaContent.Rat, true, 10, "Au début de chaque tour, reçois 1 Babiole en main.",
                "Une couronne découpée dans une boîte à gâteaux, tenue par un trombone.", P(PassiveKind.TurnBabiole, 1));

            // --- Le Hibou ---
            // Refonte du 10 décembre : plus de cierges allumés ; les deux reliques des cierges servent la Longue Nuit et le Berger.
            Add(c, "eteignoir", "L'Éteignoir", ArcanaContent.Hibou, false, 8, "Au début de chaque combat, le héros le plus blessé gagne 8 Armure.",
                "Un éteignoir de sacristie au bout d'une longue perche, coiffé comme un chapeau pointu.", E(RelicKind.StartArmorWounded, 8));
            Add(c, "bougeoir", "Le Bougeoir de Chevet", ArcanaContent.Hibou, false, 7, "À la fin de ton tour, gagne 1 Armure par carte encore dans ta main.",
                "Un bougeoir à anse avec un livre ouvert posé dessus, page cornée.", P(PassiveKind.EndTurnArmorPerHandCard, 1));
            Add(c, "veilleuse", "La Veilleuse", ArcanaContent.Hibou, true, 10, "Tes cartes Veille grandissent deux fois plus vite.",
                "Une veilleuse d'enfant en forme de lune ; elle éclaire en noir.", P(PassiveKind.KeptFast, 1));

            // --- Le Serpent ---
            Add(c, "allumette_mouillee", "L'Allumette Mouillée", ArcanaContent.Serpent, false, 8, "Au début de chaque combat, pose 2 Brûlures sur chaque ennemi.",
                "Une allumette trempée qui brûle quand même, d'une flamme verte.", E(RelicKind.StartBurnAll, 2));
            Add(c, "vieille_peau", "La Vieille Peau", ArcanaContent.Serpent, false, 7, "Chaque carte que tu Mues te donne 2 Armure.",
                "Une mue de serpent pliée comme une chemise, avec un cintre.", P(PassiveKind.ArmorOnExhaust, 2));
            Add(c, "oeuf_de_coq", "L'Œuf de Coq", ArcanaContent.Serpent, true, 9, "La première carte que tu Mues à chaque tour te fait piocher 1 carte de plus.",
                "Un œuf rond comme une bille, couvé par un coq très digne.", P(PassiveKind.DrawOnFirstExhaust, 1));

            // --- Les louches : bonnes pour celui qui les porte, mauvaises pour la table. Tout le monde voit qui les prend. ---
            Add(c, "cloche_felee", "La Cloche Fêlée", All, false, 9, "+1 énergie à chaque tour. À chaque combat, un Stigmate va dans la pioche d'un allié au hasard.",
                "Une cloche fendue du haut en bas ; elle sonne faux et quelqu'un d'autre grimace.",
                E(RelicKind.TurnEnergy, 1, 1), new RelicFx { Kind = RelicKind.StartCurseAlly, Amount = 1, CardId = "stigmate" });
            Add(c, "part_du_lion", "La Part du Lion", All, false, 5, "Après chaque combat gagné, tu gagnes 20 pièces de plus et chaque allié 6 de moins.",
                "Une assiette avec une énorme part de gâteau ; trois miettes dans les assiettes voisines.", E(RelicKind.Gold, 20), E(RelicKind.GoldAllies, -6));
            Add(c, "oreille_du_mur", "L'Oreille du Mur", All, false, 5, "Au premier tour de chaque combat, pioche 1 carte de plus.",   // les Voix du possédé sont parties avec les trois yeux : la relique n'en promet plus
                "Une oreille en plâtre arrachée à un mur, avec un morceau de papier peint.", E(RelicKind.StartDraw, 1), E(RelicKind.Voices, 1));
            foreach (string id in new[] { "cloche_felee", "part_du_lion", "oreille_du_mur" }) c.Relics[id].Louche = true;

            // --- Le trophée de la Révélation (demande de Loïc du 11 décembre 2026 : « quand le traître qui se dévoile perd, il faut que les
            // gentils aient un gros bonus, une relique très rare spéciale qu'on peut avoir que de cette manière »). Une seule relique, la même
            // pour chacun des vainqueurs : ils ont tiré le diable par la queue, elle leur est restée dans les mains, chacun en garde un bout.
            // La plus forte du jeu (une énergie de plus à chaque tour, sans contrepartie), et la seule qu'aucun coffre ne donne.
            Add(c, TrophyId, "Le Diable par la Queue", All, false, 12, "+1 énergie à chaque tour.",
                "Un bout de queue de diable, fourchue, cloué sur un écusson de bois comme un trophée de chasse ; il frétille encore.", E(RelicKind.TurnEnergy, 1, 1));
            c.Relics[TrophyId].Trophy = true;
            c.Relics[TrophyId].How = "Il ne se gagne que d'une façon : en battant le possédé quand il se révèle. Chacun de ses vainqueurs en garde un bout.";
        }

        /// Le trophée de la Révélation : donné à chacun des vainqueurs du possédé révélé (ArcanaRun.GiveTrophy), et jamais autrement.
        public const string TrophyId = "diable_par_la_queue";
    }

    public sealed partial class ArcanaCombat
    {
        /// Avant le premier tour : pouvoirs permanents, cartes et énergie du premier tour, Voix du possédé.
        private void RelicsPrepare(HeroUnit h)
        {
            foreach (Relic r in h.Relics)
                foreach (RelicFx e in r.Effects)
                    switch (e.Kind)
                    {
                        case RelicKind.Passive: h.Powers[e.Passive] = (h.Powers.TryGetValue(e.Passive, out int v) ? v : 0) + e.Amount; break;
                        case RelicKind.StartDraw: h.DrawNext += e.Amount; break;
                        case RelicKind.TurnDraw: h.DrawNext += e.Amount; break;
                        case RelicKind.StartEnergy: h.EnergyNext += e.Amount; break;
                        case RelicKind.Voices: if (h.Possessed) h.Voices += e.Amount; break;
                    }
        }

        /// Au début du tour de ce héros, main piochée. Au tour 1 : les effets « au début de chaque combat ».
        private void RelicsOnTurn(HeroUnit h)
        {
            foreach (Relic r in h.Relics)
                foreach (RelicFx e in r.Effects)
                {
                    if (Over || !h.Alive) return;
                    bool first = Round == 1;
                    switch (e.Kind)
                    {
                        case RelicKind.StartArmor: if (first) GainArmor(h, e.Amount, false); break;
                        case RelicKind.StartArmorWounded: if (first) GainArmor(MostWounded() ?? h, e.Amount, false); break;
                        case RelicKind.StartForce:
                            if (first) { h.Force += e.Amount; Emit(AEvent.Buffed, actor: h.Id, target: h.Id, amount: e.Amount, vfx: "force", text: h.Name + " gagne " + e.Amount + " Force (" + r.Name + ")."); }
                            break;
                        case RelicKind.StartMarkAll: if (first && !h.Class.NoSuit) foreach (FoeUnit f in AliveFoes.ToList()) AddMark(h, f, h.Class.Suit, e.Amount); break;
                        case RelicKind.StartBurnAll: if (first) foreach (FoeUnit f in AliveFoes.ToList()) AddMark(h, f, Suit.Baton, e.Amount); break;
                        case RelicKind.StartForge: if (first) DoForge(h, e.Amount); break;
                        case RelicKind.StartCandle: if (first) Light(h, e.Amount); break;
                        case RelicKind.StartBabioles: if (first) AddCard(h, "babiole", e.Amount, h.Hand); break;
                        case RelicKind.StartEcho:
                            if (first) { h.EchoNext += e.Amount; Emit(AEvent.Buffed, actor: h.Id, target: h.Id, vfx: "bis", text: "La première carte de " + h.Name + " sera jouée deux fois (" + r.Name + ")."); }
                            break;
                        case RelicKind.StartCurseAlly:
                            if (first)
                            {
                                List<HeroUnit> others = AliveHeroes.Where(o => o != h).ToList();
                                if (others.Count == 0) break;
                                HeroUnit t = others[Rng.Next(others.Count)];
                                AddCard(t, e.CardId ?? "stigmate", e.Amount, t.Draw, false);
                                Emit(AEvent.Cursed, actor: h.Id, target: t.Id, card: e.CardId ?? "stigmate", vfx: "relique_louche", text: r.Name + " de " + h.Name + " sonne : une Malédiction se glisse dans la pioche de " + t.Name + ".");
                            }
                            break;
                        case RelicKind.TurnArmor: GainArmor(h, e.Amount, false); break;
                        case RelicKind.TurnLowHpArmor: if (h.Hp * 2 <= h.MaxHp) GainArmor(h, e.Amount, false); break;
                        case RelicKind.TurnEnergy:
                            if (e.Every <= 1 || Round % e.Every == 0)
                            {
                                h.Energy += e.Amount;
                                if (e.Every > 1) Emit(AEvent.Buffed, actor: h.Id, target: h.Id, amount: e.Amount, vfx: "energie", text: h.Name + " gagne " + e.Amount + " énergie (" + r.Name + ").");
                            }
                            break;
                        case RelicKind.TurnDraw: h.DrawNext += e.Amount; break;
                        case RelicKind.StartSlip: if (first) GainSlip(h, e.Amount); break;
                        case RelicKind.StartFang: if (first) GainFang(h, e.Amount); break;
                        case RelicKind.StartHurtAlly:
                            if (first)
                            {
                                List<HeroUnit> others = AliveHeroes.Where(o => o != h).ToList();
                                if (others.Count == 0) break;
                                HeroUnit t = others[Rng.Next(others.Count)];
                                // une louche abîme, elle ne tue pas : l'allié garde au moins 1 PV
                                int lost = Math.Min(e.Amount, Math.Max(0, t.Hp - 1));
                                Emit(AEvent.Cursed, actor: h.Id, target: t.Id, vfx: "relique_louche", text: r.Name + " de " + h.Name + " coupe dans le mauvais pain : " + t.Name + " perd " + lost + " PV.");
                                LoseHp(t, lost, r.Name);
                            }
                            break;
                    }
                }
        }

        /// Quand la table déclenche un Assaut général.
        private void RelicsOnArcane()
        {
            foreach (HeroUnit h in AliveHeroes.ToList())
                foreach (Relic r in h.Relics)
                    foreach (RelicFx e in r.Effects)
                    {
                        if (Over) return;
                        if (e.Kind == RelicKind.ArcaneArmorAll) foreach (HeroUnit t in AliveHeroes.ToList()) GainArmor(t, e.Amount, false);
                        else if (e.Kind == RelicKind.ArcaneDrawAll) foreach (HeroUnit t in AliveHeroes.ToList()) DrawCards(t, e.Amount);
                        else if (e.Kind == RelicKind.ArcaneEnergyAll)
                            foreach (HeroUnit t in AliveHeroes.ToList())
                            {
                                t.Energy += e.Amount;
                                Emit(AEvent.Buffed, actor: h.Id, target: t.Id, amount: e.Amount, vfx: "energie", text: t.Name + " gagne " + e.Amount + " énergie (" + r.Name + ").");
                            }
                    }
        }
    }

    public sealed partial class ArcanaRun
    {
        /// Le coffre ouvert après une élite : une relique par joueur. Vide tant qu'il n'y a pas de coffre.
        public readonly List<string> Chest = new List<string>();

        public IEnumerable<Relic> RelicsOf(int player) => Party[player].Relics.Select(id => Catalog.Relics[id]);
        public bool CanUse(int player, Relic r) => (r.ClassId == "" || r.ClassId == Party[player].ClassId) && !Party[player].Relics.Contains(r.Id) && Open(r);
        private bool Owned(string id) => Party.Any(p => p.Relics.Contains(id));

        /// Ouvre le coffre d'une élite : autant de reliques que de joueurs, toutes différentes, jamais une que quelqu'un porte déjà.
        /// Une relique de classe n'y entre que si un joueur de cette classe est à la table. Une louche peut prendre une place.
        public List<Relic> OpenChest()
        {
            Balance b = Catalog.Balance;
            Chest.Clear();
            List<Relic> pool = Catalog.Relics.Values.Where(r => r.Ordinary && !Owned(r.Id) && Open(r)
                && (r.ClassId == "" || Party.Any(p => p.ClassId == r.ClassId))).ToList();
            var picked = new List<Relic>();
            while (picked.Count < Party.Count && pool.Count > 0)
            {
                Relic r = pool[Rng.Next(pool.Count)];
                pool.Remove(r);
                // Au plus une relique par classe dans un coffre, pour que personne ne reste sans rien d'utilisable.
                if (r.ClassId != "" && picked.Any(q => q.ClassId == r.ClassId)) continue;
                picked.Add(r);
            }
            if (picked.Count < Party.Count)
            {
                // Tard dans une longue partie, tout est déjà porté par quelqu'un : on complète avec ce qu'un joueur au moins n'a pas encore.
                List<Relic> more = Catalog.Relics.Values.Where(r => r.Ordinary && !picked.Contains(r)
                    && Enumerable.Range(0, Party.Count).Any(i => CanUse(i, r))).ToList();
                while (picked.Count < Party.Count && more.Count > 0)
                {
                    Relic r = more[Rng.Next(more.Count)];
                    more.Remove(r);
                    if (r.ClassId != "" && picked.Any(q => q.ClassId == r.ClassId)) continue;
                    picked.Add(r);
                }
            }
            List<Relic> louche = Catalog.Relics.Values.Where(r => r.Louche && !Owned(r.Id) && Open(r)).ToList();
            if (louche.Count > 0 && picked.Count > 0 && Rng.Next(100) < b.LoucheRelicPercent)
            {
                int i = picked.FindIndex(r => r.ClassId == "");
                if (i >= 0) picked[i] = louche[Rng.Next(louche.Count)];
            }
            Chest.AddRange(picked.Select(r => r.Id));
            return picked;
        }

        /// Chacun a dit quelle relique du coffre il veut (joueur → identifiant ; absent ou null = n'importe laquelle).
        /// Deux joueurs ne peuvent pas prendre la même : le coffre tire au sort, le perdant reçoit une de celles qui restent
        /// et qu'il peut porter. S'il n'en reste aucune, il reçoit de l'or (Balance.ChestGold).
        public List<ChestResult> ResolveChest(IDictionary<int, string> wishes)
        {
            Balance b = Catalog.Balance;
            var results = new List<ChestResult>();
            var left = Chest.ToList();
            var waiting = new List<int>();
            foreach (IGrouping<string, int> g in Enumerable.Range(0, Party.Count)
                .GroupBy(i => wishes != null && wishes.TryGetValue(i, out string w) && w != null && left.Contains(w) && CanUse(i, Catalog.Relics[w]) ? w : null).ToList())
            {
                if (g.Key == null) { waiting.AddRange(g); continue; }
                List<int> who = g.ToList();
                int winner = who[Rng.Next(who.Count)];
                results.Add(new ChestResult { Player = winner, RelicId = g.Key, Contested = who.Count > 1 });
                left.Remove(g.Key);
                foreach (int loser in who.Where(i => i != winner)) { waiting.Add(loser); results.Add(new ChestResult { Player = loser, Contested = true, Lost = true }); }
            }
            foreach (int i in waiting.OrderBy(i => i))
            {
                ChestResult res = results.FirstOrDefault(r => r.Player == i && r.Lost);
                if (res == null) { res = new ChestResult { Player = i }; results.Add(res); }
                List<string> can = left.Where(id => CanUse(i, Catalog.Relics[id])).OrderByDescending(id => Catalog.Relics[id].Louche ? -1 : Catalog.Relics[id].Note).ToList();
                if (can.Count > 0) { res.RelicId = can[0]; left.Remove(can[0]); }
                else res.Gold = b.ChestGold;
            }
            foreach (ChestResult r in results)
            {
                if (r.RelicId != null) GiveRelic(r.Player, r.RelicId);
                Party[r.Player].Gold += r.Gold;
            }
            Chest.Clear();
            return results.OrderBy(r => r.Player).ToList();
        }

        /// Après un boss : trois reliques insignes au choix pour ce joueur (les siennes et celles de tout le monde).
        /// S'il n'en reste plus assez, le choix est complété par des reliques ordinaires.
        public List<Relic> InsigneOffers(int player)
        {
            Balance b = Catalog.Balance;
            List<Relic> pool = Catalog.Relics.Values.Where(r => r.Insigne && !r.Louche && CanUse(player, r)).ToList();
            var offers = new List<Relic>();
            while (offers.Count < b.InsigneOffers && pool.Count > 0)
            {
                Relic r = pool[Rng.Next(pool.Count)];
                pool.Remove(r); offers.Add(r);
            }
            if (offers.Count < b.InsigneOffers)
            {
                pool = Catalog.Relics.Values.Where(r => r.Ordinary && CanUse(player, r)).ToList();
                while (offers.Count < b.InsigneOffers && pool.Count > 0)
                {
                    Relic r = pool[Rng.Next(pool.Count)];
                    pool.Remove(r); offers.Add(r);
                }
            }
            return offers;
        }

        /// Donne la relique au joueur (coffre résolu, choix d'insigne, événement). Les PV max montent tout de suite.
        public bool GiveRelic(int player, string relicId)
        {
            if (!Catalog.Relics.TryGetValue(relicId, out Relic r) || !CanUse(player, r)) return false;
            HeroLoadout l = Party[player];
            l.Relics.Add(relicId);
            int hp = r.Sum(RelicKind.MaxHp);
            if (hp != 0)
            {
                int max = MaxHpOf(player);
                if (l.Hp < 0) l.Hp = max;
                l.MaxHp = max + hp;
                l.Hp = Math.Min(l.MaxHp, l.Hp + Math.Max(0, hp));
            }
            return true;
        }

        /// Le trophée de la Révélation : chacun des vainqueurs du possédé révélé en reçoit un (les tombés aussi), le vaincu jamais.
        /// Renvoie ceux qui l'ont reçu. C'est la seule porte d'entrée de cette relique dans une partie.
        public List<int> GiveTrophy(int beaten)
        {
            var got = new List<int>();
            for (int i = 0; i < Party.Count; i++)
                if (i != beaten && GiveRelic(i, ArcanaRelics.TrophyId)) got.Add(i);
            return got;
        }

        /// Après un combat gagné : soins et or des reliques.
        /// big : un élite ou un gardien (Le Testament ne compte que ceux-là).
        private void RelicsAfterCombat(int player, bool big)
        {
            HeroLoadout l = Party[player];
            foreach (Relic r in RelicsOf(player))
            {
                int heal = r.Sum(RelicKind.HealAfter);
                if (heal > 0) HealPlayer(player, heal);
                l.Gold += r.Sum(RelicKind.Gold);
                int toll = r.Sum(RelicKind.GoldAllies);
                if (toll != 0) for (int j = 0; j < Party.Count; j++) if (j != player) Party[j].Gold = Math.Max(0, Party[j].Gold + toll);
                int up = r.Sum(RelicKind.UpgradeAfter);
                if (up > 0 && big) UpgradeRandom(player, up);
            }
        }
    }
}
