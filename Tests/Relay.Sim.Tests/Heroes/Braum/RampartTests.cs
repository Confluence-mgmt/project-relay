using Relay.Sim.Tests.Heroes.Jinwoo;
using Relay.Sim.Tests.Lanes;
using Relay.Sim.Tests.Loop;
using Relay.Sim.Tests.Movement;
using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Heroes.Braum
{
    /// <summary>
    /// SPEC sections 14 and 38: 0.55 s after the press a wall of 5 m by 0.5 m stands across the aim, within 6 m, for 2.5 s. It hurts enemies within 1 m of its line
    /// for 170, and whoever stands in it goes to the nearest clear side. The press is on tick 10 here, so it rises on 27 and is gone on 102.
    /// </summary>
    public class RampartTests
    {
        private const int Press = 10, Rise = 27, Falls = 102;

        private static readonly HeroDef Tough = new HeroDef(100_000, 5_500, 500, new BasicAttackDef(100, 2_000, 30, 6, 0));
        private static readonly HeroDef Archer = new HeroDef(100_000, 5_500, 500, new BasicAttackDef(100, 9_000, 30, 6, 20_000), q: KiteKit.Practice.Q);

        private static Vec2 At(int x, int y) => new Vec2(x, y);

        /// <summary>The hero stands at zero and raises it 4 m to the east, from north to south.</summary>
        private static PracticeMatch Match(params Vec2[] enemies) => Match(Tough, enemies);
        private static PracticeMatch Match(HeroDef enemy, params Vec2[] enemies) => new PracticeMatch(BraumKit.Practice, enemy, enemies).At(Press, Verb.CastR, 4_000);

        [Fact]
        public void Numbers_of_section_14()
        {
            AbilityDef r = BraumKit.Hero.R!;
            Assert.Equal((1_650, 22, 3, 1), (r.CooldownTicks, r.ControlTick, r.FromLevel, BraumKit.Practice.R!.FromLevel));
            var wall = r.Wall!.Value;
            Assert.Equal((17, 75, 5_000, 500, 6_000, 170, 1_000), (wall.RiseTick, wall.Ticks, wall.LengthMm, wall.WidthMm, wall.RangeMm, wall.Damage, wall.HurtsWithinMm));
        }

        [Fact]
        public void Stands_and_falls()
        {
            // The seam is there from the press on and stops nobody. Then the wall stands, and then nothing is left.
            var match = Match();
            Assert.Empty(match.Until(Press).World.Ramparts);
            var seam = Assert.Single(match.Until(Press + 1).World.Ramparts);
            Assert.Equal((At(4_000, 0), Direction.From(At(1, 0)), Rise, Falls, 1), (seam.Place, seam.Aim, seam.RiseTick, seam.EndTick, seam.OwnerId));
            Assert.False(seam.IsUp(Rise));
            Assert.True(seam.IsUp(Rise + 1));
            Assert.Equal(new[] { Rise }, match.Until(Falls - 1).TicksOf(SimEventKind.CastReleased));
            Assert.Single(match.World.Ramparts);
            Assert.Empty(match.Until(Falls).World.Ramparts);
            Assert.Equal((0, Press + 1_650), (match[AbilitySlot.R].Charges, match[AbilitySlot.R].NextChargeTick));

            // A straight shot of either team ends at it, and before and after it none does. He stands behind it with a friend.
            foreach (bool isFriend in new[] { false, true })
            {
                int Hurt(int tick)
                {
                    var arrow = new Simulation(1, new[] { BraumKit.Practice, Archer, Tough, Archer, Tough, Tough });
                    var heroes = arrow.World.Heroes;
                    (heroes[0].Position, heroes[1].Position, heroes[3].Position) = (At(0, 0), At(-1_500, 0), At(8_000, 0));
                    var (from, to) = isFriend ? (heroes[1], heroes[3]) : (heroes[3], heroes[0]);
                    int full = to.Hp, sequence = 0;
                    while (arrow.World.Tick < tick + 40)
                    {
                        var orders = new List<StampedCommand>();
                        if (arrow.World.Tick == Press) orders.Add(new StampedCommand(Press, new Command(0, ++sequence, 0, Verb.CastR, EntityIds.None, 4_000, 0)));
                        if (arrow.World.Tick == tick) orders.Add(new StampedCommand(tick, new Command(from.Seat, ++sequence, 0, Verb.CastQ, EntityIds.None, isFriend ? 1_000 : -1_000, 0)));
                        arrow.Step(orders);
                    }
                    return full - to.Hp;
                }
                int hurt = isFriend ? 145 : 107; // Braum has 35 armor
                Assert.Equal(hurt, Hurt(5));
                Assert.Equal(0, Hurt(Rise));
                Assert.Equal(0, Hurt(Falls - 20));
                Assert.Equal(hurt, Hurt(Falls));
            }

            // Both teams walk around it, and right through the place once it is gone.
            foreach (bool isFriend in new[] { false, true })
            {
                PracticeMatch Walker(int start)
                {
                    var walk = Match(At(9_000, 0));
                    int seat = isFriend ? 1 : 3;
                    walk.World.Heroes[seat].Position = At(8_000, 0);
                    return walk.At(start, Verb.Move, -9_000, 0, seat: seat).Until(start + 35);
                }
                Vec2 PlaceOf(PracticeMatch match) => match.World.Heroes[isFriend ? 1 : 3].Position;
                Vec2 straight = At(8_000 - (35 * (isFriend ? 5_000 : 5_500) + 15) / 30, 0); // to the nearest millimetre
                Assert.InRange(PlaceOf(Walker(Rise + 1)).X, straight.X + 200, 8_000);
                Assert.Equal(straight, PlaceOf(Walker(Falls)));
            }
        }

        [Fact]
        public void It_hurts_enemies_near_its_line_and_no_friends()
        {
            // By their middle: 1,000 mm from the line, 1,001, past its end within reach, and in the middle of it.
            var match = new PracticeMatch(BraumKit.Practice, Tough, At(5_000, 0), At(5_001, -1_500), At(4_000, 3_400));
            match.World.Heroes[1].Position = At(3_300, 500);
            match.At(Press, Verb.CastR, 4_000).Until(Rise + 2);
            Assert.Equal(new[] { (Rise, 170) }, match.LossesOf(match.World.Heroes[3]));
            Assert.Empty(match.LossesOf(match.World.Heroes[4]));
            Assert.Equal(new[] { (Rise, 170) }, match.LossesOf(match.World.Heroes[5]));
            Assert.Empty(match.LossesOf(match.World.Heroes[1]));

            // No guard stops it.
            var guarded = new PracticeMatch(BraumKit.Practice, JinwooKit.Practice, At(4_900, 0)).At(Press, Verb.CastR, 4_000).At(Press + 1, Verb.CastW, -1_000, seat: 3).Until(Rise + 1);
            Assert.Equal(new[] { (Rise, 131) }, guarded.LossesOf(guarded.Enemy)); // against 30 magic resist

            // Minions and camps too, and nobody's structures.
            var battle = new Combat.UnitBattle(hero: BraumKit.Practice).Place(0, 0, 0);
            int minion = battle.Minion(Team.Red, 4_500, 0), own = battle.Minion(Team.Blue, 4_500, 1_000);
            battle.Until(Press).Send(0, Verb.CastR, x: 4_000).Until(Rise + 1);
            Assert.Equal(new[] { minion }, battle.Events.Where(e => e.Kind == SimEventKind.Damage).Select(e => e.TargetId));
            Assert.DoesNotContain(battle.Events, e => e.TargetId == own);
        }

        [Fact]
        public void Whoever_stands_there_goes_to_the_nearest_side()
        {
            // 250 of the wall and 500 of the body. On its middle line he goes away from the one who raised it.
            foreach (var (x, y, toX, toY) in new[] { (4_100, 0, 4_752, 0), (3_900, 700, 3_248, 700), (4_000, 0, 4_752, 0), (4_700, -2_000, 4_752, -2_000), (4_000, 2_900, 4_000, 3_002) })
            {
                var match = Match(At(x, y)).Until(Rise + 1);
                Assert.Equal(At(toX, toY), match.Enemy.Position);
                match.World.Heroes[1].Position = At(-20_000, 0);
                Assert.Equal(At(toX, toY), match.Until(Falls + 1).Enemy.Position); // and nothing moves him again
            }

            // Between two friends of Braum there is no room on either side, and the ends are three metres away: to the nearer side all the same, and they make room.
            foreach (var (y, toX) in new[] { (0, 4_750), (1_000, 4_750) })
            {
                var held = Match(At(4_000, y));
                (held.World.Heroes[1].Position, held.World.Heroes[2].Position) = (At(2_950, y), At(5_050, y));
                held.Until(Rise + 1);
                Assert.InRange(held.Enemy.Position.X, toX, toX + 100);
                Assert.InRange(Math.Abs(held.Enemy.Position.Y - y), 0, 100);
                Assert.True((held.Enemy.Position - held.World.Heroes[2].Position).Length >= 1_000);
            }

            // Minions, a camp, and a minion that comes to the map while it stands.
            var battle = new Combat.UnitBattle(hero: BraumKit.Practice).Place(0, 0, 0);
            int early = battle.Minion(Team.Red, 4_100, 0), late = 0;
            battle.Send(0, Verb.CastR, x: 4_000).Until(Rise + 5);
            late = battle.Minion(Team.Blue, 3_900, 1_500);
            battle.Until(Rise + 6);
            Assert.Equal(At(4_602, 0), battle.World.Minions.Single(m => m.Id == early).Place);
            Assert.Equal(At(3_398, 1_500), battle.World.Minions.Single(m => m.Id == late).Place);

            var hunt = new Combat.UnitBattle(hero: BraumKit.Practice).Until(CampNumbers.FirstSpawnTick + 1);
            Assert.True(hunt.World.Camps[0].IsAlive);
            Vec2 home = hunt.World.Camps[0].Place;
            hunt.Place(0, home.X - 4_000, home.Y).Send(0, Verb.CastR, x: 4_100).Until(hunt.World.Tick + 20);
            Assert.Equal(home + At(-652, 0), hunt.World.Camps[0].Place);

            // A dash ends in it like with a push.
            var dash = Match(JinwooKit.Practice, At(4_000, -2_000)).At(Rise - 3, Verb.CastE, 0, 1_000, seat: 3).Until(Rise + 1);
            Assert.True(dash.Enemy.Cast!.Value.DashStopped);
        }

        [Fact]
        public void Where_he_points_and_at_most_six_metres_away()
        {
            foreach (var (aimX, aimY, x, y) in new[] { (3_000, 4_000, 3_000, 4_000), (0, 50_000, 0, 6_000), (-300, 0, -1_000, 0), (int.MaxValue, 0, 6_000, 0), (0, 0, 1_000, 0) })
            {
                var match = new PracticeMatch(BraumKit.Practice, Tough).At(Press, Verb.CastR, aimX, aimY).Until(Press + 1);
                Assert.Equal(At(x, y), Assert.Single(match.World.Ramparts).Place);
            }

            // At the edge of the map: nearer to him, and from the very edge not at all. No message could say where it is.
            foreach (var (from, place) in new[] { (Crossroads.HalfWidthMm - 3_000, Crossroads.HalfWidthMm), (Crossroads.HalfWidthMm, 0) })
            {
                var match = new PracticeMatch(BraumKit.Practice, Tough, At(from - 9_000, 0));
                match.Hero.Position = At(from, 0);
                match.At(Press, Verb.CastR, 9_000).Until(Press + 1);
                Assert.Equal(place > 0 ? new[] { At(place, 0) } : new Vec2[0], match.World.Ramparts.Select(r => r.Place));
                Assert.Equal(place > 0 ? 0 : 1, match.Refusals.Count(r => r.Item2 == CastRefusalReason.NoRoom));
            }
        }

        [Fact]
        public void What_ends_it_early()
        {
            // A stun before it rises takes the seam away, and the cooldown stays. After that nothing does, but his death.
            var stunned = Match().Until(Rise);
            stunned.Hero.Statuses = new[] { new Status(StatusKind.Stun, 4, 0, Rise + 20) };
            Assert.Empty(stunned.Until(Rise + 1).World.Ramparts);
            Assert.Equal(new[] { Rise }, stunned.TicksOf(SimEventKind.CastCancelled));
            Assert.Equal(0, stunned[AbilitySlot.R].Charges);

            var late = Match().Until(Rise + 1);
            late.Hero.Statuses = new[] { new Status(StatusKind.Stun, 4, 0, Falls) };
            Assert.Single(late.Until(Falls - 1).World.Ramparts);

            foreach (int tick in new[] { Press + 5, Rise + 5 })
            {
                var dead = Match().Until(tick);
                dead.Hero.Hp = 0;
                Assert.Empty(dead.Until(tick + 1).World.Ramparts);
            }
        }

        /// <summary>As the walls of the map (ruling R13): who loses sight of his target loses the attack, and a flying arrow gives up.</summary>
        [Fact]
        public void Nobody_sees_through_it()
        {
            var match = Match(Archer, At(8_000, 0)).Until(Rise + 1);
            bool Sees(Team team, HeroState who) => TeamSight.Sees(match.World, new SightMap(Array.Empty<MapRect>(), Array.Empty<MapRect>()), team, match.World.UnitAt(who.Seat));
            Assert.False(Sees(Team.Blue, match.Enemy));
            Assert.False(Sees(Team.Red, match.Hero));
            match.World.Heroes[1].Position = At(8_000, 4_000); // a friend who sees him from the side
            Assert.True(Sees(Team.Blue, match.Enemy));
            match.World.Heroes[1].Position = At(-60_000, 0);
            Assert.True(Sees(Team.Blue, match.Until(Falls).Enemy));

            var shot = Match(Archer, At(8_500, 0)).At(Rise - 8, Verb.AttackTarget, target: 1, seat: 3).Until(Rise + 20);
            Assert.Empty(shot.LossesOf(shot.Hero));
        }

        /// <summary>A wall and a seam behind another one are as hidden as a hero there. The own ones never are, and none hides itself.</summary>
        [Fact]
        public void Nobody_sees_a_wall_behind_a_wall()
        {
            var open = new SightMap(Array.Empty<MapRect>(), Array.Empty<MapRect>());
            var world = new WorldState(1, Enumerable.Repeat(BraumKit.Practice, 6).ToArray()) { Tick = 10 };
            foreach (var hero in world.Heroes) hero.Position = At(hero.Team == Team.Blue ? 0 : 6_000, 0);
            Rampart Wall(Team team, int x, int length, int rise) => new Rampart(team, 0, 0, At(x, 0), Direction.From(At(1, 0)), length, 500, rise, 500);
            foreach (int rise in new[] { 0, 20 }) // a wall, a seam
            foreach (var (length, isSeen) in new[] { (5_000, false), (12_000, true) }) // the ends of the long one look out on both sides
            {
                world.SetRamparts(new[] { Wall(Team.Blue, 3_000, 5_000, 0), Wall(Team.Red, 4_500, length, rise) });
                Assert.Equal(isSeen, TeamSight.Sees(world, open, Team.Blue, world.Ramparts[1]));
                Assert.True(TeamSight.Sees(world, open, Team.Red, world.Ramparts[1]));
                Assert.Equal(isSeen, TeamSight.CanSee(world, open, new Viewer(At(0, 0), Vision.HeroRadiusMm), world.Ramparts[1]));
            }
            world.SetRamparts(new[] { Wall(Team.Blue, 3_000, 5_000, 20), Wall(Team.Red, 4_500, 5_000, 0) });
            Assert.True(TeamSight.Sees(world, open, Team.Blue, world.Ramparts[1])); // a seam hides nothing
        }

        [Fact]
        public void It_cannot_stand_on_a_gate_a_core_a_fountain_or_in_the_middle_of_the_pit()
        {
            foreach (var (from, aim, isRefused) in new[]
            {
                (At(40_000, 26_000), At(5_000, 0), true), // the gate at 46,000
                (At(40_000, 26_000), At(2_000, 0), false),
                (At(56_000, 0), At(5_000, 0), true), (At(-60_000, 4_000), At(-6_000, -2_000), true), (At(69_000, 9_000), At(0, -5_000), true), (At(-69_000, 9_000), At(0, -5_000), true), (At(-3_000, 0), At(3_000, 0), true), (At(-6_000, 0), At(3_000, 0), false),
            })
            {
                var idle = new IdleStages();
                var world = new WorldState(1, Enumerable.Repeat(BraumKit.Practice, 6).ToArray());
                var match = new Simulation(world, new StageSet { Lanes = idle, Camps = idle, Economy = idle, Ending = idle }, field: TestField.Crossroads);
                world.Heroes[0].Position = from;
                var tick = match.Step(new[] { new StampedCommand(0, new Command(0, 1, 0, Verb.CastR, EntityIds.None, aim.X, aim.Y)) });
                Assert.Equal(isRefused ? new[] { CastRefusalReason.NoRoom } : Array.Empty<CastRefusalReason>(), tick.CastRefusals.Select(r => r.Reason));
                Assert.Equal((isRefused ? 0 : 1, isRefused ? 1 : 0), (world.Ramparts.Length, world.Heroes[0].Abilities[3].Charges)); // a refused one costs nothing
            }

            // Where a gate has fallen there is room.
            var battle = new Combat.UnitBattle(hero: BraumKit.Practice).Place(0, 40_000, 26_000).Until(1);
            ref Structure gate = ref battle.World.Structures[Array.FindIndex(battle.World.Structures, s => s.Place == At(46_000, 26_000))];
            gate.State = gate.State.Hit(0, 1_000_000, 10_000).Next;
            Assert.Single(battle.Send(0, Verb.CastR, x: 5_000).Until(2).World.Ramparts);
        }

        [Fact]
        public void In_the_forest_it_comes_nearer()
        {
            // North of the lower road he points into the trees: the wall comes back to open ground.
            var simulation = new Simulation(new WorldState(1, Enumerable.Repeat(BraumKit.Practice, 6).ToArray()), RealMap.Map);
            var braum = simulation.World.Heroes[0];
            braum.Position = At(-20_000, 11_000);
            Vec2 aim = At(0, 0);
            for (int degrees = 0; degrees < 360 && aim == default; degrees += 5)
            {
                var way = At((int)(Math.Cos(degrees * Math.PI / 180) * 6_000), (int)(Math.Sin(degrees * Math.PI / 180) * 6_000));
                if (!IsGround(braum.Position + way)) aim = way;
            }
            Assert.NotEqual(default, aim);
            simulation.Step(new[] { new StampedCommand(0, new Command(0, 1, 0, Verb.CastR, EntityIds.None, aim.X, aim.Y)) });
            Assert.True(IsGround(Assert.Single(simulation.World.Ramparts).Place));

            static bool IsGround(Vec2 place) => RealMap.Grid.CellAt(place, MapSide.West) is int cell && cell >= 0 && RealMap.Grid.IsGround(cell);
        }

        /// <summary>
        /// Four hundred seconds of six Braums who raise walls into each other, with dashes, blows and slides, in the open and in the jungle. After every tick
        /// everybody fits where he stands, for the walls of the map and for the ones that were raised. And the same match with the sides swapped goes the same way.
        /// </summary>
        [Theory]
        [InlineData(1, false)]
        [InlineData(2, true)]
        public void Never_inside(ulong seed, bool isJungle)
        {
            HeroDef Quick(HeroDef of) => new HeroDef(100_000, of.SpeedMmPerSec, of.RadiusMm, of.Basic, of.Q, of.W, of.E,
                new AbilityDef(120, 22, wall: BraumKit.Practice.R!.Wall));
            var kits = new[] { Quick(BraumKit.Practice), Quick(JinwooKit.Practice), Quick(KiteKit.Practice) };
            const int ticks = 6_000;
            var script = CommandScript.RandomWithCasts(seed, ticks, 0, 1, 2);
            var mirrored = CommandScript.Mirrored(script);
            var match = new Simulation(1, kits.Concat(kits).ToArray(), isJungle ? RealMap.Map : null);
            for (int seat = 0; seat < 6; seat++) match.World.Heroes[seat].Position = At((seat < 3 ? -1 : 1) * (2_000 + 1_500 * (seat % 3)), isJungle ? 26_000 : 1_000 * (seat % 3));
            int raised = 0, moved = 0;
            for (int tick = 0; tick < ticks; tick++)
            {
                var done = match.Step(script[tick].Concat(mirrored[tick]).Select(c => InPlace(c)).ToArray());
                raised += done.Events.Count(e => e.Kind == SimEventKind.CastReleased && e.Amount == (int)AbilitySlot.R);
                foreach (var hero in match.World.Heroes)
                {
                    foreach (var wall in match.World.Ramparts.Where(r => r.IsUp(match.World.Tick)))
                        Assert.False(wall.Overlaps(hero.Position, hero.Position, 500), $"Tick {tick}: seat {hero.Seat} is in a rampart at {hero.Position}");
                    Assert.True(done.Terrain.FitsAlong(hero.Position, hero.Position, 500), $"Tick {tick}: seat {hero.Seat} does not fit at {hero.Position}");
                    if (hero.Seat < 3 && done.StartPositions[hero.Seat] != hero.Position) moved++;
                }
                SimulationTests.AssertMirrored(match.World, match.World);
                Assert.Equal(0, match.World.Ramparts.Length % 2);
            }
            Assert.True(raised > 60 && moved > ticks / 2, $"{raised} walls, {moved} steps");

            // Moves are meant for the middle of the map. In the forest there is nobody.
            StampedCommand InPlace(StampedCommand stamped)
            {
                var c = stamped.Command;
                return !isJungle || c.Verb != Verb.Move || Math.Abs((long)c.AimXMm) > 8_000 ? stamped
                    : new StampedCommand(stamped.AcceptedTick, new Command(c.Seat, c.Sequence, c.ClientTick, c.Verb, c.TargetId, c.AimXMm, 26_000 + c.AimYMm));
            }
        }

        /// <summary>A click behind it is walked around the shorter end, on the way of a taut string and without a stop. No route is searched for that.</summary>
        [Fact]
        public void The_shorter_way_around()
        {
            foreach (var (startY, isNorth) in new[] { (400, true), (-400, false), (2_000, true) })
            {
                var match = Match(At(8_000, startY)).At(Rise + 1, Verb.Move, 0, startY, seat: 3);
                int ticks = 0, furthest = 0;
                Vec2 before = match.Until(Rise + 1).Enemy.Position;
                while (match.Enemy.Position.X > 1_000)
                {
                    match.Until(match.World.Tick + 1);
                    ticks++;
                    Assert.InRange((match.Enemy.Position - before).Length, 180, 185); // he never slows down
                    before = match.Enemy.Position;
                    furthest = Math.Abs(before.Y) > Math.Abs(furthest) ? before.Y : furthest;
                }
                Assert.Equal(isNorth, furthest > 0);
                Assert.InRange(Math.Abs(furthest), 2_990, 3_080);
                // From here to the corner and from there to the goal.
                double corner = 2_980 - Math.Abs(startY), way = Math.Sqrt(3_400 * 3_400 + corner * corner) + Math.Sqrt(2_400 * 2_400 + corner * corner) + 1_200;
                Assert.InRange(ticks * 183.3, way - 700, way + 700);
            }
        }

        /// <summary>Whoever is shut in or wants to go to where it stands waits right at it, and goes on when it is gone. His order is not forgotten.</summary>
        [Fact]
        public void Where_there_is_no_way_around_he_waits()
        {
            var under = Match(At(8_000, 0)).At(Rise + 1, Verb.Move, 4_000, 0, seat: 3).Until(Falls - 1);
            Assert.InRange(under.Enemy.Position.X, 4_750, 4_760);
            Assert.Equal(At(4_000, 0), under.Until(Falls + 10).Enemy.Position);

            // A room of 16 by 12 m with a corridor of 4 m.
            var world = new WorldState(1, Enumerable.Repeat(BraumKit.Practice, 6).ToArray());
            const int width = 64, height = 48;
            var ground = new bool[width * height];
            for (int cell = 0; cell < ground.Length; cell++) ground[cell] = Math.Abs(cell / width * 250 - 5_875) < 2_000 || cell % width * 250 - 7_875 < -5_000;
            for (int seat = 1; seat < 6; seat++) world.Heroes[seat].Position = At(-7_000, -5_200 + 1_500 * seat);
            world.Heroes[0].Position = At(-1_000, 0);
            world.Heroes[3].Position = At(6_000, 500);
            var match = new Simulation(world, new MatchMap(RealMap.Sight, new[] { new NavGrid(At(-8_000, -6_000), width, height, ground, 500) }));
            var enemy = world.Heroes[3];
            for (int tick = 0; tick < 110; tick++)
            {
                var orders = new List<StampedCommand>();
                if (tick == 0) orders.Add(new StampedCommand(0, new Command(0, 1, 0, Verb.CastR, EntityIds.None, 3_000, 0)));
                if (tick == 18) orders.Add(new StampedCommand(18, new Command(3, 1, 0, Verb.Move, EntityIds.None, 0, 1_400)));
                match.Step(orders);
                if (tick is > 45 and < 91) Assert.InRange(enemy.Position.X, 2_750, 2_760);
            }
            Assert.InRange(enemy.Position.X, 0, 2_000);
        }

        /// <summary>
        /// He goes past the walls that follow on from the next one, and no further ahead: one that stands behind a free stretch, or that nobody can get past,
        /// does not make him stand at the first.
        /// </summary>
        [Fact]
        public void A_wall_further_on_does_not_stop_him_at_the_near_one()
        {
            Vec2 from = At(-5_722, 26_395), to = At(40_091, -8_294);
            var way = new List<Vec2>();
            new PathFinder(RealMap.Grid).Find(MapSide.West, from, to, way);
            Assert.True(way.Count >= 4);
            Rampart Over(Vec2 a, Vec2 b, int far)
            {
                var ahead = Direction.From(b - a);
                return new Rampart(Team.Blue, 0, 0, a + ahead.Offset(far), ahead, 5_000, 500, 0, 5_000);
            }
            Vec2[] Walk(params Rampart[] walls)
            {
                var idle = new IdleStages();
                var world = new WorldState(1, Enumerable.Repeat(BraumKit.Practice, 6).ToArray());
                for (int seat = 1; seat < 6; seat++) world.Heroes[seat].Position = At(-40_000 + seat * 1_200, -26_000);
                world.Heroes[0].Position = from;
                var match = new Simulation(world, new StageSet { Lanes = idle, Camps = idle, Economy = idle, Smith = idle, Ending = idle }, TestField.Map, field: TestField.Crossroads);
                world.SetRamparts(walls);
                return Enumerable.Range(0, 60).Select(tick =>
                {
                    match.Step(tick == 0 ? new[] { new StampedCommand(0, new Command(0, 1, 0, Verb.Move, EntityIds.None, to.X, to.Y)) } : Array.Empty<StampedCommand>());
                    return world.Heroes[0].Position;
                }).ToArray();
            }
            var near = Over(from, way[0], 4_000);
            var alone = Walk(near);
            Assert.True((alone[^1] - from).Length > 7_000); // past it
            Assert.Equal(alone, Walk(near, Over(way[^2], way[^1], 3_000)));

            // On every stretch in turn, and on all of them: he may walk another way, but he never stands still at the first.
            var further = Enumerable.Range(1, way.Count - 1).Select(i => Over(way[i - 1], way[i], (int)(way[i] - way[i - 1]).Length / 2)).ToArray();
            foreach (var walls in further.Select(w => new[] { near, w }).Append(further.Prepend(near).ToArray()))
            {
                var places = Walk(walls);
                Assert.True((places[^1] - from).Length > 7_000, $"{places[^1]} with another at {walls[^1].Place}");
            }
        }

        /// <summary>
        /// The next turn is far away, and trees hide it from every corner of the wall. The way around is 1.4 m longer, so he takes it: past the end, back to his
        /// own line behind the wall, and on.
        /// </summary>
        [Fact]
        public void A_tree_between_the_wall_and_the_next_turn()
        {
            Vec2 from = At(-33_311, 11_564), to = At(1_589, 6_568);
            var way = new List<Vec2>();
            new PathFinder(RealMap.Grid).Find(MapSide.West, from, to, way);
            var ahead = Direction.From(way[0] - from);
            var wall = new Rampart(Team.Blue, 0, 0, from + ahead.Offset(4_000), ahead, 5_000, 500, 0, 75);
            Assert.Equal(At(-29_362, 10_926), wall.Place);
            var idle = new IdleStages();
            var world = new WorldState(1, Enumerable.Repeat(BraumKit.Practice, 6).ToArray());
            for (int seat = 1; seat < 6; seat++) world.Heroes[seat].Position = At(-40_000 + seat * 1_200, -26_000);
            world.Heroes[0].Position = from;
            var match = new Simulation(world, new StageSet { Lanes = idle, Camps = idle, Economy = idle, Smith = idle, Ending = idle }, TestField.Map, field: TestField.Crossroads);
            world.SetRamparts(new[] { wall });
            for (int tick = 0; tick < 74; tick++)
            {
                Vec2 before = world.Heroes[0].Position;
                match.Step(tick == 0 ? new[] { new StampedCommand(0, new Command(0, 1, 0, Verb.Move, EntityIds.None, to.X, to.Y)) } : Array.Empty<StampedCommand>());
                Assert.True((world.Heroes[0].Position - before).Length > 100, $"Tick {tick}: he stands at {before}");
            }
            // In 74 ticks he walks 12.3 m. What the detour costs, with 1 m to spare.
            Assert.True((world.Heroes[0].Position - from).Length > 12_333 - 2_400, $"{world.Heroes[0].Position}");
        }

        /// <summary>One wall over the very turns of his way: he does not walk up to a turn that nobody can stand on, but around all of it.</summary>
        [Fact]
        public void A_wall_on_a_turn()
        {
            // A room of 20 by 16 m. A wall of the map stands in its southern half, and the rampart lies across the top of it.
            const int width = 80, height = 64;
            var ground = new bool[width * height];
            for (int cell = 0; cell < ground.Length; cell++) ground[cell] = Math.Abs(cell % width * 250 - 9_875) > 500 || cell / width * 250 - 7_875 > 0;
            var grid = new NavGrid(At(-10_000, -8_000), width, height, ground, 500);
            var world = new WorldState(1, Enumerable.Repeat(BraumKit.Practice, 6).ToArray());
            for (int seat = 1; seat < 6; seat++) world.Heroes[seat].Position = At(-9_000, 8_000 - 1_200 * seat);
            world.Heroes[0].Position = At(-4_000, -4_000);
            var route = new List<Vec2>();
            new PathFinder(grid).Find(MapSide.West, At(-4_000, -4_000), At(4_000, -4_000), route);
            var wall = new Rampart(Team.Blue, 0, 0, At(0, 1_000), Direction.From(At(0, 1)), 5_000, 500, 0, 500);
            Assert.True(route.Count > 1);
            Assert.All(route.SkipLast(1), turn => Assert.True(wall.Overlaps(turn, turn, 500)));

            var match = new Simulation(world, new MatchMap(RealMap.Sight, new[] { grid }));
            world.SetRamparts(new[] { wall });
            for (int tick = 0; tick < 110; tick++)
                match.Step(tick == 0 ? new[] { new StampedCommand(0, new Command(0, 1, 0, Verb.Move, EntityIds.None, 4_000, -4_000)) } : Array.Empty<StampedCommand>());
            Assert.Equal(At(4_000, -4_000), world.Heroes[0].Position);
        }

        /// <summary>His own press must not tell him of a wall that his team does not see: it only comes nearer for one that it sees.</summary>
        [Fact]
        public void A_press_says_nothing_of_a_hidden_wall()
        {
            foreach (var (isHidden, place) in new[] { (true, At(5_000, 0)), (false, At(4_500, 0)) })
            {
                var sight = new SightMap(isHidden ? new[] { new MapRect(At(2_000, -30_000), At(2_100, 30_000)) } : Array.Empty<MapRect>(), Array.Empty<MapRect>());
                var grid = new NavGrid(At(-72_000, -40_000), 576, 320, Enumerable.Repeat(true, 576 * 320).ToArray(), 500);
                var world = new WorldState(1, Enumerable.Repeat(BraumKit.Practice, 6).ToArray());
                for (int seat = 1; seat < 6; seat++) world.Heroes[seat].Position = At(60_000, seat * 1_300);
                world.Heroes[0].Position = At(0, 0);
                var match = new Simulation(world, new MatchMap(sight, new[] { grid }));
                world.SetRamparts(new[] { new Rampart(Team.Red, 0, 0, At(5_000, 0), Direction.From(At(1, 0)), 5_000, 500, -1, 500) });
                Assert.Equal(isHidden, !TeamSight.Sees(world, sight, Team.Blue, world.Ramparts[0]));
                match.Step(new[] { new StampedCommand(0, new Command(0, 1, 0, Verb.CastR, EntityIds.None, 5_000, 0)) });
                Assert.Equal(place, world.Ramparts[^1].Place);
            }
        }

        /// <summary>
        /// A wall that a team does not see must not show in how its heroes walk. He heads for it from far away behind a wall of sight, exactly as if there were none,
        /// until he is near enough to see it.
        /// </summary>
        [Fact]
        public void Nobody_walks_around_what_he_does_not_know_of()
        {
            Vec2[] Walk(bool isWalled, bool isSeen)
            {
                var sight = new SightMap(isSeen ? Array.Empty<MapRect>() : new[] { new MapRect(At(7_000, -30_000), At(7_100, 30_000)) }, Array.Empty<MapRect>());
                var grid = new NavGrid(At(-72_000, -40_000), 576, 320, Enumerable.Repeat(true, 576 * 320).ToArray(), 500);
                var world = new WorldState(1, new[] { BraumKit.Practice, Tough, Tough, Tough, Tough, Tough });
                (world.Heroes[0].Position, world.Heroes[3].Position) = (At(0, 0), At(12_000, 300));
                var match = new Simulation(world, new MatchMap(sight, new[] { grid }));
                var places = new List<Vec2>();
                for (int tick = 0; tick < 60; tick++)
                {
                    var orders = new List<StampedCommand>();
                    if (tick == 0 && isWalled) orders.Add(new StampedCommand(0, new Command(0, 1, 0, Verb.CastR, EntityIds.None, 4_000, 0)));
                    if (tick == 20) orders.Add(new StampedCommand(20, new Command(3, 1, 0, Verb.Move, EntityIds.None, -9_000, 300)));
                    match.Step(orders);
                    places.Add(world.Heroes[3].Position);
                }
                return places.ToArray();
            }
            var free = Walk(false, false);
            var blind = Walk(true, false);
            int until = Array.FindIndex(free, p => p.X < 7_250) + 1; // three metres from the wall
            Assert.True(until > 30);
            Assert.Equal(free.Take(until), blind.Take(until));
            Assert.NotEqual(free[^1], blind[^1]); // then he walks around it like everyone
            Assert.NotEqual(free[25], Walk(true, true)[25]); // whoever sees it turns off at once
        }

        /// <summary>
        /// A wall right across the road, 5 of its 8 metres, in front of both waves. Every minion gets past it, none ever leaves the road or stands in it (LaneMatch
        /// checks the road), and the two teams do it in the same way.
        /// </summary>
        [Theory]
        [InlineData(0, 700)]
        [InlineData(1_200, 700)]
        [InlineData(-1_200, 700)]
        [InlineData(1_200, 3_500)] // the shorter way leaves the road
        public void The_wave_goes_around(int aside, int spread)
        {
            int Arrives(bool isWalled)
            {
                var match = new LaneMatch(waves: false, openGround: spread > 1_000);
                foreach (int side in new[] { -1, 1 })
                    for (int i = 0; i < 6; i++)
                        match.Minion(side < 0 ? Team.Blue : Team.Red, side * (12_000 + 1_500 * (i / 2)), 26_000 + (i % 2 == 0 ? spread : -spread), i < 4 ? UnitKind.MeleeMinion : UnitKind.RangedMinion,
                            SmithLane.Upper);
                // Two walls of nobody, each 6 m in front of its wave: the waves are 8 m apart when they are past them.
                if (isWalled)
                    match.World.SetRamparts(new[]
                    {
                        new Rampart(Team.Blue, 0, 0, At(-7_000, 26_000 + aside), Direction.From(At(-1, 0)), 5_000, 500, 0, 5_000),
                        new Rampart(Team.Red, 0, 0, At(7_000, 26_000 + aside), Direction.From(At(1, 0)), 5_000, 500, 0, 5_000),
                    });
                while (match.World.Minions.Any(m => Math.Abs(m.Place.X) > 6_000))
                {
                    match.Step();
                    Assert.True(match.World.Tick < 200, "Someone is stuck.");
                    foreach (var minion in match.World.Minions)
                    {
                        Assert.DoesNotContain(match.World.Ramparts, r => r.Overlaps(minion.Place, minion.Place, 350));
                        var twin = match.World.Minions.Single(m => m.Id != minion.Id && (m.Id - minion.Id) % 6 == 0);
                        Assert.Equal(At(-minion.Place.X, minion.Place.Y), twin.Place);
                    }
                }
                return match.World.Tick;
            }
            int free = Arrives(false), walled = Arrives(true);
            Assert.InRange(walled - free, 1, 30); // one second for a wall that stands for two and a half
        }

        /// <summary>The first of its two ends is the same whoever raised it and from whichever side, and the mirrored one on the other half of the map.</summary>
        [Fact]
        public void It_has_no_side_of_its_own()
        {
            foreach (var (x, y) in new[] { (1, 0), (0, 1), (3, -4), (-5, 2) })
            {
                Rampart Of(Team team, int placeX, int sign, int mirror) =>
                    new Rampart(team, 1, 1, At(placeX, 500), Direction.From(At(mirror * sign * x, sign * y)), 5_000, 500, 0, 9);
                Direction along = Of(Team.Blue, 8_000, 1, 1).Along;
                foreach (var team in new[] { Team.Blue, Team.Red })
                    foreach (int sign in new[] { 1, -1 })
                    {
                        Assert.Equal(along, Of(team, 8_000, sign, 1).Along);
                        Assert.Equal(Direction.From(At(-along.X, along.Y)), Of(team, -8_000, sign, -1).Along);
                    }
            }
        }

        /// <summary>No search for a route when one rises, stands or falls: six heroes who all have to go around cost what they always cost.</summary>
        [Fact]
        public void Nobody_searches_because_of_it()
        {
            int Searches(bool isWalled)
            {
                var match = new Simulation(1, Enumerable.Repeat(BraumKit.Practice, 6).ToArray(), RealMap.Map);
                var heroes = match.World.Heroes;
                for (int seat = 0; seat < 6; seat++) heroes[seat].Position = At((seat < 3 ? 1 : -1) * (1_000 + 1_500 * (seat % 3)), 26_000);
                match.Step(Enumerable.Range(0, 6).Select(seat => new StampedCommand(0, new Command(seat, 1, 0, Verb.Move, EntityIds.None, seat < 3 ? 60_000 : -60_000, 0))).ToArray());
                if (isWalled)
                    match.World.SetRamparts(new[]
                    {
                        new Rampart(Team.Blue, 0, 0, At(12_000, 26_000), Direction.From(At(1, 0)), 5_000, 500, 0, 60),
                        new Rampart(Team.Red, 0, 0, At(-12_000, 26_000), Direction.From(At(-1, 0)), 5_000, 500, 0, 60),
                    });
                int searches = 0;
                for (int tick = 0; tick < 120; tick++)
                {
                    var before = heroes.Select(h => h.NextSearchTick).ToArray();
                    match.Step(Array.Empty<StampedCommand>());
                    searches += heroes.Count(h => h.NextSearchTick != before[h.Seat]);
                }
                Assert.All(heroes, h => Assert.True(Math.Abs(h.Position.X) > 14_000));
                return searches;
            }
            int free = Searches(false);
            Assert.InRange(Searches(true), 0, free + 6); // one each, when he is past it
        }
    }
}
