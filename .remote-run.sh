for p in Tools/Relay.Tools Tests/Relay.Sim.Tests Tests/Relay.Protocol.Tests Tests/Relay.Client.Tests Tests/Relay.Server.Tests Tests/Relay.Tools.Tests; do dotnet build $p 2>&1 | grep -E "error|rror\(s\)" | sort -u | cut -c1-260 | head -12; done
ls Tests/Unity; for p in Tests/Unity/*/; do [ -f $p/*.csproj ] && dotnet build $p 2>&1 | grep -E "error|rror\(s\)" | sort -u | cut -c1-260 | head; done
