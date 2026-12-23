for p in Relay.slnx; do dotnet build $p -v q 2>&1 | grep -E "error|Warn|Elapsed" | sort -u | head -60; done
dotnet test Relay.slnx --no-build 2>&1 | grep -E "^\s+Failed |^Failed!|^Passed!|Error Message|Expected|Actual|Not in|Assert" -A3 | cut -c1-330 | head -330
