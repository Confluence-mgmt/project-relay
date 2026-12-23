using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// A living hero, minion, gate or core that the team of the bot sees now. There is no way to say "hidden" here:
    /// leave out what the team does not see, and leave out the dead.
    /// </summary>
    public readonly struct BotUnit
    {
        /// <param name="lane">The road of a minion. Null for everything else.</param>
        public BotUnit(int id, UnitKind kind, Team team, Vec2 place, int hp, SmithLane? lane = null)
        {
            if (id <= EntityIds.None) throw new ArgumentOutOfRangeException(nameof(id));
            if (kind != UnitKind.Hero && !LaneNumbers.IsMinion(kind) && !LaneNumbers.IsStructure(kind)) throw new ArgumentOutOfRangeException(nameof(kind));
            if (team != Team.Blue && team != Team.Red) throw new ArgumentOutOfRangeException(nameof(team));
            if (hp <= 0) throw new ArgumentOutOfRangeException(nameof(hp), "Leave out the dead.");
            if (lane.HasValue != LaneNumbers.IsMinion(kind)) throw new ArgumentException("Minions have a road, nothing else has.", nameof(lane));
            Id = id;
            Kind = kind;
            Team = team;
            Place = place;
            Hp = hp;
            Lane = lane;
        }

        public int Id { get; }
        public UnitKind Kind { get; }
        public Team Team { get; }
        public Vec2 Place { get; }
        public int Hp { get; }
        public SmithLane? Lane { get; }
    }

    /// <summary>One camp of the bot's own half, as its team knows it.</summary>
    public readonly struct BotCamp
    {
        /// <param name="timer">From <see cref="CampState.TimerFor"/> of the bot's team.</param>
        /// <param name="seenId">The camp itself while the team sees it there, otherwise <see cref="EntityIds.None"/>.</param>
        public BotCamp(CampKind kind, Vec2 home, CampTimerKind timer, int seenId = EntityIds.None)
        {
            CampNumbers.Of(kind); // refuses a kind that does not exist
            if (timer < CampTimerKind.Standing || timer > CampTimerKind.Over) throw new ArgumentOutOfRangeException(nameof(timer));
            if (seenId < EntityIds.None) throw new ArgumentOutOfRangeException(nameof(seenId));
            Kind = kind;
            Home = home;
            Timer = timer;
            SeenId = seenId;
        }

        public CampKind Kind { get; }
        public Vec2 Home { get; }
        public CampTimerKind Timer { get; }
        public int SeenId { get; }
    }

    /// <summary>The Smith as everyone knows him.</summary>
    public enum BotBoss
    {
        Away = 0,

        /// <summary>Here, with at least one seal.</summary>
        Sealed = 1,

        /// <summary>Here, and he can be claimed.</summary>
        Kneeling = 2,
    }

    /// <summary>A recorded button press for the training target.</summary>
    public readonly struct BotAttack
    {
        /// <param name="aim">The way from the hero to the cursor, as in <see cref="Command"/>.</param>
        public BotAttack(AbilitySlot slot, Vec2 aim)
        {
            if (slot < AbilitySlot.Q || slot > AbilitySlot.R) throw new ArgumentOutOfRangeException(nameof(slot));
            Slot = slot;
            Aim = aim;
        }

        public AbilitySlot Slot { get; }
        public Vec2 Aim { get; }
    }

    /// <summary>Everything one bot is told when it thinks.</summary>
    public sealed class BotView
    {
        private readonly BotUnit[] _units;
        private readonly BotCamp[] _camps;

        /// <param name="hp">Zero when the bot is dead.</param>
        /// <param name="home">The middle of its fountain.</param>
        /// <param name="basicDamage">What one basic of the bot does to a minion now.</param>
        /// <param name="units">Without the bot itself. Lowest id first.</param>
        /// <param name="camps">Only read for a jungle bot, who needs the three of its own half: 1, 2, 3.</param>
        public BotView(int seat, Team team, Vec2 place, int hp, int maxHp, Vec2 home, int basicDamage,
            IReadOnlyList<BotUnit> units, IReadOnlyList<BotCamp>? camps = null, BotBoss boss = BotBoss.Away)
        {
            if (seat < 0) throw new ArgumentOutOfRangeException(nameof(seat));
            if (team != Team.Blue && team != Team.Red) throw new ArgumentOutOfRangeException(nameof(team));
            if (maxHp <= 0) throw new ArgumentOutOfRangeException(nameof(maxHp));
            if (hp < 0 || hp > maxHp) throw new ArgumentOutOfRangeException(nameof(hp));
            if (basicDamage < 0) throw new ArgumentOutOfRangeException(nameof(basicDamage));
            if (units == null) throw new ArgumentNullException(nameof(units));
            if (boss < BotBoss.Away || boss > BotBoss.Kneeling) throw new ArgumentOutOfRangeException(nameof(boss));
            Seat = seat;
            Team = team;
            Place = place;
            Hp = hp;
            MaxHp = maxHp;
            Home = home;
            BasicDamage = basicDamage;
            Boss = boss;

            _units = new BotUnit[units.Count];
            for (int i = 0; i < _units.Length; i++)
            {
                _units[i] = units[i];
                if (i > 0 && _units[i].Id <= _units[i - 1].Id) throw new ArgumentException("Units come lowest id first, each once.", nameof(units));
                if (_units[i].Id == seat + 1) throw new ArgumentException("The bot itself does not belong in the list.", nameof(units));
            }
            _camps = new BotCamp[camps?.Count ?? 0];
            for (int i = 0; i < _camps.Length; i++) _camps[i] = camps![i];
        }

        public int Seat { get; }
        public Team Team { get; }
        public Vec2 Place { get; }
        public int Hp { get; }
        public int MaxHp { get; }
        public Vec2 Home { get; }
        public int BasicDamage { get; }
        public IReadOnlyList<BotUnit> Units => _units;
        public IReadOnlyList<BotCamp> Camps => _camps;
        public BotBoss Boss { get; }

        /// <summary>The nearest to the bot of those that fit, of equally near ones the lowest id. Null when none fits.</summary>
        internal BotUnit? Nearest(Predicate<BotUnit> fits)
        {
            BotUnit? best = null;
            long bestDistance = 0;
            foreach (var unit in _units)
            {
                long distance = (unit.Place - Place).LengthSquared;
                if (best.HasValue && distance >= bestDistance || !fits(unit)) continue;
                best = unit;
                bestDistance = distance;
            }
            return best;
        }

        /// <summary>How many of those that fit are this near to a place.</summary>
        internal int Count(Vec2 place, int rangeMm, Predicate<BotUnit> fits)
        {
            int count = 0;
            foreach (var unit in _units)
                if (Ranges.InRange(place, unit.Place, rangeMm) && fits(unit)) count++;
            return count;
        }
    }
}
