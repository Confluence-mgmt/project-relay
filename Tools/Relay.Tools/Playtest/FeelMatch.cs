using System;
using System.Collections.Generic;
using System.Linq;
using Relay.Content;
using Relay.Sim;

namespace Relay.Tools.Playtest
{
    /// <summary>A death, seen from whoever died.</summary>
    /// <param name="OpenTicks">From the first blow of the exchange to the last.</param>
    /// <param name="Started">HP when it began, in percent.</param>
    /// <param name="IsUnseen">The first blow came from someone his team did not see when it began.</param>
    public sealed record FeelDeath(int Seat, int Tick, int OpenTicks, int Started, bool IsUnseen);

    /// <summary>One match as its players lived it. Everything by seat unless it says otherwise.</summary>
    public sealed class FeelRecord
    {
        public int Seed;
        public int Ticks;
        public Team? Winner;
        public bool[] IsPerson = new bool[WorldState.SeatCount];
        public int[] Kills = new int[WorldState.SeatCount], LastHits = new int[WorldState.SeatCount], Dead = new int[WorldState.SeatCount];
        public int[] Idle = new int[WorldState.SeatCount], LongestIdle = new int[WorldState.SeatCount], LongestIdleTick = new int[WorldState.SeatCount];
        public int[] InBrush = new int[WorldState.SeatCount], LongestBrush = new int[WorldState.SeatCount], LongestBrushTick = new int[WorldState.SeatCount];

        /// <summary>The part of <see cref="Idle"/> on the way back from the base, and an enemy hero near him in brush whom his team does not see.</summary>
        public int[] OnTheWay = new int[WorldState.SeatCount], HiddenFoe = new int[WorldState.SeatCount], HiddenFoeTick = new int[WorldState.SeatCount];

        public int[] Weak = new int[WorldState.SeatCount], Presses = new int[WorldState.SeatCount], DeadPresses = new int[WorldState.SeatCount], Clicks = new int[WorldState.SeatCount], Misclicks = new int[WorldState.SeatCount];
        public int[] FirstDeadPress = new int[WorldState.SeatCount], FirstRank = new int[WorldState.SeatCount];

        /// <summary>Damage of heroes to heroes, and how much of it began in brush.</summary>
        public long Damage, FromBrush;

        public List<FeelDeath> Deaths = new();

        /// <summary>At the start of each minute.</summary>
        public List<int[]> Gold = new(), Ranks = new();

        public int DeathsOf(int seat) => Deaths.Count(d => d.Seat == seat);
    }

    /// <summary>A whole match with people in some seats and the bots of the game in the others.</summary>
    public static class FeelMatch
    {
        private const int Minute = 60 * Simulation.TicksPerSecond;
        private const int SomethingMm = 12_000, HiddenMm = 9_000;
        private const int ExchangeGap = 90, WeakPercent = 40;

        public static FeelRecord Play(int seed, IReadOnlyList<HeroSheet> heroes, BotSkill bots, IReadOnlyCollection<int> people, PersonProfile profile, Action<ReplayRecorder>? save = null)
        {
            var named = MatchMaps.FullCrossroads;
            var map = named.Map;
            var simulation = new Simulation((ulong)seed, heroes.Select(h => h.Def).ToArray(), map);
            var recorder = save == null ? null : new ReplayRecorder(simulation, RulesVersion.Current, map: named);
            var persons = people.OrderBy(s => s).Select(s => new Person(s, seed, profile)).ToArray();
            var crew = new MatchBots(map, Enumerable.Range(0, WorldState.SeatCount).Where(s => !people.Contains(s))
                .Select(s => new BotPlayer(s, MatchBots.RoleOf(s), bots, (ulong)seed, $"bot-{s}")).ToArray());
            var world = simulation.World;
            var watcher = new Watcher(new FeelRecord { Seed = seed }, map);
            foreach (int seat in people) watcher.Record.IsPerson[seat] = true;

            while (!world.IsOver)
            {
                if (world.Tick > MatchClock.DrawTick) throw new InvalidOperationException($"Match {seed} does not end.");
                var orders = crew.Think(world).ToList();
                foreach (var person in persons)
                    if (person.Play(world, map) is Command command) orders.Add(new StampedCommand(world.Tick, command));
                watcher.Before(world, orders);
                var tick = recorder == null ? simulation.Step(orders) : recorder.Step(orders);
                watcher.After(world, tick);
                if (Environment.GetEnvironmentVariable("EV") is string ev) { int from = int.Parse(ev), t = world.Tick - 1; if (t >= from && t < from + 330) {
                    foreach (var c in tick.Commands) if (c.Command.Seat is 0 or 3) Console.WriteLine($"{t}   cmd {c.Command.Seat} {c.Command.Verb} {c.Command.TargetId} {c.Command.AimXMm},{c.Command.AimYMm}");
                    foreach (var c in tick.CastRefusals) Console.WriteLine($"{t}   refused {c.Seat} {c.Reason}");
                    foreach (var e in tick.Events) if (e.SourceId is 1 or 4 && e.Kind != SimEventKind.AttackCancelled || e.TargetId is 1 or 4) Console.WriteLine($"{t} {e.Kind} {e.SourceId}->{e.TargetId} {e.Amount}  hp {world.Heroes[0].Hp} {world.Heroes[3].Hp} d {Math.Sqrt((world.Heroes[0].Position - world.Heroes[3].Position).LengthSquared) / 1000:0.0}"); } }
            }
            foreach (var person in persons)
            {
                watcher.Record.Clicks[person.Seat] = person.Clicks;
                watcher.Record.Misclicks[person.Seat] = person.Misclicks;
            }
            if (recorder != null) save!(recorder);
            return watcher.Close(world);
        }

