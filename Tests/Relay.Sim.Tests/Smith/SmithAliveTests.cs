using Relay.Sim;
using Relay.Sim.Tests.World;
using static Relay.Sim.SmithEventKind;

namespace Relay.Sim.Tests.Smith
{
    /// <summary>
    /// The Smith on the real loop (SPEC sections 10 and 38, docs/design/PACE.md). His own rules are tested in <see cref="SmithTests"/>.
    /// Ticks are written out. The first visit begins on 4500. His strikes leave on 4650, 4890, 5130, 5370 and 5610, and he is gone on 5820.
    /// Someone 5 m away is met 5 ticks after a strike has left.
    /// </summary>
    public class SmithAliveTests
    {
        private static readonly int[] Strikes = { 4_650, 4_890, 5_130, 5_370, 5_610 };

        private static SmithOrderKind Ping(SmithLane lane) => lane == SmithLane.Upper ? SmithOrderKind.PingUpper : SmithOrderKind.PingLower;

        [Fact]
        public void Five_strikes_two_blocks()
        {
            // Nobody blocks: five strikes, each 180 damage and a push of 1.5 m away from him.
            var match = new SmithMatch(4_040).Put(1, 0, 5_000);
            var met = new List<int>();
            while (match.World.Tick < 5_900)
            {
                int now = match.World.Tick, hp = match[1].Hp;
                match.Step();
                if (match[1].Hp == hp) continue;
                Assert.Equal((hp - 180, new Vec2(0, 6_500)), (match[1].Hp, match[1].Position));
                met.Add(now);
                match[1].Hp = match[1].MaxHp;
                match.Put(1, 0, 5_000);
            }
            Assert.Equal(Strikes.Select(t => t + 5), met);
            Assert.All(match.Events.Where(e => e.Kind == SimEventKind.Damage), e => Assert.Equal(EntityIds.Smith, e.SourceId));
            Assert.Equal(new[] { (4_050, Warned), (4_500, Spawned), (5_820, Expired) }, match.Kinds.Where(k => k.Kind is Warned or Spawned or Expired));
            Assert.Equal(Strikes, match.Kinds.Where(k => k.Kind == WaveLeft).Select(k => k.Tick));

            // One block: one seal, and F does nothing. He goes on striking.
            match = new SmithMatch(4_499).Put(1, 0, 5_000).Until(4_640).Send(1, Verb.CastW, y: 1).Until(4_700);
            Assert.Equal((1, false, 1_200), (match.Smith.BrokenSeals, match.Smith.IsKneeling, match[1].Hp));
            match.Put(1, 0, 2_000).Send(1, SmithOrderKind.Claim).Until(4_880).Put(1, 0, 20_000).Send(1, SmithOrderKind.LetGo).Until(5_100);
            Assert.DoesNotContain(match.Told, e => e.Kind is ClaimStarted or Claimed or Kneeled);

            // The second one of any other strike brings him down, and he strikes no more.
            match.Put(1, 0, 5_000).Until(5_120).Send(1, Verb.CastW, y: 1).Until(5_900);
            Assert.Equal(new[] { (4_655, SealBroken), (4_669, ReturnLeft), (5_135, SealBroken), (5_135, Kneeled), (5_149, ReturnLeft), (5_820, Expired) },
                match.Kinds.Where(k => k.Kind is SealBroken or Kneeled or ReturnLeft or Expired));
            Assert.Equal(5_130, match.Kinds.Last(k => k.Kind == WaveLeft).Tick);
        }

        [Fact]
        public void One_long_block_is_one_block()
        {
            // Jinwoo's arms are up for 75 ticks, from long before the strike to long after it.
            var match = new SmithMatch(4_499).Put(1, 0, 5_000).Until(4_620).Send(1, Verb.CastW, y: 1).Until(4_656);
            Assert.True(match[1].IsBlocking);
            Assert.NotNull(match[1].Guard);
            Assert.Equal(1, match.Smith.BrokenSeals);
            match.Until(4_880);
            Assert.Equal((1, 1), (match.Smith.BrokenSeals, match.Told.Count(e => e.Kind == SealBroken)));
            Assert.Single(match.Events, e => e.Kind == SimEventKind.Blocked);

            // A return that is blocked while his strike is under way is no block of the strike.
            match = new SmithMatch(4_499).Put(1, 0, -5_000).Until(4_651).Put(1, 0, 20_000).Put(4, 0, 15_000).Until(4_652);
            match.World.FireShot(1, 99, Team.Red, SmithWaves.Return, new Vec2(5_000, 15_000), Direction.From(new Vec2(-1, 0)), wave: WaveKind.Return);
            match.Send(4, Verb.CastW, x: 1).Until(4_700);
            Assert.Single(match.Events, e => e.Kind == SimEventKind.Blocked && e.TargetId == 4);
            Assert.True(match.Smith.WaveIsOpen);
            Assert.Equal(0, match.Smith.BrokenSeals);

            // Braum's shield stops one hit in full. If that was a minion's, his strike of 165 does half and pushes, and no seal breaks.
            foreach (bool isUsedUp in new[] { false, true })
            {
                match = new SmithMatch(4_499, BraumKit.Hero).Put(1, 0, 5_000).Until(4_620).Send(1, Verb.CastW, x: 1);
                int minion = match.World.SpawnMinion(UnitKind.MeleeMinion, Team.Red, SmithLane.Upper, new Vec2(3_000, 5_000), Direction.From(new Vec2(-1, 0)));
                if (isUsedUp) match.Hit(4_625, minion, 1, 26);
                match.Until(4_669);
                Assert.Equal((isUsedUp ? 1_100 - 83 : BraumKit.Hero.MaxHp, isUsedUp ? 0 : 1), (match[1].Hp, match.Smith.BrokenSeals));
                Assert.Equal(isUsedUp ? new Vec2(0, 6_500) : new Vec2(0, 5_000), match[1].Position);
                Assert.Equal(isUsedUp ? minion : EntityIds.Smith, match.Events.Single(e => e.Kind == SimEventKind.Blocked).SourceId);
            }

            // Two who both hold their arms up: the first one stops it, and the other one meets nothing.
            match = new SmithMatch(4_499).Put(1, 0, 5_000).Put(4, 0, 7_000).Until(4_620).Send(1, Verb.CastW, y: 1).Send(4, Verb.CastW, y: -1).Until(4_669);
            Assert.Equal(1, Assert.Single(match.Told, e => e.Kind == SealBroken).HeroId);
            Assert.Single(match.Events, e => e.Kind == SimEventKind.Blocked);

            // If a block could be held through two strikes, that would be two: one for each strike.
            var endless = new HeroDef(1_200, 5_500, 500, new BasicAttackDef(100, 2_000, 30, 6, 0),
                w: new AbilityDef(900, controlTick: 600, guard: new GuardDef(600, 60, isHeld: true)));
            match = new SmithMatch(4_499, endless).Put(1, 0, 5_000).Until(4_620).Send(1, Verb.CastW, y: 1).Until(4_894);
            Assert.Equal(1, match.Smith.BrokenSeals);
            Assert.True(match.Until(4_896).Smith.IsKneeling);
        }

