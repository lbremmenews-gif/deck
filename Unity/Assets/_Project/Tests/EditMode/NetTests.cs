using System.Linq;
using Deck.Authority;
using Deck.Net;
using NUnit.Framework;

namespace Deck.Tests
{
    public class NetTests
    {
        [Test]
        public void ViewSurvivesCompressionUnchanged()
        {
            var auth = GameAuthority.NewPrototype(11, GameAuthority.ClassIds, 1);
            auth.Start();
            PlayerView v = auth.ViewFor(1);
            byte[] packed = NetCodec.Pack(v);
            PlayerView back = NetCodec.Unpack<PlayerView>(packed);
            Assert.AreEqual(UnityEngine.JsonUtility.ToJson(v), UnityEngine.JsonUtility.ToJson(back));
            Assert.Less(packed.Length, 16000, "Une vue compressée doit rester petite pour une RPC.");
        }

        [Test]
        public void LobbyStartsOnceEveryPlayerHasPickedAClass()
        {
            // Depuis le 8 décembre un joueur seul peut lancer la table : les sièges vides sont tenus par des robots (LobbyState.MinPlayers = 1).
            var lobby = new LobbyState();
            Assert.IsFalse(lobby.CanStart, "Une table vide ne part pas.");
            lobby.seats.Add(new LobbySeat { seat = 0, clientId = 0, classId = "hibou" });
            Assert.IsTrue(lobby.CanStart, "Un joueur seul suffit : les robots tiennent les autres sièges.");
            lobby.seats.Add(new LobbySeat { seat = 1, clientId = 5 });
            Assert.IsFalse(lobby.CanStart, "Chacun doit avoir choisi sa classe.");
            Assert.IsTrue(lobby.ClassTaken("hibou", 5));
            Assert.IsFalse(lobby.ClassTaken("hibou", 0));
            lobby.seats[1].classId = "serpent";
            Assert.IsTrue(lobby.CanStart);
            Assert.IsFalse(UnityEngine.JsonUtility.ToJson(lobby).Contains("traitor"), "Le salon ne parle jamais du traître.");
            lobby.started = true;
            Assert.IsFalse(lobby.CanStart);
        }

        [Test]
        public void TheTableReopensAfterAGameAndWaitsForEveryone()
        {
            var lobby = new LobbyState { started = true };
            lobby.seats.Add(new LobbySeat { seat = 0, clientId = 0, name = "Loïc", classId = "hibou", ready = true });
            lobby.seats.Add(new LobbySeat { seat = 1, clientId = 5, name = "Hiro", classId = "rat", ready = true });
            lobby.seats.Add(new LobbySeat { seat = 2, clientId = 7, name = "Marie", classId = "serpent", ready = true, connected = false });
            lobby.Reopen();
            Assert.IsFalse(lobby.started);
            Assert.AreEqual(2, lobby.seats.Count, "Le siège d'un joueur parti pendant la partie est libre.");
            Assert.IsTrue(lobby.seats.All(s => s.away && !s.ready && s.classId == ""), "Chacun rechoisit son héros, une fois revenu.");
            lobby.ComeBack(5);
            Assert.AreEqual("Hiro t'attend à la table.", lobby.BackNote(0));
            Assert.AreEqual("", lobby.BackNote(5), "Celui qui est revenu ne s'attend pas lui-même.");
            lobby.seats[1].classId = "rat"; lobby.seats[1].ready = true;
            Assert.IsFalse(lobby.AllReady, "La partie suivante ne part pas sans celui qui lit encore la fin.");
            Assert.IsTrue(lobby.Remove(lobby.seats[0]), "On n'attendait que lui.");
            Assert.IsFalse(lobby.seats[0].ready, "Les autres redisent « prêt ».");
        }
    }
}
