dotnet build Tests/Relay.Sim.Tests -p:Optimize=true --nologo 2>&1 | grep -E "error|Elapsed" | sort -u
for i in 1 2 3; do for g in 1 0; do WHAT="concurrent=$g" DOTNET_gcConcurrent=$g dotnet test Tests/Relay.Sim.Tests --no-build --nologo --filter "FullyQualifiedName~ProbeTests" 2>&1 | grep -aE "Failed|error"; done; done
cut -c1-400 /tmp/probe.txt
