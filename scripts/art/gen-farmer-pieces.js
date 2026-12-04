// Authored art for the character creator (Phase 17): sixteen more pieces of clothing and held items, in the flat style and the
// 110 x 122 frame (viewBox -54 -110 110 122, origin at the feet) of the approved farmer layers.
// Phase 19 adds Grandpa for the practice farm: short grey hair, a moustache, a walking stick, and his portrait (portraits/grandpa.svg,
// the same layers at scale 3 like the other portraits).
//   node scripts/art/gen-farmer-pieces.js     (writes assets/farmer/<piece>.svg and adds them to assets/asset-manifest.json)
// Re-running it rewrites the same files and leaves the manifest as it is.
const fs = require('fs');
const crypto = require('crypto');

const INK = '#5A4334';
const SOURCE = 'Phase 17 authored farmer piece (scripts/art/gen-farmer-pieces.js)';
const SOURCE19 = 'Phase 19 authored piece for Grandpa (scripts/art/gen-farmer-pieces.js)';
const PHASE19 = new Set(['hairf_short_grey', 'moustache', 'item_stick']);
const head = '<svg xmlns="http://www.w3.org/2000/svg" viewBox="-54.0 -110.0 110.0 122.0" width="330" height="366" preserveAspectRatio="xMidYMid slice"><defs></defs>';

const path = (d, fill, w, stroke = INK) => `<path d="${d}" fill="${fill}" stroke="${stroke}" stroke-width="${w}" stroke-linejoin="round" stroke-linecap="round"></path>`;
const line = (d, colour, w) => `<path d="${d}" fill="none" stroke="${colour}" stroke-width="${w}" stroke-linejoin="round" stroke-linecap="round"></path>`;
const ell = (cx, cy, rx, ry, fill, w, extra = '') => `<ellipse cx="${cx}" cy="${cy}" rx="${rx}" ry="${ry}" fill="${fill}" stroke="${INK}" stroke-width="${w}" stroke-linejoin="round" stroke-linecap="round"${extra}></ellipse>`;
const circ = (cx, cy, r, fill, w) => `<circle cx="${cx}" cy="${cy}" r="${r}" fill="${fill}" stroke="${INK}" stroke-width="${w}" stroke-linejoin="round" stroke-linecap="round"></circle>`;
// A stroked line with an outline under it, as the can handle and the rod are drawn.
const cord = (d, colour, w) => line(d, INK, w + 2) + line(d, colour, w);

const TORSO = 'M-15.0 -13.0 q-2 -25 15 -26 q17 1 15 26 Z';
const sleeves = (fill) =>
  ell(-16, -25, 5, 9, fill, 1.6, ' transform="rotate(16.0 -16.0 -25.0)"') +
  ell(16, -25, 5, 9, fill, 1.6, ' transform="rotate(-16.0 16.0 -25.0)"');

const CREAM = '#F3EAD6';
const pieces = {};

// ---- tops ----
pieces.top_vest = head
  + sleeves(CREAM)
  + path(TORSO, '#6F93A3', 1.8)
  + line('M-12.5 -22.0 Q0.0 -20.0 12.5 -22.0', '#58798A', 1.6)
  + line('M-13.5 -30.0 Q0.0 -28.0 13.5 -30.0', '#58798A', 1.6)
  + line('M0.0 -38.0 L0.0 -15.0', INK, 1.1)
  + '</svg>';

pieces.top_polo = head
  + path(TORSO, '#D98B6B', 1.8)
  + sleeves('#D98B6B')
  + path('M-8.0 -39.0 L0.0 -31.0 L-9.5 -31.5 Z', '#B96F52', 1.2)
  + path('M8.0 -39.0 L0.0 -31.0 L9.5 -31.5 Z', '#B96F52', 1.2)
  + line('M0.0 -31.0 L0.0 -22.0', INK, 1.0)
  + circ(0, -28.5, 1.0, CREAM, 0.6) + circ(0, -25.0, 1.0, CREAM, 0.6)
  + '</svg>';

pieces.top_dots = head
  + path(TORSO, '#C98F5A', 1.8)
  + sleeves('#C98F5A')
  + line('M-7.0 -38.0 q7 6 14 0', '#A8743F', 2.2)
  + [[-8, -30], [6, -31], [-2, -24], [9, -22], [-10, -19], [1, -17]].map(([x, y]) => circ(x, y, 1.9, CREAM, 0.7)).join('')
  + '</svg>';

