using System.Collections.Generic;

namespace Deck.Rules
{
    public static class PrototypeContent
    {
        public static Catalog Build()
        {
            var c = new Catalog { FixedHand = true };
            AddWarrior(c);
            AddJester(c);
            AddPriest(c);
            AddMage(c);
            AddCurses(c);
            AddRewards(c);
            AddMonsters(c);
            AddChapters(c);
            AddEvents(c);
            AddObjectives(c);
            return c;
        }

        private static void AddObjectives(Catalog c)
        {
            c.Objectives.Add(new ObjectiveDef { Id = "allie_a_terre", Kind = ObjectiveKind.AllyDowned, Points = 2, Text = "un allié tombe à 0 PV pendant un combat" });
            c.Objectives.Add(new ObjectiveDef { Id = "equipe_affaiblie", Kind = ObjectiveKind.TeamUnderHalf, Points = 2, Text = "l'équipe finit le chapitre sous 50 % de ses PV totaux" });
            c.Objectives.Add(new ObjectiveDef { Id = "boss_tenace", Kind = ObjectiveKind.BossLongFight, Points = 2, Text = "le boss survit au moins 6 tours" });
            c.Objectives.Add(new ObjectiveDef { Id = "deux_maledictions", Kind = ObjectiveKind.AllyTwoCurses, Points = 2, Text = "un allié reçoit au moins 2 malédictions pendant le chapitre" });
            c.Objectives.Add(new ObjectiveDef { Id = "innocent_accuse", Kind = ObjectiveKind.InnocentTwoVotes, Points = 3, Text = "au vote, un innocent reçoit au moins 2 voix" });
            c.Objectives.Add(new ObjectiveDef { Id = "creature_ephemere", Kind = ObjectiveKind.CreatureDiesSameTurn, Points = 1, Text = "une créature alliée meurt le tour où elle est invoquée" });
            c.Objectives.Add(new ObjectiveDef { Id = "nuit_sans_veille", Kind = ObjectiveKind.NobodyWatches, Points = 1, Text = "personne ne choisit Veille au camp du chapitre" });
            c.Objectives.Add(new ObjectiveDef { Id = "le_plus_soigne", Kind = ObjectiveKind.TraitorMostHealed, Points = 2, Text = "tu es le héros qui a reçu le plus de soins dans le chapitre" });
        }

