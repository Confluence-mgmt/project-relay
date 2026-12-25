using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using Relay.Sim;
using Relay.Tools.Matrix;

namespace Relay.Tools.Tests.Matrix
{
    public class MatrixTests
    {
        private const string AcceptIt = "If this change is wanted: dotnet run -c Release --project Tools/Relay.Tools -- matrix accept, and commit what it writes.";

        /// <summary>
        /// The real heroes, but only where both stand well apart from every edge. The whole table is played by the command, in Release: here in Debug it
        /// would take more than a minute.
        /// </summary>
        private static readonly Lazy<IReadOnlyList<PairResult>> Plain = new(() => Pairs.PlayAll(Roster.All, only: s => s == new Scene(s.DistanceMm)));

        /// <summary>A whole table of its own, small enough: two dragons, whose flags are the shot of a dead one and more.</summary>
        private static readonly IReadOnlyList<MatrixHero> Dragons = new[] { Hero("dragon", new BasicAttackDef(100, 4_000, 30, 6, 3_000)) };
        private static readonly Lazy<IReadOnlyList<PairResult>> OfDragons = new(() => Pairs.PlayAll(Dragons));

        private static string Page() => File.ReadAllText(Path.Combine(Known.Root(), Known.PagePath));
        private static string[] Stored() => File.ReadAllLines(Path.Combine(Known.Root(), Known.Path));

        private static readonly BasicAttackDef Jab = new BasicAttackDef(100, 2_000, 30, 6, 0);

        private static MatrixHero Hero(string id = "plain", BasicAttackDef? basic = null, AbilityDef? q = null, AbilityDef? w = null, AbilityDef? e = null, AbilityDef? r = null, int hp = 1_000) =>
            new MatrixHero(id, new HeroDef(hp, 5_000, 500, basic ?? Jab, q, w, e, r));

        private static readonly MatrixHero SlowFist = new MatrixHero("slow fist", new HeroDef(1_000, 3_000, 500, new BasicAttackDef(100, 2_000, 40, 20, 0)));

        private static AbilityDef Strike(int tick, int damage = 100, int control = 0, int range = 2_500, HitStatus? status = null, DashDef? dash = null) =>
            new AbilityDef(200, control == 0 ? tick + 6 : control, strikes: new StrikeDef(tick, 1, 0, damage, range, 40, status), dash: dash);

        private static AbilityDef Guard(int window = 6, int control = 0) => new AbilityDef(200, control, guard: new GuardDef(window, 60));

        // 1.

        [Fact]
        public void Every_pair()
        {
            // Every button of everyone against every one of everyone, himself included, once.
            var names = Plain.Value.Select(p => p.Name).ToList();
            int expected = 0;
            foreach (var a in Roster.All)
                foreach (var b in Roster.All)
                    foreach (var pressA in Press.Of(a.Def))
                        foreach (var pressB in Press.Of(b.Def))
                        {
                            expected++;
                            string name = $"{a.Id} {pressA.Name} x {b.Id} {pressB.Name}", turned = $"{b.Id} {pressB.Name} x {a.Id} {pressA.Name}";
                            Assert.Equal(1, names.Count(n => n == name || n == turned));
                        }
            Assert.True(expected >= 11 * 11);
            Assert.Equal(new[] { "basic", "Q", "W", "E", "E away", "R" }, Press.Of(JinwooKit.Practice).Select(p => p.Name));
            Assert.All(Plain.Value, p => Assert.True(p.Tally.Meetings > 0));

            // At every offset at which the two can meet, both ways: from before the other's button is over until his own is.
            var pair = Plain.Value.Single(p => p.Name == "jinwoo Q x braum W");
            Assert.Equal((-61, 58), Pairs.Offsets(pair));
            int plain = Scene.All(pair.A, pair.PressA, pair.B, pair.PressB).Count(s => s == new Scene(s.DistanceMm));
            Assert.Equal((58 + 61 + 1) * plain, pair.Tally.Meetings);

            // A Dragon Kick at the end of its range lands on 36, so its pairs go on until then.
            Assert.True(Pairs.Offsets(Plain.Value.Single(p => p.Name == "jinwoo R x braum W")).Last >= 36);
        }

        [Fact]
        public void A_new_hero_joins_by_his_numbers()
        {
            var archer = Hero("archer", new BasicAttackDef(70, 7_000, 26, 6, 22_000), e: new AbilityDef(300, 9, dash: new DashDef(0, 8, 3_800)));
            var pairs = Pairs.List(new[] { Roster.All[0], archer });
            Assert.Equal(6 * 7 / 2 + 6 * 3 + 3 * 4 / 2, pairs.Count);
            var pair = pairs.Single(p => p.Name == "jinwoo W x archer basic");
            Pairs.Play(pair);
            Assert.True(pair.Tally.Blocked[1] > 0);
            Assert.True(pair.Tally.Damage[1] > 0);
            // Scenes at the end of his reach too, not only at that of the others.
            Assert.Contains(Scene.All(pair.A, pair.PressA, pair.B, pair.PressB), s => s.DistanceMm == 7_000);
        }

        [Fact]
        public void One_meeting_is_the_real_match()
        {
            // SPEC sections 11, 12 and 14 by hand. Jinwoo's punch lands on 6 and Braum's on 9.
            // 100 against 35 armor is 74, and 92 against 25 is 74 too (STATS.md).
            MatrixHero jinwoo = Roster.All[0], braum = Roster.All[1];
            Press basic = Press.Of(jinwoo.Def)[0], q = Press.Of(jinwoo.Def)[1], sweep = Press.Of(braum.Def)[1], shoulder = Press.Of(braum.Def)[3];
            var trade = Exchange.Play(jinwoo, basic, braum, basic, new Scene(1_800), 0);
            Assert.Equal(new[] { (6, 0, 74), (9, 1, 74) }, Damages(trade));

            // Sweep three ticks after the press of Hundred Fists: five fists, one Sweep.
            var fists = Exchange.Play(jinwoo, q, braum, sweep, new Scene(1_800), 3);
            Assert.Equal(new[] { (5, 0, 41), (9, 1, 124), (14, 0, 41), (23, 0, 41), (32, 0, 41), (48, 0, 148) }, Damages(fists));

            // Before the first one: the offset counts the other way, and tick 0 is always the first press.
            Assert.Equal(new[] { 3, 0 }, Exchange.Play(jinwoo, q, braum, sweep, new Scene(1_800), -3).PressTicks);

            // Shoulder from 3 m meets him on its tick 7. The fist of that same tick still counts, and then the stun ends the flurry.
            var stopped = Exchange.Play(jinwoo, q, braum, shoulder, new Scene(3_000), 7);
            Assert.True(stopped.WasStopped(0));
            Assert.Equal(new[] { (14, 0, 41), (14, 1, 77) }, Damages(stopped));

            static IEnumerable<(int, int, int)> Damages(Exchange e) => e.Moments.Where(m => m.Kind == SimEventKind.Damage).Select(m => (m.Tick, m.By, m.Amount));
        }