pieces.top_bib = head
  + path(TORSO, CREAM, 1.8)
  + sleeves(CREAM)
  + cord('M-7.0 -34.0 L-9.0 -38.5', '#5F7EA8', 2.2)
  + cord('M7.0 -34.0 L9.0 -38.5', '#5F7EA8', 2.2)
  + path('M-9.0 -34.0 L9.0 -34.0 L10.0 -16.0 Q0.0 -14.0 -10.0 -16.0 Z', '#5F7EA8', 1.6)
  + path('M-4.5 -27.0 L4.5 -27.0 L4.5 -21.0 L-4.5 -21.0 Z', '#46628A', 1.0)
  + '</svg>';

// ---- bottoms (the same two legs as the others, 15 units tall) ----
const legL = 'M-10.8 -0.0L-2.2 -0.3L-2.2 -14.6L-11.1 -15.1Z';
const legR = 'M2.4 0.4L11.0 0.3L11.0 -15.1L2.0 -15.0Z';

pieces.legs_cargo = head
  + path(legL, '#8C8A5A', 1.6)
  + path('M-11.0 -11.5 L-6.5 -11.5 L-6.5 -6.0 L-11.0 -6.0 Z', '#6F6D44', 1.0)
  + line('M-11.0 -9.5 L-6.5 -9.5', INK, 0.7)
  + path(legR, '#8C8A5A', 1.6)
  + path('M6.5 -11.5 L11.0 -11.5 L11.0 -6.0 L6.5 -6.0 Z', '#6F6D44', 1.0)
  + line('M6.5 -9.5 L11.0 -9.5', INK, 0.7)
  + '</svg>';

pieces.legs_rolled = head
  + path(legL, '#6C86A8', 1.6)
  + path('M-10.9 -4.5 L-2.2 -4.8 L-2.2 -0.3 L-10.8 0.0 Z', '#A9BAD2', 1.0)
  + path(legR, '#6C86A8', 1.6)
  + path('M2.3 -4.5 L11.0 -4.7 L11.0 0.3 L2.4 0.4 Z', '#A9BAD2', 1.0)
  + '</svg>';

pieces.legs_wide = head
  + path('M-14.0 -0.0 L-2.2 -0.3 L-2.2 -14.6 L-11.1 -15.1 Z', '#B8896B', 1.6)
  + line('M-7.5 -14.5 L-8.6 -1.0', '#9A6F52', 1.0)
  + path('M2.4 0.4 L14.0 0.3 L11.0 -15.1 L2.0 -15.0 Z', '#B8896B', 1.6)
  + line('M6.0 -14.5 L8.2 -1.0', '#9A6F52', 1.0)
  + '</svg>';

// ---- shoes (feet at x -6.5 and 6.5) ----
pieces.shoes_sandals = head
  + ell(-6.5, 0.0, 7.0, 3.6, '#D9B98A', 1.6)
  + cord('M-11.0 -1.0 Q-6.5 -6.0 -2.0 -1.0', '#B9654C', 1.2)
  + circ(-6.5, -3.4, 1.0, '#98533E', 0.6)
  + ell(6.5, 0.0, 7.0, 3.6, '#D9B98A', 1.6)
  + cord('M2.0 -1.0 Q6.5 -6.0 11.0 -1.0', '#B9654C', 1.2)
  + circ(6.5, -3.4, 1.0, '#98533E', 0.6)
  + '</svg>';

pieces.shoes_trainers = head
  + ell(-6.5, 0.8, 7.2, 3.8, '#FBF5E8', 1.6)
  + ell(-6.5, -0.6, 6.4, 3.4, '#DFE6EE', 1.2)
  + line('M-9.5 -2.2 L-5.0 -2.6 M-9.0 -0.6 L-4.5 -1.0', '#AAB4C2', 0.8)
  + ell(6.5, 0.8, 7.2, 3.8, '#FBF5E8', 1.6)
  + ell(6.5, -0.6, 6.4, 3.4, '#DFE6EE', 1.2)
  + line('M3.5 -2.2 L8.0 -2.6 M4.0 -0.6 L8.5 -1.0', '#AAB4C2', 0.8)
  + '</svg>';

// ---- hats (the head is about 62 to 92 units above the feet) ----
pieces.hat_beret = head
  + ell(-3.0, -71.0, 26.0, 9.0, '#9A3F4F', 1.6, ' transform="rotate(-6.0 -3.0 -71.0)"')
  + path('M-1.0 -79.5 L2.0 -86.0 L3.5 -79.0 Z', '#7A2F3E', 1.2)
  + line('M-22.0 -68.0 Q-8.0 -63.0 12.0 -67.0', '#7A2F3E', 1.4)
  + '</svg>';

