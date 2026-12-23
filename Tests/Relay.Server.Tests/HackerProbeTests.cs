using Relay.Content;
using Relay.Protocol;
using Relay.Sim;
using Xunit.Abstractions;

namespace Relay.Server.Tests
{
    /// <summary>
    /// Goes looking for what gives a hidden one away, without knowing what that could be. It splits random matches in two, changes in one of them
    /// only what blue does not see, and compares every byte that blue gets from there on: snapshots, events, announcements and answers.
    /// Made from the probe of the reviewer of T-056.
    /// </summary>
    public class HackerProbeTests
    {
        private static readonly Vec2 InBrush = new(-21_000, 13_750);

        private static readonly Vec2[] Spots =
        {
            new(-20_000, 16_500), InBrush, new(-18_500, 14_000), new(-24_500, 14_500), new(-15_000, 19_000), new(-13_000, 20_500),
            new(-15_000, 14_000), new(-21_000, 9_500), new(-16_500, 8_000), new(-21_000, 2_500), new(-26_000, 6_000), new(-27_000, 13_000),
        };

        // In the red base, out of everybody's sight and way.
        private static readonly Vec2 Away = new(56_000, 5_000), Elsewhere = new(56_000, -5_000);
        private const int LongestLook = 45;
        private readonly ITestOutputHelper _output;

        public HackerProbeTests(ITestOutputHelper output) => _output = output;

        private static MatchMap Map => MatchMaps.FullCrossroads.Map;

        private static Simulation Continue(WorldState world) => new(world, new StageSet(), Map);

        // Red is often on its own side, further off.
        private static Vec2 Place(RandomStream random, bool isBlue)
        {
            int side = !isBlue && random.Next(3) == 0 ? -1 : 1;
            while (true)
            {
                Vec2 place = Spots[random.Next(Spots.Length)] + new Vec2(random.Next(1_601) - 800, random.Next(1_601) - 800);
                place = new Vec2(side * place.X, place.Y);
                if (Map.GridOf(JinwooKit.Hero.RadiusMm, 0).Fits(place)) return place;
            }
        }

        private static (Verb Verb, int Target, Vec2 Aim) Draw(RandomStream random, bool isBlue)
        {
            int k = random.Next(100);
            if (k < 55)
            {
                // Heroes, camps, and minions by the numbers of the team, also those nobody has.
                int target = random.Next(4) switch { < 2 => (isBlue ? 4 : 1) + random.Next(3), 2 => 21 + random.Next(6), _ => 101 + random.Next(16) };
                return (Verb.AttackTarget, target, default);
            }
            // Brush is small, so red often runs right into it. That is where hunts end.
            if (k < 75) return (Verb.Move, 0, !isBlue && random.Next(2) == 0 ? InBrush : Place(random, isBlue));
            if (k < 97) return (Verb.CastQ + random.Next(4), 0, new Vec2(random.Next(12_001) - 6_000, random.Next(12_001) - 6_000));
            return (random.Next(2) == 0 ? Verb.Stop : Verb.Hold, 0, default);
        }

        /// <summary>Whom blue is after without seeing him.</summary>
        private static int Hunted(WorldState world) => world.Heroes.Take(3).Select(h => h.LostTargetId)
            .FirstOrDefault(id => id != EntityIds.None && world.TryFind(id, out var lost) && lost.IsAlive);

        /// <summary>The hero at whom a blue one is swinging, seen or not.</summary>
        private static int SwungAt(WorldState world) => world.Heroes.Take(3).Select(h => h.Windup?.TargetId ?? EntityIds.None)
            .FirstOrDefault(id => EntityIds.IsHero(id) && world.TryFind(id, out var target) && target.IsAlive);

        /// <summary>One side of the split, seen as the host shows it to blue.</summary>
        private sealed class Side
        {
            private readonly Simulation _simulation;
            private readonly UnitAttacks _attacks = new();
            private readonly TeamView _view;
            private readonly byte[] _buffer = new byte[MessageCodec.MaxMessageBytes];

            public Side(WorldState world)
            {
                World = world;
                _simulation = Continue(world);
                _view = new TeamView(Team.Blue, Map.Sight, _attacks);
                _view.Look(world, world.Heroes.Select(h => h.IsAlive).ToArray());
            }

            public WorldState World { get; }
            public int Told { get; private set; }

            public bool Sees(int id) => _view.Sees(id);

