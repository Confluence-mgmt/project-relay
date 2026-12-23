python3 - <<'P'
f='Tests/Relay.Sim.Tests/Bots/BotLevelTests.cs'; s=open(f).read()
s=s.replace('''            played.Ticks = world.Tick;
''','''            played.Ticks = world.Tick; System.IO.File.AppendAllLines("/tmp/stuck.txt", trace);
''').replace('''            var stuck = new int[6];
''','''            var stuck = new int[6]; var trace = new List<string>();
''',1).replace('''                    stuck[s] = isIdle && hero.MoveGoal.HasValue ? stuck[s] + 1 : 0;
''','''                    stuck[s] = isIdle && hero.MoveGoal.HasValue ? stuck[s] + 1 : 0;
                    if (seed == 976 && s == 1 && blue == BotSkill.Strong && red == BotSkill.Strong && world.Tick >= 6095 && world.Tick <= 6190)
                        trace.Add($"{world.Tick} at {hero.Position} goal {hero.MoveGoal} order {hero.Order} hp {hero.Hp} stuck {stuck[s]} root {hero.Has(StatusKind.Root)} mode {bots.Bots.Single(b => b.Seat == s).Mode?.GetType().Name} orders {string.Join(";", orders.Where(o => o.Command.Seat == s).Select(o => $"{o.Command.Verb} {o.Command.TargetId} {o.Command.AimXMm},{o.Command.AimYMm}"))} foes {string.Join(" ", world.Heroes.Where(h => h.Team == Team.Red && h.IsAlive && (h.Position - hero.Position).Length < 15000).Select(h => $"{h.Seat}:{h.Position}"))}");
''')
open(f,'w').write(s)
P
dotnet test Tests/Relay.Sim.Tests -c Release --nologo --filter "FullyQualifiedName~No_level_ever" 2>&1 | grep -E "error|Failed" | head; cat /tmp/stuck.txt
