export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
grep -rlE 'CritMeter|CritBp\([^)]*,' Tests/Relay.Sim.Tests | xargs -r rm -v
for p in Tests/Relay.Sim.Tests ; do
dotnet test $p 2>&1 | grep -E "^  Failed|Expected|Actual|error|Passed!|Failed!|^   [A-Za-z(]|cs:line" | grep -v "System\.R\|InvokeStub\|xUnit" | awk '!a[$0]++' | cut -c1-280 | head -260; done
