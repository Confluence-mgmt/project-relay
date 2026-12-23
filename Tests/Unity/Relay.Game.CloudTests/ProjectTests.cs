using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Xml.Linq;
using NUnit.Framework;

namespace Relay.Game.Tests
{
    /// <summary>What Unity and Windows PowerShell read, checked without either of them.</summary>
    public class ProjectTests
    {
        internal static readonly string Root = FindRoot();
        private static readonly string Assets = Path.Combine(Root, "Game", "Assets", "Relay");

        private static string FindRoot()
        {
            string folder = AppContext.BaseDirectory;
            while (!File.Exists(Path.Combine(folder, "Relay.slnx"))) folder = Path.GetDirectoryName(folder);
            return folder;
        }

        private static IEnumerable<string> Asmdefs() => Directory.GetFiles(Assets, "*.asmdef", SearchOption.AllDirectories);

        private static IEnumerable<string> Scripts() => Directory.GetFiles(Path.Combine(Root, "scripts"), "*.ps1").Select(Path.GetFileName);

        private static string[] List(string asmdef, string name) =>
            JsonDocument.Parse(File.ReadAllText(asmdef)).RootElement.TryGetProperty(name, out JsonElement list) ? list.EnumerateArray().Select(e => e.GetString()).ToArray() : Array.Empty<string>();

        /// <summary>
        /// A script that no project here compiles would not be checked. And .NET looks through references to the next one, Unity
        /// does not, so each project has exactly those of its .asmdef, the ones to Unity's packages too.
        /// </summary>
        [Test]
        public void Every_script_and_reference_is_checked()
        {
            string[] asmdefs = Asmdefs().ToArray();
            Assert.Greater(asmdefs.Length, 5);
            string solution = File.ReadAllText(Path.Combine(Root, "Relay.slnx"));
            foreach (string asmdef in asmdefs)
            {
                string name = Path.GetFileNameWithoutExtension(asmdef);
                string project = Path.Combine(Root, "Tests", "Unity", name, name + ".csproj");
                Assert.IsTrue(File.Exists(project), $"{name} is not compiled in the cloud. Give it a project in Tests/Unity.");
                StringAssert.Contains($"Tests/Unity/{name}/{name}.csproj", solution);
                XDocument xml = XDocument.Load(project);
                string folder = Path.GetRelativePath(Assets, Path.GetDirectoryName(asmdef)).Replace('\\', '/');
                XElement compiled = xml.Descendants("Compile").Single();
                Assert.AreEqual($"$(Assets){folder}/**/*.cs", (string)compiled.Attribute("Include"), name);
                Assert.IsNull(compiled.Attribute("Exclude"), name);

                bool isEditor = List(asmdef, "includePlatforms").Contains("Editor");
                // Unity itself is not in an .asmdef. The last one has no part that the tests use, so there is no stand-in for it.
                CollectionAssert.AreEquivalent(
                    List(asmdef, "references").Where(r => r != "UnityEditor.TestRunner"),
                    xml.Descendants("ProjectReference").Select(r => Path.GetFileNameWithoutExtension(((string)r.Attribute("Include")).Replace('\\', '/'))).Where(r => r != "UnityStandIns" && !(isEditor && r == "UnityEditor")),
                    name);
                Assert.AreEqual(List(asmdef, "precompiledReferences").Contains("nunit.framework.dll"), xml.Descendants("PackageReference").Any(r => (string)r.Attribute("Include") == "NUnit"), name);
            }
            string[] owned = asmdefs.Select(a => Path.GetDirectoryName(a) + Path.DirectorySeparatorChar).ToArray();
            CollectionAssert.IsEmpty(Directory.GetFiles(Assets, "*.cs", SearchOption.AllDirectories).Where(f => !owned.Any(f.StartsWith)), "scripts without an .asmdef");
        }

