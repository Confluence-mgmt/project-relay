using System.Diagnostics;
using System.Reflection;
using Relay.Content;
using Relay.Protocol;
using Relay.Sim;
using Xunit.Abstractions;

namespace Relay.Client.Tests
{
    /// <summary>Ticket T-072: the own hero answers as fast to an order on a minion, a gate or a camp as to one on a hero.</summary>
    public class UnitPredictionTests
    {
        private const int OneTickMs = 40; // and a frame

        private static readonly MatchField Field = MatchMaps.FullCrossroads.Map.Field!;
        private static readonly Vec2 OnRoad = new(0, 26_000); // the upper road is straight here
        private static readonly Vec2 RedGate = new(46_000, 26_000), Fang = Field.Camps[0].Home;
        private static readonly int RedGateId = EntityIds.FirstStructure + Field.Structures.ToList().FindIndex(s => s.Place == RedGate);

        private readonly ITestOutputHelper _output;

        public UnitPredictionTests(ITestOutputHelper output) => _output = output;

        // With an enemy minion this far to the east of the hero. Others were there first and out of sight, so its number here is another one than at the server.
        private static UnitMatch NextToMinion(int distanceMm, int roundTripMs, UnitScript script, int hp = 0)
        {
            script.EachTick = world =>
            {
                if (world.Tick != 5) return;
                for (int i = 0; i < 3; i++) UnitScript.Spawn(world, Team.Red, new Vec2(60_000 + 1_000 * i, 10_000));
                int id = UnitScript.Spawn(world, Team.Red, OnRoad + new Vec2(distanceMm, 0));
                if (hp > 0) script.Hit(id, 360 - hp);
            };
            return Ready(new UnitMatch(roundTripMs, w => w.Heroes[0].Position = OnRoad, script));
        }

        private static UnitMatch Ready(UnitMatch match, int ms = 1_000)
        {
            match.Run(ms);
            Assert.Equal(ClientStatus.Playing, match.Client.Status);
            Assert.True(match.Own.Tick > 0 && match.Own.IsPredicting, match.About);
            match.Corrections.Clear();
            return match;
        }

        private static long Apart(Vec2 a, Vec2 b) => (a - b).Length;

        /// <summary>Whoever stands far away is walked to on the next tick, and hit on the next tick after getting there.</summary>
        [Theory]
        [InlineData(UnitKind.MeleeMinion, 80)]
        [InlineData(UnitKind.MeleeMinion, 140)]
        [InlineData(UnitKind.Gate, 80)]
        [InlineData(UnitKind.Gate, 140)]
        [InlineData(UnitKind.Camp, 80)]
        [InlineData(UnitKind.Camp, 140)]
        public void Starts_at_once(UnitKind kind, int roundTripMs)
        {
            foreach (bool isNear in new[] { false, true })
            {
                var script = new UnitScript();
                // The surface of a gate counts, not its middle, so from 3.9 m it is in range.
                var match = kind switch
                {
                    UnitKind.Gate => Ready(new UnitMatch(roundTripMs, w => w.Heroes[0].Position = RedGate - new Vec2(isNear ? 3_900 : 8_000, 0), script)),
                    UnitKind.Camp => Ready(new UnitMatch(roundTripMs, w => w.Heroes[0].Position = Fang - new Vec2(isNear ? 1_900 : 6_000, 0), script), 11_000),
                    _ => NextToMinion(isNear ? 1_900 : 6_000, roundTripMs, script),
                };
                var target = match.Shown(match.Me.Position + new Vec2(3_000, 0));
                Assert.Equal(kind, target.Kind);
                if (kind == UnitKind.MeleeMinion) Assert.NotEqual(match.World.Minions[^1].Id, target.Id);
                Vec2 from = match.Own.Position;

                Assert.True(match.Client.Attack(target.Id));
                match.Run(OneTickMs);
                Assert.Equal((OrderKind.None, from), (match.Me.Order, match.Me.Position)); // the server knows nothing yet
                Assert.True(match.Own.Facing.X > Direction.Scale / 2, $"{match.Own.Facing}"); // the way to a gate ends beside its middle
                if (!isNear) Assert.InRange(match.Own.Position.X, from.X + 1, from.X + 400);
                Assert.True(match.RunUntil(() => match.Own.Windup.HasValue, isNear ? 5 : 1_500), match.About);
                Assert.Null(match.Me.Windup);
                Assert.Equal(target.Id, match.Own.Windup!.Value.TargetId);

                // The server does the same, about on the tick that was said: how long this line takes is still a guess with the first order.
                int expected = match.Own.Windup.Value.StartTick;
                Assert.True(match.RunUntil(() => match.Me.Windup.HasValue, 200), match.About);
                Assert.InRange(match.Me.Windup!.Value.StartTick, expected - 2, expected + 2);
                match.Run(3_000);
                Assert.True(match.World.TryFind(match.Me.OrderTargetId, out var hit) && hit.Hp < hit.MaxHp, "it was hit");
                Assert.Equal(match.Me.Position, match.Own.Position);
                Assert.Equal((0, 0), (match.Own.Snaps, match.Own.Faults));
                Assert.All(match.Corrections, c => Assert.InRange(c.SizeMm, 0, 2 * 184)); // an order can be read a tick sooner or later than expected
            }
        }

