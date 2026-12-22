using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// One minion (SPEC section 07). A plain copy is a save: every call gives back the next state and changes nothing here.
    /// <para>From its spawn tick on, on every tick: call <see cref="Act"/> once for each minion and structure, all with the
    /// same list, made after the heroes have moved. Only then let the minions walk and the hits land. Otherwise whoever
    /// comes first in the list would have an advantage. Then call <see cref="Hit"/> for each hit and
    /// <see cref="SeeAllyHurt"/> for each hero who hurt a hero.</para>
    /// </summary>
    public struct MinionState
    {
        private LaneAttack _attack;
        private LaneAttackers _attackers;

        /// <summary>Where it left its march to follow someone. Null while it marches or has not walked since.</summary>
        private Vec2? _pursuitStart;

        private bool _isReturning;

        /// <summary>It gave up a pursuit, and an enemy has been near ever since. It follows nobody until none is.</summary>
        private bool _isTired;

        /// <summary>It has been through its first <see cref="Act"/>. Before that nothing can have happened to it.</summary>
        private bool _hasActed;

        public UnitKind Kind { get; private set; }

        /// <summary>The tick <see cref="Act"/> expects next. Hits belong to the one before.</summary>
        public int NextTick { get; private set; }

        /// <summary>At zero it is dead. Take it off the map at the end of the tick and do not call it again.</summary>
        public int Hp { get; private set; }

        /// <summary>Who its windup is for, <see cref="EntityIds.None"/> when there is none.</summary>
        internal readonly int WindupTargetId => _attack.TargetId;

        /// <param name="tick">When its wave spawns. It acts on this tick already.</param>
        public static MinionState Spawn(UnitKind kind, int tick)
        {
            if (!LaneNumbers.IsMinion(kind)) throw new ArgumentOutOfRangeException(nameof(kind));
            if (tick < 0) throw new ArgumentOutOfRangeException(nameof(tick));
            return new MinionState { Kind = kind, NextTick = tick, Hp = LaneNumbers.Of(kind).MaxHp };
        }

        /// <summary>Its target, its attack and its walk of one tick.</summary>
        /// <param name="me">This minion.</param>
        /// <param name="isOnRoad">It stands on the strip of its own road. A minion that returns marches on from there.</param>
        /// <param name="units">
        /// Lowest id first. All heroes, minions, gates and cores, or at least those near it. Itself, friends and the dead
        /// may be in it and do not count.
        /// </param>
        public readonly MinionTurn Act(int tick, in LaneUnit me, bool isOnRoad, IReadOnlyList<LaneUnit> units)
        {
            if (Kind != default && Hp == 0) throw new InvalidOperationException("The minion is dead.");
            LaneChoice.CheckSelf(me, Kind, Hp);
            if (tick != NextTick) throw new ArgumentOutOfRangeException(nameof(tick), $"Tick {NextTick} comes next, not {tick}.");
            if (isOnRoad && me.IsInJungle) throw new ArgumentException("It is on the road or in the jungle, not both.", nameof(isOnRoad));
            if (units == null) throw new ArgumentNullException(nameof(units));

            var next = this;
            next.NextTick = tick + 1;
            next._hasActed = true;
            if (tick >= MatchClock.OvertimeTick)
            {
                next.Hp = 0;
                return new MinionTurn(next, new LaneEvent(LaneEventKind.Removed), MinionWalk.Stay, EntityIds.None);
            }
            return next.Play(tick, me, isOnRoad, units);
        }

        /// <summary>
        /// An enemy hero did damage to an allied hero, to HP or to a shield, on the tick of the last <see cref="Act"/>.
        /// Near enough, this minion prefers that hero for 2 s.
        /// </summary>
        /// <param name="place">Where this minion stands.</param>
        public readonly MinionState SeeAllyHurt(int tick, Vec2 place, int attackerId, Vec2 victimPlace)
        {
            CheckPlayed(tick);
            var next = this;
            if (Ranges.InRange(place, victimPlace, LaneNumbers.HelpMm)) next._attackers.Add(attackerId, tick);
            else if (attackerId <= EntityIds.None) throw new ArgumentOutOfRangeException(nameof(attackerId));
            return next;
        }

        /// <summary>Something hit it on the tick of the last <see cref="Act"/>. Once dead, nothing changes any more.</summary>
        /// <param name="damage">After every multiplier.</param>
        public readonly LaneHit<MinionState> Hit(int tick, int damage)
        {
            CheckPlayed(tick);
            if (damage <= 0) throw new ArgumentOutOfRangeException(nameof(damage));
            int taken = Math.Min(damage, Hp);
            var next = this;
            next.Hp -= taken;
            return new LaneHit<MinionState>(next, taken, taken > 0 && next.Hp == 0);
        }

        /// <summary>Field order is fixed. An optional field is a bool, then the value if there is one.</summary>
        public readonly void WriteTo(StateHasher hasher)
        {
            hasher.Add((int)Kind);
            hasher.Add(NextTick);
            hasher.Add(Hp);
            _attack.WriteTo(hasher);
            _attackers.WriteTo(hasher);
            hasher.Add(_pursuitStart.HasValue);
            if (_pursuitStart is Vec2 start)
            {
                hasher.Add(start.X);
                hasher.Add(start.Y);
            }
            hasher.Add(_isReturning);
            hasher.Add(_isTired);
            hasher.Add(_hasActed);
        }

        private readonly void CheckPlayed(int tick)
        {
            if (!_hasActed || tick != NextTick - 1) throw new ArgumentOutOfRangeException(nameof(tick), $"Tick {NextTick} comes next, so tick {tick} is not the one just played.");
        }

        /// <summary>Changes this value. Only <see cref="Act"/> calls it, on its copy.</summary>
        private MinionTurn Play(int tick, in LaneUnit me, bool isOnRoad, IReadOnlyList<LaneUnit> units)
        {
            if (me.IsInJungle || _pursuitStart is Vec2 start && !Ranges.InRange(start, me.Place, LaneNumbers.PursuitMm))
            {
                _pursuitStart = null;
                _isReturning = _isTired = true;
            }
            if (_isReturning && isOnRoad) _isReturning = false;
            if (_isReturning)
            {
                var stopped = _attack.IsWindingUp ? _attack.Stop() : default;
                return new MinionTurn(this, stopped, MinionWalk.BackToRoad, EntityIds.None);
            }

            var numbers = LaneNumbers.Of(Kind);
            var choice = new LaneChoice();
            LaneUnit? held = null;
            bool isAlone = true;
            int lastId = EntityIds.None;
            for (int i = 0; i < units.Count; i++)
            {
                var unit = LaneChoice.Read(units, i, ref lastId);
                if (unit.Team == me.Team || !unit.IsAlive || !unit.IsSeen) continue;
                if (unit.Id == _attack.TargetId) held = unit;

                long distance = (unit.Place - me.Place).LengthSquared;
                if (distance > (long)LaneNumbers.LookMm * LaneNumbers.LookMm) continue;
                long reach = LaneAttack.ReachTo(numbers, unit.Kind);
                if (distance > reach * reach)
                {
                    if (unit.IsInJungle) continue;
                    isAlone = false;
                    if (_isTired) continue;
                }
                else isAlone = false;
                choice.Offer(unit, RankOf(unit, tick), distance);
            }
            if (isAlone) _isTired = false;

            LaneEvent what = default;
            if (_attack.IsWindingUp)
            {
                if (held is LaneUnit target)
                {
                    what = _attack.TryRelease(tick, numbers, me.Place, target);
                    if (_attack.IsWindingUp) return new MinionTurn(this, what, MinionWalk.Stay, target.Id);
                }
                else what = _attack.Stop();
            }

            if (!choice.IsMade)
            {
                _pursuitStart = null;
                return new MinionTurn(this, what, MinionWalk.AlongRoad, EntityIds.None);
            }
            var best = choice.Best;
            if (!Ranges.InRange(me.Place, best.Place, LaneAttack.ReachTo(numbers, best.Kind)))
            {
                _pursuitStart ??= me.Place;
                return new MinionTurn(this, what, MinionWalk.ToTarget, best.Id);
            }
            var started = _attack.TryStart(tick, best.Id);
            return new MinionTurn(this, started.Kind == LaneEventKind.None ? what : started, MinionWalk.Stay, best.Id);
        }

        /// <summary>The lower, the better.</summary>
        private readonly int RankOf(in LaneUnit unit, int tick)
        {
            switch (unit.Kind)
            {
                case UnitKind.Hero: return _attackers.Has(unit.Id, tick) ? 0 : 2;
                case UnitKind.Gate: return 3;
                case UnitKind.Core: return 4;
                default: return 1;
            }
        }
    }
}
