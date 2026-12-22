namespace Relay.Tools
{
    public static partial class ReplayPage
    {
        private const string Layout = """
<!DOCTYPE html>
<html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<meta http-equiv="Content-Security-Policy" content="default-src 'none'; style-src 'unsafe-inline'; script-src 'unsafe-inline'">
<title>Match replay</title><style>
:root{color-scheme:light dark;--page:#f4f3ee;--panel:#fff;--ink:#22261f;--soft:#555a50;--line:#cfccc0;--act:#22261f;--on-act:#fff;
--forest:#3d5c49;--ground:#d9d3c3;--wall:#15181c;--brush:#7fae6b;--amber:#8f5a0c;--blue:#1f5fae;--red:#b3352c;--dead:#6d6f69;--hp:#2f7d4a;--hp-back:#e2dfd4}
@media(prefers-color-scheme:dark){:root{--page:#141714;--panel:#1e231f;--ink:#edeee8;--soft:#a9afa4;--line:#3a413b;--act:#edeee8;--on-act:#141714;
--forest:#1b2a21;--ground:#4c4f48;--wall:#050606;--brush:#48693d;--amber:#e0a24a;--blue:#2f74cc;--red:#c9443a;--dead:#7d807a;--hp:#4fae71;--hp-back:#333a34}}
*{box-sizing:border-box}
body{margin:0;background:var(--page);color:var(--ink);font:16px/1.45 system-ui,sans-serif}
main{max-width:1240px;margin:0 auto;padding:10px 12px 40px}
h1{margin:0;font-size:22px}h2{margin:20px 0 6px;font-size:17px}
.note,.about{color:var(--soft);font-size:14px;max-width:70ch}.note{margin:2px 0 8px;max-width:none}.about h2{color:var(--ink)}
.time{display:flex;align-items:baseline;gap:12px;font-variant-numeric:tabular-nums}
#clock{font-size:26px;font-weight:700;min-width:4.2em}#tick{color:var(--soft);font-size:15px}
canvas{display:block;width:100%;aspect-ratio:4/3;border-radius:8px;background:var(--forest);cursor:pointer;touch-action:manipulation}
button{font:inherit;color:inherit;background:var(--panel);border:1px solid var(--line);border-radius:8px;min-height:44px;min-width:44px;padding:0 10px;cursor:pointer;touch-action:manipulation}
button[aria-pressed=true]{background:var(--act);color:var(--on-act);border-color:var(--act)}
:focus-visible{outline:3px solid var(--amber);outline-offset:2px}#slider:focus-visible{outline-offset:-3px}
.scrub{position:relative;margin-top:4px}
#slider{-webkit-appearance:none;appearance:none;display:block;width:100%;height:44px;margin:0;background:none;cursor:pointer}
#slider::-webkit-slider-runnable-track{height:8px;border-radius:4px;background:var(--line)}
#slider::-moz-range-track{height:8px;border-radius:4px;background:var(--line)}
#slider::-webkit-slider-thumb{-webkit-appearance:none;width:28px;height:28px;margin-top:-10px;border-radius:50%;background:var(--act);border:3px solid var(--page)}
#slider::-moz-range-thumb{width:24px;height:24px;border-radius:50%;background:var(--act);border:3px solid var(--page)}
#deaths{position:absolute;left:14px;right:14px;top:0;height:12px;pointer-events:none;font-size:11px;line-height:12px;color:var(--soft)}
#deaths i{position:absolute;transform:translateX(-50%);font-style:normal;font-weight:700}
.controls{display:flex;flex-wrap:wrap;gap:8px}.group{display:flex;gap:4px}
.controls svg{width:20px;height:20px;fill:currentColor;display:block;margin:auto}
#play{min-width:104px;display:flex;align-items:center;justify-content:center;gap:8px;background:var(--act);color:var(--on-act);border-color:var(--act);font-weight:600}#play svg{margin:0}
.rows{display:grid;gap:6px}
.row{display:grid;grid-template-columns:28px 7.6em 1fr auto;align-items:center;column-gap:8px;width:100%;padding:5px 10px;text-align:left}
.row svg{width:26px;height:26px;grid-row:1/3}.blue svg{fill:var(--blue)}.red svg{fill:var(--red)}
.row text{fill:#fff;font:700 13px system-ui,sans-serif;text-anchor:middle;dominant-baseline:central}
.row small,.doing{font-size:13px;opacity:.8}.doing{grid-column:2/5}.hp{font-size:14px;font-variant-numeric:tabular-nums;grid-column:4;grid-row:1}
.bar{grid-column:3;grid-row:1;height:8px;border-radius:4px;background:var(--hp-back);border:1px solid var(--soft);overflow:hidden}.bar i{display:block;height:100%;background:var(--hp)}
.row.dead svg{fill:var(--dead)}
#hits{list-style:none;margin:0;padding:0;font-size:15px;min-height:15em}#hits li{padding:3px 0;border-bottom:1px solid var(--line);display:flex;gap:10px}
#hits time{color:var(--soft);font-variant-numeric:tabular-nums;min-width:3.8em}
#refused{font-size:14px;color:var(--soft);margin:6px 0 0;min-height:1.45em}
.key{list-style:none;margin:0;padding:0;display:flex;flex-wrap:wrap;gap:8px 18px;font-size:14px}.key li{display:flex;align-items:center;gap:6px}
.key svg{width:30px;height:30px;overflow:visible;fill:none;stroke-width:2}
.about li{margin:3px 0}.about ul{padding-left:20px;margin:4px 0}kbd{font:inherit;font-weight:600;color:var(--ink)}
@media(min-width:900px){canvas{aspect-ratio:16/9}.stage{display:grid;grid-template-columns:minmax(0,1fr) 320px;gap:0 20px}.side h2:first-child{margin-top:4px}}
</style></head><body><main>
<h1>Match replay</h1>
<p class="note">Seen straight from above, north up. All shapes and colours are placeholders, there is no art yet.</p>
<div class="stage"><div>
<div class="time"><span id="clock">0:00.0</span><span id="tick"></span></div>
<canvas id="view" role="img" aria-label="The map with the six heroes. The list of heroes says the same in words."></canvas>
<div class="scrub"><div id="deaths" aria-hidden="true"></div><input id="slider" type="range" min="0" max="%TICKS%" step="1" value="0" aria-label="Time in the match"></div>
<div class="controls">
<button type="button" id="play"><svg viewBox="0 0 20 20" aria-hidden="true"><path d="M5 2l12 8-12 8z"/></svg><span>Play</span></button>
<div class="group">
<button type="button" id="back" aria-label="One tick back"><svg viewBox="0 0 20 20" aria-hidden="true"><path d="M4 3h3v14H4zM17 3v14L8 10z"/></svg></button>
<button type="button" id="next" aria-label="One tick forward"><svg viewBox="0 0 20 20" aria-hidden="true"><path d="M13 3h3v14h-3zM3 3v14l9-7z"/></svg></button>
</div>
<div class="group" role="group" aria-label="Speed">
<button type="button" data-speed="0.5" aria-pressed="false" aria-label="Half speed">½×</button><button type="button" data-speed="1" aria-pressed="true" aria-label="Normal speed">1×</button><button type="button" data-speed="2" aria-pressed="false" aria-label="Double speed">2×</button><button type="button" data-speed="4" aria-pressed="false" aria-label="Four times speed">4×</button>
</div>
<div class="group" role="group" aria-label="View">
<button type="button" data-view="map" aria-pressed="false">Whole map</button><button type="button" data-view="follow" aria-pressed="false">Follow <span id="followed">Blue 1</span></button>
</div>
</div>
</div><div class="side">
<h2>Heroes <small class="about">tap one to follow it</small></h2>
<div class="rows">
%ROWS%</div>
<h2>What just happened</h2>
<ol id="hits"></ol>
<p id="refused"></p>
</div></div>
<h2>What you see</h2>
<ul class="key">
<li><svg viewBox="0 0 30 30" aria-hidden="true"><circle cx="15" cy="15" r="10" fill="var(--blue)"/></svg>Blue hero, a circle</li>
<li><svg viewBox="0 0 30 30" aria-hidden="true"><polygon points="15,2 28,15 15,28 2,15" fill="var(--red)"/></svg>Red hero, a diamond</li>
<li><svg viewBox="0 0 30 30" aria-hidden="true"><rect x="1" y="11" width="28" height="8" fill="#111"/><rect x="2.5" y="12.5" width="17" height="5" fill="#fff"/></svg>HP, above a blue hero and below a red one</li>
<li><svg viewBox="0 0 30 30" aria-hidden="true"><circle cx="12" cy="15" r="8" stroke="var(--soft)"/><path d="M23 9l7 6-7 6z" fill="var(--ink)"/></svg>Facing, the small arrow</li>
<li><svg viewBox="0 0 30 30" aria-hidden="true"><path d="M15 3a12 12 0 1 1-12 12" stroke="var(--amber)" stroke-width="4"/></svg>Winding up an attack, the ring fills until it strikes</li>
<li><svg viewBox="0 0 30 30" aria-hidden="true"><circle cx="15" cy="15" r="12" stroke="var(--ink)" stroke-width="3"/><text x="15" y="19" text-anchor="middle" font-size="11" font-weight="700" fill="var(--ink)">−9</text></svg>Hit, a ring and the HP lost</li>
<li><svg viewBox="0 0 30 30" aria-hidden="true"><path d="M20 4a11 11 0 1 1-11 11" stroke="var(--amber)" stroke-width="4"/><text x="20" y="20" text-anchor="middle" font-size="13" font-weight="700" fill="var(--ink)">Q</text></svg>Using Q, W, E or R, the ring fills until the hero is free again. Hundred Fists (Q) also shows the ground it reaches</li>
<li><svg viewBox="0 0 30 30" aria-hidden="true"><circle cx="11" cy="15" r="7" stroke="var(--soft)"/><path d="M18 5a12 12 0 0 1 0 20" stroke="#5aaede" stroke-width="5"/></svg>Guarding with Perfect Counter (W). After a block the hero hits harder for a while, shown as +20%</li>
<li><svg viewBox="0 0 30 30" aria-hidden="true"><path d="M0 15L20 6V24z" fill="#ff7a1a"/><circle cx="20" cy="15" r="9" fill="#ff7a1a"/></svg>Dragon Kick (R), the dragon as wide as it hits. It fades where it ended</li>
<li><svg viewBox="0 0 30 30" aria-hidden="true"><rect x="1" y="11" width="28" height="8" fill="#111"/><rect x="2.5" y="12.5" width="14" height="5" fill="#fff"/><rect x="16.5" y="12.5" width="8" height="5" fill="#9fdcff"/></svg>Shield, the blue end of the HP bar</li>
<li><svg viewBox="0 0 30 30" aria-hidden="true"><path d="M6 6l18 18M24 6l-18 18" stroke="var(--dead)" stroke-width="5"/></svg>Dead, a grey cross</li>
<li><svg viewBox="0 0 30 30" aria-hidden="true"><rect x="2" y="7" width="26" height="16" fill="var(--forest)"/></svg>Forest</li>
<li><svg viewBox="0 0 30 30" aria-hidden="true"><rect x="2" y="7" width="26" height="16" fill="var(--wall)" stroke="var(--soft)"/></svg>Sight wall</li>
<li><svg viewBox="0 0 30 30" aria-hidden="true"><rect x="2" y="7" width="26" height="16" fill="var(--brush)"/></svg>Brush</li>
</ul>
<div class="about">
<h2>What is not real yet</h2>
<ul>
<li><b>Walls and forest do not stop heroes yet.</b> The map is only drawn under them, so a hero may cross it.</li>
<li>Cores (C), gates (G), camps and the pit are only marked. Nothing there fights, and the dead do not come back.</li>
<li>No minions or hidden enemies yet. The real camera will be tilted.</li>
<li>The follow view is 34 metres wide like the game, or 26 on a narrow screen. When zoomed out, heroes are drawn larger than they are. Their middle is always the exact place.</li>
</ul>
<h2>How exact it is</h2>
<p>The match runs at 30 ticks a second, and every tick is stored here, with the same positions as in the game. Between two ticks the page draws a smooth line. Paused, you see one exact tick. The tick is the number of ticks played so far, and a hit is listed at the first tick that shows it.</p>
<p>Rules %RULES%, seed %SEED%, checked before this page was made.</p>
<h2>Keys</h2>
<p><kbd>Space</kbd> play or pause. <kbd>←</kbd> <kbd>→</kbd> one tick. <kbd>↑</kbd> <kbd>↓</kbd> speed. <kbd>Home</kbd> <kbd>End</kbd> start and end. <kbd>F</kbd> change the view. <kbd>1</kbd> to <kbd>6</kbd> follow a hero.</p>
</div>
</main>
<script type="application/json" id="match">%MATCH%</script>
<script>
%SCRIPT%</script></body></html>

""";
    }
}
