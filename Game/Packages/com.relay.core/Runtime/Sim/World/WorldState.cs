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

        /// <summary>The hero with this entity id, dead or alive. Null when there is none, so untrusted ids are safe to pass.</summary>
        public HeroState? FindHero(int entityId) => entityId >= 1 && entityId <= Heroes.Length ? Heroes[entityId - 1] : null;

        /// <summary>These gates fall, for good. From now on everyone walks through, and those on their way look for a shorter one.</summary>
        public void DropGates(int flags)
        {
            if ((FallenGates | flags) == FallenGates) return;
            FallenGates |= flags;
            foreach (var hero in Heroes) hero.ForgetRoute();
        }

        /// <summary>A new id for one attack or cast. Starts at 1 and goes up. Call it in seat order when several start on one tick.</summary>
        public int TakeCastId() => _nextCastId++;

        /// <summary>
        /// Sends a shot from where the hero stands now, along the aim of its cast, or its facing when there is no cast.
        /// It takes the hero's damage bonus of this moment with it, and may hit the other team.
        /// </summary>
        public Projectile FireShot(HeroState owner, int castId, ShotDef shot)
        {
            var fired = new Projectile(_nextProjectileId++, owner.EntityId, castId, owner.Team == Team.Blue ? Team.Red : Team.Blue,
                shot, owner.Position, owner.Cast?.Aim ?? owner.Facing, Tick, owner.AttackerBp);
            Projectiles = With(Projectiles, fired);
            return fired;
        }

        /// <summary>
        /// Sends the shot of a ranged basic after its target, from where the hero stands now. It takes the hero's damage bonus of
        /// this moment with it.
        /// </summary>
        public FollowingShot FireFollowingShot(HeroState owner, int castId, int targetId)
        {
            var fired = new FollowingShot(_nextProjectileId++, owner.EntityId, castId, targetId, owner.Def.Basic, owner.Position, Tick, owner.AttackerBp);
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
            // The last list, so leaving it out when it is empty is as clear as a zero. A match without ranged basics keeps its checksums.
            if (FollowingShots.Length == 0) return;
            hasher.AddLength(FollowingShots.Length);
            foreach (var shot in FollowingShots) shot.WriteTo(hasher);
        }
    }
}
