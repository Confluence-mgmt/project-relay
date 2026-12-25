using Relay.Client;
using Relay.Content;
using Relay.DevNet;
using Relay.Protocol;
using Relay.Server;
using Relay.Sim;

namespace Relay.Tools.Tests
{
    /// <summary>
    /// The real server and the real client: he holds F at the Smith, and his connection goes. Nobody claims who is not there (SPEC sections 10 and 22), and
    /// whoever is there can still claim.
    /// </summary>
    public class LostClaimTests
    {
        private const ulong MatchId = 7;

        /// <summary>The Smith has come some ticks ago, and his next strike is far away.</summary>
        private const int Kneels = 4_520;

        public enum Loss
        {
            /// <summary>He leaves, and the server hears it.</summary>
            Closed,

            /// <summary>The cable is out. His game goes on and notices nothing yet.</summary>
            Cut,

            /// <summary>The window is gone, without a word to anyone.</summary>
            Killed,
        }

        private sealed class Player
        {
            public Player(MatchHost host, int seat, LinkConditions? link)
            {
                var (near, far) = MemoryChannel.CreatePair(link ?? LinkConditions.Perfect, (ulong)seat + 1);
                host.Add(far);
                Wire = new Wire(near);
                Client = new MatchClient(Wire, MatchId, seat);
            }

            public Wire Wire { get; }
            public MatchClient Client { get; }
            public bool IsKilled { get; set; }
        }

        /// <summary>Nothing gets through while it is cut, not even what the channel itself says.</summary>
        private sealed class Wire : IChannel
        {
            private readonly IChannel _inner;
            public Wire(IChannel inner) => _inner = inner;
            public bool IsCut { get; set; }
            public ChannelState State => _inner.State;
            public ChannelCloseReason CloseReason => _inner.CloseReason;
            public void Close() => _inner.Close();
            public void Dispose() => _inner.Dispose();
            public ChannelSendResult Send(ChannelLane lane, ReadOnlySpan<byte> bytes) => IsCut ? ChannelSendResult.Accepted : _inner.Send(lane, bytes);
            public bool TryReceive(out ChannelMessage message) => _inner.TryReceive(out message);

            public void Poll(long nowMs)
            {
                if (!IsCut) _inner.Poll(nowMs);
            }
        }

        /// <summary>Blue and red beside the kneeling Smith, everybody else at home.</summary>
        private sealed class Pit
        {
            private readonly List<Player> _players = new();
            private long _now;

            public Pit(LinkConditions? link = null, BotSkill? bots = null)
            {
                Host = new MatchHost(new MatchSettings { MatchId = MatchId, StartPlayers = 2, Map = MatchMaps.FullCrossroads, Bots = bots }, Log.Add);
                Blue = Add(0, link);
                Red = Add(3);
                while (World.Tick < Kneels) Run(100);
                foreach (int seat in new[] { 0, 3 })
                {
                    World.Heroes[seat].Position = new Vec2(0, seat == 0 ? 2_000 : -2_000);
                    World.Heroes[seat].ImmuneEndTick = 99_999;
                }
                World.SmithMemory = Kneeling();
                Run(300);
                Assert.True(Blue.Client.State.Newest!.Smith!.IsKneeling);
            }

            public MatchHost Host { get; }
            public List<string> Log { get; } = new();
            public WorldState World => Host.World;
            public Player Blue { get; }
            public Player Red { get; }

            /// <summary>What everybody hears of him.</summary>
            public List<SmithEventMessage> Heard { get; } = new();

            public IEnumerable<int> Claiming => World.SmithMemory.Claims.Select(c => c.HeroId);

            /// <summary>Another try at the seat.</summary>
            public Player Add(int seat, LinkConditions? link = null)
            {
                var player = new Player(Host, seat, link);
                _players.Add(player);
                return player;
            }

            public void Run(int ms)
            {
                for (long end = _now + ms; _now < end;)
                {
                    _now += 5;
                    foreach (var player in _players) if (!player.IsKilled) player.Client.Update(_now);
                    Host.Advance(_now);
                    while (_players.Count > 1 && _players[1].Client.State.TryTakeSmithEvent(out var said)) Heard.Add(said!);
                }
                Assert.True(Host.State is HostState.Waiting or HostState.Playing, string.Join("\n", Log));
            }

