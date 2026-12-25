using System.Linq;
using NUnit.Framework;
using Relay.Game.TestKit;
using Relay.Protocol;
using Relay.Sim;
using UnityEngine;
using UnityStandIns;

namespace Relay.Game.Tests
{
    /// <summary>T-137: the strip on which an afterimage will strike. Red with a hard edge means an enemy's danger, and nothing else (ruling R134).</summary>
    public class StripViewTests : SmithStage
    {
        [TestCase(Team.Blue)]
        [TestCase(Team.Red)]
        public void Only_the_enemys_strip_is_red_with_a_hard_edge(Team team)
        {
            Join();
            var strip = new StripSnapshot(team, new Vec2(1_000, 1_000), new Vec2(5_000, 1_000), 1_500, 1_017);
            server.Strips = new[] { strip };
            Play(1_000, 1_010);
            bool isDanger = team == Team.Red;
            Assert.AreEqual(isDanger ? 2 : 0, All("Strip Edge").Length, "one along each side");
            Assert.AreEqual(isDanger ? 2 : 0, All("Strip End").Length, "and one round each end");
            DrawnShape[] filled = Strips("Strip").Concat(Strips("Disc")).ToArray();
            Assert.AreEqual(3, filled.Length);
            foreach (DrawnShape shape in filled)
            {
                Assert.AreEqual(isDanger, shape.Color.r > 0.9f && shape.Color.g < 0.4f && shape.Color.b < 0.4f);
                if (!isDanger) Assert.LessOrEqual(shape.Color.a, 0.25f, "our own are thin and pale");
            }
            DrawnShape body = Strips("Strip").Single();
            Assert.AreEqual(1.5f, Width(body), 0.001f);
            Assert.AreEqual(4f, Length(body), 0.001f);
            foreach (DrawnShape line in All("Strip Edge"))
            {
                Assert.Greater(line.Color.a, 0.9f);
                Assert.AreEqual(4f, Length(line), 0.001f);
                Assert.AreEqual(0.75f, Mathf.Abs(Begin(line).z - 1f) + Width(line) / 2f, 0.001f, "it ends where the strip ends");
            }
        }

        /// <summary>The same shape shows where somebody looks, and that is pale.</summary>
        private static DrawnShape[] Strips(string mesh) => All(mesh).Where(s => s.Color.g < 0.9f).ToArray();

        [Test]
        public void It_fills_up_until_it_strikes()
        {
            Join();
            server.Strips = new[] { new StripSnapshot(Team.Red, new Vec2(1_000, 1_000), new Vec2(5_000, 1_000), 1_500, 1_017) };
            Play(1_000, 1_002);
            float early = Strips("Strip").Single().Color.a;
            Play(1_004, 1_014);
            Assert.Greater(Strips("Strip").Single().Color.a, early + 0.1f);
            server.Strips = System.Array.Empty<StripSnapshot>();
            Play(1_018, 1_020);
            Assert.IsEmpty(All("Strip Edge"));
        }
    }
}
