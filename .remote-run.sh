dotnet build Tests/Relay.Sim.Tests -p:Optimize=true --nologo 2>&1 | grep -E "error|Elapsed" | sort -u
for i in 1 2 3 4; do DOTNET_gcConcurrent=0 timeout 200 dotnet test Tests/Relay.Sim.Tests --no-build --nologo 2>&1 | grep -aE "Passed!|Failed!|\[FAIL\]|bytes for" | cut -c1-200; tail -1 /tmp/probe.txt | cut -c1-700; done
