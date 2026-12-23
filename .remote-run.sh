S=Game/Packages/com.relay.core/Runtime/Sim; C=$S/Combat/CombatStage.cs; M=$S/Movement/MovementStage.cs
cp $C /tmp/C; cp $M /tmp/M
t(){ o=$(dotnet test Tests/Relay.Sim.Tests --filter "FullyQualifiedName~AttackReachTests" 2>&1); cmp -s $C /tmp/C && cmp -s $M /tmp/M && echo "(nothing changed)"; echo "$1: $(echo "$o" | grep -oE 'error CS.{80}|AttackReachTests\.[A-Za-z_]+ \[FAIL\]|^Passed!' | sort -u | tr '\n' ' ')"; cp /tmp/C $C; cp /tmp/M $M; }
t baseline
sed -i 's/!Ranges.InRange(now, structure.Place, reach) \&\& Ranges.InRange(next/Ranges.InRange(next/' $C; t "inside the ring stands"
sed -i 's/if (!structure.IsAlive || structure.Team == hero.Team) continue;/if (structure.Team == hero.Team) continue;/' $C; t "fallen gate counts"
sed -i 's/Separation.Overlap(next, body, reachMm) \&\& .*;/Separation.Overlap(next, body, reachMm);/' $C; t "touching holds"
sed -i 's/if (!hero.Windup.HasValue)$/if (hero.IsAlive)/' $C; t "a step ends the lost chase"
python3 - <<'P'
p='Game/Packages/com.relay.core/Runtime/Sim/Movement/MovementStage.cs'; s=open(p).read()
l="            Landings.Resolve(tick.Landing, bodies, living.FindAll(h => Dashes.IsCharging(h, world.Tick)), terrain);\n"
assert l in s; open(p,'w').write(s.replace(l,""))
P
t "no landing"
sed -i 's/var places = Separation.Resolve(bodies, terrain);/var places = bodies.ConvertAll(b => b.Position).ToArray();/' $M; t "nobody makes room"
sed -i 's/WouldTouch(now, next, other.Position, hero.Def.RadiusMm + other.Def.RadiusMm)/false/' $C; t "steps into bodies"
