using System;

namespace Relay.Sim
{
    /// <summary>
    /// The answer to a blow that is coming: a guard in the right moment, a dash or a step out of the way, or nothing. It is thrown for
    /// once for each cast it notices, so a bot does not guard everything.
    /// </summary>
    internal sealed class BotReflex
    {
        private const int StepMm = 3_000, LongestTicks = 45, WatchTicks = 25;

        private int _tick = -1; // of the press it waits for
        private int _leftStrip = -1; // the tick of the last one it has thought about
        private BotWish _press;
        private int _stepsFrom = -1, _stepsUntil = -1;

        public void Forget() => _tick = _stepsUntil = -1;

        /// <summary>It is stepping out of the Smith's line, and until the strike has passed it does not walk back into it.</summary>
        public bool IsStepping(int tick) => tick > _stepsFrom && tick <= _stepsUntil;

        public bool IsWaiting(int until) => _tick >= 0 && _tick <= until;

        /// <summary>The press whose moment is now.</summary>
        public BotWish? Due(int tick)
        {
            if (_tick < 0 || tick < _tick) return null;
            _tick = -1;
            return _press;
        }

        /// <summary>
        /// The Smith strikes to a beat, so nobody has to react to him: whoever stands in front decides before the strike how to meet it, and is early or late by as much
        /// as his hand is. With a guard he blocks. Without one he steps off the line when it no longer turns.
        /// </summary>
        private void MeetSmith(BotScene scene)
        {
            var memory = scene.Memory;
            if (!scene.View.Smith.IsHere || scene.View.Smith.IsKneeling || !(BotSmith.NextStrike(scene.Tick) is int leaves) || memory.SmithAnswered == leaves) return;
            int distance = scene.DistanceTo(SmithState.Place), lands = leaves + BotSmith.FlightTicks(distance, scene.Me.Def.RadiusMm);
            if (leaves - scene.Tick > LongestTicks || distance > SmithState.PitRadiusMm || !IsNearestToSmith(scene, distance)) return;
            int error = memory.Smith.Next(2 * scene.Skill.GuardErrorTicks + 1) - scene.Skill.GuardErrorTicks;
            if (BotSmith.GuardFor(scene, lands) is AbilitySlot guard)
            {
                memory.SmithAnswered = leaves;
                if (memory.Smith.Next(100) >= scene.Skill.SmithPercent) return;
                var def = scene.Me.Def.Ability(guard)!.Guard!.Value;
                _tick = Math.Max(scene.Tick, def.IsHeld ? leaves - SmithClock.LockTicks + error : lands - def.WindowTicks / 2 + error);
                // Where the guard points the blow flies back.
                Vec2 aim = SmithState.Place - scene.Me.Place;
                if (scene.NearestFoe(SmithWaves.Return.RangeMm) is SeenHero foe) aim = foe.Place - scene.Me.Place;
                _press = BotWish.Cast(new BotAttack(guard, aim));
                memory.SmithLands = lands;
                return;
            }
            memory.SmithAnswered = leaves;
            if (memory.Smith.Next(100) >= scene.Skill.SmithPercent || !Direction.TryFrom(scene.Me.Place - SmithState.Place, out var away)) return;
            _tick = Math.Max(scene.Tick, leaves - SmithClock.LockTicks + 1 + Math.Abs(error));
            (_stepsFrom, _stepsUntil) = (_tick, lands);
            _press = BotWish.Walk(scene.Me.Place + new Vec2((int)(-(long)away.Y * StepMm / Direction.Scale), (int)((long)away.X * StepMm / Direction.Scale)));
        }

        private static bool IsNearestToSmith(BotScene scene, int distance)
        {
            foreach (var friend in scene.View.Friends)
                if (friend.Id != scene.Me.Id && Ranges.InRange(SmithState.Place, friend.Place, distance - 1)) return false;
            foreach (var foe in scene.Foes)
                if (Ranges.InRange(SmithState.Place, foe.Place, distance - 1)) return false;
            return true;
        }

        public BotWish? Answer(BotScene scene)
        {
            var memory = scene.Memory;
            foreach (var strip in scene.View.Strips)
            {
                if (strip.LandTick == _leftStrip || scene.Tick - strip.StartTick < scene.Skill.ReactionTicks) continue;
                if (!Echoes.Touches(strip.From, strip.To, strip.WidthMm, scene.Me.Place, scene.Me.Def.RadiusMm)) continue;
                _leftStrip = strip.LandTick;
                if (!memory.Happens(scene.Skill.GuardPercent) || !Direction.TryFrom(strip.To - strip.From, out var line)) continue;
                // No guard stops it. To the side the hero is already on.
                Vec2 there = scene.Me.Place - strip.From;
                bool isLeft = (long)line.X * there.Y - (long)line.Y * there.X >= 0;
                return BotWish.Walk(scene.Me.Place + Direction.From(isLeft ? new Vec2(-line.Y, line.X) : new Vec2(line.Y, -line.X)).Offset(StepMm));
            }
            if (_tick < 0) MeetSmith(scene);
            foreach (var foe in scene.Foes)
            {
                if (!(Blow(scene, foe) is int landTick) || memory.AnsweredUntil[foe.Index] > scene.Tick) continue;
                memory.AnsweredUntil[foe.Index] = Math.Max(landTick, scene.Tick) + 1;
                if (!memory.Happens(scene.Skill.GuardPercent)) continue;
                if (BotKit.Guard(scene) is AbilitySlot guard && CanActAt(scene, landTick))
                {
                    var def = scene.Me.Def.Ability(guard)!.Guard!.Value;
                    int error = memory.Error(scene.Skill.GuardErrorTicks);
                    // Arms that stay up need no timing (ruling R101): as soon as he has seen it.
                    _tick = def.IsHeld ? scene.Tick + Math.Abs(error) : Math.Max(scene.Tick, landTick - def.WindowTicks / 2 + error);
                    _press = BotWish.Cast(new BotAttack(guard, foe.Place - scene.Me.Place));
                    return null;
                }
                if (!Direction.TryFrom(scene.Me.Place - foe.Place, out var away) || !(foe.Cast is SeenCast cast)) continue;
                // To the side the hero is already on, across the line of the shot. Away from fists.
                bool isShot = foe.Def.Ability(cast.Slot)!.Shot.HasValue;
                long side = (long)cast.Aim.X * (scene.Me.Place.Y - foe.Place.Y) - (long)cast.Aim.Y * (scene.Me.Place.X - foe.Place.X);
                Vec2 across = side >= 0 ? new Vec2(-away.Y, away.X) : new Vec2(away.Y, -away.X);
                Vec2 way = Direction.From(isShot ? across : new Vec2(away.X, away.Y)).Offset(StepMm);
                return BotKit.Escape(scene, scene.Me.Place + way) is BotWish ? Dash(scene, way) : BotWish.Walk(scene.Me.Place + way);
            }
            return null;
        }