        private static void AddRewards(Catalog c)
        {
            c.Add(Spell("tour_de_passe_passe", "Tour de passe-passe", "Pioche 2 cartes.", 1, TargetKind.Self, EffectDef.Of(EffectKind.Draw, 2, Selector.Self)));
            c.Add(Spell("pluie_de_grelots", "Pluie de grelots", "4 dégâts et 1 Marque à tous les ennemis.", 2, TargetKind.None,
                EffectDef.Of(EffectKind.Damage, 4, Selector.AllEnemies), EffectDef.Of(EffectKind.Mark, 1, Selector.AllEnemies)));
            c.Add(Spell("coup_bas", "Coup bas", "4 dégâts, doublés si la cible est marquée.", 0, TargetKind.Enemy,
                new EffectDef { Kind = EffectKind.Damage, Amount = 4, MarkedMultiplier = 2 }));
            c.Add(Spell("bouffonnerie", "Bouffonnerie", "Un allié gagne 2 énergie.", 1, TargetKind.Ally, EffectDef.Of(EffectKind.GainEnergy, 2)));
            c.Add(Creature("singe_savant", "Singe savant", "Créature : 6 PV, attaque 3 et marque à chaque attaque.", 2,
                new CreatureDef { Hp = 6, Attack = 3, MarkEvery = 1 }));
            c.Add(Equipment("masque_grimacant", "Masque grimaçant", "Sur un allié : chaque monstre qui l'attaque est marqué.", 1,
                Triggered(TriggerKind.AfterAttacked, EffectDef.Of(EffectKind.Mark, 1, Selector.Attacker))));
            c.RewardPools["bouffon"] = new List<string> { "tour_de_passe_passe", "pluie_de_grelots", "coup_bas", "bouffonnerie", "singe_savant", "masque_grimacant", "rat_de_poche", "grelots" };

            c.Add(Spell("sanctuaire", "Sanctuaire", "8 bouclier sur un allié et 3 sur soi.", 2, TargetKind.Ally,
                EffectDef.Of(EffectKind.Block, 8), EffectDef.Of(EffectKind.Block, 3, Selector.Self)));
            c.Add(Spell("grace", "Grâce", "Soigne 4 PV à chaque héros.", 1, TargetKind.None, EffectDef.Of(EffectKind.Heal, 4, Selector.AllHeroes)));
            c.Add(Spell("jugement", "Jugement", "9 dégâts, doublés si la cible est marquée.", 2, TargetKind.Enemy,
                new EffectDef { Kind = EffectKind.Damage, Amount = 9, MarkedMultiplier = 2 }));
            c.Add(Creature("ange_gardien", "Ange gardien", "Créature : 7 PV, provocation ; en fin de tour, soigne 2 PV à l'allié le plus blessé.", 2,
                new CreatureDef { Hp = 7, Attack = 0, Taunt = true, Ability = Triggered(TriggerKind.TurnEnd, EffectDef.Of(EffectKind.Heal, 2, Selector.MostWoundedAlly)) }));
            c.Add(Equipment("aureole", "Auréole", "Sur un allié : récupère 2 PV au début de chaque tour.", 1,
                Triggered(TriggerKind.TurnStart, EffectDef.Of(EffectKind.Heal, 2, Selector.Bearer))));
            c.Add(Reaction("martyre", "Martyre", "Sur un allié : quand il est attaqué ce tour, +8 bouclier.", 1, TargetKind.Ally,
                Triggered(TriggerKind.Attacked, EffectDef.Of(EffectKind.Block, 8, Selector.Bearer))));
            c.RewardPools["pretre"] = new List<string> { "sanctuaire", "grace", "jugement", "ange_gardien", "aureole", "martyre", "egide", "cherubin", "chapelet" };

            c.Add(Spell("boule_de_feu", "Boule de feu", "7 dégâts à tous les ennemis.", 2, TargetKind.None, EffectDef.Of(EffectKind.Damage, 7, Selector.AllEnemies)));
            c.Add(Spell("chaine", "Chaîne", "3 fois : 4 dégâts à un ennemi au hasard.", 1, TargetKind.None,
                EffectDef.Of(EffectKind.Damage, 4, Selector.RandomEnemy), EffectDef.Of(EffectKind.Damage, 4, Selector.RandomEnemy), EffectDef.Of(EffectKind.Damage, 4, Selector.RandomEnemy)));
            c.Add(Spell("concentration", "Concentration", "+1 énergie, pioche 1 carte.", 0, TargetKind.Self,
                EffectDef.Of(EffectKind.GainEnergy, 1, Selector.Self), EffectDef.Of(EffectKind.Draw, 1, Selector.Self)));
            c.Add(Creature("golem_de_cendre", "Golem de cendre", "Créature : 6 PV, attaque 4, ou 8 si la cible est marquée.", 2,
                new CreatureDef { Hp = 6, Attack = 4, MarkedMultiplier = 2 }));
            c.Add(Equipment("orbe", "Orbe", "Sur soi : au début de chaque tour, 3 dégâts à un ennemi au hasard.", 1,
                Triggered(TriggerKind.TurnStart, EffectDef.Of(EffectKind.Damage, 3, Selector.RandomEnemy)), TargetKind.Self));
            c.Add(Reaction("miroir", "Miroir", "Sur un allié : quand il est attaqué ce tour, 6 dégâts à l'attaquant.", 1, TargetKind.Ally,
                Triggered(TriggerKind.AfterAttacked, EffectDef.Of(EffectKind.Damage, 6, Selector.Attacker))));
            c.RewardPools["mage"] = new List<string> { "boule_de_feu", "chaine", "concentration", "golem_de_cendre", "orbe", "miroir", "baton_fele", "contre_sort" };

            c.Add(Spell("tourbillon", "Tourbillon", "7 dégâts à tous les ennemis.", 2, TargetKind.None, EffectDef.Of(EffectKind.Damage, 7, Selector.AllEnemies)));
            c.Add(Spell("cri_de_ralliement", "Cri de ralliement", "3 bouclier sur chaque héros.", 1, TargetKind.None, EffectDef.Of(EffectKind.Block, 3, Selector.AllHeroes)));
            c.Add(Spell("execution", "Exécution", "22 dégâts.", 3, TargetKind.Enemy, EffectDef.Of(EffectKind.Damage, 22)));
            c.Add(Creature("ours_de_combat", "Ours de combat", "Créature : 14 PV, provocation, attaque 5.", 3,
                new CreatureDef { Hp = 14, Attack = 5, Taunt = true }));
            c.Add(Equipment("cuirasse", "Cuirasse", "Sur un allié : +4 bouclier au début de chaque tour.", 2,
                Triggered(TriggerKind.TurnStart, EffectDef.Of(EffectKind.Block, 4, Selector.Bearer))));
            c.Add(Reaction("contre_attaque", "Contre-attaque", "Quand tu es attaqué ce tour : 8 dégâts à l'attaquant.", 0, TargetKind.Self,
                Triggered(TriggerKind.AfterAttacked, EffectDef.Of(EffectKind.Damage, 8, Selector.Attacker))));
            c.RewardPools["guerrier"] = new List<string> { "tourbillon", "cri_de_ralliement", "execution", "ours_de_combat", "cuirasse", "contre_attaque", "fracas", "brassard", "riposte" };
        }