        /// <summary>
        /// Real waves and camps, a player who hits whoever is nearest and steps back in between, and the bad line of the duel report. The limits for
        /// the snaps are those of the duel in DuelReportTests.
        /// </summary>
        [Theory]
        [InlineData("minions", 30, 100)]
        [InlineData("minions", 80, 40)]
        [InlineData("minions", 140, 12)]
        [InlineData("gate", 30, 100)]
        [InlineData("gate", 80, 40)]
        [InlineData("gate", 140, 12)]
        [InlineData("camps", 30, 100)]
        [InlineData("camps", 80, 40)]
        [InlineData("camps", 140, 12)]
        public void No_stutter(string fight, int roundTripMs, int secondsPerSnap)
        {
            const int matches = 4, seconds = 100;
            var sizes = new List<int>();
            int snaps = 0, hits = 0, faults = 0;
            for (ulong seed = 1; seed <= matches; seed++)
            {
                Vec2 start = fight == "gate" ? RedGate - new Vec2(9_000, 0) : fight == "camps" ? Fang - new Vec2(3_000, 0) : OnRoad;
                var match = new UnitMatch(roundTripMs, w => w.Heroes[0].Position = start, isBadLine: true, seed: seed);
                var fighter = new Fighter(match, fight, seed);
                match.Run(1_000 * seconds, () =>
                {
                    match.Me.Hp = match.Me.MaxHp; // this is about the walk, not about who wins
                    fighter.Think();
                    while (match.Client.State.TryTakeEvent(out var e))
                        if (e!.Kind == SimEventKind.Damage && e.SourceId == 1) hits++;
                });
                sizes.AddRange(match.Corrections.Select(c => c.SizeMm));
                snaps += match.Own.Snaps;
                faults += match.Own.Faults;
            }
            sizes.Sort();
            int Size(int percent) => sizes.Count == 0 ? 0 : sizes[Math.Min(sizes.Count - 1, sizes.Count * percent / 100)];
            string about = $"{fight}, {roundTripMs} ms: {hits} hits, corrections {sizes.Count} in {matches * seconds} s, half up to {Size(50)} mm, 95% up to {Size(95)} mm, largest {Size(100)} mm, snaps {snaps}";
            _output.WriteLine(about);
            Assert.Equal(0, faults);
            Assert.True(hits > 60, about);
            Assert.True(snaps * secondsPerSnap <= matches * seconds, about);
            Assert.True(sizes.Count <= matches * seconds, about);
        }

