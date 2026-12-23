export DOTNET_NOLOGO=1
cp zb.txt Tests/Relay.Sim.Tests/ZBytes.cs
dotnet build Tests/Relay.Sim.Tests -p:Optimize=true --nologo -v q 2>&1 | grep -E "error|Warn|Elapsed" | head -5
for c in 1 0 1 0; do echo "gcConcurrent=$c" >> /tmp/zbytes.txt; DOTNET_gcConcurrent=$c dotnet test Tests/Relay.Sim.Tests --no-build --nologo -v q 2>&1 | grep -E "\[FAIL\]|Passed!|Failed!"; done
cat /tmp/zbytes.txt
