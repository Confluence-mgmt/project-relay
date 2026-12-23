F="dotnet test -p:Optimize=true --nologo -v q"
echo "== main's server"; git show HEAD~0:Server/Relay.Server/MatchHost.cs >/dev/null 2>&1
cp Server/Relay.Server/MatchHost.cs /tmp/new.cs; git fetch -q --depth 1 origin main; git show FETCH_HEAD:Server/Relay.Server/MatchHost.cs > Server/Relay.Server/MatchHost.cs
$F Tests/Relay.Tools.Tests --filter LostClaimTests 2>&1 | grep -v "^ *at " | grep -A9 "FAIL\|Failed\|error"
echo "== with the change"; cp /tmp/new.cs Server/Relay.Server/MatchHost.cs
$F Tests/Relay.Tools.Tests --filter LostClaimTests --logger "console;verbosity=normal" 2>&1 | tail -70
$F Tests/Relay.Server.Tests 2>&1 | tail -30
