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
                rig.Click("Leave");
                Until("the start", () => rig.Window.Screen == LobbyScreen.Start);
            }
            finally
            {
                rig.Close();
                MatchNetwork.ConnectLocal = network;
            }

            // Its clock is the real one, and so are its waits.
            void Until(string what, Func<bool> isSo)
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
}
