F=Tests/Relay.Tools.Tests/Duel/DuelCommandTests.cs
sed -i 's|^\( *\)Assert.All(new\[\] { 0, 3 }.*|&\n File.AppendAllText("/tmp/d.txt", $"came {blueCame} {redCame} end {player.World.Heroes[0].Position.X} {player.World.Heroes[3].Position.X} hp {player.World.Heroes[0].Hp} {player.World.Heroes[3].Hp} {tally}\\n");|' $F
dotnet build Tests/Relay.Tools.Tests -c Release --nologo 2>&1 | grep -E "error|Warn|Elapsed" | head
for i in 1 2 3 4 5 6 7; do [ $i -gt 4 ] && (for k in 1 2 3 4; do timeout 40 sh -c 'while :; do :; done' & done); dotnet test Tests/Relay.Tools.Tests -c Release --no-build --nologo --filter Three_processes 2>&1 | grep -E "Passed!|Failed!|Error Mess" -A1; done
cat /tmp/d.txt
