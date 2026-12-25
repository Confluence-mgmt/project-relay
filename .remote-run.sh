B=33438bccce2b9c5a81d59cdcd8ac60225ef56c16
git fetch -q --depth=1 origin $B; git worktree add -q /tmp/base $B; cd /tmp/base
RELAY_MATCHES=200 RELAY_FROM=4242000 dotnet test Tests/Relay.Sim.Tests -c Release --filter "FullyQualifiedName~BotLevelTests.No_level|FullyQualifiedName~BotLevelTests.Beginner_can" --logger "console;verbosity=detailed" 2>&1 | grep "longest\|won\|alone\|Passed\|Failed\|error"
