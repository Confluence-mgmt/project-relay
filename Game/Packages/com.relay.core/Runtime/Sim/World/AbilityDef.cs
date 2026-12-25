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
            int fromLevel = 1, int walkingBp = 0, NextBasicDef? nextBasic = null, WallDef? wall = null, LeapDef? leap = null, EchoDef? echo = null, AreaDef? area = null,
            BeaconDef? beacon = null, ResonanceDef? resonance = null)
        {
            if (cooldownTicks <= 0) throw new ArgumentOutOfRangeException(nameof(cooldownTicks));
            if (controlTick < 0) throw new ArgumentOutOfRangeException(nameof(controlTick));
            if (charges <= 0) throw new ArgumentOutOfRangeException(nameof(charges));
            if (ticksBetweenCasts < 0) throw new ArgumentOutOfRangeException(nameof(ticksBetweenCasts));
            if (fromLevel < 1 || fromLevel > StatTable.MostLevel) throw new ArgumentOutOfRangeException(nameof(fromLevel));
            if (walkingBp < 0 || walkingBp > DamageFormula.FullBp) throw new ArgumentOutOfRangeException(nameof(walkingBp));
            if (walkingBp > 0 && (controlTick == 0 || dash.HasValue))
                throw new ArgumentException("An instant cast never holds the hero, and a dash is already a way to move.", nameof(walkingBp));
            if (!strikes.HasValue && !dash.HasValue && !shot.HasValue && !guard.HasValue && !wall.HasValue && !echo.HasValue && !area.HasValue && !beacon.HasValue && !resonance.HasValue)
                throw new ArgumentException("An ability must do something.");
            if (finisher.HasValue && !(strikes?.LastTick < finisher.Value.FirstTick))
                throw new ArgumentException("A finisher comes after the other strikes.", nameof(finisher));
            if (dash is DashDef way && way.Hit.HasValue
                && (strikes?.LandsWithin(way.FirstTick, way.LastTick) == true || finisher?.LandsWithin(way.FirstTick, way.LastTick) == true))
                throw new ArgumentException("A dash that hits and a strike on the same tick could hit someone twice.", nameof(dash));

            if (leap.HasValue && !(dash is DashDef jump && !jump.Hit.HasValue && !jump.StopsAtBodies))
                throw new ArgumentException("A leap is a dash that goes through everyone.", nameof(leap));

            CooldownTicks = cooldownTicks;
            ControlTick = controlTick;
            Charges = charges;
            TicksBetweenCasts = ticksBetweenCasts;
            Strikes = strikes;
            Finisher = finisher;
            Dash = dash;
            Shot = shot;
            Guard = guard;
            FromLevel = fromLevel;
            WalkingBp = walkingBp;
            NextBasic = nextBasic;
            Wall = wall;
            Leap = leap;
            Echo = echo;
            Area = area;
            Beacon = beacon;
            Resonance = resonance;
            if (guard?.IsHeld == true && (controlTick != guard.Value.WindowTicks || strikes.HasValue || dash.HasValue || shot.HasValue || wall.HasValue || echo.HasValue || area.HasValue))
                throw new ArgumentException("A block that is held is a whole cast by itself, as long as its window.", nameof(guard));
            bool isInstant = !strikes.HasValue && !dash.HasValue && !shot.HasValue && !wall.HasValue && !echo.HasValue && !area.HasValue && !beacon.HasValue && !resonance.HasValue && guard?.IsHeld != true;
            if (!isInstant && LastEffectTick >= controlTick)
                throw new ArgumentException("Everything must be out before control returns.", nameof(controlTick));
        }

        /// <summary>The same with other parts, for a spec. What is null stays.</summary>
        internal AbilityDef With(int? cooldownTicks = null, int? controlTick = null, StrikeDef? strikes = null, StrikeDef? finisher = null, DashDef? dash = null, ShotDef? shot = null,
            GuardDef? guard = null, int? walkingBp = null, bool keepsNextBasic = true,
            LeapDef? leap = null, EchoDef? echo = null, AreaDef? area = null, BeaconDef? beacon = null, ResonanceDef? resonance = null) =>
            new AbilityDef(cooldownTicks ?? CooldownTicks, controlTick ?? ControlTick, Charges, TicksBetweenCasts, strikes ?? Strikes, finisher ?? Finisher, dash ?? Dash, shot ?? Shot,
                guard ?? Guard, FromLevel, walkingBp ?? WalkingBp, keepsNextBasic ? NextBasic : null, Wall, leap ?? Leap, echo ?? Echo, area ?? Area, beacon ?? Beacon, resonance ?? Resonance);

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
        /// The level from which on the hero has it (<see cref="HeroState.Level"/>). 1 for the start.
        /// </summary>
        public int FromLevel { get; }

        /// <summary>
        /// The fastest the hero may walk before <see cref="ControlTick"/>, as a share of its own speed. A slow that leaves it less still
        /// counts, but the two never add up (SPEC section 38: a cap). 0: the cast holds it. 10,000: it walks as always. It keeps looking
        /// along its aim (ruling R33).
        /// </summary>
        public int WalkingBp { get; }

        /// <summary>What the cast gives the hero's next basic attack, from the moment it is accepted. Null for nothing.</summary>
        public NextBasicDef? NextBasic { get; }

        public WallDef? Wall { get; }
        public AreaDef? Area { get; }

        /// <summary>Its <see cref="Dash"/> goes to a marked hero and not along the aim. Without one there is no cast. Null for every other dash.</summary>
        public LeapDef? Leap { get; }

        /// <summary>It repeats the last leap. Without one there is no cast.</summary>
        public EchoDef? Echo { get; }

        /// <summary>With it the same button has a second use as long as the beacon stands.</summary>
        public BeaconDef? Beacon { get; }

        public ResonanceDef? Resonance { get; }

        /// <summary>The last tick on which this does something. After it only recovery is left, and a stun has nothing to cancel.</summary>
        public int LastEffectTick => Math.Max(
            Math.Max(Strikes?.LastTick ?? 0, Finisher?.LastTick ?? 0),
            Math.Max(Math.Max(Dash?.LastTick ?? 0, Shot?.ReleaseTick ?? 0), Math.Max(Math.Max(Guard?.LastCastTick ?? 0, Wall?.RiseTick ?? 0),
                Math.Max(Math.Max(Echo?.LandTick ?? 0, Area?.ReleaseTick ?? 0), Math.Max(Beacon?.RiseTick ?? 0, Resonance?.StartTick ?? 0)))));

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
            hasher.Add(FromLevel);
            hasher.Add(WalkingBp);
            hasher.Add(NextBasic.HasValue);
            NextBasic?.WriteTo(hasher);
            hasher.Add(Wall.HasValue);
            Wall?.WriteTo(hasher);
            hasher.Add(Leap.HasValue);
            Leap?.WriteTo(hasher);
            hasher.Add(Echo.HasValue);
            Echo?.WriteTo(hasher);
            hasher.Add(Area.HasValue);
            Area?.WriteTo(hasher);
            hasher.Add(Beacon.HasValue);
            Beacon?.WriteTo(hasher);
            hasher.Add(Resonance.HasValue);
            Resonance?.WriteTo(hasher);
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
            HitStatus? status = null, int campBp = DamageFormula.FullBp, AmountId amount = default, int markTicks = 0)
        {
            if (firstTick < 0) throw new ArgumentOutOfRangeException(nameof(firstTick));
            if (count <= 0) throw new ArgumentOutOfRangeException(nameof(count));
            if (everyTicks < 0 || (count > 1 && everyTicks == 0)) throw new ArgumentOutOfRangeException(nameof(everyTicks));
            if (damage <= 0) throw new ArgumentOutOfRangeException(nameof(damage));
            if (rangeMm <= 0) throw new ArgumentOutOfRangeException(nameof(rangeMm));
            if (halfAngleDegrees < 1 || halfAngleDegrees > 180) throw new ArgumentOutOfRangeException(nameof(halfAngleDegrees));
            AbilityDef.CheckStatus(status, nameof(status));
            if (campBp <= 0 || campBp > MostCampBp) throw new ArgumentOutOfRangeException(nameof(campBp));
            if (markTicks < 0) throw new ArgumentOutOfRangeException(nameof(markTicks));
            FirstTick = firstTick;
            Count = count;
            EveryTicks = everyTicks;
            Damage = damage;
            RangeMm = rangeMm;
            HalfAngleDegrees = halfAngleDegrees;
            Status = status;
            CampBp = campBp;
            Amount = amount;
            MarkTicks = markTicks;
        }

        /// <summary>The same at other moments and with another reach.</summary>
        internal StrikeDef With(int firstTick, int everyTicks, int rangeMm) => new StrikeDef(firstTick, Count, everyTicks, Damage, rangeMm, HalfAngleDegrees, Status, CampBp, Amount);

        public int FirstTick { get; }
        public int Count { get; }

        /// <summary>From one hit to the next. Not used when <see cref="Count"/> is 1.</summary>
        public int EveryTicks { get; }

        /// <summary>Of each hit, at level 1.</summary>
        public int Damage { get; }

        /// <summary>What it is called in the stats of the hero, where its kind and its growth are. The default for a hero without stats.</summary>
        public AmountId Amount { get; }

        /// <summary>Center to center.</summary>
        public int RangeMm { get; }

        /// <summary>To either side of the aim, as <see cref="Angles.WithinHalfAngle"/> takes it. An 80 degree cone has 40.</summary>
        public int HalfAngleDegrees { get; }

        /// <summary>What each hit also does to a hero who does not block it. Null for nothing. Units have no statuses.</summary>
        public HitStatus? Status { get; }

        /// <summary>The share of <see cref="Damage"/> that camps take (SPEC section 09, ruling R59). 14,000 is 1.4 times.</summary>
        public int CampBp { get; }

        /// <summary>Above 0: for so long it marks the first enemy hero who does not block it (<see cref="HeroMark"/>), one for each cast.</summary>
        public int MarkTicks { get; }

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
            hasher.Add((int)Amount);
            hasher.Add(MarkTicks);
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
        public DashHitDef(int damage, HitStatus? status = null, AmountId amount = default)
        {
            if (damage <= 0) throw new ArgumentOutOfRangeException(nameof(damage));
            AbilityDef.CheckStatus(status, nameof(status));
            Damage = damage;
            Status = status;
            Amount = amount;
        }

        public int Damage { get; }

        /// <summary>As <see cref="StrikeDef.Amount"/>.</summary>
        public AmountId Amount { get; }

        /// <summary>Null for nothing.</summary>
        public HitStatus? Status { get; }

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(Damage);
            AbilityDef.Write(hasher, Status);
            hasher.Add((int)Amount);
        }
    }

    /// <summary>A shot that flies straight. In the air it is a <see cref="Projectile"/>.</summary>
    public readonly struct ShotDef
    {
        /// <param name="laterDamage">Null for the same as the first. Only a piercing shot has later targets.</param>
        public ShotDef(int releaseTick, int damage, int widthMm, int rangeMm, int speedMmPerSec, bool pierces, int executeBelowBp,
            int? laterDamage = null, bool hitsMinionsAndCamps = false, int campBp = DamageFormula.FullBp, AmountId amount = default, AmountId laterAmount = default,
            int heal = 0, AmountId healAmount = default)
        {
            if (releaseTick < 0) throw new ArgumentOutOfRangeException(nameof(releaseTick));
            if (damage <= 0) throw new ArgumentOutOfRangeException(nameof(damage));
            if (widthMm <= 0) throw new ArgumentOutOfRangeException(nameof(widthMm));
            if (rangeMm <= 0) throw new ArgumentOutOfRangeException(nameof(rangeMm));
            if (speedMmPerSec <= 0) throw new ArgumentOutOfRangeException(nameof(speedMmPerSec));
            if (executeBelowBp < 0 || executeBelowBp > DamageFormula.FullBp) throw new ArgumentOutOfRangeException(nameof(executeBelowBp));
            if (laterDamage <= 0) throw new ArgumentOutOfRangeException(nameof(laterDamage));
            if (!pierces && (laterDamage ?? damage) != damage) throw new ArgumentException("It ends at its first target.", nameof(laterDamage));
            if (campBp <= 0 || campBp > StrikeDef.MostCampBp) throw new ArgumentOutOfRangeException(nameof(campBp));
            if (heal < 0) throw new ArgumentOutOfRangeException(nameof(heal));
            ReleaseTick = releaseTick;
            Damage = damage;
            WidthMm = widthMm;
            RangeMm = rangeMm;
            SpeedMmPerSec = speedMmPerSec;
            Pierces = pierces;
            ExecuteBelowBp = executeBelowBp;
            LaterDamage = laterDamage ?? damage;
            HitsMinionsAndCamps = hitsMinionsAndCamps;
            CampBp = campBp;
            Amount = amount;
            LaterAmount = laterAmount == default ? amount : laterAmount;
            Heal = heal;
            HealAmount = healAmount;
        }

        /// <summary>The same with another reach, or without its heal.</summary>
        internal ShotDef With(int rangeMm, bool heals = true) =>
            new ShotDef(ReleaseTick, Damage, WidthMm, rangeMm, SpeedMmPerSec, Pierces, ExecuteBelowBp, LaterDamage, HitsMinionsAndCamps, CampBp, Amount, LaterAmount, heals ? Heal : 0, HealAmount);

        public int ReleaseTick { get; }

        /// <summary>To the first target it touches, whether that one blocks it or not.</summary>
        public int Damage { get; }

        /// <summary>The full width. It touches someone when the centers are half of this plus his radius apart.</summary>
        public int WidthMm { get; }

        /// <summary>How far its center flies.</summary>
        public int RangeMm { get; }

        public int SpeedMmPerSec { get; }

        /// <summary>False: it ends at the first target it may hit. True: it flies on and hits each of them once.</summary>
        public bool Pierces { get; }

        /// <summary>See <see cref="PendingHit.ExecuteBelowBp"/>. 0 for none.</summary>
        public int ExecuteBelowBp { get; }

        /// <summary>To every target after the first. The same as <see cref="Damage"/> when it makes no difference.</summary>
        public int LaterDamage { get; }

        /// <summary>
        /// False: it is meant for heroes and passes through everyone else. True: hostile minions and camps are targets like heroes, so they
        /// also stop it if it does not pierce. No shot of an ability hits a structure (SPEC section 05).
        /// </summary>
        public bool HitsMinionsAndCamps { get; }

        /// <summary>As <see cref="StrikeDef.CampBp"/>.</summary>
        public int CampBp { get; }

        /// <summary>As <see cref="StrikeDef.Amount"/>, for the first target.</summary>
        public AmountId Amount { get; }

        /// <summary>For every target after the first.</summary>
        public AmountId LaterAmount { get; }

        /// <summary>For the first friend it touches, never for its owner. It passes him. 0 for none.</summary>
        public int Heal { get; }

        /// <summary>As <see cref="StrikeDef.Amount"/>.</summary>
        public AmountId HealAmount { get; }

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(ReleaseTick);
            hasher.Add(Damage);
            hasher.Add(WidthMm);
            hasher.Add(RangeMm);
            hasher.Add(SpeedMmPerSec);
            hasher.Add(Pierces);
            hasher.Add(ExecuteBelowBp);
            hasher.Add(LaterDamage);
            hasher.Add(HitsMinionsAndCamps);
            hasher.Add(CampBp);
            hasher.Add((int)Amount);
            hasher.Add((int)LaterAmount);
            hasher.Add(Heal);
            hasher.Add((int)HealAmount);
        }
    }

    /// <summary>
    /// A time in which hits from the front are blocked: one, or with <see cref="IsHeld"/> all of them, unless there is a <see cref="LaterTakenBp"/>. It can give
    /// bonus damage or speed for that.
    /// </summary>
    public readonly struct GuardDef
    {
        /// <summary>Without the numbers of the bonus there is none.</summary>
        public GuardDef(int windowTicks, int halfAngleDegrees, int damagePerStep = 1, int bonusBpPerStep = 0, int maxBonusBp = 0, int buffTicks = 1,
            HasteDef? haste = null, bool isHeld = false, int laterTakenBp = 0, bool freesFromSlows = false, ShieldDef? shield = null,
            int heal = 0, AmountId healAmount = default)
        {
            if (windowTicks <= 0) throw new ArgumentOutOfRangeException(nameof(windowTicks));
            if (halfAngleDegrees < 1 || halfAngleDegrees > 180) throw new ArgumentOutOfRangeException(nameof(halfAngleDegrees));
            if (damagePerStep <= 0) throw new ArgumentOutOfRangeException(nameof(damagePerStep));
            if (bonusBpPerStep < 0) throw new ArgumentOutOfRangeException(nameof(bonusBpPerStep));
            if (maxBonusBp < 0) throw new ArgumentOutOfRangeException(nameof(maxBonusBp));
            if (buffTicks <= 0) throw new ArgumentOutOfRangeException(nameof(buffTicks));
            if (laterTakenBp < 0 || laterTakenBp >= DamageFormula.FullBp) throw new ArgumentOutOfRangeException(nameof(laterTakenBp));
            if (laterTakenBp > 0 && !isHeld) throw new ArgumentException("Only a block that is held is still there for a second hit.", nameof(laterTakenBp));
            if (heal < 0) throw new ArgumentOutOfRangeException(nameof(heal));
            WindowTicks = windowTicks;
            HalfAngleDegrees = halfAngleDegrees;
            DamagePerStep = damagePerStep;
            BonusBpPerStep = bonusBpPerStep;
            MaxBonusBp = maxBonusBp;
            BuffTicks = buffTicks;
            Haste = haste;
            IsHeld = isHeld;
            LaterTakenBp = laterTakenBp;
            Shield = shield;
            FreesFromSlows = freesFromSlows;
            Heal = heal;
            HealAmount = healAmount;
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

        /// <summary>The speed it gives for blocking the hit of a hero. Like the bonus damage, nothing for minions and camps. Null for none.</summary>
        public HasteDef? Haste { get; }

        /// <summary>The shield it gives for the same. Null for none.</summary>
        public ShieldDef? Shield { get; }

        /// <summary>
        /// A boxer's block (ruling R101): it stops every hit from the front as long as it is up, and its bonus counts all of them together. The hero
        /// does nothing else meanwhile but walk, and his body and the block keep looking where he pressed. An attack order, another ability or the same button again ends it, and so does a stun.
        /// </summary>
        public bool IsHeld { get; }

        /// <summary>
        /// Above 0: a held block stops only its first hit. Of each later one from its front this share comes through, also of one that no guard stops:
        /// 5,000 is half. 0: it stops them all.
        /// </summary>
        public int LaterTakenBp { get; }

        /// <summary>Whoever blocks the hit of a hero with it loses every slow. Like the bonus, nothing for minions and camps.</summary>
        public bool FreesFromSlows { get; }

        /// <summary>For the hero himself when he blocks the hit of a hero. Like the bonus damage, nothing for minions and camps. 0 for none.</summary>
        public int Heal { get; }

        /// <summary>As <see cref="StrikeDef.Amount"/>.</summary>
        public AmountId HealAmount { get; }

        /// <summary>The last tick on which it holds its hero. 0 for one that is instant.</summary>
        internal int LastCastTick => IsHeld ? WindowTicks - 1 : 0;

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(WindowTicks);
            hasher.Add(HalfAngleDegrees);
            hasher.Add(DamagePerStep);
            hasher.Add(BonusBpPerStep);
            hasher.Add(MaxBonusBp);
            hasher.Add(BuffTicks);
            hasher.Add(Haste.HasValue);
            Haste?.WriteTo(hasher);
            hasher.Add(IsHeld);
            hasher.Add(LaterTakenBp);
            hasher.Add(FreesFromSlows);
            hasher.Add(Shield.HasValue);
            Shield?.WriteTo(hasher);
            hasher.Add(Heal);
            hasher.Add((int)HealAmount);
        }
    }

    /// <summary>A wall across the aim, where the hero points. On the map it is a <see cref="Rampart"/>.</summary>
    public readonly struct WallDef
    {
        /// <param name="damage">0 for a wall that hurts nobody.</param>
        public WallDef(int riseTick, int ticks, int lengthMm, int widthMm, int rangeMm, int damage = 0, int hurtsWithinMm = 0, AmountId amount = default)
        {
            if (riseTick < 1) throw new ArgumentOutOfRangeException(nameof(riseTick));
            if (ticks < 1) throw new ArgumentOutOfRangeException(nameof(ticks));
            if (lengthMm < 1 || lengthMm > MostMm) throw new ArgumentOutOfRangeException(nameof(lengthMm));
            if (widthMm < 1 || widthMm > MostMm) throw new ArgumentOutOfRangeException(nameof(widthMm));
            if (rangeMm < 1) throw new ArgumentOutOfRangeException(nameof(rangeMm));
            if (damage < 0) throw new ArgumentOutOfRangeException(nameof(damage));
            if (hurtsWithinMm < 0 || hurtsWithinMm > 0 != damage > 0) throw new ArgumentOutOfRangeException(nameof(hurtsWithinMm));
            RiseTick = riseTick;
            Ticks = ticks;
            LengthMm = lengthMm;
            WidthMm = widthMm;
            RangeMm = rangeMm;
            Damage = damage;
            HurtsWithinMm = hurtsWithinMm;
            Amount = amount;
        }

        public const int MostMm = 20_000;

        /// <summary>Until then it is a seam on the ground, for everyone who looks there.</summary>
        public int RiseTick { get; }

        /// <summary>75 after a rise on tick 17: it stops everything on the ticks 18 to 91 of the cast, and on 92 it is gone.</summary>
        public int Ticks { get; }

        public int LengthMm { get; }

        /// <summary>How thick it is.</summary>
        public int WidthMm { get; }

        /// <summary>From the hero to its middle.</summary>
        public int RangeMm { get; }

        /// <summary>To every enemy near it when it rises. No guard stops it.</summary>
        public int Damage { get; }

        /// <summary>From his middle to the line of the wall.</summary>
        public int HurtsWithinMm { get; }

        /// <summary>As <see cref="StrikeDef.Amount"/>.</summary>
        public AmountId Amount { get; }

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(RiseTick);
            hasher.Add(Ticks);
            hasher.Add(LengthMm);
            hasher.Add(WidthMm);
            hasher.Add(RangeMm);
            hasher.Add(Damage);
            hasher.Add(HurtsWithinMm);
            hasher.Add((int)Amount);
        }
    }

    /// <summary>More walking speed for a while.</summary>
    public readonly struct HasteDef
    {
        public HasteDef(int bonusBp, int ticks)
        {
            if (bonusBp <= 0 || bonusBp > DamageFormula.FullBp) throw new ArgumentOutOfRangeException(nameof(bonusBp));
            if (ticks <= 0) throw new ArgumentOutOfRangeException(nameof(ticks));
            BonusBp = bonusBp;
            Ticks = ticks;
        }

        /// <summary>2,500 is 25% more.</summary>
        public int BonusBp { get; }

        /// <summary>Counted from the tick that gave it. Everyone has moved by then, so 30 means 29 faster steps.</summary>
        public int Ticks { get; }

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(BonusBp);
            hasher.Add(Ticks);
        }
    }

    /// <summary>A shield for the hero himself, through <see cref="HeroEffects.GiveShield"/>.</summary>
    public readonly struct ShieldDef
    {
        public ShieldDef(int amount, int ticks, AmountId amountId = default)
        {
            if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
            if (ticks <= 0) throw new ArgumentOutOfRangeException(nameof(ticks));
            Amount = amount;
            Ticks = ticks;
            AmountId = amountId;
        }

        /// <summary>At level 1.</summary>
        public int Amount { get; }

        /// <summary>Counted from the tick that gave it.</summary>
        public int Ticks { get; }

        /// <summary>As <see cref="StrikeDef.Amount"/>.</summary>
        public AmountId AmountId { get; }

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(Amount);
            hasher.Add(Ticks);
            hasher.Add((int)AmountId);
        }
    }

    /// <summary>What a cast adds to the one basic attack that is released next.</summary>
    public readonly struct NextBasicDef
    {
        public NextBasicDef(int ticks, int moreRangeMm)
        {
            if (ticks <= 0) throw new ArgumentOutOfRangeException(nameof(ticks));
            if (moreRangeMm <= 0) throw new ArgumentOutOfRangeException(nameof(moreRangeMm));
            Ticks = ticks;
            MoreRangeMm = moreRangeMm;
        }

        /// <summary>68 means that the attack has to start on one of the ticks 0 to 67 of the cast.</summary>
        public int Ticks { get; }

        public int MoreRangeMm { get; }

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(Ticks);
            hasher.Add(MoreRangeMm);
        }
    }
}
