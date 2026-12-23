export DOTNET_NOLOGO=1
dotnet test Tests/Relay.Tools.Tests -c Release --filter FullyQualifiedName~ProbeTests 2>&1 | grep -E "error|Passed|Failed|xception" | sort -u | head -20
cat /tmp/probe-out.txt
rm Tests/Relay.Tools.Tests/Matrix/ProbeTests.cs
echo "== rehearse"; dotnet run -c Release --project Tools/Relay.Tools -- matrix rehearse | cut -c1-230
echo "== one core"; DOTNET_PROCESSOR_COUNT=1 dotnet run -c Release --project Tools/Relay.Tools -- matrix rehearse | tail -1
