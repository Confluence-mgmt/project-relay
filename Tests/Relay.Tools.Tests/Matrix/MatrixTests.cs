using Relay.Sim;
using Relay.Tools.Matrix;

namespace Relay.Tools.Tests.Matrix
{
    public class MatrixTests
    {
        private const string AcceptIt = "If this change is wanted: dotnet run -c Release --project Tools/Relay.Tools -- matrix accept, and commit what it writes.";

        /// <summary>The small part of the real heroes, once for all tests.</summary>
        private static readonly Lazy<IReadOnlyList<PairResult>> Small = new(() => Pairs.PlayAll(Roster.All, isWhole: false));

        private static readonly BasicAttackDef Jab = new BasicAttackDef(100, 2_000, 30, 6, 0);

        private static MatrixHero Hero(string id = "plain", BasicAttackDef? basic = null, AbilityDef? q = null, AbilityDef? w = null, AbilityDef? e = null, AbilityDef? r = null, int hp = 1_000) =>
            new MatrixHero(id, new HeroDef(hp, 5_000, 500, basic ?? Jab, q, w, e, r));

        private static AbilityDef Strike(int tick, int damage = 100, int control = 0, int range = 2_500, HitStatus? status = null, DashDef? dash = null) =>
            new AbilityDef(200, control == 0 ? tick + 6 : control, strikes: new StrikeDef(tick, 1, 0, damage, range, 40, status), dash: dash);

        private static AbilityDef Guard(int window = 6, BraceDef? brace = null, int control = 0) => new AbilityDef(200, control, guard: new GuardDef(window, 60, brace: brace));

        // 1.

        [Fact]
        public void Every_pair()
        {
            // Every button of everyone against every one of everyone, himself included, once.
            var names = Small.Value.Select(p => p.Name).ToList();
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
            Assert.All(Small.Value, p => Assert.True(p.Tally.Meetings > 0));

            // At every offset at which the two can meet, both ways: from before the other's button is over until his own is.
            var pair = Small.Value.Single(p => p.Name == "jinwoo Q x braum W");
            Assert.Equal((-31, 58), Pairs.Offsets(pair));
            Assert.Equal(58 + 31 + 1, pair.Tally.Meetings);

            // A Dragon Kick at the end of its range lands on 51, so its pairs go on until then.
            Assert.True(Pairs.Offsets(Small.Value.Single(p => p.Name == "jinwoo R x braum W")).Last >= 51);
        }

        [Fact]
        public void A_new_hero_joins_by_his_numbers()
        {
            var archer = Hero("archer", new BasicAttackDef(70, 7_000, 26, 6, 22_000), e: new AbilityDef(300, 9, dash: new DashDef(0, 8, 3_800)));
            var pairs = Pairs.List(new[] { Roster.All[0], archer });
            Assert.Equal(6 * 7 / 2 + 6 * 3 + 3 * 4 / 2, pairs.Count);
            var pair = pairs.Single(p => p.Name == "jinwoo W x archer basic");
            Pairs.Play(pair, isWhole: true);
            Assert.True(pair.Tally.Blocked[1] > 0);
            Assert.True(pair.Tally.Damage[1] > 0);
            // Scenes at the end of his reach too, not only at that of the others.
            Assert.Contains(Scene.All(pair.A, pair.PressA, pair.B, pair.PressB), s => s.DistanceMm == 7_000);
        }

