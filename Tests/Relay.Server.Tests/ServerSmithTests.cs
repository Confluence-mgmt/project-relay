using Relay.Content;
using Relay.DevNet;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Server.Tests
{
    /// <summary>The Smith as players get him: from the first bell to the rams, by the real rules, over the line.</summary>
    public class ServerSmithTests
    {
        private const int Spawn = 4_500, FirstStrike = Spawn + 150, Every = 240;

        /// <summary>A blue and a red player. Seat 0 stands in the pit, everyone else is at home until a test moves him.</summary>
        private sealed class Visit
        {
            private readonly int[] _sequence = new int[WorldState.SeatCount];

            public Visit()
            {
                Units = new ScriptedUnits { AtTheEnd = (world, tick) => Truth.AddRange(tick.SmithEvents.Select(e => (world.Tick, e))) };
                Rig = ScriptedUnits.Rig(Units, players: 2);
                Blue = Rig.Seated(0, acknowledges: true);
                Red = Rig.Seated(3, acknowledges: true);
                foreach (var client in new[] { Blue, Red })
                {
                    int updates = 0;
                    client.EachUpdate = c =>
                    {
                        if (++updates % 6 == 0 && c.LastOrder != null) c.Send(c.LastOrder);
                    };
                }
            }

            public ScriptedUnits Units { get; }
            public HostRig Rig { get; }
            public RawClient Blue { get; }
            public RawClient Red { get; }
            public WorldState World => Rig.Host.World;
            public List<(int Tick, SmithEvent Event)> Truth { get; } = new();

            public Visit Until(int tick)
            {
                while (World.Tick < tick)
                {
                    Rig.Run(5);
                    Assert.True(Rig.Host.State == HostState.Playing, string.Join("\n", Rig.Log)); // or it would wait for ever
                }
                Assert.InRange(World.Tick, tick, tick + 2);
                return this;
            }

            /// <summary>Gives the number it went out with.</summary>
            public int Send(RawClient from, Verb verb, int target = 0, int x = 0, int y = 0)
            {
                int seat = from == Blue ? 0 : 3;
                from.Order(++_sequence[seat], verb, target, x, y);
                Rig.Run(200);
                return _sequence[seat];
            }

            public Visit Put(int id, int x, int y)
            {
                World.Heroes[id - 1].Position = new Vec2(x, y);
                return this;
            }

            /// <summary>Hero 1 blocks these two strikes.</summary>
            public Visit Kneel(int first = 0)
            {
                foreach (int strike in new[] { first, first + 1 })
                {
                    Until(FirstStrike + strike * Every - 40).Put(1, 0, 5_000).Until(FirstStrike + strike * Every); // there before the line looks for someone
                    World.Heroes[0].Abilities[(int)AbilitySlot.W] = new AbilityState(1, 0, 0);
                    Send(Blue, Verb.CastW, x: 1_000);
                }
                Assert.True(World.SmithMemory.IsKneeling);
                return Until(World.Tick + 40).Put(1, 0, 2_000);
            }
        }

        private static SmithSnapshot Now(RawClient client) => client.Views[^1].Smith!;

        [Fact]
        public void Claims_travel()
        {
            var visit = new Visit();
            // Nobody has to know anything of him before.
            visit.Until(Spawn);
            Assert.All(visit.Blue.Views, v => Assert.Null(v.Smith));
            visit.Kneel();
            Assert.True(Now(visit.Blue).IsKneeling);

            // There are two lanes. The answer is for the one who asked, and names his order.
            int none = visit.Send(visit.Blue, Verb.PingLane, target: 0), third = visit.Send(visit.Blue, Verb.PingLane, target: 3);
            Assert.Equal(new[] { (none, OrderRefusal.NoSuchLane), (third, OrderRefusal.NoSuchLane) }, visit.Blue.Received.OfType<OrderRefusedMessage>().Select(r => (r.Sequence, r.Reason)));
            Assert.Empty(visit.Red.Received.OfType<OrderRefusedMessage>());

            // Down, the lane, up.
            visit.Send(visit.Blue, Verb.Claim);
            var claim = Assert.Single(Now(visit.Red).Claims);
            Assert.Equal((1, (SmithLane?)null, SmithClock.ClaimTicks), (claim.HeroId, claim.Ping, claim.EndTick - claim.StartTick));
            visit.Send(visit.Blue, Verb.PingLane, target: (int)SmithLane.Lower);
            Assert.Equal(SmithLane.Lower, Assert.Single(Now(visit.Red).Claims).Ping);
            visit.Send(visit.Blue, Verb.PingLane, target: (int)SmithLane.Upper);
            Assert.Equal(SmithLane.Upper, Assert.Single(Now(visit.Red).Claims).Ping);
            visit.Send(visit.Blue, Verb.LetGo);
            Assert.Empty(Now(visit.Blue).Claims);
            Assert.Equal(ClaimBreak.LetGo, visit.Red.Received.OfType<SmithEventMessage>().Last().ClaimBreak);

            // Held for two seconds, the rams come where he said.
            visit.Send(visit.Blue, Verb.Claim);
            visit.Send(visit.Blue, Verb.PingLane, target: (int)SmithLane.Lower);
            visit.Rig.Run(2_000);
            var done = visit.Red.Received.OfType<SmithEventMessage>().Last();
            Assert.Equal((SmithEventKind.Claimed, 1, (Team?)Team.Blue, (SmithLane?)SmithLane.Lower), (done.Kind, done.HeroId, done.Team, done.Lane));
            Assert.False(Now(visit.Red).IsHere);
            var rams = Now(visit.Red).BlueRams!.Value;
            Assert.Equal((SmithLane.Lower, 1, visit.World.SmithMemory.BlueRam!.Value.WaveTick), (rams.Lane, rams.Count, rams.WaveTick));
            Assert.Null(Now(visit.Red).RedRams);
            // They are on their way up to and with the tick on which they come.
            Assert.NotNull(SmithSnapshot.From(visit.World.SmithMemory, rams.WaveTick)!.BlueRams);
            Assert.Null(SmithSnapshot.From(visit.World.SmithMemory, rams.WaveTick + 1));
            // Once they have come there is nothing to say any more.
            visit.Until(rams.WaveTick + 4);
            Assert.Null(visit.Red.Views[^1].Smith);
        }

        /// <summary>The lanes have the numbers 1 and 2, as two blue heroes have. Red sees neither of them and can still choose.</summary>
        [Fact]
        public void Red_pings_both_lanes()
        {
            var visit = new Visit();
            foreach (int strike in new[] { 0, 1 })
            {
                visit.Until(FirstStrike + strike * Every - 40).Put(4, 0, 5_000).Until(FirstStrike + strike * Every);
                visit.World.Heroes[3].Abilities[(int)AbilitySlot.W] = new AbilityState(1, 0, 0);
                visit.Send(visit.Red, Verb.CastW, x: 1_000);
            }
            Assert.True(visit.World.SmithMemory.IsKneeling);
            visit.Until(visit.World.Tick + 40).Put(4, 0, 2_000);
            visit.Send(visit.Red, Verb.Claim);
            foreach (var lane in new[] { SmithLane.Upper, SmithLane.Lower, SmithLane.Upper })
            {
                visit.Send(visit.Red, Verb.PingLane, target: (int)lane);
                Assert.True(visit.Red.Views[^1].Find(1) == null && visit.Red.Views[^1].Find(2) == null);
                Assert.Equal((4, (SmithLane?)lane), (Assert.Single(Now(visit.Blue).Claims).HeroId, Now(visit.Blue).Claims[0].Ping));
            }
            visit.Send(visit.Red, Verb.PingLane, target: 3);
            Assert.Equal(OrderRefusal.NoSuchLane, Assert.Single(visit.Red.Received.OfType<OrderRefusedMessage>()).Reason);
            visit.Rig.Run(2_000);
            Assert.Equal(SmithLane.Upper, Now(visit.Blue).RedRams!.Value.Lane);
        }

        /// <summary>In a match without a field there is no Smith.</summary>
        [Fact]
        public void A_duel_has_no_Smith()
        {
            var rig = new HostRig();
            var client = rig.Seat(0);
            client.Order(1, Verb.Claim);
            client.Order(2, Verb.LetGo);
            client.Order(3, Verb.PingLane, target: 1);
            rig.Run(300);
            Assert.Equal(new[] { OrderRefusal.UnknownVerb, OrderRefusal.UnknownVerb, OrderRefusal.UnknownVerb }, client.Received.OfType<OrderRefusedMessage>().Select(r => r.Reason));
            Assert.All(client.Views, v => Assert.Null(v.Smith));
        }

        [Fact]
        public void Both_teams_see_the_same()
        {
            var visit = new Visit();
            // The first strike hits a red hero whom blue does not see, the next two a blue one whom red does not see.
            visit.Until(Spawn + 60).Put(4, 0, -5_000).Until(FirstStrike + 60);
            int hp = visit.World.Heroes[3].Hp;
            // 15% of his 880.
            Assert.Equal(visit.World.Heroes[3].MaxHp - 132, hp);
            visit.Put(4, 68_000, 0).Kneel(first: 1);
            visit.Send(visit.Blue, Verb.Claim);
            visit.Send(visit.Blue, Verb.LetGo);
            visit.Send(visit.Blue, Verb.Claim);
            visit.Rig.Run(3_000);
            visit.Until(Spawn + 1_400); // he would be gone by now in any case

            // Every one of them, once and in order, and the same bytes for both.
            byte[][] Packets(RawClient client) => client.Received.Zip(client.Packets).Where(m => m.First is SmithEventMessage).Select(m => m.Second).ToArray();
            Assert.Equal(Packets(visit.Blue), Packets(visit.Red));
            var told = visit.Red.Received.OfType<SmithEventMessage>().ToArray();
            Assert.Equal(Enumerable.Range(1, told.Length), told.Select(t => t.Number));
            Assert.Equal(visit.Truth.Select(t => (t.Tick, t.Event.Kind, t.Event.HeroId, t.Event.Team, t.Event.ClaimBreak, t.Event.Lane)),
                told.Select(t => (t.Tick, t.Kind, t.HeroId, t.Team, t.ClaimBreak, t.Lane)));
            foreach (var (truth, message) in visit.Truth.Select(t => t.Event).Zip(told))
            {
                if (message.Place is Vec2 place) Assert.Equal(truth.Place, place);
                if (message.Direction is Vec2 way) Assert.Equal(new Vec2(truth.Direction.X, truth.Direction.Y), way);
            }
            Assert.Equal(Enum.GetValues<SmithEventKind>().Except(new[] { SmithEventKind.WindupSkipped, SmithEventKind.Expired }), told.Select(t => t.Kind).Distinct().Order());

            // The line, the seals, the return and the claim, on every snapshot.
            var blue = visit.Blue.Views.Where(v => v.Tick > 0).ToDictionary(v => v.Tick);
            int compared = 0;
            foreach (var view in visit.Red.Views)
            {
                if (!blue.TryGetValue(view.Tick, out var other)) continue;
                Assert.Equal(Say(other.Smith), Say(view.Smith));
                compared++;
            }
            Assert.True(compared > 2_800, $"{compared}");
            var seen = visit.Red.Views.Select(v => v.Smith).OfType<SmithSnapshot>().ToArray();
            Assert.Contains(seen, s => s.Aim.HasValue);
            Assert.Contains(seen, s => s.BrokenSeals == 1 && s.Return is { HeroId: 1 });
            Assert.Contains(seen, s => s.IsKneeling && s.Return is { HeroId: 1 });
            Assert.Contains(seen, s => s.Claims.Count == 1);

            // He names who did it, and still nobody sees anyone in the fog: not where he stands, nor what he does or suffers.
            Assert.All(visit.Red.Views, v => Assert.Null(v.Find(1)));
            Assert.All(visit.Blue.Views, v => Assert.Null(v.Find(4)));
            Assert.All(visit.Red.Received.OfType<CombatEventMessage>(), e => Assert.True(e.SourceId != 1 && e.TargetId != 1));
            Assert.All(visit.Blue.Received.OfType<CombatEventMessage>(), e => Assert.True(e.SourceId != 4 && e.TargetId != 4));
            // Whom he hits hears that it was him.
            Assert.Equal(EntityIds.Smith, Assert.Single(visit.Red.Received.OfType<CombatEventMessage>(), e => e.Kind == SimEventKind.Damage && e.TargetId == 4).SourceId);
        }

        /// <summary>Whoever comes in the middle of it sees all of it at once, and goes on in the same numbers.</summary>
        [Fact]
        public void Who_comes_late_sees_him_too()
        {
            var visit = new Visit().Kneel();
            visit.Send(visit.Blue, Verb.Claim);
            var late = visit.Rig.Seated(1, acknowledges: true);
            Assert.Equal(1, Assert.Single(Now(late).Claims).HeroId);
            Assert.Empty(late.Received.OfType<SmithEventMessage>());
            visit.Rig.Run(2_000);
            var last = visit.Blue.Received.OfType<SmithEventMessage>().Last();
            var only = Assert.Single(late.Received.OfType<SmithEventMessage>());
            // All that happened before he came counts: the bell, the spawn, the strikes, the seals, the return and the start of the claim.
            Assert.Equal((SmithEventKind.Claimed, last.Number), (only.Kind, only.Number));
            Assert.Equal(visit.Truth.Count, only.Number);
            Assert.True(only.Number > 10);
        }

        /// <summary>Nobody may be told of a new kind before someone has thought about who may know: the list in <c>TeamView.Tell</c>.</summary>
        [Fact]
        public void Every_kind_is_thought_of() => Assert.Equal(13, Enum.GetValues<SmithEventKind>().Length);

        private static string Say(SmithSnapshot? s) => s == null ? "" : string.Join(" ", s.IsHere, s.BrokenSeals, s.Aim, s.Return?.HeroId, s.Return?.Place, s.Return?.Direction, s.Return?.LeaveTick,
            string.Join(",", s.Claims.Select(c => (c.HeroId, c.StartTick, c.Ping))), s.BlueRams?.Lane, s.BlueRams?.WaveTick, s.BlueRams?.Count, s.RedRams?.Lane);
    }
}
