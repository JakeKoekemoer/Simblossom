// Design proposals for the mines (10 Dec 2026): one crescent rock face per mine, one ore per mine, in the game's own style
// (flat fills, warm ink outline #5A4334, a darker side on everything that has one). Writes design/mines/*.svg (the pictures on
// the design project) and, from the same drawings, the approved stone and iron art the game loads (assets/); copper and gold are design only. Existing props (trees, bushes, weeds) are inlined from assets/ so the scenes match what ships.
//   node scripts/art/gen-mines.js
const fs = require('fs');
const path = require('path');
const root = path.resolve(__dirname, '..', '..');
const out = path.join(root, 'design', 'mines');
fs.mkdirSync(out, { recursive: true });

const INK = '#5A4334';
const n = v => Math.round(v * 10) / 10;
let seed = 1;
const rnd = () => (seed = (seed * 48271) % 2147483647) / 2147483647;
const jit = a => (rnd() - 0.5) * 2 * a;

const attrs = (fill, w) => `fill="${fill}" stroke="${w ? INK : 'none'}" stroke-width="${w}" stroke-linejoin="round" stroke-linecap="round"`;
const poly = (pts, fill, w = 3) => `<path d="M${pts.map(p => `${n(p[0])} ${n(p[1])}`).join('L')}Z" ${attrs(fill, w)}/>`;
const pathd = (d, fill, w = 3) => `<path d="${d}" ${attrs(fill, w)}/>`;
const line = (d, colour, w) => `<path d="${d}" fill="none" stroke="${colour}" stroke-width="${w}" stroke-linejoin="round" stroke-linecap="round"/>`;
const circle = (x, y, r, fill, w = 3) => `<circle cx="${n(x)}" cy="${n(y)}" r="${n(r)}" ${attrs(fill, w)}/>`;
const shadow = (x, y, rx, ry) => `<ellipse cx="${n(x)}" cy="${n(y)}" rx="${rx}" ry="${ry}" fill="#000000" fill-opacity="0.12"/>`;
const at = (x, y, s, body) => `<g transform="translate(${n(x)} ${n(y)}) scale(${s})">${body}</g>`;
const prop = (name, x, y, s) => {
  const svg = fs.readFileSync(path.join(root, 'assets', 'props', name + '.svg'), 'utf8');
  return at(x, y, s, svg.slice(svg.indexOf('>') + 1, svg.lastIndexOf('</svg>')).replace('<defs></defs>', ''));
};

// ---- Each mine: its one ore, drawn with its own SHAPE as well as its colour (colour is never the only cue). ----
const MINES = {
  stone: {
    name: 'Old quarry', ore: 'Stone', ground: '#CDB78F', path: '#C0A77C', rock: ['#C2B49B', '#D3C7B0', '#A8997F'], moss: '#9DB872',
    main: '#D9CFBB', light: '#EEE7D8', dark: '#AFA28C',
  },
  copper: {
    name: 'Copper mine', ore: 'Copper', ground: '#C99C6B', path: '#BB8C5C', rock: ['#B3A08C', '#C6B5A1', '#968371'], moss: '#8FAE66',
    main: '#C8713F', light: '#EBA774', dark: '#9C522C',
  },
  iron: {
    name: 'Iron mine', ore: 'Iron', ground: '#BFA27C', path: '#B0926C', rock: ['#A39C98', '#B8B1AC', '#847D7A'], moss: '#86A668',
    main: '#6F7A88', light: '#B9C3CE', dark: '#4F5864',
  },
  gold: {
    name: 'Gold mine', ore: 'Gold', ground: '#CEA568', path: '#BF955A', rock: ['#B7A590', '#CBBAA4', '#99876F'], moss: '#93B063',
    main: '#EAB93C', light: '#FBE28E', dark: '#C08F22',
  },
};

