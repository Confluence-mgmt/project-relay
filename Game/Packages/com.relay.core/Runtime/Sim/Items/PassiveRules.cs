using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>How somebody was hit.</summary>
    public enum HitWay
    {
        Basic = 1,
        Ability = 2,

        /// <summary>By a passive: Sting, Cinders, or what Pact took over. No passive answers to it, so none ever sets off another or itself.</summary>
        Passive = 3,
    }

    /// <summary>One hero's hit on another at the moment it lands. One that a guard stops does not land.</summary>
    public readonly struct HeroHit
    {
        /// <param name="mayAnswer">From <see cref="PassiveRules.MayAnswer"/>, when he hits more than once on this tick.</param>
        public HeroHit(int tick, int castId, HitWay way, HitKind kind, bool mayAnswer = true)
        {
            if (way < HitWay.Basic || way > HitWay.Passive) throw new ArgumentOutOfRangeException(nameof(way));
            if (kind < HitKind.Physical || kind > HitKind.True) throw new ArgumentOutOfRangeException(nameof(kind));
            Tick = tick;
            CastId = castId;
            Way = way;
            Kind = kind;
            MayAnswer = mayAnswer;
        }

        public int Tick { get; }

        /// <summary>The same for all hits of one ability.</summary>
        public int CastId { get; }

        public HitWay Way { get; }
        public HitKind Kind { get; }

        /// <summary>Whether this is the one that the answer to a block goes with, should he have one.</summary>
        public bool MayAnswer { get; }
    }

    /// <summary>One of the physical hits of one hero on heroes that land on the same tick.</summary>
    public readonly struct AnswerChoice
    {
        /// <param name="distanceSquared">From him to the target.</param>
        public AnswerChoice(int castId, int targetId, long distanceSquared, int health, int maxHealth)
        {
            if (distanceSquared < 0) throw new ArgumentOutOfRangeException(nameof(distanceSquared));
            if (maxHealth <= 0) throw new ArgumentOutOfRangeException(nameof(maxHealth));
            CastId = castId;
            TargetId = targetId;
            DistanceSquared = distanceSquared;
            Health = health;
            MaxHealth = maxHealth;
        }

        public int CastId { get; }
        public int TargetId { get; }
        public long DistanceSquared { get; }
        public int Health { get; }
        public int MaxHealth { get; }
    }

    /// <summary>A hero as far as passives care.</summary>
    public readonly struct ItemHero
    {
        /// <param name="owned">From <see cref="HeroBag.Passives"/>.</param>
        /// <param name="sheet">With the stacks of this moment in it (<see cref="PassiveRules.AddStacks"/>).</param>
        public ItemHero(int heroId, PassiveSet owned, StatSheet sheet, PassiveMemory memory)
        {
            if (!EntityIds.IsHero(heroId)) throw new ArgumentOutOfRangeException(nameof(heroId));
            HeroId = heroId;
            Owned = owned;
            Sheet = sheet ?? throw new ArgumentNullException(nameof(sheet));
            Memory = memory ?? throw new ArgumentNullException(nameof(memory));
        }

        public int HeroId { get; }
        public PassiveSet Owned { get; }
        public StatSheet Sheet { get; }
        public PassiveMemory Memory { get; }

        internal int MaxHealth => Sheet[StatKind.Health];
    }

    /// <summary>What passives change on a hit before its damage is worked out.</summary>
    public readonly struct HitChange
    {
        internal HitChange(int moreDamage, int attackerBp, int targetBp, bool isMoreApart) =>
            (MoreDamage, AttackerBp, TargetBp, IsMoreApart) = (moreDamage, attackerBp, targetBp, isMoreApart);

        /// <summary>To add before defence, after a crit, in the kind of the hit.</summary>
        public int MoreDamage { get; }

        /// <summary>
        /// The bonus for a block (R117) does not multiply <see cref="MoreDamage"/>, only the rest of the hit. So work the two out one by one, both with
        /// everything else, and add them up: it is still one hit.
        /// </summary>
        public bool IsMoreApart { get; }

        /// <summary>To add to everything else the attacker multiplies with. 0 when there is nothing.</summary>
        public int AttackerBp { get; }

        /// <summary>To take off what the target lets through.</summary>
        public int TargetBp { get; }
    }

    /// <summary>What a hit leaves behind. The healing cut and the fire are already in the memory of whoever has them.</summary>
    public readonly struct HitAftermath
    {
        internal HitAftermath(int slowBp, int slowTicks, int stingDamage) => (SlowBp, SlowTicks, StingDamage) = (slowBp, slowTicks, stingDamage);

        /// <summary>On the target, for so long.</summary>
        public int SlowBp { get; }

        public int SlowTicks { get; }

        /// <summary>
        /// Magic, before defence, back at the attacker, with <see cref="HitWay.Passive"/>, <b>after all hits of the tick</b>. It never kills: see
        /// <see cref="PassiveRules.WithoutKilling"/>.
        /// </summary>
        public int StingDamage { get; }
    }

    /// <summary>A shield, or a faster walk, for so many ticks. Nothing when the amount is 0.</summary>
    public readonly struct PassiveGift
    {
        internal PassiveGift(int amount, int ticks) => (Amount, Ticks) = (amount, ticks);

        /// <summary>Health of a shield, or bp of speed.</summary>
        public int Amount { get; }

        public int Ticks { get; }
    }

    /// <summary>What a part in a kill gives.</summary>
    public readonly struct TakedownGift
    {
        internal TakedownGift(bool resetsE, PassiveGift speed) => (ResetsE, Speed) = (resetsE, speed);

        /// <summary>His E is ready at once.</summary>
        public bool ResetsE { get; }

        public PassiveGift Speed { get; }
    }

    /// <summary>What passives do to a hero on a tick on which nothing else happened.</summary>
    public readonly struct PassivePulse
    {
        internal PassivePulse(int heal, int burnDamage, int burnSourceId) => (Heal, BurnDamage, BurnSourceId) = (heal, burnDamage, burnSourceId);

        /// <summary>Worked out to the end, with heal power and healing cut.</summary>
        public int Heal { get; }

        /// <summary>Magic, before defence, with <see cref="HitWay.Passive"/>. This one may kill.</summary>
        public int BurnDamage { get; }

        /// <summary>The hero who lit it. <see cref="EntityIds.None"/> without a fire.</summary>
        public int BurnSourceId { get; }
    }

    /// <summary>What a heal came to for someone who may keep what is too much.</summary>
    public readonly struct HealOutcome
    {
        internal HealOutcome(int health, PassiveGift shield) => (Health, Shield) = (health, shield);

        public int Health { get; }

        /// <summary>What his shield of Overflow holds from now on, in place of the old one. Nothing when this heal changes no shield.</summary>
        public PassiveGift Shield { get; }
    }

    /// <summary>A hero whom an aura may reach.</summary>
    public readonly struct AuraHero
    {
        public AuraHero(int heroId, Vec2 place, bool isAlive, PassiveSet owned)
        {
            if (!EntityIds.IsHero(heroId)) throw new ArgumentOutOfRangeException(nameof(heroId));
            HeroId = heroId;
            Place = place;
            IsAlive = isAlive;
            Owned = owned;
        }

        public int HeroId { get; }
        public Vec2 Place { get; }
        public bool IsAlive { get; }
        public PassiveSet Owned { get; }
    }

    /// <summary>Damage that goes to a friend.</summary>
    public readonly struct PactShare
    {
        internal PactShare(int heroId, int damage) => (HeroId, Damage) = (heroId, damage);

        /// <summary><see cref="EntityIds.None"/> when nobody takes any.</summary>
        public int HeroId { get; }

        /// <summary>Before his own defence, in the kind of the hit, with <see cref="HitWay.Passive"/>. It is missing on the friend.</summary>
        public int Damage { get; }
    }

    /// <summary>
    /// What the passives of ITEMS.md do. The match asks at named moments and does what it is told: nothing here reads or changes a hero.
    /// <para><b>The order cannot matter.</b> A passive is there or not (<see cref="PassiveSet"/>), and what several do at one moment is added up, or the
    /// strongest counts. A hit is first asked for (<see cref="Before"/>, which changes nothing) and noted when it is done (<see cref="After"/>).</para>
    /// <para>Only heroes count, on both sides. Minions, camps and structures set nothing off and are never hurt by a passive. The one exception is
    /// <see cref="CritBp"/>: minions and camps feel a crit too.</para>
    /// </summary>
    public static class PassiveRules
    {
        // ---- a hit -------------------------------------------------------------------------------------------------------------------

        /// <summary>What a crit of his does, for <see cref="StatFormulas.Crit"/>.</summary>
        public static int CritBp(PassiveSet owned) => owned.Has(ItemPassive.DeadEye) ? ItemTable.DeadEyeCritBp : StatTable.CritBp;

        /// <summary>Before the damage of a hero's hit on a hero is worked out. Changes nothing, so it may be asked for a preview too.</summary>
        public static HitChange Before(in HeroHit hit, in ItemHero attacker, in ItemHero target)
        {
            if (hit.Way == HitWay.Passive || hit.Kind == HitKind.True) return default;

            // Both on one hit would let one button kill a healthy hero. So both are used up and only the larger pays (T-122).
            int answer = IsAnswer(hit, attacker) ? Share(target.MaxHealth, ItemTable.AnswerOfHealthBp) : 0, ambush = 0, attackerBp = 0, targetBp = 0;
            if (attacker.Owned.Has(ItemPassive.Ambush) && attacker.Memory.IsNewPrey(target.HeroId, hit.Tick))
                ambush = ItemTable.AmbushDamage + Share(attacker.Sheet.Basic, ItemTable.AmbushOfAttackBp);
            if (attacker.Owned.Has(ItemPassive.Giantfeller))
            {
                int steps = Math.Max(0, target.MaxHealth - attacker.MaxHealth) / ItemTable.GiantfellerStepHealth;
                attackerBp += (int)Math.Min(ItemTable.GiantfellerMostBp, (long)steps * ItemTable.GiantfellerStepBp);
            }
            if (target.Owned.Has(ItemPassive.Hush) && IsHushed(hit, target.Memory)) targetBp += ItemTable.HushBp;
            return new HitChange(Math.Max(answer, ambush), attackerBp, targetBp, isMoreApart: answer > 0 && ambush > 0);
        }

        /// <summary>
        /// The hit has landed, whether health, a shield or his life went. Stacks count from the next hit on, a healing cut from the next tick on.
        /// </summary>
        public static HitAftermath After(in HeroHit hit, in ItemHero attacker, in ItemHero target)
        {
            if (hit.Way == HitWay.Passive) return default;
            int now = hit.Tick;
            PassiveMemory his = attacker.Memory, theirs = target.Memory;
            bool isAbility = hit.Way == HitWay.Ability, isAnswer = IsAnswer(hit, attacker);

            if (isAbility) NoteAbility(hit, theirs);
            if (isAnswer) his.AnsweredTick = now;
            his.NoteHitOn(target.HeroId, now);
            his.LastFightTick = theirs.LastFightTick = now;

            if (attacker.Owned.Has(ItemPassive.Grudge)) his.Grudge.Add(now, 1, ItemTable.GrudgeMostStacks, ItemTable.GrudgeTicks);
            if (!isAbility && attacker.Owned.Has(ItemPassive.Storm)) his.Storm.Add(now, 1, ItemTable.StormMostStacks, ItemTable.StormTicks);
            if (attacker.Owned.Has(ItemPassive.Rust) || isAbility && attacker.Owned.Has(ItemPassive.Ash)) theirs.CutHealing(now);
            if (isAbility && attacker.Owned.Has(ItemPassive.Cinders)) theirs.Cinders.Light(attacker.HeroId, now);

            bool isSlowed = isAbility && attacker.Owned.Has(ItemPassive.Frost), isStung = !isAbility && target.Owned.Has(ItemPassive.Sting);
            if (isStung) his.CutHealing(now);
            return new HitAftermath(isSlowed ? ItemTable.FrostSlowBp : 0, isSlowed ? ItemTable.FrostTicks : 0,
                isStung ? ItemTable.StingDamage + Share(target.Sheet.FromItems(StatKind.Armor), ItemTable.StingOfArmorBp) : 0);
        }

        /// <summary>His guard stopped a hero's hit. That arms his answer from the next tick on, and an older one is still good on this tick. Neither <see cref="Before"/> nor <see cref="After"/> is asked for that one.</summary>
        public static void Blocked(in HeroHit hit, in ItemHero blocker)
        {
            if (hit.Way != HitWay.Passive && blocker.Owned.Has(ItemPassive.Answer)) blocker.Memory.Block = blocker.Memory.Block.At(hit.Tick);
        }

        /// <summary>
        /// Which of his hits on this tick carries the answer: the one on the nearest target, then on the one with the smaller share of his health.
        /// Of two on the same target the older cast. Two targets that are alike in everything get it both: a seat never decides. If a guard stops
        /// the chosen one, he keeps his answer.
        /// </summary>
        /// <param name="one">In the list.</param>
        /// <param name="all">All physical hits of this hero on heroes that land on this tick, blocked or not, in any order, with the health
        /// from before the first hit of the tick.</param>
        public static bool MayAnswer(in AnswerChoice one, IReadOnlyList<AnswerChoice> all)
        {
            if (all == null) throw new ArgumentNullException(nameof(all));
            for (int i = 0; i < all.Count; i++) if (IsBefore(all[i], one)) return false;
            return true;
        }

        /// <summary>
        /// For Sting: what may be done to somebody who has so much health and shield without killing him.
        /// <para><b>Only after all hits of the tick</b>, with all stings on him added up. In between, it would depend on the order whether he falls:
        /// with 5 health left he lives through a sting, but not through a sting and the blow after it.</para>
        /// </summary>
        public static int WithoutKilling(int damage, int healthAndShields) => Math.Min(damage, Math.Max(0, healthAndShields - 1));

        // ---- friends -----------------------------------------------------------------------------------------------------------------

        /// <summary>
        /// What Oath takes off the damage this hero lets through, from whomever it comes, but for true damage. Add it to
        /// <see cref="HitChange.TargetBp"/>. A second banner adds nothing.
        /// </summary>
        /// <param name="team">All heroes of his team, himself included, in any order.</param>
        public static int OathBp(int heroId, IReadOnlyList<AuraHero> team)
        {
            var target = Find(heroId, team);
            for (int i = 0; i < team.Count; i++)
                if (team[i].IsAlive && team[i].Owned.Has(ItemPassive.Oath) && Ranges.InRange(team[i].Place, target.Place, ItemTable.OathRangeMm)) return ItemTable.OathBp;
            return 0;
        }

        /// <summary>
        /// Who takes a share of this damage for his friend. A stone looks after the nearest living friend, the lower number on ties. Two stones on
        /// one hero do not add up: the nearer one takes it.
        /// </summary>
        /// <param name="beforeDefence">Crit and <see cref="HitChange.MoreDamage"/> included. What the attacker multiplies with counts for both parts later.</param>
        /// <param name="team">All heroes of his team, himself included, in any order.</param>
        public static PactShare Pact(int beforeDefence, HitWay way, HitKind kind, int heroId, IReadOnlyList<AuraHero> team)
        {
            var target = Find(heroId, team);
            if (way == HitWay.Passive || kind == HitKind.True) return default;
            AuraHero? taker = null;
            for (int i = 0; i < team.Count; i++)
            {
                var holder = team[i];
                if (!holder.IsAlive || !holder.Owned.Has(ItemPassive.Pact)) continue;
                if (!Ranges.InRange(holder.Place, target.Place, ItemTable.PactRangeMm) || NearestFriend(holder, team) != heroId) continue;
                if (taker == null || IsNearer(holder, taker.Value, target.Place)) taker = holder;
            }
            int damage = taker == null ? 0 : Share(beforeDefence, ItemTable.PactBp);
            return damage == 0 ? default : new PactShare(taker!.Value.HeroId, damage);
        }

        /// <summary>An ability of his has healed or shielded somebody, himself included. What a passive heals or shields does not count.</summary>
        /// <returns>Speed for whoever got it.</returns>
        public static PassiveGift Helped(PassiveSet owned) =>
            owned.Has(ItemPassive.Kindness) ? new PassiveGift(ItemTable.KindnessSpeedBp, ItemTable.KindnessTicks) : default;

        // ---- health ------------------------------------------------------------------------------------------------------------------

        /// <summary>
        /// He has just lost health, to anything: a camp and a minion too. Ask after each loss, while he lives, whatever he owns: it also ends his
        /// calm for Slow Blood.
        /// </summary>
        /// <returns>A shield, heal power included.</returns>
        public static PassiveGift Hurt(int now, in ItemHero hero, int health)
        {
            hero.Memory.LastFightTick = now;
            if (health <= 0 || !hero.Owned.Has(ItemPassive.Unfallen) || now < hero.Memory.UnfallenReadyTick) return default;
            if ((long)health * StatTable.FullBp >= (long)hero.MaxHealth * ItemTable.UnfallenBelowBp) return default;
            hero.Memory.UnfallenReadyTick = now + ItemTable.UnfallenAgainTicks;
            return new PassiveGift(StatFormulas.Healing(Share(hero.MaxHealth, ItemTable.UnfallenOfHealthBp), hero.Sheet[StatKind.HealPower], isCut: false), ItemTable.UnfallenTicks);
        }

        /// <summary>He is healed by lifesteal, an ability or an item. The fountain and the point a second for everybody never overflow.</summary>
        /// <param name="amount">With heal power and healing cut.</param>
        /// <param name="overflowLeft">What is left of the shield this gave him before.</param>
        public static HealOutcome Healed(in ItemHero hero, int health, int amount, int overflowLeft)
        {
            if (health <= 0 || health > hero.MaxHealth) throw new ArgumentOutOfRangeException(nameof(health));
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            if (overflowLeft < 0) throw new ArgumentOutOfRangeException(nameof(overflowLeft));
            int gained = Math.Min(amount, hero.MaxHealth - health), over = amount - gained;
            if (over == 0 || !hero.Owned.Has(ItemPassive.Overflow)) return new HealOutcome(gained, default);
            int shield = (int)Math.Min(Share(hero.MaxHealth, ItemTable.OverflowOfHealthBp), (long)overflowLeft + over);
            return new HealOutcome(gained, shield == 0 ? default : new PassiveGift(shield, ItemTable.OverflowTicks));
        }

        /// <summary>Once for each living hero on each tick, before anything of that tick is noted. Changes nothing.</summary>
        public static PassivePulse Pulse(int now, in ItemHero hero)
        {
            var memory = hero.Memory;
            int heal = 0, burn = 0;
            long calm = (long)now - memory.LastFightTick - ItemTable.SlowBloodAfterTicks;
            if (hero.Owned.Has(ItemPassive.SlowBlood) && calm >= 0 && calm % ItemTable.SlowBloodEveryTicks == 0)
                heal = StatFormulas.Healing(Share(hero.MaxHealth, ItemTable.SlowBloodOfHealthBp), hero.Sheet[StatKind.HealPower], memory.IsHealingCut(now));

            int pulse = memory.Cinders.PulseAt(now);
            // The difference of two sums, so that the pulses together are exactly the share, whatever one of them would be rounded to.
            if (pulse > 0) burn = BurnedUntil(pulse, hero.MaxHealth) - BurnedUntil(pulse - 1, hero.MaxHealth);
            return new PassivePulse(heal, burn, burn > 0 ? memory.Cinders.SourceId : EntityIds.None);
        }

        // ---- kills and stacks --------------------------------------------------------------------------------------------------------

        /// <summary>He killed a hero or helped (<see cref="TakedownRules"/>).</summary>
        public static TakedownGift Takedown(PassiveSet owned) =>
            owned.Has(ItemPassive.Nightstep) ? new TakedownGift(true, new PassiveGift(ItemTable.NightstepSpeedBp, ItemTable.NightstepTicks)) : default;

        /// <summary>His stacks as they were when this tick began, for his sheet: what a hit adds counts from the next tick on. They change with <see cref="After"/>, with time, and when he sells the item.</summary>
        public static void AddStacks(int now, PassiveSet owned, PassiveMemory memory, List<StatStack> to)
        {
            if (memory == null) throw new ArgumentNullException(nameof(memory));
            if (to == null) throw new ArgumentNullException(nameof(to));
            int grudge = owned.Has(ItemPassive.Grudge) ? memory.Grudge.CountBefore(now) : 0, storm = owned.Has(ItemPassive.Storm) ? memory.Storm.CountBefore(now) : 0;
            if (grudge > 0) to.Add(new StatStack(ItemTable.Grudge, grudge));
            if (storm > 0) to.Add(new StatStack(ItemTable.Storm, storm));
        }

        /// <summary>Changes whenever <see cref="AddStacks"/> would say something else.</summary>
        internal static int StackKey(int now, PassiveMemory memory) => memory.Grudge.CountBefore(now) * 16 + memory.Storm.CountBefore(now);

        // ------------------------------------------------------------------------------------------------------------------------------

        private static bool IsAnswer(in HeroHit hit, in ItemHero attacker) =>
            hit.MayAnswer && hit.Kind == HitKind.Physical && attacker.Owned.Has(ItemPassive.Answer) && attacker.Memory.HasAnswer(hit.Tick);

        private static bool IsBefore(in AnswerChoice a, in AnswerChoice b)
        {
            if (a.TargetId == b.TargetId) return a.CastId < b.CastId;
            if (a.DistanceSquared != b.DistanceSquared) return a.DistanceSquared < b.DistanceSquared;
            return (long)a.Health * b.MaxHealth < (long)b.Health * a.MaxHealth;
        }

        /// <summary>Two abilities on one tick are both the first, or it would depend on whose cast has the lower number.</summary>
        private static bool IsHushed(in HeroHit hit, PassiveMemory target) => hit.Way == HitWay.Ability
            && (hit.CastId == target.HushCastId || hit.Tick == target.HushTick || IsFirstAbility(hit, target));

        private static bool IsFirstAbility(in HeroHit hit, PassiveMemory target) => hit.Tick - target.LastAbilityTick >= ItemTable.HushAgainTicks;

        /// <summary>Also for someone without the cloak, so that a new one does not begin with a lie.</summary>
        private static void NoteAbility(in HeroHit hit, PassiveMemory target)
        {
            if (IsFirstAbility(hit, target))
            {
                target.HushTick = hit.Tick;
                target.HushCastId = hit.CastId;
            }
            else if (hit.Tick == target.HushTick)
            {
                target.HushCastId = Math.Min(target.HushCastId, hit.CastId);
            }
            target.LastAbilityTick = hit.Tick;
        }

        private static AuraHero Find(int heroId, IReadOnlyList<AuraHero> team)
        {
            if (team == null) throw new ArgumentNullException(nameof(team));
            for (int i = 0; i < team.Count; i++) if (team[i].HeroId == heroId) return team[i];
            throw new ArgumentException("The hero is not in his team.", nameof(team));
        }

        private static int NearestFriend(in AuraHero hero, IReadOnlyList<AuraHero> team)
        {
            AuraHero? nearest = null;
            for (int i = 0; i < team.Count; i++)
                if (team[i].HeroId != hero.HeroId && team[i].IsAlive && (nearest == null || IsNearer(team[i], nearest.Value, hero.Place))) nearest = team[i];
            return nearest?.HeroId ?? EntityIds.None;
        }

        private static bool IsNearer(in AuraHero one, in AuraHero other, Vec2 place)
        {
            long a = (one.Place - place).LengthSquared, b = (other.Place - place).LengthSquared;
            return a != b ? a < b : one.HeroId < other.HeroId;
        }

        private static int BurnedUntil(int pulses, int maxHealth) =>
            (int)((long)maxHealth * ItemTable.CindersOfHealthBp * ItemTable.CindersEveryTicks * pulses / ((long)StatTable.FullBp * ItemTable.CindersTicks));

        private static int Share(int amount, int bp) => (int)((long)amount * bp / StatTable.FullBp);
    }
}
