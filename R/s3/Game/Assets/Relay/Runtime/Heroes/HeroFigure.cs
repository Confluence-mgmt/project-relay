using Relay.Sim;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>One body in the scene: a skin and its bones. It is only put where it is told to, so it needs no Animator and no clips of Unity's.</summary>
    public sealed class HeroFigure
    {
        private static readonly int Strength = Shader.PropertyToID("_Strength"), Clock = Shader.PropertyToID("_Clock");

        private readonly GameObject thing;
        private readonly Transform[] bones;
        private readonly SkinnedMeshRenderer skin;
        private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        private readonly int lightParts;

        /// <param name="lightParts">The parts of the skin, from this one on, whose materials take a strength. The ones before it do not.</param>
        public HeroFigure(string name, Transform parent, HeroBody body, Mesh mesh, Material[] materials, int lightParts, bool hasShadow)
        {
            this.lightParts = lightParts;
            thing = new GameObject(name);
            thing.transform.SetParent(parent, false);
            bones = new Transform[body.Names.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                // All of them hang on the hero himself: where each one is, is worked out already.
                bones[i] = new GameObject(body.Names[i]).transform;
                bones[i].SetParent(thing.transform, false);
            }
            skin = thing.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = mesh;
            skin.bones = bones;
            skin.rootBone = thing.transform;
            skin.quality = SkinQuality.Bone4;
            // Large enough for every move. Then Unity never has to look for his edges, and never drops him at the edge of the picture.
            skin.localBounds = new Bounds(new Vector3(0f, 1.2f, 0f), new Vector3(7f, 5f, 7f));
            skin.sharedMaterials = materials;
            skin.shadowCastingMode = hasShadow ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            Materials = materials;
            Hide();
        }

        public SkinnedMeshRenderer Skin => skin;
        public Material[] Materials { get; }
        public bool IsShown { get; private set; }

        // His bones hang on him and go with him.
        public void Destroy() => Object.Destroy(thing);

        public void Hide()
        {
            IsShown = false;
            thing.SetActive(false);
        }

        public void Show(BonePlaces at, MapPoint place, MapPoint facing, float lean, MapPoint leanTo)
        {
            if (!IsShown) thing.SetActive(true);
            IsShown = true;
            Quaternion turn = Quaternion.LookRotation(new Vector3(facing.X, 0f, facing.Y), Vector3.up);
            // Thrown back by a hit: over his feet, away from it.
            if (lean != 0f)
            {
                float half = lean * Mathf.Deg2Rad / 2f, sin = Mathf.Sin(half);
                turn = new Quaternion(leanTo.Y * sin, 0f, -leanTo.X * sin, Mathf.Cos(half)) * turn;
            }
            thing.transform.SetPositionAndRotation(new Vector3(place.X, 0f, place.Y), turn);
            for (int i = 0; i < bones.Length; i++) bones[i].SetLocalPositionAndRotation(at.Places[i], at.Turns[i]);
        }

        /// <summary>How strong the light on and around him is. At 0 its shaders draw nothing.</summary>
        public void Light(float strength, float clock)
        {
            block.SetFloat(Strength, strength);
            block.SetFloat(Clock, clock);
            for (int part = lightParts; part < Materials.Length; part++) skin.SetPropertyBlock(block, part);
        }
    }
}
