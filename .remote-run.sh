export DOTNET_NOLOGO=1
dotnet test Tests/Relay.Tools.Tests --filter FullyQualifiedName~ProbeTests 2>&1 | grep -E "error|Passed|Failed|xception" | sort -u | head -20
cat /tmp/probe-out.txt
rm Tests/Relay.Tools.Tests/Matrix/ProbeTests.cs
