G() { grep -E "error|^ +(Failed|Passed)|: of 100|dashes|matches:|Actual|on .* from" | sort -u | head -40; }
dotnet test Tests/Relay.Sim.Tests --filter "FullyQualifiedName~BotHandsTests|FullyQualifiedName~AttackReachTests|FullyQualifiedName~Lunge_does" --logger "console;verbosity=detailed" 2>&1 | G
dotnet test Tests/Relay.Server.Tests --filter "FullyQualifiedName~The_middle_of|FullyQualifiedName~A_mark_is" --logger "console;verbosity=detailed" 2>&1 | G
dotnet test Tests/Unity/Relay.Game.CloudTests --filter "FullyQualifiedName~StripView" --logger "console;verbosity=detailed" 2>&1 | G
RELAY_MATCHES=12 dotnet test Tests/Relay.Tools.Tests --filter "FullyQualifiedName~VexMatchTests" --logger "console;verbosity=detailed" 2>&1 | G
