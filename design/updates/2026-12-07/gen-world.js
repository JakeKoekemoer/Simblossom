// 0.2.0 farm map art: the east section with the river, the footbridge, four lot overlays,
// four farmland overlays, the new fence halves and their layout data.
// Where an existing drawing has the right shape it is reused and only moved.
// Run from the repo root: node design/updates/2026-12-07/gen-world.js
const fs = require('fs');
const path = require('path');
const ROOT = path.join(__dirname, '../../..');
const OUT = path.join(__dirname, 'art', 'farm');
fs.mkdirSync(path.join(OUT, 'fences'), { recursive: true });
fs.mkdirSync(path.join(OUT, 'lots'), { recursive: true });
const read = (p) => fs.readFileSync(path.join(ROOT, p), 'utf8');
const LAYOUT = JSON.parse(read('design/layout/farm-layout.json'));

const INK = '#5A4334';
const f = (n) => Math.round(n * 10) / 10;
const W = (x) => x - 760, H = (y) => y - 200; // world units to the map's drawing units
const U = [36.8, 18.4], V = [-36.8, 18.4];     // one plot along a column, along a row

// Deterministic scatter so every run draws the same picture.
let seed = 20261207;
const rnd = () => { seed = (seed * 48271) % 2147483647; return seed / 2147483647; };
const between = (a, b) => a + rnd() * (b - a);

const inner = (svg) => svg.replace(/^[\s\S]*?<svg[^>]*>/, '').replace(/<\/svg>\s*$/, '').replace(/<defs>\s*<\/defs>/, '');
const elements = (svg) => inner(svg).match(/<(path|circle|ellipse|rect)\b[^>]*?(\/>|>\s*<\/\1>)/g) || [];
const attr = (el, name) => { const m = el.match(new RegExp('\\s' + name + '="([^"]*)"')); return m ? m[1] : null; };
// Middle of an element: absolute path points, or the centre of a circle or ellipse.
function middle(el) {
  if (attr(el, 'cx') !== null) return [Number(attr(el, 'cx')), Number(attr(el, 'cy'))];
  const d = attr(el, 'd') || '';
  const abs = [...d.matchAll(/[MLQCT]\s*(-?[\d.]+)[ ,](-?[\d.]+)/g)].map((m) => [Number(m[1]), Number(m[2])]);
  const xs = abs.map((p) => p[0]), ys = abs.map((p) => p[1]);
  return [(Math.min(...xs) + Math.max(...xs)) / 2, (Math.min(...ys) + Math.max(...ys)) / 2];
}
const moved = (body, dx, dy) => `<g transform="translate(${f(dx)} ${f(dy)})">${body}</g>`;
const doc = (box, body) => `<svg xmlns="http://www.w3.org/2000/svg" viewBox="${box.map(f).join(' ')}" width="${Math.round(box[2])}" height="${Math.round(box[3])}" preserveAspectRatio="xMidYMid slice">${body}</svg>\n`;

const path_ = (d, fill, sw = 2, stroke = INK, extra = '') => `<path d="${d}" fill="${fill}" stroke="${stroke}" stroke-width="${sw}" stroke-linejoin="round" stroke-linecap="round"${extra}/>`;
const poly = (pts, fill, sw = 2, stroke = INK) => path_('M' + pts.map((p) => f(p[0]) + ' ' + f(p[1])).join('L') + 'Z', fill, sw, stroke);
const tuft = (x, y, colour = '#81955f') => path_(`M${f(x)} ${f(y)}l-3 -6 M${f(x + 2)} ${f(y)}l0 -8 M${f(x + 4)} ${f(y)}l3 -6`, 'none', 1.3, colour);
const flower = (x, y) => `<circle cx="${f(x)}" cy="${f(y)}" r="2.6" fill="${['#FBF5E8', '#B9A6D6', '#F3D27A', '#E8A9A0'][Math.floor(rnd() * 4)]}" stroke="${INK}" stroke-width="1"/>`;
function prop(name, x, y, scale) {
  return `<g transform="translate(${f(W(x))} ${f(H(y))}) scale(${scale})">${inner(read('assets/props/' + name + '.svg'))}</g>`;
}

