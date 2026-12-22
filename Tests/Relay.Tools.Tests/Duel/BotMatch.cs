using Relay.Client;
using Relay.Content;
using Relay.DevNet;
using Relay.Protocol;
using Relay.Server;
using Relay.Sim;

namespace Relay.Tools.Tests
{
    /// <summary>A whole match in this process: the real host, real clients, a pretend network and a pretend clock.</summary>
    internal sealed class BotMatch
    {
        private const int LongestTicks = 15 * 60 * Simulation.TicksPerSecond;
        private readonly long _limitMs;

        public BotMatch(MatchSettings settings, ulong seed, LinkConditions link, params int[] seats) : this(settings, seed, link, seats, null) { }

        public BotMatch(MatchSettings settings, ulong seed, LinkConditions link, int[] seats, Func<int, bool>? mashes = null, Simulation? simulation = null)
        {
            _limitMs = 60_000 + 35L * Math.Min(settings.TickLimit, LongestTicks);
            Host = new MatchHost(settings, Log.Add, simulation);
            for (int i = 0; i < seats.Length; i++)
            {
                var (near, far) = MemoryChannel.CreatePair(link, seed * 100 + (ulong)seats[i]);
                Host.Add(far);
                Bots.Add(new Bot(new MatchClient(near, settings.MatchId, seats[i]), seed, mashes?.Invoke(i) == true));
            }
        }

        public MatchHost Host { get; }
        public List<Bot> Bots { get; } = new();
        public List<string> Log { get; } = new();

        /// <summary>Until everyone knows the result and every channel is closed.</summary>
        public void Play()
        {
            for (long now = 0; now < _limitMs && Host.State != HostState.Done; now += 5)
            {
                foreach (var bot in Bots) bot.Update(now);
                Host.Advance(now);
            }
        }

        /// <summary>The match has a result, and every player knows exactly what happened, what the HP is and who won.</summary>
        public void AssertAllAgree(bool playsBack = true)
        {
            string about = ToString();
            Assert.True(Host.State == HostState.Done && Host.Result!.Outcome != MatchOutcome.Void, about);
            Assert.True(!Log.Any(l => l.Contains("refused") || l.Contains("dropped") || l.Contains("failed") || l.Contains("cannot")), about);

            // The truth, worked out again from the recorded orders.
            List<string>? truth = null;
            if (playsBack)
            {
                var replay = Host.ToReplay();
                Assert.Equal(ReplayOutcome.Match, ReplayVerifier.Verify(replay, RulesVersion.Current, MatchMaps.Find(replay.MapName)).Outcome);
                truth = new List<string>();
                var player = new ReplayPlayer(replay, MatchMaps.Find(replay.MapName));
                while (!player.IsAtEnd) truth.AddRange(player.Step().Events.Select(e => Line(CombatEventMessage.From(e))));
                Assert.Equal(Host.World.Heroes.Select(h => h.Hp), player.World.Heroes.Select(h => h.Hp));
            }

            foreach (var bot in Bots)
            {
                Assert.True(bot.Client.Status == ClientStatus.Finished, about);
                var result = bot.Client.State.Result!;
                Assert.Equal((Host.Result!.Outcome, Host.Result.Reason, Host.Result.Tick), (result.Outcome, result.Reason, result.Tick));
                var last = bot.Client.State.Newest!;
                Assert.Equal(Host.World.Tick, last.Tick);
                Assert.Equal(Host.World.Heroes.Select(h => (h.Hp, h.Position)), last.Heroes.Select(h => (h.Hp, h.Position)));

                // Every event once, in order, with the same content.
                var heard = bot.Events.Select(Line).ToList();
                Assert.Equal(truth ??= heard, heard);
                Assert.Equal(Host.Tally.ToString(), bot.Tally.ToString());

                // Counted here by hand, and what the events say adds up to the HP.
                foreach (var hero in last.Heroes)
                {
                    int seat = hero.EntityId - 1;
                    foreach (var slot in Enum.GetValues<AbilitySlot>())
                        Assert.Equal(bot.Events.Count(e => e.Kind == SimEventKind.CastStarted && e.SourceId == hero.EntityId && e.Amount == (int)slot), Host.Tally.Casts(seat, slot));
                    Assert.Equal(bot.Events.Count(e => e.Kind == SimEventKind.Blocked && e.TargetId == hero.EntityId), Host.Tally.Blocks(seat));
                    int lost = bot.Events.Where(e => e.TargetId == hero.EntityId && (e.Kind == SimEventKind.Damage || e.Kind == SimEventKind.Executed)).Sum(e => e.Amount);
                    Assert.Equal(hero.MaxHp - hero.Hp, lost);
                }
            }
        }

