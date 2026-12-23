export DOTNET_NOLOGO=1
f(){ grep -E " error |\[FAIL\]|Expected|Actual|Assert|Passed!|Failed!|Tests\.cs:line|matrix:" | cut -c1-300 | awk '!s[$0]++' | head -${1:-90}; }
echo "== kite"; dotnet test Tests/Relay.Sim.Tests --filter "FullyQualifiedName~KiteTests" 2>&1 | f
echo "== matrix"; dotnet run -c Release --project Tools/Relay.Tools -- matrix check 2>&1 | tail -60 | cut -c1-400
echo "== rest"; dotnet test Tests/Relay.Sim.Tests 2>&1 | f
dotnet test Tests/Relay.Client.Tests 2>&1 | f
dotnet test Tests/Unity/Relay.Game.CloudTests 2>&1 | f
dotnet test Tests/Relay.Server.Tests 2>&1 | f
