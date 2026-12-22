dotnet build Tests/Relay.Tools.Tests --nologo -v quiet 2>&1 | grep -E "error|Error" | sort -u | head -20
time dotnet test Tests/Relay.Tools.Tests --no-build --nologo --filter "FullyQualifiedName~Matrix" --logger "console;verbosity=normal" 2>&1 | grep -vE "xUnit.net|at System" | cut -c1-900 | head -150
