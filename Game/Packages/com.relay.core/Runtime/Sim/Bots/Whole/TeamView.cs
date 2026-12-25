using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    // What a bot of a whole match is told. Everything in it is turned so that the own core is in the west: a red bot sees the map
    // mirrored, exactly as a blue one would. So a bot cannot tell which side it is on, and neither side can play better.

    /// <summary>A cast anyone can watch: the button, when it began and where it points.</summary>
    public readonly struct SeenCast
    {
        public SeenCast(AbilitySlot slot, int startTick, Vec2 aim)
        {
            Slot = slot;
            StartTick = startTick;
            Aim = aim;
        }

        public AbilitySlot Slot { get; }
        public int StartTick { get; }

        /// <summary>As long as <see cref="Direction.Scale"/>.</summary>
        public Vec2 Aim { get; }
    }

    /// <summary>A living hero, a friend or a foe that the team sees now.</summary>
    public readonly struct SeenHero
    {
        public SeenHero(int id, Vec2 place, int hp, int maxHp, int level, HeroDef def, SeenCast? cast, HeroSpec spec = default, StatSheet? sheet = null)
        {
            Spec = spec;
            _sheet = sheet;
            Id = id;
            Place = place;
            Hp = hp;
            MaxHp = maxHp;
            Level = level;
            Def = def;
            Cast = cast;
        }

        public int Id { get; }
        public Vec2 Place { get; }
        public int Hp { get; }
        public int MaxHp { get; }
        public int Level { get; }

        /// <summary>The ability page, which every player can read.</summary>
        public HeroDef Def { get; }

        public SeenCast? Cast { get; }

        /// <summary>What he plays with now. His body shows it.</summary>
        public HeroSpec Spec { get; }

        // Everybody can work these out from what he sees: the hero, his level, his spec and its stacks.
        private readonly StatSheet? _sheet;
        internal StatSheet? Sheet => _sheet ?? Def.Stats?.At(Level);

        internal StatSheet? SheetNow => _sheet;

        public int BasicDamage => Sheet?.Basic ?? Def.Basic.Damage;

        /// <summary>From one basic to the next, in hundredths of a tick.</summary>
        public int BasicHundredths => Def.BasicHundredthsWith(Sheet);

        public int WindupTicks => Def.WindupTicksWith(Sheet);
        public int SpeedMmPerSec => Def.SpeedWith(Sheet);

        public int ResistTo(HitKind kind) => HeroState.ResistOf(Sheet, kind);

        public (int Damage, HitKind Kind) DamageOf(AmountId id, int first) => HeroState.DamageOf(Sheet, id, first, Spec);

        /// <summary>0 solo, 1 jungle, 2 carry.</summary>
        public int Index => (Id - EntityIds.FirstHero) % 3;
    }

    /// <summary>What only the player of a hero knows about it.</summary>
    public readonly struct OwnHero
    {
        public OwnHero(int seat, bool isAlive, OrderKind order, int orderTargetId, Vec2? goal, Vec2? nextTurn, int attackReadyTick, bool isWindingUp, bool isBusy, bool isRooted,
            AbilityState q, AbilityState w, AbilityState e, AbilityState r, bool isTripWorthIt = false, int markedId = EntityIds.None, LeapTrail? trail = null)
        {
            Seat = seat;
            IsAlive = isAlive;
            Order = order;
            OrderTargetId = orderTargetId;
            Goal = goal;
            NextTurn = nextTurn;
            AttackReadyTick = attackReadyTick;
            IsWindingUp = isWindingUp;
            IsBusy = isBusy;
            IsRooted = isRooted;
            Q = q;
            W = w;
            E = e;
            R = r;
            IsTripWorthIt = isTripWorthIt;
            MarkedId = markedId;
            Trail = trail;
        }

        public int Seat { get; }
        public bool IsAlive { get; }
        public OrderKind Order { get; }
        public int OrderTargetId { get; }
        public Vec2? Goal { get; }

        /// <summary>Where its walk leads first.</summary>
        public Vec2? NextTurn { get; }

        public int AttackReadyTick { get; }
        public bool IsWindingUp { get; }

        /// <summary>A cast or a stun holds it, so it can start nothing. Not after a block that has set it free (ruling R72), and not while it holds its arms up, because anything it starts takes them down.</summary>
        public bool IsBusy { get; }

        /// <summary>It cannot walk or dash.</summary>
        public bool IsRooted { get; }

        public AbilityState Q { get; }
        public AbilityState W { get; }
        public AbilityState E { get; }
        public AbilityState R { get; }

        /// <summary>His gold is worth the way home (<see cref="BotShopping"/>).</summary>
        public bool IsTripWorthIt { get; }

        /// <summary>Whom it can leap to, if he is near enough and seen. <see cref="EntityIds.None"/> for nobody.</summary>
        public int MarkedId { get; }

        /// <summary>The leap that it can still repeat.</summary>
        public LeapTrail? Trail { get; }

        public AbilityState Ability(AbilitySlot slot) => slot switch
        {
            AbilitySlot.Q => Q,
            AbilitySlot.W => W,
            AbilitySlot.E => E,
            AbilitySlot.R => R,
            _ => throw new ArgumentOutOfRangeException(nameof(slot)),
        };
    }

    public readonly struct SeenMinion
    {
        public SeenMinion(int id, bool isOwn, UnitKind kind, SmithLane lane, Vec2 place, int hp)
        {
            Id = id;
            IsOwn = isOwn;
            Kind = kind;
            Lane = lane;
            Place = place;
            Hp = hp;
        }

        public int Id { get; }
        public bool IsOwn { get; }
        public UnitKind Kind { get; }
        public SmithLane Lane { get; }
        public Vec2 Place { get; }
        public int Hp { get; }
    }

    /// <summary>A gate or core that still stands. Everyone sees all of them.</summary>
    public readonly struct SeenStructure
    {
        public SeenStructure(int id, bool isOwn, UnitKind kind, SmithLane? lane, Vec2 place, int hp)
        {
            Id = id;
            IsOwn = isOwn;
            Kind = kind;
            Lane = lane;
            Place = place;
            Hp = hp;
        }

        public int Id { get; }
        public bool IsOwn { get; }
        public UnitKind Kind { get; }
        public SmithLane? Lane { get; }
        public Vec2 Place { get; }
        public int Hp { get; }

        /// <summary>From its middle to that of someone it shoots at.</summary>
        public int ReachMm => LaneNumbers.Of(Kind).ReachMm;
    }

    /// <summary>One of the six camps, as the team knows it.</summary>
    public readonly struct SeenCamp
    {
        /// <param name="place">Its home, unless the team sees it now.</param>
        /// <param name="hp">0 unless the team sees it now and it can be hurt.</param>
        public SeenCamp(int id, bool isOwnHalf, Vec2 home, CampTimer timer, Vec2 place, int hp)
        {
            Id = id;
            IsOwnHalf = isOwnHalf;
            Home = home;
            Timer = timer;
            Place = place;
            Hp = hp;
        }

        public int Id { get; }
        public bool IsOwnHalf { get; }
        public Vec2 Home { get; }
        public CampTimer Timer { get; }
        public Vec2 Place { get; }
        public int Hp { get; }
    }

    /// <summary>The Smith as both teams are told of him (SPEC sections 10 and 38): the seals and who claims, also when that one stands in the fog.</summary>
    public readonly struct SeenSmith
    {
        public SeenSmith(bool isHere, int brokenSeals, IReadOnlyList<SmithClaim> claims)
        {
            IsHere = isHere;
            BrokenSeals = brokenSeals;
            Claims = claims;
        }

        public bool IsHere { get; }
        public int BrokenSeals { get; }
        public bool IsKneeling => IsHere && BrokenSeals == SmithState.Seals;

        /// <summary>The earliest start first.</summary>
        public IReadOnlyList<SmithClaim> Claims { get; }

        public SmithClaim? ClaimOf(int heroId)
        {
            foreach (var claim in Claims ?? Array.Empty<SmithClaim>())
                if (claim.HeroId == heroId) return claim;
            return null;
        }
    }

    /// <summary>
    /// Everything one team knows at one moment, for its bots. What the team does not see is not in here, and there is no way to ask for it:
    /// a bot is given this and never the match. <see cref="TeamSight"/> decides what is seen, as for players.
    /// </summary>
    public sealed class TeamView
    {
        private TeamView(int tick, Team team, SeenHero[] friends, SeenHero[] foes, OwnHero[] own, bool[] foeIsDead, SeenMinion[] minions,
            SeenStructure[] structures, SeenCamp[] camps, BotGround ground, bool? ringIsOurs, int ringTicks, SeenSmith smith, GroundStrip[] strips)
        {
            Tick = tick;
            Team = team;
            Friends = friends;
            Foes = foes;
            Own = own;
            FoeIsDead = foeIsDead;
            Minions = minions;
            Structures = structures;
            Camps = camps;
            Ground = ground;
            RingIsOurs = ringIsOurs;
            RingTicks = ringTicks;
            Strips = strips;
            Smith = smith;
        }

        public int Tick { get; }

        /// <summary>For the driver only, which turns orders back. No decision may ask.</summary>
        internal Team Team { get; }

        /// <summary>The living ones of the own team, lowest seat first.</summary>
        public IReadOnlyList<SeenHero> Friends { get; }

        /// <summary>The living ones of the other team that are seen now, lowest seat first.</summary>
        public IReadOnlyList<SeenHero> Foes { get; }

        /// <summary>
        /// All three of the own team, dead or alive. A bot may ask for its own, and of the others only whether they live: nobody is told the
        /// cooldowns and orders of his friends.
        /// </summary>
        public IReadOnlyList<OwnHero> Own { get; }

        /// <summary>Solo, jungle, carry. The scoreboard counts deaths, so everybody knows.</summary>
        public IReadOnlyList<bool> FoeIsDead { get; }

        public IReadOnlyList<SeenMinion> Minions { get; }

        /// <summary>The own core and gates that still stand, then those of the other team.</summary>
        public IReadOnlyList<SeenStructure> Structures { get; }

        /// <summary>The own half first: 1, 2, 3.</summary>
        public IReadOnlyList<SeenCamp> Camps { get; }

        public BotGround Ground { get; }

        /// <summary>The fields that beat now, as far as the team sees them.</summary>
        public IReadOnlyList<SeenField> Fields { get; private set; } = Array.Empty<SeenField>();

        /// <summary>By solo, jungle and carry: the beacon that this hero of the own team can jump to now.</summary>
        internal Vec2?[] JumpPlaces { get; } = new Vec2?[WorldState.SeatCount / 2];

        /// <summary>Who holds the ring of overtime, null for nobody. Both teams are always told (ruling R61).</summary>
        public bool? RingIsOurs { get; }

        public int RingTicks { get; }

        /// <summary>Where a foe will strike the ground. A bot only asks about the one it stands on, and that one it sees.</summary>
        public IReadOnlyList<GroundStrip> Strips { get; }

        public SeenSmith Smith { get; }

        /// <summary>Between two ticks, before the next one is worked out.</summary>
        public static TeamView Of(WorldState world, MatchMap map, Team team)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            if (!(map?.Field is MatchField field)) throw new ArgumentException("Bots play on a map with roads, camps and an end.", nameof(map));
            SightMap sight = map.Sight;
            Vec2 Turn(Vec2 place) => Turned(team, place);
            bool Sees(in UnitInfo unit) => TeamSight.Sees(world, sight, team, unit);

            var friends = new List<SeenHero>();
            var foes = new List<SeenHero>();
            var own = new OwnHero[WorldState.SeatCount / 2];
            var foeIsDead = new bool[own.Length];
            foreach (var hero in world.Heroes)
            {
                bool isOwn = hero.Team == team;
                if (isOwn) own[hero.Seat % own.Length] = OwnOf(world, hero, Turn);
                else foeIsDead[hero.Seat % own.Length] = !hero.IsAlive;
                if (!hero.IsAlive || !isOwn && !Sees(world.UnitAt(hero.Seat))) continue;
                SeenCast? cast = hero.Cast is ActiveCast c ? new SeenCast(c.Slot, c.StartTick, Turn(new Vec2(c.Aim.X, c.Aim.Y))) : (SeenCast?)null;
                (isOwn ? friends : foes).Add(new SeenHero(hero.EntityId, Turn(hero.Position), hero.Hp, hero.MaxHp, hero.Level, hero.Def, cast, hero.Spec, hero.Sheet));
            }

            var minions = new List<SeenMinion>();
            int first = world.UnitCount - world.Minions.Length;
            for (int i = 0; i < world.Minions.Length; i++)
            {
                ref readonly Minion minion = ref world.Minions[i];
                if (!Sees(world.UnitAt(first + i))) continue;
                minions.Add(new SeenMinion(minion.Id, minion.Team == team, minion.Kind, minion.Lane, Turn(minion.Place), minion.State.Hp));
            }

            var structures = new List<SeenStructure>();
            var camps = new List<SeenCamp>();
            for (int part = 0; part < 2; part++)
            {
                var whose = part == 0 ? team : Other(team);
                foreach (var structure in world.Structures)
                    if (structure.Team == whose && structure.IsAlive)
                        structures.Add(new SeenStructure(structure.Id, part == 0, structure.Kind, structure.Lane, Turn(structure.Place), structure.State.Hp));
                int half = world.Camps.Length / 2;
                for (int i = 0; i < half; i++)
                {
                    ref readonly Camp camp = ref world.Camps[(int)whose * half + i];
                    bool isSeen = camp.IsAlive && TeamSight.Sees(world, sight, team, camp.Place);
                    camps.Add(new SeenCamp(camp.Id, part == 0, Turn(camp.State.Home), camp.State.TimerFor(team), Turn(isSeen ? camp.Place : camp.State.Home), isSeen ? camp.State.Hp : 0));
                }
            }

            var strips = new List<GroundStrip>();
            foreach (var strip in Echoes.Of(world))
                if (strip.Team != team) strips.Add(new GroundStrip(strip.Team, Turn(strip.From), Turn(strip.To), strip.WidthMm, strip.StartTick, strip.LandTick));

            var ring = world.EndingMemory.Ring;
            bool? ringIsOurs = ring.Holder.HasValue ? ring.Holder == team : (bool?)null;
            var view = new TeamView(world.Tick, team, friends.ToArray(), foes.ToArray(), own, foeIsDead, minions.ToArray(), structures.ToArray(), camps.ToArray(),
                BotGround.Of(field, team), ringIsOurs, ring.Ticks,
                new SeenSmith(world.SmithMemory.IsHere, world.SmithMemory.BrokenSeals, world.SmithMemory.Claims), strips.ToArray());
            foreach (var beacon in world.Beacons)
                if (beacon.Team == team && beacon.IsUp(world.Tick)) view.JumpPlaces[(beacon.OwnerId - EntityIds.FirstHero) % 3] = Turn(beacon.Place);
            if (world.Resonances.Length > 0)
                view.Fields = Array.ConvertAll(Array.FindAll(world.Resonances, f => f.Team == team || Array.Exists(Resonances.PointsOf(f), p => TeamSight.Sees(world, sight, team, p, true))),
                    f => new SeenField(f.Team == team, Turn(f.Place), f.RadiusMm, f.StartTick, f.EndTick));
            return view;
        }

        /// <summary>From the map to the view of this team and back, which is the same sum.</summary>
        internal static Vec2 Turned(Team team, Vec2 place) => team == Team.Blue ? place : new Vec2(-place.X, place.Y);

        private static Team Other(Team team) => team == Team.Blue ? Team.Red : Team.Blue;

        private static OwnHero OwnOf(WorldState world, HeroState hero, Func<Vec2, Vec2> turn) => new OwnHero(hero.Seat, hero.IsAlive, hero.Order, hero.OrderTargetId,
            hero.MoveGoal.HasValue ? turn(hero.MoveGoal.Value) : (Vec2?)null, hero.Route.Length > 0 ? turn(hero.Route[0]) : (Vec2?)null,
            hero.AttackReadyTick, hero.Windup.HasValue, hero.Cast.HasValue && !hero.IsBlocking || hero.IsStunned, hero.Has(StatusKind.Root), hero.Abilities[0], hero.Abilities[1], hero.Abilities[2], hero.Abilities[3],
            BotShopping.IsWorthATrip(world, hero),
            hero.Mark?.TargetId ?? EntityIds.None, hero.Trail is LeapTrail t ? new LeapTrail(t.TargetId, turn(t.From), turn(t.To), turn(t.Goal), t.EndTick) : (LeapTrail?)null);
    }
}
