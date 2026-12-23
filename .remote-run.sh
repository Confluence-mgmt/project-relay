dotnet test Tests/Relay.Tools.Tests --filter "FullyQualifiedName~E_who|FullyQualifiedName~D_presses" --logger "console;verbosity=detailed" 2>&1 | grep -E "REV|error CS|Failed"
bash scripts/playtest.sh --here 40 | sed '1,/^SHEET/d' | grep -E "nothing_to_do|press_percent|win_percent|kills_per_death|deaths_per"
