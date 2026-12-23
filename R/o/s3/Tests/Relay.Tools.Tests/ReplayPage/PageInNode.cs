using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace Relay.Tools.Tests
{
    /// <summary>
    /// Runs the script of a finished page in Node, exactly as it stands in the page. Around it is just enough of a browser:
    /// elements that remember what they were given, and a canvas that writes down the box of everything drawn on it.
    /// </summary>
    internal static class PageInNode
    {
        // Usually about a second. Generous, because a busy build machine can be slow to start anything.
        private static readonly TimeSpan Longest = TimeSpan.FromMinutes(2);

        /// <summary>Loads the page, then runs the probe where it can use everything the page's script has.</summary>
        /// <param name="probe">JavaScript whose last expression is the answer.</param>
        /// <param name="folder">An empty place for the files Node reads.</param>
        public static JsonElement Run(string page, string probe, string folder, string node = "node")
        {
            var names = new[] { "browser.js", "page.html", "probe.js" }.Select(n => Path.Combine(folder, n)).ToArray();
            File.WriteAllText(names[0], Browser);
            File.WriteAllText(names[1], page);
            File.WriteAllText(names[2], probe);

            var start = new ProcessStartInfo(node, names)
            {
                RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false,
                StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8,
            };
            Process? process = null;
            try { process = Process.Start(start); }
            catch (Win32Exception e) { Assert.Fail($"Node is missing. This test runs the page's own script and needs the program '{node}' (Node 20 or newer) on the PATH. {e.Message}"); }

            using (process)
            {
                var output = process!.StandardOutput.ReadToEndAsync();
                var errors = process.StandardError.ReadToEndAsync();
                if (!process.WaitForExit(Longest))
                {
                    process.Kill(entireProcessTree: true);
                    Assert.Fail($"The page's script was not done after {Longest.TotalSeconds} seconds.");
                }
                string answer = output.GetAwaiter().GetResult(), problem = errors.GetAwaiter().GetResult();
                Assert.True(process.ExitCode == 0, $"The page's script failed in Node:\n{problem}");
                return JsonDocument.Parse(answer).RootElement;
            }
        }

        private const string Browser = """
'use strict';
const fs = require('fs'), vm = require('vm');
const [page, probe] = process.argv.slice(2).map(file => fs.readFileSync(file, 'utf8'));
const scripts = [...page.matchAll(/<script>([\s\S]*?)<\/script>/g)];
if (scripts.length !== 1) throw new Error('The page has ' + scripts.length + ' scripts, not 1.');

function element(dataset = {}) {
  const parts = {};
  return {
    dataset, style: {}, textContent: '', classList: { toggle() {} },
    setAttribute() {}, addEventListener() {},
    children: [], append(...more) { this.children.push(...more); }, replaceChildren(...all) { this.children = all; },
    querySelector: what => parts[what] ??= element(),
  };
}

// What was drawn: one box for each fill, stroke and text, in the order they came.
const drawn = [];
function recorder() {
  let now = { m: [1, 0, 0, 1, 0, 0], clip: [-1e9, -1e9, 1e9, 1e9], dash: [], lineWidth: 1 }, saved = [], path = null, hasArc = false;
  const spot = (x, y) => [now.m[0] * x + now.m[2] * y + now.m[4], now.m[1] * x + now.m[3] * y + now.m[5]];
  const grow = (x, y, by = 0) => {
    path ??= [1e9, 1e9, -1e9, -1e9];
    path = [Math.min(path[0], x - by), Math.min(path[1], y - by), Math.max(path[2], x + by), Math.max(path[3], y + by)];
  };
  const cut = b => [Math.max(b[0], now.clip[0]), Math.max(b[1], now.clip[1]), Math.min(b[2], now.clip[2]), Math.min(b[3], now.clip[3])];
  const add = (kind, b, by, text) => {
    if (!b) return;
    const c = cut([b[0] - by, b[1] - by, b[2] + by, b[3] + by]);
    if (c[0] < c[2] && c[1] < c[3]) drawn.push({ kind, box: c, text, isLine: kind === 'stroke' && now.dash.length > 0 && !hasArc });
  };
  const rect = (kind, x, y, w, h, by) => { const a = spot(x, y), b = spot(x + w, y + h); add(kind, [a[0], a[1], b[0], b[1]], by); };
  const text = (t, x, y) => { const [px, py] = spot(x, y), size = parseFloat(pen.font.split(' ')[1]); add('text', [px - size * t.length * 0.3, py - size / 2, px + size * t.length * 0.3, py + size / 2], 0, t); };
  const pen = {
    measureText: t => ({ width: parseFloat(pen.font.split(' ')[1]) * t.length * 0.6 }),
    font: '', get lineWidth() { return now.lineWidth; }, set lineWidth(w) { now.lineWidth = w; },
    save() { saved.push({ ...now }); }, restore() { now = saved.pop(); },
    setTransform(...m) { now.m = m; }, setLineDash(d) { now.dash = d; },
    translate(x, y) { const [e, f] = spot(x, y); now.m = [...now.m.slice(0, 4), e, f]; },
    rotate(t) { const [a, b, c, d, e, f] = now.m, s = Math.sin(t), o = Math.cos(t); now.m = [a * o + c * s, b * o + d * s, c * o - a * s, d * o - b * s, e, f]; },
    beginPath() { path = null; hasArc = false; }, closePath() {}, clip() { now.clip = cut(path); },
    moveTo(x, y) { grow(...spot(x, y)); }, lineTo(x, y) { grow(...spot(x, y)); },
    arc(x, y, r) { hasArc = true; grow(...spot(x, y), r * Math.hypot(now.m[0], now.m[1])); },
    rect(x, y, w, h) { grow(...spot(x, y)); grow(...spot(x + w, y + h)); },
    // A square corner of a line sticks out by the root of two.
    fill() { add('fill', path, 0); }, stroke() { add('stroke', path, now.lineWidth * Math.SQRT1_2); },
    fillRect(x, y, w, h) { rect('box', x, y, w, h, 0); }, strokeRect(x, y, w, h) { rect('stroke', x, y, w, h, now.lineWidth / 2); },
    fillText: text, strokeText: text,
  };
  return pen;
}

const elements = {}, size = { width: 876, height: 493 }, pen = recorder();
for (const [, id] of page.matchAll(/ id="([^"]+)"/g)) elements[id] = element();
elements.match.textContent = page.match(/<script type="application\/json" id="match">([\s\S]*?)<\/script>/)[1];
elements.view.getContext = () => pen;
elements.view.getBoundingClientRect = () => size;
const listOf = name => [...page.matchAll(new RegExp(' data-' + name + '="([^"]+)"', 'g'))].map(m => element({ [name]: m[1] }));
const lists = { '[data-hero]': listOf('hero'), '[data-speed]': listOf('speed'), '[data-view]': listOf('view') };

const context = vm.createContext({
  atob, performance, devicePixelRatio: 1, drawn, size, requestAnimationFrame() {},
  document: { documentElement: {}, getElementById: id => elements[id] ?? null, querySelectorAll: what => lists[what], createElement: () => element(), addEventListener() {} },
  matchMedia: () => ({ matches: false, addEventListener() {} }),
  getComputedStyle: () => ({ getPropertyValue: name => name }),
  ResizeObserver: class { observe() {} },
});
vm.runInContext(scripts[0][1], context, { filename: 'page.html' });
process.stdout.write(JSON.stringify(vm.runInContext(probe, context, { filename: 'probe.js' })));

""";
    }
}
