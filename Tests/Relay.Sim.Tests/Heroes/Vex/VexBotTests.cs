using Relay.Sim;
using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Heroes.Vex
{
    /// <summary>The bots read Vex's buttons from their numbers, like those of every other hero.</summary>
    public class VexBotTests
    {
        [Fact]
        public void They_use_the_whole_kit_and_waste_none_of_it()
        {
            int leaps = 0, echoes = 0, leapHits = 0, echoHits = 0, refused = 0;
            for (ulong seed = 1; seed <= 12; seed++)
            {
                var world = new WorldState(seed, new[] { VexKit.Practice, VexKit.Practice, VexKit.Practice, JinwooKit.Practice, JinwooKit.Practice, JinwooKit.Practice });
                var match = new Simulation(world, new StageSet(), TestField.Map);
                var bots = new MatchBots(TestField.Map, new[] { new BotPlayer(0, BotRole.UpperLane, BotSkill.Exact, seed, "a"), new BotPlayer(3, BotRole.UpperLane, BotSkill.Regular, seed, "b") });
                foreach (int seat in new[] { 1, 2, 4, 5 }) world.Heroes[seat].Hp = 0;
                for (int tick = 0; tick < 5_400 && !world.IsOver; tick++)
                {
                    var done = match.Step(bots.Think(world));
                    refused += done.CastRefusals.Count(r => r.Seat == 0 && r.Reason is CastRefusalReason.NoMark or CastRefusalReason.NoTrail);
                    foreach (var e in done.Events.Where(e => e.SourceId == 1))
                    {
                        if (e.Kind == SimEventKind.CastStarted && e.Amount == (int)AbilitySlot.E) leaps++;
                        if (e.Kind == SimEventKind.CastStarted && e.Amount == (int)AbilitySlot.R) echoes++;
                        if (e.Kind != SimEventKind.CastReleased || !(world.Heroes[0].Cast is ActiveCast cast)) continue;
                        bool isHit = done.Events.Any(h => h.CastId == e.CastId && h.TargetId == 4 && h.Kind is SimEventKind.Damage or SimEventKind.Blocked);
                        if (cast.Slot == AbilitySlot.E && isHit) leapHits++;
                        if (cast.Slot == AbilitySlot.R && isHit) echoHits++;
                    }
                }
            }
            string all = $"{leaps} leaps, {leapHits} hit, {echoes} afterimages, {echoHits} hit, {refused} refused";
            Assert.True(leaps >= 20 && echoes >= 4, all);
            Assert.True(leapHits * 10 >= leaps * 6 && echoHits * 10 >= echoes * 2, all);
            Assert.True(refused * 10 <= leaps, all);
        }

        [Fact]
        public void They_walk_out_of_an_afterimage()
        {
            // He stands on the strip, 0.8 m beside its middle, half a metre from its edge. Good eyes leave it often. For a beginner it is over before he has seen it.
            // Whoever made it is far away, so that nothing else keeps the bot busy.
            string log = "";
            WorldState settled = Settled();
            int[] left = new[] { BotSkill.Exact, BotSkill.Beginner }.Select(skill =>
            {
                int away = 0;
                for (ulong seed = 1; seed <= 40; seed++)
                {
                    var world = settled.Clone();
                    var match = new Simulation(world, new StageSet(), TestField.Map);
                    var bots = new MatchBots(TestField.Map, new[] { new BotPlayer(3, BotRole.UpperLane, skill, seed, "a") });
                    while (world.Tick < 480) match.Step(bots.Think(world));
                    Vec2 there = world.Heroes[3].Position;
                    world.Heroes[0].Trail = new LeapTrail(4, there + new Vec2(-1_500, -800), there + new Vec2(1_500, -800), there, world.Tick + 100);
                    bool isHit = false;
                    for (int i = 0; i < 18; i++)
                    {
                        var orders = new List<StampedCommand>(bots.Think(world));
                        if (i == 0) orders.Add(new StampedCommand(world.Tick, new Command(0, 1, 0, Verb.CastR, 0, 1_000, 0)));
                        if (seed < 3 && skill == BotSkill.Exact) log += $"L {world.Tick}: {world.Heroes[3].Position} {world.Heroes[3].Order} {string.Join(';', orders.Select(o => o.Command.Seat + " " + o.Command.Verb))} hp {world.Heroes[0].Hp} trail {world.Heroes[0].Trail?.To}\n";
                        isHit |= match.Step(orders).Events.Any(e => e.Kind == SimEventKind.Damage && e.TargetId == 4 && e.Amount > 100);
                    }
                    if (!isHit) away++;
                }
                return away;
            }).ToArray();
            Assert.True(left[0] >= 12 && left[1] <= left[0] / 2, $"{left[0]} and {left[1]} of 40 {log}");

            // In its lane, and the other one is far away.
            static WorldState Settled()
            {
                var world = new WorldState(1, new[] { VexKit.Practice, VexKit.Practice, VexKit.Practice, KiteKit.Practice, KiteKit.Practice, KiteKit.Practice });
                var match = new Simulation(world, new StageSet(), TestField.Map);
                var bots = new MatchBots(TestField.Map, new[] { new BotPlayer(3, BotRole.UpperLane, BotSkill.Exact, 1, "a") });
                foreach (int seat in new[] { 1, 2, 4, 5 }) world.Heroes[seat].Hp = 0;
                while (world.Tick < 450) match.Step(bots.Think(world));
                return world;
            }
        }
    }
}
