using System;
using System.Collections.Generic;
using System.Linq;
using Relay.Sim;

namespace Relay.Tools.Playtest
{
    /// <summary>Someone whose hands and eyes are a person's. Every number has its source in docs/design/PLAYTEST.md.</summary>
    public sealed record PersonProfile
    {
        /// <summary>From something on the screen to the hand that starts to move.</summary>
        public double ReactionSeconds { get; init; } = 0.25;
        public double ReactionSpread { get; init; } = 0.05;

        /// <summary>A mouse way takes a + b * log2(way / size + 1) seconds (Fitts), and ends beside the point with a spread of size / 4.133.</summary>
        public double MouseA { get; init; } = 0.094;
        public double MouseB { get; init; } = 0.174;

        /// <summary>Of the way the foe will have walked when the shot arrives, this much is aimed ahead on average.</summary>
        public double Lead { get; init; } = 0.7;
        public double LeadSpread { get; init; } = 0.4;

        /// <summary>Up to this many seconds until he sees that a button is ready again.</summary>
        public double NoticeSeconds { get; init; } = 2;

        /// <summary>How often he misses a threat, and lets a chance to press go by.</summary>
        public double Misses { get; init; } = 0.25;
        public double Hesitates { get; init; } = 0.35;

        /// <summary>How wrong he is about who would win.</summary>
        public double Misjudges { get; init; } = 0.25;

        /// <summary>
        /// The same head with the hands of a machine. If he does badly too, the head is at fault and not the bots: that is what he is for.
        /// </summary>
        public static readonly PersonProfile Machine = new() { ReactionSeconds = 0.15, ReactionSpread = 0, MouseA = 0.03, MouseB = 0, Lead = 1, LeadSpread = 0, NoticeSeconds = 0.2, Misses = 0, Hesitates = 0, Misjudges = 0.05 };

        public double DrawReaction(Random random) => Math.Max(0.15, ReactionSeconds + ReactionSpread * Gauss(random));

        /// <summary>Around 0, with a spread of 1.</summary>
        public static double Gauss(Random random) => Math.Sqrt(-2 * Math.Log(1 - random.NextDouble())) * Math.Cos(2 * Math.PI * random.NextDouble());
    }

    /// <summary>
    /// How often an ability hits someone who walks about and steps out of the way as soon as he can. Shooter and target are the same people for our abilities and
    /// for those of other games, so the two numbers can be compared. Ours are thrown in the real rules, the others follow from their numbers.
    /// </summary>
    public static class Dodge
    {
        /// <summary>Useful places are parts of the reach.</summary>
        private static readonly double[] Places = { 0.4, 0.7, 1.0 };

        public static double[] DistancesOf(double reach, KnownWorld world) => Places.Select(p => p * Math.Min(reach, world.Far)).ToArray();

        /// <summary>In percent, by distance.</summary>
        public static double[] Known(KnownAbility ability, KnownWorld world, PersonProfile person, int count, int seed) =>
            DistancesOf(ability.Range, world).Select((d, i) => Share(ability, world, person, d, count, seed + i)).ToArray();

        private static double Share(KnownAbility a, KnownWorld world, PersonProfile person, double distance, int count, int seed)
        {
            const double step = 1 / 120.0;
            var random = new Random(seed);
            int hits = 0;
            for (int n = 0; n < count; n++)
            {
                double way = 2 * Math.PI * random.NextDouble(), vx = Math.Cos(way) * world.Walk, vy = Math.Sin(way) * world.Walk;
                double flight = a.Press + (a.Speed > 0 ? distance / a.Speed : 0);
                var (ax, ay) = AimAt(distance, 0, vx, vy, flight, world.Body, person, random);
                double length = Math.Sqrt(ax * ax + ay * ay), ux = ax / length, uy = ay / length;
                double reaction = person.DrawReaction(random), x = distance, y = 0;
                bool hit = false, isOut = false;
                for (double t = 0; !hit && t < a.Press + (a.Speed > 0 ? a.Range / a.Speed : step) + step; t += step)
                {
                    if (t >= reaction && !isOut)
                    {
                        (vx, vy) = WayOut(x, y, ux, uy, a.Width / 2, a.Range, world.Body, a.Speed <= 0);
                        (vx, vy) = (vx * world.Walk, vy * world.Walk);
                        isOut = true;
                    }
                    x += vx * step;
                    y += vy * step;
                    double along = x * ux + y * uy, beside = Math.Abs(-x * uy + y * ux);
                    if (t < a.Press || beside > a.Width / 2 + world.Body || along > a.Range + world.Body) continue;
                    double front = a.Speed > 0 ? (t - a.Press) * a.Speed : along;
                    hit = Math.Abs(along - front) <= world.Body + (a.Speed > 0 ? a.Speed * step / 2 : 0);
                    if (a.Speed <= 0) break;
                }
                if (hit) hits++;
            }
            return 100.0 * hits / count;
        }

        /// <summary>The shooter sees where the target goes, leads by feel and is never exact.</summary>
        private static (double X, double Y) AimAt(double x, double y, double vx, double vy, double flight, double body, PersonProfile person, Random random)
        {
            double lead = Math.Max(0, person.Lead + person.LeadSpread * PersonProfile.Gauss(random)), spread = 2 * body / 4.133;
            return (x + vx * flight * lead + spread * PersonProfile.Gauss(random), y + vy * flight * lead + spread * PersonProfile.Gauss(random));
        }

        /// <summary>The shortest way: to the nearer side of the line, or straight back when that is shorter and it lands at once.</summary>
        private static (double X, double Y) WayOut(double x, double y, double ux, double uy, double half, double range, double body, bool canGoBack)
        {
            double along = x * ux + y * uy, beside = -x * uy + y * ux;
            double toSide = half + body - Math.Abs(beside), back = range + body - along;
            if (canGoBack && back < toSide) return (ux, uy);
            double side = beside >= 0 ? 1 : -1;
            return (-uy * side, ux * side);
        }

