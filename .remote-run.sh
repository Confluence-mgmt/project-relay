P=Tests/Unity/Relay.Game.CloudTests
t(){ dotnet build $P > /tmp/b.txt 2>&1 || tail -5 /tmp/b.txt; for i in 1 2 3 4 5 6; do dotnet test $P --no-build 2>&1 | grep -E 'Failed |But was|Passed!|Failed!' | tr '\n' ' ' | cut -c1-260; echo; done; }
echo "HEAD"; t
git fetch -q --depth 1 https://github.com/Confluence-mgmt/project-relay.git be9e4eabda3b24587286895ffb1c201382f9d868 2>/dev/null || git fetch -q --depth 1 origin be9e4eabda3b24587286895ffb1c201382f9d868; git worktree add -q /tmp/m FETCH_HEAD; cd /tmp/m; echo "MAIN $(git rev-parse --short HEAD)"; t