        /// <summary>The server is asleep, so whatever happens here is made up by the client. It plays the whole attack, and nothing comes of it.</summary>
        [Theory]
        [InlineData(UnitKind.MeleeMinion)]
        [InlineData(UnitKind.Gate)]
        [InlineData(UnitKind.Camp)]
        public void Never_invents_an_outcome(UnitKind kind)
        {
            var script = new UnitScript();
            var match = kind switch
            {
                UnitKind.Gate => Ready(new UnitMatch(80, w => w.Heroes[0].Position = RedGate - new Vec2(3_900, 0), script)),
                UnitKind.Camp => Ready(new UnitMatch(80, w => w.Heroes[0].Position = Fang - new Vec2(1_900, 0), script), 11_000),
                _ => NextToMinion(1_900, 80, script, hp: 1),
            };
            match.IsServerAsleep = true;
            match.Run(100);
            var before = match.Newest;
            while (match.Client.State.TryTakeEvent(out _)) { } // of the hit that left the minion with 1 HP
            var target = match.Shown(match.Me.Position + new Vec2(3_000, 0));
            Assert.Equal(kind, target.Kind);
            Assert.True(match.Client.Attack(target.Id));
            match.Run(OneTickMs);
            Assert.True(match.Own.Windup.HasValue);
            match.Run(450, () => AssertAsTold(match));
            Assert.Null(match.Own.Windup); // the blow has fallen
            Assert.Same(before, match.Newest);
            Assert.Equal(target.Hp, match.Newest.Match!.Find(target.Id)!.Value.Hp);
            Assert.Equal(before.Match!.Gold, match.Newest.Match.Gold);
            Assert.False(match.Client.State.TryTakeEvent(out _));
            Assert.False(match.Client.State.TryTakeAnnouncement(out _));

            // Then the server says it.
            match.IsServerAsleep = false;
            match.Run(1_000);
            Assert.True(match.Newest.Match!.Find(target.Id) is not UnitSnapshot now || now.Hp < target.Hp);
            Assert.Equal(0, match.Own.Faults);
        }

        /// <summary>In a real wave fight, on every frame.</summary>
        [Fact]
        public void The_units_stand_where_the_server_said_last()
        {
            var match = new UnitMatch(80, w => w.Heroes[0].Position = OnRoad, isBadLine: true);
            var fighter = new Fighter(match, "minions", 1);
            int most = 0;
            match.Run(60_000, () =>
            {
                match.Me.Hp = match.Me.MaxHp;
                fighter.Think();
                AssertAsTold(match);
                most = Math.Max(most, match.Small.Minions.Length);
            });
            Assert.True(most >= 15 && match.Own.Faults == 0, $"{most} minions\n{match.About}");
        }

        private static void AssertAsTold(UnitMatch match)
        {
            if (match.Client.State.Newest is not { Tick: > 0 } newest) return;
            var small = match.Small;
            var told = newest.Match!.Units;
            Assert.Equal(told.Where(u => EntityIds.IsMinion(u.Id) && u.Hp > 0).Select(u => (u.Position.X, u.Position.Y, u.Kind, u.Team!.Value)).Order(),
                small.Minions.Where(m => m.IsAlive).Select(m => (m.Place.X, m.Place.Y, m.Kind, m.Team)).Order());
            Assert.Equal(told.Where(u => EntityIds.IsStructure(u.Id)).Select(u => (u.Id, u.Kind, u.Hp > 0)), small.Structures.Select(s => (s.Id, s.Kind, s.IsAlive)));
            Assert.Equal(told.Where(u => u.Camp.HasValue && u.Hp > 0).Select(u => (u.Id, u.Position, u.Mode != CampMode.Returning)),
                small.Camps.Where(c => c.State.IsHere).Select(c => (c.Id, c.Place, c.IsAlive)));
            Assert.Empty(small.FollowingShots);
            Assert.Empty(small.Projectiles);
            Assert.Equal(MatchStatus.Playing, small.Status);
            foreach (var hero in newest.Heroes) Assert.Equal(hero.Hp, small.Heroes[hero.EntityId - 1].Hp);
        }

