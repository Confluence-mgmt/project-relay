using System;
using System.Collections.Generic;
using System.Linq;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Server
{
    /// <summary>
    /// What one team may know. Everything about the match that goes to a player comes through here, so this is the one place
    /// that keeps a hidden enemy hidden (SPEC sections 06, 21 and 38). It changes nothing in the match.
    /// </summary>
    internal sealed class TeamView
    {
        private static readonly SightMap OpenGround = new SightMap(Array.Empty<MapRect>(), Array.Empty<MapRect>());

        private readonly SightMap _sight;
        private readonly bool[] _seen = new bool[WorldState.SeatCount];
        private readonly Vec2?[] _lastSeen = new Vec2?[WorldState.SeatCount];

        // The numbers of the match go up with everything anyone does. A gap in them would tell a player that someone he does not
        // see is attacking. So each team gets numbers of its own, handed out when it first hears of something.
        private readonly Dictionary<(int CastId, bool IsNameless), int> _castNames = new Dictionary<(int, bool), int>();
        private int _lastEventNumber;

        /// <param name="team">Whose view.</param>
        /// <param name="sight">The walls and brush. Null for open ground, where only the distance counts.</param>
        public TeamView(Team team, SightMap? sight)
        {
            Team = team;
            _sight = sight ?? OpenGround;
        }

        public Team Team { get; }

        /// <summary>What this team was told of the fight.</summary>
        public MatchTally Tally { get; } = new MatchTally();

        /// <summary>Works out who is seen now. Call it between steps.</summary>
        /// <param name="world">The match.</param>
        /// <param name="wasAlive">By seat, who lived when the last tick began. Whoever died on it still saw what happened on it.</param>
        public void Look(WorldState world, IReadOnlyList<bool> wasAlive)
        {
            var viewers = world.Heroes.Where(h => h.Team == Team && (h.IsAlive || wasAlive[h.Seat])).Select(h => new Viewer(h.Position, Vision.HeroRadiusMm)).ToArray();
            foreach (var hero in world.Heroes)
            {
                // World.Tick is the next tick. The places are those at the end of the one before.
                bool isRevealed = Vision.IsRevealed(hero.BrushRevealEndTick, world.Tick - 1);
                _seen[hero.Seat] = hero.Team == Team || _sight.TeamSees(viewers, hero.Position, isRevealed);
                if (_seen[hero.Seat]) _lastSeen[hero.Seat] = hero.Position;
            }
        }

        /// <summary>True for the own team, and for enemies in sight.</summary>
        public bool Sees(int entityId) => entityId >= 1 && entityId <= _seen.Length && _seen[entityId - 1];

        /// <summary>Where this team last saw the hero. Null when it never did.</summary>
        public Vec2? LastSeen(int entityId) => _lastSeen[entityId - 1];

        /// <summary>
        /// What this team is told of an event. Null when that is nothing. Someone who is not seen has no name in it, and what he
        /// does or what happens to him is not told at all. A hit on somebody who is seen always is.
        /// </summary>
        public CombatEventMessage? Tell(SimEvent e)
        {
            bool isDeed = e.Kind == SimEventKind.AttackStarted || e.Kind == SimEventKind.AttackCancelled || e.Kind == SimEventKind.Miss
                || e.Kind == SimEventKind.CastStarted || e.Kind == SimEventKind.CastReleased || e.Kind == SimEventKind.CastCancelled;
            bool seesSource = Sees(e.SourceId), seesTarget = Sees(e.TargetId);
            // Not even a miss: it would say that the target is out of reach, and its absence that he is not.
            bool isTold = isDeed
                ? seesSource && (seesTarget || e.TargetId == EntityIds.None || e.Kind != SimEventKind.Miss)
                : seesTarget;
            if (!isTold) return null;

            var told = new CombatEventMessage(e.Tick, ++_lastEventNumber, CastName(e.CastId, !seesSource), Name(e.SourceId), Name(e.TargetId), e.Kind, e.Amount, e.Flags);
            Tally.Add(told);
            return told;
        }

        /// <summary>The whole view of one player of this team.</summary>
        /// <param name="world">The match, as it was at the last <see cref="Look"/>.</param>
        /// <param name="seat">Whose. Only this one's cooldowns and effects are in it.</param>
        /// <param name="lastSequence">In the numbers of his connection.</param>
        public SnapshotMessage Show(WorldState world, int seat, int lastSequence)
        {
            var own = world.Heroes[seat];
            if (own.Team != Team) throw new ArgumentException($"Seat {seat} is not in this team.", nameof(seat));
            var heroes = world.Heroes.Where(h => Sees(h.EntityId)).Select(h => h.Windup is AttackWindup windup
                ? HeroSnapshot.From(h, CastName(windup.CastId, false), Name(windup.TargetId))
                : HeroSnapshot.From(h, 0, EntityIds.None));
            int castId = own.Cast is ActiveCast cast ? CastName(cast.CastId, false) : 0;
            return new SnapshotMessage(world.Tick, lastSequence, heroes.ToArray(), OwnSnapshot.From(own, castId, Name(own.OrderTargetId)));
        }

        private int Name(int entityId) => Sees(entityId) ? entityId : EntityIds.None;

        // A hit from someone unseen gets another number than the cast it belongs to, or it would say whose it is.
        private int CastName(int castId, bool isNameless)
        {
            if (!_castNames.TryGetValue((castId, isNameless), out int name)) _castNames.Add((castId, isNameless), name = _castNames.Count + 1);
            return name;
        }
    }
}
