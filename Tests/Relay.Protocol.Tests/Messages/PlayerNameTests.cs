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

        /// <summary>One would be a name of nothing, or a gap that makes two players look the same.</summary>
        [Theory]
        [InlineData('\u061C')]
        [InlineData('\u115F')]
        [InlineData('\u1160')]
        [InlineData('\u1680')]
        [InlineData('\u17B4')]
        [InlineData('\u180B')]
        [InlineData('\u180E')]
        [InlineData('\u2800')]
        [InlineData('\u3164')]
        [InlineData('\uFE0F')]
        [InlineData('\uFFA0')]
        public void Nothing_that_cannot_be_seen(char c)
        {
            Assert.Equal("", PlayerName.Clean(new string(c, 5)));
            Assert.Equal("Jo", PlayerName.Clean($"J{c}o"));
            foreach (string name in new[] { $"{c}", $"J{c}o", $"Jo{c}" })
            {
                Assert.False(PlayerName.IsFine(name));
                Assert.Equal(MessageRefusal.OutOfRange, MessageCodec.Encode(new JoinMessage(1, 2, 3, default, name), new byte[MessageCodec.MaxMessageBytes], out _));
            }
        }

        [Theory]
        [InlineData("\u0E17\u0E35\u0E48\u0E23\u0E31\u0E01", "\u0E17\u0E35\u0E48\u0E23\u0E31\u0E01")] // Thai, two on one letter
        [InlineData("\u0E17\u0E35\u0E48\u0E48\u0E48\u0E48", "\u0E17\u0E35\u0E48")] // a tower
        [InlineData("a\u20DD\u20DD\u20DDb\u20DDc", "a\u20DD\u20DDb\u20DDc")]
        [InlineData("\u0E48\u0E48", "")] // on nothing
        [InlineData("Jo \u0E48x", "Jo x")]
        [InlineData("\u0939\u093F\u0928\u094D\u0926\u0940", "\u0939\u093F\u0928\u094D\u0926\u0940")] // Hindi
        public void At_most_two_marks_on_a_letter(string wanted, string name)
        {
            Assert.Equal(name, PlayerName.Clean(wanted));
            Assert.True(PlayerName.IsFine(name));
            Assert.Equal(wanted == name, PlayerName.IsFine(wanted));
        }

        /// <summary>Everything that this .NET calls a mark is held to that, so the list has no hole. A newer .NET may know more: then add them to the list, and raise the protocol version.</summary>
        [Fact]
        public void The_list_of_marks_has_no_hole()
        {
            int known = 0;
            for (int c = 0x300; c < 0xFFF0; c++)
            {
                var kind = char.GetUnicodeCategory((char)c);
                if (kind != System.Globalization.UnicodeCategory.NonSpacingMark && kind != System.Globalization.UnicodeCategory.EnclosingMark
                    && kind != System.Globalization.UnicodeCategory.SpacingCombiningMark) continue;
                known++;
                Assert.Equal("", PlayerName.Clean($"{(char)c}"));
                Assert.True(PlayerName.Clean("a" + new string((char)c, 4)).Length <= 3, $"{c:X}");
            }
            Assert.True(known > 800, $"{known}");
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
            Assert.Equal((1, 2, 3, 4, 5, 6), ((int)HeroKind.Jinwoo, (int)HeroKind.Braum, (int)HeroKind.Kite, (int)HeroKind.Sable, (int)HeroKind.Vex, (int)HeroKind.Mira));
            Assert.Same(BraumKit.Hero, HeroKinds.DefOf(HeroKind.Braum, false));
            Assert.Null(HeroKinds.DefOf(0, false));
            Assert.Null(HeroKinds.DefOf((HeroKind)200, true));
            Assert.Null(HeroKinds.Named("nobody"));
        }
    }
}
