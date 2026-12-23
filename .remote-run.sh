export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
dotnet test Tests/Relay.Sim.Tests --filter "FullyQualifiedName~HeroRoute" --logger "console;verbosity=detailed" 2>&1 | grep -E "done|error|   |Assert" | grep -v "xUnit\|Restor" | cut -c1-240
N=200 
for p in Sim Server Protocol Client Tools Content Architecture; do echo "== $p"; timeout 900 dotnet test Tests/Relay.$p.Tests --blame-hang-timeout 4m 2>&1 | grep -vE "^\s+at (System|Xunit|Interop)|Determ|Restored|warn|dll$|xUnit.net" | cut -c1-330 | tail -120; done