        [Fact]
        public void The_block_says_where_it_goes_back()
        {
            // He looks east and even away from the Smith: that is where it goes, and it is blocked all the same (SPEC section 10).
            foreach (var hero in new[] { TestWorlds.JinwooWithAbilities(), TestWorlds.Fighter(), BraumKit.Hero, KiteKit.Hero })
            foreach (var aim in new[] { new Vec2(1, 0), new Vec2(3, 4), new Vec2(0, -1) })
            {
                var match = new SmithMatch(4_499, hero).Put(1, 0, 5_000).Until(4_651).Send(1, Verb.CastW, x: aim.X, y: aim.Y).Until(4_656);
                Assert.Equal(match[1].MaxHp, match[1].Hp);
                // Where he stood at the block, also when he is gone or dead 14 ticks later.
                Vec2 place = match[1].Position;
                match.Put(1, 20_000, 0)[1].Hp = 0;
                match.Until(4_670);
                var back = Assert.Single(match.World.Projectiles);
                Assert.Equal((1, WaveKind.Return, place, Direction.From(aim), 4_669, (Team?)Team.Red),
                    (back.OwnerId, back.Wave, back.Origin, back.Direction, back.StartTick, back.TargetTeam));
            }

            // The block of his strike is worth as much as that of a hero's hit. One that comes too late is worth nothing.
            var paid = new SmithMatch(4_499).Put(1, 0, 5_000).Until(4_640).Send(1, Verb.CastW, y: 1).Until(4_656);
            Assert.Equal((2_000, 4_655 + 210), (paid[1].DamageBuff!.Value.BonusBp, paid[1].DamageBuff!.Value.EndTick));
            var late = new SmithMatch(4_499).Put(1, 0, 5_000).Until(4_656).Send(1, Verb.CastW, y: 1).Until(4_700);
            Assert.Equal((0, 1_020), (late.Smith.BrokenSeals, late[1].Hp));
        }

        /// <summary>His waves are shots, so Braum's Rampart stops them (SPEC section 04). That is no block, and no seal breaks.</summary>
        [Fact]
        public void A_rampart_stops_his_wave()
        {
            var match = new SmithMatch(4_499).Put(1, 0, 5_000).Until(4_600);
            match.World.SetRamparts(new[] { new Rampart(Team.Blue, 1, 0, new Vec2(0, 3_000), Direction.From(new Vec2(0, 1)), 5_000, 500, 4_600, 4_700) });
            match.Until(4_700);
            Assert.Equal((1_200, new Vec2(0, 5_000), 0), (match[1].Hp, match[1].Position, match.Smith.BrokenSeals));
            Assert.Empty(match.World.Projectiles);
        }

        [Fact]
        public void What_was_thrown_back()
        {
            // It goes north from (0, 5000), 15 m far. Red 4, 5 and 6 stand in its way, blue 2 too, and red 4 stands 1.5 m beside it.
            SmithMatch Thrown(Action<SmithMatch>? before = null)
            {
                var match = new SmithMatch(4_499).Put(1, 0, 5_000).Put(2, 0, 8_000).Put(4, 1_500, 10_000).Put(5, 0, 12_000).Put(6, 0, 21_501).Until(4_640).Send(1, Verb.CastW, y: 1).Until(4_669);
                before?.Invoke(match);
                return match;
            }
            var match = Thrown().Until(4_720);
            Assert.Equal((1_200, 1_200, 1_056, 1_056, 1_200), (match[1].Hp, match[2].Hp, match[4].Hp, match[5].Hp, match[6].Hp));
            Assert.Equal((new Vec2(1_500, 11_500), new Vec2(0, 13_500), new Vec2(0, 8_000)), (match[4].Position, match[5].Position, match[2].Position));
            Assert.Equal(new[] { (1, 4), (1, 5) }, match.Events.Where(e => e.Kind == SimEventKind.Damage).Select(e => (e.SourceId, e.TargetId)).OrderBy(x => x));
            Assert.Empty(match.World.Projectiles);

            // The very end of its way. Behind a shield that has stopped its one hit already half of it goes through, as of every hit.
            Assert.Equal(1_056, Thrown(m => m.Put(6, 0, 21_500)).Until(4_720)[6].Hp);
            int whole = BraumKit.Hero.MaxHp * 12 / 100, taken = BraumKit.Hero.W!.Guard!.Value.LaterTakenBp;
            var braced = Heroes(BraumKit.Hero).Put(1, 0, 5_000).Put(5, 0, 12_000).Until(4_640).Send(1, Verb.CastW, y: 1).Until(4_670).Send(5, Verb.CastW, y: -1).Until(4_671);
            GuardWindow up = braced[5].Guard!.Value;
            braced[5].Guard = new GuardWindow(up.EndTick, up.Facing, 0, hasBlocked: true);
            braced.Until(4_720);
            Assert.InRange(taken, 1, 9_999);
            Assert.Equal(BraumKit.Hero.MaxHp - (int)Math.Round(whole * taken / 10_000m, MidpointRounding.AwayFromZero), braced[5].Hp);

            // Rounded down, through a shield, and never the last HP. The push comes anyway.
            foreach (var (hp, left) in new[] { (145, 1), (144, 1), (1, 1), (146, 2) })
            {
                match = Thrown(m => m[5].Hp = hp).Until(4_720);
                Assert.Equal((left, new Vec2(0, 13_500)), (match[5].Hp, match[5].Position));
            }
            match = Thrown(m => m[5].Shields = new[] { new Shield(100, 9_999) }).Until(4_720);
            Assert.Equal(1_156, match[5].Hp);
            var odd = new HeroDef(1_209, 5_500, 500, new BasicAttackDef(100, 2_000, 30, 6, 0));
            match = Heroes(odd).Put(1, 0, 5_000).Put(5, 0, 12_000).Until(4_640).Send(1, Verb.CastW, y: 1).Until(4_720);
            Assert.Equal(1_209 - 145, match[5].Hp);

            // It can be blocked from its front. That gives no bonus, breaks nothing and throws nothing back.
            match = Thrown(m => m.Send(5, Verb.CastW, y: -1)).Until(4_750);
            Assert.Equal((1_200, new Vec2(0, 12_000), 1), (match[5].Hp, match[5].Position, match.Smith.BrokenSeals));
            Assert.Null(match[5].DamageBuff);
            Assert.Single(match.Kinds, k => k.Kind == ReturnLeft);
            Assert.Equal(1_056, Thrown(m => m.Send(5, Verb.CastW, y: 1)).Until(4_750)[5].Hp); // from behind it is not blocked

            // A way home ends when he is thrown out of it, even with the last HP.
            match = Thrown(m => { m[5].Hp = 1; m.Send(5, Verb.Recall); }).Until(4_720);
            Assert.Null(match[5].RecallStartTick);

            // Minions and gates are nothing to it.
            match = Thrown(m => m.World.SpawnMinion(UnitKind.MeleeMinion, Team.Red, SmithLane.Upper, new Vec2(0, 9_000), Direction.From(new Vec2(0, 1)))).Until(4_720);
            Assert.Equal((360, 1_056), (Assert.Single(match.World.Minions).State.Hp, match[5].Hp));

            static SmithMatch Heroes(HeroDef other) => new(4_499, new[] { TestWorlds.JinwooWithAbilities(), other, other, other, other, other });
        }

