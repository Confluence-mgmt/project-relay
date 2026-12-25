using System;
using System.Collections.Generic;
using Relay.Sim;

namespace Relay.Protocol
{
    /// <summary>
    /// What only the player of a hero is told about it: orders, cooldowns, shields and effects. Nobody else gets it, teammates included.
    /// It never says who gave an effect, or where the hero is chasing to, because that could be someone the player cannot see.
    /// </summary>
    public sealed class OwnSnapshot
    {
        /// <summary>More than this are left out. The rules never come near it.</summary>
        public const int MaxShields = 16, MaxStatuses = 16;

        // MoveRemainder is less than two millimetres, in thirtieths.
        private const int MaxRemainder = 60;

        private const int MarkBit = 1, TrailBit = 2;

        private OwnSnapshot(OrderKind order, int orderTargetId, Vec2? moveGoal, Vec2 moveRemainder, int attackReadyTick, AbilityState[] abilities,
            Shield[] shields, StatusSnapshot[] statuses, int? guardEndTick, DamageBuff? damageBuff, CastSnapshot? cast, int experience, SpeedBuff? speedBuff,
            int grudgeStacks, int stormStacks, HeroMark? mark, LeapTrail? trail)
        {
            Order = order;
            OrderTargetId = orderTargetId;
            MoveGoal = moveGoal;
            MoveRemainder = moveRemainder;
            AttackReadyTick = attackReadyTick;
            Abilities = abilities;
            Shields = shields;
            Statuses = statuses;
            GuardEndTick = guardEndTick;
            DamageBuff = damageBuff;
            Cast = cast;
            Experience = experience;
            SpeedBuff = speedBuff;
            GrudgeStacks = grudgeStacks;
            StormStacks = stormStacks;
            Mark = mark;
            Trail = trail;
        }

        public OrderKind Order { get; }

        /// <summary><see cref="EntityIds.None"/> without an attack order, and when the player does not see the target.</summary>
        public int OrderTargetId { get; }

        /// <summary>Where a move order leads. Always null for an attack order.</summary>
        public Vec2? MoveGoal { get; }

        /// <summary>As <see cref="HeroState.MoveRemainder"/>, so that a client can go on from exactly this place.</summary>
        public Vec2 MoveRemainder { get; }

        /// <summary>The first tick on which a new basic attack may start.</summary>
        public int AttackReadyTick { get; }

        /// <summary>Charges and cooldowns, by <see cref="AbilitySlot"/>. Always four.</summary>
        public IReadOnlyList<AbilityState> Abilities { get; }

        /// <summary>In the order in which they break.</summary>
        public IReadOnlyList<Shield> Shields { get; }

        public IReadOnlyList<StatusSnapshot> Statuses { get; }

        /// <summary>The first tick on which the open guard is over. Null when none is open.</summary>
        public int? GuardEndTick { get; }

        public DamageBuff? DamageBuff { get; }

        /// <summary>The cast that locks the hero, null when there is none.</summary>
        public CastSnapshot? Cast { get; }

        /// <summary>In hundredths, all of it since the start (<see cref="HeroState.Experience"/>). Nobody else is told: they see his level.</summary>
        public int Experience { get; }

        /// <summary>
        /// Whom he has marked, seen or not: he knows it, because he did it. The number of the cast is not sent and is 0. Whom somebody else has marked everyone who sees that one hears
        /// as a <see cref="SimEventKind.Marked"/>.
        /// </summary>
        public HeroMark? Mark { get; }

        /// <summary>His last leap (<see cref="HeroState.Trail"/>). Its goal is only as new as his team has seen the other one.</summary>
        public LeapTrail? Trail { get; }

        /// <summary>He walks faster until then.</summary>
        public SpeedBuff? SpeedBuff { get; }

        /// <summary>Of <see cref="ItemPassive.Grudge"/> and <see cref="ItemPassive.Storm"/>. His attack damage and speed follow from them.</summary>
        public int GrudgeStacks { get; }

        public int StormStacks { get; }

