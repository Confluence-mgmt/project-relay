using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// What the stages of one tick hand to each other and to the outside. Use a new one for every tick.
    /// It is not part of the checksum: nothing here may matter to the next tick.
    /// </summary>
    public sealed class TickData
    {
        /// <summary>Written by stage 1: the accepted commands, in the order to obey them.</summary>
        public List<StampedCommand> Commands { get; } = new List<StampedCommand>();

        /// <summary>Written by stage 1: the refused commands. Silent repeats are not in it.</summary>
        public List<CommandRejection> Rejections { get; } = new List<CommandRejection>();

        /// <summary>Written at the end of stage 2, resolved in stage 3.</summary>
        public List<PendingHit> Hits { get; } = new List<PendingHit>();

        /// <summary>In the order things happened. Add with <see cref="AddEvent"/>.</summary>
        public List<SimEvent> Events { get; } = new List<SimEvent>();

        /// <summary>Records an event on the world's current tick, with the next event number of the match.</summary>
        public void AddEvent(WorldState world, SimEventKind kind, int castId, int sourceId, int targetId, int amount = 0, SimEventFlags flags = SimEventFlags.None) =>
            Events.Add(new SimEvent(world.Tick, world.TakeEventNumber(), castId, sourceId, targetId, kind, amount, flags));
    }

    /// <summary>A released attack that reached its target this tick and has not done its damage yet.</summary>
    public readonly struct PendingHit
    {
        public PendingHit(int castId, int sourceId, int targetId, int baseDamage)
        {
            CastId = castId;
            SourceId = sourceId;
            TargetId = targetId;
            BaseDamage = baseDamage;
        }

        public int CastId { get; }
        public int SourceId { get; }
        public int TargetId { get; }

        /// <summary>Before any multiplier. The damage formula runs once, in stage 3.</summary>
        public int BaseDamage { get; }
    }
}