        [Fact]
        public void One_meeting_is_the_real_match()
        {
            // SPEC sections 11, 12 and 14 by hand. Jinwoo's punch lands on 6 and Braum's on 9.
            MatrixHero jinwoo = Roster.All[0], braum = Roster.All[1];
            Press basic = Press.Of(jinwoo.Def)[0], q = Press.Of(jinwoo.Def)[1], sweep = Press.Of(braum.Def)[1], shoulder = Press.Of(braum.Def)[3];
            var trade = Exchange.Play(jinwoo, basic, braum, basic, new Scene(1_800), 0);
            Assert.Equal(new[] { (6, 0, 100), (9, 1, 92) }, Damages(trade));

            // Sweep three ticks after the press of Hundred Fists: five fists, one Sweep.
            var fists = Exchange.Play(jinwoo, q, braum, sweep, new Scene(1_800), 3);
            Assert.Equal(new[] { (5, 0, 55), (9, 1, 155), (14, 0, 55), (23, 0, 55), (32, 0, 55), (48, 0, 200) }, Damages(fists));

            // Before the first one: the offset counts the other way, and tick 0 is always the first press.
            Assert.Equal(new[] { 3, 0 }, Exchange.Play(jinwoo, q, braum, sweep, new Scene(1_800), -3).PressTicks);

            // Shoulder from 3 m meets him on its tick 7. The fist of that same tick still counts, and then the stun ends the flurry.
            var stopped = Exchange.Play(jinwoo, q, braum, shoulder, new Scene(3_000), 7);
            Assert.True(stopped.WasStopped(0));
            Assert.Equal(new[] { (14, 0, 55), (14, 1, 100) }, Damages(stopped));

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
            // Perfect Counter never holds Jinwoo, and Brace no longer holds Braum once it has blocked (ruling R72).
            Assert.Equal(new[] { ("jinwoo", (0, 0)), ("braum", (0, 0)) }, Of("jinwoo", "basic").Blocked.Select(b => (b.Hero, b.Ahead!.Value)));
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
            Pairs.Play(pair, isWhole: true, stages);
            Assert.Contains(pair.Flags, f => f.Kind == kind);
            Assert.NotEmpty(MatrixPage.Example(pair, kind));

            // The real rules never do the first eight, whatever the numbers are.
            if (stages == null) Assert.Equal("", string.Join(", ", pair.Flags.Where(f => f.IsBroken).Take(3)));
            else Assert.True(Flags.IsBroken(kind));
        }

        [Fact]
        public void Says_nothing_about_what_is_fine()
        {
            // An honest punch, an honest strike with a stun that is worth something, and a guard that lets go at once.
            var honest = Hero("honest", q: Strike(8, control: 12, status: new HitStatus(StatusKind.Stun, 0, 24)), w: Guard(window: 8));
            var pairs = Pairs.List(new[] { honest });
            foreach (var pair in pairs) Pairs.Play(pair, isWhole: true);
            Assert.Empty(pairs.Where(p => p.PressA.Name != "Q" && p.PressB.Name != "Q").SelectMany(p => p.Flags));
            Assert.All(pairs.SelectMany(p => p.Flags), f => Assert.Contains(f.Kind, new[] { FlagKind.OrderEaten, FlagKind.OneTickDecides }));
        }

        [Fact]
        public void The_edges_of_the_rules()
        {
            // 100 ms of warning is enough, one tick less is not. 200 ms of stun are felt, one tick less is not.
            Assert.DoesNotContain(FlagKind.HitWithoutWarning, KindsOf(Hero("q", q: Strike(3))));
            Assert.Contains(FlagKind.HitWithoutWarning, KindsOf(Hero("q", q: Strike(2))));
            Assert.DoesNotContain(FlagKind.StunNotFelt, KindsOf(Hero("q", q: Strike(5, status: new HitStatus(StatusKind.Stun, 0, 7)))));
            Assert.Contains(FlagKind.StunNotFelt, KindsOf(Hero("q", q: Strike(5, status: new HitStatus(StatusKind.Stun, 0, 6)))));

            // The stun ends on 5 + 20, a press on that tick beats every hit of it. The punch takes 6, so he must be free on 18.
            Assert.DoesNotContain(FlagKind.StunLeadsNowhere, KindsOf(Hero("q", q: Strike(5, control: 18, status: new HitStatus(StatusKind.Stun, 0, 20)))));
            Assert.Contains(FlagKind.StunLeadsNowhere, KindsOf(Hero("q", q: Strike(5, control: 19, status: new HitStatus(StatusKind.Stun, 0, 20)))));

            // The guard in it does nothing, so the foe only stands there.
            static HashSet<FlagKind> KindsOf(MatrixHero hero)
            {
                var still = Hero("still", w: Guard(window: 1));
                var pair = Pairs.List(new[] { hero, still }).Single(p => p.Name == $"{hero.Id} Q x still W");
                Pairs.Play(pair, isWhole: false);
                return pair.Flags.Select(f => f.Kind).ToHashSet();
            }
        }

