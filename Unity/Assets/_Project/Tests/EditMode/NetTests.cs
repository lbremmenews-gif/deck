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
    }
}
