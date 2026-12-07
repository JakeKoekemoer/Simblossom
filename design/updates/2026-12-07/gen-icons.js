// 0.2.0 icons: 23 dishes, star, recipe card, sprinklers. Same style as assets/produce: 64 px, ink #5A4334, flat fills.
//   node design/updates/2026-12-07/gen-icons.js
const fs = require('fs');
const path = require('path');
const out = path.join(__dirname, 'icons');
fs.mkdirSync(out, { recursive: true });

const INK = '#5A4334';
const st = (w = 1.6) => `stroke="${INK}" stroke-width="${w}" stroke-linejoin="round" stroke-linecap="round"`;
const P = (d, fill, w = 1.6) => `<path d="${d}" fill="${fill}" ${st(w)}/>`;
const L = (d, color, w = 1.2) => `<path d="${d}" fill="none" stroke="${color}" stroke-width="${w}" stroke-linejoin="round" stroke-linecap="round"/>`;
const C = (x, y, r, fill, w = 1.4) => `<circle cx="${x}" cy="${y}" r="${r}" fill="${fill}" ${st(w)}/>`;
const E = (x, y, rx, ry, fill, w = 1.4, rot = 0) => `<ellipse cx="${x}" cy="${y}" rx="${rx}" ry="${ry}" fill="${fill}" ${st(w)}${rot ? ` transform="rotate(${rot} ${x} ${y})"` : ''}/>`;
const D = (x, y, r, fill) => `<circle cx="${x}" cy="${y}" r="${r}" fill="${fill}"/>`;

const shadow = `<ellipse cx="32" cy="55" rx="23" ry="4" fill="#5A4334" fill-opacity="0.14"/>`;
const steam = L('M24 16 q-4 -4 0 -8 M33 15 q-4 -4 0 -8 M42 16 q-4 -4 0 -8', '#B9AE9C', 1.8);

const bowl = (body, band, inner, bits) =>
  shadow + E(32, 33, 23, 8, inner, 1.6) + bits + P('M9 33 Q11 53 32 54 Q53 53 55 33 Q44 41 32 41 Q20 41 9 33 Z', body) + L('M14 43 Q32 51 50 43', band, 2.4);

const jar = (lid, fill, label, bits) =>
  shadow + P('M18 20 Q14 24 14 30 L14 49 Q14 54 20 54 L44 54 Q50 54 50 49 L50 30 Q50 24 46 20 Z', fill) + bits +
  P('M17 12 L47 12 L47 21 L17 21 Z', lid) + P('M21 31 L43 31 L43 43 L21 43 Z', '#FBF5E8', 1.2) + label +
  L('M18 27 L18 47', '#FBF5E8', 2);

const plate = (food) => shadow + E(32, 43, 27, 12, '#FBF5E8', 1.6) + E(32, 42, 19, 8, '#EFE2C6', 1) + food;

const pie = (filling, top) =>
  shadow + P('M7 34 L13 50 Q32 57 51 50 L57 34 Z', '#C9B79A') + E(32, 34, 25, 11, '#E0B36A', 1.6) + E(32, 33, 19, 7.5, filling, 1.2) + top;

const loaf = (crust, marks) =>
  shadow + P('M8 44 Q6 24 24 22 Q32 18 42 22 Q58 25 56 44 Q56 52 48 52 L16 52 Q8 52 8 44 Z', crust) + marks;

const leaf = (x, y, rot, fill = '#86A86C') => E(x, y, 8, 5, fill, 1.2, rot);
const coin = (x, y, r, fill) => C(x, y, r, fill, 1.1);
const cube = (x, y, s, fill) => `<rect x="${x}" y="${y}" width="${s}" height="${s}" rx="2" fill="${fill}" ${st(1.1)}/>`;
const mush = (x, y, s = 1) => P(`M${x - 8 * s} ${y} Q${x} ${y - 13 * s} ${x + 8 * s} ${y} Z`, '#B98A62', 1.3) + P(`M${x - 3 * s} ${y} L${x - 3 * s} ${y + 6 * s} L${x + 3 * s} ${y + 6 * s} L${x + 3 * s} ${y} Z`, '#F1E3C8', 1.2);
const berry = (x, y, fill) => C(x, y, 3.6, fill, 1.1);
const flower = (x, y) => [0, 60, 120, 180, 240, 300].map(a => E(x + 6 * Math.cos(a * Math.PI / 180), y + 6 * Math.sin(a * Math.PI / 180), 4.6, 2.8, '#EDBB45', 1, a)).join('') + C(x, y, 4, '#8A5A35', 1.1);

