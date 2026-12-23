printf "using System.Runtime.CompilerServices;\n[assembly: InternalsVisibleTo(\"Relay.Sim.Tests\")]\n" > Game/Packages/com.relay.core/Runtime/Sim/ScratchFriends.cs
cat > Tests/Relay.Sim.Tests/Bots/BalanceScratch.cs <<'Q'
using System.Collections.Concurrent;
using Relay.Sim.Tests.World;
namespace Relay.Sim.Tests.Bots
{
    public class BalanceScratch
    {
        private sealed class Log { public void Add(string s) => System.IO.File.AppendAllText("/tmp/balance.txt", $"{DateTime.Now:T} {s}\n"); }
        private sealed class AlwaysFight : IBotMode
        {
            public int Desire(BotScene scene) => 100;
            public BotWish Act(BotScene scene)
            {
                SeenHero? best = null; long low = long.MaxValue;
                foreach (var f in scene.Foes) { long s = f.Hp + scene.DistanceTo(f.Place) / 4; if (s < low) { low = s; best = f; } }
                if (!(best is SeenHero foe)) return BotWish.Walk(new Vec2(0, Y));
                if (BotKit.IsBehindArms(scene, foe)) return BotKit.AroundArms(scene, foe);
                if (BotKit.Against(scene, foe, true) is BotWish cast) return cast;
                int reach = scene.Me.Def.Basic.RangeMm, distance = scene.DistanceTo(foe.Place);
                if (scene.IsRanged && distance < reach / 2 && scene.Own.AttackReadyTick > scene.Tick + 6 && Direction.TryFrom(scene.Me.Place - foe.Place, out var away))
                {
                    Vec2 back = scene.Me.Place + away.Offset(2_000);
                    return (distance < 2_800 ? BotKit.GetAway(scene, back, isStraight: true) : null) ?? BotWish.Walk(back);
                }
                return BotWish.Attack(foe.Id);
            }
        }
        private static bool Trace;
        private const int Y = 13_000;
        private static readonly BotSkill[] Skills = { BotSkill.Beginner, BotSkill.Regular, BotSkill.Strong };
        private static int Fight(HeroDef[] six, int size, ulong seed, int level, long[]? damage = null)
        {
            var world = new WorldState(seed, six);
            var match = new Simulation(world, new StageSet(), TestField.Map);
            var skill = Skills[seed % 3];
            for (int i = 0; i < 6; i++)
            {
                var h = world.Heroes[i];
                if (i % 3 >= size) { h.Hp = 0; h.Position = new Vec2(i < 3 ? -70_000 : 70_000, 0); continue; }
                h.RaiseTo(level); h.Hp = h.MaxHp;
                h.Position = new Vec2(i < 3 ? -4_500 : 4_500, Y + (i % 3 - (size - 1) / 2) * 2_000);
            }
            var bots = new MatchBots(TestField.Map, Enumerable.Range(0, 6).Where(i => i % 3 < size).Select(i => new BotPlayer(i, BotRole.UpperLane, skill, seed, "p" + (i + (int)(seed % 7) * 11), new IBotMode[] { new AlwaysFight() })).ToArray());
            var dead = new bool[6];
            for (int t = 0; t < 1_500; t++)
            {
                var orders = bots.Think(world).ToList(); if (Trace && t % 1 == 0 && (orders.Count > 0 || t % 60 == 0)) System.IO.File.AppendAllText("/tmp/trace.txt", $"{t} {world.Heroes[0].Position} {world.Heroes[0].Order} {world.Heroes[0].Hp} | {world.Heroes[3].Position} {world.Heroes[3].Order} {world.Heroes[3].Hp} | {string.Join("; ", orders.Select(o => o.Command.Seat + " " + o.Command.Verb + " " + o.Command.TargetId + " " + o.Command.AimXMm + "," + o.Command.AimYMm))}\n");
                var tick = match.Step(orders); if (Trace && tick.Rejections.Count > 0) System.IO.File.AppendAllText("/tmp/trace.txt", "REJECTED " + tick.Rejections[0].Reason + "\n");
                foreach (var d in tick.Deaths) if (d.VictimId <= 6) dead[d.VictimId - 1] = true;
                if (damage != null) foreach (var e in tick.Events) if ((e.Kind == SimEventKind.Damage || e.Kind == SimEventKind.ShieldDamaged) && e.SourceId <= 6 && e.SourceId > 0 && e.TargetId <= 6) damage[e.SourceId - 1] += e.Amount;
                bool b = Enumerable.Range(0, size).All(i => dead[i]), r = Enumerable.Range(3, size).All(i => dead[i]);
                if (b && r) return 0;
                if (b) return -1;
                if (r) return 1;
            }
            return 0;
        }
        [Fact]
        public void Measure()
        {
            var log = new Log();
            Trace = true; Fight(new[] { KiteKit.Practice, KiteKit.Practice, KiteKit.Practice, SableKit.Practice, SableKit.Practice, SableKit.Practice }, 1, 3, 1); Trace = false;
            var names = new[] { "jinwoo", "braum", "kite", "sable" };
            var defs = new[] { JinwooKit.Practice, BraumKit.Practice, KiteKit.Practice, SableKit.Practice };
            foreach (int level in new[] { 1, 6 })
            {
                for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++)
                {
                    if (a == b || a != 3) continue;
                    int w = 0, n = 0;
                    Parallel.For(0, 300, i =>
                    {
                        bool swap = i % 2 == 1; var blue = defs[swap ? b : a]; var red = defs[swap ? a : b];
                        int o = Fight(new[] { blue, blue, blue, red, red, red }, 1, (ulong)(i / 2 + 1), level) * (swap ? -1 : 1);
                        if (o != 0) { Interlocked.Increment(ref n); if (o > 0) Interlocked.Increment(ref w); }
                    });
                    log.Add($"level {level} duel {names[a]} beats {names[b]}: {100.0 * w / Math.Max(1, n):0} of {n}");
                }
                var wins = new double[4]; var played = new int[4]; var dmg = new long[4]; var gate = new object(); int none = 0;
                Parallel.For(0, 2_400, i =>
                {
                    var rnd = new Random(i * 7919 + level); var pick = Enumerable.Range(0, 6).Select(_ => rnd.Next(4)).ToArray(); var d = new long[6];
                    int o = Fight(pick.Select(p => defs[p]).ToArray(), 3, (ulong)i + 1, level, d);
                    lock (gate) { if (o == 0) none++; for (int s = 0; s < 6; s++) { played[pick[s]]++; dmg[pick[s]] += d[s]; wins[pick[s]] += o == 0 ? 0.5 : (o > 0) == (s < 3) ? 1 : 0; } }
                });
                for (int h = 0; h < 4; h++) log.Add($"level {level} 3v3 {names[h]}: {100 * wins[h] / played[h]:0.0}  damage {dmg[h] / played[h]}");
                log.Add($"level {level} none {none}");
            }
        }
    }
}
Q
timeout 2000 dotnet test -c Release Tests/Relay.Sim.Tests --filter "FullyQualifiedName~BalanceScratch" 2>&1 | grep -E "error|Failed|Passed|Exception" | cut -c1-250 | head
head -60 /tmp/trace.txt; cat /tmp/balance.txt
rm Tests/Relay.Sim.Tests/Bots/BalanceScratch.cs