        [Fact]
        public void His_strike_is_for_everyone()
        {
            // Whoever is first in line, blue or red. Behind him nobody is hurt.
            foreach (var (first, second) in new[] { (1, 4), (4, 1) })
            {
                var match = new SmithMatch(4_499).Put(first, 0, 5_000).Put(second, 0, 8_000).Until(4_700);
                Assert.Equal((1_020, 1_200), (match[first].Hp, match[second].Hp));
            }
            // How far and how wide it is, edges included. It is aimed at one who steps aside.
            foreach (var (place, tick) in new[] { (new Vec2(0, 13_500), 4_669), (new Vec2(0, 13_501), 0), (new Vec2(1_500, 8_000), 4_663), (new Vec2(-1_500, 8_000), 4_663), (new Vec2(1_501, 8_000), 0) })
            {
                var match = new SmithMatch(4_499).Put(1, 0, 6_000).Until(4_640).Put(1, 0, -20_000).Put(4, place.X, place.Y).Until(4_700);
                Assert.Equal(tick == 0 ? Array.Empty<int>() : new[] { tick }, match.Events.Where(e => e.Kind == SimEventKind.Damage && e.TargetId == 4).Select(e => e.Tick));
            }

            // Right next to him both are touched at once. Then it is the nearer one, not the lower id.
            foreach (var (near, far) in new[] { (1, 4), (4, 1) })
            {
                var match = new SmithMatch(4_499).Put(near, 0, 1_100).Put(far, 1_050, 400).Until(4_649).Put(near, -500, 400).Put(far, 600, 700).Until(4_700);
                Assert.Equal((1_020, 1_200), (match[near].Hp, match[far].Hp));
            }
            // It can kill, and that is a death like any other: nobody has earned it.
            var last = new SmithMatch(4_499).Put(1, 0, 5_000);
            last[1].Hp = 180;
            last.Until(4_700);
            var death = Assert.Single(last.Ticks.SelectMany(t => t.Deaths));
            Assert.Equal((1, EntityIds.Smith), (death.VictimId, death.KillerId));

            // Nobody can aim at him.
            last.Send(2, Verb.AttackTarget, EntityIds.Smith).Step();
            Assert.Equal(RejectReason.MissingTarget, Assert.Single(last.Ticks.Last().Rejections).Reason);
        }

        [Fact]
        public void Rams_by_visit()
        {
            // By hand: he comes on 4500, 9900, 15300 and 20700. Claimed 500 ticks later, the next waves are 5250, 10500, 15750 and 21750 (21000 is before that).
            var visits = new[] { (4_500, 5_250, 1, 0), (9_900, 10_500, 2, 0), (15_300, 16_500, 3, 0), (20_700, 21_750, 4, 0) };
            foreach (var (spawn, wave, count, _) in visits)
            foreach (var (hero, team) in new[] { (1, Team.Blue), (4, Team.Red) })
            foreach (var lane in new[] { SmithLane.Upper, SmithLane.Lower })
            {
                var match = SmithMatch.Kneeling(spawn, waves: true).Put(hero, 0, 2_000);
                match.Send(hero, SmithOrderKind.Claim).Until(match.World.Tick + 30).Send(hero, Ping(lane));
                int first = Enumerable.Range(match.World.Tick + 31, 750).First(t => t % 750 == 0);
                Assert.True(first == wave || spawn == 15_300, $"{spawn}: {first}");
                match.Until(first + 751);
                Assert.Equal((hero, (SmithLane?)lane), (Assert.Single(match.Told, e => e.Kind == Claimed).HeroId, match.Told.Single(e => e.Kind == Claimed).Lane));

                foreach (int tick in new[] { first, first + 750 })
                {
                    int usual = WaveSchedule.At(tick)!.Value.Rams;
                    var came = match.Ticks.SelectMany(t => t.Announcements).Where(a => a.Kind == MatchEventKind.Spawned && a.Tick == tick).ToArray();
                    foreach (var ofTeam in new[] { Team.Blue, Team.Red })
                    foreach (var ofLane in new[] { SmithLane.Upper, SmithLane.Lower })
                    {
                        var road = TestField.Crossroads.Road(ofTeam, ofLane);
                        int more = tick == first && (ofTeam, ofLane) == (team, lane) ? count : 0;
                        var places = WaveLineUp.Of(new Wave(3, 2, usual + more), road).Select(p => p.Place).ToArray();
                        // The whole line, and the rams at the end of it.
                        Assert.Equal(places, came.Where(a => a.Team == ofTeam && places[0].Y > 0 == a.Place.Y > 0).Select(a => a.Place));
                    }
                }
            }
            Assert.Equal(new[] { 1, 2, 3, 4 }, SmithState.RamsByVisit);
        }

