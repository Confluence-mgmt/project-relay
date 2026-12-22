using System;

namespace Relay.Sim
{
    /// <summary>
    /// The fixed numbers of one ability (SPEC section 37). It says when each part happens, and the stages do the rest.
    /// Every tick in it counts from the tick on which the cast was accepted, which is 0.
    /// A part that the ability does not have is null.
    /// </summary>
    public sealed class AbilityDef
    {
        public AbilityDef(int cooldownTicks, int controlTick, int charges = 1, int ticksBetweenCasts = 0,
            StrikeDef? strikes = null, StrikeDef? finisher = null, DashDef? dash = null, ShotDef? shot = null, GuardDef? guard = null,
            int unlockTick = 0, int walkingBp = 0)
        {
            if (cooldownTicks <= 0) throw new ArgumentOutOfRangeException(nameof(cooldownTicks));
            if (controlTick < 0) throw new ArgumentOutOfRangeException(nameof(controlTick));
            if (charges <= 0) throw new ArgumentOutOfRangeException(nameof(charges));
            if (ticksBetweenCasts < 0) throw new ArgumentOutOfRangeException(nameof(ticksBetweenCasts));
            if (unlockTick < 0) throw new ArgumentOutOfRangeException(nameof(unlockTick));
            if (walkingBp < 0 || walkingBp > DamageFormula.FullBp) throw new ArgumentOutOfRangeException(nameof(walkingBp));
            if (walkingBp > 0 && (controlTick == 0 || dash.HasValue))
                throw new ArgumentException("An instant cast never holds the hero, and a dash is already a way to move.", nameof(walkingBp));
            if (!strikes.HasValue && !dash.HasValue && !shot.HasValue && !guard.HasValue)
                throw new ArgumentException("An ability must do something.");
            if (finisher.HasValue && !(strikes?.LastTick < finisher.Value.FirstTick))
                throw new ArgumentException("A finisher comes after the other strikes.", nameof(finisher));
            if (dash is DashDef way && way.Hit.HasValue
                && (strikes?.LandsWithin(way.FirstTick, way.LastTick) == true || finisher?.LandsWithin(way.FirstTick, way.LastTick) == true))
                throw new ArgumentException("A dash that hits and a strike on the same tick could hit someone twice.", nameof(dash));

            CooldownTicks = cooldownTicks;
            ControlTick = controlTick;
            Charges = charges;
            TicksBetweenCasts = ticksBetweenCasts;
            Strikes = strikes;
            Finisher = finisher;
            Dash = dash;
            Shot = shot;
            Guard = guard;
            UnlockTick = unlockTick;
            WalkingBp = walkingBp;
            bool isInstant = !strikes.HasValue && !dash.HasValue && !shot.HasValue && guard?.Brace == null;
            if (!isInstant && LastEffectTick >= controlTick)
                throw new ArgumentException("Everything must be out before control returns.", nameof(controlTick));
        }

        /// <summary>From an accepted cast until its charge is back. Charges come back one after another, not side by side.</summary>
        public int CooldownTicks { get; }

        /// <summary>
        /// The first tick on which the hero may attack and cast again. 57 means locked on ticks 0 to 56. Until then it walks only
        /// as <see cref="WalkingBp"/> allows. 0 means instant: the hero is never locked and keeps walking.
        /// </summary>
        public int ControlTick { get; }

        /// <summary>How many casts can be saved up. 1 for an ordinary cooldown.</summary>
        public int Charges { get; }

        /// <summary>The next cast of this ability may come this many ticks after the last one, even with a charge left.</summary>
        public int TicksBetweenCasts { get; }

        public StrikeDef? Strikes { get; }

        /// <summary>A last strike with other numbers. Only after <see cref="Strikes"/>.</summary>
        public StrikeDef? Finisher { get; }

        public DashDef? Dash { get; }
        public ShotDef? Shot { get; }

        /// <summary>Opens on tick 0.</summary>
        public GuardDef? Guard { get; }

        /// <summary>
        /// The first tick of the match on which it can be cast. The only number here that does not count from the cast. 0 for the start.
        /// </summary>
        public int UnlockTick { get; }

        /// <summary>
        /// The fastest the hero may walk before <see cref="ControlTick"/>, as a share of its own speed. A slow that leaves it less still
        /// counts, but the two never add up (SPEC section 38: a cap). 0: the cast holds it. 10,000: it walks as always. It keeps looking
        /// along its aim (ruling R33).
        /// </summary>
        public int WalkingBp { get; }

