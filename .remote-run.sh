python3 - <<'P'
f='Tests/Relay.Tools.Tests/Duel/LostClaimTests.cs'; s=open(f).read()
s=s.replace("!pit.Claiming.Any(); i++) pit.Run(20);","!pit.Claiming.Any(); i++) { pit.Run(20); var h = pit.World.Heroes[1]; if (i % 6 == 0) System.IO.File.AppendAllText(\"/tmp/dbg.txt\", $\"{pit.World.Tick} at {h.Position} hp {h.Hp}/{h.MaxHp} order {h.Order} {h.OrderTargetId} goal {h.MoveGoal} cast {h.Cast?.Slot} kneel {pit.World.SmithMemory.IsKneeling} red {string.Join((char)32, pit.World.Heroes.Skip(3).Select(x => x.Position.ToString()))} last {string.Join((char)59, pit.Host.ToReplay().Commands.Where(c => c.Stamped.Command.Seat == 1).TakeLast(2).Select(c => $\"{c.ReadTick} {c.Stamped.Command.Verb} {c.Stamped.Command.TargetId} {c.Stamped.Command.AimXMm},{c.Stamped.Command.AimYMm}\"))}\\n\"); }")
open(f,'w').write(s)
P
dotnet test Tests/Relay.Tools.Tests --nologo --filter "FullyQualifiedName~LostClaim" 2>&1 | grep -E "error|  Failed |Passed!|Failed!"; head -40 /tmp/dbg.txt