const dishes = {
  lettuce_salad: bowl('#C98B6B', '#F1E3C8', '#9DBB74', leaf(20, 29, -30, '#B9D08A') + leaf(31, 26, 10) + leaf(43, 29, 35, '#B9D08A') + leaf(36, 33, -10)),
  turnip_mash: steam + bowl('#8FA6B5', '#F1E3C8', '#F3EBD6', P('M17 33 Q20 23 28 28 Q33 20 39 27 Q47 24 47 34 Z', '#FBF3DC') + D(30, 29, 1.6, '#B78BB0') + D(39, 31, 1.4, '#B78BB0')),
  pickles: jar('#8FA6B5', '#C9D79A', coin(32, 37, 4, '#E08A3C'), coin(23, 48, 4.5, '#E08A3C') + coin(41, 26, 4.5, '#F3EBD6') + coin(40, 48, 4.5, '#E08A3C')),
  hearty_soup: steam + bowl('#9C7650', '#E0B36A', '#C9803F', cube(18, 28, 7, '#E7CF8E') + cube(29, 30, 7, '#E08A3C') + cube(40, 28, 7, '#F3EBD6')),
  jam_strawberry: jar('#D9736B', '#C0453F', berry(32, 37, '#E5655B') + leaf(32, 33, 0, '#6F8F55'), D(22, 49, 1.5, '#F4C6B8') + D(42, 47, 1.5, '#F4C6B8')),
  jam_blueberry: jar('#8FA6B5', '#5B5F93', berry(28, 37, '#6C72B0') + berry(36, 38, '#6C72B0'), D(22, 49, 1.8, '#9BA0CE') + D(42, 26, 1.8, '#9BA0CE')),
  garden_salad: bowl('#7F9B6E', '#F1E3C8', '#9DBB74', leaf(19, 29, -30, '#B9D08A') + leaf(32, 25, 5) + coin(24, 33, 4.5, '#D9564A') + coin(41, 32, 4.5, '#E08A3C') + leaf(43, 26, 35, '#B9D08A') + coin(33, 34, 4, '#D9564A')),
  flower_bundle: shadow + L('M32 52 L20 24 M32 52 L33 17 M32 52 L45 25', '#5e764c', 2.4) + leaf(24, 38, 40) + leaf(41, 38, -40) + flower(19, 21) + flower(45, 22) + flower(32, 13) + P('M25 42 L39 42 L36 54 L28 54 Z', '#D9B25E') + L('M24 45 L40 45', '#9C4F45', 3),
  corn_chowder: steam + bowl('#C98B6B', '#F1E3C8', '#F2DC8F', coin(21, 31, 3.5, '#EDBB45') + coin(31, 35, 3.5, '#EDBB45') + cube(37, 28, 6, '#FBF3DC') + coin(27, 27, 3, '#EDBB45') + D(45, 33, 1.6, '#6F8F55')),
  pumpkin_soup: steam + bowl('#5F7452', '#E0B36A', '#E08A3C', L('M20 32 q8 -6 14 0 q6 5 12 -1', '#FBF3DC', 2.4) + leaf(38, 29, 20)),
  mushroom_fry: shadow + P('M44 40 L61 31 L63 36 L48 46 Z', '#9C7650') + E(28, 42, 25, 12, '#6E6259', 1.8) + E(28, 41, 20, 8.5, '#8A7D72', 1) + mush(17, 38, 0.8) + mush(36, 37, 0.8) + C(27, 44, 7, '#FBF5E8') + D(27, 44, 3, '#EDBB45'),
  baked_apples: steam + plate(C(20, 38, 9, '#C9693F') + C(44, 38, 9, '#C9693F') + C(32, 41, 10, '#D9803F') + L('M32 31 L33 26 M20 29 L21 25 M44 29 L45 25', INK, 1.8) + L('M26 38 q6 5 12 0', '#F2DC8F', 2)),
  strawberry_tart: pie('#C0453F', berry(22, 32, '#E5655B') + berry(32, 29, '#E5655B') + berry(42, 32, '#E5655B') + berry(32, 36, '#E5655B') + leaf(40, 28, 25, '#6F8F55')),
  honey_cake: shadow + E(32, 51, 25, 5, '#FBF5E8') + P('M12 30 L12 48 Q32 56 52 48 L52 30 Z', '#E0A94F') + E(32, 30, 20, 8, '#F2C766', 1.6) + P('M14 32 L16 40 L19 34 L25 43 L28 36 L40 37 L43 44 L47 35 L50 38 L50 32', '#EDBB45', 1.2) + C(32, 27, 4, '#8A5A35'),
  apple_pie: pie('#E0B36A', L('M16 30 L42 40 M23 27 L49 36 M16 37 L40 27 M25 40 L48 30', '#B97F3F', 2.6)),
  pumpkin_pie: pie('#D9803F', C(32, 31, 4.5, '#FBF3DC') + D(23, 34, 1.4, '#9C5A2E') + D(41, 34, 1.4, '#9C5A2E') + D(32, 38, 1.4, '#9C5A2E')),
  cornbread: shadow + P('M9 30 L31 22 L55 30 L33 39 Z', '#F2C766') + P('M9 30 L33 39 L33 53 L9 44 Z', '#D9A441') + P('M33 39 L55 30 L55 44 L33 53 Z', '#E5B552') + D(22, 29, 1.6, '#FBE7A8') + D(35, 27, 1.6, '#FBE7A8') + D(41, 32, 1.6, '#FBE7A8') + D(18, 41, 1.4, '#B9822F') + D(43, 43, 1.4, '#B9822F'),
  bread: loaf('#D49A55', L('M20 25 l7 12 M31 22 l7 13 M42 25 l6 11', '#F3DBA8', 3)),
  smoked_mushrooms: steam + plate(mush(20, 36) + mush(44, 36) + mush(32, 41, 1.15)),
  smoked_fish: steam + plate(P('M12 40 Q24 28 42 37 L54 31 L52 40 L55 49 L42 43 Q24 52 12 40 Z', '#C99250') + D(20, 38, 1.6, INK) + L('M28 36 l-2 9 M34 37 l-2 9', '#9C6A35', 1.6)),
  tomato_relish: jar('#9C7650', '#B8402F', coin(32, 37, 5, '#E5655B') + leaf(32, 32, 0, '#6F8F55'), D(22, 26, 2, '#E5855F') + D(43, 49, 2, '#E5855F') + D(22, 48, 1.6, '#E5855F')),
  harvest_pie: shadow + P('M7 36 L12 51 Q32 57 52 51 L57 36 Z', '#C9B79A') + P('M7 36 Q10 18 32 17 Q54 18 57 36 Q32 47 7 36 Z', '#D99F52') + L('M20 24 q4 8 0 15 M32 20 v20 M44 24 q-4 8 0 15', '#B97F3F', 2) + leaf(26, 20, -25) + leaf(38, 20, 25),
  valley_feast: shadow + E(32, 48, 29, 8, '#9C7650', 1.8) + E(32, 46, 25, 6, '#B58E62', 1) + P('M8 34 Q10 47 20 47 Q30 47 32 34 Z', '#9C5A3F') + E(20, 34, 12, 4, '#C9803F') + P('M34 34 Q36 47 46 47 Q56 47 56 34 Z', '#7F9B6E') + E(45, 34, 11, 4, '#9DBB74') + coin(43, 32, 3, '#D9564A') + E(32, 24, 13, 6, '#E0B36A') + E(32, 23, 9, 3.6, '#C0453F', 1) + berry(30, 21, '#E5655B') + L('M18 26 q-3 -3 0 -6 M47 26 q-3 -3 0 -6', '#B9AE9C', 1.6),
};

