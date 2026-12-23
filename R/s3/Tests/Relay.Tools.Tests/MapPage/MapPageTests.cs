using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Relay.Tools.Tests
{
    public class MapPageTests
    {
        [Fact]
        public void Is_self_contained()
        {
            string file = Path.Combine(Path.GetTempPath(), $"relay-map-{Guid.NewGuid():N}.html");
            try
            {
                Assert.Equal(0, Relay.Tools.Program.Main(new[] { "map-page", file }));
                string page = File.ReadAllText(file);

                // Nothing is fetched: no address, no script, no outside file. A link inside the page starts with '#'.
                Assert.DoesNotMatch(@"(?i)https?:|//[a-z]|<script|<link|<img|<iframe|@import|url\((?!#)|\bsrc\s*=", page);
                Assert.All(Regex.Matches(page, @"href\s*=\s*['""]([^'""]*)").Select(m => m.Groups[1].Value), h => Assert.StartsWith("#", h));
                Assert.Contains("width=device-width", page);
                Assert.InRange(page.Length, 1, 500_000);

                // Every drawing is complete, and the close-up names each thing on the map and carries a one-metre scale.
                var drawings = Regex.Matches(page, "<svg.*?</svg>", RegexOptions.Singleline).Select(m => XElement.Parse(m.Value)).ToList();
                Assert.Equal(2, drawings.Count);
                string names = string.Join("\n", drawings[1].Descendants("text").Select(t => t.Value));
                foreach (string name in new[] { "Core", "Fountain", "Upper road", "Lower road", "Upper gate", "Lower gate", "Camp 1", "Camp 2", "Camp 3", "Pit", "Brush", "Sight wall" })
                    Assert.Contains(name, names);
                Assert.All(drawings, d => Assert.Contains(d.Descendants("text"), t => t.Value.Contains("1 m")));
                Assert.Contains("placeholder", page, StringComparison.OrdinalIgnoreCase);
            }
            finally
            {
                File.Delete(file);
            }
        }

        [Fact]
        public void Needs_a_file_name() => Assert.Equal(2, Relay.Tools.Program.Main(new[] { "map-page" }));
    }
}
