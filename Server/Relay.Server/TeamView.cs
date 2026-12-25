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
        /// <summary>
        /// A dead minion or camp stays in the snapshots this long, so that a game that loses some packets still sees that it died and did not
        /// just walk out of sight. Half a second is seven snapshots.
        /// </summary>
        public const int CorpseTicks = Simulation.TicksPerSecond / 2;

        private static readonly SightMap OpenGround = new SightMap(Array.Empty<MapRect>(), Array.Empty<MapRect>());

        private readonly SightMap _sight;
        private readonly UnitAttacks _attacks;
        private readonly HashSet<int> _seen = new HashSet<int>(); // the real ids
        private readonly HashSet<int> _seenBefore = new HashSet<int>(); // the same when the last tick began
        private readonly List<Viewer> _fallenViewers = new List<Viewer>();
        private readonly int?[] _maxHp = new int?[WorldState.SeatCount]; // by seat, as last seen on him alive
        private readonly UnitNames _names = new UnitNames();
        private readonly List<(UnitSnapshot Unit, int GoneTick)> _corpses = new List<(UnitSnapshot, int)>();
        private List<UnitSnapshot> _units = new List<UnitSnapshot>(); // all it sees, in the order of their names

        // The numbers of the match go up with everything anyone does. A gap in them would tell a player that someone he does not
        // see is attacking. So each team gets numbers of its own, handed out when it first hears of something.
        private readonly Dictionary<(int CastId, bool IsNameless), int> _castNames = new Dictionary<(int, bool), int>();
        private int _lastEventNumber, _lastSmithEvent;
        private readonly int[] _lastAnnouncement = new int[WorldState.SeatCount]; // each player has his own, because gold is his alone

        /// <param name="team">Whose view.</param>
        /// <param name="sight">The walls and brush. Null for open ground, where only the distance counts.</param>
        /// <param name="attacks">What the units are doing, for both teams.</param>
        public TeamView(Team team, SightMap? sight, UnitAttacks attacks)
        {
            Team = team;
            _sight = sight ?? OpenGround;
            _attacks = attacks;
        }

        public Team Team { get; }

        /// <summary>What this team was told of the fight.</summary>
        public MatchTally Tally { get; } = new MatchTally();

        /// <summary>Works out who is seen now. Call it between steps.</summary>
        /// <param name="world">The match.</param>
        /// <param name="wasAlive">By seat, who lived when the last tick began. Whoever died on it still saw what happened on it.</param>
        /// <param name="deaths">Of the tick that was just played, null when none was. Those units are not in the world any more.</param>
        public void Look(WorldState world, IReadOnlyList<bool> wasAlive, IReadOnlyList<UnitDeath>? deaths = null)
        {
            if (deaths != null)
            {
                _seenBefore.Clear();
                _seenBefore.UnionWith(_seen);
            }
            deaths ??= Array.Empty<UnitDeath>();
            _fallenViewers.Clear();
            foreach (var hero in world.Heroes)
                if (hero.Team == Team && !hero.IsAlive && wasAlive[hero.Seat]) _fallenViewers.Add(new Viewer(hero.Position, Vision.HeroRadiusMm));
            foreach (var death in deaths)
            {
                if (death.Team != Team) continue;
                if (LaneNumbers.IsMinion(death.Kind)) _fallenViewers.Add(new Viewer(death.Place, Vision.MinionRadiusMm));
                else if (LaneNumbers.IsStructure(death.Kind)) _fallenViewers.Add(new Viewer(death.Place, Vision.StructureRadiusMm));
            }

            _seen.Clear();
            for (int i = 0; i < world.UnitCount; i++)
            {
                var unit = world.UnitAt(i);
                if (Sees(world, unit)) _seen.Add(unit.Id);
            }
            foreach (var hero in world.Heroes)
                if (hero.IsAlive && _seen.Contains(hero.EntityId)) _maxHp[hero.Seat] = hero.MaxHp;
            NoteDeaths(world, deaths);
            ListUnits(world);
        }

        private bool Sees(WorldState world, in UnitInfo unit)
        {
            if (unit.Team == Team || unit.IsStructure) return true;
            // The place of a camp that is away means nothing.
            if (unit.Kind == UnitKind.Camp && !world.Camps[unit.Id - EntityIds.FirstCamp].State.IsHere) return false;
            // World.Tick is the next tick. The places are those at the end of the one before.
            return SeesPlace(world, unit.Place, Vision.IsRevealed(unit.BrushRevealEndTick, world.Tick - 1));
        }

        private bool SeesPlace(WorldState world, Vec2 place, bool isRevealed)
        {
            if (TeamSight.Sees(world, _sight, Team, place, isRevealed)) return true;
            foreach (var viewer in _fallenViewers)
                if (TeamSight.CanSee(world, _sight, viewer, place, isRevealed)) return true;
            return false;
        }

        /// <summary>Whoever fell on this tick still sees them, as he sees everything else of it.</summary>
        private bool Sees(WorldState world, Rampart rampart) =>
            TeamSight.Sees(world, _sight, Team, rampart) || _fallenViewers.Exists(v => TeamSight.CanSee(world, _sight, v, rampart));

        /// <summary>One of its ends or its middle.</summary>
        private bool Sees(WorldState world, GroundStrip strip) => strip.Team == Team || SeesPlace(world, strip.From, true) || SeesPlace(world, strip.To, true)
            || SeesPlace(world, new Vec2((strip.From.X + strip.To.X) / 2, (strip.From.Y + strip.To.Y) / 2), true);

        /// <summary>A beacon hides in brush as a hero does.</summary>
        private bool Sees(WorldState world, Beacon beacon) => beacon.Team == Team || SeesPlace(world, beacon.Place, false);

        /// <summary>A field is on the ground and hurts, so whoever sees any part of it is told, also in brush.</summary>
        private bool Sees(WorldState world, Resonance field) => field.Team == Team || Resonances.PointsOf(field).Any(p => SeesPlace(world, p, true));

        private void NoteDeaths(WorldState world, IReadOnlyList<UnitDeath> deaths)
        {
            _corpses.RemoveAll(c => c.GoneTick <= world.Tick);
            foreach (var death in deaths)
            {
                if (death.Kind != UnitKind.Camp && !LaneNumbers.IsMinion(death.Kind)) continue;
                if (death.Team != Team && !SeesPlace(world, death.Place, false)) continue;
                _seen.Add(death.VictimId);
                int name = _names.NameOf(death.VictimId);
                int before = _units.FindIndex(u => u.Id == name);
                var facing = before >= 0 ? _units[before].Facing : Direction.From(new Vec2(1, 0));
                CampKind? camp = death.Kind == UnitKind.Camp ? world.Camps[death.VictimId - EntityIds.FirstCamp].State.Kind : (CampKind?)null;
                _corpses.Add((new UnitSnapshot(name, death.Kind, death.Team, death.Place, facing, 0, null, camp), world.Tick + CorpseTicks));
            }
        }

        private void ListUnits(WorldState world)
        {
            var units = new List<UnitSnapshot>(_units.Count + 8);
            for (int i = 0; i < world.Structures.Length; i++)
            {
                ref readonly Structure structure = ref world.Structures[i];
                Direction facing = Direction.From(new Vec2(structure.Team == Team.Blue ? 1 : -1, 0)); // it never turns
                units.Add(new UnitSnapshot(structure.Id, structure.Kind, structure.Team, structure.Place, facing, structure.State.Hp, AttackOf(structure.Id, structure.IsAlive)));
            }
            for (int i = 0; i < world.Camps.Length; i++)
            {
                ref readonly Camp camp = ref world.Camps[i];
                if (!camp.State.IsHere || !_seen.Contains(camp.Id)) continue;
                var attack = camp.State.Tell is CampTell tell ? new UnitAttack(Name(tell.HeroId), tell.LandTick) : (UnitAttack?)null;
                units.Add(new UnitSnapshot(camp.Id, UnitKind.Camp, null, camp.Place, camp.Facing, camp.State.Hp, attack, camp.State.Kind, camp.State.Mode));
            }
            for (int i = 0; i < world.Minions.Length; i++)
            {
                ref readonly Minion minion = ref world.Minions[i];
                if (!_seen.Contains(minion.Id)) continue;
                units.Add(new UnitSnapshot(_names.NameOf(minion.Id), minion.Kind, minion.Team, minion.Place, minion.Facing, minion.State.Hp, AttackOf(minion.Id, minion.IsAlive)));
            }
            foreach (var (corpse, _) in _corpses)
                if (units.FindIndex(u => u.Id == corpse.Id) < 0) units.Add(corpse);
            units.Sort((a, b) => a.Id.CompareTo(b.Id));
            _units = units;
        }

        private UnitAttack? AttackOf(int unitId, bool isAlive) =>
            isAlive && _attacks.Of(unitId) is UnitAttack attack ? new UnitAttack(Name(attack.TargetId), attack.LandTick) : (UnitAttack?)null;

        /// <summary>True for the own team, for structures, for the Smith, whom everybody sees, and for others in sight. By the real id.</summary>
        public bool Sees(int entityId) => entityId == EntityIds.Smith || _seen.Contains(entityId);

        /// <summary>
        /// The real id of someone a player names in an order. <see cref="EntityIds.None"/> for anyone who is not seen now, so the player gets the same
        /// answer as when he made the number up (ruling R62).
        /// </summary>
        public int IdOf(int name)
        {
            int id = _names.IdOf(name);
            return Sees(id) ? id : EntityIds.None;
        }

        /// <summary>
        /// What this team is told of an event. Null when that is nothing. Someone who is not seen has no name in it, and what he
        /// does or what happens to him is not told at all. A hit on somebody who is seen always is.
        /// <para>What minions and gates do to each other is not told either: HP, attacks and deaths of units are in the snapshots, and a
        /// big fight would send hundreds of these a second to everyone.</para>
        /// </summary>
        public CombatEventMessage? Tell(SimEvent e)
        {
            if (IsLaneUnit(e.SourceId) && (IsLaneUnit(e.TargetId) || e.TargetId == EntityIds.None)) return null;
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

        private bool IsOwnHero(int id) => EntityIds.IsHero(id) && (id < EntityIds.FirstHero + WorldState.SeatCount / 2) == (Team == Team.Blue);

        private static bool IsLaneUnit(int id) => EntityIds.IsMinion(id) || EntityIds.IsStructure(id);

        /// <summary>What this team is told of the Smith. Null when that is nothing.</summary>
        public SmithEventMessage? Tell(SmithEvent said, int tick)
        {
            switch (said.Kind)
            {
                // SPEC sections 10 and 38: the line, the seals, the return and the claim are for both sides, also when they name someone in the fog.
                case SmithEventKind.Warned:
                case SmithEventKind.Spawned:
                case SmithEventKind.WindupStarted:
                case SmithEventKind.WindupSkipped:
                case SmithEventKind.AimLocked:
                case SmithEventKind.WaveLeft:
                case SmithEventKind.SealBroken:
                case SmithEventKind.Kneeled:
                case SmithEventKind.ReturnLeft:
                case SmithEventKind.ClaimStarted:
                case SmithEventKind.ClaimBroken:
                case SmithEventKind.Claimed:
                case SmithEventKind.Expired: return SmithEventMessage.From(tick, ++_lastSmithEvent, said);
                // A new kind is told to nobody until someone has thought about who may know.
                default: return null;
            }
        }

        /// <summary>What one player of this team is told of an announcement. Null when that is nothing.</summary>
        public AnnouncementMessage? Tell(MatchEvent e, int seat)
        {
            if (!IsTold(e, seat)) return null;
            // Everybody hears of the death of a hero, so its name is no secret.
            int other = EntityIds.IsHero(e.OtherId) && (e.Kind == MatchEventKind.GoldEarned || e.Kind == MatchEventKind.HeroFell) ? e.OtherId : Name(e.OtherId);
            // Whoever is told that he went home has seen him, but does not any more.
            int unit = e.Kind == MatchEventKind.HeroFell || e.Kind == MatchEventKind.RecallEnded ? e.UnitId : Name(e.UnitId);
            bool hasPlace = e.Kind == MatchEventKind.Spawned || e.Kind == MatchEventKind.SlamStarted || e.Kind == MatchEventKind.SlamLanded
                || e.Kind == MatchEventKind.RecallEnded;
            return new AnnouncementMessage(e.Tick, ++_lastAnnouncement[seat], e.Kind, unit, other, e.Team, hasPlace ? e.Place : (Vec2?)null, e.Amount);
        }

        private bool IsTold(in MatchEvent e, int seat)
        {
            switch (e.Kind)
            {
                // A wave comes by the clock, and whoever sees it sees it. Only heroes and camps are worth a message.
                case MatchEventKind.Spawned: return !EntityIds.IsMinion(e.UnitId) && Sees(e.UnitId);
                // 15:00 is said once, not for everyone who goes.
                case MatchEventKind.Removed: return false;
                // Nobody may learn that a camp out of sight was hit, given up or killed (SPEC section 09: no global steal announcements).
                case MatchEventKind.CampWoke:
                case MatchEventKind.CampGaveUp:
                case MatchEventKind.CampGotHome:
                case MatchEventKind.SlamStarted:
                case MatchEventKind.SlamLanded:
                case MatchEventKind.LevelReached: return Sees(e.UnitId);
                // A fountain heals twice a second. The HP bar shows that. An enemy who comes out of his jungle healed gives no reason for it.
                case MatchEventKind.Healed: return EntityIds.IsCamp(e.OtherId) && Sees(e.UnitId) && (IsOwnHero(e.UnitId) || Sees(e.OtherId));
                // What nothing died for comes every second and is in the snapshots.
                case MatchEventKind.GoldEarned: return e.UnitId == seat + EntityIds.FirstHero && e.OtherId != EntityIds.None;
                case MatchEventKind.RecallStarted: return Sees(e.UnitId);
                // He is home by now. Those saw it who saw him when the tick began, and whoever sees only the fountain may not learn where he was.
                case MatchEventKind.RecallEnded: return e.Amount == 1 ? _seenBefore.Contains(e.UnitId) : Sees(e.UnitId);
                case MatchEventKind.HeroFell:
                case MatchEventKind.OvertimeStarted:
                case MatchEventKind.RingChanged:
                case MatchEventKind.MatchEnded: return true;
                // A new kind is told to nobody until someone has thought about who may know.
                default: return false;
            }
        }

        /// <summary>The whole view of one player of this team.</summary>
        /// <param name="world">The match, as it was at the last <see cref="Look"/>.</param>
        /// <param name="seat">Whose. Only this one's cooldowns, effects and gold are in it.</param>
        /// <param name="lastSequence">In the numbers of his connection.</param>
        /// <param name="hasUnits">False in a match with nothing but heroes.</param>
        public SnapshotMessage Show(WorldState world, int seat, int lastSequence, bool hasUnits)
        {
            var own = world.Heroes[seat];
            if (own.Team != Team) throw new ArgumentException($"Seat {seat} is not in this team.", nameof(seat));
            var heroes = world.Heroes.Where(h => Sees(h.EntityId)).Select(h =>
            {
                bool isImmune = world.Tick < h.ImmuneEndTick;
                return h.Windup is AttackWindup windup
                    ? HeroSnapshot.From(h, CastName(windup.CastId, false), Name(windup.TargetId), isImmune)
                    : HeroSnapshot.From(h, 0, EntityIds.None, isImmune, MaxHpOf(h));
            }).ToArray();
            int castId = own.Cast is ActiveCast cast ? CastName(cast.CastId, false) : 0;
            var mine = OwnSnapshot.From(own, castId, Name(own.OrderTargetId));
            // Only a wrong rule could raise more of them than fit. Then the oldest ones count.
            var ramparts = world.Ramparts.Where(r => Sees(world, r)).Take(SnapshotMessage.MaxRamparts).Select(r => RampartSnapshot.From(r)).ToArray();
            var strips = Echoes.Of(world).Where(s => Sees(world, s)).Select(s => StripSnapshot.Of(s)).ToArray();
            var mystic = MysticSnapshot.From(world, own.EntityId, b => Sees(world, b), f => Sees(world, f));
            if (!hasUnits) return new SnapshotMessage(world.Tick, lastSequence, heroes, mine, ramparts: ramparts, strips: strips, mystic: mystic);

            var smith = SmithSnapshot.From(world.SmithMemory, world.Tick);
            SnapshotMessage With(IReadOnlyList<UnitSnapshot> units) => new SnapshotMessage(world.Tick, lastSequence, heroes, mine, MatchOf(world, seat, units), ramparts, smith, strips, mystic);
            var all = With(_units);
            return _units.Count <= MatchSnapshot.MaxUnits && MessageCodec.Fits(all) ? all : With(Nearest(own.Position, count => MessageCodec.Fits(With(NearestOf(own.Position, count)))));
        }

        /// <summary>
        /// An enemy who lies dead may be buying (docs/design/ITEMS.md). So until he is seen alive again he keeps the max health that this team last saw on him, as he
        /// keeps his items in <see cref="ScoreSheet"/>. Whoever was never seen alive has what his level gives.
        /// </summary>
        private int MaxHpOf(HeroState hero) =>
            hero.Team == Team || hero.IsAlive ? hero.MaxHp
            : _maxHp[hero.Seat] ?? (hero.Def.Stats is HeroStats stats ? new StatSheet(stats, hero.Level, Array.Empty<StatStack>())[StatKind.Health] : hero.Def.MaxHp);

        /// <summary>As many as fit, for a fight that is bigger than a packet. Gates and camps first, then the living minions nearest to the player's own hero, then the dead ones.</summary>
        private IReadOnlyList<UnitSnapshot> Nearest(Vec2 place, Predicate<int> fits)
        {
            int low = 0, high = Math.Min(_units.Count, MatchSnapshot.MaxUnits + 1); // low fits, high does not
            while (high - low > 1)
            {
                int middle = (low + high) / 2;
                if (fits(middle)) low = middle;
                else high = middle;
            }
            return NearestOf(place, low);
        }

        private UnitSnapshot[] NearestOf(Vec2 place, int count) =>
            _units.OrderBy(u => !EntityIds.IsMinion(u.Id) ? 0 : u.Hp > 0 ? 1 : 2).ThenBy(u => (u.Position - place).LengthSquared).ThenBy(u => u.Id)
                .Take(count).OrderBy(u => u.Id).ToArray();

        private MatchSnapshot MatchOf(WorldState world, int seat, IReadOnlyList<UnitSnapshot> units)
        {
            var timers = Array.ConvertAll(world.Camps, c =>
            {
                var timer = c.State.TimerFor(Team);
                return new CampTimerSnapshot(c.Id, timer.Kind, timer.ReturnTick);
            });
            return new MatchSnapshot(MatchBooks.GoldOf(world, seat), MatchBooks.PhaseOf(world), timers, MatchBooks.ReturnsOf(world), units, BagSnapshot.From(world.Heroes[seat].Bag), SpecsOf(world));
        }

        // The one place where a pick of the enemy could get out before its time.
        private SpecSnapshot[] SpecsOf(WorldState world) =>
            Array.ConvertAll(world.Heroes, h => new SpecSnapshot(h.Seat, SpecChoice.KnownTo(Team, world.Choices, world.Tick, h.Seat), h.Spec.Spec == SpecId.Hunter ? h.Memory.Hunt : default));

        private int Name(int entityId) => Sees(entityId) ? _names.NameOf(entityId) : EntityIds.None;

        // A hit from someone unseen gets another number than the cast it belongs to, or it would say whose it is.
        private int CastName(int castId, bool isNameless)
        {
            if (!_castNames.TryGetValue((castId, isNameless), out int name)) _castNames.Add((castId, isNameless), name = _castNames.Count + 1);
            return name;
        }
    }
}