        /// <summary>The last tick on which this does something. After it only recovery is left, and a stun has nothing to cancel.</summary>
        public int LastEffectTick => Math.Max(
            Math.Max(Strikes?.LastTick ?? 0, Finisher?.LastTick ?? 0),
            Math.Max(Math.Max(Dash?.LastTick ?? 0, Shot?.ReleaseTick ?? 0), Guard?.LastBraceTick ?? 0));

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(CooldownTicks);
            hasher.Add(ControlTick);
            hasher.Add(Charges);
            hasher.Add(TicksBetweenCasts);
            hasher.Add(Strikes.HasValue);
            Strikes?.WriteTo(hasher);
            hasher.Add(Finisher.HasValue);
            Finisher?.WriteTo(hasher);
            hasher.Add(Dash.HasValue);
            Dash?.WriteTo(hasher);
            hasher.Add(Shot.HasValue);
            Shot?.WriteTo(hasher);
            hasher.Add(Guard.HasValue);
            Guard?.WriteTo(hasher);
            hasher.Add(UnlockTick);
            hasher.Add(WalkingBp);
        }

        internal static void CheckStatus(HitStatus? status, string name)
        {
            if (!(status is HitStatus s)) return;
            if (s.Kind < StatusKind.Slow || s.Kind > StatusKind.Stun || s.AmountBp < 0 || s.AmountBp > DamageFormula.FullBp || s.Ticks <= 0)
                throw new ArgumentOutOfRangeException(name);
        }

