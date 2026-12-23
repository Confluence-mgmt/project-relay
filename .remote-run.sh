t() { dotnet test Tests/Relay.Tools.Tests --filter They_walk_out --logger "console;verbosity=detailed" 2>&1 | grep -E "went|Range|Actual|error|Passed Relay|Failed Relay"; }
t; sed -i 's/if (!scene.Memory.LeavesField) continue;/if (scene.Tick >= 0) continue;/' Game/Packages/com.relay.core/Runtime/Sim/Bots/Whole/BotMystic.cs; t
