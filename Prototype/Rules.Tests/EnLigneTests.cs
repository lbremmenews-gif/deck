using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Ce que l'hôte envoie aux autres joueurs passe par la JsonUtility d'Unity (Net/NetCodec.cs), qui laisse tomber sans rien dire ce qu'elle
    /// ne sait pas écrire : une classe sans [Serializable], une propriété, un dictionnaire, une liste de listes, un champ en lecture seule.
    /// En partie seule, rien ne passe par là : un champ perdu ne se verrait que chez l'invité d'une partie en ligne.
    public class EnLigneTests
    {
        private static readonly Type[] Simple =
        {
            typeof(bool), typeof(byte), typeof(sbyte), typeof(short), typeof(ushort), typeof(int), typeof(uint), typeof(long), typeof(ulong), typeof(float),
            typeof(double), typeof(char), typeof(string),
        };

        /// Tout ce que la JsonUtility perdrait en écrivant ce type, champ par champ.
        private static void Lost(Type t, string path, int depth, HashSet<Type> seen, List<string> lost)
        {
            if (!seen.Add(t)) return;
            if (depth > 9) lost.Add(path + " : trop profond (Unity s'arrête à dix étages)");
            if (!t.IsDefined(typeof(SerializableAttribute), false)) lost.Add(path + " : " + t.Name + " n'a pas [Serializable]");
            if (t.IsAbstract || (t.IsClass && t.GetConstructor(Type.EmptyTypes) == null)) lost.Add(path + " : " + t.Name + " ne peut pas être recréé à l'arrivée");
            const BindingFlags own = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (PropertyInfo p in t.GetProperties(own).Where(p => p.CanWrite)) lost.Add(path + "." + p.Name + " : une propriété ne voyage pas");
            foreach (FieldInfo f in t.GetFields(own).Where(f => !f.Name.StartsWith("<")))
            {
                string at = path + "." + f.Name;
                if (!f.IsPublic || f.IsNotSerialized) { lost.Add(at + " : un champ caché ne voyage pas"); continue; }
                if (f.IsInitOnly) { lost.Add(at + " : un champ en lecture seule ne voyage pas"); continue; }
                Type of = f.FieldType;
                if (of.IsArray) { if (of.GetArrayRank() != 1) { lost.Add(at + " : un tableau à deux dimensions ne voyage pas"); continue; } of = of.GetElementType(); }
                else if (of.IsGenericType && of.GetGenericTypeDefinition() == typeof(List<>)) of = of.GetGenericArguments()[0];
                if (of.IsEnum || Simple.Contains(of)) continue;
                if (of.IsArray || of.IsGenericType || of == typeof(object) || of.IsInterface) { lost.Add(at + " : " + f.FieldType + " ne voyage pas"); continue; }
                Lost(of, at, depth + 1, seen, lost);
            }
        }

        [Theory]
        [InlineData(typeof(FlowView))]
        [InlineData(typeof(LiveV))]
        [InlineData(typeof(LiveInput))]
        public void Rien_ne_se_perd_en_route(Type sent)
        {
            var lost = new List<string>();
            Lost(sent, sent.Name, 0, new HashSet<Type>(), lost);
            Assert.True(lost.Count == 0, string.Join("\n", lost));
        }

        private static readonly JsonSerializerOptions Fields = new JsonSerializerOptions { IncludeFields = true };   // comme la JsonUtility ; refuse les nombres impossibles

        /// La scène de chaque mini-jeu part quinze fois par seconde vers chaque invité : elle arrive entière, et elle tient dans un seul paquet du réseau.
        [Theory]
        [MemberData(nameof(MiniJeuxTests.All), MemberType = typeof(MiniJeuxTests))]
        public void La_scene_d_un_mini_jeu_arrive_entiere_et_reste_legere(string id)
        {
            string Write(object o) => JsonSerializer.Serialize(o, o.GetType(), Fields);
            int most = 0, before = 0;
            for (ulong seed = 1; seed <= 3; seed++)
            {
                LiveGame g = LiveGame.Make(id, 4, (int)seed % 4, seed, 1, new[] { "Rondoudou", "Marguerite", "Le Hibou", "Serpentine" });
                var bots = new[] { 0, 1, 2, 3 };
                for (int k = 0; !g.Closed && k < 6000; k++)
                {
                    g.Step(1f / 30f, bots);
                    if (k % 2 != 0) continue;
                    string whole = Write(g.ViewFor(k / 2 % 4)), sent = LiveWire.Trim(whole, Write);
                    Assert.Equal(whole, Write(JsonSerializer.Deserialize<LiveV>(sent, Fields)));
                    if (k % 20 != 0) continue;
                    most = Math.Max(most, Zipped(sent)); before = Math.Max(before, Zipped(whole));
                }
                Assert.True(g.Closed, id + " ne finit pas");
            }
            Assert.True(most < 1000 && most < before * 0.6f, id + " : " + most + " octets au plus (" + before + " avec les blocs vides)");
        }

        private static int Zipped(string text)
        {
            byte[] raw = System.Text.Encoding.UTF8.GetBytes(text);
            using var pack = new MemoryStream();
            using (var gz = new GZipStream(pack, CompressionLevel.Fastest, true)) gz.Write(raw, 0, raw.Length);
            return (int)pack.Length;
        }
    }
}
