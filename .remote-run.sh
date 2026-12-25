dotnet build Relay.slnx --nologo -v quiet -p:Optimize=true 2>&1 | grep -E "error" | sort -u | head
t() { echo "== $1"; timeout 150 dotnet test Tests/$1 --no-build --nologo --blame-hang-timeout 100s 2>&1 | grep -aE "^  Failed |Passed!|Failed!|^   [A-Z0-9(]|Expected:|Actual:|hang" | cut -c1-240 | head -50; }
t Relay.Protocol.Tests; t Relay.Server.Tests; t Relay.Client.Tests; t Relay.Content.Tests; t Relay.Sim.Tests