pieces.hat_bucket = head
  + path('M-19.0 -64.0 q0 -22 19 -22 q19 0 19 22 Z', '#8FA8B8', 1.6)
  + ell(0.0, -64.0, 27.0, 6.5, '#6F8898', 1.6)
  + line('M-18.5 -69.0 Q0.4 -66.8 18.5 -69.0', CREAM, 3.0)
  + '</svg>';

pieces.hat_flowers = head
  + cord('M-21.0 -66.0 Q0.0 -78.0 21.0 -66.0', '#6F9A62', 2.4)
  + circ(-15.0, -70.0, 3.6, '#E8A9A0', 1.1)
  + circ(-6.0, -74.0, 3.6, CREAM, 1.1)
  + circ(5.0, -74.0, 3.6, '#F3D27A', 1.1)
  + circ(14.5, -70.0, 3.6, '#B9A6D6', 1.1)
  + circ(-15.0, -70.0, 1.1, '#F3D27A', 0.5) + circ(5.0, -74.0, 1.1, '#C4553F', 0.5)
  + '</svg>';

// ---- held items (in the right hand, near x 20 to 50) ----
pieces.item_flowers = head
  + line('M26.0 -14.0 L22.0 -30.0', '#5E8050', 1.4)
  + line('M28.0 -14.0 L28.5 -33.0', '#5E8050', 1.4)
  + line('M30.0 -14.0 L35.0 -30.0', '#5E8050', 1.4)
  + circ(22.0, -31.0, 3.6, '#E8A9A0', 1.1)
  + circ(28.5, -34.5, 3.6, '#F3D27A', 1.1)
  + circ(35.0, -31.0, 3.6, '#B9A6D6', 1.1)
  + path('M22.0 -21.0 L34.0 -21.0 L29.0 -7.0 Z', '#E3C98A', 1.4)
  + line('M24.0 -17.0 L33.0 -17.0', '#C4A864', 1.0)
  + '</svg>';

pieces.item_lantern = head
  + line('M22.0 -31.0 q7 -11 14 0', INK, 2.0)
  + path('M20.0 -29.0 L38.0 -29.0 L35.0 -33.5 L23.0 -33.5 Z', '#474E58', 1.4)
  + path('M21.0 -29.0 L37.0 -29.0 L37.0 -11.0 L21.0 -11.0 Z', '#5F6772', 1.5)
  + path('M24.0 -26.0 L34.0 -26.0 L34.0 -14.0 L24.0 -14.0 Z', '#F6D27A', 1.0)
  + line('M29.0 -26.0 L29.0 -14.0', '#E0A94A', 1.0)
  + path('M20.0 -11.0 L38.0 -11.0 L36.0 -8.5 L22.0 -8.5 Z', '#474E58', 1.2)
  + '</svg>';

pieces.item_trowel = head
  + cord('M24.0 -7.0 L24.0 -25.0', '#8A5A3A', 3.0)
  + path('M18.5 -25.0 L29.5 -25.0 L24.0 -44.0 Z', '#A7ADB0', 1.4)
  + line('M24.0 -27.0 L24.0 -39.0', '#8A9094', 1.2)
  + '</svg>';

pieces.item_seeds = head
  + path('M18.0 -9.0 Q15.5 -20.0 22.0 -27.0 L36.0 -27.0 Q42.5 -20.0 40.0 -9.0 Z', '#E0C9A0', 1.6)
  + line('M18.5 -12.0 Q29.0 -9.0 39.5 -12.0', '#C4AA7A', 1.2)
  + line('M22.0 -27.0 Q29.0 -31.5 36.0 -27.0', '#8A5A3A', 2.0)
  + path('M24.0 -22.0 L34.0 -22.0 L34.0 -14.0 L24.0 -14.0 Z', CREAM, 1.0)
  + line('M29.0 -15.0 q-3 -3 0 -6 M29.0 -15.0 q3 -3 0 -6', '#5E8050', 1.0)
  + '</svg>';

