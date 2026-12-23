using System.Collections;
using System.Reflection;
using Relay.Sim;
using static Relay.Sim.SmithEventKind;

namespace Relay.Sim.Tests.Smith
{
    // Ticks are written out: 30 per second. The first Smith comes at 02:30 = 4500, the last at 11:30 = 20700.
    // From a spawn: windups at 120, 360, 600, 840 and 1080, locked 16 later, waves 30 later, gone at 1320.
    public class SmithTests
    {
        private static readonly Direction North = Direction.From(new Vec2(0, 1));
        private static readonly Direction East = Direction.From(new Vec2(1, 0));
        private static readonly Direction West = Direction.From(new Vec2(-1, 0));

        /// <summary>Heroes 1 to 3 are blue, 4 to 6 red, as in a match.</summary>
        private static SmithHero Hero(int id, int x, int y, bool alive = true, bool f = false,
            ClaimBreak stops = ClaimBreak.None, SmithLane? ping = null) =>
            new SmithHero(id, id <= 3 ? Team.Blue : Team.Red, new Vec2(x, y), alive, f, stops, ping);

        /// <summary>
        /// A Smith who has just kneeled: spawned at that tick, blocked 5 ticks after each of his first two waves.
        /// The next tick to play is 396 after the spawn.
        /// </summary>
        private static SmithRun Kneeling(int spawn = 4500)
        {
            var run = new SmithRun(spawn);
            var hero = Hero(1, -5000, 0);
            run.Until(spawn + 155, hero).Step((1, hero.Place, North), hero);
            run.Until(spawn + 395, hero).Step((1, hero.Place, North), hero);
            Assert.True(run.State.IsKneeling);
            run.Log.Clear();
            return run;
        }

