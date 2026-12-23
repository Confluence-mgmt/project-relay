using Relay.Sim;
using Relay.Sim.Tests.World;
using Xunit.Abstractions;

namespace Relay.Sim.Tests.Bots
{
    /// <summary>How well someone gets away from a Dragon Kick that is aimed well: bots of regular strength, and a person who only walks.</summary>
    public class KickAnswerTests
    {
        private readonly ITestOutputHelper _output;

        public KickAnswerTests(ITestOutputHelper output) => _output = output;

        /// <summary>The kick as it was until relay-1.32: the dragon left after 0.9 s.</summary>
        private static readonly HeroDef Slow = With(new AbilityDef(1_650, 45, dash: new DashDef(6, 18, 2_000, stopsAtBodies: true),
            shot: new ShotDef(27, 300, 2_500, 15_000, 18_000, false, 1_500)));

        private static HeroDef With(AbilityDef r)
        {
            HeroDef j = JinwooKit.Practice;
            return new HeroDef(j.MaxHp, j.SpeedMmPerSec, j.RadiusMm, j.Basic, j.Q, j.W, j.E, r);
        }

        [Fact]
        public void Regular_bots_escape_less_often_than_before_but_still_do()
        {
            var escaped = new Dictionary<(bool, int), double>();
            foreach (var (name, jinwoo) in new[] { ("0.9 s", Slow), ("now", JinwooKit.Practice) })
                foreach (int metres in new[] { 5, 8, 12, 14 })
                {
                    int hit = 0, blocked = 0, missed = 0;
                    foreach (var foe in new[] { JinwooKit.Practice, BraumKit.Hero, KiteKit.Practice })
                    {
                        var settled = Settled(jinwoo, foe);
                        for (ulong seed = 1; seed <= 100; seed++)
                            switch (Kick(settled, metres * 1_000, seed))
                            {
                                case SimEventKind.Damage: hit++; break;
                                case SimEventKind.Blocked: blocked++; break;
                                default: missed++; break;
                            }
                    }
                    escaped[(jinwoo == Slow, metres)] = 100.0 * (blocked + missed) / (hit + blocked + missed);
                    _output.WriteLine($"{name}, {metres} m: hit {hit}, blocked {blocked}, missed {missed}");
                }
            Assert.Fail("numbers");
        }

        /// <summary>A bot that has walked to its place in the lane and waits there. The other one is still far away.</summary>
        private static WorldState Settled(HeroDef jinwoo, HeroDef foe)
        {
            var world = new WorldState(1, new[] { jinwoo, jinwoo, jinwoo, foe, foe, foe });
            var match = new Simulation(world, new StageSet(), TestField.Map);
            var bots = Bot(1);
            for (int i = 0; i < 6; i++)
                if (i % 3 != 0) world.Heroes[i].Hp = 0;
            while (world.Tick < 450) match.Step(bots.Think(world));
            return world;
        }

        private static MatchBots Bot(ulong seed) => new MatchBots(TestField.Map, new[] { new BotPlayer(3, BotRole.UpperLane, BotSkill.Regular, seed, "a") });

        /// <summary>What became of one kick at a foe who has been in sight for a while. It is aimed at where he goes.</summary>
        private static SimEventKind? Kick(WorldState settled, int distanceMm, ulong seed)
        {
            var world = settled.Clone();
            var match = new Simulation(world, new StageSet(), TestField.Map);
            var bots = Bot(seed);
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
