using System;
using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Arcana
{
    /// Un état porté par un ange ou par un héros, tel qu'il faut l'écrire à l'écran : un nom, un chiffre, une phrase.
    /// Demande de Loïc du 8 décembre (« on ne voit pas bien les débuffs, il faut que le jeu soit plus lisible ») :
    /// l'écran n'a rien à deviner, il affiche cette liste telle quelle, dans l'ordre.
    public sealed class StatusView
    {
        /// Clé stable, pour le picto : entaille, brulure, aveu, gage, affaibli, sonne, force, sape, expose, relais,
        /// epines, provocation, protege, scelle, isole, enferme, ombre, bis, brulure_coups, main_tenue, energie, pioche, armure_gardee.
        public string Id;
        /// Le nom à afficher (« Brûlure »).
        public string Name;
        /// Le chiffre à écrire en gros à côté du nom ; 0 : pas de chiffre.
        public int Amount;
        /// Vrai si c'est un malus pour celui qui le porte (à peindre en rouge), faux si c'est un bonus (en vert).
        public bool Bad;
        /// Ce que ça fait, en une phrase, avec les chiffres du moment.
        public string Text;
    }

    public sealed partial class ArcanaCombat
    {
        private static void Put(List<StatusView> list, string id, string name, int amount, bool bad, string text) =>
            list.Add(new StatusView { Id = id, Name = name, Amount = amount, Bad = bad, Text = text });

        /// Tout ce qu'un ange porte en ce moment, les malus d'abord.
        public List<StatusView> StatusesOf(FoeUnit f)
        {
            var l = new List<StatusView>();
            int cut = f.Marks[(int)Suit.Epee], burn = f.Marks[(int)Suit.Baton], vow = f.Marks[(int)Suit.Coupe], pawn = f.Marks[(int)Suit.Denier];
            if (f.Stunned) Put(l, "sonne", "Sonné", 0, true, "Il perd son prochain coup.");
            if (f.Weak > 0) Put(l, "affaibli", "Affaibli", f.Weak, true, "Ses coups font " + B.WeakPercent + " % de dégâts en moins, encore " + f.Weak + " tour" + (f.Weak > 1 ? "s" : "") + ".");
            if (cut > 0) Put(l, "entaille", "Entaille", cut, true, "Chaque coup qu'il reçoit fait +" + cut + " dégât" + (cut > 1 ? "s" : "") + ". Elle baisse de 1 par tour.");
            if (burn > 0) Put(l, "brulure", "Brûlure", burn, true, "À la fin du tour, il perd " + burn + " PV, puis la Brûlure baisse de 1.");
            if (vow > 0) Put(l, "aveu", "Aveu", vow, true, "La première carte que chaque héros joue sur lui à chaque tour donne " + vow + " Armure à ce héros. Il baisse de " + Catalog.Balance.AveuDecay + " par tour.");
            if (pawn > 0) Put(l, "gage", "Gage", pawn, true, "Dès qu'il lui reste " + pawn + " PV ou moins, il est saisi : il tombe.");
            if (f.ExposedBy >= 0) Put(l, "expose", "Tenu", 0, true, "Ce tour, il subit le double des dégâts des autres joueurs que " + Hero(f.ExposedBy).Name + ".");
            if (f.KnifeBy >= 0) Put(l, "couteau", "Couteau planté", f.Knife, true, "Chaque carte que joue " + Hero(f.KnifeBy).Name + " lui inflige " + f.Knife + " dégâts. S'il tombe, le couteau revient dans sa main.");
            if (f.RelayBy >= 0) Put(l, "relais", "Relais", 0, true, "La prochaine Attaque d'un autre joueur que " + Hero(f.RelayBy).Name + " sur lui est jouée deux fois.");
            if (f.Sap > 0) Put(l, "sape", "Sapé", f.Sap, true, "Chacun de ses coups fait " + f.Sap + " dégât" + (f.Sap > 1 ? "s" : "") + " de moins.");
            if (f.PreyOf >= 0 && Hero(f.PreyOf) != null && Hero(f.PreyOf).Alive)
            {
                HeroUnit dog = Hero(f.PreyOf);
                int own = B.PreyBonus + dog.Power(PassiveKind.PreyMore), shared = dog.Power(PassiveKind.PreyShare);
                Put(l, "proie", "Proie", own, true, "La Proie de " + dog.Name + " : ses coups et ses morsures lui font +" + own + (shared > 0 ? ", ceux de ses alliés +" + shared : "") + ". Quand elle tombe, il pioche 1 carte et gagne 1 énergie.");
            }
            if (f.Force > 0) Put(l, "force", "Force", f.Force, false, "Chacun de ses coups fait +" + f.Force + " dégât" + (f.Force > 1 ? "s" : "") + ".");
            HostStatuses(f, l);
            return l;
        }

        /// Tout ce qu'un héros porte en ce moment, les malus d'abord.
        public List<StatusView> StatusesOf(HeroUnit h)
        {
            var l = new List<StatusView>();
            HostStatuses(h, l);
            DuelStatuses(h, l);
            if (h.EvilEyeRound == Round && !Over) Put(l, "mauvais_oeil", "L'Œil qui frappe", B.EvilEyePercent, true, "Ce tour-ci, " + (B.EvilEyePercent == 100 ? "les coups qu'il reçoit font double dégâts" : "les coups qu'il reçoit font " + B.EvilEyePercent + " % de dégâts en plus") + ". Quelqu'un, à la table, l'a voulu.");
            if (h.Cell) Put(l, "enferme", "En prison", 0, true, PrisonHelp);
            if (h.CatRound == Round && !Over) Put(l, "neuf_vies", "Sur ses pattes", 0, false, "Il vient de retomber sur ses pattes : aucun coup d'ange ne l'atteint avant le prochain tour.");
            if (h.Jailed > 0) Put(l, "enferme", "Enfermé", h.Jailed, true, "Il ne joue aucune carte et ne reçoit aucun coup, encore " + h.Jailed + " tour" + (h.Jailed > 1 ? "s" : "") + " si personne ne le libère.");
            if (h.Belly > 0) Put(l, "ventre", "Ventre", h.Belly, false, "Bouchées avalées depuis le début de la partie (" + B.BellyMax + " au plus). Crochet et Le Boa frappent plus fort avec lui.");
            if (h.DejaVu > 0) Put(l, "deja_vu", "Déjà-vu", h.DejaVu, false, "Chaque tour, sa première carte est jouée deux fois, et le premier coup d'ange reçu aussi. Encore " + h.DejaVu + " combat" + (h.DejaVu > 1 ? "s" : "") + ", celui-ci compris.");
            if (h.LostArm) Put(l, "bras_droit", "Un bras en moins", 0, true, "Il n'a aucune énergie un tour sur deux (les tours pairs), jusqu'à la Repousse.");
            if (h.Sealed) Put(l, "scelle", "Derrière la Porte", 0, true, "Ce tour, ses alliés ne peuvent rien jouer sur lui.");
            if (h.Isolated) Put(l, "isole", "Isolé", 0, true, "Au prochain tour, il sera séparé de ses alliés.");
            if (h.EnergyNext < 0) Put(l, "energie", "Engourdi", -h.EnergyNext, true, "Il aura " + -h.EnergyNext + " énergie de moins au prochain tour.");
            if (h.DrawNext < 0) Put(l, "pioche", "Main courte", -h.DrawNext, true, "Il piochera " + -h.DrawNext + " carte" + (h.DrawNext < -1 ? "s" : "") + " de moins au prochain tour.");
            int sky = DuelForce(h), force = h.Force + h.TempForce + sky;
            if (force > 0) Put(l, "force", "Force", force, false, "Chacune de ses attaques fait +" + force + " dégât" + (force > 1 ? "s" : "") + (h.TempForce > 0 ? " (dont " + h.TempForce + " pour ce tour seulement)" : "") + (sky > 0 ? " (dont " + sky + " : le Ciel s'impatiente)" : "") + ".");
            // La Forge du Crapaud, en chiffre sous sa carte (question de Loïc du 9 décembre : « que le joueur sache »)
            if (h.Has(PassiveKind.ForgeArmor)) Put(l, "cuirasse", "Cuirasse", CuirasseArmor(h), false, "À la fin de son tour, il gagne " + CuirasseArmor(h) + " Armure (" + (B.CuirassePercent == 100 ? "autant que sa Forge" : B.CuirassePercent == 50 ? "la moitié de sa Forge" : B.CuirassePercent + " % de sa Forge") + ").");
            if (h.Forge > 0) Put(l, "forge", "Forge", h.Forge, false, "L'Épée fait " + h.Forge + " dégât" + (h.Forge > 1 ? "s" : "") + " de plus pour ce combat (déjà compté sur la carte)." + (B.ForgeMax > 0 ? (h.Forge >= B.ForgeMax ? " Forge maximale : elle ne monte plus." : " La Forge ne dépasse pas " + B.ForgeMax + ".") : ""));
            if (h.Slip > 0) Put(l, "glissant", "Glissant", h.Slip, false, h.Slip > 1 ? "Les " + h.Slip + " prochains coups d'ange sur lui passent à côté." : "Le prochain coup d'ange sur lui passe à côté.");
            if (h.Sheep) Put(l, "mouton", "Mouton", 0, false, "Le prochain coup d'ange sur lui sera pour un mouton. Il dit que c'est prévu.");
            if (h.Bubbles.Count > 0)
            {
                int dmg = h.Bubbles.Where(b => b.Kind != 1).Sum(b => b.Amount), arm = h.Bubbles.Where(b => b.Kind == 1).Sum(b => b.Amount);
                Put(l, "bulles", "Bulles", h.Bubbles.Count, false, h.Bubbles.Count + " bulle" + (h.Bubbles.Count > 1 ? "s" : "") + " en l'air : au début de son prochain tour, "
                    + (dmg > 0 ? dmg + " dégâts aux anges" : "") + (dmg > 0 && arm > 0 ? " et " : "") + (arm > 0 ? arm + " Armure" : "") + (h.Has(PassiveKind.BubbleTwice) ? ", deux fois." : "."));
            }
            if (h.Has(PassiveKind.AllyBite) || h.Fang > 0)
                Put(l, "croc", "Croc", FangOf(h), false, "Chacune de ses morsures fait " + FangOf(h) + " dégâts" + (B.FangMax > 0 && h.Fang >= B.FangMax ? " (son maximum)" : "") + (h.Has(PassiveKind.BiteTwice) ? ", et il mord deux fois" : "") + (h.Has(PassiveKind.BiteAll) ? ", sur tous les anges" : "") + ". Il mord la cible de "
                    + (h.Has(PassiveKind.BiteEvery) ? "chaque Attaque de ses alliés." : "la première Attaque de chaque allié à chaque tour."));
            int thorns = h.Thorns + h.TempThorns;
            if (thorns > 0) Put(l, "epines", "Piquants", thorns, false, "Celui qui le frappe subit " + thorns + " dégât" + (thorns > 1 ? "s" : "") + (h.TempThorns > 0 && h.Thorns == 0 ? ", ce tour." : "."));
            if (h.Taunt) Put(l, "provocation", "Provocation", 0, false, "Ce tour, il encaisse les coups des anges à la place de l'allié qu'il protège.");
            if (h.GuardedBy >= 0 && h.GuardedBy != h.Id && Hero(h.GuardedBy) != null) Put(l, "protege", "Protégé", 0, false, "Ce tour, " + Hero(h.GuardedBy).Name + " encaisse les coups à sa place.");
            if (h.HeldBy >= 0 && h.HeldBy != h.Id && Hero(h.HeldBy) != null) Put(l, "main_tenue", "Main tenue", 0, false, "Ce tour, le coup qui le ferait tomber va à " + Hero(h.HeldBy).Name + ".");
            if (h.BurnOnHit > 0) Put(l, "brulure_coups", "Coups brûlants", h.BurnOnHit, false, "Ce tour, chacune de ses attaques pose " + h.BurnOnHit + " Brûlure" + (h.BurnOnHit > 1 ? "s" : "") + ".");
            if (h.EchoNext > 0) Put(l, "bis", "Bis", h.EchoNext, false, h.EchoNext > 1 ? "Ses " + h.EchoNext + " prochaines cartes sont jouées deux fois." : "Sa prochaine carte est jouée deux fois.");
            // le chiffre : ses cartes jouées en Ombre, qui font l'Armure de toute la table à son retour en Lumière (la carte qui l'y ramène compte aussi)
            if (h.Shadow) Put(l, "ombre", "En Ombre", h.ShadowPlays, false, "Il frappe bien plus fort : Attaques doublées, Armure et soins changés en gros dégâts. Mais c'est l'Ombre qui désigne l'ange, au hasard."
                + (h.ShadowPlays > 0 ? " Quand il reviendra en Lumière, chaque héros gagnera " + B.DawnArmorPerCard + " Armure par carte jouée en Ombre (" + h.ShadowPlays + " pour l'instant)." : ""));
            if (h.EnergyNext > 0) Put(l, "energie", "Élan", h.EnergyNext, false, "Il aura " + h.EnergyNext + " énergie de plus au prochain tour.");
            if (h.DrawNext > 0) Put(l, "pioche", "Main pleine", h.DrawNext, false, "Il piochera " + h.DrawNext + " carte" + (h.DrawNext > 1 ? "s" : "") + " de plus au prochain tour.");
            if (h.KeptArmor > 0) Put(l, "armure_gardee", "Armure gardée", h.KeptArmor, false, h.KeptArmor + " Armure gardée du tour d'avant (" + h.KeptArmorBy + ").");
            return l;
        }
    }
}