        private sealed class Watcher
        {
            private readonly MatchMap _map;
            private readonly int[] _idle = new int[WorldState.SeatCount], _brush = new int[WorldState.SeatCount];
            private readonly int[] _open = new int[WorldState.SeatCount], _openHp = new int[WorldState.SeatCount], _lastBlow = new int[WorldState.SeatCount];
            private readonly bool[] _isBack = new bool[WorldState.SeatCount]; // from the base, and has met nothing yet
            private readonly bool[] _openUnseen = new bool[WorldState.SeatCount], _wasSeen = new bool[WorldState.SeatCount];
            private readonly int[] _hpBefore = new int[WorldState.SeatCount];
            private readonly HashSet<int> _brushCasts = new(), _unseenCasts = new();
            private readonly Dictionary<(int Seat, int Sequence), int> _pressed = new();

            public Watcher(FeelRecord record, MatchMap map)
            {
                Record = record;
                _map = map;
                Array.Fill(_lastBlow, -10_000);
            }

            public FeelRecord Record { get; }

            public void Before(WorldState world, IReadOnlyList<StampedCommand> orders)
            {
                if (world.Tick % Minute == 0) Note(world);
                foreach (var hero in world.Heroes)
                {
                    _hpBefore[hero.Seat] = hero.Hp;
                    _wasSeen[hero.Seat] = hero.IsAlive && TeamSight.Sees(world, _map.Sight, hero.Team == Team.Blue ? Team.Red : Team.Blue, world.UnitAt(hero.Seat));
                }
                foreach (var order in orders)
                    if (AbilitySlots.Of(order.Command.Verb).HasValue) Record.Presses[order.Command.Seat]++;
            }

            public void After(WorldState world, TickData tick)
            {
                int now = world.Tick - 1;
                foreach (var refusal in tick.CastRefusals)
                {
                    if (refusal.Reason != CastRefusalReason.Busy) continue;
                    if (Record.DeadPresses[refusal.Seat]++ == 0) Record.FirstDeadPress[refusal.Seat] = now;
                }
                foreach (var e in tick.Events) Read(world, e, now);
                foreach (var death in tick.Deaths) Count(world, tick, death, now);
                foreach (var hero in world.Heroes) Live(world, hero, now);
            }

            private void Read(WorldState world, SimEvent e, int now)
            {
                if (!EntityIds.IsHero(e.SourceId)) { if (e.Kind == SimEventKind.Damage && EntityIds.IsHero(e.TargetId)) Blow(e, now); return; }
                if (e.Kind is SimEventKind.AttackStarted or SimEventKind.CastStarted)
                {
                    if (IsInBrush(world.Heroes[e.SourceId - 1].Position)) _brushCasts.Add(e.CastId);
                    if (!_wasSeen[e.SourceId - 1]) _unseenCasts.Add(e.CastId);
                }
                if (e.Kind is not (SimEventKind.Damage or SimEventKind.Executed) || !EntityIds.IsHero(e.TargetId)) return;
                Record.Damage += e.Amount;
                if (_brushCasts.Contains(e.CastId)) Record.FromBrush += e.Amount;
                Blow(e, now);
            }

            private void Blow(SimEvent e, int now)
            {
                int seat = e.TargetId - EntityIds.FirstHero;
                if (now - _lastBlow[seat] > ExchangeGap)
                {
                    _open[seat] = now;
                    _openHp[seat] = _hpBefore[seat];
                    _openUnseen[seat] = _unseenCasts.Contains(e.CastId);
                }
                _lastBlow[seat] = now;
            }