        /// <summary>However the target goes: the client ends the attack as the server does, and stands where the server says.</summary>
        [Theory]
        [InlineData("dies in the windup")]
        [InlineData("dies on the way there")]
        [InlineData("leaves sight in the windup")]
        [InlineData("leaves sight on the way there")]
        [InlineData("camp dies in the windup")]
        [InlineData("camp leaves sight in the windup")]
        [InlineData("camp goes home")]
        [InlineData("gate falls")]
        public void Target_gone(string how)
        {
            foreach (int roundTripMs in new[] { 30, 80, 140 })
            {
                var script = new UnitScript();
                bool isWalking = how.EndsWith("on the way there");
                var match = how switch
                {
                    "gate falls" => Ready(new UnitMatch(roundTripMs, w => w.Heroes[0].Position = RedGate - new Vec2(3_900, 0), script)),
                    _ when how.StartsWith("camp") => Ready(new UnitMatch(roundTripMs, w => w.Heroes[0].Position = Fang - new Vec2(1_900, 0), script), 11_000),
                    _ => NextToMinion(isWalking ? 8_000 : 1_900, roundTripMs, script),
                };
                Vec2 from = match.Me.Position;
                var target = match.Shown(from + new Vec2(3_000, 0));
                Assert.True(match.Client.Attack(target.Id));
                match.Run(OneTickMs);
                Assert.True(match.Own.Windup.HasValue != isWalking);
                int start = match.Own.Windup?.StartTick ?? 0;
                match.Run(how == "camp goes home" ? 900 : 0); // it has to be angry first, or it would only walk back
                Assert.True(match.RunUntil(() => match.Me.Order == OrderKind.Attack && (isWalking || match.Me.Windup.HasValue), 500));
                match.Run(isWalking ? 300 : 0);
                int id = match.Me.OrderTargetId;

                Vec2 seenAt = match.World.TryFind(id, out var unit) ? unit.Place : default;
                if (how == "camp leaves sight in the windup") match.World.Camps[0].Place = new Vec2(30_000, 0);
                else if (how.StartsWith("leaves sight")) match.World.Minions[^1].Place = new Vec2(30_000, 0);
                else if (how == "camp goes home") match.World.Camps[0].Place += new Vec2(CampNumbers.LeashMm + 100, 0);
                else script.Hit(id, 1_000_000);

                bool isLost = how.Contains("leaves sight");
                Assert.True(match.RunUntil(() => match.Me.Order == (isLost ? OrderKind.Move : OrderKind.None) && (isLost || match.Me.Windup == null), 100), match.About);
                Assert.Equal(how.EndsWith("leaves sight in the windup"), match.Me.Windup.HasValue); // ruling R64
                int last = match.World.Tick;
                Assert.True(match.RunUntil(() => match.Newest.Tick > last, 400));
                if (how.EndsWith("leaves sight in the windup"))
                {
                    // The blow goes on, on the same tick as before, and his name is not told any more. Then the walk begins at once.
                    Assert.True(roundTripMs > 30 || match.Own.Windup.HasValue); // from farther away it is over by now
                    if (match.Own.Windup is OwnWindup rest)
                    {
                        Assert.Equal((start, EntityIds.None), (rest.StartTick, rest.TargetId));
                        Assert.True(match.RunUntil(() => match.Own.Windup == null, 300));
                        Assert.InRange(match.Own.Tick, start + 5, start + 9);
                    }
                    match.Run(100);
                    Assert.True(match.Own.Position.X > from.X + 100, $"{match.Own.Position}");
                }
                else
                {
                    Assert.Null(match.Own.Windup);
                    match.Client.Attack(target.Id); // who has just died is still shown for a moment, and cannot be hit any more
                }
                match.Run(300, () => Assert.True(match.Own.Windup == null));
                match.Run(3_000);
                Assert.Equal(match.Me.Position, match.Own.Position);
                Assert.Equal(OrderKind.None, match.Me.Order);
                if (isLost) Assert.InRange(Apart(match.Own.Position, seenAt), 0, 20);
                if (!isWalking) Assert.Equal(0, match.Own.Snaps);
                Assert.Equal(0, match.Own.Faults);

                // An order on what is left of it, or on nobody, does nothing here either.
                Vec2 rests = match.Own.Position;
                int corrections = match.Own.Corrections;
                match.Client.Attack(target.Id);
                match.Run(700, () => Assert.True(match.Own.Windup == null && match.Own.Position == rests));
                Assert.Equal(corrections, match.Own.Corrections);
            }
        }

