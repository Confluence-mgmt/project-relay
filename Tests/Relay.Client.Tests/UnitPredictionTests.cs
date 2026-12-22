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

                // The server does the same, on the tick that was said or right next to it.
                int expected = match.Own.Windup.Value.StartTick;
                Assert.True(match.RunUntil(() => match.Me.Windup.HasValue, 200), match.About);
                Assert.InRange(match.Me.Windup!.Value.StartTick, expected - 1, expected + 1);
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
                var trail = new Queue<string>(); int known = 0;
                match.Run(1_000 * seconds, () =>
                {
                    if (match.Client.State.Newest is { Tick: > 0 } nw) {
                    var ow = nw.Own!; var tg = ow.OrderTargetId; var tu = nw.Match!.Find(tg);
                    var line = $"now{match.Now} t{nw.Tick} own{match.Own.Tick:0.0} srv {nw.Find(1)!.Value.Position} {ow.Order} {tg} at {tu?.Position} hp{tu?.Hp} goal {ow.MoveGoal} | drawn {match.Own.Position} w{match.Own.Windup?.TargetId} small {match.Small.Heroes[0].Order} {match.Small.Heroes[0].OrderTargetId}/{match.Small.Heroes[0].LostTargetId}";
                    if (match.Now % 30 == 0) trail.Enqueue(line); if (trail.Count > 12) trail.Dequeue();
                    if (match.Corrections.Count > known) { known = match.Corrections.Count; var c = match.Corrections[^1]; if (c.IsSnap) _output.WriteLine($"SNAPhits, corr {c.SizeMm}\nhits, corr   " + string.Join("\nhits, corr   ", trail) + "\nhits, corr   " + line); }
                    }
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
            Assert.True(hits > 100, about);
            Assert.True(snaps * secondsPerSnap <= matches * seconds, about);
            Assert.True(sizes.Count <= matches * seconds, about);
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
                Vec2 me = view.Find(1)!.Value.Position;
                bool isThere = view.Match!.Find(_target) is UnitSnapshot old && CanBeHit(old);
                _next = view.Tick + 2 + _random.Next(12);
                if (isThere && _random.Next(3) == 0)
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
                _ => EntityIds.IsMinion(unit.Id) && Math.Abs(unit.Position.X) < 30_000,
            };
        }
    }
}
