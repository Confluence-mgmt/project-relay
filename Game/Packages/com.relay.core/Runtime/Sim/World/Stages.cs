using System.Collections.Generic;

namespace Relay.Sim
{
    // One tick, in the order of SPEC section 05. The tick loop makes these calls, nothing else does.
    //
    //   1. Intake     ICommandIntake.Accept
    //      Expiry     the loop: HeroState.Expire for every hero. What ends on this tick is gone before anyone acts.
    //   2. Orders     IMovementStage.ApplyOrders
    //      Casts      ICastingStage.StartCasts        charges back, casts end or are cancelled, new casts begin, guards open
    //      Attacks    ICombatStage.UpdateAttacks      start, cancel or chase
    //      Reveal     the loop: whoever started an attack or a cast in brush (ruling R14)
    //      Dashes     ICastingStage.MoveDashes
    //      Movement   IMovementStage.Move             then pushes everyone apart, dashing heroes too
    //      Release    ICombatStage.ReleaseAttacks     windups that are done, from the new positions
    //                 ICastingStage.ReleaseCasts      strikes that land and shots that leave, from the new positions
    //      Reveal     the loop: whoever did so in brush, ranged basics included (ruling R39)
    //   3. Shots      IProjectileStage.FlyShots       adds their hits. A shot flies its first step on the tick it leaves
    //      Hits       ICombatStage.ResolveHits        all hits of the tick, in one order
    //   4. Close      the tick loop itself: for each hero without HP, clear Order, OrderTargetId, MoveGoal,
    //                 MoveRemainder, the route, Windup, Cast, BufferedCast and Guard. Shields, statuses and the damage buff
    //                 run out by themselves, cooldowns go on, and shots in the air stay. Then Tick goes up by one.
    //
    // Who may write the fields for abilities. "Loop" is Expire and the close.
    //
    //   Abilities            StartCasts
    //   Cast                 StartCasts, ResolveHits (only DashStopped, by a push), MoveDashes (only DashStopped, at a wall), loop
    //   BufferedCast         StartCasts, loop
    //   Guard                StartCasts opens it, ResolveHits uses it up, loop
    //   DamageBuff           ResolveHits, loop
    //   Shields, Statuses    ResolveHits, loop. New shields go in through HeroEffects.GiveShield, which keeps the
    //                        order, the limit of 30% of MaxHp and the ShieldGained event
    //   Projectiles          ReleaseCasts (FireShot), FlyShots (RememberHit, RemoveProjectile)
    //   FollowingShots       ReleaseAttacks (FireFollowingShot), FlyShots (moves and removes them)
    //   Windup               as before, and StartCasts when a guard cancels it
    //   Position             as before, and MoveDashes, ResolveHits (a push)
    //   Facing               as before, and StartCasts (toward the aim)
    //   BrushRevealEndTick   loop
    //   Route and what       Move, and WorldState.DropGates forgets them all
    //   belongs to it
    //
    // Everything after a hit is seen by the other stages on the next tick: a stun that lands on tick 40 cancels a cast in
    // StartCasts of tick 41, and a bonus from a block on tick 40 counts for what is released from tick 41 on.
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
        /// Cast verbs are accepted with any aim, also when the hero cannot cast: StartCasts answers that.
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
        /// Windups are left alone: combat sees the changed order and cancels. Cast verbs are skipped: they
        /// belong to StartCasts, and after the cast the hero goes on with the order it had.
        /// During a cast this works as always. A move ordered in the middle of R is walked after it, because R holds the hero. In the
        /// middle of Q it is walked at once (ruling R33).
        /// <para>May change: Order, OrderTargetId, MoveGoal, MoveRemainder.</para>
        /// </summary>
        void ApplyOrders(WorldState world, TickData tick);

