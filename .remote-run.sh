set -e
B=33438bccce2b9c5a81d59cdcd8ac60225ef56c16
export REV_N=${1:-120}
git fetch -q --depth=1 origin $B; git worktree add -q /tmp/base $B
cp Tests/Relay.Sim.Tests/Bots/RevTests.cs /tmp/base/Tests/Relay.Sim.Tests/Bots/
for d in "$PWD" /tmp/base; do echo "=== $d"; cd $d
 dotnet test Tests/Relay.Sim.Tests -c Release --filter "FullyQualifiedName~Rev" --logger "console;verbosity=detailed" 2>&1 | grep -v "^ *$\|warn\|Discover\|Start" | tail -60; done
