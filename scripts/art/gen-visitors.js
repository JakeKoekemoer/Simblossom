// Authored art for the bench visitors (SB-28): node scripts/art/gen-visitors.js  (writes assets/props/visitor_<id>_a|b.svg)
const fs = require('fs');
const INK = '#5A4334';
const head = '<svg xmlns="http://www.w3.org/2000/svg" viewBox="-32 -64 64 64" width="128" height="128" preserveAspectRatio="xMidYMid slice"><defs></defs>';
const shadow = (rx) => `<ellipse cx="0" cy="-1.500" rx="${rx}" ry="3.500" fill="${INK}" opacity="0.14"></ellipse>`;
const st = (w) => `stroke="${INK}" stroke-width="${w}" stroke-linejoin="round" stroke-linecap="round"`;

function robin(b) {
  const lift = b ? 3 : 0;
  const hx = b ? 8 : 9, hy = (b ? -33 : -31) - 0;
  return head + shadow(14)
    + `<path d="M-9 ${-19 - lift} L-26 ${-13 - lift} L-24 ${-22 - lift} Z" fill="#7C5434" ${st(1.6)}></path>`
    + `<path d="M-4 -9 L-4 -1 M4 -9 L4 -1 M-7 -1 L-1 -1 M1 -1 L7 -1" fill="none" ${st(1.8)}></path>`
    + `<ellipse cx="0" cy="${-19 - lift}" rx="14" ry="11.500" fill="#9A6B46" ${st(1.8)}></ellipse>`
    + `<ellipse cx="6" cy="${-16 - lift}" rx="8.500" ry="8.500" fill="#E2784B" ${st(1.2)}></ellipse>`
    + `<path d="M-8 ${-20 - lift} Q-2 ${-27 - lift - (b ? 4 : 0)} 5 ${-19 - lift} Q-2 ${-14 - lift} -8 ${-20 - lift} Z" fill="#7C5434" ${st(1.4)}></path>`
    + `<circle cx="${hx}" cy="${hy}" r="8.500" fill="#9A6B46" ${st(1.8)}></circle>`
    + `<path d="M${hx + 8} ${hy - 1} L${hx + 17} ${hy + (b ? -4 : 0)} L${hx + 8} ${hy + 3} Z" fill="#F3D27A" ${st(1.2)}></path>`
    + `<circle cx="${hx + 3}" cy="${hy - 2}" r="1.700" fill="${INK}"></circle></svg>`;
}

function butterfly(b) {
  const wing = b
    ? `<ellipse cx="-4" cy="-34" rx="4.500" ry="14" fill="#F0A24A" ${st(1.6)}></ellipse><ellipse cx="4" cy="-34" rx="4.500" ry="14" fill="#F0A24A" ${st(1.6)}></ellipse>`
    : `<ellipse cx="-12" cy="-40" rx="11" ry="14" transform="rotate(-25 -12 -40)" fill="#F0A24A" ${st(1.6)}></ellipse><ellipse cx="12" cy="-40" rx="11" ry="14" transform="rotate(25 12 -40)" fill="#F0A24A" ${st(1.6)}></ellipse>`
      + `<ellipse cx="-8" cy="-24" rx="7.500" ry="9" transform="rotate(20 -8 -24)" fill="#F6E3AE" ${st(1.4)}></ellipse><ellipse cx="8" cy="-24" rx="7.500" ry="9" transform="rotate(-20 8 -24)" fill="#F6E3AE" ${st(1.4)}></ellipse>`
      + `<circle cx="-13" cy="-42" r="2.600" fill="${INK}"></circle><circle cx="13" cy="-42" r="2.600" fill="${INK}"></circle>`;
  return head + shadow(8) + wing
    + `<ellipse cx="0" cy="-30" rx="2.600" ry="12" fill="${INK}"></ellipse>`
    + `<path d="M0 -41 Q-4 -50 -8 -52 M0 -41 Q4 -50 8 -52" fill="none" ${st(1.2)}></path></svg>`;
}

