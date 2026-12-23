using System;
using System.Collections.Generic;
using System.Linq;
using Relay.Sim;

namespace Relay.Tools.Matrix
{
    /// <summary>One thing a player can do: the basic attack or a button. A button that only dashes is played both ways, at the foe and away.</summary>
    /// <param name="Slot">Null for the basic.</param>
    public sealed record Press(string Name, AbilitySlot? Slot, bool Away = false)
    {
        public static IReadOnlyList<Press> Of(HeroDef hero)
        {
            var all = new List<Press> { new Press("basic", null) };
            foreach (AbilitySlot slot in Enum.GetValues<AbilitySlot>())
            {
                if (!(hero.Ability(slot) is AbilityDef ability)) continue;
                all.Add(new Press(slot.ToString(), slot));
                if (ability.Dash.HasValue && !ability.Strikes.HasValue && !ability.Shot.HasValue) all.Add(new Press(slot + " away", slot, Away: true));
            }
            return all;
        }

        /// <summary>Null for the basic.</summary>
        public AbilityDef? AbilityOf(HeroDef hero) => Slot is AbilitySlot slot ? hero.Ability(slot) : null;

        public bool IsShot(HeroDef hero) => AbilityOf(hero) is AbilityDef ability ? ability.Shot.HasValue : hero.Basic.ProjectileSpeedMmPerSec > 0;

        /// <summary>Center to center, the furthest place where it does something. 0 for a guard.</summary>
        public int ReachMm(HeroDef hero)
        {
            if (!(AbilityOf(hero) is AbilityDef a)) return hero.Basic.RangeMm;
            int reach = Math.Max(a.Strikes?.RangeMm ?? 0, a.Finisher?.RangeMm ?? 0);
            if (a.Dash is DashDef dash && !Away) reach = Math.Max(reach, dash.DistanceMm + (dash.Hit.HasValue ? 2 * hero.RadiusMm : 0));
            if (a.Wall is WallDef wall) reach = Math.Max(reach, wall.RangeMm + wall.HurtsWithinMm);
            if (a.Resonance is ResonanceDef field) reach = Math.Max(reach, field.RangeMm + field.RadiusMm);
            if (a.Beacon is BeaconDef beacon) reach = Math.Max(reach, beacon.RangeMm);
            return Math.Max(reach, a.Shot?.RangeMm ?? 0);
        }

        /// <summary>The ticks from the press until nothing of it is left: control is back, the shot has landed, the stun is over.</summary>
        public int LengthTicks(HeroDef hero)
        {
            if (!(AbilityOf(hero) is AbilityDef a)) return hero.Basic.WindupTicks + 2 + Flight(hero.Basic.RangeMm, hero.Basic.ProjectileSpeedMmPerSec);
            int length = Math.Max(a.ControlTick, a.LastEffectTick + 1);
            if (a.Guard is GuardDef guard) length = Math.Max(length, guard.WindowTicks);
            if (a.Shot is ShotDef shot) length = Math.Max(length, shot.ReleaseTick + Flight(shot.RangeMm, shot.SpeedMmPerSec));
            if (a.Wall is WallDef wall) length = Math.Max(length, wall.RiseTick + wall.Ticks);
            if (a.Resonance is ResonanceDef field) length = Math.Max(length, field.StartTick + field.EveryTicks * field.Pulses + 1);
            foreach (HitStatus? status in new[] { a.Strikes?.Status, a.Finisher?.Status, a.Dash?.Hit?.Status })
                if (status is HitStatus s && s.Kind == StatusKind.Stun) length = Math.Max(length, a.LastEffectTick + s.Ticks + 1);
            return length + 1;
        }

        /// <summary>
        /// What it can do to someone who stands in the way and cannot act: tick after the press, damage. Fighting games call the first tick
        /// the startup.
        /// </summary>
        public IReadOnlyList<(int Tick, int Damage)> Hits(HeroDef hero)
        {
            if (!(AbilityOf(hero) is AbilityDef a)) return new[] { (hero.Basic.WindupTicks, hero.Basic.Damage) };
            var hits = new List<(int, int)>();
            foreach (StrikeDef? strikes in new[] { a.Strikes, a.Finisher })
                if (strikes is StrikeDef s) hits.AddRange(Enumerable.Range(0, s.Count).Select(i => (s.FirstTick + i * s.EveryTicks, s.Damage)));
            if (!Away && a.Dash is DashDef dash && dash.Hit is DashHitDef hit) hits.Add((dash.FirstTick, hit.Damage));
            if (a.Shot is ShotDef shot) hits.Add((shot.ReleaseTick, shot.Damage));
            if (a.Wall is WallDef wall && wall.Damage > 0) hits.Add((wall.RiseTick, wall.Damage));
            if (a.Resonance is ResonanceDef field) hits.AddRange(Enumerable.Range(1, field.Pulses).Select(i => (field.StartTick + i * field.EveryTicks, field.Damage)));
            return hits;
        }

        /// <summary>Half the angle of everything it does to one side only, each once. Empty when it has no such edge.</summary>
        public IReadOnlyList<int> HalfAngles(HeroDef hero)
        {
            if (!(AbilityOf(hero) is AbilityDef a)) return Array.Empty<int>();
            return new[] { a.Strikes?.HalfAngleDegrees, a.Finisher?.HalfAngleDegrees, a.Guard?.HalfAngleDegrees }.OfType<int>().Distinct().OrderBy(d => d).ToArray();
        }

        private static int Flight(int rangeMm, int speedMmPerSec) => speedMmPerSec == 0 ? 0 : (rangeMm * Simulation.TicksPerSecond + speedMmPerSec - 1) / speedMmPerSec;
    }
}