// ---------------------------------------------------------------- lots
const LOTS = [
  { key: 'river', name: 'River meadow', c: [1992, 440], size: [3, 4], price: 2500, prefix: 'M' },
  { key: 'ford', name: 'Ford field', c: [2096, 588], size: [4, 4], price: 3500, prefix: 'F' },
  { key: 'hillside', name: 'Hillside', c: [2046, 280], size: [4, 4], price: 5000, prefix: 'H' },
  { key: 'longacre', name: 'Long acre', c: [2088, 124], size: [4, 5], price: 7500, prefix: 'L' }
];
const plotsOf = (lot) => {
  const [cols, rows] = lot.size, out = [];
  for (let r = 0; r < rows; r++) for (let c = 0; c < cols; c++) {
    const i = c - (cols - 1) / 2, j = r - (rows - 1) / 2;
    out.push({ id: lot.prefix + String.fromCharCode(65 + c) + (r + 1), c: [f(lot.c[0] + i * U[0] + j * V[0]), f(lot.c[1] + i * U[1] + j * V[1])] });
  }
  return out;
};
// Corners of the lot diamond: top, right, bottom, left.
const corners = (lot, grow = 0) => {
  const [cols, rows] = lot.size, a = [35.4, 17.7], b = [-35.4, 17.7];
  const at = (i, j) => [lot.c[0] + i * a[0] + j * b[0], lot.c[1] + i * a[1] + j * b[1]];
  const x = cols / 2 + grow, y = rows / 2 + grow;
  return [at(-x, -y), at(x, -y), at(x, y), at(-x, y)];
};
const ragged = (pts, step, jitter) => {
  const out = [];
  pts.forEach((p, i) => {
    const q = pts[(i + 1) % pts.length], n = Math.max(2, Math.round(Math.hypot(q[0] - p[0], q[1] - p[1]) / step));
    for (let k = 0; k < n; k++) out.push([p[0] + (q[0] - p[0]) * k / n + (k ? between(-jitter, jitter) : 0), p[1] + (q[1] - p[1]) * k / n + (k ? between(-jitter, jitter) : 0)]);
  });
  return out;
};

// ---------------------------------------------------------------- fences (4 lots x 5 levels x back and front)
const FIELD_C = LAYOUT.fields.field.c;
const EAST_C = LAYOUT.lots.find((l) => l.key === 'east').c;
function longerByOneRow(els, level, half) {
  // Cut across the edge that grows, move what is left of the cut one row down-left, keep the rest.
  const cut = W(FIELD_C[0]) + (half === 'b' ? -71 : 71);
  // Long rails cross the cut: they are drawn in both places, which lengthens them along their own line.
  const xs = (e) => attr(e, 'cx') !== null ? [Number(attr(e, 'cx'))] : [...(attr(e, 'd') || '').matchAll(/[MLQCT]\s*(-?[\d.]+)[ ,]/g)].map((m) => Number(m[1]));
  const kept = els.filter((e) => Math.max(...xs(e)) >= cut + 4);
  const shifted = els.filter((e) => Math.min(...xs(e)) < cut - V[0] - 4);
  return kept.join('') + moved(shifted.join(''), V[0], V[1]);
}
const fenceData = {};
for (const lot of LOTS) {
  fenceData[lot.key] = {};
  for (let level = 1; level <= 5; level++) {
    fenceData[lot.key][level] = {};
    for (const half of ['b', 'f']) {
      const from = lot.key === 'river' ? 'east' : 'field';
      const src = LAYOUT.fields[from].fence[level][half === 'b' ? 'back' : 'front'];
      const svg = read(`assets/farm/fences/fence_${from}_${level}_${half}.svg`);
      const box = attr(svg.match(/<svg[^>]*>/)[0], 'viewBox').split(/\s+/).map(Number);
      let body = inner(svg), grow = [0, 0], middleOf = from === 'east' ? EAST_C : FIELD_C;
      if (lot.key === 'longacre') {
        body = longerByOneRow(elements(svg), level, half);
        middleOf = [FIELD_C[0] + V[0] / 2, FIELD_C[1] + V[1] / 2];
        grow = V;
      }
      const dx = lot.c[0] - middleOf[0], dy = lot.c[1] - middleOf[1];
      const view = [box[0] + Math.min(0, grow[0]) + dx, box[1] + dy, box[2] + Math.abs(grow[0]), box[3] + grow[1]];
      const name = `fence_${lot.key}_${level}_${half}`;
      fs.writeFileSync(path.join(OUT, 'fences', name + '.svg'), doc(view, moved(body, dx, dy)));
      fenceData[lot.key][level][half === 'b' ? 'back' : 'front'] = { file: name + '.svg', x: f(view[0] + 760), y: f(view[1] + 200), w: f(view[2]), h: f(view[3]), img: 'asset:farm/fences/' + name };
    }
  }
}