        /// <summary>docs/MUST-HOLD.md, line 5: without this line the local-only network would be in a release build.</summary>
        [Test]
        public void The_local_network_is_for_developers_only()
        {
            string[] users = Asmdefs().Where(a => List(a, "references").Contains("Relay.DevNet")).ToArray();
            CollectionAssert.AreEqual(new[] { "Relay.Game.LocalNet" }, users.Select(Path.GetFileNameWithoutExtension));
            CollectionAssert.Contains(List(users.Single(), "defineConstraints"), "RELAY_DEV");
            string devNet = Path.Combine(Root, "Game", "Packages", "com.relay.devnet", "Runtime", "DevNet", "Relay.DevNet.asmdef");
            CollectionAssert.Contains(List(devNet, "defineConstraints"), "RELAY_DEV");
        }

        /// <summary>The server and the windows must get the kit from the same place.</summary>
        [Test]
        public void The_start_script_tells_both_the_same_kit()
        {
            string script = File.ReadAllText(Path.Combine(Root, "scripts", "play-duel.ps1"));
            StringAssert.Contains("'--kit', $kit,", script);
            StringAssert.Contains($"'{LaunchOptions.KitArgument}', $kit,", script);
            StringAssert.Contains("'--map', $map,", script);
            // The chosen hero is a seat of the usual three, and the server is told those.
            StringAssert.Contains($"$lineUp = @('{Relay.Server.HeroPicks.Usual.Replace(",", "', '")}')", script);
            StringAssert.Contains("$botOptions += @('--heroes', ($lineUp -join ','))", script);
            StringAssert.Contains("$seat = [Array]::IndexOf($lineUp, $Hero.ToLowerInvariant())", script);
            StringAssert.Contains("Start-Window $seat ", script);
            StringAssert.Contains($"'{LaunchOptions.NameArgument}', $Name", script);
            StringAssert.Contains($"if ($Test) {{ $called += '{LaunchOptions.TestArgument}' }}", script);
            StringAssert.Contains("if (Test-ServerKnows '--bots') { $botOptions = @('--bots', $Bots) }", script);
            StringAssert.Contains("'--replay', $replay) + $botOptions)", script);
            // Whoever just double-clicks plays against beginners, in both files.
            string match = File.ReadAllText(Path.Combine(Root, "scripts", "play-match.ps1"));
            foreach (string file in new[] { script, match }) StringAssert.Contains("[string]$Bots = 'beginner'", file);
            StringAssert.Contains($"'{LaunchOptions.MapArgument}', $map,", script);
        }

        /// <summary>
        /// Unity brings NUnit 3.5, where tuples are equal only when their types are too: (1, 7) is not (1, (int?)7). A newer one here would let
        /// tests pass that fail on the PC, as on 23 December 2026.
        /// </summary>
        [Test]
        public void Tests_here_are_as_strict_as_in_Unity()
        {
            Assert.IsFalse(Is.EqualTo((1, 7)).ApplyTo((1, (int?)7)).IsSuccess);
            Assert.IsFalse(Is.EqualTo((1, 7)).ApplyTo((1, 7L)).IsSuccess);
            Assert.IsTrue(Is.EqualTo((1, 7)).ApplyTo((1, 7)).IsSuccess);
        }

        /// <summary>Windows PowerShell 5.1 reads a file without a mark in the old Windows alphabet, so anything but plain letters breaks it.</summary>
        [Test]
        public void Windows_scripts_are_plain_text() =>
            CollectionAssert.IsEmpty(Directory.GetFiles(Path.Combine(Root, "scripts")).Where(f => (f.EndsWith(".ps1") || f.EndsWith(".cmd")) && File.ReadAllBytes(f).Any(b => b >= 128)));

        /// <summary>
        /// PowerShell 7 reads every script, and none may use what only the newer one knows: the PC has 5.1. GitHub's machine always
        /// has PowerShell. Where it is missing this only says so, because check.sh takes a skipped test for a failure.
        /// </summary>
        [Test]
        public void Windows_scripts_can_be_read()
        {
            string[] scripts = Scripts().ToArray();
            CollectionAssert.IsNotEmpty(scripts);
            string found = Problems(scripts.Select(s => Path.Combine(Root, "scripts", s)));
            if (found != null) Assert.AreEqual("", found);
        }