/** One lump of the ore, centred on x,y, about 2r wide. */
function nugget(m, key, x, y, r) {
  if (key === 'copper') { // knobbly rounded nuggets
    return pathd(`M${n(x - r)} ${n(y + r * 0.35)} q${n(-r * 0.1)} ${n(-r)} ${n(r * 0.7)} ${n(-r * 1.05)} q${n(r * 0.35)} ${n(-r * 0.55)} ${n(r * 0.8)} ${n(-r * 0.05)} q${n(r * 0.8)} ${n(r * 0.1)} ${n(r * 0.5)} ${n(r * 0.95)} q${n(r * 0.1)} ${n(r * 0.7)} ${n(-r * 0.9)} ${n(r * 0.65)} q${n(-r)} ${n(r * 0.15)} ${n(-r * 1.1)} ${n(-r * 0.5)} Z`, m.main, 2.5)
      + circle(x - r * 0.25, y - r * 0.3, r * 0.22, m.light, 0) + circle(x + r * 0.35, y + r * 0.2, r * 0.14, m.dark, 0);
  }
  if (key === 'iron') { // square-cut blocks with a bright edge and rust flecks
    return poly([[x - r, y - r * 0.35], [x - r * 0.35, y - r], [x + r * 0.9, y - r * 0.7], [x + r, y + r * 0.45], [x + r * 0.25, y + r], [x - r * 0.9, y + r * 0.6]], m.main, 2.5)
      + poly([[x - r * 0.8, y - r * 0.3], [x - r * 0.3, y - r * 0.8], [x + r * 0.7, y - r * 0.55], [x + r * 0.05, y - r * 0.1]], m.light, 0)
      + circle(x + r * 0.4, y + r * 0.3, r * 0.17, '#B5653F', 0) + circle(x - r * 0.35, y + r * 0.35, r * 0.11, '#B5653F', 0);
  }
  if (key === 'gold') { // pointed crystals with a sparkle
    return poly([[x, y - r * 1.25], [x + r * 0.85, y - r * 0.2], [x + r * 0.45, y + r * 0.85], [x - r * 0.45, y + r * 0.85], [x - r * 0.85, y - r * 0.2]], m.main, 2.5)
      + poly([[x, y - r * 1.05], [x - r * 0.6, y - r * 0.2], [x - r * 0.1, y + r * 0.1]], m.light, 0)
      + line(`M${n(x + r * 0.75)} ${n(y - r * 1.15)} v${n(r * 0.6)} M${n(x + r * 0.45)} ${n(y - r * 0.85)} h${n(r * 0.6)}`, '#FFF6CF', 2);
  }
  // stone: flat pale slabs
  return pathd(`M${n(x - r)} ${n(y + r * 0.5)} q0 ${n(-r * 1.2)} ${n(r * 0.9)} ${n(-r * 1.2)} q${n(r * 1.1)} ${n(-r * 0.1)} ${n(r * 1.1)} ${n(r * 0.9)} q0 ${n(r * 0.35)} ${n(-r * 0.4)} ${n(r * 0.35)} Z`, m.main, 2.5)
    + line(`M${n(x - r * 0.5)} ${n(y - r * 0.25)} q${n(r * 0.4)} ${n(-r * 0.3)} ${n(r * 0.8)} 0`, m.dark, 1.8);
}

/** A seam of the ore showing in the rock face. */
function vein(m, key, x, y, s = 1) {
  const spots = [[-24, 8, 15], [2, -14, 18], [24, 10, 13], [-2, 18, 12], [-20, -16, 9], [26, -14, 8]];
  return pathd(`M${n(x - 48 * s)} ${n(y + 6 * s)} q${n(8 * s)} ${n(-48 * s)} ${n(48 * s)} ${n(-42 * s)} q${n(46 * s)} ${n(2 * s)} ${n(46 * s)} ${n(36 * s)} q0 ${n(34 * s)} ${n(-46 * s)} ${n(36 * s)} q${n(-46 * s)} ${n(2 * s)} ${n(-48 * s)} ${n(-30 * s)} Z`, m.rock[2], 0)
    + spots.map(p => nugget(m, key, x + p[0] * s, y + p[1] * s, p[2] * s)).join('');
}

