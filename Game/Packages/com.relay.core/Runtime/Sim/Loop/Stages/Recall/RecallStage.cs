using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// The way home (SPEC section 04): stand still for five seconds, and the hero is at its fountain. When each part runs is in Stages.cs.
    /// <para>League of Legends is the model for what the spec leaves open: a root ends it too, an ability that is not ready changes nothing,
    /// pressing the button again does nothing, it has no cooldown, and it reveals nobody in brush. In one thing the spec is stricter: there a hit
    /// that a shield takes does not end it, here it does (SPEC section 05).</para>
    /// </summary>
    public sealed class RecallStage : IRecallStage
    {
        /// <summary>Five seconds. Started on tick 100, the hero is home when tick 250 begins, before anyone acts.</summary>
        public const int ChannelTicks = 5 * Simulation.TicksPerSecond;

        public void Arrive(WorldState world, TickData tick)
        {
            foreach (var hero in world.Heroes)
            {
                if (!(hero.RecallStartTick is int start) || world.Tick < start + ChannelTicks) continue;
                Vec2 left = hero.Position;
                hero.Facing = Crossroads.StartFacingOf(hero.Seat);
                tick.Teleport(hero, Crossroads.SpawnOf(hero.Seat));
                End(world, tick, hero, left, isHome: true);
            }
        }

        public void Start(WorldState world, TickData tick)
        {
            for (int i = 0; i < tick.Commands.Count; i++)
            {
                Command command = tick.Commands[i].Command;
                HeroState hero = world.Heroes[command.Seat];
                if (!hero.IsAlive) continue;
                if (command.Verb == Verb.Recall)
                {
                    if (!IsReplaced(tick.Commands, i)) TryStart(world, tick, hero, command.Sequence);
                }
                // A cast may be refused, and then nothing has happened. Every other order has been obeyed by now.
                else if (!AbilitySlots.Of(command.Verb).HasValue) Stop(world, tick, hero);
            }

            // Also one that was kept for later and starts only now.
            foreach (var hero in world.Heroes)
                if (hero.RecallStartTick.HasValue && HasCast(tick, hero)) Stop(world, tick, hero);
        }

        /// <summary>The last order of a tick wins. The hero is already obeying a later one, so this recall never begins.</summary>
        private static bool IsReplaced(List<StampedCommand> commands, int index)
        {
            for (int i = index + 1; i < commands.Count; i++)
            {
                Command later = commands[i].Command;
                if (later.Seat == commands[index].Command.Seat && later.Verb != Verb.Recall && !AbilitySlots.Of(later.Verb).HasValue) return true;
            }
            return false;
        }

        private static void TryStart(WorldState world, TickData tick, HeroState hero, int sequence)
        {
            if (hero.RecallStartTick.HasValue) return;
            if (hero.Has(StatusKind.Stun) || hero.Has(StatusKind.Root))
            {
                tick.CastRefusals.Add(new CastRefusal(hero.Seat, sequence, CastRefusalReason.Disabled));
                return;
            }
            if ((!Braces.MayAct(hero) && !hero.IsBlocking) || HasCast(tick, hero))
            {
                tick.CastRefusals.Add(new CastRefusal(hero.Seat, sequence, CastRefusalReason.Busy));
                return;
            }

            // As a stop order. The attack that winds up ends right after this, because nobody orders it any more.
            hero.Order = OrderKind.None;
            hero.OrderTargetId = EntityIds.None;
            hero.LostTargetId = EntityIds.None;
            hero.MoveGoal = null;
            if (!(hero.BufferedCast?.Sequence > sequence)) hero.BufferedCast = null; // the newest press counts (ruling R121)
            if (hero.IsBlocking) Blocks.End(world, tick, hero); // ruling R120
            hero.Cast = null; // only the rest of a brace after a block, which ends when he starts something (ruling R72)
            hero.RecallStartTick = world.Tick;
            tick.Announce(world, MatchEventKind.RecallStarted, hero.EntityId, amount: world.Tick + ChannelTicks);
        }

        public void AfterHits(WorldState world, TickData tick)
        {
            foreach (var hero in world.Heroes)
            {
                if (!hero.RecallStartTick.HasValue) continue;
                if (!hero.IsAlive || hero.Has(StatusKind.Stun) || hero.Has(StatusKind.Root) || IsHurt(tick.Events, hero.EntityId) || tick.Pushed.Contains(hero.EntityId))
                    Stop(world, tick, hero);
            }
        }

        /// <summary>
        /// HP or a shield. What a guard takes does not count: nothing got through. Only a return pushes
        /// without hurting, when there is 1 HP left.
        /// </summary>
        private static bool IsHurt(List<SimEvent> events, int heroId)
        {
            foreach (var done in events)
                if (done.TargetId == heroId && (done.Kind == SimEventKind.Damage || done.Kind == SimEventKind.ShieldDamaged || done.Kind == SimEventKind.Executed)) return true;
            return false;
        }

        private static bool HasCast(TickData tick, HeroState hero)
        {
            foreach (var started in tick.Events)
                if (started.Kind == SimEventKind.CastStarted && started.SourceId == hero.EntityId) return true;
            return false;
        }

        /// <summary>Also for the Smith, when a claim takes its place.</summary>
        internal static void Stop(WorldState world, TickData tick, HeroState hero)
        {
            if (hero.RecallStartTick.HasValue) End(world, tick, hero, hero.Position, isHome: false);
        }

        private static void End(WorldState world, TickData tick, HeroState hero, Vec2 place, bool isHome)
        {
            hero.RecallStartTick = null;
            tick.Announce(world, MatchEventKind.RecallEnded, hero.EntityId, amount: isHome ? 1 : 0, place: place);
        }
    }
}
