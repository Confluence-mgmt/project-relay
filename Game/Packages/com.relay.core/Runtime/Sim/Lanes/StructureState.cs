using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// One gate or core (SPEC section 07). A plain copy is a save: every call gives back the next state and changes nothing
    /// here. Nothing ever heals it.
    /// <para>From tick 0 on, on every tick: <see cref="Act"/> once, with the same list as the minions, then
    /// <see cref="Hit"/> and <see cref="SeeAllyHurt"/>. See <see cref="MinionState"/>. A fallen one may go on like this.</para>
    /// </summary>
    public struct StructureState
    {
        private const int GatesPerTeam = 2;

        private LaneAttack _attack;
        private LaneAttackers _attackers;

        public UnitKind Kind { get; private set; }

        /// <summary>The tick <see cref="Act"/> expects next. Hits belong to the one before.</summary>
        public int NextTick { get; private set; }

        /// <summary>At zero it has fallen.</summary>
        public int Hp { get; private set; }

        /// <summary>An enemy minion was near enough on this tick, so basics do full damage.</summary>
        public bool IsEscorted { get; private set; }

        /// <summary>Nothing hurts it on this tick: a core with both gates, or anything from 15:00 on (ruling R24).</summary>
        public bool IsImmune { get; private set; }

        /// <summary>Who its windup is for, <see cref="EntityIds.None"/> when there is none.</summary>
        internal readonly int WindupTargetId => _attack.TargetId;

        /// <summary>On tick 0, with full HP.</summary>
        public static StructureState AtStart(UnitKind kind)
        {
            if (!LaneNumbers.IsStructure(kind)) throw new ArgumentOutOfRangeException(nameof(kind));
            return new StructureState { Kind = kind, Hp = LaneNumbers.Of(kind).MaxHp };
        }

        /// <summary>Its target and its attack of one tick, and what this tick's hits can do to it.</summary>
        /// <param name="me">This structure.</param>
        /// <param name="units">
        /// Lowest id first. All heroes and minions, or at least those near it. A core needs both gates of its team in here,
        /// also the fallen ones.
        /// </param>
        public readonly StructureTurn Act(int tick, in LaneUnit me, IReadOnlyList<LaneUnit> units)
        {
            LaneChoice.CheckSelf(me, Kind, Hp);
            if (tick != NextTick) throw new ArgumentOutOfRangeException(nameof(tick), $"Tick {NextTick} comes next, not {tick}.");
            if (units == null) throw new ArgumentNullException(nameof(units));

            var next = this;
            next.NextTick = tick + 1;
            return next.Play(tick, me, units);
        }

        /// <summary>
        /// An enemy hero did damage to an allied hero, to HP or to a shield, on the tick of the last <see cref="Act"/>.
        /// If the ally stood in range, this structure prefers that hero for 2 s.
        /// </summary>
        /// <param name="place">Where this structure stands.</param>
        public readonly StructureState SeeAllyHurt(int tick, Vec2 place, int attackerId, Vec2 victimPlace)
        {
            CheckPlayed(tick);
            var next = this;
            if (Ranges.InRange(place, victimPlace, LaneNumbers.Of(Kind).ReachMm)) next._attackers.Add(attackerId, tick);
            else if (attackerId <= EntityIds.None) throw new ArgumentOutOfRangeException(nameof(attackerId));
            return next;
        }

        /// <summary>
        /// A basic of a hero or a minion landed on the tick of the last <see cref="Act"/>. Abilities do nothing to
        /// structures, so never call it for one.
        /// </summary>
        /// <param name="attackerBp">
        /// What the attacker multiplies with. It must come in here, because damage is rounded only once.
        /// </param>
        /// <param name="armor">What of its armor counts against this attacker.</param>
        public readonly LaneHit<StructureState> Hit(int tick, int baseDamage, int attackerBp, int armor = 0)
        {
            CheckPlayed(tick);
            if (baseDamage <= 0) throw new ArgumentOutOfRangeException(nameof(baseDamage));
            int damage = StatFormulas.Damage(baseDamage, attackerBp, IsEscorted ? DamageFormula.FullBp : LaneNumbers.UnescortedBp, armor);
            int taken = IsImmune ? 0 : Math.Min(damage, Hp);
            var next = this;
            next.Hp -= taken;
            return new LaneHit<StructureState>(next, taken, taken > 0 && next.Hp == 0);
        }

        /// <summary>Field order is fixed.</summary>
        public readonly void WriteTo(StateHasher hasher)
        {
            hasher.Add((int)Kind);
            hasher.Add(NextTick);
            hasher.Add(Hp);
            hasher.Add(IsEscorted);
            hasher.Add(IsImmune);
            _attack.WriteTo(hasher);
            _attackers.WriteTo(hasher);
        }

        private readonly void CheckPlayed(int tick)
        {
            if (tick < 0 || tick != NextTick - 1) throw new ArgumentOutOfRangeException(nameof(tick), $"The last tick was {NextTick - 1}, not {tick}.");
        }

        /// <summary>Changes this value. Only <see cref="Act"/> calls it, on its copy.</summary>
        private StructureTurn Play(int tick, in LaneUnit me, IReadOnlyList<LaneUnit> units)
        {
            var numbers = LaneNumbers.Of(Kind);
            var choice = new LaneChoice();
            LaneUnit? held = null;
            bool isEscorted = false;
            int gates = 0, standing = 0, lastId = EntityIds.None;
            for (int i = 0; i < units.Count; i++)
            {
                var unit = LaneChoice.Read(units, i, ref lastId);
                if (unit.Team == me.Team)
                {
                    if (unit.Kind != UnitKind.Gate) continue;
                    gates++;
                    if (unit.IsAlive) standing++;
                    continue;
                }
                if (!unit.IsAlive || LaneNumbers.IsStructure(unit.Kind)) continue;

                bool isMinion = unit.Kind != UnitKind.Hero;
                long distance = (unit.Place - me.Place).LengthSquared;
                // A wave counts as an escort even where nobody sees it.
                if (isMinion && distance <= (long)LaneNumbers.EscortMm * LaneNumbers.EscortMm) isEscorted = true;
                if (!unit.IsSeen) continue;
                if (unit.Id == _attack.TargetId) held = unit;
                if (distance > (long)numbers.ReachMm * numbers.ReachMm) continue;
                choice.Offer(unit, isMinion ? 1 : _attackers.Has(unit.Id, tick) ? 0 : 2, distance);
            }
            if (Kind == UnitKind.Core && gates != GatesPerTeam)
                throw new ArgumentException($"A core needs both gates of its team in the list, fallen or not. It has {gates}.", nameof(units));

            IsEscorted = isEscorted;
            IsImmune = tick >= MatchClock.OvertimeTick || Kind == UnitKind.Core && standing == GatesPerTeam;
            if (Hp == 0 || tick >= MatchClock.OvertimeTick) return new StructureTurn(this, default, EntityIds.None);

            LaneEvent what = default;
            if (_attack.IsWindingUp)
            {
                if (held is LaneUnit target)
                {
                    what = _attack.TryRelease(tick, numbers, me.Place, target);
                    if (_attack.IsWindingUp) return new StructureTurn(this, what, target.Id);
                }
                else what = _attack.Stop();
            }
            if (!choice.IsMade) return new StructureTurn(this, what, EntityIds.None);

            var started = _attack.TryStart(tick, choice.Best.Id);
            return new StructureTurn(this, started.Kind == LaneEventKind.None ? what : started, choice.Best.Id);
        }
    }
}
