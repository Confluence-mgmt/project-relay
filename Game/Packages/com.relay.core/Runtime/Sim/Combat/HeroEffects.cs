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

            int room = (int)((long)hero.MaxHp * MaxShieldBp / DamageFormula.FullBp);
            foreach (var shield in hero.Shields) room -= shield.Amount;
            int gained = Math.Min(amount, room);
            if (gained <= 0) return;

            int endTick = world.Tick + ticks;
            int place = 0;
            while (place < hero.Shields.Length && hero.Shields[place].EndTick <= endTick) place++;
            var all = new Shield[hero.Shields.Length + 1];
            Array.Copy(hero.Shields, all, place);
            all[place] = new Shield(gained, endTick);
            Array.Copy(hero.Shields, place, all, place + 1, hero.Shields.Length - place);
            hero.Shields = all;
            tick.AddEvent(world, SimEventKind.ShieldGained, castId, sourceId, hero.EntityId, gained);
        }

        /// <summary>
        /// How fast the hero walks now, in the unit of <see cref="HeroDef.SpeedMmPerSec"/>: with its bonus, then slowed by its strongest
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
            int own = hero.Def.SpeedMmPerSec, speed = own + Share(own, hero.SpeedBuff?.BonusBp ?? 0);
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
                rest[0] = new Shield(rest[0].Amount - left, rest[0].EndTick);
                left = 0;
            }
            hero.Shields = rest;
            return damage - left;
        }

        internal static void FreeFromSlows(HeroState hero) => hero.Statuses = Array.FindAll(hero.Statuses, s => s.Kind != StatusKind.Slow);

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
