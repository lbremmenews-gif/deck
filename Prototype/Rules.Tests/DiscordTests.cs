using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Le bouton « Rejoindre le Discord » (Loïc, 25 décembre) : UI/DiscordLink.cs.
    public class DiscordTests
    {
        /// Le serveur a deux invitations : la publique, et celle des testeurs, privée, qui donne un rôle à qui l'ouvre.
        /// Le jeu part chez tout le monde : il ne connaît que la publique, et elle n'est écrite qu'à un seul endroit.
        [Fact]
        public void Le_jeu_ne_connait_que_l_invitation_publique()
        {
            const string scripts = "Unity/Assets/_Project/Scripts";
            var root = new DirectoryInfo(AppContext.BaseDirectory);
            while (root != null && !Directory.Exists(Path.Combine(root.FullName, scripts))) root = root.Parent;
            Assert.NotNull(root);
            var links = Directory.GetFiles(Path.Combine(root.FullName, scripts), "*.cs", SearchOption.AllDirectories)
                .SelectMany(f => Regex.Matches(File.ReadAllText(f), @"discord(?:app)?\.(?:gg|com/invite)/[\w-]+", RegexOptions.IgnoreCase).Select(m => Path.GetFileName(f) + " : " + m.Value));
            Assert.Equal(new[] { "DiscordLink.cs : discord.gg/myTv5FXJMW" }, links);
        }
    }
}
