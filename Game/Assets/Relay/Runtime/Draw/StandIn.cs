using System;
using System.Collections.Generic;
using Relay.Protocol;
using Relay.Sim;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>
    /// A hero of plain shapes until he has a body of his own (ruling R49: never shown as progress on looks). Nobody can take one for the other: Jinwoo
    /// has fists, Braum is broad and carries a shield as wide as himself, Kite is thin with a cape and a bow, Vex is low with two blades and a split scarf, Mira has a robe and a staff with a ring,
    /// Sable is a tall cone with a broken prism in the air before her. The hat is blue and the horns are red.
    /// </summary>
    public sealed class StandIn
    {
        internal const int PunchTicks = 5;

        private readonly Palette palette;
        private readonly HeroKind kind;
        private readonly Mesh body, hand, hat, horns;

        public StandIn(Palette palette, HeroKind kind)
        {
            this.palette = palette;
            this.kind = kind;
            switch (kind)
            {
                case HeroKind.Braum:
                    body = new ShapeMesh().Turned(20, (0f, 0f), (0.55f, 0.06f), (0.75f, 0.4f), (0.8f, 1.35f), (0.55f, 1.75f), (0.28f, 1.95f), (0f, 2f)).ToMesh("Braum Body");
                    hand = new ShapeMesh().Box(new Vector3(-0.7f, 0.25f, 0.75f), new Vector3(0.7f, 1.7f, 0.95f)).ToMesh("Braum Shield");
                    break;
                case HeroKind.Kite:
                    body = new ShapeMesh().Turned(20, (0f, 0f), (0.5f, 0.04f), (0.3f, 0.7f), (0.26f, 1.5f), (0.3f, 1.7f), (0.2f, 2f), (0f, 2.1f)).ToMesh("Kite Body");
                    hand = new ShapeMesh()
                        .Box(new Vector3(-0.05f, 0.45f, 0.35f), new Vector3(0.05f, 0.85f, 0.45f)).Box(new Vector3(-0.05f, 0.8f, 0.45f), new Vector3(0.05f, 1.5f, 0.57f))
                        .Box(new Vector3(-0.05f, 1.45f, 0.35f), new Vector3(0.05f, 1.85f, 0.45f)).ToMesh("Kite Bow");
                    break;
                case HeroKind.Sable:
                    body = new ShapeMesh().Turned(20, (0f, 0f), (0.72f, 0.04f), (0.5f, 0.6f), (0.2f, 1.9f), (0.1f, 2.35f), (0f, 2.4f)).ToMesh("Sable Mantle");
                    // Two halves that do not meet.
                    hand = new ShapeMesh()
                        .Box(new Vector3(-0.16f, 0.8f, 0.7f), new Vector3(0.1f, 1.25f, 0.9f)).Box(new Vector3(-0.04f, 1.4f, 0.74f), new Vector3(0.22f, 1.85f, 0.94f)).ToMesh("Sable Prism");
                    break;
                case HeroKind.Vex:
                    body = new ShapeMesh().Turned(20, (0f, 0f), (0.3f, 0.05f), (0.42f, 0.3f), (0.4f, 1.05f), (0.3f, 1.3f), (0.22f, 1.5f), (0f, 1.6f))
                        .Box(new Vector3(-0.22f, 1.05f, -1.05f), new Vector3(-0.06f, 1.15f, -0.25f)).Box(new Vector3(0.06f, 1.05f, -1.05f), new Vector3(0.22f, 1.15f, -0.25f)).ToMesh("Vex Body");
                    hand = new ShapeMesh()
                        .Box(new Vector3(-0.52f, 0.75f, 0.2f), new Vector3(-0.44f, 0.87f, 0.95f)).Box(new Vector3(0.44f, 0.75f, 0.2f), new Vector3(0.52f, 0.87f, 0.95f)).ToMesh("Vex Blades");
                    break;
                case HeroKind.Mira:
                    // A long robe, and a staff with a ring on top.
                    body = new ShapeMesh().Turned(20, (0f, 0f), (0.7f, 0.04f), (0.42f, 0.8f), (0.34f, 1.45f), (0.36f, 1.7f), (0.22f, 1.95f), (0f, 2.05f)).ToMesh("Mira Body");
                    hand = new ShapeMesh().Box(new Vector3(0.42f, 0.1f, 0.3f), new Vector3(0.5f, 1.9f, 0.38f))
                        .Box(new Vector3(0.24f, 1.9f, 0.3f), new Vector3(0.68f, 1.98f, 0.38f)).Box(new Vector3(0.24f, 2.3f, 0.3f), new Vector3(0.68f, 2.38f, 0.38f))
                        .Box(new Vector3(0.24f, 1.98f, 0.3f), new Vector3(0.32f, 2.3f, 0.38f)).Box(new Vector3(0.6f, 1.98f, 0.3f), new Vector3(0.68f, 2.3f, 0.38f)).ToMesh("Mira Staff");
                    break;
                default:
                    body = new ShapeMesh().Turned(20, (0f, 0f), (0.35f, 0.06f), (0.5f, 0.35f), (0.5f, 1.5f), (0.42f, 1.78f), (0.24f, 1.95f), (0f, 2f)).ToMesh("Body");
                    hand = new ShapeMesh().Box(new Vector3(-0.16f, 1f, 0.3f), new Vector3(0.16f, 1.32f, 0.95f)).ToMesh("Fist");
                    break;
            }
            hat = new ShapeMesh().Turned(20, (0.75f, 1.6f), (0.75f, 1.68f), (0.2f, 2.15f), (0f, 2.15f)).ToMesh("Blue Hat");
            horns = new ShapeMesh()
                .Box(new Vector3(-0.62f, 1.55f, -0.1f), new Vector3(-0.4f, 2.45f, 0.12f))
                .Box(new Vector3(0.4f, 1.55f, -0.1f), new Vector3(0.62f, 2.45f, 0.12f)).ToMesh("Red Horns");
        }

        /// <param name="hero">Where he is drawn, and whether he lives.</param>
        /// <param name="casts">What he does.</param>
        /// <param name="now">The tick of the casts.</param>
        /// <param name="color">Of his team, white for a moment when he is hit, grey when he is dead.</param>
        public void Draw(in HeroPose hero, CastBook casts, double now, Color color)
        {
            var (height, spin) = kind == HeroKind.Jinwoo ? Kick(casts, hero.EntityId, now) : (0f, 0f);
            Vector3 place = At(hero.Position, height);
            Quaternion turn = Turn(hero.Facing) * Quaternion.Euler(0f, spin, 0f);
            if (!hero.IsAlive)
            {
                // On its back.
                place.y = 0.5f;
                turn = Turn(hero.Facing) * Quaternion.Euler(-90f, 0f, 0f);
            }
            var where = Matrix4x4.TRS(place, turn, Vector3.one);
            palette.DrawSolid(body, where, color);
            palette.DrawSolid(hero.Team == Team.Blue ? hat : horns, where, color);
            if (!hero.IsAlive) return;
            var reach = Matrix4x4.TRS(place, turn, new Vector3(1f, 1f, 1f + Reach(casts, hero.EntityId, now)));
            palette.DrawSolid(hand, reach, Palette.Pale);
        }

        // How far the fist is out: back during a windup, forward right after a blow.
        private static float Reach(CastBook casts, int entityId, double now)
        {
            double since = casts.TimeOf(entityId, now) - casts.LastPunch(entityId);
            if (since >= 0 && since < PunchTicks) return (float)(1.3 * (1 - since / PunchTicks));
            for (int i = 0; i < casts.Windups.Count; i++)
                if (casts.Windups[i].SourceId == entityId) return -0.45f;
            return 0f;
        }

        // Up when the rules let him slide, once around until he stops, down again soon after the dragon is out. Height is only a picture.
        private static (float Height, float Spin) Kick(CastBook casts, int entityId, double now)
        {
            AbilityDef kick = casts.KitOf(entityId).R;
            if (kick?.Dash == null) return (0f, 0f);
            double up = kick.Dash.Value.FirstTick, around = up + kick.Dash.Value.Ticks, down = kick.ControlTick * 0.8;
            for (int i = 0; i < casts.Casts.Count; i++)
            {
                var cast = casts.Casts[i];
                if (cast.SourceId != entityId || cast.Slot != AbilitySlot.R) continue;
                double tick = casts.TimeOf(cast, now) - cast.StartTick;
                if (tick < up || tick > down) return (0f, 0f);
                float height = 1.4f * Mathf.Sin((float)((tick - up) / (down - up) * Math.PI));
                return (height, 360f * Mathf.Clamp01((float)((tick - up) / (around - up))));
            }
            return (0f, 0f);
        }

        private static Vector3 At(MapPoint map, float height) => new Vector3(map.X, height, map.Y);

        private static Quaternion Turn(MapPoint facing) => Quaternion.LookRotation(new Vector3(facing.X, 0f, facing.Y), Vector3.up);
    }
}