        private static string Line(CombatEventMessage e) => $"{e.Tick} {e.Number} {e.CastId} {e.SourceId} {e.TargetId} {e.Kind} {e.Amount} {e.Flags}";

        public override string ToString() =>
            $"tick {Host.World.Tick}, {Host.Result?.Outcome} {Host.Result?.Reason}, hp {string.Join(',', Host.World.Heroes.Select(h => h.Hp))}, {Host.Tally}\n{string.Join('\n', Log)}";

        /// <summary>A player that remembers everything it heard. It fights, or it presses anything at all.</summary>
        internal sealed class Bot
        {
            private readonly DuelPlayer? _player;
            private readonly RandomStream _random;
            private readonly MatchTally _tally = new();
            private int _next;

            public Bot(MatchClient client, ulong seed, bool mashes)
            {
                Client = client;
                _random = new RandomStream(seed, $"masher-{client.Seat}");
                if (mashes) return;
                _player = new DuelPlayer(client, seed);
                _player.Happened += Events.Add;
            }

            public MatchClient Client { get; }
            public List<CombatEventMessage> Events { get; } = new();
            public MatchTally Tally => _player?.Tally ?? _tally;

            public void Update(long now)
            {
                if (_player != null)
                {
                    _player.Update(now);
                    return;
                }
                Client.Update(now);
                while (Client.State.TryTakeEvent(out var e))
                {
                    Events.Add(e!);
                    _tally.Add(e!);
                }
                Mash();
            }

            // Mostly near someone, so that all this hits something as well.
            private void Mash()
            {
                if (Client.State.Newest is not { Tick: > 0 } view || view.Tick < _next || Client.Status != ClientStatus.Playing) return;
                _next = view.Tick + 1 + _random.Next(25);
                var me = view.Heroes[Client.Seat];
                Vec2 Way(int mm) => new(_random.Next(2 * mm + 1) - mm, _random.Next(2 * mm + 1) - mm);
                switch (_random.Next(14))
                {
                    case 0: Client.Move(me.Position + Way(8_000)); break; // also off the map
                    case 1: Client.Move(Way(3_000)); break;
                    case 2: Client.Stop(); break;
                    case 3: Client.Hold(); break;
                    case 4: case 5: case 6: Client.Attack(1 + _random.Next(WorldState.SeatCount)); break; // friends and the dead too
                    case 7: Client.Cast((AbilitySlot)_random.Next(AbilitySlots.Count), default); break;
                    case 8:
                        // Several on one tick.
                        Client.Cast((AbilitySlot)_random.Next(AbilitySlots.Count), Way(1_000));
                        Client.Cast((AbilitySlot)_random.Next(AbilitySlots.Count), Way(1_000_000));
                        break;
                    default:
                        var foe = view.Heroes.Where(h => h.Team != me.Team && h.Hp > 0).OrderBy(h => (h.Position - me.Position).LengthSquared).FirstOrDefault();
                        Client.Cast((AbilitySlot)_random.Next(AbilitySlots.Count), foe.Hp == 0 ? Way(5) : foe.Position - me.Position);
                        break;
                }
            }
        }
    }
}