        /// <param name="hero">The hero of the player who will get it, and of no one else.</param>
        /// <param name="castId">What this player knows the running cast by. Not used when there is none.</param>
        /// <param name="orderTargetId"><see cref="EntityIds.None"/> when the player does not see the target.</param>
        public static OwnSnapshot From(HeroState hero, int castId, int orderTargetId)
        {
            var shields = hero.Shields.AsSpan(0, Math.Min(MaxShields, hero.Shields.Length)).ToArray();
            var statuses = new StatusSnapshot[Math.Min(MaxStatuses, hero.Statuses.Length)];
            for (int i = 0; i < statuses.Length; i++) statuses[i] = new StatusSnapshot(hero.Statuses[i].Kind, hero.Statuses[i].AmountBp, hero.Statuses[i].EndTick);
            var cast = hero.Cast is ActiveCast c ? new CastSnapshot(castId, c.Slot, c.StartTick, new Vec2(c.Aim.X, c.Aim.Y), c.DashStopped) : (CastSnapshot?)null;
            return new OwnSnapshot(hero.Order, hero.Order == OrderKind.Attack ? orderTargetId : EntityIds.None,
                hero.Order == OrderKind.Move ? hero.MoveGoal : null, hero.MoveRemainder, hero.AttackReadyTick, (AbilityState[])hero.Abilities.Clone(),
                shields, statuses, hero.Guard?.EndTick, hero.DamageBuff, cast, hero.Experience.Hundredths,
                hero.SpeedBuff, hero.Owned.Has(ItemPassive.Grudge) ? hero.Passives.GrudgeStacks(hero.SheetTick + 1) : 0, hero.Owned.Has(ItemPassive.Storm) ? hero.Passives.StormStacks(hero.SheetTick + 1) : 0,
                hero.Mark is HeroMark mark ? new HeroMark(mark.TargetId, 0, mark.EndTick) : (HeroMark?)null, hero.Trail);
        }

        internal MessageRefusal Check(int tick)
        {
            if (Order < OrderKind.None || Order > OrderKind.Hold) return MessageRefusal.UnknownEnum;
            if (!WireLimits.IsEntityOrNone(OrderTargetId)) return MessageRefusal.OutOfRange;
            if (OrderTargetId != EntityIds.None && Order != OrderKind.Attack || MoveGoal.HasValue && Order != OrderKind.Move) return MessageRefusal.Contradiction;
            if (MoveGoal is Vec2 goal && !Crossroads.Contains(goal)) return MessageRefusal.OutOfRange;
            if (!WireLimits.IsWithin(MoveRemainder.X, MaxRemainder) || !WireLimits.IsWithin(MoveRemainder.Y, MaxRemainder) || AttackReadyTick < 0) return MessageRefusal.OutOfRange;
            if (Abilities.Count != AbilitySlots.Count || Shields.Count > MaxShields || Statuses.Count > MaxStatuses) return MessageRefusal.BadCount;
            foreach (var ability in Abilities)
                if (ability.Charges < 0 || ability.NextChargeTick < 0 || ability.NextCastTick < 0) return MessageRefusal.OutOfRange;
            foreach (var shield in Shields)
                if (shield.Amount < 1 || shield.EndTick < 0) return MessageRefusal.OutOfRange;
            foreach (var status in Statuses)
            {
                if (status.Kind < StatusKind.Slow || status.Kind > StatusKind.Taunt) return MessageRefusal.UnknownEnum;
                if (status.AmountBp < 0 || status.EndTick < 0) return MessageRefusal.OutOfRange;
            }
            if (GuardEndTick < 0 || DamageBuff?.BonusBp < 0 || DamageBuff?.EndTick < 0) return MessageRefusal.OutOfRange;
            if (Experience < 0 || Experience > LevelRules.MostHundredths) return MessageRefusal.OutOfRange;
            if (SpeedBuff?.BonusBp < 0 || SpeedBuff?.EndTick < 0 || GrudgeStacks > ItemTable.GrudgeMostStacks || StormStacks > ItemTable.StormMostStacks) return MessageRefusal.OutOfRange;
            if (Mark is HeroMark mark && (!EntityIds.IsHero(mark.TargetId) || mark.EndTick < 0)) return MessageRefusal.OutOfRange;
            if (Trail is LeapTrail trail && (!EntityIds.IsHero(trail.TargetId) || trail.EndTick < 0 || !Crossroads.Contains(trail.From) || !Crossroads.Contains(trail.To) || !Crossroads.Contains(trail.Goal)))
                return MessageRefusal.OutOfRange;
            return Cast.HasValue ? Cast.Value.Check(tick) : MessageRefusal.None;
        }

        /// <summary>Compares the bytes, so that no field can be forgotten.</summary>
        internal bool IsSame(OwnSnapshot other)
        {
            var mine = new WireWriter(stackalloc byte[512]);
            var theirs = new WireWriter(stackalloc byte[512]);
            Write(ref mine);
            other.Write(ref theirs);
            return !mine.Failed && !theirs.Failed && mine.Written.SequenceEqual(theirs.Written);
        }

