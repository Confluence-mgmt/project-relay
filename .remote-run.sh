dotnet build Relay.slnx 2>&1 | grep -E "error|Elapsed" | sort -u | head
dotnet test Tests/Relay.Client.Tests --no-build 2>&1 | tail -1
one() { dotnet test Tests/Unity/Relay.Game.CloudTests --no-build --logger "console;verbosity=normal" > o$1.txt 2>&1; grep -hE "without the|no minions|But was|Failed |     Passed: |Assert" o$1.txt | cut -c1-200; }
one 0
echo "== six at a time on four cores, twice"
for r in 1 2; do for i in 1 2 3 4 5 6; do one $r$i & done; wait; done