function hedgehog(b) {
  if (b) {
    // curled into a ball of spikes
    let spikes = '';
    for (let i = 0; i < 16; i++) {
      const a = (i / 16) * Math.PI * 2, r1 = 16, r2 = 24;
      spikes += `M${(Math.cos(a) * r1).toFixed(1)} ${(-18 + Math.sin(a) * r1).toFixed(1)} L${(Math.cos(a + 0.2) * r2).toFixed(1)} ${(-18 + Math.sin(a + 0.2) * r2).toFixed(1)} L${(Math.cos(a + 0.4) * r1).toFixed(1)} ${(-18 + Math.sin(a + 0.4) * r1).toFixed(1)} `;
    }
    return head + shadow(18) + `<path d="${spikes}" fill="#7C5434" ${st(1.4)}></path><circle cx="0" cy="-18" r="16" fill="#9A6B46" ${st(1.8)}></circle><path d="M-12 -22 Q0 -30 12 -22 M-14 -14 Q0 -24 14 -14" fill="none" stroke="${INK}" stroke-width="1.200" opacity="0.5"></path></svg>`;
  }
  const spikes = 'M-22 -12 L-24 -22 L-17 -20 L-17 -31 L-9 -26 L-6 -37 L1 -29 L7 -36 L10 -27 L18 -30 L17 -20 L23 -17 L20 -9 Z';
  return head + shadow(20)
    + `<path d="M-14 -3 L-14 -9 M-4 -3 L-4 -9 M8 -3 L8 -9 M17 -3 L17 -9" fill="none" ${st(3)}></path>`
    + `<path d="${spikes}" fill="#7C5434" ${st(1.8)}></path>`
    + `<path d="M12 -12 Q26 -14 30 -7 Q27 -3 16 -4 Z" fill="#E8C9A0" ${st(1.6)}></path>`
    + `<circle cx="30" cy="-7" r="2.200" fill="${INK}"></circle><circle cx="20" cy="-10" r="1.600" fill="${INK}"></circle></svg>`;
}

function cat(b) {
  const tail = b
    ? `<path d="M-14 -8 Q-32 -10 -30 -30 Q-29 -38 -24 -36" fill="none" ${st(5)}></path><path d="M-14 -8 Q-32 -10 -30 -30 Q-29 -38 -24 -36" fill="none" stroke="#9B9B9B" stroke-width="2.600" stroke-linecap="round"></path>`
    : `<path d="M-14 -8 Q-32 -4 -29 -16 Q-27 -22 -21 -18" fill="none" ${st(5)}></path><path d="M-14 -8 Q-32 -4 -29 -16 Q-27 -22 -21 -18" fill="none" stroke="#9B9B9B" stroke-width="2.600" stroke-linecap="round"></path>`;
  const eyes = b
    ? `<path d="M2 -38 Q5 -35 8 -38 M12 -38 Q15 -35 18 -38" fill="none" ${st(1.4)}></path>`
    : `<ellipse cx="5" cy="-38" rx="2" ry="3" fill="#F3D27A" ${st(1)}></ellipse><ellipse cx="15" cy="-38" rx="2" ry="3" fill="#F3D27A" ${st(1)}></ellipse><path d="M5 -40 L5 -36 M15 -40 L15 -36" stroke="${INK}" stroke-width="1"></path>`;
  return head + shadow(18) + tail
    + `<path d="M-16 -2 Q-18 -26 -4 -34 L14 -34 Q20 -20 16 -2 Z" fill="#9B9B9B" ${st(1.8)}></path>`
    + `<path d="M-12 -12 L-4 -14 M-13 -20 L-4 -22 M-8 -28 L0 -29" fill="none" stroke="#6F6F6F" stroke-width="1.800" stroke-linecap="round"></path>`
    + `<path d="M4 -2 L4 -16 M14 -2 L14 -16" fill="none" ${st(4)}></path>`
    + `<circle cx="10" cy="-42" r="11" fill="#9B9B9B" ${st(1.8)}></circle>`
    + `<path d="M0 -50 L1 -60 L8 -52 Z M12 -52 L19 -60 L21 -48 Z" fill="#9B9B9B" ${st(1.6)}></path>`
    + eyes
    + `<path d="M9 -34 L11 -33 L13 -34 Z" fill="#E8A9A0" ${st(0.9)}></path>`
    + `<path d="M-1 -33 L-8 -34 M-1 -31 L-8 -30 M21 -33 L28 -34 M21 -31 L28 -30" fill="none" stroke="${INK}" stroke-width="0.9"></path></svg>`;
}

const kinds = { robin, butterfly, hedgehog, cat };
for (const [id, f] of Object.entries(kinds)) {
  fs.writeFileSync(`assets/props/visitor_${id}_a.svg`, f(0));
  fs.writeFileSync(`assets/props/visitor_${id}_b.svg`, f(1));
}
console.log('written');
