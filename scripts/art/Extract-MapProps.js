// P15.6: lifts small props that were baked into the farm base map out of it, so they can be drawn as sorted sprites (a baked prop cannot
// be drawn in front of a building). Each prop is a run of neighbouring elements; the run is found by growing from a seed element while the
// next element's box touches the run's box.
//   node scripts/art/Extract-MapProps.js            (dry run: prints each run)
//   node scripts/art/Extract-MapProps.js --write    (writes assets/props/map_<name>.svg and removes the run from the base map)
const fs = require("fs");
const path = require("path");
const root = path.resolve(__dirname, "..", "..");
const mapFile = path.join(root, "assets", "scenes", "farm_world_map_nobuildings.svg");
let svg = fs.readFileSync(mapFile, "utf8");

// name -> a seed point in svg coordinates (world x - 760, world y - 200) that lies on the prop
const SEEDS = JSON.parse(process.argv.find((a) => a.startsWith("--seeds="))?.slice(8) ?? "{}");

function pathBox(d) {
  const tokens = d.match(/[a-zA-Z]|-?\d*\.?\d+(?:e-?\d+)?/g) || [];
  let i = 0, cmd = "", x = 0, y = 0, sx = 0, sy = 0;
  const xs = [], ys = [];
  const num = () => parseFloat(tokens[i++]);
  const add = (px, py) => { xs.push(px); ys.push(py); };
  while (i < tokens.length) {
    if (/[a-zA-Z]/.test(tokens[i])) cmd = tokens[i++];
    const rel = cmd === cmd.toLowerCase();
    switch (cmd.toUpperCase()) {
      case "M": { const nx = num(), ny = num(); x = rel ? x + nx : nx; y = rel ? y + ny : ny; sx = x; sy = y; add(x, y); cmd = rel ? "l" : "L"; break; }
      case "L": { const nx = num(), ny = num(); x = rel ? x + nx : nx; y = rel ? y + ny : ny; add(x, y); break; }
      case "H": { const nx = num(); x = rel ? x + nx : nx; add(x, y); break; }
      case "V": { const ny = num(); y = rel ? y + ny : ny; add(x, y); break; }
      case "Q": { const cx = num(), cy = num(), nx = num(), ny = num(); add(rel ? x + cx : cx, rel ? y + cy : cy); x = rel ? x + nx : nx; y = rel ? y + ny : ny; add(x, y); break; }
      case "C": { const a = num(), b = num(), c = num(), e = num(), nx = num(), ny = num(); add(rel ? x + a : a, rel ? y + b : b); add(rel ? x + c : c, rel ? y + e : e); x = rel ? x + nx : nx; y = rel ? y + ny : ny; add(x, y); break; }
      case "A": { const rx = num(); num(); num(); num(); num(); const nx = num(), ny = num(); x = rel ? x + nx : nx; y = rel ? y + ny : ny; add(x - rx, y); add(x + rx, y); add(x, y); break; }
      case "Z": x = sx; y = sy; break;
      default: i++;
    }
  }
  return xs.length ? [Math.min(...xs), Math.min(...ys), Math.max(...xs), Math.max(...ys)] : null;
}

function box(el) {
  const num = (n) => { const m = el.match(new RegExp(`\\s${n}="(-?[\\d.]+)"`)); return m ? parseFloat(m[1]) : 0; };
  if (el.startsWith("<ellipse")) return [num("cx") - num("rx"), num("cy") - num("ry"), num("cx") + num("rx"), num("cy") + num("ry")];
  if (el.startsWith("<circle")) return [num("cx") - num("r"), num("cy") - num("r"), num("cx") + num("r"), num("cy") + num("r")];
  if (el.startsWith("<rect")) return [num("x"), num("y"), num("x") + num("width"), num("y") + num("height")];
  const d = el.match(/\sd="([^"]+)"/);
  if (el.startsWith("<path") && d) return pathBox(d[1]);
  return null;
}

