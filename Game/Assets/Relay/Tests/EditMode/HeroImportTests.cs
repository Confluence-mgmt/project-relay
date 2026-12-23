using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Relay.Game.Tests
{
    /// <summary>What only Unity itself can say about the files of a hero: that it took them as they are meant. Not in the cloud.</summary>
    public class HeroImportTests
    {
        private const string Folder = "Assets/Relay/Resources/" + HeroView.Folder;

        [TestCase("Colour", true, TextureImporterType.Default)]
        [TestCase("HairColour", true, TextureImporterType.Default)]
        [TestCase("Effects", true, TextureImporterType.Default)]
        [TestCase("Metal", false, TextureImporterType.Default)]
        [TestCase("Relief", false, TextureImporterType.NormalMap)]
        public void Pictures_are_read_as_they_are_meant(string name, bool isColour, TextureImporterType kind)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(Folder + name + ".png");
            Assert.AreEqual(kind, importer.textureType);
            if (kind == TextureImporterType.Default) Assert.AreEqual(isColour, importer.sRGBTexture);
            Assert.IsTrue(importer.mipmapEnabled);
            Assert.IsFalse(importer.alphaIsTransparency, "Unity would smear colours into the empty parts.");
            Assert.GreaterOrEqual(importer.maxTextureSize, Resources.Load<Texture2D>(HeroView.Folder + name).width);
            Assert.AreEqual(name == "Effects" ? 4096 : name == "HairColour" ? 1024 : 2048, Resources.Load<Texture2D>(HeroView.Folder + name).width);
        }

        [Test]
        public void Materials_find_their_pictures()
        {
            var skin = Resources.Load<Material>(HeroView.Folder + "Skin");
            var hair = Resources.Load<Material>(HeroView.Folder + "Hair");
            foreach (string slot in new[] { "_BaseMap", "_BumpMap", "_MetallicGlossMap", "_EmissionMap" }) Assert.IsNotNull(skin.GetTexture(slot), slot);
            foreach (string word in new[] { "_NORMALMAP", "_METALLICSPECGLOSSMAP", "_EMISSION" }) Assert.IsTrue(skin.IsKeywordEnabled(word), word);
            Assert.IsNotNull(hair.GetTexture("_BaseMap"));
            Assert.IsTrue(hair.IsKeywordEnabled("_ALPHATEST_ON"));
            // Hair is cut out of its picture. Without both of these it would be solid sheets.
            Assert.AreEqual(1f, hair.GetFloat("_AlphaClip"));
            Assert.AreEqual(HeroView.HairQueue, hair.renderQueue);
        }

        /// <summary>The order in which Unity draws him, on the materials that the game really uses: ground, fire below, light around him, he, light on him.</summary>
        [Test]
        public void He_is_drawn_over_his_own_fire()
        {
            var parent = new GameObject("Test");
            var view = new HeroView(parent.transform, HeroView.IsJinwoo);
            try
            {
                CollectionAssert.AreEqual(new[] { HeroView.SkinQueue, HeroView.HairQueue, HeroView.ShadeQueue, HeroView.AuraQueue, HeroView.RimQueue }, view.Materials.Select(m => m.renderQueue));
                Assert.IsTrue(view.Materials[0].IsKeywordEnabled("_NORMALMAP"), "a copy keeps the words of its material");
                Assert.IsTrue(view.Materials[1].IsKeywordEnabled("_ALPHATEST_ON"));
            }
            finally
            {
                // Not view.Destroy(): outside of play mode Unity allows only this way.
                foreach (Material material in view.Materials) Object.DestroyImmediate(material);
                Object.DestroyImmediate(parent);
            }
        }

        [Test]
        public void Shaders_compile()
        {
            foreach (string name in new[] { "RelayFire", "RelayAura", "RelayRim", "RelayGhost", "RelayDragon" })
            {
                var shader = Resources.Load<Shader>(name);
                Assert.IsNotNull(shader, name);
                Assert.IsFalse(ShaderUtil.ShaderHasError(shader), name);
                Assert.IsTrue(shader.isSupported, name);
            }
        }

        /// <summary>Unity's skinning puts every corner where ours does. Then all that is tested without Unity is true in it too.</summary>
        [Test]
        public void Unity_bends_him_as_we_do()
        {
            var body = new HeroBody(Resources.Load<TextAsset>(HeroView.Folder + "body").bytes);
            var moves = new HeroMoves(Resources.Load<TextAsset>(HeroView.Folder + "moves").bytes, body);
            var pose = new BodyPose(body.Names.Length);
            var places = new BonePlaces(body.Names.Length);
            moves.Clip("r").Read(20.5, pose);
            places.Read(body, pose);
            var parent = new GameObject("Test");
            var figure = new HeroFigure("Jinwoo", parent.transform, body, body.ToMesh(), Enumerable.Repeat(Resources.Load<Material>(HeroView.Folder + "Skin"), 2).ToArray(), 2, hasShadow: false);
            var baked = new Mesh();
            try
            {
                figure.Show(places, default, new MapPoint(0f, 1f), 0f, default);
                figure.Skin.BakeMesh(baked);
                Vector3[] corners = baked.vertices;
                Assert.AreEqual(body.CornerCount, corners.Length);
                for (int i = 0; i < corners.Length; i += 7) Assert.Less((corners[i] - body.Corner(i, places)).magnitude, 0.004f, $"corner {i}");
            }
            finally
            {
                Object.DestroyImmediate(parent);
                Object.DestroyImmediate(baked);
            }
        }
    }
}
