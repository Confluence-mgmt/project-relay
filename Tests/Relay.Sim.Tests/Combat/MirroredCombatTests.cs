using Relay.Sim;

namespace Relay.Sim.Tests.Combat
{
    public class MirroredCombatTests
    {
        [Fact]
        public void Swapping_the_sides_swaps_the_result()
        {
            // The same random fight twice, once with teams and x swapped. Cast ids and times stay the same.
            var random = new Random(26);
            var kinds = new HashSet<SimEventKind>();
            for (int match = 0; match < 200; match++)
            {
                var one = new Duel(tick: 100);
                var two = new Duel(tick: 100);
                for (int seat = 0; seat < 6; seat++)
                {
                    var at = new Vec2(random.Next(-72_000, 72_001), random.Next(-40_000, 40_001));
                    int hp = random.Next(1, 1201);
                    one.World.Heroes[seat].Position = at;
                    two.World.Heroes[Other(seat)].Position = Mirror(at);
                    one.World.Heroes[seat].Hp = two.World.Heroes[Other(seat)].Hp = hp;
                }
                for (int tick = 100; tick < 130; tick++)
                {
                    int guard = random.Next(6);
                    var facing = AnyDirection(random);
                    one.GuardAt(tick, one.World.Heroes[guard], facing);
                    two.GuardAt(tick, two.World.Heroes[Other(guard)], Mirror(facing));

                    int shielded = random.Next(6), amount = random.Next(1, 200), ticks = random.Next(1, 30);
                    one.At(tick, () => HeroEffects.GiveShield(one.World, new TickData(), one.World.Heroes[shielded], 1, 1, amount, ticks));
                    two.At(tick, () => HeroEffects.GiveShield(two.World, new TickData(), two.World.Heroes[Other(shielded)], 1, 1, amount, ticks));

                    for (int i = 0; i < 4; i++)
                    {
                        int source = random.Next(6), target = (source < 3 ? 3 : 0) + random.Next(3), damage = random.Next(1, 200), bp = random.Next(10_000, 14_001);
                        var time = Duel.TimeOf(random.Next(1, 3) * 100, 600);
                        var toSource = AnyDirection(random).Offset(1000);
                        var push = AnyDirection(random);
                        var status = new HitStatus((StatusKind)random.Next(1, 4), random.Next(1, 3) * 2_500, random.Next(1, 20));
                        int castId = 1_000 + tick * 10 + i;
                        one.HitAt(tick, new PendingHit(castId, source + 1, target + 1, damage, bp, toSource, time, 1_500, status, new HitPush(push, 1_500)));
                        two.HitAt(tick, new PendingHit(castId, Other(source) + 1, Other(target) + 1, damage, bp, Mirror(toSource), time, 1_500, status, new HitPush(Mirror(push), 1_500)));
                    }
                }

                one.Until(130);
                two.Until(130);

                foreach (var e in one.Events) kinds.Add(e.Kind);
                Assert.Equal(one.Events.Select(e => (e.Tick, e.CastId, e.Kind, e.Amount, e.Flags)), two.Events.Select(e => (e.Tick, e.CastId, e.Kind, e.Amount, e.Flags)));
                for (int seat = 0; seat < 6; seat++)
                {
                    HeroState a = one.World.Heroes[seat], b = two.World.Heroes[Other(seat)];
                    Assert.Equal((a.Hp, Mirror(a.Position), a.DamageBuff), (b.Hp, b.Position, b.DamageBuff));
                    Assert.Equal(a.Shields, b.Shields);
                    Assert.Equal(a.Statuses.Select(s => (s.Kind, s.AmountBp, s.EndTick)), b.Statuses.Select(s => (s.Kind, s.AmountBp, s.EndTick)));
                }
            }
            Assert.Superset(new HashSet<SimEventKind> { SimEventKind.Blocked, SimEventKind.ShieldDamaged, SimEventKind.Damage, SimEventKind.Executed, SimEventKind.StatusApplied }, kinds);
        }

        private static int Other(int seat) => (seat + 3) % 6;
        private static Vec2 Mirror(Vec2 v) => new Vec2(-v.X, v.Y);
        private static Direction Mirror(Direction d) => Direction.From(new Vec2(-d.X, d.Y));

        // Through From once more, so that both sides are made in the same way.
        private static Direction AnyDirection(Random random)
        {
            var d = Direction.From(new Vec2(random.Next(1, 1000) * (random.Next(2) * 2 - 1), random.Next(-1000, 1000)));
            return Direction.From(new Vec2(d.X, d.Y));
        }
    }
}
