dotnet build Tests/Relay.Server.Tests --nologo -v quiet -p:Optimize=true 2>&1 | grep -E " error " | sort -u | head
dotnet test Tests/Relay.Server.Tests --no-build --nologo --filter Hacker --logger "console;verbosity=detailed" 2>&1 | grep -E "hidden heroes|Failed|Passed|Error|seed" | cut -c1-300
exit 0
