export RELAY_MATCHES=${N:-8}
dotnet build Tests/Relay.Sim.Tests -p:Optimize=true --nologo -v quiet | grep " error "
dotnet test --no-build Tests/Relay.Sim.Tests --nologo --logger "console;verbosity=detailed" --filter "FullyQualifiedName~Bot|FullyQualifiedName~Kick" 2>&1 | grep -vE "^  Passed|Determining|Restored|->" | grep -E "error|\[FAIL\]|Failure|Expected|Actual|Passed:|Failed:|won|died|beats|minute|stand |hit |never|answered|blocked|, line| to " | sort -u | head -70
RELAY_MATCHES=200 dotnet test Tests/Relay.Sim.Tests --no-build --nologo --logger "console;verbosity=detailed" --filter "FullyQualifiedName~BotLevelTests" 2>&1 | grep -E "won|died|beats|stand|minute|FAIL|Actual" | sort -u
