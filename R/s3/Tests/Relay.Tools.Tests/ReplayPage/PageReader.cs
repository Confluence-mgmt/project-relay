using System.Text.Json;
using System.Text.RegularExpressions;

namespace Relay.Tools.Tests
{
    /// <summary>
    /// Reads the match back out of a finished page. Written on its own, without the code that wrote it,
    /// so a mistake in the writer cannot hide.
    /// </summary>
    internal sealed class PageReader
    {
        public PageReader(string page)
        {
            string json = Regex.Match(page, "<script type=\"application/json\" id=\"match\">(.*?)</script>", RegexOptions.Singleline).Groups[1].Value;
            Match = JsonDocument.Parse(json).RootElement;
            Ticks = Match.GetProperty("ticks").GetInt32();
            byte[] bytes = Convert.FromBase64String(Match.GetProperty("track").GetString()!);
            int at = 0;
            Heroes = new Track[6];
            for (int hero = 0; hero < 6; hero++)
            {
                int[] Column(int sums)
                {
                    var values = new int[Ticks + 1];
                    for (int i = 0; i < values.Length;)
                    {
                        int value = Varint();
                        if (value == 0) i += Varint();
                        else values[i++] = value % 2 == 0 ? value / 2 : -(value / 2) - 1;
                    }
                    for (; sums > 0; sums--)
                        for (int i = 1; i < values.Length; i++) values[i] += values[i - 1];
                    return values;
                }
                Heroes[hero] = new Track(Column(2), Column(2), Column(1), Column(1), Column(1), Column(1), Column(1), Column(1),
                    Column(1), Column(1), Column(1), Column(1), Column(1));
            }
            Assert.Equal(bytes.Length, at);

            int Varint()
            {
                int value = 0, shift = 0;
                while (true)
                {
                    byte b = bytes[at++];
                    value += (b & 127) << shift;
                    if (b < 128) return value;
                    shift += 7;
                }
            }
        }

        public JsonElement Match { get; }
        public int Ticks { get; }

        /// <summary>By seat. Each list has one value for every tick from 0 to the last.</summary>
        public Track[] Heroes { get; }

        public int[][] List(string name) =>
            Match.GetProperty(name).EnumerateArray().Select(e => e.EnumerateArray().Select(n => n.GetInt32()).ToArray()).ToArray();

        internal sealed record Track(int[] X, int[] Y, int[] FacingTenths, int[] Hp, int[] Order, int[] OrderTarget, int[] WindupTarget, int[] WindupStart,
            int[] Cast, int[] CastStart, int[] Guard, int[] Shield, int[] Bonus);
    }
}
