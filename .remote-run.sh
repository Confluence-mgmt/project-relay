export DOTNET_NOLOGO=1
f(){ grep -E "error|\[FAIL\]|^  Failed |Expected|But was|Actual|Assert|Passed!|Failed!|Tests\.cs:line" | cut -c1-260 | awk '!s[$0]++' | head -${1:-150}; }
for t in Tests/Relay.Sim.Tests Tests/Relay.Server.Tests; do echo "== $t"; dotnet test $t 2>&1 | f; done
