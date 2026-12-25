using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// One hero during a match. Who may write which field is in Stages.cs.
    /// Every field must also go into <see cref="WriteTo"/>. A test fails if one is forgotten.
    /// </summary>
    public sealed class HeroState
    {
        internal HeroState(int seat, HeroDef def)
        {
            EntityId = seat + 1;
            Seat = seat;
            Team = Crossroads.TeamOf(seat);
            Kit = Def = def;
            Hp = HighestMaxHp = MaxHp;
            Position = Crossroads.SpawnOf(seat);
            Facing = Crossroads.StartFacingOf(seat);
            Abilities = new AbilityState[AbilitySlots.Count];
            for (int slot = 0; slot < Abilities.Length; slot++)
            {
                AbilityDef? ability = def.Ability((AbilitySlot)slot);
                Abilities[slot] = new AbilityState(ability?.FromLevel <= 1 ? ability.Charges : 0, 0, 0);
            }
        }

        public int EntityId { get; }
        public int Seat { get; }
        public Team Team { get; }

        /// <summary>The plain hero, as he was when the match began.</summary>
        public HeroDef Kit { get; }

        /// <summary>What he plays with now: <see cref="Kit"/> with the numbers of his <see cref="Spec"/>.</summary>
        public HeroDef Def { get; private set; }

        /// <summary>Nothing before 2:15. Only <see cref="Take"/> changes it.</summary>
        public HeroSpec Spec { get; private set; }

        /// <summary>His stacks, his hunt and what the specs of others did to him. Only <see cref="SpecRules"/> writes in it.</summary>
        public SpecMemory Memory { get; private set; } = new SpecMemory();

        /// <summary>His stacks and waits, and what the items of others did to him. Only <see cref="PassiveRules"/> writes in it.</summary>
        public PassiveMemory Passives { get; private set; } = new PassiveMemory();

        /// <summary>Whether his next basic is a crit (ruling R123). Only a release writes it. No player may be told, not even himself.</summary>
        public CritDice Crits { get; set; }

        /// <summary>What his items do besides stats.</summary>
        public PassiveSet Owned
        {
            get
            {
                if (!ReferenceEquals(_sheetOwnedSlots, Bag.Slots)) (_sheetOwned, _sheetOwnedSlots) = (Bag.Passives, Bag.Slots);
                return _sheetOwned;
            }
        }

        private PassiveSet _sheetOwned;
        private IReadOnlyList<ItemId>? _sheetOwnedSlots;

        /// <summary>For <see cref="PassiveRules"/>. Null for a hero of a test without stats: he has no items, and nobody's item does anything to him.</summary>
        public ItemHero? ForItems => Sheet is StatSheet sheet ? new ItemHero(EntityId, Owned, sheet, Passives) : (ItemHero?)null;

        /// <summary>From here on he plays with this spec (docs/design/TREES.md). Nothing of an old cast may run any more. Cooldowns keep their share, and health changes by the usual rule.</summary>
        public void Take(HeroSpec spec, int now)
        {
            HeroDef old = Def;
            Def = SpecKits.Of(Kit, spec);
            Spec = spec;
            for (int slot = 0; slot < Abilities.Length; slot++)
            {
                if (!(old.Ability((AbilitySlot)slot) is AbilityDef before) || !(Def.Ability((AbilitySlot)slot) is AbilityDef after) || before.CooldownTicks == after.CooldownTicks) continue;
                Abilities[slot] = CooldownCarry.Carry(Abilities[slot], now, before.CooldownTicks, after.CooldownTicks);
            }
            _sheet = null;
            (Hp, HighestMaxHp) = StatFormulas.HealthAfterChange(Hp, HighestMaxHp, MaxHp);
        }

        /// <summary>For <see cref="SpecRules"/>. Null for a hero of a test without stats: he has no specs, and nobody's spec does anything to him.</summary>
        public SpecHero? ForSpecs => Sheet is StatSheet sheet ? new SpecHero(EntityId, Spec, sheet, Memory) : (SpecHero?)null;

        /// <summary>What his body shows of his stacks: the plates of Iron Body, the glow of a Warrior. 0 to 10, and 0 for everyone else.</summary>
        public int ShownStacks => Spec.Spec == SpecId.IronBody ? Memory.IronLayers(SheetTick) : Spec.Spec == SpecId.Warrior ? Memory.RageStacks(SheetTick) : 0;

        /// <summary>This button is ready at once.</summary>
        internal void Refill(AbilitySlot slot)
        {
            if (Def.Ability(slot) is AbilityDef ability && !Abilities[(int)slot].IsLocked) Abilities[(int)slot] = new AbilityState(ability.Charges, 0, Abilities[(int)slot].NextCastTick);
        }

        /// <summary>The cooldown that runs on this button is so much shorter.</summary>
        internal void Hasten(AbilitySlot slot, int ticks, int now)
        {
            AbilityState state = Abilities[(int)slot];
            if (state.NextChargeTick > now) Abilities[(int)slot] = new AbilityState(state.Charges, Math.Max(now + 1, state.NextChargeTick - ticks), state.NextCastTick);
        }

        /// <summary>From 0 to <see cref="MaxHp"/>. 0 means dead.</summary>
        public int Hp { get; set; }

        /// <summary>All of it, also from before his death. Only <see cref="Gain"/> changes it.</summary>
        public HeroLevel Experience { get; private set; }

        /// <summary>From 1 to <see cref="StatTable.MostLevel"/>.</summary>
        public int Level => Experience.Level;

        /// <summary>
        /// All his stats now, from his level, his items, his spec and the stacks of both. Null for a hero of a test without any (<see cref="HeroDef.Stats"/>). It follows from the rest
        /// of this state, and stays the same for a whole tick: what a hit sets off counts from the next one on.
        /// </summary>
        public StatSheet? Sheet
        {
            get
            {
                if (Kit.Stats == null) return null;
                if (_sheet?.Level == Level && ReferenceEquals(_sheetSlots, Bag.Slots)) return _sheet;
                var sources = new List<StatStack>();
                Bag.AddStats(sources);
                SpecRules.AddStats(Spec, Memory, SheetTick, sources);
                PassiveRules.AddStacks(SheetTick, Owned, Passives, sources);
                _sheetSlots = Bag.Slots;
                return _sheet = sources.Count == 0 ? Kit.Stats.At(Level) : new StatSheet(Kit.Stats, Level, sources);
            }
        }

        private StatSheet? _sheet;
        private IReadOnlyList<ItemId>? _sheetSlots; // each change of a bag makes new ones

        /// <summary>His items and what he has spent. Change it only through <see cref="Trade"/>, which keeps his health right.</summary>
        public HeroBag Bag { get; private set; } = new HeroBag();

        /// <summary>He buys, sells or takes back. More health heals by what is above the most he ever had in this life, less only cuts off.</summary>
        public ShopRefusal Trade(Func<HeroBag, ShopRefusal> what)
        {
            var refusal = what(Bag);
            if (refusal == ShopRefusal.None) (Hp, HighestMaxHp) = StatFormulas.HealthAfterChange(Hp, HighestMaxHp, MaxHp);
            return refusal;
        }

        /// <summary>For a client, which has the bag from the server.</summary>
        public void Carry(HeroBag bag) => Bag = bag;


        /// <summary>The tick that <see cref="Sheet"/> is for.</summary>
        public int SheetTick { get; private set; }

        /// <summary>A new tick begins. Stacks may have come or gone.</summary>
        internal void Refresh(int now)
        {
            var before = KeyAt(SheetTick);
            SheetTick = now;
            // Most of the time nothing has changed. The heads of a hunt change at the end of a tick, so they are asked for too.
            var key = KeyAt(now);
            if (key != _sheetKey || key != before) _sheet = null;
            _sheetKey = key;
        }

        private (int Spec, int Items) KeyAt(int tick) => (SpecRules.StackKey(Spec, Memory, tick), PassiveRules.StackKey(tick, Passives));

        private (int Spec, int Items) _sheetKey;

        public int MaxHp => Sheet?[StatKind.Health] ?? Def.MaxHp;

        /// <summary>The largest <see cref="MaxHp"/> since he came to life. Only what is above it heals him (docs/design/STATS.md, "When max health changes").</summary>
        public int HighestMaxHp { get; private set; }

        /// <summary>More experience, at the end of a tick. He may be dead: then he goes up too, and stays dead.</summary>
        /// <returns>How many levels he went up.</returns>
        public int Gain(int hundredths)
        {
            int before = Level;
            var (next, gained) = Experience.Add(hundredths);
            Experience = next;
            if (gained == 0) return 0;
            for (int slot = 0; slot < Abilities.Length; slot++)
                if (Def.Ability((AbilitySlot)slot) is AbilityDef ability && ability.FromLevel > before && ability.FromLevel <= Level) Abilities[slot] = new AbilityState(ability.Charges, 0, 0);
            (Hp, HighestMaxHp) = StatFormulas.HealthAfterChange(Hp, HighestMaxHp, MaxHp);
            return gained;
        }

        /// <summary>For tests, tools, and a client that only knows his level: as much experience as this level needs at least.</summary>
        public void RaiseTo(int level)
        {
            if (level > Level) Gain(100 * StatTable.ExperienceForLevel[LevelRules.Checked(level) - 1] - Experience.Hundredths);
        }

        /// <summary>He comes back to life, with everything.</summary>
        internal void Revive() => Hp = HighestMaxHp = MaxHp;

        /// <summary>His armor or magic resist. 0 against true damage.</summary>
        public int ResistTo(HitKind kind) => ResistOf(Sheet, kind);

        internal static int ResistOf(StatSheet? sheet, HitKind kind) => sheet == null || kind == HitKind.True ? 0 : sheet[kind == HitKind.Physical ? StatKind.Armor : StatKind.MagicResist];

        /// <summary>What his basic does before defence.</summary>
        public int BasicDamage => Sheet?.Basic ?? Def.Basic.Damage;

        /// <summary>From one basic to the next, in hundredths of a tick, as fast as he is now.</summary>
        public int BasicHundredths => Def.BasicHundredthsWith(Sheet);

        /// <summary>Of a basic that starts now. One that runs keeps its own (<see cref="AttackWindup.Ticks"/>).</summary>
        public int WindupTicks => Def.WindupTicksWith(Sheet);

        /// <summary>How fast he walks, without what helps or slows him at the moment (<see cref="HeroEffects.WalkingSpeed"/>).</summary>
        public int SpeedMmPerSec => Def.SpeedWith(Sheet);

        /// <summary>For a cooldown that begins now. One that runs stays as it is.</summary>
        public int CooldownTicksOf(AbilityDef ability) => HeroDef.CooldownTicksWith(ability, Sheet);

        /// <summary>What this part of a button does now, before defence, and which kind it is.</summary>
        /// <param name="first">At level 1. It counts for a hero without stats.</param>
        /// <param name="onHero">Some specs change what a button does to heroes, and not what it does to minions and camps.</param>
        public (int Damage, HitKind Kind) DamageOf(AmountId id, int first, bool onHero = true) => DamageOf(Sheet, id, first, Spec, onHero);

        /// <summary>What this part of a button heals now, with his power to heal. A healing cut is with the one who gets it (<see cref="Heals"/>).</summary>
        /// <param name="first">As in <see cref="DamageOf(AmountId, int)"/>.</param>
        public int HealOf(AmountId id, int first) => HealOf(Sheet, id, first);

        internal static int HealOf(StatSheet? sheet, AmountId id, int first) =>
            sheet == null || first == 0 ? first : StatFormulas.Healing(sheet.AmountOf(sheet.Hero.Ability(id)), sheet[StatKind.HealPower], isCut: false);

        internal static (int Damage, HitKind Kind) DamageOf(StatSheet? sheet, AmountId id, int first, HeroSpec spec = default, bool onHero = true)
        {
            if (sheet == null) return (first, HitKind.Physical);
            var amount = sheet.Hero.Ability(id);
            return (SpecRules.AmountOf(spec, sheet, id, onHero), amount.Hit!.Value);
        }

        /// <summary>
        /// False from the moment HP reaches 0, also for the rest of that tick (SPEC section 38):
        /// a dead hero takes no more hits, obeys no orders, does not move and starts nothing. Hits already released still land.
        /// </summary>
        public bool IsAlive => Hp > 0;

        /// <summary>Center, in whole millimetres.</summary>
        public Vec2 Position { get; set; }

        /// <summary>
        /// The part of the way walked that is not a whole millimetre yet, in thirtieths of a millimetre per axis
        /// (ruling R9). Between -29 and 29, and up to 45 where a wall leaves no room on the nearest millimetre. The exact place is Position * 30 + MoveRemainder.
        /// </summary>
        public Vec2 MoveRemainder { get; set; }

        /// <summary>Never the empty direction. With nothing new to look at, it keeps its last value.</summary>
        public Direction Facing { get; set; }

        public OrderKind Order { get; set; }

        /// <summary>The target of an <see cref="OrderKind.Attack"/>, otherwise <see cref="EntityIds.None"/>.</summary>
        public int OrderTargetId { get; set; }

        /// <summary>
        /// The one it was attacking until its team lost sight of it, otherwise <see cref="EntityIds.None"/>. Meanwhile the order is a
        /// <see cref="OrderKind.Move"/> to <see cref="TargetSeenAt"/>. If it is seen again before the hero gets there, and there was no other
        /// order, the attack goes on. No player may be told, because it says who is out there. Combat writes both.
        /// </summary>
        public int LostTargetId { get; set; }

        /// <summary>Where the target of the attack was last seen. Of no use without <see cref="OrderTargetId"/> or <see cref="LostTargetId"/>.</summary>
        public Vec2 TargetSeenAt { get; set; }

        /// <summary>
        /// Where to walk this tick, null to stand still. This is the only thing movement follows: a move order sets it once,
        /// an attack order sets it every tick while the target is out of range.
        /// </summary>
        public Vec2? MoveGoal { get; set; }

        // The way to MoveGoal around walls. MovementStage finds it and walks it. It is kept because a search is slow, and it
        // belongs to the state because a new search from halfway would not always give the same way.

        /// <summary>The turns still ahead. The last one is where the walk ends. Empty without a way.</summary>
        public Vec2[] Route { get; set; } = Array.Empty<Vec2>();

        /// <summary>The <see cref="MoveGoal"/> that <see cref="Route"/> leads to. Null when none was looked for.</summary>
        public Vec2? RouteGoal { get; set; }

        /// <summary>From here the first turn can be reached in a straight line. Anywhere else that must be checked again.</summary>
        public Vec2 RoutePlace { get; set; }

        /// <summary>The first tick on which it may search for another way. A chase waits longer.</summary>
        public int NextSearchTick { get; set; }

        /// <summary>What was left of the way at the last real progress on this order.</summary>
        public int WayLeftMm { get; set; }

        /// <summary>The tick of that progress.</summary>
        public int ProgressTick { get; set; }

        /// <summary>For when the hero has nowhere to go, or the map has changed.</summary>
        internal void ForgetRoute()
        {
            Route = Array.Empty<Vec2>();
            RouteGoal = null;
            RoutePlace = default;
            WayLeftMm = 0;
            ProgressTick = 0;
        }

        /// <summary>The basic attack that is winding up, null when there is none.</summary>
        public AttackWindup? Windup { get; set; }

        /// <summary>The first tick on which a new basic attack may start. Only a release moves it, to start plus period.</summary>
        public int AttackReadyTick { get; set; }

        /// <summary>The hundredths of a tick that his basics have left over. Only a release writes it, together with <see cref="AttackReadyTick"/>.</summary>
        public AttackPace Pace { get; set; }

        /// <summary>The cooldowns, by <see cref="AbilitySlot"/>. Always four.</summary>
        public AbilityState[] Abilities { get; private set; }

        /// <summary>The cast that runs, null when there is none. Never set together with <see cref="Windup"/>. Some let the hero walk.</summary>
        public ActiveCast? Cast { get; set; }

        /// <summary>
        /// The one cast that waits until it can start, null when there is none. It can still wait when <see cref="Cast"/> is over
        /// (ruling R20). Meanwhile no new <see cref="Windup"/> starts.
        /// </summary>
        public BufferedCast? BufferedCast { get; set; }

        /// <summary>F, pressed a few ticks ago at a Smith who did not kneel yet. When he does in time, it claims him (ruling R27).</summary>
        public ClaimPress? WaitingClaim { get; set; }

        /// <summary>The one that ends first comes first, so that is the order in which they break. Equal ends: the older one first.</summary>
        public Shield[] Shields { get; set; } = Array.Empty<Shield>();

        /// <summary>In the order they were applied. No rule may depend on that order.</summary>
        public Status[] Statuses { get; set; } = Array.Empty<Status>();

        /// <summary>Open for the next hit from the front, or for all while a block is held. Null when there is none.</summary>
        public GuardWindow? Guard { get; set; }

        /// <summary>He holds up a block (<see cref="GuardDef.IsHeld"/>). His <see cref="Facing"/> is its front. The cast says so, so a client knows it too.</summary>
        public bool IsBlocking => Cast is ActiveCast cast && Def.Ability(cast.Slot)?.Guard?.IsHeld == true;

        public DamageBuff? DamageBuff { get; set; }

        /// <summary>From a block with a <see cref="HasteDef"/>. Hits write it, and a new one takes the place of the old one.</summary>
        public SpeedBuff? SpeedBuff { get; set; }

        /// <summary>
        /// What the next basic attack has on top. The cast that gives it writes it, a release uses it up. It never runs out during a windup:
        /// an attack that has begun with it also ends with it. Ask <see cref="BasicRangeMm"/>, which knows.
        /// </summary>
        public NextBasicBuff? NextBasic { get; set; }

        /// <summary>Whom he has marked. Hits write it, and it is gone when its time is over or one of the two dies.</summary>
        public HeroMark? Mark { get; set; }

        /// <summary>His last leap, as long as it lasts or can still be repeated. Only the casting stage writes it.</summary>
        public LeapTrail? Trail { get; set; }

        /// <summary>
        /// When it began to recall, null when it does not. It stands still meanwhile. <see cref="RecallStage"/> alone writes it.
        /// </summary>
        public int? RecallStartTick { get; set; }

        /// <summary>
        /// The first tick on which an attack from brush no longer reveals this hero (ruling R14), as
        /// <see cref="SightMap.RevealEnd"/> gives it. 0 before the first.
        /// </summary>
        public int BrushRevealEndTick { get; set; }

        /// <summary>
        /// The first tick on which hits can hurt this hero again, after its return to life. Nothing hits it before, and its guard is
        /// not used up. Whoever ends that early sets it to the current tick.
        /// </summary>
        public int ImmuneEndTick { get; set; }

        /// <summary>
        /// What this hero's damage is multiplied by now, in basis points. Read it when a hit or shot is released.
        /// </summary>
        public int AttackerBp => DamageFormula.FullBp + (DamageBuff?.BonusBp ?? 0);

        /// <summary>How far the basic attack reaches that is winding up, or would start on this tick.</summary>
        public int BasicRangeMm(int tick) =>
            Def.Basic.RangeMm + (NextBasic is NextBasicBuff next && (Windup.HasValue || next.EndTick > tick) ? next.MoreRangeMm : 0);

        public bool Has(StatusKind kind)
        {
            foreach (var status in Statuses)
                if (status.Kind == kind) return true;
            return false;
        }

        /// <summary>By a stun or a taunt: no orders of his own, and no casts.</summary>
        public bool IsStunned => Has(StatusKind.Stun) || Has(StatusKind.Taunt);

        /// <summary>
        /// The share of its speed that a running cast leaves the hero (<see cref="AbilityDef.WalkingBp"/>). All of it without one, and 0 when
        /// the cast holds it.
        /// </summary>
        public int CastWalkingBp => Cast is ActiveCast cast ? Def.Ability(cast.Slot)?.WalkingBp ?? 0 : DamageFormula.FullBp;

        /// <summary>False while a root, a stun or a cast that allows no walking holds the hero. A move order is kept for later.</summary>
        public bool CanWalk => CastWalkingBp > 0 && !Has(StatusKind.Root) && !Has(StatusKind.Stun);

        /// <summary>
        /// Removes every shield, status, guard and buff whose EndTick has come. The loop calls it for every hero before
        /// anyone acts, so the rest of the tick never compares ticks: what is there counts.
        /// </summary>
        public void Expire(int tick)
        {
            if (Shields.Length > 0) Shields = Array.FindAll(Shields, s => s.EndTick > tick);
            if (Statuses.Length > 0) Statuses = Array.FindAll(Statuses, s => s.EndTick > tick);
            if (Guard?.EndTick <= tick) Guard = null;
            if (DamageBuff?.EndTick <= tick) DamageBuff = null;
            if (SpeedBuff?.EndTick <= tick) SpeedBuff = null;
            if (NextBasic?.EndTick <= tick && !Windup.HasValue) NextBasic = null;
            if (Mark?.EndTick <= tick) Mark = null;
            if (Trail?.EndTick <= tick) Trail = null;
        }

        /// <summary>A full copy. The definition is shared, because it never changes.</summary>
        internal HeroState Clone()
        {
            var clone = (HeroState)MemberwiseClone();
            clone.Abilities = (AbilityState[])Abilities.Clone();
            clone.Route = (Vec2[])Route.Clone();
            clone.Shields = (Shield[])Shields.Clone();
            clone.Statuses = (Status[])Statuses.Clone();
            clone.Bag = Bag.Clone();
            clone.Memory = Memory.Clone();
            clone.Passives = Passives.Clone();
            (clone._sheet, clone._sheetSlots, clone._sheetOwnedSlots) = (null, null, null);
            return clone;
        }

        /// <summary>Field order is fixed. An optional field is a bool, then the value if there is one.</summary>
        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(EntityId);
            hasher.Add(Seat);
            hasher.Add((int)Team);
            Kit.WriteTo(hasher);
            hasher.Add((int)Spec.Spec);
            hasher.Add((int)Spec.Upgrade);
            Memory.WriteTo(hasher);
            Passives.WriteTo(hasher);
            Crits.WriteTo(hasher);
            hasher.Add(SheetTick);
            hasher.Add(Hp);
            Experience.WriteTo(hasher);
            hasher.Add(HighestMaxHp);
            Bag.WriteTo(hasher);
            Add(hasher, Position);
            Add(hasher, MoveRemainder);
            hasher.Add(Facing.X);
            hasher.Add(Facing.Y);
            hasher.Add((int)Order);
            hasher.Add(OrderTargetId);
            hasher.Add(LostTargetId);
            Add(hasher, TargetSeenAt);
            hasher.Add(MoveGoal.HasValue);
            if (MoveGoal.HasValue) Add(hasher, MoveGoal.Value);
            hasher.AddLength(Route.Length);
            foreach (var turn in Route) Add(hasher, turn);
            hasher.Add(RouteGoal.HasValue);
            if (RouteGoal.HasValue) Add(hasher, RouteGoal.Value);
            Add(hasher, RoutePlace);
            hasher.Add(NextSearchTick);
            hasher.Add(WayLeftMm);
            hasher.Add(ProgressTick);
            hasher.Add(Windup.HasValue);
            if (Windup.HasValue) Windup.Value.WriteTo(hasher);
            hasher.Add(AttackReadyTick);
            Pace.WriteTo(hasher);
            hasher.AddLength(Abilities.Length);
            foreach (var ability in Abilities) ability.WriteTo(hasher);
            hasher.Add(Cast.HasValue);
            Cast?.WriteTo(hasher);
            hasher.Add(BufferedCast.HasValue);
            BufferedCast?.WriteTo(hasher);
            hasher.Add(WaitingClaim.HasValue);
            WaitingClaim?.WriteTo(hasher);
            hasher.AddLength(Shields.Length);
            foreach (var shield in Shields) shield.WriteTo(hasher);
            hasher.AddLength(Statuses.Length);
            foreach (var status in Statuses) status.WriteTo(hasher);
            hasher.Add(Guard.HasValue);
            Guard?.WriteTo(hasher);
            hasher.Add(DamageBuff.HasValue);
            DamageBuff?.WriteTo(hasher);
            hasher.Add(SpeedBuff.HasValue);
            SpeedBuff?.WriteTo(hasher);
            hasher.Add(NextBasic.HasValue);
            NextBasic?.WriteTo(hasher);
            hasher.Add(Mark.HasValue);
            Mark?.WriteTo(hasher);
            hasher.Add(Trail.HasValue);
            Trail?.WriteTo(hasher);
            hasher.Add(BrushRevealEndTick);
            hasher.Add(ImmuneEndTick);
            hasher.Add(RecallStartTick.HasValue);
            if (RecallStartTick.HasValue) hasher.Add(RecallStartTick.Value);
        }

        private static void Add(StateHasher hasher, Vec2 value)
        {
            hasher.Add(value.X);
            hasher.Add(value.Y);
        }
    }

    /// <summary>Walks faster for a while. Like everything in Effects.cs, it is over when EndTick begins.</summary>
    public readonly struct SpeedBuff
    {
        public SpeedBuff(int bonusBp, int endTick)
        {
            BonusBp = bonusBp;
            EndTick = endTick;
        }

        /// <summary>2,500 is 25% more.</summary>
        public int BonusBp { get; }

        public int EndTick { get; }

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(BonusBp);
            hasher.Add(EndTick);
        }
    }

    /// <summary>A stronger basic attack that waits for its release.</summary>
    public readonly struct NextBasicBuff
    {
        public NextBasicBuff(int moreRangeMm, int endTick)
        {
            MoreRangeMm = moreRangeMm;
            EndTick = endTick;
        }

        public int MoreRangeMm { get; }

        /// <summary>The first tick on which it is too late to start the attack.</summary>
        public int EndTick { get; }

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(MoreRangeMm);
            hasher.Add(EndTick);
        }
    }
}