        private static void AddChapters(Catalog c)
        {
            c.Chapters.Add(new ChapterDef
            {
                Name = "Le Seuil", StrengthPercent = 100,
                Layers = new List<LayerDef>
                {
                    Layer(1, Combat("combat_1")),
                    Layer(2, Combat("combat_2_ombre"), Event()),
                    Layer(1, new NodeDef { Kind = NodeKind.Camp }),
                    Layer(1, new NodeDef { Kind = NodeKind.Boss, EncounterId = "boss_1" })
                }
            });
            c.Chapters.Add(new ChapterDef
            {
                Name = "La Fosse", StrengthPercent = 105,
                Layers = new List<LayerDef>
                {
                    Layer(1, Combat("combat_2")),
                    Layer(2, Combat("combat_1_ombre"), Event()),
                    Layer(1, new NodeDef { Kind = NodeKind.Camp }),
                    Layer(1, new NodeDef { Kind = NodeKind.Boss, EncounterId = "boss_1" })
                }
            });
        }

        private static LayerDef Layer(int width, params NodeDef[] options)
        {
            return new LayerDef { Width = width, Options = new List<NodeDef>(options) };
        }

        private static NodeDef Combat(string encounterId) => new NodeDef { Kind = NodeKind.Combat, EncounterId = encounterId };

        private static NodeDef Event() => new NodeDef { Kind = NodeKind.Event };