        /// <summary>
        /// With its arms up: they stay there while something comes at them, and for a moment while a foe in front could strike. Afterwards it has
        /// something better to do.
        /// </summary>
        public static bool KeepsArmsUp(BotScene scene)
        {
            var cast = scene.Me.Cast!.Value;
            int age = scene.Tick - cast.StartTick;
            if (BotKit.IsAboutToShout(scene)) return true;
            if (scene.Memory.SmithLands + 1 >= scene.Tick && !scene.View.Smith.IsKneeling) return true;
            Direction.TryFrom(cast.Aim, out var front);
            foreach (var foe in scene.Foes)
            {
                Vec2 way = foe.Place - scene.Me.Place;
                if (!Angles.WithinHalfAngle(front, way, scene.Me.Def.Ability(cast.Slot)!.Guard!.Value.HalfAngleDegrees)) continue;
                if (Blow(scene, foe).HasValue || age < WatchTicks && way.Length <= foe.Def.Basic.RangeMm + 500 && !BotKit.IsBlocking(foe)) return true;
            }
            return false;
        }

        private static BotWish Dash(BotScene scene, Vec2 way)
        {
            for (int i = 0; i < AbilitySlots.Count; i++)
                if (scene.CanPress((AbilitySlot)i) && scene.Me.Def.Ability((AbilitySlot)i) is AbilityDef ability && ability.Dash.HasValue && !ability.Shot.HasValue && !ability.Leap.HasValue)
                    return BotWish.Cast(new BotAttack((AbilitySlot)i, way));
            return BotWish.Walk(scene.Me.Place + way);
        }

        /// <summary>The tick on which the heaviest part of this foe's cast hits the bot where it stands. Null when nothing does.</summary>
        private static int? Blow(BotScene scene, in SeenHero foe)
        {
            if (!(foe.Cast is SeenCast cast) || !(foe.Def.Ability(cast.Slot) is AbilityDef ability)) return null;
            if (scene.Tick - cast.StartTick < scene.Skill.ReactionTicks || !Direction.TryFrom(cast.Aim, out var aim)) return null;
            Vec2 way = scene.Me.Place - foe.Place;
            int distance = (int)way.Length, land;
            if (ability.Shot is ShotDef shot)
            {
                if (distance > shot.RangeMm || !Angles.WithinHalfAngle(aim, way, 90)) return null;
                long aside = Math.Abs((long)aim.X * way.Y - (long)aim.Y * way.X) / Direction.Scale;
                if (aside > shot.WidthMm / 2 + scene.Me.Def.RadiusMm + 500) return null;
                int slide = scene.Tick >= cast.StartTick + shot.ReleaseTick ? 0 : ability.Dash?.DistanceMm / 2 ?? 0;
                int gap = Math.Max(0, distance - slide - shot.WidthMm / 2 - scene.Me.Def.RadiusMm);
                land = cast.StartTick + shot.ReleaseTick + gap * Simulation.TicksPerSecond / shot.SpeedMmPerSec;
            }
            else if ((ability.Finisher ?? ability.Strikes) is StrikeDef strike)
            {
                if (distance > strike.RangeMm + 500 || !Angles.WithinHalfAngle(aim, way, Math.Min(180, strike.HalfAngleDegrees + 20))) return null;
                land = cast.StartTick + strike.FirstTick;
            }
            else if (ability.Dash is DashDef dash && dash.Hit.HasValue)
            {
                if (distance > dash.DistanceMm + 1_000 || !Angles.WithinHalfAngle(aim, way, 40)) return null;
                land = cast.StartTick + dash.FirstTick + Math.Min(distance, dash.DistanceMm) * dash.Ticks / dash.DistanceMm;
            }
            else
            {
                return null;
            }
            return land > scene.Tick && land - scene.Tick <= LongestTicks ? land : (int?)null;
        }

        /// <summary>Its own cast is over by then.</summary>
        private static bool CanActAt(BotScene scene, int tick) =>
            !scene.Own.IsBusy || scene.Me.Cast is SeenCast cast && cast.StartTick + scene.Me.Def.Ability(cast.Slot)!.ControlTick < tick - 3;
    }
}
