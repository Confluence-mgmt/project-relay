export DOTNET_NOLOGO=1
f(){ grep -E "error|^  Failed|\[FAIL\]|Expected|Actual|Assert|Error Message|Passed!|Failed!|Tests\.cs:line" | cut -c1-260 | awk '!s[$0]++' | head -${1:-80}; }
echo "== new"; dotnet test Tests/Relay.Sim.Tests --filter "FullyQualifiedName~OrderTests" 2>&1 | f
echo "== client"; dotnet test Tests/Relay.Client.Tests 2>&1 | f
echo "== unity"; dotnet test Tests/Unity/Relay.Game.CloudTests 2>&1 | f
echo "== protocol"; dotnet test Tests/Relay.Protocol.Tests 2>&1 | f
