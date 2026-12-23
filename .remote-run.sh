export DOTNET_NOLOGO=1
t() { dotnet test $1 -p:Optimize=true --nologo -v n --filter "$2" 2>&1 | grep -E "\[FAIL\]|bytes for|Expected|Actual|Passed!|Failed!|Total tests|     Passed:|     Failed:|error CS" | sort -u | head -12; }
F=Game/Packages/com.relay.core/Runtime/Sim/Navigation/PathFinder.cs; cp $F /tmp/pf
L=$(grep -n "public PathResult Find(MapSide" $F | cut -d: -f1)
ins() { cp /tmp/pf $F; sed -i "$((L+1))s/{/{ $1/" $F; sed -i "${L}i public static object? ZKeep; public static int ZCount;" $F; }
echo "== unchanged"; t Tests/Relay.Sim.Tests Fast_enough_for_six
echo "== 100 bytes in every search"; ins 'ZKeep = new byte[76];'; t Tests/Relay.Sim.Tests Fast_enough_for_six
echo "== 100 bytes in every 50th search, 2 KB in all"; ins 'if (++ZCount % 50 == 0) ZKeep = new byte[76];'; t Tests/Relay.Sim.Tests Fast_enough_for_six
echo "== 100 bytes in every 10th"; ins 'if (++ZCount % 10 == 0) ZKeep = new byte[76];'; t Tests/Relay.Sim.Tests Fast_enough_for_six
cp /tmp/pf $F
for p in Sim Client Protocol Content; do f=Tests/Relay.$p.Tests/Relay.$p.Tests.csproj; cp $f /tmp/p; sed -i '/ConcurrentGarbageCollection/d' $f; echo "== $p without the setting"; t Tests/Relay.$p.Tests Nothing_collects_beside; cp /tmp/p $f; done
