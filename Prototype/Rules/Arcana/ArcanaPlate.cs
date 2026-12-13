using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Arcana
{
    // « Finis ton assiette » : la refonte du jeu du possédé (demande de Loïc du 13 décembre : « l'onglet sombre ne propose pas des
    // objectifs réalisables, j'aime pas le système actuel de Dîme […] il faudrait une indication pour le traître pour l'inciter à utiliser
    // ses pouvoirs […] passe en mode super gamedesigner », puis « je ne veux pas que ça alourdisse le gameplay »).
    //
    // Melchisédech est un enfant dans sa chaise haute ; le possédé est la main qui le nourrit. Plus d'objectifs secrets, plus de Dîme,
    // plus de Voix : quatre Bêtises, chacune une fois par étage (la Ronce et le Mauvais Œil en combat, la Boule troublée et le Piège sur
    // la carte). Chaque Bêtise est une cuillère pour Melchisédech ; au combat final, chaque cuillère devient une carte de sa main.
    // Démasqué, il en recrache la moitié. S'il a encore faim à la Porte d'un étage (moins de Balance.HungerSpoons cuillères), il fait un
    // caprice et dit un vrai indice à toute la table (ArcanaGame.Plate.cs).

    /// Une cuillère mangée par Melchisédech : ce qui l'a nourri, sur qui, à quel étage. Publique au Repas (début du combat final).
    public sealed class SpoonRec
    {
        public int Kind;
        /// Le siège visé (-1 : personne en particulier, une Bêtise de carte ou un double fond).
        public int Victim = -1;
        /// La classe du héros visé (les cartes cuillères qui le frappent le retrouvent par elle).
        public string VictimClass;
        public int Floor;
    }

    public sealed partial class ArcanaRun
    {
        /// Les cuillères : 0 la Ronce, 1 le Mauvais Œil, 2 la Boule troublée, 3 le Piège (les quatre Bêtises, même ordre que ArcanaGame.Betise*),
        /// 4 un double fond d'événement, 5 l'Agneau (un innocent condamné), 6 le pain empoisonné de la Cène, 7 des miettes (un événement
        /// raté par la table : l'ancienne « la Dîme monte de 1 »).
        public const int SpoonRonce = 0, SpoonOeil = 1, SpoonBoule = 2, SpoonPiege = 3, SpoonFond = 4, SpoonAgneau = 5, SpoonPoison = 6, SpoonMiette = 7;
        public static readonly string[] SpoonNames = { "La Ronce", "Le Mauvais Œil", "La Boule troublée", "Le Piège", "Le double fond", "L'Agneau", "Le pain empoisonné", "Les miettes" };

        /// « Finis ton assiette » est en jeu (FlowOptions.Plate, sur la grande carte). Faux : les anciennes règles (Dîme, objectifs, Voix).
        public bool Plate;
        /// L'assiette de Melchisédech, dans l'ordre où il a mangé.
        public readonly List<SpoonRec> Spoons = new List<SpoonRec>();
        /// L'étage en cours (0 = le premier), tenu par ArcanaGame.
        public int PlateFloor;
        /// Cuillères mangées à cet étage (la Faim) ; les Bêtises déjà faites à cet étage (indices SpoonRonce à SpoonPiege).
        public int FloorSpoons;
        public readonly bool[] BetiseUsed = new bool[4];
        /// Le possédé a changé pendant cet étage (Jugement, tribunal, Diable) : pas de caprice à la Porte.
        public bool HostChangedThisFloor;
        /// Cuillères recrachées depuis le début de la partie (pour les mesures), et la dernière fois.
        public int Spat, LastSpat;
        /// La plus grande assiette atteinte (pour les mesures).
        public int PlatePeak;

        public int PlateCount => Spoons.Count;

        /// Melchisédech mange une cuillère. La jauge publique (l'ancienne Dîme) montre désormais l'assiette.
        public void EatSpoon(int kind, int victim)
        {
            if (!Plate) return;
            Spoons.Add(new SpoonRec { Kind = kind, Victim = victim, VictimClass = victim >= 0 && victim < Party.Count ? Party[victim].ClassId : null, Floor = PlateFloor });
            FloorSpoons++;
            PlatePeak = Math.Max(PlatePeak, Spoons.Count);
            DimeGauge = Spoons.Count;
        }

        /// Démasqué : il recrache la moitié de ses cuillères (les dernières avalées d'abord). Rend combien.
        public int SpitHalf()
        {
            LastSpat = 0;
            if (!Plate || Spoons.Count == 0) return 0;
            int n = (Spoons.Count * Catalog.Balance.SpitPercent + 99) / 100;
            Spoons.RemoveRange(Spoons.Count - n, n);
            Spat += n; LastSpat = n;
            DimeGauge = Spoons.Count;
            return n;
        }

        /// Un nouvel étage : les Bêtises reviennent, la Faim repart de zéro.
        public void PlateNewFloor(int floor)
        {
            PlateFloor = floor;
            FloorSpoons = 0;
            for (int i = 0; i < BetiseUsed.Length; i++) BetiseUsed[i] = false;
            HostChangedThisFloor = false;
        }

        /// La carte que devient une cuillère au combat final.
        public static string SpoonCard(SpoonRec s, int plateCount)
        {
            switch (s.Kind)
            {
                case SpoonRonce: case SpoonPoison: return "cuillere_roncier";
                case SpoonOeil: return s.VictimClass != null ? "cuillere_" + s.VictimClass : "caprice";
                case SpoonBoule: return "cuillere_brouillard";
                case SpoonPiege: return "cuillere_embuscade";
                case SpoonFond: case SpoonMiette: return "cuillere_ressert";
                case SpoonAgneau: return s.VictimClass != null ? "agneau_" + s.VictimClass : "caprice";
            }
            return "caprice";
        }

        /// Les cartes cuillères qui entrent dans le deck de Melchisédech, plus le Dessert si l'assiette est pleine.
        public List<string> PlateCards()
        {
            var l = Spoons.Select(s => SpoonCard(s, Spoons.Count)).Where(id => Catalog.BossCards.ContainsKey(id)).ToList();
            if (Spoons.Count >= Catalog.Balance.PlateSize && Catalog.BossCards.ContainsKey("cuillere_dessert")) l.Add("cuillere_dessert");
            return l;
        }
    }

    public sealed partial class ArcanaCombat
    {
        /// « Finis ton assiette » : les Voix n'existent plus ; le possédé a ici ses Bêtises de combat encore libres à cet étage.
        public bool PlateMode;
        public readonly List<ShadowOp> PlateLeft = new List<ShadowOp>();
        /// Ce que le possédé a fait (lu par ArcanaGame pour donner la cuillère et marquer la Bêtise de l'étage) : la Bêtise, le héros visé, le tour.
        public readonly List<(ShadowOp op, int target, int round, bool silenced)> BetiseLog = new List<(ShadowOp, int, int, bool)>();

        /// Une Bêtise de combat. La Ronce : une Ronce pousse dans le deck du héros visé (elle y reste après le combat). Le Mauvais Œil :
        /// ce tour-ci, chaque coup d'ange fait +EvilEyePercent % au héros visé, et l'ange qui ne frappait qu'un héros (le plus fort) se tourne vers lui.
        /// Toute la table voit ce qui arrive et à qui, jamais qui l'a voulu. Le possédé peut se viser lui-même (pour brouiller les pistes).
        private bool PlateVoice(HeroUnit h, ShadowOp op, int targetId)
        {
            if (!PlateLeft.Contains(op)) return false;
            HeroUnit t = Hero(targetId);
            if (t == null || !t.Alive) return false;
            if (op != ShadowOp.Ronce && op != ShadowOp.MauvaisOeil) return false;
            PlateLeft.Remove(op);
            h.Voices = PlateLeft.Count;
            if (VoiceShieldRound == Round)
            {
                BetiseLog.Add((op, t.Id, Round, true));
                Emit(AEvent.Voice, vfx: "silence_rangs", text: "Une Bêtise a voulu passer. Le silence l'a couverte.");
                Emit(AEvent.Voice, actor: h.Id, text: "Ta Bêtise n'a pas porté : le silence l'a couverte. Elle est perdue pour cet étage.", vis: Visibility.Private, forPlayer: h.Id);
                return true;
            }
            if (op == ShadowOp.Ronce) PlantRonce(t, true);
            else EvilEye(t);
            BetiseLog.Add((op, t.Id, Round, false));
            TraitOnVoice(op, t.Id);   // la Tablée reprend du pain : quelqu'un a fait une bêtise
            Emit(AEvent.Voice, actor: h.Id, amount: h.Voices, text: "Ta Bêtise a porté. Melchisédech mange une cuillère.", vis: Visibility.Private, forPlayer: h.Id);
            return true;
        }

        /// Une Ronce dans la pioche du héros (à une place au hasard). Persist : elle entre aussi dans son deck de partie.
        public void PlantRonce(HeroUnit t, bool persist)
        {
            if (t == null || !t.Alive || !Catalog.Cards.ContainsKey("ronce")) return;
            var c = new CardInst { Def = Catalog.Cards["ronce"], Token = !persist };
            t.Draw.Insert(t.Draw.Count == 0 ? 0 : Rng.Next(t.Draw.Count + 1), c);
            if (persist) { t.Deck.Add(c); if (t.Loadout != null) t.Loadout.Deck.Add(c); }
            Emit(AEvent.Cursed, target: t.Id, amount: 1, card: "ronce", vfx: "ronce",
                text: "Une Ronce a poussé dans le deck " + De(t.Name) + ". Elle pique en fin de tour tant qu'on ne l'a pas arrachée.");
        }

        /// Le Mauvais Œil : le héros est désigné pour ce tour (chaque coup d'ange lui fait plus mal) ; l'ange dont le coup sur un seul héros est
        /// le plus fort se tourne vers lui (la plupart des anges frappent toute la table : ceux-là le touchent déjà).
        public void EvilEye(HeroUnit t)
        {
            t.EvilEyeRound = Round;
            FoeUnit turned = AliveFoes.Where(f => !f.Stunned && f.Intent != null && f.Intent.Op == MoveOp.Attack)
                .OrderByDescending(f => IntentDamage(f) * Math.Max(1, f.Intent.Hits)).ThenBy(f => f.Id).FirstOrDefault();
            if (turned != null && turned.IntentTarget != t.Id)
            {
                turned.IntentTarget = t.Id;
                Emit(AEvent.IntentSet, actor: turned.Id, target: t.Id, amount: IntentDamage(turned), vfx: "mauvais_oeil", text: turned.Name + " tourne les yeux vers " + t.Name + ".");
            }
            Emit(AEvent.Cursed, actor: turned?.Id ?? -1, target: t.Id, amount: B.EvilEyePercent, vfx: "mauvais_oeil",
                text: "Le Mauvais Œil : " + (turned != null ? "les yeux " + De(turned.Name) + " se tournent vers " + t.Name : "tous les yeux des anges se tournent vers " + t.Name)
                    + ". Ce tour-ci, chaque coup d'ange lui fait " + B.EvilEyePercent + " % de plus. Quelqu'un, à cette table, l'a voulu.");
        }

        /// « du Crapaud », « de la Main », « de l'Ange » : pour les phrases de la table.
        private static string De(string name)
        {
            if (string.IsNullOrEmpty(name)) return "de quelqu'un";
            if (name.StartsWith("Le ")) return "du " + name.Substring(3);
            if (name.StartsWith("Les ")) return "des " + name.Substring(4);
            if (name.StartsWith("La ") || name.StartsWith("L'")) return "de " + char.ToLowerInvariant(name[0]) + name.Substring(1);
            return "de " + name;
        }

        /// Le Roncier (carte cuillère de Melchisédech) : des Ronces sur la pioche de chaque héros, pour ce combat seulement.
        private void BrambleMove(FoeUnit f, Move m)
        {
            int n = Math.Max(1, m.Amount);
            foreach (HeroUnit t in AliveHeroes.ToList())
                for (int i = 0; i < n; i++)
                {
                    var c = new CardInst { Def = Catalog.Cards["ronce"], Token = true };
                    t.Draw.Insert(t.Draw.Count == 0 ? 0 : Rng.Next(t.Draw.Count + 1), c);
                }
            Emit(AEvent.Cursed, actor: f.Id, amount: n, card: "ronce", vfx: "ronce", text: f.Name + " sème des Ronces : " + n + " dans la pioche de chaque héros.");
        }
    }

    public static partial class ArcanaContent
    {
        /// La Ronce, et les cartes cuillères de Melchisédech (une par cuillère mangée, ArcanaRun.PlateCards). Toutes Mue : une cuillère se mange une fois.
        private static void PlateCards(ArcanaCatalog c)
        {
            c.Add(new ArcanaCard { Id = "ronce", ClassId = "", Rarity = Rarity.Jeton, Name = "Ronce", Kind = CardKind.Malediction, Cost = c.Balance.RonceCost,
                EndTurnHpLoss = c.Balance.RonceHpLoss, Exhaust = true, Aim = Aim.None, Vfx = "ronce",
                Text = "L'arracher coûte " + c.Balance.RonceCost + " énergie : elle quitte ton deck pour de bon. Si elle est encore dans ta main à la fin du tour : perds " + c.Balance.RonceHpLoss + " PV.",
                Effects = { new Fx { Op = Op.Uproot, Sel = Sel.Self, NoUp = true } } });
            // Une cuillère ne coûte rien à Melchisédech (0 énergie) et ne sert qu'une fois : c'est ce que le possédé lui a donné en plus.
            void Spoon(string id, string name, string text, Move move, string victim = null, string vfx = null, string flavor = null)
                => c.Add(new BossCard { Id = id, Name = name, Cost = 0, NeedsTarget = false, Text = text, Move = move, Exhaust = true, Vfx = vfx ?? id, VictimClass = victim, Flavor = flavor });
            Balance b = c.Balance;
            Spoon("cuillere_roncier", "Le Roncier", "Une Ronce sur la pioche de chaque héros. Une cuillère : ne coûte rien, Mue.", new Move { Op = MoveOp.Bramble, Amount = b.SpoonBramble }, null, "ronce",
                "Une cuillère pour chacun. Il n'en reste plus pour personne.");
            Spoon("cuillere_brouillard", "Le Brouillard", "Ce tour, toutes tes cartes sont posées face cachée. Une cuillère : ne coûte rien, Mue.", new Move { Op = MoveOp.Veil }, null, "hote_yeux",
                "Une cuillère pour la boule. Elle ne dira plus rien.");
            Spoon("cuillere_embuscade", "L'Embuscade", "Un ange descend se battre à côté de toi. Une cuillère : ne coûte rien, Mue.", new Move { Op = MoveOp.Summon, FoeId = b.SealThroneEscort }, null, "appel",
                "Une cuillère pour le chemin. Il en connaissait un raccourci.");
            Spoon("cuillere_ressert", "Il se ressert", "+{0} Force pour tout le combat. Une cuillère : ne coûte rien, Mue.", new Move { Op = MoveOp.Strengthen, Amount = b.SpoonForce }, null, "berceuse",
                "Une cuillère pour la gourmandise. Le double fond était plein.");
            Spoon("cuillere_dessert", "Le Dessert", "Récupère {0} PV. Une cuillère : ne coûte rien, Mue.", new Move { Op = MoveOp.HealAllies, Amount = b.DessertHeal }, null, "il_a_faim",
                "L'assiette est vide. Il a été sage. Il a droit au dessert.");
            foreach (var cls in new[] { (Crapaud, "le Crapaud"), (Rat, "le Rat"), (Hibou, "le Hibou"), (Serpent, "le Serpent"), (Poisson, "le Poisson"), (Chien, "le Chien") })
            {
                Spoon("cuillere_" + cls.Item1, "Une cuillère pour " + cls.Item2, "{0} dégâts, deux fois, à " + cls.Item2 + ". Une cuillère : ne coûte rien, Mue.", new Move { Op = MoveOp.Attack, Amount = b.SpoonHit, Hits = 2 }, cls.Item1, "caprice",
                    "Il se souvient du Mauvais Œil. Lui, il n'oublie rien.");
                Spoon("agneau_" + cls.Item1, "L'Agneau", "{0} dégâts à " + cls.Item2 + ", que vous avez condamné à tort. Une cuillère : ne coûte rien, Mue.", new Move { Op = MoveOp.Attack, Amount = b.LambHit }, cls.Item1, "colere",
                    "Vous l'avez jugé. Il a trouvé ça délicieux.");
            }
        }
    }
}
