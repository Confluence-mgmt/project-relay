export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
timeout 1200 dotnet test Tests/Relay.Sim.Tests --blame-hang-timeout 5m 2>&1 | grep -E "^  Failed|Expected|Actual|error|Passed!|Failed!|^   [A-Za-z(]|cs:line|hang|abort" | grep -v "System\.R\|InvokeStub\|xUnit" | awk '!a[$0]++' | cut -c1-280 | head -200
