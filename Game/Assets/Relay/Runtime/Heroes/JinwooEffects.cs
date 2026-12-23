// Made by Tools/unity/bake.py from Tools/effects/jinwoo.toml and sheets.py. Do not change it here.
using UnityEngine;

namespace Relay.Game
{
    /// <summary>What plays when: Jinwoo's timing table, and where every picture lies in effects.png. The words are explained in Tools/effects.</summary>
    public static class JinwooEffects
    {
        public enum Sheet { Burst, BurstBig, Thrust, ThrustBig, Trail, Ring, Fan, Dust, Flame, Crack, Guard, Shield, Flash, Halo, Star, Rock, Glint, Streak, Shade }

        /// <summary>Of each sheet: how many pictures, and where they lie (left, bottom, right, top).</summary>
        public static readonly Rect4[][] Cells =
        {
            new[] // burst
            {
                new Rect4(0.568481f, 0.248169f, 0.630737f, 0.310425f),
                new Rect4(0.634888f, 0.248169f, 0.697144f, 0.310425f),
                new Rect4(0.701294f, 0.248169f, 0.76355f, 0.310425f),
                new Rect4(0.7677f, 0.248169f, 0.829956f, 0.310425f),
                new Rect4(0.834106f, 0.248169f, 0.896362f, 0.310425f),
                new Rect4(0.900513f, 0.248169f, 0.962769f, 0.310425f),
                new Rect4(0.0020752f, 0.181763f, 0.0643311f, 0.244019f),
                new Rect4(0.0684814f, 0.181763f, 0.130737f, 0.244019f),
                new Rect4(0.134888f, 0.181763f, 0.197144f, 0.244019f),
                new Rect4(0.201294f, 0.181763f, 0.26355f, 0.244019f),
                new Rect4(0.2677f, 0.181763f, 0.329956f, 0.244019f),
                new Rect4(0.334106f, 0.181763f, 0.396362f, 0.244019f),
            },
            new[] // burst_big
            {
                new Rect4(0.783325f, 0.822388f, 0.861206f, 0.900269f),
                new Rect4(0.865356f, 0.822388f, 0.943237f, 0.900269f),
                new Rect4(0.0020752f, 0.724731f, 0.0799561f, 0.802612f),
                new Rect4(0.0841064f, 0.724731f, 0.161987f, 0.802612f),
                new Rect4(0.166138f, 0.724731f, 0.244019f, 0.802612f),
                new Rect4(0.248169f, 0.724731f, 0.32605f, 0.802612f),
                new Rect4(0.3302f, 0.724731f, 0.408081f, 0.802612f),
                new Rect4(0.412231f, 0.724731f, 0.490112f, 0.802612f),
                new Rect4(0.494263f, 0.724731f, 0.572144f, 0.802612f),
                new Rect4(0.576294f, 0.724731f, 0.654175f, 0.802612f),
                new Rect4(0.658325f, 0.724731f, 0.736206f, 0.802612f),
                new Rect4(0.740356f, 0.724731f, 0.818237f, 0.802612f),
            },
            new[] // thrust
            {
                new Rect4(0.400513f, 0.197388f, 0.494019f, 0.244019f),
                new Rect4(0.498169f, 0.197388f, 0.591675f, 0.244019f),
                new Rect4(0.595825f, 0.197388f, 0.689331f, 0.244019f),
                new Rect4(0.693481f, 0.197388f, 0.786987f, 0.244019f),
                new Rect4(0.791138f, 0.197388f, 0.884644f, 0.244019f),
                new Rect4(0.888794f, 0.197388f, 0.9823f, 0.244019f),
                new Rect4(0.0020752f, 0.130981f, 0.0955811f, 0.177612f),
                new Rect4(0.0997314f, 0.130981f, 0.193237f, 0.177612f),
                new Rect4(0.197388f, 0.130981f, 0.290894f, 0.177612f),
                new Rect4(0.295044f, 0.130981f, 0.38855f, 0.177612f),
                new Rect4(0.3927f, 0.130981f, 0.486206f, 0.177612f),
                new Rect4(0.490356f, 0.130981f, 0.583862f, 0.177612f),
            },
            new[] // thrust_big
            {
                new Rect4(0.166138f, 0.3302f, 0.275269f, 0.392456f),
                new Rect4(0.279419f, 0.3302f, 0.38855f, 0.392456f),
                new Rect4(0.3927f, 0.3302f, 0.501831f, 0.392456f),
                new Rect4(0.505981f, 0.3302f, 0.615112f, 0.392456f),
                new Rect4(0.619263f, 0.3302f, 0.728394f, 0.392456f),
                new Rect4(0.732544f, 0.3302f, 0.841675f, 0.392456f),
                new Rect4(0.845825f, 0.3302f, 0.954956f, 0.392456f),
                new Rect4(0.0020752f, 0.248169f, 0.111206f, 0.310425f),
                new Rect4(0.115356f, 0.248169f, 0.224487f, 0.310425f),
                new Rect4(0.228638f, 0.248169f, 0.337769f, 0.310425f),
                new Rect4(0.341919f, 0.248169f, 0.45105f, 0.310425f),
                new Rect4(0.4552f, 0.248169f, 0.564331f, 0.310425f),
            },
            new[] // trail
            {
                new Rect4(0.791138f, 0.11145f, 0.853394f, 0.126831f),
            },
            new[] // ring
            {
                new Rect4(0.822388f, 0.724731f, 0.900269f, 0.802612f),
                new Rect4(0.904419f, 0.724731f, 0.9823f, 0.802612f),
                new Rect4(0.0020752f, 0.6427f, 0.0799561f, 0.720581f),
                new Rect4(0.0841064f, 0.6427f, 0.161987f, 0.720581f),
                new Rect4(0.166138f, 0.6427f, 0.244019f, 0.720581f),
                new Rect4(0.248169f, 0.6427f, 0.32605f, 0.720581f),
                new Rect4(0.3302f, 0.6427f, 0.408081f, 0.720581f),
                new Rect4(0.412231f, 0.6427f, 0.490112f, 0.720581f),
                new Rect4(0.494263f, 0.6427f, 0.572144f, 0.720581f),
                new Rect4(0.576294f, 0.6427f, 0.654175f, 0.720581f),
                new Rect4(0.658325f, 0.6427f, 0.736206f, 0.720581f),
                new Rect4(0.740356f, 0.6427f, 0.818237f, 0.720581f),
            },
            new[] // fan
            {
                new Rect4(0.0020752f, 0.904419f, 0.0955811f, 0.997925f),
                new Rect4(0.0997314f, 0.904419f, 0.193237f, 0.997925f),
                new Rect4(0.197388f, 0.904419f, 0.290894f, 0.997925f),
                new Rect4(0.295044f, 0.904419f, 0.38855f, 0.997925f),
                new Rect4(0.3927f, 0.904419f, 0.486206f, 0.997925f),
                new Rect4(0.490356f, 0.904419f, 0.583862f, 0.997925f),
                new Rect4(0.588013f, 0.904419f, 0.681519f, 0.997925f),
                new Rect4(0.685669f, 0.904419f, 0.779175f, 0.997925f),
                new Rect4(0.783325f, 0.904419f, 0.876831f, 0.997925f),
                new Rect4(0.880981f, 0.904419f, 0.974487f, 0.997925f),
                new Rect4(0.0020752f, 0.806763f, 0.0955811f, 0.900269f),
                new Rect4(0.0997314f, 0.806763f, 0.193237f, 0.900269f),
            },
            new[] // dust
            {
                new Rect4(0.588013f, 0.130981f, 0.634644f, 0.177612f),
                new Rect4(0.638794f, 0.130981f, 0.685425f, 0.177612f),
                new Rect4(0.689575f, 0.130981f, 0.736206f, 0.177612f),
                new Rect4(0.740356f, 0.130981f, 0.786987f, 0.177612f),
                new Rect4(0.791138f, 0.130981f, 0.837769f, 0.177612f),
                new Rect4(0.841919f, 0.130981f, 0.88855f, 0.177612f),
                new Rect4(0.8927f, 0.130981f, 0.939331f, 0.177612f),
                new Rect4(0.943481f, 0.130981f, 0.990112f, 0.177612f),
                new Rect4(0.0020752f, 0.0802002f, 0.0487061f, 0.126831f),
                new Rect4(0.0528564f, 0.0802002f, 0.0994873f, 0.126831f),
                new Rect4(0.103638f, 0.0802002f, 0.150269f, 0.126831f),
                new Rect4(0.154419f, 0.0802002f, 0.20105f, 0.126831f),
            },
            new[] // flame
            {
                new Rect4(0.2052f, 0.0958252f, 0.267456f, 0.126831f),
                new Rect4(0.271606f, 0.0958252f, 0.333862f, 0.126831f),
                new Rect4(0.338013f, 0.0958252f, 0.400269f, 0.126831f),
                new Rect4(0.404419f, 0.0958252f, 0.466675f, 0.126831f),
                new Rect4(0.470825f, 0.0958252f, 0.533081f, 0.126831f),
                new Rect4(0.537231f, 0.0958252f, 0.599487f, 0.126831f),
                new Rect4(0.603638f, 0.0958252f, 0.665894f, 0.126831f),
                new Rect4(0.670044f, 0.0958252f, 0.7323f, 0.126831f),
            },
            new[] // crack
            {
                new Rect4(0.822388f, 0.6427f, 0.900269f, 0.720581f),
                new Rect4(0.904419f, 0.6427f, 0.9823f, 0.720581f),
                new Rect4(0.0020752f, 0.560669f, 0.0799561f, 0.63855f),
                new Rect4(0.0841064f, 0.560669f, 0.161987f, 0.63855f),
                new Rect4(0.166138f, 0.560669f, 0.244019f, 0.63855f),
                new Rect4(0.248169f, 0.560669f, 0.32605f, 0.63855f),
                new Rect4(0.3302f, 0.560669f, 0.408081f, 0.63855f),
                new Rect4(0.412231f, 0.560669f, 0.490112f, 0.63855f),
            },
            new[] // guard
            {
                new Rect4(0.494263f, 0.560669f, 0.572144f, 0.63855f),
                new Rect4(0.576294f, 0.560669f, 0.654175f, 0.63855f),
                new Rect4(0.658325f, 0.560669f, 0.736206f, 0.63855f),
                new Rect4(0.740356f, 0.560669f, 0.818237f, 0.63855f),
                new Rect4(0.822388f, 0.560669f, 0.900269f, 0.63855f),
                new Rect4(0.904419f, 0.560669f, 0.9823f, 0.63855f),
                new Rect4(0.0020752f, 0.478638f, 0.0799561f, 0.556519f),
                new Rect4(0.0841064f, 0.478638f, 0.161987f, 0.556519f),
            },
            new[] // shield
            {
                new Rect4(0.166138f, 0.478638f, 0.244019f, 0.556519f),
                new Rect4(0.248169f, 0.478638f, 0.32605f, 0.556519f),
                new Rect4(0.3302f, 0.478638f, 0.408081f, 0.556519f),
                new Rect4(0.412231f, 0.478638f, 0.490112f, 0.556519f),
                new Rect4(0.494263f, 0.478638f, 0.572144f, 0.556519f),
                new Rect4(0.576294f, 0.478638f, 0.654175f, 0.556519f),
                new Rect4(0.658325f, 0.478638f, 0.736206f, 0.556519f),
                new Rect4(0.740356f, 0.478638f, 0.818237f, 0.556519f),
                new Rect4(0.822388f, 0.478638f, 0.900269f, 0.556519f),
                new Rect4(0.904419f, 0.478638f, 0.9823f, 0.556519f),
                new Rect4(0.0020752f, 0.396606f, 0.0799561f, 0.474487f),
                new Rect4(0.0841064f, 0.396606f, 0.161987f, 0.474487f),
            },
            new[] // flash
            {
                new Rect4(0.197388f, 0.806763f, 0.290894f, 0.900269f),
                new Rect4(0.295044f, 0.806763f, 0.38855f, 0.900269f),
                new Rect4(0.3927f, 0.806763f, 0.486206f, 0.900269f),
                new Rect4(0.490356f, 0.806763f, 0.583862f, 0.900269f),
                new Rect4(0.588013f, 0.806763f, 0.681519f, 0.900269f),
                new Rect4(0.685669f, 0.806763f, 0.779175f, 0.900269f),
            },
            new[] // halo
            {
                new Rect4(0.166138f, 0.396606f, 0.244019f, 0.474487f),
                new Rect4(0.248169f, 0.396606f, 0.32605f, 0.474487f),
                new Rect4(0.3302f, 0.396606f, 0.408081f, 0.474487f),
                new Rect4(0.412231f, 0.396606f, 0.490112f, 0.474487f),
                new Rect4(0.494263f, 0.396606f, 0.572144f, 0.474487f),
                new Rect4(0.576294f, 0.396606f, 0.654175f, 0.474487f),
                new Rect4(0.658325f, 0.396606f, 0.736206f, 0.474487f),
                new Rect4(0.740356f, 0.396606f, 0.818237f, 0.474487f),
                new Rect4(0.822388f, 0.396606f, 0.900269f, 0.474487f),
                new Rect4(0.904419f, 0.396606f, 0.9823f, 0.474487f),
                new Rect4(0.0020752f, 0.314575f, 0.0799561f, 0.392456f),
                new Rect4(0.0841064f, 0.314575f, 0.161987f, 0.392456f),
            },
            new[] // star
            {
                new Rect4(0.73645f, 0.103638f, 0.759644f, 0.126831f),
            },
            new[] // rock
            {
                new Rect4(0.763794f, 0.103638f, 0.786987f, 0.126831f),
            },
            new[] // glint
            {
                new Rect4(0.857544f, 0.11145f, 0.9198f, 0.126831f),
                new Rect4(0.92395f, 0.11145f, 0.986206f, 0.126831f),
                new Rect4(0.0020752f, 0.0606689f, 0.0643311f, 0.0760498f),
                new Rect4(0.0684814f, 0.0606689f, 0.130737f, 0.0760498f),
                new Rect4(0.134888f, 0.0606689f, 0.197144f, 0.0760498f),
                new Rect4(0.201294f, 0.0606689f, 0.26355f, 0.0760498f),
            },
            new[] // streak
            {
                new Rect4(0.2677f, 0.0606689f, 0.329956f, 0.0760498f),
                new Rect4(0.334106f, 0.0606689f, 0.396362f, 0.0760498f),
                new Rect4(0.400513f, 0.0606689f, 0.462769f, 0.0760498f),
                new Rect4(0.466919f, 0.0606689f, 0.529175f, 0.0760498f),
                new Rect4(0.533325f, 0.0606689f, 0.595581f, 0.0760498f),
                new Rect4(0.599731f, 0.0606689f, 0.661987f, 0.0760498f),
            },
            new[] // shade
            {
                new Rect4(0.666138f, 0.0606689f, 0.681519f, 0.0760498f),
            },
        };