// ---------------------------------------------------------------- farmland overlays
const south = LAYOUT.lots.find((l) => l.key === 'south');
const southEls = elements(read('assets/farm/lots/farmland_south.svg')).slice(1); // first element is the grass base
const sample = south.plots[5].c; // an inner plot
const tile = southEls.filter((e) => { const m = middle(e); return Math.abs(m[0] - W(sample[0])) / 36.8 + Math.abs(m[1] - H(sample[1])) / 18.4 < 0.95; });
const farmData = {};
for (const lot of LOTS) {
  const name = 'farmland_' + lot.key;
  let body, view;
  if (lot.key === 'river') {
    const east = LAYOUT.lots.find((l) => l.key === 'east');
    const dx = lot.c[0] - east.c[0], dy = lot.c[1] - east.c[1];
    view = [W(east.farm.x) + dx, H(east.farm.y) + dy, east.farm.w, east.farm.h];
    body = moved(inner(read('assets/farm/lots/farmland_east.svg')), dx, dy);
  } else {
    const base = ragged(corners(lot, 0.22), 18, 1.6).map((p) => [W(p[0]), H(p[1])]);
    body = poly(base, '#a2ac70', 1.2)
      + plotsOf(lot).sort((a, b) => a.c[1] - b.c[1]).map((p) => moved(tile.join(''), p.c[0] - sample[0], p.c[1] - sample[1])).join('');
    const xs = base.map((p) => p[0]), ys = base.map((p) => p[1]);
    view = [Math.min(...xs) - 4, Math.min(...ys) - 4, Math.max(...xs) - Math.min(...xs) + 8, Math.max(...ys) - Math.min(...ys) + 8];
  }
  fs.writeFileSync(path.join(OUT, 'lots', name + '.svg'), doc(view, body));
  farmData[lot.key] = { file: name + '.svg', x: f(view[0] + 760), y: f(view[1] + 200), w: f(view[2]), h: f(view[3]), img: 'asset:farm/lots/' + name };
}

// ---------------------------------------------------------------- for-sale lot overlays (world-sized, like the old ones)
const forSale = (x, y) => path_(`M${f(x - 2)} ${f(y + 40)}L${f(x + 3)} ${f(y + 41)}L${f(x + 2)} ${f(y + 8)}L${f(x - 2)} ${f(y + 8)}Z`, '#7A5A40', 1.5)
  + poly([[x - 23, y - 8], [x + 22, y - 3], [x + 22, y + 17], [x - 23, y + 12]], '#F7EEDB', 1.6)
  + path_(`M${f(x - 15)} ${f(y)}L${f(x + 14)} ${f(y + 3)}`, 'none', 2.2, '#C4553F') + path_(`M${f(x - 15)} ${f(y + 6)}L${f(x + 8)} ${f(y + 8.5)}`, 'none', 1.4, '#6B4A36');