// Every element: [start, end) offsets in the file plus its box.
const defsEnd = svg.indexOf("</defs>") + 7;
const els = [];
const re = /<(path|ellipse|circle|rect)\b[^>]*>\s*<\/\1>/g;
re.lastIndex = defsEnd;
let m;
while ((m = re.exec(svg))) els.push({ start: m.index, end: m.index + m[0].length, text: m[0], box: box(m[0]) });

const touches = (a, b, pad = 3) => a && b && a[0] - pad <= b[2] && a[2] + pad >= b[0] && a[1] - pad <= b[3] && a[3] + pad >= b[1];
const union = (a, b) => [Math.min(a[0], b[0]), Math.min(a[1], b[1]), Math.max(a[2], b[2]), Math.max(a[3], b[3])];

const runs = {};
for (const [name, [sx, sy]] of Object.entries(SEEDS)) {
  // the seed element: the smallest element whose box holds the point
  let seed = -1, best = 1e9;
  els.forEach((e, k) => { if (e.box && sx >= e.box[0] && sx <= e.box[2] && sy >= e.box[1] && sy <= e.box[3]) { const a = (e.box[2] - e.box[0]) * (e.box[3] - e.box[1]); if (a < best && !/81955f/.test(e.text)) { best = a; seed = k; } } });
  if (seed < 0) { console.log(name, "no seed element at", sx, sy); continue; }
  let lo = seed, hi = seed, b = els[seed].box;
  for (let k = seed - 1; k >= 0 && els[k].box && touches(b, els[k].box) && !/81955f/.test(els[k].text); k--) { lo = k; b = union(b, els[k].box); }
  for (let k = seed + 1; k < els.length && els[k].box && touches(b, els[k].box) && !/81955f/.test(els[k].text); k++) { hi = k; b = union(b, els[k].box); }
  runs[name] = { lo, hi, box: b };
  console.log(`${name}: elements ${lo}..${hi} (${hi - lo + 1}) world box ${b.map((v, i) => (v + (i % 2 ? 200 : 760)).toFixed(1)).join(", ")}`);
  for (let k = lo; k <= hi; k++) console.log("    ", els[k].text.replace(/\s+/g, " ").slice(0, 110));
}

if (process.argv.includes("--write")) {
  const out = [];
  for (const [name, r] of Object.entries(runs)) {
    const pad = 3;
    const [x0, y0, x1, y1] = [r.box[0] - pad, r.box[1] - pad, r.box[2] + pad, r.box[3] + pad];
    const body = els.slice(r.lo, r.hi + 1).map((e) => e.text).join("");
    const file = path.join(root, "assets", "props", `map_${name}.svg`);
    fs.writeFileSync(file, `<svg xmlns="http://www.w3.org/2000/svg" viewBox="${x0.toFixed(1)} ${y0.toFixed(1)} ${(x1 - x0).toFixed(1)} ${(y1 - y0).toFixed(1)}" width="${(x1 - x0).toFixed(1)}" height="${(y1 - y0).toFixed(1)}">${body}</svg>\n`);
    // world rect and the ground y (the bottom of what stands on the ground)
    out.push({ name, asset: `props/map_${name}`, x: +(x0 + 760).toFixed(1), y: +(y0 + 200).toFixed(1), w: +(x1 - x0).toFixed(1), h: +(y1 - y0).toFixed(1), groundY: +(r.box[3] + 200).toFixed(1) });
  }
  // remove the runs from the map, last first so offsets stay valid
  for (const r of Object.values(runs).sort((a, b) => b.lo - a.lo)) svg = svg.slice(0, els[r.lo].start) + svg.slice(els[r.hi].end);
  fs.writeFileSync(mapFile, svg);
  fs.writeFileSync(path.join(root, "scripts", "art", "map-props.out.json"), JSON.stringify(out, null, 1));
  console.log(JSON.stringify(out, null, 1));
}