        private static void AddEvents(Catalog c)
        {
            c.Add(new EventDef
            {
                Id = "roue", Title = "La Roue qui bégaie",
                Text = "Une roue de foire grince au milieu du chemin. Chaque rayon se termine par une dent.",
                Options = new List<EventOption>
                {
                    new EventOption
                    {
                        Label = "Tourner la roue", Text = "une chance sur deux d'améliorer une carte, sinon perdre 6 PV", ChancePercent = 50,
                        Success = { RunEffect.Of(RunEffectKind.UpgradeRandomCard) }, SuccessText = "La roue s'arrête sur une dent dorée",
                        Failure = { RunEffect.Of(RunEffectKind.LoseHp, 6) }, FailureText = "La roue te mord"
                    },
                    new EventOption { Label = "Passer son chemin", Text = "rien ne se passe", SuccessText = "Tu passes ton chemin" }
                }
            });
            c.Add(new EventDef
            {
                Id = "puits", Title = "Le Puits aux dents",
                Text = "Un puits sourit de toutes ses dents et réclame une offrande.",
                Options = new List<EventOption>
                {
                    new EventOption
                    {
                        Label = "Offrir du sang", Text = "perdre 7 PV pour améliorer une carte au hasard",
                        Success = { RunEffect.Of(RunEffectKind.LoseHp, 7), RunEffect.Of(RunEffectKind.UpgradeRandomCard) }, SuccessText = "Le puits se lèche les lèvres"
                    },
                    new EventOption { Label = "Cracher dedans", Text = "rien ne se passe", SuccessText = "Le puits fait la moue" },
                    new EventOption
                    {
                        Label = "Empoisonner le puits", Text = "tout le monde perd 4 PV, sans savoir qui", TraitorOnly = true,
                        Success = { RunEffect.Of(RunEffectKind.EveryoneLosesHp, 4) }, SuccessText = "Tu verses ta fiole en souriant",
                        PublicText = "Quelqu'un a empoisonné le puits : tout le monde perd 4 PV."
                    }
                }
            });
            c.Add(new EventDef
            {
                Id = "marchand", Title = "Le Marchand sans visage",
                Text = "Il échange tout contre tout, sans jamais regarder ce qu'on lui tend.",
                Options = new List<EventOption>
                {
                    new EventOption
                    {
                        Label = "Échanger", Text = "une de tes cartes au hasard devient une nouvelle carte",
                        Success = { RunEffect.Of(RunEffectKind.ReplaceRandomCard) }, SuccessText = "Le marchand te rend autre chose"
                    },
                    new EventOption { Label = "Refuser", Text = "rien ne se passe", SuccessText = "Le marchand hausse ce qui lui sert d'épaules" }
                }
            });
            c.Add(new EventDef
            {
                Id = "miroir", Title = "Le Miroir qui ment parfois",
                Text = "Un miroir sur pattes montre ce que les autres cachent, contre un peu de toi.",
                Options = new List<EventOption>
                {
                    new EventOption
                    {
                        Label = "Regarder", Text = "perdre 4 PV max pour recevoir un indice sur le traître",
                        Success = { RunEffect.Of(RunEffectKind.LoseMaxHp, 4), RunEffect.Of(RunEffectKind.Clue) }, SuccessText = "Le miroir te chuchote quelque chose"
                    },
                    new EventOption
                    {
                        Label = "Le briser", Text = "récupérer 8 PV",
                        Success = { RunEffect.Of(RunEffectKind.Heal, 8) }, SuccessText = "Les éclats chantent une berceuse"
                    }
                }
            });
            c.Add(new EventDef
            {
                Id = "fontaine", Title = "La Fontaine tiède",
                Text = "Une fontaine pleure de l'eau tiède. Elle a l'air triste.",
                Options = new List<EventOption>
                {
                    new EventOption { Label = "Boire", Text = "récupérer 12 PV", Success = { RunEffect.Of(RunEffectKind.Heal, 12) }, SuccessText = "L'eau a un goût de larmes" },
                    new EventOption
                    {
                        Label = "Se baigner", Text = "60 % de chances de gagner 6 PV max, sinon une malédiction rejoint ton deck", ChancePercent = 60,
                        Success = { RunEffect.Of(RunEffectKind.GainMaxHp, 6) }, SuccessText = "Tu ressors plus solide",
                        Failure = { RunEffect.Of(RunEffectKind.AddCurse) }, FailureText = "Quelque chose s'accroche à toi dans l'eau"
                    }
                }
            });
            c.Add(new EventDef
            {
                Id = "pendu", Title = "Le Pendu à l'envers",
                Text = "Un homme pendu par les pieds propose de te prêter sa patience.",
                Options = new List<EventOption>
                {
                    new EventOption
                    {
                        Label = "Accepter", Text = "gagner 8 PV max mais perdre 8 PV",
                        Success = { RunEffect.Of(RunEffectKind.GainMaxHp, 8), RunEffect.Of(RunEffectKind.LoseHp, 8) }, SuccessText = "Le sang te monte à la tête"
                    },
                    new EventOption { Label = "Le laisser se balancer", Text = "rien ne se passe", SuccessText = "Il continue de se balancer" }
                }
            });
        }

