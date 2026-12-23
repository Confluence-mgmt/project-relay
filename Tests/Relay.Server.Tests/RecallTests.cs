using Relay.Content;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Server.Tests
{
    /// <summary>Who learns of a recall: the own team, and enemies who see him. Everything goes over the line, from the button to the answer.</summary>
    public class RecallTests
    {
        private static readonly Vec2 InBrush = new(-20_000, 13_250), Watcher = new(-15_000, 13_000), Open = new(-15_000, 9_000);

        private static void Step(HostRig rig, int ticks)
        {
            for (int until = rig.Host.World.Tick + ticks; rig.Host.World.Tick < until; rig.Run(5))
                Assert.True(rig.Host.State == HostState.Playing, string.Join("\n", rig.Log));
        }

        private static (HostRig Rig, RawClient Blue, RawClient Red, RawClient Friend) Start(Vec2 blue, Vec2 red)
        {
            var rig = ScriptedUnits.Rig(new ScriptedUnits(), players: 3);
            var clients = new[] { rig.Seated(0, acknowledges: true), rig.Seated(3, acknowledges: true), rig.Seated(4, acknowledges: false) };
            rig.Host.World.Heroes[0].Position = blue;
            rig.Host.World.Heroes[3].Position = red;
            Step(rig, 10);
            return (rig, clients[0], clients[1], clients[2]);
        }

        private static (MatchEventKind, int, int, Vec2?)[] Heard(RawClient client) =>
            client.Received.OfType<AnnouncementMessage>().Select(a => (a.Kind, a.UnitId, a.Amount, a.Place)).ToArray();

        [Fact]
        public void Those_who_see_him_see_it()
        {
            var (rig, blue, red, friend) = Start(Watcher, Open);
            red.Order(1, Verb.Recall);
            Step(rig, 100);
            int began = rig.Host.World.Heroes[3].RecallStartTick!.Value;
            foreach (var client in new[] { blue, red, friend }) Assert.Equal(began, client.Views[^1].Find(4)!.Value.RecallStartTick);
            Step(rig, 80);

            var expected = new (MatchEventKind, int, int, Vec2?)[] { (MatchEventKind.RecallStarted, 4, began + 150, null), (MatchEventKind.RecallEnded, 4, 1, Open) };
            foreach (var client in new[] { blue, red, friend }) Assert.Equal(expected, Heard(client));
            // He is gone for blue. His own see him at home, and there is nothing left of it.
            Assert.Null(blue.Views[^1].Find(4));
            var home = red.Views[^1].Find(4)!.Value;
            Assert.Equal((new Vec2(68_000, 2_000), null), (home.Position, home.RecallStartTick));
            Assert.Empty(red.Received.OfType<OrderRefusedMessage>());
        }

        /// <summary>Whoever comes later sees how far he is, and hears the end. What ends it is seen too.</summary>
        [Fact]
        public void A_late_look_and_an_early_end()
        {
            var (rig, blue, red, _) = Start(new Vec2(-60_000, 0), Open);
            red.Order(1, Verb.Recall);
            Step(rig, 60);
            Assert.Empty(Heard(blue));
            int began = rig.Host.World.Heroes[3].RecallStartTick!.Value;
            rig.Host.World.Heroes[0].Position = Watcher;
            Step(rig, 10);
            Assert.Equal(began, blue.Views[^1].Find(4)!.Value.RecallStartTick);
            red.Order(2, Verb.Stop);
            Step(rig, 10);
            Assert.Equal(new (MatchEventKind, int, int, Vec2?)[] { (MatchEventKind.RecallEnded, 4, 0, Open) }, Heard(blue));
            Assert.Null(blue.Views[^1].Find(4)!.Value.RecallStartTick);
        }

        /// <summary>
        /// In brush, or far away. Blue gets the same bytes as when he only stands there, from before the start until long after he is home. So
        /// neither a message nor the lack of one says that he left. It makes no difference whether blue has seen him before. In brush the recall itself does not show him, unlike an attack.
        /// </summary>
        [Theory]
        [InlineData(true, false)]
        [InlineData(false, false)]
        [InlineData(true, true)]
        [InlineData(false, true)]
        public void Nobody_else_learns_of_it(bool isInBrush, bool wasSeen)
        {
            string[] Play(bool recalls, bool isStopped)
            {
                Vec2 hidingPlace = isInBrush ? InBrush : new Vec2(20_000, 0);
                var (rig, blue, red, friend) = Start(Watcher, wasSeen ? Open : hidingPlace);
                if (wasSeen)
                {
                    Assert.NotNull(blue.Views[^1].Find(4));
                    rig.Host.World.Heroes[3].Position = hidingPlace;
                    Step(rig, 10);
                }
                Assert.Null(blue.Views[^1].Find(4));
                if (recalls) red.Order(1, Verb.Recall);
                for (int turn = 1; turn <= 20; turn++)
                {
                    // Blue tries to find out: is there someone to attack?
                    blue.Order(turn, Verb.AttackTarget, target: 4);
                    if (isStopped && turn == 8) red.Order(2, Verb.Hold);
                    Step(rig, 10);
                }
                Assert.Equal(recalls && !isStopped, rig.Host.World.Heroes[3].Position == new Vec2(68_000, 2_000));
                Assert.Equal(recalls ? 2 : 0, Heard(friend).Length);
                Assert.Empty(Heard(blue));
                return blue.Packets.Select(Convert.ToHexString).ToArray();
            }
            var quiet = Play(recalls: false, isStopped: false);
            Assert.True(quiet.Length > 100);
            Assert.Equal(quiet, Play(recalls: true, isStopped: false));
            Assert.Equal(quiet, Play(recalls: true, isStopped: true));
        }

        /// <summary>Someone who watches the fountain sees him appear. Where he came from is not his to know.</summary>
        [Fact]
        public void At_the_other_end_he_just_appears()
        {
            var (rig, blue, red, _) = Start(new Vec2(60_000, 5_000), Open);
            red.Order(1, Verb.Recall);
            Step(rig, 180);
            Assert.Equal(new Vec2(68_000, 2_000), blue.Views[^1].Find(4)!.Value.Position);
            Assert.Empty(Heard(blue));
        }
    }
}
