dotnet build Relay.slnx -v q 2>&1 | grep -E "error|Error" | sort -u | cut -c1-260 | head -40
dotnet test Tests/Relay.Sim.Tests 2>&1 | grep -E "^\s+Failed |Assert|Expected|Actual|\.cs:line|Failed!|Passed!|error|Not in|of 20" | cut -c1-230 | head -120
dotnet run -c Release --project Tools/Relay.Tools -- matrix accept 2>&1 | tail -60 | cut -c1-300
echo PAGE; git diff --stat; tar czf - docs/design/MATRIX.md Tools/Relay.Tools/Matrix/known.txt | base64 -w 200; echo ENDPAGE