            private void Count(WorldState world, TickData tick, UnitDeath death, int now)
            {
                if (LaneNumbers.IsMinion(death.Kind) && EntityIds.IsHero(death.KillerId)) Record.LastHits[death.KillerId - EntityIds.FirstHero]++;
                if (death.Kind != UnitKind.Hero) return;
                int seat = death.VictimId - EntityIds.FirstHero;
                Record.Deaths.Add(new FeelDeath(seat, now, now - _open[seat], 100 * _openHp[seat] / world.Heroes[seat].MaxHp, _openUnseen[seat]));
                // The first who is paid for him has the takedown.
                foreach (var paid in tick.Announcements)
                    if (paid.Kind == MatchEventKind.GoldEarned && paid.OtherId == death.VictimId)
                    {
                        Record.Kills[paid.UnitId - EntityIds.FirstHero]++;
                        break;
                    }
                _lastBlow[seat] = -10_000;
            }

            private void Live(WorldState world, HeroState hero, int now)
            {
                int seat = hero.Seat;
                if (hero.Rank > 0 && Record.FirstRank[seat] == 0) Record.FirstRank[seat] = now;
                if (!hero.IsAlive) Record.Dead[seat]++;
                else if (hero.Hp * 100 < hero.MaxHp * WeakPercent) Record.Weak[seat]++;

                bool hasSomething = hero.IsAlive && now >= Minute / 3 && HasSomething(world, hero); // the first steps out of the base are the same for everyone
                if (now < Minute / 3) hasSomething = true;
                _idle[seat] = hasSomething ? 0 : _idle[seat] + 1;
                if (!hasSomething) Record.Idle[seat]++;
                if (!hero.IsAlive || Ranges.InRange(hero.Position, _map.Field!.Fountain(hero.Team), 6_000)) _isBack[seat] = true;
                else if (hasSomething) _isBack[seat] = false;
                else if (_isBack[seat]) Record.OnTheWay[seat]++;
                foreach (var foe in world.Heroes)
                {
                    if (!hero.IsAlive || !foe.IsAlive || foe.Team == hero.Team || !Ranges.InRange(foe.Position, hero.Position, HiddenMm) || !IsInBrush(foe.Position)) continue;
                    if (TeamSight.Sees(world, _map.Sight, hero.Team, world.UnitAt(foe.Seat))) continue;
                    if (Record.HiddenFoe[seat]++ == 0) Record.HiddenFoeTick[seat] = now;
                    break;
                }
                if (_idle[seat] > Record.LongestIdle[seat]) (Record.LongestIdle[seat], Record.LongestIdleTick[seat]) = (_idle[seat], now - _idle[seat] + 1);

                bool isHidden = hero.IsAlive && IsInBrush(hero.Position);
                _brush[seat] = isHidden ? _brush[seat] + 1 : 0;
                if (isHidden) Record.InBrush[seat]++;
                if (_brush[seat] > Record.LongestBrush[seat]) (Record.LongestBrush[seat], Record.LongestBrushTick[seat]) = (_brush[seat], now - _brush[seat] + 1);
            }

            /// <summary>An enemy, a camp or a structure he can see and walk to in about two seconds.</summary>
            private bool HasSomething(WorldState world, HeroState hero)
            {
                for (int i = 0; i < world.UnitCount; i++)
                {
                    UnitInfo unit = world.UnitAt(i);
                    if (!unit.IsAlive || !unit.IsHostileTo(hero.Team)) continue;
                    if (!Ranges.InRange(hero.Position, unit.Place, SomethingMm)) continue;
                    if (TeamSight.Sees(world, _map.Sight, hero.Team, unit)) return true;
                }
                return false;
            }

            private static bool IsInBrush(Vec2 place) => CrossroadsMap.Brush.Any(b => b.Contains(place));

            private void Note(WorldState world)
            {
                Record.Gold.Add(Enumerable.Range(0, WorldState.SeatCount).Select(world.EconomyMemory.GoldOf).ToArray());
                Record.Ranks.Add(world.Heroes.Select(h => h.Rank).ToArray());
            }

            public FeelRecord Close(WorldState world)
            {
                Record.Ticks = world.Tick - 1;
                Record.Winner = world.Status switch { MatchStatus.BlueWins => Team.Blue, MatchStatus.RedWins => Team.Red, _ => null };
                return Record;
            }
        }
    }
}
