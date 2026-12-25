S=Game/Packages/com.relay.core/Runtime/Sim; O=Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs
m(){ cp "$2" /tmp/k; python3 - "$2" "$3" "$4" <<'P' || { echo "MUT $1: PATTERN MISSING"; return; }
import sys
p,o,n=sys.argv[1:]; s=open(p).read(); assert o in s; open(p,'w').write(s.replace(o,n,1))
P
  echo "MUT $1:"; for d in $5; do dotnet test Tests/$d ${6:+--filter "$6"} > /tmp/o 2>&1; grep -E " error |Passed!|Failed!" /tmp/o | cut -c1-150 | head -2; grep -oE "Failed Relay[A-Za-z.]*\.[A-Za-z_]+" /tmp/o | sort | uniq -c | head -4; done; cp /tmp/k "$2"; }
L="FullyQualifiedName~Loop|FullyQualifiedName~World|FullyQualifiedName~Movement|FullyQualifiedName~Casting|FullyQualifiedName~Rampart|FullyQualifiedName~Match"
A="Relay.Sim.Tests Relay.Server.Tests"
m "start places stay" $S/World/TickData.cs "for (int i = 0; i < StartPositions.Length; i++) StartPositions[i] = world.Heroes[i].Position;" "" "Relay.Sim.Tests" "$L"
m "arrays by seat, not by hero" $S/World/KeptArrays.cs "_owners[hero.Seat] != hero" "_owners[hero.Seat] == null" "Relay.Sim.Tests" "$L"
m "way around keeps the old route" $S/Movement/MovementStage.cs "(Vec2[])hero.Route.Clone()" "hero.Route" "Relay.Sim.Tests" ""
m "ramparts sorted in place" $S/Navigation/RampartTerrain.cs "new List<Rampart>(known);" "known;" "Relay.Sim.Tests" ""
m "caughtAt stays" $S/Casting/Dashes.cs "caughtAt[i] = null;" "" "Relay.Sim.Tests" "$L"
m "friends pile up" $S/Movement/Landings.cs "_friends.Clear();" "" "Relay.Sim.Tests" "$L"
m "in the way piles up" $S/Movement/Landings.cs "inTheWay.Clear();" "" "Relay.Sim.Tests" "$L"
m "standing piles up" $S/Movement/Landings.cs "standing.Clear();" "" "Relay.Sim.Tests" "$L"
m "chain piles up" $S/Movement/MovementStage.cs "chain.Clear();" "" "Relay.Sim.Tests" ""
m "turns pile up" $S/Movement/MovementStage.cs "turns.Clear();" "" "Relay.Sim.Tests" "$L"
m "separation looks at old places" $S/Movement/Separation.cs "round > 0 && " "" "Relay.Sim.Tests" "$L"
m "kept through stays" $O "Through = null;" "" "Relay.Client.Tests" ""
m "one kept for both" $O "(_kept, _spare) = (kept, kept == _first ? _second : _first)" "_kept = kept" "Relay.Client.Tests" ""
m "way is no copy" $O "Array.Copy(_turns, hero.Route, _count);" "hero.Route = _turns.Length == _count ? _turns : hero.Route;" "Relay.Client.Tests" ""
m "minions: same though changed" Game/Packages/com.relay.client/Runtime/Client/ShownUnits.cs "bool isSame = _shown.Count == minions.Length;" "bool isSame = true;" "Relay.Client.Tests" ""
m "dead minions stay" Game/Packages/com.relay.client/Runtime/Client/ShownUnits.cs "else _minions.Remove(name);" "else _shown.Add(minions[i]);" "Relay.Client.Tests" ""
