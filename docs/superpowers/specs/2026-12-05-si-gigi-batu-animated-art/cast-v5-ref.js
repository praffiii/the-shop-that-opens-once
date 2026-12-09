'use strict';
/* Frozen v5 snapshot of Satria's three poses (knocked, rise, shield) used ONLY
   for the side-by-side v5 vs v6 comparison in the "Pose baru" strip. */
(() => {
  const PAL = {
    ink: '#2a1b22', pupil: '#1b1016', white: '#ffffff',
    cream0: '#fffaf0', cream1: '#f5e6c8',
    roofR4: '#742d35',
    ant0: '#ffb08a', ant1: '#f27a4a', ant2: '#d9542e', ant3: '#a93a24', ant4: '#72261c',
    cap0: '#c9f28c', cap1: '#86d964', cap2: '#4fb34f', cap3: '#34884a', cap4: '#255e3d',
  };
  const col = c => (c in PAL ? PAL[c] : c);
  function canvas(w, h) {
    const c = document.createElement('canvas');
    c.width = w; c.height = h;
    const x = c.getContext('2d', { willReadFrequently: true });
    x.imageSmoothingEnabled = false;
    return [c, x];
  }
  const rect = (x, px, py, w, h, c) => { x.fillStyle = col(c); x.fillRect(Math.round(px), Math.round(py), Math.round(w), Math.round(h)); };
  const dot = (x, px, py, c) => rect(x, px, py, 1, 1, c);
  function line(x, x0, y0, x1, y1, c) {
    x0 = Math.round(x0); y0 = Math.round(y0); x1 = Math.round(x1); y1 = Math.round(y1);
    const dx = Math.abs(x1 - x0), dy = -Math.abs(y1 - y0), sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1;
    let e = dx + dy;
    x.fillStyle = col(c);
    for (;;) {
      x.fillRect(x0, y0, 1, 1);
      if (x0 === x1 && y0 === y1) break;
      const e2 = 2 * e;
      if (e2 >= dy) { e += dy; x0 += sx; }
      if (e2 <= dx) { e += dx; y0 += sy; }
    }
  }
  function grid(rows, key) {
    const h = rows.length, w = Math.max(...rows.map(r => r.length));
    const [c, x] = canvas(w, h);
    rows.forEach((r, y) => {
      for (let i = 0; i < r.length; i++) {
        const k = r[i];
        if (k === '.' || k === ' ') continue;
        x.fillStyle = col(key[k]);
        x.fillRect(i, y, 1, 1);
      }
    });
    return c;
  }
  function outlined(rows, key) {
    const h = rows.length, w = Math.max(...rows.map(r => r.length));
    const on = (i, j) => j >= 0 && j < h && i >= 0 && i < w && rows[j][i] !== undefined && rows[j][i] !== '.' && rows[j][i] !== ' ';
    const [c, x] = canvas(w + 2, h + 2);
    x.fillStyle = PAL.ink;
    for (let j = -1; j <= h; j++) for (let i = -1; i <= w; i++)
      if (!on(i, j) && (on(i - 1, j) || on(i + 1, j) || on(i, j - 1) || on(i, j + 1))) x.fillRect(i + 1, j + 1, 1, 1);
    x.drawImage(grid(rows, key), 1, 1);
    return c;
  }

  const BK = { a: 'ant0', b: 'ant1', c: 'ant2', d: 'ant3', e: 'ant4' };
  const CAP = { 1: 'cap0', 2: 'cap1', 3: 'cap2', 4: 'cap3', 5: 'cap4', w: 'cream0', v: 'cream1' };
  const HEAD_A = [
    '..aabbbb..', '.abbbbbbbc', 'abbbbbbbcc', 'bbbbbbbccc', 'bbbbbbcccc',
    'bbbbcccccc', 'bccccccccc', '.cccccccdd', '.dcccccdd.', '...ddddd..',
  ];
  const ABD_A = [
    '...bbbb..', '.bbabbbb.', 'bbaabbbbc', 'bbbbbbccc', 'cbbbccccc', '.ccccccd.', '...dddd..',
  ];
  const LAY_A = {
    head: [20, 14], torso: [16, 23], abd: [8, 25], hipF: [20, 31], hipB: [17, 31],
    shN: [19, 26], shF: [17, 26], leg: 8, eye: [5, 4], mouth: [6, 8], arm: 4,
    ant: [
      { base: [2, -1], path: [[0, -1], [0, -2], [1, -3], [1, -4], [2, -5], [2, -6]] },
      { base: [6, -1], path: [[0, -1], [1, -2], [1, -3], [2, -4], [2, -5], [3, -6]] },
    ],
  };
  const EK = { w: 'cream0', h: 'white', p: 'pupil', k: 'ink' };
  const EYE = {
    open:    ['.ww.', 'wwph', 'wwpp', '.ww.'],
    wideUp:  ['wwph', 'wwpp', 'wwww', '.ww.'],
    squeeze: ['kk..', '..kk', 'kk..', '....'],
  };
  const MK = { k: 'ink', r: 'roofR4' };
  const MOUTH = { closed: ['.kk', '...'], open: ['.kr', '.kk'], sad: ['.kk', 'k..'] };
  const COURIER = {
    id: 'courier',
    sleeve: ['ant1', 'ant2'],
    torso: {
      rows: ['.cccc4.', 'cccc43d', 'ccc43dd', 'cc43ddd', 'c43dddd', '43ddddd', '.dddde.', '..eee..'],
      key: { ...BK, 3: 'cap2', 4: 'cap3' },
    },
    bent: 1,
    parts: [
      { z: 'body', at: [-7, -3], rows: ['.222223.', '22ww2233', '22wv2233', '44444444', '33333334', '.444444.'], key: CAP },
      { z: 'hat', at: [-1, -1], rows: ['..12222223.....', '.12ww222333....', '122wv2233333...', '444444444443333'], key: CAP },
    ],
  };

  function knee(a, b, len) {
    const dx = b[0] - a[0], dy = b[1] - a[1], d = Math.hypot(dx, dy) || 1;
    const off = d < len ? Math.sqrt((len / 2) ** 2 - (d / 2) ** 2) : 0;
    return [Math.round((a[0] + b[0]) / 2 + off * dy / d), Math.round((a[1] + b[1]) / 2 - off * dx / d)];
  }
  function raster(x0, y0, x1, y1, fn) {
    const dx = Math.abs(x1 - x0), dy = -Math.abs(y1 - y0), sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1;
    let e = dx + dy;
    for (;;) {
      fn(x0, y0);
      if (x0 === x1 && y0 === y1) break;
      const e2 = 2 * e;
      if (e2 >= dy) { e += dy; x0 += sx; }
      if (e2 <= dx) { e += dx; y0 += sy; }
    }
  }
  function leg(x, l, L) {
    const c = l.far ? 'ant3' : 'ink';
    const kn = l.knee || knee(l.hip, l.foot, L.leg);
    line(x, l.hip[0], l.hip[1], kn[0], kn[1], c);
    line(x, kn[0], kn[1], l.foot[0], l.foot[1], c);
    if (!l.far) dot(x, l.foot[0] + 1, l.foot[1], c);
  }
  function arm(x, a, ch) {
    const p = a.pts, [lit, shade] = ch.sleeve, [g0, g1, g2] = ['ant0', 'ant1', 'ant2'];
    const up = a.far ? shade : lit, fore = up;
    const el = p.length > 2 ? p[1] : [Math.round((p[0][0] + p[1][0]) / 2), Math.round((p[0][1] + p[1][1]) / 2)];
    const h = p[p.length - 1], core = new Map(), set = (px, py, c) => core.set(px + ',' + py, [px, py, c]);
    raster(p[0][0], p[0][1], el[0], el[1], (px, py) => set(px, py, up));
    raster(el[0], el[1], h[0], h[1], (px, py) => set(px, py, fore));
    const hand = a.far ? g2 : g1;
    set(h[0], h[1] - 1, a.far ? g1 : g0); set(h[0] + 1, h[1] - 1, hand);
    set(h[0], h[1], hand); set(h[0] + 1, h[1], hand);
    const ol = a.far ? 'ant4' : 'ink';
    for (const [px, py] of core.values()) for (const [ox, oy] of [[1, 0], [-1, 0], [0, 1], [0, -1]])
      if (!core.has((px + ox) + ',' + (py + oy))) dot(x, px + ox, py + oy, ol);
    for (const [px, py, c] of core.values()) dot(x, px, py, c);
  }
  function antenna(x, hx, hy, spec, sway, bent, droop) {
    const bx = hx + spec.base[0], by = hy + spec.base[1];
    const shift = (dx, dy) => [bx + dx + (dy <= -4 ? sway : 0), by + dy + (dy <= -4 ? droop : 0)];
    for (const [dx, dy] of spec.path) { const [px, py] = shift(dx, dy); dot(x, px, py, 'ink'); }
    const [lx, ly] = shift(...spec.path[spec.path.length - 1]);
    let cx = lx + 1, cy = ly - 2;
    if (bent) { dot(x, lx + 1, ly - 1, 'ink'); cx = lx + 2; cy = ly - 1; }
    rect(x, cx, cy, 2, 2, 'ant2'); dot(x, cx, cy, 'ant1'); dot(x, cx + 1, cy + 1, 'ant3');
  }

  function rigV5(pose, f) {
    const L = LAY_A, G = 37;
    const r = { dx: 0, dy: 0, hx: 0, hy: 0, eye: 'open', mouth: 'closed', sway: 0, droop: 0, hold: null };
    const leg3 = (fx, fl, bx, bl) => [
      { far: true, hip: L.hipF, foot: [L.hipF[0] + 1 + bx, G - 1 - bl] },
      { hip: L.hipB, foot: [L.hipB[0] + bx, G - bl] },
      { hip: L.hipF, foot: [L.hipF[0] + fx, G - fl] },
    ];
    let legs = leg3(2, 0, -2, 0);
    let armN = [[1, L.arm]], armF = [[0, L.arm]];
    if (pose === 'knocked') {
      r.dx = -3; r.dy = f ? 5 : 6; r.hx = f ? -2 : -3; r.hy = f ? 0 : 1;
      r.eye = 'wideUp'; r.mouth = 'open'; r.sway = f ? -1 : -2;
      legs = f ? [
        { far: true, hip: L.hipF, foot: [L.hipF[0] + 8, G - 1], knee: [L.hipF[0] + 3, L.hipF[1] - 1] },
        { hip: L.hipB, foot: [L.hipB[0] + 8, G], knee: [L.hipB[0] + 3, L.hipB[1] - 1] },
        { hip: L.hipF, foot: [L.hipF[0] + 9, G], knee: [L.hipF[0] + 4, L.hipF[1] - 1] },
      ] : [
        { far: true, hip: L.hipF, foot: [L.hipF[0] + 8, G - 3], knee: [L.hipF[0] + 3, L.hipF[1] - 2] },
        { hip: L.hipB, foot: [L.hipB[0] + 8, G], knee: [L.hipB[0] + 3, L.hipB[1] - 2] },
        { hip: L.hipF, foot: [L.hipF[0] + 9, G - 2], knee: [L.hipF[0] + 4, L.hipF[1] - 2] },
      ];
      armN = f ? [[-4, 3], [-6, 6]] : [[-4, 2], [-7, 5]];
      armF = f ? [[6, 0], [11, -4]] : [[6, 0], [10, -3]];
      r.hold = f ? [9, -4] : [8, -3];
    } else if (pose === 'rise') {
      if (f === 0) {
        r.dx = -1; r.dy = 3; r.hx = 1; r.hy = 1; r.eye = 'open'; r.mouth = 'open';
        legs = [
          { far: true, hip: L.hipF, foot: [L.hipF[0] - 4, G - 1], knee: [L.hipF[0] - 2, L.hipF[1] + 2] },
          { hip: L.hipB, foot: [L.hipB[0] - 5, G], knee: [L.hipB[0] - 1, L.hipB[1] + 2] },
          { hip: L.hipF, foot: [L.hipF[0] + 4, G], knee: [L.hipF[0] + 4, L.hipF[1] - 1] },
        ];
        armF = [[3, 4], [6, 7]];
        armN = [[3, 0], [7, -2]];
      } else {
        r.dx = 0; r.dy = 1; r.hx = 1; r.hy = 1; r.eye = 'open'; r.mouth = 'closed';
        legs = leg3(4, 0, -3, 0);
        armF = [[2, 2], [5, 4]];
        armN = [[3, 0], [6, -2]];
      }
    } else if (pose === 'shield') {
      r.dx = -1; r.dy = f ? 1 : 2; r.hx = -3; r.hy = f ? 1 : 2;
      r.eye = 'squeeze'; r.mouth = 'sad'; r.sway = -2; r.droop = 2;
      legs = leg3(4, 0, -4, 0);
      armN = f ? [[7, -1], [10, -6]] : [[7, -1], [11, -7]];
      armF = f ? [[5, 3], [9, 1]] : [[5, 3], [9, 2]];
      r.hold = f ? [7, 1] : [7, 2];
    }
    const o = p => [p[0] + r.dx, p[1] + r.dy];
    const sN = o(L.shN), sF = o(L.shF);
    const abs = (s, pts) => pts.map(p => [s[0] + p[0], s[1] + p[1]]);
    r.legs = legs.map(l => ({ far: !!l.far, hip: o(l.hip), foot: l.foot, knee: l.knee ? o(l.knee) : null }));
    r.arms = [
      { far: true, pts: [sF, ...abs(sF, armF)] },
      { far: false, pts: [sN, ...abs(sN, armN)] },
    ];
    if (r.hold) r.hold = [sN[0] + r.hold[0], sN[1] + r.hold[1]];
    return r;
  }

  let P = null;
  function parts() {
    if (!P) {
      P = {
        head: outlined(HEAD_A, BK),
        abd: outlined(ABD_A, BK),
        torso: outlined(COURIER.torso.rows, COURIER.torso.key),
        extra: COURIER.parts.map(p => ({ ...p, img: outlined(p.rows, p.key) })),
      };
    }
    return P;
  }
  const putImg = (x, img, fx, fy) => x.drawImage(img, fx - 1, fy - 1);

  function renderFrame(pose, f) {
    const pp = parts(), r = rigV5(pose, f), L = LAY_A;
    const [c, x] = canvas(40, 40);
    const hx = L.head[0] + r.dx + r.hx, hy = L.head[1] + r.dy + r.hy;
    const tx0 = L.torso[0] + r.dx, ty0 = L.torso[1] + r.dy;
    const layer = z => {
      for (const p of pp.extra) if (p.z === z) {
        const base = z === 'body' ? [tx0, ty0] : [hx, hy];
        putImg(x, p.img, base[0] + p.at[0], base[1] + p.at[1]);
      }
    };
    for (const l of r.legs) if (l.far) leg(x, l, L);
    arm(x, r.arms[0], COURIER);
    putImg(x, pp.abd, L.abd[0] + r.dx, L.abd[1] + r.dy);
    for (const l of r.legs) if (!l.far) leg(x, l, L);
    putImg(x, pp.torso, tx0, ty0);
    layer('body');
    putImg(x, pp.head, hx, hy);
    x.drawImage(grid(EYE[r.eye] || EYE.open, EK), hx + L.eye[0], hy + L.eye[1]);
    x.drawImage(grid(MOUTH[r.mouth], MK), hx + L.mouth[0], hy + L.mouth[1]);
    L.ant.forEach((a, i) => antenna(x, hx, hy, a, r.sway, COURIER.bent === i, r.droop));
    layer('hat');
    arm(x, r.arms[1], COURIER);
    return c;
  }

  function handOffset(pose, f) {
    const r = rigV5(pose, f);
    const a = r.arms[1].pts;
    const h = r.hold || a[a.length - 1];
    return [h[0] - 20, h[1] - 37];
  }

  window.CAST_V5_REF = { renderFrame, handOffset };
})();
