export PATH="$HOME/.dotnet:$PATH"
for t in Sim Client; do (dotnet test Tests/Relay.$t.Tests --nologo --filter "FullyQualifiedName~Probe104" --logger "console;verbosity=detailed" 2>&1 | grep -vE "xUnit|VSTest|^\s*$|dll$|->|Restored|Determining|Standard Output" | cut -c1-900 | awk '!/error/||!s[$0]++' | head -120) > $t.txt & done; wait; cat Sim.txt Client.txt