// ---- Grandpa (Phase 19): the rest of him is the existing man's face, plaid top, cord trousers, wellies and flat cap ----
pieces.hairf_short_grey = head
  + path('M-22.0 -56.0 q2 -26 22 -24 q20 -2 22 24 q-6 -10 -14 -10 q-8 6 -18 2 q-6 2 -12 8 Z', '#C9CBCF', 1.6)
  + line('M-14.0 -70.0 q6 -5 12 -3', '#E6E7EA', 1.4)
  + '</svg>';

// Drawn right after the face: a soft handlebar between the nose and the mouth.
pieces.moustache = head
  + path('M-10.0 -49.0 q5 -4 10 -1.0 q5 -3 10 1.0 q-5 4.5 -10 0.5 q-5 4 -10 -0.5 Z', '#D6D7DB', 1.2)
  + line('M-10.0 -49.0 q-2.5 1.5 -1.5 3.5 M10.0 -49.0 q2.5 1.5 1.5 3.5', '#D6D7DB', 1.4)
  + '</svg>';

// A walking stick in the right hand, with a crook.
pieces.item_stick = head
  + cord('M22.0 -2.0 L22.0 -38.0', '#8A5A3A', 3.0)
  + cord('M22.0 -38.0 q0 -7 6.5 -6.0', '#8A5A3A', 3.0)
  + path('M19.0 -2.0 L25.0 -2.0 L25.0 0.0 L19.0 0.0 Z', '#5A4334', 0.8)
  + '</svg>';

// ---- write the files and register them ----
const dir = 'assets/farmer';
const manifestPath = 'assets/asset-manifest.json';
const original = fs.readFileSync(manifestPath, 'utf8');
const crlf = original.includes('\r\n');
const text = original.replace(/\r\n/g, '\n');
const manifest = JSON.parse(text.replace(/^﻿/, ''));
if (JSON.stringify(manifest, null, 1) !== text.replace(/^﻿/, '').replace(/\n$/, '')) {
  throw new Error('The manifest would be rewritten in a different layout; refusing to touch it.');
}

let added = 0;
for (const [name, svg] of Object.entries(pieces)) {
  const file = `${dir}/${name}.svg`;
  fs.writeFileSync(file, svg);
  const bytes = Buffer.from(svg, 'utf8');
  const entry = {
    key: `farmer/${name}`,
    file,
    blob: crypto.createHash('md5').update(bytes).digest('hex'),
    present: true,
    sha256: crypto.createHash('sha256').update(bytes).digest('hex'),
    source: PHASE19.has(name) ? SOURCE19 : SOURCE,
  };
  const index = manifest.assets.findIndex((a) => a.key === entry.key);
  if (index >= 0) manifest.assets[index] = entry;
  else {
    manifest.assets.push(entry);
    added++;
  }
}
// ---- Grandpa's portrait: his layers one on another, at scale 3 in the frame the other portraits use ----
const inner = (name) => fs.readFileSync(`${dir}/${name}.svg`, 'utf8').replace(/^<svg[^>]*>(<defs><\/defs>)?/, '').replace(/<\/svg>$/, '');
const portraitLayers = ['legs_cord', 'shoes_wellies', 'top_plaid', 'skin_1', 'face_man', 'moustache', 'hairf_short_grey', 'hat_flat', 'item_stick'];
const portrait = '<svg xmlns="http://www.w3.org/2000/svg" viewBox="-131.0 -341.0 298.0 382.0" width="447" height="573" preserveAspectRatio="xMidYMid slice"><defs></defs>'
  + '<g transform="translate(0.0 0.0) scale(3.000)">' + portraitLayers.map(inner).join('') + '</g></svg>';
fs.writeFileSync('assets/portraits/grandpa.svg', portrait);
{
  const bytes = Buffer.from(portrait, 'utf8');
  const entry = {
    key: 'portraits/grandpa',
    file: 'assets/portraits/grandpa.svg',
    blob: crypto.createHash('md5').update(bytes).digest('hex'),
    present: true,
    sha256: crypto.createHash('sha256').update(bytes).digest('hex'),
    source: 'Phase 19 authored portrait (scripts/art/gen-farmer-pieces.js)',
  };
  const index = manifest.assets.findIndex((a) => a.key === entry.key);
  if (index >= 0) manifest.assets[index] = entry;
  else {
    manifest.assets.push(entry);
    added++;
  }
}
let out = JSON.stringify(manifest, null, 1);
if (text.endsWith('\n')) out += '\n';
fs.writeFileSync(manifestPath, crlf ? out.replace(/\n/g, '\r\n') : out);
console.log(`${Object.keys(pieces).length} pieces written, ${added} added to the manifest`);
