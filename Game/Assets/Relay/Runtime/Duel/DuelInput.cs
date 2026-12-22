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

    /// <summary>Turns buttons into orders for the server (SPEC section 04).</summary>
    public static class DuelInput
    {
        /// <summary>How tall and wide the bodies are that a player can click on.</summary>
        public const float BodyHeight = 2f, BodyRadius = 0.5f;

        // Clicking a little beside a hero still means the hero.
        private const float ClickSlack = 0.25f;

        /// <summary>A body rises straight up, and the camera looks down at an angle. So its head covers ground this far north of its feet.</summary>
        private static readonly float HeadNorth = (BodyHeight - BodyRadius) / (float)Math.Tan(CameraFraming.PitchDegrees * Math.PI / 180.0);

        /// <param name="client">Gets the orders. They leave with its next packet.</param>
        /// <param name="pressed">In this frame.</param>
        /// <param name="shown">The heroes as the player saw them when he pressed.</param>
        /// <param name="marks">One is added for each order.</param>
        public static void Apply(MatchClient client, in DuelButtons pressed, IReadOnlyList<HeroPose> shown, List<OrderMark> marks)
        {
            // Orders from before the first tick would mostly be thrown away, so none are given.
            var newest = client.State.Newest;
            bool isRunning = client.Status == ClientStatus.Playing && newest != null && newest.Tick > 0;

            if (pressed.Stop) Mark(Verb.Stop, EntityIds.None, isRunning && client.Stop(), pressed.Cursor, marks);
            if (pressed.Hold) Mark(Verb.Hold, EntityIds.None, isRunning && client.Hold(), pressed.Cursor, marks);
            if (pressed.RightClick)
            {
                int enemy = EnemyAt(shown, TeamOf(client), pressed.Cursor);
                if (enemy != EntityIds.None)
                {
                    Mark(Verb.AttackTarget, enemy, isRunning && client.Attack(enemy), pressed.Cursor, marks);
                }
                else
                {
                    Vec2 to = pressed.Cursor.ToMap();
                    Mark(Verb.Move, EntityIds.None, isRunning && client.Move(to), MapPoint.From(to), marks);
                }
            }

            if (pressed.Q) Cast(AbilitySlot.Q, pressed.Cursor);
            if (pressed.W) Cast(AbilitySlot.W, pressed.Cursor);
            if (pressed.E) Cast(AbilitySlot.E, pressed.Cursor);
            if (pressed.R) Cast(AbilitySlot.R, pressed.Cursor);

            void Cast(AbilitySlot slot, MapPoint cursor)
            {
                // From where the hero will be when the server reads it, and that is where the player sees it. Without prediction it is
                // drawn in the past, so then from where the server has it.
                bool isTaken = isRunning && Interpolation.TryFind(newest, client.HeroId, out var me)
                    && client.Cast(slot, (cursor - MapPoint.From(client.Own?.Position ?? me.Position)).ToWay());
                Mark(Verb.CastQ + (int)slot, EntityIds.None, isTaken, cursor, marks);
            }
        }

        /// <summary>
        /// The living enemy under this point of the ground, as the player sees it: also when he points at the head.
        /// The nearest to the cursor wins, then the lowest id (SPEC section 04). <see cref="EntityIds.None"/> for nobody.
        /// </summary>
        public static int EnemyAt(IReadOnlyList<HeroPose> shown, Team own, MapPoint cursor)
        {
            int best = EntityIds.None;
            float bestDistance = BodyRadius + ClickSlack;
            for (int i = 0; i < shown.Count; i++)
            {
                HeroPose hero = shown[i];
                if (hero.Team == own || !hero.IsAlive) continue;
                MapPoint offset = cursor - hero.Position;
                float north = Math.Max(0f, Math.Min(HeadNorth, offset.Y));
                float distance = new MapPoint(offset.X, offset.Y - north).Length;
                if (distance > bestDistance || (distance == bestDistance && best != EntityIds.None && hero.EntityId > best)) continue;
                best = hero.EntityId;
                bestDistance = distance;
            }
            return best;
        }

        /// <summary>Blue has the seats 0 to 2, red 3 to 5.</summary>
        public static Team TeamOf(MatchClient client) => client.Seat < WorldState.SeatCount / 2 ? Team.Blue : Team.Red;

        private static void Mark(Verb verb, int target, bool isTaken, MapPoint at, List<OrderMark> marks) =>
            marks.Add(new OrderMark(verb, at, target, isTaken));
    }
}
