using System.Collections.Generic;
using System.Linq;
using Deck.Authority;
using Deck.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Deck.Tests
{
    /// <summary>
    /// Ce qui sort de l'hôte vers un joueur : jamais l'identité du traître, ses objectifs, ses pouvoirs,
    /// ni la main, le deck ou les choix secrets des autres ; jamais un événement réservé à l'hôte.
    /// Des parties complètes sont jouées par des robots qui ne voient que leur vue.
    /// </summary>
    public class AuthorityTests
    {
        private static readonly string[] Classes = GameAuthority.ClassIds;

        private sealed class Harness
        {
            public readonly GameAuthority Authority;
            public readonly List<Result> Raw = new List<Result>();
            public Harness(ulong seed, int players, int traitor)
            {
                Authority = GameAuthority.NewPrototype(seed, Classes.Take(players).ToList(), traitor);
                Authority.RawResult += r => Raw.Add(r);
            }
        }

        private static IEnumerable<ulong> Seeds => Enumerable.Range(1, 12).Select(i => (ulong)i);

        [Test]
        public void FullGamesArePlayableFromViewsAlone()
        {
            int finished = 0;
            foreach (ulong seed in Seeds)
            {
                var h = new Harness(seed, 4, (int)(seed % 4));
                Assert.IsTrue(h.Authority.Start().Ok);
                PlayToEnd(h, seed, (update, raw, wasOver) => { });
                if (h.Authority.Game.Run.Over) finished++;
            }
            Assert.AreEqual(Seeds.Count(), finished, "Toutes les parties doivent aller jusqu'au bout avec les seules vues.");
        }

        [Test]
        public void SecretsNeverLeakToOtherPlayers()
        {
            foreach (int players in new[] { 2, 3, 4 })
            foreach (ulong seed in Seeds)
            {
                int traitor = (int)(seed % (ulong)players);
                var h = new Harness(seed, players, traitor);
                AuthorityUpdate start = h.Authority.Start();
                CheckUpdate(h, start, h.Raw.Last(), false);
                CheckViews(h);
                PlayToEnd(h, seed, (update, raw, wasOver) =>
                {
                    CheckUpdate(h, update, raw, wasOver);
                    if (!h.Authority.Game.Run.Over) CheckViews(h);
                });
            }
        }

        [Test]
        public void TraitorSeesOwnRoleAndPowers()
        {
            var h = new Harness(3, 4, 2);
            AuthorityUpdate start = h.Authority.Start();
            Assert.IsTrue(start.EventsFor[2].Any(l => l.text.Contains("Tu es le traître")));
            Assert.IsTrue(start.EventsFor[2].Any(l => l.text.StartsWith("Objectif secret")));
            PlayerView v = h.Authority.ViewFor(2);
            Assert.IsTrue(v.isTraitor);
            Assert.AreEqual(4, v.powers.Count);
            Assert.Greater(v.traitorCharges, 0);
            foreach (int p in new[] { 0, 1, 3 })
            {
                Assert.IsFalse(start.EventsFor[p].Any(l => l.text.Contains("Tu es le traître") || l.text.StartsWith("Objectif")));
                Assert.IsTrue(start.EventsFor[p].Any(l => l.text.Contains("Tu es loyal")));
            }
        }

        [Test]
        public void RefusedIntentChangesNothingAndSaysWhy()
        {
            var h = new Harness(5, 4, 0);
            h.Authority.Start();
            AuthorityUpdate u = h.Authority.Submit(PlayerIntent.Of(1, IntentKind.UsePower, 0, 0, 0));
            Assert.IsFalse(u.Ok);
            Assert.IsFalse(string.IsNullOrEmpty(u.Error));
            Assert.IsTrue(u.EventsFor.Values.All(l => l.Count == 0));
            Assert.IsFalse(h.Authority.Submit(PlayerIntent.Of(9, IntentKind.EndTurn)).Ok);
        }

        // ------------------------------------------------------------------

        private static void PlayToEnd(Harness h, ulong seed, System.Action<AuthorityUpdate, Result, bool> after)
        {
            var bots = h.Authority.Players.ToDictionary(p => p, p => new ViewBot((int)seed * 31 + p));
            int guard = 0;
            while (!h.Authority.Game.Run.Over && guard++ < 20000)
            {
                bool acted = false;
                foreach (int p in h.Authority.Players)
                {
                    if (h.Authority.Game.Run.Over) break;
                    PlayerIntent intent = bots[p].Next(h.Authority.ViewFor(p));
                    if (intent == null) continue;
                    int before = h.Raw.Count;
                    AuthorityUpdate u = h.Authority.Submit(intent);
                    Assert.AreEqual(before + 1, h.Raw.Count);
                    if (!u.Ok && intent.Kind == IntentKind.PlayCard)
                        u = h.Authority.Submit(PlayerIntent.Of(p, IntentKind.EndTurn));
                    if (!u.Ok && intent.Kind == IntentKind.UsePower) continue;
                    Assert.IsTrue(u.Ok, "Intention refusée (" + intent.Kind + ") : " + u.Error);
                    after(u, h.Raw.Last(), h.Authority.Game.Run.Over);
                    acted = true;
                }
                Assert.IsTrue(acted || h.Authority.Game.Run.Over, "Partie bloquée en phase " + h.Authority.Game.Run.Phase);
            }
            Assert.IsTrue(h.Authority.Game.Run.Over, "La partie n'est pas allée au bout.");
        }

        private static void CheckUpdate(Harness h, AuthorityUpdate update, Result raw, bool endOfGame)
        {
            var hostOnly = new HashSet<string>(raw.Events.Where(e => e.Visibility == Visibility.HostOnly).Select(e => e.ToString()));
            foreach (int p in h.Authority.Players)
            {
                var allowed = raw.Events
                    .Where(e => e.Visibility == Visibility.Public || (e.Visibility == Visibility.Private && e.ForPlayer == p))
                    .Select(e => e.ToString()).ToList();
                foreach (EventLine line in update.EventsFor[p])
                {
                    Assert.IsFalse(hostOnly.Contains(line.text) && !allowed.Contains(line.text), "Événement réservé à l'hôte envoyé au joueur " + p + " : " + line.text);
                    Assert.IsTrue(allowed.Remove(line.text), "Événement qui n'est pas pour le joueur " + p + " : " + line.text);
                }
                Assert.AreEqual(0, allowed.Count, "Événement visible manquant pour le joueur " + p);

                if (endOfGame || h.Authority.Game.IsTraitor(p)) continue;
                foreach (EventLine line in update.EventsFor[p])
                {
                    StringAssert.DoesNotContain("Tu es le traître", line.text);
                    StringAssert.DoesNotContain("Tu es le nouveau traître", line.text);
                    StringAssert.DoesNotStartWith("Objectif", line.text);
                    StringAssert.DoesNotContain("Le traître est", line.text);
                    StringAssert.DoesNotContain("Tu prépares", line.text);
                    StringAssert.DoesNotContain("par le traître", line.text);
                }
            }
        }

        private static void CheckViews(Harness h)
        {
            Game game = h.Authority.Game;
            foreach (int p in h.Authority.Players)
            {
                PlayerView v = h.Authority.ViewFor(p);
                string json = JsonUtility.ToJson(v);
                Assert.AreEqual(p, v.playerId);

                HeroState mine = game.Run.HeroOf(p);
                CollectionAssert.AreEqual(mine.Deck, v.deck.Select(d => d.cardId).ToList(), "La vue ne doit contenir que le deck du joueur.");
                if (game.Run.Phase == RunPhase.Combat)
                {
                    var myHand = game.Run.Combat.HeroOf(p).Hand.Select(c => c.Id).ToList();
                    CollectionAssert.AreEquivalent(myHand, v.hand.Select(c => c.instanceId).ToList(), "La vue ne doit contenir que la main du joueur.");
                }
                if (game.Run.Phase == RunPhase.Reward && game.Run.RewardOffers.TryGetValue(p, out var offer))
                    CollectionAssert.AreEqual(offer, v.rewardOffers.Select(o => o.cardId).ToList());

                if (game.IsTraitor(p)) continue;
                Assert.IsFalse(v.isTraitor);
                Assert.AreEqual(0, v.powers.Count);
                Assert.AreEqual(0, v.traitorCharges);
                Assert.IsFalse(v.canUsePower);
                Assert.IsFalse(v.campOptions.Any(o => o.index == (int)CampChoice.Souiller || o.index == (int)CampChoice.Etouffer));
                if (game.Run.CurrentEvent != null)
                    foreach (OptionView o in v.eventOptions) Assert.IsFalse(game.Run.CurrentEvent.Options[o.index].TraitorOnly);
                foreach (ObjectiveDef o in game.ActiveObjectives) StringAssert.DoesNotContain(o.Text, json);
                foreach (int other in h.Authority.Players.Where(o => o != p))
                {
                    HeroState theirs = game.Run.HeroOf(other);
                    foreach (string card in theirs.Deck.Except(mine.Deck))
                        Assert.IsFalse(v.deck.Any(d => d.cardId == card), "Deck d'un autre joueur visible.");
                }
            }
        }
    }
}
