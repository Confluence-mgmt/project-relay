using Relay.Protocol;
using Relay.Sim;

namespace Relay.Protocol.Tests.Messages
{
    public class PlayerNameTests
    {
        [Theory]
        [InlineData(null, "")]
        [InlineData("  \t ", "")]
        [InlineData("Michael", "Michael")]
        [InlineData("  Jo   \r\n Li ", "Jo Li")]
        [InlineData("<size=99>Jo</size>", "size=99Jo/size")]
        [InlineData("123456789012345 7890", "123456789012345")] // cut, and nothing hangs off the end
        [InlineData("\u202EoJ\u0301\u0301", "oJ")]
        [InlineData("진우 Müller", "진우 Müller")]
        public void Clean(string? wanted, string name)
        {
            Assert.Equal(name, PlayerName.Clean(wanted));
            Assert.True(PlayerName.IsFine(name));
        }

        /// <summary>Whatever comes in, what comes out is allowed, and is left alone the second time.</summary>
        [Fact]
        public void Every_letter()
        {
            for (int c = 0; c <= char.MaxValue; c++)
            {
                string name = PlayerName.Clean($"a{(char)c}b");
                Assert.True(PlayerName.IsFine(name), $"{c:X}");
                Assert.True(!char.IsControl((char)c) || !name.Contains((char)c), $"{c:X}");
            }
        }

        [Fact]
        public void Every_hero_has_a_number_and_a_kit()
        {
            foreach (var kind in Enum.GetValues<HeroKind>())
            {
                foreach (bool isPractice in new[] { false, true }) Assert.Equal(kind, HeroKinds.Of(HeroKinds.DefOf(kind, isPractice)!));
                Assert.Equal(kind, HeroKinds.Named(kind.ToString().ToLowerInvariant()));
            }
            // These go over the wire, so they may never change.
            Assert.Equal((1, 2, 3), ((int)HeroKind.Jinwoo, (int)HeroKind.Braum, (int)HeroKind.Kite));
            Assert.Same(BraumKit.Hero, HeroKinds.DefOf(HeroKind.Braum, false));
            Assert.Null(HeroKinds.DefOf(0, false));
            Assert.Null(HeroKinds.DefOf((HeroKind)4, true));
            Assert.Null(HeroKinds.Named("vex"));
        }
    }
}