        public static readonly EffectRow[] BasicR =
        {
            new EffectRow(at: 5.4f, sheet: Sheet.Thrust, life: 4.5f, plane: Plane.Aim, width: 1.55f, height: 0.8f, place: new Vector3(0f, 1.25f, 0.85f), fromLeft: true, bridge: true),
            new EffectRow(at: 5f, sheet: Sheet.Dust, life: 13f, plane: Plane.Up, width: 0.85f, height: 0.85f, place: new Vector3(-0.2f, 0.12f, 0.62f), grow0: 0.7f, grow1: 1f, under: true),
        };

        public static readonly EffectRow[] BasicL =
        {
            new EffectRow(at: 5.4f, sheet: Sheet.Thrust, life: 4.5f, plane: Plane.Aim, width: 1.55f, height: 0.8f, place: new Vector3(0f, 1.2f, 0.85f), beyond: 2.1f, fromLeft: true, bridge: true),
        };

        public static readonly EffectRow[] BasicHit =
        {
            new EffectRow(at: 0f, sheet: Sheet.Burst, life: 6f, plane: Plane.Cam, width: 1.35f, height: 1.35f, grow0: 0.75f, grow1: 1.1f),
            new EffectRow(at: 0f, sheet: Sheet.Streak, life: 8f, plane: Plane.Sparks, sparks: new SparkRule(9, 5f, 11f, 55f, 4f, 8f, 0.34f, 0.045f)),
        };

