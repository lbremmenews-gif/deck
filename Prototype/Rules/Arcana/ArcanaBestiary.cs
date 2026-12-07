using System.Collections.Generic;
using System.Linq;

namespace Deck.Rules.Arcana
{
    /// Le bestiaire : tous les anges et toutes les rencontres. (Le fil des monstres travaille ici ; les cartes sont dans ArcanaContent.cs.)
    public static partial class ArcanaContent
    {
        private static void Angels(ArcanaCatalog c)
        {
            c.Add(new Foe { Id = "rongeur", Name = "Chérubin Affamé", Hp = 115, Text = "Un visage d'enfant, trop de dents.",
                Pattern = { M(MoveOp.Attack, 14), M(MoveOp.Attack, 8, 2), M(MoveOp.Armor, 20) } });
            c.Add(new Foe { Id = "hurleur", Name = "Le Clairon", Hp = 155, Text = "Un ange dont la tête est une trompette.",
                Pattern = { M(MoveOp.AttackAll, 8), M(MoveOp.Attack, 21), M(MoveOp.Strengthen, 3) } });
            c.Add(new Foe { Id = "larve", Name = "Choriste", Hp = 85, Text = "Chante, et les plaies des anges se referment.",
                Pattern = { M(MoveOp.Attack, 11), M(MoveOp.HealAllies, 20), M(MoveOp.Attack, 13) } });
            c.Add(new Foe { Id = "gomme", Name = "Le Greffier", Hp = 145, Text = "Raye des noms dans le Livre de Vie.",
                Pattern = { M(MoveOp.Attack, 14), M(MoveOp.Attack, 18), M(MoveOp.Purge) } });
            c.Add(new Foe { Id = "ombre", Name = "Voix sans Bouche", Hp = 110, HiddenIntent = true, Text = "Un écho de Melchisédech. Fait exactement ce que ferait le possédé.",
                Pattern = { M(MoveOp.Shadow), M(MoveOp.Attack, 16), M(MoveOp.Shadow), M(MoveOp.Attack, 11, 2) } });
            c.Add(new Foe { Unstoppable = true, Id = "pendu", Name = "L'Ophanim", Hp = 540, Text = "Élite. Des roues dans des roues, couvertes d'yeux.",
                Pattern = { M(MoveOp.Attack, 29), M(MoveOp.JamAll, 1), M(MoveOp.AttackAll, 14), M(MoveOp.Armor, 50), M(MoveOp.Attack, 16, 2) } });
            c.Add(new Foe { Unstoppable = true, Id = "lune", Name = "Gabriel aux Mille Yeux", Hp = 900, Text = "Boss. L'annonciateur. Il vous a vus venir.",
                Pattern = { M(MoveOp.AttackAll, 14), M(MoveOp.Attack, 35), M(MoveOp.JamAll, 1), M(MoveOp.Attack, 16, 2), M(MoveOp.Strengthen, 3), M(MoveOp.AttackAll, 18) },
                EnrageBelowPercent = 40, EnragePattern = { M(MoveOp.AttackAll, 22), M(MoveOp.Attack, 45), M(MoveOp.Purge), M(MoveOp.Attack, 21, 2) } });
            c.Add(new Foe { Unstoppable = true, Id = "diable", Name = "Melchisédech", Hp = 1200, Text = "Boss final. Roi de Salem, prêtre sans père ni mère, sans commencement ni fin.",
                Pattern = { M(MoveOp.Attack, 38), M(MoveOp.JamAll, 1), M(MoveOp.AttackAll, 19), M(MoveOp.Shadow), M(MoveOp.Attack, 21, 2), M(MoveOp.Strengthen, 4) },
                EnrageBelowPercent = 35, EnragePattern = { M(MoveOp.AttackAll, 25), M(MoveOp.Attack, 50), M(MoveOp.Shadow), M(MoveOp.Attack, 25, 2) } });

            // ----- Les anges des chapitres II à VI -----
            c.Add(new Foe { Id = "delta", Name = "Le Delta", Hp = 100, Text = "Un triangle, un œil au milieu. Il vous regarde penser, et ça fatigue.",
                Pattern = { M(MoveOp.Numb, 1), M(MoveOp.Attack, 13), M(MoveOp.Armor, 16), M(MoveOp.Attack, 7, 2) } });
            c.Add(new Foe { Unstoppable = true, Id = "le_pendu", Name = "Le Pendu", Hp = 560, Text = "Élite. Pendu par un pied à un clou du ciel. Il a tout vu.",
                Pattern = { M(MoveOp.Stigma, 2), M(MoveOp.Attack, 31), M(MoveOp.Armor, 45), M(MoveOp.AttackAll, 15), M(MoveOp.Attack, 17, 2) } });
            c.Add(new Foe { Unstoppable = true, Id = "amoureux", Name = "L'Amoureux", Hp = 580, Text = "Élite. Il ne frappe que ceux qu'il préfère. Il vous préfère tous.",
                Pattern = { M(MoveOp.Attack, 17, 2), M(MoveOp.HealAllies, 45), M(MoveOp.AttackAll, 16), M(MoveOp.Numb, 1), M(MoveOp.Attack, 35) } });
            c.Add(new Foe { Unstoppable = true, Id = "papesse", Name = "La Papesse", Hp = 620, Text = "Élite. Elle tient le Livre de Vie ouvert à votre page.",
                Pattern = { M(MoveOp.Attack, 34), M(MoveOp.JamAll, 1), M(MoveOp.Purge), M(MoveOp.AttackAll, 17), M(MoveOp.Armor, 50), M(MoveOp.Stigma, 2) } });
            c.Add(new Foe { Unstoppable = true, Id = "tablee", Name = "La Tablée", Hp = 640, HiddenIntent = true, Text = "Élite. Les anciens possédés, assis, le couvert mis. Personne ne dit ce qu'il va faire.",
                Pattern = { M(MoveOp.Shadow), M(MoveOp.AttackAll, 17), M(MoveOp.Attack, 38), M(MoveOp.Shadow), M(MoveOp.Strengthen, 3), M(MoveOp.Attack, 19, 2) } });
            c.Add(new Foe { Unstoppable = true, Id = "la_lune", Name = "La Lune", Hp = 940, HiddenIntent = true, Text = "Boss. Elle ne montre jamais la même face. Seul le Hibou voit ce qu'elle prépare.",
                Pattern = { M(MoveOp.AttackAll, 14), M(MoveOp.Attack, 34), M(MoveOp.Numb, 1), M(MoveOp.Attack, 16, 2), M(MoveOp.Armor, 45), M(MoveOp.AttackAll, 18) },
                EnrageBelowPercent = 40, EnragePattern = { M(MoveOp.AttackAll, 21), M(MoveOp.Attack, 44), M(MoveOp.Dissonance), M(MoveOp.Attack, 21, 2) } });
            c.Add(new Foe { Unstoppable = true, Id = "vivant", Name = "Le Vivant", Hp = 900, Text = "Boss. Quatre faces, une épée de feu qui tourne. Il garde le Jardin fermé.",
                Pattern = { M(MoveOp.Attack, 16, 2), M(MoveOp.Strengthen, 2), M(MoveOp.AttackAll, 15), M(MoveOp.Attack, 36), M(MoveOp.Armor, 40), M(MoveOp.AttackAll, 10, 2) },
                EnrageBelowPercent = 35, EnragePattern = { M(MoveOp.AttackAll, 20), M(MoveOp.Attack, 21, 2), M(MoveOp.Armor, 30), M(MoveOp.Attack, 44) } });
            c.Add(new Foe { Unstoppable = true, Id = "seraphin", Name = "Le Séraphin", Hp = 1000, Text = "Boss. Six ailes : deux sur les yeux, deux sur les pieds, deux pour vous.",
                Pattern = { M(MoveOp.AttackAll, 7, 3), M(MoveOp.Armor, 60), M(MoveOp.Stigma, 2), M(MoveOp.Attack, 38), M(MoveOp.HealAllies, 50), M(MoveOp.AttackAll, 19) },
                EnrageBelowPercent = 35, EnragePattern = { M(MoveOp.AttackAll, 9, 3), M(MoveOp.Attack, 46), M(MoveOp.Stigma, 2), M(MoveOp.AttackAll, 24) } });
            c.Add(new Foe { Unstoppable = true, Id = "justice", Name = "La Justice", Hp = 940, Text = "Boss. L'Accusateur, à son pupitre : une balance, une épée, votre dossier.",
                Pattern = { M(MoveOp.Dissonance), M(MoveOp.Attack, 40), M(MoveOp.JamAll, 1), M(MoveOp.AttackAll, 19), M(MoveOp.Purge), M(MoveOp.Attack, 22, 2) },
                EnrageBelowPercent = 35, EnragePattern = { M(MoveOp.AttackAll, 24), M(MoveOp.Attack, 50), M(MoveOp.Dissonance), M(MoveOp.Attack, 25, 2) } });

            c.Add(new Encounter { Id = "marge", Name = "Le Parvis", Foes = { "rongeur", "rongeur", "larve" } });
            c.Add(new Encounter { Id = "choeur", Name = "Le Chœur", Foes = { "hurleur", "larve", "larve" } });
            c.Add(new Encounter { Id = "rature", Name = "Le Greffe", Foes = { "gomme", "rongeur", "hurleur" } });
            c.Add(new Encounter { Id = "soupcon", Name = "L'Écho", Foes = { "ombre", "rongeur", "rongeur" } });
            c.Add(new Encounter { Id = "pendu", Name = "L'Ophanim", Elite = true, Foes = { "pendu", "larve" } });
            c.Add(new Encounter { Id = "lune", Name = "Gabriel", Boss = true, Foes = { "lune", "ombre" } });
            c.Add(new Encounter { Id = "diable", Name = "Melchisédech", Boss = true, Foes = { "diable", "gomme" } });
            // ----- Les six chapitres : trois rencontres normales (a, b, c), un élite, un boss -----
            Ch(c, 1, "a", "Les Premiers Barreaux", "rongeur", "rongeur", "larve");
            Ch(c, 1, "b", "Les Guetteurs", "hurleur", "larve", "larve");
            Ch(c, 1, "c", "Les Blés", "rongeur", "hurleur", "rongeur");
            Ch(c, 1, "elite", "L'Ophanim", "pendu", "larve");
            Ch(c, 1, "boss", "Gabriel", "lune", "ombre");
            Ch(c, 2, "a", "Les Étoiles Tombées", "ombre", "larve", "delta");
            Ch(c, 2, "b", "Les Yeux du Plafond", "delta", "delta", "larve");
            Ch(c, 2, "c", "Le Chant du Dessus", "larve", "ombre", "larve");
            Ch(c, 2, "elite", "Le Pendu", "le_pendu", "delta");
            Ch(c, 2, "boss", "La Lune", "la_lune", "ombre");
            Ch(c, 3, "a", "Les Jardiniers", "rongeur", "rongeur", "rongeur");
            Ch(c, 3, "b", "La Taille", "rongeur", "larve", "larve");
            Ch(c, 3, "c", "Le Verger", "larve", "rongeur", "hurleur");
            Ch(c, 3, "elite", "L'Amoureux", "amoureux", "larve");
            Ch(c, 3, "boss", "Le Vivant", "vivant", "rongeur");
            Ch(c, 4, "a", "Les Sonneurs", "hurleur", "larve", "delta");
            Ch(c, 4, "b", "La Surface", "delta", "larve", "delta");
            Ch(c, 4, "c", "Les Reflets", "hurleur", "delta", "delta");
            Ch(c, 4, "elite", "La Vigie", "delta", "delta", "delta", "delta");
            Ch(c, 4, "boss", "Le Séraphin", "seraphin", "larve");
            Ch(c, 5, "a", "Le Greffe", "gomme", "ombre", "gomme");
            Ch(c, 5, "b", "Les Douze Portes", "gomme", "hurleur", "delta");
            Ch(c, 5, "c", "La Salle d'Attente", "ombre", "ombre", "gomme");
            Ch(c, 5, "elite", "La Papesse", "papesse", "gomme");
            Ch(c, 5, "boss", "La Justice", "justice", "gomme");
            Ch(c, 6, "a", "Les Échos de Salem", "ombre", "ombre", "ombre");
            Ch(c, 6, "b", "L'Antichambre", "ombre", "gomme", "delta");
            Ch(c, 6, "c", "Les Vêtements Vides", "ombre", "rongeur", "ombre");
            Ch(c, 6, "elite", "La Tablée", "tablee", "ombre");
            Ch(c, 6, "boss", "Melchisédech", "diable", "gomme");
        }
    }
}