        private static void AddWarrior(Catalog c)
        {
            c.Add(Spell("taille", "Taille", "6 dégâts.", 1, TargetKind.Enemy, EffectDef.Of(EffectKind.Damage, 6)));
            c.Add(Spell("bouclier", "Bouclier", "6 bouclier sur soi.", 1, TargetKind.Self, EffectDef.Of(EffectKind.Block, 6, Selector.Self)));
            c.Add(Spell("defi", "Défi", "Provocation : tous les monstres te ciblent ce tour. +4 bouclier.", 1, TargetKind.Self,
                EffectDef.Of(EffectKind.Taunt, 0, Selector.Self), EffectDef.Of(EffectKind.Block, 4, Selector.Self)));
            c.Add(Spell("fracas", "Fracas", "12 dégâts, doublés si la cible est marquée (consomme la Marque).", 2, TargetKind.Enemy,
                new EffectDef { Kind = EffectKind.Damage, Amount = 12, MarkedMultiplier = 2, ConsumeMark = true }));
            c.Add(Creature("chien_de_guerre", "Chien de guerre", "Créature : 8 PV, provocation, attaque 3.", 2,
                new CreatureDef { Hp = 8, Attack = 3, Taunt = true }));
            c.Add(Equipment("brassard", "Brassard", "Sur un allié : +3 bouclier chaque fois qu'il est attaqué.", 1,
                Triggered(TriggerKind.Attacked, EffectDef.Of(EffectKind.Block, 3, Selector.Bearer))));
            c.Add(Reaction("riposte", "Riposte", "Quand tu es attaqué ce tour : 5 dégâts à l'attaquant.", 1, TargetKind.Self,
                Triggered(TriggerKind.AfterAttacked, EffectDef.Of(EffectKind.Damage, 5, Selector.Attacker))));
            c.Add(Class("guerrier", "Guerrier", 60, "taille", "bouclier", "defi", "chien_de_guerre"));
        }

        private static void AddJester(Catalog c)
        {
            c.Add(Spell("pichenette", "Pichenette", "5 dégâts.", 1, TargetKind.Enemy, EffectDef.Of(EffectKind.Damage, 5)));
            c.Add(Spell("esquive", "Esquive", "5 bouclier sur soi.", 1, TargetKind.Self, EffectDef.Of(EffectKind.Block, 5, Selector.Self)));
            c.Add(Spell("marque_du_fou", "Marque du fou", "3 dégâts et pose 1 Marque.", 1, TargetKind.Enemy,
                EffectDef.Of(EffectKind.Damage, 3), EffectDef.Of(EffectKind.Mark, 1)));
            c.Add(Creature("rat_de_poche", "Rat de poche", "Créature : 4 PV, attaque 2, pose 1 Marque une attaque sur deux.", 1,
                new CreatureDef { Hp = 4, Attack = 2, MarkEvery = 2 }));
            var grelots = Triggered(TriggerKind.DealtDamage, EffectDef.Of(EffectKind.Mark, 1, Selector.Attacker));
            grelots.OncePerTurn = true;
            c.Add(Equipment("grelots", "Grelots", "Sur soi : ta première carte de dégâts de chaque tour pose 1 Marque.", 1, grelots, TargetKind.Self));
            c.Add(Reaction("croc_en_jambe", "Croc-en-jambe", "Sur un allié : quand il est attaqué ce tour, +4 bouclier et Marque sur l'attaquant.", 1, TargetKind.Ally,
                Triggered(TriggerKind.Attacked, EffectDef.Of(EffectKind.Block, 4, Selector.Bearer), EffectDef.Of(EffectKind.Mark, 1, Selector.Attacker))));
            c.Add(Class("bouffon", "Bouffon", 40, "pichenette", "marque_du_fou", "esquive", "croc_en_jambe"));
        }

