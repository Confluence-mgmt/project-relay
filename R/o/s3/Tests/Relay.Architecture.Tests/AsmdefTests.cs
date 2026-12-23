using System.Text.Json;
using System.Text.RegularExpressions;

namespace Relay.Architecture.Tests
{
    /// <summary>
    /// SPEC sections 20 and 34: finds a missing Unity assembly reference without Unity.
    /// It reads names, not types, so a type reached with no Relay.* name in the file is not seen.
    /// </summary>
    public class AsmdefTests
    {
        private sealed record Asmdef(string Path, string Name, string[] References, bool NoEngine)
        {
            public string Folder => Path[..(Path.LastIndexOf('/') + 1)];
        }

        private static readonly string Root = FindRoot();

        private static string FindRoot()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Relay.slnx"))) dir = dir.Parent;
            return dir?.FullName ?? throw new InvalidOperationException("Relay.slnx not found above the test output.");
        }

        // Path from the root, with forward slashes, to text. Unity's own Game/Library is not ours, so it is left out.
        private static Dictionary<string, string> GameFiles() =>
            new[] { "Assets", "Packages" }.Select(d => Path.Combine(Root, "Game", d)).Where(Directory.Exists)
                .SelectMany(d => Directory.EnumerateFiles(d, "*", SearchOption.AllDirectories))
                .Where(f => f.EndsWith(".cs") || f.EndsWith(".asmdef"))
                .ToDictionary(f => Path.GetRelativePath(Root, f).Replace('\\', '/'), File.ReadAllText);

        private static Asmdef Parse(string path, string json)
        {
            var root = JsonDocument.Parse(json).RootElement;
            var references = root.TryGetProperty("references", out var r) ? r.EnumerateArray().Select(e => e.GetString()!).ToArray() : Array.Empty<string>();
            return new Asmdef(path, root.GetProperty("name").GetString()!, references,
                root.TryGetProperty("noEngineReferences", out var n) && n.GetBoolean());
        }

        private static List<Asmdef> Asmdefs(Dictionary<string, string> files) =>
            files.Where(f => f.Key.EndsWith(".asmdef")).Select(f => Parse(f.Key, f.Value)).ToList();

        /// <summary>Every Relay.* name the code uses. The namespace a file declares is not a use.</summary>
        private static IEnumerable<string> UsedNames(string code)
        {
            var stripped = Regex.Replace(BoundaryTests.StripCommentsAndStrings(code), @"\bnamespace\s+[\w.]+", " ");
            return Regex.Matches(stripped, @"(?<![\w.])Relay(\s*\.\s*\w+)+").Select(m => Regex.Replace(m.Value, @"\s", "")).Distinct();
        }

        private static List<string> Problems(Dictionary<string, string> files)
        {
            var asmdefs = Asmdefs(files);
            var problems = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var (path, code) in files.Where(f => f.Key.EndsWith(".cs")))
            {
                var owner = asmdefs.Where(a => path.StartsWith(a.Folder, StringComparison.Ordinal)).MaxBy(a => a.Folder.Length);
                foreach (var name in UsedNames(code))
                {
                    // Relay.Game.Editor.X belongs to Relay.Game.Editor, not to Relay.Game: the longest name wins.
                    var used = asmdefs.Select(a => a.Name).Where(n => (name + ".").StartsWith(n + ".", StringComparison.Ordinal)).MaxBy(n => n.Length);
                    if (owner == null) problems.Add($"{path} uses {name} but has no .asmdef above it. Move it under one.");
                    else if (used == null) problems.Add($"{owner.Name}: {path} uses {name}, which no .asmdef under Game provides.");
                    else if (used != owner.Name && !owner.References.Contains(used))
                        problems.Add($"{owner.Name}: {path} uses {name}. Add \"{used}\" to \"references\" in {owner.Path}.");
                }
            }
            return problems.ToList();
        }

        private static Dictionary<string, string> Planted(string code, string editorReferences = "\"Relay.Game\"") => new()
        {
            ["Game/Sim/Relay.Sim.asmdef"] = "{\"name\":\"Relay.Sim\"}",
            ["Game/App/Relay.Game.asmdef"] = "{\"name\":\"Relay.Game\",\"references\":[\"Relay.Sim\"]}",
            ["Game/App/Editor/Relay.Game.Editor.asmdef"] = "{\"name\":\"Relay.Game.Editor\",\"references\":[" + editorReferences + "]}",
            ["Game/App/Editor/Setup.cs"] = code,
        };

        [Fact]
        public void Every_used_assembly_is_listed()
        {
            var files = GameFiles();
            Assert.Contains(files.Keys, f => f.EndsWith(".asmdef"));
            Assert.Contains(files.Keys, f => f.EndsWith(".cs"));
            var problems = Problems(files);
            Assert.True(problems.Count == 0, string.Join("\n", problems));
        }

        [Theory]
        [InlineData("var v = new Relay.Sim.Vec2(1, 2);", true)]
        [InlineData("global::Relay.Sim.Vec2 v;", true)]
        [InlineData("using static Relay.Sim.IntMath;", true)]
        [InlineData("using V = Relay.Sim.Vec2;", true)]
        [InlineData("// Relay.Sim.Vec2", false)]
        [InlineData("/* using Relay.Sim;\n */", false)]
        [InlineData("var s = \"Relay.Sim.Vec2\";", false)]
        [InlineData("namespace Relay.Sim { }", false)]
        [InlineData("using Relay.Game;", false)]
        [InlineData("using Relay.Game.Editor;", false)]
        public void Full_names_count_and_comments_do_not(string code, bool caught) =>
            Assert.Equal(caught ? 1 : 0, Problems(Planted(code)).Count);

        [Fact]
        public void Packages_match_their_projects()
        {
            var packages = Asmdefs(GameFiles()).Where(a => a.Path.StartsWith("Game/Packages/", StringComparison.Ordinal)).ToList();
            var projects = Directory.EnumerateFiles(Path.Combine(Root, "Core"), "*.csproj", SearchOption.AllDirectories)
                .ToDictionary(f => Path.GetFileNameWithoutExtension(f), File.ReadAllText);
            Assert.NotEmpty(packages);
            Assert.Equal(projects.Keys.Order(), packages.Select(p => p.Name).Order());
            foreach (var package in packages)
            {
                var listed = Regex.Matches(projects[package.Name], @"ProjectReference Include=""[^""]*?([\w.]+)\.csproj""").Select(m => m.Groups[1].Value);
                Assert.True(listed.Order().SequenceEqual(package.References.Order()),
                    $"{package.Path} lists [{string.Join(", ", package.References)}], its project in Core lists [{string.Join(", ", listed)}].");
                Assert.True(package.NoEngine, $"{package.Path} must set \"noEngineReferences\": true.");
            }
        }

        [Fact]
        public void A_planted_mistake_is_caught()
        {
            const string code = "using Relay.Sim;\nnamespace Relay.Game.Editor { }";
            Assert.Equal("Relay.Game.Editor: Game/App/Editor/Setup.cs uses Relay.Sim. "
                + "Add \"Relay.Sim\" to \"references\" in Game/App/Editor/Relay.Game.Editor.asmdef.", Assert.Single(Problems(Planted(code))));
            Assert.Empty(Problems(Planted(code, "\"Relay.Game\", \"Relay.Sim\"")));

            // The longest name wins: listing Relay.Game does not cover Relay.Game.Editor.
            var files = Planted("");
            files["Game/App/Boot.cs"] = "using Relay.Game.Editor;";
            Assert.Contains("Add \"Relay.Game.Editor\"", Assert.Single(Problems(files)));
        }
    }
}
