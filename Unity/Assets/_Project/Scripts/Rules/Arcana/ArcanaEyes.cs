using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Arcana
{
    // Les trois yeux de Melchisédech : la refonte du jeu du possédé (demande de Loïc du 13 décembre : « l'onglet sombre ne propose pas des
    // objectifs réalisables, j'aime pas le système actuel de Dîme […] il faudrait une indication pour le traître pour l'inciter à utiliser
    // ses pouvoirs », « je ne veux pas que ça alourdisse le gameplay », puis, à une première version faite de cuillères : « c'est trop
    // complexe […] je veux quelque chose de plus simple et plus impactant »).
    //
    // Le possédé n'a plus qu'une chose : les trois yeux de Melchisédech. Chacun s'ouvre une fois par étage. Toute la table voit ce qu'il
    // fait ; personne ne sait qui l'a ouvert.
    //   - l'Œil qui frappe (en combat) : ce tour-ci, les anges font double dégâts au héros choisi (Balance.EvilEyePercent) ;
    //   - l'Œil qui réveille (en combat) : un ange au choix regagne la moitié de la vie qu'il a perdue (Balance.WakePercent) ;
    //   - l'Œil qui piège (sur la carte) : une case voisine devient un piège (ArcanaGame.Eyes.cs).
    // Démasqué, le possédé fait perdre un œil à Melchisédech pour le combat final (au hasard) ; un innocent condamné le lui rend. Le nouveau
    // possédé, lui, retrouve tout (NewHost) : retour des bêta-testeurs du 21 décembre, « le deuxième traître a moins de fun ». Au combat final,
    // les yeux qui lui restent sont dans sa main dès le premier tour : des cartes à 0 énergie, gardées jusqu'à ce qu'il les joue.

    public sealed partial class ArcanaRun
    {
        public const int EyeFrappe = 0, EyeReveil = 1, EyePiege = 2, EyeCount = 3;
        public static readonly string[] EyeNames = { "L'Œil qui frappe", "L'Œil qui réveille", "L'Œil qui piège" };
        /// Les cartes des yeux au combat final (ArcanaContent.EyeCards), même ordre.
        public static readonly string[] EyeCardIds = { "oeil_frappe", "oeil_reveil", "oeil_piege" };

        /// Les trois yeux sont en jeu (FlowOptions.Eyes, sur la grande carte). Faux : les anciennes règles (Dîme, objectifs, Voix).
        public bool Eyes;
        /// Les yeux déjà ouverts à cet étage (ils se rouvrent à l'étage suivant), et ceux que Melchisédech n'aura pas au
        /// combat final. Un œil perdu sert encore en chemin : le nouveau possédé n'est pas puni pour l'ancien.
        public readonly bool[] EyeUsed = new bool[EyeCount];
        public readonly bool[] EyeLost = new bool[EyeCount];
        /// Pour les mesures : yeux ouverts (par œil), perdus, rendus, rouverts depuis le début de la partie.
        public readonly int[] EyesOpened = new int[EyeCount];
        public int EyesBurst, EyesRegained, EyesReopened;
        /// Le dernier œil perdu au démasquage, et le dernier rendu (un innocent condamné), pour les textes du verdict (-1 : aucun).
        public int LastBurst = -1, LastRegain = -1;
        /// « Déplacer la Porte » (ArcanaGame.Eyes.cs) : une seule fois par étage pour toute la table, même si Melchisédech change d'âme
        /// (Loïc, 24 décembre : « c'est beaucoup trop que le traître puisse 2 fois par étage, et à chaque fois qu'il y a un nouveau traître,
        /// déplacer la Porte »). Elle revient à l'étage suivant (EyesNewFloor), pas avec un nouveau possédé.
        public bool DoorMoveUsed;
        /// « Détourner la table » (ArcanaGame.Eyes.cs) : une fois par étage, comme un œil ; un nouveau possédé le retrouve (NewHost).
        public bool DetourUsed;

        /// Melchisédech vient d'entrer dans une autre âme : elle reçoit ce que l'ancienne avait pu dépenser, les trois yeux ouverts et la
        /// table à détourner. Pas la Porte : une fois par étage, quel que soit le possédé (les sabotages : ArcanaGame.SabSync ; la Révélation : ArcanaGame.RevealCan). Bêta-testeurs, 21 décembre : « le
        /// deuxième traître a moins de fun comparé au premier, car il ne peut plus rien faire si le premier a tout utilisé ».
        private void NewHost()
        {
            for (int i = 0; i < EyeCount; i++) EyeUsed[i] = false;
            DetourUsed = false;
        }

        /// Cet œil peut s'ouvrir à cet étage (pas déjà ouvert).
        public bool EyeReady(int eye) => Eyes && eye >= 0 && eye < EyeCount && !EyeUsed[eye];
        /// Les yeux que Melchisédech aura au combat final.
        public int EyesKept => Enumerable.Range(0, EyeCount).Count(i => !EyeLost[i]);

        /// Un œil s'ouvre : il est fait pour cet étage.
        public void OpenEye(int eye)
        {
            if (!Eyes || eye < 0 || eye >= EyeCount) return;
            EyeUsed[eye] = true;
            EyesOpened[eye]++;
        }

        /// Un nouvel étage : les trois yeux se rouvrent, la Porte peut de nouveau être déplacée, et la table détournée.
        public void EyesNewFloor()
        {
            for (int i = 0; i < EyeCount; i++) EyeUsed[i] = false;
            DoorMoveUsed = false; DetourUsed = false;
        }

        /// Démasqué : Melchisédech perd un œil pour le combat final, au hasard parmi ceux qui lui restent. Rend lequel (-1 : il n'en avait plus).
        public int BurstEye()
        {
            LastBurst = -1;
            if (!Eyes) return -1;
            List<int> pool = Enumerable.Range(0, EyeCount).Where(i => !EyeLost[i]).ToList();
            if (pool.Count == 0) return -1;
            int e = pool[Rng.Next(pool.Count)];
            EyeLost[e] = true;
            EyesBurst++;
            return LastBurst = e;
        }

        /// Un innocent condamné : Melchisédech retrouve un œil perdu, prêt à resservir ; s'il n'en a perdu aucun, un œil déjà ouvert à cet
        /// étage se rouvre. Rend lequel (-1 : rien à rendre).
        public int RegainEye()
        {
            LastRegain = -1; LastRegainWasLost = false;
            if (!Eyes) return -1;
            List<int> lost = Enumerable.Range(0, EyeCount).Where(i => EyeLost[i]).ToList();
            if (lost.Count == 0) return LastRegain = ReopenEye();
            int e = lost[Rng.Next(lost.Count)];
            EyeLost[e] = false; EyeUsed[e] = false;
            EyesRegained++; LastRegainWasLost = true;
            return LastRegain = e;
        }

        /// Un événement raté par la table (l'ancienne « la Dîme monte ») : un œil déjà ouvert à cet étage se rouvre. Rend lequel (-1 : aucun).
        public int ReopenEye()
        {
            if (!Eyes) return -1;
            List<int> used = Enumerable.Range(0, EyeCount).Where(i => EyeUsed[i]).ToList();
            if (used.Count == 0) return -1;
            int e = used[Rng.Next(used.Count)];
            EyeUsed[e] = false;
            EyesReopened++;
            return e;
        }

        /// Ce que la table lit quand Melchisédech perd un œil (e : l'œil ; -1 : il n'en avait plus).
        public static string BurstLine(int e) => e < 0 ? "Melchisédech n'avait déjà plus d'yeux à perdre." : "Melchisédech perd un œil : il n'aura pas " + EyeNames[e] + " au combat final.";
        /// Ce que la table lit quand un innocent est condamné (e : l'œil rendu ou rouvert ; -1 : rien).
        public string RegainLine(int e) => e < 0 ? "Melchisédech sourit : il avait déjà tous ses yeux ouverts."
            : "Melchisédech rit : " + EyeNames[e] + (LastRegainWasLost ? " lui revient pour le combat final." : " se rouvre.");
        private bool LastRegainWasLost;

        /// Les yeux qui entrent dans la main de Melchisédech au combat final : tous ceux qu'il n'a pas perdus.
        public List<string> FinalEyeCards() => Enumerable.Range(0, EyeCount).Where(i => !EyeLost[i]).Select(i => EyeCardIds[i])
            .Where(id => Catalog.BossCards.ContainsKey(id)).ToList();
    }

    public sealed partial class ArcanaCombat
    {
        /// Les trois yeux : les Voix n'existent plus ; le possédé a ici les yeux de combat qu'il n'a pas encore ouverts à cet étage.
        public bool EyesMode;
        public readonly List<ShadowOp> EyesLeft = new List<ShadowOp>();
        /// Ce que le possédé a ouvert (lu par ArcanaGame pour marquer l'œil de l'étage) : l'œil, la cible (héros ou ange), le tour,
        /// et s'il a été gardé fermé par le silence (une carte qui fait taire les voix ce tour-là).
        public readonly List<(ShadowOp op, int target, int round, bool silenced)> EyeLog = new List<(ShadowOp, int, int, bool)>();

        /// Le possédé ouvre un œil. L'Œil qui frappe vise un héros debout (lui-même compris, pour brouiller les pistes) ; l'Œil qui réveille,
        /// un ange debout qui a perdu de la vie. Toute la table voit ce qui arrive et à qui, jamais qui l'a voulu.
        private bool EyeVoice(HeroUnit h, ShadowOp op, int targetId)
        {
            if (!EyesLeft.Contains(op)) return false;
            if (op == ShadowOp.OeilFrappe) { HeroUnit t = Hero(targetId); if (t == null || !t.Alive) return false; }
            else if (op == ShadowOp.OeilReveil) { FoeUnit f = Foe(targetId); if (f == null || !f.Alive || f.Hp >= f.MaxHp) return false; }
            else return false;
            EyesLeft.Remove(op);
            h.Voices = EyesLeft.Count;
            if (VoiceShieldRound == Round)
            {
                EyeLog.Add((op, targetId, Round, true));
                Emit(AEvent.Voice, vfx: "silence_rangs", text: "Un œil de Melchisédech a voulu s'ouvrir. Le silence l'a gardé fermé.");
                Emit(AEvent.Voice, actor: h.Id, text: "Ton œil ne s'est pas ouvert : le silence l'a gardé fermé. Il est perdu pour cet étage.", vis: Visibility.Private, forPlayer: h.Id);
                return true;
            }
            if (op == ShadowOp.OeilFrappe) EvilEye(Hero(targetId)); else EyeWake(Foe(targetId));
            EyeLog.Add((op, targetId, Round, false));
            TraitOnVoice(op, targetId);   // la Tablée reprend du pain : une voix a parlé
            Emit(AEvent.Voice, actor: h.Id, amount: h.Voices, text: "L'œil s'est ouvert. Personne ne sait que c'était toi.", vis: Visibility.Private, forPlayer: h.Id);
            return true;
        }

        /// « double dégâts », ou le pourcentage si on l'a réglé autrement.
        private string EyeDoubleText => B.EvilEyePercent == 100 ? "double dégâts" : B.EvilEyePercent + " % de dégâts en plus";

        /// L'Œil qui frappe : le héros est désigné pour ce tour (chaque coup d'ange lui fait double dégâts) ; l'ange dont le coup sur un seul
        /// héros est le plus fort se tourne vers lui (la plupart des anges frappent toute la table : ceux-là le touchent déjà).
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
                text: "L'Œil qui frappe s'ouvre sur " + t.Name + " : ce tour-ci, les anges lui font " + EyeDoubleText + ". Quelqu'un, à cette table, l'a voulu.");
        }

        /// L'Œil qui réveille : l'ange regagne WakePercent % de la vie qu'il a perdue (au moins 1 PV). Rend les PV rendus.
        public int EyeWake(FoeUnit f)
        {
            if (f == null || !f.Alive || f.Hp >= f.MaxHp) return 0;
            int v = Math.Min(f.MaxHp - f.Hp, Math.Max(1, (f.MaxHp - f.Hp) * B.WakePercent / 100));
            f.Hp += v;
            Emit(AEvent.Healed, target: f.Id, amount: v, vfx: "oeil_reveil",
                text: "L'Œil qui réveille s'ouvre sur " + f.Name + " : il regagne " + v + " PV. Quelqu'un, à cette table, l'a voulu.");
            return v;
        }

        /// L'Œil qui réveille de Melchisédech, au combat final : lui, ou l'ange le plus blessé à ses côtés, regagne Amount % de la vie perdue.
        private void MendMove(FoeUnit f, Move m)
        {
            FoeUnit t = AliveFoes.OrderByDescending(o => o.MaxHp - o.Hp).ThenBy(o => o.Id).FirstOrDefault();
            if (t == null || t.Hp >= t.MaxHp)
            {
                Emit(AEvent.Voice, actor: f.Id, vfx: "oeil_reveil", text: f.Name + " ouvre l'Œil qui réveille, mais personne n'est blessé.");
                return;
            }
            int v = Math.Min(t.MaxHp - t.Hp, Math.Max(1, (t.MaxHp - t.Hp) * Math.Max(1, m.Amount) / 100));
            t.Hp += v;
            Emit(AEvent.Healed, actor: f.Id, target: t.Id, amount: v, vfx: "oeil_reveil",
                text: f.Name + " ouvre l'Œil qui réveille : " + (t == f ? "il" : t.Name) + " regagne " + v + " PV.");
        }
    }

    public static partial class ArcanaContent
    {
        /// Les trois yeux de Melchisédech au combat final : 0 énergie, dans sa main dès le premier tour et gardés jusqu'à ce qu'il les joue,
        /// une seule fois chacun (Mue). ArcanaRun.FinalEyeCards dit lesquels il a encore.
        private static void EyeCards(ArcanaCatalog c)
        {
            Balance b = c.Balance;
            c.Add(new BossCard { Id = "oeil_frappe", Name = "L'Œil qui frappe", Cost = 0, NeedsTarget = true, Exhaust = true, Retain = true, Vfx = "mauvais_oeil",
                Text = "Ce tour-ci, tes coups et ceux de tes anges font double dégâts au héros visé. C'est gratuit, une seule fois.",
                Move = new Move { Op = MoveOp.Glare }, Flavor = "Il les a regardés pendant toute la partie. Il sait lequel il veut." });
            c.Add(new BossCard { Id = "oeil_reveil", Name = "L'Œil qui réveille", Cost = 0, NeedsTarget = false, Exhaust = true, Retain = true, Vfx = "oeil_reveil",
                Text = "Après le tour des héros, ton ange le plus blessé, ou toi, regagne {0} % de la vie perdue. C'est gratuit, une seule fois.",
                Move = new Move { Op = MoveOp.Mend, Amount = b.WakePercent }, Flavor = "On ne tue pas ce qui a encore les yeux ouverts." });
            c.Add(new BossCard { Id = "oeil_piege", Name = "L'Œil qui piège", Cost = 0, NeedsTarget = false, Exhaust = true, Retain = true, Vfx = "appel",
                Text = "Après le tour des héros, un ange majeur vient se battre à tes côtés. C'est gratuit, une seule fois.",
                Move = new Move { Op = MoveOp.Summon, FoeId = b.SealThroneEscort }, Flavor = "Le dernier piège. Vous étiez déjà dedans." });
        }
    }
}