        public static readonly EffectRow[] Q =
        {
            new EffectRow(at: 4.6f, sheet: Sheet.Thrust, life: 5f, plane: Plane.Aim, width: 1.75f, height: 0.85f, place: new Vector3(0f, 1.3f, 0.9f), fromLeft: true),
            new EffectRow(at: 31.5f, sheet: Sheet.Thrust, life: 5.5f, plane: Plane.Aim, width: 1.85f, height: 1.05f, place: new Vector3(0f, 1.45f, 0.88f), rise: 0.35f, fromLeft: true),
            new EffectRow(at: 38.5f, sheet: Sheet.Ring, life: 9f, plane: Plane.Ground, width: 2.1f, height: 2.1f, place: new Vector3(0f, 0.02f, 0f), fade0: 0.6f, fade1: 0.6f, under: true),
            new EffectRow(at: 46.2f, sheet: Sheet.Dust, life: 15f, plane: Plane.Up, width: 1.15f, height: 1.15f, place: new Vector3(-0.18f, 0.15f, 0.8f), under: true),
            new EffectRow(at: 47.7f, sheet: Sheet.Fan, life: 6f, plane: Plane.Ground, width: 3.36f, height: 4.7f, place: new Vector3(0f, 0.03f, 0f), fade0: 0.95f, fade1: 0.7f, fromLeft: true, under: true),
            new EffectRow(at: 47.5f, sheet: Sheet.ThrustBig, life: 4.5f, plane: Plane.Aim, width: 2.45f, height: 1.15f, place: new Vector3(0f, 0.95f, 0.8f), fromLeft: true),
            new EffectRow(at: 48f, sheet: Sheet.Crack, life: 40f, plane: Plane.Ground, width: 1.9f, height: 1.9f, place: new Vector3(0f, 0.015f, 1.45f), under: true),
        };

