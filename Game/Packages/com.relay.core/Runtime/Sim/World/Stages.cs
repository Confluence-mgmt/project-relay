using System.Collections.Generic;

namespace Relay.Sim
{
    // One tick, in the order of SPEC section 05. The tick loop (T-010) makes these calls, nothing else does.
    //
    //   1. Intake     ICommandIntake.Accept
    //   2. Orders     IMovementStage.ApplyOrders
    //      Attacks    ICombatStage.UpdateAttacks      start, cancel or chase
    //      Movement   IMovementStage.Move
    //      Release    ICombatStage.ReleaseAttacks     windups that are done, from the new positions
    //   3. Hits       ICombatStage.ResolveHits
    //   4. Close      the tick loop itself: for each hero without HP, clear Order, OrderTargetId, MoveGoal,
    //                 MoveRemainder and Windup. Then Tick goes up by one.
    //
    // Rules for every stage:
    //   - Change only the fields its comment names. Read anything.
    //   - Loop over arrays and lists by index, never over a dictionary or hash set.
    //   - Keep nothing in the stage object. What the next tick needs belongs in WorldState, or replays break.
    //   - A result may not depend on seat order where the rules treat both sides equally.

    /// <summary>Stage 1. Turns what arrived into commands to obey. Built in T-005.</summary>
    public interface ICommandIntake
    {
        /// <summary>
        /// Sorts by accepted tick, seat, sequence, then takes each command in turn:
        /// not above the seat's LastSequence: drop it silently. Clients repeat commands on purpose, so this costs no rate.
        /// Otherwise it is new: LastSequence becomes its number, whatever happens next, so it is answered only once.
        /// Then it is refused with a reason, or accepted. Being over the rate limit is checked first.
        /// Dead heroes' commands are accepted. Later stages ignore them.
        /// <para>May change: every <see cref="SeatState"/>, <see cref="TickData.Commands"/>, <see cref="TickData.Rejections"/>.</para>
        /// </summary>
        /// <param name="world">The match. No hero changes here.</param>
        /// <param name="arrived">
        /// In any order. The server fills in seat and accepted tick, so a seat outside 0 to 5 or a tick
        /// after world.Tick is a bug in the caller and throws.
        /// </param>
        /// <param name="tick">Gets the accepted and the refused commands. A dropped one over the rate limit is one refusal, so they can be counted.</param>
        void Accept(WorldState world, IReadOnlyList<StampedCommand> arrived, TickData tick);
    }

    /// <summary>The orders and movement parts of stage 2. Built in T-006.</summary>
    public interface IMovementStage
    {
        /// <summary>
        /// Gives each command in <see cref="TickData.Commands"/> to the hero of its seat, in list order, so the last one wins.
        /// Move: order Move, goal at the aim. AttackTarget: order Attack with its target, no goal (combat decides).
        /// Stop: order None, no goal. Hold: order Hold, no goal. OrderTargetId is None for all but attacks. Dead heroes ignore it.
        /// Windups are left alone: combat sees the changed order and cancels.
        /// <para>May change: Order, OrderTargetId, MoveGoal, MoveRemainder.</para>
        /// </summary>
        void ApplyOrders(WorldState world, TickData tick);

        /// <summary>
        /// Walks each living hero toward its MoveGoal, then separates heroes that overlap and keeps them on the map.
        /// On arrival the goal becomes null, and a Move order becomes None. An Attack order stays.
        /// Without a goal a hero does not walk, but others can still push it.
        /// <para>May change: Position, MoveRemainder, Facing (while walking), MoveGoal and Order (on arrival).</para>
        /// </summary>
        void Move(WorldState world, TickData tick);
    }

    /// <summary>The attack parts of stage 2, and stage 3. Built in T-007.</summary>
    public interface ICombatStage
    {
        /// <summary>
        /// Runs before movement, for living heroes in seat order. In this order:
        /// an Attack order whose target is dead, missing or an ally becomes None, with no goal.
        /// A windup whose hero no longer has an Attack order on that same target is cancelled: no hit, no timer.
        /// With an Attack order and no windup: out of range sets MoveGoal to the target's position. In range clears it,
        /// and starts a windup if Tick has reached AttackReadyTick. While a windup runs, MoveGoal is null.
        /// <para>May change: Windup, MoveGoal, Facing (toward the target when starting), Order and OrderTargetId (target gone),
        /// cast ids, <see cref="TickData.Events"/> (AttackStarted, AttackCancelled). MoveGoal of a Move order is not touched.</para>
        /// </summary>
        void UpdateAttacks(WorldState world, TickData tick);

        /// <summary>
        /// Runs after movement. A windup of a living hero that started WindupTicks ago is released: Windup becomes null and
        /// AttackReadyTick becomes start plus period. Within range plus grace it adds a hit, otherwise a Miss event.
        /// <para>May change: Windup, AttackReadyTick, <see cref="TickData.Hits"/>, <see cref="TickData.Events"/> (Miss).</para>
        /// </summary>
        void ReleaseAttacks(WorldState world, TickData tick);

        /// <summary>
        /// Takes the hits in order of cast id, then target id, and removes HP, never below 0. A target already at 0 is skipped.
        /// A source at 0 is not: its hit was released, so two heroes can kill each other on one tick.
        /// <para>May change: Hp, the order of <see cref="TickData.Hits"/>, <see cref="TickData.Events"/> (Damage, with Lethal on the hit that kills).</para>
        /// </summary>
        void ResolveHits(WorldState world, TickData tick);
    }
}
