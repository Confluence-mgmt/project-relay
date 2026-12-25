using System;

namespace Relay.Sim
{
    /// <summary>The rules of SPEC section 05 for shields, slows, roots, stuns and pushes on one hero.</summary>
    public static class HeroEffects
    {
        /// <summary>All shields of a hero together hold at most this share of its MaxHp, rounded down.</summary>
        public const int MaxShieldBp = 3_000;

        /// <summary>However strong a slow is, this share of the speed is left.</summary>
        public const int MinSpeedBp = 5_000;

        /// <summary>
        /// The only way to give a shield. It keeps the order in which they break, cuts the new one down to what still
        /// fits under the limit, and adds the ShieldGained event. When nothing fits, or the hero is dead, nothing happens.
        /// </summary>
        /// <param name="castId">Of the cast it comes from, for the event.</param>
        /// <param name="sourceId">The entity that gives it, for the event.</param>
        /// <param name="amount">Above zero.</param>
        /// <param name="ticks">Above zero. It ends this many ticks after the current one.</param>
        public static void GiveShield(WorldState world, TickData tick, HeroState hero, int castId, int sourceId, int amount, int ticks)
        {
            if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
            if (ticks <= 0) throw new ArgumentOutOfRangeException(nameof(ticks));
            if (!hero.IsAlive) return;
            int gained = AddShield(hero, amount, world.Tick + ticks, isOverflow: false);
            if (gained > 0) tick.AddEvent(world, SimEventKind.ShieldGained, castId, sourceId, hero.EntityId, gained);
        }

        /// <returns>How much of it fits under the limit.</returns>
        private static int AddShield(HeroState hero, int amount, int endTick, bool isOverflow)
        {
            int room = (int)((long)hero.MaxHp * MaxShieldBp / DamageFormula.FullBp);
            foreach (var shield in hero.Shields) room -= shield.Amount;
            int gained = Math.Min(amount, room);
            if (gained <= 0) return 0;

            int place = 0;
            while (place < hero.Shields.Length && hero.Shields[place].EndTick <= endTick) place++;
            var all = new Shield[hero.Shields.Length + 1];
            Array.Copy(hero.Shields, all, place);
            all[place] = new Shield(gained, endTick, isOverflow);
            Array.Copy(hero.Shields, place, all, place + 1, hero.Shields.Length - place);
            hero.Shields = all;
            return gained;
        }

        /// <summary>
        /// He is healed by an ability, an item or lifesteal: the only way that can become a shield (<see cref="PassiveRules.Healed"/>). The fountain, camps and the point a
        /// second for everybody do not come through here.
        /// </summary>
        /// <param name="amount">With heal power and healing cut.</param>
        /// <returns>The health he got.</returns>
        internal static int Heal(WorldState world, TickData tick, HeroState hero, int amount)
        {
            if (!hero.IsAlive || amount <= 0) return 0;
            if (!(hero.ForItems is ItemHero me))
            {
                int room = Math.Min(hero.MaxHp - hero.Hp, amount);
                hero.Hp += room;
                return room;
            }
            int old = Array.FindIndex(hero.Shields, s => s.IsOverflow), left = old < 0 ? 0 : hero.Shields[old].Amount;
            var done = PassiveRules.Healed(me, hero.Hp, amount, left);
            hero.Hp += done.Health;
            if (done.Shield.Amount == 0) return done.Health;
            // The new one takes the place of the old one. Only what is more is told.
            if (old >= 0) hero.Shields = Array.FindAll(hero.Shields, s => !s.IsOverflow);
            int gained = AddShield(hero, done.Shield.Amount, world.Tick + done.Shield.Ticks, isOverflow: true);
            if (gained > left) tick.AddEvent(world, SimEventKind.ShieldGained, world.TakeCastId(), hero.EntityId, hero.EntityId, gained - left);
            return done.Health;
        }

        /// <summary>An ability of the first has healed or shielded the second, who may be himself. Not for what a passive gives.</summary>
        internal static void Help(WorldState world, HeroState helper, HeroState helped)
        {
            var gift = PassiveRules.Helped(helper.Owned);
            if (gift.Amount > 0 && helped.IsAlive) Hurry(helped, gift.Amount, world.Tick + gift.Ticks);
        }

