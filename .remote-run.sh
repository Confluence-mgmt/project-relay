dotnet build Relay.slnx -v q 2>&1 | grep -E "error" | sort -u | cut -c60-400 | head -30
for p in Tests/Relay.Protocol.Tests Tests/Relay.Server.Tests Tests/Unity/Relay.Game.CloudTests Tests/Relay.Client.Tests Tests/Relay.Content.Tests; do dotnet test $p --no-build 2>&1 | grep -vE "^\s+at |^  Passed" | cut -c1-300 | tail -40; done
