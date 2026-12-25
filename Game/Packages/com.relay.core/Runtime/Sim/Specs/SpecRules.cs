using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>A hero as far as specs care.</summary>
    public readonly struct SpecHero
    {
        /// <param name="sheet">With everything of <see cref="SpecRules.AddStats"/> in it.</param>
        public SpecHero(int heroId, HeroSpec spec, StatSheet sheet, SpecMemory memory)
        {
            if (!EntityIds.IsHero(heroId)) throw new ArgumentOutOfRangeException(nameof(heroId));
            HeroId = heroId;
            Spec = spec;
            Sheet = sheet ?? throw new ArgumentNullException(nameof(sheet));
            Memory = memory ?? throw new ArgumentNullException(nameof(memory));
        }

        public int HeroId { get; }
        public HeroSpec Spec { get; }
        public StatSheet Sheet { get; }
        public SpecMemory Memory { get; }

        internal int Seat => HeroId - EntityIds.FirstHero;
        internal bool Is(SpecId spec) => Spec.Spec == spec;
        internal bool Has(UpgradeId upgrade) => Spec.Upgrade == upgrade;
    }

    /// <summary>One hero's hit on another, as <see cref="HeroHit"/> has it, and what only specs want to know.</summary>
    public readonly struct SpecHit
    {
        /// <param name="amount">Which part of which ability it is. 0 for a basic. One cast never lands two parts on one tick.</param>
        /// <param name="distanceSquared">Between the two: for an arrow or bolt when it left, for a blow when it lands.</param>
        /// <param name="targetHealth">Before the first hit of the tick, or it would matter who hits first.</param>
        /// <param name="beforeDefence">All of the damage before armor, for the part of it that comes again.</param>
        /// <param name="isSecond">The second arrow or lance. It never sets off another one.</param>
        public SpecHit(HeroHit hit, AmountId amount, long distanceSquared, int targetHealth, int beforeDefence = 0, bool isSecond = false)
        {
            if (hit.Way == HitWay.Basic != (amount == 0) && hit.Way != HitWay.Passive) throw new ArgumentException("A basic has no amount, an ability has one.", nameof(amount));
            if (distanceSquared < 0) throw new ArgumentOutOfRangeException(nameof(distanceSquared));
            if (targetHealth < 0) throw new ArgumentOutOfRangeException(nameof(targetHealth));
            if (beforeDefence < 0) throw new ArgumentOutOfRangeException(nameof(beforeDefence));
            Hit = hit;
            Amount = amount;
            DistanceSquared = distanceSquared;
            TargetHealth = targetHealth;
            BeforeDefence = beforeDefence;
            IsSecond = isSecond;
        }

        public HeroHit Hit { get; }
        public AmountId Amount { get; }
        public long DistanceSquared { get; }
        public int TargetHealth { get; }
        public int BeforeDefence { get; }
        public bool IsSecond { get; }

        internal int Tick => Hit.Tick;
        internal bool IsBasic => Hit.Way == HitWay.Basic;
    }

    /// <summary>What a spec changes on a hit before its damage is worked out. Everything is to be <b>added</b> to what others bring (STATS.md).</summary>
    public readonly struct SpecChange
    {
        internal SpecChange(int attackerBp, int critBp, int penetrationBp, int throughGuardBp) =>
            (AttackerBp, CritBp, ArmorPenetrationBp, ThroughGuardBp) = (attackerBp, critBp, penetrationBp, throughGuardBp);

        /// <summary>To add to everything the attacker multiplies with. Often below zero.</summary>
        public int AttackerBp { get; }

        /// <summary>
        /// This ability is a crit and does exactly so much, whatever his items make of a crit. 0 for no crit. It has nothing to do with the
        /// <see cref="CritDice"/>: he has earned it.
        /// </summary>
        public int CritBp { get; }

        /// <summary>The bonus for a block (R117) does not multiply this hit. With both, one button would kill a healthy hero.</summary>
        public bool IgnoresBlockBonus => CritBp > 0;

        /// <summary>To add to the armor penetration of his sheet.</summary>
        public int ArmorPenetrationBp { get; }

        /// <summary>The share of the damage that comes through a guard. The guard takes the rest and is spent as always. 0 for nothing.</summary>
        public int ThroughGuardBp { get; }
    }

    /// <summary>What a hit leaves behind. Stacks are already in the memory of whoever has them.</summary>
    public readonly struct SpecAftermath
    {
        internal SpecAftermath(int stingDamage, int leapSoonerTicks, int othersSoonerTicks, int slowBp, int slowTicks, bool healsWarrior, bool isBurst)
        {
            StingDamage = stingDamage;
            LeapSoonerTicks = leapSoonerTicks;
            OthersSoonerTicks = othersSoonerTicks;
            SlowBp = slowBp;
            SlowTicks = slowTicks;
            HealsWarrior = healsWarrior;
            IsBurst = isBurst;
        }

        /// <summary>
        /// Magic, before defence, back at the attacker, with <see cref="HitWay.Passive"/>, after all hits of the tick and added up with all other
        /// stings: <see cref="PassiveRules.WithoutKilling"/>.
        /// </summary>
        public int StingDamage { get; }

        /// <summary>The cooldown of the attacker's E that runs is so much shorter.</summary>
        public int LeapSoonerTicks { get; }

        /// <summary>The same for all his buttons but the one that hit.</summary>
        public int OthersSoonerTicks { get; }

        /// <summary>On the target.</summary>
        public int SlowBp { get; }

        public int SlowTicks { get; }

        /// <summary>The Sweep of a Warrior with full Rage: ask <see cref="SpecRules.SweepHeal"/> with the health it really took.</summary>
        public bool HealsWarrior { get; }

        /// <summary>
        /// The third bolt: it bursts at one of the heroes it hit on this tick, <see cref="SpecTable.ChargeBurst"/> within
        /// <see cref="SpecTable.ChargeBurstMm"/>. When there are several, <see cref="PassiveRules.MayAnswer"/> says at which.
        /// </summary>
        public bool IsBurst { get; }
    }

    /// <summary>What a part in a kill gives. Hunter's head is not in here: <see cref="SpecRules.EndTick"/>.</summary>
    public readonly struct SpecTakedown
    {
        internal SpecTakedown(bool resetsQ, bool resetsE) => (ResetsQ, ResetsE) = (resetsQ, resetsE);

        public bool ResetsQ { get; }
        public bool ResetsE { get; }
    }

    /// <summary>An enemy whom a shout may reach.</summary>
    public readonly struct ShoutTarget
    {
        /// <param name="canBeHeld">False for the dead and for whoever is immune after his return.</param>
        public ShoutTarget(SpecHero hero, Vec2 place, bool canBeHeld)
        {
            Hero = hero;
            Place = place;
            CanBeHeld = canBeHeld;
        }

        public SpecHero Hero { get; }
        public Vec2 Place { get; }
        public bool CanBeHeld { get; }
    }

    /// <summary>What a shout did.</summary>
    public readonly struct ShoutOutcome
    {
        internal ShoutOutcome(IReadOnlyList<int> taunted, int shield, int shieldTicks) => (Taunted, Shield, ShieldTicks) = (taunted, shield, shieldTicks);

        /// <summary>Lowest number first. Their cast and dash end as with a stun, and their recall.</summary>
        public IReadOnlyList<int> Taunted { get; }

        /// <summary>For Braum himself, 0 for none.</summary>
        public int Shield { get; }

        public int ShieldTicks { get; }
    }

    /// <summary>
    /// What the specs of TREES.md do in a fight. The match asks at named moments and does what it is told: nothing here reads or changes a hero.
    /// <para><b>The order within a tick cannot matter.</b> A hit is first asked for (<see cref="Before"/>, which changes nothing) and noted when it is done
    /// (<see cref="After"/>), and what it sets off counts from the next tick on.</para>
    /// <para>Only heroes fill anything. What a spec does to every hit, on whomever, is in <see cref="AttackerBp"/>.</para>
    /// </summary>
    public static class SpecRules
    {
        // ---- the sheet and the buttons -----------------------------------------------------------------------------------------------

        /// <summary>
        /// Everything specs add to the sheet of this hero on this tick: his own, and what the specs of others did to him. Make the sheet anew when a tick
        /// begins on which one of these may have changed: a hit before it, or an end by time.
        /// </summary>
        public static void AddStats(HeroSpec spec, SpecMemory memory, int now, List<StatStack> to)
        {
            if (memory == null) throw new ArgumentNullException(nameof(memory));
            if (to == null) throw new ArgumentNullException(nameof(to));
            if (spec.Spec != SpecId.None) to.Add(new StatStack(SpecTable.Of(spec.Spec).Stats));
            if (spec.Spec == SpecId.IronBody) Add(SpecTable.IronLayer, memory.Layers.CountBefore(now));
            if (spec.Spec == SpecId.Warrior) Add(SpecTable.RageStack, memory.Rage.CountBefore(now));
            if (spec.Spec == SpecId.Hunter)
            {
                Add(SpecTable.HuntHead, memory.Hunt.Heads);
                Add(SpecTable.HuntFinished, memory.Hunt.Finished);
            }
            Add(SpecTable.Pierced, memory.PiercedStacks.CountBefore(now));
            Add(SpecTable.Blessing, memory.Blessings.CountBefore(now));

            void Add(StatSource source, int count)
            {
                if (count > 0) to.Add(new StatStack(source, count));
            }
        }

        /// <summary>The same for a screen, which knows only what everybody can see of him. What the specs of others did to him is not in it.</summary>
        /// <param name="shown"><see cref="HeroState.ShownStacks"/>.</param>
        public static void AddShownStats(HeroSpec spec, int shown, int heads, int huntsFinished, List<StatStack> to)
        {
            if (to == null) throw new ArgumentNullException(nameof(to));
            if (spec.Spec == SpecId.None) return;
            to.Add(new StatStack(SpecTable.Of(spec.Spec).Stats));
            if (shown > 0 && spec.Spec == SpecId.IronBody) to.Add(new StatStack(SpecTable.IronLayer, shown));
            if (shown > 0 && spec.Spec == SpecId.Warrior) to.Add(new StatStack(SpecTable.RageStack, shown));
            if (heads > 0) to.Add(new StatStack(SpecTable.HuntHead, heads));
            if (huntsFinished > 0) to.Add(new StatStack(SpecTable.HuntFinished, huntsFinished));
        }

        /// <summary>For the shop: whoever plays against this one may want to cut healing.</summary>
        public static bool Heals(SpecId spec) => spec == SpecId.Warrior || spec == SpecId.Healer;

        /// <summary>
        /// A number that is another one whenever <see cref="AddStats"/> adds something else, so that a sheet is made anew only then.
        /// </summary>
        internal static int StackKey(HeroSpec spec, SpecMemory memory, int now)
        {
            int own = spec.Spec == SpecId.IronBody ? memory.Layers.CountBefore(now) : spec.Spec == SpecId.Warrior ? memory.Rage.CountBefore(now)
                : spec.Spec == SpecId.Hunter ? 4 * memory.Hunt.Finished + memory.Hunt.Heads : 0;
            return ((own * 8 + memory.PiercedStacks.CountBefore(now)) * 8 + memory.Blessings.CountBefore(now)) * 1_000 + (int)spec.Spec;
        }

        /// <summary>How far the basic of this hero reaches.</summary>
        public static int ReachMm(HeroStats hero, HeroSpec spec) =>
            hero.RangeMm + (spec.Spec == SpecId.Hunter ? SpecTable.HunterReachMm : spec.Spec == SpecId.Longbow ? SpecTable.LongbowReachMm : 0);

        /// <summary>The windup of a basic before attack speed.</summary>
        public static int WindupTicks(HeroStats hero, HeroSpec spec) => spec.Spec == SpecId.Longbow ? SpecTable.LongbowWindupTicks : hero.WindupTicks;

        /// <summary>
        /// What an ability of this hero does, heals or shields before defence, in place of <see cref="StatSheet.AmountOf"/>. 0 when the spec has taken it
        /// away.
        /// </summary>
        /// <param name="onHero">Minions, camps and structures get the Hundred Fists of the plain hero in both specs of Jinwoo. Otherwise the one that clears
        /// camps faster wins, whatever happens in fights.</param>
        public static int AmountOf(HeroSpec spec, StatSheet sheet, AmountId id, bool onHero = true)
        {
            if (sheet == null) throw new ArgumentNullException(nameof(sheet));
            var ability = sheet.Hero.Ability(id);
            if (spec.Spec == SpecId.None) return sheet.AmountOf(ability);
            if (spec.Spec == SpecId.Battlemage && ability.Hit == null) return 0;
            bool isPlain = !onHero && (id == AmountId.Jab || id == AmountId.Cross);
            if (!isPlain) foreach (var changed in SpecTable.Of(spec.Spec).Amounts) if (changed.Id == id) ability = changed;
            int amount = sheet.AmountOf(ability);
            // The second share is rounded down by itself. It is the only button that has two.
            if (spec.Spec == SpecId.IronBody && id == AmountId.Cross)
                amount += Share(sheet.FromItems(StatKind.Armor) + sheet.FromItems(StatKind.MagicResist), SpecTable.IronCrossOfResistBp);
            return amount;
        }

        // ---- a hit -------------------------------------------------------------------------------------------------------------------

        /// <summary>
        /// What the spec adds to what the attacker multiplies with, on <b>anything</b>: minions, camps and gates too. For a hit on a hero it is already in
        /// <see cref="Before"/>.
        /// </summary>
        public static int AttackerBp(HeroSpec spec, HitWay way, long distanceSquared, bool onHero)
        {
            if (way == HitWay.Passive) return 0;
            switch (spec.Spec)
            {
                case SpecId.Vanguard: return onHero ? SpecTable.VanguardDamageBp : 0;
                case SpecId.Flood: return SpecTable.FloodDamageBp;
                case SpecId.Longbow when way == HitWay.Basic: return SpecTable.LongbowArrowBp + (IsWithin(distanceSquared, SpecTable.LongbowNearMm) ? SpecTable.LongbowNearBp : 0);
                default: return 0;
            }
        }

        /// <summary>Before the damage of a hero's hit on a hero is worked out. Changes nothing.</summary>
        public static SpecChange Before(in SpecHit hit, in SpecHero attacker, in SpecHero target)
        {
            if (hit.Hit.Way == HitWay.Passive || hit.Hit.Kind == HitKind.True) return default;
            int bp = AttackerBp(attacker.Spec, hit.Hit.Way, hit.DistanceSquared, onHero: true), crit = 0, penetration = 0, through = 0;
            var memory = attacker.Memory;

            if (attacker.Is(SpecId.KillingBlow) && hit.Amount == AmountId.Cross && memory.ChainCastId == hit.Hit.CastId
                && memory.ChainJabs[target.Seat] >= SpecTable.ChainJabs) crit = SpecTable.ChainCritBp;
            if (attacker.Is(SpecId.Executioner))
            {
                int max = target.Sheet[StatKind.Health];
                long steps = Math.Max(0L, max - hit.TargetHealth) * 100 / ((long)max * SpecTable.BloodStepPercent);
                bp += (int)Math.Min(SpecTable.BloodMostBp, steps * SpecTable.BloodStepBp);
            }
            if (attacker.Has(UpgradeId.EagleEye) && hit.IsBasic && !IsCloser(hit.DistanceSquared, SpecTable.EagleEyeFromMm)) penetration = SpecTable.EagleEyePenetrationBp;
            if (attacker.Has(UpgradeId.Shieldsplitter) && hit.Amount == AmountId.Sweep) through = SpecTable.ShieldsplitterBp;
            return new SpecChange(bp, crit, penetration, through);
        }

        /// <summary>The hit has landed, whether health, a shield or his life went. Also when only a share of it came through a guard.</summary>
        public static SpecAftermath After(in SpecHit hit, in SpecHero attacker, in SpecHero target)
        {
            if (hit.Hit.Way == HitWay.Passive || hit.Hit.Kind == HitKind.True) return default;
            int now = hit.Tick, sting = 0, leapSooner = 0, othersSooner = 0, slowBp = 0, slowTicks = 0;
            SpecMemory his = attacker.Memory, theirs = target.Memory;
            bool heals = false, isBurst = false;

            switch (attacker.Spec.Spec)
            {
                case SpecId.IronBody:
                    if (hit.IsBasic || hit.Amount == AmountId.Jab || hit.Amount == AmountId.Cross) AddLayers(his, now, 1);
                    break;
                case SpecId.KillingBlow:
                    if (hit.Amount == AmountId.Jab) NoteJab(his, hit.Hit.CastId, target.Seat);
                    break;
                case SpecId.Warrior:
                    AddRage(his, now);
                    if (hit.IsBasic && attacker.Has(UpgradeId.Relentless)) leapSooner = SpecTable.RelentlessTicks;
                    heals = hit.Amount == AmountId.Sweep && his.Rage.CountBefore(now) >= SpecTable.RageMostStacks;
                    break;
                case SpecId.Hunter:
                    if (hit.IsBasic) leapSooner = SpecTable.HunterLeapSoonerTicks;
                    break;
                case SpecId.Longbow:
                    if (attacker.Has(UpgradeId.Nail) && (hit.Amount == AmountId.ThreadFirst || hit.Amount == AmountId.ThreadLater)) (slowBp, slowTicks) = (SpecTable.NailSlowBp, SpecTable.NailTicks);
                    break;
                case SpecId.Flood:
                    if (!hit.IsBasic) othersSooner = Undertow(his, attacker.Sheet.Hero.Ability(hit.Amount).Slot, hit.Hit.CastId);
                    break;
                case SpecId.Lance:
                    theirs.PiercedStacks.Add(now, 1, SpecTable.PiercedMostStacks, SpecTable.PiercedTicks);
                    NoteLance(his, hit);
                    break;
                case SpecId.Executioner:
                    if (hit.Amount != AmountId.VexLeap) break;
                    his.LeapHitTick[target.Seat] = now;
                    if (attacker.Has(UpgradeId.Bleed)) theirs.Bleed.Open(attacker.HeroId, now, Share(hit.BeforeDefence, SpecTable.BleedBp));
                    break;
                case SpecId.Battlemage:
                    if (hit.Amount == AmountId.MiraBolt) isBurst = NoteBolt(his, hit.Hit.CastId, now);
                    break;
            }

            if (target.Is(SpecId.Warrior)) AddRage(theirs, now);
            if (target.Is(SpecId.Vanguard) && hit.IsBasic) sting = SpecTable.StingDamage + Share(target.Sheet[StatKind.Armor], SpecTable.StingOfArmorBp);
            return new SpecAftermath(sting, leapSooner, othersSooner, slowBp, slowTicks, heals, isBurst);
        }

        /// <summary>
        /// A guard stopped a hero's hit. If a share came through (<see cref="SpecChange.ThroughGuardBp"/>), ask <see cref="After"/> too.
        /// </summary>
        public static void Blocked(in SpecHit hit, in SpecHero attacker, in SpecHero blocker)
        {
            if (hit.Hit.Way == HitWay.Passive) return;
            if (blocker.Is(SpecId.IronBody)) AddLayers(blocker.Memory, hit.Tick, blocker.Has(UpgradeId.Reversal) ? SpecTable.IronMostLayers : 1);
            // The lance has touched him all the same.
            if (attacker.Is(SpecId.Lance)) NoteLance(attacker.Memory, hit);
        }

        /// <summary>
        /// What the Sweep of a Warrior with full Rage gives back for one target. Add up all targets, and heal him after all hits of the tick: before that, it would
        /// depend on the order whether he lives.
        /// </summary>
        /// <param name="lost">The health it really took.</param>
        /// <param name="isCut">He is under a healing cut (<see cref="PassiveMemory.IsHealingCut"/>).</param>
        public static int SweepHeal(int lost, StatSheet sheet, bool isCut) =>
            StatFormulas.Healing(Share(lost, SpecTable.RageSweepHealBp), sheet[StatKind.HealPower], isCut);

        /// <summary>
        /// Slows, stuns, roots, taunts and pushes do nothing to him now. Ask it before each of them. Layers that he gets on this tick do not help him yet, and those
        /// he had when it began still do.
        /// </summary>
        public static bool IsSteady(in SpecHero hero, int now) =>
            hero.Is(SpecId.IronBody) && hero.Has(UpgradeId.Mountain) && hero.Memory.Layers.CountBefore(now) >= SpecTable.IronMostLayers;

        // ---- Braum's shout -----------------------------------------------------------------------------------------------------------

        /// <summary>
        /// On tick <see cref="SpecTable.ShoutTick"/> of his W, if he has not lost it by then. No guard stops it: it is a voice, not a blow. Two who shout on one tick
        /// taunt each other.
        /// </summary>
        /// <param name="enemies">All of them, in any order.</param>
        public static ShoutOutcome Shout(int now, in SpecHero braum, Vec2 place, IReadOnlyList<ShoutTarget> enemies)
        {
            if (enemies == null) throw new ArgumentNullException(nameof(enemies));
            if (!braum.Is(SpecId.Vanguard)) return new ShoutOutcome(Array.Empty<int>(), 0, 0);
            int radius = braum.Has(UpgradeId.WarCry) ? SpecTable.WarCryRadiusMm : SpecTable.ShoutRadiusMm;
            var taunted = new List<int>();
            for (int i = 0; i < enemies.Count; i++)
            {
                var enemy = enemies[i];
                if (!enemy.CanBeHeld || !Ranges.InRange(place, enemy.Place, radius) || IsSteady(enemy.Hero, now)) continue;
                int ticks = StatFormulas.HeldTicks(SpecTable.TauntTicks, enemy.Hero.Sheet[StatKind.Tenacity]);
                if (ticks == 0) continue;
                enemy.Hero.Memory.TauntOnHim.Hear(braum.HeroId, now, ticks, (enemy.Place - place).LengthSquared);
                taunted.Add(enemy.Hero.HeroId);
            }
            taunted.Sort();
            if (taunted.Count == 0 || !braum.Has(UpgradeId.Unbreakable)) return new ShoutOutcome(taunted, 0, 0);
            int shield = Share(braum.Sheet[StatKind.Health], SpecTable.UnbreakableOfHealthBp * taunted.Count);
            return new ShoutOutcome(taunted, StatFormulas.Healing(shield, braum.Sheet[StatKind.HealPower], isCut: false), SpecTable.UnbreakableTicks);
        }

        // ---- buttons with a second part ----------------------------------------------------------------------------------------------

        /// <summary>Kite has pressed E. Hunter's next arrow is ready at once then.</summary>
        /// <returns>Whether it is.</returns>
        public static bool Leapt(in SpecHero hero, int now)
        {
            if (!hero.Is(SpecId.Hunter)) return false;
            if (hero.Has(UpgradeId.TwinArrow)) hero.Memory.LeapTick = now;
            return true;
        }

        /// <summary>
        /// An arrow leaves. True when a second one goes with it, for <see cref="SpecTable.TwinArrowBp"/> of its damage, as a basic of its own that a guard stops alone.
        /// It uses that up. The second one never crits.
        /// </summary>
        /// <param name="startTick">Of its windup: an arrow that was begun in time still has it.</param>
        public static bool TakesTwin(in SpecHero hero, int startTick)
        {
            long since = (long)startTick - hero.Memory.LeapTick;
            if (!hero.Has(UpgradeId.TwinArrow) || since < 0 || since >= SpecTable.TwinArrowTicks) return false;
            hero.Memory.LeapTick = SpecMemory.LongAgo;
            return true;
        }

        /// <summary>
        /// How much faster she runs because she goes towards an enemy whose head is missing.
        /// </summary>
        /// <param name="way">Where she walks.</param>
        /// <param name="seen">Living enemies whom her team <b>sees</b>, in any order. Anyone else in here would be betrayed.</param>
        public static int TrailSpeedBp(in SpecHero hero, Vec2 place, Direction way, IReadOnlyList<(int HeroId, Vec2 Place)> seen)
        {
            if (seen == null) throw new ArgumentNullException(nameof(seen));
            if (!hero.Has(UpgradeId.BloodTrail) || hero.Memory.Hunt.IsOver) return 0;
            for (int i = 0; i < seen.Count; i++)
                if (!hero.Memory.Hunt.Has(seen[i].HeroId) && Ranges.InRange(place, seen[i].Place, SpecTable.BloodTrailRangeMm)
                    && Angles.WithinHalfAngle(way, seen[i].Place - place, SpecTable.BloodTrailHalfAngleDegrees)) return SpecTable.BloodTrailSpeedBp;
            return 0;
        }

        /// <summary>Whether Sable may throw the second lance now. It costs no cooldown. Whoever throws it calls <see cref="ThrewSecondLance"/>.</summary>
        public static bool HasSecondLance(in SpecHero hero, int now)
        {
            long since = (long)now - hero.Memory.LanceTouch.Before(now);
            return hero.Has(UpgradeId.SecondLance) && since <= SpecTable.SecondLanceTicks;
        }

        public static void ThrewSecondLance(in SpecHero hero) => hero.Memory.LanceTouch = PassiveMemory.Moment.Never;

        /// <summary>
        /// A heal of Mira's abilities reached this hero, herself too. Healer's gives armor and magic resist from the next tick on. Several on one tick count one by one.
        /// </summary>
        public static void Healed(in SpecHero healer, SpecMemory healed, int now)
        {
            if (healed == null) throw new ArgumentNullException(nameof(healed));
            if (healer.Is(SpecId.Healer)) healed.Blessings.Add(now, 1, SpecTable.BlessingMostStacks, SpecTable.BlessingTicks);
        }

        /// <summary>
        /// Bleeding: once for each living hero on each tick. Physical, before defence, with <see cref="HitWay.Passive"/>, and no guard stops it. It may kill.
        /// </summary>
        public static (int Damage, int SourceId) Pulse(SpecMemory memory, int now)
        {
            if (memory == null) throw new ArgumentNullException(nameof(memory));
            return memory.Bleed.PulseAt(now);
        }

        // ---- kills -------------------------------------------------------------------------------------------------------------------

        /// <summary>He killed this enemy or helped, and lives. Ask after all hits of the tick. For several it is enough that one says yes.</summary>
        public static SpecTakedown Takedown(in SpecHero hero, int fallenId, int now)
        {
            if (!EntityIds.IsHero(fallenId)) throw new ArgumentOutOfRangeException(nameof(fallenId));
            bool isExecution = hero.Is(SpecId.Executioner) && (long)now - hero.Memory.LeapHitTick[fallenId - EntityIds.FirstHero] <= SpecTable.ExecutionTicks;
            return new SpecTakedown(hero.Has(UpgradeId.Next), isExecution);
        }

        /// <summary>
        /// Once for each hero at the end of a tick on which any hero fell: heads, and what his own death takes. Call it once, with all of the tick together.
        /// </summary>
        /// <param name="fallen">The enemies who fell with his part in it (<see cref="HuntState.HadPart"/>), in any order.</param>
        /// <param name="hasDied">He fell on this tick himself.</param>
        public static void EndTick(in SpecHero hero, IReadOnlyList<int> fallen, bool hasDied)
        {
            if (hero.Is(SpecId.Hunter)) hero.Memory.Hunt = hero.Memory.Hunt.After(fallen, hasDied);
            if (hasDied) hero.Memory.Fall();
        }

        // ------------------------------------------------------------------------------------------------------------------------------

        private static void AddLayers(SpecMemory memory, int now, int more) => memory.Layers.Add(now, more, SpecTable.IronMostLayers, SpecTable.IronTicks);

        private static void AddRage(SpecMemory memory, int now) => memory.Rage.Add(now, 1, SpecTable.RageMostStacks, SpecTable.RageTicks);

        private static void NoteJab(SpecMemory memory, int castId, int seat)
        {
            if (memory.ChainCastId != castId)
            {
                memory.ChainCastId = castId;
                Array.Clear(memory.ChainJabs, 0, memory.ChainJabs.Length);
            }
            memory.ChainJabs[seat]++;
        }

        private static int Undertow(SpecMemory memory, AbilitySlot slot, int castId)
        {
            int i = (int)slot;
            if (memory.UndertowCastId[i] != castId)
            {
                memory.UndertowCastId[i] = castId;
                memory.UndertowHeroes[i] = 0;
            }
            if (memory.UndertowHeroes[i] >= SpecTable.UndertowMostHeroes) return 0;
            memory.UndertowHeroes[i]++;
            return SpecTable.UndertowTicks;
        }

        private static void NoteLance(SpecMemory memory, in SpecHit hit)
        {
            if (hit.Amount == AmountId.SableQ && !hit.IsSecond) memory.LanceTouch = memory.LanceTouch.At(hit.Tick);
        }

        /// <summary>A bolt is one charge, however many it goes through, and bursts only on the tick on which it hits its first.</summary>
        private static bool NoteBolt(SpecMemory memory, int castId, int now)
        {
            if (memory.BoltCastId == castId) return memory.Bolts == SpecTable.ChargeBolts && memory.BoltTick == now;
            memory.BoltCastId = castId;
            memory.BoltTick = now;
            memory.Bolts = memory.Bolts % SpecTable.ChargeBolts + 1;
            return memory.Bolts == SpecTable.ChargeBolts;
        }

        private static bool IsWithin(long distanceSquared, int mm) => distanceSquared <= (long)mm * mm;

        private static bool IsCloser(long distanceSquared, int mm) => distanceSquared < (long)mm * mm;

        /// <summary>Rounded down.</summary>
        private static int Share(int amount, int shareBp) => (int)((long)amount * shareBp / StatTable.FullBp);
    }
}
