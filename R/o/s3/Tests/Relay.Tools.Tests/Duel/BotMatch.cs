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

        public BotMatch(MatchSettings settings, ulong seed, LinkConditions link, int[] seats, Func<int, bool>? mashes = null, Simulation? simulation = null, bool predicts = false)
        {
            _limitMs = 60_000 + 35L * Math.Min(settings.TickLimit, LongestTicks);
            Host = new MatchHost(settings, Log.Add, simulation);
            // It also moves the packets of a player to other moments, and then the same seed plays another duel.
            var rules = predicts ? new OwnHeroRules(settings.Heroes, settings.Map?.Map) : null;
            for (int i = 0; i < seats.Length; i++)
            {
                var (near, far) = MemoryChannel.CreatePair(link, seed * 100 + (ulong)seats[i]);
                Host.Add(far);
                Bots.Add(new Bot(new MatchClient(near, settings.MatchId, seats[i], rules), seed, mashes?.Invoke(i) == true));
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

        /// <summary>
        /// The match has a result, and every player knows who won and exactly what he may know: everything about his own team, and
        /// what his team could see of the other. What that is, is worked out here from the recorded orders and the map.
        /// </summary>
        /// <param name="rules">What the match was played with, when it is not the usual.</param>
        public void AssertAllAgree(Func<WorldState, Simulation>? rules = null)
        {
            string about = ToString();
            Assert.True(Host.State == HostState.Done && Host.Result!.Outcome != MatchOutcome.Void, about);
            Assert.True(!Log.Any(l => l.Contains("refused") || l.Contains("dropped") || l.Contains("failed") || l.Contains("cannot")), about);

            // The truth, worked out again from the recorded orders.
            var replay = Host.ToReplay();
            var map = MatchMaps.Find(replay.MapName);
            if (rules == null) Assert.Equal(ReplayOutcome.Match, ReplayVerifier.Verify(replay, RulesVersion.Current, map).Outcome);
            var player = rules == null ? new ReplayPlayer(replay, map) : new ReplayPlayer(replay, rules);
            var truth = new List<SimEvent>();
            var told = new[] { new Teller(Team.Blue), new Teller(Team.Red) };
            while (!player.IsAtEnd)
            {
                var alive = player.World.Heroes.Select(h => h.IsAlive).ToArray();
                var events = player.Step().Events;
                truth.AddRange(events);
                foreach (var teller in told) teller.Tick(player.World, alive, map!.Map.Sight, events);
            }
            Assert.Equal(Host.World.Heroes.Select(h => (h.Hp, h.Position)), player.World.Heroes.Select(h => (h.Hp, h.Position)));

            // The server's own books have all of it, counted here by hand, and what the events say adds up to the HP.
            foreach (var hero in Host.World.Heroes)
            {
                foreach (var slot in Enum.GetValues<AbilitySlot>())
                    Assert.Equal(truth.Count(e => e.Kind == SimEventKind.CastStarted && e.SourceId == hero.EntityId && e.Amount == (int)slot), Host.Tally.Casts(hero.Seat, slot));
                Assert.Equal(truth.Count(e => e.Kind == SimEventKind.Blocked && e.TargetId == hero.EntityId), Host.Tally.Blocks(hero.Seat));
                Assert.Equal(hero.Def.MaxHp - hero.Hp, Lost(truth.Select(CombatEventMessage.From), hero.EntityId));
            }

            foreach (var bot in Bots)
            {
                Assert.True(bot.Client.Status == ClientStatus.Finished, about);
                var result = bot.Client.State.Result!;
                Assert.Equal((Host.Result!.Outcome, Host.Result.Reason, Host.Result.Tick), (result.Outcome, result.Reason, result.Tick));
                var team = Host.World.Heroes[bot.Client.Seat].Team;
                var teller = told[(int)team];
                var last = bot.Client.State.Newest!;
                Assert.Equal(Host.World.Tick, last.Tick);
                Assert.Equal(Host.World.Heroes.Where(h => teller.Seen[h.Seat]).Select(h => (h.EntityId, h.Hp, h.Position)), last.Heroes.Select(h => (h.EntityId, h.Hp, h.Position)));

                // Every event he may know once, in order, with the same content. And not one more.
                Assert.Equal(teller.Told, Lines(bot.Events));
                Assert.Equal(Host.FinalLineOf(team), bot.Tally.FinalLine(last, result));

                // Of his own team he has heard every hit.
                foreach (var hero in Host.World.Heroes.Where(h => h.Team == team)) Assert.Equal(hero.Def.MaxHp - hero.Hp, Lost(bot.Events, hero.EntityId));
            }
        }

        private static int Lost(IEnumerable<CombatEventMessage> events, int entityId) =>
            events.Where(e => e.TargetId == entityId && (e.Kind == SimEventKind.Damage || e.Kind == SimEventKind.Executed)).Sum(e => e.Amount);

        /// <summary>What a team should be told. Written apart from the server's own code for it.</summary>
        private sealed class Teller
        {
            private readonly Team _team;
            private readonly Dictionary<(int, bool), int> _casts = new();

            public Teller(Team team) => _team = team;

            /// <summary>By seat, after the last tick.</summary>
            public bool[] Seen { get; private set; } = Array.Empty<bool>();
            public List<string> Told { get; } = new();

            public void Tick(WorldState world, bool[] wasAlive, SightMap sight, List<SimEvent> events)
            {
                var viewers = world.Heroes.Where(h => h.Team == _team && wasAlive[h.Seat]).Select(h => new Viewer(h.Position, Vision.HeroRadiusMm)).ToArray();
                Seen = world.Heroes.Select(h => h.Team == _team || sight.TeamSees(viewers, h.Position, world.Tick <= h.BrushRevealEndTick)).ToArray();
                int Id(int id) => id != EntityIds.None && Seen[id - 1] ? id : EntityIds.None;
                foreach (var e in events)
                {
                    int source = Id(e.SourceId), target = Id(e.TargetId);
                    bool isKnown = e.Kind switch
                    {
                        SimEventKind.AttackStarted or SimEventKind.AttackCancelled or SimEventKind.CastStarted or SimEventKind.CastReleased or SimEventKind.CastCancelled => source != EntityIds.None,
                        SimEventKind.Miss => source != EntityIds.None && target != EntityIds.None,
                        _ => target != EntityIds.None,
                    };
                    if (!isKnown) continue;
                    var cast = (e.CastId, source != EntityIds.None);
                    // The snapshot may have been first to name a windup, so the number itself is free, but not which casts share it.
                    if (!_casts.TryGetValue(cast, out int number)) _casts.Add(cast, number = _casts.Count);
                    Told.Add(Line(e.Tick, Told.Count + 1, number, source, target, e.Kind, e.Amount, e.Flags));
                }
            }
        }

        private static string Line(int tick, int number, int cast, int source, int target, SimEventKind kind, int amount, SimEventFlags flags) =>
            $"{tick} {number} {cast} {source} {target} {kind} {amount} {flags}";

        // Casts are numbered here in the order in which they were first heard of.
        private static List<string> Lines(IEnumerable<CombatEventMessage> events)
        {
            var casts = new Dictionary<int, int>();
            return events.Select(e =>
            {
                if (!casts.TryGetValue(e.CastId, out int cast)) casts.Add(e.CastId, cast = casts.Count);
                return Line(e.Tick, e.Number, cast, e.SourceId, e.TargetId, e.Kind, e.Amount, e.Flags);
            }).ToList();
        }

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
                var me = view.Find(Client.HeroId)!.Value;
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
