using System.Reflection;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Client.Tests
{
    /// <summary>
    /// The real rules on the other end of a line with a delay, for a player in seat 0. The test may change the world and hide heroes.
    /// </summary>
    internal sealed class SmallServer
    {
        private const ulong MatchId = 7;

        private readonly FakeChannel _channel = new();
        private readonly Simulation _simulation;
        private readonly List<(long At, Message Message)> _down = new();
        private readonly int _frameMs;
        private int _oneWayMs;
        private readonly SightMap _sight;
        private readonly List<Command> _others = new();
        private int _read, _ticks, _otherSequence;

        public SmallServer(int roundTripMs = 0, HeroDef? hero = null, MatchMap? map = null, Action<WorldState>? setUp = null, int joinMs = 0, MatchField? field = null, int frameMs = 5)
        {
            _frameMs = frameMs;
            _oneWayMs = roundTripMs / 2;
            _sight = map?.Sight ?? new SightMap(Array.Empty<MapRect>(), Array.Empty<MapRect>());
            var heroes = Enumerable.Repeat(hero ?? JinwooKit.Practice, WorldState.SeatCount).ToArray();
            var world = new WorldState(1, heroes);
            setUp?.Invoke(world);
            var idle = new Idle();
            _simulation = new Simulation(world, new StageSet { Lanes = idle, Camps = idle, Economy = idle, Ending = idle }, map, field);
            Client = new MatchClient(_channel, MatchId, 0, new OwnHeroRules(heroes, map));
            Client.Own!.Corrected += Corrections.Add;
            Client.Update(0);
            // The real server reads a join on a tick, like everything else.
            long readMs = (_oneWayMs * Simulation.TicksPerSecond + 999) / 1000 * 1000 / Simulation.TicksPerSecond;
            _down.Add((Math.Max(_oneWayMs, readMs) + _oneWayMs + joinMs, new SeatMessage(0)));
        }

        public MatchClient Client { get; }
        public OwnHero Own => Client.Own!;
        public WorldState World => _simulation.World;
        public HeroState Me => World.Heroes[0];
        public long Now { get; private set; }
        public List<OwnCorrection> Corrections { get; } = new();
        public List<SimEvent> Events { get; } = new();

        /// <summary>By entity id. They are not in the snapshots.</summary>
        public HashSet<int> Hidden { get; } = new();

        /// <summary>The line may change in the middle of a match.</summary>
        public int RoundTripMs { set => _oneWayMs = value / 2; }

        /// <summary>How many packets with orders the client has sent.</summary>
        public int OrdersSent => _channel.Commands.Count();

        /// <summary>Nothing reaches the client while this is true.</summary>
        public bool IsSilent { get; set; }

        /// <summary>What the others order. Carried out on the next tick.</summary>
        public void Order(int seat, Verb verb, int target, Vec2 aim) => _others.Add(new Command(seat, ++_otherSequence, 0, verb, target, aim.X, aim.Y));

        /// <summary>The own world of the client, that nobody else can look into.</summary>
        public WorldState Small => (WorldState)typeof(OwnHero).GetField("_world", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(Own)!;

        /// <summary>The server goes on, and the client's window hangs.</summary>
        public void Hang(int ms)
        {
            Now += ms;
            while (Now * Simulation.TicksPerSecond / 1000 > _ticks) Tick();
        }

        /// <summary>Goes on until this is true, or for this long. It says whether it was true.</summary>
        public bool RunUntil(Func<bool> isThere, int mostMs)
        {
            for (long end = Now + mostMs; Now < end;)
            {
                if (isThere()) return true;
                Run(5);
            }
            return isThere();
        }

        public void Run(int ms, Action? everyFrame = null)
        {
            for (long end = Now + ms; Now < end;)
            {
                Now += 5;
                while (Now * Simulation.TicksPerSecond / 1000 > _ticks) Tick();
                foreach (var (_, message) in _down.Where(m => m.At <= Now).ToList()) _channel.FromServer(message);
                _down.RemoveAll(m => m.At <= Now);
                if (Now % _frameMs >= 5) continue;
                Client.Update(Now);
                everyFrame?.Invoke();
            }
        }

        private void Tick()
        {
            _ticks++;
            var arrived = new List<StampedCommand>();
            foreach (var (at, message) in _channel.Commands.Skip(_read).ToList())
            {
                if (at + _oneWayMs > Now) break;
                _read++;
                foreach (var c in message.Commands)
                    arrived.Add(new StampedCommand(World.Tick, new Command(0, c.Sequence, c.ClientTick, c.Verb, Hidden.Contains(c.TargetId) ? EntityIds.None : c.TargetId, c.AimXMm, c.AimYMm)));
            }
            arrived.AddRange(_others.Select(o => new StampedCommand(World.Tick, o)));
            _others.Clear();
            var tick = _simulation.Step(arrived);
            Events.AddRange(tick.Events);
            if (IsSilent) return;
            foreach (var refused in tick.CastRefusals) _down.Add((Now + _oneWayMs, new OrderRefusedMessage(refused.Sequence, OrderRefusedMessage.ReasonOf(refused.Reason))));
            if (World.Tick % 2 != 0) return;
            int Name(int id) => Hidden.Contains(id) ? EntityIds.None : id;
            var seen = World.Heroes.Where(h => !Hidden.Contains(h.EntityId)).Select(h => HeroSnapshot.From(h, h.Windup?.CastId ?? 0, Name(h.Windup?.TargetId ?? 0)));
            _down.Add((Now + _oneWayMs, new SnapshotMessage(World.Tick, World.Seats[0].LastSequence, seen.ToArray(), OwnSnapshot.From(Me, Me.Cast?.CastId ?? 0, Name(Me.OrderTargetId)),
                ramparts: World.Ramparts.Where(r => TeamSight.Sees(World, _sight, Me.Team, r)).Select(r => RampartSnapshot.From(r)).ToArray(), smith: SmithSnapshot.From(World.SmithMemory, World.Tick),
                areas: World.GroundAreas.Where(a => TeamSight.Sees(World, _sight, Me.Team, a)).Select(a => AreaSnapshot.From(a)).ToArray(),
                mystic: MysticSnapshot.From(World, Me.EntityId, _ => true, _ => true))));
        }

        private sealed class Idle : ILaneStage, ICampStage, IEconomyStage, IEndingStage
        {
            public void SpawnWaves(WorldState world, TickData tick) { }
            public void Act(WorldState world, TickData tick) { }
            public void AfterHits(WorldState world, TickData tick) { }
            public void ReturnHeroes(WorldState world, TickData tick) { }
            public void RunFountains(WorldState world, TickData tick) { }
            public void Settle(WorldState world, TickData tick) { }
            public void Judge(WorldState world, TickData tick) { }
        }
    }
}
