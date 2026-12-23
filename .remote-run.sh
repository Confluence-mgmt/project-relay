export PATH="$HOME/.dotnet:/opt/dotnet:$PATH"
dotnet test Tests/Relay.Server.Tests --nologo --filter "FullyQualifiedName~BountySecret|FullyQualifiedName~UnitVisibility" 2>&1 | grep -E "error|Fail|Pass|Expected|Actual|↑|↓" | cut -c1-300 | head -30
