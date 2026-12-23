dotnet build Relay.slnx --nologo -v quiet -p:Optimize=true 2>&1 | grep -E " error " | sort -u | head
for p in Sim Client Protocol Server; do dotnet test Tests/Relay.$p.Tests --no-build --nologo 2>&1 | grep -E "^(Passed|Failed)!|^  Failed "; done
dotnet test Tests/Unity/Relay.Game.CloudTests --no-build --nologo 2>&1 | grep -E "^(Passed|Failed)!|^  Failed "
dotnet test Tests/Relay.Tools.Tests --no-build --nologo 2>&1 | grep -E "^(Passed|Failed)!|^  Failed |one core"
