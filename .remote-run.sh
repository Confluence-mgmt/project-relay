export RELAY_MATCHES=8
dotnet test Tests/Relay.Sim.Tests -p:Optimize=true --nologo --filter "FullyQualifiedName~Bot|FullyQualifiedName~Kick" 2>&1 | grep -E "error|FAIL|Actual|Passed!|Failed!" | sort -u
dotnet test Tests/Relay.Tools.Tests -p:Optimize=true --nologo --filter "FullyQualifiedName~BotLevel|FullyQualifiedName~WholeMatch" 2>&1 | grep -E "error|FAIL|Actual|\(|Passed!|Failed!" | sort -u | head
D="dotnet Tools/Relay.Tools/bin/Release/net10.0/Relay.Tools.dll"; dotnet build Tools/Relay.Tools -c Release --nologo -v quiet | grep " error "
for s in exact strong regular beginner; do $D match --count 60 --skill $s --heroes jinwoo,braum,kite | sed -n 2,14p; done