for (const lot of LOTS) {
  const base = ragged(corners(lot, 0.1), 19, 2.4).map((p) => [W(p[0]), H(p[1])]);
  let body = poly(base, '#b0c785', 1.6);
  const [cols, rows] = lot.size;
  const spot = () => { const i = between(-cols / 2 + 0.3, cols / 2 - 0.3), j = between(-rows / 2 + 0.3, rows / 2 - 0.3); return [lot.c[0] + i * 35.4 - j * 35.4, lot.c[1] + i * 17.7 + j * 17.7]; };
  for (let k = 0; k < cols * rows * 2; k++) { const p = spot(); body += tuft(W(p[0]), H(p[1]), '#778a58'); }
  for (let k = 0; k < cols * rows; k++) { const p = spot(); body += flower(W(p[0]), H(p[1])); }
  const rail = read(`assets/farm/fences/fence_${lot.key === 'river' ? 'east' : 'field'}_2_b.svg`);
  const back = fenceData[lot.key][2].back;
  body += inner(fs.readFileSync(path.join(OUT, 'fences', back.file), 'utf8'));
  const clutter = [['hedge_bush', -1.0, -0.4], ['rock', 0.5, -0.9], ['clutter_branch', -0.4, 0.9], ['hedge_bush', 1.0, 0.7], ['weeds', 0.2, 0.2]];
  clutter.map(([n, i, j]) => [n, lot.c[0] + i * 35.4 - j * 35.4, lot.c[1] + i * 17.7 + j * 17.7])
    .sort((a, b) => a[2] - b[2]).forEach(([n, x, y]) => { body += prop(n, x, y, 0.62); });
  body += forSale(W(lot.c[0]) - 4, H(lot.c[1]) - 6);
  fs.writeFileSync(path.join(OUT, 'lots', `lot_overlay_${lot.key}.svg`), doc([-760, -200, 2280, 700], body));
}

// ---------------------------------------------------------------- east section of the base map
const RIVER = [[1806, -30], [1772, 70], [1766, 170], [1800, 270], [1810, 345], [1782, 430], [1762, 520], [1780, 610], [1800, 730]];
const smooth = (pts, dx = 0) => {
  let d = `M${f(W(pts[0][0] + dx))} ${f(H(pts[0][1]))}`;
  for (let i = 1; i < pts.length - 1; i++) d += `Q${f(W(pts[i][0] + dx))} ${f(H(pts[i][1]))} ${f(W((pts[i][0] + pts[i + 1][0]) / 2 + dx))} ${f(H((pts[i][1] + pts[i + 1][1]) / 2))}`;
  const last = pts[pts.length - 1];
  return d + `L${f(W(last[0] + dx))} ${f(H(last[1]))}`;
};
const stroke = (d, colour, width) => path_(d, 'none', width, colour);
const lane = (pts, width = 30, fill = '#b5966a') => stroke(smooth(pts), INK, width + 4) + stroke(smooth(pts), fill, width);

let ground = `<rect x="720" y="-200" width="800" height="700" fill="#A5BF7A"/>`;
const clear = (x, y) => Math.abs(x - 1786) > 70 && !LOTS.some((l) => Math.abs(x - l.c[0]) / 190 + Math.abs(y - l.c[1]) / 95 < 1);
for (let k = 0; k < 330; k++) ground += tuft(W(between(1486, 2274)), H(between(12, 694)));
for (let k = 0; k < 70; k++) ground += `<ellipse cx="${f(W(between(1495, 2265)))}" cy="${f(H(between(12, 690)))}" rx="10" ry="4" fill="#b4ca8a"/>`;
for (let k = 0; k < 90; k++) ground += flower(W(between(1490, 2270)), H(between(10, 695)));

// The old road crosses the seam on the same line and width (y 383.9 to 425.6 at x = 1480), then turns north.
const road = 'M' + f(W(1440)) + ' ' + f(H(424.7)) + 'L' + f(W(1636)) + ' ' + f(H(326.7)) + 'Q' + f(W(1704)) + ' ' + f(H(292)) + ' ' + f(W(1704)) + ' ' + f(H(214)) + 'Q' + f(W(1704)) + ' ' + f(H(120)) + ' ' + f(W(1690)) + ' ' + f(H(-30));
ground += stroke(road, INK, 40) + stroke(road, '#b7a387', 36);
[[1496, 399], [1528, 391], [1560, 368], [1596, 352], [1634, 330], [1676, 300], [1701, 252], [1700, 176], [1698, 96], [1690, 30]].forEach(([x, y]) => { ground += `<ellipse cx="${f(W(x))}" cy="${f(H(y))}" rx="6" ry="3" fill="#afa28c"/>`; });

ground += lane([[1560, 372], [1630, 392], [1690, 415], [1722, 428]], 24);
ground += lane([[1852, 493], [1882, 505], [1890, 470], [1872, 380], [1890, 250], [1912, 170], [1950, 140]], 24);
ground += lane([[1882, 505], [1900, 560], [1950, 590]], 22);