        public static readonly EffectRow[] QHit =
        {
            new EffectRow(at: 0f, sheet: Sheet.Burst, life: 6f, plane: Plane.Cam, width: 1.25f, height: 1.25f, grow0: 0.75f, grow1: 1.1f),
            new EffectRow(at: 0f, sheet: Sheet.Streak, life: 8f, plane: Plane.Sparks, sparks: new SparkRule(8, 5f, 11f, 55f, 4f, 8f, 0.32f, 0.045f)),
        };

        public static readonly EffectRow[] QHeavy =
        {
            new EffectRow(at: 0f, sheet: Sheet.BurstBig, life: 8f, plane: Plane.Cam, width: 1.8f, height: 1.8f, place: new Vector3(0f, 0f, 0.3f)),
            new EffectRow(at: 0.3f, sheet: Sheet.Ring, life: 9f, plane: Plane.Ground, width: 2.9f, height: 2.9f, place: new Vector3(0f, 0.03f, 0f), under: true),
            new EffectRow(at: 0f, sheet: Sheet.Streak, life: 13f, plane: Plane.Sparks, sparks: new SparkRule(26, 6f, 17f, 62f, 6f, 13f, 0.5f, 0.06f)),
            new EffectRow(at: 0.5f, sheet: Sheet.Dust, life: 18f, plane: Plane.Up, width: 1.5f, height: 1.5f, place: new Vector3(0.35f, 0.2f, 0.3f), under: true),
            new EffectRow(at: 1f, sheet: Sheet.Dust, life: 17f, plane: Plane.Up, width: 1.3f, height: 1.3f, place: new Vector3(-0.45f, 0.2f, 0.35f), flip: true, under: true),
        };

