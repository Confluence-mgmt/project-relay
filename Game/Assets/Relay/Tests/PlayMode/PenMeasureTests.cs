using System;
using System.Collections;
using System.Diagnostics;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;

namespace Relay.Game.Tests
{
    /// <summary>
    /// The question that only a PC with Unity can answer (docs/design/SCREEN-IN-UNITY.md): what does the fullest picture of the plan, 336 pictures and 155 texts, cost
    /// on a frame, drawn as today and drawn by <see cref="PartPen"/>? The answer is in the log, in lines that begin with "Relay pen:".
    /// </summary>
    public class PenMeasureTests
    {
        private const int Pictures = 336, Texts = 155, Warm = 60, Frames = 300;

        private sealed class Stage : MonoBehaviour
        {
            private static readonly Lettering How = new Lettering(Face.Strong, 16);
            private static readonly Color White = new Color(1f, 1f, 1f);
            private readonly Stopwatch watch = new Stopwatch();
            private GUIStyle text;
            private PartPen pen;
            private Part icon, frame;

            /// <summary>0 nothing, 1 IMGUI, 2 the pen.</summary>
            public int Way { get; set; }

            public double Milliseconds => watch.Elapsed.TotalMilliseconds;
            public void Restart() => watch.Reset();

            private void Awake()
            {
                pen = PartPen.Load();
                icon = pen.Book.Of("icon-red_axe");
                frame = pen.Book.Of("button-steel");
            }

            private void OnGUI()
            {
                if (Event.current.type != EventType.Repaint || Way == 0) return;
                text ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = false, clipping = TextClipping.Overflow, richText = false, fontSize = 16, font = Look.FontOf(Face.Strong) };
                watch.Start();
                if (Way == 1) Old();
                else New();
                watch.Stop();
            }

            private static Rect Place(int i) => new Rect(20f + i % 28 * 44f, 20f + i / 28 * 50f, 42f, 42f);
            private static Rect Line(int i) => new Rect(20f + i % 10 * 120f, 30f + i / 10 * 40f, 100f, 20f);

            private void Old()
            {
                for (int i = 0; i < Pictures; i++) GUI.DrawTexture(Place(i), pen.Book.Picture, ScaleMode.StretchToFill, true, 0f, White, 0f, 0f);
                for (int i = 0; i < Texts; i++)
                {
                    Rect line = Line(i);
                    text.normal.textColor = new Color(0f, 0f, 0f, 0.8f);
                    text.Draw(new Rect(line.x + 1f, line.y + 1f, line.width, line.height), "Iron 1,234", false, false, false, false);
                    text.normal.textColor = White;
                    text.Draw(line, "Iron 1,234", false, false, false, false);
                }
            }

            private void New()
            {
                pen.Begin(1f);
                for (int i = 0; i < Pictures; i++)
                    if (i % 4 == 0) pen.Draw(frame, Place(i), White);
                    else pen.Icon(icon, Place(i), new IconLook { Cut = 5f, IsInlaid = true, Wait = 0.4f }, White);
                for (int i = 0; i < Texts; i++) pen.Write(Line(i), "Iron 1,234", How, White);
                pen.End(Screen.width, Screen.height);
            }

            private void OnDestroy() => pen.Destroy();
        }

        [UnityTest]
        public IEnumerator What_a_full_screen_costs()
        {
            var stage = new GameObject("Stage").AddComponent<Stage>();
            string[] ways = { "nothing", "IMGUI", "the pen" };
            var bytes = new long[ways.Length];
            var ours = new double[ways.Length];
            using ProfilerRecorder made = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            using ProfilerRecorder draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            for (int way = 0; way < ways.Length; way++)
            {
                stage.Way = way;
                for (int i = 0; i < Warm; i++) yield return null;
                stage.Restart();
                double began = Time.realtimeSinceStartupAsDouble;
                long most = 0;
                bytes[way] = long.MaxValue;
                for (int i = 0; i < Frames; i++)
                {
                    yield return null;
                    // The least of all frames: the editor itself makes something now and then.
                    bytes[way] = Math.Min(bytes[way], made.LastValue);
                    most = Math.Max(most, draws.LastValue);
                }
                ours[way] = stage.Milliseconds / Frames;
                Debug.Log($"Relay pen: {ways[way]}: {ours[way]:F3} ms of the processor in OnGUI, {(Time.realtimeSinceStartupAsDouble - began) * 1000 / Frames:F3} ms from frame to frame, {bytes[way]} new bytes, {most} draw calls");
            }
            UnityEngine.Object.Destroy(stage.gameObject);
            yield return null;
            Assert.LessOrEqual(bytes[2], bytes[0], "the pen makes something new on a frame");
            Assert.Less(ours[2], ours[1], "the pen is not quicker than IMGUI, so the decision in SCREEN-IN-UNITY.md is wrong");
        }
    }
}