const sprinkler = (body, arms) =>
  shadow + P('M20 52 L24 42 L40 42 L44 52 Z', '#9C7650') + P('M29 24 L35 24 L35 42 L29 42 Z', body) + arms + C(32, 22, 5, body);

const drops = (pts) => pts.map(([x, y]) => P(`M${x} ${y - 4} Q${x + 3} ${y + 1} ${x} ${y + 2.5} Q${x - 3} ${y + 1} ${x} ${y - 4} Z`, '#9CC3D6', 1)).join('');

const extras = {
  star: P('M32 7 L39.5 23 L57 25 L44 37 L47.5 55 L32 46 L16.5 55 L20 37 L7 25 L24.5 23 Z', '#EDBB45', 2.2) + L('M24 27 L30 25', '#FBE7A8', 2.4),
  recipe_card: shadow + P('M12 10 L48 8 L52 52 L16 54 Z', '#FBF5E8') + L('M19 20 L43 19', '#9C4F45', 2.6) + L('M20 28 L44 27 M21 35 L45 34 M21 42 L36 41', '#8C7A64', 1.6) + C(44, 45, 7, '#9DBB74') + L('M40.5 45 l2.6 2.8 l5 -5.4', '#2F4030', 2),
  sprinkler: sprinkler('#8FA6B5', L('M32 22 L18 18 M32 22 L46 18', INK, 3.4)) + drops([[12, 22], [8, 32], [52, 22], [56, 32]]),
  sprinkler_quality: sprinkler('#D9A441', L('M32 22 L16 18 M32 22 L48 18 M32 22 L32 11', INK, 3.4)) + drops([[10, 22], [6, 33], [15, 36], [54, 22], [58, 33], [49, 36], [24, 8], [41, 8]]),
};

for (const [name, body] of Object.entries({ ...dishes, ...extras })) {
  fs.writeFileSync(path.join(out, name + '.svg'),
    `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 64 64" width="128" height="128">${body}</svg>\n`);
}
console.log(Object.keys(dishes).length + ' dishes, ' + Object.keys(extras).length + ' extras written to ' + out);

// A contact sheet to look over, one tile per icon.
const all = Object.entries({ ...dishes, ...extras });
const cols = 7;
const sheet = all.map(([n, b], i) => {
  const x = (i % cols) * 110, y = Math.floor(i / cols) * 110;
  return `<g transform="translate(${x + 23} ${y + 8})">${b}</g><text x="${x + 55}" y="${y + 90}" font-family="sans-serif" font-size="10" text-anchor="middle" fill="${INK}">${n}</text>`;
}).join('');
const h = Math.ceil(all.length / cols) * 110;
fs.writeFileSync(path.join(__dirname, 'icons-sheet.html'),
  `<!doctype html><body style="margin:0;background:#F7EEDB"><svg width="${cols * 110}" height="${h}" viewBox="0 0 ${cols * 110} ${h}">${sheet}</svg></body>`);
