using System;
using System.Collections.Generic;
using System.Linq;
using Relay.Sim;

namespace Relay.Tools
{
    /// <summary>What happened in one match: plain numbers, by seat, and by minute where it is a curve. <see cref="MatchCounter"/> makes it from a real one.</summary>
    public sealed record MatchRecord
    {
        private static readonly int[] Nothing = new int[WorldState.SeatCount];

        public ulong Seed { get; init; }

        /// <summary>Blue, then red.</summary>
        public IReadOnlyList<BotCrewSheet> Crews { get; init; } = Array.Empty<BotCrewSheet>();

        public MatchStatus Status { get; init; }

        /// <summary>The tick on which it ended.</summary>
        public int Ticks { get; init; }

        public ulong Checksum { get; init; }
        public bool HadOvertime { get; init; }

        /// <summary>The core of the loser fell. Otherwise it was decided at 15:00 or in the ring.</summary>
        public bool CoreFell { get; init; }

        /// <summary>At the start of each minute, then at the end.</summary>
        public IReadOnlyList<int[]> Gold { get; init; } = Array.Empty<int[]>();

        public IReadOnlyList<int[]> Levels { get; init; } = Array.Empty<int[]>();

        /// <summary>Full items that he owns, boots not counted. The same minutes.</summary>
        public IReadOnlyList<int[]> Items { get; init; } = Array.Empty<int[]>();

        /// <summary>By seat: when he had one, two, three ... full items for the first time.</summary>
        public IReadOnlyList<IReadOnlyList<int>> ItemTicks { get; init; } = Enumerable.Repeat(Array.Empty<int>(), WorldState.SeatCount).ToArray();

        /// <summary>Gold that was still in the pocket at the end.</summary>
        public IReadOnlyList<int> Unspent { get; init; } = Nothing;

        /// <summary>By team: how far its gold was behind that of the other one at the worst moment of the match. Every tick counts.</summary>
        public IReadOnlyList<int> WorstBehind { get; init; } = new int[2];

        public IReadOnlyList<int> Deaths { get; init; } = Nothing;

        /// <summary>Takedowns as the rules pay them (ruling R23): also when a minion or gate did the last blow.</summary>
        public IReadOnlyList<int> Takedowns { get; init; } = Nothing;

        /// <summary>When, in order.</summary>
        public IReadOnlyList<int> TakedownTicks { get; init; } = Array.Empty<int>();

        /// <summary>Heroes that died without any enemy hero being paid for it.</summary>
        public int UnpaidDeaths { get; init; }

        public IReadOnlyList<int> Camps { get; init; } = Nothing;

        /// <summary>Minions only.</summary>
        public IReadOnlyList<int> LastHits { get; init; } = Nothing;

        public IReadOnlyList<int> Orders { get; init; } = Nothing;

        /// <summary>Orders the rules did not accept, casts included.</summary>
        public IReadOnlyList<int> Refused { get; init; } = Nothing;

        /// <summary>Fallen gates in order, and whose they were.</summary>
        public IReadOnlyList<(int Tick, Team Owner)> Gates { get; init; } = Array.Empty<(int, Team)>();

        /// <summary>Who claimed the Smith, and when, in order.</summary>
        public IReadOnlyList<(int Tick, Team Team)> SmithClaims { get; init; } = Array.Empty<(int, Team)>();

        /// <summary>What was told of him, by kind.</summary>
        public IReadOnlyDictionary<SmithEventKind, int> Smith { get; init; } = new Dictionary<SmithEventKind, int>();

        /// <summary>Heroes that died in his pit while he stood there.</summary>
        public int PitDeaths { get; init; }

        /// <summary>By seat: for how many ticks each mode decided, by its name.</summary>
        public IReadOnlyList<IReadOnlyDictionary<string, int>> Modes { get; init; } =
            Enumerable.Repeat(new Dictionary<string, int>(), WorldState.SeatCount).ToArray();

        /// <summary>By seat: what he played with at the end. None in a match that was over before 2:15.</summary>
        public IReadOnlyList<HeroSpec> Specs { get; init; } = new HeroSpec[WorldState.SeatCount];

        /// <summary>What was left at the end, in the order of the ids.</summary>
        public IReadOnlyList<int> StructureHp { get; init; } = Array.Empty<int>();

        /// <summary>Null for a draw.</summary>
        public Team? Winner => Status switch { MatchStatus.BlueWins => Team.Blue, MatchStatus.RedWins => Team.Red, _ => null };

        /// <summary>Blue's gold minus red's, at the start of a minute.</summary>
        public int Lead(int minute) => Difference(Gold[minute]);

        /// <summary>The same with the levels of all three together.</summary>
        public int LevelLead(int minute) => Difference(Levels[minute]);

        /// <summary>How much gold the winner was once behind. 0 when it never was, or for a draw.</summary>
        public int CameBackFrom => Winner is Team winner ? WorstBehind[(int)winner] : 0;

        internal static int Difference(IReadOnlyList<int> bySeat) => bySeat[0] + bySeat[1] + bySeat[2] - bySeat[3] - bySeat[4] - bySeat[5];
    }

