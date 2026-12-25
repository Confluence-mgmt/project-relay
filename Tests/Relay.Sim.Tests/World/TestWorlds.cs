using Relay.Sim;

namespace Relay.Sim.Tests.World
{
    internal static class TestWorlds
    {
        /// <summary>A match at its start. Each hero has its own definition, so a test may change one by reflection.
        /// They have abilities, which do nothing until someone casts.</summary>
        public static WorldState New(ulong seed = 7) =>
            new WorldState(seed, Enumerable.Range(0, WorldState.SeatCount).Select(_ => Fighter()).ToArray());

        /// <summary>Mid-match: no optional field or list is empty, and no value that can differ from its default is at its default.</summary>
        public static WorldState Busy()
        {
            var world = New();
            world.Tick = 120;
            world.DropGates(5);
            world.TakeCastId();
            new TickData().AddEvent(world, SimEventKind.AttackStarted, 1, 1, 4);
            foreach (var hero in world.Heroes)
            {
                hero.Hp -= 100 + hero.Seat;
                hero.Position += new Vec2(10 + hero.Seat, 20);
                hero.MoveRemainder = new Vec2(11, -7);
                hero.Order = OrderKind.Attack;
                hero.OrderTargetId = 3;
                hero.MoveGoal = new Vec2(500, 600);
                hero.Route = new[] { new Vec2(300, 200), new Vec2(500, 600) };
                hero.RouteGoal = new Vec2(500, 600);
                hero.RoutePlace = new Vec2(15, 25);
                hero.NextSearchTick = 121;
                hero.WayLeftMm = 900;
                hero.ProgressTick = 119;
                hero.Windup = new AttackWindup(9, 3, 118);
                hero.AttackReadyTick = 148;
                for (int slot = 0; slot < hero.Abilities.Length; slot++) hero.Abilities[slot] = new AbilityState(3 + slot, 300 + slot, 125 + slot);
                hero.Cast = new ActiveCast(10, AbilitySlot.R, 117, Direction.From(new Vec2(3, 4)), dashStopped: true);
                hero.BufferedCast = new BufferedCast(41, AbilitySlot.E, new Vec2(-4_500, 20));
                hero.Shields = new[] { new Shield(70, 130), new Shield(100, 180) };
                hero.Statuses = new[] { new Status(StatusKind.Slow, 4, 2_500, 150), new Status(StatusKind.Root, 5, 0, 140) };
                hero.Guard = new GuardWindow(125, Direction.From(new Vec2(-1, 1)));
                hero.DamageBuff = new DamageBuff(4_000, 330);
                hero.BrushRevealEndTick = 160;
            }
            foreach (var seat in world.Seats)
            {
                seat.LastSequence = 40;
                seat.CommandLoad = 5;
            }
            var shot = world.Heroes[0].Def.R!.Shot!.Value;
            world.FireShot(world.Heroes[0], 11, shot).RememberHit(4);
            world.FireShot(world.Heroes[4], 12, shot).RememberHit(1);
            world.FireFollowingShot(world.Heroes[0], 13, 4);
            world.FireFollowingShot(world.Heroes[4], 14, 1);
            var aim = Direction.From(new Vec2(-2, 1));
            world.SetRamparts(new[] { new Rampart(Team.Red, 5, 15, new Vec2(900, 700), aim, 5_000, 500, 110, 185), new Rampart(Team.Red, 6, 16, new Vec2(-900, 700), aim, 4_000, 400, 130, 205) });
            var strip = new AreaDef(6, 17, 2, 3, 8_000, 800, 0, 165, new HitStatus(StatusKind.Slow, 3_000, 2), 9_000, AmountId.SableQ);
            world.SetGroundAreas(new[] { new GroundArea(Team.Red, 5, 17, strip, new Vec2(100, 200), aim, 110), new GroundArea(Team.Red, 6, 18, strip, new Vec2(300, 400), aim, 111) });
            world.SetBeacons(new[] { new Beacon(Team.Blue, 1, 17, new Vec2(800, 600), 110, 230), new Beacon(Team.Red, 4, 18, new Vec2(-800, 600), 112, 232) });
            foreach (var flying in world.Projectiles) flying.RememberHeal();
            world.SetResonances(new[] { new Resonance(Team.Blue, 1, 20, new Vec2(700, 500), 100, 30, 3, 3_000, 10_000, (75, HitKind.Magic), 45),
                new Resonance(Team.Red, 4, 21, new Vec2(-700, 500), 105, 30, 3, 3_000, 10_000, (75, HitKind.Magic), 45) });
            foreach (var hero in world.Heroes)
            {
                hero.Gain(24_007);
                hero.ImmuneEndTick = 119;
            }
            world.Status = MatchStatus.Overtime;
            world.Choices = world.Choices.Pick(ChoiceClock.OpenTick(ChoiceTier.Branch), 2, new ChoiceNode(ChoiceSide.Right)).Next.Advance(ChoiceClock.DeadlineTick(ChoiceTier.Upgrade)).Next.Apply(2, false).Next;
            AddUnits(world);
            return world;
        }

