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
                    hits.Add(new[] { tick + 1, e.SourceId, e.TargetId, e.Amount, e.Flags == SimEventFlags.Lethal ? 1 : 0, (int)e.Kind });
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

        /// <summary>
        /// A fight of two against two bots with every button, blocks, dragons and an execute. The page has all of it, exactly as the match had it,
        /// and says and draws it.
        /// </summary>
        [Fact]
        public void Shows_abilities()
        {
            // The first fight from this seed on that has all three. Other rules make another fight out of the same seed.
            MatchReplay? replay = null;
            for (ulong seed = 15; replay == null; seed++)
            {
                Assert.True(seed < 45, "None of 30 fights has a cast, a block and an execute.");
                var duel = new BotMatch(new Relay.Server.MatchSettings { Seed = seed, StartPlayers = 4, PracticeKit = true }, seed, DevNet.LinkConditions.Perfect, 0, 3, 1, 4);
                duel.Play();
                var played = duel.Host.ToReplay();
                var seen = new HashSet<SimEventKind>();
                bool flew = false; // a dragon from so near that it lands at once cannot be looked at
                for (var look = new ReplayPlayer(played, MatchMaps.Crossroads); !look.IsAtEnd; flew |= look.World.Projectiles.Length > 0)
                    seen.UnionWith(look.Step().Events.Select(e => e.Kind));
                if (flew && seen.IsSupersetOf(new[] { SimEventKind.CastStarted, SimEventKind.Blocked, SimEventKind.Executed })) replay = played;
            }
            string page = ReplayPage.Render(replay);
            var read = new PageReader(page);

            // The packed page against the match, tick by tick.
            var kinds = new HashSet<SimEventKind>();
            var happened = new List<int[]>();
            var player = new ReplayPlayer(replay, MatchMaps.Crossroads);
            int[][] shots = read.List("shots");
            int flying = 0, fired = 0;
            while (true)
            {
                int tick = player.World.Tick;
                foreach (var hero in player.World.Heroes)
                {
                    var shown = read.Heroes[hero.Seat];
                    Assert.Equal(hero.Cast is ActiveCast cast ? (int)cast.Slot + 1 : 0, shown.Cast[tick]);
                    Assert.Equal(hero.Cast?.StartTick ?? 0, shown.CastStart[tick]);
                    Assert.Equal(hero.Guard.HasValue, shown.Guard[tick] > 0);
                    if (hero.Guard is GuardWindow guard)
                        // Same direction: the product is a million. The low limit checks the angle. Rounding both to whole millimetres can lift it by about 1,300.
                        Assert.InRange(Vec2.Dot(guard.Facing.Offset(1000), At((shown.Guard[tick] - 1) / 10.0, 1000)), 999_000, 1_002_000);
                    Assert.Equal(hero.Shields.Sum(s => s.Amount), shown.Shield[tick]);
                    Assert.Equal(hero.DamageBuff?.BonusBp ?? 0, shown.Bonus[tick]);
                }
                // First tick, owner, width, place, end tick, place. In between it flies straight.
                var inAir = shots.Where(s => s[0] <= tick && tick < s[5]).ToList();
                Assert.Equal(player.World.Projectiles.Length, inAir.Count);
                foreach (var shot in player.World.Projectiles)
                {
                    flying++;
                    var s = inAir.Single(i => i[1] == shot.OwnerId);
                    double part = (double)(tick - s[0]) / (s[5] - s[0]);
                    Assert.Equal(shot.Shot.WidthMm, s[2]);
                    Assert.Equal(shot.PositionAt(tick).X, s[3] + part * (s[6] - s[3]), 1.5);
                    Assert.Equal(shot.PositionAt(tick).Y, s[4] + part * (s[7] - s[4]), 1.5);
                }
                if (player.IsAtEnd) break;
                foreach (var e in player.Step().Events)
                {
                    if (e.Kind == SimEventKind.CastReleased && e.Amount == (int)AbilitySlot.R) fired++;
                    if (e.Kind is SimEventKind.AttackStarted or SimEventKind.AttackCancelled or SimEventKind.CastReleased) continue;
                    kinds.Add(e.Kind);
                    happened.Add(new[] { tick + 1, e.SourceId, e.TargetId, e.Amount, e.Flags == SimEventFlags.Lethal ? 1 : 0, (int)e.Kind });
                }
            }
            Assert.Equal(happened, read.List("hits"));
            Assert.Equal(fired, shots.Length);
            Assert.True(flying > 0);
            Assert.Superset(new HashSet<SimEventKind> { SimEventKind.CastStarted, SimEventKind.Blocked, SimEventKind.Executed }, kinds);

            // What the page's own script says and draws.
            var said = PageInNode.Run(page, AbilityProbe, _folder);
            string[] Of(string name) => said.GetProperty(name).EnumerateArray().Select(t => t.GetString()!).ToArray();
            string[] list = Of("list"), doing = Of("doing"), labels = Of("labels");
            static string Name(int id) => (id <= 3 ? "Blue " : "Red ") + id;
            var expected = happened.Select(h => (Who: Name(h[1]), Whom: h[2] == 0 ? "" : Name(h[2]), Amount: h[3], IsLethal: h[4] == 1, Kind: (SimEventKind)h[5])).Select(h => h.Kind switch
            {
                SimEventKind.CastStarted => $"{h.Who} used {(AbilitySlot)h.Amount}",
                SimEventKind.CastCancelled => $"{h.Who}'s {(AbilitySlot)h.Amount} {((AbilitySlot)h.Amount == AbilitySlot.W ? "ended early" : "was stopped")}",
                SimEventKind.Blocked => $"{h.Whom} blocked {h.Who}, {h.Amount} damage",
                SimEventKind.Executed => $"{h.Who} finished off {h.Whom}, −{h.Amount} HP",
                SimEventKind.Damage => $"{h.Who} {(h.IsLethal ? "killed" : "hit")} {h.Whom}, −{h.Amount} HP",
                _ => $"{h.Who} missed {h.Whom}",
            });
            Assert.Equal(expected.Distinct().Order(StringComparer.Ordinal), list.Where(l => l != "None so far").Order(StringComparer.Ordinal));
            foreach (string button in new[] { "Q", "W", "E", "R" })
            {
                Assert.Contains(list, l => l.EndsWith($" used {button}"));
                Assert.Contains(button, labels);
            }
            Assert.Contains("blocked", labels);
            Assert.Contains(labels, l => l.StartsWith("finished "));
            Assert.Contains(labels, l => l.StartsWith('+') && l.EndsWith('%'));
            foreach (string what in new[] { "Using Q", "Using E", "Using R", "Guarding" }) Assert.Contains(doing, d => d.StartsWith(what));
            Assert.True(said.GetProperty("dragons").GetInt32() > 0, "no dragon was drawn where it flies");
            Assert.Equal("1200 HP +250", said.GetProperty("shieldText").GetString());
            Assert.Equal(1, said.GetProperty("shieldBoxes").GetInt32());

            // Every kind in words, also those no hero can do yet.
            Assert.Equal(new[]
            {
                "Red 5's Q was stopped", "Blue 2 got a shield of 70", "Blue 2's shield took 60 from Red 5",
                "Red 5 slowed Blue 2", "Red 5 rooted Blue 2", "Red 5 stunned Blue 2", "Red 5 missed Blue 2",
            }, Of("others"));

            // Long numbers at the edges of the picture are whole.
            Assert.Empty(Of("cut"));
            Assert.InRange(said.GetProperty("numbers").GetInt32(), 100, int.MaxValue);

            // The key explains it, and the page no longer says that there are no abilities.
            foreach (string cue in new[] { "Using Q, W, E or R", "Guarding", "Dragon Kick", "Shield" })
                Assert.Matches($"<li><svg.*</svg>{cue}", page);
            Assert.DoesNotContain("No abilities", page);

            static Vec2 At(double degrees, int length) => new((int)Math.Round(length * Math.Cos(degrees * Math.PI / 180)), (int)Math.Round(length * Math.Sin(degrees * Math.PI / 180)));
        }

        /// <summary>A match from the server, on Crossroads. The page has heroes who walk around walls, and draws those walls and the brush.</summary>
        [Fact]
        public void Shows_the_map()
        {
            var duel = new BotMatch(new Relay.Server.MatchSettings { Seed = 3, PracticeKit = true }, 3, DevNet.LinkConditions.Perfect, 0, 3);
            duel.Play();
            var replay = duel.Host.ToReplay();
            string saved = InFolder("map.replay"), file = InFolder("map.html");
            File.WriteAllBytes(saved, replay.ToBytes());
            Assert.Equal(0, new ReplayPageCommand().Run(new[] { saved, file }));
            string page = File.ReadAllText(file);

            // The walk in the page is the one on the map.
            var read = new PageReader(page);
            var player = new ReplayPlayer(replay, MatchMaps.Crossroads);
            while (true)
            {
                Assert.All(player.World.Heroes, h => Assert.Equal(h.Position, new Vec2(read.Heroes[h.Seat].X[player.World.Tick], read.Heroes[h.Seat].Y[player.World.Tick])));
                if (player.IsAtEnd) break;
                player.Step();
            }
            // Blue starts right behind its core and has to go around it.
            Assert.All(Enumerable.Range(0, read.Ticks + 1), t => Assert.False(CrossroadsMap.Cores[0].Contains(new Vec2(read.Heroes[0].X[t], read.Heroes[0].Y[t]))));

            // What the page's own script draws: each wall and each brush at its place, in its own colour.
            var shown = PageInNode.Run(page, MapProbe, _folder);
            int[][] Boxes(string name) => shown.GetProperty(name).EnumerateArray().Select(b => b.EnumerateArray().Select(n => n.GetInt32()).ToArray()).ToArray();
            int[][] Corners(IEnumerable<MapRect> rects) => rects.Select(r => new[] { r.SouthWest.X, r.SouthWest.Y, r.NorthEast.X, r.NorthEast.Y }).ToArray();
            Assert.Equal(Corners(CrossroadsMap.SightWalls), Boxes("walls"));
            Assert.Equal(Corners(CrossroadsMap.Brush), Boxes("brush"));

            // Only a match without a map says that nothing stops heroes.
            Assert.DoesNotContain("do not stop heroes", page);
            Assert.DoesNotContain("%WALLS%", page);

            // A map this build does not know gives a message and no page.
            File.Delete(file);
            File.WriteAllBytes(saved, new MatchReplay(replay.RulesVersion, replay.Seed, replay.HeroDefs, replay.FinalTick, replay.Commands, replay.Checksums, "atlantis").ToBytes());
            var errors = new StringWriter();
            Assert.Equal(2, new ReplayPageCommand(errors).Run(new[] { saved, file }));
            Assert.Contains("atlantis", errors.ToString());
            Assert.False(File.Exists(file));
        }

        // Every box filled while the whole map is drawn, by its colour and back in millimetres.
        private const string MapProbe = """
const found = { '--wall': [], '--brush': [] }, mm = n => Math.round(n / 10) * 10;
let cam;
const mapAlone = drawMap, fill = pen.fillRect;
drawMap = c => { cam = c; mapAlone(c); cam = null; };
pen.fillRect = (x, y, w, h) => {
  if (cam && found[pen.fillStyle]) found[pen.fillStyle].push([x, y + h, x + w, y].map((v, i) => mm(i % 2 ? (cam.y(0) - v) / cam.scale : (v - cam.x(0)) / cam.scale)));
  fill(x, y, w, h);
};
look('map', 0);
found['--wall'].length = found['--brush'].length = 0;
draw();
({ walls: found['--wall'], brush: found['--brush'] });
""";

        private const string AbilityProbe = """
const seen = { list: new Set(), doing: new Set(), labels: new Set() }, answer = { dragons: 0, numbers: 0 }, cut = new Set();
let camNow;
const drawAll = drawHeroes;
drawHeroes = (cam, spots) => { camNow = cam; drawAll(cam, spots); };
const lines = () => byId('hits').children.map(li => li.children[1]).filter(Boolean);
const texts = () => drawn.filter(d => d.kind === 'text').map(d => d.text);

look('follow', 0);
for (let tick = 0; tick <= last; tick++) {
  drawn.length = 0;
  go(tick);
  lines().forEach(l => seen.list.add(l));
  texts().forEach(t => seen.labels.add(t));
  rows.forEach(row => seen.doing.add(row.querySelector('.doing').textContent));
  for (const [first, , width, x0, y0, end, x1, y1] of match.shots) {
    if (tick < first || tick >= end) continue;
    const part = (tick - first) / (end - first), x = camNow.x(x0 + part * (x1 - x0)), y = camNow.y(y0 + part * (y1 - y0)), r = width / 2 * camNow.scale;
    const near = (a, b) => Math.abs(a - b) < 1;
    if (drawn.some(d => d.kind === 'fill' && near(d.box[0], x - r) && near(d.box[2], x + r) && near(d.box[1], y - r) && near(d.box[3], y + r))) answer.dragons++;
  }
}

// A shield is one more piece of the HP bar.
go(0);
drawn.length = 0; draw();
const plain = drawn.filter(d => d.kind === 'box').length;
heroes[0].shield[0] = 250;
drawn.length = 0; show();
answer.shieldBoxes = drawn.filter(d => d.kind === 'box').length - plain;
answer.shieldText = rows[0].querySelector('.hp').textContent;
heroes[0].shield[0] = 0;

match.hits.splice(0, match.hits.length, [0, 5, 0, 0, 0, 7], [0, 2, 2, 70, 0, 9], [0, 5, 2, 60, 0, 10], [0, 5, 2, 1, 0, 11], [0, 5, 2, 2, 0, 11], [0, 5, 2, 3, 0, 11], [0, 5, 2, 0, 0, 4]);
go(1); go(0);
answer.others = lines().reverse();

// Everyone in turn at each edge, hit as hard as a page allows, three times on one tick.
for (const [w, h] of [[296, 222], [366, 274.5], [876, 492.75]]) {
  size.width = w; size.height = h; fit();
  for (const seat of [0, 5]) for (const x of [-72000, 0, 72000]) for (const y of [-40000, 0, 40000]) for (const at of ['map', 'follow']) {
    heroes.forEach(hero => { hero.x[0] = 0; hero.y[0] = 0; });
    heroes[seat].x[0] = x; heroes[seat].y[0] = y;
    match.hits.splice(0, match.hits.length, ...[3, 12, 8].map(kind => [0, 6 - seat, seat + 1, 1000000, 0, kind]));
    drawn.length = 0; look(at, seat);
    const numbers = drawn.filter(d => d.kind === 'text' && /1000000|blocked/.test(d.text));
    answer.numbers += numbers.length;
    // Each is written twice, edge and letter. Three lines, none on top of another.
    if (new Set(numbers.map(d => Math.round(d.box[1]))).size !== 3) cut.add([w, at, x, y, 'lines on one another'].join(' '));
    for (const d of numbers) {
      const should = 14 * d.text.length * 0.6;
      if (d.box[0] < 0 || d.box[2] > w || d.box[1] < 0 || d.box[3] > h || d.box[2] - d.box[0] < should - 0.01) cut.add([w, at, x, y, d.text].join(' '));
    }
  }
}
({ ...answer, list: [...seen.list], doing: [...seen.doing], labels: [...seen.labels], cut: [...cut] });
""";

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

        [Fact]
        public void Bad_input_gives_a_message()
        {
            var good = HeroDef.Jinwoo;
            string page = InFolder("page.html"), replay = InFolder("impossible");
            var impossible = new (string Word, HeroDef Def)[]
            {
                ("HP", new HeroDef(int.MaxValue, good.SpeedMmPerSec, good.RadiusMm, good.Basic)),
                ("HP", new HeroDef(1_100_000_000, good.SpeedMmPerSec, good.RadiusMm, good.Basic)),
                ("speed", new HeroDef(good.MaxHp, int.MaxValue, good.RadiusMm, good.Basic)),
                ("radius", new HeroDef(good.MaxHp, good.SpeedMmPerSec, 1_000_000, good.Basic)),
                ("damage", new HeroDef(good.MaxHp, good.SpeedMmPerSec, good.RadiusMm, new BasicAttackDef(int.MaxValue, 2000, 30, 6, 0))),
                ("range", new HeroDef(good.MaxHp, good.SpeedMmPerSec, good.RadiusMm, new BasicAttackDef(100, int.MaxValue, 30, 6, 0))),
                ("period", new HeroDef(good.MaxHp, good.SpeedMmPerSec, good.RadiusMm, new BasicAttackDef(100, 2000, int.MaxValue, int.MaxValue - 1, 0))),
                ("projectile", new HeroDef(good.MaxHp, good.SpeedMmPerSec, good.RadiusMm, new BasicAttackDef(100, 2000, 30, 6, int.MaxValue))),
                ("Q strike damage", With(q: new AbilityDef(1, 9, strikes: new StrikeDef(1, 1, 0, int.MaxValue, 1, 40)))),
                ("Q strike range", With(q: new AbilityDef(1, 9, strikes: new StrikeDef(1, 1, 0, 1, int.MaxValue, 40)))),
                ("Q finisher range", With(q: new AbilityDef(1, 9, strikes: new StrikeDef(1, 1, 0, 1, 1, 40), finisher: new StrikeDef(2, 1, 0, 1, int.MaxValue, 40)))),
                ("W bonus", With(w: new AbilityDef(1, 0, guard: new GuardDef(1, 60, 1, 1, int.MaxValue, 1)))),
                ("E dash", With(e: new AbilityDef(1, 9, dash: new DashDef(0, 1, int.MaxValue)))),
                ("R shot width", With(r: new AbilityDef(1, 9, shot: new ShotDef(1, 1, int.MaxValue, 1, 1, false, 0)))),
                ("R shot range", With(r: new AbilityDef(1, 9, shot: new ShotDef(1, 1, 1, int.MaxValue, 1, false, 0)))),
                ("R shot speed", With(r: new AbilityDef(1, 9, shot: new ShotDef(1, 1, 1, 1, int.MaxValue, false, 0)))),
                ("R lock", With(r: new AbilityDef(1, int.MaxValue, dash: new DashDef(0, 1, 1)))),
            };
            foreach (var (word, def) in impossible)
            {
                // The file itself is in order and plays back the same. Only seat 6 has a number no hero can have.
                File.WriteAllBytes(replay, Standing(Enumerable.Repeat(good, 5).Append(def)).ToBytes());
                string said = Refused(errors => new ReplayPageCommand(errors).Run(new[] { replay, page }));
                Assert.Contains(replay, said);
                Assert.Contains("Red 6", said);
                Assert.Contains(word, said);
            }
            Assert.False(File.Exists(page));

            // The largest numbers that are let through give a right page.
            File.WriteAllBytes(replay, Standing(Enumerable.Repeat(Largest, 6)).ToBytes());
            Assert.Equal(0, new ReplayPageCommand().Run(new[] { replay, page }));
            Assert.All(new PageReader(File.ReadAllText(page)).Heroes, h => Assert.All(h.Hp, hp => Assert.Equal(Largest.MaxHp, hp)));

            // Places that cannot be written: a missing folder, a folder itself, and no name at all.
            File.WriteAllBytes(replay, Standing(Enumerable.Repeat(good, 6)).ToBytes());
            foreach (string place in new[] { Path.Combine(_folder, "nowhere", "page.html"), _folder, "" })
            {
                Assert.Contains($"{place}: ", Refused(errors => new ReplayPageCommand(errors).Run(new[] { replay, place })));
                Assert.Contains($"{place}: ", Refused(errors => new ReplaySampleCommand(errors).Run(new[] { place })));
            }
            Assert.False(Directory.Exists(InFolder("nowhere")));

            HeroDef With(AbilityDef? q = null, AbilityDef? w = null, AbilityDef? e = null, AbilityDef? r = null) =>
                new(good.MaxHp, good.SpeedMmPerSec, good.RadiusMm, good.Basic, q, w, e, r);

            static string Refused(Func<TextWriter, int> run)
            {
                var errors = new StringWriter();
                Assert.Equal(2, run(errors));
                Assert.Single(errors.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries)); // one line, not a crash report
                return errors.ToString();
            }
        }

        [Fact]
        public void Edges_have_a_margin()
        {
            foreach (var def in new[] { HeroDef.Jinwoo, Largest })
            {
                var result = PageInNode.Run(ReplayPage.Render(Standing(Enumerable.Repeat(def, 6))), EdgeProbe, _folder);
                Assert.InRange(result.GetProperty("looked").GetInt32(), 5_000, int.MaxValue);
                var problems = result.GetProperty("problems").EnumerateArray().Select(p => p.GetString()).ToList();
                Assert.True(problems.Count == 0, $"Heroes with a radius of {def.RadiusMm} mm:\n{string.Join("\n", problems)}");
            }
        }

        // Puts heroes all around the edge, draws both views and looks at the box of everything that was drawn.
        private const string EdgeProbe = """
const edge = [], problems = new Set();
for (let x = -72000; x <= 72000; x += 18000) edge.push([x, -40000]);
for (let y = -20000; y <= 40000; y += 20000) edge.push([72000, y]);
for (let x = 54000; x >= -72000; x -= 18000) edge.push([x, 40000]);
for (let y = 20000; y >= -20000; y -= 20000) edge.push([-72000, y]);

let from = 0, to = 0, cam, spots, looked = 0;
const drawAll = drawHeroes;
drawHeroes = (c, s) => { cam = c; spots = s; from = drawn.length; drawAll(c, s); to = drawn.length; };

// Every box that belongs to a hero is nearest to that hero. The line to its target belongs to nobody.
function inspect(mustBeWhole, about) {
  const seen = spots.map(s => ({ x: cam.x(s.x), y: cam.y(s.y), boxes: [] }));
  for (const d of drawn.slice(from, to)) {
    if (d.isLine) continue;
    const far = s => Math.hypot(s.x - (d.box[0] + d.box[2]) / 2, s.y - (d.box[1] + d.box[3]) / 2);
    seen.reduce((a, b) => far(b) < far(a) ? b : a).boxes.push(d);
  }
  seen.forEach((s, seat) => {
    if (!mustBeWhole(seat) && (s.x < 0 || s.x > wide || s.y < 0 || s.y > high)) return;
    looked++;
    const say = what => problems.add([about, wide + ' wide', name(seat + 1), what].join(', '));
    if (heroes[seat].hp[0] > 0 && s.boxes.filter(d => d.kind === 'box').length !== 2) say('no HP bar');
    if (s.boxes.length < 4) say('not drawn');
    const out = d => d.box[0] < 0 || d.box[1] < 0 || d.box[2] > wide || d.box[3] > high;
    if (mustBeWhole(seat) && s.boxes.some(out)) say('cut off by the edge of the picture');
    const covers = later => s.boxes.some(d => later.box[0] < d.box[2] && later.box[2] > d.box[0] && later.box[1] < d.box[3] && later.box[3] > d.box[1]);
    if (drawn.slice(to).some(covers)) say('covered by the small map');
  });
}
function stand(seat, [x, y], turn) {
  const hero = heroes[seat];
  hero.x[0] = x; hero.y[0] = y; hero.facing[0] = turn * 900; hero.aim[0] = (seat + 3) % 6 + 1; hero.since[0] = -1000;
}
function redraw() { drawn.length = 0; show(); }

// The canvas in a window of 320, 390, 899 and 1280 pixels.
for (const [w, h] of [[296, 222], [366, 274.5], [875, 656.25], [876, 492.75]]) {
  size.width = w; size.height = h; fit();
  for (const alive of [true, false]) {
    for (const hero of heroes) hero.hp[0] = alive ? hero.def.maxHp : 0;
    for (let i = 0; i < edge.length; i++) for (let turn = 0; turn < 4; turn++) {
      heroes.forEach((_, seat) => stand(seat, edge[(i + seat * 4) % edge.length], turn));
      document.querySelectorAll('[data-view]')[0].onclick(); redraw();
      inspect(() => true, 'whole map');
      for (let seat = 0; seat < 6; seat++) { rows[seat].onclick(); redraw(); inspect(s => s === seat, 'followed'); }
    }
    if (!alive) continue;
    // Someone else stands at the edge, while the followed hero is anywhere.
    for (const seat of [0, 5]) for (let x = -72000; x <= 72000; x += 8000) for (let y = -40000; y <= 40000; y += 8000) for (let i = 0; i < 3; i++) {
      heroes.forEach((_, other) => stand(other, other === seat ? [x, y] : edge[(i + other * 5) % edge.length], 0));
      // Two on one spot cover each other, that is not the view's doing.
      if (heroes.some(h => h.seat !== seat && Math.hypot(h.x[0] - x, h.y[0] - y) < 9000)) continue;
      rows[seat].onclick(); redraw(); inspect(s => s === seat, 'another at the edge');
    }
  }
}
({ looked, problems: [...problems] });
""";

        [Fact]
        public void The_page_script_agrees_with_the_sim()
        {
            // The second match has the largest numbers a page takes.
            foreach (var replay in new[] { Sample.Value, Standing(Enumerable.Repeat(Largest, 6)) })
            {
                var ticks = PageInNode.Run(ReplayPage.Render(replay), """
// For every tick what the page unpacked, where it draws each hero, and the HP it writes in the list.
let at;
const drawAll = drawHeroes;
drawHeroes = (cam, spots) => { at = spots; drawAll(cam, spots); };
Array.from({ length: last + 1 }, (_, tick) => {
  drawn.length = 0;
  go(tick);
  return heroes.map((h, i) => [h.x[tick], h.y[tick], h.hp[tick], h.order[tick], h.orderTarget[tick], h.aim[tick], h.since[tick], h.facing[tick],
    at[i].x, at[i].y, parseInt(rows[i].querySelector('.hp').textContent)]);
});
""", _folder).EnumerateArray().Select(t => t.EnumerateArray().Select(h => h.EnumerateArray().Select(n => n.GetInt32()).ToArray()).ToArray()).ToArray();

                Assert.Equal(replay.FinalTick + 1, ticks.Length);
                var player = new ReplayPlayer(replay);
                while (true)
                {
                    foreach (var hero in player.World.Heroes)
                    {
                        int[] shown = ticks[player.World.Tick][hero.Seat];
                        int x = hero.Position.X, y = hero.Position.Y;
                        int facing = (int)Math.Round(Math.Atan2(hero.Facing.Y, hero.Facing.X) * 1800 / Math.PI);
                        Assert.Equal(new[] { x, y, hero.Hp, (int)hero.Order, hero.OrderTargetId, hero.Windup?.TargetId ?? 0, hero.Windup?.StartTick ?? 0, facing, x, y, hero.Hp }, shown);
                    }
                    if (player.IsAtEnd) break;
                    player.Step();
                }
            }
        }

        [Fact]
        public void Without_Node_the_message_says_so()
        {
            var failure = Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => PageInNode.Run(SamplePage.Value, "0", _folder, node: "no-such-node"));
            Assert.Contains("Node is missing", failure.Message);
        }

        private static readonly HeroDef Largest = new(1_000_000, 1_000_000, 1_500, new BasicAttackDef(1_000_000, 200_000, 432_000, 431_999, 1_000_000));

        /// <summary>One second in which nobody gets an order.</summary>
        private static MatchReplay Standing(IEnumerable<HeroDef> heroes)
        {
            var recorder = new ReplayRecorder(new Simulation(1, heroes.ToArray()), RulesVersion.Current);
            for (int i = 0; i < Simulation.TicksPerSecond; i++) recorder.Step(Array.Empty<StampedCommand>());
            return recorder.ToReplay();
        }
    }
}