        /// <summary>
        /// Walks each living hero toward its MoveGoal, around walls, then separates heroes that overlap. Nobody ends in a wall.
        /// A goal nobody can stand on leads to the nearest place. On arrival the goal becomes null, and a Move order becomes None.
        /// An Attack order stays. A Move order also ends when the hero gets no nearer because of heroes who stand in a row up to
        /// where its way ends, or when it made no progress for 30 ticks on which it could walk.
        /// Without a goal a hero does not walk, but others can still push it.
        /// The same goes for a hero whose <see cref="HeroState.CanWalk"/> is false. Its goal and order stay, even when it is there.
        /// The speed is <see cref="HeroEffects.WalkingSpeed"/>. Who walks during a cast does not turn: the facing stays on its aim (ruling R33).
        /// <para>May change: Position, MoveRemainder, Facing (while walking without a cast), MoveGoal and Order (when the walk is over), Route and what belongs to it.</para>
        /// </summary>
        void Move(WorldState world, TickData tick);
    }

    /// <summary>The cast parts of stage 2. Built in T-024.</summary>
    public interface ICastingStage
    {
        /// <summary>
        /// Runs after the orders and before the attacks, for all heroes in seat order. For each, in this order:
        /// <para>1. Charges: every one that is due by now comes back (see <see cref="AbilityState.NextChargeTick"/>). This is the
        /// only part for dead heroes. Everything below is for living ones.</para>
        /// <para>2. The running cast: on its ControlTick it is over and Cast becomes null. A stunned hero loses it if this tick is not
        /// past LastEffectTick (CastCancelled, no refund). A stun in the recovery changes nothing. A root sets DashStopped if the
        /// cast would move the hero on this tick (ruling R21).</para>
        /// <para>3. This hero's entries in <see cref="TickData.Commands"/>, in list order. A move or an attack order leaves
        /// BufferedCast alone. Any other first clears it (ruling R38). Then a cast is tried. The first of these that holds decides:
        /// nothing on that button: NoAbility. Before its UnlockTick: NotReady. Stunned, or rooted and it is E: Disabled.
        /// Another cast runs: it becomes BufferedCast in the last four ticks before the first one on which it could start, which is
        /// the control tick or its own NextCastTick, whichever is later (ruling R20). Earlier than that: Busy.
        /// A cast was accepted on this tick, or a basic is winding up and this has no guard: Busy.
        /// No charge, or more than four ticks before NextCastTick: NotReady. In those last four it becomes BufferedCast.
        /// Otherwise it is accepted.</para>
        /// <para>4. If BufferedCast is set and no cast runs or the hero is stunned, it is taken out and tried in the same way. So it may be kept again:
        /// a second E waits from tick 7, when the first gives control back, to tick 9.</para>
        /// <para>Accepting: a new cast id, one charge less, NextChargeTick and NextCastTick. The aim is the direction of the command's
        /// aim, or the old Facing when that is zero, and becomes the new Facing. A guard cancels a windup (AttackCancelled) and
        /// sets Guard to end at Tick plus WindowTicks. Cast is set only if ControlTick is above 0. Then the CastStarted event.</para>
        /// <para>May change: Abilities, Cast, BufferedCast, Guard, Windup, Facing, cast ids, <see cref="TickData.CastRefusals"/>,
        /// <see cref="TickData.Events"/> (CastStarted, CastCancelled, AttackCancelled).</para>
        /// </summary>
        void StartCasts(WorldState world, TickData tick);

        /// <summary>
        /// Moves each living hero by <see cref="DashDef.StepOn"/> for its cast, unless DashStopped is set.
        /// <see cref="ITerrain.StopOf"/> says how far it gets. When that is not the whole step, DashStopped is set: the dash is over,
        /// even if someone pushes the hero clear of the wall. Overlaps with other heroes are left for Move, which comes next.
        /// <para>May change: Position, Cast (only DashStopped).</para>
        /// </summary>
        void MoveDashes(WorldState world, TickData tick);

        /// <summary>
        /// Everything that leaves a cast of a living hero on this tick, from where it stands now and along the aim of its cast.
        /// A strike adds one hit for each living enemy in range and angle, in seat order, also when it is none.
        /// A shot is <see cref="WorldState.FireShot"/>. Both give one CastReleased event.
        /// <para>May change: Projectiles (new ones), <see cref="TickData.Hits"/>, <see cref="TickData.Events"/> (CastReleased).</para>
        /// </summary>
        void ReleaseCasts(WorldState world, TickData tick);
    }

    /// <summary>The first part of stage 3. Built in T-025. Shots that follow came with T-042.</summary>
    public interface IProjectileStage
    {
        /// <summary>
        /// Flies every shot from PositionAt(Tick) to PositionAt(Tick + 1), against heroes who move from their
        /// <see cref="TickData.StartPositions"/> to their Position at the same time. That includes the tick a shot is fired.
        /// It touches a living hero of its TargetTeam at half its width plus the hero's radius. Nobody is hit twice by one shot.
        /// It ends at terrain (<see cref="ITerrain.StopsShot"/>, a hit at that very moment still counts), at its range, or at its
        /// first hit when it does not pierce. Heroes touched at the same time: the lowest entity id is first.
        /// Whether a hit is blocked, or its target dies of an earlier hit on this tick, makes no difference to the shot.
        /// <para>Then every shot that follows, one tick toward where its target is now, against the target's own move. It has no
        /// width, so it touches at the target's radius. It gives up, with a Miss event, when its target is dead or not seen after
        /// this tick's movement, when terrain stops it first, and at the end of its last tick (<see cref="FollowingShot.LifeTicks"/>).
        /// The living heroes of its owner's team see for it, and its owner also when dead.
        /// A guard judges it by where it was when the tick began, which is the way it has been coming.</para>
        /// <para>A hero who teleported on this tick was in its new place all along (<see cref="TickData.SweptFrom"/>).</para>
        /// <para>May change: Projectiles (HitIds, removing), FollowingShots (Place, removing), <see cref="TickData.Hits"/>,
        /// <see cref="TickData.Events"/> (Miss).</para>
        /// </summary>
        void FlyShots(WorldState world, TickData tick);
    }

    /// <summary>The attack parts of stage 2, and the hits of stage 3. Built in T-007. Guards, shields and statuses came with T-026.</summary>
    public interface ICombatStage
    {
        /// <summary>
        /// Runs before movement, for living heroes in seat order. In this order:
        /// an Attack order whose target is dead, missing or an ally becomes None, with no goal.
        /// A windup whose hero no longer has an Attack order on that same target is cancelled: no hit, no timer.
        /// With an Attack order and no windup: out of range sets MoveGoal to the target's position. In range clears it,
        /// and starts a windup if Tick has reached AttackReadyTick and no BufferedCast waits (ruling R20): that cast comes first,
        /// and a windup would get it refused. While a windup runs, MoveGoal is null.
        /// During a Cast that lets the hero walk no windup starts, and the rest of the above goes on: it follows its target (ruling R33).
        /// A hero that is stunned or held by its Cast is left out of all of the above and keeps its order and goal.
        /// Only a windup it still has is cancelled.
        /// <para>May change: Windup, MoveGoal, Facing (toward the target when starting), Order and OrderTargetId (target gone),
        /// cast ids, <see cref="TickData.Events"/> (AttackStarted, AttackCancelled). MoveGoal of a Move order is not touched.</para>
        /// </summary>
        void UpdateAttacks(WorldState world, TickData tick);

        /// <summary>
        /// Runs after movement. A windup of a living hero that started WindupTicks ago is released: Windup becomes null and
        /// AttackReadyTick becomes start plus period. A ranged basic then sends its shot, wherever the target is by now.
        /// A blow adds a hit within range plus grace, otherwise a Miss event. The hit carries AttackerBp and ToSource.
        /// <para>May change: Windup, AttackReadyTick, FollowingShots (new ones), <see cref="TickData.Hits"/>, <see cref="TickData.Events"/> (Miss).</para>
        /// </summary>
        void ReleaseAttacks(WorldState world, TickData tick);

        /// <summary>
        /// Takes the hits in order of time, then cast id, then target id, and removes HP, never below 0. A target already at 0 is
        /// skipped. A source at 0 is not: its hit was released, so two heroes can kill each other on one tick.
        /// <para>For each hit: work out the damage once. If the target has a Guard and ToSource is within its angle,
        /// the guard is used up, the damage becomes a DamageBuff (it replaces an old one, and less than one step gives none),
        /// there is a Blocked event, and nothing else of the hit happens. Otherwise shields take it in list order, then HP.
        /// Then, if the target lives: the execute, and if it still lives the status and the push.</para>
        /// <para>A status with the same kind, source and amount as one the target has only moves its end, never earlier.
        /// Any other is added. A push moves the target up to <see cref="ITerrain.StopOf"/> and sets DashStopped if its Cast moves it on this tick (ruling R21).</para>
        /// <para>May change: Hp, Shields, Statuses, Guard, DamageBuff, Position and Cast (a push), the order of
        /// <see cref="TickData.Hits"/>, <see cref="TickData.Events"/> (Damage, with Lethal on the hit that kills, Blocked,
        /// ShieldGained, ShieldDamaged, StatusApplied, Executed).</para>
        /// </summary>
        void ResolveHits(WorldState world, TickData tick);
    }
}
