'use strict';
/* The fish off Arlo's jetty, drawn from a body profile and a light-to-dark ramp, then inked (ART.md: integer pixels,
   1 px ink outline, no gradients or noise). Ten everyday estuary fish and six ★ deep-sea oddities, each with its own
   silhouette. A ★ fish is drawn again at each size word (not scaled), and its colour morph is a tint applied in the
   game, which never touches the colours in KEEP. Ported from the fishing mockups (fishing-fish, fishing-rare). */
(() => {
  const INK = '#2a1b22', INK2 = '#3d2a2e', PUPIL = '#1b1016', WHITE = '#ffffff';
  const GLOW = '#7fe8ff', GLOW2 = '#f2feff', TOOTH = '#fffaf0';
  /* The colours a morph never changes: the outline, eyes, teeth and glow. */
  const KEEP = [INK, INK2, PUPIL, WHITE, TOOTH, GLOW, GLOW2];
  /* The size words a ★ fish rolls, and how much bigger each is drawn than Sedang. */
  const SIZES = [['kecil', .85], ['sedang', 1], ['besar', 1.2], ['jumbo', 1.45]];

  // a ramp: highlight, light, mid, dark, deep; belly b and B; fin f and F; the eye ring; a marking colour
  const C = (hi, light, mid, dark, deep, b, B, f, F, ring, mark) => ({ hi, light, mid, dark, deep, b, B, f, F, ring, mark });

  const COMMON = {
    belanak: { L: 26, H: 5.2, a: .34, ph: .36, tailW: 8, tailH: 6, fork: .62,
      dorsal: [{ from: .30, to: .43, h: 3 }, { from: .58, to: .68, h: 2 }], anal: { from: .64, to: .76, h: 2 }, pelvic: .40,
      c: C('#ffffff', '#e6ebf3', '#a9bad0', '#7a8398', '#525970', '#fffaf0', '#d9d8e6', '#c4cfdf', '#7a8398', '#f7cf6a', '#c9d3e2'), stripes: [.44, .56] },
    kakap: { L: 24, H: 6.2, a: .38, ph: .34, tailW: 7, tailH: 6, fork: .22,
      dorsal: [{ from: .22, to: .74, h: 4, spiny: true }], anal: { from: .60, to: .76, h: 3, spiny: true }, pelvic: .38,
      c: C('#ffd2b4', '#f6876a', '#d65c48', '#a8403e', '#742d35', '#ffe4d2', '#f2b39c', '#f47f5e', '#a8403e', '#ffe066', '#ffb08a'), bigEye: true, lateral: true },
    baronang: { L: 23, H: 7, a: .40, ph: .30, tailW: 6, tailH: 6, fork: .34,
      dorsal: [{ from: .18, to: .80, h: 4, spiny: true }], anal: { from: .48, to: .82, h: 3, spiny: true }, pelvic: .34,
      c: C('#fff6c8', '#f7cf6a', '#d9a443', '#a8732f', '#6f4722', '#fff3cf', '#efcf86', '#f7cf6a', '#a8732f', '#fff0b3', '#b3f1f5'),
      spots: { cols: 4, rows: 3, u0: .34, v0: .3, du: .15, dv: .16 }, smallMouth: true },
    kembung: { L: 26, H: 4.6, a: .36, ph: .30, tailW: 8, tailH: 6, fork: .72,
      dorsal: [{ from: .28, to: .42, h: 3, spiny: true }, { from: .56, to: .66, h: 2 }], anal: { from: .58, to: .68, h: 2 }, pelvic: .40,
      c: C('#e6fbff', '#d9eef8', '#3db3e0', '#2c86c7', '#255fa3', '#fffaf0', '#d9d8e6', '#9fd3fb', '#2c86c7', '#f2feff', '#255fa3'), zigzag: true, finlets: true },
    tembang: { L: 18, H: 3.6, a: .32, ph: .34, tailW: 6, tailH: 4, fork: .72,
      dorsal: [{ from: .40, to: .56, h: 2 }], anal: { from: .66, to: .76, h: 1 }, pelvic: .46,
      c: C('#ffffff', '#e4f4ff', '#9fd3fb', '#6a7fd6', '#3a4585', '#ffffff', '#d6def5', '#c2e6ff', '#6a7fd6', '#ffe066', '#ffe066'), stripe: .48 },
    bawal: { L: 20, H: 8.4, a: .45, ph: .20, tailW: 9, tailH: 7, fork: .9,
      dorsal: [{ from: .40, to: .78, h: 4, falcate: true }], anal: { from: .44, to: .80, h: 4, falcate: true }, pelvic: -1,
      c: C('#ffffff', '#f1f4ff', '#c8cde6', '#9a9fc4', '#65627f', '#fffcf2', '#d6def5', '#d9d8e6', '#8b8aa8', '#f4f3f7', '#e4dcf5'), smallMouth: true },
    lele: { L: 28, H: 4.4, a: .30, ph: .42, tailW: 6, tailH: 5, fork: .45,
      dorsal: [{ from: .24, to: .34, h: 4, spiny: true }], anal: { from: .55, to: .88, h: 2 }, pelvic: .44,
      c: C('#e2e1ee', '#b3b3cb', '#8b8aa8', '#65627f', '#46425a', '#f4f3f7', '#d9d8e6', '#b3b3cb', '#65627f', '#c3a2ff', '#65627f'), whiskers: true },
    sidat: { L: 40, H: 2.8, shape: 'eel', tailW: 4, tailH: 2.6, fork: -1, wave: [.32, 1.3],
      dorsal: [{ from: .36, to: 1, h: 2, flat: true }], anal: { from: .56, to: 1, h: 2, flat: true }, pelvic: -1,
      c: C('#d8f28a', '#9fd65e', '#6dbb4e', '#4a9848', '#347647', '#fff1d2', '#e6c286', '#86cc55', '#4a9848', '#ffe066', '#347647') },
    kerapu: { L: 25, H: 6.6, a: .38, ph: .38, tailW: 6, tailH: 5.5, fork: -1,
      dorsal: [{ from: .22, to: .78, h: 3, spiny: true }], anal: { from: .60, to: .78, h: 3 }, pelvic: .38,
      c: C('#ffd9a0', '#eeb06e', '#cf8a4c', '#a8643a', '#7a452e', '#fff1d2', '#e6c286', '#cf8a4c', '#7a452e', '#ffe066', '#7a452e'),
      spots: { cols: 6, rows: 4, u0: .26, v0: .2, du: .11, dv: .17 }, bigMouth: true },
    lentera: { L: 20, H: 4.2, a: .30, ph: .36, tailW: 6, tailH: 4.5, fork: .6,
      dorsal: [{ from: .45, to: .58, h: 2 }], anal: { from: .64, to: .76, h: 2 }, pelvic: .42,
      c: C('#b4c8ff', '#8aa2f0', '#5060b0', '#3a4585', '#2a2f5e', '#6a7fd6', '#5060b0', '#6a7fd6', '#3a4585', '#b3f1f5', '#7fe8ff'), bigEye: true, glow: true },
  };

  const RARE = {
    sungut: { L: 26, H: 9, shape: 'head', tailW: 6, tailH: 5, fork: -1,
      dorsal: [{ from: .62, to: .76, h: 2 }], anal: { from: .62, to: .76, h: 2 }, pelvic: -1, noEye: true, noMouth: true,
      c: C('#e2d2ff', '#b48ad6', '#8a5fb8', '#633f8f', '#3f2a5e', '#ffd4ea', '#e79ab5', '#b48ad6', '#633f8f', '#ffd4ea', GLOW),
      extra({ set, at, ox, top, fr, c }) {
        const [, my] = at(0, .56);
        for (let x = -2; x < 0; x++) for (let y = my; y <= my + 5; y++) set(ox + x, y, y === my + 5 ? c.B : c.b);   // the underbite
        for (let x = -2; x < 10; x++) set(ox + x, my, INK2);
        for (let x = -1; x < 10; x += 2) { set(ox + x, my - 1, TOOTH); set(ox + x, my - 2, x % 4 === 1 ? TOOTH : null); set(ox + x + 1, my + 1, TOOTH); if (x % 4 === 3) set(ox + x + 1, my + 2, TOOTH); }
        const [ex, ey] = at(.32, .24); set(ex, ey, TOOTH); set(ex + 1, ey, PUPIL); set(ex, ey + 1, PUPIL); set(ex + 1, ey + 1, c.deep);   // a small, cold eye
        const sx = ox + 6, sy = top[6], sway = fr === 1 ? 1 : fr === 3 ? -1 : 0;   // the lure on its stalk
        for (const [dx, dy] of [[0, -1], [0, -2], [0, -3], [0, -4], [-1, -5], [-2, -6], [-3, -6], [-4, -6], [-5, -6], [-6, -5], [-7, -4]]) set(sx + dx + (dy < -4 ? sway : 0), sy + dy, c.F);
        const lx = sx - 8 + sway, ly = sy - 2, on = fr % 2 === 0;
        for (let dy = -2; dy <= 2; dy++) for (let dx = -2; dx <= 2; dx++) if (Math.abs(dx) + Math.abs(dy) <= 2) set(lx + dx, ly + dy, Math.abs(dx) + Math.abs(dy) === 2 ? (on ? GLOW : '#b3f1f5') : GLOW2);
      } },
    taring: { L: 30, H: 4.8, a: .2, ph: .3, tailW: 6, tailH: 4, fork: .5,
      dorsal: [{ from: .16, to: .2, h: 7, spiny: true }, { from: .7, to: .78, h: 2 }], anal: { from: .7, to: .8, h: 2 }, pelvic: .5, bigEye: true, noMouth: true,
      c: C('#e6fbff', '#9ee6c4', '#3aa287', '#2b7a6c', '#1f5552', '#c2f3f6', '#9ee6c4', '#5cc9a3', '#1f5552', '#b3f1f5', GLOW),
      extra({ set, at, ox, L, fr }) {
        const [, my] = at(0, .5);
        for (let x = 0; x < 9; x++) { const h = Math.max(0, Math.round((9 - x) / 3)); for (let y = my - h; y <= my + h; y++) set(ox + x, y, '#3f2a5e'); }   // the gape
        for (const [x, n] of [[1, 7], [4, 5], [7, 3]]) for (let i = -1; i <= n; i++) set(ox + x, my + i, TOOTH);    // fangs down, past the chin
        for (const [x, n] of [[0, 6], [3, 4]]) for (let i = -1; i <= n; i++) set(ox + x, my - i, TOOTH);            // and up, past the snout
        for (let x = Math.round(L * .2); x < L * .92; x += 2) { const [px, py] = at(x / (L - 1), .86); set(px, py, (x + fr) % 4 < 2 ? GLOW : GLOW2); }
      } },
    bening: { L: 22, H: 4.6, a: .3, ph: .35, tailW: 6, tailH: 4.5, fork: .3,
      dorsal: [{ from: .5, to: .62, h: 2 }], anal: { from: .62, to: .74, h: 2 }, pelvic: .45, noEye: true, smallMouth: true,
      c: C('#c6d2f2', '#97a9da', '#6f81b9', '#5060b0', '#3a4585', '#b4c8ff', '#8aa2f0', '#97a9da', '#3a4585', '#b4c8ff', GLOW),
      extra({ set, ox, top }) {
        const x0 = ox + 1, x1 = ox + 9, base = Math.min(top[1], top[8]) + 1;   // the clear dome of its head
        for (let x = x0; x <= x1; x++) { const k = (x - x0) / (x1 - x0), h = Math.round(7 * Math.sqrt(Math.max(0, 1 - Math.pow(2 * k - 1, 2)))); for (let y = base - h; y <= base + 2; y++) set(x, y, '#d8fbff'); }
        set(x0 + 2, base - 5, WHITE); set(x0 + 3, base - 6, WHITE); set(x0 + 2, base - 4, WHITE);      // the glint on the glass
        for (let y = 0; y < 5; y++) { set(x0 + 4, base - 3 + y, '#86d964'); set(x0 + 5, base - 3 + y, '#4fb34f'); }  // a green tube of an eye, looking up
        set(x0 + 4, base - 4, '#c9f28c'); set(x0 + 5, base - 4, '#c9f28c'); set(x0 + 4, base - 3, PUPIL);
      } },
    gumpal: { L: 22, H: 7.6, shape: 'blob', tailW: 4, tailH: 3, fork: -1, droop: 1.08,
      dorsal: [{ from: .7, to: .78, h: 1 }], anal: { from: .7, to: .78, h: 1 }, pelvic: -1, noEye: true, noMouth: true, noGill: true, noPec: true,
      c: C('#ffeef4', '#ffd4ea', '#ffb0b8', '#e79ab5', '#b86a8a', '#ffeef4', '#f2c2d2', '#ffb0b8', '#b86a8a', '#ffd4ea', '#e79ab5'),
      extra({ set, at, ox, c, fr }) {
        const [, ny] = at(0, .38), sag = fr % 2;
        for (let y = ny; y < ny + 6; y++) for (let x = -3; x < 3; x++) if (!(x === -3 && (y === ny || y === ny + 5))) set(ox + x, y + sag, y > ny + 3 ? c.mid : c.light);   // the drooping nose
        set(ox - 2, ny + 1 + sag, WHITE);
        for (const [dx, dy] of [[-1, 7], [0, 8], [1, 8], [2, 8], [3, 7], [4, 7]]) set(ox + dx, ny + dy + sag, c.deep);   // the frown under it
        const [ex, ey] = at(.24, .26); set(ex, ey + 1, PUPIL); set(ex + 3, ey + 1, PUPIL); set(ex - 1, ey, c.dark); set(ex, ey, c.dark); set(ex + 3, ey, c.dark); set(ex + 4, ey, c.dark);   // sad little eyes
        set(ex + 1, ey + 3, c.dark);
      } },
    oarfish: { L: 60, H: 3.6, shape: 'ribbon', tailW: 3, tailH: 1.5, fork: -1, wave: [.28, 1.4], maxSize: 1.15,
      dorsal: [{ from: .08, to: 1, h: 2, flat: true }], anal: { from: .5, to: .5, h: 1 }, pelvic: -1,
      c: C('#ffffff', '#f1f4ff', '#c8cde6', '#9a9fc4', '#65627f', '#fffcf2', '#d6def5', '#f2545b', '#a8403e', '#f4f3f7', '#65627f'),
      extra({ set, at, top, ox, L, c, fr }) {
        for (let i = 0; i < 6; i++) { const x = ox + 1 + i * 2, y0 = top[1 + i * 2]; for (let j = 1; j <= 9 - i; j++) set(x + Math.floor(j / 3) + (j > 5 ? fr % 2 : 0), y0 - j, j === 9 - i ? c.F : c.f); }   // the red crest
        for (let x = Math.round(L * .12); x < L * .96; x += 4) { const [px, py] = at(x / (L - 1), .46); set(px, py, c.mark); set(px + 1, py + 1, c.mark); }
        const [bx, by] = at(.08, 1); for (let j = 1; j <= 8; j++) set(bx + j, by + Math.ceil(j / 2), j > 6 ? c.F : c.f);   // a long red streamer
      } },
    duri: { L: 18, H: 7.8, shape: 'round', tailW: 4, tailH: 4, fork: 0,
      dorsal: [{ from: .66, to: .74, h: 2 }], anal: { from: .66, to: .74, h: 2 }, pelvic: -1, bigEye: true, noMouth: true,
      c: C('#fff6c8', '#ffe066', '#ffa94d', '#e0803a', '#a8562e', '#fffcf2', '#ffe9b0', '#ffd86a', '#a8562e', WHITE, '#a8562e'),
      spots: { cols: 3, rows: 2, u0: .42, v0: .22, du: .15, dv: .18 },
      extra({ set, at, top, bot, ox, L, c, fr }) {
        for (let x = 1; x < L - 1; x += 2) { const up = (x + fr) % 4 === 0 ? 3 : 2; for (let j = 1; j <= up; j++) { set(ox + x, top[x] - j, j === up ? INK2 : c.F); set(ox + x, bot[x] + j, j === up ? INK2 : c.F); } }
        const [ex, ey] = at(.12, .3); for (let i = -2; i < 3; i++) set(ex + i, ey - 2 - (i < 0 ? 0 : 1) + (i < 0 ? 1 : 0), INK);   // an angry brow
        const [, my] = at(0, .6); set(ox - 1, my, INK2); set(ox - 1, my + 1, INK2); set(ox - 2, my, TOOTH); set(ox - 2, my + 1, TOOTH);
      } },
  };

  const PROFILE = {
    round: () => u => Math.max(.3, Math.sqrt(Math.max(0, 1 - Math.pow(2 * u - 1, 2)))),
    eel: () => u => u < .08 ? .65 + .35 * u / .08 : 1 - .45 * u,
    head: () => u => u < .5 ? .82 + .18 * Math.sin(u / .5 * Math.PI / 2) : 1 - .74 * Math.pow((u - .5) / .5, 1.2),
    blob: () => u => u < .45 ? .78 + .22 * Math.sin(u / .45 * Math.PI / 2) : 1 - .72 * Math.pow((u - .45) / .55, 1.3),
    ribbon: () => u => u < .06 ? .7 + .3 * u / .06 : 1 - .72 * Math.pow(u, 1.2),
    fish: sp => u => u < sp.a ? .5 + .5 * Math.sqrt(u / sp.a) : 1 - (1 - sp.ph) * Math.pow((u - sp.a) / (1 - sp.a), 1.4),
  };
  const finShape = (d, k) => d.flat ? 1 : d.falcate ? Math.pow(1 - k, .7) * (k < .1 ? .5 + k * 5 : 1)
    : d.spiny ? (k < .15 ? .4 + k / .15 * .6 : 1 - (k - .15) * .55) : Math.sin(k * Math.PI);

  /* One frame (0-3) of a fish's swim, as rows of colours (null is clear). A ★ fish gets more room for its lures,
     crests and teeth. */
  function draw(sp, fr, star) {
    const { L, H, c } = sp, W = L + sp.tailW + (star ? 10 : 6), Ht = Math.ceil(H * 2) + (star ? 20 : 14);
    const ox = star ? 6 : 4, cy = Math.floor(Ht / 2) + (star ? 3 : 1);
    const g = Array.from({ length: Ht }, () => Array(W).fill(null));
    const set = (x, y, col) => { if (col && x >= 0 && y >= 0 && x < W && y < Ht) g[y][x] = col; };
    const get = (x, y) => (x >= 0 && y >= 0 && x < W && y < Ht) ? g[y][x] : null;
    const s = [0, 1, 0, -1][fr];
    const bend = x => sp.wave ? (x < 3 ? 0 : Math.round(Math.sin(x * sp.wave[0] - fr * Math.PI / 2) * sp.wave[1]))
      : Math.round(s * Math.max(0, (x / L - .55) / .45) * 1.6);
    const prof = PROFILE[sp.shape || 'fish'](sp);
    const top = [], bot = [];
    for (let x = 0; x < L; x++) { const h = prof(x / (L - 1)) * H; top[x] = Math.round(cy - h); bot[x] = Math.round(cy + h * (sp.droop || .92)); }
    const at = (u, v) => { const x = Math.min(L - 1, Math.max(0, Math.round(u * (L - 1)))); return [ox + x, Math.round(top[x] + (bot[x] - top[x]) * v) + bend(x)]; };

    // tail first, so the body sits over its root
    const tb = bend(L - 1), root = (bot[L - 1] - top[L - 1]) / 2;
    for (let i = 0; i < sp.tailW; i++) {
      const k = i / Math.max(1, sp.tailW - 1);
      const half = sp.fork < 0 ? Math.round(root + (sp.tailH - root) * Math.sin(Math.min(1, k * 1.3) * Math.PI * .5) - (k > .8 ? (k - .8) * 6 : 0))
        : Math.round(root + (sp.tailH - root) * Math.pow(k, .8));
      const notch = sp.fork > 0 ? Math.round(sp.fork * Math.pow(k, 1.6) * sp.tailH) : 0, dy = tb + (sp.wave ? 0 : Math.round(s * k * 1.8));
      for (let y = -half; y <= half; y++) {
        if (Math.abs(y) < notch) continue;
        set(ox + L - 1 + i, cy + y + dy, Math.abs(y) === half || (k > .3 && (y + 30) % 3 === 0) ? c.F : (y < 0 ? c.f : c.mid));
      }
    }
    // body, lit from the top left; countershaded: a darker back, a light flank and belly
    for (let x = 0; x < L; x++) {
      const u = x / (L - 1), back = u > .74;
      for (let y = top[x]; y <= bot[x]; y++) {
        const v = (y - top[x]) / Math.max(1, bot[x] - top[x]);
        let col = v < .12 ? (u < .7 ? c.hi : c.light) : v < .38 ? (back ? c.dark : c.mid) : v < .62 ? (back ? c.mid : c.light) : v < .88 ? c.b : c.B;
        if (!star && x === 0 && v > .12) col = c.mid;
        set(ox + x, y + bend(x), col);
      }
    }
    // fins
    for (const d of sp.dorsal) {
      const x0 = Math.round(d.from * (L - 1)), x1 = Math.round(d.to * (L - 1));
      for (let x = x0; x <= x1; x++) {
        const k = (x - x0) / Math.max(1, x1 - x0), h = Math.max(1, Math.round(d.h * finShape(d, k)));
        for (let dy = 1; dy <= h; dy++) set(ox + x, top[x] - dy + bend(x), dy === h || (d.spiny && x % 2 === 0) ? c.F : c.f);
      }
    }
    {
      const d = sp.anal, x0 = Math.round(d.from * (L - 1)), x1 = Math.round(d.to * (L - 1));
      for (let x = x0; x <= x1; x++) {
        const k = (x - x0) / Math.max(1, x1 - x0), h = Math.max(1, Math.round(d.h * (d.flat || d.falcate ? finShape(d, k) : Math.sin(Math.min(1, k * 1.2) * Math.PI * .5 + .3))));
        for (let dy = 1; dy <= h; dy++) set(ox + x, bot[x] + dy + bend(x), dy === h || (d.spiny && x % 2 === 0) ? c.F : c.f);
      }
      if (sp.pelvic > 0) { const px = Math.round(sp.pelvic * (L - 1)), b = bot[px] + bend(px); set(ox + px, b + 1, c.f); set(ox + px + 1, b + 1, c.f); set(ox + px + 1, b + 2, c.F); set(ox + px + 2, b + 1, c.F); }
    }
    // markings
    if (sp.stripes) for (const v of sp.stripes) for (let x = Math.round(L * .26); x < L * .92; x++) { if (x % 5 === 0) continue; const [px, py] = at(x / (L - 1), v); set(px, py, c.mark); }
    if (sp.stripe) for (let x = Math.round(L * .2); x < L * .95; x++) { const [px, py] = at(x / (L - 1), sp.stripe); set(px, py, c.mark); }
    if (sp.lateral) for (let x = Math.round(L * .28); x < L * .9; x += 2) { const [px, py] = at(x / (L - 1), .36); set(px, py, c.mark); }
    if (sp.zigzag) for (let x = Math.round(L * .3); x < L * .92; x++) { const [px, py] = at(x / (L - 1), .16 + ((x >> 1) % 2) * .12 + (x % 6 < 3 ? 0 : .08)); set(px, py, c.mark); }
    if (sp.finlets) for (let x = Math.round(L * .76); x < L - 1; x += 2) { set(ox + x, top[x] - 1 + bend(x), c.F); set(ox + x, bot[x] + 1 + bend(x), c.F); }
    if (sp.spots) { const q = sp.spots; for (let i = 0; i < q.cols; i++) for (let j = 0; j < q.rows; j++) { const [px, py] = at(q.u0 + i * q.du + (j % 2) * q.du * .5, q.v0 + j * q.dv); set(px, py, c.mark); } }
    if (sp.glow) for (let x = Math.round(L * .2); x < L * .9; x += 3) { const [px, py] = at(x / (L - 1), .8); set(px, py, (x + fr) % 2 ? c.mark : GLOW2); }
    // gill, pectoral fin, eye and mouth
    const gx = Math.round(L * (sp.shape === 'eel' ? .12 : sp.shape === 'ribbon' ? .06 : .24));
    if (!sp.noGill) for (let v = .2; v <= .8; v += .1) { const [x, y] = at(gx / (L - 1), v); set(x - (Math.abs(v - .5) > .22 ? 1 : 0), y, c.dark); }
    if (!sp.noPec) { const [x, y] = at((gx + 2) / (L - 1), .55); for (const [dx, dy, k] of [[0, 0, 'f'], [1, 0, 'f'], [0, 1, 'f'], [1, 1, 'F'], [2, 1, 'f'], [1, 2, 'f'], [2, 2, 'F'], [3, 2, 'F']]) set(x + dx, y + dy, c[k]); }
    if (!sp.noEye) {
      const ex = Math.max(1, Math.round(L * (sp.shape === 'eel' ? .04 : sp.shape === 'ribbon' ? .03 : sp.bigEye ? .1 : .11))) + 1, [x, y] = at(ex / (L - 1), sp.bigEye ? .3 : .34);
      for (const [dx, dy] of [[0, -1], [1, -1], [-1, 0], [-1, 1], [2, 0], [2, 1], [0, 2], [1, 2]]) set(x + dx, y + dy, c.ring);
      if (sp.bigEye) for (const [dx, dy] of [[-1, -1], [2, -1], [-1, 2], [2, 2]]) set(x + dx, y + dy, c.ring);
      set(x, y, WHITE); set(x + 1, y, PUPIL); set(x, y + 1, PUPIL); set(x + 1, y + 1, PUPIL);
    }
    if (!sp.noMouth) {
      const [, y] = at(0, sp.smallMouth ? .56 : .62); set(ox, y, INK2); if (!sp.smallMouth) set(ox + 1, y, c.deep);
      if (sp.bigMouth) { set(ox + 2, y, c.deep); set(ox + 3, y + 1, c.deep); }
      if (sp.whiskers) for (const [dx, dy] of [[-1, 1], [-2, 2], [-2, 3], [1, 1], [1, 2], [0, 3], [-1, -1], [-2, -1]]) set(ox + dx, y + dy, c.deep);
    }
    if (sp.extra) sp.extra({ set, at, top, bot, L, ox, c, fr });
    // ink the silhouette (4-neighbour, the same as the ants)
    const o = g.map(r => r.slice());
    for (let y = 0; y < Ht; y++) for (let x = 0; x < W; x++) if (!g[y][x] && (get(x - 1, y) || get(x + 1, y) || get(x, y - 1) || get(x, y + 1))) o[y][x] = INK;
    return o;
  }

  /* A ★ fish at a size word: its body, tail and fins drawn bigger, never scaled up as pixels. */
  function sized(sp, f) {
    f = Math.min(f, sp.maxSize || f);
    return { ...sp, L: Math.round(sp.L * f), H: sp.H * f, tailW: Math.round(sp.tailW * f), tailH: sp.tailH * f };
  }

  window.FISH = { INK, KEEP, SIZES, COMMON, RARE, draw, sized };
})();
