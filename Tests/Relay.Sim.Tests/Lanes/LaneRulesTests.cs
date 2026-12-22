using Relay.Sim;
using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Lanes
{
    // One small scene for each rule of the lane stage. The gates stand at (+-46000, +-26000), the upper road runs along y = 26000.
    public class LaneRulesTests
    {
        private static readonly Direction East = Direction.From(new Vec2(1, 0)), West = Direction.From(new Vec2(-1, 0));

        [Theory]
        [InlineData(0, 3_000)] // the outer gap, beside the gate
        [InlineData(-2_000, 2_500)]
        [InlineData(2_500, -2_250)] // the inner one, on the way out
        [InlineData(500, -3_000)]
        public void A_hero_beside_his_gate_holds_nobody(int x, int y)
        {
            foreach (bool isFriend in new[] { true, false })
            {
                // All four gates at once: the first two of each team stand at their own, or at those of the others.
                var match = new LaneMatch();
                for (int gate = 0; gate < 4; gate++)
                {
                    int side = gate < 2 ? -1 : 1, up = gate % 2 == 0 ? 1 : -1;
                    match.Hero((side < 0) == isFriend ? gate % 2 : 3 + gate % 2, side * (46_000 - x), up * (26_000 + y), immune: false);
                }
                var born = new Dictionary<int, int>();
                var passed = new Dictionary<int, int>();
                while (match.World.Tick < 2_100)
                {
                    match.Step();
                    foreach (var m in match.World.Minions)
                    {
                        born.TryAdd(m.Id, match.World.Tick);
                        if (Math.Abs(m.Place.X) < 42_000) passed.TryAdd(m.Id, match.World.Tick);
                    }
                }
                Assert.Equal(60, born.Count);
                // Without anyone it takes about 220 ticks. An enemy is fought first, and the gate kills him in 9 s.
                Assert.All(born, b => Assert.InRange(passed.GetValueOrDefault(b.Key, 9_999) - b.Value, 1, isFriend ? 300 : 600));
            }
        }

        [Fact]
        public void Waves_march_with_melee_in_front()
        {
            var match = new LaneMatch();
            foreach (int wave in new[] { 0, 1 })
            {
                match.Until(750 * wave + 1);
                var ids = match.World.Minions.Select(m => m.Id).TakeLast(20).ToHashSet();
                foreach (var group in Groups(match, ids))
                {
                    // Front half inside, back half outside. The odd one changes.
                    int inner = group.Key.Lane == SmithLane.Upper ? -1 : 1;
                    Assert.Equal(Enumerable.Range(0, 5).Select(i => i < 2 + wave ? inner : -inner), group.Select(m => m.Path.Side));
                }
                var sides = new Dictionary<int, bool>();
                while (match.World.Tick < 750 * wave + 420)
                {
                    match.Step();
                    foreach (var m in match.World.Minions.Where(m => ids.Contains(m.Id) && Math.Abs(Math.Abs(m.Place.X) - 46_000) < 150)) sides[m.Id] = Math.Abs(m.Place.Y) < 26_000;
                }
                foreach (var group in Groups(match, ids))
                {
                    Assert.Equal(new[] { UnitKind.MeleeMinion, UnitKind.MeleeMinion, UnitKind.MeleeMinion, UnitKind.RangedMinion, UnitKind.RangedMinion },
                        group.OrderBy(m => Math.Abs(m.Place.X)).Select(m => m.Kind));
                    Assert.Equal(2 + wave, group.Count(m => sides[m.Id]));
                }
            }

            static IEnumerable<IGrouping<(Team Team, SmithLane Lane), Minion>> Groups(LaneMatch match, HashSet<int> ids) =>
                match.World.Minions.Where(m => ids.Contains(m.Id)).GroupBy(m => (m.Team, m.Lane));
        }

        [Fact]
        public void They_pass_a_gate_at_2750_mm()
        {
            var match = new LaneMatch(openGround: true);
            var nearest = new Dictionary<int, long>();
            while (match.World.Tick < 420)
            {
                match.Step();
                foreach (var m in match.World.Minions)
                    nearest[m.Id] = Math.Min(nearest.GetValueOrDefault(m.Id, long.MaxValue), TestField.Crossroads.Structures.Where(s => s.Kind == UnitKind.Gate).Min(s => (s.Place - m.Place).Length));
            }
            Assert.Equal(20, nearest.Count);
            Assert.All(nearest.Values, n => Assert.InRange(n, 2_700, 2_800));
        }

        [Fact]
        public void A_push_never_leaves_the_road()
        {
            // On open ground nothing but the rule keeps them in. The edge of the road is at y = 30000. LaneMatch checks after every tick.
            foreach (var team in new[] { Team.Blue, Team.Red })
            {
                var match = new LaneMatch(waves: false, openGround: true).Hero(0, 0, 29_300).Hero(3, 0, 29_300);
                match.World.Heroes[team == Team.Blue ? 3 : 0].Position = new Vec2(-68_000, 0);
                int pushed = match.Minion(team, 0, 29_990);
                match.Step();
                Assert.InRange(match.PlaceOf(pushed).Y, 29_900, 30_000);
                match.Until(30);
            }
        }

        [Fact]
        public void A_push_has_a_limit()
        {
            // Two enemies on one spot go to their own sides, and two friends north and south.
            var match = new LaneMatch(waves: false);
            int blue = match.Minion(Team.Blue, 0, 26_000), red = match.Minion(Team.Red, 0, 26_000);
            int first = match.Minion(Team.Blue, 20_000, 26_000), second = match.Minion(Team.Blue, 20_000, 26_000);
            match.Step();
            Assert.Equal((-match.PlaceOf(red).X, 26_000, 26_000), (match.PlaceOf(blue).X, match.PlaceOf(blue).Y, match.PlaceOf(red).Y));
            Assert.InRange(match.PlaceOf(blue).X, -350, -250);
            Assert.True(match.PlaceOf(first).Y > 26_200 && match.PlaceOf(second).Y == 52_000 - match.PlaceOf(first).Y);

            // A hero lands on a minion who stands and fights. It is 850 mm too near, and makes way in steps of 300 at most.
            foreach (var team in new[] { Team.Blue, Team.Red })
            {
                match = new LaneMatch(waves: false);
                int me = match.Minion(team, 0, 26_000, UnitKind.RangedMinion);
                match.Minion(team == Team.Blue ? Team.Red : Team.Blue, team == Team.Blue ? 4_000 : -4_000, 26_000, UnitKind.RangedMinion);
                match.Until(3);
                Assert.Equal(new Vec2(0, 26_000), match.PlaceOf(me));
                match.Hero(team == Team.Blue ? 0 : 3, 0, 26_000).Step();
                Assert.Equal(300, (match.PlaceOf(me) - new Vec2(0, 26_000)).Length);
            }
        }

        [Theory]
        [InlineData(-1_700, -2_800, 3_000, -800)] // his side is the inner one
        [InlineData(-3_200, 0, -200, 3_300)] // and here the outer one
        public void Around_a_gate_a_chaser_takes_the_shorter_side(int fromX, int fromY, int toX, int toY)
        {
            foreach (var team in new[] { Team.Blue, Team.Red })
            {
                foreach (int side in new[] { 1, -1 })
                {
                    int east = team == Team.Blue ? 1 : -1;
                    var match = new LaneMatch(waves: false, openGround: true).Hero(team == Team.Blue ? 3 : 0, east * (-46_000 + toX), 26_000 + toY);
                    int me = match.Minion(team, east * (-46_000 + fromX), 26_000 + fromY);
                    match.World.Minions[0].Path = new MinionPath { Side = side };
                    while (!match.Events.Any(e => e.SourceId == me && e.Kind == SimEventKind.AttackStarted))
                    {
                        Assert.True(match.World.Tick < 45, "It went the long way."); // at most 5 m, and the other way is 9
                        match.Step();
                    }
                }
            }
        }

        [Fact]
        public void Nobody_stays_wedged_at_his_own_gate()
        {
            // An enemy whom nothing hurts walks back and forth before the gate for 83 s, and a crowd gathers around him. When he has left,
            // five of them once stood in each other's way for the rest of the match.
            foreach (var team in new[] { Team.Blue, Team.Red })
            {
                int east = team == Team.Blue ? 1 : -1, seat = team == Team.Blue ? 3 : 0;
                var match = new LaneMatch(onlyWavesOf: team).Hero(seat, -49_000 * east, 25_600);
                for (int other = 0; other < 6; other++)
                    if (other != seat) match.Hero(other, 0, 1_500 * other - 4_000);
                var born = new HashSet<int>();
                var passed = new HashSet<int>();
                while (match.World.Tick < 3_400)
                {
                    int now = match.World.Tick;
                    if (now < 2_500 && now % 90 == 0) match.Send(seat, Verb.Move, x: -49_000 * east, y: now / 90 % 2 == 0 ? 25_600 : 26_400);
                    if (now == 2_500) match.Send(seat, Verb.Move);
                    match.Step();
                    foreach (var m in match.World.Minions.Where(m => m.Lane == SmithLane.Upper))
                    {
                        if (now < 2_500) born.Add(m.Id);
                        if (m.Place.X * east > -41_000) passed.Add(m.Id);
                    }
                }
                Assert.Equal(20, born.Count);
                Assert.Empty(born.Except(passed));
            }
        }

        [Theory]
        [InlineData(-47_804, 23_920, -47_251, 23_488)]
        [InlineData(-48_158, 24_278, -47_673, 23_771)]
        [InlineData(-47_841, 23_929, -47_263, 23_532)]
        public void Two_face_to_face_get_past_each_other(int x, int y, int otherX, int otherY)
        {
            // Places from sieges. One wants to go around the gate in the south and the other in the north, and each is in the other's way.
            foreach (var team in new[] { Team.Blue, Team.Red })
            {
                int east = team == Team.Blue ? 1 : -1;
                var match = new LaneMatch(waves: false);
                for (int seat = 0; seat < 6; seat++) match.Hero(seat, 0, 1_500 * seat - 4_000);
                match.Minion(team, x * east, y);
                match.Minion(team, otherX * east, otherY);
                match.World.Minions[0].Path = new MinionPath { Side = -1 };
                match.World.Minions[1].Path = new MinionPath { Side = 1 };
                match.Until(300);
                Assert.All(match.World.Minions, m => Assert.True(m.Place.X * east > -41_000, $"{m.Id} is still at {m.Place}."));
            }
        }

        [Fact]
        public void Nobody_stands_still_for_good()
        {
            // 600 sieges. Up to three enemies and two friends stand, walk and drop in at a gate until tick 2,500, all of them out of reach of
            // any harm. 2,500 ticks after they have left, everyone who had 600 ticks for it must be past the gate.
            var held = new System.Collections.Concurrent.ConcurrentBag<string>();
            System.Threading.Tasks.Parallel.For(0, 600, number =>
            {
                var random = new Random(790_000 + number / 2);
                var team = number % 2 == 0 ? Team.Blue : Team.Red;
                int east = team == Team.Blue ? 1 : -1, enemy = team == Team.Blue ? 3 : 0, enemies = 0, mostFriends = number / 2 % 3;
                var match = new LaneMatch(onlyWavesOf: team);
                for (int seat = 0; seat < 6; seat++) match.Hero(seat, 0, 1_500 * seat - 4_000);
                while (match.World.Tick < 2_500)
                {
                    int now = match.World.Tick;
                    if (now % 250 == 0)
                    {
                        enemies = random.Next(4);
                        int friends = random.Next(mostFriends + 1);
                        for (int i = 0; i < 6; i++)
                        {
                            int seat = (enemy + i) % 6;
                            Vec2 there = i < 3 ? i < enemies ? Near() : new Vec2(0, 1_500 * seat - 4_000) : i - 3 < friends ? Near() : new Vec2(0, 1_500 * seat - 4_000);
                            if (random.Next(2) == 0) match.Hero(seat, there.X, there.Y);
                            else match.Send(seat, Verb.Move, x: there.X, y: there.Y);
                        }
                    }
                    else if (now % 70 == 0 && enemies > 0)
                    {
                        Vec2 there = Near();
                        match.Send(enemy + random.Next(enemies), Verb.Move, x: there.X, y: there.Y);
                    }
                    match.StepOnly();
                }
                for (int seat = 0; seat < 6; seat++) match.Hero(seat, 0, 1_500 * seat - 4_000).Send(seat, Verb.Stop);
                int last = 0;
                while (match.World.Tick < 5_000)
                {
                    match.StepOnly();
                    if (match.World.Tick == 4_400) last = match.World.Minions.Select(m => m.Id).DefaultIfEmpty().Max();
                }
                foreach (var m in match.World.Minions)
                    if (m.Id <= last && m.Place.X * east < -41_000) held.Add($"match {number}: {m.Id} at {m.Place}, side {m.Path.Side}");

                Vec2 Near()
                {
                    Vec2 there;
                    do there = new Vec2(-random.Next(41_000, 52_000) * east, 26_000 + random.Next(-3_400, 3_400));
                    while (!TestField.Map.GridOf(500, 0).Fits(there));
                    return there;
                }
            });
            Assert.True(held.IsEmpty, string.Join("\n", held.Take(20)));
        }

        [Theory]
        [InlineData(1, -1)]
        [InlineData(-1, 1)]
        [InlineData(1, 1)]
        [InlineData(-1, -1)]
        public void One_alone_beside_his_gate_finds_the_way(int side, int detour)
        {
            // Pushed against the gate in the middle of a detour, with nobody else near. He once changed both at the same moments for ever.
            foreach (var team in new[] { Team.Blue, Team.Red })
            {
                int east = team == Team.Blue ? 1 : -1;
                var match = new LaneMatch(waves: false);
                for (int seat = 0; seat < 6; seat++) match.Hero(seat, 0, 1_500 * seat - 4_000);
                int me = match.Minion(team, -47_086 * east, 23_900);
                match.World.Minions[0].Path = new MinionPath { Side = side, Detour = detour, DetourEndTick = 30 };
                match.Until(300); // 6 m are 45 ticks, and each wait is 20
                Assert.True(!match.World.TryFind(me, out var walker) || walker.Place.X * east > -41_000, $"He is still at {walker.Place}.");
            }
        }

        [Theory]
        [InlineData(1)]
        [InlineData(-1)]
        public void A_hero_in_the_gap_sends_them_to_the_other_side(int side)
        {
            foreach (var team in new[] { Team.Blue, Team.Red })
            {
                int east = team == Team.Blue ? 1 : -1, friend = team == Team.Blue ? 0 : 3;

                // He leaves at once. The minion keeps the side it changed to, all the way.
                var match = Walker();
                match.Hero(friend, -46_000 * east, 26_000 + 2_750 * side).Step();
                Assert.Equal(-side, match.World.Minions[0].Path.Side);
                match.Hero(friend, 0, 0);
                while (match.World.Minions[0].Place.X * east < -46_000) match.Step();
                Assert.Equal(-side, match.World.Minions[0].Path.Side);
                Assert.InRange((match.World.Minions[0].Place.Y - 26_000) * -side, 2_500, 3_000);

                // Someone in both gaps: there is no better side, so it does not change.
                match = Walker();
                match.Hero(friend, -46_000 * east, 26_000 + 2_750 * side).Hero(friend + 1, -46_000 * east, 26_000 - 2_750 * side);
                for (int i = 0; i < 8; i++)
                {
                    match.Step();
                    Assert.Equal(side, match.World.Minions[0].Path.Side);
                }

                LaneMatch Walker()
                {
                    var walk = new LaneMatch(waves: false, openGround: true);
                    walk.Minion(team, -50_000 * east, 24_000);
                    walk.World.Minions[0].Path = new MinionPath { Side = side };
                    return walk;
                }
            }
        }

        [Fact]
        public void A_chaser_goes_around_the_side_that_is_open()
        {
            foreach (var team in new[] { Team.Blue, Team.Red })
            {
                foreach (bool isPlugged in new[] { false, true })
                {
                    // North is shorter. With a friend in that gap he goes south.
                    int east = team == Team.Blue ? 1 : -1, friend = team == Team.Blue ? 0 : 3;
                    var match = new LaneMatch(waves: false, openGround: true).Hero((friend + 3) % 6, -46_000 * east, 29_700);
                    if (isPlugged) match.Hero(friend, -48_000 * east, 28_000);
                    int me = match.Minion(team, -49_200 * east, 26_000);
                    match.Until(10);
                    Assert.InRange((match.PlaceOf(me).Y - 26_000) * (isPlugged ? -1 : 1), 500, 1_500);
                }
            }
        }

        [Fact]
        public void Gates_shoot_what_no_guard_stops_and_minions_do_not()
        {
            // He stands north of the gate and looks at it all the time.
            var match = new LaneMatch(waves: false).Hero(0, 46_000, 29_100, immune: false);
            Guard(match, 0, Direction.From(new Vec2(0, -1))).Until(20);
            Assert.All(match.World.FollowingShots, s => Assert.False(s.CanBeBlocked));
            Assert.Contains(match.Events, e => e.SourceId == TestField.RedUpperGate && e.TargetId == 1 && e.Kind == SimEventKind.Damage);
            Assert.DoesNotContain(match.Events, e => e.Kind == SimEventKind.Blocked);
            match.AssertCastIds();

            foreach (var kind in new[] { UnitKind.MeleeMinion, UnitKind.RangedMinion })
            {
                foreach (bool looks in new[] { true, false })
                {
                    match = new LaneMatch(waves: false).Hero(0, 0, 26_000, immune: false);
                    int red = match.Minion(Team.Red, 1_200, 26_000, kind);
                    Guard(match, 0, looks ? East : West).Until(20);
                    Assert.Equal(looks ? SimEventKind.Blocked : SimEventKind.Damage, match.Events.Single(e => e.SourceId == red && e.TargetId == 1 && e.Kind != SimEventKind.AttackStarted).Kind);
                }
            }

            static LaneMatch Guard(LaneMatch match, int seat, Direction facing)
            {
                match.World.Heroes[seat].Guard = new GuardWindow(1_000, facing);
                return match;
            }
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)] // damage that a shield takes calls for help too
        public void Gates_and_minions_help_a_hurt_hero(bool isShielded)
        {
            // Blue hurts red in reach of the red gate, which has a blue ram nearer to it.
            var match = new LaneMatch(waves: false).Hero(0, 39_000, 26_000).Hero(3, 40_500, 26_000, immune: false);
            if (isShielded) match.World.Heroes[3].Shields = new[] { new Shield(300, 1_000) };
            int ram = match.Minion(Team.Blue, 41_500, 28_500, UnitKind.SiegeRam), red = match.Minion(Team.Red, 40_000, 28_500, UnitKind.SiegeRam);
            match.Until(40);
            Assert.Equal(new[] { ram }, TargetsOf(TestField.RedUpperGate, 0));
            Assert.Equal(new[] { ram }, TargetsOf(red, 0));
            match.Send(0, Verb.AttackTarget, 4).Until(100);
            var kind = isShielded ? SimEventKind.ShieldDamaged : SimEventKind.Damage;
            int hurt = match.Events.First(e => e.SourceId == 1 && e.TargetId == 4 && e.Kind == kind).Tick;
            Assert.DoesNotContain(match.Events, e => isShielded && e.TargetId == 4 && e.Kind == SimEventKind.Damage && e.Tick <= hurt);
            Assert.Equal(new[] { 1 }, TargetsOf(TestField.RedUpperGate, hurt + 1));
            Assert.Equal(new[] { 1 }, TargetsOf(red, hurt + 1));

            int[] TargetsOf(int id, int from) => match.Events.Where(e => e.SourceId == id && e.Kind == SimEventKind.AttackStarted && e.Tick >= from).Select(e => e.TargetId).Distinct().ToArray();
        }

        [Fact]
        public void The_dying_call_for_help_too()
        {
            var match = new LaneMatch(waves: false).Hero(0, 39_000, 26_000).Hero(3, 40_500, 26_000, immune: false);
            match.World.Heroes[3].Hp = 1;
            int ram = match.Minion(Team.Blue, 41_500, 28_500, UnitKind.SiegeRam);
            match.Send(0, Verb.AttackTarget, 4).Until(60);
            int death = match.Events.Single(e => e.TargetId == 4 && e.Flags == SimEventFlags.Lethal).Tick;
            Assert.Contains(match.Events, e => e.SourceId == TestField.RedUpperGate && e.TargetId == ram);
            Assert.All(match.Events.Where(e => e.SourceId == TestField.RedUpperGate && e.Kind == SimEventKind.AttackStarted && e.Tick > death), e => Assert.Equal(1, e.TargetId));
        }

        [Fact]
        public void Nobody_attacks_a_hero_he_cannot_see()
        {
            // The brush is from y = 17500 to 20500. The minion on the road is within its 5 m, but not within the 2 m that see into brush.
            foreach (bool isRevealed in new[] { false, true })
            {
                var match = new LaneMatch(waves: false).Hero(3, -15_000, 20_000);
                if (isRevealed) match.World.Heroes[3].BrushRevealEndTick = 1_000;
                match.Minion(Team.Blue, -15_500, 23_200, UnitKind.RangedMinion);
                match.Until(40);
                Assert.Equal(isRevealed, match.Events.Any(e => e.TargetId == 4 && e.Kind == SimEventKind.AttackStarted));
            }
        }

        [Fact]
        public void A_windup_that_ends_early_says_so()
        {
            foreach (bool hasAnother in new[] { false, true })
            {
                var match = new LaneMatch(waves: false).Hero(3, 1_300, 26_000);
                int me = match.Minion(Team.Blue, 0, 26_000);
                if (hasAnother) match.Hero(4, 1_000, 27_000).World.Heroes[4].Position = new Vec2(0, 27_390);
                match.Until(3);
                match.World.Heroes[3].Hp = 0;
                match.Until(6);
                var events = match.Events.Where(e => e.SourceId == me).Select(e => (e.Kind, e.TargetId, e.CastId)).ToArray();
                Assert.Equal(hasAnother ? 3 : 2, events.Length);
                Assert.Equal((SimEventKind.AttackStarted, 4), (events[0].Kind, events[0].TargetId));
                Assert.Equal((SimEventKind.AttackCancelled, 4, events[0].CastId), events[1]);
                if (hasAnother) Assert.Equal((SimEventKind.AttackStarted, 5), (events[2].Kind, events[2].TargetId));
            }
        }

        [Fact]
        public void Every_hit_has_the_cast_id_of_its_attack()
        {
            var match = new LaneMatch().Hero(0, 40_000, 26_000, immune: false);
            match.Until(900).AssertCastIds();
            foreach (int kind in new[] { 0, 1, 2 })
                Assert.Contains(match.Events, e => e.Kind == SimEventKind.Damage && (kind == 0 ? e.SourceId == TestField.RedUpperGate : e.Amount == (kind == 1 ? 26 : 32)));
        }
    }
}