        [Fact]
        public void The_road_nobody_pinged()
        {
            // The road on which his own foremost minion has the least left to the next gate, or to the core once that gate is gone.
            SmithLane? Lane(Action<WorldState> prepare, int hero = 1, SmithLane? ping = null)
            {
                var match = SmithMatch.Kneeling().Put(hero, 0, 2_000);
                prepare(match.World);
                match.Send(hero, SmithOrderKind.Claim).Step();
                if (ping is SmithLane road) match.Send(hero, Ping(road));
                match.Until(match.World.Tick + 70);
                return Assert.Single(match.Told, e => e.Kind == Claimed).Lane;
            }
            static void Minion(WorldState world, Team team, SmithLane lane, int x) =>
                world.SpawnMinion(UnitKind.MeleeMinion, team, lane, new Vec2(x, lane == SmithLane.Upper ? 26_000 : -26_000), Direction.From(new Vec2(1, 0)));

            Assert.Equal(SmithLane.Upper, Lane(_ => { }));
            Assert.Equal(SmithLane.Lower, Lane(w => Minion(w, Team.Blue, SmithLane.Lower, -40_000)));
            Assert.Equal(SmithLane.Upper, Lane(w => { Minion(w, Team.Blue, SmithLane.Lower, 10_000); Minion(w, Team.Blue, SmithLane.Upper, 10_001); }));
            Assert.Equal(SmithLane.Lower, Lane(w => { Minion(w, Team.Blue, SmithLane.Lower, 10_002); Minion(w, Team.Blue, SmithLane.Lower, -5); Minion(w, Team.Blue, SmithLane.Upper, 10_001); }));
            // Red walks the other way, and the minions of the enemy are no business of his.
            Assert.Equal(SmithLane.Lower, Lane(w => { Minion(w, Team.Red, SmithLane.Lower, 10_000); Minion(w, Team.Red, SmithLane.Upper, 10_001); Minion(w, Team.Blue, SmithLane.Upper, -45_000); }, hero: 4));
            // The lower gate is gone, so there it is still a long way to the core.
            Assert.Equal(SmithLane.Upper, Lane(w =>
            {
                Minion(w, Team.Blue, SmithLane.Lower, 40_000);
                Minion(w, Team.Blue, SmithLane.Upper, 30_000);
                w.Structures[5].State = Fallen(w.Structures[5]);
            }));
            // A ping comes first.
            Assert.Equal(SmithLane.Upper, Lane(w => Minion(w, Team.Blue, SmithLane.Lower, 0), ping: SmithLane.Upper));
            Assert.Equal(SmithLane.Lower, Lane(w => Minion(w, Team.Blue, SmithLane.Upper, 0), ping: SmithLane.Lower));

            static StructureState Fallen(Structure gate)
            {
                var units = new[] { new LaneUnit(gate.Id, gate.Kind, gate.Team, gate.Place) };
                return gate.State.Act(0, units[0], units).Next.Hit(0, 90_000, 10_000).Next;
            }
        }

        [Fact]
        public void Nothing_hidden()
        {
            // Blue 1 is alone with him. Nobody of the red team sees him: they are at home.
            var match = new SmithMatch(4_499).Put(1, 0, 5_000);
            Assert.False(TeamSight.Sees(match.World, match.Step().Ticks[0].Sight, Team.Red, new Vec2(0, 5_000)));

            // The line is there from its first tick to the strike, and the strike flies along it.
            match.Until(4_621);
            Assert.Equal(match.Smith.Aim, Assert.Single(match.Ticks.Last().SmithEvents, e => e.Kind == WindupStarted).Direction);
            match.Put(1, 3_000, 4_000).Until(4_637);
            var line = Direction.From(new Vec2(3, 4));
            Assert.Equal(((Direction?)line, line), (match.Smith.Aim, Assert.Single(match.Ticks.Last().SmithEvents, e => e.Kind == AimLocked).Direction));
            match.Put(1, 0, -5_000).Until(4_650);
            Assert.Equal(line, match.Smith.Aim);
            match.Step();
            Assert.Null(match.Smith.Aim);
            var wave = Assert.Single(match.World.Projectiles);
            Assert.Equal((line, SmithState.Place, WaveKind.Strike, EntityIds.Smith), (wave.Direction, wave.Origin, wave.Wave, wave.OwnerId));

            // Each seal, by whom, and where it goes back.
            foreach (int strike in new[] { 1, 2 })
            {
                match.Put(1, 0, 5_000).Until(Strikes[strike]).Send(1, Verb.CastW, x: 1).Until(Strikes[strike] + 6);
                var broken = Assert.Single(match.Ticks.Last().SmithEvents, e => e.Kind == SealBroken);
                Assert.Equal((1, new Vec2(0, 5_000), Direction.From(new Vec2(1, 0)), strike), (broken.HeroId, broken.Place, broken.Direction, match.Smith.BrokenSeals));
                Assert.Equal(broken.Direction, match.Smith.Return!.Value.Direction);
                match[1].Abilities[1] = new AbilityState(1, 0, 0);
            }
            Assert.Contains(match.Ticks.Last().SmithEvents, e => e.Kind == Kneeled);

            // And who claims him, since when, why it ended and who has it.
            match.Until(5_200).Put(1, 0, 2_000).Send(1, SmithOrderKind.Claim).Step();
            Assert.Equal((1, (Team?)Team.Blue), Who(ClaimStarted));
            Assert.Equal((1, 5_200), (Assert.Single(match.Smith.Claims).HeroId, match.Smith.Claims[0].StartTick));
            match.Send(1, SmithOrderKind.LetGo).Step();
            Assert.Equal((1, (Team?)Team.Blue), Who(ClaimBroken));
            Assert.Empty(match.Smith.Claims);
            match.Send(1, SmithOrderKind.Claim).Until(5_263);
            Assert.Equal((1, (Team?)Team.Blue), Who(Claimed));
            Assert.Equal(1, match.Smith.BlueRam!.Value.Count);

            (int, Team?) Who(SmithEventKind kind)
            {
                var said = Assert.Single(match.Ticks.Last().SmithEvents, e => e.Kind == kind);
                return (said.HeroId, said.Team);
            }
        }

