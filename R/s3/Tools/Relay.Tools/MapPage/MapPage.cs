using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Relay.Content;
using Relay.Sim;

namespace Relay.Tools
{
    /// <summary>
    /// The map as one web page without any outside file. The ground is drawn from the same squares heroes walk on,
    /// so what the page shows is what the game does. One unit in the drawings is one metre, and north is up.
    /// </summary>
    internal static class MapPage
    {
        private const int HeroRadiusMm = 500;

        public static string Render()
        {
            NavGrid grid = CrossroadsMap.Grid(HeroRadiusMm, FallenGates.None);
            var finder = new PathFinder(grid);
            var routes = Routes().Select(r => (r.Name, r.Shown, Points: Walk(finder, r.From, r.To))).ToList();
            string shown = string.Concat(routes.Where(r => r.Shown).Select(r => $"<path class='route' d='{Line(r.Points)}'/>"));

            var page = new StringBuilder();
            page.Append(Head);
            page.Append("<h1>Crossroads</h1><p>The ground is drawn from the same 25 cm squares heroes walk on. North is up. Blue is west, red is east, and the red half is the exact mirror of the blue half.</p>");

            page.Append("<h2>Whole map</h2><p class='small'>144 by 80 metres. Numbers are camps, G is a gate, C is a core.</p>");
            page.Append("<svg class='whole' viewBox='-72 -40 144 86' role='img' aria-label='The whole Crossroads map'><defs><g id='map'>");
            page.Append(MapShapes(grid)).Append("</g></defs><use href='#map'/>").Append(WholeLabels()).Append(Scale(-70, 42.2, 10)).Append("</svg>");

            page.Append("<h2>West half, close up</h2><p class='small'>The dashed line is the walk a hero takes from the fountain to camps 1, 2 and 3.</p>");
            page.Append("<svg class='half' viewBox='-74 -42 80 92' role='img' aria-label='The west half of the map with names'><use href='#map'/>");
            page.Append(shown).Append(Ruler()).Append(HalfLabels()).Append(Scale(-70, 45.5, 10)).Append("</svg>");

            page.Append("<ul class='key'><li><i class='ground'></i>Ground</li><li><i class='forest'></i>Forest, blocks walking and shots</li><li><i class='wall'></i>Sight wall, also blocks sight</li>")
                .Append("<li><i class='brush'></i>Brush, hides who is in it</li><li><i class='blue'></i>Blue structure</li><li><i class='red'></i>Red structure</li></ul>");

            page.Append("<h2>How far it is</h2><p class='small'>Measured along the real walk of a hero in the west. The east is the same.</p><table><tr><th>From, to</th><th>Metres</th><th>At 5 m/s</th></tr>");
            foreach (var (name, _, points) in routes)
            {
                double metres = points.Zip(points.Skip(1), (a, b) => Math.Sqrt((b - a).LengthSquared)).Sum() / 1000;
                page.Append(FormattableString.Invariant($"<tr><td>{name}</td><td>{metres:F1}</td><td>{metres / 5:F1} s</td></tr>"));
            }
            page.Append("</table><h2>What is a placeholder</h2><ul><li>All colours and shapes. There is no art yet.</li><li>Camp creatures, the Smith and minions. Only their places are marked.</li>")
                .Append("<li>The sizes. They are the proposed numbers of section 06 and may change after play tests.</li></ul></main></body></html>\n");
            return page.ToString();
        }

        private static IEnumerable<(string Name, bool Shown, Vec2 From, Vec2 To)> Routes()
        {
            Vec2 fountain = CrossroadsMap.Fountains[0].Center, camp1 = CrossroadsMap.Camps[0].Home, camp2 = CrossroadsMap.Camps[1].Home;
            Vec2 lane = CrossroadsMap.Road(Lane.Upper).Points[2];
            yield return ("Fountain to camp 1", true, fountain, camp1);
            yield return ("Camp 1 to camp 2", true, camp1, camp2);
            yield return ("Camp 2 to camp 3", true, camp2, CrossroadsMap.Camps[2].Home);
            yield return ("Fountain to middle of the upper road", false, fountain, lane);
            yield return ("Camp 1 to middle of the upper road", false, camp1, lane);
            yield return ("Camp 1 to the pit", false, camp1, CrossroadsMap.Pit.Center);
            yield return ("Camp 2 to the pit", false, camp2, CrossroadsMap.Pit.Center);
            yield return ("Camp 1 to red camp 1", false, camp1, CrossroadsMap.Camps[3].Home);
        }

        private static List<Vec2> Walk(PathFinder finder, Vec2 from, Vec2 to)
        {
            var points = new List<Vec2>();
            if (finder.Find(MapSide.West, from, to, points) != PathResult.Goal) throw new InvalidOperationException($"No way from {from} to {to}.");
            points.Insert(0, from);
            return points;
        }

