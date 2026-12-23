export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
for p in Tests/Relay.Tools.Tests Tests/Relay.Server.Tests; do
dotnet test $p 2>&1 | grep -E "^  Failed|Expected|Actual|error|Passed!|Failed!|^   [A-Za-z(]|cs:line" | grep -v "System\.R\|InvokeStub\|xUnit" | awk '!a[$0]++' | cut -c1-280 | head -160; done
