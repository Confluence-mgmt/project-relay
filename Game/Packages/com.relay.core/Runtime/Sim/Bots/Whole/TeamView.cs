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
        public SeenHero(int id, Vec2 place, int hp, int maxHp, int rank, HeroDef def, SeenCast? cast)
        {
            Id = id;
            Place = place;
            Hp = hp;
            MaxHp = maxHp;
            Rank = rank;
            Def = def;
            Cast = cast;
        }

        public int Id { get; }
        public Vec2 Place { get; }
        public int Hp { get; }
        public int MaxHp { get; }
        public int Rank { get; }

        /// <summary>The ability page, which every player can read.</summary>
        public HeroDef Def { get; }

        public SeenCast? Cast { get; }

        /// <summary>0 solo, 1 jungle, 2 carry.</summary>
        public int Index => (Id - EntityIds.FirstHero) % 3;
    }

    /// <summary>What only the player of a hero knows about it.</summary>
    public readonly struct OwnHero
    {
        public OwnHero(int seat, bool isAlive, int rank, OrderKind order, int orderTargetId, Vec2? goal, Vec2? nextTurn, int attackReadyTick, bool isWindingUp,
            AbilityState q, AbilityState w, AbilityState e, AbilityState r)
        {
            Seat = seat;
            IsAlive = isAlive;
            Rank = rank;
            Order = order;
            OrderTargetId = orderTargetId;
            Goal = goal;
            NextTurn = nextTurn;
            AttackReadyTick = attackReadyTick;
            IsWindingUp = isWindingUp;
            Q = q;
            W = w;
            E = e;
            R = r;
        }

        public int Seat { get; }
        public bool IsAlive { get; }
        public int Rank { get; }
        public OrderKind Order { get; }
        public int OrderTargetId { get; }
        public Vec2? Goal { get; }

        /// <summary>Where its walk leads first.</summary>
        public Vec2? NextTurn { get; }

        public int AttackReadyTick { get; }
        public bool IsWindingUp { get; }
        public AbilityState Q { get; }
        public AbilityState W { get; }
        public AbilityState E { get; }
        public AbilityState R { get; }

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

    /// <summary>A straight shot in the air that the team sees and that can hit one of its heroes.</summary>
    public readonly struct SeenShot
    {
        public SeenShot(int ownerId, Vec2 place, Vec2 aim, int leftMm, ShotDef shot)
        {
            OwnerId = ownerId;
            Place = place;
            Aim = aim;
            LeftMm = leftMm;
            Shot = shot;
        }

        public int OwnerId { get; }
        public Vec2 Place { get; }

        /// <summary>As long as <see cref="Direction.Scale"/>.</summary>
        public Vec2 Aim { get; }

        /// <summary>How far it still flies.</summary>
        public int LeftMm { get; }

        public ShotDef Shot { get; }
    }

    /// <summary>
    /// Everything one team knows at one moment, for its bots. What the team does not see is not in here, and there is no way to ask for it:
    /// a bot is given this and never the match. <see cref="TeamSight"/> decides what is seen, as for players.
    /// </summary>
    public sealed class TeamView
    {
        private TeamView(int tick, Team team, SeenHero[] friends, SeenHero[] foes, OwnHero[] own, bool[] foeIsDead, int[] foeRanks, SeenMinion[] minions,
            SeenStructure[] structures, SeenCamp[] camps, SeenShot[] shots, BotGround ground, bool? ringIsOurs, int ringTicks)
        {
            Tick = tick;
            Team = team;
            Friends = friends;
            Foes = foes;
            Own = own;
            FoeIsDead = foeIsDead;
            FoeRanks = foeRanks;
            Minions = minions;
            Structures = structures;
            Camps = camps;
            Shots = shots;
            Ground = ground;
            RingIsOurs = ringIsOurs;
            RingTicks = ringTicks;
        }

        public int Tick { get; }

        /// <summary>For the driver only, which turns orders back. No decision may ask.</summary>
        internal Team Team { get; }

        /// <summary>The living ones of the own team, lowest seat first.</summary>
        public IReadOnlyList<SeenHero> Friends { get; }

        /// <summary>The living ones of the other team that are seen now, lowest seat first.</summary>
        public IReadOnlyList<SeenHero> Foes { get; }

        /// <summary>All three of the own team, dead or alive.</summary>
        public IReadOnlyList<OwnHero> Own { get; }

        /// <summary>Solo, jungle, carry. The scoreboard counts deaths, so everybody knows.</summary>
        public IReadOnlyList<bool> FoeIsDead { get; }

        /// <summary>The scoreboard has these too (SPEC section 16).</summary>
        public IReadOnlyList<int> FoeRanks { get; }

        public IReadOnlyList<SeenMinion> Minions { get; }

        /// <summary>The own core and gates that still stand, then those of the other team.</summary>
        public IReadOnlyList<SeenStructure> Structures { get; }

        /// <summary>The own half first: 1, 2, 3.</summary>
        public IReadOnlyList<SeenCamp> Camps { get; }

        public IReadOnlyList<SeenShot> Shots { get; }
        public BotGround Ground { get; }

        /// <summary>Who holds the ring of overtime, null for nobody. Both teams are always told (ruling R61).</summary>
        public bool? RingIsOurs { get; }

        public int RingTicks { get; }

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
            var foeRanks = new int[own.Length];
            foreach (var hero in world.Heroes)
            {
                bool isOwn = hero.Team == team;
                if (isOwn) own[hero.Seat % own.Length] = OwnOf(hero, Turn);
                else
                {
                    foeIsDead[hero.Seat % own.Length] = !hero.IsAlive;
                    foeRanks[hero.Seat % own.Length] = hero.Rank;
                }
                if (!hero.IsAlive || !isOwn && !Sees(world.UnitAt(hero.Seat))) continue;
                SeenCast? cast = hero.Cast is ActiveCast c ? new SeenCast(c.Slot, c.StartTick, Turn(new Vec2(c.Aim.X, c.Aim.Y))) : (SeenCast?)null;
                (isOwn ? friends : foes).Add(new SeenHero(hero.EntityId, Turn(hero.Position), hero.Hp, hero.MaxHp, hero.Rank, hero.Def, cast));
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

            var shots = new List<SeenShot>();
            foreach (var shot in world.Projectiles)
            {
                if (shot.TargetTeam == Other(team)) continue;
                Vec2 place = shot.PositionAt(world.Tick);
                if (!TeamSight.Sees(world, sight, team, place)) continue;
                shots.Add(new SeenShot(shot.OwnerId, Turn(place), Turn(new Vec2(shot.Direction.X, shot.Direction.Y)), shot.Shot.RangeMm - shot.DistanceAt(world.Tick), shot.Shot));
            }

            var ring = world.EndingMemory.Ring;
            bool? ringIsOurs = ring.Holder.HasValue ? ring.Holder == team : (bool?)null;
            return new TeamView(world.Tick, team, friends.ToArray(), foes.ToArray(), own, foeIsDead, foeRanks, minions.ToArray(), structures.ToArray(), camps.ToArray(),
                shots.ToArray(), BotGround.Of(field, team), ringIsOurs, ring.Ticks);
        }

        /// <summary>From the map to the view of this team and back, which is the same sum.</summary>
        internal static Vec2 Turned(Team team, Vec2 place) => team == Team.Blue ? place : new Vec2(-place.X, place.Y);

        private static Team Other(Team team) => team == Team.Blue ? Team.Red : Team.Blue;

        private static OwnHero OwnOf(HeroState hero, Func<Vec2, Vec2> turn) => new OwnHero(hero.Seat, hero.IsAlive, hero.Rank, hero.Order, hero.OrderTargetId,
            hero.MoveGoal.HasValue ? turn(hero.MoveGoal.Value) : (Vec2?)null, hero.Route.Length > 0 ? turn(hero.Route[0]) : (Vec2?)null,
            hero.AttackReadyTick, hero.Windup.HasValue, hero.Abilities[0], hero.Abilities[1], hero.Abilities[2], hero.Abilities[3]);
    }
}