        /// <summary>
        /// Kite could shoot from 7 m, but a camp is hurt only from inside its ring (ruling R89). His own game knows that too: he walks in and shoots from
        /// there, and nothing has to be put right.
        /// </summary>
        [Theory]
        [InlineData(30)]
        [InlineData(80)]
        public void An_archer_walks_into_the_ring_of_a_camp(int roundTripMs)
        {
            var match = Ready(new UnitMatch(roundTripMs, w => w.Heroes[0].Position = Fang - new Vec2(6_000, 0), new UnitScript(), hero: KiteKit.Practice), 11_000);
            Assert.True(match.Client.Attack(match.Shown(Fang).Id));
            Assert.True(match.RunUntil(() => match.Own.Windup.HasValue, 1_500));
            Assert.InRange(Apart(match.Own.Position, Fang), 3_800, 4_000);
            Assert.True(match.RunUntil(() => match.World.Camps[0].State.Mode == CampMode.Fighting, 1_000));

            // On its knees it is a target like before.
            match.World.Camps[0].State = match.World.Camps[0].State.Break(match.World.Tick - 1);
            Assert.True(match.RunUntil(() => match.Shown(Fang).Mode == CampMode.Kneeling, 300));
            int hp = match.World.Camps[0].State.Hp;
            match.Run(1_000);
            Assert.True(match.Me.OrderTargetId == match.World.Camps[0].Id && match.World.Camps[0].State.Hp <= hp - 2 * 76);
            Assert.Equal((0, 0), (match.Own.Snaps, match.Own.Faults));
            Assert.Equal(match.Me.Position, match.Own.Position);
            Assert.All(match.Corrections, c => Assert.InRange(c.SizeMm, 0, 2 * 184)); // as in Starts_at_once
        }

        /// <summary>Ruling R63. In the small world it is a new one then, but its number outside stays the same.</summary>
        [Theory]
        [InlineData(30)]
        [InlineData(80)]
        public void Seen_again_it_is_attacked_again(int roundTripMs)
        {
            var match = NextToMinion(8_000, roundTripMs, new UnitScript());
            var target = match.Shown(match.Me.Position + new Vec2(8_000, 0));
            Assert.True(match.Client.Attack(target.Id));
            match.Run(300);
            match.World.Minions[^1].Place = new Vec2(30_000, 0);
            match.Run(300);
            Assert.Equal((OrderKind.Move, 0), (match.Me.Order, match.Small.Minions.Length));
            match.World.Minions[^1].Place = target.Position;
            Assert.True(match.RunUntil(() => match.Own.Windup.HasValue, 1_500), match.About);
            Assert.Null(match.Me.Windup); // it knew that before the server did it
            Assert.Equal(target.Id, match.Own.Windup!.Value.TargetId);
            Assert.NotEqual(target.Id, match.Small.Minions[^1].Id);
            // It winds up once, on one tick, however many snapshots tell of it.
            int start = match.Own.Windup.Value.StartTick;
            match.Run(800, () =>
            {
                if (match.Own.Windup is OwnWindup now) Assert.True(now.StartTick == start && match.Own.Tick < start + 8, $"{start}, {now.StartTick}, {match.Own.Tick}");
            });
            match.Run(200);
            Assert.True(match.Newest.Match!.Find(target.Id)!.Value.Hp < target.Hp);
            Assert.Equal((0, 0), (match.Own.Snaps, match.Own.Faults));
        }

