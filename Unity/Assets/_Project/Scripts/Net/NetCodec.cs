using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;

namespace Deck.Net
{
    /// <summary>Objets sérialisables (JsonUtility) compressés pour passer dans une RPC.</summary>
    public static class NetCodec
    {
        public static byte[] Pack(object value)
        {
            byte[] raw = Encoding.UTF8.GetBytes(JsonUtility.ToJson(value));
            using var output = new MemoryStream();
            using (var gz = new GZipStream(output, System.IO.Compression.CompressionLevel.Fastest, true)) gz.Write(raw, 0, raw.Length);
            return output.ToArray();
        }

        public static T Unpack<T>(byte[] data)
        {
            using var input = new MemoryStream(data);
            using var gz = new GZipStream(input, CompressionMode.Decompress);
            using var reader = new StreamReader(gz, Encoding.UTF8);
            return JsonUtility.FromJson<T>(reader.ReadToEnd());
        }
    }
}
