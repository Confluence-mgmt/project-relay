export DOTNET_NOLOGO=1
dotnet test Tests/Relay.Tools.Tests --filter FullyQualifiedName~ProbeTests 2>&1 | grep -E "error|Passed|Failed|xception" | sort -u | head
cat /tmp/probe-out.txt; rm Tests/Relay.Tools.Tests/Matrix/ProbeTests.cs
M=Tools/Relay.Tools/Matrix/Causes.cs; cp $M /tmp/c
t(){ dotnet test Tests/Relay.Tools.Tests --filter "FullyQualifiedName~MatrixTests&FullyQualifiedName!~Ready_for_six" 2>&1 | grep -E '^(Passed|Failed)!|error CS'|head -1; cp /tmp/c $M; }
sed -i 's/swing <= Math.Max(/swing <= 99999 + Math.Max(/' $M; cmp -s $M /tmp/c && echo NOTAPPLIED; echo "no cap:"; t
