using System.Text.RegularExpressions;
using System.Xml.Linq;
using Relay.Content;
using Relay.Sim;

namespace Relay.Tools.Tests
{
    public sealed class ReplayPageTests : IDisposable
    {
        private static readonly Lazy<MatchReplay> Sample = new(() => SampleMatch.Play(1));
        private static readonly Lazy<string> SamplePage = new(() => ReplayPage.Render(Sample.Value));

        private readonly string _folder = Directory.CreateTempSubdirectory("relay-page-").FullName;

        public void Dispose() => Directory.Delete(_folder, recursive: true);

        private string InFolder(string name) => Path.Combine(_folder, name);

        [Fact]
        public void Is_self_contained()
        {
            string replay = InFolder("match.replay"), file = InFolder("match.html");
            File.WriteAllBytes(replay, Sample.Value.ToBytes());
            Assert.Equal(0, Relay.Tools.Program.Main(new[] { "replay-page", replay, file }));
            Assert.Equal(new[] { file, replay }, Directory.GetFiles(_folder).Order(StringComparer.Ordinal));
            string page = File.ReadAllText(file);

            // The packed match is only base64, where any letters can meet by chance.
            page = Regex.Replace(page, "\"track\":\"[A-Za-z0-9+/=]+\"", "");

            // Nothing is fetched, and the page itself forbids it as well.
            Assert.DoesNotMatch(@"(?i)https?:|//[a-z]|<link|<img|<iframe|@import|url\((?!#)|\bsrc\s*=|\bfetch\s*\(|XMLHttpRequest|\bimport\b", page);
            Assert.All(Regex.Matches(page, @"href\s*=\s*['""]([^'""]*)").Select(m => m.Groups[1].Value), h => Assert.StartsWith("#", h));
            Assert.Contains("default-src 'none'", page);

            // A sandboxed frame has no storage and no pop-ups.
            Assert.DoesNotMatch(@"localStorage|sessionStorage|indexedDB|document\.cookie|\b(alert|confirm|prompt)\s*\(|window\.(parent|top)", page);
        }

