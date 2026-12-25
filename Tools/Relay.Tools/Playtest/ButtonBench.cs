using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Relay.Sim;

namespace Relay.Tools.Playtest
{
    /// <summary>
    /// Every button of every hero, pressed as a player presses it: how long until something happens, whether the body shows where it goes, how often it does
    /// nothing at all, and whether it hits someone with eyes.
    /// </summary>
    public static class ButtonBench
    {
        private const int Shots = 300, ShotsOfOthers = 3_000;

        /// <summary>A press that is not answered by then feels like none: 0.2 seconds.</summary>
        public const int AnswerTicks = 6;

        /// <summary>A body that looks further away from the cursor than this points somewhere else.</summary>
        private const int OffDegrees = 30;

        /// <summary>The first tick on which it does what it is for: a blow lands, a shot leaves, a dash moves, a guard stands, a wall rises.</summary>
        public static int PressTick(AbilityDef a)
        {
            var ticks = new List<int>();
            if (a.Strikes is StrikeDef strikes) ticks.Add(strikes.FirstTick);
            if (a.Shot is ShotDef shot) ticks.Add(shot.ReleaseTick);
            if (a.Guard.HasValue) ticks.Add(0);
            if (a.Wall is WallDef wall) ticks.Add(wall.RiseTick);
            if (a.Area is AreaDef area) ticks.Add(area.FirstTick);
            if (a.Beacon is BeaconDef beacon) ticks.Add(beacon.RiseTick);
            if (a.Resonance is ResonanceDef field) ticks.Add(field.StartTick);
            // The slide of a kick is not what the kick is for.
            if (a.Dash is DashDef dash && ticks.Count == 0) ticks.Add(dash.FirstTick);
            return ticks.Min();
        }

        public static void Measure(Sheet to, IReadOnlyList<HeroSheet> heroes, PlaytestData data, PersonProfile person)
        {
            var ours = data.WorldOf("ours") ?? throw new InvalidOperationException($"{PlaytestData.Path} does not say how big our world is.");
            foreach (var hero in heroes)
            {
                int near = Math.Min(hero.Def.Basic.RangeMm, 5_000) - 300;
                foreach (var slot in Enum.GetValues<AbilitySlot>())
                {
                    if (!(hero.Def.Ability(slot) is AbilityDef ability)) continue;
                    string name = $"{hero.Name}.{slot}";
                    to.Set($"{name}.press_s", MeasuredPressTick(hero.Def, slot, ability) / 30.0);
                    to.Set($"{name}.rooted_s", RootedTicks(hero.Def, slot, ability) / 30.0);
                    var (off, look) = BodyOff(hero.Def, slot, ability);
                    to.Set($"{name}.body_off_percent", off, look);
                    var (dead, ticks) = DeadPresses(hero.Def, slot, near);
                    to.Set($"{name}.dead_press_percent", dead, ticks);
                    if (ability.Guard is GuardDef guard) to.Set($"{name}.guard_s", guard.WindowTicks / 30.0,
                        guard.LaterTakenBp > 0 ? "it stops the first hit in full" : "");
                    if (Dodge.ReachOf(ability) == 0) continue;
                    var chance = Dodge.Ours(hero.Def, slot, heroes[0].Def, ours, person, Shots, 98);
                    to.Set($"{name}.hit_percent", chance.Average(), Far(chance, Dodge.DistancesOf(Dodge.ReachOf(ability) / 1000.0, ours)));
                }
            }
            foreach (var known in data.Known)
                if (known.Width > 0 && data.WorldOf(known.Game) is KnownWorld world)
                    to.Set($"known.{known.Name.Split(',')[0].Replace(' ', '_')}.hit_percent", Dodge.Known(known, world, person, ShotsOfOthers, 98).Average());

            to.Set("brush.reveal_s", Vision.RevealTicks / 30.0);
            to.Set("controls.attack_move", Enum.GetNames<Verb>().Any(n => n.Contains("AttackMove", StringComparison.Ordinal)) ? 1 : 0);
            var chases = heroes.Where(h => h.Def.Basic.ProjectileSpeedMmPerSec == 0).SelectMany(h => heroes.Select(p => (Text: $"{h.Name} after {p.Name}", Hits: ChaseHits(h.Def, p.Def)))).OrderByDescending(c => c.Hits).ToArray();
            if (chases.Length > 0) to.Set("controls.chase_hits", chases[0].Hits, string.Join(", ", chases.Select(c => $"{c.Text} {c.Hits}")));
            to.Set("controls.fights_back", HitsWhoStandsBesideHim(heroes[0].Def, null) ? 1 : 0);
            to.Set("controls.hold_fights_back", HitsWhoStandsBesideHim(heroes[0].Def, Verb.Hold) ? 1 : 0);
        }

        private static string Far(double[] chance, double[] places) =>
            string.Join(", ", chance.Select((c, i) => string.Create(CultureInfo.InvariantCulture, $"{c:0}% from {places[i]:0.0} m")));

