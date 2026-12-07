// Draws the Chef portrait and the five Old Inn levels in the game's existing art style.
// Run: node gen-inn.js
const fs = require('fs');
const path = require('path');
const OUT = path.join(__dirname, 'art');
fs.mkdirSync(OUT, { recursive: true });

const INK = '#5A4334';
const f = (n) => Math.round(n * 10) / 10;
// Iso point: a runs up-left from the front corner, b runs up-right, z is height.
const P = (a, b, z = 0) => [8 - a + b, 134 - a * 0.5 - b * 0.5 - z];
const d = (pts) => 'M' + pts.map((p) => f(p[0]) + ' ' + f(p[1])).join('L') + 'Z';
const poly = (pts, fill, stroke = INK, sw = 2) =>
  `<path d="${d(pts)}" fill="${fill}" stroke="${stroke}" stroke-width="${sw}" stroke-linejoin="round" stroke-linecap="round"/>`;
const line = (p, q, stroke = INK, sw = 2) =>
  `<path d="M${f(p[0])} ${f(p[1])}L${f(q[0])} ${f(q[1])}" fill="none" stroke="${stroke}" stroke-width="${sw}" stroke-linecap="round"/>`;
const ell = (c, rx, ry, fill, stroke = 'none', sw = 1.5) =>
  `<ellipse cx="${f(c[0])}" cy="${f(c[1])}" rx="${rx}" ry="${ry}" fill="${fill}" stroke="${stroke}" stroke-width="${sw}"/>`;

// Rectangles on the two visible walls. "front" = the long wall (b fixed), "side" = the gable wall (a fixed).
const onFront = (b, a0, a1, z0, z1) => [P(a0, b, z0), P(a1, b, z0), P(a1, b, z1), P(a0, b, z1)];
const onSide = (a, b0, b1, z0, z1) => [P(a, b0, z0), P(a, b1, z0), P(a, b1, z1), P(a, b0, z1)];

const OLD = { plaster: '#CDBFA4', plasterSide: '#B9AB90', beam: '#7A6552', roof: '#766A62', roofLine: '#655A53', ink: '#766353', glass: '#9FAFAA', door: '#8A8A98', grass: '#A3AD82', edge: '#9F8569', edgeSide: '#8C755D', chimney: '#977A68' };
const NEW = { plaster: '#F4E9D0', plasterSide: '#E2D1AC', beam: '#6B4A36', roof: '#B5604A', roofLine: '#954C3A', ink: INK, glass: '#F6E3AE', door: '#4F6B56', grass: '#A9BC7E', edge: '#B09372', edgeSide: '#9A8064', chimney: '#B47A5E' };

function platform(c) {
  const L = P(138, 0), F = P(0, 0), R = P(0, 130), B = P(138, 130);
  const down = (p) => [p[0], p[1] + 11];
  let s = poly([L, F, down(F), down(L)], c.edge, c.ink) + poly([F, R, down(R), down(F)], c.edgeSide, c.ink);
  for (let a = 14; a < 138; a += 18) { const p = P(a, 0); s += ell([p[0], p[1] + 6], 3, 2, '#86735B'); }
  for (let b = 12; b < 130; b += 18) { const p = P(0, b); s += ell([p[0], p[1] + 6], 3, 2, '#786652'); }
  return s + poly([L, F, R, B], c.grass, c.ink);
}

function tuft(a, b, colour) {
  const p = P(a, b);
  return `<path d="M${f(p[0] - 5)} ${f(p[1] - 7)}Q${f(p[0] - 1)} ${f(p[1] - 3)} ${f(p[0])} ${f(p[1])}Q${f(p[0])} ${f(p[1] - 8)} ${f(p[0] + 1)} ${f(p[1] - 12)}M${f(p[0])} ${f(p[1])}Q${f(p[0] + 3)} ${f(p[1] - 5)} ${f(p[0] + 6)} ${f(p[1] - 7)}" fill="none" stroke="${colour}" stroke-width="1.8" stroke-linecap="round"/>`;
}

