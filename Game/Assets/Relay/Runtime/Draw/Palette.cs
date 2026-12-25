using System.Collections.Generic;
using Relay.Sim;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>The plain colours of the duel, and the materials that show them.</summary>
    public sealed class Palette
    {
        public static readonly Color Ground = new Color(0.45f, 0.46f, 0.43f);
        public static readonly Color Forest = new Color(0.08f, 0.24f, 0.14f);
        public static readonly Color Wall = new Color(0.62f, 0.60f, 0.66f);
        public static readonly Color Pit = new Color(0.33f, 0.25f, 0.20f);
        public static readonly Color BrushFloor = new Color(0.30f, 0.45f, 0.18f);
        public static readonly Color BrushLeaf = new Color(0.45f, 0.68f, 0.22f);
        public static readonly Color Blue = new Color(0.15f, 0.42f, 1f);
        public static readonly Color Red = new Color(0.95f, 0.18f, 0.12f);
        public static readonly Color Dead = new Color(0.35f, 0.35f, 0.35f);
        public static readonly Color Pale = new Color(1f, 0.95f, 0.8f);
        public static readonly Color Gold = new Color(1f, 0.82f, 0.25f);
        public static readonly Color Fire = new Color(1f, 0.45f, 0.08f);
        /// <summary>What an enemy is about to do to the ground. A filled area with a hard edge of this means danger and nothing else (ruling R134).</summary>
        public static readonly Color Danger = new Color(1f, 0.3f, 0.15f);
        public static readonly Color Recall = new Color(0.35f, 0.65f, 1f);

        public static readonly Color Heal = new Color(0.45f, 1f, 0.55f);

        private const string GlowShader = "RelayGlow";
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int GlowColor = Shader.PropertyToID("_Color");

        private readonly Material plain;
        private readonly Dictionary<Color, Material> solids = new Dictionary<Color, Material>();
        private readonly Material glow;
        private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

        /// <param name="plain">An opaque material of the build. Its shader is certain to be there, one found by name is not.</param>
        public Palette(Material plain)
        {
            this.plain = plain;
            glow = new Material(Resources.Load<Shader>(GlowShader));
        }

        public static Color Of(Team team) => team == Team.Blue ? Blue : Red;

        /// <summary>The same colour with this much of it: 0 is nothing, 1 is solid.</summary>
        public static Color Faint(Color color, float alpha) => new Color(color.r, color.g, color.b, Mathf.Clamp01(alpha));

        public Material Solid(Color color)
        {
            if (solids.TryGetValue(color, out Material material)) return material;
            material = new Material(plain);
            material.SetColor(BaseColor, color);
            solids.Add(color, material);
            return material;
        }

        /// <summary>Draws a solid shape in this frame only.</summary>
        public void DrawSolid(Mesh mesh, in Matrix4x4 place, Color color)
        {
            var how = new RenderParams(Solid(color)) { shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On, receiveShadows = true };
            Graphics.RenderMesh(how, mesh, 0, place);
        }

        /// <summary>Draws a see-through shape in this frame only.</summary>
        public void DrawGlow(Mesh mesh, in Matrix4x4 place, Color color)
        {
            block.SetColor(GlowColor, color);
            Graphics.RenderMesh(new RenderParams(glow) { matProps = block }, mesh, 0, place);
        }

        public void Destroy()
        {
            foreach (Material material in solids.Values) Object.Destroy(material);
            solids.Clear();
            Object.Destroy(glow);
        }
    }
}
