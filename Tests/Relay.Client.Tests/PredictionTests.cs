using System.Reflection;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Client.Tests
{
    public class PredictionTests
    {
        private const int OneTickMs = 40; // and a frame

        private static readonly Vec2 Start = new(0, 0);

        // The player alone in the middle. The others are far away.
        private static SmallServer Alone(int roundTripMs = 140, MatchMap? map = null) =>
            Ready(new SmallServer(roundTripMs, map: map, setUp: w => w.Heroes[0].Position = Start));

        // With an enemy this far to the east.
        private static SmallServer Facing(int distanceMm, int roundTripMs = 140, Action<WorldState>? setUp = null) =>
            Ready(new SmallServer(roundTripMs, setUp: w =>
            {
                w.Heroes[0].Position = Start;
                w.Heroes[3].Position = new Vec2(distanceMm, 0);
                setUp?.Invoke(w);
            }));

        private static SmallServer Ready(SmallServer server)
        {
            server.Run(1_000);
            Assert.Equal(ClientStatus.Playing, server.Client.Status);
            Assert.Empty(server.Corrections);
            return server;
        }

        private static int Largest(SmallServer server) => server.Corrections.Select(c => c.SizeMm).DefaultIfEmpty().Max();

        private static long Apart(Vec2 a, Vec2 b) => (a - b).Length;

        [Fact]
        public void Starts_at_once()
        {
            var walk = Alone();
            Assert.Equal(Start, walk.Own.Position);
            Assert.True(walk.Client.Move(new Vec2(0, 9_000)));
            walk.Run(OneTickMs);
            Assert.InRange(walk.Own.Position.Y, 1, 400);
            Assert.Equal(new Vec2(0, Direction.Scale), walk.Own.Facing);
            Assert.Equal(Start, walk.Me.Position); // the server knows nothing yet
            walk.Run(4_000);
            Assert.Equal(new Vec2(0, 9_000), walk.Own.Position);
            Assert.Equal(walk.Me.Position, walk.Own.Position);

            var attack = Facing(1_900);
            Assert.True(attack.Client.Attack(4));
            attack.Run(OneTickMs);
            Assert.Equal(4, attack.Own.Windup!.Value.TargetId);
            Assert.InRange(attack.Own.Tick, attack.Own.Windup.Value.StartTick, attack.Own.Windup.Value.StartTick + 2);
            Assert.Null(attack.Me.Windup);
            // The server does the same, on the tick the client said, or right next to it.
            int expected = attack.Own.Windup.Value.StartTick;
            Assert.True(attack.RunUntil(() => attack.Me.Windup.HasValue, 200));
            Assert.InRange(attack.Me.Windup!.Value.StartTick, expected - 1, expected + 1);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(30)]
        [InlineData(80)]
        [InlineData(140)]
        [InlineData(250)]
        public void A_player_who_clicks_all_the_time_is_hardly_corrected(int roundTripMs)
        {
            var server = Alone(roundTripMs);
            var random = new RandomStream(3, "clicks");
            for (int i = 0; i < 60; i++)
            {
                server.Client.Move(new Vec2(random.Next(20_000) - 10_000, random.Next(20_000) - 10_000));
                server.Run(50 + random.Next(500));
            }
            // An order can be read a tick sooner or later than expected. That is all.
            Assert.Equal(0, server.Own.Snaps);
            Assert.InRange(server.Own.Corrections, 0, 40);
            Assert.InRange(Largest(server), 0, 2 * 184);
            server.Run(5_000);
            Assert.Equal(server.Me.Position, server.Own.Position);
        }

        [Fact]
        public void Corrects_smoothly()
        {
            var server = Alone();
            server.Client.Move(new Vec2(0, 20_000));
            server.Run(600);
            server.Corrections.Clear();

            // The server puts it a little to the side. The client learns of it while an order is on its way.
            server.Me.Position += new Vec2(400, 0);
            server.Client.Move(new Vec2(-20_000, server.Own.Position.Y));
            Vec2 last = server.Own.Position;
            long mostPerFrame = 0;
            bool turned = false;
            server.Run(245, () =>
            {
                mostPerFrame = Math.Max(mostPerFrame, Apart(server.Own.Position, last));
                last = server.Own.Position;
                turned |= server.Own.Facing.X < 0;
            });
            Assert.True(turned);
            Assert.True(server.Own.Facing.X < 0, "the order without an answer was repeated");
            var small = Assert.Single(server.Corrections, c => c.SizeMm > 300);
            Assert.False(small.IsSnap);
            Assert.Equal(0, server.Own.Snaps);
            // 400 mm in 100 ms is 20 in a frame of 5 ms, and it walks 28 meanwhile. It never jumps.
            Assert.InRange(mostPerFrame, 27, 27 + 45);

            // Far away: at once, and it is counted.
            server.Run(1_000);
            server.Corrections.Clear();
            server.Me.Position += new Vec2(0, 3_000);
            Assert.True(server.RunUntil(() => server.Own.Snaps == 1, 300));
            Assert.True(Assert.Single(server.Corrections).IsSnap);
            Assert.InRange(server.Corrections[0].SizeMm, 2_700, 3_100);
            // As far ahead of the server as it was before, but on the same line.
            Assert.InRange(server.Own.Position.Y, server.Me.Position.Y - 300, server.Me.Position.Y + 300);
        }

        [Fact]
        public void An_error_is_gone_after_a_tenth_of_a_second()
        {
            var server = Alone(roundTripMs: 0);
            server.Me.Position += new Vec2(300, 0);
            Assert.True(server.RunUntil(() => server.Own.Corrections == 1, 200));
            Assert.InRange(server.Own.Position.X, 0, 20);
            server.Run(50);
            Assert.InRange(server.Own.Position.X, 120, 180);
            server.Run(50);
            Assert.Equal(300, server.Own.Position.X);
            Assert.Equal((1, 0), (server.Own.Corrections, server.Own.Snaps));
        }

        [Fact]
        public void Never_invents_an_outcome()
        {
            // The client is told of one enemy with almost no HP, and then nothing any more. It hits him with everything it has.
            var server = Facing(1_500, setUp: w => w.Heroes[3].Hp = 1);
            server.IsSilent = true;
            server.Run(140);
            var before = server.Client.State.Newest!;
            Assert.True(server.Client.Attack(4));
            server.Run(260); // a windup takes 200, and Q would not start in it
            Assert.Null(server.Own.Windup);
            Assert.True(server.Client.Cast(AbilitySlot.W, new Vec2(1, 0)));
            server.Run(50);
            Assert.True(server.Client.Cast(AbilitySlot.Q, new Vec2(1, 0)));
            server.Run(100);
            Assert.Equal(AbilitySlot.Q, server.Own.Cast!.Value.Slot);
            server.Run(1_000);
            Assert.Equal(0, server.World.Heroes[3].Hp); // at the server he is dead

            // Here nothing is known of that.
            var state = server.Client.State;
            Assert.Same(before, state.Newest);
            Assert.Equal(1, state.Newest!.Find(4)!.Value.Hp);
            Assert.All(state.Newest.Own!.Abilities, a => Assert.Equal(0, a.NextChargeTick));
            Assert.Null(state.Newest.Own.GuardEndTick);
            Assert.False(state.TryTakeEvent(out _));
            Assert.Null(state.Result);

            // And whoever draws the own hero cannot even ask it.
            var words = typeof(OwnHero).GetProperties().Select(p => p.Name).Order();
            Assert.Equal(new[] { "Cast", "Corrections", "Facing", "IsKnown", "Position", "Snaps", "Tick", "Windup" }, words);
        }

        [Fact]
        public void A_cast_the_server_refuses_is_taken_back()
        {
            // The dash is spent at the server, and the client does not know it yet.
            var server = Alone();
            server.Me.Abilities[(int)AbilitySlot.E] = new AbilityState(0, server.World.Tick + 200, 0);
            server.Client.Cast(AbilitySlot.E, new Vec2(1, 0));
            server.Run(OneTickMs);
            Assert.True(server.Own.Position.X > 100);
            server.Run(500);
            Assert.Equal(Start, server.Own.Position);
            Assert.True(server.Own.Snaps + server.Own.Corrections > 0);
            Assert.Null(server.Own.Cast);
        }

        [Fact]
        public void Dashes_and_walking_fists_are_right_from_the_start()
        {
            var server = Alone();
            server.Client.Move(new Vec2(0, 30_000));
            server.Run(500);
            server.Client.Cast(AbilitySlot.Q, new Vec2(1, 0));
            server.Run(300);
            // Ruling R33: it walks on and looks along its aim. A click turns the walk and not the look.
            Assert.Equal(new Vec2(Direction.Scale, 0), server.Own.Facing);
            Vec2 at = server.Own.Position;
            server.Client.Move(new Vec2(0, -30_000));
            server.Run(300);
            Assert.True(server.Own.Position.Y < at.Y - 1_000);
            Assert.Equal(new Vec2(Direction.Scale, 0), server.Own.Facing);
            server.Run(1_500);
            server.Client.Cast(AbilitySlot.E, new Vec2(-1, 0));
            server.Run(OneTickMs);
            Assert.True(server.Own.Position.X < -100);
            Assert.Equal(0, server.Own.Snaps);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void A_waiting_cast_is_expected_and_a_click_keeps_it(bool stops)
        {
            var server = Alone();
            server.Client.Cast(AbilitySlot.Q, new Vec2(1, 0));
            Assert.True(server.RunUntil(() => server.Me.Cast.HasValue, 300));
            int start = server.Me.Cast!.Value.StartTick;
            // Three ticks too early, by the client's own time.
            Assert.True(server.RunUntil(() => server.Own.Tick > start + 57 - 3.2, 3_000));
            server.Client.Cast(AbilitySlot.E, new Vec2(0, 1));
            server.Run(OneTickMs);
            if (stops) server.Client.Stop();
            else server.Client.Move(new Vec2(-20_000, 0)); // ruling R38
            server.Run(700);
            bool hasDashed = server.Events.Any(e => e.Kind == SimEventKind.CastStarted && e.Amount == (int)AbilitySlot.E);
            Assert.Equal(!stops, hasDashed);
            Assert.Equal(0, server.Own.Snaps);
            Assert.InRange(Largest(server), 0, 2 * 370);
        }

        [Fact]
        public void Someone_who_hides_is_walked_to_and_nothing_is_said_of_him()
        {
            var server = Facing(12_000);
            server.Client.Attack(4);
            server.Run(500);
            // He goes away without being seen. The rules here do not know that, so the snapshots do not follow him for a while.
            server.Hidden.Add(4);
            server.Me.Order = OrderKind.Move;
            server.Me.OrderTargetId = EntityIds.None;
            server.Me.MoveGoal = new Vec2(12_000, 0);
            server.World.Heroes[3].Position = new Vec2(12_000, 9_000);
            server.Run(3_000);
            Assert.Equal(new Vec2(12_000, 0), server.Own.Position);
            Assert.Null(server.Own.Windup);
            Assert.Equal(0, server.Own.Snaps);
        }

        [Fact]
        public void An_attack_whose_target_is_out_of_sight_goes_to_where_he_was()
        {
            // The one snapshot between losing him and the new order of the server.
            var world = new WorldState(1, Enumerable.Repeat(JinwooKit.Practice, WorldState.SeatCount).ToArray()) { Tick = 10 };
            var me = world.Heroes[0];
            me.Position = Start;
            world.Heroes[3].Position = new Vec2(0, 8_000);
            me.Order = OrderKind.Attack;
            me.OrderTargetId = 4;
            SnapshotMessage Shot(int targetId, params int[] seen) => new(world.Tick, 0,
                world.Heroes.Where(h => seen.Contains(h.EntityId)).Select(h => HeroSnapshot.From(h, 0, 0)).ToArray(), OwnSnapshot.From(me, 0, targetId));

            var channel = new FakeChannel();
            var client = new MatchClient(channel, 7, 0, new OwnHeroRules(world.Heroes.Select(h => h.Def).ToArray(), null));
            client.Update(0);
            channel.FromServer(new SeatMessage(0));
            channel.FromServer(Shot(4, 1, 2, 3, 4));
            client.Update(10);
            world.Tick = 12;
            channel.FromServer(Shot(EntityIds.None, 1, 2, 3));
            for (int ms = 77; ms < 700; ms += 10) client.Update(ms);
            var own = client.Own!;
            Assert.Equal(0, own.Position.X);
            Assert.InRange(own.Position.Y, 2_000, 8_000);
            Assert.Null(own.Windup);
        }

        [Fact]
        public void Nobody_unseen_is_in_the_way()
        {
            var server = Facing(3_000);
            server.Hidden.Add(4);
            server.Run(200);
            server.IsSilent = true;
            server.Client.Move(new Vec2(6_000, 0));
            server.Run(550);
            // Straight through him. The player may not learn from his own client that somebody stands there.
            Assert.Equal(0, server.Own.Position.Y);
            Assert.InRange(server.Own.Position.X, 2_600, 3_400);
            Assert.True(server.World.Heroes[3].Position.X > 3_000, "at the server they met");
        }

        [Fact]
        public void It_waits_when_the_server_is_silent()
        {
            var server = Alone(roundTripMs: 0);
            server.IsSilent = true;
            server.Client.Move(new Vec2(0, 30_000));
            server.Run(3_000);
            Assert.InRange(server.Own.Position.Y, 2_000, OwnHero.MaxAheadTicks * 184);
            Vec2 at = server.Own.Position;
            server.Run(500);
            Assert.Equal(at, server.Own.Position);
            server.IsSilent = false;
            server.Run(500);
            Assert.InRange(Apart(server.Own.Position, server.Me.Position), 0, 400);
        }

        [Fact]
        public void Dying_ends_the_walk_and_coming_back_is_no_error()
        {
            var server = Alone();
            server.Client.Move(new Vec2(0, 30_000));
            server.Run(600);
            server.Me.Hp = 0;
            server.Run(400);
            Assert.Equal(server.Me.Position, server.Own.Position);
            Assert.True(server.Client.Move(new Vec2(9_000, 0)));
            server.Run(OneTickMs);
            Assert.Equal(server.Me.Position, server.Own.Position);

            int before = server.Own.Corrections;
            server.Run(300);
            server.Me.Position = new Vec2(-68_000, 0);
            server.Me.Hp = 1_200;
            server.Run(200);
            Assert.Equal(server.Me.Position, server.Own.Position);
            Assert.Equal(before, server.Own.Corrections);
        }

        [Fact]
        public void Before_the_first_tick_it_stands_still()
        {
            var channel = new FakeChannel();
            var client = new MatchClient(channel, 7, 0, new OwnHeroRules(Enumerable.Repeat(HeroDef.Jinwoo, WorldState.SeatCount).ToArray(), null));
            Assert.False(client.Own!.IsKnown);
            client.Update(0);
            channel.FromServer(new SeatMessage(0));
            channel.FromServer(Snapshots.At(0));
            client.Update(10);
            Vec2 at = client.Own.Position;
            Assert.True(client.Move(default));
            for (int ms = 20; ms < 900; ms += 10) client.Update(ms);
            Assert.Equal(at, client.Own.Position);

            // Then the match runs, and the order that is still sent counts.
            channel.FromServer(Snapshots.At(2));
            for (int ms = 900; ms < 1_100; ms += 10) client.Update(ms);
            Assert.True(client.Own.Position.X > at.X + 300);
            Assert.Equal(0, client.Own.Corrections);
        }

        [Fact]
        public void The_end_of_the_match_shows_what_the_server_said_last()
        {
            var channel = new FakeChannel();
            var client = new MatchClient(channel, 7, 3, new OwnHeroRules(Enumerable.Repeat(HeroDef.Jinwoo, WorldState.SeatCount).ToArray(), null));
            client.Update(0);
            channel.FromServer(new SeatMessage(3));
            channel.FromServer(Snapshots.At(10, x: 500));
            client.Update(10);
            client.Move(new Vec2(9_000, 0));
            for (int ms = 20; ms < 300; ms += 10) client.Update(ms);
            Assert.True(client.Own!.Position.X > 700);
            channel.FromServer(new FinishMessage(7, MatchOutcome.Draw, FinishReason.TimeLimit, 11, 1));
            for (int ms = 300; ms < 500; ms += 10) client.Update(ms);
            Assert.Equal(new Vec2(500, 0), client.Own.Position);
        }
    }
}
