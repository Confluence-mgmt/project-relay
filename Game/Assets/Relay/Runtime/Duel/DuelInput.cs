using System;
using System.Collections.Generic;
using Relay.Client;
using Relay.Sim;

namespace Relay.Game
{
    /// <summary>What the player pressed in this frame, whatever device it came from.</summary>
    public struct DuelButtons
    {
        public bool RightClick, Stop, Hold, Q, W, E, R;

        /// <summary>A: the next left click is an attack-move, see <see cref="AttackMoveKey"/>.</summary>
        public bool AttackKey;

        /// <summary>With it a right click is an attack-move.</summary>
        public bool HasShift;

        /// <summary>Walk to the cursor and attack whoever is on the way. <see cref="AttackMoveKey"/> makes it out of shift and a right click, or of A.</summary>
        public bool AttackMove;

        /// <summary>B: go home. Only in a whole match.</summary>
        public bool Recall;

        /// <summary>The left button, for the windows of the interface and after A.</summary>
        public bool LeftClick;

        /// <summary>Enter: another match, when this one is over.</summary>
        public bool Again;

        /// <summary>The first seat of the side the player picks on the title, with 1 for blue and 2 for red. Null while he has not.</summary>
        public int? Seat;

        /// <summary>F went down in this frame, and F is down. Only for the Smith.</summary>
        public bool Claim, HoldsClaim;

        /// <summary>Where the rams of a claim should go: 1 or 2, or a click on the upper or lower half of the small map.</summary>
        public Relay.Sim.SmithLane? Lane;

        /// <summary>
        /// Whether the keys that are not in here are anybody's any more, such as P, Escape and the letters of a search. A window reads its own ones itself, but
        /// uses them only in its Filter and only when this is still true. Whoever takes everything leaves an empty one of these, and then it is false.
        /// </summary>
        public bool HasKeys;

        /// <summary>A click on the small map: a place to walk to, whoever stands there.</summary>
        public MapPoint? WalkTo;

        /// <summary>The same for an <see cref="AttackMove"/>, in place of the cursor.</summary>
        public MapPoint? MarchTo;

        /// <summary>False when another window has the focus, or the cursor is beside the picture.</summary>
        public bool HasCursor;

        /// <summary>The cursor in the window, from its lower left corner.</summary>
        public UnityEngine.Vector2 Mouse;

        /// <summary>The point of the ground under the cursor. It may be outside the map.</summary>
        public MapPoint Cursor;
    }

    /// <summary>An order the player just gave, to show at once that it was noticed. It says nothing about what the server does with it.</summary>
    public readonly struct OrderMark
    {
        public OrderMark(Verb verb, MapPoint at, int targetId, bool isTaken)
        {
            Verb = verb;
            At = at;
            TargetId = targetId;
            IsTaken = isTaken;
        }

        public Verb Verb { get; }

        /// <summary>Where to walk to, or the cursor.</summary>
        public MapPoint At { get; }

        /// <summary>Whom to attack, or <see cref="EntityIds.None"/>.</summary>
        public int TargetId { get; }

        /// <summary>False when it is not sent, because the match is not running or too much was pressed at once.</summary>
        public bool IsTaken { get; }
    }

    /// <summary>
    /// A, and then a left click where he should go, or shift and a right click, as in League. Any other order in between takes it back. Read it after the windows, so that a click on
    /// one of them stays theirs.
    /// </summary>
    public sealed class AttackMoveKey
    {
        /// <summary>A setting: A alone is enough, and he goes to the cursor at once.</summary>
        public bool IsQuick { get; set; }

        /// <summary>A was pressed, and the click is still to come.</summary>
        public bool IsArmed { get; private set; }

        public void Read(ref DuelButtons pressed)
        {
            if (IsArmed && pressed.LeftClick && pressed.HasCursor)
            {
                pressed.AttackMove = true;
                pressed.LeftClick = false;
            }
            if (pressed.RightClick && pressed.HasShift) (pressed.AttackMove, pressed.RightClick) = (true, false);
            bool isQuick = IsQuick && pressed.HasCursor;
            if (pressed.AttackKey && isQuick) pressed.AttackMove = true;
            if (pressed.AttackKey) IsArmed = !isQuick;
            else if (pressed.AttackMove || pressed.RightClick || pressed.Stop || pressed.Hold || pressed.Recall || pressed.Q || pressed.W || pressed.E || pressed.R) IsArmed = false;
        }

        public void Forget() => IsArmed = false;
    }

    /// <summary>Turns buttons into orders for the server (SPEC section 04).</summary>
    public static class DuelInput
    {
        /// <summary>How tall and wide the bodies are that a player can click on.</summary>
        public const float BodyHeight = 2f, BodyRadius = 0.5f;

        // Clicking a little beside a hero still means the hero.
        private const float ClickSlack = 0.25f;

        /// <summary>A body rises straight up, and the camera looks down at an angle. So its head covers ground this far north of its feet.</summary>
        private static readonly float TanPitch = (float)Math.Tan(CameraFraming.PitchDegrees * Math.PI / 180.0);
        private static readonly float HeadNorth = (BodyHeight - BodyRadius) / TanPitch;
        private const float SmallestTarget = 0.45f;

