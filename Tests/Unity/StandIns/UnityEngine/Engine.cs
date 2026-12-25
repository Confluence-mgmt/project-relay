using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace UnityStandIns
{
    /// <summary>A shape that was drawn in the last frame.</summary>
    public readonly struct DrawnShape
    {
        internal DrawnShape(string mesh, Matrix4x4 place, Color color, Material material = null) { Mesh = mesh; Place = place; Color = color; Material = material; }
        public string Mesh { get; }
        public Matrix4x4 Place { get; }
        public Color Color { get; }
        public Material Material { get; }
    }

    /// <summary>A box or, with a text, some writing on top of the picture of the last frame.</summary>
    public readonly struct DrawnBox
    {
        internal DrawnBox(Rect place, string text, int size, Color color, string font, float line = 0f, float corner = 0f, TextAnchor side = TextAnchor.MiddleCenter, string picture = null)
        {
            Place = place;
            Text = text;
            Size = size;
            Color = color;
            Font = font;
            Line = line;
            Corner = corner;
            Side = side;
            Picture = picture;
        }


        public Rect Place { get; }
        public string Text { get; }
        public int Size { get; }
        public Color Color { get; }

        /// <summary>The file of the letters. Null for Unity's own.</summary>
        public string Font { get; }
        public float Line { get; }
        public float Corner { get; }
        public TextAnchor Side { get; }

        /// <summary>The name of what is drawn there. Null for plain colour.</summary>
        public string Picture { get; }
    }

    /// <summary>
    /// Runs scripts frame by frame in the order Unity does, with a clock of its own, and writes down what they draw. It has no
    /// pictures, physics or sound, and an exception in a script goes straight to the test.
    /// </summary>
    public static class Engine
    {
        internal static readonly List<GameObject> Objects = new List<GameObject>();
        private static readonly List<MonoBehaviour> Found = new List<MonoBehaviour>();
        private static readonly List<UnityEngine.Object> Buried = new List<UnityEngine.Object>();
        private static List<Stack<IEnumerator>> routines = new List<Stack<IEnumerator>>(), running = new List<Stack<IEnumerator>>();
        private static readonly Event Layout = new Event { type = EventType.Layout }, Repaint = new Event { type = EventType.Repaint };

        // .NET lets go of what it knows about a type whenever it collects garbage, and to find a method again costs thousands of bytes. A test that counts
        // bytes then fails now and then. So they are kept here.
        private static readonly Dictionary<(Type, string), MethodInfo> Methods = new Dictionary<(Type, string), MethodInfo>();

        public static List<DrawnShape> Shapes { get; } = new List<DrawnShape>();
        public static List<DrawnBox> Writing { get; } = new List<DrawnBox>();

        /// <summary>Drawn at once, in the last frame.</summary>
        public static List<Mesh> Meshes { get; } = new List<Mesh>();

        /// <summary>What is in each scene.</summary>
        public static Dictionary<string, Action> Scenes { get; } = new Dictionary<string, Action>();

        public static double Seconds { get; private set; } = 10;
        public static double FrameSeconds { get; private set; } = 1 / 60.0;

        /// <summary>Of the frame that runs now, or of the next one.</summary>
        public static int FrameNumber { get; private set; }

        /// <summary>As when the game is closed.</summary>
        public static void Clear()
        {
            foreach (GameObject thing in Objects.ToArray()) Bury(thing);
            Clean();
            routines.Clear();
        }

        public static void Frame()
        {
            Seconds += FrameSeconds;
            Shapes.Clear();
            Writing.Clear();
            Meshes.Clear();
            foreach (MonoBehaviour script in Scripts())
            {
                if (script.HasStarted) continue;
                script.HasStarted = true;
                if (Call(script, "Start") is IEnumerator routine) Begin(routine);
            }
            foreach (MonoBehaviour script in Scripts()) Call(script, "Update");
            (running, routines) = (routines, running);
            routines.Clear();
            foreach (var routine in running)
                if (Step(routine)) routines.Add(routine);
            foreach (MonoBehaviour script in Scripts()) Call(script, "LateUpdate");
            Event.current = Layout;
            foreach (MonoBehaviour script in Scripts()) Call(script, "OnGUI");
            Event.current = Repaint;
            foreach (MonoBehaviour script in Scripts()) Call(script, "OnGUI");
            Event.current = null;
            FrameNumber++;
            Clean();
        }

        /// <summary>Plays a [UnityTest] to its end.</summary>
        public static void Run(IEnumerator test)
        {
            var routine = new Stack<IEnumerator>(new[] { test });
            for (int frame = 0; Step(routine); frame++)
            {
                if (frame > 100_000) throw new TimeoutException("The test never ends.");
                Frame();
            }
        }

        internal static void Begin(IEnumerator routine)
        {
            var started = new Stack<IEnumerator>(new[] { routine });
            if (Step(started)) routines.Add(started);
        }

        internal static void Load(string scene)
        {
            Clear();
            Scenes[scene]();
        }

        internal static object Call(MonoBehaviour script, string name) => Find(script.GetType(), name)?.Invoke(script, BindingFlags.DoNotWrapExceptions, null, null, null);

        internal static object Call(Component part, string name) => part is MonoBehaviour script ? Call(script, name) : null;

        internal static void Bury(UnityEngine.Object thing) => Buried.Add(thing);

        private static MethodInfo Find(Type type, string name)
        {
            if (!Methods.TryGetValue((type, name), out MethodInfo found))
                Methods.Add((type, name), found = type.GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null));
            return found;
        }

        // Every bone of a hero is an object, so this must not make something new for each of them.
        private static List<MonoBehaviour> Scripts()
        {
            Found.Clear();
            for (int i = 0; i < Objects.Count; i++)
                for (int part = 0; part < Objects[i].Parts.Count; part++)
                    if (Objects[i].Parts[part] is MonoBehaviour script) Found.Add(script);
            return Found;
        }

        private static void Clean()
        {
            for (int i = 0; i < Buried.Count; i++)
            {
                UnityEngine.Object thing = Buried[i];
                if (thing.IsDestroyed) continue;
                if (thing is GameObject whole)
                {
                    foreach (Component part in whole.Parts)
                    {
                        Call(part, "OnDestroy");
                        part.IsDestroyed = true;
                    }
                    Objects.Remove(whole);
                }
                thing.IsDestroyed = true;
            }
            Buried.Clear();
        }

        // False when it is over.
        private static bool Step(Stack<IEnumerator> routine)
        {
            while (routine.Count > 0)
            {
                IEnumerator top = routine.Peek();
                if (top.Current is WaitForSecondsRealtime wait && Seconds < wait.Until) return true;
                if (!top.MoveNext()) routine.Pop();
                else if (top.Current is IEnumerator inner) routine.Push(inner);
                else return true;
            }
            return false;
        }
    }
}