        // 3.

        [Fact]
        public void Every_flag_has_a_verdict()
        {
            string page = File.ReadAllText(Path.Combine(Known.Root(), Known.PagePath));
            var verdicts = Verdict.Read(page.Split('\n'));
            Assert.Empty(Verdict.Missing(verdicts, Small.Value));
            Assert.DoesNotContain("**open**", page);
            // A row for every rule in use, in the words of the rule.
            foreach (var kind in verdicts.Select(v => v.Flag).Distinct()) Assert.Contains(Flags.Rule(kind).Rule, page);
            // Without its rows each pair with it is named.
            var missing = Verdict.Missing(verdicts.Where(v => v.Flag != FlagKind.HitWithoutWarning).ToList(), Small.Value);
            Assert.Equal(Small.Value.Count(p => p.Flags.Any(f => f.Kind == FlagKind.HitWithoutWarning)), missing.Count);
            Assert.NotEmpty(missing);
            // A row about something that no longer happens is found too, and writing the tables leaves the words of people alone.
            Assert.Equal(new[] { "SeatDecides | * x *" }, Verdict.Stale(new[] { new Verdict(FlagKind.SeatDecides, "* x *", "bug") }, Small.Value));
            Assert.Empty(Verdict.Stale(new[] { new Verdict(FlagKind.OrderEaten, "* x braum E", "change") }, Small.Value));
            string written = MatrixPage.Put(page, "table\n");
            Assert.Equal(verdicts, Verdict.Read(written.Split('\n')));
            Assert.Equal(written, MatrixPage.Put(written, "table\n"));
            Assert.Throws<FormatException>(() => Verdict.Read(new[] { "| BothLost | * x * | perhaps | why | show |" }));
        }

        // 4.

        [Fact]
        public void Nothing_changed_silently()
        {
            var changes = Known.Changes(File.ReadAllLines(Path.Combine(Known.Root(), Known.Path)), Known.Lines(Small.Value));
            Assert.True(changes.Count == 0, $"{changes.Count} pairs play differently now:\n{string.Join('\n', changes)}\n{AcceptIt}");
        }

        [Fact]
        public void A_small_change_is_noticed_where_it_is()
        {
            // Sweep one tick later, and nothing else. All that Sweep takes part in plays differently, and nothing without it.
            HeroDef b = BraumKit.Hero;
            var later = new HeroDef(b.MaxHp, b.SpeedMmPerSec, b.RadiusMm, b.Basic,
                new AbilityDef(180, 12, strikes: new StrikeDef(7, 1, 0, 155, 3_200, 55, new HitStatus(StatusKind.Slow, 2_500, 36), 14_000)), b.W, b.E);
            var before = Pairs.PlayAll(new[] { new MatrixHero("braum", b) }, isWhole: false);
            var after = Pairs.PlayAll(new[] { new MatrixHero("braum", later) }, isWhole: false);
            var changes = Known.Changes(Known.Lines(before), Known.Lines(after));
            var different = before.Zip(after).Where(p => p.First.Fingerprint != p.Second.Fingerprint).Select(p => p.First.Name).ToList();
            Assert.Equal(before.Where(p => p.PressA.Name == "Q" || p.PressB.Name == "Q").Select(p => p.Name), different);
            // Flags may change in more of them: Sweep is also what he could do after a block.
            Assert.All(different, name => Assert.Contains(changes, c => c.Contains(name + " | ")));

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

            // A project whose stored lines are empty: everything is new, and the check fails with the way out in its last line.
            string root = Directory.CreateTempSubdirectory("relay-matrix").FullName;
            try
            {
                Directory.CreateDirectory(Path.Combine(root, Path.GetDirectoryName(Known.Path)!));
                File.WriteAllText(Path.Combine(root, Known.Path), "");
                output.GetStringBuilder().Clear();
                Assert.Equal(1, new MatrixCommand(output, root).Run(new[] { "check" }));
                Assert.Contains($"{Small.Value.Count} pairs changed. If that is wanted: relay-tools matrix accept", output.ToString());
            }
            finally
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }
}
