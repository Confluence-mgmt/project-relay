export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
dotnet test Tests/Relay.Sim.Tests -c Release --logger "console;verbosity=detailed" --filter "FullyQualifiedName~Lanes.Trace" 2>&1 | grep -E "TT|error|Total"
