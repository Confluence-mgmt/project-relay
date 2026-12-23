using System.Text;
using Relay.Sim.Tests.World;
namespace Relay.Sim.Tests.Bots
{
    public class ZzProbe
    {
        static int Env(string n, int d) => int.TryParse(Environment.GetEnvironmentVariable(n), out int v) ? v : d;
        [Fact]
        public void Watch()
        {
            int from = Env("FROM", 41000), n = Env("N", 8), zoomSeat = Env("ZSEAT", -1), z0 = Env("Z0", 0), z1 = Env("Z1", 0);
            string which = Environment.GetEnvironmentVariable("LEVEL") ?? "beginner,regular,strong";
            var text = new StringBuilder();
            foreach (var name in which.Split(','))
            {
                var skill = BotSkill.Find(name)!;
                var lines = new string[n]; var deaths = new int[n]; var gate = new int[n]; var leaving = new int[n]; var stand = new int[n]; var ticks = new int[n]; var won = new int[n];
                Parallel.For(0, n, i =>
                {
                    ulong seed = (ulong)(from + i);
                    var heroes = new[] { JinwooKit.Hero, BraumKit.Hero, KiteKit.Hero };
                    var world = new WorldState(seed, heroes.Concat(heroes).ToArray());
                    var sim = new Simulation(world, TestField.Map);
                    var players = Enumerable.Range(0, 6).Select(s => new BotPlayer(s, MatchBots.RoleOf(s), skill, seed, (Environment.GetEnvironmentVariable("WHO") ?? "p") + s)).ToArray();
                    var bots = new MatchBots(TestField.Map, players);
                    var stands = new int[6]; var sb = new StringBuilder(); var wasMode = new string[6];
                    while (!world.IsOver && world.Tick <= MatchClock.DrawTick)
                    {
                        var orders = bots.Think(world).ToList();
                        if (zoomSeat >= 0 && world.Tick >= z0 && world.Tick <= z1)
                        {
                            var h = world.Heroes[zoomSeat];
                            foreach (var o in orders.Where(o => o.Command.Seat == zoomSeat)) sb.AppendLine($"{world.Tick} ORDER {o.Command.Verb} {o.Command.TargetId} {o.Command.AimXMm},{o.Command.AimYMm}");
                            if (world.Tick % 12 == 0) sb.AppendLine($"{world.Tick} {players[zoomSeat].Mode} {h.Position} {h.Order} {h.OrderTargetId} goal {h.MoveGoal} hp {h.Hp}/{h.MaxHp} plan {players[zoomSeat].Memory.HasPlan} home {players[zoomSeat].Memory.IsGoingHome}");
                        }
                        var before = world.Heroes.Select(h => h.Position).ToArray();
                        var tick = sim.Step(orders);
                        foreach (var d in tick.Deaths)
                        {
                            if (d.Kind != UnitKind.Hero) continue;
                            deaths[i]++;
                            var s = d.VictimId - EntityIds.FirstHero;
                            if (d.KillerId > 6 && world.Structures.Any(x => x.Id == d.KillerId)) { gate[i]++; if (players[s].Memory.IsGoingHome) leaving[i]++; sb.AppendLine($"  GATE seed {seed} seat {s} tick {world.Tick} mode {players[s].Mode?.GetType().Name} home {players[s].Memory.IsGoingHome}"); }
                        }
                        foreach (var hero in world.Heroes)
                        {
                            int s = hero.Seat;
                            bool home = Ranges.InRange(hero.Position, TestField.Map.Field!.Fountain(hero.Team), 5_000);
                            bool idle = hero.IsAlive && hero.Position == before[s] && !hero.Windup.HasValue && !hero.Cast.HasValue && !hero.RecallStartTick.HasValue && !hero.Has(StatusKind.Stun) && hero.Order != OrderKind.Attack && hero.Hp == hero.MaxHp | !home;
                            int was = stands[s];
                            stands[s] = idle && world.Tick > 900 && world.Status == MatchStatus.Playing ? was + 1 : 0;
                            if (stands[s] > stand[i]) stand[i] = stands[s];
                            if (stands[s] == 0 && was > 120) sb.AppendLine($"  STAND {was} seed {seed} seat {s} until {world.Tick} at {before[s]} mode {players[s].Mode?.GetType().Name} home {players[s].Memory.IsGoingHome}");
                        }
                    }
                    ticks[i] = world.Tick; lines[i] = sb.ToString();
                });
                text.AppendLine($"{name}: minutes {ticks.Sum() / 1800} deaths {deaths.Sum()} by gate {gate.Sum()} leaving {leaving.Sum()} longest stand {stand.Max()}");
                foreach (var l in lines) text.Append(l);
            }
            File.WriteAllText(Environment.GetEnvironmentVariable("OUT") ?? "/tmp/T-097-worker/watch.txt", text.ToString());
        }
    }
}
