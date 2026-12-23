export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
dotnet test Relay.slnx 2>&1 | grep -E "^  Failed|Error Message|Expected|Actual|error|Passed!|Failed!|^   [A-Za-z(]" | cut -c1-260 | head -330