        /// <summary>The same with one of our heroes, played with commands on open ground. In percent, by distance.</summary>
        public static double[] Ours(HeroDef hero, AbilitySlot slot, HeroDef target, KnownWorld ours, PersonProfile person, int count, int seed) =>
            DistancesOf(ReachOf(hero.Ability(slot)!) / 1000.0, ours).Select((d, i) => Share(hero, slot, target, person, d, count, seed + i)).ToArray();

        internal static int ReachOf(AbilityDef ability) => Math.Max(ability.Shot?.RangeMm ?? 0, Math.Max(ability.Strikes?.RangeMm ?? 0, Math.Max(ability.Finisher?.RangeMm ?? 0,
            ability.Dash is DashDef dash && dash.Hit.HasValue ? dash.DistanceMm
            : ability.Area is AreaDef area && area.Damage > 0 ? BlastReach(area) : 0)));

        private static int BlastReach(AreaDef area) => area.IsStrip ? area.LengthMm : area.RangeMm + area.RadiusMm / 2;

        private static double Share(HeroDef hero, AbilitySlot slot, HeroDef target, PersonProfile person, double distance, int count, int seed)
        {
            var ability = hero.Ability(slot)!;
            double walk = target.SpeedMmPerSec / 1000.0, body = target.RadiusMm / 1000.0;
            double press = ButtonBench.PressTick(ability) / 30.0;
            double half = ability.Shot is ShotDef shot ? shot.WidthMm / 2000.0 : ability.Area is AreaDef area ? area.RadiusMm / 1000.0 : ability.Dash?.Hit != null ? hero.RadiusMm / 1000.0 : ReachOf(ability) / 1000.0;
            var random = new Random(seed);
            int hits = 0;
            for (int n = 0; n < count; n++)
            {
                var ring = new Ring(hero, target, distance);
                double way = 2 * Math.PI * random.NextDouble(), vx = Math.Cos(way) * walk, vy = Math.Sin(way) * walk;
                double flight = press + (ability.Shot is ShotDef s ? distance * 1000 / s.SpeedMmPerSec : 0);
                var (ax, ay) = AimAt(distance, 0, vx, vy, flight, body, person, random);
                double length = Math.Sqrt(ax * ax + ay * ay), ux = ax / length, uy = ay / length;
                int reaction = (int)Math.Round(person.DrawReaction(random) * 30), last = ability.LastEffectTick + (ability.Shot is ShotDef f ? f.RangeMm * 30 / f.SpeedMmPerSec : 0) + 2;
                ring.Press(slot, new Vec2((int)(ax * 1000), (int)(ay * 1000)));
                ring.FoeWalks(vx, vy);
                bool hit = false;
                for (int t = 0; t <= last && !hit; t++)
                {
                    if (t == reaction)
                    {
                        var (x, y) = ring.FoePlace;
                        var (ox, oy) = WayOut(x, y, ux, uy, half, ReachOf(ability) / 1000.0, body, !ability.Shot.HasValue);
                        ring.FoeWalks(ox, oy);
                    }
                    foreach (var e in ring.Step().Events)
                        hit |= e.Kind == SimEventKind.Damage && e.TargetId == ring.Foe.EntityId;
                }
                if (hit) hits++;
            }
            return 100.0 * hits / count;
        }
    }

    /// <summary>Two heroes on open ground, played with commands. The other four are dead.</summary>
    internal sealed class Ring
    {
        private const int Later = 9_000; // every first charge is there by then

        private readonly Simulation _simulation;
        private readonly List<StampedCommand> _orders = new();
        private int _sequence;

        public Ring(HeroDef me, HeroDef foe, double distance)
        {
            var world = new WorldState(1, new[] { me, me, me, foe, foe, foe }) { Tick = Later };
            _simulation = new Simulation(world);
            foreach (var hero in world.Heroes)
            {
                hero.RaiseTo(StatTable.UltimateLevel);
                if (hero.Seat != 0 && hero.Seat != 3) hero.Hp = 0;
            }
            Me.Position = default;
            Foe.Position = new Vec2((int)Math.Round(distance * 1000), 0);
            Me.Facing = Direction.From(new Vec2(1, 0));
            Foe.Facing = Direction.From(new Vec2(-1, 0));
        }

        public WorldState World => _simulation.World;
        public HeroState Me => World.Heroes[0];
        public HeroState Foe => World.Heroes[3];
        public (double X, double Y) FoePlace => (Foe.Position.X / 1000.0, Foe.Position.Y / 1000.0);

        public void Order(int seat, Verb verb, Vec2 aim = default, int target = EntityIds.None) =>
            _orders.Add(new StampedCommand(World.Tick, new Command(seat, ++_sequence, 0, verb, target, aim.X, aim.Y)));

        public void Press(AbilitySlot slot, Vec2 aim)
        {
            Matrix.Press.Prepare(Me.Def.Ability(slot), Me, Foe);
            Order(0, Verb.CastQ + (int)slot, aim);
        }

        /// <summary>That way until told otherwise.</summary>
        public void FoeWalks(double x, double y)
        {
            double length = Math.Max(1e-9, Math.Sqrt(x * x + y * y));
            Order(3, Verb.Move, Foe.Position + new Vec2((int)(x / length * 20_000), (int)(y / length * 20_000)));
        }

        public TickData Step()
        {
            var tick = _simulation.Step(_orders.ToArray());
            _orders.Clear();
            return tick;
        }
    }
}
