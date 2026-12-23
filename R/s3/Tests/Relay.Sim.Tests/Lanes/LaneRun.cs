using Relay.Sim;

namespace Relay.Sim.Tests.Lanes
{
    /// <summary>
    /// A small battle on one straight road along x, in the order the rules ask for: everyone decides from the same places,
    /// then they walk, then everything lands. Blue ids are below 1000. The red twin of a unit has its id plus 1000.
    /// </summary>
    internal sealed class LaneRun
    {
        private readonly bool _swap;
        private readonly SortedDictionary<int, LaneUnit> _units = new();
        private readonly List<(int Lands, int From, int To, int Damage)> _shots = new();

        /// <param name="swap">Everything a test puts in is given to the other side, mirrored.</param>
        public LaneRun(bool swap = false) => _swap = swap;

        public int Tick { get; private set; }
        public SortedDictionary<int, MinionState> Minions { get; } = new();
        public SortedDictionary<int, StructureState> Structures { get; } = new();

        /// <summary>What happened, told from the side a test put in.</summary>
        public List<string> Log { get; } = new();

        /// <summary>Every state there ever was.</summary>
        public List<object> States { get; } = new();

        public LaneRun Put(int id, UnitKind kind, int x, int y = 0)
        {
            var team = (id < 1000) != _swap ? Team.Blue : Team.Red;
            _units[Id(id)] = new LaneUnit(Id(id), kind, team, new Vec2(_swap ? -x : x, y));
            if (LaneNumbers.IsMinion(kind)) Minions[Id(id)] = MinionState.Spawn(kind, Tick);
            if (LaneNumbers.IsStructure(kind)) Structures[Id(id)] = StructureState.AtStart(kind);
            return this;
        }

        public void MoveHero(int id, int x, int y) => Put(id, UnitKind.Hero, x, y);

        /// <summary>Seen from the side a test put in.</summary>
        public Vec2 PlaceOf(int id) => Seen(_units[Id(id)].Place);

        /// <param name="hits">Heroes who hurt heroes on this tick.</param>
        public void Step(params (int From, int To)[] hits)
        {
            int told = Log.Count;
            var before = _units.Values.ToArray();
            var landing = new List<(int From, int To, int Damage)>();
            foreach (var me in before)
            {
                LaneEvent what;
                var place = me.Place;
                if (Minions.TryGetValue(me.Id, out var minion))
                {
                    var turn = minion.Act(Tick, me, isOnRoad: Math.Abs(place.Y) <= 4000, before);
                    Minions[me.Id] = turn.Next;
                    what = turn.Event;
                    int ahead = me.Team == Team.Blue ? 100_000 : -100_000;
                    place = turn.Walk switch
                    {
                        MinionWalk.AlongRoad => Toward(place, new Vec2(ahead, 0)),
                        MinionWalk.ToTarget => Toward(place, before.Single(u => u.Id == turn.TargetId).Place),
                        MinionWalk.BackToRoad => Toward(place, new Vec2(place.X, 0)),
                        _ => place,
                    };
                    _units[me.Id] = new LaneUnit(me.Id, me.Kind, me.Team, place);
                    if (turn.Walk != MinionWalk.Stay || what.Kind != LaneEventKind.None)
                        Log.Add($"{Tick} {Id(me.Id)} {turn.Walk} {Id(turn.TargetId)} {what.Kind} {Id(what.TargetId)} {what.Damage} at {Seen(place)}");
                }
                else if (Structures.TryGetValue(me.Id, out var structure))
                {
                    var turn = structure.Act(Tick, me, before);
                    Structures[me.Id] = turn.Next;
                    what = turn.Event;
                    if (what.Kind != LaneEventKind.None) Log.Add($"{Tick} {Id(me.Id)} {what.Kind} {Id(what.TargetId)} {what.Damage}");
                }
                else continue;

                if (what.Kind == LaneEventKind.Struck) landing.Add((me.Id, what.TargetId, what.Damage));
                if (what.Kind == LaneEventKind.ShotLeft)
                {
                    long way = (before.Single(u => u.Id == what.TargetId).Place - me.Place).Length;
                    _shots.Add((Tick + 1 + (int)(way * 30 / LaneNumbers.Of(me.Kind).ShotMmPerSec), me.Id, what.TargetId, what.Damage));
                }
            }

            landing.AddRange(_shots.Where(s => s.Lands == Tick).Select(s => (s.From, s.To, s.Damage)));
            foreach (var (from, to, damage) in landing)
            {
                int taken = 0;
                if (Minions.TryGetValue(to, out var minion)) (Minions[to], taken) = Lose(minion.Hit(Tick, damage));
                else if (Structures.TryGetValue(to, out var structure)) (Structures[to], taken) = Lose(structure.Hit(Tick, damage, 10_000));
                Log.Add($"{Tick} {Id(from)} hurts {Id(to)} for {taken}");
            }
            foreach (var (from, to) in hits)
            {
                var victim = _units[Id(to)].Place;
                foreach (int id in Minions.Keys.ToArray())
                    if (_units[id].Team == _units[Id(to)].Team) Minions[id] = Minions[id].SeeAllyHurt(Tick, _units[id].Place, Id(from), victim);
                foreach (int id in Structures.Keys.ToArray())
                    if (_units[id].Team == _units[Id(to)].Team) Structures[id] = Structures[id].SeeAllyHurt(Tick, _units[id].Place, Id(from), victim);
            }

            // Within a tick the order of the ids means nothing, and the other side has the other ids.
            Log.Sort(told, Log.Count - told, StringComparer.Ordinal);

            States.AddRange(Minions.Values.Cast<object>());
            States.AddRange(Structures.Values.Cast<object>());
            foreach (int id in Minions.Where(m => m.Value.Hp == 0).Select(m => m.Key).ToArray())
            {
                Minions.Remove(id);
                _units.Remove(id);
            }
            foreach (var (id, structure) in Structures)
                if (structure.Hp == 0) _units[id] = new LaneUnit(id, _units[id].Kind, _units[id].Team, _units[id].Place, isAlive: false);
            Tick++;
        }

        private static (T, int) Lose<T>(LaneHit<T> hit) where T : struct => (hit.Next, hit.Taken);

        private static Vec2 Toward(Vec2 from, Vec2 goal)
        {
            var way = goal - from;
            return way.LengthSquared <= 133 * 133 ? goal : from + Direction.From(way).Offset(133);
        }

        private Vec2 Seen(Vec2 place) => _swap ? new Vec2(-place.X, place.Y) : place;

        private int Id(int id) => !_swap || id == 0 ? id : id < 1000 ? id + 1000 : id - 1000;
    }
}