    /// <summary>Watches a match tick by tick.</summary>
    internal sealed class MatchCounter
    {
        private readonly int[] _deaths = new int[WorldState.SeatCount], _takedowns = new int[WorldState.SeatCount], _camps = new int[WorldState.SeatCount];
        private readonly int[] _lastHits = new int[WorldState.SeatCount], _orders = new int[WorldState.SeatCount], _refused = new int[WorldState.SeatCount];
        private readonly List<int[]> _gold = new(), _levels = new(), _items = new();
        private readonly List<int>[] _itemTicks = Enumerable.Range(0, WorldState.SeatCount).Select(_ => new List<int>()).ToArray();
        private readonly Dictionary<string, int>[] _modes = Enumerable.Range(0, WorldState.SeatCount).Select(_ => new Dictionary<string, int>()).ToArray();
        private readonly List<(int Tick, Team Owner)> _gates = new();
        private readonly List<int> _takedownTicks = new();
        private readonly int[] _worstBehind = new int[2];
        private bool _hadOvertime, _coreFell;
        private int _unpaid, _pitDeaths;
        private readonly List<(int Tick, Team Team)> _smithClaims = new();
        private readonly Dictionary<SmithEventKind, int> _smith = new();

        /// <summary>After every step.</summary>
        public void Add(WorldState world, TickData tick, IReadOnlyList<StampedCommand> orders, MatchBots bots)
        {
            int now = world.Tick - 1;
            if (now % WholeMatch.Minute == 0) Note(world);
            foreach (var order in orders) _orders[order.Command.Seat]++;
            foreach (var refusal in tick.Rejections) _refused[refusal.Seat]++;
            foreach (var refusal in tick.CastRefusals) _refused[refusal.Seat]++;
            foreach (var refusal in tick.ShopRefusals) _refused[refusal.Seat]++;
            if (tick.ShopOrders.Count > 0)
                foreach (var hero in world.Heroes)
                    while (_itemTicks[hero.Seat].Count < FullItemsOf(hero)) _itemTicks[hero.Seat].Add(now);
            _hadOvertime |= world.Status == MatchStatus.Overtime;
            int lead = MatchRecord.Difference(GoldOf(world));
            _worstBehind[0] = Math.Max(_worstBehind[0], -lead);
            _worstBehind[1] = Math.Max(_worstBehind[1], lead);

            foreach (var told in tick.SmithEvents)
            {
                _smith[told.Kind] = _smith.GetValueOrDefault(told.Kind) + 1;
                if (told.Kind == SmithEventKind.Claimed) _smithClaims.Add((now, told.Team!.Value));
            }

            foreach (var death in tick.Deaths)
            {
                if (death.Kind == UnitKind.Hero && world.SmithMemory.IsHere && Ranges.InRange(SmithState.Place, death.Place, SmithState.PitRadiusMm)) _pitDeaths++;
                if (death.Kind == UnitKind.Hero) CountTakedown(tick, death.VictimId, now);
                else if (death.Kind == UnitKind.Gate) _gates.Add((now, death.Team!.Value));
                else if (death.Kind == UnitKind.Core) _coreFell = true;
                else if (EntityIds.IsHero(death.KillerId)) (death.Kind == UnitKind.Camp ? _camps : _lastHits)[death.KillerId - EntityIds.FirstHero]++;
            }
            foreach (var bot in bots.Bots)
            {
                if (!bot.Looks(now)) continue;
                string name = bot.Mode?.GetType().Name ?? (world.Heroes[bot.Seat].IsAlive ? "Reflex" : "Dead");
                _modes[bot.Seat][name] = _modes[bot.Seat].GetValueOrDefault(name) + bot.Skill.ThinkTicks;
            }
        }

        public MatchRecord Close(WorldState world, ulong seed, IReadOnlyList<BotCrewSheet> crews)
        {
            Note(world);
            var hasher = new StateHasher();
            world.WriteTo(hasher);
            return new MatchRecord
            {
                Seed = seed, Crews = crews, Status = world.Status, Ticks = world.Tick - 1, Checksum = hasher.Checksum, HadOvertime = _hadOvertime, CoreFell = _coreFell,
                Gold = _gold, Levels = _levels, Items = _items, ItemTicks = _itemTicks, Unspent = world.Heroes.Select(h => h.Bag.PocketGold(world.EconomyMemory.GoldOf(h.Seat))).ToArray(), WorstBehind = _worstBehind, Deaths = _deaths, Takedowns = _takedowns, TakedownTicks = _takedownTicks, UnpaidDeaths = _unpaid,
                Camps = _camps, LastHits = _lastHits, Orders = _orders, Refused = _refused, Gates = _gates, SmithClaims = _smithClaims, Smith = _smith, PitDeaths = _pitDeaths, Modes = _modes,
                Specs = world.Heroes.Select(h => h.Spec).ToArray(),
                StructureHp = world.Structures.Select(s => s.State.Hp).ToArray(),
            };
        }

        /// <summary>The first who is paid for a hero has the takedown. Those after him helped.</summary>
        private void CountTakedown(TickData tick, int victimId, int now)
        {
            _deaths[victimId - EntityIds.FirstHero]++;
            foreach (var paid in tick.Announcements)
            {
                if (paid.Kind != MatchEventKind.GoldEarned || paid.OtherId != victimId) continue;
                _takedowns[paid.UnitId - EntityIds.FirstHero]++;
                _takedownTicks.Add(now);
                return;
            }
            _unpaid++;
        }

        private static int[] GoldOf(WorldState world) => Enumerable.Range(0, WorldState.SeatCount).Select(world.EconomyMemory.GoldOf).ToArray();

        private void Note(WorldState world)
        {
            _gold.Add(GoldOf(world));
            _levels.Add(world.Heroes.Select(h => h.Level).ToArray());
            _items.Add(world.Heroes.Select(FullItemsOf).ToArray());
        }

        private static int FullItemsOf(HeroState hero) => hero.Bag.Slots.Count(i => i != ItemId.None && ItemTable.Of(i).Kind == ItemKind.Full);
    }
}
