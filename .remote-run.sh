dotnet build Tools/Probe -c Release -v q 2>&1 | grep -E "error|Elapsed" | head -5
P="dotnet Tools/Probe/bin/Release/net10.0/Probe.dll"
$P cheat 40 4400001 > /tmp/c.txt; wc -l < /tmp/c.txt; echo "blind $(grep -c 'differ on 0 ticks' /tmp/c.txt)"; echo "no unseen attacks $(grep -c 'attacks on unseen 0,' /tmp/c.txt)"; echo "with assault $(grep -c 'Assault' /tmp/c.txt)"; grep -v 'differ on 0 ticks' /tmp/c.txt | head
# can the probe see a leak at all?
sed -i 's/if (!hero.IsAlive || !isOwn \&\& !Sees(world.UnitAt(hero.Seat))) continue;/if (!hero.IsAlive) continue;/' Game/Packages/com.relay.core/Runtime/Sim/Bots/Whole/TeamView.cs
dotnet build Tools/Probe -c Release -v q 2>&1 | grep -E " error " | head -5
$P cheat 1 4400001 | cut -c1-120