/** A rock the farmer breaks: full of ore, or spent for the day (smaller, no ore). Anchor = where it meets the ground. */
function node(m, key, x, y, spent = false) {
  const k = spent ? 0.62 : 1;
  let s = shadow(x + 4, y + 2, 46 * k, 11 * k);
  s += pathd(`M${n(x - 40 * k)} ${n(y)} q${n(-6 * k)} ${n(-34 * k)} ${n(22 * k)} ${n(-46 * k)} q${n(30 * k)} ${n(-14 * k)} ${n(52 * k)} ${n(8 * k)} q${n(18 * k)} ${n(18 * k)} ${n(4 * k)} ${n(38 * k)} Z`, m.rock[0], 3);
  s += pathd(`M${n(x + 16 * k)} ${n(y)} q${n(4 * k)} ${n(-38 * k)} ${n(-6 * k)} ${n(-46 * k)} q${n(40 * k)} ${n(14 * k)} ${n(28 * k)} ${n(46 * k)} Z`, m.rock[2], 0);
  s += line(`M${n(x - 22 * k)} ${n(y - 30 * k)} q${n(14 * k)} ${n(-12 * k)} ${n(30 * k)} ${n(-4 * k)}`, m.rock[1], 2.5);
  if (!spent) s += nugget(m, key, x - 16, y - 18, 12) + nugget(m, key, x + 8, y - 32, 13) + nugget(m, key, x + 22, y - 10, 9);
  else s += line(`M${n(x - 6)} ${n(y - 22)} l7 8 l-4 7 l8 8`, INK, 2);
  s += line(`M${n(x - 44 * k)} ${n(y + 2)} l-5 -9 M${n(x - 41 * k)} ${n(y + 2)} v-12 M${n(x - 38 * k)} ${n(y + 2)} l5 -9`, '#7C9A5A', 2);
  return s;
}

/** One block of the cliff: a faceted front, a darker right side, a lighter top with moss on it. */
function block(m, cx, base, w, h) {
  const l = cx - w / 2, r = cx + w / 2, t = base - h;
  const a = [l + jit(5), base + jit(4)], b = [l + 4 + jit(6), t + 22 + jit(8)], c = [l + w * 0.28 + jit(8), t + jit(6)],
    d = [r - w * 0.2 + jit(8), t + 3 + jit(6)], e = [r + jit(5), t + 26 + jit(8)], f = [r + 2 + jit(5), base + jit(4)];
  let s = poly([a, b, c, d, e, f], m.rock[0], 3);
  s += poly([[d[0] - 4, d[1] + 20], e, f, [r - w * 0.28, f[1]]], m.rock[2], 0);
  s += poly([b, c, d, e, [d[0] - 6, d[1] + 22], [c[0] + 4, c[1] + 24]], m.rock[1], 2.2);
  s += line(`M${n(l + w * 0.2)} ${n(base - h * 0.4)} l${n(w * 0.16)} ${n(5 + jit(4))} M${n(l + w * 0.52)} ${n(base - h * 0.22)} l${n(4 + jit(3))} ${n(h * 0.14)}`, m.rock[2], 2.2);
  if (rnd() > 0.35) s += pathd(`M${n(b[0] + 4)} ${n(b[1] - 4)} Q${n(c[0])} ${n(c[1] - 9)} ${n((c[0] + d[0]) / 2)} ${n(c[1] - 4)} Q${n(d[0] + 6)} ${n(d[1] - 6)} ${n(e[0] - 8)} ${n(e[1] - 12)} q-8 12 -18 4 q-8 10 -18 2 q-10 8 -18 0 q-10 6 -14 -6 Z`, m.moss, 2.2);
  return s;
}

/** The crescent: an upper row behind, then the face itself, farthest first so nearer rocks overlap. */
function cliff(m) {
  const cx = 480, cy = 430, rx = 372, ry = 232;
  const row = (from, to, step, lift, hBase, hRise, wBase) => {
    const blocks = [];
    for (let deg = from; deg <= to + 0.1; deg += step) {
      const a = deg * Math.PI / 180, up = -Math.sin(a);
      blocks.push({ x: cx + rx * Math.cos(a), y: cy + ry * Math.sin(a) - lift, w: wBase + jit(14), h: hBase + hRise * up + jit(12) });
    }
    return blocks.sort((p, q) => p.y - q.y).map(b => block(m, b.x, b.y, b.w, b.h)).join('');
  };
  return row(212, 328, 14.5, 62, 62, 52, 104) + row(182, 358, 11, 0, 62, 80, 94);
}

const bush = (x, y, s) => prop('hedge_bush', x, y, s);
const flowers = (x, y) => [['#B9A7D6', -14, -6], ['#FBF5E8', 0, -16], ['#F3D27A', 14, -4]]
  .map(f => line(`M${x + f[1]} ${y + 8} v${f[2] - 8}`, '#5E8050', 2.5) + circle(x + f[1], y + f[2], 6.5, f[0], 2.2) + circle(x + f[1], y + f[2], 1.8, '#C08F22', 0)).join('');