function frontWindow(c, b, a0, z0, boarded, w = 15, h = 17) {
  let s = poly(onFront(b, a0, a0 + w, z0, z0 + h), c.glass, c.ink, 1.8);
  s += line(P(a0 + w / 2, b, z0), P(a0 + w / 2, b, z0 + h), c.ink, 1.3) + line(P(a0, b, z0 + h / 2), P(a0 + w, b, z0 + h / 2), c.ink, 1.3);
  if (boarded) s += poly([P(a0 - 2, b, z0 + 3), P(a0 + w + 2, b, z0 + h - 4), P(a0 + w + 2, b, z0 + h), P(a0 - 2, b, z0 + 7)], '#9F8569', c.ink, 1.3)
    + poly([P(a0 - 2, b, z0 + h - 3), P(a0 + w + 2, b, z0 + 5), P(a0 + w + 2, b, z0 + 9), P(a0 - 2, b, z0 + h + 1)], '#8C755D', c.ink, 1.3);
  else s += poly(onFront(b, a0 - 2, a0 + w + 2, z0 - 3, z0), c.beam, c.ink, 1.2);
  return s;
}
function sideWindow(c, a, b0, z0, boarded, w = 15, h = 17) {
  let s = poly(onSide(a, b0, b0 + w, z0, z0 + h), c.glass, c.ink, 1.8);
  s += line(P(a, b0 + w / 2, z0), P(a, b0 + w / 2, z0 + h), c.ink, 1.3) + line(P(a, b0, z0 + h / 2), P(a, b0 + w, z0 + h / 2), c.ink, 1.3);
  if (boarded) s += poly([P(a, b0 - 2, z0 + 4), P(a, b0 + w + 2, z0 + h - 3), P(a, b0 + w + 2, z0 + h + 1), P(a, b0 - 2, z0 + 8)], '#8C755D', c.ink, 1.3);
  else s += poly(onSide(a, b0 - 2, b0 + w + 2, z0 - 3, z0), c.beam, c.ink, 1.2);
  return s;
}
const flowerBox = (b, a0, w = 15, z = 0) => {
  let s = poly(onFront(b - 2, a0 - 1, a0 + w + 1, z - 7, z - 2), '#8C6A4E', INK, 1.2);
  ['#C96A5A', '#E7B84F', '#C96A5A', '#B58BB0'].forEach((col, i) => { const p = P(a0 + 2 + i * (w - 3) / 3, b - 2, z - 1); s += ell(p, 2.4, 2.4, col, INK, 0.9); });
  return s;
};