        [Fact]
        public void Fair_claims()
        {
            // Both press on the same tick: both teams have it, whoever stands on which side and whoever's order comes first.
            foreach (var order in new[] { new[] { 1, 4 }, new[] { 4, 1 }, new[] { 2, 6 }, new[] { 6, 2 } })
            foreach (int side in new[] { -1, 1 })
            {
                var match = SmithMatch.Kneeling(9_900, waves: true).Put(order[0], side * 2_000, 0).Put(order[1], side * -1_000, 0);
                int start = match.World.Tick;
                foreach (int id in order) match.Send(id, SmithOrderKind.Claim).Send(id, id < 4 ? SmithOrderKind.PingUpper : SmithOrderKind.PingLower);
                match.Until(start + 60);
                Assert.True(match.Smith.IsHere);
                match.Step();
                Assert.False(match.Smith.IsHere);
                Assert.Equal(order.OrderBy(id => id), match.Told.Where(e => e.Kind == Claimed).Select(e => e.HeroId));
                match.Until(10_501);
                Assert.Equal(new[] { (Team.Blue, SmithLane.Upper), (Team.Blue, SmithLane.Upper), (Team.Red, SmithLane.Lower), (Team.Red, SmithLane.Lower) },
                    match.World.Minions.Where(m => m.Kind == UnitKind.SiegeRam).Select(m => (m.Team, m.Lane)).OrderBy(m => m));
            }

            // One tick earlier has it alone, whatever the ids.
            foreach (var (first, second) in new[] { (1, 4), (4, 1) })
            {
                var match = SmithMatch.Kneeling().Put(first, 2_000, 0).Put(second, -1_000, 0).Send(first, SmithOrderKind.Claim).Step().Send(second, SmithOrderKind.Claim);
                match.Until(match.World.Tick + 100);
                Assert.Equal(first, Assert.Single(match.Told, e => e.Kind == Claimed).HeroId);
            }
        }

        [Fact]
        public void What_ends_a_claim()
        {
            // Done on the 60th tick after the press, when nothing happens to him.
            int start = SmithMatch.Kneeling().World.Tick;
            SmithMatch Begun() => SmithMatch.Kneeling().Put(1, 0, 2_000).Put(2, 0, 1_000).Put(4, 9_000, 9_000).Send(1, SmithOrderKind.Claim);
            void Ends(ClaimBreak? why, Action<SmithMatch> what, int at = 30)
            {
                var match = Begun().Until(start + at);
                what(match);
                match.Until(start + 100);
                Assert.Equal(why.HasValue ? 0 : 1, match.Told.Count(e => e.Kind == Claimed));
                Assert.Equal(why.HasValue ? new[] { (start + at, why.Value) } : Array.Empty<(int, ClaimBreak)>(),
                    match.Kinds.Where(k => k.Kind == ClaimBroken).Select(k => (k.Tick, match.Told.Single(e => e.Kind == ClaimBroken).ClaimBreak)));
            }
            var push = new HitPush(Direction.From(new Vec2(1, 0)), 100);

            Ends(null, _ => { });
            Ends(null, m => m.Send(1, SmithOrderKind.Claim)); // again
            Ends(null, m => m.Send(1, Verb.Stop));
            Ends(null, m => m.Send(1, SmithOrderKind.LetGo), at: 60); // done on that tick, so too late
            Ends(null, m => m.Hit(start + 60, 4, 1, 50), at: 60);
            Ends(null, m => m.Hit(start + 60, 4, 1, 5_000), at: 60);
            Ends(ClaimBreak.EnemyHeroDamage, m => m.Hit(start + 59, 4, 1, 50), at: 59);
            Ends(ClaimBreak.EnemyHeroDamage, m => m.Hit(start + 1, 4, 1, 50), at: 1);
            Ends(ClaimBreak.EnemyHeroDamage, m => { m[1].Shields = new[] { new Shield(100, 9_999) }; m.Hit(start + 30, 4, 1, 50); });
            Ends(ClaimBreak.Died, m => m.Hit(start + 30, 4, 1, 5_000));
            Ends(null, m => m.Hit(start + 30, TestField.WestEmber, 1, 50)); // a camp, a gate and a friend are no enemy hero
            Ends(null, m => m.Hit(start + 30, TestField.RedCore, 1, 50));
            Ends(null, m => m.Hit(start + 30, 4, 2, 50));
            Ends(null, m => m.Hit(start + 30, 2, 1, 50));
            Ends(null, m => m.Put(4, 0, 3_100)); // and neither is one who only stands there
            Ends(ClaimBreak.Displaced, m => m.Hit(start + 30, TestField.WestEmber, 1, 50, push));
            Ends(ClaimBreak.LetGo, m => m.Send(1, SmithOrderKind.LetGo));
            Ends(ClaimBreak.Moved, m => m.Send(1, Verb.Move, x: 5, y: 2_000));
            Ends(ClaimBreak.Moved, m => m.Send(1, Verb.AttackTarget, 4));
            Ends(ClaimBreak.Cast, m => m.Send(1, Verb.CastW, y: 1));
            Ends(ClaimBreak.Cast, m => m.Send(1, Verb.CastE, y: 1));
            Ends(ClaimBreak.Cast, m => m.Send(1, Verb.Recall));

            // The last order of a tick wins.
            var both = Begun().Until(start + 30).Send(1, SmithOrderKind.LetGo).Send(1, Verb.Move, y: 1_000).Send(1, SmithOrderKind.Claim).Until(start + 100);
            Assert.Equal(Claimed, both.Kinds.Last().Kind);
            Assert.Equal(new Vec2(0, 2_000), both[1].Position);

            // Bodies that shove him aside do not break it, a wall that rises under him does (ruling R122).
            var shoved = Begun().Put(2, 9_000, 0).Until(start + 30).Put(5, 100, 2_000).Until(start + 40);
            Assert.NotEqual(new Vec2(0, 2_000), shoved[1].Position);
            Assert.Equal(1, shoved.Until(start + 100).Told.Count(e => e.Kind == Claimed));
            var lifted = Begun().Until(start + 30);
            lifted.World.SetRamparts(new[] { new Rampart(Team.Red, 4, 0, new Vec2(0, 2_100), Direction.From(new Vec2(0, 1)), 5_000, 500, start + 29, start + 90) });
            lifted.Until(start + 100);
            Assert.NotEqual(new Vec2(0, 2_000), lifted[1].Position);
            Assert.Equal(ClaimBreak.Displaced, Assert.Single(lifted.Told, e => e.Kind == ClaimBroken).ClaimBreak);

            // Braum calls him away.
            var called = SmithMatch.Kneeling(hero: BraumKit.Practice, specs: true).Put(1, 0, 2_000).Put(4, 3_000, 2_000).Send(1, SmithOrderKind.Claim);
            called.Until(start + 10); // the choices that are due have been made
            called[4].Take(new HeroSpec(SpecId.Vanguard), start + 10);
            called.Send(4, Verb.CastW, x: -1).Until(start + 100);
            Assert.Equal((start + 22, ClaimBreak.Displaced), (called.Kinds.Single(k => k.Kind == ClaimBroken).Tick, Assert.Single(called.Told, e => e.Kind == ClaimBroken).ClaimBreak));

            // A return that takes no HP any more still throws him out of it.
            var hurt = Begun();
            hurt[1].Hp = 1;
            hurt.Until(start + 30).World.FireShot(4, 99, Team.Blue, SmithWaves.Return, new Vec2(-3_000, 2_000), Direction.From(new Vec2(1, 0)), wave: WaveKind.Return);
            hurt.Until(start + 100);
            Assert.Equal(ClaimBreak.Displaced, Assert.Single(hurt.Told, e => e.Kind == ClaimBroken).ClaimBreak);
        }

