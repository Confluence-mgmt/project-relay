export PATH="$HOME/.dotnet:$PATH" DOTNET_NOLOGO=1
cd Tests/Unity/Relay.Game.CloudTests
dotnet build -v q --nologo 2>&1 | grep -E "error|Error" | sort -u | head -20
dotnet test --no-build --nologo --filter "FullyQualifiedName~ReviewProbes" --logger "console;verbosity=normal" 2>&1 | grep -vE "^\s+at (NUnit|System|Microsoft)" | cut -c1-600 | grep -E "PROBE|Failed |Total|Passed (Monkey|Hostile|Quiet)|But was|Service_gone" 
exit 0