        /// <summary>The start script asks the server itself whether it has an option, so it gives none that would stop it.</summary>
        [Test]
        public void The_start_script_knows_what_the_server_knows()
        {
            const string ask = @"
foreach ($file in $env:RELAY_PS_FILES.Split('|')) {
    $tree = [Management.Automation.Language.Parser]::ParseFile($file, [ref]$null, [ref]$null)
    foreach ($f in $tree.FindAll({ $args[0].GetType().Name -eq 'FunctionDefinitionAst' -and ('Format-Argument', 'Test-ServerKnows') -contains $args[0].Name }, $true)) { . ([scriptblock]::Create($f.Extent.Text)) }
}
$serverExe = 'dotnet'
$serverStartsWith = @($env:RELAY_SERVER)
foreach ($option in '--map', '--ma', '--no-such-thing', '--which-options') { ""$option $(Test-ServerKnows $option)"" }";
            string server = typeof(Relay.Server.MatchHost).Assembly.Location;
            string said = Run(ask, new[] { "unity-setup.ps1", "play-duel.ps1" }.Select(s => Path.Combine(Root, "scripts", s)), server);
            if (said != null) CollectionAssert.AreEqual(new[] { "--map True", "--ma False", "--no-such-thing False", "--which-options True" }, said.Split('\n').Select(l => l.Trim()));
        }

        [TestCase("if ($true) {")]
        [TestCase("$a = $b ?? 1")]
        [TestCase("dotnet build && dotnet test")]
        [TestCase("$a = $true ? 1 : 2")]
        [TestCase("$a = ${b}?.Length")]
        public void The_check_finds_a_planted_problem(string code)
        {
            string file = Path.Combine(Path.GetTempPath(), $"relay-{Guid.NewGuid():N}.ps1");
            try
            {
                File.WriteAllText(file, code);
                string found = Problems(new[] { file });
                if (found != null) StringAssert.Contains(Path.GetFileName(file), found);
            }
            finally
            {
                File.Delete(file);
            }
        }

        // One line for each problem. Null when there is no PowerShell here.
        private static string Problems(IEnumerable<string> files)
        {
            const string look = @"
$newer = 'QuestionQuestion', 'QuestionQuestionEquals', 'QuestionDot', 'QuestionLBracket', 'AndAnd', 'OrOr'
foreach ($file in $env:RELAY_PS_FILES.Split('|')) {
    $tokens = $null; $errors = $null
    $tree = [Management.Automation.Language.Parser]::ParseFile($file, [ref]$tokens, [ref]$errors)
    foreach ($e in $errors) { ""$($file):$($e.Extent.StartLineNumber): $($e.Message)"" }
    foreach ($t in $tokens) { if ($newer -contains [string]$t.Kind) { ""$($file):$($t.Extent.StartLineNumber): $($t.Text) is not in Windows PowerShell 5.1"" } }
    foreach ($n in $tree.FindAll({ $args[0].GetType().Name -eq 'TernaryExpressionAst' }, $true)) { ""$($file):$($n.Extent.StartLineNumber): ? : is not in Windows PowerShell 5.1"" }
}";
            return Run(look, files);
        }

        // What it prints. Null when there is no PowerShell here.
        private static string Run(string script, IEnumerable<string> files, string server = "")
        {
            var info = new ProcessStartInfo("pwsh") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
            foreach (string argument in new[] { "-NoProfile", "-NonInteractive", "-Command", script }) info.ArgumentList.Add(argument);
            info.Environment["RELAY_PS_FILES"] = string.Join("|", files);
            info.Environment["RELAY_SERVER"] = server;
            Process process;
            try
            {
                process = Process.Start(info);
            }
            catch (Win32Exception)
            {
                Assert.IsNull(Environment.GetEnvironmentVariable("GITHUB_ACTIONS"), "GitHub's machine has PowerShell, so this must run there.");
                TestContext.Progress.WriteLine("NOT CHECKED: there is no PowerShell 7 (pwsh) here, so nobody has read the .ps1 files. GitHub's check does.");
                return null;
            }
            using (process)
            {
                var errors = process.StandardError.ReadToEndAsync();
                string found = process.StandardOutput.ReadToEnd().Trim();
                process.WaitForExit();
                Assert.AreEqual((0, ""), (process.ExitCode, errors.Result.Trim()), "PowerShell itself failed.");
                return found;
            }
        }
    }
}
