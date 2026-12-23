dotnet build Tests/Unity/Relay.Game.CloudTests --nologo -v quiet -p:Optimize=true 2>&1 | tail -3
one() { dotnet test Tests/Unity/Relay.Game.CloudTests --no-build > o$1.txt 2>&1; grep -hE "  Failed|bytes|Expected|But was|Passed!|Failed!" o$1.txt; }
echo "== whole, five at once on four cores, 20 runs"
for r in 1 2 3 4; do for i in 1 2 3 4 5; do one $r$i & done; wait; done
