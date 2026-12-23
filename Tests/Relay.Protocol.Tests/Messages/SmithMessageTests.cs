using Relay.Protocol;
using Relay.Sim;

namespace Relay.Protocol.Tests.Messages
{
    public class SmithMessageTests
    {
        private static readonly Vec2 Way = new(Direction.Scale, 0), Place = new(-7_001, 19);

        private static MessageRefusal Send(Message sent, out Message? got)
        {
            var buffer = new byte[MessageCodec.MaxMessageBytes];
            got = null;
            var refusal = MessageCodec.Encode(sent, buffer, out int length);
            return refusal != MessageRefusal.None ? refusal : MessageCodec.Decode(buffer.AsSpan(0, length), MessageSender.Server, out got);
        }

        private static SnapshotMessage With(SmithSnapshot? smith, int tick = 600)
        {
            var world = new WorldState(1, Enumerable.Repeat(HeroDef.Jinwoo, WorldState.SeatCount).ToArray());
            return new SnapshotMessage(tick, 0, new[] { HeroSnapshot.From(world.Heroes[0], 0, 0) }, OwnSnapshot.From(world.Heroes[0], 0, 0), smith: smith);
        }

        private static SmithSnapshot Smith(bool isHere = true, int seals = 2, Vec2? aim = null, SmithReturnSnapshot? back = null, SmithClaimSnapshot[]? claims = null, SmithRamsSnapshot? blue = null, SmithRamsSnapshot? red = null) =>
            new(isHere, seals, aim, back, claims ?? Array.Empty<SmithClaimSnapshot>(), blue, red);

        private static string Say(SmithSnapshot s) => string.Join(" ", s.IsHere, s.BrokenSeals, s.Aim, s.Return?.HeroId, s.Return?.Place, s.Return?.Direction, s.Return?.LeaveTick,
            string.Join(",", s.Claims.Select(c => (c.HeroId, c.StartTick, c.Ping))), s.BlueRams?.Lane, s.BlueRams?.WaveTick, s.BlueRams?.Count, s.RedRams?.Lane, s.RedRams?.WaveTick, s.RedRams?.Count);

        [Fact]
        public void All_of_him_arrives()
        {
            var claims = new[] { new SmithClaimSnapshot(5, 580, SmithLane.Lower), new SmithClaimSnapshot(2, 580, null), new SmithClaimSnapshot(1, 599, SmithLane.Upper) };
            foreach (var smith in new[]
            {
                Smith(seals: 0), Smith(seals: 1, aim: Way), Smith(back: new SmithReturnSnapshot(6, Place, Way, 611), claims: claims),
                Smith(false, 0, blue: new SmithRamsSnapshot(SmithLane.Upper, 602, 3), red: new SmithRamsSnapshot(SmithLane.Lower, 1_234, 4)),
            })
            {
                Assert.Equal(MessageRefusal.None, Send(With(smith), out var got));
                Assert.Equal(Say(smith), Say(((SnapshotMessage)got!).Smith!));

                // In a delta too it is all of him, and gone means gone.
                var delta = With(smith, 602).DeltaFrom(With(null));
                Assert.Equal(MessageRefusal.None, Send(delta, out got));
                Assert.Equal(Say(smith), Say(((SnapshotMessage)got!).ApplyTo(With(null)).Smith!));
                Assert.Null(With(null, 602).DeltaFrom(With(smith)).ApplyTo(With(smith)).Smith);
            }
        }