        private static string MapShapes(NavGrid grid)
        {
            var svg = new StringBuilder("<rect class='forest' x='-72' y='-40' width='144' height='80'/><path class='ground' d='");
            for (int row = 0; row < grid.Height; row++)
            {
                for (int column = 0; column < grid.Width; column++)
                {
                    if (!grid.IsGround(row * grid.Width + column)) continue;
                    int first = column;
                    while (column < grid.Width && grid.IsGround(row * grid.Width + column)) column++;
                    string wide = Number((column - first) * NavGrid.CellMm);
                    svg.Append($"M{At(grid.Origin + new Vec2(first * NavGrid.CellMm, (row + 1) * NavGrid.CellMm))}h{wide}v.25h-{wide}z");
                }
            }
            svg.Append("'/>");
            for (int team = 0; team < 2; team++) svg.Append(Disc(CrossroadsMap.Fountains[team], team == 0 ? "fountain bluish" : "fountain reddish"));
            svg.Append(Disc(CrossroadsMap.Pit, "pit"));
            foreach (MapCamp camp in CrossroadsMap.Camps) svg.Append(Disc(new MapDisc(camp.Home, MapCamp.ClearingRadiusMm), "camp"));
            foreach (MapRect brush in CrossroadsMap.Brush) svg.Append(Rect(brush, "brush"));
            foreach (MapRect wall in CrossroadsMap.SightWalls) svg.Append(Rect(wall, "wall"));
            foreach (Lane lane in new[] { Lane.Upper, Lane.Lower }) svg.Append($"<path class='centre' d='{Line(CrossroadsMap.Road(lane).Points)}'/>");
            for (int team = 0; team < 2; team++) svg.Append(Disc(CrossroadsMap.Cores[team], team == 0 ? "blue" : "red"));
            foreach (MapGate gate in CrossroadsMap.Gates) svg.Append(Disc(gate.Footprint, gate.Team == Team.Blue ? "blue" : "red"));
            foreach (Vec2 spawn in CrossroadsMap.Spawns) svg.Append(Disc(new MapDisc(spawn, HeroRadiusMm), "spawn"));
            return svg.ToString();
        }

        private static string WholeLabels()
        {
            var svg = new StringBuilder();
            foreach (MapCamp camp in CrossroadsMap.Camps) svg.Append(Label(camp.Home, camp.Number.ToString(CultureInfo.InvariantCulture)));
            foreach (MapGate gate in CrossroadsMap.Gates) svg.Append(Label(gate.Footprint.Center, "G", "on"));
            foreach (MapDisc core in CrossroadsMap.Cores) svg.Append(Label(core.Center, "C", "on"));
            return svg.Append(Label(CrossroadsMap.Pit.Center, "Pit")).Append(Label(new Vec2(-62_000, 34_000), "Blue", "light")).Append(Label(new Vec2(62_000, 34_000), "Red", "light"))
                .Append(Label(new Vec2(0, 26_000), "Upper road")).Append(Label(new Vec2(0, -26_000), "Lower road")).ToString();
        }

        private static string HalfLabels()
        {
            string[] creatures = { "Fang", "Shell", "Ember" };
            var svg = new StringBuilder();
            foreach (MapCamp camp in CrossroadsMap.Camps.Take(3))
                svg.Append(Label(camp.Home + new Vec2(0, 1_600), $"Camp {camp.Number}")).Append(Label(camp.Home + new Vec2(0, -1_600), creatures[camp.Number - 1]));
            foreach (int up in new[] { 1, -1 })
            {
                string which = up > 0 ? "Upper" : "Lower";
                svg.Append(Label(new Vec2(-46_000, up * 33_000), $"{which} gate", "light")).Append(Label(new Vec2(-27_000, up * 26_000), $"{which} road"));
                svg.Append(Label(new Vec2(-15_000, up * 19_000), "Brush", "bare")).Append(Label(new Vec2(-21_000, up * 6_000), "Sight wall", "light"));
            }
            return svg.Append(Label(CrossroadsMap.Cores[0].Center, "Core", "on")).Append(Label(new Vec2(-66_000, -5_800), "Fountain")).Append(Label(new Vec2(-1_500, 0), "Pit")).ToString();
        }

        /// <summary>Marks along the west and south edges: a short one each metre, a long one with its number every ten.</summary>
        private static string Ruler()
        {
            var ticks = new StringBuilder();
            var numbers = new StringBuilder();
            for (int x = -72; x <= 0; x++)
            {
                ticks.Append($"M{x} 40v{(x % 10 == 0 ? "1.4" : ".7")}");
                if (x % 10 == 0) numbers.Append($"<text class='tick' x='{x}' y='43'>{x}</text>");
            }
            for (int y = -40; y <= 40; y++) ticks.Append($"M-72 {y}h{(y % 10 == 0 ? "-1.4" : "-.7")}");
            return $"<path class='ticks' d='{ticks}'/>{numbers}";
        }

