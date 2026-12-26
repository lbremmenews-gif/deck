using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Arcana
{
    /// Ce qu'une Page du Livre ouvre : trois souvenirs d'un héros, trois reliques ou deux événements.
    public enum PageKind { Cartes, Reliques, Evenements }

    /// Une Page du Livre : un titre, une ligne du Livre d'avant (le lore caché, à double lecture) et ce qu'elle remet dans le jeu.
    public sealed class PageDef
    {
        public int Number;
        public string Title;
        /// La ligne écrite sur la page. Elle se lit comme une blague ; un jour, elle se relit autrement.
        public string Lore;
        public PageKind Kind;
        /// Page de cartes : le héros dont ce sont les souvenirs.
        public string ClassId = "";
        /// Les identifiants de ce qu'elle ouvre (cartes, reliques ou événements, selon Kind).
        public List<string> Items = new List<string>();
    }

    /// <summary>
    /// « Les Pages du Livre » : le déblocage de cartes, de reliques et d'événements à chaque partie gagnée (demande de Loïc du 20 décembre 2026 :
    /// « de nouvelles reliques, de nouvelles cartes, qui se débloquent à chaque partie qu'on gagne, comme le fait Slay the Spire 2 », puis
    /// « fais de nouveaux events aussi à débloquer »).
    ///
    /// Comme la frise des époques du jeu d'origine, mais à notre manière : le monde est un Livre (le lore), et chaque victoire fait tomber
    /// une page que les Greffiers n'ont pas gommée. Les pages viennent dans l'ordre, une par partie gagnée par son camp : les gentils quand la
    /// table gagne (tous sauf le possédé), le possédé quand Melchisédech gagne. Chaque joueur garde son compte dans son profil (l'écran,
    /// fichier pages.txt) ; une partie ouvre ce qu'a ouvert le plus avancé de la table (FlowOptions.Pages, ArcanaRun.Pages).
    ///
    /// Ce qu'une page fermée contient n'existe pas dans la partie : ses cartes ne sortent d'aucun souvenir, paquet, bagage ou foire
    /// (ArcanaRun.LootOf), ses reliques d'aucun coffre ni insigne (ArcanaRun.CanUse), ses événements d'aucun mystère (ArcanaRun.CanOffer).
    /// La Collection les montre avec le numéro de leur page (CardV.page, RelicV.page).
    /// </summary>
    public static class ArcanaPages
    {
        public static readonly List<PageDef> All = new List<PageDef>
        {
            P(1, "Le Registre", "Ligne 4 013 : rayée. Ligne 4 014 : rayée. Ligne 4 015 : une tache verte, qui a sauté.",
                PageKind.Cartes, ArcanaContent.Crapaud, "croassement", "langue_rapeuse", "plat_de_l_epee"),
            P(2, "Les Objets trouvés", "Objets trouvés. Personne n'est venu les réclamer. Personne ne viendra.",
                PageKind.Reliques, "", "de_a_coudre", "parapluie", "thermometre"),
            P(3, "Le Programme", "Ce soir, au premier rang, un rire trop fort. Demain : relâche.",
                PageKind.Cartes, ArcanaContent.Rat, "pot_de_vin", "trois_gobelets", "magot"),
            P(4, "Le Coin oublié", "Le Greffier a oublié de gommer ce coin de la page : une rue, une laverie, une lumière.",
                PageKind.Evenements, "", "laverie", "photomaton"),
            P(5, "L'Avis de la paroisse", "La cloche sonnera demain matin. Venez nombreux.",
                PageKind.Cartes, ArcanaContent.Hibou, "imposition", "entre_chien_et_loup", "couvre_feu"),
            P(6, "La Consigne", "Ticket 77 : un bocal. Ticket 78 : un collier. Ticket 79 : une alliance. À retirer avant la fin.",
                PageKind.Reliques, "", "chateau_de_bocal", "medaille", "alliance"),
            P(7, "L'Affiche", "Ce soir à neuf heures : la Scie. Remboursé si elle ne se relève pas.",
                PageKind.Cartes, ArcanaContent.Serpent, "peau_de_chagrin", "love", "encensoir"),
            P(8, "Les Petites Annonces", "On a perdu quelqu'un. Signe particulier : il tenait debout tout seul. Forte récompense.",
                PageKind.Evenements, "", "atlantide", "phalene"),
            P(9, "La Notice", "Changer l'eau chaque semaine. Ne pas tapoter le verre. Il oublie tout en trois secondes : c'est mieux.",
                PageKind.Cartes, ArcanaContent.Poisson, "faux_fuyant", "coin_de_peche", "poisson_d_avril"),
            P(10, "Le Testament", "Je laisse tout à ceux qui resteront. Ils sauront quoi en faire.",
                PageKind.Reliques, "", "couteau_a_pain", "boite_a_musique", "testament"),
            P(11, "Chien perdu", "Casquette à hélice. Il répond à un nom qu'on a gommé. S'il vous trouve, ramenez-le.",
                PageKind.Cartes, ArcanaContent.Chien, "croc_jambe", "battue", "gueule_de_loup"),
            P(12, "La Dernière Page", "Tout en bas, dans la marge, d'une toute petite écriture : « Pour toujours, c'est long. »",
                PageKind.Evenements, "", "cercle", "page_blanche"),
        };

        public static int Count => All.Count;

        /// La page n (1 à Count), ou null.
        public static PageDef Page(int n) => n >= 1 && n <= All.Count ? All[n - 1] : null;

        private static PageDef P(int n, string title, string lore, PageKind kind, string cls, params string[] items) =>
            new PageDef { Number = n, Title = title, Lore = lore, Kind = kind, ClassId = cls ?? "", Items = items.ToList() };

        private static readonly string[] Romans = { "", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X", "XI", "XII", "XIII", "XIV", "XV", "XVI", "XVII", "XVIII", "XIX", "XX" };
        /// Le numéro d'une page en chiffres romains, comme les arcanes (« PAGE VII »).
        public static string Roman(int n) => n >= 0 && n < Romans.Length ? Romans[n] : n.ToString();

        /// <summary>Ce joueur a-t-il gagné une page ? Son camp a gagné : la table (tous sauf le possédé de la fin) ou Melchisédech (le possédé seul).</summary>
        public static bool Won(RunOutcome outcome, int possessed, int seat)
        {
            if (seat < 0) return false;
            if (outcome == RunOutcome.Table) return seat != possessed;
            if (outcome == RunOutcome.Possessed) return seat == possessed;
            return false;
        }

        /// Le compte d'un profil après une partie : une page de plus s'il l'a gagnée, sans dépasser la dernière.
        public static int After(int before, bool won) => Math.Max(0, Math.Min(Count, before + (won ? 1 : 0)));

        /// Le fichier du profil (pages.txt) : un nombre, rien d'autre. Ce qui ne se lit pas vaut 0.
        public static int Parse(string saved)
        {
            if (string.IsNullOrWhiteSpace(saved)) return 0;
            return int.TryParse(saved.Trim(), out int n) ? Math.Max(0, Math.Min(Count, n)) : 0;
        }

        public static string Format(int pages) => Math.Max(0, Math.Min(Count, pages)).ToString();

        /// La page où une carte, une relique ou un événement est écrit (0 : le jeu de base).
        public static int PageOf(string id)
        {
            foreach (PageDef p in All) if (p.Items.Contains(id)) return p.Number;
            return 0;
        }
    }

    public static partial class ArcanaContent
    {
        /// Ce qui est écrit sur les Pages du Livre (ArcanaPages). Appelé en dernier par Build : rien de tout ça n'entre dans HeroClass.Loot,
        /// dans les styles ni dans les bagages de base ; les cartes vont dans HeroClass.PageLoot, et chaque objet reçoit le numéro de sa page.
        private static void Pages(ArcanaCatalog c)
        {
            PageCards(c);
            PageRelics(c);
            PageEvents(c);
            foreach (PageDef p in ArcanaPages.All)
                foreach (string id in p.Items)
                    switch (p.Kind)
                    {
                        case PageKind.Cartes:
                            {
                                ArcanaCard d = c.Cards[id];
                                if (d.ClassId != p.ClassId) throw new InvalidOperationException("La carte « " + id + " » n'est pas du héros de sa page.");
                                d.Page = p.Number;
                                if (c.Classes.TryGetValue(d.ClassId, out HeroClass h) && !h.PageLoot.Contains(id)) h.PageLoot.Add(id);
                                break;
                            }
                        case PageKind.Reliques: c.Relics[id].Page = p.Number; break;
                        case PageKind.Evenements: c.Events[id].Page = p.Number; break;
                    }
        }

        // ---------- Les souvenirs des pages : trois par héros (une Commune, une Peu commune, une Rare), un par style ----------

        private static void PageCards(ArcanaCatalog c)
        {
            // --- Page I, le Crapaud ---
            Card(c, Crapaud, C1, "carapace", "croassement", "Croassement", 1, P, Aim.None, "{0} Armure. TOUS les anges perdent {1} Force ce tour.",
                Arm(5), F(Op.Sap, 1, Sel.AllEnemies)).Scene = "Le crapaud gonfle son goitre plus gros que sa tête et croasse ; les anges plissent tous leurs yeux.";
            Card(c, Crapaud, PC, "entaille", "langue_rapeuse", "Langue Râpeuse", 1, A, Aim.Enemy, "{0} Entailles, puis {1} dégâts, 2 fois.",
                Put(Suit.Epee, 2), Dmg(2, 2)).Scene = "Le crapaud passe sa langue râpeuse sur l'aile d'un ange, comme on lèche un timbre.";
            // Mue : un seul grand coup par combat. Sans elle, 1 énergie pour Forge + 2 dégâts battait L'Épée (2 énergie, 12 + Forge) dès la Forge 9.
            ArcanaCard pe = Card(c, Crapaud, R, "forge", "plat_de_l_epee", "Le Plat de l'Épée", 1, A, Aim.Enemy, "Forge {0}, puis dégâts égaux à ta Forge. Mue.",
                Forge(2), DmgS(0, Scale.Forge, 1));
            pe.Exhaust = true;
            pe.Scene = "Le crapaud abat son épée à plat sur un ange, comme on écrase une mouche.";

            // --- Page III, le Rat ---
            Card(c, Rat, C1, "gage", "pot_de_vin", "Pot-de-Vin", 1, P, Aim.Enemy, "{0} Gages. La cible perd {1} Force ce tour.",
                Put(Suit.Denier, 8), F(Op.Sap, 3)).Scene = "Le rat glisse une enveloppe sous l'aile d'un ange, qui regarde ailleurs avec tous ses yeux.";
            Card(c, Rat, PC, "enchainement", "trois_gobelets", "Les Trois Gobelets", 1, A, Aim.None, "{0} dégâts à TOUS les anges, +2 par carte jouée avant elle ce tour.",
                DmgS(4, Scale.CardsPlayed, 2, Suit.Epee, Sel.AllEnemies)).Scene = "Le rat fait tourner trois gobelets sur une table ; sous chacun, un ange tout petit.";
            Power(c, Rat, R, "babioles", "magot", "Le Magot", 1, "Au début de ton tour, reçois 1 Babiole en main.", PassiveKind.TurnBabiole, 1, true)
                .Scene = "Le rat assis sur un tas de babioles, une pièce dans chaque patte, l'air de ne rien savoir.";

            // --- Page V, le Hibou ---
            Card(c, Hibou, C1, "benediction", "imposition", "Imposition des Ailes", 1, P, Aim.Other, "Un allié gagne {0} Armure et pioche 1.",
                Arm(6, Sel.Target), Fixed(Draw(1, Sel.Target))).Accord = true;
            c.Cards["imposition"].Scene = "Le hibou pose ses deux ailes sur la tête d'une autre bête, qui ferme les yeux.";
            Card(c, Hibou, PC, "formes", "entre_chien_et_loup", "Entre Chien et Loup", 1, P, Aim.None, "{0} Armure. Change de forme, puis encore {2} Armure.",
                Arm(5), Form(2), Arm(5)).Scene = "Le hibou au crépuscule : une moitié dorée par le soleil couchant, l'autre déjà dans la nuit.";
            ArcanaCard cf = Card(c, Hibou, R, "veille", "couvre_feu", "Couvre-Feu", 1, P, Aim.None, "Veille. TOUS les anges perdent {0} Force ce tour, +1 par tour passé dans ta main.",
                new Fx { Op = Op.Sap, Amount = 2, Scale = Scale.Kept, Per = 1, Sel = Sel.AllEnemies });
            cf.Retain = true;
            cf.Scene = "Le hibou souffle une chandelle ; à la fenêtre, tous les yeux des anges se ferment un par un.";

            // --- Page VII, le Serpent ---
            Card(c, Serpent, C1, "mue", "peau_de_chagrin", "Peau de Chagrin", 1, P, Aim.None, "{0} Armure, +2 par carte Muée ce combat.",
                new Fx { Op = Op.Armor, Amount = 5, Scale = Scale.ExhaustPile, Per = 2, Sel = Sel.Self }).Scene = "Le serpent se drape dans une vieille peau qui rétrécit à vue d'œil.";
            Card(c, Serpent, PC, "familier", "love", "Lové", 1, P, Aim.None, "{0} Armure. Ton familier gagne {1} PV. Sans familier, invoque une Couleuvre.",
                Arm(7), Feed(7, 0, "couleuvre")).Scene = "Le serpent lové en spirale autour de son familier endormi, comme autour d'un œuf.";
            Power(c, Serpent, R, "brulure", "encensoir", "L'Encensoir", 1, "Chaque carte que tu Mues pose {p} Brûlures sur TOUS les anges.", PassiveKind.ExhaustBurnAll, 2)
                .Scene = "Le serpent balance un encensoir au bout de sa queue ; la fumée qui en sort brûle les ailes.";

            // --- Page IX, le Poisson ---
            Card(c, Poisson, C1, "glisse", "faux_fuyant", "Faux-Fuyant", 1, A, Aim.Enemy, "{0} dégâts, +4 par Glissant.",
                DmgS(6, Scale.Slip, 4)).Scene = "Le poisson file entre deux coups d'aile et donne un coup de nageoire en passant.";
            ArcanaCard cp = Card(c, Poisson, PC, "peche", "coin_de_peche", "Coin de Pêche", 0, P, Aim.None, "Repêche la carte la plus chère de ta défausse : elle coûte 0 ce tour. Mue.",
                Fish(1, 0, true));
            cp.Exhaust = true; cp.UpCost = false; cp.UpKeep = true;
            cp.Scene = "Le poisson pêche à la ligne, assis au bord de son bocal ; au bout du fil, une carte.";
            ArcanaCard pa = Card(c, Poisson, R, "bulles", "poisson_d_avril", "Poisson d'Avril", 1, P, Aim.None, "Ruse. Souffle une bulle de {0} : elle éclatera sur TOUS les anges.",
                Bub(8, 2));
            pa.Sly = true;
            pa.Scene = "Le poisson colle un poisson de papier dans le dos d'un ange ; une grosse bulle flotte au-dessus.";

            // --- Page XI, le Chien ---
            Card(c, Chien, C1, "garde", "croc_jambe", "Croc-en-Jambe", 1, A, Aim.Enemy, "{0} dégâts. Mords la cible. Affaibli 1.",
                Dmg(5), Chomp(1).NoUpped(), F(Op.Weak, 1)).Scene = "Le chien glisse sa patte dans les jambes d'un ange et lui mord la cheville.";
            Card(c, Chien, PC, "proie", "battue", "Battue", 1, A, Aim.None, "{0} dégâts à TOUS les anges, le double sur ta Proie.",
                new Fx { Op = Op.Damage, Amount = 6, Scale = Scale.DoubleIfPrey, Sel = Sel.AllEnemies }).Scene = "Le chien, truffe au sol, rabat les anges en courant en rond autour d'eux.";
            Card(c, Chien, R, "meute", "gueule_de_loup", "Gueule-de-Loup", 2, A, Aim.Enemy, "{0} dégâts, +3 par Croc.",
                DmgS(8, Scale.Fang, 3)).Scene = "Le chien ouvre une gueule plus grande que lui ; dedans pousse une fleur de gueule-de-loup.";
        }

        // ---------- Les reliques des pages ----------

        private static RelicFx RE(RelicKind k, int n = 1, int every = 0) => new RelicFx { Kind = k, Amount = n, Every = every };
        private static RelicFx RP(PassiveKind p, int n = 1) => new RelicFx { Kind = RelicKind.Passive, Passive = p, Amount = n };

        private static Relic PageRelic(ArcanaCatalog c, string id, string name, string cls, bool insigne, int note, string text, string scene, params RelicFx[] fx)
        {
            var r = new Relic { Id = id, Name = name, ClassId = cls ?? "", Insigne = insigne, Note = note, Text = text, Scene = scene };
            r.Effects.AddRange(fx);
            if (c.Relics.ContainsKey(id)) throw new InvalidOperationException("Deux reliques portent l'identifiant « " + id + " ».");
            c.Relics[id] = r;
            return r;
        }

        private static void PageRelics(ArcanaCatalog c)
        {
            // --- Page II, Les Objets trouvés : trois reliques de coffre, pour tout le monde ---
            PageRelic(c, "de_a_coudre", "Le Dé à Coudre", "", false, 7, "Chaque carte que tu joues te donne 1 Armure.",
                "Un dé à coudre en argent, cabossé, trop grand pour une patte : on le porte en chapeau.", RP(PassiveKind.ArmorPerCardPlayed, 1));
            PageRelic(c, "parapluie", "Le Parapluie Retourné", "", false, 6, "Au début de chaque combat, deviens Glissant 1.",
                "Un parapluie noir retourné par le vent, baleines à l'air ; il ne se referme plus.", RE(RelicKind.StartSlip, 1));
            PageRelic(c, "thermometre", "Le Thermomètre à Mercure", "", false, 6, "Au début de ton tour, si tu as la moitié de tes PV ou moins, gagne 1 énergie.",
                "Un vieux thermomètre à mercure, bloqué sur 40 ; il tremble tout seul.", RP(PassiveKind.LowHpEnergy, 1));

            // --- Page VI, La Consigne : enfin une relique à eux pour le Poisson et le Chien, et une insigne pour tous ---
            PageRelic(c, "chateau_de_bocal", "Le Château du Bocal", Poisson, false, 8, "Au début de ton tour, souffle une bulle de 4 sur un ange au hasard.",
                "Le petit château en plastique d'un bocal, avec une porte où l'on ne passe pas ; des bulles sortent de la tour.", RP(PassiveKind.TurnBubble, 4));
            PageRelic(c, "medaille", "La Médaille du Collier", Chien, false, 8, "Au début de chaque combat, gagne 2 Croc.",
                "Une médaille de collier en forme d'os ; le nom et l'adresse ont été grattés.", RE(RelicKind.StartFang, 2));
            PageRelic(c, "alliance", "L'Alliance", "", true, 9, "Quand un ange tombe, chaque héros pioche 1 carte.",
                "Un anneau d'or trouvé dans un quignon de pain, encore poudré de farine ; il ne va à aucun doigt.", RE(RelicKind.ArcaneDrawAll, 1));

            // --- Page X, Le Testament : une louche, une relique de coffre, une insigne ---
            Relic ct = PageRelic(c, "couteau_a_pain", "Le Couteau à Pain", "", false, 8, "Au début de chaque combat, gagne 2 Force ; un allié au hasard perd 4 PV.",
                "Un long couteau à pain au manche usé ; des miettes sont restées collées sur la lame.", RE(RelicKind.StartForce, 2), RE(RelicKind.StartHurtAlly, 4));
            ct.Louche = true;
            PageRelic(c, "boite_a_musique", "La Boîte à Musique", "", false, 6, "Au début de chaque tour, le héros le plus blessé gagne 3 Armure.",
                "Une boîte à musique dont la danseuse est partie ; le ressort tourne encore, sur un air que plus personne ne connaît.", RP(PassiveKind.WoundedArmorTurn, 3));
            PageRelic(c, "testament", "Le Testament", "", true, 9, "Après chaque élite ou gardien vaincu, une carte de ton deck est améliorée au hasard.",
                "Un testament plié en quatre, cacheté de cire rouge ; la signature a été gommée.", RE(RelicKind.UpgradeAfter, 1));
        }

        // ---------- Les événements des pages ----------

        private static void PageEvents(ArcanaCatalog c)
        {
            // --- Page IV, Le Coin oublié ---
            c.Add(new VoteEvent { Id = "laverie", Name = "La Laverie", Mode = VoteMode.Designate, Vocal = true, DiscussSeconds = 45, MishapPercent = 15,
                Text = "Une laverie ouverte. Dans un tambour, des habits tournent seuls. Personne ne viendra les chercher.",
                Why = "La table confie le tambour à un joueur. Honnête, chacun lave une carte. Possédé, il peut lancer l'essorage : il se fait mal et personne ne gagne rien, mais un honnête rate aussi une fois sur sept.",
                Options = { Opt("Désigner qui ouvre le hublot", "Si tout va bien, chacun retire une carte de base de son deck et en améliore une.",
                    "Le linge sort propre et plié. Il sent l'adoucissant.", Ev(EvOp.TrimOne, 1), Ev(EvOp.TrimOthers, 1), Ev(EvOp.UpgradeAll, 1)) },
                Spoiled = Opt("Lancer l'essorage", "Personne ne gagne rien, et celui qui a ouvert perd 6 PV.", "Le tambour s'emballe. Le hublot se referme sur sa patte.", Ev(EvOp.LoseHpOne, 6)) });
            var photo = new VoteEvent { Id = "photomaton", Name = "Le Photomaton", Mode = VoteMode.Secret, Vocal = true, DiscussSeconds = 30, KeepGold = 30,
                Text = "Un photomaton. Une seule bande pour toute la table : chacun passe derrière le rideau à son tour.",
                Rules = "Chacun sourit ou grimace, en secret. On saura combien ont grimacé, jamais qui.",
                Why = "Chacun choisit en secret. La photo perd un cran par grimace ; on sait combien, jamais qui. Grimacer rapporte 30 pièces : un loyal gourmand peut le faire aussi.",
                KeptLines = new[] { "Tout le monde a souri.", "Quelqu'un a grimacé.", "{0} grimaces sur la bande." },
                Options = {
                    Opt("Sourire", "Si tout le monde sourit, chacun améliore deux cartes et gagne 10 PV.", ""),
                    Opt("Grimacer", "Tu reprends ta mise et gagnes 30 pièces. Chaque grimace gâche la photo de tous.", "") } };
            photo.Tiers.Add(Opt("Tout le monde a souri", "Chacun améliore deux cartes et gagne 10 PV.", "La photo est réussie. Sur la bande, on compte un visage de trop.", Ev(EvOp.UpgradeAll, 2), Ev(EvOp.HealAll, 10)));
            photo.Tiers.Add(Opt("Une grimace", "Chacun améliore une carte.", "Quelqu'un a bougé. La photo est floue, mais on vous reconnaît.", Ev(EvOp.UpgradeAll, 1)));
            photo.Tiers.Add(Opt("Plusieurs grimaces", "Personne ne gagne rien.", "La bande sort toute noire. Derrière le rideau, quelqu'un respire encore."));
            c.Add(photo);

            // --- Page VIII, Les Petites Annonces : deux complots de plus ---
            c.Add(new VoteEvent { Id = "atlantide", Name = "L'Atlantide", Mode = VoteMode.Public, Vocal = true, DiscussSeconds = 40, PossessedBreaksTies = true,
                Text = "Une ville engloutie sous la page. Une trappe s'ouvre sur un escalier qui descend dans l'eau tiède.",
                Rules = "Vote à patte levée, pour toute la table.",
                Why = "À patte levée, la puissance contre la vie, alors que la vie est rare. On voit qui pousse à plonger quand la table est blessée ; à égalité, le côté du possédé l'emporte sans que personne le sache.",
                Options = {
                    Opt("Plonger", "Chacun reçoit une relique, mais perd 8 PV.", "Au fond, des colonnes, des statues sans visage, et un coffre ouvert.", Ev(EvOp.Chest), Ev(EvOp.LoseHpAll, 8)),
                    Opt("Rester au bord", "Chacun gagne 8 PV.", "Vous trempez les pattes. L'eau est bonne.", Ev(EvOp.HealAll, 8)) } });
            c.Add(new VoteEvent { Id = "phalene", Name = "La Phalène", Mode = VoteMode.Designate, Vocal = true, DiscussSeconds = 45, MishapPercent = 15,
                Text = "Une phalène grande comme une armoire tourne autour de vous. Elle aime la lumière, et rien d'autre.",
                Why = "La table choisit qui se sacrifie pour les autres. Honnête, il perd 8 PV et les autres s'améliorent. Possédé, il peut souffler la lanterne : tout le monde perd 6 PV, et un honnête la laisse aussi s'éteindre une fois sur sept.",
                Options = { Opt("Désigner qui tient la lanterne", "Celui qui tient la lanterne attire la phalène et perd 8 PV. Chacun des autres améliore deux cartes.",
                    "La phalène se pose sur la lanterne et ne la quitte plus des yeux.", Ev(EvOp.LoseHpOne, 8), Ev(EvOp.UpgradeOthers, 2)) },
                Spoiled = Opt("Souffler la lanterne", "Dans le noir, la phalène se pose sur tout le monde : chacun perd 6 PV.", "La lanterne s'éteint. Des ailes, partout.", Ev(EvOp.LoseHpAll, 6)) });

            // --- Page XII, La Dernière Page ---
            c.Add(new VoteEvent { Id = "cercle", Name = "Le Cercle dans les Blés", Mode = VoteMode.Secret, Threshold = true, ThresholdNeed = 3, Vocal = true, DiscussSeconds = 40,
                Text = "Un cercle parfait, tracé dans le blé cette nuit. Au centre, des places à vos tailles.",
                Rules = "Chacun choisit en secret d'entrer ou non. Entrer coûte 5 PV. Si vous êtes au moins 3 au centre (2 à trois joueurs), chacun reçoit une relique.",
                Why = "Il faut assez de volontaires, et entrer coûte de la vie. Le possédé reste au bord pour que le cercle reste éteint ; un honnête trop blessé aussi. On sait combien, jamais qui.",
                ThresholdLine = "{0} au centre, sur {1} qu'il fallait.",
                Options = {
                    Opt("Entrer dans le cercle", "Tu perds 5 PV. Si trois entrent, chacun reçoit une relique.", "", Ev(EvOp.LoseHpOne, 5)),
                    Opt("Rester au bord", "Il ne t'arrive rien.", "") },
                Success = Opt("", "", "Le cercle s'allume. Il était tracé à vos tailles.", Ev(EvOp.Chest)),
                Failure = Opt("", "", "Le blé se relève, comme si de rien n'était.") });
            c.Add(new VoteEvent { Id = "page_blanche", Name = "La Page Blanche", Mode = VoteMode.Public, Vocal = true, DiscussSeconds = 45, PossessedBreaksTies = true,
                Text = "Une page toute blanche, un crayon posé dessus. On peut y écrire une chose, une seule.",
                Rules = "Vote à patte levée, pour toute la table.",
                Why = "Trois envies à patte levée : savoir, être fort, survivre. Le possédé pousse loin du nom ; à égalité, son côté l'emporte sans que personne le sache.",
                Options = {
                    Opt("Écrire un nom", "Tous lisent une piste vraie sur le possédé.", "Le crayon trace la première lettre tout seul, puis s'arrête.", Ev(EvOp.Clue, 1)),
                    Opt("Dessiner une porte", "Chacun reçoit une relique.", "La porte s'ouvre. Derrière, la même page.", Ev(EvOp.Chest)),
                    Opt("Ne rien écrire", "Chacun gagne 15 PV.", "Vous laissez la page blanche. Elle a l'air soulagée.", Ev(EvOp.HealAll, 15)) } });
        }
    }
}
