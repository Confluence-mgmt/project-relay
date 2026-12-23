export DOTNET_NOLOGO=1
dotnet test Tests/Relay.Sim.Tests --filter "FullyQualifiedName~OrderTests|FullyQualifiedName~Random_play|FullyQualifiedName~T19|FullyQualifiedName~CommandTests|FullyQualifiedName~cheap" 2>&1 | grep -E "error|\[FAIL\]|Expected|Actual|Assert|Passed!|Failed!|Tests\.cs:line|took" | cut -c1-260 | awk '!s[$0]++'