        [Fact]
        public void F_makes_him_stand_still()
        {
            int start = SmithMatch.Kneeling().World.Tick;
            // On his way past the Smith. Without a stop he would walk out of his own claim.
            var match = SmithMatch.Kneeling().Put(1, -2_500, 0).Send(1, Verb.Move, x: 20_000).Until(start + 5).Send(1, SmithOrderKind.Claim).Step();
            Vec2 place = match[1].Position;
            Assert.Equal((OrderKind.None, (Vec2?)null, 1), (match[1].Order, match[1].MoveGoal, match.Smith.Claims.Count));
            Assert.Equal(place, match.Until(start + 60)[1].Position);
            Assert.Equal((start + 65, Claimed), match.Until(start + 80).Kinds.Last());

            // His blow ends too, a way home as well, and an ability that waits.
            match = SmithMatch.Kneeling().Put(1, 0, 2_000).Put(4, 0, 3_500).Send(1, Verb.AttackTarget, 4).Until(start + 3).Send(1, SmithOrderKind.Claim).Until(start + 30);
            Assert.Equal(1_200, match[4].Hp);
            Assert.Single(match.Smith.Claims);
            match = SmithMatch.Kneeling().Put(1, 0, 2_000).Send(1, Verb.Recall).Until(start + 3).Send(1, SmithOrderKind.Claim).Step();
            Assert.Null(match[1].RecallStartTick);
            Assert.Single(match.Smith.Claims);

            match = SmithMatch.Kneeling().Put(1, 0, 2_000);
            match[1].BufferedCast = new BufferedCast(1, AbilitySlot.E, new Vec2(1, 0), start + 4);
            match[1].Statuses = new[] { new Status(StatusKind.Root, 4, 0, start + 4) };
            match.Send(1, SmithOrderKind.Claim).Until(start + 61);
            Assert.Equal(Claimed, match.Kinds.Last().Kind);

            // So do the arms that he holds up: they have just broken the last seal.
            match = new SmithMatch(4_499).Put(1, 0, 5_000).Until(4_640).Send(1, Verb.CastW, y: 1).Until(4_880);
            match[1].Abilities[1] = new AbilityState(1, 0, 0);
            match.Put(1, 0, 3_000).Send(1, Verb.CastW, y: 1).Until(4_900);
            Assert.True(match.Smith.IsKneeling && match[1].IsBlocking);
            match.Send(1, SmithOrderKind.Claim).Until(4_960);
            Assert.Equal((false, 1), (match[1].IsBlocking, match.Smith.Claims.Count));
            Assert.Equal((4_960, Claimed), match.Until(4_970).Kinds.Last());

            // Where it does nothing, it does not stop him either: too far, stunned, in a cast, a later order, or he does not kneel.
            Nothing(m => m.Put(1, 0, 3_301), false);
            Nothing(m => m[1].Statuses = new[] { new Status(StatusKind.Stun, 4, 0, 9_999) }, false);
            Nothing(m => m.Send(1, Verb.CastQ, y: 1).Step(), false);
            Nothing(m => m.World.SmithMemory = default, false);
            Nothing(_ => { }, true);
            Nothing(m => m[1].Hp = 0, false);

            void Nothing(Action<SmithMatch> before, bool moveAfter)
            {
                var other = SmithMatch.Kneeling().Put(1, 0, 2_000);
                before(other);
                if (!moveAfter) other.Send(1, Verb.Move, x: 0, y: 30_000);
                other.Send(1, SmithOrderKind.Claim);
                if (moveAfter) other.Send(1, Verb.Move, x: 0, y: 30_000);
                other.Step();
                Assert.Empty(other.Smith.Claims);
                if (other[1].IsAlive) Assert.NotNull(other[1].MoveGoal);
            }

            // He can be claimed from 4,891 on. Pressed in the four ticks before that it waits, and earlier it does not count, held or not (rulings R27 and R121).
            foreach (int press in new[] { 4_800, 4_886, 4_887, 4_890, 4_891 })
            {
                match = new SmithMatch(4_499).Put(1, 0, 5_000).Until(4_640).Send(1, Verb.CastW, y: 1).Until(4_700).Put(1, 0, 2_000).Put(4, 2_500, 0);
                match[1].Abilities[1] = new AbilityState(1, 0, 0);
                while (match.World.Tick < 4_990)
                {
                    match[4].ImmuneEndTick = 9_999;
                    if (match.World.Tick == 4_880) match.Send(1, Verb.CastW, y: 1);
                    if (match.World.Tick == press) match.Send(4, SmithOrderKind.Claim);
                    match.Step();
                }
                Assert.Equal((4_890, press >= 4_887), (match.Kinds.Single(k => k.Kind == Kneeled).Tick, match.Told.Any(e => e.Kind == Claimed)));
                if (press >= 4_887) Assert.Equal((4_891, ClaimStarted), match.Kinds.Single(k => k.Kind == ClaimStarted));
            }
        }

