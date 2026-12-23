mkdir -p /tmp/T-100-builder
T(){ timeout 200 dotnet test Tests/Relay.Service.Tests --nologo -v q --filter "$1" 2>&1 | grep -E "error|FAIL|Passed!|Failed!|Message|Expected|Actual|Tests.cs|Exception" | head -9; }
for i in 1 2 3 4; do T "News|Hostile"; done
cp Server/Relay.Service/Lobby.cs /tmp/L.cs; cp Server/Relay.Service/ServiceHost.cs /tmp/H.cs
echo M1; sed -i 's/if (code != null) Tell(code);/_ = code;/' Server/Relay.Service/Lobby.cs; T News; cp /tmp/L.cs Server/Relay.Service/Lobby.cs
echo M2; sed -i 's/Bucket(\$"address {AddressOf(context)}"/Bucket("address"/' Server/Relay.Service/ServiceHost.cs; T Hostile; cp /tmp/H.cs Server/Relay.Service/ServiceHost.cs
