using System;
using System.Collections.Generic;
using System.Linq;
using Relay.Content;
using Relay.Sim;

namespace Relay.Tools
{
    /// <summary>Three bots who play together, whatever side they are on.</summary>
    public sealed class BotCrewSheet
    {
        /// <param name="name">Their random numbers follow it, so the same crew plays the same on the other side.</param>
        /// <param name="heroes">Solo, jungle, carry. Null for three Jinwoos.</param>
        public BotCrewSheet(string name, BotSkill skill, IReadOnlyList<HeroSheet>? heroes = null)
        {
            Name = name;
            Skill = skill;
            Heroes = heroes ?? Enumerable.Repeat(HeroSheet.Jinwoo, 3).ToArray();
            if (Heroes.Count != 3) throw new ArgumentException("A crew is three heroes.", nameof(heroes));
        }

        public string Name { get; }
        public BotSkill Skill { get; }
        public IReadOnlyList<HeroSheet> Heroes { get; }
    }

    /// <summary>A hero and what to call it. New ones go into <see cref="All"/>, and nothing else changes here.</summary>
    public sealed class HeroSheet
    {
        public static readonly HeroSheet Jinwoo = new HeroSheet("jinwoo", JinwooKit.Hero);

        public static readonly HeroSheet Braum = new HeroSheet("braum", BraumKit.Hero);

        public static readonly HeroSheet Kite = new HeroSheet("kite", KiteKit.Hero);

        public static readonly IReadOnlyList<HeroSheet> All = new[] { Jinwoo, Braum, Kite };

        public HeroSheet(string name, HeroDef def)
        {
            Name = name;
            Def = def;
        }

        public string Name { get; }
        public HeroDef Def { get; }

        /// <summary>Three names with commas: solo, jungle, carry. Null when that is not what it says.</summary>
        public static IReadOnlyList<HeroSheet>? Three(string names)
        {
            var found = names.Split(',').Select(name => All.FirstOrDefault(h => h.Name == name)).OfType<HeroSheet>().ToArray();
            return found.Length == 3 && names.Split(',').Length == 3 ? found : null;
        }
    }

    /// <summary>One whole match of six bots on the full map, and what is worth knowing about it.</summary>
    public static class WholeMatch
    {
        public const int Minute = 60 * Simulation.TicksPerSecond;

        public static MatchRecord Play(ulong seed, BotCrewSheet blue, BotCrewSheet red, Action<Simulation, TickData>? watch = null)
        {
            var map = MatchMaps.FullCrossroads.Map;
            var crews = new[] { blue, red };
            var simulation = new Simulation(seed, crews.SelectMany(c => c.Heroes).Select(h => h.Def).ToArray(), map);
            var bots = new MatchBots(map, Enumerable.Range(0, WorldState.SeatCount).Select(seat =>
                new BotPlayer(seat, MatchBots.RoleOf(seat), crews[seat / 3].Skill, seed, $"{crews[seat / 3].Name}-{seat % 3}")).ToArray());
            var record = new MatchRecord(seed, blue, red);
            var world = simulation.World;

            while (!world.IsOver)
            {
                // The rules end every match at 16:00. This is for the day when they do not.
                if (world.Tick > MatchClock.DrawTick) throw new InvalidOperationException($"Match {seed} does not end.");
                var orders = bots.Think(world);
                var tick = simulation.Step(orders);
                record.Add(world, tick, orders, bots);
                watch?.Invoke(simulation, tick);
            }
            record.Close(world);
            return record;
        }
    }

    /// <summary>What happened in one match. Everything by seat, and by minute where it is a curve.</summary>
    public sealed class MatchRecord
    {
        private readonly int[] _deaths = new int[WorldState.SeatCount], _kills = new int[WorldState.SeatCount], _camps = new int[WorldState.SeatCount];
        private readonly int[] _lastHits = new int[WorldState.SeatCount], _orders = new int[WorldState.SeatCount], _refused = new int[WorldState.SeatCount];
        private readonly List<int[]> _gold = new List<int[]>(), _ranks = new List<int[]>();
        private readonly Dictionary<string, int>[] _modes = Enumerable.Range(0, WorldState.SeatCount).Select(_ => new Dictionary<string, int>()).ToArray();
        private readonly List<(int Tick, Team Owner)> _gates = new List<(int, Team)>();
        private readonly List<int> _killTicks = new List<int>();

        internal MatchRecord(ulong seed, BotCrewSheet blue, BotCrewSheet red)
        {
            Seed = seed;
            Crews = new[] { blue, red };
        }

        public ulong Seed { get; }
        public IReadOnlyList<BotCrewSheet> Crews { get; }
        public MatchStatus Status { get; private set; }

        /// <summary>The tick on which it ended.</summary>
        public int Ticks { get; private set; }

        public ulong Checksum { get; private set; }
        public bool HadOvertime { get; private set; }

