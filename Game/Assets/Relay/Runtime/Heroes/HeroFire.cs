using System;
using Relay.Sim;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>
    /// Turns what is on the <see cref="HeroStage"/> into flat pictures: the rows of the timing table, the ribbons behind his fists, flames, the
    /// dragon and the stars of a stun. The sums are those of Tools/effects/stagecraft.py, which made the film.
    /// </summary>
    public sealed class HeroFire
    {
        private const int RibbonParts = 12, DragonParts = 26, Stars = 3, RightFist = -1, LeftFist = -2;
        private const float TowardCamera = 0.6f, OverCamera = 3f, FrontMetres = -0.25f;

        // Straight right and straight up on the screen, and toward the eye. The camera never turns.
        private static readonly Vector3 Right = new Vector3(1f, 0f, 0f), Up = Tilted(Mathf.Cos(Pitch), Mathf.Sin(Pitch)), Eye = Tilted(Mathf.Sin(Pitch), -Mathf.Cos(Pitch)), Sky = new Vector3(0f, 1f, 0f);
        private const float Pitch = CameraFraming.PitchDegrees * Mathf.Deg2Rad;

        private readonly HeroStage stage;
        private readonly BodyPose scratch;
        private readonly ShotShow[] flying = new ShotShow[8];
        private readonly Vector3[] line = new Vector3[DragonParts];

        /// <param name="stage">What happens.</param>
        /// <param name="bones">How many his body has.</param>
        public HeroFire(HeroStage stage, int bones)
        {
            this.stage = stage;
            scratch = new BodyPose(bones);
        }

        /// <summary>Drawn before the heroes, so it never hides one.</summary>
        public EffectSheet Below { get; } = new EffectSheet("Hero Fire Below", isAbove: false);

        /// <summary>Drawn after them.</summary>
        public EffectSheet Above { get; } = new EffectSheet("Hero Fire Above", isAbove: true);

        /// <summary>Works out all pictures of this frame.</summary>
        /// <param name="casts">For the dragons in the air.</param>
        public void Read(CastBook casts)
        {
            Below.Clear();
            Above.Clear();
            stage.Sweep();
            HeroStage.Show[] shows = stage.Shows;
            for (int i = 0; i < shows.Length; i++)
                if (shows[i].Rows != null) Play(shows[i]);
            for (int i = 0; i < casts.Shots.Count; i++)
                if (stage.Has(casts.Shots[i].SourceId)) Remember(casts.Shots[i]);
            for (int i = 0; i < flying.Length; i++)
            {
                if (flying[i] == null) continue;
                Dragon(flying[i], Below, 1f);
                Dragon(flying[i], Above, JinwooEffects.DragonCover);
                if (stage.Now >= flying[i].EndTick + JinwooEffects.DragonFade) flying[i] = null;
            }
            for (int seat = 0; seat < WorldState.SeatCount; seat++)
            {
                int id = EntityIds.FirstHero + seat;
                HeroActor actor = stage.Actor(id);
                if (actor == null || !actor.IsShown || !actor.Pose.IsAlive) continue;
                Fists(actor);
                if (stage.IsStunned(id)) Daze(actor);
            }
        }

        /// <summary>Another match.</summary>
        public void Forget() => Array.Clear(flying, 0, flying.Length);

        // The book takes a dragon away when it is over. It still burns out for a moment.
        private void Remember(ShotShow shot)
        {
            int free = 0;
            for (int i = 0; i < flying.Length; i++)
            {
                if (flying[i] == shot) return;
                if (flying[i] == null) free = i;
            }
            flying[free] = shot;
        }

        // ---- the rows of the table -------------------------------------------------------------------------------------------------

        private void Play(in HeroStage.Show show)
        {
            double time = show.Of?.Time ?? stage.Now;
            MapPoint facing = show.Act?.Facing ?? show.Facing;
            Vector3 ahead = Flat(facing), right = new Vector3(facing.Y, 0f, -facing.X);
            for (int i = 0; i < show.Rows.Length; i++)
            {
                EffectRow row = show.Rows[i];
                double start = show.Start + row.At, age = time - start;
                if (age < 0 || age >= row.Life && !row.Held || show.Act != null && start > show.Act.Cut) continue;
                if (row.Held && (show.Act == null || time >= show.Act.Released || time >= show.Act.End)) continue;
                float metres = show.Act != null && JinwooMoves.IsBasic(show.Act.Move) ? show.Act.Metres : 0f;
                if (row.Beyond > 0f && metres < row.Beyond) continue;

                Vector3 way = row.Place ?? (row.Plane == Plane.Sparks && show.Of != null ? new Vector3(0f, 1.1f, 0.6f) : default);
                float width = row.Width, height = row.Height, part = (float)(row.Held ? age / row.Life % 1 : age / row.Life);
                if (row.Bridge && metres > 0f)
                {
                    // It starts at the fist and is made as long as it must be to touch him.
                    float far = Mathf.Clamp01((metres - JinwooEffects.LungeNear) / (JinwooEffects.LungeFar - JinwooEffects.LungeNear));
                    way.z += JinwooEffects.LungeFist * far;
                    way.y -= 0.18f * far;
                    width = Math.Max(width, (metres - 0.3f - way.z) / 0.62f);
                    height *= 1f + 0.25f * far;
                }
                Vector3 middle = Base(show, row, start) + right * way.x + Sky * way.y + ahead * way.z;
                EffectSheet sheet = row.Under ? Below : Above;
                if (row.Plane == Plane.Sparks)
                {
                    Sparks(row, (float)age, ahead, right, middle, show.Seed + i);
                    continue;
                }

                float grow = row.Grow0 + (row.Grow1 - row.Grow0) * part, strength = row.Fade0 + (row.Fade1 - row.Fade0) * part;
                // As long as the way he has really gone, never ahead of him.
                if (row.Span) width = Math.Max(0.05f, (show.Of.Pose.Position - show.Of.At(show.Start).Place).Length);
                Vector3 along, up;
                switch (row.Plane)
                {
                    case Plane.Ground:
                    case Plane.Flat:
                        along = ahead;
                        up = right * -1f;
                        break;
                    case Plane.Aim:
                        along = Unit(ahead + Sky * row.Rise);
                        up = Unit(Beside(along));
                        break;
                    case Plane.Cam:
                        along = Unit(Right * Vector3.Dot(ahead, Right) + Up * Vector3.Dot(ahead, Up));
                        up = Beside(along);
                        break;
                    default:
                        along = Right;
                        up = Up;
                        break;
                }
                if (row.Flip && row.Plane == Plane.Up) along = along * -1f;
                else if (row.Flip) up = up * -1f;
                along = along * (width * grow);
                if (row.FromLeft) middle = middle + along * 0.5f;
                Add(sheet, row.Sheet, part, row.Held, middle, along, up * (height * grow), strength, row.Plane == Plane.Ground);
            }
        }

        // What a row is measured from: the one who is hit, the hero, or the place where he was when it began.
        private Vector3 Base(in HeroStage.Show show, EffectRow row, double start)
        {
            if (show.Of != null) return Flat(row.Follow ? show.Of.Pose.Position : show.Of.At(start).Place);
            MapPoint place = stage.TryPlace(show.Rides, out MapPoint now) ? now : show.Place;
            // On the near side of him, at the height of the fist.
            return Flat(place - show.Facing * 0.3f) + Sky * show.Height;
        }

        private void Sparks(EffectRow row, float age, Vector3 ahead, Vector3 right, Vector3 from, int seed)
        {
            // The white star first, then what flies off it.
            if (age < 0.8f) return;
            SparkRule rule = row.Sparks;
            var dice = new Dice(seed);
            float seconds = age / Simulation.TicksPerSecond;
            const float drag = 3.2f, fall = 9.8f * 1.6f;
            float slowed = (float)Math.Exp(-drag * seconds);
            for (int i = 0; i < rule.Count; i++)
            {
                float turn = dice.Bell() * rule.Spread * 0.6f * Mathf.Deg2Rad, climb = dice.Between(-10f, 60f) * Mathf.Deg2Rad;
                float speed = dice.Between(rule.SpeedFrom, rule.SpeedTo), part = age / dice.Between(rule.LifeFrom, rule.LifeTo);
                if (part >= 1f) continue;
                Vector3 way = (ahead * Mathf.Cos(turn) + right * Mathf.Sin(turn)) * Mathf.Cos(climb) + Sky * Mathf.Sin(climb);
                Vector3 at = from + way * (speed * (1f - slowed) / drag) - Sky * (fall / 2f * seconds * seconds), going = way * (speed * slowed) - Sky * (fall * seconds);
                if (at.y < 0.02f) continue;
                Vector3 seen = going - Eye * Vector3.Dot(going, Eye), along = Unit(seen);
                float length = rule.Long * (0.35f + 0.65f * (1f - part)) * Math.Min(1f, seen.magnitude / 6f + 0.25f);
                Add(Above, row.Sheet, 0f, false, at, along * length, Beside(along) * (rule.Wide * (1f - part * 0.7f) * 1.6f), 1f, false);
            }
        }

        // ---- his fists ---------------------------------------------------------------------------------------------------------------

        private void Fists(HeroActor actor)
        {
            for (int age = HeroActor.RecentCount - 1; age >= 0; age--)
            {
                Act act = actor.Recent(age);
                if (act == null) continue;
                System.Collections.Generic.IReadOnlyList<(float Tick, bool IsRight)> hits = stage.Moves.Of(act.Move).Hits;
                for (int i = 0; i < hits.Count; i++)
                {
                    double end = act.Start + hits[i].Tick;
                    if (end > act.Cut || actor.Time <= end - JinwooEffects.TrailLife || actor.Time >= end + JinwooEffects.TrailAfter) continue;
                    Ribbon(actor, hits[i].IsRight ? RightFist : LeftFist, null, end, JinwooEffects.TrailWidth * (stage.Moves.Of(act.Move).IsLast(i) ? JinwooEffects.TrailHeavy : 1f));
                }
                MoveClips move = stage.Moves.Of(act.Move);
                for (int i = 0; i < move.FeetBones.Length; i++)
                {
                    double from = act.Start + move.Def.Feet[i].From, to = Math.Min(act.Cut, act.Start + move.Def.Feet[i].To);
                    if (actor.Time > from && actor.Time < to + JinwooEffects.TrailAfter) Ribbon(actor, move.FeetBones[i], move.ToFeet[i], to, JinwooEffects.TrailWidth);
                }
            }
            for (int side = 0; side < 2; side++)
            {
                float strength = actor.Flame(side == 1);
                if (strength <= 0.02f) continue;
                Vector3 fist = actor.Fist(side == 1, actor.Time, scratch), moved = (fist - actor.Fist(side == 1, actor.Time - 0.5, scratch)) * 60f;
                Vector3 way = Unit(Sky * -1f + moved * 0.06f), along = Unit(way - Eye * Vector3.Dot(way, Eye));
                float length = JinwooEffects.FlamesSize[0] * (0.5f + 0.5f * strength), width = JinwooEffects.FlamesSize[1] * (0.5f + 0.5f * strength);
                float turn = (float)(actor.Time / 30 * 18 / 8 + (side == 0 ? 0.4 : 0));
                Add(IsInFront(actor, fist) ? Above : Below, JinwooEffects.Sheet.Flame, turn, true, fist - along * (length * 0.34f), along * length, Beside(along) * width, Math.Min(0.8f, strength), false);
            }
        }

        // It lies on the way the fist, or this bone, really came.
        private void Ribbon(HeroActor actor, int bone, bool[] needed, double end, float width)
        {
            float late = Math.Max(0f, (float)((actor.Time - end) / JinwooEffects.TrailAfter));
            double last = Math.Min(actor.Time, end), first = last - JinwooEffects.TrailLife * (1f - late);
            if (late >= 1f || last - first < 0.2) return;
            float far = 0f;
            for (int i = 0; i < RibbonParts; i++)
            {
                double time = first + (last - first) * i / (RibbonParts - 1);
                line[i] = bone >= 0 ? actor.BoneAt(bone, needed, time, scratch) : actor.Fist(bone == RightFist, time, scratch);
                if (i > 0) far += (line[i] - line[i - 1]).magnitude;
            }
            if (far <= 0.12f) return;
            Draw(IsInFront(actor, line[RibbonParts - 1]) ? Above : Below, RibbonParts, width * 0.5f, true, Math.Min(1f, far * 1.4f) * (1f - late * late));
        }

        private static bool IsInFront(HeroActor actor, Vector3 point) => (point.z - actor.Pose.Position.Y) * Eye.z >= FrontMetres;

        // The line of points as one ribbon that faces the camera, the oldest point first.
        private void Draw(EffectSheet sheet, int count, float width, bool isTrail, float strength)
        {
            Rect4 cell = JinwooEffects.Cells[(int)JinwooEffects.Sheet.Trail][0];
            Vector3 low = default, high = default, shift = Eye * (sheet.IsAbove ? OverCamera : TowardCamera);
            float was = 0f, from = cell.Left;
            for (int i = 0; i < count; i++)
            {
                float part = i / (float)(count - 1);
                Vector3 along = line[Math.Min(count - 1, i + 1)] - line[Math.Max(0, i - 1)], side = Unit(Beside(along - Eye * Vector3.Dot(along, Eye)));
                float wide = isTrail ? width * (float)Math.Pow(part, 1.15) * Math.Min(1f, Math.Max(0.55f, (1.12f - part) * 4f)) : width * (float)Math.Pow(part, 0.7);
                float light = strength * Mathf.Clamp01(part * (isTrail ? 1.6f : 2.5f)), to = cell.Left + (cell.Right - cell.Left) * part;
                Vector3 nextLow = line[i] + shift - side * wide, nextHigh = line[i] + shift + side * wide;
                if (i > 0) sheet.Add(low, high, nextHigh, nextLow, from, to, cell, was, light);
                (low, high, was, from) = (nextLow, nextHigh, light, to);
            }
        }

        // ---- the dragon ----------------------------------------------------------------------------------------------------------------

        private void Dragon(ShotShow shot, EffectSheet sheet, float strength)
        {
            float age = (float)(stage.Now - shot.StartTick), flight = (float)(shot.EndTick - shot.StartTick);
            if (age < 0f) return;
            float gone = Math.Max(0f, age - flight), clock = (float)(stage.Now / 30 * 2.4);
            strength *= 1f - gone / JinwooEffects.DragonFade;
            if (strength <= 0f) return;
            Vector3 ahead = Flat(shot.Facing), right = new Vector3(shot.Facing.Y, 0f, -shot.Facing.X);
            float grown = Math.Min(1f, 0.28f + age * 0.18f), way = (shot.PositionAt(Math.Min(stage.Now, shot.EndTick)) - shot.Origin).Length, length = Math.Min(JinwooEffects.DragonLength, way);
            Vector3 head = Flat(shot.Origin) + ahead * (way - 0.6f * grown) + Sky * (JinwooEffects.DragonHeight + 0.55f * (1f - grown));

            int i = 0;
            for (float back = length; back > 0.5f; back -= 0.27f, i++)
            {
                // Tongues of flame along the body, one to the left, one to the right.
                Vector3 along = Unit(Spine(back - 0.1f) - Spine(back + 0.1f)), beside = Vector3.Cross(along, Sky) * (i % 2 == 1 ? -1f : 1f);
                float part = back / JinwooEffects.DragonLength;
                Vector3 flying = along - beside * 0.5f - Sky * 0.25f, seen = Unit(flying - Eye * Vector3.Dot(flying, Eye));
                float tall = 1.5f * (1f - part * 0.55f) * grown, wide = 0.6f * (1f - part * 0.4f) * grown;
                Add(sheet, JinwooEffects.Sheet.Flame, clock + i * 0.29f, true, Spine(back) + head + beside * (0.16f * grown) - seen * (tall * 0.38f), seen * tall, Beside(seen) * (wide * (i % 2 == 1 ? -1f : 1f)), strength, false);
            }
            if (length > 0.8f)
            {
                for (int p = 0; p < DragonParts; p++) line[p] = Spine(length + (0.35f - length) * p / (DragonParts - 1)) + head;
                Draw(sheet, DragonParts, 0.34f * grown, false, strength);
            }
            float sway = 0.16f * Mathf.Sin(age * JinwooEffects.DragonTurn);
            Vector3 nose = ahead * Mathf.Cos(sway) + right * Mathf.Sin(sway);
            Add(sheet, JinwooEffects.Sheet.Drake, (float)(stage.Now / 30 * 14 / 8), true, head, nose * (JinwooEffects.DragonHead[0] * grown), Vector3.Cross(nose, Sky) * (JinwooEffects.DragonHead[1] * grown), strength, false);

            // A wave that runs down the body.
            Vector3 Spine(float back)
            {
                float angle = back / JinwooEffects.DragonLength * JinwooEffects.DragonWaves * 2f * (float)Math.PI - age * JinwooEffects.DragonTurn, much = Math.Min(1f, back / 1.2f);
                return ahead * -back - right * (JinwooEffects.DragonSide * much * Mathf.Sin(angle)) + Sky * (JinwooEffects.DragonUp * much * Mathf.Cos(angle * 0.8f));
            }
        }

        // ---- stunned --------------------------------------------------------------------------------------------------------------------

        private void Daze(HeroActor actor)
        {
            Vector3 middle = actor.BoneAt(stage.Moves.Head, stage.Moves.ToHead, actor.Time, scratch) + Sky * JinwooEffects.DazeAbove;
            double time = stage.Now;
            Add(Above, JinwooEffects.Sheet.Halo, 0.25f, false, middle, Right * (JinwooEffects.DazeRadius * 3.1f), new Vector3(0f, 0f, 1f) * (JinwooEffects.DazeRadius * 3.1f), 0.35f, false);
            for (int i = 0; i < Stars; i++)
            {
                float angle = (float)((time * JinwooEffects.DazeTurn + i * 120) % 360) * Mathf.Deg2Rad, spin = (float)(time * 7 % 360) * Mathf.Deg2Rad;
                float size = JinwooEffects.DazeSize * (1f - 0.18f * Mathf.Sin(angle));
                Vector3 at = middle + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * JinwooEffects.DazeRadius;
                Add(Above, JinwooEffects.Sheet.Star, 0f, false, at, (Right * Mathf.Cos(spin) + Up * Mathf.Sin(spin)) * size, (Up * Mathf.Cos(spin) - Right * Mathf.Sin(spin)) * size, 1f, false);
            }
        }

        // ---- sums ------------------------------------------------------------------------------------------------------------------------

        private static void Add(EffectSheet sheet, JinwooEffects.Sheet picture, float part, bool isLoop, Vector3 middle, Vector3 along, Vector3 up, float strength, bool isOnGround)
        {
            Rect4[] cells = JinwooEffects.Cells[(int)picture];
            // Nearer to the camera, so that the ground or he himself does not cut it. The picture stays where it is: the camera has no perspective.
            if (!isOnGround) middle = middle + Eye * (sheet.IsAbove ? OverCamera : TowardCamera);
            if (!isLoop)
            {
                sheet.Add(cells[Math.Min(cells.Length - 1, (int)(Mathf.Clamp01(part) * cells.Length))], middle, along, up, strength);
                return;
            }
            // Fire goes over from one picture to the next.
            float at = (part - (float)Math.Floor(part)) * cells.Length;
            int first = Math.Min(cells.Length - 1, (int)at);
            sheet.Add(cells[first], middle, along, up, strength * (1f - (at - first)));
            sheet.Add(cells[(first + 1) % cells.Length], middle, along, up, strength * (at - first));
        }

        private static Vector3 Flat(MapPoint map) => new Vector3(map.X, 0f, map.Y);

        private static Vector3 Tilted(float up, float north) => new Vector3(0f, up, north);

        /// <summary>At a right angle to it on the screen, to its left.</summary>
        private static Vector3 Beside(Vector3 along) => Vector3.Cross(along, Eye);

        private static Vector3 Unit(Vector3 a)
        {
            float length = a.magnitude;
            return length > 1e-6f ? a * (1f / length) : default;
        }

        /// <summary>The same numbers for the same seed, in every frame.</summary>
        private struct Dice
        {
            private uint state;

            public Dice(int seed) => state = (uint)(seed * 747_796_405 + 1_403_630_843) | 1u;

            private float Next()
            {
                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;
                return (state >> 8) / 16_777_216f;
            }

            public float Between(float from, float to) => from + (to - from) * Next();

            /// <summary>Mostly near 0, seldom further than 2.</summary>
            public float Bell() => (Next() + Next() + Next() + Next() + Next() + Next() - 3f) * 1.41f;
        }
    }
}
