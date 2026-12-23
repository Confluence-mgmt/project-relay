python3 - <<'E'
p='Tests/Unity/Relay.Game.CloudTests/ScreenLookTests.cs'; s=open(p).read()
s=s.replace('return (GC.GetAllocatedBytesForCurrentThread() - before) / 40;','long all = GC.GetAllocatedBytesForCurrentThread() - before; System.IO.File.AppendAllText("/tmp/each.txt", all + "\\n"); return all / 40;')
open(p,'w').write(s)
E
dotnet build Tests/Unity/Relay.Game.CloudTests --nologo -v q 2>&1 | tail -3
for i in 1 2 3 4 5 6 7 8 9 10 11 12; do DOTNET_TieredPGO=0 dotnet test Tests/Unity/Relay.Game.CloudTests --no-build --nologo 2>&1 | grep -E "bytes|Failed!"; done; sort /tmp/each.txt | uniq -c
