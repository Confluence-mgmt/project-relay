using System;
using System.Collections.Generic;
using Relay.Sim;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>One move of one hero, from the tick on which the match says it began.</summary>
    public sealed class Act
    {
        public Move Move { get; internal set; }

        /// <summary>On the clock of its hero, see <see cref="HeroActor.Time"/>. It may lie in the past: then he is seen in the middle of it.</summary>
        public double Start { get; internal set; }

        /// <summary>When he goes over to standing or running. Infinite for what he holds.</summary>
        public double End { get; internal set; }

        /// <summary>When it was broken off. Infinite if it was not. What would have come later never shows.</summary>
        public double Cut { get; internal set; }

        /// <summary>For a move that is held: when the arms went down. Infinite until then.</summary>
        public double Released { get; internal set; }

        /// <summary>When it last stopped a blow.</summary>
        public double Shaken { get; internal set; }

        /// <summary>The way it is aimed.</summary>
        public MapPoint Facing { get; internal set; }

        /// <summary>For a basic attack: metres to the target when the blow lands.</summary>
        public float Metres { get; internal set; }

        /// <summary>How many metres he will have walked when the blow lands. His legs step under it.</summary>
        public float Stepped { get; internal set; }

        /// <summary>How many blows a guard that is held has stopped.</summary>
        public int Parries { get; internal set; }

        /// <summary>Counts up. 0 for one that was never used.</summary>
        public int Serial { get; internal set; }

        internal int CastId, TargetId, ReleaseTick;
        internal double KnownFor; // for so many ticks its cast or windup must be there, or it was broken off
        internal bool IsFollowed; // its cast or windup was there in this frame
        internal bool HasLet; // his dragon is out
        internal int LandsOn, LastRelease; // when only its blows are told: which one was the last, from 0, and when
        internal double LastMetres;
    }

    /// <summary>
    /// What one hero is seen doing. It is told what the match says and works out his pose for any moment, so nothing depends on how often a
    /// picture is drawn or on having seen the beginning.
    /// </summary>
    public sealed class HeroActor
    {
        public const float CatchUpTicks = 3f;
        private const int Remembered = 4, PastLength = 128, Waits = 4;
        private const double Always = double.PositiveInfinity, LongAgo = -1000;
        private const float WalkMetresPerSecond = 0.8f, JumpMetres = 2.5f, FadeOutTicks = 4f, LatestPause = 3f;

        private readonly HeroBody body;
        private readonly JinwooMoves moves;
        private readonly BodyPose other, third, fourth;
        private readonly BonePlaces places;
        private readonly Act[] acts = new Act[Remembered]; // the newest last
        private readonly (double Time, MapPoint Place, MapPoint Facing)[] past = new (double, MapPoint, MapPoint)[PastLength];
        private readonly (double Time, float Ticks)[] waits = new (double, float)[Waits];
        private int pastCount, nextWait, serial;
        private double walked, idleOffset, passed;
        private float walking, metresPerTick;
        private MapPoint way = new MapPoint(0f, 1f);
        private bool isNextLeft, wasAlive;

        public HeroActor(HeroBody body, JinwooMoves moves)
        {
            this.body = body;
            this.moves = moves;
            int bones = body.Names.Length;
            other = new BodyPose(bones);
            third = new BodyPose(bones);
            fourth = new BodyPose(bones);
            places = new BonePlaces(bones);
            for (int i = 0; i < acts.Length; i++) acts[i] = new Act();
            Forget(0);
        }

        public int EntityId { get; private set; }
        public bool IsShown { get; private set; }
        public HeroPose Pose { get; private set; }

        /// <summary>The tick this hero lives in: the own one a little ahead of the server, all others where the casts are drawn.</summary>
        public double Time { get; private set; }

        /// <summary>How far his clock is ahead of the server's picture.</summary>
        private double ahead;

        /// <summary>The way he is turned in the picture.</summary>
        public MapPoint Facing { get; private set; }

        /// <summary>The start of the power that he stole with a perfect block. Long ago if there is none.</summary>
        public double PowerFrom { get; private set; }

        /// <summary>How much he runs, 0 to 1.</summary>
        public float Walking => walking;

        /// <summary>How he is thrown back: from when, how many degrees and which way.</summary>
        public (double Time, float Degrees, bool IsHeavy, MapPoint Way) Hurt { get; private set; }

        /// <summary>The newest move, also when it is over. Null when there was none since he came into sight.</summary>
        public Act Newest => acts[Remembered - 1].Serial > 0 ? acts[Remembered - 1] : null;

        /// <summary>The moves that may still be seen, the newest first.</summary>
        public Act Recent(int age) => acts[Remembered - 1 - age].Serial > 0 ? acts[Remembered - 1 - age] : null;

        public static int RecentCount => Remembered;

        /// <summary>He is out of sight, or another match began. Whatever he did is forgotten: nobody can know how it went on.</summary>
        public void Forget(int entityId)
        {
            EntityId = entityId;
            IsShown = false;
            foreach (Act act in acts)
            {
                act.Serial = 0;
                act.End = act.Cut = LongAgo;
            }
            pastCount = 0;
            walking = metresPerTick = 0f;
            PowerFrom = LongAgo;
            Hurt = (LongAgo, 0f, false, default);
            for (int i = 0; i < waits.Length; i++) waits[i] = (LongAgo, 0f);
            idleOffset = entityId * 17;
            isNextLeft = false;
        }

        // ---- what the match says ------------------------------------------------------------------------------------------------

        /// <summary>First in every frame.</summary>
        /// <param name="pose">Where the match has him.</param>
        /// <param name="time">His own clock.</param>
        /// <param name="now">The server's, for casts.</param>
        public void Stand(in HeroPose pose, double time, double now)
        {
            passed = IsShown ? Math.Max(0, time - Time) : 0;
            bool isNew = !IsShown;
            MapPoint step = isNew ? default : pose.Position - Pose.Position;
            bool hasJumped = step.Length > JumpMetres;
            if (isNew || hasJumped) pastCount = 0;
            Pose = pose;
            Time = time;
            ahead = time - now;
            IsShown = true;
            foreach (Act act in acts) act.IsFollowed = false;

            if (isNew) Facing = pose.Facing;
            if (isNew || hasJumped || passed <= 0) step = default;
            if (passed > 0)
            {
                float share = 1f - (float)Math.Exp(-passed / 1.2);
                metresPerTick += (step.Length / (float)passed - metresPerTick) * share;
                if (step.Length > 0.002f) way = step.Normalized();
                bool isWalking = pose.IsAlive && metresPerTick * Simulation.TicksPerSecond > WalkMetresPerSecond;
                walking = Mathf.Clamp01(walking + (float)passed / 3f * (isWalking ? 1f : -1f));
                // His feet go as fast as the ground, but never wildly.
                walked += Math.Min(step.Length, passed * 1.8 * moves.Run.MetresPerTick);
            }

            if (!pose.IsAlive && (isNew || wasAlive))
            {
                PowerFrom = LongAgo;
                foreach (Act act in acts) CutOff(act);
                // Who is found dead has been lying there.
                Begin(Move.Death, isNew ? time + LongAgo : time, pose.Facing);
            }
            else if (pose.IsAlive && !wasAlive && !isNew) Forget(EntityId, pose);
            wasAlive = pose.IsAlive;
        }

        // Back to life: nothing is left of the one who fell.
        private void Forget(int entityId, in HeroPose pose)
        {
            double time = Time, lead = ahead;
            Forget(entityId);
            IsShown = true;
            Pose = pose;
            Time = time;
            ahead = lead;
            Facing = pose.Facing;
        }

        /// <summary>A tick of the server on his clock.</summary>
        public double FromServer(double tick) => tick + ahead;

        /// <summary>The move of this attack or cast if it is known.</summary>
        internal Act Of(int castId)
        {
            for (int i = Remembered - 1; i >= 0; i--)
                if (acts[i].Serial > 0 && acts[i].CastId == castId) return acts[i];
            return null;
        }

        /// <summary>He begins this. It may lie in the past, then he is in the middle of it.</summary>
        public Act Begin(Move move, double start, MapPoint facing, int castId = 0)
        {
            Act act = acts[0];
            for (int i = 0; i + 1 < acts.Length; i++) acts[i] = acts[i + 1];
            acts[Remembered - 1] = act;
            act.Move = move;
            act.Start = start;
            MoveClips clips = moves.Of(move);
            act.End = clips.Def.Stays || clips.Hold != null ? Always : start + clips.ToRule(clips.Ticks);
            act.Released = Always;
            act.Shaken = LongAgo;
            act.Cut = Always;
            act.Facing = facing;
            act.Metres = JinwooEffects.StepNear;
            act.Stepped = 0f;
            act.Parries = 0;
            act.CastId = castId;
            act.TargetId = act.ReleaseTick = 0;
            act.KnownFor = 0;
            act.HasLet = false;
            act.IsFollowed = true;
            act.LandsOn = act.LastRelease = 0;
            act.LastMetres = -1;
            act.Serial = ++serial;
            return act;
        }

        /// <summary>The next basic attack comes with the other fist.</summary>
        internal Act BeginBasic(double start, MapPoint facing, int castId, int targetId)
        {
            Act act = Begin(isNextLeft ? Move.BasicLeft : Move.BasicRight, start, facing, castId);
            isNextLeft = !isNextLeft;
            act.TargetId = targetId;
            return act;
        }

        /// <summary>Broken off: a stun, a walk order, or the server refused it.</summary>
        internal void CutOff(Act act)
        {
            if (act.Serial == 0 || Time >= act.End) return;
            act.End = Time;
            act.Cut = Time;
        }

        /// <summary>A guard that is held has stopped a blow.</summary>
        public void Shake(Act act, double at)
        {
            act.Shaken = at;
            act.Parries++;
        }

        /// <summary>The arms go down again. Only for a move that is held.</summary>
        public void Release(Act act, double at)
        {
            if (!double.IsPositiveInfinity(act.Released)) return;
            act.Released = at;
            act.End = at + (moves.Of(act.Move).Lower?.Ticks ?? 0);
        }

        /// <summary>
        /// How far away the target will be when the blow lands, and how far he will have walked by then: from where both are now and how fast they
        /// go. From that tick on it stays as it is.
        /// </summary>
        internal void Aim(Act act, MapPoint target, double passed)
        {
            double left = act.Start + moves.Of(act.Move).Hits[0].Tick - Time;
            MapPoint line = target - Pose.Position;
            float metres = line.Length;
            if (left <= 0 && act.LastMetres >= 0) return;
            if (metres > 0.05f) act.Facing = line.Normalized();
            float away = act.LastMetres < 0 || passed <= 0 ? 0f : (float)((metres - act.LastMetres) / passed);
            float then = Math.Min(JinwooEffects.StepFar, Math.Max(JinwooEffects.StepNear, metres + Math.Max(-0.7f, Math.Min(0.7f, away)) * (float)Math.Max(0, left)));
            act.Metres = act.LastMetres < 0 ? then : act.Metres + (then - act.Metres) * (1f - (float)Math.Exp(-passed / 1.5));
            float soFar = (Pose.Position - At(act.Start).Place).Length, walks = Math.Min(JinwooEffects.StepWalk, soFar + metresPerTick * (float)Math.Max(0, left));
            act.Stepped = act.LastMetres < 0 ? walks : act.Stepped + (walks - act.Stepped) * (1f - (float)Math.Exp(-passed));
            act.LastMetres = metres;
        }

        /// <summary>The server said that his blow, or what he blocked, hit: his pose waits a moment.</summary>
        /// <param name="act">The move that hit.</param>
        /// <param name="landed">Its tick.</param>
        internal void Pause(Act act, double landed, float ticks)
        {
            double at = Math.Max(act.Start + landed, Time);
            // The word came too late. To stop now would only look like a stutter.
            if (at - (act.Start + landed) > LatestPause) return;
            waits[nextWait] = (at, ticks);
            nextWait = (nextWait + 1) % Waits;
        }

        internal void Flinch(double time, bool isHeavy, MapPoint from) => Hurt = (time, JinwooEffects.LookFlinch[isHeavy ? 1 : 0], isHeavy, from);

        internal void GainPower(double start) => PowerFrom = start;

        /// <summary>Last in every frame, when all is said.</summary>
        public void Finish()
        {
            for (int i = 0; i < acts.Length; i++)
            {
                Act act = acts[i];
                if (act.Serial == 0 || Time >= act.End) continue;
                // A step ends the rest of it, and nothing of it is missing.
                if (Time > act.Start + moves.Of(act.Move).Def.Free && metresPerTick * Simulation.TicksPerSecond > WalkMetresPerSecond && metresPerTick < 0.4f) act.End = Time;
            }

            Act newest = Newest;
            bool isAimed = newest != null && Time < newest.End && Time >= newest.Start && !(moves.Of(newest.Move).Def.Turns && walking > 0f);
            MapPoint to = isAimed ? newest.Facing : Pose.Facing;
            Facing = Turn(Facing, to, 1f - (float)Math.Exp(-passed / 0.8));
            if (pastCount == 0 || Time > past[(pastCount - 1) % PastLength].Time) past[pastCount++ % PastLength] = (Time, Pose.Position, Facing);
        }

        private static MapPoint Turn(MapPoint from, MapPoint to, float share)
        {
            double angle = Angle(from, to) * Math.Min(1f, share);
            float cos = (float)Math.Cos(angle), sin = (float)Math.Sin(angle);
            return new MapPoint(from.X * cos - from.Y * sin, from.X * sin + from.Y * cos).Normalized();
        }

        // In radians, to the left.
        private static double Angle(MapPoint from, MapPoint to) => Math.Atan2(from.X * to.Y - from.Y * to.X, from.X * to.X + from.Y * to.Y);

        // ---- how he looks at a moment --------------------------------------------------------------------------------------------

        /// <summary>Where he stood and how he was turned then. Before he came into sight: where he came into it.</summary>
        public (MapPoint Place, MapPoint Facing) At(double time)
        {
            if (pastCount == 0) return (Pose.Position, Facing);
            int oldest = Math.Max(0, pastCount - PastLength);
            for (int i = pastCount - 1; i >= oldest; i--)
            {
                var (then, place, facing) = past[i % PastLength];
                if (then > time && i > oldest) continue;
                if (i == pastCount - 1 || then >= time) return (place, facing);
                var next = past[(i + 1) % PastLength];
                float share = Mathf.Clamp01((float)((time - then) / (next.Time - then)));
                return (MapPoint.Lerp(place, next.Place, share), Turn(facing, next.Facing, share));
            }
            return (Pose.Position, Facing);
        }

        /// <summary>The time that his pose shows: it stands still for a moment on a hit and then catches up. Nothing else waits for it.</summary>
        public double Shown(double time)
        {
            foreach (var (at, ticks) in waits)
            {
                double since = time - at;
                if (since >= 0 && since < ticks) return at + since * 0.1;
                if (since >= ticks && since < ticks + CatchUpTicks) return at + ticks * 0.1 + (since - ticks) / CatchUpTicks * (CatchUpTicks + ticks * 0.9);
            }
            return time;
        }

        /// <summary>His pose at a moment of the last ticks.</summary>
        /// <param name="needed">See <see cref="BodyPose.Mix"/>.</param>
        public void Read(double time, BodyPose into, bool[] needed = null)
        {
            double shown = Shown(time);
            int first = 0;
            for (int i = acts.Length - 1; i >= 0; i--)
            {
                // Nothing before this one can be seen any more.
                if (acts[i].Serial == 0 || Share(acts[i], time) < 1f || moves.Of(acts[i].Move).Def.Legs && walking > 0f) continue;
                first = i;
                break;
            }
            Act covers = acts[first];
            if (covers.Serial > 0 && Share(covers, time) >= 1f && !(moves.Of(covers.Move).Def.Legs && walking > 0f)) Play(covers, shown, into, needed);
            else
            {
                first--;
                moves.Idle.Read(time + idleOffset, into, needed);
                if (walking > 0f)
                {
                    ReadStep(moves.Run, time, other, needed);
                    into.Mix(other, Smooth(walking), null, needed);
                }
            }
            for (int i = first + 1; i < acts.Length; i++)
            {
                Act act = acts[i];
                float share = act.Serial == 0 ? 0f : Share(act, time);
                if (share <= 0f) continue;
                Play(act, shown, third, needed);
                if (moves.Of(act.Move).Def.Legs && walking > 0f)
                {
                    into.Mix(third, share, moves.UpperBody, needed);
                    into.Mix(third, share * (1f - Smooth(walking)), moves.LowerBody, needed);
                }
                else into.Mix(third, share, null, needed);
            }
        }

        private static float Smooth(float x) => x * x * (3f - 2f * x);

        // How much of him this move has: it takes over quickly and lets go a little slower.
        private float Share(Act act, double time)
        {
            if (time < act.Start) return 0f;
            double blend = moves.Of(act.Move).Def.Blend;
            float left = blend <= 0 ? 0f : 1f - Mathf.Clamp01((float)((time - act.Start) / blend)), share = 1f - left * left;
            return time <= act.End ? share : share * Mathf.Clamp01(1f - (float)(time - act.End) / FadeOutTicks);
        }

        private void Play(Act act, double time, BodyPose into, bool[] needed)
        {
            MoveClips move = moves.Of(act.Move);
            double tick = move.ToClip(time - act.Start), over = time - act.Released;
            bool isUp = move.Hold != null && tick >= move.Ticks;
            if (isUp) move.Hold.Read(tick - move.Ticks, into, needed);
            else ReadStepped(move, act.Stepped, tick, into, needed);
            if (walking > 0f)
            {
                // While his arms still go up his legs begin to walk.
                if (move.Walk != null) MixWay(move.Walk, act, 0, time, Smooth(walking) * (isUp ? 1f : (float)Math.Max(0, tick / move.Ticks)), into, needed);
                else if (move.Ways != null) MixWay(move.Ways, act, tick, null, Smooth(walking), into, needed);
            }
            double since = time - act.Shaken;
            if (move.Shake != null && since >= 0 && since < move.Shake.Ticks)
            {
                // Only what it changes, on arms and chest. His legs go on.
                move.Shake.Read(0, other, needed);
                move.Shake.Read(since, fourth, needed);
                for (int i = 0; i < into.Turns.Length; i++)
                    if (moves.UpperBody[i] && (needed == null || needed[i])) into.Turns[i] = into.Turns[i] * (Quaternion.Inverse(other.Turns[i]) * fourth.Turns[i]);
            }
            if (over < 0 || move.Lower == null) return;
            move.Lower.Read(over, other, needed);
            // His arms come down. If he walks, his legs just go on.
            float lowered = (float)Math.Min(1, over / 2);
            into.Mix(other, lowered, moves.UpperBody, needed);
            into.Mix(other, lowered * (1f - Smooth(walking)), moves.LowerBody, needed);
        }

        // One clip, or the two that are nearest to so many metres that he walks in it.
        private void ReadStepped(MoveClips move, float metres, double tick, BodyPose into, bool[] needed)
        {
            HeroClip[] clips = move.Far;
            float far = clips.Length == 1 ? 0f : Mathf.Clamp01(metres / JinwooEffects.StepWalk) * (clips.Length - 1);
            int near = Math.Max(0, Math.Min((int)far, clips.Length - 2));
            clips[near].Read(tick, into, needed);
            if (far - near <= 0f) return;
            clips[near + 1].Read(tick, other, needed);
            into.Mix(other, far - near, null, needed);
        }

        // His arms go one way and his feet another: the two nearest of the eight directions, or the one there is. With a time the clips go with
        // the ground under his feet, else with the tick of the move.
        private void MixWay(HeroClip[] clips, Act act, double tick, double? time, float all, BodyPose into, bool[] needed)
        {
            double eighths = clips.Length == 1 ? 0 : Angle(act.Facing, way) / (Math.PI / 4);
            int left = (int)Math.Floor(eighths);
            float part = (float)(eighths - left);
            // After the second one the first has just its share of the whole.
            Read(clips[(left % clips.Length + clips.Length) % clips.Length]);
            into.Mix(other, all * (1f - part) / Math.Max(1e-4f, 1f - all * part), null, needed);
            if (part <= 0f) return;
            Read(clips[((left + 1) % clips.Length + clips.Length) % clips.Length]);
            into.Mix(other, all * part, null, needed);

            void Read(HeroClip clip)
            {
                if (time is double at) ReadStep(clip, at, other, needed);
                else clip.Read(tick, other, needed);
            }
        }

        // His feet go as far in it as he really went.
        private void ReadStep(HeroClip clip, double time, BodyPose into, bool[] needed) =>
            clip.Read(clip.MetresPerTick > 0f ? (walked - (Time - time) * metresPerTick) / clip.MetresPerTick : time, into, needed);

        /// <summary>His bones at a moment, seen from where he stood then. Good until the next call.</summary>
        /// <param name="scratch">Room for a pose.</param>
        /// <param name="needed">See <see cref="BodyPose.Mix"/>. Only those are right then.</param>
        public BonePlaces Bones(double time, BodyPose scratch, bool[] needed = null)
        {
            Read(time, scratch, needed);
            places.Read(body, scratch, needed);
            return places;
        }

        /// <summary>A point that is seen from him, in the world.</summary>
        public Vector3 ToWorld(Vector3 local, double time)
        {
            var (place, facing) = At(time);
            return new Vector3(place.X, 0f, place.Y) + new Vector3(facing.Y * local.x + facing.X * local.z, local.y, -facing.X * local.x + facing.Y * local.z);
        }

        public Vector3 Fist(bool isRight, double time, BodyPose scratch) => ToWorld(Bones(time, scratch, moves.ToHand[isRight ? 1 : 0]).Fist(body, isRight), time);

        /// <param name="needed">The bones that lead to it, see <see cref="HeroBody.To"/>.</param>
        public Vector3 BoneAt(int bone, bool[] needed, double time, BodyPose scratch) => ToWorld(Bones(time, scratch, needed).Places[bone], time);

        /// <summary>How far he leans back now from a hit he took, in degrees, and which way.</summary>
        public float Lean(out MapPoint toward)
        {
            toward = Hurt.Way;
            double since = Time - Hurt.Time, seconds = since / Simulation.TicksPerSecond;
            if (since < 0 || seconds > 1.5) return 0f;
            return (float)(Hurt.Degrees * Math.Exp(-seconds * (Hurt.IsHeavy ? 5 : 9)) * Math.Cos(seconds * (Hurt.IsHeavy ? 19 : 30)) * Math.Min(1, since / 0.4 + 0.35));
        }

        // ---- fire ------------------------------------------------------------------------------------------------------------------

        /// <summary>The strength of the skin of light around him.</summary>
        public float Aura()
        {
            float most = Curve(JinwooEffects.PowerAura, Time - PowerFrom);
            for (int i = 0; i < acts.Length; i++)
            {
                float[] curve = moves.Of(acts[i].Move).Def.Aura;
                if (acts[i].Serial == 0 || curve == null) continue;
                float gone = double.IsPositiveInfinity(acts[i].Cut) ? 1f : Mathf.Clamp01(1f - (float)(Time - acts[i].Cut) / FadeOutTicks);
                most = Math.Max(most, Curve(curve, moves.Of(acts[i].Move).ToClip(Time - acts[i].Start)) * gone);
            }
            return most;
        }

        /// <summary>The strength of the flame on a fist: both burn with stolen power, one while the last blow of a move is loaded.</summary>
        public float Flame(bool isRight)
        {
            float most = Curve(JinwooEffects.PowerFlames, Time - PowerFrom);
            for (int i = 0; i < acts.Length; i++)
            {
                MoveClips move = moves.Of(acts[i].Move);
                if (acts[i].Serial == 0 || move.Def.Flames == null || Time >= acts[i].Cut || move.Hits[move.Hits.Count - 1].IsRight != isRight) continue;
                most = Math.Max(most, Curve(move.Def.Flames, Time - acts[i].Start));
            }
            return most;
        }

        /// <summary>A line of tick and strength pairs. Nothing before it, and after it what it ends with.</summary>
        public static float Curve(float[] points, double tick)
        {
            if (tick < points[0]) return 0f;
            int i = 0;
            while (i + 4 < points.Length && points[i + 2] < tick) i += 2;
            float share = Mathf.Clamp01((float)((tick - points[i]) / Math.Max(1e-6, points[i + 2] - points[i])));
            return points[i + 1] + (points[i + 3] - points[i + 1]) * share;
        }
    }
}