        public static readonly EffectRow[] W =
        {
            new EffectRow(at: 0f, sheet: Sheet.Guard, life: 5f, plane: Plane.Flat, width: 2.5f, height: 2.5f, place: new Vector3(0f, 1.05f, 0.05f), follow: true),
            new EffectRow(at: 3f, sheet: Sheet.Shield, life: 72f, plane: Plane.Flat, width: 2.5f, height: 2.5f, place: new Vector3(0f, 1.05f, 0.05f), fade0: 0.75f, fade1: 0.75f, fps: 12f, follow: true, held: true),
        };

        public static readonly EffectRow[] WParry =
        {
            new EffectRow(at: 0f, sheet: Sheet.Flash, life: 2.2f, plane: Plane.Cam, width: 1.8f, height: 1.8f, place: new Vector3(0f, 1.22f, 0.92f), again: 0.5f),
            new EffectRow(at: 0.6f, sheet: Sheet.Halo, life: 7f, plane: Plane.Cam, width: 1.9f, height: 1.9f, place: new Vector3(0f, 1.22f, 0.92f), again: 0.75f),
            new EffectRow(at: 0f, sheet: Sheet.Glint, life: 10f, plane: Plane.Sparks, sparks: new SparkRule(16, 5f, 13f, 85f, 4f, 10f, 0.36f, 0.05f), place: new Vector3(0f, 1.22f, 0.92f)),
        };

