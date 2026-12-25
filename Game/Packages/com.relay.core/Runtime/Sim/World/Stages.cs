using System.Collections.Generic;

namespace Relay.Sim
{
    // One tick, in the order of SPEC section 05. The tick loop makes these calls, nothing else does.
    //
    //   1. Intake     ICommandIntake.Accept
    //      Expiry     the loop: HeroState.Expire for every hero. What ends on this tick is gone before anyone acts.
    //      Return *   IEconomyStage.ReturnHeroes      the dead whose time has come. They obey orders on this tick already
    //      Shop *     IEconomyStage.Trade             buys and sells, in the order of the seats
    //      Recall *   IRecallStage.Arrive             whoever has stood long enough is home, before anyone acts
    //      Waves *    ILaneStage.SpawnWaves           the new ones act on this tick already
    //      Specs *    ISpecStage.Choose               the choices, then the loop makes every sheet that has changed
    //   2. Orders     IMovementStage.ApplyOrders
    //      Taunts     ISpecStage.Taunt                in place of the orders of whoever is taunted
    //      Casts      ICastingStage.StartCasts        charges back, casts end or are cancelled, new casts begin, guards open
    //      Recall *   IRecallStage.Start              begins, and ends for whoever has a new order or cast
    //      Smith *    ISmithStage.Halt                whoever presses F at him stands still
    //      Attacks    ICombatStage.UpdateAttacks      start, cancel or chase
    //      Reveal     the loop: whoever started an attack or a cast in brush (ruling R14)
    //      Dashes     ICastingStage.MoveDashes
    //      Trail      ISpecStage.Run                  a faster walk for this tick
    //      Movement   IMovementStage.Move             then dashes land, and everyone who overlaps is pushed apart
    //      Lanes *    ILaneStage.Act                  minions and structures decide, walk, strike and shoot
    //      Camps *    ICampStage.Act                  the same for the jungle
    //      Smith *    ISmithStage.Strike              comes, winds up and goes. His waves leave, and those that were thrown back
    //      Release    ICombatStage.ReleaseAttacks     windups that are done, from the new positions
    //                 ICastingStage.ReleaseCasts      strikes that land and shots that leave, from the new positions
    //      Reveal     the loop: whoever did so in brush, ranged basics included (ruling R39)
    //   3. Shots      IProjectileStage.FlyShots       adds their hits. A shot flies its first step on the tick it leaves
    //      Fountain * IEconomyStage.RunFountains      heals, and adds its hits
    //      Hits       ICombatStage.ResolveHits        all hits of the tick, in one order. Deaths are in TickData.Deaths
    //   4. Recall *   IRecallStage.AfterHits          ends for whoever was hurt, held or pushed
    //      Help *     ILaneStage.AfterHits            minions and structures see who hurt an ally
    //      Camps *    ICampStage.AfterHits            what a killed camp gives back
    //      Smith *    ISmithStage.Claim               claims end, break and start
    //      Rewards *  IEconomyStage.Settle            gold, death times, then levels
    //      Heads *    ISpecStage.Settle               what a kill and a death do to specs
    //      End *      IEndingStage.Judge              has someone won
    //      Close      the tick loop itself: for each hero without HP, clear Order, OrderTargetId, MoveGoal,
    //                 MoveRemainder, the route, Windup, Cast, BufferedCast, Guard, Mark and Trail. Shields, statuses and the damage buff
    //                 run out by themselves, cooldowns go on, and shots in the air stay. Fallen gates open the way
    //                 (WorldState.DropGates), dead minions leave the list. Then Tick goes up by one.
    //
    // Those with a star only run in a match with a MatchField. A match without one has heroes and nothing else.
    // Once WorldState.IsOver nothing runs any more, only Tick goes on.
    //
    // Who may write the fields for abilities. "Loop" is Expire and the close.
    //
    //   Abilities            StartCasts
    //   Cast                 StartCasts, ResolveHits (only DashStopped, by a push or a block), MoveDashes (only DashStopped, at a
    //                        wall or a hero, and StartTick when a charge hits), UpdateAttacks (an attack ends a freed brace), loop
    //   BufferedCast         StartCasts, loop
    //   WaitingClaim         the Smith's Halt
    //   Spec, Memory         ISpecStage. ReleaseAttacks and StartCasts (the arrow after a leap), ReleaseCasts (a shout) and ResolveHits write in Memory through SpecRules
    //   Guard                The Smith's Halt closes a held one. StartCasts opens it, and closes it when a stun cancels its cast (ruling R66), ResolveHits uses it up, loop
    //   DamageBuff           ResolveHits, loop. ReturnHeroes too, as everything a hero had on it
    //   SpeedBuff            ResolveHits (a block with a HasteDef), loop, ReturnHeroes
    //   NextBasic            StartCasts gives it, ReleaseAttacks uses it up, loop (not during a windup), ReturnHeroes
    //   Mark                 ResolveHits, loop
    //   Trail                StartCasts, MoveDashes (where the target is), ReleaseCasts, loop
    //   Shields, Statuses    ResolveHits, loop. New shields go in through HeroEffects.GiveShield, which keeps the
    //                        order, the limit of 30% of MaxHp and the ShieldGained event
    //   Ramparts             StartCasts (the seam), loop (those that fall)
    //   Beacons, Resonances  StartCasts (a new one, and the jump that uses a beacon up), loop (those that are over)
    //   Projectiles          ReleaseCasts and the Smith (FireShot), FlyShots (RememberHit, RemoveProjectile)
    //   FollowingShots       ReleaseAttacks (FireFollowingShot), FlyShots (moves and removes them)
    //   Windup               as before, and StartCasts when a guard cancels it
    //   Position             as before, and MoveDashes, ResolveHits (a push)
    //   Facing               as before, and StartCasts (toward the aim)
    //   BrushRevealEndTick   loop
    //   Route and what       Move, and WorldState.DropGates forgets them all
    //   belongs to it
    //   Experience, Level    Settle. Hp goes up with them (HeroState.Gain)
    //   Bag                  Trade, and ReturnHeroes and Settle, after which nothing can be taken back. Hp goes with it (HeroState.Trade)
    //   ImmuneEndTick        ReturnHeroes, Settle
    //   RecallStartTick      Recall, and the Smith when a claim takes its place. Recall also moves the hero home and takes away its order and BufferedCast when it starts
    //
    // And the units. "Lanes", "Camps" and "Ending" are all calls of that stage.
    //
    //   Minions              Lanes: everything. ResolveHits: State (Hit). Loop: StartPlace, removing the dead
    //   Structures           Lanes: State and CastId. ResolveHits: State (Hit)
    //   Camps                Camps: everything. ResolveHits: State (Hit). Loop: StartPlace
    //   FallenGates          loop
    //   Status               Ending
    //   SmithMemory          the Smith's own stage. ResolveHits: when a hero blocks his wave
    //   LanesMemory and      each its own stage. New fields for it go in there, or into MinionPath and CampPath, and not
    //   the other three      into the shared types
    //   Hp of a hero         down only in ResolveHits. Up there too, by TickData.Heals after all hits, and in ReturnHeroes, RunFountains, Settle and the camps' AfterHits
    //
    // How a unit hurts someone: it takes a cast id when its attack starts, keeps it in CastId, and on release adds a PendingHit
    // or calls WorldState.FireShot or FireFollowingShot. Never lower HP in any other way: ResolveHits is where guards, shields,
    // immunity, events and deaths are.
    //
    // Everything after a hit is seen by the other stages on the next tick: a stun that lands on tick 40 cancels a cast in
    // StartCasts of tick 41, and a bonus from a block on tick 40 counts for what is released from tick 41 on.
    //
    // Rules for every stage:
    //   - Change only the fields its comment names. Read anything.
    //   - Loop over arrays and lists by index, never over a dictionary or hash set.
    //   - Minions, Structures and Camps hold structs: change world.Minions[i], not a copy of it.
    //   - Keep nothing in the stage object. What the next tick needs belongs in WorldState, or replays break. The one exception
    //     is working memory that saves an allocation and is emptied before each use: its field is readonly and is called _work...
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
        /// <para>Who is in the middle of a dash has no body: it neither pushes nor is pushed (ruling R69). On the tick of its last step, or when it is
        /// stopped (<see cref="TickData.Landing"/>), it takes the nearest free place on the line of its dash, further on if both ways are equally far, and those who stand
        /// there do not move. That comes before anyone walks. With no free place on that line, up against a wall, he takes the nearest one to a side. Only when there is none either, or two land in each other, they are separated as always, and so is everyone from the next tick on.</para>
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
        /// past LastEffectTick (CastCancelled, no refund), and with it the guard that this cast opened (ruling R66). Stopped in the middle of a dash it comes down (ruling R69). A stun in the recovery changes nothing. A root sets DashStopped if the
        /// cast would move the hero on this tick (ruling R21).</para>
        /// <para>3. This hero's entries in <see cref="TickData.Commands"/>, in list order. A move or an attack order leaves
        /// BufferedCast alone. Stop and hold clear it (ruling R38), and so does another cast, unless that one is refused. The first of these that holds decides about a cast:
        /// nothing on that button: NoAbility. Below its FromLevel: NotReady. Then <see cref="KeptCasts.WhyNot"/>: it is refused, or it is cast now if nothing is in
        /// its way, or it becomes BufferedCast. It waits through all of his own running cast, but only through the last four ticks of a stun, a root or the time before
        /// NextCastTick (rulings R20 and R73), and never for a charge that would not be back by then. The second of two casts on one tick waits for the next tick.</para>
        /// <para>4. If BufferedCast is set it is tried again (<see cref="KeptCasts.WhyNoLonger"/>): it starts, goes on waiting, or is refused, for instance because a
        /// stun came after the press.</para>
        /// <para>Accepting: a new cast id, one charge less, NextChargeTick and NextCastTick. The aim is the direction of the command's
        /// aim, or the old Facing when that is zero, and becomes the new Facing. Any cast cancels a windup (AttackCancelled), which costs no
        /// time: AttackReadyTick stays. A guard sets Guard to end at Tick plus WindowTicks. Cast is set only if ControlTick is above 0. Then the CastStarted event.</para>
        /// <para>May change: Abilities, Cast, BufferedCast, Guard, Windup, Facing, cast ids, <see cref="TickData.Landing"/>, <see cref="TickData.CastRefusals"/>,
        /// <see cref="TickData.Events"/> (CastStarted, CastCancelled, AttackCancelled).</para>
        /// </summary>
        void StartCasts(WorldState world, TickData tick);

