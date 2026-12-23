using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Relay.Game.TestKit;
using Relay.Protocol;
using Relay.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityStandIns;

namespace Relay.Game.Tests
{
    /// <summary>T-121: the walls that heroes raise.</summary>
    public class RampartViewTests : SmithStage
    {
        /// <summary>First the seam, then the wall, both exactly where it stops bodies. Whom it hurts sees how far, and the shapes tell the teams apart.</summary>
        [TestCase(Team.Blue)]
        [TestCase(Team.Red)]
        public void Seam_then_wall(Team team)
        {
            Join();
            WallDef def = BraumKit.Hero.R.Wall.Value;
            const int rise = 1_000;
            var wall = new RampartSnapshot(team, new Vec2(4_000, 1_000), FakeServer.Way(new Vec2(1, 1)), def.LengthMm, def.WidthMm, rise, rise + def.Ticks);
            server.Ramparts = new[] { wall };
            float before = 0f;
            Play(rise - def.RiseTick + 1, rise - 1, tick =>
            {
                if (All("Seam").Length == 0) return;
                Assert.IsEmpty(All("Rampart"));
                DrawnShape line = All("Seam")[1];
                Assert.GreaterOrEqual(Length(line), before);
                before = Length(line);
            });
            Assert.AreEqual(5f, Length(All("Seam")[0]), 0.001f);
            Assert.AreEqual(0.5f, Width(All("Seam")[0]), 0.001f);
            Assert.Greater(before, 3f);
            Vector3 middle = (Begin(All("Seam")[0]) + End(All("Seam")[0])) * 0.5f, way = End(All("Seam")[0]) - Begin(All("Seam")[0]);
            Assert.Less((middle - new Vector3(4f, middle.y, 1f)).magnitude, 0.001f);
            Assert.AreEqual(0f, way.x + way.z, 0.001f, "it lies across the aim");
            Assert.AreEqual(team == Team.Red ? 1 : 0, All("Seam Danger").Length);
            if (team == Team.Red)
            {
                Assert.AreEqual(2f, Width(All("Seam Danger")[0]), 0.001f, "a metre to each side of its middle line");
                Assert.AreEqual(7f, Length(All("Seam Danger")[0]), 0.001f, "and a metre beyond each end");
                Assert.AreEqual(2, All("Seam Edge").Length);
            }

            server.Show(rise + 8, six);
            for (int i = 0; i < 20; i++) Engine.Frame();
            Assert.IsEmpty(All("Seam"));
            DrawnShape stone = All("Rampart").Single();
            Vector3 left = stone.Place.MultiplyPoint3x4(new Vector3(-0.5f, 0f, 0f)), right = stone.Place.MultiplyPoint3x4(new Vector3(0.5f, 0f, 0f)), top = stone.Place.MultiplyPoint3x4(new Vector3(0f, 1f, 0f));
            Assert.AreEqual(5f, (right - left).magnitude, 0.001f);
            Assert.AreEqual(1.5f, top.y, 0.01f);
            Assert.AreEqual(0f, (right - left).x + (right - left).z, 0.001f);
            Assert.AreEqual(team == Team.Blue ? 2 : 0, All("Blue Post").Length);
            Assert.AreEqual(team == Team.Red ? 2 : 0, All("Red Post").Length);
            float Light() => (All("Rampart Time").Single().Place.MultiplyPoint3x4(new Vector3(0.5f, 0f, 0f)) - All("Rampart Time").Single().Place.MultiplyPoint3x4(new Vector3(-0.5f, 0f, 0f))).magnitude;
            float early = Light();
            Play(rise + 60, rise + 68);
            Assert.Less(Light(), early * 0.5f, "its time runs out");
            Assert.Greater(All("Rampart").Single().Place.MultiplyPoint3x4(new Vector3(0f, 1f, 0f)).y, 0.85f, "it stops everybody to the end, so it never looks low");
            // Its time is over, and the snapshots that would say so are lost.
            Play(rise + 70, rise + 74);
            for (int i = 0; i < 20; i++) Engine.Frame();
            Assert.IsEmpty(All("Rampart"));
        }

        /// <summary>Its owner dies: the snapshots have it no more.</summary>
        [Test]
        public void Gone_with_its_owner()
        {
            Join();
            server.Ramparts = new[] { new RampartSnapshot(Team.Red, default, FakeServer.Way(new Vec2(1, 0)), 5_000, 500, 1_000, 1_075) };
            Play(1_002, 1_006);
            Assert.AreEqual(1, All("Rampart").Length);
            server.Ramparts = Array.Empty<RampartSnapshot>();
            Play(1_008, 1_010);
            Assert.IsEmpty(All("Rampart"));
        }
    }
}