        public static readonly EffectRow[] E =
        {
            new EffectRow(at: 0f, sheet: Sheet.Dust, life: 14f, plane: Plane.Up, width: 1.25f, height: 1.25f, place: new Vector3(0f, 0.18f, -0.25f), under: true),
            new EffectRow(at: 0.5f, sheet: Sheet.Streak, life: 9f, plane: Plane.Aim, width: 4.5f, height: 0.55f, place: new Vector3(0f, 0.75f, -0.2f), fade0: 0.35f, fade1: 0.1f, fromLeft: true, span: true, under: true),
            new EffectRow(at: 7f, sheet: Sheet.Dust, life: 13f, plane: Plane.Up, width: 1f, height: 1f, place: new Vector3(-0.1f, 0.12f, 0.45f), follow: true, under: true),
        };

        public static readonly EffectRow[] R =
        {
            new EffectRow(at: 2.4f, sheet: Sheet.Ring, life: 9f, plane: Plane.Ground, width: 3f, height: 3f, place: new Vector3(0f, 0.02f, 0f), under: true),
            new EffectRow(at: 2.4f, sheet: Sheet.Dust, life: 18f, plane: Plane.Up, width: 2f, height: 2f, place: new Vector3(0f, 0.2f, 0f), under: true),
            new EffectRow(at: 12f, sheet: Sheet.Crack, life: 46f, plane: Plane.Ground, width: 3.8f, height: 3.8f, place: new Vector3(0f, 0.015f, 0.9f), under: true),
            new EffectRow(at: 12f, sheet: Sheet.BurstBig, life: 4f, plane: Plane.Cam, width: 3.4f, height: 3.4f, place: new Vector3(0f, 0.25f, 0.9f)),
            new EffectRow(at: 12f, sheet: Sheet.Ring, life: 10f, plane: Plane.Ground, width: 5f, height: 5f, place: new Vector3(0f, 0.03f, 0.9f), under: true),
            new EffectRow(at: 12f, sheet: Sheet.Streak, life: 16f, plane: Plane.Sparks, sparks: new SparkRule(34, 6f, 17f, 110f, 7f, 16f, 0.46f, 0.06f), place: new Vector3(0f, 0.2f, 0.9f)),
            new EffectRow(at: 11.9f, sheet: Sheet.Rock, life: 20f, plane: Plane.Sparks, sparks: new SparkRule(22, 4f, 11f, 180f, 12f, 20f, 0.3f, 0.17f), place: new Vector3(0f, 0.2f, 0.9f)),
            new EffectRow(at: 12.4f, sheet: Sheet.Dust, life: 22f, plane: Plane.Up, width: 2.1f, height: 2.1f, place: new Vector3(0.9f, 0.3f, 0.9f), under: true),
            new EffectRow(at: 12.8f, sheet: Sheet.Dust, life: 22f, plane: Plane.Up, width: 2.1f, height: 2.1f, place: new Vector3(-0.9f, 0.3f, 0.9f), flip: true, under: true),
        };

        public static readonly EffectRow[] RHit =
        {
            new EffectRow(at: 0f, sheet: Sheet.BurstBig, life: 11f, plane: Plane.Cam, width: 2.9f, height: 2.9f),
            new EffectRow(at: 0f, sheet: Sheet.Ring, life: 10f, plane: Plane.Ground, width: 3.6f, height: 3.6f, place: new Vector3(0f, -1.1f, 0f), under: true),
            new EffectRow(at: 0f, sheet: Sheet.Streak, life: 15f, plane: Plane.Sparks, sparks: new SparkRule(34, 7f, 19f, 75f, 7f, 15f, 0.55f, 0.065f)),
        };

        public static readonly EffectRow[] Victory =
        {
            new EffectRow(at: 16f, sheet: Sheet.Flash, life: 3f, plane: Plane.Cam, width: 1.9f, height: 1.9f, place: new Vector3(0f, 1.15f, 0.62f)),
            new EffectRow(at: 16f, sheet: Sheet.Glint, life: 9f, plane: Plane.Sparks, sparks: new SparkRule(12, 4f, 9f, 110f, 5f, 9f, 0.3f, 0.04f), place: new Vector3(0f, 0f, 0f)),
        };