// A timber-framed block with its long wall facing front-left and a gable on the right.
function house(c, o) {
  const { a0, a1, b0, b1, h, rise, boarded, door, holes, upper, chimney } = o;
  const mid = (b0 + b1) / 2;
  let s = '';
  s += poly(onFront(b0, a0, a1, 0, h), c.plaster, c.ink);
  s += poly([P(a0, b0, 0), P(a0, b1, 0), P(a0, b1, h), P(a0, mid, h + rise), P(a0, b0, h)], c.plasterSide, c.ink);
  // beams
  const sw = 3.2;
  [3, upper ? h / 2 : null, h - 2].filter((z) => z !== null).forEach((z) => { s += line(P(a0, b0, z), P(a1, b0, z), c.beam, sw) + line(P(a0, b0, z), P(a0, b1, z), c.beam, sw); });
  const n = Math.max(2, Math.round((a1 - a0) / 24));
  for (let i = 0; i <= n; i++) { const a = a0 + (a1 - a0) * i / n; s += line(P(a, b0, 0), P(a, b0, h), c.beam, sw); }
  [b0, mid, b1].forEach((b) => { s += line(P(a0, b, 0), P(a0, b, h), c.beam, sw); });
  s += line(P(a0, mid, h), P(a0, mid, h + rise - 3), c.beam, sw);
  s += line(P(a0, b0 + 4, h), P(a0, mid, h + rise * 0.55), c.beam, 2.4) + line(P(a0, b1 - 4, h), P(a0, mid, h + rise * 0.55), c.beam, 2.4);
  // windows
  const slot = (a1 - a0) / n;
  for (let i = 0; i < n; i++) {
    const a = a0 + slot * i + (slot - 15) / 2;
    const isDoor = i === door;
    if (upper) s += frontWindow(c, b0, a, h / 2 + 7, boarded, 15, 15);
    if (!isDoor) s += frontWindow(c, b0, a, upper ? 10 : 12, boarded, 15, upper ? 15 : 17);
    else {
      const top = upper ? h / 2 - 4 : Math.min(h - 6, 31);
      s += poly([P(a - 1, b0, 0), P(a + 16, b0, 0), P(a + 16, b0, top - 5), P(a + 11, b0, top), P(a + 4, b0, top), P(a - 1, b0, top - 5)], c.door, c.ink, 2);
      s += line(P(a + 7.5, b0, 1), P(a + 7.5, b0, top - 1), c.ink, 1.2) + ell(P(a + 3, b0, top * 0.45), 1.8, 1.8, '#E7B84F', c.ink, 0.9);
      if (boarded) s += poly([P(a - 3, b0, 8), P(a + 18, b0, 20), P(a + 18, b0, 25), P(a - 3, b0, 13)], '#9F8569', c.ink, 1.3);
    }
  }
  s += sideWindow(c, a0, (b0 + mid) / 2 - 6, upper ? h / 2 + 7 : 12, boarded, 13, 15);
  s += sideWindow(c, a0, (mid + b1) / 2 - 7, upper ? h / 2 + 7 : 12, boarded, 13, 15);
  // roof: back slope edge, then front slope
  const o2 = 7;
  const e0 = P(a0 - o2, b0 - o2, h - 4), e1 = P(a1 + o2, b0 - o2, h - 4), r1 = P(a1 + o2, mid, h + rise + 3), r0 = P(a0 - o2, mid, h + rise + 3), back = P(a0 - o2, b1 + o2, h - 4);
  s += poly([r0, back, [back[0], back[1] + 5], [r0[0], r0[1] + 6]], c.roofLine, c.ink);
  if (chimney) {
    const ca = a0 + 12, cb = mid + 4, top = h + rise + 22;
    s += poly([P(ca, cb, h + rise - 14), P(ca + 11, cb, h + rise - 14), P(ca + 11, cb, top), P(ca, cb, top)], c.chimney, c.ink)
      + poly([P(ca, cb, h + rise - 14), P(ca, cb + 11, h + rise - 14), P(ca, cb + 11, top), P(ca, cb, top)], c.roofLine, c.ink)
      + poly([P(ca - 2, cb - 2, top), P(ca + 13, cb - 2, top), P(ca + 13, cb + 13, top), P(ca - 2, cb + 13, top)], c.chimney, c.ink);
    if (!boarded) [[0, 10, 5], [-5, 20, 6.5], [-1, 32, 8]].forEach(([dx, dy, r]) => { const p = P(ca + 5, cb + 5, top); s += `<circle cx="${f(p[0] + dx)}" cy="${f(p[1] - dy)}" r="${r}" fill="#FBF5E8" fill-opacity="0.85" stroke="#C9BBA4" stroke-width="1.2"/>`; });
  }
  s += poly([e0, e1, r1, r0], c.roof, c.ink);
  const lerp = (p, q, t) => [p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t];
  for (let k = 1; k < 5; k++) s += line(lerp(e0, r0, k / 5), lerp(e1, r1, k / 5), c.roofLine, 1.6);
  for (let k = 0; k < 5; k++) for (let j = 1; j < 8; j++) {
    const t = (j - (k % 2) * 0.5) / 8;
    s += line(lerp(lerp(e0, e1, t), lerp(r0, r1, t), k / 5), lerp(lerp(e0, e1, t), lerp(r0, r1, t), (k + 1) / 5), c.roofLine, 1.1);
  }
  s += line(r0, r1, c.beam, 4);
  if (holes) [[0.3, 0.55], [0.62, 0.35], [0.7, 0.72]].forEach(([t, u]) => { s += ell(lerp(lerp(e0, e1, t), lerp(r0, r1, t), u), 9, 5.5, '#4C4038'); });
  return s;
}

function sign(c, a, b, crooked) {
  const top = P(a, b - 12, 38), p = P(a, b - 12, 33);
  let s = line(P(a, b, 40), top, c.ink, 2.4);
  const x = p[0] - 12, y = p[1];
  s += `<g transform="rotate(${crooked ? 14 : 0} ${f(p[0])} ${f(y)})"><path d="M${f(p[0] - 7)} ${f(y - 5)}V${f(y)}M${f(p[0] + 7)} ${f(y - 5)}V${f(y)}" stroke="${c.ink}" stroke-width="1.4" fill="none"/>`
    + `<rect x="${f(x)}" y="${f(y)}" width="24" height="19" rx="3" fill="${crooked ? '#C9BBA4' : '#FBF5E8'}" stroke="${c.ink}" stroke-width="1.8"/>`
    + `<path d="M${f(x + 6)} ${f(y + 9)}h12q0 7 -6 7t-6 -7Z" fill="#B5604A" stroke="${c.ink}" stroke-width="1.2"/><path d="M${f(x + 5)} ${f(y + 9)}h14M${f(x + 10)} ${f(y + 6)}q-2 -2 0 -3M${f(x + 14)} ${f(y + 6)}q-2 -2 0 -3" stroke="${c.ink}" stroke-width="1.2" fill="none" stroke-linecap="round"/></g>`;
  return s;
}