        /// <summary>A bar of blocks of one metre each.</summary>
        private static string Scale(double x, double y, int metres)
        {
            var svg = new StringBuilder();
            for (int i = 0; i < metres; i++)
                svg.Append(FormattableString.Invariant($"<rect class='{(i % 2 == 0 ? "dark" : "pale")}' x='{x + i}' y='{y}' width='1' height='1.2'/>"));
            return svg.Append(FormattableString.Invariant($"<text class='scale' x='{x + metres + 1.5}' y='{y + .6}'>{metres} m, each block 1 m</text>")).ToString();
        }

        private static string Label(Vec2 at, string text, string look = "") => $"<text class='{look}' x='{Number(at.X)}' y='{Number(-at.Y)}'>{text}</text>";
        private static string Disc(MapDisc disc, string look) => $"<circle class='{look}' cx='{Number(disc.Center.X)}' cy='{Number(-disc.Center.Y)}' r='{Number(disc.RadiusMm)}'/>";

        private static string Rect(MapRect rect, string look) =>
            $"<rect class='{look}' x='{Number(rect.SouthWest.X)}' y='{Number(-rect.NorthEast.Y)}' width='{Number(rect.NorthEast.X - rect.SouthWest.X)}' height='{Number(rect.NorthEast.Y - rect.SouthWest.Y)}'/>";

        private static string Line(IEnumerable<Vec2> points) => "M" + string.Join("L", points.Select(At));

        // The drawing counts down the page, the map counts up to the north.
        private static string At(Vec2 point) => $"{Number(point.X)} {Number(-point.Y)}";
        private static string Number(int mm) => (mm / 1000m).ToString("0.###", CultureInfo.InvariantCulture);

        private const string Head = @"<!DOCTYPE html>
<html lang='en'><head><meta charset='utf-8'><meta name='viewport' content='width=device-width, initial-scale=1'><title>Crossroads map</title><style>
body{margin:0;background:#f4f3ee;color:#22261f;font:16px/1.5 system-ui,sans-serif}
main{max-width:1200px;margin:0 auto;padding:16px 12px 40px}
h1{margin:0;font-size:28px}h2{margin:28px 0 4px;font-size:20px}p{margin:4px 0 10px;max-width:65ch}.small{font-size:14px;color:#555a50}
svg{display:block;width:100%;height:auto}.half{max-width:860px}
.forest{fill:#24402f;background:#24402f}.ground{fill:#d9d3c3;background:#d9d3c3;shape-rendering:crispEdges}
.wall{fill:#15181c;background:#15181c}.brush{fill:#5f9e4a;fill-opacity:.65;background:#8fb77c}
.blue{fill:#1f5fae;background:#1f5fae}.red{fill:#b3352c;background:#b3352c}
.fountain{fill-opacity:.28}.bluish{fill:#1f5fae}.reddish{fill:#b3352c}
.pit{fill:#d98a1f;fill-opacity:.3}.camp{fill:none;stroke:#a5660c;stroke-width:.25;stroke-dasharray:1 .6}
.centre{fill:none;stroke:#8f897a;stroke-width:.15;stroke-dasharray:.6 .9}.spawn{fill:#fff;stroke:#22261f;stroke-width:.15}
.route{fill:none;stroke:#7a1fa2;stroke-width:.45;stroke-dasharray:1.3 .7}
.ticks{fill:none;stroke:#22261f;stroke-width:.15}.dark{fill:#22261f}.pale{fill:#fff;stroke:#22261f;stroke-width:.1}
text{fill:#22261f;font-weight:600;text-anchor:middle;dominant-baseline:central;paint-order:stroke;stroke:#e6e2d5;stroke-width:.6px;stroke-linejoin:round}.on,.light{fill:#fff;stroke:#1b2420}.on,.bare{stroke:none}
.scale{text-anchor:start}.whole text{font-size:4.4px}.half text{font-size:2.5px}.half .tick{font-size:2.3px;font-weight:400;stroke:none}.scale{stroke:none}
.key{list-style:none;padding:0;display:flex;flex-wrap:wrap;gap:4px 18px;font-size:14px}.key i{display:inline-block;width:14px;height:14px;margin-right:6px;vertical-align:-2px;border:1px solid #22261f}
table{border-collapse:collapse;width:100%;max-width:560px}th,td{text-align:right;padding:6px 8px;border-bottom:1px solid #cfccc0;font-variant-numeric:tabular-nums}th:first-child,td:first-child{text-align:left;padding-left:0}
@media(min-width:800px){.whole text{font-size:2.2px}.half text{font-size:1.7px}.half .tick{font-size:1.5px}}
</style></head><body><main>
";
    }
}