        internal void Write(ref WireWriter writer)
        {
            writer.WriteU8((byte)Order);
            writer.WriteI32(OrderTargetId);
            writer.WriteBool(MoveGoal.HasValue);
            if (MoveGoal is Vec2 goal) Write(ref writer, goal);
            Write(ref writer, MoveRemainder);
            writer.WriteI32(AttackReadyTick);
            foreach (var ability in Abilities)
            {
                writer.WriteI32(ability.Charges);
                writer.WriteI32(ability.NextChargeTick);
                writer.WriteI32(ability.NextCastTick);
            }
            writer.WriteU8((byte)Shields.Count);
            foreach (var shield in Shields)
            {
                writer.WriteI32(shield.Amount);
                writer.WriteI32(shield.EndTick);
            }
            writer.WriteU8((byte)Statuses.Count);
            foreach (var status in Statuses)
            {
                writer.WriteU8((byte)status.Kind);
                writer.WriteI32(status.AmountBp);
                writer.WriteI32(status.EndTick);
            }
            writer.WriteBool(GuardEndTick.HasValue);
            if (GuardEndTick.HasValue) writer.WriteI32(GuardEndTick.Value);
            writer.WriteBool(DamageBuff.HasValue);
            if (DamageBuff is DamageBuff buff)
            {
                writer.WriteI32(buff.BonusBp);
                writer.WriteI32(buff.EndTick);
            }
            writer.WriteBool(Cast.HasValue);
            if (Cast.HasValue) Cast.Value.Write(ref writer);
            writer.WriteI32(Experience);
            writer.WriteBool(SpeedBuff.HasValue);
            if (SpeedBuff is SpeedBuff speed)
            {
                writer.WriteI32(speed.BonusBp);
                writer.WriteI32(speed.EndTick);
            }
            writer.WriteU8((byte)(GrudgeStacks << 4 | StormStacks));
            writer.WriteU8((byte)((Mark.HasValue ? MarkBit : 0) | (Trail.HasValue ? TrailBit : 0)));
            if (Mark is HeroMark mark)
            {
                writer.WriteU8((byte)mark.TargetId);
                writer.WriteI32(mark.EndTick);
            }
            if (!(Trail is LeapTrail trail)) return;
            writer.WriteU8((byte)trail.TargetId);
            Write(ref writer, trail.From);
            Write(ref writer, trail.To);
            Write(ref writer, trail.Goal);
            writer.WriteI32(trail.EndTick);
        }

