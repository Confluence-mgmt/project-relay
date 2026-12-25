using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Relay.Client.Rooms;
using Relay.DevNet;
using Relay.Service;
using UnityStandIns;

namespace Relay.Game.Tests
{
    /// <summary>The same screens with the real room service and a real match server on this machine.</summary>
    public class RealServiceTests
    {
        private sealed class Believer : IIdentityCheck
        {
            public Task<Identity> CheckAsync(string proof, CancellationToken stop) => Task.FromResult(new Identity(proof, proof));
        }

        [Test]
        public async Task There_and_back()
        {
            var log = new ConcurrentQueue<string>();
            await using ServiceHost service = await ServiceHost.StartAsync(new ServiceSettings { TickLimit = 60, Bots = "beginner" }, new Believer(), log.Enqueue);
            Func<int, Relay.Protocol.IChannel> network = MatchNetwork.ConnectLocal;
            MatchNetwork.ConnectLocal = port => UdpDevChannel.Connect(new IPEndPoint(IPAddress.Loopback, port));
            var rig = new LobbyRig(() => new RoomsOnline(service.Address, () => Task.FromResult("Jo")));
            try
            {
                rig.Duel.Load(() => DuelRules.Of(false, isMatch: true));
                Until("connected", () => rig.Window.Rooms.Status == RoomClientStatus.Online);
                rig.Click("Practice against bots");
                rig.Click("Strong");
                for (int match = 1; match <= 2; match++)
                {
                    if (match == 1) rig.Click("Play");
                    Until("the heroes", () => rig.Window.Screen == LobbyScreen.Pick);
                    CollectionAssert.Contains(rig.Words, "Jo");
                    Assert.AreEqual("strong", rig.Window.Rooms.Room.BotLevel);
                    rig.Click("Kite");
                    Until("he looks at her", () => rig.Window.Rooms.Room.You.Hero == "kite");
                    rig.Click("Lock in");
                    Until("the match", () => rig.Window.Screen == LobbyScreen.Match || rig.Window.Screen == LobbyScreen.Result);
                    Until("its result", () => rig.Window.Screen == LobbyScreen.Result && rig.Window.Rooms.Room.Phase == RoomPhase.Results && rig.Words.Contains("DRAW"));
                    rig.Click("Play again");
                }
                // Practice goes on by itself, up to the heroes of the next match.
                Until("the heroes once more", () => rig.Window.Screen == LobbyScreen.Pick);
                rig.Click("Leave");
                rig.Click("Really? Press again");
                Until("the start", () => rig.Window.Screen == LobbyScreen.Start);
            }
            finally
            {
                rig.Close();
                MatchNetwork.ConnectLocal = network;
            }

            void Until(string what, Func<bool> isSo) => RealServiceTests.Until(rig, log, what, isSo);
        }

        /// <summary>The match server takes only the newest pass for a seat, and each for a minute. Here he comes with the one before it, and still gets in.</summary>
        [Test]
        public async Task With_a_pass_that_was_replaced()
        {
            var log = new ConcurrentQueue<string>();
            await using ServiceHost service = await ServiceHost.StartAsync(new ServiceSettings { TickLimit = 600, Bots = "beginner" }, new Believer(), log.Enqueue);
            Func<int, Relay.Protocol.IChannel> network = MatchNetwork.ConnectLocal;
            MatchNetwork.ConnectLocal = port => UdpDevChannel.Connect(new IPEndPoint(IPAddress.Loopback, port));
            Slow slow = null;
            var rig = new LobbyRig(() => slow = new Slow(new RoomsOnline(service.Address, () => Task.FromResult("Jo"))));
            try
            {
                rig.Duel.Load(() => DuelRules.Of(false, isMatch: true));
                Until(rig, log, "connected", () => rig.Window.Rooms.Status == RoomClientStatus.Online);
                rig.Click("Practice against bots");
                rig.Click("Play");
                Until(rig, log, "the heroes", () => rig.Window.Screen == LobbyScreen.Pick);
                rig.Click("Kite");
                Until(rig, log, "he looks at her", () => rig.Window.Rooms.Room.You.Hero == "kite");
                rig.Click("Lock in");
                bool wasRefused = false;
                Until(rig, log, "the match", () =>
                {
                    wasRefused |= rig.Duel.Session?.Client.State.JoinRefusal == Relay.Protocol.JoinRefusal.BadToken;
                    return rig.Window.Screen == LobbyScreen.Match;
                });
                Assert.IsTrue(wasRefused, "or this shows nothing");
                Assert.AreEqual(2, slow.Asked);
            }
            finally
            {
                rig.Close();
                MatchNetwork.ConnectLocal = network;
            }
        }

        /// <summary>Its first pass is one that another has replaced already.</summary>
        private sealed class Slow : IRooms
        {
            private readonly IRooms inner;
            private Replaced late;
            public Slow(IRooms inner) => this.inner = inner;
            public int Asked { get; private set; }

            public IMatchPassWish AskForPass(ulong matchId)
            {
                IMatchPassWish wish = inner.AskForPass(matchId);
                return Asked++ > 0 ? wish : late = new Replaced(wish, () => inner.AskForPass(matchId));
            }

            public void Update(long nowMs)
            {
                inner.Update(nowMs);
                late?.GoOn();
            }

            public RoomClientStatus Status => inner.Status;
            public RoomProblem Problem => inner.Problem;
            public LobbyRoom Room => inner.Room;
            public RoomGoodbye Goodbye => inner.Goodbye;
            public bool IsForgotten => inner.IsForgotten;
            public bool IsEnding => inner.IsEnding;
            public long MsUntil(long serviceMs) => inner.MsUntil(serviceMs);
            public IRoomPress Open() => inner.Open();
            public IRoomPress Join(string code) => inner.Join(code);
            public IRoomPress Do(RoomAction action, int seat, string hero, int guest, string botLevel) => inner.Do(action, seat, hero, guest, botLevel);
            public void Dispose() => inner.Dispose();
        }

        /// <summary>
        /// Asks for the second pass only when it has the first. With both questions open at once the second can overtake: while the match server starts, each is asked
        /// again every half second on its own. Then the first pass is the newest one, and good.
        /// </summary>
        private sealed class Replaced : IMatchPassWish
        {
            private readonly IMatchPassWish first;
            private readonly Func<IMatchPassWish> ask;
            private IMatchPassWish second;
            public Replaced(IMatchPassWish first, Func<IMatchPassWish> ask) => (this.first, this.ask) = (first, ask);
            public void GoOn() => second ??= first.IsDone ? ask() : null;
            public bool IsDone => second != null && second.IsDone;
            public RoomProblem Problem => first.Problem;
            public MatchPass Pass => first.Pass;
        }

        // Its clock is the real one, and so are its waits.
        private static void Until(LobbyRig rig, ConcurrentQueue<string> log, string what, Func<bool> isSo)
        {
            var watch = Stopwatch.StartNew();
            while (!isSo())
            {
                Assert.Less(watch.Elapsed.TotalSeconds, 60, $"waiting for {what}, on {rig.Window.Screen}: {rig.All}\n{string.Join("\n", log.TakeLast(10))}");
                Engine.Frame();
                Thread.Sleep(10);
            }
            Engine.Frame();
        }
    }
}