        [Fact]
        public void Frame_advantage()
        {
            var hits = FrameData.Hits(Roster.All);
            HitRow Of(string hero, string press, int number = 1) => hits.Single(h => h.Hero.Id == hero && h.Press.Name == press && h.Number == number);

            // The last fist lands on 48 and he is held through 56. The foe acts on 49.
            Assert.Equal((48, -8, -8), (Of("jinwoo", "Q", 5).FirstTick, Of("jinwoo", "Q", 5).LeastAhead, Of("jinwoo", "Q", 5).MostAhead));
            // In these 8 ticks Braum's Sweep lands on its tick 6, and no blow that takes longer.
            Assert.Contains("braum Q", Of("jinwoo", "Q", 5).FoeThen);
            Assert.DoesNotContain("braum Q", Of("braum", "Q").FoeThen);
            // Further away only the cross reaches, and it is still the fifth.
            Assert.Equal((5, 5), (Of("jinwoo", "Q").FirstTick, Of("jinwoo", "Q").LastTick));
            // Shoulder moves on its ticks 3 to 11. The stun holds for 14 ticks after that of the hit, and Braum's recovery for 5 (ruling R71).
            Assert.Equal((3, 11, 9, 9), (Of("braum", "E").FirstTick, Of("braum", "E").LastTick, Of("braum", "E").LeastAhead, Of("braum", "E").MostAhead));
            // A held block holds nobody: he may leave it at any time. Kite cannot shoot until her spin is over, 14 ticks later if the blow met its first one (T-105).
            Assert.Equal(new[] { ("jinwoo", (0, 0)), ("braum", (0, 0)), ("kite", (0, 14)) }, Of("jinwoo", "basic").Blocked.Select(b => (b.Hero, b.Ahead!.Value)));
        }

        [Fact]
        public void Who_can_still_hit_someone_who_walks_away()
        {
            // His blow comes on 16, and he may be 350 mm out of reach then. Someone as fast as he is stays only the one step ahead that he began with.
            var fist = new BasicAttackDef(100, 2_000, 30, 16, 0);
            var slow = new MatrixHero("slow", new HeroDef(1_000, 3_500, 500, fist));
            var fast = new MatrixHero("fast", new HeroDef(1_000, 6_000, 500, fist)); // 3,400 mm in that time, and he steps 1,867 after him
            var rows = FrameData.Chases(new[] { slow, fast });
            Assert.Equal(new[] { 2_000, 0 }, rows[0].FurthestMm);

            // The flag finds the same by itself, for either side: the one who is too fast walks out of it.
            Flag[] Of(MatrixHero a, MatrixHero b)
            {
                var pair = Pairs.List(new[] { a, b }).Single(p => p.Name == $"{a.Id} basic x {b.Id} basic");
                Pairs.Play(pair);
                return pair.Flags.Where(f => f.Kind == FlagKind.WalksOutOfIt).ToArray();
            }
            var found = Of(slow, fast);
            Assert.NotEmpty(found);
            Assert.All(found, f => Assert.Equal((0, 0, 16), (f.Side, f.Offset, f.Tick)));
            Assert.Contains(found, f => f.Scene.DistanceMm == 2_000 && f.Amount is > 1_500 and < 1_570);
            Assert.All(Of(fast, slow), f => Assert.Equal(1, f.Side));
            Assert.Equal(found.Length, Of(fast, slow).Length);
            Assert.Empty(Of(slow, new MatrixHero("other", slow.Def)));
        }

        // 2.

