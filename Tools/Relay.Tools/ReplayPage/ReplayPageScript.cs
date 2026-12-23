namespace Relay.Tools
{
    public static partial class ReplayPage
    {
        private const string Script = """
'use strict';
const byId = id => document.getElementById(id);
const match = JSON.parse(byId('match').textContent);
const last = match.ticks, perSecond = match.ticksPerSecond, map = match.map;
const heroes = unpack(match.track);
const canvas = byId('view'), pen = canvas.getContext('2d');
const slider = byId('slider'), rows = [...document.querySelectorAll('[data-hero]')];
const speeds = [0.5, 1, 2, 4];
const lessMotion = matchMedia('(prefers-reduced-motion: reduce)'), dark = matchMedia('(prefers-color-scheme: dark)');
const name = id => (id <= 3 ? 'Blue ' : 'Red ') + id;

// Where we are, in ticks. Between two ticks only while playing.
let place = 0, playing = false, speed = 1, followed = 0, before = 0;
let view = lessMotion.matches ? 'map' : 'follow';
let color = {}, wide = 0, high = 0;

// The other side of ReplayPage.Pack.
function unpack(text) {
  const raw = atob(text), names = ['x', 'y', 'facing', 'hp', 'order', 'orderTarget', 'aim', 'since', 'cast', 'castSince', 'guard', 'shield', 'bonus'];
  let at = 0;
  const number = () => {
    let value = 0, shift = 0, byte;
    do { byte = raw.charCodeAt(at++); value |= (byte & 127) << shift; shift += 7; } while (byte > 127);
    return value;
  };
  return match.heroes.map((def, seat) => {
    const hero = { def, seat, id: seat + 1, red: seat > 2 };
    names.forEach((column, c) => {
      const values = new Int32Array(last + 1);
      for (let i = 0; i <= last;) {
        const v = number();
        if (v === 0) i += number(); else values[i++] = v & 1 ? -(v + 1) / 2 : v / 2;
      }
      for (let sums = c < 2 ? 2 : 1; sums > 0; sums--)
        for (let i = 1; i <= last; i++) values[i] += values[i - 1];
      hero[column] = values;
    });
    return hero;
  });
}

// How many entries of a list, sorted by tick, are not after this tick.
function countUpTo(list, tick) {
  let low = 0, high = list.length;
  while (low < high) { const mid = (low + high) >> 1; if (list[mid][0] <= tick) low = mid + 1; else high = mid; }
  return low;
}

function spot(hero) {
  const k = Math.floor(place), n = Math.min(k + 1, last), f = place - k;
  let dx = hero.x[n] - hero.x[k], dy = hero.y[n] - hero.y[k], turn = hero.facing[n] - hero.facing[k];
  if (Math.hypot(dx, dy) > 1000) dx = dy = 0; // nobody walks that fast, so it was moved: do not slide
  turn = ((turn + 1800) % 3600 + 3600) % 3600 - 1800;
  return { x: hero.x[k] + dx * f, y: hero.y[k] + dy * f, angle: -(hero.facing[k] + turn * f) * Math.PI / 1800 };
}

function readColors() {
  const style = getComputedStyle(document.documentElement);
  for (const c of ['forest', 'ground', 'wall', 'brush', 'amber', 'blue', 'red', 'dead', 'ink']) color[c] = style.getPropertyValue('--' + c).trim();
}

// Millimetres to pixels, for the box of the page that this drawing fills.
function camera(cx, cy, scale, left, top, width, height) {
  return { scale, x: mm => left + width / 2 + (mm - cx) * scale, y: mm => top + height / 2 - (mm - cy) * scale };
}

function disc(cam, d) { pen.beginPath(); pen.arc(cam.x(d[0]), cam.y(d[1]), d[2] * cam.scale, 0, 7); }
function box(cam, r) { pen.fillRect(cam.x(r[0]), cam.y(r[3]), (r[2] - r[0]) * cam.scale, (r[3] - r[1]) * cam.scale); }

function drawMap(cam) {
  const edges = [-map.halfWidth, -map.halfHeight, map.halfWidth, map.halfHeight];
  pen.save();
  pen.beginPath();
  pen.rect(cam.x(edges[0]), cam.y(edges[3]), 2 * map.halfWidth * cam.scale, 2 * map.halfHeight * cam.scale);
  pen.clip();
  pen.fillStyle = color.forest; box(cam, edges);
  pen.fillStyle = pen.strokeStyle = color.ground; pen.lineCap = pen.lineJoin = 'round';
  for (const s of map.strips) {
    pen.lineWidth = s[0] * cam.scale;
    pen.beginPath();
    for (let i = 1; i < s.length; i += 2) pen.lineTo(cam.x(s[i]), cam.y(s[i + 1]));
    pen.stroke();
  }
  for (const d of map.discs) { disc(cam, d); pen.fill(); }
  pen.globalAlpha = 0.25;
  map.fountains.forEach((d, team) => { pen.fillStyle = team ? color.red : color.blue; disc(cam, d); pen.fill(); });
  pen.fillStyle = color.amber; disc(cam, map.pit); pen.fill();
  pen.globalAlpha = 1;
  pen.strokeStyle = color.amber; pen.lineWidth = Math.max(1, 200 * cam.scale); pen.setLineDash([1000 * cam.scale, 700 * cam.scale]);
  for (const d of map.camps) { disc(cam, d); pen.stroke(); }
  pen.setLineDash([]);
  pen.fillStyle = color.brush; for (const r of map.brush) box(cam, r);
  pen.fillStyle = color.wall; for (const r of map.walls) box(cam, r);
  map.structures.forEach((s, i) => {
    const d = s.slice(1), size = d[2] * cam.scale;
    pen.fillStyle = s[0] ? color.red : color.blue; disc(cam, d); pen.fill();
    pen.strokeStyle = '#fff'; pen.lineWidth = Math.max(1, size * 0.1);
    outline(cam.x(d[0]), cam.y(d[1]), size * 0.72, s[0]); pen.stroke();
    if (size > 9) write(i < 2 ? 'C' : 'G', cam.x(d[0]), cam.y(d[1]), size * 0.7, '#fff');
  });
  pen.restore();
  pen.strokeStyle = color.wall; pen.lineWidth = 2;
  pen.strokeRect(cam.x(edges[0]), cam.y(edges[3]), 2 * map.halfWidth * cam.scale, 2 * map.halfHeight * cam.scale);
}

// Blue is a circle and red a diamond, everywhere.
function outline(x, y, r, red) {
  pen.beginPath();
  if (!red) { pen.arc(x, y, r, 0, 7); return; }
  const d = r * 1.25;
  pen.moveTo(x, y - d); pen.lineTo(x + d, y); pen.lineTo(x, y + d); pen.lineTo(x - d, y); pen.closePath();
}

function write(text, x, y, size, fill, edge) {
  pen.font = '700 ' + size + 'px system-ui,sans-serif'; pen.textAlign = 'center'; pen.textBaseline = 'middle';
  if (edge) { pen.strokeStyle = edge; pen.lineWidth = 4; pen.lineJoin = 'round'; pen.strokeText(text, x, y); }
  pen.fillStyle = fill; pen.fillText(text, x, y);
}

// How large a hero is drawn, in pixels: true to scale, but never too small to see.
function sizeOf(hero, scale) { return Math.max(wide > 600 ? 12 : view === 'map' ? 8 : 10, hero.def.radius * scale); }

// Room around the map in pixels, so whoever stands on its edge is drawn whole: the HP bar, the facing and the rings.
function margin(scale) {
  const r = Math.max(...heroes.map(hero => sizeOf(hero, scale)));
  return Math.max(r * 1.25 + 14, r * 2 + 4);
}

const letters = ['', 'Q', 'W', 'E', 'R'], guardColor = '#9fdcff', castColor = '#ffc45c';

// A ring that fills until something happens.
function fillingRing(x, y, r, done) {
  pen.lineCap = 'butt';
  for (const [w, c] of [[7, '#111'], [4, castColor]]) {
    pen.strokeStyle = c; pen.lineWidth = w;
    pen.beginPath(); pen.arc(x, y, r, -Math.PI / 2, -Math.PI / 2 + Math.min(1, done) * 2 * Math.PI); pen.stroke();
  }
}

// The button that is in use: the ring until the hero is free again, the letter, and for fists the ground they reach.
function drawAbility(cam, hero, s, x, y, r) {
  const k = Math.floor(place), slot = hero.cast[k], guard = hero.guard[k];
  if (slot) {
    const ability = hero.def.abilities[slot - 1], half = ability.half * Math.PI / 180;
    if (ability.reach) {
      pen.globalAlpha = 0.3; pen.fillStyle = castColor;
      pen.beginPath(); pen.moveTo(x, y); pen.arc(x, y, ability.reach * cam.scale, s.angle - half, s.angle + half); pen.closePath(); pen.fill();
      pen.globalAlpha = 1;
    }
    fillingRing(x, y, r * 1.25 + 5, (place - hero.castSince[k]) / Math.max(1, ability.lock));
  }
  if (guard) {
    const angle = -(guard - 1) * Math.PI / 1800, half = hero.def.abilities[1].half * Math.PI / 180;
    for (const [w, c] of [[9, '#111'], [6, guardColor]]) {
      pen.strokeStyle = c; pen.lineWidth = w; pen.lineCap = 'butt';
      pen.beginPath(); pen.arc(x, y, r * 1.6 + 6, angle - half, angle + half); pen.stroke();
    }
  }
  const letter = guard ? 'W' : letters[slot];
  if (letter) write(letter, x - r * 1.9 - 10, y, 18, guard ? guardColor : castColor, '#111');
  if (hero.bonus[k]) write('+' + hero.bonus[k] / 100 + '%', x, hero.red ? y + r * 1.25 + 23 : y - r * 1.25 - 21, 12, guardColor, '#111');
}

// The dragon: as wide as it hits, with a tail. Where it ended it fades out, or one from close by would never be seen.
function drawShots(cam) {
  const fade = 8 * Math.max(1, speed);
  for (const [first, owner, width, x0, y0, end, x1, y1] of match.shots) {
    if (place < first || place >= end + fade) continue;
    const part = end > first ? Math.min(1, (place - first) / (end - first)) : 1;
    const x = cam.x(x0 + part * (x1 - x0)), y = cam.y(y0 + part * (y1 - y0)), r = width / 2 * cam.scale;
    const from = heroes[owner - 1], tail = from.facing[first] * Math.PI / 1800;
    pen.globalAlpha = place < end ? 0.85 : 0.6 * (1 - (place - end) / fade);
    pen.fillStyle = '#ff7a1a'; pen.strokeStyle = from.red ? color.red : color.blue; pen.lineWidth = 3;
    pen.beginPath(); pen.moveTo(x - r * 3 * Math.cos(tail), y + r * 3 * Math.sin(tail));
    pen.lineTo(x + r * Math.sin(tail), y + r * Math.cos(tail)); pen.lineTo(x - r * Math.sin(tail), y - r * Math.cos(tail)); pen.closePath(); pen.fill();
    pen.beginPath(); pen.arc(x, y, r, 0, 7); pen.fill(); pen.stroke();
    pen.globalAlpha = 1;
  }
}

function drawHeroes(cam, spots) {
  const k = Math.floor(place), size = hero => sizeOf(hero, cam.scale);
  // The dead lie under the living.
  for (const hero of heroes) {
    if (hero.hp[k] > 0) continue;
    const s = spots[hero.seat], x = cam.x(s.x), y = cam.y(s.y), r = size(hero) * 0.7;
    for (const [w, c] of [[r * 0.75, '#fff'], [r * 0.45, color.dead]]) {
      pen.strokeStyle = c; pen.lineWidth = w; pen.lineCap = 'round';
      pen.beginPath(); pen.moveTo(x - r, y - r); pen.lineTo(x + r, y + r); pen.moveTo(x + r, y - r); pen.lineTo(x - r, y + r); pen.stroke();
    }
    write(String(hero.id), x, y + r * 2, 12, '#fff', '#111');
  }
  drawShots(cam);
  const living = heroes.filter(hero => hero.hp[k] > 0);
  // Arrows, rings, lines and HP first, so they never cover the shape of someone who stands close.
  for (const hero of living) {
    const s = spots[hero.seat], x = cam.x(s.x), y = cam.y(s.y), r = size(hero);
    if (hero.aim[k]) {
      // A thin line to the target and a ring that fills until the strike.
      const t = spots[hero.aim[k] - 1], done = (place - hero.since[k]) / Math.max(1, hero.def.windup);
      pen.strokeStyle = color.amber; pen.lineWidth = 2; pen.setLineDash([5, 4]);
      pen.beginPath(); pen.moveTo(x, y); pen.lineTo(cam.x(t.x), cam.y(t.y)); pen.stroke(); pen.setLineDash([]);
      fillingRing(x, y, r * 1.25 + 5, done);
    }
    drawAbility(cam, hero, s, x, y, r);
    // The arrow for the facing sits just outside the shape.
    pen.save(); pen.translate(x, y); pen.rotate(s.angle);
    pen.beginPath(); pen.moveTo(r * 1.75, 0); pen.lineTo(r * 1.1, -r * 0.55); pen.lineTo(r * 1.1, r * 0.55); pen.closePath();
    pen.fillStyle = '#fff'; pen.strokeStyle = '#111'; pen.lineWidth = 1.5; pen.lineJoin = 'round'; pen.fill(); pen.stroke();
    pen.restore();
    // Blue has its HP above and red below, so two who fight do not cover each other's.
    const w = Math.max(24, r * 2.2), top = hero.red ? y + r * 1.25 + 7 : y - r * 1.25 - 11, shield = hero.shield[k];
    const full = hero.hp[k] / Math.max(hero.def.maxHp, hero.hp[k] + shield);
    pen.fillStyle = '#111'; pen.fillRect(x - w / 2 - 1, top - 1, w + 2, 7);
    pen.fillStyle = '#fff'; pen.fillRect(x - w / 2, top, w * full, 5);
    if (shield) { pen.fillStyle = guardColor; pen.fillRect(x - w / 2 + w * full, top, w * full * shield / hero.hp[k], 5); }
  }
  for (const hero of living) {
    const s = spots[hero.seat], x = cam.x(s.x), y = cam.y(s.y), r = size(hero);
    outline(x, y, r, hero.red);
    pen.fillStyle = hero.red ? color.red : color.blue; pen.fill(); pen.strokeStyle = '#fff'; pen.lineWidth = 2; pen.stroke();
    write(String(hero.id), x, y + 0.5, r * 1.15, '#fff');
    if (view === 'follow' && hero.seat === followed) {
      pen.strokeStyle = color.ink; pen.lineWidth = 1.5; pen.setLineDash([3, 4]); pen.beginPath(); pen.arc(x, y, r * 1.9 + 3, 0, 7); pen.stroke(); pen.setLineDash([]);
    }
  }
  drawHits(cam, spots, size);
}

// The numbers are those of SimEventKind.
const kinds = { damage: 3, miss: 4, castStarted: 5, castCancelled: 7, blocked: 8, shieldGained: 9, shieldDamaged: 10, status: 11, executed: 12 };
const statuses = ['', 'slowed', 'rooted', 'stunned'];

// The few words next to who was hit. Empty for what is only in the list.
function mark(kind, amount) {
  return {
    [kinds.damage]: '−' + amount, [kinds.miss]: 'miss', [kinds.blocked]: 'blocked', [kinds.executed]: 'finished −' + amount,
    [kinds.shieldGained]: '+' + amount + ' shield', [kinds.shieldDamaged]: '−' + amount + ' shield', [kinds.status]: statuses[amount],
  }[kind] || '';
}

// Right of a hero, or left of it when there is no room. Always whole, however long it is.
function writeBeside(text, x, y, away, size) {
  pen.font = '700 ' + size + 'px system-ui,sans-serif';
  const half = pen.measureText(text).width / 2, room = half + 3;
  const at = x + away + 2 * half > wide - 3 ? x - away - half : x + away + half;
  write(text, Math.max(room, Math.min(wide - room, at)), Math.max(size, Math.min(high - size, y)), size, '#fff', '#111');
}

// A ring around who lost HP, and what happened in a few words. With less motion both stand still. It never fills the screen.
function drawHits(cam, spots, size) {
  const window = 12 * Math.max(1, speed), k = Math.floor(place), above = {}, ringed = {};
  for (let i = countUpTo(match.hits, k) - 1; i >= 0 && place - match.hits[i][0] < window; i--) {
    const [tick, , target, amount, , kind] = match.hits[i], text = mark(kind, amount);
    if (!text) continue;
    const s = spots[target - 1], r = size(heroes[target - 1]);
    const x = cam.x(s.x), y = cam.y(s.y), age = (place - tick) / window, still = lessMotion.matches;
    // A followed hero can be far from the others. What nobody sees gets no words at the edge either.
    if (x < -r || x > wide + r || y < -r || y > high + r) continue;
    const line = above[target] = (above[target] || 0) + 1;
    pen.globalAlpha = still ? 1 : 1 - age * age;
    if ((kind === kinds.damage || kind === kinds.executed) && !ringed[target]) {
      ringed[target] = true;
      const ring = r * (still ? 1.6 : 1.3 + 0.7 * age);
      for (const [w, c] of [[5, '#111'], [2.5, '#fff']]) { pen.strokeStyle = c; pen.lineWidth = w; pen.beginPath(); pen.arc(x, y, ring, 0, 7); pen.stroke(); }
    }
    // Several lines go up from the hero, or down where the top of the picture is near.
    writeBeside(text, x, y + (y < 90 ? 1 : -1) * (15 * (line - 1) + (still ? 0 : 10 * age)), r * 1.9 + 6, 14);
    pen.globalAlpha = 1;
  }
}

function draw() {
  const spots = heroes.map(spot), ratio = canvas.width / wide;
  pen.setTransform(ratio, 0, 0, ratio, 0, 0);
  pen.fillStyle = color.forest; pen.fillRect(0, 0, wide, high);
  const whole = room => Math.min((wide - 2 * room) / (2 * map.halfWidth), (high - 2 * room) / (2 * map.halfHeight));
  if (view === 'map') {
    const cam = camera(0, 0, whole(margin(whole(0))), 0, 0, wide, high);
    drawMap(cam); drawHeroes(cam, spots);
    return;
  }
  // As wide as the game: 34 m, and on a narrow screen its closest zoom of 26 m. The view stops just past the edge of the map.
  const scale = wide / (wide > 600 ? 34000 : 26000), s = spots[followed], room = margin(scale) / scale;
  const seenX = wide / scale / 2, seenY = high / scale / 2, endX = map.halfWidth + room, endY = map.halfHeight + room;
  const inside = (at, most) => Math.max(-most, Math.min(most, at));
  const cx = inside(s.x, endX - seenX), cy = inside(s.y, endY - seenY);
  const cam = camera(cx, cy, scale, 0, 0, wide, high);
  drawMap(cam); drawHeroes(cam, spots);

  // The small map is at the top, on the side away from the hero's own base. Where someone on the edge of the map could be
  // under it, it goes to the other side.
  const w = Math.min(230, wide * 0.36), h = w * map.halfHeight / map.halfWidth;
  const onRight = cx - seenX < -endX + 2 * room || followed < 3 && cx + seenX <= endX - 2 * room;
  const left = onRight ? wide - w - 8 : 8, top = cy + seenY > endY - 2 * room ? high - h - 8 : 8;
  const small = camera(0, 0, w / (2 * map.halfWidth), left, top, w, h);
  pen.fillStyle = '#fff'; pen.fillRect(left - 2, top - 2, w + 4, h + 4);
  drawMap(small);
  pen.strokeStyle = '#fff'; pen.lineWidth = 1.5;
  pen.strokeRect(small.x(cx) - wide / scale * small.scale / 2, small.y(cy) - high / scale * small.scale / 2, wide / scale * small.scale, high / scale * small.scale);
  for (const hero of heroes) {
    if (hero.hp[Math.floor(place)] <= 0) continue;
    outline(small.x(spots[hero.seat].x), small.y(spots[hero.seat].y), 4, hero.red);
    pen.fillStyle = hero.red ? color.red : color.blue; pen.fill(); pen.strokeStyle = '#fff'; pen.lineWidth = 1.5; pen.stroke();
  }
}

const time = tick => {
  const tenths = Math.floor(tick * 10 / perSecond);
  return Math.floor(tenths / 600) + ':' + String(Math.floor(tenths / 10) % 60).padStart(2, '0') + '.' + tenths % 10;
};

function doing(hero, k) {
  if (hero.hp[k] <= 0) return 'Dead';
  if (hero.cast[k]) return 'Using ' + letters[hero.cast[k]];
  if (hero.guard[k]) return 'Guarding with W';
  if (hero.aim[k]) return 'Striking at ' + name(hero.aim[k]);
  if (hero.order[k] === 2) return 'Attacking ' + name(hero.orderTarget[k]);
  return ['Standing', 'Walking', '', 'Holding'][hero.order[k]];
}

// One line of the list. Whoever did it comes first.
function say([, source, target, amount, lethal, kind]) {
  const who = name(source), whom = name(target);
  return {
    [kinds.damage]: who + (lethal ? ' killed ' : ' hit ') + whom + ', −' + amount + ' HP',
    [kinds.miss]: who + ' missed ' + whom,
    [kinds.castStarted]: who + ' used ' + letters[amount + 1],
    [kinds.castCancelled]: who + "'s " + letters[amount + 1] + (amount === 1 ? ' ended early' : ' was stopped'),
    [kinds.blocked]: whom + ' blocked ' + who + ', ' + amount + ' damage',
    [kinds.shieldGained]: whom + ' got a shield of ' + amount,
    [kinds.shieldDamaged]: whom + "'s shield took " + amount + ' from ' + who,
    [kinds.status]: who + ' ' + statuses[amount] + ' ' + whom,
    [kinds.executed]: who + ' finished off ' + whom + ', −' + amount + ' HP',
  }[kind];
}

const reasons = ['', 'unknown order', 'no such target', 'the target is an ally', 'outside the map', 'too many orders'];
const shown = {};
function put(key, value, change) { if (shown[key] !== value) { shown[key] = value; change(value); } }

function tell() {
  const k = Math.floor(place);
  put('tick', k, () => {
    byId('clock').textContent = time(k);
    byId('tick').textContent = 'Tick ' + k + ' of ' + last;
    slider.value = k;
    slider.setAttribute('aria-valuetext', time(k) + ', tick ' + k);
  });
  heroes.forEach((hero, i) => {
    const row = rows[i];
    put('hp' + i, hero.hp[k] + '+' + hero.shield[k], () => {
      const hp = hero.hp[k];
      row.querySelector('.hp').textContent = hp + ' HP' + (hero.shield[k] ? ' +' + hero.shield[k] : '');
      row.querySelector('.bar i').style.width = 100 * hp / hero.def.maxHp + '%';
      row.classList.toggle('dead', hp <= 0);
    });
    put('doing' + i, doing(hero, k), text => row.querySelector('.doing').textContent = text);
  });
  put('hits', countUpTo(match.hits, k), count => {
    const list = match.hits.slice(Math.max(0, count - 8), count).reverse().map(hit => {
      const item = document.createElement('li'), when = document.createElement('time');
      when.textContent = time(hit[0]);
      item.append(when, say(hit));
      return item;
    });
    if (!list.length) { const none = document.createElement('li'); none.textContent = 'None so far'; list.push(none); }
    byId('hits').replaceChildren(...list);
  });
  put('refused', countUpTo(match.refusals, k), count => {
    const r = match.refusals[count - 1];
    byId('refused').textContent = r ? 'Last refused order: ' + name(r[1] + 1) + ' at ' + time(r[0]) + ', ' + reasons[r[2]] : '';
  });
  put('playing', playing, () => {
    byId('play').querySelector('span').textContent = playing ? 'Pause' : 'Play';
    byId('play').querySelector('path').setAttribute('d', playing ? 'M4 2h4v16H4zM12 2h4v16h-4z' : 'M5 2l12 8-12 8z');
  });
  put('speed', speed, () => document.querySelectorAll('[data-speed]').forEach(b => b.setAttribute('aria-pressed', Number(b.dataset.speed) === speed)));
  put('view', view + followed, () => {
    document.querySelectorAll('[data-view]').forEach(b => b.setAttribute('aria-pressed', b.dataset.view === view));
    rows.forEach((row, i) => row.setAttribute('aria-pressed', view === 'follow' && i === followed));
    byId('followed').textContent = name(followed + 1);
  });
}

function show() { tell(); draw(); }

function frame(now) {
  if (!playing) return;
  // A tab that was away goes on where it was.
  place = Math.min(last, place + Math.min(250, Math.max(0, now - before)) / 1000 * perSecond * speed);
  before = now;
  if (place >= last) playing = false;
  show();
  if (playing) requestAnimationFrame(frame);
}

function play(on) {
  if (on === playing) return;
  playing = on;
  if (on) {
    if (place >= last) place = 0;
    before = performance.now();
    requestAnimationFrame(frame);
  } else place = Math.floor(place); // paused is always one exact tick
  show();
}
function go(tick) { play(false); place = Math.max(0, Math.min(last, tick)); show(); }
function look(at, hero) { view = at; if (hero !== undefined) followed = hero; show(); }

byId('play').onclick = canvas.onclick = () => play(!playing);
byId('back').onclick = () => go(Math.floor(place) - 1);
byId('next').onclick = () => go(Math.floor(place) + 1);
// Dragging goes on playing from the new place, if it was playing.
slider.oninput = () => { place = Number(slider.value); show(); };
document.querySelectorAll('[data-speed]').forEach(b => b.onclick = () => { speed = Number(b.dataset.speed); show(); });
document.querySelectorAll('[data-view]').forEach(b => b.onclick = () => look(b.dataset.view));
rows.forEach((row, i) => row.onclick = () => look('follow', i));

document.addEventListener('keydown', e => {
  if (e.ctrlKey || e.metaKey || e.altKey) return;
  const faster = by => { speed = speeds[Math.max(0, Math.min(3, speeds.indexOf(speed) + by))]; show(); };
  const keys = {
    ' ': () => play(!playing), ArrowLeft: () => go(Math.floor(place) - 1), ArrowRight: () => go(Math.floor(place) + 1),
    ArrowUp: () => faster(1), ArrowDown: () => faster(-1), Home: () => go(0), End: () => go(last),
    f: () => look(view === 'map' ? 'follow' : 'map'),
  };
  const key = e.key.length === 1 ? e.key.toLowerCase() : e.key;
  // Space on a focused button presses that button.
  if (key === ' ' && e.target.closest('button')) return;
  if (key >= '1' && key <= '6') look('follow', key - 1);
  else if (Object.hasOwn(keys, key)) keys[key]();
  else return;
  e.preventDefault();
});

for (const [tick, , , , lethal] of match.hits) {
  if (!lethal) continue;
  const mark = document.createElement('i');
  mark.textContent = '×'; mark.style.left = 100 * tick / last + '%';
  byId('deaths').append(mark);
}

function fit() {
  const size = canvas.getBoundingClientRect(), ratio = Math.min(3, devicePixelRatio || 1);
  wide = Math.max(1, size.width); high = Math.max(1, size.height);
  canvas.width = Math.round(wide * ratio); canvas.height = Math.round(high * ratio);
  show();
}
dark.addEventListener('change', () => { readColors(); show(); });
lessMotion.addEventListener('change', show);
readColors();
new ResizeObserver(fit).observe(canvas);
fit();

""";
    }
}
