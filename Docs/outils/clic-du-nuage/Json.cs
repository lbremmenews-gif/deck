// La JsonUtility d'Unity, avec ses oublis : seuls voyagent les champs publics (ou [SerializeField]) des classes [Serializable] ; une propriété, un
// dictionnaire, une liste de listes, un champ en lecture seule se perdent sans un mot. L'essai en ligne montre donc ce que l'invité recevrait vraiment.
using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;

namespace UnityEngine
{
    public static class JsonUtility
    {
        public static string ToJson(object x) => ToJson(x, false);
        public static string ToJson(object x, bool prettyPrint)
        {
            if (x == null) return "";
            var s = new StringBuilder(512);
            Write(s, x.GetType(), x, 0);
            return s.ToString();
        }
        public static T FromJson<T>(string s) => (T)FromJson(s, typeof(T));
        public static object FromJson(string s, Type t)
        {
            if (string.IsNullOrEmpty(s)) return null;
            object o = Activator.CreateInstance(t, true);
            new Reader(s).Fill(t, o);
            return o;
        }
        /// <summary>Un champ absent du texte reste tel qu'il était.</summary>
        public static void FromJsonOverwrite(string s, object x) { if (!string.IsNullOrEmpty(s)) new Reader(s).Fill(x.GetType(), x); }

        private enum Kind { None, Text, Plain, Object, List, Array }

        private static Kind Of(Type t)
        {
            if (t == typeof(string)) return Kind.Text;
            if (t.IsEnum || t.IsPrimitive && t != typeof(IntPtr) && t != typeof(UIntPtr)) return Kind.Plain;
            if (t.IsArray) return t.GetArrayRank() == 1 ? Kind.Array : Kind.None;
            if (t.IsGenericType) return t.GetGenericTypeDefinition() == typeof(List<>) ? Kind.List : Kind.None;
            if (t.IsAbstract || t.IsInterface || t == typeof(object) || typeof(Delegate).IsAssignableFrom(t) || typeof(Object).IsAssignableFrom(t)) return Kind.None;
            return t.IsDefined(typeof(SerializableAttribute), false) || t.IsValueType && t.Namespace == "UnityEngine" ? Kind.Object : Kind.None;
        }

        private static Type Item(Type t) => t.IsArray ? t.GetElementType() : t.GetGenericArguments()[0];

        private static readonly ConcurrentDictionary<Type, FieldInfo[]> _fields = new ConcurrentDictionary<Type, FieldInfo[]>();
        private static FieldInfo[] Fields(Type type) => _fields.GetOrAdd(type, t =>
        {
            var line = new Stack<Type>();
            for (Type k = t; k != null && k != typeof(object) && k != typeof(ValueType); k = k.BaseType) line.Push(k);
            return line.SelectMany(k => k.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)).Where(f =>
            {
                if (f.IsInitOnly || f.IsNotSerialized || !f.IsPublic && f.GetCustomAttribute<SerializeField>() == null) return false;
                Kind k = Of(f.FieldType);
                if (k != Kind.List && k != Kind.Array) return k != Kind.None;
                Kind of = Of(Item(f.FieldType));
                return of == Kind.Text || of == Kind.Plain || of == Kind.Object;
            }).ToArray();
        });

        private static void Write(StringBuilder s, Type t, object v, int depth)
        {
            switch (Of(t))
            {
                case Kind.Text: Quote(s, (string)v ?? ""); break;
                case Kind.Plain:
                    if (v is bool b) s.Append(b ? "true" : "false");
                    else if (v is float f) Number(s, f, f.ToString("R", CultureInfo.InvariantCulture));
                    else if (v is double d) Number(s, d, d.ToString("R", CultureInfo.InvariantCulture));
                    else if (v is char c) s.Append((int)c);
                    else s.Append(Convert.ToString(t.IsEnum ? Convert.ChangeType(v, Enum.GetUnderlyingType(t)) : v, CultureInfo.InvariantCulture));
                    break;
                case Kind.List:
                case Kind.Array:
                    s.Append('[');
                    if (v != null) { bool first = true; foreach (object x in (IEnumerable)v) { if (!first) s.Append(','); first = false; Write(s, Item(t), x, depth + 1); } }
                    s.Append(']');
                    break;
                case Kind.Object:
                    s.Append('{');
                    if (depth < 10)
                    {
                        v ??= Activator.CreateInstance(t, true);
                        bool first = true;
                        foreach (FieldInfo f in Fields(t)) { if (!first) s.Append(','); first = false; s.Append('"').Append(f.Name).Append("\":"); Write(s, f.FieldType, f.GetValue(v), depth + 1); }
                    }
                    s.Append('}');
                    break;
            }
        }