        private static void AddPriest(Catalog c)
        {
            c.Add(Spell("frappe_sainte", "Frappe sainte", "5 dégâts.", 1, TargetKind.Enemy, EffectDef.Of(EffectKind.Damage, 5)));
            c.Add(Spell("priere", "Prière", "5 bouclier sur un allié.", 1, TargetKind.Ally, EffectDef.Of(EffectKind.Block, 5)));
            c.Add(Spell("egide", "Égide partagée", "4 bouclier sur chaque héros.", 2, TargetKind.None, EffectDef.Of(EffectKind.Block, 4, Selector.AllHeroes)));
            c.Add(Spell("benediction", "Bénédiction", "Soigne 6 PV à un allié.", 1, TargetKind.Ally, EffectDef.Of(EffectKind.Heal, 6)));
            c.Add(Creature("cherubin", "Chérubin", "Créature : 3 PV ; en fin de tour, soigne 2 PV à l'allié le plus blessé.", 1,
                new CreatureDef { Hp = 3, Attack = 0, Ability = Triggered(TriggerKind.TurnEnd, EffectDef.Of(EffectKind.Heal, 2, Selector.MostWoundedAlly)) }));
            c.Add(Equipment("chapelet", "Chapelet", "Sur un allié : +2 bouclier au début de chaque tour.", 1,
                Triggered(TriggerKind.TurnStart, EffectDef.Of(EffectKind.Block, 2, Selector.Bearer))));
            var intercession = Triggered(TriggerKind.AfterAttacked, EffectDef.Of(EffectKind.Heal, 5, Selector.Bearer));
            intercession.OnlyIfHpBelow = 10;
            c.Add(Reaction("intercession", "Intercession", "Sur un allié : s'il passe sous 10 PV ce tour, il récupère 5 PV.", 0, TargetKind.Ally, intercession));
            c.Add(Class("pretre", "Prêtre", 40, "frappe_sainte", "priere", "benediction", "intercession"));
        }

        private static void AddMage(Catalog c)
        {
            c.Add(Spell("etincelle", "Étincelle", "6 dégâts.", 1, TargetKind.Enemy, EffectDef.Of(EffectKind.Damage, 6)));
            c.Add(Spell("garde", "Garde", "5 bouclier sur soi.", 1, TargetKind.Self, EffectDef.Of(EffectKind.Block, 5, Selector.Self)));
            c.Add(Spell("detonation", "Détonation", "Consomme toutes les Marques des ennemis : 6 dégâts par Marque.", 1, TargetKind.None,
                EffectDef.Of(EffectKind.DamagePerMark, 6, Selector.AllEnemies)));
            c.Add(Creature("familier_de_verre", "Familier de verre", "Créature : 2 PV, attaque 2, ou 4 si la cible est marquée.", 1,
                new CreatureDef { Hp = 2, Attack = 2, MarkedMultiplier = 2 }));
            c.Add(Equipment("baton_fele", "Bâton fêlé", "Sur soi : ton premier Sort de chaque tour coûte 1 de moins.", 1,
                Triggered(TriggerKind.TurnStart, EffectDef.Of(EffectKind.SpellDiscount, 1, Selector.Bearer)), TargetKind.Self));
            c.Add(Reaction("contre_sort", "Contre-sort", "Sur un allié : annule le prochain mauvais sort qui le vise.", 1, TargetKind.Ally,
                null, EffectDef.Of(EffectKind.Ward, 1)));
            c.Add(Class("mage", "Mage", 40, "etincelle", "detonation", "garde", "familier_de_verre"));
        }

        private static void AddCurses(Catalog c)
        {
            c.Add(new CardDef
            {
                Id = "doute", Name = "Doute", Text = "Malédiction. Injouable. Quand tu la pioches, ton premier sort du tour coûte 1 de plus.", Type = CardType.Curse,
                OnDraw = new List<EffectDef> { EffectDef.Of(EffectKind.SpellDiscount, -1, Selector.Self) }
            });
            c.Add(new CardDef
            {
                Id = "lourdeur", Name = "Lourdeur", Text = "Malédiction. Injouable. Si elle est encore en main en fin de tour, perds 2 PV.", Type = CardType.Curse,
                EndOfTurnInHand = new List<EffectDef> { EffectDef.Of(EffectKind.LoseHp, 2, Selector.Self) }
            });
            c.Add(new CardDef
            {
                Id = "begaiement", Name = "Bégaiement", Text = "Malédiction. Injouable. Quand tu la pioches, perds 1 énergie.", Type = CardType.Curse,
                OnDraw = new List<EffectDef> { EffectDef.Of(EffectKind.LoseEnergy, 1, Selector.Self) }
            });
            c.CurseIds.AddRange(new[] { "doute", "lourdeur", "begaiement" });
        }