        /// <summary>For each flag two buttons that must show it. Null stages are the real rules: then the numbers alone are to blame.</summary>
        private static (MatrixHero A, string PressA, MatrixHero B, string PressB, Func<StageSet>? Stages) Planted(FlagKind kind)
        {
            var plain = Hero();
            var stunner = Hero("stunner", q: Strike(5, control: 6, status: new HitStatus(StatusKind.Stun, 0, 20)));
            var dasher = Hero("dasher", e: new AbilityDef(200, 7, dash: new DashDef(0, 7, 4_500)));
            switch (kind)
            {
                case FlagKind.HitFromTheDead:
                    return (plain, "basic", plain, "basic", PlantedStages.Before((world, tick) =>
                    {
                        HeroState a = world.Heroes[0], b = world.Heroes[3];
                        if (!a.IsAlive && b.IsAlive) tick.Hits.Add(new PendingHit(1, a.EntityId, b.EntityId, 1));
                        if (!b.IsAlive && a.IsAlive) tick.Hits.Add(new PendingHit(1, b.EntityId, a.EntityId, 1));
                    }));
                case FlagKind.HitOnTheDead:
                    return (plain, "basic", plain, "basic", PlantedStages.After((world, tick) =>
                    {
                        if (!world.Heroes[0].IsAlive) tick.AddEvent(world, SimEventKind.StatusApplied, 1, world.Heroes[3].EntityId, world.Heroes[0].EntityId, (int)StatusKind.Slow);
                    }));
                case FlagKind.EffectWithoutCause:
                    return (plain, "basic", plain, "basic", PlantedStages.Before((world, tick) =>
                    {
                        if (world.Tick == 0) tick.Hits.Add(new PendingHit(1, world.Heroes[0].EntityId, world.Heroes[3].EntityId, 1));
                    }));
                case FlagKind.StuckInEachOther:
                    return (plain, "basic", plain, "basic", PlantedStages.After((world, tick) =>
                    {
                        if (world.Tick == 3) world.Heroes[0].Position = world.Heroes[3].Position + new Vec2(300, 0);
                    }));
                case FlagKind.SeatDecides:
                    return (plain, "basic", plain, "basic", PlantedStages.Before((world, tick) =>
                    {
                        // Who sits first is first: the other blow of the same tick is lost.
                        if (tick.Hits.Count == 2) tick.Hits.RemoveAt(1);
                    }));
                case FlagKind.BothLost:
                    // They pass each other and both strike into the empty air.
                    var charger = Hero("charger", new BasicAttackDef(100, 3_200, 30, 6, 0), q: Strike(6, range: 1_500, dash: new DashDef(0, 5, 2_200)));
                    return (charger, "Q", charger, "Q", null);
                case FlagKind.OneTickDecides:
                    return (Hero("heavy", q: Strike(12, damage: 300)), "Q", Hero("needle", w: Guard(window: 1)), "W", null);
                case FlagKind.HitWithoutWarning:
                    return (Hero("sudden", q: Strike(2)), "Q", plain, "basic", null);
                case FlagKind.ShotFromTheGrave:
                    return (Hero("slow shot", new BasicAttackDef(100, 6_000, 30, 6, 4_000)), "basic", plain, "basic", null);
                case FlagKind.StunNotFelt:
                    return (Hero("tickler", q: Strike(5, status: new HitStatus(StatusKind.Stun, 0, 4))), "Q", plain, "basic", null);
                case FlagKind.SlowNotFelt:
                    return (Hero("breeze", q: Strike(5, status: new HitStatus(StatusKind.Slow, 2_000, 3))), "Q", plain, "basic", null);
                case FlagKind.StunLeadsNowhere:
                    return (Hero("tired", q: Strike(5, control: 24, status: new HitStatus(StatusKind.Stun, 0, 20))), "Q", plain, "basic", null);
                case FlagKind.DashThrowsHim:
                case FlagKind.ShovedWithoutAHit:
                    // As it was before ruling R69: whoever dashes pushes the one in his way.
                    return (dasher, "E", plain, "basic", PlantedStages.After((world, tick) =>
                    {
                        HeroState a = world.Heroes[0], b = world.Heroes[3];
                        if (a.Cast.HasValue && (a.Position - b.Position).LengthSquared < 1_100L * 1_100) b.Position += new Vec2(300, 0);
                    }));
                case FlagKind.BlockCostsMore:
                    return (Hero("quick", new BasicAttackDef(20, 2_000, 10, 3, 0), q: Strike(6)), "basic", Hero("statue", w: Guard(control: 40)), "W", null);
                case FlagKind.WalksOutOfIt:
                    // His blow takes 20 ticks. The other one walks 3.5 m meanwhile, and he steps only 2 m after him.
                    return (SlowFist, "basic", plain, "basic", null);
                case FlagKind.CaughtInAWall:
                    // As if nobody had to make room: whoever stands where it rises is put back into it.
                    return (Hero("mason", r: new AbilityDef(200, 12, wall: new WallDef(6, 30, 4_000, 500, 5_000))), "R", plain, "basic", PlantedStages.After((world, tick) =>
                    {
                        foreach (var wall in world.Ramparts)
                            if (wall.IsUp(world.Tick) && world.Heroes[3].IsAlive) world.Heroes[3].Position = wall.Place;
                    }));
                case FlagKind.OrderEaten:
                    // As it was before ruling R73: any press in a stun is refused.
                    return (stunner, "Q", Hero("guard", w: Guard()), "W", PlantedStages.After((world, tick) =>
                    {
                        HeroState b = world.Heroes[3];
                        if (!b.BufferedCast.HasValue) return;
                        b.BufferedCast = null;
                        tick.CastRefusals.Add(new CastRefusal(b.Seat, 1, CastRefusalReason.Disabled));
                    }));
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        public static IEnumerable<object[]> Kinds() => Enum.GetValues<FlagKind>().Select(k => new object[] { k });

        [Theory]
        [MemberData(nameof(Kinds))]
        public void Flags_what_is_planted(FlagKind kind)
        {
            var (a, pressA, b, pressB, stages) = Planted(kind);
            var pair = Pairs.List(new[] { a, b }).First(p => p.Name == $"{a.Id} {pressA} x {b.Id} {pressB}");
            Pairs.Play(pair, stages);
            Assert.Contains(pair.Flags, f => f.Kind == kind);
            Assert.NotEmpty(MatrixPage.Example(CauseGroup.Of(new[] { pair }).First(g => g.Kind == kind).All));

            // The real rules never do the first eight, whatever the numbers are.
            if (stages == null) Assert.Equal("", string.Join(", ", pair.Flags.Where(f => f.IsBroken).Take(3)));
            else Assert.True(Flags.IsBroken(kind));
        }

        /// <summary>What the rehearsal leaves out: with half of the matches it finds every flag but those of the seats, and these still in the first scene.</summary>
        [Theory]
        [MemberData(nameof(Kinds))]
        public void One_seat_is_enough_for_everything_else(FlagKind kind)
        {
            var (a, pressA, b, pressB, stages) = Planted(kind);
            PairResult Play(bool bothSeats)
            {
                var pair = Pairs.List(new[] { a, b }).First(p => p.Name == $"{a.Id} {pressA} x {b.Id} {pressB}");
                Pairs.Play(pair, stages, bothSeats: bothSeats);
                return pair;
            }
            PairResult all = Play(true), half = Play(false);
            Assert.Equal(all.Flags.Where(f => f.Kind != FlagKind.SeatDecides), half.Flags.Where(f => f.Kind != FlagKind.SeatDecides));
            Assert.Equal(all.Fingerprint, half.Fingerprint);
            if (kind == FlagKind.SeatDecides) Assert.Contains(half.Flags, f => f.Kind == FlagKind.SeatDecides);
            Assert.InRange(half.Played, 1, all.Played * 2 / 3);
        }

        [Fact]
        public void Says_nothing_about_what_is_fine()
        {
            // An honest punch, an honest strike with a stun that is worth something, and a guard that lets go at once.
            var honest = Hero("honest", q: Strike(8, control: 12, status: new HitStatus(StatusKind.Stun, 0, 24)), w: Guard(window: 8));
            var pairs = Pairs.List(new[] { honest });
            foreach (var pair in pairs) Pairs.Play(pair);
            Assert.Empty(pairs.Where(p => p.PressA.Name != "Q" && p.PressB.Name != "Q").SelectMany(p => p.Flags));
            Assert.All(pairs.SelectMany(p => p.Flags), f => Assert.Contains(f.Kind, new[] { FlagKind.OrderEaten, FlagKind.OneTickDecides }));
        }

        /// <summary>Each of these comes long after an honest press, and has its cast id or none. An older press explains none of them.</summary>
        [Fact]
        public void An_older_press_explains_nothing()
        {
            Action<WorldState, TickData> On(int tick, Action<WorldState, TickData, HeroState, HeroState> mistake) => (world, data) =>
            {
                if (world.Tick == tick) mistake(world, data, world.Heroes[0], world.Heroes[3]);
            };
            PendingHit Hit(int castId, HeroState from, HeroState to) => new PendingHit(castId, from.EntityId, to.EntityId, 10);
            void Event(WorldState world, TickData data, SimEventKind kind, int castId, HeroState from, HeroState to, int amount = 0) => data.AddEvent(world, kind, castId, from.EntityId, to.EntityId, amount);

            // Cast 1 is the Q of the first one. It strikes on 5 and holds him to 30. Cast 2 is the guard of the other, pressed on 1 or later.
            var mistakes = new (string What, Func<StageSet> Stages, int Tick)[]
            {
                ("a hit with the id of the press, long after it", PlantedStages.Before(On(20, (w, t, a, b) => t.Hits.Add(Hit(1, a, b)))), 20),
                ("a hit with an id that nobody has", PlantedStages.Before(On(20, (w, t, a, b) => t.Hits.Add(Hit(99, a, b)))), 20),
                ("a hit of the one who only guards", PlantedStages.Before(On(20, (w, t, a, b) => t.Hits.Add(Hit(2, b, a)))), 20),
                ("the same blow twice", PlantedStages.Before(On(5, (w, t, a, b) => t.Hits.Add(Hit(1, a, b)))), 5),
                ("a stun without a blow", PlantedStages.After(On(12, (w, t, a, b) => Event(w, t, SimEventKind.StatusApplied, 1, a, b, (int)StatusKind.Stun))), 12),
                ("a cast that is cancelled without a stun", PlantedStages.After(On(12, (w, t, a, b) => Event(w, t, SimEventKind.CastCancelled, 1, a, a))), 12),
                ("a windup that is cancelled without a reason", PlantedStages.After(On(12, (w, t, a, b) => Event(w, t, SimEventKind.AttackCancelled, 1, a, b))), 12),
                ("a cast that is just gone", PlantedStages.After(On(12, (w, t, a, b) => a.Cast = null)), 12),
                ("a strike that nobody was told of", PlantedStages.Before(On(5, (w, t, a, b) => t.Events.RemoveAll(e => e.Kind == SimEventKind.CastReleased))), 5),
            };
            var striker = Hero("striker", q: Strike(5, control: 30));
            var guard = Hero("guard", w: Guard());
            foreach (var (what, stages, tick) in mistakes)
            {
                Exchange Play(Func<StageSet>? s) => Exchange.Play(striker, Press.Of(striker.Def)[1], guard, Press.Of(guard.Def)[1], new Scene(1_500), 10, stages: s);
                var honest = Play(null);
                Assert.DoesNotContain(Flags.Of(honest, honest, honest, 10), f => f.Kind == FlagKind.EffectWithoutCause);
                var found = Flags.Of(Play(stages), honest, honest, 10).Where(f => f.Kind == FlagKind.EffectWithoutCause).ToList();
                Assert.True(found.Any(f => f.Tick == tick), $"{what}: found on {string.Join(", ", found.Select(f => f.Tick))}");
            }

            // Its one blow, but on a tick that is none of its own: the real one went past, because he stood too far away. And its one blow on the right
            // tick, but after a stun has ended the cast.
            foreach (var (distance, stages, tick) in new[]
            {
                (4_000, PlantedStages.Before(On(20, (w, t, a, b) => t.Hits.Add(Hit(1, a, b)))), 20),
                (4_000, PlantedStages.Before((w, t) =>
                {
                    if (w.Tick == 2) w.Heroes[0].Statuses = new[] { new Status(StatusKind.Stun, 4, 0, 12) };
                    if (w.Tick == 5) t.Hits.Add(Hit(1, w.Heroes[0], w.Heroes[3]));
                }), 5),
            })
            {
                var e = Exchange.Play(striker, Press.Of(striker.Def)[1], guard, null, new Scene(distance), 0, stages: stages);
                Assert.Equal(1, e.Count(0, SimEventKind.Damage));
                Assert.Equal(new[] { tick }, Flags.Of(e, e, e, 0).Where(f => f.Kind == FlagKind.EffectWithoutCause).Select(f => f.Tick));
            }

            // A basic whose blow is lost, and one that is gone in the middle of its windup.
            foreach (var (stages, tick) in new[] { (PlantedStages.Before(On(6, (w, t, a, b) => t.Hits.Clear())), 6), (PlantedStages.After(On(3, (w, t, a, b) => (a.Windup, a.Order) = (null, OrderKind.None))), 3) })
            {
                var e = Exchange.Play(striker, Press.Of(striker.Def)[0], guard, null, new Scene(1_500), 0, stages: stages);
                Assert.Contains(Flags.Of(e, e, e, 0), f => f.Kind == FlagKind.EffectWithoutCause && f.Tick == tick);
            }
        }

        [Fact]
        public void The_fingerprint_sees_everything_a_player_does()
        {
            var striker = Hero("striker", q: Strike(5, status: new HitStatus(StatusKind.Stun, 0, 12)));
            var guard = Hero("guard", w: new AbilityDef(200, 0, guard: new GuardDef(6, 60, 50, 1_000, 4_000, 100)));
            ulong Print(int offset, Action<WorldState, TickData, HeroState, HeroState>? mistake = null)
            {
                var stages = mistake == null ? null : PlantedStages.After((world, tick) =>
                {
                    if (world.Tick == 6) mistake(world, tick, world.Heroes[0], world.Heroes[3]);
                });
                var hasher = new StateHasher();
                Exchange.Play(striker, Press.Of(striker.Def)[1], guard, Press.Of(guard.Def)[1], new Scene(1_500), offset, stages: stages).WriteTo(hasher);
                return hasher.Checksum;
            }

            // Blocked on 5 (offset 3): the bonus and how long it lasts. Not blocked, with a press in the stun (offset 9): the stun and the refusal.
            foreach (var (offset, mistake) in new (int, Action<WorldState, TickData, HeroState, HeroState>)[]
            {
                (3, (w, t, a, b) => b.DamageBuff = new DamageBuff(b.DamageBuff!.Value.BonusBp + 1_000, b.DamageBuff.Value.EndTick)),
                (3, (w, t, a, b) => b.DamageBuff = new DamageBuff(b.DamageBuff!.Value.BonusBp, b.DamageBuff.Value.EndTick - 1)),
                (9, (w, t, a, b) => b.Statuses = new[] { new Status(StatusKind.Stun, 1, 0, b.Statuses[0].EndTick - 1) }),
                (9, (w, t, a, b) => b.Statuses = b.Statuses.Append(new Status(StatusKind.Slow, 1, 1_000, 30)).ToArray()),
                (9, (w, t, a, b) => t.CastRefusals.Add(new CastRefusal(b.Seat, 1, CastRefusalReason.Busy))),
                (9, (w, t, a, b) => b.Position += new Vec2(1, 0)),
                (9, (w, t, a, b) => b.Hp--),
            })
                Assert.NotEqual(Print(offset), Print(offset, mistake));
            Assert.Equal(Print(9), Print(9, (_, _, _, _) => { }));
        }

        [Fact]
        public void The_seats_are_compared_by_place_too()
        {
            // Whoever sits in blue's seat stands one step further at the end, and nothing else is different.
            var plain = Hero();
            var stages = PlantedStages.After((world, tick) =>
            {
                if (world.Tick == 4) world.Heroes[0].Position += new Vec2(0, 30);
            });
            Press basic = Press.Of(plain.Def)[0];
            Exchange Play(bool swapped, Func<StageSet>? s) => Exchange.Play(plain, basic, plain, null, new Scene(1_500), 0, swapped, s);
            Assert.False(Play(false, stages).IsSameAs(Play(true, stages)));
            Assert.True(Play(false, null).IsSameAs(Play(true, null)));
        }

        [Fact]
        public void Scenes_walk_and_aim_beside()
        {
            var a = Roster.All[0];
            var b = Roster.All[1];
            var scenes = Scene.All(a, Press.Of(a.Def)[1], b, Press.Of(b.Def)[2]); // Hundred Fists has 40 degrees to each side, Brace 60
            foreach (int near in new[] { 1_800, 3_200 })
            {
                Assert.Equal(new[] { 40, 41 }, scenes.Where(s => s.DistanceMm == near && s.AimOff != 0).Select(s => s.AimOff));
                Assert.Equal(new[] { 60, 61 }, scenes.Where(s => s.DistanceMm == near && s.OtherAimOff != 0).Select(s => s.OtherAimOff));
                Assert.Equal(5, scenes.Count(s => s.DistanceMm == near && (s.Walk != Walk.Stands || s.OtherWalk != Walk.Stands)));
                Assert.Equal(2, scenes.Count(s => s.DistanceMm == near && s.Health != Health.Full));
            }
            // On the edge the guard still takes the punch, and one degree past it does not.
            var punch = Press.Of(a.Def)[0];
            Exchange Aims(int degrees) => Exchange.Play(a, punch, b, Press.Of(b.Def)[2], new Scene(1_800, OtherAimOff: degrees), 3);
            Assert.Equal((1, 0), (Aims(60).Count(0, SimEventKind.Blocked), Aims(61).Count(0, SimEventKind.Blocked)));

            // Another angle of a hero gives other scenes, so the fingerprint is another one even when every one of them ends the same.
            ulong Of(int degrees)
            {
                var wall = Hero("wall", w: new AbilityDef(200, 0, guard: new GuardDef(6, degrees)));
                var pair = Pairs.List(new[] { Hero(), wall }).Single(p => p.Name == "plain basic x wall W");
                Pairs.Play(pair);
                return pair.Fingerprint;
            }
            Assert.NotEqual(Of(60), Of(59));
        }

        [Fact]
        public void The_edges_of_the_rules()
        {
            // 74 of damage hang on one tick, or 73.
            foreach (int damage in new[] { 73, 74 })
            {
                var pair = Pairs.List(new[] { Hero("heavy", q: Strike(12, damage: damage)), Hero("needle", w: Guard(window: 1)) }).Single(p => p.Name == "heavy Q x needle W");
                Pairs.Play(pair);
                Assert.Equal(damage == 74, pair.Flags.Any(f => f.Kind == FlagKind.OneTickDecides));
            }

            // Standing in each other by 20 mm is rounding, by 21 it is not. The same for a shove, and only before the first hit.
            FlagKind[] Moved(Action<WorldState> mistake)
            {
                var dasher = Hero("dasher", e: new AbilityDef(200, 7, dash: new DashDef(0, 7, 700)));
                var e = Exchange.Play(dasher, Press.Of(dasher.Def)[1], Hero(), null, new Scene(3_000), 0, stages: PlantedStages.After((world, tick) =>
                {
                    if (world.Tick == 6) mistake(world);
                }));
                return Flags.Of(e, e, e, 0).Select(f => f.Kind).ToArray();
            }
            foreach (int deep in new[] { 20, 21 })
                Assert.Equal(deep > 20, Moved(w => w.Heroes[3].Position = w.Heroes[0].Position + new Vec2(1_000 - deep, 0)).Contains(FlagKind.StuckInEachOther));
            foreach (int far in new[] { 20, 21 })
                Assert.Equal(far > 20, Moved(w => w.Heroes[3].Position += new Vec2(far, 0)).Contains(FlagKind.ShovedWithoutAHit));

            // He is pushed first and hit later: the hit does not excuse the push. The other way round it does.
            var rammer = Hero("rammer", q: Strike(4, control: 12, dash: new DashDef(0, 7, 700)));
            foreach (int pushedOn in new[] { 3, 6 })
            {
                var e = Exchange.Play(rammer, Press.Of(rammer.Def)[1], Hero(), null, new Scene(2_000), 0, stages: PlantedStages.After((world, tick) =>
                {
                    if (world.Tick == pushedOn) world.Heroes[3].Position += new Vec2(600, 0);
                }));
                Assert.Equal(1, e.Count(0, SimEventKind.Damage));
                Assert.Equal(pushedOn == 3, Flags.Of(e, e, e, 0).Any(f => f.Kind == FlagKind.ShovedWithoutAHit));
            }

            // 100 ms of warning is enough, one tick less is not. 200 ms of stun are felt, one tick less is not.
            Assert.DoesNotContain(FlagKind.HitWithoutWarning, KindsOf(Hero("q", q: Strike(3))));
            Assert.Contains(FlagKind.HitWithoutWarning, KindsOf(Hero("q", q: Strike(2))));
            Assert.DoesNotContain(FlagKind.StunNotFelt, KindsOf(Hero("q", q: Strike(5, status: new HitStatus(StatusKind.Stun, 0, 7)))));
            Assert.Contains(FlagKind.StunNotFelt, KindsOf(Hero("q", q: Strike(5, status: new HitStatus(StatusKind.Stun, 0, 6)))));

            // The stun ends on 5 + 20, a press on that tick beats every hit of it. The punch takes 6, so he must be free on 18.
            Assert.DoesNotContain(FlagKind.StunLeadsNowhere, KindsOf(Hero("q", q: Strike(5, control: 18, status: new HitStatus(StatusKind.Stun, 0, 20)))));
            Assert.Contains(FlagKind.StunLeadsNowhere, KindsOf(Hero("q", q: Strike(5, control: 19, status: new HitStatus(StatusKind.Stun, 0, 20)))));

            // The guard in it takes at most one press, so the foe mostly just stands there.
            static HashSet<FlagKind> KindsOf(MatrixHero hero)
            {
                var still = Hero("still", w: Guard(window: 1));
                var pair = Pairs.List(new[] { hero, still }).Single(p => p.Name == $"{hero.Id} Q x still W");
                Pairs.Play(pair);
                return pair.Flags.Select(f => f.Kind).ToHashSet();
            }
        }

        // 3.

        [Fact]
        public void Every_flag_has_a_verdict()
        {
            // The page of the real heroes: every row can be read and none is still open. That each is needed, and that no flag is without
            // one, only the whole table can tell: Nothing_changed_silently.
            var verdicts = Verdict.Read(Page().Split('\n'));
            Assert.NotEmpty(verdicts);
            Assert.DoesNotContain("**open**", Page());
            Assert.Throws<FormatException>(() => Verdict.Read(new[] { "| BothLost | a Q x b Q | | perhaps | why | show |" }));
            Assert.Throws<FormatException>(() => Verdict.Read(new[] { "| BothLost | a Q x b Q | | bug | why | |" }));

            // Without its row a flag is named, and a row about something that never happens is found.
            var groups = CauseGroup.Of(OfDragons.Value);
            Assert.Contains(groups, g => (g.Kind, g.Cause) == (FlagKind.ShotFromTheGrave, "dragon basic"));
            var all = groups.Select(g => new Verdict(g.Kind, g.Cause, g.Worst, "accepted")).ToList();
            Assert.Empty(Known.Unjudged(all, OfDragons.Value));
            foreach (var verdict in all) Assert.StartsWith($"no verdict yet: {verdict.Flag} | {verdict.Cause} | ", Assert.Single(Known.Unjudged(all.Where(v => v != verdict).ToList(), OfDragons.Value)));
            Assert.Equal(new[] { "does not happen any more, take the row out: SeatDecides | a x b" }, Known.Unjudged(all.Append(new Verdict(FlagKind.SeatDecides, "a x b", 0, "bug")).ToList(), OfDragons.Value));
        }

        [Fact]
        public void A_verdict_covers_its_cause_only()
        {
            // Two archers and a runner. One verdict for the arrow of the first holds against everyone.
            MatrixHero near = Hero("near", new BasicAttackDef(100, 4_000, 30, 6, 8_000)), slow = Hero("slow", new BasicAttackDef(100, 4_000, 30, 6, 4_000)), other = Hero("other");
            var pairs = Pairs.PlayAll(new[] { near, slow, other });
            var groups = CauseGroup.Of(pairs).Where(g => g.Kind == FlagKind.ShotFromTheGrave).ToList();
            Assert.Equal(new[] { "near basic", "slow basic" }, groups.Select(g => g.Cause).Order());
            var ofNear = groups.Single(g => g.Cause == "near basic");
            Assert.Equal(3, ofNear.Pairs.Count);
            Verdict UpTo(int amount) => new Verdict(FlagKind.ShotFromTheGrave, "near basic", amount, "accepted");
            Assert.Empty(ofNear.Open(new[] { UpTo(ofNear.Worst) }));

            // It says nothing about another button, and nothing about another flag of the same one.
            var ofSlow = groups.Single(g => g.Cause == "slow basic");
            Assert.StartsWith("no verdict yet: ShotFromTheGrave | slow basic | ", Assert.Single(ofSlow.Open(new[] { UpTo(99) })));
            Assert.False(UpTo(99).Covers(ofNear.All[0].Flag with { Kind = FlagKind.HitWithoutWarning }));

            // One case that is worse than what was judged shows up alone, with its pair.
            var worse = Pairs.List(new[] { near, other }).First(p => p.Name == "near basic x other basic");
            worse.Flags.Add(ofNear.All[0].Flag with { Amount = ofNear.Worst + 1 });
            var with = pairs.Where(p => p.Name != worse.Name).Append(worse).ToList();
            var verdicts = CauseGroup.Of(pairs).Select(g => new Verdict(g.Kind, g.Cause, g.Worst, "accepted")).ToList();
            string alone = Assert.Single(Known.Unjudged(verdicts, with));
            Assert.StartsWith($"goes beyond its verdict: ShotFromTheGrave | near basic | judged up to {ofNear.Worst} ticks after the death | near basic x other basic, ", alone);
            // Nor may a verdict promise more than what happens, or the next bad case would hide in it.
            Assert.StartsWith($"goes further than anything does, say {ofNear.Worst} ticks", Assert.Single(Known.Unjudged(verdicts.Select(v => v.Flag == FlagKind.ShotFromTheGrave && v.Cause == "near basic" ? UpTo(ofNear.Worst + 1) : v).ToList(), pairs)));

            // Where little is bad, less is beyond the verdict.
            var stun = new Flag(FlagKind.StunNotFelt, 0, new Scene(1_000), 0, 5, 3, "a Q");
            Assert.True(new Verdict(FlagKind.StunNotFelt, "a Q", 3, "accepted").Covers(stun));
            Assert.False(new Verdict(FlagKind.StunNotFelt, "a Q", 4, "accepted").Covers(stun));
            foreach (var kind in Enum.GetValues<FlagKind>())
            {
                bool isLess = kind is FlagKind.HitWithoutWarning or FlagKind.StunNotFelt or FlagKind.SlowNotFelt or FlagKind.StunLeadsNowhere;
                Assert.Equal((isLess, !isLess), (Flags.IsWorse(kind, 1, 2), Flags.IsWorse(kind, 2, 1)));
            }
            Assert.Throws<FormatException>(() => Verdict.Read(new[] { "| StunNotFelt | a Q | | bug | why | show |" }));
            Assert.Throws<FormatException>(() => Verdict.Read(new[] { "| StunNotFelt | a Q | 3 | bug | why | show |", "| StunNotFelt | a Q | 2 | bug | why | show |" }));
        }

        [Fact]
        public void Every_flag_knows_its_cause()
        {
            // A stun that is too short by itself, and a good one that meets someone who is busy for long anyway.
            string[] CausesOf(MatrixHero a, string pressA, MatrixHero b, string pressB, FlagKind kind)
            {
                var pair = Pairs.List(new[] { a, b }).First(p => p.Name == $"{a.Id} {pressA} x {b.Id} {pressB}");
                Pairs.Play(pair);
                return pair.Flags.Where(f => f.Kind == kind).Select(f => f.Cause).Distinct().Order().ToArray();
            }
            MatrixHero Stunner(int ticks) => Hero("stunner", q: Strike(5, status: new HitStatus(StatusKind.Stun, 0, ticks)));
            var busy = Hero("busy", q: Strike(5, control: 50));
            Assert.Equal(new[] { "stunner Q" }, CausesOf(Stunner(4), "Q", busy, "Q", FlagKind.StunNotFelt));
            Assert.Equal(new[] { "busy Q" }, CausesOf(Stunner(20), "Q", busy, "Q", FlagKind.StunNotFelt));
            Assert.Equal(new[] { "slow fist basic" }, CausesOf(SlowFist, "basic", Hero(), "basic", FlagKind.WalksOutOfIt));

            // 400 ms of stun leave 11 ticks after the hit, one less than two times what is felt: too short by itself. One tick more is not.
            Assert.Equal(new[] { "stunner Q" }, CausesOf(Stunner(12), "Q", busy, "Q", FlagKind.StunNotFelt));
            Assert.Equal(new[] { "busy Q" }, CausesOf(Stunner(13), "Q", busy, "Q", FlagKind.StunNotFelt));
            // Whoever blocked and is held by his own guard has that guard to thank for it, not the one who hits him.
            Assert.Equal(new[] { "statue W" }, CausesOf(Hero("quick", new BasicAttackDef(20, 2_000, 10, 3, 0), q: Strike(6)), "basic", Hero("statue", w: Guard(control: 40)), "W", FlagKind.BlockCostsMore));

            // Single ticks: a guard of one tick against a strike is the matter of these two buttons, while both only stand there.
            Assert.Contains("heavy Q x needle W", CausesOf(Hero("heavy", q: Strike(12, damage: 300)), "Q", Hero("needle", w: Guard(window: 1)), "W", FlagKind.OneTickDecides));

            // Up to three at an edge are one cause for all pairs, with a fourth the pair is a case of its own.
            foreach (int count in new[] { 3, 4 })
            {
                var pair = Pairs.List(new[] { Hero() })[0];
                for (int i = 0; i < count; i++) pair.Flags.Add(new Flag(FlagKind.OneTickDecides, -1, new Scene(1_800, Walk: Walk.Around), i, i, 100, Causes.Edge));
                Causes.OwnUpToTooMany(pair);
                Assert.All(pair.Flags, f => Assert.Equal(count == 3 ? Causes.Edge : pair.Name, f.Cause));
            }
        }

        /// <summary>Both charge into each other on the same tick. That is fair only when it costs both the same.</summary>
        [Theory]
        [InlineData(100, 15, true)]
        [InlineData(100, 90, false)]
        [InlineData(100, 16, false)]
        [InlineData(700, 15, false)]
        [InlineData(173, 15, true)] // less than one basic apart
        [InlineData(174, 15, false)]
        public void A_trade_is_fair_only_when_it_is_equal(int damage, int stun, bool isFair)
        {
            var bull = Hero("bull", e: new AbilityDef(360, 17, dash: new DashDef(3, 9, 4_000, new DashHitDef(damage, new HitStatus(StatusKind.Stun, 0, stun)))), hp: 2_000);
            var pair = Pairs.List(new[] { new MatrixHero("braum", WithoutStats(BraumKit.Hero)), bull }).Single(p => p.Name == "braum E x bull E");
            Pairs.Play(pair, only: s => s == new Scene(s.DistanceMm));
            var causes = pair.Flags.Where(f => f.Kind == FlagKind.OneTickDecides).Select(f => f.Cause).Distinct();
            Assert.Equal(new[] { isFair ? Causes.Together : pair.Name }, causes);

            // Nor does it become a graze when one of them aims beside and a few millimetres would change it.
            var e = Exchange.Play(pair.A, pair.PressA, pair.B, pair.PressB, new Scene(1_000, AimOff: 1), 0);
            Assert.Equal(isFair ? Causes.Together : pair.Name, Causes.OfOneTick(e, 100, _ => Nothing()));
        }

        [Fact]
        public void Only_a_death_on_the_same_tick_is_shared()
        {
            var late = Hero("late", new BasicAttackDef(100, 2_000, 30, 9, 0));
            var archer = Hero("archer", new BasicAttackDef(100, 4_000, 30, 6, 4_000));
            string Of(MatrixHero a, MatrixHero b, int died, int diedToo)
            {
                var e = Exchange.Play(a, Press.Of(a.Def)[0], b, Press.Of(b.Def)[0], new Scene(1_800, Health: Health.LastBlow), 0);
                Assert.Equal((died > 0, diedToo > 0), (e.DeathOf(0) < Exchange.Never, e.DeathOf(1) < Exchange.Never));
                return Causes.OfOneTick(e, 0, _ => e);
            }
            Assert.Equal(Causes.Together, Of(Hero(), Hero(), 1, 1));
            Assert.Equal("late basic x plain basic", Of(late, Hero(), 1, 0));
            Assert.Equal("plain basic x late basic", Of(Hero(), late, 0, 1));
            Assert.Equal("plain basic x archer basic", Of(Hero(), archer, 1, 1)); // his arrow comes after his death
        }

        /// <summary>A meeting with another result than any in which someone is hit.</summary>
        private static Exchange Nothing() => Exchange.Play(Hero(), null, Hero(), null, new Scene(3_000), 0);

        [Fact]
        public void An_edge_is_one_only_when_a_few_millimetres_change_it()
        {
            MatrixHero big = Hero("big", q: Strike(5, damage: 300)), small = Hero("small", q: Strike(5, damage: 100));
            Exchange At(Scene s) => Exchange.Play(big, Press.Of(big.Def)[1], small, Press.Of(small.Def)[1], s, 0);
            string Of(Scene s, Predicate<Scene> changes, int swing = 300) => Causes.OfOneTick(At(s), swing, n => changes(n) ? Nothing() : At(s));
            Scene walks = new Scene(1_800, Walk: Walk.Around), aims = new Scene(1_800, AimOff: 10), aimsToo = new Scene(1_800, OtherAimOff: 10);
            const string own = "big Q x small Q";

            // It is asked 50 mm nearer and further, and 2 degrees to both sides for whoever aims beside. Nothing else may be different then.
            foreach (var near in new[] { walks with { DistanceMm = 1_750 }, walks with { DistanceMm = 1_850 } }) Assert.Equal(Causes.Edge, Of(walks, n => n == near));
            foreach (int degrees in new[] { 8, 12 })
            {
                Assert.Equal(Causes.Edge, Of(aims, n => n == aims with { AimOff = degrees }));
                Assert.Equal(Causes.Edge, Of(aimsToo, n => n == aimsToo with { OtherAimOff = degrees }));
            }
            foreach (var scene in new[] { walks, aims, aimsToo }) Assert.Equal(own, Of(scene, _ => false));
            Assert.Equal(own, Of(new Scene(1_800), _ => true)); // both stand and aim well: that is no matter of millimetres

            // One whole button may hang on it, the bigger one of the two, and no more.
            Assert.Equal(own, Of(walks, _ => true, swing: 301));

            // A mistake that swallows a Sweep on one tick, and only while someone walks, deep inside of its reach. No few millimetres help there.
            var swallows = PlantedStages.Before((world, tick) =>
            {
                HeroState a = world.Heroes[0], b = world.Heroes[3];
                int beside = Math.Abs(a.Position.Y - b.Position.Y), along = Math.Abs(a.Position.X - b.Position.X);
                if (beside == 0 || beside * 2 > along) return;
                tick.Hits.RemoveAll(h => h.BaseDamage == 155 && (h.TargetId == a.EntityId ? a : b).Windup is AttackWindup w && world.Tick - w.StartTick == 3);
            });
            List<Flag> Single(string name, Func<StageSet>? stages)
            {
                var pair = Pairs.List(Roster.All).Single(p => p.Name == name);
                Pairs.Play(pair, stages, s => s.Walk != Walk.Stands || s.OtherWalk != Walk.Stands);
                return pair.Flags.Where(f => f.Kind == FlagKind.OneTickDecides).ToList();
            }
            var planted = Single("jinwoo basic x braum Q", swallows);
            Assert.Contains(planted, f => f.Scene.DistanceMm == 1_800);
            Assert.All(planted, f => Assert.Equal("jinwoo basic x braum Q", f.Cause));
            Assert.Equal(new[] { Causes.Edge }, Single("braum Q x kite E", null).Select(f => f.Cause)); // vaults out of the 3.2 m, a real one
        }

        [Fact]
        public void Never_even_a_blow_is_a_cause_of_its_own()
        {
            // His windup is gone each time, so he hits nobody who walks away. No verdict about a fist that lands too short speaks for that.
            var stages = PlantedStages.After((world, tick) =>
            {
                if (world.Tick == 3) (world.Heroes[0].Windup, world.Heroes[0].Order) = (null, OrderKind.None);
            });
            var pair = Pairs.List(new[] { Hero("a"), Hero("b") }).Single(p => p.Name == "a basic x b basic");
            Pairs.Play(pair, stages);
            var found = pair.Flags.Where(f => f.Kind == FlagKind.WalksOutOfIt && f.Side == 0).ToList();
            Assert.NotEmpty(found);
            Assert.All(found, f => Assert.Equal("a basic never strikes", f.Cause));
            var verdict = new Verdict(FlagKind.WalksOutOfIt, "a basic", 9_999, "accepted");
            Assert.All(found, f => Assert.False(verdict.Covers(f)));
        }

        // 4.

        /// <summary>
        /// Plays the whole table as the command does, against the stored fingerprints, the verdicts and the page. In Release, because that is
        /// six times as fast. The build is the one that the release server needs anyway.
        /// </summary>
        [Fact]
        public async Task Nothing_changed_silently()
        {
            string said = await Command("check");
            Assert.True(said.Contains("matrix: nothing changed"), $"{said}\n{AcceptIt}");
        }

        /// <summary>The three real heroes and three made up ones, before hero four really comes. The pairs of the real ones are in <see cref="Nothing_changed_silently"/>.</summary>
        [Fact]
        public async Task Ready_for_six()
        {
            string said = await Command("rehearse");
            var line = Regex.Match(said, @"6 heroes: 424 pairs with a new one, \d+ matches, (\d+) pairs with a flag, (\d+) verdicts to give, \d+ seconds, (\d+) on one core");
            Assert.True(line.Success, said);
            int Number(int group) => int.Parse(line.Groups[group].Value, CultureInfo.InvariantCulture);
            Assert.InRange(Number(1), 80, 424); // it is worth sorting
            Assert.True(Number(2) is > 0 and < 60, said);
            // 90 seconds on GitHub's machine, which has four cores. The other tests run at the same time, so the clock would measure them too.
            Assert.True(Number(3) < 90 * 4, said);
        }

        private static async Task<string> Command(string what)
        {
            var start = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet", $"run -c Release --project Tools/Relay.Tools -- matrix {what}")
            {
                WorkingDirectory = Known.Root(), RedirectStandardOutput = true, RedirectStandardError = true,
            };
            // What the test run has set for itself confuses a build.
            foreach (string name in start.Environment.Keys.Where(k => k.StartsWith("MSBUILD", StringComparison.OrdinalIgnoreCase) || k.StartsWith("VSTEST", StringComparison.OrdinalIgnoreCase)).ToList())
                start.Environment.Remove(name);
            using var process = Process.Start(start)!;
            var errors = process.StandardError.ReadToEndAsync();
            string said = await process.StandardOutput.ReadToEndAsync();
            await process.WaitForExitAsync();
            return $"{said}\n{await errors}";
        }

        [Fact]
        public void The_check_sees_what_people_change_by_hand()
        {
            var pairs = OfDragons.Value;
            string rows = string.Join('\n', CauseGroup.Of(pairs).Select(g => $"| {g.Kind} | {g.Cause} | {g.Worst} | accepted | why | show |"));
            string empty = $"{rows}\n{MatrixPage.Begin}\n{MatrixPage.End}\nThe end.";
            string page = MatrixPage.Put(empty, MatrixPage.Write(Dragons, pairs, Verdict.Read(empty.Split('\n'))));
            string[] stored = Known.Lines(pairs);
            List<string> Problems(string[] known, string p) => Known.Problems(known, p, Dragons, pairs);
            Assert.Empty(Problems(stored, page));

            // One number of the tables, one row of the verdicts, one stored fingerprint.
            Assert.Contains("| dragon basic x dragon basic | 0 / 0 |", page);
            Assert.Contains("is not what was played", Assert.Single(Problems(stored, page.Replace("| dragon basic x dragon basic | 0 / 0 |", "| dragon basic x dragon basic | 1 / 0 |"))));
            int worst = CauseGroup.Of(pairs).Single(g => g.Kind == FlagKind.ShotFromTheGrave).Worst;
            Assert.Contains(Problems(stored, page.Replace($"| ShotFromTheGrave | dragon basic | {worst} | accepted | why | show |\n", "")), p => p.StartsWith("no verdict yet: ShotFromTheGrave"));
            Assert.StartsWith("before:", Assert.Single(Problems(new[] { stored[0].Replace(" | damage", "0 | damage") }, page)));
            // Writing the tables again changes nothing, and the words of people stay as they are.
            Assert.Equal(page, MatrixPage.Put(page, MatrixPage.Write(Dragons, pairs, Verdict.Read(page.Split('\n')))));
            Assert.EndsWith("The end.", page);
        }

        [Fact]
        public void The_tables_say_who_is_ahead()
        {
            // From the row's side: a punch loses 50 against a Sweep, and Hundred Fists wins 213 against a bash.
            string[] page = MatrixPage.Write(Roster.All, Plain.Value, Array.Empty<Verdict>()).Split('\n');
            int grid = Array.IndexOf(page, page.First(l => l.StartsWith("| jinwoo \\ braum |")));
            Assert.StartsWith("| **basic** | 0 | -50 |", page[grid + 2]);
            Assert.StartsWith("| **Q** | +213 | ", page[grid + 3]);
            // A hero against himself is played once, and the other half is the same turned round.
            int mirror = Array.IndexOf(page, page.First(l => l.StartsWith("| jinwoo \\ jinwoo |")));
            Assert.StartsWith("| **basic** | 0 | -228 |", page[mirror + 2]);
            Assert.StartsWith("| **Q** | +228 | 0 ", page[mirror + 3]);
            Assert.Contains("| jinwoo basic x braum Q | 0 / 100 | 74 / 124 | 0 / 0 | 0 / 0 | 0 / 0 |", page);
        }

        [Fact]
        public void Can_a_guard_still_answer()
        {
            var answers = FrameData.Answers(Roster.All);
            AnswerRow Of(string press, string attacker = "jinwoo", string guard = "kite") => answers.First(a => a.Attacker.Id == attacker && a.Press.Name == press && a.Guard.Id == guard && a.DistanceMm == 1_800);
            // The fist lands on 5 and the cross on 48: a guard pressed on that very tick still takes it, one tick later nothing. Between the
            // fists, which come every 9 ticks, a spin of 15 always meets the next one, and before the cross, 16 ticks after the last fist, one press takes nothing.
            Assert.Equal((5, 48, 1), (Of("Q").LatestTick, Of("Q").LatestAny, Of("Q").Holes));
            // Arms that stay up have no such holes (ruling R101).
            Assert.Equal((5, 48, 0), (Of("Q", guard: "jinwoo").LatestTick, Of("Q", guard: "jinwoo").LatestAny, Of("Q", guard: "jinwoo").Holes));
            Assert.Equal((6, false), (Of("basic").LatestTick, Of("basic").CanReact));
            // 200 ms and 80 ms are 8.4 ticks, so 9 is the first that a person can do. A hit on 8 is a guess.
            Assert.Equal((9, true), (Of("basic", "braum").LatestTick, Of("basic", "braum").CanReact));
            Assert.False((Of("basic", "braum") with { LatestTick = 8 }).CanReact);

            // A button that never hits by itself from there is said to be one, and does not end the table.
            var past = Hero("past", q: Strike(8, range: 1_200, dash: new DashDef(0, 7, 6_000)), w: Guard());
            var row = FrameData.Answers(new[] { past }).First(a => a.Press.Name == "Q");
            Assert.Equal((false, -1, false), (row.LandsAlone, row.LatestTick, row.CanReact));
            Assert.Contains("it does not even hit someone who stands there", MatrixPage.Write(new[] { past }, Pairs.PlayAll(new[] { past }, only: s => s == new Scene(1_800)), Array.Empty<Verdict>()));
        }

        // The same buttons with the plain numbers of level 1, which no armor changes.
        private static HeroDef WithoutStats(HeroDef h) => new HeroDef(h.MaxHp, h.SpeedMmPerSec, h.RadiusMm, h.Basic, h.Q, h.W, h.E, h.R);

        [Fact]
        public void A_small_change_is_noticed_where_it_is()
        {
            // Sweep one tick later, and nothing else. All that Sweep takes part in plays differently, and nothing without it.
            HeroDef b = WithoutStats(BraumKit.Hero);
            var later = new HeroDef(b.MaxHp, b.SpeedMmPerSec, b.RadiusMm, b.Basic,
                new AbilityDef(180, 12, strikes: new StrikeDef(7, 1, 0, 155, 3_200, 55, new HitStatus(StatusKind.Slow, 2_500, 36), 14_000)), b.W, b.E, b.R);
            var before = Pairs.PlayAll(new[] { new MatrixHero("braum", b) }, only: IsNear);
            var after = Pairs.PlayAll(new[] { new MatrixHero("braum", later) }, only: IsNear);
            var changes = Known.Changes(Known.Lines(before), Known.Lines(after));
            var different = before.Zip(after).Where(p => p.First.Fingerprint != p.Second.Fingerprint).Select(p => p.First.Name).ToList();
            Assert.Equal(before.Where(p => p.PressA.Name == "Q" || p.PressB.Name == "Q").Select(p => p.Name), different);
            // Flags may change in more of them: Sweep is also what he could do after a block.
            Assert.All(different, name => Assert.Contains(changes, c => c.Contains(name + " | ")));

            static bool IsNear(Scene s) => s == new Scene(s.DistanceMm);

            // A new hero and one who is gone are changes too.
            Assert.Single(Known.Changes(Known.Lines(before).Skip(1), Known.Lines(before)));
            Assert.Single(Known.Changes(Known.Lines(before), Known.Lines(before).Skip(1)));
        }

        [Fact]
        public void The_command()
        {
            var output = new StringWriter();
            var command = new MatrixCommand(output);
            Assert.Equal(2, command.Run(new[] { "dance" }));
            Assert.Equal(2, command.Run(new[] { "show", "jinwoo Q x nobody Q", "1800", "0" }));
            Assert.Equal(0, command.Run(new[] { "show", "jinwoo basic x braum W", "1800", "1" }));
            Assert.Contains("Blocked 100", output.ToString());
        }
    }
}