        /// <summary>He walks faster until then. The strongest counts, and of two alike the longer one.</summary>
        internal static void Hurry(HeroState hero, int bonusBp, int endTick)
        {
            if (hero.SpeedBuff is SpeedBuff now && (now.BonusBp > bonusBp || now.BonusBp == bonusBp && now.EndTick >= endTick)) return;
            hero.SpeedBuff = new SpeedBuff(bonusBp, endTick);
        }

        /// <summary>
        /// How fast the hero walks now, in the unit of <see cref="HeroState.SpeedMmPerSec"/>: with its bonus, then slowed by its strongest
        /// slow only, never below half of its own speed, and 0 while <see cref="HeroState.CanWalk"/> is false. A cast that allows less than
        /// what is left then is a cap: the slow does not come on top (SPEC section 38). One that lets it walk as always leaves the bonus too.
        /// </summary>
        public static int WalkingSpeed(HeroState hero)
        {
            if (!hero.CanWalk) return 0;
            int slowBp = 0;
            foreach (var status in hero.Statuses)
                if (status.Kind == StatusKind.Slow) slowBp = Math.Max(slowBp, status.AmountBp);

            // What is taken away is rounded down, so half of an odd speed is not a little less than half.
            int own = hero.SpeedMmPerSec, speed = own + Share(own, hero.SpeedBuff?.BonusBp ?? 0);
            speed = Math.Max(speed - Share(speed, slowBp), own - Share(own, DamageFormula.FullBp - MinSpeedBp));
            return hero.CastWalkingBp < DamageFormula.FullBp ? Math.Min(speed, Share(own, hero.CastWalkingBp)) : speed;

            static int Share(int speed, int bp) => (int)((long)speed * bp / DamageFormula.FullBp);
        }

        /// <summary>Takes damage out of the shields, first to end first. Returns how much they took.</summary>
        internal static int TakeFromShields(HeroState hero, int damage)
        {
            if (hero.Shields.Length == 0) return 0;
            int left = damage, broken = 0;
            while (broken < hero.Shields.Length && hero.Shields[broken].Amount <= left) left -= hero.Shields[broken++].Amount;

            var rest = new Shield[hero.Shields.Length - broken];
            Array.Copy(hero.Shields, broken, rest, 0, rest.Length);
            if (rest.Length > 0)
            {
                rest[0] = new Shield(rest[0].Amount - left, rest[0].EndTick, rest[0].IsOverflow);
                left = 0;
            }
            hero.Shields = rest;
            return damage - left;
        }

        /// <summary>The same kind, source and amount again only moves the end, and never earlier.</summary>
        internal static void AddStatus(HeroState hero, Status added)
        {
            // A new array each time: nobody else's copy of the old one changes.
            int same = Array.FindIndex(hero.Statuses, s => s.Kind == added.Kind && s.SourceId == added.SourceId && s.AmountBp == added.AmountBp);
            var all = new Status[hero.Statuses.Length + (same < 0 ? 1 : 0)];
            hero.Statuses.CopyTo(all, 0);
            if (same < 0) all[all.Length - 1] = added;
            else if (all[same].EndTick < added.EndTick) all[same] = added;
            hero.Statuses = all;
        }

        /// <summary>
        /// The whole push at once, up to what is in the way. If the hero's cast moves it on this tick, that ends, even if there is
        /// no room for the push. A slide that begins later still comes (ruling R21).
        /// </summary>
        internal static void Push(HeroState hero, HitPush push, ITerrain terrain, int now)
        {
            hero.Position = terrain.StopOf(hero.Position, hero.Position + push.Direction.Offset(push.DistanceMm), hero.Def.RadiusMm);
            if (hero.Cast is ActiveCast cast && hero.Def.Ability(cast.Slot)?.Dash?.MovesOn(now - cast.StartTick) == true)
                hero.Cast = cast.WithoutDash();
        }
    }
}