// river: sandy banks, water, a few glints
ground += stroke(smooth(RIVER), INK, 96) + stroke(smooth(RIVER), '#C9B58C', 92) + stroke(smooth(RIVER), INK, 76) + stroke(smooth(RIVER), '#8FB8BE', 72);
for (let i = 0; i < 26; i++) {
  const t = between(0, RIVER.length - 1.01), n = Math.floor(t), r = t - n;
  const x = RIVER[n][0] + (RIVER[n + 1][0] - RIVER[n][0]) * r + between(-22, 18), y = RIVER[n][1] + (RIVER[n + 1][1] - RIVER[n][1]) * r;
  ground += `<ellipse cx="${f(W(x))}" cy="${f(H(y))}" rx="${f(between(6, 11))}" ry="2.2" fill="#C3DEDF"/>`;
}
[[1734, 92], [1728, 232], [1848, 340], [1724, 566], [1830, 640], [1838, 120]].forEach(([x, y]) => { ground += prop('rock', x, y, 0.4); });

[['pine', 1530, 150, 0.8], ['oak', 1590, 96, 0.75], ['oak', 1545, 640, 0.8], ['pine', 1640, 690, 0.85], ['blossom_tree', 1610, 560, 0.7],
  ['oak', 1668, 80, 0.7], ['pine', 1712, 650, 0.7], ['oak', 1872, 72, 0.75], ['pine', 1862, 188, 0.7], ['blossom_tree', 1866, 662, 0.7],
  ['pine', 1930, 690, 0.8], ['oak', 2240, 456, 0.75], ['pine', 2256, 372, 0.8], ['oak', 2262, 688, 0.7], ['pine', 1895, 62, 0.6], ['pine', 2262, 60, 0.7]
].sort((a, b) => a[2] - b[2]).forEach(([n, x, y, s]) => { ground += prop(n, x, y, s); });
fs.writeFileSync(path.join(OUT, 'farm_world_map_east.svg'), doc([720, -200, 800, 700], ground));

// ---------------------------------------------------------------- footbridge, broken and mended (world-sized overlays)
function bridge(mended) {
  const A = [1716, 425], B = [1850, 492];                     // west and east ends of the deck's middle line
  const along = (t, side, lift = 0) => [W(A[0] + (B[0] - A[0]) * t - side * 19), H(A[1] + (B[1] - A[1]) * t + side * 9.5 - lift)];
  const wood = mended ? '#B08A63' : '#8F7B66', dark = mended ? '#8e6c4d' : '#6F5F50';
  let s = '';
  const post = (t, side, h) => { const p = along(t, side); s += poly([[p[0] - 3.5, p[1] + 6], [p[0] + 3.5, p[1] + 6], [p[0] + 3, p[1] - h], [p[0] - 3, p[1] - h]], dark, 1.6); };
  const rail = (t0, t1, side, h0, h1) => { const p = along(t0, side, h0), q = along(t1, side, h1); s += path_(`M${f(p[0])} ${f(p[1])}L${f(q[0])} ${f(q[1])}`, 'none', 6, INK) + path_(`M${f(p[0])} ${f(p[1])}L${f(q[0])} ${f(q[1])}`, 'none', 3.4, wood); };
  [0.02, 0.34, 0.66, 0.98].forEach((t) => { if (mended || t < 0.2 || t > 0.8) post(t, -1, 24); });
  if (mended) rail(0.02, 0.98, -1, 20, 20); else { rail(0.02, 0.24, -1, 20, 14); rail(0.82, 0.98, -1, 12, 20); }
  const n = 13;
  for (let i = 0; i < n; i++) {
    if (!mended && i >= 4 && i <= 8) continue;
    const t0 = i / n, t1 = (i + 0.9) / n;
    s += poly([along(t0, -1), along(t1, -1), along(t1, 1), along(t0, 1)], wood, 1.6);
  }
  if (!mended) {
    post(0.42, -1, 7); post(0.6, 1, 5);
    s += poly([along(0.33, -0.2), along(0.4, -0.4), along(0.52, 1.5, -12), along(0.45, 1.7, -12)], dark, 1.6)
      + `<ellipse cx="${f(along(0.58, 0.2)[0])}" cy="${f(along(0.58, 0.2)[1] + 12)}" rx="13" ry="4" fill="${wood}" stroke="${INK}" stroke-width="1.4"/>`;
  }
  [0.02, 0.34, 0.66, 0.98].forEach((t) => { if (mended || t < 0.2 || t > 0.8) post(t, 1, 24); });
  if (mended) rail(0.02, 0.98, 1, 20, 20); else { rail(0.02, 0.2, 1, 20, 16); rail(0.8, 0.98, 1, 9, 20); }
  return doc([-760, -200, 2280, 700], s);
}
fs.writeFileSync(path.join(OUT, 'footbridge_broken.svg'), bridge(false));
fs.writeFileSync(path.join(OUT, 'footbridge_mended.svg'), bridge(true));

