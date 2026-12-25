using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// What the stages of one tick hand to each other and to the outside. Use a new one for every tick.
    /// It is not part of the checksum: nothing here may matter to the next tick.
    /// </summary>
    public sealed class TickData
    {
        /// <summary>
        /// Who moved further than this in one tick was not walking, dashing or pushed, but put somewhere else. The fastest dash
        /// so far, Vex's leap, makes 750 mm. A later hero can be faster than this: the way back of Vex's Shade can exceed 2 m a tick. It
        /// must then be told apart from a teleport in another way.
        /// </summary>
        public const int TeleportMm = 2_000;

        private static readonly SightMap NothingInTheWay = new SightMap(Array.Empty<MapRect>(), Array.Empty<MapRect>());

        /// <summary>For tests of one stage that needs neither the terrain nor the start positions.</summary>
        public TickData()
        {
            Terrain = OpenTerrain.Instance;
            Sight = NothingInTheWay;
            StartPositions = Array.Empty<Vec2>();
        }

        /// <summary>Make it before anything moves.</summary>
        /// <param name="sight">Without one there are no sight walls and no brush. How far a hero sees still counts.</param>
        /// <param name="field">The places of a match with minions and camps, null in a match without them.</param>
        public TickData(WorldState world, ITerrain terrain, SightMap? sight = null, MatchField? field = null)
        {
            Field = field;
            Terrain = terrain;
            Sight = sight ?? NothingInTheWay;
            StartPositions = Array.ConvertAll(world.Heroes, h => h.Position);
        }

        /// <summary>What stops walks, dashes, pushes and shots on this tick. A rampart that rises changes it for the rest of the tick.</summary>
        public ITerrain Terrain { get; internal set; }

        /// <summary>What hides heroes from each other on this tick.</summary>
        public SightMap Sight { get; }

        /// <summary>Roads, gates, camps and fountains. Never null in the stages of lanes, camps, economy and ending.</summary>
        public MatchField? Field { get; }

        /// <summary>
        /// Where each hero stood when the tick began, by seat. A hero moves from there to its Position during the tick,
        /// and shots are swept against that.
        /// </summary>
        public Vec2[] StartPositions { get; }

        /// <summary>
        /// Where a shot finds this hero at the start of the tick: its start position, or where it is now if it teleported. Between
        /// the two places it never was, so nothing may hit it there.
        /// </summary>
        public Vec2 SweptFrom(HeroState hero)
        {
            Vec2 start = StartPositions[hero.Seat];
            return Ranges.InRange(start, hero.Position, TeleportMm) ? start : hero.Position;
        }

        /// <summary>The same for anyone.</summary>
        public Vec2 SweptFrom(in UnitInfo unit)
        {
            Vec2 start = unit.IsHero ? StartPositions[unit.Id - EntityIds.FirstHero] : unit.StartPlace;
            return Ranges.InRange(start, unit.Place, TeleportMm) ? start : unit.Place;
        }

        /// <summary>
        /// Puts a hero somewhere else, whatever the distance: no shot hits it on a way it never made (ruling R37). Its goal and route are
        /// forgotten.
        /// </summary>
        public void Teleport(HeroState hero, Vec2 place)
        {
            hero.Position = place;
            hero.MoveRemainder = default;
            hero.MoveGoal = null;
            hero.ForgetRoute();
            StartPositions[hero.Seat] = place;
        }

        /// <summary>Written by stage 1: the accepted commands, in the order to obey them.</summary>
        public List<StampedCommand> Commands { get; } = new List<StampedCommand>();

        /// <summary>
        /// Written by stage 1: the accepted orders for the Smith, those of each seat in the order of their numbers. Only his stage reads them. They are
        /// not in <see cref="Commands"/>.
        /// </summary>
        public List<SmithOrder> SmithOrders { get; } = new List<SmithOrder>();

        /// <summary>Written by stage 1: the commands that <see cref="SmithOrders"/> came from, for the recording.</summary>
        internal List<StampedCommand> SmithCommands { get; } = new List<StampedCommand>();

        /// <summary>Written by stage 1: the accepted orders for the shop, those of each seat in the order of their numbers. Only the economy reads them.</summary>
        public List<ShopOrder> ShopOrders { get; } = new List<ShopOrder>();

        /// <summary>Written by stage 1: the commands that <see cref="ShopOrders"/> came from, for the recording.</summary>
        internal List<StampedCommand> ShopCommands { get; } = new List<StampedCommand>();

        /// <summary>Written by <see cref="IEconomyStage.Trade"/>: what the shop did not do, and why.</summary>
        public List<ShopRefused> ShopRefusals { get; } = new List<ShopRefused>();

        /// <summary>Written by stage 1: the accepted picks (<see cref="Verb.Choose"/>). They are not in <see cref="Commands"/>.</summary>
        public List<StampedCommand> ChoiceCommands { get; } = new List<StampedCommand>();

        /// <summary>Written by <see cref="ISpecStage.Choose"/>: the picks that changed nothing, and why.</summary>
        public List<ChoiceRefused> ChoiceRefusals { get; } = new List<ChoiceRefused>();

        /// <summary>Written by <see cref="ISmithStage.Halt"/>: who stands still for him from this tick on, for the end of the tick.</summary>
        internal List<int> Claiming { get; } = new List<int>();

        /// <summary>
        /// What the Smith did and what was done to him, in that order. All of it is public (SPEC sections 10 and 38): he stands in the middle, and both teams
        /// see the line, the seals and who claims.
        /// </summary>
        public List<SmithEvent> SmithEvents { get; } = new List<SmithEvent>();

        /// <summary>Written by ResolveHits: whom a hit pushed on this tick. The one push that never hurts anybody with 1 HP is that of a return.</summary>
        internal List<int> Pushed { get; } = new List<int>();

        /// <summary>Written by StartCasts: whom a wall that rose, or that he came to the map in, put aside. That breaks a claim (ruling R122), as a push does.</summary>
        internal List<int> PutAside { get; } = new List<int>();

        /// <summary>Written by stage 1: the refused commands. Silent repeats are not in it.</summary>
        public List<CommandRejection> Rejections { get; } = new List<CommandRejection>();

        /// <summary>Written when casts start: accepted commands the hero could not carry out, and buffered ones that came to nothing.</summary>
        public List<CastRefusal> CastRefusals { get; } = new List<CastRefusal>();

        /// <summary>
        /// Written by StartCasts and MoveDashes: whose dash through people ends on this tick, by itself or because something stopped it, and along
        /// which line. Move then puts them down (ruling R69).
        /// </summary>
        internal List<(HeroState Hero, Direction Aim, DashDef Dash)> Landing { get; } = new List<(HeroState, Direction, DashDef)>();

        /// <summary>Written at the end of stage 2 by attacks and strikes and in stage 3 by shots, then resolved.</summary>
        public List<PendingHit> Hits { get; } = new List<PendingHit>();

        /// <summary>Written and read by <see cref="ICombatStage.ResolveHits"/>: the hits on heroes that nobody blocked and that can mark (<see cref="Marks"/>).</summary>
        internal List<PendingHit> Marking { get; } = new List<PendingHit>();

        /// <summary>Written by strikes of fields, shots and blocks, and resolved after all hits (<see cref="PendingHeal"/>).</summary>
        public List<PendingHeal> Heals { get; } = new List<PendingHeal>();

        /// <summary>Written by <see cref="ICombatStage.ResolveHits"/>: everyone a hit killed on this tick, in that order. Each one once.</summary>
        public List<UnitDeath> Deaths { get; } = new List<UnitDeath>();

        /// <summary>Written by Settle: who killed or helped to kill which hero on this tick.</summary>
        internal List<(int VictimId, int HeroId)> Takedowns { get; } = new List<(int, int)>();

        internal bool HadPart(int victimId, int heroId) => Takedowns.Contains((victimId, heroId));

        /// <summary>What happened besides hits and casts. Add with <see cref="Announce"/>.</summary>
        public List<MatchEvent> Announcements { get; } = new List<MatchEvent>();

        /// <summary>In the order things happened. Add with <see cref="AddEvent"/>.</summary>
        public List<SimEvent> Events { get; } = new List<SimEvent>();

        /// <summary>Records an event on the world's current tick, with the next event number of the match.</summary>
        public void AddEvent(WorldState world, SimEventKind kind, int castId, int sourceId, int targetId, int amount = 0, SimEventFlags flags = SimEventFlags.None) =>
            Events.Add(new SimEvent(world.Tick, world.TakeEventNumber(), castId, sourceId, targetId, kind, amount, flags));

        /// <summary>Records a <see cref="MatchEvent"/>. What each kind fills in is in <see cref="MatchEventKind"/>.</summary>
        public void Announce(WorldState world, MatchEventKind kind, int unitId = EntityIds.None, int otherId = EntityIds.None, int amount = 0,
            Vec2 place = default, Team? team = null) =>
            Announcements.Add(new MatchEvent(world.Tick, world.TakeEventNumber(), kind, unitId, otherId, team, place, amount));
    }

    /// <summary>
    /// A released attack, strike or shot that reached its target this tick and has not done anything to it yet.
    /// One cast never makes two of them for the same target on one tick.
    /// </summary>
    public readonly struct PendingHit
    {
        public PendingHit(int castId, int sourceId, int targetId, int baseDamage, int attackerBp = DamageFormula.FullBp,
            Vec2 toSource = default, ImpactTime time = default, int executeBelowBp = 0, HitStatus? status = null, HitPush? push = null,
            HitKind kind = HitKind.Physical, bool canBeBlocked = true, int campBp = DamageFormula.FullBp, WaveKind wave = WaveKind.None,
            HitWay way = HitWay.Ability, AmountId amount = default, long distanceSquared = 0, bool isSecond = false, int critBp = 0, int markTicks = 0)
        {
            CastId = castId;
            SourceId = sourceId;
            TargetId = targetId;
            BaseDamage = baseDamage;
            AttackerBp = attackerBp;
            ToSource = toSource;
            Time = time;
            ExecuteBelowBp = executeBelowBp;
            Status = status;
            Push = push;
            Kind = kind;
            CanBeBlocked = canBeBlocked;
            CampBp = campBp;
            Wave = wave;
            Way = way;
            Amount = amount;
            DistanceSquared = distanceSquared;
            IsSecond = isSecond;
            CritBp = critBp;
            MarkTicks = markTicks;
        }

        /// <summary>A basic or a button. Only told of what heroes do.</summary>
        public HitWay Way { get; }

        /// <summary>Which part of which button it is. The default for a basic, and for everything that has no name in the stats.</summary>
        public AmountId Amount { get; }

        /// <summary>For a basic: between the two, for an arrow when it left and for a blow when it lands.</summary>
        public long DistanceSquared { get; }

        /// <summary>The second arrow of <see cref="UpgradeId.TwinArrow"/>.</summary>
        public bool IsSecond { get; }

        /// <summary>For a basic that is a crit: what it does, from <see cref="PassiveRules.CritBp"/>. 0 for no crit.</summary>
        public int CritBp { get; }

        public int CastId { get; }
        public int SourceId { get; }
        public int TargetId { get; }

        /// <summary>Before any multiplier and any defence, with the stats that the attacker had when it was released. The damage formula runs once, in stage 3.</summary>
        public int BaseDamage { get; }

        /// <summary><see cref="HeroState.AttackerBp"/> of the source when this was released.</summary>
        public int AttackerBp { get; }

        /// <summary>Which defence of a hero it meets.</summary>
        public HitKind Kind { get; }

        /// <summary>
        /// False for what no guard stops: gates, cores, fountains and most ground areas. Which blocks are rewarded does not have to be said:
        /// only those of a hero's hit are (SPEC section 12).
        /// </summary>
        public bool CanBeBlocked { get; }

        /// <summary>The share of the damage that a camp takes (ruling R59). It means nothing for anyone else.</summary>
        public int CampBp { get; }

        /// <summary>A hit of the Smith's waves does more than its damage. <see cref="CombatStage"/> knows what.</summary>
        public WaveKind Wave { get; }

        /// <summary><see cref="StrikeDef.MarkTicks"/>, 0 for none.</summary>
        public int MarkTicks { get; }

        /// <summary>
        /// From the target back to where the hit comes from. For contact, source position minus target position.
        /// For a straight shot, against its flight: (-Direction).Offset(1000). For one that follows, its place minus the target's
        /// when the tick began. Only the direction matters.
        /// Zero counts as from the front. A guard compares it with its facing.
        /// </summary>
        public Vec2 ToSource { get; }

        /// <summary>When in the tick it lands. Attacks and strikes land at 0, before any shot that still had to fly.</summary>
        public ImpactTime Time { get; }

        /// <summary>
        /// If the target lost HP to this and has less than this share of its maximum left, it dies too. 1500 is 15%,
        /// and exactly 15% survives. 0 for none.
        /// </summary>
        public int ExecuteBelowBp { get; }

        /// <summary>What it also does to a target that did not block it.</summary>
        public HitStatus? Status { get; }

        /// <summary>Where it also pushes a target that did not block it.</summary>
        public HitPush? Push { get; }
    }

    /// <summary>A status that comes with a hit. It ends this many ticks after the tick of the hit.</summary>
    public readonly struct HitStatus
    {
        public HitStatus(StatusKind kind, int amountBp, int ticks)
        {
            Kind = kind;
            AmountBp = amountBp;
            Ticks = ticks;
        }

        public StatusKind Kind { get; }

        /// <summary>As <see cref="Sim.Status.AmountBp"/>.</summary>
        public int AmountBp { get; }

        public int Ticks { get; }
    }

    /// <summary>A push that comes with a hit. All of it happens on the tick of the hit.</summary>
    public readonly struct HitPush
    {
        public HitPush(Direction direction, int distanceMm)
        {
            Direction = direction;
            DistanceMm = distanceMm;
        }

        public Direction Direction { get; }
        public int DistanceMm { get; }
    }
}
