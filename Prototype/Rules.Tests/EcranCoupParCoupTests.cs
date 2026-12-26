using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Deck.Rules.Tests;
using Xunit;

namespace Deck.FlowTests
{
    /// Retour de Loïc du 23 décembre : « il y a une genre de latence aussi sur les dommages […] des fois l'armure part d'un coup ».
    /// L'écran fait descendre la vie et l'Armure ligne par ligne, à l'impact (CombatScreen.LandHit). Il faut donc que les lignes disent
    /// tout : en les additionnant, on doit retrouver la vie et l'Armure de chacun. Ce qui change sans ligne n'apparaît qu'après le dernier coup.
    public class EcranCoupParCoupTests
    {
        [Fact]
        public void Les_lignes_d_un_combat_disent_chaque_changement_de_vie_et_d_Armure()
        {
            int steps = 0, moves = 0, blockedHits = 0, foeArmorDrops = 0;
            var wrong = new List<string>();
            for (ulong seed = 1; seed <= 12; seed++)
            {
                ArcanaGame g = GridFlowTests.NewGame(seed, softBlows: true);
                g.Drain();
                ArcanaCombat last = null;
                var before = new Dictionary<int, (int hp, int armor)>();
                GridFlowTests.Play(g, seed, null, x =>
                {
                    List<FlowEvent> lines = x.Drain();
                    ArcanaCombat k = x.Phase == FlowPhase.Combat && x.Duel == null ? x.Combat : null;
                    // « Vases communicants » échange les PV de deux héros : ce n'est pas un coup, les deux vies changent ensemble
                    if (k != null && k == last && !lines.Any(l => l.vfx == "vases"))
                    {
                        steps++;
                        blockedHits += lines.Count(l => l.kind == "Damaged" && l.blocked > 0);
                        foeArmorDrops += lines.Count(l => l.kind == "ArmorLost" && k.Foe(l.target) != null);
                        foreach (Fighter u in k.Heroes.Cast<Fighter>().Concat(k.Foes))
                        {
                            if (!before.TryGetValue(u.Id, out var b) || !u.Alive || b.hp <= 0) continue;
                            int hp = b.hp, armor = b.armor;
                            foreach (FlowEvent l in lines)
                            {
                                if (l.kind == "Cursed" && l.vfx == "vol_armure" && l.actor == u.Id && l.target >= 0) armor += l.amount;
                                if (l.target != u.Id) continue;
                                if (l.kind == "Damaged") { hp -= l.amount; armor -= l.blocked; }
                                else if (l.kind == "Voice" && l.vfx == "voix_murmure") armor += l.amount;
                                else if (l.kind == "Healed") hp += l.amount;
                                else if (l.kind == "Revived" && l.vfx == "neuf_vies") hp = l.amount;   // il retombe sur ses pattes : la barre repart de là, quel que soit le coup
                                else if (l.kind == "ArmorGained") armor += l.amount;
                                else if (l.kind == "ArmorLost") armor -= l.amount;
                            }
                            moves++;
                            if (hp != u.Hp || armor != u.Armor)
                                wrong.Add("partie " + seed + ", " + u.Name + " : " + b.hp + "/" + b.armor + " -> lignes " + hp + "/" + armor + ", règles " + u.Hp + "/" + u.Armor
                                    + " · " + string.Join(" ; ", lines.Where(l => l.target == u.Id || l.actor == u.Id).Select(l => l.kind + " " + l.amount + "(" + l.blocked + ") " + l.vfx + " " + l.card)));
                        }
                    }
                    last = k;
                    before.Clear();
                    if (k != null) foreach (Fighter u in k.Heroes.Cast<Fighter>().Concat(k.Foes)) before[u.Id] = (u.Hp, u.Armor);
                });
            }
            Assert.True(steps > 500 && blockedHits > 50 && foeArmorDrops > 5, "trop peu de coups pour juger : " + steps + ", " + blockedHits + ", " + foeArmorDrops);
            Assert.True(wrong.Count == 0, wrong.Count + " sur " + moves + " :\n" + string.Join("\n", wrong.Take(20)));
        }
    }
}
