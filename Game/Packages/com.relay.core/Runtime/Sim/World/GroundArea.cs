using System;

namespace Relay.Sim
{
    /// <summary>
    /// A place on the ground where something happens to every enemy who stands there: a strip along the aim, or a circle where the hero points. On the map it is a
    /// <see cref="GroundArea"/>. No guard stops it (SPEC section 38), and gates and cores do not feel it.
    /// <para>It works on a row of ticks. One tick is a blast, one tick after the other is a field that holds whoever is inside.</para>
    /// </summary>
    public readonly struct AreaDef
    {
        public const int MostMm = 20_000;

        /// <param name="lengthMm">Of a strip. 0 for a circle.</param>
        /// <param name="radiusMm">Of the circle, or half the width of the strip.</param>
        /// <param name="rangeMm">From the hero to the middle of the circle. 0 for a strip, which begins at the hero.</param>
        /// <param name="damage">0 for one that hurts nobody. Then it needs a status.</param>
        /// <param name="isTrap">It catches one hero and is gone.</param>
        public AreaDef(int releaseTick, int firstTick, int count, int everyTicks, int lengthMm, int radiusMm, int rangeMm, int damage = 0, HitStatus? status = null,
            int campBp = DamageFormula.FullBp, AmountId amount = default, bool isTrap = false)
        {
            if (isTrap && damage > 0) throw new ArgumentException("A trap only holds.", nameof(isTrap));
            if (releaseTick < 0) throw new ArgumentOutOfRangeException(nameof(releaseTick));
            if (firstTick < releaseTick) throw new ArgumentOutOfRangeException(nameof(firstTick));
            if (count < 1) throw new ArgumentOutOfRangeException(nameof(count));
            if (everyTicks < 0 || count > 1 && everyTicks == 0) throw new ArgumentOutOfRangeException(nameof(everyTicks));
            if (lengthMm < 0 || lengthMm > MostMm) throw new ArgumentOutOfRangeException(nameof(lengthMm));
            if (radiusMm < 1 || radiusMm > MostMm) throw new ArgumentOutOfRangeException(nameof(radiusMm));
            if (rangeMm < 0 || lengthMm > 0 && rangeMm > 0) throw new ArgumentOutOfRangeException(nameof(rangeMm));
            if (damage < 0) throw new ArgumentOutOfRangeException(nameof(damage));
            AbilityDef.CheckStatus(status, nameof(status));
            if (damage == 0 && !status.HasValue) throw new ArgumentException("An area must do something.", nameof(damage));
            if (campBp <= 0 || campBp > StrikeDef.MostCampBp) throw new ArgumentOutOfRangeException(nameof(campBp));
            ReleaseTick = releaseTick;
            FirstTick = firstTick;
            Count = count;
            EveryTicks = everyTicks;
            LengthMm = lengthMm;
            RadiusMm = radiusMm;
            RangeMm = rangeMm;
            Damage = damage;
            Status = status;
            CampBp = campBp;
            Amount = amount;
            IsTrap = isTrap;
        }

        /// <summary>The same circle or strip with another size.</summary>
        internal AreaDef With(int radiusMm) => new AreaDef(ReleaseTick, FirstTick, Count, EveryTicks, LengthMm, radiusMm, RangeMm, Damage, Status, CampBp, Amount, IsTrap);

        /// <summary>From this tick of the cast on it needs the hero no more: a stun does not take it away, only his death. Until then he aims.</summary>
        public int ReleaseTick { get; }

        /// <summary>The tick of the cast on which it works for the first time. Everyone sees where from the press on.</summary>
        public int FirstTick { get; }

        /// <summary>On how many ticks it works.</summary>
        public int Count { get; }

        /// <summary>From one of them to the next. Not used when <see cref="Count"/> is 1.</summary>
        public int EveryTicks { get; }

        public int LengthMm { get; }
        public int RadiusMm { get; }
        public int RangeMm { get; }

        /// <summary>Each time, at level 1.</summary>
        public int Damage { get; }

        /// <summary>Each time, for heroes. Null for nothing.</summary>
        public HitStatus? Status { get; }

        /// <summary>As <see cref="StrikeDef.CampBp"/>.</summary>
        public int CampBp { get; }

        /// <summary>As <see cref="StrikeDef.Amount"/>.</summary>
        public AmountId Amount { get; }

        /// <summary>The first hero who stands in it is caught, and then it is gone (<see cref="SpecId.Lance"/>).</summary>
        public bool IsTrap { get; }

        public bool IsStrip => LengthMm > 0;

        public int LastTick => FirstTick + (Count - 1) * EveryTicks;

        /// <summary>True when it works on this tick of the cast.</summary>
        public bool WorksOn(int castTick) =>
            castTick >= FirstTick && castTick <= LastTick && (castTick == FirstTick || (castTick - FirstTick) % EveryTicks == 0);

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(ReleaseTick);
            hasher.Add(FirstTick);
            hasher.Add(Count);
            hasher.Add(EveryTicks);
            hasher.Add(LengthMm);
            hasher.Add(RadiusMm);
            hasher.Add(RangeMm);
            hasher.Add(Damage);
            AbilityDef.Write(hasher, Status);
            hasher.Add(CampBp);
            hasher.Add((int)Amount);
            hasher.Add(IsTrap);
        }
    }

    /// <summary>
    /// An <see cref="AreaDef"/> on the map, from the press on. It lies where it was put, whatever becomes of its owner's aim, and goes with his death
    /// (SPEC section 11: owned zones). <see cref="GroundAreas"/> says what it does.
    /// </summary>
    public readonly struct GroundArea
    {
        /// <param name="ownerId"><see cref="EntityIds.None"/> for a client that is not told: then nobody's death takes it away.</param>
        /// <param name="castId">0 for a client: then no stun does.</param>
        /// <param name="place">The middle of a circle, the beginning of a strip.</param>
        public GroundArea(Team team, int ownerId, int castId, AreaDef def, Vec2 place, Direction aim, int startTick)
            : this(team, ownerId, castId, def, place, aim, startTick, false, 0, default, 0) { }

        private GroundArea(Team team, int ownerId, int castId, AreaDef def, Vec2 place, Direction aim, int startTick, bool isReleased, int damage, HitKind kind, int attackerBp)
        {
            Team = team;
            OwnerId = ownerId;
            CastId = castId;
            Def = def;
            Place = place;
            Aim = aim;
            StartTick = startTick;
            IsReleased = isReleased;
            Damage = damage;
            Kind = kind;
            AttackerBp = attackerBp;
        }

        public Team Team { get; }
        public int OwnerId { get; }
        public int CastId { get; }
        public AreaDef Def { get; }
        public Vec2 Place { get; }

        /// <summary>Where a strip leads. It means nothing for a circle.</summary>
        public Direction Aim { get; }

        /// <summary>The tick of the press. All ticks of <see cref="Def"/> count from it.</summary>
        public int StartTick { get; }

        /// <summary>Its hero has let go of it.</summary>
        public bool IsReleased { get; }

        // What it took from its hero at that moment (SPEC section 38: a snapshot).
        public int Damage { get; }
        public HitKind Kind { get; }
        public int AttackerBp { get; }

        /// <summary>The first tick without it.</summary>
        public int EndTick => StartTick + Def.LastTick + 1;

        public bool WorksOn(int tick) => IsReleased && Def.WorksOn(tick - StartTick);

        /// <summary>Whether the middle of someone is in it, edge included (SPEC section 38).</summary>
        public bool Contains(Vec2 place)
        {
            if (!Def.IsStrip) return Ranges.InRange(Place, place, Def.RadiusMm);
            Vec2 off = place - Place;
            long along = (long)off.X * Aim.X + (long)off.Y * Aim.Y, aside = Math.Abs((long)off.X * Aim.Y - (long)off.Y * Aim.X);
            return along >= 0 && along <= (long)Def.LengthMm * Direction.Scale && aside <= (long)Def.RadiusMm * Direction.Scale;
        }

        internal GroundArea Released(int damage, HitKind kind, int attackerBp) =>
            new GroundArea(Team, OwnerId, CastId, Def, Place, Aim, StartTick, true, damage, kind, attackerBp);

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add((int)Team);
            hasher.Add(OwnerId);
            hasher.Add(CastId);
            Def.WriteTo(hasher);
            hasher.Add(Place.X);
            hasher.Add(Place.Y);
            hasher.Add(Aim.X);
            hasher.Add(Aim.Y);
            hasher.Add(StartTick);
            hasher.Add(IsReleased);
            hasher.Add(Damage);
            hasher.Add((int)Kind);
            hasher.Add(AttackerBp);
        }
    }
}
