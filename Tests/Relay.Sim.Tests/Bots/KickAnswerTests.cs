using Relay.Sim;
using Relay.Sim.Tests.Heroes.Jinwoo;
using Relay.Sim.Tests.World;
using Xunit.Abstractions;

namespace Relay.Sim.Tests.Bots
{
    /// <summary>How well someone gets away from a Dragon Kick that is aimed well: bots of regular strength, and a person who only walks.</summary>
    public class KickAnswerTests
    {
        private readonly ITestOutputHelper _output;

        public KickAnswerTests(ITestOutputHelper output) => _output = output;

        [Fact]
        public void Good_eyes_sometimes_escape_and_slow_ones_hardly_ever()
        {
            // Of 100 kicks, how many a hero at this distance blocks or leaves. The old Regular had about 10 and 29 (T-092).
            foreach (var (skill, metres, least, most) in new[]
            {
                (BotSkill.Regular, 8, 0, 15), (BotSkill.Regular, 12, 3, 30), (BotSkill.Strong, 8, 5, 25), (BotSkill.Strong, 12, 20, 50), (BotSkill.Exact, 8, 35, 65), (BotSkill.Exact, 12, 35, 65),
            })
            {
                int hit = 0, blocked = 0, missed = 0;
                foreach (var foe in new[] { JinwooKit.Practice, BraumKit.Hero, KiteKit.Practice })
                {
                    var settled = Settled(JinwooKit.Practice, foe);
                    for (ulong seed = 1; seed <= 40; seed++)
                        switch (Kick(settled, metres * 1_000, seed, skill))
                        {
                            case SimEventKind.Damage: hit++; break;
                            case SimEventKind.Blocked: blocked++; break;
                            default: missed++; break;
                        }
                }
                _output.WriteLine($"{skill} {metres} m: hit {hit}, blocked {blocked}, missed {missed}");
                Assert.InRange(100 * (blocked + missed) / 120, least, most);
            }
        }

        [Fact]
        public void Who_walks_aside_in_time_is_not_hit()
        {
            // The last tick after the press on which a step straight to the side still helps, for the slowest hero. A person needs 8 ticks and his ping.
            Assert.Equal(new[] { (5, 7), (8, 12), (12, 19), (14, 22) }, new[] { 5, 8, 12, 14 }.Select(metres => (metres, LastTick(metres * 1_000))));

            static int LastTick(int distanceMm)
            {
                int last = -1;
                for (int start = 0; start < 40; start++)
                {
                    var match = new PracticeMatch(JinwooKit.Practice, BraumKit.Hero, new Vec2(distanceMm, 0)).At(0, Verb.CastR, 1_000)
                        .At(start, Verb.Move, distanceMm, 20_000, seat: 3).Until(75);
                    if (match.LossesOf(match.Enemy).Length > 0) break;
                    last = start;
                }
                return last;
            }
        }

        /// <summary>A bot that has walked to its place in the lane and waits there. The other one is still far away.</summary>
        private static WorldState Settled(HeroDef jinwoo, HeroDef foe)
        {
            var world = new WorldState(1, new[] { jinwoo, jinwoo, jinwoo, foe, foe, foe });
            var match = new Simulation(world, new StageSet(), TestField.Map);
            var bots = Bot(1, BotSkill.Exact);
            for (int i = 0; i < 6; i++)
                if (i % 3 != 0) world.Heroes[i].Hp = 0;
            while (world.Tick < 450) match.Step(bots.Think(world));
            return world;
        }

        private static MatchBots Bot(ulong seed, BotSkill skill) => new MatchBots(TestField.Map, new[] { new BotPlayer(3, BotRole.UpperLane, skill, seed, "a") });

        /// <summary>What became of one kick at a foe who has been in sight for a while. It is aimed at where he goes.</summary>
        private static SimEventKind? Kick(WorldState settled, int distanceMm, ulong seed, BotSkill skill)
        {
            var world = settled.Clone();
            var match = new Simulation(world, new StageSet(), TestField.Map);
            var bots = Bot(seed, skill);
            var random = new RandomStream(seed, "kick");
            HeroState hero = world.Heroes[0], target = world.Heroes[3];
            int kick = world.Tick + 45 + random.Next(30), last = kick + 75;
            Vec2 before = target.Position;
            for (; world.Tick < last;)
            {
                if (world.Tick <= kick) hero.Position = target.Position - new Vec2(distanceMm, 0);
                var orders = new List<StampedCommand>(bots.Think(world));
                if (world.Tick == kick)
                {
                    var shot = hero.Def.R!.Shot!.Value;
                    int ticks = shot.ReleaseTick + (distanceMm - 2_000 - shot.WidthMm / 2 - 500) * 30 / shot.SpeedMmPerSec;
                    Vec2 step = target.Position - before, aim = target.Position + new Vec2(step.X * ticks, step.Y * ticks) - hero.Position;
                    orders.Insert(0, new StampedCommand(world.Tick, new Command(0, 1, 0, Verb.CastR, 0, aim.X, aim.Y)));
                }
                before = target.Position;
                foreach (var e in match.Step(orders).Events)
                    if (e.SourceId == 1 && e.TargetId == 4 && e.Kind is SimEventKind.Damage or SimEventKind.Blocked) return e.Kind;
            }
            return null;
        }
    }
}