function table(a, b, parasol) {
  const p = P(a, b);
  let s = ell([p[0] - 14, p[1] - 5], 5, 3, '#8C6A4E', INK, 1.4) + line([p[0] - 14, p[1] - 5], [p[0] - 14, p[1] + 2], INK, 2)
    + line(p, [p[0], p[1] - 11], INK, 2.4) + ell([p[0], p[1] - 12], 12, 6.5, '#FBF5E8', INK, 1.6)
    + ell([p[0] + 14, p[1] - 5], 5, 3, '#8C6A4E', INK, 1.4) + line([p[0] + 14, p[1] - 5], [p[0] + 14, p[1] + 2], INK, 2)
    + ell([p[0] - 3, p[1] - 14], 2.6, 1.8, '#C96A5A', INK, 0.8);
  if (parasol) s += line([p[0], p[1] - 12], [p[0], p[1] - 34], INK, 2) + `<path d="M${f(p[0] - 17)} ${f(p[1] - 30)}Q${f(p[0])} ${f(p[1] - 52)} ${f(p[0] + 17)} ${f(p[1] - 30)}Q${f(p[0])} ${f(p[1] - 25)} ${f(p[0] - 17)} ${f(p[1] - 30)}Z" fill="${parasol}" stroke="${INK}" stroke-width="1.8" stroke-linejoin="round"/>`;
  return s;
}
function crate(a, b, col) {
  let s = poly(onFront(b, a, a + 12, 0, 9), '#B09372', INK, 1.4) + poly(onSide(a, b, b + 9, 0, 9), '#9A8064', INK, 1.4)
    + poly([P(a, b, 9), P(a + 12, b, 9), P(a + 12, b + 9, 9), P(a, b + 9, 9)], '#8C755D', INK, 1.4);
  [[3, 3], [7, 5], [9, 2]].forEach(([da, db]) => { s += ell(P(a + da, b + db, 11), 3, 3, col, INK, 0.9); });
  return s;
}
function lantern(a, b) {
  const base = P(a, b), top = [base[0], base[1] - 30];
  return line(base, top, INK, 2.4) + `<rect x="${f(top[0] - 4)}" y="${f(top[1] - 9)}" width="8" height="10" rx="2" fill="#F6E3AE" stroke="${INK}" stroke-width="1.5"/>`;
}
function bunting(p, q) {
  const m = [(p[0] + q[0]) / 2, (p[1] + q[1]) / 2 + 12];
  let s = `<path d="M${f(p[0])} ${f(p[1])}Q${f(m[0])} ${f(m[1])} ${f(q[0])} ${f(q[1])}" fill="none" stroke="${INK}" stroke-width="1.4"/>`;
  ['#C96A5A', '#E7B84F', '#7F9B6E', '#8FA6B8', '#C96A5A', '#E7B84F'].forEach((col, i) => {
    const t = (i + 1) / 7, x = (1 - t) * (1 - t) * p[0] + 2 * (1 - t) * t * m[0] + t * t * q[0], y = (1 - t) * (1 - t) * p[1] + 2 * (1 - t) * t * m[1] + t * t * q[1];
    s += `<path d="M${f(x - 4)} ${f(y)}h8l-4 8Z" fill="${col}" stroke="${INK}" stroke-width="1"/>`;
  });
  return s;
}

const wrap = (body) => `<svg xmlns="http://www.w3.org/2000/svg" viewBox="-141.4 -93.9 289.4 249.8" width="578" height="499" preserveAspectRatio="xMidYMid slice">${body}</svg>\n`;

const main = { a0: 34, a1: 112, b0: 40, b1: 98, h: 53, rise: 28, door: 1, chimney: true };
const wing = { a0: 14, a1: 36, b0: 52, b1: 96, h: 36, rise: 18, door: -1 };

