export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
F=Tests/Relay.Tools.Tests/Ping/PingTests.cs
go(){ sed -i 's/BandDuels = 16;/BandDuels = 80;/; s/Assert.Equal(3 \* Roster.All.Count, report.Bands.Count);/Assert.Fail(text);/' $F; dotnet test Tests/Relay.Tools.Tests --filter "FullyQualifiedName~Within_the_bands" 2>&1 | grep -E " ms (jinwoo|braum|kite)|error"; git checkout -q -- $F 2>/dev/null; }
echo MINE; go
sed -i 's/controlTick: 24/controlTick: 45/; s/new DashDef(firstTick: 3, ticks: 9, distanceMm: 2_000/new DashDef(firstTick: 6, ticks: 18, distanceMm: 2_000/; s/releaseTick: 12, damage: 300, widthMm: 2_000/releaseTick: 27, damage: 300, widthMm: 2_500/' Game/Packages/com.relay.core/Runtime/Sim/Heroes/Jinwoo/JinwooKit.cs
echo MINE_OLD_KICK; go
git fetch -q --depth 1 origin e2a15c4a 2>/dev/null || git fetch -q --depth 1 origin main; git checkout -q -f FETCH_HEAD; echo MAIN $(git rev-parse --short HEAD); go