        /// <summary>
        /// In the busy world every item of every list was tried, except lists that belong to one stage. The tests of that stage have to
        /// fill those, and try them with <see cref="StateFields"/> themselves.
        /// </summary>
        public static void AssertBusy(IEnumerable<string> emptyLists) =>
            Assert.DoesNotContain(emptyLists, path => !path.Contains("Memory.") && !path.Contains(".Path."));

        private static void AddUnits(WorldState world)
        {
            var east = Direction.From(new Vec2(1, 0));
            for (int i = 0; i < 2; i++)
            {
                world.SpawnMinion(UnitKind.RangedMinion, (Team)i, SmithLane.Lower, new Vec2(100 * i, 7), east);
                world.AddStructure(TestField.Crossroads.Structures[4 * i]);
                world.AddCamp(new CampPlace(CampKind.Shell, new Vec2(900 * i, 50), east));
                world.Minions[i].CastId = 31;
                world.Minions[i].MoveRemainder = new Vec2(3, 4);
                world.Structures[i].CastId = 32;
                world.Camps[i].CastId = 33;
                world.Camps[i].MoveRemainder = new Vec2(5, 6);
                world.Camps[i].State = Slamming(new Vec2(900 * i, 50));
            }

            // Hit by the hero next to it, and with its slam on the way.
            static CampState Slamming(Vec2 home)
            {
                var camp = new CampState(CampKind.Shell, home);
                var heroes = new[] { new CampHero(1, home + new Vec2(1_000, 0), true) };
                for (int tick = 0; !camp.Tell.HasValue; tick++)
                {
                    camp = camp.Act(tick, home, heroes, new CampSight(true, true), default).Next;
                    if (camp.CanBeHurt && tick % 60 == 0) camp = camp.Hit(tick, 1, 10, true, false).Next;
                }
                return camp;
            }
        }

        /// <summary>
        /// For the tests of the stages: one of every kind of ability. The numbers are Jinwoo's first ones, and they stay when his are tuned. His guard is
        /// the kind that Braum and Kite have, at once and for one hit.
        /// </summary>
        public static HeroDef Fighter() => new HeroDef(1200, 5500, 500, new BasicAttackDef(100, 2000, 30, 6, 0),
            q: new AbilityDef(210, controlTick: 57,
                strikes: new StrikeDef(firstTick: 5, count: 4, everyTicks: 9, damage: 55, rangeMm: 2_800, halfAngleDegrees: 40),
                finisher: new StrikeDef(firstTick: 48, count: 1, everyTicks: 0, damage: 200, rangeMm: 3_200, halfAngleDegrees: 40),
                walkingBp: 10_000),
            w: new AbilityDef(300, controlTick: 0,
                guard: new GuardDef(windowTicks: 6, halfAngleDegrees: 60, damagePerStep: 75, bonusBpPerStep: 1_000, maxBonusBp: 4_000, buffTicks: 210)),
            e: new AbilityDef(240, controlTick: 7, charges: 2, ticksBetweenCasts: 9, dash: new DashDef(firstTick: 0, ticks: 7, distanceMm: 4_500)),
            r: new AbilityDef(1_650, controlTick: 45, dash: new DashDef(firstTick: 6, ticks: 18, distanceMm: 2_000, stopsAtBodies: true),
                shot: new ShotDef(releaseTick: 27, damage: 300, widthMm: 2_500, rangeMm: 15_000, speedMmPerSec: 18_000, pierces: false, executeBelowBp: 1_500)));

        /// <summary>
        /// Jinwoo with the numbers of SPEC sections 12 and 38, for tests only. The ones a match uses belong to the hero's own files.
        /// </summary>
        public static HeroDef JinwooWithAbilities() => new HeroDef(1200, 5500, 500, new BasicAttackDef(100, 2000, 30, 6, 0),
            q: new AbilityDef(210, controlTick: 57,
                strikes: new StrikeDef(firstTick: 5, count: 4, everyTicks: 9, damage: 55, rangeMm: 2_800, halfAngleDegrees: 40),
                finisher: new StrikeDef(firstTick: 48, count: 1, everyTicks: 0, damage: 200, rangeMm: 3_200, halfAngleDegrees: 40),
                walkingBp: 10_000),
            w: new AbilityDef(300, controlTick: 75, ticksBetweenCasts: 8, walkingBp: 5_000,
                guard: new GuardDef(windowTicks: 75, halfAngleDegrees: 60, damagePerStep: 75, bonusBpPerStep: 1_000, maxBonusBp: 4_000, buffTicks: 210,
                    isHeld: true)),
            e: new AbilityDef(240, controlTick: 7, charges: 2, ticksBetweenCasts: 9, dash: new DashDef(firstTick: 0, ticks: 7, distanceMm: 4_500)),
            r: new AbilityDef(1_650, controlTick: 24, dash: new DashDef(firstTick: 3, ticks: 9, distanceMm: 2_000, stopsAtBodies: true),
                shot: new ShotDef(releaseTick: 12, damage: 300, widthMm: 2_000, rangeMm: 15_000, speedMmPerSec: 18_000, pierces: false, executeBelowBp: 1_500)));

        public static ulong Checksum(WorldState world)
        {
            var hasher = new StateHasher();
            world.WriteTo(hasher);
            return hasher.Checksum;
        }
    }
}
