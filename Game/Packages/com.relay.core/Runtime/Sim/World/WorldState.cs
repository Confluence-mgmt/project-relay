using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// Everything a match remembers from one tick to the next. What lives for one tick only is in <see cref="TickData"/>.
    /// Every field must also go into <see cref="WriteTo"/>. A test fails if one is forgotten.
    /// </summary>
    public sealed class WorldState
    {
        /// <summary>Six players: seats 0 to 2 are blue, 3 to 5 red, each team in the order solo, jungle, carry.</summary>
        public const int SeatCount = 6;

        private int _nextEventNumber = 1;
        private int _nextCastId = 1;
        private int _nextProjectileId = 1;
        private int _nextMinionId = EntityIds.FirstMinion;

        /// <summary>A match at its start: everyone at full HP on their starting spot.</summary>
        /// <param name="seed">The match seed. Nothing in Phase 1 is random yet.</param>
        /// <param name="heroDefs">One hero per seat, in seat order.</param>
        public WorldState(ulong seed, IReadOnlyList<HeroDef> heroDefs)
        {
            if (heroDefs == null) throw new ArgumentNullException(nameof(heroDefs));
            if (heroDefs.Count != SeatCount) throw new ArgumentException($"A match needs {SeatCount} heroes.", nameof(heroDefs));

            Seed = seed;
            Seats = new SeatState[SeatCount];
            Heroes = new HeroState[SeatCount];
            for (int seat = 0; seat < SeatCount; seat++)
            {
                Seats[seat] = new SeatState();
                Heroes[seat] = new HeroState(seat, heroDefs[seat]);
            }
        }

        /// <summary>The tick being worked out. Between steps, the next one to work out. The first is 0.</summary>
        public int Tick { get; set; }

        public ulong Seed { get; }

        /// <summary>
        /// Which gates are down, one bit each. The bits are up to the content, and they are the place of a grid in <see cref="MatchMap"/>.
        /// </summary>
        public int FallenGates { get; private set; }

        /// <summary>By seat number.</summary>
        public SeatState[] Seats { get; private set; }

        /// <summary>In order of entity id, which is also seat order: the hero of seat s is Heroes[s].</summary>
        public HeroState[] Heroes { get; private set; }

        /// <summary>
        /// The shots in the air, in order of <see cref="Projectile.Id"/>. Firing and removing make a new array,
        /// so a loop over the old one is safe.
        /// </summary>
        public Projectile[] Projectiles { get; private set; } = Array.Empty<Projectile>();

        /// <summary>The shots of ranged basics in the air, in order of <see cref="FollowingShot.Id"/>. As safe to loop over as <see cref="Projectiles"/>.</summary>
        public FollowingShot[] FollowingShots { get; private set; } = Array.Empty<FollowingShot>();

        /// <summary>The walls that heroes have raised, and the seams of those that will rise, in the order of their casts. Every change makes a new array.</summary>
        public Rampart[] Ramparts { get; private set; } = Array.Empty<Rampart>();

        /// <summary>What heroes have drawn on the ground, from the press on, in the order of their casts. Every change makes a new array.</summary>
        public GroundArea[] GroundAreas { get; private set; } = Array.Empty<GroundArea>();

        /// <summary>The beacons that stand or are announced, in the order of their casts. Every change makes a new array.</summary>
        public Beacon[] Beacons { get; private set; } = Array.Empty<Beacon>();

        /// <summary>The same for fields that beat.</summary>
        public Resonance[] Resonances { get; private set; } = Array.Empty<Resonance>();

        /// <summary>
        /// The living minions, in order of <see cref="Minion.Id"/>. One that dies stays with 0 HP until the end of the tick, and then the loop
        /// takes it out. Spawning and removing make a new array: never keep the old one while something spawns.
        /// </summary>
        public Minion[] Minions { get; private set; } = Array.Empty<Minion>();

        /// <summary>All gates and cores, the fallen ones too. Structure i has the id <see cref="EntityIds.FirstStructure"/> + i.</summary>
        public Structure[] Structures { get; private set; } = Array.Empty<Structure>();

        /// <summary>All camps, those that are away too. Camp i has the id <see cref="EntityIds.FirstCamp"/> + i.</summary>
        public Camp[] Camps { get; private set; } = Array.Empty<Camp>();

        /// <summary>
        /// Written by the ending stage only, once per tick. After an end the loop plays nothing any more: ticks still count, and that is all.
        /// </summary>
        public MatchStatus Status { get; set; }

        /// <summary>There is a winner, or a draw.</summary>
        public bool IsOver => Status != MatchStatus.Playing && Status != MatchStatus.Overtime;

        // What each stage remembers for itself. Only that stage writes it. Everyone may read it. They mean nothing in a match without a field.
        public LanesState LanesMemory { get; private set; } = new LanesState();
        public CampsState CampsMemory { get; private set; } = new CampsState();
        public EconomyState EconomyMemory { get; private set; } = new EconomyState();
        public EndingState EndingMemory { get; private set; } = new EndingState();

        /// <summary>
        /// The Smith. His stage writes him, and ResolveHits when a hero blocks him. Everybody may know all of it (SPEC section 10). It never changes in
        /// place, so a clone can share it.
        /// </summary>
        public SmithState SmithMemory { get; set; }

        /// <summary>
        /// What all six have picked, and what they play with. <see cref="ISpecStage"/> writes it. Nobody may be told more of it than
        /// <see cref="SpecChoice.KnownTo"/> says. It never changes in place, so a clone can share it.
        /// </summary>
        public ChoiceState Choices { get; set; }

        /// <summary>How many there are for <see cref="UnitAt"/>.</summary>
        public int UnitCount => Heroes.Length + Structures.Length + Camps.Length + Minions.Length;

        /// <summary>Everyone, lowest id first: heroes, structures, camps, minions, also the dead ones among them.</summary>
        public UnitInfo UnitAt(int index)
        {
            if (index < Heroes.Length) return InfoOf(Heroes[index]);
            index -= Heroes.Length;
            if (index < Structures.Length) return InfoOf(Structures[index]);
            index -= Structures.Length;
            return index < Camps.Length ? InfoOf(Camps[index]) : InfoOf(Minions[index - Camps.Length]);
        }

        /// <summary>
        /// Whoever has this id, dead or alive. False when nobody does, so untrusted ids are safe to pass. A camp that is away is nobody: it only
        /// keeps the place where it died, and whoever looked there would learn of a death that nobody saw.
        /// </summary>
        public bool TryFind(int entityId, out UnitInfo unit)
        {
            unit = default;
            if (FindHero(entityId) is HeroState hero) unit = InfoOf(hero);
            else if (EntityIds.IsStructure(entityId) && entityId - EntityIds.FirstStructure < Structures.Length) unit = InfoOf(Structures[entityId - EntityIds.FirstStructure]);
            else if (EntityIds.IsCamp(entityId) && entityId - EntityIds.FirstCamp < Camps.Length && Camps[entityId - EntityIds.FirstCamp].State.IsHere)
                unit = InfoOf(Camps[entityId - EntityIds.FirstCamp]);
            else if (EntityIds.IsMinion(entityId) && IndexOfMinion(entityId) is int index && index >= 0) unit = InfoOf(Minions[index]);
            return unit.Id != EntityIds.None;
        }

        /// <summary>The place in <see cref="Minions"/>, below zero when it is not there any more.</summary>
        public int IndexOfMinion(int entityId)
        {
            int low = 0, high = Minions.Length - 1;
            while (low <= high)
            {
                int middle = (low + high) / 2;
                int id = Minions[middle].Id;
                if (id == entityId) return middle;
                if (id < entityId) low = middle + 1;
                else high = middle - 1;
            }
            return -1;
        }

        /// <summary>
        /// Puts one minion on the map, who acts on this tick already. Spawn a wave foremost first (<see cref="WaveLineUp"/>), in the same order for
        /// both teams, and everything of one tick in one fixed order: ids decide ties.
        /// </summary>
        /// <returns>Its id.</returns>
        public int SpawnMinion(UnitKind kind, Team team, SmithLane lane, Vec2 place, Direction facing)
        {
            Minions = With(Minions, new Minion(_nextMinionId, team, lane, place, facing, MinionState.Spawn(kind, Tick)));
            return _nextMinionId++;
        }

        /// <summary>Puts all structures and camps of a field on the map. Only on tick 0, and only once.</summary>
        public void Place(MatchField field)
        {
            if (Tick != 0 || Structures.Length + Camps.Length > 0) throw new InvalidOperationException("Structures and camps are there from the start or not at all.");
            foreach (var place in field.Structures) AddStructure(place);
            foreach (var place in field.Camps) AddCamp(place);
        }

        /// <summary>One gate or core with full HP. A match gets them all from <see cref="Place"/>.</summary>
        public void AddStructure(StructurePlace place)
        {
            int id = EntityIds.FirstStructure + Structures.Length;
            if (!EntityIds.IsStructure(id)) throw new InvalidOperationException("Too many structures for their ids.");
            Structures = With(Structures, new Structure(id, place, StructureState.AtStart(place.Kind)));
        }

        /// <summary>One camp that has not come yet. A match gets them all from <see cref="Place"/>.</summary>
        public void AddCamp(CampPlace place)
        {
            int id = EntityIds.FirstCamp + Camps.Length;
            if (!EntityIds.IsCamp(id)) throw new InvalidOperationException("Too many camps for their ids.");
            Camps = With(Camps, new Camp(id, place));
        }

        /// <summary>For the loop, before anything moves.</summary>
        internal void StartUnits()
        {
            for (int i = 0; i < Minions.Length; i++) Minions[i].StartPlace = Minions[i].Place;
            for (int i = 0; i < Camps.Length; i++) Camps[i].StartPlace = Camps[i].Place;
        }

        /// <summary>A hero has begun to raise one.</summary>
        internal void Add(Rampart rampart) => Ramparts = With(Ramparts, rampart);

        /// <summary>For a client, which has them from the server.</summary>
        public void SetRamparts(Rampart[] ramparts) => Ramparts = ramparts;

        internal void Add(GroundArea area) => GroundAreas = With(GroundAreas, area);

        /// <summary>For <see cref="Relay.Sim.GroundAreas"/>, and for a client, which has them from the server.</summary>
        public void SetGroundAreas(GroundArea[] areas) => GroundAreas = areas;

        /// <summary>Its owner's death takes it away, and until it is released also whatever ends his cast.</summary>
        private bool GoesOn(in GroundArea area)
        {
            var owner = FindHero(area.OwnerId);
            if (area.EndTick <= Tick + 1 || owner?.IsAlive == false) return false;
            return area.IsReleased || area.CastId == 0 || owner?.Cast?.CastId == area.CastId;
        }

        internal void Add(Beacon beacon) => Beacons = With(Beacons, beacon);

        internal void Add(Resonance field) => Resonances = With(Resonances, field);

        internal void RemoveBeacon(int ownerId) => Beacons = Array.FindAll(Beacons, b => b.OwnerId != ownerId);

        /// <summary>For a client, which has them from the server.</summary>
        public void SetBeacons(Beacon[] beacons) => Beacons = beacons;

        /// <summary>For tests and tools: what lies on the ground now.</summary>
        public void SetResonances(Resonance[] fields) => Resonances = fields;

        /// <summary>Whether what a hero has laid on the ground is still there on the next tick. A stun that ends the cast takes away what was only announced.</summary>
        private bool GoesOn(int ownerId, int castId, int startTick, int endTick) =>
            endTick > Tick + 1 && FindHero(ownerId)?.IsAlive != false && (startTick < Tick || castId == 0 || FindHero(ownerId)?.Cast?.CastId == castId);

        private bool GoesOn(in Rampart rampart)
        {
            var owner = FindHero(rampart.OwnerId);
            if (rampart.EndTick <= Tick + 1 || owner?.IsAlive == false) return false;
            // A stun that ends the cast takes the seam away.
            return rampart.IsUp(Tick) || rampart.CastId == 0 || owner?.Cast?.CastId == rampart.CastId;
        }

        /// <summary>For the loop, at the very end of a tick: fallen gates open the way, dead minions are gone, and so are walls and areas whose time is over.</summary>
        internal void CloseUnits()
        {
            if (Ramparts.Length > 0) Ramparts = Array.FindAll(Ramparts, r => GoesOn(r));
            if (GroundAreas.Length > 0) GroundAreas = Array.FindAll(GroundAreas, a => GoesOn(a));
            if (Beacons.Length > 0) Beacons = Array.FindAll(Beacons, b => GoesOn(b.OwnerId, b.CastId, b.RiseTick, b.EndTick));
            if (Resonances.Length > 0) Resonances = Array.FindAll(Resonances, f => GoesOn(f.OwnerId, f.CastId, f.StartTick, f.EndTick));
            int fallen = 0;
            for (int i = 0; i < Structures.Length; i++)
                if (!Structures[i].IsAlive) fallen |= Structures[i].GateFlag;
            DropGates(fallen);

            for (int i = 0; i < Minions.Length; i++)
            {
                if (Minions[i].IsAlive) continue;
                Minions = Array.FindAll(Minions, m => m.IsAlive);
                return;
            }
        }

        private static UnitInfo InfoOf(HeroState hero) => new UnitInfo(hero.EntityId, UnitKind.Hero, hero.Team, hero.Position, hero.Position,
            hero.Def.RadiusMm, hero.IsAlive, hero.Hp, hero.MaxHp, hero.BrushRevealEndTick);

        private static UnitInfo InfoOf(in Structure structure)
        {
            var numbers = LaneNumbers.Of(structure.Kind);
            return new UnitInfo(structure.Id, structure.Kind, structure.Team, structure.Place, structure.Place, numbers.RadiusMm,
                structure.IsAlive, structure.State.Hp, numbers.MaxHp);
        }

        private static UnitInfo InfoOf(in Minion minion)
        {
            var numbers = LaneNumbers.Of(minion.Kind);
            return new UnitInfo(minion.Id, minion.Kind, minion.Team, minion.Place, minion.StartPlace, numbers.RadiusMm, minion.IsAlive,
                minion.State.Hp, numbers.MaxHp);
        }

        private static UnitInfo InfoOf(in Camp camp) => new UnitInfo(camp.Id, UnitKind.Camp, null, camp.Place, camp.StartPlace, Camp.RadiusMm,
            camp.IsAlive, camp.State.Hp, CampNumbers.Of(camp.State.Kind).MaxHp);

        /// <summary>The hero with this entity id, dead or alive. Null when there is none, so untrusted ids are safe to pass.</summary>
        public HeroState? FindHero(int entityId) => entityId >= 1 && entityId <= Heroes.Length ? Heroes[entityId - 1] : null;

        /// <summary>These gates fall, for good. From now on everyone walks through, and those on their way look for a shorter one.</summary>
        public void DropGates(int flags)
        {
            if ((FallenGates | flags) == FallenGates) return;
            FallenGates |= flags;
            foreach (var hero in Heroes) hero.ForgetRoute();
        }

        /// <summary>A new id for one attack or cast. Starts at 1 and goes up. Call it in seat or list order when several start on one tick.</summary>
        public int TakeCastId() => _nextCastId++;

        /// <summary>
        /// Sends a shot from where the hero stands now, along the aim of its cast, or its facing when there is no cast.
        /// It takes the hero's damage bonus and stats of this moment with it, and may hit the other team.
        /// </summary>
        public Projectile FireShot(HeroState owner, int castId, ShotDef shot)
        {
            var (first, later) = (owner.DamageOf(shot.Amount, shot.Damage), owner.DamageOf(shot.LaterAmount, shot.LaterDamage));
            if (Lances.IsSecond(owner, castId)) (first, later) = (Lances.ShareOf(first), Lances.ShareOf(later));
            return Fire(owner.EntityId, castId, owner.Team == Team.Blue ? Team.Red : Team.Blue, shot, owner.Position, owner.Cast?.Aim ?? owner.Facing,
                owner.AttackerBp, true, WaveKind.None, first, later, owner.HealOf(shot.HealAmount, shot.Heal));
        }

        /// <summary>Sends a straight shot for anyone.</summary>
        /// <param name="ownerId">For the events, and to know whom to thank.</param>
        /// <param name="targetTeam">Whose heroes it may hit, and whose minions if the shot is one for them. Null for both: a camp's bolt.</param>
        /// <param name="canBeBlocked">See <see cref="PendingHit.CanBeBlocked"/>.</param>
        public Projectile FireShot(int ownerId, int castId, Team? targetTeam, ShotDef shot, Vec2 origin, Direction direction,
            HitKind kind = HitKind.Physical, bool canBeBlocked = true, WaveKind wave = WaveKind.None) =>
            Fire(ownerId, castId, targetTeam, shot, origin, direction, DamageFormula.FullBp, canBeBlocked, wave, (shot.Damage, kind), (shot.LaterDamage, kind));

        private Projectile Fire(int ownerId, int castId, Team? targetTeam, ShotDef shot, Vec2 origin, Direction direction, int attackerBp, bool canBeBlocked, WaveKind wave,
            (int Damage, HitKind Kind) first, (int Damage, HitKind Kind) later, int heal = 0)
        {
            var fired = new Projectile(_nextProjectileId++, ownerId, castId, targetTeam, shot, origin, direction, Tick, attackerBp, canBeBlocked, wave, first, later, heal);
            Projectiles = With(Projectiles, fired);
            return fired;
        }

        /// <summary>
        /// Sends the shot of a ranged basic after its target, from where the hero stands now. It takes the hero's damage bonus of
        /// this moment with it.
        /// </summary>
        /// <param name="isSecond">The one that <see cref="UpgradeId.TwinArrow"/> sends along, for a share of the damage.</param>
        public FollowingShot FireFollowingShot(HeroState owner, int castId, int targetId, bool isSecond = false)
        {
            int damage = isSecond ? Math.Max(1, (int)((long)owner.BasicDamage * SpecTable.TwinArrowBp / StatTable.FullBp)) : owner.BasicDamage;
            long distance = TryFind(targetId, out UnitInfo target) ? (target.Place - owner.Position).LengthSquared : 0;
            return FireFollowingShot(owner.EntityId, owner.Team, castId, targetId, damage, owner.Def.Basic.ProjectileSpeedMmPerSec, owner.Position,
                owner.AttackerBp, distanceSquared: distance, isSecond: isSecond);
        }

        /// <summary>Sends a shot after its target for anyone: a ranged minion, a gate or a core.</summary>
        /// <param name="damage">Before any multiplier.</param>
        /// <param name="origin">The center of the owner, also for a gate: its own walls do not stop its shot.</param>
        /// <param name="canBeBlocked">See <see cref="PendingHit.CanBeBlocked"/>.</param>
        public FollowingShot FireFollowingShot(int ownerId, Team ownerTeam, int castId, int targetId, int damage, int speedMmPerSec, Vec2 origin,
            int attackerBp = DamageFormula.FullBp, bool canBeBlocked = true, long distanceSquared = 0, bool isSecond = false)
        {
            var fired = new FollowingShot(_nextProjectileId++, ownerId, ownerTeam, castId, targetId, damage, speedMmPerSec, origin, Tick,
                attackerBp, canBeBlocked, distanceSquared, isSecond);
            FollowingShots = With(FollowingShots, fired);
            return fired;
        }

        /// <summary>Takes a shot out of the air: it hit, ran into something, or flew its range.</summary>
        public void RemoveProjectile(int id)
        {
            var left = Array.FindAll(Projectiles, p => p.Id != id);
            if (left.Length == Projectiles.Length) throw new ArgumentException($"There is no projectile {id}.", nameof(id));
            Projectiles = left;
        }

        /// <summary>The same for a shot that follows: it hit, or gave up.</summary>
        public void RemoveFollowingShot(int id)
        {
            var left = Array.FindAll(FollowingShots, s => s.Id != id);
            if (left.Length == FollowingShots.Length) throw new ArgumentException($"There is no following shot {id}.", nameof(id));
            FollowingShots = left;
        }

        private static T[] With<T>(T[] list, T added)
        {
            var all = new T[list.Length + 1];
            list.CopyTo(all, 0);
            all[list.Length] = added;
            return all;
        }

        /// <summary>Used by <see cref="TickData.AddEvent"/>.</summary>
        internal int TakeEventNumber() => _nextEventNumber++;

        /// <summary>A separate match with the same content. Only hero definitions are shared, and those never change.</summary>
        public WorldState Clone()
        {
            var clone = (WorldState)MemberwiseClone();
            clone.Seats = Array.ConvertAll(Seats, s => s.Clone());
            clone.Heroes = Array.ConvertAll(Heroes, h => h.Clone());
            clone.Projectiles = Array.ConvertAll(Projectiles, p => p.Clone());
            clone.FollowingShots = Array.ConvertAll(FollowingShots, s => s.Clone());
            clone.Minions = Array.ConvertAll(Minions, m => m.Clone());
            clone.Structures = (Structure[])Structures.Clone();
            clone.Camps = Array.ConvertAll(Camps, c => c.Clone());
            clone.Ramparts = (Rampart[])Ramparts.Clone();
            clone.GroundAreas = (GroundArea[])GroundAreas.Clone();
            clone.Beacons = (Beacon[])Beacons.Clone();
            clone.Resonances = (Resonance[])Resonances.Clone();
            clone.LanesMemory = LanesMemory.Clone();
            clone.CampsMemory = CampsMemory.Clone();
            clone.EconomyMemory = EconomyMemory.Clone();
            clone.EndingMemory = EndingMemory.Clone();
            return clone;
        }

        /// <summary>Adds the whole state to a checksum. The field order is fixed. Changing it breaks saved replays.</summary>
        public void WriteTo(StateHasher hasher)
        {
            hasher.Add(Tick);
            hasher.Add(Seed);
            hasher.Add(FallenGates);
            hasher.Add(_nextEventNumber);
            hasher.Add(_nextCastId);
            hasher.Add(_nextProjectileId);
            hasher.AddLength(Seats.Length);
            foreach (var seat in Seats) seat.WriteTo(hasher);
            hasher.AddLength(Heroes.Length);
            foreach (var hero in Heroes) hero.WriteTo(hasher);
            hasher.AddLength(Projectiles.Length);
            foreach (var projectile in Projectiles) projectile.WriteTo(hasher);
            hasher.AddLength(FollowingShots.Length);
            foreach (var shot in FollowingShots) shot.WriteTo(hasher);
            hasher.AddLength(Ramparts.Length);
            foreach (var rampart in Ramparts) rampart.WriteTo(hasher);
            hasher.AddLength(GroundAreas.Length);
            foreach (var area in GroundAreas) area.WriteTo(hasher);
            hasher.AddLength(Beacons.Length);
            foreach (var beacon in Beacons) beacon.WriteTo(hasher);
            hasher.AddLength(Resonances.Length);
            foreach (var field in Resonances) field.WriteTo(hasher);
            hasher.Add(_nextMinionId);
            hasher.AddLength(Minions.Length);
            for (int i = 0; i < Minions.Length; i++) Minions[i].WriteTo(hasher);
            hasher.AddLength(Structures.Length);
            for (int i = 0; i < Structures.Length; i++) Structures[i].WriteTo(hasher);
            hasher.AddLength(Camps.Length);
            for (int i = 0; i < Camps.Length; i++) Camps[i].WriteTo(hasher);
            hasher.Add((int)Status);
            // Only a match with a field has structures, and only there these stages run. So what they add to their state changes no
            // checksum of any other match.
            if (Structures.Length == 0) return;
            LanesMemory.WriteTo(hasher);
            CampsMemory.WriteTo(hasher);
            EconomyMemory.WriteTo(hasher);
            EndingMemory.WriteTo(hasher);
            SmithMemory.WriteTo(hasher);
            Choices.WriteTo(hasher);
        }
    }
}
