using System.Collections;
using System.Reflection;

namespace Relay.Sim.Tests.World
{
    /// <summary>
    /// Finds every field of a state object by reflection, also private, nested, optional and array ones.
    /// A field that someone adds later is therefore covered without touching a test.
    /// </summary>
    internal static class StateFields
    {
        /// <summary>
        /// Changes one field at a time, reads the checksum, and puts the field back.
        /// Returns the fields that did not change it. <paramref name="visited"/> gets every field that was tried.
        /// Items of an empty array cannot be tried, and null counts as an empty one. Pass a list to <paramref name="empty"/> to get those arrays,
        /// and try them in another world. Without a list an empty array fails.
        /// </summary>
        public static List<string> NotInChecksum(object root, Func<ulong> checksum, List<string> visited, List<string>? empty = null)
        {
            var missed = new List<string>();
            VisitFields(root, root.GetType().Name, () => { }, checksum, visited, missed, empty);
            return missed;
        }

        /// <summary>Every object behind a reference, the root included. Structs are looked into, not listed.</summary>
        public static HashSet<object> References(object root)
        {
            var found = new HashSet<object>(ReferenceEqualityComparer.Instance);
            Collect(root, found);
            return found;
        }

        /// <summary>True when nothing in the object can be assigned after it was made.</summary>
        public static bool IsImmutable(object value) => !(value is Array) &&
            References(value).All(o => !(o is Array) && FieldsOf(o.GetType()).All(f => f.IsInitOnly));

        // "store" puts a changed struct back where it came from. For a class there is nothing to put back.
        private static void VisitFields(object owner, string path, Action store, Func<ulong> checksum, List<string> visited, List<string> missed, List<string>? empty)
        {
            foreach (var field in FieldsOf(owner.GetType()))
            {
                void Set(object? value)
                {
                    field.SetValue(owner, value);
                    store();
                }
                Visit(field.FieldType, field.GetValue(owner), Set, path + "." + NameOf(field), checksum, visited, missed, empty);
            }
        }

        private static void Visit(Type type, object? value, Action<object?> set, string path, Func<ulong> checksum, List<string> visited, List<string> missed, List<string>? empty)
        {
            var inner = Nullable.GetUnderlyingType(type);
            if (inner != null)
            {
                // Empty against filled, then the parts of the filled one.
                var filled = value ?? Activator.CreateInstance(inner)!;
                set(filled);
                var before = checksum();
                Try(null, filled, before);
                Visit(inner, filled, set, path, checksum, visited, missed, empty);
                set(value);
            }
            else if (type == typeof(HeroStats))
            {
                Try(StatTable.Heroes.First(h => h != value), value, checksum()); // it never changes, but it can be another one
            }
            else if (path.Contains("._sheet") || path.EndsWith("].Along"))
            {
                // These only follow from other fields: the sheet from level, items, spec and stacks (BuyingTests and SpecMatchTests.The_sheet_always_follows), the way along a rampart from its aim and place.
            }
            else if (type.IsPrimitive || type.IsEnum)
            {
                Try(Changed(type, value!), value, checksum());
            }
            else if (type.IsArray)
            {
                // In a struct that nobody has filled, an array is null. That counts as empty.
                var array = (Array?)value ?? Array.CreateInstance(type.GetElementType()!, 0);
                if (array.Length == 0 && empty != null)
                {
                    empty.Add(path);
                    return;
                }
                Assert.True(array.Length > 0, $"{path} is empty, so its items cannot be checked. Fill it in the test world.");
                for (var i = 0; i < array.Length; i++)
                {
                    var index = i;
                    Visit(type.GetElementType()!, array.GetValue(i), v => array.SetValue(v, index), $"{path}[{i}]", checksum, visited, missed, empty);
                }
            }
            else if (typeof(IEnumerable).IsAssignableFrom(type) || type.IsInterface || value == null)
            {
                throw new NotSupportedException($"{path} is a {type.Name} ({(value == null ? "empty" : "set")}). State holds numbers, structs, classes and arrays.");
            }
            else
            {
                VisitFields(value, path, type.IsValueType ? () => set(value) : () => { }, checksum, visited, missed, empty);
            }

            void Try(object? changed, object? original, ulong before)
            {
                visited.Add(path);
                set(changed);
                if (checksum() == before) missed.Add(path);
                set(original);
                Assert.Equal(before, checksum());
            }
        }

        private static object Changed(Type type, object value)
        {
            if (type == typeof(bool)) return !(bool)value;
            if (type.IsEnum) return Enum.ToObject(type, Convert.ToInt64(value) ^ 1);
            if (type == typeof(ulong)) return (ulong)value ^ (1UL << 63);
            if (type == typeof(long)) return (long)value ^ (1L << 62);
            if (type == typeof(int)) return (int)value ^ (1 << 30);
            throw new NotSupportedException($"Teach StateFields how to change a {type.Name}.");
        }

        private static void Collect(object? value, HashSet<object> found)
        {
            if (value == null || value is string) return;
            var type = value.GetType();
            if (type.IsPrimitive || type.IsEnum) return;
            if (!type.IsValueType && !found.Add(value)) return;
            if (value is Array array)
            {
                foreach (var item in array) Collect(item, found);
                return;
            }
            foreach (var field in FieldsOf(type)) Collect(field.GetValue(value), found);
        }

        private static IEnumerable<FieldInfo> FieldsOf(Type? type)
        {
            const BindingFlags own = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            for (; type != null && type != typeof(object); type = type.BaseType)
                foreach (var field in type.GetFields(own)) yield return field;
        }

        // The compiler names the field behind property X "<X>k__BackingField".
        private static string NameOf(FieldInfo field) => field.Name.StartsWith('<') ? field.Name[1..field.Name.IndexOf('>')] : field.Name;
    }
}
