#if DEBUG
using System;
using System.Collections.Generic;
using System.Linq;
using Relay.Client;
using Relay.DevNet;
using Relay.Protocol;
using Relay.Server;
using Relay.Sim;
using Relay.Tools.Matrix;

namespace Relay.Tools
{
    /// <summary>One player: his hero, his ping there and back, and maybe a lag switch.</summary>
    public sealed record PingSide(MatrixHero Hero, int RoundTripMs, LagSwitch? Switch = null);

    /// <summary>What happened to one of the two.</summary>
    public sealed class PingOutcome
    {
        public int HpLeftBp { get; internal set; } // of his full HP
        public int Guards { get; internal set; }
        public int Blocks { get; internal set; }

        /// <summary>How far off his own hero was drawn, each time the server put it elsewhere.</summary>
        public List<OwnCorrection> Corrections { get; } = new List<OwnCorrection>();
    }

    /// <summary>
    /// One duel over two lines, each with its own ping, in this process and with a pretend clock. The same seed always gives the same duel.
    /// Both play with the hands of a person: what the other one does reaches them 190 to 310 ms late, and between their own ideas pass up
    /// to 300 ms. Two bots without that act in lockstep, and then a single tick decides whole duels (docs/design/PING.md).
    /// </summary>
    public sealed class PingDuel
    {
        private const int FrameMs = 5;
        private const int MostTicks = 60 * Simulation.TicksPerSecond;
        private const ulong MatchId = 1;

        private PingDuel(int ticks, int winner, PingOutcome a, PingOutcome b) => (Ticks, Winner, A, B) = (ticks, winner, a, b);

        public int Ticks { get; }

        /// <summary>1 for a, -1 for b, 0 for nobody.</summary>
        public int Winner { get; }

        public PingOutcome A { get; }
        public PingOutcome B { get; }

        /// <param name="seed">On an odd one a is blue, on an even one red.</param>
        public static PingDuel Play(PingSide a, PingSide b, ulong seed)
        {
            bool aIsBlue = seed % 2 == 1;
            var (blue, red) = aIsBlue ? (a, b) : (b, a);
            var heroes = Enumerable.Range(0, WorldState.SeatCount).Select(seat => seat < 3 ? blue.Hero.Def : red.Hero.Def).ToArray();
            var settings = new MatchSettings { MatchId = MatchId, Seed = seed, Heroes = heroes, TickLimit = MostTicks };
            var host = new MatchHost(settings);
            var rules = new OwnHeroRules(settings.Heroes, settings.Map?.Map);
            var random = new RandomStream(seed, "ping-lines");
            var players = new[] { new Player(host, rules, blue, red, seat: 0, seed, random), new Player(host, rules, red, blue, seat: 3, seed, random) };
            for (long now = 0; host.State != HostState.Done && now < 2_000L * MostTicks / Simulation.TicksPerSecond; now += FrameMs)
            {
                foreach (var player in players) player.Update(now);
                host.Advance(now);
            }
            if (host.State != HostState.Done || host.Result!.Outcome == MatchOutcome.Void)
                throw new InvalidOperationException($"The duel of {a} and {b} with seed {seed} did not end well.");

            foreach (var player in players) player.Close(host);
            int blueWins = host.Result.Outcome switch { MatchOutcome.BlueWins => 1, MatchOutcome.RedWins => -1, _ => 0 };
            return new PingDuel(host.World.Tick, aIsBlue ? blueWins : -blueWins, players[aIsBlue ? 0 : 1].Outcome, players[aIsBlue ? 1 : 0].Outcome);
        }

        private sealed class Player
        {
            private const int ReactionMs = 250, ReactionVariesMs = 60;
            private const int PauseMs = 300;     // at most, between two ideas of his own
            private const int WatchesMs = 2_000; // after a skill of the other one he times his answer and does not pause

            private readonly MatchClient _client;
            private readonly PingBot _bot;
            private readonly SwitchedChannel? _switch;
            private readonly RandomStream _hands;
            private readonly Queue<(long Due, CombatEventMessage Event)> _toNotice = new Queue<(long, CombatEventMessage)>();
            private long _lastDue, _nextThought, _watchesUntil;

            public Player(MatchHost host, OwnHeroRules rules, PingSide side, PingSide other, int seat, ulong seed, RandomStream random)
            {
                // A few milliseconds more or less from duel to duel. Otherwise much would hang on how the packets fall between two ticks.
                int oneWay = Math.Max(1, side.RoundTripMs / 2 + random.Next(9) - 4);
                int lossPerThousand = side.RoundTripMs <= 30 ? 0 : side.RoundTripMs <= 80 ? 10 : 20;
                var (near, far) = MemoryChannel.CreatePair(new LinkConditions(oneWay, Math.Max(2, side.RoundTripMs / 10), lossPerThousand), seed * 100 + (ulong)seat);
                host.Add(far);
                if (side.Switch != null) _switch = new SwitchedChannel(near, side.Switch, random.Next(side.Switch.EveryMs));
                _client = new MatchClient(_switch ?? (IChannel)near, MatchId, seat, rules);
                _client.Own!.Corrected += Outcome.Corrections.Add;
                _bot = new PingBot(_client, side.Hero.Def, other.Hero.Def, seed);
                _hands = new RandomStream(seed, $"ping-hands-{seat}");
            }

            public PingOutcome Outcome { get; } = new PingOutcome();

            public void Update(long now)
            {
                _client.Update(now);
                while (_client.State.TryTakeEvent(out var happened))
                {
                    bool isOwn = happened!.SourceId == _client.HeroId;
                    if (IsSkill(happened)) _switch?.Saw(isOwn);
                    if (isOwn)
                    {
                        _bot.Hear(happened);
                        continue;
                    }
                    _lastDue = Math.Max(_lastDue, now + ReactionMs - ReactionVariesMs + _hands.Next(2 * ReactionVariesMs + 1));
                    _toNotice.Enqueue((_lastDue, happened));
                }
                while (_toNotice.TryPeek(out var next) && next.Due <= now)
                {
                    if (IsSkill(next.Event)) _watchesUntil = now + WatchesMs;
                    _bot.Hear(_toNotice.Dequeue().Event);
                }
                while (_client.State.TryTakeRefusal(out var refused)) _bot.Hear(refused!);
                if (now >= _watchesUntil)
                {
                    if (now < _nextThought) return;
                    _nextThought = now + _hands.Next(PauseMs + 1);
                }
                _bot.Think();
            }

            public void Close(MatchHost host)
            {
                var hero = host.World.Heroes[_client.Seat];
                Outcome.HpLeftBp = 10_000 * hero.Hp / hero.MaxHp;
                Outcome.Guards = host.Tally.Casts(_client.Seat, AbilitySlot.W);
                Outcome.Blocks = host.Tally.PaidGuards(_client.Seat);
            }

            private static bool IsSkill(CombatEventMessage e) =>
                e.Kind == SimEventKind.CastStarted && (e.Amount == (int)AbilitySlot.Q || e.Amount == (int)AbilitySlot.R);
        }
    }
}
#endif