        private static void AddMonsters(Catalog c)
        {
            c.Add(new MonsterDef
            {
                Id = "rongeur", Name = "Rongeur", Hp = 22,
                Pattern = new List<MonsterMove> { Attack(7), new MonsterMove { Kind = MoveKind.Block, Amount = 6 }, Attack(4, 2) }
            });
            c.Add(new MonsterDef
            {
                Id = "hurleur", Name = "Hurleur", Hp = 26,
                Pattern = new List<MonsterMove> { new MonsterMove { Kind = MoveKind.AttackAll, Amount = 4 }, Attack(10) }
            });
            c.Add(new EncounterDef { Id = "combat_1", Monsters = new List<string> { "rongeur", "hurleur" } });
            c.Add(new MonsterDef
            {
                Id = "larve", Name = "Larve", Hp = 12,
                Pattern = new List<MonsterMove> { Attack(5), Attack(3, 2), new MonsterMove { Kind = MoveKind.Block, Amount = 4 } }
            });
            c.Add(new EncounterDef { Id = "combat_2", Monsters = new List<string> { "larve", "larve", "larve" } });
            c.Add(new MonsterDef
            {
                Id = "gardien", Name = "Le Gardien", Hp = 80,
                Pattern = new List<MonsterMove>
                {
                    Attack(12), new MonsterMove { Kind = MoveKind.AttackAll, Amount = 6 }, Shadow(ShadowKind.Malefice), new MonsterMove { Kind = MoveKind.Block, Amount = 12 }, Attack(6, 3)
                }
            });
            c.Add(new EncounterDef { Id = "boss_1", Monsters = new List<string> { "gardien" } });
            c.Add(new MonsterDef
            {
                Id = "ombre", Name = "Ombre", Hp = 16, HiddenIntent = true,
                Pattern = new List<MonsterMove>
                {
                    Shadow(ShadowKind.Murmure), Attack(5), Shadow(ShadowKind.Malefice), Shadow(ShadowKind.Siphon), Attack(5), Shadow(ShadowKind.FauxPas)
                }
            });
            c.Add(new EncounterDef { Id = "combat_1_ombre", Monsters = new List<string> { "rongeur", "hurleur", "ombre" } });
            c.Add(new EncounterDef { Id = "combat_2_ombre", Monsters = new List<string> { "larve", "larve", "ombre" } });
        }

        private static ClassDef Class(string id, string name, int hp, params string[] deck)
        {
            return new ClassDef { Id = id, Name = name, MaxHp = hp, StarterDeck = new List<string>(deck) };
        }

        private static CardDef Spell(string id, string name, string text, int cost, TargetKind target, params EffectDef[] effects)
        {
            return new CardDef { Id = id, Name = name, Text = text, Cost = cost, Type = CardType.Spell, Target = target, Effects = new List<EffectDef>(effects) };
        }

        private static CardDef Creature(string id, string name, string text, int cost, CreatureDef creature)
        {
            creature.Id = id;
            creature.Name = name;
            return new CardDef { Id = id, Name = name, Text = text, Cost = cost, Type = CardType.Creature, Target = TargetKind.None, Creature = creature };
        }

        private static CardDef Equipment(string id, string name, string text, int cost, TriggeredDef ability, TargetKind target = TargetKind.Ally)
        {
            return new CardDef { Id = id, Name = name, Text = text, Cost = cost, Type = CardType.Equipment, Target = target, Ability = ability };
        }

        private static CardDef Reaction(string id, string name, string text, int cost, TargetKind target, TriggeredDef ability, params EffectDef[] effects)
        {
            return new CardDef { Id = id, Name = name, Text = text, Cost = cost, Type = CardType.Reaction, Target = target, Ability = ability, Effects = new List<EffectDef>(effects) };
        }

        private static TriggeredDef Triggered(TriggerKind trigger, params EffectDef[] effects)
        {
            return new TriggeredDef { Trigger = trigger, Effects = new List<EffectDef>(effects) };
        }

        private static MonsterMove Shadow(ShadowKind kind)
        {
            return new MonsterMove { Kind = MoveKind.Shadow, Shadow = kind };
        }

        private static MonsterMove Attack(int amount, int hits = 1)
        {
            return new MonsterMove { Kind = MoveKind.Attack, Amount = amount, Hits = hits };
        }
    }
}
