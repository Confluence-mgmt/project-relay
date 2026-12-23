export DOTNET_NOLOGO=1; T=Tests/Relay.Sim.Tests/Bots/BotLevelTests.cs
python3 - <<'P'
f='Tests/Relay.Sim.Tests/Bots/BotLevelTests.cs'; s=open(f).read()
a="                    stuck[s] = isIdle && hero.MoveGoal.HasValue ? stuck[s] + 1 : 0;\n"
assert a in s
s=s.replace(a,a+'''                    if (stuck[s] == 61) lock (Usual) System.IO.File.AppendAllText("/tmp/stuck.txt", $"seed {seed} tick {world.Tick} seat {s} {(s % 3 == 0 ? "jinwoo" : s % 3 == 1 ? "braum" : "kite")} at {hero.Position} goal {hero.MoveGoal} order {hero.Order} route {hero.Route.Length} root {hero.Has(StatusKind.Root)} slow {hero.Has(StatusKind.Slow)} near [{string.Join("; ", world.Heroes.Where(h => h != hero && h.IsAlive && Ranges.InRange(h.Position, hero.Position, 2_500)).Select(h => $"{h.Seat} {h.Position} {h.Order} {h.MoveGoal}"))}] walls [{string.Join("; ", world.Ramparts.Where(r => r.IsUp(world.Tick)).Select(r => $"{r.Team} {r.Place} {(r.Place - hero.Position).Length} mm away, up {r.RiseTick}-{r.EndTick}"))}] minions {world.Minions.Count(m => m.IsAlive && Ranges.InRange(m.Place, hero.Position, 1_500))}\\n");
''')
s=s.replace("new[] { BotSkill.Beginner, BotSkill.Regular, BotSkill.Strong })\n            {\n                var played = Many(skill, skill);","new[] { BotSkill.Strong })\n            {\n                var played = Many(skill, skill);")
open(f,'w').write(s)
P
go(){ rm -f /tmp/stuck.txt; RELAY_MATCHES=240 dotnet test Tests/Relay.Sim.Tests -c Release --filter "FullyQualifiedName~No_level_ever" 2>&1 | grep -E " error " | head; echo "== $1: $(wc -l < /tmp/stuck.txt)"; sort /tmp/stuck.txt | head -${2:-25}; }
go new
sed -i 's/controlTick: 15, walkingBp: 10_000,/controlTick: 0,/; s/windowTicks: 15, halfAngleDegrees: 180/windowTicks: 6, halfAngleDegrees: 60/' Game/Packages/com.relay.core/Runtime/Sim/Heroes/Kite/KiteKit.cs
go old