        [Fact]
        public void Has_controls_and_cues()
        {
            string page = SamplePage.Value;

            // Controls: play and pause, one tick back and on, slider, speeds, both views.
            Assert.Matches("<button[^>]* id=\"play\"", page);
            Assert.Matches("<button[^>]* id=\"back\"[^>]*aria-label=\"One tick back\"", page);
            Assert.Matches("<button[^>]* id=\"next\"[^>]*aria-label=\"One tick forward\"", page);
            Assert.Matches($"<input[^>]* id=\"slider\"[^>]*type=\"range\"[^>]*min=\"0\"[^>]*max=\"{Sample.Value.FinalTick}\"[^>]*step=\"1\"", page);
            Assert.Equal(new[] { "0.5", "1", "2", "4" }, Regex.Matches(page, "data-speed=\"([^\"]+)\"").Select(m => m.Groups[1].Value));
            Assert.Equal(new[] { "map", "follow" }, Regex.Matches(page, "data-view=\"([^\"]+)\"").Select(m => m.Groups[1].Value));
            Assert.Contains("addEventListener('keydown'", page);
            Assert.Contains("min-height:44px", page);
            Assert.Contains("width=device-width", page);
            Assert.Matches("id=\"tick\"", page);
            Assert.Matches("id=\"clock\"", page);
            Assert.Matches("id=\"hits\"", page);

            static string Label(XElement item) => string.Concat(item.Nodes().OfType<XText>().Select(t => t.Value));

            // Cues: a team is a shape too, in the key as well as in each hero's row.
            var key = XElement.Parse(Regex.Match(page, "<ul class=\"key\".*?</ul>", RegexOptions.Singleline).Value);
            foreach (var (name, shape) in new[] { ("Blue hero", "circle"), ("Red hero", "polygon") })
                Assert.NotEmpty(key.Elements("li").Single(li => Label(li).StartsWith(name)).Descendants(shape));
            var rows = Regex.Matches(page, "<button[^>]*data-hero=\"(\\d)\".*?</button>", RegexOptions.Singleline).Select(m => m.Value).ToList();
            Assert.Equal(6, rows.Count);
            Assert.All(rows.Take(3), r => { Assert.Contains("Blue", r); Assert.Contains("<circle", r); Assert.DoesNotContain("<polygon", r); });
            Assert.All(rows.Skip(3), r => { Assert.Contains("Red", r); Assert.Contains("<polygon", r); Assert.DoesNotContain("<circle", r); });
            foreach (string cue in new[] { "Facing", "Winding up", "Hit", "Dead" })
                Assert.Contains(key.Elements("li"), li => Label(li).StartsWith(cue));

            Assert.Contains("prefers-reduced-motion", page);
            Assert.Contains("prefers-color-scheme:dark", page);

            // Honest about what it is not.
            Assert.Contains("placeholder", page, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("Walls and forest do not stop heroes yet", page);
        }

        [Fact]
        public void Positions_match_the_sim()
        {
            var read = new PageReader(SamplePage.Value);
            int last = Sample.Value.FinalTick;
            Assert.Equal(last, read.Ticks);

            var checkedTicks = new List<int>();
            var hits = new List<int[]>();
            var refusals = new List<int[]>();
            var player = new ReplayPlayer(Sample.Value);
            while (true)
            {
                int tick = player.World.Tick;
                checkedTicks.Add(tick);
                foreach (var hero in player.World.Heroes)
                {
                    var shown = read.Heroes[hero.Seat];
                    Assert.Equal(hero.Position, new Vec2(shown.X[tick], shown.Y[tick]));
                    Assert.Equal(hero.Hp, shown.Hp[tick]);
                    Assert.Equal((int)hero.Order, shown.Order[tick]);
                    Assert.Equal(hero.OrderTargetId, shown.OrderTarget[tick]);
                    Assert.Equal(hero.Windup?.TargetId ?? 0, shown.WindupTarget[tick]);
                    Assert.Equal(hero.Windup?.StartTick ?? 0, shown.WindupStart[tick]);
                    double angle = shown.FacingTenths[tick] * Math.PI / 1800;
                    Assert.Equal(hero.Facing.X / 1e6, Math.Cos(angle), 0.001);
                    Assert.Equal(hero.Facing.Y / 1e6, Math.Sin(angle), 0.001);
                }
                if (player.IsAtEnd) break;
                var data = player.Step();
                foreach (var e in data.Events)
                {
                    if (e.Kind != SimEventKind.Damage && e.Kind != SimEventKind.Miss) continue;
                    hits.Add(new[] { tick + 1, e.SourceId, e.TargetId, e.Kind == SimEventKind.Miss ? -1 : e.Amount, e.Flags == SimEventFlags.Lethal ? 1 : 0 });
                }
                foreach (var r in data.Rejections) refusals.Add(new[] { tick + 1, r.Seat, (int)r.Reason });
            }
            Assert.Contains(0, checkedTicks);
            Assert.Contains(last / 2, checkedTicks);
            Assert.Contains(last, checkedTicks);
            Assert.Equal(hits, read.List("hits"));
            Assert.Equal(refusals, read.List("refusals"));

            // The match has something in it to compare.
            Assert.Contains(hits, h => h[4] == 1);
            Assert.All(read.Heroes, h => Assert.NotEqual(h.X[0], h.X[last / 2]));
        }

        [Fact]
        public void A_long_match_stays_small()
        {
            // 15 minutes in which nobody ever stands still, dies or walks a straight line for long.
            const int ticks = 15 * 60 * Simulation.TicksPerSecond;
            var random = new RandomStream(3, "long-match");
            var recorder = new ReplayRecorder(new Simulation(3, Enumerable.Repeat(HeroDef.Jinwoo, 6).ToArray()), RulesVersion.Current);
            var sequence = new int[6];
            for (int tick = 0; tick < ticks; tick++)
            {
                var arrived = new List<StampedCommand>();
                for (int seat = 0; seat < 6; seat++)
                {
                    if (random.Next(20) != 0) continue;
                    arrived.Add(new StampedCommand(tick, new Command(seat, ++sequence[seat], tick, Verb.Move, 0, random.Next(144_001) - 72_000, random.Next(80_001) - 40_000)));
                }
                recorder.Step(arrived);
            }

            var replay = recorder.ToReplay();
            string page = ReplayPage.Render(replay);
            Assert.InRange(page.Length, 1, 3_000_000);
            Assert.Equal(ticks, new PageReader(page).Ticks);
        }

        [Fact]
        public void The_ground_is_the_one_heroes_walk_on()
        {
            // The page draws strips and discs, the game has a grid of cells. A cell is ground exactly when its middle is on
            // a strip or disc and not on a wall, a core or a gate.
            var match = new PageReader(SamplePage.Value).Match;
            int[][] Lists(string name) => match.GetProperty("map").GetProperty(name).EnumerateArray().Select(e => e.EnumerateArray().Select(n => n.GetInt32()).ToArray()).ToArray();
            int[][] strips = Lists("strips"), discs = Lists("discs"), walls = Lists("walls"), solid = Lists("structures");
            bool[] ground = CrossroadsMap.Ground(FallenGates.None);
            for (int cell = 0; cell < ground.Length; cell++)
            {
                double x = CrossroadsMap.GridOrigin.X + 125 + cell % CrossroadsMap.GridWidth * 250, y = CrossroadsMap.GridOrigin.Y + 125 + cell / CrossroadsMap.GridWidth * 250;
                bool open = (discs.Any(d => Far(x, y, d[0], d[1], d[0], d[1]) <= d[2]) || strips.Any(s => OnStrip(s, x, y)))
                    && !walls.Any(w => x >= w[0] && x <= w[2] && y >= w[1] && y <= w[3])
                    && !solid.Any(s => Far(x, y, s[1], s[2], s[1], s[2]) <= s[3]);
                Assert.True(open == ground[cell], $"({x}, {y}) is drawn as {(open ? "ground" : "blocked")}");
            }

            // Width, then the points of the centre line.
            static bool OnStrip(int[] s, double x, double y)
            {
                for (int i = 1; i + 3 < s.Length; i += 2)
                    if (Far(x, y, s[i], s[i + 1], s[i + 2], s[i + 3]) <= s[0] / 2.0) return true;
                return false;
            }

            static double Far(double x, double y, double ax, double ay, double bx, double by)
            {
                double dx = bx - ax, dy = by - ay, length = dx * dx + dy * dy;
                double t = length == 0 ? 0 : Math.Clamp(((x - ax) * dx + (y - ay) * dy) / length, 0, 1);
                return Math.Sqrt(Math.Pow(x - ax - t * dx, 2) + Math.Pow(y - ay - t * dy, 2));
            }
        }

        [Fact]
        public void A_replay_that_does_not_verify_gives_no_page()
        {
            var good = Sample.Value;
            var checksums = good.Checksums.ToArray();
            checksums[1]++;
            var wrong = new MatchReplay(good.RulesVersion, good.Seed, good.HeroDefs, good.FinalTick, good.Commands, checksums);
            var old = new MatchReplay("relay-0.1", good.Seed, good.HeroDefs, good.FinalTick, good.Commands, good.Checksums);
            File.WriteAllBytes(InFolder("wrong"), wrong.ToBytes());
            File.WriteAllBytes(InFolder("old"), old.ToBytes());
            File.WriteAllBytes(InFolder("noise"), new byte[] { 1, 2, 3 });
            string page = InFolder("page.html");

            Assert.Equal(1, new ReplayPageCommand().Run(new[] { InFolder("wrong"), page }));
            foreach (string bad in new[] { "old", "noise", "missing" })
                Assert.Equal(2, new ReplayPageCommand().Run(new[] { InFolder(bad), page }));
            Assert.False(File.Exists(page));
            Assert.Equal(2, new ReplayPageCommand().Run(new[] { InFolder("wrong") }));
        }

        [Fact]
        public void An_empty_match_has_a_page()
        {
            var recorder = new ReplayRecorder(new Simulation(1, Enumerable.Repeat(HeroDef.Jinwoo, 6).ToArray()), RulesVersion.Current);
            var read = new PageReader(ReplayPage.Render(recorder.ToReplay()));
            Assert.Equal(0, read.Ticks);
            Assert.Equal(-68_000, read.Heroes[0].X[0]);
        }

        [Fact]
        public void The_sample_is_a_real_replay()
        {
            string file = InFolder("sample.replay");
            Assert.Equal(0, Relay.Tools.Program.Main(new[] { "replay-sample", file }));
            Assert.Equal(0, Relay.Tools.Program.Main(new[] { "replay-verify", file }));
            Assert.Equal(Sample.Value.ToBytes(), File.ReadAllBytes(file)); // the same every time
            Assert.Equal(2, Relay.Tools.Program.Main(new[] { "replay-sample" }));
        }
    }
}
