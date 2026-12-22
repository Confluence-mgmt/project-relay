using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;

namespace Relay.Sim
{
    /// <summary>One value that is not the same in two states.</summary>
    public readonly struct FieldDifference
    {
        public FieldDifference(string path, string expected, string actual)
        {
            Path = path;
            Expected = expected;
            Actual = actual;
        }

        /// <summary>For example Heroes[3].MoveGoal.X.</summary>
        public string Path { get; }

        public string Expected { get; }
        public string Actual { get; }

        public override string ToString() => $"{Path}: {Expected} against {Actual}";
    }

    /// <summary>
    /// Lists every field that differs between two states. It finds the fields by reflection, private ones too, so a field
    /// that is added to the state is compared without a change here. It is slow: compare checksums first.
    /// Only for reports. No rule may use it.
    /// </summary>
    public static class StateDiff
    {
        /// <param name="expected">State objects hold numbers, structs, classes, arrays and lists, and never point back at themselves.</param>
        /// <param name="actual">Of the same type.</param>
        public static IReadOnlyList<FieldDifference> Fields(object expected, object actual)
        {
            if (expected == null) throw new ArgumentNullException(nameof(expected));
            if (actual == null) throw new ArgumentNullException(nameof(actual));
            var found = new List<FieldDifference>();
            Compare("", expected, actual, found);
            return found;
        }

        private static void Compare(string path, object? a, object? b, List<FieldDifference> found)
        {
            if (ReferenceEquals(a, b)) return;
            if (a == null || b == null || a.GetType() != b.GetType())
            {
                found.Add(new FieldDifference(path, Text(a), Text(b)));
                return;
            }

            var type = a.GetType();
            if (type.IsPrimitive || type.IsEnum || a is string)
            {
                if (!a.Equals(b)) found.Add(new FieldDifference(path, Text(a), Text(b)));
            }
            else if (a is IList listA && b is IList listB)
            {
                if (listA.Count != listB.Count) found.Add(new FieldDifference(path + ".Length", Text(listA.Count), Text(listB.Count)));
                for (int i = 0; i < Math.Min(listA.Count, listB.Count); i++) Compare($"{path}[{i}]", listA[i], listB[i], found);
            }
            else
            {
                const BindingFlags own = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
                for (Type? t = type; t != null && t != typeof(object); t = t.BaseType)
                {
                    foreach (var field in t.GetFields(own))
                        Compare(path.Length == 0 ? NameOf(field) : path + "." + NameOf(field), field.GetValue(a), field.GetValue(b), found);
                }
            }
        }

        // The field behind a property Hp is called <Hp>k__BackingField.
        private static string NameOf(FieldInfo field) =>
            field.Name[0] == '<' ? field.Name.Substring(1, field.Name.IndexOf('>') - 1) : field.Name.TrimStart('_');

        private static string Text(object? value)
        {
            if (value == null) return "none";
            string text = Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
            return text == value.GetType().ToString() ? value.GetType().Name : text;
        }
    }
}