const pebble = (m, x, y, r) => pathd(`M${x - r} ${y} q0 ${-r} ${r} ${-r} q${r} 0 ${r} ${r} Z`, m.rock[1], 2);

function crate(x, y) { // front, side, lid
  return shadow(x + 8, y + 2, 36, 9)
    + poly([[x - 28, y - 40], [x + 6, y - 32], [x + 6, y], [x - 28, y - 8]], '#A8805A')
    + poly([[x + 6, y - 32], [x + 30, y - 44], [x + 30, y - 12], [x + 6, y]], '#8E6C4D')
    + poly([[x - 28, y - 40], [x - 4, y - 52], [x + 30, y - 44], [x + 6, y - 32]], '#C09A70')
    + line(`M${x - 24} ${y - 32} L${x + 2} ${y - 5} M${x + 10} ${y - 8} L${x + 26} ${y - 38}`, '#6B4A36', 2);
}
function barrel(x, y) {
  return shadow(x + 6, y + 2, 28, 8)
    + pathd(`M${x - 22} ${y - 46} L${x - 22} ${y - 6} q22 14 44 0 L${x + 22} ${y - 46} Z`, '#A8805A')
    + pathd(`M${x + 8} ${y - 40} L${x + 8} ${y + 1} q8 -2 14 -7 L${x + 22} ${y - 46} Z`, '#8E6C4D', 0)
    + `<ellipse cx="${x}" cy="${y - 46}" rx="22" ry="9" ${attrs('#C09A70', 3)}/>`
    + line(`M${x - 22} ${y - 34} q22 13 44 0 M${x - 22} ${y - 16} q22 13 44 0`, '#6B4A36', 3);
}
function lantern(x, y) { // hanging from y
  return `<circle cx="${x}" cy="${y + 28}" r="44" fill="#F6D788" fill-opacity="0.28"/>`
    + `<circle cx="${x}" cy="${y + 28}" r="26" fill="#F6D788" fill-opacity="0.35"/>`
    + line(`M${x} ${y} v12`, INK, 3)
    + poly([[x - 13, y + 18], [x, y + 9], [x + 13, y + 18]], '#6B4A36')
    + poly([[x - 11, y + 18], [x + 11, y + 18], [x + 9, y + 42], [x - 9, y + 42]], '#F6D788')
    + line(`M${x} ${y + 20} v20`, '#C08F22', 2.2)
    + poly([[x - 11, y + 42], [x + 11, y + 42], [x + 8, y + 48], [x - 8, y + 48]], '#6B4A36');
}
function post(x, y, h, w = 18) {
  return poly([[x - w / 2, y], [x - w / 2, y - h], [x + w / 6, y - h], [x + w / 6, y]], '#A8805A')
    + poly([[x + w / 6, y], [x + w / 6, y - h], [x + w / 2, y - h - 5], [x + w / 2, y - 5]], '#8E6C4D');
}
/** The tunnel: a dark mouth, two posts, braces, a lintel and a lantern. Anchor = the middle of the sill. */
function entrance(m, key, x, y) {
  let s = pathd(`M${x - 78} ${y} L${x - 74} ${y - 96} Q${x - 66} ${y - 138} ${x} ${y - 140} Q${x + 70} ${y - 138} ${x + 76} ${y - 92} L${x + 80} ${y + 12} Z`, '#3D2D24');
  s += pathd(`M${x - 44} ${y + 2} L${x - 40} ${y - 74} Q${x - 30} ${y - 100} ${x + 6} ${y - 100} Q${x + 40} ${y - 96} ${x + 44} ${y - 66} L${x + 48} ${y + 8} Z`, '#2A1E18', 0);
  s += nugget(m, key, x - 28, y - 34, 8) + nugget(m, key, x + 34, y - 52, 7);
  s += post(x - 76, y + 2, 112) + post(x + 76, y + 14, 112);
  s += poly([[x - 68, y - 84], [x - 40, y - 108], [x - 32, y - 100], [x - 68, y - 68]], '#8E6C4D');
  s += poly([[x + 68, y - 72], [x + 40, y - 100], [x + 32, y - 92], [x + 68, y - 56]], '#8E6C4D');
  s += poly([[x - 100, y - 126], [x + 98, y - 114], [x + 98, y - 92], [x - 100, y - 104]], '#A8805A');
  s += poly([[x - 100, y - 126], [x - 90, y - 136], [x + 108, y - 124], [x + 98, y - 114]], '#C09A70');
  s += poly([[x + 98, y - 114], [x + 108, y - 124], [x + 108, y - 102], [x + 98, y - 92]], '#8E6C4D');
  s += [[x - 82, y - 114], [x + 80, y - 104]].map(p => circle(p[0], p[1], 4, '#E8B83E', 2)).join('');
  s += line(`M${x - 60} ${y - 116} q30 5 60 4 M${x + 12} ${y - 105} q24 4 52 3`, '#6B4A36', 2);
  return s + lantern(x - 4, y - 102);
}
/** The quarry has no tunnel: a timber derrick lifts blocks off the stepped face. */
// A squared, dressed block: no moss, so it reads as quarried stone rather than part of the cliff.
function cut(m, x, y, w, h) {
  const l = x - w / 2, r = x + w / 2, t = y - h;
  return poly([[l, t], [l + 14, t - 12], [r + 14, t - 12], [r, t]], m.rock[0]) + poly([[r, t], [r + 14, t - 12], [r + 14, y - 12], [r, y]], m.rock[2]) + poly([[l, t], [r, t], [r, y], [l, y]], m.rock[1]);
}
function derrick(m, x, y) {
  let s = shadow(x + 4, y + 8, 80, 14);
  s += cut(m, x - 40, y + 4, 62, 34) + cut(m, x + 24, y + 10, 58, 32) + cut(m, x - 8, y - 30, 56, 30);
  s += post(x + 70, y + 6, 160, 20);
  s += poly([[x - 56, y - 138], [x + 78, y - 164], [x + 82, y - 150], [x - 52, y - 124]], '#A8805A');
  s += poly([[x + 24, y - 142], [x + 70, y - 108], [x + 70, y - 90], [x + 12, y - 134]], '#8E6C4D');
  s += line(`M${x - 44} ${y - 128} v46 M${x - 44} ${y - 82} l-20 20 M${x - 44} ${y - 82} l20 20`, '#8A7458', 3);
  s += cut(m, x - 44, y - 34, 48, 28);
  return s + circle(x - 44, y - 129, 7, '#A7ADB0', 2.5);
}
function rails(x0, y0, x1, y1) {
  const dx = x1 - x0, dy = y1 - y0, len = Math.hypot(dx, dy), px = -dy / len, py = dx / len;
  let s = '';
  for (let t = 0.04; t < 1; t += 0.12) {
    const x = x0 + dx * t, y = y0 + dy * t;
    s += line(`M${n(x - px * 30)} ${n(y - py * 30)} L${n(x + px * 30)} ${n(y + py * 30)}`, INK, 12)
      + line(`M${n(x - px * 29)} ${n(y - py * 29)} L${n(x + px * 29)} ${n(y + py * 29)}`, '#8E6C4D', 7);
  }
  for (const side of [-19, 19]) {
    const d = `M${n(x0 + px * side)} ${n(y0 + py * side)} L${n(x1 + px * side)} ${n(y1 + py * side)}`;
    s += line(d, INK, 8) + line(d, '#A7ADB0', 4);
  }
  return s;
}
/** The cart, loaded with the mine's ore. Anchor = between the wheels, on the rail. */
function cart(m, key, x, y) {
  let s = shadow(x + 6, y + 6, 58, 13);
  s += [[-30, -2], [-8, 4], [14, -2], [-20, -14], [4, -12], [28, -10], [-4, -24]].map(p => nugget(m, key, x + p[0], y - 58 + p[1] * 0.8, 13)).join('');
  s += poly([[x - 52, y - 60], [x + 14, y - 44], [x + 6, y - 8], [x - 40, y - 20]], '#A8805A');
  s += poly([[x + 14, y - 44], [x + 52, y - 62], [x + 42, y - 24], [x + 6, y - 8]], '#8E6C4D');
  s += line(`M${x - 50} ${y - 52} L${x + 13} ${y - 36} L${x + 50} ${y - 54}`, '#6B4A36', 4);
  s += line(`M${x - 18} ${y - 48} l-2 34`, '#6B4A36', 3);
  s += [[-30, -10], [2, -2], [36, -16]].map(p => circle(x + p[0], y + p[1], 11, '#6F6A68') + circle(x + p[0], y + p[1], 3.5, '#C9CDD0', 0)).join('');
  return s;
}
/** A board with crossed pickaxes over a lump of the mine's ore: which mine this is, without a word. */
function sign(m, key, x, y) {
  let s = shadow(x + 4, y + 2, 26, 7) + post(x, y, 74, 14);
  s += poly([[x - 40, y - 114], [x + 40, y - 102], [x + 40, y - 52], [x - 40, y - 64]], '#A8805A');
  s += poly([[x + 40, y - 102], [x + 48, y - 106], [x + 48, y - 56], [x + 40, y - 52]], '#8E6C4D');
  for (const dir of [1, -1]) {
    s += line(`M${x - 18 * dir} ${y - 66} L${x + 14 * dir} ${y - 96}`, INK, 8) + line(`M${x - 18 * dir} ${y - 66} L${x + 14 * dir} ${y - 96}`, '#F2E3C2', 4);
    s += line(`M${x + 3 * dir} ${y - 104} Q${x + 21 * dir} ${y - 105} ${x + 23 * dir} ${y - 86}`, INK, 9) + line(`M${x + 3 * dir} ${y - 104} Q${x + 21 * dir} ${y - 105} ${x + 23 * dir} ${y - 86}`, '#C9CDD0', 5);
  }
  return s + nugget(m, key, x, y - 66, 9);
}
function fence(x0, y0, x1, y1, posts) {
  let s = '';
  for (const lift of [30, 15]) s += line(`M${x0} ${y0 - lift} L${x1} ${y1 - lift}`, INK, 10) + line(`M${x0} ${y0 - lift} L${x1} ${y1 - lift}`, '#A8805A', 5.5);
  for (let i = 0; i < posts; i++) {
    const t = i / (posts - 1);
    s += post(n(x0 + (x1 - x0) * t), n(y0 + (y1 - y0) * t), 40, 13);
  }
  return s;
}