        [Fact]
        public void What_cannot_be_is_refused()
        {
            var claim = new SmithClaimSnapshot(1, 590, null);
            foreach (var (why, smith) in new[]
            {
                (MessageRefusal.OutOfRange, Smith(seals: 3)), (MessageRefusal.OutOfRange, Smith(seals: 1, aim: new Vec2(1, 1))),
                (MessageRefusal.OutOfRange, Smith(back: new SmithReturnSnapshot(21, Place, Way, 611))), (MessageRefusal.OutOfRange, Smith(back: new SmithReturnSnapshot(1, Place, Way, 599))),
                (MessageRefusal.OutOfRange, Smith(back: new SmithReturnSnapshot(1, new Vec2(1_000_000, 0), Way, 611))), (MessageRefusal.OutOfRange, Smith(back: new SmithReturnSnapshot(1, Place, default, 611))),
                (MessageRefusal.OutOfRange, Smith(claims: new[] { new SmithClaimSnapshot(1, 601, null) })), (MessageRefusal.OutOfRange, Smith(claims: new[] { new SmithClaimSnapshot(0, 590, null) })),
                (MessageRefusal.UnknownEnum, Smith(claims: new[] { new SmithClaimSnapshot(1, 590, (SmithLane)3) })), (MessageRefusal.BadOrder, Smith(claims: new[] { claim, claim })),
                (MessageRefusal.BadOrder, Smith(claims: new[] { claim, new SmithClaimSnapshot(2, 589, null) })), (MessageRefusal.BadCount, Smith(claims: Enumerable.Repeat(claim, 7).ToArray())),
                (MessageRefusal.UnknownEnum, Smith(blue: new SmithRamsSnapshot((SmithLane)3, 700, 1))), (MessageRefusal.OutOfRange, Smith(red: new SmithRamsSnapshot(SmithLane.Upper, 599, 1))),
                (MessageRefusal.OutOfRange, Smith(red: new SmithRamsSnapshot(SmithLane.Upper, 700, 0))), (MessageRefusal.OutOfRange, Smith(red: new SmithRamsSnapshot(SmithLane.Upper, 700, 256))),
                (MessageRefusal.Contradiction, Smith(isHere: false)), (MessageRefusal.Contradiction, Smith(seals: 1, claims: new[] { claim })), (MessageRefusal.Contradiction, Smith(aim: Way)),
            }) Assert.Equal(why, Send(With(smith), out _));
        }

        /// <summary>Each kind with exactly what it has, and nothing else.</summary>
        [Fact]
        public void Every_kind_of_event()
        {
            foreach (var kind in Enum.GetValues<SmithEventKind>())
            {
                bool isClaim = kind is SmithEventKind.ClaimStarted or SmithEventKind.ClaimBroken or SmithEventKind.Claimed;
                bool isWave = kind is SmithEventKind.WaveLeft or SmithEventKind.SealBroken or SmithEventKind.ReturnLeft;
                bool hasWay = isWave || kind is SmithEventKind.WindupStarted or SmithEventKind.AimLocked;
                int hero = isClaim || kind is SmithEventKind.SealBroken or SmithEventKind.ReturnLeft ? 4 : 0;
                SmithEventMessage Make(int hero, bool team, bool place, bool way, bool why, bool lane) => new(9, 8, kind, hero, team ? Team.Red : null, place ? Place : null, way ? Way : null,
                    why ? ClaimBreak.Died : ClaimBreak.None, lane ? SmithLane.Lower : null);
                bool isBroken = kind == SmithEventKind.ClaimBroken, isDone = kind == SmithEventKind.Claimed;

                Assert.Equal(MessageRefusal.None, Send(Make(hero, isClaim, isWave, hasWay, isBroken, isDone), out var got));
                var read = (SmithEventMessage)got!;
                Assert.Equal((9, 8, kind, hero, isClaim ? Team.Red : (Team?)null, isWave ? Place : (Vec2?)null, hasWay ? Way : (Vec2?)null),
                    (read.Tick, read.Number, read.Kind, read.HeroId, read.Team, read.Place, read.Direction));
                Assert.Equal((isBroken ? ClaimBreak.Died : ClaimBreak.None, isDone ? SmithLane.Lower : (SmithLane?)null), (read.ClaimBreak, read.Lane));

                foreach (var wrong in new[]
                {
                    Make(4 - hero, isClaim, isWave, hasWay, isBroken, isDone), Make(hero, !isClaim, isWave, hasWay, isBroken, isDone), Make(hero, isClaim, !isWave, hasWay, isBroken, isDone),
                    Make(hero, isClaim, isWave, !hasWay, isBroken, isDone), Make(hero, isClaim, isWave, hasWay, !isBroken, isDone), Make(hero, isClaim, isWave, hasWay, isBroken, !isDone),
                }) Assert.Equal(MessageRefusal.Contradiction, Send(wrong, out _));
            }
            Assert.Equal(MessageRefusal.UnknownEnum, Send(new SmithEventMessage(1, 1, (SmithEventKind)14), out _));
            Assert.Equal(MessageRefusal.UnknownEnum, Send(new SmithEventMessage(1, 1, SmithEventKind.Claimed, 1, Team.Blue, lane: (SmithLane)3), out _));
            Assert.Equal(MessageRefusal.OutOfRange, Send(new SmithEventMessage(1, 0, SmithEventKind.Warned), out _));
            Assert.Equal(MessageRefusal.OutOfRange, Send(new SmithEventMessage(1, 1, SmithEventKind.ClaimStarted, 7, Team.Blue), out _));
        }
    }
}
