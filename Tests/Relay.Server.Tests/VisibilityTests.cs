using System.Buffers.Binary;
using Relay.Content;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Server.Tests
{
    /// <summary>
    /// SPEC sections 06, 21 and 38: a hacked game cannot find out more than its player may know. These tests read the bytes as
    /// they arrive, and work out for themselves who sees whom.
    /// </summary>
    public class VisibilityTests
    {
        // Two sides of a wall, brush, the way past both, and further off in both directions.
        private static readonly Vec2[] Places =
        {
            new(-21_000, 10_000), new(-21_000, 1_000), new(-21_000, 13_750), new(-21_500, 14_100), new(-9_000, 26_000), new(-27_000, 13_000), new(-7_000, 6_000), new(0, 0), new(-39_000, 0), new(21_000, 13_750), new(27_000, 13_000),
        };

        private static readonly Vec2 InBrush = new(-21_000, 13_750);

        private static MatchSettings Settings(int startPlayers = 1) => new() { MatchId = 7, StartPlayers = startPlayers };

        // Jinwoo who cannot be killed and has Dragon Kick all the time, so that it often comes from out of sight.
        private static HeroDef Tough()
        {
            var real = JinwooKit.Practice;
            var r = new AbilityDef(cooldownTicks: 90, controlTick: real.R!.ControlTick, dash: real.R.Dash, shot: real.R.Shot);
            return new HeroDef(5_000_000, real.SpeedMmPerSec, real.RadiusMm, real.Basic, real.Q, real.W, real.E, r);
        }

        private static WorldState World(HeroDef def) => new(1, Enumerable.Repeat(def, WorldState.SeatCount).ToArray());

        private static Team TeamOf(int seat) => seat < 3 ? Team.Blue : Team.Red;

        private static bool HasBytes(byte[] packet, Vec2 place)
        {
            var pattern = new byte[8];
            BinaryPrimitives.WriteInt32LittleEndian(pattern, place.X);
            BinaryPrimitives.WriteInt32LittleEndian(pattern.AsSpan(4), place.Y);
            return packet.AsSpan().IndexOf(pattern) >= 0;
        }

        private static bool HasBytes(byte[] packet, int number)
        {
            var pattern = new byte[4];
            BinaryPrimitives.WriteInt32LittleEndian(pattern, number);
            return packet.AsSpan().IndexOf(pattern) >= 0;
        }

        /// <summary>The rules of section 06 once more, written from the spec and the drawing of the map alone.</summary>
        private static bool Sees(Vec2 viewer, Vec2 target, bool isRevealed)
        {
            long distance = (target - viewer).LengthSquared;
            if (distance > 12_000L * 12_000 || CrossroadsMap.SightWalls.Any(w => w.Touches(viewer, target))) return false;
            var brush = CrossroadsMap.Brush.Where(b => b.Contains(target)).ToList();
            return brush.Count == 0 || isRevealed || distance <= 2_000L * 2_000 || brush.Any(b => b.Contains(viewer));
        }

        private sealed record Moment(Vec2[] Positions, bool[] BlueSees, bool[] RedSees, SimEvent[] Events)
        {
            public bool[] SeenBy(Team team) => team == Team.Blue ? BlueSees : RedSees;
            public bool Knows(Team team, int entityId) => entityId != EntityIds.None && SeenBy(team)[entityId - 1];
        }

        /// <summary>A rampart and its seam are shown to the team that raised it and to whoever sees them, and to nobody else, not even as bytes. It hides who stands behind it.</summary>
        [Fact]
        public void A_rampart_is_shown_to_who_sees_it()
        {
            var world = World(BraumKit.Practice);
            world.Heroes[0].Position = new Vec2(-9_000, 26_000); // the others stay at their fountains
            var sight = MatchMaps.Crossroads.Map.Sight;
            var simulation = new Simulation(world, MatchMaps.Crossroads.Map);
            var views = new[] { new TeamView(Team.Blue, sight, new UnitAttacks()), new TeamView(Team.Red, sight, new UnitAttacks()) };
            var place = new Vec2(-4_123, 26_000);
            foreach (bool isNear in new[] { false, true })
            {
                world.Heroes[0].Abilities[3] = new AbilityState(1, 0, 0);
                world.Heroes[3].Position = isNear ? new Vec2(3_000, 26_000) : new Vec2(10_000, 26_000);
                int start = world.Tick, hidden = 0;
                for (int i = 0; i < 100; i++)
                {
                    var orders = i == 0 ? new[] { new StampedCommand(start, new Command(0, start + 1, 0, Verb.CastR, EntityIds.None, place.X + 9_000, 0)) } : Array.Empty<StampedCommand>();
                    var alive = world.Heroes.Select(h => h.IsAlive).ToArray();
                    simulation.Step(orders);
                    foreach (var view in views) view.Look(world, alive);
                    var blue = views[0].Show(world, 1, 0, false);
                    var red = views[1].Show(world, 4, 0, false);
                    Assert.Equal(i < 91 ? 1 : 0, blue.Ramparts.Count);
                    Assert.Equal(isNear && i < 91 ? 1 : 0, red.Ramparts.Count);
                    if (!isNear) Assert.False(HasBytes(BytesOf(red), place));
                    // He stands 6 m from it on the one side and Braum 5 m on the other. While it is up neither sees the other one.
                    if (isNear && red.Find(1) == null) hidden++;
                }
                Assert.Equal(isNear ? 74 : 100, isNear ? hidden : 100);
            }
        }

        /// <summary>
        /// What is drawn on the ground is shown to its own team, to whoever sees a part of it, and always to who stands in it. It never says who drew it or where she is.
        /// </summary>
        [Fact]
        public void An_area_is_shown_to_who_sees_it_or_stands_in_it()
        {
            foreach (var (redAt, isShown) in new[] { (new Vec2(16_000, 26_000), false), (new Vec2(6_000, 26_000), true), (new Vec2(-2_000, 26_000), true) })
            {
                var world = World(SableKit.Practice);
                (world.Heroes[0].Position, world.Heroes[3].Position) = (new Vec2(-9_000, 26_000), redAt);
                var simulation = new Simulation(world, MatchMaps.Crossroads.Map);
                var views = new[] { new TeamView(Team.Blue, MatchMaps.Crossroads.Map.Sight, new UnitAttacks()), new TeamView(Team.Red, MatchMaps.Crossroads.Map.Sight, new UnitAttacks()) };
                for (int i = 0; i < 40; i++)
                {
                    simulation.Step(i == 0 ? new[] { new StampedCommand(0, new Command(0, 1, 0, Verb.CastR, EntityIds.None, 7_000, 0)) } : Array.Empty<StampedCommand>());
                    foreach (var view in views) view.Look(world, world.Heroes.Select(h => h.IsAlive).ToArray());
                    var blue = views[0].Show(world, 1, 0, false);
                    var red = views[1].Show(world, 4, 0, false);
                    Assert.Equal(i < 27 ? 1 : 0, blue.Areas.Count);
                    Assert.Equal(isShown && i < 27 ? 1 : 0, red.Areas.Count);
                    if (red.Areas.Count > 0) Assert.Equal((new Vec2(-2_000, 26_000), 0, 27, 28), (red.Areas[0].Place, red.Areas[0].StartTick, red.Areas[0].FirstTick, red.Areas[0].EndTick));
                    if (!isShown) Assert.False(HasBytes(BytesOf(red), new Vec2(-2_000, 26_000)));
                }
            }

            // In the forest nobody sees far. He stands in it with trees between him and its middle and edges, and still knows.
            var sight = new SightMap(new[] { new MapRect(new Vec2(-1_000, -30_000), new Vec2(0, 30_000)), new MapRect(new Vec2(700, -30_000), new Vec2(800, 30_000)) }, Array.Empty<MapRect>());
            var walled = World(SableKit.Practice);
            foreach (var hero in walled.Heroes) hero.Position = new Vec2(-30_000 + 1_000 * hero.Seat, -20_000);
            walled.Heroes[3].Position = new Vec2(500, 0);
            var field = new AreaDef(0, 5, 1, 0, 0, 3_000, 9_000, 10);
            foreach (var (place, isIn) in new[] { (new Vec2(-2_000, 0), true), (new Vec2(-4_000, 0), false) })
            {
                walled.SetGroundAreas(new[] { new GroundArea(Team.Blue, 1, 0, field, place, Direction.From(new Vec2(1, 0)), 0) });
                Assert.Equal(isIn, TeamSight.Sees(walled, sight, Team.Red, walled.GroundAreas[0]));
                Assert.True(TeamSight.Sees(walled, sight, Team.Blue, walled.GroundAreas[0])); // nobody of hers sees the place, but it is hers
            }
        }

        /// <summary>Who falls on this tick still sees all of it, a wall too, but not what stands behind that wall. On the next tick he sees nothing.</summary>
        /// <summary>The strip of an afterimage, from the press until it strikes, for the team that made it and for whoever sees an end or the middle of it, and for nobody else.</summary>
        [Fact]
        public void A_strip_is_shown_to_who_sees_it()
        {
            foreach (bool isNear in new[] { false, true })
            {
                var world = World(VexKit.Practice);
                // Who made it knows of it wherever he is by now, here at his fountain. The other one sees its nearer end or nothing.
                if (isNear) world.Heroes[0].Position = new Vec2(-9_000, 26_000);
                world.Heroes[3].Position = isNear ? new Vec2(6_000, 26_000) : new Vec2(10_000, 26_000);
                Vec2 from = new Vec2(-8_517, 26_000), to = new Vec2(-4_123, 26_000);
                var sight = MatchMaps.Crossroads.Map.Sight;
                var simulation = new Simulation(world, MatchMaps.Crossroads.Map);
                var views = new[] { new TeamView(Team.Blue, sight, new UnitAttacks()), new TeamView(Team.Red, sight, new UnitAttacks()) };
                world.Heroes[0].Trail = new LeapTrail(4, from, to, to, 100);
                for (int i = 0; i < 25; i++)
                {
                    var orders = i == 0 ? new[] { new StampedCommand(0, new Command(0, 1, 0, Verb.CastR, EntityIds.None, 1_000, 0)) } : Array.Empty<StampedCommand>();
                    var alive = world.Heroes.Select(h => h.IsAlive).ToArray();
                    simulation.Step(orders);
                    foreach (var view in views) view.Look(world, alive);
                    SnapshotMessage blue = views[0].Show(world, 1, 0, false), red = views[1].Show(world, 4, 0, false);
                    Assert.Equal(i < 17 ? 1 : 0, blue.Strips.Count);
                    Assert.Equal(isNear && i < 17 ? 1 : 0, red.Strips.Count);
                    if (i < 17) Assert.Equal(new StripSnapshot(Team.Blue, from, to, 1_500, 17), blue.Strips[0]);
                    if (!isNear) Assert.False(HasBytes(BytesOf(red), to));
                }
            }
        }

        /// <summary>Longer than any leap, so that somebody can stand in the middle and see neither end.</summary>
        [Fact]
        public void The_middle_of_a_strip_is_enough()
        {
            var world = World(VexKit.Practice);
            world.Heroes[3].Position = new Vec2(-4_000, 26_000);
            world.Heroes[0].Trail = new LeapTrail(4, new Vec2(-17_000, 26_000), new Vec2(9_000, 26_000), default, 100);
            var simulation = new Simulation(world, MatchMaps.Crossroads.Map);
            var red = new TeamView(Team.Red, MatchMaps.Crossroads.Map.Sight, new UnitAttacks());
            var alive = world.Heroes.Select(h => h.IsAlive).ToArray();
            simulation.Step(new[] { new StampedCommand(0, new Command(0, 1, 0, Verb.CastR, EntityIds.None, 1_000, 0)) });
            red.Look(world, alive);
            Assert.Single(red.Show(world, 4, 0, false).Strips);
        }

        /// <summary>Whom Vex has marked hears whoever sees the marked one, and nobody else. If Vex himself is out of sight, he has no name in it.</summary>
        [Theory]
        [InlineData(5_000, 5_000, true, true)]
        [InlineData(5_000, 40_000, true, false)]
        [InlineData(40_000, 5_000, false, false)]
        public void A_mark_is_told_to_who_sees_it(int toTarget, int toSource, bool isTold, bool isNamed)
        {
            // Everyone sees his own friends. So that the marked one can be out of sight of those who are told, seat 1 is marked here and red looks on.
            var world = World(VexKit.Practice);
            world.Heroes[3].Position = new Vec2(0, 26_000);
            world.Heroes[1].Position = new Vec2(-toTarget, 26_000);
            world.Heroes[0].Position = new Vec2(-toSource, 25_000);
            var red = new TeamView(Team.Red, MatchMaps.Crossroads.Map.Sight, new UnitAttacks());
            red.Look(world, world.Heroes.Select(h => h.IsAlive).ToArray());
            var tick = new TickData();
            tick.AddEvent(world, SimEventKind.Marked, 77, 1, 2, 120);
            var told = red.Tell(tick.Events.Single());
            Assert.Equal(isTold, told != null);
            if (told == null) return;
            Assert.Equal((SimEventKind.Marked, isNamed ? 1 : EntityIds.None, 2, 120), (told.Kind, told.SourceId, told.TargetId, told.Amount));
        }

        /// <summary>Who falls on this tick still sees all of it, a wall too, but not what stands behind that wall. On the next tick he sees nothing.</summary>
        [Fact]
        public void The_dead_see_a_rampart_and_not_through_it()
        {
            var sight = MatchMaps.Crossroads.Map.Sight;
            foreach (bool isWalled in new[] { false, true })
            {
                var world = World(BraumKit.Practice);
                (world.Heroes[0].Position, world.Heroes[3].Position) = (new Vec2(-9_000, 26_000), new Vec2(-2_000, 26_000));
                world.Tick = 10;
                if (isWalled) world.SetRamparts(new[] { new Rampart(Team.Red, 4, 9, new Vec2(-5_000, 26_000), Direction.From(new Vec2(-1, 0)), 5_000, 500, 0, 70) });
                var view = new TeamView(Team.Blue, sight, new UnitAttacks());
                world.Heroes[0].Hp = 0;
                var alive = Enumerable.Repeat(true, WorldState.SeatCount).ToArray();
                view.Look(world, alive);
                var last = view.Show(world, 0, 0, false);
                Assert.Equal((isWalled ? 1 : 0, !isWalled), (last.Ramparts.Count, last.Find(4) != null));

                alive[0] = false;
                view.Look(world, alive);
                var next = view.Show(world, 0, 0, false);
                Assert.Equal((0, false), (next.Ramparts.Count, next.Find(4) != null));
            }
        }

        private static byte[] BytesOf(Message message)
        {
            var buffer = new byte[MessageCodec.MaxMessageBytes];
            Assert.Equal(MessageRefusal.None, MessageCodec.Encode(message, buffer, out int length));
            return buffer.AsSpan(0, length).ToArray();
        }

        /// <summary>The real rules, and it notes the truth of every tick for the test. The host shows it to nobody.</summary>
        private sealed class Witness : ICombatStage
        {
            private readonly CombatStage _real = new();
            private readonly int[] _revealedUntil = new int[WorldState.SeatCount];
            private bool[] _alive = Array.Empty<bool>();
            private Vec2[] _starts = Array.Empty<Vec2>();
            private ActiveCast?[] _casts = Array.Empty<ActiveCast?>();

            /// <summary>By tick.</summary>
            public List<Moment> Moments { get; } = new();

            public void UpdateAttacks(WorldState world, TickData tick)
            {
                _real.UpdateAttacks(world, tick);
                _alive = world.Heroes.Select(h => h.IsAlive).ToArray();
                _starts = world.Heroes.Select(h => h.Position).ToArray();
                _casts = world.Heroes.Select(h => h.Cast).ToArray();
            }

            public void ReleaseAttacks(WorldState world, TickData tick) => _real.ReleaseAttacks(world, tick);

            private static bool IsHit(StrikeDef? some, int age) => some is StrikeDef strikes && Enumerable.Range(0, strikes.Count).Any(i => strikes.FirstTick + i * strikes.EveryTicks == age);

            public void ResolveHits(WorldState world, TickData tick)
            {
                _real.ResolveHits(world, tick);
                foreach (var e in tick.Events)
                    if (e.Kind is SimEventKind.AttackStarted or SimEventKind.CastStarted && CrossroadsMap.Brush.Any(b => b.Contains(_starts[e.SourceId - 1])))
                        _revealedUntil[e.SourceId - 1] = world.Tick + 45;
                // Whoever is shown and still in brush does not hide again by staying (T-096).
                foreach (var hero in world.Heroes)
                    if (_alive[hero.Seat] && world.Tick < _revealedUntil[hero.Seat] && CrossroadsMap.Brush.Any(b => b.Contains(hero.Position))) _revealedUntil[hero.Seat] = world.Tick + 45;
                // Ruling R39: every hit of a cast and every shot that leaves shows him too, from where he stands by then.
                foreach (var hero in world.Heroes)
                {
                    if (_casts[hero.Seat] is not ActiveCast cast || !CrossroadsMap.Brush.Any(b => b.Contains(hero.Position))) continue;
                    var ability = hero.Def.Ability(cast.Slot)!;
                    int age = world.Tick - cast.StartTick;
                    if (IsHit(ability.Strikes, age) || IsHit(ability.Finisher, age) || ability.Shot?.ReleaseTick == age) _revealedUntil[hero.Seat] = world.Tick + 45;
                }
                bool[] SeenBy(Team team) => world.Heroes.Select(target => target.Team == team || world.Heroes.Any(viewer =>
                    viewer.Team == team && _alive[viewer.Seat] && Sees(viewer.Position, target.Position, world.Tick < _revealedUntil[target.Seat]))).ToArray();
                Assert.Equal(Moments.Count, world.Tick);
                Moments.Add(new Moment(world.Heroes.Select(h => h.Position).ToArray(), SeenBy(Team.Blue), SeenBy(Team.Red), tick.Events.ToArray()));
            }
        }

        /// <summary>He hides while a cast is kept, which turns the attack into a walk. The answer still names the player's own third order.</summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void A_refused_kept_cast_keeps_its_own_number(bool hides)
        {
            var world = World(JinwooKit.Practice);
            var rig = new HostRig(new MatchSettings { MatchId = 7, StartPlayers = 2 }, new Simulation(world, MatchMaps.Crossroads.Map));
            world.Heroes[0].Position = new Vec2(-40_000, 0);
            world.Heroes[3].Position = new Vec2(-31_000, 0);
            var blue = rig.Seated(0, acknowledges: true);
            rig.Seat(3);
            blue.Order(1, Verb.AttackTarget, target: 4);
            rig.Run(400);
            blue.Order(2, Verb.CastE, x: 1);
            rig.Run(200);
            blue.Order(3, Verb.CastE, x: 1);
            for (int i = 0; i < 100 && world.Heroes[0].BufferedCast == null; i++) rig.Run(5);
            Assert.NotNull(world.Heroes[0].BufferedCast);
            if (hides) world.Heroes[3].Position = new Vec2(60_000, 5_000);
            world.Heroes[0].Statuses = new[] { new Status(StatusKind.Stun, 4, 0, world.Tick + 10) };
            rig.Run(1_000);
            var refused = Assert.Single(blue.Received.OfType<OrderRefusedMessage>());
            Assert.Equal((3, OrderRefusal.Disabled), (refused.Sequence, refused.Reason));
        }

        [Fact]
        public void Hidden_heroes_are_not_sent()
        {
            // Match after match, all of them checked, until everything has really come up. Otherwise this would prove nothing.
            int hidden = 0, withheld = 0, nameless = 0, gone = 0, deltas = 0;
            for (ulong seed = 36; !(hidden > 10_000 && withheld > 200 && nameless > 10 && gone > 1_000 && deltas > 5_000); seed++)
            {
                Assert.True(seed < 46, $"After ten matches: hidden {hidden}, withheld {withheld}, nameless {nameless}, gone {gone}, deltas {deltas}");
                CheckWhatIsSent(seed, ref hidden, ref withheld, ref nameless, ref gone, ref deltas);
            }
        }

        private static void CheckWhatIsSent(ulong seed, ref int hidden, ref int withheld, ref int nameless, ref int gone, ref int deltas)
        {
            const int ticks = 20_000; // Long, because since R39 an unseen attacker is rare.
            var world = World(Tough());
            var witness = new Witness();
            var rig = new HostRig(Settings(6), new Simulation(world, new CommandIntake(), new MovementStage(), witness, MatchMaps.Crossroads.Map));
            for (int seat = 0; seat < 6; seat++) world.Heroes[seat].Position = Places[seat];
            var random = new RandomStream(seed, "visibility");
            var clients = Enumerable.Range(0, 6).Select(seat => rig.Seated(seat, acknowledges: seat % 3 != 0)).ToList();
            for (int seat = 0; seat < 6; seat++)
            {
                int me = seat, sequence = 0, next = 0;
                // These players know everything, as the server does, and try to use it: they attack and kick whoever is hidden.
                clients[seat].EachUpdate = c =>
                {
                    if (world.Tick < next) return;
                    next = world.Tick + 1 + random.Next(60);
                    int foe = random.Next(3) + (me < 3 ? 3 : 0);
                    Vec2 way = world.Heroes[foe].Position - world.Heroes[me].Position;
                    Vec2 place = Places[random.Next(Places.Length)] + new Vec2(random.Next(3_000) - 1_500, random.Next(3_000) - 1_500);
                    sequence++;
                    switch (random.Next(10))
                    {
                        case 0: case 1: case 2: case 8: case 9: c.Order(sequence, Verb.Move, x: place.X, y: place.Y); break;
                        case 3: case 4: c.Order(sequence, Verb.AttackTarget, target: 1 + foe); break;
                        case 5: c.Order(sequence, Verb.CastR, x: way.X, y: way.Y); break;
                        default: c.Order(sequence, Verb.CastQ + random.Next(3), x: way.X, y: way.Y); break;
                    }
                };
            }
            while (world.Tick < ticks)
            {
                // A match that has ended would never get there.
                Assert.True(rig.Host.State == HostState.Playing, string.Join("\n", rig.Log));
                rig.Run(1000);
            }
            foreach (var client in clients) client.EachUpdate = null;
            rig.Run(100);

            for (int seat = 0; seat < 6; seat++)
            {
                var client = clients[seat];
                Team team = TeamOf(seat);
                Assert.False(client.IsClosed);

                // By tick: where this team last saw each of the others. That it may know, and its own heroes walk there.
                var lastSeen = new List<Vec2?[]>();
                foreach (var now in witness.Moments)
                    lastSeen.Add(now.SeenBy(team).Select((isSeen, other) => isSeen ? now.Positions[other] : lastSeen.Count == 0 ? (Vec2?)null : lastSeen[^1][other]).ToArray());

                var fulls = new Dictionary<int, SnapshotMessage>();
                Assert.Equal(client.Received.Count, client.Packets.Count);
                foreach (var (message, packet) in client.Received.Zip(client.Packets))
                {
                    if (message is SnapshotMessage { IsFull: true } full) fulls[full.Tick] = full;
                    int? tick = message is SnapshotMessage s ? s.Tick - 1 : (message as CombatEventMessage)?.Tick;
                    if (tick is not >= 0) continue;
                    var now = witness.Moments[tick.Value];
                    for (int other = 0; other < 6; other++)
                    {
                        if (now.SeenBy(team)[other] || now.Positions[other] == lastSeen[tick.Value][other]) continue;
                        hidden++;
                        // The bytes themselves, whatever the message says they mean.
                        Assert.False(HasBytes(packet, now.Positions[other]), $"tick {tick}: seat {seat} was sent the place of seat {other}");
                    }
                    if (message is not SnapshotMessage snapshot) continue;

                    if (!snapshot.IsFull) deltas++;
                    gone += snapshot.Gone.Count;
                    var view = snapshot.IsFull ? snapshot : snapshot.ApplyTo(fulls[snapshot.BaseTick]);
                    Assert.Equal(Enumerable.Range(1, 6).Where(id => now.Knows(team, id)), view.Heroes.Select(h => h.EntityId));
                    foreach (var hero in view.Heroes)
                    {
                        Assert.Equal(now.Positions[hero.EntityId - 1], hero.Position);
                        if (hero.Windup is not WindupSnapshot windup) continue;
                        Assert.True(windup.TargetId == EntityIds.None || now.Knows(team, windup.TargetId));
                    }
                    Assert.True(view.Own!.OrderTargetId == EntityIds.None || now.Knows(team, view.Own.OrderTargetId));
                }

                // The events, one by one: those he may know, all of them, in order, and nothing in between that he could count.
                var told = new Queue<CombatEventMessage>(client.Received.OfType<CombatEventMessage>());
                var casts = new Dictionary<(int, bool), int>();
                int number = 0;
                // Seats 1 to 5 sat down before the match began too, so everybody has heard everything.
                foreach (var now in witness.Moments)
                {
                    foreach (var e in now.Events)
                    {
                        bool seesSource = now.Knows(team, e.SourceId), seesTarget = now.Knows(team, e.TargetId);
                        bool isAttack = e.Kind is SimEventKind.AttackStarted or SimEventKind.AttackCancelled;
                        bool isCast = e.Kind is SimEventKind.CastStarted or SimEventKind.CastReleased or SimEventKind.CastCancelled;
                        bool isKnown = isAttack || isCast ? seesSource : e.Kind == SimEventKind.Miss ? seesSource && seesTarget : seesTarget;
                        if (!isKnown)
                        {
                            withheld++;
                            continue;
                        }
                        var heard = told.Dequeue();
                        if (!seesSource) nameless++;
                        Assert.Equal((e.Tick, ++number, seesSource ? e.SourceId : 0, seesTarget ? e.TargetId : 0, e.Kind, e.Amount, e.Flags),
                            (heard.Tick, heard.Number, heard.SourceId, heard.TargetId, heard.Kind, heard.Amount, heard.Flags));
                        // The same cast has the same number, and the match's own number is nowhere.
                        if (!casts.TryGetValue((e.CastId, seesSource), out int name)) casts.Add((e.CastId, seesSource), name = heard.CastId);
                        Assert.Equal(name, heard.CastId);
                    }
                }
                Assert.Empty(told);
                Assert.Equal(casts.Count, casts.Values.Distinct().Count());
            }
        }

        /// <summary>
        /// The strongest form: whatever a hidden enemy does, not one byte is different. So nothing gives him away, not a number
        /// that jumps, not an answer to an order, and not the length of a message.
        /// </summary>
        [Fact]
        public void A_hidden_hero_changes_no_byte()
        {
            byte[][] Play(bool isBusy, out int busyEvents)
            {
                var world = World(JinwooKit.Practice);
                var rig = new HostRig(Settings(6), new Simulation(world, MatchMaps.Crossroads.Map));
                var clients = Enumerable.Range(0, 6).Select(seat => rig.Seated(seat, acknowledges: true)).ToList();
                for (int turn = 1; turn <= 60; turn++)
                {
                    var verb = (Verb)(1 + turn % 8);
                    // Blue also tries to attack someone it does not see, in the order of the entity ids.
                    clients[0].Order(turn, verb, target: verb == Verb.AttackTarget ? 4 + turn / 8 % 3 : 0, x: -60_000 + 300 * turn, y: 9_000);
                    clients[1].Order(turn, Verb.Move, x: -50_000, y: turn * 100);
                    if (isBusy)
                    {
                        clients[3].Order(turn, verb, target: verb == Verb.AttackTarget ? 1 + turn / 8 % 3 : 0, x: 60_000 - 300 * turn, y: 9_000);
                        clients[4].Order(turn, Verb.CastQ + turn % 4, x: -1, y: turn);
                    }
                    rig.Run(200);
                    if (isBusy) world.Heroes[5].Hp = turn % 2 * 700;
                }
                busyEvents = clients[3].Received.OfType<CombatEventMessage>().Count();
                return clients.Take(3).SelectMany(c => c.Packets).ToArray();
            }

            var quiet = Play(false, out int none);
            var busy = Play(true, out int some);
            Assert.Equal(0, none);
            Assert.True(some > 30, $"{some}");
            Assert.True(quiet.Length > 3 * 150, $"{quiet.Length}");
            Assert.Equal(quiet.Select(Convert.ToHexString), busy.Select(Convert.ToHexString));
        }

        /// <summary>
        /// The player's own hero must not lead him to an enemy who got away: it goes where he was last seen, and stays there
        /// (SPEC section 04). Otherwise a hacked game would only have to watch where its own hero walks.
        /// </summary>
        [Theory]
        [InlineData(null)]        // it was still on its way to him
        [InlineData(Verb.CastE)]  // a second dash is kept for later when he disappears
        [InlineData(Verb.CastQ)]  // locked in a cast when he disappears
        public void A_chase_ends_where_the_enemy_was_last_seen(Verb? pressed)
        {
            (string[] Packets, Vec2 End) Play(Vec2 hidingPlace)
            {
                var world = World(JinwooKit.Practice);
                var rig = new HostRig(Settings(2), new Simulation(world, MatchMaps.Crossroads.Map));
                world.Heroes[0].Position = new Vec2(-40_000, 0);
                world.Heroes[3].Position = new Vec2(-31_000, 0);
                var blue = rig.Seated(0, acknowledges: true);
                rig.Seat(3);
                blue.Order(1, Verb.AttackTarget, target: 4);
                rig.Run(400);
                Assert.Equal((OrderKind.Attack, 4), (world.Heroes[0].Order, world.Heroes[0].OrderTargetId));
                if (pressed is Verb verb)
                {
                    blue.Order(2, verb, x: 1);
                    rig.Run(200);
                    if (verb == Verb.CastE) blue.Order(3, verb, x: 1);
                    for (int i = 0; i < 100 && verb == Verb.CastE && world.Heroes[0].BufferedCast == null; i++) rig.Run(5);
                    Assert.Equal(verb == Verb.CastE, world.Heroes[0].BufferedCast != null);
                }
                Assert.NotNull(blue.Views[^1].Find(4));
                Vec2 lastSeen = world.Heroes[3].Position;
                world.Heroes[3].Position = hidingPlace;
                rig.Run(4000);
                Assert.Equal((OrderKind.None, lastSeen), (world.Heroes[0].Order, world.Heroes[0].Position));
                // The player's own numbers do not show that his order has changed.
                Assert.Equal(pressed == null ? 1 : pressed == Verb.CastE ? 3 : 2, blue.Snapshots.Last().LastSequence);
                if (pressed == Verb.CastE) Assert.Equal(2, blue.Received.OfType<CombatEventMessage>().Count(e => e.Kind == SimEventKind.CastStarted));
                Assert.Empty(blue.Received.OfType<OrderRefusedMessage>());
                blue.Order(4, Verb.Hold);
                rig.Run(200);
                Assert.Equal((OrderKind.Hold, 4), (world.Heroes[0].Order, blue.Snapshots.Last().LastSequence));
                return (blue.Packets.Select(Convert.ToHexString).ToArray(), world.Heroes[0].Position);
            }

            var north = Play(new Vec2(60_000, 5_000));
            var south = Play(new Vec2(0, -26_000));
            Assert.Equal(north.End, south.End);
            Assert.Equal(north.Packets, south.Packets);
        }

        /// <summary>A guard ends a basic that is winding up. The hero must not turn or walk after a hidden target on that tick.</summary>
        [Fact]
        public void A_guard_does_not_give_the_target_away()
        {
            string[] Play(Vec2 hidingPlace)
            {
                var world = World(JinwooKit.Practice);
                var rig = new HostRig(Settings(2), new Simulation(world, MatchMaps.Crossroads.Map));
                world.Heroes[0].Position = new Vec2(-40_000, 0);
                world.Heroes[3].Position = new Vec2(-38_500, 0);
                var blue = rig.Seat(0);
                rig.Seat(3);
                blue.Order(1, Verb.AttackTarget, target: 4);
                for (int i = 0; i < 100 && world.Heroes[0].Windup == null; i++) rig.Run(5);
                Assert.NotNull(world.Heroes[0].Windup);
                world.Heroes[3].Position = hidingPlace;
                // The first one is refused by the rules and changes no order.
                blue.Order(2, Verb.Move, x: Crossroads.HalfWidthMm + 1);
                blue.Order(3, Verb.CastW, y: 1);
                rig.Run(1000);
                Assert.Contains(blue.Received.OfType<CombatEventMessage>(), e => e is { Kind: SimEventKind.CastStarted, Amount: (int)AbilitySlot.W });
                Assert.Contains(blue.Received.OfType<CombatEventMessage>(), e => e is { Kind: SimEventKind.AttackCancelled, SourceId: 1, TargetId: EntityIds.None });
                return blue.Packets.Select(Convert.ToHexString).ToArray();
            }
            Assert.Equal(Play(new Vec2(60_000, 5_000)), Play(new Vec2(0, -26_000)));
        }

        /// <summary>
        /// Whether a hidden enemy still lives is nobody's business either. A swing at him goes on when he gets out of sight (ruling R34),
        /// also when he dies out there, or the player would see that it was cut short.
        /// </summary>
        [Fact]
        public void A_swing_does_not_tell_that_a_hidden_enemy_died()
        {
            string[] Play(int hp)
            {
                var world = World(JinwooKit.Practice);
                var rig = new HostRig(Settings(3), new Simulation(world, MatchMaps.Crossroads.Map));
                world.Heroes[0].Position = new Vec2(-40_000, 0);
                world.Heroes[3].Position = new Vec2(-38_500, 0);
                var blue = rig.Seat(0);
                rig.Seat(3);
                rig.Seat(4); // keeps red in the match
                blue.Order(1, Verb.AttackTarget, target: 4);
                for (int i = 0; i < 100 && world.Heroes[0].Windup == null; i++) rig.Run(5);
                int start = world.Heroes[0].Windup!.Value.StartTick;
                world.Heroes[3].Position = new Vec2(60_000, 5_000);
                world.Heroes[3].Hp = hp;
                rig.Run(1000);
                Assert.Equal(HostState.Playing, rig.Host.State);
                // It ran to its end, and he is not told how it ended.
                Assert.Equal(start + JinwooKit.Practice.Basic.PeriodTicks, world.Heroes[0].AttackReadyTick);
                var told = Assert.Single(blue.Received.OfType<CombatEventMessage>());
                Assert.Equal((SimEventKind.AttackStarted, 1), (told.Kind, told.SourceId));
                return blue.Packets.Select(Convert.ToHexString).ToArray();
            }
            Assert.Equal(Play(JinwooKit.Practice.MaxHp), Play(0));
        }

        /// <summary>
        /// Between losing him and finding him again the player's own hero knows whom it is after. The player is not told: he gets a walk to a
        /// place that he saw himself.
        /// </summary>
        [Fact]
        public void A_chase_that_waits_does_not_say_for_whom()
        {
            var world = World(JinwooKit.Practice);
            var rig = new HostRig(Settings(2), new Simulation(world, MatchMaps.Crossroads.Map));
            world.Heroes[0].Position = new Vec2(-40_000, 0);
            world.Heroes[3].Position = new Vec2(-31_000, 0);
            var blue = rig.Seated(0, acknowledges: true);
            rig.Seat(3);
            blue.Order(1, Verb.AttackTarget, target: 4);
            rig.Run(400);
            Vec2 lastSeen = world.Heroes[3].Position;
            Assert.Equal((OrderKind.Attack, 4), (blue.Views[^1].Own!.Order, blue.Views[^1].Own!.OrderTargetId));
            int before = blue.Views.Count;
            world.Heroes[3].Position = new Vec2(60_000, 5_000);
            rig.Run(500);
            var waiting = blue.Views.Skip(before).ToList();
            Assert.InRange(waiting.Count, 7, 8);
            Assert.All(waiting, v => Assert.Equal((OrderKind.Move, 0, (Vec2?)lastSeen), (v.Own!.Order, v.Own.OrderTargetId, v.Own.MoveGoal)));
            Assert.Equal(4, world.Heroes[0].LostTargetId);
            // He shows himself again in time.
            world.Heroes[3].Position = new Vec2(-31_000, 3_000);
            rig.Run(200);
            Assert.Equal((OrderKind.Attack, 4), (blue.Views[^1].Own!.Order, blue.Views[^1].Own!.OrderTargetId));
            Assert.Equal(1, blue.Snapshots.Last().LastSequence);
        }

        /// <summary>The rules take only so many orders a second from a seat. Someone who uses them all up does not chase any longer for it.</summary>
        [Fact]
        public void A_flood_of_orders_does_not_prolong_a_chase()
        {
            var world = World(JinwooKit.Hero); // no Dragon Kick yet, so pressing it does nothing but count
            var rig = new HostRig(Settings(2), new Simulation(world, MatchMaps.Crossroads.Map));
            world.Heroes[0].Position = new Vec2(-40_000, 0);
            world.Heroes[3].Position = new Vec2(-31_000, 0);
            var blue = rig.Seat(0);
            rig.Seat(3);
            int sequence = 0;
            blue.Order(++sequence, Verb.AttackTarget, target: 4);
            void Flood(int turns)
            {
                for (int turn = 0; turn < turns; turn++)
                {
                    for (int i = 0; i < 8; i++) blue.Order(++sequence, Verb.CastR, x: 1);
                    rig.Run(35);
                }
            }
            Flood(20);
            Assert.Contains(blue.Received.OfType<OrderRefusedMessage>(), r => r.Reason == OrderRefusal.TooMany);
            Assert.Equal((OrderKind.Attack, 4), (world.Heroes[0].Order, world.Heroes[0].OrderTargetId));
            Vec2 lastSeen = world.Heroes[3].Position;
            world.Heroes[3].Position = new Vec2(-31_000, -13_000);
            Flood(40);
            rig.Run(2000);
            Assert.False(blue.IsClosed);
            Assert.Equal((OrderKind.None, lastSeen), (world.Heroes[0].Order, world.Heroes[0].Position));
        }

        /// <summary>When the rules crash, the heroes have half moved, and the players still get a last snapshot of that.</summary>
        [Fact]
        public void A_crash_shows_nobody_who_is_hidden()
        {
            var hidingPlace = new Vec2(-21_021, 13_771);
            var world = World(JinwooKit.Practice);
            var crash = new CrashAfterAStep(60, w => w.Heroes[3].Position = hidingPlace);
            var rig = new HostRig(Settings(2), new Simulation(world, crash, new MovementStage(), new CombatStage(), MatchMaps.Crossroads.Map));
            world.Heroes[0].Position = new Vec2(-21_000, 16_000);
            world.Heroes[3].Position = new Vec2(-18_000, 17_000);
            var blue = rig.Seat(0);
            var red = rig.Seat(3);
            rig.Run(3000);
            Assert.Equal(FinishReason.ServerFault, blue.Finish!.Reason);
            Assert.Contains(blue.Views, s => s.Find(4) != null);
            Assert.Null(blue.Views[^1].Find(4));
            Assert.All(blue.Packets, p => Assert.False(HasBytes(p, hidingPlace)));
            Assert.Equal(hidingPlace, red.Views[^1].Find(4)!.Value.Position);
        }

        private sealed class CrashAfterAStep : ICommandIntake
        {
            private readonly CommandIntake _real = new();
            private readonly int _tick;
            private readonly Action<WorldState> _step;

            public CrashAfterAStep(int tick, Action<WorldState> step) => (_tick, _step) = (tick, step);

            public void Accept(WorldState world, IReadOnlyList<StampedCommand> arrived, TickData tick)
            {
                _real.Accept(world, arrived, tick);
                if (world.Tick != _tick) return;
                _step(world);
                throw new InvalidOperationException("planted");
            }
        }

        /// <summary>Whoever takes another seat gets the view of that seat, and nothing is left of the one before.</summary>
        [Fact]
        public void Another_seat_is_another_view()
        {
            var world = World(JinwooKit.Practice);
            var rig = new HostRig(Settings(2), new Simulation(world, MatchMaps.Crossroads.Map));
            rig.Seat(1);
            var blue = rig.Seated(0, acknowledges: true);
            rig.Run(3000);
            Assert.Contains(blue.Snapshots, s => !s.IsFull);
            Assert.All(blue.Views, s => Assert.Equal(new[] { 1, 2, 3 }, s.Heroes.Select(h => h.EntityId)));
            int known = blue.Snapshots.Last(s => s.IsFull).Tick;
            // A second seat on the same connection is refused.
            blue.Send(RawClient.JoinFor(3), ChannelLane.Reliable);
            rig.Run(200);
            Assert.True(blue.IsClosed);

            var red = rig.Seat(3);
            red.Send(new SnapshotAckMessage(known)); // it was sent to the other seat, so it counts for nothing here
            rig.Run(300);
            Assert.All(red.Snapshots, s => Assert.True(s.IsFull));
            Assert.All(red.Views, s => Assert.Equal(new[] { 4, 5, 6 }, s.Heroes.Select(h => h.EntityId)));
            for (int seat = 0; seat < 3; seat++) Assert.All(red.Packets, p => Assert.False(HasBytes(p, world.Heroes[seat].Position)));
        }

        [Fact]
        public void Own_state_only()
        {
            var world = World(JinwooKit.Practice);
            var rig = new HostRig(Settings(6), new Simulation(world, MatchMaps.Crossroads.Map));
            // All six within sight of each other, so nothing is left out only because it is far away.
            for (int seat = 0; seat < 6; seat++) world.Heroes[seat].Position = new Vec2(-5_000 + 2_000 * seat, 0);
            // Numbers that cannot be anything else: seat s has 5000000 + 1000 * s and what follows.
            for (int seat = 0; seat < 6; seat++)
            {
                var hero = world.Heroes[seat];
                int mark = 5_000_000 + 1_000 * seat;
                for (int slot = 0; slot < 4; slot++) hero.Abilities[slot] = new AbilityState(slot == 2 ? 1 : 0, mark + slot, mark + 10 + slot);
                hero.AttackReadyTick = mark + 20;
                hero.Shields = new[] { new Shield(mark + 30, mark + 31) };
                hero.Statuses = new[] { new Status(StatusKind.Slow, seat < 3 ? 4 : 1, 2_500, mark + 40) };
                hero.DamageBuff = new DamageBuff(mark + 50, mark + 51);
                hero.Guard = new GuardWindow(mark + 60, Direction.From(new Vec2(1, 0)));
            }
            var clients = Enumerable.Range(0, 6).Select(seat => rig.Seated(seat, acknowledges: seat % 2 == 0)).ToList();
            rig.Run(1000);

            var marks = new[] { 0, 1, 2, 3, 10, 11, 12, 13, 20, 30, 31, 40, 50, 51, 60 };
            for (int seat = 0; seat < 6; seat++)
            {
                var own = clients[seat].Snapshots.First().Own!;
                int mark = 5_000_000 + 1_000 * seat;
                Assert.Equal(Enumerable.Range(0, 4).Select(slot => (slot == 2 ? 1 : 0, mark + slot, mark + 10 + slot)), own.Abilities.Select(a => (a.Charges, a.NextChargeTick, a.NextCastTick)));
                Assert.Equal((mark + 20, mark + 60, mark + 50, mark + 51), (own.AttackReadyTick, own.GuardEndTick!.Value, own.DamageBuff!.Value.BonusBp, own.DamageBuff.Value.EndTick));
                Assert.Equal((mark + 30, mark + 31), own.Shields.Select(s => (s.Amount, s.EndTick)).Single());
                Assert.Equal((StatusKind.Slow, 2_500, mark + 40), own.Statuses.Select(s => (s.Kind, s.AmountBp, s.EndTick)).Single());
                Assert.All(clients[seat].Snapshots.Where(s => s.IsFull), s => Assert.Equal(6, s.Heroes.Count));

                for (int other = 0; other < 6; other++)
                {
                    foreach (int offset in marks)
                    {
                        bool isThere = clients[seat].Packets.Any(p => HasBytes(p, 5_000_000 + 1_000 * other + offset));
                        Assert.True(isThere == (seat == other), $"seat {seat} was {(isThere ? "" : "not ")}sent {offset} of seat {other}");
                    }
                }
            }

            // Straight from the buttons: his cooldown runs for him, and the others only see that he used it.
            for (int slot = 0; slot < 4; slot++) world.Heroes[3].Abilities[slot] = new AbilityState(1, 0, 0);
            world.Heroes[3].Position = new Vec2(-9_000, 0); // room to press E into nobody
            rig.Run(100);
            foreach (var client in clients) { client.Received.Clear(); client.Packets.Clear(); }
            clients[3].Order(1, Verb.CastQ, y: 1);
            rig.Run(2500);
            int back = world.Heroes[3].Abilities[0].NextChargeTick;
            Assert.Equal((0, back), clients[3].Snapshots.Where(s => s.Own != null).Select(s => (s.Own!.Abilities[0].Charges, s.Own.Abilities[0].NextChargeTick)).Last());
            Assert.Contains(clients[3].Snapshots, s => s.Own?.Cast is { Slot: AbilitySlot.Q });
            Assert.All(clients, c => Assert.Contains(c.Received.OfType<CombatEventMessage>(), e => e is { Kind: SimEventKind.CastStarted, SourceId: 4 }));
            foreach (int seat in new[] { 0, 1, 2, 4, 5 }) Assert.DoesNotContain(clients[seat].Packets, p => HasBytes(p, back));
        }

        [Fact]
        public void Rejoin_shows_only_what_is_visible()
        {
            var world = World(JinwooKit.Practice);
            var rig = new HostRig(Settings(3), new Simulation(world, MatchMaps.Crossroads.Map));
            world.Heroes[0].Position = new Vec2(-26_000, 13_250); // 6 m from the brush
            world.Heroes[3].Position = InBrush;
            world.Heroes[4].Position = new Vec2(-22_000, 16_000); // on the path, in plain sight
            var old = rig.Seated(0, acknowledges: true);
            var hiding = rig.Seat(3);
            rig.Seat(4);
            old.Order(1, Verb.CastW, x: -1);
            rig.Run(100);
            old.Order(2, Verb.CastE, x: -1);
            rig.Run(300);
            old.Channel.Close();
            rig.Run(100);
            // What happens while he is away.
            world.Heroes[0].Hp = 345;
            hiding.Order(1, Verb.Hold);
            rig.Run(300);

            var back = rig.Seated(0, acknowledges: true);
            rig.Run(3000);
            var first = back.Snapshots.First();
            Assert.True(first.IsFull);
            Assert.Equal(new[] { 1, 2, 3, 5 }, first.Heroes.Select(h => h.EntityId));
            Assert.Equal((345, 0), (first.Find(1)!.Value.Hp, first.LastSequence));
            // Reconnecting gives no cooldown back.
            var own = world.Heroes[0];
            Assert.Equal((0, 1), (own.Abilities[1].Charges, own.Abilities[2].Charges));
            Assert.Equal(own.Abilities.Select(a => (a.Charges, a.NextChargeTick, a.NextCastTick)), first.Own!.Abilities.Select(a => (a.Charges, a.NextChargeTick, a.NextCastTick)));
            Assert.Contains(back.Snapshots, s => !s.IsFull);
            Assert.All(back.Views, s => Assert.Null(s.Find(4)));
            Assert.All(back.Packets, p => Assert.False(HasBytes(p, world.Heroes[3].Position)));
            Assert.Empty(back.Received.OfType<CombatEventMessage>());

            // An attack from the brush gives him away as long as he stays there.
            back.Received.Clear();
            back.Packets.Clear();
            int before = back.Views.Count;
            Vec2 hidingPlace = world.Heroes[3].Position;
            hiding.Order(2, Verb.CastW, x: -1);
            rig.Run(3000);
            var seen = back.Views.Skip(before).Where(s => s.Find(4) != null).ToList();
            Assert.InRange(seen.Count, 42, 46); // all of the three seconds
            Assert.Equal(hidingPlace, seen[0].Find(4)!.Value.Position);
            Assert.NotNull(back.Views[^1].Find(4));
            // Outside for a second and a half, and nobody sees him come back.
            world.Heroes[3].Position = new Vec2(60_000, 5_000);
            rig.Run(1_700);
            world.Heroes[3].Position = InBrush;
            rig.Run(300);
            Assert.Null(back.Views[^1].Find(4));
            var cast = Assert.Single(back.Received.OfType<CombatEventMessage>());
            Assert.Equal((SimEventKind.CastStarted, 4), (cast.Kind, cast.SourceId));

            // A shot into the brush can hit him. Whoever fired it is not told (SPEC section 38).
            world.Heroes[0].Position = new Vec2(-26_000, 13_250);
            int hp = world.Heroes[3].Hp;
            Vec2 way = world.Heroes[3].Position - world.Heroes[0].Position;
            back.Order(1, Verb.CastR, x: way.X, y: way.Y);
            world.Heroes[4].Position = new Vec2(-27_000, 17_000); // out of the way
            rig.Run(1200);
            Assert.Equal(hp - 154, world.Heroes[3].Hp); // 200 against 30 magic resist
            Assert.Contains(hiding.Received.OfType<CombatEventMessage>(), e => e.Kind == SimEventKind.Damage && e.TargetId == 4);
            Assert.DoesNotContain(back.Received.OfType<CombatEventMessage>(), e => e.TargetId == 4);
            Assert.All(back.Views.TakeLast(5), s => Assert.Null(s.Find(4)));
        }
    }
}