// With game = true the scene is only the backdrop laid over the ground: what the farmer can walk round is drawn as sprites instead.
function scene(key, game = false) {
  seed = 97 + Object.keys(MINES).indexOf(key) * 131;
  const m = MINES[key];
  let s = game ? '' : '<rect width="960" height="640" fill="#A9C07A"/>';
  for (let i = 0; i < 90; i++) {
    const x = n(rnd() * 940), y = n(30 + rnd() * 590);
    s += line(`M${x} ${y} l-3 -7 M${x + 4} ${y} v-9 M${x + 8} ${y} l3 -7`, '#93AC66', 2);
  }
  // the worn clearing, with the path out at the front
  s += pathd('M150 430 Q150 250 330 210 Q480 170 640 205 Q820 250 820 400 Q830 520 660 545 Q560 555 520 640 L380 640 Q410 560 300 540 Q150 520 150 430 Z', m.ground, 0);
  s += pathd('M430 640 Q440 540 470 470 Q500 400 600 330 Q640 300 660 250 L700 262 Q690 330 610 390 Q530 460 520 540 L505 640 Z', m.path, 0);
  for (let i = 0; i < 24; i++) s += `<ellipse cx="${n(230 + rnd() * 500)}" cy="${n(280 + rnd() * 240)}" rx="${n(4 + rnd() * 12)}" ry="${n(2 + rnd() * 4)}" fill="${m.path}"/>`;
  // trees behind the rock
  s += prop('oak', 128, 244, 1.25) + prop('pine', 236, 178, 1.2) + prop('pine', 300, 150, 0.95) + prop('oak', 706, 168, 1.05)
    + prop('pine', 792, 214, 1.2) + prop('oak', 856, 300, 1.15);
  s += cliff(m);
  s += bush(98, 418, 0.9) + bush(868, 424, 0.9);
  // one ore, three seams in the face
  s += vein(m, key, 232, 262, 0.82) + vein(m, key, 360, 214, 0.92) + vein(m, key, 488, 196, 0.8);
  if (key === 'stone') s += derrick(m, 678, 268);
  else s += at(660, 272, 1.18, entrance(m, key, 0, 0)) + rails(672, 280, 800, 450) + cart(m, key, 764, 410);
  // the working things
  if (!game) s += barrel(232, 354) + crate(286, 346);
  if (!game && key === 'stone') s += cart(m, key, 758, 420);
  // the rocks the farmer breaks (the tappable nodes), the same ore
  if (!game) s += node(m, key, 372, 320) + node(m, key, 520, 300) + node(m, key, 318, 446) + node(m, key, 626, 466);
  // front of the clearing
  s += pebble(m, 470, 372, 9) + pebble(m, 540, 520, 7) + pebble(m, 244, 408, 8) + pebble(m, 700, 372, 6);
  if (!game) {
    s += sign(m, key, 196, 486) + fence(96, 478, 164, 520, 3) + fence(222, 538, 340, 590, 4);
    s += fence(792, 510, 872, 470, 3);
    s += bush(112, 590, 0.75) + bush(796, 578, 0.8);
  } else {
    // the grass past either end of the crescent is closed off: scrub says so
    s += bush(24, 436, 1) + bush(62, 430, 0.9) + bush(898, 432, 0.95) + bush(936, 438, 1);
  }
  s += flowers(190, 570) + flowers(716, 552) + flowers(852, 540) + flowers(80, 500);
  s += prop('weeds', 380, 590, 0.7) + prop('weeds', 676, 600, 0.7);
  const box = game ? 'viewBox="-40 -60 1040 720" width="1040" height="720"' : 'viewBox="0 0 960 640" width="960" height="640"';
  return `<svg xmlns="http://www.w3.org/2000/svg" ${box}>${s}</svg>`;
}

