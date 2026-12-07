// Copies the approved 0.2.0 art into assets/, lists it in the manifest and writes the design layout data.
// Run from the repo root: node design/updates/2026-12-07/install.js   (safe to run again)
const fs = require('fs');
const path = require('path');
const crypto = require('crypto');
const ROOT = path.join(__dirname, '../../..');
const here = (...p) => path.join(__dirname, ...p);
const json = (p) => JSON.parse(fs.readFileSync(p, 'utf8'));
const blobs = { ...json(here('blobs.json')), ...json(here('blobs-farm.json')) };

const files = []; // [asset key, SVG text, design blob id or null]
const add = (key, from, blob, change = (s) => s) => files.push([key, change(fs.readFileSync(here(from), 'utf8')), blob || null]);

const dishes = fs.readdirSync(here('icons')).map((f) => f.replace('.svg', '')).filter((n) => !['star', 'recipe_card', 'sprinkler', 'sprinkler_quality'].includes(n));
dishes.forEach((n) => add('dishes/' + n, `icons/${n}.svg`, blobs[n]));
['star', 'recipe_card'].forEach((n) => add('ui/icons/' + n, `icons/${n}.svg`, blobs[n]));
// World sprites keep their ground anchor at (0, 0) (Appendix E2). The icon's feet are at (32, 54).
['sprinkler', 'sprinkler_quality'].forEach((n) => add('props/' + n, `icons/${n}.svg`, null, (s) =>
  s.replace('viewBox="0 0 64 64"', 'viewBox="-32 -54 64 64"').replace(/(<svg[^>]*>)([\s\S]*)(<\/svg>)/, '$1<g transform="translate(-32 -54)">$2</g>$3')));

add('portraits/chef', 'art/chef.svg', blobs.chef);
const inns = ['boarded_up_inn', 'reopened_kitchen', 'dining_room', 'garden_tables', 'valley_restaurant'];
inns.forEach((n, i) => add(`buildings/inn_lv${i + 1}_${n}`, `art/inn_lv${i + 1}_${n}.svg`, blobs['inn_lv' + (i + 1)]));
['village_inn_closed', 'village_inn_open'].forEach((n) => add('scenes/' + n, `art/${n}.svg`, null));

add('scenes/farm_world_map_east', 'art/farm/farm_world_map_east.svg', blobs.east);
['footbridge_broken', 'footbridge_mended'].forEach((n) => add('farm/' + n, `art/farm/${n}.svg`, blobs[n]));
for (const f of fs.readdirSync(here('art/farm/lots')).sort()) add('farm/lots/' + f.replace('.svg', ''), 'art/farm/lots/' + f, blobs[f.replace('.svg', '')]);
for (const f of fs.readdirSync(here('art/farm/fences')).sort()) add('farm/fences/' + f.replace('.svg', ''), 'art/farm/fences/' + f, null);

const manifestPath = path.join(ROOT, 'assets/asset-manifest.json');
const before = fs.readFileSync(manifestPath, 'utf8');
const manifest = JSON.parse(before);
const eol = before.includes('\r\n') ? '\r\n' : '\n';
for (const [key, text, blob] of files) {
  const file = `assets/${key}.svg`;
  fs.mkdirSync(path.dirname(path.join(ROOT, file)), { recursive: true });
  fs.writeFileSync(path.join(ROOT, file), text);
  const entry = { key, file, blob, present: true, sha256: crypto.createHash('sha256').update(text).digest('hex'), source: 'design update 0.2.0 (7 Dec 2026)' };
  const at = manifest.assets.findIndex((a) => a.key === key);
  if (at < 0) manifest.assets.push(entry); else manifest.assets[at] = entry;
}
let out = JSON.stringify(manifest, null, 1).replace(/\n/g, eol);
if (before.endsWith('\n')) out += eol;
fs.writeFileSync(manifestPath, out);

// Layout data. The game's own copies under Resources/Raw/content are changed by the Phase 23 run.
const east = json(here('farm-layout-east.json'));
const layout = {
  _source: 'Design update 0.2.0 (7 Dec 2026), gen-world.js. Adds to farm-layout.json: world width, the east map section, the footbridge, four lots and their fields.',
  W: east.W, H: east.H,
  eastMap: { img: 'asset:scenes/farm_world_map_east', x: 1480, y: 0, w: 800, h: 700 },
  footbridge: { box: east.footbridge.box, broken: 'asset:farm/footbridge_broken', mended: 'asset:farm/footbridge_mended' },
  lots: east.lots, fields: east.fields
};
fs.writeFileSync(path.join(ROOT, 'design/layout/farm-layout-east.json'), JSON.stringify(layout, null, 1) + '\n');

const villagePath = path.join(ROOT, 'design/layout/village-layout.json');
const villageText = fs.readFileSync(villagePath, 'utf8');
if (!villageText.includes('"inn"')) {
  // Added as text so the file keeps its own number and line formatting.
  const nl = villageText.includes('\r\n') ? '\r\n' : '\n';
  const entry = (values) => '"inn": [' + nl + values.map((v) => '   ' + v).join(',' + nl) + nl + '  ]';
  const add = { boxes: entry([318, 10, 100, 82]), labels: entry([366, 94]) };
  let text = villageText;
  for (const key of ['boxes', 'labels']) {
    const from = text.indexOf('"' + key + '"');
    const end = text.indexOf(nl + ' }', from);
    text = text.slice(0, end) + ',' + nl + '  ' + add[key] + text.slice(end);
  }
  JSON.parse(text);
  fs.writeFileSync(villagePath, text);
}
console.log('installed', files.length, 'files; manifest now has', manifest.assets.length);
