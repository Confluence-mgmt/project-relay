python3 - <<'P'
p='Tests/Unity/Relay.Game.CloudTests/ResultScreenTests.cs'
s=open(p).read()
s=s.replace('''                for (int i = 0; i < 40; i++) Engine.Frame();
                return (GC.GetAllocatedBytesForCurrentThread() - before) / 40;
            }
            Measure(true);''','''                var line = new long[40];
                for (int i = 0; i < 40; i++) { long b = GC.GetAllocatedBytesForCurrentThread(); Engine.Frame(); line[i] = GC.GetAllocatedBytesForCurrentThread() - b; }
                TestContext.Progress.WriteLine($"PROBE {isHeld} " + string.Join(" ", line));
                return (GC.GetAllocatedBytesForCurrentThread() - before) / 40;
            }
            Measure(true);''',1)
open(p,'w').write(s)
P
dotnet build Tests/Unity/Relay.Game.CloudTests 2>&1 | grep -E "error|Elapsed" | sort -u
show() { grep -E "PROBE|without the|But was" o.txt | cut -c1-330; }
echo "== no tiering"; DOTNET_TieredCompilation=0 dotnet test Tests/Unity/Relay.Game.CloudTests --no-build --filter "FullyQualifiedName~Tab_makes" --logger "console;verbosity=normal" > o.txt 2>&1; show
echo "== no pgo"; DOTNET_TieredPGO=0 dotnet test Tests/Unity/Relay.Game.CloudTests --no-build --logger "console;verbosity=normal" > o.txt 2>&1; show
for d in 0 1 5; do echo "== delay $d"; DOTNET_TC_CallCountingDelayMs=$d dotnet test Tests/Unity/Relay.Game.CloudTests --no-build --logger "console;verbosity=normal" > o.txt 2>&1; show; done
