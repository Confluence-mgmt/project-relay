export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
F=Tests/Relay.Tools.Tests/Ping/PingTests.cs
go(){ sed -i 's/BandDuels = [0-9]*;/BandDuels = 250;/; s/Assert.Equal(3 \* Roster.All.Count, report.Bands.Count);/Assert.Fail(text);/' $F; dotnet test Tests/Relay.Tools.Tests --filter "FullyQualifiedName~Within_the_bands" 2>&1 | grep -E " ms (jinwoo|braum|kite)|error"; git checkout -q -- $F; }
echo MINE; go
git fetch -q --depth 1 https://github.com/Confluence-mgmt/project-relay.git claude/T-092-boxers-block; git checkout -q -f FETCH_HEAD; grep Current\ = Game/Packages/com.relay.core/Runtime/Sim/Replay/RulesVersion.cs; go