            public string Step(List<(int Seat, int Sequence, (Verb Verb, int Target, Vec2 Aim) Order)> orders)
            {
                var alive = World.Heroes.Select(h => h.IsAlive).ToArray();
                var tick = _simulation.Step(orders.Select(o => new StampedCommand(World.Tick,
                    new Command(o.Seat, o.Sequence, 0, o.Order.Verb, _view.IdOf(o.Order.Target), o.Order.Aim.X, o.Order.Aim.Y))).ToArray());
                _attacks.Take(World, tick.Events);
                _view.Look(World, alive, tick.Deaths);

                var sent = new List<Message>();
                sent.AddRange(tick.Rejections.Where(r => r.Seat < 3).Select(r => new OrderRefusedMessage(r.Sequence, OrderRefusedMessage.ReasonOf(r.Reason))));
                sent.AddRange(tick.CastRefusals.Where(r => r.Seat < 3).Select(r => new OrderRefusedMessage(r.Sequence, OrderRefusedMessage.ReasonOf(r.Reason))));
                sent.AddRange(tick.Events.Select(_view.Tell).OfType<Message>());
                for (int seat = 0; seat < 3; seat++) sent.AddRange(tick.Announcements.Select(a => _view.Tell(a, seat)).OfType<Message>());
                Told += sent.Count;
                for (int seat = 0; seat < 3; seat++) sent.Add(_view.Show(World, seat, World.Seats[seat].LastSequence, hasUnits: true));
                return string.Join("\n", sent.Select(message =>
                {
                    Assert.Equal(MessageRefusal.None, MessageCodec.Encode(message, _buffer, out int length));
                    return $"{message.Type} {Convert.ToHexString(_buffer, 0, length)}";
                }));
            }
        }

        // Both sides at once: the first is far away, the second is far away somewhere else, dead, hurt, or goes home. False when there is nothing to change.
        private static bool Change(WorldState a, WorldState b, int id, int how)
        {
            // The others on that side do nothing any more. What they would do could depend on the hidden one, and blue may see that.
            foreach (var world in new[] { a, b })
            {
                foreach (var hero in world.Heroes.Skip(3))
                {
                    hero.Order = OrderKind.None;
                    hero.OrderTargetId = hero.LostTargetId = EntityIds.None;
                    hero.MoveGoal = null;
                    hero.Windup = null;
                    hero.Cast = null;
                    hero.BufferedCast = null;
                }
            }
            if (EntityIds.IsHero(id))
            {
                a.Heroes[id - 1].Position = Away;
                if (how != 1) b.Heroes[id - 1].Position = Elsewhere;
                // Almost through with a recall, so it goes home while blue is being watched.
                if (how == 3) b.Heroes[id - 1].RecallStartTick = b.Tick - RecallStage.ChannelTicks + 15;
                else if (how != 0) b.Heroes[id - 1].Hp = 0;
            }
            else if (EntityIds.IsMinion(id))
            {
                ref Minion mine = ref a.Minions[a.IndexOfMinion(id)], other = ref b.Minions[b.IndexOfMinion(id)];
                mine.Place = mine.StartPlace = Away;
                other.Place = other.StartPlace = Elsewhere;
                if (how != 0) other.State = other.State.Hit(b.Tick - 1, how == 1 ? 20 : 200).Next;
                if (!other.IsAlive) return false; // the dead are gone between two ticks
            }
            else
            {
                ref Camp camp = ref b.Camps[id - EntityIds.FirstCamp];
                if (!camp.State.CanBeHurt) return false;
                camp.State = camp.State.Hit(b.Tick - 1, 5, how == 0 ? 100 : 10_000, false, how == 1).Next;
            }
            return true;
        }