        internal static void Write(StateHasher hasher, HitStatus? status)
        {
            hasher.Add(status.HasValue);
            if (!(status is HitStatus s)) return;
            hasher.Add((int)s.Kind);
            hasher.Add(s.AmountBp);
            hasher.Add(s.Ticks);
        }
    }

    /// <summary>One or more equal hits in a cone in front of the hero, each on everyone who is in it at that moment.</summary>
    public readonly struct StrikeDef
    {
        /// <summary>Ten times. More would be a mistake, and could overflow the damage formula.</summary>
        public const int MostCampBp = 100_000;

        public StrikeDef(int firstTick, int count, int everyTicks, int damage, int rangeMm, int halfAngleDegrees,
            HitStatus? status = null, int campBp = DamageFormula.FullBp)
        {
            if (firstTick < 0) throw new ArgumentOutOfRangeException(nameof(firstTick));
            if (count <= 0) throw new ArgumentOutOfRangeException(nameof(count));
            if (everyTicks < 0 || (count > 1 && everyTicks == 0)) throw new ArgumentOutOfRangeException(nameof(everyTicks));
            if (damage <= 0) throw new ArgumentOutOfRangeException(nameof(damage));
            if (rangeMm <= 0) throw new ArgumentOutOfRangeException(nameof(rangeMm));
            if (halfAngleDegrees < 1 || halfAngleDegrees > 180) throw new ArgumentOutOfRangeException(nameof(halfAngleDegrees));
            AbilityDef.CheckStatus(status, nameof(status));
            if (campBp <= 0 || campBp > MostCampBp) throw new ArgumentOutOfRangeException(nameof(campBp));
            FirstTick = firstTick;
            Count = count;
            EveryTicks = everyTicks;
            Damage = damage;
            RangeMm = rangeMm;
            HalfAngleDegrees = halfAngleDegrees;
            Status = status;
            CampBp = campBp;
        }

        public int FirstTick { get; }
        public int Count { get; }

        /// <summary>From one hit to the next. Not used when <see cref="Count"/> is 1.</summary>
        public int EveryTicks { get; }

        /// <summary>Of each hit.</summary>
        public int Damage { get; }

        /// <summary>Center to center.</summary>
        public int RangeMm { get; }

        /// <summary>To either side of the aim, as <see cref="Angles.WithinHalfAngle"/> takes it. An 80 degree cone has 40.</summary>
        public int HalfAngleDegrees { get; }

        /// <summary>What each hit also does to a hero who does not block it. Null for nothing. Units have no statuses.</summary>
        public HitStatus? Status { get; }

        /// <summary>The share of <see cref="Damage"/> that camps take (SPEC section 09, ruling R59). 14,000 is 1.4 times.</summary>
        public int CampBp { get; }

        internal int LastTick => FirstTick + (Count - 1) * EveryTicks;

        /// <summary>True when one of the hits lands on this tick of the cast.</summary>
        public bool LandsOn(int castTick) =>
            castTick >= FirstTick && castTick <= LastTick && (castTick == FirstTick || (castTick - FirstTick) % EveryTicks == 0);

        /// <summary>True when at least one of the hits lands on one of these ticks of the cast, both ends included.</summary>
        internal bool LandsWithin(int from, int to)
        {
            if (LastTick < from || FirstTick > to) return false;
            if (FirstTick >= from) return true;
            long next = FirstTick + ((long)from - FirstTick + EveryTicks - 1) / EveryTicks * EveryTicks; // the first one from there on
            return next <= to;
        }

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(FirstTick);
            hasher.Add(Count);
            hasher.Add(EveryTicks);
            hasher.Add(Damage);
            hasher.Add(RangeMm);
            hasher.Add(HalfAngleDegrees);
            AbilityDef.Write(hasher, Status);
            hasher.Add(CampBp);
        }
    }

    /// <summary>The hero moves along the aim at an even pace.</summary>
    public readonly struct DashDef
    {
        public DashDef(int firstTick, int ticks, int distanceMm, DashHitDef? hit = null, bool stopsAtBodies = false)
        {
            if (firstTick < 0) throw new ArgumentOutOfRangeException(nameof(firstTick));
            if (ticks <= 0) throw new ArgumentOutOfRangeException(nameof(ticks));
            if (distanceMm <= 0) throw new ArgumentOutOfRangeException(nameof(distanceMm));
            FirstTick = firstTick;
            Ticks = ticks;
            DistanceMm = distanceMm;
            Hit = hit;
            StopsAtBodies = stopsAtBodies;
        }

        public int FirstTick { get; }

        /// <summary>18 from tick 6 on means a step on each of the ticks 6 to 23, so the hero is there when tick 24 begins.</summary>
        public int Ticks { get; }

        /// <summary>The whole way.</summary>
        public int DistanceMm { get; }

        /// <summary>
        /// With it the dash ends at the first enemy hero it runs into, and this is what happens to him. Allies, minions and camps do not
        /// stop it. Null: it hurts nobody.
        /// </summary>
        public DashHitDef? Hit { get; }

        /// <summary>
        /// False for a dash: it goes through heroes, pushes nobody, and lands beside whoever stands at its end (ruling R69). True for a
        /// slide: it ends where it touches any living hero in front of it (ruling R70).
        /// </summary>
        public bool StopsAtBodies { get; }

        internal int LastTick => FirstTick + Ticks - 1;

        /// <summary>True when there is a step on this tick of the cast.</summary>
        public bool MovesOn(int castTick) => castTick >= FirstTick && castTick <= LastTick;

        /// <summary>
        /// The step on this tick of the cast, zero when there is none. The steps add up to exactly the whole way,
        /// so nothing has to be remembered between them.
        /// </summary>
        public Vec2 StepOn(int castTick, Direction aim)
        {
            if (!MovesOn(castTick)) return default;
            int step = castTick - FirstTick;
            return aim.Offset(DistanceAfter(step + 1)) - aim.Offset(DistanceAfter(step));
        }

        private int DistanceAfter(int steps) => (int)((long)DistanceMm * steps / Ticks);

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(FirstTick);
            hasher.Add(Ticks);
            hasher.Add(DistanceMm);
            hasher.Add(Hit.HasValue);
            Hit?.WriteTo(hasher);
            hasher.Add(StopsAtBodies);
        }
    }

    /// <summary>What a dash does to the enemy hero who ends it. One hit, which a guard can block.</summary>
    public readonly struct DashHitDef
    {
        public DashHitDef(int damage, HitStatus? status = null)
        {
            if (damage <= 0) throw new ArgumentOutOfRangeException(nameof(damage));
            AbilityDef.CheckStatus(status, nameof(status));
            Damage = damage;
            Status = status;
        }

        public int Damage { get; }

        /// <summary>Null for nothing.</summary>
        public HitStatus? Status { get; }

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(Damage);
            AbilityDef.Write(hasher, Status);
        }
    }

    /// <summary>A shot that flies straight. In the air it is a <see cref="Projectile"/>.</summary>
    public readonly struct ShotDef
    {
        public ShotDef(int releaseTick, int damage, int widthMm, int rangeMm, int speedMmPerSec, bool pierces, int executeBelowBp)
        {
            if (releaseTick < 0) throw new ArgumentOutOfRangeException(nameof(releaseTick));
            if (damage <= 0) throw new ArgumentOutOfRangeException(nameof(damage));
            if (widthMm <= 0) throw new ArgumentOutOfRangeException(nameof(widthMm));
            if (rangeMm <= 0) throw new ArgumentOutOfRangeException(nameof(rangeMm));
            if (speedMmPerSec <= 0) throw new ArgumentOutOfRangeException(nameof(speedMmPerSec));
            if (executeBelowBp < 0 || executeBelowBp > DamageFormula.FullBp) throw new ArgumentOutOfRangeException(nameof(executeBelowBp));
            ReleaseTick = releaseTick;
            Damage = damage;
            WidthMm = widthMm;
            RangeMm = rangeMm;
            SpeedMmPerSec = speedMmPerSec;
            Pierces = pierces;
            ExecuteBelowBp = executeBelowBp;
        }

        public int ReleaseTick { get; }
        public int Damage { get; }

        /// <summary>The full width. It touches a hero when the centers are half of this plus the hero's radius apart.</summary>
        public int WidthMm { get; }

        /// <summary>How far its center flies.</summary>
        public int RangeMm { get; }

        public int SpeedMmPerSec { get; }

        /// <summary>False: it ends at the first hero it may hit. True: it flies on and hits each of them once.</summary>
        public bool Pierces { get; }

        /// <summary>See <see cref="PendingHit.ExecuteBelowBp"/>. 0 for none.</summary>
        public int ExecuteBelowBp { get; }

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(ReleaseTick);
            hasher.Add(Damage);
            hasher.Add(WidthMm);
            hasher.Add(RangeMm);
            hasher.Add(SpeedMmPerSec);
            hasher.Add(Pierces);
            hasher.Add(ExecuteBelowBp);
        }
    }

    /// <summary>
    /// A short time in which one hit from the front is blocked. It can give bonus damage for that, and it can go on as a <see cref="BraceDef"/>.
    /// </summary>
    public readonly struct GuardDef
    {
        /// <summary>Without the numbers of the bonus there is none.</summary>
        public GuardDef(int windowTicks, int halfAngleDegrees, int damagePerStep = 1, int bonusBpPerStep = 0, int maxBonusBp = 0, int buffTicks = 1,
            BraceDef? brace = null)
        {
            if (windowTicks <= 0) throw new ArgumentOutOfRangeException(nameof(windowTicks));
            if (halfAngleDegrees < 1 || halfAngleDegrees > 180) throw new ArgumentOutOfRangeException(nameof(halfAngleDegrees));
            if (damagePerStep <= 0) throw new ArgumentOutOfRangeException(nameof(damagePerStep));
            if (bonusBpPerStep < 0) throw new ArgumentOutOfRangeException(nameof(bonusBpPerStep));
            if (maxBonusBp < 0) throw new ArgumentOutOfRangeException(nameof(maxBonusBp));
            if (buffTicks <= 0) throw new ArgumentOutOfRangeException(nameof(buffTicks));
            WindowTicks = windowTicks;
            HalfAngleDegrees = halfAngleDegrees;
            DamagePerStep = damagePerStep;
            BonusBpPerStep = bonusBpPerStep;
            MaxBonusBp = maxBonusBp;
            BuffTicks = buffTicks;
            Brace = brace;
        }

        /// <summary>6 on tick 100 blocks on ticks 100 to 105.</summary>
        public int WindowTicks { get; }

        /// <summary>To either side of the aim, edge included.</summary>
        public int HalfAngleDegrees { get; }

        /// <summary>Each time this much damage was blocked in full gives one step of bonus.</summary>
        public int DamagePerStep { get; }

        public int BonusBpPerStep { get; }
        public int MaxBonusBp { get; }

        /// <summary>How long the bonus lasts, counted from the tick of the block.</summary>
        public int BuffTicks { get; }

        /// <summary>
        /// What follows on the window, whether something was blocked or not. It belongs to the cast, so the ability holds its hero at least as
        /// long, and a stun ends it. After a block the hero may act at once, and then it is over (ruling R72). Null for none.
        /// </summary>
        public BraceDef? Brace { get; }

        internal int LastBraceTick => Brace is BraceDef brace ? WindowTicks + brace.Ticks - 1 : 0;

        /// <summary>True when the brace is up on this tick of the cast.</summary>
        public bool BracesOn(int castTick) => Brace.HasValue && castTick >= WindowTicks && castTick <= LastBraceTick;

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(WindowTicks);
            hasher.Add(HalfAngleDegrees);
            hasher.Add(DamagePerStep);
            hasher.Add(BonusBpPerStep);
            hasher.Add(MaxBonusBp);
            hasher.Add(BuffTicks);
            hasher.Add(Brace.HasValue);
            Brace?.WriteTo(hasher);
        }
    }

    /// <summary>Less damage from the front for a while. The front is that of the guard before it: the same aim and angle.</summary>
    public readonly struct BraceDef
    {
        public BraceDef(int ticks, int takenBp)
        {
            if (ticks <= 0) throw new ArgumentOutOfRangeException(nameof(ticks));
            if (takenBp < 0 || takenBp > DamageFormula.FullBp) throw new ArgumentOutOfRangeException(nameof(takenBp));
            Ticks = ticks;
            TakenBp = takenBp;
        }

        /// <summary>24 after a window of 6 means the ticks 6 to 29 of the cast.</summary>
        public int Ticks { get; }

        /// <summary>The share of the damage that comes through: 6,500 is 35% less.</summary>
        public int TakenBp { get; }

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(Ticks);
            hasher.Add(TakenBp);
        }
    }
}
