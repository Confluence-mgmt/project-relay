export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
dotnet test Relay.slnx 2>&1 | grep -E "^  Failed|Error Message|Expected|Actual|error|Passed!|Failed!|^   [A-Za-z(]|guards [0-9]" | grep -v "System.R\|InvokeStub" | cut -c1-330 | head -250
