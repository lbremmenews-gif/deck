using System.IO;
using System.IO.Compression;
using System.Text;
using Deck.Rules.Flow;
using UnityEngine;

namespace Deck.Net
{
    /// <summary>Objets sérialisables (JsonUtility) compressés pour passer dans une RPC.</summary>
    public static class NetCodec
    {
        public static byte[] Pack(object value) => Zip(JsonUtility.ToJson(value));

        public static T Unpack<T>(byte[] data) => JsonUtility.FromJson<T>(Unzip(data));

        /// <summary>La scène d'un mini-jeu, sans les blocs vides des autres jeux (LiveWire) : quinze par seconde et par invité, elle doit rester légère.</summary>
        public static byte[] PackLive(LiveV scene) => Zip(LiveWire.Trim(JsonUtility.ToJson(scene), JsonUtility.ToJson));

        /// <summary>Un champ absent du texte reste tel qu'il était (FromJsonOverwrite) : on part d'une scène neuve.</summary>
        public static LiveV UnpackLive(byte[] data)
        {
            var scene = new LiveV();
            JsonUtility.FromJsonOverwrite(Unzip(data), scene);
            return scene;
        }

        private static byte[] Zip(string text)
        {
            byte[] raw = Encoding.UTF8.GetBytes(text);
            using var output = new MemoryStream();
            using (var gz = new GZipStream(output, System.IO.Compression.CompressionLevel.Fastest, true)) gz.Write(raw, 0, raw.Length);
            return output.ToArray();
        }

        private static string Unzip(byte[] data)
        {
            using var input = new MemoryStream(data);
            using var gz = new GZipStream(input, CompressionMode.Decompress);
            using var reader = new StreamReader(gz, Encoding.UTF8);
            return reader.ReadToEnd();
        }
    }
}
