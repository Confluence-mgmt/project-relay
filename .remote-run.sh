for p in Protocol Client Server Service Rooms Content Tools Architecture; do [ -d Tests/Relay.$p.Tests ] && dotnet test Tests/Relay.$p.Tests 2>&1 | grep -vE "^\s+at (System|Xunit)|->|warn" | cut -c1-600 | grep -A14 -E "^\s+Failed |Failed!|Passed!|error" | head -150; done
dotnet test Tests/Unity/Relay.Game.CloudTests 2>&1 | grep -A8 -E "^\s+Failed |Failed!|Passed!|error" | cut -c1-300 | head -90