        /// <summary>What becomes of an F that waits for him to kneel. The same as of every button that waits (rulings R38 and R121).</summary>
        [Fact]
        public void An_early_F_waits_like_a_button()
        {
            Assert.True(Claims(_ => { }));
            Assert.True(Claims(m => m.Send(4, Verb.Move, x: 2_000)));
            Assert.True(Claims(m => m.Step().Step().Send(4, Verb.Move, x: 2_000)));
            Assert.True(Claims(m => m.Send(4, Verb.CastR, x: 1), noDragon: true)); // it is refused, so it takes nothing away
            Assert.False(Claims(m => m.Send(4, SmithOrderKind.LetGo)));
            Assert.False(Claims(m => m.Step().Send(4, SmithOrderKind.LetGo)));
            Assert.False(Claims(m => m.Send(4, Verb.Stop)));
            Assert.False(Claims(m => m.Step().Send(4, Verb.Hold)));
            Assert.False(Claims(m => m.Step().Send(4, Verb.Recall)));
            Assert.False(Claims(m => m.Step().Send(4, Verb.CastW, x: 1)));
            Assert.False(Claims(m => m[4].Hp = 0));
            Assert.False(Claims(m => m.Step()[4].Hp = 0)); // dead, he forgets it at once

            static bool Claims(Action<SmithMatch> after, bool noDragon = false)
            {
                var match = new SmithMatch(4_499).Put(1, 0, 5_000).Until(4_640).Send(1, Verb.CastW, y: 1).Until(4_700).Put(1, 0, 2_000);
                match[1].Abilities[1] = new AbilityState(1, 0, 0);
                match.Until(4_880).Send(1, Verb.CastW, y: 1).Until(4_887).Put(4, 2_500, 0);
                if (noDragon) match[4].Abilities[3] = new AbilityState(0, 9_999, 0);
                match.Send(4, SmithOrderKind.Claim);
                after(match);
                match.Until(4_893);
                Assert.True(match.Smith.IsKneeling);
                Assert.Null(match[4].WaitingClaim);
                return match.Smith.Claims.Any(c => c.HeroId == 4);
            }
        }

        /// <summary>
        /// F and a button that waits (rulings R121 and R122). F is an order like any other: it takes away what waited before it, and a button pressed after it
        /// waits, comes, and ends the claim. Where F does nothing it takes nothing away, and letting go is no order at all.
        /// </summary>
        [Fact]
        public void F_and_a_button_that_waits()
        {
            int start = SmithMatch.Kneeling().World.Tick;
            // His second dash is possible again on the tick after next.
            SmithMatch Ready()
            {
                var match = SmithMatch.Kneeling().Put(1, 0, 2_000);
                match[1].Abilities[(int)AbilitySlot.E] = new AbilityState(1, 0, start + 3);
                return match;
            }
            int[] Dashes(SmithMatch m) => m.Ticks.SelectMany(t => t.Events).Where(e => e.Kind == SimEventKind.CastStarted && e.SourceId == 1 && e.Amount == (int)AbilitySlot.E).Select(e => e.Tick).ToArray();

            foreach (bool onOneTick in new[] { false, true })
            {
                var before = Ready().Send(1, Verb.CastE, x: 1_000);
                if (!onOneTick) before.Step();
                before.Send(1, SmithOrderKind.Claim).Until(start + 70);
                Assert.Empty(Dashes(before));
                Assert.Equal(Claimed, before.Kinds.Last().Kind);

                var after = Ready().Send(1, SmithOrderKind.Claim);
                if (!onOneTick) after.Step();
                after.Send(1, Verb.CastE, x: 1_000).Until(start + 70);
                Assert.Equal(new[] { start + 3 }, Dashes(after));
                Assert.Equal(ClaimBreak.Cast, Assert.Single(after.Told, e => e.Kind == ClaimBroken).ClaimBreak);
            }

            var letGo = Ready().Send(1, SmithOrderKind.Claim).Step().Send(1, Verb.CastE, x: 1_000).Step().Send(1, SmithOrderKind.LetGo).Until(start + 70);
            Assert.Equal(new[] { start + 3 }, Dashes(letGo));
            Assert.Equal(ClaimBreak.LetGo, Assert.Single(letGo.Told, e => e.Kind == ClaimBroken).ClaimBreak);

            // In the middle of his fists he cannot claim. The dash that waits for their end still comes.
            var inCast = SmithMatch.Kneeling().Put(1, 0, 2_000).Send(1, Verb.CastQ, y: 1).Step().Send(1, Verb.CastE, x: 1_000).Step().Send(1, SmithOrderKind.Claim).Until(start + 80);
            Assert.DoesNotContain(inCast.Told, e => e.Kind == ClaimBroken);
            Assert.Equal(new[] { start + 57 }, Dashes(inCast));
        }

