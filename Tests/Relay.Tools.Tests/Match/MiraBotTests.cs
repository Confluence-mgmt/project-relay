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
            for (ulong seed = 1; seed <= 3; seed++)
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

        /// <summary>Whoever stands in her field walks out of it before most of its beats. One who has made up his mind to stay does so for the whole field.</summary>
        [Fact]
        public void They_walk_out_of_a_field()
        {
            int stayed = 0, left = 0;
            for (ulong seed = 1; seed <= 20; seed++)
            {
                var simulation = new Simulation(new WorldState(seed, Enumerable.Repeat(MiraKit.Hero, 6).ToArray()), Map);
                var world = simulation.World;
                var bots = new MatchBots(Map, Enumerable.Range(0, 6).Select(s => new BotPlayer(s, MatchBots.RoleOf(s), BotSkill.Exact, seed, $"p{s}")).ToArray());
                for (int i = 0; i < 6; i++) world.Heroes[i].Position = new Vec2(i < 3 ? -60_000 : 60_000, 26_000);
                world.Heroes[3].Position = new Vec2(0, 26_000);
                world.Heroes[0].Position = new Vec2(-5_000, 26_000); // in reach of her basics: without the field she would stand and shoot
                world.SetResonances(new[] { new Resonance(Team.Blue, 1, 1, new Vec2(0, 26_000), 0, 30, 3, 3_000, 10_000, (75, HitKind.Magic), 45) });
                int hurt = 0;
                while (world.Tick < 95) hurt += simulation.Step(bots.Think(world)).Events.Count(e => e.CastId == 1 && e.TargetId == 4 && e.Kind == SimEventKind.Damage);
                if (hurt <= 1) left++;
                else stayed++;
            }
            _output.WriteLine($"{left} left, {stayed} stayed");
            Assert.True(left >= 14, $"{left} left, {stayed} stayed");
        }
    }
}