            public void Lose(Loss how)
            {
                if (how == Loss.Closed) Blue.Client.Close();
                else if (how == Loss.Cut) Blue.Wire.IsCut = true;
                else Blue.IsKilled = true;
            }

            /// <summary>By his own rules: he comes, strikes twice, and hero 2 blocks both.</summary>
            private static SmithState Kneeling()
            {
                var state = new SmithState();
                var heroes = new[] { new SmithHero(2, Team.Blue, new Vec2(0, 5_000), true) };
                for (int tick = 4_500; !state.IsKneeling; tick++)
                {
                    state = state.Strike(tick, heroes).Next;
                    if (state.WaveIsOpen) state = state.Block(tick, 2, heroes[0].Place, Direction.From(new Vec2(0, 1))).Next;
                }
                // The return to come belongs to those strikes.
                return state.Strike(state.Return!.Value.LeaveTick, heroes).Next;
            }
        }

        [Theory]
        [InlineData(Loss.Closed)]
        [InlineData(Loss.Cut)]
        [InlineData(Loss.Killed)]
        public void Nobody_claims_who_is_not_there(Loss how)
        {
            var pit = new Pit();
            Assert.True(pit.Blue.Client.Claim());
            pit.Run(500);
            Assert.Equal(new[] { 1 }, pit.Claiming);
            pit.Lose(how);
            pit.Run(700);
            Assert.Empty(pit.Claiming);
            Assert.Equal((SmithEventKind.ClaimBroken, 1, ClaimBreak.LetGo), (pit.Heard[^1].Kind, pit.Heard[^1].HeroId, pit.Heard[^1].ClaimBreak));
            Assert.True(pit.World.SmithMemory.IsKneeling);
            // Once, and in the recording, or the match would go another way when it is played again.
            Assert.Equal(new[] { Verb.Claim, Verb.LetGo }, pit.Host.ToReplay().Commands.Where(c => c.Stamped.Command.Seat == 0).Select(c => c.Stamped.Command.Verb));

            // And he stands in nobody's way.
            pit.Red.Client.Claim();
            pit.Run(2_300);
            Assert.Equal((SmithEventKind.Claimed, 4), (pit.Heard[^1].Kind, pit.Heard[^1].HeroId));
            Assert.Null(pit.World.SmithMemory.BlueRam);
        }

        /// <summary>A bad connection is not a lost one, and neither is a moment without any. The real client says something on every tick.</summary>
        [Fact]
        public void A_bad_connection_still_claims()
        {
            var pit = new Pit(new LinkConditions(delayMs: 70, jitterMs: 20, lossPerThousand: 100, reorderPerThousand: 50));
            pit.Blue.Client.Claim();
            pit.Run(800);
            Assert.Equal(new[] { 1 }, pit.Claiming);
            pit.Lose(Loss.Cut);
            pit.Run(300);
            pit.Blue.Wire.IsCut = false;
            pit.Run(1_300);
            Assert.Equal((SmithEventKind.Claimed, 1), (pit.Heard[^1].Kind, pit.Heard[^1].HeroId));
        }

        /// <summary>The cable is in again before the server gave him up. His claim is over, and all he does from then on counts, under the right number.</summary>
        [Fact]
        public void He_is_heard_again()
        {
            var pit = new Pit();
            pit.Blue.Client.Claim();
            pit.Run(500);
            pit.Lose(Loss.Cut);
            pit.Run(1_000);
            Assert.Empty(pit.Claiming);
            pit.Blue.Client.Move(new Vec2(1_000, 2_000)); // on its way when the cable comes back
            pit.Run(100);
            pit.Blue.Wire.IsCut = false;
            pit.Run(500);
            Assert.True(pit.Host.TakenSeats[0]);
            Assert.Empty(pit.Claiming); // he holds F, and that is no press
            Assert.Equal(new Vec2(1_000, 2_000), pit.World.Heroes[0].Position);
            pit.Blue.Client.Claim();
            pit.Run(300);
            Assert.Equal(new[] { 1 }, pit.Claiming);
            pit.Blue.Client.Move(new Vec2(200_000, 0));
            pit.Run(300);
            Assert.True(pit.Blue.Client.State.TryTakeRefusal(out var refused));
            Assert.Equal((4, OrderRefusal.OutsideMap), (refused!.Sequence, refused.Reason));
            Assert.Equal(4, pit.Blue.Client.State.Newest!.LastSequence);
        }