        /// <summary>A gate is a wall until it falls. From then on the client walks through as the server does.</summary>
        [Theory]
        [InlineData(80)]
        [InlineData(140)]
        public void A_fallen_gate_opens_the_way(int roundTripMs)
        {
            var script = new UnitScript();
            var match = Ready(new UnitMatch(roundTripMs, w => w.Heroes[0].Position = RedGate - new Vec2(9_000, 0), script));
            Vec2 behind = RedGate + new Vec2(3_500, 0);
            Assert.True(match.Client.Move(behind));
            match.Run(700);
            Assert.NotEqual(0, match.Own.Facing.Y); // around it
            script.Hit(RedGateId, 1_000_000);
            match.Run(400);
            int corrections = match.Own.Corrections;
            match.Run(3_000);
            Assert.InRange(match.Own.Corrections, corrections, corrections + 1);
            Assert.Equal((behind, behind), (match.Me.Position, match.Own.Position));

            Assert.True(match.Client.Move(RedGate - new Vec2(6_000, 0)));
            match.Run(800);
            Assert.InRange(Apart(match.Own.Position, RedGate), 0, 2_000); // where it stood
            match.Run(2_000);
            Assert.Equal(match.Me.Position, match.Own.Position);
            Assert.InRange(match.Own.Snaps, 0, 1);
            Assert.Equal(0, match.Own.Faults);
        }

        /// <summary>Otherwise every test that counts bytes is red once in a while, also when nothing is made: see the project file.</summary>
        [Fact]
        public void Nothing_collects_beside_a_test() => Assert.Equal(System.Runtime.GCLatencyMode.Batch, System.Runtime.GCSettings.LatencyMode);

        /// <summary>The biggest fight: 80 minions in sight, the longest delay, and an own hero in the middle who attacks.</summary>
        [Fact]
        public void Eighty_minions_cost_next_to_nothing()
        {
            var script = new UnitScript
            {
                EachTick = world =>
                {
                    if (world.Tick == 5)
                        for (int i = 0; i < 80; i++) UnitScript.Spawn(world, i % 2 == 0 ? Team.Red : Team.Blue, OnRoad + new Vec2(2_500 + 800 * (i % 10), 800 * (i / 10) - 2_800));
                    for (int i = 0; i < world.Minions.Length; i++) world.Minions[i].Place += new Vec2(world.Tick % 60 < 30 ? 40 : -40, 0);
                },
            };
            var match = Ready(new UnitMatch(140, w => w.Heroes[0].Position = OnRoad, script));
            var snapshots = new List<SnapshotMessage>();
            var watch = new Stopwatch();
            int target = match.Newest.Match!.Units.First(u => EntityIds.IsMinion(u.Id) && u.Team == Team.Red && u.Position.Y == OnRoad.Y - 2_800 + 2_400).Id;
            for (int frame = 0; frame < 2_400; frame++)
            {
                // Someone else keeps it alive.
                for (int i = 0; i < match.World.Minions.Length; i++)
                    if (match.World.Minions[i].State.Hp < 200) match.World.Minions[i].State = match.World.Minions[i == 0 ? 1 : 0].State;
                if (frame % 400 == 0) match.Client.Attack(target);
                if (frame % 400 == 300) match.Client.Move(OnRoad - new Vec2(1_000, 0));
                match.Run(5);
                if (snapshots.Count == 0 || snapshots[^1].Tick != match.Newest.Tick) snapshots.Add(match.Newest.Copy());
            }
            Assert.Equal(80, match.Small.Minions.Length);
            Assert.Equal(0, match.Own.Faults);

            (double Median, double Slowest, long Bytes) Measure(IReadOnlyList<SnapshotMessage> told)
            {
                var own = (OwnHero)Activator.CreateInstance(typeof(OwnHero), BindingFlags.NonPublic | BindingFlags.Instance, null,
                    new object[] { new OwnHeroRules(Enumerable.Repeat(JinwooKit.Practice, WorldState.SeatCount).ToArray(), MatchMaps.FullCrossroads.Map) }, null)!;
                T Method<T>(string name) where T : Delegate => typeof(OwnHero).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance)!.CreateDelegate<T>(own);
                var advance = Method<Action<long>>("Advance");
                var take = Method<Action<SnapshotMessage, int>>("Take");
                Method<Action<double>>("HeardJoinAnswer")(140 * 30 / 1000.0);
                var times = new List<double>();
                long bytes = 0;
                for (int i = 0; i < told.Count; i++)
                {
                    long now = told[i].Tick * 1000L / 30, allocated = GC.GetAllocatedBytesForCurrentThread();
                    watch.Restart();
                    advance(now);
                    take(told[i], 0);
                    watch.Stop();
                    if (i < 20) continue;
                    bytes += GC.GetAllocatedBytesForCurrentThread() - allocated;
                    times.Add(watch.Elapsed.TotalMilliseconds);
                }
                Assert.Equal(0, own.Faults);
                times.Sort();
                return (times[times.Count / 2], times[^1], bytes / times.Count);
            }