const levels = {
  inn_lv1_boarded_up_inn:
    platform(OLD) + house(OLD, { ...main, boarded: true, holes: true }) + sign(OLD, 112, 40, true)
    + [[120, 20], [96, 14], [66, 22], [40, 12], [16, 30], [14, 66], [22, 108], [124, 56]].map(([a, b]) => tuft(a, b, '#7E8A5E')).join(''),
  inn_lv2_reopened_kitchen:
    platform(NEW) + house(NEW, main) + flowerBox(40, 90, 15, 12) + sign(NEW, 112, 40, false)
    + crate(92, 22, '#7F9B6E') + crate(40, 24, '#C96A5A') + tuft(16, 40, '#7F9B6E') + tuft(18, 104, '#7F9B6E') + tuft(122, 30, '#7F9B6E'),
  inn_lv3_dining_room:
    platform(NEW) + house(NEW, main) + house(NEW, wing) + flowerBox(40, 90, 15, 12) + flowerBox(52, 18, 14, 12) + sign(NEW, 112, 40, false)
    + crate(92, 22, '#7F9B6E') + tuft(122, 30, '#7F9B6E') + tuft(10, 108, '#7F9B6E'),
  inn_lv4_garden_tables:
    platform(NEW) + house(NEW, main) + house(NEW, wing) + flowerBox(40, 90, 15, 12) + flowerBox(52, 18, 14, 12) + sign(NEW, 112, 40, false)
    + lantern(124, 20) + table(90, 18, '#C96A5A') + table(48, 16, '#7F9B6E') + table(8, 58, '#E7B84F') + lantern(8, 100),
  inn_lv5_valley_restaurant:
    platform(NEW) + house(NEW, { ...main, h: 68, rise: 28, upper: true }) + house(NEW, { ...wing, h: 42 }) + flowerBox(40, 90, 15, 10) + flowerBox(52, 18, 14, 12) + sign(NEW, 112, 40, false)
    + bunting(P(122, 22, 34), P(66, 16, 36)) + bunting(P(66, 16, 36), P(10, 40, 34)) + lantern(122, 22) + lantern(66, 16)
    + table(94, 18, '#C96A5A') + table(40, 16, '#7F9B6E') + table(8, 62, '#E7B84F') + table(8, 102) + lantern(10, 40)
};
for (const [name, body] of Object.entries(levels)) fs.writeFileSync(path.join(OUT, name + '.svg'), wrap(body));