        /// <summary>In the seconds before a bot comes, and after: the claim of before is not his, and a new press is.</summary>
        [Theory]
        [InlineData(200)]
        [InlineData(3_000)]
        [InlineData(8_000)]
        public void He_comes_back_to_his_seat(int awayMs)
        {
            var pit = new Pit(bots: BotSkill.Regular);
            pit.Blue.Client.Claim();
            pit.Run(500);
            pit.Lose(Loss.Closed);
            pit.Run(100);
            Assert.Empty(pit.Claiming);
            foreach (int seat in new[] { 0, 1, 2, 4, 5 }) pit.World.Heroes[seat].Position = CrossroadsMap.Spawns[seat]; // or a bot would claim, and may (T-124)
            pit.Run(awayMs - 100);
            Assert.Empty(pit.Claiming);
            Assert.Equal((false, awayMs > 5_000), (pit.Host.TakenSeats[0], pit.Host.BotSeats[0]));
            var again = pit.Add(0);
            pit.Run(300);
            Assert.Equal((ClientStatus.Playing, true, false), (again.Client.Status, pit.Host.TakenSeats[0], pit.Host.BotSeats[0]));
            Assert.Empty(pit.Claiming);
            Assert.DoesNotContain(pit.Heard, e => e.Kind == SmithEventKind.Claimed);
            pit.World.Heroes[0].Position = new Vec2(0, 2_000); // the bot has gone its way
            again.Client.Claim();
            pit.Run(2_300);
            Assert.Equal((SmithEventKind.Claimed, 1), (pit.Heard[^1].Kind, pit.Heard[^1].HeroId));
        }

        /// <summary>A bot in seat 1 begins a claim, and no foe is near. The two players have gone home.</summary>
        private static Pit BotClaims()
        {
            var pit = new Pit(bots: BotSkill.Strong);
            foreach (int seat in new[] { 0, 2, 3, 4, 5 }) pit.World.Heroes[seat].Position = CrossroadsMap.Spawns[seat];
            pit.World.Heroes[1].Position = new Vec2(-2_000, 0);
            pit.World.Heroes[1].Hp = pit.World.Heroes[1].MaxHp; // it was on its way home, hurt
            pit.World.Heroes[1].RecallStartTick = null;
            for (int i = 0; i < 100 && !pit.Claiming.Any(); i++) pit.Run(20);
            Assert.Equal((true, 2), (pit.Host.BotSeats[1], Assert.Single(pit.Claiming)));
            return pit;
        }

        /// <summary>Nobody holds the seat of a bot, and still somebody is there.</summary>
        [Fact]
        public void A_bot_keeps_its_claim()
        {
            var pit = BotClaims();
            pit.Run(2_300);
            Assert.Equal((SmithEventKind.Claimed, 2), (pit.Heard[^1].Kind, pit.Heard[^1].HeroId));
            Assert.DoesNotContain(pit.Host.ToReplay().Commands, c => c.Stamped.Command.Verb == Verb.LetGo);
        }

        /// <summary>He takes the seat while the bot in it claims. He has not pressed F, so that claim ends. His own press counts.</summary>
        [Fact]
        public void The_claim_of_a_bot_is_not_his()
        {
            var pit = BotClaims();
            pit.Run(500);
            Assert.Equal(new[] { 2 }, pit.Claiming);
            var back = pit.Add(1);
            pit.Run(300);
            Assert.Equal((ClientStatus.Playing, true, false), (back.Client.Status, pit.Host.TakenSeats[1], pit.Host.BotSeats[1]));
            Assert.Empty(pit.Claiming);
            Assert.Equal((SmithEventKind.ClaimBroken, 2, ClaimBreak.LetGo), (pit.Heard[^1].Kind, pit.Heard[^1].HeroId, pit.Heard[^1].ClaimBreak));
            pit.Run(2_300);
            Assert.True(pit.World.SmithMemory.IsKneeling);

            back.Client.Claim();
            pit.Run(2_300);
            Assert.Equal((SmithEventKind.Claimed, 2), (pit.Heard[^1].Kind, pit.Heard[^1].HeroId));
            Assert.Single(pit.Host.ToReplay().Commands, c => c.Stamped.Command.Verb == Verb.LetGo);
            Assert.Equal(1, back.Client.State.Newest!.LastSequence); // numbered as if nothing had been
        }
    }
}