        [Fact]
        public void Every_tick_of_a_match()
        {
            // Nobody comes. By hand, 15 s before each spawn, the spawn, +4, +12, +20, +28, +36 and +44 s.
            var empty = new SmithRun().Until(16 * 60 * 30 + 1000);
            Assert.Equal(new[]
            {
                (4050, Warned), (4500, Spawned), (4620, WindupSkipped), (4860, WindupSkipped), (5100, WindupSkipped), (5340, WindupSkipped), (5580, WindupSkipped), (5820, Expired),
                (9450, Warned), (9900, Spawned), (10020, WindupSkipped), (10260, WindupSkipped), (10500, WindupSkipped), (10740, WindupSkipped), (10980, WindupSkipped), (11220, Expired),
                (14850, Warned), (15300, Spawned), (15420, WindupSkipped), (15660, WindupSkipped), (15900, WindupSkipped), (16140, WindupSkipped), (16380, WindupSkipped), (16620, Expired),
                (20250, Warned), (20700, Spawned), (20820, WindupSkipped), (21060, WindupSkipped), (21300, WindupSkipped), (21540, WindupSkipped), (21780, WindupSkipped), (22020, Expired),
            }, empty.Kinds);

            // Someone stands there all the time and never blocks: every strike locks 14 ticks before it leaves, 1 s after its start.
            var busy = new SmithRun().Until(16 * 60 * 30 + 1000, Hero(1, 0, 5000));
            Assert.Equal(new[]
            {
                (4050, Warned), (4500, Spawned),
                (4620, WindupStarted), (4636, AimLocked), (4650, WaveLeft),
                (4860, WindupStarted), (4876, AimLocked), (4890, WaveLeft),
                (5100, WindupStarted), (5116, AimLocked), (5130, WaveLeft),
                (5340, WindupStarted), (5356, AimLocked), (5370, WaveLeft),
                (5580, WindupStarted), (5596, AimLocked), (5610, WaveLeft), (5820, Expired),
            }, busy.Kinds.Take(18));
            Assert.Equal(72, busy.Kinds.Length);
            Assert.Equal((21810, WaveLeft), busy.Kinds[70]);

            // Here from 11:30 up to the tick before 12:14, with both seals.
            var last = new SmithRun(20700).Step();
            Assert.True(last.State.IsHere);
            Assert.Equal(0, last.State.BrokenSeals);
            Assert.True(last.Until(22020).State.IsHere);
            Assert.False(last.Step().State.IsHere);

            Assert.Throws<ArgumentOutOfRangeException>(() => default(SmithState).Strike(-1, Array.Empty<SmithHero>()));
            Assert.Throws<ArgumentOutOfRangeException>(() => SmithClock.IsSpawn(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => SmithClock.IsWarning(-1));
        }

        [Fact]
        public void Aim_locks()
        {
            // It turns with the nearest living hero: hero 1 first, then red hero 4 who comes closer, then 1 again as 4 dies.
            var run = new SmithRun(4500).Until(4620, Hero(1, 0, 5000), Hero(4, 8000, 0));
            Assert.Null(run.State.Aim);
            Assert.Equal(North, run.Step(Hero(1, 0, 5000), Hero(4, 8000, 0)).State.Aim);
            Assert.Equal(East, run.Step(Hero(1, 0, 5000), Hero(4, 4999, 0)).State.Aim);
            Assert.Equal(North, run.Step(Hero(1, 0, 5000), Hero(4, 4999, 0, alive: false)).State.Aim);

            // Nobody left: the line stays. It turns for the last time on 4635. From 4636 on nothing moves it, not even death.
            Assert.Equal(North, run.Step(Hero(1, 0, 5000, alive: false)).State.Aim);
            run.Until(4635, Hero(1, 0, 5000));
            Assert.Equal(West, run.Step(Hero(1, -3000, 0)).State.Aim);
            Assert.Equal(West, run.Step(Hero(1, 0, 3000)).State.Aim);
            run.Until(4643, Hero(1, 60_000, 0)).Until(4650, Hero(1, 0, 3000, alive: false)).Step();
            Assert.Null(run.State.Aim);
            var wave = Assert.Single(run.Of(WaveLeft));
            Assert.Equal((4650, new Vec2(0, 0), West), (wave.Tick, wave.Event.Place, wave.Event.Direction));
            Assert.Equal(West, Assert.Single(run.Of(AimLocked)).Event.Direction);

            // The edge of the pit, 9 m, belongs to it. One millimetre further is outside, and the dead do not count.
            Assert.Single(new SmithRun(4500).Until(4700, Hero(1, 0, 9000)).Of(WaveLeft));
            Assert.Empty(new SmithRun(4500).Until(4700, Hero(1, 0, 9001), Hero(2, 0, 1000, alive: false)).Of(WaveLeft));

            // Skipped is spent: whoever comes one tick later is safe until the next one.
            var late = new SmithRun(4500).Until(4621).Until(4860, Hero(1, 0, 5000));
            Assert.Equal(new[] { (4500, Spawned), (4620, WindupSkipped) }, late.Kinds);
            Assert.Equal((4860, WindupStarted), late.Step(Hero(1, 0, 5000)).Kinds.Last());

            // Equally far: between them, so that it is not always blue whom he picks. North when that says nothing.
            Assert.Equal(North, new SmithRun(4500).Until(4621, Hero(2, -5000, 0), Hero(5, 5000, 0)).State.Aim);
            Assert.Equal(North, new SmithRun(4500).Until(4621, Hero(2, -3000, 4000), Hero(5, 3000, 4000), Hero(6, 0, -5001)).State.Aim);
            Assert.Equal(East, new SmithRun(4500).Until(4621, Hero(1, 7000, 0), Hero(2, 4000, -3000), Hero(5, 4000, 3000)).State.Aim);

            // Exactly on top of him there is no direction. North favours neither side. Later the last line stays.
            var onTop = new SmithRun(4500).Until(4621, Hero(1, 0, 0));
            Assert.Equal(North, onTop.State.Aim);
            onTop.Step(Hero(1, 3000, 0));
            Assert.Equal(East, onTop.Step(Hero(1, 0, 0)).State.Aim);
        }

        [Fact]
        public void T11_two_guards_one_seal()
        {
            var blue = Hero(2, -6000, 0);
            var red = Hero(4, -7000, 0);
            var aim = Direction.From(new Vec2(3, 4));

            var run = new SmithRun(4500).Until(4649, blue, red);
            Assert.False(run.State.WaveIsOpen);

            // Before the wave has left there is nothing to block.
            Assert.Empty(run.State.Block(4649, 2, blue.Place, aim).Events);

            run.Until(4660, blue, red);
            Assert.True(run.State.WaveIsOpen);
            run.Log.Clear();
            run.Take(run.State.Strike(4660, new[] { blue, red }));
            run.Take(run.State.Block(4660, 4, red.Place, aim));
            run.Take(run.State.Block(4660, 2, blue.Place, East));
            var broken = Assert.Single(run.Log).Event;
            Assert.Equal((SealBroken, 4, red.Place, aim), (broken.Kind, broken.HeroId, broken.Place, broken.Direction));
            Assert.Equal(1, run.State.BrokenSeals);
            Assert.False(run.State.WaveIsOpen);
            Assert.False(run.State.IsKneeling);

            // 14 ticks later it leaves from where the block was, also when that hero has walked on and died.
            var after = new SmithRun(4661);
            after.Take(run.State.Claim(4660, new[] { blue, red }, default, default));
            after.Until(4674, blue, Hero(4, 1000, 1000, alive: false));
            Assert.Empty(after.Log);
            after.Step(blue);
            var back = Assert.Single(after.Log);
            Assert.Equal((4674, ReturnLeft, 4), (back.Tick, back.Event.Kind, back.Event.HeroId));
            Assert.Equal((red.Place, aim), (back.Event.Place, back.Event.Direction));
            Assert.Null(after.State.Return);

            // Blocking the return does nothing to him, and starts no other one.
            after.Step((2, blue.Place, East), blue);
            after.Until(4859, blue);
            Assert.Single(after.Log);
            Assert.Equal(1, after.State.BrokenSeals);

            Assert.Throws<ArgumentException>(() => run.State.Block(4660, 2, blue.Place, default));
            Assert.Throws<ArgumentOutOfRangeException>(() => run.State.Block(4660, 0, blue.Place, aim));
        }

        [Fact]
        public void Kneels_after_two()
        {
            var hero = Hero(1, 0, -5000);
            var run = new SmithRun(4500).Until(4655, hero).Step((1, hero.Place, North), hero);
            Assert.False(run.State.IsKneeling);
            run.Until(4895, hero).Step((1, hero.Place, West), hero);
            Assert.True(run.State.IsKneeling);
            Assert.Equal(2, run.State.BrokenSeals);

            run.Until(5820, hero);
            Assert.Equal(new[]
            {
                (4500, Spawned),
                (4620, WindupStarted), (4636, AimLocked), (4650, WaveLeft), (4655, SealBroken), (4669, ReturnLeft),
                (4860, WindupStarted), (4876, AimLocked), (4890, WaveLeft), (4895, SealBroken), (4895, Kneeled), (4909, ReturnLeft),
            }, run.Kinds);
            Assert.Equal(West, run.Log.Last().Event.Direction);

            // Blocks of the first and the third wave: he kneels only then. The next Smith has both seals again.
            run = new SmithRun(4500).Until(4655, hero).Step((1, hero.Place, North), hero);
            run.Until(5135, hero).Step((1, hero.Place, North), hero);
            Assert.True(run.State.IsKneeling);
            run.Until(9901, hero);
            Assert.True(run.State.IsHere);
            Assert.Equal(0, run.State.BrokenSeals);

            // A second block while the next windup already runs, if a wave could ever be that slow: the strike is cancelled.
            run = new SmithRun(4500).Until(4655, hero).Step((1, hero.Place, North), hero);
            run.Until(5105, hero);
            Assert.NotNull(run.State.Aim);
            run.Step((1, hero.Place, North), hero);
            Assert.Null(run.State.Aim);
            run.Until(5820, hero);
            Assert.Equal((5119, ReturnLeft), run.Kinds.Last());
        }

        [Fact]
        public void Claim_and_interrupts()
        {
            // Exactly 3 m away. F goes down on 5100, 60 ticks later he is claimed.
            var still = Hero(4, 3000, 0);
            var run = Kneeling().Until(5100, still);
            Assert.Empty(run.Of(ClaimStarted));
            run.Step(Hero(4, 3000, 0, f: true)).Until(5160, still);
            Assert.Equal((4, 5100), (Assert.Single(run.State.Claims).HeroId, run.State.Claims[0].StartTick));
            Assert.Empty(run.Of(Claimed));
            run.Step(still);
            var claimed = Assert.Single(run.Of(Claimed));
            Assert.Equal((5160, 4, (Team?)Team.Red), (claimed.Tick, claimed.Event.HeroId, claimed.Event.Team));
            Assert.False(run.State.IsHere);
            Assert.Empty(run.State.Claims);
            run.Until(9450, still);
            Assert.Equal(claimed, run.Log.Last());

            // Each reason, on the first and on the last tick that can stop it. After that F has to go down again.
            foreach (var reason in new[] { ClaimBreak.EnemyHeroDamage, ClaimBreak.Displaced, ClaimBreak.Moved, ClaimBreak.LetGo, ClaimBreak.Cast, ClaimBreak.Died })
            foreach (int tick in new[] { 5101, 5159 })
            {
                run = Kneeling().Until(5100, still).Step(Hero(4, 3000, 0, f: true)).Until(tick, still);
                run.Step(Hero(4, 3000, 0, alive: reason != ClaimBreak.Died, stops: reason == ClaimBreak.Died ? ClaimBreak.None : reason));
                var broken = Assert.Single(run.Of(ClaimBroken));
                Assert.Equal((tick, 4, (Team?)Team.Red, reason), (broken.Tick, broken.Event.HeroId, broken.Event.Team, broken.Event.ClaimBreak));
                Assert.Empty(run.State.Claims);
                run.Until(5300, still);
                Assert.Empty(run.Of(Claimed));
                Assert.Single(run.Step(Hero(4, 3000, 0, f: true)).State.Claims);
            }

            // On 5160 it is done, so what happens on that tick is too late.
            run = Kneeling().Until(5100, still).Step(Hero(4, 3000, 0, f: true)).Until(5160, still);
            Assert.Single(run.Step(Hero(4, 3000, 0, stops: ClaimBreak.EnemyHeroDamage)).Of(Claimed));

            // Out of reach stops it, even if nobody said that the hero moved.
            run = Kneeling().Until(5100, still).Step(Hero(4, 3000, 0, f: true)).Step(Hero(4, 3001, 0));
            Assert.Equal(ClaimBreak.Moved, Assert.Single(run.Of(ClaimBroken)).Event.ClaimBreak);

            // An enemy who only stands there changes nothing, and neither does pressing F again.
            run = Kneeling().Until(5100, still).Step(Hero(1, 100, 0), Hero(4, 3000, 0, f: true));
            run.Until(5161, Hero(1, 100, 0), Hero(4, 3000, 0, f: true));
            Assert.Equal((5160, 4), (Assert.Single(run.Of(Claimed)).Tick, run.Log.Last().Event.HeroId));

            // No start: too far, dead, stopped on the same tick, or he does not kneel.
            foreach (var no in new[] { Hero(1, 3001, 0, f: true), Hero(1, 0, 0, alive: false, f: true), Hero(1, 0, 0, f: true, stops: ClaimBreak.Cast) })
                Assert.Empty(Kneeling().Step(no).Log);
            run = new SmithRun(4500).Until(4900, Hero(1, 1000, 0, f: true));
            Assert.Empty(run.State.Claims);
            Assert.Empty(new SmithRun(100).Step(Hero(1, 1000, 0, f: true)).State.Claims);
        }

        [Fact]
        public void T24_last_tick()
        {
            // Done on 12:13 and 29 ticks: 733 * 30 + 29 = 22019.
            var run = Kneeling(20700).Until(21959, Hero(1, 0, 1000)).Step(Hero(1, 0, 1000, f: true)).Until(22040, Hero(1, 0, 1000));
            Assert.Equal((22019, Claimed), run.Kinds.Last());
            Assert.NotNull(run.State.BlueRam);

            // Done on 12:14: too late, no reward.
            run = Kneeling(20700).Until(21960, Hero(1, 0, 1000)).Step(Hero(1, 0, 1000, f: true)).Until(22040, Hero(1, 0, 1000));
            Assert.Equal(new[] { (20700 + 409, ReturnLeft), (21960, ClaimStarted), (22020, Expired) }, run.Kinds);
            Assert.Null(run.State.BlueRam);
            Assert.Empty(run.State.Claims);
        }

        [Fact]
        public void Ties_are_reported()
        {
            // Started together, done together: each team has it once, by its lowest id.
            SmithHero[] At(bool f) => new[] { Hero(2, 0, 1000, f: f), Hero(3, 0, 2000, f: f), Hero(5, 1000, 0, f: f) };
            var run = Kneeling().Until(5100, At(false)).Step(At(true)).Until(5200, At(false));
            Assert.Equal(new[] { (5160, 2, (Team?)Team.Blue), (5160, 5, Team.Red) }, run.Of(Claimed).Select(x => (x.Tick, x.Event.HeroId, x.Event.Team)));
            Assert.All(new[] { Team.Blue, Team.Red }, team => Assert.Equal(1, run.State.ExtraRams(5250, team, SmithLane.Upper)));

            // One tick earlier wins alone, whatever the ids. That is no tie.
            run = Kneeling().Until(5100, Hero(1, 0, 1000), Hero(6, 1000, 0))
                .Step(Hero(1, 0, 1000), Hero(6, 1000, 0, f: true))
                .Step(Hero(1, 0, 1000, f: true), Hero(6, 1000, 0))
                .Until(5200, Hero(1, 0, 1000), Hero(6, 1000, 0));
            Assert.Equal((5160, 6), (Assert.Single(run.Of(Claimed)).Tick, run.Of(Claimed)[0].Event.HeroId));
            Assert.Null(run.State.BlueRam);

            // If one is stopped on the way, the other wins alone.
            run = Kneeling().Until(5100, At(false)).Step(At(true))
                .Step(Hero(2, 0, 1000, stops: ClaimBreak.LetGo), Hero(3, 0, 2000, stops: ClaimBreak.LetGo), Hero(5, 1000, 0))
                .Until(5200, At(false));
            Assert.Equal(5, Assert.Single(run.Of(Claimed)).Event.HeroId);
            Assert.Null(run.State.BlueRam);

            // The order of the heroes is part of the deal, so that a tie cannot depend on the caller.
            Assert.Throws<ArgumentException>(() => run.State.Claim(1, new[] { Hero(2, 0, 0), Hero(1, 0, 0) }, default, default));
            Assert.Throws<ArgumentException>(() => run.State.Strike(1, new[] { Hero(1, 0, 0), Hero(1, 0, 0) }));
        }

        [Fact]
        public void One_ram_in_the_right_lane()
        {
            // A blue hero claims on that tick, pinging on the way.
            SmithRun Award(int doneOn, RoadsLeft blue, RoadsLeft red, params (int Tick, SmithLane Lane)[] pings)
            {
                var run = Kneeling();
                run.Blue = blue;
                run.Red = red;
                while (run.Tick <= doneOn)
                {
                    SmithLane? ping = null;
                    foreach (var p in pings) if (p.Tick == run.Tick) ping = p.Lane;
                    run.Step(Hero(1, 0, 1000, f: run.Tick == doneOn - 60, ping: ping));
                }
                Assert.Equal(Assert.Single(run.Of(Claimed)).Event.Lane, run.State.BlueRam!.Value.Lane);
                return run;
            }
            SmithLane Lane(SmithRun run) => run.State.BlueRam!.Value.Lane;

            // Waves come every 750 ticks: 5250 is one. Done on 5249 it comes with that one, on 5250 only with the next, 6000.
            foreach (var (doneOn, wave) in new[] { (5249, 5250), (5250, 6000) })
            {
                var run = Award(doneOn, default, default);
                int rams = 0;
                for (int tick = 0; tick < 28_800; tick++)
                foreach (var team in new[] { Team.Blue, Team.Red })
                foreach (var lane in new[] { SmithLane.Upper, SmithLane.Lower })
                {
                    int extra = run.State.ExtraRams(tick, team, lane);
                    rams += extra;
                    if (extra > 0) Assert.Equal((wave, Team.Blue, SmithLane.Upper), (tick, team, lane));
                }
                Assert.Equal(1, rams);
            }

            // The last ping between the start and the end decides, whatever the roads say. The start tick counts, the end does not.
            var lowerIsShort = new RoadsLeft(9000, 100);
            Assert.Equal(SmithLane.Upper, Lane(Award(5200, lowerIsShort, default, (5140, SmithLane.Upper))));
            Assert.Equal(SmithLane.Upper, Lane(Award(5200, lowerIsShort, default, (5150, SmithLane.Lower), (5199, SmithLane.Upper))));
            Assert.Equal(SmithLane.Lower, Lane(Award(5200, default, default, (5150, SmithLane.Upper), (5160, SmithLane.Lower))));
            Assert.Equal(SmithLane.Lower, Lane(Award(5200, lowerIsShort, default, (5139, SmithLane.Upper))));
            Assert.Equal(SmithLane.Lower, Lane(Award(5200, lowerIsShort, default, (5200, SmithLane.Upper))));

            // No ping: the least road left of the winner's own team. No minion counts as endless, equal goes to upper.
            Assert.Equal(SmithLane.Lower, Lane(Award(5200, lowerIsShort, new RoadsLeft(100, 9000))));
            Assert.Equal(SmithLane.Upper, Lane(Award(5200, new RoadsLeft(100, 9000), lowerIsShort)));
            Assert.Equal(SmithLane.Lower, Lane(Award(5200, new RoadsLeft(null, 90_000), default)));
            Assert.Equal(SmithLane.Upper, Lane(Award(5200, new RoadsLeft(90_000, null), default)));
            Assert.Equal(SmithLane.Upper, Lane(Award(5200, new RoadsLeft(500, 500), default)));
            Assert.Equal(SmithLane.Upper, Lane(Award(5200, new RoadsLeft(null, null), default)));

            // A ping before an interruption is forgotten.
            var again = Kneeling().Step(Hero(1, 0, 1000, f: true, ping: SmithLane.Lower)).Step(Hero(1, 0, 1000, stops: ClaimBreak.LetGo))
                .Step(Hero(1, 0, 1000, f: true)).Until(5100, Hero(1, 0, 1000));
            Assert.Equal(SmithLane.Upper, Lane(again));

            Assert.Throws<ArgumentOutOfRangeException>(() => new RoadsLeft(-1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RoadsLeft(0, -1));
        }

        [Fact]
        public void Mirror_and_state()
        {
            // Matches full of nonsense, and the same ones with the teams and the sides of the map swapped.
            var states = new Dictionary<string, ulong>();
            var winners = new int[2];
            int shared = 0;
            for (int seed = 1; seed <= 6; seed++)
            {
                var random = new Random(seed);
                SmithState state = default, mirrored = default;
                var places = new Vec2[6];
                int blockOn = -1;
                for (int tick = 4000; tick < 22_000; tick++)
                {
                    if (tick % 45 == 0)
                        for (int i = 0; i < 6; i++) places[i] = new Vec2(random.Next(-2400, 2401), random.Next(-2400, 2401));
                    // Often several on one tick, and then of both teams.
                    int presses = random.Next(20) == 0 ? random.Next(1, 64) : 0;
                    var heroes = new SmithHero[6];
                    for (int i = 0; i < 6; i++)
                    {
                        heroes[i] = Hero(i + 1, places[i].X, places[i].Y, random.Next(500) > 0, (presses & 1 << i) != 0,
                            random.Next(200) == 0 ? (ClaimBreak)random.Next(1, 6) : ClaimBreak.None,
                            random.Next(40) == 0 ? (SmithLane)random.Next(1, 3) : (SmithLane?)null);
                    }
                    var swapped = heroes.Select(Swap).OrderBy(h => h.Id).ToArray();
                    var blue = new RoadsLeft(random.Next(3) == 0 ? (int?)null : random.Next(4), random.Next(4));
                    var red = new RoadsLeft(random.Next(4), random.Next(3) == 0 ? (int?)null : random.Next(4));

                    Both(s => s.Strike(tick, heroes), s => s.Strike(tick, swapped));
                    if (state.WaveIsOpen && blockOn < tick - 100) blockOn = random.Next(4) == 0 ? tick + 50 : tick + 5;
                    if (tick == blockOn)
                    {
                        var by = heroes[random.Next(6)];
                        var aim = new Vec2(random.Next(1, 9000), random.Next(-9000, 9000));
                        var other = Swap(by);
                        Both(s => s.Block(tick, by.Id, by.Place, Direction.From(aim)),
                            s => s.Block(tick, other.Id, other.Place, Direction.From(Swap(aim))));
                    }
                    Both(s => s.Claim(tick, heroes, blue, red), s => s.Claim(tick, swapped, red, blue));
                }

                void Both(Func<SmithState, SmithTurn> play, Func<SmithState, SmithTurn> playSwapped)
                {
                    var saved = state;
                    ulong before = Checksum(saved);
                    SmithTurn turn = play(state), other = playSwapped(mirrored);
                    // Of one moment the lowest id comes first, on both sides of the mirror.
                    if (turn.Events.Count + other.Events.Count > 0)
                        Assert.Equal(turn.Events.Select(e => Numbers(e, true)).OrderBy(n => (n.Item1, n.Item2)), other.Events.Select(e => Numbers(e, false)).OrderBy(n => (n.Item1, n.Item2)));
                    foreach (var e in turn.Events)
                        if (e.Kind == Claimed) winners[(int)e.Team!.Value]++;
                    if (turn.Events.Count(e => e.Kind == Claimed) == 2) shared++;

                    // A save is not touched by what comes after it, and goes on in the same way.
                    Assert.Equal(before, Checksum(saved));
                    Assert.Equal(Checksum(turn.Next), Checksum(play(saved).Next));
                    state = turn.Next;
                    mirrored = other.Next;
                    if (turn.Events.Count > 0) states[Dump(state)] = Checksum(state); // slow, so not for every tick
                }
            }
            Assert.True(winners[0] >= 5 && winners[1] >= 5 && shared > 0, $"Too few claims: {winners[0]} and {winners[1]}, {shared} shared.");

            // States that differ in one thing only.
            foreach (var ping in new[] { (SmithLane?)null, SmithLane.Upper, SmithLane.Lower })
            foreach (int id in new[] { 1, 2, 4 })
            {
                var run = Kneeling().Until(5100).Step(Hero(id, 0, 0, f: true, ping: ping));
                states[Dump(run.State)] = Checksum(run.State);
                run.Until(5200, Hero(id, 0, 0));
                states[Dump(run.State)] = Checksum(run.State);
            }
            foreach (var (x, y) in new[] { (3000, 4000), (3000, -4000), (-3000, 4000) })
            {
                var line = new SmithRun(4500).Until(4621, Hero(1, x, y)).State;
                states[Dump(line)] = Checksum(line);
            }
            var open = new SmithRun(4500).Until(4655, Hero(1, 0, 5000)).State;
            foreach (int tick in new[] { 4655, 4656 })
            foreach (int id in new[] { 1, 2 })
            foreach (var place in new[] { new Vec2(1, 1), new Vec2(1, 2), new Vec2(2, 1) })
            foreach (var aim in new[] { new Vec2(1, 1), new Vec2(1, -1), new Vec2(-1, 1) })
            {
                var next = open.Block(tick, id, place, Direction.From(aim)).Next;
                states[Dump(next)] = Checksum(next);
            }

            // Different states, different checksums: no field is left out.
            Assert.True(states.Count > 200, $"Only {states.Count} states.");
            Assert.Equal(states.Count, states.Values.Distinct().Count());

        }

        private static ulong Checksum(SmithState state)
        {
            var hasher = new StateHasher();
            state.WriteTo(hasher);
            return hasher.Checksum;
        }

        private static Vec2 Swap(Vec2 place) => new Vec2(-place.X, place.Y);

        private static Team Swap(Team team) => team == Team.Blue ? Team.Red : Team.Blue;

        private static int SwapId(int id) => id == 0 ? 0 : id <= 3 ? id + 3 : id - 3;

        private static SmithHero Swap(SmithHero h) =>
            new SmithHero(SwapId(h.Id), Swap(h.Team), Swap(h.Place), h.IsAlive, h.PressesF, h.ClaimBreak, h.Ping);

        /// <summary>All of an event, as it is or with the sides swapped. Exact: not one millionth of a direction may differ.</summary>
        private static (SmithEventKind, int, Team?, Vec2, int, int, ClaimBreak, SmithLane?) Numbers(SmithEvent e, bool swap) => swap
            ? (e.Kind, SwapId(e.HeroId), e.Team.HasValue ? Swap(e.Team.Value) : (Team?)null, Swap(e.Place), -e.Direction.X, e.Direction.Y, e.ClaimBreak, e.Lane)
            : (e.Kind, e.HeroId, e.Team, e.Place, e.Direction.X, e.Direction.Y, e.ClaimBreak, e.Lane);

        /// <summary>Every public property and field, down to plain numbers, so that a new one is in here by itself.</summary>
        private static string Dump(object? value)
        {
            if (value == null) return "-";
            if (value is IEnumerable list) return "[" + string.Join(" ", list.Cast<object>().Select(Dump)) + "]";
            var type = value.GetType();
            if (type.IsPrimitive || type.IsEnum) return value.ToString()!;
            const BindingFlags Own = BindingFlags.Public | BindingFlags.Instance;
            var parts = type.GetProperties(Own).Where(p => p.Name != nameof(Vec2.LengthSquared) && p.Name != nameof(Vec2.Length)).Select(p => Dump(p.GetValue(value)))
                .Concat(type.GetFields(Own).Select(f => Dump(f.GetValue(value))));
            return "(" + string.Join(",", parts) + ")";
        }
    }
}
