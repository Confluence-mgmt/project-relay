export PATH="$HOME/.dotnet:$PATH" DOTNET_NOLOGO=1
cd Tests/Unity/Relay.Game.CloudTests
dotnet build -v q --nologo 2>&1 | grep -E "error|Error" | sort -u | head -20
timeout -k 5 600 dotnet test --no-build --nologo --filter "FullyQualifiedName~Lobby|FullyQualifiedName~RealService|FullyQualifiedName~ReviewProbes" --logger "console;verbosity=normal" 2>&1 | grep -vE "^\s+at (NUnit|System|Microsoft)" | cut -c1-500 | grep -vE "^\s+Passed |^$"
exit 0
