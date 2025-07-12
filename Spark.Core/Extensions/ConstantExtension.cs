using System.Reflection;

namespace Spark.Core.Extensions
{
    public static class ConstantExtension
    {
        public static string[] GetUrls(Type type)
        {
            return type
                .GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)
                .Where(f => f.IsLiteral && !f.IsInitOnly && f.FieldType == typeof(string))
                .Select(f => f.GetRawConstantValue() as string)
                .Where(x => x is not null)
                .ToArray()!;
        }
    }
}