        /// <summary>The core of the loser fell. Otherwise it was decided at 15:00 or in the ring.</summary>
        public bool CoreFell { get; private set; }

        /// <summary>Null for a draw.</summary>
        public Team? Winner => Status switch { MatchStatus.BlueWins => Team.Blue, MatchStatus.RedWins => Team.Red, _ => null };

        /// <summary>At the start of each minute, then at the end.</summary>
        public IReadOnlyList<int[]> Gold => _gold;

        public IReadOnlyList<int[]> Ranks => _ranks;
        public IReadOnlyList<int> Deaths => _deaths;

        /// <summary>Hero takedowns.</summary>
        public IReadOnlyList<int> Kills => _kills;

        /// <summary>When a hero was killed by a hero.</summary>
        public IReadOnlyList<int> KillTicks => _killTicks;

        /// <summary>Heroes that died to minions, gates, camps or a fountain.</summary>
        public int OtherDeaths { get; private set; }

        public IReadOnlyList<int> Camps => _camps;

        /// <summary>Minions only.</summary>
        public IReadOnlyList<int> LastHits => _lastHits;

        public IReadOnlyList<int> Orders => _orders;

        /// <summary>Orders the rules did not accept, casts included.</summary>
        public IReadOnlyList<int> Refused => _refused;

        /// <summary>Fallen gates, in order.</summary>
        public IReadOnlyList<(int Tick, Team Owner)> Gates => _gates;

        /// <summary>How often each mode decided, by its name.</summary>
        public IReadOnlyList<IReadOnlyDictionary<string, int>> Modes => _modes;

        /// <summary>Gates fallen or hurt, cores hurt. In the order of the ids.</summary>
        public IReadOnlyList<int> StructureHp { get; private set; } = Array.Empty<int>();

        /// <summary>Blue's gold minus red's, at the start of a minute.</summary>
        public int Lead(int minute) => Enumerable.Range(0, 6).Sum(s => s < 3 ? _gold[minute][s] : -_gold[minute][s]);

        /// <summary>The same with the ranks of all three together.</summary>
        public int RankLead(int minute) => Enumerable.Range(0, 6).Sum(s => s < 3 ? _ranks[minute][s] : -_ranks[minute][s]);

        /// <summary>How much gold the winner was behind at its worst minute. 0 when it never was, or for a draw.</summary>
        public int CameBackFrom => Winner is Team winner ? Math.Max(0, Enumerable.Range(0, _gold.Count).Max(m => winner == Team.Blue ? -Lead(m) : Lead(m))) : 0;

        internal void Add(WorldState world, TickData tick, IReadOnlyList<StampedCommand> orders, MatchBots bots)
        {
            int now = world.Tick - 1;
            if (now % WholeMatch.Minute == 0) Note(world);
            foreach (var order in orders) _orders[order.Command.Seat]++;
            foreach (var refusal in tick.Rejections) _refused[refusal.Seat]++;
            foreach (var refusal in tick.CastRefusals) _refused[refusal.Seat]++;
            HadOvertime |= world.Status == MatchStatus.Overtime;
            foreach (var death in tick.Deaths)
            {
                if (EntityIds.IsHero(death.VictimId))
                {
                    _deaths[death.VictimId - 1]++;
                    if (!EntityIds.IsHero(death.KillerId)) OtherDeaths++;
                    else
                    {
                        _kills[death.KillerId - 1]++;
                        _killTicks.Add(now);
                    }
                }
                else if (EntityIds.IsStructure(death.VictimId))
                {
                    var fallen = world.Structures[death.VictimId - EntityIds.FirstStructure];
                    if (fallen.Kind == UnitKind.Gate) _gates.Add((now, fallen.Team));
                    else CoreFell = true;
                }
                else if (EntityIds.IsHero(death.KillerId))
                {
                    (EntityIds.IsCamp(death.VictimId) ? _camps : _lastHits)[death.KillerId - 1]++;
                }
            }
            foreach (var bot in bots.Bots)
            {
                if (!bot.Looks(now)) continue;
                string name = bot.Mode?.GetType().Name ?? (world.Heroes[bot.Seat].IsAlive ? "Reflex" : "Dead");
                _modes[bot.Seat][name] = _modes[bot.Seat].TryGetValue(name, out int count) ? count + bot.Skill.ThinkTicks : bot.Skill.ThinkTicks;
            }
        }

        internal void Close(WorldState world)
        {
            Note(world);
            Status = world.Status;
            Ticks = world.Tick - 1;
            StructureHp = world.Structures.Select(s => s.State.Hp).ToArray();
            var hasher = new StateHasher();
            world.WriteTo(hasher);
            Checksum = hasher.Checksum;
        }

        private void Note(WorldState world)
        {
            _gold.Add(Enumerable.Range(0, 6).Select(world.EconomyMemory.GoldOf).ToArray());
            _ranks.Add(world.Heroes.Select(h => h.Rank).ToArray());
        }
    }
}
