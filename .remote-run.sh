export PATH=/opt/dotnet:$HOME/.dotnet:$PATH
python3 - <<'P'
f='Tests/Relay.Sim.Tests/Bots/BotLevelTests.cs'
s=open(f).read()
a="                    if (steady.Contains(s)) continue;\n"
assert a in s
s=s.replace(a,a+'                    if (stuck[s] == 45 || stuck[s] == 60) System.IO.File.AppendAllText("/tmp/stuck.txt", $"seed {seed} {blue}-{red} tick {world.Tick} stuck {stuck[s]} seat {s} at {hero.Position} goal {hero.MoveGoal} order {hero.Order} {hero.OrderTargetId} ramparts {world.Ramparts.Length} near {string.Join(\' \', world.Heroes.Where(h => h != hero && h.IsAlive && (h.Position - hero.Position).Length < 2500).Select(h => h.Seat + ":" + h.Position))} camps {string.Join(\' \', world.Camps.Where(c => (c.Place - hero.Position).Length < 4000).Select(c => c.Place))} statuses {string.Join(\' \', hero.Statuses.Select(x => x.Kind))}\\n");\n')
open(f,'w').write(s)
P
RELAY_MATCHES=${N:-24} dotnet test Tests/Relay.Sim.Tests --filter "FullyQualifiedName~No_level_ever" 2>&1 | grep -E "error|Passed!|Failed!|Actual" | head
cat /tmp/stuck.txt | cut -c1-420