        /// <summary>Played, not read from the numbers: until damage, a shot in the air, a step or an open guard.</summary>
        private static int MeasuredPressTick(HeroDef hero, AbilitySlot slot, AbilityDef ability)
        {
            var ring = new Ring(hero, hero, 1.5);
            ring.Press(slot, new Vec2(1_500, 0));
            for (int t = 0; t < 90; t++)
            {
                Vec2 before = ring.Me.Position;
                var tick = ring.Step();
                bool isDone = ability.Guard.HasValue ? ring.Me.Guard.HasValue
                    : ability.Area is AreaDef area ? t == area.FirstTick
                    : ability.Shot.HasValue || ability.Wall.HasValue || ability.Beacon.HasValue || ability.Resonance.HasValue ? tick.Events.Any(e => e.Kind == SimEventKind.CastReleased)
                    : ability.Strikes.HasValue ? tick.Events.Any(e => e.Kind == SimEventKind.Damage)
                    : ring.Me.Position != before || tick.Events.Any(e => e.Kind == SimEventKind.Damage);
                if (isDone) return t;
            }
            return 90;
        }

        /// <summary>How long a press takes his legs away from the player who wants to walk on.</summary>
        private static int RootedTicks(HeroDef hero, AbilitySlot slot, AbilityDef ability)
        {
            var ring = new Ring(hero, hero, 30);
            ring.Press(slot, new Vec2(1_500, 0));
            int held = 0;
            for (int t = 0; t < 120; t++)
            {
                ring.Order(0, Verb.Move, ring.Me.Position + new Vec2(0, 15_000));
                ring.Step();
                // A pure dash is itself the way to move.
                if (!ring.Me.CanWalk && !(ability.Dash?.MovesOn(t) == true && !ability.Shot.HasValue)) held++;
            }
            return held;
        }

        /// <summary>He walks one way and presses another, all eight against all eight. For how much of the time it lasts does his body look away from the cursor?</summary>
        public static (double Percent, string Where) BodyOff(HeroDef hero, AbilitySlot slot, AbilityDef ability)
        {
            int lasts = Math.Max(1, Math.Max(ability.ControlTick, ability.Guard?.WindowTicks ?? 0));
            int off = 0, all = 0;
            string where = "";
            for (int walk = 0; walk < 8; walk++)
                for (int aim = 0; aim < 8; aim++)
                {
                    var ring = new Ring(hero, hero, 40);
                    Vec2 way = Compass(walk), cursor = Compass(aim);
                    for (int t = -10; t < lasts; t++)
                    {
                        if (t % 5 == 0) ring.Order(0, Verb.Move, ring.Me.Position + way);
                        if (t == 0) ring.Press(slot, cursor);
                        ring.Step();
                        if (t < 0) continue;
                        all++;
                        if (!LooksAway(ring.Me.Facing, cursor)) continue;
                        off++;
                        if (where == "") where = $"walks {walk * 45} degrees, cursor at {aim * 45}, from tick {t} of {lasts}";
                    }
                }
            return (100.0 * off / all, where);
        }

        public static bool LooksAway(Direction body, Vec2 cursor) => !Angles.WithinHalfAngle(body, cursor, OffDegrees);

        private static Vec2 Compass(int eighth) => new Vec2((int)(10_000 * Math.Cos(eighth * Math.PI / 4)), (int)(10_000 * Math.Sin(eighth * Math.PI / 4)));

        /// <summary>He hits someone with basics and presses at any moment of it. How many presses does nobody answer?</summary>
        public static (double Percent, string Where) DeadPresses(HeroDef hero, AbilitySlot slot, int distanceMm)
        {
            int period = hero.Basic.PeriodTicks;
            var dead = new List<int>();
            for (int offset = 0; offset < period; offset++)
            {
                var ring = new Ring(hero, new HeroDef(1_000_000, 5_000, 500, hero.Basic), distanceMm / 1000.0);
                ring.Order(0, Verb.AttackTarget, default, ring.Foe.EntityId);
                for (int t = 0; t < period + offset; t++) ring.Step();
                ring.Press(slot, new Vec2(distanceMm, 0));
                bool isAnswered = false;
                for (int t = 0; t < AnswerTicks; t++) isAnswered |= ring.Step().Events.Any(e => e.Kind == SimEventKind.CastStarted && e.SourceId == ring.Me.EntityId);
                if (!isAnswered) dead.Add(offset);
            }
            return (100.0 * dead.Count / period, dead.Count == 0 ? "" : $"ticks {dead[0]} to {dead[^1]} of the {period} of an attack");
        }

        private static int ChaseHits(HeroDef hunter, HeroDef prey)
        {
            var ring = new Ring(hunter, prey, 1.5);
            ring.Order(0, Verb.AttackTarget, default, ring.Foe.EntityId);
            int hits = 0;
            for (int t = 0; t < 150; t++)
            {
                if (t % 15 == 0) ring.FoeWalks(1, 0);
                hits += ring.Step().Events.Count(e => e.Kind == SimEventKind.Damage && e.TargetId == ring.Foe.EntityId);
            }
            return hits;
        }

        /// <summary>Someone stands beside him and hits him. Does he begin an attack within three seconds of this order, or of none?</summary>
        public static bool HitsWhoStandsBesideHim(HeroDef hero, Verb? order)
        {
            var ring = new Ring(hero, hero, 1.5);
            ring.Order(3, Verb.AttackTarget, default, ring.Me.EntityId);
            if (order is Verb verb) ring.Order(0, verb, default, verb == Verb.AttackTarget ? ring.Foe.EntityId : EntityIds.None);
            for (int t = 0; t < 90; t++)
                if (ring.Step().Events.Any(e => e.Kind == SimEventKind.AttackStarted && e.SourceId == ring.Me.EntityId)) return true;
            return false;
        }
    }
}