// ---------------------------------------------------------------- layout data for the extraction step
const lotData = LOTS.map((l) => {
  const c = corners(l), xs = c.map((p) => p[0]), ys = c.map((p) => p[1]), x = Math.min(...xs), y = Math.min(...ys);
  return { key: l.key, name: l.name, kind: 'parcel', c: l.c, size: l.size, plots: plotsOf(l),
    box: [Math.round(x), Math.round(y), Math.round(Math.max(...xs) - x), Math.round(Math.max(...ys) - y)],
    pts: c.map((p) => `${(p[0] - x).toFixed(1)},${(p[1] - y).toFixed(1)}`).join(' '),
    farm: farmData[l.key], price: l.price, sign: [f(l.c[0] - 4), f(l.c[1] + 2)], overlay: 'asset:farm/lots/lot_overlay_' + l.key };
});
const fields = Object.fromEntries(LOTS.map((l) => [l.key, { name: l.name, plots: l.size[0] * l.size[1], c: l.c, sign: [f(corners(l)[3][0] + 10), f(corners(l)[3][1] + 6)], fence: fenceData[l.key] }]));
fs.writeFileSync(path.join(__dirname, 'farm-layout-east.json'), JSON.stringify({ W: 2280, H: 700, footbridge: { box: [1712, 400, 142, 100] }, lots: lotData, fields }, null, 1) + '\n');

// ---------------------------------------------------------------- previews (not shipped)
const view = process.argv[2];
if (view) {
  const base = read('assets/scenes/farm_world_map_nobuildings.svg').match(/^[\s\S]*?<\/defs>/)[0].replace(/<svg[^>]*>/, '');
  const old = inner(read('assets/scenes/farm_world_map_nobuildings.svg'));
  const get = (p) => inner(fs.readFileSync(path.join(OUT, p), 'utf8'));
  const owned = ['east', 'west', 'south'].map((k) => inner(read(`assets/farm/lots/lot_overlay_${k}.svg`))).join('');
  const whole = (extra) => `<svg xmlns="http://www.w3.org/2000/svg" viewBox="-760 -200 2280 700" width="2280" height="700">${old}${owned}<svg x="720" y="-200" width="800" height="700" viewBox="720 -200 800 700">${get('farm_world_map_east.svg')}</svg>${extra}</svg>`;
  fs.writeFileSync(path.join(view, 'world-sale.svg'), whole(LOTS.map((l) => get(`lots/lot_overlay_${l.key}.svg`)).join('') + get('footbridge_broken.svg')));
  const levels = { river: 2, ford: 3, hillside: 4, longacre: 5 };
  fs.writeFileSync(path.join(view, 'world-owned.svg'), whole(LOTS.map((l) => get(`lots/farmland_${l.key}.svg`) + get(`fences/fence_${l.key}_${levels[l.key]}_b.svg`) + get(`fences/fence_${l.key}_${levels[l.key]}_f.svg`)).join('') + get('footbridge_mended.svg')));
  let sheet = '';
  LOTS.forEach((l, row) => { for (let n = 1; n <= 5; n++) {
    const x = (n - 1) * 380 + 190, y = row * 230 + 120, dx = x - W(l.c[0]), dy = y - H(l.c[1]);
    sheet += moved(get(`lots/farmland_${l.key}.svg`) + get(`fences/fence_${l.key}_${n}_b.svg`) + get(`fences/fence_${l.key}_${n}_f.svg`), dx, dy);
  } });
  fs.writeFileSync(path.join(view, 'fences.svg'), `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1900 920" width="1900" height="920"><rect width="1900" height="920" fill="#A5BF7A"/>${sheet}</svg>`);
}
console.log('ok');