        /// <param name="client">Gets the orders. They leave with its next packet.</param>
        /// <param name="pressed">In this frame.</param>
        /// <param name="shown">The heroes as the player saw them when he pressed.</param>
        /// <param name="marks">One is added for each order.</param>
        /// <param name="units">The same for minions, gates, cores and camps. Null for none.</param>
        public static void Apply(MatchClient client, in DuelButtons pressed, IReadOnlyList<HeroPose> shown, List<OrderMark> marks, IReadOnlyList<UnitPose> units = null)
        {
            // Orders from before the first tick would mostly be thrown away, so none are given.
            var newest = client.State.Newest;
            bool isRunning = client.Status == ClientStatus.Playing && newest != null && newest.Tick > 0;

            if (pressed.Stop) Mark(Verb.Stop, EntityIds.None, isRunning && client.Stop(), pressed.Cursor, marks);
            if (pressed.Hold) Mark(Verb.Hold, EntityIds.None, isRunning && client.Hold(), pressed.Cursor, marks);
            if (pressed.RightClick)
            {
                int enemy = EnemyAt(shown, TeamOf(client), pressed.Cursor, units);
                if (enemy != EntityIds.None)
                {
                    Mark(Verb.AttackTarget, enemy, isRunning && client.Attack(enemy), pressed.Cursor, marks);
                }
                else
                {
                    Walk(pressed.Cursor);
                }
            }
            if (pressed.WalkTo is MapPoint far) Walk(far);
            if (pressed.AttackMove)
            {
                Vec2 to = (pressed.MarchTo ?? pressed.Cursor).ToMap();
                Mark(Verb.AttackMove, EntityIds.None, isRunning && client.AttackMove(to), MapPoint.From(to), marks);
            }
            // A duel has no home to go to.
            if (pressed.Recall && newest?.Match != null) Mark(Verb.Recall, EntityIds.None, isRunning && client.Recall(), pressed.Cursor, marks);

            if (pressed.Q) Cast(AbilitySlot.Q, pressed.Cursor);
            if (pressed.W) Cast(AbilitySlot.W, pressed.Cursor);
            if (pressed.E) Cast(AbilitySlot.E, pressed.Cursor);
            if (pressed.R) Cast(AbilitySlot.R, pressed.Cursor);

            void Walk(MapPoint place)
            {
                Vec2 to = place.ToMap();
                Mark(Verb.Move, EntityIds.None, isRunning && client.Move(to), MapPoint.From(to), marks);
            }

            void Cast(AbilitySlot slot, MapPoint cursor)
            {
                // From where the hero really is. Only the picture may be a little behind that.
                bool isTaken = isRunning && Interpolation.TryFind(newest, client.HeroId, out _) && client.CastAt(slot, cursor.ToWay());
                Mark(Verb.CastQ + (int)slot, EntityIds.None, isTaken, cursor, marks);
            }
        }

        /// <summary>
        /// The living enemy under this point of the ground, as the player sees it: also when he points at the head.
        /// The nearest to the cursor wins, then the lowest id (SPEC section 04). <see cref="EntityIds.None"/> for nobody.
        /// </summary>
        /// <param name="units">Of these too, but not a camp that goes home: nothing hurts it. Null for none.</param>
        public static int EnemyAt(IReadOnlyList<HeroPose> shown, Team own, MapPoint cursor, IReadOnlyList<UnitPose> units = null)
        {
            int best = EntityIds.None;
            float bestDistance = BodyRadius + ClickSlack;
            for (int i = 0; i < shown.Count; i++)
            {
                HeroPose hero = shown[i];
                if (hero.Team == own || !hero.IsAlive) continue;
                float distance = Beside(cursor, hero.Position, HeadNorth);
                if (distance > bestDistance || (distance == bestDistance && best != EntityIds.None && hero.EntityId > best)) continue;
                best = hero.EntityId;
                bestDistance = distance;
            }
            if (units == null) return best;
            if (best == EntityIds.None) bestDistance = float.MaxValue;
            for (int i = 0; i < units.Count; i++)
            {
                UnitPose unit = units[i];
                if (!unit.CanBeAttackedBy(own)) continue;
                // Its picture is a little wider than its body in the rules when it is small.
                float reach = Math.Max(unit.Radius, SmallestTarget) + ClickSlack;
                float distance = Beside(cursor, unit.Position, Math.Max(0f, unit.Height - unit.Radius) / TanPitch);
                // The lowest id wins a tie, and those of heroes are lower than all of these.
                if (distance > reach || distance >= bestDistance) continue;
                best = unit.Id;
                bestDistance = distance;
            }
            return best;
        }

        // How far the cursor is from the ground that a body covers, from its feet to where its head hides the ground.
        private static float Beside(MapPoint cursor, MapPoint feet, float headNorth)
        {
            MapPoint offset = cursor - feet;
            float north = Math.Max(0f, Math.Min(headNorth, offset.Y));
            return new MapPoint(offset.X, offset.Y - north).Length;
        }

        /// <summary>Blue has the seats 0 to 2, red 3 to 5.</summary>
        public static Team TeamOf(MatchClient client) => client.Seat < WorldState.SeatCount / 2 ? Team.Blue : Team.Red;

        private static void Mark(Verb verb, int target, bool isTaken, MapPoint at, List<OrderMark> marks) =>
            marks.Add(new OrderMark(verb, at, target, isTaken));
    }
}