        [Fact]
        public void Nothing_hidden_changes_what_blue_gets()
        {
            // The camps come after ten seconds. Everyone starts from there.
            var start = new WorldState(1, Enumerable.Range(0, 6).Select(seat =>
            {
                var kit = JinwooKit.Practice;
                var basic = seat % 3 == 0 ? new BasicAttackDef(76, 7_000, 30, 6, 22_000) : kit.Basic;
                return new HeroDef(100_000, kit.SpeedMmPerSec, kit.RadiusMm, basic, kit.Q, kit.W, kit.E, kit.R);
            }).ToArray());
            var opening = Continue(start);
            while (start.Tick < CampNumbers.FirstSpawnTick + 5) opening.Step(Array.Empty<StampedCommand>());

            int[] probes = new int[3];
            int chased = 0, swings = 0, wentHome = 0, ticks = 0, told = 0;
            for (ulong seed = 1; seed <= 16; seed++)
            {
                var random = new RandomStream(seed, "probe");
                var world = start.Clone();
                for (int seat = 0; seat < 6; seat++) world.Heroes[seat].Position = Place(random, seat < 3);
                var match = Continue(world);
                var sequences = new int[6];
                for (int i = 0; i < 16; i++)
                {
                    var team = i < 3 ? Team.Blue : Team.Red;
                    Vec2 place = Place(random, i < 3);
                    world.SpawnMinion(UnitKind.MeleeMinion + i % 3, team, SmithLane.Upper, place, Direction.From(new Vec2(1, 0)));
                }
                for (int turn = 0; turn < 300; turn++)
                {
                    var orders = new List<StampedCommand>();
                    for (int seat = 0; seat < 6; seat++)
                    {
                        // Whoever is attacked soon runs into the brush, so that he is hunted without being seen.
                        bool flees = seat >= 3 && random.Next(8) == 0 && world.Heroes.Take(3).Any(h => h.Order == OrderKind.Attack && h.OrderTargetId == seat + 1);
                        if (!flees && random.Next(12) != 0) continue;
                        var (verb, target, aim) = flees ? (Verb.Move, 0, InBrush) : Draw(random, seat < 3);
                        orders.Add(new StampedCommand(world.Tick, new Command(seat, ++sequences[seat], 0, verb, target, aim.X, aim.Y)));
                    }
                    var done = match.Step(orders);
                    // Those who are hunted while they hide are the ones that matter most. And whoever vanishes in the middle of a swing at him:
                    // both sides of the split take him away, so blue may not learn what became of him either.
                    int hunted = Hunted(world), swungAt = random.Next(12) == 0 ? SwungAt(world) : EntityIds.None;
                    int kind = swungAt != EntityIds.None ? 7 : random.Next(EntityIds.IsHero(hunted) ? 12 : 24);
                    if (kind > 7) continue;

                    var all = Enumerable.Range(0, world.UnitCount).Select(world.UnitAt).Where(u => u.Team != Team.Blue && u.IsAlive
                        && (kind == 0 ? u.Kind == UnitKind.Camp : kind == 1 ? LaneNumbers.IsMinion(u.Kind) : u.IsHero)).ToArray();
                    if (all.Length == 0) continue;
                    var unit = all[random.Next(all.Length)];
                    if (hunted != EntityIds.None) world.TryFind(hunted, out unit);
                    if (swungAt != EntityIds.None) world.TryFind(swungAt, out unit);
                    else if (TeamSight.Sees(world, done.Sight, Team.Blue, unit)) continue;

                    WorldState a = world.Clone(), b = world.Clone();
                    int how = random.Next(unit.IsHero ? 4 : 3);
                    if (!Change(a, b, unit.Id, how)) continue;
                    Side one = new(a), two = new(b);
                    var fork = new RandomStream(seed * 1_000 + (ulong)turn, "fork");
                    var next = (int[])sequences.Clone();
                    bool isCompared = false;
                    for (int i = 0; i < LongestLook; i++)
                    {
                        var same = new List<(int, int, (Verb, int, Vec2))>();
                        for (int seat = 0; seat < 3; seat++)
                            if (fork.Next(20) == 0) same.Add((seat, ++next[seat], Draw(fork, true)));
                        string sent = one.Step(same), other = two.Step(same);
                        // From here on they may differ.
                        if (one.Sees(unit.Id) || two.Sees(unit.Id)) break;
                        Assert.True(sent == other, $"seed {seed}, turn {turn}, unit {unit.Id}, how {how}, after {i} ticks\n{sent}\n---\n{other}");
                        isCompared = true;
                        ticks++;
                    }
                    told += one.Told;
                    if (!isCompared) continue;
                    probes[unit.IsHero ? 0 : unit.Kind == UnitKind.Camp ? 1 : 2]++;
                    if (swungAt != EntityIds.None) swings++;
                    else if (hunted != EntityIds.None) chased++;
                    if (how == 3 && two.World.Heroes[unit.Id - 1].RecallStartTick == null) wentHome++;
                }
            }
            _output.WriteLine($"{probes[0]} hidden heroes, {probes[1]} camps, {probes[2]} minions, {chased} of them hunted, {swings} gone in the middle of a swing, {wentHome} went home, {ticks} ticks, {told} messages besides snapshots");
            Assert.True(probes.All(p => p > 25) && chased > 60 && swings > 40 && wentHome > 15 && ticks > 5_000 && told > 1_000, $"{string.Join(' ', probes)}, {chased}, {swings}, {wentHome}, {ticks}, {told}");
        }

        /// <summary>A team sees together. A chase goes on, and the player is shown whom his hero follows, as long as anyone of his team sees him.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void A_chase_goes_on_while_only_a_friend_sees_the_target(bool isHero)
        {
            var rig = ScriptedUnits.Rig(new ScriptedUnits(), players: 2);
            var world = rig.Host.World;
            var blue = rig.Seated(0, acknowledges: true);
            rig.Seated(3, acknowledges: true);
            Vec2 prey = new(-16_000, 0);
            world.Heroes[0].Position = prey - new Vec2(16_000, 0);
            world.Heroes[3].Position = prey;
            Vec2 friend = prey + new Vec2(0, 5_000);
            if (isHero) world.Heroes[1].Position = friend;
            else world.SpawnMinion(UnitKind.MeleeMinion, Team.Blue, SmithLane.Upper, friend, Direction.From(new Vec2(1, 0)));
            rig.Run(200);
            Assert.True((world.Heroes[0].Position - prey).Length > Vision.HeroRadiusMm);
            Assert.Equal(prey, blue.Views[^1].Find(4)!.Value.Position);

            blue.Order(1, Verb.AttackTarget, target: 4);
            rig.Run(300);
            Assert.Empty(blue.Received.OfType<OrderRefusedMessage>());
            Assert.Equal((OrderKind.Attack, 4), (blue.Views[^1].Own!.Order, blue.Views[^1].Own!.OrderTargetId));
            rig.Run(3_500);
            Assert.All(blue.Views.Where(v => v.Own!.Order == OrderKind.Attack), v => Assert.NotNull(v.Find(4)));
            Assert.Contains(blue.Received.OfType<CombatEventMessage>(), e => e is { Kind: SimEventKind.Damage, SourceId: 1, TargetId: 4 });
        }
    }
}
