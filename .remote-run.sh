dotnet build Tests/Relay.Tools.Tests --nologo -v quiet 2>&1 | grep -E "error|Error" | sort -u | head -20
time dotnet test Tests/Relay.Tools.Tests --no-build --nologo --filter "FullyQualifiedName~Matrix" --logger "console;verbosity=normal" 2>&1 | grep -vE "xUnit.net|at System" | cut -c1-500 | head -150
time dotnet run -c Release --project Tools/Relay.Tools -- matrix accept
echo ==PAGE; sed -n '/^## Played/,$p' docs/design/MATRIX.md | grep -E "matches|no verdict|OneTick|Lost|Cause|open"