// ---- Chef portrait: same frame and proportions as assets/portraits/*.svg ----
const S = (attrs) => `stroke="${INK}" stroke-linejoin="round" stroke-linecap="round" ${attrs}`;
const chef = [
  `<path d="M-15 -13q-2 -25 15 -26q17 1 15 26Z" fill="#F4EDE0" ${S('stroke-width="1.8"')}/>`,
  `<path d="M-6 -36L0 -29L6 -36Z" fill="#B5604A" ${S('stroke-width="1.4"')}/>`,
  `<path d="M-10 -13V-27q10 -3 20 0v14Z" fill="#46586B" ${S('stroke-width="1.5"')}/>`,
  `<path d="M-10 -25Q0 -24.5 10 -25" fill="none" stroke="#34424F" stroke-width="1.2" stroke-linecap="round"/>`,
  `<circle cx="5" cy="-31" r="1.1" fill="${INK}"/><circle cx="-7" cy="-31" r="1.1" fill="${INK}"/>`,
  `<ellipse cx="-16" cy="-25" rx="5" ry="9" fill="#F4EDE0" transform="rotate(16 -16 -25)" ${S('stroke-width="1.6"')}/>`,
  `<path d="M-22 -21q4 3 8 1" fill="none" ${S('stroke-width="1.4"')}/>`,
  `<circle cx="-18" cy="-16" r="4" fill="#E6B995" ${S('stroke-width="1.4"')}/>`,
  `<ellipse cx="16" cy="-25" rx="5" ry="9" fill="#F4EDE0" transform="rotate(-16 16 -25)" ${S('stroke-width="1.6"')}/>`,
  `<path d="M22 -21q-4 3 -8 1" fill="none" ${S('stroke-width="1.4"')}/>`,
  `<path d="M19 -17L25 -33" stroke="#8C6A4E" stroke-width="2.6" stroke-linecap="round"/><ellipse cx="26" cy="-36" rx="3.6" ry="5" fill="#B09372" transform="rotate(20 26 -36)" ${S('stroke-width="1.3"')}/>`,
  `<circle cx="18" cy="-16" r="4" fill="#E6B995" ${S('stroke-width="1.4"')}/>`,
  `<circle cx="0" cy="-58" r="21" fill="#E6B995" ${S('stroke-width="1.8"')}/>`,
  `<path d="M-21 -60q-2 -21 21 -21t21 21q-6 -3 -8 -11q-13 6 -29 3q-1 5 -5 8Z" fill="#6B5648" ${S('stroke-width="1.6"')}/>`,
  `<path d="M-20 -62q0 6 1 10q3 -2 3 -9ZM20 -62q0 6 -1 10q-3 -2 -3 -9Z" fill="#B9B1A6" stroke="none"/>`,
  `<path d="M-17 -51q1 15 17 15t17 -15q-5 7 -9 4q-8 -4 -16 0q-4 3 -9 -4Z" fill="#7A6658" ${S('stroke-width="1.4"')}/>`,
  `<path d="M-7 -44q4 -4 7 -1q3 -3 7 1q-7 3 -14 0Z" fill="#6B5648" ${S('stroke-width="1.1"')}/>`,
  `<path d="M-3 -41q3 2 6 0" fill="none" ${S('stroke-width="1.2"')}/>`,
  `<path d="M-11 -61q3 -2 6 0M5 -61q3 -2 6 0" fill="none" ${S('stroke-width="1.5"')}/>`,
  `<ellipse cx="-8" cy="-54" rx="2.8" ry="3.8" fill="${INK}"/><circle cx="-7" cy="-55.4" r="1.1" fill="#FBF5E8"/>`,
  `<ellipse cx="8" cy="-54" rx="2.8" ry="3.8" fill="${INK}"/><circle cx="9" cy="-55.4" r="1.1" fill="#FBF5E8"/>`,
  `<ellipse cx="-13" cy="-48" rx="4" ry="2.4" fill="#E8A0A0" fill-opacity="0.65"/><ellipse cx="13" cy="-48" rx="4" ry="2.4" fill="#E8A0A0" fill-opacity="0.65"/>`
].join('');
fs.writeFileSync(path.join(OUT, 'chef.svg'), `<svg xmlns="http://www.w3.org/2000/svg" viewBox="-131 -341 298 382" width="447" height="573" preserveAspectRatio="xMidYMid slice"><g transform="scale(3)">${chef}</g></svg>\n`);

// preview sheet
const inline = (n, w) => '<div>' + fs.readFileSync(path.join(OUT, n + '.svg'), 'utf8').replace(/ width="\d+" height="\d+"/, ` width="${w}"`) + '</div>';

// ---- Village map: the boarded and open inn without the grass slab, to sit on the baked map ----
const mapWrap = (body) => `<svg xmlns="http://www.w3.org/2000/svg" viewBox="-100 -64 200 172" width="400" height="344">${body}</svg>\n`;
const shadow = ell(P(66, 66), 92, 34, '#7E9A5E').replace('/>', ' fill-opacity="0.45"/>');
fs.writeFileSync(path.join(OUT, 'inn_map_closed.svg'), mapWrap(shadow + house(OLD, { ...main, boarded: true, holes: true }) + sign(OLD, 112, 40, true)));
fs.writeFileSync(path.join(OUT, 'inn_map_open.svg'), mapWrap(shadow + house(NEW, main) + flowerBox(40, 90, 15, 12) + sign(NEW, 112, 40, false)));

// Overlay in village-map units: a short lane from the café path, then the inn on top of it.
const lane = '<path d="M358 80 Q392 128 468 146" fill="none" stroke="#7B6446" stroke-width="11" stroke-linecap="round"/><path d="M358 80 Q392 128 468 146" fill="none" stroke="#B79D72" stroke-width="8" stroke-linecap="round"/>';
const map = fs.readFileSync(path.join(__dirname, '../../../assets/scenes/village_map.svg'), 'utf8');
const overlay = (name) => lane + fs.readFileSync(path.join(OUT, name + '.svg'), 'utf8').replace(/^<svg[^>]*>/, '<g transform="translate(368 51) scale(0.52) translate(0 -22)">').replace(/<\/svg>\s*$/, '</g>');
for (const n of ['inn_map_closed', 'inn_map_open'])
  fs.writeFileSync(path.join(OUT, n.replace('inn_map', 'village_inn') + '.svg'), '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 915 412" width="915" height="412">' + overlay(n) + '</svg>' + String.fromCharCode(10));