        [Fact]
        public void Mirror_match()
        {
            // Six heroes who walk about in the pit, block, press F and ping, and the same with east and west swapped.
            var claims = new int[2];
            int seals = 0, shared = 0;
            for (int seed = 1; seed <= 16; seed++)
            {
                var random = new Random(seed);
                var visit = 4_500 + 5_400 * (seed % 4);
                // Every second one begins when he kneels already, or there would be too few claims.
                bool kneels = seed % 2 == 1;
                SmithMatch one = kneels ? SmithMatch.Kneeling(visit, waves: true) : new(visit - 5, waves: true), other = kneels ? SmithMatch.Kneeling(visit, waves: true) : new(visit - 5, waves: true);
                int width = kneels ? 2_000 : 8_000;
                for (int id = 1; id <= 6; id++)
                {
                    var place = new Vec2(random.Next(-width, width + 1), random.Next(-width, width + 1));
                    one.Put(id, place.X, place.Y);
                    other.Put(Swap(id), -place.X, place.Y);
                }
                while (one.World.Tick < visit + 1_330)
                {
                    for (int id = 1; id <= 6; id++)
                    {
                        // They cannot die, or soon nobody would be left.
                        one[id].Hp = one[id].MaxHp;
                        other[id].Hp = other[id].MaxHp;
                        if (one.Smith.WaveIsOpen == false && one.Smith.Aim.HasValue && random.Next(12) == 0) Both(id, Verb.CastW, 0, random.Next(-99, 100), random.Next(-99, 100));
                        if (random.Next(60) == 0 && !one.Smith.IsKneeling) Both(id, Verb.Move, 0, random.Next(-7_000, 7_001), random.Next(-7_000, 7_001));
                        if (one.Smith.IsKneeling && random.Next(30) == 0) Both(id, Verb.Move, 0, random.Next(-1_500, 1_501), random.Next(-1_500, 1_501));
                    }
                    if (one.Smith.IsKneeling && random.Next(25) == 0)
                        for (int id = 1; id <= 6; id++)
                            if (random.Next(2) == 0) BothAsk(id, SmithOrderKind.Claim);
                    if (random.Next(40) == 0) BothAsk(random.Next(1, 7), Ping((SmithLane)random.Next(1, 3)));
                    one.Step();
                    other.Step();
                    Assert.Equal(one.World.Heroes.Select(h => (h.EntityId, h.Position, h.Hp)), other.World.Heroes.Select(h => (Swap(h.EntityId), new Vec2(-h.Position.X, h.Position.Y), h.Hp)).OrderBy(h => h.Item1));
                    Assert.Equal((one.Smith.BrokenSeals, one.Smith.IsHere, Numbers(one.Smith.Aim, 1)), (other.Smith.BrokenSeals, other.Smith.IsHere, Numbers(other.Smith.Aim, -1)));
                    Assert.Equal((one.Smith.BlueRam, one.Smith.RedRam), (other.Smith.RedRam, other.Smith.BlueRam));
                }
                seals += one.Told.Count(e => e.Kind == SealBroken);
                foreach (var tick in one.Ticks)
                {
                    foreach (var e in tick.SmithEvents.Where(e => e.Kind == Claimed)) claims[(int)e.Team!.Value]++;
                    if (tick.SmithEvents.Count(e => e.Kind == Claimed) == 2) shared++;
                }

                void BothAsk(int id, SmithOrderKind kind)
                {
                    one.Send(id, kind);
                    other.Send(Swap(id), kind);
                }

                void Both(int id, Verb verb, int target, int x, int y)
                {
                    one.Send(id, verb, target, x, y);
                    other.Send(Swap(id), verb, target, -x, y);
                }
            }
            Assert.True(claims[0] > 0 && claims[1] > 0 && seals >= 5 && shared > 0, $"Too little happened: {claims[0]} and {claims[1]} claims, {shared} shared, {seals} seals.");

            static int Swap(int id) => id <= 3 ? id + 3 : id - 3;
            static (int, int) Numbers(Direction? aim, int side) => aim is Direction way ? (side * way.X, way.Y) : default;
        }

        [Fact]
        public void The_checksum_has_all_of_him()
        {
            // Mid claim, with a ping, and with a return on its way.
            var match = SmithMatch.Kneeling().Put(1, 0, 2_000).Send(1, SmithOrderKind.Claim).Send(1, SmithOrderKind.PingLower).Step();
            match.World.FireShot(1, 9, Team.Red, SmithWaves.Return, default, Direction.From(new Vec2(1, 0)), wave: WaveKind.Return);
            var tried = new List<string>();
            Assert.Empty(StateFields.NotInChecksum(match.World, () => TestWorlds.Checksum(match.World), tried, new List<string>()));
            Assert.Contains("WorldState.SmithMemory._claims[0].Ping", tried);
            Assert.Contains("WorldState.SmithMemory.RedRam.Count", tried);
            Assert.Contains("WorldState.Projectiles[0].Wave", tried);

        }

        [Fact]
        public void A_copy_goes_on_the_same()
        {
            // In the windup, with the strike in the air, with a return to come, with one in the air, and in the middle of the claim.
            var copies = new List<SmithMatch>();
            var match = new SmithMatch(4_499, waves: true).Put(1, 0, 5_000).Put(4, 1_000, 14_000);
            while (match.World.Tick < 6_010)
            {
                if (match.World.Tick is 4_630 or 4_652 or 4_660 or 4_672 or 4_892 or 4_950) copies.Add(match.Copy());
                foreach (var one in copies.Append(match))
                {
                    if (one.World.Tick == 4_880) one[1].Abilities[1] = new AbilityState(1, 0, 0);
                    if (one.World.Tick is 4_640 or 4_880) one.Send(1, Verb.CastW, x: 1, y: 9);
                    if (one.World.Tick == 4_900) one.Put(1, 0, 2_000);
                    if (one.World.Tick == 4_920) one.Send(1, SmithOrderKind.Claim).Send(1, SmithOrderKind.PingLower);
                    one.Step();
                }
                Assert.All(copies, c => Assert.Equal(TestWorlds.Checksum(match.World), TestWorlds.Checksum(c.World)));
            }
            Assert.Equal((1, 1), (match.Told.Count(e => e.Kind == Claimed), match.World.Minions.Count(m => m.Kind == UnitKind.SiegeRam)));
        }
    }
}
