export RELAY_MATCHES=${N:-8}
dotnet test Tests/Relay.Sim.Tests -p:Optimize=true --nologo --logger "console;verbosity=detailed" --filter "FullyQualifiedName~Bot|FullyQualifiedName~Kick" 2>&1 | grep -vE "^  Passed|Determining|Restored|->" | grep -E "error|\[FAIL\]|Failure|Expected|Actual|Passed:|Failed:|won|died|beats|minute|stand |hit |never|answered|blocked|, line| to " | sort -u | head -70