        private static void Number(StringBuilder s, double v, string text)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) throw new ArgumentException("un nombre impossible (" + text + ") part vers le réseau");
            s.Append(text);
            if (text.IndexOfAny(new[] { '.', 'E' }) < 0) s.Append(".0");
        }

        private static void Quote(StringBuilder s, string v)
        {
            s.Append('"');
            foreach (char c in v)
                if (c == '"' || c == '\\') s.Append('\\').Append(c);
                else if (c == '\n') s.Append("\\n");
                else if (c == '\r') s.Append("\\r");
                else if (c == '\t') s.Append("\\t");
                else if (c < ' ') s.Append("\\u").Append(((int)c).ToString("x4"));
                else s.Append(c);
            s.Append('"');
        }

        private sealed class Reader
        {
            private readonly string _s;
            private int _i;
            public Reader(string s) { _s = s; }

            private char Peek() { while (_i < _s.Length && _s[_i] <= ' ') _i++; return _i < _s.Length ? _s[_i] : '\0'; }
            private void Want(char c) { if (Peek() != c) throw new ArgumentException("JSON parse error: « " + c + " » attendu au signe " + _i); _i++; }

            public void Fill(Type t, object into)
            {
                Want('{');
                if (Peek() == '}') { _i++; return; }
                while (true)
                {
                    string name = Text(); Want(':');
                    FieldInfo f = Array.Find(Fields(t), x => x.Name == name);
                    if (f == null) Skip(); else f.SetValue(into, Value(f.FieldType, f.GetValue(into)));
                    if (Peek() == ',') { _i++; continue; }
                    Want('}');
                    return;
                }
            }

            private object Value(Type t, object old)
            {
                switch (Of(t))
                {
                    case Kind.Text: if (Peek() == 'n') { Skip(); return ""; } return Text();
                    case Kind.Plain:
                    {
                        Peek(); int from = _i;
                        while (_i < _s.Length && ",]}".IndexOf(_s[_i]) < 0) _i++;
                        string w = _s.Substring(from, _i - from).Trim();
                        if (t == typeof(bool)) return w == "true";
                        Type of = t.IsEnum ? Enum.GetUnderlyingType(t) : t;
                        object n = of == typeof(float) ? float.Parse(w, CultureInfo.InvariantCulture) : of == typeof(double) ? double.Parse(w, CultureInfo.InvariantCulture)
                            : of == typeof(ulong) ? ulong.Parse(w, CultureInfo.InvariantCulture) : of == typeof(char) ? (char)int.Parse(w, CultureInfo.InvariantCulture)
                            : Convert.ChangeType(long.Parse(w, CultureInfo.InvariantCulture), of, CultureInfo.InvariantCulture);
                        return t.IsEnum ? Enum.ToObject(t, n) : n;
                    }
                    case Kind.Object:
                    {
                        object o = old ?? Activator.CreateInstance(t, true);
                        if (Peek() == 'n') Skip(); else Fill(t, o);
                        return o;
                    }
                    default:
                    {
                        Type of = Item(t);
                        var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(of));
                        Want('[');
                        if (Peek() == ']') _i++;
                        else while (true) { list.Add(Value(of, null)); if (Peek() == ',') { _i++; continue; } Want(']'); break; }
                        if (!t.IsArray) return list;
                        Array a = Array.CreateInstance(of, list.Count); list.CopyTo(a, 0); return a;
                    }
                }
            }

            private void Skip()
            {
                char c = Peek();
                if (c == '"') { Text(); return; }
                if (c != '{' && c != '[') { while (_i < _s.Length && ",]}".IndexOf(_s[_i]) < 0) _i++; return; }
                int deep = 0;
                do { c = Peek(); if (c == '"') { Text(); continue; } if (c == '{' || c == '[') deep++; else if (c == '}' || c == ']') deep--; _i++; } while (deep > 0 && _i < _s.Length);
            }

            private string Text()
            {
                Want('"');
                int from = _i;
                while (_s[_i] != '"' && _s[_i] != '\\') _i++;
                if (_s[_i] == '"') return _s.Substring(from, _i++ - from);
                var b = new StringBuilder(_s, from, _i - from, 256);
                for (; _s[_i] != '"'; _i++)
                {
                    char c = _s[_i];
                    if (c != '\\') { b.Append(c); continue; }
                    c = _s[++_i];
                    if (c == 'u') { b.Append((char)int.Parse(_s.Substring(_i + 1, 4), NumberStyles.HexNumber)); _i += 4; }
                    else b.Append(c == 'n' ? '\n' : c == 'r' ? '\r' : c == 't' ? '\t' : c == 'b' ? '\b' : c == 'f' ? '\f' : c);
                }
                _i++;
                return b.ToString();
            }
        }
    }
}
