using System;

namespace Relay.Sim
{
    /// <summary>Health that a hero gives a friend or himself on this tick.</summary>
    public readonly struct PendingHeal
    {
        public PendingHeal(int castId, int sourceId, int targetId, int amount)
        {
            CastId = castId;
            SourceId = sourceId;
            TargetId = targetId;
            Amount = amount;
        }

        public int CastId { get; }
        public int SourceId { get; }
        public int TargetId { get; }

        /// <summary>With the power of the healer. How much of it there is room for is only known at the end.</summary>
        public int Amount { get; }
    }

    /// <summary>
    /// Heals come after all hits of the tick. So it never matters whose cast was earlier: whoever is dead stays dead, and nobody is above his full health.
    /// </summary>
    internal static class Heals
    {
        public static void Resolve(WorldState world, TickData tick)
        {
            foreach (var heal in tick.Heals)
            {
                if (!(world.FindHero(heal.TargetId) is HeroState hero) || !hero.IsAlive || heal.Amount <= 0) continue;
                // Whoever has all his health is blessed too.
                if (world.FindHero(heal.SourceId)?.ForSpecs is SpecHero healer) SpecRules.Healed(healer, hero.Memory, world.Tick);
                int gained = Math.Min(heal.Amount, hero.MaxHp - hero.Hp);
                if (gained <= 0) continue;
                hero.Hp += gained;
                tick.AddEvent(world, SimEventKind.HealthGained, heal.CastId, heal.SourceId, heal.TargetId, gained);
            }
        }
    }
}