        // Curves: tick, strength, tick, strength and so on.
        public static readonly float[] AuraR = { 0f, 0.3f, 1.5f, 1f, 3f, 1.3f, 5f, 0.9f, 8f, 1.2f, 12f, 1.7f, 16f, 0.7f, 22f, 0f };
        public static readonly float[] AuraWParry = { 0f, 0f, 2f, 1f, 10f, 0.5f, 205f, 0.35f, 210f, 0f };
        public static readonly float[] AuraVictory = { 0f, 0f, 15.5f, 0f, 17f, 0.9f, 24f, 0.3f, 34f, 0.4f, 37f, 1.2f, 60f, 0.7f, 70f, 0.6f };
        public static readonly float[] AuraQ = { 0f, 0f, 4f, 0.25f, 6f, 0.4f, 13f, 0.36f, 15f, 0.58f, 22f, 0.54f, 24f, 0.76f, 31f, 0.72f, 33f, 0.94f, 44f, 1.2f, 48f, 1.4f, 52f, 0.9f, 57f, 0f };
        public static readonly float[] FlamesQ = { 0f, 0f, 36f, 0f, 40f, 0.7f, 45.5f, 1.2f, 46.5f, 0f };
        public static readonly float[] FlamesWParry = { 0f, 0f, 2f, 1f, 9f, 0.7f, 205f, 0.7f, 210f, 0f };

        public const float LookPauseLight = 1f;
        public const float LookPauseHeavy = 2.5f;
        public const float LookShakeLight = 0f;
        public const float LookShakeHeavy = 0.07f;
        public static readonly float[] LookFlinch = { 3f, 9f };
        public const float TrailLife = 2.6f;
        public const float TrailAfter = 2.5f;
        public const float TrailWidth = 0.25f;
        public const float TrailHeavy = 1.35f;
        public const float StepNear = 2f;
        public const float StepFar = 2.35f;
        public const float StepWalk = 1.1f;
        public static readonly float[] GhostsAt = { 0f, 2.4f, 4.8f };
        public const float GhostsLife = 7.5f;
        public const float GhostsFill = 0.72f;
        public const float GhostsEdge = 1f;
        public const float DragonWake = 0f;
        public const float DragonCoil = 1.2f;
        public const float DragonFree = 12f;
        public const float DragonSpeed = 18f;
        public const float DragonWide = 2.5f;
        public const float DragonAhead = 0.8f;
        public const float DragonHeight = 1.4f;
        public const float DragonCover = 0.24f;
        public const float DragonFade = 3.5f;
        public static readonly float[] FlamesSize = { 0.62f, 0.34f };
        public const float AuraReach = 0.21f;
        public const float AuraGlow = 0.42f;
        public const float AuraRim = 0.55f;
        public const float DazeAbove = 0.4f;
        public const float DazeRadius = 0.3f;
        public const float DazeSize = 0.27f;
        public const float DazeTurn = 9f;
        public static readonly float[] PowerAura = AuraWParry;
        public static readonly float[] PowerFlames = FlamesWParry;
        public const string Idle = "idle";
        public const string Run = "run";

        /// <summary>By <see cref="Move"/>.</summary>
        public static readonly MoveDef[] Moves =
        {
            new MoveDef(clips: new[] { "basic_r", "basic_r_step" }, blend: 3f, rows: BasicR, hit: BasicHit, free: 7f),
            new MoveDef(clips: new[] { "basic_l", "basic_l_step" }, blend: 3f, rows: BasicL, hit: BasicHit, free: 7f),
            new MoveDef(clips: new[] { "q" }, blend: 3f, ways: new[] { "q_forward", "q_left45", "q_left90", "q_left135", "q_back", "q_right135", "q_right90", "q_right45" }, rows: Q, hit: QHit, last: QHeavy, aura: AuraQ, flames: FlamesQ),
            new MoveDef(clips: new[] { "w" }, blend: 3f, walk: new[] { "w_walk_forward", "w_walk_left45", "w_walk_left90", "w_walk_left135", "w_walk_back", "w_walk_right135", "w_walk_right90", "w_walk_right45" }, hold: "w_hold", shake: "w_hit", lower: "w_down", rows: W, parry: WParry),
            new MoveDef(clips: new[] { "e" }, blend: 1f, rows: E, free: 8f, ghosts: true),
            new MoveDef(clips: new[] { "r" }, blend: 1f, rows: R, hit: RHit, aura: AuraR, heavy: true, marks: new[] { 3f, 12f, 24f }, feet: new[] { new FootTrail("foot_r", 9.9f, 12f, 0.75f), new FootTrail("ball_r", 9.9f, 12f, 0.45f) }),
            new MoveDef(clips: new[] { "stun" }, blend: 2f, stays: true),
            new MoveDef(clips: new[] { "death" }, blend: 2f, stays: true),
            new MoveDef(clips: new[] { "victory" }, blend: 3f, rows: Victory, aura: AuraVictory, stays: true),
        };
    }
}
