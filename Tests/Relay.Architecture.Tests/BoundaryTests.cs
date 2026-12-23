using System.Text.RegularExpressions;

namespace Relay.Architecture.Tests
{
    /// <summary>SPEC sections 05, 20 and 34: the rules that keep the simulation portable and repeatable.</summary>
    public class BoundaryTests
    {
        private static readonly string Root = FindRoot();

        private static string FindRoot()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Relay.slnx"))) dir = dir.Parent;
            return dir?.FullName ?? throw new InvalidOperationException("Relay.slnx not found above the test output.");
        }

        // Comments and string contents may mention a banned word. Code may not use it.
        public static string StripCommentsAndStrings(string code) =>
            Regex.Replace(code, @"//[^\n]*|/\*.*?\*/|@""(?:[^""]|"""")*""|""(?:\\.|[^""\\\n])*""", " ", RegexOptions.Singleline);

        public static readonly string[] BannedInSim =
        {
            @"\b(float|double|decimal|Single|Double)\b", @"\d[fFdDmM]\b", @"\bMathF?\.(Sqrt|Sin|Cos|Tan|Atan2?|Pow|Exp|Log)\b",
            @"\bUnityEngine\b", @"\bUnityEditor\b", @"\bSteamworks\b", @"\bDateTime(Offset)?\b", @"\bStopwatch\b",
            @"\bnew\s+(System\.)?Random\b", @"\bGuid\.NewGuid\b", @"\bEnvironment\.", @"\bSystem\.(IO|Net)\b",
            @"\b(Thread|Task|Parallel)\b", @"\bGetHashCode\s*\(\s*\)\s*[%&^]",
        };

        public static IEnumerable<string> Violations(string code)
        {
            var stripped = StripCommentsAndStrings(code);
            return BannedInSim.Where(p => Regex.IsMatch(stripped, p));
        }

        [Fact]
        public void Sim_source_uses_no_floats_clock_engine_or_io()
        {
            var sim = Path.Combine(Root, "Game", "Packages", "com.relay.core", "Runtime", "Sim");
            Assert.True(Directory.Exists(sim), sim);
            var bad = Directory.EnumerateFiles(sim, "*.cs", SearchOption.AllDirectories)
                .SelectMany(f => Violations(File.ReadAllText(f)).Select(v => $"{Path.GetRelativePath(Root, f)}: {v}"))
                .ToList();
            Assert.True(bad.Count == 0, string.Join("\n", bad));
        }

        [Theory]
        [InlineData("var x = 1.5f;")]
        [InlineData("double y = 0;")]
        [InlineData("using UnityEngine;")]
        [InlineData("var n = DateTime.UtcNow;")]
        [InlineData("var r = new Random();")]
        public void The_guard_catches_a_planted_violation(string code) => Assert.NotEmpty(Violations(code));

        [Theory]
        [InlineData("// float and UnityEngine are banned here")]
        [InlineData("var s = \"double damage\";")]
        [InlineData("long mm = 5500L * 30;")]
        public void The_guard_allows_integer_code_and_comments(string code) => Assert.Empty(Violations(code));

        [Fact]
        public void Core_projects_reference_only_what_their_layer_allows()
        {
            var allowed = new Dictionary<string, string[]>
            {
                ["Relay.Sim"] = Array.Empty<string>(),
                ["Relay.Content"] = new[] { "Relay.Sim" },
                ["Relay.Protocol"] = new[] { "Relay.Sim" },
                ["Relay.DevNet"] = new[] { "Relay.Protocol" },
                ["Relay.Client"] = new[] { "Relay.Sim", "Relay.Protocol" },
                ["Relay.Client.Rooms"] = new[] { "Relay.Protocol" },
            };
            foreach (var (name, refs) in allowed)
            {
                var text = File.ReadAllText(Path.Combine(Root, "Core", name, name + ".csproj"));
                var found = Regex.Matches(text, @"ProjectReference Include=""[^""]*?([\w.]+)\.csproj""").Select(m => m.Groups[1].Value).Order().ToArray();
                Assert.Equal(refs.Order().ToArray(), found);
                Assert.DoesNotContain("PackageReference", text);
            }
        }
    }
}
