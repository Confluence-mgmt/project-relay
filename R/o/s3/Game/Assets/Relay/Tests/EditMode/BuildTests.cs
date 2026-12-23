using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Relay.Game.Editor;
using UnityEditor.Compilation;
using UnityEngine;

namespace Relay.Game.Tests
{
    public class BuildTests
    {
        [Serializable]
        private sealed class Asmdef
        {
            public string[] defineConstraints = Array.Empty<string>();
        }

        /// <summary>
        /// docs/MUST-HOLD.md, line 5. A release build is made without RELAY_DEV, see WindowsBuild. So every assembly that has the
        /// local-only network in it, or uses it, must be one that Unity leaves out then. WindowsBuild looks at the finished
        /// build once more.
        /// </summary>
        [Test]
        public void No_devnet_in_release()
        {
            Assembly[] all = CompilationPipeline.GetAssemblies(AssembliesType.PlayerWithoutTestAssemblies);
            Assembly[] users = all.Where(a => a.name == "Relay.DevNet" || a.assemblyReferences.Any(r => r.name == "Relay.DevNet")).ToArray();
            CollectionAssert.AreEquivalent(WindowsBuild.DevAssemblies, users.Select(a => a.name));
            foreach (Assembly user in users)
            {
                string file = CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName(user.name);
                CollectionAssert.Contains(JsonUtility.FromJson<Asmdef>(File.ReadAllText(file)).defineConstraints, RelaySetup.DevSymbol, file);
            }
            // The game must not need any of them, or a release build would not compile.
            foreach (Assembly other in all.Except(users))
                CollectionAssert.IsEmpty(other.assemblyReferences.Select(r => r.name).Intersect(WindowsBuild.DevAssemblies), other.name);

            // The last look at a finished build finds both, in any folder.
            string build = Path.Combine(Path.GetTempPath(), "relay-build-test-" + Guid.NewGuid().ToString("N"));
            try
            {
                string managed = Path.Combine(build, "Relay_Data", "Managed");
                Directory.CreateDirectory(managed);
                File.WriteAllText(Path.Combine(managed, "Relay.Sim.dll"), "");
                CollectionAssert.IsEmpty(WindowsBuild.DevFilesIn(build));
                foreach (string name in WindowsBuild.DevAssemblies) File.WriteAllText(Path.Combine(managed, name + ".dll"), "");
                Assert.AreEqual(WindowsBuild.DevAssemblies.Length, WindowsBuild.DevFilesIn(build).Length);
            }
            finally
            {
                Directory.Delete(build, true);
            }
        }
    }
}
