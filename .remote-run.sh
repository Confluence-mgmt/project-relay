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
dotnet test Tests/Unity/Relay.Game.CloudTests --no-build --logger "console;verbosity=normal" > o.txt 2>&1; grep -E "PROBE|without the|bytes|But was|Failed |Passed: " o.txt | cut -c1-330
dotnet test Tests/Relay.Client.Tests 2>&1 | tail -2