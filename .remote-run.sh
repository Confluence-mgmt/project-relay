set +e
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 RELAY_MATCHES=60
git fetch -q --depth 1 origin claude/T-110-stats-alive && git worktree add -q /tmp/base FETCH_HEAD
for d in $PWD /tmp/base; do echo "=== $d"; (cd $d; dotnet test Tests/Relay.Sim.Tests -p:Optimize=true --filter "BotLevelTests" --logger "console;verbosity=detailed" 2>&1 | grep -E "error|won |longest|alone|beats|Passed|Failed|Actual|Range|minute" | head -50); done