        internal static MessageRefusal Read(ref WireReader reader, out OwnSnapshot? own)
        {
            own = null;
            bool flagsAreGood = true;
            var order = (OrderKind)reader.ReadU8();
            int orderTargetId = reader.ReadI32();
            Vec2? goal = null;
            if (ReadFlag(ref reader, ref flagsAreGood)) goal = ReadVec2(ref reader);
            Vec2 remainder = ReadVec2(ref reader);
            int attackReadyTick = reader.ReadI32();
            var abilities = new AbilityState[AbilitySlots.Count];
            for (int i = 0; i < abilities.Length; i++)
            {
                int charges = reader.ReadI32(), nextCharge = reader.ReadI32(), nextCast = reader.ReadI32();
                abilities[i] = new AbilityState(charges, nextCharge, nextCast);
            }
            int count = reader.ReadU8();
            if (count > MaxShields) return flagsAreGood ? MessageRefusal.BadCount : MessageRefusal.UnknownEnum;
            var shields = new Shield[count];
            for (int i = 0; i < count; i++)
            {
                int amount = reader.ReadI32(), end = reader.ReadI32();
                shields[i] = new Shield(amount, end);
            }
            count = reader.ReadU8();
            if (count > MaxStatuses) return flagsAreGood ? MessageRefusal.BadCount : MessageRefusal.UnknownEnum;
            var statuses = new StatusSnapshot[count];
            for (int i = 0; i < count; i++)
            {
                var kind = (StatusKind)reader.ReadU8();
                int amount = reader.ReadI32(), end = reader.ReadI32();
                statuses[i] = new StatusSnapshot(kind, amount, end);
            }
            int? guardEnd = null;
            if (ReadFlag(ref reader, ref flagsAreGood)) guardEnd = reader.ReadI32();
            DamageBuff? buff = null;
            if (ReadFlag(ref reader, ref flagsAreGood))
            {
                int bonus = reader.ReadI32(), end = reader.ReadI32();
                buff = new DamageBuff(bonus, end);
            }
            CastSnapshot? cast = null;
            if (ReadFlag(ref reader, ref flagsAreGood))
            {
                int castId = reader.ReadI32();
                var slot = (AbilitySlot)reader.ReadU8();
                int start = reader.ReadI32();
                Vec2 aim = ReadVec2(ref reader);
                cast = new CastSnapshot(castId, slot, start, aim, ReadFlag(ref reader, ref flagsAreGood));
            }
            int experience = reader.ReadI32();
            SpeedBuff? speed = null;
            if (ReadFlag(ref reader, ref flagsAreGood))
            {
                int bonus = reader.ReadI32(), end = reader.ReadI32();
                speed = new SpeedBuff(bonus, end);
            }
            int stacks = reader.ReadU8();
            byte leaps = reader.ReadU8();
            flagsAreGood &= leaps <= (MarkBit | TrailBit);
            HeroMark? mark = null;
            if ((leaps & MarkBit) != 0)
            {
                int target = reader.ReadU8();
                mark = new HeroMark(target, 0, reader.ReadI32());
            }
            LeapTrail? trail = null;
            if ((leaps & TrailBit) != 0)
            {
                int target = reader.ReadU8();
                Vec2 from = ReadVec2(ref reader), to = ReadVec2(ref reader), leapGoal = ReadVec2(ref reader);
                trail = new LeapTrail(target, from, to, leapGoal, reader.ReadI32());
            }
            own = new OwnSnapshot(order, orderTargetId, goal, remainder, attackReadyTick, abilities, shields, statuses, guardEnd, buff, cast, experience, speed, stacks >> 4, stacks & 15, mark, trail);
            return flagsAreGood ? MessageRefusal.None : MessageRefusal.UnknownEnum;
        }

        // Not ReadBool: that would call a bad flag a bad length.
        private static bool ReadFlag(ref WireReader reader, ref bool isGood)
        {
            byte flag = reader.ReadU8();
            isGood &= flag <= 1;
            return flag == 1;
        }

        internal static void Write(ref WireWriter writer, Vec2 value)
        {
            writer.WriteI32(value.X);
            writer.WriteI32(value.Y);
        }

        internal static Vec2 ReadVec2(ref WireReader reader)
        {
            int x = reader.ReadI32();
            return new Vec2(x, reader.ReadI32());
        }
    }

    /// <summary>A slow, root or stun, without saying whose it is.</summary>
    public readonly struct StatusSnapshot
    {
        public StatusSnapshot(StatusKind kind, int amountBp, int endTick)
        {
            Kind = kind;
            AmountBp = amountBp;
            EndTick = endTick;
        }

        public StatusKind Kind { get; }

        /// <summary>As <see cref="Status.AmountBp"/>.</summary>
        public int AmountBp { get; }

        /// <summary>The first tick on which it is over.</summary>
        public int EndTick { get; }
    }

    /// <summary>The player's own cast that is still running, as <see cref="ActiveCast"/>.</summary>
    public readonly struct CastSnapshot
    {
        public CastSnapshot(int castId, AbilitySlot slot, int startTick, Vec2 aim, bool dashStopped)
        {
            CastId = castId;
            Slot = slot;
            StartTick = startTick;
            Aim = aim;
            DashStopped = dashStopped;
        }

        /// <summary>The same as in the combat events of this cast.</summary>
        public int CastId { get; }

        public AbilitySlot Slot { get; }

        public int StartTick { get; }

        /// <summary>The X and Y of a <see cref="Direction"/>, as in <see cref="HeroSnapshot.Facing"/>.</summary>
        public Vec2 Aim { get; }

        public bool DashStopped { get; }

        internal MessageRefusal Check(int tick)
        {
            if (Slot < AbilitySlot.Q || Slot > AbilitySlot.R) return MessageRefusal.UnknownEnum;
            return CastId >= 1 && StartTick >= 0 && StartTick <= tick && WireLimits.IsDirection(Aim) ? MessageRefusal.None : MessageRefusal.OutOfRange;
        }

        internal void Write(ref WireWriter writer)
        {
            writer.WriteI32(CastId);
            writer.WriteU8((byte)Slot);
            writer.WriteI32(StartTick);
            OwnSnapshot.Write(ref writer, Aim);
            writer.WriteBool(DashStopped);
        }
    }
}