        /// <summary>
        /// <para>First the walls of this tick rise (<see cref="Ramparts"/>): a CastReleased event, a hit for each enemy near the line, whoever stands there is put
        /// aside, and <see cref="TickData.Terrain"/> has them from now on. Nobody else ever gets into one: walks, dashes and pushes stop at it.</para>
        /// Moves each living hero by <see cref="DashDef.StepOn"/> for its cast, unless DashStopped is set.
        /// <see cref="ITerrain.StopOf"/> says how far it gets. When that is not the whole step, DashStopped is set: the dash is over,
        /// even if someone pushes the hero clear of the wall. It goes through heroes. Where it comes down is up to Move, which comes next.
        /// <para>A dash with a <see cref="DashDef.Hit"/> also ends where it touches the first living enemy hero in front of it. That adds one
        /// hit, at the moment of the touch, and a CastReleased event, and its recovery starts (ruling R71). Whom it runs into in the air
        /// stops there too. One that
        /// <see cref="DashDef.StopsAtBodies"/> ends at any living hero in front of it and does nothing to him (ruling R70). All dashes of the tick are worked out at once, so two who charge each
        /// other both hit. Everybody else stands where the tick found him.</para>
        /// <para>May change: Position, Cast (DashStopped, and StartTick after a charge has hit), <see cref="TickData.Hits"/>, <see cref="TickData.Events"/> (CastReleased).</para>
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
        /// It touches a living hero of its TargetTeam (of both when that is null) at half its width plus the hero's radius. Nobody is hit twice by one shot.
        /// It ends at terrain (<see cref="ITerrain.StopsShot"/>, a hit at that very moment still counts), at its range, or at its
        /// first hit when it does not pierce. Heroes touched at the same time: the lowest entity id is first, but in a shot for both teams the nearest.
        /// Whether a hit is blocked, or its target dies of an earlier hit on this tick, makes no difference to the shot.
        /// <para>Then every shot that follows, one tick toward where its target is now, against the target's own move. It has no
        /// width, so it touches at the target's radius. It gives up, with a Miss event, when its target is dead or not seen after
        /// this tick's movement, when terrain stops it first, and at the end of its last tick (<see cref="FollowingShot.LifeTicks"/>).
        /// Its target may be anyone. <see cref="TeamSight"/> sees for it, and a hero who fired it also when dead.
        /// A structure is terrain too: that does not stop a shot meant for it, or one that is just leaving it.
        /// A guard judges it by where it was when the tick began, which is the way it has been coming.</para>
        /// <para>A hero who teleported on this tick was in its new place all along (<see cref="TickData.SweptFrom"/>).</para>
        /// <para>May change: Projectiles (HitIds, removing), FollowingShots (Place, removing), <see cref="TickData.Hits"/>,
        /// <see cref="TickData.Events"/> (Miss).</para>
        /// </summary>
        void FlyShots(WorldState world, TickData tick);
    }

    /// <summary>The way home. The rules are in <see cref="RecallStage"/>. Built in T-080.</summary>
    public interface IRecallStage
    {
        /// <summary>
        /// Heroes whose time is up are at their own place in the fountain, by <see cref="TickData.Teleport"/>. They obey orders on this tick already.
        /// <para>May change: RecallStartTick, Facing, what a teleport changes, <see cref="TickData.Announcements"/> (RecallEnded).</para>
        /// </summary>
        void Arrive(WorldState world, TickData tick);

        /// <summary>
        /// After orders and casts, so it knows which casts started. In list order: a recall starts, unless the hero is stunned or rooted (refused as
        /// Disabled) or in a cast that holds it (Busy). A held block does not hold it: it ends (CastCancelled, ruling R120). While one runs, another press does nothing. Any other order that was accepted ends it, and so does a
        /// cast that started on this tick.
        /// <para>May change: RecallStartTick, Order, OrderTargetId, LostTargetId, MoveGoal, BufferedCast, Cast (the rest of a brace, or a held block with its Guard), <see cref="TickData.CastRefusals"/>,
        /// <see cref="TickData.Announcements"/> (RecallStarted, RecallEnded).</para>
        /// </summary>
        void Start(WorldState world, TickData tick);

        /// <summary>
        /// Ends it for whoever died, lost HP or shield (as with every push), or is stunned or rooted now.
        /// <para>May change: RecallStartTick, <see cref="TickData.Announcements"/> (RecallEnded).</para>
        /// </summary>
        void AfterHits(WorldState world, TickData tick);
    }

    /// <summary>Everything on the roads. The rules are in Sim/Lanes. Built in T-051.</summary>
    public interface ILaneStage
    {
        /// <summary>
        /// The waves of this tick (<see cref="WaveSchedule"/>, <see cref="WaveLineUp"/>, <see cref="WorldState.SpawnMinion"/>).
        /// The Smith's rams join the wave of their team and road (<see cref="SmithState.ExtraRams"/>).
        /// <para>May change: Minions (new ones), LanesMemory, <see cref="TickData.Announcements"/>.</para>
        /// </summary>
        void SpawnWaves(WorldState world, TickData tick);

        /// <summary>
        /// After the heroes have moved. One list of units for all, then <see cref="MinionState.Act"/> and <see cref="StructureState.Act"/> once for
        /// everyone, then the walks. It must run for every unit on every tick, because hits throw on a unit that has not acted.
        /// <para>May change: Minions, Structures (State, CastId), new shots, LanesMemory, cast ids, <see cref="TickData.Hits"/>,
        /// <see cref="TickData.Events"/> (AttackStarted, AttackCancelled, Miss), <see cref="TickData.Announcements"/>.</para>
        /// </summary>
        void Act(WorldState world, TickData tick);

        /// <summary>
        /// <see cref="MinionState.SeeAllyHurt"/> and the same of the structures, for each hero who hurt a hero: the Damage and ShieldDamaged
        /// events of this tick. Not for those who died on it.
        /// <para>May change: Minions and Structures (State), LanesMemory.</para>
        /// </summary>
        void AfterHits(WorldState world, TickData tick);
    }

    /// <summary>The jungle. The rules are in Sim/Camps. Built in T-052.</summary>
    public interface ICampStage
    {
        /// <summary>
        /// After the heroes have moved. <see cref="CampState.Act"/> once for every camp on every tick, also while it is away, and then its walk.
        /// <para>May change: Camps, new shots, CampsMemory, cast ids, <see cref="TickData.Hits"/>, <see cref="TickData.Events"/>
        /// (AttackStarted, AttackCancelled, Miss), <see cref="TickData.Announcements"/>.</para>
        /// </summary>
        void Act(WorldState world, TickData tick);

        /// <summary>
        /// The HP for whoever killed a camp, from <see cref="TickData.Deaths"/>. With a <see cref="UnitDeath.RivalId"/> each of the two gets half.
        /// The gold is up to the economy.
        /// <para>May change: Hp of living heroes (up to MaxHp), Camps, CampsMemory, <see cref="TickData.Announcements"/>.</para>
        /// </summary>
        void AfterHits(WorldState world, TickData tick);
    }

    /// <summary>Skill trees: the choices of a match, and what specs do besides hits (docs/design/TREES.md). The rules are in Sim/Choices and Sim/Specs.</summary>
    public interface ISpecStage
    {
        /// <summary>
        /// Before orders, casts and the sheets of the tick: the clock of the choices, then the picks, then who begins to play with one. That waits for the end of a cast, and
        /// the dead are no exception.
        /// <para>May change: <see cref="WorldState.Choices"/>, a hero's spec and with it Hp, HighestMaxHp and Abilities, Cast (one that is over), <see cref="TickData.ChoiceRefusals"/>.</para>
        /// </summary>
        void Choose(WorldState world, TickData tick);

        /// <summary>
        /// After orders, before casts, in every match. Whoever is taunted gets the one who taunted him as his order. It ends when that one falls or gets out of sight.
        /// <para>May change: Order, OrderTargetId, LostTargetId, WaitingClaim, Statuses (taunts), Memory (the taunt).</para>
        /// </summary>
        void Taunt(WorldState world, TickData tick);

        /// <summary>Before everyone moves, in every match. Whoever is on a <see cref="UpgradeId.BloodTrail"/> runs faster on this tick.
        /// <para>May change: SpeedBuff.</para></summary>
        void Run(WorldState world, TickData tick);

        /// <summary>
        /// After <see cref="IEconomyStage.Settle"/>, which says who had a part in which kill: heads, buttons that are ready again, and what a death takes.
        /// <para>May change: Abilities, Memory.</para>
        /// </summary>
        void Settle(WorldState world, TickData tick);
    }

    /// <summary>The Smith in the middle of the map. The rules are in Sim/Smith, and T-069 put him into the match.</summary>
    public interface ISmithStage
    {
        /// <summary>
        /// After orders, casts and recalls. Whoever presses F within reach while he kneels stands still, as with a stop order, so that nobody walks out of
        /// his own claim. Nothing happens to someone who is stunned, held by a cast, or has a later order on this tick.
        /// <para>A press in the last four ticks before he can be claimed waits for that (ruling R27).</para>
        /// <para>May change: WaitingClaim, Order, OrderTargetId, LostTargetId, MoveGoal, BufferedCast, Cast (the rest of a brace, or a block that is held) and with it Guard, RecallStartTick,
        /// <see cref="TickData.Claiming"/>, <see cref="TickData.Events"/> (CastCancelled),
        /// <see cref="TickData.Announcements"/> (RecallEnded).</para>
        /// </summary>
        void Halt(WorldState world, TickData tick);

        /// <summary>
        /// After everyone has moved and before shots fly. <see cref="SmithState.Strike"/> on every tick on which he is here, warns or comes.
        /// <para>May change: SmithMemory, Projectiles (new ones), cast ids, <see cref="TickData.SmithEvents"/>.</para>
        /// </summary>
        void Strike(WorldState world, TickData tick);

        /// <summary>
        /// After all hits. <see cref="SmithState.Claim"/> with what everyone did and suffered on this tick.
        /// <para>May change: SmithMemory, <see cref="TickData.SmithEvents"/>.</para>
        /// </summary>
        void Claim(WorldState world, TickData tick);
    }

    /// <summary>Gold, experience, fountains, death and return. The rules are in Sim/Match and <see cref="FountainRules"/>. Built in T-053.</summary>
    public interface IEconomyStage
    {
        /// <summary>
        /// Heroes whose waiting time is over are back at their fountain, with full HP and nothing left on them.
        /// Use <see cref="TickData.Teleport"/>.
        /// <para>May change: everything of a hero that comes back, EconomyMemory, <see cref="TickData.Announcements"/>.</para>
        /// </summary>
        void ReturnHeroes(WorldState world, TickData tick);

        /// <summary>
        /// What players buy, sell and take back (docs/design/ITEMS.md), at their own fountain or while they are dead. Numbers count from this tick on.
        /// <para>May change: Bag and Hp of heroes, <see cref="TickData.ShopRefusals"/>.</para>
        /// </summary>
        void Trade(WorldState world, TickData tick);

        /// <summary>
        /// Both fountains, before the hits of the tick. Damage is a hit that cannot be blocked, with the core of that team as its source.
        /// Heals heroes only: minions never come back, so <see cref="MinionState"/> knows no healing.
        /// <para>May change: Hp of living heroes (up only), cast ids, <see cref="TickData.Hits"/>, <see cref="TickData.Announcements"/>.</para>
        /// </summary>
        void RunFountains(WorldState world, TickData tick);

        /// <summary>
        /// Pays for everyone in <see cref="TickData.Deaths"/> and for the pieces that the Damage events broke out of gates, notes when dead heroes return, and only then changes levels, which count from
        /// the next tick (SPEC section 38).
        /// <para>May change: Experience, Level and Hp of heroes, ImmuneEndTick, EconomyMemory, <see cref="TickData.Announcements"/>.</para>
        /// </summary>
        void Settle(WorldState world, TickData tick);
    }

    /// <summary>The end of the match. The rules are in <see cref="MatchResult"/> and <see cref="RingProgress"/>. Built in T-054.</summary>
    public interface IEndingStage
    {
        /// <summary>
        /// The last word of the tick, after all rewards. It reads the structures and who stands in the ring, and never changes them.
        /// <para>May change: <see cref="WorldState.Status"/>, EndingMemory, <see cref="TickData.Announcements"/>.</para>
        /// </summary>
        void Judge(WorldState world, TickData tick);
    }

    /// <summary>The attack parts of stage 2, and the hits of stage 3. Built in T-007. Guards, shields and statuses came with T-026.</summary>
    public interface ICombatStage
    {
        /// <summary>
        /// Runs before movement, for living heroes in seat order. In this order:
        /// an Attack order whose target is seen dead, leaving or going home becomes None, with no goal. One whose target the team does not see
        /// any more becomes a Move to where it was last seen, and an Attack again when it is seen before the hero is there (ruling R63).
        /// A windup on anyone else than the target, or the one that was just lost, is cancelled: no hit, no timer. So it goes on
        /// without its Attack order when the target only got out of sight (ruling R64).
        /// With an Attack order and no windup: out of range sets MoveGoal to the target's position. In range clears it,
        /// and starts a windup if Tick has reached AttackReadyTick and no BufferedCast waits (ruling R20): that cast comes first,
        /// and a windup would get it refused. While a windup runs, MoveGoal is null. Only a hero with a blow steps after a hero who got out of
        /// its reach, as straight as the walls allow and never into anyone or into the reach of a hostile gate. Out of sight to where he was last seen.
        /// During a Cast that lets the hero walk no windup starts, and the rest of the above goes on: it follows its target (ruling R33).
        /// A hero that is stunned or held by its Cast is left out of all of the above and keeps its order and goal.
        /// Only a windup it still has is cancelled.
        /// <para>May change: Windup, MoveGoal, Facing (toward the target when starting), Order, OrderTargetId, LostTargetId
        /// and TargetSeenAt (target gone, lost or seen again),
        /// cast ids, <see cref="TickData.Events"/> (AttackStarted, AttackCancelled). MoveGoal of a Move order is not touched.</para>
        /// </summary>
        void UpdateAttacks(WorldState world, TickData tick);

        /// <summary>
        /// Runs after movement. A windup of a living hero whose Ticks are over is released: Windup becomes null and
        /// AttackReadyTick becomes start plus the period that he has now, and Pace what is left over of it. A ranged basic then sends its shot, wherever the target is by now.
        /// A blow adds a hit within range plus grace, otherwise a Miss event. The hit carries AttackerBp and ToSource.
        /// Before that it looks once more who is still seen, because everyone has moved.
        /// <para>May change: Windup, AttackReadyTick, Pace, Order, OrderTargetId, LostTargetId, TargetSeenAt, MoveGoal, FollowingShots (new ones), <see cref="TickData.Hits"/>, <see cref="TickData.Events"/> (Miss).</para>
        /// </summary>
        void ReleaseAttacks(WorldState world, TickData tick);

        /// <summary>
        /// Takes the hits in order of time, then cast id, then target id, and removes HP, never below 0. A target already at 0 is
        /// skipped, and so is a hero before its ImmuneEndTick. A source at 0 is not: its hit was released, so two heroes can kill each other on one tick.
        /// <para>For each hit on a hero: work out the damage once. If it can be blocked, the target has a Guard and ToSource is within its
        /// angle, the guard is used up unless it is held, the damage becomes a DamageBuff if a hero dealt it (it replaces an old one, and less than one step
        /// gives none), there is a Blocked event, and nothing else of the hit happens. Otherwise shields take it in list order, then HP.
        /// Then, if the target lives: the execute, and if it still lives the status and the push.</para>
        /// <para>Behind a guard with a <see cref="GuardDef.LaterTakenBp"/>, only the first hit is stopped. Later ones from its front do less, and so does from the
        /// start whatever no guard stops.</para>
        /// <para>The Smith's strike is blocked from every side, breaks a seal and is rewarded like the hit of a hero. A return takes a share of the most HP,
        /// never the last one, and gives nothing to whoever blocks it (<see cref="SmithWaves"/>).</para>
        /// <para>A status with the same kind, source and amount as one the target has only moves its end, never earlier.
        /// Any other is added. A push moves the target up to <see cref="ITerrain.StopOf"/> and sets DashStopped if its Cast moves it on this tick (ruling R21).</para>
        /// <para>Minions, structures and camps take their hits by their own rules: <see cref="MinionState.Hit"/>, <see cref="StructureState.Hit"/>
        /// (escort, immunity) and <see cref="CampState.Hit"/>, which only heroes in its ring hurt. After all hits, a camp whose attack was
        /// blocked kneels (<see cref="CampState.Break"/>). There is a Damage event if any HP was lost, and nothing for
        /// statuses, pushes and executes. A camp that wakes is announced here (CampWoke). What a team sees of a camp is looked up before the
        /// first hit, so nobody loses it by dying on this tick.</para>
        /// <para>Everyone who dies is added to <see cref="TickData.Deaths"/>.</para>
        /// <para>May change: Hp, Shields, Statuses, Guard, DamageBuff, Position and Cast (a push), State of units, the order of
        /// <see cref="TickData.Hits"/>, <see cref="TickData.Deaths"/>, <see cref="TickData.Announcements"/> (CampWoke), <see cref="TickData.Events"/> (Damage, with Lethal on the hit that kills, Blocked,
        /// ShieldGained, ShieldDamaged, StatusApplied, Executed).</para>
        /// </summary>
        void ResolveHits(WorldState world, TickData tick);
    }
}
