python3 - <<'P'
p='Tests/Unity/Relay.Game.CloudTests/ResultScreenTests.cs'
s=open(p).read()
s=s.replace('''                for (int i = 0; i < 40; i++) Engine.Frame();
                return (GC.GetAllocatedBytesForCurrentThread() - before) / 40;
            }
            Measure(true);''','''                var line = new long[40];
                for (int i = 0; i < 40; i++) { if (i == 10 || i == 25) for (int g = 0; g < 3; g++) { GC.Collect(); GC.WaitForPendingFinalizers(); } long b = GC.GetAllocatedBytesForCurrentThread(); Engine.Frame(); line[i] = GC.GetAllocatedBytesForCurrentThread() - b; }
                TestContext.Progress.WriteLine($"PROBE {isHeld} " + string.Join(" ", line));
                return (GC.GetAllocatedBytesForCurrentThread() - before) / 40;
            }
            Measure(true);''',1)
open(p,'w').write(s)
P
dotnet build Tests/Unity/Relay.Game.CloudTests 2>&1 | grep -E "error|Elapsed" | sort -u
show() { grep -E "PROBE|without the|But was" o.txt | cut -c1-330; }
dotnet test Tests/Unity/Relay.Game.CloudTests --no-build --logger "console;verbosity=normal" > o.txt 2>&1; show
echo "== the methods kept"
python3 - <<'P'
p='Tests/Unity/StandIns/UnityEngine/Engine.cs'
s=open(p).read()
s=s.replace("""        private static MethodInfo Find(Type type, string name) => type.GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);""","""        private static readonly Dictionary<(Type, string), MethodInfo> Methods = new Dictionary<(Type, string), MethodInfo>();

        private static MethodInfo Find(Type type, string name)
        {
            if (Methods.TryGetValue((type, name), out MethodInfo found)) return found;
            return Methods[(type, name)] = type.GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
        }""")
open(p,'w').write(s)
P
dotnet build Tests/Unity/Relay.Game.CloudTests 2>&1 | grep -E "error|Elapsed" | sort -u
dotnet test Tests/Unity/Relay.Game.CloudTests --no-build --logger "console;verbosity=normal" > o.txt 2>&1; show
grep -E "^\s+Failed |     Passed: |bytes" o.txt