            // Without all but the one he attacks.
            var few = snapshots.Select(s => new SnapshotMessage(s.Tick, s.LastSequence, s.Heroes, s.Own!, new MatchSnapshot(0, s.Match!.Phase, s.Match.Timers, s.Match.Returns,
                s.Match.Units.Where(u => !EntityIds.IsMinion(u.Id) || u.Id == target).ToArray()))).ToArray();
            for (int i = 0; i < 5; i++) Measure(few); // warm
            var one = Measure(few);
            for (int i = 0; i < 5; i++) Measure(snapshots);
            var many = Measure(snapshots);
            string about = $"cost of a frame with a snapshot: 1 minion {one.Median:0.000} ms, slowest {one.Slowest:0.000}, {one.Bytes} bytes. 80 minions {many.Median:0.000} ms, slowest {many.Slowest:0.000}, {many.Bytes} bytes";
            _output.WriteLine(about);
            // Far more than it takes, because a busy machine is no fault. This is a debug build.
            Assert.True(many.Median < 1, about);
            Assert.InRange(many.Bytes, 0, one.Bytes + 100);
        }

        private sealed class Fighter
        {
            private readonly UnitMatch _match;
            private readonly string _fight;
            private readonly RandomStream _random;
            private int _target, _next, _camp;

            public Fighter(UnitMatch match, string fight, ulong seed)
            {
                _match = match;
                _fight = fight;
                _random = new RandomStream(seed, "fighter");
            }

            public void Think()
            {
                if (_match.Client.State.Newest is not { Tick: > 0 } view || view.Tick < _next) return;
                var shown = view.Find(1)!.Value;
                Vec2 me = shown.Position;
                bool isThere = view.Match!.Find(_target) is UnitSnapshot old && CanBeHit(old);
                _next = view.Tick + 2 + _random.Next(6);
                if (isThere && shown.Windup == null && view.Own!.AttackReadyTick > view.Tick + 10 && _random.Next(2) == 0)
                {
                    // A step to the side, as good players do between two hits.
                    _match.Client.Move(me + new Vec2(_random.Next(4_001) - 2_000, _random.Next(4_001) - 2_000));
                    _target = EntityIds.None;
                    return;
                }
                if (isThere) return;
                var near = view.Match.Units.Where(CanBeHit).OrderBy(u => Apart(u.Position, me)).ToList();
                if (near.Count > 0) _match.Client.Attack(_target = near[0].Id);
                else if (_fight == "camps")
                {
                    // To the next one of this half.
                    if (Apart(me, Field.Camps[_camp].Home) < 4_000 && view.Tick > CampNumbers.FirstSpawnTick) _camp = (_camp + 1) % 3;
                    _match.Client.Move(Field.Camps[_camp].Home - new Vec2(2_000, 0));
                }
                else _match.Client.Move(_fight == "gate" ? RedGate - new Vec2(7_000, 0) : OnRoad);
            }

            private bool CanBeHit(UnitSnapshot unit) => unit.Hp > 0 && unit.Team != Team.Blue && unit.Mode != CampMode.Returning && _fight switch
            {
                "gate" => unit.Id == RedGateId,
                "camps" => unit.Kind == UnitKind.Camp,
                _ => EntityIds.IsMinion(unit.Id) && Math.Abs(unit.Position.Y - OnRoad.Y) < 5_000 && Math.Abs(unit.Position.X) < 34_000, // his own road, between the gates
            };
        }
    }
}
