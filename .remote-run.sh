export DOTNET_NOLOGO=1
f(){ grep -E "error|\[FAIL\]|^  Failed |Expected|But was|Actual|Assert|Passed!|Failed!|Tests\.cs:line" | cut -c1-260 | awk '!s[$0]++' | head -${1:-150}; }
for t in Tests/Relay.Protocol.Tests Tests/Relay.Client.Tests Tests/Unity/Relay.Game.CloudTests Tests/Unity/Relay.Game.EditModeTests Tests/Relay.Architecture.Tests; do echo "== $t"; dotnet test $t 2>&1 | f; done
