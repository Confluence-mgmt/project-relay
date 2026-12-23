export DOTNET_NOLOGO=1
f(){ grep -E "error|\[FAIL\]|Expected|Actual|Assert|Passed!|Failed!|Tests\.cs:line" | cut -c1-260 | awk '!s[$0]++' | head -${1:-150}; }
for t in Tests/Relay.Sim.Tests Tests/Relay.Server.Tests Tests/Relay.Architecture.Tests Tests/Relay.Tools.Tests; do echo "== $t"; dotnet test $t 2>&1 | f; done
