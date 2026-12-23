#if RELAY_DEV
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading;
using Relay.Client;
using Relay.Content;
using Relay.Protocol;
using Relay.Server;
using Relay.Sim;

namespace Relay.Load
{
    /// <summary>Everybody who plays in some matches, in one process. Arguments: how many people, then the ports.</summary>
    internal static class LoadPlayers
    {
        public const string Word = "play";
        private const int FrameMs = 5;

        public static int Run(string[] args)
        {
            ParentWatch.Start();
            int people = int.Parse(args[0], CultureInfo.InvariantCulture);
            var channels = new List<IChannel>();
            var players = new List<LoadPlayer>();
            foreach (string port in args.Skip(1))
                for (int i = 0; i < people; i++)
                {
                    // In turn, so that two people are on two sides.
                    int seat = i % 2 == 0 ? i / 2 : 3 + i / 2;
                    channels.Add(LocalNetwork.Connect(int.Parse(port, CultureInfo.InvariantCulture)));
                    players.Add(new LoadPlayer(new MatchClient(channels[^1], 1, seat), (ulong)players.Count + 1));
                }
            var clock = Stopwatch.StartNew();
            while (players.Any(p => p.Client.Status < ClientStatus.Finished))
            {
                foreach (var player in players) player.Update(clock.ElapsedMilliseconds);
                Thread.Sleep(FrameMs);
            }
            foreach (var channel in channels) channel.Dispose();
            return players.All(p => p.Client.Status == ClientStatus.Finished) ? 0 : 1;
        }
    }

    /// <summary>
    /// Somebody who keeps a server busy as a person does: he goes to his place, hits what is near, uses every button, clicks a few times a second, runs when he is hurt and
    /// comes back. He plays badly, but the server cannot tell.
    /// </summary>
    internal sealed class LoadPlayer
    {
        private const int SeeMm = 9_000, BetweenClicksMs = 250;

        private readonly RandomStream _random;
        private readonly Vec2 _place;
        private long _nextClick;

        public LoadPlayer(MatchClient client, ulong seed)
        {
            Client = client;
            _random = new RandomStream(seed, "load-player");
            // One above, one below and one in the middle, on both sides.
            var road = (client.Seat % 3) switch { 0 => CrossroadsMap.Road(Lane.Upper).Points, 1 => CrossroadsMap.Road(Lane.Lower).Points, _ => null };
            _place = road == null ? default : road[road.Count / 2];
        }

        public MatchClient Client { get; }

        public void Update(long nowMs)
        {
            Client.Update(nowMs);
            while (Client.State.TryTakeEvent(out _)) { }
            while (Client.State.TryTakeRefusal(out _)) { }
            while (Client.State.TryTakeAnnouncement(out _)) { }
            if (nowMs < _nextClick || Client.Status != ClientStatus.Playing || Client.State.Newest is not { Tick: > 0 } view) return;
            _nextClick = nowMs + BetweenClicksMs / 2 + _random.Next(BetweenClicksMs);
            if (view.Find(Client.HeroId) is not HeroSnapshot me || me.Hp == 0) return;

            if (me.Hp * 4 < me.MaxHp)
            {
                Client.Move(CrossroadsMap.Fountains[(int)me.Team].Center);
                return;
            }
            var foes = view.Heroes.Where(h => h.Team != me.Team && h.Hp > 0).Select(h => (h.EntityId, h.Position))
                .Concat((view.Match?.Units ?? Array.Empty<UnitSnapshot>()).Where(u => u.Team != me.Team && u.Hp > 0).Select(u => (EntityId: u.Id, u.Position)))
                .Where(f => (f.Position - me.Position).LengthSquared < (long)SeeMm * SeeMm).ToArray();
            if (foes.Length == 0)
            {
                Client.Move(_place + new Vec2(_random.Next(6_001) - 3_000, _random.Next(6_001) - 3_000));
                return;
            }
            var foe = foes.OrderBy(f => (f.Position - me.Position).LengthSquared).First();
            if (_random.Next(4) == 0) Client.Cast((AbilitySlot)_random.Next(AbilitySlots.Count), foe.Position - me.Position);
            else Client.Attack(foe.EntityId);
        }
    }
}
#endif
