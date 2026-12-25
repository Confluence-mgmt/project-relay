using Relay.Content;
using Relay.Sim;
using Xunit.Abstractions;

namespace Relay.Tools.Tests.Matches
{
    /// <summary>Bots play a hero with a beacon, a field that beats and a bolt that heals, and get out of her field.</summary>
    public class MiraBotTests
    {
        private static readonly MatchMap Map = MatchMaps.FullCrossroads.Map;
        private readonly ITestOutputHelper _output;

        public MiraBotTests(ITestOutputHelper output) => _output = output;

        [Fact]
        public void A_bot_uses_her_whole_kit()
        {
            var team = new[] { JinwooKit.Hero, BraumKit.Hero, MiraKit.Hero };
            var casts = new int[AbilitySlots.Count];
            int jumps = 0, friends = 0, self = 0, beats = 0;
            for (ulong seed = 1; seed <= 5; seed++)
            {
                var simulation = new Simulation(new WorldState(seed, team.Concat(team).ToArray()), Map);
                var world = simulation.World;
                var bots = new MatchBots(Map, Enumerable.Range(0, 6).Select(s => new BotPlayer(s, MatchBots.RoleOf(s), BotSkill.Strong, seed, $"p{s}")).ToArray());
                while (world.Tick < 15_000 && !world.IsOver)
                {
                    int before = world.Beacons.Length;
                    var tick = simulation.Step(bots.Think(world));
                    foreach (var e in tick.Events)
                    {
                        if (e.Kind == SimEventKind.CastStarted && e.SourceId % 3 == 0) casts[e.Amount]++;
                        if (e.Kind == SimEventKind.CastStarted && e.SourceId % 3 == 0 && e.Amount == 2 && world.Beacons.Length < before) jumps++;
                        if (e.Kind == SimEventKind.HealthGained) _ = e.TargetId == e.SourceId ? self++ : friends++;
                        if (e.Kind == SimEventKind.Damage && world.Resonances.Any(f => f.CastId == e.CastId)) beats++;
                    }
                }
            }
            _output.WriteLine($"casts {string.Join(" ", casts)}, jumps {jumps}, heals of friends {friends}, of herself {self}, beats that hurt {beats}");
            Assert.All(casts, c => Assert.True(c >= 3, $"{string.Join(" ", casts)}"));
            Assert.True(jumps >= 3 && friends >= 10 && self >= 3 && beats >= 5, $"{jumps} {friends} {self} {beats}");
        }

        /// <summary>Whoever stands in the field of the others is sent by the shortest way to a place just outside, and is out before the second beat. In his own he stays where he likes.</summary>
        [Fact]
        public void They_walk_out_of_a_field()
        {
            Vec2 middle = new(0, 26_000), place = new(800, 26_600);
            foreach (var (team, sent) in new[] { (Team.Blue, true), (Team.Red, false) })
            {
                int went = 0;
                for (ulong seed = 1; seed <= 20; seed++)
                {
                    var simulation = new Simulation(new WorldState(seed, Enumerable.Repeat(MiraKit.Hero, 6).ToArray()), Map);
                    var world = simulation.World;
                    var bots = new MatchBots(Map, Enumerable.Range(0, 6).Select(s => new BotPlayer(s, MatchBots.RoleOf(s), BotSkill.Exact, seed, $"p{s}")).ToArray());
                    world.Heroes[3].Position = place;
                    world.SetResonances(new[] { new Resonance(team, team == Team.Blue ? 1 : 4, 0, middle, 0, 30, 3, 3_000, 10_000, (75, HitKind.Magic), 45) });
                    bool isSent = false;
                    int hurt = 0;
                    while (world.Tick < 95)
                    {
                        var orders = bots.Think(world);
                        // 0.7 m outside, straight away from the middle.
                        isSent |= orders.Any(o => o.Command.Seat == 3 && o.Command.Verb == Verb.Move
                            && Ranges.InRange(new Vec2(o.Command.AimXMm, o.Command.AimYMm), middle + Direction.From(world.Heroes[3].Position - middle).Offset(3_700), 50));
                        hurt += simulation.Step(orders).Events.Count(e => e.TargetId == 4 && e.Kind == SimEventKind.Damage);
                    }
                    if (!isSent) continue;
                    went++;
                    Assert.InRange(hurt, 0, 1);
                }
                _output.WriteLine($"{team}: {went} of 20 went");
                // This one makes up his mind to go three times of four.
                Assert.InRange(went, sent ? 10 : 0, sent ? 19 : 0);
            }
        }
    }
}