const sprite = (w, h, body) => `<svg xmlns="http://www.w3.org/2000/svg" viewBox="${-w / 2} ${-h + 14} ${w} ${h}" width="${w * 2}" height="${h * 2}">${body}</svg>`;

for (const key of Object.keys(MINES)) {
  const m = MINES[key];
  const write = (name, svg) => fs.writeFileSync(path.join(out, `${name}.svg`), svg + '\n');
  write(`mine_${key}`, scene(key));
  write(`node_${key}`, sprite(112, 88, node(m, key, 0, 0)));
  write(`node_${key}_spent`, sprite(112, 88, node(m, key, 0, 0, true)));
  write(`item_${key}`, `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 48 48" width="96" height="96">${nugget(m, key, 16, 32, 11)}${nugget(m, key, 33, 31, 11)}${nugget(m, key, 24, 20, 12)}</svg>`);
  write(`cart_${key}`, sprite(130, 120, cart(m, key, 0, 0)));
  write(`sign_${key}`, sprite(100, 136, sign(m, key, 0, 0)));
}
console.log(`wrote ${fs.readdirSync(out).length} files to design/mines`);

// ---- the pictures the game loads (the owner approved the stone and iron mines, 10 Dec 2026) ----
let written = 0;
const asset = (key, svg) => { fs.writeFileSync(path.join(root, 'assets', key + '.svg'), svg + '\n'); written++; };
// a sprite's box around its ground anchor (0, 0)
const framed = (x, y, w, h, body) => `<svg xmlns="http://www.w3.org/2000/svg" viewBox="${x} ${y} ${w} ${h}" width="${w}" height="${h}">${body}</svg>`;
for (const [key, place] of [['stone', 'quarry'], ['iron', 'iron']]) {
  const m = MINES[key];
  asset(`scenes/mine_${place}_backdrop`, scene(key, true));
  asset(`props/seam_${key}`, framed(-56, -74, 112, 90, node(m, key, 0, 0)));
  asset(`props/seam_${key}_spent`, framed(-56, -74, 112, 90, node(m, key, 0, 0, true)));
  asset(`props/mine_cart_${key}`, framed(-66, -102, 132, 126, cart(m, key, 0, 0)));
  asset(`props/mine_sign_${key}`, framed(-50, -120, 100, 132, sign(m, key, 0, 0)));
  asset(`ui/icons/${key}`, `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 48 48" width="96" height="96">${nugget(m, key, 16, 32, 11)}${nugget(m, key, 33, 31, 11)}${nugget(m, key, 24, 20, 12)}</svg>`);
}
asset('props/mine_barrel', framed(-28, -60, 70, 74, barrel(0, 0)));
asset('props/mine_crate', framed(-34, -58, 84, 74, crate(0, 0)));
asset('props/mine_fence_a', framed(-46, -70, 92, 96, fence(-34, -21, 34, 21, 3)));
asset('props/mine_fence_b', framed(-72, -74, 144, 104, fence(-59, -26, 59, 26, 4)));
asset('props/mine_fence_c', framed(-52, -70, 104, 96, fence(-40, 20, 40, -20, 3)));
console.log(`wrote ${written} game assets`);
