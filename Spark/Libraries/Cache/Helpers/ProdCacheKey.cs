using System.Collections;
using System.Collections.Concurrent;
using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

namespace Spark.Libraries.Cache.Helpers
{
    [AttributeUsage(AttributeTargets.Property)]
    public sealed class CacheIgnoreAttribute : Attribute { }

    public static class ProdCacheKey
    {
        private sealed record PropAccessor(string Name, Func<object, object?> Getter);
        private static readonly ConcurrentDictionary<Type, PropAccessor[]> _propsCache = new();
        private static readonly StringComparer Ord = StringComparer.Ordinal;

        /// <summary>
        /// Calculate a stable cache key for an object, based on its properties and values.
        /// </summary>
        /// <param name="value"> Value request </param>
        /// <param name="prefix"> Prefix by use-case (exe: "GetProducts") </param>
        /// <param name="scope"> Name of request to difference between its </param>
        /// <returns></returns>
        public static string Compute(object? value, string? prefix = null, string? scope = null)
        {
            // Build canonical string representation of the object, ensuring stable ordering and formatting.
            var sb = new StringBuilder(256);
            var visited = new HashSet<object>(ReferenceEqualityComparer.Instance);
            WriteCanonical(value, sb, visited, sortSets: true);

            // SHA-256 → Get 128-bit → Base64Url (22 chars)
            var hash128 = Hash128_Base64Url(sb);

            if (!string.IsNullOrWhiteSpace(prefix) && !string.IsNullOrWhiteSpace(scope))
            {
                if (string.Equals(prefix, scope, StringComparison.OrdinalIgnoreCase))
                {
                    return $"{prefix}:{hash128}";
                }
                return $"{prefix}:{scope}:{hash128}";
            }
                
            if (!string.IsNullOrWhiteSpace(prefix))
            {
                return $"{prefix}:{hash128}";
            }
                
            if (!string.IsNullOrWhiteSpace(scope))
            {
                return $"{scope}:{hash128}";
            }
                
            return hash128;
        }

        // ===== Canonicalization =====

        private static void WriteCanonical(object? v, StringBuilder sb, HashSet<object> visited, bool sortSets)
        {
            if (v is null) { sb.Append("null"); return; }

            switch (v)
            {
                case string s: AppendEscaped(sb, s); return;
                case char c: AppendEscaped(sb, c.ToString()); return;
                case bool b: sb.Append(b ? "true" : "false"); return;
                case Guid g: sb.Append(g.ToString("N")); return;
                case DateTime dt: sb.Append(dt.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture)); return;
                case DateTimeOffset dto: sb.Append(dto.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture)); return;
                case double d: sb.Append(d.ToString("R", CultureInfo.InvariantCulture)); return;
                case float f: sb.Append(f.ToString("R", CultureInfo.InvariantCulture)); return;
                case decimal m: sb.Append(m.ToString(CultureInfo.InvariantCulture)); return;
                case sbyte or byte or short or ushort or int or uint or long or ulong:
                    sb.Append(Convert.ToString(v, CultureInfo.InvariantCulture)); return;
                case Enum e:
                    sb.Append(Convert.ToInt64(e, CultureInfo.InvariantCulture)); return;
            }

            var t = v.GetType();

            // Prevent circular references
            if (!t.IsValueType && !visited.Add(v))
            { 
                sb.Append("#ref"); return; 
            } 

            if (v is IDictionary dict)
            {
                var list = new List<(string K, string V)>();
                foreach (DictionaryEntry de in dict)
                {
                    var ks = new StringBuilder();
                    WriteCanonical(de.Key, ks, visited, sortSets);
                    var vs = new StringBuilder();
                    WriteCanonical(de.Value, vs, visited, sortSets);
                    list.Add((ks.ToString(), vs.ToString()));
                }
                list.Sort((a, b) => Ord.Compare(a.K, b.K));
                sb.Append('[');
                for (int i = 0; i < list.Count; i++)
                {
                    if (i > 0) sb.Append(',');
                    sb.Append(list[i].K).Append("=>").Append(list[i].V);
                }
                sb.Append(']');
                return;
            }

            if (v is IEnumerable seq and not string)
            {
                if (sortSets && IsSetLike(t)) // HashSet/ISet: sort stable
                {
                    var items = new List<string>();
                    foreach (var it in seq)
                    {
                        var tmp = new StringBuilder();
                        WriteCanonical(it, tmp, visited, sortSets);
                        items.Add(tmp.ToString());
                    }
                    items.Sort(Ord);
                    sb.Append('[').Append(string.Join(",", items)).Append(']');
                    return;
                }

                // Keep order for List/Array
                sb.Append('[');
                bool first = true;
                foreach (var it in seq)
                {
                    if (!first) sb.Append(',');
                    first = false;
                    WriteCanonical(it, sb, visited, sortSets);
                }
                sb.Append(']');
                return;
            }

            // Object: props public readable, sort by name
            var accessors = _propsCache.GetOrAdd(t, BuildProps);
            sb.Append('{');
            for (int i = 0; i < accessors.Length; i++)
            {
                if (i > 0) sb.Append('|');
                var acc = accessors[i];
                sb.Append(acc.Name).Append('=');
                var val = acc.Getter(v);
                WriteCanonical(val, sb, visited, sortSets);
            }
            sb.Append('}');
        }

        private static PropAccessor[] BuildProps(Type t)
        {
            return t.GetProperties(BindingFlags.Instance | BindingFlags.Public)
                    .Where(p => p.CanRead && p.GetIndexParameters().Length == 0 && p.GetCustomAttribute<CacheIgnoreAttribute>() is null)
                    .OrderBy(p => p.Name, Ord)
                    .Select(p =>
                    {
                        var o = Expression.Parameter(typeof(object), "o");
                        var cast = Expression.Convert(o, t);
                        var prop = Expression.Property(cast, p);
                        var box = Expression.Convert(prop, typeof(object));
                        var getter = Expression.Lambda<Func<object, object?>>(box, o).Compile();
                        return new PropAccessor(p.Name, getter);
                    })
                    .ToArray();
        }

        private static void AppendEscaped(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (var ch in s)
            {
                if (ch is '\\' or '"') { sb.Append('\\').Append(ch); } else sb.Append(ch);
            }
            sb.Append('"');
        }

        private static bool IsSetLike(Type t)
            => t.IsGenericType && (t.GetGenericTypeDefinition() == typeof(HashSet<>) ||
                t.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(ISet<>)));

        // ===== Hash & encode =====

        private static string Hash128_Base64Url(StringBuilder sb)
        {
            // Hash all canonical string with SHA-256, take first 16 bytes (128-bit)
            var bytes = Encoding.UTF8.GetBytes(sb.ToString());
            Span<byte> full = stackalloc byte[32];
            if (!SHA256.TryHashData(bytes, full, out _))
            {
                var tmp = SHA256.HashData(bytes);
                full = tmp;
            }

            Span<byte> first16 = stackalloc byte[16];
            full.Slice(0, 16).CopyTo(first16);

            // Base64Url: Replace '+' with '-', '/' with '_' and remove '=' padding
            var b64 = Convert.ToBase64String(first16).Replace('+', '-').Replace('/', '_').TrimEnd('=');
            return b64;
        }
    }

    public sealed class ReferenceEqualityComparer : IEqualityComparer<object>
    {
        public static readonly ReferenceEqualityComparer Instance = new();
        public new bool Equals(object? x, object? y) => ReferenceEquals(x, y);
        public int GetHashCode(object obj) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj);
    }
}
