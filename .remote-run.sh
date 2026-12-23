export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
for p in Tests/Relay.Client.Tests Tests/Relay.Server.Tests Tests/Relay.Protocol.Tests Tests/Relay.Rooms.Tests Tests/Unity/Relay.Game.CloudTests Tests/Relay.Tools.Tests; do date
timeout 900 dotnet test $p 2>&1 | grep -E "^  Failed|Expected|Actual|error|Passed!|Failed!|^   [A-Za-z(]|cs:line" | grep -v "System\.R\|InvokeStub\|xUnit" | awk '!a[$0]++' | cut -c1-280 | head -160; done
