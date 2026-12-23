export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
M=Game/Packages/com.relay.core/Runtime/Content/Map/CrossroadsMap.cs; V=Game/Packages/com.relay.core/Runtime/Sim/Vision/SightMap.cs; L=Game/Packages/com.relay.core/Runtime/Sim/Loop/Simulation.cs
f() { dotnet build Relay.slnx --nologo -v quiet -p:Optimize=true 2>&1 | grep " error " | sort -u | head -3; dotnet test Tests/Relay.Content.Tests --no-build --nologo --filter "MapTests|MatchMapsTests" 2>&1 | grep -E "\[FAIL\]|^(Passed|Failed)!|hidden heroes"; dotnet test Tests/Relay.Sim.Tests --no-build --nologo --filter "Vision|Brush|FollowingShot|WalkingCast|Shoulder" 2>&1 | grep -E "\[FAIL\]|^(Passed|Failed)!"; dotnet test Tests/Relay.Server.Tests --no-build --nologo --filter "$S" 2>&1 | grep -E "\[FAIL\]|^(Passed|Failed)!"; }
S="Hacker|Visib"
echo "### as it is"; f
S="VisibilityTests"
m() { cp $2 /tmp/x; python3 - "$2" "$3" "$4" <<'P'
import sys
p,a,b=sys.argv[1:]; s=open(p).read(); assert a in s,a; open(p,'w').write(s.replace(a,b,1))
P
echo "### $1"; f | sed 's/.*Tests\.\(.*Tests\.\)/  \1/'; cp /tmp/x $2; }
m "patch 1 m nearer" $M "UpperBrush = new Vec2(-20_000, 13_250)" "UpperBrush = new Vec2(-19_500, 14_250)"
m "no lingering" $V "Vision.IsRevealed(currentEnd, tick) ? RevealEnd(place, tick, currentEnd) : currentEnd;" "currentEnd;"
m "brush shows everybody" $V "Vision.IsRevealed(currentEnd, tick) ? RevealEnd(place, tick, currentEnd) : currentEnd;" "RevealEnd(place, tick, currentEnd);"
m "lingers one tick too long" $V "Vision.IsRevealed(currentEnd, tick) ?" "tick <= currentEnd && currentEnd > 0 ?"
m "lingers from the place before the walk" $L "_sight.Linger(hero.Position," "_sight.Linger(hero.RoutePlace,"
exit 0
