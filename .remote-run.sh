dotnet build Tests/Relay.Tools.Tests --nologo -v quiet 2>&1 | grep -E "error|Error" | sort -u | head -20
dotnet run -c Release --project Tools/Relay.Tools -- matrix accept
echo ==KNOWN; cat Tools/Relay.Tools/Matrix/known.txt; echo ==PAGE; cat docs/design/MATRIX.md; echo ==STOP
time dotnet test Tests/Relay.Tools.Tests --no-build --nologo --filter "FullyQualifiedName~Matrix" --logger "console;verbosity=normal" 2>&1 | grep -vE "xUnit.net|at System" | cut -c1-500 | head -150
